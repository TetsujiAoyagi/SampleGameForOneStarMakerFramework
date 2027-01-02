<#
.SYNOPSIS
    S4-4b-8（SampleGame の単位の base に手元の編集と開いた Scene を重ねて遊ぶ）の実機の case E1〜E6 の列を実行する。
.DESCRIPTION
    S4-5b 以降、単位の Play で Title を押すと遷移前に残り全単位を要求し、取得失敗や 120 秒の期限切れで Title に留まる。
    押下後の要求・時刻・到達・失敗は各測定時点の結果として扱う。旧条件を取り直す場合は実測記録の head を使う。
    動作確認と判定 C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s44b8` で、
    検証用の checkout X を 1 つ使い、HANDOFF の §5 の検証経路の順に走らせる（HANDOFF は harvest の後に削除した。git の commit d2d85a9195c190422c82bdcfb4edb6dacfd274fe の docs/handoff/CONTENT_UNIT_OVERLAY_PLAY.md）。

    - Prepare: 固定 patch（UnitOverlayPlayEdits/overlay-script.patch）を LF にした写しを、X の管理する file に置く。
    - E1: batch の Unity で SampleGameUnitReleaseBatch.Run（spring-full）を呼び、run の取得元の root へ単位の revision を出す（patch なし）。
    - E5E6: patch なしの X、E5 の空の cache root、経路 Built + open scenes で Spring_Event_MultiCellProof だけを開いて Play ボタンを押し、
      複製が Stable になるまで（E5）、ExitPlaymode で止めるまで（E6）。
    - E2E4: patch を当てた X、E2 の空の cache root、経路 Built + local edits で OutGameScene だけを開いて Play ボタンを押し、起動の後に
      Title を要求する（E2）。Title の開始の操作で季節に入った後に Result を要求する（E3）。ExitPlaymode で止める（E4）。Editor を閉じた後に、
      E1 の記録の和の sourceFiles の path ごとに今の file の sha256 を求め、記録と違う path の一覧を残す。
      この case だけ、E1 の head の revision と digest を spring-full の pin として置く。経路 Built + local edits は、pin が無ければ
      spring-full の base に共有ビルド all-full を選び、単位に分けた共有ビルドは別名では使えない（35 章「共有ビルドの供給と利用目的」）。
      pin が在れば同名の spring-full になり、E1 の単位の revision が base になる。取得と候補の由来は head でなく pin になる。
    - Cleanup: この run が書いた管理する file を書く前へ戻す。

    patch を写す理由: 作業ツリーの改行は core.autocrlf で CRLF になりうるが、Unity の YAML は eol=lf で取り出されるので、CRLF の
    patch は Title.unity・Result.unity に当たらない（.gitattributes の他の patch の置き場と同じ事情）。写しは ignore される管理する file で、
    基盤が case の始めに当てて終わりに戻す。

    checkout の用意と事前確認、process の起動と終了の確認、Editor の adapter、run の root と外部 root、証拠の置き場は基盤が持つ
    （契約は tools/Harness/README.md の「実機の検証の scenario」）。この file が持つのは、case の列、設定 file、操作の送り方・待ち・
    証拠の退避だけ。game に固有の操作と観測（Scene の要求とその記録、Title の開始、load の記録、Stable、installed の単位、入口の
    record、log の種類）は SampleGame の Editor の probe（SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe）を eval から
    型で 1 行で呼ぶ。製品の型の member を名前の文字列で引かない。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §2.5・§5 のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。省けば UTC の時刻から作る（止まった run を続ける時は同じ値と -Only を渡す）。
.PARAMETER Only
    走らせる case（既定は全て: Prepare、E1、E5E6、E2E4、Cleanup）。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。管理する file を書かないので、E2E4 は patch を当てない。
.PARAMETER Head
    対象の commit（implementation head）。省くと driver のある checkout の HEAD になるので、判定 C では省かない。
.PARAMETER Checkout
    checkout X（登録した検証用の checkout）。省けば基盤が `<主の worktree の親>\osm-v\s44b8-X` を用意する。
#>
[CmdletBinding()]
param(
    [string]$RunId = '',
    [string[]]$Only = @(),
    [switch]$DryRun,
    [string]$UnityExe = '',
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
$patch = 'unity/Assets/SampleGame/Tests/Editor/Build/UnitOverlayPlayEdits/overlay-script.patch'
$patchCopy = 'unity/UserSettings/OSMS44b8OverlayScript.patch'
$resultFile = 'artifacts/bs2b/batch/last-unit-result.json'
$reportsRelative = 'artifacts/bs2b/reports'
$buildHistory = 'unity/Library/BuildHistory'
$gameLog = 'unity/OneStarMakerLocal/Log'
$headRelative = ".origin/$purpose/$target.json"
$batchMethod = 'SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run'
$probe = 'SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe'
$recordKey = 'OSM.PlayEntry.Record.v1'
$saveAssetsResponseKey = 'OSM.PlayEntry.SaveAssetsResponse.v1'
$openSceneE5 = 'Assets/SampleGame/InGame/InGameSession/Seasons/Spring/Events/Spring_Event_MultiCellProof/Spring_Event_MultiCellProof.unity'
$openSceneE2 = 'Assets/SampleGame/OutGame/OutGameScene.unity'
$copiedScene = 'Spring_Event_MultiCellProof'
# 上限（HANDOFF §5 の検証経路）。E1 は単位ごとの build が直列。E2 は上書きの build と取得を含む。E5 は取得を含む。E3 と要求は各 120 秒。
$releaseTimeoutMs = 7200000
$e2TimeoutMs = 900000
$e5TimeoutMs = 600000
$stepTimeoutMs = 120000
$initialCell = 'Spring_Cell_0_4'
$seasonScenes = @('InGameSession', $initialCell)
$startedPattern = '^\[AppInit\] (Editor play snapshot request: scene=OutGameScene stable=true|AfterSceneLoad failed at stage).*$'
$entryPattern = '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|Blocked|StartupFailed)\b.*$'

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

function Save-Json([psobject]$Context, [string]$Name, [object]$Value) { [void](Save-Evidence $Context -Name $Name -Content (ConvertTo-Json -InputObject $Value -Depth 8)) }

function Get-Sha256([string]$Path) { return (Get-FileHash -Algorithm SHA256 -LiteralPath $Path).Hash.ToLowerInvariant() }

function Get-FileListing([string]$Root, [switch]$Hash) {
    # root の下の全 file の相対 path（/ 区切り）と bytes（-Hash なら SHA-256 も）。無ければ exists=false。
    $listing = [ordered]@{ root=$Root; exists=(Test-Path -LiteralPath $Root); files=@() }
    if (-not $listing.exists) { return $listing }
    $full = [IO.Path]::GetFullPath($Root).TrimEnd('\', '/')
    $listing.files = @(Get-ChildItem -LiteralPath $full -File -Recurse -Force | Sort-Object -Property FullName | ForEach-Object {
        $item = [ordered]@{ path=$_.FullName.Substring($full.Length + 1).Replace('\', '/'); bytes=$_.Length }
        if ($Hash) { $item.sha256 = Get-Sha256 $_.FullName }
        $item })
    return $listing
}

function Get-ChildNames([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return @() }
    return @(Get-ChildItem -LiteralPath $Path -Directory -Force | ForEach-Object { $_.Name })
}

function Set-RunSettings([psobject]$Context, [string]$Cache, [switch]$PinRelease) {
    # 取得元の root と cache root は run の外部 root の下（基盤が作る）。cache root は case ごとに別（選んだ base の記録は cache root の
    # key で引くので、前の case の記録に当たらない）。pin の file は PinRelease の時だけ置く。Search の起動時の索引を止める理由は tools/s44b5 と同じ
    # （Play に入った後に走ると UnityEditor.Search の中で例外を出すことがある、製品の経路に関わらない Editor の背景の仕事）。
    $origin = Get-ScenarioDirectory $Context -Purpose 'origin'
    $cacheRoot = Get-ScenarioDirectory $Context -Purpose $Cache
    [void](Set-ScenarioFile $Context -Checkout 'X' -Path $script:originSettings -Content (ConvertTo-Json -InputObject ([ordered]@{ originRoot=$origin; lanBaseUrl='' })))
    [void](Set-ScenarioFile $Context -Checkout 'X' -Path $script:deliverySettings -Content (ConvertTo-Json -InputObject ([ordered]@{ cacheRoot=$cacheRoot; budget=10737418240 })))
    [void](Set-ScenarioFile $Context -Checkout 'X' -Path $script:searchSettings -Content "indexOnEditorStartup = false`n")
    $root = $Context.Roots['X']
    if ($PinRelease) { Set-ReleasePin $Context $origin }
    elseif (-not $Context.DryRun -and (Test-Path -LiteralPath (Join-Path $root $script:pinFile))) { throw "pin の file があります（この case の初期状態は pin なし）: $(Join-Path $root $script:pinFile)" }
    Write-ScenarioRecord $Context ([ordered]@{ step='settings'; case=$Context.Case; originRoot=$origin; cacheRoot=$cacheRoot; pinned=[bool]$PinRelease })
    return [pscustomobject]@{ Origin=$origin; Cache=$cacheRoot }
}

