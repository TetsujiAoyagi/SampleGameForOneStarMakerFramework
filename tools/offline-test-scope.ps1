#requires -Version 7.0
[CmdletBinding()]
param(
    [string]$EventName = $env:EVENT_NAME,
    [string]$ExpectedSha = $env:EXPECTED_SHA,
    [string]$PullRequestHead = $env:PR_HEAD,
    [string]$PushBefore = $env:PUSH_BEFORE,
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot),
    [switch]$PrintHarnessDigest,
    [switch]$PrintHarnessInputs,
    [switch]$CheckOutputs
)

. (Join-Path $PSScriptRoot 'offline-test-inputs.ps1')

function Invoke-ScopeGit {
    param([string]$Root, [string[]]$Arguments, [switch]$AcceptInvalidUtf8)

    $start = [Diagnostics.ProcessStartInfo]::new('git')
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.Environment['GIT_NO_REPLACE_OBJECTS'] = '1'
    foreach ($argument in (@('-C', $Root) + $Arguments)) { $start.ArgumentList.Add($argument) }
    $process = [Diagnostics.Process]::Start($start)
    $buffer = [IO.MemoryStream]::new()
    try {
        $stderr = $process.StandardError.ReadToEndAsync()
        $process.StandardOutput.BaseStream.CopyTo($buffer)
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw "git $($Arguments[0]) failed: $($stderr.GetAwaiter().GetResult().Trim())" }
        return [Text.UTF8Encoding]::new($false, -not $AcceptInvalidUtf8).GetString($buffer.ToArray())
    }
    finally {
        $buffer.Dispose()
        $process.Dispose()
    }
}

function Split-GitRecords {
    param([string]$Text)

    if ($Text.Length -eq 0) { return }
    if ($Text[-1] -ne [char]0) { throw 'Git output is missing the final NUL' }
    return $Text.Substring(0, $Text.Length - 1).Split([char]0)
}

function Get-OfflineChanges {
    param([string]$Root, [string]$Head, [string]$EventName = $env:EVENT_NAME, [string]$PrHead, [string]$Before)

    $sha = '\A[0-9a-f]{40}\z'
    $base = $null
    $parents = @()
    try {
        if ($EventName -ceq 'pull_request') {
            # cat-file reads the actual parents even when a shallow boundary hides them during log traversal.
            $commit = Invoke-ScopeGit $Root @('cat-file', '-p', $Head)
            $header = ($commit -split "\n\n", 2)[0]
            $parents = @([regex]::Matches($header, '(?m)^parent ([0-9a-f]{40})$') | ForEach-Object { $_.Groups[1].Value })
            if ($parents.Count -ne 2 -or $parents[1] -cne $PrHead) { throw 'PR merge parents do not match the event head' }
            $base = $parents[0]
        }
        elseif ($EventName -ceq 'push' -and $Before -cmatch $sha -and $Before -cne ('0' * 40)) {
            $base = $Before
        }
        else { throw 'The event does not supply a usable comparison base' }

        $shallow = (Invoke-ScopeGit $Root @('rev-parse', '--is-shallow-repository')).Trim() -ceq 'true'
        if ($shallow) {
            try { $null = Invoke-ScopeGit $Root @('cat-file', '-e', "$base^{commit}") }
            catch { $null = Invoke-ScopeGit $Root @('fetch', '--no-tags', '--quiet', '--depth=1', 'origin', $base) }
        }
        # The raw two-tree diff retains both rename endpoints and identifies symlink/gitlink changes.
        $records = @(Split-GitRecords (Invoke-ScopeGit $Root @('diff', '--raw', '--no-abbrev', '--no-renames', '--no-ext-diff', '--ignore-submodules=none', '-z', $base, $Head, '--')))
        if ($records.Count % 2 -ne 0) { throw 'Malformed raw Git diff' }
        $paths = @(for ($i = 0; $i -lt $records.Count; $i += 2) {
            if ($records[$i] -cnotmatch '^:(000000|100644|100755) (000000|100644|100755) [a-f0-9]{40} [a-f0-9]{40} [ADMT]$' -or
                $records[$i + 1] -eq '') { throw 'Unsupported file mode or record in Git diff' }
            $records[$i + 1]
        })
        return @{ Paths = $paths; Base = $base; Parents = $parents; Reason = '' }
    }
    catch { return @{ Paths = $null; Base = $base; Parents = $parents; Reason = $_.Exception.Message } }
}

