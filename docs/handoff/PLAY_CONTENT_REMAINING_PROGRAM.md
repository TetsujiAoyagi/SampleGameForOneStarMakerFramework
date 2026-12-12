# 要求時の Content 解決と Editor Play の入口: 残りの行と入力（program の後継の提案）

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に `slice` の HANDOFF を切る）
- status: **提案**（2026-12-12。owner 未裁定。採るか、採らずに親の program の期限を延ばすかは owner が決める。決める事は §5）
- 親: [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)（期限 2026-12-31）。この文書は、親の §8 のうち終わっていない行と、後続へ送られた入力と、§10 の U11 の置き場の案である。親の §1〜§7・§9・§11 は写していない
- 台帳: [PLAY_CONTENT_REMAINING_INPUTS.md](PLAY_CONTENT_REMAINING_INPUTS.md)（親の「移送した入力」と U11 の原文）
- 調査の base: `1005965f`（`develop` の head、2026-12-12）。行・入力・U11 の文と、§3・§4 の「確かめた事」は全てこの base で読んだ。test と Unity は走らせていない
- implementation head commit: 該当なし（program）
- risk: 各スライスで決める（§2 の表の risk の欄）
- owner: root（依頼者）
- created: 2026-12-12
- expires: 2027-02-28（案。owner が決める。S5 の program の期限に合わせた）、または §2 の各スライスの HANDOFF へ取り込まれた時点
- harvest to: 親の program と同じ（Architecture の 18 章 §4、35 章、04 章 §4.6〜§4.8、13 章、20 章 §1・§6、`README.md`「試す」）。この文書と台帳に恒久の契約は書かない。各スライスが Phase D で harvest する
- 関連: [EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md)（S5 の行の正。付録が S5 への入力の「元の箇所」を指す。その箇所は台帳 §A へ移った）、[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md)（§6.3 が U11 の項を、§9.3 が S5 の項を指す）、[VERIFICATION_LAYERS_PROGRAM.md](VERIFICATION_LAYERS_PROGRAM.md)（§4.2 の行の置き場の候補）

## 1. 役割と規則

親の program は 2026-12-31 が期限で、親の §12 は「全スライスの Phase D が終わるか owner が打ち切った時点で、恒久的な物を harvest 先へ移し、本書を削除する」と書く。終わっていない行は 10 行ある。この文書は、親を期限で閉じる場合に残りを運ぶ先の案である。

- **移した物。** 親の §8 の終わっていない 9 行（§2）。親の §8 の「〜から移送した入力」とその後ろの 5 項目の 130 行（台帳 §A）。親の §10 の U11 の 67 項目（台帳 §B）。
- **文は変えていない。** 行と入力は親の行をそのまま移した。U11 は、1 行に 67 項目が並んでいた物を 1 項目 1 行に分けただけで、字は同じである。
- **消した文は無い。** §3 と §4 で「閉じた項」「捨てる案」とした物も、文は台帳に残っている。消すのは owner が決めた後である。
- **親に残した物。** §1〜§7、§8 の終わった行と S4-3d-2 の行、§8 の「並行」と「外部依存の gate」、§9、§10 の U1〜U10 と R2 の中優先の行き先、§11、§12。移した行と節の場所には、この文書か台帳への pointer を置いた。
- **分けは提案である。** §3 と §4 の分けと受け手は、原文と base の code・文書を読んだ担当の案で、owner の決定ではない。owner は異論のある項だけを見ればよい。
- **原文の読み方。** 移した文の中の「上の行」「下の」「§5.3」「§9.1」「§10」は、断りが無ければ親の program の節を指す。名指しされた行が §2 にある時は、この文書の行を指す。
- **新しい入力の書き先（この提案を採った後）。** 各スライスの Phase D は、「〜から移送した入力」の束を台帳 §A の末尾に、所有の無い項目を台帳 §B の末尾に足す。行が終わった時は、§2 の行を HANDOFF への link か完了の記録に替える（親の §12 と同じ）。

## 2. 残りの行

親の §8 の表から移した。列は親と同じで、行の文は変えていない。

