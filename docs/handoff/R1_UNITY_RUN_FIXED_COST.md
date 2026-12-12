# R1-1 Unity の run の固定費を記録から測り、見張りの終了後の待ちを無くす（HANDOFF、Phase A revision 1、未凍結）

## 0. メタデータ

- type: `slice`
- status: `A`（A3 統合案。外部計画レビュー待ち）
- branch: `claude/r1-unity-run-fixed-cost`
- implementation base commit: `1005965f`（`develop`、PR #272 の merge）
- implementation head commit: 未固定
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠。凍結前は `未凍結`）: 未凍結
- risk: `normal`（上位の program の R1 の行のとおり。`unity/`・`Packages/`・`ProjectSettings/`・`tools/run-tests.ps1` を変えない。証拠の読み方、runner の成功契約、見張りの停止規則を変えない）
- owner: root（依頼者）
- created: 2026-12-12
- expires: 2027-01-31。期限時は owner が更新・廃止を判断する
- harvest to: [tools/Harness/README.md](../../tools/Harness/README.md)（測る道具の節、道具が読む記録の欄、「Unity の run を見張る」の終了の受け取り方）、[flow.md](../../.agents/skills/osm-workflow/references/flow.md) の「効果の測定」（道具の名前を 1 文）、上位の program [VERIFICATION_LAYERS_PROGRAM.md](VERIFICATION_LAYERS_PROGRAM.md) の R1 の行と §8 の表（R1 の後の実測）
- 上位の program: [VERIFICATION_LAYERS_PROGRAM.md](VERIFICATION_LAYERS_PROGRAM.md) の §6.1 の R1 の行、§2.1 の実測、§6.3 の R1 の範囲
- Phase A snapshot の取得案内・状態: 不要（機械向けの期待値・照合 script を持たない。§5）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 不要（`risk: normal` で独立レビューと証拠の監査を省く。§5）
- 引継ぎ票: Phase A の途中。A3 の凍結の後に書く。

### この計画を書いた環境と、確かめられなかった事

この計画は、Unity と Evidence の保存先に届かない cloud の session が書いた。次は確かめていない。Phase B と動作確認は owner の PC の session が行う。

- run の生の記録（`step.json`・`watch-summary.json`・`results.xml`）。§2.1 の値は、マージ済みの program の本文と PR #260 の本文で読んだ。S4-3c-5 の記録が今も残っているかは分からない。
- program の「見張りの確認の間隔など 428 秒」の数え方。記録に式が無い。このスライスの欄（§2.5 の D-2）と同じ物を指すとは限らない。
- 時間切れで落ちた test の `results.xml` の `<message>` の文言と、XML の時刻の形式。repo の fixture は仮の値（`start-time='start'`）だけである。
- pwsh が無い環境なので、`tools/docs-audit.ps1` と Harness の offline test をこの session では流していない。PowerShell の振る舞いに依る記述（`ConvertFrom-Json` の日付の変換など）は実行で確かめていない。PR の CI の結果と Phase B で確かめる。

## 1. 目的と対象外

- 目的: Unity の run 1 回ごとに掛かる test の実行以外の時間（起動と compile、終了、見張りの待ち、timeout の待ち）を、その run が残した記録だけから、どのスライスでも同じ内訳で数えられるようにする。あわせて、見張りが runner の終了の後に確認の間隔の分だけ待つ時間を無くし、その効果を同じ内訳で前後に測って示す。証拠の読み方、runner の成功契約、見張りの停止規則は変えない。
- 利用者: スライスの進行役と判定の実行担当（AI の session と owner）。run の記録の directory を道具に渡して内訳の表を受け取り、PR の本文の「効果の測定」に使う。見張りを呼ぶ session は、今と同じ呼び方のまま待ちが短くなる。
- 対象外:
  - patch の run の timeout（既定 180 秒）の変更。後続の R1-2 に分ける（§2.3、§2.4、未決事項 U-1）。
  - 起動と compile、終了の時間そのものを減らす変更。このスライスは測るだけにする。
  - `tools/run-tests.ps1`、`step.json` と `watch-summary.json` の欄、runner の成功契約。記録に欄を足さない（足すと、変更の前の run を同じ内訳で数えられない）。
  - 見張りの停止規則、終了コード、時間の引数の既定値（`-PollSeconds` 15、`-GraceSeconds` 120 など）。確認の間隔を短くする対処はしない。
  - `flow.md` の工程と証拠の規則。「効果の測定」へ道具の名前を 1 文足す事だけを行う。
  - Evidence の保存・配布の仕組み。道具は渡された directory を読むだけで、Evidence の layout を知らない。
  - PR の本文への自動の書き込み、スライスをまたぐ集計や履歴。
  - patch をまとめて流す・並列に流す案（program が今は採らないとした）。
