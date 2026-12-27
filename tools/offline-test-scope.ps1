#requires -Version 7.0
<#
.SYNOPSIS
    offline の .NET テスト（tools/*OfflineTests）のうち、入力が変わった project の job だけを選ぶ。

.DESCRIPTION
    CI（.github/workflows/offline-checks.yml）の job offline-test-scope が呼ぶ。
    全部の job の一覧は tools/offline-test-matrix.json に在る。この script は、基点の commit から HEAD までに
    変わった file を見て、入力が変わった project の行だけを残した matrix を返す。

    入力で絞るのは、一覧の scopeByInputs に名前が在る project だけである。ほかの project は常に流す。
    絞ってよいのは、入力が csproj に全部現れる project だけ（検査の code が実行時に repo の file を読むなら、
    その file が csproj の入力に入っている事）。軽い検査は絞っても待ちが減らないので、絞らない。

    絞る project の入力は csproj から導く（手で書いた path の一覧を持たない）:
      - tools/<project>/ の下の全部（csproj で入力に指定していない Markdown は除く）
      - csproj の file の項目（Compile など）の Include と Update。* は directory をまたがず、**/ は 0 個以上の
        directory に当たる。pattern に合わない file（.meta など）は入力にしない。解釈できない形は流す側へ倒す
    次のどれかが変わった時は、全部の project を流す:
      - .github/workflows/offline-checks.yml、この script、tools/offline-test-matrix.json
      - repo の直下と tools/ の直下に置く、build に共通の file（Directory.Build.props など）
      - checkout した file の内容に影響しうる .gitattributes
    判断できない時は、流す側へ倒す: 基点が無い・取れない、差分を取れない、csproj に読めない項目が在る。

.PARAMETER BaseCommit
    差分の基点。pull_request では merge commit の第 1 親（HEAD^1）、push では push の前の head。
    空か、0 だけの SHA なら、全部を流す。

.PARAMETER ChangedFilesPath
    検査用。変わった file の一覧（1 行に 1 つ、repo 相対）を file で渡し、git を呼ばない。
