#nullable enable

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    /// <summary>取得の依頼の file の 1 件（公開入口の script が書く。版 1）。依頼は対象の値を持たず、処理の時点の設定で取る。</summary>
    [Serializable]
    internal sealed class ContentAcquireRequestFile
    {
        public int version;
        public string requestId = "";
        public string requestedUtc = "";
        public string source = "";
    }

    /// <summary>
    /// 依頼の待ちの対応: 依頼の処理が待っている取得の操作の id と、処理中の file の依頼の requestId の組 1 件。
    /// 寿命は処理中の file に結ぶ（片付いた時に消す）。製品の保存先は Editor の process の寿命で、domain reload をまたぎ process をまたがない。
    /// </summary>
    [Serializable]
    internal sealed class ContentAcquireRequestWait
    {
        public string requestId = "";
        public string operationId = "";
    }

    /// <summary>上書きしない rename の結果。宛先が既にある失敗とそれ以外の I/O の失敗を分ける。</summary>
    internal enum ContentAcquireRequestMove { Moved, DestinationExists, Failed }

    /// <summary>依頼の処理の外の世界。単体 test が差し替える。</summary>
    internal sealed class ContentAcquireRequestPorts
    {
        internal string RequestPath { get; set; } = ContentAcquireRequests.RequestPath;
        internal string ProcessingPath { get; set; } = ContentAcquireRequests.ProcessingPath;
        internal Func<string, bool> Exists { get; set; } = File.Exists;
        internal Func<string, string> ReadAllText { get; set; } = File.ReadAllText;
        /// <summary>上書きしない rename。失敗の時は理由も返す。</summary>
        internal Func<string, string, (ContentAcquireRequestMove Result, string Reason)> Move { get; set; } = ContentAcquireRequests.MoveNoOverwrite;
        internal Action<string> Delete { get; set; } = File.Delete;
        internal Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;
        /// <summary>
        /// Editor が依頼を処理してよい時: Play でも移行中でもなく、compile・import 中でなく、取得の操作が走っておらず、Play の入口が
        /// 何もしていない（取り消し → 判定 → 再 Play の途中でも取得の待ちでもない）。入口の検証から Play の登録までの間に取得の install を
        /// 入れないための条件。
        /// </summary>
        internal Func<bool> IsIdle { get; set; } = () => false;
        /// <summary>
        /// 新しい依頼を取ってよいか（登録の判定）。偽なら依頼の file を動かさずに残す。理由が空でない時は Warning を続いている間 1 回出す。
        /// 既定は真（登録を配線しない test）。製品は未採用で偽・理由なし、未準備・不正で偽・理由あり。
        /// </summary>
        internal Func<(bool Claim, PlayRefusal? Refusal)> CanClaim { get; set; } = () => (true, null);
        internal Func<ContentAcquireStart> Start { get; set; } =
            () => new ContentAcquireStart(ContentAcquireStartKind.Refused, 0, string.Empty, string.Empty, "Start is not set.");
        internal Func<string> RunningId { get; set; } = () => string.Empty;
        internal Func<string, ContentAcquireOutcome?> FindOutcome { get; set; } = _ => null;
        /// <summary>
        /// 依頼の待ちの対応を読む（無ければ null）。既定は無害な空で、製品の保存先（<see cref="ContentAcquireRequests.SessionWait"/>）は
        /// 配線だけが渡す。口を設定し忘れた processor（test）が同じ process の本物の対応を読み書きしないため。
        /// </summary>
        internal Func<ContentAcquireRequestWait?> ReadWait { get; set; } = () => null;
        /// <summary>依頼の待ちの対応を書く（null は消す）。既定は何もしない。</summary>
        internal Action<ContentAcquireRequestWait?> WriteWait { get; set; } = _ => { };
        internal Action<string> Warn { get; set; } = _ => { };
        internal Action<string> Log { get; set; } = _ => { };
    }

    /// <summary>
    /// 取得の依頼（checkout の hook か利用者が公開入口の script で書く file）を拾って、取得の操作を 1 回走らせる規則。
    /// <para>
    /// 依頼は積み上がる queue ではなく、合流する通知である: 1 つの依頼は「処理の時点の checkout で取得を 1 回走らせよ」で、まだ処理されて
    /// いない古い通知は新しい通知に集約される。処理は依頼の file を処理中の名前へ rename して取るので、処理中に書かれた新しい依頼は元の名前に
    /// 残って次に処理される。処理中の file を元の名前へ戻す時は上書きしない rename の 1 回で行い、宛先が既にある（新しい通知が来た）時だけ
    /// 処理中の file を消す。それ以外の I/O の失敗では残して次の機会に戻し直す（新しい依頼を失わないため）。
    /// </para>
    /// <para>
    /// 消すかどうかは開始の始まり方で決め、結果の状態や理由の文字列では決めない: Deferred は戻す、Refused は Warning を 1 回出して消す
    /// （同じ入力では始まらないので毎秒の再試行にしない）、Started・Joined は終わった時に結果に依らず消す（成功以外は Warning）。
    /// 寿命: メモリに持つのは待っている操作の id で、reload で消える。同じ Editor の process の中の reload をまたぐため、待っている id と
    /// 処理中の依頼の requestId の対応を 1 件、<see cref="ContentAcquireRequestPorts.WriteWait"/> の保存先（製品は SessionState）に書く。
    /// reload の後に処理中の file が残っていれば、対応の requestId が処理中の file と同じ時だけその id の結果を同じ規則で消費する
    /// （利用者の取消・成功・Failed の後の reload で同じ通知を取り直さないため）。対応が無い（process をまたいだ、書けなかった）・違う時は
    /// 処理中の file を戻して処理し直す（at-least-once。取得が済んでいれば AlreadyInstalled で bytes を読まない）。
    /// </para>
    /// <para>
    /// 対応の寿命は待ちではなく処理中の file に結ぶ: 結果を消費して処理中の file を消す枝では、削除が成功した時だけ対応を消す。
    /// 消せなかった時に対応を残すと、次の poll が同じ結果を消費して消し直す（取得し直さない）。対応を先に消すと、残った処理中の file が
    /// 対応の無い file として戻り、利用者の取消が取り直しに変わる。この保証は結果を保持から読める間に限る（押し出されたら戻して処理し直す）。
    /// 照合は requestId が依頼ごとに一意であることに依る（古い対応が残っても別の依頼の結果を消費しない）。
    /// </para>
    /// </summary>
    internal sealed class ContentAcquireRequestProcessor
    {
        internal static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

        private readonly ContentAcquireRequestPorts _ports;
        private string _waitId = string.Empty;
        private DateTime _nextPoll = DateTime.MinValue;
        // 戻す rename の失敗の Warning は、続いている間は 1 回だけ出す。
        private bool _putBackWarned;
        // 処理中の file の削除の失敗と、対応の保存先の失敗の Warning も、続いている間は 1 回だけ出す（印はメモリなので reload の後に 1 回出直しうる）。
        private bool _deleteWarned;
        private bool _waitStoreWarned;
        // 成功以外の結果の Warning を出した操作の id。処理中の file を消し直す間に同じ結果の Warning を繰り返さない。
        private string _outcomeWarnedId = string.Empty;
        // 登録が依頼を取らせない理由の Warning は、続いている間は 1 回だけ出す。
        private bool _claimWarned;

        internal ContentAcquireRequestProcessor(ContentAcquireRequestPorts ports) => _ports = ports ?? throw new ArgumentNullException(nameof(ports));

        /// <summary>処理中の依頼の取得を待っている操作の id（無ければ空）。</summary>
        internal string WaitingFor => _waitId;

        /// <summary>
        /// update の tick。待っている操作の結果は poll の間隔に依らず毎 tick 見る（結果の保持の件数で失わないため）。依頼の file の有無は
        /// 約 1 秒ごとに見る。
        /// </summary>
        internal ContentAcquireStart? Tick()
        {
            if (_waitId.Length != 0)
            {
                CheckWait();
                return null;
            }
            var now = _ports.UtcNow();
            if (now < _nextPoll) return null;
            _nextPoll = now + PollInterval;

            if (_ports.Exists(_ports.ProcessingPath))
            {
                // 待っている操作が無いのに処理中の file がある: 前の domain（reload・前の起動）が処理中のまま失った依頼か、戻せなかった依頼、
                // 消せなかった依頼。同じ依頼の対応があれば、その id の結果で消すか戻すかを決める。無ければ戻して次の poll で処理し直す。
                if (TryResumeWait()) return null;
                if (_ports.CanClaim().Claim) PutBack();
                return null;
            }
            if (!_ports.Exists(_ports.RequestPath) || !_ports.IsIdle()) return null;
            // 新しい依頼の開始の判定は、既存の待ちの回収の後・依頼の file を動かす前（取らない依頼は元の名前のまま残る）。
            var claim = _ports.CanClaim();
            if (!claim.Claim)
            {
                if (claim.Refusal == null) return null;
                if (!_claimWarned)
                {
                    _claimWarned = true;
                    WarnRefusal("The content acquisition request is kept and not processed", claim.Refusal);
                }
                return new ContentAcquireStart(ContentAcquireStartKind.Deferred, string.Empty, claim.Refusal);
            }
            _claimWarned = false;

            var take = _ports.Move(_ports.RequestPath, _ports.ProcessingPath);
            if (take.Result != ContentAcquireRequestMove.Moved) return null;
            var request = Read(_ports.ProcessingPath, out var refusal);
            if (request == null)
            {
                WarnRefusal("The content acquisition request could not be read and was removed", refusal!);
                DeleteProcessing();
                return new ContentAcquireStart(ContentAcquireStartKind.Refused, string.Empty, refusal!);
            }
            var start = _ports.Start();
            switch (start.Kind)
            {
                case ContentAcquireStartKind.Started:
                case ContentAcquireStartKind.Joined:
                    _waitId = start.OperationId;
                    // Start と同じ main thread の同期の区間で書くので、その間に reload は入らない。
                    StoreWait(new ContentAcquireRequestWait { requestId = request.requestId, operationId = start.OperationId });
                    _ports.Log("Request " + request.requestId + " (" + request.source + ") " + start.Kind.ToString().ToLowerInvariant() +
                               " content acquisition #" + start.Operation + ".");
                    break;
                case ContentAcquireStartKind.Deferred:
                    PutBack();
                    break;
                default:
                    _ports.Warn("The content acquisition request " + request.requestId + " was removed because the acquisition cannot start: " +
                                start.Reason + " Fix it, then request again.");
                    DeleteProcessing();
                    break;
            }
            return start;
        }

        private void WarnRefusal(string context, PlayRefusal refusal) =>
            _ports.Warn(context + ": " + refusal.Code + ": " + refusal.ForDisplay());

        private void CheckWait()
        {
            var outcome = _ports.FindOutcome(_waitId);
            if (outcome != null)
            {
                if (outcome.interruption == ContentAcquireInterruptions.CodeUnload)
                {
                    // script の reload の直前に launcher が取り消した 1 回は「取得を 1 回走らせた」に数えない。Deferred と同じく戻し、
                    // reload の後に処理し直す（判定は欄で行い、理由の文では分けない）。戻した後の対応は使わないので消す。
                    _waitId = string.Empty;
                    PutBack();
                    StoreWait(null);
                    return;
                }
                if (outcome.state != nameof(OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionState.Acquired)
                    && outcome.state != nameof(OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionState.AlreadyInstalled)
                    && !string.Equals(_outcomeWarnedId, outcome.operationId, StringComparison.Ordinal))
                {
                    _ports.Warn("Content acquisition #" + outcome.operation + " for the request ended " + outcome.state +
                                (outcome.reason.Length == 0 ? "." : ": " + outcome.reason));
                    _outcomeWarnedId = outcome.operationId;
                }
                _waitId = string.Empty;
                // 対応は処理中の file を消せた時だけ消す。消せなければ残し、次の poll が同じ結果を消費して消し直す（取得し直さない）。
                if (!DeleteProcessing()) return;
                _outcomeWarnedId = string.Empty;
                StoreWait(null);
                return;
            }
            if (string.Equals(_ports.RunningId(), _waitId, StringComparison.Ordinal)) return;
            // 走っていないのに結果が見えない。黙って捨てず、戻して次の機会に処理し直す（取得が済んでいれば bytes を読まない）。
            // 対応は消す: 残すと次の poll が同じ見えない結果を読み、Warning を毎 poll 繰り返す。
            _ports.Warn("The result of content acquisition " + _waitId + " for the request is not available; the request is kept and processed again.");
            _waitId = string.Empty;
            PutBack();
            StoreWait(null);
        }

        /// <summary>
        /// 待っている id が無い時の処理中の file に同じ依頼の対応があれば、その id を待っている id にして結果を消費する（真）。
        /// 対応が無い・読めない・欄が空・requestId が違う・処理中の file が読めない時は偽（呼び手が戻す）。
        /// </summary>
        private bool TryResumeWait()
        {
            ContentAcquireRequestWait? wait;
            try { wait = _ports.ReadWait(); }
            catch (Exception ex)
            {
                WarnWaitStore("read", ex);
                return false;
            }
            // 空の operationId を待つと、走っていない時の空の id と等しく「待つ」に入り、処理中の file が戻らず消えずに残り続ける。
            if (wait == null || string.IsNullOrEmpty(wait.requestId) || string.IsNullOrEmpty(wait.operationId)) return false;
            var request = Read(_ports.ProcessingPath, out _);
            if (request == null || !string.Equals(request.requestId, wait.requestId, StringComparison.Ordinal)) return false;
            _waitId = wait.operationId;
            CheckWait();
            return true;
        }

        /// <summary>対応を書く（null は消す）。失敗は外へ出さず Warning（続いている間は 1 回）。書けなければ待ちはメモリの id で続く。</summary>
        private void StoreWait(ContentAcquireRequestWait? wait)
        {
            try
            {
                _ports.WriteWait(wait);
                _waitStoreWarned = false;
            }
            catch (Exception ex) { WarnWaitStore(wait == null ? "remove" : "write", ex); }
        }

        private void WarnWaitStore(string action, Exception ex)
        {
            if (!_waitStoreWarned)
                _ports.Warn("Could not " + action + " the content acquisition request wait; a reload may process the request again: " + ex.Message);
            _waitStoreWarned = true;
        }

        /// <summary>処理中の file を元の名前へ、上書きしない rename の 1 回で戻す。宛先がある（新しい通知が来た）時だけ処理中の file を消す。</summary>
        private void PutBack()
        {
            var moved = _ports.Move(_ports.ProcessingPath, _ports.RequestPath);
            switch (moved.Result)
            {
                case ContentAcquireRequestMove.Moved:
                    _putBackWarned = false;
                    return;
                case ContentAcquireRequestMove.DestinationExists:
                    _putBackWarned = false;
                    DeleteProcessing();
                    return;
                default:
                    if (!_putBackWarned)
                        _ports.Warn("The content acquisition request being processed could not be put back (" + moved.Reason + "); it is retried.");
                    _putBackWarned = true;
                    return;
            }
        }

        /// <summary>処理中の file を消す。失敗は Warning（続いている間は 1 回）で偽。</summary>
        private bool DeleteProcessing()
        {
            try
            {
                _ports.Delete(_ports.ProcessingPath);
                _deleteWarned = false;
                return true;
            }
            catch (Exception ex)
            {
                if (!_deleteWarned) _ports.Warn("The processed content acquisition request could not be removed: " + ex.Message);
                _deleteWarned = true;
                return false;
            }
        }

        private ContentAcquireRequestFile? Read(string path, out PlayRefusal? refusal)
        {
            try
            {
                var request = JsonUtility.FromJson<ContentAcquireRequestFile>(_ports.ReadAllText(path));
                if (request == null || request.version != 1 || string.IsNullOrEmpty(request.requestId))
                {
                    refusal = PlayRefusal.Create(PlayRefusalCode.AcquireRequestInvalid, "Expected version 1 with a requestId.");
                    return null;
                }
                refusal = null;
                return request;
            }
            catch (Exception ex)
            {
                refusal = PlayRefusal.Create(PlayRefusalCode.AcquireRequestInvalid, ex.Message);
                return null;
            }
        }
    }

    /// <summary>
    /// 取得の依頼の Unity の配線: Editor（batch でない）の update で <see cref="ContentAcquireRequestProcessor"/> を回す。
    /// 依頼の file は checkout の hook か <c>tools/content-acquire-request.ps1</c> が書く。
    /// </summary>
    [InitializeOnLoad]
    internal static class ContentAcquireRequests
    {
        internal const string RequestPath = "UserSettings/OSMContentAcquireRequest.json";
        internal const string ProcessingPath = "UserSettings/OSMContentAcquireRequest.processing.json";
        private const string LogPrefix = "[ContentAcquireRequest] ";

        private static readonly ContentAcquireRequestProcessor Processor = new(ProductPorts());

        internal static ContentAcquireRequestPorts ProductPorts(ContentAcquirePorts? acquire = null, PlayHostAccess? access = null) => new()
        {
            IsIdle = () => !EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling
                           && !EditorApplication.isUpdating && !ContentAcquireLauncher.IsRunning && PlayEntryInterceptor.IsEntryIdle,
            CanClaim = () => CanClaim(access ?? PlayHostAccess.Default),
            Start = () => ContentAcquireLauncher.Start(acquire ?? ContentAcquireLauncher.DefaultPorts(), ContentAcquireTriggers.Request),
            RunningId = () => ContentAcquireLauncher.RunningOperationId,
            FindOutcome = id => ContentAcquireLauncher.TryGetOutcome(id, out var outcome) ? outcome : null,
            ReadWait = SessionWait.Read,
            WriteWait = SessionWait.Write,
            Warn = message => Debug.LogWarning(LogPrefix + message),
            Log = message => Debug.Log(LogPrefix + message),
        };

        /// <summary>依頼を取ってよいかの判定（未採用は黙って取らない、未準備・不正は理由つきで取らない）。</summary>
        internal static (bool Claim, PlayRefusal? Refusal) CanClaim(PlayHostAccess access)
        {
            var read = access.ReadForOperation();
            return (read.IsReady, read.IsUnadopted ? null : read.Refusal);
        }

        static ContentAcquireRequests()
        {
            // batch（content build、test）は依頼を拾わない。依頼は窓のある Editor が処理する。
            if (Application.isBatchMode) return;
            EditorApplication.update += () => Processor.Tick();
        }

        /// <summary>
        /// 依頼の待ちの対応の製品の保存先（<see cref="SessionState"/>、1 件）。domain reload をまたいで残り、Editor の process と共に消える。
        /// 読み書きするのは依頼の処理だけ（配線から ports に渡す）。
        /// </summary>
        internal static class SessionWait
        {
            internal const string SessionKey = "OSM.ContentAcquire.RequestWait.v1";

            /// <summary>対応を読む。無い・形が読めない値は null（「対応が無い」として戻して処理し直す側に倒す）。</summary>
            internal static ContentAcquireRequestWait? Read()
            {
                var json = SessionState.GetString(SessionKey, string.Empty);
                if (string.IsNullOrEmpty(json)) return null;
                try { return JsonUtility.FromJson<ContentAcquireRequestWait>(json); }
                catch (Exception) { return null; }
            }

            /// <summary>対応を書く（上書き）。null は消す。</summary>
            internal static void Write(ContentAcquireRequestWait? wait)
            {
                if (wait == null) SessionState.EraseString(SessionKey);
                else SessionState.SetString(SessionKey, JsonUtility.ToJson(wait));
            }
        }

        /// <summary>上書きしない rename。宛先が既にある時は <see cref="ContentAcquireRequestMove.DestinationExists"/>。</summary>
        internal static (ContentAcquireRequestMove Result, string Reason) MoveNoOverwrite(string source, string destination)
        {
            try
            {
                File.Move(source, destination);
                return (ContentAcquireRequestMove.Moved, string.Empty);
            }
            catch (IOException ex) when (File.Exists(destination))
            {
                return (ContentAcquireRequestMove.DestinationExists, ex.Message);
            }
            catch (Exception ex)
            {
                return (ContentAcquireRequestMove.Failed, ex.Message);
            }
        }
    }
}
