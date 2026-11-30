#nullable enable

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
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
        internal Func<ContentAcquireStart> Start { get; set; } =
            () => new ContentAcquireStart(ContentAcquireStartKind.Refused, 0, string.Empty, string.Empty, "Start is not set.");
        internal Func<string> RunningId { get; set; } = () => string.Empty;
        internal Func<string, ContentAcquireOutcome?> FindOutcome { get; set; } = _ => null;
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
    /// 寿命: メモリに持つのは待っている操作の id だけで、reload で消えても file が残るので、起動と reload の後に処理中の file を戻して処理し直す
    /// （取得が済んでいれば AlreadyInstalled で bytes を読まない）。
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

        internal ContentAcquireRequestProcessor(ContentAcquireRequestPorts ports) => _ports = ports ?? throw new ArgumentNullException(nameof(ports));

        /// <summary>処理中の依頼の取得を待っている操作の id（無ければ空）。</summary>
        internal string WaitingFor => _waitId;

        /// <summary>
        /// update の tick。待っている操作の結果は poll の間隔に依らず毎 tick 見る（結果の保持の件数で失わないため）。依頼の file の有無は
        /// 約 1 秒ごとに見る。
        /// </summary>
        internal void Tick()
        {
            if (_waitId.Length != 0)
            {
                CheckWait();
                return;
            }
            var now = _ports.UtcNow();
            if (now < _nextPoll) return;
            _nextPoll = now + PollInterval;

            if (_ports.Exists(_ports.ProcessingPath))
            {
                // 待っている操作が無いのに処理中の file がある: 前の domain（reload・前の起動）が処理中のまま失った依頼か、戻せなかった依頼。
                // 戻して次の poll で処理し直す。
                PutBack();
                return;
            }
            if (!_ports.Exists(_ports.RequestPath) || !_ports.IsIdle()) return;

            var take = _ports.Move(_ports.RequestPath, _ports.ProcessingPath);
            if (take.Result != ContentAcquireRequestMove.Moved) return;
            var request = Read(_ports.ProcessingPath, out var problem);
            if (request == null)
            {
                _ports.Warn("The content acquisition request could not be read and was removed: " + problem);
                DeleteProcessing();
                return;
            }
            var start = _ports.Start();
            switch (start.Kind)
            {
                case ContentAcquireStartKind.Started:
                case ContentAcquireStartKind.Joined:
                    _waitId = start.OperationId;
                    _ports.Log("Request " + request.requestId + " (" + request.source + ") " + start.Kind.ToString().ToLowerInvariant() +
                               " content acquisition #" + start.Operation + ".");
                    return;
                case ContentAcquireStartKind.Deferred:
                    PutBack();
                    return;
                default:
                    _ports.Warn("The content acquisition request " + request.requestId + " was removed because the acquisition cannot start: " +
                                start.Reason + " Fix it, then request again.");
                    DeleteProcessing();
                    return;
            }
        }

        private void CheckWait()
        {
            var outcome = _ports.FindOutcome(_waitId);
            if (outcome != null)
            {
                if (outcome.interruption == ContentAcquireInterruptions.CodeUnload)
                {
                    // script の reload の直前に launcher が取り消した 1 回は「取得を 1 回走らせた」に数えない。Deferred と同じく戻し、
                    // reload の後に処理し直す（判定は欄で行い、理由の文では分けない）。
                    _waitId = string.Empty;
                    PutBack();
                    return;
                }
                if (outcome.state != nameof(OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionState.Acquired)
                    && outcome.state != nameof(OneStarMaker.Runtime.BuildContent.Distribution.ContentAcquisitionState.AlreadyInstalled))
                    _ports.Warn("Content acquisition #" + outcome.operation + " for the request ended " + outcome.state +
                                (outcome.reason.Length == 0 ? "." : ": " + outcome.reason));
                _waitId = string.Empty;
                DeleteProcessing();
                return;
            }
            if (string.Equals(_ports.RunningId(), _waitId, StringComparison.Ordinal)) return;
            // 走っていないのに結果が見えない。黙って捨てず、戻して次の機会に処理し直す（取得が済んでいれば bytes を読まない）。
            _ports.Warn("The result of content acquisition " + _waitId + " for the request is not available; the request is kept and processed again.");
            _waitId = string.Empty;
            PutBack();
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

        private void DeleteProcessing()
        {
            try { _ports.Delete(_ports.ProcessingPath); }
            catch (Exception ex) { _ports.Warn("The processed content acquisition request could not be removed: " + ex.Message); }
        }

        private ContentAcquireRequestFile? Read(string path, out string problem)
        {
            try
            {
                var request = JsonUtility.FromJson<ContentAcquireRequestFile>(_ports.ReadAllText(path));
                if (request == null || request.version != 1 || string.IsNullOrEmpty(request.requestId))
                {
                    problem = "expected version 1 with a requestId.";
                    return null;
                }
                problem = string.Empty;
                return request;
            }
            catch (Exception ex)
            {
                problem = ex.Message;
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

        private static readonly ContentAcquireRequestProcessor Processor = new(new ContentAcquireRequestPorts
        {
            IsIdle = () => !EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling
                           && !EditorApplication.isUpdating && !ContentAcquireLauncher.IsRunning && PlayEntryInterceptor.IsEntryIdle,
            Start = () => ContentAcquireLauncher.Start(ContentAcquireTriggers.Request),
            RunningId = () => ContentAcquireLauncher.RunningOperationId,
            FindOutcome = id => ContentAcquireLauncher.TryGetOutcome(id, out var outcome) ? outcome : null,
            Warn = message => Debug.LogWarning(LogPrefix + message),
            Log = message => Debug.Log(LogPrefix + message),
        });

        static ContentAcquireRequests()
        {
            // batch（content build、test）は依頼を拾わない。依頼は窓のある Editor が処理する。
            if (Application.isBatchMode) return;
            EditorApplication.update += Processor.Tick;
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