- 現況（base `1005965f`、code を読んで確かめた）:
  - `tools/run-tests.ps1` は呼び出しごとに `<OutputRoot>/<GUID>/` を作り、`results.xml`・Unity の log・`step.json` を残す。`step.json` には `process.startedAt`・`process.endedAt`（Unity の process を起こした直後と、終了を受け取った時）、`durationMs`（呼び出しの全体）、`timing.xmlStartedAt`・`timing.xmlEndedAt`（XML の root の属性の原文字列）、`counts`、`cases`（結果だけ。test ごとの時間は無い）が在る。test ごとの時間は `results.xml` の `test-case` に在る。
  - `tools/Harness/watch-unity-run.ps1`（282 行）は runner を launcher の pwsh 経由で起こし、loop で XML の完成と停止規則を確かめ、`<OutputRoot>/watch-summary.json` に `startedAt`・`endedAt`・`forcedStop`・`runDirectory` などを書く。loop は先頭で launcher の終了（`$launcher.HasExited`）を見て、末尾と途中の 2 か所の `continue` の前で `Start-Sleep -Seconds $PollSeconds`（既定 15）を呼ぶ。runner が終わっても、見張りは次に起きるまで（0〜15 秒）気づかない。
  - 時刻の書式は 2 種類ある。`watch.startedAt` は `DateTime` の UTC で末尾が `Z`、`watch.endedAt` と `process.startedAt`・`endedAt` は `DateTimeOffset` で末尾が `+00:00` である。
  - `run-tests.ps1` が読み込む module は 5 つ（`UnityTestResult`・`UnityTestOutput`・`UnityObservationResult`・`PathBudget`・`UnityProcess`）で、見張りの 2 file（`watch-unity-run.ps1`・`WatchUnityRun.psm1`）は入らない。
  - 見張りの offline test は `tools/Harness/tests/WatchUnityRun.Tests.ps1`（267 行。fake の runner を `-PollSeconds 1` で見張る）で、CI の `offline-checks.yml` が windows の runner で流す。
  - 費用の集計は今、進行役が見張りの summary と session の記録から数えて PR の本文に書いている（PR #260 の本文）。欄ごとの内訳を出す道具は無い。program §2.1 の内訳（patch 39 本で 3,611 秒。起動と compile 1,376 秒、timeout の待ち 7 件 1,260 秒、終了 439 秒、見張りの確認の間隔など 428 秒、test の実行 約 108 秒）は、program の担当がその時に生の記録から数えた値である。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| UC1 スライスの run の費用を数える | 数えたい run の記録の directory を、工程ごとに 1 つずつ渡す（実行時の操作）。工程の名前（任意。省けば directory の名前）。JSON の出力先（任意） | どの directory が 1 run か（`step.json` の在る directory。自動導出）。見張り付きか（1 つ上の `watch-summary.json` がその run を指すか。自動導出）。欄ごとの秒数（記録の時刻から。自動導出）。timeout の判定（XML の失敗の文言から。自動導出） | 「どの run を数えるか」と「どの工程か」は記録に無い（`step.json` に工程の欄は無い）ので、directory を渡す操作は除けない。名前と JSON は任意で、選ばなくても表は出る。時刻・間隔・スライスの種類は入れさせない |
| UC2 Unity の run を見張る（既存） | 今と同じ（`-Filter`・`-OutputRoot` など）。新しい入力は無い | 終了の受け取り方（自動。利用者は選ばない） | 目的は「今と同じ呼び方のまま」なので、入力も flag も足さない |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: run の記録だけから、test 以外の時間の内訳を数えられるか。見張りが runner の終了を間隔に依らずに受け取るようにして、見張りの判断（停止規則・終了コード・summary）を変えずに、終了後の待ちを無くせるか。

### 2.1 進める最低条件

**不変条件（起きてはいけないこと）**

- **I1 道具は記録を変えない。** 道具は、渡された directory の下の file を書かない・消さない・名前を変えない。進行中の run の書き込みも妨げない。
  - 崩しうる経路: 新規の code なので既存の経路は無い。実装で起きうるのは、出力（`-Json`）を入力の directory の下へ向ける事、記録を排他で開いて、走っている runner や見張りの書き込みを失敗させる事。
  - 探索した境界: 記録を書く側。step は `Save-UnityTestStep` が新規作成で 1 回だけ書く。`watch-summary.json` は見張りの最後に 1 回、`stall-note.json` は停止の手順の中で書き足す（どちらも `WriteAllText`）。道具が書き込みを許さない開き方で読んでいる間に書き手が開くと、書き手が失敗しうる。未確認: なし。
- **I2 数えられない物を数えた事にしない。** 時刻が欠けた run・XML の無い run・読めない記録を、0 秒の欄として和に入れない。時間切れと確かめられない失敗を timeout の待ちに入れない。時刻を読み違えた値を、正しい値として出さない。
  - 崩しうる経路: 欠けた時刻を `$null` のまま引き算して 0 にする PowerShell の暗黙の変換。`Failed` を全部 timeout と読む判定。preflight で止まった step（`name` が `path-budget`）を run として数える事。JSON の時刻を既定の変換で読むと、`Z` の文字列と `+00:00` の文字列が別の種類の `DateTime` になり、UTC でない PC で「起動前」と「合計」が時差の分だけずれる（両方が同じだけずれるので、和の検算では見つからない）。
  - 探索した境界: `step.json` を書く 2 か所（preflight の step と test の step）、時刻が空になる経路（process を起動できない時の `startedAt`、XML が無い時の `xmlStartedAt`）、時刻を書く 4 か所の書式。未確認: 実の記録に在る他の欠け方と、XML の時刻の形式（Phase B の最初に実の記録で確かめる。§4）。
- **I3 見張りの判断を変えない。** 停止規則（何を、いつ、確かめてから止めるか）、終了コード、`watch-summary.json` の欄と値、`stall-note.json`、標準出力の 1 行は、終了の受け取り方を変える前と同じである。
  - 崩しうる経路: loop の途中の 2 か所の `continue`（runner は終わったが launcher がまだの時、Unity は終わり runner が後処理中の時）で待たずに回ると、CPU を使い切って回り続ける。待つ時間の単位を誤る（秒をミリ秒として渡す）と、同じく回り続ける。待ちの戻り値（真偽）を捨てないと、標準出力に余分な行が出る。待ちの戻り値で分岐して、loop の先頭の `HasExited` の確認を飛ばすと、終了と停止規則の順が変わる。
  - 探索した境界: `watch-unity-run.ps1` の loop の全体と、`WatchUnityRun.psm1` の `Start-Sleep` の 2 か所（停止の手順の中の CPU の sample と停止の確認。変えない）。launcher が終わった時点で `step.json` と `launcher.json` は書き終わっているので、早く抜ける事による読み取りの競合は無い。未確認: 実 Unity の run での振る舞い（AC9）。
- **I4 runner の終了の後に、間隔の分を待たない。** launcher の終了から見張りの終了までの時間が、`-PollSeconds` の大きさに比例しない。

**成立条件（起きなければならないこと）**

