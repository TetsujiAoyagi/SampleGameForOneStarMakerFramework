param([string]$Filter = '')
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$watcher = Join-Path $repo 'tools/Harness/watch-unity-run.ps1'

# 実 Unity を起動しない。runner は fake の script で、Unity の代わりに止まったままの子の pwsh を起こす。
# 見張りの script は run の終わりを自分で待つので、test は watcher の process の終了だけを待つ（時間待ちを書かない）。
$failed = [Collections.Generic.List[string]]::new()
$executed = 0
function Assert($condition, [string]$message) { if (-not $condition) { throw $message } }
function Run([string]$name, [scriptblock]$body) {
    if ($Filter -and $name -notlike "*$Filter*") { return }
    $script:executed++
    try { & $body; [Console]::WriteLine("PASS $name") }
    catch { $script:failed.Add("$name : $($_.Exception.Message)"); [Console]::Error.WriteLine("FAIL $name : $($_.Exception.Message)") }
}

$root = Join-Path ([IO.Path]::GetTempPath()) ("osm-watch-test-" + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root)
$marker = [IO.Path]::GetFileName($root)

# fake の runner: run-tests.ps1 と同じく -OutputRoot の下に run の directory を 1 つ作る。振る舞いは環境変数で選ぶ。
$fakeRunner = Join-Path $root 'fake-run-tests.ps1'
[IO.File]::WriteAllText($fakeRunner, @'
param([string]$OutputRoot, [string]$Filter = '', [switch]$WithGraphics)
$ErrorActionPreference = 'Stop'
$mode = $env:OSM_WATCH_FAKE_MODE
$run = Join-Path $OutputRoot ([Guid]::NewGuid().ToString())
[void][IO.Directory]::CreateDirectory($run)
[IO.File]::WriteAllText((Join-Path $run 'args.txt'), "filter=$Filter graphics=$WithGraphics")
[Console]::Out.WriteLine('FAKE_RUNNER_MARKER')
$xml = "<test-run result='Failed' total='2' passed='1' failed='1'><test-case fullname='A.Pass' result='Passed'/><test-case fullname='A.Fail' result='Failed'/></test-run>"
function Write-Step([string]$status, [int]$code, [string[]]$compileErrors) {
    $step = [ordered]@{ status = $status; exitCode = $code; counts = [ordered]@{ total = 2; passed = 1; failed = 1 }; compileErrors = $compileErrors; failure = @('one failed') }
    [IO.File]::WriteAllText((Join-Path $run 'step.json'), ($step | ConvertTo-Json -Depth 4))
}
if ($mode -eq 'noxml') { Write-Step 'failed' 1 @('CS1002'); exit 1 }
[IO.File]::WriteAllText((Join-Path $run 'results.xml'), $xml)
if ($mode -eq 'natural') { Write-Step 'failed' 1 @(); exit 1 }
# stall と foreign: Unity の代わりに止まったままの子を起こし、終わるまで待つ（run-tests.ps1 が Unity を待つのと同じ）。
$tag = if ($mode -eq 'stall') { $env:OSM_WATCH_FAKE_PROJECT } else { 'not-the-project' }
$child = Start-Process -FilePath 'pwsh' -ArgumentList @('-NoProfile', '-Command', "while (`$true) { Start-Sleep -Seconds 1 } # $tag $env:OSM_WATCH_FAKE_MARKER") -WindowStyle Hidden -PassThru
$child.WaitForExit()
Write-Step 'passed' 0 @()
exit 0
'@, [Text.UTF8Encoding]::new($false))

function Invoke-Watcher([string]$mode, [string]$name, [string[]]$extra = @()) {
    $out = Join-Path $root $name
    $env:OSM_WATCH_FAKE_MODE = $mode
    $env:OSM_WATCH_FAKE_PROJECT = Join-Path $repo 'unity'
    $env:OSM_WATCH_FAKE_MARKER = $marker
    $argv = @('-NoProfile', '-File', $watcher, '-RepoRoot', $repo, '-OutputRoot', $out, '-RunnerScript', $fakeRunner,
        '-UnityProcessName', 'pwsh.exe', '-GraceSeconds', '0', '-CpuSampleSeconds', '0', '-PollSeconds', '1', '-MaxMinutes', '5') + $extra
    # 出力は file へ。pipe で受けると、止めなかった子が handle を継承した時に終わりを待ち続けうる。
    $log = Join-Path $root "$name.watch.txt"
    $p = Start-Process -FilePath 'pwsh' -ArgumentList $argv -PassThru -WindowStyle Hidden -RedirectStandardOutput $log -RedirectStandardError "$log.err"
    $p.WaitForExit()
    $code = $p.ExitCode
    $lines = @([IO.File]::ReadAllLines($log)) + @([IO.File]::ReadAllLines("$log.err"))
    $summaryPath = Join-Path $out 'watch-summary.json'
    $summary = if ([IO.File]::Exists($summaryPath)) { [IO.File]::ReadAllText($summaryPath) | ConvertFrom-Json } else { $null }
    return [pscustomobject]@{ Code = $code; Lines = @($lines | ForEach-Object { "$_" }); Summary = $summary; Out = $out }
}
function Stop-FixtureProcesses {
    # この test の marker を command line に持つ子だけを止める（他の pwsh に触れない）。
    Get-CimInstance Win32_Process -Filter "Name='pwsh.exe'" | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($marker) } |
        ForEach-Object { [void](Invoke-CimMethod -InputObject $_ -MethodName Terminate) }
}

