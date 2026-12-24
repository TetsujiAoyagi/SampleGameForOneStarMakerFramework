#requires -Version 7
<#
.SYNOPSIS
    配線した中核と今の Director の費用を、IL2CPP の Player で測る（research。計画は docs/handoff/SCENE_KERNEL_UNVERIFIED_TESTS.md の §2.5）。
.DESCRIPTION
    Foundation・Runtime・依存の DLL・Player の設定を、指定した commit の blob から Git の外の短い path へ書き出し、最小の Unity project として Build する。
    場面は、2 の測る code の commit（-Scenes）の source を使う。Unity と Player は PC 全体の順番待ちの slot を持ってから起動する。
    既定は Build と、両側の口の確認（所要の値は書かない）。-Timing で、Build の後に、対照・候補を交互に 3 回ずつ流す。
    -Reuse は Build をせず、同じ名前の run の Player だけを起動する。
#>
param(
    [Parameter(Mandatory)] [string]$Source,
    [Parameter(Mandatory)] [ValidatePattern('^[a-z0-9-]+$')] [string]$Name,
    [Parameter(Mandatory)] [string]$EvidenceRoot,
    [string]$Scenes = '9eb4421e9de786e3991600f1ec9fd5ceab7bf165',
    [string]$WorkRoot = 'D:\kwc',
    [string]$UnityExe = 'D:\UnityEditor\6000.6.9f1\Editor\Unity.exe',
    [switch]$Timing,
    [switch]$Reuse,
    [int]$FirstLaunch = 1
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = (& git -C $PSScriptRoot rev-parse --show-toplevel).Trim()
Import-Module (Join-Path $repo 'tools/Harness/UnityRunSlot.psm1') -Force
Add-Type -Namespace Kwc -Name Cpu -MemberDefinition '[DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);'

$Source = (& git -C $repo rev-parse --verify "$Source^{commit}").Trim()
$Scenes = (& git -C $repo rev-parse --verify "$Scenes^{commit}").Trim()
$evidence = [IO.Path]::Combine([IO.Path]::GetFullPath($EvidenceRoot), $Name)
$work = [IO.Path]::Combine($WorkRoot, $Name)
$project = [IO.Path]::Combine($work, 'project')
$player = [IO.Path]::Combine($work, 'player', 'kwc.exe')
$defs = [IO.Path]::Combine($work, 'defs.csv')

function Write-Note([string]$Text) {
    $line = [DateTimeOffset]::Now.ToString('o') + ' ' + $Text
    [IO.File]::AppendAllText([IO.Path]::Combine($evidence, 'driver.log'), $line + "`n")
    Write-Host $line
}

function New-Work {
    if ([IO.Directory]::Exists($work) -or [IO.Directory]::Exists($evidence)) { throw "同じ名前の run が在ります: $Name" }
    foreach ($d in @("$project\Assets\Cost\Editor", "$project\Packages", "$project\ProjectSettings", "$work\player", $evidence)) { [void][IO.Directory]::CreateDirectory($d) }
    & python (Join-Path $PSScriptRoot 'export.py') $repo $Source $Scenes $project (Join-Path $evidence 'blob-hashes.txt') | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'blob の書き出しに失敗しました' }
    Copy-Item "$PSScriptRoot\Unity\*" "$project\Assets\Cost" -Recurse -Force
    $head = (& git -C $repo rev-parse HEAD).Trim()
    $dirty = @(& git -C $repo status --porcelain -- $PSScriptRoot)
    if ($Timing -and $dirty.Count -gt 0) { throw '測る code に commit していない差分が在ります' }
    [IO.File]::WriteAllText([IO.Path]::Combine($evidence, 'code.txt'), "source=$Source`nscenes=$Scenes`nprobeHead=$head`ndirty=$($dirty.Count)`nunity=$UnityExe`n")
    Copy-Item "$project\ProjectSettings\ProjectSettings.asset" "$evidence\ProjectSettings.before.asset"
}

