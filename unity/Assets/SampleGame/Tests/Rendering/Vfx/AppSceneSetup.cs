#nullable enable

using System;
using System.Reflection;
using NUnit.Framework;
using OneStarMaker.Runtime;
using OneStarMaker.Runtime.AssetManagement;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using OneStarMaker.Runtime.UISystem;

namespace SampleGame.Tests.Rendering.Vfx
{
    /// <summary>
    /// 起動済みの実アプリと同じ設定（UICommon・asset・variant・読み方・ローディング表示）で、test が持つ SceneDirector を作る。
    /// 設定は、アプリの SceneDirector の中の、それを使う所の欄から読む（検証時だけの観測）。製品にはこの読み口を足さない。
    /// 内部の欄の名前に依るのはこの class だけで、欄が無ければ、その名前を挙げて失敗する。
    /// </summary>
    internal sealed class AppSceneSetup
    {
        private readonly UICommon _uiCommon;
        private readonly ILoadingDisplay _loadingDisplay;
        private readonly IAssetManagement _assets;
        private readonly SceneStageRunner.Injection _injection;

        private AppSceneSetup(UICommon uiCommon, ILoadingDisplay loadingDisplay, IAssetManagement assets, SceneStageRunner.Injection injection)
        {
            _uiCommon = uiCommon;
            _loadingDisplay = loadingDisplay;
            _assets = assets;
            _injection = injection;
        }

        /// <summary>アプリの AssetManagement の診断の読み口。</summary>
        internal IAssetDiagnostics AssetDiagnostics => (IAssetDiagnostics)_assets;

        /// <summary>アプリの起動で固定された Variant。</summary>
        internal string SceneVariant => _injection.SceneVariant;

        /// <summary>起動済みのアプリから読む。起動していなければ失敗する。</summary>
        internal static AppSceneSetup Read()
        {
            var initializer = Type.GetType("SampleGame.DependOnAll.AppInitializer, SampleGame.DependOnAll")
                ?.GetField("s_instance", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            Assert.That(initializer, Is.Not.Null, "実アプリの起動 instance が無い");
            var director = FieldOf(typeof(AbstractApplicationInitializer), "_sceneDirector").GetValue(initializer);
            Assert.That(director, Is.Not.Null, "起動の失敗: アプリの SceneDirector が無い");

            var host = Value<SceneKernelHost>(typeof(SceneDirector), "_kernelHost", director!);
            var stages = Value<SceneStageRunner>(typeof(SceneKernelHost), "_stages", host);
            var transitions = Value<SceneTransitions>(typeof(SceneDirector), "_transitions", director!);
            return new AppSceneSetup(
                Value<UICommon>(typeof(SceneStageRunner), "_uiCommon", stages),
                Value<ILoadingDisplay>(typeof(SceneTransitions), "_loadingDisplay", transitions),
                Value<IAssetManagement>(typeof(SceneStageRunner), "_assets", stages),
                Value<SceneStageRunner.Injection>(typeof(SceneStageRunner), "_injection", stages));
        }

        /// <summary>アプリと同じ設定で、渡した factory と Map の SceneDirector を作る。破棄は呼び手が行う。</summary>
        internal SceneDirector CreateDirector(ISceneFactory factory, SceneResourceMap map)
            => new(factory, _uiCommon, map, _loadingDisplay, _assets, _injection.SceneVariant, _injection.UseContentDirectory);

        private static T Value<T>(Type owner, string name, object target)
        {
            var value = FieldOf(owner, name).GetValue(target);
            Assert.That(value, Is.InstanceOf<T>(), $"{owner.Name} の欄 {name} の値");
            return (T)value!;
        }

        private static FieldInfo FieldOf(Type owner, string name)
        {
            var field = owner.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{owner.Name} に欄 {name} が無い。読む先を AppSceneSetup で直す");
            return field!;
        }
    }
}
