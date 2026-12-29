<#
.SYNOPSIS
    S4-3c（取得を始めるきっかけ）の実 Editor の検証（E 系列）の case の列を実行する。
.DESCRIPTION
    Phase B の初期 gate と Phase C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s43c` で、
    checkout X（batch で publish する）と checkout Y（X を取得元にして取得し、Play する。別の Library）を使い、
    HANDOFF §5 の表の順で case を走らせる（S0・P1・E-C1〜E-C5・E-C6・E-C6b・E-C6L・E-C7・E-C8・E-C9・Cleanup）。
    checkout の用意と事前確認、process の起動と終了の確認、Editor の adapter、run の root と外部 root、証拠の置き場は基盤が持つ
    （契約は tools/Harness/README.md の「実機の検証の scenario」）。この file が持つのは S4-3c に固有の物だけ: case の列、設定の file、
    eval の code、保存する証拠。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §2.5（AC8 など）と §5 の表のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。
.PARAMETER Only
    走らせる case（既定は全て）。Phase B の初期 gate は S0・P1・E-C6・E-C6b・E-C6L・Cleanup。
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
$outcomesKey = 'OSM.ContentAcquire.Outcomes.v1'
$recordKey = 'OSM.PlayEntry.Record.v1'
$ledgerKey = 'OSM.ContentDelivery.PlayBridge.v1'
$requestFile = 'unity/UserSettings/OSMContentAcquireRequest.json'
$processingFile = 'unity/UserSettings/OSMContentAcquireRequest.processing.json'
$requestScript = 'tools/content-acquire-request.ps1'
# E-C6b の実 compile の probe。Editor の asmdef の下には ignore される置き場が無いので、ignore される Assets/OsmPlaySnapshot/ の
# Editor folder（Unity の既定の Editor assembly）に置く（管理する file にするため。Play snapshot の回収は名前の形の違う folder に触れない）。
# reload を挟む case（試行ごとの cache を使う）。
$reloadCases = @('E-C6', 'E-C6b', 'E-C6L', 'E-C7', 'E-C9')
$compileProbe = 'unity/Assets/OsmPlaySnapshot/Editor/S43cCompileProbe.cs'
$compileProbeAsset = 'Assets/OsmPlaySnapshot/Editor/S43cCompileProbe.cs'
# probe の folder と Unity が作った .meta を AssetDatabase で消す。置き場に Play snapshot の folder が残っていなければ置き場も消す
# （名前の形の違う folder が残ると Play snapshot の回収が置き場を消さず、置き場の後始末を見る test が落ちる）。管理する file の probe も
# ここで消えるが、基盤の復元は「書く前と同じく無い」として通る。
$removeProbeFolder = @'
UnityEditor.AssetDatabase.DeleteAsset("Assets/OsmPlaySnapshot/Editor");
var removedRoot = UnityEditor.AssetDatabase.IsValidFolder("Assets/OsmPlaySnapshot") && UnityEditor.AssetDatabase.GetSubFolders("Assets/OsmPlaySnapshot").Length == 0
    && System.IO.Directory.GetFiles("Assets/OsmPlaySnapshot").Length == 0 && UnityEditor.AssetDatabase.DeleteAsset("Assets/OsmPlaySnapshot");
return "removed|" + removedRoot + "|" + UnityEditor.EditorApplication.isCompiling;
'@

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
$readOutcomes = "return $($acquire.IsRunning) + `"|`" + $($acquire.LastOperation) + `"\n@@`" + UnityEditor.SessionState.GetString(`"$outcomesKey`", `"`") + `"\n@@`" + $($acquire.LastResultJson);"

$D = 'OneStarMaker.Runtime.BuildContent.Distribution'
$acquireFunc = "System.Func<$D.ContentAcquisitionRequest, System.Collections.Generic.IReadOnlyList<$D.ContentAcquisitionOrigin>, $D.ContentCacheStore, System.IProgress<$D.ContentAcquisitionProgress>, System.Threading.CancellationToken, System.Threading.Tasks.Task<$D.ContentAcquisitionResult>>"

# 共通の前置き: reflection の flag、launcher の型、cache の lock の読み（control/transaction.lock を FileShare.None で開けるか）。
$evalPrelude = @'
var fs = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var fi = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var domain = System.AppDomain.CurrentDomain;
var launcher = System.Type.GetType("OneStarMaker.Editor.Play.ContentAcquireLauncher, OneStarMaker.Editor");
var cacheRoot = @"__CACHE__";
System.Func<string> lockState = () =>
{
    try { using (new System.IO.FileStream(System.IO.Path.Combine(cacheRoot, "control", "transaction.lock"), System.IO.FileMode.Open, System.IO.FileAccess.ReadWrite, System.IO.FileShare.None)) { } return "free"; }
    catch (System.IO.FileNotFoundException) { return "absent"; }
    catch (System.IO.DirectoryNotFoundException) { return "absent"; }
    catch (System.Exception e) { return "held:" + (e.HResult & 0xffff); }
};

'@

# AC8 の barrier: 製品の既定の port のうち取得の関数だけを包んだ port（WithAcquire）で internal の Start(ContentAcquirePorts) を呼ぶ
# （reload の直前の取消は製品の道を通る）。包んだ関数は Framework の internal の hooks を取る AcquireAsync を呼び、最初の content の file
# の EOF の直前（cache の lock の下で staging を書いている途中）で「入った」の印を置き、barrier が放されるか token が取り消されるまで待つ。
# 戻る直前に抜けた理由の 1 行（hook の行）を出す。barrier と印は AppDomain の data に置く（Mono の domain に依る検証の道具。製品は使わない）。
# __AFTER__ は入ったの印の後の文（RequestScriptReload か空）。
$barrierStartTemplate = $evalPrelude + @'
var defaults = launcher.GetMethod("DefaultPorts", fs).Invoke(null, null);
var portsType = defaults.GetType();
var hooksType = typeof(__D__.ContentAcquisition).Assembly.GetType("__D__.ContentAcquisitionHooks");
System.Reflection.MethodInfo acquireHooks = null;
foreach (var m in typeof(__D__.ContentAcquisition).GetMethods(fs)) if (m.Name == "AcquireAsync" && m.GetParameters().Length == 6) acquireHooks = m;
var gate = new System.Threading.ManualResetEventSlim(false);
var entered = new System.Threading.ManualResetEventSlim(false);
domain.SetData("OSM.S43c.Barrier", gate);
domain.SetData("OSM.S43c.BarrierEntered", "");
var blocked = new int[1];
__FUNC__ wrapped = (request, origins, store, progress, token) =>
{
    var hooks = System.Activator.CreateInstance(hooksType, true);
    System.Action<string> hook = path =>
    {
        if (path.EndsWith("transport.json")) return;
        if (System.Threading.Interlocked.Exchange(ref blocked[0], 1) != 0) return;
        domain.SetData("OSM.S43c.BarrierEntered", "content:" + path);
        entered.Set();
        var which = System.Threading.WaitHandle.WaitAny(new[] { gate.WaitHandle, token.WaitHandle });
        UnityEngine.Debug.Log("[s43c] hook: left the barrier by " + (which == 1 ? "token" : "barrier") + " at " + path);
    };
    hooksType.GetProperty("BeforeEndOfFileReturned", fi).SetValue(hooks, hook);
    return (System.Threading.Tasks.Task<__D__.ContentAcquisitionResult>)acquireHooks.Invoke(null, new object[] { request, origins, store, token, progress, hooks });
};
var ports = portsType.GetMethod("WithAcquire", fi).Invoke(defaults, new object[] { wrapped });
var start = launcher.GetMethod("Start", fs, null, new[] { portsType }, null);
var operation = start.Invoke(null, new[] { ports });
var operationId = launcher.GetProperty("RunningOperationId", fs).GetValue(null);
var wasEntered = entered.Wait(60000);
var held = lockState();
__AFTER__
return operation + "|" + operationId + "|" + wasEntered + "|" + launcher.GetProperty("IsRunning").GetValue(null) + "|" + held + "|" + (domain.GetData("OSM.S43c.BarrierEntered") as string ?? "");
'@
$requestScriptReload = 'UnityEditor.EditorUtility.RequestScriptReload();'
# 製品の口（public の Start()）で取得を始め、番号と id を返す（E-C6L と次の取得）。
$startProduct = $evalPrelude + @'
var operation = launcher.GetMethod("Start", fs, null, System.Type.EmptyTypes, null).Invoke(null, null);
return operation + "|" + launcher.GetProperty("RunningOperationId", fs).GetValue(null) + "|" + launcher.GetProperty("IsRunning", fs).GetValue(null);
'@
# reload の後の読み: 走っているか、直近の番号、cache の lock、id ごとの結果、直近の結果。
$readAcquireState = $evalPrelude + @'
return launcher.GetProperty("IsRunning", fs).GetValue(null) + "|" + launcher.GetProperty("LastOperation", fs).GetValue(null) + "|" + lockState()
    + "\n@@" + UnityEditor.SessionState.GetString("__OUTCOMES__", "") + "\n@@" + launcher.GetProperty("LastResultJson", fs).GetValue(null);
