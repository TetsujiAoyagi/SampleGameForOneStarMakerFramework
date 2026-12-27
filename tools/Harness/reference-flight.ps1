[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Commit,
    [Parameter(Mandatory)][string]$RunId,
    [Parameter(Mandatory)][ValidateSet('E', 'P', 'WE', 'WP', 'K')][string]$Group,
    [string]$PlayerDirectory = '',
    [string]$CellCenters = '',
    [ValidateSet('spring-full', 'spring-planner-whitebox')][string]$EditorContentSet = 'spring-full',
    [string]$Only = '',
    [switch]$DryRun
)
# 参照フライトの run を決まった順に流し、起動の条件と原記録を保存する。値の計算と合否の判定はしない（記録を読む側が行う）。
# 1 run が 1 case で、失敗した run の所で止まる。取り直しは、同じ RunId に -Only 'P-3,P-4' のように続きの名前を渡す。
#   E  : Editor の installed の Built Play。P  : 遊べる Player。WE・WP : 同時ロードの幅を明示した Editor・測定用の Player。
#   K  : 今と候補の中核の比べ（実験の branch だけ。docs/handoff/SCENE_KERNEL_CANDIDATE_FLIGHT.md）。段ごとに -Only で流す。
# Player は build しない。P・WP・K は、build 済みの folder（-PlayerDirectory）と、Editor の run が保存した cell-centers.json
# （-CellCenters）を受け取る。始める前に、他の Unity を全部閉じておく。
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Scenario.psm1')
Import-Module (Join-Path $PSScriptRoot 'DebugStudioCapture.psm1')

$laps = 2
$flightLimit = [TimeSpan]::FromMinutes(8)
$widthDefine = 'OSM_SCENE_LOAD_WIDTH_MEASUREMENT'

function Get-FlightPlan([string]$group) {
    # 並びの正本。幅の組は順番を入れ替えて 4 組とし、時間とともに変わる条件（温度、cache）を片方の幅に寄せない。
    $rows = switch ($group) {
        'E' { @('E-S1', 'Summary', 0), @('E-S2', 'Summary', 0), @('E-V', 'Verbose', 0) }
        'P' { , @('P-W', 'Summary', 0); 1..6 | ForEach-Object { , @("P-$_", 'Summary', 0) }; , @('P-V', 'Verbose', 0) }
        'WE' { @('WE-1', 'Summary', 1), @('WE-2', 'Summary', 2), @('WE-V', 'Verbose', 2) }
        'WP' {
            , @('WP-W', 'Summary', 1)
            $index = 0
            foreach ($width in 1, 2, 2, 1, 1, 2, 2, 1) { $index++; , @("WP-$index", 'Summary', $width) }
            , @('WP-V', 'Verbose', 2)
        }
        'K' {
            , @('K2-1', 'Summary', 0, 'current')
            , @('K2-2', 'Summary', 0, 'candidate')
            , @('K3-W', 'Summary', 0, 'current')
            1..4 | ForEach-Object { , @("K3-$_", 'Summary', 0, 'current') }
            , @('K4-W', 'Summary', 0, 'current')
            $index = 0
            foreach ($side in 'current', 'candidate', 'candidate', 'current', 'current', 'candidate', 'candidate', 'current') { $index++; , @("K4-$index", 'Summary', 0, $side) }
            , @('K4-V1', 'Verbose', 0, 'current')
            , @('K4-V2', 'Verbose', 0, 'candidate')
        }
    }
    $order = 0
    foreach ($row in $rows) {
        $order++
        $pair = if ($row[0] -match '^(?:WP|K4)-(\d)$') { [int][math]::Ceiling([int]$Matches[1] / 2) } else { $null }
        [pscustomobject]@{ name = $row[0]; order = $order; level = $row[1]; width = $(if ($row[2]) { $row[2] } else { $null })
            pair = $pair; warmUp = $row[0].EndsWith('-W'); place = $(if ($group.EndsWith('E')) { 'Editor' } else { 'Player' })
            side = $(if ($row.Count -gt 3) { $row[3] } else { $null }) }
    }
}