#>
[CmdletBinding()]
param(
    [string]$BaseCommit = '',
    [string]$ChangedFilesPath = '',
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$MatrixPath = '',
    [string]$GitHubOutputPath = $env:GITHUB_OUTPUT
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$workflowPath = '.github/workflows/offline-checks.yml'
$scriptPath = 'tools/offline-test-scope.ps1'
$matrixRelativePath = 'tools/offline-test-matrix.json'
if ([string]::IsNullOrEmpty($MatrixPath)) {
    $MatrixPath = Join-Path $RepoRoot $matrixRelativePath
}

# build に共通の file。repo の直下か tools/ の直下に在る時だけ、全部の project の入力として扱う。
$sharedBuildFileNames = @(
    'Directory.Build.props', 'Directory.Build.targets', 'Directory.Packages.props',
    'global.json', 'nuget.config', '.editorconfig', '.globalconfig'
)
# path を持つ項目。Include と、暗黙の項目に metadata を足す Update を読む。
$fileItemNames = @('Compile', 'None', 'Content', 'EmbeddedResource', 'AdditionalFiles', 'Analyzer', 'EditorConfigFiles')
# path を持たない項目。読み飛ばす。
$nonFileItemNames = @('PackageReference', 'FrameworkReference', 'Using', 'InternalsVisibleTo', 'AssemblyAttribute')

function Resolve-RepoPath {
    <# project の directory から見た相対 path を、repo 相対（/ 区切り）へ直す。repo の外へ出たら $null。 #>
    param([string]$ProjectDirectory, [string]$Relative)

    $segments = [System.Collections.Generic.List[string]]::new()
    foreach ($segment in ($ProjectDirectory + '/' + ($Relative -replace '\\', '/')).Split('/')) {
        if ($segment -eq '' -or $segment -eq '.') { continue }
        if ($segment -eq '..') {
            if ($segments.Count -eq 0) { return $null }
            $segments.RemoveAt($segments.Count - 1)
            continue
        }
        $segments.Add($segment)
    }
    return ($segments -join '/')
}

function ConvertTo-PathRegex {
    <#
        MSBuild の wildcard を正規表現に直す。* と ? は directory をまたがない。**/ は 0 個以上の directory。
        新しい file と消えた file は、名前が pattern に合えば入力に当たる。
    #>
    param([string]$Pattern)

    $expression = [regex]::Escape($Pattern).Replace('\*\*/', '(?:[^/]+/)*').Replace('\*', '[^/]*').Replace('\?', '[^/]')
    return [regex]::new("\A$expression\z", [System.Text.RegularExpressions.RegexOptions]'IgnoreCase, CultureInvariant')
}

function Get-ProjectInputs {
    <#
        project の入力を返す。Always が空でなければ、その理由で常に流す（csproj を読み切れない）。
        Files は file そのもの、Patterns は wildcard を正規表現に直した物。どちらも csproj の Include と Update から来る。
        Directory は project の directory で、その下は Markdown（.md）を除いて全部が入力になる。
        csproj が入力に指定した Markdown は Files・Patterns の側で拾う。
    #>
    param([string]$Root, [string]$Project)

    $directory = "tools/$Project"
    $inputs = [pscustomobject]@{
        Project  = $Project
        Always   = ''
        Files    = [System.Collections.Generic.List[string]]::new()
        Patterns = [System.Collections.Generic.List[regex]]::new()
        Directory = "$directory/"
    }

    $csproj = Join-Path $Root $directory "$Project.csproj"
    if (-not (Test-Path -LiteralPath $csproj -PathType Leaf)) {
        throw "tools/offline-test-matrix.json の project の csproj が無い: $directory/$Project.csproj"
    }

    $xml = [xml]::new()
    $xml.Load($csproj)
    foreach ($node in $xml.SelectNodes('//*')) {
        $name = $node.LocalName
        if ($name -eq 'Import') {
            $inputs.Always = 'csproj に Import が在る'
            return $inputs
        }
        if ($node.ParentNode -eq $null -or $node.ParentNode.LocalName -ne 'ItemGroup') { continue }
        if ($nonFileItemNames -contains $name) { continue }
        $itemPaths = $node.GetAttribute('Include')
        if ($itemPaths -eq '') { $itemPaths = $node.GetAttribute('Update') }
        if ($itemPaths -eq '') { continue }
        if ($fileItemNames -notcontains $name) {
            $inputs.Always = "csproj に、入力を読めない項目が在る: $name"
            return $inputs
        }
        foreach ($part in $itemPaths.Split(';')) {
            $value = $part.Trim()
            if ($value -eq '') { continue }
            if ($value.Contains('$(') -or $value.Contains('@(') -or $value.Contains('%(')) {
                $inputs.Always = "csproj の項目が property か項目を参照している: $value"
                return $inputs
            }
            if ($value.Contains('%') -or $value -match '^(?:[/\\]|[A-Za-z]:)' -or $value -match '[*?].*[/\\]\.\.(?:[/\\]|$)') {
                $inputs.Always = "csproj の項目の path を判定できない: $value"
                return $inputs
            }
            $resolved = Resolve-RepoPath $directory $value
            if ($null -eq $resolved) {
                $inputs.Always = "csproj の項目が repo の外を指している: $value"
                return $inputs
            }
            $wildcardAt = $resolved.IndexOfAny([char[]]'*?')
            if ($wildcardAt -lt 0) {
                $inputs.Files.Add($resolved)
                continue
            }
            $slashAt = $resolved.LastIndexOf('/', $wildcardAt)
            if ($slashAt -lt 0) {
                $inputs.Always = "csproj の項目の wildcard が repo の直下に掛かる: $value"
                return $inputs
            }
            if ($resolved.Replace('/**/', '/').Contains('**') -or $resolved.Contains('*.*')) {
                $inputs.Always = "csproj の wildcard を判定できない: $value"
                return $inputs
            }
            $inputs.Patterns.Add((ConvertTo-PathRegex $resolved))
        }
    }
    return $inputs
}

function Get-ChangedFiles {
    <# 変わった file の一覧を返す。取れない時は $null（全部を流す）と理由。 #>
    param([string]$Root, [string]$Base)

    if ([string]::IsNullOrWhiteSpace($Base) -or $Base -match '^0+$') {
        return [pscustomobject]@{ Files = $null; Reason = '差分の基点が無い（新しい branch など）' }
    }
    & git -C $Root cat-file -e "$Base^{commit}" 2>$null
    if ($LASTEXITCODE -ne 0) {
        # 浅い checkout に基点が無い時は、その commit だけを取りに行く（push の前の head）。
        & git -C $Root fetch --no-tags --quiet --depth=1 origin $Base 2>$null
        & git -C $Root cat-file -e "$Base^{commit}" 2>$null
        if ($LASTEXITCODE -ne 0) {
            return [pscustomobject]@{ Files = $null; Reason = "差分の基点を取れない（force push など）: $Base" }
        }
    }
    # 改名は、元の path と先の path の両方を出す（元の path が入力だった時に見落とさない）。
    $raw = & git -C $Root -c core.quotepath=false diff --no-renames --name-only $Base HEAD
    if ($LASTEXITCODE -ne 0) {
        return [pscustomobject]@{ Files = $null; Reason = "差分を取れない: $Base..HEAD" }
    }
    return [pscustomobject]@{ Files = @($raw | Where-Object { $_ -ne '' }); Reason = '' }
}

function Find-FirstMatch {
    <# 入力に当たる最初の file を返す（無ければ $null）。大文字小文字は区別しない（Windows の build に合わせて広めに取る）。 #>
    param([string[]]$Changed, $Inputs)

    foreach ($file in $Changed) {
        foreach ($known in $Inputs.Files) {
            if ([string]::Equals($file, $known, [StringComparison]::OrdinalIgnoreCase)) { return $file }
        }
        foreach ($pattern in $Inputs.Patterns) {
            if ($pattern.IsMatch($file)) { return $file }
        }
        if ($file.StartsWith($Inputs.Directory, [StringComparison]::OrdinalIgnoreCase) -and
            -not $file.EndsWith('.md', [StringComparison]::OrdinalIgnoreCase)) {
            return $file
        }
    }
    return $null
}

function Find-SharedInput {
    <# 全部の project の入力（workflow、この script、matrix、build に共通の file）に当たる最初の file を返す。 #>
    param([string[]]$Changed)

    foreach ($file in $Changed) {
        # checkout 時に入力ファイルの変換が変わる可能性がある。
        if ($file -ieq '.gitattributes' -or $file.EndsWith('/.gitattributes', [StringComparison]::OrdinalIgnoreCase)) {
            return $file
        }
        foreach ($known in @($workflowPath, $scriptPath, $matrixRelativePath)) {
            if ([string]::Equals($file, $known, [StringComparison]::OrdinalIgnoreCase)) { return $file }
        }
        foreach ($name in $sharedBuildFileNames) {
            if ([string]::Equals($file, $name, [StringComparison]::OrdinalIgnoreCase) -or
                [string]::Equals($file, "tools/$name", [StringComparison]::OrdinalIgnoreCase)) {
                return $file
            }
        }
    }
    return $null
}

# ── matrix を読む ─────────────────────────────────────────────
$matrix = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($MatrixPath))
if ($matrix.schemaVersion -ne 1) { throw "tools/offline-test-matrix.json の schemaVersion を読めない: $($matrix.schemaVersion)" }
$entries = @($matrix.entries)
if ($entries.Count -eq 0) { throw 'tools/offline-test-matrix.json の entries が空' }
foreach ($entry in $entries) {
    if ($entry.project -notmatch '^[A-Za-z0-9]+$') { throw "tools/offline-test-matrix.json の project の名前を読めない: $($entry.project)" }
    if ($entry.PSObject.Properties['group'] -and $entry.group -notmatch '^[A-Za-z0-9-]+$') {
        throw "tools/offline-test-matrix.json の group の名前を読めない: $($entry.group)"
    }
}
$projects = @($entries | ForEach-Object { $_.project } | Select-Object -Unique)
# 入力で絞る project。ここに無い project は常に流す（一覧に足した project は、名指しするまで絞られない）。
$scoped = @()
if ($matrix.PSObject.Properties['scopeByInputs']) { $scoped = @($matrix.scopeByInputs) }
foreach ($name in $scoped) {
    if ($projects -notcontains $name) { throw "tools/offline-test-matrix.json の scopeByInputs に、entries に無い project が在る: $name" }
}

