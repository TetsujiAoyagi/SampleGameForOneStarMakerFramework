#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using OneStarMaker.Runtime.UISystem;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    internal delegate UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)> SceneLoadBody(
        string identity, SceneResource resource, int priority);

    internal delegate UniTask SceneUnloadBody(string identity, bool backendSceneLoaded);

    /// <summary>
    /// 実体は読めたが、その後で失敗した。段の実行がこれを「確保した後の失敗」に直し、普通の片付けが実体を 1 回返す。
    /// 利用者へは出ない（要求へは <see cref="Exception.InnerException"/> を渡す）。
    /// </summary>
    internal sealed class SceneFailedAfterLoadException : Exception
    {
        internal SceneFailedAfterLoadException(bool backendSceneLoaded, Exception failure)
            : base("The scene was loaded, but preparing it failed.", failure)
        {
            BackendSceneLoaded = backendSceneLoaded;
        }

        internal bool BackendSceneLoaded { get; }
    }

    /// <summary>
    /// 段の実行。factory・hook・実体の I/O・UI・asset の返却を呼び、結果に直して返す。例外は個体に控えて、外へ投げない。
    /// どの段をいつ始めるか、失敗した後にどうするかは中核が決め、ここは寿命の判断を持たない。
    /// </summary>
    internal sealed class SceneStageRunner
    {
        /// <summary>SceneBase へ注入する物。寿命は Director と同じ。</summary>
        internal readonly struct Injection
        {
            internal readonly ISceneQuery Query;
            internal readonly IScenes Scenes;
            internal readonly ISceneVolumeQuery Volumes;
            internal readonly ISceneTransitions Transitions;
            internal readonly bool UseContentDirectory;
            internal readonly string SceneVariant;

            internal Injection(ISceneQuery query, IScenes scenes, ISceneVolumeQuery volumes, ISceneTransitions transitions,
                bool useContentDirectory, string sceneVariant)
            {
                Query = query;
                Scenes = scenes;
                Volumes = volumes;
                Transitions = transitions;
                UseContentDirectory = useContentDirectory;
                SceneVariant = sceneVariant;
            }
        }

        private readonly ISceneFactory _factory;
        private readonly Injection _injection;
        private readonly UICommon _uiCommon;
        private readonly IAssetManagement _assets;
        private readonly CancellationToken _closed;
        private readonly SceneLoadBody _load;
        private readonly SceneUnloadBody _unload;

        internal SceneStageRunner(ISceneFactory factory, in Injection injection, UICommon uiCommon, IAssetManagement assets,
            CancellationToken closed, SceneLoadBody load, SceneUnloadBody unload)
        {
            _factory = factory;
            _injection = injection;
            _uiCommon = uiCommon;
            _assets = assets;
            _closed = closed;
            _load = load;
            _unload = unload;
        }

        private bool IsClosed => _closed.IsCancellationRequested;

        /// <summary>段を 1 つ行う。kernel は、段の途中で呼んだ利用者の code が個体を閉じたかを問うためだけに使う。</summary>
        internal async UniTask<KernelStageResult> Run(SceneKernel kernel, SceneNode node, KernelStage stage)
        {
            try
            {
                return await RunBody(kernel, node, stage);
            }
            catch (SceneFailedAfterLoadException ex)
            {
                node.BackendSceneLoaded = ex.BackendSceneLoaded;
                node.StoreFailure(stage, ex.InnerException!);
                return KernelStageResult.FailedAfterAcquire;
            }
            catch (Exception ex)
            {
                node.StoreFailure(stage, ex);
                if (IsClosed && IsExit(stage) && ex is not ObjectDisposedException)
                {
                    Debug.LogException(ex); // 閉鎖の後は、結果を待つ者が居ない。
                }

                return stage == KernelStage.PhysicalUnload || stage == KernelStage.ScopeRelease ? KernelStageResult.ReleaseFailed
                    : ex is OperationCanceledException ? KernelStageResult.Canceled
                    : KernelStageResult.Failed;
            }
        }

        private static bool IsExit(KernelStage stage)
            => stage is KernelStage.ViewOut or KernelStage.LogicExit or KernelStage.PhysicalUnload or KernelStage.PreLoadExit
                or KernelStage.ScopeRelease;

        private async UniTask<KernelStageResult> RunBody(SceneKernel kernel, SceneNode node, KernelStage stage)
        {
            string identity = node.Instance.Identity;
            if (stage == KernelStage.ScopeRelease)
            {
                // factory が失敗した個体でも、途中で Scene 所有に取った asset を返す。
                // 返却や破棄の中で Director が閉じても、始めた撤去の最後の段は観測に残す（閉じた後の例外で抜けた時を除く）。
                // 終わった個体のやり直しでは残さない（隔離の間の時間を、段の所要に数えない）。
                SceneLifecycleManager? leaving = !node.Instance.IsEnded && node.Lifecycle?.State == SceneState.AfterUnloading
                    ? node.Lifecycle : null;
                _assets.ReleaseScene(identity);
                if (DisposeScene(node))
                {
                    leaving?.CloseCurrentPhase();
                }

                return KernelStageResult.Succeeded;
            }

            if (stage == KernelStage.ScopeCreate)
            {
                CreateScope(node);
                return KernelStageResult.Succeeded;
            }

            SceneBase? scene = node.Scene;
            if (scene == null)
            {
                return KernelStageResult.Succeeded; // factory が失敗した個体の片付け。呼ぶ hook が無い。
            }

            switch (stage)
            {
                case KernelStage.PreLoad:
                    await PreLoad(node, scene);
                    return KernelStageResult.Succeeded;

                case KernelStage.PhysicalLoad:
                    if (!ReportLoadStart(kernel, node))
                    {
                        return KernelStageResult.Canceled; // 実体はまだ何も確保していないので、返す物も無い。
                    }

                    (node.BackendSceneLoaded, node.Roots) = await _load(
                        identity, node.Resource, node.Add?.Priority ?? SceneAddCall.DefaultPriority);
                    return KernelStageResult.Succeeded;

                case KernelStage.Logic:
                    scene.Initialize(node.Roots);
                    if (kernel.IsClosed(node.Facts))
                    {
                        return KernelStageResult.Interrupted;
                    }

                    await scene.ExecuteLoaded(CancellationToken.None);
                    return KernelStageResult.Succeeded;

                case KernelStage.ViewIn:
                    if (scene.UIView != null)
                    {
                        await _uiCommon.AddUIView(identity, scene.UIView, CancellationToken.None);
                    }

                    return KernelStageResult.Succeeded;

                case KernelStage.Stabled:
                    await scene.ExecuteStabled();
                    return KernelStageResult.Succeeded;

                case KernelStage.ViewOut:
                    await _uiCommon.RemoveUIView(identity);
                    return KernelStageResult.Succeeded;

                case KernelStage.LogicExit:
                    await scene.ExecutePreUnLoad();
                    return KernelStageResult.Succeeded;

                case KernelStage.PhysicalUnload:
                    node.Roots = Array.Empty<GameObject>();
                    await _unload(identity, node.BackendSceneLoaded);
                    return KernelStageResult.Succeeded;

                case KernelStage.PreLoadExit:
                    if (node.PreLoadHookStarted)
                    {
                        await scene.ExecuteAfterUnLoad();
                    }

                    return KernelStageResult.Succeeded;

                default:
                    throw new InvalidOperationException("Unknown scene stage: " + stage);
            }
        }

        /// <summary>
        /// SceneBase を作って個体に置き、注入する。factory は利用者の code なので、中で Director を閉じうる。閉じていれば、
        /// 返された物を置かずに破棄する（閉鎖の片付けは済んでいて、もう誰も見ない）。
        /// </summary>
        private void CreateScope(SceneNode node)
        {
            SceneBase scene = _factory.CreateSceneClass(node.Resource, _injection.Query)
                ?? throw new InvalidOperationException($"SceneFactory returned null for: {node.Instance.Identity}");
            node.SetScene(scene);
            if (IsClosed)
            {
                DisposeScene(node);
                return;
            }

            scene.BindAssets(_assets, SceneContentBinding.FromResource(
                node.Resource, _injection.UseContentDirectory, _injection.SceneVariant));
            scene.BindInstance(_injection.Scenes, node.Instance, _injection.Volumes, _injection.Transitions);
        }

        private async UniTask PreLoad(SceneNode node, SceneBase scene)
        {
            var cancel = new CancellationTokenSource();
            node.PreLoadCancel = cancel;
            try
            {
                SceneAddCall? add = node.Add;
                if (add?.Progress != null && !add.PreLoadReported)
                {
                    add.PreLoadReported = true;
                    add.Progress.Report(new SceneLoadProgress(SceneLoadPhase.PreLoadStarted, true, add.Identity));
                    if (IsClosed)
                    {
                        return; // 通知の中で Director が閉じた。scene はもう破棄されている。
                    }
                }

                node.PreLoadHookStarted = true;
                await scene.ExecutePreLoad(cancel.Token);

                // 共有の context は、求められた個体だけに渡す。
                if (node.CreatedBy?.Context is { } context && !IsClosed)
                {
                    scene.SetContext(context);
                }
            }
            finally
            {
                node.PreLoadCancel = null;
            }
        }

        /// <summary>
        /// 求められた個体の進捗へ、PreLoad の完了と実体のロードの開始を知らせる。実体の段は、定義の持ち物の子孫の PreLoad が全部
        /// 終わってから始まるので、「全部の PreLoad が終わった」と言えるのはここである。偽なら、受け手が通知の中で個体か Director を
        /// 閉じたので、ロードを始めない。
        /// </summary>
        private static bool ReportLoadStart(SceneKernel kernel, SceneNode node)
        {
            if (node.CreatedBy is not { Progress: { } progress } own)
            {
                return true;
            }

            progress.Report(new SceneLoadProgress(SceneLoadPhase.PreLoadCompleted, true, own.Identity));
            if (kernel.IsClosed(node.Facts))
            {
                return false;
            }

            progress.Report(new SceneLoadProgress(SceneLoadPhase.UnitySceneLoading, false, own.Identity));
            return !kernel.IsClosed(node.Facts);
        }

        /// <summary>走っている PreLoad へ取消を頼む。利用者の callback の例外は 1 つずつ記録し、撤去は続ける。</summary>
        internal void CancelPreLoad(SceneNode node)
        {
            try
            {
                node.PreLoadCancel?.Cancel();
            }
            catch (AggregateException callbackFailures)
            {
                foreach (Exception failure in callbackFailures.InnerExceptions)
                {
                    LogCleanupFailure(node.Instance, "cancel callback", failure);
                }
            }
        }

        /// <summary>
        /// 個体に SceneBase が残っていれば、外してから 1 回だけ破棄する。Game が上書きする Dispose(bool) の例外は記録して続ける。
        /// 偽を返すのは、破棄の中で Director が閉じ、その後に例外で抜けた時だけ。
        /// </summary>
        internal bool DisposeScene(SceneNode node)
        {
            SceneBase? scene = node.TakeScene();
            if (scene == null)
            {
                return true;
            }

            bool wasClosed = IsClosed;

            try
            {
                scene.Dispose();
            }
            catch (Exception ex) when (IsClosed && !wasClosed)
            {
                Debug.LogException(ex);
                return false;
            }
            catch (Exception ex)
            {
                LogCleanupFailure(node.Instance, "Dispose", ex);
            }

            return true;
        }

        internal static void LogCleanupFailure(SceneInstance instance, string cleanup, Exception ex)
            => Debug.LogError(
                $"[SceneDirector] Cleanup failure: {cleanup} of {instance.Identity} (instance {instance.Sequence}) threw; "
                + $"the rest of that cleanup is skipped and the removal continues: {ex}");
    }
}