function Set-ReleasePin([psobject]$Context, [string]$Origin) {
    # E1 が出した head の revision と索引の digest を pin にする（管理する file。Cleanup で書く前へ戻す）。
    if ($Context.DryRun) { return }
    $headPath = Join-Path $Origin $script:headRelative
    if (-not (Test-Path -LiteralPath $headPath)) { throw "E1 の head がありません（E1 から走らせ直します）: $headPath" }
    $head = Get-Content -Raw -LiteralPath $headPath | ConvertFrom-Json
    if ("$($head.form)" -cne 'units' -or "$($head.contentSet)" -cne $script:purpose -or "$($head.target)" -cne $script:target) { throw "E1 の head が $($script:purpose) の単位の revision を指していません: $headPath" }
    $pin = ConvertTo-Json -Depth 4 -InputObject ([ordered]@{ version=1; pins=@([ordered]@{ contentSet=$script:purpose; target=$script:target; revision="$($head.revision)"; manifestSha256="$($head.manifestSha256)" }) })
    [void](Set-ScenarioFile $Context -Checkout 'X' -Path $script:pinFile -Content $pin)
    [void](Save-Evidence $Context -Name 'pin.json' -Content $pin)
    Write-ScenarioRecord $Context ([ordered]@{ step='pin'; case=$Context.Case; revision="$($head.revision)"; manifestSha256="$($head.manifestSha256)" })
}

