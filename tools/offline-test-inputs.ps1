# Path matching follows the Windows build, regardless of the selector runner's OS.
function ConvertTo-PathRegex {
    param([string[]]$Patterns)

    $alternatives = foreach ($pattern in $Patterns) {
        [regex]::Escape($pattern).Replace('\*\*/', '(?:[^/]+/)*').Replace('/\*\*', '/.+').Replace('\*', '[^/]*').Replace('\?', '[^/]')
    }
    if ($Patterns.Count -eq 0) { return [regex]'(?!)' }
    return [regex]::new(('\A(?:' + ($alternatives -join '|') + ')\z'), 'IgnoreCase, CultureInvariant')
}

function ConvertTo-InputPattern {
    param([string]$Directory, [string]$Path, [switch]$Manifest)

    if ([string]::IsNullOrWhiteSpace($Path) -or $Path -match '[\x00-\x1f:%<>|"\[\]$@]' -or
        $Path -match '^[/\\]' -or $Path -match '[*?].*[/\\]\.\.(?:[/\\]|$)') {
        throw "Unsupported input path: $Path"
    }
    if ($Manifest -and ($Path -match '\\|//|(?:^|/)\.\.?(?:/|$)|/$' -or $Path -cne $Path.Trim())) {
        throw "Invalid manifest path: $Path"
    }
    $segments = [Collections.Generic.List[string]]::new()
    foreach ($segment in ($Directory + '/' + $Path.Replace('\', '/')).Split('/')) {
        if ($segment -eq '' -or $segment -eq '.') { continue }
        if ($segment -eq '..') {
            if ($segments.Count -eq 0) { throw "Input path escapes the repository: $Path" }
            $segments.RemoveAt($segments.Count - 1)
        }
        else { $segments.Add($segment) }
    }
    $resolved = $segments -join '/'
    $wildcard = $resolved.IndexOfAny([char[]]'*?')
    $recursive = $resolved -replace '(?:^|/)\*\*/', '/'
    if ($Manifest) { $recursive = $recursive -replace '/\*\*$', '/' }
    if ($resolved -eq '' -or $recursive.Contains('**') -or $resolved.Contains('*.*') -or
        (-not $Manifest -and $wildcard -ge 0 -and $resolved.LastIndexOf('/', $wildcard) -lt 0)) {
        throw "Unsupported input glob: $Path"
    }
    return $resolved
}

function Get-ManifestPatterns {
    param($Values)

    if ($Values -isnot [array]) { throw 'Input patterns must be an array' }
    $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($value in $Values) {
        if ($value -isnot [string]) { throw 'Input patterns must be strings' }
        $pattern = ConvertTo-InputPattern '' $value -Manifest
        if (-not $seen.Add($pattern)) { throw "Duplicate input pattern: $pattern" }
        $pattern
    }
}

function Read-ProjectInputs {
    param([string]$Root, [string]$ProjectPath, [string[]]$RuntimePatterns, [string[]]$AnalyzerProjects = @())

    $directory = $ProjectPath.Substring(0, $ProjectPath.LastIndexOf('/'))
    $patterns = [Collections.Generic.List[string]]::new()
    $patterns.AddRange($RuntimePatterns)
    $compile = [Collections.Generic.List[string]]::new()
    try {
        $xml = [xml]::new()
        $xml.XmlResolver = $null
        $xml.Load((Join-Path $Root $ProjectPath))
        if ($xml.DocumentType -or $xml.DocumentElement.Name -cne 'Project' -or
            $xml.DocumentElement.GetAttribute('Sdk') -cne 'Microsoft.NET.Sdk' -or $xml.DocumentElement.Attributes.Count -ne 1) {
            throw 'Unsupported project SDK or root attributes'
        }

        $literalProperties = '^(OutputType|TargetFramework|Nullable|LangVersion|ImplicitUsings|RootNamespace|AssemblyName|ServerGarbageCollection|ConcurrentGarbageCollection|Deterministic|DebugType|IncludeSourceRevisionInInformationalVersion|EnforceExtendedAnalyzerRules|RestorePackagesWithLockFile)$'
        $pathItems = @('Compile', 'None', 'Content', 'EmbeddedResource', 'AdditionalFiles', 'EditorConfigFiles')
        foreach ($node in $xml.SelectNodes('//*')) {
            if ($node -eq $xml.DocumentElement) { continue }
            $name = $node.Name
            $parent = $node.ParentNode.Name
            $attributes = @($node.Attributes | ForEach-Object Name)
            switch ($parent) {
                PropertyGroup {
                    $literal = $name -cmatch $literalProperties -and $node.InnerText -cmatch '\A[A-Za-z0-9_.-]+\z'
                    $compilerFlags = $name -ceq 'DefineConstants' -and $node.InnerText -cmatch '\A(?:\$\(\s*DefineConstants\s*\);)?[A-Za-z0-9_;]+\z'
                    $analyzerFlags = $AnalyzerProjects.Count -gt 0 -and (($name -ceq 'PathMap' -and
                        $node.InnerText -ceq '$(MSBuildProjectDirectory)=/_/UnityNullAnalyzer') -or
                        ($name -ceq 'NoWarn' -and $node.InnerText -ceq '$(NoWarn);RS2008'))
                    if (-not ($literal -or $compilerFlags -or $analyzerFlags) -or ($attributes | Where-Object { $_ -cne 'Condition' }) -or
                        $node.SelectNodes('*').Count -gt 0) { throw "Unsupported csproj property: $name" }
                }
                ItemGroup {
                    if ($AnalyzerProjects.Count -gt 0 -and $name -ceq 'PackageReference' -and $node.GetAttribute('Include') -ceq 'Microsoft.CodeAnalysis.CSharp' -and
                        $node.GetAttribute('Version') -ceq '[4.8.0]' -and $node.GetAttribute('PrivateAssets') -cin @('', 'all') -and
                        -not ($attributes | Where-Object { $_ -cnotin @('Include', 'Version', 'PrivateAssets') }) -and $node.SelectNodes('*').Count -eq 0) { continue }

                    if ($AnalyzerProjects.Count -gt 0 -and $name -ceq 'ProjectReference' -and $attributes.Count -eq 1 -and
                        $node.HasAttribute('Include') -and $node.SelectNodes('*').Count -eq 0) {
                        $reference = ConvertTo-InputPattern $directory $node.GetAttribute('Include')
                        if ($reference -cin $AnalyzerProjects -and $reference -cne $ProjectPath) { continue }
                    }
                    if ($name -cnotin $pathItems -or
                        ($attributes | Where-Object { $_ -cnotin @('Include', 'Update', 'Remove', 'Exclude', 'Condition', 'Link', 'CopyToOutputDirectory', 'CopyToPublishDirectory', 'TargetPath') })) {
                        throw "Unsupported csproj item: $name"
                    }

                    # Excludes/removals can be conditional. Never subtract paths from a union of inputs.
                    foreach ($operation in @('Include', 'Update')) {
                        if (-not $node.HasAttribute($operation)) { continue }
                        foreach ($part in $node.GetAttribute($operation).Split(';')) {
                            $pattern = ConvertTo-InputPattern $directory $part.Trim()
                            if ($AnalyzerProjects.Count -gt 0 -and -not $pattern.StartsWith('tools/UnityNullAnalyzer/', 'OrdinalIgnoreCase')) {
                                throw "Analyzer references a path outside its reviewed directory: $pattern"
                            }
                            $patterns.Add($pattern)
                            if ($name -ceq 'Compile') { $compile.Add($pattern) }
                        }
                    }
                }
                default {
                    if ($parent -cin $pathItems -and $name -cin @('Link', 'CopyToOutputDirectory', 'CopyToPublishDirectory', 'TargetPath') -and
                        -not ($attributes | Where-Object { $_ -cne 'Condition' }) -and $node.SelectNodes('*').Count -eq 0) { continue }
                    if (($name -cin @('PropertyGroup', 'ItemGroup', 'Choose') -and $parent -cin @('Project', 'When', 'Otherwise')) -or
                        ($name -cin @('When', 'Otherwise') -and $parent -ceq 'Choose')) {
                        if (-not ($attributes | Where-Object { $_ -cne 'Condition' })) { continue }
                    }
                    throw "Unsupported csproj element: $name"
                }
            }
        }
        $always = ''
    }
    catch { $always = "$ProjectPath - $($_.Exception.Message)" }
    return @{
        Always = $always
        Directory = "$directory/"
        Match = ConvertTo-PathRegex $patterns.ToArray()
        Compile = ConvertTo-PathRegex $compile.ToArray()
    }
}

function Find-InputPath {
    param([string[]]$Paths, [regex]$Match, [string]$Directory = '')

    foreach ($path in $Paths) {
        if ($Match.IsMatch($path) -or ($Directory -ne '' -and $path.StartsWith($Directory, 'OrdinalIgnoreCase') -and
                -not $path.EndsWith('.md', 'OrdinalIgnoreCase'))) { return $path }
    }
}

function Get-BuildInputs {
    param([string[]]$Projects, [Collections.Generic.HashSet[string]]$Tracked, [string[]]$Changed)

    $names = @('Directory.Build.props', 'Directory.Build.targets', 'Directory.Build.rsp', 'Directory.Packages.props', 'MSBuild.rsp', 'global.json', 'NuGet.config')
    $importNames = $names[0..4]
    foreach ($project in $Projects) {
        $paths = @("$project.user")
        $directory = $project.Substring(0, $project.LastIndexOf('/'))
        $ancestors = @('')
        while ($directory -ne '') {
            $ancestors += "$directory/"
            $directory = if ($directory.Contains('/')) { $directory.Substring(0, $directory.LastIndexOf('/')) } else { '' }
        }
        foreach ($ancestor in $ancestors) {
            $paths += $names | ForEach-Object { "$ancestor$_" }
        }
        $hit = Find-InputPath $Changed (ConvertTo-PathRegex $paths)
        if ($hit) { return "Build configuration changed: $hit" }

        # An import can add inputs long after the PR that introduced it.
        if ($Tracked.Contains("$project.user")) { return "Unreviewed implicit import: $project.user" }
        foreach ($ancestor in $ancestors) {
            foreach ($name in $importNames) {
                if ($Tracked.Contains("$ancestor$name")) { return "Unreviewed build configuration: $ancestor$name" }
            }
        }
    }
}
