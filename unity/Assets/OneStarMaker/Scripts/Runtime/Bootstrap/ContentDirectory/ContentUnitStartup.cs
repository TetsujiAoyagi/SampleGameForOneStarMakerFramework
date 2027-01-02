#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Config;
using OneStarMaker.Runtime.AssetBuildIntegration;
using OneStarMaker.Runtime.BuildContent;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Runtime
{
    internal enum ContentUnitStartupKind
    {
        /// <summary>単位の key が 1 つも無い。今までの起動の分岐のまま。</summary>
        None,
        /// <summary>単位に分けた revision の bootstrap の組を登録し、供給を付けて起動する。</summary>
        Units,
        /// <summary>単位の key があるのに起動できない設定。起動の失敗にする（key を無視して別の分岐で始めない）。</summary>
        Rejected,
    }

    /// <summary>単位の起動の設定（<see cref="ContentUnitStartup.Decide"/> が読んだ値）。</summary>
    internal sealed class ContentUnitStartupSettings
    {
        internal ContentUnitStartupSettings(string cacheRoot, string contentSet, string revision, string indexSha256, long diskBudgetBytes,
            string? originDirectory, Uri? originHttp, string representation, ContentUnitOverlaySettings? overlay = null)
        {
            CacheRoot = cacheRoot; ContentSet = contentSet; Revision = revision; IndexSha256 = indexSha256; DiskBudgetBytes = diskBudgetBytes;
            OriginDirectory = originDirectory; OriginHttp = originHttp; Representation = representation; Overlay = overlay;
        }

        /// <summary>単位の base に重ねる上書き（上書きの 2 key と <see cref="ContentUnitStartup.UnitOverlayBaseUnitsKey"/> の組）。無ければ null。</summary>
        internal ContentUnitOverlaySettings? Overlay { get; }

        /// <summary>content cache の root（絶対 path）。</summary>
        internal string CacheRoot { get; }
        internal string ContentSet { get; }
        /// <summary><c>content:buildIdentity</c> の値。索引の revision と等しいことは登録の検証（索引を読んだ後）が確かめる。</summary>
        internal string Revision { get; }
        /// <summary>索引（<c>revision.json</c>）の digest。cache の写しはこの値で照合し直し、写しの中身を根拠にしない。</summary>
        internal string IndexSha256 { get; }
        internal long DiskBudgetBytes { get; }
        /// <summary>供給の手元の取得元の root（絶対 path）。無ければ null。</summary>
        internal string? OriginDirectory { get; }
        /// <summary>供給の HTTP の取得元（絶対の http/https）。無ければ null。</summary>
        internal Uri? OriginHttp { get; }
        internal string Representation { get; }
    }

    /// <summary>単位の base に重ねる上書きの起動の設定。</summary>
    internal sealed class ContentUnitOverlaySettings
    {
        internal ContentUnitOverlaySettings(string path, string identity, IReadOnlyList<string> baseUnits)
        { Path = path; Identity = identity; BaseUnits = baseUnits; }

        /// <summary>上書きの directory の path（<c>editor:contentOverlayPath</c>）。</summary>
        internal string Path { get; }
        /// <summary>上書きの build の identity（<c>editor:contentOverlayIdentity</c>）。</summary>
        internal string Identity { get; }
        /// <summary>
        /// 上書きの層より前に登録する単位（起動の組そのもの。bootstrap の組を含み、登録の順。空にならない）。索引への所属と
        /// bootstrap の組の包含は、索引を読む Install が native の登録の前に確かめる。
        /// </summary>
        internal IReadOnlyList<string> BaseUnits { get; }
    }

    internal sealed class ContentUnitStartupDecision
    {
        internal static readonly ContentUnitStartupDecision None = new(ContentUnitStartupKind.None, null, string.Empty);

        private ContentUnitStartupDecision(ContentUnitStartupKind kind, ContentUnitStartupSettings? settings, string reason)
        { Kind = kind; Settings = settings; Reason = reason; }

        internal static ContentUnitStartupDecision Units(ContentUnitStartupSettings settings) => new(ContentUnitStartupKind.Units, settings, string.Empty);
        internal static ContentUnitStartupDecision Rejected(string reason) => new(ContentUnitStartupKind.Rejected, null, reason);

        internal ContentUnitStartupKind Kind { get; }
        /// <summary><see cref="ContentUnitStartupKind.Units"/> の時だけ在る。</summary>
        internal ContentUnitStartupSettings? Settings { get; }
        /// <summary><see cref="ContentUnitStartupKind.Rejected"/> の理由。</summary>
        internal string Reason { get; }
    }

    /// <summary>
    /// 単位に分けた revision の起動: config の単位の key の判定（<see cref="Decide"/>、純関数）と、bootstrap の組の検証・登録・供給の付け方（<see cref="Install"/>）。
    /// <para>
    /// 単位の key は入口が書き、利用者は書かない（明示した時は入口が介入しない）。bootstrap の組は key で渡さず、key の digest で照合した
    /// 索引から導く（入口と起動で組の導き方を 2 つにしない）。供給の無い単位の起動（bootstrap だけで遊べて残りの要求が失敗する形）を
    /// 成功に見せないため、取得元は少なくとも 1 つ要る。取得元は Framework の型で表せる値（手元の directory と http/https）だけを key で受け、
    /// host の設定 file を読まない。
    /// </para>
    /// <para>
    /// key の名前はここが正本である。host の入口は同じ文字列を書く。
    /// </para>
    /// </summary>
    internal static class ContentUnitStartup
    {
        internal const string CacheRootKey = "content:unitCacheRoot";
        internal const string ContentSetKey = "content:unitContentSet";
        internal const string IndexSha256Key = "content:unitRevisionIndexSha256";
        internal const string DiskBudgetBytesKey = "content:unitDiskBudgetBytes";
        internal const string OriginDirectoryKey = "content:unitOriginDirectory";
        internal const string OriginHttpKey = "content:unitOriginHttp";
        /// <summary>
        /// 単位の base に上書きを重ねる Play の、上書きの層より前に登録する単位（起動の組そのもの。bootstrap の組を含むので空にならない）を
        /// 登録の順に <c>,</c> で連ねた値。上書きの 2 key と組で置き、欠けを空と読まない。値を空にしないのは、Editor の Play の入口が値を
        /// 渡す口が process の環境変数だけで、空文字を置くと変数が消えるため（空を意味のある値にすると key の欠けと区別できない）。
        /// </summary>
        internal const string UnitOverlayBaseUnitsKey = "content:unitOverlayBaseUnits";

        /// <summary>単位の 6 key。どれか 1 つでもあれば単位の設定と読む（空文字を含む）。</summary>
        internal static readonly IReadOnlyList<string> UnitKeys = Array.AsReadOnly(new[]
        {
            CacheRootKey, ContentSetKey, IndexSha256Key, DiskBudgetBytesKey, OriginDirectoryKey, OriginHttpKey,
        });

        /// <summary>供給の取得元の id（key は id を運ばないので、起動が決める固定の名前）。</summary>
        internal const string DirectoryOriginId = "content-units-directory";
        internal const string HttpOriginId = "content-units-http";

        private const string RuntimeModeKey = "content:runtimeMode";
        private const string BuildIdentityKey = "content:buildIdentity";
        private const string RepresentationKey = "content:representation";
        // 単位の設定と同時に置けない key（今の 3 つの起動の分岐の入口と、上書きの digest の key）。上書きの path と identity は
        // content:unitOverlayBaseUnits と組で単位の上書きの Play になる（Decide の判定の表）。digest は目的 build の上書き（installed の pair）の key のまま。
        private static readonly string[] ExclusiveKeys =
        {
            "content:installedRevisionPath", "content:manifestSha256", "content:directoryPath", ContentOverlayStartup.OverlayDigestKey,
        };

        /// <summary>
        /// config から単位の起動かを決める。config は加工せずに受け、key の名前と「単位の key があるか」の集合、排他の key の抽出をここに持つ
        /// （initializer に残すと名前の誤りや集合の欠けが test に現れない）。単位の key が 1 つも無ければ <see cref="ContentUnitStartupDecision.None"/>。
        /// </summary>
        /// <param name="isEditorPlay">Editor の Play Mode か。</param>
        /// <param name="requiredPlayer">Player の protected config（required JSON）の起動か。</param>
        /// <param name="playerKind">Player の時だけ見る、重ねる前に検証した baked の種類。単位の上書きは Editor の Play に限る。</param>
        /// <remarks>
        /// 単位の上書きの key の組（上から順に当てる。拒否は全て <see cref="ContentUnitStartupKind.Rejected"/>）:
        /// 単位の 6 key も <see cref="UnitOverlayBaseUnitsKey"/> も無ければ <see cref="ContentUnitStartupDecision.None"/>（上書きの判定・目的 build の起動へ進む）。
        /// 単位の 6 key が無く <see cref="UnitOverlayBaseUnitsKey"/> がある、単位の key があり上書きの 2 key が無く <see cref="UnitOverlayBaseUnitsKey"/> がある、
        /// 上書きの 2 key の片方だけ、上書きの 2 key があり <see cref="UnitOverlayBaseUnitsKey"/> が無い（欠けを空と読まない）、path か identity が空・空白、
        /// 値が空文字・空の要素・重複・単位の名前の形でない要素を持つ、は拒む。値の単位が索引にあり bootstrap の組を全て含むことは、索引を読む
        /// <see cref="Install(ContentUnitStartupSettings, string, AssetManagement.AssetManagement)"/> が native の登録の前に確かめる。
        /// </remarks>
        internal static ContentUnitStartupDecision Decide(AppConfig config, bool isEditorPlay, bool requiredPlayer, PlayerContentKind playerKind)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var unitKeys = UnitKeys.Where(config.ContainsKey).ToArray();
            var hasBaseUnits = config.ContainsKey(UnitOverlayBaseUnitsKey);
            var present = hasBaseUnits ? unitKeys.Concat(new[] { UnitOverlayBaseUnitsKey }).ToArray() : unitKeys;
            if (present.Length == 0) return ContentUnitStartupDecision.None;
            // 新しい key だけの config を None に落とさない（目的 build の判定へ流さない）。
            if (unitKeys.Length == 0)
                return Reject(UnitOverlayBaseUnitsKey + " is a key of a revision divided into units and needs the unit keys.");
            if (requiredPlayer && playerKind != PlayerContentKind.Playable)
                return Reject("A Player cannot start a revision divided into units (" + string.Join(", ", present) + ").");
            if (!requiredPlayer && !isEditorPlay) return Reject("A revision divided into units is only available in Editor Play Mode.");
            var mode = config.ContainsKey(RuntimeModeKey) ? config.GetString(RuntimeModeKey) : null;
            if (!string.Equals(mode, "directory", StringComparison.Ordinal))
                return Reject("A revision divided into units needs content:runtimeMode=directory (it is " + (mode == null ? "absent" : "'" + mode + "'") + ").");
            var exclusive = ExclusiveKeys.Where(config.ContainsKey).ToArray();
            if (exclusive.Length != 0)
                return Reject("A revision divided into units cannot be combined with " + string.Join(", ", exclusive) + ".");

            var cacheRoot = config.GetString(CacheRootKey, string.Empty);
            if (!IsAbsolutePath(cacheRoot)) return Reject(CacheRootKey + " must be an absolute path.");
            var contentSet = config.GetString(ContentSetKey, string.Empty);
            if (!ContentManifestValidation.Segment(contentSet)) return Reject(ContentSetKey + " must be a content set name.");
            var digest = config.GetString(IndexSha256Key, string.Empty);
            if (!ContentManifestValidation.Hash(digest)) return Reject(IndexSha256Key + " must be 64 lowercase hex characters.");
            var budgetText = config.GetString(DiskBudgetBytesKey, string.Empty);
            if (!long.TryParse(budgetText, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var budget)
                || budget <= 0)
                return Reject(DiskBudgetBytesKey + " must be a positive integer.");
            var revision = config.GetString(BuildIdentityKey, string.Empty);
            if (!ContentManifestValidation.Segment(revision) || ContentRevisionIndex.IsUnitIdentity(revision))
                return Reject(BuildIdentityKey + " must be the revision of the unit index.");
            var representation = config.GetString(RepresentationKey, string.Empty);
            if (string.IsNullOrWhiteSpace(representation)) return Reject(RepresentationKey + " is required.");

            string? originDirectory = null;
            if (config.ContainsKey(OriginDirectoryKey))
            {
                originDirectory = config.GetString(OriginDirectoryKey, string.Empty);
                if (!IsAbsolutePath(originDirectory)) return Reject(OriginDirectoryKey + " must be an absolute path.");
            }
            Uri? originHttp = null;
            if (config.ContainsKey(OriginHttpKey))
            {
                var text = config.GetString(OriginHttpKey, string.Empty);
                if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                    return Reject(OriginHttpKey + " must be an absolute http or https URI.");
                originHttp = uri;
            }
            if (originDirectory == null && originHttp == null)
                return Reject("A revision divided into units needs " + OriginDirectoryKey + " or " + OriginHttpKey + " to supply the other units.");

            ContentUnitOverlaySettings? overlay = null;
            var hasPath = config.ContainsKey(ContentOverlayStartup.OverlayPathKey);
            var hasIdentity = config.ContainsKey(ContentOverlayStartup.OverlayIdentityKey);
            if (requiredPlayer && (hasPath || hasIdentity || hasBaseUnits))
                return Reject("An overlay on a revision divided into units is only available in Editor Play Mode.");
            if (!hasPath && !hasIdentity && hasBaseUnits)
                return Reject(UnitOverlayBaseUnitsKey + " needs an overlay (" + ContentOverlayStartup.OverlayPathKey + " and " +
                              ContentOverlayStartup.OverlayIdentityKey + ").");
            if (hasPath != hasIdentity)
                return Reject("An overlay on a revision divided into units needs both " + ContentOverlayStartup.OverlayPathKey + " and " +
                              ContentOverlayStartup.OverlayIdentityKey + ".");
            if (hasPath)
            {
                // 欠けを空集合と読まない: 上書きより先に登録する単位が分からないまま上書きを足すと、後から足す単位が上書きの版を隠しうる。
                if (!hasBaseUnits)
                    return Reject("An overlay on a revision divided into units needs " + UnitOverlayBaseUnitsKey + ".");
                var overlayPath = config.GetString(ContentOverlayStartup.OverlayPathKey, string.Empty);
                var overlayIdentity = config.GetString(ContentOverlayStartup.OverlayIdentityKey, string.Empty);
                if (string.IsNullOrWhiteSpace(overlayPath) || string.IsNullOrWhiteSpace(overlayIdentity))
                    return Reject(ContentOverlayStartup.OverlayPathKey + " and " + ContentOverlayStartup.OverlayIdentityKey + " must not be empty.");
                var value = config.GetString(UnitOverlayBaseUnitsKey, string.Empty);
                // 値は起動の組そのもので bootstrap の組を含むので、空文字は正しい値になりえない（欠けと同じく拒む）。
                if (value.Length == 0)
                    return Reject(UnitOverlayBaseUnitsKey + " must list the units to register before the overlay (it is never empty).");
                var baseUnits = value.Split(',');
                if (baseUnits.Any(x => !ContentRevisionIndex.IsValidUnitName(x)))
                    return Reject(UnitOverlayBaseUnitsKey + " must list unit names separated by ',' without empty elements.");
                if (baseUnits.Distinct(StringComparer.Ordinal).Count() != baseUnits.Length)
                    return Reject(UnitOverlayBaseUnitsKey + " must not list a unit twice.");
                overlay = new ContentUnitOverlaySettings(overlayPath, overlayIdentity, Array.AsReadOnly(baseUnits));
            }
            return ContentUnitStartupDecision.Units(new ContentUnitStartupSettings(Path.GetFullPath(cacheRoot), contentSet, revision, digest, budget,
                originDirectory == null ? null : Path.GetFullPath(originDirectory), originHttp, representation, overlay));

            static ContentUnitStartupDecision Reject(string reason) => ContentUnitStartupDecision.Rejected(reason);
        }

        /// <summary>
        /// key と値から実の <see cref="AppConfig"/> を作って <see cref="Decide"/> を呼ぶ test の口。Foundation を参照しない test assembly
        /// （OneStarMaker.Tests.Editor）が、asmdef の参照を足さずに同じ判定を通すために置く。判定の規則はここに無い。
        /// </summary>
        internal static ContentUnitStartupDecision DecideFromValues(IReadOnlyDictionary<string, string> values, bool isEditorPlay, bool requiredPlayer)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            return Decide(new AppConfig(new IConfigProvider[] { new FixedValues(values) }), isEditorPlay, requiredPlayer, PlayerContentKind.Smoke);
        }

        private sealed class FixedValues : IConfigProvider
        {
            private readonly IReadOnlyDictionary<string, string> _values;
            internal FixedValues(IReadOnlyDictionary<string, string> values) => _values = values;
            public void Load(Dictionary<string, string> store) { foreach (var pair in _values) store[pair.Key] = pair.Value; }
        }

        private static bool IsAbsolutePath(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim() != value) return false;
            try { return Path.IsPathRooted(value) && Path.IsPathFullyQualified(value); }
            catch (ArgumentException) { return false; }
        }

        /// <summary>供給の取得元の列（手元の directory → HTTP。どちらも申告を認める）。</summary>
        internal static IReadOnlyList<ContentAcquisitionOrigin> Origins(ContentUnitStartupSettings settings)
        {
            var origins = new List<ContentAcquisitionOrigin>(2);
            if (settings.OriginDirectory != null)
                origins.Add(new ContentAcquisitionOrigin(ContentOrigins.Directory(DirectoryOriginId, settings.OriginDirectory), ContentOriginTrust.AcceptDeclared));
            if (settings.OriginHttp != null)
                origins.Add(new ContentAcquisitionOrigin(ContentOrigins.Http(HttpOriginId, settings.OriginHttp), ContentOriginTrust.AcceptDeclared));
            return origins;
        }

        /// <summary>
        /// bootstrap の組を登録して AssetManagement に install し、要求の時点の供給を付けた session を返す。
        /// </summary>
        internal static UniTask<ContentDirectorySession> Install(ContentUnitStartupSettings settings, string target, AssetManagement.AssetManagement assetManagement)
            => Install(settings, target, assetManagement, null, CancellationToken.None);

        /// <param name="onInstalled">bootstrap の組を install して供給を付けた直後に session を受ける（起動の所有者が持つ）。</param>
        /// <param name="cancellationToken">上書きの前に起動の組の残りを供給で足す待ちの取消（起動の取消）。</param>
        internal static UniTask<ContentDirectorySession> Install(ContentUnitStartupSettings settings, string target, AssetManagement.AssetManagement assetManagement,
            Action<ContentDirectorySession>? onInstalled, CancellationToken cancellationToken)
            => Install(settings, target, assetManagement, _ => new UnityContentDirectoryBackend(),
                (session, origins, store, digest, budget) => new ContentUnitSupply(session, origins, store, digest, budget), onInstalled, cancellationToken);

        /// <param name="backendFor">単位の名前ごとの native の口（test は fake か記録の包みを渡す）。</param>
        /// <param name="createSupply">供給の作り方（取得元の列・store・索引の digest・予算は key から作った物を渡す。test は包みを渡す）。</param>
        /// <remarks>
        /// 組は key の digest で照合した索引から導き、cache の写しの中身を根拠にしない。native の登録の前の失敗（写しの digest の違い、索引の
        /// contentSet・revision・target の違い、<c>content:buildIdentity</c> が索引の revision と違う、組の単位の欠け）は何も登録しない。
        /// install の前の失敗は session を閉じ、install の後の失敗（供給の作成・付けの失敗）は AssetManagement ごと閉じる
        /// （AssetManagement が閉じた session を握り続けない）。この 2 つの後始末の close が失敗しても、投げるのは元の失敗のままで、
        /// close の失敗は Error の log に 1 行残す（元の失敗の診断を失わない）。どちらの段の失敗も <paramref name="onInstalled"/> の前で
        /// 呼び手は session を持たないので、残った登録の片付けと再試行はここで次の登録の前の巻き戻しの再試行へ預ける（予約は解除が通るまで
        /// gate に残る）。install の後の失敗では AssetManagement の directory も外す（呼び手の後始末は AssetManagement の directory を閉じない）。
        /// <para>
        /// 上書きの設定がある時は、(1) bootstrap の組の登録・install・供給の後に <paramref name="onInstalled"/> を呼び、(2) 設定の単位から
        /// bootstrap の組を除いた単位を値の順に供給で足して待ち（祖先は供給が足す。cache にあれば取得元を開かない）、最後に上書きの層を足す
        /// （<see cref="ContentDirectorySession.AppendOverlayInSection"/>）。どの段も最初の Scene と asset の load の前に終わる。(2) の失敗は
        /// 起動の失敗で、単位だけの Play へやり直さない。上書きの設定がある時は <paramref name="onInstalled"/> を必須にする（無ければ何も登録せずに
        /// InvalidConfiguration）。受けた呼び手が session を所有し、(2) の失敗の後始末（close。close の解除が失敗したら Play 停止の解除と巻き戻しの
        /// 保留）は呼び手の今の起動の失敗の経路だけが行う（ここは閉じない。後始末の所有者を 1 つにし、(2) の段に限ってここで close の失敗を扱う口を作らない）。
        /// (2) の待ちの間の Play 停止は、所有者が持つ session の停止が供給を止めて待ちを終わらせ、登録と gate を今の経路で返す。
        /// </para>
        /// </remarks>
        internal static async UniTask<ContentDirectorySession> Install(ContentUnitStartupSettings settings, string target,
            AssetManagement.AssetManagement assetManagement, Func<string, IContentNativeDirectory> backendFor,
            Func<ContentDirectorySession, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, string, long, ContentUnitSupply> createSupply,
            Action<ContentDirectorySession>? onInstalled = null, CancellationToken cancellationToken = default)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (assetManagement == null) throw new ArgumentNullException(nameof(assetManagement));
            if (backendFor == null) throw new ArgumentNullException(nameof(backendFor));
            if (createSupply == null) throw new ArgumentNullException(nameof(createSupply));
            var overlay = settings.Overlay;
            if (overlay != null && onInstalled == null)
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "An overlay on a revision divided into units needs the caller to own the session (onInstalled) before the overlay is added.",
                    settings.Revision, target);
            var store = new ContentCacheStore(settings.CacheRoot);
            VerifiedRevisionUnits verified;
            try { verified = InstalledRevisionUnits.VerifyBootstrap(store, settings.ContentSet, settings.Revision, settings.IndexSha256, target); }
            catch (ContentDeliveryException ex)
            {
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "The bootstrap units of " + settings.Revision + " are not installed as the revision index " + settings.IndexSha256 + " describes (" +
                    ex.Code + "): " + ex.Message, settings.Revision, target);
            }
            IReadOnlyList<string> remaining = Array.Empty<string>();
            if (overlay != null)
            {
                // 索引を読んだ後の検査（純関数の Decide では索引を読まない）。native の登録の前に拒む。値は起動の組そのものなので、
                // 全ての単位が索引にあり、bootstrap の組を全て含む。値の中の bootstrap の組の位置は見ない（bootstrap の組は (1) で先に登録する）。
                var unknown = overlay.BaseUnits.Where(x => verified.Index.FindUnit(x) == null).ToArray();
                if (unknown.Length != 0)
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, UnitOverlayBaseUnitsKey +
                        " lists units not in the revision index (" + string.Join(", ", unknown) + ").", settings.Revision, target);
                var missing = verified.UnitNames.Where(x => !overlay.BaseUnits.Contains(x, StringComparer.Ordinal)).ToArray();
                if (missing.Length != 0)
                    throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration, UnitOverlayBaseUnitsKey +
                        " does not contain the bootstrap set (missing " + string.Join(", ", missing) + ").", settings.Revision, target);
                remaining = overlay.BaseUnits.Where(x => !verified.UnitNames.Contains(x, StringComparer.Ordinal)).ToArray();
            }
            var session = ContentDirectorySession.RegisterVerifiedUnits(verified, backendFor);
            try { assetManagement.InstallContentDirectory(session); }
            catch
            {
                // close の失敗で元の失敗を置き換えない（目的 build の起動の経路と同じ形）。どちらも onInstalled の前なので、
                // 呼び手がこの session を二重に閉じる経路は無い。
                try { await session.CloseAsync(); }
                catch (Exception cleanupException)
                {
                    UnityEngine.Debug.LogError($"[AppInit] Content directory cleanup after unit install failure failed: {cleanupException}");
                    // この session は AssetManagement にも呼び手にも渡っていないので、ここで手放すと解除できなかった登録の持ち主が
                    // 居なくなる。Play 停止と同じ経路（未解除の層からもう 1 度解除し、失敗なら予約を gate に残したまま次の登録の前の
                    // 再試行へ預ける）で持ち主を引き渡す。この経路は投げない（解除の失敗は層の列が受け、保留は process に 1 つ）。
                    session.CompletePlayStop();
                }
                throw;
            }
            ContentUnitSupply supply;
            try
            {
                supply = createSupply(session, Origins(settings), store, settings.IndexSha256, settings.DiskBudgetBytes);
                session.AttachUnitSupply(supply);
            }
            catch
            {
                try { await assetManagement.CloseContentDirectoryAsync(); }
                catch (Exception cleanupException)
                {
                    UnityEngine.Debug.LogError($"[AppInit] Content directory cleanup after unit supply failure failed: {cleanupException}");
                    // close が投げると AssetManagement は directory を持ち続けるが、onInstalled の前なので呼び手はこの session を持たず、
                    // 呼び手の起動の失敗の後始末と Play 停止は AssetManagement の directory を閉じない。ここで手放すと解除できなかった
                    // 登録の持ち主が居なくなるので、1 つ目の catch と同じ経路（未解除の層からもう 1 度解除し、失敗なら予約を gate に
                    // 残したまま次の登録の前の再試行へ預ける）で持ち主を引き渡し、AssetManagement からも外す。この経路は投げない
                    // （この catch では供給はまだ session に付いていない（作成か付けが投げたので session の供給は null）。eviction は
                    // onInstalled の前の load の無い cache を走査するだけ）。
                    assetManagement.CompleteContentDirectoryPlayStop();
                }
                throw;
            }
            onInstalled?.Invoke(session);
            if (overlay == null) return session;
            // ここから先の失敗は session の所有者（onInstalled を受けた呼び手）の起動の失敗の経路が後始末する。
            foreach (var unit in remaining)
                await supply.EnsureRegisteredAsync(unit, cancellationToken);
            var appended = session.AppendOverlayInSection(overlay.Path, overlay.Identity);
            if (appended.Failure != null)
                throw appended.Failure as ContentDirectoryException ?? new ContentDirectoryException(ContentDirectoryFailureCode.RegistrationFailed,
                    "The overlay layer could not be added to the revision divided into units.", settings.Revision, target, innerException: appended.Failure);
            return session;
        }

        /// <summary>
        /// 起動の後の先読みを始める（Editor の初回 Scene の load の後に起動の配線が 1 回呼ぶ）。session に供給が付いていれば供給の先読みの開始の口を
        /// 呼ぶ。供給が無い（単位でない session）・止まっている・既に始めた時は何もしない。先読みの対象と順は供給が決める。
        /// </summary>
        /// <remarks>投げない: 起動の try の中から呼ばれ、先読みの開始の失敗で起動の失敗の後始末に入らない（失敗は Warning の 1 行に留める）。</remarks>
        internal static void StartPrefetch(ContentDirectorySession? session)
        {
            try { session?.Supply?.StartPrefetch(); }
            catch (Exception ex) { UnityEngine.Debug.LogWarning("[ContentUnits] The prefetch could not start: " + ex.Message); }
        }

        /// <summary>
        /// Editor の Play の複製（開いている Scene の写し）を要求する前に、複製の Scene の entry を持つ単位（索引の答え）を供給で登録する。
        /// <para>
        /// 複製の load は loader の準備（単位の供給元の <c>PrepareAsync</c>）を通らないが、Scene の付随 asset の読みは「Scene の単位は準備で
        /// 登録済み」を前提に供給を通らない。前提を崩すのは複製の経路の方なので、複製の経路の起動がここで前提を満たし直す。
        /// 起動は複製の物理の load（取り込み）より前に呼び、完了を待ってから取り込みへ進む（複製を load する前に失敗すれば、片付ける複製が無い）。
        /// </para>
        /// </summary>
        /// <param name="identities">要求する複製の Scene の identity（宣言の並び順）。</param>
        /// <param name="representation">起動の設定の表現（SceneDirector の要求と同じ値）。その表現の entry が無ければ Full で引く（索引の fallback）。</param>
        /// <returns>この呼び出しが揃えた単位（呼んだ時点で登録済みでなかった物）の名前を索引の順に重複なく。祖先は含めない（供給が足す）。</returns>
        /// <remarks>
        /// 単位の session でなければ何もしない（目的 build・directory の path の起動を変えない）。索引に無い identity（base に無い新しい Scene の
        /// 複製）は飛ばす。単位の session なのに供給が無い時は <see cref="InvalidOperationException"/>。供給の失敗は握らずにそのまま投げる
        /// （起動の失敗にし、単位だけの複製なしの Play へやり直さない）。
        /// </remarks>
        internal static async UniTask<IReadOnlyList<string>> EnsureSnapshotUnitsAsync(ContentDirectorySession session, IReadOnlyList<string> identities,
            string? representation, CancellationToken cancellationToken)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (identities == null) throw new ArgumentNullException(nameof(identities));
            var units = session.VerifiedUnits;
            if (units == null) return Array.Empty<string>();
            var supply = session.Supply ?? throw new InvalidOperationException(
                "The content directory session is a revision divided into units but has no unit supply to register the units of the play snapshot scenes.");
            var wanted = new HashSet<string>(StringComparer.Ordinal);
            foreach (var identity in identities)
            {
                var unit = UnitOfSnapshotScene(units.Index, identity, representation);
                if (unit != null && !session.HasUnit(unit)) wanted.Add(unit);
            }
            // 索引の順（親が子より先）。並びの順で足さない: 揃える順を宣言の並びに依らせない。
            var ordered = units.Index.Units.Select(x => x.Name).Where(wanted.Contains).ToArray();
            foreach (var unit in ordered)
                await supply.EnsureRegisteredAsync(unit, cancellationToken);
            return Array.AsReadOnly(ordered);
        }

        /// <summary>
        /// 複製の単位を揃えた段の 1 行（<c>[AppInit] Editor play snapshot units: ensured=&lt;名前の列、無ければ -&gt; skipped=&lt;索引に無い identity の数&gt;</c>）。
        /// 複製の要求の行は要求の中の祖先の load の後に出るので、揃える段が取り込みと要求より前に走ったことはこの行の位置で読む。
        /// </summary>
        internal static string FormatSnapshotUnits(ContentDirectorySession session, IReadOnlyList<string> identities, string? representation,
            IReadOnlyList<string> ensured)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (identities == null) throw new ArgumentNullException(nameof(identities));
            if (ensured == null) throw new ArgumentNullException(nameof(ensured));
            var index = session.VerifiedUnits?.Index ?? throw new ArgumentException("The session is not a unit session.", nameof(session));
            var skipped = identities.Count(x => UnitOfSnapshotScene(index, x, representation) == null);
            return "[AppInit] Editor play snapshot units: ensured=" + (ensured.Count == 0 ? "-" : string.Join(",", ensured)) + " skipped=" + skipped;
        }

        // 複製の Scene の単位は loader の単位の供給元と同じ引き方（Scene の kind、要求の表現、その表現が無ければ Full）で索引に聞く。
        private static string? UnitOfSnapshotScene(ContentRevisionIndex index, string identity, string? representation)
            => index.FindUnitOf(BuildContentKind.Scene, identity, representation);

        /// <summary>登録に成功した時の 1 行（<c>from=units bootstrap=&lt;名前の列&gt;</c>）。</summary>
        internal static string FormatRegistered(ContentDirectorySession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            var units = session.VerifiedUnits ?? throw new ArgumentException("The session is not a unit session.", nameof(session));
            return "[AppInit] Content directory registered: identity=" + session.BuildIdentity + " from=units bootstrap=" + string.Join(",", units.UnitNames);
        }
    }
}
