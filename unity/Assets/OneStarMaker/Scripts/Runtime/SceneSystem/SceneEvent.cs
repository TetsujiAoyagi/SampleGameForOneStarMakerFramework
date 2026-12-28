#nullable enable

using System;
using Cysharp.Text;

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// SceneDirector が発火するイベントの種別。
    /// </summary>
    public enum SceneEventType
    {
        /// <summary>シーンの状態が変化した。</summary>
        StateChanged,

        /// <summary>シーンが Stable に到達した（ロード完了）。</summary>
        Added,

        /// <summary>OnLoaded を終えていた個体が、片付けを全部終えた（名前の枠を空けた後）。</summary>
        Removed,

        /// <summary>OnLoaded を終える前に閉じた個体が、片付けを全部終えた（名前の枠を空けた後）。</summary>
        CancelCleanedUp,

        /// <summary>
        /// 個体が Ready に達した（その個体の OnStabled が例外なく戻った後、個体ごとに 1 回）。<see cref="Added"/> の位置と意味は変えない。
        /// State は Stable なので、型を見ずに State だけで判断する購読者は Added に続いて Stable を見る。
        /// </summary>
        Ready,
    }

    /// <summary>
    /// SceneDirector の Observable が発行するイベント。
    /// immutable な値型として定義し、GC 負荷を最小化する。
    /// テレメトリ用にフェーズ所要時間とタイムスタンプを含む。
    /// </summary>
    public readonly struct SceneEvent
    {
        /// <summary>イベント種別。</summary>
        public SceneEventType Type { get; }

        /// <summary>対象シーンの識別子。</summary>
        public string SceneIdentify { get; }

        /// <summary>イベント発生時点のシーン状態。</summary>
        public SceneState State { get; }

        /// <summary>直前フェーズの所要時間 (ms)。テレメトリ用。</summary>
        public long ElapsedMs { get; }

        /// <summary>イベント発生時刻 (UTC ticks)。テレメトリ用。</summary>
        public long TimestampUtcTicks { get; }

        /// <summary>
        /// この通知が属する個体（世代）。同じ個体の通知は同じ参照を運ぶ。Director が出す通知では必ず入る。
        /// 既存の public constructor で作った通知では null。
        /// </summary>
        public ISceneInstance? Instance => InstanceCore;

        /// <summary>この通知が属する個体の具象。</summary>
        internal SceneInstance? InstanceCore { get; }

        public SceneEvent(SceneEventType type, string sceneIdentify, SceneState state,
            long elapsedMs = 0)
            : this(type, sceneIdentify, state, elapsedMs, null)
        {
        }

        /// <summary>Director が個体を必ず入れる constructor。</summary>
        internal SceneEvent(SceneEventType type, string sceneIdentify, SceneState state, long elapsedMs, SceneInstance? instance)
        {
            Type = type;
            SceneIdentify = sceneIdentify;
            State = state;
            ElapsedMs = elapsedMs;
            TimestampUtcTicks = DateTime.UtcNow.Ticks;
            InstanceCore = instance;
        }

        public override string ToString()
            => ZString.Format("[SceneEvent] {0} {1} ({2}) {3}ms", Type, SceneIdentify, State, ElapsedMs);
    }
}
