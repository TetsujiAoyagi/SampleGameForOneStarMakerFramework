# Streaming の計測と観測（S-9）の program（`STREAMING_S9_PROGRAM`）

> type: program
> ステータス: **S-9-7 の owner 決定を反映し、S-9 は追加計測なしで完了（2026-12-28）。** 判断は [Architecture §21 §9〜§11](../../unity/Assets/Docs/Architecture/21-scene-streaming.md#9-テレメトリと受け入れ条件)、ロード中のセル撤去は、K2c（PR #367）が EditMode の統合テストで確認した（同 §9 の A-5。Player の実経路では未確認）。
> 位置付け: [SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md) §6 の S-9 の全体。完了済みの純政策の測定器の定義は [STREAMING_POLICY_BENCHMARK.md](STREAMING_POLICY_BENCHMARK.md) が持つ。
> owner: root（依頼者）。created: 2026-12-01。期限: 2027-01-31、または各スライスへの取り込み。参照 base: `7392331a`（2026-12-01 の `origin/develop`）。
> harvest 先: `docs/streaming/STREAMING_CURRENT_SPEC.md` §6（測定記録）、`unity/Assets/Docs/Architecture/12-telemetry.md` と `28-telemetry-contract-v3.md`（記録の契約）、`tools/DebugStudio/src/DebugStudio.Cli/README.md`（読む口）、`21-scene-streaming.md` §9〜§11（受け入れ条件の読み替えと判断記録）、`05-scene.md` §5.12（要求の結末）、`SEASON_WORLD_DESIGN.md` §4・§6・§10。全スライスの harvest の後に本書を `git rm` する。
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

**2026-12-01 の改稿（PR #233 の横断レビュー）:** owner の方針は「S-9 の目的は、OSM と DebugStudio で使える有用なテレメトリ基盤を作ること。SampleGame の計測は目的ではない。背伸びはしない」。この方針で上の裁定を次のとおり読み替える。owner は改稿した本文を 2026-12-02 に採用した。

| 裁定 | 読み替え |
|---|---|
| 1（終了条件 5 種類） | 「観測の能力」を主の終了条件にする。「ゲームの評価」は S-9 の完了条件から外し、契機が来た時に SampleGame の側で決める（§6） |
| 2（スライス列） | §9 の列に置き換える。S-9-1（参照フライトと初回観測）は取り下げた。「既存の記録で何が読めるか」は §3.1 の静的な読解で答え、参照フライトは観測を作った後の S-9-5 に入れる |
| 6（観測モデルだけを S-9 で作る） | 各観測は、OSM が出す所から DebugStudio で読める所までを 1 つのスライスで通す。DebugStudio の側で S-9 が作るのは、受けた telemetry を name と対象で絞って読む口までで、専用の画面は作らない（§4） |

裁定 3・4・5 は変えない。取り下げた S-9-1 の計画で確かめた事実のうち使う物は、参照フライトのスライス（[PR #363](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/363)）で使った。

**2026-12-01 の owner 方針更新（PR #233）:** SampleGame の制作を S-9 のために止めない。y=4 / y=5 の計測目的の昇格禁止と、W-8 の desired 全件 Generated 前提を外す。SampleGame の地形・演奏レイヤは Game の目的で制作し、Generated は制作履歴として扱う。参照 workload は実行時の content・候補・経路と条件を記録し、比較するときだけ条件を揃える。取得不能な旧 revision を存在するものとせず、取得可能性を確認し、比較できなければ別 workload として扱う。専用の version 固定機構や永続保存の保証は新設しない。SampleGame 自体の目的から制作条件が必要なら別途 Game 側で決める。

## 2. 目的と利用者

- **目的:** OSM と DebugStudio で使える、有用なテレメトリ基盤を作る。OSM を使うゲームが、ロードと Streaming の費用（処理時間、待ち時間、不要な確保と常駐）と寿命の状態を、OSM が出す記録として DebugStudio で読めること。同じ記録がファイルに残り、後から機械で読めること。
- **利用者:** (a) OSM を使うゲームの開発者。自分で計装せずに、動いているゲームへ DebugStudio をつないで値を読む。(b) OSM の開発者。同じ仕事の費用の前後比較と、契約の回帰を見る。(c) 検証の driver と判定の担当（AI を含む）。CLI と保存された記録を機械で読んで照合する。
- **分担:** 値の意味・単位・正本・欠測の表し方は Framework が定める。受信・保存・読む口は DebugStudio が持つ。許容予算と品質との兼ね合いはゲームが定める。
- **SampleGame の位置:** 基盤を実経路で動かして確かめる最初の利用者である。SampleGame の性能の測定と評価は S-9 の成果物ではない。Plane / Box 中心の軽い環境なので、数値を実ゲームや OSM 全体の性能として書かない。SampleGame と Harness に置く仕掛けは、基盤を動かす最小の駆動役に留める。
- **目的でない物:** ベンチマーク基盤の完成、SampleGame の性能の証明、Megacity との比較、汎用の計測基盤の先取り（共通の ID 基盤、汎用の capture 機構、専用の画面）。DOTS / Jobs / Burst への移行を先に決めず、現行の managed 実装を基準値として測る。
- **成果の測り方:** スライスの成果は、OSM の Telemetry（発行と契約）と DebugStudio（受信・保存・読む口）に落ちた分で測る。不足の一覧を作ることは成果ではない。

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
| 政策の内側 | `StreamingStats` | P の計数と Verbose の候補・要求の詳細を提供。常駐報告は政策の照会結果 |
| Tick の時間 | 無し | `UpdateSystemRuntime` に system ごとの時間は無い。`SessionWorldStreamingDriver` は `UniTask.Delay` の loop で、UpdateSystem に登録していない |

- **負荷を作れる既存資産:** `TestableSceneDirector`（Unity の Scene のロードとアンロードだけを差し替え、gate で所要を制御できる。`SetupWorldWithCellGrid` で枚数を変えられる）。contentSet 3 種（`spring-full`、`spring-whitebox`、`spring-planner-whitebox`）。遊べる Player（`playable`、`spring-full`）。Harness の scenario 基盤。
- **体積:** `Spring_Cell_3_5` の中心は z = 1375、`Spring_Cell_3_4` は z = 1125（2 件を確認）。

### 3.1 記録の経路と、10 の問いに今読める範囲（2026-12-01、`5520e1be` の静的な照合）

S-9-4b の実装を反映した。Editor Play の実経路では Scene の phase と要求の結末が DebugStudio の保存と CLI まで届くことを確認した（PR #234）。経路全体の利用と Player での確認は、参照フライト（S-9-5・S-9-6）で済んだ。

**OSM が出す所:**

- name に `ScenePhase` が加わり、Scene の状態ごとの時間と `SceneLoad` / `SceneUnload` の要求の結末を出す。
- `telemetry:level` は Verbose / Summary / Off を選び、省略時は debug build が Verbose、それ以外が Summary。
- `WorldStreamingController` の公開面は `Candidates`、`Settings`、`Backend`、`Tick` だけである。
- sink は 2 本: rolling log へ書く `JsonFileTelemetrySink` と、DebugSocket へ送る sink（`debugSocket` が有効で `SendTelemetry` の時だけ登録）。

**観測を 1 つ足す時に触る所:** S-9-4b では既存の wire 欄 `targetIdentity` / `stage` を再利用し、Foundation の `TelemetryEnums.cs`、`TelemetryPayload.cs`、`DebugTelemetryPayloadV1.Mapping.cs`、Runtime の Scene producer、DebugStudio の `TelemetryRecordExportMapper.cs` を変更した。CLI と formatter に読み口を追加し、Contract v3 と CLI README を更新する。既存欄だけなら yaml、Contracts 生成物、Elastic template の変更は不要。数値など新しい欄を足す場合は wire schema、生成物、export と Elastic の対応も必要で、この経路の実測は S-9-4a が持つ。`JsonFileTelemetrySink` は固定列で、未測定の値に 0 が入るため shape で判別する。

**DebugStudio が受ける所:**

- 受けた telemetry を rolling の NDJSON へ自動で保存する（`TelemetryPersistenceService`）。
- Telemetry パネルは、件数、最新 1 件、直近 20 件の文字列、export、Elastic への push を持つ。保持は 256 件。name や対象で絞る表示は無い。
- CLI の `telemetry` は保存 file を name、target、stage、session で絞る。`compare` は `AppStartup` と `SceneLoad` の所要、Bottleneck の件数を 2 つの session で比べる。

**10 の問い（§4）に今読める範囲:**

| # | 今読める範囲 | 読めない物 |
|---|---|---|
| L1 | `ScenePhase` の状態ごとの時間と要求 span | 受付から Stable までの厳密な時間。Stable 到達は phase の行だけでは判別できない |
| L2 | 記録された要求の結末と所要 | 一部例外出口で欠測する要求とその結果、要求行と特定の Scene 寿命の厳密な対応 |
| L3 | Installed Built の Editor Play で、DebugStudio に保存した `AssetRetention` の時系列から owner ごとの取得数、registry/cache の数、attached Directory の token・session・後始末を読める。Scene の終了は同じ個体の Verbose の境界行と照合する。点観測は `osm.scenes` の管理集合と `IAssetDiagnostics` の owner 指定の写し | Player、物理常駐量、標本の間の保持数 |
| L4 | 一部。`ProfilerSummary` の 1 秒平均 | frame 時間の度数、frame ごとの値 |
| L5 | Level を設定できる | Off の費用の測定、欠落の数（`producerSequence` の欠番は欠落を意味しない） |
| S1 | 読めない | 候補の状態の分類 |
| S2 | Stable 到達を別途確かめた寿命のロード phase の和（待ちを除く） | desired に入った時刻、発行までの待ち、発行から Stable までの厳密な時間 |
| S3 | 読めない | backlog、stale、取消の比 |
| S4 | 実行時は読めない | Tick の時間・確保・照会数（測定は S-9-2） |
| S5 | 点観測で導ける（Stable の resident と候補の体積、Focus から計算） | 記録としては無い。経路全体の値 |

この表は S-9-4a〜4d の入力である。実経路の run で「読めない」を確かめるためのスライスは置かない。

### 3.2 S-9-4c の観測範囲

S-9-4c（PR #324）は L4 の frame 間隔の度数と対象ロードの capture、L5 の欠測と Off の費用を実装した。詳細は [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md#フレーム間隔の度数とロード診断) と [CLI README](../../tools/DebugStudio/src/DebugStudio.Cli/README.md) を参照。

描画あり Editor Built Play では Spring_Cell_0_3 の S=E=912 を確認した。同一 session の契機を照合し、600 slot の取得・保存欠測は 0/0、前・重なり・後は 479/2/119。結果を見た後に同一 frame のロードを許容する条件へ再凍結した。複数 frame にまたがる実ロードと Player の経路は未確認。境界の反例は合成テストで確認した。frame 間隔の伸びの原因は確定しない。

Off では観測専用の値取得と組立を省く。Scene の状態計時、要求制御、既存 span の解放などは残る。局所的な対照・Off・Verbose の測定値は実アプリ全体の費用を表さない。全 EditMode 回帰は owner 判断で適用除外とし、対象の描画あり検証、反例、T0、必須 PR checks を採用した。対象外と統合後の全体状態は未確認。
## 4. 診断の問いと観測

観測は、次の問いに答える分だけ持つ。L は全ゲーム、S は距離政策を使うゲームの問いである。

| # | 診断の問い | 要る値 | 正本の層 |
|---|---|---|---|
| L1 | この Scene は受付から Stable まで何 ms で、どの phase が長いか | span と phase の所要 | SceneDirector |
| L2 | 出した要求は結局どうなったか | 記録された要求の結末（取消 / 失敗 / 合流 / 保留など）と所要。一部例外出口は欠測する（§3.1） | SceneDirector |
| L3 | 手放した後に何が残っているか | 管理集合、owner ごとの asset、token・session の数 | SceneDirector / AssetManagement |
| L4 | ロードで frame がどれだけ伸びたか | frame 時間の度数。診断の区間では frame ごとの値 | Profiler 系 |
| L5 | 観測を切れば費用は 0 か。記録は欠けていないか | Level の設定、Off の費用、欠落の数 | Telemetry |
| S1 | なぜこの候補はまだ載っていないか | 候補の状態の分類（desired の外 / 枠待ち / Add 中 / Remove 待ち / 載っている / retain だけ） | Controller |
| S2 | desired に入ってから Stable まで何 ms か | desired に入る → 発行（政策の待ち）→ Stable（L1） | Controller と SceneDirector |
| S3 | 政策は移動に追従できているか。無駄なロードは | backlog の時系列、載った時点で retain の外だった件数、取消の比 | Controller |
| S4 | 政策そのものの費用は | Tick の ms・byte・照会数と、候補数・Focus 数・desired 数の関係 | 測定（test）。実行時は UpdateSystem |
| S5 | 載っているべきでない物は | retain の外の resident 数 | Controller |

- **10 問は診断の全体像で、S-9 が実行時の記録として提供する範囲はその一部である。** 実行時に提供するのは L1〜L3、L4 の frame 時間、L5、S1〜S3、S5。S4 は S-9-2 の test の測定で答え、実行時の値（system ごとの Tick 時間）は提供しない。L4 の frame ごとの確保も提供しない。どちらも下の「送る」に入る。提供しない値は「未提供」と記録し、能力を実装済みと書かない。これを埋めるために UpdateSystem の計測や測定器を S-9 に足さない。
- S2 の終点は Stable で、可視や描画の完了ではない。desired は空間政策の上の需要である。
- S2・S3・S5 の定義は `STREAMING_POLICY_BENCHMARK.md` §5.3 の Metrics（発行待ち、初回ロード待ち、stale completion、backlog、cancel 後残留）を使う。実行時の値は、模型 backend の上でこの定義と独立 oracle に突き合わせて検算する。共通の code 同士の一致だけで正しいとしない。

設計の規則:

1. **機能ごとに観測モデルを 1 つ持つ**（不変の値）。pull の写し、Telemetry の sample、test は同じモデルの薄い adapter にする。internal から始め、公開の C# API は Game 側の利用が出た時に別に判断する。
2. **常時の要約と診断の capture を分ける。** 常時は低頻度の件数と度数。capture は区間を切って全件を取り、開始と終了、標本数、欠落数、manifest を持つ。
3. **層をまたぐ相関は既存の識別で行う。** identity と frame 番号・時刻だけでは、同じ identity の再ロード、合流、cancel、同じ frame の複数の要求を一意に結べない場合がある。既存の `traceId` / `spanId`、`sessionId`、`producerSequence`、SampleGame の発行操作の識別がどこまで使えるかを S-9-4a・4b の A1 で先に確かめ、S2 と L2 に要る対応だけを保証する。共通の ID 基盤は新設しない。`producerSequence` の欠番は、filter と接続の範囲による欠番と区別する。
4. Contract v3 の kind（span / sample / event）を増やさない。増やすのは name と payload 形だけ。欠測は key を省く。
5. **観測は DebugStudio で読める所まで通して 1 つと数える。** 各スライスは、OSM が値を出す、wire を通る、DebugStudio が保存する、CLI で name と対象を絞って読める、までを受け入れ条件に入れる。Telemetry パネルで新しい name の値が読めるかは、最初のスライス（S-9-4b）の A1 で確かめ、読めなければ読める最小の表示を足す。専用の画面と時系列の表示は作らない。
6. **観測を足す経路は、最初の 1 個を足す時に決める。** S-9-4b の A1 で、形を 1 つ足す時に触る file（§3.1）を数え、後続の 4a・4c・4d が同じ手順で足せる形を選ぶ。選択肢には、今の手順のまま足す事も含める。汎用の仕組みを先に作らない。rolling log の 0 埋め（§3.1）を直すかも同じ時に決める。
7. **証拠は基盤で取る。** 実経路の run の記録は、OSM の telemetry と DebugStudio の保存で取る。それで取れない値は、SampleGame や Harness に専用の記録器を足して取らず、基盤の不足として観測に足す。

S-9 に入れる物と送る物:

- **入れる:** Scene の phase の所要と要求の結末、政策の観測モデルと `StreamingStats`、asset の保持数の写し、frame の度数と capture、Level の設定と Off の費用。DebugStudio の、受けた telemetry を絞って読む CLI の口。
- **送る:** system ごとの Tick 時間と frame ごとの確保、driver の UpdateSystem への登録（2026-11-27 の裁定 P5 の UpdateSystem / Profiler の計画。まだ無い）。asset のロード span と常駐 cache（AssetManagement の計画）。Scene の写しと event の push、WPF の保持と時系列の表示、コマンドの口の整備（`DEBUG_COMMAND_VISION.md` の段 A〜G。モデルは S-9 が作った物を使う）。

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
| 参照条件の特性値 | 層 1 の曲線（候補あたりの ns、Tick あたりの byte、照会数、伸びの形）、層 3 の phase 別の所要と frame の度数。層 2 の Scene 1 枚の費用は、S-9-3 を実施した時だけ記録する | 合否なし。条件を添えて記録する | 層 1・2 は Editor（Mono の値と明記）。層 3 の frame・memory・絶対値は Player |
| 回帰の基準 | 構造は自動。時間と確保は同じ機械での前後比較で、許容幅は測ったばらつきから決める | 変更の時 | Unity の CI が無いので自動の門にはならない |
| 観測の能力（主の終了条件） | S-9 が実行時に提供すると決めた問い（§4。L1〜L3、L4 の frame 時間、L5、S1〜S3、S5）に、DebugStudio が保存した記録と CLI の読む口だけで答えられる事。Off の費用と欠測の表し方。S4 は S-9-2 の test の記録で答え、実行時は未提供と記録する | 層 3 の run で実演（S-9-5） | Editor。Player で 1 回 |
| ゲームの評価（S-9 の完了条件から外した） | SampleGame が自分で宣言した予算での判定 | SampleGame の合否。契機が来た時に SampleGame の側で決める | Player |

- **静穏な Tick の確保 0 byte は設計の目標で、3 つを分ける。** (a) 測定の成立: S-9-2 は現行実装の値をそのまま基準値として測り、0 byte を成立の条件にしない。先回りの最適化をしない。(b) 改善の達成: 直すかは S-9-7 で決める。直すなら層 1 の前後比較が根拠になる。(c) 回帰の guard: 直した後に、0 byte の assert を既定の suite に入れる。測定機構自身の確保、対象の thread、backend、観測の on / off の境界は S-9-2 の A1 で定義する。
- **照会数が候補数以下である事は、現行方式の特性と回帰の条件である。** 将来の索引化を禁じる契約ではない。
- **Tick 時間の絶対値は合否にしない。** 「参照機で 5 Hz・frame の 1% に収まる候補数」のような特性値で記録する。
- **A-1・A-2（Architecture §21 §9）は Player の段が済むまで未判定と書く。** A-3〜A-5 は構造の不変条件で判定する。A-4 の memory の byte は参考値で、合否にしない。
- **W-8 と S-9 の完了は別である。** `SEASON_WORLD_DESIGN.md` §10 の W-8 は、S-9 の基盤を使う SampleGame の側の受け入れ条件として残る。A-1・A-2 の予算の判定は W-8 が持ち、S-9 の完了を待たせない。S-9 が A-1・A-2 に渡すのは、判定に使える記録である。
- T-07 は S-9-5、T-08 は S-9-4a〜4d と S-9-5、T-09 は S-9-5〜S-9-7 が受ける。T-09 のうち S-9 が受けるのは、記録の提供、A-3〜A-5 の判定、撤退の判断で、A-1・A-2 の予算の判定は W-8 が持つ。Architecture §21 への反映は S-9-7 の harvest で行う。

（§7 / §8 は欠番。HANDOFF の Phase C / C' と番号を重ねない。）

## 9. スライス列

1 スライス = 1 ブランチ = 1 HANDOFF。規模は読解からの見込みで、各スライスの A1 で取り直す。

**S-9-5 と S-9-6 は 1 つのスライスで行い、2026-12-27 に終えた（[PR #363](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/363)）。** 判定は Editor、Player の幅 1、幅の対照の 3 つに分け、どれも GO だった。値は `docs/streaming/STREAMING_CURRENT_SPEC.md` §6、計画と判定の記録は [最後の版の HANDOFF（`1a468db5`）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/1a468db5d0217ccfe1fcc6e0267226d289f450cd/docs/handoff/STREAMING_REFERENCE_FLIGHT_BASELINE.md)。下の「S-9-5」「S-9-6」の項は計画の時の要求で、結果は「S-9-5・S-9-6 の結果」の項に在る。

| # | スライス | 答える問い | 依存 | 規模の見込み |
|---|---|---|---|---|
| **S-9-4b** Scene の phase と要求の結末を DebugStudio まで通す | L1・L2 に DebugStudio で答えられるか。観測を 1 つ足す経路はどうあるべきか。Level を設定できるか（L5 の前半） | なし | 1〜2 スライス。OSM は SceneDirector の観測モデル、Telemetry の name・payload、Level の設定の口。DebugStudio は受信・保存と CLI の読む口 |
| **S-9-2** 政策の基準値と構造の guard | 政策 Tick の費用は候補数・Focus 数・desired 数にどう依るか。長い列でも構造の性質は保たれるか | なし（S-9-4b と並行） | **完了**（PR #239、2026-12-13）。test だけ |
| **S-9-2-byte** S-9-2 の byte 計測経路 | Editor Mono で同期 Tick の managed byte を、既知割当の対照とともに測れるか | S-9-2 revision 4 の byte 以外の受入記録 | 1 スライス。test のみを想定し、A1 で実測の担当と範囲を確定 |
| **S-9-4a** 政策の観測モデルと `StreamingStats`（完了、PR #319） | S1〜S3・S5 の値を、政策の計算を変えずに出し、DebugStudio で読めるか | S-9-2（検算に使う）、S-9-2-byte（byte 値または未成立の限界を受け取る）、S-9-4b（足す経路） | 1 スライス。Runtime の internal と Telemetry の name・payload |
| **S-9-4c** frame の度数と capture、Off の費用（検証済み、PR #324） | L4 と L5 の後半に答えられるか | S-9-4b | 1 スライス |
| **S-9-4d** asset の保持数の写し（検証済み、PR #328） | L3 の保持数を Editor Play の保存行から読める | S-9-4b | 1 スライス |
| **S-9-5** 参照フライトと実経路での利用（Editor。検証済み、PR #363） | DebugStudio が保存した記録と CLI だけで、S-9 が実行時に提供すると決めた問い（§4）に答えられるか。出入りを繰り返しても寿命の契約は保たれるか | S-9-4a〜4d | S-9-6 と 1 スライス。SampleGame の runtime に経路の再生と、Title の自動開始を足す |
| **S-9-6** Player での参照フライト（検証済み、PR #363） | Player でも同じ記録が取れるか。frame・memory・絶対値は Player でどうか | S-9-5 | S-9-5 と 1 スライス |
| **S-9-7** 判断と harvest（完了） | Full ティアは共通の Scene System で寿命を管理し、K2c で SceneKernel へ移す | S-9-2、S-9-4a〜4d、S-9-5/6 と PR #365 の既存証拠 | 追加計測なし。A-1/A-2 の予算判定は W-8、ロード中のセル撤去の確認は K2c（PR #367 で済み。Player の実経路では未確認） |
| **S-9-3** SceneDirector 層の対照（保留） | Scene 1 枚あたりの Framework の費用と、需要が供給を超えた時の振る舞いは | 契機: S-9-4a・S-9-5 の値で、SceneDirector の層への費用の帰属が要ると分かった時 | 1 スライス。test だけ |

S-9-1 は欠番（取り下げ。§1 の改稿）。

- **最初に着手するのは S-9-4b と S-9-2 の並行。** S-9-4b が観測を足す経路を決めるので、4a・4c・4d はその後に切る。4a・4c・4d の間に順序の依存は無い。精度を上げても判断が変わらないなら、そこで止める。
- **S-9-2 の 2026-12-05 owner 方針（S-9-2 revision 4 は 2026-12-05 に A3 凍結）:** 現在の PR #239 は byte allocation の検証だけを受入から外し、時間・照会数・構造・trace の条件は保ったまま byte 以外の判定まで進める。これは byte 未測定を 0 または成功とみなす許可ではない。S-9-2 revision 4 の A3 凍結（2026-12-05、owner 承認）と現 PR の受入後、次の work item として S-9-2-byte に着手し、その後 S-9-4a に進む。S-9-2-byte の責務 owner はその slice の A1 主担当、全体 owner は依頼者とする。完了条件は、(1) 同じ Editor Mono / EditMode test thread の既知 managed allocation を byte 単位で観測できる正例と、観測しない時に欠測とする負例、単位・窓の記録を確立する、(2) 成立するなら S-9-2 と同じ6条件×5反復の同期 Tick byte 値を記録し、発行・配送・Tick外の計測器費用を混ぜない、または (3) bounded な試行で成立しないなら、試した経路と欠測理由を確定し、別単位の profiler event を代替にせず未成立として返す。いずれも 0 埋め・成功扱いをしない。S-9-4a には S-9-2 が成立させた時間・照会数・構造・trace の証拠を渡し、byte の値・欠測理由・範囲・次に必要な判断を別欄で渡す。S-9-2-byte が byte を成立させなかった場合も、その限界を明記して S-9-4a が byte を測定済みと扱わない。S-9-2-byte の A3 は、この方向を実行可能な条件へ具体化してから owner が凍結する。bounded 試行は最大2経路（既存の current-thread counter と、Editor Mono で別に確かめる1経路）を、各々既知割当の正例確認まで行い、不成立なら欠測理由を残して返す。依存は結果の受取であり成立の待ちではない。不成立でも S-9-4a は止めず、byte を測定済みと扱わせない。
- **S-9-4b:** 材料は既にある。phase の所要は `SceneEvent` が持ち、要求の結末は SceneDirector が知っている。観測モデルを SceneDirector の側に internal で置き、telemetry はその薄い adapter にする（§4 の規則 1）。`OnSceneEvent` の通知と実際の遷移のずれ（`DEBUG_COMMAND_VISION.md` §4 の段 A に一覧がある）と、span と phase の時計が 2 系統である事を A1 で扱う。Level は production の code から設定できる口を作り、既定値を決める。DebugStudio の CLI に、受けた telemetry を name と対象で絞って機械可読で返す読む口を足す。スライスが大きければ、OSM の発行と DebugStudio の読む口で作業を 2 つに分けてよいが、能力の成立は、OSM が実際に出した値が wire、保存、CLI まで通った時とし、後続の依存もこの成立を基準にする。Player での DebugSocket の telemetry の配線と有効化の条件は、A1 で静的に確かめる（Player 全体の検証は S-9-6）。
- **S-9-5:** 参照フライトは、通常の Title → InGame の経路で Focus を横断させる駆動役である。SampleGame に足すのは runtime の経路の再生と入力の占有・返却だけにする。記録は DebugStudio の保存で取り、地点ごとの待ち合わせ、専用の記録器、表の生成器を作らない（§4 の規則 7）。問いへの答えは、保存された記録と CLI の出力から人または AI が書き、未提供の問い（S4 の実行時の値、L4 の frame ごとの確保）は未提供と書く。初回の fixture の候補は、現在の Spring の背の北縁の外の経路である。fixture の前提の不一致、経路の再生の失敗、記録の取得の失敗、記録が提供しない値、Framework の契約の違反を分けて報告する。速度・テレポート・contentSet の対照は、1 本目の run が通った後に件数を決める。
  - **Scene System の再設計からの入力（2026-12-24）。** 観測の口は [PR #345](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/345) で実装済み。S-9-5 の A1 は次を決める。
    - 経路: 常駐の多い中央の横断、boost、teleport、枝の撤去を含める。**終わりに出入りの止まった時間を置く**（gate の待ちは開いた時にだけ行が出る）。
    - 条件: Content Directory の経路で、費用の run は Summary。`telemetry:profiler:enabled` を有効にし、その実効値、ロードの幅、経路の版、content の revision、Editor のコード最適化（Debug / Release）を run の記録に残す。繰り返しの数と、ばらつきの見方を決める。
    - ロードの幅 1 と 2 の切替: 測定用の Editor と Player build の両方で選べる形にする。条件は [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の「次の作業」の 3。Editor で同じ飛行を使い、幅 1 で 1 本ずつ Unity に渡る事と、幅 2 で違う identity の操作を同時に渡せる事を `ContentSceneLoad` の native 区間で検査する。どちらの幅でも同じ identity の重複を許さない。Editor の結果は手順の成立の確認に使い、幅の判断材料は S-9-6 の Player から取る。
    - 内訳: 同じ飛行を Verbose で別に 1 本取り、`StreamingStats` の発行・bind・撤去と `SceneLoadPeriod` を結ぶ。#344 の `SceneRequest` で、要求が決着するまでの時間も読む。需要・発行・個体の結び方と欠測の扱いは [観測の契約](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md#scene-load-probes) に従う。Verbose の frame は費用比較から外す。
    - 駆動役は Player でもそのまま動く形にする（S-9-6 で作り直さない）。測定用の切替と駆動役の利用条件は S-9-5 の A1 で定める。
- **S-9-2 の結果（PR #239、2026-12-13 に完了）:** 構造の guard と、6 条件 × 5 反復 × 160 Tick の同期 Tick の時間・照会数を、test と記録で取った（中身と参考値は `docs/streaming/STREAMING_CURRENT_SPEC.md` §6）。byte は受入から外し、S-9-2-byte へ送った。全 EditMode の回帰は、owner の例外承認（2026-12-13）で `flow.md` の 2026-12-09 の規則に移し、最終の head で `-WithGraphics` の全回帰ゲートを通した。証拠の監査が挙げた後続の入力は次のとおり。
  - **S-9-4a へ:** (1) 冷開始の Tick 0 は `initial`（move では `moving`）の分布に含まれ、冷開始だけの集計行が無い。値は per-Tick の記録に在り、定常の中央値より大きい（scale54 で約 1.6 倍）。区間の値を使う時は Tick 0 を分けて読むか、label を足す。(2) 計時 run の中で GC が起きる。scale10000 の p99・最大は GC を含むので、Controller の Tick の費用の上振れとして読まない。(3) 既存の Metrics は、desired へ再入した時点で loaded だが Remove 保留中の ID の初回ロード待ちを 0 と数える。「ロード待ち」を利用者の待ちとして使うなら、定義を確かめる。
  - **測定の照合を流用する時:** 照合の模型は、Controller が Add 保留中の候補にも retain の外で Remove を出すことを入れる。6 条件では Add 保留中の候補が retain の外へ出ないので結果は変わらないが、移動の大きい条件では効く。manifest の lock hash は、working tree（CRLF）の `packages-lock.json` の bytes の hash で、git blob の hash ではない。
  - **Harness へ:** 同じ PC で全 EditMode の run を 2 本並行すると、Build.Units の lease・gate の予約の test が互いに落ちることがある（2026-12-13 に 1 回観測。共有の lock の置き場が疑わしいが、原因は未確定）。長い checkout path では、package cache の vendor の asset の import が `DirectoryNotFoundException` で失敗した（test の結果には影響しなかった）。
- **S-9-2（計画時の記述）:** 既存の runner と Metrics を短い列で使う。構造の guard に足す反例は §11。測り方の入力は `STREAMING_POLICY_BENCHMARK.md` §4 の申し送り。`[Explicit]` の test を `run-tests.ps1 -Filter` で選べるかは Phase C で初回に確かめる。revision 4 では byte allocation の受入だけを S-9-2-byte へ送り、時間・照会数・構造・trace の受入は維持する。
- **S-9-2-byte の結果（PR #317）:** Unity 6000.6.9f1 / Direct3D 11 の Editor Mono で専用実験を 1 回実行。counter は既知割当を観測できず、Profiler の frame は 120 update で取得できなかった。正式 byte は全値欠測のため、S-9-4a には今回の適用範囲、経路ごとの対照と原記録を渡す。時間・照会数・構造・trace は PR #239 の検証結果を使う。次に raw を試す場合は Editor frame 進行の独立記録を取る。実 backend と Scene Kernel の評価には別の計測が必要。
- **S-9-4a の結果（PR #319）**。政策が読んだ候補・保留・常駐報告の集計、詳細な発行と終端、受理個体の Stable 境界を DebugStudio の保存行で照合できる。読み方の正本は [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) と [CLI README](../../tools/DebugStudio/src/DebugStudio.Cli/README.md)。Editor の installed Built Play では、`Spring_Cell_0_3` の初回 P と同じ Tick の発行（priority 0）、同一個体の Stable を確認した。この1試行の政策待ちは 44.866 ms、Stable まで 229.236 ms。S-9-5 では同じ読み口を横断の入力に使い、完全な観測区間と欠測を区別する。物理常駐、Player、費用、横断の分布はそれぞれ別の検証が要る。
- **S-9-3:** Scene の要求が同期に完了して時間の区間を切れるかは未確認。切れなければ、この層の値は件数と確保だけにする。
- **S-9-6:** Spring に入る Player の観測経路をここで作る。Architecture §24 §16.7 から S-9 に送られた「Player での Season / Cell VFX の描画の確認」と「常に simulate する配置済み VFX の画面外の費用」を引き取るかを A1 で決める。同じ節の残り 2 項目（`VFXRenderer` の状態、本番の SceneGraph で Season と Cell を同時に載せる経路）は本 program の問いに入らない。
  - 今の Director の幅 1 で Player の基準値（[観測の契約](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md#scene-load-probes) の 4 つの口）を取る。S-9-5 の測定用の切替で幅 2 を選び、同じ飛行・機種・build 条件・content revision・Level（Summary）・profiler 有効の条件で対照を取る。native 区間で両条件の切替を確かめ、効果は `ContentSceneLoad.elapsedMs` と `SceneLoadPeriod.elapsedMs` で比べる。この対を、ロードの幅を広げるかの owner 判断の材料とする。
  - 同じ飛行の暖機後に、幅 1→2 と 2→1 の組を交互に同数取る。暖機の run は比較集計から外す。各 run に組・順番・幅・暖機や cache の事前条件を残し、実測していない cache の状態は不明と記す。回数は S-9-5 の A1 で決める。
  - frame は上限なしで回す。経路の版、build の種類、機種、ロードの幅、content revision、Level、`telemetry:profiler:enabled` の実効値を値に添える。超過数と、事前に定めた値以上の `maxIntervalMicroseconds` を持つ窓の数は、どちらも単調時計で測った飛行の観測時間あたりで比べる。
- **S-9-5・S-9-6 の結果（PR #363、2026-12-27）:**
  - 保存した記録と CLI だけで、実行時に提供すると決めた 9 問（L1〜L3、L4 の frame 時間、L5、S1〜S3、S5）に、Editor と Player の両方で答えられた。未提供は、S4 の実行時の値、L4 の frame ごとの確保、Player の管理集合（`osm.scenes` が無い）、GPU の時間である。
  - 短い間に続いた app の log の行が DebugStudio の保存から抜ける欠陥を直した（[Telemetry](../../unity/Assets/Docs/Architecture/12-telemetry.md) §10.5）。
  - 飛行の流し方は [Harness の README](../../tools/Harness/README.md) の「参照フライト」。設定（`referenceFlight:laps`）が無ければ、飛行も Title の自動開始も起きない。
  - Spring の Season の VFX は Player の画面で見えた。Cell の VFX と、画面外の VFX の費用は見ていない（Architecture §24 §16.7 に残す）。
  - **S-9-7 への入力:** (1) 測定用の幅の切替（define `OSM_SCENE_LOAD_WIDTH_MEASUREMENT` の guard の中と、`PlayerKindEndToEndTests.BuildSceneLoadWidth`）は、ロードの幅を owner が決めた時か 2027-02-28 の早い方に全部消す。(2) 幅の値は `SCENE_SYSTEM_PROGRAM.md` §9 の「owner に返す事」の 1 の材料である。(3) 退出の処理が例外を投げると、飛行の失敗の行が出ない（完了の行が無いので不成立になる）。(4) DebugStudio が固まると、次の run が port の検査で止まる。(5) 距離がちょうど 375 m のセルは、run により載る時と載らない時が在り、件数が 4〜12 揺れる。
- **S-9-7 の結果（2026-12-28）:** owner は Full ティアのセルを `IScenes` 経由で共通の Scene System に載せ、K2c で寿命判断を SceneKernel へ移す方針を採った。今回の参照負荷では既存の記録で判断し、S-9-3 は条件付き保留のままプログラムを閉じた。実測値と適用範囲は [Streaming 現状仕様 §6](../streaming/STREAMING_CURRENT_SPEC.md#6-テストと計測)、撤退判断は [Architecture §21 §11](../../unity/Assets/Docs/Architecture/21-scene-streaming.md#11-撤退ライン)。幅 1 は基準値として記録し、測定用の切替の撤去は上の (1) に従う。
  - 局所改善・空間索引・ロード済み identity の取得口はいずれも今回見送った。静穏な Tick の managed byte は欠測なので局所改善の採否は保留。再検討の契機は [Streaming 現状仕様 §6](../streaming/STREAMING_CURRENT_SPEC.md#6-テストと計測) に記録した。幅を上げるかは owner の判断待ちで、測定用の切替の撤去期限は [Scene System program §9](SCENE_SYSTEM_PROGRAM.md#9-スライス列) にも残した。
- **途中で止められる点:** S-9-4b が済めば、L1・L2 が DebugStudio で読め、観測を足す経路が決まっている。S-9-4a・4c・4d は 1 つずつ独立に価値が出る。着手前や不成立の問いは §3.1 の表に「読めない」のまま残す。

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

- S-9-4b の Editor Play 実経路では、同一 session の ScenePhase 6 行と SceneLoad Completed を DebugStudio の保存 file と CLI 出力で確認した（PR #234）。これは Player の検証ではない。既定の描画なし全 EditMode は VFX 25 件 inconclusive・非 0 終了であり、owner が Scene telemetry の判定に限って受容した。
- 参照フライトは、Harness による全自動の開始から終了までを Editor（6 本）と Player（18 本）で通した（PR #363）。1 台の PC と `spring-full` の範囲である。
- 体積の中心は 2 件だけ確かめた。
- Player の scripting backend、release の Player で frame ごとの確保を取れるかは未確認。
- S-9-4d の Installed Built Play では、Title の同一個体による追加取得で Scene owner の取得数が 0 から 1 に増え、App の取得数と registry entry 数は追加取得の前後で同じだった。unload 完了後の 2 標本で Title の取得数は 0、App の保持と attached Directory の登録 session は残った。保存行がない区間の保持数は未観測。欠測、明細の省略、観測された 0 の読み方は [Telemetry v3 の AssetRetention](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) を参照する。
- span の分解能と並行ロード時の memory の帰属は未測定。Off の観測専用処理は S-9-4c の対象経路で計数した。状態計時などの残存費用と実アプリ全体への一般化には制約がある。
- alert 購読者の例外を握るか通知の順序を変更するかは未決。既存 span は例外により記録が出ない事がある。
- 祖先や子として作られた Scene への保留 unload は、その identity の AddScene が保留を消費しない限り残り、以後の unload が AlreadyDeferred を返し続ける経路がある（静的読解）。
- S-9-4d のレビューが挙げた、共有アセットの Scene 取得を明示返却後に自動回収で二重に解放する経路（[Issue #330](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/330)）は、取得ごとに解放を一度に限る [PR #355](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/355) で対処済み。`AssetReleaseTests.SceneEndKeepsAppAndLaterScene` が明示返却と Scene 終了を通し、App の保持が残ることを確かめる。[発見元](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/328#pullrequestreview-6480621497)
- スライスの数と規模は、S-9a-1・2・2b の実績 1 件と読解からの概算である。
