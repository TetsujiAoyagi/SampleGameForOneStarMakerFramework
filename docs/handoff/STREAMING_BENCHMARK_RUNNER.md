# Streaming 純政策ベンチマーク: Oracle と件数 Runner（S-9a-2）

## 0. メタデータ

- type: `slice` / status: `A`（A2 を反映した統合案、未凍結）
- branch: `codex/streaming-benchmark-s9a2`
- implementation base commit: `61a1b6adf40c8f83b58778fd7cc5bfc2eec59617`
- implementation head commit: `未固定`
- A3 凍結記録: 未凍結
- risk: normal。owner: root。created: 2026-11-29。expires: 2026-12-31 または置換 revision。
- harvest to: `docs/handoff/STREAMING_POLICY_BENCHMARK.md` §4・§5（次スライスへの契約）。
- Phase A snapshot / B result / evidence / C' blind bundle: 未生成。取得案内は後続担当に引渡し、公開欄に内部値を置かない。
- 引継ぎ票: A3 統合・外部計画レビューと owner の凍結裁定が必要。凍結前に B を開始しない。

## 1. 目的と対象外

- 目的: Streaming の純政策ベンチマークで、実 Controller を測る前に、距離政策の期待集合と件数計測が小さい決定的な入力列で正しいことを確かめる。
- 利用者: 後続スライスで Controller の件数を測り、その結果を判定する開発者。
- 対象外: 24 workload と結果、予算合否、時間・確保、実 backend の妥当性、Runtime・共通 Harness・Telemetry・DebugStudio の変更。
- 現況: S-9a-1 の模型は program §5.1 で固定済み。Add/Remove は正の遅延で配送され、配送時に Controller の await 継続が同期実行される。模型は要求履歴・priority を持たず duplicate は完了済み task を返す。zero delay はこの runner の入力範囲外とする。実 backend の取消や失敗を再現しない。
- UC: 開発者が test fixture と focus の Tick 列、停止 Tick、候補、settings、正の Add/Remove 遅延、観測終了 Tick を開発時に宣言する。決定的な異なる入力列で計測器を検証するため各入力が必要。集合、完了、各件数と収束は自動導出し、期待値は手計算した test 側の定数として与える。実行時の手入力・設定画面は不要。

## 2. 意思決定と受け入れ境界

