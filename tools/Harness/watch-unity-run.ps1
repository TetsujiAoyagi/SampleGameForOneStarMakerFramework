<#
.SYNOPSIS
    tools/run-tests.ps1 を切り離して起動し、結果の XML の完成まで見張って、終わったら要約を 1 回だけ出す。
.DESCRIPTION
    Unity の test の run を、確認を繰り返さずに待つための script（Windows・pwsh・CIM）。呼び手（人や agent）は
    この script の process の終了を待つ。Harness の runner（run-tests.ps1）は変えずに外から呼ぶ。
    使い方・終了コード・停止の規則は tools/Harness/README.md の「Unity の run を見張る」。

    - 完成の合図は results.xml の root（</test-run>）が閉じた事。
    - 完成の後 GraceSeconds を過ぎても runner が生きていれば、README の停止規則で止める。手順は WatchUnityRun.psm1。
      自分の run の Unity と CIM で確かめられなければ、何も止めずに exit 3。
    - 対象は通常の run（EditMode か -Platform で選んだ platform）。-ObserveUnity の run は従来どおり run-tests.ps1 を直接使う。
    - runner は PC 全体の順番待ちで起動の許可を待つことがある。MaxMinutes は、runner が run-slot.json に書いた起動の許可の
      時刻（launchPermittedAt）から数える。記録が無い間（待ち中、記録を書かない古い runner）は、見張りの開始から
      待ちの上限（240 分）と MaxMinutes の和で打ち切る。summary の slot に待ちの記録の要約を載せる。

    出力: OutputRoot\watch-summary.json と、標準出力の 1 行（WATCH_SUMMARY <JSON>）。exit 0 は見張りの完了で、test の合否ではない。
.PARAMETER RepoRoot
    run-tests.ps1 を持つ checkout の root。省けばこの script の 2 つ上の directory。
.PARAMETER Filter
    run-tests.ps1 の -Filter にそのまま渡す。空なら全件。
.PARAMETER OutputRoot
    run-tests.ps1 の -OutputRoot。空か無い directory でなければならない（run の directory を 1 つに特定するため）。
.PARAMETER Platform
    run-tests.ps1 の -Platform。省けば渡さない（EditMode）。
.PARAMETER UnityRoot
    run-tests.ps1 の -UnityRoot。省けば渡さない。
.PARAMETER UnityExe
    run-tests.ps1 の -UnityExe。省けば渡さない。
.PARAMETER WithGraphics
    run-tests.ps1 に -WithGraphics を渡す。
.PARAMETER PostStopSeconds
    Unity を止めた後、runner の後処理（step.json の保存）と終了を待つ秒数。MaxMinutes とは別に数える。
.PARAMETER RunnerScript
    test 用の差し替え口。省けば RepoRoot\tools\run-tests.ps1。
.PARAMETER UnityProcessName
    test 用の差し替え口。止める対象の process の名前（CIM の Name）。
.EXAMPLE
    pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter 'OneStarMaker.Tests.Editor.Build.Units' -OutputRoot D:\work\runs\run-01
#>
[CmdletBinding()]
param(
    [string]$RepoRoot = '',
    [string]$Filter = '',
    [Parameter(Mandatory)] [string]$OutputRoot,
    [string]$Platform = '',
    [string]$UnityRoot = '',
    [string]$UnityExe = '',
    [switch]$WithGraphics,
    [int]$GraceSeconds = 120,
    [int]$CpuSampleSeconds = 30,
    [int]$StopConfirmSeconds = 60,
    [int]$PostStopSeconds = 600,
    [int]$PollSeconds = 15,
    [int]$MaxMinutes = 240,
    [string]$RunnerScript = '',
    [string]$UnityProcessName = 'Unity.exe'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'WatchUnityRun.psm1') -Force
Import-Module (Join-Path $PSScriptRoot 'UnityRunSlotPolicy.psm1') -Force

