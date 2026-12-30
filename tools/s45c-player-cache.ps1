[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [string]$XRoot = '',
    [string]$Commit = '',
    [string]$UnityExe = '',
    [string[]]$Only = @(),
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($RunId -cnotmatch '\A[A-Za-z0-9]+(-[A-Za-z0-9]+)*\z') { throw 'RunId requires ASCII letters and digits separated by hyphens.' }
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

$kindTests = 'OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests'
$unitTests = 'SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests'
$limits = @{ BuildPlayable=1800; PublishA=600; PublishB=600; BuildSmoke=1500
    LaunchRoots=720; Pressure=600; RecoverClose=720; RecoverKill=720; LaunchPlayable=300; LaunchSmoke=240; BExitSmoke=300 }
$exitCases = @('BuildPlayable', 'CopyUnitPlayer', 'PublishA', 'BExitSmoke')
if ($Only -ccontains 'BExitSmoke' -and @($Only | Where-Object { $_ -cnotin $exitCases }).Count) {
    throw 'BExitSmoke can only be combined with BuildPlayable, CopyUnitPlayer and PublishA.'
}

function Assert-CaseTime($Context, [DateTime]$Started) {
    $seconds = $script:limits[$Context.Case]
    if (!$Context.DryRun -and ([DateTime]::UtcNow - $Started).TotalSeconds -gt $seconds) {
        throw "Case $($Context.Case) exceeded its $seconds-second budget."
    }
}

function Invoke-CacheTest($Context, [string]$Type, [hashtable]$Variables, [switch]$Graphics) {
    $name = "$Type.$($Context.Case)"
    $Variables.S41_RUN_ID = $Context.RunId
    $arguments = @{ Filter=('^' + [regex]::Escape($name) + '$'); ExpectedTotal=1; Environment=$Variables; WithGraphics=$Graphics }
    $result = Invoke-ScenarioTests $Context @arguments
    if ($Context.DryRun) { return }
    if ($Context.Failures.Count -or -not $result.StepIsCurrent -or -not $result.TerminationConfirmed -or
        $result.Status -cne 'passed' -or $result.Total -ne 1) { throw "Incomplete test step $name" }
    $step = Get-Content -LiteralPath $result.StepPath -Raw | ConvertFrom-Json
    [xml]$xml = Get-Content -LiteralPath (Join-Path (Split-Path $result.StepPath) 'results.xml') -Raw
    $leaf = @($xml.SelectNodes('//test-case'))
    if ($step.exitCode -ne 0 -or $step.process.exitCode -ne 0 -or $leaf.Count -ne 1 -or
        $leaf[0].GetAttribute('fullname') -cne $name -or $leaf[0].GetAttribute('result') -cne 'Passed') {
        throw "Expected exactly one normally completed test $name"
    }
}

$runKind = {
    param($context)
    $started = [DateTime]::UtcNow
    Invoke-CacheTest $context $script:kindTests @{} -Graphics:($context.Case -ceq 'LaunchPlayable')
    Assert-CaseTime $context $started
    Write-ScenarioRecord $context @{ step='kind-complete'; startedUtc=$started.ToString('o') }
}

$copyPlayer = {
    param($context)
    if ($context.DryRun) { return }
    $kindRoot = Join-Path $context.CheckoutRoot "TestResults/s41/$($context.RunId)"
    $source = Join-Path $kindRoot 'playable/player'
    $buildFile = Join-Path $kindRoot 'playable.json'
    $build = Get-Content -LiteralPath $buildFile -Raw | ConvertFrom-Json
    if ($build.kind -cne 'playable' -or $build.editorUnityVersion -cne '6000.6.9f1' -or
        $build.unityVersion -cne '6000.6.9f1' -or $build.scriptingBackendDuringBuild -cne 'IL2CPP' -or
        $build.managedStrippingDuringBuild -cne 'High' -or $build.developmentInOptions -or !$build.gameAssemblyPresent -or
        $build.copiedPlayerDirectory -ine $source -or !(Test-Path -LiteralPath (Join-Path $source 'content') -PathType Container)) {
        throw 'Build receipt disagrees with the required Windows Playable build.'
    }
    $player = Join-Path $context.RunRoot 'player'
    if (Test-Path -LiteralPath $player) { throw 'The unit Player copy already exists.' }
    [void][IO.Directory]::CreateDirectory((Join-Path $player 'content'))
    foreach ($item in Get-ChildItem -LiteralPath $source -Force) {
        if ($item.Name -ine 'content') { Copy-Item -LiteralPath $item.FullName -Destination $player -Recurse }
    }
    $copy = @{}
    foreach ($name in 'SampleGame.exe', 'GameAssembly.dll') {
        $hash = (Get-FileHash -LiteralPath (Join-Path $player $name)).Hash
        if ($hash -cne (Get-FileHash -LiteralPath (Join-Path $source $name)).Hash) { throw "Player copy differs at $name" }
        $copy[$name] = $hash
    }
    Copy-Item -LiteralPath $buildFile -Destination (Join-Path $context.RunRoot 'playable-build.json')
    $copy | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $context.RunRoot 'player-copy.json')
    Write-ScenarioRecord $context @{ step='copy'; source=$source; player=$player }
}

