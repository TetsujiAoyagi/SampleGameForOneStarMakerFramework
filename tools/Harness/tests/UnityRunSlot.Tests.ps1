param([string]$ResultPath = '', [string]$Filter = '')
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$slotModulePath = Join-Path $repo 'tools/Harness/UnityRunSlot.psm1'
Import-Module (Join-Path $repo 'tools/Harness/WatchUnityRun.psm1') -Force
Import-Module (Join-Path $repo 'tools/Harness/UnityRunSlotPolicy.psm1') -Force
Import-Module $slotModulePath -Force
$slotModule = Get-Module UnityRunSlot

# PC 全体の順番待ちの offline test。実 Unity を起動せず、実の置き場（UserProfile の下）にも触れない。
# OS の file lock の振る舞いは、test の一時 directory の置き場と子の pwsh で確かめる。待ちは名前付きの event と
# process の終了の signal だけで行い、時間で待たない（上限の WaitOne(ms) は失敗の判定で、進める手段ではない）。
# 判断の規則（数え方・順番・許可）は、偽の時計と偽の process の照会で in-process の待ち手を 1 poll ずつ進めて確かめる。
$failed = [Collections.Generic.List[string]]::new()
$executed = 0
$registered = [Collections.Generic.List[string]]::new()
$selected = [Collections.Generic.List[string]]::new()
$executedNames = [Collections.Generic.List[string]]::new()
# module は待ちの行を [Console]::Out へ書く。test の結果の行は元の出力へ書き、待ちの行は test ごとに読む。
$script:stdout = [Console]::Out
$script:sink = [IO.StringWriter]::new()
function Assert($condition, [string]$message) { if (-not $condition) { throw $message } }
function Run([string]$name, [scriptblock]$body) {
    $script:registered.Add($name)
    if ($Filter -and $name -notlike "*$Filter*") { return }
    $script:selected.Add($name)
    $script:executed++
    $script:executedNames.Add($name)
    $script:sink = [IO.StringWriter]::new()
    [Console]::SetOut($script:sink)
    try { & $body; $script:stdout.WriteLine("PASS $name") }
    catch { $script:failed.Add("$name : $($_.Exception.Message)"); [Console]::Error.WriteLine("FAIL $name : $($_.Exception.Message) $($_.ScriptStackTrace)") }
    finally { [Console]::SetOut($script:stdout); Stop-ChildProcesses }
}
function Get-SlotLines { @([regex]::Matches($script:sink.ToString(), '(?m)^UNITY_RUN_SLOT (\{.*\})\r?$') | ForEach-Object { $_.Groups[1].Value | ConvertFrom-Json }) }

$root = Join-Path ([IO.Path]::GetTempPath()) ("osm-run-slot-test-" + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root)
$marker = [IO.Path]::GetFileName($root)
$script:caseIndex = 0
function New-SlotRoot { $script:caseIndex++; return Join-Path $root "case$($script:caseIndex)\slots" }
function Set-Config([string]$SlotRoot, [string]$Text) {
    [void][IO.Directory]::CreateDirectory($SlotRoot)
    $path = Join-Path $SlotRoot 'config.json'
    if ($null -eq $Text) { if ([IO.File]::Exists($path)) { [IO.File]::Delete($path) } } else { [IO.File]::WriteAllText($path, $Text) }
}

# 偽の時計。Sleep のたびに OnSleep（無ければ ms だけ進める）を呼ぶ。MaxSleeps を超えたら失敗にする（待ち続ける誤りで test を止めない）。
function New-FakeClock([DateTimeOffset]$Start = [DateTimeOffset]::Parse('2026-01-01T00:00:00Z'), [scriptblock]$OnSleep = $null, [int]$MaxSleeps = 50) {
    $c = [pscustomobject]@{ Value=$Start; Sleeps=0; OnSleep=$OnSleep; MaxSleeps=$MaxSleeps }
    $c | Add-Member -MemberType ScriptMethod -Name Now -Value { return $this.Value }
    $c | Add-Member -MemberType ScriptMethod -Name Sleep -Value {
        param([int]$Milliseconds)
        $this.Sleeps++
        if ($this.Sleeps -gt $this.MaxSleeps) { throw "待ちが $($this.MaxSleeps) 回の poll で終わらない" }
        if ($null -ne $this.OnSleep) { & $this.OnSleep $this $Milliseconds } else { $this.Value = $this.Value.AddMilliseconds($Milliseconds) }
    }
    $c | Add-Member -MemberType ScriptMethod -Name Advance -Value { param([TimeSpan]$By) $this.Value = $this.Value.Add($By) }
    return $c
}
# 1 回目の poll で許可が出なければ失敗にする時計（すぐ取れるはずの場面）。
function New-NoWaitClock { New-FakeClock -OnSleep { param($c, $ms) throw '許可を待った（すぐ取れるはず）' } }

$script:defaultIdentity = @{ checkoutRoot='C:\fixture\checkout'; filter='Fixture.Suite'; platform='EditMode'; withGraphics=$false; ancestors=@() }
function New-Identity([hashtable]$Overrides = @{}) {
    $id = @{}; foreach ($k in $script:defaultIdentity.Keys) { $id[$k] = $script:defaultIdentity[$k] }
    foreach ($k in $Overrides.Keys) { $id[$k] = $Overrides[$k] }
    return $id
}
function Enter-Slot([string]$SlotRoot, $Clock, [scriptblock]$Query = { @() }, [hashtable]$Identity = @{}, [string]$RecordPath = $null) {
    Enter-UnityRunSlot -RecordPath $RecordPath -Identity (New-Identity $Identity) -Root $SlotRoot -Clock $Clock -QueryProcesses $Query -PollMilliseconds 1000
}
# module の中の待ち手を直接使う（複数の待ち手を 1 poll ずつ好きな順で進めるため）。
function New-Waiter([string]$SlotRoot, $Clock, [scriptblock]$Query = { @() }, [hashtable]$Identity = @{}, [string]$RecordPath = $null) {
    $id = New-Identity $Identity
    & $slotModule { param($r, $i, $root, $c, $q) New-UnityRunSlotWaiter -RecordPath $r -Identity $i -Root $root -Clock $c -QueryProcesses $q -WriteRecord ${function:Write-UnityRunSlotRecordFile} -PollMilliseconds 1000 } $RecordPath $id $SlotRoot $Clock $Query
}
function Step-Waiter($Waiter) { & $slotModule { param($w) Step-UnityRunSlotWaiter $w } $Waiter }
function Step-UntilPermitted($Waiter) { for ($i = 0; $i -lt 5; $i++) { if ((Step-Waiter $Waiter) -ceq 'permitted') { return }; }; throw "permitted にならない: $($Waiter.State)" }
function Get-FileState([string]$Path) { & $slotModule { param($p) Get-UnityRunSlotFileState $p } $Path }
function Read-SlotFile([string]$SlotRoot, [int]$Index) {
    $text = & $slotModule { param($p) Read-UnityRunSlotShared $p } (Join-Path $SlotRoot "slot-$Index.lock")
    if (-not $text) { return $null }
    return $text | ConvertFrom-Json
}
function Get-HeldSlots([string]$SlotRoot) { @([IO.Directory]::GetFiles($SlotRoot, 'slot-*.lock') | Where-Object { (Get-FileState $_) -ceq 'held' }) }

