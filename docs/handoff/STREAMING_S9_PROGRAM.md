# Streaming の計測と観測（S-9）の program（`STREAMING_S9_PROGRAM`）

> type: program
> ステータス: **owner 採用済み（2026-12-01、PR #232）。実装キューではない。** 各スライスは着手時に `slice` の HANDOFF を切り、A1〜A3 を行う。スライスの A3 凍結と実装の許可は、この採用に含まれない。
> 位置付け: [SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md) §6 の S-9 の全体。完了済みの純政策の測定器の定義は [STREAMING_POLICY_BENCHMARK.md](STREAMING_POLICY_BENCHMARK.md) が持つ。
> owner: root（依頼者）。created: 2026-12-01。期限: 2027-01-31、または各スライスへの取り込み。参照 base: `7392331a`（2026-12-01 の `origin/develop`）。
> harvest 先: `docs/streaming/STREAMING_CURRENT_SPEC.md` §6（測定記録）、`unity/Assets/Docs/Architecture/12-telemetry.md` と `28-telemetry-contract-v3.md`（記録の契約）、`21-scene-streaming.md` §9〜§11（受け入れ条件の読み替えと判断記録）、`05-scene.md` §5.12（要求の結末）、`SEASON_WORLD_DESIGN.md` §4・§6・§10。全スライスの harvest の後に本書を `git rm` する。
> Phase C / C' の欄は持たない（各スライスの HANDOFF が持つ）。`docs-audit.ps1` 検査3 の対象にしない。
> 経緯: PR #232 の横断計画レビュー（独立案、再レビュー、改訂 2、結論）。本書の事実は文書と code の静的な照合で、Unity は実行していない。

文書にモデル・製品の担当割当を書かない。

## 1. owner の裁定（2026-12-01）

| # | 裁定 | 効果 |
|---|---|---|
| 1 | S-9 の終了条件を 5 種類（構造の不変条件、参照条件の特性値、回帰の基準、観測の能力、ゲームの評価）に置き換える | §6。`SEASON_WORLD_DESIGN.md` の W-8 と Architecture §21 の T-07〜T-09 はこの 5 種類で読む |
| 2 | 2026-11-27 の裁定 2 件（S-9a を 7 スライスで先行、Telemetry の 2 本を S-9a の列に入れる）を §9 のスライス列に置き換える | S-9a-3〜6 と S-9b・S-9c の区分は使わない。Telemetry を S-9 に入れる方針は残り、順序と中身が変わる。S-9 は S-5・S-8a を待たない |
| 3 | 性能目標の型を「静穏な Tick の確保 0 byte は構造の目標、Tick 時間は特性値」にする | §6。旧 B5 の絶対値は合否にしない。旧 P1・P2（値と対象の機械の裁定）は不要になった |
| 4 | 参照経路を y=4 が desired に入らない位置（背の北縁の外）に取り、y=4 の昇格禁止を S-9 の計測から切り離す | 2026-12-01 の PR #233 方針更新で下記に置換。保存体積の検算は旧 Spring fixture の条件を説明する証拠として残す |
| 5 | Player の段を S-9 の終了条件に入れる | §6・§9 の S-9-6。A-1・A-2 を Editor の値で判定しない |
| 6 | S-9 を `DEBUG_COMMAND_VISION.md` の段 A・B の契機として扱い、観測モデルだけを S-9 で作る | §4。コマンドと表示は向こうの段に残す |

**2026-12-01 の owner 方針更新（PR #233、横断レビュー待ち）:** SampleGame の制作を S-9 のために止めない。y=4 / y=5 の計測目的の昇格禁止と、W-8 の desired 全件 Generated 前提を外す。SampleGame の地形・演奏レイヤは Game の目的で制作し、Generated は制作履歴として扱う。参照 workload は実行時の content・候補・経路と条件を記録し、比較するときだけ条件を揃える。取得不能な旧 revision を存在するものとせず、取得可能性を確認し、比較できなければ別 workload として扱う。専用の version 固定機構や永続保存の保証は新設しない。SampleGame 自体の目的から制作条件が必要なら別途 Game 側で決める。

## 2. 目的と利用者

