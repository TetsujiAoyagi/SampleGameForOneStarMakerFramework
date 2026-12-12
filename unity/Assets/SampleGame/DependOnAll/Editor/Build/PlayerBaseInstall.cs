#nullable enable

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Build.Selection;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>Player 自身の base の install の結果の種類。</summary>
    internal enum PlayerBaseInstallOutcome
    {
        /// <summary>installer が新しく公開した（壊れた install を修理して公開した時を含む）。</summary>
        Installed,
        /// <summary>同じ revision の有効な install を再利用した（<see cref="ContentInstallResult.AlreadyInstalled"/>）。</summary>
        AlreadyInstalled,
        Failed,
        Cancelled,
        /// <summary>Player の横に transport が無い（install しなかった。cache root も作らない）。</summary>
        TransportMissing,
    }

    /// <summary>Player 自身の base の install の 1 回の結果。</summary>
    internal sealed class PlayerBaseInstallResult
    {
        private PlayerBaseInstallResult(PlayerBaseInstallOutcome outcome, string reason, ContentInstallResult? installed)
        {
            Outcome = outcome; Reason = reason; Installed = installed;
            InstalledKind = installed == null ? string.Empty : KindOf(installed).ToString();
        }

        internal static PlayerBaseInstallResult Succeeded(ContentInstallResult result) =>
            new(KindOf(result ?? throw new ArgumentNullException(nameof(result))), string.Empty, result);

        internal static PlayerBaseInstallResult Failed(string reason) => new(PlayerBaseInstallOutcome.Failed, reason, null);

        /// <param name="succeeded">取消を求めた後に install が成功で終わっていれば、その結果（入口は種類を記録し、process は作らない）。</param>
        internal static PlayerBaseInstallResult Cancelled(ContentInstallResult? succeeded) =>
            new(PlayerBaseInstallOutcome.Cancelled, "The install of the Player's base was cancelled.", succeeded);

        /// <param name="transportDirectory">在るべき transport の directory（入口が <c>detail</c> に出す）。</param>
        internal static PlayerBaseInstallResult TransportMissing(string transportDirectory) =>
            new(PlayerBaseInstallOutcome.TransportMissing, transportDirectory, null);

        internal PlayerBaseInstallOutcome Outcome { get; }
        /// <summary>
        /// install が成功した時の installer の結果（取消の前に成功していた取消を含む）。入口はこれで起動しない（起動に使うのは 2 回目の
        /// 解決の結果だけ）。診断と記録の種類のために持つ。
        /// </summary>
        internal ContentInstallResult? Installed { get; }
        /// <summary><see cref="PlayerBaseInstallOutcome.Failed"/> なら installer の理由、<see cref="PlayerBaseInstallOutcome.TransportMissing"/> なら transport の path。</summary>
        internal string Reason { get; }
        /// <summary>install が成功した時の種類（<c>Installed</c> / <c>AlreadyInstalled</c>）。成功しなければ空。記録の <c>baseInstall</c> に書く。</summary>
        internal string InstalledKind { get; }

        private static PlayerBaseInstallOutcome KindOf(ContentInstallResult result) =>
            result.AlreadyInstalled ? PlayerBaseInstallOutcome.AlreadyInstalled : PlayerBaseInstallOutcome.Installed;
    }

    /// <summary>
    /// install を待つ間の口。製品は <see cref="PlayerBaseInstall.EditorWaitPorts"/>（取消のできる進捗の表示。batch では表示しない）、
    /// test は fake を渡す。
    /// </summary>
    internal sealed class PlayerBaseInstallWaitPorts
    {
        /// <summary>利用者が取消を求めたか。真を返した後は呼ばない。</summary>
        internal Func<bool> CancelRequested { get; set; } = () => false;
        /// <summary>待ちの間の表示（経過の秒の文）。installer は進捗を返さないので、経過だけを出す。</summary>
        internal Action<string> ShowProgress { get; set; } = _ => { };
        /// <summary>表示を消す。待ちの関数は戻る前に必ず 1 回呼ぶ。</summary>
        internal Action ClearProgress { get; set; } = () => { };
        /// <summary>1 回の確認の間に install の終わりを待つ長さ（終われば早く戻る）。</summary>
        internal TimeSpan PollInterval { get; set; } = TimeSpan.FromMilliseconds(100);
    }

    /// <summary>
    /// 遊べる Player の base を、Player と一緒に置かれた transport（<c>artifacts/playable/transport/&lt;identity&gt;</c>）から install する。
    /// 要求を作る関数（<see cref="Request"/>。純粋）、製品の install（<see cref="Install"/>。I/O）、main thread の待ち（<see cref="Wait"/>）を持つ。
    /// <para>
    /// 期待 digest は Player の <c>build-receipt.json</c> の <c>transportManifestSha256</c> で、transport の file から計算し直さない（書き換えられた
    /// transport を自分で正にしない）。再利用・修理・食い違いの判断は installer に任せ、ここに第 2 の判断を置かない。pin・選んだ base の記録・
    /// <c>ContentAcquireLauncher</c> は読まない・呼ばない（Player の base は Player の build に固定されている）。
    /// </para>
    /// </summary>
    internal static class PlayerBaseInstall
    {
        private const string ProgressTitle = "Play Playable Player With Local Edits";

        /// <summary>Player の base の transport の directory。入口の解決と install が同じ式を使う（1 か所）。</summary>
        internal static string TransportDirectoryOf(string playableArtifactsRoot, string playerIdentity) =>
            Path.Combine(playableArtifactsRoot, "transport", playerIdentity);

        /// <summary>
        /// Player の base の install の要求。transport の file を読まない（transport が無くても同じ要求になる）。
        /// <c>Intent</c> は既定の要求（Demand。壊れた install を修理する条件）のまま、守る revision は足さない（今回の対象は installer が常に守る）。
        /// </summary>
        internal static ContentInstallRequest Request(PlayablePlayerChoice player, BuildPurposeDeclaration declaration, string unityVersion, long diskBudgetBytes)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (declaration == null) throw new ArgumentNullException(nameof(declaration));
            return new ContentInstallRequest(player.TransportManifestSha256, declaration.Name, player.Identity, VerifyPlayLauncher.Target, unityVersion,
                VerifyPlayLauncher.RootSchemaVersion, diskBudgetBytes, Array.Empty<string>());
        }

        /// <summary>
        /// 製品の install。transport の <c>transport.json</c> が無ければ install せず <see cref="PlayerBaseInstallOutcome.TransportMissing"/>
        /// （cache root を作らない）。在れば <see cref="Start"/> で始めて <see cref="Wait"/> で待つ。
        /// </summary>
        /// <param name="openSource">transport の directory から取得元を作る（製品は <see cref="LocalContentArtifactSource"/>）。</param>
        internal static PlayerBaseInstallResult Install(string cacheRoot, ContentInstallRequest request, string transportDirectory,
            Func<string, IContentArtifactSource> openSource, PlayerBaseInstallWaitPorts waitPorts)
        {
            if (!File.Exists(Path.Combine(transportDirectory, "transport.json"))) return PlayerBaseInstallResult.TransportMissing(transportDirectory);
            return Wait(token => Start(cacheRoot, request, transportDirectory, openSource, token), waitPorts);
        }

        /// <summary>
        /// installer を thread pool で始める。installer の内部の await は <c>ConfigureAwait(false)</c> を持たないので、main thread（Unity の同期
        /// context の上）で始めると継続が main thread に戻ろうとし、main thread を塞いで待つ <see cref="Wait"/> と互いに待つ。<c>Task.Run</c> の中で
        /// 始めれば同期 context が無く、継続も thread pool で走る。
        /// </summary>
        internal static Task<ContentInstallResult> Start(string cacheRoot, ContentInstallRequest request, string transportDirectory,
            Func<string, IContentArtifactSource> openSource, CancellationToken token) =>
            Task.Run(async () =>
            {
                using var source = openSource(transportDirectory);
                return await new ContentInstaller(new ContentCacheStore(cacheRoot)).InstallAsync(request, source, token);
            });

        /// <summary>
        /// install の終わりを main thread で待つ（modal な待ち。待ちの間は script の reload・Play への移行・入口の 2 回目が起きない）。
        /// <para>
        /// 取消を求められたら token に伝え、install が終わるのを待ってから <see cref="PlayerBaseInstallOutcome.Cancelled"/> を返す。installer は公開の段を
        /// 取消なしで走らせるので、取消の後に成功が返りうる。その時も <c>Cancelled</c> で、成功の種類を一緒に返す。表示・取消の問い合わせが投げても、
        /// token を取り消して install の終わりを待ち、表示を消してから <c>Failed</c> を返す（install を呼び出しの外で走らせ続けない）。
        /// installer の例外は <see cref="ContentDeliveryException"/> を <c>Failed</c>（理由つき）、<see cref="OperationCanceledException"/> を
        /// <c>Cancelled</c>、それ以外も <c>Failed</c>（例外の型と message）に写す。
        /// </para>
        /// </summary>
        /// <param name="start">token を受けて install を始める（製品は <see cref="Start"/>）。</param>
        internal static PlayerBaseInstallResult Wait(Func<CancellationToken, Task<ContentInstallResult>> start, PlayerBaseInstallWaitPorts ports)
        {
            if (start == null) throw new ArgumentNullException(nameof(start));
            if (ports == null) throw new ArgumentNullException(nameof(ports));
            using var cancellation = new CancellationTokenSource();
            var cancelRequested = false;
            Exception? waitFailure = null;
            Task<ContentInstallResult>? task = null;
            Task? settled = null;
            var clock = Stopwatch.StartNew();
            try
            {
                task = start(cancellation.Token) ?? throw new InvalidOperationException("The install returned no task.");
                // 結果に依らず終わりだけを待つ（faulted・canceled の Task の Wait は投げる）。
                settled = task.ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                while (!task.IsCompleted)
                {
                    ports.ShowProgress("Installing the Player's base content... " +
                                       clock.Elapsed.TotalSeconds.ToString("0", CultureInfo.InvariantCulture) + " s");
                    if (!cancelRequested && ports.CancelRequested())
                    {
                        cancelRequested = true;
                        cancellation.Cancel();
                    }
                    settled.Wait(ports.PollInterval);
                }
            }
            catch (Exception ex)
            {
                waitFailure = ex;
            }
            finally
            {
                // 待ちの途中で抜けても、install を呼び出しの外で走らせ続けない（取り消して終わりを待つ）。
                if (task != null && !task.IsCompleted)
                {
                    cancellation.Cancel();
                    settled?.Wait();
                }
                try { ports.ClearProgress(); }
                catch (Exception ex) { waitFailure ??= ex; }
            }

            if (waitFailure != null)
                return PlayerBaseInstallResult.Failed("Waiting for the install failed: " + waitFailure.GetType().Name + ": " + waitFailure.Message);
            var completed = task!;
            var succeeded = completed.Status == TaskStatus.RanToCompletion ? completed.Result : null;
            if (cancelRequested) return PlayerBaseInstallResult.Cancelled(succeeded);
            if (succeeded != null) return PlayerBaseInstallResult.Succeeded(succeeded);
            if (completed.IsCanceled) return PlayerBaseInstallResult.Cancelled(null);
            var error = completed.Exception?.GetBaseException();
            return error switch
            {
                OperationCanceledException => PlayerBaseInstallResult.Cancelled(null),
                ContentDeliveryException delivery => PlayerBaseInstallResult.Failed(delivery.Code + ": " + delivery.Message +
                                                                                    (delivery.InnerException == null ? string.Empty : " (" + delivery.InnerException.Message + ")")),
                null => PlayerBaseInstallResult.Failed("The install ended without a result."),
                _ => PlayerBaseInstallResult.Failed(error.GetType().Name + ": " + error.Message),
            };
        }

        /// <summary>製品の待ちの口。取消のできる進捗の表示を出す（batch では表示せず、取消も起きない）。</summary>
        internal static PlayerBaseInstallWaitPorts EditorWaitPorts(string playerIdentity)
        {
            var cancel = false;
            return new PlayerBaseInstallWaitPorts
            {
                ShowProgress = message =>
                {
                    if (Application.isBatchMode) return;
                    cancel |= EditorUtility.DisplayCancelableProgressBar(ProgressTitle, message + " (Player " + playerIdentity + ")", 0f);
                },
                CancelRequested = () => cancel,
                ClearProgress = () =>
                {
                    if (!Application.isBatchMode) EditorUtility.ClearProgressBar();
                },
            };
        }
    }
}
