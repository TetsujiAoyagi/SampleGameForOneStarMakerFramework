param([string]$Filter = '')
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$watcher = Join-Path $repo 'tools/Harness/watch-unity-run.ps1'
Import-Module (Join-Path $repo 'tools/Harness/WatchUnityRun.psm1') -Force
Import-Module (Join-Path $repo 'tools/Harness/UnityRunSlotPolicy.psm1') -Force

# 実 Unity を起動しない。runner は fake の script で、Unity の代わりに止まったままの子の pwsh を起こす。
# 見張りの script は run の終わりを自分で待つので、test は watcher の process の終了だけを待つ（時間待ちを書かない）。
# 停止の手順（WatchUnityRun.psm1）は、process の読み取りと Terminate を差し替えて in-process で確かめる。
$failed = [Collections.Generic.List[string]]::new()
$executed = 0
function Assert($condition, [string]$message) { if (-not $condition) { throw $message } }
function Run([string]$name, [scriptblock]$body) {
    if ($Filter -and $name -notlike "*$Filter*") { return }
    $script:executed++
    try { & $body; [Console]::WriteLine("PASS $name") }
    catch { $script:failed.Add("$name : $($_.Exception.Message)"); [Console]::Error.WriteLine("FAIL $name : $($_.Exception.Message)") }
}

$root = Join-Path ([IO.Path]::GetTempPath()) ("osm-watch-test-" + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root)
$marker = [IO.Path]::GetFileName($root)

