<#
.SYNOPSIS
    S4-3c-3（cache の保持の根と最後の利用）の実機の case F（F1〜F5）の列を実行する。
.DESCRIPTION
    S4-5b 以降、単位の Play で Title を押すと遷移前に残り全単位を要求し、取得失敗や 120 秒の期限切れで Title に留まる。
    押下後の要求・時刻・到達・失敗は各測定時点の結果として扱う。旧条件を取り直す場合は実測記録の head を使う。
    動作確認と判定 C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s43c3` で、
    検証用の checkout X を 1 つ使い、HANDOFF の §5 の検証経路の順に走らせる（HANDOFF は harvest の後に削除した。git の commit 5b6b98dbcd78e3f6ecdf63c4cac223dfdfa76689 の docs/handoff/CONTENT_CACHE_RETENTION.md）。
    S4-3c-2 の driver（tools/s43c2-cache-repair.ps1）を写した。s43c2 の driver は変えずに残す。

    - F1: batch の Unity で SampleGameUnitReleaseBatch.Run（spring-full）を呼び、run の取得元の root へ単位の revision R を出す（S4-3c-2 の E1 と同じ）。
    - F2F5: 窓のある Editor で、(F2) 空の cache から Play ボタンを押して Title まで進め、開始を 1 回送って季節の Stable まで進め、ExitPlaymode で
      止め、起動の観測の終わりを待って、probe の Inspect の写しと control の記録を書き出す。driver が Play record・log・file system から
      Used_F2・Spec_F2・Other_F2 と S を作り、詰め物の大きさ G = 2S + 8 MiB（MiB に切り上げ）を決める。(F3) probe が詰め物の revision X を
      contentSet probe-filler で入れ、使用量 U1 から予算 B = U1 + G/2 を決めて SetBudget(B) し、同じ大きさの Y を入れる（installer には 2B）。
      (F4) probe が取得元の directory を退避し、Editor log の長さを残す。(F5) もう一度 Play を押して季節の Stable まで進め、記録器を退避して止める。
    - Cleanup: 取得元の directory と、この run が書いた管理する file を戻す。

    checkout の用意と事前確認、process の起動と終了の確認、Editor の adapter、run の root と外部 root、証拠の置き場は基盤が持つ
    （契約は tools/Harness/README.md の「実機の検証の scenario」）。game と cache に固有の操作と観測は SampleGame の Editor の probe
    （SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe）を eval から型で 1 行で呼ぶ。製品の型の member を名前の文字列で引かない。

    この driver は合否を判定しない。期待の集合と (4) の原値を driver.jsonl に残し、照合は判定の担当が原記録で HANDOFF §5 の (1)〜(9) のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。省けば UTC の時刻から作る（止まった run を続ける時は同じ値と -Only を渡す）。
.PARAMETER Only
    走らせる case（既定は全て: F1、F2F5、Cleanup）。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Head
    対象の commit（implementation head）。省くと driver のある checkout の HEAD になるので、判定 C では省かない。
.PARAMETER Checkout
    checkout X（登録した検証用の checkout）。省けば基盤が `<主の worktree の親>\osm-v\s43c3-X` を用意する。
#>
[CmdletBinding()]
param(
    [string]$RunId = '',
    [string[]]$Only = @(),
    [switch]$DryRun,
    [Alias('Commit')][string]$Head = '',
    [Alias('XRoot')][string]$Checkout = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

if (-not $RunId) { $RunId = 'r' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss', [Globalization.CultureInfo]::InvariantCulture) }

$purpose = 'spring-full'
$target = 'StandaloneWindows64-Player'
$deliverySettings = 'unity/UserSettings/OSMContentDelivery.json'
$originSettings = 'unity/UserSettings/OSMContentOrigin.json'
$pinFile = 'unity/UserSettings/OSMContentPin.json'
$searchSettings = 'unity/UserSettings/Search.settings'
$resultFile = 'artifacts/bs2b/batch/last-unit-result.json'
$reportsRelative = 'artifacts/bs2b/reports'
$headRelative = ".origin/$purpose/$target.json"
$batchMethod = 'SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run'
$probe = 'SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe'
$recordKey = 'OSM.PlayEntry.Record.v1'
# F1 の上限（単位ごとに Unity の build が直列に走る）。
$releaseTimeoutMs = 7200000
# Play を押してから Title までの上限（取得を含む）と、季節の各観測の上限。
$titleTimeoutMs = 600000
$stepTimeoutMs = 120000
# 先読みの log の待ちの上限（timedOut を記録して先へ進む）。
$prefetchTimeoutMs = 180000
# 詰め物の install の上限（G は数十 MiB）。
$fillerTimeoutMs = 600000
$firstScenePattern = '^\[AppInit\] Editor content directory first scene: scene=Title\b'
$prefetchPattern = '^\[ContentUnits\] supply .*\bkind=Prefetch\b'
$idleReclaimPattern = '^\[ContentRetention\] idle reclaim .*$'
$initialCell = 'Spring_Cell_0_4'
$seasonScenes = @('InGameSession', $initialCell)
$recordScenes = @($initialCell, 'Spring_Lighting', 'PlayerScene')
$fillerX = 'filler-x'
$fillerY = 'filler-y'
$mib = 1048576L
# checkout X の設定の予算（既定の 10 GiB のまま）。
$settingsBudget = 10737418240

# ─── 証拠と設定 ───

function Save-Evidence([psobject]$Context, [string]$Name, [AllowNull()] [object]$Content = $null, [string]$Path = '') {
    # -DryRun では基盤の関数が値を返さないので、証拠を残さない（空の値を証拠と取り違えない）。
    if ($Context.DryRun) { return $null }
    if ($Path) {
        if (-not (Test-Path -LiteralPath $Path)) { return Save-ScenarioArtifact $Context -Name "$Name.missing.txt" -Content "not found: $Path" }
        return Save-ScenarioArtifact $Context -Name $Name -Path $Path
    }
    return Save-ScenarioArtifact $Context -Name $Name -Content $Content
}

function Get-Sha256([string]$Path) { return (Get-FileHash -Algorithm SHA256 -LiteralPath $Path).Hash.ToLowerInvariant() }

function Get-FileListing([string]$Root) {
    # root の下の全 file の相対 path（/ 区切り）と bytes。無ければ exists=false。
    $listing = [ordered]@{ root=$Root; exists=(Test-Path -LiteralPath $Root); files=@() }
    if (-not $listing.exists) { return $listing }
    $full = [IO.Path]::GetFullPath($Root).TrimEnd('\', '/')
    $listing.files = @(Get-ChildItem -LiteralPath $full -File -Recurse -Force | Sort-Object -Property FullName | ForEach-Object {
        [ordered]@{ path=$_.FullName.Substring($full.Length + 1).Replace('\', '/'); bytes=$_.Length } })
    return $listing
}

function Set-RunSettings([psobject]$Context) {
    # 取得元の root と cache root は run の外部 root の下（基盤が作る。製品が先に作ると run の物と読めない）。pin の file は置かない。
    # 選んだ base の記録は製品が書く file なので管理しない（cache root の key で引くので、run ごとの新しい cache root では前の記録に当たらない）。
    $origin = Get-ScenarioDirectory $Context -Purpose 'origin'
    $cache = Get-ScenarioDirectory $Context -Purpose 'cache'
    [void](Set-ScenarioFile $Context -Checkout 'X' -Path $originSettings -Content (ConvertTo-Json -InputObject ([ordered]@{ originRoot=$origin; lanBaseUrl='' })))
    [void](Set-ScenarioFile $Context -Checkout 'X' -Path $deliverySettings -Content (ConvertTo-Json -InputObject ([ordered]@{ cacheRoot=$cache; budget=10737418240 })))
    # Unity の Search の起動時の索引（Preferences の Index on editor startup。UserSettings を持たない検証用の checkout では既定で有効）を止める。
    # 索引は起動の後の遅延呼び出しで始まり、Play に入った後に走ると UnityEditor.Search の中で ArgumentOutOfRangeException を出すことがある
    # （OSM・SampleGame の frame の無い Editor の例外。S4-3c-2 の動作確認の E2 の記録器に 1 件入り、入口の record も StartupFailed にした）。
    # 製品の経路に関わらない Editor の背景の仕事を区間の外へ出すだけで、区間の Error・Exception の数え方は変えない。
    # Unity はこの 1 行の file を起動・終了で書き換えなかった（2026-12-07、6000.6.9f1 の窓のある Editor で確かめた）ので、Cleanup の照合で戻せる。
    [void](Set-ScenarioFile $Context -Checkout 'X' -Path $searchSettings -Content "indexOnEditorStartup = false`n")
    $root = $Context.Roots['X']
    if (-not $Context.DryRun -and (Test-Path -LiteralPath (Join-Path $root $pinFile))) { throw "pin の file があります（共通の初期状態は pin なし）: $(Join-Path $root $pinFile)" }
    Write-ScenarioRecord $Context ([ordered]@{ step='settings'; originRoot=$origin; cacheRoot=$cache })
    return [pscustomobject]@{ Origin=$origin; Cache=$cache }
}

