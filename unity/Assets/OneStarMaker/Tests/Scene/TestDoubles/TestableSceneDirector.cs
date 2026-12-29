#nullable enable

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;
using R3;
using UnityEngine;

namespace OneStarMaker.Tests.SceneSystem.TestDoubles
{
    /// <summary>
    /// SceneDirector のテスト用サブクラス。
    /// Unity Scene I/O (Addressables / SceneManager) を排除する。
    /// </summary>
    public class TestableSceneDirector : SceneDirector
    {
        /// <summary>
        /// null でなければ PerformUnitySceneLoad 内でこの TCS の完了を待つ。
        /// テストで Unity ロードの開始から Stable までの状態を検証するためのゲート。
        /// </summary>
        public UniTaskCompletionSource? UnitySceneLoadGate { get; set; }

        /// <summary>
        /// identity 別ゲート。特定シーンの Unity Scene ロードだけを保留する。
        /// 並行 AddScene テストで「親だけロード中」等の状況を作るために使う。
        /// <see cref="UnitySceneLoadGate"/>（全シーン共通）より先に評価される。
        /// </summary>
        public Dictionary<string, UniTaskCompletionSource> SceneLoadGates { get; } = new();

        /// <summary>
        /// PerformUnitySceneLoad の identity 別呼び出し回数。
        /// 並行 AddScene による二重ロード（H-1、21-scene-streaming.md §5）の検出用。
        /// </summary>
        public Dictionary<string, int> UnitySceneLoadCallCounts { get; } = new();

        /// <summary>
        /// 直近の PerformUnitySceneLoad に渡された priority を identity 別に記録する。
        /// T-03 の priority 伝搬検証用。
        /// </summary>
        public Dictionary<string, int> LastLoadPriorities { get; } = new();

        /// <summary>
        /// identity 別 RootObjects。null なら空配列。
        /// Initializing を ViewIn で止めるテストは、ここに UIView 付き GO を返す。
        /// </summary>
        public Func<string, GameObject[]>? RootObjectsFactory { get; set; }

        /// <summary>
        /// PerformUnitySceneUnload の差し込み。Unloading 再開テスト用。
        /// </summary>
        public Func<string, UniTask>? UnitySceneUnloadAction { get; set; }

        /// <summary>PerformUnitySceneUnload が呼ばれた回数。3-Phase Unload の検証用。</summary>
        public int UnloadCallCount { get; private set; }

        /// <summary>Update の活性化の gate の今の規則の写しが持つ、遷移の途中の Scene の名前（<see cref="UpdateActivationGateOracle"/>）。</summary>
        private readonly Dictionary<string, SceneInstance?> _notifiedUnstableSceneIds = new(StringComparer.Ordinal);

        /// <summary>
        /// テスト用 SceneDirector を生成する。
        /// AssetManagement には FakeAssetBackend 入りのインスタンスを渡す想定。
        /// </summary>
        /// <param name="assetManagement">Fake バックエンド入り AssetManagement。</param>
        public TestableSceneDirector(
            ISceneFactory sceneFactory,
            UICommon uiCommon,
            SceneResourceMap sceneResourceMap,
            IAssetManagement assetManagement,
            ILoadingDisplay? loadingDisplay = null,
            string sceneVariant = "")
            : base(sceneFactory, uiCommon, sceneResourceMap, loadingDisplay ?? new NullLoadingDisplay(), assetManagement, sceneVariant)
        {
            // test の購読より先に購読する。通知の順に写しを進め、通知のたびに読み口と突き合わせる。
            // 購読は Director の Dispose（通知の subject の破棄）で終わる。
            OnSceneEvent.Subscribe(CompareWithNotifiedGate);
        }