function Save-BuildHistory([psobject]$Context, [string]$Name, [string[]]$Before) {
    # 区間の前後の一覧の差で、区間に作られた build の directory を選び、その file を全て退避する（AC-P3 (d) の layout）。
    # 証拠の名前は 64 文字までなので、directory は番号で呼び、番号と directory の名前の対応を返り値（case の記録）に残す。
    $root = Join-Path $Context.Roots['X'] $script:buildHistory
    $created = @(Get-ChildNames $root | Where-Object { $Before -notcontains $_ } | Sort-Object)
    $saved = @()
    for ($i = 0; $i -lt $created.Count; $i++) {
        $files = @(Get-ChildItem -LiteralPath (Join-Path $root $created[$i]) -File -Force | Sort-Object Name)
        foreach ($file in $files) { [void](Save-Evidence $Context -Name "$Name-bh$i-$($file.Name)" -Path $file.FullName) }
        $saved += [ordered]@{ prefix="$Name-bh$i-"; directory=$created[$i]; files=@($files | ForEach-Object { $_.Name }) }
    }
    return $saved
}

function Save-GameLogs([psobject]$Context, [string]$Name, [DateTime]$SinceUtc) {
    # game の log の file（ZLogger の rolling file。1 行 1 entry の JSON で、Timestamp は UTC、LogLevel に Error・Critical）のうち、
    # case の区間の後に書かれた物を退避する。Editor を閉じた後（flush の後）に呼ぶ。区間の entry の数え方は判定の担当が Timestamp で行う。
    $root = Join-Path $Context.Roots['X'] $script:gameLog
    $saved = @()
    if (Test-Path -LiteralPath $root) {
        foreach ($file in @(Get-ChildItem -LiteralPath $root -File -Force | Where-Object { $_.LastWriteTimeUtc -ge $SinceUtc } | Sort-Object Name)) {
            [void](Save-Evidence $Context -Name "$Name-gamelog-$($file.Name)" -Path $file.FullName)
            $saved += [ordered]@{ name=$file.Name; bytes=$file.Length; lastWriteUtc=$file.LastWriteTimeUtc.ToString('o') }
        }
    }
    return [ordered]@{ root=$root; sinceUtc=$SinceUtc.ToString('o'); files=$saved }
}

