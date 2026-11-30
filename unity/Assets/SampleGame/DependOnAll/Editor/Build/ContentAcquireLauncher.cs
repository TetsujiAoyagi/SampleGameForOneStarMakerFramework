#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Build.Selection;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>取得の操作の 1 回の結果（窓と eval が読む）。<see cref="ContentAcquireLauncher.LastResultJson"/> はこれの JSON。</summary>
    [Serializable]
    internal sealed class ContentAcquireOutcome
    {
        public int operation;
        /// <summary>操作の id（GUID）。番号は domain reload で 1 から振り直されるので、待ち手はこの id で結果を結ぶ。始まらなかった操作は空。</summary>
        public string operationId = "";
        /// <summary>操作を始めたきっかけ（<see cref="ContentAcquireTriggers"/> の名前）。</summary>
        public string trigger = "";
        /// <summary>操作の合流の key（<see cref="ContentAcquireKey"/> の 5 つの値）。終わった後に今の設定と合流になるかを比べ直すために残す。</summary>
        public string keyRunPurpose = "";
        public string keyCacheRoot = "";
        public long keyDiskBudgetBytes;
        public string keyOriginRoot = "";
        public string keyLanBaseUrl = "";
        /// <summary><see cref="ContentAcquisitionState"/> の名前か、始まらなかった時の <c>Rejected</c>、予期しない例外の <c>Failed</c>。</summary>
        public string state = "";
        public string reason = "";
        public string cacheRoot = "";
        public string contentSet = "";
        public string target = "";
        public string revision = "";
        public string manifestSha256 = "";
        public string targetOrigin = "";
        public string bytesOrigin = "";
        /// <summary><c>Pinned</c> か <c>Declared</c>（対象が決まらなければ空）。</summary>
        public string digestAuthority = "";
        public Attempt[] attempts = Array.Empty<Attempt>();
        public string[] removedInstalls = Array.Empty<string>();
        public string[] diagnostics = Array.Empty<string>();
        public bool selectionSaved;
        /// <summary>今の cache と選んだ base の記録で、Play（経路 Built）が使う revision。無ければ空。</summary>
        public string playRevision = "";
        public string playReason = "";
        public string[] warnings = Array.Empty<string>();
        public string startedUtc = "";
        public string finishedUtc = "";

        [Serializable]
        internal sealed class Attempt
        {
            public string stage = "";
            public string origin = "";
            public string outcome = "";
            public string reason = "";
            public bool readManifest;
        }
    }

    /// <summary>取得の操作の外の世界。単体 test が差し替える 6 つの口。thread pool への切り替えは口にせず、launcher の固定の code に置く。</summary>
    internal sealed class ContentAcquirePorts
    {
        internal ContentAcquirePorts(Func<string?> editorBusyReason, Func<ContentAcquireSettings> loadSettings, Func<DateTime> utcNow,
            Action<ContentBaseSelectionEntry> saveSelection,
            Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, IProgress<ContentAcquisitionProgress>,
                CancellationToken, Task<ContentAcquisitionResult>> acquire,
            Func<IDisposable>? holdReload = null)
        {
            EditorBusyReason = editorBusyReason;
            LoadSettings = loadSettings;
            UtcNow = utcNow;
            SaveSelection = saveSelection;
            Acquire = acquire;
            HoldReload = holdReload ?? (() => NoHold.Instance);
        }

        /// <summary>
        /// 取得の本体だけを差し替えた複製（他の口は同じ物）。実機の検証が、製品の reload の保留の道を通したまま取得の途中に
        /// 止まる点を作るために使う。
        /// </summary>
        internal ContentAcquirePorts WithAcquire(Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore,
            IProgress<ContentAcquisitionProgress>, CancellationToken, Task<ContentAcquisitionResult>> acquire) =>
            new(EditorBusyReason, LoadSettings, UtcNow, SaveSelection, acquire, HoldReload);

        /// <summary>
        /// assembly の reload の保留。新しく始めた操作だけが始まりで 1 回取り、終わりの全ての経路で、結果を保存して走っていない状態に
        /// した後に 1 回だけ離す（取得の task が script の reload で途中で失われて、cache の lock の handle や印の前の staging が残る経路を閉じる）。
        /// </summary>
        internal Func<IDisposable> HoldReload { get; }

        private sealed class NoHold : IDisposable
        {
            internal static readonly NoHold Instance = new();
            public void Dispose() { }
        }

        /// <summary>Play の間・Play への移行の間・compile の間なら理由。取得はこの時に始まらない（cache に触れない）。main thread で呼ぶ。</summary>
        internal Func<string?> EditorBusyReason { get; }
        /// <summary>取得の入力の設定。<see cref="ContentAcquireLauncher.Start()"/> の main thread の同期の区間で 1 回だけ呼ぶ。</summary>
        internal Func<ContentAcquireSettings> LoadSettings { get; }
        internal Func<DateTime> UtcNow { get; }
        internal Action<ContentBaseSelectionEntry> SaveSelection { get; }
        /// <summary>取得の本体。thread pool の上（同期 context なし）で呼ばれる。</summary>
        internal Func<ContentAcquisitionRequest, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, IProgress<ContentAcquisitionProgress>,
            CancellationToken, Task<ContentAcquisitionResult>> Acquire { get; }
    }

    /// <summary>取得の開始のたびに読む設定（Delivery 窓の cache root・budget、入口の RunPurpose、host の取得元の列とそれを決めた値）。</summary>
    internal sealed class ContentAcquireSettings
    {
        internal ContentAcquireSettings(string cacheRoot, long diskBudgetBytes, string runPurpose, string originRoot, string lanBaseUrl,
            IReadOnlyList<ContentAcquisitionOrigin> origins, string selectionPath, IReadOnlyList<string> notes)
        {
            CacheRoot = cacheRoot;
            DiskBudgetBytes = diskBudgetBytes;
            RunPurpose = runPurpose;
            OriginRoot = originRoot;
            LanBaseUrl = lanBaseUrl;
            Origins = origins;
            SelectionPath = selectionPath;
            Notes = notes;
        }

        internal string CacheRoot { get; }
        internal long DiskBudgetBytes { get; }
        internal string RunPurpose { get; }
        /// <summary>取得元の列を決めた値（手元の取得元の root）。合流の key に入る。</summary>
        internal string OriginRoot { get; }
        /// <summary>取得元の列を決めた値（LAN の URL。使わなければ空）。合流の key に入る。</summary>
        internal string LanBaseUrl { get; }
        internal IReadOnlyList<ContentAcquisitionOrigin> Origins { get; }
        internal string SelectionPath { get; }
        /// <summary>設定を既定に戻した理由など、結果の Warning に載せる注意。</summary>
        internal IReadOnlyList<string> Notes { get; }
    }

    /// <summary>
    /// 合流の key: 取得の結果を変えうる取得の入力の組（宣言、cache root、budget、取得元の列を決める値）。id・信頼・順は host の固定なので、
    /// 取得元の列は手元の root と LAN の URL で決まる。cache root は大小文字と末尾の区切りを無視して比べる。
    /// </summary>
    internal sealed class ContentAcquireKey : IEquatable<ContentAcquireKey>
    {
        internal ContentAcquireKey(string runPurpose, string cacheRoot, long diskBudgetBytes, string originRoot, string lanBaseUrl)
        {
            RunPurpose = runPurpose;
            CacheRoot = ContentBaseSelection.NormalizeCacheRoot(cacheRoot);
            DiskBudgetBytes = diskBudgetBytes;
            OriginRoot = originRoot;
            LanBaseUrl = lanBaseUrl;
        }

        internal string RunPurpose { get; }
        internal string CacheRoot { get; }
        internal long DiskBudgetBytes { get; }
        internal string OriginRoot { get; }
        internal string LanBaseUrl { get; }

        public bool Equals(ContentAcquireKey? other) =>
            other != null && string.Equals(RunPurpose, other.RunPurpose, StringComparison.Ordinal)
                          && string.Equals(CacheRoot, other.CacheRoot, StringComparison.OrdinalIgnoreCase)
                          && DiskBudgetBytes == other.DiskBudgetBytes
                          && string.Equals(OriginRoot, other.OriginRoot, StringComparison.Ordinal)
                          && string.Equals(LanBaseUrl, other.LanBaseUrl, StringComparison.Ordinal);

        public override bool Equals(object? obj) => Equals(obj as ContentAcquireKey);
        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(CacheRoot);
    }

    /// <summary>走っている取得がある時の、新しい要求の扱い。</summary>
    internal enum ContentAcquireAdmission { Start, Join, Reject }

    /// <summary>取得の操作を始める者の名前（結果の <c>trigger</c> 欄に残す）。</summary>
    internal static class ContentAcquireTriggers
    {
        /// <summary>窓のボタンと eval の public の <see cref="ContentAcquireLauncher.Start()"/>。</summary>
        internal const string Manual = "Manual";
        /// <summary>Play の入口（検証済みの base が無い Play を待たせて取る）。</summary>
        internal const string PlayEntry = "PlayEntry";
        /// <summary>取得の依頼の file（checkout の hook か公開入口の script）。</summary>
        internal const string Request = "Request";
    }

    /// <summary>
    /// きっかけが使う開始の結果の種類。呼び手（Play の入口、依頼の処理）はこの種類だけで分け、理由の文字列で分けない。
    /// </summary>
    internal enum ContentAcquireStartKind
    {
        /// <summary>新しい操作を始めた。</summary>
        Started,
        /// <summary>同じ取得の入力で走っている操作に合流した。</summary>
        Joined,
        /// <summary>今は始められないが、Editor が idle に戻るか走っている操作が終われば始められる。</summary>
        Deferred,
        /// <summary>同じ入力では何度呼んでも始まらない（設定の読みの失敗）。</summary>
        Refused,
    }

    /// <summary>
    /// <see cref="ContentAcquireLauncher.Start(ContentAcquirePorts, string)"/> の結果。<see cref="ContentAcquireStartKind.Started"/> と
    /// <see cref="ContentAcquireStartKind.Joined"/> だけが操作（番号と id）を持つ。<see cref="ContentAcquireStartKind.Deferred"/> は、合流の
    /// key が違う操作が走っている時だけ待つべきその操作の id を持ち、Editor が忙しい時は空。
    /// </summary>
    internal sealed class ContentAcquireStart
    {
        internal ContentAcquireStart(ContentAcquireStartKind kind, int operation, string operationId, string waitFor, string reason,
            string trigger = "")
        {
            Kind = kind;
            Trigger = trigger;
            Operation = operation;
            OperationId = operationId;
            WaitFor = waitFor;
            Reason = reason;
        }

        internal ContentAcquireStartKind Kind { get; }
        /// <summary>始めた・合流した操作の番号（他は 0）。</summary>
        internal int Operation { get; }
        /// <summary>始めた・合流した操作の id（他は空）。</summary>
        internal string OperationId { get; }
        /// <summary>始めた・合流した操作のきっかけ（合流した時は走っている操作を始めたきっかけ。他は空）。待ち手の record が待ちの間から示す。</summary>
        internal string Trigger { get; }
        /// <summary><see cref="ContentAcquireStartKind.Deferred"/> で、合流の key が違って走っている操作の id（Editor が忙しい時と他の種類は空）。</summary>
        internal string WaitFor { get; }
        /// <summary>始まらなかった理由（<see cref="ContentAcquireStartKind.Deferred"/>・<see cref="ContentAcquireStartKind.Refused"/>）。診断だけに使う。</summary>
        internal string Reason { get; }
    }

    /// <summary>進捗の最新の値（<see cref="ContentAcquireLauncher.ProgressJson"/> はこれの JSON）。新しい操作の始めに番号を変え、bytes を 0 に戻す。</summary>
    [Serializable]
    internal sealed class ContentAcquireProgressView
    {
        public int operation;
        public string originId = "";
        public long deliveredBytes;
        public long totalBytes;
    }

    /// <summary>
    /// 取得の操作: 入口で選んである RunPurpose の宣言について、host の取得元の列から head の 1 件を取得・検証・install し、選んだ base を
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
    /// </summary>
    [InitializeOnLoad]
    public static class ContentAcquireLauncher
    {
        private const string LogPrefix = "[ContentAcquire] ";
        private const int RootSchemaVersion = 2;
        private static int _operation;
        private static CancellationTokenSource? _cancellation;
        private static ContentAcquireOutcome? _last;
        private static ContentAcquireKey? _runningKey;
        private static int _runningOperation;
        private static string _runningOperationId = "";
        private static string _runningTrigger = "";
        private static readonly object ProgressGate = new();
        private static ContentAcquireProgressView _progress = new();

        // domain の始まり（Editor の起動と各 reload）の 1 行。実機の検証は、この行と取得の start・end の行の順で、取得の途中に
        // reload が起きなかったか（reload の保留が効いたか）を読む。Unity 自身の行は版で変わるので使わない。
        static ContentAcquireLauncher() => Debug.Log(LogPrefix + "domain initialized");

        /// <summary>id ごとの結果の保存先。単体 test は既定（<see cref="SessionState"/>）のまま使う。</summary>
        internal static ContentAcquireOutcomes Outcomes => ContentAcquireOutcomes.Session;

        public static bool IsRunning => _cancellation != null;

        /// <summary>走っている操作の id（走っていなければ空）。</summary>
        internal static string RunningOperationId => IsRunning ? _runningOperationId : string.Empty;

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
                    };
            }
        }

        /// <summary>取得を始め、この Editor の process の中で 1 ずつ増える操作の番号を返す。拒否した時も番号と理由を直近の結果に残す。
        /// 走っている取得と同じ取得の入力なら、その操作の番号を返す（合流）。</summary>
        public static int Start() => Start(DefaultPorts());

        public static void Cancel() => _cancellation?.Cancel();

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
                case ContentAcquireStartKind.Deferred: return Unstarted(ports, "Rejected", start.Reason);
                case ContentAcquireStartKind.Refused: return Unstarted(ports, "Failed", start.Reason);
                default: return start.Operation;
            }
        }

        /// <summary>製品の口できっかけの取得を始める（Play の入口と依頼の処理が呼ぶ）。</summary>
        internal static ContentAcquireStart Start(string trigger) => Start(DefaultPorts(), trigger);

        /// <summary>
        /// きっかけの取得の開始。合流するか・待つか・始めるかは <see cref="Admit"/> だけが決め、ここはその答えと Editor の忙しさと
        /// 設定の読みの成否を始まり方に写す。<see cref="ContentAcquireStartKind.Deferred"/>・<see cref="ContentAcquireStartKind.Refused"/>
        /// は番号を使わず直近の結果を変えない（窓の直近の結果を入口や依頼の拒否で上書きしない）。新しく始めた操作だけが reload の保留を取る。
        /// </summary>
        internal static ContentAcquireStart Start(ContentAcquirePorts ports, string trigger)
        {
            // (1) 走っていない時は、設定を読む前に Editor の状態を見る（Play・移行・compile の間は cache に触れない）。
            if (!IsRunning)
            {
                var busy = ports.EditorBusyReason();
                if (busy != null) return NotStarted(trigger, ContentAcquireStartKind.Deferred, string.Empty, busy);
            }
            // (2) 設定の読みと要求の作りはここで 1 回だけ（worker は読み直さない）。投げても外へ出さない。
            Snapshot snapshot;
            try { snapshot = TakeSnapshot(ports); }
            catch (Exception ex) { return NotStarted(trigger, ContentAcquireStartKind.Refused, string.Empty, ex.Message); }
            // (3) 走っている操作の状態・取消・snapshot は、後の Start の成否に依らず変えない。
            switch (Admit(IsRunning ? _runningKey : null, snapshot.Key))
            {
                case ContentAcquireAdmission.Join:
                    Debug.Log(LogPrefix + "#" + _runningOperation + " joined by a request with the same settings (" + trigger + ").");
                    return new ContentAcquireStart(ContentAcquireStartKind.Joined, _runningOperation, _runningOperationId, string.Empty, string.Empty,
                        _runningTrigger);
                case ContentAcquireAdmission.Reject:
                    return NotStarted(trigger, ContentAcquireStartKind.Deferred, _runningOperationId,
                        "Another acquisition with different settings (declaration, cache root, budget or origins) is running; "
                        + "it continues with its settings. Cancel it or wait for it to finish.");
            }
            var operation = ++_operation;
            var operationId = Guid.NewGuid().ToString("N");
            lock (ProgressGate) _progress = new ContentAcquireProgressView { operation = operation };
            var cancellation = new CancellationTokenSource();
            _cancellation = cancellation;
            _runningKey = snapshot.Key;
            _runningOperation = operation;
            _runningOperationId = operationId;
            _runningTrigger = trigger;
            var hold = ports.HoldReload();
            Running = RunAndStore(ports, operation, operationId, trigger, snapshot, cancellation, hold);
            return new ContentAcquireStart(ContentAcquireStartKind.Started, operation, operationId, string.Empty, string.Empty, trigger);
        }

        private static ContentAcquireStart NotStarted(string trigger, ContentAcquireStartKind kind, string waitFor, string reason)
        {
            Debug.Log(LogPrefix + trigger + " " + (kind == ContentAcquireStartKind.Deferred ? "deferred" : "refused") + ": " + reason);
            return new ContentAcquireStart(kind, 0, string.Empty, waitFor, reason);
        }

        // public の Start() の今の契約: 始まらなかった時も新しい番号を使い、直近の結果に残す。
        private static int Unstarted(ContentAcquirePorts ports, string state, string reason)
        {
            var operation = ++_operation;
            var now = ports.UtcNow().ToString("O");
            _last = new ContentAcquireOutcome
            {
                operation = operation, trigger = ContentAcquireTriggers.Manual, state = state, reason = reason, startedUtc = now, finishedUtc = now,
            };
            Debug.Log(LogPrefix + "#" + operation + " end state=" + state + " " + reason);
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
            if (IsRunning && _runningOperationId == operationId) key = _runningKey;
            else if (TryGetOutcome(operationId, out var outcome))
                key = new ContentAcquireKey(outcome.keyRunPurpose, outcome.keyCacheRoot, outcome.keyDiskBudgetBytes, outcome.keyOriginRoot, outcome.keyLanBaseUrl);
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
            internal Snapshot(ContentAcquireSettings settings, BuildPurposeDeclaration declaration, ContentAcquisitionRequest request,
                ContentAcquireKey key)
            {
                Settings = settings;
                Declaration = declaration;
                Request = request;
                Key = key;
            }

            internal ContentAcquireSettings Settings { get; }
            internal BuildPurposeDeclaration Declaration { get; }
            internal ContentAcquisitionRequest Request { get; }
            internal ContentAcquireKey Key { get; }
        }

        private static Snapshot TakeSnapshot(ContentAcquirePorts ports)
        {
            var settings = ports.LoadSettings();
            var declaration = SampleGameBuildPurposes.Find(settings.RunPurpose);
            // Unity の API（版の読み）は main thread のここで読み、worker へは値だけを渡す。
            var request = new ContentAcquisitionRequest(declaration.Name, VerifyPlayLauncher.Target, Application.unityVersion, RootSchemaVersion,
                settings.DiskBudgetBytes);
            var key = new ContentAcquireKey(declaration.Name, settings.CacheRoot, settings.DiskBudgetBytes, settings.OriginRoot, settings.LanBaseUrl);
            return new Snapshot(settings, declaration, request, key);
        }

        private static async Task RunAndStore(ContentAcquirePorts ports, int operation, string operationId, string trigger, Snapshot snapshot,
            CancellationTokenSource cancellation, IDisposable hold)
        {
            try
            {
                ContentAcquireOutcome outcome;
                try { outcome = await RunAsync(ports, operation, snapshot, cancellation.Token); }
                catch (Exception ex)
                {
                    outcome = new ContentAcquireOutcome { operation = operation, state = "Failed", reason = ex.Message, finishedUtc = ports.UtcNow().ToString("O") };
                    Debug.LogException(ex);
                }
                outcome.operationId = operationId;
                outcome.trigger = trigger;
                outcome.keyRunPurpose = snapshot.Key.RunPurpose;
                outcome.keyCacheRoot = snapshot.Key.CacheRoot;
                outcome.keyDiskBudgetBytes = snapshot.Key.DiskBudgetBytes;
                outcome.keyOriginRoot = snapshot.Key.OriginRoot;
                outcome.keyLanBaseUrl = snapshot.Key.LanBaseUrl;
                // id の結果を残してから直近の結果を置き、「走っていない」にする（待ち手は id の結果が読めれば終わりと読む。窓は IsRunning が
                // 偽で番号が今回なら終わりと読む）。main thread で行う。
                try { Outcomes.Save(outcome); }
                catch (Exception ex) { Debug.LogException(ex); }
                _last = outcome;
                _runningKey = null;
                _runningOperationId = string.Empty;
                _runningTrigger = string.Empty;
                _cancellation = null;
                cancellation.Dispose();
                Debug.Log(LogPrefix + "#" + operation + " end state=" + outcome.state + " revision=" + outcome.revision + " play=" + outcome.playRevision);
            }
            finally
            {
                // 保留は、結果を保存して走っていない状態にした後に、await を挟まずに離す（離した直後の reload の後でも待ち手が結果を読める）。
                // 例外で抜けた時も離す（離さないと script が二度と reload されない）。
                hold.Dispose();
            }
        }

        internal static async Task<ContentAcquireOutcome> RunAsync(ContentAcquirePorts ports, int operation, Snapshot snapshot, CancellationToken token)
        {
            var settings = snapshot.Settings;
            var declaration = snapshot.Declaration;
            var outcome = new ContentAcquireOutcome
            {
                operation = operation, cacheRoot = settings.CacheRoot, contentSet = declaration.Name, target = VerifyPlayLauncher.Target,
                startedUtc = ports.UtcNow().ToString("O"),
            };
            var warnings = new List<string>(settings.Notes);
            Debug.Log(LogPrefix + "#" + operation + " start " + declaration.Name + " cache=" + settings.CacheRoot);
            var progress = new LatestProgress(operation);
            // 調停・install は thread pool の上で走らせる（同期 context を持ち込まない）。await の後は呼んだ main thread の context に戻る。
            var result = await Task.Run(() => ports.Acquire(snapshot.Request, settings.Origins, new ContentCacheStore(settings.CacheRoot), progress, token));
            Fill(outcome, result);
            if (result.RemovedInstalls.Count != 0)
                warnings.Add("Installs observed to disappear from the cache during this acquisition (the install's capacity check can remove "
                             + "old installs; other operations may also have removed them): " + string.Join(", ", result.RemovedInstalls));

            ContentBaseSelectionRead selection;
            if (result.State is ContentAcquisitionState.Acquired or ContentAcquisitionState.AlreadyInstalled)
            {
                var entry = new ContentBaseSelectionEntry
                {
                    cacheRoot = ContentBaseSelection.NormalizeCacheRoot(settings.CacheRoot), contentSet = declaration.Name,
                    target = VerifyPlayLauncher.Target, revision = result.Revision!, manifestSha256 = result.ManifestSha256!,
                    targetOrigin = result.TargetOriginId ?? "", bytesOrigin = result.BytesOriginId ?? "",
                    digestAuthority = result.DigestAuthority?.ToString() ?? "", selectedUtc = ports.UtcNow().ToUniversalTime().ToString("O"),
                };
                try
                {
                    ports.SaveSelection(entry);
                    outcome.selectionSaved = true;
                    selection = new ContentBaseSelectionRead(entry, string.Empty);
                }
                catch (Exception ex)
                {
                    warnings.Add("The acquired base could not be recorded (" + ex.Message + "); Play orders the content by install time.");
                    selection = ContentBaseSelection.Read(settings.SelectionPath, settings.CacheRoot, declaration.Name, VerifyPlayLauncher.Target);
                }
            }
            else selection = ContentBaseSelection.Read(settings.SelectionPath, settings.CacheRoot, declaration.Name, VerifyPlayLauncher.Target);

            // Play の入口と同じ選択を走らせて、Play が使う revision を取得の成否と分けて書く。
            var play = PlayEntryCandidates.Select(settings.CacheRoot, declaration, VerifyPlayLauncher.Target, SampleGameBuildPurposes.FirstSceneOf, selection);
            outcome.playRevision = play.Candidate?.Revision ?? "";
            outcome.playReason = PlayReason(play, selection.Entry);
            warnings.AddRange(play.Warnings);
            if (result.State is ContentAcquisitionState.Acquired or ContentAcquisitionState.AlreadyInstalled && outcome.playRevision != result.Revision)
                warnings.Add("Play will not use the acquired " + result.Revision + ": " + (play.Candidate == null ? play.Failure : "it uses " + outcome.playRevision) + ".");
            outcome.warnings = warnings.ToArray();
            outcome.finishedUtc = ports.UtcNow().ToString("O");
            foreach (var warning in outcome.warnings) Debug.LogWarning(LogPrefix + "#" + operation + " " + warning);
            return outcome;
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

        private static void Fill(ContentAcquireOutcome outcome, ContentAcquisitionResult result)
        {
            outcome.state = result.State.ToString();
            outcome.reason = result.Reason;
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

        private static string PlayReason(PlayEntryCandidateSelection play, ContentBaseSelectionEntry? selected)
        {
            if (play.Candidate == null)
                return play.Failure.Length == 0 ? "No content of this declaration is installed." : "No installed content passes verification: " + play.Failure;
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
            if (outcome.revision.Length != 0)
                lines.Add("Target " + outcome.revision + " (" + outcome.digestAuthority + " digest, chosen by " + Or(outcome.targetOrigin, "a pin")
                          + "; bytes from " + Or(outcome.bytesOrigin, "none (already installed)") + ")");
            lines.AddRange(outcome.attempts.Select(x => "  " + x.stage + " " + x.origin + ": " + x.outcome + (x.reason.Length == 0 ? "" : " — " + x.reason)));
            if (outcome.state != "Rejected")
                lines.Add("Play (Built) uses " + Or(outcome.playRevision, "nothing") + ". " + outcome.playReason);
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
        internal static ContentAcquirePorts DefaultPorts() => new(
            () => EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode ? "Stop Play first."
                : EditorApplication.isCompiling || EditorApplication.isUpdating ? "Wait until compiling and asset import finish." : null,
            LoadSettings,
            () => DateTime.UtcNow,
            entry => ContentBaseSelection.Write(ContentBaseSelection.DefaultPath, entry),
            (request, origins, store, progress, token) => ContentAcquisition.AcquireAsync(request, origins, store, token, progress),
            ReloadHold.Take);

        // LockReloadAssemblies は回数を数える。1 回の操作で 1 回だけ Unlock するよう、Dispose を 1 回に限る。
        private sealed class ReloadHold : IDisposable
        {
            private int _released;

            internal static IDisposable Take()
            {
                EditorApplication.LockReloadAssemblies();
                return new ReloadHold();
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _released, 1) == 0) EditorApplication.UnlockReloadAssemblies();
            }
        }

        private static ContentAcquireSettings LoadSettings()
        {
            var delivery = ContentDeliveryWindow.LoadSettings();
            var origin = ContentOriginSettings.Resolve(ContentOriginSettings.SettingsPath, ContentOriginSettings.DefaultRoot);
            return new ContentAcquireSettings(VerifyPlayLauncher.ResolveCacheRoot(delivery.cacheRoot), delivery.budget, PlayEntrySettings.RunPurpose,
                origin.Root, origin.LanBaseUrl, ContentOriginSettings.Origins(origin.Root, origin.LanBaseUrl), ContentBaseSelection.DefaultPath,
                origin.Notes);
        }
    }
}
