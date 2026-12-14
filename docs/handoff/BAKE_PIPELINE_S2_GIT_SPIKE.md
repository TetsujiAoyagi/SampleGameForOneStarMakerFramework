# Bake Pipeline S2: Git と既存の記録で Bake 入力の版差をどこまで答えられるか

## 0. メタデータ

- type: `research`（調査スパイクの記録。**実装指示ではない。** Phase C / C' の欄は持たない）
- 由来: PR #287（`codex/bake-pipeline-a0`、A0 head `fc5ee98c`）の第三レビュー（issuecomment-7681614677）が提案し、最新方針（issuecomment-7681958946）と再レビュー（issuecomment-7683026814）が S2 → S1 の順で合意した S2
- 調査基準: `6471f103c2e8180c57a6a371dc560a2ee85ef55f`（A0 と第三レビューの調査基準と同じ）。代表 Lighting の採用 commit は `1241c8e7`
- owner: root。created: 2026-12-14。expires: 2027-03-31、または S1 / 次の Bake Pipeline の A1 への取り込み
- harvest to: S1 の計画と、Bake Pipeline の次の A0 改稿または A1。取り込んだ後に本書と `tools/Research/BakeS2/` を `git rm` する。公開面へは移さない
- 範囲: Git の履歴と tree、既存 Content manifest の型と hash 規則の読解だけ。Unity の起動、Bake、Build、製品コードの変更、Build の gate、A3 凍結、既存 program の変更、案 C の採否の決定はしない
- 文書にモデル・製品の担当割当を書かない

## 1. 問い（run の前に固定）

| # | 問い |
|---|---|
| Q1 | 採用 commit と対象の版の tree を比べるだけで、宣言した Bake 入力の「変わった / 変わっていない」を答えられるか。所要はどれだけか |
| Q2 | ファイルの明示集合と、ディレクトリ単位の宣言（直下、cone、再帰の 3 粒度）で、2026-09-12 以降の履歴に対する候補の数（過剰判定）と見逃しはどう違うか |
| Q3 | 入力の追加・削除・移動、共有アセットの変更、無関係な変更、Unity・Package・ProjectSettings の変更は、それぞれ何で検出でき、何で検出できないか |
| Q4 | Scene が入力兼出力である時、Git の差分から「入力側の変更」と「出力参照の変更」を分けられるか。出力の欠落・差替えを入力変更と区別できるか |
| Q5 | sparse-checkout と blob を省いた partial clone で、実体を取得していない file の版差を判定できるか。どの操作が blob の取得を要するか。未取得・削除・未 commit・未追跡を区別できるか |
| Q6 | 既存 Content manifest の `sourceFiles`（path と SHA-256）と Git の tree を突き合わせて、Content の元になった版を独自の記録なしに特定できるか |
| Q7 | Q1〜Q6 から、Git に委譲できる責務、既存 OSM の機構に委譲できる責務、Bake Pipeline 側に残る責務、S1 で追加確認すべき事項は何か |

**この調査が答えないこと。** Git 上の変更なしは Bake 結果の正しさ・鮮度の証明ではない。履歴だけでは native 側の未知の依存は測れない。採用 commit は生成の正しさの証明ではなく、dirty の真偽は内容の同一性でもない。Git を OSM Framework の必須依存にすることは前提にしない。

## 2. 対象と宣言（run の前に固定）

宣言は [declarations.json](../../tools/Research/BakeS2/declarations.json) が正。`S = unity/Assets/SampleGame/InGame/InGameSession/Seasons`、`G = S/Spring`、`O = G/Spring_Lighting/Spring_Lighting`。

**代表 Lighting の役割の区別**（A0 §3.1 の観測による。Unity での再確認は S1）

| 役割 | path | 件数 |
|---|---|---:|
| 入力兼出力（io） | 7 Scene: `G/Spring_Lighting/Spring_Lighting.unity`、2 Cell（4_2, 5_2）の Cell・Environment・Lighting の Scene | 7 |
| 入力 | 設定 `G/Spring_Representative.lighting`、共有材質 `S/Materials/DemoCellLit.mat` | 2 |
| 出力 | `O/` の LightingData.asset、Lightmap-{0..3}_comp_light.exr、_comp_dir.png、ReflectionProbe-0.exr | 10 |

各々に .meta を足して 38 path（A0 §3.2〜3.3 の比較集合と同じ）。

**比べる宣言**