function Get-OfflineInventory {
    param([string]$Root, [string]$Head, [string]$ManifestPath = (Join-Path $Root 'tools/offline-test-matrix.json'))

    $manifest = ConvertFrom-Json -AsHashtable -InputObject ([IO.File]::ReadAllText($ManifestPath))
    if ($manifest -isnot [System.Collections.IDictionary] -or $manifest.schemaVersion -ne 2 -or ($manifest.Keys | Where-Object { $_ -cnotin @('schemaVersion', 'projects', 'harness') }) -or
        $manifest.projects -isnot [System.Collections.IDictionary] -or $manifest.harness -isnot [System.Collections.IDictionary]) {
        throw 'Invalid offline test manifest'
    }
    $harness = $manifest.harness
    $reviewed = $harness.reviewedDigest
    if ($null -ne $reviewed -and ($reviewed -isnot [string] -or $reviewed -cnotmatch '\A[0-9a-f]{64}\z')) {
        throw 'Invalid Harness reviewedDigest'
    }
    if ($harness.Count -ne 2 -or -not $harness.Contains('reviewedDigest') -or -not $harness.Contains('inputs')) {
        throw 'Invalid Harness manifest fields'
    }
    [string[]]$harnessRules = @(Get-ManifestPatterns $harness.inputs)
    if ($harnessRules.Count -eq 0) { throw 'Harness input declaration is empty' }
    $harnessMatch = ConvertTo-PathRegex $harnessRules
    $tracked = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    $projects = [ordered]@{}
    $harnessEntries = [Collections.Generic.SortedDictionary[string, string]]::new([StringComparer]::Ordinal)
    $harnessReadable = $true
    $unsupportedMode = $false
    $tree = Invoke-ScopeGit $Root @('ls-tree', '-r', '-z', $Head) -AcceptInvalidUtf8
    foreach ($record in (Split-GitRecords $tree)) {
        if ($record -cnotmatch '\A([0-9]{6}) (?:blob|commit) ([0-9a-f]{40})\t([\s\S]+)\z') { throw 'Malformed Git tree inventory' }
        $mode, $id, $path = $Matches[1], $Matches[2], $Matches[3]
        $null = $tracked.Add($path)
        if ($mode -notin @('100644', '100755')) { $unsupportedMode = $true }
        if ($path.Contains([char]0xFFFD)) { $harnessReadable = $false }
        if ($harnessMatch.IsMatch($path)) {
            if ($mode -notin @('100644', '100755')) { $harnessReadable = $false }
            $harnessEntries.Add($path, "$mode $id")
        }
        if ($path -notmatch 'OfflineTests\.csproj$') { continue }
        if ($path -cnotmatch '\Atools/([A-Za-z0-9]*OfflineTests)/\1\.csproj\z' -or $mode -notin @('100644', '100755')) {
            throw "Offline test project is outside its naming or placement convention: $path"
        }
        $project = $Matches[1]
        if ($projects.Contains($project)) { throw "Duplicate offline test project: $project" }
        if (-not [IO.File]::Exists((Join-Path $Root $path))) { throw "Offline test project is missing from checkout: $path" }
        $projects.Add($project, $path)
    }
    if ($projects.Count -eq 0) { throw 'No offline test projects found' }

    foreach ($name in $manifest.projects.Keys) {
        if ($name -cnotin $projects.Keys) { throw "Manifest project missing from inventory: $name" }
    }
    $entries = @(foreach ($name in $projects.Keys) {
        $declaration = $manifest.projects[$name]
        if (-not $manifest.projects.Contains($name) -or
            ($declaration -is [System.Collections.IDictionary] -and -not $declaration.Contains('groups'))) {
            @{ project = $name }
            continue
        }
        if ($declaration -isnot [System.Collections.IDictionary] -or $declaration.groups -isnot [array] -or $declaration.groups.Count -eq 0) {
            throw "Invalid matrix groups: $name"
        }
        $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        foreach ($group in $declaration.groups) {
            if ($group -isnot [string] -or $group -cnotmatch '\A[A-Za-z0-9-]+\z' -or -not $seen.Add($group)) {
                throw "Invalid or duplicate matrix group: $name/$group"
            }
            # GitHub uses matrix field order in the generated job name.
            [ordered]@{ project = $name; group = $group }
        }
    })
    if ($entries.Count -gt 256) { throw 'Offline test matrix exceeds 256 jobs' }
    $runtime = @{}
    foreach ($name in $manifest.projects.Keys) {
        $item = $manifest.projects[$name]
        if ($item -isnot [System.Collections.IDictionary] -or -not $item.Contains('runtimeInputs') -or
            ($item.Keys | Where-Object { $_ -cnotin @('runtimeInputs', 'groups') })) { throw "Invalid project declaration: $name" }
        $runtime[$name] = [string[]]@(Get-ManifestPatterns $item.runtimeInputs)
    }

    $digest = $null
    if ($harnessReadable) {
        # NUL delimiters keep declaration, paths and mode/object fields unambiguous.
        [Array]::Sort($harnessRules, [StringComparer]::Ordinal)
        $data = [Text.StringBuilder]::new()
        $null = $data.Append("harness-inputs-v1;ordinal-ignore-case`0")
        foreach ($rule in $harnessRules) { $null = $data.Append($rule).Append([char]0) }
        $null = $data.Append([char]0)
        foreach ($item in $harnessEntries.GetEnumerator()) { $null = $data.Append($item.Key).Append([char]0).Append($item.Value).Append([char]0) }
        $sha256 = [Security.Cryptography.SHA256]::Create()
        try { $digest = [BitConverter]::ToString($sha256.ComputeHash([Text.Encoding]::UTF8.GetBytes($data.ToString()))).Replace('-', '').ToLowerInvariant() }
        finally { $sha256.Dispose() }
    }
    return @{ Entries = $entries; Projects = $projects; Runtime = $runtime; Tracked = $tracked; UnsupportedMode = $unsupportedMode
        HarnessMatch = $harnessMatch; HarnessDigest = $digest; ReviewedDigest = $reviewed
        HarnessRules = $harnessRules; HarnessEntries = $harnessEntries }
}

