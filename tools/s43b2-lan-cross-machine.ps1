<#
.SYNOPSIS
    S4-3b-2（別の PC からの LAN の取得）の 2 台の検証の case の列を実行する。
.DESCRIPTION
    S4-5b 以降、単位の Play で Title を押すと遷移前に残り全単位を要求し、取得失敗や 120 秒の期限切れで Title に留まる。
    押下後の要求・時刻・到達・失敗は各測定時点の結果として扱う。旧条件を取り直す場合は実測記録の head を使う。
    動作確認と判定 C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上で、2 台の PC がそれぞれ 1 回ずつ呼ぶ。
    HANDOFF は harvest の後に削除した（git の commit 6d0b97ca096c9caaf4337e7a1a047c29591f2cdb の docs/handoff/LAN_CROSS_MACHINE_ORIGIN.md の
    §5.3 の検証経路）。2 台の間の調整は HTTP の口だけで行い（D-3）、
    driver は別の PC の process を起こさない。

    -Side Serve（配る PC、X）: scenario `s43b2x`、checkout X。
      - PublishWhole: batch の Unity で whole の revision（版 1 の head）を publish し、head と revision を run の外部 root の whole へ写す。
      - PublishUnits: batch の Unity で単位に分けた revision（版 2 の head）を run の外部 root の units へ出す（D-9: root を分ける）。
      - Serve: 模擬の server（tools/s43b-lan-server.ps1）を LAN の address と固定の port で起こし、URL の接頭辞 /<case>/ ごとに
        root と fault の program を置く。python -m http.server を whole と units に 1 つずつ起こす（AC6 の第三者の server）。
        ready の内容を模擬の server の state に置き（/.scenario/<RunId>/ready が返す）、Y が stop の口を叩くか上限まで待つ。
        終わったら server の記録と、Y が PUT した証拠の package を照合して（D-11）証拠に入れる。
      - Cleanup: X の管理する file を戻し、run の外部 root を消す。
    -Side Fetch（取得する PC、Y）: scenario `s43b2y`、checkout Y。Unity の解決先は -UnityRoot・-UnityExe（D-14）。
      Prepare → W1 → W1m → L1 → O1 → U1 → U1m → U2 → T1 → T1u → T1p → T2 → F1F4 → Send → Cleanup。
      各 case は新しい cache root を使い、OSMContentOrigin.json には lanBaseUrl だけを書く（L1 だけは originRoot だけ）。
      F1〜F4 は捨てた操作の数（D-13）を同じ managed domain で読むため、1 つの Editor の 1 つの case（F1F4）で続けて行う。
      Send は自分の run の証拠を zip にして X の証拠の PUT の口へ送る（-Only の時も走る）。stop の口は -Stop の時だけ叩く。

    O3（M2）の case は置かない。上書きの逆引きは編集を閉包に含む selected の root を全て上書きに入れるので、
    「上書きに入らない root が、固定 patch で変えた asset を参照する」形を製品の口で作れない（HANDOFF §6 の M2）。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §2.3 のとおりに行う。期待は X の publish の結果 file から
    導き（D-10）、ready の値は driver の案内にだけ使う。exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER Side
    Serve（X）か Fetch（Y）。
.PARAMETER RunId
    run の id。2 台で同じ値を使う（ready・stop・証拠の口の照合に使う。英数字と - だけ）。
.PARAMETER Only
    走らせる case。Fetch では Send を自動で足す。
.PARAMETER DryRun
    Unity・server・network を使わない。checkout が既に用意されている時だけ使える。
.PARAMETER Commit
    対象の commit（implementation head）。判定 C では省かない（D-8）。
.PARAMETER Checkout
    その PC の検証用の checkout。省けば基盤が用意する。
.PARAMETER BindAddress
    Serve: 模擬の server と python の server が待ち受ける X の LAN の address（tracked の文書に値を書かない。D-12）。
.PARAMETER Port
    模擬の server の port（既定 8081。D-12）。
.PARAMETER WholePythonPort
    whole を配る python の server の port（既定 8082）。
.PARAMETER UnitsPythonPort
    units を配る python の server の port（既定 8083）。
.PARAMETER ServeHours
    Serve: stop を待つ上限（時間。既定 3）。
.PARAMETER SlowBytesPerSecond
    Serve: U2 の遅い転送の速さ（起動の組の外の単位の content の file の送りの上限）。U2 の故障の主は遅い転送ではなく、
    先読みが最初に取る単位の content の file を 1 回だけ 503 で返す規則（Get-ServePlan）。遅い転送は要求の組の取得を長くするだけ。
.PARAMETER ServeHost
    Fetch: X の address（URL はこの値と port と接頭辞から組み立て、X が申告する address を使わない）。
.PARAMETER UnityRoot
    Fetch: Unity の置き場（その下の <版>/Editor の実行 file を使う）。
.PARAMETER UnityExe
    Fetch: Unity の実行 file（UnityRoot より優先）。
.PARAMETER Stop
    Fetch: Send の後に X の stop の口を叩く（-Only の時は叩かない）。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Serve', 'Fetch')][string]$Side,
    [Parameter(Mandatory)][string]$RunId,
    [string[]]$Only = @(),
    [switch]$DryRun,
    [string]$Commit = '',
    [string]$Checkout = '',
    [string]$BindAddress = '',
    [int]$Port = 8081,
    [int]$WholePythonPort = 8082,
    [int]$UnitsPythonPort = 8083,
    [int]$ServeHours = 3,
    [long]$SlowBytesPerSecond = 32768,
    [string]$ServeHost = '',
    [string]$UnityRoot = '',
    [string]$UnityExe = '',
    [switch]$Stop
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

if ($RunId -notmatch '^[A-Za-z0-9-]+$') { throw "RunId は英数字と - だけ（模擬の server の口の照合に使う）: $RunId" }
if ($Side -ceq 'Serve' -and -not $DryRun -and -not $BindAddress) { throw '-Side Serve には -BindAddress が要る' }
if ($Side -ceq 'Fetch' -and -not $DryRun -and -not $ServeHost) { throw '-Side Fetch には -ServeHost が要る' }

$purpose = 'spring-full'
$target = 'StandaloneWindows64-Player'
$deliverySettings = 'unity/UserSettings/OSMContentDelivery.json'
$originSettings = 'unity/UserSettings/OSMContentOrigin.json'
$selectionRecord = 'unity/UserSettings/OSMContentBaseSelection.json'
$searchSettings = 'unity/UserSettings/Search.settings'
$defaultRootRelative = 'artifacts/bs2b/transport'
$wholeResultFile = 'artifacts/bs2b/batch/last-result.json'
$unitResultFile = 'artifacts/bs2b/batch/last-unit-result.json'
$headRelative = ".origin/$purpose/$target.json"
$wholeBatch = 'SampleGame.DependOnAll.Editor.Build.SampleGameContentBatch.BuildAndPublish'
$unitBatch = 'SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run'
$acquireType = 'typeof(OneStarMaker.Editor.Play.PlayEntry).Assembly.GetType("OneStarMaker.Editor.Play.ContentAcquireLauncher", true)'
$acquireFlags = '(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)'
$acquire = @{
    Start = "$acquireType.GetMethod(`"Start`", $acquireFlags, null, System.Type.EmptyTypes, null).Invoke(null, null)"
    Cancel = "$acquireType.GetMethod(`"Cancel`", $acquireFlags, null, System.Type.EmptyTypes, null).Invoke(null, null)"
    IsRunning = "((bool)$acquireType.GetProperty(`"IsRunning`", $acquireFlags).GetValue(null))"
    LastOperation = "$acquireType.GetProperty(`"LastOperation`", $acquireFlags).GetValue(null)"
    LastResultJson = "((string)$acquireType.GetProperty(`"LastResultJson`", $acquireFlags).GetValue(null))"
    ProgressJson = "((string)$acquireType.GetProperty(`"ProgressJson`", $acquireFlags).GetValue(null))"
}
$probe = 'SampleGame.DependOnAll.Editor.Verification.SampleGameUnitPlayProbe'
$recordKey = 'OSM.PlayEntry.Record.v1'
$saveAssetsResponseKey = 'OSM.PlayEntry.SaveAssetsResponse.v1'
$overlayPatch = 'unity/Assets/SampleGame/Tests/Editor/Build/PlayerOverlayEdits/ac01-title.patch'
$overlayOpenScene = 'Assets/SampleGame/OutGame/OutGameScene.unity'
$playerReady = 'Player ready at Cell stream spawn'
$prefetchPattern = '^\[ContentUnits\] supply .*\bkind=Prefetch\b'
$seasonScenes = @('InGameSession', 'Spring_Cell_0_4')
# 止める・切る位置（bytes）。対象の content の file は、これより大きい物を whole の transport.json から選ぶ。
$stallBytes = 65536
$titleTimeoutMs = 600000
$stepTimeoutMs = 120000
$prefetchTimeoutMs = 180000
# U2 の季節に入る待ち（先読みが止まった後、遅い転送の下で要求の組が単位を取るので長く取る）。
$slowSeasonTimeoutMs = 1800000
# U2 のプレイの接頭辞（1 回目と、要求の組が失敗した時のプレイし直し）。Get-ServePlan の site と揃える。
$u2PlayPrefixes = @('U2', 'U2r2', 'U2r3')

# ─── 証拠 ───

function Save-Evidence([psobject]$Context, [string]$Name, [AllowNull()] [object]$Content = $null, [string]$Path = '') {
    if ($Context.DryRun) { return $null }
    if ($Path) {
        if (-not (Test-Path -LiteralPath $Path)) { return Save-ScenarioArtifact $Context -Name "$Name.missing.txt" -Content "not found: $Path" }
        return Save-ScenarioArtifact $Context -Name $Name -Path $Path
    }
    return Save-ScenarioArtifact $Context -Name $Name -Content $Content
}

function Save-Json([psobject]$Context, [string]$Name, [object]$Value) { [void](Save-Evidence $Context -Name $Name -Content (ConvertTo-Json -InputObject $Value -Depth 8)) }

