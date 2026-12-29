#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;

namespace OneStarMaker.Editor.Play
{
    public enum CacheWindowAction { Refresh, Trim, Evict, Clear, Verify, SetBudget, ReleaseOwner }

    [InitializeOnLoad]
    internal sealed class CacheWindowController : IDisposable
    {
        private static readonly HashSet<CacheWindowController> Pending = new();
        private static bool _reloading;
        private static (PlayHostRead Host, string SettingsPath, string Root, long Budget, long Version, ContentCacheObservation Observation, bool Stale)? _latest;
        private readonly Func<PlayHostRead> _readHost;
        private readonly Func<PlayHostRead> _readHostForOperation;
        private readonly string _settingsPath;
        private readonly string _defaultRoot;
        private readonly string _owner;
        private readonly Action _changed;
        private readonly Func<string, ContentCacheStore> _openStore;
        private CancellationTokenSource? _cancel;
        private Task<Completion>? _worker;
        private bool _closed;
        private Target? _target;
        private PlayEntryCommandResult _status = new(PlayEntryCommandStatus.Idle);

        static CacheWindowController() => AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;

        internal CacheWindowController(Action changed, Func<PlayHostRead>? host = null, string? settingsPath = null, string? defaultRoot = null,
            string? owner = null, Func<string, ContentCacheStore>? store = null)
        {
            _changed = changed;
            _readHost = host ?? PlayHostAccess.Default.Read;
            _readHostForOperation = host ?? PlayHostAccess.Default.ReadForOperation;
            _settingsPath = Path.GetFullPath(settingsPath ?? ContentDeliverySettings.SettingsPath);
            _defaultRoot = defaultRoot ?? VerifyPlayLauncher.ResolveCacheRoot(null);
            _owner = owner ?? ContentRetentionHost.Owner();
            _openStore = store ?? (root => new ContentCacheStore(root));
        }

        internal string? Root => _target?.Root;
        internal long? CheckoutBudget => _target?.Budget;
        internal ContentCacheObservation? Snapshot { get; private set; }
        internal ContentCacheObservation? ReadResult { get; private set; }
        internal ContentCacheOperationResult? Operation { get; private set; }
        internal (CacheWindowAction Action, ContentRootWriteStatus Status)? Write { get; private set; }
        internal string OperationMessage { get; private set; } = "";
        internal string ObservationMessage { get; private set; } = "";
        internal bool Busy => _worker != null;
        internal long PresentationVersion { get; private set; }
        internal long? SelectionVersion => _target?.Version;
        internal bool Stale => Snapshot != null && (!ReferenceEquals(Snapshot, ReadResult) || ObservationMessage.Length != 0);

        // Verification hooks are captured for this operation only.
        internal Action<ContentCacheStore>? ConfigureStoreForVerification { get; set; }
        internal Action? BeforeTargetCheckForVerification { get; set; }
        internal Action? BeforeObservationForVerification { get; set; }
        internal Action? CompletionConsumedForVerification { get; set; }
        internal Task? WorkerForVerification => _worker;

        internal sealed class Target
        {
            internal Target(PlayHostRead host, string root, long budget, long version)
                => (Host, Root, Budget, Version) = (host, root, budget, version);
            internal PlayHostRead Host { get; }
            internal string Root { get; }
            internal long Budget { get; }
            internal long Version { get; }
            internal bool Same(Target other) => ReferenceEquals(Host, other.Host) && Version == other.Version
                && Budget == other.Budget && string.Equals(Root, other.Root, StringComparison.OrdinalIgnoreCase);
        }

        private sealed class Completion
        {
            internal ContentCacheObservation? Read;
            internal ContentCacheOperationResult? Operation;
            internal (CacheWindowAction Action, ContentRootWriteStatus Status)? Write;
            internal string? Message;
            internal bool Superseded;
            internal bool Started;
            internal bool Cancelled;
        }

        internal void Start(CacheWindowAction action, long bytes = 0) => Start(action, bytes, _target);

        internal void StartWithConfirmation(CacheWindowAction action, Func<bool> confirm)
        {
            var displayed = _target;
            if (_closed || _reloading || Busy || displayed == null) return;
            if (confirm()) Start(action, 0, displayed);
        }

        internal PlayEntryCacheTarget? ReadTarget() => _target == null ? null : new PlayEntryCacheTarget(this, _target);

        internal PlayEntryCommandResult ReadStatus() => _status;