# ─── F1: 出す ───

$runRelease = {
    param($context)
    $settings = Set-RunSettings $context
    $root = $context.Roots['X']
    $started = [DateTime]::UtcNow
    $batch = Invoke-ScenarioBatch $context -Method $script:batchMethod -Arguments '-osmPurpose', $script:purpose -TimeoutMs $script:releaseTimeoutMs -KillOnTimeout
    $summary = [ordered]@{ case='F1'; startedUtc=$started.ToString('o'); durationMs=[long]([DateTime]::UtcNow - $started).TotalMilliseconds
        batch=[ordered]@{ status=$batch.Status; exitCode=$batch.ExitCode; signaled=$batch.Signaled; forced=$batch.Forced; logPath=$batch.LogPath; pid=$batch.Pid } }
    if ($context.DryRun) { return $summary }
    # (9) batch の log に合間の回収の行が無い事を見るための行の数。
    $summary.idleReclaimLines = @(if ($batch.LogPath -and (Test-Path -LiteralPath $batch.LogPath)) {
        Select-String -LiteralPath $batch.LogPath -Pattern $script:idleReclaimPattern | ForEach-Object { $_.Line } })
    Write-ScenarioRecord $context ([ordered]@{ step='f1'; idleReclaimLines=$summary.idleReclaimLines })

    [void](Save-Evidence $context -Name 'last-unit-result.json' -Path (Join-Path $root $script:resultFile))
    $headPath = Join-Path $settings.Origin $script:headRelative
    [void](Save-Evidence $context -Name 'head.json' -Path $headPath)
    $summary.origin = Get-FileListing $settings.Origin
    if (Test-Path -LiteralPath $headPath) {
        # head の JSON と索引の bytes を driver が自分で読む（製品の型を参照しない）。
        $head = Get-Content -Raw -LiteralPath $headPath | ConvertFrom-Json
        $revision = "$($head.revision)"
        $indexPath = Join-Path $settings.Origin "$revision/revision.json"
        $summary.head = [ordered]@{ revision=$revision; manifestSha256="$($head.manifestSha256)"; form="$($head.form)"; path="$($head.path)" }
        if (Test-Path -LiteralPath $indexPath) {
            [void](Save-Evidence $context -Name 'revision.json' -Path $indexPath)
            $summary.indexSha256 = Get-Sha256 $indexPath
            $index = Get-Content -Raw -LiteralPath $indexPath | ConvertFrom-Json
            $summary.indexUnits = @($index.units | ForEach-Object { [ordered]@{ name="$($_.name)"; identity="$($_.identity)"; manifestSha256="$($_.manifestSha256)" } })
            foreach ($unit in $summary.indexUnits) {
                [void](Save-Evidence $context -Name "unit-$($unit.name)-transport.json" -Path (Join-Path $settings.Origin "$($unit.identity)/transport.json"))
            }
        }
        # build の記録（単位の計画・複製の表、preflight の root の GUID、outcome）。report の directory の名前は revision。
        $reports = Join-Path $root "$($script:reportsRelative)/$revision"
        foreach ($name in 'units.json', 'preflight.json', 'outcome.json') { [void](Save-Evidence $context -Name $name -Path (Join-Path $reports $name)) }
    }
    [void](Save-Evidence $context -Name 'f1.json' -Content (ConvertTo-Json -InputObject $summary -Depth 6))
    return $summary
}

