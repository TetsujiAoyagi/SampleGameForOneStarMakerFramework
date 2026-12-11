#requires -Version 7.0
<#
.SYNOPSIS
    Unity 側の NUnit テストのうち、エンジンに触れない群を Unity を起動せずに .NET で実行する。
.DESCRIPTION
    tools/UnityFreeTests の各 suite（1 つの .csproj）を build し、dotnet test で流す。suite は Unity 側の
    製品 source とテスト source をそのまま link して compile するので、テストを書き直さない。
    仕組み、suite の足し方、Unity と結果が違いうる点は tools/UnityFreeTests/README.md。
    これは Unity の run の前に速く赤を見るための入口で、Unity の全回帰の代わりではない。
    標準の実行環境は Windows。それ以外の OS の結果は参考値で、結果行に host として残す。
.PARAMETER Suite
    実行する suite 名（tools/UnityFreeTests 直下の directory 名）。省略時は全 suite。
    -Filter を付ける時は省略できない。
.PARAMETER Filter
    ; 区切りの、テストの full name への正規表現。tools/run-tests.ps1 の -Filter（Unity の -testFilter）の
    うち、この書き方だけを受ける。空なら suite の全テスト。空の部分、前後に空白のある部分、! で始まる
    部分は引数の誤りとして拒む。名指しした suite のどれかで 1 件も当たらなければ赤にする。
    suite が [UnityFreePreflight] を付けたテストを持つ時は、Filter に関係なくそれを先に流す。
.PARAMETER OutputRoot
    結果（trx）の保存先の親。既定はリポジトリ直下 TestResults/unity-free。
    suite ごとの directory は実行の前に消すので、残っている trx は必ず今回の実行のもの。
.PARAMETER UnityAssets
    link 元の Assets directory。既定はこのリポジトリの unity/Assets。別の worktree を流す時に使う。
.PARAMETER List
    suite 名を列挙して終わる。
.OUTPUTS
    exit 0 = 選んだ suite が全て緑。
    exit 1 = 赤（failed / build-failed / preflight-failed / no-tests / no-results のどれか）。
    exit 2 = 引数の誤り。何も実行していない。
    suite ごとに UNITY_FREE_TEST_RESULT、最後に UNITY_FREE_TEST_SUMMARY を 1 行ずつ出す。
.EXAMPLE
    pwsh tools/unity-free-tests.ps1
.EXAMPLE
    pwsh tools/unity-free-tests.ps1 -Suite ContentDistribution -Filter 'ContentCacheBudgetTests'
#>
[CmdletBinding()]
param(
    [string[]]$Suite = @(),
    [string]$Filter = '',
    [string]$OutputRoot = '',
    [string]$UnityAssets = '',
    [switch]$List
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$suitesRoot = Join-Path $PSScriptRoot 'UnityFreeTests'
$sharedRunSettings = Join-Path $suitesRoot 'UnityFreeTests.runsettings'
$preflightCategory = 'UnityFreePreflight'

function Exit-InvalidArgument {
    param([string]$Message)
    Write-Host "UNITY_FREE_TEST_ARGUMENT_ERROR $Message"
    exit 2
}

# suite = tools/UnityFreeTests/<Name>/<Name>.csproj
$available = @(Get-ChildItem -LiteralPath $suitesRoot -Directory |
    Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName "$($_.Name).csproj") } |
    Sort-Object Name | ForEach-Object Name)

if ($List) { $available; exit 0 }

