<#
.SYNOPSIS
    S4-4c（Content Directory の登録の寿命の実測）の case の列を実行する。
.DESCRIPTION
    判定 C の実行担当が呼ぶ driver（Phase B の担当は harness の成立の確認にだけ使う）。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の
    scenario `s44c` で、checkout X を使い、HANDOFF（docs/handoff/REGISTRATION_LIFETIME_SPIKE.md）§5 の順で Build と 15 の round を走らせる。
    - Build: run-tests.ps1 の batch で第 1 process（LifetimeBuilds.FirstProcess）を走らせ、directory D を run の外部 root に build する。
    - round: 窓のある Editor を 1 つの process ずつ起こし、送る eval で probe（LifetimeProbe）の操作と観測点を §2.2 の列の順に呼ぶ。
      KeepEnterReload の round だけ、Domain Reload を有効にする固定 patch（tools/s44c-domain-reload-on.patch）を基盤が当てて戻す。
    checkout の用意と事前確認、patch の適用と復元、process の起動と終了の確認、Editor の adapter、run の root と外部 root、証拠の置き場は基盤が持つ。
    この file が持つのは S4-4c に固有の物だけ: case の列、round の操作の列、eval の code、Script Changes While Playing の値の記録と戻し、
    reload を待つ期限が切れた時の分類の材料（外部 root の record の file を読む）、保存する証拠。

    この driver は合否を判定しない。照合は判定の担当が保存された record と Editor の log で HANDOFF §2.4・§2.5 のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す（round の中の操作の失敗は record の値で、exit を変えない）。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。
.PARAMETER Only
    走らせる case（既定は全て）。止まった run の続きに使う（HANDOFF §5 の「止まった時の回復」）。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Commit
    対象の commit（GO 候補 head）。省くと driver のある checkout の HEAD になるので、判定 C では省かない。
.PARAMETER XRoot
    checkout X（登録した検証用の checkout）。省けば基盤が用意する。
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

$probeType = 'OneStarMaker.Tests.Editor.Spikes.RegistrationLifetime.LifetimeProbe, OneStarMaker.Tests.Editor'
$buildsFilter = 'OneStarMaker.Tests.Editor.Spikes.RegistrationLifetime.LifetimeBuilds.FirstProcess$'
$domainReloadPatch = 'tools/s44c-domain-reload-on.patch'
# Script Changes While Playing（user の EditorPrefs。0 = Recompile And Continue Playing）。
$scriptChangesKey = 'ScriptCompilationDuringPlay'
# Play の入口（今は SampleGame の物）が何も書かずに Addressables の Play で通る、明示の content の設定（環境変数の層）。
# Editor の process の環境変数に置くので、file を書かず、process と一緒に消える。Game を差し替えた時に直すのはこの 1 箇所だけ（HANDOFF §2.10）。
$entryEnvironment = @{ Name='SAMPLEGAME_CONTENT__RUNTIMEMODE'; Value='addressables' }
$playTimeoutMs = 600000
$reloadTimeoutMs = 600000