# 偽の Unity.exe の照会の値（CIM の Win32_Process と同じ欄）。
function New-UnityRecord([int]$Id, [string[]]$Argv, [int]$Parent = 1, [AllowNull()] $Created = ([DateTime]::UtcNow.AddHours(-1))) {
    [pscustomobject]@{ ProcessId=$Id; ParentProcessId=$Parent; CreationDate=$Created; CommandLine=('"C:\Unity Install\Unity.exe" ' + (Join-WindowsArguments $Argv)) }
}
function New-BatchUnity([int]$Id, [string]$TestResults = (Join-Path $root 'missing\results.xml'), [int]$Parent = 1, $Created = ([DateTime]::UtcNow.AddHours(-1))) {
    New-UnityRecord $Id @('-batchmode', '-nographics', '-projectPath', "C:\p$Id\unity", '-runTests', '-testResults', $TestResults) $Parent $Created
}

# --- 子の pwsh（OS の file lock を process をまたいで確かめる） -------------------------------------
# 子は実の module で順番待ちに入り、許可を得たら結果の file を書いて entered を立て、release を待って返す。
# 子の poll の待ち（Sleep）は polled を立ててから tick を待つ（test が tick を立てるまで次の poll をしない）。
$childScript = Join-Path $root 'slot child.ps1'
[IO.File]::WriteAllText($childScript, @'
param([string]$ModulePath, [string]$SlotRoot, [string]$Prefix, [string]$ResultPath, [string]$RecordPath, [switch]$Grandchild)
$ErrorActionPreference = 'Stop'
Import-Module $ModulePath
function Get-Event([string]$name) { [Threading.EventWaitHandle]::new($false, [Threading.EventResetMode]::ManualReset, "Local\$Prefix-$name") }
$polled = Get-Event 'polled'; $tick = Get-Event 'tick'; $entered = Get-Event 'entered'; $release = Get-Event 'release'
$clock = [pscustomobject]@{ Polled=$polled; Tick=$tick }
$clock | Add-Member -MemberType ScriptMethod -Name Now -Value { [DateTimeOffset]::UtcNow }
$clock | Add-Member -MemberType ScriptMethod -Name Sleep -Value { param([int]$ms) [void]$this.Polled.Set(); [void]$this.Tick.WaitOne() }
$r = Enter-UnityRunSlot -RecordPath $RecordPath -Identity @{ checkoutRoot=$Prefix; filter='child'; platform='EditMode'; withGraphics=$false; ancestors=@() } -Root $SlotRoot -Clock $clock -QueryProcesses { @() } -PollMilliseconds 1
$result = [ordered]@{ outcome=$r.Outcome; pid=$PID; grandchild=$null }
if ($Grandchild -and $r.Outcome -ceq 'permitted') {
    # Unity と同じく UseShellExecute=false で起こす長生きの孫。継承可能な handle だけを受け継ぐ。
    $info = [Diagnostics.ProcessStartInfo]::new([Environment]::ProcessPath)
    $info.UseShellExecute = $false; $info.CreateNoWindow = $true
    foreach ($a in @('-NoProfile', '-Command', "[Threading.EventWaitHandle]::OpenExisting('Local\$Prefix-never').WaitOne() # $Prefix")) { $info.ArgumentList.Add($a) }
    $result.grandchild = [Diagnostics.Process]::Start($info).Id
}
[IO.File]::WriteAllText("$ResultPath.tmp", ($result | ConvertTo-Json -Compress)); [IO.File]::Move("$ResultPath.tmp", $ResultPath, $true)
[void]$entered.Set()
[void]$release.WaitOne()
Exit-UnityRunSlot -Slot $r.Slot -Reason 'child-release'
'@, [Text.UTF8Encoding]::new($false))

$script:children = [Collections.Generic.List[object]]::new()
function Start-SlotChild([string]$SlotRoot, [string]$Name, [switch]$Grandchild) {
    $prefix = "$marker-$Name"
    $events = @{}
    foreach ($n in @('polled', 'tick', 'entered', 'release', 'never')) { $events[$n] = [Threading.EventWaitHandle]::new($false, [Threading.EventResetMode]::ManualReset, "Local\$prefix-$n") }
    $result = Join-Path $root "$prefix.result.json"
    $record = Join-Path $root "$prefix.run-slot.json"
    $argv = @('-NoProfile', '-File', $childScript, '-ModulePath', $slotModulePath, '-SlotRoot', $SlotRoot, '-Prefix', $prefix, '-ResultPath', $result, '-RecordPath', $record)
    if ($Grandchild) { $argv += '-Grandchild' }
    $info = [Diagnostics.ProcessStartInfo]::new([Environment]::ProcessPath)
    $info.UseShellExecute = $false; $info.CreateNoWindow = $true
    foreach ($a in $argv) { $info.ArgumentList.Add($a) }
    $p = [Diagnostics.Process]::Start($info)
    $child = [pscustomobject]@{ Name=$Name; Process=$p; Events=$events; ResultPath=$result; RecordPath=$record }
    $script:children.Add($child)
    return $child
}
function Wait-Signal($Child, [string]$Name) {
    # 子の合図か子の終了を待つ。上限は失敗の判定（時間で進めない）。
    $exited = [Threading.ManualResetEvent]::new($false)
    $exited.SafeWaitHandle = [Microsoft.Win32.SafeHandles.SafeWaitHandle]::new($Child.Process.Handle, $false)
    $index = [Threading.WaitHandle]::WaitAny([Threading.WaitHandle[]]@($Child.Events[$Name], $exited), 60000)
    if ($index -ne 0) { throw "子 $($Child.Name) の $Name が来ない（index $index、exited=$($Child.Process.HasExited)）" }
}
function Read-ChildResult($Child) { [IO.File]::ReadAllText($Child.ResultPath) | ConvertFrom-Json }
function Stop-Child($Child) { if (-not $Child.Process.HasExited) { $Child.Process.Kill() }; [void]$Child.Process.WaitForExit(60000) }
function Stop-ChildProcesses {
    foreach ($c in $script:children) {
        try { Stop-Child $c } catch { }
        if ([IO.File]::Exists($c.ResultPath)) {
            # 孫（AC3）は test が起こさせた process なので、test が止める。
            try { $g = (Read-ChildResult $c).grandchild; if ($g) { $gp = [Diagnostics.Process]::GetProcessById([int]$g); $gp.Kill(); [void]$gp.WaitForExit(60000) } } catch { }
        }
        foreach ($e in $c.Events.Values) { $e.Dispose() }
    }
    $script:children.Clear()
}

try {
    # --- AC1: 上限 1 の slot は process をまたいで 1 つだけが持つ ----------------------------------
    Run 'slot-is-exclusive-across-processes' {
        $slots = New-SlotRoot
        $a = Start-SlotChild $slots 'a1'
        Wait-Signal $a 'entered'
        Assert ((Read-ChildResult $a).outcome -ceq 'permitted') 'first child was not permitted'
        $b = Start-SlotChild $slots 'b1'
        Wait-Signal $b 'polled'
        $held = @(Get-HeldSlots $slots)
        Assert ($held.Count -eq 1 -and (Read-SlotFile $slots 1).checkoutRoot -ceq "$marker-a1") "holders while A holds: $($held -join ',')"
        $bState = [IO.File]::ReadAllText($b.RecordPath) | ConvertFrom-Json
        Assert ($bState.state -ceq 'waiting' -and $null -eq $bState.slotIndex -and -not [IO.File]::Exists($b.ResultPath)) "B state $($bState.state)/$($bState.slotIndex)"
        [void]$a.Events.release.Set()
        Assert ($a.Process.WaitForExit(60000)) 'A did not exit after release'
        [void]$b.Events.tick.Set()
        Wait-Signal $b 'entered'
        Assert ((Read-ChildResult $b).outcome -ceq 'permitted' -and (Read-SlotFile $slots 1).checkoutRoot -ceq "$marker-b1") 'B did not take the slot after A returned it'
        [void]$b.Events.release.Set()
        Assert ($b.Process.WaitForExit(60000) -and @(Get-HeldSlots $slots).Count -eq 0) 'slot still held after both returned'
    }

    # --- AC2: kill された持ち主・待ち手は順番を塞がない --------------------------------------------
    Run 'killed-holder-frees-slot' {
        $slots = New-SlotRoot
        $a = Start-SlotChild $slots 'a2'
        Wait-Signal $a 'entered'
        Stop-Child $a
        $record = Join-Path $root 'killed-holder.run-slot.json'
        $r = Enter-Slot $slots (New-NoWaitClock) -RecordPath $record
        Assert ($r.Outcome -ceq 'permitted') "after kill: $($r.Outcome) $($r.Failure -join ' ')"
        $state = [IO.File]::ReadAllText($record) | ConvertFrom-Json
        Assert (@($state.waitingFor.holders).Count -eq 0) "dead holder shown as a target: $($state.waitingFor.holders | ConvertTo-Json -Compress)"
        Exit-UnityRunSlot -Slot $r.Slot -Reason 'test'
    }

    Run 'killed-waiter-ticket-is-skipped' {
        $slots = New-SlotRoot
        $holder = Enter-Slot $slots (New-NoWaitClock)
        Assert ($holder.Outcome -ceq 'permitted') 'holder'
        $a = Start-SlotChild $slots 'a3'
        Wait-Signal $a 'polled'
        $tickets = @([IO.Directory]::GetFiles((Join-Path $slots 'queue')))
        Assert ($tickets.Count -eq 1) "the waiting child has no ticket: $($tickets.Count)"
        Stop-Child $a
        Exit-UnityRunSlot -Slot $holder.Slot -Reason 'test'
        $r = Enter-Slot $slots (New-NoWaitClock)
        Assert ($r.Outcome -ceq 'permitted') "the dead ticket blocked the queue: $($r.Outcome)"
        Assert (-not [IO.File]::Exists($tickets[0])) 'the dead ticket was not removed'
        Exit-UnityRunSlot -Slot $r.Slot -Reason 'test'
    }

    # --- AC3: slot の handle は子孫へ継承されない --------------------------------------------------
    Run 'slot-handle-is-not-inherited' {
        $slots = New-SlotRoot
        $a = Start-SlotChild $slots 'a4' -Grandchild
        Wait-Signal $a 'entered'
        $grandchild = [Diagnostics.Process]::GetProcessById([int](Read-ChildResult $a).grandchild)
        Stop-Child $a
        Assert (-not $grandchild.HasExited) 'grandchild ended with its parent'
        $r = Enter-Slot $slots (New-NoWaitClock)
        Assert ($r.Outcome -ceq 'permitted') "a living grandchild kept the slot: $($r.Outcome)"
        Assert (-not $grandchild.HasExited) 'grandchild was not alive while the slot was taken'
        Exit-UnityRunSlot -Slot $r.Slot -Reason 'test'
    }

    # --- AC4: slot を持ったまま、lock を持たない Unity を待つ ----------------------------------------
    Run 'waits-for-lockless-batch-unity' {
        $slots = New-SlotRoot
        $script:procs = [Collections.Generic.List[object]]::new()
        $script:procs.Add((New-BatchUnity 4001))
        $script:heldWhileWaiting = $null
        $clock = New-FakeClock -OnSleep { param($c, $ms)
            $record = Read-SlotFile $script:currentSlots 1
            $script:heldWhileWaiting = ($null -ne $record -and $null -eq $record.launchPermittedAt -and @(Get-HeldSlots $script:currentSlots).Count -eq 1)
            $script:procs.Clear(); $c.Advance([TimeSpan]::FromSeconds(2)) }
        $script:currentSlots = $slots
        $r = Enter-Slot $slots $clock { @($script:procs) }
        Assert ($r.Outcome -ceq 'permitted' -and $clock.Sleeps -eq 1) "outcome $($r.Outcome) sleeps $($clock.Sleeps)"
        Assert ($script:heldWhileWaiting -eq $true) 'the slot was not held (without permission) while the Unity was alive'
        Exit-UnityRunSlot -Slot $r.Slot -Reason 'test'
    }

    Run 'waits-for-orphaned-unity' {
        # runner が kill された run の Unity。死んだ持ち主の slot の記録は残るが、持ち主の子とは読まない。
        $slots = New-SlotRoot
        $a = Start-SlotChild $slots 'a5'
        Wait-Signal $a 'entered'
        $runnerPid = (Read-ChildResult $a).pid
        Stop-Child $a
        $script:procs = [Collections.Generic.List[object]]::new()
        $script:procs.Add((New-BatchUnity 4002 -Parent $runnerPid -Created ([DateTime]::UtcNow)))
        $clock = New-FakeClock -OnSleep { param($c, $ms) $script:procs.Clear(); $c.Advance([TimeSpan]::FromSeconds(2)) }
        $r = Enter-Slot $slots $clock { @($script:procs) }
        Assert ($r.Outcome -ceq 'permitted' -and $clock.Sleeps -eq 1) "orphaned Unity was not waited for: $($r.Outcome) sleeps $($clock.Sleeps)"
        $lines = @(Get-SlotLines | Where-Object { $_.event -ceq 'waiting' })
        Assert ($lines.Count -eq 1 -and @($lines[0].waitingFor.locklessUnity)[0].pid -eq 4002 -and @($lines[0].waitingFor.holders).Count -eq 0) 'orphan not shown as a lockless Unity'
        Exit-UnityRunSlot -Slot $r.Slot -Reason 'test'
    }

    Run 'wait-limit-covers-post-acquire-wait' {
        $slots = New-SlotRoot
        $clock = New-FakeClock -OnSleep { param($c, $ms) $c.Advance([TimeSpan]::FromMinutes(30)) }
        $r = Enter-Slot $slots $clock { @(New-BatchUnity 4003) }
        Assert ($r.Outcome -ceq 'timeout' -and $null -eq $r.Slot) "outcome $($r.Outcome)"
        Assert ($r.Failure[0] -ceq 'run-slot-timeout' -and $r.Failure[1].Contains('PID 4003') -and $r.Failure[1].Contains('240')) "failure $($r.Failure -join ' / ')"
        $events = @(Get-SlotLines | ForEach-Object { $_.event })
        Assert ($events -contains 'slot-acquired' -and $events -notcontains 'launch-permitted' -and $events[-1] -ceq 'run-slot-timeout') "events $($events -join ',')"
        Assert ($clock.Sleeps -eq 8 -and @(Get-HeldSlots $slots).Count -eq 0) "sleeps $($clock.Sleeps) or slot kept after the timeout"
        Assert (@([IO.Directory]::GetFiles((Join-Path $slots 'queue'))).Count -eq 0) 'ticket kept after the timeout'
    }

    # E3 の修正の確認（外部実装レビュー 1 巡目の P2）: 期限は許可の前に、照会の後の時刻で確かめる。
    # 期限を過ぎた poll で待つ相手が消える時と、照会の間に期限をまたぐ時の両方で、許可を出さずに上限で終わる。
    Run 'expired-poll-does-not-permit' {
        $limit = [TimeSpan]::FromMinutes((Get-UnityRunSlotLimits).WaitLimitMinutes)
        foreach ($case in @(
                @{ name='target gone on the poll past the limit'; sleep=$limit; duringQuery=[TimeSpan]::Zero },
                @{ name='limit crossed during the query'; sleep=$limit.Subtract([TimeSpan]::FromSeconds(1)); duringQuery=[TimeSpan]::FromSeconds(2) })) {
            $slots = New-SlotRoot
            $script:sink.GetStringBuilder().Clear() | Out-Null
            $script:expiryCase = $case; $script:expiryQueries = 0
            $clock = New-FakeClock -OnSleep { param($c, $ms) $c.Advance($script:expiryCase.sleep) } -MaxSleeps 1
            $script:expiryClock = $clock
            # 1 回目の照会は lock を持たない Unity を返し、2 回目は（照会の間に時計を進めてから）何も返さない。
            $r = Enter-Slot $slots $clock {
                $script:expiryQueries++
                if ($script:expiryQueries -eq 1) { return @(New-BatchUnity 7001) }
                $script:expiryClock.Advance($script:expiryCase.duringQuery); @() }
            if ($null -ne $r.Slot) { Exit-UnityRunSlot -Slot $r.Slot -Reason 'test' }
            Assert ($r.Outcome -ceq 'timeout' -and $null -eq $r.Slot -and $r.Failure[0] -ceq 'run-slot-timeout') "$($case.name): outcome $($r.Outcome)"
            $events = @(Get-SlotLines | ForEach-Object { $_.event })
            Assert ($events -notcontains 'launch-permitted' -and $events[-1] -ceq 'run-slot-timeout') "$($case.name): events $($events -join ',')"
            Assert (@(Get-HeldSlots $slots).Count -eq 0 -and @([IO.Directory]::GetFiles((Join-Path $slots 'queue'))).Count -eq 0) "$($case.name): slot or ticket kept after the timeout"
        }
    }

    # --- AC5: Unity の process の分類 ------------------------------------------------------------
    Run 'classifies-unity-processes' {
        $now = [DateTime]::Parse('2026-01-01T12:00:00Z').ToUniversalTime()
        $created = $now.AddMinutes(-30)
        $holders = @([pscustomobject]@{ runnerPid=500; runnerCreatedAt=$now.AddHours(-1).ToString('o') })
        function Classify($record, $xml = $null) { Get-UnityProcessClass -Process $record -Arguments (Get-UnityProcessArguments $record.CommandLine) -Xml $xml -Holders $holders -NowUtc $now }
        $complete = "<test-run result='Passed'><test-case/></test-run>`r`n"
        $xmlPath = 'C:\out dir\run 1\results.xml'
        $batch = New-UnityRecord 1 @('-batchmode', '-projectPath', 'C:\p\unity', '-runTests', '-testResults', $xmlPath) 9 $created
        $cases = @(
            @{ name='window Editor'; record=(New-UnityRecord 2 @('-projectPath', 'C:\p\unity') 9 $created); expected='editor' },
            # 2026-12-20 の動作確認で読んだ import worker の引数の全体（log の COMMAND LINE ARGUMENTS）。`-name` が 2 回ある。
            @{ name='observed import worker'; record=[pscustomobject]@{ ProcessId=3; ParentProcessId=1; CreationDate=$created
                CommandLine='"D:\UnityEditor\6000.6.9f1\Editor\Unity.exe" "-adb2" "-batchMode" "-noUpm" "-name" "AssetImportWorkerHW0" "-projectPath" "D:/repositories/unity/x/unity" "-logFile" "Logs/AssetImportWorkerHW0.log" "-srvPort" "64708" "-parentPid" "1" "-analyticsCloudUserId" "anonymous" "-analyticsLocalProjectId" "2503a129743faee4ca27c4ea1c173357" "-editorAnalyticsEnabled" "0" "-cbmEditorLicense" "0000" "-cbmMachineId" "AAAA=" "-noDiagnosticSwitchPersistentStore" "-job-worker-count" "7" "-background-job-worker-count" "8" "-asset-garbage-collectors" "1" "-nographics" "-name" "AssetImport"' }; expected='import-worker' },
            @{ name='-batchMode capital runTests'; record=(New-UnityRecord 4 @('-batchMode', '-runTests', '-projectPath', 'C:\p\unity') 9 $created); expected='counted' },
            @{ name='executeMethod batch'; record=(New-UnityRecord 5 @('-batchmode', '-nographics', '-quit', '-projectPath', 'C:\p\unity', '-executeMethod', 'A.B') 9 $created); expected='counted' },
            @{ name='XML complete 120 s ago'; record=$batch; xml=@{ Text=$complete; LastWriteUtc=$now.AddSeconds(-120) }; expected='past-xml-grace' },
            @{ name='XML complete 119 s ago'; record=$batch; xml=@{ Text=$complete; LastWriteUtc=$now.AddSeconds(-119) }; expected='counted' },
            @{ name='XML not complete'; record=$batch; xml=@{ Text="<test-run><test-case/>"; LastWriteUtc=$now.AddHours(-2) }; expected='counted' },
            @{ name='XML of a previous run'; record=$batch; xml=@{ Text=$complete; LastWriteUtc=$created.AddMinutes(-5) }; expected='counted' },
            @{ name='child of a live holder runner'; record=(New-UnityRecord 6 @('-batchmode', '-runTests') 500 $created); expected='holder' },
            @{ name='reused PID of a holder runner'; record=(New-UnityRecord 7 @('-batchmode', '-runTests') 500 $now.AddHours(-2)); expected='counted' },
            @{ name='unreadable command line'; record=[pscustomobject]@{ ProcessId=8; ParentProcessId=1; CreationDate=$created; CommandLine=$null }; expected='unreadable' })
        foreach ($case in $cases) {
            $xml = if ($case.ContainsKey('xml')) { [pscustomobject]$case.xml } else { $null }
            $actual = Classify $case.record $xml
            Assert ($actual -ceq $case.expected) "$($case.name): $actual (expected $($case.expected))"
        }
        $quoted = Get-UnityProcessArguments '"C:\Unity Install\Unity.exe" "-batchmode" "-projectPath" "C:\my proj\unity" "-runTests" "-testResults" "C:\out dir\run 1\results.xml"'
        Assert ($quoted.TestResults -ceq $xmlPath -and $quoted.ProjectPath -ceq 'C:\my proj\unity' -and $quoted.Mode -ceq 'runTests' -and $quoted.Batch) "quoted path $($quoted | ConvertTo-Json -Compress)"
        # I/O の側: -testResults の実 file の最終書込みの時刻で読む。
        $file = Join-Path $root 'classify xml\results.xml'
        [void][IO.Directory]::CreateDirectory((Split-Path $file))
        [IO.File]::WriteAllText($file, $complete)
        [IO.File]::SetLastWriteTimeUtc($file, [DateTime]::UtcNow.AddMinutes(-10))
        $view = & $slotModule { param($q, $n) Get-UnityRunSlotProcessView $q @() $n } { @((New-BatchUnity 9 $file -Created ([DateTime]::UtcNow.AddHours(-1))), (New-UnityRecord 10 @('-projectPath', 'C:\e\unity'))) } ([DateTime]::UtcNow)
        Assert (@($view.Lockless).Count -eq 0 -and @($view.Editors).Count -eq 1 -and $view.Editors[0].pid -eq 10) "process view $($view | ConvertTo-Json -Compress -Depth 4)"
    }

    # --- AC9: 札を取った順に slot を取る ----------------------------------------------------------
    Run 'waiters-acquire-in-ticket-order' {
        $slots = New-SlotRoot
        $clock = New-FakeClock
        $h = New-Waiter $slots $clock; Step-UntilPermitted $h
        $w = @(1..3 | ForEach-Object { $clock.Advance([TimeSpan]::FromSeconds(1)); New-Waiter $slots $clock -Identity @{ checkoutRoot="C:\w$_" } })
        foreach ($x in $w) { Assert ((Step-Waiter $x) -ceq 'waiting') 'a waiter passed the holder' }
        Exit-UnityRunSlot -Slot $h -Reason 'test'
        Assert ((Step-Waiter $w[2]) -ceq 'waiting' -and $null -eq $w[2].SlotIndex) 'third took the slot before the first'
        Assert ((Step-Waiter $w[1]) -ceq 'waiting' -and $null -eq $w[1].SlotIndex) 'second took the slot before the first'
        Assert ((Step-Waiter $w[0]) -ceq 'permitted') 'first was not permitted'
        Exit-UnityRunSlot -Slot $w[0] -Reason 'test'
        Assert ((Step-Waiter $w[2]) -ceq 'waiting' -and $null -eq $w[2].SlotIndex) 'third took the slot before the second'
        Assert ((Step-Waiter $w[1]) -ceq 'permitted') 'second was not permitted'
        Exit-UnityRunSlot -Slot $w[1] -Reason 'test'
        Assert ((Step-Waiter $w[2]) -ceq 'permitted') 'third was not permitted'
        Exit-UnityRunSlot -Slot $w[2] -Reason 'test'
    }

    # --- AC10: 待ちの表示と記録 --------------------------------------------------------------------
    Run 'reports-wait-state' {
        $slots = New-SlotRoot
        $shared = New-FakeClock
        $h = New-Waiter $slots $shared -Identity @{ checkoutRoot='C:\X'; filter='F.A'; platform='EditMode'; withGraphics=$true; runnerPid=111; runnerCreatedAt='2025-12-31T00:00:00.0000000+00:00'; ancestors=@(@{ name='claude.exe'; pid=7 }) }
        Step-UntilPermitted $h
        Update-UnityRunSlot -Slot $h -UnityPid 222
        $script:sink.GetStringBuilder().Clear() | Out-Null
        $editor = New-UnityRecord 300 @('-projectPath', 'C:\E\unity')
        $script:view = [Collections.Generic.List[object]]::new(); $script:view.Add($editor); $script:view.Add((New-BatchUnity 401))
        $script:holderUnderTest = $h
        $clock = New-FakeClock -Start $shared.Value.AddSeconds(1) -OnSleep { param($c, $ms)
            switch ($c.Sleeps) {
                1 { $c.Advance([TimeSpan]::FromMinutes(1)) }                                  # 変化なし: 行を出さない
                2 { $script:firstWaiting = @(Get-SlotLines); Exit-UnityRunSlot -Slot $script:holderUnderTest -Reason 'test'; $script:sink.GetStringBuilder().Clear() | Out-Null; $c.Advance([TimeSpan]::FromSeconds(1)) }
                3 { $script:view.RemoveAt(1); $script:view.Add((New-UnityRecord 402 @('-batchmode', '-projectPath', 'C:\p402\unity', '-executeMethod', 'Build.Run'))); $c.Advance([TimeSpan]::FromSeconds(1)) }
                4 { $c.Advance([TimeSpan]::FromMinutes(5)) }
                5 { $script:view.RemoveAt(1); $c.Advance([TimeSpan]::FromSeconds(1)) }
            } }
        $record = Join-Path $root 'reports.run-slot.json'
        # 1 回目の poll（holder を待つ）の行は、holder を返す前（2 回目の Sleep）に読む。
        $script:firstWaiting = $null
        $r = Enter-Slot $slots $clock { @($script:view) } -RecordPath $record
        Assert ($r.Outcome -ceq 'permitted') "outcome $($r.Outcome)"
        $first = @($script:firstWaiting)
        Assert ($first.Count -eq 1 -and $first[0].event -ceq 'waiting') "lines before the holder returned: $(@($first | ForEach-Object { $_.event }) -join ',')"
        $holder = @($first[0].waitingFor.holders)[0]
        Assert ($holder.checkoutRoot -ceq 'C:\X' -and $holder.filter -ceq 'F.A' -and $holder.platform -ceq 'EditMode' -and $holder.withGraphics -eq $true -and $holder.runnerPid -eq 111) "holder identity $($holder | ConvertTo-Json -Compress)"
        Assert ($holder.runnerCreatedAt -and $holder.acquiredAt -and $holder.launchPermittedAt -and $holder.unityPid -eq 222 -and @($holder.ancestors)[0].name -ceq 'claude.exe') "holder times $($holder | ConvertTo-Json -Compress)"
        $u = @($first[0].waitingFor.locklessUnity)[0]
        Assert ($u.pid -eq 401 -and $u.created -and $u.projectPath -ceq 'C:\p401\unity' -and $u.mode -ceq 'runTests' -and $u.testResults) "lockless $($u | ConvertTo-Json -Compress)"
        Assert (@($first[0].editorsSeen)[0].pid -eq 300 -and @($first[0].editorsSeen)[0].projectPath -ceq 'C:\E\unity') 'editor not shown'
        Assert ($first[0].waitStartedAt -and $null -ne $first[0].waitedSeconds -and $first[0].aheadTickets -eq 0) 'own wait fields'
        Exit-UnityRunSlot -Slot $r.Slot -Reason 'test-release'
        $lines = @(Get-SlotLines)
        $events = @($lines | ForEach-Object { $_.event }) -join ','
        Assert ($events -ceq 'slot-acquired,target-changed,target-changed,still-waiting,launch-permitted,released') "events $events"
        Assert ($lines[3].waitedSeconds -ge 300 -and @($lines[2].waitingFor.locklessUnity)[0].mode -ceq 'executeMethod') 'still-waiting or changed target fields'
        $saved = Read-UnityRunSlotRecord ([IO.File]::ReadAllText($record))
        Assert ($saved.State -ceq 'released' -and $saved.Outcome -ceq 'acquired' -and $saved.ReleaseReason -ceq 'test-release' -and $saved.LaunchPermittedAt -and $saved.SlotIndex -eq 1 -and $saved.MaxRuns -eq 1 -and $saved.EditorsSeen -eq 1) "record $($saved | ConvertTo-Json -Compress)"
        Assert ((([IO.File]::ReadAllText($record) | ConvertFrom-Json).event) -ceq 'released') 'record not written with the last line'
        # 自分より前の生きている札の数（slot を持たずに待つ札も数える）。
        $c2 = New-FakeClock
        $older = New-Waiter $slots $c2; $c2.Advance([TimeSpan]::FromSeconds(1))
        $newer = New-Waiter $slots $c2
        $script:sink.GetStringBuilder().Clear() | Out-Null
        Assert ((Step-Waiter $newer) -ceq 'waiting' -and $newer.AheadTickets -eq 1 -and @(Get-SlotLines)[0].aheadTickets -eq 1) "ahead $($newer.AheadTickets)"
        Assert ((Step-Waiter $older) -ceq 'permitted') 'older not permitted'
        Exit-UnityRunSlot -Slot $older -Reason 'test'
        Assert ((Step-Waiter $newer) -ceq 'permitted') 'newer not permitted'
        Exit-UnityRunSlot -Slot $newer -Reason 'test'
        # 上限で諦めた時の行。
        $script:sink.GetStringBuilder().Clear() | Out-Null
        $gaveUp = Enter-Slot $slots (New-FakeClock -OnSleep { param($c, $ms) $c.Advance([TimeSpan]::FromMinutes(60)) }) { @(New-BatchUnity 403) }
        $last = @(Get-SlotLines)[-1]
        Assert ($gaveUp.Outcome -ceq 'timeout' -and $last.event -ceq 'run-slot-timeout' -and $last.state -ceq 'failed' -and @($last.failure)[0] -ceq 'run-slot-timeout' -and $last.waitedSeconds -ge 14400) "give-up line $($last | ConvertTo-Json -Compress -Depth 3)"
    }

    # --- AC11: 本数の上限の設定 --------------------------------------------------------------------
    Run 'max-runs-config' {
        # 設定 file が無ければ上限 1。
        $slots = New-SlotRoot
        $clock = New-FakeClock
        $a = New-Waiter $slots $clock; Step-UntilPermitted $a
        $b = New-Waiter $slots $clock
        Assert ((Step-Waiter $b) -ceq 'waiting' -and $null -eq $b.SlotIndex -and $b.MaxRuns -eq 1) 'default limit is not 1'
        Exit-UnityRunSlot -Slot $a -Reason 'test'; Step-UntilPermitted $b; Exit-UnityRunSlot -Slot $b -Reason 'test'

        # maxRuns 2: 2 つが同時に持ち、3 つ目は待つ。
        $slots = New-SlotRoot
        Set-Config $slots '{"schemaVersion":1,"maxRuns":2}'
        $a = New-Waiter $slots $clock; Step-UntilPermitted $a
        $b = New-Waiter $slots $clock; Step-UntilPermitted $b
        $c = New-Waiter $slots $clock
        Assert ((Step-Waiter $c) -ceq 'waiting' -and $null -eq $c.SlotIndex -and $a.SlotIndex -ne $b.SlotIndex) 'third ran beside two holders'
        foreach ($x in @($a, $b, $c)) { Exit-UnityRunSlot -Slot $x -Reason 'test' }

        # maxRuns 2 と lock を持たない Unity L: 札の古い A だけが許可を得る。B は L が消えるか A が返すまで待つ。
        $slots = New-SlotRoot
        Set-Config $slots '{"schemaVersion":1,"maxRuns":2}'
        $script:units = [Collections.Generic.List[object]]::new(); $script:units.Add((New-BatchUnity 5001))
        $query = { @($script:units) }
        $a = New-Waiter $slots $clock $query; $clock.Advance([TimeSpan]::FromSeconds(1))
        $b = New-Waiter $slots $clock $query
        Assert ((Step-Waiter $a) -ceq 'permitted') 'A with L was not permitted'
        Assert ((Step-Waiter $b) -ceq 'waiting' -and $null -ne $b.SlotIndex -and $null -eq $b.LaunchPermittedAt) 'B was permitted beside A and L'
        Assert ((Step-Waiter $b) -ceq 'waiting') 'B was permitted on the next poll'
        $script:units.Clear()
        Assert ((Step-Waiter $b) -ceq 'permitted') 'B was not permitted after L ended'
        Exit-UnityRunSlot -Slot $a -Reason 'test'; Exit-UnityRunSlot -Slot $b -Reason 'test'

        # 待ちの間に maxRuns を 1 へ下げると、未許可の持ち主は古い値で許可を得ず、許可は札の順に 1 つずつ下りる
        # （時計を待ちの上限まで進めない。互いを待ち合う誤りと、2 つが同時に許可を得る誤りの両方を検出する）。
        $slots = New-SlotRoot
        Set-Config $slots '{"schemaVersion":1,"maxRuns":2}'
        $script:units = [Collections.Generic.List[object]]::new(); $script:units.Add((New-BatchUnity 5002)); $script:units.Add((New-BatchUnity 5003))
        $start = $clock.Value
        $a = New-Waiter $slots $clock $query; $clock.Advance([TimeSpan]::FromSeconds(1))
        $b = New-Waiter $slots $clock $query
        Assert ((Step-Waiter $a) -ceq 'waiting' -and (Step-Waiter $b) -ceq 'waiting' -and $null -ne $a.SlotIndex -and $null -ne $b.SlotIndex) 'A and B did not both hold slots'
        Set-Config $slots '{"schemaVersion":1,"maxRuns":1}'
        $script:units.RemoveAt(1)
        Assert ((Step-Waiter $a) -ceq 'waiting' -and $a.MaxRuns -eq 1) 'A was permitted with the old limit'
        $script:units.Clear()
        Assert ((Step-Waiter $b) -ceq 'waiting') 'B (newer ticket) was permitted before A'
        Assert ((Step-Waiter $a) -ceq 'permitted') 'A (older ticket) was not permitted after the limit was lowered'
        Assert ((Step-Waiter $b) -ceq 'waiting') 'B was permitted beside A under limit 1'
        Exit-UnityRunSlot -Slot $a -Reason 'test'
        Assert ((Step-Waiter $b) -ceq 'permitted') 'B was not permitted after A returned'
        Assert (($clock.Value - $start).TotalMinutes -lt 5) 'the clock was advanced toward the wait limit'
        Exit-UnityRunSlot -Slot $b -Reason 'test'

        # 起動を許す直前に設定を読み直す（poll の初めは 2、許可の前に 1 へ下がった）。
        $slots = New-SlotRoot
        Set-Config $slots '{"schemaVersion":1,"maxRuns":2}'
        $h = New-Waiter $slots $clock; Step-UntilPermitted $h
        $script:lowerOnQuery = $slots
        $w = New-Waiter $slots $clock { Set-Config $script:lowerOnQuery '{"schemaVersion":1,"maxRuns":1}'; @() }
        Assert ((Step-Waiter $w) -ceq 'waiting' -and $null -ne $w.SlotIndex -and $w.MaxRuns -eq 1) 'permitted with the value read before the query'
        Exit-UnityRunSlot -Slot $h -Reason 'test'; Exit-UnityRunSlot -Slot $w -Reason 'test'

        # 不正な設定は起動を許さず、既定へ戻さない。
        foreach ($text in @('{"schemaVersion":2,"maxRuns":1}', '{"schemaVersion":1,"maxRuns":0}', '{"schemaVersion":1,"maxRuns":3}', '{"schemaVersion":1,"maxRuns":"2"}', '{', '', '{"schemaVersion":1,"maxRuns":1,"extra":1}')) {
            $slots = New-SlotRoot
            Set-Config $slots $text
            $r = Enter-Slot $slots (New-NoWaitClock)
            Assert ($r.Outcome -ceq 'config-invalid' -and $r.Failure[0] -ceq 'run-slot-config-invalid' -and $null -eq $r.Slot) "config [$text]: $($r.Outcome)"
            Assert (@(Get-HeldSlots $slots).Count -eq 0 -and @([IO.Directory]::GetFiles((Join-Path $slots 'queue'))).Count -eq 0) "config [$text]: slot or ticket kept"
        }
    }

    # I1 の修正の確認（発見 C 1 巡目の指摘 1、外部実装レビュー 1 巡目の P1）: 1 つの poll の読みと許可の間に、
    # 他の待ち手が許可を得る順序。maxRuns 2、lock を持たない Unity L が 1 本、slot は 2 つとも空き、札の古い C と
    # 新しい B。C の poll の process の照会の中で B の poll を 1 回進める。許可を得る run と L の和は上限を超えない。
    Run 'concurrent-permits-respect-max-runs' {
        $slots = New-SlotRoot
        Set-Config $slots '{"schemaVersion":1,"maxRuns":2}'
        $clock = New-FakeClock
        $script:raceUnits = [Collections.Generic.List[object]]::new(); $script:raceUnits.Add((New-BatchUnity 6001))
        $script:raceB = $null; $script:raceBResult = $null
        $c = New-Waiter $slots $clock {
            if ($null -ne $script:raceB -and $null -eq $script:raceBResult) { $script:raceBResult = 'running'; $script:raceBResult = Step-Waiter $script:raceB }
            @($script:raceUnits) }
        $clock.Advance([TimeSpan]::FromSeconds(1))
        $script:raceB = New-Waiter $slots $clock { @($script:raceUnits) }
        $b = $script:raceB
        try {
            $cResult = Step-Waiter $c
            Assert ($script:raceBResult -cne $null -and $script:raceBResult -cne 'running') 'B was not stepped inside the query of C'
            $permitted = @(@($c, $b) | Where-Object { $null -ne $_.LaunchPermittedAt })
            Assert ($permitted.Count + 1 -le 2) "C $cResult, B $($script:raceBResult): $($permitted.Count) runs permitted beside L under maxRuns 2"
            Assert ($permitted.Count -eq 1 -and $null -ne $b.SlotIndex -and $null -ne $c.SlotIndex) "C $cResult, B $($script:raceBResult): no run was permitted or a slot was not held"
            $other = if ($null -ne $c.LaunchPermittedAt) { $b } else { $c }
            Assert ((Step-Waiter $other) -ceq 'waiting') 'the second run was permitted beside the first and L on the next poll'
            $script:raceUnits.Clear()
            Assert ((Step-Waiter $other) -ceq 'permitted') 'the second run was not permitted after L ended'
        } finally { foreach ($x in @($c, $b)) { & $slotModule { param($w) Close-UnityRunSlotHandles $w } $x } }
    }

    # --- AC12: 順番待ちは process を止めず、札だけを消す ----------------------------------------------
    Run 'slot-module-never-stops-processes' {
        foreach ($file in @('UnityRunSlot.psm1', 'UnityRunSlotPolicy.psm1')) {
            $ast = [Management.Automation.Language.Parser]::ParseFile((Join-Path $repo "tools/Harness/$file"), [ref]$null, [ref]$null)
            $commands = @($ast.FindAll({ param($n) $n -is [Management.Automation.Language.CommandAst] }, $true) | ForEach-Object { $_.GetCommandName() } | Where-Object { $_ })
            foreach ($bad in @('Stop-Process', 'Invoke-CimMethod', 'Remove-Item', 'Stop-UnityProcessTree', 'Invoke-OwnedUnityStop', 'taskkill')) { Assert ($commands -notcontains $bad) "$file calls $bad" }
            $members = @($ast.FindAll({ param($n) $n -is [Management.Automation.Language.InvokeMemberExpressionAst] }, $true))
            Assert (@($members | Where-Object { $_.Member.Extent.Text -match '^(Kill|KillTree|Terminate)$' }).Count -eq 0) "$file kills a process"
            $strings = @($ast.FindAll({ param($n) $n -is [Management.Automation.Language.StringConstantExpressionAst] -or $n -is [Management.Automation.Language.ExpandableStringExpressionAst] }, $true))
            Assert (@($strings | Where-Object { $_.Value -match 'Terminate' }).Count -eq 0) "$file names Terminate"
            # file を消す呼び出しは、札を消す関数の中の 1 つだけ。
            $deletes = @($members | Where-Object { $_.Member.Extent.Text -ceq 'Delete' })
            foreach ($d in $deletes) {
                $fn = $d.Parent; while ($null -ne $fn -and $fn -isnot [Management.Automation.Language.FunctionDefinitionAst]) { $fn = $fn.Parent }
                Assert ($null -ne $fn -and $fn.Name -ceq 'Remove-UnityRunSlotTicketFile') "$file deletes outside the ticket function: $($d.Extent.Text)"
            }
            if ($file -ceq 'UnityRunSlot.psm1') { Assert ($deletes.Count -eq 1) "delete calls $($deletes.Count)" } else { Assert ($deletes.Count -eq 0) 'policy deletes files' }
        }
        $queue = Join-Path $root 'guard\queue'
        [void][IO.Directory]::CreateDirectory($queue)
        $other = Join-Path $root 'guard\slot-1.lock'; [IO.File]::WriteAllText($other, 'x')
        $wrongName = Join-Path $queue 'config.json'; [IO.File]::WriteAllText($wrongName, 'x')
        foreach ($path in @($other, $wrongName)) {
            $threw = $false
            try { & $slotModule { param($q, $p) Remove-UnityRunSlotTicketFile $q $p } $queue $path } catch { $threw = $true }
            Assert ($threw -and [IO.File]::Exists($path)) "non-ticket file deleted: $path"
        }
        $ticket = Join-Path $queue ('{0:D19}-{1}.json' -f 1, ('a' * 32)); [IO.File]::WriteAllText($ticket, '{}')
        & $slotModule { param($q, $p) Remove-UnityRunSlotTicketFile $q $p } $queue $ticket
        Assert (-not [IO.File]::Exists($ticket)) 'ticket not deleted'
    }

    # --- AC15: 置き場を使えない時と照会の失敗は起動を許さない ----------------------------------------
    Run 'slot-root-fails-closed' {
        $base = Join-Path $root 'closed'
        [void][IO.Directory]::CreateDirectory((Join-Path $base 'real'))
        $junction = Join-Path $base 'link'
        [void](New-Item -ItemType Junction -Path $junction -Target (Join-Path $base 'real'))
        $blocker = Join-Path $base 'afile'; [IO.File]::WriteAllText($blocker, 'x')
        $dirLock = Join-Path $base 'dirlock'
        [void][IO.Directory]::CreateDirectory((Join-Path $dirLock 'slot-1.lock'))
        foreach ($case in @(@{ name='reparse point ancestor'; root=(Join-Path $junction 'slots') }, @{ name='cannot create'; root=(Join-Path $blocker 'slots') }, @{ name='lock open failure'; root=$dirLock })) {
            $script:sink.GetStringBuilder().Clear() | Out-Null
            $r = Enter-Slot $case.root (New-NoWaitClock)
            Assert ($r.Outcome -ceq 'unavailable' -and $r.Failure[0] -ceq 'run-slot-unavailable' -and $null -eq $r.Slot) "$($case.name): $($r.Outcome) $($r.Failure -join ' / ')"
            Assert (@(Get-SlotLines | Where-Object { $_.event -ceq 'launch-permitted' }).Count -eq 0) "$($case.name): permitted"
        }
        [IO.Directory]::Delete($junction)
    }

    Run 'process-query-failure-does-not-permit-launch' {
        $slots = New-SlotRoot
        $record = Join-Path $root 'query-failure.run-slot.json'
        $clock = New-FakeClock -OnSleep { param($c, $ms) $c.Advance([TimeSpan]::FromMinutes(60)) }
        $r = Enter-Slot $slots $clock { throw 'CIM is down' } -RecordPath $record
        Assert ($r.Outcome -ceq 'timeout' -and $r.Failure[1].Contains('CIM is down')) "outcome $($r.Outcome) $($r.Failure -join ' / ')"
        $events = @(Get-SlotLines | ForEach-Object { $_.event })
        Assert ($events -contains 'slot-acquired' -and $events -notcontains 'launch-permitted') "events $($events -join ',')"
        $waiting = @(Get-SlotLines | Where-Object { $_.event -ceq 'waiting' })[0]
        Assert ($waiting.waitingFor.processQueryFailure -match 'CIM is down') 'query failure not shown'
    }
} finally {
    [Console]::SetOut($script:stdout)
    Stop-ChildProcesses
    $resolved = [IO.Path]::GetFullPath($root)
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    if (-not $resolved.StartsWith($temp, [StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -notlike 'osm-run-slot-test-*') { throw 'unsafe cleanup path' }
    $link = Join-Path $resolved 'closed\link'
    if ([IO.Directory]::Exists($link)) { [IO.Directory]::Delete($link) }
    if ([IO.Directory]::Exists($resolved)) { [IO.Directory]::Delete($resolved, $true) }
}
[Console]::WriteLine("Unity run slot offline: $executed executed, $($failed.Count) failed")
if ($ResultPath) { [IO.File]::WriteAllText([IO.Path]::GetFullPath($ResultPath), (ConvertTo-Json -InputObject ([ordered]@{registered=@($registered);selected=@($selected);executed=@($executedNames);failed=@($failed)}) -Depth 6)) }
if ($failed.Count -gt 0) { exit 1 }
