<#
.SYNOPSIS
    S4-4b-3（単位に分けた revision を起動の key から始める）の Play の検証の case の列を実行する。
.DESCRIPTION
    起動の key から単位の revision を始める観測の driver（docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md「起動の key から単位の revision を始める（Editor、6000.6.9f1）」と「測り直し」）。実機の検証の基盤
    （tools/Harness/Scenario.psm1）の上の scenario `s44b3` で、検証用の checkout X を 1 つ使い、
    Build → Start の順に、`run-tests.ps1 -Filter '^<case の完全名>$' -ExpectedTotal 1` を 1 case ずつ別の Unity process で走らせる。
    checkout の用意と事前確認、process の起動と終了の確認、patch の適用と復元、run の root と外部 root、証拠の置き場は基盤が持つ
    （契約は tools/Harness/README.md の「実機の検証の scenario」）。この file が持つのは S4-4b-3 に固有の物だけ:
    case の列、test の名前、Unity に渡す環境変数、Start に当てる source の遮断の patch、退避する証拠。

    Unity 側の test は、外部 root（S44B3_ROOT）の下に取得元（o）・cache root A（a）・record（rec/<case>.json）を書く。
    Build は版 2 の head を書き、publish した revision.json と head の生の bytes を rec/ に複製する（判定 C の計算し直しの入力）。
    Start は、fixture の payload の source を消す S4-4b-1 と同じ patch を当てて走る。
    各 case の body は、基盤が失敗を記録しても、その case の record（Build は複製した bytes も）を evidence/<case>/<試行>/ へ退避してから戻る。

    この driver は合否を判定しない。答えは判定の担当が record から読む（S4-4b-3 で使った導出の規則は git の commit 49b4664b の docs/handoff/CONTENT_UNIT_PLAY_ENTRY.md §5）。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。Unity 側の record にも同じ値が入る。省けば UTC の時刻から作る
    （止まった run を続ける時は同じ値と -Only を渡す）。
.PARAMETER Only
    走らせる case（既定は全て）。止まった run を同じ RunId で続ける時に使う。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Head
    対象の commit（GO 候補 head）。省くと driver のある checkout の HEAD になる。
.PARAMETER Checkout
    checkout X（登録した検証用の checkout）。省けば基盤が `<主の worktree の親>\osm-v\s44b3-X` を用意する。
#>
[CmdletBinding()]
param(
    [string]$RunId = '',
    [string[]]$Only = @(),
    [switch]$DryRun,
    [Alias('Commit')][string]$Head = '',
    [Alias('XRoot')][string]$Checkout = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

if (-not $RunId) { $RunId = 'r' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss', [Globalization.CultureInfo]::InvariantCulture) }

$class = 'OneStarMaker.Tests.Editor.ContentUnits.ContentUnitEntryCases'
# source の遮断。S4-4b-1 と同じ patch: fixture の payload の source とその .meta を消す。probe の script と test は残す。
$cutoffPatch = 'unity/Assets/OneStarMaker/Tests/Editor/ContentUnits/source-cutoff.patch'

# case の列。Record は Unity 側が書く record の名前、Patches は Unity の起動の前に当てる patch。
# Copies は record の隣に Unity 側が複製する生の bytes（Build だけ）。
$cases = @(
    @{ Name='Build'; Test='Build'; Record='build'; Patches=@(); Copies=@('revision.json', 'head.json') }
    @{ Name='Start'; Test='Start'; Record='start'; Patches=@($cutoffPatch); Copies=@() }
)
$caseByName = @{}
foreach ($case in $cases) { $caseByName[$case.Name] = $case }

# step.json に Unity の終了コード（整数）があるか。
function Test-UnityExitCode([string]$StepPath) {
    if (-not $StepPath -or -not (Test-Path -LiteralPath $StepPath)) { return $false }
    try {
        $step = Get-Content -Raw -LiteralPath $StepPath | ConvertFrom-Json -AsHashtable
        return $step.ContainsKey('process') -and $null -ne $step.process -and ($step.process.exitCode -is [long] -or $step.process.exitCode -is [int])
    } catch { return $false }
}

# その case の record と複製した bytes を証拠へ退避する。無い物は、無いことを書いた file を残す（欠けを取り違えない）。
function Save-CaseEvidence([psobject]$Context, [hashtable]$Case, [string]$Root) {
    $saved = @()
    foreach ($name in @("$($Case.Record).json") + @($Case.Copies)) {
        $path = Join-Path $Root "rec/$name"
        if (Test-Path -LiteralPath $path) { [void](Save-ScenarioArtifact $Context -Name $name -Path $path); $saved += $name; continue }
        [void](Save-ScenarioArtifact $Context -Name "$name.missing.txt" -Content "not written: $path")
        $saved += "$name.missing.txt"
    }
    return @($saved)
}

$runCase = {
    param($context)
    $case = $script:caseByName[$context.Case]
    $root = Get-ScenarioDirectory $context -Purpose 'units'
    $process = "$($context.Case).a$($context.Attempt.Number)"
    $environment = @{ S44B3_ROOT=$root; S44B3_RUN_ID=$context.RunId; S44B3_PROCESS=$process }
    $filter = '^' + [regex]::Escape("$script:class.$($case.Test)") + '$'
    $run = $null
    $saved = @()
    try {
        $r = Invoke-ScenarioTests $context -Filter $filter -ExpectedTotal 1 -Environment $environment
        $run = [ordered]@{ filter=$filter; status=$r.Status; total=$r.Total; stepPath=$r.StepPath; terminationConfirmed=$r.TerminationConfirmed
            unityExitCodePresent=(Test-UnityExitCode $r.StepPath) }
    } finally {
        if (-not $context.DryRun) { $saved = Save-CaseEvidence $context $case $root }
    }
    return @{ process=$process; root=$root; run=$run; evidence=@($saved) }
}

# 基盤が戻した後に、scenario の形の行を driver.jsonl に足す（event の key を持たない行）。
$writeCaseLine = {
    param($context, $result)
    $case = $script:caseByName[$context.Case]
    $value = $result.BodyValue
    # 配列の欄は、1 件でも JSON の配列になるよう、型を付けた変数に持つ（$() と if の式は 1 件を展開する）。
    [object[]]$evidence = @()
    $process = $null
    $run = $null
    if ($null -ne $value) { $evidence = @($value.evidence); $process = $value.process; $run = $value.run }
    [object[]]$patches = @($case.Patches)
    Write-ScenarioRecord $context ([ordered]@{ case=$case.Name; attempt=$context.Attempt.Number; process=$process; patches=$patches
        run=$run; evidence=$evidence; gitStatusSame=$result.GitStatusSame })
}

$scenario = New-Scenario -Name 's44b3' -Checkout 'X'
foreach ($case in $cases) {
    Add-ScenarioCase $scenario -Name $case.Name -Checkout 'X' -Patches $case.Patches -Body $runCase -After $writeCaseLine
}

$checkoutRoots = @{}
if ($Checkout) { $checkoutRoots.X = $Checkout }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Head
if ($result.RunRoot) { Write-Host "[s44b3] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
