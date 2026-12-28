<#
.SYNOPSIS
    Unity テストを実行し、XML、log、機械判定した step を保存する。
.DESCRIPTION
    各呼び出しを新しい GUID ディレクトリに保存する。結果の取得先は
    UNITY_TEST_RESULT marker の step.json。status と exitCode を読んで合否を判断する。
    Unity の起動前に tools/path-budget.json の path 予算（ルート、管理対象の repo 相対 path、
    出力 path）を検査し、違反があれば起動せずに name=path-budget の failed step を残す。
    その後、PC 全体の順番待ち（tools/Harness/UnityRunSlot.psm1）で slot と起動の許可を得てから Unity を起動する。
    待ちの上限（240 分）を過ぎた時、slot の置き場を使えない時、設定 file が不正な時は、起動せずに
    name=run-slot の failed step を残す。待ちの状態は標準出力の UNITY_RUN_SLOT の行と invocation の run-slot.json。
    起動ごとに、開始・実起動・終端の記録を worktree の外に残す（tools/Harness/UnityRunLedger.psm1）。開始を書けなければ
    起動しない。環境変数 OSM_UNITY_ROUND（任意）は、一巡の検証の run を束ねる ID として開始の記録に入る。
.PARAMETER Filter
    -testFilter の値。空なら全 EditMode テストを実行する。
.PARAMETER Platform
    -testPlatform の値。既定は EditMode。
.PARAMETER UnityRoot
    ProjectVersion.txt の版を探す Unity インストール親ディレクトリ。
.PARAMETER UnityExe
    実行ファイルを直接指定する。ProjectVersion の要求版とは別に記録する。
.PARAMETER WithGraphics
    -nographics を付けない。
.PARAMETER OutputRoot
    保存先の親ディレクトリ。既定はリポジトリ直下 TestResults。
.OUTPUTS
    exit 0 = step の status が passed。exit 1 = failed、または保存不能。
#>
[CmdletBinding()]
param(
    [string]$Filter = '',
    [string]$Platform = 'EditMode',
    [string]$UnityRoot = 'D:\UnityEditor',
    [string]$UnityExe = '',
    [switch]$WithGraphics,
    [switch]$ObserveUnity,
    [string]$OutputRoot = ''
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/UnityTestResult.psm1') -Force
Import-Module (Join-Path $PSScriptRoot 'Harness/Adapters/UnityTestOutput.psm1') -Force
Import-Module (Join-Path $PSScriptRoot 'Harness/UnityObservationResult.psm1') -Force
Import-Module (Join-Path $PSScriptRoot 'Harness/PathBudget.psm1') -Force
Import-Module (Join-Path $PSScriptRoot 'Harness/UnityProcess.psm1') -Force
Import-Module (Join-Path $PSScriptRoot 'Harness/UnityRunSlotPolicy.psm1') -Force
Import-Module (Join-Path $PSScriptRoot 'Harness/UnityRunSlot.psm1') -Force
Import-Module (Join-Path $PSScriptRoot 'Harness/UnityRunLedger.psm1') -Force

# process の開始・終了待機は runner が所有する。offline テストは起動の seam（Starter）だけを差し替える。
# 起動と待機の実体は UnityProcess.psm1 にあり、実機の検証の基盤（Scenario*.psm1）と同じ物を使う。
# OnPoll を渡した時は、終了を PollMilliseconds ごとに確かめ、その間に OnPoll（順番待ちの slot の早い返却）を呼ぶ。
# 待ちの合計は今と同じく期限なしで、終了の確認は handle の signal と終了コードだけで決める。
function Invoke-UnityTestProcess {
    param([string]$Executable, [string[]]$Arguments, [string]$WorkingDirectory,
        [scriptblock]$Starter = $null, [scriptblock]$OnStarted = $null, [scriptblock]$OnPoll = $null, $PollContext = $null, [int]$PollMilliseconds = 1000)
    $startedAt = $null
    $endedAt = $null
    $processId = $null
    $handle = $null
    # 起動の呼び出しそのものが失敗した印。StartedAt が無い事は、起動しなかった事の証拠にならない（結果ごと失われる事がある）。
    $launchFailed = $true
    $elapsed = [Diagnostics.Stopwatch]::new()
    try {
        # 窓は作らない（Start-UnityProcess の既定）。PID は起動の直後に固定される。
        $handle = if ($null -ne $Starter) { & $Starter $Executable $Arguments $WorkingDirectory }
            else { Start-UnityProcess -Executable $Executable -Arguments $Arguments -WorkingDirectory $WorkingDirectory }
        $launchFailed = $false
        $processId = $handle.Id
        $startedAt = $handle.StartedAt
        $elapsed.Start()
        # callback の失敗で Unity の待ちを抜けない（抜けると生きている Unity を残して slot を返す）。
        if ($null -ne $OnStarted) { try { & $OnStarted $handle $PollContext } catch { [Console]::Error.WriteLine("run-slot の更新に失敗しました: $($_.Exception.Message)") } }
        # 起動呼び出しの完了はテスト完了ではない。開始した process の終了まで期限なしで待つ。
        if ($null -ne $OnPoll) {
            while (-not [bool]$handle.WaitForExit($PollMilliseconds)) {
                try { & $OnPoll $PollContext } catch { [Console]::Error.WriteLine("run-slot の確認に失敗しました: $($_.Exception.Message)") }
            }
        }
        $wait = Wait-UnityProcess -Handle $handle
        $elapsed.Stop()
        $endedAt = [DateTimeOffset]::UtcNow.ToString('o')
        return [pscustomobject]@{ Id=$processId; StartedAt=$startedAt; EndedAt=$endedAt; DurationMs=$elapsed.ElapsedMilliseconds; ExitCode=$wait.ExitCode; Failure=''; LaunchFailed=$false }
    } catch {
        $elapsed.Stop()
        if ($null -ne $startedAt) { $endedAt = [DateTimeOffset]::UtcNow.ToString('o') }
        # ExitCode は終了を確かめた時だけ整数。起動できなかった時と待ちに失敗した時は $null のまま。
        return [pscustomobject]@{ Id=$processId; StartedAt=$startedAt; EndedAt=$endedAt; DurationMs=$(if ($null -ne $startedAt) { $elapsed.ElapsedMilliseconds } else { $null }); ExitCode=$null; Failure=$_.Exception.Message; LaunchFailed=$launchFailed }
    } finally { if ($null -ne $handle) { Close-UnityProcess -Handle $handle } }
}

function Test-UnityProjectLock {
    # 稼働中の Editor が持つ lock なら止め、前回の異常終了で残った非保持 lock だけを片付ける。
    param([string]$ProjectPath)
    Clear-UnityStaleProjectLock -ProjectPath $ProjectPath
}

function Get-EditorSettingsBytesHash([byte[]]$Bytes) {
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes)).ToLowerInvariant()
}

