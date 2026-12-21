#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Kernel;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>
    /// 比べる道具の SceneBase。hook を DirectorDriver の gate で握る（段の対応: OnPreLoadedImpl = PreLoad、
    /// OnInitialize → OnLoadedImpl = Logic、OnStabledImpl = Stabled、OnPreUnLoadedImpl = LogicExit、
    /// OnAfterUnLoadedImpl = PreLoadExit）。個体には Self（Director が登録の直後に結ぶ）で結ぶ。
    /// </summary>
    internal sealed class GatedScene : SceneBase
    {
        private readonly DirectorDriver _driver;

        internal GatedScene(SceneResource resource, ISceneQuery query, ISceneController controller, DirectorDriver driver)
            : base(resource, query, controller)
        {
            _driver = driver;
        }

        internal string Identity => SceneResource.Identity;

        internal bool IsDisposed { get; private set; }

        /// <summary>結ばれた個体。生成の直後（登録の前）は null。</summary>
        internal ISceneInstance? TrySelf()
        {
            try
            {
                return Self;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        /// <summary>今の SceneState（観測の写しの transition と notice のその場の状態）。</summary>
        internal SceneState State => Lifecycle.State;

        protected override UniTask OnPreLoadedImpl(CancellationToken ct) => _driver.Hold(this, KernelStage.PreLoad, ct);

        protected override void OnInitialize() => _driver.LogicInitialize(this);

        protected override UniTask OnLoadedImpl(CancellationToken ct) => _driver.HoldLogic(this, ct);

        protected override UniTask OnStabledImpl() => _driver.Hold(this, KernelStage.Stabled, CancellationToken.None);

        protected override UniTask OnPreUnLoadedImpl() => _driver.Hold(this, KernelStage.LogicExit, CancellationToken.None);

        protected override UniTask OnAfterUnLoadedImpl() => _driver.Hold(this, KernelStage.PreLoadExit, CancellationToken.None);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            IsDisposed = true;
        }
    }

    /// <summary>GatedScene を作る factory。生成の順を DirectorDriver へ渡す（名付けには使わない。名付けは Sequence）。</summary>
    internal sealed class GatedSceneFactory : ISceneFactory
    {
        private readonly DirectorDriver _driver;

        internal GatedSceneFactory(DirectorDriver driver)
        {
            _driver = driver;
        }

        public SceneBase? CreateSceneClass(SceneResource sceneResource, ISceneQuery sceneQuery, ISceneController sceneController)
        {
            var scene = new GatedScene(sceneResource, sceneQuery, sceneController, _driver);
            _driver.OnSceneCreated(scene);
            return scene;
        }
    }
}
