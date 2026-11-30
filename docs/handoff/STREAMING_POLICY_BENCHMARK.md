# Streaming の純政策ベンチマーク（S-9a）の小計画（`STREAMING_POLICY_BENCHMARK`）

> type: program
> ステータス: **A0 の計画。実装キューではない。** S-9a を 8 つの小スライスに分ける（測定 4 本、測定器の補強 2 本、Telemetry の修正 2 本）。各スライスは着手時に `slice` の HANDOFF を切る。S-9a-1（測定用 backend）は PR #218、S-9a-2（oracle と件数の runner）は PR #229、S-9a-2b（pending 入力検証）は PR #230 で完了。定義と後続への申し送りは §4・§5 に置く。
> 位置付け: [SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md) §6 の S-9a。S-9b・S-9c は含まない。
> owner: root（依頼者）。created: 2026-11-27。期限: 2026-12-31、または各スライスへの取り込み。
> harvest 先: `docs/streaming/STREAMING_CURRENT_SPEC.md` §6（測定記録）、`SEASON_WORLD_DESIGN.md` §6 の S-9a の行と S-9c への入力、`unity/Assets/Docs/Architecture/21-scene-streaming.md` §9（計測の口の現況）。全スライスの harvest の後に本書を `git rm` する。
> Phase C / C' の欄は持たない（各スライスの HANDOFF が持つ）。`docs-audit.ps1` 検査3 の対象にしない。

## 1. owner の決定

| 日付 | 決定 | 効果 |
|---|---|---|
| 2026-11-27 | S-9a だけを S-5・S-8a より前に出す。S-9b・S-9c は入れない | `SEASON_WORLD_DESIGN.md` §1・§6 に反映済み |
| 2026-11-27 | 測定の中で Telemetry の不備を一覧にする。Streaming の中に閉じる計測の口は S-9a で直し、Telemetry の基盤側は後続へ送る | §3 |
| 2026-11-27 | A1 初稿（S-9a を 1 スライスで行う案。新規 code 約 1,400 行）は大きい。もっと細かく切る | §4 の測定 4 スライス。初稿の「分割しない」案は捨てた |
| 2026-11-27 | 実行時の Telemetry の修正も S-9a の列に入れる（Controller の読み口と、Streaming の Telemetry の 2 本） | §4 の S-9a-5・S-9a-6。「後続（S-9b の Phase A）へ送る」だけの扱いをやめた |
| 2026-11-27 | PR #218 の外部計画レビューの推奨を採る | S-9a-1 の採否（S-9a-1 の HANDOFF §5.1。HANDOFF は削除済みで、PR #218 の git の履歴にある）。P5: system ごとの Tick 時間と frame ごとの確保量は UpdateSystem / Profiler の独立した計画で持ち、S-9a-6 の完了条件に混ぜない。P1・P2（時間と確保の予算、対象の機械）は S-9a-4 まで保留。§4 の後続スライスへの提言は各スライスの A1 の入力にする |
| 2026-11-30 | PR #229 の外部レビューの指摘（作れない pending を有効と扱う列がある）は S-9a-2 の blocker にせず、S-9a-3 の実測の前に別の小スライスで直す | §4 の S-9a-2b |

文書にモデル・製品の担当割当を書かない（owner 指示）。

## 2. 現況（base `61b60e63`、2026-11-27 の `origin/develop`）

- **政策の計算。** `WorldStreamingController.Tick`（`Runtime/Streaming/WorldStreamingController.cs`、301 行）は、Tick ごとに候補列を全件走査する。候補 1 件につき `Backend.IsLoaded` を 1 回呼び、注視点の数だけ XZ 距離を計算する。desired を距離の昇順に並べ、retain の外のロード済みと in-flight の Add に `RequestRemove` を出し、`MaxInFlight` の空きの分だけ `RequestAdd` を出す。
- **Tick ごとの確保（コードの読解。測定ではない）。** Tick のたびに `List` 1 つと `HashSet` 4 つを new している。定常でも 0 にならない見込みである。
- **時間の概念。** Controller は時刻を持たない。Tick の間隔は呼び出し側が決める。SampleGame では `SessionWorldStreamingDriver` が `UniTask.Delay` の loop で 0.2 秒ごとに呼ぶ。
- **in-flight。** `_inFlightAddCells` / `_inFlightRemoveCells` は private で、件数を読む口が無い。`MaxInFlight` が制限するのは Add だけである。retain の外へ出た in-flight の Add は、完了するまで枠を占める。
- **既存の test。** Controller の test は `WorldStreamingControllerTests`（11 件）と `WorldStreamingControllerMultiFocusTests`（3 件）で、数十候補の格子の正しさを見る。件数を変えて時間・確保を測る test は無い。
- **今の FakeBackend と fixture で組める物・組めない物。**

  | 軸 | 今の口 | 組めるか |
  |---|---|---|
  | 候補 1,000 / 10,000 | `StreamingCandidateFixtures.DenseGrid(width, height)`。identity は重複しない | 組める（40×25、100×100） |
  | 単一 / 複数 Focus | `Tick(Vector3)` と `Tick(IReadOnlyList<Vector3>)` | 組める |
  | 静止 / 等速 / テレポート | 注視点は test が Tick ごとに渡す値 | 組める（Tick の番号の純関数にする） |
  | desired 疎 / 密 | `StreamingCandidateFixtures.Settings(...)` の半径 | 組める |
  | Add の完了でロード済みになる | 完了してもロード済みにしない。test が `SetLoaded` を手で呼ぶ | **足りない** |
  | 完了の時点を時間で決める | `CompleteRequestAdd(id)` を 1 件ずつ呼ぶだけ | **足りない** |
  | `IsLoaded` の照会数 | 数えていない | **足りない** |
  | 長い実行での確保 | 履歴が無制限の `List`、保留ごとに `UniTaskCompletionSource` を new | **足りない** |
  | 二重要求の検出 | 保留中の Add への再 Add だけ例外 | **足りない** |
  | 保留中の Add への Remove | 関係の模型が無い | **足りない** |
  | 保留中の Remove の一覧 | 無い | **足りない** |

  `FakeStreamingBackend` は既存の test（FW の 3 file と SampleGame の 2 file）の前提なので変えない。足りない口は測定専用の backend が持つ（S-9a-1）。

