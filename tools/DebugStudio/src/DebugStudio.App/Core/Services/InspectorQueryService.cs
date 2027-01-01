#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using DebugStudio.App.Core.Models;
using DebugStudio.App.Core.Stores;
using DebugStudio.Contracts.Protocol;

namespace DebugStudio.App.Core.Services;

/// <summary>
/// hierarchy 選択を inspector query へ橋渡しする service。
///
/// <para>
/// ViewModel から transport 呼び出しを直接行うと、
/// 「選択更新」と「問い合わせ状態管理」が混ざりやすい。
/// そこで query 発行と unsupported/faulted へのフォールバックをここへ閉じ込める。
/// </para>
/// </summary>
public sealed class InspectorQueryService
{
    private readonly SessionService _sessionService;
    private readonly CapabilityStateStore _capabilityStateStore;
    private readonly InspectorStore _inspectorStore;
    internal Action? SendEnded { get; init; }

    public InspectorQueryService(
        SessionService sessionService,
        CapabilityStateStore capabilityStateStore,
        InspectorStore inspectorStore)
    {
        _sessionService = sessionService ?? throw new ArgumentNullException(nameof(sessionService));
        _capabilityStateStore = capabilityStateStore ?? throw new ArgumentNullException(nameof(capabilityStateStore));
        _inspectorStore = inspectorStore ?? throw new ArgumentNullException(nameof(inspectorStore));
    }

    public async Task RequestDetailsAsync(
        long targetId,
        string targetName,
        string? targetTypeName,
        CancellationToken cancellationToken = default)
    {
        var attempt = _sessionService.CaptureAttempt();
        var ready = false;
        InspectorDocumentRecord? pending = null;
        var connected = _sessionService.ApplyWhileCurrent(attempt, () =>
        {
            if (targetId <= 0)
            {
                ShowUnavailable();
                return;
            }

            _inspectorStore.BeginQuery(targetId, targetName, targetTypeName);
            pending = _inspectorStore.GetDocument();
            ready = _capabilityStateStore.Supports(DebugStudioCapability.InspectorQuery | DebugStudioCapability.InspectorDetail);
            if (!ready) ShowUnavailable();
        });
        // 切断後も Hierarchy は最後の一覧を残すので、別のノードを選べる。
        // 前の対象の詳細を残さず、要求も Pending も作らずに新しい対象へ応答する。
        if (!connected) _sessionService.ApplyWhileDisconnected(attempt, ShowUnavailable);

        if (!ready) return;

        try
        {
            await _sessionService.SendProtocolMessageAsync(
                attempt,
                DebugSocketMessageType.InspectorQuery,
                new InspectorQueryEnvelopeV1
                {
                    TargetId = targetId,
                    QueryFlags =
                        InspectorQueryFlags.IncludeMetadata |
                        InspectorQueryFlags.IncludeComponents |
                        InspectorQueryFlags.IncludeProperties |
                        InspectorQueryFlags.IncludeRawValues,
                },
                requestId: $"inspector-{targetId}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                token: cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (pending != null)
                _sessionService.ApplyWhileCurrent(attempt, () => _inspectorStore.FailPending(ex.Message, pending));
        }
        finally { SendEnded?.Invoke(); }

        void ShowUnavailable()
        {
            if (targetId <= 0)
                _inspectorStore.SetFaulted(targetId, targetName, targetTypeName, "A valid hierarchy node id is required.");
            else
                _inspectorStore.SetUnsupported(targetId, targetName, targetTypeName,
                    "Unity sender has not negotiated inspector query/detail yet.");
        }
    }
}
