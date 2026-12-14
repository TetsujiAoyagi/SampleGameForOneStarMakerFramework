# S4-3b の模擬の LAN の server（tools/s43b-lan-server.ps1）の offline test。Unity を使わない。
# 実の server の process を起動し、raw の TCP で request を送って、状態 code・Content-Length・送られた bytes・接続の終わりと、
# requests.jsonl の記録を直接見る。待ちは file の出現の通知と socket の読みで、時間では待たない（socket の読みの期限は watchdog）。
param([string]$Filter = '')
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:failed = [Collections.Generic.List[string]]::new()
$script:executed = 0
function Assert($condition, [string]$message) { if (-not $condition) { throw $message } }
function Run([string]$name, [scriptblock]$body) {
    if ($Filter -and $name -notlike "*$Filter*") { return }
    $script:executed++
    try { & $body; [Console]::WriteLine("PASS $name") }
    catch { $script:failed.Add("$name : $($_.Exception.Message)"); [Console]::Error.WriteLine("FAIL $name : $($_.Exception.Message) $($_.ScriptStackTrace)") }
}

$serverScript = Join-Path $PSScriptRoot 's43b-lan-server.ps1'
$tempRoot = Join-Path ([IO.Path]::GetTempPath()) ('osm-s43b-server-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))

function Wait-File([string]$Path, [int]$TimeoutMs = 30000) {
    # 監視を始めてから存在を見る（取りこぼさない）。通知が来なければ期限で失敗する。
    $directory = [IO.Path]::GetDirectoryName($Path)
    $watcher = [IO.FileSystemWatcher]::new($directory, [IO.Path]::GetFileName($Path))
    try {
        $watcher.EnableRaisingEvents = $true
        $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
        while (-not [IO.File]::Exists($Path)) {
            $left = [int]($deadline - [DateTime]::UtcNow).TotalMilliseconds
            if ($left -le 0) { throw "file did not appear: $Path" }
            [void]$watcher.WaitForChanged([IO.WatcherChangeTypes]::Created -bor [IO.WatcherChangeTypes]::Renamed, $left)
        }
    } finally { $watcher.Dispose() }
}

function New-ServedRoot([string]$Root) {
    [void][IO.Directory]::CreateDirectory((Join-Path $Root 'r1/content'))
    [void][IO.Directory]::CreateDirectory((Join-Path $Root '.origin/set'))
    $content = [byte[]](0..199 | ForEach-Object { [byte]($_ % 251) })
    [IO.File]::WriteAllBytes((Join-Path $Root 'r1/content/payload.bin'), $content)
    [IO.File]::WriteAllText((Join-Path $Root 'r1/transport.json'), '{"files":[]}')
    [IO.File]::WriteAllText((Join-Path $Root '.origin/set/target.json'), '{"head":true}')
    return $content
}

# Extra は server へ足す引数（-BindAddress・-Port・-RunId・-SitesFile・-MaxEvidenceBytes）。NoRoot なら -Root を渡さない。
function Start-Server([string]$Name, [string[]]$Extra = @(), [switch]$NoRoot) {
    $root = Join-Path $tempRoot "$Name/root"
    $state = Join-Path $tempRoot "$Name/state"
    $content = New-ServedRoot $root
    [void][IO.Directory]::CreateDirectory($state)
    $psi = [Diagnostics.ProcessStartInfo]::new([Environment]::ProcessPath)
    $arguments = @('-NoProfile', '-File', $serverScript, '-StateDirectory', $state, '-MaxLifetimeSeconds', '300')
    if (-not $NoRoot) { $arguments += @('-Root', $root) }
    foreach ($a in ($arguments + $Extra)) { $psi.ArgumentList.Add($a) }
    $psi.UseShellExecute = $false
    $process = [Diagnostics.Process]::Start($psi)
    Wait-File (Join-Path $state 'ready.json')
    $ready = Get-Content -Raw -LiteralPath (Join-Path $state 'ready.json') | ConvertFrom-Json
    return [pscustomobject]@{ Process=$process; State=$state; Root=$root; Port=[int]$ready.port; ReadyPid=[int]$ready.pid; Address=[string]$ready.address; Content=$content }
}

# raw の request を送り、応答を接続の終わりまで読む（状態 code と body の bytes）。
function Send-Raw([psobject]$Server, [string]$Head, [byte[]]$Body = @(), [int]$SendBodyBytes = -1, [string]$HostAddress = '127.0.0.1') {
    $client = [Net.Sockets.TcpClient]::new($HostAddress, $Server.Port)
    try {
        $client.ReceiveTimeout = 30000
        $stream = $client.GetStream()
        $bytes = [Text.Encoding]::ASCII.GetBytes($Head)
        $stream.Write($bytes, 0, $bytes.Length)
        $count = if ($SendBodyBytes -ge 0) { $SendBodyBytes } else { $Body.Length }
        if ($count -gt 0) { $stream.Write($Body, 0, $count) }
        if ($SendBodyBytes -ge 0) { $client.Client.Shutdown([Net.Sockets.SocketShutdown]::Send) }
        $all = [IO.MemoryStream]::new()
        try { $stream.CopyTo($all) } catch [IO.IOException] { }
        $text = [Text.Encoding]::ASCII.GetString($all.ToArray())
        $status = if ($text.Length -gt 12) { [int]$text.Substring(9, 3) } else { 0 }
        $split = $text.IndexOf("`r`n`r`n")
        return [pscustomobject]@{ Status=$status; Text=$text; Body=$(if ($split -ge 0) { $text.Substring($split + 4) } else { '' }) }
    } finally { $client.Dispose() }
}

function Get-FreePort {
    $probe = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $probe.Start()
    try { return ([Net.IPEndPoint]$probe.LocalEndpoint).Port } finally { $probe.Stop() }
}

function Get-Sha256([byte[]]$Bytes) { return ([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes))).ToLowerInvariant() }

