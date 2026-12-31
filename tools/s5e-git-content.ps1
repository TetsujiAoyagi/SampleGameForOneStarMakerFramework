<#
.SYNOPSIS
    Git の版の切り替えに合わせて Content が揃う事の、実 Editor の検証の case の列を実行する。
.DESCRIPTION
    実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s5e`。checkout X が CI の役で publish して対応を書き、
    checkout Y が開発者の役で、Git の hook を付けて版を切り替える。Y は X の取得元の root を読む（別の Library）。

    commit は 3 つ。c2 は対象の commit そのもの、c1 は c2 に固定の patch を当てた子、c3 は c2 の空の子。c1 と c3 はどの branch にも
    入れない（X と Y は同じ repository の worktree なので、object を共有する）。
      P1       X で c1 を publish し、対応を書く。
      P2       X で c2 を publish し、対応を書く（取得元の head は R2 を指す）。
      H        Y で H1・H2・H3 を続けて行う。版・pin・Editor の状態を段の間で引き継ぐので、1 つの case にしてある
               （case の終わりに基盤が checkout を対象の commit へ戻し、Editor を閉じるため）。
        H1     空の cache A。Editor を開いたまま c1 へ git switch → 依頼の取得 → 経路 Built の Play。
        H2     Editor を閉じ、版と pin は変えずに、cache だけを空の B に替える。batch の取得 → Editor を開いて手動の取得 → Play。
               batch の終了コードを得られなかった時だけ、空の cache で 2 回までやり直す。
        H3     Editor を開いたまま c3 へ git switch → 依頼の取得 → Play。
      Cleanup  管理する file を戻し、run の外部 root を消す。

    hook は `git -c core.hooksPath=<run の directory>` で付け、道具の写しも run の directory に置く。.git には触れない。
    合否は判定しない。batch の終了コードと取得の結果は、別々の証拠に保存する。exit 0 は、case が最後まで走った事だけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。
.PARAMETER Only
    走らせる case（既定は全て）。止まった run は -Only で続ける。
.PARAMETER DryRun
    Unity と git を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Commit
    対象の commit（c2）。省くと driver のある checkout の HEAD。
.PARAMETER XRoot
    checkout X。省けば基盤が用意する。
.PARAMETER YRoot
    checkout Y。省けば基盤が用意する。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [string[]]$Only = @(),
    [switch]$DryRun,
    [string]$Commit = '',
    [string]$XRoot = '',
    [string]$YRoot = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

$purpose = 'spring-full'
$patch = 'unity/Assets/SampleGame/Tests/Editor/Build/PlayerOverlayEdits/ac01-title.patch'
$originRelative = 'artifacts/bs2b/transport'
$resultRelative = 'artifacts/bs2b/batch/last-result.json'
$deliverySettings = 'unity/UserSettings/OSMContentDelivery.json'
$originSettings = 'unity/UserSettings/OSMContentOrigin.json'
$pinFile = 'unity/UserSettings/OSMContentPin.json'
$requestFiles = 'unity/UserSettings/OSMContentAcquireRequest.json', 'unity/UserSettings/OSMContentAcquireRequest.processing.json'
# hook が pin を書く前の Y の状態。基盤の管理する file として書き、case の終わりにこの bytes へ戻す（Cleanup が元へ戻せる）。
$initialPin = '{"version":1,"pins":[]}'
$gitIdentity = @{ GIT_AUTHOR_NAME='osm-scenario'; GIT_AUTHOR_EMAIL='osm-scenario@example.invalid'; GIT_COMMITTER_NAME='osm-scenario'; GIT_COMMITTER_EMAIL='osm-scenario@example.invalid' }

$recordKey = 'OSM.PlayEntry.Record.v1'
$launcher = 'typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly.GetType("OneStarMaker.Editor.Play.ContentAcquireLauncher", true)'
$flags = '(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)'
$readRunning = "((bool)$launcher.GetProperty(`"IsRunning`", $flags).GetValue(null)).ToString()"
$readOutcomes = "return $readRunning + `"\n@@`" + UnityEditor.SessionState.GetString(`"OSM.ContentAcquire.Outcomes.v1`", `"`");"
$readRecord = "return UnityEditor.SessionState.GetString(`"$recordKey`", `"`");"
$readPlaying = 'return UnityEditor.EditorApplication.isPlaying.ToString();'

