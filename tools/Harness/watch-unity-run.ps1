<#
.SYNOPSIS
    tools/run-tests.ps1 を切り離して起動し、結果の XML の完成まで見張って、終わったら要約を 1 回だけ出す。
.DESCRIPTION
    Unity の test の run を、確認を繰り返さずに待つための script。呼び手（人や agent）はこの script を
    background で動かし、process の終了で再開する。Harness の runner（run-tests.ps1）は変えずに外から呼ぶ。
    使い方と停止の規則は tools/Harness/README.md の「Unity の run を見張る」。

    - 完成の合図は results.xml の root（</test-run>）が閉じた事。
    - 完成の後 GraceSeconds を過ぎても runner の pwsh が生きていれば、README の停止規則
      （「Unity終了時の既知native stallと調査の停止規則」）で止める: 自分の run の Unity か
      （親 PID が runner の pwsh、command line が RepoRoot\unity を指す、作成時刻が run の開始より後）を CIM で確かめ、
      CPU 時間を CpuSampleSeconds あけて 2 回読み、Invoke-CimMethod Terminate で止め、run の directory に
      stall-note.json を残す。確かめられなければ何も止めずに exit 3。
    - XML が出ないまま runner が終われば（compile error 等）、そのまま step.json を要約する。
    - MaxMinutes を超えたら何も止めずに exit 4。

    出力: OutputRoot\watch-summary.json と、標準出力の 1 行（WATCH_SUMMARY <JSON>）。
    exit 0 = 見張りが完了した（test の合否ではない。合否は summary の stepStatus・counts・nonPassedCases を読む）。
    強制で止めた run は forcedStop が真で、step が passed でも自然終了の証明ではない（README の停止規則）。
.PARAMETER RepoRoot
    run-tests.ps1 を持つ checkout の root。省けばこの script の 2 つ上の directory。
.PARAMETER Filter
    run-tests.ps1 の -Filter にそのまま渡す。空なら全 EditMode。
.PARAMETER OutputRoot
    run-tests.ps1 の -OutputRoot。空か無い directory でなければならない（run の directory を 1 つに特定するため）。
.PARAMETER WithGraphics
    run-tests.ps1 に -WithGraphics を渡す。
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
    [switch]$WithGraphics,
    [int]$GraceSeconds = 120,
    [int]$CpuSampleSeconds = 30,
    [int]$PollSeconds = 15,
    [int]$MaxMinutes = 240,
    [string]$RunnerScript = '',
    [string]$UnityProcessName = 'Unity.exe'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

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
function Get-ProcessById([int]$Id) { Get-CimInstance Win32_Process -Filter "ProcessId=$Id" }
function Get-ProcessRecord($p) {
    [ordered]@{ pid = $p.ProcessId; commandLine = $p.CommandLine; created = $p.CreationDate.ToUniversalTime().ToString('o') }
}

$othersAtStart = @(Get-CimInstance Win32_Process -Filter "Name='$UnityProcessName'" | ForEach-Object { Get-ProcessRecord $_ })

$startedAt = [DateTime]::UtcNow
$stdout = [IO.Path]::Combine($OutputRoot, 'runner-stdout.txt')
$stderr = [IO.Path]::Combine($OutputRoot, 'runner-stderr.txt')
# 呼び手の標準出力の handle を runner と Unity に継承させない。継承させると、止めなかった Unity（exit 3）が呼び手の pipe を
# 開いたまま残し、background の呼び手に終了が届かない。そこで redirect なし（ShellExecute）で launcher の pwsh を起こし、
# launcher が runner を自分の子として起こして、runner の標準出力・標準エラーを process の単位で file へ向ける
# （run-tests.ps1 は印を [Console]::Out へ書くので、pwsh の中の `>` では取れない）。
function Format-Literal([string]$Value) { "'" + $Value.Replace("'", "''") + "'" }
$runnerArgs = @('-NoProfile', '-File', $runner, '-OutputRoot', $OutputRoot)
if ($Filter) { $runnerArgs += @('-Filter', $Filter) }
if ($WithGraphics) { $runnerArgs += '-WithGraphics' }
$command = "`$p = Start-Process -FilePath 'pwsh' -ArgumentList @($(($runnerArgs | ForEach-Object { Format-Literal $_ }) -join ', ')) " +
    "-WorkingDirectory $(Format-Literal $RepoRoot) -NoNewWindow -PassThru " +
    "-RedirectStandardOutput $(Format-Literal $stdout) -RedirectStandardError $(Format-Literal $stderr); " +
    "`$null = `$p.Handle; `$p.WaitForExit(); exit `$p.ExitCode"
$encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
$launcher = Start-Process -FilePath 'pwsh' -ArgumentList @('-NoProfile', '-NonInteractive', '-EncodedCommand', $encoded) `
    -WorkingDirectory $RepoRoot -WindowStyle Hidden -PassThru
$launcherPid = $launcher.Id
$runnerPid = $null
function Resolve-RunnerPid {
    if ($null -ne $script:runnerPid) { return }
    $r = @(Get-CimInstance Win32_Process -Filter "ParentProcessId=$launcherPid AND Name='pwsh.exe'")
    if ($r.Count -eq 1) { $script:runnerPid = [int]$r[0].ProcessId }
}

$xmlCompleteAt = $null
$forced = $false
$note = $null
$watchExit = 0
$watchReason = 'runner-exited'

while ($true) {
    if ($null -eq (Get-ProcessById $launcherPid)) { break }
    Resolve-RunnerPid
    $now = [DateTime]::UtcNow
    if (($now - $startedAt).TotalMinutes -gt $MaxMinutes) { $watchExit = 4; $watchReason = 'max-minutes-exceeded (nothing stopped)'; break }
    $runDir = Get-RunDirectory
    if ($null -eq $xmlCompleteAt -and $null -ne $runDir) {
        $xml = Read-Shared ([IO.Path]::Combine($runDir, 'results.xml'))
        if ($null -ne $xml -and $xml.TrimEnd().EndsWith('</test-run>')) { $xmlCompleteAt = $now }
    }
    if ($null -ne $xmlCompleteAt -and $null -ne $runnerPid -and ($now - $xmlCompleteAt).TotalSeconds -gt $GraceSeconds) {
        # 停止規則: 自分の run の Unity だけを、CIM で確かめてから止める。
        $children = @(Get-CimInstance Win32_Process -Filter "ParentProcessId=$runnerPid AND Name='$UnityProcessName'")
        if ($children.Count -eq 0) {
            # Unity は終わり runner が後処理中。次の poll で runner の終了を見る。
            Start-Sleep -Seconds $PollSeconds; continue
        }
        $verified = @($children | Where-Object {
            $_.CommandLine -and $_.CommandLine.IndexOf($project, [StringComparison]::OrdinalIgnoreCase) -ge 0 -and
            $_.CreationDate.ToUniversalTime() -ge $startedAt.AddSeconds(-1) })
        if ($verified.Count -ne 1) {
            $note = [ordered]@{ kind = 'stall-not-stopped'; at = (Get-Utc); reason = '自分の run の Unity と確かめられない'; runnerPid = $runnerPid
                children = @($children | ForEach-Object { Get-ProcessRecord $_ }) }
            if ($null -ne $runDir) { Write-Json ([IO.Path]::Combine($runDir, 'stall-note.json')) $note }
            $watchExit = 3; $watchReason = 'stall-unverified (nothing stopped)'; break
        }
        $u = $verified[0]
        $cpu1 = [long]$u.KernelModeTime + [long]$u.UserModeTime
        $threads1 = $u.ThreadCount
        Start-Sleep -Seconds $CpuSampleSeconds
        $u2 = Get-ProcessById $u.ProcessId
        if ($null -eq $u2) { continue }  # 自然に終わった
        $cpu2 = [long]$u2.KernelModeTime + [long]$u2.UserModeTime
        $stoppedAt = Get-Utc
        $result = Invoke-CimMethod -InputObject $u2 -MethodName Terminate
        $forced = $true
        $note = [ordered]@{
            kind = 'forced-stop-after-xml-complete'; rule = 'tools/Harness/README.md「Unity終了時の既知native stallと調査の停止規則」'
            stoppedAt = $stoppedAt; terminateReturn = $result.ReturnValue; pid = $u2.ProcessId; parentRunnerPid = $runnerPid
            commandLine = $u2.CommandLine; created = $u2.CreationDate.ToUniversalTime().ToString('o'); runStartedAt = $startedAt.ToString('o')
            xmlCompletedAt = $xmlCompleteAt.ToString('o'); graceSeconds = $GraceSeconds
            threadCount = [ordered]@{ first = $threads1; second = $u2.ThreadCount }
            cpuTime100ns = [ordered]@{ first = $cpu1; second = $cpu2; delta = ($cpu2 - $cpu1); sampleSeconds = $CpuSampleSeconds }
            stepNote = 'Terminate で止めた process は exit 0 になり step が status=passed になりうる。自然終了の証明ではない。結果の判定は XML で読む。'
        }
        Write-Json ([IO.Path]::Combine($runDir, 'stall-note.json')) $note
        # runner の後処理（step.json の保存）を待つ。
        $deadline = [DateTime]::UtcNow.AddMinutes(10)
        while ([DateTime]::UtcNow -lt $deadline -and $null -ne (Get-ProcessById $launcherPid)) { Start-Sleep -Seconds 1 }
        break
    }
    Start-Sleep -Seconds $PollSeconds
}

$runDir = Get-RunDirectory
$step = $null
$failedCases = @()
$xmlComplete = $false
if ($null -ne $runDir) {
    $stepText = Read-Shared ([IO.Path]::Combine($runDir, 'step.json'))
    if ($stepText) { $step = $stepText | ConvertFrom-Json }
    $xmlText = Read-Shared ([IO.Path]::Combine($runDir, 'results.xml'))
    if ($xmlText) {
        $xmlComplete = $xmlText.TrimEnd().EndsWith('</test-run>')
        try {
            $doc = [xml]$xmlText
            $failedCases = @($doc.SelectNodes("//test-case[@result!='Passed']") | ForEach-Object { "$($_.result)`t$($_.fullname)" })
        } catch { $failedCases = @("xml-parse-failed: $($_.Exception.Message)") }
    }
}
function Get-StepValue([string]$Name) {
    if ($null -eq $step) { return $null }
    $p = $step.PSObject.Properties[$Name]
    if ($null -eq $p) { return $null }
    return $p.Value
}
$summary = [ordered]@{
    watchExit = $watchExit; watchReason = $watchReason; repoRoot = $RepoRoot; filter = $Filter; outputRoot = $OutputRoot; runDirectory = $runDir
    runnerPid = $runnerPid; launcherPid = $launcherPid; startedAt = $startedAt.ToString('o'); endedAt = (Get-Utc)
    xmlComplete = $xmlComplete
    xmlCompletedAt = $(if ($xmlCompleteAt) { $xmlCompleteAt.ToString('o') } else { $null })
    forcedStop = $forced; stallNote = $(if ($note -and $runDir) { [IO.Path]::Combine($runDir, 'stall-note.json') } else { $null })
    stepStatus = (Get-StepValue 'status'); stepExitCode = (Get-StepValue 'exitCode')
    counts = (Get-StepValue 'counts'); compileErrors = $(if ($step) { @(Get-StepValue 'compileErrors' | Where-Object { $null -ne $_ }).Count } else { $null })
    stepFailure = @(Get-StepValue 'failure' | Where-Object { $null -ne $_ })
    nonPassedCases = $failedCases
    unityAtStart = $othersAtStart
}
Write-Json ([IO.Path]::Combine($OutputRoot, 'watch-summary.json')) $summary
[Console]::Out.WriteLine('WATCH_SUMMARY ' + ($summary | ConvertTo-Json -Depth 8 -Compress))
exit $watchExit