# ─── Prepare: patch の LF の写し ───

$runPrepare = {
    param($context)
    $source = Join-Path $context.Roots['X'] $script:patch
    $text = [IO.File]::ReadAllText($source, [Text.UTF8Encoding]::new($false)).Replace("`r`n", "`n")
    $written = Set-ScenarioFile $context -Checkout 'X' -Path $script:patchCopy -Content $text
    $summary = [ordered]@{ case='Prepare'; source=$script:patch; sourceSha256=(Get-Sha256 $source); copy=$script:patchCopy }
    if (-not $context.DryRun) { $summary.copySha256 = Get-Sha256 $written; [void](Save-Evidence $context -Name 'overlay-script.patch' -Path $written) }
    return $summary
}

# ─── E1: 出す（patch なし） ───

$runRelease = {
    param($context)
    $settings = Set-RunSettings $context 'cache-e1'
    $root = $context.Roots['X']
    $historyBefore = Get-ChildNames (Join-Path $root $script:buildHistory)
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
        $reports = Join-Path $root "$($script:reportsRelative)/$revision"
        foreach ($name in 'units.json', 'preflight.json', 'outcome.json') { [void](Save-Evidence $context -Name $name -Path (Join-Path $reports $name)) }
    }
    $summary.buildHistory = Save-BuildHistory $context 'e1' $historyBefore
    Save-Json $context 'e1.json' $summary
    return $summary
}

# ─── Editor の操作と観測 ───

function Get-ProbeCode([string]$Call) { return "return $script:probe.$Call;" }

function Read-Probe([psobject]$Context, [psobject]$Session, [string]$Call) {
    return "$(Read-ScenarioEditor $Context $Session -Code (Get-ProbeCode $Call))"
}

function Send-Probe([psobject]$Context, [psobject]$Session, [string]$Call) {
    # 送る eval は 1 回だけ（基盤は送り直さない）。成否は後の読みで確かめる。
    $sent = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode $Call)
    return [ordered]@{ call=$Call; answered=[bool]$sent.Answered; value="$($sent.Value)"; sentUtc=[DateTime]::UtcNow.ToString('o') }
}