| 順 | スライス（HANDOFF 名の候補） | 答える問い | 上位の問い | risk | gate（次へ進む最低条件） |
|---|---|---|---|---|---|
| S4-3b-2 | 別の PC からの取得（HANDOFF 名は着手の時に決める。S4-3b の A1 が足し、owner が 2026-11-29 に承認） | 別の PC で build・publish した base を LAN の取得元から取得して手元の上書きを重ねた時の答え（Editor）と、実の 2 台の間の LAN で S4-3b の契約が成り立つか | Q2、Q3 | normal | 開始条件は別の PC の用意（owner は 2026-11-28 に当面用意できないと決めた）。S4-3b の merge の後。OSM が LAN の HTTP の server を配るかもこの行が決める。中身は「S4-2 から移送した入力」と「S4-0 の A1 が振り分けた入力」と「S4-3b から移送した入力」と「S4-3c から移送した入力」の該当の項目を正とする。実機の検証は §9.1 の基盤の上に case を足す。HTTP の取得元から単位を取ること（「S4-4b-1 から移送した入力」の S4-4b-2 の (7)。2026-12-04 に S4-4b-2 の A1 が移した）と、「S4-4b-3 から移送した入力」の S4-3b-2 の項もこの行が受ける |
| S4-3b-3 | 互換の方針（同） | 受け入れ版 `SupportedUnityVersion` の literal と transport の protocol の版を、Unity の更新と別の機械の content に対してどう扱うか、CI で build した Player の入力の指紋が改行の違いで食い違わないようにできるか | Q3 | normal | S4-3b の merge の後（直列の既定。触る file は S4-3b と重ならないので、owner が並行にしてよい）。改行は、この PC の `core.autocrlf` の違う 2 つの checkout で確かめる。中身は「Unity 6000.6.9f1 への更新から移送した入力」と「S4-2 から移送した入力」の該当の項目を正とする |
| S4-3d-3 | 記録の無い base の上書きの計画（同） | 閉包の記録の無い base（欄なし・版 0・未対応・壊れている）で、欠けた root が base にあるかを manifest の `index` から見分け、手元で足した root の宣言と、記録に無い root の依存だけが手元に無い場合を計画が見分けられるか | Q3、Q5 | normal（作り直せない理由の public の enum に値を足すなら high） | 上書きの計画の側だけを触るので S4-3d に依らない。置く時期は owner が決める（閉包の記録が manifest の上限を超える規模の扱い（実データの集計の後）と一緒にするかを含む）。中身は「S3-4a から移送した入力」「S3-4b から移送した入力」の該当の項目を正とする |
| S4-4b-10 | 単位の並列の取得（HANDOFF 名は着手の時に決める。2026-12-07 に S4-4b-6 の A1 が S4-4b-6 の行から分けた） | 互いに独立な単位の取得を並列にし、上書きのある起動で残りの base の単位を待つ起動の段の待ち（「S4-4b-4 から移送した入力」の S4-4b-6 の項）と、先読みが済む前の要求の待ちを縮められるか。走っている先読みの仕事を要求で止める形もこの行が決める | Q2、Q4 | high | S4-3b-2（HTTP の取得元）の後、または単位の数の多い宣言を製品の既定にする時。入力は S4-4b-6 の供給の記録（列の待ちと取得の所要）。手元の directory の SampleGame の数値で方式を決めない **2026-12-10（owner が承認）:** cache root の lock を取得元の読みの間握らない形（予約と公開の短い区間へ狭める）と、それに伴う staging の生存の保護の作り直しは、独立のスライス S4-3c-5（[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md) §6.1 の 4 行目）が持つ。この行は S4-3c-5 の後に始める（2026-12-09 には、この行の前提として受け取るとしていた）。**S4-3c-5 は 2026-12-11 に完了した（PR #260）:** 同じ identity の合流の待ちに上限が無いこと、先読みの予約が要求の容量を塞ぐ時の失敗の意味（`CapacityHolders` の `Speculative` で分けられる）ほかは「S4-3c-5 から移送した入力」の S4-4b-10 の項がこの行の入力 |
| S4-4b-11 | 追加の待ちの短縮（HANDOFF 名は着手の時に決める。2026-12-07 に S4-4b-6 の A1 が S4-4b-6 の行から分けた） | 発行中の native の load と単位の登録を重ねる（または先読みで遊びを止めない時点に登録する）ことで、追加の待ちと、その間の新しい load の停止を縮められるか | Q2、Q4 | high | native の load と登録の重なりの振る舞いを測るスパイクを先に置く（13 章「まだ保証しないこと」の load の途中の登録）。入力は S4-4b-6 の供給の記録（追加の待ちと区間の所要） |
| S4-4d | Content の reset と Scene の統合の crash（HANDOFF 名は着手の時に決める。2026-12-03 に S4-4b の A1 が「S4-3c から移送した入力」の登録の寿命の項から置いた） | Play に入った直後（初回 Scene の統合の間）の domain reload で、Unity の Content の reset（`ContentLoadManagerResetHandler`）が登録の解除を呼んで native で crash する窓はどこまでか。Framework が防げるか | Q4 | normal | 開始条件なし（優先度は低い。今は S4-4b の前提にしない。S4-4b の A1 の設計が新しい reload・終了の時の競合（複数の層の登録の途中の reload、install の途中の reload）を作る時は、S4-4b の A1 が S4-4d を前提に戻すかを評価し直す）。中身は「S4-3c から移送した入力」の登録の寿命の項を正とする。Unity 7（CoreCLR）での再観測は移行の gate に残す。S4-4b-2 の A1 の評価（2026-12-04）: 前提に戻さない（新しい窓は thread pool の取得の途中の reload だけで、Domain Reload 有効の Play と Play の中の compile の時にしか起きず、S4-4b-2 の成立の範囲の外。追加の native の登録は main thread の同期の区間で reload が割り込まず、取得の途中の Play の停止は S4-4b-2 が閉じた）。この行の入力に足す: 単位の取得の途中の domain reload と、Play の途中に足した単位の層を含む解除が reload の窓で crash するか |
| S4-5 | 上書きを Android・iOS の Player に載せる（HANDOFF 名は A1 で決める） | Windows 以外の target の Player に上書きを載せられるか。target の固定（transport manifest、cache、起動の `StandaloneWindows64-Player`）を解くことと、実機への転送 | Q2 | high | S4-2 の後で、着手の時期は owner が決める |
| S5 | **別の program [EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md) が正**（2026-12-12、owner が採用。この行は pointer） | Play ボタンだけで説明可能な Editor Play を、SampleGame の作者ではなく OSM の利用者に対して始められるか。スライスは S5-a〜S5-e | Q5、§4.3 | スライスごと（S5-d だけ `high`） | この行の元の gate（GameView からも観測可、手動 checkout と自動 checkout が同じ policy、SampleGame の streaming case を最後に接続し共通 core を書き換えずに済む）と §4.3 の必須条件は、S5 の program の §5「上位の S5 の行の完了」の表でスライスへ対応付けた。全部が揃った時に、この行の完了を判定する。**要求の変更（owner の決定 D-2、2026-12-12）:** 元の目的語「任意の Workset checkout」は S5 で作らない。Workset と SVN の実装は対象外とし、VCS は任意の adapter として hook の例を git で 1 本作る（S5-e）。手動と自動の checkout が同じ policy で動く事、pin を書いてから依頼を書く順、core が VCS を知らない事は残す。**元の入力の行き先:** この行に積まれた S3-4b・S4-3c・cache の戦略からの入力と、「移送した入力」の各節の S5 の項は、S5 の program の付録「上位の program から S5 へ送られた入力の行き先」で S5-a〜S5-e と §7 D-2 へ振り分けた。中身は元の箇所を正とする。**S5 の program に入れない入力（片付け）:** (1) 未保存の asset の検出の境界の実 Editor の test（S3-4b からの入力 (3)、§9.1 の該当の行）は、所有するスライスを持たない。拾う条件: Play の入口の保存の段（未保存の asset の検出と確認）を触るスライスの A1 が、開始の時に取り込むかを決める。(2) 判定の単体の欠けた場合（S0-d）、PlayMode テストの record が `StartupFailed` になる事（S0-c）、`EditorSnapshotSceneSource.cs` の I/O の分け方（S3-3）、利用の順を Play の外で進める事（S4-3c-3 (2)）、SampleGame の実データでの索引の大きさ（S2-3）、経路 Built が `CheckEmptyLowerLayer` を呼ばない事（S0-c）は、元の箇所に書いた条件のまま残す（条件付きの項は条件が来た時に、その条件の領域を触るスライスの A1 が拾う） |
| R-1 | Runtime の content directory の読み口（HANDOFF 名は A1 で決める。2026-11-22 に owner が S3-4b の後続として足した。他の行との順序は決めていない） | directory の Play で、同じ object の entry を 2 回目に load すると失敗する事例の再現の条件と原因を特定し、直せるか | Q4 | normal | **CP4（S3-4b の Phase B の観測、C' が後続の入力とした）:** 検証 Play（1 回の Play の ledger、`Title` から起動）の中で、`AddScene("Result")`・`AddScene("HomeScene")` の後に `AddScene("Spring_Cell_0_0")` と `AddScene("Season_Spring")` が `ContentDirectoryException: Content object load failed.` で失敗した。内側は Unity の `ObjectLoadOperation<Object> … is being awaited multiple times`、対象は `InGameSession` の付随 asset `DemoCellLit.mat`、場所は `UnityContentDirectoryBackend.LoadObjectAsync` の `loadable.LoadAsync()`。新しい Play（経路 Built）で `InGameSession` → `Season_Spring` → `Spring_Cell_0_0` の順に要求した時は全て成功した。再現の条件と原因は確かめていない。場所は `Runtime/BuildContent` で、上書きの有無に依らない。最初の作業は最小の再現 |