# round の操作の列（HANDOFF §2.2 の表）。Play・Exit は Play の出入り、Gc は強制の GC と Og・Lg、Trigger・Restore は trigger の書き換えと戻し、
# ScriptReload は Edit の RequestScriptReload（Clean の O8 の前）。Lpre の点の名前は Lpre-Or・Lpre-O5。
$rounds = [ordered]@{
    Clean          = @{ ScriptChanges=$null; Steps=@('O0', 'Play', 'O1', 'Register', 'Load', 'O2', 'ReleaseAsset', 'Release', 'O3', 'Exit', 'O4', 'Play', 'O5', 'Lpre-O5', 'N', 'O6', 'Release', 'Oh', 'L', 'O7', 'Gc', 'Exit', 'Sweep', 'ScriptReload', 'O8') }
    KeepNoReload   = @{ ScriptChanges=$null; Steps=@('O0', 'Play', 'O1', 'Register', 'Load', 'O2', 'KeepPending', 'Exit', 'O4', 'Play', 'O5', 'Lpre-O5', 'N', 'O6', 'Release', 'Oh', 'L', 'O7', 'Gc', 'Exit', 'Sweep', 'O8') }
    CompileNoKeep  = @{ ScriptChanges=0; Steps=@('O0', 'Play', 'O1', 'Register', 'Load', 'O2', 'ReleaseAsset', 'Release', 'O3', 'Ot', 'Trigger', 'Or', 'Lpre-Or', 'Exit', 'O4', 'Play', 'O5', 'Lpre-O5', 'N', 'O6', 'Release', 'Oh', 'L', 'O7', 'Gc', 'Exit', 'Restore', 'Sweep', 'O8') }
    KeepEnterReload = @{ ScriptChanges=$null; Patch=$true; Steps=@('O0', 'Play', 'O1', 'Register', 'Load', 'O2', 'KeepPending', 'Exit', 'O4', 'Play', 'O5', 'Lpre-O5', 'N', 'O6', 'Release', 'Oh', 'L', 'O7', 'Gc', 'Exit', 'Sweep', 'O8') }
    CompileInPlay  = @{ ScriptChanges=0; Steps=@('O0', 'Play', 'O1', 'Register', 'Load', 'O2', 'KeepAll', 'Ot', 'Trigger', 'Or', 'Lpre-Or', 'Exit', 'O4', 'Play', 'O5', 'Lpre-O5', 'N', 'O6', 'Release', 'Oh', 'L', 'O7', 'Gc', 'Exit', 'Restore', 'Sweep', 'O8') }
}

# ─── eval の code（probe の internal static を reflection で呼ぶ。EditorApplication・EditorPrefs・環境変数） ───

function ConvertTo-CSharpString([string]$Value) { return '@"' + $Value.Replace('"', '""') + '"' }

function Get-ProbeCode([string]$Method, [object[]]$Arguments = @()) {
    $list = @($Arguments | ForEach-Object { if ($_ -is [bool]) { if ($_) { 'true' } else { 'false' } } else { ConvertTo-CSharpString "$_" } }) -join ', '
    return @"
var t = System.Type.GetType("$probeType");
if (t == null) return "error: the probe type is not loaded";
return (string)t.GetMethod("$Method", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { $list });
"@
}
# domain id | isPlaying | 最後の操作 | load の状態 | armed。待ちの Until は GetNewClosure の closure で、この script の関数を呼べないので、
# 欄は Split-State を使わずに直接分ける（応答が probe の値でない時は欄が 5 つに満たない）。
$stateCode = Get-ProbeCode 'State'
$readScriptChanges = "return UnityEditor.EditorPrefs.HasKey(`"$scriptChangesKey`") ? UnityEditor.EditorPrefs.GetInt(`"$scriptChangesKey`").ToString() : `"absent`";"

