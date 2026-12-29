Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-RegressionFingerprint([string]$Text) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($Text))).ToLowerInvariant()
}

function Get-RegressionNumber($Value) {
    $number = 0.0
    if ([double]::TryParse(([string]$Value), [Globalization.NumberStyles]::Float,
        [Globalization.CultureInfo]::InvariantCulture, [ref]$number) -and [double]::IsFinite($number) -and $number -ge 0) { $number }
}

function Get-RegressionTimestamp($Value) {
    $time = [DateTimeOffset]::MinValue
    if ($Value -is [string] -and $Value -match '^\d{4}-\d\d-\d\d[T ]\d\d:\d\d:\d\d' -and
        [DateTimeOffset]::TryParse($Value, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AssumeUniversal, [ref]$time)) { $time.ToUniversalTime() }
}

function Get-RegressionDelta($Start, $End) {
    $from = Get-RegressionTimestamp $Start
    $to = Get-RegressionTimestamp $End
    if ($null -ne $from -and $null -ne $to -and $to -ge $from) { ($to - $from).TotalSeconds }
}

function Get-RegressionDisplayName([string]$Name, [string]$Kind) {
    # Parameter strings can contain URLs or paths. Only accept identifier-shaped source names.
    $pattern = switch ($Kind) {
        Assembly { '^[\p{L}\p{N}_][\p{L}\p{N}_.-]*$' }
        Fixture { '^[\p{L}_][\p{L}\p{N}_.+`]*$' }
        Leaf { '^[\p{L}_][\p{L}\p{N}_`]*$' }
    }
    if ($Name -cmatch $pattern) { $Name }
}

