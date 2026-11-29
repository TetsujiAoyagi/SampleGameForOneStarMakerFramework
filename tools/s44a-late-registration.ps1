<#
.SYNOPSIS
    S4-4a（load の後の Content Directory の登録の実測）の case の列を実行する。
.DESCRIPTION
    判定 C の実行担当が呼ぶ driver（docs/handoff/LATE_DIRECTORY_REGISTRATION_SPIKE.md §5）。実機の検証の基盤
    （tools/Harness/Scenario.psm1）の上の scenario `s44a` で、検証用の checkout X を 1 つ使い、
    Builds（第 1 process）→ 15 の round（AloneA・AloneB・Control・LateKeep・LateDrop を 3 つの process ずつ）→ Verdict の順に、
    `run-tests.ps1 -Filter <test>$` を 1 case ずつ別の Unity process で走らせる。
    checkout の用意と事前確認、process の起動と終了の確認、run の root と外部 root、証拠の置き場は基盤が持つ
    （契約は tools/Harness/README.md の「実機の検証の scenario」）。この file が持つのは S4-4a に固有の物だけ:
    case の列、test の名前、Unity に渡す環境変数、退避する証拠。

    Unity 側の test は、外部 root（S44A_ROOT）の下に build の出力と process ごとの record（records/<case>.a<試行>.jsonl）を書く。
    各 case の body は、基盤が失敗を記録しても、その試行の record を evidence/<case>/<試行>/ へ退避してから戻る。

    この driver は合否を判定しない。答えは判定の担当が record の観測の行から HANDOFF §2.5 の表で読む。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。Unity 側の record にも同じ値が入る。
.PARAMETER Only
    走らせる case（既定は全て）。止まった run を同じ RunId で続ける時、採れない試行を取り直す時に使う。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Commit
    対象の commit（GO 候補 head）。省くと driver のある checkout の HEAD になる。
.PARAMETER XRoot
    checkout X（登録した検証用の checkout）。省けば基盤が `<主の worktree の親>\osm-v\s44a-X` を用意する。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [string[]]$Only = @(),
    [switch]$DryRun,
    [string]$Commit = '',
    [string]$XRoot = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

$namespace = 'OneStarMaker.Tests.Editor.Spikes.LateRegistration'
$rounds = @('AloneA', 'AloneB', 'Control', 'LateKeep', 'LateDrop')
$processesPerRound = 3

# case の列。Filters は 1 つずつ別の Unity process で走らせる test（末尾の $ で 1 件に絞る。Total は期待する実行件数、-1 は 1 件以上）。
$cases = [Collections.Generic.List[object]]::new()
$cases.Add(@{ Name='Builds'; Kind='builds'; Filters=@(@{ Filter="$namespace.LateBuilds.FirstProcess`$"; Total=1 }) })
foreach ($round in $rounds) {
    foreach ($n in 1..$processesPerRound) {
        $cases.Add(@{ Name="$round-$n"; Kind='round'; Filters=@(@{ Filter="$namespace.LateRounds.$round`$"; Total=1 }) })
    }
}
$cases.Add(@{ Name='Verdict'; Kind='verdict'; Filters=@(@{ Filter="$namespace.LateVerdictTests"; Total=-1 }, @{ Filter="$namespace.LateVerdictReport.Judge`$"; Total=1 }) })
$caseByName = @{}
foreach ($case in $cases) { $caseByName[$case.Name] = $case }

# step.json に Unity の終了コード（整数）があるか。無い試行は、止めた記録が無ければ採らない（HANDOFF §2.5 の「試行の採否」）。
function Test-UnityExitCode([string]$StepPath) {
    if (-not $StepPath -or -not (Test-Path -LiteralPath $StepPath)) { return $false }
    try {
        $step = Get-Content -Raw -LiteralPath $StepPath | ConvertFrom-Json -AsHashtable
        return $step.ContainsKey('process') -and $null -ne $step.process -and ($step.process.exitCode -is [long] -or $step.process.exitCode -is [int])
    } catch { return $false }
}