function Get-ScriptChangesSetCode([string]$Value) {
    if ($Value -ceq 'absent') { return "UnityEditor.EditorPrefs.DeleteKey(`"$scriptChangesKey`"); return `"deleted`";" }
    return "UnityEditor.EditorPrefs.SetInt(`"$scriptChangesKey`", $([int]$Value)); return `"set`";"
}

function Split-State([AllowNull()] [string]$Value) {
    $parts = "$Value".Split('|')
    while ($parts.Count -lt 5) { $parts += '' }
    return [pscustomobject]@{ Domain=$parts[0]; Playing=$parts[1]; Last=$parts[2]; Load=$parts[3]; Armed=$parts[4] }
}

# ─── 証拠と外部 root ───

function Save-Evidence([psobject]$Context, [string]$Name, [AllowNull()] [object]$Content = $null, [string]$Path = '') {
    # -DryRun では基盤の関数が値を返さないので、証拠を残さない（空の値を証拠と取り違えない）。
    if ($Context.DryRun) { return $null }
    if ($Path) {
        if (-not (Test-Path -LiteralPath $Path)) { Write-ScenarioRecord $Context @{ step='evidence'; name=$Name; missing=$Path }; return $null }
        return Save-ScenarioArtifact $Context -Name $Name -Path $Path
    }
    return Save-ScenarioArtifact $Context -Name $Name -Content $Content
}

function Get-LifeRoot([psobject]$Context) { return Get-ScenarioDirectory $Context -Purpose 'life' }

function Read-FirstFacts([psobject]$Context) {
    $path = Join-Path (Get-LifeRoot $Context) 'first.json'
    if (-not (Test-Path -LiteralPath $path)) { throw "第 1 process の first.json がありません: $path（Build の case を先に走らせます）" }
    return Get-Content -Raw -LiteralPath $path | ConvertFrom-Json
}

function Get-ReloadMaterial([string]$RecordPath) {
    # reload を待つ期限が切れた時の分類の材料（HANDOFF §2.5 の判定の順）。最後の事象の送りの後の heartbeat・isCompiling・reload の行。
    if (-not (Test-Path -LiteralPath $RecordPath)) { return [ordered]@{ recordExists=$false } }
    $lines = @(Get-Content -LiteralPath $RecordPath | ForEach-Object { try { $_ | ConvertFrom-Json } catch { $null } } | Where-Object { $null -ne $_ })
    $send = -1
    for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i].type -ceq 'event-send') { $send = $i } }
    $after = if ($send -ge 0) { @($lines | Select-Object -Skip ($send + 1)) } else { @() }
    $beats = @($after | Where-Object { $_.type -ceq 'heartbeat' })
    return [ordered]@{
        recordExists=$true; lastEventSend=$(if ($send -ge 0) { "$($lines[$send].point) $($lines[$send].at)" } else { '' })
        heartbeatsAfter=$beats.Count; compilingSeen=@($beats | Where-Object { $_.compiling -eq $true }).Count -gt 0
        reloadsAfter=@($after | Where-Object { $_.type -ceq 'reload' }).Count; domainsAfter=@($after | ForEach-Object { $_.domain } | Select-Object -Unique)
        lastHeartbeat=$(if ($beats.Count -gt 0) { $beats[-1].at } else { '' }); lastLine=$(if ($lines.Count -gt 0) { "$($lines[-1].type) $($lines[-1].at)" } else { '' })
    }
}

# ─── Script Changes While Playing（run の元の値を driver.jsonl に 1 つ持ち、各 round の始めと終わりにその値へ戻す。HANDOFF §2.11） ───

function Get-RunOriginal([psobject]$Context) {
    $journal = Join-Path $Context.State.Run.Root 'driver.jsonl'
    if (-not (Test-Path -LiteralPath $journal)) { return $null }
    foreach ($line in Get-Content -LiteralPath $journal) {
        $row = try { $line | ConvertFrom-Json } catch { $null }
        if ($null -ne $row -and $row.PSObject.Properties['step'] -and $row.step -ceq 'script-changes-original') { return [string]$row.value }
    }
    return $null
}

function Set-ScriptChanges([psobject]$Context, [psobject]$Session, [string]$Value, [string]$Why) {
    [void](Send-ScenarioEditor $Context $Session -Code (Get-ScriptChangesSetCode $Value))
    $read = "$(Read-ScenarioEditor $Context $Session -Code $readScriptChanges)"
    Write-ScenarioRecord $Context @{ step='script-changes'; why=$Why; requested=$Value; readBack=$read }
    return $read
}

# ─── round の段 ───

function Invoke-ProbeOp([psobject]$Context, [psobject]$Session, [string]$Method, [object[]]$Arguments, [string]$Expect) {
    # 送る eval は 1 回だけ。応答が失われた時は送り直さず、最後の操作の印（name:point:outcome）を読む。
    $sent = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode $Method $Arguments)
    if ($sent.Answered) { return "$($sent.Value)" }
    $value = Wait-ScenarioEditor $Context $Session -Code $stateCode -TimeoutMs 120000 -Until { param($v) $p = "$v".Split('|'); $p.Count -ge 5 -and $p[2].StartsWith($Expect) }.GetNewClosure()
    return (Split-State $value).Last
}

function Wait-Domain([psobject]$Context, [psobject]$Session, [string]$Before, [string]$RecordPath, [string]$Point) {
    # reload の後の domain id を待つ。期限が切れたら、record の file から分類の材料を書いて失敗にする。
    try {
        # reload の間に送った eval は Editor の log に「Main thread operation timed out」の Error を残す（harness の確認で 3 件）。
        # 最初の 30 秒は送らない（Play の移行の QuietMs と同じ扱い）。
        $value = Wait-ScenarioEditor $Context $Session -Code $stateCode -QuietMs 30000 -TimeoutMs $reloadTimeoutMs -Until { param($v) $p = "$v".Split('|'); $p.Count -ge 5 -and $p[0].Length -gt 0 -and $p[0] -cne $Before }.GetNewClosure()
        return Split-State $value
    }
    catch {
        Write-ScenarioRecord $Context @{ step='reload-wait'; point=$Point; outcome='expired'; reason="$_"; material=(Get-ReloadMaterial $RecordPath) }
        throw
    }
}

