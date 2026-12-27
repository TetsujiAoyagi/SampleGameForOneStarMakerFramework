[CmdletBinding()]
param([string]$OutputRoot, [switch]$RecoverLocal, [guid]$AttemptId = [guid]::Empty)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'RegressionGateTiming.psm1')
Import-Module (Join-Path $PSScriptRoot 'Adapters/UnityTestOutput.psm1')
Import-Module (Join-Path $PSScriptRoot 'WatchLauncher.psm1')
Import-Module (Join-Path $PSScriptRoot 'UnityRunSlotPolicy.psm1')

function Get-RegressionHistoryRoot {
    $profileRoot = [Environment]::GetFolderPath([Environment+SpecialFolder]::UserProfile)
    if (-not [IO.Path]::IsPathFullyQualified($profileRoot)) { throw 'history-root-unavailable' }
    Join-Path $profileRoot 'OneStarMaker/RegressionTiming/v1'
}

function Get-RegressionPrivateRoot($Before, [string]$HistoryRoot) {
    if (-not $HistoryRoot) { $HistoryRoot = Get-RegressionHistoryRoot }
    $history = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($HistoryRoot))
    foreach ($path in $Before.outputRoot, $Before.repoRoot) {
        $relative = [IO.Path]::GetRelativePath([IO.Path]::GetFullPath($path), $history)
        $reverse = [IO.Path]::GetRelativePath($history, [IO.Path]::GetFullPath($path))
        foreach ($relation in $relative, $reverse) {
            if (-not [IO.Path]::IsPathRooted($relation) -and $relation -ne '..' -and -not $relation.StartsWith('..\', [StringComparison]::Ordinal)) {
                throw 'history-root-overlaps-run-or-checkout'
            }
        }
    }
    return $history
}

function ConvertTo-RegressionJson($Value) { ConvertTo-Json -InputObject $Value -Depth 24 -Compress }

function ConvertFrom-RegressionJson([string]$Text) {
    $value = ConvertFrom-Json -InputObject $Text -AsHashtable -DateKind String -Depth 24 -NoEnumerate
    if ($value -isnot [Collections.IDictionary]) { throw 'record-not-an-object' }
    return $value
}

function Test-RegressionJson([string]$Left, [string]$Right) {
    [Text.Json.Nodes.JsonNode]::DeepEquals([Text.Json.Nodes.JsonNode]::Parse($Left), [Text.Json.Nodes.JsonNode]::Parse($Right))
}

function Test-RegressionPath($Left, $Right) {
    $Left -is [string] -and $Right -is [string] -and [IO.Path]::IsPathFullyQualified($Left) -and [IO.Path]::IsPathFullyQualified($Right) -and
        [string]::Equals([IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($Left)),
            [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($Right)), [StringComparison]::OrdinalIgnoreCase)
}

function Test-RegressionInt($Value) { $Value -is [int] -or $Value -is [long] }

function Get-RegressionSha([string]$Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }

function Save-RegressionFile([string]$Path, [string]$Json) {
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path))
    $temporary = $Path + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
    $bytes = [Text.Encoding]::UTF8.GetBytes($Json + "`n")
    try {
        [IO.File]::WriteAllBytes($temporary, $bytes)
        try { [IO.File]::Move($temporary, $Path, $false) }
        catch [IO.IOException] {
            if (-not [IO.File]::Exists($Path) -or [Convert]::ToBase64String([IO.File]::ReadAllBytes($Path)) -cne [Convert]::ToBase64String($bytes)) { throw }
        }
    } finally { [IO.File]::Delete($temporary) }
}

function Save-RegressionObservations([string]$Root, $Before, $After) {
    if (-not $Root) { return $false }
    try {
        Save-RegressionFile (Join-Path $Root 'regression-start.json') (ConvertTo-RegressionJson $Before)
        Save-RegressionFile (Join-Path $Root 'regression-return.json') (ConvertTo-RegressionJson $After)
        return $true
    } catch { return $false }
}

