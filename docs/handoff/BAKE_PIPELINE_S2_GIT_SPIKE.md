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

- 宣言と判定の規則は commit `9d94f42d` で固定し、その後に run した。run の後に宣言と規則は変えていない。run の途中で直したのはスクリプトの不具合（§4 末尾）だけである。
- 再実行: repo のルートで `bash tools/Research/BakeS2/run_s2.sh <作業ディレクトリ>`。元の repo は読むだけで、合成の commit・bare の複製・partial clone は作業ディレクトリに作る。所要は約 1 分。
- 環境: Linux、git 2.43.0、Python 3.13、git-lfs 3.4.1（filter は無効にした）。clone は shallow だったので `git fetch --unshallow origin` で全履歴を取った（2,866 commit）。
- 対象: 調査基準 `6471f103` の tree（8,413 path）、2026-09-12 以降の non-merge commit 2,327 件、first-parent 211 版（うち採用 commit `1241c8e7` の子孫 187 版）。
- LFS の実体は取得していない。LFS の file は pointer の blob（oid と size）だけを読んだ。Unity は起動していない。
- 合成の変更は `6471f103` の上に scratch の clone で作った（§5.4）。実際の履歴と混ぜて数えていない。
- 再実行で変わるのは所要時間と合成の commit の SHA だけである。ただし partial clone の実体の無い object 数は、元の repo が持つ ref の数で変わる（Linux の run で 15,314、Windows の再実行で 15,603）。
- run の途中で直した不具合: (1) partial clone で REF の `.meta` を遅延取得に任せると 1 blob ごとに 1 回の fetch になり、30 分で終わらなかった。要る blob を先に数えて 1 回で取る形に変えた（これ自体を §5.5 の観測に入れた）。(2) `ls-tree` の出力を空白で分けていたため、空白を含む path の `.meta` を取り損ねた。どちらも判定の規則は変えていない。
- **レビュー（issuecomment-7683643122）の後の修正と再実行。** 判定の規則と宣言は変えていない。(1) §7 の probe が FILE と称して 38 path の一部しか渡していなかったので、38 path 全部を渡す形に直した。(2) probe が `diff --quiet` の終了 1（差あり）を失敗と混同していたので、終了 0 / 1 を正常な判定、他を失敗と分けて表に出す形に直した。`adopted` も終了 0 / 1 以外を例外にし、「変更なし」に数えない。(3) `match-manifest` は空の `sourceFiles` と、`--only-prefix` に当たる物が無い時に照合を拒否する（終了 2。空の集合は全 commit に一致する）。出力の語も「記録対象の内容と全件一致する候補」に改めた。(4) `match-manifest` と §7 の `--since` を時刻なしの `2026-09-12` で渡していた。git はこれを「その日の今の時刻」と解釈するので、走る時刻で版の数が変わる（夜に流すと 208 版）。`windowSince` と同じ `2026-09-12T00:00:00+09:00` に固定した。(5) Windows で流すため、python の出力を UTF-8 に固定し、`PYTHON` で実行ファイルを変えられるようにした。再実行は Windows 11、Git for Windows 2.56.1、Python 3.10.6 で全 run を流し、§5.1〜§5.4・§5.5 の手元の状態・§5.6 の数は記録と一致した（所要と、上の版の数・object 数を除く）。§5.5 の `diff --quiet` の行は (2) の修正で結果が変わったので書き直した。

## 5. 観測結果

### 5.1 宣言の選択と所要（Q1）

| 宣言 | 選択 path（`6471f103`） | 38 件のうち | 7 Scene |
|---|---:|---:|---:|
| FILE | 38 | 38 | 7 |
| DIR_FINE | 67 | 38 | 7 |
| CONE6 | 182 | 38 | 7 |
| CONE1 | 94 | 24 | 1 |
| DIR_CELL | 79 | 38 | 7 |
| DIR_SEASON | 828 | 38 | 7 |

