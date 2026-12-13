#nullable enable

using Cysharp.Threading.Tasks;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>Scene の個体が終わった理由。</summary>
    public enum SceneLifetimeEnd
    {
        /// <summary>通常の撤去で辞書から外れた（Removed の通知と同じ時点）。</summary>
        Removed,

        /// <summary>ロードの取消後の掃除で辞書から外れた（CancelCleanedUp の通知と同じ時点）。</summary>
        CancelCleanedUp,

        /// <summary>
        /// SceneDirector の解体で追跡を打ち切った。資源の解放や、次の切替を始めてよい事を意味しない。
        /// 実資源の解放は解体の後の ReleaseAll が持つ。
        /// </summary>
        DirectorClosed,
    }

    /// <summary>
    /// SceneDirector が選んだ 1 つの Scene 個体の寿命。同じ参照は同じ個体を表し、同じ名前の次の個体とは別の参照になる。
    /// 個体の終わりを後から何度でも待てる。永続 ID、参照カウント、所有権や解放の権利は渡さない。
    /// </summary>
    public interface ISceneLifetime
    {
        /// <summary>個体の終わり。終わった後に待っても同じ理由で即座に返る。例外や取消では終わらない。</summary>
        UniTask<SceneLifetimeEnd> Ended { get; }
    }

    /// <summary>
    /// SceneDirector が組（ScenePair）ごとに 1 つだけ作る寿命。終わりの理由は通知の前に固定し（Fix）、
    /// 通知の後で待ち手へ一度だけ知らせる（Publish）。こうすると、通知の購読者が同期的に同じ名前へ再入しても、
    /// 旧個体の理由は変わらず、次の個体の寿命とも混ざらない。
    /// 呼び手から SceneBase や Unity の物へ逆に辿れる参照は持たない。
    /// </summary>
    internal sealed class SceneLifetime : ISceneLifetime
    {
        private readonly UniTaskCompletionSource<SceneLifetimeEnd> _ended = new();
        private SceneLifetimeEnd? _reason;

        internal SceneLifetime(string identity)
        {
            Identity = identity;
        }

        /// <summary>診断用の名前。個体の識別には参照の同一性を使う。</summary>
        internal string Identity { get; }

        public UniTask<SceneLifetimeEnd> Ended => _ended.Task;

        /// <summary>終わりの理由が固定済みか（通知前を含む）。</summary>
        internal bool IsFixed => _reason.HasValue;

        /// <summary>終わりの理由を一度だけ固定する。2 度目以降は最初の理由を保つ。</summary>
        internal void Fix(SceneLifetimeEnd reason)
        {
            if (!_reason.HasValue)
            {
                _reason = reason;
            }
        }

        /// <summary>固定した理由を待ち手へ知らせる。未固定なら何もしない。</summary>
        internal void Publish()
        {
            if (_reason.HasValue)
            {
                _ended.TrySetResult(_reason.Value);
            }
        }

        public override string ToString() => "SceneLifetime(" + Identity + ")";
    }
}
