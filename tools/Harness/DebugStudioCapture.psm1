# DebugStudio を受け手にする scenario の共通部分: 待ち受けの占有の確認、保存の末尾の回収、CLI の呼び出し、終了の要求。
# 記録の値を読んで判定する code は置かない（各 driver か、記録を読む側が持つ）。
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

Export-ModuleMember -Function Invoke-StatsCli, Get-StatsListenerSnapshot, Get-StatsListenerState, Wait-StatsListeners,
    Close-StatsHelper, Get-StatsOffsets, Save-StatsRollingTail