'@
# 入ったの印の読み（"" を二重引用の文字列の中に置かない。PowerShell が 1 つに畳む）。
$readBarrierEntered = 'return System.AppDomain.CurrentDomain.GetData("OSM.S43c.BarrierEntered") as string ?? "";'
$importProbe = "UnityEditor.AssetDatabase.ImportAsset(`"$compileProbeAsset`", UnityEditor.ImportAssetOptions.ForceUpdate); return UnityEditor.EditorApplication.isCompiling.ToString();"

function Get-EvalCode([string]$Body, [string]$CacheRoot, [hashtable]$Values = @{}) {
    $code = $Body.Replace('__CACHE__', $CacheRoot).Replace('__OUTCOMES__', $outcomesKey)
    foreach ($key in $Values.Keys) { $code = $code.Replace($key, $Values[$key]) }
    return $code.Replace('__FUNC__', $acquireFunc).Replace('__D__', $D)
}

$readRecord = "return UnityEditor.SessionState.GetString(`"$recordKey`", `"`") + `"\n@@`" + UnityEditor.EditorApplication.timeSinceStartup.ToString(System.Globalization.CultureInfo.InvariantCulture);"
$readLedger = "return UnityEditor.SessionState.GetString(`"$ledgerKey`", `"`");"
# Play の中の SceneDirector へ reflection で届き、Title の load の記録を「Revision|Digest|SourceKind|ProviderId|AcceptanceBasis」で返す
# （18 章の観測の注意。S4-3a の driver と同じ経路）。未 load・失敗の間は空。
$readTitleLoad = @'
var init = System.Type.GetType("SampleGame.DependOnAll.AppInitializer, SampleGame.DependOnAll").GetField("s_instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
if (init == null) return "";
System.Reflection.FieldInfo field = null;
for (var type = init.GetType(); type != null && field == null; type = type.BaseType) field = type.GetField("_sceneDirector", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var director = field.GetValue(init);
if (director == null) return "";
var record = director.GetType().GetMethod("GetContentLoadRecord").Invoke(director, new object[] { "Title" });
if (record == null) return "";
var candidate = record.GetType().GetProperty("Candidate").GetValue(record);
var identity = candidate.GetType().GetProperty("Identity").GetValue(candidate);
var ct = candidate.GetType();
return identity.GetType().GetProperty("Revision").GetValue(identity) + "|" + identity.GetType().GetProperty("Digest").GetValue(identity)
    + "|" + ct.GetProperty("SourceKind").GetValue(candidate) + "|" + ct.GetProperty("ProviderId").GetValue(candidate) + "|" + ct.GetProperty("AcceptanceBasis").GetValue(candidate);
'@
# E-C7: 取得の待ちの相と IsRunning を読んでから、同じ eval で script の reload を求める。
$readWaitThenReload = @"
var waiting = (bool)System.Type.GetType("OneStarMaker.Editor.Play.PlayEntryInterceptor, OneStarMaker.Editor")
    .GetProperty("IsWaitingForAcquisition", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var running = $($acquire.IsRunning);
UnityEditor.EditorUtility.RequestScriptReload();
return running + "|" + (waiting ? "Acquiring" : "other");
"@

# E-C9: 同じ eval で script の reload と Play を続けて求め、入口の transaction の相を読んで返す（相は入口の private な static の transaction
# の internal な CurrentPhase を reflection で読む）。
$reloadThenPlay = @"
UnityEditor.EditorUtility.RequestScriptReload();
UnityEditor.EditorApplication.EnterPlaymode();
var interceptor = System.Type.GetType("OneStarMaker.Editor.Play.PlayEntryInterceptor, OneStarMaker.Editor");
var transaction = interceptor.GetField("Transaction", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var phase = transaction.GetType().GetProperty("CurrentPhase", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(transaction);
return "requested|" + phase;
"@

function Send-Marker([psobject]$Context, [psobject]$Session, [string]$Point) {
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEngine.Debug.Log(`"[s43c] $($Context.Case) $Point`"); return `"marked`";")
}

# ─── 設定と証拠 ───

function Save-Evidence([psobject]$Context, [string]$Name, [AllowNull()] [object]$Content = $null, [string]$Path = '') {
    # -DryRun では基盤の関数が値を返さないので、証拠を残さない（空の値を証拠と取り違えない）。
    if ($Context.DryRun) { return $null }
    if ($Path) { return Save-ScenarioArtifact $Context -Name $Name -Path $Path }
    return Save-ScenarioArtifact $Context -Name $Name -Content $Content
}

function Get-CacheRoot([psobject]$Context, [string]$Case = '') {
    # cache は case ごとの外部 root（各 case は空の cache から始める。E-C8 だけが E-C1 の cache を使う）。
    return Get-ScenarioDirectory $Context -Purpose (Get-CachePurpose $Context $Case) -PathOnly
}

function Get-CachePurpose([psobject]$Context, [string]$Case = '') {
    # reload を挟む case は試行ごとの cache にする（止めた試行の staging の残りを次の試行が「空の cache」として引き継がない）。
    if ($Case) { return "cache-$Case" }
    if ($Context.Case -cin $reloadCases) { return "cache-$($Context.Case)-a$($Context.Attempt.Number)" }
    return "cache-$($Context.Case)"
}

function Set-DeliverySettings([psobject]$Context, [string]$Case = '') {
    # Y の cache は case ごとの外部 root の下。budget は既定の 10 GiB（今ある他の欄は残す）。
    $path = Join-Path $Context.Roots['Y'] $deliverySettings
    $settings = if (Test-Path -LiteralPath $path) { Get-Content -Raw -LiteralPath $path | ConvertFrom-Json -AsHashtable } else { @{} }
    # 作るのは基盤（外部 root に印を置く）。製品が先に作ると、Cleanup が「この run の物でない」として消さない。
    $settings.cacheRoot = Get-ScenarioDirectory $Context -Purpose (Get-CachePurpose $Context $Case)
    $settings.budget = 10737418240
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $deliverySettings -Content ($settings | ConvertTo-Json -Depth 4))
    Write-ScenarioRecord $Context @{ step='delivery'; cacheRoot=$settings.cacheRoot }
}

function Set-Origins([psobject]$Context, [string]$LocalRoot, [string]$LanBaseUrl) {
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $originSettings -Content (ConvertTo-Json -InputObject @{ originRoot=$LocalRoot; lanBaseUrl=$LanBaseUrl }))
    Write-ScenarioRecord $Context @{ step='origins'; originRoot=$LocalRoot; lanBaseUrl=$LanBaseUrl }
}

function Set-OriginRoot([psobject]$Context, [string]$Root) {
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $originSettings -Content (ConvertTo-Json -InputObject @{ originRoot=$Root }))
    Write-ScenarioRecord $Context @{ step='origin'; originRoot=$Root }
}

function Get-XOrigin([psobject]$Context) { return Join-Path $Context.Roots['X'] $transportRelative }

function Get-CacheListing([string]$CacheRoot) {
    $listing = [ordered]@{ installed=@(); staging=@() }
    $installed = Join-Path $CacheRoot 'installed'
    if (Test-Path -LiteralPath $installed) {
        $listing.installed = @(Get-ChildItem -LiteralPath $installed -Directory | ForEach-Object {
            $set = $_.Name
            Get-ChildItem -LiteralPath $_.FullName -Directory | ForEach-Object {
                $receipt = Join-Path $_.FullName 'receipt.json'
                [ordered]@{ name="$set/$($_.Name)"; receiptSha256=$(if (Test-Path -LiteralPath $receipt) { (Get-FileHash -Algorithm SHA256 -LiteralPath $receipt).Hash.ToLowerInvariant() } else { '' }) }
            }
        })
    }
    $staging = Join-Path $CacheRoot 'staging'
    # staging の各 directory の印（staging-owner.json）と receipt の有無（AC8: 残りは印つきで receipt の無い物だけ）。
    if (Test-Path -LiteralPath $staging) {
        $listing.staging = @(Get-ChildItem -LiteralPath $staging -Directory | ForEach-Object {
            [ordered]@{ name=$_.Name; owner=(Test-Path -LiteralPath (Join-Path $_.FullName 'staging-owner.json')); receipt=(Test-Path -LiteralPath (Join-Path $_.FullName 'receipt.json')) }
        })
    }
    return $listing
}

function Save-YState([psobject]$Context, [string]$Point, [string]$Case = '') {
    # cache の一覧と receipt、選んだ base の記録を残す。
    $cacheRoot = Get-CacheRoot $Context $Case
    [void](Save-Evidence $Context -Name "$Point-cache.json" -Content (ConvertTo-Json -InputObject (Get-CacheListing $cacheRoot) -Depth 5))
    $selection = Join-Path $Context.Roots['Y'] $selectionRecord
    if (Test-Path -LiteralPath $selection) { [void](Save-Evidence $Context -Name "$Point-selection.json" -Path $selection) }
    $installed = Join-Path $cacheRoot "installed/$purpose"
    if (Test-Path -LiteralPath $installed) {
        # revision の名前は基盤の証拠の名前の上限に入るとは限らないので、写しは番号で呼び、対応を別の file に書く。
        $copies = [Collections.Generic.List[object]]::new()
        foreach ($revision in Get-ChildItem -LiteralPath $installed -Directory | Sort-Object -Property Name) {
            $receipt = Join-Path $revision.FullName 'receipt.json'
            if (-not (Test-Path -LiteralPath $receipt)) { continue }
            $name = "$Point-receipt-$($copies.Count + 1).json"
            [void](Save-Evidence $Context -Name $name -Path $receipt)
            $copies.Add([ordered]@{ evidence=$name; installed="$purpose/$($revision.Name)" })
        }
        if ($copies.Count -gt 0) { [void](Save-Evidence $Context -Name "$Point-receipts.json" -Content (ConvertTo-Json -InputObject $copies.ToArray())) }
    }
}

function Save-CheckoutFacts([psobject]$Context, [string]$Checkout) {
    $root = $Context.Roots[$Checkout]
    [void](Save-Evidence $Context -Name "$Checkout-ProjectVersion.txt" -Path (Join-Path $root 'unity/ProjectSettings/ProjectVersion.txt'))
    foreach ($relative in $deliverySettings, $originSettings) {
        $path = Join-Path $root $relative
        if ($Checkout -ceq 'Y' -and (Test-Path -LiteralPath $path)) { [void](Save-Evidence $Context -Name ("Y-" + [IO.Path]::GetFileName($relative)) -Path $path) }
    }
    Write-ScenarioRecord $Context @{ step='checkout'; checkout=$Checkout; library=(Join-Path $root 'unity/Library') }
}

# ─── Editor の段 ───

function Set-EntrySettings([psobject]$Context, [psobject]$Session, [string]$Route) {
    [void](Send-ScenarioEditor $Context $Session -Code (Get-EntrySettingsCode $Route))
    $value = Read-ScenarioEditor $Context $Session -Code $readEntrySettings
    [void](Save-Evidence $Context -Name 'entry-settings.txt' -Content "$value")
    return $value
}

function Invoke-EditorCase([psobject]$Context, [scriptblock]$Steps, [string]$Route = 'Built') {
    $session = Start-ScenarioEditor $Context -KillOnTimeout
    $summary = [ordered]@{ case=$Context.Case; route=$Route }
    try {
        $summary.entrySettings = Set-EntrySettings $Context $session $Route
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

# AC8・AC8b・AC9・AC9b の log の行。判定の担当は基盤が保存した Editor の log の原本で確かめ、ここの抜き出しは読みの補助。
# Unity の行（Reloading assemblies）、reload の行と start・end・domain initialized（[ContentAcquire]）、hook の行（[s43c]）、入口の policy の行、
# Play への移行、crash の行。
$reloadLogPattern = '^(Reloading assemblies.*|\[ContentAcquire\].*|\[s43c\].*|\[PlayEntry\] policy:.*|Entering Playmode.*|.*Native Crash Reporting.*|.*Crash!!!.*)$'
# AC8 の driver の期限（A2 の V4）: reload の要求から Unity の行まで 300 秒、Unity の行から domain initialized まで 180 秒。
$unityLineTimeoutMs = 300000
$domainInitializedTimeoutMs = 180000

function Get-LogExcerpt([psobject]$Session, [long]$Offset, [string]$Pattern = $reloadLogPattern) {
    # Offset（bytes）の後の、Pattern に合う行を「行の番号（log の先頭から 1 始まり）: 行」で返す。Offset の位置の行の番号も返す。
    if ($Session.DryRun -or -not (Test-Path -LiteralPath $Session.LogPath)) { return [ordered]@{ offset=$Offset; offsetLine=0; lines=@() } }
    $stream = [IO.FileStream]::new($Session.LogPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try { $bytes = [byte[]]::new($stream.Length); $read = 0; while ($read -lt $bytes.Length) { $n = $stream.Read($bytes, $read, $bytes.Length - $read); if ($n -le 0) { break }; $read += $n } }
    finally { $stream.Dispose() }
    $start = [int][Math]::Min($Offset, $read)
    $line = 1
    for ($i = 0; $i -lt $start; $i++) { if ($bytes[$i] -eq 10) { $line++ } }
    $offsetLine = $line
    $regex = [regex]::new($Pattern)
    $lines = [Collections.Generic.List[string]]::new()
    foreach ($text in [Text.Encoding]::UTF8.GetString($bytes, $start, $read - $start).Split("`n")) {
        $trimmed = $text.TrimEnd("`r")
        if ($regex.IsMatch($trimmed)) { $lines.Add("${line}: $trimmed") }
        $line++
    }
    return [ordered]@{ offset=$Offset; offsetLine=$offsetLine; lines=$lines.ToArray() }
}

function Wait-LogPattern([psobject]$Session, [long]$Offset, [string]$Pattern, [int]$TimeoutMs) {
    # Offset の後に Pattern に合う行が出るまで、Play への移行や reload の間に eval を送らずに Editor の log を読む。Editor の process が
    # 終わったら（crash など）期限まで待たずに抜ける。
    $result = [ordered]@{ line=$null; editorExited=$false; timedOut=$false; startedUtc=[DateTime]::UtcNow.ToString('o'); endedUtc='' }
    if ($Session.DryRun) { return $result }
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($true) {
        $exited = $null -ne $Session.Handle -and $Session.Handle.WaitForExit(0)
        $stream = [IO.FileStream]::new($Session.LogPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
        try {
            [void]$stream.Seek([Math]::Min($Offset, $stream.Length), [IO.SeekOrigin]::Begin)
            $text = [IO.StreamReader]::new($stream).ReadToEnd()
        }
        finally { $stream.Dispose() }
        $match = [regex]::Match($text, $Pattern, [Text.RegularExpressions.RegexOptions]::Multiline)
        if ($match.Success) { $result.line = $match.Value.TrimEnd("`r"); break }
        # 終わりを見てから読んだ log にも無ければ、もう出ない。
        if ($exited) { $result.editorExited = $true; break }
        if ([DateTime]::UtcNow -ge $deadline) { $result.timedOut = $true; break }
        Start-Sleep -Milliseconds 2000
    }
    $result.endedUtc = [DateTime]::UtcNow.ToString('o')
    return $result
}

function Wait-Reload([psobject]$Session, [long]$Offset) {
    # reload の要求の後: Unity の行を 300 秒、その後に domain initialized を 180 秒待つ（期限は Unity の行から数える）。
    $wait = [ordered]@{ requestOffset=$Offset }
    $wait.unity = Wait-LogPattern $Session $Offset '^Reloading assemblies.*$' $unityLineTimeoutMs
    if (-not $wait.unity.line) { $wait.outcome = if ($wait.unity.editorExited) { 'editor-exited' } else { 'no-unity-line' }; return $wait }
    $wait.domain = Wait-LogPattern $Session $Offset '^\[ContentAcquire\] domain initialized.*$' $domainInitializedTimeoutMs
    $wait.outcome = if ($wait.domain.line) { 'reloaded' } elseif ($wait.domain.editorExited) { 'editor-exited' } else { 'no-domain-initialized' }
    return $wait
}

function Get-ContentFileCount([psobject]$Context) {
    # P1 の transport.json の content の file の数（AC8・AC9 の観測の条件。2 以上）。
    $manifest = Get-P1Manifest $Context
    if ($null -eq $manifest) { return $null }
    return @($manifest.files).Count
}

function Get-P1Manifest([psobject]$Context) {
    $resultPath = Join-Path $Context.Roots['X'] 'artifacts/bs2b/batch/last-result.json'
    if (-not (Test-Path -LiteralPath $resultPath)) { return $null }
    $result = Get-Content -Raw -LiteralPath $resultPath | ConvertFrom-Json
    $manifest = Join-Path "$($result.publishPath)" 'transport.json'
    if (-not (Test-Path -LiteralPath $manifest)) { return $null }
    return Get-Content -Raw -LiteralPath $manifest | ConvertFrom-Json
}

function Read-AcquireState([psobject]$Context, [psobject]$Session, [string]$CacheRoot) {
    return "$(Read-ScenarioEditor $Context $Session -Code (Get-EvalCode $readAcquireState $CacheRoot))"
}

function Invoke-NextAcquisition([psobject]$Context, [psobject]$Session, [string]$CacheRoot) {
    # 製品の口（public の Start()）で次の取得を 1 回走らせ、走っていない状態になるまで読む（結果と lock と id ごとの結果）。
    $next = [ordered]@{}
    $sent = Send-ScenarioEditor $Context $Session -Code (Get-EvalCode $startProduct $CacheRoot)
    $next.start = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)"; utc=[DateTime]::UtcNow.ToString('o') }
    if ($Context.DryRun) { return $next }
    try { $next.end = "$(Wait-ScenarioEditor $Context $Session -Code (Get-EvalCode $readAcquireState $CacheRoot) -QuietMs 2000 -TimeoutMs 600000 -Until { param($value) "$value".Split('|')[0] -ceq 'False' })" }
    catch { $next.endFailure = "$_"; $next.end = Read-AcquireState $Context $Session $CacheRoot }
    return $next
}

function Invoke-ReloadDuringAcquire([psobject]$Context, [psobject]$Session, [switch]$Compile) {
    # AC8 の順: barrier の上で始める → 入ったの印を読む → log の offset を取る → reload を要求する（E-C6 は RequestScriptReload、E-C6b は
    # 実 compile: probe を管理する file として書いて import。probe を先に書くと、取得の前に Editor が import して compile が済みうる）→
    # barrier を放さずに、offset の後の domain initialized を待つ → reload の後の読み（id の結果、lock、cache の一覧）→ 製品の口で次の取得。
    # barrier は放さない（放さずに reload が起きたことが、reload が取得の終わりを待たない証拠になる）。
    $cacheRoot = Get-CacheRoot $Context
    $observation = [ordered]@{ case=$Context.Case; compile=[bool]$Compile; contentFiles=$(if ($Context.DryRun) { $null } else { Get-ContentFileCount $Context }) }
    Send-Marker $Context $Session 'barrier-start'
    $caseOffset = Get-LogLength $Session
    $sent = Send-ScenarioEditor $Context $Session -Code (Get-EvalCode $barrierStartTemplate $cacheRoot @{ '__AFTER__'='' })
    # 応答: 番号|id|入ったか|走っているか|lock|入ったの印。
    $observation.start = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)"; utc=[DateTime]::UtcNow.ToString('o') }
    if ($Context.DryRun) { return $observation }
    $entered = Read-ScenarioEditor $Context $Session -Code $readBarrierEntered
    $observation.entered = "$entered"
    $offset = Get-LogLength $Session
    $observation.reloadRequestUtc = [DateTime]::UtcNow.ToString('o')
    if ($Compile) {
        [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $compileProbe -Content "#nullable enable`n`ninternal static class S43cCompileProbe`n{`n    internal const string Mark = `"$([Guid]::NewGuid().ToString('N'))`";`n}`n")
        $requested = Send-ScenarioEditor $Context $Session -Code $importProbe
    }
    else { $requested = Send-ScenarioEditor $Context $Session -Code "$requestScriptReload return `"requested`";" }
    $observation.request = [ordered]@{ answered=[bool]$requested.Answered; value="$($requested.Value)" }
    $observation.wait = Wait-Reload $Session $offset
    if ($observation.wait.outcome -ceq 'reloaded') {
        $observation.afterReload = Read-AcquireState $Context $Session $cacheRoot
        $observation.cacheAfterReload = Get-CacheListing $cacheRoot
        Save-YState $Context 'after-reload'
        $observation.next = Invoke-NextAcquisition $Context $Session $cacheRoot
        $observation.cacheAfterNext = Get-CacheListing $cacheRoot
        Save-YState $Context 'after-next'
    }
    $observation.log = Get-LogExcerpt $Session $caseOffset
    $observation.log.reloadRequestOffset = $offset
    [void](Save-Evidence $Context -Name 'reload.json' -Content (ConvertTo-Json -InputObject $observation -Depth 6))
    return $observation
}

# ─── 模擬の LAN の server（E-C6L。S4-3b の server を変えずに使う。起動の書き方は tools/s43b-lan-origin.ps1 の Start-LanServer） ───

function Start-LanServer([psobject]$Context, [string]$Root) {
    $state = Get-ScenarioDirectory $Context -Purpose "srv-lan-$($Context.Case)-$($Context.Attempt.Number)"
    $server = Join-Path $Context.CheckoutRoot 'tools/s43b-lan-server.ps1'
    $helper = Start-ScenarioHelper $Context -Executable 'pwsh' -Arguments '-NoProfile', '-File', $server, '-Root', $Root, '-StateDirectory', $state, '-MaxLifetimeSeconds', '1800' `
        -ReadyFile (Join-Path $state 'ready.json') -ReadyTimeoutMs 60000 -TimeoutMs 120000 -KillOnTimeout
    $lan = [pscustomobject]@{ State=$state; Root=$Root; Port=0; Url='' }
    if ($Context.DryRun) { return $lan }
    if ($null -eq $helper -or $null -eq $helper.Ready) { throw '模擬の LAN の server が ready になりませんでした' }
    $lan.Port = [int]($helper.Ready | ConvertFrom-Json).port
    $lan.Url = "http://127.0.0.1:$($lan.Port)/"
    Write-ScenarioRecord $Context @{ step='server'; root=$Root; port=$lan.Port; state=$state }
    return $lan
}

function Set-Program([psobject]$Context, [psobject]$Server, [object[]]$Rules) {
    if ($Context.DryRun) { return }
    $json = ConvertTo-Json -InputObject @{ rules=@($Rules) } -Depth 4
    [IO.File]::WriteAllText((Join-Path $Server.State 'program.json'), $json, [Text.UTF8Encoding]::new($false))
    Write-ScenarioRecord $Context @{ step='program'; program=$json }
}

function Read-ServerLog([psobject]$Server) {
    # server は requests.jsonl を書き続けるので、読み・書きの共有を許して開く。
    $log = Join-Path $Server.State 'requests.jsonl'
    # 空の配列は呼び手で $null に展開されるので、単項の , で 1 つの byte[] として返す。
    if (-not (Test-Path -LiteralPath $log)) { return ,([byte[]]::new(0)) }
    $file = [IO.FileStream]::new($log, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try { $copy = [IO.MemoryStream]::new(); $file.CopyTo($copy); return ,($copy.ToArray()) } finally { $file.Dispose() }
}

function Stop-LanServer([psobject]$Context, [psobject]$Server) {
    if ($Context.DryRun -or $null -eq $Server -or -not $Server.State) { return }
    [IO.File]::WriteAllText((Join-Path $Server.State 'stop'), '')
    [void](Save-Evidence $Context -Name 'lan-requests-at-stop.jsonl' -Content (Read-ServerLog $Server))
}

function Get-StallRule([psobject]$Context) {
    # P1 の 1 つ目の content の file（manifest の順で 2 bytes 以上の物）を、その大きさより小さい位置で止める。
    $manifest = Get-P1Manifest $Context
    if ($null -eq $manifest) { throw 'P1 の transport.json が読めません（P1 を先に走らせます）' }
    $file = @($manifest.files | Where-Object { [long]$_.size -ge 2 })[0]
    if ($null -eq $file) { throw 'P1 の transport.json に 2 bytes 以上の content の file がありません（fixture の不成立）' }
    $at = [long][Math]::Min(65536, [Math]::Floor([long]$file.size / 2))
    return [ordered]@{ path="$($manifest.revision)/content/$($file.path)"; size=[long]$file.size; stallAfterBytes=$at; contentFiles=@($manifest.files).Count }
}

function Wait-StallStart([psobject]$Server, [string]$Path, [int]$TimeoutMs) {
    # server の requests.jsonl に、止める file の stall-start が出るまで待つ。
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ([DateTime]::UtcNow -lt $deadline) {
        $text = [Text.Encoding]::UTF8.GetString((Read-ServerLog $Server))
        foreach ($line in $text.Split("`n")) {
            if ($line.Trim().Length -eq 0) { continue }
            try { $event = $line | ConvertFrom-Json } catch { continue }
            if ("$($event.event)" -ceq 'stall-start' -and "$($event.path)".TrimStart('/') -ceq $Path) { return $line.Trim() }
        }
        Start-Sleep -Milliseconds 1000
    }
    return $null
}

function Invoke-LanReload([psobject]$Context, [psobject]$Session, [psobject]$Server, [Collections.IDictionary]$Stall) {
    # AC8b の順: 製品の口で取得を始める → stall-start を待つ → offset → RequestScriptReload（release は置かない）→ domain initialized を待つ →
    # id の結果・lock・cache の一覧 → requests.jsonl の写し → 規則を外して次の取得。
    $cacheRoot = Get-CacheRoot $Context
    $observation = [ordered]@{ case=$Context.Case; stall=$Stall; server=$Server.Url }
    Send-Marker $Context $Session 'lan-start'
    $caseOffset = Get-LogLength $Session
    $sent = Send-ScenarioEditor $Context $Session -Code (Get-EvalCode $startProduct $cacheRoot)
    $observation.start = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)"; utc=[DateTime]::UtcNow.ToString('o') }
    if ($Context.DryRun) { return $observation }
    $observation.stallStart = Wait-StallStart $Server $Stall.path 300000
    $observation.stallStartUtc = [DateTime]::UtcNow.ToString('o')
    if (-not $observation.stallStart) {
        $observation.wait = [ordered]@{ outcome='no-stall-start' }
    }
    else {
        $offset = Get-LogLength $Session
        $observation.reloadRequestUtc = [DateTime]::UtcNow.ToString('o')
        $requested = Send-ScenarioEditor $Context $Session -Code "$requestScriptReload return `"requested`";"
        $observation.request = [ordered]@{ answered=[bool]$requested.Answered; value="$($requested.Value)" }
        $observation.wait = Wait-Reload $Session $offset
        if ($observation.wait.outcome -ceq 'reloaded') {
            $observation.afterReload = Read-AcquireState $Context $Session $cacheRoot
            $observation.cacheAfterReload = Get-CacheListing $cacheRoot
            Save-YState $Context 'after-reload'
        }
        [void](Save-Evidence $Context -Name 'lan-requests-after-reload.jsonl' -Content (Read-ServerLog $Server))
        if ($observation.wait.outcome -ceq 'reloaded') {
            Set-Program $Context $Server @()
            $observation.next = Invoke-NextAcquisition $Context $Session $cacheRoot
            $observation.cacheAfterNext = Get-CacheListing $cacheRoot
            Save-YState $Context 'after-next'
        }
        $observation.reloadRequestOffset = $offset
    }
    $observation.log = Get-LogExcerpt $Session $caseOffset
    [void](Save-Evidence $Context -Name 'reload.json' -Content (ConvertTo-Json -InputObject $observation -Depth 6))
    return $observation
}

function Get-RequestFiles([psobject]$Context) {
    # 依頼の file の有無は元の名前と処理中の名前の 2 つで記録する（「消えた」は両方が無いこと）。
    $y = $Context.Roots['Y']
    return [ordered]@{ request=(Test-Path -LiteralPath (Join-Path $y $requestFile)); processing=(Test-Path -LiteralPath (Join-Path $y $processingFile)) }
}

function Get-LogLength([psobject]$Session) {
    if ($Session.DryRun -or -not (Test-Path -LiteralPath $Session.LogPath)) { return 0L }
    return (Get-Item -LiteralPath $Session.LogPath).Length
}

function Wait-LogLine([psobject]$Session, [long]$Offset, [string]$Pattern, [int]$TimeoutMs) {
    # Editor の log を、Play への移行の間に eval を送らずに読む。Offset の後に Pattern に合う行が出るまで待つ。Editor の process が
    # 終わったら（crash など）期限まで待たずに抜ける（Wait-LogPattern）。
    return (Wait-LogPattern $Session $Offset $Pattern $TimeoutMs).line
}

function Open-EmptyScene([psobject]$Context, [psobject]$Session) {
    # 開いている Scene が入口の BuiltWithReusableScenes で拒まれないよう、各 Play の前に空の Scene を開く。
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
}

function Invoke-Play([psobject]$Context, [psobject]$Session, [string]$Code = 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";',
    [scriptblock]$WhileWaiting = $null, [string]$Prefix = '') {
    # Prefix は証拠の名前の接頭辞（同じ case で 2 回呼ぶと、基盤が同じ名前の保存を拒むため）。
    # Play を押す（Play ボタンと同じ ExitingEditMode を通る）。取得の待ちと移行の間は eval を送らず、Editor の log で record の終わりの 1 行
    # （EnteredPlay・Blocked・StartupFailed）を待ってから record を読む。WhileWaiting は record が取得の待ちの間に 1 回走らせる段（E-C7）。
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.EraseString(`"$recordKey`"); return `"erased`";")
    Send-Marker $Context $Session 'play-start'
    $offset = Get-LogLength $Session
    $sent = Send-ScenarioEditor $Context $Session -Code $Code
    $summary = [ordered]@{ playSend=[ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)" } }
    if ($Context.DryRun) { return $summary }
    # 段が途中で投げても（Editor が終わった等）、それまでに読めた値を play.json に残す。後の段（cache の一覧など）を続けられるよう、
    # 失敗は summary に書いて投げ直さない（合否は判定の担当が原記録で読む）。
    $summary.record = ''
    try {
        if ($WhileWaiting) { $summary.whileWaiting = & $WhileWaiting $offset }
        Read-PlayOutcome $Context $Session $offset $summary $Prefix
    }
    catch { $summary.failure = "$_" }
    finally {
        $summary.log = Get-LogExcerpt $Session $offset
        [void](Save-Evidence $Context -Name "${Prefix}play.json" -Content (ConvertTo-Json -InputObject $summary -Depth 5))
    }
    return $summary
}

function Read-PlayOutcome([psobject]$Context, [psobject]$Session, [long]$Offset, [Collections.IDictionary]$Summary, [string]$Prefix = '') {
    # record の終わりの 1 行を待ち、record・isPlaying・ledger・Title の load の記録・取得の結果を Summary に書く（Play に入っていれば出る）。
    $summary = $Summary
    $final = Wait-LogLine $Session $Offset '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|Blocked|StartupFailed)\b.*$' 1800000
    $summary.finalLine = "$final"
    $summary.observed = [bool]$final
    # EnteredPlay の後は起動の観測の窓（15 秒）を過ぎるまで待ってから読む（入口の record が起動の失敗を数え終わる）。
    $quiet = if ("$final" -match 'state=EnteredPlay') { 20000 } else { 3000 }
    try { $summary.record = "$(Wait-ScenarioEditor $Context $Session -Code $readRecord -QuietMs $quiet -TimeoutMs 120000 -Until { param($value) "$value".Length -gt 0 })" }
    catch { $summary.recordReason = "$_" }
    [void](Save-Evidence $Context -Name "${Prefix}play-record.txt" -Content "$($summary.record)")
    $playing = Read-ScenarioEditor $Context $Session -Code 'return UnityEditor.EditorApplication.isPlaying.ToString();'
    $summary.playing = "$playing"
    $summary.ledger = "$(Read-ScenarioEditor $Context $Session -Code $readLedger)"
    $summary.title = [ordered]@{ observed=$false; value='' }
    if ($playing -ceq 'True') {
        try {
            $summary.title.value = "$(Wait-ScenarioEditor $Context $Session -Code $readTitleLoad -Until { param($value) "$value".Length -gt 0 } -TimeoutMs 120000)"
            $summary.title.observed = $true
        }
        catch { $summary.title.reason = "Title load record was not observed within 120 seconds: $_" }
        Send-Marker $Context $Session 'play-stop'
        [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
        try { [void](Wait-ScenarioEditor $Context $Session -Code 'return UnityEditor.EditorApplication.isPlaying.ToString();' -Until { param($value) $value -ceq 'False' } -QuietMs 45000 -TimeoutMs 600000) }
        catch { Write-ScenarioRecord $Context @{ step='play-exit'; outcome='not-confirmed'; reason="$_" } }
    }
    else { $summary.title.reason = "not playing (isPlaying=$playing)" }
    [void](Save-Evidence $Context -Name "${Prefix}outcomes.txt" -Content "$(Read-ScenarioEditor $Context $Session -Code $readOutcomes)")
}

function Wait-RequestOutcome([psobject]$Context, [psobject]$Session) {
    # 依頼の取得（きっかけ Request）の結果が id ごとの結果に残るまで読む。読めた値は判定の担当が照合する。
    $until = {
        param($value)
        $parts = "$value" -split "\n@@"
        if ($parts.Count -lt 2 -or $parts[1].Trim().Length -eq 0) { return $false }
        $document = $parts[1] | ConvertFrom-Json
        return @($document.items | Where-Object { $_.trigger -ceq 'Request' }).Count -gt 0
    }
    try { return [ordered]@{ observed=$true; value="$(Wait-ScenarioEditor $Context $Session -Code $readOutcomes -Until $until -TimeoutMs 1800000)" } }
    catch { return [ordered]@{ observed=$false; reason="$_"; value="$(Read-ScenarioEditor $Context $Session -Code $readOutcomes)" } }
}

function Invoke-RequestScript([psobject]$Context) {
    # 公開入口の script を Y の checkout で走らせる（script は Y の UserSettings に書く）。
    $y = $Context.Roots['Y']
    $command = Invoke-ScenarioCommand $Context -Executable 'pwsh' -Arguments '-NoProfile', '-File', (Join-Path $y $requestScript) -WorkingDirectory $y -TimeoutMs 120000
    return [ordered]@{ status=$command.Status; exitCode=$command.ExitCode; output="$($command.Output)" }
}

# ─── publish（X） ───

function Invoke-Publish([psobject]$Context) {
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
        $result = Get-Content -Raw -LiteralPath $resultPath | ConvertFrom-Json
        $manifest = Join-Path "$($result.publishPath)" 'transport.json'
        if ("$($result.publishPath)".Length -gt 0 -and (Test-Path -LiteralPath $manifest)) {
            $summary.transportSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $manifest).Hash.ToLowerInvariant()
            # content の file の数（E-C6・E-C6b・E-C7 の観測の条件。AC8 の V12）。
            $summary.contentFiles = @((Get-Content -Raw -LiteralPath $manifest | ConvertFrom-Json).files).Count
        }
    }
    [void](Save-Evidence $Context -Name 'publish.json' -Content (ConvertTo-Json -InputObject $summary))
    return $summary
}

# ─── case の列 ───

$scenario = New-Scenario -Name 's43c' -Checkout 'X', 'Y'

Add-ScenarioCase $scenario -Name 'S0' -Checkout 'Y' -Body {
    param($context)
    $y = $context.Roots['Y']
    # Variant profile の選択があると入口が Play に入らない。何も書かずに止まる（実行の担当が退避して新しい RunId で走らせ直す）。
    if (Test-Path -LiteralPath (Join-Path $y $variantSettings)) { throw "Y に $variantSettings があります。checkout の外へ退避してから新しい RunId で走らせます" }
    $selection = Join-Path $y $selectionRecord
    if (Test-Path -LiteralPath $selection) { [void](Save-Evidence $context -Name 'S0-selection-before.json' -Path $selection) }
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        $summary.identity = Read-ScenarioEditor $context $session -Code 'return UnityEngine.Application.unityVersion + "|" + System.IO.Path.GetDirectoryName(UnityEngine.Application.dataPath);'
    }
}