# ─── F2〜F5: Play ボタンで起動して季節に入り、止め、詰め物で予算を超え、取得元を止めてもう一度 Play を押す ───

function Get-ProbeCode([string]$Call) { return "return $script:probe.$Call;" }

function Read-Probe([psobject]$Context, [psobject]$Session, [string]$Call) {
    return "$(Read-ScenarioEditor $Context $Session -Code (Get-ProbeCode $Call))"
}

function ConvertFrom-ProbeJson([string]$Value) {
    if (-not $Value) { return $null }
    try { return $Value | ConvertFrom-Json } catch { return $null }
}

function Wait-Probe([psobject]$Context, [psobject]$Session, [string]$Call, [scriptblock]$Until, [int]$TimeoutMs, [int]$QuietMs = 0) {
    # probe の読みを Until（JSON の object を受ける）が真になるまで繰り返す。期限を切れたら最後に読んだ値と timedOut を返す。
    # 待ちの条件は基盤の module から呼ばれる closure なので、この script の関数を使わずに JSON を読み、欄の無い値（probe の error）は偽にする。
    $observation = [ordered]@{ call=$Call; value=''; timedOut=$false; reason='' }
    try {
        $observation.value = "$(Wait-ScenarioEditor $Context $Session -Code (Get-ProbeCode $Call) -TimeoutMs $TimeoutMs -QuietMs $QuietMs -Until {
            param($value)
            try { $json = "$value" | ConvertFrom-Json; return $null -ne $json -and [bool](& $Until $json) } catch { return $false }
        }.GetNewClosure())"
    }
    catch {
        $observation.timedOut = $true
        $observation.reason = "$_"
        $observation.value = Read-Probe $Context $Session $Call
    }
    return $observation
}

function Get-LogLength([psobject]$Session) {
    if ($Session.DryRun -or -not (Test-Path -LiteralPath $Session.LogPath)) { return 0L }
    return (Get-Item -LiteralPath $Session.LogPath).Length
}

