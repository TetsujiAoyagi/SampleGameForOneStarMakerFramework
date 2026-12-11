#requires -Version 7.0
<#
.SYNOPSIS
    unity-free-tests.ps1 の選択、結果行、終了コードの契約を、実際に suite を流して確かめる。
.DESCRIPTION
    dotnet SDK 8 が要る。StandIns suite の固定名のテスト（RunnerContractFixtureTests、RunnerNegativeControls）と、
    ContentDistribution suite を一時 directory に写した Assets で使う。出力は一時 directory に書き、最後に消す。
    負の対照（赤にならなければならない実行）を含むので、途中の dotnet の赤い出力は正常。
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$runnerPath = Join-Path $PSScriptRoot 'unity-free-tests.ps1'
$repoRoot = Split-Path -Parent $PSScriptRoot
$pwshPath = (Get-Process -Id $PID).Path
# pwsh を dotnet tool として入れた環境では、自 process は dotnet になる。
if ([IO.Path]::GetFileNameWithoutExtension($pwshPath) -ne 'pwsh') { $pwshPath = (Get-Command pwsh).Source }
$fixturePrefix = 'osm-unity-free-tests-'
$fixtureBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$fixtureRoot = Join-Path $fixtureBase ($fixturePrefix + [guid]::NewGuid().ToString('N'))
$outputRoot = Join-Path $fixtureRoot 'out'
$passed = 0

function Invoke-Runner {
    param([string[]]$Arguments)
    $output = & $pwshPath -NoProfile -File $runnerPath @Arguments -OutputRoot $outputRoot 2>&1 | Out-String
    $fields = @{}
    $line = [regex]::Match($output, '(?m)^UNITY_FREE_TEST_RESULT (.*)$')
    if ($line.Success) {
        foreach ($pair in [regex]::Matches($line.Groups[1].Value, '(\w+)=(\S*)')) { $fields[$pair.Groups[1].Value] = $pair.Groups[2].Value }
    }
    [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = $output; Result = $fields }
}

function Assert-Run {
    param([string]$Name, [object]$Run, [int]$ExitCode, [hashtable]$Expect = @{}, [string]$OutputPattern = '')
    $problems = @()
    if ($Run.ExitCode -ne $ExitCode) { $problems += "exit code $($Run.ExitCode), expected $ExitCode" }
    foreach ($key in $Expect.Keys) {
        if ("$($Run.Result[$key])" -cne "$($Expect[$key])") { $problems += "$key=$($Run.Result[$key]), expected $($Expect[$key])" }
    }
    if ($OutputPattern -and $Run.Output -notmatch $OutputPattern) { $problems += "output does not match /$OutputPattern/" }
    if ($problems.Count -gt 0) {
        Write-Host $Run.Output
        throw "FAILED: $Name -- $($problems -join '; ')"
    }
    $script:passed++
    Write-Host "ok: $Name"
}

