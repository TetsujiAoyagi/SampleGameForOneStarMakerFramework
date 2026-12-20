Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Unity の run の PC 全体の順番待ちの判断（状態を持たない純粋な関数）。
# I/O（slot の file、札、CIM の照会、記録の書込み）は UnityRunSlot.psm1 が持ち、ここへは読んだ値だけを渡す。
# runner（tools/run-tests.ps1）の XML の完成の後の返却と、見張り（watch-unity-run.ps1）の打ち切りの時刻も
# ここの関数を使い、同じ規則を二重に書かない。規則と理由は tools/Harness/README.md の順番待ちの節。
# command line の分割は見張りと同じ Split-WindowsCommandLine を使う（停止の関数は呼ばない）。
Import-Module (Join-Path $PSScriptRoot 'WatchUnityRun.psm1')

# 待ちの上限。札を取ってから起動の許可までの合計で数え、引数にしない（担当が渡す値を作らない）。
$script:WaitLimitMinutes = 240
# results.xml の root が閉じてから、その run を数えなくなる（runner は slot を返す）までの秒数。
# watch-unity-run.ps1 の -GraceSeconds の既定と同じ値。変える時は両方を揃える。
$script:XmlGraceSeconds = 120
# 待ちの間に同じ状態でも行を出す間隔。
$script:ReportIntervalMinutes = 5

function Get-UnityRunSlotLimits {
    return [pscustomobject]@{ WaitLimitMinutes=$script:WaitLimitMinutes; XmlGraceSeconds=$script:XmlGraceSeconds; ReportIntervalMinutes=$script:ReportIntervalMinutes }
}

function ConvertTo-UtcDateTime($Value) {
    if ($null -eq $Value) { return $null }
    if ($Value -is [DateTimeOffset]) { return $Value.UtcDateTime }
    if ($Value -is [DateTime]) { return $Value.ToUniversalTime() }
    $parsed = [DateTimeOffset]::MinValue
    if ([DateTimeOffset]::TryParse([string]$Value, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AssumeUniversal, [ref]$parsed)) { return $parsed.UtcDateTime }
    return $null
}

function Test-UnityResultsXmlComplete {
    # 完成の合図は root（</test-run>）が閉じた事。見張りの判定と同じ。
    param([AllowNull()] [string]$Text)
    return ($null -ne $Text -and $Text.TrimEnd().EndsWith('</test-run>'))
}

function Test-UnityRunPastXmlGrace {
    # results.xml が完成し、CompletedAtUtc から XmlGraceSeconds 以上たったか。
    # runner は自分の XML の完成を poll で最初に見た時刻を、lock を持たない Unity は XML の最終書込みの時刻を渡す。
    # ProcessCreatedUtc を渡した時は、最終書込みが process の作成より後の時だけ完成と読む
    # （前の run の完成した XML の path を -testResults に渡して起動した batch を、完成と読まないため）。
    param([AllowNull()] [string]$XmlText, [AllowNull()] $CompletedAtUtc, [Parameter(Mandatory)] $NowUtc, [AllowNull()] $ProcessCreatedUtc = $null)
    if (-not (Test-UnityResultsXmlComplete $XmlText)) { return $false }
    $completed = ConvertTo-UtcDateTime $CompletedAtUtc
    if ($null -eq $completed) { return $false }
    $created = ConvertTo-UtcDateTime $ProcessCreatedUtc
    if ($null -ne $ProcessCreatedUtc -and ($null -eq $created -or $completed -le $created)) { return $false }
    return ((ConvertTo-UtcDateTime $NowUtc) - $completed).TotalSeconds -ge $script:XmlGraceSeconds
}

function Get-UnityArgumentValue([string[]]$Argv, [string]$Name) {
    # 名前つきの引数の値（大小文字を区別しない）。無いか 2 回以上あれば $null。
    $values = @(for ($i = 1; $i -lt $Argv.Count - 1; $i++) { if ([string]::Equals($Argv[$i], $Name, [StringComparison]::OrdinalIgnoreCase)) { $Argv[$i + 1] } })
    if ($values.Count -ne 1) { return $null }
    return $values[0]
}