- **目的:** OSM を使うゲームが、ロードと Streaming の費用（処理時間、待ち時間、不要な確保と常駐）を OSM の記録から読めること。出入りを繰り返しても寿命の契約が保たれること。OSM 自身の費用の特性を、再実行できる少数の参照実験で説明できること。
- **利用者:** (a) OSM を使うゲームの開発者。自分で計装せずに値を読み、自分の予算で評価する。(b) OSM の開発者。同じ仕事の費用の前後比較と、契約の回帰を見る。(c) SampleGame の実証の担当。共通の記録の最初の利用者になる。
- **分担:** 値の意味・単位・正本・欠測の表し方は Framework が定める。許容予算と品質との兼ね合いはゲームが定める。SampleGame の数値を OSM 全体の性能として書かない。
- **目的でない物:** ベンチマーク基盤の完成、SampleGame の性能の証明、Megacity との比較。DOTS / Jobs / Burst への移行を先に決めず、現行の managed 実装を基準値として測る。
- **Telemetry を作る:** 今の SampleGame は Plane / Box 中心の軽い環境で、実ゲームの負荷や一般性能を代表しない。それでも記録の生成・取得・解釈・欠測の区別が使えるかを実経路で確かめる意義がある。S-9 は不足の一覧だけで終わらせず、§4 と §9 の観測モデル・Telemetry を実装し、実際に使って確かめる。S-9-1 は現行機能の出発点を作り、観測機能そのものは S-9-4a〜4c、実経路での利用は S-9-5 が担う。実際の重い workload の性能評価は、その workload で別に行う。

## 3. 現況（base `7392331a`。静的な照合）

- **純政策の測定器:** S-9a-1・2・2b（PR #218・#229・#230）で、模型 backend、独立 oracle、runner、件数の Metrics が `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/` にある（2,039 行）。実 Controller を測った値はまだ無い。
- **政策の形:** `WorldStreamingController.Tick` は候補を全件走査し、候補 1 件につき `IsLoaded` を 1 回呼び、Tick ごとに `List` 1 と `HashSet` 3〜4 を new する。本番の候補数は active Season の 54、Tick は 5 Hz。
- **実経路:** 検証 Play（`spring-planner-whitebox`、2026-11-06）で Title から InGameSession と `Spring_Cell_0_4` の Stable、rig の移動までを 1 回観測している（Architecture §18 §4）。その前の回は、EditMode の test が見つけなかった欠陥を 2 つ出した。Streaming・ロードの計測記録は無い。
- **既存の計測口:**

| 対象 | 今ある物 | 欠けている物・意味のずれ |
|---|---|---|
| Scene のロード時間 | `SceneLoad` / `SceneUnload` span、`SceneEvent.ElapsedMs`（phase ごと） | 時計が 2 系統（span は `DateTime.UtcNow`、phase は `Stopwatch`）。進行中のロードへの合流、cancel に変わった unload、保留に回った unload は span を出さない |
| ロードに伴う memory | span の before / after | プロセス全体の差で、並行ロードでは Scene に帰属できない（読解）。sample の managed とは別の API |
| 観測の切替と費用 | `TelemetryLevel` | production の code が `AppTelemetry.Level` を設定しない。Release の Player でも Verbose で動く。span は Off でも memory snapshot を取る |
| frame | `ProfilerSummary`（1 秒ごと） | 1 秒の平均だけ。閾値を超えた frame の数、frame ごとの確保は無い |
| asset | `IAssetDiagnostics`、internal の件数 | Telemetry が無い。Content Directory の token・session の残数を読む口が見つからない。常駐 cache は production で構築されない |
| Scene の今の状態 | `osm.scenes`（Editor Play、pull） | Player では使えない。時系列ではない |
| 政策の内側 | 無し | desired・backlog・in-flight は private。§28 の `StreamingStats` は枠だけ |
| Tick の時間 | 無し | `UpdateSystemRuntime` に system ごとの時間は無い。`SessionWorldStreamingDriver` は `UniTask.Delay` の loop で、UpdateSystem に登録していない |

- **負荷を作れる既存資産:** `TestableSceneDirector`（Unity の Scene のロードとアンロードだけを差し替え、gate で所要を制御できる。`SetupWorldWithCellGrid` で枚数を変えられる）。contentSet 3 種（`spring-full`、`spring-whitebox`、`spring-planner-whitebox`）。遊べる Player（`playable`、`spring-full`）。Harness の scenario 基盤。
- **体積:** `Spring_Cell_3_5` の中心は z = 1375、`Spring_Cell_3_4` は z = 1125（2 件を確認）。