- CONE1 の 94 / 24、CONE6 の 182 / 38 は A0 §3.3 の値と一致した。Python の規則で数えた数と、同じ選択を git の pathspec（`:(glob)` を含む）で空 tree と diff して数えた数は全宣言で一致した。
- `git diff --quiet 1241c8e7 <T> -- <宣言の pathspec>` は 187 版 × 4 宣言で中央値 0.003 秒、最大 0.011 秒。Python の規則との不一致は 0 件。
- 静的な参照閉包（REF）は `1241c8e7` と `6471f103` のどちらでも 10 資産（7 Scene、設定、材質、LightingData.asset）で、全て FILE の中にあった。repo 外の GUID は 6 件（built-in の 2 件と、repo の `.meta` に無い 4 件。4 件のうち材質の shader は URP の Lit と推定し、他は同定していない）。7 Scene は repo の mesh・texture・script を参照していない（built-in の mesh を使う）。**このため実在の履歴では REF による見逃しの照合は弱く、見逃しの仕組みは §5.4 の合成で確かめた。** LightingData.asset は binary で、lightmap 画像への参照は REF に現れない。

### 5.2 2026-09-12 以降の non-merge commit 2,327 件（Q2）

| 宣言 | 正しい候補 | 過剰な候補 | 出力だけの候補 | 見逃し | 当たらず |
|---|---:|---:|---:|---:|---:|
| FILE | 4 | 0 | 0 | 0 | 2,323 |
| DIR_FINE | 4 | 3 | 0 | 0 | 2,320 |
| DIR_CELL | 4 | 5 | 0 | 0 | 2,318 |
| DIR_SEASON | 4 | 5 | 0 | 0 | 2,318 |
| CONE6 | 4 | 64 | 0 | 0 | 2,259 |
| CONE1 | 4 | 63 | 0 | 0 | 2,260 |

- 入力の変更がある commit は 4 件: `8007b77e`（2026-09-12、Season の Scene 群の生成）、`f8044a01`（2026-09-23、代表 Lighting の初回）、`59902643`（同日、`Spring_Lighting.unity` の修正）、`1241c8e7`（2026-09-24、代表 Bake の修正）。全宣言が 4 件とも候補にした。入力の変更を宣言が覆わずに別の path で偶然に候補になった commit は、全宣言で 0。
- DIR_* の過剰な候補は全て、同じ Cell や Spring の下に足された VFX・Events の Scene とその変更（`87daa97c`、`e9706ac5`、`eba9ddaf`、`1766af84`、`8f13aef8`）。DIR_FINE は直下の `.meta`（`Spring_VFX_4_2.meta` 等）だけに当たった 3 件。
- CONE の過剰な候補の大半は、cone 規則が祖先の直下の file を必ず含むため、repo のルート（`AGENTS.md` 等、49 件）と `unity/Assets/` 直下（19 件）の変更に当たったもの。**cone は取得範囲の規則で、変更検出の宣言には使えない。**
- 環境の変更は 5 commit: `540b3b8c`（2026-09-13、Unity 6.6 への移行）、`2cf42133`（GraphicsSettings・ProjectSettings・Packages）、`77a3a0b3`（VFX Graph の追加）、`bc924509`（2026-11-17、6000.6.9f1）、`678f416e`（ProjectAuditorSettings）。FILE とディレクトリの宣言は構造上どれも拾わない。

### 5.3 採用 commit `1241c8e7` からの判定（Q1・Q2）

| 宣言 | 候補になった版 | うち REF の入力差あり | 見逃し |
|---|---:|---:|---:|
| FILE | 0 / 187 | 0 | 0 |
| DIR_FINE | 121 / 187 | 0 | 0 |
| DIR_CELL | 121 / 187 | 0 | 0 |
| DIR_SEASON | 121 / 187 | 0 | 0 |
| CONE6 | 184 / 187 | 0 | 0 |
| CONE1 | 184 / 187 | 0 | 0 |