# ── 変わった file ────────────────────────────────────────────
if (-not [string]::IsNullOrEmpty($ChangedFilesPath)) {
    $changed = [pscustomobject]@{
        Files  = @([IO.File]::ReadAllLines($ChangedFilesPath) | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })
        Reason = ''
    }
}
else {
    $changed = Get-ChangedFiles $RepoRoot $BaseCommit
}

# ── project ごとに決める ─────────────────────────────────────
$selected = [System.Collections.Generic.List[string]]::new()
$shared = if ($null -ne $changed.Files) { Find-SharedInput $changed.Files } else { $null }
foreach ($project in $projects) {
    $inputs = Get-ProjectInputs $RepoRoot $project
    $reason = ''
    if ($scoped -notcontains $project) { $reason = '入力で絞らない project' }
    elseif ($null -eq $changed.Files) { $reason = $changed.Reason }
    elseif ($null -ne $shared) { $reason = "全部の project の入力が変わった: $shared" }
    elseif ($inputs.Always -ne '') { $reason = $inputs.Always }
    else {
        $hit = Find-FirstMatch $changed.Files $inputs
        if ($null -ne $hit) { $reason = "入力が変わった: $hit" }
    }
    if ($reason -ne '') {
        $selected.Add($project)
        Write-Host "流す    $project（$reason）"
    }
    else {
        Write-Host "流さない $project（入力は変わっていない）"
    }
}

$kept = @($entries | Where-Object { $selected -contains $_.project } | ForEach-Object {
        $row = [ordered]@{ project = $_.project }
        if ($_.PSObject.Properties['group']) { $row.group = $_.group }
        $row
    })
$json = ConvertTo-Json -InputObject $kept -Compress -Depth 4
$any = if ($kept.Count -gt 0) { 'true' } else { 'false' }
$changedCount = if ($null -eq $changed.Files) { '不明' } else { $changed.Files.Count }
Write-Host "変わった file: $changedCount。流す job: $($kept.Count) / $($entries.Count)"

if (-not [string]::IsNullOrEmpty($GitHubOutputPath)) {
    Add-Content -LiteralPath $GitHubOutputPath -Value "matrix=$json" -Encoding utf8
    Add-Content -LiteralPath $GitHubOutputPath -Value "any=$any" -Encoding utf8
}
else {
    Write-Output $json
}
