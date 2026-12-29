# Fake の合図待ちと、書込完了の観測を分ける。通知の前後どちらで保存されても、
# 購読済みの状態で実物を読み直す。通知だけでは JSON の完成を仮定しない。
function Wait-FixtureFile($path, $process, [scriptblock]$read, [int]$seconds = 60) {
    $changes = [IO.FileSystemWatcher]::new([IO.Path]::GetDirectoryName($path), [IO.Path]::GetFileName($path))
    $subscriptions = @()
    try {
        foreach ($eventName in 'Created', 'Changed', 'Renamed') {
            $id = [Guid]::NewGuid().ToString('N')
            Register-ObjectEvent $changes $eventName -SourceIdentifier $id
            $subscriptions += $id
        }
        $id = [Guid]::NewGuid().ToString('N')
        Register-ObjectEvent $process Exited -SourceIdentifier $id
        $subscriptions += $id
        $changes.EnableRaisingEvents = $true
        $deadline = [DateTime]::UtcNow.AddSeconds($seconds)
        do {
            $exited = $process.HasExited
            $result = & $read $path
            if ($null -ne $result) { return $result }
            if ($exited) { throw "early exit $($process.ExitCode) while waiting for $path" }
            $remaining = [Math]::Ceiling(($deadline - [DateTime]::UtcNow).TotalSeconds)
            if ($remaining -le 0) { throw "timeout waiting for $path" }
            # 書き込み通知の後も handle が開いている場合がある。閉じた時に通知が来なくても読み直す。
            $signal = Wait-Event -Timeout ([Math]::Min(1, $remaining))
            if ($null -ne $signal) { Remove-Event -EventIdentifier $signal.EventIdentifier }
        } while ($true)
    } finally {
        foreach ($s in $subscriptions) {
            Unregister-Event -SourceIdentifier $s
            Remove-Event -SourceIdentifier $s -ErrorAction SilentlyContinue
        }
        $changes.Dispose()
    }
}

