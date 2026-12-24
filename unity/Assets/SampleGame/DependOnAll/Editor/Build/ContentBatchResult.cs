#nullable enable

using System;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// 宣言名だけで Full build と publish を行う batch の結果 file（<c>last-result.json</c>）の形と終了コード。書き手はゲームの batch 入口、
    /// 読み手は From published directory の受領で、両者がこの型を共有する。欄の名前・意味と終了コードの値を変えない
    /// （別の PC や CI が書いた file を読む）。成否の正は process の終了コードで、file は終了コード 0 の時だけ今回の結果として読む。
    /// </summary>
    internal static class ContentBatchResult
    {
        public const int ExitSuccess = 0;
        public const int ExitUnexpected = 1;
        public const int ExitInvalidArguments = 2;
        public const int ExitSelectionFailed = 3;
        public const int ExitBuildFailed = 4;
        public const int ExitPublishFailed = 5;
        /// <summary>publish と結果 file は残っているが、取得元の head を今回の publish に向けられなかった。</summary>
        public const int ExitOriginHeadFailed = 6;

        internal const string ResultFileName = "last-result.json";

        /// <summary>成功（と head の失敗）の結果。</summary>
        [Serializable]
        internal class Success
        {
            public string identity = "";
            public string publishPath = "";
            public string manifestSha256 = "";
            public string declaration = "";
            public string buildMode = "";
            public int exitCode;
            // head の書き込みが失敗した時の理由（終了コード 6）。成功の時は空。
            public string originHeadFailure = "";
        }

        /// <summary>失敗の結果（exitCode と理由だけ）。</summary>
        [Serializable]
        internal class Failure
        {
            public int exitCode;
            public string reason = "";
        }
    }
}
