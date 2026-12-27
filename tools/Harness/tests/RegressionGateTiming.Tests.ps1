Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$harness = Split-Path -Parent $PSScriptRoot
$measure = Join-Path $harness 'measure-regression-gate.ps1'
. $measure

function Assert($Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
function Test-Case([string]$Name, [scriptblock]$Body) {
    $script:executed++
    try { & $Body; Write-Output "PASS $Name" }
    catch { $script:failed.Add($Name); [Console]::Error.WriteLine("FAIL $Name $($_ | Out-String)") }
}

$temp = Join-Path ([IO.Path]::GetTempPath()) ('osm-regression-' + [guid]::NewGuid().ToString('N'))
$repo = Join-Path $temp 'repo with spaces'
$pwsh = (Get-Process -Id $PID).Path
$executed = 0
$failed = [Collections.Generic.List[string]]::new()
$fixture = {
    param([string]$OutputRoot, [string]$Platform, [string]$Filter='', [switch]$WithGraphics, [string]$UnityRoot, [string]$UnityExe, [int]$MaxMinutes)
    $ErrorActionPreference = 'Stop'
    function Json($value) { ConvertTo-Json -InputObject $value -Depth 12 -Compress }
    function Save($name, $value) { [IO.File]::WriteAllText((Join-Path $OutputRoot $name), (Json $value)) }
    $mode = Split-Path -Leaf $OutputRoot
    $watchExit = if ($mode -match '^exit([0-6])') { [int]$Matches[1] } else { 0 }
    $repo = $env:OSM_REGRESSION_FIXTURE_REPO
    [Console]::Out.WriteLine('watcher-started')
    [Console]::Error.WriteLine('watcher-stderr')
    if ($watchExit -eq 1 -or (Test-Path -LiteralPath (Join-Path $OutputRoot 'existing.txt'))) { exit 1 }
    $child = '4b4c1c5a-e6a6-410f-8e44-dea1ca978842'
    $directory = Join-Path $OutputRoot $child
    [void][IO.Directory]::CreateDirectory($directory)
    Save 'fixture-args.json' @{ outputRoot=$OutputRoot; platform=$Platform; filter=$Filter; graphics=[bool]$WithGraphics; unityRoot=$UnityRoot; unityExe=$UnityExe; maxMinutes=$MaxMinutes }
    $xml = @'
<test-run result="Passed" start-time="2026-12-01 09:00:57Z" end-time="2026-12-01 09:04:02Z" duration="180.25" total="4" passed="3" failed="0" skipped="1" inconclusive="0">
 <test-suite type="Assembly" name="Test.dll" fullname="Synthetic/Test.dll" duration="120">
  <test-suite type="TestFixture" fullname="Tests.Fixture(&quot;https://example.invalid/secret&quot;)" duration="110">
   <test-case fullname="Tests.Fixture.Same(&quot;https://example.invalid/secret&quot;)" methodname="Same" classname="Tests.Fixture" result="Passed" duration="45" />
   <test-case fullname="Tests.Fixture.Same(&quot;https://example.invalid/secret&quot;)" methodname="Same" classname="Tests.Fixture" result="Passed" duration="45" />
   <test-case fullname="Tests.Fixture.Beta" methodname="Beta" classname="Tests.Fixture" result="Passed" duration="45" />
   <test-case fullname="Tests.Fixture.Skip" methodname="Skip" classname="Tests.Fixture" result="Skipped" duration="999" />
  </test-suite>
 </test-suite>
</test-run>
'@
    if ($mode -eq 'xml-negative') { $xml = $xml.Replace('09:00:57Z','09:00:41Z').Replace('180.25','-2') }
    if ($mode -eq 'skip-swap') {
        $xml = $xml.Replace('methodname="Beta" classname="Tests.Fixture" result="Passed"','methodname="Beta" classname="Tests.Fixture" result="Skipped"').
            Replace('methodname="Skip" classname="Tests.Fixture" result="Skipped"','methodname="Skip" classname="Tests.Fixture" result="Passed"')
    }
    if ($mode -eq 'dtd') { $xml = '<!DOCTYPE test-run [<!ENTITY example "unsafe">]>' + $xml }
    [IO.File]::WriteAllText((Join-Path $directory 'results.xml'), $xml)
    [IO.File]::WriteAllText((Join-Path $directory 'unity.log'), 'fake regression raw log')
    $joined = @('results.xml','unity.log' | ForEach-Object { (Get-FileHash -LiteralPath (Join-Path $directory $_)).Hash }) -join '|'
    $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($joined))).ToLowerInvariant()
    $slot = [ordered]@{ schemaVersion=1; recordKind='unity-run-slot'; outcome='permitted'; waitedSeconds=20; maxRuns=1
        editorsSeen=@(); acquiredAt=$null; launchPermittedAt=$null; releasedAt=$null; releaseReason='unity-exited'; slotIndex=1
        self=@{ runnerPid=201; checkoutRoot=$repo; platform='EditMode'; filter=''; withGraphics=$true } }
    $slotObservation = [ordered]@{ outcome='permitted'; waitedSeconds=20; maxRuns=1; editorsSeen=0; acquiredAt=$null
        launchPermittedAt=$null; releasedAt=$null; releaseReason='unity-exited'; slotIndex=1 }
    Save "$child/run-slot.json" $slot
    if ($mode -eq 'slot-mismatch') { $slot.self.runnerPid = 202 }
    Save 'launcher.json' @{ state='exited'; runnerPid=201; runnerExitCode=$(if ($mode -eq 'preflight') { 1 } else { 0 }) }
    $step = [ordered]@{ schemaVersion=1; recordKind='unity-test-step'; invocationId=$child; name='unity-tests'; kind='test'; status='passed'; exitCode=0
        cwd=$repo; projectPath=(Join-Path $repo 'unity'); platform='EditMode'; filter=''; withGraphics=$true
        unity=@{ executableVersion='6000.6.9f1'; executablePath=(Join-Path $repo 'fake editor.exe') }
        durationMs=245000; timing=@{ processDurationMs=210000 }; logHash=$hash
        process=@{ exitCode=0; startedAt='2026-12-01T09:00:42Z'; endedAt='2026-12-01T09:04:12Z' } }
    if ($mode -eq 'preflight') { $step.kind='preflight'; $step.name='path-budget'; $step.status='failed'; $step.exitCode=1; $step.Remove('process'); $step.Remove('unity'); $step.Remove('timing') }
    if ($mode -eq 'different-head') { git -C $repo -c user.name=Offline -c user.email=offline@example.invalid commit --allow-empty -m changed | Out-Null }
    if ($mode -eq 'dirty') { [IO.File]::WriteAllText((Join-Path $repo 'untracked.txt'), 'untracked') }
    $forced = $mode -eq 'known-stall'
    $summary = [ordered]@{ watchExit=$watchExit; outputRoot=$OutputRoot; repoRoot=$repo; runDirectory=$directory; platform='EditMode'; filter=''
        launcherExited=$true; launcherExitCode=$step.exitCode; launcherState='exited'; runnerPid=$(if ($mode -ne 'unseen-pid') { 201 }); runnerExitCode=$step.exitCode
        stepPresent=($mode -notlike '*-late'); stepReadError=$null; stepStatus=$step.status; stepExitCode=$step.exitCode; xmlComplete=($mode -ne 'xml-pending')
        forcedStop=$forced; stopConfirmed=$forced; runnerExitedAfterStop=$forced; xmlCompletedAt=$(if ($forced) { '2026-12-01T09:04:03Z' })
        stallNote=$(if ($forced) { Join-Path $directory 'stall-note.json' }); unityAtStart=@(); slot=$slotObservation
        startedAt='2026-12-01T09:00:10Z'; endedAt='2026-12-01T09:04:20Z' }
    if ($forced) { Save "$child/stall-note.json" @{ kind='forced-stop-after-xml-complete'; state='stopped'; terminateReturn=0; parentRunnerPid=201
        xmlCompletedAt=$summary.xmlCompletedAt; runnerExitedAfterStop=$true } }
    if ($mode -ne 'step-missing' -and $mode -notlike '*-late') { Save "$child/step.json" $step }
    $marker = 'UNITY_TEST_RESULT ' + (Join-Path $directory 'step.json')
    $stdout = @('UNITY_RUN_SLOT ' + (Json $slot); $marker)
    if ($mode -eq 'duplicate') { $stdout += $marker }
    [IO.File]::WriteAllLines((Join-Path $OutputRoot 'runner-stdout.txt'), $stdout)
    if ($mode -eq 'hash-mismatch') { [IO.File]::AppendAllText((Join-Path $directory 'unity.log'), 'altered') }
    if ($mode -eq 'slot-missing') { [IO.File]::Delete((Join-Path $directory 'run-slot.json')) }
    if ($mode -match '^raw-denied|^both-denied') { [void][IO.Directory]::CreateDirectory((Join-Path $OutputRoot 'regression-start.json')) }
    Save 'watch-summary.json' $summary
    if ($mode -eq 'root-mismatch') { $summary.outputRoot = Join-Path $OutputRoot 'different' }
    [Console]::Out.WriteLine('WATCH_SUMMARY ' + (ConvertTo-Json -InputObject $summary -Depth 12 -Compress -EscapeHandling EscapeNonAscii))
    exit $watchExit
}