- `1241c8e7` から `6471f103` までの DIR_SEASON の差は 31 path（第三レビューの値と一致）。どれも VFX・Events の追加で、REF の入力ではない。
- 出力の差がある版は 0。**宣言した入力と出力は、採用から調査基準まで変わっていない。** これは Bake 結果が今も正しいことの証明ではない。
- 環境の差は Packages と ProjectSettings が 185 版、Unity の版が 71 版（2026-11-17 の取込み以降）。Unity は 6000.6.0f1 → 6000.6.9f1。Packages の差は `com.unity.pipeline`、`splines`、`multiplayer.center` の版と `visualeffectgraph` の追加で、URP と Core RP は 17.6.0 のまま。GraphicsSettings には 6.6.9 の保存で `m_DefaultLightBaker: 0` が加わった。**照明に効く可能性のある欄が、編集の意図なしに Unity の版の移行で増えている。** Git はこれを「変わった」とまでは答えるが、Bake 結果に効くかは答えない。
- 採用 commit は記録しなくても `git log -1 -- <出力の pathspec>` で `1241c8e7` が出る。ただし `1241c8e7` 自体が入力（GI フラグ、設定の割当、`.lighting` の追加）と出力を同じ commit に含む。**同じ commit の中で、出力がその入力の後に焼かれたかは Git では分からない。**

### 5.4 変更の種類ごと（Q3・Q4）

実在の `f8044a01 → 1241c8e7` では、7 Scene は全て入力側（`m_StaticEditorFlags`、`m_LightingSettings`）、出力 17 path、REF の入力（`.lighting` とその `.meta`）に分かれ、全宣言が候補にした。`f8044a01` 単独では 4 Scene が出力参照だけ（`m_LightingDataAsset`）の変更に分類された。

以下は合成（`6471f103` の上の scratch の commit。実際の履歴ではない）。

| 事例 | FILE | DIR_FINE / CONE6 / DIR_CELL / DIR_SEASON | CONE1 | 分かったこと |
|---|---|---|---|---|
| 宣言外（`unity/Assets/SampleGame/` の新ディレクトリ）に材質を足し、Scene から参照させる | 候補 | 候補 | 見逃し | Scene の変更で全宣言が気付く |
| 続けて、足した材質だけを変える | **見逃し** | **見逃し** | 見逃し | 参照の追加の後で宣言を直さないと、どの path の宣言も拾わない。REF だけが拾う |
| 同じことを `Seasons/Materials/` の中で行い、材質だけを変える | **見逃し** | 候補 | 見逃し | ディレクトリの宣言は、追加が宣言の中に置かれた時だけ拾う |
| 共有材質の削除 | 候補 | 候補 | 見逃し | 削除は tree の差に出る |
| 共有材質の移動（GUID と中身は同じ） | 候補 | 候補 | 見逃し | `-M100%` で R100 と分かる（blob を読まない）。Unity では参照が切れないので、path の宣言では過剰な候補になる |
| 共有材質の変更 | 候補 | 候補 | 見逃し | 共有材質は他の季節の照明にも届くが、この宣言は代表 Lighting だけを見る |
| 同じ Cell の VFX Scene の変更 | 当たらず | DIR_CELL・DIR_SEASON が過剰 | 当たらず | |
| Unity の版 | 当たらず | 当たらず | 当たらず | ENV だけが拾う |
| 出力 1 枚の欠落 / LightingData の差替え | 出力だけ | 出力だけ | 出力だけ | 役割を宣言しておけば、入力の変更と区別できる |
| Scene の `m_LightingDataAsset` の fileID だけの変更 | 出力だけ | 出力だけ | 当たらず | Scene の blob を読み、Unity の欄名を知って初めて分けられる |
| Scene の `m_StaticEditorFlags` の変更 | 候補 | 候補 | 見逃し | 同上で入力側 |

### 5.5 partial clone と sparse-checkout（Q5）

`--filter=blob:none --sparse` で clone し、cone を `Spring_Environment_4_2` の 1 ディレクトリにして `6471f103` を checkout した（実体の無い blob 15,314）。remote を到達不能にして、遅延取得が要る操作を失敗させた。