function Save-SharedRead([psobject]$Context, [string]$Name, [string]$Path) {
    # 書き手（server・Unity）がまだ書いている file を、読み・書きの共有を許して読んで写す（基盤の写しは書きを拒んで開く）。
    if ($Context.DryRun -or -not (Test-Path -LiteralPath $Path)) { return }
    $file = [IO.FileStream]::new($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try { $copy = [IO.MemoryStream]::new(); $file.CopyTo($copy) } finally { $file.Dispose() }
    [void](Save-Evidence $Context -Name $Name -Content $copy.ToArray())
}

function Get-Sha256([string]$Path) { return (Get-FileHash -Algorithm SHA256 -LiteralPath $Path).Hash.ToLowerInvariant() }

function Get-FileListing([string]$Root, [switch]$WithHash) {
    $listing = [ordered]@{ root=$Root; exists=(Test-Path -LiteralPath $Root); files=@() }
    if (-not $listing.exists) { return $listing }
    $full = [IO.Path]::GetFullPath($Root).TrimEnd('\', '/')
    $listing.files = @(Get-ChildItem -LiteralPath $full -File -Recurse -Force | Sort-Object -Property FullName | ForEach-Object {
        $entry = [ordered]@{ path=$_.FullName.Substring($full.Length + 1).Replace('\', '/'); bytes=$_.Length }
        if ($WithHash) { $entry.sha256 = Get-Sha256 $_.FullName }
        $entry })
    return $listing
}

function Read-Json([string]$Path) { return Get-Content -Raw -LiteralPath $Path | ConvertFrom-Json }

# ═══════════════════════ Serve（X） ═══════════════════════

function Get-WholeRoot([psobject]$Context) { return Get-ScenarioDirectory $Context -Purpose 'whole' -PathOnly }
function Get-UnitsRoot([psobject]$Context) { return Get-ScenarioDirectory $Context -Purpose 'units' -PathOnly }

$publishWhole = {
    param($context)
    $x = $context.Roots['X']
    $batch = Invoke-ScenarioBatch $context -Method $script:wholeBatch -Arguments '-osmPurpose', $script:purpose -TimeoutMs 5400000 -KillOnTimeout
    $summary = [ordered]@{ case=$context.Case; status=$batch.Status; exitCode=$batch.ExitCode; forced=$batch.Forced; logPath=$batch.LogPath }
    if ($context.DryRun) { return $summary }
    $resultPath = Join-Path $x $script:wholeResultFile
    [void](Save-Evidence $context -Name 'whole-last-result.json' -Path $resultPath)
    $result = Read-Json $resultPath
    $source = Join-Path $x $script:defaultRootRelative
    $revision = Split-Path -Leaf "$($result.publishPath)"
    # head と revision を run の外部 root へ写す（X の既定の root のまま配ると、後の publish が head を変えうる）。
    $whole = Get-ScenarioDirectory $context -Purpose 'whole'
    Copy-Item -LiteralPath (Join-Path $source $revision) -Destination (Join-Path $whole $revision) -Recurse
    Copy-Item -LiteralPath (Join-Path $source '.origin') -Destination (Join-Path $whole '.origin') -Recurse
    [void](Save-Evidence $context -Name 'whole-head.json' -Path (Join-Path $whole $script:headRelative))
    [void](Save-Evidence $context -Name 'whole-transport.json' -Path (Join-Path $whole "$revision/transport.json"))
    $summary.revision = $revision
    $summary.transportSha256 = Get-Sha256 (Join-Path $whole "$revision/transport.json")
    $summary.root = $whole
    Save-Json $context 'publish-whole.json' $summary
    return $summary
}

$publishUnits = {
    param($context)
    $x = $context.Roots['X']
    $units = Get-ScenarioDirectory $context -Purpose 'units'
    [void](Set-ScenarioFile $context -Checkout 'X' -Path $script:originSettings -Content (ConvertTo-Json -InputObject ([ordered]@{ originRoot=$units; lanBaseUrl='' })))
    $batch = Invoke-ScenarioBatch $context -Method $script:unitBatch -Arguments '-osmPurpose', $script:purpose -TimeoutMs 7200000 -KillOnTimeout
    $summary = [ordered]@{ case=$context.Case; status=$batch.Status; exitCode=$batch.ExitCode; forced=$batch.Forced; logPath=$batch.LogPath; root=$units }
    if ($context.DryRun) { return $summary }
    [void](Save-Evidence $context -Name 'units-last-unit-result.json' -Path (Join-Path $x $script:unitResultFile))
    $headPath = Join-Path $units $script:headRelative
    [void](Save-Evidence $context -Name 'units-head.json' -Path $headPath)
    $head = Read-Json $headPath
    $revision = "$($head.revision)"
    $indexPath = Join-Path $units "$revision/revision.json"
    [void](Save-Evidence $context -Name 'units-revision.json' -Path $indexPath)
    $index = Read-Json $indexPath
    $summary.revision = $revision
    $summary.indexSha256 = Get-Sha256 $indexPath
    $summary.bootstrapUnit = "$($index.bootstrapUnit)"
    $summary.units = @($index.units | ForEach-Object {
        $record = Join-Path $units "$($_.identity)/transport.json"
        [void](Save-Evidence $context -Name "unit-$($_.name)-transport.json" -Path $record)
        [ordered]@{ name="$($_.name)"; parent="$($_.parent)"; identity="$($_.identity)"; recordSha256=(Get-Sha256 $record) } })
    Save-Json $context 'publish-units.json' $summary
    return $summary
}

function Get-ServePlan([psobject]$Context) {
    # 2 つの publish の root から、case ごとの接頭辞・root・program と、ready の内容を作る。
    $whole = Get-WholeRoot $Context
    $units = Get-UnitsRoot $Context
    $wholeHead = Read-Json (Join-Path $whole $script:headRelative)
    # head の path は root からの revision の directory の名前（区切りを含まない）。
    $wholeRevision = "$($wholeHead.revision)"
    if (-not $wholeRevision -or -not (Test-Path -LiteralPath (Join-Path $whole "$wholeRevision/transport.json"))) {
        $wholeRevision = @(Get-ChildItem -LiteralPath $whole -Directory | Where-Object { $_.Name -cne '.origin' })[0].Name
    }
    $manifest = Read-Json (Join-Path $whole "$wholeRevision/transport.json")
    $files = @($manifest.files)
    $large = @($files | Where-Object { [long]$_.size -gt $script:stallBytes })
    if ($large.Count -lt 2) { throw "whole の transport.json に $($script:stallBytes) bytes より大きい content の file が 2 個ありません（fixture の不成立）" }
    $unitHead = Read-Json (Join-Path $units $script:headRelative)
    $unitRevision = "$($unitHead.revision)"
    $index = Read-Json (Join-Path $units "$unitRevision/revision.json")
    $bootstrap = [Collections.Generic.List[string]]::new()
    # 起動の組は bootstrap の単位とその祖先（親の鎖）。
    $byName = @{}; foreach ($u in @($index.units)) { $byName["$($u.name)"] = $u }
    $cursor = "$($index.bootstrapUnit)"
    while ($cursor) { $bootstrap.Add($cursor); $cursor = "$($byName[$cursor].parent)" }
    $others = @(@($index.units) | Where-Object { $bootstrap -cnotcontains "$($_.name)" })
    if ($others.Count -eq 0) { throw '単位の索引に起動の組の外の単位がありません（fixture の不成立）' }
    $firstContent = {
        param($identity)
        $record = Read-Json (Join-Path $units "$identity/transport.json")
        $file = @($record.files | Sort-Object { [long]$_.size } -Descending)[0]
        return [pscustomobject]@{ Path="$identity/content/$($file.path)"; Size=[long]$file.size }
    }
    $bootFile = & $firstContent "$($byName["$($index.bootstrapUnit)"].identity)"
    $prefetchFile = & $firstContent "$($others[0].identity)"
    $choices = [ordered]@{
        flip=[ordered]@{ path="$wholeRevision/content/$($files[0].path)"; at=[long]([long]$files[0].size / 2) }
        cut=[ordered]@{ path="$wholeRevision/content/$($large[1].path)"; at=$script:stallBytes }
        stall=[ordered]@{ path="$wholeRevision/content/$($large[0].path)"; at=$script:stallBytes }
        bootstrapFlip=[ordered]@{ unit="$($index.bootstrapUnit)"; path=$bootFile.Path; at=[long]($bootFile.Size / 2) }
        prefetchFlip=[ordered]@{ unit="$($others[0].name)"; path=$prefetchFile.Path; at=[long]($prefetchFile.Size / 2) }
        slow=[ordered]@{ bytesPerSecond=$script:SlowBytesPerSecond; units=@($others | ForEach-Object { "$($_.name)" }) }
        prefetchFailOnce=[ordered]@{ unit="$($others[0].name)"; path=$prefetchFile.Path; status=503; times=1 }
    }
    # U2（AC5d）: 先読みの仕事は索引の順に 1 単位ずつ走り、要求は走っている先読みに合流せずその終わりを待つ。先読みが単位を
    # 取り終えると、後の要求は install 済みで終わり、要求の組が LAN から取る形が速さに依らず起きない（発見 C の DC-1）。
    # そこで先読みが最初に取る単位の content の file を最初の 1 回だけ 503 で返して先読みの仕事を失敗させる（製品は先読みの失敗の後に
    # 以後の先読みを始めない）。続く要求の組は同じ file を取り直して成功し、残りの単位も要求の組が取る。規則は順に当てるので、
    # 1 回を使い切った後は遅い転送の規則に落ちる。
    $failOnce = @{ path=$choices.prefetchFailOnce.path; status=$choices.prefetchFailOnce.status; times=$choices.prefetchFailOnce.times }
    $slowRules = @(@($failOnce) + @($others | ForEach-Object { @{ path="$($_.identity)/content/"; bytesPerSecond=$script:SlowBytesPerSecond } }))
    $sites = @(
        @{ prefix='W1m'; root=$whole; rules=@() }
        @{ prefix='L1'; root=$whole; rules=@() }
        @{ prefix='O1'; root=$whole; rules=@() }
        @{ prefix='U1m'; root=$units; rules=@() }
        @{ prefix='U2'; root=$units; rules=$slowRules }
        # U2 のプレイし直し（Invoke-U2Plays）の接頭辞。times の数は接頭辞ごとなので、プレイごとに 1 回だけの 503 が新しく効く。
        @{ prefix='U2r2'; root=$units; rules=$slowRules }
        @{ prefix='U2r3'; root=$units; rules=$slowRules }
        @{ prefix='T1'; root=$whole; rules=@(@{ path=$choices.flip.path; flipByteAt=$choices.flip.at }) }
        @{ prefix='T1u'; root=$units; rules=@(@{ path=$choices.bootstrapFlip.path; flipByteAt=$choices.bootstrapFlip.at }) }
        @{ prefix='T1p'; root=$units; rules=@(@{ path=$choices.prefetchFlip.path; flipByteAt=$choices.prefetchFlip.at }) }
        @{ prefix='T2'; root=$whole; rules=@(@{ path=$choices.cut.path; closeAfterBytes=$choices.cut.at }) }
        @{ prefix='F1'; root=$whole; rules=@(@{ path='.origin/'; stallBeforeHeaders=$true }) }
        @{ prefix='F2'; root=$whole; rules=@(@{ path=$choices.stall.path; stallAfterBytes=$choices.stall.at }) }
        @{ prefix='F3'; root=$whole; rules=@(@{ path=$choices.stall.path; stallAfterBytes=$choices.stall.at }) }
        @{ prefix='F4'; root=$whole; rules=@(@{ path='.origin/'; stallBeforeHeaders=$true }) }
    )
    $x = $Context.Roots['X']
    $lock = Join-Path $x 'unity/Packages/packages-lock.json'
    $ready = [ordered]@{
        runId=$Context.RunId; commit="$($Context.State.Commit)"
        unityProjectVersion=(Get-Content -Raw -LiteralPath (Join-Path $x 'unity/ProjectSettings/ProjectVersion.txt'))
        packagesManifest=(Get-Content -Raw -LiteralPath (Join-Path $x 'unity/Packages/manifest.json'))
        packagesLockSha256=$(if (Test-Path -LiteralPath $lock) { Get-Sha256 $lock } else { '' })
        ports=[ordered]@{ mock=$script:Port; pythonWhole=$script:WholePythonPort; pythonUnits=$script:UnitsPythonPort }
        prefixes=@($sites | ForEach-Object { [ordered]@{ prefix=$_.prefix; root=$(if ($_.root -ceq $whole) { 'whole' } else { 'units' }); rules=$_.rules } })
        whole=[ordered]@{ revision=$wholeRevision; transportSha256=(Get-Sha256 (Join-Path $whole "$wholeRevision/transport.json")); headPath=$script:headRelative
            files=@($files | ForEach-Object { [ordered]@{ path="$($_.path)"; size=[long]$_.size } }) }
        units=[ordered]@{ revision=$unitRevision; indexSha256=(Get-Sha256 (Join-Path $units "$unitRevision/revision.json")); bootstrap=@($bootstrap)
            units=@($index.units | ForEach-Object { [ordered]@{ name="$($_.name)"; identity="$($_.identity)" } }) }
        choices=$choices
    }
    return [pscustomobject]@{ Sites=$sites; Ready=$ready }
}

function Wait-Url([string]$Url, [int]$TimeoutSeconds) {
    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while ($true) {
        try { $r = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 10; return [ordered]@{ url=$Url; status=[int]$r.StatusCode; utc=[DateTime]::UtcNow.ToString('o') } }
        catch { if ([DateTime]::UtcNow -ge $deadline) { return [ordered]@{ url=$Url; status=0; error="$_"; utc=[DateTime]::UtcNow.ToString('o') } } }
        Start-Sleep -Seconds 1
    }
}

function Confirm-EvidencePackages([psobject]$Context, [string]$State) {
    # Y が PUT した package を、受けた bytes の SHA-256・Y が header で申告した値・Y の driver の記録の写し（<名前>-package.json）の
    # 3 つで照合する。一致した package だけを証拠に入れ、照合の表は全て残す（D-11）。
    $directory = Join-Path $State 'evidence'
    $rows = [Collections.Generic.List[object]]::new()
    if (Test-Path -LiteralPath $directory) {
        foreach ($zip in @(Get-ChildItem -LiteralPath $directory -File -Filter '*.zip')) {
            $receiptPath = "$($zip.FullName).receipt.json"
            $recordPath = Join-Path $directory ($zip.BaseName + '-package.json')
            $row = [ordered]@{ name=$zip.Name; bytes=$zip.Length; sha256=(Get-Sha256 $zip.FullName); receipt=$null; record=$null; matched=$false; reason='' }
            if (Test-Path -LiteralPath $receiptPath) { $row.receipt = Read-Json $receiptPath; [void](Save-Evidence $Context -Name "y-$($zip.Name).receipt.json" -Path $receiptPath) }
            if (Test-Path -LiteralPath $recordPath) { $row.record = Read-Json $recordPath; [void](Save-Evidence $Context -Name "y-$($zip.BaseName)-package.json" -Path $recordPath) }
            if ($null -eq $row.receipt) { $row.reason = 'receipt missing' }
            elseif ($null -eq $row.record) { $row.reason = 'Y record copy missing' }
            elseif ("$($row.receipt.receivedSha256)" -cne $row.sha256) { $row.reason = 'file differs from receipt' }
            elseif ("$($row.receipt.declaredSha256)" -cne $row.sha256) { $row.reason = 'declared header differs' }
            elseif ("$($row.record.sha256)" -cne $row.sha256 -or [long]$row.record.bytes -ne $row.bytes) { $row.reason = 'Y record differs' }
            else { $row.matched = $true; [void](Save-Evidence $Context -Name "y-$($zip.Name)" -Path $zip.FullName) }
            $rows.Add($row)
        }
    }
    Save-Json $Context 'evidence-packages.json' @($rows)
    return @($rows)
}

$serve = {
    param($context)
    $summary = [ordered]@{ case=$context.Case }
    if ($context.DryRun) { return $summary }
    $plan = Get-ServePlan $context
    $serveDir = Get-ScenarioDirectory $context -Purpose 'serve'
    $state = Get-ScenarioDirectory $context -Purpose 'mock-state'
    $sitesFile = Join-Path $serveDir 'sites.json'
    [IO.File]::WriteAllText($sitesFile, (ConvertTo-Json -InputObject @{ sites=@($plan.Sites) } -Depth 8), [Text.UTF8Encoding]::new($false))
    [void](Save-Evidence $context -Name 'sites.json' -Path $sitesFile)
    $server = Join-Path $context.CheckoutRoot 'tools/s43b-lan-server.ps1'
    $lifetime = $script:ServeHours * 3600
    $mock = Start-ScenarioHelper $context -Executable 'pwsh' -Arguments '-NoProfile', '-File', $server, '-SitesFile', $sitesFile, '-StateDirectory', $state,
        '-BindAddress', $script:BindAddress, '-Port', "$($script:Port)", '-RunId', $context.RunId, '-MaxLifetimeSeconds', "$lifetime" `
        -ReadyFile (Join-Path $state 'ready.json') -ReadyTimeoutMs 60000 -TimeoutMs 120000 -KillOnTimeout
    if ($null -eq $mock -or $null -eq $mock.Ready) { throw '模擬の server が ready になりませんでした' }
    $summary.mock = [ordered]@{ pid=$mock.Pid; ready="$($mock.Ready)" }
    # python の server は短い上限で起こし、case の終わりに基盤が止める（基盤の記録の forced は判定 C で失敗に読まない。D-3）。
    $summary.python = @()
    foreach ($entry in @(@{ name='whole'; port=$script:WholePythonPort; root=(Get-WholeRoot $context) }, @{ name='units'; port=$script:UnitsPythonPort; root=(Get-UnitsRoot $context) })) {
        $helper = Start-ScenarioHelper $context -Executable 'python' -Arguments '-m', 'http.server', "$($entry.port)", '--bind', $script:BindAddress, '--directory', $entry.root -TimeoutMs 5000 -KillOnTimeout
        $probe_ = Wait-Url "http://$($script:BindAddress):$($entry.port)/$($script:headRelative)" 60
        $summary.python += [ordered]@{ name=$entry.name; pid=$helper.Pid; port=$entry.port; root=$entry.root; probe=$probe_ }
    }
    $readyPath = Join-Path $state 'scenario-ready.json'
    [IO.File]::WriteAllText("$readyPath.tmp", (ConvertTo-Json -InputObject $plan.Ready -Depth 8), [Text.UTF8Encoding]::new($false))
    Move-Item -LiteralPath "$readyPath.tmp" -Destination $readyPath -Force
    [void](Save-Evidence $context -Name 'scenario-ready.json' -Path $readyPath)
    $summary.readyUtc = [DateTime]::UtcNow.ToString('o')
    Write-ScenarioRecord $context ([ordered]@{ step='serving'; mockPort=$script:Port; readyUtc=$summary.readyUtc })
    Save-Json $context 'serve-start.json' $summary
    [Console]::Out.WriteLine("[s43b2x] serving RunId $($context.RunId) on $($script:BindAddress):$($script:Port); waiting for stop")

    # Y が stop の口を叩く（模擬の server が stop の file を置く）か、上限まで待つ。
    $deadline = [DateTime]::UtcNow.AddSeconds($lifetime)
    $stopFile = Join-Path $state 'stop'
    while (-not (Test-Path -LiteralPath $stopFile) -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Seconds 5 }
    $summary.stopped = [ordered]@{ byStop=(Test-Path -LiteralPath $stopFile); utc=[DateTime]::UtcNow.ToString('o') }
    # 模擬の server が止めた応答の記録を書き終えてから写す（stop の後 30 秒以内に閉じる）。
    $exitDeadline = [DateTime]::UtcNow.AddSeconds(60)
    while ((Get-CimInstance Win32_Process -Filter "ProcessId=$($mock.Pid)") -and [DateTime]::UtcNow -lt $exitDeadline) { Start-Sleep -Seconds 1 }
    Save-SharedRead $context 'mock-requests.jsonl' (Join-Path $state 'requests.jsonl')
    $summary.packages = Confirm-EvidencePackages $context $state
    Save-Json $context 'serve-end.json' $summary
    return $summary
}

$serveCleanup = {
    param($context)
    [void](Reset-ScenarioFiles $context -Checkout 'X')
    [void](Remove-ScenarioDirectories $context)
    return @{ cleaned=$true }
}

# ═══════════════════════ Fetch（Y） ═══════════════════════

$script:readyCache = $null

function Get-MockUrl([string]$Prefix) { return "http://$($script:ServeHost):$($script:Port)/$Prefix/" }

function Get-Ready([psobject]$Context) {
    # X の ready の口を待つ。値は案内にだけ使い、各 case の証拠に写す（AC0）。期待の導出には使わない（D-10）。
    if ($Context.DryRun) { return [pscustomobject]@{ commit=''; whole=[pscustomobject]@{ revision=''; files=@(); headPath=$script:headRelative }; packagesManifest=''; packagesLockSha256='' } }
    if ($null -ne $script:readyCache) { return $script:readyCache }
    $url = "http://$($script:ServeHost):$($script:Port)/.scenario/$($Context.RunId)/ready"
    $deadline = [DateTime]::UtcNow.AddHours(3)
    while ($true) {
        try { $script:readyCache = Invoke-RestMethod -Uri $url -TimeoutSec 15; break }
        catch { if ([DateTime]::UtcNow -ge $deadline) { throw "X の ready の口が 3 時間のうちに答えませんでした: $url" } }
        Start-Sleep -Seconds 10
    }
    return $script:readyCache
}

function Write-Precondition([psobject]$Context) {
    # AC0: 既定の手元の root が無く、取得元の設定が originRoot を持たないこと（L1 の後で戻した設定を含む）、ready の写し。
    # git status の前後は基盤が case ごとに残す（before/after の status）。
    $y = $Context.Roots['Y']
    $ready = Get-Ready $Context
    $originPath = Join-Path $y $script:originSettings
    $origin = if (Test-Path -LiteralPath $originPath) { Get-Content -Raw -LiteralPath $originPath } else { '' }
    $pre = [ordered]@{ case=$Context.Case; defaultRoot=(Join-Path $y $script:defaultRootRelative); defaultRootExists=(Test-Path -LiteralPath (Join-Path $y $script:defaultRootRelative))
        originSettings=$origin; originRootPresent=($origin -match '"originRoot"'); readyCommit="$($ready.commit)"; targetCommit="$($Context.State.Commit)"; utc=[DateTime]::UtcNow.ToString('o') }
    Save-Json $Context 'precondition.json' $pre
    Save-Json $Context 'ready-copy.json' $ready
    return $pre
}

function Set-CacheRoot([psobject]$Context, [string]$Suffix = '') {
    # 外部 root を基盤に先に作らせる（印を置く）。cache root は -PathOnly なので、Unity が先に作ると印の無い外部 root になり、
    # 後の case の Get-ScenarioDirectory と片付けを基盤が拒む。Suffix は U2 のプレイし直しの新しい cache root。
    [void](Get-ScenarioDirectory $Context -Purpose 'run')
    $cacheRoot = Get-ScenarioDirectory $Context -Purpose "cache-$($Context.Case)-$($Context.Attempt.Number)$Suffix" -PathOnly
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $script:deliverySettings -Content (ConvertTo-Json -InputObject ([ordered]@{ cacheRoot=$cacheRoot; budget=10737418240 })))
    Write-ScenarioRecord $Context ([ordered]@{ step='cache'; cacheRoot=$cacheRoot })
    return $cacheRoot
}

function Set-Lan([psobject]$Context, [string]$Url) {
    # 取得元は LAN だけ（originRoot を書かない。既定の root は AC0 で無いことを記録する）。
    [void](Set-ScenarioFile $Context -Checkout 'Y' -Path $script:originSettings -Content (ConvertTo-Json -InputObject ([ordered]@{ lanBaseUrl=$Url })))
    Write-ScenarioRecord $Context ([ordered]@{ step='origins'; lanBaseUrl=$Url })
}

function Get-CacheListing([string]$CacheRoot) {
    $listing = [ordered]@{ installed=@(); staging=@(); unitRecords=@() }
    $installed = Join-Path $CacheRoot 'installed'
    if (Test-Path -LiteralPath $installed) {
        $listing.installed = @(Get-ChildItem -LiteralPath $installed -Directory | ForEach-Object {
            $set = $_.Name
            Get-ChildItem -LiteralPath $_.FullName -Directory | ForEach-Object {
                $receipt = Join-Path $_.FullName 'receipt.json'
                [ordered]@{ name="$set/$($_.Name)"; receiptDigest=$(if (Test-Path -LiteralPath $receipt) { "$((Read-Json $receipt).manifestSha256)" } else { '' }) }
            }
        })
    }
    $staging = Join-Path $CacheRoot 'staging'
    if (Test-Path -LiteralPath $staging) { $listing.staging = @(Get-ChildItem -LiteralPath $staging -Directory | ForEach-Object { $_.Name }) }
    $indexes = Join-Path $CacheRoot 'indexes'
    if (Test-Path -LiteralPath $indexes) { $listing.unitRecords = (Get-FileListing $indexes -WithHash).files }
    return $listing
}

function Save-Cache([psobject]$Context, [string]$CacheRoot, [string]$Point) {
    if ($Context.DryRun) { return }
    Save-Json $Context "$Point-cache.json" (Get-CacheListing $CacheRoot)
}

$entrySettingsTemplate = @'
var t = System.Type.GetType("OneStarMaker.Editor.Play.PlayEntrySettings, OneStarMaker.Editor");
var r = System.Type.GetType("OneStarMaker.Editor.Play.PlayEntryRoute, OneStarMaker.Editor");
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
t.GetProperty("RunPurpose", f).SetValue(null, "__PURPOSE__");
t.GetProperty("Route", f).SetValue(null, System.Enum.Parse(r, "__ROUTE__"));
return t.GetProperty("RunPurpose", f).GetValue(null) + "|" + t.GetProperty("Route", f).GetValue(null) + "|" + UnityEngine.Application.unityVersion;
'@
$readState = "return $($acquire.IsRunning) + `"|`" + $($acquire.LastOperation) + `"|`" + $($acquire.ProgressJson).Replace(`"\n`", `"`").Replace(`"\r`", `"`");"
$readResult = "return $($acquire.LastResultJson);"
$readRecord = "return UnityEditor.SessionState.GetString(`"$recordKey`", `"`") + `"\n@@`" + UnityEditor.EditorApplication.timeSinceStartup.ToString(System.Globalization.CultureInfo.InvariantCulture);"
$readPlaying = 'return UnityEditor.EditorApplication.isPlaying.ToString();'
$readLaunchKeys = 'return System.Environment.GetEnvironmentVariable("SAMPLEGAME_CONTENT__UNITORIGINHTTP") + "|" + System.Environment.GetEnvironmentVariable("SAMPLEGAME_CONTENT__UNITORIGINDIRECTORY");'
# 捨てた操作の数（D-13。internal static の読みは観測だけ）と、managed domain の識別（domain reload の検出）。
$readAbandoned = @'
var t = typeof(OneStarMaker.Runtime.BuildContent.Distribution.HttpContentArtifactSource);
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
return t.GetProperty("AbandonedOperationsStarted", f).GetValue(null) + "|" + t.GetProperty("AbandonedOperationsSettled", f).GetValue(null) + "|" + System.AppDomain.CurrentDomain.Id;
'@
$directorPrelude = @'
var init = System.Type.GetType("SampleGame.DependOnAll.AppInitializer, SampleGame.DependOnAll").GetField("s_instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
if (init == null) return "";
System.Reflection.FieldInfo field = null;
for (var type = init.GetType(); type != null && field == null; type = type.BaseType) field = type.GetField("_sceneDirector", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var director = field.GetValue(init);
if (director == null) return "";
'@
$addSceneTemplate = $directorPrelude + @'
var add = director.GetType().GetMethod("Add");
var parameters = add.GetParameters();
var args = new object[parameters.Length];
for (var i = 0; i < parameters.Length; i++) args[i] = i == 0 ? "__SCENE__" : parameters[i].ParameterType == typeof(System.Threading.CancellationToken) ? (object)System.Threading.CancellationToken.None : parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
add.Invoke(director, args);
return "requested";
'@
$readLoadTemplate = $directorPrelude + @'
var record = director.GetType().GetMethod("GetContentLoadRecord").Invoke(director, new object[] { "__SCENE__" });
if (record == null) return "";
var candidate = record.GetType().GetProperty("Candidate").GetValue(record);
var identity = candidate.GetType().GetProperty("Identity").GetValue(candidate);
var ct = candidate.GetType();
return identity.GetType().GetProperty("Revision").GetValue(identity) + "|" + identity.GetType().GetProperty("Digest").GetValue(identity)
    + "|" + ct.GetProperty("SourceKind").GetValue(candidate) + "|" + ct.GetProperty("ProviderId").GetValue(candidate) + "|" + ct.GetProperty("AcceptanceBasis").GetValue(candidate);
'@
$readTitleToken = @'
var t = System.Type.GetType("OneStarMaker.Runtime.UISystem.UICommon, OneStarMaker.Runtime");
if (t == null) return "";
var f = t.GetField("_panelRoot", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
foreach (var o in UnityEngine.Object.FindObjectsByType(t, UnityEngine.FindObjectsSortMode.None))
{
    var root = f.GetValue(o) as UnityEngine.UIElements.VisualElement;
    var button = root == null ? null : UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(root, "pulse-button");
    if (button != null) return button.text;
}
return "";
'@

function Get-ProbeCode([string]$Call) { return "return $script:probe.$Call;" }
function Read-Probe([psobject]$Context, [psobject]$Session, [string]$Call) { return "$(Read-ScenarioEditor $Context $Session -Code (Get-ProbeCode $Call))" }

function Wait-Probe([psobject]$Context, [psobject]$Session, [string]$Call, [scriptblock]$Until, [int]$TimeoutMs, [int]$QuietMs = 0) {
    # probe の読みを Until（JSON の object）が真になるまで繰り返す。期限を切れたら最後の値と timedOut を返す（否定を「分からない」に逃がさない）。
    $observation = [ordered]@{ call=$Call; value=''; timedOut=$false; reason=''; utc='' }
    try {
        $observation.value = "$(Wait-ScenarioEditor $Context $Session -Code (Get-ProbeCode $Call) -TimeoutMs $TimeoutMs -QuietMs $QuietMs -Until {
            param($value)
            try { $json = "$value" | ConvertFrom-Json; return $null -ne $json -and [bool](& $Until $json) } catch { return $false }
        }.GetNewClosure())"
    }
    catch { $observation.timedOut = $true; $observation.reason = "$_"; $observation.value = Read-Probe $Context $Session $Call }
    $observation.utc = [DateTime]::UtcNow.ToString('o')
    return $observation
}

function Read-LoadRecord([psobject]$Context, [psobject]$Session, [string]$Scene, [int]$TimeoutMs) {
    $code = $script:readLoadTemplate.Replace('__SCENE__', $Scene)
    $observation = [ordered]@{ scene=$Scene; observed=$false; value='' }
    try {
        $value = if ($TimeoutMs -gt 0) { Wait-ScenarioEditor $Context $Session -Code $code -Until { param($v) "$v".Length -gt 0 } -TimeoutMs $TimeoutMs } else { Read-ScenarioEditor $Context $Session -Code $code }
        $observation.value = "$value"
    }
    catch { $observation.reason = "$Scene load record was not observed: $_"; return $observation }
    if ($observation.value.Length -eq 0) { $observation.reason = "$Scene load record was null"; return $observation }
    $parts = $observation.value.Split('|')
    $observation.observed = $true
    foreach ($i in 0..4) { $observation[@('revision', 'digest', 'sourceKind', 'providerId', 'acceptanceBasis')[$i]] = if ($i -lt $parts.Count) { $parts[$i] } else { '' } }
    return $observation
}

function Read-State([psobject]$Context, [psobject]$Session) {
    $value = Read-ScenarioEditor $Context $Session -Code $script:readState
    if ($Context.DryRun) { return $null }
    $parts = "$value".Split('|', 3)
    return [pscustomobject]@{ Raw="$value"; Running=($parts[0] -ceq 'True'); Last=[int]$parts[1]; Progress=($parts[2] | ConvertFrom-Json) }
}

function Start-Acquire([psobject]$Context, [psobject]$Session, [string]$Name) {
    $before = Read-State $Context $Session
    $sent = Send-ScenarioEditor $Context $Session -Code "return $script:launcher.Start().ToString();"
    if ($Context.DryRun) { return 0 }
    $operation = if ($sent.Answered -and "$($sent.Value)" -match '^\d+$') { [int]$sent.Value } else { $before.Last + 1 }
    Save-Json $Context "$Name-start.json" ([ordered]@{ before=$before.Raw; answered=[bool]$sent.Answered; value="$($sent.Value)"; operation=$operation; utc=[DateTime]::UtcNow.ToString('o') })
    return $operation
}

function Wait-Finish([psobject]$Context, [psobject]$Session, [int]$Operation, [string]$Name) {
    if ($Context.DryRun) { return $null }
    $finished = $true
    try {
        [void](Wait-ScenarioEditor $Context $Session -Code $script:readState -TimeoutMs 1800000 -Until {
            param($v) $parts = "$v".Split('|', 3); $parts[0] -ceq 'False' -and [int]$parts[1] -eq $Operation }.GetNewClosure())
    }
    catch { $finished = $false }
    $result = Read-ScenarioEditor $Context $Session -Code $script:readResult
    [void](Save-Evidence $Context -Name "$Name-result.json" -Content "$result")
    return [pscustomobject]@{ Finished=$finished; Result="$result"; Utc=[DateTime]::UtcNow.ToString('o') }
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

function Wait-LogText([psobject]$Session, [long]$Offset, [string]$Pattern, [int]$TimeoutMs) {
    # Play への移行と取得の間は eval を送らずに Editor.log を読む。Editor が終わったら抜ける。
    $result = [ordered]@{ line=$null; editorExited=$false; timedOut=$false; utc='' }
    if ($Session.DryRun) { return $result }
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($true) {
        $exited = $null -ne $Session.Handle -and $Session.Handle.WaitForExit(0)
        $match = [regex]::Match((Read-LogText $Session $Offset), $Pattern, [Text.RegularExpressions.RegexOptions]::Multiline)
        if ($match.Success) { $result.line = $match.Value.TrimEnd("`r"); break }
        if ($exited) { $result.editorExited = $true; break }
        if ([DateTime]::UtcNow -ge $deadline) { $result.timedOut = $true; break }
        Start-Sleep -Milliseconds 1000
    }
    $result.utc = [DateTime]::UtcNow.ToString('o')
    return $result
}

function Wait-GameLog([psobject]$Context, [psobject]$Session, [DateTime]$SinceUtc, [string]$Text, [int]$TimeoutMs) {
    # game の log（ZLogger の JSON の rolling file。<project>/OneStarMakerLocal/Log）から、SinceUtc 以後の Timestamp で Text を含む行を待つ。
    # game の ILogger の行は Editor.log にも Unity の log の記録器にも出ない（provider は rolling file と realtime stream だけ）。
    $result = [ordered]@{ line=$null; file=''; editorExited=$false; timedOut=$false; utc='' }
    if ($Session.DryRun) { return $result }
    $directory = Join-Path $Context.Roots['Y'] 'unity/OneStarMakerLocal/Log'
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($null -eq $result.line) {
        $exited = $null -ne $Session.Handle -and $Session.Handle.WaitForExit(0)
        if (Test-Path -LiteralPath $directory) {
            # 開いたままの file の更新時刻は書き込みのたびには進まないので、時刻で絞らず名前の新しい 2 つを読む（roll の境をまたぐ分）。
            foreach ($file in @(Get-ChildItem -LiteralPath $directory -File -Filter '*.log' | Sort-Object -Property Name | Select-Object -Last 2)) {
                $stream = [IO.FileStream]::new($file.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
                try { $text_ = [IO.StreamReader]::new($stream).ReadToEnd() } finally { $stream.Dispose() }
                foreach ($line in $text_.Split("`n")) {
                    if (-not $line.Contains($Text)) { continue }
                    $stamp = [regex]::Match($line, '"Timestamp":"([^"]+)"')
                    if (-not $stamp.Success) { continue }
                    $at = [DateTimeOffset]::Parse($stamp.Groups[1].Value, [Globalization.CultureInfo]::InvariantCulture).UtcDateTime
                    if ($at -ge $SinceUtc) { $result.line = $line.TrimEnd("`r"); $result.file = $file.Name; break }
                }
                if ($null -ne $result.line) { break }
            }
        }
        if ($null -ne $result.line) { break }
        if ($exited) { $result.editorExited = $true; break }
        if ([DateTime]::UtcNow -ge $deadline) { $result.timedOut = $true; break }
        Start-Sleep -Milliseconds 1000
    }
    $result.utc = [DateTime]::UtcNow.ToString('o')
    return $result
}

function Exit-Play([psobject]$Context, [psobject]$Session) {
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
    try { [void](Wait-ScenarioEditor $Context $Session -Code $script:readPlaying -Until { param($v) $v -ceq 'False' } -QuietMs 45000 -TimeoutMs 600000) }
    catch { Write-ScenarioRecord $Context ([ordered]@{ step='play-exit'; outcome='not-confirmed'; reason="$_" }) }
}

function Enter-Play([psobject]$Context, [psobject]$Session, [string]$Name) {
    # 記録器を付けて Play ボタンを押し、入口の最後の行が出るまで eval を送らずに待つ。
    [void](Send-ScenarioEditor $Context $Session -Code "UnityEditor.SessionState.EraseString(`"$script:recordKey`"); return `"erased`";")
    $recorder = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'StartLogRecorder()')
    $offset = Get-LogLength $Session
    $started = [Diagnostics.Stopwatch]::StartNew()
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";')
    $entry = Wait-LogText $Session $offset '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|Blocked|StartupFailed)\b.*$' $script:titleTimeoutMs
    return [ordered]@{ name=$Name; sentUtc=[DateTime]::UtcNow.ToString('o'); logOffset=$offset; recorderStart="$($recorder.Value)"; entryLine="$($entry.line)"; entryTimedOut=$entry.timedOut; entryMs=$started.ElapsedMilliseconds }
}

function Test-EnteredPlay([System.Collections.IDictionary]$Play) {
    # 入口の最後の行が EnteredPlay でなければ（Blocked・StartupFailed・行が出ない）、Play の中の観測を待たない（record と log は残す）。
    return "$($Play.entryLine)" -match '\| record: state=EnteredPlay\b'
}

function Close-Play([psobject]$Context, [psobject]$Session, [System.Collections.IDictionary]$Play, [string]$Name) {
    if ($Context.DryRun) { return }
    $Play.entryRecord = Read-Probe $Context $Session 'ReadEntryRecord()'
    [void](Save-Evidence $Context -Name "$Name-play-record.txt" -Content "$(Read-ScenarioEditor $Context $Session -Code $script:readRecord)")
    [void](Save-Evidence $Context -Name "$Name-editor-log.txt" -Content (Read-LogText $Session $Play.logOffset))
    [void](Save-Evidence $Context -Name "$Name-log-recorder.json" -Content (Read-Probe $Context $Session 'StopLogRecorder()'))
    $playing = "$(Read-ScenarioEditor $Context $Session -Code $script:readPlaying)"
    $Play.playing = $playing
    if ($playing -ceq 'True') { Exit-Play $Context $Session }
    Save-Json $Context "$Name-play.json" $Play
}

function Invoke-WholePlay([psobject]$Context, [psobject]$Session, [string]$Name) {
    # 経路 Built の Play: Title から「スタート」で InGame の Player ready まで（E1・AC2）。
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
    $play = Enter-Play $Context $Session $Name
    if ($Context.DryRun) { return $play }
    if (-not (Test-EnteredPlay $play)) { Close-Play $Context $Session $play $Name; return $play }
    $play.title = Wait-Probe $Context $Session 'ReadScene("Title")' { param($j) $j.stable -and $j.hasRecord } $script:titleTimeoutMs 20000
    $play.titleLoad = Read-LoadRecord $Context $Session 'Title' 0
    $ready = Wait-Probe $Context $Session 'ReadTitleStart()' { param($j) $j.titleStable -and $j.startButtonFound } $script:stepTimeoutMs
    $play.titleStartReady = $ready
    if (-not $ready.timedOut) {
        $since = [DateTime]::UtcNow
        $sent = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'SendTitleStart()')
        $play.titleStart = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)"; sinceUtc=$since.ToString('o'); utc=[DateTime]::UtcNow.ToString('o') }
        $play.playerReady = Wait-GameLog $Context $Session $since $script:playerReady $script:stepTimeoutMs
    }
    Close-Play $Context $Session $play $Name
    return $play
}

function Invoke-FailedPlay([psobject]$Context, [psobject]$Session, [string]$Name) {
    # 取得が失敗した後の Play: 入口が取得を始めて同じ失敗で止まり、base にしないことを record で残す（AC7・AC7t・AC7u）。
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
    $play = Enter-Play $Context $Session $Name
    Close-Play $Context $Session $play $Name
    return $play
}

function Wait-SceneOrRequestFailure([psobject]$Context, [psobject]$Session, [string]$Scene, [int]$TimeoutMs) {
    # Scene が stable になるか、記録器に要求の組の Failed の行が出るまで読む。返す observation は Wait-Probe と同じ形。
    $call = "ReadScene(`"$Scene`")"
    $observation = [ordered]@{ call=$call; value=''; timedOut=$false; reason=''; utc='' }
    $failed = $null
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($true) {
        $observation.value = Read-Probe $Context $Session $call
        $stable = $false
        try { $stable = [bool]("$($observation.value)" | ConvertFrom-Json).stable } catch { $stable = $false }
        if ($stable) { break }
        try {
            $entries = @((Read-Probe $Context $Session 'ReadLogRecorder(0)' | ConvertFrom-Json).entries)
            $line = @($entries | Where-Object { "$($_.firstLine)" -match '^\[ContentUnits\] supply .*\bkind=Request\b.*\bstate=Failed\b' }) | Select-Object -First 1
            if ($null -ne $line) {
                # ConvertFrom-Json（pwsh 7）は時刻の文字列を DateTime に変えるので、UTC の o 形式へ戻す。
                $time = if ($line.time -is [DateTime]) { $line.time.ToUniversalTime().ToString('o') } else { "$($line.time)" }
                $failed = [ordered]@{ time=$time; line="$($line.firstLine)"; observedUtc=[DateTime]::UtcNow.ToString('o') }
                $observation.reason = '要求の組の Failed の行を見て待ちを止めた'
                break
            }
        }
        catch { }
        if ([DateTime]::UtcNow -ge $deadline) { $observation.timedOut = $true; $observation.reason = '状態が期限までに条件を満たしませんでした'; break }
        Start-Sleep -Milliseconds 1000
    }
    $observation.utc = [DateTime]::UtcNow.ToString('o')
    return [pscustomobject]@{ observation=$observation; requestFailed=$failed }
}

function Save-NetworkEvents([psobject]$Context, [string]$Name, [string]$AroundUtc) {
    # 要求の組の失敗の前後 60 秒の Y の network の event log（読むだけ）。失敗の時刻と Wifi の切断の突き合わせに使う。
    if ($Context.DryRun) { return }
    $center = [DateTime]::Parse($AroundUtc, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal -bor [Globalization.DateTimeStyles]::AssumeUniversal)
    $rows = [Collections.Generic.List[object]]::new()
    $errors = [Collections.Generic.List[string]]::new()
    foreach ($log in 'Microsoft-Windows-WLAN-AutoConfig/Operational', 'Microsoft-Windows-NetworkProfile/Operational', 'Microsoft-Windows-NCSI/Operational') {
        try {
            $events = @(Get-WinEvent -FilterHashtable @{ LogName=$log; StartTime=$center.AddSeconds(-60).ToLocalTime(); EndTime=$center.AddSeconds(60).ToLocalTime() } -ErrorAction Stop)
            foreach ($e in $events) { $rows.Add([ordered]@{ utc=$e.TimeCreated.ToUniversalTime().ToString('o'); log=$log; id=$e.Id; provider=$e.ProviderName; message="$(("$($e.Message)" -split "`r?`n")[0])" }) }
        }
        catch { if ($_.FullyQualifiedErrorId -notlike 'NoMatchingEventsFound*') { $errors.Add("${log}: $_") } }
    }
    Save-Json $Context "$Name-network-events.json" ([ordered]@{ aroundUtc=$center.ToString('o'); events=@($rows | Sort-Object { $_.utc }); errors=@($errors) })
}

function Invoke-UnitPlay([psobject]$Context, [psobject]$Session, [string]$Name, [switch]$SlowSeason) {
    # 単位の revision の Play ボタン: 起動の key、Title、先読み、季節に入る（E3・AC5・AC5d）。
    [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); return "empty";')
    $play = Enter-Play $Context $Session $Name
    if ($Context.DryRun) { return $play }
    $play.launchKeys = "$(Read-ScenarioEditor $Context $Session -Code $script:readLaunchKeys)"
    if (-not (Test-EnteredPlay $play)) { Close-Play $Context $Session $play $Name; return $play }
    $play.title = Wait-Probe $Context $Session 'ReadScene("Title")' { param($j) $j.stable -and $j.hasRecord } $script:titleTimeoutMs 20000
    $waitPrefetch = {
        Wait-Probe $Context $Session 'ReadLogRecorder(0)' {
            param($j)
            $lines = @(@($j.entries) | Where-Object { "$($_.firstLine)" -match '^\[ContentUnits\] supply .*\bkind=Prefetch\b' })
            return $lines.Count -ge 2 -or @($lines | Where-Object { "$($_.firstLine)" -match '\bstate=Failed\b' }).Count -gt 0
        } $script:prefetchTimeoutMs
    }
    # U2 でも先読みの行（U2 では失敗の行）を待ってから「スタート」を送り、要求が先読みの失敗の後に来る順を driver が決める。
    $prefetch = & $waitPrefetch
    $play.prefetchWait = [ordered]@{ timedOut=$prefetch.timedOut; reason=$prefetch.reason; utc=$prefetch.utc }
    $play.installedAfterPrefetch = Read-Probe $Context $Session 'ReadInstalledUnits()'
    $ready = Wait-Probe $Context $Session 'ReadTitleStart()' { param($j) $j.titleStable -and $j.startButtonFound } $script:stepTimeoutMs
    $play.titleStartReady = $ready
    if (-not $ready.timedOut) {
        $sent = Send-ScenarioEditor $Context $Session -Code (Get-ProbeCode 'SendTitleStart()')
        $play.titleStart = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)"; utc=[DateTime]::UtcNow.ToString('o') }
        $limit = if ($SlowSeason) { $script:slowSeasonTimeoutMs } else { $script:stepTimeoutMs }
        $play.scenes = @(foreach ($scene in $script:seasonScenes) {
            # U2 は要求の組の失敗の行を見たら季節を待たずに終える（製品に自動の再試行は無く、待っても入らない）。
            if ($SlowSeason) { $wait = Wait-SceneOrRequestFailure $Context $Session $scene $limit; if ($wait.requestFailed) { $play.requestFailed = $wait.requestFailed }; $wait.observation }
            else { Wait-Probe $Context $Session "ReadScene(`"$scene`")" { param($j) $j.stable } $limit }
            if ($play.Contains('requestFailed')) { break }
        })
    }
    $play.installed = Read-Probe $Context $Session 'ReadInstalledUnits()'
    Close-Play $Context $Session $play $Name
    return $play
}