function Get-CpuPercent {
    # 1 秒の区間の、全 core の使用率。
    [long]$i0 = 0; [long]$k0 = 0; [long]$u0 = 0; [long]$i1 = 0; [long]$k1 = 0; [long]$u1 = 0
    [void][Kwc.Cpu]::GetSystemTimes([ref]$i0, [ref]$k0, [ref]$u0)
    Start-Sleep -Milliseconds 1000
    [void][Kwc.Cpu]::GetSystemTimes([ref]$i1, [ref]$k1, [ref]$u1)
    $total = ($k1 - $k0) + ($u1 - $u0)
    if ($total -le 0) { return 100.0 }
    return 100.0 * ($total - ($i1 - $i0)) / $total
}

function Wait-Quiet([string]$Label) {
    # 自分の物でない Unity が居ない事と、CPU が 10 秒続けて 20% を下回る事。30 分で諦める（呼び手が slot を返して並び直す）。
    $until = [DateTime]::UtcNow.AddMinutes(30)
    $run = [Collections.Generic.List[double]]::new()
    while ([DateTime]::UtcNow -lt $until) {
        $cpu = Get-CpuPercent
        $unity = @(Get-Process -Name Unity -ErrorAction SilentlyContinue)
        if ($unity.Count -gt 0 -or $cpu -ge 20) { $run.Clear(); continue }
        $run.Add($cpu)
        if ($run.Count -ge 10) {
            Write-Note "quiet ${Label}: unity=0 cpu%=$(($run | ForEach-Object { $_.ToString('F1') }) -join ' ')"
            return $true
        }
    }
    Write-Note "quiet ${Label}: 30 分で静かにならない（unity=$(@(Get-Process -Name Unity -ErrorAction SilentlyContinue).Count)）"
    return $false
}

function Enter-Slot {
    $entered = Enter-UnityRunSlot -RecordPath ([IO.Path]::Combine($evidence, 'run-slot.json')) -Identity @{ checkoutRoot=$project; filter="SceneKernelWiringCost/$Name"; platform='Player'; withGraphics=$false }
    if ($entered.Outcome -cne 'permitted') { throw "slot を取れません: $($entered.Failure -join ' ')" }
    return $entered.Slot
}

function Enter-QuietSlot([string]$Label) {
    while ($true) {
        $slot = Enter-Slot
        if (Wait-Quiet $Label) { return $slot }
        Exit-UnityRunSlot -Slot $slot -Reason 'not-quiet'
    }
}

function Start-Program([string]$Exe, [string[]]$Arguments, [string]$Kernel = '') {
    $start = [Diagnostics.ProcessStartInfo]::new($Exe)
    foreach ($a in $Arguments) { $start.ArgumentList.Add($a) }
    $start.UseShellExecute = $false
    # 切替は、起動する process にだけ置く。呼び手の環境に残った値と記録の path は渡さない。
    [void]$start.Environment.Remove('OSM_SPIKE_KERNEL')
    [void]$start.Environment.Remove('OSM_SPIKE_KERNEL_RECORD')
    if ($Kernel) { $start.Environment['OSM_SPIKE_KERNEL'] = $Kernel }
    Write-Note "start OSM_SPIKE_KERNEL='$Kernel' $Exe $($Arguments -join ' ')"
    return [Diagnostics.Process]::Start($start)
}