function Assert-EditorSettingsKnownDrift([byte[]]$Before, [byte[]]$After, [string]$RecoveryPath, [string]$InvocationId, [string]$Project) {
    # private復旧記録は同一invocation/projectの設定復元を確認する材料であり、asset差分の許容を拡げる根拠にはしない。
    if (-not [IO.File]::Exists($RecoveryPath)) { throw 'reload-settings原記録がありません' }
    $record = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($RecoveryPath)) -AsHashtable -DateKind String -Depth 8
    $keys = @('invocationId','projectPath','enterPlayModeOptionsEnabled','restored','enterPlayModeOptions')
    if ($record -isnot [Collections.IDictionary] -or $record.PSBase.Count -ne $keys.Count) { throw 'reload-settings原記録のkeyが不正です' }
    foreach ($key in $keys) { if (-not $record.Contains($key)) { throw "reload-settings原記録に$keyがありません" } }
    if ($record.invocationId -isnot [string] -or $record.projectPath -isnot [string] -or
        $record.enterPlayModeOptionsEnabled -isnot [bool] -or $record.restored -isnot [bool] -or
        ($record.enterPlayModeOptions -isnot [int] -and $record.enterPlayModeOptions -isnot [long]) -or
        $record.invocationId -cne $InvocationId -or $record.projectPath -cne $Project -or -not $record.restored) {
        throw 'reload-settings原記録の型・identity・復旧状態が不正です'
    }
    $utf8 = [Text.UTF8Encoding]::new($false, $true)
    $beforeText = $utf8.GetString($Before); $afterText = $utf8.GetString($After)
    $enabled = [regex]::Matches($beforeText, '(?m)^  m_EnterPlayModeOptionsEnabled: ([01])\r?$')
    $options = [regex]::Matches($beforeText, '(?m)^  m_EnterPlayModeOptions: (-?[0-9]+)\r?$')
    if ($enabled.Count -ne 1 -or $options.Count -ne 1 -or
        $record.enterPlayModeOptionsEnabled -ne ($enabled[0].Groups[1].Value -ceq '1') -or
        [long]$record.enterPlayModeOptions -ne [long]::Parse($options[0].Groups[1].Value)) {
        throw 'reload-settings原記録と取得前EditorSettings設定が一致しません'
    }
    # 許すのはUnity 6000.6による既知の二行だけ。その他の値・順序・改行・byteはすべて一致を要求する。
    $oldLine = '(?m)^  m_SerializeInlineMappingsOnOneLine: 1(?:\r?\n|$)'
    $newLine = '(?m)^  m_UseLegacyHierarchy: 0(?:\r?\n|$)'
    if ([regex]::Matches($beforeText, $oldLine).Count -ne 1 -or [regex]::Matches($afterText, $oldLine).Count -ne 0 -or
        [regex]::Matches($beforeText, $newLine).Count -ne 0 -or [regex]::Matches($afterText, $newLine).Count -ne 1 -or
        -not [string]::Equals([regex]::Replace($beforeText, $oldLine, ''), [regex]::Replace($afterText, $newLine, ''), [StringComparison]::Ordinal)) {
        throw 'EditorSettings差分が既知二行に限定されません'
    }
}

