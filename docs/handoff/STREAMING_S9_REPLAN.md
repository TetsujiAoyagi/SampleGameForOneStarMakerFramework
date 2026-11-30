# S-9 再計画案 — 共通契約の検証と SampleGame の実証

> type: program
> status: A0 / A1 候補（未承認、A2 未実施、A3 未凍結）。実装キューではない。
> owner: root（採否は owner）。created: 2026-12-01。期限案: 2026-12-31 または置換 revision。
> branch: `docs/s9-evidence-first-replan`。参照 base: `7392331aa052af84393be4ce3cb7460883b72931`。implementation base / head: 未確定 / 未固定。
> harvest 先: SEASON_WORLD_DESIGN.md §6（順序・SampleGame 実証条件）、STREAMING_POLICY_BENCHMARK.md（純政策の残作業）、STREAMING_CURRENT_SPEC.md §6 と Architecture §21 §9/11・§34（確認された事実と設計判断のみ）。
> Phase A snapshot / B result / evidence / C' bundle: 未生成。引継ぎ先: owner と計画レビュー担当。採用時に既存 program を改稿し、本案を置換・削除する。B への引継ぎなし。
> #231 は比較対象であり、その branch、状態、既存 owner 裁定を変更しない。本案は従来裁定の変更を提案するものであり、承認済みの決定ではない。

## 1. 結論と目的

S-9 はベンチマーク基盤を完成させる program ではない。OSM が異なるゲームにも持ち運べる Streaming の境界・寿命・依存・観測の契約を明らかにし、SampleGame に載せたときにその境界が実際に成立するかを確認する program とする。性能はその構造が現実的な負荷で使えるかの制約であり、それ自体が一般化の目的ではない（[目標宣言](../GOALS_AND_STRENGTHS.md) §1,4）。

**推奨: 契約確認 C（Contract）とタイトル実証 G（Game）を別の問いとして扱い、判断 D（Decision）は得られた証拠ごとに行う。** C/G/D はこの program 内の仮ラベルで、開発ワークフローの Phase C/D ではない。C の短い検証は先行できるが、C の全 workload や汎用測定器・Telemetry が G の前提になることはない。G のコンテンツ条件が未成立なら C の最小検証で一旦止め、別の開発を進めてよい。

利用者: OSM の設計者と SampleGame の実証担当。成功は「どの契約がどの条件で成立し、何が未確認で、何を変えるべきか／変えなくてよいか」を説明できること。実装、最適化、公開 API 追加、HLOD/Jobs/Burst、A3 凍結、既存 PR のマージ・クローズは今回の対象外。

## 2. 現在までの投資と証拠（読み直し）

