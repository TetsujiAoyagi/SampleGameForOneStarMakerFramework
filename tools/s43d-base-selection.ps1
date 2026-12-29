<#
.SYNOPSIS
    S4-3d（「自分の base」の選び方と pin の経路）の実 Editor の検証（E 系列）の case の列を実行する。
.DESCRIPTION
    Phase C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s43d` で、
    checkout X（batch で publish する）と checkout Y（X を取得元にして pin で取得し、Play する。別の Library）を使い、
    HANDOFF §5 の順で S0・P1・P2・E1・E2・E3・E4・E5・E6・E7・Cleanup を走らせる。
    checkout の用意と事前確認、patch の適用と復元、process の起動と終了の確認、Editor の adapter、run の root と
    外部 root、証拠の置き場は基盤が持つ（契約は tools/Harness/README.md の「実機の検証の scenario」）。
    この file が持つのは S4-3d に固有の物だけ: case の列、設定と pin の file、固定 patch から切り出した編集の patch、
    publish の結果の写し、eval の code、保存する証拠。

    E 系列の R1・D1・R2・D2 は、P1・P2 が run の外部 root に写した `last-result.json` からだけ読む（X の今の結果 file は読まない）。
    写しが無ければ case を止める（-Only で E 系列から続けた時も同じ）。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §5 の表のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。
.PARAMETER Only
    走らせる case（既定は全て）。止まった run は -Only で続ける。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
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
$pinFile = 'unity/UserSettings/OSMContentPin.json'
$selectionRecord = 'unity/UserSettings/OSMContentBaseSelection.json'
$variantSettings = 'unity/UserSettings/OneStarMaker/DeveloperVariantSettings.asset'
$requestFile = 'unity/UserSettings/OSMContentAcquireRequest.json'
$processingFile = 'unity/UserSettings/OSMContentAcquireRequest.processing.json'
$requestScript = 'tools/content-acquire-request.ps1'
$transportRelative = 'artifacts/bs2b/transport'
$headRelative = ".origin/$purpose/$target.json"
$patch = 'unity/Assets/SampleGame/Tests/Editor/Build/PlayerOverlayEdits/ac01-title.patch'
# P1・E1・E2 が当てる編集（Get-TitleEditPatch）。固定 patch の Title.uxml の節だけを、S0 が X と Y の管理する file に書く。
$titleEditTarget = 'unity/Assets/SampleGame/OutGame/Title/Title.uxml'
$titleEditPatch = 'unity/UserSettings/OSMS43dTitleEdit.patch'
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
$outcomesKey = 'OSM.ContentAcquire.Outcomes.v1'
$recordKey = 'OSM.PlayEntry.Record.v1'
$saveAssetsResponseKey = 'OSM.PlayEntry.SaveAssetsResponse.v1'
# 経路 Built + local edits の Play で開く Scene。固定 patch が触らない保存済みの Scene（S4-3a の E6 と同じ理由）。
$localEditsOpenScene = 'Assets/SampleGame/OutGame/OutGameScene.unity'
# 取得元に無い revision（ContentPin の形の検査は通る名前）。
$missingRevision = 'r-missing'
$brokenPin = '{ not json'

# ─── eval の code（製品の public static と internal の口の reflection、EditorApplication、SessionState、AppDomain の data だけ） ───

function Get-EntrySettingsCode([string]$Route) {
    return @"
var t = System.Type.GetType("OneStarMaker.Editor.Play.PlayEntrySettings, OneStarMaker.Editor");
var r = System.Type.GetType("OneStarMaker.Editor.Play.PlayEntryRoute, OneStarMaker.Editor");
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
t.GetProperty("RunPurpose", f).SetValue(null, "$purpose");
t.GetProperty("Route", f).SetValue(null, System.Enum.Parse(r, "$Route"));
return "set";
"@
}
$readEntrySettings = @'
var t = System.Type.GetType("OneStarMaker.Editor.Play.PlayEntrySettings, OneStarMaker.Editor");
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
return t.GetProperty("RunPurpose", f).GetValue(null) + "|" + t.GetProperty("Route", f).GetValue(null);
'@
$readLastOperation = "return $($acquire.IsRunning) + `"|`" + $($acquire.LastOperation);"
$readOutcomes = "return $($acquire.IsRunning) + `"|`" + $($acquire.LastOperation) + `"\n@@`" + UnityEditor.SessionState.GetString(`"$outcomesKey`", `"`") + `"\n@@`" + $($acquire.LastResultJson);"
$readRunningAndLast = "return $($acquire.IsRunning) + `"\n@@`" + $($acquire.LastResultJson);"
$readRecord = "return UnityEditor.SessionState.GetString(`"$recordKey`", `"`") + `"\n@@`" + UnityEditor.EditorApplication.timeSinceStartup.ToString(System.Globalization.CultureInfo.InvariantCulture);"
$cancelAcquisition = "$($acquire.Cancel); return `"canceled`";"

# Play の中の SceneDirector へ reflection で届く（18 章「宣言からの Play 経路」の観測の注意。S4-3a の driver と同じ経路）。
$directorPrelude = @'
var init = System.Type.GetType("SampleGame.DependOnAll.AppInitializer, SampleGame.DependOnAll").GetField("s_instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
if (init == null) return "";
System.Reflection.FieldInfo field = null;
for (var type = init.GetType(); type != null && field == null; type = type.BaseType) field = type.GetField("_sceneDirector", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var director = field.GetValue(init);
if (director == null) return "";
'@
# 経路 Built + local edits では Title が自動で load されないので 1 回だけ要求する（送る eval なので送り直さない）。
$addTitle = $directorPrelude + @'
var add = director.GetType().GetMethod("Add");
var parameters = add.GetParameters();
var args = new object[parameters.Length];
for (var i = 0; i < parameters.Length; i++) args[i] = i == 0 ? "Title" : parameters[i].ParameterType == typeof(System.Threading.CancellationToken) ? (object)System.Threading.CancellationToken.None : parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
add.Invoke(director, args);
return "requested";
'@
# Title の load の記録を「Revision|Digest|SourceKind|ProviderId|AcceptanceBasis」で返す。未 load・失敗の間は空。
$readTitleLoad = $directorPrelude + @'
var record = director.GetType().GetMethod("GetContentLoadRecord").Invoke(director, new object[] { "Title" });
if (record == null) return "";
var candidate = record.GetType().GetProperty("Candidate").GetValue(record);
var identity = candidate.GetType().GetProperty("Identity").GetValue(candidate);
var ct = candidate.GetType();
return identity.GetType().GetProperty("Revision").GetValue(identity) + "|" + identity.GetType().GetProperty("Digest").GetValue(identity)
    + "|" + ct.GetProperty("SourceKind").GetValue(candidate) + "|" + ct.GetProperty("ProviderId").GetValue(candidate) + "|" + ct.GetProperty("AcceptanceBasis").GetValue(candidate);
'@

$D = 'OneStarMaker.Runtime.BuildContent.Distribution'
$acquireFunc = "System.Func<$D.ContentAcquisitionRequest, System.Collections.Generic.IReadOnlyList<$D.ContentAcquisitionOrigin>, $D.ContentCacheStore, System.IProgress<$D.ContentAcquisitionProgress>, System.Threading.CancellationToken, System.Threading.Tasks.Task<$D.ContentAcquisitionResult>>"

# E6 の barrier（S4-3c の AC8 と同じ口）: 製品の既定の port のうち取得の関数だけを包んだ port（WithAcquire）で、internal の
# Start(ContentAcquirePorts, string trigger) をきっかけ Manual で呼ぶ。包んだ関数は Framework の internal の hooks を取る AcquireAsync を
# 呼び、最初の content の file の EOF の直前で「入った」の印を置き、barrier が放されるか token が取り消されるまで待つ。pin は製品の設定の
# 読み（TakeSnapshot）がこの時点で読む。barrier と印は AppDomain の data に置く（検証の道具。製品は使わない）。
$barrierStart = @'
var fs = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var fi = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var domain = System.AppDomain.CurrentDomain;
var launcher = System.Type.GetType("OneStarMaker.Editor.Play.ContentAcquireLauncher, OneStarMaker.Editor");
var defaults = launcher.GetMethod("DefaultPorts", fs, null, System.Type.EmptyTypes, null).Invoke(null, null);
var portsType = defaults.GetType();
var hooksType = typeof(__D__.ContentAcquisition).Assembly.GetType("__D__.ContentAcquisitionHooks");
System.Reflection.MethodInfo acquireHooks = null;
foreach (var m in typeof(__D__.ContentAcquisition).GetMethods(fs)) if (m.Name == "AcquireAsync" && m.GetParameters().Length == 6) acquireHooks = m;
var gate = new System.Threading.ManualResetEventSlim(false);
var entered = new System.Threading.ManualResetEventSlim(false);
domain.SetData("OSM.S43d.Barrier", gate);
domain.SetData("OSM.S43d.BarrierEntered", "");
var blocked = new int[1];
__FUNC__ wrapped = (request, origins, store, progress, token) =>
{
    var hooks = System.Activator.CreateInstance(hooksType, true);
    System.Action<string> hook = path =>
    {
        if (path.EndsWith("transport.json")) return;
        if (System.Threading.Interlocked.Exchange(ref blocked[0], 1) != 0) return;
        domain.SetData("OSM.S43d.BarrierEntered", "content:" + path);
        entered.Set();
        var which = System.Threading.WaitHandle.WaitAny(new[] { gate.WaitHandle, token.WaitHandle });
        UnityEngine.Debug.Log("[s43d] hook: left the barrier by " + (which == 1 ? "token" : "barrier") + " at " + path);
    };
    hooksType.GetProperty("BeforeEndOfFileReturned", fi).SetValue(hooks, hook);
    return (System.Threading.Tasks.Task<__D__.ContentAcquisitionResult>)acquireHooks.Invoke(null, new object[] { request, origins, store, token, progress, hooks });
};
var ports = portsType.GetMethod("WithAcquire", fi).Invoke(defaults, new object[] { wrapped });
var start = launcher.GetMethod("Start", fs, null, new[] { portsType, typeof(string) }, null).Invoke(null, new object[] { ports, "Manual" });
var st = start.GetType();
var wasEntered = entered.Wait(60000);
return st.GetProperty("Kind", fi).GetValue(start) + "|" + st.GetProperty("Operation", fi).GetValue(start) + "|" + st.GetProperty("OperationId", fi).GetValue(start)
    + "|" + wasEntered + "|" + launcher.GetProperty("IsRunning").GetValue(null) + "|" + (domain.GetData("OSM.S43d.BarrierEntered") as string ?? "");
'@.Replace('__FUNC__', $acquireFunc).Replace('__D__', $D)
$releaseBarrier = 'var g = System.AppDomain.CurrentDomain.GetData("OSM.S43d.Barrier") as System.Threading.ManualResetEventSlim; if (g == null) return "none"; g.Set(); return "released";'

function Send-Marker([psobject]$Context, [psobject]$Session, [string]$Point) {
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEngine.Debug.Log(`"[s43d] $($Context.Case) $Point`"); return `"marked`";")
}

# ─── 設定・pin・証拠 ───

function Save-Evidence([psobject]$Context, [string]$Name, [AllowNull()] [object]$Content = $null, [string]$Path = '') {
    # -DryRun では基盤の関数が値を返さないので、証拠を残さない（空の値を証拠と取り違えない）。
    if ($Context.DryRun) { return $null }
    if ($Path) { return Save-ScenarioArtifact $Context -Name $Name -Path $Path }
    return Save-ScenarioArtifact $Context -Name $Name -Content $Content
}

function Set-DeliverySettings([psobject]$Context, [string]$CachePurpose) {
    # Y の cache は run の外部 root の下（E1〜E5 は `cache`、E6・E7 は case の cache）。budget は既定の 10 GiB（今ある他の欄は残す）。
    $path = Join-Path $Context.Roots['Y'] $deliverySettings
    $settings = if (Test-Path -LiteralPath $path) { Get-Content -Raw -LiteralPath $path | ConvertFrom-Json -AsHashtable } else { @{} }
    # 作るのは基盤（外部 root に印を置く）。製品が先に作ると、Cleanup が「この run の物でない」として消さない。
    $settings.cacheRoot = Get-ScenarioDirectory $Context -Purpose $CachePurpose
    $settings.budget = 10737418240
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $deliverySettings -Content ($settings | ConvertTo-Json -Depth 4))
    Write-ScenarioRecord $Context @{ step='delivery'; cacheRoot=$settings.cacheRoot }
}

function Set-Origins([psobject]$Context, [string]$LocalRoot, [string]$LanBaseUrl = '') {
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $originSettings -Content (ConvertTo-Json -InputObject @{ originRoot=$LocalRoot; lanBaseUrl=$LanBaseUrl }))
    Write-ScenarioRecord $Context @{ step='origins'; originRoot=$LocalRoot; lanBaseUrl=$LanBaseUrl }
}

function Get-TitleEditPatch([string]$Root) {
    # 固定 patch から Title.uxml の節（`diff --git` から次の `diff --git` の前まで）だけを切り出す。固定 patch の他の節は新しい
    # file（TitleS42Token.uxml と .meta）を足し、Title.unity の参照をその guid に替える。それを含めて publish すると、patch の
    # 無い checkout（E3）では記録の閉包の asset が手元に無く、上書きの計画が Title を作り直せない root（SourceAbsent）にして
    # base の版で載せる（18 章「作り直せない root の理由」）。E3 が「触っていない差が上書きに入る」を見るには、閉包にある既存の
    # file だけを変える編集が要る（HANDOFF §6 の差し戻しの B（2 巡目））。X と Y には同じ bytes を当てる（E1 の S2）。
    # 当てるのは基盤の -Patches（file 全体を当てる）なので、切り出した節を checkout の中の管理する file に置いて渡す。
    $source = Join-Path $Root $patch
    $text = [IO.File]::ReadAllText($source, [Text.UTF8Encoding]::new($false))
    $header = "diff --git a/$titleEditTarget b/$titleEditTarget"
    $sections = @([regex]::Split($text, '(?m)^(?=diff --git )') | Where-Object { $_ })
    $picked = @($sections | Where-Object { $_.StartsWith($header + "`n") -or $_.StartsWith($header + "`r`n") })
    if ($picked.Count -ne 1) { throw "固定 patch に $titleEditTarget の節が 1 つではありません（$($picked.Count) 個）: $source" }
    if ($picked[0] -match '(?m)^(new|deleted) file mode') { throw "固定 patch の $titleEditTarget の節が file を足すか消します: $source" }
    return [pscustomobject]@{ Source=$source; SourceSha256=(Get-FileHash -Algorithm SHA256 -LiteralPath $source).Hash.ToLowerInvariant()
        Text=$picked[0]; Sections=@($sections | ForEach-Object { ($_ -split "`r?`n", 2)[0] }) }
}

function Get-XOrigin([psobject]$Context) { return Join-Path $Context.Roots['X'] $transportRelative }

function Set-Pin([psobject]$Context, [string]$Content) {
    # pin の file は Y の管理する file（Cleanup で書く前へ戻す）。製品は書かない。
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $pinFile -Content $Content)
    Write-ScenarioRecord $Context @{ step='pin'; content=$Content }
}

function New-PinJson([string]$Revision, [string]$Digest) {
    return ConvertTo-Json -Depth 4 -InputObject ([ordered]@{ version=1; pins=@([ordered]@{ contentSet=$purpose; target=$target; revision=$Revision; manifestSha256=$Digest }) })
}

function Get-Published([psobject]$Context, [string]$Name) {
    # P1・P2 が run の外部 root に写した結果 file から identity と manifestSha256 を読む。無ければ止める。
    if ($Context.DryRun) { return [pscustomobject]@{ Revision="dry-$Name"; Digest=('0' * 64) } }
    $copy = Join-Path (Get-ScenarioDirectory $Context -Purpose "publish-$Name" -PathOnly) 'last-result.json'
    if (-not (Test-Path -LiteralPath $copy)) { throw "$Name の publish の結果の写しがありません（$Name の case から走らせ直します）: $copy" }
    $result = Get-Content -Raw -LiteralPath $copy | ConvertFrom-Json
    if ("$($result.identity)".Length -eq 0 -or "$($result.manifestSha256)".Length -ne 64) { throw "$Name の結果の写しに identity か manifestSha256 がありません: $copy" }
    return [pscustomobject]@{ Revision="$($result.identity)"; Digest="$($result.manifestSha256)" }
}

function Get-CacheFiles([string]$CacheRoot) {
    # cache root の下の全 file の相対 path（/ 区切り）と SHA-256。開けない file（lock の保持中など）は理由を書く。無ければ exists=false。
    $listing = [ordered]@{ cacheRoot=$CacheRoot; exists=(Test-Path -LiteralPath $CacheRoot); files=@() }
    if (-not $listing.exists) { return $listing }
    $root = [IO.Path]::GetFullPath($CacheRoot).TrimEnd('\', '/')
    $listing.files = @(Get-ChildItem -LiteralPath $root -File -Recurse -Force | Sort-Object -Property FullName | ForEach-Object {
        $relative = $_.FullName.Substring($root.Length + 1).Replace('\', '/')
        try { [ordered]@{ path=$relative; sha256=(Get-FileHash -Algorithm SHA256 -LiteralPath $_.FullName).Hash.ToLowerInvariant() } }
        catch { [ordered]@{ path=$relative; sha256=''; unreadable="$($_.Exception.Message)" } }
    })
    return $listing
}

function Save-YState([psobject]$Context, [string]$Point, [string]$CachePurpose = 'cache') {
    # cache root の全 file の一覧、選んだ base の記録（写しと SHA-256）、pin の file の写しを残す。
    if ($Context.DryRun) { return }
    $y = $Context.Roots['Y']
    $cacheRoot = Get-ScenarioDirectory $Context -Purpose $CachePurpose -PathOnly
    [void](Save-Evidence $Context -Name "$Point-cache.json" -Content (ConvertTo-Json -InputObject (Get-CacheFiles $cacheRoot) -Depth 5))
    $state = [ordered]@{ point=$Point; selectionSha256=''; pinSha256='' }
    $selection = Join-Path $y $selectionRecord
    if (Test-Path -LiteralPath $selection) {
        [void](Save-Evidence $Context -Name "$Point-selection.json" -Path $selection)
        $state.selectionSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $selection).Hash.ToLowerInvariant()
    }
    $pin = Join-Path $y $pinFile
    if (Test-Path -LiteralPath $pin) {
        [void](Save-Evidence $Context -Name "$Point-pin.json" -Path $pin)
        $state.pinSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $pin).Hash.ToLowerInvariant()
    }
    [void](Save-Evidence $Context -Name "$Point-state.json" -Content (ConvertTo-Json -InputObject $state))
}

function Save-CheckoutFacts([psobject]$Context, [string]$Checkout) {
    $root = $Context.Roots[$Checkout]
    [void](Save-Evidence $Context -Name "$Checkout-ProjectVersion.txt" -Path (Join-Path $root 'unity/ProjectSettings/ProjectVersion.txt'))
    foreach ($relative in $deliverySettings, $originSettings, $pinFile) {
        $path = Join-Path $root $relative
        if ($Checkout -ceq 'Y' -and (Test-Path -LiteralPath $path)) { [void](Save-Evidence $Context -Name ("Y-" + [IO.Path]::GetFileName($relative)) -Path $path) }
    }
    Write-ScenarioRecord $Context @{ step='checkout'; checkout=$Checkout; library=(Join-Path $root 'unity/Library') }
}

# ─── Editor の段 ───

function Invoke-EditorCase([psobject]$Context, [scriptblock]$Steps, [string]$Route = 'Built') {
    $session = Start-ScenarioEditor $Context -KillOnTimeout
    $summary = [ordered]@{ case=$Context.Case; route=$Route }
    try {
        [void](Send-ScenarioEditor $Context $session -Code (Get-EntrySettingsCode $Route))
        $summary.entrySettings = "$(Read-ScenarioEditor $Context $session -Code $readEntrySettings)"
        [void](Save-Evidence $Context -Name 'entry-settings.txt' -Content $summary.entrySettings)
        & $Steps $session $summary
    }
    finally {
        Save-CheckoutFacts $Context 'Y'
        $exit = Stop-ScenarioEditor $Context $session
        $summary.editorExitCode = $exit.ExitCode
        $summary.editorForced = $exit.Forced
    }
    Write-ScenarioRecord $Context @{ step='case'; summary=$summary }
    return $summary
}

function Open-EmptyScene([psobject]$Context, [psobject]$Session) {
    # 開いている Scene が入口の BuiltWithReusableScenes で拒まれないよう、経路 Built の Play の前に空の Scene を開く。
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
}

function Open-LocalEditsScene([psobject]$Context, [psobject]$Session) {
    # 経路 Built + local edits: patch が触らない Scene を開き（入口が複製して載せる）、未保存の asset の確認に cancel を先置きする。
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SceneManagement.EditorSceneManager.OpenScene(`"$localEditsOpenScene`", UnityEditor.SceneManagement.OpenSceneMode.Single); return `"opened`";")
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.SetString(`"$saveAssetsResponseKey`", `"cancel`"); return `"set`";")
}

function Get-LogLength([psobject]$Session) {
    if ($Session.DryRun -or -not (Test-Path -LiteralPath $Session.LogPath)) { return 0L }
    return (Get-Item -LiteralPath $Session.LogPath).Length
}

# 判定の担当は基盤が保存した Editor の log の原本で確かめ、ここの抜き出しは読みの補助。
$logPattern = '^(\[ContentAcquire\].*|\[s43d\].*|\[ContentAcquireRequest.*|\[PlayEntry\] policy:.*|Entering Playmode.*|.*Native Crash Reporting.*|.*Crash!!!.*)$'

function Get-LogExcerpt([psobject]$Session, [long]$Offset) {
    # Offset（bytes）の後の、logPattern に合う行を返す。
    if ($Session.DryRun -or -not (Test-Path -LiteralPath $Session.LogPath)) { return @() }
    $stream = [IO.FileStream]::new($Session.LogPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try { [void]$stream.Seek([Math]::Min($Offset, $stream.Length), [IO.SeekOrigin]::Begin); $text = [IO.StreamReader]::new($stream).ReadToEnd() }
    finally { $stream.Dispose() }
    $regex = [regex]::new($logPattern)
    return @($text.Split("`n") | ForEach-Object { $_.TrimEnd("`r") } | Where-Object { $regex.IsMatch($_) })
}

function Wait-LogPattern([psobject]$Session, [long]$Offset, [string]$Pattern, [int]$TimeoutMs) {
    # Offset の後に Pattern に合う行が出るまで、Play への移行の間に eval を送らずに Editor の log を読む。Editor の process が終わったら
    # 期限まで待たずに抜ける。
    $result = [ordered]@{ line=$null; editorExited=$false; timedOut=$false }
    if ($Session.DryRun) { return $result }
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($true) {
        $exited = $null -ne $Session.Handle -and $Session.Handle.WaitForExit(0)
        $stream = [IO.FileStream]::new($Session.LogPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
        try { [void]$stream.Seek([Math]::Min($Offset, $stream.Length), [IO.SeekOrigin]::Begin); $text = [IO.StreamReader]::new($stream).ReadToEnd() }
        finally { $stream.Dispose() }
        $match = [regex]::Match($text, $Pattern, [Text.RegularExpressions.RegexOptions]::Multiline)
        if ($match.Success) { $result.line = $match.Value.TrimEnd("`r"); break }
        if ($exited) { $result.editorExited = $true; break }
        if ([DateTime]::UtcNow -ge $deadline) { $result.timedOut = $true; break }
        Start-Sleep -Milliseconds 2000
    }
    return $result
}

function Invoke-Acquire([psobject]$Context, [psobject]$Session, [string]$Name) {
    # 読む eval で前の番号を読み、送る eval で public の Start() を 1 回だけ送る。応答が失われた時は送り直さず、前の番号の次を今回とする。
    $before = Read-ScenarioEditor $Context $Session -Code $readLastOperation
    Send-Marker $Context $Session "$Name-start"
    $sent = Send-ScenarioEditor $Context $Session -Code "return $($acquire.Start).ToString();"
    if ($Context.DryRun) { return @{ name=$Name; dryRun=$true } }
    $previous = [int]("$before".Split('|')[1])
    $operation = if ($sent.Answered -and "$($sent.Value)" -match '^\d+$') { [int]$sent.Value } else { $previous + 1 }
    $finished = $true
    try {
        [void](Wait-ScenarioEditor $Context $Session -Code $readLastOperation -TimeoutMs 1800000 -Until {
            param($value) $parts = "$value".Split('|'); $parts[0] -ceq 'False' -and [int]$parts[1] -eq $operation }.GetNewClosure())
    }
    catch { $finished = $false }
    $result = Read-ScenarioEditor $Context $Session -Code "return $($acquire.LastResultJson);"
    [void](Save-Evidence $Context -Name "$Name-result.json" -Content "$result")
    $summary = @{ name=$Name; before=$previous; startAnswered=[bool]$sent.Answered; operation=$operation; finished=$finished }
    [void](Save-Evidence $Context -Name "$Name-operation.json" -Content (ConvertTo-Json -InputObject $summary))
    return $summary
}

function Invoke-Play([psobject]$Context, [psobject]$Session, [string]$Prefix = '', [switch]$Overlay, [scriptblock]$WhileWaiting = $null) {
    # Play を押す（Play ボタンと同じ ExitingEditMode を通る）。取得の待ちと移行の間は eval を送らず、Editor の log で record の終わりの
    # 1 行を待ってから record を読む。WhileWaiting は押した後・終わりの行の前に 1 回走らせる段（E6）で、押した時の log の offset を受ける。
    # Prefix は証拠の名前の接頭辞（同じ case で 2 回呼ぶと、基盤が同じ名前の保存を拒むため）。
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.EraseString(`"$recordKey`"); return `"erased`";")
    Send-Marker $Context $Session "${Prefix}play-start"
    $offset = Get-LogLength $Session
    $sent = Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";'
    $summary = [ordered]@{ playSend=[ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)" } }
    if ($Context.DryRun) { return $summary }
    $summary.record = ''
    try {
        if ($WhileWaiting) { $summary.whileWaiting = & $WhileWaiting $offset }
        $final = Wait-LogPattern $Session $offset '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|Blocked|StartupFailed)\b.*$' 3600000
        $summary.finalLine = "$($final.line)"
        $summary.observed = [bool]$final.line
        # EnteredPlay の後は起動の観測の窓（15 秒）を過ぎるまで待ってから読む（入口の record が起動の失敗を数え終わる）。
        $quiet = if ("$($final.line)" -match 'state=EnteredPlay') { 20000 } else { 3000 }
        try { $summary.record = "$(Wait-ScenarioEditor $Context $Session -Code $readRecord -QuietMs $quiet -TimeoutMs 120000 -Until { param($value) "$value".Length -gt 0 })" }
        catch { $summary.recordReason = "$_" }
        [void](Save-Evidence $Context -Name "${Prefix}play-record.txt" -Content "$($summary.record)")
        $playing = Read-ScenarioEditor $Context $Session -Code 'return UnityEditor.EditorApplication.isPlaying.ToString();'
        $summary.playing = "$playing"
        $summary.title = [ordered]@{ observed=$false; value='' }
        if ($playing -ceq 'True') {
            if ($Overlay) {
                $add = Send-ScenarioEditor $Context $Session -Code $addTitle
                $summary.addTitle = [ordered]@{ answered=[bool]$add.Answered; value="$($add.Value)" }
            }
            try {
                $summary.title.value = "$(Wait-ScenarioEditor $Context $Session -Code $readTitleLoad -Until { param($value) "$value".Length -gt 0 } -TimeoutMs 120000)"
                $summary.title.observed = $true
            }
            catch { $summary.title.reason = "Title load record was not observed within 120 seconds: $_" }
            Send-Marker $Context $Session "${Prefix}play-stop"
            [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
            try { [void](Wait-ScenarioEditor $Context $Session -Code 'return UnityEditor.EditorApplication.isPlaying.ToString();' -Until { param($value) $value -ceq 'False' } -QuietMs 45000 -TimeoutMs 600000) }
            catch { Write-ScenarioRecord $Context @{ step='play-exit'; outcome='not-confirmed'; reason="$_" } }
        }
        else { $summary.title.reason = "not playing (isPlaying=$playing)" }
        [void](Save-Evidence $Context -Name "${Prefix}outcomes.txt" -Content "$(Read-ScenarioEditor $Context $Session -Code $readOutcomes)")
    }
    catch { $summary.failure = "$_" }
    finally {
        $summary.log = Get-LogExcerpt $Session $offset
        [void](Save-Evidence $Context -Name "${Prefix}play.json" -Content (ConvertTo-Json -InputObject $summary -Depth 5))
    }
    return $summary
}

function Invoke-AcquireThenPlay([psobject]$Context, [psobject]$Session, [switch]$Overlay) {
    # E1〜E4: 取得 → 結果を読む → Play → record と Title の load の記録。
    $summary = [ordered]@{}
    Save-YState $Context 'before'
    $summary.acquire = Invoke-Acquire $Context $Session 'acquire'
    Save-YState $Context 'after-acquire'
    if ($Overlay) { Open-LocalEditsScene $Context $Session } else { Open-EmptyScene $Context $Session }
    $summary.play = Invoke-Play $Context $Session -Overlay:$Overlay
    return $summary
}

function Start-BarrierAcquisition([psobject]$Context, [psobject]$Session, [string]$Name) {
    Send-Marker $Context $Session "$Name-barrier-start"
    $sent = Send-ScenarioEditor $Context $Session -Code $barrierStart
    $value = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)" }
    [void](Save-Evidence $Context -Name "$Name-barrier-start.json" -Content (ConvertTo-Json -InputObject $value))
    return $value
}

function Wait-Acquiring([psobject]$Context, [psobject]$Session, [long]$Offset) {
    # 入口の record が取得の待ち（Acquiring）になった 1 行を待つ。
    return Wait-LogPattern $Session $Offset '^\[PlayEntry\] policy: .*\| record: state=Acquiring\b.*$' 600000
}

# ─── publish（X） ───

function Invoke-Publish([psobject]$Context, [string]$Name) {
    $x = $Context.Roots['X']
    $batch = Invoke-ScenarioBatch $Context -Method 'SampleGame.DependOnAll.Editor.Build.SampleGameContentBatch.BuildAndPublish' -Arguments '-osmPurpose', $purpose -TimeoutMs 5400000 -KillOnTimeout
    $summary = [ordered]@{ case=$Context.Case; status=$batch.Status; exitCode=$batch.ExitCode; forced=$batch.Forced; logPath=$batch.LogPath }
    if ($Context.DryRun) { return $summary }
    $resultPath = Join-Path $x 'artifacts/bs2b/batch/last-result.json'
    $headPath = Join-Path (Get-XOrigin $Context) $headRelative
    foreach ($item in @(@{ name='last-result.json'; path=$resultPath }, @{ name='head.json'; path=$headPath })) {
        if (Test-Path -LiteralPath $item.path) {
            [void](Save-Evidence $Context -Name $item.name -Path $item.path)
            $summary["$($item.name)-utc"] = (Get-Item -LiteralPath $item.path).LastWriteTimeUtc.ToString('o')
        }
    }
    if (Test-Path -LiteralPath $resultPath) {
        # E 系列が R・D を読む唯一の出所（X の今の結果 file は後の publish が書き換える）。
        $copy = Join-Path (Get-ScenarioDirectory $Context -Purpose "publish-$Name") 'last-result.json'
        [IO.File]::Copy($resultPath, $copy, $true)
        $summary.resultCopy = $copy
        $summary.resultCopySha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $copy).Hash.ToLowerInvariant()
    }
    [void](Save-Evidence $Context -Name 'publish.json' -Content (ConvertTo-Json -InputObject $summary))
    return $summary
}

# ─── 模擬の LAN の server（E7。S4-3b の server を変えずに使う。起動の書き方は tools/s43c-acquire-triggers.ps1 の Start-LanServer） ───

function Start-LanServer([psobject]$Context, [string]$Root) {
    $state = Get-ScenarioDirectory $Context -Purpose "srv-lan-$($Context.Case)-$($Context.Attempt.Number)"
    $server = Join-Path $Context.CheckoutRoot 'tools/s43b-lan-server.ps1'
    $helper = Start-ScenarioHelper $Context -Executable 'pwsh' -Arguments '-NoProfile', '-File', $server, '-Root', $Root, '-StateDirectory', $state, '-MaxLifetimeSeconds', '3600' `
        -ReadyFile (Join-Path $state 'ready.json') -ReadyTimeoutMs 60000 -TimeoutMs 120000 -KillOnTimeout
    $lan = [pscustomobject]@{ State=$state; Root=$Root; Port=0; Url='' }
    if ($Context.DryRun) { return $lan }
    if ($null -eq $helper -or $null -eq $helper.Ready) { throw '模擬の LAN の server が ready になりませんでした' }
    $lan.Port = [int]($helper.Ready | ConvertFrom-Json).port
    $lan.Url = "http://127.0.0.1:$($lan.Port)/"
    Write-ScenarioRecord $Context @{ step='server'; root=$Root; port=$lan.Port; state=$state }
    return $lan
}

function Stop-LanServer([psobject]$Context, [psobject]$Server) {
    if ($Context.DryRun -or $null -eq $Server -or -not $Server.State) { return }
    [IO.File]::WriteAllText((Join-Path $Server.State 'stop'), '')
    $log = Join-Path $Server.State 'requests.jsonl'
    if (Test-Path -LiteralPath $log) {
        $file = [IO.FileStream]::new($log, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
        try { $copy = [IO.MemoryStream]::new(); $file.CopyTo($copy); [void](Save-Evidence $Context -Name 'lan-requests-at-stop.jsonl' -Content $copy.ToArray()) }
        finally { $file.Dispose() }
    }
}

function Get-RequestFiles([psobject]$Context) {
    # 依頼の file の有無は元の名前と処理中の名前の 2 つで記録する（「消えた」は両方が無いこと）。
    $y = $Context.Roots['Y']
    return [ordered]@{ request=(Test-Path -LiteralPath (Join-Path $y $requestFile)); processing=(Test-Path -LiteralPath (Join-Path $y $processingFile)) }
}

function Invoke-RequestScript([psobject]$Context) {
    # 公開入口の script を Y の checkout で走らせる（script は Y の UserSettings に書く）。
    $y = $Context.Roots['Y']
    $command = Invoke-ScenarioCommand $Context -Executable 'pwsh' -Arguments '-NoProfile', '-File', (Join-Path $y $requestScript) -WorkingDirectory $y -TimeoutMs 120000
    return [ordered]@{ status=$command.Status; exitCode=$command.ExitCode; output="$($command.Output)" }
}

# ─── case の列 ───

$scenario = New-Scenario -Name 's43d' -Checkout 'X', 'Y'

Add-ScenarioCase $scenario -Name 'S0' -Checkout 'Y' -Body {
    param($context)
    $y = $context.Roots['Y']
    # Variant profile の選択があると入口が Play に入らない。何も書かずに止まる（実行の担当が退避して新しい RunId で走らせ直す）。
    if (Test-Path -LiteralPath (Join-Path $y $variantSettings)) { throw "Y に $variantSettings があります。checkout の外へ退避してから新しい RunId で走らせます" }
    $selection = Join-Path $y $selectionRecord
    if (Test-Path -LiteralPath $selection) { [void](Save-Evidence $context -Name 'S0-selection-before.json' -Path $selection) }
    Set-DeliverySettings $context 'cache'
    Set-Origins $context (Get-XOrigin $context)
    # P1・E1・E2 の編集を X と Y に置く（Cleanup で書く前へ戻す）。-DryRun では書かないので、その 3 case は patch を当てない。
    $edit = Get-TitleEditPatch $context.Roots['X']
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes($edit.Text)
    foreach ($checkout in 'X', 'Y') { [void](Set-ScenarioFile $context -Checkout $checkout -Path $titleEditPatch -Content $bytes) }
    $editSha256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
    Write-ScenarioRecord $context @{ step='title-edit'; source=$patch; sourceSha256=$edit.SourceSha256; sourceSections=$edit.Sections; path=$titleEditPatch; sha256=$editSha256; target=$titleEditTarget }
    [void](Save-Evidence $context -Name 'title-edit.patch' -Content $edit.Text)
    return Invoke-EditorCase $context {
        param($session, $summary)
        $summary.identity = Read-ScenarioEditor $context $session -Code 'return UnityEngine.Application.unityVersion + "|" + System.IO.Path.GetDirectoryName(UnityEngine.Application.dataPath);'
    }
}

# P1・E1・E2 が当てる patch（-DryRun では S0 が管理する file を書かないので当てない）。
$editPatches = @(if (-not $DryRun) { $titleEditPatch })

Add-ScenarioCase $scenario -Name 'P1' -Checkout 'X' -Patches $editPatches -Body { param($context) return Invoke-Publish $context 'p1' }

Add-ScenarioCase $scenario -Name 'P2' -Checkout 'X' -Body { param($context) return Invoke-Publish $context 'p2' }

Add-ScenarioCase $scenario -Name 'E1' -Checkout 'Y' -Patches $editPatches -Body {
    param($context)
    # 作業中の変更（固定 patch の Title.uxml の節）を当てた Y で、同じ patch の publish（R1）を pin する（S2）。
    $r1 = Get-Published $context 'p1'
    Set-Pin $context (New-PinJson $r1.Revision $r1.Digest)
    return Invoke-EditorCase $context -Route 'BuiltWithLocalEdits' -Steps { param($session, $summary) $summary.steps = Invoke-AcquireThenPlay $context $session -Overlay }
}

Add-ScenarioCase $scenario -Name 'E2' -Checkout 'Y' -Patches $editPatches -Body {
    param($context)
    # 同じ Y で pin を外す（空の pins）と head（R2）を取り、作業中の変更が上書きに入る。
    [void](Get-Published $context 'p2')
    Set-Pin $context '{"version":1,"pins":[]}'
    return Invoke-EditorCase $context -Route 'BuiltWithLocalEdits' -Steps { param($session, $summary) $summary.steps = Invoke-AcquireThenPlay $context $session -Overlay }
}

Add-ScenarioCase $scenario -Name 'E3' -Checkout 'Y' -Body {
    param($context)
    # patch の無い Y（base より古い checkout）で patch つきの R1 を pin すると、触っていない差が上書きに入る（S4）。
    $r1 = Get-Published $context 'p1'
    Set-Pin $context (New-PinJson $r1.Revision $r1.Digest)
    return Invoke-EditorCase $context -Route 'BuiltWithLocalEdits' -Steps { param($session, $summary) $summary.steps = Invoke-AcquireThenPlay $context $session -Overlay }
}

Add-ScenarioCase $scenario -Name 'E4' -Checkout 'Y' -Body {
    param($context)
    # patch の無い Y で patch の無い R2 を pin すると、上書きに入れる root が 0（S4）。
    $r2 = Get-Published $context 'p2'
    Set-Pin $context (New-PinJson $r2.Revision $r2.Digest)
    return Invoke-EditorCase $context -Route 'BuiltWithLocalEdits' -Steps { param($session, $summary) $summary.steps = Invoke-AcquireThenPlay $context $session -Overlay }
}

Add-ScenarioCase $scenario -Name 'E5' -Checkout 'Y' -Body {
    param($context)
    # 読めない pin と取得元に無い pin（N1・N3・N3a・N4・S3）。cache は E1〜E4 と同じ（R1・R2 が install 済み）。
    $r1 = Get-Published $context 'p1'
    $missing = Join-Path (Get-XOrigin $context) $missingRevision
    $absent = -not (Test-Path -LiteralPath $missing)
    [void](Save-Evidence $context -Name 'missing-revision.json' -Content (ConvertTo-Json -InputObject ([ordered]@{ path=$missing; absent=$absent })))
    if (-not $absent) { throw "X の取得元に $missingRevision があります: $missing" }
    return Invoke-EditorCase $context {
        param($session, $summary)
        # (a) 壊れた JSON の pin で取得。
        Set-Pin $context $brokenPin
        Save-YState $context 'before-a'
        $summary.acquireA = Invoke-Acquire $context $session 'acquire-a'
        Save-YState $context 'after-a'
        # (b) 取得元に無い revision の pin で取得。
        Set-Pin $context (New-PinJson $missingRevision $r1.Digest)
        Save-YState $context 'before-b'
        $summary.acquireB = Invoke-Acquire $context $session 'acquire-b'
        Save-YState $context 'after-b'
        # (c) (b) の pin のまま経路 Built の Play（Play を押した時の取得が pin の組を取りに行く）。
        Open-EmptyScene $context $session
        $summary.playC = Invoke-Play $context $session -Prefix 'c-'
        Save-YState $context 'after-c'
        # (d) 壊れた pin に戻して同じ Play。
        Set-Pin $context $brokenPin
        Save-YState $context 'before-d'
        Open-EmptyScene $context $session
        $summary.playD = Invoke-Play $context $session -Prefix 'd-'
        Save-YState $context 'after-d'
    }
}

Add-ScenarioCase $scenario -Name 'E6' -Checkout 'Y' -Body {
    param($context)
    # 待ちの間の取消と pin の変更（N1a・N4）。新しい cache で pin R1 の取得を barrier の上で始め、Play を合流させる。
    $r1 = Get-Published $context 'p1'
    $r2 = Get-Published $context 'p2'
    Set-DeliverySettings $context 'cache-e6'
    Set-Origins $context (Get-XOrigin $context)
    Set-Pin $context (New-PinJson $r1.Revision $r1.Digest)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before' 'cache-e6'
        Open-EmptyScene $context $session
        # (a) Play が待つ間に取り消してから barrier を放す。
        $summary.barrierA = Start-BarrierAcquisition $context $session 'a'
        $summary.playA = Invoke-Play $context $session -Prefix 'a-' -WhileWaiting {
            param($offset)
            $steps = [ordered]@{ acquiring=(Wait-Acquiring $context $session $offset) }
            if (-not $steps.acquiring.line) { $steps.stop = 'the Acquiring record line was not seen'; return $steps }
            $steps.cancel = "$((Send-ScenarioEditor $context $session -Code $cancelAcquisition).Value)"
            $steps.release = "$((Send-ScenarioEditor $context $session -Code $releaseBarrier).Value)"
            return $steps
        }
        Save-YState $context 'after-a' 'cache-e6'
        # (b) 同じ始め方の後、pin を R2 に書き換えてから barrier を放す。もう一度 Play する。
        Set-Pin $context (New-PinJson $r1.Revision $r1.Digest)
        Open-EmptyScene $context $session
        $summary.barrierB = Start-BarrierAcquisition $context $session 'b'
        $summary.playB = Invoke-Play $context $session -Prefix 'b-' -WhileWaiting {
            param($offset)
            $steps = [ordered]@{ acquiring=(Wait-Acquiring $context $session $offset) }
            if (-not $steps.acquiring.line) { $steps.stop = 'the Acquiring record line was not seen'; return $steps }
            Set-Pin $context (New-PinJson $r2.Revision $r2.Digest)
            $steps.pin = 'R2'
            $steps.release = "$((Send-ScenarioEditor $context $session -Code $releaseBarrier).Value)"
            return $steps
        }
        Save-YState $context 'after-b' 'cache-e6'
        Open-EmptyScene $context $session
        $summary.playB2 = Invoke-Play $context $session -Prefix 'b2-'
        Save-YState $context 'after-b2' 'cache-e6'
    }
}

Add-ScenarioCase $scenario -Name 'E7' -Checkout 'Y' -Body {
    param($context)
    # S4-3b・S4-3c・本書の通し: 模擬の LAN の取得元（head は R2）と依頼の公開入口で、pin R1 を取って Play する。
    $r1 = Get-Published $context 'p1'
    Set-DeliverySettings $context 'cache-e7'
    $server = Start-LanServer $context (Get-XOrigin $context)
    try {
        Set-Origins $context (Get-ScenarioDirectory $context -Purpose 'origin-empty') $server.Url
        Set-Pin $context (New-PinJson $r1.Revision $r1.Digest)
        return Invoke-EditorCase $context {
            param($session, $summary)
            Save-YState $context 'before' 'cache-e7'
            Open-EmptyScene $context $session
            $summary.request = Invoke-RequestScript $context
            if ($context.DryRun) { return }
            # 取得が走っているか、依頼の取得が終わった結果になったかのどちらかを見てから Play を押し、どちらだったかを残す。
            $seen = [ordered]@{ observed=$false; value='' }
            $runningOrFinished = {
                param($value)
                $parts = "$value" -split "\n@@"
                return $parts[0] -ceq 'True' -or ($parts.Count -gt 1 -and $parts[1] -match '"trigger":\s*"Request"')
            }
            try {
                $seen.value = "$(Wait-ScenarioEditor $context $session -Code $readRunningAndLast -TimeoutMs 300000 -Until $runningOrFinished)"
                $seen.observed = $true
                $seen.whenPressed = if ($seen.value.StartsWith('True')) { 'running' } else { 'finished' }
            }
            catch { $seen.reason = "$_" }
            [void](Save-Evidence $context -Name 'request-seen.json' -Content (ConvertTo-Json -InputObject $seen))
            $summary.requestSeen = $seen
            $summary.play = Invoke-Play $context $session
            $summary.requestFiles = Get-RequestFiles $context
            [void](Save-Evidence $context -Name 'request-files.json' -Content (ConvertTo-Json -InputObject $summary.requestFiles))
            Save-YState $context 'after' 'cache-e7'
        }
    }
    finally { Stop-LanServer $context $server }
}

Add-ScenarioCase $scenario -Name 'Cleanup' -Body {
    param($context)
    # X と Y の管理する file（編集の patch、Y の Delivery の設定・取得元の場所・pin の file）を書く前へ戻し、run の外部 root（cache・
    # publish の写し・LAN の server の状態）を消す。LAN の server の終了は基盤が E7 の終わりに確かめている。X の publish と head、Y の入口の
    # 設定と選んだ base の記録の entry は検証用の checkout の git 管理外の file として残る。
    [void](Reset-ScenarioFiles $context -Checkout 'X')
    [void](Reset-ScenarioFiles $context -Checkout 'Y')
    [void](Remove-ScenarioDirectories $context)
    Write-ScenarioRecord $context @{ step='cleanup'; dryRun=[bool]$context.DryRun }
    return @{ cleaned=$true }
}

$checkoutRoots = @{}
if ($XRoot) { $checkoutRoots.X = $XRoot }
if ($YRoot) { $checkoutRoots.Y = $YRoot }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[s43d] done: $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
