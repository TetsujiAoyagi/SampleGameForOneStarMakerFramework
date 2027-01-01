#nullable enable

using System;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Editor.Play
{
    /// <summary>Editor main-thread access to Play policy, observations, and explicit operations.</summary>
    public static class PlayEntry
    {
        public static PlayEntryState ReadState() => new(PlayStateReader.Read());

        public static PlayEntryRecordSnapshot ReadLastRecord() => new(PlayStateReader.Read(), PlayEntryRecord.LoadJson());

        public static PlayEntryCommandResult Select(string declaration, PlayEntryRoute route) =>
            SelectWithAccess(PlayHostAccess.Default, declaration, route);

        internal static PlayEntryCommandResult SelectWithAccess(PlayHostAccess access, string declaration, PlayEntryRoute route)
        {
            var read = access.ReadForOperation();
            if (!read.IsReady) return PlayEntryCommandResult.Refused(read.Refusal);
            if (!Enum.IsDefined(typeof(PlayEntryRoute), route) || !read.Host!.TryFind(declaration, out _))
                return new(PlayEntryCommandStatus.Refused, "Select a registered declaration and a known Play route.");

            PlayEntrySettings.SetRunPurpose(read.Host, declaration);
            PlayEntrySettings.Route = route;
            PlayEntryWindow.RefreshToolbar();
            return new(PlayEntryCommandStatus.Completed);
        }

        public static PlayEntryCommandResult StartAcquire()
        {
            var read = PlayHostAccess.Default.ReadForOperation();
            if (!read.IsReady) return PlayEntryCommandResult.Refused(read.Refusal);
            var start = ContentAcquireLauncher.Start(ContentAcquireLauncher.DefaultPorts(read.Host!, null), ContentAcquireTriggers.Manual);
            return new(start.Kind switch
            {
                ContentAcquireStartKind.Started => PlayEntryCommandStatus.Started,
                ContentAcquireStartKind.Joined => PlayEntryCommandStatus.Joined,
                ContentAcquireStartKind.Deferred => PlayEntryCommandStatus.Busy,
                _ => PlayEntryCommandStatus.Refused,
            }, start.Reason, start.Refusal?.Code, start.Refusal?.NextAction, start.OperationId);
        }

        public static PlayEntryCommandResult CancelAcquire(string operationId) =>
            ContentAcquireLauncher.Cancel(operationId)
                ? new(PlayEntryCommandStatus.Cancelled, operationId: operationId)
                : new(PlayEntryCommandStatus.Refused, "The operation ID does not identify the active acquisition.");

        /// <summary>
        /// 選んでいる Run Purpose と同じ名前の pin を読む。Built + local edits が別名の共有ビルドを base にする時の、その共有ビルドの pin ではない。
        /// </summary>
        public static PlayEntryCommandResult ReadPin(out ContentPin? pin)
        {
            pin = null;
            var read = PlayHostAccess.Default.Read();
            if (!read.IsReady) return PlayEntryCommandResult.Refused(read.Refusal);
            var entry = ContentPinFile.Read(ContentPinFile.DefaultPath, PlayEntrySettings.RunPurposeOf(read.Host!), VerifyPlayLauncher.Target);
            pin = entry.Pin;
            return entry.Problem.Length == 0 ? new(PlayEntryCommandStatus.Completed)
                : new(PlayEntryCommandStatus.Unavailable, entry.Problem);
        }

        public static PlayEntryCacheSession OpenCache() => new(new CacheWindowController(() => { }));
    }
}