- **S1** 道具が、合成の記録から、test の中に書いた期待値どおりの表と timeout の一覧を出す。同じ記録からは何度流しても同じ出力になる。
- **S2** 道具が、実の記録（owner の PC に在る見張り付きの run）から表を出す。S4-3c-5 の判定 C の 3 回目の patch の記録が残っていれば、run 39 本・timeout 7 件を出し、合計と欄の値を program §2.1 の値と並べて記録する。
- **S3** 新しい見張りで取った実 Unity の run で、終了後の欄（§2.5 の D-2）の平均が、前の見張りの run より 4 秒以上小さい。

### 2.2 受け入れ条件

進める最低条件を構成する観測可能な詳細である。AC1〜AC8 は offline（pwsh。Unity は要らない）、AC9・AC10 は owner の PC の実の run と実の記録で確かめる。

| AC | 条件（観測） | 守る物 | 確かめ方 |
|---|---|---|---|
| AC1 | 道具の実行の前後で、入力の directory の下の file の一覧・sha256・更新時刻が同じ。`-Json` が入力のどれかの下を指す時は、何も書かずに 0 でない終了コードで終わる（失敗経路）。「下」の判定は、絶対 path に直して大文字と小文字を区別せず、directory の区切りで比べる（`C:\runs\a` と `C:\runs\ab` を取り違えない） | I1 | offline test |
| AC2 | 合成の記録（見張り付きの緑の run、時間切れ 1 件を含む赤の run、強制で止めた run、見張りなしの run、XML の無い run、step の無い見張りの run、preflight で止まった呼び出し、壊れた `step.json`）から、工程ごとの run 数と欄の秒数、`-Json` の run ごとの値が期待値と一致する。期待値は fixture の時刻から test の中に数値で書き、道具の関数で計算しない。fixture の時刻は実の書き手と同じ書式（`Z` と `+00:00` の混在、XML は §4 の手順 2 で確かめた形式）で書く。XML の無い run・preflight・壊れた記録は欄の和に入らない（失敗経路）。同じ入力で 2 回流した出力が同じ。不合格例: XML の無い run を「起動と compile 0 秒」として和に入れる。この test は CI（UTC）に加えて、UTC でない time zone の PC（owner の PC）で 1 回通す | S1、I2 | offline test |
| AC3 | timeout の待ちは、時間切れの文言に当たる `Failed` の `test-case` の `duration` の和である。assert で落ちた `Failed`、`Inconclusive`、`Skipped` は入らない（失敗経路）。timeout の一覧に、test の完全名・秒数・run の directory が出る | S1、I2 | offline test |
| AC4 | 内訳の在る見張り付きの run では、合計 = 起動前 + 起動と compile + timeout の待ち + test の実行 + 終了 + 終了後 が成り立つ。表のどの行でも、合計 = 欄の和 + 未分類 が成り立つ。合計の行は、工程の行の和である | S1 | offline test |
| AC5 | 記録の書き手と道具がつながっている。`run-tests.ps1` を偽の process で流して出来た実の `step.json` を道具に渡すと、内訳が出る（「内訳なし」にならない）。見張りを fake の runner で流して出来た実の `watch-summary.json` を道具に渡すと、見張り付きの run として数えられ、合計が summary の時刻の差で出る（fake の step は欄を持たないので、秒は未分類に入る） | S1、I2 | offline test |
| AC6 | `WatchUnityRun.Tests.ps1` の既存の `Run`・helper・fake の runner の行に差分が無く（追加だけ。`git diff --numstat` の削除が 0）、既存の test が全部通る | I3 | offline test、diff |
| AC7 | (a) fake の runner（既存の `natural` の mode）を `-PollSeconds 60` で見張ると、見張りは 30 秒以内に終了コード 0 で終わり、summary は自然終了（`forcedStop` が偽、`watchReason` が `runner-exited`）で、見張りの標準出力の空でない行はちょうど 1 行である。base の見張りでは同じ test が赤になる事を、Phase B が 1 回確かめて記録する。(b) 待つ関数は、渡された秒数の 1000 倍のミリ秒で process の終了を待ち、何も出力せず、0 秒以下なら待たず、process の例外を握りつぶさない（偽の process object で確かめる）。(c) `watch-unity-run.ps1` に `Start-Sleep` が残っていない（3 か所とも置き換えた） | I4、I3 | offline test、検索 |
| AC8 | 道具は 1 file で 250 行以下。module と外部の package を足さない | 小さく保つ（owner の制約。§2.6） | 行数、diff |
| AC9 | GO 候補 head の見張りで、1 分以内に終わる既存の EditMode の class 1 つの限定 run を 5 回取る。5 回とも見張りの終了コードが 0、step が `passed`、`forcedStop` が偽。道具の「終了後」の欄について、後の 5 回の平均 ≤ 前の平均 − 4 秒、かつ後の 5 回の最大 − 最小 ≤ 3 秒。前は、同じ PC の見張り付きの run 10 本以上（手元に残る記録。無ければ base の見張りで同じ run を 10 回）。既知の終了 stall で止めた run（`forcedStop` が真）は数えずに取り直し、その事を記録する | S3、I3 | 実 Unity（GO 候補 head） |
| AC10 | 道具を実の記録へ向けて表が出る。S4-3c-5 の判定 C の 3 回目の patch の記録が残っていれば、run 39 本・timeout 7 件（各 約 180 秒）が出る。合計と欄は program §2.1 の値と並べて記録し、差が 1 割を超える欄は原因を 1 行で書く（§2.1 の数え方の記録が無いので、差の大きさは合否にしない）。記録が残っていなければ、AC9 の表で代え、「§2.1 の再現は未確認」と HANDOFF と PR に書く | S2 | 実の記録（GO 候補 head の道具） |

合否の値の根拠（推定。実測ではない）: 終了後の欄には、このスライスが変えない時間（runner の後処理、launcher の終了、見張りの summary の準備）が入るので、絶対値では決めない。間隔 15 秒の中で終了が一様に来るなら、前の平均は、待ちの無い時より約 7.5 秒大きい。10 本の平均がこれより 3.5 秒以上小さく出る事は稀なので、4 秒の差を閾値にした。

### 2.3 ここでは答えない問いと所有する後続