- **S4-3d-2 は親に残した。** Draft の PR #273 が作業中で、親の表のその 1 行を書き換えている。行を動かすと衝突するので触っていない。
- **行の「（同）」の読み方。** S4-3b-3 の「（同）」は、1 つ上の S4-3b-2 の行の括弧を指す。S4-3d-3 の「（同）」は、親の表で 1 つ上だった S4-3d-2 の行の括弧（「HANDOFF 名は着手の時に決める。S4-3d の A1 が足し」で始まる）を指す。その行は親にある。
- **S4-4d の保留は `develop` にまだ無い。** Draft の PR #276 は、owner が 2026-12-12 に S4-4d を保留と決めたと書き、親の行に 1 文を足している。その PR の本文は「マージする予定はありません」と書く。上の行は `develop` の文のままで、保留の 1 文は入っていない。
- **S5 の行は pointer である。** 行の「元の箇所」と、片付けの (1)(2) が「元の箇所に書いた条件のまま残す」とした項は、台帳 §A にある（§3.1）。

## 3. 「移送した入力」の置き場

親の §8 の「〜から移送した入力」は、送り元のスライスごとの束で、束の中に宛先ごとの項がある。束の中の項は互いを「上の」「下の」で指し、閉じた項の中に残る項の出どころが書かれている所もある（例: 「S4-4b-1」の S4-4b-2 の項の (7) は S4-3b-2 の入力）。そのため束は崩さず、全部を台帳 §A へ移した。この節は、宛先から引けるように並べ直した索引である。場所は親の行と同じ書き方（束の名前と項の見出し）で示す。束の名前の「から移送した入力」は略す。

### 3.1 残りの行の入力

