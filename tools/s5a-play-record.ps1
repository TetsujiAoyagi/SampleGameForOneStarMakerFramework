<#
.SYNOPSIS
    S5-a（Play の record が確かめた事だけを言う）の実 Editor の検証 R1・R2 を 1 つの Editor の process で走らせる。
.DESCRIPTION
    動作確認（Phase B の後）と判定 C の実行担当が呼ぶ driver。実機の検証の基盤（tools/Harness/Scenario.psm1）の上の scenario `s5a` で、
    検証用の checkout E の窓のある Editor を 1 つ起動し、HANDOFF docs/handoff/PLAY_RECORD_TRUTH.md §5.3 の順で R1 → R2 を行う。
    checkout の用意と事前確認、process の起動と終了の確認、Editor の adapter、run の root と証拠の置き場は基盤が持つ。この file が持つのは
    S5-a に固有の物だけ: case の列、eval の code、保存する証拠。

    R1 reload の後の引き取り（Domain Reload 無効、この project の既定）: 押下が残す record と同じ形（state Planned、observing、
       enteredPlayTime 0、RunPurpose spring-full・経路 Source）を SessionState に書いて RequestScriptReload → domain の初期化を待つ →
       Editor が idle になり record の観測が閉じるのを待って読む → 無関係な Error を 1 行出す → record をもう一度読む。
    R2 Domain Reload が有効な Play: EditorSettings.enterPlayModeOptions を None（domain と Scene を reload する）にし、経路 Source で EnterPlaymode を 1 回送る →
       移行の間は eval を送らず、Editor の log で record の 1 行（EnteredPlay・StartupFailed・NotEntered）を待つ → 起動の観測の窓の後に
       record と isPlaying を読む → ExitPlaymode の後に record を読む → 設定を元の値に戻す。

    Unity Search の起動の索引（domain の reload ごとに予約される SearchInit.IndexationOnStartup）は、Search の database の無い検証用の
    checkout で Exception を出し、R2 の Play の起動の観測の窓に入る（2026-12-15、S5-a の動作確認の 2 回目）。検証の環境の側で塞ぐため、
    Editor を起動する前に ignore される unity/UserSettings/Search.settings を管理する file にして indexOnEditorStartup = false を書き、
    Editor の終了の後に元へ戻す。製品の Error の数え方は変えない。

    EditorSettings.asset は tracked の file なので、基盤の管理する file（ignore される file に限る）にはできない。設定はこの case の finally で
    eval で元の値に戻し、Unity が file を書き換えていても、Editor の終了を確かめた後の基盤の復元（tracked の file を HEAD へ戻す）が戻す。
    終了 stall や中断で finally が走らなくても、終了を確かめた case の後は基盤が戻し、確かめられなければ基盤が checkout を隔離する。

    この driver は合否を判定しない。照合は判定の担当が保存された原記録で HANDOFF §5.3 の期待のとおりに行う。
    exit 0 は基盤の操作が全て通り、選んだ case が最後まで走ったことだけを示す。
.PARAMETER RunId
    run の id（英数字と間の . _ -、32 文字まで）。
.PARAMETER Only
    走らせる case（R1-R2 の 1 つだけ）。
.PARAMETER DryRun
    Unity を起動しない。checkout が既に用意されている時だけ使える。
.PARAMETER Commit
    対象の commit（implementation head）。省くと driver のある checkout の HEAD になるので、判定 C では省かない。
.PARAMETER ERoot
    checkout E（登録した検証用の checkout）。省けば基盤が用意する（<主の worktree の親>\osm-v\s5a-E）。
.PARAMETER CheckStateView
    S5-c1 の GameView 描画観測（R3）を R2 に足す。
