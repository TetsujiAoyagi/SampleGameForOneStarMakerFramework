Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Unity の run の PC 全体の順番待ちの I/O。判断の規則は UnityRunSlotPolicy.psm1 にあり、ここは読んだ値を渡すだけ。
# 置き場は <UserProfile>\OneStarMaker\UnityRunSlots\v1（AppData の外なので、host の書込み仮想化で分かれない）。
#   slot-<k>.lock : 上限の本数だけの slot。持ち主は書込みの access と FileShare.Read で開いたまま持ち、自分の記録を中に書く。
#   queue/<UTC の ticks 19 桁>-<GUID 32 桁>.json : 待ちの札（FIFO の順）。作った process が同じ mode で開いたまま持つ。
#   config.json : 任意。{"schemaVersion":1,"maxRuns":2} で上限 2。
#   permit.lock : 起動の許可の判断（D-7）を PC 全体で 1 つずつにする lock。FileShare.None で開き、判断の間だけ持つ。
# 生死の確認は読取りの access と FileShare.Read（書く者を拒む mode）で開けるかで決める。開けなければ生きている。
# 持ち主の process が死ねば OS が handle を閉じるので、取り残しの slot・札は無い。handle は継承可能にしない
# （FileShare.Inheritable を使わない）。Unity とその子へ継承されると、runner の死後も slot が残りうるため。
# この module は process を止めず、消すのは自分の札と死んだ札（queue/ の下の file）だけ。
# 保証は同じ Windows ユーザーの process の間だけ（置き場が UserProfile の下）。
Import-Module (Join-Path $PSScriptRoot 'UnityRunSlotPolicy.psm1')

$script:TicketPattern = '^[0-9]{19}-[0-9a-f]{32}\.json$'
$script:SlotPattern = '^slot-([1-9][0-9]*)\.lock$'

function Get-UnityRunSlotDefaultRoot {
    $profile = [Environment]::GetFolderPath('UserProfile')
    if (-not $profile) { throw 'UserProfile の path を得られません' }
    return [IO.Path]::Combine($profile, 'OneStarMaker', 'UnityRunSlots', 'v1')
}

function New-UnityRunSlotClock {
    # 時計の seam。offline の test は Now と Sleep を差し替え、Sleep で時計を進める。
    $clock = [pscustomobject]@{}
    $clock | Add-Member -MemberType ScriptMethod -Name Now -Value { return [DateTimeOffset]::UtcNow }
    $clock | Add-Member -MemberType ScriptMethod -Name Sleep -Value { param([int]$Milliseconds) Start-Sleep -Milliseconds $Milliseconds }
    return $clock
}

function Get-UnityRunSlotProcesses {
    # 既定の process の照会。失敗は呼び手へ投げる（失敗を「Unity が居ない」と読まない）。
    return @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction Stop | ForEach-Object {
        [pscustomobject]@{ ProcessId=[int]$_.ProcessId; ParentProcessId=[int]$_.ParentProcessId
            CreationDate=$(if ($null -ne $_.CreationDate) { $_.CreationDate.ToUniversalTime() } else { $null }); CommandLine=[string]$_.CommandLine } })
}

function Get-UnityRunSlotAncestors([int]$StartPid) {
    # 表示用の runner の祖先（名前と PID、4 段まで）。読めなければ読めた所まで。
    $list = [Collections.Generic.List[object]]::new()
    try {
        $current = Get-CimInstance Win32_Process -Filter "ProcessId=$StartPid" -ErrorAction Stop
        for ($i = 0; $i -lt 4 -and $null -ne $current; $i++) {
            $parent = Get-CimInstance Win32_Process -Filter "ProcessId=$([int]$current.ParentProcessId)" -ErrorAction Stop
            if ($null -eq $parent) { break }
            $list.Add([ordered]@{ name=[string]$parent.Name; pid=[int]$parent.ProcessId })
            $current = $parent
        }
    } catch { }
    return @($list.ToArray())
}

function Get-InnerIOException($Exception) {
    $e = $Exception
    while ($null -ne $e -and $e -isnot [IO.IOException]) { $e = $e.InnerException }
    return $e
}