function Get-OfflineSelection {
    param([string]$Root, $Inventory, $Changes)

    $changed = $Changes.Paths
    $shared = if ($null -eq $changed) { "Diff unavailable: $($Changes.Reason)" }
    elseif ($Inventory.UnsupportedMode) { 'Git tree has symlinks or gitlinks with unreviewed dependencies' }
    else {
        $hit = Find-InputPath $changed (ConvertTo-PathRegex @(
            '.github/workflows/offline-checks.yml', 'tools/offline-test-scope.ps1', 'tools/offline-test-inputs.ps1',
            'tools/offline-test-scope.tests.ps1', 'tools/offline-test-matrix.json', '**/.gitattributes', '.lfsconfig', '.gitmodules',
            'Directory.Build.props', 'Directory.Build.targets', 'Directory.Build.rsp', 'Directory.Packages.props', 'MSBuild.rsp', 'global.json', 'NuGet.config',
            'tools/Directory.Build.props', 'tools/Directory.Build.targets', 'tools/Directory.Build.rsp', 'tools/Directory.Packages.props', 'tools/MSBuild.rsp', 'tools/global.json', 'tools/NuGet.config'))
        if ($hit) { "Shared input changed: $hit" }
    }
    $compiler = if ($null -ne $changed) { Find-InputPath $changed (ConvertTo-PathRegex @('**/.editorconfig', '**/.globalconfig')) }
    $reasons = [ordered]@{}
    foreach ($name in $Inventory.Projects.Keys) {
        $project = $Inventory.Projects[$name]
        $reasons[$name] = if ($shared) { $shared }
        elseif ($compiler) { "Compiler configuration changed: $compiler" }
        elseif (-not $Inventory.Runtime.ContainsKey($name)) { 'Runtime inputs are unreviewed' }
        else {
            $inputs = Read-ProjectInputs $Root $project $Inventory.Runtime[$name]
            $config = Get-BuildInputs @($project) $Inventory.Tracked $changed
            $hit = Find-InputPath $changed $inputs.Match $inputs.Directory
            if ($inputs.Always) { $inputs.Always } elseif ($config) { $config } elseif ($hit) { "Input changed: $hit" }
        }
    }

    $analyzerProjects = @('tools/UnityNullAnalyzer/UnityNullAnalyzer.csproj', 'tools/UnityNullAnalyzer/Tests/Probe.csproj')
    $analyzer = if ($shared) { $shared } elseif ($compiler) { "Compiler configuration changed: $compiler" }
    elseif ($Inventory.UnsupportedMode) { 'Git tree has symlinks or gitlinks with unreviewed dependencies' }
    else {
        $hit = Find-InputPath $changed (ConvertTo-PathRegex @('tools/UnityNullAnalyzer/**', 'unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll', 'unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll.meta'))
        $config = Get-BuildInputs $analyzerProjects $Inventory.Tracked $changed
        if ($hit) { "Input changed: $hit" }
        elseif ($config) { $config }
        else {
            foreach ($project in $analyzerProjects) {
                $inputs = Read-ProjectInputs $Root $project @() $analyzerProjects
                if ($inputs.Always) { $inputs.Always; break }
            }
        }
    }

    $harnessState = if (-not $Inventory.HarnessDigest) { 'uncomputable' }
    elseif ($null -eq $Inventory.ReviewedDigest) { 'unregistered' }
    elseif ($Inventory.HarnessDigest -cne $Inventory.ReviewedDigest) { 'mismatch' }
    else { 'match' }
    $harness = if ($harnessState -cne 'match') { "Reviewed Harness inputs: $harnessState" }
    elseif ($shared) { $shared }
    else {
        $hit = Find-InputPath $changed $Inventory.HarnessMatch
        if ($hit) { "Input changed: $hit" }
    }

    $rows = @($Inventory.Entries | Where-Object { $reasons[$_.project] })
    return @{ Matrix = $rows; Reasons = $reasons; Analyzer = $analyzer; Harness = $harness; HarnessState = $harnessState }
}

