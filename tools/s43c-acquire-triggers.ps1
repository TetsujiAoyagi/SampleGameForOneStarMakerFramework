<#
.SYNOPSIS
    S4-3c（取得を始めるきっかけ）の実 Editor の検証（E 系列）の case の列を実行する。
.DESCRIPTION
    Phase B の初期 gate と Phase C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s43c` で、
    checkout X（batch で publish する）と checkout Y（X を取得元にして取得し、Play する。別の Library）を使い、
    HANDOFF §5 の表の順で case を走らせる（S0・P1・E-C1〜E-C5・E-C6・E-C6b・E-C7・E-C8・Cleanup）。
    checkout の用意と事前確認、process の起動と終了の確認、Editor の adapter、run の root と外部 root、証拠の置き場は基盤が持つ
    （契約は tools/Harness/README.md の「実機の検証の scenario」）。この file が持つのは S4-3c に固有の物だけ: case の列、設定の file、
    eval の code、保存する証拠。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §2.5（AC8 など）と §5 の表のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。
.PARAMETER Only
    走らせる case（既定は全て）。Phase B の初期 gate は S0・P1・E-C6・E-C6b・Cleanup。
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
$launcher = 'SampleGame.DependOnAll.Editor.Build.ContentAcquireLauncher'
$outcomesKey = 'OSM.ContentAcquire.Outcomes.v1'
$recordKey = 'OSM.PlayEntry.Record.v1'
$ledgerKey = 'OSM.ContentDelivery.PlayBridge.v1'
$requestFile = 'unity/UserSettings/OSMContentAcquireRequest.json'
$processingFile = 'unity/UserSettings/OSMContentAcquireRequest.processing.json'
$requestScript = 'tools/content-acquire-request.ps1'
# E-C6b の実 compile の probe。Editor の asmdef の下には ignore される置き場が無いので、ignore される Assets/OsmPlaySnapshot/ の
# Editor folder（Unity の既定の Editor assembly）に置く（管理する file にするため。Play snapshot の回収は名前の形の違う folder に触れない）。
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
var t = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntrySettings, SampleGame.DependOnAll.Editor");
var r = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryRoute, SampleGame.DependOnAll.Editor");
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
t.GetProperty("RunPurpose", f).SetValue(null, "$purpose");
t.GetProperty("Route", f).SetValue(null, System.Enum.Parse(r, "$Route"));
return "set";
"@
}
$readEntrySettings = @'
var t = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntrySettings, SampleGame.DependOnAll.Editor");
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
return t.GetProperty("RunPurpose", f).GetValue(null) + "|" + t.GetProperty("Route", f).GetValue(null);
'@
$readOutcomes = "return $launcher.IsRunning + `"|`" + $launcher.LastOperation + `"\n@@`" + UnityEditor.SessionState.GetString(`"$outcomesKey`", `"`") + `"\n@@`" + $launcher.LastResultJson;"

