Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$driver = Join-Path $PSScriptRoot '../s94a-streaming-stats.ps1'
$capture = Join-Path $PSScriptRoot '../DebugStudioCapture.psm1'
$errors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($driver, [ref]$null, [ref]$errors)
if ($errors.Count) { throw ($errors -join "`n") }
$captureAst = [Management.Automation.Language.Parser]::ParseFile($capture, [ref]$null, [ref]$errors)
if ($errors.Count) { throw ($errors -join "`n") }
foreach ($name in 'Assert-FrameCaptureReport', 'Get-StatsOffsets', 'Wait-FrameCaptureTarget') {
    $definition = $(if ($name -ceq 'Get-StatsOffsets') { $captureAst } else { $ast }).Find({
        param($node)
        $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq $name
    }, $true)
    . ([scriptblock]::Create($definition.Extent.Text))
}

# Assert-FrameCaptureReport: a valid report for a load that starts and completes in frame 1479 of the range 1000..1599.
# A $null change removes the field, as the CLI does for a missing value.
function New-CaptureReport([hashtable]$Change = @{}, [hashtable]$Comparison = @{}, [int]$SkipFrame = -1) {
    $report = @{
        sessionId = 'session-a'; captureId = -8123456789012345678; status = 'complete'; targetIdentity = 'Cell_A'
        firstFrame = 1000; lastFrame = 1599; expectedSlots = 600; acquisitionMissingSlots = 0; savedMissingSlots = 0
        comparison = @{ status = 'comparable'; before = 479; overlapping = 2; after = 119; loadStartFrame = 1479; loadEndFrame = 1479 }
        samples = @(1000..1599 | Where-Object { $_ -ne $SkipFrame } | ForEach-Object { @{ frame = $_; intervalMicroseconds = 16000 } })
    }
    foreach ($key in $Comparison.Keys) {
        if ($null -eq $Comparison[$key]) { $report.comparison.Remove($key) } else { $report.comparison[$key] = $Comparison[$key] }
    }
    foreach ($key in $Change.Keys) {
        if ($null -eq $Change[$key]) { $report.Remove($key) } else { $report[$key] = $Change[$key] }
    }
    return ConvertTo-Json -Depth 5 -Compress $report
}

function Test-Report([string]$Name, [string]$Json, [string]$Rejected = '') {
    $message = ''
    try { Assert-FrameCaptureReport $Json 'session-a' 'Cell_A' '-8123456789012345678' }
    catch { $message = $_.Exception.Message }
    if ($Rejected) {
        if ($message -cnotlike $Rejected) { throw "$Name should be rejected ($Rejected). Actual: $message" }
    } elseif ($message) { throw "$Name should be accepted. Actual: $message" }
    Write-Host "PASS report: $Name"
}

$order = '*load frames in order*'
$otherRun = '*is for another run*'
$slots = '*slots are not complete*'
$counts = '*counts disagree*'
Test-Report 'load within one frame' (New-CaptureReport)
Test-Report 'load across two frames' (New-CaptureReport -Comparison @{ loadStartFrame = 1478; before = 478; overlapping = 3 })
Test-Report 'load across many frames' (New-CaptureReport -Comparison @{ loadStartFrame = 1300; before = 300; overlapping = 181 })
Test-Report 'start after end' (New-CaptureReport -Comparison @{ loadStartFrame = 1480 }) '*start=1480, end=1479*'
Test-Report 'missing start' (New-CaptureReport -Comparison @{ loadStartFrame = $null }) $order
Test-Report 'missing end' (New-CaptureReport -Comparison @{ loadEndFrame = $null }) $order
Test-Report 'missing start and end' (New-CaptureReport -Comparison @{ loadStartFrame = $null; loadEndFrame = $null }) $order
Test-Report 'start that is not a number' (New-CaptureReport -Comparison @{ loadStartFrame = '1479' }) $order
foreach ($status in 'incomplete', 'invalid', 'unknown') {
    Test-Report "status $status" (New-CaptureReport -Change @{ status = $status }) "*status=$status, comparison=comparable*"
}
foreach ($status in 'no-before', 'no-after', 'no-before-or-after', 'unknown') {
    Test-Report "comparison $status" (New-CaptureReport -Comparison @{ status = $status }) "*status=complete, comparison=$status)*"
}
Test-Report 'no comparison' (New-CaptureReport -Change @{ comparison = $null }) '*status=complete, comparison=)*'
Test-Report 'not an object' '[]' '*did not return a report object*'
Test-Report 'other session' (New-CaptureReport -Change @{ sessionId = 'session-b' }) $otherRun
Test-Report 'other target' (New-CaptureReport -Change @{ targetIdentity = 'Cell_AB' }) $otherRun
Test-Report 'missing target' (New-CaptureReport -Change @{ targetIdentity = $null }) $otherRun
Test-Report 'other capture' (New-CaptureReport -Change @{ captureId = -8123456789012345677 }) $otherRun
Test-Report 'acquisition gap' (New-CaptureReport -Change @{ acquisitionMissingSlots = 1 }) $slots
Test-Report 'saved gap' (New-CaptureReport -Change @{ savedMissingSlots = 1 }) $slots
Test-Report 'missing gap count' (New-CaptureReport -Change @{ savedMissingSlots = $null }) $slots
Test-Report 'one sample short' (New-CaptureReport -SkipFrame 1200) $slots
Test-Report 'no samples' (New-CaptureReport -Change @{ samples = $null }) $slots
Test-Report 'wrong before count' (New-CaptureReport -Comparison @{ before = 480 }) $counts
Test-Report 'wrong overlapping count' (New-CaptureReport -Comparison @{ overlapping = 1 }) $counts
Test-Report 'wrong after count' (New-CaptureReport -Comparison @{ after = 120 }) $counts
Test-Report 'missing after count' (New-CaptureReport -Comparison @{ after = $null }) $counts
Test-Report 'nothing before the load' (New-CaptureReport -Comparison @{ loadStartFrame = 1000; before = 0; overlapping = 481 }) $counts

# The driver must hand over this run's identities, not only the report.
$call = $ast.Find({
    param($node)
    $node -is [Management.Automation.Language.CommandAst] -and $node.GetCommandName() -ceq 'Assert-FrameCaptureReport'
}, $true)
if ($call.Extent.Text -cne 'Assert-FrameCaptureReport $report $sessionId $captureTarget $captureId') {
    throw "Unexpected report check call: $($call.Extent.Text)"
}
Write-Host 'PASS report: driver call'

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
