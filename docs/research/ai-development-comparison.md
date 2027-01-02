# AI が開発を引き継ぐための記録と独立検証

研究記録（Research・Assessment）。2027-01-02 に [OSM の develop `4ed5c4f9`](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/4ed5c4f900141b25dee0ea1d63a227e8afb6fa0a) を対象に調べた。[研究索引](README.md)

**問い。** 前の担当の会話を持たない AI が、ゲーム基盤の変更を引き継ぐとき、公開リポジトリから何を確かめられるか。OSM の開発で問題になった三つの場面を、実際の変更記録が残る公開事例と照合した。

| 次の担当が知りたいこと | 比較先で手掛かりになったもの | OSM でたどれた範囲 |
| --- | --- | --- |
| どの実装を、何と比べて合格にしたか | Omniweft の実測値・期待値と対象 commit | PR から検査の対象と結果を読める。非公開の原本を照合できる人は限られる |
| なぜその案を採らなかったか | Trace2D のマージ時の commit に残る不採用理由 | 研究記録から反例、判断の撤回、後続の修正をたどれる |
| 実装担当の結論に引きずられずに検証したか | NeverEndingQuest の実装者以外による差し戻し | 監査の入力に判定結果が混じった例と、別の担当が補った経緯を読める |

## Unity をバックエンドとして使う OSM での検証範囲

OSM が Scene の寿命を決め、Unity が Scene の実体を読み込む。比較の対象は、エンジンやゲームの開発者が自分たちの基盤を変更し、その判断と検証結果を次の担当に渡す手順に絞った。

