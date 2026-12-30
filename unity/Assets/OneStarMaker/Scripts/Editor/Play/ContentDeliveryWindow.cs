#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;

namespace OneStarMaker.Editor.Play
{
    internal sealed class ContentDeliveryWindow : EditorWindow
    {
        private const string SettingsPath = ContentDeliverySettings.SettingsPath;
        private Settings _settings = new();
        private CancellationTokenSource? _cts;
        private string _status = "";
        internal string StatusLine => _status;
        private Vector2 _scroll;
        private CacheWindowController? _cache;
        private readonly CacheWindowPanel _cachePanel = new();
        internal CacheWindowController? Cache => _cache;
        internal CacheWindowPanel CachePanel => _cachePanel;

        [MenuItem("OneStarMaker/Content/Delivery")]
        internal static void Open()
        {
            var host = PlayHostAccess.Default.ReadForOperation();
            if (!host.IsReady) { Debug.LogWarning(host.Reason); return; }
            GetWindow<ContentDeliveryWindow>("OSM Content Delivery");
        }

        private void OnEnable()
        {
            try { _settings = LoadSettings(); }
            catch (Exception ex) { Report(PlayRefusal.Create(PlayRefusalCode.DeliveryPrepareFailed, ex.Message)); }
            _cache = new CacheWindowController(Repaint);
            _cache.Start(CacheWindowAction.Refresh);
        }

        /// <summary>窓の設定（cache root・disk budget）。検証 Play と From published directory も同じ設定を読む。</summary>
        internal static Settings LoadSettings() => LoadSettings(SettingsPath);

        internal static Settings LoadSettings(string path) => ContentDeliverySettings.Read(path, PlayHostAccess.Default.Read().Host);

        private void OnDisable()
        {
            _cache?.Dispose();
            _cache = null;
            var operation = _cts;
            _cts = null;
            operation?.Cancel();
            // operation は finally で自分を dispose する。旧 continuation に UI 所有権を残さない。
        }

        private void OnGUI()
        {
            var host = PlayHostAccess.Default.Read();
            if (!host.IsReady) EditorGUILayout.HelpBox(host.Reason, MessageType.Info);
            using (new EditorGUI.DisabledScope(!host.IsReady || _cts != null || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                _settings.sourceMode = EditorGUILayout.Popup("Source", _settings.sourceMode,
                    new[] { "Local/LAN directory", "HTTP base URL", "Installed offline" });
                if (_settings.sourceMode == 0) _settings.sourceRoot = EditorGUILayout.TextField("Published directory", _settings.sourceRoot);
                else if (_settings.sourceMode == 1) _settings.httpBase = EditorGUILayout.TextField("HTTP base URL", _settings.httpBase);
                else _settings.installedRoot = EditorGUILayout.TextField("Installed revision root", _settings.installedRoot);
                _settings.digest = EditorGUILayout.TextField("Manifest SHA-256", _settings.digest);
                TextSetting("Content set", ref _settings.contentSet, ref _settings.contentSetExplicit);
                _settings.revision = EditorGUILayout.TextField("Revision", _settings.revision);
                _settings.cacheRoot = EditorGUILayout.TextField("Cache root", _settings.cacheRoot);
                TextSetting("Representation", ref _settings.representation, ref _settings.representationExplicit);
                _settings.budget = EditorGUILayout.LongField("Disk budget", _settings.budget);
                // install の操作は継続が main thread で走るので、本体の寿命を数え手に渡す（窓を閉じて取り消しても、本体が終わるまで数える）。
                if (GUILayout.Button("Prepare"))
                    _ = MainThreadInstallTracker.Track(() => PrepareFromWindow(PlayHostAccess.Default.ReadForOperation(), _settings,
                        EditorApplication.isPlayingOrWillChangePlaymode, SettingsPath));
                if (GUILayout.Button("Use For Next Play"))
                    _ = UsePreparedFromWindow(PlayHostAccess.Default.ReadForOperation(), _settings, EditorApplication.isPlayingOrWillChangePlaymode);
                if (GUILayout.Button("Reset")) ContentDeliveryPlayBridge.Reset();
                if (_settings.sourceMode == 0)
                {
                    // 標準の受け取り。宣言のある manifest と batch の結果 file から必要な値を全て決め、上の手入力欄は使わない。
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("From published directory", EditorStyles.boldLabel);
                    EditorGUILayout.HelpBox("Select the batch result file (last-result.json). It must come by a different route than the published directory "
                        + "(CI output or the sender), because it provides the expected manifest SHA-256.", MessageType.None);
                    if (GUILayout.Button("Select batch result and Verify Play")) _ = MainThreadInstallTracker.Track(() => RunWindowOperation(Operation.Receive, ReceivePublished));
                }
                // 手入力の Prepare は空の cache root を拒否するまま。既定へ解決するのは標準の経路だけ。
                EditorGUILayout.LabelField("Cache root used by Verify Play / From published directory",
                    VerifyPlayLauncher.ResolveCacheRoot(_settings.cacheRoot), EditorStyles.wordWrappedMiniLabel);
            }
            if (_cts != null && GUILayout.Button("Cancel download")) CancelDownload(_cts);
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MinHeight(120));
            EditorGUILayout.SelectableLabel(StatusLine, EditorStyles.wordWrappedLabel,
                GUILayout.MinHeight(Math.Max(120, _status.Count(c => c == '\n') * 18)));
            if (_cache != null) _cachePanel.Draw(_cache);
            EditorGUILayout.EndScrollView();
        }

