<#
.SYNOPSIS
    S4-3b-4（LAN の取得が進まなくなった時に開発者が次の操作を分かるようにする）の 1 台の検証の case の列を実行する。
.DESCRIPTION
    S4-5b 以降、単位の Play で Title を押すと遷移前に残り全単位を要求し、取得失敗や 120 秒の期限切れで Title に留まる。
    押下後の要求・時刻・到達・失敗は各測定時点の結果として扱う。旧条件を取り直す場合は実測記録の head を使う。
    動作確認と判定 C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上で、1 台の PC の 2 つの checkout
    （X: 配る側の publish、Y: 取得する側の窓のある Editor）を使う。HANDOFF は docs/handoff/LAN_DISCONNECT_RECOVERY.md の §5.3
    （Phase D で削除した。commit 0927c20c の tree にある）。使い方は tools/Harness/README.md「1 台で LAN の取得の故障を当てる（S4-3b-4）」、
    行の契約は unity/Assets/Docs/Architecture/13-resource-system.md「単位の追加」の「待ちと失敗の Console の行」。

    PublishUnits（X）→ Prepare（Y）→ R1 → R2 → R3 → Cleanup。
      - PublishUnits: batch の Unity で単位に分けた revision を run の外部 root の units へ出す（S4-3b-2 の driver と同じ口）。
      - R1〜R3: case ごとに模擬の server（tools/s43b-lan-server.ps1）を loopback の空いた port で起こし、URL の接頭辞 /<名前>/ ごとに
        fault の規則を持たせる（起動の後に規則を変えない。プレイし直しは規則の無い接頭辞へ取得元を替える）。case ごとに新しい cache root。
      - 先読みの失敗: 先読みは索引の順に起動の組の外の最初の単位から始まる。その単位の最も大きい content の file を最初の 1 回だけ 503 で
        返して先読みを止め、「スタート」の時点で要求の組の単位が cache に無い形を作る（S4-3b-2 の U2 と同じ手）。記録は「スタート」の
        直前の installed の単位（installedBeforeStart）で、前提の確かめは判定の担当が行う。
      - R1: 起動の組の外の単位の content の file を、要求を読んだ後に応答せずに切る（closeBeforeHeaders）。失敗の行（人が読む行）を見たら
        Play を止め、停止から 60 秒の接続と staging/ を 1 秒ごとに取り、規則の無い接頭辞で同じ cache のまま Play し直して季節の Scene まで進む。
      - R2: 起動の組の外の単位の content の file を遅く送る（bytesPerSecond）。速さは -SlowBytesPerSecond、0 なら R1 の失敗の行の組の単位
        （無ければ起動の組の外の全ての単位）の content の bytes の和を 150 秒で送る値。季節の Scene の stable（または失敗の行）まで待つ。
      - R3（U11 の (bx)）: 止まる規則（応答の head の前、body の途中）に先読み・要求の組が当たっている間と、R1 の形の失敗の後に Play を
        止める（各 1 回）。止めた後の 60 秒の接続と staging/、規則の無い接頭辞での次の Play の季節の Scene を残す。
    各プレイは Editor.log の byte の位置を、Play の開始（logOffset）・停止の操作の直前（stopLogOffset）・次の Play の開始の直前
    （nextPlayLogOffset）で記録する（HANDOFF §5.3 の時点の読み方）。接続は Unity の PID が持つ、模擬の server の port への
    Established・CloseWait・FinWait1・FinWait2 の数。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §5.3 のとおりに行う。exit 0 は基盤の操作が全て通り、
    選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と - だけ）。
.PARAMETER Only
    走らせる case。
.PARAMETER DryRun
    Unity・server を使わない。checkout が既に用意されている時だけ使える。
.PARAMETER Commit
    対象の commit（implementation head）。判定 C では省かない。
.PARAMETER XCheckout
    配る側の検証用の checkout。省けば基盤が用意する。
.PARAMETER YCheckout
    取得する側の検証用の checkout。省けば基盤が用意する。
.PARAMETER SlowBytesPerSecond
    R2 の遅い転送の速さ（0 なら上の自動の値）。
.PARAMETER UnityRoot
    Unity の置き場（その下の <版>/Editor の実行 file を使う）。
.PARAMETER UnityExe
    Unity の実行 file（UnityRoot より優先）。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [string[]]$Only = @(),
    [switch]$DryRun,
    [string]$Commit = '',
    [string]$XCheckout = '',
    [string]$YCheckout = '',
    [long]$SlowBytesPerSecond = 0,
    [string]$UnityRoot = '',
    [string]$UnityExe = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

if ($RunId -notmatch '^[A-Za-z0-9-]+$') { throw "RunId は英数字と - だけ: $RunId" }

