<#
.SYNOPSIS
    S4-4b-9（単位の間で id が同じで bytes の違う shader の描画）の実機の case E1・S・Cleanup の列を実行する。
.DESCRIPTION
    動作確認と実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s44b9` で、検証用の checkout X を
    1 つ使い、HANDOFF（docs/handoff/CONTENT_UNIT_SHADER_RENDER.md）の §5 の検証経路の順に走らせる。

    - E1: batch の Unity で SampleGameUnitReleaseBatch.Run（spring-full）を呼び、run の取得元の root へ単位の revision を出す（graphics なし）。
      各単位の directory の Unity の manifest（`.json`）と BuildManifestHash.txt、batch の区間に作られた BuildHistory の ContentLayout.json を退避する。
    - S: 合成の fixture の build の process と round の process を、D-3 の順（Build → RPE → REP → RBoth → RBothRev → PP → PE → RA → R0。
      9 process）に `Invoke-ScenarioTests -WithGraphics` で 1 つずつ走らせる。各呼び出しは完全名を escape した `^…$` の filter と
      `-ExpectedTotal 1`。前の round が失敗しても次を呼ぶ。build の process が Passed でない時だけ、round を呼ばずに記録する。
      最後に run の外部 root の記録（record・dump・PNG・出力・layout・variant の記録）を全て証拠へ退避する。
    - Cleanup: この run が書いた管理する file（取得元と cache の設定、Search の起動時の索引を止める設定）を書く前へ戻す。

    期限は round の test の NUnit [Timeout]（30 分）と build の test の [Timeout]（60 分）で付ける（基盤は run-tests.ps1 の process を止めない）。
    この driver は合否を判定しない。照合は判断担当が保存された原記録で HANDOFF §2.5 のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。省けば UTC の時刻から作る（止まった run を続ける時は同じ値と -Only を渡す）。
.PARAMETER Only
    走らせる case（既定は全て: E1、S、Cleanup）。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Head
    対象の commit（implementation head）。省くと driver のある checkout の HEAD になるので、実行担当は省かない。
.PARAMETER Checkout
    checkout X（登録した検証用の checkout）。省けば基盤が `<主の worktree の親>\osm-v\s44b9-X` を用意する。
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

$purpose = 'spring-full'
$target = 'StandaloneWindows64-Player'
$deliverySettings = 'unity/UserSettings/OSMContentDelivery.json'
$originSettings = 'unity/UserSettings/OSMContentOrigin.json'
$searchSettings = 'unity/UserSettings/Search.settings'
$resultFile = 'artifacts/bs2b/batch/last-unit-result.json'
$buildHistory = 'unity/Library/BuildHistory'
$headRelative = ".origin/$purpose/$target.json"
$batchMethod = 'SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run'
# E1 の上限（単位ごとに Unity の build が直列に走る。S4-4b-5 と同じ）。
$releaseTimeoutMs = 7200000
# S の環境変数（ShaderUnitRun.RootVariable）と test の完全名（D-3 の順）。
$rootVariable = 'OSM_S44B9_RUN'
$namespace = 'OneStarMaker.Tests.Editor.Spikes.ShaderUnits'
$buildTest = "$namespace.ShaderUnitBuilds.Build"
$rounds = @('RPE', 'REP', 'RBoth', 'RBothRev', 'PP', 'PE', 'RA', 'R0')

# ─── 証拠 ───

function Save-Evidence([psobject]$Context, [string]$Name, [AllowNull()] [object]$Content = $null, [string]$Path = '') {
    # -DryRun では基盤の関数が値を返さないので、証拠を残さない（空の値を証拠と取り違えない）。
    if ($Context.DryRun) { return $null }
    if ($Path) {
        if (-not (Test-Path -LiteralPath $Path)) { return Save-ScenarioArtifact $Context -Name "$Name.missing.txt" -Content "not found: $Path" }
        return Save-ScenarioArtifact $Context -Name $Name -Path $Path
    }
    return Save-ScenarioArtifact $Context -Name $Name -Content $Content
}

function Get-EvidenceName([string]$Prefix, [string]$Relative) {
    # 証拠の名前は英数字を . _ - 1 つで区切った 64 文字まで。相対 path の区切りと他の文字を - にする。
    $name = ($Prefix + '-' + $Relative) -replace '[^A-Za-z0-9._-]', '-' -replace '[._-]{2,}', '-'
    return $name.Trim('.', '_', '-')
}

function Save-Tree([psobject]$Context, [string]$Prefix, [string]$Root) {
    # root の下の全 file を証拠へ写し、証拠の名前と相対 path・bytes の対応を返す（case の記録と証拠の index に残す）。
    $saved = @()
    if ($Context.DryRun -or -not (Test-Path -LiteralPath $Root)) { return $saved }
    $full = [IO.Path]::GetFullPath($Root).TrimEnd('\', '/')
    foreach ($file in @(Get-ChildItem -LiteralPath $full -File -Recurse -Force | Sort-Object FullName)) {
        $relative = $file.FullName.Substring($full.Length + 1).Replace('\', '/')
        $name = Get-EvidenceName $Prefix $relative
        [void](Save-Evidence $Context -Name $name -Path $file.FullName)
        $saved += [ordered]@{ name=$name; path=$relative; bytes=$file.Length }
    }
    return $saved
}

function Get-ChildNames([string]$Root) {
    if (-not (Test-Path -LiteralPath $Root)) { return @() }
    return @(Get-ChildItem -LiteralPath $Root -Directory -Force | ForEach-Object { $_.Name })
}

# ─── E1: 実データを単位に分けて出し、manifest と layout を退避する ───

$runRelease = {
    param($context)
    $origin = Get-ScenarioDirectory $context -Purpose 'origin'
    $cache = Get-ScenarioDirectory $context -Purpose 'cache'
    [void](Set-ScenarioFile $context -Checkout 'X' -Path $script:originSettings -Content (ConvertTo-Json -InputObject ([ordered]@{ originRoot=$origin; lanBaseUrl='' })))
    [void](Set-ScenarioFile $context -Checkout 'X' -Path $script:deliverySettings -Content (ConvertTo-Json -InputObject ([ordered]@{ cacheRoot=$cache; budget=10737418240 })))
    # Search の起動時の索引を止める（S4-4b-5 の driver と同じ理由。製品の経路に関わらない Editor の背景の仕事を区間の外へ出す）。
    [void](Set-ScenarioFile $context -Checkout 'X' -Path $script:searchSettings -Content "indexOnEditorStartup = false`n")
    Write-ScenarioRecord $context ([ordered]@{ step='settings'; case=$context.Case; originRoot=$origin; cacheRoot=$cache })
    $root = $context.Roots['X']
    $historyRoot = Join-Path $root $script:buildHistory
    $historyBefore = Get-ChildNames $historyRoot
    $started = [DateTime]::UtcNow
    $batch = Invoke-ScenarioBatch $context -Method $script:batchMethod -Arguments '-osmPurpose', $script:purpose -TimeoutMs $script:releaseTimeoutMs -KillOnTimeout
    $summary = [ordered]@{ case='E1'; startedUtc=$started.ToString('o'); durationMs=[long]([DateTime]::UtcNow - $started).TotalMilliseconds
        batch=[ordered]@{ status=$batch.Status; exitCode=$batch.ExitCode; signaled=$batch.Signaled; forced=$batch.Forced; logPath=$batch.LogPath; pid=$batch.Pid } }
    if ($context.DryRun) { return $summary }

    [void](Save-Evidence $context -Name 'last-unit-result.json' -Path (Join-Path $root $script:resultFile))
    $headPath = Join-Path $origin $script:headRelative
    [void](Save-Evidence $context -Name 'head.json' -Path $headPath)
    $summary.units = @()
    if (Test-Path -LiteralPath $headPath) {
        $head = Get-Content -Raw -LiteralPath $headPath | ConvertFrom-Json
        $revision = "$($head.revision)"
        $indexPath = Join-Path $origin "$revision/revision.json"
        $summary.head = [ordered]@{ revision=$revision; manifestSha256="$($head.manifestSha256)"; form="$($head.form)"; path="$($head.path)" }
        if (Test-Path -LiteralPath $indexPath) {
            [void](Save-Evidence $context -Name 'revision.json' -Path $indexPath)
            $index = Get-Content -Raw -LiteralPath $indexPath | ConvertFrom-Json
            foreach ($unit in @($index.units)) {
                $unitRoot = Join-Path $origin "$($unit.identity)"
                [void](Save-Evidence $context -Name "unit-$($unit.name)-transport.json" -Path (Join-Path $unitRoot 'transport.json'))
                # 単位の directory（transport の content/）の直下の Unity の manifest（.json）と BuildManifestHash.txt（D-0）。
                $content = Join-Path $unitRoot 'content'
                $files = @()
                if (Test-Path -LiteralPath $content) {
                    foreach ($file in @(Get-ChildItem -LiteralPath $content -File -Force | Where-Object { $_.Extension -ieq '.json' -or $_.Name -ceq 'BuildManifestHash.txt' } | Sort-Object Name)) {
                        $name = Get-EvidenceName "unit-$($unit.name)" $file.Name
                        [void](Save-Evidence $context -Name $name -Path $file.FullName)
                        $files += [ordered]@{ name=$name; file=$file.Name; bytes=$file.Length }
                    }
                }
                $summary.units += [ordered]@{ name="$($unit.name)"; identity="$($unit.identity)"; contentExists=(Test-Path -LiteralPath $content); saved=$files }
            }
        }
    }
    # batch の区間に作られた build の directory の ContentLayout.json（区間の前後の一覧の差。D-0 の対は判断担当が BuildManifestHash で決める）。
    $created = @(Get-ChildNames $historyRoot | Where-Object { $historyBefore -notcontains $_ } | Sort-Object)
    $summary.buildHistory = @()
    for ($i = 0; $i -lt $created.Count; $i++) {
        $layout = Join-Path $historyRoot "$($created[$i])/ContentLayout.json"
        [void](Save-Evidence $context -Name "e1-bh$i-ContentLayout.json" -Path $layout)
        $summary.buildHistory += [ordered]@{ name="e1-bh$i-ContentLayout.json"; directory=$created[$i]; exists=(Test-Path -LiteralPath $layout) }
    }
    [void](Save-Evidence $context -Name 'e1.json' -Content (ConvertTo-Json -InputObject $summary -Depth 6))
    return $summary
}

