#nullable enable

using System;
using System.IO;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Runtime
{
    /// <summary>
    /// 起動の構成の決定が設定のほかに見る、起動の状態。Unity の <c>Application</c> から取る値は呼び手が渡す（決定は Unity を呼ばない）。
    /// </summary>
    internal readonly struct ContentDirectoryStartupContext
    {
        /// <param name="isEditorPlay">Editor の Play Mode の起動か。</param>
        /// <param name="isPlayerConfiguration">Player の required file の構成か。</param>
        /// <param name="bakedPlayerContent">検証済みの baked。Player の構成の時は必須。</param>
        /// <param name="installRoot">Player に同梱した directory の相対 path の起点。</param>
        internal ContentDirectoryStartupContext(bool isEditorPlay, bool isPlayerConfiguration,
            PlayerBakedContentConfiguration? bakedPlayerContent, string installRoot)
        {
            IsEditorPlay = isEditorPlay;
            IsPlayerConfiguration = isPlayerConfiguration;
            BakedPlayerContent = bakedPlayerContent;
            InstallRoot = installRoot;
        }

        internal bool IsEditorPlay { get; }
        internal bool IsPlayerConfiguration { get; }
        internal PlayerBakedContentConfiguration? BakedPlayerContent { get; }
        internal string InstallRoot { get; }

        /// <summary>検証済みの baked の種類（重ねた後の設定の値ではない）。Player の構成でなければ Smoke で、分岐は種類を見ない。</summary>
        internal PlayerContentKind PlayerKind =>
            IsPlayerConfiguration && BakedPlayerContent != null ? BakedPlayerContent.PlayerKind : PlayerContentKind.Smoke;
    }

    /// <summary>
    /// Content Directory で始める起動の、決まった構成。<see cref="Decide"/> が設定と起動の状態から作る。値だけを持つ。
    /// <para>
    /// 表現・初回 Scene・build の identity は利用側の設定（Player では exe と対の baked）の値で、共有版の中の宣言からは取らない。
    /// 宣言との違いは、登録の後に Warning で知らせる。
    /// </para>
    /// </summary>
    internal sealed class ContentDirectoryStartupConfiguration
    {
        // build root は Unity の BuildTarget と Player subtarget を一つの文字列で保存する。
        // Editor 側の Content Directory 出力名を変更する場合は、この照合値も同時に更新する。
        internal const string Target = "StandaloneWindows64-Player";

        /// <param name="readStartupValue">起動の設定の key から値を引く。key が無ければ null。directory の宣言との比較に使う。</param>
        internal ContentDirectoryStartupConfiguration(string path, string buildIdentity, string representation, string firstScene,
            Func<string, string?> readStartupValue, VerifiedInstalledRevision? verifiedRevision = null,
            ContentOverlayStartupDecision? overlay = null, ContentUnitStartupSettings? units = null, bool expectsEditorSnapshots = false)
        {
            Path = path;
            BuildIdentity = buildIdentity;
            Representation = representation;
            FirstScene = firstScene;
            ReadStartupValue = readStartupValue ?? throw new ArgumentNullException(nameof(readStartupValue));
            VerifiedRevision = verifiedRevision;
            Overlay = overlay;
            Units = units;
            ExpectsEditorSnapshots = expectsEditorSnapshots;
        }

        internal string Path { get; }
        internal string BuildIdentity { get; }
        internal string Representation { get; }
        internal string FirstScene { get; }
        internal Func<string, string?> ReadStartupValue { get; }
        internal VerifiedInstalledRevision? VerifiedRevision { get; }
        /// <summary>重ねる上書き（<see cref="ContentOverlayStartupKind.Overlay"/> の決定）。無ければ null。検証済みの base の分岐だけが持つ。</summary>
        internal ContentOverlayStartupDecision? Overlay { get; }
        /// <summary>単位に分けた revision の起動の設定（<see cref="ContentUnitStartupKind.Units"/> の決定）。無ければ null。</summary>
        internal ContentUnitStartupSettings? Units { get; }
        /// <summary>この Play が Editor の Scene の複製（snapshot）を宣言したか。Player では常に偽。</summary>
        internal bool ExpectsEditorSnapshots { get; }

        /// <summary>
        /// directory で始めるかと、何を登録するかを決める。<c>addressables</c> なら null。
        /// 誤った設定は例外にし、key を残したまま base だけや addressables で始めない。そのため判定は
        /// 単位 → 上書き → Player の照合 → addressables → installed の pair → mode の順に行う。
        /// </summary>
        /// <exception cref="ContentDirectoryException">設定が規則に合わない。下の型（Player の照合、receipt の検証など）の例外は包まずに通す。</exception>
        internal static ContentDirectoryStartupConfiguration? Decide(AppConfig config, in ContentDirectoryStartupContext context)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var isPlayer = context.IsPlayerConfiguration;
            var baked = context.BakedPlayerContent;
            if (isPlayer && baked == null)
                throw Invalid("Baked Player content configuration is unavailable.");

            var modeSpecified = config.ContainsKey("content:runtimeMode");
            var mode = modeSpecified ? config.GetString("content:runtimeMode") : string.Empty;
            var installedRoot = config.GetString("content:installedRevisionPath", string.Empty);
            var installedDigest = config.GetString("content:manifestSha256", string.Empty);
            var hasInstalledRoot = installedRoot.Length > 0;
            var hasInstalledDigest = installedDigest.Length > 0;

            // 単位の判定が None でない時は、上書きの判定を呼ばない（目的 build の上書きの規則は installed の pair を要する。
            // 単位の base に重ねる上書きの key の組は ContentUnitStartup が見る）。
            var units = ContentUnitStartup.Decide(config, context.IsEditorPlay, isPlayer, context.PlayerKind);
            if (units.Kind == ContentUnitStartupKind.Rejected) throw Invalid(units.Reason);
            var overlayDecision = units.Kind != ContentUnitStartupKind.None ? ContentOverlayStartupDecision.None : ContentOverlayStartup.Decide(
                config.ContainsKey(ContentOverlayStartup.OverlayPathKey), config.GetString(ContentOverlayStartup.OverlayPathKey, string.Empty),
                config.ContainsKey(ContentOverlayStartup.OverlayIdentityKey), config.GetString(ContentOverlayStartup.OverlayIdentityKey, string.Empty),
                config.ContainsKey(ContentOverlayStartup.OverlayDigestKey), config.GetString(ContentOverlayStartup.OverlayDigestKey, string.Empty),
                context.IsEditorPlay, isPlayer, context.PlayerKind, modeSpecified, mode, hasInstalledRoot && hasInstalledDigest);
            if (overlayDecision.Kind == ContentOverlayStartupKind.Rejected) throw Invalid(overlayDecision.Reason);
            var overlay = overlayDecision.Kind == ContentOverlayStartupKind.Overlay ? overlayDecision : null;

            if (units.Kind == ContentUnitStartupKind.Units)
            {
                var settings = units.Settings!;
                var (unitRepresentation, unitFirstScene) = isPlayer
                    ? PlayerContentConfiguration.ResolveUnits(baked!, config, settings, Target)
                    : (settings.Representation, ReadEditorFirstScene(config));
                return Create(settings.CacheRoot, settings.Revision, unitRepresentation, unitFirstScene, null, null, settings);
            }

            if (isPlayer)
            {
                // protected の値は addressables の分岐より先に照合する。addressables の override で検査を迂回させない。
                if (!string.Equals(mode, baked!.RuntimeMode, StringComparison.Ordinal))
                    throw Invalid("Protected Player runtime mode was overridden.", baked.BuildIdentity);
                if (hasInstalledRoot != hasInstalledDigest)
                    throw Invalid(IncompletePairMessage, baked.BuildIdentity);
            }
            if (string.Equals(mode, "addressables", StringComparison.Ordinal)) return null;
            if (hasInstalledRoot != hasInstalledDigest)
                throw Invalid(IncompletePairMessage);
            if (!modeSpecified)
            {
                // mode が無い時は、検証できる pair があるときだけ directory にする。known-good は見ない。
                if (!hasInstalledRoot)
                    throw Invalid("content:runtimeMode is required unless a verified installed revision pair is provided.");
                mode = "directory";
            }
            if (!string.Equals(mode, "directory", StringComparison.Ordinal))
                throw Invalid("content:runtimeMode must be addressables or directory.");

            if (!context.IsEditorPlay)
            {
                if (!isPlayer)
                    throw Invalid("Content Directory runtime mode is only available in Editor Play Mode.");
                var player = PlayerContentConfiguration.Resolve(baked!, config, context.InstallRoot, Target);
                if (!Directory.Exists(player.Path))
                    throw Invalid("Configured Player content directory does not exist.", player.Identity);
                return Create(player.Path, player.Identity, player.Representation, player.FirstScene, player.VerifiedRevision, overlay, null);
            }

            var path = config.GetString("content:directoryPath", string.Empty);
            var identity = config.GetString("content:buildIdentity", string.Empty);
            var representation = config.GetString("content:representation", string.Empty);
            var firstScene = ReadEditorFirstScene(config);
            if ((string.IsNullOrWhiteSpace(path) && !hasInstalledRoot) || string.IsNullOrWhiteSpace(identity) || string.IsNullOrWhiteSpace(representation))
                throw Invalid("Directory mode requires absolute directoryPath, buildIdentity, and representation.");
            if (hasInstalledRoot)
            {
                // receipt から読むのは照合に要る contentSet だけで、起動の値は設定から取る。
                var contentSet = ContentDeliveryFiles.ReadJson<ContentInstallReceipt>(System.IO.Path.Combine(installedRoot, "receipt.json")).contentSet;
                var verified = InstalledRevisionVerifier.Verify(installedRoot, installedDigest, contentSet, identity, Target);
                return Create(verified.ContentPath, identity, representation, firstScene, verified, overlay, null);
            }
            // 起動・登録・削除の gate が同じ正規化した path を使う。別名の path を別の revision と見なすと、使用中の directory の削除を許してしまう。
            if (!ContentRevisionGate.TryNormalize(identity, Target, path, out var fullPath))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Content directory path is invalid.", identity, Target, representation: representation);
            if (!Directory.Exists(fullPath))
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "Configured content directory does not exist.", identity, Target, representation: representation);
            return Create(fullPath, identity, representation, firstScene, null, null, null);

            ContentDirectoryStartupConfiguration Create(string contentPath, string buildIdentity, string effectiveRepresentation, string scene,
                VerifiedInstalledRevision? verifiedRevision, ContentOverlayStartupDecision? overlayToLayer, ContentUnitStartupSettings? unitSettings)
                => new(contentPath, buildIdentity, effectiveRepresentation, scene,
                    key => config.ContainsKey(key) ? config.GetString(key) : null,
                    verifiedRevision, overlayToLayer, unitSettings, ReadsEditorSnapshotKey(config));
        }

        /// <summary>Editor の directory Play の初回 Scene。設定に無ければ空で、初回 content Scene を load しない。</summary>
        internal static string ReadEditorFirstScene(AppConfig config) =>
            config.GetString("content:firstScene", string.Empty).Trim();

        private const string IncompletePairMessage = "Installed revision path and manifest digest must be provided together.";

        private static bool ReadsEditorSnapshotKey(AppConfig config)
        {
#if UNITY_EDITOR
            return config.GetBool(EditorPlaySnapshotBridge.ExpectedConfigKey);
#else
            return false;
#endif
        }

        private static ContentDirectoryException Invalid(string message) =>
            new(ContentDirectoryFailureCode.InvalidConfiguration, message);

        private static ContentDirectoryException Invalid(string message, string buildIdentity) =>
            new(ContentDirectoryFailureCode.InvalidConfiguration, message, buildIdentity, Target);
    }
}