function Invoke-FetchCase([psobject]$Context, [string]$Route, [scriptblock]$Steps) {
    # 新しい cache root と取得元の設定を置いてから Editor を起こし、手順を走らせ、Editor を止める。
    $summary = [ordered]@{ case=$Context.Case; precondition=(Write-Precondition $Context) }
    $session = $null
    try {
        $session = Start-ScenarioEditor $Context -KillOnTimeout
        $summary.editorPid = $session.Pid
        $summary.entrySettings = "$(Read-ScenarioEditor $Context $session -Code $script:entrySettingsTemplate.Replace('__PURPOSE__', $script:purpose).Replace('__ROUTE__', $Route))"
        & $Steps $session $summary
    }
    finally {
        foreach ($relative in $script:deliverySettings, $script:originSettings, $script:selectionRecord) {
            $path = Join-Path $Context.Roots['Y'] $relative
            if (-not $Context.DryRun -and (Test-Path -LiteralPath $path)) { [void](Save-Evidence $Context -Name ('Y-' + [IO.Path]::GetFileName($relative)) -Path $path) }
        }
        if ($null -ne $session) {
            $exit = Stop-ScenarioEditor $Context $session
            $summary.editorExitCode = $exit.ExitCode
            $summary.editorForced = $exit.Forced
        }
        Save-Json $Context 'case.json' $summary
    }
    return $summary
}