function Stop-Server([psobject]$Server) {
    [IO.File]::WriteAllText((Join-Path $Server.State 'stop'), '')
    $exited = $Server.Process.WaitForExit(60000)
    if (-not $exited) { $Server.Process.Kill($true) }
    return $exited
}

function Set-Program([psobject]$Server, [object[]]$Rules) {
    [IO.File]::WriteAllText((Join-Path $Server.State 'program.json'), (ConvertTo-Json -InputObject @{ rules=$Rules } -Depth 4))
}

function Read-Log([psobject]$Server) {
    $path = Join-Path $Server.State 'requests.jsonl'
    if (-not [IO.File]::Exists($path)) { return @() }
    return @(Get-Content -LiteralPath $path | Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json })
}

function Wait-LogEvent([psobject]$Server, [string]$Event, [int]$Count = 1) {
    $path = Join-Path $Server.State 'requests.jsonl'
    $watcher = [IO.FileSystemWatcher]::new($Server.State, 'requests.jsonl')
    try {
        $watcher.EnableRaisingEvents = $true
        $deadline = [DateTime]::UtcNow.AddSeconds(30)
        while (@(Read-Log $Server | Where-Object { $_.event -ceq $Event }).Count -lt $Count) {
            $left = [int]($deadline - [DateTime]::UtcNow).TotalMilliseconds
            if ($left -le 0) { throw "log event $Event did not appear" }
            [void]$watcher.WaitForChanged([IO.WatcherChangeTypes]::All, $left)
        }
    } finally { $watcher.Dispose() }
}