# ─── 証拠と外部 command ───

function Save-Evidence([psobject]$Context, [string]$Name, [AllowNull()] [object]$Content = $null, [string]$Path = '') {
    if ($Context.DryRun) { return }
    if ($Path) { [void](Save-ScenarioArtifact $Context -Name $Name -Path $Path) }
    else { [void](Save-ScenarioArtifact $Context -Name $Name -Content $(if ($Content -is [string]) { $Content } else { ConvertTo-Json -InputObject $Content -Depth 6 })) }
}

function Invoke-CheckoutCommand([psobject]$Context, [string]$Executable, [string[]]$Arguments, [switch]$AllowFailure) {
    # checkout の root で走らせ、出力を返す。失敗は case を止める。
    $run = Invoke-ScenarioCommand $Context -Executable $Executable -Arguments $Arguments -WorkingDirectory $Context.CheckoutRoot -TimeoutMs 300000 -Environment $gitIdentity
    if (-not $Context.DryRun -and -not $AllowFailure -and $run.ExitCode -ne 0) { throw "$Executable $($Arguments -join ' ') が失敗しました（$($run.ExitCode)）: $($run.Output)" }
    return "$($run.Output)".Trim()
}

function Move-Aside([psobject]$Context, [string]$Path) {
    # driver は checkout の file を消さない。run の外部 root へ移す（Cleanup が外部 root ごと片付ける）。
    if ($Context.DryRun -or -not (Test-Path -LiteralPath $Path)) { return }
    $aside = Get-ScenarioDirectory $Context -Purpose "aside-$($Context.Case)-$($Context.Attempt.Number)"
    Move-Item -LiteralPath $Path -Destination (Join-Path $aside ([IO.Path]::GetFileName($Path)))
}

function Get-TargetCommit([psobject]$Context) {
    if ($Context.DryRun) { return 'dry-c2' }
    $file = Join-Path (Get-ScenarioDirectory $Context -Purpose 'commits') 'c2'
    if (-not (Test-Path -LiteralPath $file)) { [IO.File]::WriteAllText($file, (Invoke-CheckoutCommand $Context 'git' @('rev-parse', 'HEAD'))) }
    return [IO.File]::ReadAllText($file)
}

function Get-PatchedCommit([psobject]$Context) {
    if ($Context.DryRun) { return 'dry-c1' }
    $file = Join-Path (Get-ScenarioDirectory $Context -Purpose 'commits' -PathOnly) 'c1'
    if (-not (Test-Path -LiteralPath $file)) { throw "c1 の記録がありません（P1 から走らせます）: $file" }
    return [IO.File]::ReadAllText($file)
}

function Switch-Commit([psobject]$Context, [string]$Target, [string]$HooksPath = '') {
    # HooksPath が空なら、準備と後始末の切り替え: hook を動かさず、Unity が書き換えた追跡 file も捨てる。
    $more = @(if (-not $HooksPath) { $HooksPath = Get-ScenarioDirectory $Context -Purpose 'no-hooks'; '--discard-changes' })
    return Invoke-CheckoutCommand $Context 'git' (@('-c', "core.hooksPath=$($HooksPath.Replace('\', '/'))", 'switch', '--detach') + $more + $Target)
}

# ─── publish（X） ───

