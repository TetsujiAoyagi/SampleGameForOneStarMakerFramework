param([string]$ResultPath = '', [string]$Filter = '')
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$runTests = Join-Path $repo 'tools/run-tests.ps1'
$ledgerModulePath = Join-Path $repo 'tools/Harness/UnityRunLedger.psm1'
# dot-source は run-tests.ps1 の引数の既定値でこの script の $Filter を上書きするので、先に写す。
$nameFilter = $Filter
. $runTests

# 試行の記録の offline test。実 Unity を起動せず、実の置き場（UserProfile の下）へ書かない。置き場・Git の repo・出力先は
# 全部、test の一時 directory に作る。番号の競合・kill・環境変数の継承は、子の pwsh で process をまたいで確かめる。
# 待ちは名前付きの event と process の終了の signal だけで行う（WaitOne(ms) の上限は失敗の判定で、進める手段ではない）。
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
    catch { $script:failed.Add("$name : $($_.Exception.Message)"); [Console]::Error.WriteLine("FAIL $name : $($_.Exception.Message) $($_.ScriptStackTrace)") }
    finally { Stop-Children }
}

$root = Join-Path ([IO.Path]::GetTempPath()) ('osm-run-ledger-test-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root)
$marker = [IO.Path]::GetFileName($root)
$git = (Get-Command git -CommandType Application)[0].Source
$pwshPath = [Environment]::ProcessPath
$utf8 = [Text.UTF8Encoding]::new($false)

# --- 記録の読み書きの補助 ---------------------------------------------------------
$sourceFixture = [ordered]@{ status='unavailable'; head=$null; trackedDiffSha256=$null; untrackedCount=$null; failure='fixture' }
function New-FixtureAttempt([string]$LedgerRoot, [string]$InvocationId = [guid]::NewGuid().ToString()) {
    return New-UnityRunAttempt -Root $LedgerRoot -InvocationId $InvocationId -Round $null -OutputDirectory 'o' -CheckoutRoot 'c' -Filter '' -Platform 'EditMode' -WithGraphics $false -Executable 'e' -Argv @('-batchmode') -Source $sourceFixture
}
function Get-Names([string]$LedgerRoot) { return (@([IO.Directory]::GetFiles($LedgerRoot) | ForEach-Object { [IO.Path]::GetFileName($_) } | Sort-Object) -join ',') }
function Read-Record([string]$LedgerRoot, [string]$Name) { return [IO.File]::ReadAllText((Join-Path $LedgerRoot $Name)) | ConvertFrom-Json -DateKind String }
function Get-Sha([byte[]]$Bytes) { return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes)).ToLowerInvariant() }

function Set-EnvironmentValue([string]$Name, [AllowNull()] $Value) {
    # SetEnvironmentVariable に $null を渡すと PowerShell が空文字へ変え、「無い」に戻らない。
    if ($null -eq $Value) { Remove-Item "Env:$Name" -ErrorAction Ignore } else { [Environment]::SetEnvironmentVariable($Name, $Value) }
}