- **patch の run の timeout を短くできるか: R1-2**（新しい HANDOFF。このスライスの後に A1 を書く）。入力は、このスライスの timeout の一覧（どの test が何秒待ったか）と、owner が決める範囲。その test が緑の時に何秒掛かるかは、R1-2 の A1 が限定 run の XML から読む。A1 が比べる候補を記録しておく（ここでは決めない）。
  - T1: patch の run に限って、既定の timeout を runner の引数で短くする。Unity Test Framework が run ごとの既定を受け取る口は確かめていない。test の assembly の側に受け口が要る見込みで、`tools/run-tests.ps1` と `unity/` を変える。
  - T2: 計画の時に、誤りが hang を生む patch の名指しの test を、回数の上限か明示の `[Timeout]` で赤になる形にする（PR #273 の計画の P10 が同じ形）。道具は要らないが、工程の文書を変える。
  - T3: 変えない。
  - どれを採っても、program §6.3 の制約（一律には短くしない。timeout そのものが受け入れ条件である test と、基盤の失敗を、偽の赤にしない）を守る。
- 起動と compile（§2.1 の 38%）と終了（12%）を減らせるか: 行は無い。このスライスの表を数本のスライスで見てから、program の owner が R1-2 に含めるか別の行にするかを決める。
- 「効果の測定」の、Unity の run 以外の値（session の起動数、owner の介入の数など）を記録から数える事: 行は無い（対象外）。

### 2.4 スライス分割の判断

- 契機: 上位の program は R1 を 1 行で「timeout と見張りの見直し」としている。A1 で見ると、変更理由・依存・確かめ方の違う群が混ざる。測る道具と見張りは offline で確かめられる。timeout は Unity の test の時間切れの仕組みに触れ、確かめるのに Unity が要る。
- 判断 1: **timeout を分ける**（R1-1 = このスライス、R1-2 = timeout）。理由:
  1. timeout の対象になる test は、このスライスの測定が出るまで分からない。program §6.3 は「先に測り、変更の前後の実測で採否を決める」としている。
  2. timeout を run ごとに短くする仕組み（T1）は確かめていない。確かめるには Unity が要る。未確認の仕組みを凍結すると、不成立の時にスライス全体が Phase A へ戻る。
  3. timeout の範囲（どの run に、何秒まで）は owner の判断で、測った値を見てからの方が決めやすい。
- 失う物: §2.1 の 35%（timeout の待ち）の短縮は R1-2 まで来ない。このスライスの短縮は見張りの待ちだけである（下の見込み）。分けずに 1 本にするかは owner が決める（未決事項 U-1）。
- 判断 2: **道具と見張りは分けない。** 2 つは file も test も別だが、見張りの変更の前後を測る手段が道具で（D-6）、最初の利用がこのスライスの AC9 である。どちらも小さい。失う物: 道具だけなら他のスライスの検証に波及しない（D-1）のに、見張りと同じ PR に入れるので、道具のマージも U-3 の時期を待つ。
- 短縮の見込み（推定。測っていない）: runner の終了が間隔の中で一様に来るなら、今の待ちは平均で間隔の半分の約 7.5 秒である。patch 39 本で約 290 秒（§2.1 の 3,611 秒の約 8%）、S4-3c-5 の全 142 run で約 18 分（約 483 分の約 4%）に当たる。実の値は AC9 の前後の測定で出す。

### 2.5 担当が決めた設計（A1、A2 の反映）

- **D-1 道具の形と置き場。** `tools/measure-unity-runs.ps1` の 1 file（読むだけの CLI）と、test の `tools/measure-unity-runs.tests.ps1`（`contract-audit.ps1` と `contract-audit.tests.ps1` と同じ並び）。`tools/Harness/` に置かない。理由: `flow.md` は `tools/Harness/` の下の変更を一括で runner の入力として扱い、検証を済ませた他のスライスの patch の run と全回帰ゲートを取り直させる。道具は runner が読まないので、`tools/` の直下に置けば、道具だけの修正（文言の pattern の直しなど）が他のスライスへ波及しない（A2 の F4）。
  - 引数: `-Path` に directory を 1 つ以上渡す。渡した directory 1 つが表の 1 行（工程）になる。`-Label` は工程の名前で、省けば directory の名前。数が `-Path` と合わなければ error で終わる。`-Json <file>` を付ければ JSON も書く（入力の下は拒む。既に在る file は上書きする）。
  - 数える単位: `-Path` の下の `step.json` を再帰で探し、`recordKind` が `unity-test-step` で `kind` が `test` の物を 1 run と数える（`schemaVersion` 1 と 2 の両方）。それ以外の `step.json`、読めない `step.json` は「数えなかった記録」に出す。
  - 出力: 標準出力に Markdown の表（工程ごとの行と合計の行）と timeout の一覧。JSON は run ごとの値（渡した directory からの相対の directory、工程、見張り付きか、`forcedStop`、各欄の秒、未分類、合計、内訳から外した理由）と、表と同じ行の値を持つ。
  - 工程（実装中・判定 C の何回目・全回帰ゲート）は道具が推測せず、呼び手が directory を分けて渡す。理由: 工程は記録に無い。directory を渡す形なら、Evidence の layout が変わっても道具を直さずに済む。
- **D-2 欄の定義。** 1 run について、記録の時刻の差で決める。