Add-ScenarioCase $scenario -Name 'P1' -Checkout 'X' -Body {
    param($context)
    return Invoke-Publish $context
}

Add-ScenarioCase $scenario -Name 'E-C1' -Checkout 'Y' -Body {
    param($context)
    # 空の cache、取得元 X、経路 Built → Play（Play を押した時の取得）。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before'
        Open-EmptyScene $context $session
        $summary.play = Invoke-Play $context $session
        Save-YState $context 'after'
    }
}

Add-ScenarioCase $scenario -Name 'E-C2' -Checkout 'Y' -Body {
    param($context)
    # 空の cache、取得元の root が無い directory → Play（取得は NotFound、Play は候補なしで止まる）。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-ScenarioDirectory $context -Purpose 'origin-missing' -PathOnly)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before'
        Open-EmptyScene $context $session
        $summary.play = Invoke-Play $context $session
        Save-YState $context 'after'
    }
}

Add-ScenarioCase $scenario -Name 'E-C3' -Checkout 'Y' -Body {
    param($context)
    # 空の cache、取得元 X → 1 つの送る eval で窓の取得（public の Start）と Play を続けて呼ぶ（入口は走っている取得に合流する）。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before'
        Open-EmptyScene $context $session
        $summary.play = Invoke-Play $context $session -Code "var operation = $($acquire.Start); UnityEditor.EditorApplication.EnterPlaymode(); return operation + `"|`" + $($acquire.IsRunning);"
        Save-YState $context 'after'
    }
}

Add-ScenarioCase $scenario -Name 'E-C4' -Checkout 'Y' -Body {
    param($context)
    # 空の cache、取得元 X、Editor は idle → 公開入口の script → 依頼の取得（Request）の結果を読む → Play（取得は起きない）。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before'
        $summary.filesBefore = Get-RequestFiles $context
        $summary.script = Invoke-RequestScript $context
        $summary.request = Wait-RequestOutcome $context $session
        $summary.filesAfter = Get-RequestFiles $context
        [void](Save-Evidence $context -Name 'request-outcomes.txt' -Content "$($summary.request.value)")
        Save-YState $context 'after-request'
        Open-EmptyScene $context $session
        $summary.play = Invoke-Play $context $session
        Save-YState $context 'after'
    }
}

Add-ScenarioCase $scenario -Name 'E-C5' -Checkout 'Y' -Body {
    param($context)
    # 空の cache、取得元 X、Editor を起動しない → script → 2 つの名前の有無 → Editor を起動 → 依頼の取得の結果 → Editor を止める。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    Save-YState $context 'before'
    $script = Invoke-RequestScript $context
    $filesBeforeStart = Get-RequestFiles $context
    Write-ScenarioRecord $context @{ step='request-before-start'; script=$script; files=$filesBeforeStart }
    return Invoke-EditorCase $context {
        param($session, $summary)
        $summary.script = $script
        $summary.filesBeforeStart = $filesBeforeStart
        $summary.request = Wait-RequestOutcome $context $session
        $summary.filesAfter = Get-RequestFiles $context
        [void](Save-Evidence $context -Name 'request-outcomes.txt' -Content "$($summary.request.value)")
        Save-YState $context 'after'
    }
}

Add-ScenarioCase $scenario -Name 'E-C6' -Checkout 'Y' -Body {
    param($context)
    # 空の cache、取得元 X。barrier の上で取得を始め、入ったの印の後に RequestScriptReload を要求し、barrier を放さずに reload を待つ（AC8）。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before'
        $summary.reload = Invoke-ReloadDuringAcquire $context $session
    }
}

Add-ScenarioCase $scenario -Name 'E-C6b' -Checkout 'Y' -Body {
    param($context)
    # E-C6 と同じ。reload の要求は実 compile（probe の .cs を書いて import する）。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before'
        $summary.reload = Invoke-ReloadDuringAcquire $context $session -Compile
        # probe を消すと再び compile と reload が起きる。済むまで待ってから Editor を止める。
        $removed = Send-ScenarioEditor $context $session -Code $removeProbeFolder
        $summary.probeRemoved = [ordered]@{ answered=[bool]$removed.Answered; value="$($removed.Value)" }
        if (-not $context.DryRun) {
            try { [void](Wait-ScenarioEditor $context $session -Code 'return UnityEditor.EditorApplication.isCompiling.ToString();' -QuietMs 5000 -TimeoutMs 600000 -Until { param($value) $value -ceq 'False' }) }
            catch { $summary.probeRemoved.settle = "$_" }
        }
    }
}

Add-ScenarioCase $scenario -Name 'E-C6L' -Checkout 'Y' -Body {
    param($context)
    # 空の cache、取得元は S4-3b の模擬の LAN の server（X の transport の上）だけ（手元の取得元の root は無い directory）。server の
    # program.json で P1 の 1 つ目の content の file を途中で止め、stall-start の後に RequestScriptReload を求める（AC8b）。
    Set-DeliverySettings $context
    $missing = Get-ScenarioDirectory $context -Purpose 'origin-missing' -PathOnly
    $stall = if ($context.DryRun) { [ordered]@{ path=''; size=0L; stallAfterBytes=0L; contentFiles=0 } } else { Get-StallRule $context }
    return Invoke-EditorCase $context {
        param($session, $summary)
        $server = $null
        try {
            # lanBaseUrl は取得の Start の時に読まれるので、server を起動してから書く。
            $server = Start-LanServer $context (Get-XOrigin $context)
            Set-Origins $context $missing $server.Url
            Set-Program $context $server @(@{ path=$stall.path; stallAfterBytes=$stall.stallAfterBytes })
            Save-YState $context 'before'
            $summary.reload = Invoke-LanReload $context $session $server $stall
        }
        finally { Stop-LanServer $context $server }
    }
}

Add-ScenarioCase $scenario -Name 'E-C7' -Checkout 'Y' -Body {
    param($context)
    # AC9 の手順: 空の cache、取得元 X → AC8 と同じ barrier の上で取得を始める（きっかけ Manual）→ 入ったの印を読む → Play（入口は同じ入力の
    # 取得に合流する。Joined）→ record が Acquiring になるまで読む → offset A → 1 つの送る eval で IsRunning と入口の相を読んでから
    # RequestScriptReload を呼ぶ → barrier を放さずに offset A の後の domain initialized を待つ → record・isPlaying・待っていた id の結果を
    # 最初の押下の証拠として保存する → offset B → もう一度 Play → record と Title の load の記録を再押下の証拠として保存する。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        $cacheRoot = Get-CacheRoot $context
        Save-YState $context 'before'
        Open-EmptyScene $context $session
        $summary.contentFiles = if ($context.DryRun) { $null } else { Get-ContentFileCount $context }
        Send-Marker $context $session 'barrier-start'
        $started = Send-ScenarioEditor $context $session -Code (Get-EvalCode $barrierStartTemplate $cacheRoot @{ '__AFTER__'='' })
        $summary.barrierStart = [ordered]@{ answered=[bool]$started.Answered; value="$($started.Value)" }
        $first = [ordered]@{}
        [void](Send-ScenarioEditor $context $session -Code "UnityEditor.SessionState.EraseString(`"$recordKey`"); return `"erased`";")
        Send-Marker $context $session 'first-press'
        $pressOffset = Get-LogLength $session
        $sent = Send-ScenarioEditor $context $session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";'
        $first.playSend = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)" }
        if ($context.DryRun) { $summary.first = $first; return }
        try {
            $first.acquiring = Wait-LogPattern $session $pressOffset '^\[PlayEntry\] policy: .*\| record: state=Acquiring\b.*$' 600000
            if (-not $first.acquiring.line) { $first.stop = 'the Acquiring record line was not seen'; return }
            $first.offsetA = Get-LogLength $session
            $reload = Send-ScenarioEditor $context $session -Code $readWaitThenReload
            $first.waitThenReload = [ordered]@{ answered=[bool]$reload.Answered; value="$($reload.Value)" }
            $first.wait = Wait-Reload $session $first.offsetA
            if ($first.wait.outcome -ceq 'reloaded') {
                $first.record = "$(Read-ScenarioEditor $context $session -Code $readRecord)"
                $first.playing = "$(Read-ScenarioEditor $context $session -Code 'return UnityEditor.EditorApplication.isPlaying.ToString();')"
                $first.acquireState = Read-AcquireState $context $session $cacheRoot
                $first.cache = Get-CacheListing $cacheRoot
            }
        }
        catch { $first.failure = "$_" }
        finally {
            # 最初の押下の区間は offset A から offset B まで。再押下の前に保存し、再押下の結果で上書きしない（名前の接頭辞を分ける）。
            if ($first.Contains('offsetA')) { $first.log = Get-LogExcerpt $session $first.offsetA }
            [void](Save-Evidence $context -Name 'first-press.json' -Content (ConvertTo-Json -InputObject $first -Depth 6))
            $summary.first = $first
        }
        if (-not $first.Contains('wait') -or $first.wait.outcome -cne 'reloaded') { return }
        Save-YState $context 'after-first'
        Open-EmptyScene $context $session
        $summary.second = Invoke-Play $context $session -Prefix 'second-'
        Save-YState $context 'after'
    }
}

