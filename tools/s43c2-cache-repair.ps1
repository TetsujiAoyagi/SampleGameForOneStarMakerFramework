<#
.SYNOPSIS
    S4-3c-2（収束する掃除と自動の修理）の実機の case E（E1〜E5）の列を実行する。
.DESCRIPTION
    S4-5b 以降、単位の Play で Title を押すと遷移前に残り全単位を要求し、取得失敗や 120 秒の期限切れで Title に留まる。
    押下後の要求・時刻・到達・失敗は各測定時点の結果として扱う。旧条件を取り直す場合は実測記録の head を使う。
    動作確認と判定 C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s43c2` で、
    検証用の checkout X を 1 つ使い、HANDOFF の §5 の検証経路の順に走らせる（HANDOFF は harvest の後に削除した。git の commit 191b0125698ec6a267ac36b13264d9a7e57bdf3e の docs/handoff/CONTENT_CACHE_SWEEP.md）。
    S4-4b-6 の driver（tools/s44b6-samplegame-prefetch.ps1）を写して、1 つの Editor で Play を 2 回押す形にした（E2 の後に Play を止め、
    probe で cache の単位の file を 1 つ消し、E4 で Play を押し直す）。s44b6 の driver は変えずに残す。

    - E1: batch の Unity で SampleGameUnitReleaseBatch.Run（spring-full）を呼び、run の取得元の root へ単位の revision を出す（S4-4b-6 と同じ）。
    - E2E5: 窓のある Editor で、(E2) 空の cache から Play ボタンを押して Title まで進め、先読みの log が 2 行（kind=Prefetch）か失敗の行が
      出るまで待ち（上限 180 秒）、Title の開始を 1 回送って季節の Stable まで進め、ExitPlaymode で止める。(E3) probe で
      `installed/<set>/<revision>.u.Season_Spring/content` の下の file のうち path の順で最初の 1 つの path と SHA-256 を記録してその file を消し、
      その時点の Editor log の bytes の長さを record に残す（E4 の観測はこの長さより後の行だけを読む）。(E4) もう一度 Play ボタンを押して
      Title まで、先読みの log を待ち、開始を 1 回送って季節の Stable まで進める。(E5) 消した path の file の在否と SHA-256 を probe で読み、
      記録器の全区間を退避して ExitPlaymode で止める。
    - Cleanup: この run が書いた管理する file（取得元と cache の設定、Search の起動時の索引を止める設定）を書く前へ戻す。

    checkout の用意と事前確認、process の起動と終了の確認、Editor の adapter、run の root と外部 root、証拠の置き場は基盤が持つ
    （契約は tools/Harness/README.md の「実機の検証の scenario」）。この file が持つのは、case の列、設定 file、操作の送り方・待ち・
    証拠の退避だけ。game に固有の操作と観測（Title の開始、Stable、installed の単位、入口の record、単位の file の削除と SHA-256）は
    SampleGame の Editor の probe（SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe）を eval から型で 1 行で呼ぶ。
    製品の型の member を名前の文字列で引かない。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §2.3 の AC12・§5 のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。省けば UTC の時刻から作る（止まった run を続ける時は同じ値と -Only を渡す）。
.PARAMETER Only
    走らせる case（既定は全て: E1、E2E5、Cleanup）。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Head
    対象の commit（implementation head）。省くと driver のある checkout の HEAD になるので、判定 C では省かない。
.PARAMETER Checkout
    checkout X（登録した検証用の checkout）。省けば基盤が `<主の worktree の親>\osm-v\s43c2-X` を用意する。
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
# E1 の上限（単位ごとに Unity の build が直列に走る。HANDOFF §5 の E1）。
$releaseTimeoutMs = 7200000
# Play を押してから Title までの上限（取得を含む）と、季節の各観測の上限（HANDOFF §5 の E2・E4）。
$titleTimeoutMs = 600000
$stepTimeoutMs = 120000
# 先読みの log の待ちの上限（HANDOFF §5 の E2・E4。timedOut を記録して先へ進む）。
$prefetchTimeoutMs = 180000
$firstScenePattern = '^\[AppInit\] Editor content directory first scene: scene=Title\b'
$prefetchPattern = '^\[ContentUnits\] supply .*\bkind=Prefetch\b'
$initialCell = 'Spring_Cell_0_4'
$seasonScenes = @('InGameSession', $initialCell)
$recordScenes = @($initialCell, 'Spring_Lighting', 'PlayerScene')
# 故障を入れる単位（HANDOFF §5 の E3。最初の季節の単位）。
$repairUnit = 'Season_Spring'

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
    # （OSM・SampleGame の frame の無い Editor の例外。動作確認の E2 の記録器に 1 件入り、入口の record も StartupFailed にした）。
    # 製品の経路に関わらない Editor の背景の仕事を区間の外へ出すだけで、区間の Error・Exception の数え方は変えない。
    # Unity はこの 1 行の file を起動・終了で書き換えなかった（2026-12-07、6000.6.9f1 の窓のある Editor で確かめた）ので、Cleanup の照合で戻せる。
    [void](Set-ScenarioFile $Context -Checkout 'X' -Path $searchSettings -Content "indexOnEditorStartup = false`n")
    $root = $Context.Roots['X']
    if (-not $Context.DryRun -and (Test-Path -LiteralPath (Join-Path $root $pinFile))) { throw "pin の file があります（共通の初期状態は pin なし）: $(Join-Path $root $pinFile)" }
    Write-ScenarioRecord $Context ([ordered]@{ step='settings'; originRoot=$origin; cacheRoot=$cache })
    return [pscustomobject]@{ Origin=$origin; Cache=$cache }
}