## 3. Telemetry・計測の口の不備

§6 の S-9a の行が求める値ごとに、今の Telemetry（`AppTelemetry` へ record を書く経路）と計測の口（それ以外で値を読める API）で取れるかを調べた。

| # | 値 | 今の口 | 取れるか | 扱い |
|---|---|---|---|---|
| D1 | Tick 時間 | Streaming の Tick を測る span も sample も無い（`TelemetryStartType` は 9 個で Streaming の名前が無い）。`ProfilerSummary` の `cpuMs` は frame 全体。UpdateSystem に system ごとの時間は無い | 取れない | S-9a-4（test 側の測定器） |
| D2 | 1 Tick の GC allocation | Telemetry は `GcSpike`（Gen0 の回収回数の差分）と managed heap の大きさだけ。test では `GC.GetAllocatedBytesForCurrentThread` の前例がある（`VfxSystemTickAllocationTests`） | Telemetry では取れない | S-9a-4（test 側の測定器） |
| D3 | `IsLoaded` の照会数 | どこも数えていない | 取れない | S-9a-1（測定用 backend） |
| D4 | 収束までの時間 | Controller は desired を公開しない。SampleGame の `GetResidentCellIdentities` は resident だけで、呼ぶたびに全件を再照合して配列を確保する | 取れない | S-9a-2（test 側の oracle） |
| D5 | in-flight 数 | Controller の集合は private | 取れない | S-9a-1（backend から見た保留数で測る）。Controller の読み口は S-9a-5 |
| D6 | backlog、最古要求待ち時間、starvation | 無い | 取れない | S-9a-2 |
| D7 | duplicate request、stale completion、cancel 後残留 | 保留中の Add への再 Add を例外にするだけ | 取れない | duplicate は S-9a-1、stale と残留は S-9a-2 |
| T1 | 実行時に上の値を Telemetry として出す | §21 §9 の「Controller が定期 emit」は未実装。Streaming 用の名前も payload 形も無い | 取れない | S-9a-5（読み口）と S-9a-6（Telemetry） |
| T2 | 実行時の Tick 時間の帰属 | `UpdateLayerIds.Streaming` / `StreamingLayerOrder` の参照は定義 file の外に 0 件。SampleGame の driver は自前の loop で Tick する | 取れない | S-9a の外（下の「S-9a に入れない物」） |
| T3 | 実行時の確保量 | frame ごとの確保 byte 数を出す record が無い | 取れない | S-9a の外（同上） |
| T4 | DebugStudio での Cell 状態の観測（§21 T-08） | resident の一覧は SampleGame の HUD 用の口だけ | 取れない | S-9a-6 |
| T5 | Cell のロード時間、cancel・保留 unload の数（S-9b の値） | Cell の `SceneLoad` / `SceneUnload` span は Verbose で出る。件数を出す口は見当たらない。`Runtime/SceneSystem` は PR #216 が変更中 | span は取れる | S-9a の外（S-9b の Phase A で測り直す） |

- **測定のスライスで直す物（D1〜D7。S-9a-1〜4）:** 値を test の中で読めれば足りる。変更は `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/` に閉じる。**S-9a-1〜4 は Runtime の code を変えない。** 測る Controller は `develop` の物そのままである。
- **Telemetry のスライスで直す物（T1・T4 と D5 の Controller の読み口。S-9a-5・S-9a-6）:** 値を実行時に外へ出す。S-9a-5 は `Runtime/Streaming` の中に閉じる。S-9a-6 は Telemetry の基盤（名前、payload 形、wire、DebugStudio の表示）を増やすので、同じ領域を変更中の PR #216 の merge の後に着手する。
- **S-9a に入れない物（T2・T3・T5）:** system ごとの Tick 時間と frame ごとの確保量は UpdateSystem と Profiler の側の機能で、Streaming に閉じない。SampleGame の driver が UpdateSystem に登録されていない事の扱いも含めて、UpdateSystem / Profiler の独立した計画で持つ（owner 決定 2026-11-27。§6 P5。その計画はまだ無い）。T5 は S-9b の値で、S-9b の Phase A が持つ。
- 測定の中で見つかった不備は、各スライスがこの表に足す。

## 4. スライス列

1 スライス = 1 ブランチ = 1 HANDOFF。S-9a-1〜4（S-9a-2b・2c を含む）は test の code だけで、asmdef は既存の `OneStarMaker.Tests` を使う。行数は test を含む見込みである。