| 名前 | 種類 | 中身 |
|---|---|---|
| FILE | file の明示集合 | 上の 38 path |
| DIR_FINE | 直下のみ | 38 path の直上 10 ディレクトリの直下の file（再帰しない） |
| CONE6 | cone | sparse-checkout の cone 規則で末端 6 ディレクトリ（出力先、Materials、2 Cell の Environment・Lighting）。A0 §3.3 の 182 path |
| CONE1 | cone | 出力先 1 個だけ。A0 §3.3 の 94 path。入力の宣言としては不足する対照 |
| DIR_CELL | 再帰 | `G/Spring_Lighting`、2 Cell のディレクトリ全体、`S/Materials`、設定 file |
| DIR_SEASON | 再帰 | `G` と `S/Materials` を丸ごと（第三レビューの粗い宣言） |
| ENV | 環境 | `ProjectVersion.txt`、`Packages/manifest.json`・`packages-lock.json`、`ProjectSettings/` |

**宣言から独立した照合（REF）。** 判定の正解を Unity なしで作れないので、各版の 7 Scene と入力 2 件から YAML の `guid:` 参照を辿り、同じ tree の .meta で path に引いた静的な参照閉包を照合に使う。.meta を辿らず、package（`Library/PackageCache`）と built-in の GUID は「repo 外」に数える。これは Unity の `GetDependencies` とも native の実際の読み込みとも違う。REF で見逃しが 0 でも、見逃しが無いことの証明ではない。

**入力兼出力の Scene の分類。** Scene の差分行の key が `sceneOutputKeys`（`m_LightingDataAsset`、`m_LightmapIndex` 等）だけなら「出力参照だけの変更」、他の key を含めば「入力側の変更」、key の無い行は保守的に入力側に数える。key の一覧は Unity の serialize 名からの推定で、`f8044a01 → 1241c8e7` の差分（`m_StaticEditorFlags`・`m_LightingSettings` は入力側）で確かめた範囲に限る。

**履歴の範囲。** `windowSince` = 2026-09-12（JST）から調査基準 `6471f103` までの全 commit。first-parent（develop への取込み単位）と non-merge（個々の変更）の両方で数える。

## 3. 判定の規則（run の前に固定）

**事象ごとの判定。** non-merge commit c を first parent p と比べた変更 path の集合 Δ（rename 検出なし）を作り、path を次の順で 1 つに分類する: 出力（`O/` 配下）→ io Scene（入力側 / 出力参照だけ）→ REF に在る（p か c の閉包。code の `.cs` は別に数える）→ ENV → 無関係。宣言 X について:

| 判定 | 条件 |
|---|---|
| 正しい候補 | X が Δ に当たり、Δ に入力側の path（io Scene の入力側、REF の非 code）がある |
| 過剰な候補 | X が当たり、X に当たった path が全て「無関係」 |
| 出力だけの候補 | X が当たり、当たった path が出力と io の出力参照だけ |
| 見逃し | X が当たらず、Δ に入力側の path がある |
| 環境 | ENV の変更は宣言と別に数える（FILE とディレクトリの宣言は構造上拾わない） |

**採用 commit からの判定。** first-parent の各版 T（`1241c8e7` より後）について `git diff --quiet 1241c8e7 T -- <X>` の真偽と、REF の入力の差の有無を突き合わせる。

**答え分け**

| 観測 | 答え |
|---|---|
| FILE の見逃しが 0、ディレクトリの宣言に過剰な候補がある | 明示集合で足りる。ただし追加の入力を拾うには宣言の保守が要る（Q3 の追加の事例で確かめる） |
| FILE に見逃しがあり、ディレクトリの宣言では無い | 明示集合は保守できない。粗い宣言と過剰候補の費用で比べる |
| どの宣言にも見逃しがある（REF の入力が宣言外のディレクトリにある） | Git の path の宣言では足りず、参照閉包の抽出（Game か Unity の依存 API）が要る |
| partial clone で `diff --quiet` / `--name-status` が blob を取得しない | 未取得は不明ではない（第三レビューの仮説を支持） |
| blob の取得を要する | どの操作が要るかを記録し、未取得の判定の範囲を狭める |
| `sourceFiles` の SHA-256 が Git の blob / LFS pointer の oid から算出できる | Content と採用 commit を、Build の記録に commit を足さずに結べる候補 |

**停止条件**

- LFS の実体の取得が要ると分かったら、取得せずにそこで止め、要る理由を記録する（`GIT_LFS_SKIP_SMUDGE=1` で行う）。
- Unity の実行が要る問いは S1 の確認事項に移して止める。
- 2026-09-12 より前の履歴は読まない（採用 commit の前の 1 件 `f8044a01` は分類の確認にだけ使う）。
- 合成の変更（実在しない事例）は scratch の clone で作り、実際の履歴の観測と混ぜずに「合成」と書く。
- 製品コード・既存 program・Build を変更する必要が出たら、変更せずに記録して止める。

## 4. 実行条件

（run の後に記入）

## 5. 観測結果

（run の後に記入）

## 6. 分類と責務

（run の後に記入）

## 7. S1 で追加確認すべき事項

（run の後に記入）
