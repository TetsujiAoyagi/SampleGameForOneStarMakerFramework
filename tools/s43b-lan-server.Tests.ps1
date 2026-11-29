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

function Start-Server([string]$Name) {
    $root = Join-Path $tempRoot "$Name/root"
    $state = Join-Path $tempRoot "$Name/state"
    [void][IO.Directory]::CreateDirectory((Join-Path $root 'r1/content'))
    [void][IO.Directory]::CreateDirectory((Join-Path $root '.origin/set'))
    [void][IO.Directory]::CreateDirectory($state)
    $content = [byte[]](0..199 | ForEach-Object { [byte]($_ % 251) })
    [IO.File]::WriteAllBytes((Join-Path $root 'r1/content/payload.bin'), $content)
    [IO.File]::WriteAllText((Join-Path $root 'r1/transport.json'), '{"files":[]}')
    [IO.File]::WriteAllText((Join-Path $root '.origin/set/target.json'), '{"head":true}')
    $psi = [Diagnostics.ProcessStartInfo]::new([Environment]::ProcessPath)
    foreach ($a in @('-NoProfile', '-File', $serverScript, '-Root', $root, '-StateDirectory', $state, '-MaxLifetimeSeconds', '300')) { $psi.ArgumentList.Add($a) }
    $psi.UseShellExecute = $false
    $process = [Diagnostics.Process]::Start($psi)
    Wait-File (Join-Path $state 'ready.json')
    $ready = Get-Content -Raw -LiteralPath (Join-Path $state 'ready.json') | ConvertFrom-Json
    return [pscustomobject]@{ Process=$process; State=$state; Root=$root; Port=[int]$ready.port; ReadyPid=[int]$ready.pid; Content=$content }
}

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
} finally {
    if ([IO.Directory]::Exists($tempRoot)) { Remove-Item -LiteralPath $tempRoot -Recurse -Force -ErrorAction SilentlyContinue }
}
Write-Host "s43b-lan-server offline: $script:executed executed, $($script:failed.Count) failed"
if ($script:failed.Count -gt 0) { exit 1 }