function Stop-StalledEditor($Process) {
    # Harness README の停止規則: 自分の起動した Unity だと CIM で確かめ、note を書いてから Terminate する。
    $view = Get-CimInstance Win32_Process -Filter "ProcessId=$($Process.Id)"
    if ($null -eq $view) { return }
    if ($view.Name -cne 'Unity.exe' -or $view.ParentProcessId -ne $PID -or -not $view.CommandLine.Contains($project)) { throw "自分の Unity と確かめられません: $($Process.Id)" }
    $cpu0 = $view.KernelModeTime + $view.UserModeTime
    Start-Sleep -Seconds 30
    $again = Get-CimInstance Win32_Process -Filter "ProcessId=$($Process.Id)"
    if ($null -eq $again) { return }
    if ($again.CreationDate -ne $view.CreationDate) { throw 'PID が再利用されています' }
    $note = [ordered]@{ pid=$Process.Id; commandLine=$view.CommandLine; created=$view.CreationDate.ToString('o'); threads=$again.ThreadCount
        cpuIncrease100ns=($again.KernelModeTime + $again.UserModeTime - $cpu0); requestedAt=[DateTimeOffset]::Now.ToString('o') }
    $path = [IO.Path]::Combine($evidence, 'stall-note.json')
    [IO.File]::WriteAllText($path, (ConvertTo-Json $note))
    $result = Invoke-CimMethod -InputObject $again -MethodName Terminate
    $note.returnValue = $result.ReturnValue
    [IO.File]::WriteAllText($path, (ConvertTo-Json $note))
    Write-Note "結果の完成の後に終わらない Editor を止めた: pid=$($Process.Id) return=$($result.ReturnValue)"
}

function Invoke-Editor($Slot) {
    $arguments = @('-batchmode', '-nographics', '-projectPath', $project, '-buildTarget', 'Win64', '-logFile', "$evidence\editor.log",
        '-executeMethod', 'OneStarMaker.SceneKernelCost.WiringBuild.Run', '-costOut', $evidence, '-costSource', $Source, '-costPlayer', $player)
    $process = Start-Program $UnityExe $arguments
    Update-UnityRunSlot -Slot $Slot -UnityPid $process.Id
    $done = [IO.Path]::Combine($evidence, 'editor-done.txt')
    $until = [DateTime]::UtcNow.AddMinutes(60)
    $doneAt = $null
    while (-not $process.WaitForExit(2000)) {
        if ($null -eq $doneAt -and [IO.File]::Exists($done)) { $doneAt = [DateTime]::UtcNow }
        if ($null -ne $doneAt -and ([DateTime]::UtcNow - $doneAt).TotalSeconds -gt 120) { Stop-StalledEditor $process; break }
        if ([DateTime]::UtcNow -gt $until) { throw "Editor が 60 分で終わりません: pid=$($process.Id)" }
    }
    if (-not [IO.File]::Exists($done)) { throw 'Editor の run が完了を書かずに終わりました（editor.log を見る）' }
    if (-not [IO.File]::ReadAllText($done).Contains('exit=0')) { throw 'Player の Build に失敗しました（editor.log を見る）' }
    Write-Note "editor $([IO.File]::ReadAllText($done).Trim())"
    Copy-Item "$project\ProjectSettings\ProjectSettings.asset" "$evidence\ProjectSettings.after.asset"
}

function Invoke-Player([string]$Mode, [string]$Side, [int]$Launch, [string]$Log) {
    # 戻り値は、run の間に他の Unity を見たか。
    $kernel = if ($Side -ceq 'candidate') { 'default' } else { '' }
    $process = Start-Program $player @('-batchmode', '-nographics', '-logFile', "$evidence\$Log", '-costOut', $evidence, '-costSource', $Source,
        '-costDefs', $defs, '-costMode', $Mode, '-costLaunch', "$Launch") $kernel
    $seen = $false
    $until = [DateTime]::UtcNow.AddMinutes(40)
    while (-not $process.WaitForExit(5000)) {
        if (@(Get-Process -Name Unity -ErrorAction SilentlyContinue).Count -gt 0) { $seen = $true }
        if ([DateTime]::UtcNow -gt $until) { $process.Kill(); throw 'Player が 40 分で終わりません' }
    }
    if ($process.ExitCode -ne 0) { throw "Player の終了コード $($process.ExitCode)（$Log を見る）" }
    $bad = @([IO.File]::ReadAllLines("$evidence\$Mode-$Side-$Launch.csv") | Select-Object -Skip 1 | Where-Object { -not $_.EndsWith(',') })
    Write-Note "$Mode $Side $Launch errors=$($bad.Count) $(if ($bad.Count) { $bad[0] })"
    return $seen
}