        internal PlayEntryCommandResult Request(CacheWindowAction action, PlayEntryCacheTarget? displayed = null, long bytes = 0,
            Func<PlayEntryCacheTarget, bool>? confirm = null)
        {
            if (_closed || _reloading) return new(PlayEntryCommandStatus.Refused, "The cache session is closed.");
            if (Busy) return new(PlayEntryCommandStatus.Busy, "A cache operation is running.");
            if (!Enum.IsDefined(typeof(CacheWindowAction), action))
                return new(PlayEntryCommandStatus.Refused, "Unknown cache action.");
            var host = _readHostForOperation();
            if (!host.IsReady) return PlayEntryCommandResult.Refused(host.Refusal);
            if (action != CacheWindowAction.Refresh && (displayed == null || !ReferenceEquals(displayed.Session, this)))
                return new(PlayEntryCommandStatus.Refused, "Observe the saved cache selection in this session first.");
            if (action is CacheWindowAction.Clear or CacheWindowAction.ReleaseOwner)
            {
                if (confirm == null) return new(PlayEntryCommandStatus.Refused, "This cache action requires explicit confirmation.");
                if (!confirm(displayed!)) return new(PlayEntryCommandStatus.Cancelled, "The cache action was cancelled.");
                if (_closed || _reloading) return new(PlayEntryCommandStatus.Refused, "The cache session is closed.");
                if (Busy) return new(PlayEntryCommandStatus.Busy, "A cache operation is running.");
            }
            Start(action, bytes, displayed?.Target);
            return _status;
        }

        private void Start(CacheWindowAction action, long bytes, Target? displayed)
        {
            if (_closed || _reloading || Busy) return;
            var host = _readHostForOperation();
            var observation = action == CacheWindowAction.Refresh;
            if (!host.IsReady)
            {
                var reason = host.Refusal?.ForDisplay() ?? "The Play host is unavailable. Verify its registration.";
                if (_target == null) Refuse(observation, reason);
                else Invalidate(observation, reason);
                return;
            }
            if (!observation && displayed == null)
            {
                Refuse(false, "Refresh the saved cache settings before running an operation.");
                return;
            }
            if ((action == CacheWindowAction.SetBudget && bytes <= 0) || (action == CacheWindowAction.Evict && bytes < 0))
            {
                Refuse(false, action == CacheWindowAction.Evict ? "Enter a limit of zero bytes or more." : "Enter a positive budget in bytes.");
                return;
            }

            var accepted = TryReadTarget(host, out var error);
            if (accepted == null)
            {
                ForgetObservation(host);
                Invalidate(observation, error!);
                return;
            }
            if (!observation && displayed?.Same(accepted) != true)
            {
                Invalidate(false, TargetChanged(null));
                return;
            }

            if (!observation)
            {
                // A write can start before the next successful refresh, even if delivery to the window closes.
                ReadResult = null;
                if (PreviousObservation(accepted) is { } previous)
                    PublishObservation(accepted, previous, stale: true);
                PresentationVersion++;
            }
            var configure = ConfigureStoreForVerification;
            var beforeCheck = BeforeTargetCheckForVerification;
            var beforeObservation = BeforeObservationForVerification;
            var completionConsumed = CompletionConsumedForVerification;
            var cancel = new CancellationTokenSource();
            var token = cancel.Token;
            var admission = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var admissionRequested = false;
            PlayRefusal? admissionRefusal = null;
            _cancel = cancel;
            _worker = Task.Run(() => Work(action, accepted, bytes, beforeCheck, RequestAdmission, configure, beforeObservation, token));
            _status = new PlayEntryCommandResult(PlayEntryCommandStatus.Started);
            Pending.Add(this);
            EditorApplication.update += Complete;

            async Task<bool> RequestAdmission()
            {
                // Reload can wait for the worker on the main thread, so cancellation must also release its admission wait.
                using var registration = token.Register(() => admission.TrySetCanceled(token));
                Volatile.Write(ref admissionRequested, true);
                return await admission.Task.ConfigureAwait(false);
            }

            void Complete()
            {
                if (Volatile.Read(ref admissionRequested) && !admission.Task.IsCompleted)
                {
                    try
                    {
                        // The Editor reads the current host and saved selection together before granting the worker access.
                        admission.TrySetResult(ContentDeliverySettings.AdmitCacheOperation(() =>
                        {
                            if (token.IsCancellationRequested) return false;
                            var currentHost = _readHostForOperation();
                            admissionRefusal = currentHost.Refusal;
                            return currentHost.IsReady && TryReadTarget(currentHost, out _) is { } current && accepted.Same(current);
                        }));
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException) { admission.TrySetException(ex); }
                }
                var worker = _worker;
                if (worker == null || !worker.IsCompleted) return;
                EditorApplication.update -= Complete;
                Pending.Remove(this);
                _worker = null;
                _cancel = null;
                cancel.Dispose();
                try
                {
                    if (_closed || _reloading) return;
                    var result = worker.GetAwaiter().GetResult();
                    if (admissionRefusal != null && result.Superseded)
                    {
                        ForgetObservation(accepted.Host);
                        Invalidate(observation, (observation ? "" : "The operation did not start. ") + admissionRefusal.ForDisplay());
                    }
                    else ApplyCompletion(accepted, result, observation);
                }
                finally { completionConsumed?.Invoke(); }
            }

            _changed();
        }

