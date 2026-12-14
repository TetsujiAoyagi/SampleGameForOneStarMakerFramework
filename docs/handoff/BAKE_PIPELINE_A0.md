# 制作データから実行用データを作る工程をどこで管理するか

> **A0 調査・設計提案の第3稿。未採用。** 2026-12-15（日本時間）。実装の開始、公開 API、保存形式、Build の gate、A1・A3 への着手、既存 program の改訂と優先順位の変更を指示しない。案 C の採否と、共通化の要否の結論は出さない。例の識別子とコマンドは、現行と明記したもの以外は説明用。

- type は research。owner は root。branch は `claude/bake-a0-r3`、base は develop `b1c0c94d`（S1 の PR #295 の取込み後）。implementation head は未固定。
- 期限は、§9 の owner の判断を受けて次の A0 改稿か A1 を始めた時点、または 2027-03-31。harvest 先はその計画。公開面へ移した物は Architecture §24 §9.1 の 1 行（代表 Bake の Active Scene と出力の置き場。PR #295）だけで、他は現行文書に移していない。
- 第3稿は、調査スパイク S2（Git、PR #288）と S1（代表 Lighting の Bake、PR #295。§7 の追試を含む）の結果を取り込み、Bake Pipeline が開発すべきことと開発せずに済むことを分け直した。2 つの記録と調査の道具は本稿の取込みで削除した（§2.1 の末尾）。
- 第2稿（`b1c0c94d` の同じ path）からの主な変更: 仮想の制作例（駅・衣装）と、案 C の疑似コード（第2稿 §7 の C-2〜C-6）、記録・状態・照合の設計（第2稿 §8〜§10）、最小実証の案（第2稿 §13.2）を本文から外した。S1・S2 で撤回・縮小した仮説の扱いは §2.4 にまとめた。外した文章は git の履歴に残る。
- 用語: **観測** は S1・S2 の記録や commit で確かめた範囲、**推定** はそこからの推論、**未確認** はまだ観測していないこと。

## 第1章　要点

**問いは第2稿から変えていない。** 新しい Bake 工程を足すたびに、担当者が対象の一覧・変更の検出・採用の記録・受取の手順・Build 前の確認を作り直す費用を減らせるか。生成しない担当者が版を選ぶだけで、目的に合う物を入手できるか。

**S1・S2 で分かったこと（観測の範囲は §2.1）。**

- 入力と出力の版の比較、採用した版の特定、部分 checkout での版の照合、出力の欠落・差替えの検出は、Git の tree だけで答えられた。Unity も独自の記録も要らなかった（S2）。
- 代表 Lighting の出力の配置・命名・GUID の維持・古い組の削除、Scene ↔ LightingData の参照、Renderer → lightmap の割当は Unity が担った。条件は Bake 時の Active Scene を同じにすることだった（S1）。
- 同じ入力・同じ環境でも、LightingData と color の lightmap の bytes は毎回変わった。**出力の hash では鮮度を判定できない**（S1）。
- Bake 側に残ったのは、入力と出力の宣言とその保守、Active Scene の様な隠れた入力の固定と確認、環境の差の扱い、出力の組を単位にした交換、生成の実行・検査・採用である（第4章）。代表 Lighting では、どれも手順と 1 行の検査で足り、共通基盤の需要の証拠にはならなかった（S1 §6.4 の判断）。

**開発しないこと（第3章）。** 出力の配置と GUID の維持、版の比較、部分作業環境での照合、参照の列挙、Content の配信・取得・照合は、Unity・Git・既存の OSM が担う。Bake Pipeline はこれらを再実装しない。

**残る責務の共通化（第5章）。** ゲーム固有の工程を定義・実行・検査することと、成果物の単位や依存を扱うことについて、利用側の作業フロー（新しい工程を足すゲームエンジニア、成果物を受け取る担当）から需要を評価し直した。代表 Lighting 1 工程の観測では、共通化が要る・要らないを確定できない。**案 C を採る根拠は今は足りない。** 実在する Bake 工程は代表 Lighting の 1 つだけで、比較に要る 2 つ目の実在の工程が無いからである。案 C を否定する根拠も同じ理由で無い。

**owner に返す事項は 2 つ（第9章）。** 次に実証する 2 つ目の実在の工程を何にするか（または実需が出るまで実証しないか）。利用者を今の SampleGame とするか、将来の OSM の利用ゲームとするか。

## 第2章　S1・S2 で観測したこと

### 2.1 観測の範囲

| 項目 | S2（Git） | S1（代表 Lighting の Bake） |
|---|---|---|
| 対象 | 代表 Lighting の 38 path（7 Scene、設定 1、共有材質 1、出力 10 と各 `.meta`）と、粒度の違う 6 つの宣言 | 同じ 7 Scene と出力 |
| 履歴・回数 | 2026-09-12 以降の non-merge commit 2,327 件、first-parent 211 版（採用 commit `1241c8e7` の子孫 187 版） | Bake 3 回。Active Scene が `Spring_Cell_4_2` で 2 回、`Spring_Lighting` で 1 回（S1 §7 の追試） |
| 環境 | Linux（git 2.43.0）と Windows（Git for Windows 2.56.1）。LFS の実体は取らず pointer だけを読んだ | 1 台（Windows 11、Ryzen 7 3700X、RTX 2070 SUPER、Direct3D 11）。Unity 6000.6.9f1、URP 17.6.0、ProgressiveCPU |
| していないこと | Unity の起動、実 Build の manifest の照合（合成の manifest だけ）、2026-09-12 より前の履歴 | GI cache を空にした Bake、出力の組の交換、Content Build・Overlay・Player での読込み、別の GPU・機械・Unity の版、VFX・Events の Scene を開いた Bake、体積の変わる保存 |
| 合成の事例 | `6471f103` の上の scratch の commit（宣言の外への参照の追加、移動、削除、Unity の版など 11 例） | なし |

