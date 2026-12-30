[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Head,
    [Parameter(Mandatory)][string]$RunId,
    [ValidateSet('Smoke','E1')][string]$Only = 'Smoke',
    [string]$UnityExe = '',
    [string]$EditorCheckout = '',
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

if ($Head -cnotmatch '^[0-9a-f]{40}$') { throw 'Pass the full fixed implementation SHA.' }
$hub = Join-Path $env:ProgramFiles 'Unity/Hub/Editor'
$editorRoot = if (Test-Path -LiteralPath 'D:/UnityEditor') { 'D:/UnityEditor' } else { $hub }
$scenario = New-Scenario -Name 's5c2-cache' -Checkout 'E' -UnityRoot $editorRoot -UnityExe $UnityExe
function Cache-Code([string]$Method, [string]$ArgumentExpression = 'null') {
    return 'return (string)System.Type.GetType("OneStarMaker.Editor.Play.CacheOperationProbe, OneStarMaker.Editor", true).GetMethod("{0}").Invoke(null, {1});' -f $Method, $ArgumentExpression
}
$readCache = Cache-Code 'Read'

function Quote-CSharp([string]$Value) { return (ConvertTo-Json -Compress -InputObject $Value) }

function Send-CacheAction([object]$Context, [object]$Session, [string]$Action, [long]$Bytes = 0) {
    $argsLiteral = 'new object[] {{ "{0}", {1}L }}' -f $Action, $Bytes
    $sent = Send-ScenarioEditor $Context $Session -Code (Cache-Code 'Begin' $argsLiteral)
    if (!$sent.Answered -and !$sent.TimedOut) { throw "The cache window did not accept $Action. See the saved eval response." }
}

function Capture-CacheWindow([object]$Context, [object]$Session, [string]$Name, [scriptblock]$Until) {
    $predicate = {
        param($value)
        if ([string]::IsNullOrWhiteSpace($value)) { return $false }
        $state = ConvertFrom-Json -InputObject $value -DateKind String
        return (!$state.busy -and $state.paintCount -gt 0 -and $state.presentationVersion -eq $state.paintedVersion -and (& $Until $state))
    }.GetNewClosure()
    $text = Wait-ScenarioEditor $Context $Session -Code $readCache -TimeoutMs 60000 -Until $predicate
    [void](Save-ScenarioArtifact $Context -Name ($Name + '.json') -Content $text)
    return (ConvertFrom-Json -InputObject $text -DateKind String)
}

function Invoke-ConfirmedCacheAction([object]$Context, [object]$Session, [string]$Root, [string]$Action, [scriptblock]$Until) {
    $name = $Action.ToLowerInvariant()
    $before = Capture-CacheWindow $Context $Session "before-${name}-confirmation" { param($value) $value.observation -eq 'Available' }
    foreach ($accept in @($false, $true)) {
        $attempt = [Guid]::NewGuid().ToString('N')
        $argsLiteral = 'new object[] {{ {0}, {1}, {2} }}' -f
            (Quote-CSharp $Action), $accept.ToString().ToLowerInvariant(), (Quote-CSharp $attempt)
        [void](Send-ScenarioEditor $Context $Session -Code (Cache-Code 'BeginConfirmed' $argsLiteral))
        $confirmed = {
            param($value)
            if ($null -eq $value.confirmation -or $value.confirmation.attempt -cne $attempt -or $value.confirmation.action -cne $Action -or
                !$value.confirmation.message.Contains($Root) -or $value.confirmation.accepted -ne $accept) { return $false }
            if (!$accept) { return $value.storeStarts -eq $before.storeStarts -and $value.action -ceq $before.action }
            return ($value.storeStarts -eq ($before.storeStarts + 1) -and $value.action -and $value.action -cne $before.action -and (& $Until $value))
        }.GetNewClosure()
        $answer = if ($accept) { 'accepted' } else { 'declined' }
        [void](Capture-CacheWindow $Context $Session "$name-$answer" $confirmed)
        Save-CacheFiles $Context $Root "$name-$answer-files"
    }
}

function Set-CacheSettings([object]$Context, [string]$Cache) {
    $settings = [ordered]@{ cacheRoot = $Cache; budget = 16777216 } | ConvertTo-Json
    [void](Set-ScenarioFile $Context -Checkout 'E' -Path 'unity/UserSettings/OSMContentDelivery.json' -Content $settings)
}

Add-ScenarioCase $scenario -Name 'Smoke' -Checkout 'E' -Patches 'tools/fixtures/s5c2/cache-operation-probe.patch' -Body {
    param($context)
    $cache = Get-ScenarioDirectory $context -Purpose 'cache'
    Set-CacheSettings $context $cache
    $session = Start-ScenarioEditor $context
    if ($session.DryRun) { return @{ dryRun = $true } }
    try {
        [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'Open'))
        $initial = Capture-CacheWindow $context $session 'open' { param($value) $value.observationRows.Count -gt 0 }
        Send-CacheAction $context $session 'Refresh'
        $updated = { param($value) $value.observation -ne '' -and $value.presentationVersion -gt $initial.presentationVersion }.GetNewClosure()
        $refresh = Capture-CacheWindow $context $session 'refresh' $updated
        Send-CacheAction $context $session 'SetBudget' 1048576
        $write = Capture-CacheWindow $context $session 'budget-result' { param($value) $value.operationRows.Count -gt 0 }
        $budget = Join-Path $cache 'control/budget.json'
        if (Test-Path -LiteralPath $budget -PathType Leaf) {
            [void](Save-ScenarioArtifact $context -Name 'budget.json' -Path $budget)
        }
        $summary = [ordered]@{
            root = $cache
            shownRoot = $refresh.root
            before = $initial.observation
            refreshed = $refresh.observation
            operation = $write.operation
            budgetRecorded = Test-Path -LiteralPath $budget -PathType Leaf
        }
        [void](Save-ScenarioArtifact $context -Name 'smoke.json' -Content ($summary | ConvertTo-Json))
        return $summary
    }
    finally {
        if (!$session.DryRun) { [void](Stop-ScenarioEditor $context $session) }
        [void](Reset-ScenarioFiles $context -Checkout 'E')
    }
}