$purpose = 'spring-full'
$target = 'StandaloneWindows64-Player'
$deliverySettings = 'unity/UserSettings/OSMContentDelivery.json'
$originSettings = 'unity/UserSettings/OSMContentOrigin.json'
$selectionRecord = 'unity/UserSettings/OSMContentBaseSelection.json'
$searchSettings = 'unity/UserSettings/Search.settings'
$unitResultFile = 'artifacts/bs2b/batch/last-unit-result.json'
$headRelative = ".origin/$purpose/$target.json"
$unitBatch = 'SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run'
$probe = 'SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe'
$recordKey = 'OSM.PlayEntry.Record.v1'
$seasonScenes = @('InGameSession', 'Spring_Cell_0_4')
$titleTimeoutMs = 600000
$stepTimeoutMs = 120000
$prefetchTimeoutMs = 180000
# 失敗の行を待つ上限（要求ごとの期限は 30 秒で、1 単位に複数の要求があるので長めに取る）。
$failureTimeoutMs = 600000
# R2 の季節に入る待ち（遅い転送の下で要求の組が単位を取る）。
$slowSeasonTimeoutMs = 1800000
# 停止の後の収束の観測（HANDOFF §5.3。1 秒ごとに 60 秒）。
$settleSeconds = 60
$humanFailurePattern = '^\[ContentUnits\] Unit request failed \(batch \d+: [^)]*\):.*$'
$prefetchFailurePattern = '^\[ContentUnits\] supply batch=\d+ kind=Prefetch .*\bstate=Failed\b.*$'