try {
    Run 'natural exit summarizes the step and non-passed cases without stopping anything' {
        $r = Invoke-Watcher 'natural' 'natural' @('-Filter', 'A.B')
        Assert ($r.Code -eq 0) "exit $($r.Code): $($r.Lines -join ' | ')"
        Assert ($null -ne $r.Summary) 'no watch-summary.json'
        Assert (-not $r.Summary.forcedStop) 'forced stop on a natural exit'
        Assert ($r.Summary.stepStatus -ceq 'failed' -and $r.Summary.stepExitCode -eq 1) "step $($r.Summary.stepStatus)/$($r.Summary.stepExitCode)"
        Assert (@($r.Summary.nonPassedCases).Count -eq 1 -and $r.Summary.nonPassedCases[0] -ceq "Failed`tA.Fail") "nonPassed $($r.Summary.nonPassedCases -join ',')"
        Assert ($r.Summary.compileErrors -eq 0) "compileErrors $($r.Summary.compileErrors)"
        Assert ($r.Summary.xmlComplete) 'xml not complete in the summary'
        Assert (@($r.Lines | Where-Object { $_ -like 'WATCH_SUMMARY {*' }).Count -eq 1) 'no single WATCH_SUMMARY line'
        $argsText = [IO.File]::ReadAllText((Join-Path $r.Summary.runDirectory 'args.txt'))
        Assert ($argsText -ceq 'filter=A.B graphics=False') "runner args $argsText"
        $stdoutText = [IO.File]::ReadAllText((Join-Path $r.Out 'runner-stdout.txt'))
        Assert ($stdoutText.Contains('FAKE_RUNNER_MARKER')) "runner stdout not captured: [$stdoutText]"
    }

    Run 'a hung child of its own run after the XML is stopped and noted' {
        try {
            $r = Invoke-Watcher 'stall' 'stall'
            Assert ($r.Code -eq 0) "exit $($r.Code): $($r.Lines -join ' | ')"
            Assert ($r.Summary.forcedStop) 'not stopped'
            Assert ($null -ne $r.Summary.xmlCompletedAt) 'xml completion not seen'
            $note = [IO.File]::ReadAllText((Join-Path $r.Summary.runDirectory 'stall-note.json')) | ConvertFrom-Json
            Assert ($note.kind -ceq 'forced-stop-after-xml-complete') "note kind $($note.kind)"
            Assert ($note.parentRunnerPid -eq $r.Summary.runnerPid) 'note parent pid'
            Assert ($note.commandLine.Contains((Join-Path $repo 'unity'))) 'note command line'
            Assert ($r.Summary.stepStatus -ceq 'passed') "runner did not finish after the stop: $($r.Summary.stepStatus)"
            Assert (@(Get-CimInstance Win32_Process -Filter "Name='pwsh.exe'" | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($marker) }).Count -eq 0) 'fixture process left alive'
        } finally { Stop-FixtureProcesses }
    }

    Run 'a child that is not verified as its own run is left alive and exit 3' {
        try {
            $r = Invoke-Watcher 'foreign' 'foreign'
            Assert ($r.Code -eq 3) "exit $($r.Code): $($r.Lines -join ' | ')"
            Assert (-not $r.Summary.forcedStop) 'forced stop on an unverified child'
            $note = [IO.File]::ReadAllText((Join-Path $r.Summary.runDirectory 'stall-note.json')) | ConvertFrom-Json
            Assert ($note.kind -ceq 'stall-not-stopped') "note kind $($note.kind)"
            $alive = @(Get-CimInstance Win32_Process -Filter "Name='pwsh.exe'" | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($marker) -and $_.CommandLine.Contains('not-the-project') })
            Assert ($alive.Count -eq 1) "unverified child count $($alive.Count)"
        } finally { Stop-FixtureProcesses }
    }

    Run 'a run without XML is summarized from step.json' {
        $r = Invoke-Watcher 'noxml' 'noxml'
        Assert ($r.Code -eq 0) "exit $($r.Code)"
        Assert (-not $r.Summary.xmlComplete -and $null -eq $r.Summary.xmlCompletedAt) 'xml completion on a run without XML'
        Assert ($r.Summary.compileErrors -eq 1 -and -not $r.Summary.forcedStop) "compileErrors $($r.Summary.compileErrors)"
    }

    Run 'a non-empty OutputRoot is rejected before starting the runner' {
        $out = Join-Path $root 'nonempty'
        [void][IO.Directory]::CreateDirectory($out)
        [IO.File]::WriteAllText((Join-Path $out 'old.txt'), 'x')
        $env:OSM_WATCH_FAKE_MODE = 'natural'
        $null = & pwsh -NoProfile -File $watcher -RepoRoot $repo -OutputRoot $out -RunnerScript $fakeRunner 2>&1
        Assert ($LASTEXITCODE -ne 0) 'accepted a non-empty OutputRoot'
        Assert (@([IO.Directory]::GetFileSystemEntries($out)).Count -eq 1) 'runner started or files written'
    }
} finally {
    Stop-FixtureProcesses
    foreach ($n in 'OSM_WATCH_FAKE_MODE', 'OSM_WATCH_FAKE_PROJECT', 'OSM_WATCH_FAKE_MARKER') { [Environment]::SetEnvironmentVariable($n, $null) }
    $resolved = [IO.Path]::GetFullPath($root)
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    if (-not $resolved.StartsWith($temp, [StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -notlike 'osm-watch-test-*') { throw 'unsafe cleanup path' }
    if ([IO.Directory]::Exists($resolved)) { [IO.Directory]::Delete($resolved, $true) }
}
[Console]::WriteLine("Watch unity run offline: $executed executed, $($failed.Count) failed")
if ($failed.Count -gt 0) { exit 1 }