function Test-Settings {
    # D9: 写した ProjectSettings.asset から変わってよいのは、製品の Build と同じ 2 つの欄だけ。
    $bad = [Collections.Generic.List[string]]::new()
    $diff = @(& git diff --no-index --no-color -U0 -- "$evidence\ProjectSettings.before.asset" "$evidence\ProjectSettings.after.asset" 2>$null | Where-Object { $_ -match '^[+-][^+-]' })
    [IO.File]::WriteAllLines([IO.Path]::Combine($evidence, 'project-settings.diff.txt'), [string[]]$diff)
    $allowed = @('-    Standalone: 0', '+    Standalone: 1', '-    Standalone: 0', '+    Standalone: 3')
    if (($diff -join '|') -cne ($allowed -join '|')) { $bad.Add('ProjectSettings.asset の差が、上書きする 2 つの欄だけではない') }
    $read = @{}
    foreach ($line in [IO.File]::ReadAllLines("$evidence\settings-readback.txt") + [IO.File]::ReadAllLines("$evidence\runtime-check-candidate-1.txt")) { $k, $v = $line -split '=', 2; $read[$k] = $v }
    $expected = @{ result='Succeeded'; target='StandaloneWindows64'; scriptingBackend='IL2CPP'; managedStrippingLevel='High'
        scriptingDefineSymbols=''; developmentBuild='False'; backend='IL2CPP'; isDebugBuild='False'; useKernel='True'; recordIsOn='False'; telemetry='Off'; unity='6000.6.9f1' }
    foreach ($k in $expected.Keys) { if ($read[$k] -cne $expected[$k]) { $bad.Add("$k=$($read[$k])（期待 $($expected[$k])）") } }
    # summary の option には Unity が既定の flag を足すので、開発用の物が無い事だけを見る。
    if ($read['buildOptions'] -match 'Development|Debugging|Profil|ConnectToHost|Assertions|Coverage') { $bad.Add("buildOptions=$($read['buildOptions'])") }
    [IO.File]::WriteAllLines([IO.Path]::Combine($evidence, 'settings-check.txt'), [string[]](@($(if ($bad.Count) { 'NG' } else { 'OK' })) + $bad.ToArray()))
    Write-Note "settings $(if ($bad.Count) { 'NG ' + ($bad -join ' / ') } else { 'OK' })"
}

if (-not $Reuse) { New-Work }
$slot = Enter-Slot
try {
    if (-not $Reuse) {
        Invoke-Editor $slot
        foreach ($side in @('control', 'candidate')) { [void](Invoke-Player 'check' $side 1 "player-check-$side.log") }
        Test-Settings
    }
    if ($Timing) {
        foreach ($launch in $FirstLaunch..($FirstLaunch + 2)) {
            foreach ($side in @('control', 'candidate')) {
                for ($attempt = 1; ; $attempt++) {
                    $label = "$side $launch attempt $attempt"
                    if (-not (Wait-Quiet $label)) {
                        Exit-UnityRunSlot -Slot $slot -Reason 'not-quiet'
                        $slot = Enter-QuietSlot $label
                    }
                    $seen = Invoke-Player 'timing' $side $launch "player-$side-$launch-$attempt.log"
                    Write-Note "$label $(if ($seen) { '無効: run の途中に他の Unity を見た' } else { 'valid' })"
                    if (-not $seen) { break }
                    Move-Item "$evidence\timing-$side-$launch.csv" "$evidence\invalid-$side-$launch-$attempt.csv"
                    if ($attempt -ge 3) { throw "同じ起動の無効が 3 回続きました: $side $launch" }
                }
            }
        }
    }
} finally { Exit-UnityRunSlot -Slot $slot -Reason 'finished' }
Write-Note 'finished'