function Get-FlightEnvironment($run) {
    $values = [ordered]@{
        SAMPLEGAME_REFERENCEFLIGHT__LAPS = [string]$laps
        SAMPLEGAME_TELEMETRY__LEVEL = $run.level
        SAMPLEGAME_DEBUGSOCKET__ENABLED = 'true'
        SAMPLEGAME_DEBUGSOCKET__MODE = 'connect'
        SAMPLEGAME_DEBUGSOCKET__CONNECTURI = 'ws://127.0.0.1:5011/debugsocket/'
    }
    if ($null -ne $run.width) { $values['SAMPLEGAME_MEASUREMENT__CONTENTSCENELOADWIDTH'] = [string]$run.width }
    # 側は run ごとに置く。寿命の span は、片方の側だけが費用を払わないように、両方の側で止める（計画の D2）。
    if ($null -ne $run.side) { $values['OSM_SPIKE_NO_LIFETIME_SPANS'] = '1' }
    if ($run.side -ceq 'candidate') { $values['OSM_SPIKE_KERNEL'] = 'default' }
    return $values
}

function Invoke-WithFlightEnvironment($values, [scriptblock]$Action) {
    # 起動する process は、この process の環境を引き継ぐ。人の手元に残った SAMPLEGAME_・OSM_ の値を混ぜない。
    $saved = @{}
    foreach ($item in @(Get-ChildItem env: | Where-Object { $_.Name -like 'SAMPLEGAME_*' -or $_.Name -like 'OSM_*' })) { $saved[$item.Name] = $item.Value }
    try {
        foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, [NullString]::Value) }
        foreach ($name in $values.Keys) { [Environment]::SetEnvironmentVariable($name, $values[$name]) }
        & $Action
    } finally {
        foreach ($name in $values.Keys) { [Environment]::SetEnvironmentVariable($name, [NullString]::Value) }
        foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) }
    }
}

