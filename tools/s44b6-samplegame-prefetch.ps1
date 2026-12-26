<#
.SYNOPSIS
    S4-4b-6（要求の前に単位を cache へ取る先読み）の実機の case E（E1〜E4）の列を実行する。
.DESCRIPTION
    S4-5b 以降、単位の Play で Title を押すと遷移前に残り全単位を要求し、取得失敗や 120 秒の期限切れで Title に留まる。
    押下後の要求・時刻・到達・失敗は各測定時点の結果として扱う。旧条件を取り直す場合は実測記録の head を使う。
    動作確認と判定 C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s44b6` で、
    検証用の checkout X を 1 つ使い、HANDOFF の §5 の検証経路の順に走らせる（HANDOFF は harvest の後に削除した。git の commit cb2593613b0e13ddf1deee2790ff23bf41fb41f7 の docs/handoff/CONTENT_UNIT_PREFETCH.md）。
    S4-4b-5 の driver（tools/s44b5-samplegame-units.ps1）を写して、E2 に先読みの log の待ちを、E4 の前に記録器の全区間の退避を足した。
    s44b5 の driver は base の対照として流せるように変えずに残す。

    - E1: batch の Unity で SampleGameUnitReleaseBatch.Run（spring-full）を呼び、run の取得元の root へ単位の revision を出す（S4-4b-5 と同じ）。
    - E2E4: 窓のある Editor で、空の cache から Play ボタン（EnterPlaymode）を押して Title まで（E2）、記録器に先読みの log
      （`[ContentUnits] supply … kind=Prefetch`）が 2 行か先読みの失敗の行が出るまで待ち（上限 180 秒。timedOut を記録して先へ進む）、
      installed の単位を読み、記録器の index を保存してから Title の開始の操作を 1 回だけ送って季節に入るまで（E3）、
      記録器の全区間を退避してから ExitPlaymode で止めるまで（E4）を 1 つの Editor で続けて行う。
      初回 Scene の log・先読みの log・開始の操作の直前・季節の Stable の記録器（probe）の時刻を record に残す（判定しない観測）。
    - Cleanup: この run が書いた管理する file（取得元と cache の設定、Search の起動時の索引を止める設定）を書く前へ戻す。

    checkout の用意と事前確認、process の起動と終了の確認、Editor の adapter、run の root と外部 root、証拠の置き場は基盤が持つ
    （契約は tools/Harness/README.md の「実機の検証の scenario」）。この file が持つのは、case の列、設定 file、操作の送り方・待ち・
    証拠の退避だけ。game に固有の操作と観測（Title の開始、load の記録、Stable、installed の単位、入口の record、log の種類）は
    SampleGame の Editor の probe（SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe）を eval から型で 1 行で呼ぶ。
    製品の型の member を名前の文字列で引かない。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §2.5・§5 のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。省けば UTC の時刻から作る（止まった run を続ける時は同じ値と -Only を渡す）。
.PARAMETER Only
    走らせる case（既定は全て: E1、E2E4、Cleanup）。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Head
    対象の commit（implementation head）。省くと driver のある checkout の HEAD になるので、判定 C では省かない。
.PARAMETER Checkout
    checkout X（登録した検証用の checkout）。省けば基盤が `<主の worktree の親>\osm-v\s44b6-X` を用意する。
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
$selectionRecord = 'unity/UserSettings/OSMContentBaseSelection.json'
$searchSettings = 'unity/UserSettings/Search.settings'
$resultFile = 'artifacts/bs2b/batch/last-unit-result.json'
$reportsRelative = 'artifacts/bs2b/reports'
$headRelative = ".origin/$purpose/$target.json"
$batchMethod = 'SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run'
$probe = 'SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe'
$recordKey = 'OSM.PlayEntry.Record.v1'
# E1 の上限（単位ごとに Unity の build が直列に走り、所要は未測定。HANDOFF §5 の E1）。
$releaseTimeoutMs = 7200000
# E2 の上限（Play を押した時の取得を含む）、E3 の各観測の上限（HANDOFF §5 の E2・E3）。
$titleTimeoutMs = 600000
$stepTimeoutMs = 120000
# 先読みの log の待ちの上限（HANDOFF §5 の E2。timedOut を記録して先へ進む）。
$prefetchTimeoutMs = 180000
$firstScenePattern = '^\[AppInit\] Editor content directory first scene: scene=Title\b'
$prefetchPattern = '^\[ContentUnits\] supply .*\bkind=Prefetch\b'
$initialCell = 'Spring_Cell_0_4'
$seasonScenes = @('InGameSession', $initialCell)
$recordScenes = @($initialCell, 'Spring_Lighting', 'PlayerScene')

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

# ─── E2〜E4: Play ボタンで起動し、季節に入り、止める ───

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

function Get-RecorderMark([psobject]$Context, [psobject]$Session) {
    # 記録器の今の件数と probe の時刻（区間の境と、判定しない時刻の観測）。記録の中身は読まない（fromIndex を件数の上限の外に置く）。
    $json = ConvertFrom-ProbeJson (Read-Probe $Context $Session 'ReadLogRecorder(2147483647)')
    if ($null -eq $json -or -not ($json.PSObject.Properties.Name -contains 'count')) { return [ordered]@{ count=-1; time='' } }
    return [ordered]@{ count=[int]$json.count; time="$($json.time)" }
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

function Get-RecorderCount([psobject]$Context, [psobject]$Session) {
    $json = ConvertFrom-ProbeJson (Read-Probe $Context $Session 'ReadLogRecorder(0)')
    if ($null -eq $json -or -not ($json.PSObject.Properties.Name -contains 'count')) { return -1 }
    return [int]$json.count
}

function Save-Interval([psobject]$Context, [psobject]$Session, [string]$Name, [long]$Offset, [int]$FromIndex) {
    # 区間の Editor.log の全文と、記録器の区間の記録（種類つき）を退避する。
    [void](Save-Evidence $Context -Name "$Name-editor-log.txt" -Content (Read-LogText $Session $Offset))
    [void](Save-Evidence $Context -Name "$Name-log-recorder.json" -Content (Read-Probe $Context $Session "ReadLogRecorder($FromIndex)"))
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

    # ─── E2 ───
    $root = $Context.Roots['X']
    $selection = Join-Path $root $script:selectionRecord
    $before = [ordered]@{ cache=(Get-FileListing $Settings.Cache); pinPresent=(Test-Path -LiteralPath (Join-Path $root $script:pinFile))
        selectionPresent=(Test-Path -LiteralPath $selection) }
    if ($before.selectionPresent) { [void](Save-Evidence $Context -Name 'e2-selection-before.json' -Path $selection) }
    [void](Save-Evidence $Context -Name 'e2-before.json' -Content (ConvertTo-Json -InputObject $before -Depth 5))
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.EraseString(`"$script:recordKey`"); return `"erased`";")
    $recorder = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'StartLogRecorder()')
    $e2Offset = Get-LogLength $Session
    $play = Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";'
    $e2 = [ordered]@{ sentUtc=[DateTime]::UtcNow.ToString('o'); logOffset=$e2Offset; recorderStart="$($recorder.Value)"; playSend=[ordered]@{ answered=[bool]$play.Answered; value="$($play.Value)" } }
    $final = Wait-LogPattern $Session $e2Offset '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|Blocked|StartupFailed)\b.*$' $script:titleTimeoutMs
    $e2.entryLine = "$($final.line)"
    $e2.entryTimedOut = $final.timedOut
    $title = Wait-Probe $Context $Session 'ReadScene("Title")' { param($j) $j.stable -and $j.hasRecord } $script:titleTimeoutMs 20000
    $e2.title = $title
    $e2.titleObservedUtc = [DateTime]::UtcNow.ToString('o')
    # 先読みの 2 行（kind=Prefetch）か、先読みの失敗の行が記録器に出るまで待つ。待ちの条件は基盤の module から呼ばれる closure なので、
    # この script の変数・関数を使わずに書く。期限を切れても timedOut を記録して先へ進む（否定の結果を「分からない」に逃がさない）。
    $prefetch = Wait-Probe $Context $Session 'ReadLogRecorder(0)' {
        param($j)
        $lines = @(@($j.entries) | Where-Object { "$($_.firstLine)" -match '^\[ContentUnits\] supply .*\bkind=Prefetch\b' })
        return $lines.Count -ge 2 -or @($lines | Where-Object { "$($_.firstLine)" -match '\bstate=Failed\b' }).Count -gt 0
    } $script:prefetchTimeoutMs
    $e2.prefetchWait = [ordered]@{ timedOut=$prefetch.timedOut; reason=$prefetch.reason; observedUtc=[DateTime]::UtcNow.ToString('o') }
    $e2.timing = Get-PrefetchTiming $prefetch.value
    [void](Save-Evidence $Context -Name 'e2-prefetch-log-recorder.json' -Content $prefetch.value)
    # installed は先読みの log の後に読む（S4-4b-5 の「Title の時点で installed は bootstrap だけ」の期待は使わない）。
    $e2.installed = Read-Probe $Context $Session 'ReadInstalledUnits()'
    $e2.entryRecord = Read-Probe $Context $Session 'ReadEntryRecord()'
    $e2.recorderEnd = Get-RecorderCount $Context $Session
    Save-Interval $Context $Session 'e2' $e2Offset 0
    [void](Save-Evidence $Context -Name 'e2.json' -Content (ConvertTo-Json -InputObject $e2 -Depth 6))
    $summary.e2 = [ordered]@{ entryLine=$e2.entryLine; titleTimedOut=$title.timedOut }

    # ─── E3（E2 の Play の中で、開始の操作を 1 回だけ送る。Home から先は game に任せる） ───
    $e3 = [ordered]@{}
    $ready = Wait-Probe $Context $Session 'ReadTitleStart()' { param($j) $j.titleStable -and $j.startButtonFound } $script:stepTimeoutMs
    $e3.ready = $ready
    $e3Offset = Get-LogLength $Session
    # 開始の操作を送る直前の記録器の index（AC-E1 (c) の区間の終わり）と probe の時刻。
    $mark = Get-RecorderMark $Context $Session
    $e3Index = $mark.count
    $e3.logOffset = $e3Offset
    $e3.recorderStart = $e3Index
    $e3.recorderTimeBeforeSend = $mark.time
    if (-not $ready.timedOut) {
        $sent = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'SendTitleStart()')
        $e3.send = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)"; sentUtc=[DateTime]::UtcNow.ToString('o') }
        $e3.scenes = @(foreach ($scene in $script:seasonScenes) { Wait-Probe $Context $Session "ReadScene(`"$scene`")" { param($j) $j.stable } $script:stepTimeoutMs })
        $e3.installed = Wait-Probe $Context $Session 'ReadInstalledUnits()' {
            param($j) ($j.PSObject.Properties.Name -contains 'units') -and @($j.units).Count -gt 0 -and -not (@($j.units) | Where-Object { -not $_.installed }) } $script:stepTimeoutMs
        $e3.records = @(foreach ($scene in $script:recordScenes) { Wait-Probe $Context $Session "ReadScene(`"$scene`")" { param($j) $j.hasRecord } $script:stepTimeoutMs })
    }
    else { $e3.send = [ordered]@{ answered=$false; value=''; reason='Title was not ready for the start operation within the limit; the operation was not sent.' } }
    $e3.recorderEnd = Get-RecorderCount $Context $Session
    Save-Interval $Context $Session 'e3' $e3Offset ([Math]::Max(0, $e3Index))
    [void](Save-Evidence $Context -Name 'e3.json' -Content (ConvertTo-Json -InputObject $e3 -Depth 6))
    $summary.e3 = [ordered]@{ sent=[bool]($e3.send.answered) }

    # ─── E4 ───
    $e4 = [ordered]@{}
    $e4Offset = Get-LogLength $Session
    $e4Index = Get-RecorderCount $Context $Session
    $e4.logOffset = $e4Offset
    $e4.recorderStart = $e4Index
    # 停止の直前に記録器の全区間を読む（AC-E1 (e) の区間。区間の境は e3.recorderStart と e4.recorderStart）。
    [void](Save-Evidence $Context -Name 'e4-before-stop-log-recorder.json' -Content (Read-Probe $Context $Session 'ReadLogRecorder(0)'))
    $exit = Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";'
    $e4.exitSend = [ordered]@{ answered=[bool]$exit.Answered; value="$($exit.Value)"; sentUtc=[DateTime]::UtcNow.ToString('o') }
    $e4.stopped = Wait-Probe $Context $Session 'ReadPlayState()' { param($j) -not $j.isPlaying -and -not $j.isPlayingOrWillChangePlaymode } 600000 45000
    [void](Save-Evidence $Context -Name 'e4-editor-log.txt' -Content (Read-LogText $Session $e4Offset))
    [void](Save-Evidence $Context -Name 'e4-log-recorder.json' -Content (Read-Probe $Context $Session "ReadLogRecorder($([Math]::Max(0, $e4Index)))"))
    # 記録器を外し、全区間の記録を残す（区間の境は各 case の recorderStart・recorderEnd の件数）。
    [void](Save-Evidence $Context -Name 'log-recorder-all.json' -Content (Read-Probe $Context $Session 'StopLogRecorder()'))
    $e4.cacheAfter = Get-FileListing $Settings.Cache
    [void](Save-Evidence $Context -Name 'e4.json' -Content (ConvertTo-Json -InputObject $e4 -Depth 6))
    $summary.e4 = [ordered]@{ stoppedTimedOut=$e4.stopped.timedOut }
    return $summary
}

$runPlay = {
    param($context)
    $settings = Set-RunSettings $context
    $session = Start-ScenarioEditor $context -KillOnTimeout
    $summary = [ordered]@{ case='E2E4' }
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

$scenario = New-Scenario -Name 's44b6' -Checkout 'X'
Add-ScenarioCase $scenario -Name 'E1' -Checkout 'X' -Body $runRelease -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'E2E4' -Checkout 'X' -Body $runPlay -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'Cleanup' -Checkout 'X' -Body $runCleanup -After $writeCaseLine

$checkoutRoots = @{}
if ($Checkout) { $checkoutRoots.X = $Checkout }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Head
if ($result.RunRoot) { Write-Host "[s44b6] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