function Complete-ObservedEditorSettings([string]$Path, [byte[]]$Before, [string]$RecoveryPath, [string]$InvocationId, [string]$Project, [bool]$TerminalConfirmed) {
    $beforeHash = Get-EditorSettingsBytesHash $Before
    $afterHash = 'missing'; $restoreHash = 'missing'; $status = 'rejected'; $failure = ''; $reason = 'none'
    try {
        $after = [IO.File]::ReadAllBytes($Path)
        $afterHash = Get-EditorSettingsBytesHash $after
        $restoreHash = $afterHash
        # WaitForExit失敗ではPIDがあってもUnityが稼働中かもしれない。終了値を得るまでassetを戻さない。
        if (-not $TerminalConfirmed) { $reason = 'termination-unconfirmed'; throw 'Unity processの終了値を確認できずEditorSettingsを復元しません' }
        if ($afterHash -ceq $beforeHash) { $status = 'unchanged' }
        else {
            Assert-EditorSettingsKnownDrift $Before $after $RecoveryPath $InvocationId $Project
            # Unity終了後も再読取し、観測した差分以外へ変化していれば上書きしない。
            if (-not [Linq.Enumerable]::SequenceEqual([byte[]][IO.File]::ReadAllBytes($Path), [byte[]]$after)) { throw 'EditorSettingsが検査後に変化しました' }
            [IO.File]::WriteAllBytes($Path, $Before)
            $restoreHash = Get-EditorSettingsBytesHash ([IO.File]::ReadAllBytes($Path))
            if ($restoreHash -cne $beforeHash) { throw 'EditorSettings原bytes復元後のhashが一致しません' }
            $status = 'restored'
        }
    } catch {
        $failure = $_.Exception.Message
        if ($reason -ceq 'none') { $reason = 'cleanup-rejected' }
        try { if ([IO.File]::Exists($Path)) { $restoreHash = Get-EditorSettingsBytesHash ([IO.File]::ReadAllBytes($Path)) } }
        catch { $restoreHash = 'unreadable' }
    }
    [Console]::Out.WriteLine("OSM_EDITOR_SETTINGS beforeSha256=$beforeHash afterSha256=$afterHash restoreSha256=$restoreHash status=$status reason=$reason")
    return [pscustomobject]@{ Status=$status; Failure=$failure; BeforeSha256=$beforeHash; AfterSha256=$afterHash; RestoreSha256=$restoreHash }
}

function Get-UnityTestOutputPaths([psobject]$Output, [bool]$ObserveUnity) {
    # Unity native が書く XML / log と、pwsh が書く step。step は pwsh 7 なら長くても書けるが、
    # 理由付きの失敗 step を残せる長さかどうかを含めて同じ上限で判定する。
    $paths = [Collections.Generic.List[string]]::new()
    foreach ($path in @($Output.XmlPath, $Output.LogPath, $Output.StepPath)) { $paths.Add($path) }
    # 順番待ちの記録は pwsh が書く。一時 file（<path>.tmp）へ書いてから置き換えるので、長い方も入れる。
    $slotRecord = Get-UnityRunSlotRecordPath $Output
    $paths.Add($slotRecord)
    $paths.Add($slotRecord + '.tmp')
    if ($ObserveUnity) {
        # 観測の writer は Unity 内の Mono で動き、各 file を `<path>.<32 桁の GUID>.tmp` へ書いてから
        # 置き換える（TestObservationWriter.AtomicWrite）。最長になるのはこの一時 file。
        foreach ($path in @($Output.ProgressPath, $Output.ObservationPath, (Join-Path $Output.Directory 'reload-settings.json'))) {
            $paths.Add($path)
            $paths.Add($path + '.' + ('0' * 32) + '.tmp')
        }
    }
    return @($paths.ToArray())
}

