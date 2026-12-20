#nullable enable
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.SceneSystem;
using OneStarMaker.Runtime.SceneSystem.Transitions;
using System;

namespace SampleGame.Common
{
    /// <summary>
    /// 画面の流れ（Title → Home → InGame、Result → Title）。遷移の連鎖は Game が持つ: 前の遷移の結果の後に次の遷移を出す。
    /// 遷移の層は待ち行列を持たず、重なった遷移は Rejected(Busy) で返す。外す Scene は名前でなく個体（自分の祖先）で指す。
    /// </summary>
    public static class SceneFlow
    {
        /// <summary>
        /// Home が着いたら OutGame → InGameSession へ切り替える。初期セルは Switch 後に WorldStreamingController が Focus から載せる。
        /// hook（OnStabled）からは await せずに始める（<see cref="SwitchAfterArrival"/>）。
        /// </summary>
        public static UniTask<SceneTransitionResult?> EnterInGameAfterArrival(ISceneTransitions transitions, ISceneInstance self)
            => SwitchAfterArrival(transitions, self, SceneIds.OutGameScene.idToName(), SceneIds.InGameSession.idToName(), null);

        /// <summary>Result が着いたら InGame → OutGame の名前の Scene へ切り替える。hook からは await せずに始める。</summary>
        public static UniTask<SceneTransitionResult?> EnterOutGameAfterArrival(
            ISceneTransitions transitions, ISceneInstance self, SceneIds toOutGameScene, SceneContext? sceneContext)
            => SwitchAfterArrival(transitions, self, SceneIds.InGame.idToName(), toOutGameScene.idToName(), sceneContext);

        /// <summary>
        /// hook から遷移を出す Scene の手順。OnStabled は同期の仕事だけをしてこれを始め、await せずに戻る（自分を出している遷移は
        /// 自分の Ready を待つので、hook の中で待つと止まる）。順に: (1) 始めた時の進行中の遷移を捕まえる、(2) 自分の Ready を待ち、
        /// 達しなければ出さない、(3) 捕まえた遷移の結果を待つ（状態は問わない）、(4) 自分が IsAvailable でなければ出さない（Ready は到達の事実で、
        /// 今生きている事ではない。自分だけが外された後に、生きている祖先を外さない）、(5) 祖先 <paramref name="ancestor"/> の個体を外して
        /// <paramref name="to"/> を出す。出さなかった時は null。結果が Completed でない時の扱い（ログ）は呼び手が決める。
        /// </summary>
        public static async UniTask<SceneTransitionResult?> SwitchAfterArrival(
            ISceneTransitions transitions, ISceneInstance self, string ancestor, string to, SceneContext? context)
        {
            if (transitions == null)
            {
                throw new ArgumentNullException(nameof(transitions));
            }

            if (self == null)
            {
                throw new ArgumentNullException(nameof(self));
            }

            var captured = transitions.Current;
            if (!await self.WhenReady)
            {
                return null;
            }

            if (captured != null)
            {
                await captured.Result;
            }

            if (!self.IsAvailable)
            {
                return null;
            }

            var from = FindAncestor(self, ancestor);
            return await transitions.Switch(from, to, options: new SceneTransitionOptions { Context = context }).Result;
        }

        /// <summary>
        /// handler（UI の操作）から遷移を出してよいか。自分が Ready に達していて閉じ始めていない（<see cref="ISceneInstance.IsAvailable"/>）、
        /// かつ遷移が進行中でない時だけ true。Ready の前の操作と、遷移の間の連打を Game の側で落とす。
        /// </summary>
        public static bool CanStartSwitch(ISceneInstance self, bool transitionBusy)
        {
            if (self == null)
            {
                throw new ArgumentNullException(nameof(self));
            }

            return self.IsAvailable && !transitionBusy;
        }

        /// <summary>自分の祖先のうち、その名前の個体（Parent を辿る。名前の Find を使わない）。無ければ InvalidOperationException。</summary>
        public static ISceneInstance FindAncestor(ISceneInstance self, string identity)
        {
            if (self == null)
            {
                throw new ArgumentNullException(nameof(self));
            }

            for (var ancestor = self.Parent; ancestor != null; ancestor = ancestor.Parent)
            {
                if (ancestor.Identity == identity)
                {
                    return ancestor;
                }
            }

            throw new InvalidOperationException("'" + self.Identity + "' has no ancestor '" + identity + "'.");
        }
    }
}
