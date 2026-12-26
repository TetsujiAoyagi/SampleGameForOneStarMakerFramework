<#
.SYNOPSIS
    遊べる Windows Player の単位起動を、検証用 checkout 1 つで記録する。製品の合否は判定しない。
.DESCRIPTION
    単位の case の AC5・AC6・AC9 の読みは S4-5a の測定時点のもの。
    初回 Scene 後に先読みが始まる Player の観測には s45b-player-readiness.ps1 を使う。
    判定 C 用。新しい RunId で BuildPlayable → Publish → AC5,7,8,6,9 → 通常の Player 2 種の順。
    実機の操作担当は TestResults/s45a/<RunId>/<case>/started.json の pid を確認する。
    AC6 と AC9 では Title を保存し、同じ directory に空の click を作った直後に「スタート」を 1 回押す。
    observed.json が出たら、AC6 は InGame の画面を保存して全 supply の終端を確認し、AC9 は失敗を確認する。
    空の close を置くと test が閉窓を要求する。操作の実時刻と画像も同じ場所へ残す。
    -M2Patch は判定担当が検証用 checkout 内に置く未追跡・ignore 済み patch の相対 path。
    この時も新規 run で build と publish をやり直し、単位の起動は AC8 だけを実行する。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [string]$XRoot = '',
    [string]$Commit = '',
    [string]$M2Patch = '',
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

$kindTests = 'OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests'
$unitTests = 'SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests'
$cases = [ordered]@{
    AC5 = 'LaunchPlayableUnits'
    AC7 = 'LaunchPlayableUnitsWrongDigest'
    AC8 = 'LaunchPlayableUnitsProtectedOverride'
    AC6 = 'LaunchPlayableUnitsHuman'
    AC9 = 'LaunchPlayableUnitsCorruptUnitHuman'
}

function Invoke-PlayerCase($Context, [string]$Name, [hashtable]$Variables) {
    $Variables.S41_RUN_ID = $Context.RunId
    $Variables.S45A_RUN_ID = $Context.RunId
    $filter = '^' + [regex]::Escape($Name) + '$'
    $result = Invoke-ScenarioTests $Context -Filter $filter -ExpectedTotal 1 -Environment $Variables
    if ($Context.DryRun) { return }
    # 基盤は製品 test の失敗だけでは止めない。準備 process と起動 process をまたぐ入力は成功時だけ渡す。
    if ($Context.Failures.Count -or -not $result.StepIsCurrent -or -not $result.TerminationConfirmed -or
        $result.Status -cne 'passed' -or $result.Total -ne 1) { throw "Incomplete test step $Name" }
    $step = Get-Content -LiteralPath $result.StepPath -Raw | ConvertFrom-Json
    [xml]$xml = [IO.File]::ReadAllText((Join-Path (Split-Path $result.StepPath) 'results.xml'))
    $leaf = @($xml.SelectNodes('//test-case'))
    if ($step.exitCode -ne 0 -or $step.process.exitCode -ne 0 -or $leaf.Count -ne 1 -or
        $leaf[0].GetAttribute('fullname') -cne $Name -or $leaf[0].GetAttribute('result') -cne 'Passed') {
        throw "Expected exactly one completed case $Name"
    }
}

$runKind = {
    param($context)
    Invoke-PlayerCase $context "$script:kindTests.$($context.Case)" @{}
    if ($context.DryRun -or $context.Case -cne 'BuildPlayable') { return }
    $s41 = Join-Path $context.CheckoutRoot "TestResults/s41/$($context.RunId)"
    $source = Join-Path $s41 'playable/player'
    $player = Join-Path $context.RunRoot 'player'
    if ((Test-Path -LiteralPath $player) -or -not (Test-Path -LiteralPath (Join-Path $source 'content') -PathType Container)) {
        throw 'Expected the original Player copy and a fresh unit Player destination.'
    }
    # 同梱 content は写さない。通常起動の写しと publish した Player には触らない。
    [void][IO.Directory]::CreateDirectory((Join-Path $player 'content'))
    foreach ($item in Get-ChildItem -LiteralPath $source -Force) {
        if ($item.Name -ine 'content') { Copy-Item -LiteralPath $item.FullName -Destination $player -Recurse -Force }
    }
    Write-ScenarioRecord $context @{ step='copy'; source=$source; player=$player }
}