- S2 は、宣言と判定の規則を run の前に `9d94f42d` で固定した。S1 は `50a27859`、追試は `ffa108b0` で固定した。どちらも、run の後に問いと規則は変えていない。
- S1 の 2 回の Bake は GI cache を消さずに行い、cache が当たったかは確かめていない。所要は marker の時刻差で 17.1 秒・13.5 秒・15.8 秒（3 回目は追試）。
- **証拠の所在。** S1 の生の証拠は Artifact Storage の task `bake-s1-lighting` に 2 つの bundle（S1 の 231 entry、追試の 157 entry、どちらも `locality: local`）として固定してあり、取得案内は owner の手元の `handoff-guides/bake-s1-lighting` にある。追試の結論を持たない担当が両 bundle を取得して数値を計算し直し、一致を確かめた。S2 は script で再実行でき、所要は約 1 分。
- **削除した物。** 調査記録 `docs/handoff/BAKE_PIPELINE_S1_LIGHTING_SPIKE.md`・`BAKE_PIPELINE_S2_GIT_SPIKE.md` と道具 `tools/Research/BakeS1/`・`tools/Research/BakeS2/` は、各記録の §0 の規則どおり本稿の取込みで `git rm` した。再実行には `b1c0c94d` の同じ path を使う。

### 2.2 代表 Lighting の実物（第2稿 §3 から残す事実）

- Unity は 6000.6.9f1（採用した 2026-09-24 の Bake は 6000.6.0f1）。四季は各 9×6、216 Cell。代表 Lighting は Spring の 2 Cell（4_2、5_2）。
- **入力兼出力の 7 Scene:** `Spring_Lighting`、2 Cell の Cell・Environment・Lighting の Scene。**入力:** 設定 `Spring_Representative.lighting`、共有材質 `Seasons/Materials/DemoCellLit.mat`。**出力:** `Spring_Lighting/Spring_Lighting/` の LightingData.asset、lightmap 8 枚（`_comp_light.exr` 4、`_comp_dir.png` 4）、ReflectionProbe-0.exr の 10 資産と各 `.meta`。画像 9 件は Git LFS。
- **LightingData.asset は 1 file に 7 Scene 分を持つ**（main 1、Scene ごとの sub-object 7、`LightProbes` 1 の計 9 個。S1 で観測）。lightmap は Scene ごとに分かれ、Lighting の 3 Scene は lightmap を持たない。
- 実行用の配信では、手元に残る一括版 `spring-full` の記録で、代表の 7 root がそれぞれ同じ 19 資産を含み、共有材質は 112 root に届いていた（第2稿 §3.2。ローカルの過去出力での観測で、別の担当は再計算していない）。配信用の広がりは、再計算すべき Lighting の件数ではない。
- [`SceneVolumeSaveHook`](../../unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph/SceneVolumeSaveHook.cs) は、保存した Scene の体積が変わった時だけ `SceneResource` を書き、`AssetDatabase.SaveAssets()` を呼ぶ（code の読解）。

### 2.3 観測の要点

**Git（S2）**

| 問い | 観測 |
|---|---|
| 宣言した入力の版差 | `git diff --quiet <採用 commit> <版> -- <宣言>` で答えた。187 版 × 4 宣言で中央値 0.003 秒。採用 commit `1241c8e7` から調査基準 `6471f103` まで、38 path の差は 0 |
| 宣言の粒度 | 採用から 187 版で、file の明示集合（FILE）は候補 0。ディレクトリの宣言は 121 版が候補で、全て同じ Cell・Spring の下に足された VFX・Events の Scene による過剰な候補。cone の規則は repo のルートの file を必ず含むので 184 版が候補になった（**cone は取得範囲の規則で、変更の検出には使えない**） |
| 見逃し | 実在の履歴では全宣言で 0。ただし静的な参照閉包（REF）が 10 資産しか無い fixture での値で、見逃しが無いことの証明ではない。合成の事例では、**宣言の外に参照を足した後のその資産の変更を、どの path の宣言も拾わなかった** |
| 部分作業環境 | sparse-checkout と blob を省いた partial clone で、未取得の path の版差（同じ・追加・変更・削除）を tree だけで答えた。未取得・未 commit の変更・作業ツリーでの削除・未追跡・手で置いた file は `ls-files -t` と `status` で区別できた。porcelain の `git diff --quiet` は差がある時に blob を読みに行くので、`--no-ext-diff` か `diff-tree` を使う |
| 入力兼出力の Scene | Scene の差分行の key（`m_LightingDataAsset` 等）で「出力参照だけ」と「入力側」を分けられた。blob と Unity の欄名の知識が要る |
| 採用の記録 | 出力 path を最後に変えた commit で採用 commit が出る。ただし `1241c8e7` は入力と出力を同じ commit に含み、**出力が同じ commit の入力の後に焼かれたかは Git では分からない** |
| 環境 | Unity の版・Packages・ProjectSettings の差は 185 版にあった（6000.6.0f1 → 6000.6.9f1、GraphicsSettings への `m_DefaultLightBaker: 0` の追加など）。Git は「変わった」までは答え、Bake の結果に効くかは答えない |
| Content との対応 | Content の `sourceFiles`（path と SHA-256）は Git の blob と LFS pointer の oid から計算できた。合成の manifest では 187 版が全件一致し、**記録した内容が同じ版の候補を列挙できるが、Build した commit は 1 版に決まらない**。実 Build の manifest では確かめていない |