# ─── E1: 出す ───

$runRelease = {
    param($context)
    $settings = Set-RunSettings $context
    $root = $context.Roots['X']
    $started = [DateTime]::UtcNow
    $batch = Invoke-ScenarioBatch $context -Method $script:batchMethod -Arguments '-osmPurpose', $script:purpose -TimeoutMs $script:releaseTimeoutMs -KillOnTimeout
    $summary = [ordered]@{ case='E1'; startedUtc=$started.ToString('o'); durationMs=[long]([DateTime]::UtcNow - $started).TotalMilliseconds
        batch=[ordered]@{ status=$batch.Status; exitCode=$batch.ExitCode; signaled=$batch.Signaled; forced=$batch.Forced; logPath=$batch.LogPath; pid=$batch.Pid } }
    if ($context.DryRun) { return $summary }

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
    [void](Save-Evidence $context -Name 'e1.json' -Content (ConvertTo-Json -InputObject $summary -Depth 6))
    return $summary
}

# ─── E2〜E5: Play ボタンで起動して季節に入り、止め、単位の file を 1 つ消し、もう一度 Play を押して季節に入る ───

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
    # E1 が出した head の revision を driver が自分で読む（製品の型を参照しない）。
    $headPath = Join-Path $Settings.Origin $script:headRelative
    if (-not (Test-Path -LiteralPath $headPath)) { return '' }
    return "$((Get-Content -Raw -LiteralPath $headPath | ConvertFrom-Json).revision)"
}