| 行 | 台帳 §A の中の場所 |
|---|---|
| S4-3b-2 | 行が名指しする束は「S4-2」「S4-0 の A1 が振り分けた入力」「S4-3b」「S4-3c」。項は、「S4-3b」の S4-3b-2 の項、「S4-3c」の S4-3b-2 の項、「S4-4b-1」の S4-4b-2 の項の (7)、「S4-4b-2」「S4-4b-3」「S4-4b-4」の S4-3b-2 の項、「S4-4b-6」の S4-3b-2・S4-5 の項 |
| S4-3b-3 | 行が名指しする束は「Unity 6000.6.9f1 への更新」と「S4-2」 |
| S4-3d-3 | 行が名指しする束は「S3-4a」と「S3-4b」。項は「S4-4b-1」の S4-3d-3 の項 |
| S4-4b-10 | 「S4-4b-4」の S4-4b-6 の項（この行へ移したと書いてある）、「S4-4b-6」「S4-4b-8」「S4-3c-5」の S4-4b-10 の項 |
| S4-4b-11 | 「S4-4b-6」の S4-4b-11 の項 |
| S4-4d | 「S4-3c」の「Content Directory の登録の寿命を次に触る行」の項（行が正とする）、「S4-4b-2」「S4-4b-4」「S4-4b-6」の S4-4d の項、「S4-4b-3」の「S4-4b-6・S4-4d・S4-3c-2・S5」の項 |
| S4-5 | 「S4-0 の A1 が振り分けた入力」の S4-5 の項、「S4-4b-3」「S4-4b-7」「S4-4b-8」「S4-4b-9」「S4-3c-3」「S4-3c-4」の S4-5 の項、「S4-4b-6」の S4-3b-2・S4-5 の項 |
| S5 | 振り分けは [EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md) の付録が正で、原文はここにある。項は「S4-3c」「S4-3d」「S4-3c-2」「S4-3c-3」「S4-3c-5」の S5 の項と、「S4-4b-3」の「S4-4b-6・S4-4d・S4-3c-2・S5」の項。古い束は「S0-a」「S0-c」「S0-d」「S2-3」「S3-1」「S3-3」「S3-4a」「S3-4b」の S5 の部分と、「S4-2」の「S5-1（owner の仮の置き場）」。片付けの (2) が残すと書いた項は「S0-c」「S0-d」「S2-3」「S3-3」「S4-3c-3」の中にある |
| R-1 | 行そのものに観測（CP4）が書いてある。送り元は「S3-4b」で、束の先頭が、owner が振り分けた後続は R-1 の行に書いたと言う。束の中に、見出しがこの行あての項は無い |

### 3.2 行の無い入力

束の中で、宛先が行ではない項である。「分け」は §4 と同じ語を使う。

| 束と項 | 分けの案 | 受け手・拾う条件 |
|---|---|---|
| 「S4-3b」の「取得元ができた後の調査記録（G19）」 | 既にある行へ付ける | S4-3b-2（実の network で HTTP の取得元を扱う行。照会ごとの接続と thread pool の話） |
| 「S4-3c」の「大きな遠い取得を扱う S4-4 側の行」（取消の粒度） | 条件付きで残す | 原文の条件のまま。大きな遠い取得を扱う行は今は無い。S4-3b-2 の A1 が実の network で当たるかを見る |
| 「S4-3c」の「次に `ContentAcquireLauncher` を触る行」 | 既にある行へ付ける | S5-b の A1。S5 の program の停止規則が、同じ file を S5-b に掛かると書く |
| 「S4-3c」の「Unity 7（CoreCLR）への移行を扱う行」 | 条件付きで残す | 原文の条件のまま（Unity 7 への移行を始める時）。Draft の PR #276 は S4-4d も同じ時に見る候補と書く |
| 「S4-3c」の「Harness と test の保守」、「S4-4b-3」の「U11 の (ae) に重なる物」、「S4-4b-8」の「判定 C と証拠の運用」 | 行を作る | §4.2 の行の入力 |
| 「S4-4b-1」の「`BUILDSYSTEM_STANDALONE_ENTRY.md` の再開」 | 既にある文書へ付ける | その文書の再開の入力。その文書は期限が過ぎていて、延長か廃止かの提案が Draft の PR #275 にある |
| 「S4-4b-1」の「次に `ContentPinFile` を触る行」 | 既にある行へ付ける | S5-e。S5 の program の付録が既に振り分けている |
| 「S4-4b-1」の「3 つの行の通しの scenario を次に走らせる行」（T2） | 条件付きで残す | 原文の条件のまま。owner は 2026-12-02 に、再現性が要る時は barrier を使う方針でよいとした（原文） |
| 「S4-4b-1」の「workflow の文書」 | 条件付きで残す | workflow の文書を次に直す時。Draft の PR #274 と #277 が workflow の文書を直しているが、この項を取り込んだかは見ていない |
| 「S4-4b-3」の「次に判定 C で誤った実装の patch の検査と Play の record を使う行」 | 条件付きで残す | (2) だけが残る（次に enum の順序を動かす M を持つ行）。他は原文が満たしたと書く |
| 「S4-4b-7」の「次に判定 C で実機の case と誤った実装の patch の検査を使う行」、「S4-4b-6」の「判定 C と証拠の運用」 | 閉じた項 | 原文が、後のスライスが判定 C の手順に取り込んだと書く |
| 「S4-4b-8」の「次に実機の case で SampleGame の probe・driver を使う行」 | 条件付きで残す | 原文の条件のまま。(1) は `.gitattributes` に 1 行足せば済むと原文が書く |
| 「S4-4b-9」の「次に実機の case で content の build の process と graphics を使う行」 | 条件付きで残す | 原文の条件のまま |
| 「S4-3c-4」「S4-3c-5」の「全回帰ゲートを流す行」（終了コード 2） | 作業中の PR がある | Draft の PR #277 が、終了コード 2 の読みと描画の条件の既定を扱っている |
| 「S4-3c-2」「S4-3c-3」「S4-3c-4」「S4-3c-5」の「未確認のまま残した事項」 | 条件付きで残す | 測っていない範囲の記録。複数の process と同じ cache root の話は §4.4 の (ab)(al)(be)(bl) と同じ条件 |
| 末尾の「「差分は責務マップの file だけ」という受け入れ条件の書き方」「全 EditMode 回帰の受け入れ条件の書き方」 | 条件付きで残す | A1 の書き方の教訓。workflow の文書に同じ規則が在るかは、語の検索までしか見ていない |
| 末尾の「BuildSystem 側の入力」 | 条件付きで残す | 他の Unity が同時に動く時の build の test の失敗の記録。S5-0 が移動の再試行を入れた後に残る分は見ていない |
| 末尾の「誤った合格を除外する」 | 残す | §2 の全ての行の A1 が読む規則 |