# case の body は素の scriptblock にする（GetNewClosure の closure は基盤の module から呼ばれ、この script の関数と変数を見失う）。
# case ごとの違い（取得元の種類と接頭辞）は case の名前で引く。
$caseConfig = @{
    W1=@{ kind='python' }; W1m=@{ kind='mock'; prefix='W1m' }; L1=@{ kind='local' }
    U1=@{ kind='python' }; U1m=@{ kind='mock'; prefix='U1m' }; U2=@{ kind='mock'; prefix='U2'; slowSeason=$true }
    T1=@{ kind='mock'; prefix='T1' }; T1u=@{ kind='mock'; prefix='T1u'; failedPlay=$true }; T1p=@{ kind='mock'; prefix='T1p' }; T2=@{ kind='mock'; prefix='T2' }
}

$acquireThenPlay = {
    # whole の取得（Acquire content）の後に Play する case（W1・W1m・L1）。
    param($context)
    $config = $script:caseConfig[$context.Case]
    $cacheRoot = Set-CacheRoot $context
    if ($config.kind -ceq 'python') { Set-Lan $context "http://$($script:ServeHost):$($script:WholePythonPort)/" }
    elseif ($config.kind -ceq 'mock') { Set-Lan $context (Get-MockUrl $config.prefix) }
    else {
        # L1: ready が指す whole の file を HTTP で既定の root の外へ写し、その directory だけを取得元にする（M1 の対照。AC0 の例外）。
        $local = Copy-WholeOverHttp $context
        [void](Set-ScenarioFile $context -Checkout 'Y' -Path $script:originSettings -Content (ConvertTo-Json -InputObject ([ordered]@{ originRoot=$local })))
        Write-ScenarioRecord $context ([ordered]@{ step='origins'; originRoot=$local })
    }
    return Invoke-FetchCase $context 'Built' {
        param($session, $summary)
        Save-Cache $context $cacheRoot 'before'
        $operation = Start-Acquire $context $session $context.Case
        $summary.acquire = Wait-Finish $context $session $operation $context.Case
        Save-Cache $context $cacheRoot 'after-acquire'
        $summary.play = Invoke-WholePlay $context $session $context.Case
        Save-Cache $context $cacheRoot 'after-play'
    }
}