function Invoke-PlayCase([psobject]$Context, [psobject]$Session, [psobject]$Settings) {
    $summary = [ordered]@{}
    # 共通の初期状態: Play の入口の経路 Built・RunPurpose spring-full（Editor の利用者の設定）と、保存していない新しい空の Scene だけ。
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.EditorUserSettings.SetConfigValue(`"OSM.PlayEntry.RunPurpose`", `"$script:purpose`"); UnityEditor.EditorUserSettings.SetConfigValue(`"OSM.PlayEntry.Route`", `"Built`"); return `"set`";")
    $summary.entrySettings = "$(Read-ScenarioEditor $Context $Session -Code 'return UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.RunPurpose") + "|" + UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.Route");')"
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
    $summary.probe = Read-Probe $Context $Session 'ReadPlayState()'
    [void](Save-Evidence $Context -Name 'setup.json' -Content (ConvertTo-Json -InputObject $summary -Depth 4))
    if ($Context.DryRun) { return $summary }

    # ─── E2: 空の cache から季節に入り、止める ───
    $root = $Context.Roots['X']
    $before = [ordered]@{ cache=(Get-FileListing $Settings.Cache); pinPresent=(Test-Path -LiteralPath (Join-Path $root $script:pinFile)) }
    [void](Save-Evidence $Context -Name 'e2-before.json' -Content (ConvertTo-Json -InputObject $before -Depth 5))
    $e2 = Invoke-PlayToSeason $Context $Session 'e2'
    $e2.stop = Stop-Play $Context $Session
    $e2.cacheAfter = Get-FileListing $Settings.Cache
    [void](Save-Evidence $Context -Name 'e2.json' -Content (ConvertTo-Json -InputObject $e2 -Depth 6))
    $summary.e2 = [ordered]@{ entryLine=$e2.entryLine; stoppedTimedOut=$e2.stop.stopped.timedOut }

    # ─── E3: Play の外で、cache の Season_Spring の単位の file を 1 つ消す（故障の注入） ───
    $e3 = [ordered]@{ revision=(Get-OriginRevision $Settings) }
    $e3.deleted = Read-Probe $Context $Session "DeleteFirstUnitFile(`"$($e3.revision)`", `"$script:repairUnit`")"
    # E4 の観測はこの長さより後の Editor log の行だけを読む（E2 の行を E4 の証拠に使わない）。
    $e3.logLength = Get-LogLength $Session
    $e3.observedUtc = [DateTime]::UtcNow.ToString('o')
    [void](Save-Evidence $Context -Name 'e3.json' -Content (ConvertTo-Json -InputObject $e3 -Depth 6))
    $deleted = ConvertFrom-ProbeJson $e3.deleted
    $summary.e3 = [ordered]@{ deleted=($null -ne $deleted -and ($deleted.PSObject.Properties.Name -contains 'deleted') -and [bool]$deleted.deleted) }

    # ─── E4: もう一度 Play を押して季節に入る ───
    $e4 = Invoke-PlayToSeason $Context $Session 'e4'
    [void](Save-Evidence $Context -Name 'e4-editor-log.txt' -Content (Read-LogText $Session $e3.logLength))
    [void](Save-Evidence $Context -Name 'e4.json' -Content (ConvertTo-Json -InputObject $e4 -Depth 6))
    $summary.e4 = [ordered]@{ entryLine=$e4.entryLine; sent=[bool]($e4.send.answered) }

    # ─── E5: 消した path の file を読み、記録器の全区間を退避して止める ───
    $e5 = [ordered]@{}
    if ($null -ne $deleted -and ($deleted.PSObject.Properties.Name -contains 'path')) {
        $e5.file = Read-Probe $Context $Session "ReadFileSha256(@`"$("$($deleted.path)".Replace('"', '""'))`")"
    }
    [void](Save-Evidence $Context -Name 'log-recorder-all.json' -Content (Read-Probe $Context $Session 'StopLogRecorder()'))
    $e5.stop = Stop-Play $Context $Session
    $e5.cacheAfter = Get-FileListing $Settings.Cache
    [void](Save-Evidence $Context -Name 'e5.json' -Content (ConvertTo-Json -InputObject $e5 -Depth 6))
    $summary.e5 = [ordered]@{ stoppedTimedOut=$e5.stop.stopped.timedOut }
    return $summary
}

$runPlay = {
    param($context)
    $settings = Set-RunSettings $context
    $session = Start-ScenarioEditor $context -KillOnTimeout
    $summary = [ordered]@{ case='E2E5' }
    try { $summary.play = Invoke-PlayCase $context $session $settings }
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
    return @{ restored=@(Reset-ScenarioFiles $context -Checkout 'X') }
}

$writeCaseLine = {
    param($context, $result)
    Write-ScenarioRecord $context ([ordered]@{ case=$context.Case; attempt=$context.Attempt.Number; gitStatusSame=$result.GitStatusSame })
}

$scenario = New-Scenario -Name 's43c2' -Checkout 'X'
Add-ScenarioCase $scenario -Name 'E1' -Checkout 'X' -Body $runRelease -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'E2E5' -Checkout 'X' -Body $runPlay -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'Cleanup' -Checkout 'X' -Body $runCleanup -After $writeCaseLine

$checkoutRoots = @{}
if ($Checkout) { $checkoutRoots.X = $Checkout }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Head
if ($result.RunRoot) { Write-Host "[s43c2] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