| 操作 | 結果 |
|---|---|
| `ls-tree -r`、`diff --name-status --no-renames`、`-M100%` の exact rename、変更の無い Scene の `diff` | 成功。blob を 1 件も取得しない |
| `diff --quiet`、差の無い宣言（FILE の 38 path、採用→基準） | 終了 0（差なし）。blob を取得しない |
| `diff --quiet`、差のある宣言（DIR_SEASON、採用→基準） | **失敗**（終了 128。差のある blob の遅延取得を要する）。`--no-textconv` を付けても同じ |
| 同じ差のある宣言を `diff --quiet --no-ext-diff`、または plumbing の `diff-tree --quiet -r` で | 終了 1（差あり）。blob を取得しない |
| 既定の `-M`（追加と削除がある範囲の rename 検出） | 失敗（blob が要る） |
| 変更のある Scene の `diff`（入力側か出力参照かの分類） | 失敗（blob が要る） |
| LFS pointer の中身（oid の SHA-256） | 失敗（pointer の blob が要る。1 件 131 bytes 程度） |

| 先に 1 回の fetch で取った物 | 未取得だった blob | 所要 | remote を切った後の操作 |
|---|---:|---:|---|
| sourceFiles の照合に要る、first-parent 211 版の 38 path（LFS は pointer） | 36 | 0.03 秒 | 照合は成功（187 版が全件一致） |
| `f8044a01 → 1241c8e7` の分類に要る、両 tree の `.meta` 全部と 38 path | 3,760 | 0.11 秒 | 分類は成功 |

- **porcelain の `git diff --quiet` は外部 diff を許すため、差がある時に中身を読みに行く。** 未取得の環境で版差を答えるには `--no-ext-diff` か `diff-tree` を使う。最初の run の記録（「`diff --quiet` は DIR_SEASON でも成功」）は、終了コードの読み違いによる誤りで、この再実行で直した。§5.3 の `adopted` は全 blob を持つ元の repo で流しているので、この差は判定に影響しない。
- 38 path の blob の合計は 142,245 bytes（LFS は pointer）。partial clone の `.git/objects` は 3.8 MB（元の repo は 40 MB）。
- **REF のような GUID の解決は、tree の全 `.meta` を読む。** 遅延取得に任せると 1 blob ずつの fetch になり、30 分で終わらなかった（§4）。まとめて取れば 0.1 秒。
- 手元の状態（cone の外の path を含む DIR_CELL の 80 path、`1241c8e7 → HEAD`）:

| 版の差 | 手元 | 件数 |
|---|---|---:|
| 同じ | 未取得（skip-worktree） | 51 |
| 追加 | 未取得（skip-worktree） | 12 |
| 同じ / 変更 / 追加 | 作業ツリー一致 | 13 |
| 同じ | 未 commit の変更 | 2 |
| 同じ | 作業ツリーで削除（未 commit） | 1 |
| 同じ | 未追跡 | 1 |

- **未取得の path も、版の差（同じ・追加・変更・削除）は tree だけで答えた。** 未取得・未 commit の変更・作業ツリーでの削除・未追跡は、`ls-files -t` と `status` で区別できた。
- cone の外の未取得の path（`DemoCellLit.mat`）に手で file を置くと、git は skip-worktree を外し、その path を「未 commit の変更」と報告した。手で置いた file は「未取得」に紛れない。
- `status` は未 commit の変更の中身が base と同じかを答えない（`dirty` は内容の同一性ではない）。

### 5.6 Content manifest の sourceFiles（Q6）

