#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.UISystem;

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

        /// <summary>OnInitialize の中で実行するカスタムアクション。</summary>
        public Action? InitializeAction { get; set; }

        /// <summary>SearchUIView の中で、探す前に実行するカスタムアクション。</summary>
        public Action? SearchUIViewAction { get; set; }

        public TestSceneBase(SceneResource sceneResource, ISceneQuery sceneQuery) : base(sceneResource, sceneQuery) { }

        /// <summary>この個体へ渡された要求の context。</summary>
        public SceneContext? ContextForTest => Context;

        /// <summary>この Scene 所有（<c>Scene(identity)</c>）のロード。lifecycle の action からテストが呼ぶ。</summary>
        public UniTask<IAssetHandle<T>> LoadSceneScopedAssetForTest<T>(AssetKey key, CancellationToken ct = default)
            where T : UnityEngine.Object
            => LoadSceneScopedAssetAsync<T>(key, ct);

        protected override UIView? SearchUIView()
        {
            SearchUIViewAction?.Invoke();
            return base.SearchUIView();
        }

        protected override void OnInitialize() => InitializeAction?.Invoke();

        protected override async UniTask OnPreLoadedImpl(CancellationToken ct)
        {
            PreLoadCalled = true;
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
        }

        protected override UniTask OnStabledImpl()
        {
            return StabledAction != null ? StabledAction() : UniTask.CompletedTask;
        }

        protected override UniTask OnPreUnLoadedImpl()
        {
            PreUnLoadCalled = true;
            return PreUnLoadAction != null ? PreUnLoadAction() : UniTask.CompletedTask;
        }

        protected override UniTask OnAfterUnLoadedImpl()
        {
            AfterUnLoadCalled = true;
            return AfterUnLoadAction != null ? AfterUnLoadAction() : UniTask.CompletedTask;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            DisposeAction?.Invoke();
        }
    }
}