function Invoke-Fixture([string]$Name, [switch]$DenyPrivate, [switch]$Stall, [switch]$LeaveWorkerAlive, [switch]$RealWatcher) {
    $root = Join-Path $temp $Name
    $history = Join-Path $temp "profile-$Name"
    if ($Name -eq 'history-overlap') { $history = $root }
    if ($DenyPrivate) { [IO.File]::WriteAllText($history, 'history root blocked') }
    $info = [Diagnostics.ProcessStartInfo]::new($pwsh)
    $info.UseShellExecute = $false; $info.RedirectStandardOutput = $true; $info.RedirectStandardError = $true
    $info.Environment['OSM_REGRESSION_FIXTURE_REPO'] = $repo
    $info.Environment['OSM_REGRESSION_FIXTURE_HISTORY'] = $history
    $info.Environment['OSM_REGRESSION_FIXTURE_HARNESS'] = $harness
    $info.Environment['OSM_REGRESSION_FIXTURE_WORK'] = $temp
    $info.Environment['OSM_REGRESSION_FIXTURE_STALL'] = [string][bool]$Stall
    $info.Environment['OSM_REGRESSION_FIXTURE_LEAVE'] = [string][bool]$LeaveWorkerAlive
    $info.Environment['OSM_REGRESSION_FIXTURE_REAL'] = [string][bool]$RealWatcher
    foreach ($arg in @('-NoProfile','-File',(Join-Path $temp 'gate.ps1'),$root)) { $info.ArgumentList.Add($arg) }
    $process = [Diagnostics.Process]::Start($info)
    try {
        $out = $process.StandardOutput.ReadToEndAsync()
        $err = $process.StandardError.ReadToEndAsync()
        Assert ($process.WaitForExit(25000) -and $out.Wait(2000) -and $err.Wait(2000)) 'wrapper or its standard streams did not finish within the fixture budget'
        $lines = $out.Result -split '\r?\n'
        $metrics = @($lines | Where-Object { $_.StartsWith('REGRESSION_TIMING ') })
        Assert ($metrics.Count -eq 1) "missing timing notification stdout=$($out.Result) stderr=$($err.Result)"
        $notification = ConvertFrom-RegressionJson $metrics[0].Substring(18)
        $reportPath = Join-Path $root 'regression-timing.json'
        $report = if ([IO.File]::Exists($reportPath)) { ConvertFrom-RegressionJson ([IO.File]::ReadAllText($reportPath)) }
        return @{ Root=$root; History=$history; Exit=$process.ExitCode; Out=$out.Result; Err=$err.Result; Notification=$notification; Report=$report }
    } finally { $process.Dispose() }
}