function Wait-Probe([psobject]$Context, [psobject]$Session, [string]$Call, [scriptblock]$Until, [int]$TimeoutMs, [int]$QuietMs = 0) {
    # probe の読みを Until（JSON の object を受ける）が真になるまで繰り返す。期限を切れたら最後に読んだ値と timedOut を返す。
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

function Wait-Request([psobject]$Context, [psobject]$Session, [string]$Identity) {
    return Wait-Probe $Context $Session "ReadRequest(`"$Identity`")" { param($j) $j.requested -and $j.outcome -ne 'Pending' } $script:stepTimeoutMs
}

function Get-LogLength([psobject]$Session) {
    if ($Session.DryRun -or -not (Test-Path -LiteralPath $Session.LogPath)) { return 0L }
    return (Get-Item -LiteralPath $Session.LogPath).Length
}

function Read-LogText([psobject]$Session, [long]$Offset) {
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

function Get-RecorderCount([psobject]$Context, [psobject]$Session) {
    $value = Read-Probe $Context $Session 'ReadLogRecorder(0)'
    try { $json = $value | ConvertFrom-Json } catch { return -1 }
    if ($null -eq $json -or -not ($json.PSObject.Properties.Name -contains 'count')) { return -1 }
    return [int]$json.count
}

function Save-Interval([psobject]$Context, [psobject]$Session, [string]$Name, [long]$Offset, [int]$FromIndex) {
    # 区間の Editor.log の全文と、記録器の区間の記録（種類つき）を退避する。
    [void](Save-Evidence $Context -Name "$Name-editor-log.txt" -Content (Read-LogText $Session $Offset))
    [void](Save-Evidence $Context -Name "$Name-log-recorder.json" -Content (Read-Probe $Context $Session "ReadLogRecorder($([Math]::Max(0, $FromIndex)))"))
}

function Set-EntrySettings([psobject]$Context, [psobject]$Session, [string]$Route, [string]$Scene) {
    # Play の入口の設定（Editor の利用者の設定の値。tools/s44b5 と同じ口）と、開いておく Scene 1 つ（保存しない）。
    # eval の C# に空の文字列の literal（2 つ続く引用符）を書かない。送る経路で引用符 1 つに潰れて compile できなかった（動作確認の 2 回目の run）。
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.EditorUserSettings.SetConfigValue(`"OSM.PlayEntry.RunPurpose`", `"$script:purpose`"); UnityEditor.EditorUserSettings.SetConfigValue(`"OSM.PlayEntry.Route`", `"$Route`"); return `"set`";")
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SceneManagement.EditorSceneManager.OpenScene(`"$Scene`", UnityEditor.SceneManagement.OpenSceneMode.Single); return `"opened`";")
    return [ordered]@{
        entrySettings = "$(Read-ScenarioEditor $Context $Session -Code 'return UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.RunPurpose") + "|" + UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.Route");')"
        openScenes = "$(Read-ScenarioEditor $Context $Session -Code 'var s = new System.Collections.Generic.List<string>(); for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { var x = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); s.Add(x.path + (x.isDirty ? "*" : string.Empty)); } return string.Join("|", s);')"
        probe = Read-Probe $Context $Session 'ReadPlayState()'
    }
}

function Start-PlayInterval([psobject]$Context, [psobject]$Session, [string]$Name, [psobject]$Settings) {
    # Play ボタンの前の観測（空の cache root）、入口の record の消去、記録器の開始、EnterPlaymode。
    $before = [ordered]@{ cache=(Get-FileListing $Settings.Cache); pinPresent=(Test-Path -LiteralPath (Join-Path $Context.Roots['X'] $script:pinFile)) }
    Save-Json $Context "$Name-before.json" $before
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.EraseString(`"$script:recordKey`"); return `"erased`";")
    $recorder = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'StartLogRecorder()')
    $offset = Get-LogLength $Session
    $play = Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";'
    return [ordered]@{ sentUtc=[DateTime]::UtcNow.ToString('o'); logOffset=$offset; recorderStart="$($recorder.Value)"; playSend=[ordered]@{ answered=[bool]$play.Answered; value="$($play.Value)" } }
}

function Stop-PlayInterval([psobject]$Context, [psobject]$Session, [string]$Name, [psobject]$Settings) {
    # ExitPlaymode の区間（E4・E6）と、記録器の全区間の記録の退避。
    $stop = [ordered]@{}
    $offset = Get-LogLength $Session
    $index = Get-RecorderCount $Context $Session
    $stop.logOffset = $offset
    $stop.recorderStart = $index
    $exit = Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";'
    $stop.exitSend = [ordered]@{ answered=[bool]$exit.Answered; value="$($exit.Value)"; sentUtc=[DateTime]::UtcNow.ToString('o') }
    $stop.stopped = Wait-Probe $Context $Session 'ReadPlayState()' { param($j) -not $j.isPlaying -and -not $j.isPlayingOrWillChangePlaymode } 600000 45000
    Save-Interval $Context $Session $Name $offset $index
    [void](Save-Evidence $Context -Name "$Name-log-recorder-all.json" -Content (Read-Probe $Context $Session 'StopLogRecorder()'))
    $stop.cacheAfter = Get-FileListing $Settings.Cache
    Save-Json $Context "$Name.json" $stop
    return [ordered]@{ stoppedTimedOut=$stop.stopped.timedOut }
}