- `ContentTransportManifest.sourceFiles` は `Assets/...` の path と SHA-256 の組で、`ContentSourceHashes` が file と `.meta` の bytes の SHA-256 を取る。38 path は `.gitattributes` で 29 件が `eol=lf`、9 件が LFS、LightingData.asset は `-text` で、どの OS でも作業ツリーの bytes が blob（LFS は実体）と同じになる。**LFS の file の SHA-256 は pointer の oid と同じなので、LFS の実体を取得せずに照合できる。**
- 実 Build の manifest は repo に無い。`1241c8e7` の tree から作った**合成の** sourceFiles 38 件では、2026-09-12 以降の first-parent 211 版のうち 187 版が全件一致し（`1241c8e7` 以降の全版）、1 件を書き換えた版は一致 0、最も近い版の不一致 1 件と出た。211 版の走査は約 4 秒（Windows の再実行では約 14 秒）。
- **この一致は「記録した path の内容が同じ候補の列挙」であり、Build した commit の特定ではない。** 187 版はどれも 38 path が同じなので区別できない。`sourceFiles` の外の source、環境（Unity・Packages・ProjectSettings）、未 commit の差分、採用時の生成の根拠も区別しない。部分一致（不一致が少ない版）は候補にもしない。空の `sourceFiles` は全 commit に一致するので、`match-manifest` は照合を拒否する。
- `transport.json` は `unityVersion` を持つ。Packages の版は持たない。

## 6. 分類と責務（Q7）

### 6.1 Git だけで判定できるもの

| 事項 | 根拠 |
|---|---|
| 宣言した path の追加・削除・変更（採用 commit → 対象の版） | §5.1、§5.3。tree の oid の比較で、blob を読まない |
| 未取得の path の版差（sparse-checkout、blob:none） | §5.5。`diff --quiet` は `--no-ext-diff` を付けるか `diff-tree` を使う |
| 手元の状態の区別（未取得・未 commit の変更・作業ツリーでの削除・未追跡・手で置いた file） | §5.5 |
| GUID と中身が同じ移動（exact rename） | §5.4、§5.5 |
| LFS の file の内容の差（pointer の blob oid） | §5.5。LFS の実体は不要 |
| 出力 path の欠落・差替え（役割を宣言した場合） | §5.4 |
| 採用 commit（出力 path を最後に変えた commit） | §5.3。ただし下の制約 |
| Unity の版・Packages・ProjectSettings の「変わった」 | §5.2、§5.3。path を ENV として宣言した場合 |

### 6.2 追加の情報が要るもの

| 事項 | 要る物 |
|---|---|
| どの path が入力か（7 Scene を一緒に焼き、VFX・Events・Whitebox を含めない） | 制作者の宣言。Git は導けない |
| 宣言の外に新しい参照が足された後の変更 | 宣言の保守、または参照の抽出（REF の様な GUID 解決や Unity の依存 API）。§5.4 で全 path 宣言が見逃した |
| io Scene の変更が入力側か出力参照だけか | Scene の blob と、Unity の欄名の知識（`sceneOutputKeys`）。欄の一覧は S1 で確かめる |
| 一般の rename 検出 | blob |
| Content と、記録対象の内容が一致する commit の候補の列挙 | 既存の sourceFiles と、38 path の小さな blob（§5.6）。候補は絞れても 1 版には決まらない。Build した commit の特定に独自の記録が要るかは、実 manifest と用途による |
| Unity の Editor の実際の版 | Git の ProjectVersion は project の設定で、焼いた Editor の版ではない。Content の `unityVersion` は Build 側の記録 |

### 6.3 判定不能なもの

- 環境の変更（Unity 6000.6.0f1 → 6000.6.9f1、`m_DefaultLightBaker` の追加、Packages の版）が Bake 結果に効くか。
- built-in の mesh と repo 外の shader 等（REF で repo 外の 6 GUID）の中身の差。Unity の版と lock の版で代用するしかない。
- 出力が、同じ commit に入った入力の後に焼かれたか（`1241c8e7` は入力と出力を同じ commit に含む）。
- native の未知の依存、GPU・driver・seed、Git の外の入力（DCC 原本）、未 commit の編集の中身が採用時と同じか。
- Bake 結果の正しさと品質。

### 6.4 過剰判定・見逃し・判定不能のまとめ

| 宣言 | 過剰判定（採用から 187 版） | 確認できた見逃し | 判定不能 |
|---|---|---|---|
| FILE | 0 | 実在 0。合成で、宣言の外へ足した参照の後の変更（§5.4） | 環境 |
| DIR_FINE | 121（VFX・Events の兄弟の `.meta`、`Spring_Cell_4_2.asset`・`Season_Spring.asset` の SceneResource） | 実在 0。合成で、宣言の外のディレクトリ | 環境 |
| DIR_CELL / DIR_SEASON | 121（VFX・Events の追加） | 同上 | 環境 |
| CONE6 / CONE1 | 184（repo ルートの file など） | CONE1 は入力の大半を含まない | 環境 |