| # | 答える問い | 作る物 | 見込み | owner の裁定 | 前提 |
|---|---|---|---|---|---|
| **S-9a-1** 測定用 backend | 測定用 backend の模型は、定義どおりに完了・ロード済み・計数を返すか | `StreamingBenchmarkBackend`（Tick 番号で完了する模型、`IsLoaded` と要求の計数、duplicate の検出、保留の一覧）と自己 test | 約 400 行 | 不要 | なし |
| **S-9a-2** oracle と件数の runner（**完了**、PR #229） | Controller を呼ばない oracle と runner は、小さい格子で収束・backlog・待ち・starvation・stale・残留を正しく数えるか | `StreamingBenchmarkOracle`、`StreamingBenchmarkRunner`、`StreamingBenchmarkMetrics`（件数だけ。時間と確保は測らない）、実 Controller の列と手書き列の自己 test（定義は §5.3・§5.5） | 実績 988 行（本体 374、test 614） | 不要 | S-9a-1 |
| **S-9a-2b** 件数の測定器の入力検証の補強（**完了**、PR #230） | 件数の測定器は、模型が作れない pending を含む観測列を、現れた Tick で入力不正に分類するか（合法な同期限 Add→Remove と、政策の悪い結果は拒まない） | `StreamingBenchmarkMetrics` の P→Q の検査と正例・負例の test（§5.3・§5.5） | test-only | 不要 | S-9a-2 |
| **S-9a-2c** 長い観測列と記録の基盤（未着手） | 既存 Metrics の意味を保ち、長い列を有界な live state で集計し、記録を欠損・破損と区別して再読込できるか | 逐次集計と固定窓 API の互換、動的終端窓、実観測に基づく記録と復元・経路、独立期待の小列・長列・失敗例。24 workload の本測定と B1〜B4 の政策判定は含めない | 未見積もり。着手時 A1 で見直す | 不要（A3 の通常の凍結判断を除く） | S-9a-2b |
| **S-9a-3** 件数の測定 | 今の Controller は、24 workload で件数の予算（B1〜B4）に収まるか | workload と位置、数値適用域、予算判定、2c の記録を使う独立照合、`[Explicit]` 測定と結果。政策の予算超過も測定結果として保存 | 未見積もり。2c 完了後の A1 で見直す | 不要（B1〜B4 は機械に依らない。A3 の通常の凍結判断を除く） | S-9a-2c |
| **S-9a-4** 時間と確保の測定 | 今の Controller は、対象ハードウェアで時間と確保の予算（B5・B6）に収まるか | 時刻と確保 byte 数の取得口（注入）、nearest-rank の統計、その自己 test。同じ 24 workload を測る。確保量は全 Tick・要求を出した Tick・静かな Tick に分けた分布を記録し、backend の費用（completion source 等）を含む値と Controller だけに帰属する値を分ける。暖機、反復の単位、測定器自身の overhead、Editor と Profiler の条件を A3 で固定する | 約 300 行 | **必要**（B5 の値と対象ハードウェア、B6 の値。着手時の A3 まで） | S-9a-3 |
| **S-9a-5** Controller の読み口 | Controller の in-flight・desired・backlog の件数を、Tick の計算を変えずに外から読めるか | `WorldStreamingController` の読み口（どの値を出すかは S-9a-3 の測定で要ると分かった物に限る）と test | 未見積もり（着手時の A1） | **必要**（公開 API の追加。risk は `high`） | S-9a-3 |
| **S-9a-6** Streaming の Telemetry | 純政策の件数（Controller の読み口の値）を実行時に Telemetry として出し、DebugStudio で見られるか。§21 の T-08 のうち、emit と表示の基盤だけを先行する。実コンテンツの値（cancel、保留 unload、実ロード時間）と T-08 の完了の宣言は S-9b に残す | Streaming 用の `TelemetryStartType` と payload 形、定期 sample の emit、wire と DebugStudio の表示、`12-telemetry.md` / §28 の更新 | 未見積もり（着手時の A1） | **必要**（Telemetry の契約の追加） | S-9a-5 と、PR #216 の merge |

- 測定の切り方の理由: 1〜2 と 2b・2c は測定器で、測定器が正しいかという問いは Controller の測定結果と独立に判定できる。2c の逐次化は既存 Metrics の意味を変えずに行う別の変更であり、保存・再読込も政策の結果とは別に失敗しうる。2c は政策の判定器や汎用 trace 基盤を作らず、3 は 2c の成立を前提に workload・数値適用域・予算を扱う。3 の政策結果は模型と入力に対する模擬時間の値で、CPU・memory・disk の費用は実行環境に依存する。4 は時間・確保の予算と対象ハードウェアについて owner の裁定が必要。
- 分割は owner が 2026-12-01 に承認。PR #231 の外部計画レビューを受けた判断であり、2c の A1・A2・A3 を完了した意味ではない。2c の着手時に専用 HANDOFF を切り、検証経路・資源上限・記録形式と後続への受渡しを設計する。3 の既存計画は未凍結で、2c 完了後に実装 base と A1 を見直す。
- **2c の A0 入力:** 既存 `Measure` の固定窓・結果・無効列の意味と既存 tests を保ち、長い列の集計で Tick 数に比例して live state を増やさない入口を用意する。旧入口の `Result.Ticks` は互換のため保持してよい。duplicate の後発優先、最初の入力不正までの診断、無効時の未確定、収束の相対値、収束 Tick 自身を含まない動的窓を、共通コード同士の比較だけでなく独立した手表の正負例で確かめる。retain-only の帯もここで検証する。追跡中の stale 等を含め、候補数に対して保持を制限できる根拠と適用範囲を A1 で示す。
- **2c の記録の境界:** 予定と実際の入力を照合できる候補・設定・focus、P/Q の Tick と実際の snapshot、順序付き配送、累計、終了と欠測の情報を、後で別の担当が読めるよう保存する。P/Q を配送から再構成した値で代用しない。完全 snapshot と差分を容量・実装・復元の検証可能性で比較して 1 形式を選び、形式の版、identity、破損・中断時の拒否を定める。記録からの復元と配送の整合・小さな合成列の期待は 2c の自己検証。B1〜B4 の政策判定、24 workload の数値一致と本測定は 3 が持つ。raw は観測元自身の誤りを独立証明しない。
- **2c の実行経路:** 小さい case で Explicit の選択、保存・再読込、同一 invocation の XML/step/記録との結合を確認し、長い列と最大規模を模した pilot で live memory、累積 allocation、wall time、disk の負荷を別々に観測する。pilot の内容と上限・停止規則・証拠の扱いは 2c の A1 で固定し、24 workload の本結果を先取りしない。XML や step 単体は Git SHA を証明しないため、対象版と checkout の事前・事後の状態を別途結ぶ。必要な Unity test は Phase C。実行可能性や実測値はまだ確認していない。
- **3 の入口と照合:** 2c の GO と成果の取得・閲覧が成立し、記録形式・資源制約・未確認事項と最新 base を確認して A1 を再開する。3 が 24 件の manifest、実入力の照合、float/double の一致域、B1〜B4 と証拠の完全性を定める。政策 FAIL も有効な測定結果として保存し、結果を見て予算を変えない。取得不能や条件不成立の扱いは 3 の A1 で定義する。
- 各スライスが判定 C の offline script と合成期待値を凍結する方式を採る場合、外部計画レビューの反映後・A3 凍結直前の照合の試行をそのスライスで行う。別スライスの試行を流用せず、環境が成立しない時は未実施と記録する。
- S-9a-3 の結果だけで S-9c の入力になる項目（照会数、収束、starvation、duplicate、残留）がある。S-9a-4 を待たずに harvest する。
- Telemetry の 2 本を測定の後ろに置く理由: 読み口に何を出すかは、件数の測定（S-9a-3）で実際に使った値から決める。先に公開面を決めると、使わない値まで契約になる。S-9a-5 は他の 2 ラインと重ならないので S-9a-3 の後すぐ着手でき、S-9a-4 と順序の依存は無い。S-9a-6 は S-9a-5 の読み口を使い、PR #216 と同じ file を触るので merge を待つ。着手時に、最新の `develop` と責務の境界を照合し直す。
- S-9a-5 が Controller に読み口を足した後に時間と確保を測る（S-9a-4 が後になる）場合、S-9a-4 は読み口の追加が Tick の時間と確保を変えていない事を、追加の前後の commit で測って確かめる。
- S-9a-3・S-9a-4 への提言（PR #218 の外部計画再レビュー。各スライスの A1 の入力で、まだ決定ではない）:
  - **規模の比較（S-9a-3）:** 1,000 候補の格子（幅 4,000）では、複数 Focus の最大の x は 1,500 で、テレポート先は x = 4,000 の境界の上になる。10,000 候補では内側である。密の workload は desired / retain の数と境界での欠け方が 2 つの規模で違うので、候補数だけの比較にならない。24 workload は捨てず、Tick ごとの desired / retain / resident の数と移動の区間を記録する。候補数だけを比べる問いを立てる時は、同じ局所の配置・経路・desired / retain を持つ組（遠くの候補だけを増やす等）を別に選ぶ。今は workload を増やさない。
  - **時間と確保の測り方（S-9a-4）:** 引き算で測定器の費用を消した値を正本にしない。(A) 同じ backend を使った `controller.Tick` 全体の実測を正本にする。(B) backend だけを同じ条件で再生した値を診断として併記する（同じ候補、ロード済みと保留の状態、`IsLoaded` の呼び出しの列、要求の種別と順序。trace は測定の外の別の反復で取り、測定中に呼び出しごとの timer や履歴を持たない。Controller の await と継続の登録を含まない等の差を明記する）。(C) 測定器の空の区間の overhead を健全性の確認にする。p99(A) − p99(B) は Controller の p99 ではない。B が大きければ帰属を「分離不能」とし、A を「Controller と模型 backend の呼び出し経路」の値として扱う。Runtime に計測の hook を足さない。
  - **集計の区間（S-9a-4）:** 静止の開始直後のロード、移動・テレポート中、止まった後の収束、収束後の 50 Tick を別に集計する（全 Tick の p99 だけだと、密の長い収束が移動中の spike を薄める）。区間ごとに標本数、反復数、中央値・p95・p99・最大、要求数を残す。標本が少なくて p99 が最大と同じになる区間はそう明記し、反復で補う。確保は 1 Tick あたりの byte と、5 Hz での 1 秒あたりの平均 byte を分ける。対象の機械が指定される前に、実機での合格を主張しない。予算外は測定スライスの失敗ではなく S-9c への結果である。
