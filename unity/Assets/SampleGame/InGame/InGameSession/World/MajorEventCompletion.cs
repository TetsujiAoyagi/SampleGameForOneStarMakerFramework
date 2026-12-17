#nullable enable

using System;

namespace SampleGame.InGame.World
{
    /// <summary>
    /// major Event の完了の通知先。要求の発行元（major Event の driver）が作り、<c>SceneAddOptions.Context</c> で個体に渡す。
    /// <see cref="SeasonMajorEventScene"/> は OnStabled でこれを読み、完了の受付を始める。
    /// </summary>
    /// <remarks>
    /// <c>SceneContext</c> の key は型なので、<see cref="Action"/> を直接入れず、この型で包む。
    /// context は個体を作った要求の物だけが入る（合流した要求の context は捨てられる）。
    /// </remarks>
    internal sealed class MajorEventCompletion
    {
        private readonly Action _onCompleted;

        internal MajorEventCompletion(Action onCompleted)
        {
            _onCompleted = onCompleted ?? throw new ArgumentNullException(nameof(onCompleted));
        }

        /// <summary>完了を発行元へ通知する。</summary>
        internal void Notify() => _onCompleted();
    }
}
