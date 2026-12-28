#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace OneStarMaker.Runtime.BuildContent.Distribution
{
    /// <summary>
    /// 根の口（<see cref="ContentCacheStore.DeclareSelection"/>・<see cref="ContentCacheStore.MarkLaunched"/>・<see cref="ContentCacheStore.ReleaseOwner"/>）と
    /// <see cref="ContentCacheStore.SetBudget(long)"/> 等の記録操作の結果。取消を受ける入口の例外は各メソッドを参照。
    /// </summary>
    public enum ContentRootWriteStatus
    {
        /// <summary>記録を置き換えたか、対象 owner の行が既に無かった。</summary>
        Written,
        /// <summary>記録が判定できない・別の版の OSM の物で、上書きしなかった（または書き込みそのものが失敗した）。記録は前のまま。</summary>
        RecordUnreadable,
        /// <summary>cache の lock が取れなかった（別の操作が使っている）。記録は前のまま。</summary>
        Busy,
    }

    /// <summary>entry の分類。回収の順は投機 → 利用済み。</summary>
    public enum ContentRetentionClass
    {
        /// <summary>要求の取得が着いた、利用の記録が無い、または起動に使った entry。</summary>
        Used,
        /// <summary>先読みの取得が入れて、要求の取得がまだ着いていない entry。根は守らない（起動の根が名指しした単位を除く）。</summary>
        Speculative,
    }

    /// <summary>根の種別。持ち主は contentSet ごとに、それぞれ 0〜1 件を持つ。</summary>
    public enum ContentRootKind
    {
        /// <summary>今の作業が選んだ revision（host の pin か、取得で選んだ base）。</summary>
        Selection,
        /// <summary>最後に起動に成功した revision。</summary>
        Launch,
    }

    /// <summary>
    /// 根の値: contentSet・revision・digest の組。形（単位の revision か目的 build か）を持たない。digest は目的 build なら manifest の digest、
    /// 単位の revision なら索引の digest。まだ cache に無い revision を指してよい（検証しない）。
    /// </summary>
    public sealed class ContentRetentionRoot
    {
        public ContentRetentionRoot(string contentSet, string revision, string digest)
        {
            ContentSet = ContentOriginQuery.RequireSegment(contentSet, nameof(contentSet));
            Revision = ContentOriginQuery.RequireSegment(revision, nameof(revision));
            if (ContentRevisionIndex.IsUnitIdentity(revision))
                throw new ArgumentException("A root names a revision, not a unit identity.", nameof(revision));
            if (!ContentManifestValidation.Hash(digest))
                throw new ArgumentException("The root digest must be 64 lowercase hex characters.", nameof(digest));
            Digest = digest;
        }

        public string ContentSet { get; }
        public string Revision { get; }
        public string Digest { get; }
    }

    /// <summary>記録に在る根の 1 件（観測）。期限の切れた根も、記録から落ちるまでは <see cref="IsActive"/> が偽で出る。</summary>
    public sealed class ContentCacheRootInfo
    {
        internal ContentCacheRootInfo(string owner, ContentRootKind kind, string contentSet, string revision, string digest,
            IReadOnlyList<string> launchedUnits, DateTime lastActivityUtc, TimeSpan lifetime, bool isActive)
        {
            Owner = owner;
            Kind = kind;
            ContentSet = contentSet;
            Revision = revision;
            Digest = digest;
            LaunchedUnits = launchedUnits;
            LastActivityUtc = lastActivityUtc;
            Lifetime = lifetime;
            IsActive = isActive;
        }

        public string Owner { get; }
        public ContentRootKind Kind { get; }
        public string ContentSet { get; }
        public string Revision { get; }
        public string Digest { get; }
        /// <summary>起動の根が名指しした単位の名前（起動に使った単位。選択の根では空）。</summary>
        public IReadOnlyList<string> LaunchedUnits { get; }
        /// <summary>持ち主が根の口を最後に呼んだ時刻（持ち主ごと。根ごとではない）。</summary>
        public DateTime LastActivityUtc { get; }
        /// <summary>持ち主の期限（最後の活動からこの長さを過ぎると根が外れる）。</summary>
        public TimeSpan Lifetime { get; }
        public DateTime ExpiresUtc => LastActivityUtc + Lifetime;
        /// <summary>観測の時点で根が効いているか（時計が最後の活動より前なら有効）。</summary>
        public bool IsActive { get; }
    }

    /// <summary>容量の持ち主の種別。</summary>
    public enum ContentCapacityHolderKind
    {
        /// <summary>有効な根が守る entry（根の記録が読めない間は全ての正常な entry）。</summary>
        Root,
        /// <summary>今回の対象と、呼び手がその 1 回に渡した保護の列の entry。</summary>
        Protected,
        /// <summary>回収の候補だったが、消せなかった（lease で拒まれた等）か、消しても足りないので消さなかった entry。</summary>
        NotReclaimed,
        /// <summary>書き込み中の install の予約（admission で確保し、まだ公開していない）。値の順を変えずに末尾へ足した。</summary>
        Reserved,
    }

    /// <summary><see cref="ContentDeliveryFailureCode.BudgetUnsatisfied"/> の失敗で、容量を持っている entry の 1 件。</summary>
    public sealed class ContentCapacityHolder
    {
        internal ContentCapacityHolder(ContentCapacityHolderKind kind, string contentSet, string name, long bytes, IEnumerable<string> rootOwners,
            bool speculative = false)
        {
            Speculative = speculative;
            Kind = kind;
            ContentSet = contentSet;
            Name = name;
            Bytes = bytes;
            RootOwners = Array.AsReadOnly(rootOwners.ToArray());
        }

        public ContentCapacityHolderKind Kind { get; }
        public string ContentSet { get; }
        /// <summary>entry の名前（revision か単位の identity）。</summary>
        public string Name { get; }
        public long Bytes { get; }
        /// <summary>この entry を守る根の持ち主（<see cref="ContentCapacityHolderKind.Root"/> の時。根の記録が読めない時は空）。</summary>
        public IReadOnlyList<string> RootOwners { get; }
        /// <summary>
        /// <see cref="ContentCapacityHolderKind.Reserved"/> の予約が先読みの取得の物なら真（他の種類では偽）。host が「先読みの予約のために入らない」と
        /// 本当の不足を分ける入力（待つか再試行するかの policy は呼び手）。
        /// </summary>
        public bool Speculative { get; }

        /// <summary>失敗の例外の <c>Data</c> の key。値は <see cref="ContentCapacityHolder"/> の配列。</summary>
        internal const string DataKey = "CapacityHolders";

        internal static IReadOnlyList<ContentCapacityHolder> From(Exception? failure)
            => failure?.Data[DataKey] as ContentCapacityHolder[] ?? (IReadOnlyList<ContentCapacityHolder>)Array.Empty<ContentCapacityHolder>();
    }
}