function Invoke-PathBudgetPreflight {
    # 起動の時点の tree と出力先が tools/path-budget.json の予算に収まらなければ、Unity を起動せずに
    # path-budget の failed step を残す。予算内なら $null を返し、通常の実行へ進む。
    # 保証するのは起動の時点だけで、起動後の tree の変更や ignore 対象の生成物は対象外。
    param([psobject]$Output, [string]$RepoRoot, [string]$Project, [string]$Platform, [string]$Filter, [bool]$ObserveUnity, [Diagnostics.Stopwatch]$Clock)
    try { $violations = @(Get-PathBudgetLaunchViolations -Root $RepoRoot -OutputPaths (Get-UnityTestOutputPaths $Output $ObserveUnity)) }
    catch { $violations = @("path 予算を判定できません: $($_.Exception.Message)") }
    if ($violations.Count -eq 0) { return $null }
    foreach ($item in $violations) { [Console]::Error.WriteLine("path-budget: $item") }
    try {
        $step = [ordered]@{
            schemaVersion=1; recordKind='unity-test-step'; invocationId=$Output.InvocationId; name='path-budget'; kind='preflight'
            status='failed'; exitCode=1; failure=@($violations); argv=@(); cwd=$RepoRoot; projectPath=$Project; platform=$Platform; filter=$Filter
            durationMs=$Clock.ElapsedMilliseconds
        }
        $stepPath = Save-UnityTestStep -Output $Output -Step $step
        [Console]::Out.WriteLine("UNITY_TEST_RESULT $stepPath")
        return [pscustomobject]@{ ExitCode=1; StepPath=$stepPath; Status='failed' }
    } catch {
        [Console]::Error.WriteLine("Unity test の step を保存できません: $($_.Exception.Message)")
        return [pscustomobject]@{ ExitCode=1; StepPath=$null; Status='failed' }
    }
}

function Get-UnityRunSlotRecordPath([psobject]$Output) { return [IO.Path]::Combine($Output.Directory, 'run-slot.json') }

function New-UnityRunSlotProvider {
    # 順番待ちの既定（PC 全体の置き場、CIM の照会、実の時計）。offline テストは同じ形の偽物を渡す。
    # Ledger は試行の記録の口。Root は置き場で、offline テストは一時 directory へ向ける。
    return @{
        Enter = { param($RecordPath, $Identity) Enter-UnityRunSlot -RecordPath $RecordPath -Identity $Identity }
        Exit = { param($Slot, $Reason) Exit-UnityRunSlot -Slot $Slot -Reason $Reason }
        Update = { param($Slot, $UnityPid) Update-UnityRunSlot -Slot $Slot -UnityPid $UnityPid }
        Ledger = @{
            Root = Get-UnityRunLedgerDefaultRoot
            Source = { param($CheckoutRoot) Get-UnityRunSource -CheckoutRoot $CheckoutRoot }
            Start = { param($Root, $Fields) New-UnityRunAttempt -Root $Root @Fields }
            Launched = { param($Attempt, $Fields) Write-UnityRunLaunched -Attempt $Attempt @Fields }
            End = { param($Attempt, $Fields) Write-UnityRunEnd -Attempt $Attempt @Fields }
        }
    }
}

