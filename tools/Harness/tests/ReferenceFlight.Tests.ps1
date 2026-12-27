# reference-flight.ps1 の offline test。driver は実行せず、関数だけを AST から取り出す。
# Unity・DebugStudio・Player は起動しない（process の一覧・時計・待ちは差し替え、保存の file は temp に作る）。
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$driver = Join-Path $PSScriptRoot '../reference-flight.ps1'
$errors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($driver, [ref]$null, [ref]$errors)
if ($errors.Count) { throw ($errors -join "`n") }
foreach ($name in 'Get-FlightPlan', 'Get-FlightEnvironment', 'Invoke-WithFlightEnvironment', 'Get-UnityProcessSnapshot', 'Get-OtherUnityProcess', 'Read-FlightRows', 'Wait-FlightEnd', 'Get-PlayerFacts') {
    $definition = $ast.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq $name }, $true)
    . ([scriptblock]::Create($definition.Extent.Text))
}
$laps = 2
$widthDefine = 'OSM_SCENE_LOAD_WIDTH_MEASUREMENT'
$temp = Join-Path ([IO.Path]::GetTempPath()) ('osm-reference-flight-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($temp)

function Assert([bool]$condition, [string]$message) { if (!$condition) { throw $message } }
function Assert-Rejected([string]$expected, [scriptblock]$action) {
    $message = ''
    try { [void](& $action) } catch { $message = $_.Exception.Message }
    Assert ($message -clike $expected) "expected rejection '$expected', actual '$message'"
}
function Run([string]$name, [scriptblock]$body) { & $body; Write-Host "PASS $name" }
function Get-PlanText([string]$group) { return @(Get-FlightPlan $group | ForEach-Object { "$($_.name):$($_.level):$($_.width):$($_.pair)" }) -join ' ' }

function New-Row([string]$message, [string]$session = 's1', [string]$category = 'SampleGame.InGame.Player.ReferenceFlightDriver') {
    return (ConvertTo-Json -Compress ([ordered]@{ category = $category; message = $message; sessionId = $session })) + "`n"
}
$start = '[ReferenceFlight] event=start route=rf-1 laps=2 level=Summary profiler=True observationUs=1 frame=1'
$phase = '[ReferenceFlight] event=phase route=rf-1 lap=1 phase=fill observationUs=2 frame=2 x=125.00 y=28.00 z=1125.00'
$complete = '[ReferenceFlight] event=complete route=rf-1 laps=2 observationUs=9 frame=9'
$failure = '[ReferenceFlight] event=failure route=rf-1 lap=1 phase=cross observationUs=5 frame=5 reason=rig was destroyed'

# Writes は待ちの 1 回ごとに 1 つずつ書く。file を作る前の内容（Before）は、前の run の行として読まれてはいけない。
function Invoke-Wait([string[]]$Writes, [string]$Before = '', [scriptblock]$OtherUnity = { }, [scriptblock]$Alive = { $true }, [string]$NextFile = 'b.ndjson') {
    $directory = Join-Path $temp ([guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($directory)
    $offsets = @{}
    if ($Before) { [IO.File]::WriteAllText((Join-Path $directory 'a.ndjson'), $Before); $offsets['a.ndjson'] = (Get-Item (Join-Path $directory 'a.ndjson')).Length }
    $script:step = 0
    $script:clock = [DateTime]'2026-01-01'
    $file = Join-Path $directory $(if ($Before) { 'a.ndjson' } else { $NextFile })
    $run = [pscustomobject]@{ level = 'Summary' }
    return Wait-FlightEnd $directory $offsets $run $script:clock.AddSeconds(60) -OtherUnity $OtherUnity -Alive $Alive -Now { $script:clock } -Pause {
        if ($script:step -lt $Writes.Count) { [IO.File]::AppendAllText($file, $Writes[$script:step]) }
        $script:step++
        $script:clock = $script:clock.AddSeconds(5)
    }
}

try {
    Run 'plan: the order of every group' {
        Assert ((Get-PlanText 'E') -ceq 'E-S1:Summary:: E-S2:Summary:: E-V:Verbose::') (Get-PlanText 'E')
        Assert ((Get-PlanText 'P') -ceq 'P-W:Summary:: P-1:Summary:: P-2:Summary:: P-3:Summary:: P-4:Summary:: P-5:Summary:: P-6:Summary:: P-V:Verbose::') (Get-PlanText 'P')
        Assert ((Get-PlanText 'WE') -ceq 'WE-1:Summary:1: WE-2:Summary:2: WE-V:Verbose:2:') (Get-PlanText 'WE')
        Assert ((Get-PlanText 'WP') -ceq ('WP-W:Summary:1: WP-1:Summary:1:1 WP-2:Summary:2:1 WP-3:Summary:2:2 WP-4:Summary:1:2 ' +
            'WP-5:Summary:1:3 WP-6:Summary:2:3 WP-7:Summary:2:4 WP-8:Summary:1:4 WP-V:Verbose:2:')) (Get-PlanText 'WP')
        Assert (@(Get-FlightPlan 'WP' | Where-Object warmUp).Count -eq 1 -and @(Get-FlightPlan 'WP' | Where-Object place -CNE 'Player').Count -eq 0) 'WP warm-up or place'
        $k = @(Get-FlightPlan 'K' | ForEach-Object { "$($_.name):$($_.level):$($_.side):$($_.pair):$($_.warmUp)" }) -join ' '
        Assert ($k -ceq ('K2-1:Summary:current::False K2-2:Summary:candidate::False K3-W:Summary:current::True K3-1:Summary:current::False K3-2:Summary:current::False ' +
            'K3-3:Summary:current::False K3-4:Summary:current::False K4-W:Summary:current::True K4-1:Summary:current:1:False K4-2:Summary:candidate:1:False ' +
            'K4-3:Summary:candidate:2:False K4-4:Summary:current:2:False K4-5:Summary:current:3:False K4-6:Summary:candidate:3:False K4-7:Summary:candidate:4:False ' +
            'K4-8:Summary:current:4:False K4-V1:Verbose:current::False K4-V2:Verbose:candidate::False')) $k
        Assert (@(Get-FlightPlan 'E' | Where-Object { $_.place -cne 'Editor' -or $_.warmUp }).Count -eq 0) 'E place'
    }
    Run 'environment: the side is set per run and leftovers are cleared' {
        foreach ($run in Get-FlightPlan 'K') {
            $values = Get-FlightEnvironment $run
            Assert ($values['OSM_SPIKE_NO_LIFETIME_SPANS'] -ceq '1') "$($run.name) keeps the lifetime spans"
            Assert ($values.Contains('OSM_SPIKE_KERNEL') -eq ($run.side -ceq 'candidate')) "$($run.name) side"
        }
        foreach ($run in Get-FlightPlan 'P') { Assert (@((Get-FlightEnvironment $run).Keys -like 'OSM_*').Count -eq 0) "$($run.name) sets a side" }
        $env:OSM_SPIKE_KERNEL = 'default'; $env:OSM_SPIKE_KERNEL_RECORD = 'x'
        try {
            $seen = Invoke-WithFlightEnvironment (Get-FlightEnvironment (@(Get-FlightPlan 'K')[0])) { @(Get-ChildItem env: | Where-Object { $_.Name -like 'OSM_*' } | ForEach-Object { "$($_.Name)=$($_.Value)" }) }
            Assert (($seen -join ' ') -ceq 'OSM_SPIKE_NO_LIFETIME_SPANS=1') "leftovers: $seen"
            Assert ($env:OSM_SPIKE_KERNEL -ceq 'default' -and $env:OSM_SPIKE_KERNEL_RECORD -ceq 'x') 'the caller environment was not restored'
        } finally { Remove-Item env:OSM_SPIKE_KERNEL, env:OSM_SPIKE_KERNEL_RECORD -ErrorAction SilentlyContinue }
    }
    Run 'environment: the width is set only for width runs' {
        $width = 'SAMPLEGAME_MEASUREMENT__CONTENTSCENELOADWIDTH'
        foreach ($group in 'E', 'P') { foreach ($run in Get-FlightPlan $group) { Assert (!(Get-FlightEnvironment $run).Contains($width)) "$($run.name) sets a width" } }
        foreach ($group in 'WE', 'WP') { foreach ($run in Get-FlightPlan $group) { Assert ((Get-FlightEnvironment $run)[$width] -ceq [string]$run.width) "$($run.name) width" } }
    }
    Run 'environment: other SAMPLEGAME_ values are hidden and restored' {
        $env:SAMPLEGAME_REFERENCE_TEST = 'mine'; $env:SAMPLEGAME_TELEMETRY__LEVEL = 'Off'
        try {
            $seen = Invoke-WithFlightEnvironment (Get-FlightEnvironment (@(Get-FlightPlan 'E')[2])) { @(Get-ChildItem env: | Where-Object { $_.Name -like 'SAMPLEGAME_*' } | ForEach-Object { "$($_.Name)=$($_.Value)" }) }
            Assert ($seen.Count -eq 5 -and $seen -ccontains 'SAMPLEGAME_TELEMETRY__LEVEL=Verbose' -and $seen -ccontains 'SAMPLEGAME_REFERENCEFLIGHT__LAPS=2') ($seen -join ' ')
            Assert-Rejected 'stop' { Invoke-WithFlightEnvironment (Get-FlightEnvironment (@(Get-FlightPlan 'WE')[1])) { throw 'stop' } }
            Assert ($env:SAMPLEGAME_REFERENCE_TEST -ceq 'mine' -and $env:SAMPLEGAME_TELEMETRY__LEVEL -ceq 'Off') 'values were not restored'
            Assert (!(Test-Path env:SAMPLEGAME_MEASUREMENT__CONTENTSCENELOADWIDTH) -and !(Test-Path env:SAMPLEGAME_REFERENCEFLIGHT__LAPS)) 'values were left behind'
        } finally { Remove-Item env:SAMPLEGAME_REFERENCE_TEST, env:SAMPLEGAME_TELEMETRY__LEVEL }
    }
    Run 'other Unity: own Editor and its workers are not others' {
        $unity = 'D:\UnityEditor\6000.6.9f1\Editor\Unity.exe'
        $rows = @(
            [pscustomobject]@{ ProcessId = 12; ParentProcessId = 11; ExecutablePath = $unity }
            [pscustomobject]@{ ProcessId = 11; ParentProcessId = 10; ExecutablePath = $unity }
            [pscustomobject]@{ ProcessId = 10; ParentProcessId = 1; ExecutablePath = $unity }
            [pscustomobject]@{ ProcessId = 20; ParentProcessId = 1; ExecutablePath = 'C:\Tools\unity-cli\unity.exe' })
        Assert (@(Get-OtherUnityProcess $rows 10).Count -eq 0) 'own processes were counted'
        Assert (@(Get-OtherUnityProcess $rows 0).Count -eq 3) 'Editors were missed'
        $rows += [pscustomobject]@{ ProcessId = 30; ParentProcessId = 1; ExecutablePath = $null }
        Assert ((@(Get-OtherUnityProcess $rows 10).ProcessId -join ',') -ceq '30') 'an unreadable path was accepted'
        Assert (@(Get-OtherUnityProcess @() 0).Count -eq 0) 'empty list'
    }
    Run 'other Unity: no Unity.exe at all, through the real snapshot' {
        # 一覧の関数を通すと、空の戻り値は @() ではなく $null で届く。@() を直接渡す上の確認では、この形を通らない。
        # driver の 2 つの呼び出し（起動の前と、飛行の終わりを待つ間）と同じ式を使う。
        $script:unityRows = @()
        function Get-CimInstance($ClassName, $Filter) { return $script:unityRows }
        $ownUnity = 0
        $during = { Get-OtherUnityProcess (Get-UnityProcessSnapshot) $ownUnity }
        Assert (@(Get-OtherUnityProcess (Get-UnityProcessSnapshot) 0).Count -eq 0) 'before the start'
        $result = Invoke-Wait @((New-Row $start), (New-Row $phase), (New-Row $complete)) -OtherUnity $during
        Assert ($result.complete -ceq $complete) 'during a Player flight'
        $script:unityRows = @([pscustomobject]@{ ProcessId = 40; ParentProcessId = 1; ExecutablePath = 'D:\UnityEditor\6000.6.9f1\Editor\Unity.exe' })
        Assert ((@(Get-OtherUnityProcess (Get-UnityProcessSnapshot) 0).ProcessId -join ',') -ceq '40') 'one Editor was missed before the start'
        Assert-Rejected 'Another Unity process appeared*40*' { Invoke-Wait @((New-Row $start), (New-Row $complete)) -OtherUnity $during }
    }
    Run 'wait: completion after the start, ignoring earlier and foreign rows' {
        $result = Invoke-Wait @((New-Row $start), (New-Row $phase), (New-Row $complete)) -Before (New-Row $failure 's0')
        Assert ($result.sessionId -ceq 's1' -and $result.route -ceq 'rf-1' -and $result.complete -ceq $complete) 'result'
        $result = Invoke-Wait @((New-Row $complete 's9' 'Other.Category'), ((New-Row $start) + (New-Row $complete)))
        Assert ($result.start -ceq $start) 'rows in one write'
    }
    Run 'wait: a row split between writes is read once whole' {
        $row = New-Row $complete
        $result = Invoke-Wait @((New-Row $start), $row.Substring(0, 40), $row.Substring(40))
        Assert ($result.complete -ceq $complete) 'split row'
    }
    Run 'wait: the application may exit right after the completion row' {
        $script:saved = $false
        $result = Invoke-Wait @(((New-Row $start) + (New-Row $complete))) -Alive { $script:step -eq 0 }
        Assert ($result.complete -ceq $complete) 'completion was lost'
    }
    Run 'wait: interruptions stop the run' {
        Assert-Rejected 'The flight failed:*rig was destroyed*' { Invoke-Wait @((New-Row $start), (New-Row $failure), (New-Row $complete)) }
        Assert-Rejected 'The flight failed before its start*' { Invoke-Wait @((New-Row $failure)) }
        Assert-Rejected 'The first saved flight row is not the start*' { Invoke-Wait @((New-Row $phase)) }
        Assert-Rejected 'Rows of another session*' { Invoke-Wait @((New-Row $start), (New-Row $complete 's2')) }
        Assert-Rejected 'Rows of another session*' { Invoke-Wait @((New-Row $start), (New-Row $start)) }
        Assert-Rejected 'The application exited*' { Invoke-Wait @((New-Row $start)) -Alive { $script:step -lt 2 } }
        Assert-Rejected 'The completion row was not saved*' { Invoke-Wait @((New-Row $start), (New-Row $phase)) }
        Assert-Rejected 'The completion row was not saved*' { Invoke-Wait @() }
    }
    Run 'wait: another Unity process stops the run even when the completion is already saved' {
        Assert-Rejected 'Another Unity process appeared*77*' {
            Invoke-Wait @(((New-Row $start) + (New-Row $complete))) -OtherUnity { if ($script:step -ge 1) { [pscustomobject]@{ ProcessId = 77 } } }
        }
    }
    Run 'wait: other starting conditions stop the run' {
        foreach ($other in $start.Replace('laps=2', 'laps=1'), $start.Replace('level=Summary', 'level=Verbose'), $start.Replace('profiler=True', 'profiler=False')) {
            Assert-Rejected 'The flight started under other conditions*' { Invoke-Wait @((New-Row $other), (New-Row $complete)) }
        }
    }
    Run 'player: the kind is read from the receipt' {
        [void][IO.Directory]::CreateDirectory((Join-Path $temp 'SampleGame_Data/StreamingAssets'))
        [IO.File]::WriteAllText((Join-Path $temp 'SampleGame_Data/StreamingAssets/bs4-runtime.json'), '{"content":{"contentSet":"spring-full","buildIdentity":"rev-1"}}')
        $receipt = Join-Path $temp 'build-receipt.json'
        [IO.File]::WriteAllText($receipt, '{"backend":"IL2CPP","transportManifestSha256":"ab","extraScriptingDefines":[]}')
        $facts = Get-PlayerFacts $temp $false
        Assert ($facts.content.set -ceq 'spring-full' -and $facts.content.revision -ceq 'rev-1' -and $facts.content.digest -ceq 'ab') 'content facts'
        Assert-Rejected 'The Player is not the kind*' { Get-PlayerFacts $temp $true }
        [IO.File]::WriteAllText($receipt, '{"backend":"IL2CPP","transportManifestSha256":"ab","extraScriptingDefines":["OSM_SCENE_LOAD_WIDTH_MEASUREMENT"]}')
        Assert ((Get-PlayerFacts $temp $true).backend -ceq 'IL2CPP') 'measurement player'
        Assert-Rejected 'The Player is not the kind*' { Get-PlayerFacts $temp $false }
        [IO.File]::WriteAllText($receipt, '{"backend":"IL2CPP","transportManifestSha256":"ab"}')
        Assert-Rejected 'The receipt has no extraScriptingDefines*' { Get-PlayerFacts $temp $false }
    }
    Run 'module: both drivers share one Scenario module and the listener wait sees the caller' {
        Import-Module (Join-Path $PSScriptRoot '../Scenario.psm1')
        Import-Module (Join-Path $PSScriptRoot '../DebugStudioCapture.psm1')
        $scenario = Get-Module Scenario
        $nested = & (Get-Module DebugStudioCapture) { (Get-Command Invoke-ScenarioCommand).Module }
        Assert ([object]::ReferenceEquals($scenario, $nested)) 'DebugStudioCapture uses another Scenario module instance'
        $caller = [pscustomobject]@{ HasExited = $true }
        $context = [pscustomobject]@{ State = $null; Attempt = $null }
        # 保存は record の無い context では失敗する。呼び出し側の変数を読めていれば、待たずにその失敗まで進む。
        $message = ''
        try { Wait-StatsListeners $context 1 -Snapshot { '' } -HelperAlive { !$caller.HasExited } -Pause { throw 'waited' } } catch { $message = $_.Exception.Message }
        Assert ($message -and $message -cne 'waited') "listener wait: $message"
    }
    Write-Host 'all passed'
} finally { [IO.Directory]::Delete($temp, $true) }