- 問い: Controller と模型が接続でき、独立した集合 oracle と件数 runner が、手計算可能な時系列の正常・異常を正しく識別できるか。
- 不変条件 I1: Oracle は Controller、既存距離 helper、Controller の並べ替え・要求実装・backend の状態を呼ばない。候補中心と focus の XZ 座標と半径から二乗距離を double で計算し、半径の二乗以下なら集合に含める。有限の座標と半径に限定する。精度差により境界が変わりうる一般 float は実物との完全一致を主張せず、自己 test は厳密に手計算できる入力を使う。既存の `GetNearestFocusDistance`、`CompareByDistance`、fixture の `WithinRadius` が共通誤りを持ちうる経路であり使用しない。I2: duplicate 発生を成功に変換しない。模型の duplicate は完了済み task を返し Controller の会計を崩しうるため、その Tick を含め後続の計数は無効。I3: snapshot の差で順序や priority を復元したと偽らない。正遅延と duplicate 不在が差分復元の前提。I4: 未完了の待ち・stale を 0 と扱わない。終了時に未完了として明示する。
- 成立条件: 実 Controller と模型の疎通、手計算の集合と時系列による各測定器の検証、異常を意図的に入れた検出、独立した Phase C による確認。
- Tick k: k=0 は初期状態、k>0 は focus[k] 確定後 `AdvanceTick` を 1 回呼ぶ。配送列は直ちに添字で読み取る。配送後・要求前 snapshot P[k]、`Tick` 呼び出し、要求後 snapshot Q[k] の順。観測の読み口は `IsLoaded` の計数に含めない。正遅延の時のみ Q の新規 pending と P の差で発行 id を求める。stale はその Tick の focus で算出した retain に対し各 Add 配送を検査し、同じ配送内の後続 Remove で未ロードになる場合は 0 Tick。前回 focus を使わない。
- 指標: backlog は Q の desired のうち未ロードかつ Add pending が無い id。最大 in-flight は Q の pending Add 数。問い合わせと要求数は累計差。待ちは desired の連続区間の開始 Tick を 0 とし Add 発行時・ロード時の差を別々に記録、離脱で区間を閉じ未達を記録する。再入時に既に loaded かつ両 pending なしならロード待ちは 0、発行待ちは「発行不要」。Add pending なら新たな発行を待たず完了を記録し、発行待ちは「発行不要」とする。ロード達成は配送途中の一瞬ではなく P または Q の loaded で確認し、同期限 Add→Remove の一瞬だけでは達成としない。Remove 完了後に再 Add が必要な場合はその実発行を数える。発行可能は P の desired かつ未ロード、Add/Remove pending とも無しの id で、枠満杯でも個々の候補として含む。長い未発行は P の発行可能 id が Q でも未発行である連続 Tick 数を最大化し、即発行は 0、2 Tick 見送って発行は 2 とする。距離順違反は P の発行可能集合のうち、発行された id より距離が小さい未発行 id の組数（同距離は違反としない）。順序や priority の検査ではない。
- stale 残留: retain 外で配送した Add ごとに開始し、配送順中の Remove または後続 Tick の未ロードで終了、Tick 差を記録。途中の retain 再入は取り消さず別状態として記録する。観測末まで未ロードにならなければ未完了として明示。保留中 Add に既に Remove がある同期限配送は 0、配送後に初めて Remove を出す場合は正の遅延分。
- 収束: 停止 Tick s の P から開始し、P[k] で desired ⊆ resident ⊆ retain、Add/Remove pending が共に 0、かつ k の Tick が要求を出さない最初の k を、事後確認した収束 Tick とする。収束 Tick 数は k-s。確認 Tick に出た要求が 1 件以上なら収束ではない。終了時未成立は未収束。指定された閉区間 [a,b] は収束とは独立に集計する。各 Tick の Q の retain 外 resident 数と Add・Remove pending 数、P→Q の Add・Remove 要求数を別々に合計し、無効・未完了も別に返す。観測が b に達しなければ窓全体を未完了とする。後続の終端 50 Tick はその workload が窓を指定する。
- 受け入れ条件:
  1. 実 Controller + backend、1 候補 Add 3/Remove 1、maxInFlight 1: Tick 0 内 Add、Tick 3 配送後 loaded、Tick 3 で遠方へ移り Remove 発行、Tick 4 未ロード・両 pending 0。各 Tick の P/Q、要求累計と duplicate 0 を手表で照合。もう 1 列は Add 3 / Remove 1、maxInFlight 1、Tick 0 内・1 外・2 内・3 内・4 以降内。Tick 0 Add、1 Remove、3 の配送順 Add→Remove、同 Tick に再 Add、6 に Add 完了、要求累計 Add 2 / Remove 1、duplicate 0。P/Q の loaded と両 pending も手表で確認する。この列は finally の枠解放と再収束の確認であり、Remove ガード単独の証明ではない。
  2. oracle: 非対称座標、複数 focus 和集合、半径の内・境界・外、Y を変えても不変、同距離、空でない候補での空集合を、Controller/helper を通さない固定期待集合と照合。半径境界の比較と複数 focus の和の誤りを検出する失敗 fixture を含める。
  3. runner: 明示的な時系列から発行、照会差、最大 pending、backlog、連続待ち、距離違反（遠い id 発行・近い id 未発行の 1 組、同距離 0）、即発行 0 と連続 2 Tick 見送り、収束・未収束、区間残留の全値を個別の期待定数と照合。各 Tick の集合も照合し、同数だが ID が違う場合、前 Tick の持ち越し、同一入力の繰返しを検出する。失敗時は Tick と期待・実際の ID 差、値を出す。意図的な不正列を投入し期待値との不一致と無効状態を確認する。測定器の期待を oracle や Controller に計算させない。
  4. stale: Add 3/Remove 1、1 id、Tick 0〜2 retain 内、Tick 3 外では Tick 3 Add 配送が stale、Tick 3 Remove 発行、Tick 4 未ロードで残留 1。別列では Tick 3 前に Remove が発行済みで Tick 3 に Add→Remove が配送され残留 0。再入と終了時未完了も照合。
  5. duplicate の 3 種の少なくとも各 1 件はその Tick を FAIL・以後無効と記録、後の値を有効扱いしない。正遅延で snapshot 差から再構成した id と、test 用の既知の要求列を照合。配送 view は次の AdvanceTick 前に消費する。
  6. 実装は Streaming の test 領域に閉じ、Runtime、asmdef、共通 Harness 等に変更しない。`#nullable enable`、日本語の設計意図と test の保証を記述する。