**Unity（S1）**

| 問い | 観測 |
|---|---|
| 書込みの範囲 | Git 管理の file への書込みは、7 Scene と、Bake 時の Active Scene の `<dir>/<Scene 名>/` の出力 dir 1 個だけだった。Active を `Spring_Cell_4_2` にした Bake は新しい dir に出力を作り、Scene が参照していた旧出力の 20 file を削除した。Active を `Spring_Lighting` にした追試は commit 済みの出力 dir に書いた。Library・GI cache・`%APPDATA%` は観測の外 |
| 隠れた入力 | **Active Scene は、出力の置き場を決める入力だった。** 当時の制作手順にも S2 の宣言にも現れない。手順の記述と commit された出力の位置が食い違っていた（Architecture §24 §9.1 に 1 行を足して直した） |
| Scene の変化 | 出力の dir が変わった Bake では、7 Scene の `m_LightingDataAsset` の guid だけが変わった（fileID は同じ）。同じ dir に焼き直した Bake では 7 Scene とも差分 0 で、Dirty にもならなかった |
| 再現性 | 同じ dir への焼き直しで、名前・数・GUID・LightingData の sub-object の localId・Renderer の lightmap 割当と `scaleOffset` は不変。LightingData と `_comp_light.exr` 4 枚の bytes は 4 回の Bake（基準を含む）で全て違った |
| 参照 | 開き直した後、7 Scene は新しい LightingData の自分の sub-object を指し、ContributeGI の Renderer 17 件の lightmap index は全て範囲内で、null は無かった |
| 保存 hook | Bake と保存（7 Scene を 1 件ずつ）では、hook による書込みは無かった（材料は 1 回分） |
| 依存 API | `GetDependencies`（7 Scene、recursive）は 24 資産を返した。REF の repo 内の入力と一致し、生成物（LightingData、lightmap 8、ReflectionProbe）と package の 5 件を足した。**入力と生成物を区別せず**、LightingData → Scene の逆参照で閉包は循環する。Unity の版、Graphics・Quality の設定、Active Scene、GI cache、GPU は返さない |

### 2.4 第2稿の仮説の扱い

| 第2稿の仮説 | 第3稿の扱い | 根拠 |
|---|---|---|
| 出力の hash・digest で同一性や鮮度を判定する（第2稿 §8〜§9 の記録） | **撤回（鮮度と意味の再現性について）。** 鮮度は入力の版で扱う。hash は、採用した bytes から変わったか、転送で壊れていないかを見る道具としてだけ使う | §2.3 の再現性。同じ入力でも bytes が変わる |
| 入力兼出力の Scene を、事前値と採用後の値の前後比較で扱う（第2稿 §8） | **縮小。** Git の差分の key の分類で代える。動いた欄は `m_LightingDataAsset` の guid の 1 欄で、出力の dir が作り直された時だけだった。欄の一覧は工程ごとの知識として残る（§4 の R4） | §2.3 の Scene の変化 |
| 1 root を置換し残り 6 root を base にした組を照合する（第2稿 §10.1） | **縮小（照合ではなく禁止）。** LightingData が 1 file に 7 Scene 分を持つので、1 root 分を file 単位で分けられない。交換は出力 dir と 7 Scene の参照の組で行う。組を丸ごと入れ替えても参照が解決する材料はあるが、交換は実行していない | §2.2、§2.3 の参照 |
| `GetDependencies` を入力の台帳にする | **縮小。** repo 内の入力の列挙と、宣言の漏れを探す観測に使う。生成物を除くには出力の役割の宣言を併用する。環境の依存は別に扱う | §2.3 の依存 API |
| 部分 checkout では未取得の入力が Unknown になる（第2稿 §9） | **縮小。** 未取得は不明ではない。不明として残るのは、未 commit の編集の中身、Git の外の入力、環境の効果 | §2.3 の部分作業環境 |
| 採用の記録と、Content 版との digest の対応表を別に配る（第2稿 §8 の「共有時の信頼」） | **縮小。** 採用は採用 commit、Content との対応は既存の `sourceFiles` と Git の照合で候補を列挙できる見込み。Build した commit の特定に独自の記録が要るかは、実 manifest と用途で決まる（未確認） | §2.3 の採用の記録、Content との対応 |
| 出力 folder 1 個の独立 file（第三のレビューの表） | **条件付きで維持。** Active Scene を固定した時に限る | §2.3 の書込みの範囲 |
| 保存 hook の波及（第2稿 §11.1） | **維持（範囲を縮小）。** Bake と保存だけなら波及は無かった。体積の変わる保存の `SaveAssets` は未確認 | §2.3 の保存 hook |

## 第3章　開発せずに済むこと

Unity・Git・既存の OSM が既に担っている機能は、Bake Pipeline で再実装しない。下表の「限界」は、委譲した先が答えないことで、第4章の残る責務へつながる。