$publish = {
    param($context)
    $which = $context.Case.Substring('Publish'.Length)
    $origin = Get-ScenarioDirectory $context -Purpose "origin-$which"
    $settings = @{ originRoot=$origin; lanBaseUrl='' } | ConvertTo-Json
    $batch = $null
    try {
        [void](Set-ScenarioFile $context -Checkout X -Path 'unity/UserSettings/OSMContentOrigin.json' -Content $settings)
        $method = 'SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run'
        $batch = Invoke-ScenarioBatch $context -Method $method -Arguments '-osmPurpose','spring-full' -TimeoutMs 600000 -KillOnTimeout
        if ($context.DryRun) { return }
        if (-not $batch.Signaled -or $batch.Forced -or $batch.ExitCode -ne 0) { throw 'Publish did not exit normally.' }
        $release = Get-Content -LiteralPath (Join-Path $context.CheckoutRoot 'artifacts/bs2b/batch/last-unit-result.json') -Raw | ConvertFrom-Json
        $headPath = Join-Path $origin '.origin/spring-full/StandaloneWindows64-Player.json'
        $head = Get-Content -LiteralPath $headPath -Raw | ConvertFrom-Json
        if ($release.exitCode -ne 0 -or $release.originRoot -ine $origin -or $release.revision -cnotmatch '^[A-Za-z0-9_-][A-Za-z0-9_.-]*$' -or
            $head.version -ne 2 -or $head.form -cne 'units' -or $head.contentSet -cne 'spring-full' -or
            $head.target -cne 'StandaloneWindows64-Player' -or $head.path -cne $release.revision -or
            $head.revision -cne $release.revision -or $head.manifestSha256 -cne $release.indexSha256) {
            throw 'Publish result disagrees with the origin head.'
        }
        $index = Join-Path $origin "$($release.revision)/revision.json"
        if ((Get-FileHash -LiteralPath $index).Hash.ToLowerInvariant() -cne $release.indexSha256) { throw 'Revision index digest mismatch.' }
        if ($which -ceq 'B') {
            $a = Get-Content -LiteralPath (Join-Path $context.RunRoot 'release-A.json') -Raw | ConvertFrom-Json
            if ($release.revision -ceq $a.revision -or $release.indexSha256 -ceq $a.indexSha256) {
                throw 'Revisions A and B must have distinct identities and digests.'
            }
        }
        Copy-Item -LiteralPath $headPath -Destination (Join-Path $context.RunRoot "head-$which.json")
        Copy-Item -LiteralPath $index -Destination (Join-Path $context.RunRoot "index-$which.json")
        $release | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $context.RunRoot "release-$which.json")
        Write-ScenarioRecord $context @{ step='publish'; revision=$release.revision; digest=$release.indexSha256 }
    }
    finally {
        if ($context.DryRun -or ($null -ne $batch -and $batch.Status -eq 'exited')) {
            [void](Reset-ScenarioFiles $context -Checkout X)
        }
    }
}