# AC8 の barrier: reload の印を置き、製品の既定の port のうち取得の関数だけを包んだ port で internal の Start(ContentAcquirePorts) を呼ぶ。
# 包んだ関数は本体の取得に入る前に「入った」の印を置き、barrier（AppDomain の data に置く）が放されるまで待つ。reload の保留の取得と
# 解放は包まないので、製品の保留の道を通る。__MARK__ を送る GUID に、__AFTER__ を入ったの印の後の文（reload の要求）に置き換える。
$barrierStartTemplate = @'
var domain = System.AppDomain.CurrentDomain;
domain.SetData("OSM.S43c.ReloadMark", "__MARK__");
var entered = new System.Threading.ManualResetEventSlim(false);
var barrier = new System.Threading.Tasks.TaskCompletionSource<bool>(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
domain.SetData("OSM.S43c.Barrier", barrier);
domain.SetData("OSM.S43c.BarrierEntered", "");
var fs = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var fi = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var launcher = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.ContentAcquireLauncher, SampleGame.DependOnAll.Editor");
var defaults = launcher.GetMethod("DefaultPorts", fs).Invoke(null, null);
var portsType = defaults.GetType();
var original = (System.Func<OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionRequest,
    System.Collections.Generic.IReadOnlyList<OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionOrigin>,
    OneStarMaker.Runtime.BuildContent.Distribution.ContentCacheStore,
    System.IProgress<OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionProgress>,
    System.Threading.CancellationToken,
    System.Threading.Tasks.Task<OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionResult>>)portsType.GetProperty("Acquire", fi).GetValue(defaults);
System.Func<OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionRequest,
    System.Collections.Generic.IReadOnlyList<OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionOrigin>,
    OneStarMaker.Runtime.BuildContent.Distribution.ContentCacheStore,
    System.IProgress<OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionProgress>,
    System.Threading.CancellationToken,
    System.Threading.Tasks.Task<OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionResult>> wrapped = (request, origins, store, progress, token) =>
{
    domain.SetData("OSM.S43c.BarrierEntered", "entered");
    entered.Set();
    // eval の code には using が無いので、拡張 method は型の名前で呼ぶ。
    return System.Threading.Tasks.TaskExtensions.Unwrap(barrier.Task.ContinueWith(_ => original(request, origins, store, progress, token),
        System.Threading.CancellationToken.None, System.Threading.Tasks.TaskContinuationOptions.None, System.Threading.Tasks.TaskScheduler.Default));
};
var ports = portsType.GetMethod("WithAcquire", fi).Invoke(defaults, new object[] { wrapped });
var start = launcher.GetMethod("Start", fs, null, new[] { portsType }, null);
var operation = start.Invoke(null, new[] { ports });
var wasEntered = entered.Wait(30000);
var running = launcher.GetProperty("IsRunning").GetValue(null);
__AFTER__
return operation + "|" + wasEntered + "|" + running;
'@
$requestScriptReload = 'UnityEditor.EditorUtility.RequestScriptReload();'
# 真の間の読み: IsRunning、置いた印、入ったの印、compile 中か。
$readHeld = @"
var domain = System.AppDomain.CurrentDomain;
return $launcher.IsRunning + "|" + (domain.GetData("OSM.S43c.ReloadMark") as string ?? "") + "|" + (domain.GetData("OSM.S43c.BarrierEntered") as string ?? "")
    + "|" + UnityEditor.EditorApplication.isCompiling;
"@
$releaseBarrier = @'
var barrier = System.AppDomain.CurrentDomain.GetData("OSM.S43c.Barrier") as System.Threading.Tasks.TaskCompletionSource<bool>;
if (barrier == null) return "no-barrier";
barrier.TrySetResult(true);
return "released";
'@
$importProbe = "UnityEditor.AssetDatabase.ImportAsset(`"$compileProbeAsset`", UnityEditor.ImportAssetOptions.ForceUpdate); return UnityEditor.EditorApplication.isCompiling.ToString();"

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
var waiting = (bool)System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryInterceptor, SampleGame.DependOnAll.Editor")
    .GetProperty("IsWaitingForAcquisition", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var running = $launcher.IsRunning;
UnityEditor.EditorUtility.RequestScriptReload();
return running + "|" + (waiting ? "Acquiring" : "other");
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
    if (-not $Case) { $Case = $Context.Case }
    return Get-ScenarioDirectory $Context -Purpose "cache-$Case" -PathOnly
}

function Set-DeliverySettings([psobject]$Context, [string]$Case = '') {
    # Y の cache は case ごとの外部 root の下。budget は既定の 10 GiB（今ある他の欄は残す）。
    if (-not $Case) { $Case = $Context.Case }
    $path = Join-Path $Context.Roots['Y'] $deliverySettings
    $settings = if (Test-Path -LiteralPath $path) { Get-Content -Raw -LiteralPath $path | ConvertFrom-Json -AsHashtable } else { @{} }
    # 作るのは基盤（外部 root に印を置く）。製品が先に作ると、Cleanup が「この run の物でない」として消さない。
    $settings.cacheRoot = Get-ScenarioDirectory $Context -Purpose "cache-$Case"
    $settings.budget = 10737418240
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $deliverySettings -Content ($settings | ConvertTo-Json -Depth 4))
    Write-ScenarioRecord $Context @{ step='delivery'; cacheRoot=$settings.cacheRoot }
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
    if (Test-Path -LiteralPath $staging) { $listing.staging = @(Get-ChildItem -LiteralPath $staging -Directory | ForEach-Object { $_.Name }) }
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

function Invoke-HeldReload([psobject]$Context, [psobject]$Session, [switch]$Compile) {
    # AC8 の順: 印を置く → barrier の上で始める → 入ったの印を読む → reload を要求する → 真の間に印を読む → barrier を放す →
    # 終わりと reload を待つ。E-C6 は RequestScriptReload を同じ送る eval で呼ぶ。E-C6b は、入ったの印の後に probe を管理する file として
    # 書き、次の送る eval で import して実 compile を起こす（probe を先に書くと、取得の前に Editor が import して compile が済みうる）。
    $mark = [Guid]::NewGuid().ToString('N')
    $observation = [ordered]@{ mark=$mark; compile=[bool]$Compile; reads=[Collections.Generic.List[object]]::new() }
    Send-Marker $Context $Session 'held-start'
    $after = if ($Compile) { '' } else { $requestScriptReload }
    $sent = Send-ScenarioEditor $Context $Session -Code $barrierStartTemplate.Replace('__MARK__', $mark).Replace('__AFTER__', $after)
    $observation.start = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)" }
    if ($Context.DryRun) { return $observation }
    if ($Compile) {
        [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $compileProbe -Content "#nullable enable`n`ninternal static class S43cCompileProbe`n{`n    internal const string Mark = `"$mark`";`n}`n")
        $imported = Send-ScenarioEditor $Context $Session -Code $importProbe
        $observation.import = [ordered]@{ answered=[bool]$imported.Answered; value="$($imported.Value)" }
    }
    # 真の間の読み（1 回以上）。compile の case は compile が済むまで読み続け、済んだ後にもう 1 回読む（保留が compile の後の reload を止めて
    # いることを見る）。各読みは基盤の原応答にも残る。
    $observation.reads.Add([ordered]@{ utc=[DateTime]::UtcNow.ToString('o'); value="$(Read-ScenarioEditor $Context $Session -Code $readHeld)" })
    try {
        $settled = Wait-ScenarioEditor $Context $Session -Code $readHeld -TimeoutMs 300000 -Until { param($value) "$value".Split('|')[3] -ceq 'False' -or "$value".Split('|')[0] -ceq 'False' }
        $observation.reads.Add([ordered]@{ utc=[DateTime]::UtcNow.ToString('o'); value="$settled" })
    }
    catch { $observation.settle = "compile did not settle within 300 seconds: $_" }
    $observation.reads.Add([ordered]@{ utc=[DateTime]::UtcNow.ToString('o'); value="$(Read-ScenarioEditor $Context $Session -Code $readHeld)" })
    Send-Marker $Context $Session 'held-release'
    $released = Send-ScenarioEditor $Context $Session -Code $releaseBarrier
    $observation.release = [ordered]@{ answered=[bool]$released.Answered; value="$($released.Value)" }
    # 終わりと reload: 印が消え（domain が替わり）、走っていない状態になるまで読む。期限が切れても読めた値を残す（合否は判定の担当）。
    try {
        $observation.afterReload = "$(Wait-ScenarioEditor $Context $Session -Code $readHeld -QuietMs 5000 -TimeoutMs 1800000 -Until { param($value) $p = "$value".Split('|'); $p[0] -ceq 'False' -and $p[1].Length -eq 0 })"
        $observation.reloaded = $true
    }
    catch {
        $observation.reloaded = $false
        $observation.reloadWait = "$_"
        $observation.afterReload = "$(Read-ScenarioEditor $Context $Session -Code $readHeld)"
    }
    [void](Save-Evidence $Context -Name 'outcomes.txt' -Content "$(Read-ScenarioEditor $Context $Session -Code $readOutcomes)")
    [void](Save-Evidence $Context -Name 'held-reload.json' -Content (ConvertTo-Json -InputObject $observation -Depth 5))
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
    # Editor の log（基盤が保存する file）を、Play への移行の間に eval を送らずに読む。Offset の後に Pattern に合う行が出るまで待つ。
    if ($Session.DryRun) { return $null }
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ([DateTime]::UtcNow -lt $deadline) {
        $stream = [IO.FileStream]::new($Session.LogPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
        try {
            [void]$stream.Seek([Math]::Min($Offset, $stream.Length), [IO.SeekOrigin]::Begin)
            $text = [IO.StreamReader]::new($stream).ReadToEnd()
        }
        finally { $stream.Dispose() }
        $match = [regex]::Match($text, $Pattern, [Text.RegularExpressions.RegexOptions]::Multiline)
        if ($match.Success) { return $match.Value }
        Start-Sleep -Milliseconds 2000
    }
    return $null
}

function Open-EmptyScene([psobject]$Context, [psobject]$Session) {
    # 開いている Scene が入口の BuiltWithReusableScenes で拒まれないよう、各 Play の前に空の Scene を開く。
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
}

function Invoke-Play([psobject]$Context, [psobject]$Session, [string]$Code = 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";',
    [scriptblock]$WhileWaiting = $null) {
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
        Read-PlayOutcome $Context $Session $offset $summary
    }
    catch { $summary.failure = "$_" }
    finally { [void](Save-Evidence $Context -Name 'play.json' -Content (ConvertTo-Json -InputObject $summary -Depth 5)) }
    return $summary
}

