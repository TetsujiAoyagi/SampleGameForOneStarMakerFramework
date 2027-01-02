using DebugStudio.Contracts.Protocol;
using DebugStudio.Core.Services;
using DebugStudio.Core.Stores;

namespace DebugStudio.Core.Tests;

public sealed class InspectionRouteTests
{
    [Fact]
    public void IgnoredDeltasAndDetailsStillReachSubscribersOnce()
    {
        using var logs = new LogStore(2);
        var hierarchy = new HierarchyStore();
        var inspector = new InspectorStore();
        var router = new SessionMessageRouter(logs, hierarchy, inspector, new(), new(), new(DebugStudioCapability.None), _ => { });
        var snapshots = new List<HierarchySnapshotEnvelopeV1>();
        var deltas = new List<HierarchyDeltaEnvelopeV1>();
        var details = new List<InspectorDetailEnvelopeV1>();
        router.HierarchySnapshotReceived += snapshots.Add;
        router.HierarchyDeltaReceived += deltas.Add;
        router.InspectorDetailReceived += details.Add;
        var initial = new HierarchySnapshotEnvelopeV1 { Revision = 2, Nodes = [new() { NodeId = 7 }] };
        router.RouteHierarchySnapshotMessage(initial);
        Assert.Same(initial, Assert.Single(snapshots));
        var selected = hierarchy.SetSelectedNodeId(7);
        Assert.Equal(7, selected.SelectedNodeId);
        static HierarchyDeltaEnvelopeV1 Remove(long revision) => new()
        {
            BaseRevision = revision, Revision = 3,
            Changes = [new() { ChangeKind = HierarchyChangeKind.Remove, NodeId = 7 }],
        };
        var wrong = Remove(1);
        router.RouteHierarchyDeltaMessage(wrong);
        Assert.Equal(selected, hierarchy.GetSnapshotState());
        Assert.Equal(7, Assert.Single(hierarchy.GetSnapshot()).NodeId);
        var valid = Remove(2);
        router.RouteHierarchyDeltaMessage(valid);
        Assert.Null(hierarchy.GetSnapshotState().SelectedNodeId);
        Assert.Empty(hierarchy.GetSnapshot());
        Assert.Equal(new[] { wrong, valid }, deltas);

        inspector.BeginQuery(7, "node", null);
        var ready = new InspectorDetailEnvelopeV1 { TargetId = 7, Revision = 3, State = InspectorDetailState.Ready };
        router.RouteInspectorDetailMessage(ready);
        var current = inspector.GetDocument();
        Assert.Equal(3, current!.Revision);
        var other = new InspectorDetailEnvelopeV1 { TargetId = 8, Revision = 4 };
        var stale = new InspectorDetailEnvelopeV1 { TargetId = 7, Revision = 2 };
        router.RouteInspectorDetailMessage(other);
        Assert.Same(current, inspector.GetDocument());
        router.RouteInspectorDetailMessage(stale);
        Assert.Same(current, inspector.GetDocument());
        Assert.Equal(new[] { ready, other, stale }, details);
    }

    [Fact]
    public void ReentrantSameTargetQueryOwnsItsOwnFailure()
    {
        var store = new InspectorStore();
        InspectorQueryCompletion? second = null;
        void StartSecond(InspectorStoreSnapshot _)
        {
            store.Changed -= StartSecond;
            second = InspectorQueryCompletion.Begin(store, 7, "B", null);
        }
        store.Changed += StartSecond;
        var first = InspectorQueryCompletion.Begin(store, 7, "A", null);
        first.Fail("old failure");
        Assert.Equal("B", store.GetSnapshotState().TargetName);
        Assert.Equal(InspectorDetailState.Pending, store.GetSnapshotState().DetailState);
        second!.Fail("new failure");
        Assert.Equal(InspectorDetailState.Faulted, store.GetSnapshotState().DetailState);
        Assert.Equal("new failure", store.GetSnapshotState().Message);
    }

    [Fact]
    public void LateFailureCannotReplaceAnotherTargetOrCompletedDocument()
    {
        var store = new InspectorStore();
        var old = InspectorQueryCompletion.Begin(store, 7, "A", null);
        var current = InspectorQueryCompletion.Begin(store, 8, "B", null);
        var pending = store.GetDocument();
        old.Fail("old");
        Assert.Same(pending, store.GetDocument());
        store.ApplyDetail(new() { TargetId = 8, State = InspectorDetailState.Ready });
        var ready = store.GetDocument();
        Assert.Equal(InspectorDetailState.Ready, ready!.State);
        current.Fail("late");
        Assert.Same(ready, store.GetDocument());
    }
}
