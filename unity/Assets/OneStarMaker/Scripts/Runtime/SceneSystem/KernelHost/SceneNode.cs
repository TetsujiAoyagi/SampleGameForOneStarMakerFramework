#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using OneStarMaker.Foundation.Telemetry;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using UnityEngine;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>1 回の Add の値。その Add が作った個体の全部（祖先を含む）が同じ object を持つ。</summary>
    internal sealed class SceneAddCall
    {
        internal readonly string Identity;
        internal readonly CancellationToken Token;
        internal readonly SceneContext? Context;
        internal readonly IProgress<SceneLoadProgress>? Progress;
        internal readonly int Priority;
        internal readonly TelemetryLevel TelemetryLevel;

        /// <summary>PreLoadStarted を報告した（1 回の Add で 1 回。祖先から始まれば、祖先の PreLoad で報告する）。</summary>
        internal bool PreLoadReported;

        internal SceneAddCall(string identity, CancellationToken token, SceneAddOptions? options)
        {
            Identity = identity;
            Token = token;
            Context = options?.Context;
            Progress = options?.Progress;
            Priority = options?.Priority ?? DefaultPriority;
            TelemetryLevel = options?.TelemetryLevel ?? TelemetryLevel.Summary;
        }

        /// <summary>定義の持ち物の子（Add の値を持たない個体）の、実体のロードの優先度。</summary>
        internal const int DefaultPriority = 100;
    }

    /// <summary>
    /// 中核の個体 1 つに付く、外の世界の物（<see cref="KernelInstance.External"/> に置く）。値の入れ物で、判断を持たない。
    /// 段の実行（SceneStageRunner）が書く物と、写し（SceneProjection）が書く物を分けて並べる。
    /// </summary>
    internal sealed class SceneNode
    {
        internal readonly KernelInstance Facts;
        internal readonly SceneInstance Instance;
        internal readonly SceneResource Resource;

        internal SceneNode(KernelInstance facts, SceneInstance instance, SceneResource resource)
        {
            Facts = facts;
            Instance = instance;
            Resource = resource;
        }

        /// <summary>この個体を作った Add。定義の持ち物の子では null。</summary>
        internal SceneAddCall? Add => (SceneAddCall?)Facts.Tag;

        /// <summary>この個体を求めた Add が作った個体なら、その Add（祖先として作られた個体では null）。</summary>
        internal SceneAddCall? CreatedBy => Facts.TagIsForThis ? Add : null;

        internal SceneNode? Parent => (SceneNode?)Facts.Parent?.External;

        // ── 段の実行が書く ──

        /// <summary>
        /// 破棄していない SceneBase。破棄する者は、先に <see cref="TakeScene"/> で外してから Dispose を呼ぶ（破棄の途中で
        /// 閉鎖に再入しても、2 回破棄しない）。
        /// </summary>
        internal SceneBase? Scene { get; private set; }

        /// <summary>SceneBase の状態の持ち主。破棄の後も、終わりの通知が最後の段の長さを読む。</summary>
        internal SceneLifecycleManager? Lifecycle { get; private set; }

        internal CancellationTokenSource? PreLoadCancel;

        /// <summary>PreLoad の hook を呼び始めた（呼んでいなければ、対の OnAfterUnLoaded も呼ばない）。</summary>
        internal bool PreLoadHookStarted;

        internal GameObject[] Roots = Array.Empty<GameObject>();

        /// <summary>
        /// この個体の load が返した実体。読む前と、読めなかった個体では null。unload が終わっても失敗しても消さない: 解放のやり直しが
        /// 同じ実体を返し、content の記録の照会も読む。個体と同じ寿命なので、次に同じ名前で作った個体に古い実体が付かない。
        /// </summary>
        internal ISceneBody? Body;

        private List<KeyValuePair<KernelStage, Exception>>? _firstFailures;

        internal void SetScene(SceneBase scene)
        {
            Scene = scene;
            Lifecycle = scene.Lifecycle;
        }

        internal SceneBase? TakeScene()
        {
            SceneBase? scene = Scene;
            Scene = null;
            return scene;
        }

        /// <summary>
        /// 段の例外を控える（中核の完了は例外を運ばない）。残すのは段ごとの最初の 1 件と最後の 1 件だけで、失敗し続ける解放の
        /// やり直しでも増え続けない。
        /// </summary>
        internal void StoreFailure(KernelStage stage, Exception exception)
        {
            LastFailure = exception;
            if (FailureOf(stage) == null)
            {
                (_firstFailures ??= new List<KeyValuePair<KernelStage, Exception>>(1)).Add(
                    new KeyValuePair<KernelStage, Exception>(stage, exception));
            }
        }

        /// <summary>段を問わず、最後に控えた例外。</summary>
        internal Exception? LastFailure { get; private set; }

        /// <summary>その段の、最初の例外。</summary>
        internal Exception? FailureOf(KernelStage stage)
        {
            if (_firstFailures != null)
            {
                foreach (KeyValuePair<KernelStage, Exception> entry in _firstFailures)
                {
                    if (entry.Key == stage)
                    {
                        return entry.Value;
                    }
                }
            }

            return null;
        }

        // ── 写しが書く ──

        /// <summary>閉じた効果を当てた。</summary>
        internal bool ShownClosed;

        /// <summary>遅らせた Remove を受理した（効くまでの間）。</summary>
        internal bool ShownRemoveDeferred;

        internal bool ShownEnded;

        /// <summary>途中の数に数えている。</summary>
        internal bool CountedInTransition;

        /// <summary>PreUnloading を通った（論理に入った個体の片付け）。終わりの通知の種類を決める。</summary>
        internal bool LeftThroughLogic;

        /// <summary>この個体を対象か祖先に持つ、決着していない要求の数。</summary>
        internal int OpenRequests;

        /// <summary>子孫を求めた要求が一度でも在った。</summary>
        internal bool RequestedBelow;

        internal SceneSpan? LoadSpan;
        internal SceneSpan? UnloadSpan;
    }
}
