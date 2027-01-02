<#
.SYNOPSIS
    単位起動した Windows Player の先読みと Title での待機を記録する。
.DESCRIPTION
    判定 C 用。新しい RunId で BuildPlayable、CopyUnitPlayer、Publish、単位の起動 3 件、
    LaunchPlayable、BuildSmoke、LaunchSmoke を実行する。-Only は正式な case 名を選択する。
    BuildPlayable と BuildSmoke では、Player の build の後に Project Auditor が project を compile し直して
    CS8773 を出し、build が成功していても step が failed になる（tools/Harness/README.md の「読み違えやすい結果」）。
    この 2 case だけ、Test-PostBuildAuditOnly の条件を全て満たす時に限って次へ進む。step の記録は変えない。
    単位の起動では Harness の試行 directory に短い名前を使い、Player の記録には正式名を使う。
    操作担当は TestResults/s45b/<RunId>/<case>/started.json で Player の pid を確認する。
    PrefetchHuman は prefetched.json を待ち、Title の画面を保存してから、空の click を置いた
    直後にスタートを押す。observed.json の後に InGame の画面を保存し、supply の各開始の
    終端を確認してから空の close を置く。
    StallRecoverHuman は prefetch-failed.json を待って click とスタートを送り、blocked.json
    の後に Title の画面を保存する。その後、空の click2 を置いた直後にもう一度スタートを押し、
    observed.json の後に空の close を置く。CloseDuringPrefetch は操作不要。

    操作担当は click、click2、close を置く直前と、各スタート操作の直前に、同じ case の
    player.log の生の先頭部分を保存する。末尾までの byte 数をその場で読み、その長さを
    上限としてファイルを共有読取りで複写する。close では case が実際の閉窓要求の直前も保存する。
    次の例を操作用 PowerShell に定義し、CaseDirectory に started.json のある場所を渡す。
    Phase には click-before-marker、click-before-input、click2-before-marker、
    click2-before-input、close-before-marker などを使う。実操作の直後にも境界の記録を取れる
    場合は、別名で残す。marker は空のまま置き、待合せを追加せず続けて操作する。

    function Save-S45bPlayerLog([string]$CaseDirectory, [string]$Phase) {
        $share = [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete
        $source = [IO.File]::Open((Join-Path $CaseDirectory 'player.log'), 'Open', 'Read', $share)
        $reader = [IO.BinaryReader]::new($source)
        try {
            $from = [DateTime]::UtcNow.ToString('o')
            $count = [int]$source.Length
            $through = [DateTime]::UtcNow.ToString('o')
            $bytes = $reader.ReadBytes($count)
            $end = [DateTime]::UtcNow.ToString('o')
            if ($bytes.Length -ne $count) { throw 'Player log was shortened during capture.' }
        } finally {
            $reader.Dispose()
        }
        $prefix = "log-operator-$Phase.log"
        [IO.File]::WriteAllBytes((Join-Path $CaseDirectory $prefix), $bytes)
        $data = @{
            prefix=$prefix; byteCount=$count; lengthReadStartedUtc=$from
            lengthReadEndedUtc=$through; readEndedUtc=$end
        } | ConvertTo-Json
        [IO.File]::WriteAllText((Join-Path $CaseDirectory "log-operator-$Phase.json"), $data)
    }

    case directory の <marker>-operation.json に、marker を置く処理の前後 UTC と、その
    直後のスタート入力を送る処理の前後 UTC を保存する。close の実操作には case の
    log-close-request.json と record.jsonl（closeRequestedUtc と closeMessageSent）を使う。
    長さの読取りと操作の間に新しい行が入りうる。生の prefix のうち改行済みの行を最終ログと
    照合し、読取り区間と操作区間が重なる箇所は観測順だけで操作の前後に割り当てない。
    生の記録と起動・観測過程を保存する。実機条件の合否は判定 C が記録から照合する。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [string]$XRoot = '',
    [string]$Commit = '',
    [string[]]$Only = @(),
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

$kindTests = 'OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests'
$unitTests = 'SampleGame.Tests.Editor.Build.PlayerUnitEndToEndTests'
# Harness の case と cache 用途名（cache- を含む）は 32 文字まで。値は NUnit・記録・-Only の正式名。
$unitCases = [ordered]@{
    PrefetchHuman = 'LaunchPlayableUnitsPrefetchHuman'
    StallRecoverHuman = 'LaunchPlayableUnitsStallRecoverHuman'
    CloseDuringPrefetch = 'LaunchPlayableUnitsCloseDuringPrefetch'
}

function Test-PostBuildAuditOnly($Step, [string]$LogPath) {
    # step の失敗の理由が、build の成功の後に出た CS8773 だけか。1 つでも外れれば偽（読めない log も偽）。
    if ($Step.status -cne 'failed' -or $Step.exitCode -ne 1) { return $false }
    $failure = @($Step.failure)
    if ($failure.Count -ne 1 -or $failure[0] -cne 'C# コンパイルエラーを検出しました') { return $false }
    if (-not (Test-Path -LiteralPath $LogPath -PathType Leaf)) { return $false }
    $finished = 0
    $errors = 0
    foreach ($line in [IO.File]::ReadLines($LogPath)) {
        if ($line -match 'Build Finished, Result:') {
            $finished++
            if ($finished -ne 1 -or $line -cnotmatch 'Build Finished, Result: Success\.') { return $false }
        }
        # 行の拾い方は runner（tools/Harness/UnityTestResult.psm1）と同じ。1 行に 2 つ在れば両方を見る。
        foreach ($match in [regex]::Matches($line, 'error (CS\d+)', 'IgnoreCase')) {
            if ($finished -eq 0 -or $match.Groups[1].Value -ine 'CS8773') { return $false }
            $errors++
        }
    }
    return $finished -eq 1 -and $errors -gt 0
}

function Assert-PlayerStep($Context, $Result, [string]$Name) {
    # 基盤は製品 test の失敗だけでは止めない。準備 process と起動 process をまたぐ入力は成功時だけ渡す。
    if ($Context.Failures.Count -or -not $Result.StepIsCurrent -or -not $Result.TerminationConfirmed -or
        $Result.Total -ne 1) { throw "Incomplete test step $Name" }
    $step = Get-Content -LiteralPath $Result.StepPath -Raw | ConvertFrom-Json
    $directory = Split-Path $Result.StepPath
    $auditOnly = $false
    if ($Result.Status -cne 'passed') {
        $auditOnly = $Context.Case -cin 'BuildPlayable','BuildSmoke' -and (Test-PostBuildAuditOnly $step (Join-Path $directory 'unity.log'))
        if (-not $auditOnly) { throw "Incomplete test step $Name" }
    }
    [xml]$xml = [IO.File]::ReadAllText((Join-Path $directory 'results.xml'))
    $leaf = @($xml.SelectNodes('//test-case'))
    if ((-not $auditOnly -and $step.exitCode -ne 0) -or $step.process.exitCode -ne 0 -or $leaf.Count -ne 1 -or
        $leaf[0].GetAttribute('fullname') -cne $Name -or $leaf[0].GetAttribute('result') -cne 'Passed') {
        throw "Expected exactly one completed case $Name"
    }
    if ($auditOnly) { Write-ScenarioRecord $Context @{ step='post-build-audit-only'; test=$Name; stepPath=$Result.StepPath } }
}

function Invoke-PlayerCase($Context, [string]$Name, [hashtable]$Variables) {
    $Variables.S41_RUN_ID = $Context.RunId
    $Variables.S45A_RUN_ID = $Context.RunId
    $filter = '^' + [regex]::Escape($Name) + '$'
    $result = Invoke-ScenarioTests $Context -Filter $filter -ExpectedTotal 1 -Environment $Variables
    if ($Context.DryRun) { return }
    Assert-PlayerStep $Context $result $Name
}

$runKind = {
    param($context)
    Invoke-PlayerCase $context "$script:kindTests.$($context.Case)" @{}
}

$copyUnitPlayer = {
    param($context)
    if ($context.DryRun) { return }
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

function Get-StallRule($Context, $Preparation, [string]$Origin, [bool]$BeforeHeaders) {
    $index = Get-Content -LiteralPath (Join-Path $Context.RunRoot 'revision.json') -Raw | ConvertFrom-Json
    $units = @($index.units | Where-Object { $_.name -ceq $Preparation.unit -and $_.identity -ceq $Preparation.identity })
    if ($units.Count -ne 1 -or $Preparation.bootstrap -ccontains $Preparation.unit -or $Preparation.size -lt 2 -or
        -not $Preparation.path.StartsWith("$($Preparation.identity)/content/", [StringComparison]::Ordinal)) {
        throw 'Invalid stall unit or path.'
    }

    # Server の規則は前方一致なので、選んだ file にだけ当たることを確認する。
    $paths = @(foreach ($file in Get-ChildItem -LiteralPath $Origin -File -Recurse -Force) {
        $relative = [IO.Path]::GetRelativePath($Origin, $file.FullName).Replace('\','/')
        if ($relative.StartsWith($Preparation.path, [StringComparison]::Ordinal)) { $relative }
    })
    if ($paths.Count -ne 1 -or $paths[0] -cne $Preparation.path -or
        (Get-Item -LiteralPath (Join-Path $Origin $paths[0])).Length -ne $Preparation.size) {
        throw 'Missing, ambiguous or resized stall target.'
    }

    if ($BeforeHeaders) { return @{ path=$Preparation.path; stallBeforeHeaders=$true } }
    return @{ path=$Preparation.path; stallAfterBytes=1 }
}

$runUnits = {
    param($context)
    $caseName = $script:unitCases[$context.Case]
    $origin = Get-ScenarioDirectory $context -Purpose 'origin' -PathOnly
    $cache = Get-ScenarioDirectory $context -Purpose "cache-$($context.Case)"
    Write-ScenarioRecord $context @{ step='unit-case'; caseName=$caseName; harnessCase=$context.Case; attempt=$context.Attempt.Number }
    $vars = @{ S45A_CASE=$caseName; S45A_CACHE=$cache; S45A_ORIGIN=$origin }
    if (-not $context.DryRun) {
        $release = Get-Content -LiteralPath (Join-Path $context.RunRoot 'last-unit-result.json') -Raw | ConvertFrom-Json
        if (-not (Test-Path -LiteralPath (Join-Path $context.RunRoot 'player/content') -PathType Container)) {
            throw 'Run CopyUnitPlayer before attempting a unit launch.'
        }
        $vars.S45A_REVISION = $release.revision
        $vars.S45A_DIGEST = $release.indexSha256
    }
    Invoke-PlayerCase $context "$script:unitTests.AcquireBootstrap" $vars
    $test = "$script:unitTests.$caseName"
    if ($context.DryRun) {
        Invoke-PlayerCase $context $test $vars
        return
    }

    $directory = Join-Path $context.RunRoot $caseName
    $prep = Get-Content -LiteralPath (Join-Path $directory 'preparation.json') -Raw | ConvertFrom-Json
    if ($prep.runId -cne $context.RunId -or $prep.caseName -cne $caseName -or $prep.cache -cne $cache -or
        $prep.revision -cne $release.revision -or $prep.digest -cne $release.indexSha256) {
        throw 'Preparation does not match the requested launch.'
    }
    $state = Join-Path $directory 'server'
    if (Test-Path -LiteralPath $state) { throw "Server state already exists for $caseName" }
    [void][IO.Directory]::CreateDirectory($state)
    $rules = @()
    if ($caseName -ceq 'LaunchPlayableUnitsStallRecoverHuman') {
        $rules = @(Get-StallRule $context $prep $origin $true)
    } elseif ($caseName -ceq 'LaunchPlayableUnitsCloseDuringPrefetch') {
        $rules = @(Get-StallRule $context $prep $origin $false)
    }
    $program = @{ rules=$rules } | ConvertTo-Json -Depth 4
    $programPath = Join-Path $state 'program.json'
    [IO.File]::WriteAllText($programPath, $program)
    [IO.File]::WriteAllText((Join-Path $directory 'program-initial.json'), $program)
    Write-ScenarioRecord $context @{ step='program'; utc=[DateTime]::UtcNow.ToString('o'); path=$programPath }
    $server = Join-Path $context.CheckoutRoot 'tools/s43b-lan-server.ps1'
    try {
        # runner の順番待ち 240 分、test の期限 60 分、起動と後処理 15 分を覆う。
        $helper = Start-ScenarioHelper $context -Executable 'pwsh' -Arguments @(
            '-NoProfile','-File',$server,'-Root',$origin,'-StateDirectory',$state,'-MaxLifetimeSeconds','18900'
        ) -ReadyFile (Join-Path $state 'ready.json') -ReadyTimeoutMs 60000 -TimeoutMs 30000 -KillOnTimeout
        if (-not $helper.Ready) { throw 'No loopback server ready record.' }
        $ready = $helper.Ready | ConvertFrom-Json
        if ($ready.pid -ne $helper.Pid -or $ready.address -cne '127.0.0.1' -or $ready.port -lt 1 -or $ready.port -gt 65535) {
            throw 'Loopback server identity mismatch.'
        }
        $vars.S45A_HTTP = "http://127.0.0.1:$($ready.port)/"
        $vars.S45A_PROGRAM = $programPath
        $vars.S45A_REQUESTS = Join-Path $state 'requests.jsonl'
        $vars.Remove('S45A_ORIGIN')

        Write-Host "[$caseName] $directory"
        Invoke-PlayerCase $context $test $vars
    }
    finally { [IO.File]::WriteAllText((Join-Path $state 'stop'), '') }
}

$scenario = New-Scenario -Name 's45b' -Checkout X -RecordCheckout X -RecordDirectory 'TestResults/s45b'
Add-ScenarioCase $scenario -Name BuildPlayable -Checkout X -Body $runKind
Add-ScenarioCase $scenario -Name CopyUnitPlayer -Checkout X -Body $copyUnitPlayer
Add-ScenarioCase $scenario -Name Publish -Checkout X -Body $publish
foreach ($name in $unitCases.Keys) { Add-ScenarioCase $scenario -Name $name -Checkout X -Body $runUnits }
foreach ($name in 'LaunchPlayable','BuildSmoke','LaunchSmoke') {
    Add-ScenarioCase $scenario -Name $name -Checkout X -Body $runKind
}
$selectedCases = @(foreach ($name in $Only) {
    $unitCase = $unitCases.GetEnumerator() | Where-Object Value -CEQ $name
    if ($unitCase) {
        $unitCase.Key
    } elseif ($unitCases.Keys -ccontains $name) {
        throw "-Only には正式な case 名を指定してください: $($unitCases[$name])"
    } else { $name }
})
$roots = @{}
if ($XRoot) { $roots.X = $XRoot }
$result = Invoke-Scenario $scenario -RunId $RunId -CheckoutRoots $roots -Commit $Commit -Only $selectedCases -DryRun:$DryRun
if ($result.RunRoot) { Write-Host "[s45b] $($result.RunRoot)" }
exit $result.ExitCode
