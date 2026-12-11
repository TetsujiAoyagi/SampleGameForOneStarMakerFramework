#requires -Version 7.0
<#
.SYNOPSIS
    Unity 側の NUnit テストのうち、エンジンに触れない群を Unity を起動せずに .NET で実行する。
.DESCRIPTION
    tools/UnityFreeTests の各 suite（1 つの .csproj）を dotnet test で流す。suite は Unity 側の
    製品 source とテスト source をそのまま link して compile するので、テストを書き直さない。
    仕組み、suite の足し方、Unity と結果が違いうる点は tools/UnityFreeTests/README.md。
    これは Unity の run の前に速く赤を見るための入口で、Unity の全回帰の代わりではない。
.PARAMETER Suite
    実行する suite 名（tools/UnityFreeTests 直下の directory 名）。省略時は全 suite。
.PARAMETER Filter
    tools/run-tests.ps1 の -Filter と同じ書き方（; 区切りのテスト名、または full name への正規表現）。
    空なら suite の全テスト。
.PARAMETER OutputRoot
    結果（trx）の保存先の親。既定はリポジトリ直下 TestResults/unity-free。
.PARAMETER List
    suite 名を列挙して終わる。
.OUTPUTS
    exit 0 = 選んだ suite が全て緑。exit 1 = 赤、build 失敗、または該当テストなし。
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
    [switch]$List
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$suitesRoot = Join-Path $PSScriptRoot 'UnityFreeTests'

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
    Write-Host "unknown suite: $($unknown -join ', ')  (available: $($available -join ', '))"
    exit 1
}

if ([string]::IsNullOrEmpty($OutputRoot)) { $OutputRoot = Join-Path $repoRoot 'TestResults/unity-free' }

# run-tests.ps1 の -Filter と同じ文字列を NUnit の選択式へ写す。各部分は full name への正規表現として当てる。
$where = ''
if (-not [string]::IsNullOrWhiteSpace($Filter)) {
    $parts = @($Filter -split ';' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $where = ($parts | ForEach-Object { 'test =~ "' + ($_ -replace '\\', '\\' -replace '"', '\"') + '"' }) -join ' || '
}

$failed = @()
$total = [Diagnostics.Stopwatch]::StartNew()
foreach ($name in $selected) {
    $project = Join-Path $suitesRoot "$name/$name.csproj"
    $results = Join-Path $OutputRoot $name
    $arguments = @('test', $project, '-c', 'Release', '--nologo',
        '--logger', "trx;LogFileName=$name.trx", '--results-directory', $results)
    if ($where) { $arguments += @('--', "NUnit.Where=$where") }

    $watch = [Diagnostics.Stopwatch]::StartNew()
    & dotnet @arguments
    $code = $LASTEXITCODE
    $watch.Stop()
    $status = if ($code -eq 0) { 'passed' } else { 'failed' }
    Write-Host ("UNITY_FREE_TEST_RESULT suite={0} status={1} exitCode={2} seconds={3:N1} results={4}" -f `
        $name, $status, $code, $watch.Elapsed.TotalSeconds, (Join-Path $results "$name.trx"))
    if ($code -ne 0) { $failed += $name }
}
$total.Stop()

Write-Host ("UNITY_FREE_TEST_SUMMARY suites={0} failed={1} seconds={2:N1}" -f `
    $selected.Count, $failed.Count, $total.Elapsed.TotalSeconds)
if ($failed.Count -gt 0) { exit 1 }
exit 0