function Invoke-Play([psobject]$Context, [psobject]$Session, [bool]$Enter, [int]$Index) {
    $point = if ($Enter) { "play-$Index" } else { "exit-$Index" }
    [void](Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'Mark' @('event-send', $point)))
    $code = if ($Enter) { 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";' } else { 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";' }
    [void](Send-ScenarioEditor $Context $Session -Code $code)
    $want = if ($Enter) { 'True' } else { 'False' }
    # 移行の間は eval を送らない（QuietMs。Play の移行の間に eval を送ると Editor が Console に Error を残しうる）。
    $value = Wait-ScenarioEditor $Context $Session -Code $stateCode -QuietMs 45000 -TimeoutMs $playTimeoutMs -Until { param($v) $p = "$v".Split('|'); $p.Count -ge 5 -and $p[1] -ceq $want }.GetNewClosure()
    return "$point -> playing=$((Split-State $value).Playing) domain=$((Split-State $value).Domain)"
}

function Invoke-Reload([psobject]$Context, [psobject]$Session, [string]$Method, [string]$Point, [string]$RecordPath) {
    # trigger の書き換え・戻し、または Edit の RequestScriptReload。事象の送りの印を先に書き、domain id の変化を待つ。
    $before = (Split-State (Read-ScenarioEditor $Context $Session -Code $stateCode)).Domain
    [void](Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'Mark' @('event-send', $Point)))
    $code = if ($Method) { Get-ProbeCode $Method } else { 'UnityEditor.EditorUtility.RequestScriptReload(); return "requested";' }
    $sent = Send-ScenarioEditor $Context $Session -Code $code
    # probe が書き換えを拒んだ（outcome の exception）時は compile が起きないので、reload を待たずに止める。
    if ($sent.Answered -and "$($sent.Value)" -like '*:exception') { throw "probe operation failed: $($sent.Value)" }
    $after = Wait-Domain $Context $Session $before $RecordPath $Point
    return "$Point sent=$($sent.Answered):$($sent.Value) -> domain=$($after.Domain) playing=$($after.Playing)"
}

function Invoke-Step([psobject]$Context, [psobject]$Session, [string]$Step, [hashtable]$Counters, [string]$RecordPath) {
    switch -Regex ($Step) {
        '^O[0-9a-z]+$' { return Invoke-ProbeOp $Context $Session 'Observe' @($Step) "observe:$($Step):" }
        '^Play$' { $Counters.play++; return Invoke-Play $Context $Session $true $Counters.play }
        '^Exit$' { $Counters.exit++; return Invoke-Play $Context $Session $false $Counters.exit }
        '^Register$' { return Invoke-ProbeOp $Context $Session 'Register' @() 'register::' }
        '^N$' { return Invoke-ProbeOp $Context $Session 'NextRegister' @() 'next-register::' }
        '^Load$' {
            $started = Invoke-ProbeOp $Context $Session 'Load' @() 'load::'
            if ($started -notlike '*:ok') { return $started }
            $value = Wait-ScenarioEditor $Context $Session -Code $stateCode -TimeoutMs 120000 -Until { param($v) $p = "$v".Split('|'); $p.Count -ge 5 -and $p[3] -cne 'pending' }
            return "$started -> $((Split-State $value).Load)"
        }
        '^ReleaseAsset$' { return Invoke-ProbeOp $Context $Session 'ReleaseAsset' @() 'release-asset::' }
        '^KeepPending$' { return Invoke-ProbeOp $Context $Session 'Keep' @($true) 'keep:pending:' }
        '^KeepAll$' { return Invoke-ProbeOp $Context $Session 'Keep' @($false) 'keep:all:' }
        '^Release$' { return Invoke-ProbeOp $Context $Session 'Release' @() 'release::' }
        '^(Lpre-.+|L)$' { return Invoke-ProbeOp $Context $Session 'DeleteLease' @($Step) "delete-lease:$($Step):" }
        '^Gc$' {
            # 強制の GC の後の生の open（Og）と削除の lease（Lg）。主の判定（O7 まで）の後だけに置く。
            $gc = Invoke-ProbeOp $Context $Session 'ForceGc' @() 'force-gc::'
            $og = Invoke-ProbeOp $Context $Session 'Observe' @('Og') 'observe:Og:'
            $lg = Invoke-ProbeOp $Context $Session 'DeleteLease' @('Lg') 'delete-lease:Lg:'
            return "$gc; $og; $lg"
        }
        '^Sweep$' { return Invoke-ProbeOp $Context $Session 'Sweep' @() 'sweep::' }
        '^Trigger$' {
            # 応答が失われても書き換えは起きうるので、送る前に「戻す要あり」にし、probe が拒んだ時だけ外す。
            $Counters.triggered = $true
            try { return Invoke-Reload $Context $Session 'TriggerCompile' 'trigger' $RecordPath }
            catch { if ("$_" -like 'probe operation failed*') { $Counters.triggered = $false }; throw }
        }
        '^Restore$' { $r = Invoke-Reload $Context $Session 'RestoreTrigger' 'restore-trigger' $RecordPath; $Counters.triggered = $false; return $r }
        '^ScriptReload$' { return Invoke-Reload $Context $Session '' 'script-reload' $RecordPath }
        default { throw "未知の段です: $Step" }
    }
}

