#nullable enable

namespace OneStarMaker.Runtime.ContentResolution
{
    /// <summary>
    /// 候補の <see cref="ContentCandidate.Facts"/> に互換の事実を書く予約 key。
    /// 既存の候補の型に欄を足さずに engine と root schema の version を渡すための入れ物で、
    /// 値を書くのは供給元の adapter、読むのは <see cref="ContentCompatibilityRule"/> である。
    /// </summary>
    /// <remarks>
    /// key が無い・値が空の候補は採られない（比べられない事実を「一致」と扱わないため）。
    /// <see cref="ReservedPrefix"/> の下の、ここに無い key は規則が読まず、判定に影響しない。
    /// ホスト固有の事実（宣言の名前・表現・graph の version 等）はここに定義しない。
    /// それらはホストが自分の key で書き、自分の述語で比べる（汎用の判定はホストの宣言を知らない）。
    /// </remarks>
    public static class ContentCompatibilityFactKeys
    {
        /// <summary>予約 key の接頭辞。ホスト固有の key はこの接頭辞を使わない。</summary>
        public const string ReservedPrefix = "osm.compat.";

        /// <summary>
        /// 候補を作った engine の version。記録の事実で、互換の規則は在る事（空・空白でない事）だけを見て、値は比べない
        /// （別の engine の版で作った候補も採る）。版で制限したい host は自分の述語でこの事実を読む。
        /// </summary>
        public const string EngineVersion = ReservedPrefix + "engineVersion";

        /// <summary>
        /// 候補の root schema の version。ASCII の <c>1</c>〜<c>9</c> で始まる 9 桁以内の 10 進表記だけを受け付ける。
        /// </summary>
        public const string RootSchemaVersion = ReservedPrefix + "rootSchemaVersion";

        /// <summary>上書きの候補が重なる base の contentSet（上書きの root の記録）。互換の基準の contentSet と比べる。</summary>
        public const string OverlayBaseContentSet = ReservedPrefix + "overlayBaseContentSet";

        /// <summary>上書きの候補が重なる base の revision（上書きの root の記録）。基準が revision を固定した時だけ比べる。</summary>
        public const string OverlayBaseRevision = ReservedPrefix + "overlayBaseRevision";

        /// <summary>上書きの候補が重なる base の target（上書きの root の記録）。互換の基準の target と比べる。</summary>
        public const string OverlayBaseTarget = ReservedPrefix + "overlayBaseTarget";

        /// <summary>上書きの候補が重なる base の transport manifest の SHA-256（上書きの root の記録）。規則は有無だけを見る。</summary>
        public const string OverlayBaseManifestSha256 = ReservedPrefix + "overlayBaseManifestSha256";

        /// <summary>
        /// 単位に分けた revision の候補の索引の SHA-256（候補の単位を含む revision の索引）。由来を読むための事実で、規則は判定に使わない。
        /// </summary>
        public const string UnitRevisionIndexSha256 = ReservedPrefix + "unitRevisionIndexSha256";
    }
}
