[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [Parameter(Mandatory)][string]$Commit,
    [ValidateSet('Smoke','F0','F1','F2','FT','GT')][string[]]$Only = @('F0','F1','F2'),
    [string]$UnityExe = '',
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

$editorRoot = if (Test-Path -LiteralPath 'D:/UnityEditor') { 'D:/UnityEditor' } else { Join-Path $env:ProgramFiles 'Unity/Hub/Editor' }
$scenario = New-Scenario -Name 's5d2-play-entry' -Checkout 'E' -UnityRoot $editorRoot -UnityExe $UnityExe
$project = 'tools/fixtures/s5d2/project.patch'
$registered = @($project, 'tools/fixtures/s5d2/adopted.patch')
$describe = 'return PlayEntryFixture.HarborFixtureEditor.Describe();'

function Remove-SampleGame([object]$Context) {
    $projectDirectory = $Context.State.Checkouts[$Context.Checkout].Root
    $removed = Invoke-ScenarioCommand $Context -Executable 'git' -WorkingDirectory $projectDirectory -Arguments @(
        'rm', '-rq', '--', 'unity/Assets/SampleGame', 'unity/Assets/SampleGame.meta')
    if ($removed.Status -eq 'dry-run') { return }
    if ($removed.ExitCode -ne 0 -or !$removed.Signaled) { throw 'SampleGame exclusion did not complete.' }
    foreach ($path in @('unity/Assets/SampleGame', 'unity/Assets/SampleGame.meta')) {
        if (Test-Path -LiteralPath (Join-Path $projectDirectory $path)) { throw "Fixture exclusion left $path." }
    }
    Write-ScenarioRecord $Context @{ step='samplegame-excluded'; present=$false }
}

function Set-IsolatedCache([object]$Context) {
    $cache = Get-ScenarioDirectory $Context -Purpose "cache-$($Context.Case)-$($Context.Attempt.Number)"
    $settings = @{ cacheRoot=$cache; budget=67108864 } | ConvertTo-Json
    [void](Set-ScenarioFile $Context -Checkout 'E' -Path 'unity/UserSettings/OSMContentDelivery.json' -Content $settings)
}

function Write-EditorResponse([object]$Context, [object]$Session, [string]$Name, [string]$Code) {
    $reply = Read-ScenarioEditor $Context $Session -Code $Code
    if ([string]::IsNullOrWhiteSpace($reply)) { throw "Editor observation $Name was empty." }
    [void](Save-ScenarioArtifact $Context -Name "$Name.json" -Content $reply)
    return $reply
}

function Initialize-EditorState([object]$Context, [object]$Session) {
    $code = @'
var target = UnityEditor.BuildTarget.StandaloneWindows64;
if (UnityEditor.EditorUserBuildSettings.activeBuildTarget != target)
    UnityEditor.EditorUserBuildSettings.SwitchActiveBuildTarget(UnityEditor.BuildTargetGroup.Standalone, target);
UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null;
return UnityEditor.EditorUserBuildSettings.activeBuildTarget.ToString();
'@
    [void](Send-ScenarioEditor $Context $Session -Code $code)
    $ready = @'
if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating) return "pending";
return System.Text.Json.JsonSerializer.Serialize(new {
    target = UnityEditor.EditorUserBuildSettings.activeBuildTarget.ToString(),
    startScene = UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene != null,
    dirty = UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty
});
'@
    $value = Wait-ScenarioEditor $Context $Session -Code $ready -TimeoutMs 120000 -Until { param($x) $x -match '^\{' }
    [void](Save-ScenarioArtifact $Context -Name 'editor-preconditions.json' -Content $value)
    $observed = $value | ConvertFrom-Json
    if ($observed.target -ne 'StandaloneWindows64' -or $observed.startScene -or $observed.dirty) {
        throw 'Editor preconditions for the planned run were not established.'
    }
}