| 機能 | 担い手 | 根拠 | 限界 |
|---|---|---|---|
| 出力の配置・命名・GUID の維持・古い組の削除 | Unity | S1。Active Scene が同じなら、焼き直しで名前・数・GUID・sub-object は不変 | Active Scene が違うと別の dir に作り、旧出力を消す |
| Scene ↔ 出力の参照、Renderer → lightmap の割当 | Unity（LightingData の中） | S1 | 中身の bytes の意味は `SerializedObject` で読めなかった |
| import の結果として閉じる生成と、その依存・cache | Unity の [ScriptedImporter](https://docs.unity3d.com/6000.6/Documentation/Manual/ScriptedImporters.html)、`DependsOnSourceAsset` / `DependsOnArtifact` / `DependsOnCustomDependency`、[Accelerator](https://docs.unity3d.com/6000.6/Documentation/Manual/UnityAccelerator.html)、[GI Cache](https://docs.unity3d.com/6000.6/Documentation/Manual/GICache.html) | 第2稿 §6.1 の読解 | cache の hit は採用の記録ではない。Library を配らない |
| 宣言した入力・出力の版の比較 | Git の tree（blob を読まない） | S2 | 宣言そのものは Git が導かない |
| 採用した版の特定 | Git（出力 path を最後に変えた commit。PR のレビューを含む） | S2 | 同じ commit の中の入力と出力の順序 |
| 部分作業環境での版の照合と手元の状態の区別 | Git（sparse-checkout、partial clone、`ls-files -t`、`status`） | S2 | 未 commit の変更の中身が base と同じか |
| 出力の欠落・移動・差替えの検出 | Git の path の差（役割を宣言した場合） | S2 の合成、S1 の Active Scene の違いも 20 file の削除と未追跡の追加として `git status` に出た | Git 管理外への書込みは見えない |
| 入力の参照の列挙（repo 内と package） | `AssetDatabase.GetDependencies`、Unity なしなら GUID の静的な解決 | S1、S2 | 生成物を混ぜる。環境の依存は出ない |
| Content と、記録した内容が同じ版の候補の列挙 | 既存の `sourceFiles` と Git の blob・LFS pointer の oid | S2（合成の manifest） | 1 版には決まらない。`sourceFiles` の外と環境を区別しない |
| Content の選択・閉包・Build の前後 hash・配信・取得・照合・上書き | 既存の OSM（[§18](../../unity/Assets/Docs/Architecture/18-asset-description.md)、[§13](../../unity/Assets/Docs/Architecture/13-resource-system.md)、[§35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)、[Artifact Storage](../../tools/Artifacts/README.md)） | 第2稿 §5.1 の照合 | 生成の理由と、入力の後に焼いたかは判別しない |
| 単位の境界と兄弟参照の拒否 | 既存の [BuildUnitPlanner](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Selection/Units/BuildUnitPlanner.cs) と [§20](../../unity/Assets/Docs/Architecture/20-variant-checkout-workflow.md) | 第2稿 §5.1 | Bake の出力の組と配信の単位が両立するかは個別に確かめる |
| 生成物の取得（制作用） | 既存の VCS / LFS（sparse-checkout の選択、LFS の include） | 第2稿 §3.3。末端 6 ディレクトリの cone で 38 件を全て選べた | 転送量・import・Build の成否は測っていない |

**守る線。** Git を OSM Framework の必須依存にしない。Git に委ねるのは、Git を使うゲームの手順と検査であり、Framework の型や記録の形式ではない。既存の Content の拒否・照合を、生成の根拠が不明なことを理由に緩めない。Runtime に制作の情報を載せない。SceneGraph の親子・`SceneState`・距離判定に Bake の依存を足さない。

## 第4章　残る責務

第3章で委譲できない物を、代表 Lighting で見えた形のまま並べる。「共通化の候補か」は、2 つ以上の工程で同じ処理になりうるかの推定で、需要の評価は第5章で行う。

| # | 責務 | 委譲できない理由 | 代表 Lighting での形 | 共通化の候補か |
|---|---|---|---|---|
| R1 | 入力と出力の宣言（役割つき） | Git も依存 API も、どの path が入力か・出力かを導かない（S2 §6.2、S1 の依存 API） | 38 path の明示集合。出力の置き場は Active Scene で動くので、固定の path でなく「その Bake の出力 dir」を指す | 宣言の書式と、それを Git の比較に渡す処理は候補。中身は工程固有 |
| R2 | 宣言の保守（漏れの検出） | 宣言の外に参照を足した後の変更は、どの path の宣言も拾わない（S2 の合成） | 依存 API か静的な GUID の解決と宣言を突き合わせれば漏れを探せる見込み（未実装・未確認） | 候補。ただし依存 API が返さない入力（Active Scene 等）は拾えない |
| R3 | 隠れた入力の固定と確認 | 依存 API にも Git にも出ない（S1） | Active Scene を `Spring_Lighting` にする。最小の形は「Bake の前に Active を宣言どおりにする」か「Bake の後に Git 管理の変化が出力 dir と 7 Scene の中だけかを見る」1 行の検査 | 工程固有。検査の後半（変化が宣言の中だけか）は R1 の宣言があれば共通の形にできる候補 |
| R4 | 入力兼出力の file の欄の分類 | Unity の serialize 名の知識が要る（S2） | 7 Scene の `m_LightingDataAsset` だけが出力参照 | 工程固有（Navigation の Surface の参照など、工程ごとに欄が違う推定） |
| R5 | 環境の差の扱いの方針 | Git は「変わった」までしか答えず、一律に候補にすると 187 版中 185 版が候補になる（S2） | 6000.6.0f1 → 6000.6.9f1 の移行で `m_DefaultLightBaker` が加わったが、効果は測っていない | 方針は工程・用途ごと。比較の仕組み自体は R1 と同じ Git |
| R6 | 出力の組を単位に扱う | Unity が 1 file に複数 Scene 分を書く（S1） | 交換・配布・巻き戻しは出力 dir 全体と 7 Scene の参照の組で行う。1 Scene 分を他の Bake と混ぜる機構は作らず、禁止で足りる | 「組を単位にする」規則は共通に書ける。組の中身は工程固有 |
| R7 | 生成の起動・完了・取消の判定 | Unity の API（`BakeAsync` の bool は開始、`BakeMultipleScenes` は void）と、工程ごとの道具に依る（第2稿 §6.2） | 既存の World Workspace と Generate Lighting で手動。S1 は eval で `BakeAsync` と `bakeCompleted` を使った | 工程固有。隔離した作業領域・期限・ログ・終了の確認は [Harness](../../tools/Harness/README.md) の知見が使える推定 |
| R8 | 結果の検査（品質・参照・用途） | 見た目・通行・骨格などの合否は工程ごとに違う | 境界と着脱の見た目（人の確認）、参照の解決、lightmap index の範囲 | 工程固有。参照が解決するかの検査は Unity の再読込で共通にできる候補 |
| R9 | 採用と受取の手順 | Git が版を持つが、どの出力の組を誰が採ったかの運用は手順 | 採用 commit を PR で入れる。受取は 7 Scene と出力の組（38 path） | 手順。成果物の単位（R6）と取得（第3章）の組合せ |
| R10 | Git の外の入力（DCC 原本など） | Git の tree に無い | 代表 Lighting には無い | 実例が repo に無い（.blend / .fbx 0 件） |

R1〜R6 は「成果物の単位や依存を扱う」責務、R7〜R9 は「ゲーム固有の工程を定義・実行・検査する」責務に当たる。

## 第5章　利用側の作業フローから見た共通化の需要

### 5.1 新しい Bake 工程を足すゲームエンジニア

工程を 1 つ足す時の作業を順に置き、第3章で委譲できる分を除いて、毎回作り直しになる部分を見る。「代表 Lighting」の列は観測、それ以外は推定。

| 段 | 担当がすること | 委譲できる分 | 毎回作り直しになる部分 | 代表 Lighting | 共通化の需要の証拠 |
|---|---|---|---|---|---|
| 1. 定義 | 何を読み、どこへ書き、何に使うかを決める | Unity の設定（LightingSettings、Surface 等）が正本 | R1 の宣言を書く書式。宣言を Git の比較・検査へ渡す接続 | 38 path を手で列挙した（S2 の宣言は調査用の JSON で、製品の設定ではない） | 1 工程。書式を共有して減る量は、工程が 2 つ以上になるまで測れない |
| 2. 入力の確定 | 隠れた入力を含めて、焼く前の状態を揃える | 開く Scene の組の作成は既存の World Workspace | R3 の固定と確認 | Active Scene の誤りが手順と commit の食い違いとして実在した | 1 工程で 1 件。他の工程にも隠れた入力があるかは未確認 |
| 3. 実行 | 生成を起動し、完了・取消を見分ける | Unity の生成機能そのもの | R7 | 手動。所要は約 15 秒（GI cache を消していない） | 自動化の需要は観測していない（2026-09-24 に 1 回焼いたきりで、再実行の code も無い） |
| 4. 検査 | 書込みが宣言の中だけか、参照が解決するか、品質は良いか | Git の `status`・diff、Unity の再読込 | R4 の欄の分類、R8 の工程固有の合否 | 宣言の外の書込みは `git status` に出た。品質は人の目視 | 「書込みが宣言の中だけか」は R1 があれば共通の検査にできる推定。他は工程固有 |
| 5. 採用 | 出力の組を版として残す | Git の commit と PR | 組を単位にする規則（R6） | 採用 commit `1241c8e7` | 規則で足りた |
| 6. 鮮度の確認 | 後の版で焼き直しが要るかを知る | Git の `diff --quiet` / `diff-tree`（宣言を渡す） | 宣言（R1）と環境の方針（R5） | 採用から調査基準まで 38 path の差 0 を 0.003 秒で答えた | 比較そのものは Git で足り、作り直す部分は宣言と方針だけ |
| 7. 受け渡し | 受け取る人に何を取ればよいかを示す | VCS / LFS の選択、既存 Content の配信 | 宣言から取得範囲を導く手順 | 末端 6 ディレクトリの cone で 38 件を選べた（転送・起動は未測定） | 1 工程 |

**この表から言えること（推定）。** 代表 Lighting の観測の範囲では、委譲した後に毎回作り直しになる部分は「宣言の書式とその接続（段 1・4・6・7）」「隠れた入力の確認（段 2）」「工程固有の実行と検査（段 3・4）」に分かれる。前者は工程をまたいで同じ形になりうるが、量は小さい（宣言 1 つと Git のコマンド数行）。後者は工程固有で、共通化しても減らない。第2稿の案 C が一度で開発するとした処理（第2稿 §7 C-1 の入力の列挙・版の照合・部分環境での照合・採用の記録）の多くは、第3章の Git と Unity で足りた。

### 5.2 成果物を受け取る担当

| 受け取る人と目的 | 要る物 | 委譲できる分 | 残る部分 | 観測 |
|---|---|---|---|---|
| 完成した版で Play する（企画・台詞など） | 既存の Content の版 | 既存の配信・取得・照合（第2稿 §4 のとおり、これは今の配信の利点で、Bake Pipeline の効果ではない） | なし（生成の根拠を診断したいなら B の範囲） | 第2稿 §3.2 の手元の観測 |
| 新しく Build する（Build 担当） | 7 Scene と出力の組（38 path）と import・Build の依存 | VCS / LFS、既存の Content Build の前後 hash | 「同じ入力のまま古い生成物を Build できる」穴（第2稿 §5.1）。宣言の入力の版差を Build の前に Git で見れば気付ける見込み | 未確認（Build はしていない） |
| 部分 checkout で自分の編集を確かめる | 自分の編集と取得済みの版 | Git が未取得の版差と手元の状態を答える | 未 commit の編集の中身が採用時と同じか | S2 |
| 出力だけを差し替える | 出力 dir 全体と 7 Scene の参照の組 | Unity の参照の維持（同じ Active Scene の場合） | 組を単位にする規則（R6） | S1。交換は実行していない |
| 原本を持たずに次の Build を作る | 生成物と、それを参照する Scene | VCS / LFS | 代表 Lighting では Scene が入力兼出力なので原本を省けない。原本を省ける形（DCC の FBX 等）の実例は無い | 第2稿 §11.2 の読解 |

**この表から言えること（推定）。** 受取側の需要は、既存の配信と VCS で足りる物（Play、部分 checkout）と、Build の前の確認（Build 担当）に分かれる。後者は第三のレビューが「Build 側の穴」として挙げた物で、比較の手段は Git にある。Build の gate として組み込むかは、本稿の範囲外（Build の gate は作らない）で、Build 側の計画で扱う事項である。

### 5.3 需要の評価のまとめ

- **共通化の候補として残る物（推定）:** R1 の宣言の書式と、宣言を Git の比較（段 6）・書込みの検査（段 4）・取得範囲（段 7）へ渡す処理。R6 の「組を単位にする」規則。R7 の隔離・期限・ログ・終了の確認。
- **工程固有として残る物:** R3 の隠れた入力、R4 の欄の分類、R5 の環境の方針、R7 の起動と完了の判定、R8 の合否。
- **需要の証拠の現状（観測）:** 実在する Bake 工程は代表 Lighting の 1 つだけ。Navigation の NavMeshSurface の参照は SampleGame の `.unity` / `.prefab` に 0 件、`.blend` / `.fbx` も 0 件（第2稿 §7、第三のレビューの追試）。代表 Lighting は 2026-09-24 に 1 回焼いたきりで、S1 の 3 回は調査である。
- **結論として書かないこと:** 共通化が要る・要らない、案 C の採否。候補の量が小さいことは、共通化の費用も小さいかもしれないことと、需要が小さいかもしれないことの両方を意味し、1 工程の観測では分けられない。
- **案 C の根拠が足りないという事実:** 案 C の利益は「2 つ目以降の工程を足す時に、同じ処理を作り直さずに済む」ことで、2 つ目の実在の工程が無い間は、作り直しが起きるか・どれだけ減るかを測れない。

## 第6章　案の比較の更新

第2稿 §7 の 4 案と「Git を入力の台帳にする」形を、第3章・第4章で更新する。費用・効果は未測定で、下表は責務の分担だけを示す。

| 案 | 分担 | S1・S2 の後の位置 |
|---|---|---|
| A 個別完結 | 工程ごとに Unity の設定と手順で完結 | 代表 Lighting は今これで動いている。Active Scene の 1 行を手順（Architecture §24 §9.1）に足した |
| Git 台帳 | 工程ごとに入力・出力の pathspec と起動手順を書き、採用 commit と比べる | S2 で、版の比較・部分環境・採用の特定を独自の記録なしに答えた。足りないのは宣言の保守（R2）、隠れた入力（R3）、環境（R5）、Git の外の入力（R10） |
| B Build の選択と診断だけ共通化 | 生成は個別、Build の前に版差と出力の欠けを照合 | 照合の手段は Git と既存の `sourceFiles` で足りる見込み。Build の gate は本稿の範囲外 |
| C 薄い共通工程・成果物管理 | 宣言・検査・採用・受取の操作を共通にし、生成の中身は個別 | 第2稿 §7 C-1 の責務のうち、入力の列挙・版の照合・部分環境・採用の記録は Git と Unity へ委譲できた。残る候補は §5.3 のとおり。**採否の根拠は足りない**（2 つ目の実在の工程が無い） |
| D 独立した全面管理 | 実行環境と工程全体を管理 | 委譲や実行順の実績が無く、再評価の条件（第2稿 §7 D）は変わらない |

**C の採否の規則（第2稿 §13 の 3 を維持）。** 実在する異種 2 工程で、同じ列挙・比較・採用版の選択・取得案内を使い、比較期間・変更課題・安全条件を run の前に固定する。同じ安全条件で、共通部の開発・保守、個別アダプター、試験、過剰判定による再作業を含む総人時が、Git ＋個別手順と B のうち低い方を下回らなければ、C は採らない。行数と試験数は負担の内訳として残す。S1・S2 の成功は C の採用・否定の十分条件にしない。

## 第7章　参照用の事実（第2稿から残す）

### 7.1 OSM の既存の機構と、守る線

| 正本と現行実装 | 使えるもの | 守る線 |
|---|---|---|
| [§5](../../unity/Assets/Docs/Architecture/05-scene.md)・[§11](../../unity/Assets/Docs/Architecture/11-scene-graph-editor.md)・[§34](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md) | 実行時の親子、SceneResourceMap、payload と Variant | 兄弟にまたがる制作上の依存とは別。親子、14 個の SceneState、距離判定に手を入れない |
| [§24](../../unity/Assets/Docs/Architecture/24-rendering-system.md) §9.1 | 代表 Bake の Active Scene と出力の置き場（PR #295 で 1 行） | Play 中の照明は RenderEnvironment の lease。制作の Bake と混ぜない |
| [§18](../../unity/Assets/Docs/Architecture/18-asset-description.md)・[Materialization](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization) | BuildMaterializationSnapshot が root ごとの参照閉包を固定、BuildPlan が目的から root を選ぶ | BuildPlan は、どの生成をどう実行したかを含まない。結果 DTO に設定全体を足さない |
| [BuildContentCoordinator](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/BuildContentCoordinator.cs) | 閉包 file と `.meta` の Build 前後 hash、staging | 同じ入力のまま古い生成物を Build できる可能性は排除しない |
| [§13](../../unity/Assets/Docs/Architecture/13-resource-system.md)・[§35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)・[Overlay](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentOverlayPlanner.cs) | 配信の完全性、`sourceFiles` と `sourceClosure` による編集の検出、上書きの再利用 | 生成理由は判別しない。別の resolver・登録・cache を作らない。IAssetManagement と AssetOwner の寿命は現状維持 |
| [Artifact Storage](../../tools/Artifacts/README.md) | Evidence・Build・Content の保存と取得 | 任意の制作資産の永続ストアではない。Evidence の寿命に製品の再現性を依存させない |
| 既存の生成: [SceneResourceGenerator](../../unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph/SceneResourceGenerator.cs)、Scene 体積の hook | Generate は自分の入力の hash で生成忘れを検出する。体積は保存の時にその場で更新する | 既存のボタンと hook に残す。Bake の共通化の対象に勝手に含めない |

依存は Game → Framework の一方向で、配線は `DependOnAll`。新しい asmdef、既存 asmdef の参照の追加、internal の開放、public な Baker の基底型を前提にしない。

### 7.2 Unity に残す判断の順（第2稿 §6 の要約）

1. ある source が import されるたびに閉じる処理なら、Unity の依存宣言と cache に任せる。
2. 既存の生成機能（Lighting、APV の Baking Set、AI Navigation の NavMeshSurface、Mesh LOD、DCC の交換形式の import）で解けるなら、その設定を正本にする。重複した集合や設定を別に持たない。
3. 複数の入力の選び方、複数箇所への書込み、隠れた入力、公開前の適合判断が残った場合だけ、明示の工程として第4章の責務を考える。
4. 無人実行は Editor 引数の `-batchmode -executeMethod` が候補だが、GI に `-nographics` を使わない。完了通知・終了コードだけを採用の根拠にしない（[Harness の停止規則](../../tools/Harness/README.md)）。

### 7.3 他の計画との関係

[四季](SEASON_WORLD_DESIGN.md)、[S-9](STREAMING_S9_PROGRAM.md)、[HLOD](HLOD_PROGRAM.md)、[Play の上位計画](PLAY_CONTENT_RESOLUTION_PROGRAM.md)、[S5](EDITOR_WORKFLOW_PROGRAM.md)、[cache 戦略](CONTENT_CACHE_STRATEGY.md)、[BuildSystem の独立](ASSET_BUILDSYSTEM_INDEPENDENCE.md)、[Scene System](SCENE_SYSTEM_PROGRAM.md) の順序と範囲を変えない。HLOD・BRG を Bake の既成の消費者に数えない。全 Cell への展開や性能計測を Bake の採否の条件にしない。

## 第8章　未確認事項

| 事項 | 何に効くか | 出典 |
|---|---|---|
| 他の Active Scene・他の Scene の組での出力の置き場 | R3 の検査が一般に足りるか | S1 §7 |
| GI cache を空にした Bake の bytes・所要・構造（atlas、割当） | 再現性と所要の見積り | S1 §6.5 |
| 別の GPU・機械・Unity の版での構造の再現 | 環境の方針（R5） | S1 §6.5 |
| 環境の差（6000.6.0f1 → 6000.6.9f1、`m_DefaultLightBaker`）が Bake の結果に効くか | R5 | S2 §6.3 |
| 体積が変わる保存で `SaveAssets` が宣言の外を書くか | R3・R4 と書込みの検査 | S1 §6.5 |
| 出力の組を丸ごと交換した後の Play・Player の読込み、Content Build と Overlay の経路 | R6 | S1 §6.5 |
| LightingData の bytes の差の中身 | 組の交換の安全性 | S1 §6.5 |
| VFX・Events の Scene を開いたまま焼いた時、開いた集合が入力になるか | R1・R3 | S1 §6.5 |
| 実 Build の `transport.json` に `sourceFiles` の照合を当てた時、候補が何版に絞れるか | Content と採用 commit の対応 | S2 §7 |
| 依存 API か静的な GUID の解決で、宣言の漏れ（R2）を実用の費用で探せるか | R2 | S2 §5.4 の合成 |
| 新しい Build の受取に要る最小の集合、転送量、import・Build の成否 | §5.2 の Build 担当 | 第2稿 §3.3 |
| 2 つ目の実在の工程で、第4章の各責務が同じ形になるか | 共通化の需要（§5.3） | 本稿 |

UnityCsReference は managed 部、既存の manifest はその時点の記録で、native の内部や現在の再現性は示さない。

## 第9章　owner に返す事項と、担当が決めたこと

### 9.1 owner に返す事項

**1. 次に実証する 2 つ目の実在の工程を何にするか。** 共通化の需要（§5.3）と案 C の採否（第6章の規則）は、2 つ目の実在の工程が無いと測れない。どれを選ぶかは、どの利用者のどの作業を先に助けるかの価値判断である。

| 選択肢 | 変わるもの |
|---|---|
| (a) 実需が出るまで実証しない | 追加の費用は 0。本稿は期限まで研究の記録として残り、案 C は比較候補のまま。代表 Lighting は今の手順（A ＋ Git の比較）で回す |
| (b) SampleGame に Navigation（NavMeshSurface）を足して比べる | Unity の中で完結する別種の工程（Surface ごとの出力、所有 Scene の参照）で、R1〜R8 が同じ形になるかを測れる。ただし今は SampleGame に使い道が無く、工程を作ること自体が費用になる |
| (c) DCC の export（Unity の外の工程）で比べる | R10（Git の外の入力）と「原本を省ける受取」を測れる。今は repo に原本も FBX も無い |
| (d) 既存の OSM の生成（SceneResourceGenerator の Generate）を比較の題材にする | 実在し、費用は小さい。ただし Framework の生成で、自分の hash で生成忘れを検出済みなので、ゲーム固有の工程の需要の証拠にはなりにくい |

**担当の推奨は (a)。** 理由: 比較のために工程を作ると、その工程は共通化の比較のために選んだ物になり、実際に消費される出力という条件（第6章の規則）を満たしにくい。PR #287 の方針の更新への所見（issuecomment-7683026814）も、第二の工程の大規模な制作はスパイクの目的ではないとした。SampleGame かゲームの制作で Bake 工程の実需が出た時に、その工程で第6章の比較を行う。

**2. 利用者を今の SampleGame とするか、将来の OSM の利用ゲームとするか。** 第2稿以降は「OSM を使うゲーム開発者全般。SampleGame は題材の一つ」を作業の前提にしてきたが、owner の決定としては記録されていない。

| 選択肢 | 変わるもの |
|---|---|
| 今の SampleGame | 実在の工程は代表 Lighting だけなので、今の証拠で「Git ＋個別手順で足り、共通化は要らない」と判断を閉じられる。将来のゲームで工程が増えた時に、新しい A0 から始め直す |
| 将来の利用ゲーム | 共通化の候補（§5.3）は残るが、証拠は利用ゲームか 2 つ目の実在の工程が現れるまで取れない。案 C は比較候補のまま長く残る |

**担当の推奨は将来の利用ゲーム（今の前提のまま）。** 理由: OSM の目標（[GOALS_AND_STRENGTHS](../GOALS_AND_STRENGTHS.md)）はゲームをまたいで複雑さを閉じ込めることで、Bake の共通化の利益も工程が複数ある利用ゲームで初めて現れる。SampleGame だけを利用者にすると、1 工程の観測で将来の判断まで閉じることになる。どちらを選んでも、第3章の「開発しないこと」は変わらない。

### 9.2 担当が決めたこと（理由つき）

- **第2稿の仮説の撤回・縮小（§2.4）。** S1・S2 の観測と、その範囲の明記で決めた。保証の範囲を変える判断ではなく、観測に合わせて仮説を狭めた。
- **Unity・Git・既存の OSM が担う機能を再実装しない（第3章）。** S1・S2 で答えが出た機能は、独自に作ると重複になる。
- **Git を Framework の必須依存にしない（第3章の守る線）。** VCS に依存しない既存の方針と、第2稿への方針の確認による。Git への委譲はゲームの手順と検査の側に置く。
- **Active Scene の扱いは手順と 1 行の検査に留める（R3）。** 1 例の誤りで共通の仕組みを作る根拠にはならない。Architecture §24 §9.1 への 1 行は PR #295 で入った。
- **出力の組の部分的な混在は、照合の仕組みを作らずに禁止で扱う（R6）。** LightingData が 1 file に 7 Scene 分を持つので、分けて照合する手段が無い。
- **第2稿の仮想の制作例と案 C の疑似コードを本文から外した。** 架空の駅・衣装では疑似コードが動くかを確かめられず、撤回・縮小した仮説を前提にした記述を多く含んでいた。比較候補としての C は、責務の分担（第6章）で残した。
- **次の A1 は書かない。** 9.1 の答えが無いと、A1 の問い（どの工程の、誰のための）が決まらない。

### 9.3 停止点

A0 第3稿まで。実装、公開 API、保存形式、Build の gate、A1・A3、既存 program の優先順位の変更、HLOD などの着手はしていない。本稿の作成で Unity の起動と Bake はしていない。