function Copy-WholeOverHttp([psobject]$Context) {
    $local = Get-ScenarioDirectory $Context -Purpose "l1-origin-$($Context.Attempt.Number)"
    if ($Context.DryRun) { return $local }
    $ready = Get-Ready $Context
    $base = Get-MockUrl 'L1'
    $revision = "$($ready.whole.revision)"
    $paths = @("$($ready.whole.headPath)", "$revision/transport.json") + @($ready.whole.files | ForEach-Object { "$revision/content/$($_.path)" })
    $clock = [Diagnostics.Stopwatch]::StartNew()
    foreach ($relative in $paths) {
        $destination = Join-Path $local $relative
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
        Invoke-WebRequest -Uri ($base + (($relative.Split('/') | ForEach-Object { [Uri]::EscapeDataString($_) }) -join '/')) -OutFile $destination -UseBasicParsing -TimeoutSec 120
    }
    Write-ScenarioRecord $Context ([ordered]@{ step='l1-copy'; root=$local; files=$paths.Count; ms=$clock.ElapsedMilliseconds })
    return $local
}

$unitCase = {
    # 単位の revision の Play（U1・U1m・U2・T1u・T1p）。
    param($context)
    $config = $script:caseConfig[$context.Case]
    $cacheRoot = Set-CacheRoot $context
    if ($config.kind -ceq 'python') { Set-Lan $context "http://$($script:ServeHost):$($script:UnitsPythonPort)/" } else { Set-Lan $context (Get-MockUrl $config.prefix) }
    return Invoke-FetchCase $context 'Built' {
        param($session, $summary)
        Save-Cache $context $cacheRoot 'before'
        # T1u は起動の組の改ざんで入口の取得が失敗する。Play が組を欠いて起動しないことを record と log で残す（AC7u）。
        if ($config['slowSeason']) {
            # U2: 要求の組が失敗したら、そのプレイを終え、新しい cache root と次の接頭辞（1 回だけの 503 が新しく効く）でプレイし直す。
            # 失敗したプレイも全て残し、失敗の前後の network の event log を添える（判定は失敗の各回を環境の一過性と突き合わせる）。
            $summary.plays = [Collections.Generic.List[object]]::new()
            for ($i = 0; $i -lt $script:u2PlayPrefixes.Count; $i++) {
                $name = if ($i -eq 0) { $context.Case } else { "$($context.Case)-r$($i + 1)" }
                if ($i -gt 0) {
                    $cacheRoot = Set-CacheRoot $context "-r$($i + 1)"
                    Set-Lan $context (Get-MockUrl $script:u2PlayPrefixes[$i])
                    Save-Cache $context $cacheRoot "before-$name"
                }
                $play = Invoke-UnitPlay $context $session $name -SlowSeason
                $summary.plays.Add($play)
                $summary.play = $play
                Save-Cache $context $cacheRoot $(if ($i -eq 0) { 'after-play' } else { "after-play-$name" })
                if ($context.DryRun -or -not $play.Contains('requestFailed')) { break }
                Save-NetworkEvents $context $name $play.requestFailed.time
            }
            return
        }
        $summary.play = if ($config['failedPlay']) { Invoke-FailedPlay $context $session $context.Case }
            else { Invoke-UnitPlay $context $session $context.Case }
        Save-Cache $context $cacheRoot 'after-play'
    }
}