Add-ScenarioCase $scenario -Name 'E-C8' -Checkout 'Y' -Body {
    param($context)
    # E-C1 の cache（P1 が install 済み）→ Play（取得を始めない）。
    Set-DeliverySettings $context -Case 'E-C1'
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before' -Case 'E-C1'
        Open-EmptyScene $context $session
        $summary.play = Invoke-Play $context $session
        Save-YState $context 'after' -Case 'E-C1'
    }
}

Add-ScenarioCase $scenario -Name 'E-C9' -Checkout 'Y' -Body {
    param($context)
    # AC9b の手順: 空の cache、経路 Built、空の Scene → offset → 1 つの送る eval で RequestScriptReload と EnterPlaymode を続けて呼び、
    # transaction の相を読んで返す → offset の後の domain initialized を待つ → record・isPlaying を読む。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        $cacheRoot = Get-CacheRoot $context
        Save-YState $context 'before'
        Open-EmptyScene $context $session
        $press = [ordered]@{}
        [void](Send-ScenarioEditor $context $session -Code "UnityEditor.SessionState.EraseString(`"$recordKey`"); return `"erased`";")
        Send-Marker $context $session 'reload-press'
        $press.offset = Get-LogLength $session
        $sent = Send-ScenarioEditor $context $session -Code $reloadThenPlay
        $press.send = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)" }
        if ($context.DryRun) { $summary.press = $press; return }
        try {
            $press.wait = Wait-Reload $session $press.offset
            if ($press.wait.outcome -ceq 'reloaded') {
                $press.record = "$(Read-ScenarioEditor $context $session -Code $readRecord)"
                $press.playing = "$(Read-ScenarioEditor $context $session -Code 'return UnityEditor.EditorApplication.isPlaying.ToString();')"
                $press.acquireState = Read-AcquireState $context $session $cacheRoot
            }
        }
        catch { $press.failure = "$_" }
        finally {
            $press.log = Get-LogExcerpt $session $press.offset
            [void](Save-Evidence $context -Name 'reload-press.json' -Content (ConvertTo-Json -InputObject $press -Depth 6))
            $summary.press = $press
        }
    }
}

Add-ScenarioCase $scenario -Name 'Cleanup' -Body {
    param($context)
    # Y の管理する file（設定と compile の probe）を書く前へ戻し、run の外部 root（case ごとの cache）を消す。外部 command を走らせない。
    [void](Reset-ScenarioFiles $context -Checkout 'Y')
    [void](Remove-ScenarioDirectories $context)
    Write-ScenarioRecord $context @{ step='cleanup'; dryRun=[bool]$context.DryRun }
    return @{ cleaned=$true }
}

$checkoutRoots = @{}
if ($XRoot) { $checkoutRoots.X = $XRoot }
if ($YRoot) { $checkoutRoots.Y = $YRoot }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[s43c] done: $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
