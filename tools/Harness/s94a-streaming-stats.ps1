[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Commit,
    [Parameter(Mandatory)][string]$RunId,
    [switch]$DryRun
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Scenario.psm1')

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

function Get-StatsOffsets($directory) {
    $offsets = @{}
    Get-ChildItem -LiteralPath $directory -Filter '*.ndjson' -File -ErrorAction SilentlyContinue |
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

$scenario = New-Scenario -Name 's94a-stats' -Checkout 'E'
Add-ScenarioCase $scenario -Name 'built-play' -Checkout 'E' -Body {
    param($context)
    if ($context.DryRun) { return }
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
    [void](Save-ScenarioArtifact $context -Name 'capture-start.json' -Content (ConvertTo-Json @{
        utc = [DateTimeOffset]::UtcNow; commit = $script:Commit; offsets = $offsets
        logOffsets = $logOffsets; cell = 'Spring_Cell_0_3'
    }))

    $helper = Start-ScenarioHelper $context -Executable $hostExe -Arguments @('--listen') -WorkingDirectory (Split-Path $hostExe) -TimeoutMs 10000
    $process = Get-Process -Id $helper.Pid
    $null = $process.Handle
    $session = $null
    $settings = 'unity/UserSettings/EditorUserSettings.asset'
    $originalSettings = $null
    $savedValues = $null
    try {
        Wait-StatsListeners $context $helper.Pid -HelperAlive { !$process.HasExited }
        $previousLevel = $env:SAMPLEGAME_TELEMETRY__LEVEL
        $previousSend = $env:SAMPLEGAME_DEBUGSOCKET__SENDTELEMETRY
        try {
            $env:SAMPLEGAME_TELEMETRY__LEVEL = 'Verbose'
            $env:SAMPLEGAME_DEBUGSOCKET__SENDTELEMETRY = 'true'
            $session = Start-ScenarioEditor $context
        } finally {
            $env:SAMPLEGAME_TELEMETRY__LEVEL = $previousLevel
            $env:SAMPLEGAME_DEBUGSOCKET__SENDTELEMETRY = $previousSend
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

        [void](Invoke-StatsCli $context $cli 'title-ping' @('send', '--command', 'debugsocket.ping'))
        Wait-StatsScenes $context $cli 'title-scenes' @('Title')
        $effective = Read-ScenarioEditor $context $session -Code @'
return OneStarMaker.Foundation.Telemetry.AppTelemetry.Level.ToString() + "|" +
    OneStarMaker.Foundation.DebugSocket.UnitySessionCorrelationContext.SessionId + "|" +
    UnityEngine.Application.unityVersion + "|" + UnityEngine.SystemInfo.graphicsDeviceType;
'@
        [void](Save-ScenarioArtifact $context -Name 'play-session.txt' -Content $effective)
        $level, $sessionId, $unityVersion, $graphicsDevice = $effective -split '\|'
        if ($level -cne 'Verbose' -or $unityVersion -cne '6000.6.9f1' -or !$graphicsDevice -or $graphicsDevice -ceq 'Null' -or
            !(Select-String -LiteralPath $session.LogPath -Pattern 'DebugSocket configured.*sendTelemetry=True' -Quiet)) {
            throw 'Effective AppTelemetry level, socket settings or Unity version differ from the frozen conditions.'
        }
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
        $click = Send-ScenarioEditor $context $session -Code $submit
        if (!$click.Answered -or $click.Value -ne 'sent') { throw "Title start: $($click.Value)" }
        Wait-StatsScenes $context $cli 'game-scenes' @('InGameSession', 'Spring_Cell_0_3')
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
        } finally {
            Close-StatsHelper $context $process
        }
    }
    if (!$process.WaitForExit(10000) -or $process.ExitCode -ne 0) { throw 'DebugStudio did not flush and exit normally.' }

    $capture = @(Save-StatsRollingTail $context $rolling 'tail' $offsets)
    $capturedLogs = @(Save-StatsRollingTail $context $hostLogs 'host' $logOffsets)
    [void](Save-ScenarioArtifact $context -Name 'capture-offsets.json' -Content (ConvertTo-Json @{
        telemetry = $capture; hostLogs = $capturedLogs
    }))
    if (@($capture).Count -eq 0) { throw 'No appended telemetry was captured.' }
    $arguments = @('telemetry')
    foreach ($file in $capture) { $arguments += @('--input', $file.path) }
    $arguments += @('--session', $sessionId, '--name', 'StreamingStats', '--name', 'ScenePhase')
    [void](Invoke-StatsCli $context $cli 'session' $arguments)
    $cellRows = Invoke-StatsCli $context $cli 'cell' ($arguments + @('--target', 'Spring_Cell_0_3'))
    if (!$cellRows.Trim()) { throw 'CLI found no appended rows for the connected session and requested cell.' }
}

$result = Invoke-Scenario $scenario -RunId $RunId -Commit $Commit -DryRun:$DryRun
if ($result.RunRoot) { Write-Host "[s94a] $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