- 未検証の参考（2026-11-27 の凍結前の探索。Controller と模型を python に写して試した物で、**C# の結果ではなく、script も出力も保存していない。** 具体的な数値は残さない。後続の A1 が仮説として読み、要る物は小さい C# の test で確かめ直す）:
  - §5.2 のテレポートの文は 2 通りに読める（20 回目の行き先が始点になる読みと、離れた側で止まる読み）。等速の「止まった Tick」も同じ。S-9a-3 の A3 までに、注視点の位置を Tick の式で書く。
  - 10,000 候補の複数 Focus では、ある注視点のテレポート先が別の注視点の始点と重なる。跳んでも desired のままの候補が出る。
  - §5.2 の「注視点 1 つの desired は約 9 / 約 200」は、始点が cell の中心か境界かで変わる。実数は S-9a-3 で oracle が数える。
- S-9a-1 の Phase C から後続の A1 に入れる事（2026-11-29。どれも S-9a-1 の凍結条件の違反ではない）:
  - **N1（S-9a-4）:** 要求の受付は、completion source の他に、期限ごとの列の辞書の拡張・列の新規作成・列の容量の拡張で確保しうる。同時に存在する期限の数（最大の遅延以下）と 1 期限の件数で上限があり、使い回すので長い実行で伸び続けはしないが、立ち上がりの間は `controller.Tick` の測定の区間の中で起きる。warm-up、冷状態と定常状態、要求を出す Tick と出さない Tick の確保の読みを A1 で固定する。測定値は `controller.Tick` の中の backend の呼び出しを含み、Controller 単独や政策の総 CPU 時間ではない、という区別を保つ。
  - **N2（S-9a-4）:** 戻り値の view を `foreach` で回すと、列挙のたびに enumerator を確保する（`yield` の iterator）。`AdvanceTick()` は測定の外なので S-9a-1 の条件ではないが、runner が測定の区間の中で回すなら添字で読む（S-9a-2 の runner は添字で読んで写す）。
- S-9a-4 の A1 に入れる事（同上）: 計測の外へ出す `AdvanceTick` には、backend の配送だけでなく Controller の await の継続と in-flight の解放も入る。測定値 A は「同期の `controller.Tick` の呼び出しの区間（模型 backend の受付を含む）」で、政策の処理の総 CPU 時間ではないと明記する。配送の時間を測る仕組みは足さない。Editor の条件に UniTask Tracker の off を入れ、UniTask は版ではなく lock の hash を記録する（tag の無い git URL のため）。
- duplicate が出た事そのものを FAIL と記録する。無効な反復を除いて成功の扱いにしない。
- 予算外が出ても、どのスライスも Controller の Tick の計算を直さない（§6 の S-9a の行）。
- Phase B は Editor での compile 確認まで、Unity テストは Phase C。Cloud では Unity を動かさない。

