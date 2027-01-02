using DebugStudio.Core.Models;
using DebugStudio.Core.Stores;

namespace DebugStudio.Core.Services;

/// <summary>送信失敗を、この要求で作った待機中の文書にだけ反映する。</summary>
public sealed class InspectorQueryCompletion
{
    private readonly InspectorStore _store;
    private readonly InspectorDocumentRecord _pending;

    private InspectorQueryCompletion(InspectorStore store, InspectorDocumentRecord pending)
    {
        _store = store;
        _pending = pending;
    }

    public static InspectorQueryCompletion Begin(InspectorStore store, long id, string name, string? type)
    {
        ArgumentNullException.ThrowIfNull(store);
        store.BeginQuery(id, name, type, out var pending);
        return new InspectorQueryCompletion(store, pending);
    }

    public void Fail(string detail) => _store.FailPending(detail, _pending);
}