# request を送り、head（状態の行と header）を読む。body は呼び手が読む。
function Open-Request([psobject]$Server, [string]$Path) {
    $client = [Net.Sockets.TcpClient]::new('127.0.0.1', $Server.Port)
    $client.ReceiveTimeout = 30000
    $stream = $client.GetStream()
    $bytes = [Text.Encoding]::ASCII.GetBytes("GET /$Path HTTP/1.1`r`nHost: 127.0.0.1`r`n`r`n")
    $stream.Write($bytes, 0, $bytes.Length)
    $head = [Text.StringBuilder]::new()
    while (-not $head.ToString().EndsWith("`r`n`r`n")) {
        $b = $stream.ReadByte()
        if ($b -lt 0) { break }
        [void]$head.Append([char]$b)
    }
    $text = $head.ToString()
    $status = if ($text.Length -gt 12) { [int]$text.Substring(9, 3) } else { 0 }
    $length = [regex]::Match($text, 'Content-Length: (\d+)')
    return [pscustomobject]@{ Client=$client; Stream=$stream; Status=$status; ContentLength=$(if ($length.Success) { [long]$length.Groups[1].Value } else { -1 }); Head=$text }
}

# 最大 Count bytes を読む（接続が終わればそこまで）。
function Read-Body([psobject]$Response, [int]$Count) {
    $buffer = [byte[]]::new($Count)
    $total = 0
    while ($total -lt $Count) {
        $n = $Response.Stream.Read($buffer, $total, $Count - $total)
        if ($n -le 0) { break }
        $total += $n
    }
    return ,($buffer[0..($total - 1)])
}