# fake の runner: run-tests.ps1 と同じく -OutputRoot の下に run の directory を 1 つ作る。振る舞いは環境変数で選ぶ。
# 空白を含む path に置き、runner の path の受け渡しも確かめる。
$fakeDir = Join-Path $root 'fake runner'
[void][IO.Directory]::CreateDirectory($fakeDir)
$fakeRunner = Join-Path $fakeDir 'fake-run-tests.ps1'
[IO.File]::WriteAllText($fakeRunner, @'
param([string]$OutputRoot, [string]$Filter = '', [string]$Platform = '', [string]$UnityRoot = '', [string]$UnityExe = '', [switch]$WithGraphics)
$ErrorActionPreference = 'Stop'
$mode = $env:OSM_WATCH_FAKE_MODE
$run = Join-Path $OutputRoot ([Guid]::NewGuid().ToString())
[void][IO.Directory]::CreateDirectory($run)
[IO.File]::WriteAllText((Join-Path $run 'args.json'), ([ordered]@{ outputRoot = $OutputRoot; filter = $Filter; platform = $Platform; unityRoot = $UnityRoot; unityExe = $UnityExe; graphics = [bool]$WithGraphics } | ConvertTo-Json))
[Console]::Out.WriteLine('FAKE_RUNNER_MARKER')
$xml = "<test-run result='Failed' total='2' passed='1' failed='1'><test-case fullname='A.Pass' result='Passed'/><test-case fullname='A.Fail' result='Failed'/></test-run>"
function Write-Step([string]$status, [int]$code, [string[]]$compileErrors) {
    $step = [ordered]@{ status = $status; exitCode = $code; counts = [ordered]@{ total = 2; passed = 1; failed = 1 }; compileErrors = $compileErrors; failure = @('one failed') }
    [IO.File]::WriteAllText((Join-Path $run 'step.json'), ($step | ConvertTo-Json -Depth 4))
}
# slot*: run-tests.ps1 の順番待ちの記録（run-slot.json）を書く。slotwait は許可の前の状態、slotdone は許可と返却の後、
# permittedhang は 10 分前に許可を得た状態で止まったまま（XML を書かない）。
function Write-SlotRecord([hashtable]$fields) {
    $record = [ordered]@{ schemaVersion = 1; recordKind = 'unity-run-slot'; event = 'fixture'; state = 'slot-acquired'; outcome = $null; waitedSeconds = 12.5
        acquiredAt = [DateTimeOffset]::UtcNow.ToString('o'); launchPermittedAt = $null; releasedAt = $null; releaseReason = $null; slotIndex = 1; maxRuns = 1; editorsSeen = @() }
    foreach ($k in $fields.Keys) { $record[$k] = $fields[$k] }
    [IO.File]::WriteAllText((Join-Path $run 'run-slot.json'), ($record | ConvertTo-Json -Depth 6))
}
if ($mode -eq 'slotwait') { Write-SlotRecord @{} }
if ($mode -eq 'slotdone') { Write-SlotRecord @{ state = 'released'; outcome = 'acquired'; launchPermittedAt = [DateTimeOffset]::UtcNow.ToString('o'); releasedAt = [DateTimeOffset]::UtcNow.ToString('o')
    releaseReason = 'unity-exited'; editorsSeen = @(@{ pid = 1; projectPath = 'a' }, @{ pid = 2; projectPath = 'b' }) } }
if ($mode -eq 'permittedhang') {
    Write-SlotRecord @{ state = 'launch-permitted'; outcome = 'acquired'; launchPermittedAt = [DateTimeOffset]::UtcNow.AddMinutes(-10).ToString('o') }
    [void][Threading.ManualResetEvent]::new($false).WaitOne()
}
if ($mode -eq 'noxml') { Write-Step 'failed' 1 @('CS1002'); exit 1 }
if ($mode -like 'held*') {
    $release = [Threading.EventWaitHandle]::OpenExisting($env:OSM_WATCH_SIGNAL)
    [IO.File]::WriteAllText((Join-Path $OutputRoot 'ready.pid'), [string]$PID)
    if ($mode -eq 'held') {
        if (-not $release.WaitOne(180000)) { throw 'runner release timeout' }
        Write-Step 'failed' 7 @()
        exit 7
    }
}
$xmlPath = Join-Path $run 'results.xml'
[IO.File]::WriteAllText($xmlPath, $xml)
if ($mode -eq 'natural' -or $mode -like 'slot*') { Write-Step 'failed' 1 @(); exit 1 }
if ($mode -eq 'nostep') { exit 1 }
if ($mode -eq 'badstep') { [IO.File]::WriteAllText((Join-Path $run 'step.json'), '{ not json'); exit 1 }
# stall・linger・foreign: Unity の代わりに止まったままの子を起こし、終わるまで待つ（run-tests.ps1 が Unity を待つのと同じ）。
# 子の argv は Unity と同じ -projectPath と -testResults を持つ。foreign は別の project を指す。
$projectArg = if ($mode -eq 'foreign') { $env:OSM_WATCH_FAKE_PROJECT + '-other' } else { $env:OSM_WATCH_FAKE_PROJECT }
$info = [Diagnostics.ProcessStartInfo]::new('pwsh')
$info.UseShellExecute = $false
$info.CreateNoWindow = $true
foreach ($a in @('-NoProfile', '-Command', "[Threading.ManualResetEvent]::new(`$false).WaitOne() # $env:OSM_WATCH_FAKE_MARKER", '-projectPath', $projectArg, '-testResults', $xmlPath)) { $info.ArgumentList.Add($a) }
$child = [Diagnostics.Process]::Start($info)
$child.WaitForExit()
if ($mode -eq 'held-stall' -and -not $release.WaitOne(180000)) { throw 'stopped runner release timeout' }
Write-Step 'passed' 0 @()
# linger: Unity が止まった後も runner が終わらない。
if ($mode -eq 'linger') { [void][Threading.ManualResetEvent]::new($false).WaitOne() }
exit 0
'@, [Text.UTF8Encoding]::new($false))

function Get-WatcherArgv([string]$mode, [string]$out, [string[]]$extra, [string]$maxMinutes = '5') {
    $env:OSM_WATCH_FAKE_MODE = $mode
    $env:OSM_WATCH_FAKE_PROJECT = Join-Path $repo 'unity'
    $env:OSM_WATCH_FAKE_MARKER = $marker
    return @('-NoProfile', '-File', $watcher, '-RepoRoot', $repo, '-OutputRoot', $out, '-RunnerScript', $fakeRunner,
        '-UnityProcessName', 'pwsh.exe', '-GraceSeconds', '0', '-CpuSampleSeconds', '0', '-PollSeconds', '1', '-StopConfirmSeconds', '30',
        '-MaxMinutes', $maxMinutes) + $extra
}
function Invoke-Watcher([string]$mode, [string]$name, [string[]]$extra = @(), [string]$maxMinutes = '5') {
    $out = Join-Path $root $name
    $argv = Get-WatcherArgv $mode $out $extra $maxMinutes
    # 出力は file へ。pipe で受ける場合は下の専用の test で確かめる。
    $log = Join-Path $root "$($name.Replace(' ', '-')).watch.txt"
    $p = Start-Process -FilePath 'pwsh' -ArgumentList (Join-WindowsArguments $argv) -PassThru -WindowStyle Hidden -RedirectStandardOutput $log -RedirectStandardError "$log.err"
    $p.WaitForExit()
    $code = $p.ExitCode
    $lines = @([IO.File]::ReadAllLines($log)) + @([IO.File]::ReadAllLines("$log.err"))
    $summaryPath = Join-Path $out 'watch-summary.json'
    $summary = if ([IO.File]::Exists($summaryPath)) { [IO.File]::ReadAllText($summaryPath) | ConvertFrom-Json } else { $null }
    return [pscustomobject]@{ Code = $code; Lines = @($lines | ForEach-Object { "$_" }); Summary = $summary; Out = $out }
}
function Get-FixtureProcesses { @(Get-CimInstance Win32_Process -Filter "Name='pwsh.exe'" | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($marker) }) }
function Stop-FixtureProcesses {
    # この test の marker を command line に持つ process（fake の runner と子）だけを止める（他の pwsh に触れない）。
    Get-FixtureProcesses | ForEach-Object { [void](Invoke-CimMethod -InputObject $_ -MethodName Terminate) }
}