        /// <summary>
        /// 今の規則の写し（UpdateSystemHost が通知を積み上げていた規則。移行の前の base commit の 113〜146 行）を進め、
        /// 読み口 <see cref="SceneDirector.HasSceneInTransition"/> と突き合わせる。通知の中では投げず、log にも出さない。
        /// </summary>
        private void CompareWithNotifiedGate(SceneEvent sceneEvent)
        {
            try
            {
                switch (sceneEvent.Type)
                {
                    case SceneEventType.StateChanged:
                        if (sceneEvent.State == SceneState.Stable || sceneEvent.State == SceneState.AfterUnloading)
                        {
                            _notifiedUnstableSceneIds.Remove(sceneEvent.SceneIdentify);
                        }
                        else
                        {
                            _notifiedUnstableSceneIds[sceneEvent.SceneIdentify] = sceneEvent.InstanceCore;
                        }

                        break;

                    case SceneEventType.Added:
                    case SceneEventType.Removed:
                    case SceneEventType.CancelCleanedUp:
                        _notifiedUnstableSceneIds.Remove(sceneEvent.SceneIdentify);
                        break;
                }

                if (_notifiedUnstableSceneIds.Count == 0)
                {
                    return;
                }

                UpdateActivationGateOracle.RecordComparison();
                var anyLive = false;
                foreach (var (identity, notified) in _notifiedUnstableSceneIds)
                {
                    var instance = GetCurrentInstance(identity);
                    if (instance == null)
                    {
                        // 解放に失敗して終わった個体は、Removed を出さない。やり直しが成功すると、通知なしに組が消える。
                        if (notified?.End?.Reason == SceneEndReason.ReleaseFailed)
                        {
                            continue;
                        }

                        // 名前が写しに在るのに組が無い。今の規則の別の漏れである。
                        UpdateActivationGateOracle.RecordViolation(
                            "the notified set holds '" + identity + "' but the director has no pair (at " + Describe(sceneEvent) + ")");
                        continue;
                    }

                    // 終わった個体（解放の失敗の隔離）は、新しい gate が閉じない例外（I2）。
                    if (instance is not SceneInstance { IsEnded: true })
                    {
                        anyLive = true;
                    }
                }

                if (anyLive && !HasSceneInTransition)
                {
                    UpdateActivationGateOracle.RecordViolation(
                        "the notified gate is closed by [" + string.Join(", ", _notifiedUnstableSceneIds.Keys)
                        + "] but HasSceneInTransition is false (at " + Describe(sceneEvent) + ")");
                }
            }
            catch (Exception ex)
            {
                UpdateActivationGateOracle.RecordViolation("the comparison threw at " + Describe(sceneEvent) + ": " + ex);
            }
        }

        private static string Describe(SceneEvent sceneEvent)
            => sceneEvent.Type == SceneEventType.StateChanged
                ? sceneEvent.State + ":" + sceneEvent.SceneIdentify
                : sceneEvent.Type + ":" + sceneEvent.SceneIdentify;

        /// <summary>テスト用: 何もしない ILoadingDisplay。</summary>
        private class NullLoadingDisplay : ILoadingDisplay
        {
            public UniTask Show(LoadingDisplayType displayType, System.Threading.CancellationToken ct)
                => UniTask.CompletedTask;
            public UniTask Hide(System.Threading.CancellationToken ct)
                => UniTask.CompletedTask;
        }

        protected override async UniTask<(bool BackendSceneLoaded, GameObject[] RootObjects)>
            PerformUnitySceneLoad(string sceneIdentify, SceneResource sceneResource, int priority)
        {
            LastLoadPriorities[sceneIdentify] = priority;

            UnitySceneLoadCallCounts.TryGetValue(sceneIdentify, out var count);
            UnitySceneLoadCallCounts[sceneIdentify] = count + 1;

            // identity 別ゲートを優先し、無ければ全シーン共通ゲートを見る
            if (SceneLoadGates.TryGetValue(sceneIdentify, out var sceneGate))
            {
                await sceneGate.Task;
            }
            else if (UnitySceneLoadGate != null)
            {
                await UnitySceneLoadGate.Task;
            }

            if (RootObjectsFactory != null)
            {
                return (false, RootObjectsFactory(sceneIdentify));
            }

            // Addressables ロードをスキップ。RootObjects 空で SceneBase ライフサイクルのみ検証
            return (false, Array.Empty<GameObject>());
        }

        /// <summary>
        /// テスト用: 実際の SceneManager / AssetManagement 呼び出しを行わず、呼び出し回数のみ記録。
        /// </summary>
        protected override async UniTask PerformUnitySceneUnload(
            string sceneIdentify, bool addressablesSceneLoaded)
        {
            UnloadCallCount++;
            if (UnitySceneUnloadAction != null)
            {
                await UnitySceneUnloadAction(sceneIdentify);
            }
        }
    }
    /// <summary>
    /// Update の活性化の gate の、今の規則の写しと読み口の突き合わせの記録（test の assembly だけに置く）。
    /// <see cref="TestableSceneDirector"/> が通知のたびに貯め、<see cref="SceneDirectorTestBase"/> が SetUp で空にして TearDown の最後で言明する。
    /// </summary>
    /// <remarks>
    /// 写しと TearDown の言明は、gate の判定を通知の写しから Director の事実の読み取りへ替えた移行の証拠であり、恒久の契約ではない。
    /// 恒久の契約は SceneUpdateActivationGateTests の test である。Director の出口か通知を変える後続の変更は、写しと言明を消して良い。
    /// </remarks>
    internal static class UpdateActivationGateOracle
    {
        private static readonly List<string> s_violations = new();

        /// <summary>写しの集合が空でない時に突き合わせた回数。突き合わせが空振りでない事を確かめる。</summary>
        public static int ComparisonCount { get; private set; }

        public static IReadOnlyList<string> Violations => s_violations;

        public static void Reset()
        {
            s_violations.Clear();
            ComparisonCount = 0;
        }

        internal static void RecordComparison() => ComparisonCount++;

        internal static void RecordViolation(string message) => s_violations.Add(message);
    }
}