### 3.3 閉じた項（履歴）

宛先の行が終わっている項と、U11 への pointer だけの項である。台帳に残っているが、残りの行の入力ではない。

- 終わった行あての項（29 項）: 「S4-3b」の S4-3c・S4-3d・S4-4 の項、「S4-3c」の S4-3c-2・S4-3d・S4-4b の項、「S4-3d」の S4-3c-2 の項、「S4-4b-1」の S4-4b-2・S4-3c-2 の項、「S4-4b-2」の S4-4b-3・S4-4b-4・S4-4b-5・S4-3c-2 の項、「S4-4b-3」の S4-4b-7・S4-4b-5・S4-4b-4 の項、「S4-4b-4」の S4-4b-8・S4-4b-6・S4-4b-7・S4-3c-2 の項、「S4-4b-7」の S4-4b-5 の項、「S4-4b-5」の S4-4b-9・S4-4b-6・S4-4b-8 の項、「S4-4b-6」の S4-3c-2 の項、「S4-3c-2」の S4-3c-3 の項と lock を狭める行の項、「S4-3c-3」の S4-3c-4 の項と lock を狭める行の項。
- 「U11 へ」とだけ書く項（8 項）: 「S4-4b-7」「S4-4b-5」「S4-4b-6」「S4-4b-8」「S4-4b-9」「S4-3c-3」「S4-3c-4」「S4-3c-5」。
- **注意。** 終わった行あての項の中身が、その行で全部閉じたかは 1 件ずつは確かめていない。各束の先頭の「〜が閉じた入力」の文と、項の見出しの「〜が閉じた」の記録を読んだだけである。「S4-4b-1」の S4-4b-2 の項の (7) のように、後で別の行へ移された部分は §3.1 に入れた。

### 3.4 古い 1 行の束

「S0-a」から「S4-3a」までの 23 束は、1 束が 1 行で、閉じた部分と残る部分が同じ行に混ざっている。文ごとの判定はしていない。残る部分への入口は 3 つある。

- S4 あての部分は、「S4-0 の A1 が振り分けた入力」が S4-0〜S4-5 へ振り分けた。残りの行に掛かるのは、その S4-3 の項（S4-3b-2 と S4-3b-3 が名指しする）と S4-5 の項である。
- S5 あての部分は、S5 の program の付録が S5-a〜S5-e と片付けへ振り分けた。
- S4-3d-3 は「S3-4a」と「S3-4b」を名指しする。

S0〜S3 あての部分は、宛先のスライスが全て終わっている。

## 4. 所有の無い項目（U11）の振り分けの案

親の U11 は「要る時に owner が §8 に行を置く」と書き、67 項目を 1 行に持っていた。1 項目ずつ原文を読み、次の 5 つに分けた。原文は台帳 §B にある。

| 分け | 数 | 項 |
|---|---|---|
| 行を作る（§4.2） | 10 | (p)(q)(r)(s)(ae)(af)(ag)(aq)(ar)(az) |
| 既にある行へ付ける（§4.3） | 16 | (g)(l)(m)(n)(u)(x)(y)(ad)(ak)(an)(ao)(ap)(as)(aw)(ay)(bj) |
| 条件付きで残す（§4.4） | 35 | (a)(b)(c)(e)(f)(i)(j)(k)(v)(w)(z)(aa)(ab)(ac)(ah)(ai)(aj)(al)(am)(at)(ax)(ba)(bb)(bc)(bd)(be)(bf)(bg)(bh)(bi)(bk)(bl)(bm)(bn)(bo) |
| 捨てる（§4.5） | 5 | (d)(h)(o)(au)(av) |
| 閉じ済み | 1 | (t)。原文が、S4-3c-2 が 2026-12-09 に閉じたと書く |

### 4.1 「確かめた事」の欄の読み方

- 「code」は、base の code を読んで、原文の事実が今も在ると確かめた事を指す。test と Unity は走らせていない。
- 「文書」は、名指しした文書の今の文を読んで確かめた事を指す。
- 欄が空の項は、原文を読んだだけである。

### 4.2 行を作る案: 実機の検証の基盤と、その上の test の運用の保守