$faultWholeCase = {
    # whole の改ざん・途中の切断（T1・T2）: 取得の結果と cache の後に、Play が base にしないことを残す。
    param($context)
    $config = $script:caseConfig[$context.Case]
    $cacheRoot = Set-CacheRoot $context
    Set-Lan $context (Get-MockUrl $config.prefix)
    return Invoke-FetchCase $context 'Built' {
        param($session, $summary)
        Save-Cache $context $cacheRoot 'before'
        $operation = Start-Acquire $context $session $context.Case
        $summary.acquire = Wait-Finish $context $session $operation $context.Case
        Save-Cache $context $cacheRoot 'after-acquire'
        $summary.play = Invoke-FailedPlay $context $session $context.Case
        Save-Cache $context $cacheRoot 'after-play'
    }
}

$prepare = {
    param($context)
    # AC0 の run の前提: Y の git の改行の設定、Unity が足す package と生成物（X の manifest との差）。Unity の版は各 case の Editor が読む。
    $y = $context.Roots['Y']
    $ready = Get-Ready $context
    $autocrlf = Invoke-ScenarioCommand $context -Executable 'git' -Arguments '-C', $y, 'config', '--get', 'core.autocrlf' -TimeoutMs 30000
    $manifestPath = Join-Path $y 'unity/Packages/manifest.json'
    $lockPath = Join-Path $y 'unity/Packages/packages-lock.json'
    $summary = [ordered]@{ case=$context.Case; precondition=(Write-Precondition $context)
        autocrlf=$(if ($context.DryRun) { '' } else { "$($autocrlf.Output)".Trim() })
        yManifest=$(if (Test-Path -LiteralPath $manifestPath) { Get-Content -Raw -LiteralPath $manifestPath } else { '' })
        xManifest="$($ready.packagesManifest)"
        yLockSha256=$(if (Test-Path -LiteralPath $lockPath) { Get-Sha256 $lockPath } else { '' }); xLockSha256="$($ready.packagesLockSha256)"
        gdkAutoGen=(Test-Path -LiteralPath (Join-Path $y 'unity/Assets/Resources/GDKEditionAutoGen')) }
    $summary.manifestSame = ($summary.yManifest -ceq $summary.xManifest)
    # Search の起動時の索引を止める（Play の後に走ると UnityEditor.Search の例外が記録器に入る。s44b6 と同じ）。
    [void](Set-ScenarioFile $context -Checkout 'Y' -Path $script:searchSettings -Content "indexOnEditorStartup = false`n")
    Save-Json $context 'prepare.json' $summary
    return $summary
}