実在の履歴の見逃し 0 は、REF が 10 資産しか持たない fixture での値であり、見逃しが無いことの証明ではない。

### 6.5 委譲できる責務と残る責務

| 責務 | 委譲先 | 残るもの |
|---|---|---|
| 入力・出力の版の識別と比較 | Git の tree（blob を読まない） | 宣言そのもの |
| 採用の記録 | 採用 commit（PR のレビューを含む）。出力 path の最後の commit で導ける | 入力と出力を同じ commit に入れた時の順序 |
| 部分作業環境での版の照合 | Git（sparse-checkout、partial clone）。未取得は不明ではない | 未 commit の中身の同一性 |
| Content と制作の版の対応（内容が一致する候補の列挙） | 既存 `sourceFiles` と Git の照合（§5.6）。比較のために A0 §8 の digest の対応表を別に配る必要は無い候補 | Build した commit の特定、sourceFiles の外の source と環境の区別、実 manifest での確認（§7） |
| 出力組の欠落・差替えの検出 | Git の path の差（役割の宣言があれば） | 出力組の構造の整合（参照と LightingData の対応）は S1 |
| 入力の宣言と保守、参照抽出 | なし | **Bake Pipeline または Game に残る** |
| io Scene の欄の分類 | なし | **Unity の知識。Bake Pipeline か Game に残る** |
| 環境の差を候補にする方針 | なし | **残る。** 版差を一律に候補にすると、2026-09-26 以降の 185 版が全部候補になる |
| 生成の実行・検査・品質・Git の外の入力 | なし | **残る**（S2 の範囲外） |

**案 C との関係。** この結果は、版の比較・部分環境での照合・Content と内容が一致する版の候補の列挙を、独自の記録なしに Git と既存の `sourceFiles` へ委譲できる見込みを示す。一方、入力の宣言と保守、Scene の欄の分類、環境の方針、生成の起動・検査・採用・受取の操作は残る。S2 だけで案 C の採否は決めない（再レビューの指示どおり）。Git を Framework の必須依存にする提案でもない。

## 7. S1 で追加確認すべき事項

1. 同じ入力で 2 回焼いた時、7 Scene のどの欄が変わるか。`sceneOutputKeys` の一覧（§2）が足りるか、2 回目の Scene 差分が 0 か。
2. 保存 hook が `Spring_Cell_x_2.asset` 等の、宣言の外の path へ書くか。書くなら出力の宣言か「許す書込み」として扱いを決める。
3. 6000.6.9f1 で `1241c8e7` の入力から焼いた出力が、`1241c8e7` の出力と bytes で一致するか。§6.3 の「環境の差が効くか」を 1 例だけでも測る。
4. Unity の `GetDependencies`（7 Scene、再帰）が、REF の 10 資産と repo 外の 6 GUID の他に何を返すか。
5. Bake の時に開いた Scene の集合だけが入力になるか（VFX・Events の Scene を開いたまま焼いた時に出力が変わるか）。
6. LightingData と 7 Scene の参照の対応（fileID の入替え）。§10.1 の 1 root の置換の可否の材料。

S1 とは別に、Unity なしで手元で流せる確認: 調査者の手元に残る実 Build の `transport.json`（A0 §3.2 の `spring-full`）に `match-manifest` を当て、内容が一致する候補が何版に絞れるか、一致が無ければどの path が合わないかを見る（候補は Build した commit の特定ではない。部分一致は採用の証明にしない）（`python3 -I tools/Research/BakeS2/bake_s2_git_probe.py match-manifest <transport.json> --first-parent-of <base> --since 2026-09-12T00:00:00+09:00 --only-prefix Assets/SampleGame/InGame/InGameSession/Seasons/`）。