| 項 | 中身 | 確かめた事 |
|---|---|---|
| (p) | `run-tests.ps1` の終了の待ちに期限を入れるか、子の Unity を基盤が止められるようにするか | |
| (q) | 検証用の checkout の、人や任意の git の process との排他 | |
| (r) | 隔離された checkout の回復を基盤が行う | |
| (s) | Player の process を基盤が起動・監視する | |
| (ae) | 基盤が外から止めた Unity の終了を、`case-end` が自然終了と区別しない | 文書: 台帳 §A の「S4-4b-3」と「S4-4b-8」の項も同じ事を書く |
| (af) | offline test の `ac-i1-d` が利用者の実の store root を比べるので、他の session と干渉する | |
| (ag) | 全 EditMode 回帰の後に `DeveloperVariantSettings.asset` が残り、次の driver の事前の確認が止まる | code: `tools/` の s43a〜s43d の driver が事前の確認でこの file を見る |
| (aq) | 同じ PC で Unity の test の process を 2 つ走らせると、fixture が `RevisionProcessLease` で干渉する | |
| (ar) | `Start-Process` で切り離した driver と runner の終了コードが取れない | |
| (az) | Unity の Search の起動時の索引が Play の区間に例外を出す。driver が設定 file を書いて止めている | code: `tools/` の s44b5・s44b6・s44b8 の 3 本の driver が同じ設定 file を書く |

- **理由。** 10 項目とも、実機の検証の基盤か、その上の test の運用の話である。同じ形が複数のスライスの判定 C に出ている（(ae) は S4-3c・S4-4b-3・S4-4b-8 の記録、(az) は driver 3 本、(aq) は S4-4b-4 の全回帰の失敗 1 件）。行が無い間は、スライスごとに避け方を書き直す費用が続く。
- **置き場の案。** この文書の §2 に 1 行を足す（製品の code を触らないので risk は normal の見込み）。別の案は [VERIFICATION_LAYERS_PROGRAM.md](VERIFICATION_LAYERS_PROGRAM.md) の R1（Unity の run の固定費）の隣である。その program の §6.1 のスライス列に、scenario の基盤の保守は入っていない。
- **開始の条件の案。** 次に実機の case を使うスライスの A1 の前。時期は owner が決める。
- **一緒に見る入力。** §3.2 の「行を作る」の 3 項。(ax)（probe の log の記録器と driver の key の文字列）と (v)（s43a の driver が応答を失った時に止まらない）は §4.4 に置いたが、この行を作るなら範囲に入れるかを A1 が決める。
- **関わる作業中の PR。** Draft の #277（全回帰ゲートの終了コード 2 の読み）と #274（外部実装レビューの時期）。どちらも workflow と Harness の文書を直す。

### 4.3 既にある行へ付ける案

受け手の行か文書が既に在る項である。取り込むかは、受け手の A1 が決める。

| 項 | 中身 | 受け手の案 | 根拠・確かめた事 |
|---|---|---|---|
| (g) | `BeforeSceneLoad` の失敗の後の通知が hook の経路を通らず、receipt の書き込みが投げると例外が外へ出る | [RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md](RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md) の再開の入力 | 同じ起動の code を扱う。その文書は期限が過ぎていて、延長か廃止かの提案が Draft の PR #275 にある。廃止なら §4.4 へ |
| (l) | 保存の確認の検出に掛からない未保存の変更（`ProjectSettings` など） | §2 の S5 の行の片付け (1) と同じ条件（Play の入口の保存の段を触るスライスの A1） | 同じ検出の限界の話 |
| (m) | 古い上書きの directory が `artifacts/bs2b` に溜まる。消す規則 | S5-d の A1 | 文書: S5 の program §3 が、出力先 `artifacts/bs2b` を S5-d の A1 が一緒に解くかを決めると書く |
| (n) | Player での要求時解決の配線と record | S4-5 の A1 | 「S4-4b-3」の S4-5 の項（Player で単位の revision を起動する）と同じ領域。親の U10 は Player での要求時解決を対象外と書くので、範囲に入れるかは A1 が決める |
| (u) | Play の record に取得の出所を出す | S5-c | 文書: S5 の program の付録が既に S5-c へ振り分けている |
| (x) | 選んだ base の記録の file が壊れている時に書き直すと、他の cache root の entry も失われる | S5-c か S5-d の A1 | 入口の状態の記録である。code: `ContentBaseSelection.cs` が在る所まで |
| (y) | 検証 Play の `RecordOriginHead` が、head の書き込みの成功の時の診断を捨てる | S5-a の A1 | code: `VerifyPlayLauncher` に在る所まで。S5 の program はこの class を入口の code に数える |
| (ad) | S4-3b の test の隙間（打ち切られた HTTP の照会の閉じる順、進捗の数え直し、共有の loopback server） | S4-3b-2 の A1 | 同じ HTTP の取得元の契約を実の network で確かめる行 |
| (ak) | load の途中の登録の実測 | S4-4b-11 | 文書: §2 の行の gate が、同じ実測のスパイクを先に置くと書く |
| (an) | Play の入口を Framework の Editor adapter へ移すか。入口の pin の判別が path の規則を写して持つ事（F-1） | S5-b と S5-d | S5 の program の S5-b（host の継ぎ目）と S5-d（Framework への移設）の問いと同じ。付録は (an) を字では名指ししていない |
| (ao) | close の失敗を含む二重の失敗の時の所有。目的 build の起動の経路が session を手放す（N-11） | [RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md](RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md) の再開の入力 | 文書: その文書は同じ catch の振る舞いを保つ対象に数える。04 章も (ao) を名指しする。廃止なら行を作る案へ移す（製品の code の穴で、外部実装レビューが残すよう求めたと原文が書く） |
| (ap) | 取消の時に launcher の結果の `form` の欄が `units` になる | S5-a の A1 | 表示の欄だけの話（原文）。record の欄の正しさに近い |
| (as) | Play 1 回分の config の層。環境変数は空文字を運べない | S5-b の A1 | 文書: S5 の program の S5-b の行が、環境変数の接頭辞と起動の key の定義を 1 か所にすると書く。owner の言葉（専用の設定 file か ScriptableObject）は原文にある |
| (aw) | S4-4b-7 の発見 C の N3 と N4 | N4 は S4-3b-2 の A1。N3 は捨てる案 | N4 は `StoreUnitRecordsAsync` の remarks で、「S4-4b-4」の S4-3b-2 の項が同じ関数を扱う。N3 は既定の coordinator では起きない（原文） |
| (ay) | cache の索引の写しの path の規則が 3 か所にある | S5-d（(an) と一緒） | (an) の F-1 と同じ重複。文書: CONTENT_CACHE_STRATEGY §6.3 も (ay) と (an) を一緒に扱う |
| (bj) | 大小文字を区別する directory の上で「判定できない」のまま残る entry | S4-5 の A1 | Android と iOS の実機の file system が最初に当たる行、という担当の読み。実機では見ていない |