### S-9a-2 から後続へ送る事（2026-11-30）

S-9a-2b で作れない pending の検査を追加した。以下の任意の候補と S-9a-3 向けの項目は引き続き未解決である。

- **S-9a-2b: 作れない pending。** 新規 Add 保留が P の loaded と交わる列と、新規 Remove 保留が P の loaded にも Q の Add 保留にも含まれない列を発行 Tick で拒む。正遅延・観測 ID が候補内という前提に限り、未知 ID・任意 trace の完全性は検査しない。配送の「ロード済みへの Add 配送」は防御的に残すが、有効な prefix を経る列からは新検査が先に拒む。保留なし・逆順配送の拒否は別 fixture で維持する。
- **任意の候補:** AC6 の test は拒否の理由（`Error`）を照合していない場合がある。runner の構築は `removeDelay` が不正でも `nameof(addDelay)` を報告する。`Measure` は `stopTick` と窓の a ≤ b を検査しない。
- **S-9a-2c: ヒステリシスの帯。** retain にあって desired に無い帯を通る Metrics・runner の test は無い。stale の開始、収束の `resident ⊆ retain`、窓の retain 外を desired で計算する誤りは今の test では落ちない。workload はこの帯を通るので、測定の前に確かめる。
- **S-9a-2c: runner の使い方。** runner は Tick ごとに全候補を走査して P と Q の集合を複製し、`Measure` は観測の列全体を受け取る。収束 Tick は列から事後に求まるので、終端の窓（§5.2）をどう指定するかと、10,000 候補・長い列での記憶量と所要は未確認である。
- **S-9a-3: B4 の成立域。** §5.4 の上界は条件付きで、成立域の確認は測定の前に行う。

## 5. スライスをまたいで固定する定義

各スライスが着手時の A3 で凍結する。凍結するスライスを見出しに書く。A3 の前の値は案である。

### 5.1 測定用 backend の模型（S-9a-1 で凍結）

S-9a-1 で凍結し（A3 revision 1、2026-11-27）、PR #218 で実装・判定した（2026-11-29、GO）。S-9a-1 の HANDOFF は harvest の後に削除した。以下が定義の正本で、実装は `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/StreamingBenchmarkBackend.cs`（`internal sealed`、`ISceneStreamingBackend`）、自己 test は同じ folder の `StreamingBenchmarkBackendTests.cs`（test 名の接頭辞 `AC1_`〜`AC10_` が S-9a-1 の受け入れ条件の番号）。

- 実物の SceneDirector（キャンセル窓と保留 unload の両方がある）の再現は主張しない。実物は S-9b が測る。
- **構築。** 候補の identity の列（重複なし）、Add の遅延、Remove の遅延（どちらも Tick 数、0 以上）を受ける。id ごとの状態は構築時に確保する。列が null・空・重複あり、列の要素が null か空文字、または遅延が負なら、構築は `ArgumentException`（派生型を含む）にする。列に無い id（null と空文字を含む）を渡す呼び出し（`RequestAdd` / `RequestRemove` / `IsLoaded` / id ごとの読み口）も `ArgumentException` にする（test の誤用で、duplicate ではない）。
- **時間。** 現在の Tick は 0 から始まり、`AdvanceTick()` で 1 だけ進む。任意の Tick へ飛ぶ口は持たない。
- **Add。** `RequestAdd(id, priority)` は `現在の Tick + Add の遅延` に完了し、その時点で id はロード済みになる。`priority` は読まず、記録もしない。
- **Remove。** `RequestRemove(id)` は `現在の Tick + Remove の遅延` に完了し、その時点で id は未ロードになる。ロード済みの id への Remove の保留中は、完了まで id はロード済みである。
- **保留中の Add への Remove（保留 unload の模型）。** Add は元の時点で完了してロード済みになり、Remove は「Add の完了と `現在の Tick + Remove の遅延` の遅い方」に完了して未ロードになる。両方が同じ Tick なら Add、Remove の順に配送する。
- **遅延 0。** 遅延 0 の Add と、保留中の Add が無い id への遅延 0 の Remove は、呼び出しの中で完了する。状態を反映してから戻り、返る task は完了済みである。遅延 0 で完了した要求は `AdvanceTick()` の戻り値に出ない。duplicate の判定は即時の完了より先に行う（ロード済みの id への遅延 0 の Add は duplicate）。保留中の Add への Remove は、Remove の遅延が 0 でも上の行に従う。
- **配送。** `AdvanceTick()` は、進めた後の Tick が期限の完了を、要求の順に 1 件ずつ配送する。1 件の配送は「状態の反映 → その task の完了」の順で、次の 1 件は前の task の継続が戻った後に反映する（`UniTaskCompletionSource.TrySetResult` が継続を同期に呼ぶ）。戻り値はその 1 回の `AdvanceTick()` で配送した完了だけの列（種別と id。配送が無ければ空）で、backend が持つ buffer の読み取り専用の view である。次の `AdvanceTick()` までだけ有効とし、その後の内容は保証しない。
- **再入。** 配送の最中（task の継続の中）から `RequestAdd` / `RequestRemove` / `AdvanceTick` が呼ばれたら `InvalidOperationException` にする（列に無い id での再入も、再入の検査を先に行う）。拒否した呼び出しは状態も計数も現在の Tick も変えず、拒否の後も backend は通常どおり要求と `AdvanceTick()` を受け、その `AdvanceTick()` の残りの配送は続く。`IsLoaded` と読み口は呼んでよい。継続が自分で捕まえなかった例外を backend は扱わない（UniTask の扱いに従う）。
- **duplicate。** 次の 3 種類を別々に数え、例外は投げず、状態を変えず、完了済みの task を返す: (1) 保留中の Add がある id、またはロード済みの id への Add、(2) 保留中の Remove がある id への Remove、(3) 未ロードで保留中の Add も無い id への Remove。Remove は (2) を先に見る。duplicate に完了済みの task を返すので、duplicate が出た後の Controller の in-flight の会計は実物とずれる（§4 の S-9a-2 の扱い）。
- **計数。** `IsLoaded` の呼び出し、Add の要求、Remove の要求を累計で数える。要求の計数は duplicate を含む全ての呼び出しの数である。計数を 0 に戻す口は持たない（区間の値は読む側が差を取る）。
- **読み口（どれも `IsLoaded` の計数に入らない）。** 現在の Tick、保留中の Add の数、保留中の Remove の数、ロード済みの数、id ごとの「ロード済み / 保留中の Add がある / 保留中の Remove がある」。
- **持たない物。** 呼び出しの履歴、失敗・取消・再試行・優先度の模型、要求ごとに違う遅延、乱数。
- **作りの制約（測定を支配しない）。** identity から状態への索引を構築時に作り、`IsLoaded` と要求の受付で候補や保留の全件を走査・整列しない。保留は期限ごとに要求の順で持つ（Remove の期限は要求の順に単調ではない）。配送の buffer は候補数の 2 倍で確保し、伸ばさない。完了には pool しない `UniTaskCompletionSource` を使う（保留ごとの確保は許容。確保量の確認は S-9a-4）。
- **実装の名前。** 読み口は `CurrentTick`、`PendingAddCount`、`PendingRemoveCount`、`LoadedCount`、`PeekLoaded(id)`、`HasPendingAdd(id)`、`HasPendingRemove(id)`。計数は `IsLoadedCallCount`、`AddRequestCount`、`RemoveRequestCount`、`DuplicateAddCount`（(1)）、`DuplicateRemoveOnPendingRemoveCount`（(2)）、`DuplicateRemoveOnUnloadedCount`（(3)）。Tick と計数は `long`。戻り値の要素は入れ子の `Completion`（`CompletionKind` と id）。
- **判定の記録。** Phase D の決定記録 D1（2026-11-29）: S-9a-1 の XML の集合の `AC2_` は、AC2 の case を分けた `AC2a_`〜`AC2d_` を受け入れる読みで確定した（合否は変わらない）。未確認のまま残った事: 継続が例外を漏らした時に Unity Test Framework の test が落ちるか（S-9a-1 の自己 test は継続の中で捕まえる）。