function Invoke-Round([psobject]$Context, [string]$Kind) {
    $definition = $rounds[$Kind]
    $session = Start-ScenarioEditor $Context -KillOnTimeout
    $summary = [ordered]@{ case=$Context.Case; kind=$Kind; steps=[Collections.Generic.List[object]]::new() }
    if ($Context.DryRun) { $summary.dryRun = $true; $summary.plannedSteps = @($definition.Steps); return $summary }
    $first = Read-FirstFacts $Context
    $recordPath = Join-Path (Get-LifeRoot $Context) "records/$($Context.Case).jsonl"
    $counters = @{ play=0; exit=0; triggered=$false }
    $armed = $false
    $stoppedAt = ''
    $original = $null
    try {
        # 環境の準備: Play の入口の明示の設定（環境変数の層）と空の Scene。
        [void](Send-ScenarioEditor $Context $session -Code "System.Environment.SetEnvironmentVariable(`"$($entryEnvironment.Name)`", `"$($entryEnvironment.Value)`"); return `"set`";")
        $readEntry = "return System.Environment.GetEnvironmentVariable(`"$($entryEnvironment.Name)`") ?? `"(null)`";"
        $summary.entryEnvironment = [string](Read-ScenarioEditor $Context $session -Code $readEntry)
        [void](Send-ScenarioEditor $Context $session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')

        # Script Changes While Playing: run の最初の round の開始時の値を run の元の値として 1 回だけ書く。違えば元の値に戻す。
        $current = "$(Read-ScenarioEditor $Context $session -Code $readScriptChanges)"
        $original = Get-RunOriginal $Context
        if ($null -eq $original) { $original = $current; Write-ScenarioRecord $Context @{ step='script-changes-original'; value=$original } }
        if ($current -cne $original) { [void](Set-ScriptChanges $Context $session $original 'restore-at-start') }
        if ($null -ne $definition.ScriptChanges) { [void](Set-ScriptChanges $Context $session "$($definition.ScriptChanges)" 'round-setting') }

        $arm = Invoke-ProbeOp $Context $session 'Arm' @($recordPath, $Kind, $Context.Case, $first.directory, $first.identity, $first.target,
            $first.locks[0], $first.locks[1], $first.runId, $first.head, $first.digest) 'arm::'
        $summary.arm = $arm
        if ($arm -notlike 'armed*' -and $arm -cne 'arm::ok') { throw "probe を arm できませんでした: $arm" }
        $armed = $true
        foreach ($step in $definition.Steps) {
            try {
                $result = Invoke-Step $Context $session $step $counters $recordPath
                $summary.steps.Add([ordered]@{ step=$step; result="$result" })
                # probe 自身の失敗（outcome の exception）は harness の不成立なので、そこで列を止める（製品の失敗は record の値で、列を止めない）。
                if ("$result" -like '*:exception' -or "$result" -like 'error:*') { $stoppedAt = $step; break }
            }
            catch {
                $summary.steps.Add([ordered]@{ step=$step; error="$_" })
                $stoppedAt = $step
                break
            }
        }
    }
    catch { $summary.error = "$_"; if (-not $stoppedAt) { $stoppedAt = 'setup' } }
    finally {
        # 後始末: trigger を戻し、Play を出て、Script Changes While Playing を run の元の値へ戻し、終了行を書いてから Editor を止める。
        # ここの失敗は記録だけにする（trigger が戻らなければ基盤が case の後の git status で検出して隔離する）。
        $cleanup = [ordered]@{}
        try {
            $state = Split-State (Read-ScenarioEditor $Context $session -Code $stateCode)
            if ($state.Playing -ceq 'True') { $cleanup.exit = Invoke-Play $Context $session $false 99 }
            if ($counters.triggered) { $cleanup.restore = Invoke-Reload $Context $session 'RestoreTrigger' 'restore-trigger-cleanup' $recordPath }
        }
        catch { $cleanup.error = "$_" }
        if ($null -ne $original) {
            try { $cleanup.scriptChanges = Set-ScriptChanges $Context $session $original 'restore-at-end' } catch { $cleanup.scriptChangesError = "$_" }
        }
        if ($armed) {
            try { $cleanup.finish = Invoke-ProbeOp $Context $session 'Finish' @(($stoppedAt -eq ''), $stoppedAt) 'finish::' } catch { $cleanup.finishError = "$_" }
        }
        $summary.cleanup = $cleanup
        $summary.stoppedAt = $stoppedAt
        $exit = Stop-ScenarioEditor $Context $session
        $summary.editorExitCode = $exit.ExitCode
        $summary.editorForced = $exit.Forced
        [void](Save-Evidence $Context -Name 'record.jsonl' -Path $recordPath)
        [void](Save-Evidence $Context -Name 'editor.log' -Path $session.LogPath)
    }
    [void](Save-Evidence $Context -Name 'summary.json' -Content (ConvertTo-Json -InputObject $summary -Depth 6))
    Write-ScenarioRecord $Context @{ step='round'; summary=$summary }
    return $summary
}

