#nullable enable

using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem.Kernel;
using OneStarMaker.Runtime.UISystem;

namespace OneStarMaker.Tests.SceneSystem.KernelComparison
{
    /// <summary>比べる道具の UIView の置き場。</summary>
    internal static class GatedViews
    {
        /// <summary>
        /// 比べる道具の UIView。ViewIn・ViewOut を DirectorDriver の gate で握る。UI を付ける台本だけが、
        /// TestableSceneDirector.RootObjectsFactory からこの view を持つ GameObject を返す。GameObject は台本の片付けで破棄する。
        /// 入れ子の型にする: OneStarMaker.Tests は Editor だけの assembly で、file と同じ名前の MonoBehaviour は
        /// 「editor script」として AddComponent を拒まれる（既存の test の偽の UIView と同じ置き方）。
        /// </summary>
        internal sealed class View : UIView
        {
            internal DirectorDriver? Driver;
            internal GatedScene? Owner;

            public override UniTask ViewIn(CancellationToken ct)
                => Driver == null || Owner == null ? UniTask.CompletedTask : Driver.Hold(Owner, KernelStage.ViewIn, ct);

            public override UniTask ViewOut()
                => Driver == null || Owner == null ? UniTask.CompletedTask : Driver.Hold(Owner, KernelStage.ViewOut, CancellationToken.None);
        }
    }
}