$runUnits = {
    param($context)
    $started = [DateTime]::UtcNow
    if ($context.DryRun) { Invoke-CacheTest $context $script:unitTests @{} -Graphics; return }
    $trial = Get-ScenarioDirectory $context -Purpose "$($context.Case)-$($context.Attempt.Number)"
    $cache = [IO.Directory]::CreateDirectory((Join-Path $trial 'cache')).FullName
    $state = [IO.Directory]::CreateDirectory((Join-Path $trial 'server')).FullName
    $player = Join-Path $context.RunRoot 'player'
    $copy = Get-Content -LiteralPath (Join-Path $context.RunRoot 'player-copy.json') -Raw | ConvertFrom-Json
    foreach ($name in 'SampleGame.exe','GameAssembly.dll') {
        if ((Get-FileHash -LiteralPath (Join-Path $player $name)).Hash -cne $copy.$name) {
            throw "Recorded unit Player differs at $name"
        }
    }
    $a = Get-Content -LiteralPath (Join-Path $context.RunRoot 'release-A.json') -Raw | ConvertFrom-Json
    $program = Join-Path $state 'program.json'
    [IO.File]::WriteAllText($program, '{"rules":[]}')
    [IO.File]::WriteAllText((Join-Path $state 'scenario-ready.json'), (@{ runId=$context.RunId; caseName=$context.Case } | ConvertTo-Json))
    $vars = @{
        S45A_RUN_ID=$context.RunId; S45A_CASE=$context.Case; S45A_CACHE=$cache; S45A_CASE_DIR=$trial
        S45A_PLAYER=$player; S45A_ORIGIN=$a.originRoot; S45A_REVISION=$a.revision; S45A_DIGEST=$a.indexSha256
        S45A_PROGRAM=$program; S45A_REQUESTS=(Join-Path $state 'requests.jsonl')
        S45A_LEASE_SCRIPT=(Join-Path $context.CheckoutRoot 'tools/s5c2-cache-lease.ps1')
    }
    if ($context.Case -cin @('LaunchRoots','Pressure')) {
        $b = Get-Content -LiteralPath (Join-Path $context.RunRoot 'release-B.json') -Raw | ConvertFrom-Json
        $vars.S45A_ORIGIN_B = $b.originRoot
        $vars.S45A_REVISION_B = $b.revision
        $vars.S45A_DIGEST_B = $b.indexSha256
    }
    $server = Join-Path $context.CheckoutRoot 'tools/s43b-lan-server.ps1'
    $holdingState = $null
    try {
        $serverArgs = @('-NoProfile','-File',$server,'-Root',$a.originRoot,'-StateDirectory',$state,'-RunId',$context.RunId,
            '-MaxLifetimeSeconds',($script:limits[$context.Case] + 30).ToString())
        $helper = Start-ScenarioHelper $context -Executable 'pwsh' -Arguments $serverArgs -ReadyFile (Join-Path $state 'ready.json') -ReadyTimeoutMs 30000 -TimeoutMs 10000 -KillOnTimeout
        if (!$helper.Ready) { throw 'Loopback server did not report readiness.' }
        $ready = $helper.Ready | ConvertFrom-Json
        if ($ready.pid -ne $helper.Pid -or $ready.address -cne '127.0.0.1' -or $ready.port -lt 1 -or $ready.port -gt 65535) {
            throw 'Loopback server identity mismatch.'
        }
        $vars.S45A_HTTP = "http://127.0.0.1:$($ready.port)/"
        $vars.S45A_SERVER_PID = $ready.pid.ToString()
        if ($context.Case -ceq 'Pressure') {
            $holdingState = [IO.Directory]::CreateDirectory((Join-Path $trial 'holding-server')).FullName
            $holdingRoot = [IO.Directory]::CreateDirectory((Join-Path $trial 'holding-origin')).FullName
            $vars.S45A_HOLD_ROOT = $holdingRoot
            $vars.S45A_HOLD_PROGRAM = Join-Path $holdingState 'program.json'
            $vars.S45A_HOLD_REQUESTS = Join-Path $holdingState 'requests.jsonl'
            [IO.File]::WriteAllText($vars.S45A_HOLD_PROGRAM, '{"rules":[]}')
            $holdArgs = @('-NoProfile','-File',$server,'-Root',$holdingRoot,'-StateDirectory',$holdingState,'-RunId',$context.RunId,
                '-MaxLifetimeSeconds','630')
            $holding = Start-ScenarioHelper $context -Executable 'pwsh' -Arguments $holdArgs -ReadyFile (Join-Path $holdingState 'ready.json') -ReadyTimeoutMs 30000 -TimeoutMs 10000 -KillOnTimeout
            if (!$holding.Ready) { throw 'Holding server did not report readiness.' }
            $holdReady = $holding.Ready | ConvertFrom-Json
            if ($holdReady.pid -ne $holding.Pid -or $holdReady.address -cne '127.0.0.1' -or $holdReady.port -lt 1 -or $holdReady.port -gt 65535) {
                throw 'Holding server identity mismatch.'
            }
            $vars.S45A_HOLD_HTTP = "http://127.0.0.1:$($holdReady.port)/"
        }
        Invoke-CacheTest $context $script:unitTests $vars -Graphics
        Assert-CaseTime $context $started
        $phases = switch -CaseSensitive ($context.Case) {
            'BExitSmoke' { @('interrupted') }
            'LaunchRoots' { @('launch-a','missing-b','offline-a','launch-b') }
            'Pressure' { @('pressure') }
            default { @('interrupted','reacquire','warm') }
        }
        foreach ($phase in $phases) {
            if (!(Test-Path -LiteralPath (Join-Path $trial "$phase/terminal.txt") -PathType Leaf)) {
                throw "No terminal observation for $phase."
            }
        }
        Write-ScenarioRecord $context @{ step='unit-observations'; trial=$trial; phases=$phases; startedUtc=$started.ToString('o') }
    }
    finally {
        if ($holdingState) { [IO.File]::WriteAllText((Join-Path $holdingState 'stop'), '') }
        [IO.File]::WriteAllText((Join-Path $state 'stop'), '')
    }
}