function Read-Json([string]$Path) { return Get-Content -Raw -LiteralPath $Path | ConvertFrom-Json }
function Get-Sha256([string]$Path) { return (Get-FileHash -Algorithm SHA256 -LiteralPath $Path).Hash.ToLowerInvariant() }
function Save-Evidence([psobject]$Context, [string]$Name, [AllowNull()] [object]$Content = $null, [string]$Path = '') {
    if ($Context.DryRun) { return $null }
    if ($Path) {
        if (-not (Test-Path -LiteralPath $Path)) { return Save-ScenarioArtifact $Context -Name "$Name.missing.txt" -Content "not found: $Path" }
        return Save-ScenarioArtifact $Context -Name $Name -Path $Path
    }
    return Save-ScenarioArtifact $Context -Name $Name -Content $Content
}
function Save-Json([psobject]$Context, [string]$Name, [object]$Value) { [void](Save-Evidence $Context -Name $Name -Content (ConvertTo-Json -InputObject $Value -Depth 8)) }
function Save-SharedRead([psobject]$Context, [string]$Name, [string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $stream = [IO.FileStream]::new($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try { $text = [IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
    [void](Save-Evidence $Context -Name $Name -Content $text)
}

# ═══════════════════════ PublishUnits（X） ═══════════════════════

function Get-UnitsRoot([psobject]$Context) { return Get-ScenarioDirectory $Context -Purpose 'units' -PathOnly }

$publishUnits = {
    param($context)
    $summary = [ordered]@{ case=$context.Case }
    if ($context.DryRun) { return $summary }
    $x = $context.Roots['X']
    $units = Get-ScenarioDirectory $context -Purpose 'units'
    [void](Set-ScenarioFile $context -Checkout 'X' -Path $script:originSettings -Content (ConvertTo-Json -InputObject ([ordered]@{ originRoot=$units; lanBaseUrl='' })))
    $batch = Invoke-ScenarioBatch $context -Method $script:unitBatch -Arguments '-osmPurpose', $script:purpose -TimeoutMs 7200000 -KillOnTimeout
    $summary.status = $batch.Status; $summary.exitCode = $batch.ExitCode; $summary.forced = $batch.Forced; $summary.logPath = $batch.LogPath; $summary.root = $units
    [void](Save-Evidence $context -Name 'units-last-unit-result.json' -Path (Join-Path $x $script:unitResultFile))
    $headPath = Join-Path $units $script:headRelative
    [void](Save-Evidence $context -Name 'units-head.json' -Path $headPath)
    $revision = "$((Read-Json $headPath).revision)"
    $indexPath = Join-Path $units "$revision/revision.json"
    [void](Save-Evidence $context -Name 'units-revision.json' -Path $indexPath)
    $summary.revision = $revision
    $summary.indexSha256 = Get-Sha256 $indexPath
    [void](Reset-ScenarioFiles $context -Checkout 'X')
    Save-Json $context 'publish-units.json' $summary
    return $summary
}

function Get-UnitPlan([psobject]$Context) {
    # 索引から、起動の組（bootstrap とその祖先）、その外の単位（索引の順）、先読みが最初に取る単位の最も大きい content の file を読む。
    $units = Get-UnitsRoot $Context
    $revision = "$((Read-Json (Join-Path $units $script:headRelative)).revision)"
    $index = Read-Json (Join-Path $units "$revision/revision.json")
    $byName = @{}; foreach ($u in @($index.units)) { $byName["$($u.name)"] = $u }
    $bootstrap = [Collections.Generic.List[string]]::new()
    $cursor = "$($index.bootstrapUnit)"
    while ($cursor) { $bootstrap.Add($cursor); $cursor = "$($byName[$cursor].parent)" }
    $others = @(@($index.units) | Where-Object { $bootstrap -cnotcontains "$($_.name)" })
    if ($others.Count -eq 0) { throw '単位の索引に起動の組の外の単位がありません（fixture の不成立）' }
    $record = Read-Json (Join-Path $units "$($others[0].identity)/transport.json")
    $file = @($record.files | Sort-Object { [long]$_.size } -Descending)[0]
    return [pscustomobject]@{
        Root=$units; Revision=$revision; Bootstrap=@($bootstrap); Others=$others; ByName=$byName
        PrefetchFile="$($others[0].identity)/content/$($file.path)"
    }
}

# ═══════════════════════ Y ═══════════════════════

$readPlaying = 'return UnityEditor.EditorApplication.isPlaying.ToString();'
$readRecord = "return UnityEditor.SessionState.GetString(`"$recordKey`", `"`") + `"\n@@`" + UnityEditor.EditorApplication.timeSinceStartup.ToString(System.Globalization.CultureInfo.InvariantCulture);"
$entrySettingsTemplate = @'
var t = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntrySettings, SampleGame.DependOnAll.Editor");
var r = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryRoute, SampleGame.DependOnAll.Editor");
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
t.GetProperty("RunPurpose", f).SetValue(null, "__PURPOSE__");
t.GetProperty("Route", f).SetValue(null, System.Enum.Parse(r, "Built"));
return t.GetProperty("RunPurpose", f).GetValue(null) + "|" + t.GetProperty("Route", f).GetValue(null) + "|" + UnityEngine.Application.unityVersion;
'@

function Get-ProbeCode([string]$Call) { return "return $script:probe.$Call;" }
function Read-Probe([psobject]$Context, [psobject]$Session, [string]$Call) { return "$(Read-ScenarioEditor $Context $Session -Code (Get-ProbeCode $Call))" }

function Wait-Probe([psobject]$Context, [psobject]$Session, [string]$Call, [scriptblock]$Until, [int]$TimeoutMs, [int]$QuietMs = 0) {
    $observation = [ordered]@{ call=$Call; value=''; timedOut=$false; reason=''; utc='' }
    try {
        $observation.value = "$(Wait-ScenarioEditor $Context $Session -Code (Get-ProbeCode $Call) -TimeoutMs $TimeoutMs -QuietMs $QuietMs -Until {
            param($value)
            try { $json = "$value" | ConvertFrom-Json; return $null -ne $json -and [bool](& $Until $json) } catch { return $false }
        }.GetNewClosure())"
    }
    catch { $observation.timedOut = $true; $observation.reason = "$_"; $observation.value = Read-Probe $Context $Session $Call }
    $observation.utc = [DateTime]::UtcNow.ToString('o')
    return $observation
}

function Get-LogLength([psobject]$Session) {
    if (-not (Test-Path -LiteralPath $Session.LogPath)) { return 0L }
    return (Get-Item -LiteralPath $Session.LogPath).Length
}

function Read-LogText([psobject]$Session, [long]$Offset, [long]$End = -1) {
    if (-not (Test-Path -LiteralPath $Session.LogPath)) { return '' }
    $stream = [IO.FileStream]::new($Session.LogPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try {
        $start = [Math]::Min($Offset, $stream.Length)
        $stop = if ($End -lt 0) { $stream.Length } else { [Math]::Min($End, $stream.Length) }
        [void]$stream.Seek($start, [IO.SeekOrigin]::Begin)
        $buffer = [byte[]]::new([Math]::Max(0, $stop - $start))
        $read = 0
        while ($read -lt $buffer.Length) { $n = $stream.Read($buffer, $read, $buffer.Length - $read); if ($n -le 0) { break }; $read += $n }
        return [Text.Encoding]::UTF8.GetString($buffer, 0, $read)
    }
    finally { $stream.Dispose() }
}

function Wait-LogText([psobject]$Session, [long]$Offset, [string]$Pattern, [int]$TimeoutMs) {
    # Editor.log を eval を送らずに読む（Play の移行と取得の間）。Editor が終わったら抜ける。
    $result = [ordered]@{ line=$null; editorExited=$false; timedOut=$false; utc='' }
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($true) {
        $exited = $null -ne $Session.Handle -and $Session.Handle.WaitForExit(0)
        $match = [regex]::Match((Read-LogText $Session $Offset), $Pattern, [Text.RegularExpressions.RegexOptions]::Multiline)
        if ($match.Success) { $result.line = $match.Value.TrimEnd("`r"); break }
        if ($exited) { $result.editorExited = $true; break }
        if ([DateTime]::UtcNow -ge $deadline) { $result.timedOut = $true; break }
        Start-Sleep -Milliseconds 1000
    }
    $result.utc = [DateTime]::UtcNow.ToString('o')
    return $result
}

function Set-CacheRoot([psobject]$Context, [string]$Suffix = '') {
    # 外部 root を基盤に先に作らせる（印を置く）。cache root は -PathOnly なので、Unity が先に作ると印の無い外部 root になる。
    [void](Get-ScenarioDirectory $Context -Purpose 'run')
    # Suffix は R3 の停止点ごとの新しい cache root（停止点と直後の再 Play の 2 回だけが同じ root を使う）。
    $cacheRoot = Get-ScenarioDirectory $Context -Purpose "cache-$($Context.Case)-$($Context.Attempt.Number)$Suffix" -PathOnly
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $script:deliverySettings -Content (ConvertTo-Json -InputObject ([ordered]@{ cacheRoot=$cacheRoot; budget=10737418240 })))
    Write-ScenarioRecord $Context ([ordered]@{ step='cache'; cacheRoot=$cacheRoot })
    return $cacheRoot
}

function Set-Lan([psobject]$Context, [string]$Url) {
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $script:originSettings -Content (ConvertTo-Json -InputObject ([ordered]@{ lanBaseUrl=$Url })))
    Write-ScenarioRecord $Context ([ordered]@{ step='origins'; lanBaseUrl=$Url })
}

function Get-StagingListing([string]$CacheRoot) {
    $staging = Join-Path $CacheRoot 'staging'
    if (-not (Test-Path -LiteralPath $staging)) { return @() }
    return @(Get-ChildItem -LiteralPath $staging -Force | ForEach-Object { $_.Name })
}