参照: develop 7392331、[PR #231 head 766db855](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/231)、[外部計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/231#issuecomment-7289480391)。[純政策小計画](STREAMING_POLICY_BENCHMARK.md) §2–5、[季節世界計画](SEASON_WORLD_DESIGN.md) §6、[現状仕様](../streaming/STREAMING_CURRENT_SPEC.md)、[Architecture §21](../../unity/Assets/Docs/Architecture/21-scene-streaming.md) とコードを照合した。以下は既存記録の評価で、新しい Unity 実行結果ではない。

| 既存資産・証拠 | 既に示すこと | 示さないこと |
|---|---|---|
| WorldStreamingController / 既存単体・MultiFocus tests | identity と体積中心、desired/retain、距離順位、同時 Add 枠、G-6 再照合という契約の実装と小さい回帰例 | 任意規模の実時間、任意 backend の終端、全入力の正しさ |
| StreamingIntegrationTests（T-06.5） | 実 SceneDirector 型との横断、cancel、合流、World unload/restart、pending unload、委譲引数の六つの検証経路。正典に既存合格記録 | 代表 Player の Content Directory / payload、実端末のフレーム、メモリ復帰 |
| #218 backend / #229 oracle・runner / #230 入力検証 | 正遅延の模型、P/Q と配送、計数・整合性検査の再利用可能な土台。#230 は Benchmark filter 63 件 Passed、C/C' GO と記録 | 大規模・長列の測定成立、全合法 trace、実 backend の cancel・失敗・即時完了・並行利用 |
| #229 判定記録 | 対象31件が起点・全回帰で Passed、Failed 0 | 全回帰は exit 0 ではなく Inconclusive 25 / Skipped 35、独立監査 GO ではない。#230 も全 EditMode を再実行した記録ではない |
| M-1〜M-4、S-4c、Season/Driver tests・実装 | 候補の名前文法の排除、季節枝と Game 側の driver/companion/イベントの所有境界 | 季節切替を含む実 payload のメモリ・フレーム保証、複雑なゲーム一般の侵食防止 |

静的に確認した経路:
- `Scripts/Runtime/Streaming/WorldStreamingController.cs`: N 候補を走査し各候補で IsLoaded 1 回、F focus の最短 XZ float 距離、desired の sort。retain 外の loaded と in-flight Add を Remove、空き枠で Add。同期完了では同一 Tick に M 件より多く順次発行可能で、制約は未完了 Add の同時数。完了を await して in-flight を解放し、失敗/cancel の次 Tick 再照合を行う。静的計算量は O(NF + D log D + R + I) 相当（ハッシュ操作と backend 呼び出しの費用は別、D=desired、R=resident、I=in-flight）。この性質から B1 の全24件の再証明は必須でない。毎 Tick List 1 + HashSet 4 の生成も確認したが GC bytes や CPU ms は未測定。
- `SceneDirectorStreamingBackend.cs`: Stable のみ IsLoaded=true、Add 完了は Stable と同義ではなく、Unload の cancel/保留の所有は SceneDirector。模型の固定遅延・専有・成功前提はここに一般化できない。
- `SessionWorldStreamingDriver.cs`: Game の focus と Catalog 設定を Controller に渡す。定周期 loop（現行 0.2s）、movedFar は計算するがイベント駆動に使っていない。HUD の resident 取得は別の全件照会と配列確保を持つ。Controller 単体の数値と混ぜない。Dispose は Tick を止めるだけで進行中の要求の回収は親の再帰 unload に委ねる。
- `SessionSeasonController.cs`: 枝操作の排他、捕捉個体の終端、WorldReady、driver の生成破棄は Game 側。旧枝 drain と Session 終了時の非 drain の違いを保持。季節や major Event を FW の条件にしない。
- `Tests/Streaming/Benchmark/StreamingBenchmarkRunner.cs`: Peek による P/Q の Capture は計測対象 IsLoaded を増やさないが全候補走査・コピーを行う。Metrics.Measure は列全体と Result.Ticks を保持。Oracle も毎 Tick 作る。24件を長く走らせるコストの相当部分がテスト側になりうる。未実測であり実用上の障害が既に発生したとは言わない。

## 3. 何を一般化するのか

| 共通の問い（C） | 検証の形 | SampleGame での具体例（G） | 一般化しない値・判断 |
|---|---|---|---|
| 空間政策とコンテンツの境界 | 格子外の不規則配置・任意 identity、単/複 focus、ヒステリシス、順序の反例 | 四季・谷・セル・高速飛行 | 54候補、250m 等の地形値、速度、半径、季節の語彙 |
| Ready と寿命の所有 | Stable と要求完了の区別、失敗・取消・再入・親 unload を実 backend 接続で確認 | 源流 WorldReady、旧枝の捕捉個体終端、companion/Event、Session 終了 | 枝の数、切替 UI、ゲームイベントの順序 |
| 再照合・置換可能性 | G-6 による回復、Add 枠の同時数、retain 外 loaded/保留の回収。候補順や形状に依存しない契約 | 低速/高速往復と枝切替 | 固定 D/A/R の B4 上界を実機の秒数へ変換すること、全 backend の duplicate=0 |
| 観測の非侵襲 | 観測有無で政策・要求・寿命が等しいこと。負荷は別測定 | HUD、既存 span、Profiler、必要なら DebugStudio | 全メトリクスの恒久 API 化、計測有効時の数値を通常性能と同一視 |
| 部分的な作業空間 | 選択された contentSet/revision と依存・寿命の帰属 | Generated corridor と Content Directory の通常経路 | 1つの Generated payload の成績を全ゲームの容量・メモリ保証にすること |

不変条件: Game → Framework の一方向、SceneLifecycleManager の状態所有、AssetOwner の寿命、G-6 の正本、観測が本体の政策を変えない。FW の汎用 API を増やさずに Game が条件を与えられるかも評価する。ゲームルールの追加に伴う侵食防止の実証は S-9 だけでは完了しない（GOALS §3/4）。失敗が SampleGame の配線なのか FW の契約なのかを分けることが成果である。

## 4. 提案する順序と具体的な最小計画

### C1 — 共通契約の差分検証（最初の実施候補、test-only）

既存 filter と T-06.5、Season/Driver tests の対象契約・証拠版を対応付け、既存の証拠で閉じる問いには新しい harness を作らない。追加候補は次の三つ。重複する既存 fixture があれば再利用し、追加しない。

1. retain-only の帯: desired 外/retain 内 resident が許容される正例、retain 外の resident を見落とす負例、stale の再入・窓を desired と混同しない例。Metrics と runner の責務を分ける。
2. 不規則な中心と任意 identity、複 focus の和集合、距離 tie・半径境界の少数反例。既存 float の政策を観測し、double oracle と不一致なら数値適用外として記録し、正本の数値仕様が不足する場合のみ後続 D に問題を渡す。
3. 実 backend 接続の既存 cancel/合流/親 unload/restart を確認し、不足がある場合だけ要求完了と Stable の相違、再入・失敗後回復の反例を追加する。模型に実 SceneDirector を再実装しない。

出口: 既存の証拠と新しい差分の区別、正例・負例の結果、適用域、未解決の共通問題が明記されること。共通契約違反の再現があれば D を早期に開く。C1 に時間測定・raw format・公開 API は入れない。想定は test 50–200 行程度、要調査。実行と判定は各 slice の Phase C。共通機構の変更を要するなら別 A に戻す。

### C2 — スケールの小さな探索（C1 後、G を待たせない）

目的: 「大規模化で本当に設計判断が必要か」を安価に発見する。全24件を固定成果物としない。候補数 N と局所 desired 密度、focus 数 F、経路を独立に変える。

| case 案 | 候補 / focus / 軌跡 | 問い |
|---|---|---|
| P0 | 現行相当54候補 / 1 / 静止→等速→停止 | 既存 Game 規模の control-plane baseline。実コンテンツではない |
| P1 | 1,000 / 1 / P0と同じ局所配置・経路 | 遠方の候補増加による照会・走査の差 |
| P2 | 10,000 / 1 / P1と同じ局所配置・経路 | 10k 探索点。N以外を固定し、遠方 resident 回収も別の短い反例で確保 |
| P3 | 1,000 / 2（離れた focus）/ 短い移動・停止 | focus 和集合と距離計算の増加 |
| P4 | 1,000 / 1 / テレポート→再入→停止、局所 desired 密 | 枠飽和・保留 unload・回復 |
| P5 | 1,000 / 1 / P1 と同じ軌跡、局所 desired 密 | sort/発行量と N の影響を分離 |

P0の候補形状・数はテスト模型であり、現実の Season 候補集合は manifest で取得する。P0〜P2 は実際の局所 desired/retain と既存 resident を一致させた比較だけを N の因果比較に使う。候補追加方法と局所外の座標は事前に定義し、数値分類を確認する。P3/P4 は複数条件が変わるストレス例で因果比較に使わない。必要なら反例に合わせて1軸だけ変えた対照を追加する。既存24件（2×2×3×2）は拡張候補として保持し、初回には要求しない。

実行案: P0から1 caseずつ、短い列を既存 runner/metrics で実行。正遅延・専有・停止後固定、M と遅延・初期条件を manifest に記載。停止後の必要観測上限は事前に B4 適用域から導出する。B4を検証するケースは上界まで、窓の検証を行うケースは収束後の所定窓まで実行。短縮で目的を失う場合はそのケースを未判定にする。初回探索の予算案は1ケース120秒・rawを保存する場合64 MiB・合計15分、空き容量と利用可能メモリを事前確認し停止水準は A1 で owner と定める（実測済み上限ではない）。上限に達したら中断・未判定とし、次の試行は採否を取る。短列の1回は探索であって p99 や性能保証ではない。高コスト証拠に該当するかを着手時に裁定する。

件数は B1/B2、B3 の成分、B4 を分け、P/Q・配送と独立した少数の手表で検算できる範囲に留める。実入力・版・終端・判定に必要な観測をケース単位で保存し、既存経路を使用。動的窓が必要なら短列の事後計算をまず使う。必要な長さがメモリ/CPU/保存上限を超え、かつその問いが D に必要なら初めて C2-infra（旧2cの縮小版）を検討する。観測量を削っても結論が同じなら削る。

時間/GC が意思決定に必要なら C2-perf として分離。既存計測の前例を使い Controller.Tick 前後のみ計り、oracle/Capture/writer の時間を混ぜない。backend の費用は Controller+backend 全体と区別する（切り分けができなければ帰属不能と記載）。同一 target machine、Unity/Player 設定、暖機、独立反復、sample数、分布・測定 overhead を A1 で定義。p99 は十分なサンプルがあるときだけ出す。B5/B6 は owner が利用予算と対象を測定前に裁定した場合だけ合否に使用し、未裁定なら記述統計のみ。0 byte を5Hzの汎用必須条件にはしない。N=10k や0.5/2msの値は目標案であり OSM 全般の約束ではない。

### G1 — SampleGame の実コンテンツ縦糸（C2と独立）

開始条件: 既存 program の y=4 未昇格・変奏II（夏）y=5 Generated、実際に選択された contentSet/revision、通常の Content Directory 供給経路の成立、実行可能な Editor/Player 経路。既存 owner の S-9b 後置と昇格禁止の裁定は尊重し、G1 の先行は別途採否を取る。条件が揃わなければ待つ。24 workload や 2c の完了、DebugStudio 新規表示は条件にしない。

まず 1 本の低速往復と停止/収束、次にロードが間に合わない高速往復（速度だけで成立を仮定せず、実際の遅延と通過で確認）、最後に枝切替または親 Session 終了/re-entry を別の lifetime case として実施する。必要なら G1 を「通常横断・計測成立」「高速・寿命反例」の2 slice に分ける。固定経路・開始/停止条件、実際の focus/候補/desired/retain/Stable、要求/終端の時点、例外、ロード時間、frame spike、managed/native/asset memory と token/resource/session の解放・残留を記録する。companion/Event は実行した場合にだけその帰属を示す。実装の存在と未実証を混同しない。

- 既存 SceneLoad/Unload Verbose span、Profiler、query と HUD/既存診断を棚卸しし最小限で取る。HUDの再照会/配列確保を測定負荷として分け、計測ON/OFFで同じ経路を比較する。Stableのみの snapshot で pending や物理メモリまで解放したとは言わない。
- A-3 は desired ⊆ resident ⊆ retain、停止後 pending/発行なし（その時点での active scope）。A-4 は token/session/native resource の対応と teardown 後の帰属を確認し、共有 cache・allocator reserved の高止まりと live leak を区別。復帰窓と許容差を事前に定義し、物理メモリ完全一致を契約にしない。A-5 は実 cancel/保留 unload が通った証拠を求める。旧 §21 の Addressables handle は通常 Content Directory 経路の指標に代用しない。
- A-1/A-2 の数値、cold/warm、payload の配信bytes・共有依存、target hardware/quality、Editor/Player、反復数・Profiler設定は G1 A1/A3 で固定。性能予算超過は有効な結果。未確認のメトリクスは未判定であり T-07〜T-09 の完了とはしない。
- 取得できない重要な値は「どの判定ができないか」を明記する。寿命の残留を示す値なら先に最小観測を設計し、既存の instrumentation で判定できるなら新しい公開 API や wire を足さない。観測の欠落で G1 が阻害される場合に限り G-observe（旧5/6 の必要分）を先行する。
- これは Generated corridor と対象 revision の実証。HandAuthored の容量、任意ゲーム・平台、四季全体の全負荷、HLOD、ゲームの複雑さ一般の性能には外挿しない。

## 5. #231 と現行 S-9a〜c の処遇（採否案）

| 現行候補 | 推奨 | 理由・再開条件 |
|---|---|---|
| 1/2/2b | 保持 | 完了済み定義・テスト・証拠を使用。使うための再実装はしない |
| 2c 互換/retain-only | retain-only は C1、互換は逐次化時のみ | 現在の問いに必要な反例と新機構の互換を切り離す |
| 2c bounded live-state、動的窓、raw schema/復元 | 延期・必要時の縮小 | 短列では現行 Measure を利用できる。上限不足が判断を妨げる場合だけ、最も単純な完全 snapshot と差分を比較し1方式。汎用 trace、全 Metrics 別言語再実装は作らない |
| 3 固定24 workload / B1–4 | 縮小（C1/C2） | N,F,局所密度の因果を分離した探索を優先。交互作用の具体的な仮説が残る場合のみ元の行列から必要な組合せを増やす |
| 4 B5/B6 | 条件付き C2-perf | 実行予算・対象と判断目的があって初めて本計測。GC 0や対象不明の ms で合否を決めない |
| 5 読み口 / 6 Telemetry | G1 の欠測から必要性を判断 | 公開契約・wire・DebugStudio の維持費を、Fake の便利さだけで発生させない。必要なら別 slice。#216 と現況を再照合 |
| b 実コンテンツ | 残す・独立させる | OSMの目標に直結する lifetime/境界の実証。Generated条件と先行裁定は別途確認 |
| c 最適化・撤退 | 残すが逐次判断 | a/bの全完了待ちでなく、十分な証拠のある問いから。変更なしも終了判定 |

#231 外部レビュー P1〜P6 の取り扱い: P1 測定成立と政策成績の分離は採用推奨、P2 逐次化の互換と独立手表は逐次化が必要な場合に維持、retain-only は先行。P3 実観測・実入力・復元・独立性・欠損拒否は測る問いに合わせて維持し、raw の方式は保留。P4 数値適用域と成分別判定は維持、P5 の資源上限と run identity は維持するが最大規模 pilot を無条件の前提にしない。P6 の軌跡は拡張 workload の候補として保存、24件必須は不採用提案。レビューの技術指摘を否定しているのではなく、その対象を必要になった仕事に限定する。以前の owner の分割・先行・Telemetry の決定を変更するのは owner のみ。

### 証拠の共通最低条件

run/case、対象 commit と変更有無、設定・実入力、backend/実行環境、観測範囲、終了理由、結果の適用域を結ぶ。step/XML 単体には SHA がない点を保持し、既存の実行前後 checkout と manifest/hash・Artifact Storage の取得案内を使う。検算可能な最小の実観測は保持し、予定値や配送から作った P/Q を観測であるかのように保存しない。追加の永続 schema は要件と比較して決める。初回 Explicit filter / run 出力への保存は Phase C で小さい case から確認。不成立ならその経路を前提にした結果を出さない。

判定の軸は (1) 証拠 complete / missing / invalid、(2) 政策成分 PASS / FAIL / 未判定 / 適用外、(3) 測定スライスの成立、(4) 次の設計判断。信頼できる duplicate の FAIL・無効優先を維持し、数値不一致で非依存の確定 FAIL を消さない。B4は固定遅延等の成立域と事前定義の need/上界がある場合のみ適用、上界を観測した非収束と早期中断を区別。既存 Metrics の先行不正と後発 duplicate の意味を勝手に変更しない。性能 FAIL を測定器の FAIL にせず、都合に合わせて予算を変更しない。

## 6. SampleGame の実測から OSM 共通変更に進むゲート D

**共通の正しさの欠陥と、個別の性能不足を同じゲートにしない。** 共通契約違反が最小の汎用反例で再現できれば、タイトル数を増やす必要はない。性能・API拡張の一般化には追加の因果・適用域が必要。

| 観測された問題 | まず反証する仮説 | 共通変更を検討できる追加証拠 | 変更の候補／しない条件 |
|---|---|---|---|
| 高速横断でセル残留 | Game の focus/driver 停止や親枝所有の誤り、単なる観測時点 | 同じ lifetime 順序を季節に依存しない identity・最小 SceneDirector fixture で再現、Stable/terminal/AssetOwner のどの契約に反するかを示す | FW契約の修正、または Game側配線。Game固有ならFWを変えない |
| Controller.Tick が重い | HUD/Profiler、backend IsLoaded、payload、F/D の増加 | 同一局所負荷で N だけを変えた対照、独立した Controller-only/real lookup の費用、対象規模と予算。代替の小さな比較と遠方 resident/失敗再照合の同等性 | 空間索引・resident取得口は別々に比較。G-6 を守れない変更は却下。実規模で余裕なら現状維持 |
| GC spike | 測定器の確保、driverの配列、payload/Scene 初期化 | 通常経路の allocation 帰属、観測offの比較、負荷と予算超過の関係。再利用案で同じ契約と lifetime を維持 | scratch 再利用等の狭い変更。単に静的 new があることだけでは最適化必須にしない |
| SceneDirector が遅い・重い | asset I/O / instantiate / upload、Gameイベント、キャッシュ条件 | 同一 payload・依存・準備状態で Director 固有の時間/メモリを帰属、可能なら最小 backend 対照、代替でも Ready/親 unload/cancel が同等。§21 §11 の撤退ラインを照合 | 撤退検討。payload支配なら Director 撤退ではなくコンテンツ/表現/供給の問題 |
| 実行時に値が取れない | 既存 span/query/Profiler で判定できないか | 共通の利用者・判断に必要な情報、複数の入力/実行形状で同じ意味になること、寿命・整合性・観測off時の影響 | 最小の診断口。SampleGame HUDだけの値を FW API にしない |

性能変更の必要条件: ①対象契約・利用者・対象 platform と予算、②再現する観測と反例、③少なくとも一つの対照で因果を分離、④一般化先の入力形状（別タイトルの存在は必須でないが季節・格子に依存しない再現、または別の代表負荷）と適用外、⑤代替のコスト・契約互換性・撤退条件、⑥変更しない選択肢との比較。満たさなければ現状維持または期限つき保留。共通 API の所有・寿命・asmdef 変更や新 backend は high risk の別 A0/A1/A2/A3。D の結果は既存正典に harvest し、未実測の性能や未実装機能を現況に書かない。

## 次に決めること

- owner: 既存の S-9a 先行裁定を「C1/C2の最小探索のみ先行、G1は条件成立後独立」に置き換えるか。G1 の y=4 未昇格条件と S-5/S-8a の順序をどう扱うか。今回は変更しない。
- owner: C2 の探索上限と、実際に設計判断したい規模・platform・B5/B6 の数値採否、G1 の A-1/A-2 等の利用予算。数値を実測後に合格へ動かさない。
- 次の計画担当: C1 の既存 test 重複調査を完了し、実際の追加責務・規模・受入・停止規則の A1 を切る。C2/G1 は各着手時に別 HANDOFF、独立 A2、A3 owner 判断。C1 の出口が問題なしで C2/G1 に必要性がない場合はその理由を記録して止める。G1 は実証そのものが目的のため性能が良いという C2 結果だけで省かない。
- owner 採用後にのみ、SEASON_WORLD_DESIGN.md §6 と関連する先行規則、STREAMING_POLICY_BENCHMARK.md §4–6、docs/README.md の説明を同一 revision に整合させる。#231 はそれまで独立した旧案として残す。差分の重複を避けるため今回の Draft では既存計画を直接書き換えない。

## 検証と制約

今回: GitHub 上の文書・コード・#231 の差分と外部コメント、既存の判定記録を静的に照合。Unity、offline verifier、最大規模計測、docs-audit、ローカル workflow-task、独立 A2 は未実施。Artifact Storage の原証拠は取得・再監査していない。既存証拠は program の記録として評価したもので合格の再認定ではない。実行環境と最新 base は各着手時に照合する。本案は外部計画レビュー・owner の採否用であり実装許可ではない。