| 欄 | 定義 | 見張りなしの run |
|---|---|---|
| 起動前 | `step.process.startedAt` − `watch.startedAt`（launcher と runner の起動、preflight） | 無し |
| 起動と compile | `step.timing.xmlStartedAt` − `step.process.startedAt` | 同じ |
| timeout の待ち | `results.xml` で時間切れと判定した `test-case` の `duration` の和（D-3） | 同じ |
| test の実行 | （`xmlEndedAt` − `xmlStartedAt`）− timeout の待ち | 同じ |
| 終了 | `step.process.endedAt` − `step.timing.xmlEndedAt` | 同じ |
| 終了後 | `watch.endedAt` − `step.process.endedAt`（runner の後処理、launcher の終了、見張りが終了に気づくまでの待ち、summary の準備） | 無し |
| 未分類 | 合計 − 上の欄の和（内訳なしの run の全部、見張りなしの run の preflight と後処理） | 同じ |
| 合計 | `watch.endedAt` − `watch.startedAt` | `step.durationMs` |

  - 時刻の読み方: JSON は日付を文字列のまま読み（`ConvertFrom-Json -DateKind String`。repo の他の読み手と同じ）、全部の時刻を `DateTimeOffset` として、culture に依らず、offset の無い値は UTC として解釈する。XML の時刻の形式は §4 の手順 2 で実の記録から確かめて、同じ読み方に載せる。
  - 見張り付きの判定: `step.json` の directory の 1 つ上に `watch-summary.json` が在り、その `runDirectory` の末尾の名前が step の directory の名前と同じ時。合わない summary は、その step に使わない。数えられる step を指さない summary（runner が step を残さなかった見張りの run など）は、「step の無い見張りの run」として run 数に数え、合計を未分類へ入れる。`launcher.json` が在って summary が無い directory は「summary の無い見張り」の数に出す。
  - 内訳から外す run: 必要な時刻が欠けた run（「内訳なし」）と、時刻が合わない run（どれかの欄が −2 秒より小さい、または起動前が 300 秒を超える。「時刻の不整合」）。どちらも run 数と合計に数え、秒は未分類へ入れ、一覧に出す。時間切れの `test-case` に `duration` が無い run も内訳なしにする。XML の時刻は秒の単位なので、欄は 1 秒ほどずれうる。値は丸めずに足す。
  - 表には、run 数、見張りなしの数、強制で止めた数（`forcedStop`）、内訳から外した数も出す。見張り自身の起動（pwsh の起動）は、どの記録にも無いので合計に入らない。
- **D-3 timeout の判定。** `result` が `Failed` で、`<failure>` の `<message>` が時間切れの文言に当たる `test-case` を timeout と数える。文言は確かめていない。§4 の手順 2 で、実の記録の時間切れの `<message>` を読んで pattern を 1 つ決める。実の記録に時間切れが 1 件も無ければ、owner の PC の `unity/Library/PackageCache` に在る Unity Test Framework の source から文言を取り、package の版と一緒に §6 に記録する。決めた文言を合成の fixture に使う。当たらない `Failed` は「test の実行」に入る。
- **D-4 timeout の一覧。** 時間切れの test ごとに、完全名、秒数、run の directory を出す。R1-2 の入力である。同じ test が緑の時の所要は、このスライスの問いに要らないので出さない（A2 の F13）。
- **D-5 見張りの終了の受け取り方。** `WatchUnityRun.psm1` に「process の終了を最長 N 秒待つ」関数を 1 つ足し、loop の 3 か所の `Start-Sleep -Seconds $PollSeconds` をその呼び出しへ置き換える。関数は `WaitForExit` に N × 1000 ミリ秒を渡し、戻り値を捨て、N が 0 以下なら待たない。例外は握りつぶさない（今と同じく loop の外の `catch` が見張りの異常として扱う）。呼び手は戻り値で分岐せず、今と同じく次の loop の先頭の `HasExited` で抜ける。`-PollSeconds` の意味（XML の完成と停止規則を確かめる間隔）と既定値は変えない。停止の手順の中の待ちは変えない。
  - 理由: launcher は runner の終了を待って終わる pwsh で、見張りはその process の handle を既に持っている（止めた後の待ちで同じ呼び出しを使っている）。新しい状態・引数を足さずに、終了を間隔に依らずに受け取れる。関数を module に置くのは、見張りの script が読み込むと走る形で、関数を単独で確かめる口が module にしか無いからである（A2 の F3）。
  - 既知の副作用: 待ちの間、Ctrl+C への反応が最長で間隔の分だけ遅れうる（確かめていない。Phase B が 1 回見て記録する）。
- **D-6 前後の測り方。** 終了後の欄（D-2）で測る。前は同じ PC の見張り付きの run の記録、後は新しい見張りで取る run（AC9）。同じ道具・同じ定義で比べる。

### 2.6 判定と制約

- 判定定義: GO は AC1〜AC10 を全て満たし、判定必須の test と実機の証拠（§5）が揃い、誤った実装の patch の全てで名指しの test が赤になる時。それ以外は NO-GO。証拠が欠けて判断できない AC は NO-GO（証拠不足と書く）。AC10 の「記録が残っていない」は、AC の本文の代えの手順を踏めば満たす。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約:
  - 道具は小さく保つ（owner の方針: 道具への投資を重くしない）。1 file・250 行以下で、module と外部の package を足さない。超えるなら Phase A へ戻す。
  - 記録は共有で読む（`watch-unity-run.ps1` の `Read-Shared` と同じ開き方。走っている run の書き込みを妨げない）。これは test にしにくいので、構造・契約のレビューが code を読んで確かめる。XML は DTD を禁じた設定で読む（`UnityTestResult.psm1` と同じ設定）。
  - offline test は実 Unity を起こさない。待ちは fake の process の終了で書き、固定の sleep に頼らない。
  - 見張りの 2 file は `tools/Harness/` の下に在る（`flow.md` の「限定 run と patch の run の再利用」の点検 3 と、全回帰ゲートの「通過の後に head が変わった時」）。このスライスが `develop` に入った後で、検証を済ませた別のスライスが `develop` を取り込むと、そのスライスの patch の run と全回帰ゲートは取り直しになる。マージの時期は owner が決める（未決事項 U-3）。
  - Phase B は着手の時に `develop` を取り直す。PR #277（`tools/Harness/README.md` と `flow.md` を変える）と PR #274（`flow.md` を変える）が先に入る前提で、同じ行に触れない。
- 未決事項（owner の判断が要るもの）:
  - **U-1 timeout をこのスライスに入れるか。** 担当の推奨: 分ける（§2.4）。1 本にする判断なら、revision を上げて timeout の設計と範囲を足す。その時は範囲（どの run に、何秒まで）も owner が決める。
  - **U-2 R1 の着手の時期。** program の D-2 のとおり owner が決める。この PR は計画だけで、凍結まで code を書かない。
  - **U-3 マージの時期。** 上の実装制約のとおり、検証とマージの間に居る他のスライスと重ならない時期を owner が選ぶ。
  - **U-4 全回帰ゲートの適用除外。** 担当の推奨: 除外する（§5）。代替証拠が届かない範囲が在る: AC9 の 1 分の run は、XML の完成から 120 秒の猶予を過ぎる経路と、実の終了 stall の停止を通らない。そこを通すのは offline の fake だけである。認めない判断なら、最終の head で 1 回、見張り付きで流す。

