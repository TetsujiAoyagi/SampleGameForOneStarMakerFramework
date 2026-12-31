#nullable enable

using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// Editor を開かずに、pin と設定が指す Content を取り終える batch 入口（夜間の job など）。
    /// <code>
    /// Unity.exe -batchmode -nographics -projectPath unity -executeMethod OneStarMaker.Editor.Play.ContentAcquireBatch.Run -logFile &lt;log&gt;
    /// </code>
    /// <c>-quit</c> を付けない: 取得は update を要るので、付けると取得の途中で Editor が終わる。付いていれば取得を始めずに失敗で終える。
    /// 対象の引数は無い。取る物は窓のボタンや取得の依頼と同じ <see cref="ContentAcquireLauncher"/> が決める。
    /// 取る共有ビルド（供給）は <see cref="SharedBuildChoice"/> が、保存した利用目的と経路などから決める（経路が Built + local edits なら、利用目的と別名の宣言になりうる）。
    /// <para>
    /// 成否の正は process の終了コード（下の定数）。0 は、取得が済み、かつ取得の終わりに選んだ Play の候補の revision が、取得した revision と
    /// 同じ時だけ。供給が別名の時の 0 は候補になった事までを示し、base に使えるかは Play の時の上書きの計画が決める。別名の供給の、単位に
    /// 分けた revision は Play が base に使わないので、取得できても 0 にせず <see cref="ExitPlayUsesAnotherRevision"/> で終える。
    /// 最後に結果を log の 1 行（<c>[ContentAcquireBatch] end</c>）に出す。
    /// </para>
    /// </summary>
    public static class ContentAcquireBatch
    {
        internal const int ExitSuccess = 0;
        internal const int ExitUnexpected = 1;
        internal const int ExitQuitArgument = 2;
        internal const int ExitRefused = 3;
        internal const int ExitAcquireFailed = 4;
        internal const int ExitPlayUsesAnotherRevision = 5;
        internal const int ExitBusyTimeout = 6;
        internal const int ExitReload = 7;

        /// <summary>Editor が忙しくて始められない時に待つ上限。</summary>
        internal static readonly TimeSpan BusyLimit = TimeSpan.FromMinutes(10);
        internal static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(1);

        private const string LogPrefix = "[ContentAcquireBatch] ";

        public static void Run() => new Operation(Ports.Default()).Begin();

        /// <summary>1 回の起動が使う外の口（単体 test が差し替える）。</summary>
        internal sealed class Ports
        {
            internal string[] Arguments = Array.Empty<string>();
            internal Func<DateTime> UtcNow = () => DateTime.UtcNow;
            internal Func<ContentAcquireStart> Start = null!;
            internal Func<string, ContentAcquireOutcome?> FindOutcome = null!;
            internal Func<string> RunningOperationId = null!;
            internal Action<int> Exit = null!;
            internal Action<string> Log = null!;
            internal Action<string> LogError = null!;
            internal Action<EditorApplication.CallbackFunction> AddUpdate = null!;
            internal Action<EditorApplication.CallbackFunction> RemoveUpdate = null!;
            internal Action<AssemblyReloadEvents.AssemblyReloadCallback> AddReload = null!;
            internal Action<AssemblyReloadEvents.AssemblyReloadCallback> RemoveReload = null!;

            internal static Ports Default() => new()
            {
                Arguments = Environment.GetCommandLineArgs(),
                Start = () => ContentAcquireLauncher.Start(ContentAcquireTriggers.Batch),
                FindOutcome = id => ContentAcquireLauncher.TryGetOutcome(id, out var outcome) ? outcome : null,
                RunningOperationId = () => ContentAcquireLauncher.RunningOperationId,
                Exit = EditorApplication.Exit,
                Log = Debug.Log,
                LogError = Debug.LogError,
                AddUpdate = callback => EditorApplication.update += callback,
                RemoveUpdate = callback => EditorApplication.update -= callback,
                AddReload = callback => AssemblyReloadEvents.beforeAssemblyReload += callback,
                RemoveReload = callback => AssemblyReloadEvents.beforeAssemblyReload -= callback,
            };
        }

        /// <summary>
        /// 1 回の起動。寿命は <see cref="Begin"/> から終了の要求まで（購読している 2 つの event だけが参照を持ち、static に残さない）。
        /// 終了の要求は <see cref="End"/> だけが、1 回だけ出す。
        /// </summary>
        internal sealed class Operation
        {
            private readonly Ports _ports;
            private DateTime _begunUtc;
            private DateTime _nextAttemptUtc;
            private string _operationId = string.Empty;
            private bool _ended;

            internal Operation(Ports ports) => _ports = ports;

            internal void Begin()
            {
                Guard(() =>
                {
                    if (_ports.Arguments.Any(x => string.Equals(x, "-quit", StringComparison.OrdinalIgnoreCase)))
                    {
                        End(ExitQuitArgument, null, "-quit ends the Editor before the acquisition finishes. Remove -quit; this entry ends the process itself.");
                        return;
                    }
                    _begunUtc = _nextAttemptUtc = _ports.UtcNow();
                    // 開始より前に購読する。reload をまたぐとこの object は失われ、process を終わらせる者がいなくなる。
                    _ports.AddReload(OnBeforeReload);
                    _ports.AddUpdate(Tick);
                });
            }

            private void Tick() => Guard(() =>
            {
                if (_ended) return;
                if (_operationId.Length == 0) TryStart();
                else Observe();
            });

            private void TryStart()
            {
                var now = _ports.UtcNow();
                if (now < _nextAttemptUtc) return;
                var start = _ports.Start();
                switch (start.Kind)
                {
                    case ContentAcquireStartKind.Started:
                    case ContentAcquireStartKind.Joined:
                        _operationId = start.OperationId;
                        return;
                    case ContentAcquireStartKind.Deferred:
                        if (now - _begunUtc >= BusyLimit)
                            End(ExitBusyTimeout, null, "The acquisition could not start within " + (int)BusyLimit.TotalMinutes + " minutes: " + start.Reason);
                        else _nextAttemptUtc = now + RetryInterval;
                        return;
                    default:
                        End(ExitRefused, null, "The acquisition was refused: " + start.Reason);
                        return;
                }
            }

            private void Observe()
            {
                // 走っているかを先に読む。逆の順だと、2 つの読みの間に終わった操作を「結果が無い」と読む。
                var running = _ports.RunningOperationId() == _operationId;
                var outcome = _ports.FindOutcome(_operationId);
                if (outcome == null)
                {
                    if (!running) End(ExitUnexpected, null, "The result of the acquisition is missing.");
                    return;
                }
                if (outcome.state != "Acquired" && outcome.state != "AlreadyInstalled")
                    End(ExitAcquireFailed, outcome, outcome.reason);
                else if (outcome.revision.Length == 0 || outcome.playRevision != outcome.revision)
                    End(ExitPlayUsesAnotherRevision, outcome, "Play would not use the acquired revision: " + outcome.playReason);
                else End(ExitSuccess, outcome, outcome.reason);
            }

            private void OnBeforeReload() => Guard(() =>
            {
                if (_ended) return;
                // launcher の reload の処理が先に購読しているので、走っていた取得の取消の結果はここで読める。
                var outcome = _operationId.Length == 0 ? null : _ports.FindOutcome(_operationId);
                End(ExitReload, outcome, "Scripts are being reloaded, so the acquisition cannot be followed to its end. Run the batch again.");
            });

            private void End(int code, ContentAcquireOutcome? outcome, string reason)
            {
                if (_ended) return;
                _ended = true;
                try
                {
                    _ports.RemoveUpdate(Tick);
                    _ports.RemoveReload(OnBeforeReload);
                    var line = LogPrefix + "end operationId=" + (outcome?.operationId ?? _operationId) + " trigger=" + (outcome?.trigger ?? ContentAcquireTriggers.Batch) +
                               " state=" + (outcome?.state ?? string.Empty) + " revision=" + (outcome?.revision ?? string.Empty) +
                               " manifestSha256=" + (outcome?.manifestSha256 ?? string.Empty) + " playRevision=" + (outcome?.playRevision ?? string.Empty) +
                               " exitCode=" + code + " reason=" + PlayEntryRecord.ConsoleToken(reason, true);
                    if (code == ExitSuccess) _ports.Log(line);
                    else _ports.LogError(line);
                }
                finally { _ports.Exit(code); }
            }

            // update と reload の callback から例外を漏らすと、誰も process を終わらせない。
            private void Guard(Action body)
            {
                try { body(); }
                catch (Exception ex) { End(ExitUnexpected, null, ex.ToString()); }
            }
        }
    }
}
