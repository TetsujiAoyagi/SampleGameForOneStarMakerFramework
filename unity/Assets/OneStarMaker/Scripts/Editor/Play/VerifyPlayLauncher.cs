#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Content;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.SceneSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneStarMaker.Editor.Play
{
    internal enum VerifyPlayStage { Start, Produce, Install, BeforePlay, Bridge, EnterPlaymode }

    internal enum VerifyPlayOutcomeKind { PlayRequested, Rejected, Failed, Cancelled }

    internal sealed class VerifyPlayOutcome
    {
        private VerifyPlayOutcome(VerifyPlayOutcomeKind kind, VerifyPlayStage stage, PlayRefusal? refusal, Exception? exception)
        { Kind = kind; Stage = stage; Refusal = refusal; Exception = exception; }

        internal VerifyPlayOutcomeKind Kind { get; }
        internal VerifyPlayStage Stage { get; }
        internal string Message => Refusal?.Reason ?? "";
        internal PlayRefusal? Refusal { get; }
        internal Exception? Exception { get; }

        internal static VerifyPlayOutcome PlayRequested() => new(VerifyPlayOutcomeKind.PlayRequested, VerifyPlayStage.EnterPlaymode, null, null);
        internal static VerifyPlayOutcome Rejected(VerifyPlayStage stage, PlayRefusal refusal) => new(VerifyPlayOutcomeKind.Rejected, stage, refusal, null);
        internal static VerifyPlayOutcome Failed(VerifyPlayStage stage, PlayRefusal refusal, Exception ex) => new(VerifyPlayOutcomeKind.Failed, stage, refusal, ex);
        internal static VerifyPlayOutcome Cancelled(VerifyPlayStage stage) => new(VerifyPlayOutcomeKind.Cancelled, stage, PlayRefusal.Cancelled(), null);

        public override string ToString() => Kind + " at " + Stage + (Refusal == null ? "" : ": " + Refusal.ForDisplay());
    }

    /// <summary>published directory（その操作で publish したもの、または受け取ったもの）。manifest の宣言は手元の宣言と照合済み。</summary>
    internal sealed class PublishedContent
    {
        internal PublishedContent(string publishPath, string manifestSha256, string identity, string contentSet,
            string declarationName, string representation, IReadOnlyList<KeyValuePair<string, string>> runtimeDefaults)
        {
            PublishPath = publishPath; ManifestSha256 = manifestSha256; Identity = identity; ContentSet = contentSet;
            DeclarationName = declarationName; Representation = representation; RuntimeDefaults = runtimeDefaults;
        }
        internal string PublishPath { get; }
        internal string ManifestSha256 { get; }
        internal string Identity { get; }
        internal string ContentSet { get; }
        internal string DeclarationName { get; }
        internal string Representation { get; }
        internal IReadOnlyList<KeyValuePair<string, string>> RuntimeDefaults { get; }
    }

    internal sealed class InstalledContent
    {
        internal InstalledContent(string revisionRoot, string manifestSha256, string revision)
        { RevisionRoot = revisionRoot; ManifestSha256 = manifestSha256; Revision = revision; }
        internal string RevisionRoot { get; }
        internal string ManifestSha256 { get; }
        internal string Revision { get; }
    }

    /// <summary>検証 Play の段。<see cref="VerifyPlaySequence"/> は段の順序と停止だけを持ち、段の中身はここで差し替える。</summary>
    internal interface IVerifyPlayStages
    {
        /// <summary>副作用（build・publish・install・環境の変更）より前の検査。拒否なら理由。</summary>
        PlayRefusal? CheckBeforeStart();
        PublishedContent Produce();
        Task<InstalledContent> InstallAsync(PublishedContent published, CancellationToken token);
        /// <summary>EnterPlaymode の直前の再検査。install の待ちの間に変わりうる状態を見る。</summary>
        PlayRefusal? CheckBeforePlay();
        void Bridge(PublishedContent published, InstalledContent installed);
        void EnterPlaymode();
        void ResetBridge();
    }

    /// <summary>
    /// 検証 Play と From published directory の段の列。開始前検査 → 成果物 → install → 直前の再検査 → bridge → EnterPlaymode。
    /// どの段が失敗しても以降の段を実行しない。bridge の前の失敗は環境を変えず、bridge 以降の失敗は ledger を戻してから止まる
    /// （Play を要求した後に Play に至らなければ ledger 自身の規則で戻る）。
    /// <para>
    /// 1 つずつ（single-flight）: 2 経路は同じ <see cref="Shared"/> を使い、実行中の新しい要求は成果物の段に入る前に拒否する。
    /// 印は main thread だけで触る（menu・窓・await の継続はどれも Editor の main thread）。install の待ちの間に domain reload が
    /// 起きると操作ごと消え、bridge の前なので環境は変わらない。取り消しは bridge の直前に確かめ、遅れた継続を bridge に通さない。
    /// </para>
    /// </summary>
    internal sealed class VerifyPlaySequence
    {
        internal static VerifyPlaySequence Shared { get; } = new();

        private bool _running;

        internal bool IsRunning => _running;

        /// <summary>
        /// 段の列を 1 回走らせる。install の継続が main thread で走るので、列の本体の寿命を <see cref="MainThreadInstallTracker"/> に数えさせる
        /// （遊べる Player の入口が、この列の install の予約に合流して main thread を塞がないように）。
        /// </summary>
        internal Task<VerifyPlayOutcome> RunAsync(IVerifyPlayStages stages, CancellationToken token, Action? onAccepted = null) =>
            MainThreadInstallTracker.Track(() => RunCoreAsync(stages, token, onAccepted));

        private async Task<VerifyPlayOutcome> RunCoreAsync(IVerifyPlayStages stages, CancellationToken token, Action? onAccepted)
        {
            if (stages == null) throw new ArgumentNullException(nameof(stages));
            if (_running)
                return VerifyPlayOutcome.Rejected(VerifyPlayStage.Start,
                    PlayRefusal.VerifyBusy());
            _running = true;
            var stage = VerifyPlayStage.Start;
            var bridged = false;
            try
            {
                var reason = stages.CheckBeforeStart();
                if (reason != null) return VerifyPlayOutcome.Rejected(stage, reason);
                if (token.IsCancellationRequested) return VerifyPlayOutcome.Cancelled(stage);

                onAccepted?.Invoke();
                stage = VerifyPlayStage.Produce;
                var published = stages.Produce();
                if (token.IsCancellationRequested) return VerifyPlayOutcome.Cancelled(stage);

                stage = VerifyPlayStage.Install;
                var installed = await stages.InstallAsync(published, token);

                stage = VerifyPlayStage.BeforePlay;
                reason = stages.CheckBeforePlay();
                if (reason != null) return VerifyPlayOutcome.Rejected(stage, reason);
                // 窓が閉じた後の遅れた継続を、bridge（環境の変更）に通さない。
                if (token.IsCancellationRequested) return VerifyPlayOutcome.Cancelled(stage);

                stage = VerifyPlayStage.Bridge;
                // bridge が途中で失敗しても置いた分を戻すので、呼ぶ前に印を立てる。
                bridged = true;
                stages.Bridge(published, installed);

                stage = VerifyPlayStage.EnterPlaymode;
                stages.EnterPlaymode();
                return VerifyPlayOutcome.PlayRequested();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                if (bridged) ResetQuietly(stages);
                return VerifyPlayOutcome.Cancelled(stage);
            }
            catch (Exception ex)
            {
                if (bridged) ResetQuietly(stages);
                var refusal = PlayRefusal.FromException(ex) ?? PlayRefusal.Create(stage switch
                {
                    VerifyPlayStage.Produce => PlayRefusalCode.VerifyPublishFailed,
                    VerifyPlayStage.Install => PlayRefusalCode.VerifyInstallFailed,
                    VerifyPlayStage.Bridge => PlayRefusalCode.VerifyBridgeFailed,
                    VerifyPlayStage.EnterPlaymode => PlayRefusalCode.VerifyEnterPlayFailed,
                    _ => PlayRefusalCode.Unexpected,
                }, ex.Message);
                return VerifyPlayOutcome.Failed(stage, refusal, ex);
            }
            finally
            {
                _running = false;
            }
        }

        private static void ResetQuietly(IVerifyPlayStages stages)
        {
            // 元の失敗を隠さない。戻しの失敗は追加の情報として出す。
            try { stages.ResetBridge(); }
            catch (Exception resetFailure) { Debug.LogException(resetFailure); }
        }
    }

    /// <summary>
    /// 検証 Play（宣言 1 つから build → publish → install → Play）と From published directory（batch の結果 file と published directory
    /// から install → Play）の Editor 側。開始前検査・確認の dialog・段の実装を持ち、段の順序は <see cref="VerifyPlaySequence"/> に任せる。
    /// <para>
    /// 宣言ごとの menu は持たない。検証 Play は Play Entry の窓の Verify（選んだ宣言）から入る。build 関数・publish の root・初回 Scene・
    /// 宣言の照合は登録（<see cref="PlayHostAccess"/>）から読む。受理した宣言と経路 Built の対を bridge の ledger に置き、Play の入口の record は
    /// 保存した選択ではなくこの対を写す。
    /// </para>
    /// </summary>
    internal static class VerifyPlayLauncher
    {
        internal const string Target = "StandaloneWindows64-Player";
        // Delivery 窓の Prepare と同じ root schema。遊べる Player の base の install の要求も同じ値を使う（PlayerBaseInstall.Request）。
        internal const int RootSchemaVersion = 2;
        private const string LogPrefix = "[VerifyPlay] ";

        /// <summary>検証 Play の入口。<paramref name="interactive"/> が偽（eval・テスト）なら dialog を出さず、拒否で止まる。</summary>
        internal static Task<VerifyPlayOutcome> VerifyAsync(BuildPurposeDeclaration declaration, bool interactive) =>
            VerifyAsync(PlayHostAccess.Default, declaration, interactive);

        /// <summary>登録 <paramref name="access"/> で検証 Play する。未採用・未準備・不正なら検証・入場の処理へ進む前に拒否する。</summary>
        internal static async Task<VerifyPlayOutcome> VerifyAsync(PlayHostAccess access, BuildPurposeDeclaration declaration, bool interactive,
            DirectoryPlayEffects? effects = null)
        {
            var operation = "verify " + declaration.Name;
            if (!TryHost(access, out var host, out var rejected))
            {
                SaveHostRefusal(operation, declaration.Name, rejected!);
                return rejected!;
            }
            VerifyPlayOutcome outcome;
            try
            {
                outcome = await VerifyPlaySequence.Shared.RunAsync(
                    new PurposeStages(declaration, interactive, host!.FirstSceneOf,
                        ContentDeliverySettings.Read(ContentDeliverySettings.SettingsPath, host), host, effects, access.ReadForOperation),
                    CancellationToken.None, ClearPreviousRefusal);
            }
            catch (Exception ex)
            {
                outcome = VerifyPlayOutcome.Failed(VerifyPlayStage.Start,
                    PlayRefusal.FromException(ex) ?? PlayRefusal.Create(PlayRefusalCode.Unexpected, ex.Message), ex);
            }
            SaveAndReport(operation, declaration.Name, outcome);
            return outcome;
        }

        private static bool TryHost(PlayHostAccess access, out PlayEntryHost? host, out VerifyPlayOutcome? rejected)
        {
            var read = access.ReadForOperation();
            host = read.Host;
            rejected = read.Refusal == null ? null : VerifyPlayOutcome.Rejected(VerifyPlayStage.Start, read.Refusal);
            return read.IsReady;
        }

        /// <summary>
        /// From published directory の入口。結果 file（<c>last-result.json</c>）は published directory とは別の経路で受け取ったもので、
        /// manifest SHA-256 の期待値と identity をそこから取る。<paramref name="chooseFolder"/> は結果 file の publishPath が
        /// 手元に無い時だけ呼ぶ。
        /// </summary>
        internal static Task<VerifyPlayOutcome> ReceiveAsync(string resultFilePath, Func<string?> chooseFolder, bool interactive,
            CancellationToken token) =>
            ReceiveAsync(PlayHostAccess.Default, resultFilePath, chooseFolder, interactive, token);

        internal static async Task<VerifyPlayOutcome> ReceiveAsync(PlayHostAccess access, string resultFilePath, Func<string?> chooseFolder,
            bool interactive, CancellationToken token, DirectoryPlayEffects? effects = null)
        {
            var operation = "receive " + resultFilePath;
            if (!TryHost(access, out var host, out var rejected))
            {
                SaveHostRefusal(operation, "", rejected!);
                return rejected!;
            }
            var stages = new ReceivedStages(resultFilePath, chooseFolder, interactive, host!.FirstSceneOf,
                ContentDeliverySettings.Read(ContentDeliverySettings.SettingsPath, host), host, effects, access.ReadForOperation);
            var outcome = await VerifyPlaySequence.Shared.RunAsync(stages, token, ClearPreviousRefusal);
            SaveAndReport(operation, stages.AcceptedDeclaration, outcome);
            return outcome;
        }

        private static void ClearPreviousRefusal() => PlayEntryVerifyReservation.StoreRefusal("", null);

        private static void SaveHostRefusal(string operation, string declaration, VerifyPlayOutcome outcome)
        {
            // 未採用では保存せず、明示操作に対する不正・未準備の診断は状態欄からも読めるようにする。
            if (outcome.Refusal?.Code == PlayRefusalCode.HostUnadopted) Report(operation, outcome);
            else SaveAndReport(operation, declaration, outcome);
        }

        private static void SaveAndReport(string operation, string declaration, VerifyPlayOutcome outcome)
        {
            if (outcome.Refusal != null) PlayEntryVerifyReservation.StoreRefusal(declaration, outcome.Refusal);
            Report(operation, outcome);
        }

        private static void Report(string operation, VerifyPlayOutcome outcome)
        {
            if (outcome.Kind == VerifyPlayOutcomeKind.PlayRequested) Debug.Log(LogPrefix + operation + ": Play requested.");
            else if (outcome.Exception != null) Debug.LogError(LogPrefix + operation + ": " + outcome + "\n" + outcome.Exception);
            else Debug.LogError(LogPrefix + operation + ": " + outcome);
        }

        // ─── cache root ───

        /// <summary>
        /// 標準の経路（検証 Play・From published directory）の cache root。Delivery 窓の設定が空なら repo の外の既定に解決する
        /// （repo の中は installed/&lt;set&gt;/&lt;revision&gt;/content/... が path の予算を超える）。窓の手入力の Prepare は使わない。
        /// </summary>
        internal static string ResolveCacheRoot(string? configured) =>
            string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OSM", "ContentCache")
                : configured!;

        // ─── 開始前検査 ───

        /// <summary>
        /// 起動が再利用しうる source の Scene: 名前が SceneResourceMap にある（RegisterAlreadyLoadedScenes が登録し、
        /// UnitySceneBodySource が名前で再利用する。宣言の選択の内外を問わない）、名前が UICommon（LoadUICommonAsync が再利用する）、
        /// path が UiCommonPath。Variant の Scene は元と同じ名前なので名前の判定で両表現を覆う。untitled の空 Scene と map に無い Scene は通す。
        /// </summary>
        internal static IReadOnlyList<string> FindReusableScenes(IEnumerable<(string Name, string Path)> loadedScenes, ICollection<string> mapSceneNames) =>
            FindReusableScenes(loadedScenes, mapSceneNames, PlayHostAccess.Default.Read().Require().UiCommonPath);

        /// <summary>UICommon の Scene の path（<paramref name="uiCommonPath"/>）を登録の値で受ける。名前 UICommon は規約。</summary>
        internal static IReadOnlyList<string> FindReusableScenes(IEnumerable<(string Name, string Path)> loadedScenes, ICollection<string> mapSceneNames,
            string uiCommonPath)
        {
            var found = new List<string>();
            foreach (var (name, path) in loadedScenes)
            {
                if ((name.Length != 0 && mapSceneNames.Contains(name))
                    || string.Equals(name, "UICommon", StringComparison.Ordinal)
                    || string.Equals(path, uiCommonPath, StringComparison.Ordinal))
                    found.Add(path.Length == 0 ? name : path);
            }
            return found;
        }

        internal static IReadOnlyList<string> FindReusableLoadedScenes() => FindReusableLoadedScenes(PlayHostAccess.Default.Read().Require());

        internal static IReadOnlyList<string> FindReusableLoadedScenes(PlayEntryHost host,
            Func<PlayEntryHost, ICollection<string>?>? readNames = null)
        {
            var names = (readNames ?? ReadMapSceneNames)(host) ?? throw PlayRefusal.MissingMap(host.SceneResourceMapPath).ToException();
            var loaded = new List<(string, string)>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded) loaded.Add((scene.name, scene.path));
            }
            return FindReusableScenes(loaded, names, host.UiCommonPath);
        }

        private static ICollection<string>? ReadMapSceneNames(PlayEntryHost host)
        {
            var map = AssetDatabase.LoadAssetAtPath<SceneResourceMap>(host.SceneResourceMapPath);
            return map == null ? null : new HashSet<string>(
                map.SceneResources.Where(scene => scene != null).Select(scene => scene.Identity), StringComparer.Ordinal);
        }

        /// <summary>
        /// 起動が再利用しうる Scene が開いていれば拒否する。menu からなら閉じて空 Scene で続けるかを聞く
        /// （未保存の変更は Unity の保存の確認を通す）。Play 後に元の構成へは戻さない。
        /// </summary>
        private static PlayRefusal? OfferCloseScenes(bool interactive, PlayEntryHost host, Func<PlayEntryHost, ICollection<string>?>? readNames)
        {
            var scenes = FindReusableLoadedScenes(host, readNames);
            if (scenes.Count == 0) return null;
            var message = "Open scenes that startup would reuse instead of the content directory: " + string.Join(", ", scenes);
            if (!interactive || !EditorUtility.DisplayDialog("Source scenes are open", message,
                    "Close them and continue in an empty scene", "Cancel"))
                return PlayRefusal.Create(PlayRefusalCode.ScenesWouldBeReused, message);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return PlayRefusal.Create(PlayRefusalCode.ScenesWouldBeReused, message);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scenes = FindReusableLoadedScenes(host, readNames);
            return scenes.Count == 0 ? null : PlayRefusal.Create(PlayRefusalCode.ScenesWouldBeReused, message);
        }

        /// <summary>manifest の宣言が記録する欄（名前・表現の主値・runtime 既定値）が手元の宣言と一致するか。Roots 等は記録されないので見ない。</summary>
        internal static string? CompareDeclaration(ContentManifestDeclaration manifest, BuildPurposeDeclaration local)
        {
            if (!string.Equals(manifest.name, local.Name, StringComparison.Ordinal))
                return "Manifest declaration '" + manifest.name + "' is not the selected declaration '" + local.Name + "'.";
            if (!string.Equals(manifest.representation, local.Representation.Primary, StringComparison.Ordinal))
                return "Manifest representation '" + manifest.representation + "' differs from the local declaration '" + local.Representation.Primary + "'.";
            var recorded = manifest.runtimeDefaults ?? Array.Empty<ContentManifestDeclarationValue>();
            var same = recorded.Length == local.RuntimeDefaults.Count && recorded.All(x =>
                local.RuntimeDefaults.Any(y => string.Equals(x.key, y.Key, StringComparison.OrdinalIgnoreCase)
                                               && string.Equals(x.value, y.Value, StringComparison.Ordinal)));
            return same ? null : "Manifest runtime defaults differ from the local declaration '" + local.Name + "'.";
        }

        // ─── From published directory の照合（install の前） ───

        /// <summary>結果 file の読み取り。batch の書き手と同じ型（<see cref="ContentBatchResult.Success"/>）で読む（失敗の file は exitCode と欄の欠けで拒否される）。</summary>
        internal static PlayRefusal? ValidateResultFile(ContentBatchResult.Success? result)
        {
            if (result == null) return PlayRefusal.Create(PlayRefusalCode.PublishedResultUnreadable, "The result file is not a batch result.");
            if (result.exitCode != ContentBatchResult.ExitSuccess)
                return PlayRefusal.BatchFailed(result.exitCode);
            var missing = new[]
            {
                ("identity", result.identity), ("manifestSha256", result.manifestSha256),
                ("declaration", result.declaration), ("publishPath", result.publishPath),
            }.Where(x => string.IsNullOrWhiteSpace(x.Item2)).Select(x => x.Item1).ToArray();
            return missing.Length == 0 ? null : PlayRefusal.IncompleteBatchResult(string.Join(", ", missing));
        }

        /// <summary>published directory は結果 file の publishPath が手元に有ればそれ、無ければ folder の選択。</summary>
        internal static string? ResolvePublishedDirectory(ContentBatchResult.Success result, Func<string?> chooseFolder) =>
            Directory.Exists(result.publishPath) ? result.publishPath : chooseFolder();

        /// <summary>
        /// 結果 file と published directory の組の照合。SHA-256 → identity → 宣言の順。結果 file が最新の batch の結果であることは
        /// 保証しない（組が一致していれば受け取る）。宣言の無い manifest は Delivery 窓の手入力経路へ案内する。
        /// </summary>
        internal static PlayRefusal? ValidatePublished(ContentBatchResult.Success result, string publishedDirectory,
            out ContentTransportManifest? manifest, out BuildPurposeDeclaration? declaration) =>
            ValidatePublished(result, publishedDirectory, PlayHostAccess.Default.Read().Require(), out manifest, out declaration);

        /// <summary>manifest の宣言を登録 <paramref name="host"/> の宣言と照合する。</summary>
        internal static PlayRefusal? ValidatePublished(ContentBatchResult.Success result, string publishedDirectory, PlayEntryHost host,
            out ContentTransportManifest? manifest, out BuildPurposeDeclaration? declaration)
        {
            manifest = null;
            declaration = null;
            var manifestPath = Path.Combine(publishedDirectory, "transport.json");
            if (!File.Exists(manifestPath)) return PlayRefusal.MissingPublishedManifest(publishedDirectory);
            try
            {
                if (!string.Equals(Sha256(manifestPath), result.manifestSha256, StringComparison.OrdinalIgnoreCase))
                    return PlayRefusal.PublishedDigestMismatch();
                manifest = JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(manifestPath));
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or IOException or UnauthorizedAccessException)
            {
                return PlayRefusal.Create(PlayRefusalCode.PublishedManifestUnreadable, ex.Message);
            }
            if (manifest == null) return PlayRefusal.Create(PlayRefusalCode.PublishedManifestUnreadable, "transport.json cannot be read.");
            if (!string.Equals(manifest.revision, result.identity, StringComparison.Ordinal))
                return PlayRefusal.Create(PlayRefusalCode.PublishedResultMismatch, "The published revision '" + manifest.revision + "' is not the batch identity '" + result.identity + "'.");
            var name = manifest.declaration?.name ?? string.Empty;
            if (name.Length == 0)
                return PlayRefusal.NoManifestDeclaration();
            if (!string.Equals(result.declaration, name, StringComparison.Ordinal))
                return PlayRefusal.Create(PlayRefusalCode.PublishedResultMismatch, "The batch result declaration '" + result.declaration + "' is not the manifest declaration '" + name + "'.");
            try { declaration = host.Find(name); }
            catch (ArgumentException ex) { return PlayRefusal.Create(PlayRefusalCode.DeclarationUnregistered, ex.Message); }
            var mismatch = CompareDeclaration(manifest.declaration!, declaration);
            return mismatch == null ? null : PlayRefusal.Create(PlayRefusalCode.PublishedResultMismatch, mismatch);
        }

        internal static string Sha256(string path)
        {
            using var stream = File.OpenRead(path);
            using var hash = SHA256.Create();
            return string.Concat(hash.ComputeHash(stream).Select(x => x.ToString("x2")));
        }

        /// <summary>
        /// 検証 Play の publish も batch と同じ取得元の root の head を今回の publish に向ける（書かないと head が最新の publish を指さない）。
        /// 書けなくても Play は止めず Warning にする（head は前の値のまま）。
        /// </summary>
        internal static bool RecordOriginHead(string published, Func<string, ContentOriginHeadWriteResult> write, Action<string> warn)
        {
            try { write(published); return true; }
            catch (Exception ex) { warn(LogPrefix + "The origin head was not updated (Play continues): " + ex.Message); return false; }
        }

        internal static PublishedContent ToPublished(string publishPath, string manifestSha256, ContentTransportManifest manifest) =>
            new(publishPath, manifestSha256, manifest.revision, manifest.contentSet, manifest.declaration.name, manifest.declaration.representation,
                (manifest.declaration.runtimeDefaults ?? Array.Empty<ContentManifestDeclarationValue>())
                .Select(x => new KeyValuePair<string, string>(x.key, x.value)).ToArray());

        // ─── 段 ───

        /// <summary>External effects used by the directory sequence. Tests can hold install in flight without a real build or Play.</summary>
        internal sealed class DirectoryPlayEffects
        {
            internal Func<PlayEntryHost, ICollection<string>?>? ReadMapSceneNames { get; set; }
            internal Func<PublishedContent>? BuildAndPublish { get; set; }
            internal Func<PublishedContent, CancellationToken, Task<InstalledContent>>? Install { get; set; }
            internal Action<PublishedContent, InstalledContent>? Bridge { get; set; }
            internal Action? EnterPlaymode { get; set; }
        }

        /// <summary>2 経路が共有する段（install・直前の再検査・bridge・EnterPlaymode）。</summary>
        internal abstract class DirectoryPlayStages : IVerifyPlayStages
        {
            private readonly Func<string, string> _firstSceneOf;
            private readonly string _cacheRoot;
            private readonly long _diskBudget;
            private readonly Func<PlayHostRead>? _readHost;
            protected readonly bool Interactive;
            protected readonly PlayEntryHost Host;
            protected readonly DirectoryPlayEffects? Effects;
            protected IReadOnlyList<string> ControlledKeys = Array.Empty<string>();
            // 受理した published directory（宣言と内容の再確認に使う）。受理の前は null。
            protected PublishedContent? Accepted;
            // bridge が発行した「1 回の Play で戻す」ledger の世代（最初の環境の書込の前に受け取る）。戻しはこの世代だけ。
            private string _issuedLedger = string.Empty;

            protected DirectoryPlayStages(bool interactive, Func<string, string> firstSceneOf, ContentDeliveryWindow.Settings settings,
                PlayEntryHost? host, DirectoryPlayEffects? effects, Func<PlayHostRead>? readHost)
            {
                Interactive = interactive;
                Effects = effects;
                _readHost = readHost;
                _firstSceneOf = firstSceneOf ?? throw new ArgumentNullException(nameof(firstSceneOf));
                _cacheRoot = ResolveCacheRoot(settings.cacheRoot);
                _diskBudget = settings.budget;
                Host = host ?? PlayHostAccess.Default.Read().Require();
            }

            internal string CacheRoot => _cacheRoot;
            internal string AcceptedDeclaration => Accepted?.DeclarationName ?? "";

            /// <summary>bridge が発行した世代（発行の前は空）。</summary>
            internal string IssuedLedger => _issuedLedger;

            public abstract PlayRefusal? CheckBeforeStart();
            public abstract PublishedContent Produce();

            /// <summary>開始前検査の共通部分（Play mode・compile、開いている Scene、Delivery 窓の ledger、profile・外の値・コマンドライン）。</summary>
            protected PlayRefusal? CheckCommonBeforeStart(IReadOnlyList<string> controlledKeys)
            {
                ControlledKeys = controlledKeys;
                return PlayAsLauncher.CheckEditorState()
                       ?? OfferCloseScenes(Interactive, Host, Effects?.ReadMapSceneNames)
                       ?? PlayAsLauncher.OfferDeliveryReset(Interactive)
                       ?? PlayAsLauncher.CheckLaunchConflicts(ControlledKeys, Environment.GetCommandLineArgs(), Host);
            }

            public async Task<InstalledContent> InstallAsync(PublishedContent published, CancellationToken token)
            {
                if (Effects?.Install is { } install) return await install(published, token);
                var request = new ContentInstallRequest(published.ManifestSha256, published.ContentSet, published.Identity,
                    Target, RootSchemaVersion, _diskBudget);
                using var source = new LocalContentArtifactSource(published.PublishPath);
                var result = await new ContentInstaller(new ContentCacheStore(_cacheRoot)).InstallAsync(request, source, token);
                Debug.Log(LogPrefix + "installed " + result.RevisionRoot + " (cache root " + _cacheRoot + ")");
                return new InstalledContent(result.RevisionRoot, result.ManifestSha256, result.Revision);
            }

            /// <summary>
            /// install の待ちの間に変わりうる状態の再検査（受理した宣言が今の登録にあり内容が同じか、開いている Scene、Play・compile・asset の
            /// 更新・移行中、profile、外の値、ledger）。bridge の直前に呼ばれ、不成立なら環境を置かずに理由つきで終わる。ここでは dialog を
            /// 出さない。コマンドラインは process の間変わらないが、同じ関数で一緒に見る。
            /// </summary>
            public PlayRefusal? CheckBeforePlay()
            {
                if (_readHost != null)
                {
                    var current = _readHost();
                    if (!current.IsReady) return current.Refusal;
                    if (!ReferenceEquals(current.Host, Host))
                        return PlayRefusal.Create(PlayRefusalCode.DeclarationChanged, "The Play host changed after this operation started.");
                }
                var accepted = CheckAcceptedDeclaration();
                if (accepted != null) return accepted;
                var scenes = FindReusableLoadedScenes(Host, Effects?.ReadMapSceneNames);
                if (scenes.Count != 0) return PlayRefusal.Create(PlayRefusalCode.ScenesWouldBeReused, "Open scenes that startup would reuse: " + string.Join(", ", scenes));
                return PlayAsLauncher.CheckEditorState()
                       ?? PlayAsLauncher.CheckLaunchConflicts(ControlledKeys, Environment.GetCommandLineArgs(), Host);
            }

            // 受理した宣言が登録に残り、表現と runtime 既定値が受理の時と同じか（install の待ちの間の変化で別の値の Play にしない）。
            private PlayRefusal? CheckAcceptedDeclaration()
            {
                if (Accepted == null) return null;
                if (!Host.TryFind(Accepted.DeclarationName, out var declaration))
                    return PlayRefusal.Create(PlayRefusalCode.DeclarationUnregistered, "The declaration '" + Accepted.DeclarationName + "' is no longer registered.");
                if (!string.Equals(declaration!.Representation.Primary, Accepted.Representation, StringComparison.Ordinal)
                    || declaration.RuntimeDefaults.Count != Accepted.RuntimeDefaults.Count
                    || !Accepted.RuntimeDefaults.All(x => declaration.RuntimeDefaults.Any(y =>
                        string.Equals(x.Key, y.Key, StringComparison.OrdinalIgnoreCase) && string.Equals(x.Value, y.Value, StringComparison.Ordinal))))
                    return PlayRefusal.Create(PlayRefusalCode.DeclarationChanged, "The declaration '" + Accepted.DeclarationName + "' changed after it was accepted.");
                return null;
            }

            /// <summary>bridge が置く環境変数。初回 Scene は App がその宣言に決めた値（受け取る側の App の定義）。</summary>
            internal IReadOnlyList<KeyValuePair<string, string>> BridgeValues(PublishedContent published, InstalledContent installed) =>
                PurposeLaunchSettings.DirectoryPlay(installed.RevisionRoot, installed.ManifestSha256, installed.Revision,
                    published.Representation, published.RuntimeDefaults, _firstSceneOf(published.DeclarationName), Host);

            /// <summary>
            /// 受理した宣言と経路 Built の対を、置く値と同じ世代に保存する（record は保存した選択ではなくこの対を写す）。世代は最初の書込の前に
            /// 受け取って保つ（途中の例外・入場の失敗では <see cref="ResetBridge"/> がこの世代だけを戻す）。
            /// </summary>
            public void Bridge(PublishedContent published, InstalledContent installed)
            {
                if (Effects?.Bridge is { } bridge) bridge(published, installed);
                else ContentDeliveryPlayBridge.ApplyForOnePlay(BridgeValues(published, installed), published.DeclarationName,
                    nameof(PlayEntryRoute.Built), generation => _issuedLedger = generation);
            }

            public void EnterPlaymode() => (Effects?.EnterPlaymode ?? EditorApplication.EnterPlaymode)();

            /// <summary>この操作が発行した世代の ledger だけを戻す（後から置かれた世代と手の ledger は触らない）。</summary>
            public void ResetBridge()
            {
                if (_issuedLedger.Length != 0) ContentDeliveryPlayBridge.ReleaseOnePlayLedger(_issuedLedger);
            }
        }

        /// <summary>検証 Play: 宣言から Full build → publish。manifest SHA-256 はこの操作の publish の値をそのまま使う（外から受け取る値が無い）。</summary>
        internal sealed class PurposeStages : DirectoryPlayStages
        {
            private readonly BuildPurposeDeclaration _declaration;

            internal PurposeStages(BuildPurposeDeclaration declaration, bool interactive, Func<string, string> firstSceneOf,
                ContentDeliveryWindow.Settings settings, PlayEntryHost? host = null, DirectoryPlayEffects? effects = null,
                Func<PlayHostRead>? readHost = null)
                : base(interactive, firstSceneOf, settings, host, effects, readHost) =>
                _declaration = declaration ?? throw new ArgumentNullException(nameof(declaration));

            public override PlayRefusal? CheckBeforeStart()
            {
                try { BuildContentCoordinator.PreflightOutput(Host.ContentArtifactsRoot, Path.Combine(Host.ContentArtifactsRoot, "transport")); }
                catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
                { return PlayRefusal.Create(PlayRefusalCode.VerifyBuildFailed, ex.Message); }
                if (Host.BuildForVerify == null && Effects?.BuildAndPublish == null)
                    return PlayRefusal.Create(PlayRefusalCode.VerifyBuildFailed, "This Play host does not provide a Verify build.");
                return CheckCommonBeforeStart(PurposeLaunchSettings.DirectoryPlayConfigKeys(_declaration.RuntimeDefaults));
            }

            public override PublishedContent Produce()
            {
                // build は同期（Editor が止まる。既存の Build menu と同じ）。build 関数と publish の root は登録の値（Full 以外の publish は拒否される）。
                if (Effects?.BuildAndPublish is { } build) return Accepted = build();
                BuildContentResult result;
                try { result = Host.BuildForVerify!(_declaration); }
                catch (Exception ex)
                {
                    if (PlayRefusal.FromException(ex) == null) PlayRefusal.Create(PlayRefusalCode.VerifyBuildFailed, ex.Message).AttachTo(ex);
                    throw;
                }
                var publishPath = Path.Combine(Host.ContentArtifactsRoot, "transport", result.Identity);
                BuildContentCoordinator.PreflightOutput(Host.ContentArtifactsRoot, publishPath);
                var published = ContentTransportPublisher.Publish(result, publishPath);
                var manifestPath = Path.Combine(published, "transport.json");
                var manifest = JsonUtility.FromJson<ContentTransportManifest>(File.ReadAllText(manifestPath))
                    ?? throw new InvalidOperationException("transport.json cannot be read: " + manifestPath);
                var mismatch = CompareDeclaration(manifest.declaration ?? new ContentManifestDeclaration(), _declaration);
                if (mismatch != null) throw new InvalidOperationException(mismatch);
                Debug.Log(LogPrefix + "published " + published);
                RecordOriginHead(published, ContentOriginHeadWriter.Write, message => Debug.LogWarning(message));
                Accepted = ToPublished(published, Sha256(manifestPath), manifest);
                return Accepted;
            }
        }

        /// <summary>From published directory: 結果 file と published directory の組を照合してから install する。</summary>
        internal sealed class ReceivedStages : DirectoryPlayStages
        {
            private readonly string _resultFilePath;
            private readonly Func<string?> _chooseFolder;
            private PublishedContent? _published;

            internal ReceivedStages(string resultFilePath, Func<string?> chooseFolder, bool interactive, Func<string, string> firstSceneOf,
                ContentDeliveryWindow.Settings settings, PlayEntryHost? host = null, DirectoryPlayEffects? effects = null,
                Func<PlayHostRead>? readHost = null)
                : base(interactive, firstSceneOf, settings, host, effects, readHost)
            {
                _resultFilePath = resultFilePath ?? throw new ArgumentNullException(nameof(resultFilePath));
                _chooseFolder = chooseFolder ?? throw new ArgumentNullException(nameof(chooseFolder));
            }

            public override PlayRefusal? CheckBeforeStart()
            {
                if (!File.Exists(_resultFilePath)) return PlayRefusal.MissingBatchResult(_resultFilePath);
                ContentBatchResult.Success? result;
                try { result = JsonUtility.FromJson<ContentBatchResult.Success>(File.ReadAllText(_resultFilePath)); }
                catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
                { return PlayRefusal.UnreadableBatchResult(ex.Message); }
                var reason = ValidateResultFile(result);
                if (reason != null) return reason;
                var directory = ResolvePublishedDirectory(result!, _chooseFolder);
                if (string.IsNullOrWhiteSpace(directory)) return PlayRefusal.NoPublishedDirectory();
                reason = ValidatePublished(result!, directory!, Host, out var manifest, out var declaration);
                if (reason != null) return reason;
                // ValidatePublished が照合した宣言を受理する。以後は保存した選択と独立にこの宣言で続ける。
                _published = ToPublished(Path.GetFullPath(directory!), result!.manifestSha256.ToLowerInvariant(), manifest!);
                Accepted = _published;
                return CheckCommonBeforeStart(PurposeLaunchSettings.DirectoryPlayConfigKeys(declaration!.RuntimeDefaults));
            }

            public override PublishedContent Produce() =>
                _published ?? throw new InvalidOperationException("The published directory was not validated.");
        }
    }
}