function Get-RegressionXmlTiming([string]$Text) {
    $settings = [Xml.XmlReaderSettings]::new()
    $settings.DtdProcessing = [Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [Xml.XmlReader]::Create([IO.StringReader]::new($Text), $settings)
    try {
        $document = [Xml.XmlDocument]::new()
        $document.XmlResolver = $null
        $document.Load($reader)
    } finally { $reader.Dispose() }
    $root = $document.DocumentElement
    if ($root.get_Name() -cne 'test-run') { throw 'unexpected-xml-root' }

    $groups = [Collections.Generic.Dictionary[Xml.XmlNode, object]]::new()
    $occurrences = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    $identities = [Collections.Generic.List[object]]::new()
    $ranked = [Collections.Generic.List[object]]::new()
    $assemblies = [Collections.Generic.List[object]]::new()
    $fixtures = [Collections.Generic.List[object]]::new()
    $counts = [ordered]@{ total=0; passed=0; failed=0; skipped=0; inconclusive=0; executed=0 }
    $identityComplete = $true
    foreach ($node in $root.SelectNodes('.//test-suite[@type="Assembly" or @type="TestFixture"] | .//test-case')) {
        $assembly = $node.SelectSingleNode('ancestor-or-self::test-suite[@type="Assembly"][1]')
        $assemblyIdentity = if ($assembly) { $assembly.GetAttribute('fullname') } else { '' }
        $assemblyDisplay = if ($assembly) { Get-RegressionDisplayName (($assembly.GetAttribute('name') -split '[/\\]')[-1]) Assembly }
        $full = $node.GetAttribute('fullname')
        $key = ConvertTo-Json -InputObject @($assemblyIdentity, $full) -Compress
        $duration = Get-RegressionNumber $node.GetAttribute('duration')
        if ($node.get_Name() -ceq 'test-suite') {
            $isAssembly = $node.GetAttribute('type') -ceq 'Assembly'
            $name = if ($isAssembly) { $assemblyDisplay } else { Get-RegressionDisplayName (($full -split '\(', 2)[0]) Fixture }
            $group = [ordered]@{ keySha256=(Get-RegressionFingerprint $key); name=$name; assembly=$assemblyDisplay
                wallSeconds=$duration; executedLeafCount=0; timedLeafCount=0; executedLeafSeconds=$null }
            $groups.Add($node, $group)
            if ($isAssembly) { $assemblies.Add($group) } else { $fixtures.Add($group) }
            continue
        }
        $result = $node.GetAttribute('result')
        if ($result -cnotin @('Passed','Failed','Skipped','Inconclusive')) { throw 'unknown-leaf-result' }
        $counts.total++
        $counts[$result.ToLowerInvariant()]++
        if (-not $assemblyIdentity -or -not $full) { $identityComplete = $false }
        $identities.Add(@{ Assembly=$assemblyIdentity; Full=$full; Result=$result; Key=$key })
        $appearance = 0
        [void]$occurrences.TryGetValue($key, [ref]$appearance)
        $occurrences[$key] = ++$appearance
        if ($result -ceq 'Skipped') { continue }
        $counts.executed++
        foreach ($parent in $node.SelectNodes('ancestor::test-suite[@type="Assembly" or @type="TestFixture"]')) {
            $group = $groups[$parent]
            $group.executedLeafCount++
            if ($null -ne $duration) { $group.timedLeafCount++; $group.executedLeafSeconds += $duration }
        }
        if ($null -ne $duration) {
            $method = Get-RegressionDisplayName (($node.GetAttribute('methodname') -split '\(', 2)[0]) Leaf
            $type = Get-RegressionDisplayName (($node.GetAttribute('classname') -split '\(', 2)[0]) Fixture
            $ranked.Add(@{ Assembly=$assemblyIdentity; Full=$full; Appearance=$appearance; Duration=$duration; Value=[ordered]@{
                keySha256=(Get-RegressionFingerprint $key); occurrence=$appearance; assembly=$assemblyDisplay; type=$type
                method=$method; result=$result; seconds=$duration } })
        }
    }
    $ranked.Sort([Comparison[object]]{
        param($left, $right)
        $cmp = $right.Duration.CompareTo($left.Duration)
        if ($cmp -eq 0) { $cmp = [StringComparer]::Ordinal.Compare($left.Assembly, $right.Assembly) }
        if ($cmp -eq 0) { $cmp = [StringComparer]::Ordinal.Compare($left.Full, $right.Full) }
        if ($cmp -eq 0) { $cmp = $left.Appearance.CompareTo($right.Appearance) }
        return $cmp
    })
    $countsMatch = $true
    foreach ($name in 'total','passed','failed','skipped','inconclusive') {
        $attribute = $root.GetAttribute($name)
        if ($attribute -cnotmatch '^\d+$' -or $attribute -cne [string]$counts[$name]) { $countsMatch = $false }
    }
    $incompleteDetail = $false
    foreach ($group in $groups.Values) {
        if ($group.timedLeafCount -ne $group.executedLeafCount) { $group.executedLeafSeconds = $null; $incompleteDetail = $true }
        if ($null -eq $group.wallSeconds) { $incompleteDetail = $true }
    }
    $identities.Sort([Comparison[object]]{
        param($left, $right)
        $cmp = [StringComparer]::Ordinal.Compare($left.Assembly, $right.Assembly)
        if ($cmp -eq 0) { $cmp = [StringComparer]::Ordinal.Compare($left.Full, $right.Full) }
        if ($cmp -eq 0) { $cmp = [StringComparer]::Ordinal.Compare($left.Result, $right.Result) }
        return $cmp
    })
    $testSet = if ($identityComplete) { Get-RegressionFingerprint (($identities | ForEach-Object { $_.Key }) -join "`n") }
    $resultSet = if ($identityComplete) {
        Get-RegressionFingerprint (@(foreach ($identity in $identities) {
            ConvertTo-Json -InputObject @($identity.Assembly, $identity.Full, $identity.Result) -Compress
        }) -join "`n")
    }
    $rootResult = $root.GetAttribute('result')
    return [ordered]@{
        startedAt=$root.GetAttribute('start-time'); endedAt=$root.GetAttribute('end-time'); durationSeconds=(Get-RegressionNumber $root.GetAttribute('duration'))
        rootResult=$(if ($rootResult -cin 'Passed','Failed','Skipped','Inconclusive') { $rootResult })
        passed=($countsMatch -and $rootResult -ceq 'Passed' -and $counts.passed -gt 0 -and $counts.failed -eq 0 -and $counts.inconclusive -eq 0)
        counts=$counts; countsMatch=$countsMatch; incompleteDetail=$incompleteDetail
        testSetSha256=$testSet; leafResultsSha256=$resultSet
        assemblies=$assemblies.ToArray(); fixtures=$fixtures.ToArray()
        longestLeaves=@(for ($i=0; $i -lt [Math]::Min(20, $ranked.Count); $i++) { $ranked[$i].Value })
    }
}

function New-RegressionTimingReport($Before, $After, $Terminal, $Xml, $Slot, $Sources, [string[]]$InputIssues) {
    $issues = [Collections.Generic.List[string]]::new()
    foreach ($issue in $InputIssues) { $issues.Add($issue) }
    $watch = $Terminal.Watch
    $step = $Terminal.Step
    $process = $step['process'] ?? @{}
    $unity = $step['unity'] ?? @{}
    $Xml = $Xml ?? @{}
    $Slot = $Slot ?? @{}
    if ($Xml['incompleteDetail']) { $issues.Add('suite-or-leaf-duration-unavailable-or-invalid') }
    $version = if ($unity['executableVersion'] -cmatch '^\d+(?:\.\d+){1,3}(?:[a-z]\d+)?$') { $unity['executableVersion'] }
    if (-not $version) { $issues.Add('unity-executable-version-unavailable') }
    $executable = $null
    if ($unity['executablePath'] -is [string] -and [IO.Path]::IsPathFullyQualified($unity['executablePath'])) {
        $executable = Get-RegressionFingerprint ([IO.Path]::GetFullPath($unity['executablePath']).ToUpperInvariant())
    }
    $git = [ordered]@{}
    foreach ($boundary in 'before','after') {
        $observation = if ($boundary -eq 'before') { $Before['git'] } else { $After['git'] }
        if ($observation -isnot [Collections.IDictionary]) { $observation = @{} }
        $git[$boundary] = [ordered]@{
            head=$(if ($observation['head'] -cmatch '^[0-9a-f]{40}$') { $observation['head'] })
            state=$(if ($observation['state'] -cin 'clean','dirty') { $observation['state'] } else { 'unknown' })
        }
    }
    $head = if ($git.before.head -ceq $git.after.head) { $git.before.head }
    $clean = $head -and $git.before.state -ceq 'clean' -and $git.after.state -ceq 'clean'
    if (-not $clean) { $issues.Add('head-or-clean-check-unconfirmed') }
    $runner = Get-RegressionNumber $step['durationMs']
    $unityDuration = Get-RegressionNumber ($step['timing'] ?? @{})['processDurationMs']
    if ($null -ne $runner) { $runner /= 1000 }
    if ($null -ne $unityDuration) { $unityDuration /= 1000 }
    $clockOrder = $null -ne (Get-RegressionDelta $process['startedAt'] $process['endedAt'])
    $xmlOrder = $null -ne (Get-RegressionDelta $Xml['startedAt'] $Xml['endedAt'])
    $seconds = [ordered]@{
        watcher=(Get-RegressionDelta $watch['startedAt'] $watch['endedAt']); runner=$runner; slotWait=(Get-RegressionNumber $Slot['waitedSeconds'])
        unityProcess=$unityDuration; processToXmlStart=$(if ($clockOrder -and $xmlOrder) { Get-RegressionDelta $process['startedAt'] $Xml['startedAt'] })
        xmlRoot=$Xml['durationSeconds']; xmlEndToProcessExit=$(if ($clockOrder -and $xmlOrder) { Get-RegressionDelta $Xml['endedAt'] $process['endedAt'] })
        processExitToWatcherEnd=$(if ($clockOrder) { Get-RegressionDelta $process['endedAt'] $watch['endedAt'] })
        outsideXmlDurationDifference=$(if ($null -ne $unityDuration -and $null -ne $Xml['durationSeconds'] -and $unityDuration -ge $Xml['durationSeconds']) { $unityDuration - $Xml['durationSeconds'] })
    }
    foreach ($name in $seconds.Keys) { if ($null -eq $seconds[$name]) { $issues.Add("timing-unavailable-or-invalid:$name") } }
    $limits = $Before['slotLimits'] ?? @{}
    $conditions = [ordered]@{ unityVersion=$version; executablePathSha256=$executable; withGraphics=$true; platform='EditMode'
        testSetSha256=$Xml['testSetSha256']; leafResultsSha256=$Xml['leafResultsSha256']; libraryPresent=$Before.libraryPresent
        maxMinutes=$Before.maxMinutes; slotMaxRuns=$Slot['maxRuns']; slotWaitLimitMinutes=$limits['waitLimitMinutes']; slotXmlGraceSeconds=$limits['xmlGraceSeconds'] }
    $conditionsKnown = $conditions.Values -notcontains $null
    if (-not $conditionsKnown) { $issues.Add('comparison-conditions-incomplete') }
    if ($watch.watchExit -ne 0) { $issues.Add('watcher-abnormal-exit') }
    $exitClass = if ($Terminal.Preflight) { 'preflight' } elseif ($Terminal.KnownStall) { 'known-stall' }
        elseif ($watch.forcedStop) { 'forced-stop' } elseif ($process['exitCode'] -eq 0) { 'natural' } else { 'nonzero-unity-exit' }
    $normal = $exitClass -ceq 'natural' -and $watch.watchExit -eq 0 -and $step.status -ceq 'passed' -and $step.exitCode -eq 0 -and $Xml['passed'] -eq $true
    if (-not $normal) { $issues.Add('normal-success-unconfirmed') }
    $candidate = $clean -and $normal -and $conditionsKnown -and $issues.Count -eq 0
    return [ordered]@{
        schemaVersion=1; attemptId=$Before.attemptId; runnerInvocationId=$step.invocationId; head=$head
        git=$git; exitClass=$exitClass; watchExit=$watch.watchExit
        runnerExit=$step.exitCode; runnerStatus=$step.status; unityExit=$process['exitCode']; conditions=$conditions
        watcherUnityProcessesAtStart=$(if ($watch['unityAtStart'] -is [array]) { $watch['unityAtStart'].Count }); slotEditorsSeen=$Slot['editorsSeen']
        timestamps=[ordered]@{ wrapperStartedAt=(Get-RegressionTimestamp $Before.at); watcherReturnedAt=(Get-RegressionTimestamp $After.at); watcherStartedAt=(Get-RegressionTimestamp $watch['startedAt'])
            watcherEndedAt=(Get-RegressionTimestamp $watch['endedAt']); processStartedAt=(Get-RegressionTimestamp $process['startedAt'])
            processExitConfirmedAt=(Get-RegressionTimestamp $process['endedAt']); xmlStartedAt=(Get-RegressionTimestamp $Xml['startedAt'])
            xmlEndedAt=(Get-RegressionTimestamp $Xml['endedAt']); xmlClosedTagObservedAt=(Get-RegressionTimestamp $watch['xmlCompletedAt']) }
        seconds=$seconds; xmlRootResult=$Xml['rootResult']; counts=$Xml['counts']; assemblies=$Xml['assemblies']; fixtures=$Xml['fixtures']; longestLeaves=$Xml['longestLeaves']
        comparison=[ordered]@{ eligibleInOriginHistory=$candidate; conditionSha256=$(if ($candidate) { Get-RegressionFingerprint (ConvertTo-Json -InputObject $conditions -Compress) }) }
        issues=$issues.ToArray(); sources=$Sources
    }
}

Export-ModuleMember -Function Get-RegressionFingerprint, Get-RegressionXmlTiming, New-RegressionTimingReport