# ─── case の列 ───

$scenario = New-Scenario -Name 's44c' -Checkout 'X'

Add-ScenarioCase $scenario -Name 'Build' -Checkout 'X' -Body {
    param($context)
    $root = Get-LifeRoot $context
    $r = Invoke-ScenarioTests $context -Filter $buildsFilter -ExpectedTotal 1 -Environment @{ S44C_ROOT=$root; S44C_RUN_ID=$context.RunId }
    $summary = [ordered]@{ case=$context.Case; status=$r.Status; total=$r.Total; stepPath=$r.StepPath; terminationConfirmed=$r.TerminationConfirmed; root=$root }
    [void](Save-Evidence $context -Name 'first.json' -Path (Join-Path $root 'first.json'))
    [void](Save-Evidence $context -Name 'record.jsonl' -Path (Join-Path $root 'records/Build.jsonl'))
    Write-ScenarioRecord $context @{ step='build'; summary=$summary }
    return $summary
}

foreach ($kind in $rounds.Keys) {
    # if 式の値にすると空の配列が $null になり、空の patch の path が 1 つ渡るので、配列を先に作る。
    $patches = [string[]]@()
    if ($rounds[$kind].ContainsKey('Patch')) { $patches = [string[]]@($domainReloadPatch) }
    # body は script の中で書いた scriptblock にする（[scriptblock]::Create や GetNewClosure の closure は、この script の関数が見えない
    # session state に結び付く）。round の種類は case の名前（<種類>-<番号>）から取る。
    foreach ($n in 1..3) {
        Add-ScenarioCase $scenario -Name "$kind-$n" -Checkout 'X' -Patches $patches -Body { param($context) return Invoke-Round $context ($context.Case -replace '-[0-9]+$', '') }
    }
}

$checkoutRoots = @{}
if ($XRoot) { $checkoutRoots.X = $XRoot }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[s44c] done: $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