$publish = {
    param($context)
    $origin = Get-ScenarioDirectory $context -Purpose 'origin'
    $settings = @{ originRoot=$origin; lanBaseUrl='' } | ConvertTo-Json
    $batch = $null
    try {
        [void](Set-ScenarioFile $context -Checkout X -Path 'unity/UserSettings/OSMContentOrigin.json' -Content $settings)
        $batch = Invoke-ScenarioBatch $context -Method 'SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run' `
            -Arguments '-osmPurpose','spring-full' -TimeoutMs 7200000 -KillOnTimeout
        if ($context.DryRun) { return }
        if (-not $batch.Signaled -or $batch.Forced -or $batch.ExitCode -ne 0) { throw 'Publish did not exit normally.' }
        $file = Join-Path $context.CheckoutRoot 'artifacts/bs2b/batch/last-unit-result.json'
        $headFile = Join-Path $origin '.origin/spring-full/StandaloneWindows64-Player.json'
        $release = Get-Content -Raw -LiteralPath $file | ConvertFrom-Json
        $head = Get-Content -Raw -LiteralPath $headFile | ConvertFrom-Json
        if ($release.exitCode -ne 0 -or $release.originRoot -ine $origin -or $release.revision -cnotmatch '^[A-Za-z0-9_-][A-Za-z0-9_.-]*$' -or
            $head.version -ne 2 -or $head.form -cne 'units' -or $head.contentSet -cne 'spring-full' -or
            $head.target -cne 'StandaloneWindows64-Player' -or $head.path -cne $release.revision -or
            $head.revision -cne $release.revision -or $head.manifestSha256 -cne $release.indexSha256) {
            throw 'Publish result disagrees with origin or head.'
        }
        $index = Join-Path $origin "$($release.revision)/revision.json"
        if ((Get-FileHash -LiteralPath $index -Algorithm SHA256).Hash.ToLowerInvariant() -cne $release.indexSha256) {
            throw 'Revision index digest mismatch.'
        }
        foreach ($path in $file,$headFile,$index) {
            Copy-Item -LiteralPath $path -Destination $context.RunRoot
        }
        Write-ScenarioRecord $context @{ step='publish'; origin=$origin; revision=$release.revision; digest=$release.indexSha256 }
    }
    finally {
        # 終了を確認できない process と復元を競合させない。隔離時は基盤の復旧手順に従う。
        if ($context.DryRun -or ($null -ne $batch -and $batch.Status -eq 'exited')) {
            [void](Reset-ScenarioFiles $context -Checkout X)
        }
    }
}

function Get-FaultRule($Context, $Preparation, [string]$Origin) {
    # 準備 case の決定を使用する。server の規則は前方一致なので他の file にも当たる指定を拒む。
    $index = Get-Content -LiteralPath (Join-Path $Context.RunRoot 'revision.json') -Raw | ConvertFrom-Json
    $units = @($index.units | Where-Object { $_.name -ceq $Preparation.unit -and $_.identity -ceq $Preparation.identity })
    if ($units.Count -ne 1 -or $Preparation.bootstrap -ccontains $Preparation.unit -or $Preparation.size -le 0 -or
        -not $Preparation.path.StartsWith("$($Preparation.identity)/content/", [StringComparison]::Ordinal)) {
        throw 'Invalid fault unit or path.'
    }
    $paths = @(foreach ($file in Get-ChildItem -LiteralPath $Origin -File -Recurse -Force) {
        $relative = [IO.Path]::GetRelativePath($Origin, $file.FullName).Replace('\','/')
        if ($relative.StartsWith($Preparation.path, [StringComparison]::Ordinal)) { $relative }
    })
    if ($paths.Count -ne 1 -or $paths[0] -cne $Preparation.path -or
        (Get-Item -LiteralPath (Join-Path $Origin $paths[0])).Length -ne $Preparation.size) {
        throw 'Missing, ambiguous or resized fault target.'
    }
    return @{ path=$Preparation.path; flipByteAt=0 }
}

$runUnits = {
    param($context)
    $caseName = $script:cases[$context.Case]
    $origin = Get-ScenarioDirectory $context -Purpose 'origin' -PathOnly
    $cache = Get-ScenarioDirectory $context -Purpose "cache-$($context.Case)"
    $vars = @{ S45A_CASE=$caseName; S45A_CACHE=$cache; S45A_ORIGIN=$origin }
    if (-not $context.DryRun) {
        $release = Get-Content -LiteralPath (Join-Path $context.RunRoot 'last-unit-result.json') -Raw | ConvertFrom-Json
        $vars.S45A_REVISION = $release.revision
        $vars.S45A_DIGEST = $release.indexSha256
    }
    Invoke-PlayerCase $context "$script:unitTests.AcquireBootstrap" $vars
    if ($context.DryRun) { return }
    $directory = Join-Path $context.RunRoot $caseName
    $prep = Get-Content -LiteralPath (Join-Path $directory 'preparation.json') -Raw | ConvertFrom-Json
    if ($prep.runId -cne $context.RunId -or $prep.caseName -cne $caseName -or $prep.cache -cne $cache -or
        $prep.revision -cne $release.revision -or $prep.digest -cne $release.indexSha256) {
        throw 'Preparation does not match the requested launch.'
    }
    $test = "$script:unitTests.$caseName"
    if ($context.Case -notin 'AC6','AC9') {
        Invoke-PlayerCase $context $test $vars
        return
    }

    $state = Join-Path $directory 'server'
    if (Test-Path -LiteralPath $state) { throw "Server state already exists for $caseName" }
    [void][IO.Directory]::CreateDirectory($state)
    $rules = @()
    if ($context.Case -ceq 'AC9') { $rules = @(Get-FaultRule $context $prep $origin) }
    $program = @{ rules=$rules } | ConvertTo-Json -Depth 4
    [IO.File]::WriteAllText((Join-Path $state 'program.json'), $program)
    $server = Join-Path $context.CheckoutRoot 'tools/s43b-lan-server.ps1'
    try {
        # 順番待ちの上限 240 分 (UnityRunSlotPolicy.psm1) と起動テストの Timeout 60 分を覆う。
        # Editor の起動・終了と runner の後処理に 15 分を加えた、stop が来ない場合の上限。
        # 通常は runner の終了を待って finally で stop を置く。
        $helper = Start-ScenarioHelper $context -Executable 'pwsh' -Arguments @(
            '-NoProfile','-File',$server,'-Root',$origin,'-StateDirectory',$state,'-MaxLifetimeSeconds','18900'
        ) -ReadyFile (Join-Path $state 'ready.json') -ReadyTimeoutMs 60000 -TimeoutMs 30000 -KillOnTimeout
        if (-not $helper.Ready) { throw 'No loopback server ready record.' }
        $ready = $helper.Ready | ConvertFrom-Json
        if ($ready.pid -ne $helper.Pid -or $ready.address -cne '127.0.0.1' -or $ready.port -lt 1 -or $ready.port -gt 65535) {
            throw 'Loopback server identity mismatch.'
        }
        $vars.S45A_HTTP = "http://127.0.0.1:$($ready.port)/"
        $vars.Remove('S45A_ORIGIN')
        Write-Host "[$caseName] $directory — started.json → click → Start → observed.json → close"
        Invoke-PlayerCase $context $test $vars
    }
    finally { [IO.File]::WriteAllText((Join-Path $state 'stop'), '') }
}

$scenario = New-Scenario -Name 's45a' -Checkout X -RecordCheckout X -RecordDirectory 'TestResults/s45a'
$patches = @()
if ($M2Patch) {
    if (-not $XRoot) { throw 'M2 requires a registered checkout with the supplied patch.' }
    $patches = @($M2Patch)
}
Add-ScenarioCase $scenario -Name BuildPlayable -Checkout X -Patches $patches -Body $runKind
Add-ScenarioCase $scenario -Name Publish -Checkout X -Patches $patches -Body $publish
foreach ($id in $cases.Keys) {
    if (-not $M2Patch -or $id -eq 'AC8') {
        Add-ScenarioCase $scenario -Name $id -Checkout X -Patches $patches -Body $runUnits
    }
}
if (-not $M2Patch) {
    foreach ($name in 'LaunchPlayable','BuildSmoke','LaunchSmoke') {
        Add-ScenarioCase $scenario -Name $name -Checkout X -Body $runKind
    }
}
$roots = @{}
if ($XRoot) { $roots.X = $XRoot }
$result = Invoke-Scenario $scenario -RunId $RunId -CheckoutRoots $roots -Commit $Commit -DryRun:$DryRun
if ($result.RunRoot) { Write-Host "[s45a] $($result.RunRoot)" }
exit $result.ExitCode