function Get-InstalledListing([string]$CacheRoot) {
    $installed = Join-Path $CacheRoot 'installed'
    if (-not (Test-Path -LiteralPath $installed)) { return @() }
    return @(Get-ChildItem -LiteralPath $installed -Directory | ForEach-Object { $set = $_.Name; Get-ChildItem -LiteralPath $_.FullName -Directory | ForEach-Object { "$set/$($_.Name)" } })
}

function Get-ConnectionSample([psobject]$Session, [int]$Port) {
    # 模擬の server の port（loopback）へ Unity の PID が持つ接続。HANDOFF の I4 の数える状態だけを数える。
    # 一致する接続が無い時の ObjectNotFound だけを 0 件と読む。他の観測の失敗は countedUnity を null にして error を残す（0 件の証拠にしない）。
    try { $found = @(Get-NetTCPConnection -RemotePort $Port -ErrorAction Stop) }
    catch {
        if ("$($_.CategoryInfo.Category)" -ceq 'ObjectNotFound') { $found = @() }
        else { return [ordered]@{ all=@(); countedUnity=$null; error="$_" } }
    }
    $rows = @($found | Where-Object { $_.RemoteAddress -in '127.0.0.1', '::ffff:127.0.0.1' } | ForEach-Object {
        [ordered]@{ local="$($_.LocalAddress):$($_.LocalPort)"; remote="$($_.RemoteAddress):$($_.RemotePort)"; state="$($_.State)"; owner=[int]$_.OwningProcess } })
    $counted = @($rows | Where-Object { $_.owner -eq $Session.Pid -and $_.state -match '^(Established|CloseWait|FinWait1|FinWait2)$' })
    return [ordered]@{ all=$rows; countedUnity=$counted.Count; error='' }
}

# 模擬の server の 1 case の起動。sites は接頭辞ごとの規則（起動の後に変えない）。
function Start-MockServer([psobject]$Context, [object[]]$Sites) {
    $serveDir = Get-ScenarioDirectory $Context -Purpose "serve-$($Context.Case)-$($Context.Attempt.Number)"
    $state = Join-Path $serveDir 'state'
    [void][IO.Directory]::CreateDirectory($state)
    $sitesFile = Join-Path $serveDir 'sites.json'
    [IO.File]::WriteAllText($sitesFile, (ConvertTo-Json -InputObject @{ sites=@($Sites) } -Depth 8), [Text.UTF8Encoding]::new($false))
    [void](Save-Evidence $Context -Name 'sites.json' -Path $sitesFile)
    $server = Join-Path $Context.CheckoutRoot 'tools/s43b-lan-server.ps1'
    $mock = Start-ScenarioHelper $Context -Executable 'pwsh' -Arguments '-NoProfile', '-File', $server, '-SitesFile', $sitesFile, '-StateDirectory', $state,
        '-MaxLifetimeSeconds', '14400' -ReadyFile (Join-Path $state 'ready.json') -ReadyTimeoutMs 60000 -TimeoutMs 120000 -KillOnTimeout
    if ($null -eq $mock -or $null -eq $mock.Ready) { throw '模擬の server が ready になりませんでした' }
    $port = [int](("$($mock.Ready)" | ConvertFrom-Json).port)
    Write-ScenarioRecord $Context ([ordered]@{ step='mock-ready'; port=$port; pid=$mock.Pid })
    return [pscustomobject]@{ Port=$port; State=$state; Pid=$mock.Pid }
}

function Stop-MockServer([psobject]$Context, [psobject]$Mock) {
    [IO.File]::WriteAllText((Join-Path $Mock.State 'stop'), '')
    $deadline = [DateTime]::UtcNow.AddSeconds(60)
    while ((Get-CimInstance Win32_Process -Filter "ProcessId=$($Mock.Pid)") -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Seconds 1 }
    Save-SharedRead $Context 'mock-requests.jsonl' (Join-Path $Mock.State 'requests.jsonl')
}

function Get-MockUrl([psobject]$Mock, [string]$Prefix) { return "http://127.0.0.1:$($Mock.Port)/$Prefix/" }