### 5.2 workload manifest（S-9a-3 で凍結）

| 項目 | 値 | 根拠 |
|---|---|---|
| 候補の配置 | 均一格子。間隔 100、体積は `StreamingCandidateFixtures.CellVolume`。1,000 件 = 40×25、10,000 件 = 100×100 | 既存 fixture の既定値 |
| `maxInFlight` | 2 | 現状仕様の値 |
| 疎 | `LoadRadius` 150 / `UnloadRadius` 250（注視点 1 つの desired は 10 弱。実数は S-9a-3 で数える） | 既存 fixture の既定値 |
| 密 | `LoadRadius` 800 / `UnloadRadius` 1200（注視点 1 つの desired は 200 前後。実数は S-9a-3 で数える） | desired が `maxInFlight` の 100 倍になり backlog が出る |
| Tick の間隔（模擬時間） | 0.2 秒。Tick 数を秒へ換算する時だけ使う | 現状仕様の Tick |
| backend の遅延 | Add は 3 Tick、Remove は 1 Tick | 模型の値。実物の所要時間ではない |
| 単一 Focus の始点 | 格子の幅の 1/4、奥行きの 1/2 | — |
| 複数 Focus（4 つ）の始点 | 幅の 1/8 と 3/8、奥行きの 1/4 と 3/4 の組み合わせ | 注視点の中心は格子の中に残る（1,000 候補のテレポート先は x = 4,000 の境界の上。半径は格子の外へ出る） |
| 静止 | Tick 0 から始点に居続ける | — |
| 等速 | +X 方向へ 1 Tick あたり 50 を 40 Tick 進み、止まる | — |
| テレポート | 始点と、+X 方向へ 2,500 離れた点を 2 Tick ごとに往復し、20 回跳んだ後、跳んだ先で止まる | Add の遅延より短い間隔で離れる |
| 終わり方 | 止まった後、収束 Tick c（§5.3。同じ Tick で事後に確認する）が分かったら、終端の窓を閉区間 [c+1, c+50] とする（案。S-9a-3 の A3 で凍結）。5,000 Tick で収束しなければ「未収束」と記録する | — |

workload は「候補数 2 × Focus 数 2 × 動き 3 × 密度 2」の 24 個。名前は `N{1k|10k}-F{1|4}-{still|linear|teleport}-{sparse|dense}`。SampleGame の所要時間（ロード時間、横断時間）を値の根拠にしない。

記録に添える manifest: 上の値、止まった時点の desired 数と resident 数、Unity の版、UniTask の lock の hash、Editor / EditMode である事、対象 commit、A3 の revision。S-9a-4 はこれに対象ハードウェア、反復数、測定の日時を足す。`SEASON_WORLD_DESIGN.md` §6 の manifest のうち contentSet・配信 bytes・quality tier・解像度・cache は S-9b の項目である。

### 5.3 測る値（件数は S-9a-2 で凍結済み、時間と確保は S-9a-4 で凍結）

**1 Tick の順序（件数）。** Tick k の注視点を確定し、k > 0 なら `AdvanceTick` を 1 回呼んで配送列を添字で写す（k = 0 は初期状態）。oracle をその Tick の注視点で計算し、snapshot P[k]（配送の後、要求の前）を取り、`controller.Tick` を呼び、snapshot Q[k]（要求の後）を取る。snapshot の読み口は `IsLoaded` の計数に入らない。Add と Remove の遅延は正に限る（遅延 0 は runner の入力範囲外）。発行した id は Q の新規の保留と P の差で復元する。発行の順と priority は復元せず、検査もしない。