### 4.4 条件付きで残す案

原文に拾う条件が書いてあるか、受け手がまだ無い項である。「原文のまま」は、原文の条件を変えずに残す事を指す。

| 項 | 中身 | 拾う条件 | 確かめた事 |
|---|---|---|---|
| (a) | 起動の段の時間の上限。hang の時に fail-closed にならない | 利用者へ配る Player を扱う行。**今は受け手が無い** | |
| (b) | Mono、他の stripping の水準、development build、`-nographics` の Player | 同上。他の target は S4-5 の A1 が見る | |
| (c) | 起動を終えた後の game の code の失敗を Player で網羅する事と性能 | 同上 | |
| (e) | 遊べる Player の DebugSocket を検証に使う | 遊べる Player を実機の検証に使う行が要る時 | |
| (f) | Player の build の後の空の folder、新しい worktree の URP の asset の書き換え | 次に Unity を更新する時（(z) と一緒） | |
| (i) | `bs4` の名と `build-receipt.json` の `bootstrapSceneName` の欄の意味の整理 | 動作確認の Player の receipt を次に触る行 | |
| (j) | content の UICommon の Scene の形の検査が、遊べる Player の build では走らない | content の build の検査を次に触る行 | code: `CopyBootstrapScene` は Player の build の code にだけ在る |
| (k) | 遊べる Player の起動の観測が reload と再起動をまたいで続く事を、実際の reload で確かめる | `PlayerOverlayStartupObserver` を次に触る行。Draft の PR #273 が遊べる Player の入口を触っているが、取り込んだかは見ていない | |
| (v) | s43a の driver が `Start` の応答を失った時に止まらず、30 分待つ | その driver を次に使う行 | |
| (w) | head の置き換えの部分失敗の後、前の head が backup の名前のまま残る。片付ける者がいない | 取得元へ出す入口を次に触る行 | |
| (z) | URP の global settings の保存値で Player の動きが変わらない事の実測 | 次に Unity を更新する時（(f) と一緒） | |
| (aa) | 取得元の呼び出しが同期に塞いで thread を返さない時の回収 | 自作の取得元を使う host が出た時。13 章「まだ保証しないこと」が正 | |
| (ab) | 別の process（別の Editor）との、Play の入口の検証から登録までの間の競り | 同じ cache root を 2 つ以上の Editor か checkout で分け合う使い方を、S5 が利用者に勧める時。S5-c か S5-d の A1 が判断する | 文書: 13 章は今も、別の process との競りを保証しないと書く。CONTENT_CACHE_STRATEGY §6.3 は受け手を「lock を狭める行」（S4-3c-5、完了）としていた |
| (ac) | 共有 folder（SMB）を LAN の取得元にする | 原文のまま（要る人が出た時） | |
| (ah) | 祖先の単位が肥大した時に分ける | 原文のまま（観測が出た時） | |
| (ai) | probe の asmdef が全ての Player の build に test の型を入れる | リリースの Player の中身を扱う行（原文）。**今は受け手が無い** | code: asmdef に define の制約も platform の制限も無い |
| (aj) | 索引の読み口が Windows の予約名を拒まない（build の側の規則と違う） | 原文のまま（索引の版を上げる時） | code: 2 つの `IsValidUnitName` の規則が違う |
| (al) | 別の process との、要求の時点の取得と追加の競り | (ab) と同じ | 文書: (ab) と同じ |
| (am) | 非決定の test 2 件を決定的にする | 全回帰ゲートで再び落ちた時。owner は 2026-12-05 に受容し、`develop` で直す案を取り消した（原文） | code: `SourceClosurePublishTests` の方は今も同じ形。`SceneDirectorTelemetryTests` の方は名指しの test が無くなっていて、commit `df2559a6`（2026-12-05）が時計を渡す形の test に替えた。直ったかは走らせていない |
| (at) | 上書きの積み直しと 2 つ以上の上書き | 原文のまま（測るまで扱わない） | |
| (ax) | probe の log の記録器が main thread の log だけを集める。driver が製品の key を文字列で持つ | 次に SampleGame の probe と driver を使う行。§4.2 の行を作るなら、その A1 が範囲を決める | |
| (ba) | 祖先の単位の root の asset を子の単位の root が直接参照する形を build で拒まない | 原文のまま（この形の物の同一性に依る host が出た時） | |
| (bb) | 先読みの対象を絞る形 | 原文のまま。S4-4b-10 が先読みを要求で止める形を決める時に、一緒に見るかを A1 が決める | |
| (bc) | `SceneBase` の付随 asset の直接の読みを、要求の時点の取得に繋ぐ形 | 原文のまま | |
| (bd) | S4-4b-9 の範囲の外の描画の条件 | 原文のまま（描画の保証を広げる行を置く時） | |
| (be) | 古い版の OSM と同じ cache root を分け合う時の契約 | OSM の版を上げて配る最初の時か、cache の形式を変える時 | 文書: 13 章は今も保証しないと書く |
| (bf) | entry の bytes を記録から足し、installed を歩かない | 原文のまま（比例を断つ必要が出た時） | |
| (bg) | 同じ Play の中の 3 回の検証を 1 回に寄せる形 | 原文のまま（(bk) と一緒） | |
| (bh) | 利用の記録が同じ値での取り直しを別の個体と見分けられない | 原文のまま（指紋の欄を足す検討と一緒） | |
| (bi) | Editor の側の SHA-256 も managed の実装で遅い | 作る側（publish、snapshot）の待ちが問題になった時 | |
| (bk) | 指紋の照合で検証を省く形を改めて検討する時の入力 | 原文のまま。owner は 2026-12-10 に今は採らないと決めた（原文） | |
| (bl) | 同じ cache root を別名で開いた別の process の間の lease と予約 | (ab) と同じ | 文書: 13 章は今も、別名で開いた root を process の間では保証しないと書く |
| (bm) | revision の lease の key が contentSet と cache root を含まない（過剰な保護） | 原文のまま（困る観測が出てから） | |
| (bn) | cache の lock を握る区間の実測、HTTP の取得元での待ち、製品でない process との競り | HTTP の待ちは S4-3b-2 の A1。他は原文のまま | |
| (bo) | 修理へ進む枝が `Plan.Renew` を通らない | 原文のまま（修理の経路を触る時） | |