function Get-UnityProcessArguments {
    # Unity.exe の command line から、数え方に要る欄だけを読む。読めなければ Readable=$false。
    param([AllowNull()] [string]$CommandLine)
    $empty = [pscustomobject]@{ Readable=$false; Batch=$false; ImportWorker=$false; ProjectPath=$null; Mode=$null; TestResults=$null }
    if ([string]::IsNullOrWhiteSpace($CommandLine)) { return $empty }
    try { $argv = @(Split-WindowsCommandLine $CommandLine) } catch { return $empty }
    $rest = @($argv | Select-Object -Skip 1)
    $has = { param($name) @($rest | Where-Object { [string]::Equals($_, $name, [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0 }
    # import worker は親の Unity が起こす子で、`-batchMode` を持つが run ではない（2026-12-20 の観測:
    # `-name AssetImportWorkerHW0 … -parentPid <親> … -nographics -name AssetImport`）。`-name` は 2 回現れるので、
    # 1 つの値を決める読み方をせず、どれかの値が AssetImportWorker で始まれば import worker と読み、batch の run と数えない。
    $names = @(for ($i = 1; $i -lt $argv.Count - 1; $i++) { if ([string]::Equals($argv[$i], '-name', [StringComparison]::OrdinalIgnoreCase)) { $argv[$i + 1] } })
    $worker = @($names | Where-Object { $_.StartsWith('AssetImportWorker', [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0
    $mode = if (& $has '-runTests') { 'runTests' } elseif (& $has '-executeMethod') { 'executeMethod' } else { $null }
    return [pscustomobject]@{ Readable=$true; Batch=[bool](& $has '-batchmode'); ImportWorker=$worker
        ProjectPath=(Get-UnityArgumentValue $argv '-projectPath'); Mode=$mode; TestResults=(Get-UnityArgumentValue $argv '-testResults') }
}

function Test-UnityProcessOwnedByHolder {
    # 生きている slot の持ち主の runner の子か。親の PID が一致し、作成が runner の作成より後の時だけ
    # （runner が死んで PID が再利用されても、古い Unity を新しい process の子と読まない）。
    param([Parameter(Mandatory)] $Process, [AllowEmptyCollection()] [object[]]$Holders = @())
    $created = ConvertTo-UtcDateTime $Process.CreationDate
    foreach ($holder in $Holders) {
        if ($null -eq $holder -or $null -eq $holder.RunnerPid) { continue }
        $runnerCreated = ConvertTo-UtcDateTime $holder.RunnerCreatedAt
        if ([int]$Process.ParentProcessId -eq [int]$holder.RunnerPid -and $null -ne $created -and $null -ne $runnerCreated -and $created -ge $runnerCreated) { return $true }
    }
    return $false
}

function Get-UnityProcessClass {
    # 1 つの Unity.exe を分類する。数えるのは 'counted'（lock を持たない batch の Unity）だけ。
    #   unreadable    : command line を読めない（別の権限の process）。数えない（known limits）
    #   import-worker : 親の Unity の asset import worker
    #   editor        : 窓のある Editor（-batchmode が無い）。数えないが表示する
    #   holder        : 生きている slot の持ち主の runner が起動した Unity（持ち主の側で数える）
    #   past-xml-grace: -testResults の XML が完成し、最終書込みから XmlGraceSeconds 以上（終了だけを待つ）
    # Xml は -testResults の file を I/O の側で読んだ値（Text と LastWriteUtc。読めなければ $null）。
    param([Parameter(Mandatory)] $Process, [Parameter(Mandatory)] $Arguments, [AllowNull()] $Xml = $null,
        [AllowEmptyCollection()] [object[]]$Holders = @(), [Parameter(Mandatory)] $NowUtc)
    if (-not $Arguments.Readable) { return 'unreadable' }
    if ($Arguments.ImportWorker) { return 'import-worker' }
    if (-not $Arguments.Batch) { return 'editor' }
    if (Test-UnityProcessOwnedByHolder -Process $Process -Holders $Holders) { return 'holder' }
    if ($null -ne $Arguments.TestResults -and $null -ne $Xml -and
        (Test-UnityRunPastXmlGrace -XmlText $Xml.Text -CompletedAtUtc $Xml.LastWriteUtc -NowUtc $NowUtc -ProcessCreatedUtc $Process.CreationDate)) { return 'past-xml-grace' }
    return 'counted'
}

function Test-UnityRunSlotMayAcquire {
    # 札の順（FIFO）。自分より古い生きている札のうち slot をまだ持たない物の数が、空いている slot の数より小さい時だけ取りに行く。
    param([Parameter(Mandatory)] [int]$OlderWaitingTickets, [Parameter(Mandatory)] [int]$FreeSlots)
    return $OlderWaitingTickets -lt $FreeSlots
}

function Test-UnityRunLaunchPermitted {
    # slot を持った run が起動してよいか。許可済みの他の持ち主、札が自分より古い未許可の他の持ち主、
    # lock を持たない batch の Unity の和が上限より小さい時だけ。札が新しい未許可の持ち主は数えないので、
    # 上限を下げた後も未許可の持ち主同士が互いを待ち合わず、許可は札の順に 1 つずつ下りる。
    param([Parameter(Mandatory)] [int]$PermittedHolders, [Parameter(Mandatory)] [int]$OlderUnpermittedHolders,
        [Parameter(Mandatory)] [int]$LocklessUnity, [Parameter(Mandatory)] [int]$MaxRuns)
    return ($PermittedHolders + $OlderUnpermittedHolders + $LocklessUnity) -lt $MaxRuns
}

function Test-UnityRunSlotWaitExpired {
    param([Parameter(Mandatory)] $TicketCreatedUtc, [Parameter(Mandatory)] $NowUtc)
    return ((ConvertTo-UtcDateTime $NowUtc) - (ConvertTo-UtcDateTime $TicketCreatedUtc)).TotalMinutes -ge $script:WaitLimitMinutes
}

function ConvertFrom-UnityRunSlotConfig {
    # PC 全体の設定 file。無ければ上限 1（I/O の側が Text=$null で呼ぶ）。それ以外の形は不正で、既定へ戻さない。
    # [string] にすると $null が空文字に変わり、file が無い事と空の file を区別できないので object で受ける。
    param([AllowNull()] [object]$Text)
    if ($null -eq $Text) { return [pscustomobject]@{ Valid=$true; MaxRuns=1; Failure=$null } }
    $invalid = { param($why) [pscustomobject]@{ Valid=$false; MaxRuns=$null; Failure="config.json が不正です: $why" } }
    try { $value = ConvertFrom-Json -InputObject ([string]$Text) -AsHashtable -Depth 4 } catch { return & $invalid 'JSON として読めません' }
    if ($value -isnot [Collections.IDictionary]) { return & $invalid 'object ではありません' }
    $keys = @($value.Keys | ForEach-Object { [string]$_ } | Sort-Object)
    if (($keys -join ',') -cne 'maxRuns,schemaVersion') { return & $invalid "key は schemaVersion と maxRuns だけです（$($keys -join ',')）" }
    $isInt = { param($v) $v -is [int] -or $v -is [long] }
    if (-not (& $isInt $value.schemaVersion) -or $value.schemaVersion -ne 1) { return & $invalid 'schemaVersion は 1 です' }
    if (-not (& $isInt $value.maxRuns) -or $value.maxRuns -lt 1 -or $value.maxRuns -gt 2) { return & $invalid 'maxRuns は 1 か 2 です' }
    return [pscustomobject]@{ Valid=$true; MaxRuns=[int]$value.maxRuns; Failure=$null }
}

function Get-UnityRunSlotWaitKey {
    # 待つ相手が変わったかの比較に使う値。slot の持ち主の札と、数える Unity の PID と、照会の失敗の有無。
    param([AllowEmptyCollection()] [object[]]$Holders = @(), [AllowEmptyCollection()] [object[]]$Lockless = @(), [AllowNull()] [string]$QueryFailure = $null)
    $h = @($Holders | ForEach-Object { "$($_.ticket)#$($_.slotIndex)" } | Sort-Object)
    $l = @($Lockless | ForEach-Object { [string]$_.pid } | Sort-Object)
    return "holders=$($h -join ',');unity=$($l -join ',');query=$([bool]$QueryFailure)"
}

function Get-UnityRunSlotTargetSummary {
    # 上限で諦めた時の failure に書く、最後に待っていた相手の 1 行。
    param([AllowEmptyCollection()] [object[]]$Holders = @(), [AllowEmptyCollection()] [object[]]$Lockless = @(), [AllowNull()] [string]$QueryFailure = $null, [int]$AheadTickets = 0)
    $parts = [Collections.Generic.List[string]]::new()
    foreach ($h in $Holders) { $parts.Add("slot $($h.slotIndex) の持ち主（checkout $($h.checkoutRoot)、filter '$($h.filter)'、runner PID $($h.runnerPid)、Unity PID $($h.unityPid)、許可 $($h.launchPermittedAt)）") }
    foreach ($u in $Lockless) { $parts.Add("lock を持たない Unity（PID $($u.pid)、$($u.mode)、projectPath $($u.projectPath)、testResults $($u.testResults)）") }
    if ($QueryFailure) { $parts.Add("process の照会の失敗（$QueryFailure）") }
    if ($AheadTickets -gt 0) { $parts.Add("前の札 $AheadTickets 件") }
    if ($parts.Count -eq 0) { return '最後に待っていた相手: なし' }
    return '最後に待っていた相手: ' + ($parts -join ' / ')
}

function Get-UnityRunSlotWaitedSeconds {
    # 札を取ってから、起動の許可（無ければ今）までの秒数。
    param([Parameter(Mandatory)] $TicketCreatedUtc, [AllowNull()] $LaunchPermittedAt, [Parameter(Mandatory)] $NowUtc)
    $end = ConvertTo-UtcDateTime $LaunchPermittedAt
    if ($null -eq $end) { $end = ConvertTo-UtcDateTime $NowUtc }
    return [Math]::Round(($end - (ConvertTo-UtcDateTime $TicketCreatedUtc)).TotalSeconds, 3)
}

function New-UnityRunSlotReport {
    # 標準出力の UNITY_RUN_SLOT の行と run-slot.json に書く 1 つの状態。Waiter は UnityRunSlot.psm1 の待ち手の値。
    param([Parameter(Mandatory)] [string]$Event, [Parameter(Mandatory)] $Waiter, [Parameter(Mandatory)] $NowUtc)
    $now = ConvertTo-UtcDateTime $NowUtc
    return [ordered]@{
        schemaVersion=1; recordKind='unity-run-slot'; event=$Event; at=([DateTimeOffset]$now).ToString('o')
        state=$Waiter.State; outcome=$Waiter.Outcome; failure=@($Waiter.Failure)
        ticket=$Waiter.TicketName; waitStartedAt=([DateTimeOffset]$Waiter.TicketCreatedUtc).ToString('o')
        waitedSeconds=(Get-UnityRunSlotWaitedSeconds -TicketCreatedUtc $Waiter.TicketCreatedUtc -LaunchPermittedAt $Waiter.LaunchPermittedAt -NowUtc $now)
        aheadTickets=$Waiter.AheadTickets; maxRuns=$Waiter.MaxRuns; slotIndex=$Waiter.SlotIndex
        acquiredAt=$Waiter.AcquiredAt; launchPermittedAt=$Waiter.LaunchPermittedAt; releasedAt=$Waiter.ReleasedAt; releaseReason=$Waiter.ReleaseReason
        unityPid=$Waiter.UnityPid; self=$Waiter.Identity
        waitingFor=[ordered]@{ holders=@($Waiter.Holders); locklessUnity=@($Waiter.Lockless); processQueryFailure=$Waiter.QueryFailure }
        editorsSeen=@($Waiter.Editors)
    }
}

function Read-UnityRunSlotRecord {
    # invocation の directory の run-slot.json を読む（形の正本はこの関数と UnityRunSlot.Tests.ps1）。
    # 読めない・形が違えば $null。見張りは launchPermittedAt と summary の欄だけを使う。
    param([AllowNull()] [string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return $null }
    try { $value = ConvertFrom-Json -InputObject $Text -AsHashtable -DateKind String -Depth 16 } catch { return $null }
    if ($value -isnot [Collections.IDictionary] -or $value['schemaVersion'] -ne 1 -or $value['recordKind'] -cne 'unity-run-slot') { return $null }
    $get = { param($k) if ($value.Contains($k)) { $value[$k] } else { $null } }
    $editors = & $get 'editorsSeen'
    return [pscustomobject]@{
        State=(& $get 'state'); Outcome=(& $get 'outcome'); WaitedSeconds=(& $get 'waitedSeconds')
        AcquiredAt=(& $get 'acquiredAt'); LaunchPermittedAt=(& $get 'launchPermittedAt'); ReleasedAt=(& $get 'releasedAt'); ReleaseReason=(& $get 'releaseReason')
        SlotIndex=(& $get 'slotIndex'); MaxRuns=(& $get 'maxRuns'); EditorsSeen=@($(if ($null -ne $editors) { $editors } else { @() })).Count
    }
}

function Get-UnityWatchDeadline {
    # 見張りの打ち切りの時刻。起動の許可の記録が在ればその時刻から MaxMinutes、無ければ（slot を取っただけ、
    # 記録の無い古い runner を含む）見張りの開始から待ちの上限と MaxMinutes の和。
    param([Parameter(Mandatory)] $StartedUtc, [Parameter(Mandatory)] [int]$MaxMinutes, [AllowNull()] $Record = $null)
    $permitted = if ($null -ne $Record) { ConvertTo-UtcDateTime $Record.LaunchPermittedAt } else { $null }
    if ($null -ne $permitted) { return $permitted.AddMinutes($MaxMinutes) }
    return (ConvertTo-UtcDateTime $StartedUtc).AddMinutes($script:WaitLimitMinutes + $MaxMinutes)
}

function Get-UnityWatchSlotSummary {
    # watch-summary.json の slot の欄。記録が無ければ $null。
    param([AllowNull()] $Record)
    if ($null -eq $Record) { return $null }
    return [ordered]@{ outcome=$Record.Outcome; waitedSeconds=$Record.WaitedSeconds; acquiredAt=$Record.AcquiredAt; launchPermittedAt=$Record.LaunchPermittedAt
        releasedAt=$Record.ReleasedAt; releaseReason=$Record.ReleaseReason; slotIndex=$Record.SlotIndex; maxRuns=$Record.MaxRuns; editorsSeen=$Record.EditorsSeen }
}

Export-ModuleMember -Function Get-UnityRunSlotLimits, ConvertTo-UtcDateTime, Test-UnityResultsXmlComplete, Test-UnityRunPastXmlGrace,
    Get-UnityProcessArguments, Test-UnityProcessOwnedByHolder, Get-UnityProcessClass, Test-UnityRunSlotMayAcquire, Test-UnityRunLaunchPermitted,
    Test-UnityRunSlotWaitExpired, ConvertFrom-UnityRunSlotConfig, Get-UnityRunSlotWaitKey, Get-UnityRunSlotTargetSummary,
    Get-UnityRunSlotWaitedSeconds, New-UnityRunSlotReport, Read-UnityRunSlotRecord, Get-UnityWatchDeadline, Get-UnityWatchSlotSummary
