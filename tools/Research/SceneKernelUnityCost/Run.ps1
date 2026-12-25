#requires -Version 7
<#
.SYNOPSIS
    中核だけの費用を .NET・Editor の Mono・IL2CPP の Player で測る（research。計画は docs/handoff/SCENE_KERNEL_UNITY_COST.md）。
.DESCRIPTION
    中核の source と Player の設定を、指定した commit の Git の blob から Git の外の短い path へ書き出し、最小の Unity project として開く。
    Unity の起動は PC 全体の順番待ち（tools/Harness/UnityRunSlot.psm1）の slot を持ってから行い、Player の run が終わるまで持つ。
    既定は正しさの run と Build まで。-Timing で所要の run も流す。
    -Reuse は、同じ名前の run の Player をもう 3 回起動する（§2.4 の行 5 の取り直し。-FirstLaunch 4）。
#>
param(
    [Parameter(Mandatory)] [string]$Source,
    [Parameter(Mandatory)] [ValidatePattern('^[a-z0-9-]+$')] [string]$Name,
    [Parameter(Mandatory)] [string]$EvidenceRoot,
    [string]$WorkRoot = 'D:\kuc',
    [string]$UnityExe = 'D:\UnityEditor\6000.6.9f1\Editor\Unity.exe',
    [switch]$Timing,
    [switch]$Reuse,
    [int]$FirstLaunch = 1
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = (& git -C $PSScriptRoot rev-parse --show-toplevel).Trim()
Import-Module (Join-Path $repo 'tools/Harness/UnityRunSlot.psm1') -Force
Add-Type -Namespace Kuc -Name Cpu -MemberDefinition '[DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);'

$Source = (& git -C $repo rev-parse --verify "$Source^{commit}").Trim()
$evidence = [IO.Path]::Combine([IO.Path]::GetFullPath($EvidenceRoot), $Name)
$work = [IO.Path]::Combine($WorkRoot, $Name)
$project = [IO.Path]::Combine($work, 'project')
$player = [IO.Path]::Combine($work, 'player', 'kuc.exe')
$defs = [IO.Path]::Combine($work, 'defs.csv')
$runtime = 'unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem'

function Write-Note([string]$Text) {
    $line = [DateTimeOffset]::Now.ToString('o') + ' ' + $Text
    [IO.File]::AppendAllText([IO.Path]::Combine($evidence, 'driver.log'), $line + "`n")
    Write-Host $line
}

function Export-Blob([string]$RepoPath, [string]$Target) {
    # blob の bytes をそのまま書き（改行の変換を通さない）、書いた file の hash が blob の名前と同じ事を確かめる。
    $blob = (& git -C $repo rev-parse --verify "${Source}:$RepoPath").Trim()
    $start = [Diagnostics.ProcessStartInfo]::new('git')
    foreach ($a in @('-C', $repo, 'cat-file', 'blob', $blob)) { $start.ArgumentList.Add($a) }
    $start.RedirectStandardOutput = $true
    $process = [Diagnostics.Process]::Start($start)
    $file = [IO.File]::Create($Target)
    try { $process.StandardOutput.BaseStream.CopyTo($file) } finally { $file.Dispose() }
    $process.WaitForExit()
    $actual = (& git -C $repo hash-object --no-filters $Target).Trim()
    if ($process.ExitCode -ne 0 -or $actual -cne $blob) { throw "blob を書き出せません: $RepoPath" }
    [IO.File]::AppendAllText([IO.Path]::Combine($evidence, 'blob-hashes.txt'), "$blob $RepoPath`n")
}

function New-Work {
    if ([IO.Directory]::Exists($work) -or [IO.Directory]::Exists($evidence)) { throw "同じ名前の run が在ります: $Name" }
    foreach ($d in @("$project\Assets\Kernel", "$project\Assets\Shared", "$project\Assets\Editor", "$project\Packages", "$project\ProjectSettings", "$work\net", "$work\player", $evidence)) {
        [void][IO.Directory]::CreateDirectory($d)
    }
    [IO.File]::WriteAllText([IO.Path]::Combine($evidence, 'blob-hashes.txt'), "source $Source`n")
    $files = @(& git -C $repo ls-tree --name-only $Source "$runtime/Kernel/" | Where-Object { $_ -like '*.cs' }) + @("$runtime/SceneState.cs", "$runtime/SceneLifecycleManager.cs")
    foreach ($f in $files) { Export-Blob $f "$project\Assets\Kernel\$([IO.Path]::GetFileName($f))" }
    foreach ($f in @('ProjectSettings.asset', 'ProjectVersion.txt')) { Export-Blob "unity/ProjectSettings/$f" "$project\ProjectSettings\$f" }
    [IO.File]::WriteAllText("$project\Packages\manifest.json", "{`n  `"dependencies`": {}`n}`n")
    Copy-Item "$PSScriptRoot\Shared\*.cs" "$project\Assets\Shared"
    Copy-Item "$PSScriptRoot\Unity\CostPlayer.cs" "$project\Assets"
    Copy-Item "$PSScriptRoot\Unity\Editor\CostEditor.cs" "$project\Assets\Editor"
    Copy-Item "$PSScriptRoot\DotNet\*" "$work\net"
    Copy-Item "$PSScriptRoot\defs.csv" $defs
    $head = (& git -C $repo rev-parse HEAD).Trim()
    $dirty = @(& git -C $repo status --porcelain -- $PSScriptRoot)
    if ($Timing -and $dirty.Count -gt 0) { throw '測る code に commit していない差分が在ります' }
    [IO.File]::WriteAllText([IO.Path]::Combine($evidence, 'code.txt'), "source=$Source`nprobeHead=$head`ndirty=$($dirty.Count)`nunity=$UnityExe`n")
}

function Invoke-DotNet([string]$Variant, [string[]]$Arguments) {
    # Variant: probe（見た回数を数える）か plain。
    $probe = if ($Variant -ceq 'probe') { '1' } else { '0' }
    $out = "$work\net-$Variant"
    if (-not [IO.Directory]::Exists($out)) {
        & dotnet build "$work\net\SceneKernelCost.csproj" -c Release "-p:ScanProbe=$probe" "-p:IntermediateOutputPath=$work\obj-$Variant\" -o $out -v q --nologo | Out-File "$evidence\dotnet-build-$Variant.log" -Encoding utf8
        if ($LASTEXITCODE -ne 0) { throw ".NET の build に失敗しました: $Variant" }
    }
    & "$out\SceneKernelCost.exe" @Arguments
    if ($LASTEXITCODE -ne 0) { throw ".NET の run に失敗しました: $Arguments" }
}

function Get-CpuPercent {
    # 1 秒の区間の、全 core の使用率。
    [long]$i0 = 0; [long]$k0 = 0; [long]$u0 = 0; [long]$i1 = 0; [long]$k1 = 0; [long]$u1 = 0
    [void][Kuc.Cpu]::GetSystemTimes([ref]$i0, [ref]$k0, [ref]$u0)
    Start-Sleep -Milliseconds 1000
    [void][Kuc.Cpu]::GetSystemTimes([ref]$i1, [ref]$k1, [ref]$u1)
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
    $entered = Enter-UnityRunSlot -RecordPath ([IO.Path]::Combine($evidence, 'run-slot.json')) -Identity @{ checkoutRoot=$project; filter="SceneKernelUnityCost/$Name"; platform='Player'; withGraphics=$false }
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

function Start-Program([string]$Exe, [string[]]$Arguments) {
    $start = [Diagnostics.ProcessStartInfo]::new($Exe)
    foreach ($a in $Arguments) { $start.ArgumentList.Add($a) }
    $start.UseShellExecute = $false
    Write-Note "start $Exe $($Arguments -join ' ')"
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
        '-executeMethod', 'OneStarMaker.SceneKernelCost.CostEditor.Run', '-costOut', $evidence, '-costSource', $Source, '-costDefs', $defs,
        '-costPlayer', $player, '-costTiming', $(if ($Timing) { '1' } else { '0' }))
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
    Write-Note "editor $([IO.File]::ReadAllText($done).Trim())"
    Copy-Item "$project\ProjectSettings\ProjectSettings.asset" "$evidence\ProjectSettings.after.asset"
}

function Invoke-Player([string[]]$Arguments, [string]$Log) {
    # 戻り値は、run の間に他の Unity を見たか。
    $process = Start-Program $player (@('-batchmode', '-nographics', '-logFile', "$evidence\$Log", '-costOut', $evidence, '-costSource', $Source, '-costDefs', $defs) + $Arguments)
    $seen = $false
    $until = [DateTime]::UtcNow.AddMinutes(20)
    while (-not $process.WaitForExit(5000)) {
        if (@(Get-Process -Name Unity -ErrorAction SilentlyContinue).Count -gt 0) { $seen = $true }
        if ([DateTime]::UtcNow -gt $until) { $process.Kill(); throw 'Player が 20 分で終わりません' }
    }
    if ($process.ExitCode -ne 0) { throw "Player の終了コード $($process.ExitCode)（$Log を見る）" }
    return $seen
}

function Test-Settings {
    # D3: 写した ProjectSettings.asset から変わってよいのは、製品の Build と同じ 2 つの欄だけ。
    $bad = [Collections.Generic.List[string]]::new()
    $diff = @(& git diff --no-index --no-color -U0 -- "$evidence\ProjectSettings.before.asset" "$evidence\ProjectSettings.after.asset" 2>$null | Where-Object { $_ -match '^[+-][^+-]' })
    [IO.File]::WriteAllLines([IO.Path]::Combine($evidence, 'project-settings.diff.txt'), [string[]]$diff)
    $allowed = @('-    Standalone: 0', '+    Standalone: 1', '-    Standalone: 0', '+    Standalone: 3')
    if (($diff -join '|') -cne ($allowed -join '|')) { $bad.Add('ProjectSettings.asset の差が、上書きする 2 つの欄だけではない') }
    $read = @{}
    foreach ($line in [IO.File]::ReadAllLines("$evidence\settings-readback.txt") + [IO.File]::ReadAllLines("$evidence\runtime-player.txt")) { $k, $v = $line -split '=', 2; $read[$k] = $v }
    $expected = @{ result='Succeeded'; target='StandaloneWindows64'; scriptingBackend='IL2CPP'; managedStrippingLevel='High'
        scriptingDefineSymbols=''; developmentBuild='False'; backend='IL2CPP'; isDebugBuild='False'; scanProbe='False'; unity='6000.6.9f1' }
    foreach ($k in $expected.Keys) { if ($read[$k] -cne $expected[$k]) { $bad.Add("$k=$($read[$k])（期待 $($expected[$k])）") } }
    # summary の option には Unity が既定の flag を足すので、開発用の物が無い事だけを見る。
    if ($read['buildOptions'] -match 'Development|Debugging|Profil|ConnectToHost|Assertions|Coverage') { $bad.Add("buildOptions=$($read['buildOptions'])") }
    [IO.File]::WriteAllLines([IO.Path]::Combine($evidence, 'settings-check.txt'), [string[]](@($(if ($bad.Count) { 'NG' } else { 'OK' })) + $bad.ToArray()))
    Write-Note "settings $(if ($bad.Count) { 'NG ' + ($bad -join ' / ') } else { 'OK' })"
}

if (-not $Reuse) {
    New-Work
    Copy-Item "$project\ProjectSettings\ProjectSettings.asset" "$evidence\ProjectSettings.before.asset"
    Invoke-DotNet 'probe' @('correctness', $defs, $Source, $evidence)
    Write-Note 'dotnet correctness done'
}

$slot = Enter-QuietSlot 'start'
try {
    if (-not $Reuse) {
        if ($Timing) { Invoke-DotNet 'plain' @('timing', $defs, $Source, $evidence); Write-Note 'dotnet timing done' }
        Invoke-Editor $slot
        [void](Invoke-Player @('-costMode', 'correctness') 'player-correctness.log')
        Test-Settings
        $a = [IO.File]::ReadAllText("$evidence\correctness-dotnet.csv")
        foreach ($env in @('editor', 'player')) { Write-Note "correctness $env same=$([IO.File]::ReadAllText("$evidence\correctness-$env.csv") -ceq $a)" }
        $wrong = @([IO.File]::ReadAllLines("$evidence\looks-dotnet.csv") | Select-Object -Skip 1 | Where-Object { $c = $_ -split ','; $c[3] -cne $c[4] })
        Write-Note "looks mismatches=$($wrong.Count)"
    }
    if ($Timing -or $Reuse) {
        foreach ($launch in $FirstLaunch..($FirstLaunch + 2)) {
            for ($attempt = 1; ; $attempt++) {
                if (-not (Wait-Quiet "launch $launch attempt $attempt")) {
                    Exit-UnityRunSlot -Slot $slot -Reason 'not-quiet'
                    $slot = Enter-QuietSlot "launch $launch attempt $attempt"
                }
                $seen = Invoke-Player @('-costMode', 'timing', '-costLaunch', "$launch") "player-$launch-$attempt.log"
                Write-Note "launch $launch attempt $attempt $(if ($seen) { '無効: run の途中に他の Unity を見た' } else { 'valid' })"
                if (-not $seen) { break }
                Move-Item "$evidence\timing-player-$launch.csv" "$evidence\invalid-player-$launch-$attempt.csv"
                if ($attempt -ge 3) { throw "同じ起動の無効が 3 回続きました: $launch" }
            }
        }
    }
} finally { Exit-UnityRunSlot -Slot $slot -Reason 'finished' }

if ($Timing -or $Reuse) { Invoke-DotNet 'plain' @('analyze', $defs, $evidence, "$FirstLaunch") }
Write-Note 'finished'