function New-RunnerSignal {
    $env:OSM_WATCH_SIGNAL = 'osm-watch-' + [Guid]::NewGuid().ToString('N')
    return [Threading.EventWaitHandle]::new($false, 'ManualReset', $env:OSM_WATCH_SIGNAL)
}
function Open-StatusReader($path) {
    [IO.File]::Open($path, 'Open', 'Read', [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
}
# File.Move は名前を変えた後も DELETE 権限の handle を短い間持つ。Delete を共有しない ReadAllText は、その間に共有違反になる。
function Read-JsonFile($path) {
    $reader = [IO.StreamReader]::new((Open-StatusReader $path))
    try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
}

# 修正前の誤完了を再現するケースは、旧版に無い module に依存させない。
if ($Filter -ne 'watch-status-held-exit') { Import-Module (Join-Path $repo 'tools/Harness/WatchLauncher.psm1') -Force }

Run 'watch-status-reader-release' {
    foreach ($locked in $false, $true) {
        $path = Join-Path $root 'reader.json'
        $value = [ordered]@{ state = 'exited'; runnerPid = 42; runnerExitCode = 7 }
        $old = '{"state":"running","runnerPid":42}'
        $new = '{"state":"exited","runnerPid":42,"runnerExitCode":7}'
        [IO.File]::WriteAllText($path, $old)
        $reader = if ($locked) { Open-StatusReader $path }
        $trace = @{ moves = 0; waits = 0 }
        try {
            Save-WatchStatusFile $path $value -Move {
                param($from, $to)
                $trace.moves++
                Assert ($from -ceq "$path.tmp" -and $to -ceq $path) 'different temp or destination'
                [IO.File]::Move($from, $to, $true)
            } -Wait {
                param($ms)
                $trace.waits++
                Assert ($locked -and $ms -eq 50 -and $trace.moves -eq 1) 'unexpected retry'
                Assert ([Convert]::ToHexString([IO.File]::ReadAllBytes($path)) -ceq [Convert]::ToHexString([Text.Encoding]::UTF8.GetBytes($old))) 'old bytes changed'
                Assert ([Convert]::ToHexString([IO.File]::ReadAllBytes("$path.tmp")) -ceq [Convert]::ToHexString([Text.Encoding]::UTF8.GetBytes($new))) 'incomplete temp'
                $reader.Dispose()
            }
            Assert ($trace.moves -eq 1 + [int]$locked -and $trace.waits -eq [int]$locked) 'move count'
            Assert ([Convert]::ToHexString([IO.File]::ReadAllBytes($path)) -ceq [Convert]::ToHexString([Text.Encoding]::UTF8.GetBytes($new))) 'new bytes'
            Assert (-not [IO.File]::Exists("$path.tmp")) 'temp still present'
        } finally { if ($locked) { $reader.Dispose() } }
    }
}

Run 'watch-status-retry-limit' {
    # 全例外を再試行するとき、容量不足を最初の反例として観測できる順にする。
    foreach ($hr in 0x80070005, 0x80070020, 0x80070021, 0x80070070, 0x80070003) {
        $expected = if ($hr -in 0x80070070, 0x80070003) { 1 } else { 20 }
        $trace = @{ moves = 0; waits = 0 }
        $fault = [IO.IOException]::new('injected', $hr)
        $cause = $null
        try {
            Save-WatchStatusFile (Join-Path $root 'retry.json') @{} -Move {
                $trace.moves++
                throw [InvalidOperationException]::new('outer', $fault)
            } -Wait {
                param($ms)
                Assert ($ms -eq 50 -and $trace.moves -eq $trace.waits + 1) 'retry spacing'
                $trace.waits++
            }
        } catch { $cause = $_.Exception.GetBaseException() }
        Assert ($cause -eq $fault) "lost cause $hr"
        Assert ($trace.moves -eq $expected -and $trace.waits -eq $expected - 1) "HRESULT $hr moves=$($trace.moves) waits=$($trace.waits)"
    }
    $trace = @{ moves = 0; waits = 0 }
    $cause = $null
    try { Save-WatchStatusFile (Join-Path $root 'absent\launcher.json') @{} -Move { $trace.moves++ } -Wait { $trace.waits++ } }
    catch { $cause = $_.Exception.GetBaseException() }
    Assert ($cause -is [IO.DirectoryNotFoundException] -and $trace.moves -eq 0 -and $trace.waits -eq 0) 'temp write should fail immediately'
}

function Start-FixtureLauncher($out, [switch]$FailStart) {
    $argsText = Join-WindowsArguments @('-NoProfile', '-File', $fakeRunner, '-OutputRoot', $out)
    $env:OSM_WATCH_FAKE_MODE = 'held'
    $stdout = Join-Path $out 'stdout.txt'
    $stderr = if ($FailStart) { $stdout } else { Join-Path $out 'stderr.txt' }
    $command = New-WatchLauncherCommand $argsText $repo (Join-Path $out 'launcher.json') $stdout $stderr
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
    $p = Start-Process pwsh -ArgumentList @('-NoProfile', '-NonInteractive', '-EncodedCommand', $encoded) -WindowStyle Hidden -PassThru
    $null = $p.Handle
    $p.EnableRaisingEvents = $true
    return $p
}

function Read-FixtureText($path) {
    try {
        $reader = [IO.StreamReader]::new((Open-StatusReader $path))
        try { return $reader.ReadToEnd() } finally { $reader.Dispose() }
    } catch { return $null }
}

Run 'watch-status-live-runner' {
    foreach ($case in 'recover', 'both', 'no-log') {
        $out = Join-Path $root "launcher's $case"
        [void][IO.Directory]::CreateDirectory($out)
        $status = Join-Path $out 'launcher.json'
        $errors = Join-Path $out 'launcher-error.jsonl'
        if ($case -eq 'no-log') { [void][IO.Directory]::CreateDirectory($errors) }
        [IO.File]::WriteAllText($status, '{}')
        $reader = Open-StatusReader $status
        $release = New-RunnerSignal
        $p = $runner = $null
        try {
            $p = Start-FixtureLauncher $out
            $runnerId = Wait-FixtureFile (Join-Path $out 'ready.pid') $p {
                param($file)
                $text = Read-FixtureText $file
                if ($text) { [int]$text }
            }
            $runner = [Diagnostics.Process]::GetProcessById($runnerId)
            $null = $runner.Handle
            if ($case -ne 'no-log') {
                $initial = Wait-FixtureFile $errors $p {
                    param($file)
                    $text = Read-FixtureText $file
                    if ($text -and $text.EndsWith("`n")) { ConvertFrom-Json $text }
                }
                Assert ($initial.state -ceq 'running' -and $initial.stage -ceq 'move') 'running save not reported'
            }
            Assert (-not $runner.HasExited -and -not $p.HasExited) "launcher or runner already exited $case"
            Assert ([IO.File]::ReadAllText($status) -ceq '{}') 'published a false launch failure'
            if ($case -eq 'recover') { $reader.Dispose() }
            [void]$release.Set()
            Assert ($p.WaitForExit(60000)) "launcher timeout $case"
            Assert ($runner.HasExited -and $runner.ExitCode -eq 7 -and $p.ExitCode -eq 7) "lost runner exit $case launcher=$($p.ExitCode)"
            if ($case -eq 'recover') {
                $final = Read-JsonFile $status
                Assert ($final.state -ceq 'exited' -and $final.runnerExitCode -eq 7 -and $final.runnerPid -eq $runnerId) 'lost recovery'
                Assert ([IO.File]::ReadAllLines($errors).Count -eq 1) 'extra error after recovery'
            } else {
                Assert ([IO.File]::ReadAllText($status) -ceq '{}') 'unexpected overwrite'
                if ($case -eq 'both') {
                    $states = [IO.File]::ReadAllLines($errors) | ForEach-Object { (ConvertFrom-Json $_).state }
                    Assert (($states -join ',') -ceq 'running,exited') 'diagnostics out of order'
                }
            }
        } finally {
            [void]$release.Set()
            foreach ($handle in $reader, $release, $runner, $p) { if ($null -ne $handle) { $handle.Dispose() } }
            Stop-FixtureProcesses
        }
    }
}

Run 'watch-status-start-failure' {
    foreach ($failSave in $false, $true) {
        $out = Join-Path $root "start-$failSave"
        [void][IO.Directory]::CreateDirectory($out)
        $status = Join-Path $out 'launcher.json'
        if ($failSave) { [void][IO.Directory]::CreateDirectory("$status.tmp") }
        $p = Start-FixtureLauncher $out -FailStart
        try {
            Assert ($p.WaitForExit(60000) -and $p.ExitCode -eq 90) 'expected failed start'
            Assert (-not [IO.File]::Exists((Join-Path $out 'ready.pid')) -and
                @([IO.Directory]::GetFiles($out, 'args.json', 'AllDirectories')).Count -eq 0) 'runner started'
            if ($failSave) {
                $detail = Read-JsonFile (Join-Path $out 'launcher-error.jsonl')
                Assert ($detail.state -ceq 'launch-failed' -and $detail.stage -ceq 'write' -and $detail.hresult) 'missing failure diagnostic'
            } else {
                Assert ((Read-JsonFile $status).state -ceq 'launch-failed') 'missing launch-failed'
            }
        } finally { $p.Dispose(); Stop-FixtureProcesses }
    }
}

Run 'watch-status-completion' {
    function Check-Completion($result, $code, $reason, $step = $true, $readError = $null, $noteError = $null, $prior = 0) {
        $decision = Get-WatchCompletion $result $prior 'prior' $step $readError $noteError
        Assert ($decision.watchExit -eq $code -and $decision.watchReason -ceq $reason) `
            "expected $code/$reason, got $($decision.watchExit)/$($decision.watchReason)"
    }
    $valid = '{"state":"exited","runnerPid":42,"runnerExitCode":0}'
    foreach ($code in 0, 1, 7, -2147483648, 2147483647) {
        $text = $valid.Replace(':0}', ":$code}")
        $result = Get-WatchLauncherResult $text '' $true 42 $false
        Assert ($result.runnerExitCode -eq $code -and $result.launcherErrors.Count -eq 0 -and $null -eq $result.runnerExitedAfterStop) "lost exit $code"
        Check-Completion $result 0 'runner-exited'
    }
    $invalid = @('', '{', '{}', 'null', "[$valid]", '{"state":"running"}', '{"runnerPid":42,"runnerExitCode":0}',
        '{"state":"exited","runnerPid":42}', '{"state":"exited","runnerExitCode":0}', $valid.Replace('exited','running'),
        $valid.Replace('exited','exi\u0000ted'),
        $valid.Replace('exited','launch-\u0000failed'),
        $valid.Replace('exited','\ud800'),
        $valid.Replace('exited','unknown'), $valid.Replace('42','0'), $valid.Replace('42','-1'), $valid.Replace('42','43'))
    foreach ($value in '"42"', 'false', 'true', '0.0', '42.0', '[42]', 'null', '2147483648', '-2147483649') {
        $invalid += $valid.Replace(':42,', ":$value,")
        $invalid += $valid.Replace(':0}', ":$value}")
    }
    foreach ($text in $invalid) {
        $result = Get-WatchLauncherResult $text '' $true 42 $true
        Assert ($null -eq $result.runnerExitCode -and $null -eq $result.runnerExitedAfterStop) "accepted $text"
        Check-Completion $result 2 'launcher-exit-unrecorded'
        Check-Completion $result 2 'launcher-exit-unrecorded' $false 'bad step' 'bad note'
    }
    $diagnostics = '{"state":"running"}' + "`nnot json`n`n" + '{"state":"exited"}' + "`n" + '{"state":"partial"}'
    $result = Get-WatchLauncherResult $valid $diagnostics $true $null $true
    Assert ($result.launcherErrors.Count -eq 2 -and ($result.launcherErrors.state -join ',') -ceq 'running,exited') 'diagnostic parsing'
    Assert ($true -eq $result.runnerExitedAfterStop -and $result.runnerExitCode -eq 0) 'failed to recover without a pinned PID'
    Check-Completion $result 0 'runner-exited-after-forced-stop'
    Check-Completion $result 2 'runner-exited-without-step' $false $null 'bad note'
    Check-Completion $result 2 'step-unreadable' $true 'bad step' 'bad note'
    Check-Completion $result 2 'post-stop-note-failed' $true $null 'bad note'
    $timeout = Get-WatchLauncherResult $valid '' $false 42 $true
    Assert ($false -eq $timeout.runnerExitedAfterStop -and $null -eq $timeout.runnerExitCode) 'launcher wait failed'
    Check-Completion $timeout 6 'prior' $true $null 'bad note' 6
    $failedStart = Get-WatchLauncherResult '{"state":"launch-failed"}' '' $true $null $false
    Check-Completion $failedStart 2 'launcher-failed' $false $null 'bad note'
    foreach ($prior in 2..6) {
        Check-Completion $failedStart $prior 'prior' $true $null 'bad note' $prior
        Check-Completion $result $prior 'prior' $true $null 'bad note' $prior
    }
}

Run 'watch-status-held-exit' {
    foreach ($case in 'failed', 'stopped', 'note-timeout', 'note-exit') {
        $out = Join-Path $root "held $case"
        $holdNote = $case -like 'note-*'
        $timeout = $case -eq 'note-timeout'
        $mode = if ($case -eq 'failed') { 'held' } else { 'held-stall' }
        $postStop = if ($timeout) { '10' } else { '60' }
        $argv = Get-WatcherArgv $mode $out @('-PostStopSeconds', $postStop)
        $release = New-RunnerSignal
        $statusLock = $noteLock = $p = $null
        try {
            # CIM が返す他の process の引数も含め、1 行の UTF-8 を文字化けなしで照合する。
            $info = [Diagnostics.ProcessStartInfo]::new('pwsh')
            foreach ($arg in $argv) { $info.ArgumentList.Add($arg) }
            $info.UseShellExecute = $false; $info.CreateNoWindow = $true
            $info.RedirectStandardOutput = $true; $info.StandardOutputEncoding = [Text.Encoding]::UTF8
            $p = [Diagnostics.Process]::Start($info)
            $output = $p.StandardOutput.ReadToEndAsync()
            $null = $p.Handle
            $status = Join-Path $out 'launcher.json'
            # OutputRoot は watcher が作るため、通知を購読できる親は既存の test root。
            $null = Wait-FixtureFile $out $p { param($file) if ([IO.Directory]::Exists($file)) { $true } }
            $statusLock = Wait-FixtureFile $status $p { param($file) if ([IO.File]::Exists($file)) { Open-StatusReader $file } }
            Assert ((Read-JsonFile $status).state -ceq 'running') 'expected a running launcher'
            if ($holdNote) {
                $statusLock.Dispose()
                $null = Wait-FixtureFile (Join-Path $out 'ready.pid') $p { param($file) if ([IO.File]::Exists($file)) { $true } }
                $notePath = Join-Path ([IO.Directory]::GetDirectories($out)[0]) 'stall-note.json'
                $locked = Wait-FixtureFile $notePath $p {
                    param($file)
                    try { $note = (Read-FixtureText $file) | ConvertFrom-Json } catch { return }
                    if ($null -ne $note -and $note.state -ceq 'stopped') {
                        try { $handle = [IO.File]::Open($file, 'Open', 'Read', 'Read') }
                        catch {
                            if ($_.Exception.GetBaseException().HResult -ne 0x80070020) { throw }
                            return
                        }
                        [pscustomobject]@{ handle = $handle; at = [DateTimeOffset]::UtcNow }
                    }
                }
                $noteLock = $locked.handle
                # watcher は期限切れ後も集計中なら生きている。停止確認から期限内にロックしたことも確かめる。
                $confirmedAt = [DateTimeOffset](Read-JsonFile $notePath).confirmedAt
                $elapsed = ($locked.at - $confirmedAt).TotalSeconds
                Assert ($elapsed -ge 0 -and $elapsed -lt [int]$postStop) "late note lock $case after $elapsed seconds"
                Assert (-not $p.HasExited) 'watcher already exited before the note lock'
            }
            if (-not $timeout) { [void]$release.Set() }
            Assert ($p.WaitForExit(120000)) "watcher timeout $case"
            Assert ($output.Wait(30000)) "pipe still open $case"
            $lines = $output.Result.TrimEnd("`r", "`n").Split("`n")
            Assert ($lines.Count -eq 1 -and $lines[0].StartsWith('WATCH_SUMMARY ')) "summary line $case"
            $s = Read-JsonFile (Join-Path $out 'watch-summary.json')
            $stdout = $lines[0].Substring('WATCH_SUMMARY '.Length) | ConvertFrom-Json
            Assert (($s | ConvertTo-Json -Depth 8 -Compress) -ceq ($stdout | ConvertTo-Json -Depth 8 -Compress)) "summary mismatch $case"
            Assert ($s.watchExit -eq $p.ExitCode) 'summary and process exit disagree'
            if ($case -ne 'failed') {
                $note = Read-JsonFile $s.stallNote
                Assert ($note.state -ceq 'stopped' -and $s.stopConfirmed) "stop missing $case"
            }
            if ($holdNote) {
                Assert ($s.postStopNoteError) "missing note error $case"
                if ($timeout) {
                    Assert ($s.watchExit -eq 6 -and $s.watchReason -ceq 'runner-not-terminated-after-stop (nothing more stopped)' -and $false -eq $s.runnerExitedAfterStop) 'timeout masked'
                    Assert ($s.launcherState -ceq 'running' -and $null -eq $s.runnerExitCode) 'timeout lost launcher state or inferred runner exit'
                    Assert (@(Get-FixtureProcesses | Where-Object { $_.ProcessId -eq $s.runnerPid }).Count -eq 1) 'runner stopped after timeout'
                    $launcherProcess = [Diagnostics.Process]::GetProcessById($s.launcherPid)
                    [void]$release.Set()
                    Assert ($launcherProcess.WaitForExit(30000)) 'launcher still alive after release'
                } else {
                    Assert ($s.watchExit -eq 2 -and $s.watchReason -ceq 'post-stop-note-failed' -and $s.runnerExitedAfterStop -and $s.stepStatus -ceq 'passed') 'note failure hidden'
                }
                continue
            }
            $code = if ($case -eq 'failed') { 7 } else { 0 }
            $step = if ($case -eq 'failed') { 'failed' } else { 'passed' }
            Assert ($s.stepStatus -ceq $step -and $s.stepExitCode -eq $code) "step $case"
            Assert ($s.watchExit -eq 2 -and $s.watchReason -ceq 'launcher-exit-unrecorded') `
                "watch=$($s.watchExit) reason=$($s.watchReason) launcher=$($s.launcherState)/$($s.launcherExitCode) runner=$($s.runnerExitCode) step=$($s.stepStatus)/$($s.stepExitCode)"
            Assert ($s.launcherExited -and $s.launcherExitCode -eq $code -and $s.launcherState -ceq 'running' -and $null -eq $s.runnerExitCode) "unverified exit $case"
            Assert ((Read-JsonFile $status).state -ceq 'running' -and (Read-JsonFile "$status.tmp").runnerExitCode -eq $code) "unexpected status files $case"
            if ($case -eq 'stopped') { Assert ($null -eq $note.runnerExitedAfterStop -and $null -eq $s.runnerExitedAfterStop) 'false confirmation' }
            $errors = [IO.File]::ReadAllLines((Join-Path $out 'launcher-error.jsonl'))
            Assert ($errors.Count -eq 1 -and $s.launcherErrors.Count -eq 1) 'diagnostic count'
            foreach ($e in @((ConvertFrom-Json $errors[0]), $s.launcherErrors[0])) {
                Assert ($e.state -ceq 'exited' -and $e.stage -ceq 'move' -and $e.hresult -ceq '0x80070005' -and $e.at -and $e.message -and $e.type) 'exit diagnostic'
            }
        } finally {
            [void]$release.Set()
            foreach ($handle in $statusLock, $noteLock, $release, $p) { if ($null -ne $handle) { $handle.Dispose() } }
            Stop-FixtureProcesses
        }
    }
}