if (-not $RepoRoot) { $RepoRoot = [IO.Path]::Combine($PSScriptRoot, '..', '..') }
$RepoRoot = [IO.Path]::GetFullPath($RepoRoot)
$OutputRoot = [IO.Path]::GetFullPath($OutputRoot)
$project = [IO.Path]::Combine($RepoRoot, 'unity')
$runner = if ($RunnerScript) { [IO.Path]::GetFullPath($RunnerScript) } else { [IO.Path]::Combine($RepoRoot, 'tools', 'run-tests.ps1') }
if (-not [IO.File]::Exists($runner)) { throw "runner がありません: $runner" }
if ([IO.Directory]::Exists($OutputRoot) -and @([IO.Directory]::GetFileSystemEntries($OutputRoot)).Count -gt 0) {
    throw "OutputRoot は空でなければなりません（run の directory を 1 つに特定するため）: $OutputRoot"
}
[void][IO.Directory]::CreateDirectory($OutputRoot)

function Get-Utc { [DateTimeOffset]::UtcNow.ToString('o') }
function Write-Json([string]$Path, $Value) {
    [IO.File]::WriteAllText($Path, ($Value | ConvertTo-Json -Depth 8), [Text.UTF8Encoding]::new($false))
}
function Read-Shared([string]$Path) {
    try {
        $fs = [IO.FileStream]::new($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
        try { $sr = [IO.StreamReader]::new($fs, [Text.UTF8Encoding]::new($false)); return $sr.ReadToEnd() } finally { $fs.Dispose() }
    } catch { return $null }
}
function Get-RunDirectory {
    $dirs = @([IO.Directory]::GetDirectories($OutputRoot))
    if ($dirs.Count -eq 1) { return $dirs[0] }
    return $null
}
function Read-SlotRecord {
    # runner の順番待ちの記録（invocation の directory の run-slot.json）。無い・読めなければ $null。
    $dir = Get-RunDirectory
    if ($null -eq $dir) { return $null }
    return Read-UnityRunSlotRecord (Read-Shared ([IO.Path]::Combine($dir, 'run-slot.json')))
}
function Get-ProcessById([int]$Id) { Get-CimInstance Win32_Process -Filter "ProcessId=$Id" }
function Get-ProcessRecord($p) {
    [ordered]@{ pid = $p.ProcessId; parent = $p.ParentProcessId; commandLine = $p.CommandLine
        created = $(if ($null -ne $p.CreationDate) { $p.CreationDate.ToUniversalTime().ToString('o') } else { $null }) }
}

$othersAtStart = @(Get-CimInstance Win32_Process -Filter "Name='$UnityProcessName'" | ForEach-Object { Get-ProcessRecord $_ })

$startedAt = [DateTime]::UtcNow
$stdout = [IO.Path]::Combine($OutputRoot, 'runner-stdout.txt')
$stderr = [IO.Path]::Combine($OutputRoot, 'runner-stderr.txt')
$launcherStatus = [IO.Path]::Combine($OutputRoot, 'launcher.json')
# 呼び手の標準出力の handle を runner と Unity に継承させない。継承させると、止めなかった Unity（exit 3）が呼び手の pipe を
# 開いたまま残し、呼び手に終了が届かない。そこで redirect なし（ShellExecute）で launcher の pwsh を起こし、
# launcher が runner を自分の子として起こして、runner の標準出力・標準エラーを process の単位で file へ向ける
# （run-tests.ps1 は印を [Console]::Out へ書くので、pwsh の中の `>` では取れない）。
# runner の argv は Windows の規則で quote した 1 本の文字列で渡す（空白を含む path・filter を 1 つの引数に保つ）。
# launcher は runner の PID と終了コード、起動の失敗を launcher.json に残す。
function Format-Literal([string]$Value) { "'" + $Value.Replace("'", "''") + "'" }
$runnerArgs = @('-NoProfile', '-File', $runner, '-OutputRoot', $OutputRoot)
if ($Filter) { $runnerArgs += @('-Filter', $Filter) }
if ($Platform) { $runnerArgs += @('-Platform', $Platform) }
if ($UnityRoot) { $runnerArgs += @('-UnityRoot', $UnityRoot) }
if ($UnityExe) { $runnerArgs += @('-UnityExe', $UnityExe) }
if ($WithGraphics) { $runnerArgs += '-WithGraphics' }
$command = @"
`$ErrorActionPreference = 'Stop'
function Save-Status(`$value) {
    `$tmp = $(Format-Literal "$launcherStatus.tmp")
    [IO.File]::WriteAllText(`$tmp, (`$value | ConvertTo-Json -Compress), [Text.UTF8Encoding]::new(`$false))
    [IO.File]::Move(`$tmp, $(Format-Literal $launcherStatus), `$true)
}
try {
    `$p = Start-Process -FilePath 'pwsh' -ArgumentList $(Format-Literal (Join-WindowsArguments $runnerArgs)) -WorkingDirectory $(Format-Literal $RepoRoot) ``
        -NoNewWindow -PassThru -RedirectStandardOutput $(Format-Literal $stdout) -RedirectStandardError $(Format-Literal $stderr)
    `$null = `$p.Handle
    Save-Status @{ state = 'running'; runnerPid = `$p.Id }
} catch { Save-Status @{ state = 'launch-failed'; error = `$_.Exception.Message }; exit 90 }
`$p.WaitForExit()
Save-Status @{ state = 'exited'; runnerPid = `$p.Id; runnerExitCode = `$p.ExitCode }
exit `$p.ExitCode
"@
$encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
$launcher = Start-Process -FilePath 'pwsh' -ArgumentList @('-NoProfile', '-NonInteractive', '-EncodedCommand', $encoded) `
    -WorkingDirectory $RepoRoot -WindowStyle Hidden -PassThru
$null = $launcher.Handle
$launcherPid = $launcher.Id

function Read-LauncherStatus {
    $text = Read-Shared $launcherStatus
    if (-not $text) { return $null }
    try { return $text | ConvertFrom-Json } catch { return $null }
}
$runnerPid = $null
$runnerCreated = $null
function Resolve-Runner {
    if ($null -ne $script:runnerPid) { return }
    $status = Read-LauncherStatus
    if ($null -eq $status -or $null -eq $status.PSObject.Properties['runnerPid']) { return }
    $r = Get-ProcessById ([int]$status.runnerPid)
    # runner の identity（PID と作成時刻）を最初に見た時に固定する。親が launcher でなければ固定しない。
    if ($null -ne $r -and [int]$r.ParentProcessId -eq $launcherPid) {
        $script:runnerPid = [int]$r.ProcessId; $script:runnerCreated = $r.CreationDate.ToUniversalTime()
    }
}
function Test-RunnerAlive {
    $r = Get-ProcessById $runnerPid
    return $null -ne $r -and $r.CreationDate.ToUniversalTime() -eq $runnerCreated
}

$xmlCompleteAt = $null
$stopRequested = $false
$stopConfirmed = $false
$runnerExitedAfterStop = $null
$notePath = $null
$watchExit = 0
$watchReason = 'runner-exited'

try {
    while ($true) {
        if ($launcher.HasExited) { break }
        Resolve-Runner
        $now = [DateTime]::UtcNow
        # 待ちの時間で MaxMinutes を食わない。打ち切りの時刻は起動の許可から数える（UnityRunSlotPolicy.psm1）。
        if ($now -gt (Get-UnityWatchDeadline -StartedUtc $startedAt -MaxMinutes $MaxMinutes -Record (Read-SlotRecord))) { $watchExit = 4; $watchReason = 'max-minutes-exceeded (nothing stopped)'; break }
        $runDir = Get-RunDirectory
        if ($null -eq $xmlCompleteAt -and $null -ne $runDir) {
            $xml = Read-Shared ([IO.Path]::Combine($runDir, 'results.xml'))
            if ($null -ne $xml -and $xml.TrimEnd().EndsWith('</test-run>')) { $xmlCompleteAt = $now }
        }
        if ($null -ne $xmlCompleteAt -and $null -ne $runnerPid -and $null -ne $runDir -and ($now - $xmlCompleteAt).TotalSeconds -gt $GraceSeconds) {
            if (-not (Test-RunnerAlive)) { [void]$launcher.WaitForExit($PollSeconds * 1000); continue }  # runner は終わった。次の poll で launcher の終了を見る。
            # 停止規則: 自分の run の Unity だけを、CIM で確かめてから止める。
            $children = @(Get-CimInstance Win32_Process -Filter "ParentProcessId=$runnerPid AND Name='$UnityProcessName'")
            if ($children.Count -eq 0) { [void]$launcher.WaitForExit($PollSeconds * 1000); continue }  # Unity は終わり runner が後処理中。
            $xmlPath = [IO.Path]::Combine($runDir, 'results.xml')
            $checks = @($children | ForEach-Object {
                Get-OwnedUnityIdentity -Process $_ -ProcessName $UnityProcessName -RunnerPid $runnerPid -RunnerCreatedUtc $runnerCreated `
                    -ProjectPath $project -XmlPath $xmlPath -RunStartedUtc $startedAt })
            $verifiedIndex = @(for ($i = 0; $i -lt $checks.Count; $i++) { if ($checks[$i].Verified) { $i } })
            $notePath = [IO.Path]::Combine($runDir, 'stall-note.json')
            if ($verifiedIndex.Count -ne 1) {
                $records = for ($i = 0; $i -lt $children.Count; $i++) { $r = Get-ProcessRecord $children[$i]; $r.reasons = $checks[$i].Reasons; $r }
                Write-StallNote $notePath ([ordered]@{ kind = 'stall-not-stopped'; at = (Get-Utc); reason = '自分の run の Unity と確かめられない'
                    runnerPid = $runnerPid; children = @($records) })
                $watchExit = 3; $watchReason = 'stall-unverified (nothing stopped)'; break
            }
            $base = [ordered]@{ rule = 'tools/Harness/README.md「Unity終了時の既知native stallと調査の停止規則」'; runStartedAt = $startedAt.ToString('o')
                xmlCompletedAt = $xmlCompleteAt.ToString('o'); graceSeconds = $GraceSeconds; runnerCreated = $runnerCreated.ToString('o') }
            $stop = Invoke-OwnedUnityStop -First $children[$verifiedIndex[0]] -Identity $checks[$verifiedIndex[0]].Identity `
                -GetProcess { param($id) Get-CimInstance Win32_Process -Filter "ProcessId=$id" } `
                -Terminate { param($p) Invoke-CimMethod -InputObject $p -MethodName Terminate } `
                -NotePath $notePath -NoteBase $base -SampleSeconds $CpuSampleSeconds -ConfirmSeconds $StopConfirmSeconds
            # sample の間に自然に終わった時は見張りを続ける。
            if ($stop.Outcome -ceq 'natural-exit') { $notePath = $null; continue }
            switch ($stop.Outcome) {
                'identity-changed' { $watchExit = 3; $watchReason = 'stall-identity-changed (nothing stopped)' }
                'terminate-failed' { $stopRequested = $true; $watchExit = 5; $watchReason = 'terminate-failed' }
                'stop-not-confirmed' { $stopRequested = $true; $watchExit = 5; $watchReason = 'stop-not-confirmed' }
                'stopped' {
                    $stopRequested = $true; $stopConfirmed = $true
                    # runner の後処理（step.json の保存）と終了を待つ。期限を過ぎても追加で何も止めない。
                    $runnerExitedAfterStop = $launcher.WaitForExit([Math]::Max(0, $PostStopSeconds) * 1000)
                    $note = $stop.Note; $note.runnerExitedAfterStop = $runnerExitedAfterStop; $note.postStopSeconds = $PostStopSeconds
                    Write-StallNote $notePath $note
                    if (-not $runnerExitedAfterStop) { $watchExit = 6; $watchReason = 'runner-not-terminated-after-stop (nothing more stopped)' }
                    else { $watchReason = 'runner-exited-after-forced-stop' }
                }
            }
            break
        }
        [void]$launcher.WaitForExit($PollSeconds * 1000)
    }
} catch {
    $watchExit = 2; $watchReason = "watcher-error: $($_.Exception.Message)"
}

try {
    $runDir = Get-RunDirectory
    $launcherExited = $launcher.HasExited
    $launcherExitCode = $(if ($launcherExited) { $launcher.ExitCode } else { $null })
    $status = Read-LauncherStatus
    $launcherState = $(if ($null -ne $status) { $status.state } else { $null })
    $runnerExitCode = $(if ($null -ne $status -and $null -ne $status.PSObject.Properties['runnerExitCode']) { $status.runnerExitCode } else { $null })
    $step = $null; $stepPresent = $false; $stepReadError = $null
    $failedCases = @(); $xmlComplete = $false
    if ($null -ne $runDir) {
        $stepPath = [IO.Path]::Combine($runDir, 'step.json')
        $stepPresent = [IO.File]::Exists($stepPath)
        if ($stepPresent) {
            try { $step = (Read-Shared $stepPath) | ConvertFrom-Json; if ($null -eq $step) { $stepReadError = 'empty' } }
            catch { $stepReadError = $_.Exception.Message }
        }
        $xmlText = Read-Shared ([IO.Path]::Combine($runDir, 'results.xml'))
        if ($xmlText) {
            $xmlComplete = $xmlText.TrimEnd().EndsWith('</test-run>')
            try {
                $doc = [xml]$xmlText
                $failedCases = @($doc.SelectNodes("//test-case[@result!='Passed']") | ForEach-Object { "$($_.result)`t$($_.fullname)" })
            } catch { $failedCases = @("xml-parse-failed: $($_.Exception.Message)") }
        }
    }
    # 見張りが終わったと言えるのは、runner が終わって step が読める時だけ。
    if ($watchExit -eq 0) {
        if ($launcherState -ceq 'launch-failed' -or $null -eq $status) { $watchExit = 2; $watchReason = 'launcher-failed' }
        elseif (-not $stepPresent) { $watchExit = 2; $watchReason = 'runner-exited-without-step' }
        elseif ($null -ne $stepReadError) { $watchExit = 2; $watchReason = 'step-unreadable' }
    }
    function Get-StepValue([string]$Name) {
        if ($null -eq $step) { return $null }
        $p = $step.PSObject.Properties[$Name]
        if ($null -eq $p) { return $null }
        return $p.Value
    }
    $summary = [ordered]@{
        watchExit = $watchExit; watchReason = $watchReason; repoRoot = $RepoRoot; filter = $Filter; platform = $Platform
        outputRoot = $OutputRoot; runDirectory = $runDir
        launcherPid = $launcherPid; launcherExited = $launcherExited; launcherExitCode = $launcherExitCode; launcherState = $launcherState
        runnerPid = $runnerPid; runnerExitCode = $runnerExitCode
        startedAt = $startedAt.ToString('o'); endedAt = (Get-Utc)
        xmlComplete = $xmlComplete
        xmlCompletedAt = $(if ($xmlCompleteAt) { $xmlCompleteAt.ToString('o') } else { $null })
        forcedStop = $stopRequested; stopConfirmed = $stopConfirmed; runnerExitedAfterStop = $runnerExitedAfterStop
        stallNote = $(if ($notePath -and [IO.File]::Exists($notePath)) { $notePath } else { $null })
        stepPresent = $stepPresent; stepReadError = $stepReadError
        stepStatus = (Get-StepValue 'status'); stepExitCode = (Get-StepValue 'exitCode')
        counts = (Get-StepValue 'counts'); compileErrors = $(if ($step) { @(Get-StepValue 'compileErrors' | Where-Object { $null -ne $_ }).Count } else { $null })
        stepFailure = @(Get-StepValue 'failure' | Where-Object { $null -ne $_ })
        nonPassedCases = $failedCases
        unityAtStart = $othersAtStart
        slot = (Get-UnityWatchSlotSummary (Read-SlotRecord))
    }
    Write-Json ([IO.Path]::Combine($OutputRoot, 'watch-summary.json')) $summary
    [Console]::Out.WriteLine('WATCH_SUMMARY ' + ($summary | ConvertTo-Json -Depth 8 -Compress))
} catch {
    [Console]::Error.WriteLine("watch-summary を書けません: $($_.Exception.Message)")
    if ($watchExit -eq 0) { $watchExit = 2 }
}
exit $watchExit