function Read-PlayOutcome([psobject]$Context, [psobject]$Session, [long]$Offset, [Collections.IDictionary]$Summary) {
    # record の終わりの 1 行を待ち、record・isPlaying・ledger・Title の load の記録・取得の結果を Summary に書く（Play に入っていれば出る）。
    $summary = $Summary
    $final = Wait-LogLine $Session $Offset '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|Blocked|StartupFailed)\b.*$' 1800000
    $summary.finalLine = "$final"
    $summary.observed = [bool]$final
    # EnteredPlay の後は起動の観測の窓（15 秒）を過ぎるまで待ってから読む（入口の record が起動の失敗を数え終わる）。
    $quiet = if ("$final" -match 'state=EnteredPlay') { 20000 } else { 3000 }
    try { $summary.record = "$(Wait-ScenarioEditor $Context $Session -Code $readRecord -QuietMs $quiet -TimeoutMs 120000 -Until { param($value) "$value".Length -gt 0 })" }
    catch { $summary.recordReason = "$_" }
    [void](Save-Evidence $Context -Name 'play-record.txt' -Content "$($summary.record)")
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
    [void](Save-Evidence $Context -Name 'outcomes.txt' -Content "$(Read-ScenarioEditor $Context $Session -Code $readOutcomes)")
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
        $summary.play = Invoke-Play $context $session -Code "var operation = $launcher.Start(); UnityEditor.EditorApplication.EnterPlaymode(); return operation + `"|`" + $launcher.IsRunning;"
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
    # 空の cache、取得元 X。barrier の上で取得を始め、入ったの印の後に RequestScriptReload を要求する（AC8）。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before'
        $summary.held = Invoke-HeldReload $context $session
        Save-YState $context 'after'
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
        $summary.held = Invoke-HeldReload $context $session -Compile
        Save-YState $context 'after'
        # probe を消すと再び compile と reload が起きる。済むまで待ってから Editor を止める。
        $removed = Send-ScenarioEditor $context $session -Code $removeProbeFolder
        $summary.probeRemoved = [ordered]@{ answered=[bool]$removed.Answered; value="$($removed.Value)" }
        if (-not $context.DryRun) {
            try { [void](Wait-ScenarioEditor $context $session -Code 'return UnityEditor.EditorApplication.isCompiling.ToString();' -QuietMs 5000 -TimeoutMs 600000 -Until { param($value) $value -ceq 'False' }) }
            catch { $summary.probeRemoved.settle = "$_" }
        }
    }
}

Add-ScenarioCase $scenario -Name 'E-C7' -Checkout 'Y' -Body {
    param($context)
    # 空の cache、取得元 X → barrier の上で取得を始める（AC8 と同じ包み。手元の取得元の取得は数秒で終わり、待ちの間に reload を届けられない
    # ため）→ Play（入口は同じ入力の走っている取得に合流して待つ）→ record が取得の待ちになったら、1 つの送る eval で IsRunning と入口の相を
    # 読んで script の reload を求める → barrier を放す → record の終わりを待つ。
    Set-DeliverySettings $context
    Set-OriginRoot $context (Get-XOrigin $context)
    return Invoke-EditorCase $context {
        param($session, $summary)
        Save-YState $context 'before'
        Open-EmptyScene $context $session
        Send-Marker $context $session 'barrier-start'
        $started = Send-ScenarioEditor $context $session -Code $barrierStartTemplate.Replace('__MARK__', [Guid]::NewGuid().ToString('N')).Replace('__AFTER__', '')
        $summary.barrierStart = [ordered]@{ answered=[bool]$started.Answered; value="$($started.Value)" }
        $summary.play = Invoke-Play $context $session -WhileWaiting {
            param($offset)
            $waiting = [ordered]@{ observed=$false }
            try {
                # 取得の待ちの record の 1 行（Edit mode のまま。移行の前なので eval を送ってよい）。
                $acquiring = Wait-LogLine $session $offset '^\[PlayEntry\] policy: .*\| record: state=Acquiring\b.*$' 600000
                if (-not $acquiring) { $waiting.reason = 'the Acquiring record line was not seen'; return $waiting }
                $waiting.acquiringLine = "$acquiring"
                $sent = Send-ScenarioEditor $context $session -Code $readWaitThenReload
                $waiting.observed = $true
                $waiting.answered = [bool]$sent.Answered
                $waiting.value = "$($sent.Value)"
            }
            finally {
                # reload の要求の後に barrier を放す（保留が効いていれば同じ domain に barrier が残る。読めなければ no-barrier）。
                Send-Marker $context $session 'barrier-release'
                $released = Send-ScenarioEditor $context $session -Code $releaseBarrier
                $waiting.release = [ordered]@{ answered=[bool]$released.Answered; value="$($released.Value)" }
            }
            return $waiting
        }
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
