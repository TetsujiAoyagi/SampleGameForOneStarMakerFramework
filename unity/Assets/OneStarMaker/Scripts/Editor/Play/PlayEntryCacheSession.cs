#nullable enable

using System;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Editor.Play
{
    /// <summary>Caller-owned session for explicit cache operations on the checkout's saved selection.</summary>
    public sealed class PlayEntryCacheSession : IDisposable
    {
        private readonly CacheWindowController _controller;

        internal PlayEntryCacheSession(CacheWindowController controller) => _controller = controller;

        public PlayEntryCommandResult Refresh() => _controller.Request(CacheWindowAction.Refresh);

        public PlayEntryCacheTarget? ReadTarget() => _controller.ReadTarget();

        public ContentCacheObservation? ReadObservation() => _controller.ReadResult;

        public ContentCacheOperationResult? ReadOperation() => _controller.Operation;

        public PlayEntryCommandResult ReadStatus() => _controller.ReadStatus();

        public PlayEntryCommandResult Start(CacheWindowAction action, PlayEntryCacheTarget target, long bytes = 0,
            Func<PlayEntryCacheTarget, bool>? confirm = null) => _controller.Request(action, target, bytes, confirm);

        public void Cancel() => _controller.Cancel();

        public void Dispose() => _controller.Dispose();
    }

    /// <summary>Identifies a saved selection observed by a particular cache session.</summary>
    public sealed class PlayEntryCacheTarget
    {
        internal PlayEntryCacheTarget(CacheWindowController session, CacheWindowController.Target target)
        {
            Session = session;
            Target = target;
        }

        internal CacheWindowController Session { get; }
        internal CacheWindowController.Target Target { get; }
        public string Root => Target.Root;
        public long CheckoutBudget => Target.Budget;
    }
}
