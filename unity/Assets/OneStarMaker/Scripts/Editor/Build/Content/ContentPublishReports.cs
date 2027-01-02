#nullable enable

using System;
using System.IO;
using System.Linq;
using OneStarMaker.Runtime.BuildContent.Distribution;
using UnityEngine;

namespace OneStarMaker.Editor.Build.Content
{
    /// <summary>
    /// 公開の前に build の 2 本の報告（preflight と outcome）を読み、<see cref="ContentPublishPolicy"/> の条件に当てる。
    /// 公開の 2 つの入口が使う。報告の読み方を変える時はここを直す。
    /// </summary>
    internal static class ContentPublishReports
    {
        /// <summary>
        /// 公開してよい build の報告を返し、拒む時は例外を投げる。file を作らないので、呼び手は公開先と staging を作る前に呼ぶ。
        /// </summary>
        /// <remarks>
        /// <see cref="ContentUnitRelease"/> が build の前に request を検査していても省かない。公開の入口は release を通らずに呼ばれ、
        /// result の欄ではなく報告の file を正とするためである。preflight を確かめてから outcome を読む（理由が重なった時の文がこの順で決まる）。
        /// </remarks>
        internal static (PreflightRecord Preflight, OutcomeRecord Outcome) ReadPublishable(BuildContentResult result)
        {
            var preflight = JsonUtility.FromJson<PreflightRecord>(File.ReadAllText(result.PreflightPath))
                ?? throw new InvalidOperationException("Preflight report is invalid.");
            Require(ContentPublishPolicy.RejectPreflight(result.Identity, preflight.identity, preflight.target));

            if (!File.Exists(result.OutcomePath))
                throw new InvalidOperationException("Outcome report is missing; only a Full build can be published.");
            var outcome = JsonUtility.FromJson<OutcomeRecord>(File.ReadAllText(result.OutcomePath))
                ?? throw new InvalidOperationException("Outcome report is invalid.");
            // excluded の行は `stableKey|reason|dimension|value` だが key に `|` が入りうるので、位置で理由を選ばず、分けた全ての要素を渡す
            // （誤って一致するのは拒む側だけ）。
            Require(ContentPublishPolicy.RejectOutcome(result.Identity, outcome.identity, outcome.buildMode, outcome.overlay,
                preflight.excluded.SelectMany(x => x.Split('|'))));
            return (preflight, outcome);
        }

        private static void Require(string? rejection)
        {
            if (rejection != null) throw new InvalidOperationException(rejection);
        }

        [Serializable]
        internal sealed class OutcomeRecord
        {
            public string identity = "";
            public string buildMode = "";
            public bool overlay;
            public int indexRecord;
            public ContentTransportIndexEntry[] indexEntries = Array.Empty<ContentTransportIndexEntry>();
            public ContentBuildEnvironment environment = new ContentBuildEnvironment();
            public string environmentUnavailable = "";
            public string unityVersion = "";
        }

        [Serializable]
        internal sealed class PreflightRecord
        {
            public string identity = "";
            public string target = "";
            public string contentSet = "";
            public string[] excluded = Array.Empty<string>();
            public string[] closure = Array.Empty<string>();
            public ContentReportRootClosure[] rootClosures = Array.Empty<ContentReportRootClosure>();
            public int sourceHashRecord;
            public ContentReportSourceHash[] sourceHashes = Array.Empty<ContentReportSourceHash>();
        }
    }
}