function Assert-OfflineOutputs {
    param([string]$Matrix, [string]$Analyzer, [string]$Harness)

    # Actions compares strings case-insensitively. Validate the actual step outputs in PowerShell first.
    if ($Analyzer -cnotin @('true', 'false') -or $Harness -cnotin @('true', 'false')) { throw 'Invalid Analyzer or Harness step output' }
    $output = ConvertFrom-Json -InputObject $Matrix -AsHashtable -NoEnumerate
    if ($output -isnot [System.Collections.IDictionary] -or $output.Keys.Count -ne 2 -or
        $output.matrix -isnot [array] -or $output['count'] -isnot [long] -or
        $output['count'] -ne $output.matrix.Length -or $output['count'] -gt 256) { throw 'Invalid offline matrix output or count' }
    $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($row in $output.matrix) {
        if ($row -isnot [System.Collections.IDictionary] -or $row.project -isnot [string] -or
            $row.project -cnotmatch '\A[A-Za-z0-9]*OfflineTests\z' -or
            ($row.Keys | Where-Object { $_ -cnotin @('project', 'group') }) -or
            ($row.Contains('group') -and ($row.group -isnot [string] -or $row.group -cnotmatch '\A[A-Za-z0-9-]+\z')) -or
            -not $seen.Add("$($row.project)/$($row['group'])")) { throw 'Invalid or duplicate offline matrix row' }
    }
}

