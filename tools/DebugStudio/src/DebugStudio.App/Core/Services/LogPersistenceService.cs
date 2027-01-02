#nullable enable

using System;
using System.Threading.Tasks;
using DebugStudio.App.Core.Infrastructure;
using DebugStudio.Core.Models;
using DebugStudio.Export.Writers;
using DebugStudio.Core.Services;

namespace DebugStudio.App.Core.Services;

/// <summary>
/// SessionMessageRouter から流れる LogRecord を NDJSON rolling file へ自動永続化する service。
/// </summary>
public sealed class LogPersistenceService : IAsyncDisposable
{
    private readonly SessionMessageRouter _messageRouter;
    private readonly RollingLogFileWriter _writer;

    public LogPersistenceService(SessionMessageRouter messageRouter, RollingLogFileWriter writer)
    {
        _messageRouter = messageRouter ?? throw new ArgumentNullException(nameof(messageRouter));
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        _messageRouter.LogReceived += OnLogReceived;
    }

    private void OnLogReceived(LogRecord log)
    {
        _writer.Enqueue(LogRecordExportMapper.ToExportRecord(log));
    }

    public async ValueTask DisposeAsync()
    {
        // The writer flushes what was accepted, also when the unsubscription fails.
        await ReleaseSteps.RunAllAsync(() => _writer.DisposeAsync(), () => _messageRouter.LogReceived -= OnLogReceived).ConfigureAwait(false);
    }
}