function Send-Install([object]$Context, [object]$Session, [string]$Cache, [string]$Origin, [string]$Set, [string]$Revision, [bool]$Hold) {
    $argsLiteral = 'new object[] {{ {0}, {1}, {2}, {3}, {4} }}' -f
        (Quote-CSharp $Cache), (Quote-CSharp $Origin), (Quote-CSharp $Set), (Quote-CSharp $Revision), $Hold.ToString().ToLowerInvariant()
    [void](Send-ScenarioEditor $Context $Session -Code (Cache-Code 'Install' $argsLiteral))
}

function Wait-Installed([object]$Context, [object]$Session) {
    $state = Wait-ScenarioEditor $Context $Session -Code (Cache-Code 'InstallState') -TimeoutMs 120000 -Until {
        param($value) $value -match '^(Installed|Failed)\|'
    }
    if ($state -notlike 'Installed|*') { throw "Fixture install did not finish: $state" }
    return $state
}

function Wait-Signal([string]$Path, [int]$Seconds = 90) {
    $watcher = [IO.FileSystemWatcher]::new([IO.Path]::GetDirectoryName($Path), [IO.Path]::GetFileName($Path))
    $deadline = [DateTime]::UtcNow.AddSeconds($Seconds)
    try {
        while ([DateTime]::UtcNow -lt $deadline) {
            if (Test-Path -LiteralPath $Path -PathType Leaf) {
                try {
                    $text = [IO.File]::ReadAllText($Path)
                    if (![string]::IsNullOrWhiteSpace($text)) { return $text }
                }
                catch [IO.IOException] { }
            }
            [void]$watcher.WaitForChanged([IO.WatcherChangeTypes]::All, 500)
        }
        throw "Waiting for fixture signal timed out: $Path"
    }
    finally { $watcher.Dispose() }
}