# ─── S: 合成の fixture の build と round ───

function Get-ExactFilter([string]$FullName) { return '^' + [regex]::Escape($FullName) + '$' }

$runSynthetic = {
    param($context)
    $shaderRoot = Get-ScenarioDirectory $context -Purpose 'shader'
    $environment = @{ $script:rootVariable = $shaderRoot }
    $processes = @()
    $build = Invoke-ScenarioTests $context -WithGraphics -Filter (Get-ExactFilter $script:buildTest) -ExpectedTotal 1 -Environment $environment
    $processes += [ordered]@{ process='Build'; test=$script:buildTest; status=$build.Status; total=$build.Total; stepPath=$build.StepPath; stepIsCurrent=$build.StepIsCurrent; terminationConfirmed=$build.TerminationConfirmed }
    $buildPassed = $context.DryRun -or ($build.Status -ceq 'passed')
    if (-not $buildPassed) {
        # build の process が失敗した時だけ、round を呼ばずに記録する（HANDOFF §5）。
        Write-ScenarioRecord $context ([ordered]@{ step='rounds-skipped'; case=$context.Case; reason='the build process did not pass'; buildStatus=$build.Status })
    }
    else {
        foreach ($round in $script:rounds) {
            $test = "$($script:namespace).ShaderUnitRounds.$round"
            $r = Invoke-ScenarioTests $context -WithGraphics -Filter (Get-ExactFilter $test) -ExpectedTotal 1 -Environment $environment
            $processes += [ordered]@{ process=$round; test=$test; status=$r.Status; total=$r.Total; stepPath=$r.StepPath; stepIsCurrent=$r.StepIsCurrent; terminationConfirmed=$r.TerminationConfirmed }
        }
    }
    $summary = [ordered]@{ case='S'; shaderRoot=$shaderRoot; processes=$processes }
    if (-not $context.DryRun) {
        $summary.saved = Save-Tree $context 's' $shaderRoot
        [void](Save-Evidence $context -Name 's.json' -Content (ConvertTo-Json -InputObject $summary -Depth 6))
    }
    return $summary
}

$runCleanup = {
    param($context)
    return @{ restored=@(Reset-ScenarioFiles $context -Checkout 'X') }
}

$writeCaseLine = {
    param($context, $result)
    Write-ScenarioRecord $context ([ordered]@{ case=$context.Case; attempt=$context.Attempt.Number; gitStatusSame=$result.GitStatusSame })
}

$scenario = New-Scenario -Name 's44b9' -Checkout 'X'
Add-ScenarioCase $scenario -Name 'E1' -Checkout 'X' -Body $runRelease -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'S' -Checkout 'X' -Body $runSynthetic -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'Cleanup' -Checkout 'X' -Body $runCleanup -After $writeCaseLine

$checkoutRoots = @{}
if ($Checkout) { $checkoutRoots.X = $Checkout }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Head
if ($result.RunRoot) { Write-Host "[s44b9] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