## 3. 責務マップ

行数は base `1005965f` の `wc -l` の値。

| file | 責務 | 変更理由 | 所有・寿命 | 依存 | 公開面 | テスト境界 | 行数（今 → 見込み） |
|---|---|---|---|---|---|---|---|
| `tools/measure-unity-runs.ps1`（新） | run の記録から時間の内訳を数えて表にする（読むだけの CLI） | 新規（D-1〜D-4） | 状態なし。1 回の実行の間だけ | 入力は `step.json`・`watch-summary.json`・`results.xml` の欄。pwsh の標準の機能だけ | 引数 `-Path`・`-Label`・`-Json` と、表・一覧・JSON の形 | 記録を読んで数える関数を dot-source で呼べる形にして、合成の記録で確かめる（`run-tests.ps1` と同じ seam） | 0 → 約 220（上限 250） |
| `tools/measure-unity-runs.tests.ps1`（新） | 道具の offline test | AC1〜AC5 | test。一時 directory に合成の記録を作って消す | 道具。AC5 のために `run-tests.ps1`（dot-source と偽の process。`UnityTestRunner.Tests.ps1` と同じ使い方）と見張り（fake の runner） | — | — | 0 → 約 260 |
| `tools/Harness/WatchUnityRun.psm1` | 見張りの停止の手順と部品（既存） | D-5 の待つ関数を 1 つ足して export する | 状態なし | 既存 | module の関数が 1 つ増える（見張りの script だけが使う） | 偽の process object で in-process に確かめる | 173 → 約 185 |
| `tools/Harness/watch-unity-run.ps1` | Unity の run を見張る（既存） | D-5（3 か所の置き換えだけ） | 既存 | 既存 | 引数・出力・終了コードは変えない | `WatchUnityRun.Tests.ps1` | 282 → 約 282 |
| `tools/Harness/tests/WatchUnityRun.Tests.ps1` | 見張りの offline test | AC7 の test と、その argv を作る helper を足す（追加だけ。既存の `Run`・helper・fake の runner の行を変えない） | test | 既存 | — | — | 267 → 約 300 |
| `.github/workflows/offline-checks.yml` | CI | 道具の test の step を 1 つ足す（`contract-audit.tests.ps1` の step と同じ形） | — | — | — | — | +2 行 |
| `tools/Harness/README.md` | 公開の記述 | 道具の節（使い方、欄の定義、道具が読む記録の欄、合計に入らない物、読み方の注意）と、「完成の合図と停止」の項に終了の受け取り方の 1 文 | — | — | — | `docs-audit` | 小 |
| `.agents/skills/osm-workflow/references/flow.md` | 工程の規則 | 「効果の測定」に、run の記録が手元に在る時は Unity の実行回数と時間を道具の表から取れると 1 文足す | — | — | — | `docs-audit` | +1 文 |
| `docs/handoff/VERIFICATION_LAYERS_PROGRAM.md`、この HANDOFF | 計画 | R1 の範囲にこの HANDOFF の名前と分割の案を書く。マージの時に §8 へ実測を書く | — | — | — | `docs-audit` | 小 |

配置の理由: 道具は D-1 のとおり `tools/` の直下に置く。読み方の文書は、記録の欄を説明している `tools/Harness/README.md` に置き、道具が読む欄を名前で書く（記録の欄を変える人が道具に気づける。A2 の F5）。module に分けないのは、数える処理を使うのがこの CLI だけで、分けると file と公開面が増えるからである。道具は判定の証拠を作らない（費用を数えるだけ）ので、`GatePolicy`・`UnityGatePolicy` に触れない。

## 4. 実装計画

- 順序:
  1. `develop` を取り直す（PR #277・#274 の後）。
  2. owner の PC で、実の記録から時間切れの `<message>` の文言と XML の時刻の形式を読み、§6 に記録する（D-2、D-3）。記録の欠け方も見る（I2）。
  3. 道具と test（AC1〜AC5、AC8）。
  4. 見張りの待つ関数、3 か所の置き換え、test（AC6、AC7）。base の見張りで AC7 (a) の test が赤になる事を 1 回確かめる。
  5. `tools/Harness/README.md` と `flow.md` の 1 文、CI の step。
  6. 動作確認（AC9、AC10 の経路を 1 回通す）。
- Phase B から Phase A へ差し戻す条件: §3 に無い file・module・外部の依存が要る。`step.json` か `watch-summary.json` に欄を足さないと D-2 の欄を作れない。道具が 250 行を超える。見張りの既存の test を変えないと通らない。時間切れの文言が複数あって 1 つの pattern で決められない、または実の記録でも source でも確かめられない。実の記録で「内訳なし」か「時刻の不整合」が run の 1 割を超える（定義か読み方が記録に合っていない）。
- 対象外を維持する方法: `git diff --name-only <base>` が §3 の file だけである事。`tools/run-tests.ps1`・`unity/` が diff に無い事。

## 5. テストとレビュー計画

- 単体テスト: `tools/measure-unity-runs.tests.ps1`（新）と `tools/Harness/tests/WatchUnityRun.Tests.ps1`。どちらも `pwsh -NoProfile -File <test>` で流す（Windows。CI は `offline-checks.yml`）。
- 差し戻し中の起点 `-Filter`: なし（Unity の test を足さない・変えない）。差し戻し中は上の 2 本の offline test を流す。
- 判定必須テスト（GO 候補 head）:

| AC | test（`Run` の名前）と実機の証拠 |
|---|---|
| AC1 | `measure-unity-runs.tests.ps1` の `the input directories are byte-for-byte unchanged after a run`、`a -Json path under an input directory is refused and nothing is written` |
| AC2 | 同 `each column and each per-run JSON value matches the hand-written expectation`、`runs without XML, preflight steps and unreadable steps are reported but never added to a column`、`the same input gives the same output twice`。owner の PC（UTC でない time zone）で 1 回通した記録 |
| AC3 | 同 `only timed-out failures count as timeout wait`、`the timeout list shows the test, its wait and its run` |
| AC4 | 同 `the columns of a watched run add up to its total`、`every row closes with the unclassified column and the total row is the sum of the rows` |
| AC5 | 同 `a step written by run-tests.ps1 gets a breakdown`、`a summary written by the watcher is counted as a watched run` |
| AC6 | `WatchUnityRun.Tests.ps1` の既存の test の全部と、`git diff --numstat` |
| AC7 | `WatchUnityRun.Tests.ps1` の `the watcher ends right after the runner exits even with a long poll interval`、`the exit wait passes milliseconds, prints nothing, skips a non-positive wait and lets errors through`（どちらも新）。`Start-Sleep` の検索 |
| AC8 | 道具の行数と、`git diff --name-only` |
| AC9 | GO 候補 head で取った限定 run 5 回の `watch-summary.json`・`step.json` と、道具の表・JSON（前の 10 本以上の分も） |
| AC10 | GO 候補 head の道具を実の記録へ向けた表・JSON |

  名前は B が変えてよい。変えたら B の実装結果に対応を書き、判定 C はその対応で読む。表の test が出力に無い・通らない AC は証拠不足（NO-GO）。AC9・AC10 の証拠は GO 候補 head で取る。動作確認の観測は、head が同じで、B でない担当が取った時だけ使う。差し戻しで見張りの 2 file か道具が変わったら、変わった方の実機の証拠を取り直す。
- 誤った実装の patch（offline。pwsh で流すので Unity の run は増えない。patch の file は判定 C の担当が言明から書く）:

| patch | 言明（code に入れる誤り 1 つ） | AC | 名指しの test |
|---|---|---|---|
| P1 | XML の無い run の欄を 0 秒として和に入れる | AC2 | `runs without XML, ... never added to a column` |
| P2 | `Failed` の `test-case` を全部 timeout と数える | AC3 | `only timed-out failures count as timeout wait` |
| P3 | `-Json` の出力先が入力の下かを確かめない | AC1 | `a -Json path under an input directory is refused ...` |
| P4 | 待つ関数の中身を `Start-Sleep -Seconds` に戻す | AC7 | `the watcher ends right after the runner exits ...` |
| P5 | 待つ関数が秒数をそのままミリ秒として渡す | AC7 | `the exit wait passes milliseconds, ...` |
| P6 | JSON の時刻を既定の変換で読む（`-DateKind String` を外す） | AC2 | `each column and each per-run JSON value ...`（UTC でない PC で流す。CI では赤にならない） |

- 全回帰ゲートの適用除外: **除外する**（未決事項 U-4）。理由: `unity/`・`Packages/`・`ProjectSettings/`・`tools/run-tests.ps1` と、`run-tests.ps1` が読み込む 5 つの module を変えない。変える 2 file（`watch-unity-run.ps1`・`WatchUnityRun.psm1`）は run を外から待つ側で、test の結果を作らない。代替証拠: Harness の offline test の全部（CI）と、AC9 の実 Unity の run 5 回。届かない範囲は U-4 に書いた。
- 全回帰ゲートの実行条件: 対象外（除外）。U-4 で認めない時は `-WithGraphics` なしで、Inconclusive の扱いは runner の成功契約どおり。
- 統合・Unity テスト: AC9 の限定 run（既存の test。新しい test は足さない）。
- 操作・実行時・目視条件の検証経路:
  - 担当: 動作確認は Phase B の後の実行担当（owner の PC の session。B の session でない）。判定 C は判定の実行担当。
  - 環境・初期状態: owner の PC（Windows、pwsh、Unity の実行環境）。対象の head の checkout。他の Unity の run が同じ checkout で走っていない。
  - AC9 の操作: 1 分以内に終わる既存の EditMode の class を 1 つ選び（選んだ名前を記録する）、`pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '<class>' -OutputRoot <空の directory>` を 5 回、別々の `-OutputRoot` で流す。5 つの `-OutputRoot` の親を `tools/measure-unity-runs.ps1 -Path` に渡す。前の値は、同じ PC に残る見張り付きの run 10 本以上の directory を同じ道具に渡して出す。残っていなければ base の checkout の見張りで同じ run を 10 回取る。
  - AC9 の観測と合否: 各 run の `watch-summary.json` の `watchExit`・`forcedStop`・`stepStatus` と、道具の JSON の run ごとの「終了後」。合否は AC9 の式。前後の平均・最大・最小を並べて記録する。
  - AC10 の操作: S4-3c-5 の判定 C の 3 回目の patch の run の directory（残っていれば）を道具に渡す。観測は run 数、timeout の件数と各秒数、合計と欄。program §2.1 の値と並べる。
  - 保存証拠と受け渡し: 道具の標準出力と `-Json` の file、AC9 の `-OutputRoot`。実行担当が HANDOFF の該当の節に値を書き、判定 C は同じ file を読む。