        internal Task<PlayRefusal?> PrepareFromWindow(PlayHostRead host, Settings settings, bool playingOrEntering, string settingsPath) =>
            RunWindowOperation(Operation.Prepare, host, settings, playingOrEntering, () => Prepare(settings, settingsPath));

        private async Task Prepare(Settings settings, string settingsPath)
        {
            _cts?.Cancel();
            var operation = new CancellationTokenSource();
            _cts = operation;
            var token = operation.Token;
            // await 後に編集済み input を混ぜず、一回の request が持つ選択を固定する。
            var selected = JsonUtility.FromJson<Settings>(JsonUtility.ToJson(settings));
            try
            {
                Save(settingsPath, settings, new ContentRetentionPorts());
                var store = new ContentCacheStore(selected.cacheRoot);
                ContentInstallResult result;
                if (selected.sourceMode == 2)
                    result = store.ValidateInstalled(selected.installedRoot, selected.digest,
                        selected.contentSet, selected.revision, "StandaloneWindows64-Player");
                else
                {
                    using IContentArtifactSource source = selected.sourceMode == 1
                        ? new HttpContentArtifactSource(new Uri(selected.httpBase))
                        : new LocalContentArtifactSource(selected.sourceRoot);
                    var request = new ContentInstallRequest(selected.digest, selected.contentSet,
                        selected.revision, "StandaloneWindows64-Player", 2, selected.budget);
                    result = await new ContentInstaller(store).InstallAsync(request, source, token);
                }
                if (_cts != operation || token.IsCancellationRequested || this == null) return;
                settings.installedRoot = result.RevisionRoot;
                settings.preparedRoot = result.RevisionRoot;
                settings.preparedDigest = result.ManifestSha256;
                settings.preparedSet = result.ContentSet;
                settings.preparedRevision = result.Revision;
                // source 診断 I/O が失敗しても検証済み install の値を reload で失わない。
                Save(settingsPath, settings, new ContentRetentionPorts());
                _status = $"Prepared revision {result.Revision} matches the requested revision.\n{result.RevisionRoot}\n";
                try
                {
                    var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                    var advice = ContentSourceAdvisor.InspectInstalled(result, projectRoot);
                    _status += "Source status: " + advice.Status + "\n" + string.Join("\n", advice.Paths);
                }
                catch (ContentDeliveryException ex) when (ex.Code == ContentDeliveryFailureCode.IoFailure)
                {
                    _status += "Source diagnosis unavailable: " + ex.Message + "\nVerified content remains prepared.";
                }
                _status += "\nSource files are needed for editing. Usual Editor Play uses the prepared install via Use For Next Play.";
                // 案内の環境変数名は登録の接頭辞で作る（登録が使えない時は案内を出さない）。
                var host = PlayHostAccess.Default.Read().Host;
                if (host != null)
                    _status += " A matching Player can run without source files using "
                        + PurposeLaunchSettings.EnvironmentName(LaunchKeys.InstalledRevisionPath, host) + "=" + result.RevisionRoot + " and "
                        + PurposeLaunchSettings.EnvironmentName(LaunchKeys.ManifestSha256, host) + "=" + result.ManifestSha256 + ".";
            }
            catch (Exception) when (_cts != operation || this == null)
            {
                // A previous request must not update the window with its failure.
            }
            finally
            {
                if (_cts == operation) _cts = null;
                operation.Dispose();
                if (this != null) Repaint();
            }
        }

        private Task ReceivePublished() => ReceivePublished(
            () => EditorUtility.OpenFilePanel("Batch result (last-result.json)", "", "json"));

