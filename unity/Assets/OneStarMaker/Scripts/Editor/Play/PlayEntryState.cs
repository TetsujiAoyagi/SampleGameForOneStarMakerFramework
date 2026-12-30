#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Editor.Play
{
    public enum PlayEntryCommandStatus { Idle, Started, Joined, Completed, Busy, Cancelled, Refused, Unavailable }

    public sealed class PlayEntryCommandResult
    {
        internal PlayEntryCommandResult(PlayEntryCommandStatus status, string reason = "", PlayRefusalCode? code = null,
            string? nextAction = null, string operationId = "")
        {
            Status = status;
            Reason = reason;
            Code = code;
            NextAction = nextAction ?? "";
            OperationId = operationId;
        }

        public PlayEntryCommandStatus Status { get; }
        public string Reason { get; }
        public PlayRefusalCode? Code { get; }
        public string NextAction { get; }
        public string OperationId { get; }

        internal static PlayEntryCommandResult Refused(PlayRefusal? refusal) =>
            new(PlayEntryCommandStatus.Refused, refusal?.Reason ?? "The Play host is unavailable.", refusal?.Code, refusal?.NextAction);
    }

    public sealed class PlayEntryState
    {
        internal PlayEntryState(PlayStateView view)
        {
            Host = Enum.TryParse<PlayHostState>(view.Policy.Host.Text, out var host) ? host : null;
            Declaration = view.Policy.RunPurpose.Text;
            CacheRoot = view.Policy.CacheRoot.Kind == PlayStateKind.Known ? view.Policy.CacheRoot.Text : null;
            Route = Enum.TryParse<PlayEntryRoute>(view.Policy.Route.Text, out var route) ? route : null;
            Fields = Snapshot(PlayStateRows.Build(view));
        }

        public PlayHostState? Host { get; }
        public string Declaration { get; }
        public string? CacheRoot { get; }
        public PlayEntryRoute? Route { get; }
        public IReadOnlyList<PlayEntryStateField> Fields { get; }

        internal static IReadOnlyList<PlayEntryStateField> Snapshot(IEnumerable<PlayStateRow> rows) =>
            Array.AsReadOnly(rows.Select(row => new PlayEntryStateField(row)).ToArray());
    }

    public sealed class PlayEntryRecordSnapshot
    {
        internal PlayEntryRecordSnapshot(PlayStateView view, string json)
        {
            Json = json;
            Fields = PlayEntryState.Snapshot(PlayStateRows.Build(view).Where(row => row.Section == nameof(view.Record)));
        }

        public string Json { get; }
        public IReadOnlyList<PlayEntryStateField> Fields { get; }
    }

    public sealed class PlayEntryStateField
    {
        internal PlayEntryStateField(PlayStateRow row)
        {
            Key = row.Key;
            Value = row.ValueText;
            Display = row.Text;
            Kind = row.Kind;
        }

        public string Key { get; }
        public string Value { get; }
        public string Display { get; }
        public PlayStateKind Kind { get; }
    }
}
