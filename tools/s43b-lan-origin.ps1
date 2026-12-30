<#
.SYNOPSIS
    S4-3b（LAN の取得元）の実 Editor の検証（E 系列）の case の列を実行する。
.DESCRIPTION
    動作確認と Phase C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s43b` で、
    checkout X（batch で publish する）と checkout Y（模擬の LAN の server から取得し、Play する。別の Library）を使い、
    HANDOFF §5 の順で S0・P1・L1・L2・L3・L4・L5・L6・Cleanup を走らせる。
    模擬の LAN の server（tools/s43b-lan-server.ps1）は Y を使う case の body が補助の process として起動し、ready の file の port で
    lanBaseUrl を書き、case の終わりに stop の file を書いて終わらせる（終了は基盤が確かめる）。fault の中身は server の program の file に書き、
    fault を入れる時点は Wait-ScenarioEditor で取得の進捗を読んで決める。
    この file が持つのは S4-3b に固有の物だけ: case の列、設定の file、fixture、server の program、eval の code、保存する証拠。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §2.4 と §5 のとおりに行う。
    期待値は P1 の last-result.json と transport.json から導き、取得の結果から導かない。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
    E 系列の証拠は同じ PC の loopback の模擬の server の物で、実の 2 台の間の LAN の証拠ではない。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。
.PARAMETER Only
    走らせる case（既定は全て）。続けてよいのは止まった case 以降。
.PARAMETER DryRun
    Unity と server を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Commit
    対象の commit（implementation head）。省くと driver のある checkout の HEAD になるので、判定 C では省かない。
.PARAMETER XRoot
    checkout X（登録した検証用の checkout）。省けば基盤が用意する。
.PARAMETER YRoot
    checkout Y（X と別の検証用の checkout、別の Library）。省けば基盤が用意する。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [string[]]$Only = @(),
    [switch]$DryRun,
    [string]$Commit = '',
    [string]$XRoot = '',
    [string]$YRoot = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

$purpose = 'spring-full'
$target = 'StandaloneWindows64-Player'
$deliverySettings = 'unity/UserSettings/OSMContentDelivery.json'
$originSettings = 'unity/UserSettings/OSMContentOrigin.json'
$selectionRecord = 'unity/UserSettings/OSMContentBaseSelection.json'
$variantSettings = 'unity/UserSettings/OneStarMaker/DeveloperVariantSettings.asset'
$transportRelative = 'artifacts/bs2b/transport'
$headRelative = ".origin/$purpose/$target.json"
$acquireType = 'typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly.GetType("OneStarMaker.Editor.Play.ContentAcquireLauncher", true)'
$acquireFlags = '(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)'
$acquire = @{
    Start = "$acquireType.GetMethod(`"Start`", $acquireFlags, null, System.Type.EmptyTypes, null).Invoke(null, null)"
    Cancel = "$acquireType.GetMethod(`"Cancel`", $acquireFlags, null, System.Type.EmptyTypes, null).Invoke(null, null)"
    IsRunning = "((bool)$acquireType.GetProperty(`"IsRunning`", $acquireFlags).GetValue(null))"
    LastOperation = "$acquireType.GetProperty(`"LastOperation`", $acquireFlags).GetValue(null)"
    LastResultJson = "((string)$acquireType.GetProperty(`"LastResultJson`", $acquireFlags).GetValue(null))"
    ProgressJson = "((string)$acquireType.GetProperty(`"ProgressJson`", $acquireFlags).GetValue(null))"
}
$recordKey = 'OSM.PlayEntry.Record.v1'
# 止める位置（bytes）。止める content の file は、これより大きい物を P1 の transport.json から選ぶ。
$stallBytes = 65536

# ─── eval の code（製品の public static の入口、EditorApplication、SessionState、入口の設定の setter の reflection だけ） ───

$entrySettingsCode = @"
var t = System.Type.GetType("OneStarMaker.Editor.Play.PlayEntrySettings, OneStarMaker.Editor");
var r = System.Type.GetType("OneStarMaker.Editor.Play.PlayEntryRoute, OneStarMaker.Editor");
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
t.GetProperty("RunPurpose", f).SetValue(null, "$purpose");
t.GetProperty("Route", f).SetValue(null, System.Enum.Parse(r, "Built"));
return t.GetProperty("RunPurpose", f).GetValue(null) + "|" + t.GetProperty("Route", f).GetValue(null);
"@
# 走っているか・直近の番号・進捗の JSON を同じ応答で返す（観測の成立の前提を同じ応答で残す）。
$readState = "return $($acquire.IsRunning) + `"|`" + $($acquire.LastOperation) + `"|`" + $($acquire.ProgressJson).Replace(`"\n`", `"`").Replace(`"\r`", `"`");"
$readResult = "return $($acquire.LastResultJson);"
$readRecord = "return UnityEditor.SessionState.GetString(`"$recordKey`", `"`") + `"\n@@`" + UnityEditor.EditorApplication.timeSinceStartup.ToString(System.Globalization.CultureInfo.InvariantCulture);"
$readPlaying = 'return UnityEditor.EditorApplication.isPlaying.ToString();'
# 観測の eval は、同じ応答の先頭に「走っているか|進捗の JSON（operation を含む）」を返す（§5 の観測の成立 F5）。
# 状態は観測の操作（Inspect・Play）の前に読む。
$stateFirst = @"
var state = $($acquire.IsRunning) + "|" + $($acquire.ProgressJson).Replace("\n", "").Replace("\r", "");
"@
# Inspect の失敗は失敗の code と message を残す（同じ message の Busy と LockUnavailable を区別する。AC5 (a)）。
$inspectBody = @'
string inspect;
try { new OneStarMaker.Runtime.BuildContent.Distribution.ContentCacheStore(@"__CACHE__").Inspect(); inspect = "ok"; }
catch (OneStarMaker.Runtime.BuildContent.Distribution.ContentDeliveryException e) { inspect = "failed:" + e.Code + ":" + e.Message; }
catch (System.Exception e) { inspect = "failed:" + e.GetType().FullName + ":" + e.Message; }
'@
# 形: 走っているか|進捗の JSON|Inspect（ok か failed:<code>:<message>）|時刻
$inspectTemplate = $stateFirst + "`n" + $inspectBody + "`n" + @'
return state + "|" + inspect + "|" + System.DateTime.UtcNow.ToString("o");
'@
# (d) の 1 つの eval: 状態と Inspect を読み、同じ eval で Play を送る。形: 走っているか|進捗の JSON|Inspect|時刻
$runningInspectPlayTemplate = $stateFirst + "`n" + $inspectBody + "`n" + @"
UnityEditor.SessionState.EraseString("$recordKey");
UnityEditor.EditorApplication.EnterPlaymode();
return state + "|" + inspect + "|" + System.DateTime.UtcNow.ToString("o");
"@
# 形: 走っているか|進捗の JSON|時刻
$runningPlay = $stateFirst + "`n" + @"
UnityEditor.SessionState.EraseString("$recordKey");
UnityEditor.EditorApplication.EnterPlaymode();
return state + "|" + System.DateTime.UtcNow.ToString("o");
"@
$cancelCode = "var sent = System.DateTime.UtcNow.ToString(`"o`"); $($acquire.Cancel); return sent;"
# server の requests.jsonl の読み。server が書いている間も開けるよう、読み・書きの共有を許して開く
# （書きを拒んで開くと、その間の server の記録の行が欠ける。動作確認の D3）。
$readFileTemplate = @'
if (!System.IO.File.Exists(@"__PATH__")) return "";
using (var file = new System.IO.FileStream(@"__PATH__", System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite | System.IO.FileShare.Delete))
using (var reader = new System.IO.StreamReader(file)) return reader.ReadToEnd();
'@
$directorPrelude = @'
var init = System.Type.GetType("SampleGame.DependOnAll.AppInitializer, SampleGame.DependOnAll").GetField("s_instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
if (init == null) return "";
System.Reflection.FieldInfo field = null;
for (var type = init.GetType(); type != null && field == null; type = type.BaseType) field = type.GetField("_sceneDirector", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var director = field.GetValue(init);
if (director == null) return "";
'@
$readTitleLoad = $directorPrelude + @'
var record = director.GetType().GetMethod("GetContentLoadRecord").Invoke(director, new object[] { "Title" });
if (record == null) return "";
var candidate = record.GetType().GetProperty("Candidate").GetValue(record);
var identity = candidate.GetType().GetProperty("Identity").GetValue(candidate);
var ct = candidate.GetType();
return identity.GetType().GetProperty("Revision").GetValue(identity) + "|" + identity.GetType().GetProperty("Digest").GetValue(identity)
    + "|" + ct.GetProperty("SourceKind").GetValue(candidate) + "|" + ct.GetProperty("ProviderId").GetValue(candidate) + "|" + ct.GetProperty("AcceptanceBasis").GetValue(candidate);
'@

# ─── 設定と証拠 ───

function Save-Evidence([psobject]$Context, [string]$Name, [AllowNull()] [object]$Content = $null, [string]$Path = '') {
    # -DryRun では基盤の関数が値を返さないので、証拠を残さない（空の値を証拠と取り違えない）。
    if ($Context.DryRun) { return $null }
    if ($Path) { return Save-ScenarioArtifact $Context -Name $Name -Path $Path }
    return Save-ScenarioArtifact $Context -Name $Name -Content $Content
}

function Get-Purpose([psobject]$Context, [string]$Name) {
    # 試行ごとの状態（cache root と server の状態）は、case 名と試行の番号を含む用途の名前にする（-Only の続きで引き継がない）。
    return "$Name-$($Context.Case)-$($Context.Attempt.Number)"
}

function Set-CacheRoot([psobject]$Context, [string]$Name) {
    $cacheRoot = Get-ScenarioDirectory $Context -Purpose (Get-Purpose $Context "cache-$Name") -PathOnly
    $path = Join-Path $Context.Roots['Y'] $deliverySettings
    $settings = if (Test-Path -LiteralPath $path) { Get-Content -Raw -LiteralPath $path | ConvertFrom-Json -AsHashtable } else { @{} }
    $settings.cacheRoot = $cacheRoot
    $settings.budget = 10737418240
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $deliverySettings -Content ($settings | ConvertTo-Json -Depth 4))
    Write-ScenarioRecord $Context @{ step='cache'; name=$Name; cacheRoot=$cacheRoot }
    return $cacheRoot
}

function Set-Origins([psobject]$Context, [string]$LocalRoot, [string]$LanBaseUrl) {
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $originSettings -Content (ConvertTo-Json -InputObject @{ originRoot=$LocalRoot; lanBaseUrl=$LanBaseUrl }))
    Write-ScenarioRecord $Context @{ step='origins'; originRoot=$LocalRoot; lanBaseUrl=$LanBaseUrl }
}

function Get-Fixture([psobject]$Context, [string]$Name) { return Get-ScenarioDirectory $Context -Purpose "fixture-$Name" -PathOnly }

function Get-CacheListing([string]$CacheRoot) {
    $listing = [ordered]@{ installed=@(); staging=@() }
    $installed = Join-Path $CacheRoot 'installed'
    if (Test-Path -LiteralPath $installed) {
        $listing.installed = @(Get-ChildItem -LiteralPath $installed -Directory | ForEach-Object {
            $set = $_.Name
            Get-ChildItem -LiteralPath $_.FullName -Directory | ForEach-Object {
                $receipt = Join-Path $_.FullName 'receipt.json'
                $digest = if (Test-Path -LiteralPath $receipt) { "$((Get-Content -Raw -LiteralPath $receipt | ConvertFrom-Json).manifestSha256)" } else { '' }
                [ordered]@{ name="$set/$($_.Name)"; receiptDigest=$digest }
            }
        })
    }
    $staging = Join-Path $CacheRoot 'staging'
    if (Test-Path -LiteralPath $staging) { $listing.staging = @(Get-ChildItem -LiteralPath $staging -Directory | ForEach-Object { $_.Name }) }
    return $listing
}

function Save-Cache([psobject]$Context, [string]$CacheRoot, [string]$Point) {
    if ($Context.DryRun) { return }
    [void](Save-Evidence $Context -Name "$Point-cache.json" -Content (ConvertTo-Json -InputObject (Get-CacheListing $CacheRoot) -Depth 5))
}

function Get-Manifest([psobject]$Context) {
    # P1 の publish の transport.json（期待値の導出と、止める file の選択に使う）。
    $resultPath = Join-Path $Context.Roots['X'] 'artifacts/bs2b/batch/last-result.json'
    $result = Get-Content -Raw -LiteralPath $resultPath | ConvertFrom-Json
    $manifest = Get-Content -Raw -LiteralPath (Join-Path "$($result.publishPath)" 'transport.json') | ConvertFrom-Json
    return [pscustomobject]@{ Revision="$($manifest.revision)"; Files=@($manifest.files) }
}

function Get-StallFile([psobject]$Context, [int]$Index) {
    # 止める位置より大きい content の file の、Index 番目（0 始まり）。無ければ fixture の不成立で止まる。
    $manifest = Get-Manifest $Context
    $large = @($manifest.Files | Where-Object { [long]$_.size -gt $stallBytes })
    if ($large.Count -le $Index) { throw "P1 の transport.json に $stallBytes bytes より大きい content の file が $($Index + 1) 個ありません（fixture の不成立）" }
    return "$($manifest.Revision)/content/$($large[$Index].path)"
}

# ─── 模擬の LAN の server ───

function Start-LanServer([psobject]$Context, [string]$Name, [string]$Root) {
    $state = Get-ScenarioDirectory $Context -Purpose (Get-Purpose $Context "srv-$Name")
    $script_ = Join-Path $Context.CheckoutRoot 'tools/s43b-lan-server.ps1'
    $helper = Start-ScenarioHelper $Context -Executable 'pwsh' -Arguments '-NoProfile', '-File', $script_, '-Root', $Root, '-StateDirectory', $state, '-MaxLifetimeSeconds', '1800' `
        -ReadyFile (Join-Path $state 'ready.json') -ReadyTimeoutMs 60000 -TimeoutMs 120000 -KillOnTimeout
    $server = [pscustomobject]@{ Name=$Name; State=$state; Root=$Root; Port=0; Url='' }
    if ($Context.DryRun) { return $server }
    if ($null -eq $helper -or $null -eq $helper.Ready) { throw "模擬の server（$Name）が ready になりませんでした" }
    $server.Port = [int]($helper.Ready | ConvertFrom-Json).port
    $server.Url = "http://127.0.0.1:$($server.Port)/"
    Write-ScenarioRecord $Context @{ step='server'; name=$Name; root=$Root; port=$server.Port; state=$state }
    return $server
}