$scenario = New-Scenario -Name 's45c' -Checkout X -RecordCheckout X -RecordDirectory 'TestResults/s45c' -UnityExe $UnityExe
Add-ScenarioCase $scenario -Name BuildPlayable -Checkout X -Body $runKind
Add-ScenarioCase $scenario -Name CopyUnitPlayer -Checkout X -Body $copyPlayer
Add-ScenarioCase $scenario -Name BuildSmoke -Checkout X -Body $runKind
foreach ($name in 'PublishA','PublishB') { Add-ScenarioCase $scenario -Name $name -Checkout X -Body $publish }
foreach ($name in 'LaunchRoots','Pressure','RecoverClose','RecoverKill') {
    Add-ScenarioCase $scenario -Name $name -Checkout X -Body $runUnits
}
foreach ($name in 'LaunchPlayable','LaunchSmoke') { Add-ScenarioCase $scenario -Name $name -Checkout X -Body $runKind }
Add-ScenarioCase $scenario -Name BExitSmoke -Checkout X -Body $runUnits
$roots = @{}
if ($XRoot) { $roots.X = $XRoot }
$selected = $Only
if (!$Only.Count) { $selected = @('BuildPlayable','CopyUnitPlayer','BuildSmoke','PublishA','PublishB',
    'LaunchRoots','Pressure','RecoverClose','RecoverKill','LaunchPlayable','LaunchSmoke') }
$result = Invoke-Scenario $scenario -RunId $RunId -CheckoutRoots $roots -Commit $Commit -Only $selected -DryRun:$DryRun
if ($result.RunRoot) { Write-Host "[s45c] $($result.RunRoot)" }
exit $result.ExitCode