        internal async Task ReceivePublished(Func<string> chooseResultFile)
        {
            var resultFile = chooseResultFile();
            if (string.IsNullOrEmpty(resultFile)) return;
            var registration = PlayHostAccess.Default.ReadForOperation();
            if (!registration.IsReady)
            {
                Report(registration.Refusal!);
                return;
            }
            _cts?.Cancel();
            var operation = new CancellationTokenSource();
            _cts = operation;
            try
            {
                Save(SettingsPath, _settings, new ContentRetentionPorts());
                // 窓が閉じたら（OnDisable）取り消し、Play を要求しない。publishPath が手元に無い時だけ folder を選ばせる。
                var outcome = await VerifyPlayLauncher.ReceiveAsync(resultFile, () =>
                {
                    var folder = EditorUtility.OpenFolderPanel("Published directory", "", "");
                    return string.IsNullOrEmpty(folder) ? null : folder;
                }, interactive: true, operation.Token);
                if (_cts == operation && this != null)
                {
                    if (outcome.Refusal != null) Report(outcome.Refusal);
                    else _status = outcome.ToString();
                }
            }
            catch (Exception) when (_cts != operation || this == null)
            {
                // A previous request must not update the window with its failure.
            }
            finally
            {
                if (_cts == operation) _cts = null;
                operation.Dispose();
                if (this != null) Repaint();
            }
        }

        internal Task<PlayRefusal?> UsePreparedFromWindow(PlayHostRead host, Settings settings, bool playingOrEntering) =>
            RunWindowOperation(Operation.UsePrepared, host, settings, playingOrEntering, () =>
            {
                UsePrepared(settings);
                return Task.CompletedTask;
            });

        private static void UsePrepared(Settings settings)
        {
            if (settings.preparedRoot != settings.installedRoot || settings.preparedDigest != settings.digest
                || settings.preparedSet != settings.contentSet || settings.preparedRevision != settings.revision)
                throw new InvalidOperationException("Inputs changed after Prepare; prepare the selected revision again.");
            ContentDeliveryPlayBridge.Apply(settings.preparedRoot, settings.preparedDigest,
                settings.preparedRevision, settings.preparedSet, settings.representation);
        }

        /// <summary>窓の保存（test は設定の file と store の口を差し替える）。</summary>
        internal static void Save(string settingsPath, Settings settings, ContentRetentionPorts ports) =>
            ContentDeliverySettings.Save(settingsPath, settings, ports);

        private void Report(PlayRefusal refusal)
        {
            _status = refusal.ForDisplay();
            Debug.LogWarning("[ContentDelivery] reason=" + PlayEntryRecord.ConsoleToken(refusal.Reason, true)
                + " next=" + PlayEntryRecord.ConsoleToken(refusal.NextAction, true));
        }

        internal enum Operation { Prepare, UsePrepared, Receive }

        private Task RunWindowOperation(Operation operation, Func<Task> execute) =>
            RunWindowOperation(operation, PlayHostAccess.Default.ReadForOperation(), _settings, EditorApplication.isPlayingOrWillChangePlaymode, execute);

        internal Task<PlayRefusal?> RunWindowOperation(Operation operation, PlayHostRead host, Settings settings,
            bool playingOrEntering, Func<Task> execute) => RunWindowOperation(operation, host, settings, playingOrEntering, execute, Report);

        internal static async Task<PlayRefusal?> RunWindowOperation(Operation operation, PlayHostRead host, Settings settings,
            bool playingOrEntering, Func<Task> execute, Action<PlayRefusal> report)
        {
            if (host.IsReady) ContentDeliverySettings.ApplyDefaults(settings, host.Host);
            var refusal = ContentDeliverySettings.RefusalFor(host, settings);
            if (refusal == null && operation == Operation.Prepare && playingOrEntering)
                refusal = PlayRefusal.PrepareWhilePlaying();
            if (refusal != null)
            {
                report(refusal);
                return refusal;
            }

            try { await execute(); return null; }
            catch (Exception ex)
            {
                refusal = PlayRefusal.FromException(ex) ?? PlayRefusal.Create(operation == Operation.Receive
                    ? PlayRefusalCode.DeliveryReceiveFailed : PlayRefusalCode.DeliveryPrepareFailed, ex.Message);
                report(refusal);
                return refusal;
            }
        }

        internal static void CancelDownload(CancellationTokenSource operation) => operation.Cancel();

        private static void TextSetting(string label, ref string value, ref bool isExplicit)
        {
            EditorGUI.BeginChangeCheck();
            var input = EditorGUILayout.TextField(label, value);
            if (!EditorGUI.EndChangeCheck()) return;
            value = input;
            isExplicit = true;
        }

        [Serializable]
        internal sealed class Settings
        {
            public int sourceMode;
            public string sourceRoot = "";
            public string httpBase = "";
            public string digest = "";
            // 手入力の欄の既定は登録の値（LoadSettings が保存値の無い時だけ入れる）。
            public string contentSet = "";
            public bool contentSetExplicit;
            public string revision = "";
            public string cacheRoot = "";
            public string representation = "";
            public bool representationExplicit;
            public string installedRoot = "";
            public string preparedRoot = "";
            public string preparedDigest = "";
            public string preparedSet = "";
            public string preparedRevision = "";
            public long budget = 10L * 1024 * 1024 * 1024;
        }
    }
}