function Set-Program([psobject]$Context, [psobject]$Server, [object[]]$Rules) {
    if ($Context.DryRun) { return }
    $json = ConvertTo-Json -InputObject @{ rules=@($Rules) } -Depth 4
    [IO.File]::WriteAllText((Join-Path $Server.State 'program.json'), $json, [Text.UTF8Encoding]::new($false))
    Write-ScenarioRecord $Context @{ step='program'; server=$Server.Name; program=$json }
}

function Unblock-Server([psobject]$Context, [psobject]$Server) {
    if ($Context.DryRun) { return }
    [IO.File]::WriteAllText((Join-Path $Server.State 'release'), '')
    Write-ScenarioRecord $Context @{ step='release'; server=$Server.Name; utc=[DateTime]::UtcNow.ToString('o') }
}

function Stop-LanServer([psobject]$Context, [psobject]$Server) {
    if ($Context.DryRun -or $null -eq $Server) { return }
    [IO.File]::WriteAllText((Join-Path $Server.State 'stop'), '')
    $log = Join-Path $Server.State 'requests.jsonl'
    # stop を書いた直後の写しなので、server は止めた応答の closed をまだ書いていることがある。基盤の写し（-Path）は
    # 書きを拒んで開くので使わず、読み・書きの共有を許して読んだ bytes を渡す（server の記録の書きを妨げない。動作確認の D3）。
    if (Test-Path -LiteralPath $log) {
        $file = [IO.FileStream]::new($log, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
        try { $copy = [IO.MemoryStream]::new(); $file.CopyTo($copy) } finally { $file.Dispose() }
        [void](Save-Evidence $Context -Name "$($Server.Name)-requests.jsonl" -Content $copy.ToArray())
    }
}

# ─── Editor の段 ───

function Read-State([psobject]$Context, [psobject]$Session) {
    $value = Read-ScenarioEditor $Context $Session -Code $readState
    if ($Context.DryRun) { return $null }
    $parts = "$value".Split('|', 3)
    return [pscustomobject]@{ Raw="$value"; Running=($parts[0] -ceq 'True'); Last=[int]$parts[1]; Progress=($parts[2] | ConvertFrom-Json) }
}

function Start-Acquire([psobject]$Context, [psobject]$Session, [string]$Name) {
    # 送る eval で Start を 1 回だけ送る。応答が失われた時は送り直さず、前の番号の次を今回とする（合流を確かめる case は応答を要る）。
    $before = Read-State $Context $Session
    $sent = Send-ScenarioEditor $Context $Session -Code "return $($acquire.Start).ToString();"
    if ($Context.DryRun) { return 0 }
    $operation = if ($sent.Answered -and "$($sent.Value)" -match '^\d+$') { [int]$sent.Value } else { $before.Last + 1 }
    [void](Save-Evidence $Context -Name "$Name-start.json" -Content (ConvertTo-Json -InputObject @{ before=$before.Raw; answered=[bool]$sent.Answered; value="$($sent.Value)"; operation=$operation; utc=[DateTime]::UtcNow.ToString('o') }))
    return $operation
}

function Wait-Progress([psobject]$Context, [psobject]$Session, [int]$Operation, [string]$Name) {
    # 渡した bytes が 0 より大きくなるまで待ち、その応答（走っているか、番号、進捗）を残す。
    if ($Context.DryRun) { return $null }
    $value = Wait-ScenarioEditor $Context $Session -Code $readState -TimeoutMs 600000 -Until {
        param($v) $parts = "$v".Split('|', 3); $parts.Count -eq 3 -and ($parts[2] | ConvertFrom-Json).operation -eq $Operation -and ($parts[2] | ConvertFrom-Json).deliveredBytes -gt 0
    }.GetNewClosure()
    $observed = [ordered]@{ value="$value"; utc=[DateTime]::UtcNow.ToString('o') }
    [void](Save-Evidence $Context -Name "$Name-progress.json" -Content (ConvertTo-Json -InputObject $observed))
    return $observed
}

function Wait-Finish([psobject]$Context, [psobject]$Session, [int]$Operation, [string]$Name, [int]$TimeoutMs = 600000) {
    # 結果の番号が今回で、走っていない時に終わりと読む。結果の JSON を残す。
    if ($Context.DryRun) { return $null }
    $finished = $true
    try {
        [void](Wait-ScenarioEditor $Context $Session -Code $readState -TimeoutMs $TimeoutMs -Until {
            param($v) $parts = "$v".Split('|', 3); $parts[0] -ceq 'False' -and [int]$parts[1] -eq $Operation }.GetNewClosure())
    }
    catch { $finished = $false }
    $result = Read-ScenarioEditor $Context $Session -Code $readResult
    [void](Save-Evidence $Context -Name "$Name-result.json" -Content "$result")
    if (-not $finished) { Write-ScenarioRecord $Context @{ step='acquire'; name=$Name; outcome='not-finished'; operation=$Operation } }
    return [pscustomobject]@{ Finished=$finished; Result="$result" }
}

function Wait-ServerEvent([psobject]$Context, [psobject]$Session, [psobject]$Server, [string]$Path, [string]$Event) {
    # server の記録を Editor の読む eval で読み、その path の event が現れるまで待つ（driver は時間で待たない）。
    if ($Context.DryRun) { return }
    $code = $readFileTemplate.Replace('__PATH__', (Join-Path $Server.State 'requests.jsonl'))
    [void](Wait-ScenarioEditor $Context $Session -Code $code -TimeoutMs 600000 -Until {
        param($v) @("$v" -split "`n" | Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json } | Where-Object { $_.path -ceq $Path -and $_.event -ceq $Event }).Count -gt 0
    }.GetNewClosure())
}