function Invoke-RunSlotPreflight {
    # 起動の許可を待つ。得られなければ Unity を起動せずに run-slot の failed step を残す（path 予算の preflight と同じ形）。
    # 許可を得たら slot と一巡の ID を返し、$null の Result で通常の実行へ進む。
    param([psobject]$Output, [hashtable]$RunSlot, [string]$RepoRoot, [string]$Project, [string]$Platform, [string]$Filter, [bool]$WithGraphics, [Diagnostics.Stopwatch]$Clock)
    $identity = [ordered]@{ checkoutRoot=$RepoRoot; filter=$Filter; platform=$Platform; withGraphics=$WithGraphics }
    $entered = $null
    # 一巡の ID の誤りは、最大 240 分の待ちの後でなく、札を取る前に止める。
    try { $round = ConvertTo-UnityRunRound $env:OSM_UNITY_ROUND }
    catch { $entered = [pscustomobject]@{ Outcome='round-invalid'; Failure=@('run-ledger-round-invalid', $_.Exception.Message); Slot=$null } }
    try { if ($null -eq $entered) { $entered = & $RunSlot.Enter (Get-UnityRunSlotRecordPath $Output) $identity } }
    catch { $entered = [pscustomobject]@{ Outcome='unavailable'; Failure=@('run-slot-unavailable', "順番待ちを始められません: $($_.Exception.Message)"); Slot=$null } }
    if ($null -ne $entered -and $entered.Outcome -ceq 'permitted') { return [pscustomobject]@{ Slot=$entered.Slot; Round=$round; Result=$null } }
    $failure = @($(if ($null -ne $entered) { $entered.Failure } else { @('run-slot-unavailable', '順番待ちの結果がありません') }))
    foreach ($item in $failure) { [Console]::Error.WriteLine("run-slot: $item") }
    try {
        $step = [ordered]@{
            schemaVersion=1; recordKind='unity-test-step'; invocationId=$Output.InvocationId; name='run-slot'; kind='preflight'
            status='failed'; exitCode=1; failure=@($failure); argv=@(); cwd=$RepoRoot; projectPath=$Project; platform=$Platform; filter=$Filter
            durationMs=$Clock.ElapsedMilliseconds
        }
        $stepPath = Save-UnityTestStep -Output $Output -Step $step
        [Console]::Out.WriteLine("UNITY_TEST_RESULT $stepPath")
        return [pscustomobject]@{ Slot=$null; Result=[pscustomobject]@{ ExitCode=1; StepPath=$stepPath; Status='failed' } }
    } catch {
        [Console]::Error.WriteLine("Unity test の step を保存できません: $($_.Exception.Message)")
        return [pscustomobject]@{ Slot=$null; Result=[pscustomobject]@{ ExitCode=1; StepPath=$null; Status='failed' } }
    }
}

function Exit-RunnerSlot([psobject]$State, [string]$Reason) {
    # slot は 1 回だけ返す。返却の失敗（記録の書込みなど）は Unity の待ちと step に伝えない。
    if ($State.Released) { return }
    $State.Released = $true
    try { & $State.RunSlot.Exit $State.Slot $Reason } catch { [Console]::Error.WriteLine("run-slot を返す処理に失敗しました: $($_.Exception.Message)") }
}

function Assert-RunnerLedger([hashtable]$RunSlot) {
    # 口の無い provider（偽物の作り忘れ）を、既定の置き場で補わない。test の run が本物の記録に混ざる。
    $ledger = $RunSlot['Ledger']
    foreach ($name in @('Source', 'Start', 'Launched', 'End')) {
        if ($ledger -isnot [hashtable] -or $ledger[$name] -isnot [scriptblock]) { throw "run-ledger-unavailable: 試行の記録の口（$name）がありません" }
    }
}

function Start-RunnerAttempt([psobject]$State, [hashtable]$Fields) {
    # 開始の記録を書けなければ投げ、Unity を起動させない（記録の無い起動を作らない）。
    try { $State.Attempt = & $State.RunSlot.Ledger.Start $State.RunSlot.Ledger.Root $Fields }
    catch { throw "run-ledger-unavailable: 試行の開始を記録できません: $($_.Exception.Message)" }
}

function Write-RunnerLaunched([psobject]$State, $Handle) {
    # 起動の後の記録の失敗は、Unity の待ち・合否・終了コードに伝えない（終端も同じ）。
    try { & $State.RunSlot.Ledger.Launched $State.Attempt @{ UnityPid=$Handle.Id; StartedAt=$Handle.StartedAt } }
    catch { [Console]::Error.WriteLine("run-ledger の実起動を書けません: $($_.Exception.Message)") }
}

function Write-RunnerEnd([psobject]$State, [psobject]$Process, [AllowNull()] $StepPath, [AllowNull()] $Policy) {
    # 終わり方は、確かめた事実だけで決める。起動の呼び出しが返った後に値が失われた時（終了コードを得た後の Close の
    # 例外を含む）は exit-unconfirmed で、起動しなかったとも終わったとも書かない。
    # finally からは呼ばない。Ctrl+C や kill で終わりを見ていない試行は、終端が無いまま残す。
    if ($null -eq $State.Attempt) { return }
    $outcome = if ($Process.LaunchFailed) { 'not-launched' } elseif ($Process.ExitCode -is [int]) { 'exited' } else { 'exit-unconfirmed' }
    try {
        & $State.RunSlot.Ledger.End $State.Attempt @{
            Outcome=$outcome; Failure=$(if ($Process.Failure) { [string]$Process.Failure } else { $null }); Process=$Process
            StepPath=$StepPath
            StepStatus=$(if ($null -ne $StepPath) { $Policy.status } else { $null })
            StepExitCode=$(if ($null -ne $StepPath) { $Policy.exitCode } else { $null })
        }
    } catch { [Console]::Error.WriteLine("run-ledger の終端を書けません: $($_.Exception.Message)") }
}

