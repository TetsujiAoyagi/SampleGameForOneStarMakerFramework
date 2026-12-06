<#
.SYNOPSIS
    S4-4b-4（単位に分けた base に手元の上書きを重ねる）の Play の検証の case の列を実行する。
.DESCRIPTION
    実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s44b4` で、検証用の checkout X を 1 つ使い、
    Build → E1 → E2 → E3 → E4 の順に、`run-tests.ps1 -Filter '^<case の完全名>$' -ExpectedTotal 1` を 1 case ずつ別の Unity process で走らせる。
    checkout の用意と事前確認、process の起動と終了の確認、patch の適用と復元、run の root と外部 root、証拠の置き場は基盤が持つ
    （契約は tools/Harness/README.md の「実機の検証の scenario」）。この file が持つのは S4-4b-4 に固有の物だけ:
    case の列、test の名前、Unity に渡す環境変数、各 case に当てる手元の編集の patch、退避する証拠。

    Unity 側の test は、外部 root（S44B4_ROOT）の下に取得元（o）・目的 build の公開（w）・case ごとの cache root（c-<case>、w-<case>）・
    record（rec/build.json と rec/<case>.jsonl）を書く。Build は patch を当てない checkout で、同じ source から単位に分けた revision と
    目的 build の両方を作る。E1 は TexU1 と GroupData の値、E2 は TexCommon、E3 は TexCommon と U2 の folder の source の遮断を当てる。E4 は patch なし。
    E の record は JSON Lines で、要求の開始の行はその時点で file に残る（異常終了でも「開始の行があり結果の行が無い」と読める）。
    各 case の body は、基盤が失敗を記録しても、その case の record を evidence/<case>/<試行>/ へ退避してから戻る。

    この driver は合否を判定しない。答えは判定の担当が record から読む（観測の値は docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md の「単位の base に上書きを重ねる（Editor、6000.6.9f1）」、
    期待と答えの写し方は git の commit a492dd799ac60b23566f5c607f494ded66a25d8b の docs/handoff/CONTENT_UNIT_OVERLAY.md の §2.7 と §5）。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。Unity 側の record にも同じ値が入る。省けば UTC の時刻から作る
    （止まった run を続ける時は同じ値と -Only を渡す）。
.PARAMETER Only
    走らせる case（既定は全て）。E の case は Build の record を読むので、Build を走らせた同じ RunId で続ける。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Head
    対象の commit（GO 候補 head）。省くと driver のある checkout の HEAD になる。
.PARAMETER Checkout
    checkout X（登録した検証用の checkout）。省けば基盤が `<主の worktree の親>\osm-v\s44b4-X` を用意する。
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

$class = 'OneStarMaker.Tests.Editor.ContentUnits.ContentUnitOverlayCases'
$patchRoot = 'unity/Assets/OneStarMaker/Tests/Editor/ContentUnits'
# 手元の編集の固定 patch（Editor で asset を編集して git diff で作った）。E3 は TexCommon の編集に U2 の folder の source の遮断を重ねる。
$editTexU1GroupData = "$patchRoot/overlay-edit-texu1-groupdata.patch"
$editTexCommon = "$patchRoot/overlay-edit-texcommon.patch"
$cutoffU2 = "$patchRoot/overlay-cutoff-u2.patch"

# case の列。Record は Unity 側が書く record の file の名前、Patches は Unity の起動の前に当てる patch。
$cases = @(
    @{ Name='Build'; Test='Build'; Record='build.json'; Patches=@() }
    @{ Name='E1'; Test='E1'; Record='E1.jsonl'; Patches=@($editTexU1GroupData) }
    @{ Name='E2'; Test='E2'; Record='E2.jsonl'; Patches=@($editTexCommon) }
    @{ Name='E3'; Test='E3'; Record='E3.jsonl'; Patches=@($editTexCommon, $cutoffU2) }
    @{ Name='E4'; Test='E4'; Record='E4.jsonl'; Patches=@() }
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

# その case の record を証拠へ退避する。無ければ、無いことを書いた file を残す（欠けを取り違えない）。
function Save-CaseEvidence([psobject]$Context, [hashtable]$Case, [string]$Root) {
    $name = $Case.Record
    $path = Join-Path $Root "rec/$name"
    if (Test-Path -LiteralPath $path) { [void](Save-ScenarioArtifact $Context -Name $name -Path $path); return @($name) }
    [void](Save-ScenarioArtifact $Context -Name "$name.missing.txt" -Content "not written: $path")
    return @("$name.missing.txt")
}

$runCase = {
    param($context)
    $case = $script:caseByName[$context.Case]
    $root = Get-ScenarioDirectory $context -Purpose 'units'
    $process = "$($context.Case).a$($context.Attempt.Number)"
    $environment = @{ S44B4_ROOT=$root; S44B4_RUN_ID=$context.RunId; S44B4_PROCESS=$process }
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

$scenario = New-Scenario -Name 's44b4' -Checkout 'X'
foreach ($case in $cases) {
    Add-ScenarioCase $scenario -Name $case.Name -Checkout 'X' -Patches $case.Patches -Body $runCase -After $writeCaseLine
}

$checkoutRoots = @{}
if ($Checkout) { $checkoutRoots.X = $Checkout }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Head
if ($result.RunRoot) { Write-Host "[s44b4] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
