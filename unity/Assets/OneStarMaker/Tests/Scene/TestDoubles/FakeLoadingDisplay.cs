#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Tests.SceneSystem.TestDoubles
{
    /// <summary>
    /// ILoadingDisplay のテスト用実装。
    /// Show/Hide の呼び出しを記録し、止める（gate）・投げる（failure）の制御を持つ。
    /// </summary>
    public class FakeLoadingDisplay : ILoadingDisplay
    {
        public int ShowCallCount { get; private set; }
        public int HideCallCount { get; private set; }
        public LoadingDisplayType LastDisplayType { get; private set; }
        public bool IsShowing { get; private set; }

        /// <summary>null でなければ Show はこの完了を待つ。Show の ct で取り消される（OperationCanceledException）。</summary>
        public UniTaskCompletionSource? ShowGate { get; set; }

        /// <summary>null でなければ Show は（gate の後に）この例外を投げる。</summary>
        public Exception? ShowFailure { get; set; }

        /// <summary>null でなければ Hide はこの完了を待つ。</summary>
        public UniTaskCompletionSource? HideGate { get; set; }

        /// <summary>null でなければ Hide は（gate の後に）この例外を投げる。</summary>
        public Exception? HideFailure { get; set; }

        /// <summary>true なら Show の gate の待ちが ct で取り消されても投げずに戻る（取消を受けて表示を打ち切る実装の写し）。</summary>
        public bool ShowReturnsOnCancel { get; set; }

        /// <summary>true なら Show の gate の待ちは ct を見ず、gate が開いた後に ct を見る（取消の後に継続が遅れて走る表示の写し）。
        /// 投げるか戻るかは <see cref="ShowReturnsOnCancel"/> に従う。</summary>
        public bool ShowObservesCancelAfterGate { get; set; }

        /// <summary>Show に呼ばれた時の呼び出し（gate で止まる前）。</summary>
        public Action? OnShow { get; set; }

        /// <summary>Hide に呼ばれた時の呼び出し（gate で止まる前）。</summary>
        public Action? OnHide { get; set; }

        public async UniTask Show(LoadingDisplayType displayType, CancellationToken ct)
        {
            ShowCallCount++;
            LastDisplayType = displayType;
            OnShow?.Invoke();

            if (ShowGate != null)
            {
                if (ShowObservesCancelAfterGate)
                {
                    await ShowGate.Task;
                    if (ShowReturnsOnCancel && ct.IsCancellationRequested)
                    {
                        return;
                    }
                }
                else if (ShowReturnsOnCancel)
                {
                    await ShowGate.Task.AttachExternalCancellation(ct).SuppressCancellationThrow();
                    return;
                }

                await ShowGate.Task.AttachExternalCancellation(ct);
            }

            ct.ThrowIfCancellationRequested();
            if (ShowFailure != null)
            {
                throw ShowFailure;
            }

            IsShowing = true;
        }

        public async UniTask Hide(CancellationToken ct)
        {
            HideCallCount++;
            OnHide?.Invoke();
            if (HideGate != null)
            {
                await HideGate.Task;
            }

            IsShowing = false;
            if (HideFailure != null)
            {
                throw HideFailure;
            }
        }
    }
}