$overlay = {
    param($context)
    # 経路 Built + local edits（S4-3a の E6 と同じ観測の形）。base は Play の入口が LAN から取る（AC3）。
    $cacheRoot = Set-CacheRoot $context
    Set-Lan $context (Get-MockUrl 'O1')
    return Invoke-FetchCase $context 'BuiltWithLocalEdits' {
        param($session, $summary)
        Save-Cache $context $cacheRoot 'before'
        [void](Send-ScenarioEditor $context $session -Code "UnityEditor.SceneManagement.EditorSceneManager.OpenScene(`"$script:overlayOpenScene`", UnityEditor.SceneManagement.OpenSceneMode.Single); return `"opened`";")
        [void](Send-ScenarioEditor $context $session -Code "UnityEditor.SessionState.SetString(`"$script:saveAssetsResponseKey`", `"cancel`"); return `"set`";")
        $play = Enter-Play $context $session 'O1'
        if (-not $context.DryRun) {
            $play.addTitle = "$((Send-ScenarioEditor $context $session -Code $script:addSceneTemplate.Replace('__SCENE__', 'Title')).Value)"
            $play.titleLoad = Read-LoadRecord $context $session 'Title' $script:stepTimeoutMs
            try { $play.token = "$(Wait-ScenarioEditor $context $session -Code $script:readTitleToken -Until { param($v) "$v".Length -gt 0 } -TimeoutMs 60000)" }
            catch { $play.tokenReason = "pulse-button text was not observed: $_" }
            $play.addHpGauge = "$((Send-ScenarioEditor $context $session -Code $script:addSceneTemplate.Replace('__SCENE__', 'HpGauge')).Value)"
            $play.hpGaugeLoad = Read-LoadRecord $context $session 'HpGauge' $script:stepTimeoutMs
            $play.lastResult = "$(Read-ScenarioEditor $context $session -Code $script:readResult)"
            Close-Play $context $session $play 'O1'
        }
        $summary.play = $play
        Save-Cache $context $cacheRoot 'after-play'
    }
}

# ─── F1〜F4: 止まる server と接続・捨てた操作の観測 ───

function Get-ConnectionSample([psobject]$Session) {
    # X の address（IPv4 と IPv4 写像の IPv6）と模擬の server の port への接続。Unity の pid の表と、持ち主を問わない表。
    $forms = @($script:ServeHost, "::ffff:$($script:ServeHost)")
    $rows = @(Get-NetTCPConnection -RemotePort $script:Port -ErrorAction SilentlyContinue | Where-Object { $forms -contains $_.RemoteAddress } | ForEach-Object {
        [ordered]@{ local="$($_.LocalAddress):$($_.LocalPort)"; remote="$($_.RemoteAddress):$($_.RemotePort)"; state="$($_.State)"; owner=[int]$_.OwningProcess } })
    $counted = @($rows | Where-Object { $_.owner -eq $Session.Pid -and $_.state -match '^(Established|CloseWait|FinWait1|FinWait2)$' })
    return [ordered]@{ all=$rows; unity=@($rows | Where-Object { $_.owner -eq $Session.Pid }); countedUnity=$counted.Count
        establishedUnity=@($counted | Where-Object { $_.state -ceq 'Established' }).Count; countedAll=@($rows | Where-Object { $_.state -match '^(Established|CloseWait|FinWait1|FinWait2)$' }).Count }
}

function Read-Abandoned([psobject]$Context, [psobject]$Session) {
    $parts = "$(Read-ScenarioEditor $Context $Session -Code $script:readAbandoned)".Split('|')
    return [ordered]@{ started=[long]$parts[0]; settled=[long]$parts[1]; domain="$($parts[2])" }
}