function Wait-MockEvent([psobject]$Mock, [string]$Site, [string]$Event, [int]$After, [int]$TimeoutMs) {
    # 模擬の server の記録の、その接頭辞の event の行が After 件を超えるまで待つ（止まる規則に当たった事の印）。
    $path = Join-Path $Mock.State 'requests.jsonl'
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($true) {
        $rows = @()
        if (Test-Path -LiteralPath $path) {
            $stream = [IO.FileStream]::new($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
            try { $text = [IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
            $rows = @($text.Split("`n") | Where-Object { $_.Trim() } | ForEach-Object { $_ | ConvertFrom-Json } | Where-Object { "$($_.site)" -ceq $Site -and "$($_.event)" -ceq $Event })
        }
        if ($rows.Count -gt $After) { return [ordered]@{ found=$true; row=$rows[$After]; utc=[DateTime]::UtcNow.ToString('o') } }
        if ([DateTime]::UtcNow -ge $deadline) { return [ordered]@{ found=$false; utc=[DateTime]::UtcNow.ToString('o') } }
        Start-Sleep -Milliseconds 500
    }
}

function Read-MockRows([psobject]$Mock) {
    $path = Join-Path $Mock.State 'requests.jsonl'
    if (-not (Test-Path -LiteralPath $path)) { return @() }
    $stream = [IO.FileStream]::new($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try { $text = [IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
    return @($text.Split("`n") | Where-Object { $_.Trim() } | ForEach-Object { $_ | ConvertFrom-Json })
}

function Test-StallActive([psobject]$Mock, [System.Collections.IDictionary]$Stall) {
    # stall-start の行と同じ接頭辞・同じ client の接続に、後から終わりの event（client-closed・released・closed・completed）が無ければ、
    # その応答はまだ止まっている（取得の途中）。止まりが無通信の期限などで既に終わっていれば、取得の途中の停止の前提が崩れている。
    if (-not $Stall.found) { return $false }
    $rows = @(Read-MockRows $Mock)
    $start = -1
    for ($i = 0; $i -lt $rows.Count; $i++) {
        if ("$($rows[$i].site)" -ceq "$($Stall.row.site)" -and "$($rows[$i].remote)" -ceq "$($Stall.row.remote)" -and "$($rows[$i].event)" -ceq 'stall-start' -and "$($rows[$i].utc)" -ceq "$($Stall.row.utc)") { $start = $i; break }
    }
    if ($start -lt 0) { return $false }
    for ($i = $start + 1; $i -lt $rows.Count; $i++) {
        if ("$($rows[$i].site)" -ceq "$($Stall.row.site)" -and "$($rows[$i].remote)" -ceq "$($Stall.row.remote)" -and "$($rows[$i].event)" -cin 'client-closed', 'released', 'closed', 'completed') { return $false }
    }
    return $true
}

function Get-MockEventCount([psobject]$Mock, [string]$Site, [string]$Event) {
    $path = Join-Path $Mock.State 'requests.jsonl'
    if (-not (Test-Path -LiteralPath $path)) { return 0 }
    $stream = [IO.FileStream]::new($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try { $text = [IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
    return @($text.Split("`n") | Where-Object { $_.Trim() } | ForEach-Object { $_ | ConvertFrom-Json } | Where-Object { "$($_.site)" -ceq $Site -and "$($_.event)" -ceq $Event }).Count
}

function Enter-UnitPlay([psobject]$Context, [psobject]$Session, [string]$Name, [switch]$NoTitleWait) {
    # 単位の revision の Play ボタン。入口の最後の行まで eval を送らずに待ち、Title の stable を待つ。
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.EraseString(`"$script:recordKey`"); return `"erased`";")
    $offset = Get-LogLength $Session
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";')
    $entry = Wait-LogText $Session $offset '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|Blocked|StartupFailed)\b.*$' $script:titleTimeoutMs
    $play = [ordered]@{ name=$Name; logOffset=$offset; sentUtc=[DateTime]::UtcNow.ToString('o'); entryLine="$($entry.line)"; entryTimedOut=$entry.timedOut }
    if (-not $NoTitleWait -and "$($entry.line)" -match '\| record: state=EnteredPlay\b') {
        $play.title = Wait-Probe $Context $Session 'ReadScene("Title")' { param($j) $j.stable -and $j.hasRecord } $script:titleTimeoutMs 20000
    }
    return $play
}

function Send-TitleStart([psobject]$Context, [psobject]$Session, [System.Collections.IDictionary]$Play) {
    $ready = Wait-Probe $Context $Session 'ReadTitleStart()' { param($j) $j.titleStable -and $j.startButtonFound } $script:stepTimeoutMs
    $Play.titleStartReady = $ready
    if ($ready.timedOut) { return $false }
    # 「スタート」の直前の installed の単位（要求の組の単位が cache に無い前提の記録）。
    $Play.installedBeforeStart = Read-Probe $Context $Session 'ReadInstalledUnits()'
    $Play.startLogOffset = Get-LogLength $Session
    $sent = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'SendTitleStart()')
    $Play.titleStart = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)"; utc=[DateTime]::UtcNow.ToString('o') }
    return $true
}

function Wait-Season([psobject]$Context, [psobject]$Session, [System.Collections.IDictionary]$Play, [int]$TimeoutMs) {
    # 季節の Scene が stable になるか、Editor.log に人が読む失敗の行が出るまで読む（失敗の後は待っても入らない）。
    $Play.scenes = [Collections.Generic.List[object]]::new()
    foreach ($scene in $script:seasonScenes) {
        $call = "ReadScene(`"$scene`")"
        $observation = [ordered]@{ call=$call; value=''; timedOut=$false; utc='' }
        $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
        while ($true) {
            $observation.value = Read-Probe $Context $Session $call
            $stable = $false
            try { $stable = [bool]("$($observation.value)" | ConvertFrom-Json).stable } catch { $stable = $false }
            if ($stable) { break }
            $failure = [regex]::Match((Read-LogText $Session $Play.logOffset), $script:humanFailurePattern, [Text.RegularExpressions.RegexOptions]::Multiline)
            if ($failure.Success) { $Play.requestFailed = $failure.Value.TrimEnd("`r"); break }
            if ([DateTime]::UtcNow -ge $deadline) { $observation.timedOut = $true; break }
            Start-Sleep -Milliseconds 1000
        }
        $observation.utc = [DateTime]::UtcNow.ToString('o')
        $Play.scenes.Add($observation)
        if ($Play.Contains('requestFailed') -or $observation.timedOut) { break }
    }
}

function Stop-PlayAndSettle([psobject]$Context, [psobject]$Session, [System.Collections.IDictionary]$Play, [string]$CacheRoot, [int]$Port) {
    # Play を止める直前の Editor.log の位置を記録し、止める操作の後 60 秒、1 秒ごとに接続と staging/ を取る（最後の値で判定する）。
    $Play.stopLogOffset = Get-LogLength $Session
    $clock = [Diagnostics.Stopwatch]::StartNew()
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
    $Play.stopSentUtc = [DateTime]::UtcNow.ToString('o')
    # 標本は停止の操作の後の Stopwatch の ms で 1 秒ごとの目標の時刻に取り、60 秒を超えた標本は取らない（最後の値が期限の内に在る）。
    $samples = [Collections.Generic.List[object]]::new()
    for ($i = 1; $i -le $script:settleSeconds; $i++) {
        $wait = $i * 1000 - $clock.ElapsedMilliseconds
        if ($wait -gt 0) { Start-Sleep -Milliseconds $wait }
        $connections = Get-ConnectionSample $Session $Port
        $staging = @(Get-StagingListing $CacheRoot)
        $ms = $clock.ElapsedMilliseconds
        if ($ms -gt $script:settleSeconds * 1000) { break }
        $samples.Add([ordered]@{ second=$i; ms=$ms; connections=$connections; staging=$staging })
    }
    $Play.settle = $samples
    $Play.settleLast = if ($samples.Count -gt 0) { $samples[$samples.Count - 1] } else { $null }
    # 収束した時刻: その標本から最後まで、接続の観測が成り立ち（error なし）0 件で、staging/ が空だった最初の標本の ms（無ければ null）。
    $Play.settledAtMs = $null
    for ($i = $samples.Count - 1; $i -ge 0; $i--) {
        $sample = $samples[$i]
        if ($null -eq $sample.connections.countedUnity -or $sample.connections.countedUnity -ne 0 -or @($sample.staging).Count -ne 0) { break }
        $Play.settledAtMs = $sample.ms
    }
    try { [void](Wait-ScenarioEditor $Context $Session -Code $script:readPlaying -Until { param($v) $v -ceq 'False' } -QuietMs 10000 -TimeoutMs 600000) }
    catch { $Play.exitNotConfirmed = "$_" }
}

function Close-Play([psobject]$Context, [psobject]$Session, [System.Collections.IDictionary]$Play, [string]$CacheRoot) {
    $Play.installed = Read-Probe $Context $Session 'ReadInstalledUnits()'
    $Play.installedListing = @(Get-InstalledListing $CacheRoot)
    [void](Save-Evidence $Context -Name "$($Play.name)-play-record.txt" -Content "$(Read-ScenarioEditor $Context $Session -Code $script:readRecord)")
    if ("$(Read-ScenarioEditor $Context $Session -Code $script:readPlaying)" -ceq 'True') {
        [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
        try { [void](Wait-ScenarioEditor $Context $Session -Code $script:readPlaying -Until { param($v) $v -ceq 'False' } -QuietMs 10000 -TimeoutMs 600000) }
        catch { $Play.exitNotConfirmed = "$_" }
    }
}

function Invoke-Outage([psobject]$Context, [scriptblock]$Steps) {
    # 新しい cache root を置いて Editor を起こし、手順を走らせ、Editor を止める。Editor.log の全体を証拠に残す。
    $summary = [ordered]@{ case=$Context.Case }
    $cacheRoot = Set-CacheRoot $Context
    $summary.cacheRoot = $cacheRoot
    $session = $null
    try {
        $session = Start-ScenarioEditor $Context -KillOnTimeout
        $summary.editorPid = $session.Pid
        $summary.entrySettings = "$(Read-ScenarioEditor $Context $session -Code $script:entrySettingsTemplate.Replace('__PURPOSE__', $script:purpose))"
        & $Steps $session $summary $cacheRoot
    }
    finally {
        foreach ($relative in $script:deliverySettings, $script:originSettings, $script:selectionRecord) {
            $path = Join-Path $Context.Roots['Y'] $relative
            if (Test-Path -LiteralPath $path) { [void](Save-Evidence $Context -Name ('Y-' + [IO.Path]::GetFileName($relative)) -Path $path) }
        }
        if ($null -ne $session) {
            [void](Save-Evidence $Context -Name 'editor-log.txt' -Content (Read-LogText $session 0))
            $exit = Stop-ScenarioEditor $Context $session
            $summary.editorExitCode = $exit.ExitCode
            $summary.editorForced = $exit.Forced
        }
        Save-Json $Context 'case.json' $summary
    }
    return $summary
}

function New-Site([psobject]$Plan, [string]$Prefix, [object[]]$Rules) { return @{ prefix=$Prefix; root=$Plan.Root; rules=@($Rules) } }
function Get-FailOnce([psobject]$Plan) { return @{ path=$Plan.PrefetchFile; status=503; times=1 } }
function Get-OtherRules([psobject]$Plan, [hashtable]$Fault) {
    return @($Plan.Others | ForEach-Object { $rule = @{ path="$($_.identity)/content/" }; foreach ($key in $Fault.Keys) { $rule[$key] = $Fault[$key] }; $rule })
}

function Invoke-FailurePlay([psobject]$Context, [psobject]$Session, [psobject]$Mock, [string]$Prefix, [string]$Name, [string]$CacheRoot) {
    # 先読みの失敗の後に「スタート」を送り、要求の組の人が読む失敗の行まで待ち、Play を止めて 60 秒を観測する（R1・R3 の失敗の後）。
    Set-Lan $Context (Get-MockUrl $Mock $Prefix)
    $play = Enter-UnitPlay $Context $Session $Name
    $play.prefetchFailure = Wait-LogText $Session $play.logOffset $script:prefetchFailurePattern $script:prefetchTimeoutMs
    if (Send-TitleStart $Context $Session $play) {
        $play.failureLine = Wait-LogText $Session $play.startLogOffset $script:humanFailurePattern $script:failureTimeoutMs
    }
    Stop-PlayAndSettle $Context $Session $play $CacheRoot $Mock.Port
    Close-Play $Context $Session $play $CacheRoot
    return $play
}

function Invoke-CleanPlay([psobject]$Context, [psobject]$Session, [psobject]$Mock, [string]$Prefix, [string]$Name, [string]$CacheRoot, [int]$TimeoutMs) {
    # 規則の無い接頭辞（または遅い転送）で Play し、「スタート」から季節の Scene の stable まで待つ。
    Set-Lan $Context (Get-MockUrl $Mock $Prefix)
    $play = Enter-UnitPlay $Context $Session $Name
    if (Send-TitleStart $Context $Session $play) { Wait-Season $Context $Session $play $TimeoutMs }
    Close-Play $Context $Session $play $CacheRoot
    return $play
}

$prepare = {
    param($context)
    $summary = [ordered]@{ case=$context.Case }
    if ($context.DryRun) { return $summary }
    # Search の起動時の索引を止める（Play の後に走ると UnityEditor.Search の例外が記録器に入る。S4-3b-2 と同じ）。
    [void](Set-ScenarioFile $context -Checkout 'Y' -Path $script:searchSettings -Content "indexOnEditorStartup = false`n")
    $plan = Get-UnitPlan $context
    $summary.plan = [ordered]@{ revision=$plan.Revision; bootstrap=$plan.Bootstrap; others=@($plan.Others | ForEach-Object { [ordered]@{ name="$($_.name)"; identity="$($_.identity)"; contentBytes=[long]$_.contentBytes } }); prefetchFile=$plan.PrefetchFile }
    Save-Json $context 'prepare.json' $summary
    return $summary
}

$r1 = {
    param($context)
    if ($context.DryRun) { return [ordered]@{ case=$context.Case } }
    $plan = Get-UnitPlan $context
    $mock = Start-MockServer $context @(
        (New-Site $plan 'R1' (@(Get-FailOnce $plan) + (Get-OtherRules $plan @{ closeBeforeHeaders=$true })))
        (New-Site $plan 'R1n' @()))
    try {
        return Invoke-Outage $context {
            param($session, $summary, $cacheRoot)
            $summary.port = $mock.Port
            $failed = Invoke-FailurePlay $context $session $mock 'R1' 'R1' $cacheRoot
            $failed.nextPlayLogOffset = Get-LogLength $session
            $summary.failedPlay = $failed
            $summary.nextPlay = Invoke-CleanPlay $context $session $mock 'R1n' 'R1-next' $cacheRoot $script:stepTimeoutMs
        }
    }
    finally { Stop-MockServer $context $mock }
}

function Get-SlowRate([psobject]$Context, [psobject]$Plan) {
    if ($script:SlowBytesPerSecond -gt 0) { return [pscustomobject]@{ Rate=$script:SlowBytesPerSecond; Basis='parameter'; Units=@() } }
    # R1 の失敗の行の組の単位（無ければ起動の組の外の全ての単位）の content の bytes の和を 150 秒で送る。
    $names = @($Plan.Others | ForEach-Object { "$($_.name)" })
    $basis = 'all-others'
    $r1Case = Join-Path $Context.RunRoot 'evidence/R1'
    if (Test-Path -LiteralPath $r1Case) {
        $case = @(Get-ChildItem -LiteralPath $r1Case -Recurse -File -Filter 'case.json' | Sort-Object FullName | Select-Object -Last 1)
        if ($case.Count -eq 1) {
            $line = "$((Read-Json $case[0].FullName).failedPlay.failureLine.line)"
            $match = [regex]::Match($line, '\(batch \d+: ([^)]*)\)')
            if ($match.Success) { $names = @($match.Groups[1].Value.Split(',')); $basis = 'R1-batch' }
        }
    }
    $bytes = [long](@($names | ForEach-Object { [long]$Plan.ByName[$_].contentBytes }) | Measure-Object -Sum).Sum
    return [pscustomobject]@{ Rate=[long][Math]::Max(1, [Math]::Ceiling($bytes / 150.0)); Basis=$basis; Units=$names }
}

$r2 = {
    param($context)
    if ($context.DryRun) { return [ordered]@{ case=$context.Case } }
    $plan = Get-UnitPlan $context
    $rate = Get-SlowRate $context $plan
    $mock = Start-MockServer $context @((New-Site $plan 'R2' (@(Get-FailOnce $plan) + (Get-OtherRules $plan @{ bytesPerSecond=$rate.Rate }))))
    try {
        return Invoke-Outage $context {
            param($session, $summary, $cacheRoot)
            $summary.port = $mock.Port
            $summary.slow = [ordered]@{ bytesPerSecond=$rate.Rate; basis=$rate.Basis; units=$rate.Units }
            Set-Lan $context (Get-MockUrl $mock 'R2')
            $play = Enter-UnitPlay $context $session 'R2'
            $play.prefetchFailure = Wait-LogText $session $play.logOffset $script:prefetchFailurePattern $script:prefetchTimeoutMs
            if (Send-TitleStart $context $session $play) { Wait-Season $context $session $play $script:slowSeasonTimeoutMs }
            Close-Play $context $session $play $cacheRoot
            $summary.play = $play
        }
    }
    finally { Stop-MockServer $context $mock }
}

$r3 = {
    param($context)
    if ($context.DryRun) { return [ordered]@{ case=$context.Case } }
    $plan = Get-UnitPlan $context
    $stallHead = @{ stallBeforeHeaders=$true }
    $stallBody = @{ stallAfterBytes=1 }
    $sites = @(
        (New-Site $plan 'R3ph' @(@{ path=$plan.PrefetchFile; stallBeforeHeaders=$true }))
        (New-Site $plan 'R3pb' @(@{ path=$plan.PrefetchFile; stallAfterBytes=1 }))
        (New-Site $plan 'R3rh' (@(Get-FailOnce $plan) + (Get-OtherRules $plan $stallHead)))
        (New-Site $plan 'R3rb' (@(Get-FailOnce $plan) + (Get-OtherRules $plan $stallBody)))
        (New-Site $plan 'R3f' (@(Get-FailOnce $plan) + (Get-OtherRules $plan @{ closeBeforeHeaders=$true })))
        (New-Site $plan 'R3n' @()))
    $mock = Start-MockServer $context $sites
    try {
        return Invoke-Outage $context {
            param($session, $summary, $cacheRoot)
            $summary.port = $mock.Port
            $summary.stops = [Collections.Generic.List[object]]::new()
            foreach ($point in @(
                    @{ name='R3-prefetch-head'; prefix='R3ph'; request=$false }
                    @{ name='R3-prefetch-body'; prefix='R3pb'; request=$false }
                    @{ name='R3-request-head'; prefix='R3rh'; request=$true }
                    @{ name='R3-request-body'; prefix='R3rb'; request=$true }
                    @{ name='R3-after-failure'; prefix='R3f'; failure=$true })) {
                # 停止点ごとに新しい cache root（前の停止点の再 Play が入れた単位で、後の停止点の故障が当たらなくなるのを防ぐ）。
                $cacheRoot = Set-CacheRoot $context "-$($point.prefix)"
                $entry = [ordered]@{ name=$point.name; prefix=$point.prefix; cacheRoot=$cacheRoot; installedAtStart=@(Get-InstalledListing $cacheRoot) }
                if ($point.Contains('failure')) { $entry.stopped = Invoke-FailurePlay $context $session $mock $point.prefix $point.name $cacheRoot }
                else {
                    Set-Lan $context (Get-MockUrl $mock $point.prefix)
                    # 先読みの停止点は Title の静穏の待ちを挟まずに止まりを待つ（待つ間に無通信の期限で止まりが終わりうる）。
                    $play = Enter-UnitPlay $context $session $point.name -NoTitleWait:(-not $point.request)
                    $before = 0
                    if ($point.request) {
                        $play.prefetchFailure = Wait-LogText $session $play.logOffset $script:prefetchFailurePattern $script:prefetchTimeoutMs
                        $before = Get-MockEventCount $mock $point.prefix 'stall-start'
                        [void](Send-TitleStart $context $session $play)
                    }
                    # 止まる規則に当たった（模擬の server の stall-start）後、その応答がまだ止まっている時だけ Play を止めて 60 秒を観測する。
                    $play.stall = Wait-MockEvent $mock $point.prefix 'stall-start' $before $script:failureTimeoutMs
                    $play.stallActiveAtStop = Test-StallActive $mock $play.stall
                    if ($play.stallActiveAtStop) { Stop-PlayAndSettle $context $session $play $cacheRoot $mock.Port }
                    else { $play.precondition = 'stall-not-active: 止まりが無いか既に終わっていたので、取得の途中の停止として観測していない' }
                    Close-Play $context $session $play $cacheRoot
                    $entry.stopped = $play
                }
                $entry.stopped.nextPlayLogOffset = Get-LogLength $session
                $entry.next = Invoke-CleanPlay $context $session $mock 'R3n' "$($point.name)-next" $cacheRoot $script:stepTimeoutMs
                $summary.stops.Add($entry)
            }
        }
    }
    finally { Stop-MockServer $context $mock }
}

$cleanup = {
    param($context)
    [void](Reset-ScenarioFiles $context -Checkout 'X')
    [void](Reset-ScenarioFiles $context -Checkout 'Y')
    [void](Remove-ScenarioDirectories $context)
    return @{ cleaned=$true }
}

# ─── scenario の組み立て ───

$scenario = New-Scenario -Name 's43b4' -Checkout 'X', 'Y' -UnityRoot $UnityRoot -UnityExe $UnityExe
Add-ScenarioCase $scenario -Name 'PublishUnits' -Checkout 'X' -Body $publishUnits
Add-ScenarioCase $scenario -Name 'Prepare' -Checkout 'Y' -Body $prepare
Add-ScenarioCase $scenario -Name 'R1' -Checkout 'Y' -Body $r1
Add-ScenarioCase $scenario -Name 'R2' -Checkout 'Y' -Body $r2
Add-ScenarioCase $scenario -Name 'R3' -Checkout 'Y' -Body $r3
Add-ScenarioCase $scenario -Name 'Cleanup' -Body $cleanup
$checkoutRoots = @{}
if ($XCheckout) { $checkoutRoots.X = $XCheckout }
if ($YCheckout) { $checkoutRoots.Y = $YCheckout }

$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[$($scenario.Name)] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