function Invoke-EditorCase([psobject]$Context, [string]$CacheName, [scriptblock]$Steps, [switch]$PinRelease) {
    $settings = Set-RunSettings $Context $CacheName -PinRelease:$PinRelease
    $root = $Context.Roots['X']
    $startedUtc = [DateTime]::UtcNow
    $historyBefore = Get-ChildNames (Join-Path $root $script:buildHistory)
    $session = Start-ScenarioEditor $Context -KillOnTimeout
    $summary = [ordered]@{ case=$Context.Case; startedUtc=$startedUtc.ToString('o') }
    try { $summary.play = & $Steps $session $settings }
    catch { $summary.failure = "$_"; throw }
    finally {
        $exit = Stop-ScenarioEditor $Context $session
        $summary.editorExitCode = $exit.ExitCode
        $summary.editorForced = $exit.Forced
        if (-not $Context.DryRun) {
            $summary.gameLogs = Save-GameLogs $Context ($Context.Case.ToLowerInvariant()) $startedUtc
            $summary.buildHistory = Save-BuildHistory $Context ($Context.Case.ToLowerInvariant()) $historyBefore
        }
        Save-Json $Context 'case.json' $summary
    }
    return $summary
}

# ─── E5・E6: 開いた Scene（patch なし） ───

$runOpenScene = {
    param($context)
    return Invoke-EditorCase $context 'cache-e5' {
        param($session, $settings)
        $summary = [ordered]@{ setup=(Set-EntrySettings $context $session 'BuiltWithOpenScenes' $script:openSceneE5) }
        Save-Json $context 'setup.json' $summary.setup
        if ($context.DryRun) { return $summary }

        $e5 = Start-PlayInterval $context $session 'e5' $settings
        $final = Wait-LogPattern $session $e5.logOffset $script:entryPattern $script:e5TimeoutMs
        $e5.entryLine = "$($final.line)"
        $e5.entryTimedOut = $final.timedOut
        $e5.scene = if ($e5.entryLine -match '\| record: state=EnteredPlay\b') { Wait-Probe $context $session "ReadScene(`"$script:copiedScene`")" { param($j) $j.stable -and $j.hasRecord } $script:e5TimeoutMs 20000 }
            else { [ordered]@{ value=(Read-Probe $context $session "ReadScene(`"$script:copiedScene`")"); timedOut=$true; reason='not entered' } }
        $e5.observedUtc = [DateTime]::UtcNow.ToString('o')
        $e5.installed = Read-Probe $context $session 'ReadInstalledUnits()'
        $e5.entryRecord = Read-Probe $context $session 'ReadEntryRecord()'
        $e5.recorderEnd = Get-RecorderCount $context $session
        Save-Interval $context $session 'e5' $e5.logOffset 0
        Save-Json $context 'e5.json' $e5
        $summary.e5 = [ordered]@{ entryLine=$e5.entryLine; sceneTimedOut=$e5.scene.timedOut }
        $summary.e6 = Stop-PlayInterval $context $session 'e6' $settings
        return $summary
    }
}

# ─── E2〜E4: 手元の編集（patch の写しを当てた X） ───

function Get-SourceFileChanges([psobject]$Context, [string]$Origin) {
    # E1 の記録の和（全ての単位の transport.json の sourceFiles）の path ごとに、検証用の checkout の今の file の sha256 を求め、記録と
    # 違う path の一覧を返す（AC-M1。製品の型を参照しない。同じ path を単位ごとに違う sha256 で記録していれば、どれとも違う時に数える）。
    $headPath = Join-Path $Origin $script:headRelative
    if (-not (Test-Path -LiteralPath $headPath)) { return [ordered]@{ error="head not found: $headPath" } }
    $revision = "$((Get-Content -Raw -LiteralPath $headPath | ConvertFrom-Json).revision)"
    $index = Get-Content -Raw -LiteralPath (Join-Path $Origin "$revision/revision.json") | ConvertFrom-Json
    $recorded = @{}
    foreach ($unit in @($index.units)) {
        $transport = Get-Content -Raw -LiteralPath (Join-Path $Origin "$($unit.identity)/transport.json") | ConvertFrom-Json
        foreach ($file in @($transport.sourceFiles)) {
            if (-not $recorded.ContainsKey("$($file.path)")) { $recorded["$($file.path)"] = [Collections.Generic.List[string]]::new() }
            if (-not $recorded["$($file.path)"].Contains("$($file.sha256)")) { $recorded["$($file.path)"].Add("$($file.sha256)") }
        }
    }
    $unityRoot = Join-Path $Context.Roots['X'] 'unity'
    $changed = @(foreach ($path in ($recorded.Keys | Sort-Object)) {
        $full = Join-Path $unityRoot $path
        $current = if (Test-Path -LiteralPath $full -PathType Leaf) { Get-Sha256 $full } else { 'missing' }
        if (-not $recorded[$path].Contains($current)) { [ordered]@{ path=$path; recorded=@($recorded[$path]); current=$current } }
    })
    return [ordered]@{ revision=$revision; recordedPaths=$recorded.Count; changed=$changed }
}