## 4. 診断の問いと観測

観測は、次の問いに答える分だけ持つ。L は全ゲーム、S は距離政策を使うゲームの問いである。

| # | 診断の問い | 要る値 | 正本の層 |
|---|---|---|---|
| L1 | この Scene は受付から Stable まで何 ms で、どの phase が長いか | span と phase の所要 | SceneDirector |
| L2 | 出した要求は結局どうなったか | 要求ごとの結末（Stable / 取消 / 失敗 / 合流 / 保留）と所要 | SceneDirector |
| L3 | 手放した後に何が残っているか | 管理集合、owner ごとの asset、token・session の数 | SceneDirector / AssetManagement |
| L4 | ロードで frame がどれだけ伸びたか | frame 時間の度数。診断の区間では frame ごとの値 | Profiler 系 |
| L5 | 観測を切れば費用は 0 か。記録は欠けていないか | Level の設定、Off の費用、欠落の数 | Telemetry |
| S1 | なぜこの候補はまだ載っていないか | 候補の状態の分類（desired の外 / 枠待ち / Add 中 / Remove 待ち / 載っている / retain だけ） | Controller |
| S2 | desired に入ってから Stable まで何 ms か | desired に入る → 発行（政策の待ち）→ Stable（L1） | Controller と SceneDirector |
| S3 | 政策は移動に追従できているか。無駄なロードは | backlog の時系列、載った時点で retain の外だった件数、取消の比 | Controller |
| S4 | 政策そのものの費用は | Tick の ms・byte・照会数と、候補数・Focus 数・desired 数の関係 | 測定（test）。実行時は UpdateSystem |
| S5 | 載っているべきでない物は | retain の外の resident 数 | Controller |

- S2 の終点は Stable で、可視や描画の完了ではない。desired は空間政策の上の需要である。
- S2・S3・S5 の定義は `STREAMING_POLICY_BENCHMARK.md` §5.3 の Metrics（発行待ち、初回ロード待ち、stale completion、backlog、cancel 後残留）を使う。実行時の値は、模型 backend の上でこの定義と独立 oracle に突き合わせて検算する。共通の code 同士の一致だけで正しいとしない。

設計の規則:

1. **機能ごとに観測モデルを 1 つ持つ**（不変の値）。pull の写し、Telemetry の sample、test は同じモデルの薄い adapter にする。internal から始め、公開の C# API は Game 側の利用が出た時に別に判断する。
2. **常時の要約と診断の capture を分ける。** 常時は低頻度の件数と度数。capture は区間を切って全件を取り、開始と終了、標本数、欠落数、manifest を持つ。
3. **層をまたぐ相関は既存の識別で行う。** identity と frame 番号・時刻だけでは、同じ identity の再ロード、合流、cancel、同じ frame の複数の要求を一意に結べない場合がある。既存の `traceId` / `spanId`、`sessionId`、`producerSequence`、SampleGame の発行操作の識別がどこまで使えるかを S-9-4a・4b の A1 で先に確かめ、S2 と L2 に要る対応だけを保証する。共通の ID 基盤は新設しない。`producerSequence` の欠番は、filter と接続の範囲による欠番と区別する。
4. Contract v3 の kind（span / sample / event）を増やさない。増やすのは name と payload 形だけ。欠測は key を省く。

S-9 に入れる物と送る物:

- **入れる:** 政策の観測モデルと `StreamingStats`、要求の結末、asset の保持数の写し、frame の度数と capture、Level の設定と Off の費用。
- **送る:** system ごとの Tick 時間と frame ごとの確保、driver の UpdateSystem への登録（2026-11-27 の裁定 P5 の UpdateSystem / Profiler の計画。まだ無い）。asset のロード span と常駐 cache（AssetManagement の計画）。コマンドと表示（`DEBUG_COMMAND_VISION.md` の段 A・B。モデルは S-9 が作った物を使う）。

## 5. 参照実験

負荷を作る場所を 3 層に分ける。