function Test-SharingViolation($Exception) {
    # ERROR_SHARING_VIOLATION（32）と ERROR_LOCK_VIOLATION（33）だけが「他が持っている」。それ以外の失敗は置き場の異常。
    $io = Get-InnerIOException $Exception
    if ($null -eq $io -or $io -is [IO.FileNotFoundException] -or $io -is [IO.DirectoryNotFoundException]) { return $false }
    $code = $io.HResult -band 0xFFFF
    return $code -eq 32 -or $code -eq 33
}

function Get-UnityRunSlotFileState([string]$Path) {
    # 'held'（生きている持ち主が居る）・'free'（file はあるが持ち主が居ない）・'missing'。
    try {
        $stream = [IO.FileStream]::new($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read)
        $stream.Dispose()
        return 'free'
    } catch {
        $io = Get-InnerIOException $_.Exception
        if ($io -is [IO.FileNotFoundException] -or $io -is [IO.DirectoryNotFoundException]) { return 'missing' }
        if (Test-SharingViolation $_.Exception) { return 'held' }
        throw
    }
}

function Read-UnityRunSlotShared([string]$Path, [int]$TailBytes = 0) {
    # 表示のための読み。持ち主の書込みを妨げない mode で開く。読めなければ $null。
    try {
        $stream = [IO.FileStream]::new($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
        try {
            if ($TailBytes -gt 0 -and $stream.Length -gt $TailBytes) { [void]$stream.Seek(-$TailBytes, [IO.SeekOrigin]::End) }
            $reader = [IO.StreamReader]::new($stream, [Text.UTF8Encoding]::new($false))
            return $reader.ReadToEnd()
        } finally { $stream.Dispose() }
    } catch { return $null }
}

function Read-UnityRunSlotXmlProbe([string]$Path) {
    # -testResults の XML の末尾と最終書込みの時刻。完成の判定は root が閉じたかだけを見るので末尾で足りる。
    try {
        if (-not [IO.File]::Exists($Path)) { return $null }
        $lastWrite = [IO.File]::GetLastWriteTimeUtc($Path)
        $text = Read-UnityRunSlotShared $Path 4096
        if ($null -eq $text) { return $null }
        return [pscustomobject]@{ Text=$text; LastWriteUtc=$lastWrite }
    } catch { return $null }
}

function Assert-UnityRunSlotRoot([string]$Root) {
    # 置き場とその祖先に reparse point があれば使わない（別の場所へ向いた置き場で、他の run と slot が分かれうる）。
    $current = [IO.Path]::GetFullPath($Root)
    while ($current) {
        if ([IO.Directory]::Exists($current) -or [IO.File]::Exists($current)) {
            if (([IO.File]::GetAttributes($current) -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "slot の置き場の祖先に reparse point があります: $current" }
        }
        $parent = [IO.Path]::GetDirectoryName($current)
        if ([string]::IsNullOrEmpty($parent) -or $parent -eq $current) { break }
        $current = $parent
    }
}

function Remove-UnityRunSlotTicketFile([string]$QueueDirectory, [string]$Path) {
    # 消してよいのは queue/ の直下の札の file だけ。他の path は拒む。
    $full = [IO.Path]::GetFullPath($Path)
    if (-not [string]::Equals([IO.Path]::GetDirectoryName($full), [IO.Path]::GetFullPath($QueueDirectory).TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase) -or
        [IO.Path]::GetFileName($full) -notmatch $script:TicketPattern) { throw "札でない file は消しません: $full" }
    try { [IO.File]::Delete($full) } catch { }  # 他の待ち手が同時に消した・開いている時は、次の poll に任せる。
}

function Read-UnityRunSlotConfig([string]$Root) {
    $path = [IO.Path]::Combine($Root, 'config.json')
    if (-not [IO.File]::Exists($path)) { return ConvertFrom-UnityRunSlotConfig $null }
    try { $text = [IO.File]::ReadAllText($path) } catch { return [pscustomobject]@{ Valid=$false; MaxRuns=$null; Failure="config.json を読めません: $($_.Exception.Message)" } }
    return ConvertFrom-UnityRunSlotConfig $text
}

function Get-UnityRunSlotLiveTickets([string]$QueueDirectory, [string]$OwnName) {
    # 自分以外の生きている札の名前（古い順）。死んだ札（持ち主が居ない）は消す。
    $live = [Collections.Generic.List[string]]::new()
    foreach ($path in [IO.Directory]::GetFiles($QueueDirectory)) {
        $name = [IO.Path]::GetFileName($path)
        if ($name -notmatch $script:TicketPattern -or $name -ceq $OwnName) { continue }
        switch (Get-UnityRunSlotFileState $path) {
            'held' { $live.Add($name) }
            'free' { Remove-UnityRunSlotTicketFile $QueueDirectory $path }
        }
    }
    # 札の名前は ticks と GUID の順で比べる（culture の比較は '-' を無視するので使わない）。
    $names = $live.ToArray()
    [Array]::Sort($names, [StringComparer]::Ordinal)
    return @($names)
}

function Get-UnityRunSlotHolders([string]$Root, [AllowNull()] [string]$OwnSlotPath) {
    # 自分以外の生きている slot の持ち主。記録を読めない持ち主は Unknown（許可済みと同じに数える。待つ側へ倒す）。
    $holders = [Collections.Generic.List[object]]::new()
    foreach ($path in [IO.Directory]::GetFiles($Root, 'slot-*.lock')) {
        $match = [regex]::Match([IO.Path]::GetFileName($path), $script:SlotPattern)
        if (-not $match.Success) { continue }
        if ($OwnSlotPath -and [string]::Equals($path, $OwnSlotPath, [StringComparison]::OrdinalIgnoreCase)) { continue }
        if ((Get-UnityRunSlotFileState $path) -cne 'held') { continue }
        $record = $null
        $text = Read-UnityRunSlotShared $path
        if ($text) { try { $record = ConvertFrom-Json -InputObject $text -AsHashtable -DateKind String -Depth 8 } catch { $record = $null } }
        $index = [int]$match.Groups[1].Value
        if ($record -isnot [Collections.IDictionary] -or $record['schemaVersion'] -ne 1) {
            $holders.Add([pscustomobject]@{ unknown=$true; ticket=$null; slotIndex=$index; checkoutRoot=$null; filter=$null; platform=$null; withGraphics=$null
                runnerPid=$null; runnerCreatedAt=$null; ancestors=@(); acquiredAt=$null; launchPermittedAt=$null; unityPid=$null })
            continue
        }
        $get = { param($k) if ($record.Contains($k)) { $record[$k] } else { $null } }
        $holders.Add([pscustomobject]@{ unknown=$false; ticket=(& $get 'ticket'); slotIndex=$index; checkoutRoot=(& $get 'checkoutRoot'); filter=(& $get 'filter')
            platform=(& $get 'platform'); withGraphics=(& $get 'withGraphics'); runnerPid=(& $get 'runnerPid'); runnerCreatedAt=(& $get 'runnerCreatedAt')
            ancestors=@($(if ($null -ne (& $get 'ancestors')) { & $get 'ancestors' } else { @() })); acquiredAt=(& $get 'acquiredAt')
            launchPermittedAt=(& $get 'launchPermittedAt'); unityPid=(& $get 'unityPid') })
    }
    return @($holders.ToArray())
}

function Get-UnityRunSlotProcessView([scriptblock]$Query, [object[]]$Holders, $NowUtc) {
    # 数える Unity（lock を持たない batch）と、見えた窓のある Editor。照会の失敗は呼び手へ投げる。
    $lockless = [Collections.Generic.List[object]]::new()
    $editors = [Collections.Generic.List[object]]::new()
    foreach ($process in @(& $Query)) {
        if ($null -eq $process) { continue }
        $arguments = Get-UnityProcessArguments ([string]$process.CommandLine)
        $xml = if ($arguments.Readable -and $null -ne $arguments.TestResults) { Read-UnityRunSlotXmlProbe $arguments.TestResults } else { $null }
        $class = Get-UnityProcessClass -Process $process -Arguments $arguments -Xml $xml -Holders $Holders -NowUtc $NowUtc
        $created = ConvertTo-UtcDateTime $process.CreationDate
        $createdText = if ($null -ne $created) { ([DateTimeOffset]$created).ToString('o') } else { $null }
        if ($class -ceq 'counted') {
            $lockless.Add([ordered]@{ pid=[int]$process.ProcessId; parentPid=[int]$process.ParentProcessId; created=$createdText
                projectPath=$arguments.ProjectPath; mode=$arguments.Mode; testResults=$arguments.TestResults })
        } elseif ($class -ceq 'editor') {
            $editors.Add([ordered]@{ pid=[int]$process.ProcessId; projectPath=$arguments.ProjectPath })
        }
    }
    return [pscustomobject]@{ Lockless=@($lockless.ToArray()); Editors=@($editors.ToArray()) }
}

function Get-UnityRunSlotHolderRecord($Waiter) {
    $id = $Waiter.Identity
    return [ordered]@{ schemaVersion=1; ticket=$Waiter.TicketName; slotIndex=$Waiter.SlotIndex; checkoutRoot=$id.checkoutRoot; filter=$id.filter
        platform=$id.platform; withGraphics=$id.withGraphics; runnerPid=$id.runnerPid; runnerCreatedAt=$id.runnerCreatedAt; ancestors=@($id.ancestors)
        acquiredAt=$Waiter.AcquiredAt; launchPermittedAt=$Waiter.LaunchPermittedAt; unityPid=$Waiter.UnityPid }
}

function Write-UnityRunSlotHolderRecord($Waiter) {
    # 自分が持つ slot の file に、他の待ち手が読む記録を書く（同じ handle で上書き）。
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes((ConvertTo-Json -InputObject (Get-UnityRunSlotHolderRecord $Waiter) -Depth 8 -Compress))
    $stream = $Waiter.SlotStream
    $stream.SetLength(0)
    $stream.Position = 0
    $stream.Write($bytes, 0, $bytes.Length)
    $stream.Flush()
}

function Write-UnityRunSlotReport($Waiter, [string]$Event) {
    # 状態が変わるごとに、標準出力の 1 行と run-slot.json に同じ内容を書く。記録の失敗は stderr の 1 行だけにし、
    # slot の取得・返却と Unity の待ちには伝えない。
    $Waiter.LastEvent = $Event
    try {
        $report = New-UnityRunSlotReport -Event $Event -Waiter $Waiter -NowUtc $Waiter.Clock.Now()
        $json = ConvertTo-Json -InputObject $report -Depth 10 -Compress
        [Console]::Out.WriteLine("UNITY_RUN_SLOT $json")
        if ($Waiter.RecordPath) {
            $tmp = $Waiter.RecordPath + '.tmp'
            & $Waiter.WriteRecord $tmp $Waiter.RecordPath (ConvertTo-Json -InputObject $report -Depth 10)
        }
    } catch { [Console]::Error.WriteLine("run-slot の記録を書けません: $($_.Exception.Message)") }
}

function Write-UnityRunSlotRecordFile([string]$TemporaryPath, [string]$Path, [string]$Json) {
    [IO.File]::WriteAllText($TemporaryPath, $Json, [Text.UTF8Encoding]::new($false))
    [IO.File]::Move($TemporaryPath, $Path, $true)
}

function Close-UnityRunSlotHandles($Waiter) {
    # slot と札の handle を閉じる。閉じた時点で他の run から取れる。札の file は閉じた後に消す。
    if ($null -ne $Waiter.SlotStream) { try { $Waiter.SlotStream.Dispose() } catch { }; $Waiter.SlotStream = $null }
    if ($null -ne $Waiter.TicketStream) {
        try { $Waiter.TicketStream.Dispose() } catch { }
        $Waiter.TicketStream = $null
        try { Remove-UnityRunSlotTicketFile $Waiter.QueueDirectory $Waiter.TicketPath } catch { }
    }
}

function Set-UnityRunSlotFailure($Waiter, [string]$Outcome, [string]$Code, [string]$Detail) {
    Close-UnityRunSlotHandles $Waiter
    $Waiter.State = 'failed'; $Waiter.Outcome = $Outcome
    $Waiter.Failure = @($Code, $Detail)
    Write-UnityRunSlotReport $Waiter $Code
}

function New-UnityRunSlotWaiter {
    # 置き場を確かめ、札を取る。失敗は Outcome=unavailable の結果で返す（slot 無しで走らない）。
    param([AllowNull()] [string]$RecordPath, [Parameter(Mandatory)] [Collections.IDictionary]$Identity, [string]$Root, $Clock, [scriptblock]$QueryProcesses,
        [scriptblock]$WriteRecord, [int]$PollMilliseconds)
    $id = [ordered]@{}
    foreach ($key in @('checkoutRoot', 'filter', 'platform', 'withGraphics')) { $id[$key] = $(if ($Identity.Contains($key)) { $Identity[$key] } else { $null }) }
    $id.runnerPid = $(if ($Identity.Contains('runnerPid')) { $Identity['runnerPid'] } else { $PID })
    $id.runnerCreatedAt = $(if ($Identity.Contains('runnerCreatedAt')) { $Identity['runnerCreatedAt'] } else { ([DateTimeOffset][Diagnostics.Process]::GetCurrentProcess().StartTime.ToUniversalTime()).ToString('o') })
    $ancestors = @()
    if ($Identity.Contains('ancestors')) { $ancestors = @($Identity['ancestors']) } else { $ancestors = @(Get-UnityRunSlotAncestors $PID) }
    $id.ancestors = $ancestors
    $waiter = [pscustomobject]@{
        Root=$Root; QueueDirectory=[IO.Path]::Combine($Root, 'queue'); RecordPath=$RecordPath; Clock=$Clock; Query=$QueryProcesses; WriteRecord=$WriteRecord
        PollMilliseconds=$PollMilliseconds; Identity=$id
        TicketName=$null; TicketPath=$null; TicketStream=$null; TicketCreatedUtc=$Clock.Now().UtcDateTime
        SlotIndex=$null; SlotPath=$null; SlotStream=$null; MaxRuns=$null
        AcquiredAt=$null; LaunchPermittedAt=$null; ReleasedAt=$null; ReleaseReason=$null; UnityPid=$null
        State='waiting'; Outcome=$null; Failure=@(); AheadTickets=0; Holders=@(); Lockless=@(); Editors=@(); QueryFailure=$null
        LastKey=$null; LastReportUtc=$null; LastEvent=$null
    }
    try {
        Assert-UnityRunSlotRoot $Root
        [void][IO.Directory]::CreateDirectory($waiter.QueueDirectory)
        Assert-UnityRunSlotRoot $waiter.QueueDirectory
        $name = '{0:D19}-{1}.json' -f $waiter.TicketCreatedUtc.Ticks, [guid]::NewGuid().ToString('N')
        $path = [IO.Path]::Combine($waiter.QueueDirectory, $name)
        # 作成と保持が 1 つの呼び出しなので、持ち主の居ない新しい札は無い。
        $stream = [IO.FileStream]::new($path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
        $waiter.TicketName = $name; $waiter.TicketPath = $path; $waiter.TicketStream = $stream
        $bytes = [Text.UTF8Encoding]::new($false).GetBytes((ConvertTo-Json -InputObject ([ordered]@{ schemaVersion=1; self=$id }) -Depth 8 -Compress))
        $stream.Write($bytes, 0, $bytes.Length); $stream.Flush()
    } catch {
        Set-UnityRunSlotFailure $waiter 'unavailable' 'run-slot-unavailable' "slot の置き場を使えません: $($_.Exception.Message)"
    }
    return $waiter
}

function Open-UnityRunSlotPermitLock([string]$Root) {
    # 起動の許可の判断の lock。他の待ち手が判断の途中なら $null（この poll では判断しない）。共有違反以外の失敗は投げる
    # （呼び手が unavailable にする）。handle は継承可能にしない。
    $path = [IO.Path]::Combine($Root, 'permit.lock')
    try { return [IO.FileStream]::new($path, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None) }
    catch { if (Test-SharingViolation $_.Exception) { return $null }; throw }
}

function Update-UnityRunSlotView($Waiter, [object[]]$Holders) {
    # 持ち主の一覧と process の照会を待ち手に写す。照会の失敗は起動を許さない印として残す（「Unity が居ない」と読まない）。
    $view = $null
    $Waiter.QueryFailure = $null
    try { $view = Get-UnityRunSlotProcessView $Waiter.Query $Holders $Waiter.Clock.Now().UtcDateTime }
    catch { $Waiter.QueryFailure = "process の照会に失敗しました: $($_.Exception.Message)" }
    # 空の配列を $(...) で包むと $null になり件数が 1 と数えられるので、代入を分ける。
    $Waiter.Lockless = @(); $Waiter.Editors = @()
    if ($null -ne $view) { $Waiter.Lockless = @($view.Lockless); $Waiter.Editors = @($view.Editors) }
    $Waiter.Holders = @($Holders)
}

function Set-UnityRunSlotTimeout($Waiter) {
    $limit = (Get-UnityRunSlotLimits).WaitLimitMinutes
    $summary = Get-UnityRunSlotTargetSummary -Holders $Waiter.Holders -Lockless $Waiter.Lockless -QueryFailure $Waiter.QueryFailure -AheadTickets $Waiter.AheadTickets
    Set-UnityRunSlotFailure $Waiter 'timeout' 'run-slot-timeout' "起動の許可を $limit 分待ちました。$summary"
}

function Step-UnityRunSlotPermit($Waiter) {
    # slot を持つ待ち手の起動の許可の判断（D-7）。'permitted'・'waiting'・'failed'・'busy'（他の待ち手が判断の途中）。
    # 判断は permit.lock を持つ間に、持ち主の一覧の読み → process の照会 → config.json の読み直し → 期限の確認 →
    # 許可の記録の書込みの順で行う。lock の外で読んだ一覧で数えると、読みと許可の間に他の待ち手が許可を得ても
    # 数えられず、上限を超えて起動する（I1）。許可の記録は lock を返す前に slot の file へ書くので、次に判断する
    # 待ち手は必ず許可済みとして数える。照会を lock の中で行うのは、照会に使う一覧と数える一覧を同じ物にするため
    # （持ち主が死んでその Unity が lock を持たない Unity になる時に、どちらにも数えない読みを作らない）。
    $lock = Open-UnityRunSlotPermitLock $Waiter.Root
    if ($null -eq $lock) { return 'busy' }
    try {
        $own = $Waiter.TicketName
        $holders = @(Get-UnityRunSlotHolders $Waiter.Root $Waiter.SlotPath)
        Update-UnityRunSlotView $Waiter $holders
        # 照会の後に読み直す（下げた後に古い値で起動しない。読み直しも判断と同じ lock の中に置く）。
        $config = Read-UnityRunSlotConfig $Waiter.Root
        if (-not $config.Valid) { Set-UnityRunSlotFailure $Waiter 'config-invalid' 'run-slot-config-invalid' $config.Failure; return 'failed' }
        $Waiter.MaxRuns = $config.MaxRuns
        # 期限は許可の前に、照会の後の時刻で確かめる（期限を過ぎた poll で待つ相手が消えても、照会の間に期限を
        # またいでも、許可を出さない。E3）。
        $now = $Waiter.Clock.Now().UtcDateTime
        if (Test-UnityRunSlotWaitExpired -TicketCreatedUtc $Waiter.TicketCreatedUtc -NowUtc $now) { Set-UnityRunSlotTimeout $Waiter; return 'failed' }
        if ($Waiter.QueryFailure) { return 'waiting' }
        $permitted = @($holders | Where-Object { $_.unknown -or $null -ne $_.launchPermittedAt }).Count
        $olderUnpermitted = @($holders | Where-Object { -not $_.unknown -and $null -eq $_.launchPermittedAt -and $null -ne $_.ticket -and [string]::CompareOrdinal([string]$_.ticket, $own) -lt 0 }).Count
        if (-not (Test-UnityRunLaunchPermitted -PermittedHolders $permitted -OlderUnpermittedHolders $olderUnpermitted -LocklessUnity @($Waiter.Lockless).Count -MaxRuns $Waiter.MaxRuns)) { return 'waiting' }
        $Waiter.LaunchPermittedAt = ([DateTimeOffset]$now).ToString('o'); $Waiter.State = 'launch-permitted'; $Waiter.Outcome = 'acquired'
        Write-UnityRunSlotHolderRecord $Waiter
    } finally { $lock.Dispose() }
    # 許可を得たら札を消す。以後の待ち手は、この持ち主を「許可済み」として数える。
    $Waiter.TicketStream.Dispose(); $Waiter.TicketStream = $null
    Remove-UnityRunSlotTicketFile $Waiter.QueueDirectory $Waiter.TicketPath
    Write-UnityRunSlotReport $Waiter 'launch-permitted'
    return 'permitted'
}

function Step-UnityRunSlotWaiter($Waiter) {
    # 待ちの 1 回の poll。戻り値は 'permitted'・'waiting'・'failed'。置き場の異常は呼び手が unavailable にする。
    # slot を取りに行くかは札と持ち主の一覧だけで決め、process の照会は、slot を持てば許可の判断の lock の中で、
    # 持たなければ表示のために lock の外で、poll ごとに 1 回だけ行う。
    $config = Read-UnityRunSlotConfig $Waiter.Root
    if (-not $config.Valid) { Set-UnityRunSlotFailure $Waiter 'config-invalid' 'run-slot-config-invalid' $config.Failure; return 'failed' }
    $Waiter.MaxRuns = $config.MaxRuns
    $tickets = @(Get-UnityRunSlotLiveTickets $Waiter.QueueDirectory $Waiter.TicketName)
    $holders = @(Get-UnityRunSlotHolders $Waiter.Root $Waiter.SlotPath)
    $own = $Waiter.TicketName
    $Waiter.AheadTickets = @($tickets | Where-Object { [string]::CompareOrdinal($_, $own) -lt 0 }).Count

    if ($null -eq $Waiter.SlotStream) {
        $now = $Waiter.Clock.Now().UtcDateTime
        $held = @($holders | ForEach-Object { [int]$_.slotIndex })
        $free = @(1..$Waiter.MaxRuns | Where-Object { $held -notcontains $_ })
        $holderTickets = @($holders | Where-Object { $null -ne $_.ticket } | ForEach-Object { [string]$_.ticket })
        $olderWaiting = @($tickets | Where-Object { [string]::CompareOrdinal($_, $own) -lt 0 -and $holderTickets -notcontains $_ }).Count
        if (Test-UnityRunSlotMayAcquire -OlderWaitingTickets $olderWaiting -FreeSlots $free.Count) {
            foreach ($index in $free) {
                $path = [IO.Path]::Combine($Waiter.Root, "slot-$index.lock")
                try { $stream = [IO.FileStream]::new($path, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::Read) }
                catch { if (Test-SharingViolation $_.Exception) { continue }; throw }
                $Waiter.SlotStream = $stream; $Waiter.SlotIndex = $index; $Waiter.SlotPath = $path
                $Waiter.AcquiredAt = ([DateTimeOffset]$now).ToString('o'); $Waiter.State = 'slot-acquired'
                Write-UnityRunSlotHolderRecord $Waiter
                Write-UnityRunSlotReport $Waiter 'slot-acquired'
                break
            }
        }
    }

    if ($null -ne $Waiter.SlotStream) {
        $result = Step-UnityRunSlotPermit $Waiter
        if ($result -cne 'waiting' -and $result -cne 'busy') { return $result }
        # 'busy' の時は、前の poll の照会の値を表示に残す（持ち主の一覧だけ今の読みに替える）。
        if ($result -ceq 'busy') { $Waiter.Holders = @($holders) }
    } else {
        Update-UnityRunSlotView $Waiter $holders
    }

    $now = $Waiter.Clock.Now().UtcDateTime
    if (Test-UnityRunSlotWaitExpired -TicketCreatedUtc $Waiter.TicketCreatedUtc -NowUtc $now) { Set-UnityRunSlotTimeout $Waiter; return 'failed' }
    $key = Get-UnityRunSlotWaitKey -Holders $Waiter.Holders -Lockless $Waiter.Lockless -QueryFailure $Waiter.QueryFailure
    $interval = (Get-UnityRunSlotLimits).ReportIntervalMinutes
    $event = if ($null -eq $Waiter.LastKey) { 'waiting' } elseif ($key -cne $Waiter.LastKey) { 'target-changed' }
        elseif (($now - $Waiter.LastReportUtc).TotalMinutes -ge $interval) { 'still-waiting' } else { $null }
    if ($null -ne $event) {
        $Waiter.LastKey = $key; $Waiter.LastReportUtc = $now
        Write-UnityRunSlotReport $Waiter $event
    }
    return 'waiting'
}

function Enter-UnityRunSlot {
    <#
    .SYNOPSIS
        札を取って並び、slot を取り、起動の許可が下りるまで待つ。
    .OUTPUTS
        Outcome（permitted・timeout・unavailable・config-invalid）、Failure（理由の code と 1 行）、Slot（許可の時だけ。Exit-UnityRunSlot に渡す）。
    #>
    param(
        [AllowNull()] [string]$RecordPath = $null,
        [Parameter(Mandatory)] [Collections.IDictionary]$Identity,
        [string]$Root = '',
        $Clock = $null,
        [scriptblock]$QueryProcesses = $null,
        [scriptblock]$WriteRecord = $null,
        [int]$PollMilliseconds = 2000
    )
    if ($null -eq $Clock) { $Clock = New-UnityRunSlotClock }
    if ($null -eq $QueryProcesses) { $QueryProcesses = ${function:Get-UnityRunSlotProcesses} }
    if ($null -eq $WriteRecord) { $WriteRecord = ${function:Write-UnityRunSlotRecordFile} }
    if (-not $Root) {
        try { $Root = Get-UnityRunSlotDefaultRoot } catch { $Root = '' }
    }
    if (-not $Root) {
        return [pscustomobject]@{ Outcome='unavailable'; Failure=@('run-slot-unavailable', 'slot の置き場を決められません（UserProfile が無い）'); Slot=$null }
    }
    $waiter = New-UnityRunSlotWaiter -RecordPath $RecordPath -Identity $Identity -Root ([IO.Path]::GetFullPath($Root)) -Clock $Clock -QueryProcesses $QueryProcesses -WriteRecord $WriteRecord -PollMilliseconds $PollMilliseconds
    while ($waiter.State -cne 'failed') {
        $result = $null
        try { $result = Step-UnityRunSlotWaiter $waiter }
        catch {
            Set-UnityRunSlotFailure $waiter 'unavailable' 'run-slot-unavailable' "slot の置き場を使えません: $($_.Exception.Message)"
            $result = 'failed'
        }
        if ($result -ceq 'permitted') { return [pscustomobject]@{ Outcome='permitted'; Failure=@(); Slot=$waiter } }
        if ($result -ceq 'failed') { break }
        $waiter.Clock.Sleep($waiter.PollMilliseconds)
    }
    return [pscustomobject]@{ Outcome=$waiter.Outcome; Failure=@($waiter.Failure); Slot=$null }
}

function Exit-UnityRunSlot {
    # slot を返す。handle を閉じる事を先にし、記録はその後に書く（記録の失敗は stderr だけ）。2 回目以降は何もしない。
    param([AllowNull()] $Slot, [Parameter(Mandatory)] [string]$Reason)
    if ($null -eq $Slot -or $Slot.State -ceq 'released' -or $Slot.State -ceq 'failed') { return }
    Close-UnityRunSlotHandles $Slot
    $Slot.State = 'released'; $Slot.ReleaseReason = $Reason
    try { $Slot.ReleasedAt = $Slot.Clock.Now().ToString('o') } catch { $Slot.ReleasedAt = [DateTimeOffset]::UtcNow.ToString('o') }
    Write-UnityRunSlotReport $Slot 'released'
}

function Update-UnityRunSlot {
    # 起動した Unity の PID を slot の記録と run-slot.json に書く。失敗は stderr だけ。
    param([AllowNull()] $Slot, [AllowNull()] $UnityPid)
    if ($null -eq $Slot -or $null -eq $Slot.SlotStream) { return }
    $Slot.UnityPid = $UnityPid
    try { Write-UnityRunSlotHolderRecord $Slot } catch { [Console]::Error.WriteLine("run-slot の記録を書けません: $($_.Exception.Message)") }
    Write-UnityRunSlotReport $Slot 'unity-started'
}

Export-ModuleMember -Function Enter-UnityRunSlot, Exit-UnityRunSlot, Update-UnityRunSlot