# その試行の record と、case に応じた出力を証拠へ退避する。無い物は、無いことを書いた file を残す（欠けを取り違えない）。
function Save-CaseEvidence([psobject]$Context, [hashtable]$Case, [string]$Root, [string]$Process) {
    $saved = [Collections.Generic.List[string]]::new()
    $items = @(@{ Name='record.jsonl'; Path=(Join-Path $Root "records/$Process.jsonl") })
    if ($Case.Kind -eq 'builds') {
        $items += @{ Name='first-facts.json'; Path=(Join-Path $Root 'first-facts.json') }
        $items += @{ Name='layout-A.json'; Path=(Join-Path $Root 'layouts/A/ContentLayout.json') }
        $items += @{ Name='layout-B.json'; Path=(Join-Path $Root 'layouts/B/ContentLayout.json') }
    }
    if ($Case.Kind -eq 'verdict') { $items = @(@{ Name='verdict.json'; Path=(Join-Path $Root 'verdict.json') }) }
    foreach ($item in $items) {
        if (Test-Path -LiteralPath $item.Path) { [void](Save-ScenarioArtifact $Context -Name $item.Name -Path $item.Path); $saved.Add($item.Name) }
        else { [void](Save-ScenarioArtifact $Context -Name "$($item.Name).missing.txt" -Content "not written: $($item.Path)"); $saved.Add("$($item.Name).missing.txt") }
    }
    return @($saved)
}

$runCase = {
    param($context)
    $case = $script:caseByName[$context.Case]
    $root = Get-ScenarioDirectory $context -Purpose 'spike'
    $process = "$($context.Case).a$($context.Attempt.Number)"
    $environment = @{ S44A_ROOT=$root; S44A_RUN_ID=$context.RunId; S44A_PROCESS=$process }
    $runs = [Collections.Generic.List[object]]::new()
    $saved = @()
    try {
        foreach ($f in $case.Filters) {
            $r = Invoke-ScenarioTests $context -Filter $f.Filter -ExpectedTotal $f.Total -Environment $environment
            $runs.Add([ordered]@{ filter=$f.Filter; status=$r.Status; total=$r.Total; stepPath=$r.StepPath; terminationConfirmed=$r.TerminationConfirmed
                unityExitCodePresent=(Test-UnityExitCode $r.StepPath) })
        }
    } finally {
        if (-not $context.DryRun) { $saved = Save-CaseEvidence $context $case $root $process }
    }
    return @{ process=$process; root=$root; runs=@($runs); evidence=@($saved) }
}

# 基盤が戻した後に、scenario の形の行を driver.jsonl に足す（event の key を持たない行）。
$writeCaseLine = {
    param($context, $result)
    $case = $script:caseByName[$context.Case]
    $value = $result.BodyValue
    # 配列の欄は、1 件でも JSON の配列になるよう、型を付けた変数に持つ（$() と if の式は 1 件を展開する）。
    [object[]]$runs = @()
    [object[]]$evidence = @()
    $process = $null
    if ($null -ne $value) { $runs = @($value.runs); $evidence = @($value.evidence); $process = $value.process }
    Write-ScenarioRecord $context ([ordered]@{ case=$case.Name; kind=$case.Kind; attempt=$context.Attempt.Number
        process=$process; runs=$runs; evidence=$evidence; gitStatusSame=$result.GitStatusSame })
}

$scenario = New-Scenario -Name 's44a' -Checkout 'X'
foreach ($case in $cases) {
    Add-ScenarioCase $scenario -Name $case.Name -Checkout 'X' -Body $runCase -After $writeCaseLine
}

$checkoutRoots = @{}
if ($XRoot) { $checkoutRoots.X = $XRoot }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[s44a] done: $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
