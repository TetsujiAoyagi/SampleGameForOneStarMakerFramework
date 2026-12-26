[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Commit,
    [Parameter(Mandatory)][string]$RunId,
    [switch]$DryRun,
    [switch]$FrameIntervals,
    [switch]$AssetRetention,
    [switch]$LoadProbes,
    [string]$UnityRoot = '',
    [string]$UnityExe = '',
    [switch]$SmokeOnly
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Scenario.psm1')

if (([int][bool]$AssetRetention + [int][bool]$FrameIntervals + [int][bool]$LoadProbes) -gt 1 -or ($SmokeOnly -and !$AssetRetention)) {
    throw 'Select exactly one telemetry mode; SmokeOnly requires AssetRetention.'
}
if ($LoadProbes) {
    Import-Module (Join-Path $PSScriptRoot 'UnityProcess.psm1')
    $unityProject = Join-Path $PSScriptRoot '../../unity'
    $loadProbeRequestedVersion = Get-UnityRequestedVersion -ProjectPath $unityProject
    if ($UnityExe) {
        $loadProbeUnityExecutable = [IO.Path]::GetFullPath($UnityExe)
        if (-not [IO.File]::Exists($loadProbeUnityExecutable)) { throw "UnityExe override does not exist: $loadProbeUnityExecutable" }
    } else {
        $loadProbeUnityExecutable = ''
        if ($UnityRoot) {
            $loadProbeUnityExecutable = Resolve-UnityExecutablePath -RequestedVersion $loadProbeRequestedVersion -UnityRoot $UnityRoot
            if (-not [IO.File]::Exists($loadProbeUnityExecutable)) { throw "UnityRoot override has no $loadProbeRequestedVersion Editor: $loadProbeUnityExecutable" }
        } elseif (Test-Path -LiteralPath 'D:\' -PathType Container) {
            $loadProbeUnityExecutable = Resolve-UnityExecutablePath -RequestedVersion $loadProbeRequestedVersion -UnityRoot 'D:\UnityEditor'
            if (-not [IO.File]::Exists($loadProbeUnityExecutable)) { $loadProbeUnityExecutable = '' }
        }
        if (-not $loadProbeUnityExecutable) {
            $hubEditorRoot = Join-Path $env:ProgramFiles 'Unity/Hub/Editor'
            $hubEditorExecutable = Join-Path $hubEditorRoot "$loadProbeRequestedVersion/Editor/Unity.exe"
            if (-not [IO.File]::Exists($hubEditorExecutable)) {
                throw "Neither the default D:\UnityEditor version nor the same-version Unity Hub Editor exists: $hubEditorExecutable"
            }
            $loadProbeUnityExecutable = [IO.Path]::GetFullPath($hubEditorExecutable)
        }
    }
    $UnityExe = $loadProbeUnityExecutable
    $loadProbeUnityFileVersion = Get-UnityExecutableVersion -Executable $loadProbeUnityExecutable
}

function Invoke-StatsCli($context, $cli, $name, [string[]]$arguments) {
    $command = @'
$cliArgs = @(ConvertFrom-Json $env:OSM_STATS_CLI_ARGS)
& $env:OSM_STATS_CLI @cliArgs 2> $env:OSM_STATS_CLI_STDERR
exit $LASTEXITCODE
'@
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
    $environment = @{
        OSM_STATS_CLI = $cli
        OSM_STATS_CLI_ARGS = ConvertTo-Json -InputObject $arguments -Compress
        OSM_STATS_CLI_STDERR = Join-Path $context.Attempt.BaseDirectory "$name.stderr.txt"
    }
    $result = Invoke-ScenarioCommand $context -Executable (Get-Command pwsh).Source -Arguments @('-NoProfile', '-EncodedCommand', $encoded) -TimeoutMs 60000 -Environment $environment
    [void](Save-ScenarioArtifact $context -Name "$name.stdout.txt" -Content $result.Output)
    [void](Save-ScenarioArtifact $context -Name "$name.exit.json" -Content (ConvertTo-Json -Compress @{
        exitCode = $result.ExitCode; signaled = $result.Signaled; arguments = $arguments
    }))
    if (!$result.Signaled -or $result.ExitCode -ne 0) { throw "CLI $name exit $($result.ExitCode)" }
    return $result.Output
}

function Wait-StatsScenes($context, $cli, $name, [string[]]$identities) {
    $deadline = [DateTime]::UtcNow.AddSeconds(100)
    for ($attempt = 1; [DateTime]::UtcNow -lt $deadline; $attempt++) {
        $data = Invoke-StatsCli $context $cli "$name-$attempt" @('send', '--command', 'osm.scenes')
        $json = @($data -split '\r?\n' | Where-Object { $_.TrimStart().StartsWith('{') })[-1] | ConvertFrom-Json
        $reached = @($json.scenes | Where-Object state -CEQ Stable | ForEach-Object id)
        if (@($identities | Where-Object { $_ -cnotin $reached }).Count -eq 0) { return }
        Start-Sleep -Seconds 2
    }
    throw "Timed out waiting for Stable: $($identities -join ', ')."
}

function Get-StatsListenerSnapshot {
    # HttpListener is hosted by HTTP.sys. Resolve its request queues to the user process.
    return (netsh http show servicestate view=requestq verbose=yes | Out-String)
}

function Get-StatsListenerState([string]$snapshot, [int]$ownerId) {
    $queues = $snapshot -split '(?m)^\S[^\r\n]*\r?$'
    $ports = foreach ($port in 5011,5012) {
        $group = @($queues | Where-Object { $_ -match "https?://[^/\r\n]+:${port}[:/]" })
        # The process line is locale dependent ("ID: 123, image: ..." / "ID: 123、イメージ: ..."), so do not depend on the separator.
        $owners = @([regex]::Matches(($group -join ''), '(?m)^\s*ID:\s*(\d+)(?![0-9A-Za-z])') |
            ForEach-Object { [int]$_.Groups[1].Value } | Sort-Object -Unique)
        # absent: no queue yet. pending: queue visible but no owner listed yet (startup transient).
        # owned: only our helper. foreign: any other owner is present, alone or mixed in (never accepted).
        $stage = if (!$group.Count) { 'absent' }
            elseif (!$owners.Count) { 'pending' }
            elseif ($owners.Count -eq 1 -and $owners[0] -eq $ownerId) { 'owned' }
            else { 'foreign' }
        [pscustomobject]@{ port = $port; stage = $stage; queues = $group.Count; owners = $owners }
    }
    return @($ports)
}

function Wait-StatsListeners($context, $ownerId, [scriptblock]$Snapshot = { Get-StatsListenerSnapshot },
        [scriptblock]$Pause = { Start-Sleep -Milliseconds 500 }, [scriptblock]$Now = { [DateTime]::UtcNow },
        [scriptblock]$HelperAlive = { $true }, [int]$TimeoutSeconds = 30) {
    $started = & $Now
    $deadline = $started.AddSeconds($TimeoutSeconds)
    $timeline = [System.Collections.Generic.List[object]]::new()
    $text = ''
    $fail = {
        param($reason, $state)
        [void](Save-ScenarioArtifact $context -Name 'listener-diagnostic.json' -Content (ConvertTo-Json -Depth 6 @{
            reason = $reason; helperPid = $ownerId; last = $state; timeline = @($timeline | Select-Object -Last 80)
        }))
        [void](Save-ScenarioArtifact $context -Name 'listener-last-snapshot.txt' -Content $text)
        $detail = @($state | ForEach-Object { "$($_.port):$($_.stage) owners=[$($_.owners -join ',')]" }) -join ' '
        throw "$reason (helper PID $ownerId; $detail)"
    }
    while ($true) {
        $text = [string](& $Snapshot)
        $state = @(Get-StatsListenerState $text $ownerId)
        $at = [math]::Round(((& $Now) - $started).TotalSeconds, 1)
        $timeline.Add([pscustomobject]@{ seconds = $at; ports = $state })
        $foreign = @($state | Where-Object stage -CEQ 'foreign')
        if ($foreign.Count) { & $fail "Unexpected owner for HTTP.sys port $($foreign[0].port)." $state }
        if (@($state | Where-Object stage -CEQ 'owned').Count -eq 2) {
            # Both ports are owned by the helper started here in this same observation.
            [void](Save-ScenarioArtifact $context -Name 'listener-owners.json' -Content (ConvertTo-Json -InputObject @(
                $state | ForEach-Object { [pscustomobject]@{ port = $_.port; process = $ownerId } })))
            return
        }
        if (!(& $HelperAlive)) { & $fail 'DebugStudio exited before listening on both 5011 and 5012.' $state }
        if ((& $Now) -ge $deadline) { & $fail 'DebugStudio did not listen on both 5011 and 5012.' $state }
        & $Pause
    }
}

function Close-StatsHelper($context, $process) {
    # Never throws: on failure paths it must not hide the original error. The normal path still checks the exit code.
    $record = @{ pid = $process.Id; exited = $false; exitCode = $null; error = $null }
    try {
        if (!$process.HasExited) { [void]$process.CloseMainWindow() }
        $record.exited = $process.WaitForExit(10000)
        if ($record.exited) { $record.exitCode = $process.ExitCode }
    } catch { $record.error = $_.Exception.Message }
    try { [void](Save-ScenarioArtifact $context -Name 'helper-exit.json' -Content (ConvertTo-Json -Compress $record)) } catch { }
}

function Reset-StatsSettings($context, $path, [byte[]]$original) {
    # EditorUserSettings may add empty entries when restoring a previously missing value.
    # After our Editor exits, only normalize the two settings this scenario changed.
    $before = [Text.Encoding]::UTF8.GetString($original)
    $after = [IO.File]::ReadAllText($path)
    $entries = '(?m)^ {4}OSM\.PlayEntry\.(?:Route|RunPurpose):\r?\n(?: {6}[^\r\n]*\r?\n)*'
    if (($before -creplace $entries, '') -cne ($after -creplace $entries, '')) {
        throw 'EditorUserSettings contains changes outside the two Play Entry settings.'
    }
    [IO.File]::WriteAllBytes($path, $original)
    [void](Reset-ScenarioFiles $context -Checkout E)
}

function Get-StatsOffsets($directory, $filter = '*.ndjson') {
    $offsets = @{}
    Get-ChildItem -LiteralPath $directory -Filter $filter -File -ErrorAction SilentlyContinue |
        ForEach-Object { $offsets[$_.Name] = $_.Length }
    return $offsets
}

function Save-StatsRollingTail($context, $directory, $prefix, $offsets) {
    foreach ($file in Get-ChildItem -LiteralPath $directory -Filter '*.ndjson' -File -ErrorAction SilentlyContinue) {
        $offset = [long]$offsets[$file.Name]
        if ($offset -gt $file.Length) { throw "Rolling file was truncated: $($file.Name)" }
        if ($offset -eq $file.Length) { continue }
        $stream = [IO.File]::OpenRead($file.FullName)
        try {
            $stream.Position = $offset
            $copy = [IO.MemoryStream]::new()
            try { $stream.CopyTo($copy); $bytes = $copy.ToArray() } finally { $copy.Dispose() }
        } finally { $stream.Dispose() }
        $path = Save-ScenarioArtifact $context -Name ("$prefix-" + $file.Name) -Content $bytes
        [pscustomobject]@{ source = $file.Name; offset = $offset; appendedBytes = $bytes.Length; path = $path }
    }
}

# Live polling only drives the scenario. The existing post-flush byte recovery supplies the CLI inputs.
function Get-SavedFrameRows($directory, $offsets, $sessionId, $name) {
    foreach ($file in Get-ChildItem -LiteralPath $directory -Filter '*.ndjson' -File -ErrorAction SilentlyContinue) {
        try {
            $stream = [IO.File]::Open($file.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read,
                ([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
        } catch [IO.FileNotFoundException] {
            # Rotation can remove a file between enumeration and opening.
            continue
        }
        try {
            $stream.Position = [long]$offsets[$file.Name]
            $reader = [IO.StreamReader]::new($stream)
            try {
                while ($null -ne ($line = $reader.ReadLine())) {
                    try { $row = ConvertFrom-Json -InputObject $line -AsHashtable -ErrorAction Stop }
                    catch { continue }
                    if ($row -is [System.Collections.IDictionary] -and $row['sessionId'] -ceq $sessionId -and
                        $row['name'] -ceq $name -and $row['payload'] -is [System.Collections.IDictionary]) { $row }
                }
            } finally { $reader.Dispose() }
        } finally { $stream.Dispose() }
    }
}

# Game ILogger rows go to the project's rolling JSON log, never to Editor.log.
# Only bytes appended after the prelaunch offsets, stamped at or after launch, can confirm this run's target.
function Wait-FrameCaptureTarget($context, $directory, $offsets, [DateTime]$sinceUtc, [string]$target, [DateTime]$deadline,
        [scriptblock]$Pause = { Start-Sleep -Milliseconds 500 }, [scriptblock]$Now = { [DateTime]::UtcNow }) {
    $category = 'OneStarMaker.Debug.ProfilerTelemetryEmitter'
    $message = "Frame interval capture waiting for SceneLoad/Completed for $target."
    while ((& $Now) -lt $deadline) {
        foreach ($file in Get-ChildItem -LiteralPath $directory -Filter '*.log' -File -ErrorAction SilentlyContinue | Sort-Object Name) {
            try {
                $stream = [IO.File]::Open($file.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read,
                    ([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
            } catch [IO.FileNotFoundException] {
                continue
            }
            try {
                # A file created after launch has no offset and is read from its start.
                $offset = [long]$offsets[$file.Name]
                if ($offset -gt $stream.Length) { throw "Rolling file was truncated: $($file.Name)" }
                $stream.Position = $offset
                $reader = [IO.StreamReader]::new($stream)
                try {
                    while ($null -ne ($line = $reader.ReadLine())) {
                        if (!$line.Contains($message)) { continue }
                        # A partly flushed line does not parse yet. The next poll reads it again from the offset.
                        try { $row = ConvertFrom-Json -InputObject $line -AsHashtable -ErrorAction Stop }
                        catch { continue }
                        if ($row -isnot [System.Collections.IDictionary]) { continue }
                        $stamp = $row['Timestamp']
                        if ($stamp -isnot [DateTime] -or $stamp.Kind -eq [DateTimeKind]::Unspecified -or
                            $stamp.ToUniversalTime() -lt $sinceUtc) { continue }
                        if (![object]::Equals($row['Category'], $category) -or ![object]::Equals($row['Message'], $message) -or
                            ![object]::Equals($row['Scene'], $target)) { continue }
                        [void](Save-ScenarioArtifact $context -Name 'frame-capture-waiting.json' -Content (ConvertTo-Json @{
                            source = $file.FullName; offset = $offset; launchUtc = $sinceUtc; row = $line
                        }))
                        return
                    }
                } finally { $reader.Dispose() }
            } finally { $stream.Dispose() }
        }
        & $Pause
    }
    throw "The frame capture target $target was not confirmed in the appended game log before the pre-roll deadline."
}

function Wait-FramePreRoll($context, $directory, $offsets, $sessionId, [DateTime]$deadline) {
    while ([DateTime]::UtcNow -lt $deadline) {
        $previous = $null
        $count = 0
        $windows = @(Get-SavedFrameRows $directory $offsets $sessionId 'FrameIntervalSummary' |
            Where-Object { $_.payload['expectedSlots'] -eq 120 -and $_.payload['validSlots'] -eq 120 -and
                $_.payload['missingSlots'] -eq 0 -and $_.payload['lastFrame'] - $_.payload['firstFrame'] -eq 119 } |
            Sort-Object { [long]$_.payload.firstFrame } -Unique)
        foreach ($row in $windows) {
            $first = [long]$row.payload.firstFrame
            if ($null -eq $previous -or $first -ne $previous + 120) { $count = 0 }
            $previous = $first
            if (++$count -ge 4) {
                [void](Save-ScenarioArtifact $context -Name 'title-frame-windows.json' -Content (ConvertTo-Json @{
                    sessionId = $sessionId; firstFrame = $first - 360; lastFrame = $first + 119; windowCount = 4
                }))
                return
            }
        }
        Start-Sleep -Milliseconds 500
    }
    throw 'Four consecutive complete Title windows were not saved within 60 seconds of the connection check.'
}

function Wait-FrameCaptureEnd($directory, $offsets, $sessionId, $target, [DateTime]$deadline) {
    while ([DateTime]::UtcNow -lt $deadline) {
        $ends = @(Get-SavedFrameRows $directory $offsets $sessionId 'FrameIntervalCapture' |
            Where-Object { $_['kind'] -ceq 'event' -and $_.payload['stage'] -ceq 'End' -and
                $_.payload['targetIdentity'] -ceq $target -and $null -ne $_['traceId'] } |
            ForEach-Object { [string]$_.traceId } | Select-Object -Unique)
        if ($ends.Count -gt 1) { throw 'More than one capture ID has a saved end.' }
        if ($ends.Count -eq 1) { return $ends[0] }
        Start-Sleep -Milliseconds 500
    }
    throw 'The capture end was not saved within 60 seconds of observing the target Stable.'
}

function Wait-LoadProbeWindow($directory, $offsets, $sessionId, $target, [DateTime]$deadline) {
    while ([DateTime]::UtcNow -lt $deadline) {
        $stable = Get-SavedFrameRows $directory $offsets $sessionId 'SceneLoadPeriod' |
            Where-Object { $_.payload['targetIdentity'] -ceq $target -and $_.payload['stage'] -ceq 'Stable' -and
                $_.payload['observationMicroseconds'] -is [long] } | Select-Object -First 1
        if ($null -ne $stable) {
            $gate = Get-SavedFrameRows $directory $offsets $sessionId 'UpdateActivationGate' |
                Where-Object { $_.payload['observationMicroseconds'] -is [long] -and
                    $_.payload['observationMicroseconds'] -gt $stable.payload['observationMicroseconds'] } |
                Select-Object -First 1
            if ($null -ne $gate) {
                $window = Get-SavedFrameRows $directory $offsets $sessionId 'FrameIntervalSummary' |
                    Where-Object { $_.payload['observationMicroseconds'] -is [long] -and
                        $_.payload['observationMicroseconds'] -gt $gate.payload['observationMicroseconds'] } |
                    Select-Object -First 1
                if ($null -ne $window) { return }
            }
        }
        Start-Sleep -Milliseconds 500
    }
    throw "No frame window was saved after the activation gate for $target within 60 seconds."
}

function Assert-FrameCaptureReport([string]$json, [string]$sessionId, [string]$target, [string]$captureId) {
    # The product report is already saved. The reader joins the trigger span, and the judgment phase
    # independently checks the raw rows. This only rejects a report that cannot support this run.
    $report = ConvertFrom-Json -InputObject $json -AsHashtable -ErrorAction Stop
    if ($report -isnot [System.Collections.IDictionary]) { throw 'Frame capture CLI did not return a report object.' }
    $comparison = $report['comparison']
    $comparisonStatus = if ($comparison -is [System.Collections.IDictionary]) { $comparison['status'] }
    if ($report['status'] -cne 'complete' -or $comparisonStatus -cne 'comparable') {
        throw "Frame capture evidence is incomplete or cannot be compared (status=$($report['status']), comparison=$comparisonStatus)."
    }
    if ($report['sessionId'] -cne $sessionId -or $report['targetIdentity'] -cne $target -or
        [string]$report['captureId'] -cne $captureId) {
        throw "Frame capture report is for another run (session=$($report['sessionId']), target=$($report['targetIdentity']), capture=$($report['captureId']))."
    }
    # A load can start and complete within one Unity frame, so equal frames are valid.
    $start = $comparison['loadStartFrame']
    $end = $comparison['loadEndFrame']
    if ($start -isnot [long] -or $end -isnot [long] -or $start -gt $end) {
        throw "Frame capture must have load frames in order (start=$start, end=$end)."
    }
    $samples = @($report['samples'])
    if ($report['expectedSlots'] -ne 600 -or $report['acquisitionMissingSlots'] -ne 0 -or
        $report['savedMissingSlots'] -ne 0 -or $samples.Count -ne 600) {
        throw "Frame capture slots are not complete (expected=$($report['expectedSlots']), acquisition missing=$($report['acquisitionMissingSlots']), saved missing=$($report['savedMissingSlots']), samples=$($samples.Count))."
    }
    # The load can overlap every interval from its start frame through the frame after its end.
    $before = @($samples | Where-Object { $_['frame'] -lt $start }).Count
    $after = @($samples | Where-Object { $_['frame'] -gt $end + 1 }).Count
    if ($before -lt 1 -or $after -lt 1 -or $comparison['before'] -ne $before -or $comparison['after'] -ne $after -or
        $comparison['overlapping'] -ne $samples.Count - $before - $after) {
        throw "Frame capture counts disagree with the saved samples (before=$($comparison['before'])/$before, overlapping=$($comparison['overlapping']), after=$($comparison['after'])/$after)."
    }
}

function Get-InstalledBuiltCandidate($context, $editor) {
    $marker = 'OSM.S94d.Candidate.' + [guid]::NewGuid().ToString('N')
    # Use the regular Built selector up front, so a missing install never enters the acquisition route.
    $code = @'
string SelectInstalled()
{
    const string ns = "SampleGame.DependOnAll.Editor.Build.";
    const System.Reflection.BindingFlags stat = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
    const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
    var assembly = System.Linq.Enumerable.First(System.AppDomain.CurrentDomain.GetAssemblies(), a => a.GetType(ns + "PlayEntryInterceptor") != null);
    var selector = System.Linq.Enumerable.Single(assembly.GetType(ns + "PlayEntryInterceptor").GetMethods(stat),
        m => m.Name == "CollectFacts" && m.GetParameters().Length == 3);
    var access = assembly.GetType(ns + "PlayHostAccess").GetProperty("Default", stat).GetValue(null);
    var facts = selector.Invoke(null, new object[] { access, true, null });
    object Read(object obj, string property) => obj.GetType().GetProperty(property, inst).GetValue(obj);
    var candidate = Read(facts, "Candidate");
    if (candidate == null) return "missing|" + Read(facts, "CandidateFailure");
    var plan = assembly.GetType(ns + "PlayEntryDecision").GetMethod("Decide", stat).Invoke(null, new[] { facts });
    if (Read(plan, "Rule").ToString() != "BuiltRoute") return "unexpected rule|" + Read(plan, "Rule");
    var target = assembly.GetType(ns + "VerifyPlayLauncher").GetField("Target", stat).GetRawConstantValue();
    var form = Read(candidate, "Form").ToString();
    var install = Read(candidate, "Install");
    var digest = form == "Units" ? Read(candidate, "IndexSha256") : install == null ? "" : Read(install, "ManifestSha256");
    return "installed|" + target + "|" + Read(candidate, "Revision") + "|" + form + "|" + digest;
}
string result;
try { result = SelectInstalled(); }
catch (System.Exception ex) { result = "failed|" + ex; }
UnityEditor.SessionState.SetString("__MARKER__", result);
return result;
'@
    [void](Send-ScenarioEditor $context $editor -Code $code.Replace('__MARKER__', $marker))
    $selected = Wait-ScenarioEditor $context $editor -Code "return UnityEditor.SessionState.GetString(`"$marker`", `"`");" -Until { param($v) $v.Length -gt 0 }
    [void](Save-ScenarioArtifact $context -Name 'installed-candidate.txt' -Content $selected)
    $result, $target, $revision, $form, $digest = $selected -split '\|', 5
    if ($result -cne 'installed' -or $target -cne 'StandaloneWindows64-Player' -or !$revision -or
        $form -cnotin @('Whole','Units') -or $digest -notmatch '^[0-9a-fA-F]{64}$') {
        throw "Installed Built preflight failed: $selected"
    }
    return @{ revision = $revision; form = $form; digest = $digest }
}

function Read-RetentionScenes($context, $cli, [string]$name) {
    $data = Invoke-StatsCli $context $cli $name @('send', '--command', 'osm.scenes')
    $row = @($data -split '\r?\n' | Where-Object { $_.TrimStart().StartsWith('{') })[-1]
    return ConvertFrom-Json $row -AsHashtable
}

function Invoke-RetentionOperation($context, $editor, [ValidateSet('acquire','unload')][string]$operation, [long]$instance) {
    $id = [guid]::NewGuid().ToString('N')
    $marker = "OSM.S94d.Operation.$id"
    $action = if ($operation -ceq 'acquire') {
        @'
var assets = (OneStarMaker.Runtime.AssetManagement.IAssetManagement)ReadInitializer("AssetManagement");
var handle = await assets.LoadContentAssetAsync<OneStarMaker.Runtime.SceneSystem.SceneResourceMap>(
    SampleGame.DependOnAll.DirectoryBootstrapKeys.SceneResourceMap,
    SampleGame.DependOnAll.DirectoryBootstrapKeys.Representation,
    OneStarMaker.Runtime.AssetManagement.AssetOwner.Scene("Title"));
if (!handle.IsValid) throw new System.InvalidOperationException("Title map handle was invalid.");
'@
    } else {
        'await director.UnloadScene("Title");'
    }
    $code = @'
const string marker = "__MARKER__";
async System.Threading.Tasks.Task Apply()
{
    int start = UnityEngine.Time.frameCount;
    UnityEditor.SessionState.SetString(marker, "started|" + start + "|-1");
    try
    {
        const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var initializer = typeof(SampleGame.DependOnAll.AppInitializer).GetField("s_instance",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
        object ReadInitializer(string property) => typeof(OneStarMaker.Runtime.AbstractApplicationInitializer)
            .GetProperty(property, inst).GetValue(initializer);
        var director = (OneStarMaker.Runtime.SceneSystem.SceneDirector)ReadInitializer("SceneDirector");
        var snapshot = director.GetType().GetMethod("CaptureDebugSnapshot", inst).Invoke(director, null);
        var scenes = (System.Collections.IEnumerable)snapshot.GetType().GetProperty("Scenes").GetValue(snapshot);
        bool sameTitle = false;
        foreach (var scene in scenes)
        {
            var type = scene.GetType();
            if ((string)type.GetProperty("Id").GetValue(scene) == "Title")
                sameTitle = type.GetProperty("State").GetValue(scene).ToString() == "Stable" &&
                    (long)type.GetProperty("InstanceSequence").GetValue(scene) == __INSTANCE__L;
        }
        if (!sameTitle) throw new System.InvalidOperationException("Title identity changed before the operation.");
        __ACTION__
        UnityEditor.SessionState.SetString(marker, "completed|" + start + "|" + UnityEngine.Time.frameCount);
    }
    catch (System.Exception ex)
    {
        UnityEditor.SessionState.SetString(marker, "failed|" + start + "|" + UnityEngine.Time.frameCount + "|" + ex);
    }
}
if (UnityEditor.SessionState.GetString(marker, "").Length == 0) _ = Apply();
return UnityEditor.SessionState.GetString(marker, "");
'@
    $code = $code.Replace('__MARKER__', $marker).Replace('__INSTANCE__', [string]$instance).Replace('__ACTION__', $action)
    [void](Save-ScenarioArtifact $context -Name "$operation-request.json" -Content (ConvertTo-Json @{ id = $id; instance = $instance }))
    $sent = Send-ScenarioEditor $context $editor -Code $code
    $result = $sent.Value
    if ($result -notmatch '^(completed|failed)\|') {
        $result = Wait-ScenarioEditor $context $editor -Code "return UnityEditor.SessionState.GetString(`"$marker`", `"`");" -Until {
            param($v) $v -match '^(completed|failed)\|'
        }
    }
    $status, $start, $end, $detail = $result -split '\|', 4
    $record = @{ id = $id; instance = $instance; status = $status; start = [long]$start; end = [long]$end; detail = $detail }
    [void](Save-ScenarioArtifact $context -Name "$operation-result.json" -Content (ConvertTo-Json $record))
    if ($status -cne 'completed' -or $record.start -gt $record.end) { throw "$operation failed: $result" }
    return $record
}

# Acquisition and unload cannot be repeated, so an incomplete sample must not let the scenario advance.
# This checks completeness only. The judgment phase interprets the counts and states.
function Test-RetentionSample($summary, [object[]]$rows) {
    $p = $summary['payload']
    $frame = $summary['unityFrameAtEnd']
    # The writer omits unavailable fields. Requiring an integer keeps a missing value distinct from a measured 0.
    $isCount = { param($value) $value -is [long] -and $value -ge 0 }
    foreach ($field in 'snapshotSequence','registryEntries','refCountMismatches','appOwnerRefs','manualOwnerRefs',
            'sceneOwnerRefs','bindOwnerRefs','sceneOwnerRows','bindOwnerRows') {
        if (!(& $isCount $p[$field])) { return $false }
    }
    if ($p['snapshotSequence'] -lt 1 -or $p['refCountMismatches'] -ne 0 -or
        $p['observationRestarted'] -isnot [bool]) { return $false }

    if ($p['cacheState'] -ceq 'Observed') {
        if (!(& $isCount $p['cacheEntries'])) { return $false }
    } elseif ($p['cacheState'] -cnotin @('NotConfigured','Unavailable') -or $null -ne $p['cacheEntries']) { return $false }

    $directoryCounts = @('registeredSessions','liveTokens','unreleasedLayers','pendingOperations','failedCleanups')
    if ($p['directoryState'] -ceq 'Observed') {
        if (![object]::Equals($p['attachedSessions'], [long]1) -or $p['reservationReturnConfirmed'] -isnot [bool] -or
            $p['directorySessionState'] -cnotin @('Closed','CloseFailed','Faulted','Stopping','Accepting')) { return $false }
        foreach ($field in $directoryCounts) { if (!(& $isCount $p[$field])) { return $false } }
    } else {
        $attached = switch -CaseSensitive ([string]$p['directoryState']) {
            'NotAttached' { [object]::Equals($p['attachedSessions'], [long]0) }
            'Unavailable' { $null -eq $p['attachedSessions'] }
            default { $false }
        }
        if (!$attached) { return $false }
        foreach ($field in $directoryCounts + @('directorySessionState','reservationReturnConfirmed')) {
            if ($null -ne $p[$field]) { return $false }
        }
    }

    foreach ($stage in 'Scene','Bind') {
        $prefix = $stage.ToLowerInvariant()
        if ($null -ne $p["${prefix}OwnerOmissionReason"]) { return $false }
        $details = @($rows | Where-Object { $_['payload']['stage'] -ceq $stage })
        $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        $total = [long]0
        foreach ($row in $details) {
            $target = $row['payload']['targetIdentity']
            $refs = $row['payload']['ownerRefs']
            if ($row['unityFrameAtStart'] -ne $frame -or $row['unityFrameAtEnd'] -ne $frame -or
                $refs -isnot [long] -or $refs -le 0 -or $target -isnot [string] -or !$target -or
                !$seen.Add($target)) { return $false }
            $total += $refs
        }
        if ($details.Count -ne $p["${prefix}OwnerRows"] -or $total -ne $p["${prefix}OwnerRefs"]) { return $false }
    }
    # A row with any other stage makes the group ambiguous.
    return $rows.Count -eq 1 + $p['sceneOwnerRows'] + $p['bindOwnerRows']
}

function Wait-RetentionSample($directory, $offsets, $sessionId, [long]$afterFrame, [switch]$AnySummary) {
    $deadline = [DateTime]::UtcNow.AddSeconds(35)
    while ([DateTime]::UtcNow -lt $deadline) {
        $groups = Get-SavedFrameRows $directory $offsets $sessionId 'AssetRetention' |
            Where-Object { $_['kind'] -ceq 'sample' -and $_['payload']['shape'] -ceq 'AssetRetention' } |
            Group-Object { [string]$_['traceId'] }
        foreach ($group in $groups) {
            $summaries = @($group.Group | Where-Object { $_['payload']['stage'] -ceq 'Summary' })
            if ($summaries.Count -ne 1) { continue }
            $summary = $summaries[0]
            $frame = $summary['unityFrameAtEnd']
            if ($null -eq $frame -or $frame -le $afterFrame -or $summary['unityFrameAtStart'] -ne $frame) { continue }
            if ($AnySummary) { return $summary }
            if (Test-RetentionSample $summary @($group.Group)) { return $summary }
        }
        Start-Sleep -Milliseconds 500
    }
    throw "No eligible AssetRetention snapshot saved after frame $afterFrame."
}

function Wait-RetentionExitRows($directory, $offsets, $sessionId, [long]$instance, $operation) {
    $deadline = [DateTime]::UtcNow.AddSeconds(35)
    while ([DateTime]::UtcNow -lt $deadline) {
        $rows = foreach ($boundary in @(@{ name = 'SceneUnload'; stage = 'Completed' }, @{ name = 'ScenePhase'; stage = 'AfterUnloading' })) {
            Get-SavedFrameRows $directory $offsets $sessionId $boundary.name | Where-Object {
                $_['payload']['targetIdentity'] -ceq 'Title' -and $_['payload']['instanceSequence'] -eq $instance -and
                $_['payload']['stage'] -ceq $boundary.stage -and $_['isSuccess'] -eq $true -and
                $_['unityFrameAtEnd'] -ge $operation.start -and $_['unityFrameAtEnd'] -le $operation.end
            }
        }
        if (@($rows | Select-Object -ExpandProperty name -Unique).Count -eq 2) { return $rows }
        Start-Sleep -Milliseconds 500
    }
    throw 'The Title exit markers were not saved for the selected Scene instance.'
}

function Invoke-RetentionTitle($context, $editor, $cli, $rolling, $offsets, [string]$sessionId, [switch]$SmokeOnly) {
    $scenes = Read-RetentionScenes $context $cli 'retention-title-before'
    $title = @($scenes['scenes'] | Where-Object { $_['id'] -ceq 'Title' -and $_['state'] -ceq 'Stable' })
    if ($title.Count -ne 1 -or $title[0]['instanceSeq'] -le 0 -or $null -eq $scenes['capturedFrame']) {
        throw 'No stable Title instance in the bootstrap Director.'
    }
    $instance = $title[0]['instanceSeq']
    $baseline = Wait-RetentionSample $rolling $offsets $sessionId $scenes['capturedFrame'] -AnySummary:$SmokeOnly
    [void](Save-ScenarioArtifact $context -Name 'retention-baseline.json' -Content (ConvertTo-Json -Depth 8 $baseline))
    if ($SmokeOnly) { return }

    $frame = [long]$baseline['unityFrameAtEnd']
    [void](Wait-ScenarioEditor $context $editor -Code "return (UnityEngine.Time.frameCount > $frame).ToString();" -Until { param($v) $v -ceq 'True' })
    $acquire = Invoke-RetentionOperation $context $editor 'acquire' $instance
    if ($frame -ge $acquire.start) { throw 'Baseline overlaps the acquisition operation.' }
    $held = Wait-RetentionSample $rolling $offsets $sessionId $acquire.end
    [void](Save-ScenarioArtifact $context -Name 'retention-held.json' -Content (ConvertTo-Json -Depth 8 $held))
    $frame = [long]$held['unityFrameAtEnd']
    [void](Wait-ScenarioEditor $context $editor -Code "return (UnityEngine.Time.frameCount > $frame).ToString();" -Until { param($v) $v -ceq 'True' })
    $unload = Invoke-RetentionOperation $context $editor 'unload' $instance
    if ($frame -ge $unload.start) { throw 'Held sample overlaps the unload operation.' }
    $exitRows = @(Wait-RetentionExitRows $rolling $offsets $sessionId $instance $unload)
    [void](Save-ScenarioArtifact $context -Name 'retention-exit-rows.json' -Content (ConvertTo-Json -Depth 8 -InputObject $exitRows))
    $first = Wait-RetentionSample $rolling $offsets $sessionId $unload.end
    $later = Wait-RetentionSample $rolling $offsets $sessionId $first['unityFrameAtEnd']
    [void](Save-ScenarioArtifact $context -Name 'retention-after.json' -Content (ConvertTo-Json -Depth 8 -InputObject @($first, $later)))
    $after = Read-RetentionScenes $context $cli 'retention-title-after'
    if (@($after['scenes'] | Where-Object { $_['id'] -ceq 'Title' }).Count) {
        throw 'Title is still present or reentered during the retention observation.'
    }
}

$scenarioName = if ($LoadProbes) { 'scene-load-probes' } elseif ($AssetRetention) { 's94d-asset-retention' } elseif ($FrameIntervals) { 's94c-frame-telemetry' } else { 's94a-stats' }
$scenario = if ($LoadProbes) { New-Scenario -Name $scenarioName -Checkout 'E' -UnityRoot $UnityRoot -UnityExe $UnityExe } else { New-Scenario -Name $scenarioName -Checkout 'E' }
Add-ScenarioCase $scenario -Name 'built-play' -Checkout 'E' -Body {
    param($context)
    if ($context.DryRun) { return }
    $captureTarget = 'Spring_Cell_0_3'
    if (($FrameIntervals -or $AssetRetention -or $LoadProbes) -and (Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'")) {
        throw 'Another Unity process is running. Built Play requires the PC Unity slot.'
    }
    $root = $context.CheckoutRoot
    $studio = Join-Path $root 'tools/DebugStudio'
    $build = Invoke-ScenarioCommand $context -Executable (Get-Command dotnet).Source -Arguments @('build', (Join-Path $studio 'DebugStudio.sln'), '-c', 'Release') -TimeoutMs 600000
    if (!$build.Signaled -or $build.ExitCode -ne 0) { throw 'DebugStudio Release build failed.' }

    $hostExe = Join-Path $studio 'src/DebugStudio.App/bin/Release/net8.0-windows/DebugStudio.App.exe'
    $cli = Join-Path $studio 'src/DebugStudio.Cli/bin/Release/net8.0/debugstudio-cli.exe'
    $rolling = Join-Path $env:LOCALAPPDATA 'DebugStudio/telemetry'
    $hostLogs = Join-Path $env:LOCALAPPDATA 'DebugStudio/logs'
    if (Get-NetTCPConnection -State Listen -LocalPort 5011,5012 -ErrorAction SilentlyContinue) {
        throw 'DebugStudio is already using one of the required ports.'
    }
    $offsets = Get-StatsOffsets $rolling
    $logOffsets = Get-StatsOffsets $hostLogs
    $gameLogs = Join-Path $root 'unity/OneStarMakerLocal/Log'
    $gameLogOffsets = if ($FrameIntervals) { Get-StatsOffsets $gameLogs '*.log' } else { @{} }
    $captureStart = [DateTime]::UtcNow
    [void](Save-ScenarioArtifact $context -Name 'capture-start.json' -Content (ConvertTo-Json @{
        utc = $captureStart; commit = $script:Commit; offsets = $offsets
        logOffsets = $logOffsets; gameLogOffsets = $gameLogOffsets; cell = $captureTarget; frameIntervals = [bool]$FrameIntervals
        assetRetention = [bool]$AssetRetention; loadProbes = [bool]$LoadProbes; smokeOnly = [bool]$SmokeOnly
    }))
    if ($LoadProbes) {
        [void](Save-ScenarioArtifact $context -Name 'unity-resolution.json' -Content (ConvertTo-Json @{
            requestedVersion = $loadProbeRequestedVersion
            executable = $loadProbeUnityExecutable
            fileVersion = $loadProbeUnityFileVersion
        }))
    }

    $helper = Start-ScenarioHelper $context -Executable $hostExe -Arguments @('--listen') -WorkingDirectory (Split-Path $hostExe) -TimeoutMs 10000
    $process = Get-Process -Id $helper.Pid
    $null = $process.Handle
    $session = $null
    $settings = 'unity/UserSettings/EditorUserSettings.asset'
    $originalSettings = $null
    $savedValues = $null
    $captureId = $null
    $sessionId = $null
    $operationError = $null
    $teardownError = $null
    try {
        Wait-StatsListeners $context $helper.Pid -HelperAlive { !$process.HasExited }
        $previousLevel = $env:SAMPLEGAME_TELEMETRY__LEVEL
        $previousSend = $env:SAMPLEGAME_DEBUGSOCKET__SENDTELEMETRY
        $previousTarget = $env:SAMPLEGAME_TELEMETRY__PROFILER__CAPTURESCENE
        $previousProfiler = $env:SAMPLEGAME_TELEMETRY__PROFILER__ENABLED
        try {
            $env:SAMPLEGAME_TELEMETRY__LEVEL = if ($LoadProbes) { 'Summary' } else { 'Verbose' }
            $env:SAMPLEGAME_DEBUGSOCKET__SENDTELEMETRY = 'true'
            if ($FrameIntervals -or $LoadProbes) {
                $env:SAMPLEGAME_TELEMETRY__PROFILER__CAPTURESCENE = $captureTarget
                $env:SAMPLEGAME_TELEMETRY__PROFILER__ENABLED = 'true'
            }
            $session = Start-ScenarioEditor $context
        } finally {
            $env:SAMPLEGAME_TELEMETRY__LEVEL = $previousLevel
            $env:SAMPLEGAME_DEBUGSOCKET__SENDTELEMETRY = $previousSend
            $env:SAMPLEGAME_TELEMETRY__PROFILER__CAPTURESCENE = $previousTarget
            $env:SAMPLEGAME_TELEMETRY__PROFILER__ENABLED = $previousProfiler
        }
        $savedValues = Read-ScenarioEditor $context $session -Code @'
return (UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.RunPurpose") ?? "") + "|" +
    (UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.Route") ?? "");
'@
        $settingsPath = Join-Path $root $settings
        if (Test-Path -LiteralPath $settingsPath) {
            $originalSettings = [IO.File]::ReadAllBytes($settingsPath)
            [void](Set-ScenarioFile $context -Checkout E -Path $settings -Content $originalSettings)
        }
        $selection = Send-ScenarioEditor $context $session -Code @'
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (UnityEngine.SceneManagement.SceneManager.sceneCount != 1 || scene.path.Length != 0 || scene.rootCount != 0)
{
    for (var index = 0; index < UnityEngine.SceneManagement.SceneManager.sceneCount; index++)
        if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(index).isDirty) return "dirty start scene";
    UnityEditor.SceneManagement.EditorSceneManager.NewScene(
        UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
}
var t = System.Linq.Enumerable.First(System.Linq.Enumerable.Select(System.AppDomain.CurrentDomain.GetAssemblies(),
    a => a.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryWindow")), x => x != null);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
t.GetMethod("SelectRunPurpose", flags).Invoke(null, new object[] { "spring-planner-whitebox" });
var route = t.GetMethod("SelectRoute", flags);
route.Invoke(null, new[] { System.Enum.Parse(route.GetParameters()[0].ParameterType, "Built") });
UnityEditor.SessionState.SetString("OSM.PlayEntry.SaveAssetsResponse.v1", "cancel");
return "selected";
'@
        if (!$selection.Answered -or $selection.Value -ne 'selected') { throw "Play preflight: $($selection.Value)" }
        $candidate = if ($AssetRetention -or $LoadProbes) { Get-InstalledBuiltCandidate $context $session }
        $play = & (Join-Path $root 'tools/unity-editor.cmd') command editor_play 2>&1 | Out-String
        $playExit = $LASTEXITCODE
        [void](Save-ScenarioArtifact $context -Name 'editor-play.txt' -Content $play)
        if ($playExit -ne 0) { throw "editor_play exit $playExit" }
        $playing = 'return UnityEditor.EditorApplication.isPlaying ? "playing" : "waiting";'
        [void](Wait-ScenarioEditor $context $session -Code $playing -Until { param($v) $v -ceq 'playing' } -TimeoutMs 180000 -QuietMs 15000)
        $entry = Read-ScenarioEditor $context $session -Code 'return UnityEditor.SessionState.GetString("OSM.PlayEntry.Record.v1", "");'
        [void](Save-ScenarioArtifact $context -Name 'play-entry.json' -Content $entry)
        $plan = $entry | ConvertFrom-Json
        if ($plan.policy.route -cne 'Built' -or $plan.policy.runPurpose -cne 'spring-planner-whitebox' -or
            !$plan.record.revision -or $plan.record.overlayRegistered) { throw 'Play did not adopt the installed Built fixture.' }
        if ($null -ne $candidate -and ($plan.record.revision -cne $candidate.revision -or
                $plan.record.contentForm -cne $candidate.form -or $plan.record.candidateDigest -cne $candidate.digest)) {
            throw 'Play entry revision, form or digest changed after the installed preflight.'
        }

        [void](Invoke-StatsCli $context $cli 'title-ping' @('send', '--command', 'debugsocket.ping'))
        $preRollDeadline = [DateTime]::UtcNow.AddSeconds(60)
        Wait-StatsScenes $context $cli 'title-scenes' @('Title')
        $effective = Read-ScenarioEditor $context $session -Code @'
return OneStarMaker.Foundation.Telemetry.AppTelemetry.Level.ToString() + "|" +
    OneStarMaker.Foundation.DebugSocket.UnitySessionCorrelationContext.SessionId + "|" +
    UnityEngine.Application.unityVersion + "|" + UnityEngine.SystemInfo.graphicsDeviceType;
'@
        [void](Save-ScenarioArtifact $context -Name 'play-session.txt' -Content $effective)
        $level, $sessionId, $unityVersion, $graphicsDevice = $effective -split '\|'
        $expectedLevel = if ($LoadProbes) { 'Summary' } else { 'Verbose' }
        if ($level -cne $expectedLevel -or $unityVersion -cne '6000.6.9f1' -or !$graphicsDevice -or $graphicsDevice -ceq 'Null' -or
            !(Select-String -LiteralPath $session.LogPath -Pattern 'DebugSocket configured.*sendTelemetry=True' -Quiet)) {
            throw 'Effective AppTelemetry level, socket settings or Unity version differ from the frozen conditions.'
        }
        if ($LoadProbes) {
            if (!$sessionId) { throw 'Play did not supply a Runtime session ID.' }
            $profilerEnabled = Read-ScenarioEditor $context $session -Code @'
const System.Reflection.BindingFlags instance = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var initializer = typeof(SampleGame.DependOnAll.AppInitializer).GetField("s_instance",
    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var config = (OneStarMaker.Foundation.Config.AppConfig)typeof(OneStarMaker.Runtime.AbstractApplicationInitializer)
    .GetProperty("Config", instance).GetValue(initializer);
return config == null ? "missing" : config.GetBool("telemetry:profiler:enabled", true).ToString();
'@
            [void](Save-ScenarioArtifact $context -Name 'load-probe-profiler.txt' -Content $profilerEnabled)
            if ($profilerEnabled -cne 'True') { throw 'Profiler telemetry was not enabled in the running app.' }
        }
        if ($FrameIntervals) {
            if ($graphicsDevice -cne 'Direct3D11') { throw 'Direct3D11 could not be confirmed in the Editor.' }
            Wait-FrameCaptureTarget $context $gameLogs $gameLogOffsets $captureStart $captureTarget $preRollDeadline
        }
        if ($AssetRetention) {
            if (!$sessionId) { throw 'Play did not supply a Runtime session ID.' }
            Invoke-RetentionTitle $context $session $cli $rolling $offsets $sessionId -SmokeOnly:$SmokeOnly
        } else {
            $findButton = @'
var ui = UnityEngine.Object.FindFirstObjectByType<OneStarMaker.Runtime.UISystem.UICommon>();
if (ui == null) return "missing UI";
var field = typeof(OneStarMaker.Runtime.UISystem.UICommon).GetField("_panelRoot",
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var root = field.GetValue(ui) as UnityEngine.UIElements.VisualElement;
var button = root == null ? null : UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(root, "start-button");
if (button == null || !button.enabledInHierarchy) return "missing button";
'@
            $probeButton = $findButton + [Environment]::NewLine + 'return "ready";'
            [void](Wait-ScenarioEditor $context $session -Code $probeButton -Until { param($v) $v -ceq 'ready' } -TimeoutMs 60000)
            $submit = $findButton + [Environment]::NewLine + @'
using (var submit = UnityEngine.UIElements.NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); }
return "sent";
'@
            if ($FrameIntervals) { Wait-FramePreRoll $context $rolling $offsets $sessionId $preRollDeadline }
            $click = Send-ScenarioEditor $context $session -Code $submit
            if (!$click.Answered -or $click.Value -ne 'sent') { throw "Title start: $($click.Value)" }
            Wait-StatsScenes $context $cli 'game-scenes' @('InGameSession', $captureTarget)
            if ($FrameIntervals) {
                $endDeadline = [DateTime]::UtcNow.AddSeconds(60)
                $captureId = Wait-FrameCaptureEnd $rolling $offsets $sessionId $captureTarget $endDeadline
            }
            if ($LoadProbes) {
                Wait-LoadProbeWindow $rolling $offsets $sessionId $captureTarget ([DateTime]::UtcNow.AddSeconds(60))
            }
        }
    } catch {
        if (!$FrameIntervals -and !$AssetRetention -and !$LoadProbes) { throw }
        $operationError = $_
    } finally {
        try {
            if ($session) {
                if ($null -ne $savedValues) {
                    $first, $second = ($savedValues -split '\|', 2) | ForEach-Object { ConvertTo-Json -InputObject $_ -Compress }
                    [void](Send-ScenarioEditor $context $session -Code @"
UnityEditor.EditorUserSettings.SetConfigValue("OSM.PlayEntry.RunPurpose", $first);
UnityEditor.EditorUserSettings.SetConfigValue("OSM.PlayEntry.Route", $second);
return "restored";
"@)
                }
                $exit = Stop-ScenarioEditor $context $session
                if (!$exit.Signaled -or $exit.Forced -or $exit.ExitCode -ne 0) { throw 'Editor exit was not confirmed.' }
                if ($null -ne $originalSettings) { Reset-StatsSettings $context $settingsPath $originalSettings }
            }
        } catch {
            if (!$AssetRetention -and !$LoadProbes) { throw }
            $teardownError = $_
        } finally {
            try { Close-StatsHelper $context $process }
            catch {
                if (!$AssetRetention -and !$LoadProbes) { throw }
                if ($null -eq $teardownError) { $teardownError = $_ }
            }
        }
    }
    if (!$process.WaitForExit(10000) -or $process.ExitCode -ne 0) {
        if (!$AssetRetention -and !$LoadProbes) { throw 'DebugStudio did not flush and exit normally.' }
        if ($null -eq $teardownError) { $teardownError = 'DebugStudio did not flush and exit normally.' }
    }

    $capture = @(Save-StatsRollingTail $context $rolling 'tail' $offsets)
    $capturedLogs = @(Save-StatsRollingTail $context $hostLogs 'host' $logOffsets)
    [void](Save-ScenarioArtifact $context -Name 'capture-offsets.json' -Content (ConvertTo-Json @{
        telemetry = $capture; hostLogs = $capturedLogs
    }))
    if ($AssetRetention) {
        if ($null -ne $teardownError) {
            [void](Save-ScenarioArtifact $context -Name 'retention-teardown-error.txt' -Content ([string]$teardownError))
        }
        try {
            if (!$sessionId -or $capture.Count -eq 0) { throw 'No saved telemetry for the Runtime session.' }
            $argsForRetention = @('telemetry')
            foreach ($file in $capture) { $argsForRetention += @('--input', $file.path) }
            $argsForRetention += @('--session', $sessionId, '--name', 'AssetRetention', '--name', 'SceneUnload', '--name', 'ScenePhase')
            $rows = Invoke-StatsCli $context $cli 'asset-retention' $argsForRetention
            if ($rows -cnotmatch '"name"\s*:\s*"AssetRetention"') { throw 'CLI found no saved AssetRetention rows for the Runtime session.' }
        } finally {
            if ($null -ne $operationError) { throw $operationError }
            if ($null -ne $teardownError) { throw $teardownError }
        }
        return
    }
    if ($LoadProbes) {
        if ($null -ne $operationError) { throw $operationError }
        if (@($capture).Count -eq 0) { throw 'No appended telemetry was captured.' }
        $arguments = @('telemetry')
        foreach ($file in $capture) { $arguments += @('--input', $file.path) }
        $arguments += @('--session', $sessionId, '--name', 'FrameIntervalSummary', '--name', 'ContentSceneLoad', '--name', 'SceneLoadPeriod', '--name', 'UpdateActivationGate')
        [void](Invoke-StatsCli $context $cli 'scene-load-probes' $arguments)
        if ($null -ne $teardownError) { throw $teardownError }
        return
    }
    if ($null -ne $operationError) { throw $operationError }
    if (@($capture).Count -eq 0) { throw 'No appended telemetry was captured.' }
    $arguments = @('telemetry')
    foreach ($file in $capture) { $arguments += @('--input', $file.path) }
    $arguments += @('--session', $sessionId)
    if ($FrameIntervals) {
        [void](Invoke-StatsCli $context $cli 'frame-interval-summary' ($arguments + @('--name', 'FrameIntervalSummary')))
        $report = Invoke-StatsCli $context $cli 'frame-interval-capture' ($arguments + @('--frame-capture', $captureId))
        Assert-FrameCaptureReport $report $sessionId $captureTarget $captureId
        return
    }
    $arguments += @('--name', 'StreamingStats', '--name', 'ScenePhase')
    [void](Invoke-StatsCli $context $cli 'session' $arguments)
    $cellRows = Invoke-StatsCli $context $cli 'cell' ($arguments + @('--target', 'Spring_Cell_0_3'))
    if (!$cellRows.Trim()) { throw 'CLI found no appended rows for the connected session and requested cell.' }
}

$result = Invoke-Scenario $scenario -RunId $RunId -Commit $Commit -DryRun:$DryRun
if ($result.RunRoot) { Write-Host "[$scenarioName] $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
