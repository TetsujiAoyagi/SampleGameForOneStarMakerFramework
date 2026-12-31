#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Build.Selection;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    /// <summary>取得の操作の外の世界。単体 test が差し替える 6 つの口。thread pool への切り替えは口にせず、launcher の固定の code に置く。</summary>
    internal sealed class ContentAcquirePorts
    {
        internal ContentAcquirePorts(Func<PlayRefusal?> editorBusyReason, Func<ContentAcquireSettings> loadSettings, Func<DateTime> utcNow,
            Action<ContentBaseSelectionEntry> saveSelection,
            Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, IProgress<ContentAcquisitionProgress>,
                CancellationToken, Task<ContentHeld<ContentAcquisitionResult>>> acquire,
            Func<Task, TimeSpan, bool>? waitForWorker = null,
            Func<ContentAcquireSettings, IReadOnlyList<IContentArtifactSource>>? artifactSources = null,
            Func<ContentUnitAcquisitionRequest, IContentArtifactSource, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore,
                IProgress<ContentUnitAcquisitionProgress>, CancellationToken, Task<ContentHeld<ContentUnitAcquisitionResult>>>? acquireUnits = null,
            Func<IReadOnlyList<IContentArtifactSource>, ContentCacheStore, ContentRevisionIndex, long, IReadOnlyList<string>, CancellationToken,
                Task<ContentUnitRecordsResult>>? storeUnitRecords = null,
            Func<ContentRetentionHost.Inputs, ContentRetentionDeclaration>? declareSelection = null)
        {
            DeclareSelection = declareSelection ?? (_ => new ContentRetentionDeclaration("Skipped", Array.Empty<string>()));
            EditorBusyReason = editorBusyReason;
            LoadSettings = loadSettings;
            UtcNow = utcNow;
            SaveSelection = saveSelection;
            Acquire = acquire;
            WaitForWorker = waitForWorker ?? WaitWithoutThrowing;
            ArtifactSources = artifactSources ?? ContentUnitAcquireStep.DefaultSources;
            AcquireUnits = acquireUnits ?? ((request, source, origins, store, progress, token) =>
                ContentUnitAcquisition.AcquireHeldAsync(request, source, origins, store, token, progress));
            StoreUnitRecords = storeUnitRecords ?? ContentUnitAcquisition.StoreUnitRecordsAsync;
        }

        /// <summary>
        /// 取得の本体だけを差し替えた複製（他の口は同じ物）。実機の検証が、製品の reload の前の取消の道を通したまま取得の途中に
        /// 止まる点を作るために使う。
        /// </summary>
        internal ContentAcquirePorts WithAcquire(Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore,
            IProgress<ContentAcquisitionProgress>, CancellationToken, Task<ContentHeld<ContentAcquisitionResult>>> acquire) =>
            new(EditorBusyReason, LoadSettings, UtcNow, SaveSelection, acquire, WaitForWorker, ArtifactSources, AcquireUnits, StoreUnitRecords, DeclareSelection);

        /// <summary>
        /// script の reload の直前の処理が、取り消した取得の worker の task の終わりを上限まで待つ口。上限までに終わったか（成功・
        /// <c>Faulted</c>・<c>Canceled</c> のどれでも真）を返し、投げない。main thread を塞ぐので、待つのは worker の task だけにする
        /// （main thread の続きを要る task を待つと止まる）。単体 test は偽を返す物に差し替えて、時刻を使わずに上限への到達を作る。
        /// </summary>
        internal Func<Task, TimeSpan, bool> WaitForWorker { get; }

        /// <summary>
        /// 既定の待ち方。<see cref="Task.Wait(TimeSpan)"/> は <c>Faulted</c>・<c>Canceled</c> の task で投げるので使わず、task の待ち
        /// handle だけを見る。
        /// </summary>
        internal static bool WaitWithoutThrowing(Task task, TimeSpan limit) =>
            task.IsCompleted || ((IAsyncResult)task).AsyncWaitHandle.WaitOne(limit);

        /// <summary>Play の間・Play への移行の間・compile の間なら理由。取得はこの時に始まらない（cache に触れない）。main thread で呼ぶ。</summary>
        internal Func<PlayRefusal?> EditorBusyReason { get; }
        /// <summary>取得の入力の設定。<see cref="ContentAcquireLauncher.Start()"/> の main thread の同期の区間で 1 回だけ呼ぶ。</summary>
        internal Func<ContentAcquireSettings> LoadSettings { get; }
        internal Func<DateTime> UtcNow { get; }
        internal Action<ContentBaseSelectionEntry> SaveSelection { get; }
        /// <summary>
        /// この checkout の選択の根の宣言（<see cref="ContentRetentionHost.DeclareSelection(ContentRetentionHost.Inputs)"/>）。取得の開始の snapshot と、
        /// 組を取れて選んだ base を保存した直後に main thread で呼ぶ。既定は何もしない（単体 test の cache に根を書かない）。製品の口だけが宣言する。
        /// </summary>
        internal Func<ContentRetentionHost.Inputs, ContentRetentionDeclaration> DeclareSelection { get; }
        /// <summary>
        /// 取得の本体（既定は保持つきの <see cref="ContentAcquisition.AcquireHeldAsync"/>）。thread pool の上（同期 context なし）で呼ばれる。
        /// 保持は完了の処理が選択の根の宣言の後に返す。
        /// </summary>
        internal Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, IProgress<ContentAcquisitionProgress>,
            CancellationToken, Task<ContentHeld<ContentAcquisitionResult>>> Acquire { get; }
        /// <summary>索引の source の列（取得元の設定と同じ順）。呼ぶたびに新しく作り、単位の段が終わる時に破棄する。thread pool の上で呼ばれる。</summary>
        internal Func<ContentAcquireSettings, IReadOnlyList<IContentArtifactSource>> ArtifactSources { get; }
        /// <summary>単位の組の取得（既定は進捗つきの保持つきの <see cref="ContentUnitAcquisition.AcquireHeldAsync"/>）。</summary>
        internal Func<ContentUnitAcquisitionRequest, IContentArtifactSource, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore,
            IProgress<ContentUnitAcquisitionProgress>, CancellationToken, Task<ContentHeld<ContentUnitAcquisitionResult>>> AcquireUnits { get; }
        /// <summary>
        /// 単位の記録の写しを置く（既定は <see cref="ContentUnitAcquisition.StoreUnitRecordsAsync"/>）。単位の段が組の取得の成功の後に 1 回呼ぶ。
        /// thread pool の上で呼ばれる。
        /// </summary>
        internal Func<IReadOnlyList<IContentArtifactSource>, ContentCacheStore, ContentRevisionIndex, long, IReadOnlyList<string>, CancellationToken,
            Task<ContentUnitRecordsResult>> StoreUnitRecords { get; }
    }

    /// <summary>取得の開始のたびに読む設定（Delivery 窓の cache root・budget、入口の RunPurpose、host の取得元の列とそれを決めた値）。</summary>
    internal sealed class ContentAcquireSettings
    {
        internal ContentAcquireSettings(string cacheRoot, long diskBudgetBytes, string runPurpose, string originRoot, string lanBaseUrl,
            IReadOnlyList<ContentAcquisitionOrigin> origins, string selectionPath, IReadOnlyList<string> notes, string pinPath = "",
            PlayEntryHost? host = null, string? supply = null)
        {
            Host = host;
            Supply = supply ?? runPurpose;
            CacheRoot = cacheRoot;
            DiskBudgetBytes = diskBudgetBytes;
            RunPurpose = runPurpose;
            OriginRoot = originRoot;
            LanBaseUrl = lanBaseUrl;
            Origins = origins;
            SelectionPath = selectionPath;
            Notes = notes;
            PinPath = pinPath;
        }

        internal string CacheRoot { get; }
        internal long DiskBudgetBytes { get; }
        internal string RunPurpose { get; }
        /// <summary>取得する共有ビルドの宣言の名前（別名を選ばなければ <see cref="RunPurpose"/> と同じ）。</summary>
        internal string Supply { get; }
        /// <summary>取得元の列を決めた値（手元の取得元の root）。合流の key に入る。</summary>
        internal string OriginRoot { get; }
        /// <summary>取得元の列を決めた値（LAN の URL。使わなければ空）。合流の key に入る。</summary>
        internal string LanBaseUrl { get; }
        internal IReadOnlyList<ContentAcquisitionOrigin> Origins { get; }
        internal string SelectionPath { get; }
        /// <summary>設定を既定に戻した理由など、結果の Warning に載せる注意。</summary>
        internal IReadOnlyList<string> Notes { get; }
        /// <summary>
        /// checkout の pin の file（<see cref="ContentPinFile"/>）。空なら読まない（pin なし）。製品の設定は既定の path を入れ、
        /// test は temp の path を渡すか空のまま（pin を使わない今の case）にする。
        /// </summary>
        internal string PinPath { get; }
        /// <summary>宣言を解決する登録（null は製品の登録）。設定を読んだ時の登録を、操作の間ずっと使う。</summary>
        internal PlayEntryHost? Host { get; }

        /// <summary>取得する共有ビルドだけを替えた写し。<paramref name="notes"/> は選ぶ時に飛ばした共有ビルドの理由。</summary>
        internal ContentAcquireSettings WithSupply(string supply, IReadOnlyList<string> notes) =>
            new(CacheRoot, DiskBudgetBytes, RunPurpose, OriginRoot, LanBaseUrl, Origins, SelectionPath, Notes.Concat(notes).ToArray(), PinPath, Host, supply);
    }

    /// <summary>
    /// 合流の key: 取得の結果を変えうる取得の入力の組（取得する共有ビルドの宣言、cache root、budget、取得元の列を決める値、その宣言と target の pin の読みの
    /// 結果）。id・信頼・順は host の固定なので、取得元の列は手元の root と LAN の URL で決まる。cache root は大小文字と末尾の区切りを
    /// 無視して比べる。pin は revision と digest（pin なしは両方空）で、違えば合流しない（pin の無い操作や別の pin の操作の結果を、
    /// pin を置いた取得の結果として返さない）。読めない pin は key を作る前に設定の読みの失敗になるので、key には現れない。
    /// </summary>
    internal sealed class ContentAcquireKey : IEquatable<ContentAcquireKey>
    {
        internal ContentAcquireKey(string runPurpose, string cacheRoot, long diskBudgetBytes, string originRoot, string lanBaseUrl,
            string pinRevision = "", string pinManifestSha256 = "")
        {
            RunPurpose = runPurpose;
            CacheRoot = ContentBaseSelection.NormalizeCacheRoot(cacheRoot);
            DiskBudgetBytes = diskBudgetBytes;
            OriginRoot = originRoot;
            LanBaseUrl = lanBaseUrl;
            PinRevision = pinRevision;
            PinManifestSha256 = pinManifestSha256;
        }

        internal string RunPurpose { get; }
        internal string CacheRoot { get; }
        internal long DiskBudgetBytes { get; }
        internal string OriginRoot { get; }
        internal string LanBaseUrl { get; }
        internal string PinRevision { get; }
        internal string PinManifestSha256 { get; }

        public bool Equals(ContentAcquireKey? other) =>
            other != null && string.Equals(RunPurpose, other.RunPurpose, StringComparison.Ordinal)
                          && string.Equals(CacheRoot, other.CacheRoot, StringComparison.OrdinalIgnoreCase)
                          && DiskBudgetBytes == other.DiskBudgetBytes
                          && string.Equals(OriginRoot, other.OriginRoot, StringComparison.Ordinal)
                          && string.Equals(LanBaseUrl, other.LanBaseUrl, StringComparison.Ordinal)
                          && string.Equals(PinRevision, other.PinRevision, StringComparison.Ordinal)
                          && string.Equals(PinManifestSha256, other.PinManifestSha256, StringComparison.Ordinal);

        public override bool Equals(object? obj) => Equals(obj as ContentAcquireKey);
        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(CacheRoot);
    }

    /// <summary>走っている取得がある時の、新しい要求の扱い。</summary>
    internal enum ContentAcquireAdmission { Start, Join, Reject }

    /// <summary>
    /// 取得の操作: 入口で選んである RunPurpose の宣言について、host の取得元の列から 1 件（checkout の pin の file にその宣言と target の
    /// pin があれば pin の組、無ければ head）を取得・検証・install し、選んだ base を
    /// 記録し、Play（経路 Built）が使う revision を確かめて結果の文を作る。利用者が始める 1 回の取得という 1 つの変更理由と寿命に属する。
    /// <para>
    /// 状態: 走っている操作 1 つと直近の結果と進捗の最新の値を static に持つ（Editor の process の間。domain reload で失われ、選んだ base の記録は残る）。
    /// <see cref="Start()"/> は main thread の同期の区間で設定を 1 回だけ読み、その snapshot から合流の key と要求と取得元の列を作る。
    /// 取得の本体（調停・install）は thread pool の上で走り、Editor の main thread を塞がない。結果の後の処理（選んだ base の記録、
    /// Play が使う revision の確かめ、Console）と、直近の結果を置くこと・走っていないにすることは main thread で、この順に行う
    /// （Play の入口は <see cref="IsRunning"/> を見て、走っている間は候補を検証せずに拒否する）。
    /// 結果は窓の文と Console の 1 行で示し、dialog を出さない。
    /// </para>
    /// <para>
    /// 走っている間の 2 つ目の <see cref="Start()"/>: 取得の入力が同じなら合流して走っている操作の番号を返し（取得元への取得は 1 回）、
    /// 違えば新しい番号で拒否する（走っている操作は古い設定のまま続く）。取消は操作の全体に効く。
    /// eval からは <see cref="Start()"/> の操作の番号と、<see cref="LastResultJson"/> の <c>operation</c> で今回の操作を結び付けて読む。
    /// </para>
    /// <para>
    /// script の reload（domain の unload）は取得の終わりを待たない: reload の直前の callback が、その domain の受け付けを閉じ、走っている
    /// 操作を取り消し、worker の task の終わりを上限（<see cref="ReloadWaitLimit"/>）まで待ち、その操作の結果を中断の理由つきで保存する。
    /// 取得は reload をまたいで続かず、reload の後に自動で始め直さない（窓と Play は利用者がもう一度押し、依頼は処理中の file が戻って
    /// 処理し直される）。上限は callback が main thread を返すまでの最長で、reload 全体の上限ではない（取消を見ない区間の worker が
    /// 止まるまで Unity が reload を待つ）。
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    internal static class ContentAcquireLauncher
    {
        private const string LogPrefix = "[ContentAcquire] ";
        private const int RootSchemaVersion = 2;

        /// <summary>reload の直前の取消で止まった操作の結果の理由（利用者向けの文。制御は <see cref="ContentAcquireOutcome.interruption"/> で行う）。</summary>
        internal const string ReloadCanceledReason =
            "Canceled because scripts were reloaded (code unload) during the acquisition. It does not resume by itself; acquire again.";

        /// <summary>reload の直前の取消の後、上限までに worker が止まらなかった操作の結果の理由。</summary>
        internal const string ReloadUnstoppedReason =
            "Canceled because scripts were reloaded (code unload), but the acquisition did not stop within the 5-second wait before the reload; "
            + "the reload itself waits until it stops. Nothing from it is used; acquire again.";

        /// <summary>reload の直前の callback が受け付けを閉じた後の開始の拒否の理由（同じ domain の中では再び受け付けない）。</summary>
        internal const string ReloadAdmissionClosedReason = "Scripts are being reloaded; acquisition can start again after the reload.";

        /// <summary>reload の直前の callback が取り消した worker の task の終わりを待つ上限（reload 全体の上限ではない）。</summary>
        internal static readonly TimeSpan ReloadWaitLimit = TimeSpan.FromSeconds(5);

        private static int _operation;
        private static RunningOperation? _running;
        private static ContentAcquireOutcome? _last;
        // reload の直前の callback が最初に立てる。寿命は domain（新しい domain では static の初期値で開いている）。立った後の
        // Start は設定を読まずに Deferred を返す: 上限を超えた worker が cache の lock を持ちうるので、同じ domain の中で再び受け付けると
        // その lock と取り合い、reload が始まった世代から新しい取得を始める理由も無い。
        private static bool _admissionClosed;
        private static readonly object ProgressGate = new();
        private static ContentAcquireProgressView _progress = new();

        // domain の始まり（Editor の起動と各 reload）の 1 行と、reload の直前の callback の購読（domain ごとに 1 回）。実機の検証は、
        // この行と取得の start・reload・end の行の順で、reload が取得の終わりを待たなかったかを読む。Unity 自身の行は版で変わるので
        // この行の代わりにしない。
        static ContentAcquireLauncher()
        {
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReloadEvent;
            Debug.Log(LogPrefix + "domain initialized");
        }

        /// <summary>
        /// 走っている操作の状態（domain の static。操作と同じ寿命）。reload の直前の callback が使う口は、操作を始めた時の
        /// <see cref="Ports"/> のもの（後の Start の ports で混ぜない）。
        /// </summary>
        private sealed class RunningOperation
        {
            internal RunningOperation(int operation, string operationId, string trigger, Snapshot snapshot, ContentAcquirePorts ports,
                CancellationTokenSource cancellation, string startedUtc)
            {
                Operation = operation;
                OperationId = operationId;
                Trigger = trigger;
                Snapshot = snapshot;
                Ports = ports;
                Cancellation = cancellation;
                StartedUtc = startedUtc;
            }

            internal int Operation { get; }
            internal string OperationId { get; }
            internal string Trigger { get; }
            internal Snapshot Snapshot { get; }
            internal ContentAcquirePorts Ports { get; }
            internal CancellationTokenSource Cancellation { get; }
            internal string StartedUtc { get; }
            /// <summary>取得の本体（thread pool の上）。<see cref="Start(ContentAcquirePorts, string)"/> の同期の区間の中で入る。</summary>
            internal Task<ContentAcquireWork> Worker { get; set; } = null!;
        }

        /// <summary>id ごとの結果の保存先。単体 test は既定（<see cref="SessionState"/>）のまま使う。</summary>
        internal static ContentAcquireOutcomes Outcomes => ContentAcquireOutcomes.Session;

        public static bool IsRunning => _running != null;

        /// <summary>走っている操作の id（走っていなければ空）。</summary>
        internal static string RunningOperationId => _running?.OperationId ?? string.Empty;

        /// <summary>この domain の受け付けが reload の直前の callback で閉じたか。</summary>
        internal static bool AdmissionClosed => _admissionClosed;

        /// <summary>id の操作の結果（直近 <see cref="ContentAcquireOutcomes.Capacity"/> 件の範囲）。走っている・無い・押し出された時は偽。</summary>
        internal static bool TryGetOutcome(string operationId, out ContentAcquireOutcome outcome) => Outcomes.TryGet(operationId, out outcome);

        /// <summary>直近の結果の操作の番号（まだ無ければ 0）。</summary>
        public static int LastOperation => _last?.operation ?? 0;

        /// <summary>直近の結果の JSON（まだ無ければ空）。</summary>
        public static string LastResultJson => _last == null ? string.Empty : JsonUtility.ToJson(_last, true);

        /// <summary>
        /// 進捗の最新の値の JSON（欄は <c>operation</c>・<c>originId</c>・<c>deliveredBytes</c>・<c>totalBytes</c>）。新しい操作の始めに
        /// <c>operation</c> をその番号にし、bytes を 0 に戻す。取得の thread が更新するので、どの thread から読んでもよい。
        /// </summary>
        public static string ProgressJson
        {
            get
            {
                lock (ProgressGate) return JsonUtility.ToJson(_progress, true);
            }
        }

        internal static ContentAcquireOutcome? LastResult => _last;

        internal static ContentAcquireProgressView Progress
        {
            get
            {
                lock (ProgressGate)
                    return new ContentAcquireProgressView
                    {
                        operation = _progress.operation, originId = _progress.originId,
                        deliveredBytes = _progress.deliveredBytes, totalBytes = _progress.totalBytes,
                        unit = _progress.unit, unitPosition = _progress.unitPosition, unitCount = _progress.unitCount,
                        unitDeliveredBytes = _progress.unitDeliveredBytes, unitTotalBytes = _progress.unitTotalBytes,
                    };
            }
        }

        /// <summary>取得を始め、この Editor の process の中で 1 ずつ増える操作の番号を返す。拒否した時も番号と理由を直近の結果に残す。
        /// 走っている取得と同じ取得の入力なら、その操作の番号を返す（合流）。</summary>
        public static int Start() => Start(DefaultPorts());

        public static void Cancel() => _running?.Cancellation.Cancel();

        internal static bool Cancel(string operationId)
        {
            var running = _running;
            if (running == null || !string.Equals(running.OperationId, operationId, StringComparison.Ordinal)) return false;
            if (!running.Cancellation.IsCancellationRequested) running.Cancellation.Cancel();
            return true;
        }

        /// <summary>
        /// 走っている操作の key と要求の key から、新しく始めるか・合流するか・拒否するかを決める（Unity の API を呼ばない）。
        /// </summary>
        internal static ContentAcquireAdmission Admit(ContentAcquireKey? running, ContentAcquireKey requested) =>
            running == null ? ContentAcquireAdmission.Start
            : running.Equals(requested) ? ContentAcquireAdmission.Join
            : ContentAcquireAdmission.Reject;

        /// <summary>
        /// 窓のボタンと eval の口（きっかけ <see cref="ContentAcquireTriggers.Manual"/>）。始まらなかった時も新しい番号を使い、直近の結果に
        /// <c>Rejected</c>（Editor が忙しい、入力が違う操作が走っている）か <c>Failed</c>（設定の読みが投げた）を残す。
        /// </summary>
        internal static int Start(ContentAcquirePorts ports)
        {
            var start = Start(ports, ContentAcquireTriggers.Manual);
            switch (start.Kind)
            {
                case ContentAcquireStartKind.Deferred: return Unstarted(ports, "Rejected", start.Refusal!);
                case ContentAcquireStartKind.Refused: return Unstarted(ports, "Failed", start.Refusal!);
                default: return start.Operation;
            }
        }

        /// <summary>製品の口できっかけの取得を始める（Play の入口と依頼の処理が呼ぶ）。</summary>
        internal static ContentAcquireStart Start(string trigger) => Start(DefaultPorts(), trigger);

        /// <summary>
        /// きっかけの取得の開始。合流するか・待つか・始めるかは <see cref="Admit"/> だけが決め、ここはその答えと Editor の忙しさと
        /// 設定の読みの成否を始まり方に写す。<see cref="ContentAcquireStartKind.Deferred"/>・<see cref="ContentAcquireStartKind.Refused"/>
        /// は番号を使わず直近の結果を変えない（窓の直近の結果を入口や依頼の拒否で上書きしない）。reload の直前の callback が受け付けを
        /// 閉じた後は、設定を読まずに待つべき id の無い Deferred を返す。
        /// </summary>
        internal static ContentAcquireStart Start(ContentAcquirePorts ports, string trigger)
        {
            // (0) reload が始まった domain では始めない（理由は _admissionClosed）。設定も Editor の状態も読まない。
            if (_admissionClosed) return NotStarted(trigger, ContentAcquireStartKind.Deferred, string.Empty, PlayRefusal.Create(PlayRefusalCode.ReloadInProgress, ReloadAdmissionClosedReason));
            // (1) 走っていない時は、設定を読む前に Editor の状態を見る（Play・移行・compile の間は cache に触れない）。
            if (!IsRunning)
            {
                var busy = ports.EditorBusyReason();
                if (busy != null) return NotStarted(trigger, ContentAcquireStartKind.Deferred, string.Empty, busy);
            }
            // (2) 設定の読みと要求の作りはここで 1 回だけ（worker は読み直さない）。投げても外へ出さない。
            Snapshot snapshot;
            try { snapshot = TakeSnapshot(ports, declare: true); }
            catch (Exception ex) { return NotStarted(trigger, ContentAcquireStartKind.Refused, string.Empty,
                    PlayRefusal.FromException(ex) ?? PlayRefusal.Create(PlayRefusalCode.AcquireSettingsUnknown, ex.Message)); }
            // (3) 走っている操作の状態・取消・snapshot は、後の Start の成否に依らず変えない。
            var running = _running;
            switch (Admit(running?.Snapshot.Key, snapshot.Key))
            {
                case ContentAcquireAdmission.Join:
                    Debug.Log(LogPrefix + "#" + running!.Operation + " joined by a request with the same settings (" + trigger + ").");
                    return new ContentAcquireStart(ContentAcquireStartKind.Joined, running.Operation, running.OperationId, string.Empty, string.Empty,
                        running.Trigger);
                case ContentAcquireAdmission.Reject:
                    return NotStarted(trigger, ContentAcquireStartKind.Deferred, running!.OperationId,
                        PlayRefusal.Create(PlayRefusalCode.OtherAcquisitionRunning, "Another acquisition with different settings (declaration, cache root, budget, origins or pin) is running; "
                        + "it continues with its settings. Cancel it or wait for it to finish."));
            }
            var operation = ++_operation;
            var operationId = Guid.NewGuid().ToString("N");
            lock (ProgressGate) _progress = new ContentAcquireProgressView { operation = operation };
            var op = new RunningOperation(operation, operationId, trigger, snapshot, ports, new CancellationTokenSource(),
                ports.UtcNow().ToString("O"));
            _running = op;
            // worker の task は最初の await より前（この同期の区間の中）に走っている操作の欄へ入れる。reload の直前の callback が待つのはこれ。
            op.Worker = StartWorker(op);
            Running = RunAndStore(op);
            return new ContentAcquireStart(ContentAcquireStartKind.Started, operation, operationId, string.Empty, string.Empty, trigger);
        }

        private static ContentAcquireStart NotStarted(string trigger, ContentAcquireStartKind kind, string waitFor, PlayRefusal refusal)
        {
            Debug.Log(LogPrefix + trigger + " " + (kind == ContentAcquireStartKind.Deferred ? "deferred" : "refused") + ": " + refusal.ForDisplay());
            return new ContentAcquireStart(kind, waitFor, refusal);
        }

        // public の Start() の今の契約: 始まらなかった時も新しい番号を使い、直近の結果に残す。
        private static int Unstarted(ContentAcquirePorts ports, string state, PlayRefusal refusal)
        {
            var operation = ++_operation;
            var now = ports.UtcNow().ToString("O");
            _last = new ContentAcquireOutcome
            {
                operation = operation, trigger = ContentAcquireTriggers.Manual, state = state, startedUtc = now, finishedUtc = now,
            };
            _last.SetRefusal(refusal);
            Debug.Log(LogPrefix + "#" + operation + " end state=" + state + " " + refusal.ForDisplay());
            return operation;
        }

        /// <summary>
        /// id の操作の合流の key と今の設定の key が <see cref="Admit"/> で合流になるか（待っていた取得の後に設定が変わったかを入口が知る）。
        /// 操作の key が見つからない、今の設定の読みが投げた時は偽で、<paramref name="reason"/> に理由を返す。
        /// </summary>
        internal static bool SameInputsAsNow(string operationId, out string reason) => SameInputsAsNow(DefaultPorts(), operationId, out reason);

        internal static bool SameInputsAsNow(ContentAcquirePorts ports, string operationId, out string reason)
        {
            ContentAcquireKey? key = null;
            var running = _running;
            if (running != null && running.OperationId == operationId) key = running.Snapshot.Key;
            else if (TryGetOutcome(operationId, out var outcome))
                key = new ContentAcquireKey(outcome.keyRunPurpose, outcome.keyCacheRoot, outcome.keyDiskBudgetBytes, outcome.keyOriginRoot, outcome.keyLanBaseUrl,
                    outcome.keyPinRevision, outcome.keyPinManifestSha256);
            if (key == null)
            {
                reason = "The settings of acquisition " + operationId + " are not known.";
                return false;
            }
            Snapshot now;
            try { now = TakeSnapshot(ports); }
            catch (Exception ex)
            {
                reason = "The current settings could not be read: " + ex.Message;
                return false;
            }
            reason = string.Empty;
            return Admit(key, now.Key) == ContentAcquireAdmission.Join;
        }

        /// <summary>直近に始めた操作の task（例外を外へ出さない）。単体 test が終わりを待つための口。</summary>
        internal static Task Running { get; private set; } = Task.CompletedTask;

        /// <summary><see cref="Start(ContentAcquirePorts)"/> が main thread で 1 回読んだ設定と、そこから作った値。</summary>
        internal sealed class Snapshot
        {
            internal Snapshot(ContentAcquireSettings settings, BuildPurposeDeclaration declaration, BuildPurposeDeclaration runPurpose, ContentPinRead pin,
                ContentAcquisitionRequest request, ContentAcquireKey key, IReadOnlyList<string>? retentionWarnings = null)
            {
                RetentionWarnings = retentionWarnings ?? Array.Empty<string>();
                Settings = settings;
                Declaration = declaration;
                RunPurpose = runPurpose;
                Pin = pin;
                Request = request;
                Key = key;
            }

            internal ContentAcquireSettings Settings { get; }
            /// <summary>取得する共有ビルドの宣言（要求・key・pin・選んだ base の記録・結果の contentSet はこの名前）。</summary>
            internal BuildPurposeDeclaration Declaration { get; }
            /// <summary>この取得を使う利用目的の宣言（Play が使う revision の確かめの起動値だけに使う）。</summary>
            internal BuildPurposeDeclaration RunPurpose { get; }
            /// <summary>この操作が始めに読んだ pin（読めた物だけ。Play が使う revision の確かめにも同じ pin を使い、読み直さない）。</summary>
            internal ContentPinRead Pin { get; }
            internal ContentAcquisitionRequest Request { get; }
            internal ContentAcquireKey Key { get; }
            /// <summary>開始の時の選択の根の宣言が返した警告（予算の記録と設定の違い）。結果の Warning に載せる。</summary>
            internal IReadOnlyList<string> RetentionWarnings { get; }
        }

        // declare は取得の開始だけが真（入力の比べ直しは選択の評価ではないので、根を書かない）。
        private static Snapshot TakeSnapshot(ContentAcquirePorts ports, bool declare = false)
        {
            var settings = ports.LoadSettings();
            var host = settings.Host ?? PlayHostAccess.Default.Read().Require();
            var runPurpose = host.Find(settings.RunPurpose);
            var declaration = host.Find(settings.Supply);
            // pin の file は設定と同じ同期の区間で 1 回だけ読む（worker は読み直さない）。読めない pin は RequirePin が投げ、Start の
            // 設定の読みの失敗（Refused。public の Start() では Failed）になる: head へ黙って切り替えず、cache にも記録にも触れない。
            var pin = ContentPinFile.Read(settings.PinPath, declaration.Name, VerifyPlayLauncher.Target);
            if (pin.Problem.Length != 0) throw PlayRefusal.Create(PlayRefusalCode.PinUnreadable, pin.Problem).ToException();
            var request = new ContentAcquisitionRequest(declaration.Name, VerifyPlayLauncher.Target, RootSchemaVersion,
                settings.DiskBudgetBytes, pin.RequirePin());
            var key = new ContentAcquireKey(declaration.Name, settings.CacheRoot, settings.DiskBudgetBytes, settings.OriginRoot, settings.LanBaseUrl,
                pin.KeyRevision, pin.KeyManifestSha256);
            // 取得の開始も選択の評価: この checkout の選択の根を宣言する（pin は取得の前に書かれるので、まだ cache に無い revision を指しうる）。
            var declared = declare
                ? ports.DeclareSelection(new ContentRetentionHost.Inputs(settings.CacheRoot, declaration.Name, pin,
                    ContentBaseSelection.Read(settings.SelectionPath, settings.CacheRoot, declaration.Name, VerifyPlayLauncher.Target), settings.DiskBudgetBytes)).Warnings
                : Array.Empty<string>();
            return new Snapshot(settings, declaration, runPurpose, pin, request, key, declared);
        }

        // (i) worker を始めて task を返す。main thread の Start の同期の区間で呼ぶ。
        private static Task<ContentAcquireWork> StartWorker(RunningOperation op)
        {
            var settings = op.Snapshot.Settings;
            Debug.Log(LogPrefix + "#" + op.Operation + " start " + op.Snapshot.Declaration.Name +
                (ReferenceEquals(op.Snapshot.RunPurpose, op.Snapshot.Declaration) ? "" : " for " + op.Snapshot.RunPurpose.Name) + " cache=" + settings.CacheRoot);
            var progress = new LatestProgress(op.Operation);
            var unitProgress = new LatestUnitProgress(op.Operation);
            var token = op.Cancellation.Token;
            var ports = op.Ports;
            var request = op.Snapshot.Request;
            // 調停・install は thread pool の上で走らせる（同期 context を持ち込まない）。口が同期に投げても task の Faulted になる。
            // 単位の段（索引の探しと bootstrap の組の取得）も同じ worker の中で、きっかけに依らず同じ段を通る。
            return Task.Run(() => ContentUnitAcquireStep.RunAsync(ports, settings, request, progress, unitProgress, token));
        }

        // 通常の続き: (i) を await し、(ii) と Finish を main thread で呼ぶ。
        private static async Task RunAndStore(RunningOperation op)
        {
            ContentAcquireOutcome outcome;
            ContentAcquireWork? result = null;
            try
            {
                try { result = await op.Worker; }
                catch (Exception) when (!ReferenceEquals(_running, op))
                {
                    return;
                }
                // id の守り（(i) と (ii) の間の 1 か所）: reload の直前の callback がこの操作を終えていれば、(ii) も Finish も呼ばない
                // （旧世代の続きが新しい操作の結果や状態を書かない）。どちらも main thread で動くので lock は要らない。
                if (!ReferenceEquals(_running, op)) return;
                outcome = Complete(op, result, interruption: string.Empty, verifyPlay: true);
            }
            catch (Exception ex)
            {
                if (!ReferenceEquals(_running, op)) return;
                outcome = FailedOutcome(op, PlayRefusal.Create(PlayRefusalCode.AcquireWorkerFailed, ex.Message), string.Empty);
                Debug.LogException(ex);
            }
            finally
            {
                // 完了の処理を通らなかった経路（reload が終えた操作、完了の処理の例外）でも保持を返す。完了の処理が返していれば何もしない。
                result?.ReleaseHeld();
            }
            Finish(op, outcome);
        }

        /// <summary>
        /// (ii) worker の結果から結果の欄を作る（同期。main thread）。成功なら選んだ base を保存する。<paramref name="verifyPlay"/> が偽
        /// （reload の直前の callback）なら Play が使う revision の確かめ（content の tree の全体の検証）を行わない（reload を待たせない）。
        /// </summary>
        private static ContentAcquireOutcome Complete(RunningOperation op, ContentAcquireWork work, string interruption, bool verifyPlay)
        {
            var ports = op.Ports;
            var settings = op.Snapshot.Settings;
            var declaration = op.Snapshot.Declaration;
            var outcome = new ContentAcquireOutcome
            {
                operation = op.Operation, cacheRoot = settings.CacheRoot, contentSet = declaration.Name, target = VerifyPlayLauncher.Target,
                startedUtc = op.StartedUtc,
            };
            var warnings = new List<string>(settings.Notes);
            var units = work.Units;
            var result = work.Whole;
            if (units != null) FillUnits(outcome, units, result);
            else Fill(outcome, result!);
            var canceled = units != null ? units.State == nameof(ContentUnitAcquisitionState.Canceled) : result!.State == ContentAcquisitionState.Canceled;
            if (canceled && interruption.Length != 0)
            {
                // 利用者の取消と区別する欄。Framework の取消の文（呼び手の取消）を reload の文に置き換える。
                outcome.interruption = interruption;
                outcome.SetRefusal(PlayRefusal.Create(PlayRefusalCode.CancelledByReload, ReloadCanceledReason));
            }
            // 単位の記録の写し（上書きの計画が読む）の失敗と取消は、取得の状態を変えずに注意として残す。取得の操作のやり直しで置き直せる。
            if (units?.Records != null && !units.Records.IsSuccess)
                warnings.Add("The unit records (transport.json of every unit) were not all saved (" + units.Records.State + "): " + units.Records.Reason +
                             " Building local edits on this base needs them; acquire again to save them.");
            if (result != null && result.RemovedInstalls.Count != 0)
                warnings.Add("Installs observed to disappear from the cache during this acquisition (the install's capacity check can remove "
                             + "old installs; other operations may also have removed them): " + string.Join(", ", result.RemovedInstalls));

            ContentBaseSelectionRead selection = default!;
            var retentionWarnings = op.Snapshot.RetentionWarnings;
            // 単位の段は組を取れた時（Acquired）だけ記録を書く。単位の段に入った後の失敗では記録に触れない（既存の記録の bytes を変えない）。
            var acquired = units != null ? units.Acquired : result!.State is ContentAcquisitionState.Acquired or ContentAcquisitionState.AlreadyInstalled;
            var acquiredRevision = units != null ? units.Revision : result!.Revision;
            if (acquired)
            {
                var entry = units != null
                    ? new ContentBaseSelectionEntry
                    {
                        cacheRoot = ContentBaseSelection.NormalizeCacheRoot(settings.CacheRoot), contentSet = declaration.Name,
                        target = VerifyPlayLauncher.Target, revision = units.Revision, manifestSha256 = units.IndexSha256,
                        targetOrigin = units.TargetOriginId, bytesOrigin = "", digestAuthority = units.Authority.ToString(),
                        form = ContentBaseSelectionEntry.UnitsForm, selectedUtc = ports.UtcNow().ToUniversalTime().ToString("O"),
                    }
                    : new ContentBaseSelectionEntry
                {
                    cacheRoot = ContentBaseSelection.NormalizeCacheRoot(settings.CacheRoot), contentSet = declaration.Name,
                    target = VerifyPlayLauncher.Target, revision = result!.Revision!, manifestSha256 = result.ManifestSha256!,
                    targetOrigin = result.TargetOriginId ?? "", bytesOrigin = result.BytesOriginId ?? "",
                    digestAuthority = result.DigestAuthority?.ToString() ?? "", selectedUtc = ports.UtcNow().ToUniversalTime().ToString("O"),
                };
                try
                {
                    ports.SaveSelection(entry);
                    outcome.selectionSaved = true;
                    selection = new ContentBaseSelectionRead(entry, string.Empty);
                    // 選んだ base を保存した直後に、同じ規則で選択の根を宣言し直す（pin が無ければ、この base が根になる）。
                    retentionWarnings = ports.DeclareSelection(new ContentRetentionHost.Inputs(settings.CacheRoot, declaration.Name, op.Snapshot.Pin,
                        selection, settings.DiskBudgetBytes)).Warnings;
                }
                catch (Exception ex)
                {
                    warnings.Add("The acquired base could not be recorded (" + ex.Message + "); Play orders the content by install time.");
                    if (verifyPlay)
                        selection = ContentBaseSelection.Read(settings.SelectionPath, settings.CacheRoot, declaration.Name, VerifyPlayLauncher.Target);
                }
                finally
                {
                    // 取得の保持は、選択の根の宣言の呼び出しが返った後に、返った状態（書けた・記録が読めない・失敗）に依らず返す。
                    // 根が書けなかった時の保証は強めない（警告で示し、返した後の entry は根で守られない）。
                    work.ReleaseHeld();
                }
            }
            else if (verifyPlay)
                selection = ContentBaseSelection.Read(settings.SelectionPath, settings.CacheRoot, declaration.Name, VerifyPlayLauncher.Target);
            // 取得が成功しなかった時は保持が空で、選択の根は書き換えない（前の base の根は残る）。
            work.ReleaseHeld();

            if (verifyPlay)
            {
                // Play の入口と同じ選択を走らせて、Play が使う revision を取得の成否と分けて書く。
                // pin がある時は Play の入口と同じく pin の組の install だけが候補になる（操作が始めに読んだ pin を使う）。
                var play = PlayEntryCandidates.Select(settings.CacheRoot, declaration, VerifyPlayLauncher.Target,
                    (settings.Host ?? PlayHostAccess.Default.Read().Require()).FirstSceneOf, selection, op.Snapshot.Pin, settings, op.Snapshot.RunPurpose);
                // 別名の共有ビルドの単位に分けた revision は、取得できても Play の入口が base に使わない（入口と同じ拒否を結果に書く）。
                var divided = !ReferenceEquals(op.Snapshot.RunPurpose, declaration) && play.Candidate is { Form: ContentRevisionForm.Units }
                    ? PlayRefusal.DividedSharedBuild(op.Snapshot.RunPurpose.Name, declaration.Name, play.Candidate.Revision) : null;
                outcome.playRevision = divided == null ? play.Candidate?.Revision ?? "" : "";
                outcome.playReason = divided?.Reason ?? PlayReason(play, selection.Entry, op.Snapshot.Pin);
                if (divided != null)
                {
                    outcome.playRefusalCode = divided.Code.ToString();
                    outcome.playNextAction = divided.NextAction;
                }
                else if (play.Candidate == null)
                {
                    // The current Play candidate is a separate decision from the completed acquisition.
                    var refusal = PlayRefusal.Create(PlayRefusalCode.NoInstalledContent, outcome.playReason);
                    outcome.playRefusalCode = refusal.Code.ToString();
                    outcome.playNextAction = refusal.NextAction;
                }
                warnings.AddRange(play.Warnings);
                if (acquired && outcome.playRevision != acquiredRevision)
                    warnings.Add("Play will not use the acquired " + acquiredRevision + ": "
                                 + (divided != null ? divided.Reason : play.Candidate == null ? play.Failure
                                     // 別名の共有ビルドは Play の時に使えるかが決まるので、候補としか言わない（Describe と同じ）。
                                     : (ReferenceEquals(op.Snapshot.RunPurpose, declaration) ? "it uses " : "the current candidate is ") + outcome.playRevision) + ".");
            }
            else outcome.playReason = PlayNotCheckedReason;
            warnings.AddRange(retentionWarnings);
            outcome.warnings = warnings.ToArray();
            outcome.finishedUtc = ports.UtcNow().ToString("O");
            foreach (var warning in outcome.warnings) Debug.LogWarning(LogPrefix + "#" + op.Operation + " " + warning);
            return outcome;
        }

        private const string PlayNotCheckedReason =
            "Not checked: scripts were reloaded, and checking the installed content would hold the reload. The Play entry verifies its candidate itself.";

        private static ContentAcquireOutcome FailedOutcome(RunningOperation op, PlayRefusal refusal, string interruption) => new()
        {
            operation = op.Operation, state = "Failed", reason = refusal.Reason, refusalCode = refusal.Code.ToString(), nextAction = refusal.NextAction, startedUtc = op.StartedUtc, interruption = interruption,
            finishedUtc = SafeNow(op.Ports),
        };

        private static string SafeNow(ContentAcquirePorts ports)
        {
            try { return ports.UtcNow().ToString("O"); }
            catch (Exception) { return DateTime.UtcNow.ToString("O"); }
        }

        /// <summary>
        /// 終わりの処理（1 本）: id の結果の保存 → 直近の結果 → 走っていない状態 → end の log。通常の続きと reload の直前の callback の
        /// 両方が (ii) の後に呼び、同じ操作で 2 回は走らない（続きの id の守り）。worker の task が終わっている時だけ取消の source を
        /// 破棄する（上限で抜けた時は走り続ける worker がその token を持つので、domain の unload に任せる）。
        /// </summary>
        private static void Finish(RunningOperation op, ContentAcquireOutcome outcome)
        {
            if (outcome.state == nameof(ContentAcquisitionState.Canceled) && outcome.refusalCode.Length == 0)
                outcome.SetRefusal(PlayRefusal.Create(outcome.interruption.Length == 0 ? PlayRefusalCode.Cancelled : PlayRefusalCode.CancelledByReload,
                    outcome.reason));
            var key = op.Snapshot.Key;
            outcome.operationId = op.OperationId;
            outcome.trigger = op.Trigger;
            outcome.runPurpose = op.Snapshot.RunPurpose.Name;
            outcome.keyRunPurpose = key.RunPurpose;
            outcome.keyCacheRoot = key.CacheRoot;
            outcome.keyDiskBudgetBytes = key.DiskBudgetBytes;
            outcome.keyOriginRoot = key.OriginRoot;
            outcome.keyLanBaseUrl = key.LanBaseUrl;
            outcome.keyPinRevision = key.PinRevision;
            outcome.keyPinManifestSha256 = key.PinManifestSha256;
            // id の結果を残してから直近の結果を置き、「走っていない」にする（待ち手は id の結果が読めれば終わりと読む。窓は IsRunning が
            // 偽で番号が今回なら終わりと読む）。main thread で行う。保存が投げても残りは行う。
            try { Outcomes.Save(outcome); }
            catch (Exception ex) { LogExceptionSafely(ex); }
            _last = outcome;
            if (ReferenceEquals(_running, op)) _running = null;
            if (op.Worker == null || op.Worker.IsCompleted) op.Cancellation.Dispose();
            try
            {
                Debug.Log(LogPrefix + "#" + op.Operation + " end state=" + outcome.state + " revision=" + outcome.revision + " play=" + outcome.playRevision
                          + (outcome.interruption.Length == 0 ? "" : " interruption=" + outcome.interruption)
                          + (outcome.refusalCode.Length == 0 ? "" : " reason=" + PlayEntryRecord.ConsoleToken(outcome.reason, true)
                             + " next=" + PlayEntryRecord.ConsoleToken(outcome.nextAction, true))
                          + (outcome.playRefusalCode.Length == 0 ? "" : " playReason=" + PlayEntryRecord.ConsoleToken(outcome.playReason, true)
                             + " playNext=" + PlayEntryRecord.ConsoleToken(outcome.playNextAction, true)));
            }
            catch (Exception) { }
        }

        private static void LogExceptionSafely(Exception ex)
        {
            try { Debug.LogException(ex); }
            catch (Exception) { }
        }

        // Unity の口。callback の本体の全体を囲み、例外を外へ出さない（他の購読者、特に Play の入口の callback を止めない）。
        private static void OnBeforeAssemblyReloadEvent()
        {
            try { BeforeAssemblyReload(); }
            catch (Exception ex) { LogExceptionSafely(ex); }
        }

        /// <summary>
        /// script の reload の直前の処理（単体 test が直接呼ぶ）。受け付けを閉じ（最初に。例外を出しうる処理より前）、走っている操作が
        /// あれば取り消し（取消の理由はここで決めて引数で渡す。static の印に持たない）、worker の task を上限まで待ち、(ii) と
        /// <see cref="Finish"/> を同期に行う。上限を超えても診断の結果を保存して走っていない状態にするが、受け付けは閉じたまま
        /// （lock の解放と再 admission は新しい domain の道に任せる）。
        /// </summary>
        internal static void BeforeAssemblyReload()
        {
            _admissionClosed = true;
            var op = _running;
            if (op == null)
            {
                try { Debug.Log(LogPrefix + "reload: no acquisition is running; admission is closed until the reload."); }
                catch (Exception) { }
                return;
            }
            // (a) 取消。利用者の取消で既に取り消されていれば中断の理由は空（利用者の取消の理由のまま）。
            var interruption = string.Empty;
            try
            {
                if (!op.Cancellation.IsCancellationRequested) interruption = ContentAcquireInterruptions.CodeUnload;
                op.Cancellation.Cancel();
            }
            catch (Exception ex) { LogExceptionSafely(ex); }

            ContentAcquireOutcome outcome;
            try
            {
                Debug.Log(LogPrefix + "#" + op.Operation + " reload: canceling the acquisition before the script reload and waiting up to "
                          + (int)ReloadWaitLimit.TotalMilliseconds + " ms for it to stop.");
                var watch = System.Diagnostics.Stopwatch.StartNew();
                // (b) 待つのは worker の task だけ（RunAndStore の task は main thread の続きを要るので、ここで待つと止まる）。
                var stopped = op.Ports.WaitForWorker(op.Worker, ReloadWaitLimit);
                watch.Stop();
                Debug.Log(LogPrefix + "#" + op.Operation + " reload: waited " + watch.ElapsedMilliseconds + " ms, stopped=" + stopped + ".");
                // (c) 終わりの処理を同期に行う。
                outcome = InterruptedOutcome(op, stopped, interruption);
            }
            catch (Exception ex)
            {
                LogExceptionSafely(ex);
                // 結果の欄を作れなくても、診断の結果を残して走っていない状態にする（口を呼ばない形）。
                outcome = new ContentAcquireOutcome
                {
                    operation = op.Operation, state = nameof(ContentAcquisitionState.Canceled), reason = ReloadCanceledReason,
                    interruption = ContentAcquireInterruptions.CodeUnload, startedUtc = op.StartedUtc, finishedUtc = DateTime.UtcNow.ToString("O"),
                };
            }
            Finish(op, outcome);
        }

        private static ContentAcquireOutcome InterruptedOutcome(RunningOperation op, bool stopped, string interruption)
        {
            var worker = op.Worker;
            if (!stopped || !worker.IsCompleted)
            {
                // 上限までに止まらなかった worker が後で成功しても、その保持は誰も運ばないので、終わった時に thread pool で返す。
                worker.ContinueWith(t => { if (t.Status == TaskStatus.RanToCompletion) t.Result.ReleaseHeld(); }, CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                Debug.LogWarning(LogPrefix + "#" + op.Operation + " " + ReloadUnstoppedReason);
                return new ContentAcquireOutcome
                {
                    operation = op.Operation, state = nameof(ContentAcquisitionState.Canceled), reason = ReloadUnstoppedReason,
                    interruption = ContentAcquireInterruptions.CodeUnload, cacheRoot = op.Snapshot.Settings.CacheRoot,
                    contentSet = op.Snapshot.Declaration.Name, target = VerifyPlayLauncher.Target, startedUtc = op.StartedUtc,
                    finishedUtc = SafeNow(op.Ports),
                };
            }
            if (worker.IsFaulted)
                return FailedOutcome(op, PlayRefusal.Create(PlayRefusalCode.AcquireWorkerFailed, worker.Exception?.GetBaseException().Message ?? "The acquisition failed."), string.Empty);
            if (worker.IsCanceled)
                return new ContentAcquireOutcome
                {
                    operation = op.Operation, state = nameof(ContentAcquisitionState.Canceled),
                    reason = interruption.Length == 0 ? "Canceled." : ReloadCanceledReason, interruption = interruption,
                    cacheRoot = op.Snapshot.Settings.CacheRoot, contentSet = op.Snapshot.Declaration.Name, target = VerifyPlayLauncher.Target,
                    startedUtc = op.StartedUtc, finishedUtc = SafeNow(op.Ports),
                };
            return Complete(op, worker.Result, interruption, verifyPlay: false);
        }

        /// <summary>
        /// test だけが呼ぶ: reload の直前の処理を test から呼んだ後に、同じ test の domain の受け付けを開け直す（製品の domain では、
        /// 受け付けは reload の後の新しい domain で static の初期値として開く）。
        /// </summary>
        internal static void ReopenAdmissionForTests() => _admissionClosed = false;

        // 単位の段の進捗（組の値を deliveredBytes・totalBytes に入れ、単位の欄を足す）。取得の thread から同期に呼ばれる。
        private sealed class LatestUnitProgress : IProgress<ContentUnitAcquisitionProgress>
        {
            private readonly int _operation;
            internal LatestUnitProgress(int operation) => _operation = operation;

            public void Report(ContentUnitAcquisitionProgress value)
            {
                lock (ProgressGate)
                {
                    if (_progress.operation != _operation) return;
                    _progress = new ContentAcquireProgressView
                    {
                        operation = _operation, originId = "units", deliveredBytes = value.SetDeliveredBytes, totalBytes = value.SetTotalBytes,
                        unit = value.Unit, unitPosition = value.UnitPosition, unitCount = value.UnitCount,
                        unitDeliveredBytes = value.UnitDeliveredBytes, unitTotalBytes = value.UnitTotalBytes,
                    };
                }
            }
        }

        // 取得の thread から同期に呼ばれる。古い操作の報告で新しい操作の値を上書きしない。
        private sealed class LatestProgress : IProgress<ContentAcquisitionProgress>
        {
            private readonly int _operation;
            internal LatestProgress(int operation) => _operation = operation;

            public void Report(ContentAcquisitionProgress value)
            {
                lock (ProgressGate)
                {
                    if (_progress.operation != _operation) return;
                    _progress = new ContentAcquireProgressView
                    {
                        operation = _operation, originId = value.OriginId, deliveredBytes = value.DeliveredBytes, totalBytes = value.TotalBytes,
                    };
                }
            }
        }

        // 単位の段の結果の欄。目的 build の取得の結果（調停が単位の revision を返した時）の attempt と診断も残す。
        internal static void FillUnits(ContentAcquireOutcome outcome, ContentUnitStepResult units, ContentAcquisitionResult? head)
        {
            if (head != null) Fill(outcome, head);
            outcome.state = units.State;
            outcome.reason = units.Reason;
            outcome.refusalCode = "";
            outcome.nextAction = "";
            var code = units.Acquisition?.State switch
            {
                ContentUnitAcquisitionState.Acquired => (PlayRefusalCode?)null,
                ContentUnitAcquisitionState.IndexUnavailable => PlayRefusalCode.AcquireUnitIndexUnavailable,
                ContentUnitAcquisitionState.IndexInvalid => PlayRefusalCode.AcquireUnitIndexInvalid,
                ContentUnitAcquisitionState.UnitFailed => PlayRefusalCode.AcquireUnitFailed,
                ContentUnitAcquisitionState.Incomplete => PlayRefusalCode.AcquireUnitsIncomplete,
                ContentUnitAcquisitionState.Canceled => PlayRefusalCode.Cancelled,
                _ => units.Search.State switch
                {
                    ContentUnitIndexSearchState.NotFound => PlayRefusalCode.AcquireUnitIndexUnavailable,
                    ContentUnitIndexSearchState.IndexInvalid or ContentUnitIndexSearchState.IdentityMismatch => PlayRefusalCode.AcquireUnitIndexInvalid,
                    ContentUnitIndexSearchState.Canceled => PlayRefusalCode.Cancelled,
                    _ => throw new InvalidOperationException("No unit acquisition result for a found index."),
                },
            };
            if (code.HasValue) outcome.SetRefusal(PlayRefusal.Create(code.Value, units.Reason));
            outcome.revision = units.Revision;
            outcome.manifestSha256 = units.IndexSha256;
            outcome.targetOrigin = units.TargetOriginId;
            outcome.bytesOrigin = "";
            outcome.digestAuthority = units.Authority.ToString();
            outcome.form = ContentBaseSelectionEntry.UnitsForm;
            outcome.units = units.Acquisition?.Selected.ToArray() ?? Array.Empty<string>();
            if (units.Acquisition != null)
                outcome.attempts = outcome.attempts.Concat(units.Acquisition.Units.SelectMany(unit => unit.Result.Attempts.Select(x =>
                    new ContentAcquireOutcome.Attempt
                    {
                        stage = x.Stage.ToString(), origin = x.OriginId, outcome = x.Outcome, reason = unit.Unit + ": " + x.Reason, readManifest = x.ReadManifest,
                    }))).ToArray();
            if (units.Records != null)
                outcome.attempts = outcome.attempts.Concat(new[]
                {
                    new ContentAcquireOutcome.Attempt
                        { stage = UnitRecordsStage, origin = "", outcome = units.Records.State.ToString(), reason = units.Records.Reason, readManifest = true },
                }).ToArray();
        }

        /// <summary>単位の記録の写しの attempt の段の名前。</summary>
        internal const string UnitRecordsStage = "UnitRecords";

        internal static void Fill(ContentAcquireOutcome outcome, ContentAcquisitionResult result)
        {
            outcome.state = result.State.ToString();
            outcome.reason = result.Reason;
            var code = result.State switch
            {
                ContentAcquisitionState.Acquired or ContentAcquisitionState.AlreadyInstalled or ContentAcquisitionState.UnitRevision => (PlayRefusalCode?)null,
                ContentAcquisitionState.NotFound => PlayRefusalCode.AcquireTargetNotFound,
                ContentAcquisitionState.IntegrityFailure => PlayRefusalCode.AcquireIntegrityFailure,
                ContentAcquisitionState.TargetUnusable => PlayRefusalCode.AcquireTargetUnusable,
                ContentAcquisitionState.ArrivalDigestConflict => PlayRefusalCode.AcquireArrivalDigestConflict,
                ContentAcquisitionState.ArrivalFailure => PlayRefusalCode.AcquireArrivalFailed,
                ContentAcquisitionState.Canceled => PlayRefusalCode.Cancelled,
                _ => throw new ArgumentOutOfRangeException(nameof(result)),
            };
            if (code.HasValue) outcome.SetRefusal(PlayRefusal.Create(code.Value, result.Reason));
            outcome.revision = result.Revision ?? "";
            outcome.manifestSha256 = result.ManifestSha256 ?? "";
            outcome.targetOrigin = result.TargetOriginId ?? "";
            outcome.bytesOrigin = result.BytesOriginId ?? "";
            outcome.digestAuthority = result.DigestAuthority?.ToString() ?? "";
            outcome.attempts = result.Attempts.Select(x => new ContentAcquireOutcome.Attempt
            {
                stage = x.Stage.ToString(), origin = x.OriginId, outcome = x.Outcome, reason = x.Reason, readManifest = x.ReadManifest,
            }).ToArray();
            outcome.removedInstalls = result.RemovedInstalls.ToArray();
            outcome.diagnostics = result.Diagnostics.ToArray();
        }

        private static string PlayReason(PlayEntryCandidateSelection play, ContentBaseSelectionEntry? selected, ContentPinRead pin)
        {
            if (play.Candidate == null)
                return play.Failure.Length == 0 ? "No content of this declaration is installed." : "No installed content passes verification: " + play.Failure;
            if (pin.Pin != null) return "It is the pinned revision (" + pin.Path + "); Play uses only the pinned content.";
            if (selected != null && play.Candidate.Revision == selected.revision)
                return "It is the acquired base (selected " + selected.selectedUtc + "). A revision newly installed after that time comes first; "
                       + "re-using an already installed revision (Delivery window, Verify Play) does not count. The Play Entry warning "
                       + "'using the latest' means the first in this order.";
            return "It is first in the install-time order (a revision newly installed after the acquired base comes first).";
        }

        /// <summary>結果を窓に出す短い文。</summary>
        internal static string Describe(ContentAcquireOutcome outcome)
        {
            var lines = new List<string> { "#" + outcome.operation + " " + outcome.state + (outcome.reason.Length == 0 ? "" : ": " + outcome.reason) };
            if (outcome.playNextAction.Length != 0) lines.Add(outcome.playReason + " " + outcome.playNextAction);
            if (outcome.revision.Length != 0)
                lines.Add("Target " + outcome.revision + " (" + outcome.digestAuthority + " digest, chosen by " + Or(outcome.targetOrigin, "a pin")
                          + "; bytes from " + Or(outcome.bytesOrigin, "none (already installed)") + ")");
            lines.AddRange(outcome.attempts.Select(x => "  " + x.stage + " " + x.origin + ": " + x.outcome + (x.reason.Length == 0 ? "" : " — " + x.reason)));
            if (outcome.state != "Rejected")
            {
                var aliased = outcome.runPurpose.Length != 0 && outcome.contentSet.Length != 0 && outcome.runPurpose != outcome.contentSet;
                var route = aliased ? "Built + local edits, " + outcome.runPurpose + " on the shared build " + outcome.contentSet : "Built";
                // 別名の共有ビルドを base に使えるかは、Play の時の計画が決める。取得の時点では候補としか言えない。
                lines.Add((aliased && outcome.playRevision.Length != 0
                    ? "Play candidate (" + route + "): " + outcome.playRevision + ". Whether it can be used is checked when you press Play. "
                    : "Play (" + route + ") uses " + Or(outcome.playRevision, "nothing") + ". ") + outcome.playReason);
            }
            lines.AddRange(outcome.warnings.Select(x => "Warning: " + x));
            lines.AddRange(outcome.diagnostics.Select(x => "Diagnostic: " + x));
            return string.Join("\n", lines);
        }

        /// <summary>走っている取得の進捗の 1 行（窓が出す）。content の bytes がまだ無ければ取得元の照会と manifest の読みの段。</summary>
        internal static string DescribeProgress(ContentAcquireProgressView progress)
        {
            var head = "#" + progress.operation + " Acquiring content";
            if (progress.originId.Length == 0) return head + " (looking up the origins)...";
            return head + " from " + progress.originId + ": " + progress.deliveredBytes.ToString("N0", CultureInfo.InvariantCulture) + " of "
                   + progress.totalBytes.ToString("N0", CultureInfo.InvariantCulture) + " bytes";
        }

        private static string Or(string value, string fallback) => value.Length == 0 ? fallback : value;

        /// <summary>製品の口（実機の検証は <see cref="ContentAcquirePorts.WithAcquire"/> で取得の本体だけを包む）。</summary>
        internal static ContentAcquirePorts DefaultPorts() => DefaultPorts(null);

        /// <summary>
        /// 製品の口。<paramref name="runPurpose"/> を渡すと、保存値ではなくその宣言で設定を読む（Play の押下が固定した宣言の取得と合流の key）。
        /// </summary>
        internal static ContentAcquirePorts DefaultPorts(string? runPurpose) => CreatePorts(() => ChooseSupply(LoadSettings(runPurpose)));

        /// <param name="supply">押下で固定した供給。null なら保存した経路で選ぶ（窓のボタンと依頼の取得の開始）。</param>
        internal static ContentAcquirePorts DefaultPorts(PlayEntryHost host, string? runPurpose, string? supply = null) =>
            CreatePorts(() => supply == null ? ChooseSupply(LoadSettings(host, runPurpose)) : LoadSettings(host, runPurpose).WithSupply(supply, Array.Empty<string>()));

        /// <summary>保存した経路で、この設定の利用目的の供給を選ぶ（取得の開始と Editor の起動後の回収。押下の供給は押下が固定して渡す）。</summary>
        internal static ContentAcquireSettings ChooseSupply(ContentAcquireSettings settings)
        {
            var choice = SharedBuildChoice.Choose(settings.Host!, settings.RunPurpose, PlayEntrySettings.Route, settings.PinPath);
            return settings.WithSupply(choice.Supply, choice.Notes);
        }

        private static ContentAcquirePorts CreatePorts(Func<ContentAcquireSettings> loadSettings) => new(
            () => EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode ? PlayRefusal.StopPlay()
                : EditorApplication.isCompiling || EditorApplication.isUpdating
                    ? PlayRefusal.WaitForImport() : null,
            loadSettings,
            () => DateTime.UtcNow,
            entry => ContentBaseSelection.Write(ContentBaseSelection.DefaultPath, entry),
            (request, origins, store, progress, token) => ContentAcquisition.AcquireHeldAsync(request, origins, store, token, progress),
            ContentAcquirePorts.WaitWithoutThrowing, declareSelection: ContentRetentionHost.DeclareSelection);

        /// <summary>取得の設定（入口の候補の判定も同じ関数で読む）。</summary>
        internal static ContentAcquireSettings LoadSettings() => LoadSettings((string?)null);

        /// <summary>
        /// 新しい取得の設定。製品の登録を新しい操作の入口の判定で読む（未採用・未準備・不正は理由つきの例外で、開始は Refused になり
        /// cache に触れない）。<paramref name="runPurpose"/> が null なら保存した Run Purpose。
        /// </summary>
        internal static ContentAcquireSettings LoadSettings(string? runPurpose) => LoadSettings(PlayHostAccess.Default, runPurpose);

        /// <summary>読取器 <paramref name="access"/> の新しい操作の判定を通した設定（test は独立した読取器を渡す）。</summary>
        internal static ContentAcquireSettings LoadSettings(PlayHostAccess access, string? runPurpose)
        {
            var host = access.ReadForOperation().Require();
            return LoadSettings(host, runPurpose);
        }

        /// <summary>登録 <paramref name="host"/> の取得元と、宣言 <paramref name="runPurpose"/>（null なら保存値）の設定。</summary>
        internal static ContentAcquireSettings LoadSettings(PlayEntryHost host, string? runPurpose)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (host.LocalPublishOriginId.Length == 0 || host.DefaultOriginRoot.Length == 0)
                throw new InvalidOperationException("This Play host does not provide an acquisition origin.");
            var delivery = ContentDeliverySettings.Read(ContentDeliverySettings.SettingsPath, host);
            var origin = ContentOriginSettings.Resolve(ContentOriginSettings.SettingsPath, Path.GetFullPath(host.DefaultOriginRoot));
            return new ContentAcquireSettings(VerifyPlayLauncher.ResolveCacheRoot(delivery.cacheRoot), delivery.budget,
                runPurpose ?? PlayEntrySettings.RunPurposeOf(host), origin.Root, origin.LanBaseUrl,
                ContentOriginSettings.Origins(origin.Root, origin.LanBaseUrl, host), ContentBaseSelection.DefaultPath, origin.Notes,
                ContentPinFile.DefaultPath, host);
        }
    }
}