function Get-UnityProcessSnapshot {
    return @(Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" | Select-Object ProcessId, ParentProcessId, ExecutablePath)
}

function Get-OtherUnityProcess([object[]]$snapshot, [int]$ownId) {
    # 自分の Editor と、それが起動した取り込みの worker は除く。Unity CLI（unity.exe）は Editor ではない。path を読めない物は他人の Editor と見る。
    # Unity.exe が 1 つも無いと、一覧は空の配列ではなく $null で届く。$null を pipe に流すと 1 件の process として読むので、先に除く。
    $snapshot = @($snapshot | Where-Object { $null -ne $_ })
    $own = [Collections.Generic.HashSet[int]]::new()
    if ($ownId) { [void]$own.Add($ownId) }
    do {
        $before = $own.Count
        foreach ($item in $snapshot) { if ($own.Contains([int]$item.ParentProcessId)) { [void]$own.Add([int]$item.ProcessId) } }
    } while ($own.Count -ne $before)
    return @($snapshot | Where-Object { !$own.Contains([int]$_.ProcessId) -and (!$_.ExecutablePath -or $_.ExecutablePath -match '[\\/]Editor[\\/]Unity\.exe$') })
}

function Read-FlightRows($directory, $positions) {
    # DebugStudio が書いている途中の file を読むので、改行まで届いた行だけを読み、次はその続きから読む。
    foreach ($file in Get-ChildItem -LiteralPath $directory -Filter '*.ndjson' -File -ErrorAction SilentlyContinue | Sort-Object Name) {
        $stream = [IO.File]::Open($file.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read, ([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
        try {
            $start = [long]$positions[$file.Name]
            if ($start -gt $stream.Length) { throw "Rolling file was truncated: $($file.Name)" }
            $bytes = [byte[]]::new($stream.Length - $start)
            $stream.Position = $start
            $stream.ReadExactly($bytes, 0, $bytes.Length)
        } finally { $stream.Dispose() }
        $end = [Array]::LastIndexOf($bytes, [byte]10)
        if ($end -lt 0) { continue }
        $positions[$file.Name] = $start + $end + 1
        foreach ($line in [Text.Encoding]::UTF8.GetString($bytes, 0, $end).Split("`n")) {
            if (!$line.Contains('[ReferenceFlight] event=')) { continue }
            $row = ConvertFrom-Json -InputObject $line.TrimStart([char]0xFEFF) -AsHashtable
            if ($row['category'] -cne 'SampleGame.InGame.Player.ReferenceFlightDriver') { continue }
            $fields = @{}
            foreach ($match in [regex]::Matches($row['message'], '(\w+)=(\S+)')) { $fields[$match.Groups[1].Value] = $match.Groups[2].Value }
            [pscustomobject]@{ sessionId = $row['sessionId']; event = $fields['event']; fields = $fields; message = $row['message'] }
        }
    }
}

function Wait-FlightEnd($directory, $offsets, $run, [DateTime]$deadline, [scriptblock]$OtherUnity, [scriptblock]$Alive,
        [scriptblock]$Pause = { Start-Sleep -Seconds 5 }, [scriptblock]$Now = { [DateTime]::UtcNow }) {
    # 完了の行だけを完走とする。間隔が 5 秒なのは、飛行の間の読み取りを減らすため。
    $positions = $offsets.Clone()
    $start = $null
    while ($true) {
        # 生存は行より先に読む。後に読むと、完了を書いて終わった process を、完了の前に終わったと取り違える。
        $running = [bool](& $Alive)
        $others = @(& $OtherUnity)
        if ($others.Count) { throw "Another Unity process appeared during the flight: $(@($others.ProcessId) -join ', ')" }
        foreach ($row in @(Read-FlightRows $directory $positions)) {
            if ($null -eq $start) {
                if ($row.event -ceq 'failure') { throw "The flight failed before its start: $($row.message)" }
                if ($row.event -cne 'start') { throw "The first saved flight row is not the start: $($row.message)" }
                $start = $row
                if ($row.fields['laps'] -cne [string]$laps -or $row.fields['level'] -cne $run.level -or $row.fields['profiler'] -cne 'True') {
                    throw "The flight started under other conditions: $($row.message)"
                }
                continue
            }
            if ($row.sessionId -cne $start.sessionId -or $row.event -ceq 'start') { throw "Rows of another session or start were mixed in: $($row.message)" }
            if ($row.event -ceq 'failure') { throw "The flight failed: $($row.message)" }
            if ($row.event -ceq 'complete') { return @{ sessionId = $start.sessionId; route = $start.fields['route']; start = $start.message; complete = $row.message } }
        }
        if (!$running) { throw 'The application exited before the completion row was saved.' }
        if ((& $Now) -ge $deadline) { throw 'The completion row was not saved within the limit.' }
        & $Pause
    }
}

function Get-PlayerFacts([string]$directory, [bool]$measurement) {
    $receipt = Join-Path $directory 'build-receipt.json'
    $config = Join-Path $directory 'SampleGame_Data/StreamingAssets/bs4-runtime.json'
    $built = Get-Content -LiteralPath $receipt -Raw | ConvertFrom-Json -AsHashtable
    $content = (Get-Content -LiteralPath $config -Raw | ConvertFrom-Json -AsHashtable)['content']
    # 種類の取り違えは、幅の設定が効かない run や、切替の入った基準値を作る。起動の前に止める。
    if (!$built.ContainsKey('extraScriptingDefines')) { throw "The receipt has no extraScriptingDefines, so the Player kind is unknown: $receipt" }
    if ((@($built['extraScriptingDefines']) -ccontains $widthDefine) -ne $measurement) { throw "The Player is not the kind this group needs (measurement=$measurement): $receipt" }
    return @{ executable = Join-Path $directory 'SampleGame.exe'; receipt = $receipt; config = $config; backend = $built['backend']
        content = @{ set = $content['contentSet']; revision = $content['buildIdentity']; digest = $built['transportManifestSha256'] } }
}

function Save-FlightConditions($context, $run, $values, $player) {
    $root = $context.CheckoutRoot
    $catalog = [IO.File]::ReadAllText((Join-Path $root 'unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime/Distance/WorldCellCatalog.cs'))
    $streaming = @{}
    foreach ($name in 'LoadRadius', 'UnloadRadius', 'MaxInFlight') {
        $match = [regex]::Match($catalog, "const (?:float|int) $name = ([\d.]+)f?;")
        if (!$match.Success) { throw "WorldCellCatalog has no constant $name." }
        $streaming[$name] = [double]$match.Groups[1].Value
    }
    # Unity と package の版、Player の quality の既定は、設定の file をそのまま残す。
    foreach ($path in 'ProjectSettings/ProjectVersion.txt', 'ProjectSettings/QualitySettings.asset', 'Packages/manifest.json', 'Packages/packages-lock.json') {
        [void](Save-ScenarioArtifact $context -Name (Split-Path $path -Leaf) -Path (Join-Path $root "unity/$path"))
    }
    if ($null -ne $player) {
        [void](Save-ScenarioArtifact $context -Name 'build-receipt.json' -Path $player.receipt)
        [void](Save-ScenarioArtifact $context -Name 'bs4-runtime.json' -Path $player.config)
        [void](Save-ScenarioArtifact $context -Name 'cell-centers.json' -Path $CellCenters)
    }
    $computer = Get-CimInstance Win32_ComputerSystem
    [void](Save-ScenarioArtifact $context -Name 'conditions.json' -Content (ConvertTo-Json -Depth 6 @{
        run = $run; group = $Group; laps = $laps; commit = $context.State.Commit; debugStudioCommit = $context.State.Commit; environment = $values
        streaming = $streaming; content = $(if ($null -ne $player) { $player.content }); backend = $(if ($null -ne $player) { $player.backend } else { 'Editor' })
        window = $(if ($null -ne $player) { '1280x720 windowed' }); cacheState = '不明'
        machine = @{ model = $computer.Model; memoryBytes = $computer.TotalPhysicalMemory; os = [Environment]::OSVersion.VersionString
            cpu = @(Get-CimInstance Win32_Processor | ForEach-Object Name); gpu = @(Get-CimInstance Win32_VideoController | ForEach-Object { "$($_.Name) $($_.DriverVersion)" }) }
    }))
}

function Start-FlightEditor($context, $session) {
    # 候補が無いまま Play を押すと取得の経路へ入るので、installed の候補が在る事を先に確かめる。
    $marker = 'OSM.ReferenceFlight.' + [guid]::NewGuid().ToString('N')
    [void](Send-ScenarioEditor $context $session -Code (@'
const System.Reflection.BindingFlags stat = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
const string ns = "SampleGame.DependOnAll.Editor.Build.";
string Select()
{
    UnityEditor.SceneManagement.EditorSceneManager.NewScene(
        UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
    var assembly = System.Linq.Enumerable.First(System.AppDomain.CurrentDomain.GetAssemblies(), a => a.GetType(ns + "PlayEntryWindow") != null);
    var window = assembly.GetType(ns + "PlayEntryWindow");
    window.GetMethod("SelectRunPurpose", stat).Invoke(null, new object[] { "__CONTENTSET__" });
    var route = window.GetMethod("SelectRoute", stat);
    route.Invoke(null, new[] { System.Enum.Parse(route.GetParameters()[0].ParameterType, "Built") });
    UnityEditor.SessionState.SetString("OSM.PlayEntry.SaveAssetsResponse.v1", "cancel");
    var collect = System.Linq.Enumerable.Single(assembly.GetType(ns + "PlayEntryInterceptor").GetMethods(stat),
        m => m.Name == "CollectFacts" && m.GetParameters().Length == 3);
    var facts = collect.Invoke(null, new object[] { assembly.GetType(ns + "PlayHostAccess").GetProperty("Default", stat).GetValue(null), true, null });
    object Read(string property) => facts.GetType().GetProperty(property, inst).GetValue(facts);
    return Read("Candidate") == null ? "missing: " + Read("CandidateFailure") : "installed";
}
string result;
try { result = Select(); } catch (System.Exception ex) { result = "failed: " + ex; }
UnityEditor.SessionState.SetString("__MARKER__", result);
return result;
'@).Replace('__CONTENTSET__', $EditorContentSet).Replace('__MARKER__', $marker))
    $selected = Wait-ScenarioEditor $context $session -Code "return UnityEditor.SessionState.GetString(`"$marker`", `"`");" -Until { param($v) $v.Length -gt 0 } -TimeoutMs 300000
    if ($selected -cne 'installed') { throw "Built Play has no installed content for ${EditorContentSet}: $selected" }
    $play = & (Join-Path $context.CheckoutRoot 'tools/unity-editor.cmd') command editor_play 2>&1 | Out-String
    $playExit = $LASTEXITCODE
    [void](Save-ScenarioArtifact $context -Name 'editor-play.txt' -Content $play)
    if ($playExit -ne 0) { throw "editor_play exit $playExit" }
    [void](Wait-ScenarioEditor $context $session -Code 'return UnityEditor.EditorApplication.isPlaying ? "playing" : "waiting";' -Until { param($v) $v -ceq 'playing' } -TimeoutMs 180000 -QuietMs 15000)
}

function Save-EditorFacts($context, $session) {
    # 完了の後の Title で読む。飛行の間に eval を送ると、frame の値に混ざる。
    $entry = Read-ScenarioEditor $context $session -Code 'return UnityEditor.SessionState.GetString("OSM.PlayEntry.Record.v1", "");'
    [void](Save-ScenarioArtifact $context -Name 'play-entry.json' -Content $entry)
    $facts = Read-ScenarioEditor $context $session -Code @'
return "{\"unityVersion\":\"" + UnityEngine.Application.unityVersion + "\",\"codeOptimization\":\"" + UnityEditor.Compilation.CompilationPipeline.codeOptimization +
    "\",\"quality\":\"" + UnityEngine.QualitySettings.names[UnityEngine.QualitySettings.GetQualityLevel()] + "\",\"gameView\":\"" + UnityEditor.Handles.GetMainGameViewSize() +
    "\",\"graphicsDevice\":\"" + UnityEngine.SystemInfo.graphicsDeviceType + "\"}";
'@
    [void](Save-ScenarioArtifact $context -Name 'editor-facts.json' -Content $facts)
    $cells = Read-ScenarioEditor $context $session -Code @'
var initializer = System.Linq.Enumerable.First(System.Linq.Enumerable.Select(System.AppDomain.CurrentDomain.GetAssemblies(),
    a => a.GetType("SampleGame.DependOnAll.AppInitializer")), t => t != null);
var director = initializer.GetProperty("CurrentSceneDirector", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
var map = (OneStarMaker.Runtime.SceneSystem.SceneResourceMap)director.GetType().GetField("_sceneResourceMap",
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(director);
var rows = new System.Collections.Generic.List<string>();
foreach (var resource in map.SceneResources)
    if (resource != null && resource.StreamByDistance)
        rows.Add("{\"identity\":\"" + resource.Identity + "\",\"x\":" + resource.Volume.center.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) +
            ",\"z\":" + resource.Volume.center.z.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "}");
return "[" + string.Join(",", rows) + "]";
'@
    $plan = $entry | ConvertFrom-Json
    [void](Save-ScenarioArtifact $context -Name 'cell-centers.json' -Content (ConvertTo-Json -Depth 4 @{
        contentSet = $plan.policy.runPurpose; revision = $plan.record.revision; cells = @($cells | ConvertFrom-Json) }))
    if ($plan.policy.route -cne 'Built' -or $plan.policy.runPurpose -cne $EditorContentSet -or !$plan.record.revision -or $plan.record.overlayRegistered) {
        throw 'Play did not adopt the installed Built content.'
    }
    return @{ set = $plan.policy.runPurpose; revision = $plan.record.revision; digest = $plan.record.candidateDigest }
}

function Invoke-ReferenceFlight($context, $run) {
    if ($context.DryRun) { return }
    if (@(Get-OtherUnityProcess (Get-UnityProcessSnapshot) 0).Count) { throw 'Another Unity process is running.' }
    if (Get-NetTCPConnection -State Listen -LocalPort 5011, 5012 -ErrorAction SilentlyContinue) { throw 'DebugStudio is already using one of the required ports.' }
    $player = if ($run.place -ceq 'Player') { Get-PlayerFacts ([IO.Path]::GetFullPath($PlayerDirectory)) $Group.StartsWith('W') }
    $values = Get-FlightEnvironment $run
    Save-FlightConditions $context $run $values $player

    $studio = Join-Path $context.CheckoutRoot 'tools/DebugStudio'
    $build = Invoke-ScenarioCommand $context -Executable (Get-Command dotnet).Source -Arguments @('build', (Join-Path $studio 'DebugStudio.sln'), '-c', 'Release') -TimeoutMs 600000
    if (!$build.Signaled -or $build.ExitCode -ne 0) { throw 'DebugStudio Release build failed.' }
    $hostExe = Join-Path $studio 'src/DebugStudio.App/bin/Release/net8.0-windows/DebugStudio.App.exe'
    $cli = Join-Path $studio 'src/DebugStudio.Cli/bin/Release/net8.0/debugstudio-cli.exe'
    $telemetry = Join-Path $env:LOCALAPPDATA 'DebugStudio/telemetry'
    $logs = Join-Path $env:LOCALAPPDATA 'DebugStudio/logs'
    $telemetryOffsets = Get-StatsOffsets $telemetry
    $logOffsets = Get-StatsOffsets $logs

    $outcome = [ordered]@{ run = $run.name; startedUtc = [DateTime]::UtcNow.ToString('o'); flight = $null; content = $(if ($null -ne $player) { $player.content }); applicationExit = $null; errors = @() }
    $errors = [Collections.Generic.List[object]]::new()
    $editor = $null
    $savedSettings = $null
    $application = $null
    # Player の log は run ごとに分ける。側の行と [KernelWiring] の Error はここだけに出るので、失敗した run でも残す。
    $playerLog = Join-Path ([IO.Path]::GetTempPath()) ('osm-flight-player-' + [guid]::NewGuid().ToString('N') + '.log')
    $helper = Start-ScenarioHelper $context -Executable $hostExe -Arguments @('--listen') -WorkingDirectory (Split-Path $hostExe) -TimeoutMs 10000
    $studioProcess = Get-Process -Id $helper.Pid
    $null = $studioProcess.Handle
    try {
        Wait-StatsListeners $context $helper.Pid -HelperAlive { !$studioProcess.HasExited }
        if ($null -ne $player) {
            $started = Invoke-WithFlightEnvironment $values {
                Start-ScenarioHelper $context -Executable $player.executable -WorkingDirectory (Split-Path $player.executable) -TimeoutMs 30000 -KillOnTimeout `
                    -Arguments @('-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720', '-logFile', $playerLog)
            }
            $application = Get-Process -Id $started.Pid
            $ownUnity = 0
        } else {
            $editor = Invoke-WithFlightEnvironment $values { Start-ScenarioEditor $context }
            $application = Get-Process -Id $editor.Pid
            $ownUnity = $editor.Pid
            $savedSettings = Read-ScenarioEditor $context $editor -Code @'
return (UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.RunPurpose") ?? "") + "|" +
    (UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.Route") ?? "");
'@
            Start-FlightEditor $context $editor
        }
        $null = $application.Handle
        $outcome.flight = Wait-FlightEnd $logs $logOffsets $run ([DateTime]::UtcNow + $flightLimit) `
            -OtherUnity { Get-OtherUnityProcess (Get-UnityProcessSnapshot) $ownUnity } -Alive { !$application.HasExited }
        [void](Invoke-StatsCli $context $cli 'runtime-diagnostics' @('send', '--command', 'debugsocket.runtime-diagnostics'))
        if ($editor) { $outcome.content = Save-EditorFacts $context $editor }
    } catch { $errors.Add($_) }

    # 失敗した run でも、起動した物を閉じ、残った記録を集める。
    try {
        if ($editor) {
            if ($null -ne $savedSettings) {
                $purpose, $route = ($savedSettings -split '\|', 2) | ForEach-Object { ConvertTo-Json -InputObject $_ -Compress }
                [void](Send-ScenarioEditor $context $editor -Code @"
UnityEditor.EditorUserSettings.SetConfigValue("OSM.PlayEntry.RunPurpose", $purpose);
UnityEditor.EditorUserSettings.SetConfigValue("OSM.PlayEntry.Route", $route);
return "restored";
"@)
            }
            $exit = Stop-ScenarioEditor $context $editor
            $outcome.applicationExit = $exit.ExitCode
            if (!$exit.Signaled -or $exit.Forced -or $exit.ExitCode -ne 0) { throw 'Editor exit was not confirmed.' }
        } elseif ($application) {
            $application.Refresh()
            if (!$application.HasExited) { [void]$application.CloseMainWindow() }
            if (!$application.WaitForExit(30000)) { throw 'The Player did not exit after the window was asked to close.' }
            $outcome.applicationExit = $application.ExitCode
            if ($application.ExitCode -ne 0) { throw "The Player exited with $($application.ExitCode)." }
        }
    } catch { $errors.Add($_) }
    try {
        if ($null -ne $player) {
            if (![IO.File]::Exists($playerLog)) { throw 'The Player wrote no log.' }
            [void](Save-ScenarioArtifact $context -Name 'player.log' -Path $playerLog)
        }
    } catch { $errors.Add($_) }
    Close-StatsHelper $context $studioProcess
    try {
        # 保存は DebugStudio が書き終えて閉じた後にだけ読む。
        if (!$studioProcess.WaitForExit(10000) -or $studioProcess.ExitCode -ne 0) { throw 'DebugStudio did not flush and exit normally.' }
    } catch { $errors.Add($_) }
    try {
        $outcome['telemetry'] = @(Save-StatsRollingTail $context $telemetry 'telemetry' $telemetryOffsets)
        $outcome['logs'] = @(Save-StatsRollingTail $context $logs 'logs' $logOffsets)
        if (!$outcome['telemetry'].Count -or !$outcome['logs'].Count) { throw 'No appended telemetry or logs were captured.' }
    } catch { $errors.Add($_) }
    $outcome.errors = @($errors | ForEach-Object { [string]$_ })
    $outcome['endedUtc'] = [DateTime]::UtcNow.ToString('o')
    [void](Save-ScenarioArtifact $context -Name 'outcome.json' -Content (ConvertTo-Json -Depth 6 $outcome))
    if ($errors.Count) { throw $errors[0] }
}

if ($Group -cin 'P', 'WP', 'K' -and !$DryRun) {
    if (!$PlayerDirectory -or !$CellCenters) { throw "Group $Group needs -PlayerDirectory and -CellCenters." }
    [void](Get-PlayerFacts ([IO.Path]::GetFullPath($PlayerDirectory)) $Group.StartsWith('W'))
    $CellCenters = [IO.Path]::GetFullPath($CellCenters)
    if (![IO.File]::Exists($CellCenters)) { throw "The cell centers file does not exist: $CellCenters" }
}
$runs = @{}
$scenario = New-Scenario -Name 'reference-flight' -Checkout 'E'
foreach ($run in Get-FlightPlan $Group) {
    $runs[$run.name] = $run
    Add-ScenarioCase $scenario -Name $run.name -Checkout 'E' -Body { param($context) Invoke-ReferenceFlight $context $runs[$context.Case] }
}
$result = Invoke-Scenario $scenario -RunId $RunId -Commit $Commit -Only @($Only -split ',' | ForEach-Object Trim | Where-Object { $_ }) -DryRun:$DryRun
if ($result.RunRoot) { Write-Host "[reference-flight] $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