function Read-RegressionRunnerLines([string]$Path) {
    try { [IO.File]::ReadAllLines($Path, [Text.UTF8Encoding]::new($false, $true)) }
    catch [Text.DecoderFallbackException] {
        # A runner launched from a Windows console can write in the console's OEM code page.
        [Text.Encoding]::RegisterProvider([Text.CodePagesEncodingProvider]::Instance)
        [IO.File]::ReadAllLines($Path, [Text.Encoding]::GetEncoding([Globalization.CultureInfo]::CurrentCulture.TextInfo.OEMCodePage))
    }
}

function Get-RegressionTerminal([string]$Root, $Before, $After) {
    if ($After.watchExit -notin 0,2 -or $After.watchSummaries.Count -ne 1) { throw 'watch-summary-unconfirmed' }
    $observed = ConvertFrom-RegressionJson $After.watchSummaries[0]
    if (-not (Test-RegressionInt $observed['watchExit']) -or $observed['watchExit'] -ne $After.watchExit -or
        $observed['launcherExited'] -isnot [bool] -or -not $observed['launcherExited'] -or
        $observed['stepPresent'] -isnot [bool] -or -not $observed['stepPresent'] -or
        -not $observed.Contains('stepReadError') -or $null -ne $observed['stepReadError']) { throw 'watch-completion-unconfirmed' }
    if (-not (Test-RegressionPath $observed['outputRoot'] $Before.outputRoot) -or -not (Test-RegressionPath $observed['repoRoot'] $Before.repoRoot) -or
        $observed['filter'] -cne '' -or $observed['platform'] -cne 'EditMode') { throw 'watch-context-mismatch' }
    $childPath = $observed['runDirectory']
    if ($childPath -isnot [string] -or -not [IO.Path]::IsPathFullyQualified($childPath)) { throw 'run-directory-unconfirmed' }
    $child = [IO.Path]::GetFileName($childPath)
    if ($child -cnotmatch '^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$' -or
        -not (Test-RegressionPath $childPath (Join-Path $Before.outputRoot $child))) { throw 'run-directory-mismatch' }
    $sourceNames = @('watch-summary.json', 'launcher.json', 'runner-stdout.txt', "$child/step.json")
    $sources = [ordered]@{}
    foreach ($name in $sourceNames) { $sources[$name] = Get-RegressionSha (Join-Path $Root $name) }
    $watchText = [IO.File]::ReadAllText((Join-Path $Root 'watch-summary.json'))
    if (-not (Test-RegressionJson $watchText $After.watchSummaries[0])) { throw 'watch-summary-mismatch' }
    $launcher = Read-WatchLauncherStatus ([IO.File]::ReadAllText((Join-Path $Root 'launcher.json')))
    if ($null -eq $launcher -or $launcher.state -cne 'exited' -or $null -eq $launcher.runnerPid -or $null -eq $launcher.runnerExitCode -or
        $observed['launcherState'] -cne 'exited' -or -not (Test-RegressionInt $observed['launcherExitCode']) -or
        -not (Test-RegressionInt $observed['runnerExitCode']) -or $observed['launcherExitCode'] -ne $launcher.runnerExitCode -or
        $observed['runnerExitCode'] -ne $launcher.runnerExitCode -or ($null -ne $observed['runnerPid'] -and
            (-not (Test-RegressionInt $observed['runnerPid']) -or $observed['runnerPid'] -ne $launcher.runnerPid))) { throw 'launcher-mismatch' }
    $markers = [Collections.Generic.List[string]]::new()
    $lastSlot = $null
    foreach ($line in (Read-RegressionRunnerLines (Join-Path $Root 'runner-stdout.txt'))) {
        if ($line.StartsWith('UNITY_TEST_RESULT ', [StringComparison]::Ordinal)) { $markers.Add($line.Substring(18)) }
        if ($line.StartsWith('UNITY_RUN_SLOT ', [StringComparison]::Ordinal)) { $lastSlot = $line.Substring(15) }
    }
    if ($markers.Count -ne 1 -or -not (Test-RegressionPath $markers[0] (Join-Path $childPath 'step.json'))) { throw 'step-marker-mismatch' }
    $step = ConvertFrom-RegressionJson ([IO.File]::ReadAllText((Join-Path $Root "$child/step.json")))
    if ($step['schemaVersion'] -ne 1 -or $step['recordKind'] -cne 'unity-test-step' -or $step['invocationId'] -cne $child -or
        -not (Test-RegressionInt $step['exitCode']) -or $step['exitCode'] -ne $launcher.runnerExitCode -or
        -not (Test-RegressionInt $observed['stepExitCode']) -or $step['exitCode'] -ne $observed['stepExitCode'] -or
        $step['status'] -cnotin 'passed','failed' -or $step['status'] -cne $observed['stepStatus'] -or
        -not (Test-RegressionPath $step['cwd'] $Before.repoRoot) -or -not (Test-RegressionPath $step['projectPath'] (Join-Path $Before.repoRoot 'unity')) -or
        $step['platform'] -cne 'EditMode' -or $step['filter'] -cne '') { throw 'step-context-mismatch' }
    $preflight = $step['kind'] -ceq 'preflight' -and $step['name'] -cin 'run-slot','path-budget' -and $step['status'] -ceq 'failed' -and $step['exitCode'] -eq 1
    if (-not $preflight -and ($step['kind'] -cne 'test' -or $step['name'] -cne 'unity-tests' -or
        $step['withGraphics'] -isnot [bool] -or -not $step['withGraphics'] -or -not (Test-RegressionInt ($step['process'] ?? @{})['exitCode']))) {
        throw 'unity-exit-unconfirmed'
    }
    if ($observed['forcedStop'] -isnot [bool] -or $observed['xmlComplete'] -isnot [bool]) { throw 'watch-flags-unconfirmed' }
    $knownStall = $false
    if ($observed['forcedStop'] -and $observed['xmlComplete'] -and $observed['stopConfirmed'] -is [bool] -and $observed['stopConfirmed'] -and
        $observed['runnerExitedAfterStop'] -is [bool] -and $observed['runnerExitedAfterStop'] -and
        (Test-RegressionPath $observed['stallNote'] (Join-Path $childPath 'stall-note.json'))) {
        try {
            $notePath = Join-Path $Root "$child/stall-note.json"
            $note = ConvertFrom-RegressionJson ([IO.File]::ReadAllText($notePath))
            $knownStall = $note['kind'] -ceq 'forced-stop-after-xml-complete' -and $note['state'] -ceq 'stopped' -and
                $note['parentRunnerPid'] -eq $launcher.runnerPid -and (Test-RegressionInt $note['terminateReturn']) -and $note['terminateReturn'] -eq 0 -and
                $note['runnerExitedAfterStop'] -is [bool] -and $note['runnerExitedAfterStop'] -and
                $observed['xmlCompletedAt'] -is [string] -and $note['xmlCompletedAt'] -ceq $observed['xmlCompletedAt']
            $sources["$child/stall-note.json"] = Get-RegressionSha $notePath
        } catch { }
    }
    return @{ Child=$child; Watch=$observed; Step=$step; RunnerPid=$launcher.runnerPid; LastSlot=$lastSlot; Preflight=$preflight; KnownStall=$knownStall; Proof=$sources }
}