try {
    Run 'ready file, plain GET, 404 and status rules' {
        $server = Start-Server 'plain'
        try {
            Assert ($server.Port -gt 0 -and $server.ReadyPid -eq $server.Process.Id) 'ready.json'
            $ok = Open-Request $server 'r1/content/payload.bin'
            $body = Read-Body $ok 200
            Assert ($ok.Status -eq 200 -and $ok.ContentLength -eq 200 -and $body.Length -eq 200 -and $body[199] -eq $server.Content[199]) 'plain GET'
            $ok.Client.Dispose()
            $dot = Open-Request $server '.origin/set/target.json'
            Assert ($dot.Status -eq 200) '.origin and extensionless-like paths are served'
            $dot.Client.Dispose()
            $missing = Open-Request $server 'r2/transport.json'
            Assert ($missing.Status -eq 404) '404'
            $missing.Client.Dispose()
            Set-Program $server @(@{ path='r1/transport.json'; status=503 })
            $fault = Open-Request $server 'r1/transport.json'
            Assert ($fault.Status -eq 503) 'status rule'
            $fault.Client.Dispose()
            Wait-LogEvent $server 'completed' 4
            $log = Read-Log $server
            Assert (@($log | Where-Object { $_.path -ceq 'r1/transport.json' -and $_.status -eq 503 -and $_.rule -eq 0 }).Count -eq 1) 'log of the status rule'
        } finally { Assert (Stop-Server $server) 'server did not stop'; Assert ($server.Process.ExitCode -eq 0) "exit code $($server.Process.ExitCode)" }
    }

    Run 'stall after bytes keeps the full Content-Length and is released by the release file' {
        $server = Start-Server 'stall'
        try {
            Set-Program $server @(@{ path='r1/content/'; stallAfterBytes=50 })
            $response = Open-Request $server 'r1/content/payload.bin'
            $first = Read-Body $response 50
            Wait-LogEvent $server 'stall-start'
            Assert ($response.ContentLength -eq 200 -and $first.Length -eq 50) 'stalled response'
            [IO.File]::WriteAllText((Join-Path $server.State 'release'), '')
            $rest = Read-Body $response 150
            Assert ($rest.Length -eq 150 -and $rest[149] -eq $server.Content[199]) 'rest after release'
            $response.Client.Dispose()
            Wait-LogEvent $server 'completed'
            $events = @(Read-Log $server | ForEach-Object { $_.event })
            Assert (($events -join ',') -ceq 'stall-start,released,completed') "events: $($events -join ',')"
        } finally { [void](Stop-Server $server) }
    }

    Run 'stall before headers is released, close after bytes ends the connection short, flip changes one byte' {
        $server = Start-Server 'faults'
        try {
            Set-Program $server @(@{ path='r1/transport.json'; stallBeforeHeaders=$true }, @{ path='r1/content/payload.bin'; closeAfterBytes=30 })
            $client = [Net.Sockets.TcpClient]::new('127.0.0.1', $server.Port)
            $bytes = [Text.Encoding]::ASCII.GetBytes("GET /r1/transport.json HTTP/1.1`r`nHost: x`r`n`r`n")
            $client.GetStream().Write($bytes, 0, $bytes.Length)
            Wait-LogEvent $server 'stall-start'
            [IO.File]::WriteAllText((Join-Path $server.State 'release'), '')
            Wait-LogEvent $server 'released'
            $client.Dispose()
            $cut = Open-Request $server 'r1/content/payload.bin'
            $body = Read-Body $cut 200
            Assert ($cut.ContentLength -eq 200 -and $body.Length -eq 30) "close after bytes: $($cut.ContentLength) $($body.Length)"
            $cut.Client.Dispose()
            Wait-LogEvent $server 'closed'
            Set-Program $server @(@{ path='r1/content/payload.bin'; flipByteAt=10 })
            $flip = Open-Request $server 'r1/content/payload.bin'
            $flipped = Read-Body $flip 200
            Assert ($flipped[10] -eq ($server.Content[10] -bxor 0xFF) -and $flipped[11] -eq $server.Content[11]) 'flip'
            $flip.Client.Dispose()
        } finally { [void](Stop-Server $server) }
    }

    Run 'close before headers reads the request and closes without a response' {
        $server = Start-Server 'close-before'
        try {
            Set-Program $server @(@{ path='r1/content/'; closeBeforeHeaders=$true })
            $cut = Send-Raw $server "GET /r1/content/payload.bin HTTP/1.1`r`nHost: x`r`n`r`n"
            Assert ($cut.Status -eq 0 -and $cut.Text.Length -eq 0) "no response bytes: '$($cut.Text)'"
            Wait-LogEvent $server 'closed'
            $log = @(Read-Log $server | Where-Object { $_.path -ceq 'r1/content/payload.bin' })
            Assert ($log.Count -eq 1 -and $log[0].status -eq 0 -and $log[0].bytesSent -eq 0 -and $log[0].rule -eq 0) 'closed log'
            $other = Open-Request $server 'r1/transport.json'
            Assert ($other.Status -eq 200) 'other paths are served'
            $other.Client.Dispose()
        } finally { [void](Stop-Server $server) }
    }

    Run 'stop closes a stalled response and the server exits with 0' {
        $server = Start-Server 'stop'
        Set-Program $server @(@{ path='r1/content/payload.bin'; stallAfterBytes=10 })
        $response = Open-Request $server 'r1/content/payload.bin'
        [void](Read-Body $response 10)
        Wait-LogEvent $server 'stall-start'
        $stopped = Stop-Server $server
        $response.Client.Dispose()
        Assert ($stopped -and $server.Process.ExitCode -eq 0) 'stop'
        Assert (@(Read-Log $server | Where-Object { $_.event -ceq 'closed' }).Count -eq 1) 'stalled response not closed on stop'
    }

    # 動作確認の D3: driver が stop を書いた直後に requests.jsonl を写す間に、止めた応答の closed を書いても終了コードは 0。
    # 読みを共有する読み手（driver の読み方）なら closed の行も残り、書きを拒む読み手でも終了コードは変わらない。
    foreach ($share in 'ReadWrite', 'Read') {
        Run "a reader holding requests.jsonl with FileShare.$share during stop does not change the exit code" {
            $server = Start-Server "reader-$share"
            Set-Program $server @(@{ path='r1/content/payload.bin'; stallAfterBytes=10 })
            $response = Open-Request $server 'r1/content/payload.bin'
            [void](Read-Body $response 10)
            Wait-LogEvent $server 'stall-start'
            $reader = [IO.FileStream]::new((Join-Path $server.State 'requests.jsonl'), [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]$share)
            try { $stopped = Stop-Server $server } finally { $reader.Dispose(); $response.Client.Dispose() }
            Assert ($stopped -and $server.Process.ExitCode -eq 0) "exit code $($server.Process.ExitCode)"
            if ($share -ceq 'ReadWrite') { Assert (@(Read-Log $server | Where-Object { $_.event -ceq 'closed' }).Count -eq 1) 'closed not recorded beside a sharing reader' }
        }
    }

    # ─── S4-3b-2 で足した面 ───

    Run 'default bind stays loopback with a free port; explicit address and fixed port are honored' {
        $default = Start-Server 'bind-default'
        try { Assert ($default.Address -ceq '127.0.0.1' -and $default.Port -gt 0) "default bind: $($default.Address):$($default.Port)" }
        finally { [void](Stop-Server $default) }
        $port = Get-FreePort
        $fixed = Start-Server 'bind-fixed' -Extra @('-BindAddress', '127.0.0.1', '-Port', "$port")
        try {
            Assert ($fixed.Port -eq $port -and $fixed.Address -ceq '127.0.0.1') "fixed bind: $($fixed.Address):$($fixed.Port)"
            $ok = Open-Request $fixed 'r1/transport.json'
            Assert ($ok.Status -eq 200) 'GET on the fixed port'
            $ok.Client.Dispose()
        } finally { [void](Stop-Server $fixed) }
    }

    Run 'URL prefixes map to their own root and program; unknown prefixes are 404' {
        $whole = Join-Path $tempRoot 'sites/whole'
        $units = Join-Path $tempRoot 'sites/units'
        [void](New-ServedRoot $whole)
        [void](New-ServedRoot $units)
        [IO.File]::WriteAllText((Join-Path $units 'r1/transport.json'), '{"units":true}')
        $sitesFile = Join-Path $tempRoot 'sites/sites.json'
        [IO.File]::WriteAllText($sitesFile, (ConvertTo-Json -Depth 6 -InputObject @{ sites = @(
            @{ prefix = 'W1m'; root = $whole; rules = @() },
            @{ prefix = 'U1m'; root = $units; rules = @() },
            @{ prefix = 'T1'; root = $whole; rules = @(@{ path = 'r1/content/'; flipByteAt = 3 }) }) }))
        $server = Start-Server 'sites' -NoRoot -Extra @('-SitesFile', $sitesFile)
        try {
            $w = Send-Raw $server "GET /W1m/r1/transport.json HTTP/1.1`r`nHost: x`r`n`r`n"
            $u = Send-Raw $server "GET /U1m/r1/transport.json HTTP/1.1`r`nHost: x`r`n`r`n"
            Assert ($w.Status -eq 200 -and $w.Body -ceq '{"files":[]}' -and $u.Status -eq 200 -and $u.Body -ceq '{"units":true}') "roots: $($w.Body) / $($u.Body)"
            $plain = Open-Request $server 'W1m/r1/content/payload.bin'
            $plainBody = Read-Body $plain 200
            $plain.Client.Dispose()
            $flip = Open-Request $server 'T1/r1/content/payload.bin'
            $flipBody = Read-Body $flip 200
            $flip.Client.Dispose()
            Assert ($plainBody[3] -eq $server.Content[3] -and $flipBody[3] -eq ($server.Content[3] -bxor 0xFF)) 'program per prefix'
            $unknown = Send-Raw $server "GET /X9/r1/transport.json HTTP/1.1`r`nHost: x`r`n`r`n"
            $bare = Send-Raw $server "GET /W1m HTTP/1.1`r`nHost: x`r`n`r`n"
            Assert ($unknown.Status -eq 404 -and $bare.Status -eq 404) 'unknown prefix'
            Wait-LogEvent $server 'completed' 6
            $log = Read-Log $server
            Assert (@($log | Where-Object { $_.site -ceq 'T1' -and $_.path -ceq 'T1/r1/content/payload.bin' -and $_.rule -eq 0 }).Count -eq 1) 'log carries the site and the full path'
            Assert (@($log | Where-Object { $_.remote -like '127.0.0.1:*' }).Count -eq $log.Count) 'log carries the remote endpoint'
        } finally { Assert (Stop-Server $server) 'server did not stop' }
    }

    Run 'times applies a rule only to its first matches per site, then falls through to the next rule' {
        $units = Join-Path $tempRoot 'times/units'
        [void](New-ServedRoot $units)
        $sitesFile = Join-Path $tempRoot 'times/sites.json'
        $rules = @(@{ path = 'r1/content/'; status = 503; times = 1 }, @{ path = 'r1/content/'; bytesPerSecond = 1000000 })
        [IO.File]::WriteAllText($sitesFile, (ConvertTo-Json -Depth 6 -InputObject @{ sites = @(
            @{ prefix = 'U2'; root = $units; rules = $rules },
            @{ prefix = 'U3'; root = $units; rules = $rules }) }))
        $server = Start-Server 'times' -NoRoot -Extra @('-SitesFile', $sitesFile)
        try {
            $first = Send-Raw $server "GET /U2/r1/content/payload.bin HTTP/1.1`r`nHost: x`r`n`r`n"
            Assert ($first.Status -eq 503) "first match: $($first.Status)"
            foreach ($n in 1..2) {
                $again = Open-Request $server 'U2/r1/content/payload.bin'
                $body = Read-Body $again 200
                $again.Client.Dispose()
                Assert ($again.Status -eq 200 -and $body.Length -eq 200 -and $body[199] -eq $server.Content[199]) "match $($n + 1) after times ran out: $($again.Status) $($body.Length)"
            }
            $other = Send-Raw $server "GET /U3/r1/content/payload.bin HTTP/1.1`r`nHost: x`r`n`r`n"
            Assert ($other.Status -eq 503) "another site counts on its own: $($other.Status)"
            Wait-LogEvent $server 'completed' 4
            $log = @(Read-Log $server | Where-Object { $_.site -ceq 'U2' })
            Assert ((@($log | ForEach-Object { "$($_.status)/$($_.rule)" }) -join ',') -ceq '503/0,200/1,200/1') "U2 log: $(@($log | ForEach-Object { "$($_.status)/$($_.rule)" }) -join ',')"
        } finally { Assert (Stop-Server $server) 'server did not stop' }
    }

    foreach ($where in 'before headers', 'after bytes') {
        Run "a stall $where is not closed by the server and records client-closed only when the client disconnects" {
            $server = Start-Server "client-close-$($where -replace ' ', '-')"
            try {
                $rule = if ($where -ceq 'before headers') { @{ path = 'r1/content/'; stallBeforeHeaders = $true } } else { @{ path = 'r1/content/'; stallAfterBytes = 20 } }
                Set-Program $server @($rule)
                $client = [Net.Sockets.TcpClient]::new('127.0.0.1', $server.Port)
                $stream = $client.GetStream()
                $bytes = [Text.Encoding]::ASCII.GetBytes("GET /r1/content/payload.bin HTTP/1.1`r`nHost: x`r`n`r`n")
                $stream.Write($bytes, 0, $bytes.Length)
                Wait-LogEvent $server 'stall-start'
                # 止まっている間、server からは閉じない: 送られた分を読んだ後の読みは、短い上限の間 bytes も EOF も返さない。
                $client.ReceiveTimeout = 1500
                $buffer = [byte[]]::new(4096)
                $received = 0
                $stillOpen = $false
                try {
                    while ($true) {
                        $n = $stream.Read($buffer, 0, $buffer.Length)
                        if ($n -le 0) { break }
                        $received += $n
                    }
                } catch [IO.IOException] { $stillOpen = $true }
                Assert $stillOpen "server closed the stalled connection (received $received bytes)"
                Assert (@(Read-Log $server | Where-Object { $_.event -cne 'stall-start' }).Count -eq 0) 'no end event while stalled'
                $client.Dispose()
                Wait-LogEvent $server 'client-closed'
                $events = @(Read-Log $server | ForEach-Object { $_.event })
                Assert (($events -join ',') -ceq 'stall-start,client-closed') "events: $($events -join ',')"
            } finally { Assert (Stop-Server $server) 'server did not stop' }
        }
    }

    Run 'scenario endpoints answer 404 for another RunId and when no RunId is given' {
        $none = Start-Server 'scenario-none'
        try {
            [IO.File]::WriteAllText((Join-Path $none.State 'scenario-ready.json'), '{"ready":1}')
            foreach ($head in "GET /.scenario/run1/ready HTTP/1.1`r`nHost: x`r`n`r`n", "GET /.scenario/run1/stop HTTP/1.1`r`nHost: x`r`n`r`n",
                "PUT /.scenario/run1/evidence/run1-a.zip HTTP/1.1`r`nHost: x`r`nContent-Length: 0`r`n`r`n") {
                Assert ((Send-Raw $none $head).Status -eq 404) "no RunId: $head"
            }
            Assert (-not [IO.File]::Exists((Join-Path $none.State 'stop'))) 'stop was written without a RunId'
        } finally { [void](Stop-Server $none) }
        $server = Start-Server 'scenario-other' -Extra @('-RunId', 'run1')
        try {
            [IO.File]::WriteAllText((Join-Path $server.State 'scenario-ready.json'), '{"ready":1}')
            foreach ($head in "GET /.scenario/run2/ready HTTP/1.1`r`nHost: x`r`n`r`n", "GET /.scenario/run2/stop HTTP/1.1`r`nHost: x`r`n`r`n",
                "PUT /.scenario/run2/evidence/run2-a.zip HTTP/1.1`r`nHost: x`r`nContent-Length: 0`r`n`r`n") {
                Assert ((Send-Raw $server $head).Status -eq 404) "other RunId: $head"
            }
            Assert (-not [IO.File]::Exists((Join-Path $server.State 'stop'))) 'stop was written for another RunId'
            Assert (-not [IO.Directory]::Exists((Join-Path $server.State 'evidence')) -or @([IO.Directory]::GetFiles((Join-Path $server.State 'evidence'))).Count -eq 0) 'evidence written for another RunId'
            $ready = Send-Raw $server "GET /.scenario/run1/ready HTTP/1.1`r`nHost: x`r`n`r`n"
            Assert ($ready.Status -eq 200 -and $ready.Body -ceq '{"ready":1}') "ready: $($ready.Status) $($ready.Body)"
            $stop = Send-Raw $server "POST /.scenario/run1/stop HTTP/1.1`r`nHost: x`r`nContent-Length: 0`r`n`r`n"
            Assert ($stop.Status -eq 200) 'stop'
            Assert ($server.Process.WaitForExit(60000) -and $server.Process.ExitCode -eq 0) 'stop endpoint ends the server with 0'
        } finally { if (-not $server.Process.HasExited) { [void](Stop-Server $server) } }
    }

    Run 'ready is 404 until the scenario ready file exists' {
        $server = Start-Server 'scenario-ready' -Extra @('-RunId', 'run1')
        try {
            Assert ((Send-Raw $server "GET /.scenario/run1/ready HTTP/1.1`r`nHost: x`r`n`r`n").Status -eq 404) 'ready before the file'
        } finally { [void](Stop-Server $server) }
    }

    Run 'evidence PUT writes the bytes as received, records both hashes, and rejects duplicates, oversize and short bodies' {
        $server = Start-Server 'evidence' -Extra @('-RunId', 'run1', '-MaxEvidenceBytes', '1000')
        try {
            $package = [byte[]](0..299 | ForEach-Object { [byte](($_ * 7) % 256) })
            $sha = Get-Sha256 $package
            $head = "PUT /.scenario/run1/evidence/run1-try1.zip HTTP/1.1`r`nHost: x`r`nContent-Length: 300`r`nX-Evidence-Sha256: $sha`r`n`r`n"
            $put = Send-Raw $server $head $package
            Assert ($put.Status -eq 200) "put: $($put.Text)"
            $answer = $put.Body | ConvertFrom-Json
            Assert ($answer.sha256 -ceq $sha -and $answer.bytes -eq 300) "answer: $($put.Body)"
            $file = Join-Path $server.State 'evidence/run1-try1.zip'
            Assert ((Get-Sha256 ([IO.File]::ReadAllBytes($file))) -ceq $sha) 'stored bytes are the received bytes'
            $receipt = Get-Content -Raw -LiteralPath "$file.receipt.json" | ConvertFrom-Json
            Assert ($receipt.receivedSha256 -ceq $sha -and $receipt.declaredSha256 -ceq $sha -and $receipt.bytes -eq 300) 'receipt'

            $wrong = "PUT /.scenario/run1/evidence/run1-try2.zip HTTP/1.1`r`nHost: x`r`nContent-Length: 300`r`nX-Evidence-Sha256: $('0' * 64)`r`n`r`n"
            Assert ((Send-Raw $server $wrong $package).Status -eq 200) 'a wrong declaration is stored for the driver to compare'
            $wrongReceipt = Get-Content -Raw -LiteralPath (Join-Path $server.State 'evidence/run1-try2.zip.receipt.json') | ConvertFrom-Json
            Assert ($wrongReceipt.receivedSha256 -ceq $sha -and $wrongReceipt.declaredSha256 -ceq ('0' * 64)) 'receipt keeps both values'

            Assert ((Send-Raw $server $head $package).Status -eq 409) 'duplicate name'
            Assert ((Send-Raw $server "PUT /.scenario/run1/evidence/run1-big.zip HTTP/1.1`r`nHost: x`r`nContent-Length: 1001`r`n`r`n").Status -eq 413) 'oversize'
            Assert ((Send-Raw $server "PUT /.scenario/run1/evidence/other.zip HTTP/1.1`r`nHost: x`r`nContent-Length: 1`r`n`r`n").Status -eq 400) 'name without the RunId'
            Assert ((Send-Raw $server "PUT /.scenario/run1/evidence/run1-nolen.zip HTTP/1.1`r`nHost: x`r`n`r`n").Status -eq 411) 'no Content-Length'
            $short = Send-Raw $server "PUT /.scenario/run1/evidence/run1-short.zip HTTP/1.1`r`nHost: x`r`nContent-Length: 300`r`n`r`n" $package -SendBodyBytes 40
            Wait-LogEvent $server 'evidence-incomplete'
            Assert ($short.Status -ne 200) 'short body answered 200'
            Assert (-not [IO.File]::Exists((Join-Path $server.State 'evidence/run1-short.zip')) -and -not [IO.File]::Exists((Join-Path $server.State 'evidence/run1-short.zip.partial'))) 'short body was kept'
            Assert (-not [IO.File]::Exists((Join-Path $server.State 'evidence/run1-big.zip'))) 'oversize was kept'
        } finally { Assert (Stop-Server $server) 'server did not stop' }
    }

    Run 'bytesPerSecond slows the body and still sends every byte' {
        $server = Start-Server 'slow'
        try {
            Set-Program $server @(@{ path = 'r1/content/'; bytesPerSecond = 100 })
            $clock = [Diagnostics.Stopwatch]::StartNew()
            $response = Open-Request $server 'r1/content/payload.bin'
            $body = Read-Body $response 200
            $elapsed = $clock.Elapsed
            $response.Client.Dispose()
            Assert ($body.Length -eq 200 -and $body[199] -eq $server.Content[199]) 'slow body complete'
            Assert ($elapsed.TotalSeconds -ge 1.5) "200 bytes at 100 B/s took $($elapsed.TotalSeconds) s"
            Wait-LogEvent $server 'completed'
        } finally { [void](Stop-Server $server) }
    }
} finally {
    if ([IO.Directory]::Exists($tempRoot)) { Remove-Item -LiteralPath $tempRoot -Recurse -Force -ErrorAction SilentlyContinue }
}
Write-Host "s43b-lan-server offline: $script:executed executed, $($script:failed.Count) failed"
if ($script:failed.Count -gt 0) { exit 1 }