# --- Git の fixture ---------------------------------------------------------------
function Invoke-Git([string]$Repo, [string[]]$Arguments) {
    $text = & $git -C $Repo -c user.name=fixture -c user.email=fixture@example.invalid -c commit.gpgsign=false @Arguments
    if ($LASTEXITCODE -ne 0) { throw "fixture の git $($Arguments[0]) に失敗した" }
    return ($text -join "`n")
}
function New-Repo([string]$Name) {
    # run-tests.ps1 の起動前の検査（path 予算、Unity の版）も通る形にする。
    $path = Join-Path $root $Name
    [void][IO.Directory]::CreateDirectory((Join-Path $path 'unity/ProjectSettings'))
    [void][IO.Directory]::CreateDirectory((Join-Path $path 'tools'))
    & $git init --quiet $path
    [void](Invoke-Git $path @('config', 'core.autocrlf', 'false'))
    [IO.File]::WriteAllText((Join-Path $path 'unity/ProjectSettings/ProjectVersion.txt'), 'm_EditorVersion: 6000.6.0f1')
    [IO.File]::WriteAllText((Join-Path $path 'tools/path-budget.json'), (ConvertTo-Json -InputObject ([ordered]@{ schemaVersion=1; maxRepoRelativePathLength=(259 - (Get-PathBudgetRootLength $path)); vendorAllowlist=@() }) -Compress))
    [IO.File]::WriteAllText((Join-Path $path '.gitignore'), "ignored/`n")
    [IO.File]::WriteAllText((Join-Path $path 'tracked.txt'), "one`n")
    [void](Invoke-Git $path @('add', '-A'))
    [void](Invoke-Git $path @('commit', '--quiet', '-m', 'first'))
    return $path
}
function Get-Head([string]$Repo) { return Invoke-Git $Repo @('rev-parse', 'HEAD') }
function Get-ExpectedDiffSha([string]$Repo, [string]$Commit) {
    # module と別の経路の期待値: cmd の redirect で Git の出力の byte 列をそのまま file に取る。
    $out = Join-Path $root 'expected.diff'
    $script = Join-Path $root 'expected.cmd'
    [IO.File]::WriteAllText($script, "@`"$git`" -C `"$Repo`" diff $Commit --binary -U3 --no-color --no-ext-diff --no-textconv --no-renames > `"$out`"`r`n", $utf8)
    & $script
    if ($LASTEXITCODE -ne 0) { throw '期待値の git diff に失敗した' }
    return Get-Sha ([IO.File]::ReadAllBytes($out))
}
function New-GitWrapper([string]$Name, [string]$Body) {
    # Get-UnityRunSource に渡す偽の Git。%2 が副 command（%1 は --no-optional-locks）。
    $path = Join-Path $root "$Name.cmd"
    [IO.File]::WriteAllText($path, "@echo off`r`n" + $Body.Replace("`r`n", "`n").Replace("`n", "`r`n") + "`r`n", $utf8)
    return $path
}
function Assert-Unavailable($Source, [string]$Label) {
    Assert ($Source.status -ceq 'unavailable' -and $null -eq $Source.head -and $null -eq $Source.trackedDiffSha256 -and $null -eq $Source.untrackedCount -and $Source.failure) "$Label : $($Source | ConvertTo-Json -Compress)"
}

# --- 子の pwsh --------------------------------------------------------------------
$script:children = [Collections.Generic.List[Diagnostics.Process]]::new()
$script:events = [Collections.Generic.List[Threading.EventWaitHandle]]::new()
function New-Event([string]$Name) {
    $event = [Threading.EventWaitHandle]::new($false, [Threading.EventResetMode]::ManualReset, "Local\$marker-$Name")
    $script:events.Add($event)
    return $event
}
function Start-Child([string]$Script, [string[]]$Arguments) {
    $info = [Diagnostics.ProcessStartInfo]::new($pwshPath)
    $info.UseShellExecute = $false; $info.CreateNoWindow = $true
    foreach ($a in @('-NoProfile', '-File', $Script) + $Arguments) { $info.ArgumentList.Add($a) }
    $process = [Diagnostics.Process]::Start($info)
    $script:children.Add($process)
    return $process
}
function Wait-Signal([Threading.WaitHandle]$Event, [Diagnostics.Process]$Process, [string]$What) {
    $exited = [Threading.ManualResetEvent]::new($false)
    $exited.SafeWaitHandle = [Microsoft.Win32.SafeHandles.SafeWaitHandle]::new($Process.Handle, $false)
    $index = [Threading.WaitHandle]::WaitAny([Threading.WaitHandle[]]@($Event, $exited), 60000)
    if ($index -ne 0) { throw "$What が来ない（index $index、exited=$($Process.HasExited)）" }
}
function Wait-Exit([Diagnostics.Process]$Process, [string]$What) {
    Assert ($Process.WaitForExit(60000)) "$What が終わらない"
    Assert ($Process.ExitCode -eq 0) "$What が終了コード $($Process.ExitCode) で終わった"
}
function Get-MarkedProcesses([string]$Text) {
    # この test が起こした process だけ（command line に test の一時 directory の名前を持つ）。
    return @(Get-CimInstance Win32_Process -Filter "Name='pwsh.exe' OR Name='cmd.exe'" | Where-Object { $_.ProcessId -ne $PID -and $_.CommandLine -and $_.CommandLine.Contains($Text) })
}
function Stop-Children {
    foreach ($p in $script:children) { try { if (-not $p.HasExited) { $p.Kill($true) }; [void]$p.WaitForExit(60000) } catch { }; $p.Dispose() }
    $script:children.Clear()
    foreach ($e in $script:events) { $e.Dispose() }
    $script:events.Clear()
}