**受け手の無い条件。** (a)(b)(c)(ai) は、利用者へ配る Player を扱う行を待っているが、その行はこの文書にも、読んだ範囲の他の program にも無い（読んだのは S5 の program、検証の層の program、cache の戦略である）。受け手が無いままだと、条件は来ない。行を置くか、今は持たないと決めるかは owner が決める（§5）。

### 4.5 捨てる案

台帳で持ち続ける理由が無いと読んだ項である。文は台帳に残してあり、消すのは owner が決めた後である。

| 項 | 中身 | 理由 | 確かめた事 |
|---|---|---|---|
| (d) | `PlayerBuildPublisher` の移動に S5-0 の再試行を通す | 公開面の 18 章「BuildSystem の後続」が同じ事を書いている。二重に持たない | 文書: 18 章に同じ文が在る。code: `PlayerBuildPublisher.MoveDirectory` は今も再試行を通らない |
| (h) | 動作確認の Player の起動の順を content が先の順に揃える | owner が S4-1a で変えないと決めた（原文）。決めた事の記録で、後続の作業ではない | |
| (o) | 同じ folder の exe から 2 つの遊べる Player を動かすと game の log が混ざる | `README.md`「試す」が既知の制約として書いている。要る人が出た時に新しく書けば足りる | 文書: README に同じ制約が在る |
| (au) | test に同じ assert の行が 2 行重なる | 振る舞いは変わらない（原文）。次にその test の file を触る PR が 1 行消せば済む | code: 今も 2 行重なっている |
| (av) | 版 1 の build → publish → head の順を Framework の入口へ寄せる | 原文が「理由は今は無い」と書く。理由が出た時に新しく書けば足りる | |

## 5. owner が決める事

1. **親の program を 2026-12-31 で閉じるか、延ばすか。** 閉じる場合に、この文書の他に要る事は次の 4 つである。(1) 親の §12 が書く harvest（§3・§4・§6・§7 のうち恒久的な物）。この提案では見ていない。(2) S4-3d-2 の行。Draft の PR #273 の Phase D の後に動かせる。(3) 親の §10 の U8（S5 の program が入力に数える）と U10、§8 の「外部依存の gate」の行き先。(4) §3.3 の終わった行あての項が全部閉じたかの確認。
2. **§4.2 の行を作るか。** 作るなら、置き場（この文書の §2 か、検証の層の program）と時期。
3. **§4.3〜§4.5 への異論。** 特に、捨てる案の 5 項と、§4.4 の受け手の無い条件（利用者へ配る Player を扱う行を置くか）。
4. **この文書と台帳の名前と期限。** 期限の 2027-02-28 は案である。
5. **新しい入力の書き先を台帳へ切り替える時期。** 作業中のスライス（Draft の PR #273）は、親に書く前提で進んでいる。
6. **台帳の閉じた項（§3.3）と捨てる案の項を消すか。**
7. **マージ。**

## 6. 確かめていない事

- 引き継ぎで聞いた数は 68 項目だったが、数えた U11 は (a)〜(bo) の 67 項目だった。差の 1 つがどこから来たかは分からない。
- 終わった行あての項（§3.3）と、古い 1 行の束（§3.4）の中身が、宛先のスライスで全部閉じたかは 1 件ずつは確かめていない。
- §4 の「確かめた事」が空の項は、原文を読んだだけである。code を読んだ項も、test と Unity は走らせていない。
- 親の §3・§4・§6・§7 の harvest の済み・未済は見ていない。
- 作業中の Draft の PR（#273、#274、#276、#277）は、変えている file と本文を読んだだけである。