        private void ApplyCompletion(Target accepted, Completion result, bool observation)
        {
            var host = _readHost();
            var current = ReferenceEquals(accepted.Host, host) ? TryReadTarget(host, out _) : null;
            if (current == null || !accepted.Same(current) || result.Superseded)
            {
                if (current == null || (result.Superseded && accepted.Same(current))) ForgetObservation(accepted.Host);
                Invalidate(observation, TargetChanged(result.Started ? accepted.Root : null, observation));
                return;
            }

            if (_target?.Same(accepted) != true) ClearResults();
            _target = accepted;
            if (result.Read != null)
            {
                ReadResult = result.Read;
                Snapshot = result.Read.Status == ContentCacheObservationStatus.Available
                    ? result.Read
                    : Snapshot ?? PreviousObservation(accepted);
                ObservationMessage = result.Read.Reason ?? "";
            }
            else if (observation && result.Message != null)
            {
                ReadResult = null;
                Snapshot ??= PreviousObservation(accepted);
                ObservationMessage = result.Message;
            }
            if (!observation) { Operation = result.Operation; Write = result.Write; OperationMessage = result.Message ?? ""; }
            _status = result.Write?.Status switch
            {
                ContentRootWriteStatus.Written => new(PlayEntryCommandStatus.Completed),
                ContentRootWriteStatus.Busy => new(PlayEntryCommandStatus.Busy, "Wait for the current cache operation and retry."),
                ContentRootWriteStatus.RecordUnreadable => new(PlayEntryCommandStatus.Refused, "Check the shared record and cache permissions before retrying."),
                _ => new PlayEntryCommandResult(result.Operation?.Status switch
                {
                    ContentCacheOperationStatus.Busy => PlayEntryCommandStatus.Busy,
                    ContentCacheOperationStatus.Canceled => PlayEntryCommandStatus.Cancelled,
                    ContentCacheOperationStatus.Unavailable => PlayEntryCommandStatus.Unavailable,
                    _ when result.Read?.Status == ContentCacheObservationStatus.Busy => PlayEntryCommandStatus.Busy,
                    _ when result.Read?.Status == ContentCacheObservationStatus.Unavailable => PlayEntryCommandStatus.Unavailable,
                    _ when result.Cancelled => PlayEntryCommandStatus.Cancelled,
                    _ when result.Message != null => PlayEntryCommandStatus.Unavailable,
                    _ => PlayEntryCommandStatus.Completed,
                }, result.Message ?? result.Read?.Reason ?? ""),
            };
            if (Snapshot != null) PublishObservation(accepted, Snapshot, Stale);
            PresentationVersion++;
            _changed();
        }

        private async Task<Completion> Work(CacheWindowAction action, Target target, long bytes, Action? beforeCheck,
            Func<Task<bool>> admit, Action<ContentCacheStore>? configure, Action? beforeObservation, CancellationToken token)
        {
            var result = new Completion();
            try
            {
                beforeCheck?.Invoke();
                if (!await admit().ConfigureAwait(false))
                {
                    token.ThrowIfCancellationRequested();
                    return new Completion { Superseded = true };
                }
                token.ThrowIfCancellationRequested();
                var store = _openStore(target.Root);
                configure?.Invoke(store);
                token.ThrowIfCancellationRequested();
                result.Started = action != CacheWindowAction.Refresh;
                switch (action)
                {
                    case CacheWindowAction.Trim: result.Operation = store.Trim(target.Budget, token); break;
                    case CacheWindowAction.Evict: result.Operation = store.EvictDetailed(bytes, token); break;
                    case CacheWindowAction.Clear: result.Operation = store.ClearDetailed(token); break;
                    case CacheWindowAction.Verify: result.Operation = store.VerifyDetailed(token); break;
                    case CacheWindowAction.SetBudget: result.Write = (action, store.SetBudget(bytes, token)); break;
                    case CacheWindowAction.ReleaseOwner: result.Write = (action, store.ReleaseOwnerOnly(_owner, token)); break;
                }
                if (!token.IsCancellationRequested)
                {
                    beforeObservation?.Invoke();
                    result.Read = store.Observe();
                }
                return result;
            }
            catch (OperationCanceledException) { result.Cancelled = true; result.Message = "Operation canceled."; }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                result.Message = "Cache unavailable. Check the saved delivery settings and retry. " + ex.Message;
            }
            return result;
        }