$runLocalEdits = {
    param($context)
    $summary = Invoke-EditorCase $context 'cache-e2' -PinRelease -Steps {
        param($session, $settings)
        $summary = [ordered]@{ setup=(Set-EntrySettings $context $session 'BuiltWithLocalEdits' $script:openSceneE2) }
        # 未保存の asset の確認に cancel を先置きする（patch は disk の編集で Dirty の asset は無い見込み。確認が出れば Blocked で分かる）。
        [void](Send-ScenarioEditor $context $session -Code "UnityEditor.SessionState.SetString(`"$script:saveAssetsResponseKey`", `"cancel`"); return `"set`";")
        Save-Json $context 'setup.json' $summary.setup
        if ($context.DryRun) { return $summary }

        # ─── E2 ───
        $e2 = Start-PlayInterval $context $session 'e2' $settings
        $final = Wait-LogPattern $session $e2.logOffset $script:entryPattern $script:e2TimeoutMs
        $e2.entryLine = "$($final.line)"
        $e2.entryTimedOut = $final.timedOut
        # 起動が済んだ印（OutGameScene の複製の要求の行）か、起動の失敗の行を、eval を送らずに Editor.log で待つ。入口が Play に
        # 入らなかった（Blocked・StartupFailed・期限切れ）時は待たない。
        $entered = $e2.entryLine -match '\| record: state=EnteredPlay\b'
        $started = if ($entered) { Wait-LogPattern $session $e2.logOffset $script:startedPattern $script:e2TimeoutMs } else { [ordered]@{ line=$null; timedOut=$false; editorExited=$false } }
        $e2.startedLine = "$($started.line)"
        $e2.startedTimedOut = $started.timedOut
        $e2.outGameScene = if ($entered) { Wait-Probe $context $session 'ReadScene("OutGameScene")' { param($j) $j.stable } $script:stepTimeoutMs 20000 } else { [ordered]@{ value=(Read-Probe $context $session 'ReadScene("OutGameScene")'); timedOut=$true; reason='not entered' } }
        $startupDone = $e2.startedLine.StartsWith('[AppInit] Editor play snapshot request:') -and -not $e2.outGameScene.timedOut
        $e2.startupDone = $startupDone
        if ($startupDone) {
            $e2.titleRequest = Send-Probe $context $session 'RequestScene("Title", "OverlayMarker-Title")'
            $e2.titleRead = Wait-Request $context $session 'Title'
            $e2.title = Wait-Probe $context $session 'ReadScene("Title")' { param($j) $j.stable } $script:stepTimeoutMs
        }
        else { $e2.titleRequest = [ordered]@{ sent=$false; reason='The startup was not done within the limit or failed; Title was not requested.' } }
        $e2.observedUtc = [DateTime]::UtcNow.ToString('o')
        $e2.installed = Read-Probe $context $session 'ReadInstalledUnits()'
        $e2.entryRecord = Read-Probe $context $session 'ReadEntryRecord()'
        $e2.recorderEnd = Get-RecorderCount $context $session
        Save-Interval $context $session 'e2' $e2.logOffset 0
        Save-Json $context 'e2.json' $e2
        $summary.e2 = [ordered]@{ entryLine=$e2.entryLine; startupDone=$startupDone }

        # ─── E3（E2 の Play の中で、開始の操作を 1 回だけ送り、季節に入った後に Result を要求する） ───
        if ($startupDone) {
            $e3 = [ordered]@{}
            $e3.ready = Wait-Probe $context $session 'ReadTitleStart()' { param($j) $j.titleStable -and $j.startButtonFound } $script:stepTimeoutMs
            $e3.logOffset = Get-LogLength $session
            $e3.recorderStart = Get-RecorderCount $context $session
            if (-not $e3.ready.timedOut) {
                $e3.send = Send-Probe $context $session 'SendTitleStart()'
                $e3.scenes = @(foreach ($scene in $script:seasonScenes) { Wait-Probe $context $session "ReadScene(`"$scene`")" { param($j) $j.stable } $script:stepTimeoutMs })
                $e3.cell = Read-Probe $context $session "ReadScene(`"$script:initialCell`")"
                # 要求の前に Result が載っていないこと（未 load・未要求）と、送る直前の記録器の件数（後から足す単位の行の前後の境）。
                $e3.recorderBeforeResult = Get-RecorderCount $context $session
                $e3.resultBefore = Read-Probe $context $session 'ReadScene("Result")'
                $e3.resultRequestBefore = Read-Probe $context $session 'ReadRequest("Result")'
                $e3.resultRequest = Send-Probe $context $session 'RequestScene("Result", "OverlayMarker-Result")'
                $e3.resultRead = Wait-Request $context $session 'Result'
                $e3.resultScene = Read-Probe $context $session 'ReadScene("Result")'
            }
            else { $e3.send = [ordered]@{ answered=$false; reason='Title was not ready for the start operation within the limit; the operation was not sent.' } }
            $e3.recorderEnd = Get-RecorderCount $context $session
            Save-Interval $context $session 'e3' $e3.logOffset $e3.recorderStart
            Save-Json $context 'e3.json' $e3
            $summary.e3 = [ordered]@{ sent=[bool]($e3.send.answered) }
        }

        $summary.e4 = Stop-PlayInterval $context $session 'e4' $settings
        $record = $null
        try { $record = $e2.entryRecord | ConvertFrom-Json } catch { $record = $null }
        $summary.overlayContentPath = if ($null -ne $record -and $record.PSObject.Properties.Name -contains 'policy') { "$($record.policy.overlay.contentPath)" } else { '' }
        return $summary
    }
    if ($context.DryRun) { return $summary }
    # Editor を閉じた後（patch はまだ当たっている）: 記録と違う path の一覧と、上書きの出力の file。
    $origin = Get-ScenarioDirectory $context -Purpose 'origin'
    Save-Json $context 'source-file-changes.json' (Get-SourceFileChanges $context $origin)
    $contentPath = "$($summary.play.overlayContentPath)"
    if ($contentPath) {
        $full = if ([IO.Path]::IsPathRooted($contentPath)) { $contentPath } else { Join-Path $context.Roots['X'] $contentPath }
        $directory = if (Test-Path -LiteralPath $full -PathType Leaf) { Split-Path -Parent $full } else { $full }
        Save-Json $context 'overlay-output-listing.json' (Get-FileListing $directory -Hash)
        # 証拠の名前は 64 文字までなので番号で呼ぶ（file の相対 path は上の一覧にある。番号は一覧の .json の順）。
        $jsonFiles = @(Get-ChildItem -LiteralPath $directory -File -Recurse -Force -ErrorAction SilentlyContinue | Where-Object { $_.Extension -eq '.json' } | Sort-Object FullName)
        for ($i = 0; $i -lt $jsonFiles.Count; $i++) {
            [void](Save-Evidence $context -Name "overlay-output-$i.json" -Path $jsonFiles[$i].FullName)
        }
        Save-Json $context 'overlay-output-json-index.json' @($jsonFiles | ForEach-Object { $_.FullName })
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

# -DryRun では Prepare が管理する file を書かないので、E2E4 は patch を当てない。
$localEditsPatches = @()
if (!$DryRun) { $localEditsPatches = @($patchCopy) }
$scenario = New-Scenario -Name 's44b8' -Checkout 'X' -UnityExe $UnityExe
Add-ScenarioCase $scenario -Name 'Prepare' -Checkout 'X' -Body $runPrepare -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'E1' -Checkout 'X' -Body $runRelease -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'E5E6' -Checkout 'X' -Body $runOpenScene -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'E2E4' -Checkout 'X' -Patches $localEditsPatches -Body $runLocalEdits -After $writeCaseLine
Add-ScenarioCase $scenario -Name 'Cleanup' -Checkout 'X' -Body $runCleanup -After $writeCaseLine

$checkoutRoots = @{}
if ($Checkout) { $checkoutRoots.X = $Checkout }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Head
if ($result.RunRoot) { Write-Host "[s44b8] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