function Invoke-PublishAndRecord([psobject]$Context, [string]$Target) {
    # CI の手順と同じ: 前の結果の file を退ける → batch → 対応を書く。
    $result = Join-Path $Context.CheckoutRoot $resultRelative
    Move-Aside $Context $result
    $batch = Invoke-ScenarioBatch $Context -Method 'SampleGame.DependOnAll.Editor.Build.SampleGameContentBatch.BuildAndPublish' -Arguments '-osmPurpose', $purpose -TimeoutMs 2700000 -KillOnTimeout
    $summary = [ordered]@{ commit=$Target; exitCode=$batch.ExitCode; forced=$batch.Forced; resultExists=$false }
    if ($Context.DryRun) { return $summary }
    $summary.resultExists = Test-Path -LiteralPath $result
    if (-not $summary.resultExists) { throw "publish の結果の file がありません（終了コード $($batch.ExitCode)）: $($batch.LogPath)" }
    Save-Evidence $Context 'last-result.json' -Path $result
    [void](Invoke-CheckoutCommand $Context 'pwsh' @('-NoProfile', '-File', (Join-Path $Context.CheckoutRoot 'tools/ContentPin/record-git-content.ps1'), '-Commit', $Target, $result))
    $record = Join-Path $Context.CheckoutRoot "$originRelative/.git-commits/$Target.json"
    Save-Evidence $Context 'git-commit-record.json' -Path $record
    $entry = @((Get-Content -Raw -LiteralPath $record | ConvertFrom-Json).contents)[0]
    $manifest = Join-Path $Context.CheckoutRoot "$originRelative/$($entry.revision)/transport.json"
    Save-Evidence $Context 'transport.json' -Path $manifest
    $summary.revision = $entry.revision
    $summary.recordedDigest = $entry.manifestSha256
    $summary.manifestSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $manifest).Hash.ToLowerInvariant()
    Save-Evidence $Context 'publish.json' $summary
    return $summary
}

# ─── 開発者の checkout（Y） ───

function Set-EmptyCache([psobject]$Context, [string]$Name) {
    # 他の欄は残し、cache だけを run の外部 root の空の directory に替える。
    $path = Join-Path $Context.CheckoutRoot $deliverySettings
    $settings = if (Test-Path -LiteralPath $path) { Get-Content -Raw -LiteralPath $path | ConvertFrom-Json -AsHashtable } else { @{} }
    $settings.cacheRoot = Get-ScenarioDirectory $Context -Purpose "$Name-$($Context.Attempt.Number)"
    $settings.budget = 10737418240
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $deliverySettings -Content (ConvertTo-Json -InputObject $settings -Depth 4))
    if (-not $Context.DryRun -and @(Get-ChildItem -LiteralPath $settings.cacheRoot -Force).Count -ne 0) { throw "cache が空ではありません: $($settings.cacheRoot)" }
    return $settings.cacheRoot
}