# 停止の手順の test 用の process の値（CIM の Win32_Process と同じ欄）。
$project = Join-Path $root 'proj dir\unity'
$xmlPath = Join-Path $root 'run\results.xml'
$runStart = [DateTime]::UtcNow.AddMinutes(-5)
function New-FakeProcess([int]$id = 4242, [int]$parent = 77, [DateTime]$created = [DateTime]::UtcNow.AddMinutes(-4), [string]$projectArg = $project, [string]$xmlArg = $xmlPath) {
    [pscustomobject]@{ ProcessId = $id; Name = 'Unity.exe'; ParentProcessId = $parent; CreationDate = $created
        CommandLine = 'Unity.exe ' + (Join-WindowsArguments @('-batchmode', '-projectPath', $projectArg, '-runTests', '-testResults', $xmlArg))
        KernelModeTime = 100; UserModeTime = 200; ThreadCount = 40 }
}
function Get-Identity($p) {
    Get-OwnedUnityIdentity -Process $p -ProcessName 'Unity.exe' -RunnerPid 77 -RunnerCreatedUtc $runStart -ProjectPath $project -XmlPath $xmlPath -RunStartedUtc $runStart
}
function Invoke-Stop($first, [scriptblock]$getProcess, [scriptblock]$terminate, [string]$notePath, [int]$confirm = 0) {
    Invoke-OwnedUnityStop -First $first -Identity (Get-Identity $first).Identity -GetProcess $getProcess -Terminate $terminate `
        -NotePath $notePath -NoteBase ([ordered]@{ rule = 'test' }) -SampleSeconds 0 -ConfirmSeconds $confirm
}

try {
    Run 'arguments with spaces, quotes and trailing backslashes survive the Windows command line' {
        $values = @('plain', 'a b', 'x"y', 'C:\p q\', '', 'tail\\', 'Name~Suite.Case("x y")', "tab`there")
        $argv = @(Split-WindowsCommandLine ('prog ' + (Join-WindowsArguments $values)))
        Assert ($argv.Count -eq $values.Count + 1) "count $($argv.Count)"
        for ($i = 0; $i -lt $values.Count; $i++) { Assert ($argv[$i + 1] -ceq $values[$i]) "arg $i [$($argv[$i + 1])] != [$($values[$i])]" }
    }

    Run 'ownership requires the exact project and results paths, the runner parent and a later creation time' {
        Assert ((Get-Identity (New-FakeProcess)).Verified) "own process rejected: $((Get-Identity (New-FakeProcess)).Reasons -join ',')"
        Assert (-not (Get-Identity (New-FakeProcess -projectArg "$project-other")).Verified) 'a project path that only starts with the project was accepted'
        Assert (-not (Get-Identity (New-FakeProcess -xmlArg (Join-Path $root 'other\results.xml'))).Verified) 'another run''s results path was accepted'
        Assert (-not (Get-Identity (New-FakeProcess -parent 78)).Verified) 'another parent was accepted'
        Assert (-not (Get-Identity (New-FakeProcess -created $runStart.AddMinutes(-10))).Verified) 'a process older than the run was accepted'
    }

    Run 'a changed identity after the CPU sample never reaches Terminate' {
        $note = Join-Path $root 'identity-note.json'
        $first = New-FakeProcess
        $reused = New-FakeProcess -created ([DateTime]::UtcNow)   # 同じ PID の別の process
        $calls = [Collections.Generic.List[object]]::new()
        $r = Invoke-Stop $first { param($id) $reused }.GetNewClosure() { param($p) $calls.Add($p); [pscustomobject]@{ ReturnValue = 0 } }.GetNewClosure() $note
        Assert ($r.Outcome -ceq 'identity-changed') "outcome $($r.Outcome)"
        Assert ($calls.Count -eq 0) 'Terminate was called'
        Assert (([IO.File]::ReadAllText($note) | ConvertFrom-Json).kind -ceq 'stall-not-stopped') 'note kind'
    }

    Run 'a stop request is noted before Terminate and a failed Terminate is not a stop' {
        foreach ($case in @(
            @{ name = 'return'; terminate = { param($p) [pscustomobject]@{ ReturnValue = 2 } } },
            @{ name = 'throw'; terminate = { param($p) throw 'access denied' } })) {
            $note = Join-Path $root "terminate-$($case.name).json"
            $first = New-FakeProcess
            $seenBefore = [Collections.Generic.List[string]]::new()
            $terminate = $case.terminate
            $wrapped = { param($p) $seenBefore.Add(([IO.File]::ReadAllText($note) | ConvertFrom-Json).state); & $terminate $p }.GetNewClosure()
            $r = Invoke-Stop $first { param($id) $first }.GetNewClosure() $wrapped $note
            Assert ($r.Outcome -ceq 'terminate-failed') "$($case.name): outcome $($r.Outcome)"
            Assert ($seenBefore.Count -eq 1 -and $seenBefore[0] -ceq 'terminate-requested') "$($case.name): note before Terminate [$($seenBefore -join ',')]"
            $written = [IO.File]::ReadAllText($note) | ConvertFrom-Json
            Assert ($written.state -ceq 'terminate-failed') "$($case.name): note state $($written.state)"
            if ($case.name -eq 'throw') { Assert ($written.terminateError -like '*access denied*') 'terminate error not noted' }
            else { Assert ($written.terminateReturn -eq 2) 'terminate return not noted' }
        }
    }

    Run 'a process still alive after Terminate is reported as not confirmed' {
        $note = Join-Path $root 'unconfirmed.json'
        $first = New-FakeProcess
        $r = Invoke-Stop $first { param($id) $first }.GetNewClosure() { param($p) [pscustomobject]@{ ReturnValue = 0 } } $note
        Assert ($r.Outcome -ceq 'stop-not-confirmed') "outcome $($r.Outcome)"
        Assert (([IO.File]::ReadAllText($note) | ConvertFrom-Json).state -ceq 'stop-not-confirmed') 'note state'
    }

    Run 'natural exit passes arguments with spaces and summarizes the step and non-passed cases' {
        $filterValue = 'A.B;Name~"x y"'
        $r = Invoke-Watcher 'natural' 'natural run' @('-Filter', $filterValue, '-Platform', 'PlayMode', '-UnityExe', 'C:\U nity\Unity.exe', '-WithGraphics')
        Assert ($r.Code -eq 0) "exit $($r.Code): $($r.Lines -join ' | ')"
        Assert ($null -ne $r.Summary) 'no watch-summary.json'
        Assert (-not $r.Summary.forcedStop) 'forced stop on a natural exit'
        Assert ($r.Summary.stepStatus -ceq 'failed' -and $r.Summary.stepExitCode -eq 1) "step $($r.Summary.stepStatus)/$($r.Summary.stepExitCode)"
        Assert ($r.Summary.launcherExitCode -eq 1 -and $r.Summary.runnerExitCode -eq 1 -and $r.Summary.launcherState -ceq 'exited') "launcher $($r.Summary.launcherState)/$($r.Summary.launcherExitCode)/$($r.Summary.runnerExitCode)"
        Assert (@($r.Summary.nonPassedCases).Count -eq 1 -and $r.Summary.nonPassedCases[0] -ceq "Failed`tA.Fail") "nonPassed $($r.Summary.nonPassedCases -join ',')"
        Assert ($r.Summary.compileErrors -eq 0) "compileErrors $($r.Summary.compileErrors)"
        Assert ($r.Summary.xmlComplete) 'xml not complete in the summary'
        Assert (@($r.Lines | Where-Object { $_ -like 'WATCH_SUMMARY {*' }).Count -eq 1) 'no single WATCH_SUMMARY line'
        $a = [IO.File]::ReadAllText((Join-Path $r.Summary.runDirectory 'args.json')) | ConvertFrom-Json
        Assert ($a.filter -ceq $filterValue -and $a.platform -ceq 'PlayMode' -and $a.unityExe -ceq 'C:\U nity\Unity.exe' -and $a.graphics -and $a.outputRoot -ceq $r.Out -and $a.unityRoot -ceq '') "runner args $($a | ConvertTo-Json -Compress)"
        $stdoutText = [IO.File]::ReadAllText((Join-Path $r.Out 'runner-stdout.txt'))
        Assert ($stdoutText.Contains('FAKE_RUNNER_MARKER')) "runner stdout not captured: [$stdoutText]"
    }

    Run 'launcher-exit-wakes-watcher before the next poll' {
        $out = Join-Path $root 'launcher exit'
        $argv = Get-WatcherArgv 'natural' $out @()
        $argv[[Array]::IndexOf($argv, '-PollSeconds') + 1] = '600'
        $log = Join-Path $root 'launcher-exit.watch.txt'
        $p = Start-Process -FilePath 'pwsh' -ArgumentList (Join-WindowsArguments $argv) -PassThru -WindowStyle Hidden -RedirectStandardOutput $log -RedirectStandardError "$log.err"
        try {
            $null = $p.Handle
            $exited = $p.WaitForExit(120000)
            if (-not $exited) {
                $launcherPath = Join-Path $out 'launcher.json'
                Assert ([IO.File]::Exists($launcherPath)) 'watcher timed out without a launcher record'
                $launcherText = [IO.File]::ReadAllText($launcherPath)
                $launcher = $launcherText | ConvertFrom-Json
                Assert ($launcher.state -ceq 'exited' -and $launcher.runnerExitCode -eq 1) "watcher timed out without the expected fake runner exit: $launcherText"
                throw "watcher did not exit within 120 seconds after the fake runner failed: $launcherText"
            }

            $p.WaitForExit()
            Assert ($p.ExitCode -eq 0) "watcher exit $($p.ExitCode): $([IO.File]::ReadAllText("$log.err"))"
            $lines = [IO.File]::ReadAllLines($log)
            Assert ($lines.Count -eq 1 -and $lines[0] -clike 'WATCH_SUMMARY {*') "expected one WATCH_SUMMARY line: $($lines -join ' | ')"
            $summary = [IO.File]::ReadAllText((Join-Path $out 'watch-summary.json')) | ConvertFrom-Json
            Assert ($summary.forcedStop -eq $false -and $summary.runnerExitCode -eq 1 -and $summary.stepStatus -ceq 'failed') "unexpected summary: $($summary | ConvertTo-Json -Compress)"
        } finally {
            if (-not $exited -and -not $p.HasExited) {
                try { $p.Kill() }
                catch [InvalidOperationException] { if (-not $p.HasExited) { throw } }
                $p.WaitForExit()
            }
            $p.Dispose()
        }
    }

    Run 'a hung child of its own run after the XML is stopped and noted' {
        try {
            $r = Invoke-Watcher 'stall' 'stall'
            Assert ($r.Code -eq 0) "exit $($r.Code): $($r.Lines -join ' | ')"
            Assert ($r.Summary.forcedStop -and $r.Summary.stopConfirmed -and $r.Summary.runnerExitedAfterStop) 'not stopped'
            Assert ($r.Summary.watchReason -ceq 'runner-exited-after-forced-stop') "reason $($r.Summary.watchReason)"
            $note = [IO.File]::ReadAllText((Join-Path $r.Summary.runDirectory 'stall-note.json')) | ConvertFrom-Json
            Assert ($note.kind -ceq 'forced-stop-after-xml-complete' -and $note.state -ceq 'stopped' -and $note.terminateReturn -eq 0) "note $($note.kind)/$($note.state)"
            Assert ($note.parentRunnerPid -eq $r.Summary.runnerPid) 'note parent pid'
            Assert ($r.Summary.stepStatus -ceq 'passed') "runner did not finish after the stop: $($r.Summary.stepStatus)"
            Assert (@(Get-FixtureProcesses).Count -eq 0) 'fixture process left alive'
        } finally { Stop-FixtureProcesses }
    }

    Run 'a runner that does not end after the stop is reported and nothing more is stopped' {
        try {
            $r = Invoke-Watcher 'linger' 'linger' @('-PostStopSeconds', '2')
            Assert ($r.Code -eq 6) "exit $($r.Code): $($r.Lines -join ' | ')"
            Assert ($r.Summary.stopConfirmed -and $r.Summary.runnerExitedAfterStop -eq $false -and -not $r.Summary.launcherExited) 'post-stop state'
            $note = [IO.File]::ReadAllText((Join-Path $r.Summary.runDirectory 'stall-note.json')) | ConvertFrom-Json
            Assert ($note.runnerExitedAfterStop -eq $false) 'note does not record the runner still alive'
            Assert (@(Get-FixtureProcesses | Where-Object { $_.ProcessId -eq $r.Summary.runnerPid }).Count -eq 1) 'the runner was stopped'
        } finally { Stop-FixtureProcesses }
    }

    Run 'a child that is not verified as its own run is left alive and exit 3' {
        try {
            $r = Invoke-Watcher 'foreign' 'foreign'
            Assert ($r.Code -eq 3) "exit $($r.Code): $($r.Lines -join ' | ')"
            Assert (-not $r.Summary.forcedStop) 'forced stop on an unverified child'
            $note = [IO.File]::ReadAllText((Join-Path $r.Summary.runDirectory 'stall-note.json')) | ConvertFrom-Json
            Assert ($note.kind -ceq 'stall-not-stopped') "note kind $($note.kind)"
            Assert (@($note.children[0].reasons) -contains '-projectPath does not match') "reasons $($note.children[0].reasons -join ',')"
            $alive = @(Get-FixtureProcesses | Where-Object { $_.CommandLine.Contains('-other') })
            Assert ($alive.Count -eq 1) "unverified child count $($alive.Count)"
        } finally { Stop-FixtureProcesses }
    }

    Run 'a caller reading the watcher through pipes sees EOF while an unverified child is still alive' {
        try {
            $info = [Diagnostics.ProcessStartInfo]::new('pwsh')
            foreach ($a in (Get-WatcherArgv 'foreign' (Join-Path $root 'pipe') @())) { $info.ArgumentList.Add($a) }
            $info.UseShellExecute = $false; $info.CreateNoWindow = $true
            $info.RedirectStandardOutput = $true; $info.RedirectStandardError = $true
            $p = [Diagnostics.Process]::Start($info)
            $out = $p.StandardOutput.ReadToEndAsync(); $err = $p.StandardError.ReadToEndAsync()
            # EOF は watcher の終了の後に届く。届かなければ 120 秒で失敗にする（時間で進めるのではなく、上限）。
            Assert ([Threading.Tasks.Task]::WaitAll(@($out, $err), 120000)) 'pipe EOF did not arrive'
            Assert ($p.WaitForExit(120000) -and $p.ExitCode -eq 3) "exit $($p.ExitCode)"
            Assert ($out.Result.Contains('WATCH_SUMMARY')) 'no summary on the pipe'
            Assert (@(Get-FixtureProcesses | Where-Object { $_.CommandLine.Contains('-other') }).Count -eq 1) 'the foreign child was not alive at EOF'
        } finally { Stop-FixtureProcesses }
    }

    Run 'a run without XML is summarized from step.json' {
        $r = Invoke-Watcher 'noxml' 'noxml'
        Assert ($r.Code -eq 0) "exit $($r.Code)"
        Assert (-not $r.Summary.xmlComplete -and $null -eq $r.Summary.xmlCompletedAt) 'xml completion on a run without XML'
        Assert ($r.Summary.compileErrors -eq 1 -and -not $r.Summary.forcedStop) "compileErrors $($r.Summary.compileErrors)"
    }

    Run 'a runner that ends without a readable step is a watcher failure, not a completed run' {
        $missing = Invoke-Watcher 'nostep' 'nostep'
        Assert ($missing.Code -eq 2 -and $missing.Summary.watchReason -ceq 'runner-exited-without-step') "missing: $($missing.Code) $($missing.Summary.watchReason)"
        $bad = Invoke-Watcher 'badstep' 'badstep'
        Assert ($bad.Code -eq 2 -and $bad.Summary.watchReason -ceq 'step-unreadable' -and $bad.Summary.stepReadError) "bad: $($bad.Code) $($bad.Summary.watchReason)"
        Assert ($bad.Summary.xmlComplete -and @($bad.Summary.nonPassedCases).Count -eq 1) 'xml summary lost with an unreadable step'
    }

    # 見張りの上限は runner が起動の許可を得た時刻から数える。順番待ちの間は見張りの開始から 240 分 + MaxMinutes。
    Run 'max-minutes-counts-from-launch-permission' {
        $start = [DateTime]::Parse('2026-01-01T00:00:00Z').ToUniversalTime()
        $permitted = [pscustomobject]@{ LaunchPermittedAt = '2026-01-01T03:00:00.0000000+00:00' }
        $acquiredOnly = [pscustomobject]@{ LaunchPermittedAt = $null }
        Assert ((Get-UnityWatchDeadline -StartedUtc $start -MaxMinutes 30 -Record $permitted) -eq $start.AddHours(3).AddMinutes(30)) 'deadline from launch permission'
        Assert ((Get-UnityWatchDeadline -StartedUtc $start -MaxMinutes 30 -Record $acquiredOnly) -eq $start.AddMinutes(270)) 'deadline while only the slot is held'
        Assert ((Get-UnityWatchDeadline -StartedUtc $start -MaxMinutes 30 -Record $null) -eq $start.AddMinutes(270)) 'deadline without a record'
        # MaxMinutes 0 でも、許可の前の待ちの間は打ち切らない（開始から数えれば最初の poll で exit 4 になる）。
        $wait = Invoke-Watcher 'slotwait' 'slot wait' @() '0'
        Assert ($wait.Code -eq 0 -and $wait.Summary.watchReason -ceq 'runner-exited') "waiting run was cut: $($wait.Code) $($wait.Summary.watchReason)"
        $a = [IO.File]::ReadAllText((Join-Path $wait.Summary.runDirectory 'args.json')) | ConvertFrom-Json
        Assert ((@($a.PSObject.Properties.Name) -join ',') -ceq 'outputRoot,filter,platform,unityRoot,unityExe,graphics' -and $a.outputRoot -ceq $wait.Out -and $a.filter -ceq '') "runner args changed: $($a | ConvertTo-Json -Compress)"
        # 10 分前に許可を得た run は、MaxMinutes 1 を過ぎているので何も止めずに打ち切る。
        try {
            $hang = Invoke-Watcher 'permittedhang' 'permitted hang' @() '1'
            Assert ($hang.Code -eq 4 -and $hang.Summary.watchReason -like 'max-minutes-exceeded*' -and -not $hang.Summary.forcedStop) "permitted run not cut: $($hang.Code) $($hang.Summary.watchReason)"
            Assert ($null -ne $hang.Summary.slot.launchPermittedAt) 'permission time not in the summary'
        } finally { Stop-FixtureProcesses }
    }

    Run 'summary-includes-slot' {
        $r = Invoke-Watcher 'slotdone' 'slot done'
        Assert ($r.Code -eq 0) "exit $($r.Code)"
        $slot = $r.Summary.slot
        Assert ($null -ne $slot -and $slot.outcome -ceq 'acquired' -and $slot.releaseReason -ceq 'unity-exited' -and $slot.slotIndex -eq 1 -and $slot.maxRuns -eq 1) "slot $($slot | ConvertTo-Json -Compress)"
        Assert ($slot.waitedSeconds -eq 12.5 -and $slot.editorsSeen -eq 2 -and $slot.acquiredAt -and $slot.launchPermittedAt -and $slot.releasedAt) "slot fields $($slot | ConvertTo-Json -Compress)"
        $keys = @($slot.PSObject.Properties.Name) -join ','
        Assert ($keys -ceq 'outcome,waitedSeconds,acquiredAt,launchPermittedAt,releasedAt,releaseReason,slotIndex,maxRuns,editorsSeen') "slot keys $keys"
        $plain = Invoke-Watcher 'natural' 'no slot record'
        Assert ($plain.Code -eq 0 -and $null -eq $plain.Summary.slot) 'a run without run-slot.json has a slot summary'
    }

    Run 'a non-empty OutputRoot is rejected before starting the runner' {
        $out = Join-Path $root 'nonempty'
        [void][IO.Directory]::CreateDirectory($out)
        [IO.File]::WriteAllText((Join-Path $out 'old.txt'), 'x')
        $env:OSM_WATCH_FAKE_MODE = 'natural'
        $null = & pwsh -NoProfile -File $watcher -RepoRoot $repo -OutputRoot $out -RunnerScript $fakeRunner 2>&1
        Assert ($LASTEXITCODE -ne 0) 'accepted a non-empty OutputRoot'
        Assert (@([IO.Directory]::GetFileSystemEntries($out)).Count -eq 1) 'runner started or files written'
    }

    . (Join-Path $PSScriptRoot 'WatchLauncher.Cases.ps1')
} finally {
    Stop-FixtureProcesses
    [Environment]::SetEnvironmentVariable('OSM_WATCH_SIGNAL', $null)
    foreach ($n in 'OSM_WATCH_FAKE_MODE', 'OSM_WATCH_FAKE_PROJECT', 'OSM_WATCH_FAKE_MARKER') { [Environment]::SetEnvironmentVariable($n, $null) }
    $resolved = [IO.Path]::GetFullPath($root)
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    if (-not $resolved.StartsWith($temp, [StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -notlike 'osm-watch-test-*') { throw 'unsafe cleanup path' }
    if ([IO.Directory]::Exists($resolved)) { [IO.Directory]::Delete($resolved, $true) }
}
[Console]::WriteLine("Watch unity run offline: $executed executed, $($failed.Count) failed")
if ($failed.Count -gt 0) { exit 1 }