| 層 | 本物の範囲 | 動かせる軸 | 説明できる事 | 説明できない事 |
|---|---|---|---|---|
| 1 純政策 | Controller（backend は模型） | 候補数、Focus 数、局所の desired 数、移動、backend の遅延 | 政策の費用曲線、会計の正しさ | Scene と asset の費用 |
| 2 実 SceneDirector・合成 Scene | Controller、SceneDirector、AssetManagement（backend は fake） | 枚数、ロードの所要（gate）、同時要求、取消と保留の窓 | Scene 1 枚あたりの Framework の費用、実 `IsLoaded` の費用、需要が供給を超えた時の待ち・回復・残留 | Unity の Scene 統合、I/O、frame |
| 3 実経路 | 全部 | 速度、テレポート、経路、contentSet 3 種、初回と再訪、Editor と Player | 通常経路の成立、phase の内訳、frame、残留、観測の利用 | 重い payload の時の frame と memory |

- **軸は 1 つずつ動かす。** 初回の件数の見込みは、層 1 が 8 件前後（候補 54 / 1,000 / 10,000 を局所の条件を揃えて 3 件、Focus・密度・移動の対照。静穏と発行の区間は分けて集計）、層 2 が 4 件前後、層 3 が 6 件前後。件数は各スライスの A1 で決める。24 件の固定行列は作らない。
- **帰属を引き算で出さない。** 同じ列を層 1 と層 2 に流した差は「SceneDirector を足した経路の差」と呼ぶ。層 3 の内訳は phase の時間で読む。Spring の軽い Cell の値を「Framework の固定費」と呼ばない。
- **時間と確保を主張する測定は、先に同じ条件の反復のばらつきを測る。** それより小さい差を言わない。一発の値は桁の確認で、回帰の比較とは証拠の強さが違う。
- **参照経路は SampleGame の runtime の code で再生する。** Editor と Player で同じ code が走り、Game が使える公開面だけで動く。起動、終了の確認、証拠の置き場は Harness の scenario 基盤を使う。
- **記録に添える manifest:** 実行元 commit、contentSet / revision / digest と選択表現（層 3。層 1 / 2 は該当なし）、候補集合と volume（取得可能な範囲と未取得理由を含む）、候補数、resident 数、同時 desired 数、Focus 数。`LoadRadius` / `UnloadRadius` / `maxInFlight`、Focus の速度と経路。Unity と関連 package の版、Editor / Player、scripting backend、quality、解像度、対象の機械。初回 / 再訪、測定時間、反復数、Development Build と Profiler 接続の有無、HUD と観測の on / off。
- **重い payload は未確認の領域として残す。** 層 2 の gate は供給の遅延・待ち・寿命を模擬するだけで、実際の I/O、instantiate、upload、memory の負荷を代弁しない。専用の asset を作る仕組みは S-9 では作らない。**S-8 の演奏レイヤ、HLOD、表現 tier の導入など、payload・依存・常駐の特性が変わる時点で、同じ参照経路と記録の契約で Player の frame・memory・ロードの分布を取り直す。** それまで S-9 の判断を任意の payload へ広げない。

## 6. 終了条件

| 種類 | 中身 | 合否 | Editor / Player |
|---|---|---|---|
| 構造の不変条件 | Add の保留 ≤ `MaxInFlight`、duplicate 0、距離順、収束の上界、定常で retain の外の resident 0、観測の有無で発行の列が同じ、往復後の構造の残留 0 | 合否。既定の suite | Editor で閉じる |
| 参照条件の特性値 | 層 1 の曲線（候補あたりの ns、Tick あたりの byte、照会数、伸びの形）、層 2 の Scene 1 枚の費用、層 3 の phase 別の所要と frame の度数 | 合否なし。条件を添えて記録する | 層 1・2 は Editor（Mono の値と明記）。層 3 の frame・memory・絶対値は Player |
| 回帰の基準 | 構造は自動。時間と確保は同じ機械での前後比較で、許容幅は測ったばらつきから決める | 変更の時 | Unity の CI が無いので自動の門にはならない |
| 観測の能力 | §4 の各問いに、定義された記録で答えられる事。Off の費用と欠測の表し方 | 層 3 の run で実演 | Editor。Player で 1 回 |
| ゲームの評価 | SampleGame が自分で宣言した予算での判定 | SampleGame の合否 | Player |