- B4 導出案（予算凍結は S-9a-3）: 停止 Tick s の P で `need` = desired のうち未ロードまたは Remove pending の個数、M = maxInFlight、A/R は正の遅延、D = max(A,R)。候補・settings 固定、模型への要求は当該 Controller だけ、duplicate・再入例外なし、focus が s 以降固定、各 Tick で Controller を呼ぶ模型の下で、保守上界 `D + ceil(need/M) * A` を提案する。s より前の Add/Remove と、s の retain 外への Remove は遅くとも s+D に配送される（保留 Add への Remove は両期限の遅い方）。s 以後 desired 外への Add は出ず、desired への新 Remove も出ない。s+D には desired の Remove は消え、以後 need 以下の残りを同時 M 件、A Tick 以下の波で運べる。s で loaded かつ Remove pending でない desired は失われない。最後の配送後の同 Tick は要求なしの確認にも使える。前提を満たさなければ式を適用しない。これは静的な導出案で、実 Controller の有限試行だけを証明としない。停止時既存の外側 Add で枠が満杯、両 pending、Remove 中の desired への再入、need=0 安定を手表で検証し、A2・外部レビューが導出を検討する。
- 分割判断: 接続と計測器は独立に失敗しうるが、接続は計測器を実対象へ適用する最低条件で、同じ小さい test と同一 Phase C で判定できる。workload 実測は別スライスのままとする。
- GO: AC1〜6 全件の証拠と全 EditMode の規定結果、構造・差分検査が揃い阻害反証なし。未実行・欠落・異常は GO としない。NO-GO: 条件の反証または必須結果の不成立。Unity プロセス終了結果と XML の結果は別記する。
- 停止: 契約の変更、ゼロ遅延対応、Runtime hook が必要、独立な期待の導出不能、接続の前提が破れる場合は B を止め A に戻す。A3 後の決定記録・例外承認: なし。未決事項: 外部レビューでの B4 上界の検討、C' 担当の予約、owner の凍結判断。

## 3. 責務マップ

- `Tests/Streaming/Benchmark/StreamingBenchmarkOracle.cs` 新規 0→約 100 行: 候補と focus から集合と距離を独立計算。test 内、実行ごとの寿命。Runtime のデータ型のみ依存。
- `StreamingBenchmarkRunner.cs` 新規 0→約 150 行: Tick 順序と実 Controller・backend 接続、snapshot 採取。1 反復の寿命。backend と Oracle を利用。
- `StreamingBenchmarkMetrics.cs` 新規 0→約 150 行: 同一形式の P/Q、配送列、counters と oracle 集合を受け取る純集計。配送 view は次の AdvanceTick 前にコピーする。実接続と手書きの異常列の両方が同一集計経路を通る。test は配送を記述し、期待値を集計器や oracle から生成しない。
- 対応 test 群 新規 0→約 350〜500 行: 手表と異常列、実 Controller 接続。test case がそれぞれ独立した保証を持つよう分ける。500 行・3 責務・50% 増を超える場合は理由を構造レビューで再評価。
- 既存 backend 416 行: 原則変更なし。履歴追加なし。新規型は既存 `OneStarMaker.Tests` 内、公開 API と asmdef を増やさない。