function Read-RegressionSlot([string]$Root, $Before, $Terminal) {
    $path = Join-Path $Root "$($Terminal.Child)/run-slot.json"
    $raw = [IO.File]::ReadAllText($path)
    $record = Read-UnityRunSlotRecord $raw
    if ($null -eq $record) { throw 'slot-unreadable' }
    $last = $Terminal.LastSlot
    $identity = (ConvertFrom-RegressionJson $raw)['self']
    if (-not $last -or -not (Test-RegressionJson $last $raw) -or $identity -isnot [Collections.IDictionary] -or
        -not (Test-RegressionInt $identity['runnerPid']) -or $identity['runnerPid'] -ne $Terminal.RunnerPid -or
        -not (Test-RegressionPath $identity['checkoutRoot'] $Before.repoRoot) -or $identity['platform'] -cne $Terminal.Step['platform'] -or
        $identity['filter'] -cne $Terminal.Step['filter'] -or $identity['withGraphics'] -isnot [bool] -or -not $identity['withGraphics']) { throw 'slot-identity-mismatch' }
    $summary = Get-UnityWatchSlotSummary $record
    $observed = $Terminal.Watch['slot']
    foreach ($key in @($summary.Keys)) {
        if ($null -eq $observed -or -not $observed.Contains($key) -or (ConvertTo-RegressionJson $summary[$key]) -cne (ConvertTo-RegressionJson $observed[$key])) { $summary[$key] = $null }
    }
    if (-not (Test-RegressionInt $summary['maxRuns']) -or $summary['maxRuns'] -notin 1,2) { $summary['maxRuns'] = $null }
    return $summary
}