function Wait-EditorLog([object]$Session, [long]$Offset, [string]$Pattern, [int]$Seconds = 90) {
    $log = $Session.LogPath
    $watcher = [IO.FileSystemWatcher]::new([IO.Path]::GetDirectoryName($log), [IO.Path]::GetFileName($log))
    $deadline = [DateTime]::UtcNow.AddSeconds($Seconds)
    try {
        while ([DateTime]::UtcNow -lt $deadline) {
            $stream = [IO.File]::Open($Log, 'Open', 'Read', 'ReadWrite')
            try {
                $stream.Position = $Offset
                $reader = [IO.StreamReader]::new($stream)
                $text = $reader.ReadToEnd()
            }
            finally { $stream.Dispose() }
            $line = [regex]::Match($text, $Pattern, [Text.RegularExpressions.RegexOptions]::Multiline)
            if ($line.Success) { return $line.Value.TrimEnd([char]13) }
            if ($Session.Handle.WaitForExit(0)) { throw "Editor exited before the log matched $Pattern." }
            [void]$watcher.WaitForChanged([IO.WatcherChangeTypes]::Changed, 500)
        }
        throw "Editor log did not match $Pattern."
    }
    finally { $watcher.Dispose() }
}

function Exit-CachePlay([object]$Context, [object]$Session) {
    [void](Send-ScenarioEditor $Context $Session -Code (Cache-Code 'ArmExitObservation'))
    $offset = (Get-Item -LiteralPath $Session.LogPath).Length
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
    [void](Save-ScenarioArtifact $Context -Name 'exiting-play.log' -Content (Wait-EditorLog $Session $offset '^\[CacheOperationProbe\] EnteredEditMode\s*$' 120))
    [void](Wait-ScenarioEditor $Context $Session -Code 'return UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode.ToString();' -TimeoutMs 120000 -Until {
        param($value) $value -ceq 'False'
    })
}

function Read-TransactionGate([string]$Root) {
    try {
        $handle = [IO.File]::Open((Join-Path $Root 'control/transaction.lock'), 'Open', 'ReadWrite', 'None')
        $handle.Dispose()
        return 'AcquiredAndReleased'
    }
    catch [IO.IOException] {
        return @{ hresult = $_.Exception.HResult; message = $_.Exception.Message }
    }
}

function Save-CacheFiles([object]$Context, [string]$Root, [string]$Name) {
    $files = @(Get-ChildItem -LiteralPath $Root -Recurse -File | ForEach-Object {
        $file = [ordered]@{ path = [IO.Path]::GetRelativePath($Root, $_.FullName); bytes = $_.Length; sha256 = $null; readError = $null }
        try { $file.sha256 = (Get-FileHash -LiteralPath $_.FullName -ErrorAction Stop).Hash }
        catch { $file.readError = $_.Exception.Message }
        $file
    })
    [void](Save-ScenarioArtifact $Context -Name ($Name + '.json') -Content (ConvertTo-Json -InputObject $files -Depth 4))
}

