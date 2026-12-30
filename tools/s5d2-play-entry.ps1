[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [Parameter(Mandatory)][string]$Commit,
    [ValidateSet('Smoke','F0','F1','F2','FT','GT')][string[]]$Only = @('F0','F1','F2'),
    [ValidateSet('F0','F1')][string[]]$RecoveredPrerequisiteStall = @(),
    [string]$UnityExe = '',
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')
Import-Module (Join-Path $PSScriptRoot 'Harness/UnityProcess.psm1')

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

function Assert-F0Layout([object]$Context) {
    if ($Context.DryRun) { return }
    $projectPath = Join-Path $Context.State.Checkouts[$Context.Checkout].Root 'unity'
    $version = Get-UnityRequestedVersion -ProjectPath $projectPath
    $editor = Resolve-UnityExecutablePath -RequestedVersion $version -UnityRoot $editorRoot -UnityExe $UnityExe
    $default = Join-Path (Split-Path $editor) 'Data/Resources/Layouts/Default.wlt'
    $layout = Join-Path $projectPath 'UserSettings/Layouts/default-6000.dwlt'
    $expectedHash = (Get-FileHash -LiteralPath $default -Algorithm SHA256).Hash
    if (!(Test-Path -LiteralPath $layout -PathType Leaf) -or
        (Get-FileHash -LiteralPath $layout -Algorithm SHA256).Hash -cne $expectedHash) {
        throw 'F0 needs the bundled Default.wlt in the dedicated checkout. Back up and install it as described in the HANDOFF before launching F0.'
    }
    Write-ScenarioRecord $Context @{ step='f0-default-layout'; sha256=$expectedHash }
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

function Invoke-FixtureOperation([object]$Context, [object]$Session, [string]$Name, [string]$Code, [int]$TimeoutMs) {
    $key = "OSM.S5d2.$([Guid]::NewGuid().ToString('N'))"
    $send = @"
const string key = "$key";
var startedUtc = System.DateTime.UtcNow.ToString("O");
UnityEditor.SessionState.SetString(key, "started");
string RunFixtureOperation() {
$Code
}
void SaveResult(string status, string value) {
    UnityEditor.SessionState.SetString(key, System.Text.Json.JsonSerializer.Serialize(new {
        status, value, startedUtc, finishedUtc = System.DateTime.UtcNow.ToString("O")
    }));
}
try
{
    if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating ||
        UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
        throw new System.InvalidOperationException("The fixture Editor is no longer idle.");
    SaveResult("completed", RunFixtureOperation());
}
catch (System.Exception ex) { SaveResult("failed", ex.ToString()); }
return "fixture operation returned";
"@
    # A response can time out while the Editor still runs the operation. Only the unique receipt is polled.
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $sent = Send-ScenarioEditor $Context $Session -Code $send
    Write-ScenarioRecord $Context @{ step='fixture-operation-sent'; operation=$Name; callId=$sent.CallId; answered=$sent.Answered }
    $remaining = $TimeoutMs - [int]$clock.ElapsedMilliseconds
    if ($remaining -le 0) { throw "Fixture operation $Name exhausted its observation window." }
    $read = "return UnityEditor.SessionState.GetString(`"$key`", `"`");"
    $result = Wait-ScenarioEditor $Context $Session -TimeoutMs $remaining -Code $read -Until {
        param($value) $value -match '^\{'
    }
    $receipt = $result | ConvertFrom-Json -AsHashtable
    Write-ScenarioRecord $Context @{ step='fixture-operation-ended'; operation=$Name; status=$receipt['status']
        startedUtc=$receipt['startedUtc']; finishedUtc=$receipt['finishedUtc'] }
    if ($receipt['status'] -cne 'completed') { throw "Fixture operation $Name failed. $($receipt['value'])" }
    return [string]$receipt['value']
}

function Initialize-Fixture([object]$Context, [object]$Session, [string]$ExpectedHost) {
    Initialize-EditorState $Context $Session
    $prepared = Invoke-FixtureOperation $Context $Session 'prepare' 'return PlayEntryFixture.HarborFixtureEditor.Prepare();' 120000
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

function Invoke-PlayPress([object]$Context, [object]$Session, [string]$Name, [string]$Marker = '', [string]$LoadedScene = '',
    [int]$TimeoutMs = 120000, [switch]$PassThru) {
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "enter";')
    $observed = Wait-ScenarioEditor $Context $Session -Code $describe -TimeoutMs $TimeoutMs -Until {
        param($value)
        if ($value -notmatch '^\{') { return $false }
        $state = $value | ConvertFrom-Json
        return $state.playing -and (!$Marker -or $state.marker -ceq $Marker) -and
            (!$LoadedScene -or $state.loadedScenes -ccontains $LoadedScene)
    }.GetNewClosure()
    [void](Save-ScenarioArtifact $Context -Name "$Name-play.json" -Content $observed)
    if ($PassThru) { return $observed }
}

function Invoke-PlayExit([object]$Context, [object]$Session, [string]$Name, [int]$TimeoutMs = 120000, [switch]$PassThru) {
    [void](Send-ScenarioEditor $Context $Session -Code @'
if (UnityEditor.EditorApplication.isPlaying || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
    UnityEditor.EditorApplication.ExitPlaymode();
return "exit";
'@)
    $observed = Wait-ScenarioEditor $Context $Session -Code $describe -TimeoutMs $TimeoutMs -Until {
        param($value)
        if ($value -notmatch '^\{') { return $false }
        $state = $value | ConvertFrom-Json
        return !$state.playing -and !$state.transitioning
    }
    [void](Save-ScenarioArtifact $Context -Name "$Name-exit.json" -Content $observed)
    if ($PassThru) { return $observed }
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
    wait = UnityEditor.SessionState.GetString("OSM.ContentAcquire.RequestWait.v1", ""),
    bridge = UnityEditor.SessionState.GetString("OSM.ContentDelivery.PlayBridge.v1", ""),
    windowOpened = UnityEditor.SessionState.GetBool("OSM.PlayEntry.WindowOpened", false),
    playWindows = UnityEngine.Resources.FindObjectsOfTypeAll(typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly
        .GetType("OneStarMaker.Editor.Play.PlayEntryWindow", true)).Length,
    deliveryWindows = UnityEngine.Resources.FindObjectsOfTypeAll(typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly
        .GetType("OneStarMaker.Editor.Play.ContentDeliveryWindow", true)).Length
});
'@
    $state = Write-EditorResponse $Context $Session $Name $code
    $cacheRoot = Get-ScenarioDirectory $Context -Purpose "cache-$($Context.Case)-$($Context.Attempt.Number)" -PathOnly
    $files = @(Get-ChildItem -LiteralPath $cacheRoot -File -Recurse -Force | Sort-Object FullName | ForEach-Object {
        @{ path = [IO.Path]::GetRelativePath($cacheRoot, $_.FullName); bytes = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName).Hash }
    })
    $cache = ConvertTo-Json -InputObject $files -Compress
    [void](Save-ScenarioArtifact $Context -Name "$Name-cache.json" -Content $cache)
    return @{ state=$state; cache=$cache }
}

function Assert-FixtureEditorExit($Exit) {
    if (!$Exit.Signaled -or $Exit.ExitCode -ne 0 -or $Exit.Forced) { throw 'The fixture Editor did not exit normally.' }
}

function Assert-FixtureEditorReleased($Context, $Exit) {
    Assert-FixtureEditorExit $Exit
    $project = Join-Path $Context.CheckoutRoot 'unity'
    if ((Get-UnityProjectLockState $project).Held) { throw 'The fixture Editor project is still locked.' }
}

function Complete-FixtureEditor([object]$Context, [object]$Session, [object]$BodyError) {
    if ($BodyError) {
        try { Invoke-PlayExit $Context $Session 'failure-cleanup' -TimeoutMs 30000 }
        catch { Write-Warning "Play exit after case failure could not be verified: $($_.Exception.Message)" -WarningAction Continue }
    }
    try { Assert-FixtureEditorExit (Stop-ScenarioEditor $Context $Session) }
    catch {
        if (!$BodyError) { throw }
        Write-Warning "Editor exit after case failure could not be verified: $($_.Exception.Message)" -WarningAction Continue
    }
}

function Assert-F0F1Prerequisites($Context) {
    $records = Get-Content -LiteralPath (Join-Path $Context.RunRoot 'driver.jsonl') | ForEach-Object { $_ | ConvertFrom-Json -AsHashtable }
    foreach ($case in 'F0','F1') {
        $end = $records | Where-Object { $_['event'] -ceq 'case-end' -and $_['case'] -ceq $case } | Select-Object -Last 1
        if (!$end -or $end['head'] -cne $Context.State.Commit) {
            throw "F2 requires a verified $case result for this commit in the same run."
        }
        if ($end['base'] -ceq 'ok' -and $end['body'] -and $end['body']['prerequisiteVerified']) { continue }
        if ($case -cnotin $RecoveredPrerequisiteStall -or $end['base'] -cne 'body' -or
            $end['failure'] -cnotcontains 'body: The fixture Editor did not exit normally.' -or
            @($end['failure'] | Where-Object { $_ -cne 'body: The fixture Editor did not exit normally.' -and $_ -cnotlike 'termination: *' }).Count -ne 0) {
            throw "F2 requires a verified $case result for this commit in the same run."
        }
        # The new Harness invocation has already checked that the checkout is clean and released.
        # Bind the judgment operator's recovery note to the raw, otherwise failed prerequisite attempt.
        $attemptRecords = @($records | Where-Object { $_['case'] -ceq $case -and $_['attempt'] -eq $end['attempt'] })
        $observed = $attemptRecords | Where-Object { $_['step'] -ceq 'fixture-observation-complete' -and $_['head'] -ceq $end['head'] } | Select-Object -Last 1
        if (!$observed) { throw "F2 requires the $case observations to be complete before Editor shutdown." }
        $quarantined = $attemptRecords | Where-Object { $_['event'] -ceq 'quarantine' -and $_['kind'] -ceq 'editor' -and $_['pid'] -eq $observed['pid'] }
        $notePath = Join-Path $Context.RunRoot "evidence/$case/$($end['attempt'])/editor-stall-stop.json"
        if (!$quarantined -or !(Test-Path -LiteralPath $notePath -PathType Leaf)) {
            throw "F2 requires the $case Editor quarantine and matching recovery note."
        }
        $note = Get-Content -LiteralPath $notePath -Raw | ConvertFrom-Json -AsHashtable
        if ($note['runId'] -cne $Context.RunId -or $note['head'] -cne $end['head'] -or $note['case'] -cne $case -or
            $note['attempt'] -ne $end['attempt'] -or $note['pid'] -ne $observed['pid'] -or
            $note['forced'] -isnot [bool] -or !$note['forced'] -or $note['checkoutRestored'] -isnot [bool] -or !$note['checkoutRestored']) {
            throw "F2 found a mismatched $case Editor stall recovery note."
        }
        Write-ScenarioRecord $Context @{ step='prerequisite-stall-recovery'; prerequisite=$case; prerequisiteAttempt=$end['attempt']; pid=$note['pid'] }
    }
}

function Write-FixtureObservationComplete($Context, $Session) {
    Write-ScenarioRecord $Context @{
        step='fixture-observation-complete'; case=$Context.Case; attempt=$Context.Attempt.Number
        head=$Context.State.Commit; pid=$Session.Pid
    }
}

function Save-F2Receipts([object]$Context, [object[]]$Rows) {
    # Revision identities can exceed Harness's artifact name limit. The index ties each copy to its observed row.
    $copies = [Collections.Generic.List[object]]::new()
    foreach ($row in $Rows) {
        $source = Join-Path (Split-Path $row.path) 'receipt.json'
        $name = "f2-receipt-$($copies.Count + 1).json"
        [void](Save-ScenarioArtifact $Context -Name $name -Path $source)
        $copies.Add([ordered]@{
            evidence=$name; revision=$row.Revision; manifestSha256=$row.ManifestSha256; sourcePath=$source
        })
    }
    if ($copies.Count -gt 0) {
        [void](Save-ScenarioArtifact $Context -Name 'f2-receipts.json' -Content (ConvertTo-Json -InputObject $copies.ToArray()))
    }
}

function Assert-F2BuiltEvidence($Context, $Published, $Played, $Registered) {
    $manifestPath = Join-Path $Published.path 'transport.json'
    $manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json -AsHashtable
    $digest = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash
    if ($manifest.revision -cne $Published.identity -or $manifest.contentSet -cne 'harbor' -or
        $manifest.target -cne 'StandaloneWindows64-Player') {
        throw 'F2 publish output does not identify the expected fixture revision.'
    }

    $rows = @($Registered.entries | Where-Object { $_.Revision -ceq $manifest.revision -and $_.ManifestSha256 -ieq $digest })
    if ($Registered.status -cne 'Available' -or $rows.Count -ne 1) {
        throw 'F2 did not observe a unique Registered row for the published manifest.'
    }
    $root = Get-ScenarioDirectory $Context -Purpose "cache-$($Context.Case)-$($Context.Attempt.Number)" -PathOnly
    $revisionRoot = Join-Path $root "installed/$($manifest.contentSet)/$($manifest.revision)"
    if ([IO.Path]::GetFullPath($rows[0].path) -ine [IO.Path]::GetFullPath((Join-Path $revisionRoot 'content'))) {
        throw 'F2 Registered path differs from the published revision in the isolated cache.'
    }
    $receipt = Get-Content -LiteralPath (Join-Path $revisionRoot 'receipt.json') -Raw | ConvertFrom-Json -AsHashtable
    if ($receipt.contentSet -cne $manifest.contentSet -or $receipt.target -cne $manifest.target -or
        $receipt.revision -cne $manifest.revision -or $receipt.manifestSha256 -ine $digest) {
        throw 'F2 acquisition receipt differs from the published manifest.'
    }

    $document = $Played.record | ConvertFrom-Json -AsHashtable
    $record = $document.record
    if (!$Played.playing -or $Played.marker -cne 'built-marker' -or $Played.loadedScenes -cnotcontains 'InitTestSceneHarbor' -or
        $Played.play.Declaration -cne $manifest.contentSet -or $document.policy.route -cne 'Built' -or
        $record.state -cne 'EnteredPlay' -or !$record.pressId -or !$record.admissionId -or $record.effectiveMode -cne 'directory' -or
        $record.revision -cne $manifest.revision -or $record.candidateDigest -ine $digest -or
        $record.wired.state -cne 'wired' -or $record.wired.provider -cne 'registered-content-directory' -or
        $record.wired.contentSet -cne $manifest.contentSet -or $record.wired.revision -cne $manifest.revision -or
        $record.wired.manifestSha256 -ine $digest -or $record.acquisition.state -cne 'Acquired' -or
        $record.acquisition.revision -cne $manifest.revision -or $record.acquisition.manifestSha256 -ine $digest) {
        throw 'F2 Built Play and Runtime wiring did not agree with the published and registered revision.'
    }
    return $record.pressId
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
    $bodyError = $null
    try {
        Initialize-Fixture $context $session Ready
        $selection = Write-EditorResponse $context $session 'smoke-source-selection' @'
return OneStarMaker.Editor.Play.PlayEntry.Select("harbor", OneStarMaker.Editor.Play.PlayEntryRoute.Source).Status.ToString();
'@
        if ($selection -cne 'Completed') { throw 'Smoke could not select the fixture Source route.' }
        Invoke-PlayPress $context $session 'smoke' 'source-marker'
        [void](Write-EditorResponse $context $session 'smoke-window' @'
var t = typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly.GetType("OneStarMaker.Editor.Play.PlayEntryWindow", true);
t.GetMethod("OpenFromMenu", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
var windows = UnityEngine.Resources.FindObjectsOfTypeAll(t);
return System.Text.Json.JsonSerializer.Serialize(new { windows = windows.Length, state = OneStarMaker.Editor.Play.PlayEntry.ReadState() });
'@)
        Invoke-PlayExit $context $session 'smoke'
    }
    catch { $bodyError = $_; throw }
    finally { Complete-FixtureEditor $context $session $bodyError }
}

Add-ScenarioCase $scenario -Name F0 -Checkout E -Patches $project -After $restoreCaseSettings -Body {
    param($context)
    Assert-F0Layout $context
    Remove-SampleGame $context
    Set-IsolatedCache $context
    $orphan = '{"version":1,"requestId":"unowned","requestedUtc":"2026-12-29T00:00:00Z","source":"fixture"}'
    [void](Set-ScenarioFile $context -Checkout 'E' -Path 'unity/UserSettings/OSMContentAcquireRequest.processing.json' -Content $orphan)
    $session = Start-ScenarioEditor $context
    if ($session.DryRun) { return @{ DryRun=$true } }
    $bodyError = $null
    try {
        Initialize-Fixture $context $session Unadopted
        $before = Read-PassiveArtifacts $context $session 'f0-before'
        $windows = $before.state | ConvertFrom-Json
        if ($windows.windowOpened -or $windows.playWindows -ne 0 -or $windows.deliveryWindows -ne 0) {
            throw 'F0 requires the unadopted Editor to start without either Play window.'
        }
        $commands = Write-EditorResponse $context $session 'f0-explicit-operations' @'
var assembly = typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly;
var methods = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var play = assembly.GetType("OneStarMaker.Editor.Play.PlayEntryWindow", true);
var delivery = assembly.GetType("OneStarMaker.Editor.Play.ContentDeliveryWindow", true);
play.GetMethod("OpenFromMenu", methods).Invoke(null, null);
delivery.GetMethod("Open", methods).Invoke(null, null);
var select = OneStarMaker.Editor.Play.PlayEntry.Select("harbor", OneStarMaker.Editor.Play.PlayEntryRoute.Source);
return System.Text.Json.JsonSerializer.Serialize(new {
    select = select.Status.ToString(), reason = select.Reason,
    playWindows = UnityEngine.Resources.FindObjectsOfTypeAll(play).Length,
    deliveryWindows = UnityEngine.Resources.FindObjectsOfTypeAll(delivery).Length
});
'@
        $commands = $commands | ConvertFrom-Json
        if ($commands.select -cne 'Refused' -or !$commands.reason -or $commands.playWindows -ne 0 -or $commands.deliveryWindows -ne 0) {
            throw 'F0 did not observe the selection refusal and both windows staying closed.'
        }
        Invoke-PlayPress $context $session 'f0'
        $during = Read-PassiveArtifacts $context $session 'f0-during'
        Invoke-PlayExit $context $session 'f0'
        $after = Read-PassiveArtifacts $context $session 'f0-after'
        if ($before.state -cne $during.state -or $before.state -cne $after.state -or
            $before.cache -cne $during.cache -or $before.cache -cne $after.cache) {
            throw 'F0 observed a change to settings, record, ledger, acquisition, cache, or windows.'
        }
        Write-FixtureObservationComplete $context $session
    }
    catch { $bodyError = $_; throw }
    finally { Complete-FixtureEditor $context $session $bodyError }
    return @{ prerequisiteVerified=$true }
}

Add-ScenarioCase $scenario -Name F1 -Checkout E -Patches ($registered + 'tools/fixtures/s5d2/runner.patch') -After $restoreCaseSettings -Body {
    param($context)
    Remove-SampleGame $context
    Set-IsolatedCache $context
    $session = Start-ScenarioEditor $context
    if ($session.DryRun) { return @{ DryRun=$true } }
    $bodyError = $null
    try {
        Initialize-Fixture $context $session Ready
        [void](Send-ScenarioEditor $context $session -Code @'
UnityEngine.Debug.Log(OneStarMaker.Editor.Play.PlayEntry.Select("harbor", OneStarMaker.Editor.Play.PlayEntryRoute.Built).Status);
System.Environment.SetEnvironmentVariable("HARBOR_CONTENT__RUNTIMEMODE", "directory");
UnityEditor.EditorApplication.EnterPlaymode();
return "entry-requested";
'@)
        $conflict = Wait-ScenarioEditor $context $session -Code $describe -TimeoutMs 60000 -Until {
            param($value)
            if ($value -notmatch '^\{') { return $false }
            $state = $value | ConvertFrom-Json
            return !$state.playing -and !$state.transitioning -and $state.scene -ceq 'InitTestSceneHarbor' -and
                $state.record -match 'DirectoryWithReusableScenes'
        }
        [void](Save-ScenarioArtifact $context -Name 'f1-ordinary-prefixed-scene.json' -Content $conflict)
        [void](Send-ScenarioEditor $context $session -Code @'
System.Environment.SetEnvironmentVariable("HARBOR_CONTENT__RUNTIMEMODE", null);
return OneStarMaker.Editor.Play.PlayEntry.Select("harbor", OneStarMaker.Editor.Play.PlayEntryRoute.Source).Status.ToString();
'@)
        $game = Write-EditorResponse $context $session 'f1-game-window' @'
return UnityEditor.EditorApplication.ExecuteMenuItem("Window/General/Game") ? "opened" : "menu unavailable";
'@
        if ($game -cne 'opened') { throw 'F1 could not open GameView to observe the drawn state.' }
        $previousPress = ''
        $domain = ''
        foreach ($press in 1,2) {
            $played = Invoke-PlayPress $context $session "f1-$press" 'source-marker' -PassThru | ConvertFrom-Json
            $record = $played.record | ConvertFrom-Json
            if (!$record.record.pressId -or $record.record.pressId -ceq $previousPress -or
                $record.record.state -cne 'EnteredPlay' -or $played.scene -cne 'InitTestSceneHarbor') {
                throw 'F1 did not observe a distinct ordinary Scene entry for each Play press.'
            }
            $previousPress = $record.record.pressId
            $drawing = Wait-ScenarioEditor $context $session -TimeoutMs 30000 -Code @'
var t = typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly.GetType("OneStarMaker.Editor.Play.PlayStateGameView", true);
return (string)t.GetMethod("ReadObservationJson", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
'@ -Until {
                param($value)
                if ($value -notmatch '^\{') { return $false }
                $draw = $value | ConvertFrom-Json
                return $draw.playing -and $draw.count -eq 1 -and $draw.completed -gt 0 -and $draw.failures -eq 0 -and
                    @($draw.drawn).Count -gt 0 -and
                    (ConvertTo-Json -InputObject $draw.drawn -Compress) -ceq (ConvertTo-Json -InputObject $draw.expected -Compress)
            }
            [void](Save-ScenarioArtifact $context -Name "f1-$press-game-view.json" -Content $drawing)
            $observedDomain = ($drawing | ConvertFrom-Json).domainId
            if (!$observedDomain -or ($domain -and $domain -cne $observedDomain)) {
                throw 'F1 requires both ordinary Play presses in the same managed domain.'
            }
            $domain = $observedDomain
            Invoke-PlayExit $context $session "f1-$press"
        }
        [void](Send-ScenarioEditor $context $session -Code 'return PlayEntryFixture.HarborRunnerProbe.Start();')
        $outcome = Wait-ScenarioEditor $context $session -Code 'return PlayEntryFixture.HarborRunnerProbe.Read();' -TimeoutMs 180000 -Until {
            param($value) $value -match '"finished":true'
        }
        [void](Save-ScenarioArtifact $context -Name 'f1-runner.json' -Content $outcome)
        $runner = $outcome | ConvertFrom-Json -AsHashtable
        $checks = @($runner.events | Where-Object { $_['change'] -cin 'ExitingEditMode','EnteredPlayMode' })
        if (($checks | ForEach-Object { $_['change'] }) -join ',' -cne 'ExitingEditMode,EnteredPlayMode') {
            throw 'F1 did not observe both Test Runner Play Mode callbacks in order.'
        }
        foreach ($check in $checks) {
            if ($check.scene -cnotlike 'InitTestScene*' -or
                'UnityEngine.TestTools.TestRunner.PlaymodeTestsController' -cnotin @($check.controllerType) -or
                'UnityEngine.TestRunner' -cnotin @($check.controllerAssembly) -or
                !$check.entryExcluded -or !$check.gameViewExcluded -or $check.gameViewCount -ne 0) {
                throw "F1 Test Runner exclusion was not established at $($check.change)."
            }
        }
        $leaves = @($runner.events | Where-Object { $_.Contains('leaf') })
        $suites = @($runner.events | Where-Object { $_.Contains('suite') })
        if ($leaves.Count -ne 1 -or $leaves[0].leaf -cne 'PlayEntryFixture.Runner.HarborRunnerLeaf.EnteredPlayMode' -or
            $leaves[0].result -cne 'Passed' -or $suites.Count -ne 1 -or $suites[0].result -cne 'Passed') {
            throw 'F1 did not observe the specified Test Runner leaf and suite passing.'
        }
        $runnerExit = Wait-ScenarioEditor $context $session -Code $describe -TimeoutMs 60000 -Until {
            param($value)
            if ($value -notmatch '^\{') { return $false }
            $state = $value | ConvertFrom-Json
            return !$state.playing -and !$state.transitioning
        }
        [void](Save-ScenarioArtifact $context -Name 'f1-runner-exit.json' -Content $runnerExit)
        Write-FixtureObservationComplete $context $session
    }
    catch { $bodyError = $_; throw }
    finally { Complete-FixtureEditor $context $session $bodyError }
    return @{ prerequisiteVerified=$true }
}

Add-ScenarioCase $scenario -Name F2 -Checkout E -Patches $registered -After $restoreCaseSettings -Body {
    param($context)
    if (!$context.DryRun) { Assert-F0F1Prerequisites $context }
    Remove-SampleGame $context
    Set-IsolatedCache $context
    $session = Start-ScenarioEditor $context
    if ($session.DryRun) { return @{ DryRun=$true } }
    $bodyError = $null
    try {
        Initialize-Fixture $context $session Ready
        $buildAndInstall = [Diagnostics.Stopwatch]::StartNew()
        $published = Invoke-FixtureOperation $context $session 'publish' 'return PlayEntryFixture.HarborFixtureEditor.Publish();' 1500000
        $manifest = $published | ConvertFrom-Json -AsHashtable
        if (!$manifest['identity'] -or !$manifest['path']) { throw 'The fixture publish result has no identity or path.' }
        [void](Save-ScenarioArtifact $context -Name 'f2-publish.json' -Content $published)
        $selection = Write-EditorResponse $context $session 'f2-built-selection' @'
UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
return OneStarMaker.Editor.Play.PlayEntry.Select("harbor", OneStarMaker.Editor.Play.PlayEntryRoute.Built).Status.ToString();
'@
        if ($selection -cne 'Completed') { throw 'F2 could not select the fixture Built route.' }
        $remaining = 1500000 - [int]$buildAndInstall.ElapsedMilliseconds
        if ($remaining -le 0) { throw 'F2 Build, publish and install exceeded their observation window.' }
        # Built enters from an empty active Scene and loads the fixture additively.
        $played = Invoke-PlayPress $context $session 'f2' 'built-marker' -LoadedScene 'InitTestSceneHarbor' -TimeoutMs ([Math]::Min($remaining, 120000)) -PassThru |
            ConvertFrom-Json -AsHashtable
        if ($buildAndInstall.ElapsedMilliseconds -gt 1500000) { throw 'F2 install was not observed within the Build, publish and install window.' }
        $registeredContent = Wait-ScenarioEditor $context $session -Code 'return PlayEntryFixture.HarborFixtureEditor.Registered();' -TimeoutMs 60000 -Until {
            param($value)
            if ($value -notmatch '^\{') { return $false }
            $observation = $value | ConvertFrom-Json -AsHashtable
            return $observation.status -ceq 'Available' -and $observation.entries.Count -gt 0
        }
        [void](Save-ScenarioArtifact $context -Name 'f2-runtime-cache.json' -Content $registeredContent)
        $registered = $registeredContent | ConvertFrom-Json -AsHashtable
        Save-F2Receipts $context $registered.entries
        [void](Save-ScenarioArtifact $context -Name 'f2-transport.json' -Path (Join-Path $manifest.path 'transport.json'))
        $pressId = Assert-F2BuiltEvidence $context $manifest $played $registered
        $exited = Invoke-PlayExit $context $session 'f2' -PassThru | ConvertFrom-Json -AsHashtable
        $exitedRecord = ($exited.record | ConvertFrom-Json -AsHashtable).record
        if ($exitedRecord.pressId -cne $pressId -or $exitedRecord.observing) {
            throw 'F2 did not close the observed Built Play press on exit.'
        }
    }
    catch { $bodyError = $_; throw }
    finally { Complete-FixtureEditor $context $session $bodyError }
}

Add-ScenarioCase $scenario -Name FT -Checkout E -Patches ($registered + 'tools/fixtures/s5d2/editmode.patch') -After $restoreCaseSettings -Body {
    param($context)
    Remove-SampleGame $context
    Set-IsolatedCache $context
    $session = Start-ScenarioEditor $context
    if (!$session.DryRun) {
        try { Initialize-Fixture $context $session Ready }
        finally { $exit = Stop-ScenarioEditor $context $session }
        Assert-FixtureEditorReleased $context $exit
    }
    Invoke-ScenarioTests $context -WithGraphics -Filter '^(?:PlayEntryFixture\.Tests\.PublicPlayEntryTests|OneStarMaker\.Tests\.Editor\.Play\.PlayFixtureOverlayConnectionTests)(?:\.|$)'
}

Add-ScenarioCase $scenario -Name GT -Checkout E -Body {
    param($context)
    $session = Start-ScenarioEditor $context
    if (!$session.DryRun) {
        try { Initialize-EditorState $context $session }
        finally { $exit = Stop-ScenarioEditor $context $session }
        Assert-FixtureEditorReleased $context $exit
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
