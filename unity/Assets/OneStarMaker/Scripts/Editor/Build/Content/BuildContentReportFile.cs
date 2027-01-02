#nullable enable

using System;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Editor.Build.Content
{
    // JsonUtility 用の保存形。Unity の内部 BuildReport 型を外部 protocol にしない。
    // preflight と outcome は同じ形を使うが、前者は入力判断、後者は build 結果を記録する。
    // requirements と buildMode は後方互換の追加項目。既存の読み手（判定 script、Artifacts の collect、Player build の検証）は未知の項目を無視する。
    // buildMode は outcome だけに書く（preflight では空）。欄の無い旧 outcome は publish できない。
    [Serializable] internal sealed class ContentReportFile
    {
        public string identity = "";
        public string target = "";
        public string contentSet = "";
        public string[] selected = Array.Empty<string>();
        public string[] excluded = Array.Empty<string>();
        public string[] roots = Array.Empty<string>();
        public string[] closure = Array.Empty<string>();
        public string[] issues = Array.Empty<string>();
        public string summary = "";
        public string contentPath = "";
        public string manifestPointer = "";
        public string metadataPath = "";
        public ContentReportRequirement[] requirements = Array.Empty<ContentReportRequirement>();
        public string buildMode = "";
        // 上書きの欄（後方互換の追加項目）。overlay は上書きの印で、preflight と outcome の両方に書く（publisher は outcome を読む）。
        // 印は「base の識別が空でない」から推測させず、明示の真偽で持つ。詳細（base の識別、編集、root ごとの理由、
        // 当たらなかった編集、共有 asset）は preflight だけに書く。上書きでない build では印が false、詳細は空のまま。
        public bool overlay;
        public ContentReportOverlayBase overlayBase = new ContentReportOverlayBase();
        public string[] overlayEdits = Array.Empty<string>();
        public ContentReportOverlayRoot[] overlayRoots = Array.Empty<ContentReportOverlayRoot>();
        public ContentReportOverlayUnmatched[] overlayUnmatched = Array.Empty<ContentReportOverlayUnmatched>();
        public string[] overlaySharedAssets = Array.Empty<string>();
        // publish の索引の記録（後方互換の追加項目。outcome だけに書き、preflight では 0 と空）。indexRecord は記録の印で、
        // 1 なら indexEntries が記録の全体（0 件もありうる）、0 なら記録なし。入れ子の object にしないのは、JsonUtility が
        // 入れ子の欄を省けず、欄の無い旧 outcome と「記録あり・0 件」を区別できなくなるため（欄が無ければ 0 と読まれる）。
        public int indexRecord;
        public ContentTransportIndexEntry[] indexEntries = Array.Empty<ContentTransportIndexEntry>();
        // root ごとの閉包と、build の前に取った閉包の file と .meta の SHA-256（後方互換の追加項目。preflight だけに書く）。
        // publisher が閉包の記録と sourceFiles をここから書く（publish の時点の disk を読まない）。sourceHashRecord は記録の印で、
        // 1 なら sourceHashes が閉包の全ての file と .meta の記録（present が false は hash の時点で無かった file）、0 は記録の無い旧 preflight。
        public ContentReportRootClosure[] rootClosures = Array.Empty<ContentReportRootClosure>();
        public int sourceHashRecord;
        public ContentReportSourceHash[] sourceHashes = Array.Empty<ContentReportSourceHash>();
        // 計画から作った上書きの欄（後方互換の追加項目）。作り直せない root と他の供給元は preflight だけ、鍵は preflight と outcome に書く。
        // 再利用が返す前回の結果の preflight は、その build を作った時の計画の記録で、今回の分類の正本は今回の計画である。
        public ContentReportOverlayUnbuildable[] overlayUnbuildable = Array.Empty<ContentReportOverlayUnbuildable>();
        public ContentReportOverlaySupplied[] overlaySupplied = Array.Empty<ContentReportOverlaySupplied>();
        public string overlayKey = "";
        // 検査つきの計画で認めた違い（後方互換の追加項目。preflight だけに書く）。
        public ContentReportAcceptedDifference[] overlayAcceptedDifferences = Array.Empty<ContentReportAcceptedDifference>();
        // build の時の環境の記録（後方互換の追加項目。outcome だけに書く）。publisher が manifest に写す。version 0 は記録なしで、
        // 取ろうとして記録できなかった build は environmentUnavailable に理由を持つ（取らない build では空）。
        // unityVersion は build した Editor の版で、publish の時の版と違えば publisher は環境の記録を写さない。
        public ContentBuildEnvironment environment = new ContentBuildEnvironment();
        public string environmentUnavailable = "";
        public string unityVersion = "";
    }

    // build に渡した root 1 つと、その閉包（`guid|path`）。kind と表現は directory の root に書いた entry と同じ値。
    [Serializable] internal sealed class ContentReportRootClosure
    {
        public string stableKey = "";
        public string logicalKey = "";
        public string kind = "";
        public string representation = "";
        public string guid = "";
        public string[] closure = Array.Empty<string>();
    }

    // 閉包の file か .meta の、build の前の SHA-256。present が false なら hash の時点で file が無かった（sha256 は空）。
    [Serializable] internal sealed class ContentReportSourceHash
    {
        public string path = "";
        public bool present;
        public string sha256 = "";
    }

    // 認めて続けた、共有版と手元の違い（ContentOverlayDifference。種類は enum の名前、片側に無い値は空）。
    [Serializable] internal sealed class ContentReportAcceptedDifference
    {
        public string kind = "";
        public string target = "";
        public string sharedValue = "";
        public string localValue = "";
    }

    // 作り直せない root と理由（ContentOverlayUnbuildableReason の名前）、当たった編集、手元に無い file。
    [Serializable] internal sealed class ContentReportOverlayUnbuildable
    {
        public string logicalKey = "";
        public string kind = "";
        public string representation = "";
        public string rootGuid = "";
        public string reason = "";
        public string[] edits = Array.Empty<string>();
        public string[] missingFiles = Array.Empty<string>();
    }

    // 他の供給元が届ける root と、当たった編集。
    [Serializable] internal sealed class ContentReportOverlaySupplied
    {
        public string logicalKey = "";
        public string representation = "";
        public string rootGuid = "";
        public string[] edits = Array.Empty<string>();
    }

    // 上書きを重ねる base の識別（登録契約 C6 の材料）。宣言の無い base では declarationName が空。
    [Serializable] internal sealed class ContentReportOverlayBase
    {
        public string contentSet = "";
        public string revision = "";
        public string target = "";
        public string manifestDigest = "";
        public string declarationName = "";
    }

    // 上書きに入れた root と、入れた理由になった編集。
    [Serializable] internal sealed class ContentReportOverlayRoot
    {
        public string stableKey = "";
        public string logicalKey = "";
        public string[] edits = Array.Empty<string>();
    }

    // 上書きに入らなかった編集と理由 code（ContentOverlayUnmatchedReason の名前）。
    [Serializable] internal sealed class ContentReportOverlayUnmatched
    {
        public string path = "";
        public string reason = "";
    }

    // 「なぜ入っているか」: (logical key, 表現) と root からの到達経路。logicalKey、次に representation の ordinal で並ぶ。
    [Serializable] internal sealed class ContentReportRequirement
    {
        public string logicalKey = "";
        public string representation = "";
        public string[] path = Array.Empty<string>();
    }
}
