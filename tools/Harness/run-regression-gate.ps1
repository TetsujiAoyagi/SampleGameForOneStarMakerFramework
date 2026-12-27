[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$OutputRoot,
    [string]$UnityRoot,
    [string]$UnityExe,
    [int]$MaxMinutes
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Wait-RegressionPipeTask($Task, [Diagnostics.Stopwatch]$Clock, [int]$LimitMs) {
    $remaining = [Math]::Max(0, $LimitMs - [int]$Clock.ElapsedMilliseconds)
    if (-not $Task.Wait($remaining)) { throw [TimeoutException]::new() }
    $Task.GetAwaiter().GetResult()
}

function Invoke-RegressionWorker($Request, [int]$LimitMs, [string]$Pwsh, [scriptblock]$WorkerCommand, [scriptblock]$RequestStop) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $pipeName = 'osm-regression-' + [guid]::NewGuid().ToString('N')
    $pipe = $null
    $process = $null
    $last = @{ done=$false }
    $failure = $null
    try {
        $options = [IO.Pipes.PipeOptions]::Asynchronous -bor [IO.Pipes.PipeOptions]::CurrentUserOnly
        $pipe = [IO.Pipes.NamedPipeServerStream]::new($pipeName, [IO.Pipes.PipeDirection]::InOut, 1,
            [IO.Pipes.PipeTransmissionMode]::Byte, $options)
        $command = & $WorkerCommand $pipeName
        $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
        # ShellExecute detaches the worker from the wrapper's inherited standard handles, including for descendants.
        # Only the timed, per-worker pipe carries observations. An unfinished descendant cannot delay caller EOF.
        $process = Start-Process -FilePath $Pwsh -ArgumentList '-NoProfile','-NonInteractive','-EncodedCommand',$encoded -WindowStyle Hidden -PassThru
        $null = $process.Handle
        [void](Wait-RegressionPipeTask ($pipe.WaitForConnectionAsync()) $clock $LimitMs)
        $reader = [IO.StreamReader]::new($pipe)
        $writer = [IO.StreamWriter]::new($pipe, [Text.UTF8Encoding]::new($false))
        $json = ConvertTo-Json -InputObject $Request -Depth 24 -Compress
        [void](Wait-RegressionPipeTask ($writer.WriteLineAsync($json)) $clock $LimitMs)
        [void](Wait-RegressionPipeTask ($writer.FlushAsync()) $clock $LimitMs)
        while (-not $last.done) {
            $line = Wait-RegressionPipeTask ($reader.ReadLineAsync()) $clock $LimitMs
            if ($null -eq $line) { throw 'timing-worker-disconnected' }
            $last = ConvertFrom-Json -InputObject $line -AsHashtable -DateKind String -Depth 24
        }
    } catch [TimeoutException] { $failure = 'timeout' }
    catch { $failure = 'worker-failed' }
    finally {
        if ($process) {
            if ($failure) {
                # Request termination only for the worker we started. Do not wait for exit, descendants, or pipe EOF.
                try { & $RequestStop $process } catch { }
            }
            $process.Dispose()
        }
        if ($pipe) { $pipe.Dispose() }
    }
    return @{ elapsedSeconds=$clock.Elapsed.TotalSeconds; failure=$failure; result=$last }
}

function Invoke-RegressionWatcher([string]$Pwsh, [string[]]$Arguments) {
    $info = [Diagnostics.ProcessStartInfo]::new($Pwsh)
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    foreach ($argument in $Arguments) { $info.ArgumentList.Add($argument) }
    $watcher = [Diagnostics.Process]::Start($info)
    try {
        $errors = $watcher.StandardError.BaseStream.CopyToAsync([Console]::OpenStandardError())
        $summaries = [Collections.Generic.List[string]]::new()
        $source = $watcher.StandardOutput.BaseStream
        $destination = [Console]::OpenStandardOutput()
        $buffer = [byte[]]::new(4096)
        $pending = [Text.StringBuilder]::new()
        while (($count = $source.Read($buffer, 0, $buffer.Length)) -gt 0) {
            $destination.Write($buffer, 0, $count)
            $destination.Flush()
            # WATCH_SUMMARY escapes non-ASCII in the watcher. Forward the original bytes of every line.
            $lines = [Text.Encoding]::ASCII.GetString($buffer, 0, $count).Split("`n")
            [void]$pending.Append($lines[0])
            if ($lines.Length -eq 1) { continue }
            $lines[0] = $pending.ToString()
            [void]$pending.Clear().Append($lines[-1])
            for ($i=0; $i -lt $lines.Length-1; $i++) {
                if ($lines[$i].StartsWith('WATCH_SUMMARY ', [StringComparison]::Ordinal)) { $summaries.Add($lines[$i].Substring(14).TrimEnd("`r")) }
            }
        }
        $tail = $pending.ToString()
        if ($tail.StartsWith('WATCH_SUMMARY ', [StringComparison]::Ordinal)) { $summaries.Add($tail.Substring(14).TrimEnd("`r")) }
        [void]$errors.GetAwaiter().GetResult()
        $watcher.WaitForExit()
        return @{ exitCode=$watcher.ExitCode; summaries=$summaries.ToArray() }
    } finally { $watcher.Dispose() }
}