- **静穏な Tick の確保 0 byte は設計の目標で、3 つを分ける。** (a) 測定の成立: S-9-2 は現行実装の値をそのまま基準値として測り、0 byte を成立の条件にしない。先回りの最適化をしない。(b) 改善の達成: 直すかは S-9-7 で決める。直すなら層 1 の前後比較が根拠になる。(c) 回帰の guard: 直した後に、0 byte の assert を既定の suite に入れる。測定機構自身の確保、対象の thread、backend、観測の on / off の境界は S-9-2 の A1 で定義する。
- **照会数が候補数以下である事は、現行方式の特性と回帰の条件である。** 将来の索引化を禁じる契約ではない。
- **Tick 時間の絶対値は合否にしない。** 「参照機で 5 Hz・frame の 1% に収まる候補数」のような特性値で記録する。
- **A-1・A-2（Architecture §21 §9）は Player の段が済むまで未判定と書く。** A-3〜A-5 は構造の不変条件で判定する。A-4 の memory の byte は参考値で、合否にしない。
- T-07 は S-9-1、T-08 は S-9-4a〜4c と S-9-5、T-09 は S-9-5〜S-9-7 が受ける。

（§7 / §8 は欠番。HANDOFF の Phase C / C' と番号を重ねない。）

## 9. スライス列

1 スライス = 1 ブランチ = 1 HANDOFF。規模は読解からの見込みで、各スライスの A1 で取り直す。

| # | スライス | 答える問い | 依存 | 規模の見込み |
|---|---|---|---|---|
| **S-9-1** 参照フライトと初回観測（Editor） | 既存の記録だけで、§4 の問いのどこまでが読めるか | なし | 1 スライス。SampleGame の runtime に経路の再生、既存の記録の採取、「問い → 読めた / 読めない / 理由」の表 |
| **S-9-2** 政策の基準値と構造の guard | 政策 Tick の費用は候補数・Focus 数・desired 数にどう依るか。長い列でも構造の性質は保たれるか | なし（S-9-1 と並行） | 1 スライス。test だけ |
| **S-9-3** SceneDirector 層の対照 | Scene 1 枚あたりの Framework の費用と、需要が供給を超えた時の振る舞いは | なし | 1 スライス。test だけ |
| **S-9-4a** 政策の観測モデルと `StreamingStats` | S1〜S3・S5 の値を、政策の計算を変えずに出せるか | S-9-2（検算に使う） | 1 スライス。Runtime の internal と Telemetry の name・payload |
| **S-9-4b** 要求の結末と asset の写し | L2・L3 に答えられるか | S-9-1 の表 | 1〜2 スライス |
| **S-9-4c** frame の度数と capture、Level と Off | L4・L5 に答えられるか | S-9-1 の表 | 1 スライス |
| **S-9-5** 実経路の負荷対照と寿命の合否 | 速度・テレポート・contentSet を変えても寿命の契約は保たれるか。§4 の問いに記録で答えられるか | S-9-1、S-9-4a〜4c | 1 スライス |
| **S-9-6** Player での参照フライト | frame・memory・絶対値は Player でどうか | S-9-5 | 1 スライス |
| **S-9-7** 評価、判断、harvest | SampleGame は自分の予算に収まるか。OSM は何を変え、何を変えないか | 全部 | 文書中心 |

- **最初に着手するのは S-9-1 と S-9-2 の並行。** 両方の数値が出た時点で、S-9-3 と S-9-5 の件数、S-9-4 の範囲を決め直す。精度を上げても判断が変わらないなら、そこで止める。
- **S-9-1:** 現在の Spring を使う場合の初回 fixture として、背の北縁の外の経路を検討する。保存済み全 Cell の体積・中心を照合した結果はこの fixture の根拠であり、Game の制作や他の workload を制限しない。fixture 前提の不一致、経路再生の失敗、記録取得の失敗、記録が提供しない値、Framework 契約の違反を分けて報告する。Title から InGame へ自動で進める方法も A1 で確かめる。HUD の再照合の費用が混ざることを manifest に書く。
- **S-9-2:** 既存の runner と Metrics を短い列で使う。構造の guard に足す反例は §11。測り方の入力は `STREAMING_POLICY_BENCHMARK.md` §4 の申し送り。`[Explicit]` の test を `run-tests.ps1 -Filter` で選べるかは Phase C で初回に確かめる。
- **S-9-3:** `AddScene` が同期に完了して時間の区間を切れるかは未確認。切れなければ、この層の値は件数と確保だけにする。
- **S-9-6:** Spring に入る Player の観測経路をここで作る。Architecture §24 §16.7 から S-9 に送られた「Player での Season / Cell VFX の描画の確認」と「常に simulate する配置済み VFX の画面外の費用」を引き取るかを A1 で決める。同じ節の残り 2 項目（`VFXRenderer` の状態、本番の SceneGraph で Season と Cell を同時に載せる経路）は本 program の問いに入らない。
- **S-9-7:** 選択肢は、現状維持、契約を保つ局所の改善、空間索引とロード済み identity 列の取得口、backend の比較、SceneDirector の撤退ライン（§21 §11）。空間索引だけを入れて遠方の resident の unload を漏らさない。判断は観測した領域に限る。
- **途中で止められる点:** S-9-1 と S-9-2 が済めば、読める事と読めない事の一覧と政策の曲線が残る。S-9-4 は層ごとに独立して検証でき、着手前や不成立の問いは表に「未提供」と書く。欠けている観測を発見したことは Telemetry 実装の完了を意味せず、実装と実利用の責任は S-9-4 / S-9-5 に残す。

