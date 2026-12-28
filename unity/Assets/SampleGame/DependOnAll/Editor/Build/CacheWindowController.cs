#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;

namespace SampleGame.DependOnAll.Editor.Build
{
    internal enum CacheWindowAction { Refresh, Trim, Evict, Clear, Verify, SetBudget, ReleaseOwner }

    [InitializeOnLoad]
    internal sealed class CacheWindowController : IDisposable
    {
        private static readonly HashSet<CacheWindowController> Pending = new();
        private static bool _reloading;
        private static (PlayHostRead Host, string SettingsPath, string Root, long Budget, long Version, ContentCacheObservation Observation, bool Stale)? _latest;
        private readonly Func<PlayHostRead> _readHost;
        private readonly string _settingsPath;
        private readonly string _defaultRoot;
        private readonly string _owner;
        private readonly Action _changed;
        private readonly Func<string, ContentCacheStore> _openStore;
        private CancellationTokenSource? _cancel;
        private Task<Completion>? _worker;
        private bool _closed;
        private Target? _target;

        static CacheWindowController() => AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;

        internal CacheWindowController(Action changed, Func<PlayHostRead>? host = null, string? settingsPath = null, string? defaultRoot = null,
            string? owner = null, Func<string, ContentCacheStore>? store = null)
        {
            _changed = changed;
            _readHost = host ?? PlayHostAccess.Default.Read;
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
        internal bool Stale => Snapshot != null && (!ReferenceEquals(Snapshot, ReadResult) || ObservationMessage.Length != 0);

        // Verification binds existing Runtime test hooks to this operation's store only.
        internal Action<ContentCacheStore>? ConfigureStoreForVerification { get; set; }

        private sealed class Target
        {
            internal Target(string root, long budget) => (Root, Budget) = (root, budget);
            internal string Root { get; }
            internal long Budget { get; }
            internal bool Same(Target other) => string.Equals(Root, other.Root, StringComparison.OrdinalIgnoreCase) && Budget == other.Budget;
        }

        private sealed class Completion
        {
            internal Target? Target;
            internal ContentCacheObservation? Read;
            internal ContentCacheOperationResult? Operation;
            internal (CacheWindowAction Action, ContentRootWriteStatus Status)? Write;
            internal string? Message;
            internal bool Superseded;
        }

        internal void Start(CacheWindowAction action, long bytes = 0)
        {
            if (_closed || _reloading || Busy) return;
            var host = _readHost();
            var observation = action == CacheWindowAction.Refresh;
            if (!host.IsReady)
            {
                Refuse(observation, host.Refusal?.ForDisplay() ?? "The Play host is unavailable. Verify its registration.");
                return;
            }
            var expected = _target;
            if (!observation && expected == null)
            {
                Refuse(false, "Refresh the saved cache settings before running an operation.");
                return;
            }
            if ((action == CacheWindowAction.SetBudget && bytes <= 0) || (action == CacheWindowAction.Evict && bytes < 0))
            {
                Refuse(false, action == CacheWindowAction.Evict ? "Enter a limit of zero bytes or more." : "Enter a positive budget in bytes.");
                return;
            }

            var version = ContentDeliverySettings.CacheVersion(_settingsPath);
            if (!observation)
            {
                // The worker can change the cache before a refresh succeeds, even if the window closes or the user cancels.
                ReadResult = null;
                if (_latest is { } latest && expected != null && ReferenceEquals(host, latest.Host)
                    && version == latest.Version && string.Equals(_settingsPath, latest.SettingsPath, StringComparison.OrdinalIgnoreCase)
                    && expected.Same(new Target(latest.Root, latest.Budget)))
                    _latest = (latest.Host, latest.SettingsPath, latest.Root, latest.Budget, latest.Version, latest.Observation, true);
                PresentationVersion++;
            }
            var configure = ConfigureStoreForVerification;
            var cancel = new CancellationTokenSource();
            _cancel = cancel;
            _worker = Task.Run(() => Work(action, expected, bytes, configure, cancel.Token));
            Pending.Add(this);
            EditorApplication.update += Complete;

            void Complete()
            {
                var worker = _worker;
                if (worker == null || !worker.IsCompleted) return;
                EditorApplication.update -= Complete;
                Pending.Remove(this);
                _worker = null;
                _cancel = null;
                cancel.Dispose();
                if (_closed || _reloading) return;
                var result = worker.GetAwaiter().GetResult();
                if (!ReferenceEquals(host, _readHost()) || version != ContentDeliverySettings.CacheVersion(_settingsPath) || result.Superseded)
                {
                    _target = null;
                    Snapshot = ReadResult = null;
                    Operation = null;
                    Refuse(observation, "Saved cache settings changed. Refresh before running another operation.");
                    return;
                }
                if (result.Target is Target selected)
                {
                    if (expected == null || !expected.Same(selected))
                    {
                        Snapshot = ReadResult = null;
                        Operation = null;
                        Write = null;
                        OperationMessage = "";
                    }
                    _target = selected;
                    if (result.Read != null)
                    {
                        ReadResult = result.Read;
                        if (result.Read.Status == ContentCacheObservationStatus.Available) Snapshot = result.Read;
                        ObservationMessage = result.Read.Reason ?? "";
                    }
                }
                if (!observation) { Operation = result.Operation; Write = result.Write; OperationMessage = result.Message ?? ""; }
                else if (result.Message != null) ObservationMessage = result.Message;
                if (_target != null && Snapshot != null)
                    _latest = (host, _settingsPath, _target.Root, _target.Budget, version, Snapshot, Stale);
                PresentationVersion++;
                _changed();
            }

            _changed();
        }

        private Completion Work(CacheWindowAction action, Target? expected, long bytes, Action<ContentCacheStore>? configure, CancellationToken token)
        {
            var result = new Completion();
            try
            {
                var target = ReadTarget();
                if (action != CacheWindowAction.Refresh && expected?.Same(target) != true)
                    return new Completion { Superseded = true };
                result.Target = target;
                var store = _openStore(target.Root);
                configure?.Invoke(store);
                token.ThrowIfCancellationRequested();
                switch (action)
                {
                    case CacheWindowAction.Trim: result.Operation = store.Trim(target.Budget, token); break;
                    case CacheWindowAction.Evict: result.Operation = store.EvictDetailed(bytes, token); break;
                    case CacheWindowAction.Clear: result.Operation = store.ClearDetailed(token); break;
                    case CacheWindowAction.Verify: result.Operation = store.VerifyDetailed(token); break;
                    case CacheWindowAction.SetBudget: result.Write = (action, store.SetBudget(bytes)); break;
                    case CacheWindowAction.ReleaseOwner: result.Write = (action, store.ReleaseOwnerOnly(_owner)); break;
                }
                if (!token.IsCancellationRequested) result.Read = store.Observe();
                try
                {
                    if (!target.Same(ReadTarget())) return new Completion { Superseded = true };
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    return new Completion { Superseded = true };
                }
                return result;
            }
            catch (OperationCanceledException) { result.Message = "Operation canceled."; }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                result.Message = "Cache unavailable. Check the saved delivery settings and retry. " + ex.Message;
            }
            return result;
        }

        private Target ReadTarget()
        {
            var saved = ContentDeliverySettings.ReadCacheSelection(_settingsPath);
            var root = string.IsNullOrWhiteSpace(saved.Root) ? _defaultRoot : saved.Root;
            if (!Path.IsPathRooted(root)) throw new InvalidDataException("The saved cache root must be absolute.");
            if (saved.Budget <= 0) throw new InvalidDataException("The saved checkout budget must be positive.");
            var absolute = Path.GetFullPath(root);
            if (absolute.Length > Path.GetPathRoot(absolute)!.Length) absolute = absolute.TrimEnd(Path.DirectorySeparatorChar);
            return new Target(absolute, saved.Budget);
        }

        private void Refuse(bool observation, string reason)
        {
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