function Initialize-Fixture([object]$Context, [object]$Session, [string]$ExpectedHost) {
    Initialize-EditorState $Context $Session
    [void](Send-ScenarioEditor $Context $Session -Code @'
const string key = "OSM.S5d2.FixturePreparation";
UnityEditor.SessionState.EraseString(key);
UnityEditor.EditorApplication.delayCall += () =>
{
    try { UnityEditor.SessionState.SetString(key, PlayEntryFixture.HarborFixtureEditor.Prepare()); }
    catch (System.Exception ex) { UnityEditor.SessionState.SetString(key, "error: " + ex.Message); }
};
return "fixture preparation scheduled";
'@)
    $prepared = Wait-ScenarioEditor $Context $Session -TimeoutMs 120000 -Code @'
return UnityEditor.SessionState.GetString("OSM.S5d2.FixturePreparation", "");
'@ -Until { param($value) ![string]::IsNullOrWhiteSpace($value) }
    if ($prepared -like 'error:*') { throw $prepared }
    [void](Save-ScenarioArtifact $Context -Name 'fixture-prepared.json' -Content $prepared)
    if ($ExpectedHost -eq 'Ready') {
        [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorUtility.RequestScriptReload(); return "reload";')
    }
    $observed = Wait-ScenarioEditor $Context $Session -Code $describe -TimeoutMs 120000 -Until {
        param($value)
        if ($value -notmatch '^\{') { return $false }
        $data = $value | ConvertFrom-Json
        $hostName = $data.play.Fields | Where-Object Key -EQ 'Policy.Host'
        return $hostName.Value -eq $ExpectedHost
    }.GetNewClosure()
    $state = $observed | ConvertFrom-Json
    if (@($state.assemblies | Where-Object { $_ -like 'SampleGame.*' }).Count -ne 0) {
        throw 'SampleGame assemblies were loaded in the fixture Editor.'
    }
    [void](Save-ScenarioArtifact $Context -Name 'fixture-initial-state.json' -Content $observed)
    [void](Write-EditorResponse $Context $Session 'fixture-asmdefs' @'
var definitions = new System.Collections.Generic.SortedDictionary<string, string>(System.StringComparer.Ordinal);
foreach (var path in System.IO.Directory.GetFiles("Assets/PlayEntryFixture", "*.asmdef", System.IO.SearchOption.AllDirectories))
    definitions.Add(path, System.IO.File.ReadAllText(path));
return System.Text.Json.JsonSerializer.Serialize(definitions);
'@)
}

function Invoke-PlayPress([object]$Context, [object]$Session, [string]$Name, [string]$Marker = '') {
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "enter";')
    $observed = Wait-ScenarioEditor $Context $Session -Code $describe -TimeoutMs 120000 -Until {
        param($value)
        if ($value -notmatch '^\{') { return $false }
        $state = $value | ConvertFrom-Json
        return $state.playing -and (!$Marker -or $state.marker -eq $Marker)
    }.GetNewClosure()
    [void](Save-ScenarioArtifact $Context -Name "$Name-play.json" -Content $observed)
}

function Invoke-PlayExit([object]$Context, [object]$Session, [string]$Name) {
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exit";')
    $observed = Wait-ScenarioEditor $Context $Session -Code $describe -TimeoutMs 120000 -Until {
        param($value)
        if ($value -notmatch '^\{') { return $false }
        $state = $value | ConvertFrom-Json
        return !$state.playing -and !$state.transitioning
    }
    [void](Save-ScenarioArtifact $Context -Name "$Name-exit.json" -Content $observed)
}

function Read-PassiveArtifacts([object]$Context, [object]$Session, [string]$Name) {
    $code = @'
var names = new [] { "UserSettings/OSMContentDelivery.json", "UserSettings/OSMContentPin.json",
    "UserSettings/OSMContentBaseSelection.json", "UserSettings/OSMContentAcquireRequest.json",
    "UserSettings/OSMContentAcquireRequest.processing.json" };
var settings = new System.Collections.Generic.SortedDictionary<string, string>();
foreach (var name in names)
    settings[name] = System.IO.File.Exists(name) ? System.Convert.ToBase64String(System.IO.File.ReadAllBytes(name)) : "";
return System.Text.Json.JsonSerializer.Serialize(new {
    settings,
    record = OneStarMaker.Editor.Play.PlayEntry.ReadLastRecord().Json,
    declaration = UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.RunPurpose"),
    route = UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.Route"),
    wait = UnityEditor.SessionState.GetString("OSM.ContentAcquire.RequestWait.v1", "")
});
'@
    [void](Write-EditorResponse $Context $Session $Name $code)
    $cacheRoot = Get-ScenarioDirectory $Context -Purpose "cache-$($Context.Case)-$($Context.Attempt.Number)" -PathOnly
    $files = @(Get-ChildItem -LiteralPath $cacheRoot -File -Recurse -Force | Sort-Object FullName | ForEach-Object {
        @{ path = [IO.Path]::GetRelativePath($cacheRoot, $_.FullName); bytes = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName).Hash }
    })
    [void](Save-ScenarioArtifact $Context -Name "$Name-cache.json" -Content (ConvertTo-Json -InputObject $files -Compress))
}

$restoreCaseSettings = {
    param($context, $result)
    if ($result.Restored) { [void](Reset-ScenarioFiles $context -Checkout E) }
}

Add-ScenarioCase $scenario -Name Smoke -Checkout E -Patches $registered -After $restoreCaseSettings -Body {
    param($context)
    Remove-SampleGame $context
    Set-IsolatedCache $context
    $session = Start-ScenarioEditor $context
    if ($session.DryRun) { return @{ DryRun=$true } }
    try {
        Initialize-Fixture $context $session Ready
        Invoke-PlayPress $context $session 'smoke' 'source-marker'
        [void](Write-EditorResponse $context $session 'smoke-window' @'
var t = typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly.GetType("OneStarMaker.Editor.Play.PlayEntryWindow", true);
t.GetMethod("OpenFromMenu", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
var windows = UnityEngine.Resources.FindObjectsOfTypeAll(t);
return System.Text.Json.JsonSerializer.Serialize(new { windows = windows.Length, state = OneStarMaker.Editor.Play.PlayEntry.ReadState() });
'@)
        Invoke-PlayExit $context $session 'smoke'
    }
    finally { [void](Stop-ScenarioEditor $context $session) }
}

Add-ScenarioCase $scenario -Name F0 -Checkout E -Patches $project -After $restoreCaseSettings -Body {
    param($context)
    Remove-SampleGame $context
    Set-IsolatedCache $context
    $orphan = '{"version":1,"requestId":"unowned","requestedUtc":"2026-12-29T00:00:00Z","source":"fixture"}'
    [void](Set-ScenarioFile $context -Checkout 'E' -Path 'unity/UserSettings/OSMContentAcquireRequest.processing.json' -Content $orphan)
    $session = Start-ScenarioEditor $context
    if ($session.DryRun) { return @{ DryRun=$true } }
    try {
        Initialize-Fixture $context $session Unadopted
        Read-PassiveArtifacts $context $session 'f0-before'
        [void](Send-ScenarioEditor $context $session -Code @'
var assembly = typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly;
var methods = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
assembly.GetType("OneStarMaker.Editor.Play.PlayEntryWindow", true).GetMethod("OpenFromMenu", methods).Invoke(null, null);
assembly.GetType("OneStarMaker.Editor.Play.ContentDeliveryWindow", true).GetMethod("Open", methods).Invoke(null, null);
return OneStarMaker.Editor.Play.PlayEntry.Select("harbor", OneStarMaker.Editor.Play.PlayEntryRoute.Source).Status.ToString();
'@)
        Invoke-PlayPress $context $session 'f0'
        Invoke-PlayExit $context $session 'f0'
        Read-PassiveArtifacts $context $session 'f0-after'
    }
    finally { [void](Stop-ScenarioEditor $context $session) }
}

Add-ScenarioCase $scenario -Name F1 -Checkout E -Patches ($registered + 'tools/fixtures/s5d2/runner.patch') -After $restoreCaseSettings -Body {
    param($context)
    Remove-SampleGame $context
    Set-IsolatedCache $context
    $session = Start-ScenarioEditor $context
    if ($session.DryRun) { return @{ DryRun=$true } }
    try {
        Initialize-Fixture $context $session Ready
        [void](Send-ScenarioEditor $context $session -Code @'
UnityEngine.Debug.Log(OneStarMaker.Editor.Play.PlayEntry.Select("harbor", OneStarMaker.Editor.Play.PlayEntryRoute.Built).Status);
System.Environment.SetEnvironmentVariable("HARBOR_CONTENT__RUNTIMEMODE", "directory");
UnityEditor.EditorApplication.EnterPlaymode();
return "entry-requested";
'@)
        $conflict = Wait-ScenarioEditor $context $session -Code $describe -TimeoutMs 60000 -Until {
            param($value) $value -match 'DirectoryWithReusableScenes'
        }
        [void](Save-ScenarioArtifact $context -Name 'f1-ordinary-prefixed-scene.json' -Content $conflict)
        [void](Send-ScenarioEditor $context $session -Code @'
System.Environment.SetEnvironmentVariable("HARBOR_CONTENT__RUNTIMEMODE", null);
return OneStarMaker.Editor.Play.PlayEntry.Select("harbor", OneStarMaker.Editor.Play.PlayEntryRoute.Source).Status.ToString();
'@)
        foreach ($press in 1,2) {
            Invoke-PlayPress $context $session "f1-$press" 'source-marker'
            [void](Write-EditorResponse $context $session "f1-$press-game-view" @'
var t = typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly.GetType("OneStarMaker.Editor.Play.PlayStateGameView", true);
var count = (int)t.GetProperty("Count", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
return System.Text.Json.JsonSerializer.Serialize(new { count, state = OneStarMaker.Editor.Play.PlayEntry.ReadState() });
'@)
            Invoke-PlayExit $context $session "f1-$press"
        }
        [void](Send-ScenarioEditor $context $session -Code 'return PlayEntryFixture.HarborRunnerProbe.Start();')
        $outcome = Wait-ScenarioEditor $context $session -Code 'return PlayEntryFixture.HarborRunnerProbe.Read();' -TimeoutMs 180000 -Until {
            param($value) $value -match '"finished":true'
        }
        [void](Save-ScenarioArtifact $context -Name 'f1-runner.json' -Content $outcome)
        $runnerExit = Wait-ScenarioEditor $context $session -Code $describe -TimeoutMs 60000 -Until {
            param($value)
            if ($value -notmatch '^\{') { return $false }
            $state = $value | ConvertFrom-Json
            return !$state.playing -and !$state.transitioning
        }
        [void](Save-ScenarioArtifact $context -Name 'f1-runner-exit.json' -Content $runnerExit)
    }
    finally { [void](Stop-ScenarioEditor $context $session) }
}

Add-ScenarioCase $scenario -Name F2 -Checkout E -Patches $registered -After $restoreCaseSettings -Body {
    param($context)
    Remove-SampleGame $context
    Set-IsolatedCache $context
    $session = Start-ScenarioEditor $context
    if ($session.DryRun) { return @{ DryRun=$true } }
    try {
        Initialize-Fixture $context $session Ready
        [void](Send-ScenarioEditor $context $session -Code @'
const string key = "OSM.S5d2.FixturePublish";
UnityEditor.SessionState.EraseString(key);
UnityEditor.EditorApplication.delayCall += () =>
{
    try
    {
        PlayEntryFixture.HarborFixtureEditor.Publish();
        UnityEditor.SessionState.SetString(key, System.IO.File.ReadAllText("UserSettings/HarborPublish.json"));
    }
    catch (System.Exception ex) { UnityEditor.SessionState.SetString(key, "error: " + ex.Message); }
};
return "publish scheduled";
'@)
        $published = Wait-ScenarioEditor $context $session -Code @'
return UnityEditor.SessionState.GetString("OSM.S5d2.FixturePublish", "");
'@ -TimeoutMs 1500000 -Until { param($value) $value -match '"identity":' -or $value -like 'error:*' }
        if ($published -like 'error:*') { throw $published }
        [void](Save-ScenarioArtifact $context -Name 'f2-publish.json' -Content $published)
        [void](Send-ScenarioEditor $context $session -Code @'
UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
return OneStarMaker.Editor.Play.PlayEntry.Select("harbor", OneStarMaker.Editor.Play.PlayEntryRoute.Built).Status.ToString();
'@)
        Invoke-PlayPress $context $session 'f2' 'built-marker'
        $registeredContent = Wait-ScenarioEditor $context $session -Code 'return PlayEntryFixture.HarborFixtureEditor.Registered();' -TimeoutMs 60000 -Until {
            param($value) $value -match '"status":"Available"'
        }
        [void](Save-ScenarioArtifact $context -Name 'f2-runtime-cache.json' -Content $registeredContent)
        $registeredRows = ($registeredContent | ConvertFrom-Json).entries
        foreach ($row in $registeredRows) {
            [void](Save-ScenarioArtifact $context -Name "f2-receipt-$($row.Revision).json" -Path (Join-Path (Split-Path $row.path) 'receipt.json'))
        }
        $publishPath = ($published | ConvertFrom-Json).path
        [void](Save-ScenarioArtifact $context -Name 'f2-transport.json' -Path (Join-Path $publishPath 'transport.json'))
        Invoke-PlayExit $context $session 'f2'
    }
    finally { [void](Stop-ScenarioEditor $context $session) }
}

Add-ScenarioCase $scenario -Name FT -Checkout E -Patches ($registered + 'tools/fixtures/s5d2/editmode.patch') -After $restoreCaseSettings -Body {
    param($context)
    Remove-SampleGame $context
    Set-IsolatedCache $context
    $session = Start-ScenarioEditor $context
    if (!$session.DryRun) {
        try { Initialize-Fixture $context $session Ready }
        finally { [void](Stop-ScenarioEditor $context $session) }
    }
    Invoke-ScenarioTests $context -WithGraphics -Filter '^(?:PlayEntryFixture\.Tests\.PublicPlayEntryTests|OneStarMaker\.Tests\.Editor\.Play\.PlayFixtureOverlayConnectionTests)(?:\.|$)'
}

Add-ScenarioCase $scenario -Name GT -Checkout E -Body {
    param($context)
    $session = Start-ScenarioEditor $context
    if (!$session.DryRun) {
        try { Initialize-EditorState $context $session }
        finally { [void](Stop-ScenarioEditor $context $session) }
    }
    $sample = @(
        'CacheWindowTests','ContentAcquireLauncherTests','ContentAcquireOutcomesTests','ContentAcquireRequestsTests',
        'ContentBaseSelectionTests','ContentDeliveryPlayBridgeTests','ContentDeliverySettingsTests','ContentPinFileTests',
        'ContentRetentionHostTests','ContentUnitAcquireStepTests','MainThreadInstallTrackerTests','PlayEntryAcquisitionTransactionTests',
        'PlayEntryBuildRecoveryTests','PlayEntryCandidatesTests','PlayEntryDecisionTests','PlayEntryLocalEditsDecisionTests',
        'PlayEntryLocalEditsTransactionTests','PlayEntryMenuRootTests','PlayEntryOverlayRecordTests','PlayEntryOverlayTests',
        'PlayEntryRecordTests','PlayEntryTransactionTests','PlayEntryUnitCandidatesTests','PlayEntryUnitTransactionTests','PlayHostAccessTests',
        'PlayHostBindingTests','PlayHostBoundaryTests','PlayHostMenuTests','PlayRefusalCatalogTests','PlayStateGameViewTests',
        'PlayStateRowsTests','PlayStateViewTests','PurposeLaunchSettingsTests','PlayablePlayerLocatorTests','PlayerBaseInstallTests',
        'PlayerBuildKindDefinesTests','PlayerCompatibilityTests','PlayerInputFilesTests','PlayerOverlayLaunchTests','PlayerOverlayStartupObserverTests',
        'AttachedAssetDeclarationTests','PlayPreparationTests','PublishedDirectoryReceiveTests','PublishedOriginAcquireIntegrationTests',
        'SampleGameBuildPurposesTests','SampleGameContentBatchTests','SampleGameUnitLayoutTests','SampleGameUnitReleaseBatchTests',
        'SeasonSceneTagPolicyTests','VerifyPlayOriginHeadTests','VerifyPlaySequenceTests')
    $framework = @(
        'AttachedAssetDirectoryIntegrationTests','Bs4FixtureComposerTests','BuildContentDirectoryIntegrationTests',
        'ContentInstallTestOperationTests','DirectoryCellReleaseRetryTests','EditorSnapshotCandidateIntegrationTests',
        'OverlayFromLocalEditsIntegrationTests','OverlayRegistrationIntegrationTests','PlayerBuildIntegrationPolicyTests',
        'PurposeBuildIndexIntegrationTests','RegisteredDirectoryRouteIntegrationTests','SampleGameBootstrapContentComposerTests',
        'BuildContentFullModeTests')
    $play = @('PlayHostDiscoveryTests','PlayEntryOwnershipTests','PlayEntryPublicAcquireTests','VerifyPlayOutputBoundaryTests')
    $classes = @($sample | ForEach-Object {"SampleGame.Tests.Editor.Build.$_"}) +
        @($framework | ForEach-Object {"OneStarMaker.Tests.Editor.Build.$_"}) +
        @($play | ForEach-Object {"OneStarMaker.Tests.Editor.Play.$_"}) +
        @('OneStarMaker.Tests.BuildContent.ContentRevisionGateTests')
    $filter = '^(?:' + (($classes | ForEach-Object {[Regex]::Escape($_)}) -join '|') + ')(?:\.|$)'
    Invoke-ScenarioTests $context -WithGraphics -Filter $filter
}

$result = Invoke-Scenario $scenario -RunId $RunId -Commit $Commit -Only $Only -DryRun:$DryRun
if ($result.RunRoot) { Write-Host "[s5d2] $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
