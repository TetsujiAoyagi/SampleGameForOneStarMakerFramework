#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using OneStarMaker.Build.Selection;
using OneStarMaker.Editor.Build.Materialization;
using OneStarMaker.Runtime.SceneSystem;
using UnityEditor;

namespace OneStarMaker.Editor.Play
{
    /// <summary>
    /// この Play の base にする共有ビルド（供給）の宣言を、利用目的・経路・登録の <see cref="PlayEntryHost.SharedBuilds"/>・pin から 1 つ決める。
    /// 状態を持たない。決めるのは押下・取得の開始・Editor の起動後の回収だけで、画面の表示は決めずに記録の値を出す。
    /// <para>
    /// 上から最初に当たったものにする: (1) 利用目的と同名の pin があれば同名、(2) 同名が一覧にあれば同名、(3) 一覧の順で、利用目的の候補を
    /// 全て含む最初の宣言、(4) 同名。含むかは両方の宣言を同じ手元の graph で解き、選ばれた候補の stable key の包含で見る（logical key だけで
    /// 比べると、表現の違う共有ビルドを選ぶ）。ここは選ぶだけで、選んだ共有ビルドを base に使えるかは上書きの計画の結果が決める。
    /// 使えなくても次の候補へ移らない。
    /// </para>
    /// </summary>
    internal static class SharedBuildChoice
    {
        internal sealed class Result
        {
            internal Result(string supply, IReadOnlyList<string>? notes = null) { Supply = supply; Notes = notes ?? Array.Empty<string>(); }
            /// <summary>供給の宣言の名前。</summary>
            internal string Supply { get; }
            /// <summary>飛ばした共有ビルドと、選べなかった理由（無ければ空）。</summary>
            internal IReadOnlyList<string> Notes { get; }
        }

        /// <summary>
        /// 供給を決める。経路が Built + local edits でない、一覧が空、同名が一覧にある、同名の pin がある、host が起動資源か tag の方針を持たない時は、
        /// graph を読まずに同名を返す。それ以外は手元の graph を 1 回読む。
        /// <para>
        /// 同名の pin を読めない時は「同名の pin がある」とは数えない。file 全体が読めない時（壊れた JSON など）は、供給の pin を読む時にも
        /// 同じ理由で止まる。版 2 の file（<c>unresolved</c>）は宣言ごとに読む（<see cref="ContentPinFile"/>）ので、同名の entry が無くても、
        /// 選んだ供給の entry が在ればその pin で続き、無ければ供給の pin を読む時に <c>unresolved</c> の理由で止まる。
        /// どちらでも、利用者が置いた同名の pin を黙って外すことにはならない。
        /// </para>
        /// </summary>
        /// <param name="readGraph">手元の graph の読み（null は登録の SceneResourceMap）。</param>
        internal static Result Choose(PlayEntryHost host, string runPurpose, PlayEntryRoute route, string pinPath,
            Func<PlayEntryHost, BuildMaterializationResult>? readGraph = null)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var purpose = host.Find(runPurpose);
            var sameName = new Result(purpose.Name);
            if (route != PlayEntryRoute.BuiltWithLocalEdits || host.SharedBuilds.Count == 0
                || host.SharedBuilds.Contains(purpose.Name, StringComparer.Ordinal)
                || host.Bootstrap == null || host.NodeTags == null
                || ContentPinFile.Read(pinPath, purpose.Name, VerifyPlayLauncher.Target).Pin != null)
                return sameName;

            var materialized = (readGraph ?? ReadGraph)(host);
            if (materialized.Snapshot is not { } graph)
                return new Result(purpose.Name, new[] { "No shared build was considered for '" + purpose.Name + "': the local graph cannot be read (" +
                    string.Join("; ", materialized.Issues.Select(x => x.Code + ":" + x.SubjectKey)) + ")." });
            var required = Select(purpose, graph, host.NodeTags, out var unresolved);
            if (required == null)
                return new Result(purpose.Name, new[] { "No shared build was considered for '" + purpose.Name + "': it does not resolve here (" + unresolved + ")." });

            var notes = new List<string>();
            foreach (var name in host.SharedBuilds)
            {
                var offered = Select(host.Find(name), graph, host.NodeTags, out var problem);
                if (offered == null) notes.Add("The shared build '" + name + "' was skipped: it does not resolve here (" + problem + ").");
                else if (required.IsSubsetOf(offered)) return new Result(name, notes);
            }
            return new Result(purpose.Name, notes);
        }

        private static HashSet<string>? Select(BuildPurposeDeclaration declaration, BuildMaterializationSnapshot graph, IBuildNodeTagProvider nodeTags,
            out string problem)
        {
            var selection = new BuildPurposeResolver().Resolve(declaration, graph.Graph, graph.Candidates, graph.TagProviders, nodeTags).Selection;
            problem = selection.Plan != null ? string.Empty : string.Join("; ", selection.Issues.Select(x => x.Code + ":" + x.SubjectKey));
            return selection.Plan == null ? null : new HashSet<string>(selection.Plan.SelectedContent.Select(x => x.StableKey), StringComparer.Ordinal);
        }

        // 上書きの準備と同じく、手元に無い source を欠けとして残す読み方をする（部分 checkout でも範囲は決まる）。
        private static BuildMaterializationResult ReadGraph(PlayEntryHost host) =>
            new SceneResourceContentMaterializer().MaterializeAllowingAbsentSources(AssetDatabase.LoadAssetAtPath<SceneResourceMap>(host.SceneResourceMapPath));
    }
}