**観測列の分類。** duplicate（§5.1 の 3 種のどれか）が 1 件でもあれば反復全体を FAIL・無効とする。他の不整合より優先し、その Tick 以後は数えない。先行する入力不正があればその Tick より前の値だけを診断用に残す。次は入力不正として無効にする: P[0] が模型の初期状態（Tick 0、全 id 未ロード、保留なし、累計 0、配送なし）でない、Tick の欠落・重複、P→Q で resident が変わる・既存の保留が消える・要求の累計差と新規の保留の件数が違う、新規 Add 保留が P の loaded に含まれる、新規 Remove 保留が P の loaded と Q の Add 保留のどちらにも含まれない、直前の Q に配送を順に当てた結果が次の P と合わない（Add の配送は保留があって未ロードの id、Remove の配送は保留があってロード済みの id に限る。同じ Tick の Add→Remove は合法）。不正 Tick は数えず、無効結果の窓は未完成で途中値は診断用とする。遠い id の優先と未収束は、入力が整合する限り政策の結果として有効である。観測 ID は候補内という前提で、未知 ID、配送の期限、別の id の間の配送順は検査せず、汎用の trace validator ではない。

| 値 | 定義 |
|---|---|
| `IsLoaded` の照会数 | 各 Tick の呼び出し数（Q と P の累計差）。workload の最小と最大は測定側が取る |
| 収束 Tick 数 | 動きが止まった Tick s の P から調べ、P[k] で oracle の `desired ⊆ resident ⊆ retain`（ヒステリシスがあるので `desired = resident` ではない）かつ backend の Add・Remove の保留が 0 で、**同じ Tick k** の `controller.Tick` が要求を出さない最初の k。値は k−s。観測の末まで満たさなければ未収束 |
| in-flight の最大 | Q の保留中の Add の数の最大 |
| backlog の最大 | 各 Tick の Q で「desired のうち、未ロードで Add の保留も無い」件数の最大 |
| 最古の待ち | id ごとに desired に入り続けた区間（開始 Tick e。離脱の直前か観測の末まで）で、発行待ちはその区間の実際の Add の発行 Tick − e の最大（同じ区間の複数の発行を全て数える）、初回ロード待ちは区間の中で P か Q が初めて loaded になる Tick − e（配送の途中だけの loaded は数えない。開始時に loaded なら 0。後の再ロードで上書きしない）。観測の末まで続く区間の観測済みの値も最大に含め、継続中の区間の数を別に出す |
| 待ちの未完了 | 発行の無い区間は、ロード達成して離脱 = 発行不要、未達で離脱 = 発行なし・離脱、観測の末まで継続 = 発行なし・継続中。ロード未達の区間は、離脱 = ロード未達・離脱、観測の末 = ロード未達・観測中断。確定した 0 と混ぜない |
| starvation | 2 つを分けて数える。距離順の違反: P で発行できる desired（未ロードで Add も Remove も保留していない。枠が満杯でも含む）のうち、同じ Tick に発行された id より距離が小さく発行されなかった id の組の数（同じ距離は違反でない）。長い未発行: P で発行できる id が Q でも未発行である連続 Tick 数の最大（すぐ発行 = 0、2 Tick 見送って発行 = 2）。発行できない Tick、desired からの離脱、発行で連続を切る |
| stale completion | その Tick の注視点の retain の外で配送された Add の件数と、未ロードになるまでの Tick 差の最大。同じ配送の中の後の Remove で外れれば 0。途中で retain に戻っても取り消さず、再入を別に数える。観測の末まで未ロードにならなければ未完了 |
| cancel 後残留 | 指定した閉区間（終端の窓、§5.2）の各 Tick の、Q の retain 外の resident の数、Add と Remove の保留の数、P→Q の Add と Remove の要求数をそれぞれ合計する。観測が区間の末に届かなければ窓全体を未完了とする |
| Tick 時間 | `controller.Tick` の呼び出しの前後の時刻の差。中央値・p95・p99・最大（nearest-rank） |
| Tick の確保量 | 呼び出しの前後の確保 byte 数の差。全 Tick、要求を出した Tick、静かな Tick（要求を 1 件も出さず直前の配送も 0 件）に分けた分布 |

### 5.4 予算（測定の前に凍結し、後から変えない）

予算は、実装を測った結果からではなく、仕様と構成から導く。

| # | 予算 | 導出 | 凍結 |
|---|---|---|---|
| B1 | `IsLoaded` の照会は 1 Tick に候補数以下 | 再照合（G-6）は候補 1 件につき 1 回で足りる | S-9a-3 |
| B2 | 保留中の Add は常に `maxInFlight` 以下 | `StreamingPolicySettings` の契約 | S-9a-3 |
| B3 | duplicate request = 0、starvation（距離順の違反）= 0、cancel 後残留の値が全て 0 | 政策の仕様（§21 §8、§34 §4）。duplicate = 0 はこの模型での条件で、実物の backend に一般化しない | S-9a-3 |
| B4 | 収束 Tick 数 ≤ `D + ceil(need / M) × A`（A・R は Add・Remove の遅延、D = max(A, R)、M = `maxInFlight`、need = 停止 Tick s の P で desired のうち未ロードか Remove 保留中の数）。条件付き（表の下） | 表の下 | S-9a-3 |
| B5（案） | Tick 時間の p99: 1,000 候補で 0.5 ms 以下、10,000 候補で 2.0 ms 以下 | 60 fps の 1 frame の 3% と 12% を上限に置く案。割合と対象ハードウェアは owner が決める | S-9a-4 |
| B6（案） | 静かな Tick の確保量は 0 byte。5 Hz で走る処理なので、1 frame の瞬間の予算（B5）と平均の負荷は分けて扱う | 毎 frame 呼ばれる Tick は確保しないという repo 内の前例に揃える案。コードの読解では今の実装は満たさない見込み | S-9a-4 |

**B4 の導出（S-9a-2 の案。値の凍結は S-9a-3）。** s より前に出た要求と、s に出る retain 外への Remove は、遅くとも s+D に配送される（保留中の Add への Remove は両方の期限の遅い方）。s 以後は desired の外への Add も、desired への新しい Remove も出ない。s+D には desired の Remove が消え、残る need 件以下を同時に M 件、A Tick 以下の波で運べる。収束の確認は最後の配送と同じ Tick でできるので、波ごとの再発行の 1 Tick は足さない。