- 未知の操作経路の疎通結果: 未確認。道具を実の記録へ向ける経路（記録の欄の実際の値、時間切れの文言、XML の時刻の形式）は、この session から Evidence に届かないので確かめていない。初回確認は §4 の手順 2（owner の PC の session）。不成立の時は §4 の条件で Phase A へ戻す。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし（実 Unity の run は 1 分以内の限定 run が 5〜15 回）
- 判定 C の照合 script の方式: なし（判定 C は offline test の出力と、道具の表・JSON を読む）
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、Harness の offline test の全部（`offline-checks.yml` の列）。
- A0/A1 主担当・モデル・ベンダー: Anthropic の AI の session（cloud。Unity と Evidence に届かない）。
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）。
- 独立性の推奨（別系列）を満たせない場合の記録: 対象外（省略）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の入力版: 固定 base `1005965f`（clean な detached checkout）と、A1 の HANDOFF の copy（sha256 `80e05b4a6f0c7f1cc4ca8a50efb9a1945f2a37fefca79c3476519ed340fc495f`）。
- **アーキテクチャゲート**（`architecture-gates.md` の責務マップの 7 項目、不変条件を破る順序と端の場合、欄の定義が記録から計算できるか）: 起草と同じ系列の別 session（subagent）。独立性制約あり: 共通の盲点がありうる。入力は上の固定版だけ。担当も pwsh を実行できず、PowerShell の振る舞いは code の読みである。結果は blocker 0、major 8、minor 6。
- **目的レビュー**: 起草と同じ系列の別 session（subagent）。入力は §1 の目的と利用者の欄の原文だけ（sha256 `30c030112b83471358ea70228a2284e3c78addf202ca18df420ff469ecd55f21`）。
- 高リスクの代替構成のレビュー: 置かない（`risk: normal`）。
- A3 統合担当: Anthropic の AI の session（起草と同じ session）。

| ID | 重大度 | 指摘 | 採否 | 反映 |
|---|---|---|---|---|
| F1 | major | 記録の時刻の書式が 2 種類あり、読み方を決めていない。UTC でない PC で「起動前」と「合計」が時差の分ずれ、どの AC も落ちない | 採用 | I2、D-2 の時刻の読み方と不整合の上限、AC2（実の書式の fixture、UTC でない PC で 1 回）、P6、§4 の差し戻し条件 |
| F2 | major | 「3 秒以下」は、このスライスが変えない時間を含む欄の絶対値で、根拠の実測が無い | 採用 | 欄の名前を「終了後」にして中身を書いた（D-2）。S3 と AC9 を前後の差の式に変えた |
| F3 | major | 待ち方の置き換えで起きそうな誤り（単位、置き換え漏れ、戻り値の出力、例外）を拾う test が無い | 採用 | D-5（関数を module に置く）、AC7 の (a)〜(c)、P4 の言明、P5、§3 に `WatchUnityRun.psm1` |
| F4 | major | 道具を `tools/Harness/` に置くと、道具だけの修正でも他のスライスの patch の run と全回帰ゲートが取り直しになる | 採用 | D-1、§3（`tools/` の直下） |
| F5 | major | 記録の書き手と道具をつなぐ test が無く、欄が変わっても道具の test は緑のまま | 採用 | AC5、§3 の README の行（道具が読む欄を書く） |
| F6 | major | AC の合否が `-Json` の run ごとの値に依るのに、その形が未定義で test も無い | 採用 | D-1 の出力、AC2 |
| F7 | major | 実機の証拠を取る head と、取り直しの扱いが決まっていない | 採用 | §5 の判定必須の表の AC9・AC10 の行と、その下の規則。AC9 の `forcedStop` の扱い |
| F8 | major | 時間切れの実の記録が 1 件も無い時の手順が無く、作った文言で test が緑になる | 採用 | D-3（source から取る）、§4 の差し戻し条件 |
| F9 | minor | 既存の helper は `-PollSeconds 1` を固定で入れるので、新しい test の書き方によっては既存の行を変える事になる | 採用 | AC6 の文言、AC7 (a)（既存の `natural` の mode）、§3 の test の行（新しい helper） |
| F10 | minor | 見張り付きの判定が summary の有無だけに依る | 採用 | D-2 の見張り付きの判定 |
| F11 | minor | 混ざった行で合計と欄の和が合わない。「区分」の語が 2 つの意味 | 採用 | 「未分類」の欄、行を「工程」・列を「欄」と呼び分け、AC4 |
| F12 | minor | 全回帰ゲートの除外の理由を file の単位の事実で書き、代替証拠が届かない範囲を書く | 採用 | §5 の除外の理由、U-4 |
| F13 | minor | 道具と見張りを 1 本にする理由が無い。緑の時の所要は R1-2 の問い | 採用 | §2.4 の判断 2、D-4 と AC3 から緑の時の所要を外した |
| F14 | minor | 仕様の小さな穴（`-Label` の数、`-Json` の判定の形と既存の file、`schemaVersion` 2、`duration` の無い時間切れ、書き手を妨げない事の確かめ方、Ctrl+C、README の置き場所、`flow.md` の文言、合計に入らない物） | 採用 | D-1、D-2、D-5、AC1、§2.6 の実装制約、§3 の README と `flow.md` の行 |
| PR-1 | 目的レビュー | 同じ記録からは何度数えても同じ値になる（実行時の時刻や環境に依らない） | 採用 | S1、AC2 |
| PR-2 | 目的レビュー | 内訳は目的の 4 項目に限る | 不採用 | 「起動前」と「未分類」は、合計を欄の和で閉じるために要る。目的の括弧の 4 つは test 以外の時間の例示で、欄を 4 つに限る意味では書いていない。欄の定義は選べない（option を作らない） |
| PR-3 | 目的レビュー | その他の保証（数えられない物を 0 や推定で埋めない、test の時間が他の欄に混ざらない、間隔に依らない、前後を同じ道具・同じ定義で測る、呼び方と判断が前後で同じ）と作らない物（記録への欄の追加、間隔を短くするだけの対処、flag、PR への自動の書き込み、スライスをまたぐ集計） | 初稿に在る | I2〜I4、D-6、UC2。作らない物は §1 の対象外に明記した |
| PR-4 | 目的レビュー | 「無くす」の合否の値、前後を何回ずつ測るか | 初稿に在る（F2 で値を改めた） | AC7、AC9 |

- 目的・利用者の欄は変えていない（目的レビューのやり直しは不要）。
- 影響する A2 観点の再レビューの要否: 不要。F1〜F14 は全てアーキテクチャゲート自身の指摘への反映で、直し方は指摘の提案の範囲に収まる。外部計画レビュー（Draft PR）で修正差分を読む。
- 照合の試行: 対象外（判定 C の照合 script を持たない）。

## 6. Phase B 実装結果

未着手

## 7. Phase C

未着手

## 8. Phase C'

未着手

## 9. Phase D

未着手