function Invoke-StallObservation([psobject]$Context, [psobject]$Session, [string]$Name, [string]$Prefix, [switch]$Cancel, [switch]$WatchProgress) {
    # 1 回の止まる取得: 開始の前、止まっている間（1 秒ごと）、結果の時点、その後 1 秒ごとに 15 秒の接続と捨てた操作の数。
    # 時間は全て Y の単調な時計（Stopwatch）で測る（AC8 の (b)・AC9）。X の時刻とは引き算しない。
    $cacheRoot = Set-CacheRoot $Context
    Set-Lan $Context (Get-MockUrl $Prefix)
    $obs = [ordered]@{ name=$Name; prefix=$Prefix; samples=[Collections.Generic.List[object]]::new() }
    if ($Context.DryRun) { return $obs }
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $sample = {
        param([string]$Phase, [bool]$WithProgress)
        $row = [ordered]@{ phase=$Phase; ms=$clock.ElapsedMilliseconds; utc=[DateTime]::UtcNow.ToString('o'); connections=(Get-ConnectionSample $Session); abandoned=(Read-Abandoned $Context $Session) }
        if ($WithProgress) { $state = Read-State $Context $Session; $row.running = $state.Running; $row.last = $state.Last; $row.delivered = [long]$state.Progress.deliveredBytes; $row.operation = [int]$state.Progress.operation }
        $obs.samples.Add($row)
        return $row
    }
    $obs.before = & $sample 'before' $false
    $operation = Start-Acquire $Context $Session $Name
    $obs.operation = $operation
    $obs.startMs = $clock.ElapsedMilliseconds
    $lastIncreaseMs = $null; $lastDelivered = -1L; $cancelSent = $false; $seenEstablished = $false
    $deadline = $obs.startMs + 300000
    while ($true) {
        $row = & $sample 'running' $true
        if ($row.connections.establishedUnity -gt 0) { $seenEstablished = $true }
        if ($row.operation -eq $operation -and $row.delivered -gt $lastDelivered) { $lastDelivered = $row.delivered; $lastIncreaseMs = $row.ms }
        if ($Cancel -and -not $cancelSent -and $seenEstablished -and $lastDelivered -gt 0) {
            $sent = Send-ScenarioEditor $Context $Session -Code "var sent = System.DateTime.UtcNow.ToString(`"o`"); $script:launcher.Cancel(); return sent;"
            $obs.cancel = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)"; ms=$clock.ElapsedMilliseconds }
            $cancelSent = $true
        }
        if (-not $row.running -and $row.last -eq $operation) { break }
        if ($row.ms -gt $deadline) { $obs.timedOut = $true; break }
        Start-Sleep -Milliseconds 1000
    }
    $obs.resultMs = $clock.ElapsedMilliseconds
    $obs.elapsedFromStartMs = $obs.resultMs - $obs.startMs
    $obs.lastProgressIncreaseMs = $lastIncreaseMs
    $obs.positiveControl = $seenEstablished
    $obs.result = "$(Read-ScenarioEditor $Context $Session -Code $script:readResult)"
    [void](& $sample 'result' $false)
    foreach ($i in 1..15) { Start-Sleep -Milliseconds 1000; [void](& $sample "after-$i" $false) }
    Save-Cache $Context $cacheRoot "$Name-after"
    Save-Json $Context "$Name-observation.json" $obs
    return $obs
}

$stallCases = {
    param($context)
    # F1〜F4 は同じ Editor の process で domain reload をはさまずに行う（D-13 の数を同じ managed domain で読む。§2.8）。
    $summary = [ordered]@{ case=$context.Case; precondition=(Write-Precondition $context) }
    [void](Set-CacheRoot $context)
    Set-Lan $context (Get-MockUrl 'F1')
    $session = Start-ScenarioEditor $context -KillOnTimeout
    try {
        $summary.editorPid = $session.Pid
        $summary.entrySettings = "$(Read-ScenarioEditor $context $session -Code $script:entrySettingsTemplate.Replace('__PURPOSE__', $script:purpose).Replace('__ROUTE__', 'Built'))"
        $summary.F1 = Invoke-StallObservation $context $session 'F1' 'F1'
        $summary.F2 = Invoke-StallObservation $context $session 'F2' 'F2' -WatchProgress
        $summary.F3 = Invoke-StallObservation $context $session 'F3' 'F3' -Cancel -WatchProgress
        $summary.F4 = @()
        $resources = [Collections.Generic.List[object]]::new()
        foreach ($i in 1..10) {
            $summary.F4 += Invoke-StallObservation $context $session "F4-$i" 'F4'
            if (-not $context.DryRun) {
                $process = Get-CimInstance Win32_Process -Filter "ProcessId=$($session.Pid)"
                $resources.Add([ordered]@{ round=$i; utc=[DateTime]::UtcNow.ToString('o'); handles=[long]$process.HandleCount; threads=[long]$process.ThreadCount; abandoned=(Read-Abandoned $context $session) })
            }
        }
        Save-Json $context 'F4-resources.json' @($resources)
    }
    finally {
        if (-not $context.DryRun) { Save-Json $context 'F-summary.json' ([ordered]@{ editorPid=$session.Pid; domainReloadCheck='abandoned.domain of every sample; counts must not decrease' }) }
        $exit = Stop-ScenarioEditor $context $session
        $summary.editorExitCode = $exit.ExitCode
        $summary.editorForced = $exit.Forced
    }
    return [ordered]@{ case=$context.Case; editorPid=$summary.editorPid }
}

$send = {
    param($context)
    # 自分の run の証拠を zip にして X へ送る（D-11）。名前は RunId と試行を含む。SHA-256 は driver の記録と header と記録の写しで渡す。
    $name = "$($context.RunId)-send$($context.Attempt.Number)"
    $summary = [ordered]@{ case=$context.Case; name="$name.zip" }
    if ($context.DryRun) { return $summary }
    $staging = Get-ScenarioDirectory $context -Purpose "package-$($context.Attempt.Number)"
    $copy = Join-Path $staging 'run'
    # run root の lease は基盤がこの run の間ずっと排他で開いているので、写しに入れない（入れると写しが失敗する）。
    [void][IO.Directory]::CreateDirectory($copy)
    foreach ($item in @(Get-ChildItem -LiteralPath $context.RunRoot -Force | Where-Object { $_.Name -cne 'scenario-run.lease' })) {
        Copy-Item -LiteralPath $item.FullName -Destination $copy -Recurse
    }
    $zip = Join-Path $staging "$name.zip"
    Compress-Archive -Path (Join-Path $copy '*') -DestinationPath $zip
    $sha = Get-Sha256 $zip
    $bytes = (Get-Item -LiteralPath $zip).Length
    Write-ScenarioRecord $context ([ordered]@{ step='evidence-package'; name="$name.zip"; bytes=$bytes; sha256=$sha })
    $base = "http://$($script:ServeHost):$($script:Port)/.scenario/$($context.RunId)/evidence"
    $answer = Invoke-RestMethod -Method Put -Uri "$base/$name.zip" -InFile $zip -ContentType 'application/zip' -Headers @{ 'X-Evidence-Sha256'=$sha } -TimeoutSec 3600
    $summary.answer = $answer
    $summary.answerMatches = ("$($answer.sha256)" -ceq $sha -and [long]$answer.bytes -eq $bytes)
    $record = Join-Path $staging "$name-package.json"
    [IO.File]::WriteAllText($record, (ConvertTo-Json -InputObject ([ordered]@{ name="$name.zip"; bytes=$bytes; sha256=$sha; utc=[DateTime]::UtcNow.ToString('o') })), [Text.UTF8Encoding]::new($false))
    [void](Invoke-RestMethod -Method Put -Uri "$base/$name-package.json" -InFile $record -ContentType 'application/json' -TimeoutSec 120)
    $summary.sha256 = $sha
    $summary.bytes = $bytes
    if ($script:Stop -and $script:onlyGiven -eq $false) {
        [void](Invoke-WebRequest -Method Post -Uri "http://$($script:ServeHost):$($script:Port)/.scenario/$($context.RunId)/stop" -UseBasicParsing -TimeoutSec 30)
        $summary.stopSent = [DateTime]::UtcNow.ToString('o')
    }
    Save-Json $context 'send.json' $summary
    if (-not $summary.answerMatches) { throw "X が受けた package の SHA-256・大きさが送った値と違います: $(ConvertTo-Json -InputObject $answer -Compress)" }
    return $summary
}

$fetchCleanup = {
    param($context)
    [void](Reset-ScenarioFiles $context -Checkout 'Y')
    [void](Remove-ScenarioDirectories $context)
    return @{ cleaned=$true }
}

# ─── scenario の組み立て ───

$checkoutRoots = @{}
$onlyGiven = @($Only | Where-Object { $_ }).Count -gt 0
if ($Side -ceq 'Serve') {
    $scenario = New-Scenario -Name 's43b2x' -Checkout 'X'
    Add-ScenarioCase $scenario -Name 'PublishWhole' -Checkout 'X' -Body $publishWhole
    Add-ScenarioCase $scenario -Name 'PublishUnits' -Checkout 'X' -Body $publishUnits
    Add-ScenarioCase $scenario -Name 'Serve' -Checkout 'X' -Body $serve
    Add-ScenarioCase $scenario -Name 'Cleanup' -Body $serveCleanup
    if ($Checkout) { $checkoutRoots.X = $Checkout }
}
else {
    $scenario = New-Scenario -Name 's43b2y' -Checkout 'Y' -UnityRoot $UnityRoot -UnityExe $UnityExe
    Add-ScenarioCase $scenario -Name 'Prepare' -Checkout 'Y' -Body $prepare
    Add-ScenarioCase $scenario -Name 'W1' -Checkout 'Y' -Body $acquireThenPlay
    Add-ScenarioCase $scenario -Name 'W1m' -Checkout 'Y' -Body $acquireThenPlay
    Add-ScenarioCase $scenario -Name 'L1' -Checkout 'Y' -Body $acquireThenPlay
    Add-ScenarioCase $scenario -Name 'O1' -Checkout 'Y' -Patches $overlayPatch -Body $overlay
    Add-ScenarioCase $scenario -Name 'U1' -Checkout 'Y' -Body $unitCase
    Add-ScenarioCase $scenario -Name 'U1m' -Checkout 'Y' -Body $unitCase
    Add-ScenarioCase $scenario -Name 'U2' -Checkout 'Y' -Body $unitCase
    Add-ScenarioCase $scenario -Name 'T1' -Checkout 'Y' -Body $faultWholeCase
    Add-ScenarioCase $scenario -Name 'T1u' -Checkout 'Y' -Body $unitCase
    Add-ScenarioCase $scenario -Name 'T1p' -Checkout 'Y' -Body $unitCase
    Add-ScenarioCase $scenario -Name 'T2' -Checkout 'Y' -Body $faultWholeCase
    Add-ScenarioCase $scenario -Name 'F1F4' -Checkout 'Y' -Body $stallCases
    Add-ScenarioCase $scenario -Name 'Send' -Body $send
    Add-ScenarioCase $scenario -Name 'Cleanup' -Body $fetchCleanup
    # 証拠の送信は -Only でも行う。片付けだけの時は足さない（X の server が終わった後でも片付けられる）。
    if ($onlyGiven -and $Only -cnotcontains 'Send' -and @($Only | Where-Object { $_ -cne 'Cleanup' }).Count -gt 0) { $Only = @($Only) + 'Send' }
    if ($Checkout) { $checkoutRoots.Y = $Checkout }
}

$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[$($scenario.Name)] done (run id $RunId): $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
