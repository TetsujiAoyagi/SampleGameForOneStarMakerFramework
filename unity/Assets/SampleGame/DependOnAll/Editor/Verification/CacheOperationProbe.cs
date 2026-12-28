#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;
using SampleGame.DependOnAll.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Verification
{
    // The driver calls the window's own controller and records actual repaint rows.
    public static class CacheOperationProbe
    {
        private static ContentDeliveryWindow? _window;
        private static readonly string Domain = Guid.NewGuid().ToString("N");
        private const string Target = "StandaloneWindows64-Player";

        private static Task<ContentInstallResult>? _install;
        private static TransferHold? _transfer;

        public static string DomainId() => Domain;

        public static string SetSourceRoute()
        {
            var previous = PlayEntrySettings.Route.ToString();
            PlayEntrySettings.Route = PlayEntryRoute.Source;
            return previous;
        }

        public static string RestoreRoute(string route) => (PlayEntrySettings.Route = Enum.Parse<PlayEntryRoute>(route)).ToString();

        public static string Install(string root, string origin, string set, string revision, bool hold)
        {
            if (_install is { IsCompleted: false }) throw new InvalidOperationException("The previous fixture install is still running.");
            var payload = Encoding.UTF8.GetBytes("Cache operation fixture " + revision);
            var folder = Path.Combine(origin, revision);
            Directory.CreateDirectory(Path.Combine(folder, "content"));
            File.WriteAllBytes(Path.Combine(folder, "content", "payload.bin"), payload);
            var manifest = new ContentTransportManifest
            {
                version = 1, product = "OneStarMaker", contentSet = set, revision = revision, target = Target,
                unityVersion = Application.unityVersion, rootSchemaVersion = 2, playerConfigSchemaVersion = 1,
                files = new[] { new ContentTransportFile { path = "payload.bin", size = payload.Length, sha256 = Digest(payload) } },
            };
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(manifest));
            File.WriteAllBytes(Path.Combine(folder, "transport.json"), bytes);
            var gate = hold ? new TransferHold() : null;
            _transfer = gate;
            var request = new ContentInstallRequest(Digest(bytes), set, revision, Target, 2, 16777216);
            _install = Task.Run(async () =>
            {
                using IContentArtifactSource source = gate != null ? new HeldSource(folder, gate) : new LocalContentArtifactSource(folder);
                return await new ContentInstaller(new ContentCacheStore(root)).InstallAsync(request, source, CancellationToken.None);
            });
            return revision;
        }

        public static string InstallState()
        {
            if (_install == null) return "NotStarted";
            if (_install.IsFaulted) return "Failed|" + _install.Exception!.GetBaseException().Message;
            if (_install.IsCompleted) return "Installed|" + _install.Result.RevisionRoot;
            return _transfer?.Opened.Task.IsCompleted == true ? "StreamOpened" : "Running";
        }

        public static string ReleaseTransfer()
        {
            _transfer?.Release.TrySetResult(true);
            return "Released";
        }

        public static string DeclareRoots(string root, string set, string revision, string origin)
        {
            var store = new ContentCacheStore(root);
            var pin = new ContentRetentionRoot(set, revision, Digest(File.ReadAllBytes(Path.Combine(origin, revision, "transport.json"))));
            return store.DeclareSelection(ContentRetentionHost.Owner(), set, pin) + "|" + store.DeclareSelection("s5c2-other-checkout", set, pin);
        }

        public static string LeasePaths(string revision, string contentPath)
        {
            var type = typeof(ContentRevisionGate).Assembly.GetType("OneStarMaker.Runtime.BuildContent.RevisionProcessLease", throwOnError: true)!;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            var key = (string)type.GetMethod("IdentityKey", flags)!.Invoke(null, new object[] { revision, Target });
            var pathKey = Digest(Encoding.UTF8.GetBytes(Path.GetFullPath(contentPath).ToUpperInvariant()));
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OneStarMaker", "RevisionLocks", "v1");
            return Path.Combine(folder, key + ".lock") + "|" + Path.Combine(folder, pathKey + ".lock");
        }

        public static string TryDeleteLease(string revision, string contentPath)
        {
            var ok = ContentRevisionGate.TryAcquireDelete(revision, Target, contentPath, out var lease, out var failure);
            lease?.Dispose();
            return ok ? "AcquiredAndReleased" : failure.ToString();
        }

        public static string StopBeforePhysicalRemoval(string signals)
        {
            var controller = RequireWindow().Cache!;
            controller.ConfigureStoreForVerification = store =>
            {
                var hook = typeof(ContentCacheStore).GetProperty("BeforePhysicalRemoval", BindingFlags.NonPublic | BindingFlags.Instance)!;
                hook.SetValue(store, (Action<string>)(tombstone =>
                {
                    using var release = new ManualResetEventSlim();
                    using var watcher = new FileSystemWatcher(signals, "release") { EnableRaisingEvents = true };
                    watcher.Created += (_, _) => release.Set();
                    var path = Path.Combine(signals, "release");
                    if (File.Exists(path)) release.Set();
                    File.WriteAllText(Path.Combine(signals, "renamed"), Domain + "|" + tombstone);
                    try
                    {
                        if (!release.Wait(TimeSpan.FromMinutes(2))) throw new IOException("The external release signal timed out.");
                        File.WriteAllText(Path.Combine(signals, "resumed"), Domain + "|InjectedPhysicalFailure");
                        throw new IOException("Fixture failure after rename.");
                    }
                    catch (ThreadAbortException)
                    {
                        File.WriteAllText(Path.Combine(signals, "interrupted"), Domain);
                        throw;
                    }
                }));
            };
            return Domain;
        }

        private static string Digest(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        private sealed class TransferHold
        {
            internal readonly TaskCompletionSource<bool> Opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
            internal readonly TaskCompletionSource<bool> Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        private sealed class HeldSource : IContentArtifactSource
        {
            private readonly LocalContentArtifactSource _source;
            private readonly TransferHold _hold;

            internal HeldSource(string folder, TransferHold hold) => (_source, _hold) = (new LocalContentArtifactSource(folder), hold);

            public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken token)
            {
                var stream = await _source.OpenReadAsync(relativePath, token);
                if (relativePath == "content/payload.bin")
                {
                    _hold.Opened.TrySetResult(true);
                    await _hold.Release.Task;
                }
                return stream;
            }

            public void Dispose() => _source.Dispose();
        }

        public static string Open()
        {
            ContentDeliveryWindow.Open();
            _window = EditorWindow.GetWindow<ContentDeliveryWindow>();
            _window.Focus();
            return Domain;
        }

        public static string Close()
        {
            if (_window != null) _window.Close();
            _window = null;
            return Domain;
        }

        public static string Begin(string action, long bytes)
        {
            var controller = RequireWindow().Cache ?? throw new InvalidOperationException("Cache window is not enabled.");
            if (controller.Busy) throw new InvalidOperationException("A cache action is already running.");
            controller.Start(Enum.Parse<CacheWindowAction>(action), bytes);
            return action;
        }

        public static string Read()
        {
            var window = RequireWindow();
            var controller = window.Cache ?? throw new InvalidOperationException("Cache window is not enabled.");
            window.Repaint();
            var root = controller.Root;
            return JsonUtility.ToJson(new Raw
            {
                domain = Domain,
                root = root ?? "",
                busy = controller.Busy,
                presentationVersion = controller.PresentationVersion,
                paintedVersion = window.CachePanel.LastDrawnVersion,
                idleReclaimTried = SessionState.GetBool(ContentRetentionPorts.IdleReclaimKey, false),
                observation = controller.ReadResult?.Status.ToString() ?? "",
                operation = controller.Operation?.Status.ToString() ?? controller.Write?.Status.ToString() ?? "",
                observationRows = window.CachePanel.LastObservationRows,
                operationRows = window.CachePanel.LastOperationRows,
                playCacheRows = PlayStateRows.Build(PlayStateReader.Read()).Where(row => row.Key == "Policy.CacheObservation")
                    .Select(row => row.Text).ToArray(),
                gameCacheRows = PlayStateGameView.LastDrawn.Where(row => row.Key == "Policy.CacheObservation").Select(row => row.Text).ToArray(),
            });
        }

        public static string FocusGameView()
        {
            var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView", throwOnError: true)!;
            EditorWindow.GetWindow(gameView).Focus();
            return EditorWindow.focusedWindow.GetType().FullName ?? "";
        }

        private static ContentDeliveryWindow RequireWindow() => _window != null
            ? _window : throw new InvalidOperationException("Cache Operation Probe has not opened the window.");

        [Serializable]
        private sealed class Raw
        {
            public string domain = "";
            public string root = "";
            public bool busy;
            public long presentationVersion;
            public long paintedVersion;
            public bool idleReclaimTried;
            public string observation = "";
            public string operation = "";
            public string[] observationRows = Array.Empty<string>();
            public string[] operationRows = Array.Empty<string>();
            public string[] playCacheRows = Array.Empty<string>();
            public string[] gameCacheRows = Array.Empty<string>();
        }
    }
}
