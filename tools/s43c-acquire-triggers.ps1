<#
.SYNOPSIS
    S4-3c（取得を始めるきっかけ）の実 Editor の検証（E 系列）の case の列を実行する。
.DESCRIPTION
    Phase B の初期 gate と Phase C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s43c` で、
    checkout X（batch で publish する）と checkout Y（X を取得元にして取得し、Play する。別の Library）を使い、
    HANDOFF §5 の表の順で case を走らせる。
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
# E-C6b の実 compile の probe。Editor の asmdef の下には ignore される置き場が無いので、ignore される Assets/OsmPlaySnapshot/ の
# Editor folder（Unity の既定の Editor assembly）に置く（管理する file にするため。Play snapshot の回収は名前の形の違う folder に触れない）。
$compileProbe = 'unity/Assets/OsmPlaySnapshot/Editor/S43cCompileProbe.cs'
$compileProbeAsset = 'Assets/OsmPlaySnapshot/Editor/S43cCompileProbe.cs'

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

function Get-CacheRoot([psobject]$Context) {
    # cache は case ごとの外部 root（各 case は空の cache から始める）。
    return Get-ScenarioDirectory $Context -Purpose "cache-$($Context.Case)" -PathOnly
}

function Set-DeliverySettings([psobject]$Context) {
    # Y の cache は case ごとの外部 root の下。budget は既定の 10 GiB（今ある他の欄は残す）。
    $path = Join-Path $Context.Roots['Y'] $deliverySettings
    $settings = if (Test-Path -LiteralPath $path) { Get-Content -Raw -LiteralPath $path | ConvertFrom-Json -AsHashtable } else { @{} }
    $settings.cacheRoot = Get-CacheRoot $Context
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

function Save-YState([psobject]$Context, [string]$Point) {
    # cache の一覧と receipt、選んだ base の記録を残す。
    $cacheRoot = Get-CacheRoot $Context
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