        private Target? TryReadTarget(PlayHostRead host, out string? error)
        {
            try
            {
                var saved = ContentDeliverySettings.ReadCacheSelection(_settingsPath);
                var root = string.IsNullOrWhiteSpace(saved.Root) ? _defaultRoot : saved.Root;
                if (!Path.IsPathRooted(root)) throw new InvalidDataException("The saved cache root must be absolute.");
                if (saved.Budget <= 0) throw new InvalidDataException("The saved checkout budget must be positive.");
                var absolute = Path.GetFullPath(root);
                if (absolute.Length > Path.GetPathRoot(absolute)!.Length) absolute = absolute.TrimEnd(Path.DirectorySeparatorChar);
                error = null;
                return new Target(host, absolute, saved.Budget, saved.Version);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                error = "Cache unavailable. Check the saved delivery settings and retry. " + ex.Message;
                return null;
            }
        }

        private ContentCacheObservation? PreviousObservation(Target target)
            => _latest is { } latest && SameSelectionPath(latest.SettingsPath)
                && target.Same(new Target(latest.Host, latest.Root, latest.Budget, latest.Version))
                ? latest.Observation : null;

        private void PublishObservation(Target target, ContentCacheObservation snapshot, bool stale)
            => _latest = (target.Host, _settingsPath, target.Root, target.Budget, target.Version, snapshot, stale);

        private void ForgetObservation(PlayHostRead host)
        {
            if (_latest is { } latest && SameSelectionPath(latest.SettingsPath) && ReferenceEquals(host, latest.Host))
                _latest = null;
        }

        private bool SameSelectionPath(string path) => string.Equals(_settingsPath, path, StringComparison.OrdinalIgnoreCase);

        private static string TargetChanged(string? startedRoot, bool observation = false)
            => "Saved cache settings changed. " +
                (startedRoot != null ? "The operation started at the previous cache root: " + startedRoot + ". "
                    : observation ? "" : "The operation did not start. ") +
                "Refresh before running another operation.";

        private void ClearResults()
        {
            Snapshot = ReadResult = null;
            ObservationMessage = "";
            Operation = null;
            Write = null;
            OperationMessage = "";
        }

        private void Invalidate(bool observation, string reason)
        {
            _target = null;
            ClearResults();
            Refuse(observation, reason);
        }

        private void Refuse(bool observation, string reason)
        {
            _status = new PlayEntryCommandResult(PlayEntryCommandStatus.Refused, reason);
            if (observation) ObservationMessage = reason;
            else { Operation = null; Write = null; OperationMessage = reason; }
            PresentationVersion++;
            _changed();
        }

        internal static PlayStateValue Summary(PlayHostRead? host, string root, long budget,
            string settingsPath = ContentDeliverySettings.SettingsPath)
        {
            if (_latest is { } latest && ReferenceEquals(host, latest.Host) && budget == latest.Budget
                && string.Equals(Path.GetFullPath(settingsPath), latest.SettingsPath, StringComparison.OrdinalIgnoreCase)
                && ContentDeliverySettings.CacheVersion(settingsPath) == latest.Version && Path.IsPathRooted(root))
            {
                try
                {
                    if (string.Equals(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar),
                        latest.Root.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                        return PlayStateValue.Known(CacheWindowPanel.Summary(latest.Observation, latest.Stale));
                }
                catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException) { }
            }
            return PlayStateValue.Unknown(PlayStateKind.Unconfirmed, "Open Content Delivery to observe the cache.");
        }

        // Capture metadata with the rows, so a later repaint cannot label rows with a newer observation.
        internal static (string Root, string Utc, long Version)? StampFor(PlayStateView view)
        {
            if (_latest is not { } latest || view.Policy.CacheRoot.Kind != PlayStateKind.Known
                || view.Policy.CacheObservation.Kind != PlayStateKind.Known
                || view.Policy.CacheObservation.Text != CacheWindowPanel.Summary(latest.Observation, latest.Stale))
                return null;
            var root = Path.GetFullPath(view.Policy.CacheRoot.Text).TrimEnd(Path.DirectorySeparatorChar);
            return string.Equals(root, latest.Root.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase)
                ? (latest.Root, latest.Observation.Utc?.ToString("O") ?? "", latest.Version) : null;
        }

        internal void Cancel() => _cancel?.Cancel();

        public void Dispose()
        {
            _closed = true;
            Cancel();
        }

        private static void BeforeReload()
        {
            _reloading = true;
            if (!RetireWorkers(Pending, ContentAcquirePorts.WaitWithoutThrowing))
                UnityEngine.Debug.LogWarning("[ContentCache] Cache operation interrupted by assembly reload; a previous worker is still running.");
        }

        internal static bool RetireWorkers(IEnumerable<CacheWindowController> windows, Func<Task, TimeSpan, bool> wait)
        {
            var retired = windows.ToArray();
            var workers = retired.Select(x => x._worker).OfType<Task>().ToArray();
            foreach (var window in retired) window.Dispose();
            return workers.Length == 0 || wait(Task.WhenAll(workers), TimeSpan.FromSeconds(5));
        }
    }
}