function Invoke-RegressionGate([string]$Root, [Collections.IDictionary]$Options, [string]$RepoRoot,
    [string]$WatcherScript, [scriptblock]$WorkerCommand, [int]$BeforeLimitMs=10000, [int]$AfterLimitMs=30000,
    [scriptblock]$RequestStop = { param($process) $process.Kill($true) }) {
    $pwsh = (Get-Process -Id $PID).Path
    $attempt = [guid]::NewGuid().ToString()
    $before = [ordered]@{ schemaVersion=1; kind='regression-start'; attemptId=$attempt; outputRoot=$Root; repoRoot=$RepoRoot
        at=[DateTimeOffset]::UtcNow.ToString('o'); rootEmpty=$false; libraryPresent=$null; git=@{ head=$null; state='unknown' }
        # Keep the recorded fallback in sync with watch-unity-run.ps1. The option itself stays omitted.
        maxMinutes=($Options['MaxMinutes'] ?? 240); slotLimits=$null }
    $pre = Invoke-RegressionWorker @{ mode='before'; before=$before } $BeforeLimitMs $pwsh $WorkerCommand $RequestStop
    if ($pre.result['before']) { $before = $pre.result['before'] }
    $arguments = @('-NoProfile','-File',$WatcherScript,'-OutputRoot',$Root,'-Platform','EditMode','-WithGraphics')
    foreach ($name in 'UnityRoot','UnityExe','MaxMinutes') { if ($Options.Keys -contains $name) { $arguments += @("-$name", [string]$Options[$name]) } }
    $watch = Invoke-RegressionWatcher $pwsh $arguments
    $returnedAt = [DateTimeOffset]::UtcNow.ToString('o')
    [Console]::Out.WriteLine("REGRESSION_WATCH_EXIT $($watch.exitCode)")
    [Console]::Out.Flush()

    $post = @{ elapsedSeconds=0; failure=$null; result=@{ status='incomplete'; issue='empty-output-root-unconfirmed' } }
    if ($before.rootEmpty) {
        $after = [ordered]@{ schemaVersion=1; kind='regression-return'; attemptId=$attempt; at=$returnedAt; watchExit=$watch.exitCode
            watchSummaries=$watch.summaries; git=@{ head=$null; state='unknown' }; terminalState=$null; terminalProof=$null; issue=$null }
        $post = Invoke-RegressionWorker @{ mode='after'; before=$before; after=$after } $AfterLimitMs $pwsh $WorkerCommand $RequestStop
    }
    $summary = [ordered]@{ attemptId=$attempt; status=($post.failure ?? $post.result['status']); issue=$post.result['issue']
        beforeStatus=($pre.failure ?? 'complete'); beforeSeconds=$pre.elapsedSeconds; afterSeconds=$post.elapsedSeconds
        rawObservationsSaved=$post.result['rawObservationsSaved']; privateObservationsSaved=$post.result['privateObservationsSaved']
        rawReportSaved=$post.result['rawReportSaved']; historySaved=$post.result['historySaved'] }
    [Console]::Out.WriteLine('REGRESSION_TIMING ' + (ConvertTo-Json -InputObject $summary -Compress))
    return $watch.exitCode
}

if ($MyInvocation.InvocationName -ne '.') {
    $repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
    $worker = Join-Path $PSScriptRoot 'measure-regression-gate.ps1'
    $command = { param($pipe) ". '" + $worker.Replace("'", "''") + "'; Invoke-RegressionTimingWorker '$pipe'" }
    exit (Invoke-RegressionGate ([IO.Path]::GetFullPath($OutputRoot)) $PSBoundParameters $repo (Join-Path $PSScriptRoot 'watch-unity-run.ps1') $command)
}
