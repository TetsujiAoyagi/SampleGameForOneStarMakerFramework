#nullable enable

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    internal sealed class ContentDeliveryWindow : EditorWindow
    {
        private const string SettingsPath = "UserSettings/OSMContentDelivery.json";
        private Settings _settings = new();
        private CancellationTokenSource? _cts;
        private string _status = "";
        private Vector2 _scroll;

        [MenuItem("Tools/OSM/Content/Delivery")]
        private static void Open() => GetWindow<ContentDeliveryWindow>("OSM Content Delivery");

        private void OnEnable() => _settings = LoadSettings();

        /// <summary>窓の設定（cache root・disk budget）。検証 Play と From published directory も同じ設定を読む。</summary>
        internal static Settings LoadSettings() => LoadSettings(SettingsPath);

        /// <summary>保存値を優先し、保存値の無い欄だけを登録の既定（手入力の contentSet と表現）で埋める。</summary>
        internal static Settings LoadSettings(string path)
        {
            var settings = new Settings();
            var host = PlayHostAccess.Default.Read().Host;
            if (host != null)
            {
                settings.contentSet = host.DeliveryContentSet;
                settings.representation = host.DeliveryRepresentation;
            }
            if (File.Exists(path)) JsonUtility.FromJsonOverwrite(File.ReadAllText(path), settings);
            return settings;
        }

        private void OnDisable()
        {
            var operation = _cts;
            _cts = null;
            operation?.Cancel();
            // operation は finally で自分を dispose する。旧 continuation に UI 所有権を残さない。
        }

        private void OnGUI()
        {
            using (new EditorGUI.DisabledScope(_cts != null || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                _settings.sourceMode = EditorGUILayout.Popup("Source", _settings.sourceMode,
                    new[] { "Local/LAN directory", "HTTP base URL", "Installed offline" });
                if (_settings.sourceMode == 0) _settings.sourceRoot = EditorGUILayout.TextField("Published directory", _settings.sourceRoot);
                else if (_settings.sourceMode == 1) _settings.httpBase = EditorGUILayout.TextField("HTTP base URL", _settings.httpBase);
                else _settings.installedRoot = EditorGUILayout.TextField("Installed revision root", _settings.installedRoot);
                _settings.digest = EditorGUILayout.TextField("Manifest SHA-256", _settings.digest);
                _settings.contentSet = EditorGUILayout.TextField("Content set", _settings.contentSet);
                _settings.revision = EditorGUILayout.TextField("Revision", _settings.revision);
                _settings.cacheRoot = EditorGUILayout.TextField("Cache root", _settings.cacheRoot);
                _settings.representation = EditorGUILayout.TextField("Representation", _settings.representation);
                _settings.budget = EditorGUILayout.LongField("Disk budget", _settings.budget);
                // install の操作は継続が main thread で走るので、本体の寿命を数え手に渡す（窓を閉じて取り消しても、本体が終わるまで数える）。
                if (GUILayout.Button("Prepare")) _ = MainThreadInstallTracker.Track(Prepare);
                if (GUILayout.Button("Use For Next Play"))
                {
                    try { UsePrepared(); }
                    catch (Exception ex) { _status = ex.Message; }
                }
                if (GUILayout.Button("Reset")) ContentDeliveryPlayBridge.Reset();
                if (_settings.sourceMode == 0)
                {
                    // 標準の受け取り。宣言のある manifest と batch の結果 file から必要な値を全て決め、上の手入力欄は使わない。
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("From published directory", EditorStyles.boldLabel);
                    EditorGUILayout.HelpBox("Select the batch result file (last-result.json). It must come by a different route than the published directory "
                        + "(CI output or the sender), because it provides the expected manifest SHA-256.", MessageType.None);
                    if (GUILayout.Button("Select batch result and Verify Play")) _ = MainThreadInstallTracker.Track(ReceivePublished);
                }
                // 手入力の Prepare は空の cache root を拒否するまま。既定へ解決するのは標準の経路だけ。
                EditorGUILayout.LabelField("Cache root used by Verify Play / From published directory",
                    VerifyPlayLauncher.ResolveCacheRoot(_settings.cacheRoot), EditorStyles.wordWrappedMiniLabel);
            }
            if (_cts != null && GUILayout.Button("Cancel download")) _cts.Cancel();
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MinHeight(120));
            EditorGUILayout.SelectableLabel(_status, EditorStyles.wordWrappedLabel,
                GUILayout.MinHeight(Math.Max(120, _status.Count(c => c == '\n') * 18)));
            EditorGUILayout.EndScrollView();
        }

        private async Task Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                _status = "Stop Play before preparing content.";
                return;
            }
            _cts?.Cancel();
            var operation = new CancellationTokenSource();
            _cts = operation;
            var token = operation.Token;
            // await 後に編集済み input を混ぜず、一回の request が持つ選択を固定する。
            var selected = JsonUtility.FromJson<Settings>(JsonUtility.ToJson(_settings));
            try
            {
                Save();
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
                _settings.installedRoot = result.RevisionRoot;
                _settings.preparedRoot = result.RevisionRoot;
                _settings.preparedDigest = result.ManifestSha256;
                _settings.preparedSet = result.ContentSet;
                _settings.preparedRevision = result.Revision;
                // source 診断 I/O が失敗しても検証済み install の値を reload で失わない。
                Save();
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
            catch (Exception ex)
            {
                if (_cts == operation && this != null) _status = ex.Message;
            }
            finally
            {
                if (_cts == operation) _cts = null;
                operation.Dispose();
                if (this != null) Repaint();
            }
        }

        private async Task ReceivePublished()
        {
            var resultFile = EditorUtility.OpenFilePanel("Batch result (last-result.json)", "", "json");
            if (string.IsNullOrEmpty(resultFile)) return;
            Save();
            _cts?.Cancel();
            var operation = new CancellationTokenSource();
            _cts = operation;
            try
            {
                // 窓が閉じたら（OnDisable）取り消し、Play を要求しない。publishPath が手元に無い時だけ folder を選ばせる。
                var outcome = await VerifyPlayLauncher.ReceiveAsync(resultFile, () =>
                {
                    var folder = EditorUtility.OpenFolderPanel("Published directory", "", "");
                    return string.IsNullOrEmpty(folder) ? null : folder;
                }, interactive: true, operation.Token);
                if (_cts == operation && this != null) _status = outcome.ToString();
            }
            catch (Exception ex)
            {
                if (_cts == operation && this != null) _status = ex.Message;
            }
            finally
            {
                if (_cts == operation) _cts = null;
                operation.Dispose();
                if (this != null) Repaint();
            }
        }

        private void UsePrepared()
        {
            if (_settings.preparedRoot != _settings.installedRoot || _settings.preparedDigest != _settings.digest
                || _settings.preparedSet != _settings.contentSet || _settings.preparedRevision != _settings.revision)
                throw new InvalidOperationException("Inputs changed after Prepare; prepare the selected revision again.");
            ContentDeliveryPlayBridge.Apply(_settings.preparedRoot, _settings.preparedDigest,
                _settings.preparedRevision, _settings.preparedSet, _settings.representation);
        }

        private void Save() => Save(SettingsPath, _settings, new ContentRetentionPorts());

        /// <summary>窓の保存（test は設定の file と store の口を差し替える）。</summary>
        internal static void Save(string settingsPath, Settings settings, ContentRetentionPorts ports)
        {
            var previous = LoadSettings(settingsPath);
            Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
            File.WriteAllText(settingsPath, JsonUtility.ToJson(settings, true));
            // 予算の欄を変えた保存だけが cache root の予算の記録を書く（他の欄だけの保存は、別の checkout が書いた値を上書きしない）。
            ContentRetentionHost.SaveBudget(ports, VerifyPlayLauncher.ResolveCacheRoot(settings.cacheRoot), previous.budget, settings.budget);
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
            public string revision = "";
            public string cacheRoot = "";
            public string representation = "";
            public string installedRoot = "";
            public string preparedRoot = "";
            public string preparedDigest = "";
            public string preparedSet = "";
            public string preparedRevision = "";
            public long budget = 10L * 1024 * 1024 * 1024;
        }
    }
}