function Install-Hook([psobject]$Context) {
    # 説明書の入れ方と同じ写し（git archive）を、.git の代わりに run の directory へ置く。
    $hooks = Get-ScenarioDirectory $Context -Purpose "hooks-$($Context.Attempt.Number)"
    $tools = Get-ScenarioDirectory $Context -Purpose "osm-$($Context.Attempt.Number)"
    if ($Context.DryRun) { return $hooks }
    $archive = Join-Path $hooks 'tools.zip'
    [void](Invoke-CheckoutCommand $Context 'git' @('archive', '--format=zip', '-o', $archive, 'HEAD', 'tools/ContentPin', 'tools/content-acquire-request.ps1'))
    Expand-Archive -LiteralPath $archive -DestinationPath $tools
    $text = "#!/bin/sh`nsh `"$($tools.Replace('\', '/'))/tools/ContentPin/git-hook.sh`" `"`$@`"`n"
    foreach ($name in 'post-checkout', 'post-merge') { [IO.File]::WriteAllText((Join-Path $hooks $name), $text) }
    return $hooks
}

function Save-State([psobject]$Context, [string]$Point, [string]$CacheRoot) {
    # pin の file の写しと SHA-256、依頼の file の有無、cache の一覧、HEAD。
    if ($Context.DryRun) { return @{ pinSha256='' } }
    $pin = Join-Path $Context.CheckoutRoot $pinFile
    Save-Evidence $Context "$Point-pin.json" -Path $pin
    $state = [ordered]@{ point=$Point; head=(Invoke-CheckoutCommand $Context 'git' @('rev-parse', 'HEAD')); pinSha256=(Get-FileHash -Algorithm SHA256 -LiteralPath $pin).Hash.ToLowerInvariant() }
    $state.requests = @($requestFiles | Where-Object { Test-Path -LiteralPath (Join-Path $Context.CheckoutRoot $_) })
    $state.cache = @(Get-ChildItem -LiteralPath $CacheRoot -Recurse -File -Force | ForEach-Object { [IO.Path]::GetRelativePath($CacheRoot, $_.FullName).Replace('\', '/') } | Sort-Object)
    Save-Evidence $Context "$Point-state.json" $state
    return $state
}

function Assert-NoRequest([psobject]$Context, [psobject]$State) {
    if (-not $Context.DryRun -and @($State.requests).Count -ne 0) { throw "$($State.point): 依頼の file が残っています: $($State.requests -join ', ')" }
}

function Open-Editor([psobject]$Context) {
    $session = Start-ScenarioEditor $Context -KillOnTimeout
    [void](Send-ScenarioEditor $Context $session -Code "return OneStarMaker.Editor.Play.PlayEntry.Select(`"$purpose`", OneStarMaker.Editor.Play.PlayEntryRoute.Built).Status.ToString();")
    # 開いている Scene を再利用する Play は入口が拒むので、空の Scene にしておく。
    [void](Send-ScenarioEditor $Context $session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
    return $session
}

function Get-Outcomes([string]$Value) {
    $json = ("$Value" -split "\n@@", 2)[-1]
    if (-not $json.StartsWith('{')) { return @() }
    return @(($json | ConvertFrom-Json).items)
}

function Wait-Outcome([psobject]$Context, [psobject]$Session, [string]$Name, [scriptblock]$Match) {
    # Match に合う結果が残り、取得が走っていない所まで待って、その結果を保存する。
    if ($Context.DryRun) { return $null }
    # closure からはこの script の関数が見えないので、値として渡す。
    $read = ${function:Get-Outcomes}
    $until = { param($value) "$value".StartsWith('False') -and @(& $read $value | Where-Object $Match).Count -gt 0 }.GetNewClosure()
    $value = Wait-ScenarioEditor $Context $Session -Code $readOutcomes -TimeoutMs 900000 -Until $until
    Save-Evidence $Context "$Name-outcomes.txt" "$value"
    $outcome = @(Get-Outcomes $value | Where-Object $Match)[-1]
    Save-Evidence $Context "$Name-outcome.json" $outcome
    return $outcome
}

function Invoke-SwitchAndAcquire([psobject]$Context, [psobject]$Session, [string]$Name, [string]$Target, [string]$Hooks, [string]$CacheRoot) {
    # 切り替えの後は、Editor にも窓にも触れない。きっかけ Request の新しい結果だけを待つ。
    $known = @(if (-not $Context.DryRun) { Get-Outcomes (Read-ScenarioEditor $Context $Session -Code $readOutcomes) | ForEach-Object { $_.operationId } })
    Save-Evidence $Context "$Name-switch.txt" (Switch-Commit $Context $Target $Hooks)
    [void](Save-State $Context "$Name-switched" $CacheRoot)
    $outcome = Wait-Outcome $Context $Session "$Name-request" { $_.trigger -ceq 'Request' -and $known -cnotcontains $_.operationId }.GetNewClosure()
    return [pscustomobject]@{ Outcome=$outcome; State=(Save-State $Context "$Name-acquired" $CacheRoot) }
}

function Invoke-Play([psobject]$Context, [psobject]$Session, [string]$Name) {
    # 経路 Built の Play を 1 回。入口の記録が終わりの状態になるまで待って保存し、Play を止める。
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.EraseString(`"$recordKey`"); return `"erased`";")
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";')
    if ($Context.DryRun) { return $null }
    $record = "$(Wait-ScenarioEditor $Context $Session -Code $readRecord -QuietMs 20000 -TimeoutMs 900000 -Until { param($value) "$value" -match '"state"\s*:\s*"(EnteredPlay|Blocked|StartupFailed)"' })"
    Save-Evidence $Context "$Name-play-record.json" $record
    if ((Read-ScenarioEditor $Context $Session -Code $readPlaying) -ceq 'True') {
        [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
        [void](Wait-ScenarioEditor $Context $Session -Code $readPlaying -Until { param($value) $value -ceq 'False' } -QuietMs 5000 -TimeoutMs 600000)
    }
    $play = ($record | ConvertFrom-Json).record
    return [ordered]@{ state=$play.state; revision=$play.revision; candidateDigest=$play.candidateDigest; candidateSource=$play.candidateSource }
}

function Invoke-BatchAcquire([psobject]$Context, [int]$Try) {
    # process の終了コードと取得の結果を、別々の証拠にする。一方から他方を推さない。
    $batch = Invoke-ScenarioBatch $Context -Method 'OneStarMaker.Editor.Play.ContentAcquireBatch.Run' -NoQuit -TimeoutMs 600000 -KillOnTimeout
    $exit = [ordered]@{ try=$Try; status=$batch.Status; exitCode=$batch.ExitCode; forced=$batch.Forced; obtained=($batch.Status -ceq 'exited' -and -not $batch.Forced) }
    if ($Context.DryRun) { $exit.obtained = $true; return $exit }
    Save-Evidence $Context "H2-batch-$Try-exit.json" $exit
    $lines = @(Get-Content -LiteralPath $batch.LogPath | Where-Object { $_ -match '^\[ContentAcquireBatch\] end ' })
    Save-Evidence $Context "H2-batch-$Try-result.txt" $(if ($lines) { $lines -join "`n" } else { '(no result line)' })
    return $exit
}

# ─── case の列 ───

$scenario = New-Scenario -Name 's5e' -Checkout 'X', 'Y'

Add-ScenarioCase $scenario -Name 'P1' -Checkout 'X' -Patches $patch -Body {
    param($context)
    $c2 = Get-TargetCommit $context
    try {
        [void](Invoke-CheckoutCommand $context 'git' @('add', '-A'))
        [void](Invoke-CheckoutCommand $context 'git' @('-c', 'commit.gpgsign=false', '-c', "core.hooksPath=$((Get-ScenarioDirectory $context -Purpose 'no-hooks').Replace('\', '/'))", 'commit', '-q', '-m', 'S5-e scenario: c1'))
        $c1 = if ($context.DryRun) { 'dry-c1' } else { Invoke-CheckoutCommand $context 'git' @('rev-parse', 'HEAD') }
        if (-not $context.DryRun) { [IO.File]::WriteAllText((Join-Path (Get-ScenarioDirectory $context -Purpose 'commits') 'c1'), $c1) }
        return Invoke-PublishAndRecord $context $c1
    }
    finally { [void](Switch-Commit $context $c2) }
}

Add-ScenarioCase $scenario -Name 'P2' -Checkout 'X' -Body { param($context) Invoke-PublishAndRecord $context (Get-TargetCommit $context) }

Add-ScenarioCase $scenario -Name 'H' -Checkout 'Y' -Body {
    param($context)
    $c1 = Get-PatchedCommit $context
    $c2 = Get-TargetCommit $context
    $summary = [ordered]@{ c1=$c1; c2=$c2 }
    $left = @($requestFiles | Where-Object { Test-Path -LiteralPath (Join-Path $context.CheckoutRoot $_) })
    if ($left.Count -ne 0) { throw "始める前から依頼の file が在ります: $($left -join ', ')" }
    [void](Set-ScenarioFile $context -Checkout 'Y' -Path $originSettings -Content (ConvertTo-Json -InputObject @{ originRoot=(Join-Path $context.Roots['X'] $originRelative); lanBaseUrl='' }))
    [void](Set-ScenarioFile $context -Checkout 'Y' -Path $pinFile -Content $initialPin)
    $hooks = Install-Hook $context
    $session = $null
    try {
        # H1
        $cache = Set-EmptyCache $context 'cache-a'
        $session = Open-Editor $context
        [void](Save-State $context 'H1-before' $cache)
        $h1 = Invoke-SwitchAndAcquire $context $session 'H1' $c1 $hooks $cache
        $summary.h1 = [ordered]@{ request=$h1.Outcome; play=(Invoke-Play $context $session 'H1') }
        $closing = $session; $session = $null
        [void](Stop-ScenarioEditor $context $closing)

        # H2。版は c1、pin は H1 の後の bytes のまま。
        $exit = $null
        foreach ($try in 1..3) {
            $cache = Set-EmptyCache $context "cache-b$try"
            $before = Save-State $context "H2-batch-$try-before" $cache
            Assert-NoRequest $context $before
            if ($before.pinSha256 -cne $h1.State.pinSha256) { throw 'H1 の後に pin の file が変わっています。' }
            $exit = Invoke-BatchAcquire $context $try
            if ($exit.obtained) { break }
        }
        $after = Save-State $context 'H2-batch-after' $cache
        Assert-NoRequest $context $after
        $session = Open-Editor $context
        $sent = Send-ScenarioEditor $context $session -Code 'var r = OneStarMaker.Editor.Play.PlayEntry.StartAcquire(); return r.Status + "|" + r.OperationId + "|" + r.Reason;'
        $manual = $null
        if (-not $context.DryRun) {
            Save-Evidence $context 'H2-manual-start.txt' "$($sent.Value)"
            $id = "$($sent.Value)".Split('|')[1]
            if ($id) { $manual = Wait-Outcome $context $session 'H2-manual' { $_.operationId -ceq $id }.GetNewClosure() }
        }
        $state = Save-State $context 'H2-manual-after' $cache
        $summary.h2 = [ordered]@{ batch=$exit; pinUnchanged=($state.pinSha256 -ceq $h1.State.pinSha256); manualStart="$($sent.Value)"; manual=$manual; play=(Invoke-Play $context $session 'H2') }

        # H3
        $c3 = Invoke-CheckoutCommand $context 'git' @('commit-tree', "$c2^{tree}", '-p', $c2, '-m', 'S5-e scenario: c3')
        $summary.c3 = $c3
        $h3 = Invoke-SwitchAndAcquire $context $session 'H3' $c3 $hooks $cache
        $summary.h3 = [ordered]@{ request=$h3.Outcome; play=(Invoke-Play $context $session 'H3') }
    }
    finally {
        if ($null -ne $session) { [void](Stop-ScenarioEditor $context $session) }
        [void](Switch-Commit $context $c2)
        if (-not $context.DryRun) {
            # hook が書いた物を片付ける。残すと、この checkout の次の利用者が、この run の pin と依頼を拾う。
            foreach ($relative in $requestFiles) {
                $path = Join-Path $context.CheckoutRoot $relative
                if (Test-Path -LiteralPath $path) { Save-Evidence $context "left-$([IO.Path]::GetFileName($relative))" -Path $path; Move-Aside $context $path }
            }
            [IO.File]::WriteAllText((Join-Path $context.CheckoutRoot $pinFile), $initialPin, [Text.UTF8Encoding]::new($false))
        }
    }
    Save-Evidence $context 'summary.json' $summary
    return $summary
}

Add-ScenarioCase $scenario -Name 'Cleanup' -Body {
    param($context)
    # X の publish と対応は、検証用の checkout の git 管理外の file として残る。
    [void](Reset-ScenarioFiles $context -Checkout 'Y')
    [void](Remove-ScenarioDirectories $context)
    return @{ cleaned=$true }
}

$checkoutRoots = @{}
if ($XRoot) { $checkoutRoots.X = $XRoot }
if ($YRoot) { $checkoutRoots.Y = $YRoot }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[s5e] done: $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