# pwsh -File 経由では "A,B" が 1 つの文字列で届くので、, でも分ける。
$requested = @($Suite | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$selected = if ($requested.Count -eq 0) { $available } else { $requested }
$unknown = @($selected | Where-Object { $_ -notin $available })
if ($unknown.Count -gt 0) {
    Exit-InvalidArgument "unknown suite: $($unknown -join ', ')  (available: $($available -join ', '))"
}

# Filter は「各部分 = full name への正規表現」だけを受ける。解釈に迷う入力は、広く流す側へ倒さずに拒む。
$where = ''
if ($PSBoundParameters.ContainsKey('Filter') -and $Filter.Length -gt 0) {
    if ($requested.Count -eq 0) {
        Exit-InvalidArgument '-Filter needs -Suite. A test name exists in one suite only, and the other suites would report no tests.'
    }
    $parts = @($Filter -split ';')
    foreach ($part in $parts) {
        if ($part.Length -eq 0) { Exit-InvalidArgument "-Filter has an empty part: '$Filter'" }
        if ($part -cne $part.Trim()) { Exit-InvalidArgument "-Filter has a part with leading or trailing whitespace: '$part'" }
        if ($part.StartsWith('!')) { Exit-InvalidArgument "-Filter negation is not supported here: '$part'" }
        try { [void][regex]::new($part) } catch { Exit-InvalidArgument "-Filter part is not a regular expression: '$part'" }
    }
    $where = ($parts | ForEach-Object { 'test =~ "' + ($_ -replace '\\', '\\' -replace '"', '\"') + '"' }) -join ' || '
}

if ([string]::IsNullOrEmpty($OutputRoot)) { $OutputRoot = Join-Path $repoRoot 'TestResults/unity-free' }
$OutputRoot = [IO.Path]::GetFullPath($OutputRoot)

$buildProperties = @()
if (-not [string]::IsNullOrEmpty($UnityAssets)) {
    if (-not (Test-Path -LiteralPath $UnityAssets -PathType Container)) {
        Exit-InvalidArgument "-UnityAssets is not a directory: $UnityAssets"
    }
    $assetsFull = [IO.Path]::GetFullPath($UnityAssets).TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
    $buildProperties += "-p:UnityAssets=$assetsFull"
}

$hostName = if ($IsWindows) { 'windows' } elseif ($IsLinux) { 'linux' } elseif ($IsMacOS) { 'macos' } else { 'other' }
if (-not $IsWindows) {
    Write-Host 'UNITY_FREE_TEST_NOTE host is not Windows. Results are reference only and are not evidence for Windows-specific behaviour.'
}

# 共通の runsettings に選択式だけを足した file を、その実行の出力先に書く。
# 選択式を command line で渡すと ( ) , " | の quoting が shell と dotnet の両方に依存する。
function New-RunSettingsFile {
    param([string]$Path, [string]$WhereClause)
    $xml = [xml]::new()
    $xml.PreserveWhitespace = $true
    $xml.Load($sharedRunSettings)
    $node = $xml.CreateElement('Where')
    $node.InnerText = $WhereClause
    [void]$xml.RunSettings.SelectSingleNode('NUnit').AppendChild($node)
    $xml.Save($Path)
}

# trx から今回の実行の件数を読む。file が無ければ $null。
function Read-TrxSummary {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $null }
    $text = [IO.File]::ReadAllText($Path)
    $xml = [xml]$text
    $counters = $xml.TestRun.ResultSummary.Counters
    $passed = [int]$counters.passed
    $failed = [int]$counters.failed + [int]$counters.error + [int]$counters.timeout + [int]$counters.aborted
    $total = [int]$counters.total
    [pscustomobject]@{
        Total = $total; Passed = $passed; Failed = $failed; Skipped = $total - $passed - $failed
        Timeouts = [regex]::Matches($text, 'Test exceeded Timeout value').Count
    }
}

function Invoke-SuiteTests {
    param([string]$Project, [string]$ResultsDirectory, [string]$TrxName, [string]$WhereClause)
    $arguments = @('test', $Project, '-c', 'Release', '--nologo', '--no-build',
        '--logger', "trx;LogFileName=$TrxName", '--results-directory', $ResultsDirectory)
    if ($WhereClause) {
        $settings = Join-Path $ResultsDirectory ([IO.Path]::ChangeExtension($TrxName, '.runsettings'))
        New-RunSettingsFile -Path $settings -WhereClause $WhereClause
        $arguments += @('--settings', $settings)
    }
    $arguments += $buildProperties
    & dotnet @arguments | Out-Host
    [pscustomobject]@{ ExitCode = $LASTEXITCODE; Summary = Read-TrxSummary (Join-Path $ResultsDirectory $TrxName) }
}

