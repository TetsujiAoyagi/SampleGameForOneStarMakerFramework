param([string]$ResultPath = '', [string]$Filter = '')
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
# dot-source は run-tests.ps1 の引数の既定値でこの script の $Filter を上書きするので、先に写す。
$nameFilter = $Filter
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
    if ($nameFilter -and $name -notlike "*$nameFilter*") { return }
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
# 試行の記録の口。書き手は実の module で、置き場だけを呼び出しごとの一時 directory にする（実の置き場に触れない）。
# 元の版の採取は固定値にする。Git を流す採取は、それを見る test だけが既定の口へ戻す。
function New-FixtureLedger {
    $ledger = (New-UnityRunSlotProvider).Ledger
    $ledger.Root = Join-Path $root ('ledger-' + [guid]::NewGuid().ToString('N'))
    $ledger.Source = { param($CheckoutRoot) [ordered]@{ status='observed'; head=('a' * 40); trackedDiffSha256=$null; untrackedCount=0; failure=$null } }
    return $ledger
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
        Ledger = New-FixtureLedger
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
            Ledger = New-FixtureLedger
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
    # --- 試行の記録（UnityRunLedger.psm1）との接続 -----------------------------------
    # 置き場は偽の slot ごとの一時 directory。書き手は実の module なので、file の有無と中身をそのまま見る。
    function Get-LedgerNames([string]$LedgerRoot) {
        if (-not [IO.Directory]::Exists($LedgerRoot)) { return '' }
        return (@([IO.Directory]::GetFiles($LedgerRoot) | ForEach-Object { [IO.Path]::GetFileName($_) } | Sort-Object) -join ',')
    }
    function Read-LedgerRecord([string]$LedgerRoot, [string]$Name) { return [IO.File]::ReadAllText((Join-Path $LedgerRoot $Name)) | ConvertFrom-Json -DateKind String }
    function Invoke-LedgerRun([hashtable]$Slot, [scriptblock]$Start, [hashtable]$Extra = @{}) {
        # 標準出力（marker）と標準エラーを捕まえて 1 回流す。
        $parameters = @{ ProjectPath=$project; UnityExe=$exe; OutputRoot=$outputRoot; ProcessStarter=$Start; RunSlot=$Slot }
        foreach ($key in $Extra.Keys) { $parameters[$key] = $Extra[$key] }
        $original = [Console]::Error
        $errors = [IO.StringWriter]::new()
        try { [Console]::SetError($errors); $captured = Capture-UnityTestRun $parameters } finally { [Console]::SetError($original) }
        $step = if ($captured.Result.StepPath) { [IO.File]::ReadAllText($captured.Result.StepPath) | ConvertFrom-Json -DateKind String } else { $null }
        return [pscustomobject]@{ Result=$captured.Result; Stdout=$captured.Stdout; Errors=$errors.ToString(); Step=$step }
    }
    function Write-FakeResults($argv) {
        [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-testResults') + 1], $passedXml)
        [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-logFile') + 1], 'log')
    }
    function Set-EnvironmentValue([string]$Name, [AllowNull()] $Value) {
        # SetEnvironmentVariable に $null を渡すと PowerShell が空文字へ変え、「無い」に戻らない。
        if ($null -eq $Value) { Remove-Item "Env:$Name" -ErrorAction Ignore } else { [Environment]::SetEnvironmentVariable($Name, $Value) }
    }
    function Use-Round([AllowNull()] $Value, [scriptblock]$Body) {
        $before = [Environment]::GetEnvironmentVariable('OSM_UNITY_ROUND')
        try { Set-EnvironmentValue 'OSM_UNITY_ROUND' $Value; & $Body } finally { Set-EnvironmentValue 'OSM_UNITY_ROUND' $before }
    }
    # commit を 1 つ持つ fixture の repo。元の版の採取を実の Git で通す test だけが使う。
    # path 予算は $fixtureRepo と同じ値なので、名前は $fixtureRepo の directory 名より長くしない。
    function Invoke-FixtureGit([string]$Repo, [string[]]$Arguments) {
        $text = & git -C $Repo -c user.name=fixture -c user.email=fixture@example.invalid -c commit.gpgsign=false @Arguments
        if ($LASTEXITCODE -ne 0) { throw "fixture の git $($Arguments[0]) に失敗した" }
        return ($text -join "`n")
    }
    function New-CommittedProject([string]$Name) {
        $fixture = Join-Path $root $Name
        [void][IO.Directory]::CreateDirectory((Join-Path $fixture 'unity/ProjectSettings'))
        [void][IO.Directory]::CreateDirectory((Join-Path $fixture 'tools'))
        [IO.File]::Copy((Join-Path $project 'ProjectSettings/ProjectVersion.txt'), (Join-Path $fixture 'unity/ProjectSettings/ProjectVersion.txt'))
        [IO.File]::Copy($budgetPath, (Join-Path $fixture 'tools/path-budget.json'))
        [IO.File]::WriteAllText((Join-Path $fixture 'tracked.txt'), "one`n")
        & git init --quiet $fixture
        [void](Invoke-FixtureGit $fixture @('config', 'core.autocrlf', 'false'))
        [void](Invoke-FixtureGit $fixture @('add', '-A'))
        [void](Invoke-FixtureGit $fixture @('commit', '--quiet', '-m', 'first'))
        return $fixture
    }

    # AC1: 起動の呼び出しの時点で、開始の記録が disk に在って読める。実起動と終端はまだ無い。
    Run 'ledger-start-precedes-launch' {
        $script:ledgerSlot = New-FakeRunSlot
        $script:atLaunch = $null
        $run = Invoke-LedgerRun $script:ledgerSlot {
            param($binary, $argv, $cwd)
            $names = Get-LedgerNames $script:ledgerSlot.Ledger.Root
            $script:atLaunch = [pscustomobject]@{ Names=$names; Start=$(if ($names) { Read-LedgerRecord $script:ledgerSlot.Ledger.Root '00000001.start.json' } else { $null }) }
            Write-FakeResults $argv
            & $script:newHandle -Id 11
        }
        Assert ($null -ne $script:atLaunch -and $script:atLaunch.Names -ceq '00000001.start.json') "records at launch: $($script:atLaunch.Names)"
        $start = $script:atLaunch.Start
        Assert ($start.schemaVersion -eq 1 -and $start.recordKind -ceq 'unity-run-attempt' -and $start.event -ceq 'start' -and $start.attempt -eq 1 -and $start.at) 'common fields'
        Assert ($start.invocationId -ceq $run.Step.invocationId -and $run.Result.ExitCode -eq 0) 'start belongs to another invocation'
    }
    # AC1: 開始を書けなければ起動しない。置き場を作れない時、file だけを書けない時、口の無い provider のどれも同じ。
    Run 'ledger-start-failure-refuses-launch' {
        $noRoot = New-FakeRunSlot
        $blocker = Join-Path $root 'ledger-blocker'; [IO.File]::WriteAllText($blocker, 'x')
        $noRoot.Ledger.Root = Join-Path $blocker 'v1'
        $noFile = New-FakeRunSlot
        [void][IO.Directory]::CreateDirectory((Join-Path $noFile.Ledger.Root '00000001.start.json'))
        $noPath = New-FakeRunSlot; $noPath.Ledger.Root = ''
        $noLedger = New-FakeRunSlot; $noLedger.Remove('Ledger')
        $noEnd = New-FakeRunSlot; $noEnd.Ledger.Remove('End')
        foreach ($case in @(@{ name='root'; slot=$noRoot }, @{ name='file'; slot=$noFile }, @{ name='empty root'; slot=$noPath }, @{ name='no ledger'; slot=$noLedger }, @{ name='no end'; slot=$noEnd })) {
            $script:seamCalls = 0
            $run = Invoke-LedgerRun $case.slot (Starter $counting)
            Assert ($script:seamCalls -eq 0) "$($case.name): Unity was started"
            Assert ($run.Result.ExitCode -eq 1 -and $run.Step.name -ceq 'unity-tests' -and $run.Step.status -ceq 'failed' -and $null -eq $run.Step.process.startedAt) "$($case.name): step"
            Assert (@($run.Step.failure | Where-Object { $_ -cmatch '^run-ledger-unavailable: .+' }).Count -eq 1) "$($case.name): failure $(@($run.Step.failure) -join ' / ')"
            Assert (($case.slot.State.Exits -join ',') -ceq 'not-launched') "$($case.name): release $($case.slot.State.Exits -join ',')"
            Assert ($run.Stdout -ceq "UNITY_TEST_RESULT $($run.Result.StepPath)$([Environment]::NewLine)") "$($case.name): marker"
        }
    }
    # AC3: XML の完成の後に slot を返しても、Unity は生きているので終端は無い。実起動はその前から在る。終端は step の保存の後、marker の前。
    Run 'ledger-end-follows-exit-not-slot-release' {
        $script:t0 = [DateTimeOffset]::Parse('2026-01-01T00:00:00Z'); $script:fakeNow = $script:t0
        $script:ledgerSlot = New-FakeRunSlot
        $script:atRelease = $null; $script:atEnd = $null
        $script:ledgerSlot.State.OnExit = { param($reason) $script:atRelease = [pscustomobject]@{ Reason=$reason; Names=(Get-LedgerNames $script:ledgerSlot.Ledger.Root) } }
        $script:realEnd = $script:ledgerSlot.Ledger.End
        $script:ledgerSlot.Ledger.End = { param($Attempt, $Fields)
            $script:atEnd = [pscustomobject]@{ StepExists=[IO.File]::Exists($Fields.StepPath); Marker=$script:endWriter.ToString().Contains('UNITY_TEST_RESULT') }
            & $script:realEnd $Attempt $Fields }
        $starter = { param($binary, $argv, $cwd)
            $script:probeArgv = $argv
            & $script:newHandle -Id 4321 -StartedAt '2026-01-01T00:00:00Z' -ExitAfter 4 -OnWait { param($h)
                switch ($h.Waits) { 1 { Write-FakeResults $script:probeArgv } 2 { $script:fakeNow = $script:t0.AddSeconds(121) } } } }
        $original = [Console]::Out; $script:endWriter = [IO.StringWriter]::new()
        try { [Console]::SetOut($script:endWriter); $result = Invoke-UnityTestRun -ProjectPath $project -UnityExe $exe -OutputRoot $outputRoot -ProcessStarter $starter -RunSlot $script:ledgerSlot -Now { $script:fakeNow } }
        finally { [Console]::SetOut($original) }
        Assert ($script:atRelease.Reason -ceq 'xml-grace' -and $script:atRelease.Names -ceq '00000001.launched.json,00000001.start.json') "at release: $($script:atRelease.Reason) $($script:atRelease.Names)"
        $launched = Read-LedgerRecord $script:ledgerSlot.Ledger.Root '00000001.launched.json'
        Assert ($launched.event -ceq 'launched' -and $launched.attempt -eq 1 -and $launched.unityPid -eq 4321 -and $launched.startedAt -ceq '2026-01-01T00:00:00Z') "launched $($launched | ConvertTo-Json -Compress)"
        Assert ($script:atEnd.StepExists -and -not $script:atEnd.Marker) 'end was not written between the step and the marker'
        $end = Read-LedgerRecord $script:ledgerSlot.Ledger.Root '00000001.end.json'
        Assert ($result.ExitCode -eq 0 -and $end.outcome -ceq 'exited' -and $end.process.id -eq 4321 -and $end.invocationId -ceq $launched.invocationId) 'end after exit'
    }
    # AC4: 終わり方は確かめた事実だけで決まる。値が失われた起動を、起動しなかったとも終わったとも書かない。
    Run 'ledger-end-records-outcome' {
        $normal = { param($binary, $argv, $cwd) Write-FakeResults $argv; & $script:newHandle -Id 21 -StartedAt 'started' -ExitCode 0 }
        $crash = { param($binary, $argv, $cwd) Write-FakeResults $argv; & $script:newHandle -Id 22 -StartedAt 'started' -ExitCode 3 }
        $waitFails = { param($binary, $argv, $cwd) Write-FakeResults $argv; & $script:newHandle -Id 23 -StartedAt 'started' -WaitFailure 'fixture wait failure' }
        $closeFails = { param($binary, $argv, $cwd) Write-FakeResults $argv
            $h = & $script:newHandle -Id 24 -StartedAt 'started' -ExitCode 0
            $h | Add-Member -Force -MemberType ScriptMethod -Name Close -Value { throw 'fixture close failure' }; $h }
        $stepBlocked = { param($binary, $argv, $cwd) Write-FakeResults $argv
            [IO.File]::WriteAllText((Join-Path (Split-Path $argv[[array]::IndexOf($argv, '-logFile') + 1]) 'step.json'), 'occupied')
            & $script:newHandle -Id 25 -StartedAt 'started' -ExitCode 0 }
        foreach ($case in @(
            @{ name='normal'; start=$normal; outcome='exited'; exit=0; failure=''; id=21; saved=$true; status='passed' },
            @{ name='crash'; start=$crash; outcome='exited'; exit=3; failure=''; id=22; saved=$true; status='failed' },
            @{ name='wait'; start=$waitFails; outcome='exit-unconfirmed'; exit=$null; failure='fixture wait failure'; id=23; saved=$true; status='failed' },
            @{ name='close'; start=$closeFails; outcome='exit-unconfirmed'; exit=$null; failure='fixture close failure'; id=$null; saved=$true; status='failed' },
            @{ name='step'; start=$stepBlocked; outcome='exited'; exit=0; failure=''; id=25; saved=$false; status=$null })) {
            $slot = New-FakeRunSlot
            $run = Invoke-LedgerRun $slot $case.start
            Assert ((Get-LedgerNames $slot.Ledger.Root) -ceq '00000001.end.json,00000001.launched.json,00000001.start.json') "$($case.name): $(Get-LedgerNames $slot.Ledger.Root)"
            $end = Read-LedgerRecord $slot.Ledger.Root '00000001.end.json'
            Assert ($end.outcome -ceq $case.outcome -and $end.process.exitCode -eq $case.exit -and ($null -eq $end.process.exitCode) -eq ($null -eq $case.exit)) "$($case.name): $($end.outcome) exit $($end.process.exitCode)"
            Assert ($end.process.id -eq $case.id -and ([string]$end.failure).Contains($case.failure) -and ($null -eq $end.failure) -eq ($case.failure -eq '')) "$($case.name): id $($end.process.id) failure $($end.failure)"
            Assert ($end.step.saved -eq $case.saved) "$($case.name): saved $($end.step.saved)"
            if ($case.saved) {
                $sha = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes($run.Result.StepPath))).ToLowerInvariant()
                Assert ($end.step.path -ceq $run.Result.StepPath -and $end.step.sha256 -ceq $sha -and $end.step.status -ceq $case.status -and $end.step.exitCode -eq $run.Step.exitCode) "$($case.name): step $($end.step | ConvertTo-Json -Compress)"
            } else {
                Assert ($null -eq $run.Result.StepPath -and $null -eq $end.step.path -and $null -eq $end.step.sha256 -and $null -eq $end.step.status -and $null -eq $end.step.exitCode) "$($case.name): unsaved step has values"
            }
        }
    }
    # AC4: Ctrl+C と同じ pipeline の停止では、finally だけが走る。slot は返るが、終わりを見ていないので終端は無い。
    Run 'ledger-stopped-runner-writes-no-end' {
        $ledgerRoot = Join-Path $root 'ledger-stopped'
        $waiting = [Threading.ManualResetEvent]::new($false)
        $exits = [Collections.Concurrent.ConcurrentQueue[string]]::new()
        $ps = [powershell]::Create()
        try {
            [void]$ps.AddScript({
                param($runTests, $projectPath, $unity, $out, $ledgerRoot, $waiting, $exits)
                . $runTests
                $provider = New-UnityRunSlotProvider
                $provider.Enter = { param($r, $i) [pscustomobject]@{ Outcome='permitted'; Failure=@(); Slot=[pscustomobject]@{} } }
                $provider.Exit = { param($s, $reason) $exits.Enqueue($reason) }
                $provider.Update = { param($s, $id) }
                $provider.Ledger.Root = $ledgerRoot
                $provider.Ledger.Source = { param($c) @{ status='unavailable' } }
                $starter = { param($binary, $argv, $cwd)
                    $h = [pscustomobject]@{ Id=31; StartedAt='started' }
                    $h | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value { param([int]$ms) [void]$waiting.Set(); return $false }
                    $h | Add-Member -MemberType ScriptMethod -Name Close -Value { }
                    $h }
                Invoke-UnityTestRun -ProjectPath $projectPath -UnityExe $unity -OutputRoot $out -ProcessStarter $starter -RunSlot $provider
            }.ToString())
            foreach ($value in @((Join-Path $repo 'tools/run-tests.ps1'), $project, $exe, $outputRoot, $ledgerRoot, $waiting, $exits)) { [void]$ps.AddArgument($value) }
            $async = $ps.BeginInvoke()
            $index = [Threading.WaitHandle]::WaitAny([Threading.WaitHandle[]]@($waiting, $async.AsyncWaitHandle), 60000)
            # 実行中の Streams.Error を列挙すると、閉じるまで待ち続けるので、失敗の表示にも使わない。
            Assert ($index -eq 0) "runner did not reach the wait (index $index)"
            $ps.Stop()
            Assert ($ps.InvocationStateInfo.State -eq 'Stopped' -and ($exits.ToArray() -join ',') -ceq 'runner-finished') "state $($ps.InvocationStateInfo.State) exits $($exits.ToArray() -join ',')"
            Assert ((Get-LedgerNames $ledgerRoot) -ceq '00000001.launched.json,00000001.start.json') "records after stop: $(Get-LedgerNames $ledgerRoot)"
        } finally { $ps.Dispose(); $waiting.Dispose() }
    }
    # AC5: 起動の呼び出しそのものの失敗だけが not-launched になる。
    Run 'ledger-start-call-failure-is-not-launched' {
        $slot = New-FakeRunSlot
        $run = Invoke-LedgerRun $slot { param($binary, $argv, $cwd) throw 'fixture start failure' }
        Assert ((Get-LedgerNames $slot.Ledger.Root) -ceq '00000001.end.json,00000001.start.json') "records $(Get-LedgerNames $slot.Ledger.Root)"
        $end = Read-LedgerRecord $slot.Ledger.Root '00000001.end.json'
        Assert ($end.outcome -ceq 'not-launched' -and $end.failure -cmatch 'fixture start failure' -and $null -eq $end.process.id -and $null -eq $end.process.exitCode) "end $($end | ConvertTo-Json -Compress)"
        Assert ($end.step.saved -and $end.step.path -ceq $run.Result.StepPath -and $end.step.status -ceq 'failed') 'failed step is not referenced'
    }
    # AC5: Unity.exe の欠落と project lock の保持は試行に数えない。今と同じ failed step だけが残る。
    Run 'ledger-preflight-failure-is-not-an-attempt' {
        $missing = New-FakeRunSlot
        $script:seamCalls = 0
        $run = Invoke-LedgerRun $missing (Starter $counting) @{ UnityExe=(Join-Path $root 'no such/Unity.exe') }
        Assert ($script:seamCalls -eq 0 -and (Get-LedgerNames $missing.Ledger.Root) -ceq '') 'missing Unity.exe was recorded as an attempt'
        Assert ($run.Step.name -ceq 'unity-tests' -and $run.Step.status -ceq 'failed' -and @($run.Step.failure | Where-Object { $_ -match 'Unity\.exe が見つかりません' }).Count -eq 1) "missing exe step $(@($run.Step.failure) -join ' / ')"
        $temp = Join-Path $project 'Temp'; [void][IO.Directory]::CreateDirectory($temp)
        $lock = Join-Path $temp 'UnityLockfile'
        $stream = [IO.File]::Open($lock, [IO.FileMode]::Create, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        try {
            $locked = New-FakeRunSlot
            $run = Invoke-LedgerRun $locked (Starter $counting)
            Assert ($script:seamCalls -eq 0 -and (Get-LedgerNames $locked.Ledger.Root) -ceq '') 'held project lock was recorded as an attempt'
            Assert ($run.Step.status -ceq 'failed' -and @($run.Step.failure | Where-Object { $_ -match 'project lock を保持' }).Count -eq 1) "lock step $(@($run.Step.failure) -join ' / ')"
        } finally { $stream.Dispose(); [IO.File]::Delete($lock) }
    }
    # AC6: 元の版は許可の後の物。待つ間（偽の Enter の中）の commit と変更が、開始の記録に出る。
    Run 'ledger-source-is-taken-after-permit' {
        $script:sourceRepo = New-CommittedProject 'after-permit'
        $before = Invoke-FixtureGit $script:sourceRepo @('rev-parse', 'HEAD')
        $slot = New-FakeRunSlot
        $slot.Ledger.Source = (New-UnityRunSlotProvider).Ledger.Source
        $slot.Enter = { param($RecordPath, $Identity)
            [IO.File]::WriteAllText((Join-Path $script:sourceRepo 'tracked.txt'), "two`n")
            [void](Invoke-FixtureGit $script:sourceRepo @('commit', '--quiet', '-am', 'while waiting'))
            [IO.File]::WriteAllText((Join-Path $script:sourceRepo 'tracked.txt'), "three`n")
            [IO.File]::WriteAllText((Join-Path $script:sourceRepo 'untracked.txt'), 'x')
            [pscustomobject]@{ Outcome='permitted'; Failure=@(); Slot=[pscustomobject]@{} } }
        $run = Invoke-LedgerRun $slot (Starter $fake) @{ ProjectPath=(Join-Path $script:sourceRepo 'unity') }
        $source = (Read-LedgerRecord $slot.Ledger.Root '00000001.start.json').source
        $after = Invoke-FixtureGit $script:sourceRepo @('rev-parse', 'HEAD')
        Assert ($run.Result.ExitCode -eq 0 -and $before -cne $after) 'fixture did not move'
        Assert ($source.status -ceq 'observed' -and $source.head -ceq $after -and $source.trackedDiffSha256 -cmatch '^[0-9a-f]{64}$' -and $source.untrackedCount -eq 1) "source $($source | ConvertTo-Json -Compress)"
    }
    # AC8: 起動の後の記録の失敗は、合否・終了コード・step・marker・slot の返却を変えない。失敗した記録は残らない。
    Run 'ledger-late-write-failure-is-not-fatal' {
        function Get-Comparable($Run, $Slot) {
            # 呼び出しごとに違う値（GUID・時刻・所要）だけを揃える。
            $step = [IO.File]::ReadAllText($Run.Result.StepPath) | ConvertFrom-Json -AsHashtable -DateKind String
            $step.process.endedAt = 'T'; $step.durationMs = 0; $step.timing.processDurationMs = 0
            return ((ConvertTo-Json -InputObject ([ordered]@{ exit=$Run.Result.ExitCode; status=$Run.Result.Status; stdout=$Run.Stdout; release=($Slot.State.Exits -join ','); updates=(@($Slot.State.Updates) -join ','); step=$step }) -Depth 16)).Replace($step.invocationId, 'ID')
        }
        $start = { param($binary, $argv, $cwd) Write-FakeResults $argv; & $script:newHandle -Id 41 -StartedAt 'started' }
        $baseSlot = New-FakeRunSlot
        $baseRun = Invoke-LedgerRun $baseSlot $start
        $expected = Get-Comparable $baseRun $baseSlot
        Assert ($baseRun.Result.ExitCode -eq 0 -and $baseRun.Errors -ceq '' -and (Get-LedgerNames $baseSlot.Ledger.Root) -ceq '00000001.end.json,00000001.launched.json,00000001.start.json') "baseline $($baseRun.Errors)"

        $launchedFails = New-FakeRunSlot; [void][IO.Directory]::CreateDirectory((Join-Path $launchedFails.Ledger.Root '00000001.launched.json'))
        $endFails = New-FakeRunSlot; [void][IO.Directory]::CreateDirectory((Join-Path $endFails.Ledger.Root '00000001.end.json'))
        # step は保存できていて、終端の口が読み直す時だけ開けない。「保存できなかった」と書く実装を見分ける。
        $rereadFails = New-FakeRunSlot
        $script:realEnd = $rereadFails.Ledger.End
        $rereadFails.Ledger.End = { param($Attempt, $Fields)
            $held = [IO.File]::Open($Fields.StepPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
            try { & $script:realEnd $Attempt $Fields } finally { $held.Dispose() } }
        foreach ($case in @(
            @{ name='launched'; slot=$launchedFails; names='00000001.end.json,00000001.start.json'; word='実起動' },
            @{ name='end'; slot=$endFails; names='00000001.launched.json,00000001.start.json'; word='終端' },
            @{ name='reread'; slot=$rereadFails; names='00000001.launched.json,00000001.start.json'; word='終端' })) {
            $run = Invoke-LedgerRun $case.slot $start
            Assert ($run.Result.StepPath) "$($case.name): the step was lost"
            $actual = Get-Comparable $run $case.slot
            Assert ($actual -ceq $expected) "$($case.name): result changed`n$actual`n--- expected`n$expected"
            Assert ((Get-LedgerNames $case.slot.Ledger.Root) -ceq $case.names) "$($case.name): records $(Get-LedgerNames $case.slot.Ledger.Root)"
            Assert ([regex]::Matches($run.Errors, '(?m)^run-ledger の').Count -eq 1 -and $run.Errors.Contains($case.word)) "$($case.name): stderr $($run.Errors)"
        }
    }
    # AC9: 形の不正な一巡の ID は、順番に並ぶ前に止める。
    Run 'ledger-invalid-round-stops-before-queue' {
        foreach ($value in @("round-1`n", ' round', '-round', 'a/b', '一巡', ('a' * 65))) {
            Use-Round $value {
                $slot = New-FakeRunSlot
                $script:seamCalls = 0
                $run = Invoke-LedgerRun $slot (Starter $counting)
                $label = $value.Replace("`n", '\n')
                Assert ($slot.State.Enters -eq 0 -and $script:seamCalls -eq 0 -and (Get-LedgerNames $slot.Ledger.Root) -ceq '') "$label : entered the queue"
                Assert ($run.Result.ExitCode -eq 1 -and $run.Step.name -ceq 'run-slot' -and $run.Step.kind -ceq 'preflight' -and $run.Step.status -ceq 'failed' -and @($run.Step.failure)[0] -ceq 'run-ledger-round-invalid') "$label : step $($run.Step.name) $(@($run.Step.failure) -join ' / ')"
                Assert ($run.Stdout -ceq "UNITY_TEST_RESULT $($run.Result.StepPath)$([Environment]::NewLine)") "$label : marker"
            }
        }
        Use-Round ('a' * 64) {
            $slot = New-FakeRunSlot
            $run = Invoke-LedgerRun $slot (Starter $fake)
            Assert ($run.Result.ExitCode -eq 0 -and (Read-LedgerRecord $slot.Ledger.Root '00000001.start.json').round -ceq ('a' * 64)) '64 characters were refused'
        }
    }
    # AC10: 偽物でなく既定の provider の口で、同じ番号の 3 つの記録が揃い、欄が runner の値と一致する。
    Run 'ledger-default-provider-writes-three-records' {
        $fixture = New-CommittedProject 'default-provider'
        $provider = New-UnityRunSlotProvider
        $script:slotRoot = Join-Path $root 'default-provider-slots'
        $provider.Enter = { param($RecordPath, $Identity) $Identity.ancestors = @(); Enter-UnityRunSlot -RecordPath $RecordPath -Identity $Identity -Root $script:slotRoot -QueryProcesses { @() } }
        $provider.Ledger.Root = Join-Path $root 'default-provider-ledger'
        $script:launchArgv = $null
        Use-Round 'round-10.a' {
            $run = Invoke-LedgerRun $provider { param($binary, $argv, $cwd) $script:launchArgv = $argv; Write-FakeResults $argv; & $script:newHandle -Id 51 -StartedAt 'started' } @{ ProjectPath=(Join-Path $fixture 'unity'); Filter='A B'; Platform='EditMode'; WithGraphics=$true }
            Assert ($run.Result.ExitCode -eq 0 -and $run.Errors -ceq '') "run $($run.Errors)"
            Assert ((Get-LedgerNames $provider.Ledger.Root) -ceq '00000001.end.json,00000001.launched.json,00000001.start.json') "records $(Get-LedgerNames $provider.Ledger.Root)"
            $start = Read-LedgerRecord $provider.Ledger.Root '00000001.start.json'
            $launched = Read-LedgerRecord $provider.Ledger.Root '00000001.launched.json'
            $end = Read-LedgerRecord $provider.Ledger.Root '00000001.end.json'
            foreach ($record in @($start, $launched, $end)) { Assert ($record.attempt -eq 1 -and $record.invocationId -ceq $run.Step.invocationId) "$($record.event): identity" }
            Assert ($start.round -ceq 'round-10.a' -and $start.filter -ceq 'A B' -and $start.platform -ceq 'EditMode' -and $start.withGraphics -eq $true -and $start.executable -ceq $exe) "start $($start | ConvertTo-Json -Compress -Depth 5)"
            Assert ((ConvertTo-Json @($start.argv) -Compress) -ceq (ConvertTo-Json @($script:launchArgv) -Compress) -and $start.argv.Count -gt 8) "argv $($start.argv -join ' ')"
            Assert ($start.checkoutRoot -ceq $fixture -and $start.outputDirectory -ceq (Split-Path $run.Result.StepPath)) "paths $($start.checkoutRoot) $($start.outputDirectory)"
            $created = ([DateTimeOffset][Diagnostics.Process]::GetCurrentProcess().StartTime.ToUniversalTime()).ToString('o')
            Assert ($start.runner.pid -eq $PID -and $start.runner.createdAt -ceq $created) "runner $($start.runner | ConvertTo-Json -Compress)"
            Assert ($start.source.status -ceq 'observed' -and $start.source.head -ceq (Invoke-FixtureGit $fixture @('rev-parse', 'HEAD')) -and $null -eq $start.source.trackedDiffSha256) "source $($start.source | ConvertTo-Json -Compress)"
            Assert ($launched.unityPid -eq 51 -and $end.outcome -ceq 'exited' -and $end.step.saved -and $end.step.path -ceq $run.Result.StepPath) "end $($end | ConvertTo-Json -Compress -Depth 5)"
        }
    }
} finally {
    # fixture 自身の temp ディレクトリだけを消す。失敗時も user の出力を巻き込まない。
    $resolved = [IO.Path]::GetFullPath($root)
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    if (-not $resolved.StartsWith($temp, [StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -notlike 'osm-h2a-test-*') { throw 'unsafe cleanup path' }
    if ([IO.Directory]::Exists($resolved)) {
        # Git の object は読取り専用で、そのままでは消せない。
        foreach ($file in [IO.Directory]::EnumerateFiles($resolved, '*', [IO.SearchOption]::AllDirectories)) { [IO.File]::SetAttributes($file, [IO.FileAttributes]::Normal) }
        [IO.Directory]::Delete($resolved, $true)
    }
}
[Console]::WriteLine("Unity runner offline: $executed executed, $($failed.Count) failed")
if ($ResultPath) { [IO.File]::WriteAllText([IO.Path]::GetFullPath($ResultPath), (ConvertTo-Json -InputObject ([ordered]@{registered=@($registered);selected=@($selected);executed=@($executedNames);failed=@($failed)}) -Depth 6)) }
if ($failed.Count -gt 0) { exit 1 }