たとえば、ロード中に親を撤去したとき、子をいつ閉じるかは [SceneKernel](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4ed5c4f900141b25dee0ea1d63a227e8afb6fa0a/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/SceneKernel.cs) が決める。[SceneKernelHost](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4ed5c4f900141b25dee0ea1d63a227e8afb6fa0a/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/KernelHost/SceneKernelHost.cs) は決まった処理を実行側へ渡し、結果を中核へ返す。中核の規則は [Unity を起動せずに .NET 8 で検査](../../tools/SceneKernelOfflineTests/README.md)できる。Unity 側の配線も同じ結果を返すかは別の問いで、[OSM #367](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/367) は中核単体と製品の `SceneDirector` を同じ台本 401 本で照合したと報告している。

一方、[SceneBase](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4ed5c4f900141b25dee0ea1d63a227e8afb6fa0a/unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneBase.cs#L389-L403) の派生クラスには `FindRootComponent<T>()` と `RootObjects` を通じて Unity の `Component` と `GameObject` が見える。寿命の判断を分離できたことから、Unity をそのまま交換できるとは言えない。

## 1. 検証の原本を誰が読めるか

**観測。** C++ 製の Omniweft は[開発手順](https://github.com/xsparc/omniweft/blob/a84b61437ba4d3304d82f68e3d611bcacf6850d3/docs/AUTONOMOUS_DEVELOPMENT.md)で、差分と証拠の独立レビューを求める。GLB 読み込みを加えた [PR #24](https://github.com/xsparc/omniweft/pull/24)（作業番号 PR-017）では、[引継ぎ記録](https://github.com/xsparc/omniweft/blob/a84b61437ba4d3304d82f68e3d611bcacf6850d3/docs/execution/PR-017-HANDOFF.md)がローカル検証の版、レビュー後の版、マージ後の版を分けている。

今回、[公開された検証記録](https://github.com/xsparc/omniweft/blob/a84b61437ba4d3304d82f68e3d611bcacf6850d3/docs/evidence/PR-017/README.md)から `windows-6566b4f.zip` を取得した。容量（28,974 バイト）と SHA-256 が記載と一致した。中の JSON ファイルは 4 件。`manifest.json` が指す対象は `6566b4f5` で、`actual.json` と `expected.json` の `file_sha256` が一致し、`assertions.json` は `passed`、4,090 件だった。[マージ後の版](https://github.com/xsparc/omniweft/commit/c9a50e6e6826d6448e09d1e7f6c1bebdf3af9fcc)の実行結果は、引継ぎ記録の別の項目にある。今回、ネイティブテストの再実行や期待値の正しさの再検証はしていない。

**OSM での評価。** [Artifact Storage](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4ed5c4f900141b25dee0ea1d63a227e8afb6fa0a/tools/Artifacts/README.md) は開発用の Build・Content とレビュー用の Evidence を分けて管理する。Evidence は手元で固定し、参照とハッシュを変えずに R2 に送れる。[OSM #411](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/411) には別の担当が取得して全ファイルを照合した記録がある。一方、[OSM #370](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/370) で 2 台目が取得できたのは、その PC 自身が保存した Evidence だった。取得には保存元の台帳が要る。

この差は、検証記録を読む際に効く。#411 が示すのは同じ環境で担当を替えても証拠を照合できたことだ。別の PC での取得や、外部の読者による原本の照合まで確認したことにはならない。

## 2. 退けた案をもう一度検討する前に何が分かるか

**観測。** C++ 製 2D エンジン Trace2D は、[前の会話に頼らず作業を再開する](https://github.com/khsfashi/Trace2D/blob/2477aabffaa6bf05b59c36823fc09fbb01f98471/AGENTS.md)ため、[マージ時の commit に判断理由を残す](https://github.com/khsfashi/Trace2D/blob/2477aabffaa6bf05b59c36823fc09fbb01f98471/docs/COMMIT_KNOWLEDGE.md)。[変更 #412](https://github.com/khsfashi/Trace2D/commit/9ef6b531b174216831e7580c4abcc71d8452f7ef) は、依存先の探索で失敗する前に既存の索引を案内する。索引をもう一層足す案と特定のベンチマークだけに効く近道を退けた理由、次の試行でも索引が使われなかったときに見直す範囲が、変更そのものに付いている。

**OSM での評価。** [Scene の寿命研究](scene-lifetime.md)には、[OSM #309](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/309) の試作で 168 組すべてが終了しても、別の要求に例外が届かず、当初の成立判定を撤回した経緯が残る。Trace2D では差分を見つけた時点で、不採用理由まで読める。複数の PR をまたいで「停止を解消しても何を壊したか」を探すときは、OSM の主題別の記録が役立つ。

## 3. レビューの独立性を何から判断できるか

**観測。** ゲーム作品 NeverEndingQuest の [Issue #193](https://github.com/MoonlightByte/NeverEndingQuest/issues/193)（調査時 v3.5、NEQ-REVIEW-01・15）は、計画を並行して読む担当に他の担当の草稿と著者の推論を渡さず、実装後にも非著者が監査する手順を定める。[PR #1618](https://github.com/MoonlightByte/NeverEndingQuest/pull/1618) には再接続時に履歴の順が崩れる問題について、計画を盲検でレビューした記録と、実装後の監査の記録がある。[リリース 1.2.77 の PR #2655](https://github.com/MoonlightByte/NeverEndingQuest/pull/2655) では、未発見の近道へプレイヤーを誘導しうる案内を別担当が保留にし、修正後に保留を解いたと報告している。

**OSM での評価。** [OSM の証拠監査の手順](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4ed5c4f900141b25dee0ea1d63a227e8afb6fa0a/.agents/skills/osm-workflow/references/review-evidence.md#L22-L36)では、監査担当に渡す実装差分と生の証拠を、先の担当の所見から分ける。[OSM #422](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/422) は、最初の証拠監査の開始時に判定の結論が伝わっていたため、固定した入力だけを渡した別のセッションで補った。新しいセッションでも先の結論が伝わりうる。独立性を評価するには、担当の分離に加えて、どの情報を渡したかの記録が有用だった。

この調査で確認できたのは、公開された手順と各 PR の報告までである。各担当の会話や非公開の監査入力は確認していない。

## 結論と採否

検証原本の固定、不採用理由の引継ぎ、先の所見を伏せたレビューには、それぞれ公開の実例があった。OSM の例では、**何を検証したか、なぜ判断を変えたか、誰がどの入力を読んだか**を別々に追うと、同じ「確認済み」でも次の担当が再確認できる範囲の違いが分かる。

類似する実例を探して選んだ 3 件から、同じ組合せの普及率や OSM の希少性、開発費用に対する効果は判断できない。外部の記録方式を OSM に取り込むかは未判断。この調査による製品仕様・開発手順の変更はない。