function Format-OfflineSummary {
    param([string]$EventName = $env:EVENT_NAME, [string]$Head, $Changes, $Inventory, $Selection)

    $count = if ($null -eq $Changes.Paths) { "unknown ($($Changes.Reason))" } else { $Changes.Paths.Count }
    $lines = @(
        "Event: $EventName"
        "Checkout: $Head"
        "Merge parents: $($Changes.Parents -join ' ')"
        "Comparison base: $($Changes.Base)"
        "Changed paths: $count"
        "Selected .NET jobs: $($Selection.Matrix.Count) / $($Inventory.Entries.Count)"
        "Harness reviewed inputs: $($Selection.HarnessState)"
        if ($Selection.HarnessState -ceq 'mismatch') {
            "Harness reviewed digest: $($Inventory.ReviewedDigest)"
            "Harness computed digest: $($Inventory.HarnessDigest)"
            'Compare the reviewed and current trees with -PrintHarnessInputs (tools/Harness/README.md).'
        }
        if ($Selection.HarnessState -ceq 'uncomputable') { 'Harness digest unavailable: Git tree contains unreadable paths or unsupported input modes' }
        foreach ($name in $Selection.Reasons.Keys) {
            if ($Selection.Reasons[$name]) { "$name selected ($($Selection.Reasons[$name]))" } else { "$name skipped (no input changes)" }
        }
        if ($Selection.Analyzer) { "Analyzer selected ($($Selection.Analyzer))" } else { 'Analyzer skipped (no input changes)' }
        if ($Selection.Harness) { "Harness selected ($($Selection.Harness))" } else { 'Harness skipped (no input changes)' }
    )
    # Git paths can contain control characters. Keep each message on one summary/log line.
    foreach ($line in $lines) {
        [regex]::Replace($line, '[\x00-\x1f\x7f]', { param($m) '\u{0:x4}' -f [int][char]$m.Value })
    }
}

if ($MyInvocation.InvocationName -ne '.') {
    $ErrorActionPreference = 'Stop'
    if ($CheckOutputs) {
        Assert-OfflineOutputs $env:OFFLINE_MATRIX $env:RUN_ANALYZER $env:RUN_HARNESS
        return
    }
    $head = (Invoke-ScopeGit $RepoRoot @('rev-parse', '--verify', 'HEAD^{commit}')).Trim()
    if (-not ($PrintHarnessDigest -or $PrintHarnessInputs) -and ($ExpectedSha -cnotmatch '\A[0-9a-f]{40}\z' -or $ExpectedSha -cne $head)) {
        throw "Expected checkout SHA does not match HEAD: expected '$ExpectedSha', actual '$head'"
    }
    $inventory = Get-OfflineInventory $RepoRoot $head
    if ($PrintHarnessDigest -or $PrintHarnessInputs) {
        if (-not $inventory.HarnessDigest) { throw 'Cannot compute the Harness input digest from this tree' }
        if ($PrintHarnessInputs) {
            ConvertTo-Json -InputObject ([ordered]@{ rules = $inventory.HarnessRules; files = $inventory.HarnessEntries }) -Depth 4
        }
        else { $inventory.HarnessDigest }
        return
    }
    $changes = Get-OfflineChanges $RepoRoot $head $EventName $PullRequestHead $PushBefore
    $selection = Get-OfflineSelection $RepoRoot $inventory $changes
    $summary = @(Format-OfflineSummary $EventName $head $changes $inventory $selection)
    $summary | ForEach-Object { Write-Host $_ }
    if ($env:GITHUB_STEP_SUMMARY) {
        Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY -Value (@('### Offline checks scope', '```text') + $summary + '```') -Encoding utf8
    }

    $json = ConvertTo-Json -InputObject @{ matrix = $selection.Matrix; count = $selection.Matrix.Count } -Depth 4 -Compress
    if ($env:GITHUB_OUTPUT) {
        $analyzer = if ($selection.Analyzer) { 'true' } else { 'false' }
        $harness = if ($selection.Harness) { 'true' } else { 'false' }
        Add-Content -LiteralPath $env:GITHUB_OUTPUT -Value @("matrix=$json", "analyzer=$analyzer", "harness=$harness") -Encoding utf8
    }
    else { $json }
}
