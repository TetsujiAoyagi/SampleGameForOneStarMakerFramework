# S-9-4c: frame 時間の分布、診断記録の欠落、観測 Off の費用

## 0. メタデータ

- type: slice
- status: 停止（revision 1、AC4 と §3 の整合確認待ち）
- branch: `codex/s9-4c-frame-telemetry`
- implementation base commit: `439553f167abd12c37e3e57b8470d2aebcf2c0a8`
- implementation head commit: ba8c537d3f3dc79beec2c24c16b3032208c257eb
- A3 凍結記録: owner（root）の 2026-12-22 12:53 JST の指示で revision 1 を凍結。[外部再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/324#pullrequestreview-6452745289) の対象は `037ee7f251f95ce613ab19c16c73fb47788badb3`。必須 3 件解消、新たな阻害指摘なし。独立照合の試行と明確化は §5.1。
- risk: high（公開 wire の追加と、保存側で完全性を判断する契約）
- owner: root
- created: 2026-12-22
- expires: 2027-01-31 または harvest
- harvest to: [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md)、[CLI README](../../tools/DebugStudio/src/DebugStudio.Cli/README.md)、[S-9 program](STREAMING_S9_PROGRAM.md) §3.1・§9
- Phase A snapshot: ローカル固定済み（未昇格）。同一 PC の handoff-guides の task `s9-4c` に Phase A revision 1 の取得案内。合成ケースと期待値は判定 C・証拠の監査用の固定入力。
- Phase B result snapshot: 初回実装と外部実装レビュー対応は同一 PC の handoff-guides の task `s9-4c` にある。今回の差し戻し対応の取得案内は同 task の `phase-b-review2.md`。
- 判定 C evidence bundle / C' blind bundle: 未生成
- 引継ぎ票: Phase A で §3 と AC4 の実経路の計数を整合させて再凍結するか、既存基盤で実際の組立を計数できる方法を示してから再開する。起動指示の引き継ぐ commit を PR 状態ブロックと checkout HEAD に照合し、§0・§2・§3・§5・§6 と末尾の停止記録を読む。差し戻し後の取得案内は上記 Phase B result snapshot。再開後は T0/T1 の対象 SHA と対象集合を固定し、修正差分を再レビューする。

## 1. 目的と対象外

- 目的: OSM を使うゲームで、ロード前後の frame の伸びと記録の欠落を DebugStudio の保存記録から判断でき、観測を切った時に何の費用が残るか確かめられるようにする。
- 利用者: ゲーム開発者、OSM 開発者、保存記録を使って照合する検証担当。
- 現況: [採用済み program](STREAMING_S9_PROGRAM.md) §4・§9 の L4 と L5 後半。4b（#234）が既存の Scene phase・要求・設定を、4a（#319）が保存から CLI までの実例を提供。4a と 4c の順序依存はない。#262 の D-6 は owner 未採否の提言。
- A0 の事実: `FrameTimeSampler` は描画 timing の CPU/GPU と fallback を混ぜる既存表示用 sampler。 `ProfilerTelemetryEmitter` は Off でも Sample・GC/UI 読取の後に level を見る。Scene load/unload/transition には span が無い場合にも memory snapshot を取る入口がある。 `SceneTelemetry.OnPhaseEnded` は Off で stage と record を作る。既存の `producerSequence` は観測範囲を限定した連番ではない。4a の欠測規則はそのまま使う。
- 制約: UpdateSystem の既存 LateUpdate と Telemetry v3 の kind を再利用。Game → Framework、既存 asmdef、SceneState・要求・寿命の契約を維持。既存の rolling NDJSON、CLI、Elastic と互換。SampleGame は配線と検証の駆動に使う。
- 対象外: 汎用 capture、遠隔開始コマンド、専用 UI、保存の保証や欠落修復、全 Telemetry の配送保証、frame ごとの確保/GPU・CPU 帰属、SampleGame の性能判定、Player 実測。S-9-5 が横断、S-9-6 が Player、W-8 がゲーム予算を持つ。

| 利用者の操作 | 必要な入力 | 追加しない入力 |
|---|---|---|
| 普段の度数を見る | Telemetry の既存設定、既存の保存先、CLI の name と session | 予算閾値、Scene の手作業タグ |
| ロードの周辺を詳しく見る | 起動設定で独立したロード要求を持つ Scene の identity を 1 つ指定し、普段どおりロードする。保存行を session と capture の識別で切る | 手動の開始終了マーカー、毎 frame の probe、ゲーム専用記録器 |
| Off の残存費用を比べる | 同一構成の明示した Off / 有効 run とテスト側の対照 | 開発者が追加する製品計装 |

## 2. 進める最低条件と受け入れ

**問い:** L4 は、前後の player-loop 間隔の度数と診断区間の各値を読めるか。L5 は、Off で避けた仕事と残る仕事を示せるか。保存された診断の取得漏れを識別できるか。

**不変条件**

- I1 診断が Scene lifecycle、Update の順序、既存プロファイラ表示の独立した計測と有効中のレコードの意味を維持する。Off 中の Scene memory 通知は対象の観測専用処理と一緒に停止する。経路は LateUpdate の値を読んで、受け付けた記録を既存 sink に渡すだけ。失敗を Scene 要求に返さない。
- I2 時間の意味を混ぜない。値は Profiler LateUpdate の同一観測点間の Stopwatch 差。`UnityPlayerLoopFrameObservation.TryGetCurrentFrame()` が返す Unity frame（UpdateFrameContext.FrameIndex は使わない）が連続する時だけ、後側の frame に属する整数 µs（非負、端数切り捨て）として扱う。同じ frame での重複観測は二重計上しない。飛び・初回・無効な時計差は有効標本にしない。Scene との対応は同じ session の既存 frame 観測点で時間的な前後を示す。worker の frame null と span の観測点の限界を尊重し、個別の Scene に原因を割り当てない。
- I3 診断の完全性は開始・終端・capture 内の slot（予定範囲内の frame）・保存された標本の集合から立証する。取得側で埋まった slot と保存側に有る slot の数は別に保持する。接続前、回転で消えた行、書込み失敗、Level で除外された行の原因を推定しない。別 session や別 capture とつながない。
- I4 Off を早く判定し、対象経路の観測専用 sampler/collector の毎 frame 読取、phase stage/record の組立、対象 span の memory snapshot と payload の構築を避ける。開始済み span は既存 FinishSpan の context cleanup を維持する。Off の境界を観測した時に emitter 専用 UI recorder を止め、有効に戻った時の初回を新しい baseline とする。StreamingStats と画面の独立した計測は別の所有経路として費用の説明に含める。全プロセスの費用 0 は保証しない。

| AC | 成立条件 |
|---|---|
| AC1 度数 | 初回の Unity frame から 120 frame ごとの非重複窓を作り、欠測 slot 数・最初と最後の frame・有効数・最大の有効間隔と、整数 µs の排他的な 4 桶（<25000、[25000,41667)、[41667,58333)、58333 以上）を Summary と Verbose で保存して読める。最大値は有効数 0 なら省略する。各 slot は有効な間隔が一つあれば有効、無ければ欠測であり、閉じた窓では桶の合計＝有効数、有効数＋欠測数＝120。起動・Off 復帰の最初の窓は初回 slot が欠測になる。差 2〜119 の飛びでは未観測 slot に加えて着地 frame も欠測。無効な時計差の slot も欠測。前回観測との差が 120 以上の場合は進行中の窓と飛んだ区間を破棄し、即座に新しい窓を開始する。短い飛びが境界を越える場合も固定範囲ごとに集計する。通常の窓は最後の frame を観測した時か、最初に窓境界を越えた時に 1 度だけ閉じる。Off・app 境界を越えた未完の窓は捨てる。CLI に残る窓の間に空白があれば範囲を表示できるが、全セッションの欠落数は提供しない。桶の境界は 60 Hz 系の定常周期の間に置いた診断用の目安で、合否閾値ではない。既存 ProfilerSummary の名称・計算法は維持。有効復帰の初回で既存 sampler の累積・更新フラグと GC baseline をリセットし、停止期間を集計や GcSpike に混ぜない。 |
| AC2 capture の読み | Verbose と起動時の `telemetry:profiler:captureScene`（省略・空欄は無効、ordinal 完全一致の既存 identity）で、当該 Scene の最初の正常な `SceneLoad/Completed` span を契機に 1 区間。観測 frame が両端に有る同一 session の span だけを採用し、frame E の完了を基準に E−479 から E+120 までを 600 slot とする。frame が 0 未満になる範囲、ring 開始前と更新欠落は取得側欠測。窓の記録は E+120 到達後に凍結し、start・昇順の有効行・end を既存 sink へ 1 update 最大 8 行で送る。start / end に予定範囲と予定数、end に有効数と取得側欠測数、start に契機の producerSequence を添える。欠測 slot の値は作らない。初回の契機は一度だけ消費し、途中で Verbose を外れたことを LateUpdate で観測するか停止すると破棄し再開しない。起動設定が対象で、LateUpdate の間に他のコードが Level を変えて戻すような未観測の変更を完全に検出する契約は持たない。部分送出は終端なしとして残る。データ行は `FrameIntervalCapture` sample、両端は同名の event で区別し、start の spanId を全行が共有する traceId（capture ID）に使う。targetIdentity は設定した Scene identity。利用者は既存 name/session query の start の traceId を診断 query に渡す。標本の frame は payload に明示し、送出時の envelope frame を標本の frame に使わない。通常要約は `FrameIntervalSummary` sample。契機の対象・待機条件とログは下記を参照。 |
| AC3 完全性 | CLI は指定した session と capture の全入力行を照合。診断分岐は既存 reader の strict 入力を用い、末尾の半行を読み飛ばさない。同じ producer identity の競合・不正な JSON は既存 reader の入力エラーで終了し、集計値を返さない。端点が各 1 件、予定範囲・期待数の整合、範囲内の frame に一意な有効行、終端の取得側有効数＋欠測数＝600 を要求する。保存側の不足＝終端の有効数−保存された一意な有効行数。負値・別 producerSequence で同じ slot・壊れた値は invalid。同一 session・producerSequence の同じ値の行だけは既存 reader で重複入力として報告し、同一標本を再計上しない。端点欠けでは総数不明とする。完全には取得側欠測と保存側不足の両方 0 が必要。保存側不足は入力ファイル上で有効行が揃わない数を表す。level・接続・輸送・回転の原因、および双方が欠けた時の各 frame の原因は確定しない。名前/対象/stage での追加絞り込みは診断 query で拒む。 `producerSequence` は契機との exact join にだけ使う。slot の完全性とロード前後の比較可否を別々に報告する。 |
| AC4 Off | Scene の同じ normal/cancel/exception 経路と同一の profiler 更新列で、Off 中に上記観測専用処理が呼ばれないことを spy で確認。有効側の対照は実際に呼ぶ。Warm-up 後に同一操作列を無観測のテスト対照・Off・Verbose で交互に各 5 回。elapsed の各値と中央値（Stopwatch、合否の閾値なし）と別 run の呼出件数を記録。対照はテストの同じ入力と副作用で観測 adapter 呼出だけを省く経路。EditMode の局所費用と実機経路を区別し、全アプリ差を主張しない。常駐 state、level 読取、span cleanup 等は残存。既知割当の正例を持たない Editor Mono byte は欠測とする（#317）。Scene の phase 時間を刻む既存時計、状態配線、config より前の AppStartup snapshot、既存 listener は残存経路として明記する。 |
| AC5 実経路 | 描画有効の Editor Built Play の同一 producer session で frame 度数、診断の開始・各 slot・終端、既存 Scene の正常なロード記録を DebugStudio が保存し CLI で照合できる。設定した `Spring_Cell_0_3` の Completed span を session と契機の producerSequence で一意に選び、前・中・後の frame 間隔を示す。完全な 600 slot と比較に必要な前後の有効間隔を両方確認できなければ証拠不成立。 |

- **AC2 の開始条件。** 対象は自身の正常な `SceneLoad/Completed` span が出るロード要求。親の要求の中だけで再帰生成される Scene は自身の要求行が無い場合がある。起動時に有効な構成（Profiler 有効、対象指定、Verbose）だけ待機を開始する。Summary / Off 起動から後で Verbose にしても開始しない。待機・取得・送出のどの段階でも、LateUpdate で非 Verbose を観測したら sink を解除し、残りを破棄する。同じ app lifetime では再開しない。起動時は既存 logger へ待機対象、または無効の理由（未指定・Profiler 無効・起動 Level が非 Verbose）を一度出す。待機ログは対象が実在する証明ではない。記録が無い場合はこのログと対象の要求行で確認する。CLI README の対象条件と診断手順へ反映する。
- **AC3 のロード前後。** start 行の契機 producerSequence を同一 session の `SceneLoad/Completed` span に exact join する。targetIdentity、成功、開始 frame S と終了 frame E の存在と順序（S≤E）、capture の予定範囲との整合（capture の開始 E−479、終了 E+120）を照合する。照合するのは capture の両端と E の関係で、ロード開始 frame S は capture 範囲内である必要がない。診断の端点が欠ける、契機を結べない、または矛盾する場合は前後の区分を不明とし、ゼロを返さない。不正な列を invalid と判定した場合は集計値を確定しない。結べた場合は保存済み有効間隔のうち、末尾 frame F が F<S のロード前、S≤F≤E+1 のロードと境界が重なりうる範囲、F>E+1 のロード後を数える。前後が各 1 件以上なら比較できる。片側 0 はその側の標本なしと表示する。比較可否を判定できても記録の完全性は別の結果として返す。たとえば S=E−480 で 600 slot が揃えば記録は完全で、ロード前は 0 件と報告する。

- 分割検討: L4 と Off の変更理由は独立する。新しい frame 観測とその Off の費用・欠落を同一経路で判定し、Scene 側は既存の観測専用処理の早期判定だけに絞る。新規 sink の配送保証・共通監視は後続候補。Frame と phase の厳密な因果は対象外。Player は既定の S-9-6。
- 判定: I1–I4、AC1–AC5 の全てを満たせば GO。欠測を成功にせず、未成立を NO-GO として戻す。範囲外の原因に入って追跡を継続しない。
- A3 後の例外承認・決定記録・未決事項: なし。

## 3. 責務マップ

| 配置・変更理由 | 責務・依存・寿命・テスト境界 | 現行 → 増分の見込 |
|---|---|---|
| Debug/Profiler の新規 `FrameIntervalObservation.cs` | 数値・frame を受け取る internal 集計と capture の境界。Unity I/O 無し。emitter 所有で Play ごとに再生成。入力値だけで test。trigger sink は別 file `FrameCaptureTrigger.cs` に置き、AppTelemetry の登録と不変 cue の一度の受渡し・解除だけを持つ。Debug 層から Scene 型への参照を作らない。 | 集計新規 +150〜220、trigger 新規 +65〜100 |
| Debug/Profiler の `ProfilerTelemetryEmitter.cs`、`ProfilerTelemetryRecordFactory.cs` | 既存 UpdateSystem adapter で早期 level 判定と値の取得。Factory は新形の変換、純粋。sampler と UI/GC の既存意味を変えない。既存 2 引数 constructor を維持し、既存 AppConfig を渡す overload だけを加える。Debug 側で対象 key と起動 Level を読み、既存 logger で診断の待機/無効を知らせる。Game composition は config と既存依存を渡し、Profiler の登録自体を行わない構成の通知は既存登録分岐で行う。実 entry を検査する internal seam は時計/frame、sampler 呼出と GC 読取を置換可能にし、Debug の AssemblyInfo から既存 OneStarMaker.Tests だけに見せる。既存 `ProfilerUiCostCollector.cs` は recorder を最初の有効な Capture で開始し、Off 検知時の停止と Dispose を冪等にする。 | emitter 177 +45、factory 111 +45、collector 74 +25 |
| Runtime SceneSystem `Diagnostics/SceneTelemetry.cs`、`SceneDirector.Loading.cs`、`SceneDirector.Unloading.cs`、`SceneDirector.Instances.cs`、`Transitions/SceneTransitions.cs` | phase/要求の観測境界と範囲内の span のみ。Level/nullable span で telemetry-only 計算を guard。Scene の request・cancel・cleanup の所有者は現行通り。span 開始が null なら観測専用 before/after と通知を省く。開始済みで Off の終了は builder を通さず既存 FinishSpan の cleanup へ進む。独自の終端 helper や通知ガードを追加する時も要求の stage と UI の状態には触れない。`TakeRemoveTelemetryLevel` による `RemoveTelemetryLevel` の記録は Off 中も実行し、guard は監視値の構築・出力側（`WriteRemoveOutcome` の本体等）に置く。既存 TestableSceneDirector の fake backend を実入口から駆動。memory の呼出しだけを、SceneDirector の既存 per-instance test seam に倣う internal 差し替えで count する。実装の既定経路は RuntimeTelemetryMetadataFactory のまま。 | SceneTelemetry 57 +15、Loading 1766 +20、Unloading 774 +15、Instances 1440 +20、Transitions 425 +10。既存500行超は各 span / event の局所変更で責務を追加しない |
| SampleGame `DependOnAll/AppInitializer.cs` | App config を既存 Profiler 登録に配線。Off 起動では recorder を開始せず、従来どおり後から Level を読み直せる app lifetime の emitter を登録する。既存 Release 設定・明示無効を維持。 | 471 +15、配線のみ |
| Foundation Core `TelemetryEnums.cs`、Telemetry `TelemetryPayload.cs`、DebugSocket payload mapping、protocol payload yaml と生成物、Unity file sink | 既存 optional の値を再利用できる欄は用い、新しい意味の値は optional、kind は sample/event。旧行は欠測を保持。所有 state なし。Wire roundtrip / schema 検査。 | enum 165 +5、payload 401 +45、mapping 111 +20、schema 53 +15 と生成物、file sink 187 +20。50% 増の可能性のある生成物は生成の所有を維持 |
| DebugStudio export payload・mapper・NDJSON serializer・Elastic schema/mapper | 受信した frame 値を既存保存・export へ渡す。App `TelemetryStore.ClonePayload` も新欄を複製し、既存 clone test で検査。rolling NDJSON を完全性の正本とする。retained snapshot / Elastic は保持した行を同じ意味で扱い、600 slot 区間の完全保持を保証しない。transport と persistence の寿命は既存通り。 | export payload 93 +20、App mapper 209 +20、serializer 39 は既存モデルの serialization を維持、Elastic factory 56 +15、index 202 +20。既存の同型 mapping |
| DebugStudio CLI `Offline/TelemetryQueryCommand.cs`、`TelemetryQueryArguments.cs`、新規 `FrameCaptureReader.cs` | 既存 name/session の検索に診断全件の照合を加える。reader は一回の query に属する純粋な演算。既存 CLI 出力を変えず opt-in で報告。 | query 35 +15、arguments 41 +15、reader 新規 +120〜180。既存 parser と I/O を再利用し、半分以上増える場合も独立した集計は新 reader に隔離 |
| Tests/Profiler、Tests/Scene、DebugStudio の既存 CLI/export test、`tools/Harness/s94c-frame-telemetry.ps1` | 純粋集計・Off 専用入力対照、wire/保存と破損 fixture、実機 driver。実機 driver は既存 scenario で操作と原記録回収だけ。 | test 約 +250〜400、driver +120〜200 |

新規 file は既存責務境界に置く。500 行、3 責務、50% 増の警報は Phase B の実差分で再照合する。汎用集計、Scene への Profiler 依存、asmdef 辺と公開の汎用 capture API を追加しない。

## 4. 実装計画

1. 独立の固定入力で窓・診断の判定と wire の互換を作る。
2. 既存 profiler と Scene 内の観測入口に接続し、App config と Off 起動配線を加える。診断用 ring は起動時の待機条件を満たした時だけ作る。既存 sink registry 上の internal trigger sink は対象の完了 span を一度だけ受け渡し、Unity API を呼ばず値を公開する。安定した 1 個の cue を main thread に渡してから、LateUpdate が ring を固定・送出する。sink は送出と再入を持たず、Verbose 以外を LateUpdate で観測した時と Deactivate 時に解除し、解除後にも届きうる旧の registry snapshot からの callback は無効化する。
3. 新 shape を file・DebugStudio export と CLI に通す。ドキュメントは実装で確定した意味だけを Telemetry v3・CLI README へ反映する。
4. Harness 実機 driver は #319 の installed Built Play、所有 listener 照合、Title 操作、保存回収を再利用。新規な process 管理と保存器は作らない。

差し戻し: Off guard が Scene の寿命や request の制御分岐を変える、既存 asmdef 増設、既存 transport の再送・保証が必要、標準の操作で診断とロードが重ならない場合は Phase A に戻す。

## 5. テストとレビュー計画

| AC | 判定 C の固定 leaf 予定（同じ class が T1 の起点） | 独立な期待 |
|---|---|---|
| AC1 | `OneStarMaker.Tests.Profiler.FrameIntervalObservationTests.WindowCountsSlotsAndEdges` | 境界ちょうどと両側、初回・復帰、無効な時計差、重複、同一窓内と窓をまたぐ frame 飛びを入力。着地 slot も欠測とし、閉じた窓ごとに有効＋欠測＝120 と桶の合計＝有効数を assert。最終桶内で値が異なると最大値も変わり、有効数 0 の場合は最大値なし。 |
| AC2 | `OneStarMaker.Tests.Profiler.FrameIntervalObservationTests.CaptureRespectsLimitAndDoesNotResume` | 対象外・異なる session・worker frame null・Joined・重複の cue を除外し、E−479 と E+120、自前の値欠測、E+120 の未到来、1 tick 8 行を固定列で検査。Summary / Off 起動から Verbose にしても開始せず、Verbose から Summary または Off への切替は待機・取得・送出中のいずれでも解除し、再有効で再開しない。 |
| AC3 | `DebugStudio.Cli.Tests.FrameCaptureReaderTests.RejectsIncompleteOrMixedCapture`、`DebugStudio.App.Tests.FrameTelemetryExportTests.RoundTripPreservesMissingValues` | 順不同、同一 producer 行の二重入力、別 producer identity の同じ slot、末尾半行、両端の欠け、内部行欠け、取得側の値欠測、双方の欠測、別 session と正常を個別に照合。保存変換は null と 0 を見分ける。M2 用の混合列は有効な 600 行から 1 slot を抜いて別 slot を別 producerSequence で重複させ、行数が 600 でも invalid。この列を、同一 producer 行の二重入力とは別に CLI の入口で検査。別ケースで S=E−480 の完全な窓は前 0・後 119、契機行なし / frame null / target 不一致では前後不明。 |
| AC4 | `OneStarMaker.Tests.Profiler.ProfilerTelemetryEmitterOffTests.OffSkipsSources`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes` | Off で呼出しが 0、有効対照で正数。元の request outcome・元の例外を照合。開始済み span は Verbose 開始→非同期待機→Off 中に signal で完了する leaf 内ケースを作り、before だけ 1 回、after/payload/送出はゼロ、元の outcome と span context 解放を確認。有効へ戻した初回に古い Summary と GcSpike が出ないことも固定。Scene の別ケースは締切後・Ready 前に Off で Remove → Verbose 復帰 → Ready を signal で進め、保留水準が保持され、元の撤去結果と同一個体の Completed span が得られることを確認。 |
| AC5 | T3 `pwsh tools/Harness/s94c-frame-telemetry.ps1 -Commit <head> -RunId <id>` | #319 と同一の Spring fixture、Title → InGameSession/Cell。CLI と保存行から、範囲内の既存 Scene span と frame を独立に突き合わせる。 |

- Unity 限定: `pwsh tools/run-tests.ps1 -WithGraphics -Filter 'FrameIntervalObservationTests|ProfilerTelemetryEmitterOffTests|SceneTelemetryOffTests'`。起点から変更メンバーを参照する既存 test class を追加。判定 C では表の完全名を `|` で連結し、XML の leaf を照合する。CLI・App は `dotnet test` の FullyQualifiedName filter で上記 class、export schema の既存回帰を追加。namespace と `|` filter は既存 profiler・Scene テストと #319 の実績に合わせた。
- 反例 patch: (M1) 上側の閾値を下の桶へ入れる → AC1 の境界 assertion。 (M2) 受信した有効行数が終端の有効数と同じなら slot 検証を省いて complete → AC3 の「1 slot 欠け＋別 producerSequence の 1 行重複、行数は 600」の invalid assertion。 (M3) Off 判定を値取得の後へ移す → AC4 の spy。各 patch は該当する 1 leaf の限定 run を取り、復元を記録。
- 全回帰: 適用除外なし。最終 head、描画有効、空 filter、`pwsh tools/run-tests.ps1 -WithGraphics`。判定 C の限定 run と区別。
- 実機: Windows、Unity 6000.6.9f1、Direct3D11。実行担当は #319 の scenario から既存と同じ installed spring-planner-whitebox と debugSocket 有効を使う。launch config は Verbose、`SAMPLEGAME_TELEMETRY__PROFILER__CAPTURESCENE=Spring_Cell_0_3`、DebugStudio listener を先に所有確認。既存 player session の CLI ping と Title Stable、および同じ session の欠測 0 の連続した 120-slot 要約 4 窓（接続確認後 60 秒以内）を確認し、既存の Start 操作を送り、InGameSession と Spring_Cell_0_3 の Stable を照合。対象ロード完了後、少なくとも 120 frame の観測と最大 76 回の送出更新を許し、保存に診断 end が見えた時点（60 秒を上限。欠ければ取得不成立）で Editor を正常停止し、DebugStudio も flush と正常終了を確認した後、`telemetry --session <uuid> --name FrameIntervalSummary` と `telemetry --session <uuid> --frame-capture <id>` の出力・入力 NDJSON（どちらも回収した全ファイルを `--input <file>` の繰り返しで渡す）、構成/Unity/target/head・PID/exit・driver log を保存。E>S の span を使う。AC3 の前後区分の件数を原記録から独立に求め、CLI と一致し、前後が各 1 以上であることを確認する。境界 frame S、E、E+1 をその旨とともに記録する。Scene span 自体の欠落、capture 欠損、測定窓の不足をそれぞれ不成立にする。収集をプロセス停止の証拠にしない。
- 未知経路: Built Play、listener、Title 操作、NDJSON の保存は #319 で確認済み。診断窓と新しい frame 観測は未確認。初回確認は Phase C、実行担当が起動時の設定値、接続後の Title 操作、対象 span、診断終端、保存窓と frame の照合を順に確認。失敗理由が運用上の準備順なら既存経路で修正、設計に変更が要れば Phase A。
- 独立照合: 判定 C の offline 実行。資格情報・通信を遮断した環境で保存行のコピーを読む。開始/終端/予定範囲と実在する frame の集合、取得側欠測数と保存側不足数、時間の境界、Scene の同一 session と frame の前後関係を製品 reader を呼ばずに求める。正常列（両数 0）、有効行 1 欠け（保存側 1）、端点欠落（総数不明）、別 session 混入（対象外）、別 producer identity の同じ slot（invalid）、1 slot 欠落を別 producer identity の重複 1 行で埋めた同数列（M2、invalid）、完全だが S=E−480（前 0、後 119）、契機行なし（前後不明）、取得側のみ 1 欠測（保存側 0）、双方 1 欠測（それぞれ 1）を入力にした試行を凍結直前に行う。証拠・照合本体は Git 外の所定の Evidence に固定する。
- 高コスト証拠: AC5 の実機と raw はレビュー収束後の判定 C で原則 1 回。§5 の独立照合を用い、同一 PC では Artifact Storage stage/fetch を使う。C' には生データと対象・導出規則を所見と隔離して渡す。
- 人間の目視判断: なし。T0 は docs-audit、contract-audit、protocol generator の検査、DebugStudio の Release test。
- A0/A1 主担当: Codex（OpenAI GPT-6）。C' は計画・実装・判定に未関与の別 session を使う。候補は A2 が使っていない系列から選ぶ。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビューは新規の Anthropic Claude Opus 5.5 session。入力は §1 の目的・利用者の原文のみ。SHA-256 `c7ad8ec50a3b027394b42eb23c3c62c15cb9c23d4822885f43fa7c0426e7a9d2`。自動のロード境界、端点と欠落を識別できる保存記録を採用。ロード用の手動 marker、専用 UI、補間は対象外。全 frame の観測処理自己計時と通信/rotation の原因特定は、現在の問いの費用を増やし既存経路だけでは保証できないため不採用。
- 代替設計は A0 のみの別の Claude Opus 5.5 session。既存 SceneLoad 記録を使う起点、プロファイラ側の固定長履歴、窓の終了後に分けて送る提案を採用。常時 stream 全体の連番、GPU 遅延の機構、独立計測用ビルドは追加しない。欠落は診断の完了境界で閉じ、Off の対照は局所テストで取る。
- 初稿のアーキテクチャレビューは新規の Claude Opus 5.5 session。base `439553f167abd12c37e3e57b8470d2aebcf2c0a8`、配布 copy SHA-256 `9c31e0d9a512639f1feb45f32b05819f63bc48206f7ddec7bb542945fce18d59`。担当は head と copy の閲覧を確認、hash は起動側で計算したが担当側の環境制約で照合不能だったため補助所見とした。起動直後の記録欠け・frame 上限がロードより先に尽きる指摘を採用。実 adapter を起点にした Off テスト、再開時 baseline、player-loop frame、Debug 側の設定解釈、traceId、保持時の payload clone を採用。transport 設定の変更は既存容量と毎 update 8 行の送出上限でまず検証するため保留。
- 改訂案の独立アーキテクチャレビューは新規の Codex（OpenAI GPT-6、起草と別 session）。同じ base の clean checkout と固定 copy SHA-256 `c15e13073de2317675cfb2eec653e26f79c95693c496b09d8e987ebaad18f0b5` を担当側で照合。接続済みでも pre-roll が不足する反例、CLI strict 入力、in-flight span cleanup、Level 遷移の中断を採用。正確に同じ producer 行の二重入力は既存 reader の accounting に残し、実際に異なる発行での slot 重複とは区別する。
- A3 統合担当は Codex（OpenAI GPT-6）。同系列レビューには共通の盲点がありうる。起点変更は改訂案を別 session が確認済み。以降の修正は上記所見への具体化で、目的・利用者・責務境界を維持。外部計画レビューで成立経路と条件の読み方を確認する。
- 外部計画レビュー第1巡は [対象 head `93711821` のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/324#pullrequestreview-6452656225)。必須3件を採用した。AC1 は未観測・有効間隔なしを同じ欠測定義で数え、各窓の合計を 120 slot と照合する。AC3 は長いロードでの誤読を防ぐため、完全性と前後を比較できるかを別に出す。M2 は欠落と重複を同時に入れて件数だけが一致する反例で判定する。
- 推奨3件も採用。度数は 60 Hz 系の周期から境界をずらし、最後の桶内の違いを最大値で読めるようにした。診断の対象と開始・解除の規則を固定し、既存 logger で起動結果を確認できるようにした。Off 中の保留 Remove では要求水準の記録を残す。目的・利用者、Scene の所有者、wire と reader の責務配置は維持。変更は既存の観測・照合への定義追加と test 条件の具体化で、A2 の目的・構造レビューの再実施は不要と判断した。外部再レビューは現行 head を対象に、必須3件の解消と推奨3件の反映を確認した。追加修正を要する指摘はない。
- 凍結直前の照合の試行は、独立した新規 Codex session（明示モデル `gpt-6-luna`）で実施。固定 copy SHA-256 `2fbe981fbcd08991023f9ec63b5729a7d706cd25ed54f1bcb85f03712f0bf223` の該当規則と10ケースの条件だけを渡し、主担当の期待値を伏せた。通信・資格情報・製品設定に接続しない JS isolate で合成列を独立生成し、判定を実行。9 一致、1 不一致、未実施 0。長いロードの S=E−480 を capture 範囲外として拒む読みは不採用。AC3 に S と capture 両端の条件を明記し、期待の「記録は完全、前 0・後 119」を維持した。端点を欠く場合は比較も不明、invalid の参考計数は正式結果に含めないと明記し、両ケースの期待と本文を照合した。外部再レビューで確認済みの期待値と責務配置を変えない明確化のため A2 再レビュー不要。これは試行版の合成結果であり、Unity・凍結版実装・判定 C の証拠とは別。

## 6. Phase B 実装結果

- 初回実装は `97751ec9907c00fc6d66b6edc38202d0b2a5ec01`。120 slot の度数・最大値・欠測、最初の対象 SceneLoad 完了を起点にした 600 slot の診断を既存 LateUpdate と sink に接続した。DebugStudio の保存、retained payload、Elastic と CLI に optional 値を通し、取得側欠測・保存側不足とロード前後の比較可否を別に出す。
- Off の早期判定で、Profiler の観測元と Scene の観測用組立・メモリ取得を止める。開始済み span の FinishSpan と、保留 Remove が受理時に記録した水準を維持した。復帰の初回は新しい間隔と GC の基準を取り、既存 sampler の集計をリセットする。
- 実装時の判断。遷移層の IL 境界を守るため、遷移の span 終了ガードは遷移層に置いた。capture ID は既存採番の符号付き値をそのまま扱う。driver は #319 の installed Built Play・listener・Title 操作・保存回収を共有し、接続後の四窓と診断終端を待つ。受け入れ条件と asmdef の変更はなし。
- 責務マップとの照合。emitter の増分は Level 遷移・入出力の接続・テスト差し替え。集計、契機の受渡し、レコード変換はそれぞれの既定の配置に置いた。SceneDirector の大きな既存ファイルは対象の観測箇所だけを変更した。テストの増分は境界の固定入力、CLI の破損・欠落、実入口の Off・復帰・保留撤去の経路を個別に記述したもの。
- 初回実装の T0 は `contract-audit` 違反 0、`docs-audit` エラー 0・既存警告 6、protocol generator `--check` 56 ファイル一致。generator に既存の YamlDotNet NU1903 警告あり。DebugStudio の Release は CLI 121、App の対象 filter 18、Contracts 38、Export 132 が通過。Harness の #319 listener offline test 15 件、driver 構文と保存の待機処理の確認、固定 head での `-DryRun` が通過した。
- T1 は下記の起点に、変更した Profiler のレコード生成・wire/保存契約・Scene 要求/状態/遷移と既存 Streaming のテレメトリを行使する class を追加した。初回は 152 Passed、3 Failed。度数テストのタプル型、保留撤去の Ended と観測終端の待ち順、遷移層の内部型参照を修正した。初回引継ぎの実装 tree で 155 Passed、Failed / Skipped / Inconclusive 各 0、XML root Passed、コンパイルエラー 0、6000.6.9f1 / Direct3D11、Unity と runner は自然終了して exit 0。ワークステーション上で Unity は順番に起動した。
- EditMode の adapter 局所費用を記録した。各操作列 240 回、Stopwatch 10 MHz、無観測対照 / Off / Verbose の中央値を tick で読み、Profiler は 8 / 56 / 6138、Scene phase は 9 / 336 / 12798。別計測の UI 読取と Scene phase 行はそれぞれ 0 / 0 / 240。5 回ずつの値と実入口の spy assertion は XML に収録した。Mono の割当 byte は欠測。これらの値の適用先は EditMode の同一入力を使った局所対照。
- 未実施は正式な Built Play、判定 C の反例 patch と独立照合、C′、全回帰。Phase A の合成期待値は B の入力に含めていない。
- Phase B は Codex（OpenAI GPT-6）。追加の AI CLI / subagent 起動なし。

```powershell
pwsh tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter 'FrameIntervalObservationTests|ProfilerTelemetryEmitterOffTests|SceneTelemetryOffTests|ProfilerTelemetryRecordFactoryTests|ProfilerTelemetryPolicyTests|SceneDirectorTelemetryTests|SceneDirectorCancellationTests|SceneDirectorLoadOptionsTests|SceneLegacyCompatTests|SceneEventIdentityTests|SceneTransitionsTests|SceneTransitionsBoundaryTests|TelemetryEnvelopeRoundtripTests|TelemetryContractV3Tests|ProtocolGoldenCrossContractTests|SceneStreamingBackendTests|StreamingObservationTests|StreamingIntegrationTests' -OutputRoot <T1-record-root>
```

### 外部実装レビューへの対応

- [外部実装レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/324#pullrequestreview-6455754785) の対象は `0ae898350be14fb9a8d261a6d9c48f45d56dd67b`。阻害なし、軽い指摘 3 件、AC5 は実機の証拠待ち。3 件とも凍結条件の範囲で対応した。
- driver は CLI の出力を保存した後に `complete`・`comparable`・E>S を確認する。満たさない場合は状態を記録して失敗にする。判定 C の raw の独立照合は §5 の手順に従う。
- Scene 遷移は Verbose で開始して待機中に Off へ切り替える回帰テストを追加した。遷移結果と履歴、表示の後始末を保ち、span とメモリ警告が出ないことを有効側の正例と照合する。遷移用のメモリ取得差し替え API は追加せず、警告を経路の観測に使った。
- Unity の rolling JSON は GcSpike / UiCost の payload frame を wire と同じ値で残す。回帰テストには frame 0、診断 sample の payload frame、frame 欠測を含めた。
- 描画ありの限定 T1 は 57 Passed、Failed / Skipped / Inconclusive 各 0。Editor コンパイルエラー 0、Unity と runner は自然終了して exit 0。contract-audit、docs-audit、driver 判定 7 件、共有 listener 15 件が通過。従来の protocol 生成物・DebugStudio テストは対象コードに変更が無いため初回結果を参照する。

```powershell
pwsh tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter 'FrameIntervalObservationTests|ProfilerTelemetryEmitterOffTests|SceneTelemetryOffTests|SceneTransitionsTests|SceneTransitionsBoundaryTests|AppLoggerFactoryJsonTests|MessagePackZLoggerFormatterTests' -OutputRoot <T1-record-root>
```

### 動作確認

- 対象は §0 の implementation head。描画有効の Windows Unity 6000.6.9f1、installed Spring fixture、所有を確認した DebugStudio の listener を使う。
- Phase B の driver 確認は `-DryRun` まで。登録済みの検証用 checkout は implementation head にそろえた。
- 動作確認は未実施。次の担当が §5 と動作確認の規則に従って操作経路を確認し、原記録と差異をここへ残す。正式な AC5 の取得と判定 C の照合はレビュー収束後の担当へ引き渡す。

### 差し戻し対応

- F1 は採用。phase-b-review1 の固定 raw の package SHA を取得時に照合し、implementation.diff は base から開始 head までの Git diff と SHA-256 が一致した。今回の T0・T1 は修正後の作業 tree で再実行した。
- F2 は今回の再実行に反映。固定 run-slot と step の filter に AppLoggerFactoryJsonTests が含まれ、追加 leaf の通過を確認する。FrameTimeSampler の既存参照は起点の ProfilerTelemetryEmitterOffTests と FrameIntervalObservationTests にある。
- F3 は採用。phase と record の組立入口を個別に数え、Off の 0 と Verbose の各 1 を確認した。Write の Off ガードも直接検査する。
- F4 は採用。実 Director のロード終了時に span と同じ実行文脈で context 解放を確認する。手動 span の検査を置き換えた。
- F5 は不採用。UnloadSceneCore の finally にあった処理は観測処理のみで、joined 等の撤去処理は try 内に残る。F6 は不採用。変更前の ScenePhase の Write も Verbose 水準で、Summary では出力されない。F7 は不採用。共有 driver は sessionId の初期化後に Editor から session と graphics を取得してから pre-roll を待つ。
- 描画あり T1 は 57 Passed、失敗・skip・Inconclusive・compile error は 0。watcher と runner は exit 0、強制停止なし。T0 は contract 違反 0、docs 警告 6、生成物 56 一致、DebugStudio Release は CLI 121、App 265、Contracts 38、Export 132 通過。既存の YamlDotNet NU1903 警告あり。原記録と取得案内は §0 の案内を参照。

## 7. Phase C

- 状態: 未実施
- 全回帰ゲート: 未実施

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

未着手。

## 無人進行の停止記録

- 対象実装 head: ba8c537d3f3dc79beec2c24c16b3032208c257eb。発見 C の修正差分確認では新たな阻害なし。独立レビューは AC4 の実経路と組立 spy の接続、§3 の許容範囲、T0/T1 の SHA 対応と対象集合に懸念を報告した。
- Phase B 再確認では、既存 observer の入口と sink の計数では内部の組立回数を識別できず、追加 seam は §3 の memory 呼出しだけという限定を越えると判断した。現 head の spy も組立前への処理移動をすべて検出できない。実行文脈の span の正例も追加確認が必要。
- 凍結条件変更が必要なため停止。Phase A で許容する seam と AC4 の実経路検証を整合させ owner が凍結するか、既存基盤だけで組立を計数できる方法を示してから再開する。
- 軽い Built Play 動作確認では Direct3D11 と Title から Spring_Cell_0_3 の loaded=True を観測。正式 AC5、判定 C、C′ 証拠監査、全回帰は未実施。マージ・task end・削除は未実施。既存証拠と取得案内を保全する。

