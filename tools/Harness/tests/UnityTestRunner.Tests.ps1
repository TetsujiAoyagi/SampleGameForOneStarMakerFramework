param([string]$ResultPath = '', [string]$Filter = '')
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
. (Join-Path $repo 'tools/run-tests.ps1')

# policy は文字列だけで、runner は内部 process seam から返す観測値で検証する。
# 実 Unity を起動しないため、XML と log の境界条件を短い fixture で固定できる。
$failed = [Collections.Generic.List[string]]::new()
$executed = 0
$registered = [Collections.Generic.List[string]]::new()
$selected = [Collections.Generic.List[string]]::new()
$executedNames = [Collections.Generic.List[string]]::new()
function Assert($condition, [string]$message) { if (-not $condition) { throw $message } }
function Run([string]$name, [scriptblock]$body) {
    $script:registered.Add($name)
    if ($Filter -and $name -notlike "*$Filter*") { return }
    $script:selected.Add($name)
    $script:executed++
    $script:executedNames.Add($name)
    try { & $body; [Console]::WriteLine("PASS $name") }
    catch { $script:failed.Add("$name : $($_.Exception.Message)"); [Console]::Error.WriteLine("FAIL $name : $($_.Exception.Message)") }
}
function Xml([string]$rootResult, [string]$cases, [string]$total, [string]$passed, [string]$failedCount, [string]$skipped, [string]$inconclusive) {
    return "<test-run result='$rootResult' total='$total' passed='$passed' failed='$failedCount' skipped='$skipped' inconclusive='$inconclusive' start-time='start' end-time='end' duration='1.25'>$cases</test-run>"
}
function Case([string]$result, [string]$name, [string]$extra = '') {
    return "<test-case id='1' name='$name' fullname='Suite.$name' result='$result' $extra/>"
}
function Policy([AllowNull()][object]$xmlText, [AllowNull()][object]$logText = '', [AllowNull()][object]$processExit = 0, [string[]]$errors = @()) {
    return Get-UnityTestResult -XmlText $xmlText -LogText $logText -ProcessExitCode $processExit -OrchestrationFailure $errors
}
# 起動の seam が返す偽の handle（UnityProcess.psm1 の handle と同じ形）。WaitForExit が ExitAfter 回を超えて呼ばれたら終わる。
# OnWait は WaitForExit の度に呼ばれ、XML の書込みや時計を進める。WaitFailure は待ちの例外（終了を確かめられない）。
function New-FakeHandle {
    param([AllowNull()] $Id = $null, [AllowNull()] $StartedAt = 'now', [AllowNull()] $ExitCode = 0, [string]$WaitFailure = '', [scriptblock]$OnWait = $null, [int]$ExitAfter = 0)
    $h = [pscustomobject]@{ Id=$Id; StartedAt=$StartedAt; ExitCodeValue=$ExitCode; WaitFailure=$WaitFailure; OnWait=$OnWait; ExitAfter=$ExitAfter; Waits=0; Exited=$false }
    $h | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value {
        param([int]$Milliseconds)
        $this.Waits++
        if ($null -ne $this.OnWait) { & $this.OnWait $this }
        if ($this.WaitFailure) { throw $this.WaitFailure }
        if (-not $this.Exited -and $this.Waits -gt $this.ExitAfter) { $this.Exited = $true }
        return $this.Exited
    }
    $h | Add-Member -MemberType ScriptMethod -Name GetExitCode -Value { return [int]$this.ExitCodeValue }
    $h | Add-Member -MemberType ScriptMethod -Name KillTree -Value { }
    $h | Add-Member -MemberType ScriptMethod -Name ReadOutput -Value { return '' }
    $h | Add-Member -MemberType ScriptMethod -Name Close -Value { }
    return $h
}
$script:newHandle = ${function:New-FakeHandle}
function Starter([scriptblock]$invoker) {
    # 写す前の偽物（起動と待ちを 1 回で行い、結果の object を返す）を、起動の seam に写す。偽物は起動の時に
    # XML と log を書き、handle は最初の確認で終わる。結果の Failure は待ちの例外、偽物の例外は起動の失敗になる。
    $make = $script:newHandle
    return {
        param($binary, $argv, $cwd)
        $observed = & $invoker $binary $argv $cwd
        $id = if ($null -ne $observed.PSObject.Properties['Id']) { $observed.Id } else { $null }
        & $make -Id $id -StartedAt $observed.StartedAt -ExitCode $observed.ExitCode -WaitFailure ([string]$observed.Failure)
    }.GetNewClosure()
}
# 偽の slot。Enter の結果を選べ、返した理由・Unity の PID の更新を残す。OnExit は返した瞬間の確認に使う。
function New-FakeRunSlot([string]$Outcome = 'permitted', [string[]]$Failure = @(), [switch]$ThrowOnEnter) {
    $state = [pscustomobject]@{ Outcome=$Outcome; Failure=$Failure; ThrowOnEnter=[bool]$ThrowOnEnter; Enters=0; Exits=[Collections.Generic.List[string]]::new(); Updates=[Collections.Generic.List[object]]::new(); OnExit=$null }
    return @{
        State = $state
        Enter = { param($RecordPath, $Identity) $state.Enters++; if ($state.ThrowOnEnter) { throw 'fixture slot failure' }
            [pscustomobject]@{ Outcome=$state.Outcome; Failure=$state.Failure; Slot=$(if ($state.Outcome -ceq 'permitted') { $state } else { $null }) } }.GetNewClosure()
        Exit = { param($Slot, $Reason) $state.Exits.Add($Reason); if ($null -ne $state.OnExit) { & $state.OnExit $Reason } }.GetNewClosure()
        Update = { param($Slot, $UnityPid) $state.Updates.Add($UnityPid) }.GetNewClosure()
    }
}
function Capture-UnityTestRun([hashtable]$parameters) {
    # marker は Console.Out に直接書かれる。戻り値から文字列を組み立て直すテストでは書式を検証できない。
    $original = [Console]::Out
    $capture = [IO.StringWriter]::new()
    try {
        [Console]::SetOut($capture)
        $result = Invoke-UnityTestRun @parameters
    } finally {
        [Console]::SetOut($original)
        $stdout = $capture.ToString()
        $capture.Dispose()
    }
    return [pscustomobject]@{ Result=$result; Stdout=$stdout }
}
Run 'observation argv uses long path only for writer temporary path' {
    $short = 'C:\fixture\' + ('a' * 20) + '\observation.json'
    Assert ((Get-UnityObservationArgumentPath $short) -ceq $short) 'short observation path changed'
    $long = 'C:\fixture\' + ('a' * 180) + '\01234567-89ab-cdef-0123-456789abcdef\observation.json'
    if ([OperatingSystem]::IsWindows()) {
        Assert ((Get-UnityObservationArgumentPath $long) -ceq ('\\?\' + $long)) 'long observation path lacks Windows prefix'
    } else {
        Assert ((Get-UnityObservationArgumentPath $long) -ceq [IO.Path]::GetFullPath($long)) 'non-Windows observation path changed'
    }
}

$passedXml = Xml 'Passed' (Case 'Passed' 'A') '1' '1' '0' '0' '0'
# 成功例は leaf と root に加え、XML の任意時刻を観測値として残すことを確認する。
Run 'passed and observed fields' {
    $result = Policy $passedXml
    Assert ($result.status -ceq 'passed' -and $result.exitCode -eq 0 -and $result.counts.executed -eq 1) 'valid pass failed'
    Assert ($result.xmlDurationSeconds -eq 1.25 -and $result.xmlStartedAt -ceq 'start') 'XML timing lost'
}
# leaf の失敗は件数が正しくても run を失敗にする。
Run 'failed leaf and root' {
    $failedCase = "<test-case id='1' name='A' fullname='Suite.A' result='Failed'><failure><message>assertion failed</message></failure></test-case>"
    $result = Policy (Xml 'Failed' $failedCase '1' '0' '1' '0' '0')
    Assert ($result.status -ceq 'failed' -and $result.counts.failed -eq 1) 'failed leaf accepted'
    Assert ($result.cases[0].reason -ceq '') 'failure/message was mistaken for skip reason'
}
# 0 件と全 skip はどちらも実行した成功テストがない。緑の exit に寄せない。
Run 'zero and all skipped' {
    Assert ((Policy (Xml 'Passed' '' '0' '0' '0' '0' '0')).status -ceq 'failed') 'zero accepted'
    Assert ((Policy (Xml 'Passed' (Case 'Skipped' 'A' "label='Ignored'" ) '1' '0' '0' '1' '0')).status -ceq 'failed') 'all skipped accepted'
}
# skipped/ignored は executed に含めず、同じ id/fullname の leaf も順序どおり残す。
Run 'partial skip keeps order and duplicates' {
    $cases = (Case 'Passed' 'A') + "<test-case id='1' name='A' fullname='Suite.A' result='Skipped' label='Ignored'><reason><message>why</message></reason></test-case>"
    $result = Policy (Xml 'Passed' $cases '2' '1' '0' '1' '0')
    Assert ($result.status -ceq 'passed' -and $result.cases.Count -eq 2 -and $result.cases[1].reason -ceq 'why' -and $result.cases[1].label -ceq 'Ignored') 'skip or duplicate lost'
}
# Inconclusive は実行件数には入るが合格件数ではない。Passed 混在でも拒否する。
Run 'inconclusive alone and mixed' {
    Assert ((Policy (Xml 'Inconclusive' (Case 'Inconclusive' 'A') '1' '0' '0' '0' '1')).status -ceq 'failed') 'inconclusive alone accepted'
    $mix = (Case 'Passed' 'A') + (Case 'Inconclusive' 'B')
    Assert ((Policy (Xml 'Passed' $mix '2' '1' '0' '0' '1')).status -ceq 'failed') 'inconclusive mixed accepted'
}
# 未知値・欠落値は分類不能として count も未評価に戻す。
Run 'unknown or absent case result' {
    foreach ($value in @('Other','')) {
        $result = Policy (Xml 'Passed' (Case $value 'A') '1' '1' '0' '0' '0')
        Assert ($result.status -ceq 'failed' -and $null -eq $result.counts.total) 'unknown result accepted'
    }
}
# PowerShell の連想配列は大小文字を無視するため、許可された XML 値を全て厳密に検査する。
Run 'case result requires exact casing' {
    foreach ($value in @('passed','PASSED','pAssed','failed','FAILED','skipped','SKIPPED','inconclusive','INCONCLUSIVE')) {
        $result = Policy (Xml 'Passed' (Case $value 'A') '1' '1' '0' '0' '0')
        Assert ($result.status -ceq 'failed' -and $null -eq $result.counts.total) "case variant accepted: $value"
    }
    Assert ((Policy (Xml 'passed' (Case 'Passed' 'A') '1' '1' '0' '0' '0')).status -ceq 'failed') 'root casing accepted'
}
# suite setup 失敗などでは leaf が全て Passed でも root が Failed になり得る。
Run 'root failure with passed leaf' {
    Assert ((Policy (Xml 'Failed' (Case 'Passed' 'A') '1' '1' '0' '0' '0')).status -ceq 'failed') 'failed root accepted'
}
# root 属性の数字だけを信じると、欠落や leaf 集計との食い違いを合格させてしまう。
Run 'missing invalid and inconsistent counts' {
    foreach ($xmlText in @(
        (Xml 'Passed' (Case 'Passed' 'A') '' '1' '0' '0' '0'),
        (Xml 'Passed' (Case 'Passed' 'A') '-1' '1' '0' '0' '0'),
        (Xml 'Passed' (Case 'Passed' 'A') '2' '1' '0' '0' '0'),
        (Xml 'Passed' (Case 'Passed' 'A') '1' '0' '1' '0' '0')
    )) { Assert ((Policy $xmlText).status -ceq 'failed') 'bad count accepted' }
}
# 欠落・破損に加え、DTD 経由の外部実体を読まずに失敗とする。
Run 'missing malformed and unsafe XML' {
    foreach ($xmlText in @($null, '<test-run>', '<other/>', '<!DOCTYPE test-run [<!ENTITY x SYSTEM "file:///C:/Windows/win.ini">]><test-run/>')) {
        Assert ((Policy $xmlText).status -ceq 'failed') 'missing or unsafe XML accepted'
    }
}
# XML が成功でも CS 診断があれば拒否する。既存診断と同じ大小文字無視の部分一致を守る。
Run 'compile error and missing log' {
    $result = Policy $passedXml 'error CS1234: bad'
    Assert ($result.status -ceq 'failed' -and $result.compileErrors.Count -eq 1) 'compile error accepted'
    $variant = Policy $passedXml 'prefix ERROR cs4321: bad suffix'
    Assert ($variant.status -ceq 'failed' -and $variant.compileErrors.Count -eq 1) 'case-insensitive substring compile error accepted'
    Assert ((Policy $passedXml $null).status -ceq 'failed') 'missing log accepted'
}
# Windows のアクセス違反は完成 XML がある時だけ候補に残し、その他の非 0 や未取得は失敗。
Run 'access violation and other process exits' {
    foreach ($code in @(-1073741819, 3221225477)) { Assert ((Policy $passedXml '' $code).status -ceq 'passed') 'access violation XML rejected' }
    Assert ((Policy $passedXml '' 2).status -ceq 'failed') 'other exit accepted'
    Assert ((Policy $passedXml '' $null).status -ceq 'failed') 'unknown exit accepted'
    Assert ((Policy $passedXml '' 0 @('start failed')).status -ceq 'failed') 'orchestration failure accepted'
}

# runner fixture は空白を含む project・Unity・出力先を temp に作る。
# process seam が XML/log と観測値を返すため、本番 Editor の所有状態に触れない。
$root = Join-Path ([IO.Path]::GetTempPath()) ("osm-h2a-test-" + [guid]::NewGuid())
try {
    [void][IO.Directory]::CreateDirectory($root)
    $project = Join-Path $root 'project with space/unity'
    [void][IO.Directory]::CreateDirectory((Join-Path $project 'ProjectSettings'))
    # 起動前検査は repo のルートで git と tools/path-budget.json を読む。fixture も同じ形にする。
    # R は fixture のルートが許す最大値（ルート + R = 259）にし、temp の場所でテストの成否を変えない。
    $fixtureRepo = Split-Path -Parent $project
    & git -C $fixtureRepo init --quiet
    if ($LASTEXITCODE -ne 0) { throw 'fixture の git init に失敗した' }
    & git -C $fixtureRepo config core.longpaths true
    $fixtureRootLength = Get-PathBudgetRootLength $fixtureRepo
    $script:fixtureR = 259 - $fixtureRootLength
    if ($script:fixtureR -lt 61) { throw "temp が深すぎて path 予算の fixture を作れない: $fixtureRepo" }
    $budgetPath = Join-Path $fixtureRepo 'tools/path-budget.json'
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $budgetPath))
    function Set-FixtureBudget([int]$MaxLength) {
        [IO.File]::WriteAllText($budgetPath, (ConvertTo-Json -InputObject ([ordered]@{ schemaVersion=1; maxRepoRelativePathLength=$MaxLength; vendorAllowlist=@() }) -Compress))
    }
    Set-FixtureBudget $script:fixtureR
    [IO.File]::WriteAllText((Join-Path $project 'ProjectSettings/ProjectVersion.txt'), 'm_EditorVersion: 6000.6.0f1')
    $settingsPath = Join-Path $project 'ProjectSettings/EditorSettings.asset'
    $script:settingsOriginal = "EditorSettings:`n  m_EnterPlayModeOptionsEnabled: 1`n  m_EnterPlayModeOptions: 1`n  m_SerializeInlineMappingsOnOneLine: 1`n  m_SomeOtherSetting: 7`n"
    $script:settingsDrift = "EditorSettings:`n  m_EnterPlayModeOptionsEnabled: 1`n  m_EnterPlayModeOptions: 1`n  m_SomeOtherSetting: 7`n  m_UseLegacyHierarchy: 0`n"
    [IO.File]::WriteAllText($settingsPath, $script:settingsOriginal)
    $exe = Join-Path $root 'Unity Folder/Unity.exe'
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $exe))
    [IO.File]::WriteAllText($exe, 'fixture')
    $outputRoot = Join-Path $root 'output with space'
    $fake = {
        param($binary, $argv, $cwd)
        $xmlPath = $argv[[array]::IndexOf($argv, '-testResults') + 1]
        $logPath = $argv[[array]::IndexOf($argv, '-logFile') + 1]
        [IO.File]::WriteAllText($xmlPath, $passedXml)
        [IO.File]::WriteAllText($logPath, 'fixture log')
        return [pscustomobject]@{ StartedAt='2026-01-01T00:00:00Z'; EndedAt='2026-01-01T00:00:01Z'; DurationMs=1000; ExitCode=0; Failure='' }
    }
    # 実際に出た marker の一行を捕捉し、prefix、空白一つ、絶対 path の行末までを検査する。
    # step 本体では argv の空白、未知の Unity 内観測、raw log の合成 hash を照合する。
    Run 'process seam, argv with spaces, step schema and hash' {
        $captured = Capture-UnityTestRun @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot; Filter='A B'; ProcessStarter=(Starter $fake); RunSlot=(New-FakeRunSlot) }
        $result = $captured.Result
        $step = Get-Content $result.StepPath -Raw | ConvertFrom-Json
        $markerLines = [regex]::Split($captured.Stdout, "`r?`n")
        Assert ($markerLines.Count -eq 2 -and $markerLines[1] -ceq '' -and $markerLines[0] -ceq "UNITY_TEST_RESULT $($result.StepPath)" -and [IO.Path]::IsPathFullyQualified($result.StepPath)) 'actual marker format or absolute path'
        Assert ($result.ExitCode -eq 0 -and $step.status -ceq 'passed' -and $step.recordKind -ceq 'unity-test-step') 'step did not pass'
        Assert ($step.argv[[array]::IndexOf($step.argv, '-projectPath') + 1] -ceq $project -and $step.argv[[array]::IndexOf($step.argv, '-testFilter') + 1] -ceq 'A B') 'arguments lost spaces'
        Assert ($step.unity.requestedVersion -ceq '6000.6.0f1' -and $step.unity.executablePath -ceq $exe -and $step.timing.loadedAssemblies.status -ceq 'unknown') 'identity or unknown observations lost'
        Assert ($step.logs.Count -eq 2 -and $step.logHash -cmatch '^[0-9a-f]{64}$' -and $step.process.exitCode -eq 0 -and $step.durationMs -ge 0) 'evidence or timing lost'
        $hashes = @($step.logs | ForEach-Object { [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes((Join-Path (Split-Path $result.StepPath) $_)))) })
        $expected = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes([string]::Join('|', $hashes)))).ToLowerInvariant()
        Assert ($step.logHash -ceq $expected) 'logHash algorithm'
    }
    # 空 filter は -testFilter を渡さず、graphics 指定時は -nographics を外す。
    Run 'empty filter and graphics switch' {
        $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -WithGraphics $true -ProcessStarter (Starter $fake) -RunSlot (New-FakeRunSlot)
        $step = Get-Content $result.StepPath -Raw | ConvertFrom-Json
        Assert ($step.argv -notcontains '-testFilter' -and $step.argv -notcontains '-nographics' -and $step.withGraphics) 'default filter or graphics'
    }
    # UnityExe を指定しない場合、ProjectVersion の要求版から executable を解決する。
    Run 'ProjectVersion resolves UnityRoot' {
        $editor = Join-Path $root 'Unity installs/6000.6.0f1/Editor/Unity.exe'
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $editor))
        [IO.File]::WriteAllText($editor, 'fixture')
        $result = Invoke-UnityTestRun -ProjectPath $project -UnityRoot (Join-Path $root 'Unity installs') -OutputRoot $outputRoot -ProcessStarter (Starter $fake) -RunSlot (New-FakeRunSlot)
        $step = Get-Content $result.StepPath -Raw | ConvertFrom-Json
        Assert ($result.ExitCode -eq 0 -and $step.unity.executablePath -ceq $editor) 'ProjectVersion did not resolve UnityRoot'
    }
    # process が exit 0 でも raw 証拠が両方欠ければ失敗 step を保存し、空 hash を明示する。
    Run 'missing XML and log create failed step' {
        $silent = { param($binary, $argv, $cwd) [pscustomobject]@{ StartedAt='now'; EndedAt='later'; DurationMs=1; ExitCode=0; Failure='' } }
        $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter (Starter $silent) -RunSlot (New-FakeRunSlot)
        $step = Get-Content $result.StepPath -Raw | ConvertFrom-Json
        Assert ($result.ExitCode -eq 1 -and $step.counts.total -eq $null -and $step.logs.Count -eq 0) 'missing files were accepted'
        $emptyHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes(''))).ToLowerInvariant()
        Assert ($step.logHash -ceq $emptyHash) 'empty log hash'
    }
    # 起動失敗は startedAt=null のまま確定し、正常 process のふりをしない。
    Run 'start failure records failed step' {
        $throwing = { param($binary, $argv, $cwd) throw 'fixture start failure' }
        $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter (Starter $throwing) -RunSlot (New-FakeRunSlot)
        $step = Get-Content $result.StepPath -Raw | ConvertFrom-Json
        Assert ($result.ExitCode -eq 1 -and $step.process.startedAt -eq $null -and $step.failure.Count -gt 0) 'start failure lost'
    }
    # 保持中の lock は人間 Editor の可能性があるため、seam を呼ぶ前に拒否する。
    Run 'held lock refuses process' {
        $temp = Join-Path $project 'Temp'
        [void][IO.Directory]::CreateDirectory($temp)
        $lock = Join-Path $temp 'UnityLockfile'
        $stream = [IO.File]::Open($lock, [IO.FileMode]::Create, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        try {
            $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter (Starter $fake) -RunSlot (New-FakeRunSlot)
            $step = Get-Content $result.StepPath -Raw | ConvertFrom-Json
            Assert ($result.ExitCode -eq 1 -and $step.process.startedAt -eq $null) 'held lock did not refuse'
        } finally { $stream.Dispose(); [IO.File]::Delete($lock) }
    }
    # root 確保前の失敗には step の置き場所がない。marker も出さない。
    Run 'output creation failure has no step' {
        $blocked = Join-Path $root 'blocked'
        [IO.File]::WriteAllText($blocked, 'file')
        $captured = Capture-UnityTestRun @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$blocked; ProcessStarter=(Starter $fake); RunSlot=(New-FakeRunSlot) }
        Assert ($captured.Result.ExitCode -eq 1 -and $null -eq $captured.Result.StepPath -and $captured.Stdout -ceq '') 'output failure created step or marker'
    }
    # 同じ GUID と既存 step を再利用すると過去の証拠が今回の実行に混ざる。
    Run 'existing GUID and step refuse overwrite' {
        $id = [guid]::NewGuid()
        $first = New-UnityTestOutput -OutputRoot $outputRoot -InvocationId $id
        $rejected = $false
        try { [void](New-UnityTestOutput -OutputRoot $outputRoot -InvocationId $id) } catch { $rejected = $true }
        Assert $rejected 'existing GUID reused'
        [IO.File]::WriteAllText($first.StepPath, 'original')
        $rejected = $false
        try { [void](Save-UnityTestStep -Output $first -Step @{status='passed'}) } catch { $rejected = $true }
        Assert ($rejected -and [IO.File]::ReadAllText($first.StepPath) -ceq 'original') 'step overwritten'
    }
    # XML/log が揃っても step 保存に失敗すれば成功 marker を出さない。
    Run 'runner step save failure exits one' {
        $intercept = {
            param($binary, $argv, $cwd)
            $xmlPath = $argv[[array]::IndexOf($argv, '-testResults') + 1]
            [IO.File]::WriteAllText($xmlPath, $passedXml)
            [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-logFile') + 1], 'log')
            [IO.File]::WriteAllText((Join-Path (Split-Path $xmlPath) 'step.json'), 'occupied')
            return [pscustomobject]@{ StartedAt='now'; EndedAt='later'; DurationMs=1; ExitCode=0; Failure='' }
        }
        $captured = Capture-UnityTestRun @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot; ProcessStarter=(Starter $intercept); RunSlot=(New-FakeRunSlot) }
        Assert ($captured.Result.ExitCode -eq 1 -and $null -eq $captured.Result.StepPath -and $captured.Stdout -ceq '') 'step save failure passed or emitted marker'
    }
    # --- 起動前の path 予算検査。違反は process seam を 1 回も呼ばずに path-budget の failed step になる。
    $script:seamCalls = 0
    # 観測ありの step は process.id を要求するので、起動の seam は PID も返す。
    $counting = { param($binary, $argv, $cwd) $script:seamCalls++; $observed = & $fake $binary $argv $cwd; $observed | Add-Member -NotePropertyName Id -NotePropertyValue 1234; $observed }
    function Invoke-Counted([hashtable]$parameters) {
        $script:seamCalls = 0
        $parameters.ProcessStarter = Starter $counting
        if (-not $parameters.ContainsKey('RunSlot')) { $parameters.RunSlot = New-FakeRunSlot }
        $result = Invoke-UnityTestRun @parameters
        $step = if ($result.StepPath) { Get-Content $result.StepPath -Raw | ConvertFrom-Json } else { $null }
        return [pscustomobject]@{ Result=$result; Step=$step; Calls=$script:seamCalls }
    }
    function Assert-BudgetRefused($run, [string]$pattern, [string]$message) {
        Assert ($run.Calls -eq 0 -and $run.Result.ExitCode -eq 1) "$message : process was started"
        Assert ($run.Step.name -ceq 'path-budget' -and $run.Step.status -ceq 'failed' -and @($run.Step.failure | Where-Object { $_ -match $pattern }).Count -gt 0) "$message : reason missing $(@($run.Step.failure) -join ' / ')"
    }
    # 予算内の deep な出力先を作る。ルートの temp の長さに依存せず、目標の長さちょうどにする。
    function New-OutputRootOfLength([int]$length) {
        $base = Join-Path $root 'deep'
        $name = 'o' * ($length - $base.Length - 1)
        if ($name.Length -lt 1 -or $name.Length -gt 200) { throw "長さ $length の出力先を作れない: $base" }
        return Join-Path $base $name
    }
    $guidLength = [guid]::Empty.ToString().Length
    Run 'path budget: root + R = 259 starts and 260 refuses' {
        Set-FixtureBudget $script:fixtureR
        $run = Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot }
        Assert ($run.Calls -eq 1 -and $run.Result.ExitCode -eq 0 -and $run.Step.name -ceq 'unity-tests') 'root at budget was refused'
        try {
            Set-FixtureBudget ($script:fixtureR + 1)
            Assert-BudgetRefused (Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot }) 'ルートが path 予算を超えて' 'root over budget'
        } finally { Set-FixtureBudget $script:fixtureR }
    }
    Run 'path budget: untracked file of R + 1 refuses' {
        # fixture 自身の file（ProjectSettings など）は収まり、追加した 1 file だけが超える長さにする。
        $small = 60
        $name = 'unity/' + ('u' * ($small + 1 - 'unity/'.Length - 4)) + '.txt'
        $file = Join-Path $fixtureRepo $name
        [IO.File]::WriteAllText($file, 'x')
        try {
            Set-FixtureBudget $small
            Assert-BudgetRefused (Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot }) ([regex]::Escape($name) + '.*' + ($small + 1) + ' 文字') 'untracked over budget'
        } finally { [IO.File]::Delete($file); Set-FixtureBudget $script:fixtureR }
    }
    Run 'path budget: output path 259 starts and 260 refuses' {
        # 観測なしで最長になるのは順番待ちの記録の一時 file <OutputRoot>\<GUID>\run-slot.json.tmp（results.xml より長い）。
        $tail = 1 + $guidLength + 1 + 'run-slot.json.tmp'.Length
        $run = Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=(New-OutputRootOfLength (259 - $tail)) }
        Assert ($run.Calls -eq 1 -and $run.Result.ExitCode -eq 0 -and $run.Step.name -ceq 'unity-tests') 'output of 259 was refused'
        Assert-BudgetRefused (Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=(New-OutputRootOfLength (260 - $tail)) }) 'run-slot\.json\.tmp（260 文字）' 'output of 260'
    }
    # 順番待ちの記録（run-slot.json と一時 file）も起動前の path 予算に入る。results.xml が収まり、記録だけが超える長さで止まる。
    # path 予算は slot を取る前に判定するので、超えた run は slot の順番にも並ばない。
    Run 'path-budget-includes-run-slot-record' {
        $probe = [pscustomobject]@{ Directory='C:\o\g'; XmlPath='C:\o\g\results.xml'; LogPath='C:\o\g\unity.log'; StepPath='C:\o\g\step.json'; ProgressPath='p'; ObservationPath='q' }
        $paths = @(Get-UnityTestOutputPaths $probe $false)
        Assert ($paths -contains 'C:\o\g\run-slot.json' -and $paths -contains 'C:\o\g\run-slot.json.tmp') "record paths missing: $($paths -join ', ')"
        $tail = 1 + $guidLength + 1 + 'run-slot.json'.Length
        $slot = New-FakeRunSlot
        $run = Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=(New-OutputRootOfLength (260 - $tail)); RunSlot=$slot }
        Assert-BudgetRefused $run 'run-slot\.json（260 文字）' 'record of 260'
        Assert ($slot.State.Enters -eq 0) 'slot was entered before the path budget refused'
    }
    Run 'path budget: observed run measures the writer temporary file' {
        # 観測ありでは <OutputRoot>\<GUID>\observation-progress.json.<32 桁>.tmp が最長。XML は収まる長さで試す。
        $tail = 1 + $guidLength + 1 + 'observation-progress.json'.Length + 1 + 32 + 4
        $fits = Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=(New-OutputRootOfLength (259 - $tail)); ObserveUnity=$true }
        Assert ($fits.Calls -eq 1 -and $fits.Step.name -ceq 'unity-tests') 'observed temporary of 259 was refused'
        Assert-BudgetRefused (Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=(New-OutputRootOfLength (260 - $tail)); ObserveUnity=$true }) 'observation-progress\.json\.0{32}\.tmp（260 文字）' 'observed temporary of 260'
        [IO.File]::WriteAllText($settingsPath, $script:settingsOriginal)
    }
    Run 'path budget: missing or invalid budget refuses' {
        try {
            [IO.File]::Delete($budgetPath)
            Assert-BudgetRefused (Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot }) '正本がありません' 'missing budget'
            foreach ($text in @('{', '{"schemaVersion":1,"maxRepoRelativePathLength":"40","vendorAllowlist":[]}', '{"schemaVersion":1,"maxRepoRelativePathLength":40,"vendorAllowlist":["unity/Assets/"]}')) {
                [IO.File]::WriteAllText($budgetPath, $text)
                Assert-BudgetRefused (Invoke-Counted @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot }) 'path 予算|maxRepoRelativePathLength|vendorAllowlist' "invalid budget $text"
            }
        } finally { Set-FixtureBudget $script:fixtureR }
    }
    Run 'path budget: non-git root refuses' {
        $loose = Join-Path $root 'loose/unity'
        [void][IO.Directory]::CreateDirectory((Join-Path $loose 'ProjectSettings'))
        [IO.File]::WriteAllText((Join-Path $loose 'ProjectSettings/ProjectVersion.txt'), 'm_EditorVersion: 6000.6.0f1')
        [void][IO.Directory]::CreateDirectory((Join-Path $root 'loose/tools'))
        [IO.File]::Copy($budgetPath, (Join-Path $root 'loose/tools/path-budget.json'))
        Assert-BudgetRefused (Invoke-Counted @{ ProjectPath=$loose; UnityExe=$exe; OutputRoot=$outputRoot }) 'git' 'non-git root'
    }
    # 観測runnerの終了後だけ、同GUIDの復旧記録と二行差分を照合して取得前bytesを戻す。
    Run 'observed runner restores only known EditorSettings serialization drift' {
        [IO.File]::WriteAllText($settingsPath, $script:settingsOriginal)
        $before = [IO.File]::ReadAllBytes($settingsPath)
        $driftProcess = {
            param($binary, $argv, $cwd)
            $projectArg = $argv[[array]::IndexOf($argv, '-projectPath') + 1]
            $obs = $argv[[array]::IndexOf($argv, '-osmTestObservation') + 1]
            $id = $argv[[array]::IndexOf($argv, '-osmTestInvocation') + 1]
            [IO.File]::WriteAllText((Join-Path $projectArg 'ProjectSettings/EditorSettings.asset'), $script:settingsDrift)
            $record = [ordered]@{invocationId=$id;projectPath=$projectArg;enterPlayModeOptionsEnabled=$true;restored=$true;enterPlayModeOptions=1}
            [IO.File]::WriteAllText((Join-Path (Split-Path $obs) 'reload-settings.json'), (ConvertTo-Json -InputObject $record -Compress))
            return [pscustomobject]@{Id=1234;StartedAt='now';EndedAt='later';DurationMs=1;ExitCode=0;Failure=''}
        }
        $captured = Capture-UnityTestRun @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot; ObserveUnity=$true; ProcessStarter=(Starter $driftProcess); RunSlot=(New-FakeRunSlot) }
        $after = [IO.File]::ReadAllBytes($settingsPath)
        Assert ([Linq.Enumerable]::SequenceEqual([byte[]]$before, [byte[]]$after)) 'known drift was not restored byte-for-byte'
        Assert ($captured.Stdout -match 'OSM_EDITOR_SETTINGS beforeSha256=[0-9a-f]{64} afterSha256=[0-9a-f]{64} restoreSha256=[0-9a-f]{64} status=restored') 'cleanup hash observation missing'
        Assert ($captured.Result.ExitCode -eq 1) 'missing observation sidecar was promoted to success'
    }
    # PID取得後のwait例外はprocess終端ではない。同じprivate復旧recordでもassetを戻さない。
    Run 'unconfirmed Unity termination preserves EditorSettings drift' {
        [IO.File]::WriteAllText($settingsPath, $script:settingsOriginal)
        $unknownExit = {
            param($binary, $argv, $cwd)
            $projectArg = $argv[[array]::IndexOf($argv, '-projectPath') + 1]
            $obs = $argv[[array]::IndexOf($argv, '-osmTestObservation') + 1]
            $id = $argv[[array]::IndexOf($argv, '-osmTestInvocation') + 1]
            [IO.File]::WriteAllText((Join-Path $projectArg 'ProjectSettings/EditorSettings.asset'), $script:settingsDrift)
            $record = [ordered]@{invocationId=$id;projectPath=$projectArg;enterPlayModeOptionsEnabled=$true;restored=$true;enterPlayModeOptions=1}
            [IO.File]::WriteAllText((Join-Path (Split-Path $obs) 'reload-settings.json'), (ConvertTo-Json -InputObject $record -Compress))
            return [pscustomobject]@{Id=1234;StartedAt='started';EndedAt='catch-time';DurationMs=1;ExitCode=$null;Failure='wait failure; process termination is unknown'}
        }
        try {
            $captured = Capture-UnityTestRun @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot; ObserveUnity=$true; ProcessStarter=(Starter $unknownExit); RunSlot=(New-FakeRunSlot) }
            $step = [IO.File]::ReadAllText($captured.Result.StepPath) | ConvertFrom-Json
            Assert ([IO.File]::ReadAllText($settingsPath) -ceq $script:settingsDrift) 'unknown exit restored asset'
            Assert ($captured.Result.ExitCode -eq 1 -and $step.status -ceq 'failed' -and $null -eq $step.process.exitCode) 'unknown exit promoted to success'
            Assert ($captured.Stdout -match 'OSM_EDITOR_SETTINGS beforeSha256=[0-9a-f]{64} afterSha256=[0-9a-f]{64} restoreSha256=[0-9a-f]{64} status=rejected reason=termination-unconfirmed') 'unknown exit hashes/reason missing'
            Assert ($step.failure -match '終了値を確認できず') 'unknown exit reason missing from raw step'
        } finally { [IO.File]::WriteAllText($settingsPath, $script:settingsOriginal) }
    }
    # 未知差・別identity・復旧未完了は元bytesで上書きせず、failedとして残す。
    Run 'observed cleanup rejects unknown drift and invalid recovery identity' {
        $before = [Text.UTF8Encoding]::new($false).GetBytes($script:settingsOriginal)
        $id = [Guid]::NewGuid().ToString()
        $recordPath = Join-Path $root 'reload-settings-fixture.json'
        $valid = [ordered]@{invocationId=$id;projectPath=$project;enterPlayModeOptionsEnabled=$true;restored=$true;enterPlayModeOptions=1}
        foreach ($case in @('unknown','invocation','project','unfinished')) {
            $record = [ordered]@{}; foreach ($key in $valid.Keys) { $record[$key] = $valid[$key] }
            $afterText = $script:settingsDrift
            switch ($case) {
                'unknown' { $afterText = $afterText.Replace('m_SomeOtherSetting: 7','m_SomeOtherSetting: 8') }
                'invocation' { $record.invocationId = [Guid]::NewGuid().ToString() }
                'project' { $record.projectPath = 'C:\other\unity' }
                'unfinished' { $record.restored = $false }
            }
            [IO.File]::WriteAllText($settingsPath, $afterText)
            [IO.File]::WriteAllText($recordPath, (ConvertTo-Json -InputObject $record -Compress))
            $result = Complete-ObservedEditorSettings $settingsPath $before $recordPath $id $project $true
            Assert ($result.Status -ceq 'rejected' -and $result.Failure -and [IO.File]::ReadAllText($settingsPath) -ceq $afterText) "$case was restored or accepted"
        }
        [IO.File]::WriteAllText($settingsPath, $script:settingsOriginal)
    }
    # --- PC 全体の順番待ち（slot）との接続 ---------------------------------------
    # 起動の許可を得られない run は Unity を起動せず、path 予算と同じ形の preflight の step を残す。
    Run 'slot-timeout-writes-preflight-step' {
        $cases = @(
            @{ slot=(New-FakeRunSlot 'timeout' @('run-slot-timeout', '起動の許可を 240 分待ちました。最後に待っていた相手: lock を持たない Unity（PID 4242、runTests）')); code='run-slot-timeout'; detail='PID 4242' },
            @{ slot=(New-FakeRunSlot 'config-invalid' @('run-slot-config-invalid', 'config.json が不正です: maxRuns は 1 か 2 です')); code='run-slot-config-invalid'; detail='maxRuns' },
            @{ slot=(New-FakeRunSlot 'unavailable' @('run-slot-unavailable', 'slot の置き場を使えません')); code='run-slot-unavailable'; detail='置き場' },
            @{ slot=(New-FakeRunSlot -ThrowOnEnter); code='run-slot-unavailable'; detail='fixture slot failure' })
        foreach ($case in $cases) {
            $script:seamCalls = 0
            $captured = Capture-UnityTestRun @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot; ProcessStarter=(Starter $counting); RunSlot=$case.slot }
            $result = $captured.Result
            $step = Get-Content $result.StepPath -Raw | ConvertFrom-Json
            Assert ($script:seamCalls -eq 0) "$($case.code): Unity was started"
            Assert ($result.ExitCode -eq 1 -and $step.name -ceq 'run-slot' -and $step.kind -ceq 'preflight' -and $step.status -ceq 'failed' -and $step.exitCode -eq 1) "$($case.code): step $($step.name)/$($step.kind)/$($step.status)"
            Assert (@($step.failure)[0] -ceq $case.code -and (@($step.failure) -join ' ').Contains($case.detail)) "$($case.code): failure $(@($step.failure) -join ' / ')"
            $keys = @($step.PSObject.Properties.Name) -join ','
            Assert ($keys -ceq 'schemaVersion,recordKind,invocationId,name,kind,status,exitCode,failure,argv,cwd,projectPath,platform,filter,durationMs') "$($case.code): keys $keys"
            Assert (@([IO.Directory]::GetFiles((Split-Path $result.StepPath), 'step*.json')).Count -eq 1 -and $captured.Stdout -ceq "UNITY_TEST_RESULT $($result.StepPath)$([Environment]::NewLine)") "$($case.code): marker or extra step"
            Assert ($case.slot.State.Exits.Count -eq 0) "$($case.code): a slot that was not given was returned"
        }
        # 待ちの上限は module の定数で、公開 CLI に引数を足さない。
        $parameters = @((Get-Command (Join-Path $repo 'tools/run-tests.ps1')).Parameters.Keys | Where-Object { [Management.Automation.Cmdlet]::CommonParameters -notcontains $_ -and [Management.Automation.Cmdlet]::OptionalCommonParameters -notcontains $_ })
        Assert (($parameters -join ',') -ceq 'Filter,Platform,UnityRoot,UnityExe,WithGraphics,ObserveUnity,OutputRoot') "CLI parameters $($parameters -join ',')"
    }
    # slot は Unity の起動の前と、Unity が生きていて XML が未完成の間は持ち、終了を確かめた後（step の保存の前）に 1 回だけ返す。
    # 起動の seam の例外、project lock の拒否、step の保存の失敗の経路でも返す。
    Run 'slot-is-released-after-unity-on-every-path' {
        $script:probeSlot = New-FakeRunSlot
        $script:observedExits = [Collections.Generic.List[string]]::new()
        $script:stepAtRelease = $null
        $script:probeSlot.State.OnExit = { param($reason) $script:stepAtRelease = [IO.File]::Exists($script:probeStep) }
        $script:probeStep = $null
        $alive = {
            param($binary, $argv, $cwd)
            $xmlPath = $argv[[array]::IndexOf($argv, '-testResults') + 1]
            $script:probeStep = Join-Path (Split-Path $xmlPath) 'step.json'
            $script:observedExits.Add("start:$($script:probeSlot.State.Exits.Count)")
            [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-logFile') + 1], 'log')
            $script:probeXml = $xmlPath
            # 4 回目の確認で終わる（5 回目は終了の後に終了コードを読む前の確認）。3 回目までは生きていて、3 回目の確認の中で XML を書く。
            & $script:newHandle -Id 99 -ExitAfter 3 -OnWait { param($h)
                $script:observedExits.Add("wait$($h.Waits):$($script:probeSlot.State.Exits.Count)")
                if ($h.Waits -eq 3) { [IO.File]::WriteAllText($script:probeXml, $passedXml) } }
        }
        $fixed = { [DateTimeOffset]::Parse('2026-01-01T00:00:00Z') }
        $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter $alive -RunSlot $script:probeSlot -Now $fixed
        $step = Get-Content $result.StepPath -Raw | ConvertFrom-Json
        Assert ($result.ExitCode -eq 0 -and $step.status -ceq 'passed' -and $step.process.exitCode -eq 0) "step $($step.status)"
        Assert (($script:observedExits -join ',') -ceq 'start:0,wait1:0,wait2:0,wait3:0,wait4:0,wait5:0') "slot returned while Unity was alive: $($script:observedExits -join ',')"
        Assert (($script:probeSlot.State.Exits -join ',') -ceq 'unity-exited' -and $script:stepAtRelease -eq $false) "release $($script:probeSlot.State.Exits -join ',') stepAtRelease=$($script:stepAtRelease)"
        Assert ((@($script:probeSlot.State.Updates) -join ',') -ceq '99') "unity pid not recorded: $(@($script:probeSlot.State.Updates) -join ',')"

        $throwing = New-FakeRunSlot
        $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter { param($b, $a, $c) throw 'fixture start failure' } -RunSlot $throwing
        Assert ($result.ExitCode -eq 1 -and ($throwing.State.Exits -join ',') -ceq 'not-launched') "start failure release: $($throwing.State.Exits -join ',')"

        $temp = Join-Path $project 'Temp'
        [void][IO.Directory]::CreateDirectory($temp)
        $lock = Join-Path $temp 'UnityLockfile'
        $stream = [IO.File]::Open($lock, [IO.FileMode]::Create, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        try {
            $locked = New-FakeRunSlot
            $script:seamCalls = 0
            $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter (Starter $counting) -RunSlot $locked
            Assert ($result.ExitCode -eq 1 -and $script:seamCalls -eq 0 -and ($locked.State.Exits -join ',') -ceq 'not-launched') "project lock release: $($locked.State.Exits -join ',')"
        } finally { $stream.Dispose(); [IO.File]::Delete($lock) }

        $occupied = New-FakeRunSlot
        $intercept = {
            param($binary, $argv, $cwd)
            $xmlPath = $argv[[array]::IndexOf($argv, '-testResults') + 1]
            [IO.File]::WriteAllText($xmlPath, $passedXml)
            [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-logFile') + 1], 'log')
            [IO.File]::WriteAllText((Join-Path (Split-Path $xmlPath) 'step.json'), 'occupied')
            return [pscustomobject]@{ StartedAt='now'; EndedAt='later'; DurationMs=1; ExitCode=0; Failure='' }
        }
        $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter (Starter $intercept) -RunSlot $occupied
        Assert ($result.ExitCode -eq 1 -and $null -eq $result.StepPath -and ($occupied.State.Exits -join ',') -ceq 'unity-exited') "step save failure release: $($occupied.State.Exits -join ',')"
    }
    # results.xml の完成を最初に見てから 120 秒を過ぎても Unity が終わらなければ、終了を待ち続けたまま slot を返す。
    # 119 秒の時点では持ち、完成の前は時計をいくら進めても返さない。終わった後の step の決め方は変わらない。
    Run 'slot-is-released-after-xml-grace' {
        $script:t0 = [DateTimeOffset]::Parse('2026-01-01T00:00:00Z')
        $script:fakeNow = $script:t0
        $now = { $script:fakeNow }
        $script:probeSlot = New-FakeRunSlot
        $script:observedExits = [Collections.Generic.List[string]]::new()
        $script:graceHandle = $null
        $starter = {
            param($binary, $argv, $cwd)
            $script:probeXml = $argv[[array]::IndexOf($argv, '-testResults') + 1]
            [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-logFile') + 1], 'log')
            $script:graceHandle = & $script:newHandle -Id 7 -ExitAfter 6 -OnWait { param($h)
                $script:observedExits.Add("$($h.Waits)@$([int]($script:fakeNow - $script:t0).TotalSeconds):$($script:probeSlot.State.Exits -join '+')")
                switch ($h.Waits) {
                    1 { [IO.File]::WriteAllText($script:probeXml, $passedXml) }   # 完成を最初に見るのは t0
                    2 { $script:fakeNow = $script:t0.AddSeconds(119) }
                    3 { $script:fakeNow = $script:t0.AddSeconds(121) }
                } }
            $script:graceHandle
        }
        $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter $starter -RunSlot $script:probeSlot -Now $now
        $step = Get-Content $result.StepPath -Raw | ConvertFrom-Json
        Assert (($script:observedExits -join ',') -ceq '1@0:,2@0:,3@119:,4@121:xml-grace,5@121:xml-grace,6@121:xml-grace,7@121:xml-grace,8@121:xml-grace') "release timing $($script:observedExits -join ',')"
        Assert (($script:probeSlot.State.Exits -join ',') -ceq 'xml-grace') "released twice or not at all: $($script:probeSlot.State.Exits -join ',')"
        Assert ($result.ExitCode -eq 0 -and $step.status -ceq 'passed' -and $step.process.exitCode -eq 0 -and $script:graceHandle.Waits -eq 8) "step $($step.status) waits $($script:graceHandle.Waits)"

        # 完成の前は 10 時間ずつ進めても返さない。完成して 120 秒の前に終われば、終了の後に返す。
        $script:fakeNow = $script:t0
        $script:probeSlot = New-FakeRunSlot
        $script:observedExits = [Collections.Generic.List[string]]::new()
        $slow = {
            param($binary, $argv, $cwd)
            $script:probeXml = $argv[[array]::IndexOf($argv, '-testResults') + 1]
            [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-logFile') + 1], 'log')
            & $script:newHandle -Id 8 -ExitAfter 5 -OnWait { param($h)
                $script:observedExits.Add("$($h.Waits):$($script:probeSlot.State.Exits -join '+')")
                $script:fakeNow = $script:fakeNow.AddHours(10)
                if ($h.Waits -eq 5) { [IO.File]::WriteAllText($script:probeXml, $passedXml) } }
        }
        $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter $slow -RunSlot $script:probeSlot -Now $now
        Assert (($script:observedExits -join ',') -ceq '1:,2:,3:,4:,5:,6:,7:') "released before the XML: $($script:observedExits -join ',')"
        Assert (($script:probeSlot.State.Exits -join ',') -ceq 'unity-exited' -and $result.ExitCode -eq 0) "release $($script:probeSlot.State.Exits -join ',')"
    }
    # 返却の時に run-slot.json を書けなくても、slot は返り、Unity の待ちは続き、step は同じ。実の順番待ちの module を使う。
    Run 'slot-record-write-failure-is-not-fatal' {
        $script:slotRoot = Join-Path $root 'slots'
        $real = @{
            Enter = { param($RecordPath, $Identity) $Identity.ancestors = @(); Enter-UnityRunSlot -RecordPath $RecordPath -Identity $Identity -Root $script:slotRoot -QueryProcesses { @() } }
            Exit = { param($Slot, $Reason) Exit-UnityRunSlot -Slot $Slot -Reason $Reason }
            Update = { param($Slot, $UnityPid) Update-UnityRunSlot -Slot $Slot -UnityPid $UnityPid }
        }
        $script:t0 = [DateTimeOffset]::Parse('2026-01-01T00:00:00Z')
        $script:fakeNow = $script:t0
        $now = { $script:fakeNow }
        $script:freeAfterRelease = $null
        $starter = {
            param($binary, $argv, $cwd)
            $script:probeXml = $argv[[array]::IndexOf($argv, '-testResults') + 1]
            [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-logFile') + 1], 'log')
            $script:recordHandle = & $script:newHandle -Id 9 -ExitAfter 4 -OnWait { param($h)
                switch ($h.Waits) {
                    1 { [IO.File]::WriteAllText($script:probeXml, $passedXml) }
                    2 {
                        # 記録の置き換え先を directory にして、返却の時の書込みを失敗させる。
                        $record = Join-Path (Split-Path $script:probeXml) 'run-slot.json'
                        [IO.File]::Delete($record); [void][IO.Directory]::CreateDirectory($record)
                        $script:fakeNow = $script:t0.AddSeconds(121)
                    }
                    3 {
                        $slotFile = Join-Path $script:slotRoot 'slot-1.lock'
                        try { $s = [IO.FileStream]::new($slotFile, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read); $s.Dispose(); $script:freeAfterRelease = $true }
                        catch { $script:freeAfterRelease = $false }
                    }
                } }
            $script:recordHandle
        }
        $original = [Console]::Error
        $errors = [IO.StringWriter]::new()
        try {
            [Console]::SetError($errors)
            $captured = Capture-UnityTestRun @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot; ProcessStarter=$starter; RunSlot=$real; Now=$now }
        } finally { [Console]::SetError($original) }
        $step = Get-Content $captured.Result.StepPath -Raw | ConvertFrom-Json
        Assert ($script:freeAfterRelease -eq $true) 'slot was not released when the record could not be written'
        Assert ($captured.Result.ExitCode -eq 0 -and $step.status -ceq 'passed' -and $script:recordHandle.Waits -eq 6) "step $($step.status) waits $($script:recordHandle.Waits)"
        Assert ($errors.ToString().Contains('run-slot の記録を書けません')) "record failure not reported: $($errors.ToString())"
        Assert ($captured.Stdout -match '(?m)^UNITY_RUN_SLOT \{.*"event":"released".*"releaseReason":"xml-grace"') 'release line missing'
    }
} finally {
    # fixture 自身の temp ディレクトリだけを消す。失敗時も user の出力を巻き込まない。
    $resolved = [IO.Path]::GetFullPath($root)
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    if (-not $resolved.StartsWith($temp, [StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -notlike 'osm-h2a-test-*') { throw 'unsafe cleanup path' }
    if ([IO.Directory]::Exists($resolved)) { [IO.Directory]::Delete($resolved, $true) }
}
[Console]::WriteLine("Unity runner offline: $executed executed, $($failed.Count) failed")
if ($ResultPath) { [IO.File]::WriteAllText([IO.Path]::GetFullPath($ResultPath), (ConvertTo-Json -InputObject ([ordered]@{registered=@($registered);selected=@($selected);executed=@($executedNames);failed=@($failed)}) -Depth 6)) }
if ($failed.Count -gt 0) { exit 1 }