.PARAMETER CheckHostEntry
    S5-b（docs/handoff/PLAY_ENTRY_HOST_SEAM.md §5）の接続確認を R2 に足す。R2 の入場の前に保存値を all-full / Built にして読み戻し、
    窓と同じ選択の callback で spring-full / Source を保存して既定値の補完なしで読み、窓の Verify の予約の callback に build しない spy を渡して、
    実 delayCall の後に spy の宣言名と呼出し回数・ledger の不変を読む。再設定せずに R2 の実 Play へ進み、record の policy と保存値を比べる。
    保存値は finally で元の値（未設定を含む）へ戻す。省けば従来の R2（入口の設定を reflection で直接置く）。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RunId,
    [string[]]$Only = @(),
    [switch]$DryRun,
    [string]$Commit = '',
    [string]$ERoot = '',
    [switch]$CheckHostEntry,
    [switch]$CheckStateView
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')

$recordKey = 'OSM.PlayEntry.Record.v1'
$searchSettings = 'unity/UserSettings/Search.settings'
$searchSettingsContent = "indexOnEditorStartup = false`n"

# ─── eval の code（SessionState、EditorApplication、EditorSettings と、入口の設定の internal の口の reflection だけ） ───

$readRecord = "return UnityEditor.SessionState.GetString(`"$recordKey`", `"`");"
$eraseRecord = "UnityEditor.SessionState.EraseString(`"$recordKey`"); return `"erased`";"
$readEditorState = 'return UnityEditor.EditorApplication.isPlaying + "|" + UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode + "|" + UnityEditor.EditorApplication.isCompiling;'
# 入口の押下が残す record と同じ形（PlayEntryRecord.BeginPlanned が経路 Source の介入で書く欄。書かない欄は型の既定値）。
$syntheticPress = @"
UnityEditor.SessionState.SetString("$recordKey", @"{""policy"":{""runPurpose"":""spring-full"",""route"":""Source"",""action"":""Intervene"",""rule"":""SourceRoute"",""reason"":""s5a R1 synthetic press""},""record"":{""state"":""Planned"",""effectiveMode"":""addressables"",""initializer"":""unknown"",""enteredPlayTime"":0.0,""observing"":true}}");
UnityEditor.EditorUtility.RequestScriptReload();
return "requested";
"@
$readPlaySettings = 'return UnityEditor.EditorSettings.enterPlayModeOptionsEnabled + "|" + (int)UnityEditor.EditorSettings.enterPlayModeOptions;'
function Get-PlaySettingsCode([bool]$Enabled, [int]$Options) {
    return "UnityEditor.EditorSettings.enterPlayModeOptionsEnabled = $($Enabled.ToString().ToLowerInvariant()); UnityEditor.EditorSettings.enterPlayModeOptions = (UnityEditor.EnterPlayModeOptions)$Options; return `"set`";"
}
function Get-EntrySettingsCode([string]$Route) {
    return @"
var t = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntrySettings, SampleGame.DependOnAll.Editor");
var r = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryRoute, SampleGame.DependOnAll.Editor");
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
t.GetProperty("RunPurpose", f).SetValue(null, "spring-full");
t.GetProperty("Route", f).SetValue(null, System.Enum.Parse(r, "$Route"));
return t.GetProperty("RunPurpose", f).GetValue(null) + "|" + t.GetProperty("Route", f).GetValue(null);
"@
}

# ─── -CheckHostEntry（S5-b）: 窓の選択と Verify の予約の callback を reflection で呼ぶ ───

$spyKey = 's5b.CheckHostEntry.VerifyCalls'
$readEntryKeys = 'return (UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.RunPurpose") ?? "<unset>") + "|" + (UnityEditor.EditorUserSettings.GetConfigValue("OSM.PlayEntry.Route") ?? "<unset>");'
function Get-WriteEntryKeysCode([string]$Purpose, [string]$Route) {
    $values = @($Purpose, $Route) | ForEach-Object { if ($_ -ceq '<unset>') { 'null' } else { "`"$_`"" } }
    return "UnityEditor.EditorUserSettings.SetConfigValue(`"OSM.PlayEntry.RunPurpose`", $($values[0])); UnityEditor.EditorUserSettings.SetConfigValue(`"OSM.PlayEntry.Route`", $($values[1])); $readEntryKeys"
}
$selectByWindow = @"
var w = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryWindow, SampleGame.DependOnAll.Editor");
var r = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryRoute, SampleGame.DependOnAll.Editor");
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
w.GetMethod("SelectRunPurpose", f).Invoke(null, new object[] { "spring-full" });
w.GetMethod("SelectRoute", f).Invoke(null, new object[] { System.Enum.Parse(r, "Source") });
$readEntryKeys
"@
# 製品の予約の口の Verify だけを、宣言名を SessionState に足して PlayRequested を返す spy に替える（build・ledger に触れない）。
$reserveVerify = @"
var f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var i = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var res = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryVerifyReservation, SampleGame.DependOnAll.Editor");
var win = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryWindow, SampleGame.DependOnAll.Editor");
var outcome = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.VerifyPlayOutcome, SampleGame.DependOnAll.Editor");
var ports = res.GetMethod("ProductPorts", f).Invoke(null, null);
var verify = ports.GetType().GetProperty("Verify", i);
var declaration = verify.PropertyType.GetGenericArguments()[0];
var p = System.Linq.Expressions.Expression.Parameter(declaration, "d");
var ss = typeof(UnityEditor.SessionState);
var key = System.Linq.Expressions.Expression.Constant("$spyKey");
var body = System.Linq.Expressions.Expression.Block(
    System.Linq.Expressions.Expression.Call(ss.GetMethod("SetString"), key, System.Linq.Expressions.Expression.Call(typeof(string).GetMethod("Concat", new[] { typeof(string), typeof(string), typeof(string) }),
        System.Linq.Expressions.Expression.Call(ss.GetMethod("GetString"), key, System.Linq.Expressions.Expression.Constant("")), System.Linq.Expressions.Expression.Property(p, "Name"), System.Linq.Expressions.Expression.Constant(";"))),
    System.Linq.Expressions.Expression.Call(typeof(System.Threading.Tasks.Task).GetMethod("FromResult").MakeGenericMethod(outcome), System.Linq.Expressions.Expression.Call(outcome.GetMethod("PlayRequested", f))));
