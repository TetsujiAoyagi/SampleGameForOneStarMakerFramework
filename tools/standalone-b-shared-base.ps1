<#
.SYNOPSIS
    共有版を作る checkout と使う checkout の間で、検査つきの上書きの計画（ContentOverlayPlanner.PlanChecked）を通す case の列を実行する。
.DESCRIPTION
    実機の検証の基盤（tools/Harness/Scenario.psm1。契約は tools/Harness/README.md の「実機の検証の scenario」）の上の scenario `standalone-b` で、
    2 つの検証用の checkout（X: 提供、Y: 利用）を使い、provide(X) → no-edit(Y) → edit(Y) → script-only(Y) → delete(Y) の順に、
    `run-tests.ps1 -Filter '^<case の完全名>$' -ExpectedTotal 1` を 1 case ずつ別の Unity process で走らせる。
    checkout の用意と事前確認、process の終了の確認、patch の適用と復元、証拠の置き場は基盤が持つ。この file が持つのは、case の列、
    test の名前、patch、Unity に渡す環境変数、退避する record だけである。

    Unity 側の test（BuildStandaloneSharedBaseCases）は、全 case で同じ外部 root（STANDALONE_B_ROOT）の下に取得元・cache・出力先・
    record（rec/<case>.<段>.json）を書く。Y の case は provide の publish を取得するので、provide を先に通す。
    record は期待を確かめる前に書くので、test が落ちた case でも、その時点までの record を evidence へ退避する。

    この driver は合否を判定しない。exit 0 は基盤の操作が全て通り、選んだ case が最後まで走った事だけを示す（test が落ちても 0 になりうるので、
    case ごとの step を見る）。case が当てた物の外を変えていない事は、基盤が戻す前に取る restore-before.* で読む。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。省けば UTC の時刻から作る（止まった run を続ける時は同じ値と -Only を渡す）。
.PARAMETER Only
    走らせる case（既定は全て）。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Commit
    対象の commit。省くと driver のある checkout の HEAD になる。
.PARAMETER XCheckout
    提供する側の検証用の checkout。省けば基盤が用意する。
.PARAMETER YCheckout
    利用する側の検証用の checkout。省けば基盤が用意する。
#>
[CmdletBinding()]
param(
    [string]$RunId = '',
    [string[]]$Only = @(),
    [switch]$DryRun,
    [string]$Commit = '',
    [string]$XCheckout = '',
    [string]$YCheckout = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

if (-not $RunId) { $RunId = 'r' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss', [Globalization.CultureInfo]::InvariantCulture) }

$class = 'OneStarMaker.Tests.Editor.BuildStandalone.BuildStandaloneSharedBaseCases'
$patchRoot = 'unity/Assets/OneStarMaker/Tests/Editor/BuildStandalone/Patches'

# case の列。Records は Unity 側が書く record の名前、Patches は Unity の起動の前に当てる patch。
$cases = @(
    @{ Name='provide'; Checkout='X'; Test='Provide'; Records=@('provide'); Patches=@() }
    @{ Name='no-edit'; Checkout='Y'; Test='NoEdit'; Records=@('no-edit.checked'); Patches=@() }
    @{ Name='edit'; Checkout='Y'; Test='Edit'; Records=@('edit.checked', 'edit.build', 'edit.again'); Patches=@("$patchRoot/edit.patch") }
    @{ Name='script-only'; Checkout='Y'; Test='ScriptOnly'; Records=@('script-only.stopped', 'script-only.accepted'); Patches=@("$patchRoot/script-only.patch") }
    @{ Name='delete'; Checkout='Y'; Test='Delete'; Records=@('delete.stopped', 'delete.accepted', 'delete.build'); Patches=@("$patchRoot/delete.patch") }
)
$caseByName = @{}
foreach ($case in $cases) { $caseByName[$case.Name] = $case }

$runCase = {
    param($context)
    $case = $script:caseByName[$context.Case]
    $root = Get-ScenarioDirectory $context -Purpose 'shared'
    $filter = '^' + [regex]::Escape("$script:class.$($case.Test)") + '$'
    $run = $null
    # 配列の欄は、1 件でも JSON の配列になるよう、型を付けた変数に持つ。
    [object[]]$evidence = @()
    try {
        $r = Invoke-ScenarioTests $context -Filter $filter -ExpectedTotal 1 -Environment @{ STANDALONE_B_ROOT=$root }
        $run = [ordered]@{ filter=$filter; status=$r.Status; total=$r.Total; stepPath=$r.StepPath; terminationConfirmed=$r.TerminationConfirmed }
    } finally {
        if (-not $context.DryRun) {
            foreach ($record in $case.Records) {
                $path = Join-Path $root "rec/$record.json"
                # 無い record は、無い事を書いた file を残す（欠けを取り違えない）。
                if (Test-Path -LiteralPath $path) { [void](Save-ScenarioArtifact $context -Name "$record.json" -Path $path); $evidence += "$record.json" }
                else { [void](Save-ScenarioArtifact $context -Name "$record.missing.txt" -Content "not written: $path"); $evidence += "$record.missing.txt" }
            }
        }
    }
    return @{ root=$root; run=$run; evidence=$evidence }
}

$scenario = New-Scenario -Name 'standalone-b' -Checkout 'X', 'Y'
foreach ($case in $cases) {
    Add-ScenarioCase $scenario -Name $case.Name -Checkout $case.Checkout -Patches $case.Patches -Body $runCase
}

$checkoutRoots = @{}
if ($XCheckout) { $checkoutRoots.X = $XCheckout }
if ($YCheckout) { $checkoutRoots.Y = $YCheckout }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[standalone-b] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