function Get-RegressionReport([string]$Root, $Before, $After, $Terminal, [string]$ObservationRoot) {
    $sources = [ordered]@{}
    foreach ($name in $Terminal.Proof.Keys) { $sources[$name] = $Terminal.Proof[$name] }
    # For local recovery these are the exact bytes that will be published in raw, even if raw was unwritable.
    $sources['regression-start.json'] = Get-RegressionSha (Join-Path $ObservationRoot 'regression-start.json')
    $sources['regression-return.json'] = Get-RegressionSha (Join-Path $ObservationRoot 'regression-return.json')
    $issues = [Collections.Generic.List[string]]::new()
    $xml = $null
    $slot = $null
    if (-not $Terminal.Preflight -and $Terminal.Watch['xmlComplete']) {
        $child = $Terminal.Child
        $output = [pscustomobject]@{ XmlPath=(Join-Path $Root "$child/results.xml"); LogPath=(Join-Path $Root "$child/unity.log") }
        $raw = Read-UnityTestOutput $output
        if ($raw.Failure.Count -ne 0 -or $raw.LogHash -cne $Terminal.Step['logHash']) { $issues.Add('xml-log-unavailable-or-hash-mismatch') }
        else {
            $sources["$child/results.xml"] = Get-RegressionSha $output.XmlPath
            $sources["$child/unity.log"] = Get-RegressionSha $output.LogPath
            try { $xml = Get-RegressionXmlTiming $raw.XmlText } catch { $issues.Add('xml-invalid') }
            if ($null -ne $xml -and -not $xml.countsMatch) { $issues.Add('xml-counts-mismatch') }
        }
        try {
            $slot = Read-RegressionSlot $Root $Before $Terminal
            $sources["$child/run-slot.json"] = Get-RegressionSha (Join-Path $Root "$child/run-slot.json")
        } catch { $issues.Add('slot-unavailable-or-mismatch') }
    } elseif (-not $Terminal.Preflight) { $issues.Add('xml-not-observed-complete') }
    New-RegressionTimingReport $Before $After $Terminal $xml $slot $sources $issues.ToArray()
}

function Read-RegressionObservations([string]$Root, [guid]$Id) {
    $before = ConvertFrom-RegressionJson ([IO.File]::ReadAllText((Join-Path $Root 'regression-start.json')))
    $after = ConvertFrom-RegressionJson ([IO.File]::ReadAllText((Join-Path $Root 'regression-return.json')))
    if ($before['schemaVersion'] -ne 1 -or $after['schemaVersion'] -ne 1 -or $before['kind'] -cne 'regression-start' -or
        $after['kind'] -cne 'regression-return' -or $before['attemptId'] -cnotmatch '^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$' -or
        $before['attemptId'] -cne $after['attemptId'] -or ($Id -ne [guid]::Empty -and $before['attemptId'] -cne $Id.ToString()) -or
        $before['rootEmpty'] -isnot [bool] -or -not $before['rootEmpty'] -or $after['terminalState'] -cne 'confirmed') { throw 'observations-not-confirmed' }
    return @{ Before=$before; After=$after }
}