function Read-UnityResultsTail([string]$Path) {
    # 完成の判定は root が閉じたかだけを見るので、XML の末尾だけを読む。Unity の書込みを妨げない mode で開く。
    try {
        $stream = [IO.FileStream]::new($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
        try {
            if ($stream.Length -gt 4096) { [void]$stream.Seek(-4096, [IO.SeekOrigin]::End) }
            return [IO.StreamReader]::new($stream, [Text.UTF8Encoding]::new($false)).ReadToEnd()
        } finally { $stream.Dispose() }
    } catch { return $null }
}

function Invoke-RunnerSlotPoll([psobject]$State) {
    # Unity が生きている間の確認。自分の results.xml の完成を最初に見た時刻から 120 秒（Policy の規則）を過ぎたら、
    # Unity の終了を待ち続けたまま slot を返す（終了 stall の Unity が PC 全体の run を止め続けないため）。
    if ($State.Released) { return }
    $text = Read-UnityResultsTail $State.XmlPath
    $now = & $State.Now
    if ($null -eq $State.XmlCompletedAt -and (Test-UnityResultsXmlComplete $text)) { $State.XmlCompletedAt = $now }
    if ($null -ne $State.XmlCompletedAt -and (Test-UnityRunPastXmlGrace -XmlText $text -CompletedAtUtc $State.XmlCompletedAt -NowUtc $now)) { Exit-RunnerSlot $State 'xml-grace' }
}

function Invoke-UnityTestRun {
    param(
        [string]$Filter = '', [string]$Platform = 'EditMode', [string]$UnityRoot = 'D:\UnityEditor',
        [string]$UnityExe = '', [bool]$WithGraphics = $false, [bool]$ObserveUnity = $false, [string]$OutputRoot = '',
        [string]$ProjectPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'unity'),
        # 以下は offline テスト専用の差し替え口（公開 CLI の引数ではない）。起動の seam は UnityProcess.psm1 の handle の形を返す。
        [scriptblock]$ProcessStarter = $null, [scriptblock]$Now = { [DateTimeOffset]::UtcNow }, [hashtable]$RunSlot = $null, [int]$PollMilliseconds = 1000
    )
    if ($null -eq $RunSlot) { $RunSlot = New-UnityRunSlotProvider }
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $project = [IO.Path]::GetFullPath($ProjectPath)
    $repoRoot = Split-Path -Parent $project
    $output = $null
    try {
        # 保存先の確保を最初に行う。ここで失敗したら Unity を起動せず、step/marker も残せない。
        $root = if ($OutputRoot) { $OutputRoot } else { Join-Path $repoRoot 'TestResults' }
        $output = New-UnityTestOutput -OutputRoot $root
    } catch {
        [Console]::Error.WriteLine("Unity test の出力先を確保できません: $($_.Exception.Message)")
        return [pscustomobject]@{ ExitCode=1; StepPath=$null; Status='failed' }
    }

    $preflight = Invoke-PathBudgetPreflight -Output $output -RepoRoot $repoRoot -Project $project -Platform $Platform -Filter $Filter -ObserveUnity $ObserveUnity -Clock $clock
    if ($null -ne $preflight) { return $preflight }

    $entered = Invoke-RunSlotPreflight -Output $output -RunSlot $RunSlot -RepoRoot $repoRoot -Project $project -Platform $Platform -Filter $Filter -WithGraphics $WithGraphics -Clock $clock
    if ($null -ne $entered.Result) { return $entered.Result }
    # slot は Unity の終了（または XML の完成から 120 秒）で返し、どの経路で抜けても finally で返す。
    # Attempt は開始の記録を書いた試行。$null の間は、この run は試行に数えない。
    $slotState = [pscustomobject]@{ RunSlot=$RunSlot; Slot=$entered.Slot; Released=$false; XmlPath=$output.XmlPath; XmlCompletedAt=$null; Now=$Now; Attempt=$null }
    try {
    $requestedVersion = 'unknown'
    $executableVersion = 'unknown'
    $executable = ''
    $arguments = @()
    $editorSettingsBefore = $null
    $editorSettingsPath = Join-Path $project 'ProjectSettings/EditorSettings.asset'
    $process = [pscustomobject]@{ Id=$null; StartedAt=$null; EndedAt=$null; DurationMs=$null; ExitCode=$null; Failure=''; LaunchFailed=$false }
    $stepPath = $null
    $orchestrationFailure = [Collections.Generic.List[string]]::new()
    try {
        if ($ObserveUnity -and $Platform -cne 'EditMode') { throw '-ObserveUnity は EditMode 専用です' }
        # 要求版と実ファイル版は別の観測値。明示 UnityExe でも要求版を ProjectVersion から残す。
        $requestedVersion = Get-UnityRequestedVersion -ProjectPath $project
        $executable = Resolve-UnityExecutablePath -RequestedVersion $requestedVersion -UnityRoot $UnityRoot -UnityExe $UnityExe
        $executableVersion = Get-UnityExecutableVersion -Executable $executable
        # 元の版は許可の後に採る（順番待ちの間に作業ツリーが変わる）。project lock の確認より先に採るのは、
        # 確認と起動の間に Git の時間を挟まないため。
        Assert-RunnerLedger $RunSlot
        $source = & $RunSlot.Ledger.Source $repoRoot
        Test-UnityProjectLock $project
        if ($ObserveUnity) { $editorSettingsBefore = [IO.File]::ReadAllBytes($editorSettingsPath) }
        $arguments = @('-batchmode', '-projectPath', $project, '-runTests', '-testPlatform', $Platform,
            '-testResults', $output.XmlPath, '-logFile', $output.LogPath)
        if (-not $WithGraphics) { $arguments = @('-nographics') + $arguments }
        # Unity は空の -testFilter を渡すと 0 件になる。
        if ($Filter) { $arguments += @('-testFilter', $Filter) }
        if ($ObserveUnity) { $arguments += @('-osmTestInvocation', $output.InvocationId, '-osmTestObservation', (Get-UnityObservationArgumentPath $output.ObservationPath)) }
        Start-RunnerAttempt $slotState @{ InvocationId=$output.InvocationId; Round=$entered.Round; OutputDirectory=$output.Directory; CheckoutRoot=$repoRoot
            Filter=$Filter; Platform=$Platform; WithGraphics=$WithGraphics; Executable=$executable; Argv=([string[]]$arguments); Source=$source }
        $process = Invoke-UnityTestProcess -Executable $executable -Arguments ([string[]]$arguments) -WorkingDirectory $repoRoot -Starter $ProcessStarter `
            -OnStarted { param($handle, $state) Write-RunnerLaunched $state $handle; & $state.RunSlot.Update $state.Slot $handle.Id } -OnPoll { param($state) Invoke-RunnerSlotPoll $state } `
            -PollContext $slotState -PollMilliseconds $PollMilliseconds
        if ($process.Failure) { $orchestrationFailure.Add([string]$process.Failure) }
    # 起動前の失敗も、確保済みディレクトリへ failed step として残す。
    } catch {
        $orchestrationFailure.Add($_.Exception.Message)
        # 起動の呼び出しの後に結果ごと失われた時は、$process は初期値のまま（LaunchFailed=$false）。理由だけを終端へ渡す。
        # Failure は step にも policy にも直接は入らないので、step の中身は変わらない。
        if ($null -ne $slotState.Attempt) { $process.Failure = $_.Exception.Message }
    }
    # Unity の終了を確かめた後（起動しなかった時を含む）、step の保存より先に返す。
    Exit-RunnerSlot $slotState $(if ($null -eq $process.StartedAt) { 'not-launched' } elseif ($process.ExitCode -is [int]) { 'unity-exited' } else { 'unity-wait-failed' })

    if ($ObserveUnity -and $null -ne $editorSettingsBefore) {
        $cleanup = Complete-ObservedEditorSettings $editorSettingsPath $editorSettingsBefore (Join-Path $output.Directory 'reload-settings.json') $output.InvocationId $project ($process.ExitCode -is [int])
        if ($cleanup.Failure) { $orchestrationFailure.Add("EditorSettings cleanup拒否: $($cleanup.Failure)") }
    }

    try {
        # 生 XML/log を先に採取して policy に渡す。欠落を古い run のファイルで補わない。
        $evidence = Read-UnityTestOutput $output -ObserveUnity $ObserveUnity
        foreach ($item in $evidence.Failure) { $orchestrationFailure.Add($item) }
        $policy = Get-UnityTestResult -XmlText $evidence.XmlText -LogText $evidence.LogText -ProcessExitCode $process.ExitCode -OrchestrationFailure $orchestrationFailure.ToArray()
        $observation = $null
        if ($ObserveUnity) {
            # expected PID は Unity の自己申告から作らず、起動直後の process seam が返す値を使う。
            $expectedPid = if ($null -ne $process.Id) { [int]$process.Id } else { 0 }
            $requireReload = $Filter -ceq 'OneStarMaker.Tests.Editor.TestObservation.ObservationReloadTests.RealDomainReloadRoundTrip'
            $observation = Get-UnityObservationResult -XmlText $evidence.XmlText -ObservationText $evidence.ObservationText -ProgressText $evidence.ProgressText -LogText $evidence.LogText -ExpectedInvocation $output.InvocationId -ExpectedProject $project -ExpectedPid $expectedPid -ExpectedPath $output.ObservationPath -RequireReload $requireReload
            if ($observation.status -cne 'complete' -or $null -eq $process.ExitCode -or [long]$process.ExitCode -ne 0) {
                $failures = [Collections.Generic.List[string]]::new()
                foreach ($item in $policy.failure) { $failures.Add([string]$item) }
                foreach ($item in $observation.failure) { $failures.Add([string]$item) }
                if ($null -ne $process.ExitCode -and [long]$process.ExitCode -ne 0) { $failures.Add('観測 required は Unity process exit 0 が必要です') }
                $policy.status = 'failed'; $policy.exitCode = 1; $policy.failure = @($failures.ToArray())
            }
        }
        $clock.Stop()
        $step = [ordered]@{
            schemaVersion=$(if ($ObserveUnity) { 2 } else { 1 }); recordKind='unity-test-step'; invocationId=$output.InvocationId; name='unity-tests'; kind='test'
            status=$policy.status; exitCode=$policy.exitCode; failure=@($policy.failure)
            argv=@($arguments); cwd=$repoRoot; projectPath=$project; platform=$Platform; filter=$Filter; withGraphics=$WithGraphics
            unity=[ordered]@{ executablePath=$executable; requestedVersion=$requestedVersion; executableVersion=$executableVersion }
            process=[ordered]@{ startedAt=$process.StartedAt; endedAt=$process.EndedAt; exitCode=$process.ExitCode }
            durationMs=$clock.ElapsedMilliseconds
            timing=[ordered]@{ processDurationMs=$process.DurationMs; xmlDurationSeconds=$policy.xmlDurationSeconds; xmlStartedAt=$policy.xmlStartedAt; xmlEndedAt=$policy.xmlEndedAt
                unityMarkers=$(if ($null -ne $observation -and $observation.status -ceq 'complete') { [ordered]@{status='observed'; clock=$observation.clock; path=$output.ObservationPath} } elseif ($ObserveUnity) { [ordered]@{status=$observation.status} } else { [ordered]@{status='unknown'} })
                loadedAssemblies=$(if ($null -ne $observation -and $observation.status -ceq 'complete') { [ordered]@{status='observed'; assemblies=@($observation.assemblies); path=$output.ObservationPath} } elseif ($ObserveUnity) { [ordered]@{status=$observation.status} } else { [ordered]@{status='unknown'} }) }
            counts=$policy.counts; cases=@($policy.cases); compileErrors=@($policy.compileErrors)
            logs=@($evidence.Logs); logHash=$evidence.LogHash
        }
        if ($ObserveUnity) {
            $step.process.id = $process.Id
            $step.observation = [ordered]@{ required=$true; path=$output.ObservationPath; sha256=$evidence.ObservationHash
                progressPath=$output.ProgressPath; progressSha256=$evidence.ProgressHash; status=$observation.status; failure=@($observation.failure) }
        }
        # marker は step が一度だけ保存された後の取得先通知。status の代用品ではない。
        $stepPath = Save-UnityTestStep -Output $output -Step $step
        Write-RunnerEnd $slotState $process $stepPath $policy
        [Console]::Out.WriteLine("UNITY_TEST_RESULT $stepPath")
        return [pscustomobject]@{ ExitCode=$policy.exitCode; StepPath=$stepPath; Status=$policy.status }
    } catch {
        # 成功 XML があっても step を確定できなければ、成功を示す marker は出さない。
        [Console]::Error.WriteLine("Unity test の step を保存できません: $($_.Exception.Message)")
        # step を保存した後の失敗（marker の出力など）では書かない。終端は保存の直後に試みてあり、
        # ここで書くと「保存できなかった」という誤った終端になりうる。
        if ($null -eq $stepPath) { Write-RunnerEnd $slotState $process $null $null }
        return [pscustomobject]@{ ExitCode=1; StepPath=$null; Status='failed' }
    }
    } finally { Exit-RunnerSlot $slotState 'runner-finished' }
}

# dot-source は内部 process seam を使う offline テスト専用。公開 CLI は上の引数だけ。
if ($MyInvocation.InvocationName -ne '.') {
    $result = Invoke-UnityTestRun -Filter $Filter -Platform $Platform -UnityRoot $UnityRoot -UnityExe $UnityExe -WithGraphics ([bool]$WithGraphics) -ObserveUnity ([bool]$ObserveUnity) -OutputRoot $OutputRoot
    exit $result.ExitCode
}