verify.SetValue(ports, System.Linq.Expressions.Expression.Lambda(verify.PropertyType, body, p).Compile());
UnityEditor.SessionState.EraseString("$spyKey");
var reason = win.GetMethod("RequestVerify", f).Invoke(null, new object[] { "spring-full", ports });
return "reason=" + (reason ?? "<none>") + "|ledger=" + UnityEditor.SessionState.GetString("OSM.ContentDelivery.PlayBridge.v1", "");
"@
# 窓のない・非フォーカスの Editor では delayCall の tick が来ない（references/editor-eval-facts.md「eval と main thread」、2026-12-17 の動作確認で
# 予約が 60 秒解けなかった）。押下の後の OnGUI の抜けに当たる Unity 自身の delayCall の配り（Internal_CallDelayFunctions）を 1 回呼び、
# 積まれた実の delayCall（製品の予約の再確認）を main thread で走らせる。製品の予約の口と spy は変えない。
$runDelayCalls = @"
typeof(UnityEditor.EditorApplication).GetMethod("Internal_CallDelayFunctions", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
return "dispatched";
"@
$readVerifySpy = @"
var res = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayEntryVerifyReservation, SampleGame.DependOnAll.Editor");
var shared = res.GetProperty("Shared", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
return "calls=" + UnityEditor.SessionState.GetString("$spyKey", "") + "|reserved=" + res.GetProperty("IsReserved", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(shared)
    + "|ledger=" + UnityEditor.SessionState.GetString("OSM.ContentDelivery.PlayBridge.v1", "");
"@

function Invoke-HostEntryCheck([psobject]$Context, [psobject]$Session, [System.Collections.IDictionary]$R2) {
    # 初期値 all-full / Built → 窓の callback で spring-full / Source → Verify の予約（実 delayCall の後に spy を読む）。
    $R2.hostEntry = [ordered]@{ initial="$(Read-ScenarioEditor $Context $Session -Code (Get-WriteEntryKeysCode 'all-full' 'Built'))" }
    $R2.hostEntry.selected = "$(Read-ScenarioEditor $Context $Session -Code $selectByWindow)"
    $R2.hostEntry.reserve = "$(Read-ScenarioEditor $Context $Session -Code $reserveVerify)"
    $R2.hostEntry.spyBeforeDispatch = "$(Read-ScenarioEditor $Context $Session -Code $readVerifySpy)"
    $R2.hostEntry.dispatch = "$(Read-ScenarioEditor $Context $Session -Code $runDelayCalls)"
    $R2.hostEntry.spy = "$(Wait-ScenarioEditor $Context $Session -Code $readVerifySpy -QuietMs 3000 -TimeoutMs 60000 -Until { param($value) "$value" -match 'reserved=False' })"
    $R2.hostEntry.keysBeforePlay = "$(Read-ScenarioEditor $Context $Session -Code $readEntryKeys)"
}

# ─── Editor の log（Play への移行と reload の間は eval を送らずに log を読む） ───

# 判定の担当は基盤が保存した Editor の log の原本で確かめ、ここの抜き出しは読みの補助。
$logPattern = '^(Reloading assemblies.*|\[ContentAcquire\] domain initialized.*|\[PlayEntry\] .*|\[s5a\].*|Entering Playmode.*|Exiting Playmode.*|.*Native Crash Reporting.*|.*Crash!!!.*)$'
$recordLinePattern = '^\[PlayEntry\] policy: .*\| record: state=(EnteredPlay|StartupFailed|NotEntered)\b.*$'

function Get-LogLength([psobject]$Session) {
    if ($Session.DryRun -or -not (Test-Path -LiteralPath $Session.LogPath)) { return 0L }
    return (Get-Item -LiteralPath $Session.LogPath).Length
}

function Read-LogFrom([psobject]$Session, [long]$Offset) {
    $stream = [IO.FileStream]::new($Session.LogPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try {
        [void]$stream.Seek([Math]::Min($Offset, $stream.Length), [IO.SeekOrigin]::Begin)
        return [IO.StreamReader]::new($stream).ReadToEnd()
    }
    finally { $stream.Dispose() }
}

function Get-LogExcerpt([psobject]$Session, [long]$Offset) {
    # Offset（bytes）の後の、logPattern に合う行。
    if ($Session.DryRun -or -not (Test-Path -LiteralPath $Session.LogPath)) { return [ordered]@{ offset=$Offset; lines=@() } }
    $regex = [regex]::new($logPattern)
    $lines = @((Read-LogFrom $Session $Offset).Split("`n") | ForEach-Object { $_.TrimEnd("`r") } | Where-Object { $regex.IsMatch($_) })
    return [ordered]@{ offset=$Offset; lines=$lines }
}

function Wait-LogPattern([psobject]$Session, [long]$Offset, [string]$Pattern, [int]$TimeoutMs) {
    # Offset の後に Pattern に合う行が出るまで待つ。Editor の process が終わったら（crash など）期限まで待たずに抜ける。
    $result = [ordered]@{ line=$null; editorExited=$false; timedOut=$false; startedUtc=[DateTime]::UtcNow.ToString('o'); endedUtc='' }
    if ($Session.DryRun) { return $result }
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    while ($true) {
        $exited = $null -ne $Session.Handle -and $Session.Handle.WaitForExit(0)
        $match = [regex]::Match((Read-LogFrom $Session $Offset), $Pattern, [Text.RegularExpressions.RegexOptions]::Multiline)
        if ($match.Success) { $result.line = $match.Value.TrimEnd("`r"); break }
        # 終わりを見てから読んだ log にも無ければ、もう出ない。
        if ($exited) { $result.editorExited = $true; break }
        if ([DateTime]::UtcNow -ge $deadline) { $result.timedOut = $true; break }
        Start-Sleep -Milliseconds 2000
    }
    $result.endedUtc = [DateTime]::UtcNow.ToString('o')
    return $result
}

function Save-Json([psobject]$Context, [string]$Name, [object]$Value) {
    return Save-ScenarioArtifact $Context -Name $Name -Content (ConvertTo-Json -InputObject $Value -Depth 6)
}

function Invoke-R1([psobject]$Context, [psobject]$Session) {
    $r1 = [ordered]@{ step='R1' }
    [void](Send-ScenarioEditor $Context $Session -Code $eraseRecord)
    $offset = Get-LogLength $Session
    $r1.offset = $offset
    $sent = Send-ScenarioEditor $Context $Session -Code $syntheticPress
    $r1.send = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)" }
    if ($Context.DryRun) { return $r1 }
    try {
        $r1.reloadLine = Wait-LogPattern $Session $offset '^Reloading assemblies.*$' 300000
        $r1.domainInitialized = Wait-LogPattern $Session $offset '^\[ContentAcquire\] domain initialized.*$' 180000
        # Editor が idle になった後の最初の tick で観測が閉じる。閉じた record（observing が false）になるまで読み直す。
        $r1.record1 = "$(Wait-ScenarioEditor $Context $Session -Code $readRecord -QuietMs 3000 -TimeoutMs 120000 -Until { param($value) "$value" -match '"observing":false' })"
        $r1.editorState1 = "$(Read-ScenarioEditor $Context $Session -Code $readEditorState)"
        [void](Save-ScenarioArtifact $Context -Name 'r1-record-1.json' -Content $r1.record1)
        $logged = Send-ScenarioEditor $Context $Session -Code 'UnityEngine.Debug.LogError("[s5a] unrelated error"); return "logged";'
        $r1.unrelatedError = [ordered]@{ answered=[bool]$logged.Answered; value="$($logged.Value)" }
        $r1.record2 = "$(Read-ScenarioEditor $Context $Session -Code $readRecord)"
        [void](Save-ScenarioArtifact $Context -Name 'r1-record-2.json' -Content $r1.record2)
    }
    catch { $r1.failure = "$_" }
    finally {
        $r1.log = Get-LogExcerpt $Session $offset
        $r1.recordLines = @($r1.log.lines | Where-Object { $_ -match '^\[PlayEntry\] policy: ' })
        [void](Save-Json $Context 'r1.json' $r1)
    }
    return $r1
}

$prepareGameView = @'
if (!UnityEditor.EditorApplication.ExecuteMenuItem("Window/General/Game")) return "menu failed";
var window = UnityEditor.EditorWindow.focusedWindow;
return window == null ? "no focused window" : window.GetType().FullName;
'@
$readStateView = @'
var type = System.Type.GetType("SampleGame.DependOnAll.Editor.Build.PlayStateGameView, SampleGame.DependOnAll.Editor", true);
var rows = (string)type.GetMethod("ReadObservationJson", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
var record = UnityEditor.SessionState.GetString("OSM.PlayEntry.Record.v1", "");
return rows.Substring(0, rows.Length - 1) + ",\"recordInPlay\":" + (record.Length == 0 ? "null" : record) + "}";
'@

function Read-StateViewSample([psobject]$Context, [psobject]$Session, [string]$PreviousDomain = '') {
    $sample = [ordered]@{ latest=$null }
    try {
        $observe = {
            param($value)
            try { $observed = ConvertFrom-Json "$value" -ErrorAction Stop }
            catch { return $false }
            if ($null -eq $observed -or $null -eq $observed.PSObject.Properties['completed']) { return $false }
            if ($PreviousDomain -and $observed.domainId -ceq $PreviousDomain) { return $false }
            $sample.latest = $observed
            return $observed.completed -gt 0
        }.GetNewClosure()
        [void](Wait-ScenarioEditor $Context $Session -Code $readStateView -TimeoutMs 30000 -Until $observe)
    }
    catch { $sample.waitError = "$_" }
    if ($null -eq $sample.latest) { $sample.failure = 'No valid GameView observation was retrieved.' }
    return $sample
}

function Invoke-R2([psobject]$Context, [psobject]$Session) {
    $r2 = [ordered]@{ step='R2' }
    $r2.settingsBefore = "$(Read-ScenarioEditor $Context $Session -Code $readPlaySettings)"
    if ($Context.DryRun) { return $r2 }
    $parts = $r2.settingsBefore.Split('|')
    $originalEnabled = $parts[0] -ceq 'True'
    $originalOptions = [int]$parts[1]
    $offset = 0L
    $r3 = [ordered]@{ step='R3' }
    $entered = $false
    try {
        # Unity 6000.6 では enterPlayModeOptionsEnabled を false にしても読み戻しが True のままで、Play は「Reload Domain disabled」で入った
        # （2026-12-15、S5-a の動作確認の 1 回目）。domain の reload は options を None にして求める（Enabled は元の値のまま）。
        [void](Send-ScenarioEditor $Context $Session -Code (Get-PlaySettingsCode $originalEnabled 0))
        $r2.settingsDuring = "$(Read-ScenarioEditor $Context $Session -Code $readPlaySettings)"
        if ($CheckStateView -and -not $CheckHostEntry) {
            $r2.entryKeysOriginal = "$(Read-ScenarioEditor $Context $Session -Code $readEntryKeys)"
        }
        if ($CheckHostEntry) {
            # 読取でも書く Get-EntrySettingsCode は使わない（保存値は窓の callback が置いた物のまま Play に入る）。
            $r2.entryKeysOriginal = "$(Read-ScenarioEditor $Context $Session -Code $readEntryKeys)"
            Invoke-HostEntryCheck $Context $Session $r2
        }
        else {
            [void](Send-ScenarioEditor $Context $Session -Code (Get-EntrySettingsCode 'Source'))
            $r2.entrySettings = "$(Read-ScenarioEditor $Context $Session -Code (Get-EntrySettingsCode 'Source'))"
        }
        [void](Send-ScenarioEditor $Context $Session -Code $eraseRecord)
        if ($CheckStateView) {
            $r3.gameView = "$(Read-ScenarioEditor $Context $Session -Code $prepareGameView)"
            if ($r3.gameView -cne 'UnityEditor.GameView') { throw "GameView is not the focused tab: $($r3.gameView)" }
        }
        $offset = Get-LogLength $Session
        $r2.offset = $offset
        # 移行の間は eval を送らない（移行の間の eval は Console に Error を残す）。
        $sent = Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.EnterPlaymode(); return "entering";'
        $entered = $true
        $r2.playSend = [ordered]@{ answered=[bool]$sent.Answered; value="$($sent.Value)" }
        $r2.recordLine = Wait-LogPattern $Session $offset $recordLinePattern 600000
        # 起動の観測の窓（15 秒）を過ぎてから読む。Domain Reload の後に eval が通るまでの時間は未確認なので、読み直しは期限まで続ける。
        $r2.recordInPlay = "$(Wait-ScenarioEditor $Context $Session -Code $readRecord -QuietMs 20000 -TimeoutMs 300000 -Until { param($value) "$value".Length -gt 0 })"
        $r2.editorStateInPlay = "$(Read-ScenarioEditor $Context $Session -Code $readEditorState)"
        [void](Save-ScenarioArtifact $Context -Name 'r2-record-play.json' -Content $r2.recordInPlay)
        if ($CheckStateView) {
            $r3.inPlay = Read-StateViewSample $Context $Session
            $r3.editorStateInPlay = $r2.editorStateInPlay
            $r3.recordInPlay = ConvertFrom-Json $r2.recordInPlay
            if ($r3.inPlay.latest -and $r3.inPlay.latest.completed -gt 0) {
                [void](Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorUtility.RequestScriptReload(); return "requested";')
                $r3.afterReload = Read-StateViewSample $Context $Session $r3.inPlay.latest.domainId
            }
        }
        $exit = Send-ScenarioEditor $Context $Session -Code 'UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";'
        $r2.exitSend = [ordered]@{ answered=[bool]$exit.Answered; value="$($exit.Value)" }
        $r2.recordAfter = "$(Wait-ScenarioEditor $Context $Session -Code $readRecord -QuietMs 3000 -TimeoutMs 300000 -Until { param($value) "$value" -match '"observing":false' })"
        $r2.editorStateAfter = "$(Read-ScenarioEditor $Context $Session -Code $readEditorState)"
        $entered = $false
        if ($CheckStateView) {
            $r3.afterExit = ConvertFrom-Json (Read-ScenarioEditor $Context $Session -Code $readStateView)
            $r3.editorStateAfter = $r2.editorStateAfter
        }
        [void](Save-ScenarioArtifact $Context -Name 'r2-record-after.json' -Content $r2.recordAfter)
    }
    catch {
        $r2.failure = "$_"
        if ($CheckStateView) { $r3.failure = "$_" }
    }
    finally {
        try {
            if ($CheckStateView -and $entered) {
                [void](Send-ScenarioEditor $Context $Session -Code 'if (UnityEditor.EditorApplication.isPlaying) UnityEditor.EditorApplication.ExitPlaymode(); return "exiting";')
            }
            [void](Send-ScenarioEditor $Context $Session -Code (Get-PlaySettingsCode $originalEnabled $originalOptions))
            $r2.settingsRestored = "$(Read-ScenarioEditor $Context $Session -Code $readPlaySettings)"
        }
        catch { $r2.restoreFailure = "$_" }
        if (($CheckHostEntry -or $CheckStateView) -and $r2.Contains('entryKeysOriginal')) {
            try {
                $original = $r2.entryKeysOriginal.Split('|')
                $r2.entryKeysRestored = "$(Read-ScenarioEditor $Context $Session -Code (Get-WriteEntryKeysCode $original[0] $original[1]))"
                if ($CheckHostEntry -and $r2.Contains('hostEntry')) {
                    $policy = if ("$($r2['recordInPlay'])".Length -gt 0) { (ConvertFrom-Json $r2.recordInPlay).policy } else { $null }
                    $r2.hostEntry.recordPolicy = if ($policy) { "$($policy.runPurpose)|$($policy.route)" } else { '' }
                }
            }
            catch { $r2.entryRestoreFailure = "$_" }
        }
        $r2.log = Get-LogExcerpt $Session $offset
        $r2.recordLines = @($r2.log.lines | Where-Object { $_ -match '^\[PlayEntry\] policy: ' })
        [void](Save-Json $Context 'r2.json' $r2)
        if ($CheckStateView) { [void](Save-Json $Context 'r3.json' $r3) }
    }
    return $r2
}

$scenario = New-Scenario -Name 's5a' -Checkout 'E'

# R2 は R1 と同じ Editor の process で行う（§5.3）。case の終わりに基盤が Editor の終了を確かめてから checkout を戻すので、1 つの case にする。
Add-ScenarioCase $scenario -Name 'R1-R2' -Checkout 'E' -Body {
    param($context)
    # Unity Search は Editor の起動の時に設定を読むので、起動の前に書く。
    [void](Set-ScenarioFile $context -Checkout 'E' -Path $searchSettings -Content $searchSettingsContent)
    $session = Start-ScenarioEditor $context -KillOnTimeout
    $summary = [ordered]@{ case=$context.Case }
    try {
        $summary.r1 = Invoke-R1 $context $session
        $summary.r2 = Invoke-R2 $context $session
    }
    finally {
        $exit = Stop-ScenarioEditor $context $session
        $summary.editorExitCode = $exit.ExitCode
        $summary.editorForced = $exit.Forced
        [void](Reset-ScenarioFiles $context -Checkout 'E')
    }
    Write-ScenarioRecord $context @{ step='case'; r1Failure=$summary.r1['failure']; r2Failure=$summary.r2['failure'] }
    return @{ editorExitCode=$summary.editorExitCode; editorForced=$summary.editorForced }
}

$checkoutRoots = @{}
if ($ERoot) { $checkoutRoots.E = $ERoot }
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun -CheckoutRoots $checkoutRoots -Commit $Commit
if ($result.RunRoot) { Write-Host "[s5a] done: $(Join-Path $result.RunRoot 'driver.jsonl')" }
exit $result.ExitCode