## 4. 実装計画

接続 test を先に作り、その後 Oracle と固定期待、runner と既知列の自己 test を作る。観測不能な順序・priority を要求しない。B は Editor compile まで、Unity test は C。差し戻し時は §2 の停止線に従う。

## 5. テストとレビュー計画

- 固定 fixture は各 AC ごとに case ID と入力、Tick 毎の期待 P/Q・配送・値を test 内に手書きし、判定 C が一覧と test の対応を確認する。非ゼロ値だけでなく 0・未完了も明示する。B4 の少なくとも M=1、A=2、R=2、s の P が desired 2 個とも loaded かつ Remove pending の場合、need=2、D=2、上界 6 を手計算する。need=0 で保留なしの安定状態の実収束は 0、上界は 2 として過大評価を許す。
- 差し戻し起点 filter: `OneStarMaker.Tests.Streaming.Benchmark`。判定必須: 上記 fixture 全件と最終全 EditMode。全回帰除外なし。C は XML の実行名と各 AC への対応を確認し、0 件・欠落・失敗を不合格とする。名前の接頭辞だけを証拠としない。
- Phase C: `pwsh tools/run-tests.ps1 -Filter OneStarMaker.Tests.Streaming.Benchmark` と `pwsh tools/run-tests.ps1`。Editor バージョン、head、XML・log・step と runner exit / Unity exit を保存し独立判定。実行前に Harness README の native stall 停止規則を読む。動作確認は B 完了後に新 session が対象 head の小さい疎通を実行して生記録を残す。未知の接続経路は未確認、初回確認は Phase C。疎通できなければ基盤・契約・実装欠陥を分け A へ戻す。
- 高コスト証拠: 最終全 EditMode。独立期待は AC の手表と test 定数、XML/log/step を固定対象とする。照合 script は不要（固定された小規模 case と test 名・結果・AC 対応表を C が直接照合）。fixture 本体と期待値は通常の test code、判定 evidence は Artifact Storage の規則に従う。
- 人間の視覚判断: なし。機械検査: `pwsh tools/docs-audit.ps1` と `pwsh tools/contract-audit.ps1`。
- A0/A1: Codex / OpenAI。C' は B・判定 C と別系列の未関与担当を後で指定する。

### 5.1 A2 の独立レビューと A3 の採否

目的レビュー（GPT-6.2-sol / OpenAI、目的と利用者原文 hash `6aae08a2b558a1edbc518af3a0ca4c1cd76b446986222d967bc29fcf008655f3`）: 同数異 ID、境界、反復、診断を採用する。実 Controller は目的レビューの最小案では不要だが、模型と実対象の適合確認は依頼の明示条件のため採用しない。利用者の実行時の座標入力や手計算は不要とし、fixture 開発時の宣言と区別する。

アーキテクチャレビュー（GPT-6.2-astra / OpenAI、base `61a1b6adf40c8f83b58778fd7cc5bfc2eec59617`、copy SHA256 `bc26be7bd5111f0371ba84789e6aafeaf0cb9f832a78cf15757b405eee0e9c9f`）: 未発行 Tick、未収束の窓、集計の入力境界、再入の待ち、B4 導出時期、接続 test の観測限界を採用。変更後を同担当が copy SHA256 `4157bcb67a305c6c92a0c50f105e4b3588aa945e979f613ccc7b1af9074524bd` で再レビューし、B4 に Controller 単独所有等の前提、発行可能集合、既 loaded 再入と同期限配送のロード達成時点を明示する指摘を採用した。修正は対象観点の明確化であり新たな責務を増やさない。

## 6. Phase B 実装結果

未着手。動作確認: 未実施。

## 7. Phase C

- 状態: 未実施

## 8. Phase C'

- 状態: 未実施

## 9. Phase D

未着手。Evidence の保存・取得・引渡し、harvest と task 終了は後続担当が行う。
