#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;

namespace OneStarMaker.Tests.SceneSystem.TestDoubles
{
    /// <summary>
    /// SceneBase のテスト用サブクラス。
    /// ライフサイクルフックの呼び出しを記録し、カスタム動作を注入可能。
    /// </summary>
    public class TestSceneBase : SceneBase
    {
        public bool PreLoadCalled { get; private set; }
        public bool LoadedCalled { get; private set; }
        public bool PreUnLoadCalled { get; private set; }
        public bool AfterUnLoadCalled { get; private set; }

        // 個体ごとの回数。OnPreLoaded を始めた個体に、OnAfterUnLoaded と Dispose がちょうど 1 回ずつ来る事（G4）を数える。
        public int PreLoadCount { get; private set; }
        /// <summary>OnLoaded が正常に終わった回数（始めただけの時は数えない）。</summary>
        public int LoadedEndCount { get; private set; }
        public int PreUnLoadCount { get; private set; }
        public int AfterUnLoadCount { get; private set; }
        public int DisposeCount { get; private set; }

        /// <summary>PreLoad 中に実行するカスタムアクション。キャンセルテスト用。</summary>
        public Func<CancellationToken, UniTask>? PreLoadAction { get; set; }

        /// <summary>OnLoaded 中に実行するカスタムアクション。</summary>
        public Func<CancellationToken, UniTask>? LoadedAction { get; set; }

        /// <summary>OnStabled 中に実行するカスタムアクション。</summary>
        public Func<UniTask>? StabledAction { get; set; }

        /// <summary>OnPreUnLoaded 中に実行するカスタムアクション。</summary>
        public Func<UniTask>? PreUnLoadAction { get; set; }

        /// <summary>OnAfterUnLoaded 中に実行するカスタムアクション。</summary>
        public Func<UniTask>? AfterUnLoadAction { get; set; }

        /// <summary>Dispose(bool) の中で実行するカスタムアクション（片付けの例外の test 用）。</summary>
        public Action? DisposeAction { get; set; }

        public TestSceneBase(SceneResource sceneResource, ISceneQuery sceneQuery, ISceneController sceneController) : base(sceneResource, sceneQuery, sceneController)
        {
            SceneLedger.Created(this, sceneController);
        }

        /// <summary>この SceneBase を持つ個体。Director が結んだ後だけ読める。</summary>
        public ISceneInstance InstanceForTest => Self;

        /// <summary>この Scene 所有（<c>Scene(identity)</c>）のロード。lifecycle の action からテストが呼ぶ。</summary>
        public UniTask<IAssetHandle<T>> LoadSceneScopedAssetForTest<T>(AssetKey key, CancellationToken ct = default)
            where T : UnityEngine.Object
            => LoadSceneScopedAssetAsync<T>(key, ct);

        protected override async UniTask OnPreLoadedImpl(CancellationToken ct)
        {
            PreLoadCalled = true;
            SceneLedger.PreLoadStarted(this);
            PreLoadCount++;
            if (PreLoadAction != null)
            {
                await PreLoadAction(ct);
            }
        }

        protected override async UniTask OnLoadedImpl(CancellationToken ct)
        {
            LoadedCalled = true;
            if (LoadedAction != null)
            {
                await LoadedAction(ct);
            }

            LoadedEndCount++;
        }

        protected override UniTask OnStabledImpl()
        {
            return StabledAction != null ? StabledAction() : UniTask.CompletedTask;
        }

        protected override UniTask OnPreUnLoadedImpl()
        {
            PreUnLoadCalled = true;
            PreUnLoadCount++;
            return PreUnLoadAction != null ? PreUnLoadAction() : UniTask.CompletedTask;
        }

        protected override UniTask OnAfterUnLoadedImpl()
        {
            AfterUnLoadCalled = true;
            AfterUnLoadCount++;
            return AfterUnLoadAction != null ? AfterUnLoadAction() : UniTask.CompletedTask;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            DisposeCount++;
            DisposeAction?.Invoke();
        }
    }
}
