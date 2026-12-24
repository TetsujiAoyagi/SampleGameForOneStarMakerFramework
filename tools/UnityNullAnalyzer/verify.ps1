[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

function Test-AnalyzerBytes([string]$Path, [byte[]]$Build) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $false }
    $file = Get-Item -LiteralPath $Path
    if ($file.Length -ne $Build.Length) { return $false }
    return [Linq.Enumerable]::SequenceEqual[byte]($Build, [IO.File]::ReadAllBytes($file.FullName))
}

function Assert-Importer([string]$Path) {
    $meta = Get-Content -Raw -LiteralPath $Path
    $required = @(
        '(?m)^guid: 6ed6e3b07407466ebc13f32192f862c7\r?$'
        '(?m)^labels:\r?\n- RoslynAnalyzer\r?$'
        '(?m)^PluginImporter:\r?$'
        '(?m)^  isPreloaded: 0\r?$'
        '(?m)^  isExplicitlyReferenced: 1\r?$'
        '(?m)^  platformData:\r?\n    Any:\r?\n      enabled: 0\r?$'
        '(?m)^    Editor:\r?\n      enabled: 0\r?$'
    )
    foreach ($pattern in $required) {
        if ($meta -cnotmatch $pattern) { throw "Analyzer import setting missing in ${Path}: $pattern" }
    }
    if ($meta -cmatch '(?m)^\s*enabled:\s*(?!0\s*$)\S+') {
        throw "Normal plugin import must be disabled on every platform: $Path"
    }
}

function Assert-RejectsInvalidDistribution([byte[]]$Build) {
    $temp = [IO.Directory]::CreateTempSubdirectory('osm-unity-null-')
    try {
        $candidate = Join-Path $temp.FullName 'analyzer.dll'
        if (Test-AnalyzerBytes $candidate $Build) { throw 'A missing DLL was accepted' }

        $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Build)).ToLowerInvariant()
        [IO.File]::WriteAllText($candidate, "version https://git-lfs.github.com/spec/v1`noid sha256:$hash`nsize $($Build.Length)`n")
        if (Test-AnalyzerBytes $candidate $Build) { throw 'A Git LFS pointer was accepted' }

        $changed = [byte[]]$Build.Clone()
        $changed[$changed.Length - 1] = $changed[$changed.Length - 1] -bxor 1
        [IO.File]::WriteAllBytes($candidate, $changed)
        if (Test-AnalyzerBytes $candidate $Build) { throw 'A DLL with one byte changed was accepted' }

        Write-Host 'Invalid distribution rejected: missing / Git LFS pointer / one byte changed'
    }
    finally {
        if (Test-Path -LiteralPath $candidate) { Remove-Item -LiteralPath $candidate }
        Remove-Item -LiteralPath $temp.FullName
    }
}

Push-Location $PSScriptRoot
try {
    $distribution = Join-Path $PSScriptRoot '../../unity/Assets/OSMAnalyzers/OSM.UnityNullAnalyzer.dll'
    $sdk = (Get-Content -LiteralPath global.json -Raw | ConvertFrom-Json).sdk.version
    if ((dotnet --version) -ne $sdk) { throw "Required .NET SDK: $sdk" }
    dotnet restore Tests/Probe.csproj --locked-mode
    dotnet build Tests/Probe.csproj -c Release --no-restore --no-incremental -warnaserror

    $build = [IO.File]::ReadAllBytes((Join-Path $PSScriptRoot 'bin/Release/netstandard2.0/OSM.UnityNullAnalyzer.dll'))
    Assert-RejectsInvalidDistribution $build
    if (-not (Test-AnalyzerBytes $distribution $build)) {
        throw 'The distributed DLL is missing, a Git LFS pointer, or differs from the Release build. See README.md.'
    }
    Assert-Importer "$distribution.meta"
    $dllHash = (Get-FileHash -LiteralPath $distribution -Algorithm SHA256).Hash
    Write-Host "Release DLL and importer verified. SHA-256: $dllHash"

    dotnet run --project Tests/Probe.csproj -c Release --no-build --no-restore
}
finally {
    Pop-Location
}