Add-ScenarioCase $scenario -Name 'E1' -Checkout 'E' -Patches 'tools/fixtures/s5c2/cache-operation-probe.patch' -Body {
    param($context)
    $cache = Get-ScenarioDirectory $context -Purpose 'cache'
    $origin = Get-ScenarioDirectory $context -Purpose 'origin'
    $signals = Get-ScenarioDirectory $context -Purpose 'signals'
    $reopenSignals = Get-ScenarioDirectory $context -Purpose 'reopen-signals'
    $id = 's5c2-' + [Guid]::NewGuid().ToString('N').Substring(0, 10)
    $keep = $id + '-keep'
    $protected = $id + '-lease'
    $damage = $id + '-damage'
    $reload = $id + '-reload'
    $reopen = $id + '-reopen'
    $previousRoute = $null
    $enteredPlay = $false
    $routeChanged = $false
    $bodyFailure = $null
    Set-CacheSettings $context $cache
    $session = Start-ScenarioEditor $context
    if ($session.DryRun) { return @{ dryRun = $true } }

    try {
        [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'Open'))
        [void](Capture-CacheWindow $context $session 'startup' { param($value) $value.idleReclaimTried })
        Send-Install $context $session $cache $origin $id $keep $true
        $opened = Wait-ScenarioEditor $context $session -Code (Cache-Code 'InstallState') -TimeoutMs 90000 -Until {
            param($value) $value -eq 'StreamOpened' -or $value -like 'Failed|*'
        }
        [void](Save-ScenarioArtifact $context -Name 'stream-open.txt' -Content $opened)
        if ($opened -ne 'StreamOpened') { throw "Transfer did not reach the stream: $opened" }
        Send-CacheAction $context $session 'Refresh'
        [void](Capture-CacheWindow $context $session 'transfer-observed' { param($value) $value.observationRows -match 'Live reservation' })
        [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'ReleaseTransfer'))
        [void](Save-ScenarioArtifact $context -Name 'transfer-finished.txt' -Content (Wait-Installed $context $session))
        Send-CacheAction $context $session 'Refresh'
        [void](Capture-CacheWindow $context $session 'after-transfer' { param($value) $value.observationRows -match 'installed' })

        Send-Install $context $session $cache $origin $id $protected $false
        [void](Wait-Installed $context $session)
        $argsLiteral = 'new object[] {{ {0}, {1}, {2}, {3} }}' -f (Quote-CSharp $cache), (Quote-CSharp $id), (Quote-CSharp $keep), (Quote-CSharp $origin)
        $declared = Send-ScenarioEditor $context $session -Code (Cache-Code 'DeclareRoots' $argsLiteral)
        [void](Save-ScenarioArtifact $context -Name 'declared-roots.json' -Content ($declared | ConvertTo-Json -Depth 4))
        $content = Join-Path $cache "installed/$id/$protected/content"
        $argsLiteral = 'new object[] {{ {0}, {1} }}' -f (Quote-CSharp $protected), (Quote-CSharp $content)
        $locks = (Read-ScenarioEditor $context $session -Code (Cache-Code 'LeasePaths' $argsLiteral)).Split('|')
        $helper = Start-ScenarioHelper $context -Executable (Get-Command pwsh).Source -Arguments @(
            '-NoProfile', '-File', (Join-Path $PSScriptRoot 's5c2-cache-lease.ps1'), '-IdentityLock', $locks[0],
            '-PathLock', $locks[1], '-Signals', $signals, '-Revision', $protected
        ) -ReadyFile (Join-Path $signals 'lease-ready.json') -TimeoutMs 90000
        [void](Save-ScenarioArtifact $context -Name 'lease-ready.json' -Content $helper.Ready)
        Save-CacheFiles $context $cache 'before-evict'
        Send-CacheAction $context $session 'Evict' 0
        [void](Capture-CacheWindow $context $session 'held-evict' { param($value) $value.operationRows -match 'DeferredBusy' })
        Save-CacheFiles $context $cache 'while-lease-held'
        [IO.File]::WriteAllText((Join-Path $signals 'lease-release'), '')
        [void](Save-ScenarioArtifact $context -Name 'lease-released.txt' -Content (Wait-Signal (Join-Path $signals 'lease-released')))
        Send-CacheAction $context $session 'Evict' 0
        [void](Capture-CacheWindow $context $session 'released-evict' { param($value) $value.operationRows -match 'Deleted' })
        Save-CacheFiles $context $cache 'after-evict'

        $staging = Join-Path $cache 'staging'
        [void][IO.Directory]::CreateDirectory($staging)
        [IO.File]::WriteAllText((Join-Path $staging 'before-budget'), 'eligible staging item')
        Save-CacheFiles $context $cache 'before-set-budget'
        Send-CacheAction $context $session 'SetBudget' 1
        [void](Capture-CacheWindow $context $session 'set-budget' { param($value) $value.operationRows -match 'Shared budget.*Written' })
        [void](Save-ScenarioArtifact $context -Name 'shared-budget.json' -Path (Join-Path $cache 'control/budget.json'))
        Save-CacheFiles $context $cache 'after-set-budget'
        Send-CacheAction $context $session 'Trim'
        [void](Capture-CacheWindow $context $session 'trim' { param($value) $value.operationRows -match 'Requested limit' })
        [IO.File]::WriteAllText((Join-Path $staging 'before-release'), 'eligible staging item')
        Save-CacheFiles $context $cache 'before-release-owner'
        Invoke-ConfirmedCacheAction $context $session $cache 'ReleaseOwner' { param($value) $value.operationRows -match 'Checkout roots.*Written' }
        [void](Save-ScenarioArtifact $context -Name 'roots-after-release.json' -Path (Join-Path $cache 'control/roots.json'))
        Save-CacheFiles $context $cache 'after-release-owner'
        Invoke-ConfirmedCacheAction $context $session $cache 'Clear' { param($value) $value.operationRows -match 'Deleted' }
        Save-CacheFiles $context $cache 'after-clear'
        Send-CacheAction $context $session 'SetBudget' 16777216
        [void](Capture-CacheWindow $context $session 'raise-budget' { param($value) $value.operationRows -match 'Shared budget.*Written' })

        Send-Install $context $session $cache $origin $id $damage $false
        [void](Wait-Installed $context $session)
        [IO.File]::WriteAllText((Join-Path $cache "installed/$id/$damage/content/payload.bin"), 'injected damage')
        Save-CacheFiles $context $cache 'before-verify'
        Send-CacheAction $context $session 'Verify'
        [void](Capture-CacheWindow $context $session 'verify' { param($value) $value.operationRows -match 'Quarantined' })
        $lock = [IO.File]::Open((Join-Path $cache 'control/transaction.lock'), 'Open', 'ReadWrite', 'None')
        try {
            Send-CacheAction $context $session 'Refresh'
            [void](Capture-CacheWindow $context $session 'observation-busy' { param($value) $value.observation -eq 'Busy' })
        }
        finally { $lock.Dispose() }
        Send-CacheAction $context $session 'Refresh'
        [void](Capture-CacheWindow $context $session 'observed-after-busy' { param($value) $value.observation -eq 'Available' })

        Send-Install $context $session $cache $origin $id $reopen $false
        [void](Wait-Installed $context $session)
        [IO.File]::WriteAllText((Join-Path $cache "installed/$id/$reopen/content/payload.bin"), 'reopen damage')
        [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'StopBeforePhysicalRemoval' ('new object[] {{ {0} }}' -f (Quote-CSharp $reopenSignals))))
        Send-CacheAction $context $session 'Verify'
        try {
            [void](Save-ScenarioArtifact $context -Name 'reopen-old-worker.txt' -Content (Wait-Signal (Join-Path $reopenSignals 'renamed')))
            $old = ConvertFrom-Json (Read-ScenarioEditor $context $session -Code $readCache)
            if (!$old.busy -or !$old.action) { throw 'The old Verify action was not waiting at the rename stop.' }
            $oldAction = "$($old.domain)|$($old.window)|$($old.action)"
            [void](Save-ScenarioArtifact $context -Name 'reopen-old-action.json' -Content ($old | ConvertTo-Json -Depth 5))
            [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'Close'))
            [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'Open'))
            $reopened = Capture-CacheWindow $context $session 'reopened-while-worker-active' {
                param($value) $value.observation -eq 'Busy' -and $value.operationRows.Count -eq 0
            }
            if ($reopened.domain -cne $old.domain -or $reopened.window -ceq $old.window -or $reopened.root -cne $old.root) {
                throw 'The reopen control did not open a new window for the same root in the old domain.'
            }
        }
        finally { [IO.File]::WriteAllText((Join-Path $reopenSignals 'release'), '') }
        [void](Save-ScenarioArtifact $context -Name 'reopen-old-worker-resumed.txt' -Content (Wait-Signal (Join-Path $reopenSignals 'resumed')))
        $terminal = Wait-Signal (Join-Path $reopenSignals 'worker-terminal')
        $consumed = Wait-Signal (Join-Path $reopenSignals 'callback-consumed')
        [void](Save-ScenarioArtifact $context -Name 'reopen-worker-terminal.txt' -Content $terminal)
        [void](Save-ScenarioArtifact $context -Name 'reopen-callback-consumed.txt' -Content $consumed)
        if ($terminal -cne "$oldAction|RanToCompletion" -or $consumed -cne $oldAction) {
            throw 'The terminal Task and consumed update must both match the retired window and action.'
        }
        $baseline = ConvertFrom-Json (Read-ScenarioEditor $context $session -Code $readCache)
        [void](Save-ScenarioArtifact $context -Name 'reopen-paint-baseline.json' -Content ($baseline | ConvertTo-Json -Depth 5))
        $paintedAfterConsumption = {
            param($value)
            $value.domain -ceq $reopened.domain -and $value.window -ceq $reopened.window -and
                $value.root -ceq $reopened.root -and $value.paintCount -gt $baseline.paintCount -and
                !$value.action -and !$value.operation -and $value.operationRows.Count -eq 0
        }.GetNewClosure()
        [void](Capture-CacheWindow $context $session 'reopened-after-release' $paintedAfterConsumption)

        $rawRoute = Read-ScenarioEditor $context $session -Code (Cache-Code 'ReadRoute')
        $previousRoute = ConvertFrom-Json $rawRoute
        [void](Save-ScenarioArtifact $context -Name 'route-before.json' -Content $rawRoute)
        if ($previousRoute.effective -cne 'Source') {
            $routeChanged = $true
            [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'SetSourceRoute'))
        }
        $sourceRoute = ConvertFrom-Json (Read-ScenarioEditor $context $session -Code (Cache-Code 'ReadRoute'))
        if ($sourceRoute.effective -cne 'Source') { throw 'Source route was not selected.' }
        $playOffset = (Get-Item -LiteralPath $session.LogPath).Length
        $enteredPlay = $true
        [void](Send-ScenarioEditor $context $session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";')
        $entered = Wait-EditorLog $session $playOffset '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|Blocked|StartupFailed)\b.*$' 120
        [void](Save-ScenarioArtifact $context -Name 'entered-play.log' -Content $entered)
        if ($entered -notmatch 'state=EnteredPlay\b') { throw "Source Play did not enter: $entered" }
        [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'Open'))
        $playOpen = Capture-CacheWindow $context $session 'play-window-open' { param($value) $value.observation -in @('Available', 'Busy') }
        $deadline = [DateTime]::UtcNow.AddSeconds(60)
        $gateWatcher = [IO.FileSystemWatcher]::new((Join-Path $cache 'control'), 'transaction.lock')
        try {
            do {
                $gate = Read-TransactionGate $cache
                if ($gate -ceq 'AcquiredAndReleased') { break }
                [void]$gateWatcher.WaitForChanged([IO.WatcherChangeTypes]::Changed, 500)
            } while ([DateTime]::UtcNow -lt $deadline)
            if ($gate -cne 'AcquiredAndReleased') { throw 'The cache transaction did not become available before Refresh.' }
        }
        finally { $gateWatcher.Dispose() }
        Send-CacheAction $context $session 'Refresh'
        $refreshed = { param($value) $value.observation -eq 'Available' -and $value.presentationVersion -gt $playOpen.presentationVersion }.GetNewClosure()
        $playWindow = Capture-CacheWindow $context $session 'play-window' $refreshed
        [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'FocusGameView'))
        $sameObservation = {
            param($value)
            foreach ($paint in @($value.playPaint, $value.gamePaint)) {
                if ($paint.root -cne $cache -or $paint.utc -cne $playWindow.observationUtc -or
                    $paint.selectionVersion -ne $playWindow.selectionVersion) { return $false }
            }
            return ($value.playCacheRows.Count -eq 1 -and $value.gameCacheRows.Count -eq 1 -and
                $value.playCacheRows[0] -ceq $value.gameCacheRows[0] -and $value.gameCacheRows[0].Contains($playWindow.observationUtc))
        }.GetNewClosure()
        [void](Capture-CacheWindow $context $session 'play-and-game-view-drawn' $sameObservation)
        Exit-CachePlay $context $session
        $enteredPlay = $false

        [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'Open'))
        $oldWindow = Capture-CacheWindow $context $session 'before-reload-window' { param($value) $value.observation -eq 'Available' }
        $oldDomain = $oldWindow.domain
        Send-Install $context $session $cache $origin $id $reload $false
        [void](Wait-Installed $context $session)
        $reloadContent = Join-Path $cache "installed/$id/$reload/content"
        [IO.File]::WriteAllText((Join-Path $reloadContent 'payload.bin'), 'reload damage')
        [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'StopBeforePhysicalRemoval' ('new object[] {{ {0} }}' -f (Quote-CSharp $signals))))
        Send-CacheAction $context $session 'Verify'
        $renamed = Wait-Signal (Join-Path $signals 'renamed')
        [void](Save-ScenarioArtifact $context -Name 'rename-signal.txt' -Content $renamed)
        $oldVerify = ConvertFrom-Json (Read-ScenarioEditor $context $session -Code $readCache)
        [void](Save-ScenarioArtifact $context -Name 'before-reload-action.json' -Content ($oldVerify | ConvertTo-Json -Depth 5))
        if ($oldVerify.domain -cne $oldDomain -or $oldVerify.window -cne $oldWindow.window -or !$oldVerify.busy -or !$oldVerify.action) {
            throw 'The Verify action was not held in the old reload window.'
        }
        $offset = (Get-Item -LiteralPath $session.LogPath).Length
        [void](Send-ScenarioEditor $context $session -Code 'UnityEditor.EditorUtility.RequestScriptReload(); return "requested";')
        try {
            [void](Save-ScenarioArtifact $context -Name 'reload-wait.log' -Content (Wait-EditorLog $session $offset '^\[ContentCache\] Cache operation interrupted by assembly reload.*$'))
            [void](Save-ScenarioArtifact $context -Name 'gate-during-reload.json' -Content ((Read-TransactionGate $cache) | ConvertTo-Json))
            Save-CacheFiles $context $cache 'at-reload-timeout'
        }
        finally { [IO.File]::WriteAllText((Join-Path $signals 'release'), $oldDomain) }
        [void](Save-ScenarioArtifact $context -Name 'unity-reloading.log' -Content (Wait-EditorLog $session $offset '^Reloading assemblies.*$' 120))
        $initialized = Wait-EditorLog $session $offset '^\[ContentAcquire\] domain initialized.*$' 120
        [void](Save-ScenarioArtifact $context -Name 'new-domain-initialized.log' -Content $initialized)
        $newDomain = Read-ScenarioEditor $context $session -Code (Cache-Code 'DomainId')
        if (!$newDomain -or $newDomain -ceq $oldDomain) { throw 'The old domain still answers after reload.' }
        foreach ($signal in @('resumed','interrupted','release','worker-terminal','callback-consumed')) {
            $path = Join-Path $signals $signal
            if (Test-Path -LiteralPath $path -PathType Leaf) {
                [void](Save-ScenarioArtifact $context -Name ($signal + '.txt') -Path $path)
            }
        }
        [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'Open'))
        $newWindowPainted = {
            param($value)
            $value.domain -ceq $newDomain -and $value.window -cne $oldWindow.window -and $value.root -ceq $cache -and
                $value.observation -eq 'Available' -and !$value.action -and !$value.operation -and $value.operationRows.Count -eq 0
        }.GetNewClosure()
        [void](Capture-CacheWindow $context $session 'after-reload-window' $newWindowPainted)
        $argsLiteral = 'new object[] {{ {0}, {1} }}' -f (Quote-CSharp $reload), (Quote-CSharp $reloadContent)
        $gates = @{ previous = $oldDomain; current = $newDomain; tx = (Read-TransactionGate $cache)
            revision = (Read-ScenarioEditor $context $session -Code (Cache-Code 'TryDeleteLease' $argsLiteral)) }
        [void](Save-ScenarioArtifact $context -Name 'gates-before-recovery.json' -Content ($gates | ConvertTo-Json -Depth 4))
        Save-CacheFiles $context $cache 'before-recovery'
        Send-Install $context $session $cache $origin $id $reload $false
        [void](Save-ScenarioArtifact $context -Name 'normal-acquisition.txt' -Content (Wait-Installed $context $session))
        Send-CacheAction $context $session 'Refresh'
        [void](Capture-CacheWindow $context $session 'after-recovery' { param($value) $value.observation -eq 'Available' })
        Save-CacheFiles $context $cache 'after-recovery-files'
        return @{ root = $cache; revision = $reload; old = $oldDomain; current = $newDomain }
    }
    catch { $bodyFailure = $_; throw }
    finally {
        $cleanupFailure = $null
        foreach ($path in @((Join-Path $signals 'lease-release'), (Join-Path $signals 'release'), (Join-Path $reopenSignals 'release'))) {
            try { [IO.File]::WriteAllText($path, '') }
            catch { if ($null -eq $cleanupFailure) { $cleanupFailure = $_ } }
        }
        try {
            if ($enteredPlay -and (Read-ScenarioEditor $context $session -Code 'return UnityEditor.EditorApplication.isPlaying.ToString();') -ceq 'True') {
                Exit-CachePlay $context $session
            }
        }
        catch { if ($null -eq $cleanupFailure) { $cleanupFailure = $_ } }
        try {
            if ($null -ne $previousRoute) {
                if ($routeChanged) {
                    $routeArg = Quote-CSharp $previousRoute.value
                    [void](Send-ScenarioEditor $context $session -Code (Cache-Code 'RestoreRoute' ('new object[] {{ {0} }}' -f $routeArg)))
                }
                $readBack = Read-ScenarioEditor $context $session -Code (Cache-Code 'ReadRoute')
                [void](Save-ScenarioArtifact $context -Name 'route-restored.json' -Content $readBack)
                $route = ConvertFrom-Json $readBack
                if ($route.isSet -ne $previousRoute.isSet -or $route.value -cne $previousRoute.value) {
                    throw 'The original Play route was not restored.'
                }
            }
        }
        catch { if ($null -eq $cleanupFailure) { $cleanupFailure = $_ } }
        finally {
            try { [void](Stop-ScenarioEditor $context $session) }
            catch { if ($null -eq $cleanupFailure) { $cleanupFailure = $_ } }
            try { [void](Reset-ScenarioFiles $context -Checkout 'E') }
            catch { if ($null -eq $cleanupFailure) { $cleanupFailure = $_ } }
        }
        if ($null -ne $cleanupFailure) {
            try { [void](Save-ScenarioArtifact $context -Name 'cleanup-failure.txt' -Content ($cleanupFailure | Out-String)) }
            catch { Write-Warning "Could not save cleanup failure: $($_.Exception.Message)" }
            if ($null -eq $bodyFailure) { throw $cleanupFailure }
        }
    }
}

$checkoutRoots = if ($EditorCheckout) { @{ E = $EditorCheckout } } else { @{} }
$result = Invoke-Scenario $scenario -RunId $RunId -Commit $Head -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots
if ($result.RunRoot) { Write-Host "[s5c2-cache] $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
