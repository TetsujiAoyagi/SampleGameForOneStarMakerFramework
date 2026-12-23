Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$driver = Join-Path $PSScriptRoot '../s94a-streaming-stats.ps1'
$errors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($driver, [ref]$null, [ref]$errors)
if ($errors.Count) { throw ($errors -join "`n") }
foreach ($name in 'Assert-FrameCaptureReport', 'Get-StatsOffsets', 'Wait-FrameCaptureTarget') {
    $definition = $ast.Find({
        param($node)
        $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq $name
    }, $true)
    . ([scriptblock]::Create($definition.Extent.Text))
}

Assert-FrameCaptureReport '{"status":"complete","comparison":{"status":"comparable","loadStartFrame":100,"loadEndFrame":101}}'
Write-Host 'PASS complete comparable capture'

$cases = @(
    @{ Json = '{"status":"incomplete","comparison":{"status":"comparable"}}'; Message = '*status=incomplete, comparison=comparable*' }
    @{ Json = '{"status":"unknown"}'; Message = '*status=unknown, comparison=*' }
    @{ Json = '{"status":"complete","comparison":{"status":"no-before"}}'; Message = '*status=complete, comparison=no-before*' }
    @{ Json = '{"status":"complete","comparison":{"status":"no-after"}}'; Message = '*status=complete, comparison=no-after*' }
    @{ Json = '{"status":"complete","comparison":{"status":"unknown"}}'; Message = '*status=complete, comparison=unknown*' }
    @{ Json = '{"status":"complete","comparison":{"status":"comparable","loadStartFrame":100,"loadEndFrame":100}}'; Message = '*start=100, end=100*' }
)
foreach ($case in $cases) {
    $message = $null
    try { Assert-FrameCaptureReport $case.Json }
    catch { $message = $_.Exception.Message }
    if ($message -cnotlike $case.Message) { throw "Expected rejection ($($case.Message)). Actual: $message" }
    Write-Host "PASS rejected $($case.Json)"
}

# Wait-FrameCaptureTarget: temporary files and an injected clock. No Unity and no real waiting.
$target = 'Spring_Cell_0_3'
$launch = [DateTime]::new(2026, 1, 2, 3, 4, 5, [DateTimeKind]::Utc)
$script:saved = @{}
function Save-ScenarioArtifact($context, $Name, $Content) { $script:saved[$Name] = $Content; return $Name }

function New-WaitingRow([int]$Seconds = 10, [hashtable]$Change = @{}) {
    $row = [ordered]@{
        Timestamp = $launch.AddSeconds($Seconds).ToString('o'); LogLevel = 'Information'
        Category = 'OneStarMaker.Debug.ProfilerTelemetryEmitter'
        Message = "Frame interval capture waiting for SceneLoad/Completed for $target."; Scene = $target
    }
    foreach ($key in $Change.Keys) { $row[$key] = $Change[$key] }
    return (ConvertTo-Json -Compress $row) + "`n"
}

# Before is written before the offsets are taken. Each After entry is one write, made before one poll.
function Test-Waiting([string]$Name, [string]$Before = '', [object[]]$After = @(), [string]$LogName = 'a_001.log', [string]$Rejected = '', [switch]$Truncate) {
    $directory = Join-Path ([IO.Path]::GetTempPath()) ('osm-s94c-' + [guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($directory)
    try {
        if ($Before) { [IO.File]::WriteAllText((Join-Path $directory 'a_001.log'), $Before) }
        $offsets = Get-StatsOffsets $directory '*.log'
        if ($Truncate) { [IO.File]::WriteAllText((Join-Path $directory 'a_001.log'), '') }
        $script:saved = @{}; $script:clock = $launch.AddSeconds(20); $script:step = 0
        $write = {
            if ($script:step -lt $After.Count) { [IO.File]::AppendAllText((Join-Path $directory $LogName), $After[$script:step]) }
            $script:step++
        }
        & $write
        $message = ''
        try {
            Wait-FrameCaptureTarget @{} $directory $offsets $launch $target $launch.AddSeconds(23) -Now { $script:clock } -Pause {
                $script:clock = $script:clock.AddMilliseconds(500)
                & $write
            }
        } catch { $message = $_.Exception.Message }
        if ($Rejected) {
            if ($message -cnotlike $Rejected -or $script:saved.Count) { throw "$Name should be rejected ($Rejected). Actual: $message" }
        } else {
            if ($message) { throw "$Name should be accepted. Actual: $message" }
            $evidence = $script:saved['frame-capture-waiting.json'] | ConvertFrom-Json
            # A sandbox can resolve the temporary directory to another path. The directory is unique, so compare the file name.
            if ([IO.Path]::GetFileName($evidence.source) -cne $LogName -or $evidence.row -cne ($After -join '').Trim()) {
                throw "$Name saved the wrong row: $($evidence.source) $($evidence.row)"
            }
        }
        Write-Host "PASS waiting: $Name"
    } finally {
        foreach ($created in 'a_001.log', 'a_002.log') { [IO.File]::Delete((Join-Path $directory $created)) }
        [IO.Directory]::Delete($directory)
    }
}

$fresh = New-WaitingRow
$old = New-WaitingRow -Seconds -60
$timeout = '*was not confirmed in the appended game log*'
Test-Waiting 'appended row' -Before $old -After $fresh
Test-Waiting 'new rolling file' -Before $old -After $fresh -LogName 'a_002.log'
Test-Waiting 'row flushed in two parts' -After $fresh.Substring(0, $fresh.Length - 5), $fresh.Substring($fresh.Length - 5)
Test-Waiting 'row flushed after several polls' -After '', '', $fresh
Test-Waiting 'no row' -Rejected $timeout
Test-Waiting 'row before the offset, even with a fresh timestamp' -Before $fresh -Rejected $timeout
Test-Waiting 'old row in a new file' -After $old -LogName 'a_002.log' -Rejected $timeout
Test-Waiting 'timestamp without a zone' -After (New-WaitingRow -Change @{ Timestamp = '2026-01-02T03:04:15' }) -Rejected $timeout
Test-Waiting 'other category' -After (New-WaitingRow -Change @{ Category = 'Telemetry' }) -Rejected $timeout
Test-Waiting 'other structured scene' -After (New-WaitingRow -Change @{ Scene = 'Spring_Cell_0_30' }) -Rejected $timeout
Test-Waiting 'message with extra text' -After (New-WaitingRow -Change @{ Message = "x Frame interval capture waiting for SceneLoad/Completed for $target." }) -Rejected $timeout
Test-Waiting 'truncated file' -Before $old -Truncate -Rejected 'Rolling file was truncated*'