function Invoke-RegressionReanalysis([string]$Root, [bool]$Recover, [guid]$Id, [string]$HistoryRoot) {
    $observations = if ($Recover) { Join-Path $HistoryRoot "pending/$Id" } else { $Root }
    $records = Read-RegressionObservations $observations $Id
    $before = $records.Before
    $after = $records.After
    if ($Recover) {
        if (-not (Test-RegressionPath $before.outputRoot $Root)) { throw 'recovery-root-mismatch' }
        $HistoryRoot = Get-RegressionPrivateRoot $before $HistoryRoot
    }
    $terminal = Get-RegressionTerminal $Root $before $after
    if (-not (Test-RegressionJson (ConvertTo-RegressionJson $terminal.Proof) (ConvertTo-RegressionJson $after['terminalProof']))) { throw 'terminal-proof-mismatch' }
    $analysis = Get-RegressionReport $Root $before $after $terminal $observations
    $report = ConvertTo-RegressionJson $analysis
    if ($Recover) {
        if ($analysis.issues -contains 'xml-log-unavailable-or-hash-mismatch' -or $analysis.issues -contains 'slot-unavailable-or-mismatch') {
            throw 'recovery-source-mismatch'
        }
        if (-not (Save-RegressionObservations $Root $before $after)) { throw 'raw-observations-not-saved' }
        Save-RegressionFile (Join-Path $Root 'regression-timing.json') $report
        Save-RegressionFile (Join-Path $HistoryRoot "$Id.json") $report
    }
    return $report
}

function Get-RegressionGit([string]$RepoRoot) {
    $head = $null
    $state = 'unknown'
    try {
        $commit = & git -C $RepoRoot rev-parse HEAD 2>$null
        if ($LASTEXITCODE -eq 0 -and $commit -cmatch '^[0-9a-f]{40}$') {
            $head = $commit
            $status = & git -C $RepoRoot --no-optional-locks status --porcelain=v1 --untracked-files=normal 2>$null
            if ($LASTEXITCODE -eq 0) { $state = if ($status) { 'dirty' } else { 'clean' } }
        }
    } catch { }
    return [ordered]@{ head=$head; state=$state }
}