$failedSuites = @()
$totalWatch = [Diagnostics.Stopwatch]::StartNew()
foreach ($name in $selected) {
    $suiteDirectory = Join-Path $suitesRoot $name
    $project = Join-Path $suiteDirectory "$name.csproj"
    $results = Join-Path $OutputRoot $name
    $trx = Join-Path $results "$name.trx"

    # 前回の結果を残さない。消すのは OutputRoot 直下の、suite 名の directory だけ。
    if (Test-Path -LiteralPath $results) { Remove-Item -LiteralPath $results -Recurse -Force }
    [void](New-Item -ItemType Directory -Force -Path $results)

    $watch = [Diagnostics.Stopwatch]::StartNew()
    $status = ''
    $code = 0
    $summary = $null

    $buildArguments = @('build', $project, '-c', 'Release', '--nologo', '-v', 'minimal') + $buildProperties
    & dotnet @buildArguments | Out-Host
    $code = $LASTEXITCODE
    if ($code -ne 0) { $status = 'build-failed' }

    # 写しの guard のような前提の検査は、Filter で選ばれなくても先に流す。
    if (-not $status -and $where) {
        $hasPreflight = @(Get-ChildItem -LiteralPath $suiteDirectory -Filter '*.cs' -File -Recurse |
            Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
            Select-String -SimpleMatch "[$preflightCategory]" -List).Count -gt 0
        if ($hasPreflight) {
            $preflight = Invoke-SuiteTests -Project $project -ResultsDirectory $results -TrxName "$name.preflight.trx" -WhereClause "cat == $preflightCategory"
            $ok = $preflight.ExitCode -eq 0 -and $null -ne $preflight.Summary -and $preflight.Summary.Total -gt 0 -and $preflight.Summary.Failed -eq 0
            Write-Host ("UNITY_FREE_TEST_PREFLIGHT suite={0} status={1} exitCode={2}" -f $name, $(if ($ok) { 'passed' } else { 'failed' }), $preflight.ExitCode)
            if (-not $ok) {
                $status = 'preflight-failed'
                $code = if ($preflight.ExitCode -ne 0) { $preflight.ExitCode } else { 1 }
            }
        }
    }

    if (-not $status) {
        $run = Invoke-SuiteTests -Project $project -ResultsDirectory $results -TrxName "$name.trx" -WhereClause $where
        $code = $run.ExitCode
        $summary = $run.Summary
        $status =
            if ($null -eq $summary) { 'no-results' }
            elseif ($summary.Total -eq 0) { 'no-tests' }
            elseif ($code -eq 0 -and $summary.Failed -eq 0) { 'passed' }
            else { 'failed' }
        if ($status -ne 'passed' -and $code -eq 0) { $code = 1 }
    }
    $watch.Stop()

    $counts = if ($null -ne $summary) {
        'total={0} passed={1} failed={2} skipped={3} timeouts={4}' -f $summary.Total, $summary.Passed, $summary.Failed, $summary.Skipped, $summary.Timeouts
    } else { 'total=0 passed=0 failed=0 skipped=0 timeouts=0' }
    $resultsField = if ($null -ne $summary) { $trx } else { '' }
    Write-Host ("UNITY_FREE_TEST_RESULT suite={0} status={1} exitCode={2} {3} seconds={4:N1} host={5} results={6}" -f `
        $name, $status, $code, $counts, $watch.Elapsed.TotalSeconds, $hostName, $resultsField)
    if ($null -ne $summary -and $summary.Timeouts -gt 0) {
        Write-Host "UNITY_FREE_TEST_NOTE suite=$name had a timeout. A timed-out test may still be running, so do not use the later results of this run as evidence."
    }
    if ($status -ne 'passed') { $failedSuites += $name }
}
$totalWatch.Stop()

Write-Host ("UNITY_FREE_TEST_SUMMARY suites={0} failed={1} seconds={2:N1} host={3}" -f `
    $selected.Count, $failedSuites.Count, $totalWatch.Elapsed.TotalSeconds, $hostName)
if ($failedSuites.Count -gt 0) { exit 1 }
exit 0