function Read-Inspect([psobject]$Context, [psobject]$Session, [string]$CacheRoot, [string]$Name) {
    $value = Read-ScenarioEditor $Context $Session -Code $inspectTemplate.Replace('__CACHE__', $CacheRoot)
    [void](Save-Evidence $Context -Name "$Name-inspect.txt" -Content "$value")
    return "$value"
}

function Read-PlayAttempt([psobject]$Context, [psobject]$Session, [string]$Name) {
    # Play への移行の間は eval を送らない（QuietMs）。入口の record と isPlaying を残し、入っていれば止める。
    if ($Context.DryRun) { return $null }
    $record = Wait-ScenarioEditor $Context $Session -Code $readRecord -QuietMs 15000 -TimeoutMs 120000 -Until { param($v) ("$v" -split "\n@@")[0].Length -gt 0 }
    $playing = Read-ScenarioEditor $Context $Session -Code $readPlaying
    [void](Save-Evidence $Context -Name "$Name-play-record.txt" -Content "$record")
    [void](Save-Evidence $Context -Name "$Name-playing.txt" -Content "$playing")
    if ("$playing" -ceq 'True') {
        [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
        [void](Wait-ScenarioEditor $Context $Session -Code $readPlaying -Until { param($v) $v -ceq 'False' } -QuietMs 15000 -TimeoutMs 600000)
    }
    return [pscustomobject]@{ Record="$record"; Playing="$playing" }
}

function Invoke-Play([psobject]$Context, [psobject]$Session) {
    # 経路 Built で Play に入り、Title の load の記録を読んで止める（S4-3a の E 系列と同じ観測）。
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.EraseString(`"$recordKey`"); UnityEditor.EditorApplication.EnterPlaymode(); return `"entering`";")
    if ($Context.DryRun) { return $null }
    $summary = [ordered]@{ playing=''; title=[ordered]@{ observed=$false; value='' } }
    $record = Wait-ScenarioEditor $Context $Session -Code $readRecord -QuietMs 45000 -TimeoutMs 600000 -Until { param($v) ("$v" -split "\n@@")[0].Length -gt 0 }
    [void](Save-Evidence $Context -Name 'play-record.txt' -Content "$record")
    $summary.playing = "$(Read-ScenarioEditor $Context $Session -Code $readPlaying)"
    if ($summary.playing -ceq 'True') {
        try {
            $summary.title.value = "$(Wait-ScenarioEditor $Context $Session -Code $readTitleLoad -Until { param($v) "$v".Length -gt 0 } -TimeoutMs 120000)"
            $summary.title.observed = $true
        }
        catch { $summary.title.reason = "Title load record was not observed within 120 seconds: $_" }
        [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
        try { [void](Wait-ScenarioEditor $Context $Session -Code $readPlaying -Until { param($v) $v -ceq 'False' } -QuietMs 45000 -TimeoutMs 600000) }
        catch { Write-ScenarioRecord $Context @{ step='play-exit'; outcome='not-confirmed'; reason="$_" } }
    }
    else { $summary.title.reason = "not playing (isPlaying=$($summary.playing))" }
    [void](Save-Evidence $Context -Name 'play-observations.json' -Content (ConvertTo-Json -InputObject $summary -Depth 4))
    return $summary
}

function Invoke-LanCase([psobject]$Context, [scriptblock]$Steps) {
    # server を先に起動し（lanBaseUrl は Start の時に読まれる）、Editor を起動して手順を走らせる。server は最後に止める。
    $servers = [Collections.Generic.List[object]]::new()
    $session = $null
    $summary = [ordered]@{ case=$Context.Case }
    try {
        $session = Start-ScenarioEditor $Context -KillOnTimeout
        $summary.entrySettings = "$(Read-ScenarioEditor $Context $session -Code $entrySettingsCode)"
        & $Steps $session $summary $servers
    }
    finally {
        foreach ($server in $servers) { Stop-LanServer $Context $server }
        foreach ($relative in $deliverySettings, $originSettings) {
            $path = Join-Path $Context.Roots['Y'] $relative
            if (-not $Context.DryRun -and (Test-Path -LiteralPath $path)) { [void](Save-Evidence $Context -Name ("Y-" + [IO.Path]::GetFileName($relative)) -Path $path) }
        }
        if ($null -ne $session) {
            $exit = Stop-ScenarioEditor $Context $session
            $summary.editorExitCode = $exit.ExitCode
            $summary.editorForced = $exit.Forced
        }
    }
    Write-ScenarioRecord $Context @{ step='case'; summary=$summary }
    return $summary
}

function New-Server([psobject]$Context, [Collections.Generic.List[object]]$Servers, [string]$Name, [string]$Root, [string]$LocalRoot) {
    $server = Start-LanServer $Context $Name $Root
    $Servers.Add($server)
    Set-Origins $Context $LocalRoot $server.Url
    return $server
}

# ─── publish（X）と fixture ───

function Invoke-Publish([psobject]$Context) {
    $x = $Context.Roots['X']
    $batch = Invoke-ScenarioBatch $Context -Method 'SampleGame.DependOnAll.Editor.Build.SampleGameContentBatch.BuildAndPublish' -Arguments '-osmPurpose', $purpose -TimeoutMs 5400000 -KillOnTimeout
    $summary = [ordered]@{ case=$Context.Case; status=$batch.Status; exitCode=$batch.ExitCode; forced=$batch.Forced; logPath=$batch.LogPath }
    if ($Context.DryRun) { return $summary }
    $resultPath = Join-Path $x 'artifacts/bs2b/batch/last-result.json'
    $origin = Join-Path $x $transportRelative
    [void](Save-Evidence $Context -Name 'last-result.json' -Path $resultPath)
    [void](Save-Evidence $Context -Name 'head.json' -Path (Join-Path $origin $headRelative))
    $result = Get-Content -Raw -LiteralPath $resultPath | ConvertFrom-Json
    [void](Save-Evidence $Context -Name 'transport.json' -Path (Join-Path "$($result.publishPath)" 'transport.json'))
    $summary.fixtures = New-Fixtures $Context $origin $result
    [void](Save-Evidence $Context -Name 'publish.json' -Content (ConvertTo-Json -InputObject $summary -Depth 4))
    return $summary
}

function Copy-Origin([string]$Source, [string]$Destination, [string]$Revision, [bool]$WithHead) {
    [void][IO.Directory]::CreateDirectory($Destination)
    Copy-Item -LiteralPath (Join-Path $Source $Revision) -Destination (Join-Path $Destination $Revision) -Recurse
    if ($WithHead) { Copy-Item -LiteralPath (Join-Path $Source '.origin') -Destination (Join-Path $Destination '.origin') -Recurse }
}

function Set-FlippedByte([string]$Path) {
    $bytes = [IO.File]::ReadAllBytes($Path)
    $bytes[[int]($bytes.Length / 2)] = $bytes[[int]($bytes.Length / 2)] -bxor 0xFF
    [IO.File]::WriteAllBytes($Path, $bytes)
}

function New-Fixtures([psobject]$Context, [string]$Origin, [psobject]$Result) {
    # lan-root（head と revision の写し）、lan-tamper（content の file の 1 byte を変えた写し）、local-good（正しい bytes の写し）、
    # local-bad（content の file の 1 byte を変えた写し。transport.json は変えない）、local-empty（空の directory）。
    $revision = Split-Path -Leaf "$($Result.publishPath)"
    $manifest = Get-Content -Raw -LiteralPath (Join-Path "$($Result.publishPath)" 'transport.json') | ConvertFrom-Json
    $file = "$(@($manifest.files)[0].path)"
    $fixtures = [ordered]@{ revision=$revision; flippedFile=$file }
    foreach ($name in 'lan-root', 'lan-tamper', 'local-good', 'local-bad') {
        $root = Get-ScenarioDirectory $Context -Purpose "fixture-$name"
        Copy-Origin $Origin $root $revision $true
        if ($name -in 'lan-tamper', 'local-bad') { Set-FlippedByte (Join-Path $root "$revision/content/$file") }
        $fixtures[$name] = $root
    }
    $fixtures['local-empty'] = Get-ScenarioDirectory $Context -Purpose 'fixture-local-empty'
    return $fixtures
}

# ─── case の列 ───

$scenario = New-Scenario -Name 's43b' -Checkout 'X', 'Y'

Add-ScenarioCase $scenario -Name 'S0' -Checkout 'Y' -Body {
    param($context)
    $y = $context.Roots['Y']
    # 初期状態の 2 つの file は、あれば何も書かずに止まる（実行の担当が checkout の外へ退避して新しい RunId で走らせ直す）。
    # Variant profile の選択があると入口が Play に入らない。選んだ base の記録は空から始める（HANDOFF §5 の S0 の初期化）。
    # 記録は Editor が後で書き足す file なので、基盤の管理する file（書いた後の変更を拒む）にできず、driver は消さない。
    $found = @(foreach ($relative in $variantSettings, $selectionRecord) { if (Test-Path -LiteralPath (Join-Path $y $relative)) { $relative } })
    $selection = Join-Path $y $selectionRecord
    if (Test-Path -LiteralPath $selection) { [void](Save-Evidence $context -Name 'S0-selection-before.json' -Path $selection) }
    if ($found.Count -gt 0) { throw "Y に $($found -join '、') があります。checkout の外へ退避してから新しい RunId で走らせます" }
    $cacheRoot = Set-CacheRoot $context 'S0'
    Set-Origins $context (Get-Fixture $context 'local-empty') ''
    return @{ cacheRoot=$cacheRoot }
}

Add-ScenarioCase $scenario -Name 'P1' -Checkout 'X' -Body { param($context) return Invoke-Publish $context }

Add-ScenarioCase $scenario -Name 'L1' -Checkout 'Y' -Body {
    param($context)
    $cacheRoot = Set-CacheRoot $context 'L1'
    $stall = if ($context.DryRun) { '' } else { Get-StallFile $context 0 }
    $local = Get-Fixture $context 'local-empty'
    return Invoke-LanCase $context {
        param($session, $summary, $servers)
        $server = New-Server $context $servers 'lan' (Get-Fixture $context 'lan-root') $local
        Set-Program $context $server @(@{ path=$stall; stallAfterBytes=$stallBytes })
        Save-Cache $context $cacheRoot 'before'
        $operation = Start-Acquire $context $session 'L1'
        $summary.progress = Wait-Progress $context $session $operation 'L1'
        # 止まっている間に送った読む eval が答える（main thread を塞がない。補助の観測）。
        $summary.readWhileStalled = [ordered]@{ value="$(Read-ScenarioEditor $context $session -Code 'return UnityEngine.Application.unityVersion;')"; utc=[DateTime]::UtcNow.ToString('o') }
        [void](Save-Evidence $context -Name 'L1-read-while-stalled.json' -Content (ConvertTo-Json -InputObject $summary.readWhileStalled))
        Unblock-Server $context $server
        $summary.finish = Wait-Finish $context $session $operation 'L1'
        Save-Cache $context $cacheRoot 'after'
        $selection = Join-Path $context.Roots['Y'] $selectionRecord
        if (-not $context.DryRun -and (Test-Path -LiteralPath $selection)) { [void](Save-Evidence $context -Name 'L1-selection.json' -Path $selection) }
        $summary.play = Invoke-Play $context $session
    }
}

Add-ScenarioCase $scenario -Name 'L2' -Checkout 'Y' -Body {
    param($context)
    $cacheRoot = Set-CacheRoot $context 'L2'
    $cut = if ($context.DryRun) { '' } else { Get-StallFile $context 1 }
    $local = Get-Fixture $context 'local-empty'
    return Invoke-LanCase $context {
        param($session, $summary, $servers)
        $server = New-Server $context $servers 'lan' (Get-Fixture $context 'lan-root') $local
        Set-Program $context $server @(@{ path=$cut; closeAfterBytes=$stallBytes })
        Save-Cache $context $cacheRoot 'before'
        $first = Start-Acquire $context $session 'L2-cut'
        $summary.cut = Wait-Finish $context $session $first 'L2-cut'
        Save-Cache $context $cacheRoot 'after-cut'
        Set-Program $context $server @()
        $again = Start-Acquire $context $session 'L2-again'
        $summary.again = Wait-Finish $context $session $again 'L2-again'
        Save-Cache $context $cacheRoot 'after-again'
    }
}

Add-ScenarioCase $scenario -Name 'L3' -Checkout 'Y' -Body {
    param($context)
    $local = Get-Fixture $context 'local-empty'
    $revision = if ($context.DryRun) { '' } else { (Get-Manifest $context).Revision }
    $stall = if ($context.DryRun) { '' } else { Get-StallFile $context 0 }
    return Invoke-LanCase $context {
        param($session, $summary, $servers)
        $server = New-Server $context $servers 'lan' (Get-Fixture $context 'lan-root') $local
        # (b) transport.json の応答の head を返さない。(c) content の body の途中で止まる。どちらも止まりは解かない。
        foreach ($fault in @(@{ name='b'; rule=@{ path="$revision/transport.json"; stallBeforeHeaders=$true } }, @{ name='c'; rule=@{ path=$stall; stallAfterBytes=$stallBytes } })) {
            $cacheRoot = Set-CacheRoot $context "L3$($fault.name)"
            Set-Program $context $server @($fault.rule)
            Save-Cache $context $cacheRoot "$($fault.name)-before"
            $operation = Start-Acquire $context $session "L3$($fault.name)-fault"
            $summary["$($fault.name)Fault"] = Wait-Finish $context $session $operation "L3$($fault.name)-fault"
            Save-Cache $context $cacheRoot "$($fault.name)-after-fault"
            Set-Program $context $server @()
            $recovery = Start-Acquire $context $session "L3$($fault.name)-recovery"
            $summary["$($fault.name)Recovery"] = Wait-Finish $context $session $recovery "L3$($fault.name)-recovery"
            Save-Cache $context $cacheRoot "$($fault.name)-after-recovery"
        }
    }
}

Add-ScenarioCase $scenario -Name 'L4' -Checkout 'Y' -Body {
    param($context)
    $local = Get-Fixture $context 'local-empty'
    $headPath = $headRelative
    $stall = if ($context.DryRun) { '' } else { Get-StallFile $context 0 }
    return Invoke-LanCase $context {
        param($session, $summary, $servers)
        # (d) lock の前の窓: 正常に取得して Play の候補を作り、head の応答の前で止まる取得の間に 1 つの eval で読んで Play を送る。
        $cacheD = Set-CacheRoot $context 'L4d'
        $serverD = New-Server $context $servers 'lan-d' (Get-Fixture $context 'lan-root') $local
        Save-Cache $context $cacheD 'd-before'
        $prepared = Start-Acquire $context $session 'L4d-prepare'
        $summary.dPrepare = Wait-Finish $context $session $prepared 'L4d-prepare'
        Set-Program $context $serverD @(@{ path=$headPath; stallBeforeHeaders=$true })
        $dOperation = Start-Acquire $context $session 'L4d-stalled'
        Wait-ServerEvent $context $session $serverD $headPath 'stall-start'
        $sent = Send-ScenarioEditor $context $session -Code $runningInspectPlayTemplate.Replace('__CACHE__', $cacheD)
        [void](Save-Evidence $context -Name 'L4d-running-inspect-play.json' -Content (ConvertTo-Json -InputObject @{ answered=[bool]$sent.Answered; value="$($sent.Value)" }))
        $summary.dPlay = Read-PlayAttempt $context $session 'L4d'
        $summary.dEnd = Wait-Finish $context $session $dOperation 'L4d-stalled'
        Save-Cache $context $cacheD 'd-after'

        # (a)(b) content の file の途中で止まっている間の Inspect と Play。この試行は期限で終わってよい。
        $cacheB = Set-CacheRoot $context 'L4b'
        $serverB = New-Server $context $servers 'lan-b' (Get-Fixture $context 'lan-root') $local
        Set-Program $context $serverB @(@{ path=$stall; stallAfterBytes=$stallBytes })
        Save-Cache $context $cacheB 'b-before'
        $first = Start-Acquire $context $session 'L4b-first'
        $summary.bProgress = Wait-Progress $context $session $first 'L4b-first'
        $summary.inspectWhileStalled = Read-Inspect $context $session $cacheB 'L4a'
        $play = Send-ScenarioEditor $context $session -Code $runningPlay
        [void](Save-Evidence $context -Name 'L4b-running-play.json' -Content (ConvertTo-Json -InputObject @{ answered=[bool]$play.Answered; value="$($play.Value)" }))
        $summary.bPlay = Read-PlayAttempt $context $session 'L4b'
        $summary.bEnd = Wait-Finish $context $session $first 'L4b-first'

        # (c) 1 つ目の試行の終わりの後に新しく始め、止まりの進捗を確かめた直後に Cancel を送る。
        $second = Start-Acquire $context $session 'L4c'
        $summary.cProgress = Wait-Progress $context $session $second 'L4c'
        $cancel = Send-ScenarioEditor $context $session -Code $cancelCode
        [void](Save-Evidence $context -Name 'L4c-cancel.json' -Content (ConvertTo-Json -InputObject @{ answered=[bool]$cancel.Answered; sentUtc="$($cancel.Value)"; driverUtc=[DateTime]::UtcNow.ToString('o') }))
        $summary.cEnd = Wait-Finish $context $session $second 'L4c'
        $summary.inspectAfterCancel = Read-Inspect $context $session $cacheB 'L4c'
        Save-Cache $context $cacheB 'b-after'
    }
}

Add-ScenarioCase $scenario -Name 'L5' -Checkout 'Y' -Body {
    param($context)
    return Invoke-LanCase $context {
        param($session, $summary, $servers)
        # (a) LAN の content の 1 byte が違う。手元は空。
        $cacheA = Set-CacheRoot $context 'L5a'
        [void](New-Server $context $servers 'lan-tamper' (Get-Fixture $context 'lan-tamper') (Get-Fixture $context 'local-empty'))
        $a = Start-Acquire $context $session 'L5a'
        $summary.a = Wait-Finish $context $session $a 'L5a'
        Save-Cache $context $cacheA 'a-after'
        # (c) 手元の content の 1 byte が違い、LAN は正しい。
        $cacheC = Set-CacheRoot $context 'L5c'
        [void](New-Server $context $servers 'lan-root' (Get-Fixture $context 'lan-root') (Get-Fixture $context 'local-bad'))
        $c = Start-Acquire $context $session 'L5c'
        $summary.c = Wait-Finish $context $session $c 'L5c'
        Save-Cache $context $cacheC 'c-after'
    }
}

Add-ScenarioCase $scenario -Name 'L6' -Checkout 'Y' -Body {
    param($context)
    $cacheRoot = Set-CacheRoot $context 'L6'
    $stall = if ($context.DryRun) { '' } else { Get-StallFile $context 0 }
    $local = Get-Fixture $context 'local-empty'
    return Invoke-LanCase $context {
        param($session, $summary, $servers)
        $server = New-Server $context $servers 'lan' (Get-Fixture $context 'lan-root') $local
        Set-Program $context $server @(@{ path=$stall; stallAfterBytes=$stallBytes })
        $first = Start-Acquire $context $session 'L6-first'
        $second = Start-Acquire $context $session 'L6-second'
        $summary.operations = @($first, $second)
        $summary.progress = Wait-Progress $context $session $first 'L6'
        Unblock-Server $context $server
        $summary.finish = Wait-Finish $context $session $first 'L6'
        Save-Cache $context $cacheRoot 'after'
    }
}

Add-ScenarioCase $scenario -Name 'Cleanup' -Body {
    param($context)
    # Y の管理する file を書く前へ戻し、run の外部 root（cache、fixture、server の状態）を消す。
    [void](Reset-ScenarioFiles $context -Checkout 'Y')
    [void](Remove-ScenarioDirectories $context)
    Write-ScenarioRecord $context @{ step='cleanup'; dryRun=[bool]$context.DryRun }
    return @{ cleaned=$true }
}

$checkoutRoots = @{}
if ($XRoot) { $checkoutRoots.X = $XRoot }
if ($YRoot) { $checkoutRoots.Y = $YRoot }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[s43b] done: $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