- 成り立つ条件: 正の遅延、候補と settings は固定、模型へ要求するのはこの Controller だけ、duplicate と再入の例外が無い、注視点は s 以後固定、毎 Tick Controller を呼ぶ。
- **数値の表現の一致:** さらに、その入力の全候補・注視点・該当 Tick で、oracle（double）の desired・retain の集合と距離順が、Controller（float）の集合と順序に一致する領域に限る。半径の境界と距離順は float の丸めで変わりうるので、有限値というだけでは保証しない。外部レビューの静的な例（実行未確認）: LoadRadius 0.5 / UnloadRadius 1、中心 (1, 0, 0.0001) の候補を一度ロードし、注視点を原点で止めると、float の二乗和が 1 に丸まれば Controller は retain に残し、oracle は retain の外と数える。S-9a-3 は各 workload がこの領域にあることを測定の前に独立した根拠で確かめるか、曖昧な結果を別に分類する。測定の後で不都合な結果を前提違反として消さず、結果と適用の可否の根拠を併記する。
- 固定列の確認は、停止時に desired 2 件が loaded かつ Remove 保留中の列で実収束 5 ≤ 上界 6、need = 0 の安定状態で実収束 0 ≤ 上界 2 の実 Controller の test である。これは導出の証明ではない。

stale completion の件数には予算を置かない（テレポートでは起きるのが正しい）。

### 5.5 oracle と件数の runner（S-9a-2 で凍結）

実装は `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/` の `StreamingBenchmarkOracle`、`StreamingBenchmarkRunner`、`StreamingBenchmarkMetrics`（どれも `internal`、`OneStarMaker.Tests`）。

- **独立した oracle。** 候補の `Volume.center` と注視点の XZ を double にしてから引き、二乗距離（複数の注視点は最小）が半径の二乗以下なら desired / retain に含める。Controller、Controller の距離と並べ替えの helper、backend の状態を呼ばない。入力は有限値に限る。一般の float で境界が Controller と一致するとは主張しない（§5.4 の B4）。
- **runner。** 1 反復の間だけ Controller と模型を持つ。`Tick(focuses)` が 1 Tick の配送の写し、oracle の結果、P、Q を返し、`Measure(観測の列, stopTick, windowStart, windowEnd)` が分類と件数を返す。順序と値の定義は §5.3。
- **判定の記録。** 判定 C は GO で、全回帰 EditMode を owner が条件付きで受け入れた裁定（2026-11-30）による。受け入れの根拠は、対象の 31 case（runner 7、Metrics 24）が起点 filter と全回帰の双方で Passed、全回帰の Failed 0、実 Controller の小疎通が手表と一致、である。全回帰は exit 0 の合格ではない: step `failed`、Unity の終了コード 2、runner の終了コード 1、Inconclusive 25（描画 device の無い Vfx の PlayTests）、Skipped 35（Explicit）のままで、全件の実行担当は Phase B と同じモデルだった。最終の独立監査は、監査担当の結論が未判定・閲覧が一部のまま、owner がその範囲を明示して監査記録に数えたもので、独立監査の GO ではない。
- **S-9a-2b の判定。** PR #230 の implementation head で Benchmark filter の Backend 28・Metrics 28・Runner 7、計 63 case が Passed、step と runner は exit 0 で自然終了。判定 C と独立 C′ は GO。初回の package 解決停滞で強制停止した run は未実行として除外した。run と Git SHA の対応は実行担当と bundle 作成側の記録に依存し、step / XML は SHA を持たない。全 EditMode は test-only の変更範囲と Benchmark filter・静的照合を代替として除外した。
- **未確認。** 追加した照合が誤った実装で落ちることは、多くが静的な確認だけである。合法な列を網羅実行したものではない。retain-only の帯、B4 の float/double 一致域、長い観測列の記憶量と終端窓は §4 の S-9a-3 に残る。

## 6. 未決事項

| # | 論点 | 決める時期 |
|---|---|---|
| P1 | B5 の値と対象ハードウェア（CPU、メモリ、OS、電源設定）。Cloud からは測定機の構成が分からない | owner。S-9a-4 の A3 まで |
| P2 | B6 の値（0 byte か、0 でない上限か） | owner。S-9a-4 の A3 まで |
| P3 | **解決済み:** 保留中の Add への Remove の模型は 1 通り（保留 unload）で足りる。取消の模型が要るなら S-9b の Phase A で足す | S-9a-1 の A2 |
| P6 | **導出案は S-9a-2 で決めた**（§5.4。Remove の保留が残る再入を need に含む。観測の順序は §5.3）。残るのは値の凍結と、workload が成立域にあることの確認 | S-9a-3 |
| P5 | **解決済み（owner 決定 2026-11-27）:** UpdateSystem / Profiler の独立した計画で持つ。driver の接続の仕方もそこで判断する。S-9a-6 の完了条件に混ぜない。以下は元の論点: system ごとの Tick 時間と frame ごとの確保量（T2・T3）、SampleGame の driver が UpdateSystem に登録されていない事を、どの計画が持つか。外部計画再レビューの推奨は「Streaming に固有でないので、UpdateSystem / Profiler の独立した計画で持つ。driver の接続の仕方もそこで判断する。S-9a-6 の完了条件に混ぜない」 | 決定済み。独立した計画の着手時期は未定 |
| P4 | `[Explicit]` の test を `run-tests.ps1 -Filter` で選べるか、`TestContext.Progress` の行が保存される出力に残るか | S-9a-3 の Phase C で初回確認 |

## 7. 触らない場所

他の 2 ラインの領域: `unity/Assets/Docs/Architecture/12-telemetry.md` と `05-scene.md`、`Runtime/SceneSystem`、`Runtime/Bootstrap`、`DebugSocketServices`、`tools/DebugStudio`（PR #216）、`Runtime/BuildContent`、`Editor/Build`、SampleGame の `DependOnAll`、`tools/Harness`（PR #214）。S-9a-1〜5 はこれらに触れない。S-9a-6 だけが Telemetry の基盤と `12-telemetry.md` に触れるので、PR #216 の merge の後に着手する。