function Read-LogText([psobject]$Session, [long]$Offset) {
    # Editor.log の Offset（bytes）より後の全文。
    if ($Session.DryRun -or -not (Test-Path -LiteralPath $Session.LogPath)) { return '' }
    $stream = [IO.FileStream]::new($Session.LogPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try { [void]$stream.Seek([Math]::Min($Offset, $stream.Length), [IO.SeekOrigin]::Begin); return [IO.StreamReader]::new($stream).ReadToEnd() }
    finally { $stream.Dispose() }
}

function Wait-LogPattern([psobject]$Session, [long]$Offset, [string]$Pattern, [int]$TimeoutMs) {
    # Offset の後に Pattern に合う行が出るまで、Play への移行と取得の間に eval を送らずに Editor.log を読む。Editor が終わったら抜ける。
    $result = [ordered]@{ line=$null; editorExited=$false; timedOut=$false }
    if ($Session.DryRun) { return $result }
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($true) {
        $exited = $null -ne $Session.Handle -and $Session.Handle.WaitForExit(0)
        $match = [regex]::Match((Read-LogText $Session $Offset), $Pattern, [Text.RegularExpressions.RegexOptions]::Multiline)
        if ($match.Success) { $result.line = $match.Value.TrimEnd("`r"); break }
        if ($exited) { $result.editorExited = $true; break }
        if ([DateTime]::UtcNow -ge $deadline) { $result.timedOut = $true; break }
        Start-Sleep -Milliseconds 2000
    }
    return $result
}

function Get-PrefetchTiming([string]$RecorderJson) {
    # 記録器の全区間から、初回 Scene の行と先読みの行の index・時刻・行を拾う（判定しない観測。照合は判定の担当が原記録で行う）。
    $json = ConvertFrom-ProbeJson $RecorderJson
    $timing = [ordered]@{ firstScene=$null; prefetch=@() }
    if ($null -eq $json -or -not ($json.PSObject.Properties.Name -contains 'entries')) { return $timing }
    $first = @(@($json.entries) | Where-Object { "$($_.firstLine)" -match $script:firstScenePattern }) | Select-Object -First 1
    if ($null -ne $first) { $timing.firstScene = [ordered]@{ index=[int]$first.index; time="$($first.time)" } }
    $timing.prefetch = @(@($json.entries) | Where-Object { "$($_.firstLine)" -match $script:prefetchPattern } | ForEach-Object {
        [ordered]@{ index=[int]$_.index; time="$($_.time)"; type="$($_.type)"; line="$($_.firstLine)" } })
    return $timing
}

function Invoke-PlayToSeason([psobject]$Context, [psobject]$Session, [string]$Name) {
    # 1 回の Play: 入口の record を消し、記録器を空にして登録し、Play ボタンを押して Title まで、先読みの log を待ち、開始を 1 回送って
    # 季節の Stable まで進める。証拠は $Name の接頭辞で退避する。止めるのは呼び手（Stop-Play）。
    $play = [ordered]@{}
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.EraseString(`"$script:recordKey`"); return `"erased`";")
    $play.recorderStart = "$((Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'StartLogRecorder()')).Value)"
    $offset = Get-LogLength $Session
    $play.logOffset = $offset
    $send = Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";'
    $play.playSend = [ordered]@{ answered=[bool]$send.Answered; value="$($send.Value)"; sentUtc=[DateTime]::UtcNow.ToString('o') }
    $final = Wait-LogPattern $Session $offset '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|Blocked|StartupFailed)\b.*$' $script:titleTimeoutMs
    $play.entryLine = "$($final.line)"
    $play.entryTimedOut = $final.timedOut
    $play.title = Wait-Probe $Context $Session 'ReadScene("Title")' { param($j) $j.stable -and $j.hasRecord } $script:titleTimeoutMs 20000
    # 先読みの 2 行（kind=Prefetch）か、先読みの失敗の行が記録器に出るまで待つ（期限を切れても timedOut を記録して先へ進む）。
    $prefetch = Wait-Probe $Context $Session 'ReadLogRecorder(0)' {
        param($j)
        $lines = @(@($j.entries) | Where-Object { "$($_.firstLine)" -match '^\[ContentUnits\] supply .*\bkind=Prefetch\b' })
        return $lines.Count -ge 2 -or @($lines | Where-Object { "$($_.firstLine)" -match '\bstate=Failed\b' }).Count -gt 0
    } $script:prefetchTimeoutMs
    $play.prefetchWait = [ordered]@{ timedOut=$prefetch.timedOut; reason=$prefetch.reason; observedUtc=[DateTime]::UtcNow.ToString('o') }
    $play.timing = Get-PrefetchTiming $prefetch.value
    $play.entryRecord = Read-Probe $Context $Session 'ReadEntryRecord()'
    $ready = Wait-Probe $Context $Session 'ReadTitleStart()' { param($j) $j.titleStable -and $j.startButtonFound } $script:stepTimeoutMs
    $play.ready = $ready
    if (-not $ready.timedOut) {
        $sent = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'SendTitleStart()')
        $play.send = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)"; sentUtc=[DateTime]::UtcNow.ToString('o') }
        $play.scenes = @(foreach ($scene in $script:seasonScenes) { Wait-Probe $Context $Session "ReadScene(`"$scene`")" { param($j) $j.stable } $script:stepTimeoutMs })
        $play.records = @(foreach ($scene in $script:recordScenes) { Wait-Probe $Context $Session "ReadScene(`"$scene`")" { param($j) $j.hasRecord } $script:stepTimeoutMs })
        $play.installed = Read-Probe $Context $Session 'ReadInstalledUnits()'
    }
    else { $play.send = [ordered]@{ answered=$false; value=''; reason='Title was not ready for the start operation within the limit; the operation was not sent.' } }
    # supply の行（判定しない観測。照合は判定の担当が原記録で行う）。
    $play.supplyLines = @([regex]::Matches((Read-LogText $Session $offset), '^\[ContentUnits\] supply .*$', [Text.RegularExpressions.RegexOptions]::Multiline) |
        ForEach-Object { $_.Value.TrimEnd("`r") })
    [void](Save-Evidence $Context -Name "$Name-log-recorder.json" -Content (Read-Probe $Context $Session 'ReadLogRecorder(0)'))
    return $play
}

function Stop-Play([psobject]$Context, [psobject]$Session) {
    $exit = Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";'
    return [ordered]@{
        exitSend=[ordered]@{ answered=[bool]$exit.Answered; value="$($exit.Value)"; sentUtc=[DateTime]::UtcNow.ToString('o') }
        stopped=(Wait-Probe $Context $Session 'ReadPlayState()' { param($j) -not $j.isPlaying -and -not $j.isPlayingOrWillChangePlaymode } 600000 45000)
    }
}

function Get-OriginRevision([psobject]$Settings) {
    # F1 が出した head の revision を driver が自分で読む（製品の型を参照しない）。
    $headPath = Join-Path $Settings.Origin $script:headRelative
    if (-not (Test-Path -LiteralPath $headPath)) { return '' }
    return "$((Get-Content -Raw -LiteralPath $headPath | ConvertFrom-Json).revision)"
}

function Wait-ObservationEnd([psobject]$Context, [psobject]$Session) {
    # 起動の観測の終わり（StopObserving。Edit mode に戻った時）を、入口の record の observing が偽になるまで待つ。
    return Wait-Probe $Context $Session 'ReadEntryRecord()' {
        param($j)
        ($j.PSObject.Properties.Name -contains 'record') -and -not [bool]$j.record.observing
    } $script:stepTimeoutMs
}

function Get-OwnerName([string]$ProjectRoot) {
    # A1-20 の規則を driver が自分で写す（製品の関数を呼ばない）: 絶対 path、区切りを / に、末尾の区切りを除き、小文字（invariant）。
    return [IO.Path]::GetFullPath($ProjectRoot).Replace('\', '/').TrimEnd('/').ToLowerInvariant()
}

function Get-InstalledListing([string]$Cache) {
    # installed/<set>/<名前> の directory ごとの名前・bytes・receipt の installedUtc（driver が file system から取る）。
    $installed = Join-Path $Cache 'installed'
    if (-not (Test-Path -LiteralPath $installed)) { return @() }
    return @(Get-ChildItem -LiteralPath $installed -Directory | ForEach-Object {
        $set = $_.Name
        Get-ChildItem -LiteralPath $_.FullName -Directory | Sort-Object -Property Name | ForEach-Object {
            $receipt = Join-Path $_.FullName 'receipt.json'
            $utc = ''
            # receipt の文字列をそのまま読む（ConvertFrom-Json は ISO の時刻を DateTime にして、地域の書式の文字列に変える）。
            if (Test-Path -LiteralPath $receipt) {
                $match = [regex]::Match((Get-Content -Raw -LiteralPath $receipt), '"installedUtc"\s*:\s*"([^"]*)"')
                if ($match.Success) { $utc = $match.Groups[1].Value }
            }
            [ordered]@{ contentSet=$set; name=$_.Name
                bytes=[long](@(Get-ChildItem -LiteralPath $_.FullName -File -Recurse -Force | Measure-Object -Property Length -Sum).Sum)
                installedUtc=$utc }
        }
    })
}

function Get-SupplyUnits([string[]]$Lines, [string]$Kind) {
    # supply の行のうち kind と state=Succeeded の行の units（, 区切り）の和。
    $units = [Collections.Generic.List[string]]::new()
    foreach ($line in $Lines) {
        if ($line -notmatch "\bkind=$Kind\b" -or $line -notmatch '\bstate=Succeeded\b') { continue }
        $match = [regex]::Match($line, '\bunits=(\S+)')
        if ($match.Success) { foreach ($unit in $match.Groups[1].Value.Split(',')) { if ($unit -and -not $units.Contains($unit)) { $units.Add($unit) } } }
    }
    return @($units)
}

function Save-ControlRecords([psobject]$Context, [psobject]$Settings, [string]$Prefix) {
    foreach ($name in 'roots.json', 'usage.json', 'budget.json') {
        [void](Save-Evidence $Context -Name "$Prefix-$name" -Path (Join-Path $Settings.Cache "control/$name"))
    }
}

function Invoke-RetentionCase([psobject]$Context, [psobject]$Session, [psobject]$Settings) {
    $summary = [ordered]@{}
    # 共通の初期状態: Play の入口の経路 Built・RunPurpose spring-full（Editor の利用者の設定）と、保存していない新しい空の Scene だけ。
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.EditorUserSettings.SetConfigValue(`"OSM.PlayEntry.RunPurpose`", `"$script:purpose`"); UnityEditor.EditorUserSettings.SetConfigValue(`"OSM.PlayEntry.Route`", `"Built`"); return `"set`";")
    $summary.entrySettings = "$(Read-ScenarioEditor $Context $Session -Code 'return UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.RunPurpose") + "|" + UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.Route");')"
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
    $summary.probe = Read-Probe $Context $Session 'ReadPlayState()'
    [void](Save-Evidence $Context -Name 'setup.json' -Content (ConvertTo-Json -InputObject $summary -Depth 4))
    if ($Context.DryRun) { return $summary }

    $root = $Context.Roots['X']
    $revision = Get-OriginRevision $Settings
    $indexPath = Join-Path $Settings.Origin "$revision/revision.json"
    $expected = [ordered]@{ owner=(Get-OwnerName (Join-Path $root 'unity')); contentSet=$script:purpose; revision=$revision
        indexSha256=$(if (Test-Path -LiteralPath $indexPath) { Get-Sha256 $indexPath } else { '' }); settingsBudget=$script:settingsBudget }
    [void](Save-Evidence $Context -Name 'revision.json' -Path $indexPath)
    Write-ScenarioRecord $Context ([ordered]@{ step='expected'; expected=$expected })

    # ─── F2: 空の cache から季節に入り、止め、観測の終わりを待って保持の写しを取る ───
    $before = [ordered]@{ cache=(Get-FileListing $Settings.Cache); pinPresent=(Test-Path -LiteralPath (Join-Path $root $script:pinFile)) }
    [void](Save-Evidence $Context -Name 'f2-before.json' -Content (ConvertTo-Json -InputObject $before -Depth 5))
    $f2 = Invoke-PlayToSeason $Context $Session 'f2'
    $f2.stop = Stop-Play $Context $Session
    $f2.observationEnd = Wait-ObservationEnd $Context $Session
    $f2.entryRecordAfter = Read-Probe $Context $Session 'ReadEntryRecord()'
    $f2.retention = Read-Probe $Context $Session 'ReadRetention()'
    [void](Save-Evidence $Context -Name 'f2-retention.json' -Content $f2.retention)
    [void](Save-Evidence $Context -Name 'f2-entry-record.json' -Content $f2.entryRecordAfter)
    Save-ControlRecords $Context $Settings 'f2'
    $f2.installed = Get-InstalledListing $Settings.Cache
    [void](Save-Evidence $Context -Name 'f2.json' -Content (ConvertTo-Json -InputObject $f2 -Depth 8))

    # 期待の集合（製品の分類でなく、Play record・log・file system から作る）。
    $record = ConvertFrom-ProbeJson $f2.entryRecordAfter
    $bootstrap = @()
    if ($null -ne $record -and ($record.PSObject.Properties.Name -contains 'record')) { $bootstrap = @($record.record.bootstrapUnits | ForEach-Object { "$_" }) }
    $used = [Collections.Generic.List[string]]::new()
    foreach ($unit in @($bootstrap) + @(Get-SupplyUnits $f2.supplyLines 'Request')) { if ($unit -and -not $used.Contains($unit)) { $used.Add($unit) } }
    $spec = @(Get-SupplyUnits $f2.supplyLines 'Prefetch' | Where-Object { -not $used.Contains($_) })
    $prefix = "$revision.u."
    $unitDirs = @($f2.installed | Where-Object { $_.contentSet -eq $script:purpose -and $_.name.StartsWith($prefix, [StringComparison]::Ordinal) })
    $other = @($unitDirs | ForEach-Object { $_.name.Substring($prefix.Length) } | Where-Object { -not $used.Contains($_) -and $spec -notcontains $_ })
    $s = [long](@($unitDirs | Where-Object { $spec -contains $_.name.Substring($prefix.Length) -or $other -contains $_.name.Substring($prefix.Length) } |
        ForEach-Object { $_.bytes } | Measure-Object -Sum).Sum)
    $g = [long]([Math]::Ceiling((2 * $s + 8 * $script:mib) / [double]$script:mib)) * $script:mib
    $sets = [ordered]@{ step='sets'; used=@($used); spec=$spec; other=$other; bootstrapUnits=$bootstrap; S=$s; G=$g; installedF2=$f2.installed }
    Write-ScenarioRecord $Context $sets
    $summary.f2 = [ordered]@{ entryLine=$f2.entryLine; used=$used.Count; spec=$spec.Count; other=$other.Count; S=$s; G=$g }

    # ─── F3: 詰め物 X を入れ、予算 B を記録し、同じ大きさの Y を入れる ───
    $f3 = [ordered]@{}
    $f3.x = Read-Probe $Context $Session "InstallFiller(`"$script:fillerX`", $g, $script:settingsBudget)"
    $f3.installedAfterX = Get-InstalledListing $Settings.Cache
    $f3.retentionAfterX = Read-Probe $Context $Session 'ReadRetention()'
    $afterX = ConvertFrom-ProbeJson $f3.retentionAfterX
    $u1 = if ($null -ne $afterX -and ($afterX.PSObject.Properties.Name -contains 'usedBytes')) { [long]$afterX.usedBytes } else { -1L }
    $b = $u1 + [long]($g / 2)
    $f3.setBudget = Read-Probe $Context $Session "SetBudget($b)"
    $f3.y = Read-Probe $Context $Session "InstallFiller(`"$script:fillerY`", $g, $(2 * $b))"
    $f3.installedAfterY = Get-InstalledListing $Settings.Cache
    $f3.retentionAfterY = Read-Probe $Context $Session 'ReadRetention()'
    [void](Save-Evidence $Context -Name 'f3.json' -Content (ConvertTo-Json -InputObject $f3 -Depth 8))
    [void](Save-Evidence $Context -Name 'f3-retention-after-y.json' -Content $f3.retentionAfterY)
    Save-ControlRecords $Context $Settings 'f3'
    $x = ConvertFrom-ProbeJson $f3.x
    $y = ConvertFrom-ProbeJson $f3.y
    $xEntry = @($f3.installedAfterX | Where-Object { $_.name -eq $script:fillerX }) | Select-Object -First 1
    $usedUtc = @($f2.installed | Where-Object { $_.name.StartsWith($prefix, [StringComparison]::Ordinal) -and $used.Contains($_.name.Substring($prefix.Length)) } |
        ForEach-Object { $_.installedUtc })
    $afterNames = @($f3.installedAfterY | ForEach-Object { "$($_.contentSet)/$($_.name)" })
    $beforeNames = @($f3.installedAfterX | ForEach-Object { "$($_.contentSet)/$($_.name)" })
    $pressure = [ordered]@{ step='pressure'; S=$s; G=$g; U1=$u1; B=$b; installerBudgetY=(2 * $b)
        xDirectoryBytes=$(if ($null -ne $xEntry) { $xEntry.bytes } else { -1 }); xInstalledUtc=$(if ($null -ne $xEntry) { $xEntry.installedUtc } else { '' })
        usedInstalledUtc=$usedUtc; sLessThanHalfG=($s -lt [long]($g / 2))
        xState=$(if ($null -ne $x -and ($x.PSObject.Properties.Name -contains 'state')) { "$($x.state)" } else { "$($f3.x)" })
        yState=$(if ($null -ne $y -and ($y.PSObject.Properties.Name -contains 'state')) { "$($y.state)" } else { "$($f3.y)" })
        yDirectoryBytes=$(if ($null -ne $y -and ($y.PSObject.Properties.Name -contains 'directoryBytes')) { [long]$y.directoryBytes } else { -1 })
        yUsedBefore=$(if ($null -ne $y -and ($y.PSObject.Properties.Name -contains 'usedBefore')) { [long]$y.usedBefore } else { -1 })
        yUsedAfter=$(if ($null -ne $y -and ($y.PSObject.Properties.Name -contains 'usedAfter')) { [long]$y.usedAfter } else { -1 })
        removedByY=@($beforeNames | Where-Object { $afterNames -notcontains $_ }); addedByY=@($afterNames | Where-Object { $beforeNames -notcontains $_ })
        installedAfterX=$f3.installedAfterX; installedAfterY=$f3.installedAfterY }
    Write-ScenarioRecord $Context $pressure
    $summary.f3 = [ordered]@{ x=$pressure.xState; y=$pressure.yState; B=$b; removedByY=$pressure.removedByY }

    # ─── F4: 取得元を止める ───
    $f4 = [ordered]@{ originRoot=$Settings.Origin; originSettingsCount=1 }
    $f4.move = Read-Probe $Context $Session "MoveDirectory(@`"$($Settings.Origin.Replace('"', '""'))`", @`"$("$($Settings.Origin).aside".Replace('"', '""'))`")"
    $f4.originExists = Test-Path -LiteralPath $Settings.Origin
    $f4.originSettings = Get-Content -Raw -LiteralPath (Join-Path $root $script:originSettings)
    $f4.logLength = Get-LogLength $Session
    $f4.observedUtc = [DateTime]::UtcNow.ToString('o')
    Write-ScenarioRecord $Context ([ordered]@{ step='origin-stopped'; originExists=$f4.originExists; logLength=$f4.logLength; originSettings=$f4.originSettings })
    [void](Save-Evidence $Context -Name 'f4.json' -Content (ConvertTo-Json -InputObject $f4 -Depth 6))

    # ─── F5: もう一度 Play を押して季節に入り、記録器を退避して止める ───
    $f5 = Invoke-PlayToSeason $Context $Session 'f5'
    [void](Save-Evidence $Context -Name 'f5-editor-log.txt' -Content (Read-LogText $Session $f4.logLength))
    [void](Save-Evidence $Context -Name 'log-recorder-all.json' -Content (Read-Probe $Context $Session 'StopLogRecorder()'))
    $f5.stop = Stop-Play $Context $Session
    $f5.observationEnd = Wait-ObservationEnd $Context $Session
    $f5.entryRecordAfter = Read-Probe $Context $Session 'ReadEntryRecord()'
    $f5.retention = Read-Probe $Context $Session 'ReadRetention()'
    $f5.installed = Get-InstalledListing $Settings.Cache
    $f5.requestLines = @([regex]::Matches((Read-LogText $Session $f4.logLength), '^\[ContentUnits\] supply .*\bkind=Request\b.*$',
        [Text.RegularExpressions.RegexOptions]::Multiline) | ForEach-Object { $_.Value.TrimEnd("`r") })
    [void](Save-Evidence $Context -Name 'f5-entry-record.json' -Content $f5.entryRecordAfter)
    Save-ControlRecords $Context $Settings 'f5'
    [void](Save-Evidence $Context -Name 'f5.json' -Content (ConvertTo-Json -InputObject $f5 -Depth 8))
    # (9) 合間の回収の行（Editor の起動からの全区間）。
    $idle = @([regex]::Matches((Read-LogText $Session 0), $script:idleReclaimPattern, [Text.RegularExpressions.RegexOptions]::Multiline) | ForEach-Object { $_.Value.TrimEnd("`r") })
    Write-ScenarioRecord $Context ([ordered]@{ step='f5'; requestLines=$f5.requestLines; installedF5=$f5.installed; idleReclaimLines=$idle })
    $summary.f5 = [ordered]@{ entryLine=$f5.entryLine; requestLines=$f5.requestLines.Count; idleReclaimLines=$idle.Count }
    return $summary
}

$runPlay = {
    param($context)
    $settings = Set-RunSettings $context
    $session = Start-ScenarioEditor $context -KillOnTimeout
    $summary = [ordered]@{ case='F2F5' }
    try { $summary.play = Invoke-RetentionCase $context $session $settings }
    catch { $summary.failure = "$_"; throw }
    finally {
        $exit = Stop-ScenarioEditor $context $session
        $summary.editorExitCode = $exit.ExitCode
        $summary.editorForced = $exit.Forced
        [void](Save-Evidence $context -Name 'case.json' -Content (ConvertTo-Json -InputObject $summary -Depth 6))
    }
    return $summary
}

$runCleanup = {
    param($context)
    # 取得元の directory を戻す（F4 で退避した名前から）。
    $origin = Get-ScenarioDirectory $context -Purpose 'origin' -PathOnly
    $restored = [ordered]@{ origin=$origin; moved=$false }
    if (-not $context.DryRun -and (Test-Path -LiteralPath "$origin.aside") -and -not (Test-Path -LiteralPath $origin)) {
        Move-Item -LiteralPath "$origin.aside" -Destination $origin
        $restored.moved = $true
    }
    return @{ origin=$restored; restored=@(Reset-ScenarioFiles $context -Checkout 'X') }
}

$writeCaseLine = {
    param($context, $result)
    Write-ScenarioRecord $context ([ordered]@{ case=$context.Case; attempt=$context.Attempt.Number; gitStatusSame=$result.GitStatusSame })
}

$scenario = New-Scenario -Name 's43c3' -Checkout 'X'
Add-ScenarioCase $scenario -Name 'F1' -Checkout 'X' -Body $runRelease -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'F2F5' -Checkout 'X' -Body $runPlay -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'Cleanup' -Checkout 'X' -Body $runCleanup -After $writeCaseLine

$checkoutRoots = @{}
if ($Checkout) { $checkoutRoots.X = $Checkout }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Head
if ($result.RunRoot) { Write-Host "[s43c3] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