$writerScript = Join-Path $root 'writer child.ps1'
[IO.File]::WriteAllText($writerScript, @'
param([string]$ModulePath, [string]$LedgerRoot, [string]$Prefix, [string]$Name)
$ErrorActionPreference = 'Stop'
Import-Module $ModulePath
[void][Threading.EventWaitHandle]::OpenExisting("Local\$Prefix-ready-$Name").Set()
[void][Threading.EventWaitHandle]::OpenExisting("Local\$Prefix-go").WaitOne()
for ($i = 0; $i -lt 25; $i++) {
    [void](New-UnityRunAttempt -Root $LedgerRoot -InvocationId "$Name-$i" -Round $null -OutputDirectory 'o' -CheckoutRoot 'c' -Filter '' -Platform 'EditMode' -WithGraphics $false -Executable 'e' -Argv @('-batchmode') -Source @{ status='unavailable' })
}
'@, $utf8)

# 子の runner。既定の provider のまま Enter と置き場だけを差し替え、偽の Unity を 1 回流す。
# Block では、Unity の終了を待つ所で reached を立てて止まり続ける（test が kill する）。
$runnerScript = Join-Path $root 'runner child.ps1'
[IO.File]::WriteAllText($runnerScript, @'
param([string]$RunTests, [string]$Project, [string]$UnityExe, [string]$Out, [string]$LedgerRoot, [string]$Prefix, [string]$Mode)
$ErrorActionPreference = 'Stop'
$values = @{ project=$Project; exe=$UnityExe; out=$Out; ledger=$LedgerRoot; prefix=$Prefix; mode=$Mode }
. $RunTests
$provider = New-UnityRunSlotProvider
$provider.Enter = { param($RecordPath, $Identity) [pscustomobject]@{ Outcome='permitted'; Failure=@(); Slot=[pscustomobject]@{} } }
$provider.Exit = { param($Slot, $Reason) }
$provider.Update = { param($Slot, $UnityPid) }
$provider.Ledger.Root = $values.ledger
$starter = {
    param($binary, $argv, $cwd)
    [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-testResults') + 1], "<test-run result='Passed' total='1' passed='1' failed='0' skipped='0' inconclusive='0' duration='1'><test-case id='1' name='A' fullname='Suite.A' result='Passed'/></test-run>")
    [IO.File]::WriteAllText($argv[[array]::IndexOf($argv, '-logFile') + 1], 'log')
    $h = [pscustomobject]@{ Id=61; StartedAt='started' }
    $h | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value {
        param([int]$Milliseconds)
        if ($values.mode -ceq 'Block') {
            [void][Threading.EventWaitHandle]::OpenExisting("Local\$($values.prefix)-reached").Set()
            [void][Threading.EventWaitHandle]::OpenExisting("Local\$($values.prefix)-never").WaitOne()
        }
        return $true
    }
    $h | Add-Member -MemberType ScriptMethod -Name GetExitCode -Value { return 0 }
    $h | Add-Member -MemberType ScriptMethod -Name Close -Value { }
    $h
}
$result = Invoke-UnityTestRun -ProjectPath $values.project -UnityExe $values.exe -OutputRoot $values.out -ProcessStarter $starter -RunSlot $provider
exit $result.ExitCode
'@, $utf8)
$exe = Join-Path $root 'Unity.exe'
[IO.File]::WriteAllText($exe, 'fixture')
function Start-RunnerChild([string]$Repo, [string]$LedgerRoot, [string]$Mode) {
    return Start-Child $runnerScript @('-RunTests', $runTests, '-Project', (Join-Path $Repo 'unity'), '-UnityExe', $exe, '-Out', (Join-Path $root 'out'), '-LedgerRoot', $LedgerRoot, '-Prefix', $marker, '-Mode', $Mode)
}

try {
    # AC2: 同時に番号を決める 4 つの書き手の間で、番号が重ならず欠けない。次の番号は件数でなく、3 種の全部の最大から決まる。
    Run 'ledger-numbers-are-unique-and-monotonic' {
        $ledger = Join-Path $root 'parallel'
        $go = New-Event 'go'
        $writers = foreach ($name in @('w1', 'w2', 'w3', 'w4')) {
            $ready = New-Event "ready-$name"
            [pscustomobject]@{ Ready=$ready; Process=(Start-Child $writerScript @('-ModulePath', $ledgerModulePath, '-LedgerRoot', $ledger, '-Prefix', $marker, '-Name', $name)) }
        }
        foreach ($w in $writers) { Wait-Signal $w.Ready $w.Process 'writer ready' }
        [void]$go.Set()
        foreach ($w in $writers) { Wait-Exit $w.Process 'writer' }
        $records = @([IO.Directory]::GetFiles($ledger) | ForEach-Object { $name = [IO.Path]::GetFileName($_); $r = Read-Record $ledger $name; Assert ($name -ceq ('{0:D8}.start.json' -f [int]$r.attempt)) "file $name holds attempt $($r.attempt)"; $r })
        $numbers = @($records | ForEach-Object { [int]$_.attempt } | Sort-Object -Unique)
        Assert ($records.Count -eq 100 -and $numbers.Count -eq 100 -and $numbers[0] -eq 1 -and $numbers[-1] -eq 100) "$($records.Count) records, $($numbers.Count) numbers, last $($numbers[-1])"
        Assert (@($records | ForEach-Object { $_.invocationId } | Sort-Object -Unique).Count -eq 100) 'an invocation lost its record'

        $sparse = Join-Path $root 'sparse'
        [void][IO.Directory]::CreateDirectory($sparse)
        foreach ($name in @('00000001.start.json', '00000005.end.json')) { [IO.File]::WriteAllText((Join-Path $sparse $name), 'kept') }
        Assert ((New-FixtureAttempt $sparse).Number -eq 6) 'number after a gap'
        [IO.File]::WriteAllText((Join-Path $sparse '00000008.launched.json'), 'kept')
        foreach ($name in @('00000090.start.json.tmp', '000000091.start.json', 'note.txt')) { [IO.File]::WriteAllText((Join-Path $sparse $name), 'other') }
        Assert ((New-FixtureAttempt $sparse).Number -eq 9) 'number after a launched record'
        foreach ($name in @('00000001.start.json', '00000005.end.json', '00000008.launched.json')) { Assert ([IO.File]::ReadAllText((Join-Path $sparse $name)) -ceq 'kept') "$name was changed" }
    }

    # AC2: 記録は 1 度だけ書ける。2 回目は失敗し、1 回目の byte 列が残る。
    Run 'ledger-records-are-write-once' {
        $ledger = Join-Path $root 'write-once'
        $attempt = New-FixtureAttempt $ledger
        $process = [pscustomobject]@{ Id=1; StartedAt='s'; EndedAt='e'; DurationMs=1; ExitCode=0 }
        Write-UnityRunLaunched -Attempt $attempt -UnityPid 1 -StartedAt 's'
        Write-UnityRunEnd -Attempt $attempt -Outcome 'exited' -Failure $null -Process $process -StepPath $null -StepStatus $null -StepExitCode $null
        $before = @{}
        foreach ($path in [IO.Directory]::GetFiles($ledger)) {
            $before[$path] = Get-Sha ([IO.File]::ReadAllBytes($path))
            $bytes = [IO.File]::ReadAllBytes($path)
            Assert ($bytes[0] -eq [byte][char]'{') "BOM or wrong start: $path"
        }
        Assert ($before.Count -eq 3) "records $(Get-Names $ledger)"
        foreach ($again in @({ Write-UnityRunLaunched -Attempt $attempt -UnityPid 2 -StartedAt 'x' }, { Write-UnityRunEnd -Attempt $attempt -Outcome 'not-launched' -Failure 'second' -Process $process -StepPath $null -StepStatus $null -StepExitCode $null })) {
            $rejected = $false
            try { & $again } catch { $rejected = $true }
            Assert $rejected 'a record was written twice'
        }
        [void](New-FixtureAttempt $ledger)
        foreach ($path in $before.Keys) { Assert ((Get-Sha ([IO.File]::ReadAllBytes($path))) -ceq $before[$path]) "changed: $path" }
        Assert ((Read-Record $ledger '00000001.end.json').outcome -ceq 'exited') 'first end was lost'
    }

    # AC3: 起動の後に殺した runner の試行は、開始と実起動だけで残る（一覧で終端の無い試行と分かる）。次の試行は次の番号を取る。
    Run 'ledger-killed-runner-stays-unresolved' {
        $fixture = New-Repo 'killed'
        $ledger = Join-Path $root 'killed-ledger'
        $reached = New-Event 'reached'; [void](New-Event 'never')
        $child = Start-RunnerChild $fixture $ledger 'Block'
        Wait-Signal $reached $child 'runner reached the wait'
        $child.Kill(); Assert ($child.WaitForExit(60000)) 'killed runner is alive'
        Assert ((Get-Names $ledger) -ceq '00000001.launched.json,00000001.start.json') "records after kill: $(Get-Names $ledger)"
        $start = Read-Record $ledger '00000001.start.json'
        Assert ($start.runner.pid -eq $child.Id -and (Read-Record $ledger '00000001.launched.json').unityPid -eq 61) 'killed attempt identity'
        $next = Start-RunnerChild $fixture $ledger 'Finish'
        Wait-Exit $next 'next runner'
        Assert ((Get-Names $ledger) -ceq '00000001.launched.json,00000001.start.json,00000002.end.json,00000002.launched.json,00000002.start.json') "records after the next run: $(Get-Names $ledger)"
    }

    # AC6: 差分の有無と中身の違いが、Git の出力の byte 列の SHA-256 に出る。
    Run 'ledger-source-describes-tracked-changes' {
        $fixture = New-Repo 'source'
        $tracked = Join-Path $fixture 'tracked.txt'
        $head = Get-Head $fixture
        $clean = Get-UnityRunSource -CheckoutRoot $fixture
        Assert ($clean.status -ceq 'observed' -and $clean.head -ceq $head -and $null -eq $clean.trackedDiffSha256 -and $clean.untrackedCount -eq 0 -and $null -eq $clean.failure) "clean $($clean | ConvertTo-Json -Compress)"

        # stage 済みの変更。HEAD と比べるので見落とさない。
        [IO.File]::WriteAllText($tracked, "staged`n")
        [void](Invoke-Git $fixture @('add', 'tracked.txt'))
        $staged = Get-UnityRunSource -CheckoutRoot $fixture
        Assert ($staged.head -ceq $head -and $staged.trackedDiffSha256 -ceq (Get-ExpectedDiffSha $fixture $head)) "staged $($staged | ConvertTo-Json -Compress)"

        # rev-parse の後に HEAD が動いても、差分は得た SHA との物になる（HEAD と比べる実装は「差分なし」になる）。
        $moving = New-GitWrapper 'moving' "`"$git`" %*`nset code=%errorlevel%`nif `"%2`"==`"rev-parse`" `"$git`" -C `"$fixture`" -c user.name=f -c user.email=f@example.invalid -c commit.gpgsign=false commit --quiet -m moved >nul 2>nul`nexit /b %code%"
        $moved = Get-UnityRunSource -CheckoutRoot $fixture -GitExecutable $moving
        Assert ((Get-Head $fixture) -cne $head) 'fixture HEAD did not move'
        Assert ($moved.head -ceq $head -and $moved.trackedDiffSha256 -ceq $staged.trackedDiffSha256) "moved $($moved | ConvertTo-Json -Compress)"
        [void](Invoke-Git $fixture @('reset', '--quiet', '--hard', $head))
        Assert ($null -eq (Get-UnityRunSource -CheckoutRoot $fixture).trackedDiffSha256) 'reverted change still has a digest'

        # UTF-8 でない 1 byte だけの違い。
        $digests = foreach ($value in @(0xFE, 0xFF)) {
            [IO.File]::WriteAllBytes($tracked, [byte[]]@(0x61, $value, 0x0A))
            $observed = Get-UnityRunSource -CheckoutRoot $fixture
            Assert ($observed.trackedDiffSha256 -ceq (Get-ExpectedDiffSha $fixture $head)) "byte $value"
            $observed.trackedDiffSha256
        }
        Assert ($digests[0] -cne $digests[1]) 'one byte difference was lost'

        # pipe の buffer を超える差分。終了を待ってから読む実装は止まる。
        $large = [Text.StringBuilder]::new()
        for ($i = 0; $i -lt 20000; $i++) { [void]$large.Append("line $i of a large change`n") }
        [IO.File]::WriteAllText($tracked, $large.ToString())
        $observed = Get-UnityRunSource -CheckoutRoot $fixture
        Assert ([IO.FileInfo]::new($tracked).Length -gt 100KB -and $observed.status -ceq 'observed' -and $observed.trackedDiffSha256 -ceq (Get-ExpectedDiffSha $fixture $head)) "large $($observed | ConvertTo-Json -Compress)"
        [void](Invoke-Git $fixture @('reset', '--quiet', '--hard', $head))

        # 未追跡は件数だけ。ignore 対象は数えない。
        [void][IO.Directory]::CreateDirectory((Join-Path $fixture 'ignored'))
        foreach ($name in @('new one.txt', '新規.txt', 'ignored/x.txt')) { [IO.File]::WriteAllText((Join-Path $fixture $name), 'x') }
        $untracked = Get-UnityRunSource -CheckoutRoot $fixture
        Assert ($untracked.untrackedCount -eq 2 -and $null -eq $untracked.trackedDiffSha256) "untracked $($untracked | ConvertTo-Json -Compress)"
    }

    # AC7: 確かめられない版を、確かめた版や差分なしとして書かない。
    Run 'ledger-source-failure-is-not-clean' {
        $loose = Join-Path $root 'loose'; [void][IO.Directory]::CreateDirectory($loose)
        Assert-Unavailable (Get-UnityRunSource -CheckoutRoot $loose) 'not a repo'
        Assert-Unavailable (Get-UnityRunSource -CheckoutRoot (Join-Path $root 'no such directory')) 'missing directory'
        Assert-Unavailable (Get-UnityRunSource -CheckoutRoot $loose -GitExecutable (Join-Path $root 'no-such-git.exe')) 'missing git'

        # 親の repo が ignore する、.git の無い下位の directory。3 つの Git の呼び出しは全部成功する。
        $parent = New-Repo 'parent'
        $inner = Join-Path $parent 'ignored/inner'; [void][IO.Directory]::CreateDirectory($inner)
        foreach ($arguments in @(@('rev-parse', '--show-prefix', 'HEAD'), @('diff', 'HEAD', '--binary'), @('ls-files', '--others', '--exclude-standard', '-z'))) { [void](Invoke-Git $inner $arguments) }
        Assert-Unavailable (Get-UnityRunSource -CheckoutRoot $inner) 'directory of a parent repo'

        # index の破損: rev-parse は成功し、diff が失敗する。
        $broken = New-Repo 'broken'
        [IO.File]::WriteAllText((Join-Path $broken '.git/index'), 'broken index')
        [void](Get-Head $broken)
        Assert-Unavailable (Get-UnityRunSource -CheckoutRoot $broken) 'broken index'
        # diff だけの失敗と ls-files だけの失敗。破損した index では両方が失敗し、片方の見落としが隠れる。
        foreach ($command in @('diff', 'ls-files')) {
            $wrapper = New-GitWrapper "fails-$command" "if `"%2`"==`"$command`" exit /b 128`n`"$git`" %*`nexit /b %errorlevel%"
            Assert-Unavailable (Get-UnityRunSource -CheckoutRoot $parent -GitExecutable $wrapper) "$command failure"
        }

        # 親の環境の GIT_DIR は別の repo を指していても使わない。
        $saved = @{}
        try {
            foreach ($pair in @(@('GIT_DIR', (Join-Path $broken '.git')), @('GIT_WORK_TREE', $broken))) { $saved[$pair[0]] = [Environment]::GetEnvironmentVariable($pair[0]); Set-EnvironmentValue $pair[0] $pair[1] }
            $observed = Get-UnityRunSource -CheckoutRoot $parent
        } finally { foreach ($key in $saved.Keys) { Set-EnvironmentValue $key $saved[$key] } }
        Assert ($observed.status -ceq 'observed' -and $observed.head -ceq (Get-Head $parent)) "GIT_DIR $($observed | ConvertTo-Json -Compress)"

        $linked = Join-Path $root 'linked'
        [void](Invoke-Git $parent @('worktree', 'add', '--quiet', '--detach', $linked))
        $observed = Get-UnityRunSource -CheckoutRoot $linked
        Assert ($observed.status -ceq 'observed' -and $observed.head -ceq (Get-Head $parent)) "linked worktree $($observed | ConvertTo-Json -Compress)"
    }

    # AC7・N6: 終わらない Git は期限で止め、自分が起こした親子を残さず、起動は続ける。
    # 子が標準出力を持ったまま残るので、親だけを止める実装と、出力の終わりを待つ実装は止まり続けるか、子を残す。
    Run 'ledger-source-has-a-time-limit' {
        $hangScript = Join-Path $root 'hanging git child.ps1'
        [IO.File]::WriteAllText($hangScript, @'
param([string]$PidPath, [string]$EventName)
[IO.File]::WriteAllText($PidPath, [string]$PID)
[void][Threading.EventWaitHandle]::OpenExisting($EventName).WaitOne()
'@, $utf8)
        [void](New-Event 'hang')
        $fixture = New-Repo 'time-limit'
        # wait: 親（cmd）が子を待つ。leave: 親は子を残して先に終わる。
        foreach ($case in @(@{ name='wait'; prefix='' }, @{ name='leave'; prefix='start "" /b ' })) {
            $pidPath = Join-Path $root "hang-$($case.name).pid"
            $wrapper = New-GitWrapper "hang-$($case.name)" "$($case.prefix)`"$pwshPath`" -NoProfile -File `"$hangScript`" `"$pidPath`" `"Local\$marker-hang`""
            $script:hangingGit = $wrapper
            $provider = New-UnityRunSlotProvider
            $provider.Enter = { param($RecordPath, $Identity) [pscustomobject]@{ Outcome='permitted'; Failure=@(); Slot=[pscustomobject]@{} } }
            $provider.Exit = { param($Slot, $Reason) }; $provider.Update = { param($Slot, $UnityPid) }
            $provider.Ledger.Root = Join-Path $root "hang-ledger-$($case.name)"
            # 子の pwsh が起動して PID を書くまでの時間を含む。
            $provider.Ledger.Source = { param($CheckoutRoot) Get-UnityRunSource -CheckoutRoot $CheckoutRoot -GitExecutable $script:hangingGit -TimeoutMilliseconds 6000 }
            $script:launches = 0
            $starter = { param($binary, $argv, $cwd) $script:launches++; throw 'fixture: launch reached' }
            $clock = [Diagnostics.Stopwatch]::StartNew()
            $result = Invoke-UnityTestRun -ProjectPath (Join-Path $fixture 'unity') -UnityExe $exe -OutputRoot (Join-Path $root 'out') -ProcessStarter $starter -RunSlot $provider
            $clock.Stop()
            Assert ([IO.File]::Exists($pidPath)) "$($case.name): the fake git child did not start before the limit"
            Assert ($script:launches -eq 1 -and $result.StepPath) "$($case.name): the run did not continue to the launch"
            $source = (Read-Record $provider.Ledger.Root '00000001.start.json').source
            Assert-Unavailable $source $case.name
            Assert ($source.failure -cmatch 'rev-parse.*期限') "$($case.name): failure $($source.failure)"
            Assert ($clock.Elapsed.TotalSeconds -lt 40) "$($case.name): took $($clock.Elapsed.TotalSeconds) s"
            # 停止の要求は同期ではないので、子の終了の signal を待ってから数える。
            try { $child = [Diagnostics.Process]::GetProcessById([int][IO.File]::ReadAllText($pidPath)); Assert ($child.WaitForExit(10000)) "$($case.name): the child of the fake git is alive" } catch [ArgumentException] { }
            $left = @(Get-MarkedProcesses "hang-$($case.name)")
            Assert ($left.Count -eq 0) "$($case.name): left $(@($left | ForEach-Object { "$($_.Name)/$($_.ProcessId)" }) -join ', ')"
        }
        # 読み取りと終了が済んだ後に期限を過ぎた場合。残り 0 の待ちは、済んだ物には成功を返すので、待ちだけでは見つからない。
        # 3 つの呼び出しが済んだ状態を偽の Git の口で作り、期限 -1（必ず過ぎている）と、過ぎていない期限を比べる。
        $module = Get-Module UnityRunLedger
        $original = & $module { ${function:Invoke-UnityRunSourceGit} }
        $script:gitCalls = 0
        $completed = {
            param([string]$GitExecutable, [string]$CheckoutRoot, [string[]]$Arguments, $Clock, [int]$TimeoutMilliseconds, $Hash)
            $script:gitCalls++
            $bytes = [Text.Encoding]::UTF8.GetBytes($(if ($Arguments[0] -ceq 'rev-parse') { "`n$('a' * 40)`n" } else { '' }))
            return [pscustomobject]@{ Length=[long]$bytes.Length; Bytes=$bytes }
        }
        try {
            & $module { param($body) ${function:script:Invoke-UnityRunSourceGit} = $body } $completed
            $inTime = Get-UnityRunSource -CheckoutRoot $fixture -TimeoutMilliseconds 60000
            $late = Get-UnityRunSource -CheckoutRoot $fixture -TimeoutMilliseconds -1
        } finally { & $module { param($body) ${function:script:Invoke-UnityRunSourceGit} = $body } $original }
        Assert ($script:gitCalls -eq 6 -and $inTime.status -ceq 'observed') "completed git: calls $($script:gitCalls), status $($inTime.status) $($inTime.failure)"
        Assert-Unavailable ([pscustomobject]$late) 'completed after the limit'
        Assert ($late.failure -cmatch '期限') "completed after the limit: failure $($late.failure)"
    }

    # AC9: 一巡の ID は、入口の引数を変えずに、環境変数で子の runner に届く。無ければ null で、起動は続く。
    Run 'ledger-round-comes-from-environment' {
        $fixture = New-Repo 'round'
        $ledger = Join-Path $root 'round-ledger'
        $before = [Environment]::GetEnvironmentVariable('OSM_UNITY_ROUND')
        try {
            Set-EnvironmentValue 'OSM_UNITY_ROUND' 'vr-l.round_1'
            Wait-Exit (Start-RunnerChild $fixture $ledger 'Finish') 'runner with a round'
            Set-EnvironmentValue 'OSM_UNITY_ROUND' $null
            Wait-Exit (Start-RunnerChild $fixture $ledger 'Finish') 'runner without a round'
        } finally { Set-EnvironmentValue 'OSM_UNITY_ROUND' $before }
        Assert ((Read-Record $ledger '00000001.start.json').round -ceq 'vr-l.round_1') 'round was not inherited'
        $none = Read-Record $ledger '00000002.start.json'
        Assert ($none.PSObject.Properties['round'] -and $null -eq $none.round) "round without the variable: $($none.round)"
        Assert ($null -eq (ConvertTo-UnityRunRound '') -and $null -eq (ConvertTo-UnityRunRound $null)) 'empty round'
    }

    # AC10: 既定の置き場と期限の値。見るだけで、実の置き場へは書かない。
    Run 'ledger-defaults-match-contract' {
        $expected = [IO.Path]::Combine([Environment]::GetFolderPath('UserProfile'), 'OneStarMaker', 'UnityRunAttempts', 'v1')
        $ledger = (New-UnityRunSlotProvider).Ledger
        Assert ((Get-UnityRunLedgerDefaultRoot) -ceq $expected -and $ledger.Root -ceq $expected) "default root $($ledger.Root)"
        Assert (-not $expected.StartsWith($repo, [StringComparison]::OrdinalIgnoreCase)) 'default root is inside the checkout'
        $defaults = @{}
        foreach ($p in (Get-Command Get-UnityRunSource).ScriptBlock.Ast.Body.ParamBlock.Parameters) { if ($null -ne $p.DefaultValue) { $defaults[$p.Name.VariablePath.UserPath] = $p.DefaultValue.SafeGetValue() } }
        Assert ($defaults.TimeoutMilliseconds -eq 30000 -and $defaults.GitExecutable -ceq 'git') "defaults $($defaults | ConvertTo-Json -Compress)"
        # 既定の口が、期限や Git を別の値に差し替えていない。
        Assert ($ledger.Source.ToString() -notmatch 'TimeoutMilliseconds|GitExecutable') "source mouth $($ledger.Source)"
    }
} finally {
    Stop-Children
    # 失敗した test が残した偽の Git だけを止める（command line にこの test の一時 directory の名前を持つ物）。
    foreach ($p in @(Get-MarkedProcesses $marker)) { try { [Diagnostics.Process]::GetProcessById([int]$p.ProcessId).Kill() } catch { } }
    $resolved = [IO.Path]::GetFullPath($root)
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    if (-not $resolved.StartsWith($temp, [StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -notlike 'osm-run-ledger-test-*') { throw 'unsafe cleanup path' }
    if ([IO.Directory]::Exists($resolved)) {
        # Git の object は読取り専用で、そのままでは消せない。
        foreach ($file in [IO.Directory]::EnumerateFiles($resolved, '*', [IO.SearchOption]::AllDirectories)) { [IO.File]::SetAttributes($file, [IO.FileAttributes]::Normal) }
        [IO.Directory]::Delete($resolved, $true)
    }
}
[Console]::WriteLine("Unity run ledger offline: $executed executed, $($failed.Count) failed")
if ($ResultPath) { [IO.File]::WriteAllText([IO.Path]::GetFullPath($ResultPath), (ConvertTo-Json -InputObject ([ordered]@{registered=@($registered);selected=@($selected);executed=@($executedNames);failed=@($failed)}) -Depth 6)) }
if ($failed.Count -gt 0) { exit 1 }