try {
    [void](New-Item -ItemType Directory -Path $fixtureRoot)
    $fixture = 'OneStarMaker\.UnityFreeTests\.StandIns\.RunnerContractFixtureTests'
    $negative = 'OneStarMaker\.UnityFreeTests\.StandIns\.RunnerNegativeControls'

    # --- 引数の誤りは何も流さずに exit 2 ---
    foreach ($case in @(
            @{ Name = 'filter of only a separator'; Arguments = @('-Suite', 'StandIns', '-Filter', ';') },
            @{ Name = 'filter of only whitespace'; Arguments = @('-Suite', 'StandIns', '-Filter', ' ') },
            @{ Name = 'filter with a trailing separator'; Arguments = @('-Suite', 'StandIns', '-Filter', 'Plain;') },
            @{ Name = 'filter part with surrounding whitespace'; Arguments = @('-Suite', 'StandIns', '-Filter', 'Plain; Parameterized') },
            @{ Name = 'filter negation'; Arguments = @('-Suite', 'StandIns', '-Filter', '!Plain') },
            @{ Name = 'filter that is not a regular expression'; Arguments = @('-Suite', 'StandIns', '-Filter', 'Plain(') },
            @{ Name = 'filter without a suite'; Arguments = @('-Filter', 'Plain') },
            @{ Name = 'unknown suite'; Arguments = @('-Suite', 'NoSuchSuite') })) {
        $run = Invoke-Runner $case.Arguments
        Assert-Run "$($case.Name) is rejected" $run 2 @{} 'UNITY_FREE_TEST_ARGUMENT_ERROR'
        if ($run.Output -match 'UNITY_FREE_TEST_RESULT') { throw "FAILED: $($case.Name) still ran a suite" }
    }

    # --- 選択と件数 ---
    Assert-Run 'class name selects its 3 cases' (Invoke-Runner @('-Suite', 'StandIns', '-Filter', "$fixture\.")) 0 `
        @{ status = 'passed'; total = 3; passed = 3; failed = 0 }
    Assert-Run 'regular expression selects 1 test' (Invoke-Runner @('-Suite', 'StandIns', '-Filter', "$fixture\.Pl.+")) 0 `
        @{ status = 'passed'; total = 1; passed = 1 }
    Assert-Run 'two parts select the union' (Invoke-Runner @('-Suite', 'StandIns', '-Filter', "$fixture\.Plain;UnityLogRulesTests\.InfoAndWarning_DoNotFail")) 0 `
        @{ status = 'passed'; total = 2; passed = 2 }
    Assert-Run 'one variation of a parameterized test' (Invoke-Runner @('-Suite', 'StandIns', '-Filter', "$fixture\.Parameterized\(2,3\)")) 0 `
        @{ status = 'passed'; total = 1; passed = 1 }
    Assert-Run 'a filter that matches nothing is red' (Invoke-Runner @('-Suite', 'StandIns', '-Filter', 'NoSuchTestNameAnywhere')) 1 `
        @{ status = 'no-tests'; total = 0 }

    # --- 全件の実行は負の対照（explicit）を流さない ---
    $all = Invoke-Runner @('-Suite', 'StandIns')
    Assert-Run 'unfiltered run is green and leaves the negative controls out' $all 0 @{ status = 'passed'; failed = 0; skipped = 4 }

    # --- 負の対照: 実際の runner で赤になる ---
    Assert-Run 'unexpected error log and missing expected log fail in the runner' `
        (Invoke-Runner @('-Suite', 'StandIns', '-Filter', "$negative\.UnexpectedErrorLog_MustFail;$negative\.ExpectedLogThatNeverAppears_MustFail")) 1 `
        @{ status = 'failed'; total = 2; passed = 0; failed = 2; timeouts = 0 }
    Assert-Run 'a hanging test is cut by the default timeout and the next test still runs' `
        (Invoke-Runner @('-Suite', 'StandIns', '-Filter', "$negative\.Hang_MustBeCutByTheDefaultTimeout;$negative\.RunsAfterTheHang_MustPass")) 1 `
        @{ status = 'failed'; total = 2; passed = 1; failed = 1; timeouts = 1 } 'UNITY_FREE_TEST_NOTE suite=StandIns had a timeout'

    # --- ContentDistribution: 写した Assets で、製品だけを変えると filter 付きの実行が赤になる ---
    $assets = Join-Path $fixtureRoot 'Assets'
    foreach ($relative in @(
            'OneStarMaker/Scripts/Runtime/BuildContent',
            'OneStarMaker/Scripts/Runtime/AssetBuildContracts',
            'OneStarMaker/Tests/BuildContent/Distribution')) {
        $source = Join-Path $repoRoot "unity/Assets/$relative"
        foreach ($file in Get-ChildItem -LiteralPath $source -Filter '*.cs' -File -Recurse) {
            $target = Join-Path $assets (Join-Path $relative ([IO.Path]::GetRelativePath($source, $file.FullName)))
            [void](New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target))
            Copy-Item -LiteralPath $file.FullName -Destination $target
        }
    }
    $filtered = @('-Suite', 'ContentDistribution', '-Filter', 'ContentEvictionPolicyTests', '-UnityAssets', $assets)
    $baseline = Invoke-Runner $filtered
    Assert-Run 'filtered run on the copied Assets is green and ran the preflight' $baseline 0 @{ status = 'passed' } `
        'UNITY_FREE_TEST_PREFLIGHT suite=ContentDistribution status=passed'
    if ([int]$baseline.Result.total -lt 1) { throw 'FAILED: the filtered baseline ran no test' }

    $productIndex = Join-Path $assets 'OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectoryIndex.cs'
    $anchor = '    internal static class ContentEntryMatch'
    $text = [IO.File]::ReadAllText($productIndex)
    if (-not $text.Contains($anchor)) { throw 'FAILED: the anchor of the copied product type was not found' }
    [IO.File]::WriteAllText($productIndex, $text.Replace($anchor, "$anchor // changed in the product only"))
    Assert-Run 'product changed but copy not: the filtered run is red before any selected test runs' (Invoke-Runner $filtered) 1 `
        @{ status = 'preflight-failed'; total = 0 } 'UNITY_FREE_TEST_PREFLIGHT suite=ContentDistribution status=failed'

    # --- build の失敗で前回の trx を残さない ---
    $staleDirectory = Join-Path $outputRoot 'ContentDistribution'
    $stale = Join-Path $staleDirectory 'ContentDistribution.trx'
    [void](New-Item -ItemType Directory -Force -Path $staleDirectory)
    Set-Content -LiteralPath $stale -Value '<stale />' -Encoding utf8
    $empty = Join-Path $fixtureRoot 'EmptyAssets'
    [void](New-Item -ItemType Directory -Path $empty)
    $broken = Invoke-Runner @('-Suite', 'ContentDistribution', '-UnityAssets', $empty)
    Assert-Run 'a build failure is red and reports no result file' $broken 1 @{ status = 'build-failed'; total = 0; results = '' }
    if (Test-Path -LiteralPath $stale) { throw 'FAILED: the result file of an earlier run survived a build failure' }
    $passed++
    Write-Host 'ok: the result file of an earlier run is removed'

    Write-Host "unity-free-tests runner: $passed passed"
}
finally {
    $full = [IO.Path]::GetFullPath($fixtureRoot)
    if (-not $full.StartsWith($fixtureBase, [StringComparison]::OrdinalIgnoreCase) -or
        -not ([IO.Path]::GetFileName($full)).StartsWith($fixturePrefix, [StringComparison]::Ordinal)) {
        throw "fixture cleanup の対象外パスを拒否した: $full"
    }
    if (Test-Path -LiteralPath $full) { Remove-Item -LiteralPath $full -Recurse -Force }
}