function Invoke-RegressionTimingWorker([string]$Pipe, [string]$HistoryRoot, [scriptblock]$BeforeAnalysis = {}, [scriptblock]$BeforePrivateStart = {}) {
    $connection = [IO.Pipes.NamedPipeClientStream]::new('.', $Pipe, [IO.Pipes.PipeDirection]::InOut)
    try {
        $connection.Connect(5000)
        $reader = [IO.StreamReader]::new($connection)
        $writer = [IO.StreamWriter]::new($connection, [Text.UTF8Encoding]::new($false))
        $writer.AutoFlush = $true
        $request = ConvertFrom-RegressionJson $reader.ReadLine()
        $before = $request.before
        if ($request.mode -ceq 'before') {
            # A failed enumeration cannot establish an empty root. Do not create any records then.
            try { $before.rootEmpty = @([IO.Directory]::GetFileSystemEntries($before.outputRoot)).Count -eq 0 }
            catch [IO.DirectoryNotFoundException] { $before.rootEmpty = $true }
            catch { $before.rootEmpty = $false }
            if ($before.rootEmpty) {
                try { $before.libraryPresent = (Get-Item -LiteralPath (Join-Path $before.repoRoot 'unity/Library') -ErrorAction Stop).PSIsContainer }
                catch [System.Management.Automation.ItemNotFoundException] { $before.libraryPresent = $false }
                catch { }
            }
            $limits = Get-UnityRunSlotLimits
            $before.slotLimits = [ordered]@{ waitLimitMinutes=$limits.WaitLimitMinutes; xmlGraceSeconds=$limits.XmlGraceSeconds }
            $writer.WriteLine((ConvertTo-RegressionJson @{ before=$before; done=$false }))
            $before.git = Get-RegressionGit $before.repoRoot
            $writer.WriteLine((ConvertTo-RegressionJson @{ before=$before; done=$false }))
            $privateSaved = $false
            if ($before.rootEmpty) {
                try {
                    $HistoryRoot = Get-RegressionPrivateRoot $before $HistoryRoot
                    & $BeforePrivateStart
                    Save-RegressionFile (Join-Path $HistoryRoot "pending/$($before.attemptId)/regression-start.json") (ConvertTo-RegressionJson $before)
                    $privateSaved = $true
                } catch { }
            }
            $writer.WriteLine((ConvertTo-RegressionJson @{ before=$before; done=$true; privateStartSaved=$privateSaved }))
            return
        }

        $after = $request.after
        $after.git = Get-RegressionGit $before.repoRoot
        $after.terminalState = if ($after.watchExit -in 0,2,3,4,5,6) { 'pending' } else { 'incomplete' }
        $terminal = $null
        if ($after.watchExit -in 0,2) {
            try { $terminal = Get-RegressionTerminal $before.outputRoot $before $after }
            catch { $after.issue = Get-RegressionIssue $_.Exception.Message 'terminal-evidence-unconfirmed' }
        }
        if ($after.watchExit -notin 0,2) { $after.issue = 'watcher-exit-without-terminal-proof' }
        if ($null -ne $terminal) { $after.terminalState = 'confirmed'; $after.terminalProof = $terminal.Proof }
        $rawSaved = $null -ne $terminal -and (Save-RegressionObservations $before.outputRoot $before $after)
        $pending = $null
        try {
            $HistoryRoot = Get-RegressionPrivateRoot $before $HistoryRoot
            $pending = Join-Path $HistoryRoot "pending/$($before.attemptId)"
        } catch { $HistoryRoot = $null }
        $privateSaved = Save-RegressionObservations $pending $before $after
        $writer.WriteLine((ConvertTo-RegressionJson @{ done=$false; rawObservationsSaved=$rawSaved; privateObservationsSaved=$privateSaved }))
        $status = $after.terminalState
        $historySaved = $false
        $reportSaved = $false
        if ($null -ne $terminal -and ($rawSaved -or $privateSaved)) {
            & $BeforeAnalysis
            $observations = if ($rawSaved) { $before.outputRoot } else { $pending }
            $report = ConvertTo-RegressionJson (Get-RegressionReport $before.outputRoot $before $after $terminal $observations)
            try {
                if ($rawSaved) {
                    Save-RegressionFile (Join-Path $before.outputRoot 'regression-timing.json') $report
                    $reportSaved = $true
                    if ($HistoryRoot) {
                        Save-RegressionFile (Join-Path $HistoryRoot "$($before.attemptId).json") $report
                        $historySaved = $true
                    }
                }
            } catch { }
            if ($historySaved -and $privateSaved) {
                try {
                    [IO.File]::Delete((Join-Path $pending 'regression-start.json'))
                    [IO.File]::Delete((Join-Path $pending 'regression-return.json'))
                    [IO.Directory]::Delete($pending)
                } catch { }
            }
        }
        if ($status -ceq 'confirmed') { $status = if ($reportSaved) { 'measured' } else { 'save-failed' } }
        $writer.WriteLine((ConvertTo-RegressionJson @{ done=$true; status=$status; rawObservationsSaved=$rawSaved; privateObservationsSaved=$privateSaved
            rawReportSaved=$reportSaved; historySaved=$historySaved; issue=$after.issue }))
    } finally { $connection.Dispose() }
}

function Get-RegressionIssue([string]$Message, [string]$Fallback) {
    if ($Message -cmatch '^[a-z]+(?:-[a-z]+)+$') { return $Message }
    return $Fallback
}

if ($MyInvocation.InvocationName -ne '.') {
    try {
        if (-not $OutputRoot -or ([bool]$RecoverLocal -ne ($AttemptId -ne [guid]::Empty))) { throw 'invalid-measurement-arguments' }
        $root = [IO.Path]::GetFullPath($OutputRoot)
        $history = if ($RecoverLocal) { Get-RegressionHistoryRoot }
        Invoke-RegressionReanalysis $root ([bool]$RecoverLocal) $AttemptId $history
    } catch {
        # Untrusted raw can contain paths and arbitrary runner text. Never echo parser or I/O exception details.
        $reason = Get-RegressionIssue $_.Exception.Message 'record-missing-or-unreadable'
        ConvertTo-RegressionJson @{ schemaVersion=1; status='incomplete'; reason=$reason }
        exit 1
    }
}