## 10. 変更の根拠と、精度に払う費用

| 変更の種類 | 要る根拠 |
|---|---|
| 契約の違反 | 違反の再現と、修正後の回帰 |
| 契約を保つ局所の改善（例: Tick の集合の再利用） | 層 1 の同じ条件の前後比較、既存 test と guard が通ること。SampleGame の予算超過や別ゲームの実測は要らない |
| 観測の追加 | §4 の問いのどれに答えるかと、参照実験がその値を使うこと。値の意味・欠測・Off の費用の定義。internal で足りるなら internal |
| アーキテクチャの変更（空間索引、取得口、backend の交換、撤退） | 実経路でその部品が支配的だという帰属、対象の規模と負荷、代替との比較、G-6・Ready・親 unload・cancel の同等性。SampleGame が遅いだけでは決めない。速いだけで将来の必要を否定もしない |

精度は、読解、一発の測定、管理された測定（暖機・反復・分布・固定の manifest）、独立に検算できる証拠（raw の全列・復元・offline の照合）の順に費用が上がる。S-9 は 3 段目までを使う。4 段目は §11 の契機が来た時だけ検討する。

## 11. 採らなかった物と、戻す契機

| 採らなかった物 | 失う知識 | 戻す契機 |
|---|---|---|
| S-9a-2c（逐次集計、raw、復元、offline の照合。PR #231） | 5,000 Tick × 10,000 候補級の列を資源の中で流す力。第三者が raw から B1〜B4 を再計算できる事 | 短い列で再現しない不具合が疑われた時、結果が争われた時 |
| 24 件の固定行列 | 4 軸の交互作用の網羅。固定名での件数の経時比較 | 1 軸の対照で説明できない差が出た時に、その組だけ足す |
| Tick 時間の絶対値の凍結（旧 B5） | 一言で言える合否 | owner が参照機の目標を置くと決めた時 |
| Streaming 専用の表示 | 専用画面での確認 | `DEBUG_COMMAND_VISION.md` の段 A |
| 重い payload の題材 | payload が支配する時の frame と memory | §5 の再評価の時点 |

構造の正しさは、既存の test が既に持つ反例に、次の 6 本を足す（S-9-2）。

- retain だけの帯を通る列（stale の開始、収束、窓）。
- Add の遅延より短い往復テレポートの後の残留 0。
- テレポート先が別の Focus の始点と重なる列。
- desired が枠の数十倍ある時の、排出の全区間での距離順と上界。
- 候補が多い時の遠方 resident の回収（将来の索引化の guard）。
- 半径の境界と同距離の候補の順序。

## 12. 未検証と制約

- Unity を実行していない。§3 の実経路の Play は文書の記録で、原証拠は見ていない。
- 参照フライトを Title から InGame へ自動で進め、Player で終了まで通せるかは未確認。
- 体積の中心は 2 件だけ確かめた。
- Player の scripting backend、release の Player で frame ごとの確保を取れるかは未確認。
- Content Directory の残数を読む口が無い、という点は調査した範囲での結論である。S-9-4b の A1 で取り直す。
- span の分解能、並行ロード時の memory の帰属、Off の時の費用は読解で、測っていない。
- スライスの数と規模は、S-9a-1・2・2b の実績 1 件と読解からの概算である。
