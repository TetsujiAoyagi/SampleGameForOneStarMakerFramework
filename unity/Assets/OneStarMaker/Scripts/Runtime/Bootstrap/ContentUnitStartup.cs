#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using OneStarMaker.Foundation.Config;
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
            string? originDirectory, Uri? originHttp, string representation)
        {
            CacheRoot = cacheRoot; ContentSet = contentSet; Revision = revision; IndexSha256 = indexSha256; DiskBudgetBytes = diskBudgetBytes;
            OriginDirectory = originDirectory; OriginHttp = originHttp; Representation = representation;
        }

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
        // 単位の設定と同時に置けない key（今の 3 つの起動の分岐の入口と、上書きの 3 key）。
        private static readonly string[] ExclusiveKeys =
        {
            "content:installedRevisionPath", "content:manifestSha256", "content:directoryPath",
            ContentOverlayStartup.OverlayPathKey, ContentOverlayStartup.OverlayIdentityKey, ContentOverlayStartup.OverlayDigestKey,
        };

        /// <summary>
        /// config から単位の起動かを決める。config は加工せずに受け、key の名前と「単位の key があるか」の集合、排他の key の抽出をここに持つ
        /// （initializer に残すと名前の誤りや集合の欠けが test に現れない）。単位の key が 1 つも無ければ <see cref="ContentUnitStartupDecision.None"/>。
        /// </summary>
        /// <param name="isEditorPlay">Editor の Play Mode か。</param>
        /// <param name="requiredPlayer">Player の protected config（required JSON）の起動か。</param>
        internal static ContentUnitStartupDecision Decide(AppConfig config, bool isEditorPlay, bool requiredPlayer)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            var present = UnitKeys.Where(config.ContainsKey).ToArray();
            if (present.Length == 0) return ContentUnitStartupDecision.None;
            if (requiredPlayer) return Reject("A Player cannot start a revision divided into units (" + string.Join(", ", present) + ").");
            if (!isEditorPlay) return Reject("A revision divided into units is only available in Editor Play Mode.");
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
            return ContentUnitStartupDecision.Units(new ContentUnitStartupSettings(Path.GetFullPath(cacheRoot), contentSet, revision, digest, budget,
                originDirectory == null ? null : Path.GetFullPath(originDirectory), originHttp, representation));

            static ContentUnitStartupDecision Reject(string reason) => ContentUnitStartupDecision.Rejected(reason);
        }

        /// <summary>
        /// key と値から実の <see cref="AppConfig"/> を作って <see cref="Decide"/> を呼ぶ test の口。Foundation を参照しない test assembly
        /// （OneStarMaker.Tests.Editor）が、asmdef の参照を足さずに同じ判定を通すために置く。判定の規則はここに無い。
        /// </summary>
        internal static ContentUnitStartupDecision DecideFromValues(IReadOnlyDictionary<string, string> values, bool isEditorPlay, bool requiredPlayer)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            return Decide(new AppConfig(new IConfigProvider[] { new FixedValues(values) }), isEditorPlay, requiredPlayer);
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
            => Install(settings, target, assetManagement, _ => new UnityContentDirectoryBackend(),
                (session, origins, store, digest, budget) => new ContentUnitSupply(session, origins, store, digest, budget));

        /// <param name="backendFor">単位の名前ごとの native の口（test は fake か記録の包みを渡す）。</param>
        /// <param name="createSupply">供給の作り方（取得元の列・store・索引の digest・予算は key から作った物を渡す。test は包みを渡す）。</param>
        /// <remarks>
        /// 組は key の digest で照合した索引から導き、cache の写しの中身を根拠にしない。native の登録の前の失敗（写しの digest の違い、索引の
        /// contentSet・revision・target の違い、<c>content:buildIdentity</c> が索引の revision と違う、組の単位の欠け）は何も登録しない。
        /// install の前の失敗は session を閉じ、install の後の失敗（供給の作成・付けの失敗）は AssetManagement ごと閉じる
        /// （AssetManagement が閉じた session を握り続けない）。
        /// </remarks>
        internal static async UniTask<ContentDirectorySession> Install(ContentUnitStartupSettings settings, string target,
            AssetManagement.AssetManagement assetManagement, Func<string, IContentNativeDirectory> backendFor,
            Func<ContentDirectorySession, IReadOnlyList<ContentAcquisitionOrigin>, ContentCacheStore, string, long, ContentUnitSupply> createSupply)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (assetManagement == null) throw new ArgumentNullException(nameof(assetManagement));
            if (backendFor == null) throw new ArgumentNullException(nameof(backendFor));
            if (createSupply == null) throw new ArgumentNullException(nameof(createSupply));
            var store = new ContentCacheStore(settings.CacheRoot);
            VerifiedRevisionUnits verified;
            try { verified = InstalledRevisionUnits.VerifyBootstrap(store, settings.ContentSet, settings.Revision, settings.IndexSha256, target); }
            catch (ContentDeliveryException ex)
            {
                throw new ContentDirectoryException(ContentDirectoryFailureCode.InvalidConfiguration,
                    "The bootstrap units of " + settings.Revision + " are not installed as the revision index " + settings.IndexSha256 + " describes (" +
                    ex.Code + "): " + ex.Message, settings.Revision, target);
            }
            var session = ContentDirectorySession.RegisterVerifiedUnits(verified, backendFor);
            try { assetManagement.InstallContentDirectory(session); }
            catch
            {
                await session.CloseAsync();
                throw;
            }
            try
            {
                var supply = createSupply(session, Origins(settings), store, settings.IndexSha256, settings.DiskBudgetBytes);
                session.AttachUnitSupply(supply);
            }
            catch
            {
                await assetManagement.CloseContentDirectoryAsync();
                throw;
            }
            return session;
        }

        /// <summary>登録に成功した時の 1 行（<c>from=units bootstrap=&lt;名前の列&gt;</c>）。</summary>
        internal static string FormatRegistered(ContentDirectorySession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            var units = session.VerifiedUnits ?? throw new ArgumentException("The session is not a unit session.", nameof(session));
            return "[AppInit] Content directory registered: identity=" + session.BuildIdentity + " from=units bootstrap=" + string.Join(",", units.UnitNames);
        }
    }
}
