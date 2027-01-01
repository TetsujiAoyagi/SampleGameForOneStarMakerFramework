#nullable enable

using System;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Editor.Play
{
    /// <summary>取得の操作の 1 回の結果（窓と eval が読む）。<see cref="ContentAcquireLauncher.LastResultJson"/> はこれの JSON。</summary>
    [Serializable]
    internal sealed class ContentAcquireOutcome
    {
        public int operation;
        /// <summary>操作の id（GUID）。番号は domain reload で 1 から振り直されるので、待ち手はこの id で結果を結ぶ。始まらなかった操作は空。</summary>
        public string operationId = "";
        /// <summary>操作を始めたきっかけ（<see cref="ContentAcquireTriggers"/> の名前）。</summary>
        public string trigger = "";
        /// <summary>操作の合流の key（<see cref="ContentAcquireKey"/> の 7 つの値）。終わった後に今の設定と合流になるかを比べ直すために残す。</summary>
        public string keyRunPurpose = "";
        public string keyCacheRoot = "";
        public long keyDiskBudgetBytes;
        public string keyOriginRoot = "";
        public string keyLanBaseUrl = "";
        /// <summary>操作が読んだ pin の revision と digest（pin なしは空）。無いと、pin を変えていなくても終わった後の比べ直しが偽になる。</summary>
        public string keyPinRevision = "";
        public string keyPinManifestSha256 = "";
        /// <summary>
        /// <see cref="ContentAcquisitionState"/> の名前か、始まらなかった時の <c>Rejected</c>、予期しない例外と設定の読みの失敗の <c>Failed</c>
        /// （設定の読みの失敗は pin の file が読めないことを含み、<see cref="reason"/> にその file の path と理由が載る）。
        /// </summary>
        public string state = "";
        public string reason = "";
        public string refusalCode = "";
        public string nextAction = "";

        internal void SetRefusal(PlayRefusal refusal)
        {
            reason = refusal.Reason;
            refusalCode = refusal.Code.ToString();
            nextAction = refusal.NextAction;
        }
        public string cacheRoot = "";
        public string contentSet = "";
        /// <summary>この取得を始めた時の利用目的。<see cref="contentSet"/>（取得した共有ビルド）と違えば、別名の共有ビルドを取った。</summary>
        public string runPurpose = "";
        public string target = "";
        public string revision = "";
        public string manifestSha256 = "";
        public string targetOrigin = "";
        public string bytesOrigin = "";
        /// <summary><c>Pinned</c> か <c>Declared</c>（対象が決まらなければ空）。</summary>
        public string digestAuthority = "";
        /// <summary>取得した revision の形。<c>"units"</c> なら単位の段の結果で、<see cref="manifestSha256"/> は索引の digest、<see cref="units"/> は組。</summary>
        public string form = "";
        public string[] units = Array.Empty<string>();
        public Attempt[] attempts = Array.Empty<Attempt>();
        public string[] removedInstalls = Array.Empty<string>();
        public string[] diagnostics = Array.Empty<string>();
        public bool selectionSaved;
        /// <summary>
        /// 今の cache・pin・選んだ base の記録で選んだ、Play の候補の revision。無ければ空。供給が別名の時は候補までを示し、base に使えるかは
        /// Play の時に決まる。別名の供給の候補が単位に分けた revision なら、Play が base に使わないので空。
        /// </summary>
        public string playRevision = "";
        public string playReason = "";
        public string playRefusalCode = "";
        public string playNextAction = "";
        public string[] warnings = Array.Empty<string>();
        public string startedUtc = "";
        public string finishedUtc = "";
        /// <summary>
        /// 中断の理由（機械が読む）。<see cref="ContentAcquireInterruptions.CodeUnload"/> は script の reload の直前の取消で終わった操作
        /// （止まるのを待つ上限を超えた時を含む）。他は空（利用者の取消の <c>Canceled</c> も空）。依頼の処理と実機の照合はこの欄で分け、
        /// <see cref="reason"/> の文では分けない。
        /// </summary>
        public string interruption = "";

        [Serializable]
        internal sealed class Attempt
        {
            public string stage = "";
            public string origin = "";
            public string outcome = "";
            public string reason = "";
            public bool readManifest;
        }
    }

    /// <summary><see cref="ContentAcquireOutcome.interruption"/> の値。</summary>
    internal static class ContentAcquireInterruptions
    {
        /// <summary>script の reload の直前に launcher が取り消した（code unload）。</summary>
        internal const string CodeUnload = "CodeUnload";
    }

    /// <summary>取得の操作を始める者の名前（結果の <c>trigger</c> 欄に残す）。</summary>
    internal static class ContentAcquireTriggers
    {
        /// <summary>窓のボタンと eval の public の <see cref="ContentAcquireLauncher.Start()"/>。</summary>
        internal const string Manual = "Manual";
        /// <summary>Play の入口（検証済みの base が無い Play を待たせて取る）。</summary>
        internal const string PlayEntry = "PlayEntry";
        /// <summary>取得の依頼の file（checkout の hook か公開入口の script）。</summary>
        internal const string Request = "Request";
        /// <summary>batch の入口（<see cref="ContentAcquireBatch"/>）。</summary>
        internal const string Batch = "Batch";
    }

    /// <summary>
    /// きっかけが使う開始の結果の種類。呼び手（Play の入口、依頼の処理）はこの種類だけで分け、理由の文字列で分けない。
    /// </summary>
    internal enum ContentAcquireStartKind
    {
        /// <summary>新しい操作を始めた。</summary>
        Started,
        /// <summary>同じ取得の入力で走っている操作に合流した。</summary>
        Joined,
        /// <summary>今は始められないが、Editor が idle に戻るか走っている操作が終われば始められる。</summary>
        Deferred,
        /// <summary>同じ入力では何度呼んでも始まらない（設定の読みの失敗）。</summary>
        Refused,
    }

    /// <summary>
    /// <see cref="ContentAcquireLauncher.Start(ContentAcquirePorts, string)"/> の結果。<see cref="ContentAcquireStartKind.Started"/> と
    /// <see cref="ContentAcquireStartKind.Joined"/> だけが操作（番号と id）を持つ。<see cref="ContentAcquireStartKind.Deferred"/> は、合流の
    /// key が違う操作が走っている時だけ待つべきその操作の id を持ち、Editor が忙しい時は空。
    /// </summary>
    internal sealed class ContentAcquireStart
    {
        internal ContentAcquireStart(ContentAcquireStartKind kind, int operation, string operationId, string waitFor, string reason,
            string trigger = "")
        {
            Kind = kind;
            Trigger = trigger;
            Operation = operation;
            OperationId = operationId;
            WaitFor = waitFor;
            Reason = reason;
        }

        internal ContentAcquireStart(ContentAcquireStartKind kind, string waitFor, PlayRefusal refusal)
            : this(kind, 0, "", waitFor, refusal.Reason) => Refusal = refusal;

        internal PlayRefusal? Refusal { get; }
        internal ContentAcquireStartKind Kind { get; }
        /// <summary>始めた・合流した操作の番号（他は 0）。</summary>
        internal int Operation { get; }
        /// <summary>始めた・合流した操作の id（他は空）。</summary>
        internal string OperationId { get; }
        /// <summary>始めた・合流した操作のきっかけ（合流した時は走っている操作を始めたきっかけ。他は空）。待ち手の record が待ちの間から示す。</summary>
        internal string Trigger { get; }
        /// <summary><see cref="ContentAcquireStartKind.Deferred"/> で、合流の key が違って走っている操作の id（Editor が忙しい時と他の種類は空）。</summary>
        internal string WaitFor { get; }
        /// <summary>始まらなかった理由（<see cref="ContentAcquireStartKind.Deferred"/>・<see cref="ContentAcquireStartKind.Refused"/>）。診断だけに使う。</summary>
        internal string Reason { get; }
    }

    /// <summary>進捗の最新の値（<see cref="ContentAcquireLauncher.ProgressJson"/> はこれの JSON）。新しい操作の始めに番号を変え、bytes を 0 に戻す。</summary>
    [Serializable]
    internal sealed class ContentAcquireProgressView
    {
        public int operation;
        public string originId = "";
        public long deliveredBytes;
        public long totalBytes;
        /// <summary>単位の段だけ: 今の単位と、その組の中の番号・数、単位の delivered / total（上の 2 つは組の値）。</summary>
        public string unit = "";
        public int unitPosition;
        public int unitCount;
        public long unitDeliveredBytes;
        public long unitTotalBytes;
    }
}