try {
    [void][IO.Directory]::CreateDirectory((Join-Path $repo 'unity/Library'))
    [IO.File]::WriteAllText((Join-Path $repo '.gitignore'), 'unity/Library/')
    git -C $repo init --quiet
    git -C $repo add .gitignore
    git -C $repo -c user.name=Offline -c user.email=offline@example.invalid commit --quiet -m fixture
    Assert ($LASTEXITCODE -eq 0) 'could not prepare fixture checkout'
    [IO.File]::WriteAllText((Join-Path $temp 'watcher.ps1'), $fixture.ToString())
    [IO.File]::WriteAllText((Join-Path $temp 'watch-real.ps1'), @'
param($OutputRoot, $Platform, [switch]$WithGraphics)
$harness = $env:OSM_REGRESSION_FIXTURE_HARNESS
& (Join-Path $harness 'watch-unity-run.ps1') -OutputRoot $OutputRoot -Platform $Platform -WithGraphics:$WithGraphics `
    -RepoRoot $env:OSM_REGRESSION_FIXTURE_REPO -RunnerScript (Join-Path $PSScriptRoot 'runner.ps1') -PollSeconds 1
exit $LASTEXITCODE
'@)
    [IO.File]::WriteAllText((Join-Path $temp 'runner.ps1'), @'
param($OutputRoot, $Platform, [switch]$WithGraphics)
$child = [guid]::NewGuid().ToString()
$directory = Join-Path $OutputRoot $child
[void][IO.Directory]::CreateDirectory($directory)
$step = @{ schemaVersion=1; recordKind='unity-test-step'; invocationId=$child; name='path-budget'; kind='preflight'; durationMs=10
    cwd=$env:OSM_REGRESSION_FIXTURE_REPO; projectPath=(Join-Path $env:OSM_REGRESSION_FIXTURE_REPO 'unity'); platform=$Platform; filter=''; status='failed'; exitCode=1 }
$path = Join-Path $directory 'step.json'
[IO.File]::WriteAllText($path, (ConvertTo-Json -InputObject $step -Compress))
[Console]::Out.WriteLine("UNITY_TEST_RESULT $path")
exit 1
'@)
    [IO.File]::WriteAllText((Join-Path $temp 'gate.ps1'), ({
param($Root)
$fixtureRoot = $env:OSM_REGRESSION_FIXTURE_WORK
$harness = $env:OSM_REGRESSION_FIXTURE_HARNESS
. (Join-Path $harness 'run-regression-gate.ps1') -OutputRoot $Root
function Quote([string]$Value) { "'" + $Value.Replace("'", "''") + "'" }
$command = {
    param($pipe)
    $hook = if ($env:OSM_REGRESSION_FIXTURE_STALL -eq 'True') {
        @'
 -BeforeAnalysis {
    $info = [Diagnostics.ProcessStartInfo]::new((Get-Process -Id $PID).Path)
    foreach ($arg in '-NoProfile','-Command','[void][Threading.ManualResetEvent]::new($false).WaitOne(25000)') { $info.ArgumentList.Add($arg) }
    $child = [Diagnostics.Process]::Start($info)
    [IO.File]::WriteAllText((Join-Path $env:OSM_REGRESSION_FIXTURE_WORK 'stall-child'), "$($child.Id):$($child.StartTime.ToUniversalTime().Ticks)")
    $child.WaitForExit()
 }
'@
    } elseif ((Split-Path -Leaf $Root) -eq 'before-timeout') {
        ' -BeforePrivateStart { [void][Threading.ManualResetEvent]::new($false).WaitOne(20000) }'
    } else { '' }
    ". $(Quote (Join-Path $harness 'measure-regression-gate.ps1')); Invoke-RegressionTimingWorker '$pipe' $(Quote $env:OSM_REGRESSION_FIXTURE_HISTORY)$hook"
}
$afterMs = if ($env:OSM_REGRESSION_FIXTURE_STALL -eq 'True') { 6500 } else { 15000 }
$stop = if ($env:OSM_REGRESSION_FIXTURE_LEAVE -eq 'True') { { param($p) [IO.File]::WriteAllText((Join-Path $fixtureRoot 'stop-requested'), "$($p.Id):$($p.StartTime.ToUniversalTime().Ticks)") } }
    else { { param($p) $p.Kill($true) } }
$watcher = 'watcher.ps1'
$options = @{ UnityRoot='Fixture root with spaces'; UnityExe='Fixture editor.exe'; MaxMinutes=17 }
if ($env:OSM_REGRESSION_FIXTURE_REAL -eq 'True') { $watcher = 'watch-real.ps1'; $options = @{} }
exit (Invoke-RegressionGate $Root $options $env:OSM_REGRESSION_FIXTURE_REPO (Join-Path $fixtureRoot $watcher) $command -AfterLimitMs $afterMs -RequestStop $stop)
    }).ToString())

    Test-Case 'standard argv, streams, timing, redaction and exact history bytes' {
        $run = Invoke-Fixture 'normal'
        Assert ($run.Exit -eq 0 -and $run.Notification.status -eq 'measured') "normal run $($run.Out) $($run.Err)"
        $argsRecord = ConvertFrom-RegressionJson ([IO.File]::ReadAllText((Join-Path $run.Root 'fixture-args.json')))
        Assert ($argsRecord.outputRoot -ceq $run.Root -and $argsRecord.platform -ceq 'EditMode' -and $argsRecord.graphics -and $argsRecord.filter -ceq '' -and
            $argsRecord.unityRoot -ceq 'Fixture root with spaces' -and $argsRecord.unityExe -ceq 'Fixture editor.exe' -and $argsRecord.maxMinutes -eq 17) 'watcher argv changed'
        Assert (([regex]::Matches($run.Out,'watcher-started')).Count -eq 1 -and $run.Err.Trim() -ceq 'watcher-stderr' -and $run.Out -notmatch 'watcher-stderr' -and
            $run.Out -match '(?s)WATCH_SUMMARY .*REGRESSION_WATCH_EXIT 0\s+REGRESSION_TIMING ') 'stream or notification ordering changed'
        $report = $run.Report
        $secs = $report.seconds
        Assert ($secs.watcher -eq 250 -and $secs.runner -eq 245 -and $secs.slotWait -eq 20 -and $secs.unityProcess -eq 210 -and
            $secs.processToXmlStart -eq 15 -and $secs.xmlRoot -eq 180.25 -and $secs.xmlEndToProcessExit -eq 10 -and
            $secs.processExitToWatcherEnd -eq 8 -and $secs.outsideXmlDurationDifference -eq 29.75) "incorrect time boundaries $(ConvertTo-RegressionJson $secs)"
        Assert ($report.assemblies[0].wallSeconds -eq 120 -and $report.assemblies[0].executedLeafSeconds -eq 135 -and
            $report.fixtures[0].timedLeafCount -eq 3 -and $report.longestLeaves[0].method -ceq 'Beta' -and
            $report.longestLeaves[1].occurrence -eq 1 -and $report.longestLeaves[2].occurrence -eq 2 -and $report.counts.skipped -eq 1) 'leaf/fixture accounting changed'
        $path = Join-Path $run.Root 'regression-timing.json'
        Assert ($report.comparison.eligibleInOriginHistory -and (Get-RegressionSha $path) -ceq (Get-RegressionSha (Join-Path $run.History "$($report.attemptId).json"))) 'history mismatch'
        Assert (([IO.File]::ReadAllText($path)) -notmatch 'https:|secret|fake regression raw log|[A-Za-z]:\\') 'private text escaped the raw evidence'
        $script:normal = $run
    }

    Test-Case 'unseen runner PID, known stall and confirmed watcher exit 2' {
        foreach ($name in 'unseen-pid','known-stall','exit2-confirmed') {
            $run = Invoke-Fixture $name
            Assert ($run.Notification.status -eq 'measured' -and $run.Report.seconds.xmlRoot -eq 180.25) "did not finalize $name $($run.Out)"
            if ($name -eq 'unseen-pid') { Assert $run.Report.comparison.eligibleInOriginHistory 'launcher PID fallback failed' }
            else { Assert (-not $run.Report.comparison.eligibleInOriginHistory) 'abnormal closure entered comparison' }
            if ($name -eq 'known-stall') { Assert ($run.Report.exitClass -eq 'known-stall') 'missing known-stall classification' }
            if ($name -eq 'exit2-confirmed') { Assert ($run.Exit -eq 2) 'changed actual exit 2' }
        }
    }

    Test-Case 'nonempty root, launch failure, and pending cannot promote a passed step' {
        $existing = Join-Path $temp 'existing'
        [void][IO.Directory]::CreateDirectory($existing)
        [IO.File]::WriteAllText((Join-Path $existing 'existing.txt'),'other run')
        foreach ($name in 'existing','exit1-launch','exit2-late','exit3-late','exit4-late','exit5-late','exit6-late') {
            $run = Invoke-Fixture $name
            Assert ($null -eq $run.Report -and -not $run.Notification.rawObservationsSaved) "wrote raw for $name"
            if ($name -in 'existing','exit1-launch') { Assert ($run.Exit -eq 1 -and $run.Notification.status -eq 'incomplete') 'launch failure was not transparent' }
            else { Assert ($run.Exit -eq [int]$name.Substring(4,1) -and $run.Notification.status -eq 'pending') 'unconfirmed run was promoted' }
            if ($name -eq 'existing') { Assert (-not (Test-Path -LiteralPath $run.History)) 'nonempty root created private records' }
            if ($name -match '^exit[2-6]') {
                $relative = '4b4c1c5a-e6a6-410f-8e44-dea1ca978842/step.json'
                [IO.File]::Copy((Join-Path $script:normal.Root $relative), (Join-Path $run.Root $relative))
                $rejected = $false
                try { Invoke-RegressionReanalysis $run.Root $true $run.Notification.attemptId $run.History | Out-Null } catch { $rejected = $true }
                Assert $rejected 'pending was promoted by recovery'
            }
        }
    }

    Test-Case 'mixed source rejection and observed missing or invalid values' {
        foreach ($name in 'duplicate','root-mismatch','step-missing','slot-missing','slot-mismatch','hash-mismatch','xml-pending','dtd','xml-negative','dirty','different-head','preflight','skip-swap') {
            $run = Invoke-Fixture $name
            if ($name -in 'duplicate','root-mismatch','step-missing') {
                Assert ($run.Notification.status -eq 'pending' -and $null -eq $run.Report) "mixed run accepted $name $($run.Out) $($run.Err)"
                continue
            }
            Assert ($run.Notification.status -eq 'measured') "diagnostic not saved $name $($run.Out)"
            if ($name -eq 'skip-swap') {
                Assert ($run.Report.conditions.testSetSha256 -ceq $script:normal.Report.conditions.testSetSha256 -and
                    $run.Report.conditions.leafResultsSha256 -cne $script:normal.Report.conditions.leafResultsSha256) 'skip substitution did not change result fingerprint'
            } else { Assert (-not $run.Report.comparison.eligibleInOriginHistory) "mixed or incomplete candidate $name" }
            if ($name -match '^slot-') { Assert ($null -eq $run.Report.seconds.slotWait) 'missing slot was counted' }
            if ($name -in 'hash-mismatch','xml-pending','dtd') { Assert ($null -eq $run.Report.seconds.xmlRoot) 'unconfirmed XML was analyzed' }
            if ($name -eq 'xml-negative') { Assert ($null -eq $run.Report.seconds.xmlRoot -and $null -eq $run.Report.seconds.processToXmlStart) 'negative time was accepted' }
            if ($name -eq 'preflight') { Assert ($run.Report.exitClass -eq 'preflight' -and $null -eq $run.Report.seconds.unityProcess) 'preflight treated as Unity run' }
            if ($name -eq 'dirty') { [IO.File]::Delete((Join-Path $repo 'untracked.txt')) }
        }
    }

    Test-Case 'independent raw and private writes, local-only idempotent recovery, read-only fetch' {
        $privateDenied = Invoke-Fixture 'private-denied' -DenyPrivate
        Assert ($privateDenied.Notification.rawReportSaved -eq $true -and $privateDenied.Notification.historySaved -eq $false) 'private denial discarded raw'
        $both = Invoke-Fixture 'both-denied' -DenyPrivate
        Assert ($both.Notification.status -eq 'save-failed' -and -not $both.Notification.privateObservationsSaved) 'dual denial reported success'
        $overlap = Invoke-Fixture 'history-overlap'
        Assert ($overlap.Exit -eq 0 -and $overlap.Notification.rawReportSaved -and -not $overlap.Notification.historySaved -and
            -not (Test-Path -LiteralPath (Join-Path $overlap.Root 'pending'))) 'private observations overlapped the empty watcher root'
        $raw = Invoke-Fixture 'raw-denied'
        Assert ($raw.Notification.privateObservationsSaved -and -not $raw.Notification.historySaved) 'raw denial did not preserve recovery observations'
        $copy = Join-Path $temp 'copied root'
        Copy-Item -LiteralPath $privateDenied.Root -Destination $copy -Recurse
        $other = Join-Path $temp 'other-profile'
        [void][IO.Directory]::CreateDirectory($other)
        $before = @(Get-ChildItem -LiteralPath $copy -File -Recurse | Get-FileHash).Hash -join ','
        $read = & $pwsh -NoProfile -File $measure -OutputRoot $copy
        Assert ($LASTEXITCODE -eq 0) "read-only CLI failed for fetched relative layout $read"
        Assert ((Invoke-RegressionReanalysis $copy $false ([guid]::Empty) $other) -ceq $read) 'alternate profile changed read-only result'
        Assert ($read -ceq [IO.File]::ReadAllText((Join-Path $privateDenied.Root 'regression-timing.json')).TrimEnd("`n")) 'copy reanalysis was not reproducible'
        Assert ($before -ceq (@(Get-ChildItem -LiteralPath $copy -File -Recurse | Get-FileHash).Hash -join ',') -and
            @(Get-ChildItem -LiteralPath $other -Force).Count -eq 0) 'read-only reanalysis modified a root'
        $rejected = $false
        try { Invoke-RegressionReanalysis $copy $true $raw.Notification.attemptId $raw.History | Out-Null } catch { $rejected = $true }
        Assert $rejected 'recovery wrote history for different root'
        [IO.Directory]::Delete((Join-Path $raw.Root 'regression-start.json'))
        $log = Join-Path $raw.Root '4b4c1c5a-e6a6-410f-8e44-dea1ca978842/unity.log'
        $originalLog = [IO.File]::ReadAllBytes($log)
        [IO.File]::AppendAllText($log, 'changed after return')
        $rejected = $false
        try { Invoke-RegressionReanalysis $raw.Root $true $raw.Notification.attemptId $raw.History | Out-Null } catch { $rejected = $true }
        Assert ($rejected -and -not (Test-Path -LiteralPath (Join-Path $raw.Root 'regression-start.json'))) 'recovery accepted changed raw'
        [IO.File]::WriteAllBytes($log, $originalLog)
        $first = Invoke-RegressionReanalysis $raw.Root $true $raw.Notification.attemptId $raw.History
        $second = Invoke-RegressionReanalysis $raw.Root $true $raw.Notification.attemptId $raw.History
        Assert ($first -ceq $second -and [IO.File]::Exists((Join-Path $raw.History "$($raw.Notification.attemptId).json"))) 'local recovery was not idempotent'
    }

    Test-Case 'timed worker after prior observation persistence and detached stream EOF' {
        $run = Invoke-Fixture 'timeout' -Stall -LeaveWorkerAlive
        Assert ($run.Exit -eq 0 -and $run.Notification.status -eq 'timeout' -and $run.Notification.rawObservationsSaved -and
            $null -eq $run.Notification.historySaved -and [IO.File]::Exists((Join-Path $temp 'stop-requested'))) "timed worker changed exit or lost persisted raw $($run.Out)"
        $childId = ([IO.File]::ReadAllText((Join-Path $temp 'stall-child')) -split ':')[0]
        Assert ($null -ne (Get-Process -Id ([int]$childId) -ErrorAction SilentlyContinue)) 'fixture child did not outlive wrapper and its pipes'
        $value = Invoke-RegressionReanalysis $run.Root $false ([guid]::Empty) '' | ConvertFrom-Json
        Assert ($value.seconds.xmlRoot -eq 180.25 -and $value.seconds.slotWait -eq 20) 'timeout raw cannot reproduce report'
        $denied = Invoke-Fixture 'raw-denied-timeout' -Stall
        Assert ($denied.Notification.status -eq 'timeout' -and -not $denied.Notification.rawObservationsSaved -and
            $denied.Notification.privateObservationsSaved) 'timeout lost private recovery observations'
        [IO.Directory]::Delete((Join-Path $denied.Root 'regression-start.json'))
        $recovered = Invoke-RegressionReanalysis $denied.Root $true $denied.Notification.attemptId $denied.History | ConvertFrom-Json
        Assert ($recovered.seconds.xmlRoot -eq $value.seconds.xmlRoot -and $recovered.seconds.slotWait -eq $value.seconds.slotWait) 'private timeout changed timings'
    }

    Test-Case 'private start timeout preserves the observation already returned to the wrapper' {
        $run = Invoke-Fixture 'before-timeout'
        Assert ($run.Exit -eq 0 -and $run.Notification.beforeStatus -eq 'timeout' -and $run.Notification.historySaved -and
            $run.Report.git.before.state -ceq 'clean') "pre-watch timeout discarded the start observation $($run.Out)"
    }

    Test-Case 'existing watcher and launcher link a fake runner preflight on their actual CLI path' {
        $run = Invoke-Fixture 'real-watcher' -RealWatcher
        Assert ($run.Exit -eq 0 -and $run.Notification.status -eq 'measured' -and $run.Report.exitClass -eq 'preflight' -and
            $run.Report.runnerExit -eq 1 -and $run.Report.conditions.maxMinutes -eq 240) "real watcher preflight mismatch $($run.Out) $($run.Err)"
    }

    Test-Case 'publication collision accepts equal bytes and keeps the original on conflict' {
        $path = Join-Path $temp 'concurrent.json'
        $jobs = @(foreach ($i in 1..2) {
            Start-ThreadJob -ScriptBlock { param($measure,$path) . $measure; Save-RegressionFile $path '{"value":1}' } -ArgumentList $measure,$path
        })
        try {
            $jobs | Receive-Job -Wait -ErrorAction Stop
            Assert (@($jobs | Where-Object State -ne 'Completed').Count -eq 0) 'equal concurrent publication was refused'
            $rejected = $false
            try { Save-RegressionFile $path '{"value":2}' } catch { $rejected = $true }
            Assert ($rejected -and [IO.File]::ReadAllText($path).Trim() -ceq '{"value":1}') 'conflict replaced finalized bytes'
        } finally { $jobs | Remove-Job -Force }
    }
} finally {
    foreach ($file in 'stall-child','stop-requested') {
        $request = Join-Path $temp $file
        if (-not [IO.File]::Exists($request)) { continue }
        $identity = [IO.File]::ReadAllText($request) -split ':'
        $worker = Get-Process -Id ([int]$identity[0]) -ErrorAction SilentlyContinue
        if ($worker -and $worker.StartTime.ToUniversalTime().Ticks -eq [long]$identity[1]) {
            try { $worker.Kill($true) } catch [InvalidOperationException] { }
        }
    }
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Recurse -Force }
}
Write-Output "Regression gate timing offline cases: $($executed - $failed.Count)/$executed passed"
if ($failed.Count) { exit 1 }
