# S-9-4c: frame 時間の分布、診断記録の欠落、観測 Off の費用

## 0. メタデータ

- type: slice
- status: revision 3 Phase C GO。Phase D の証拠保全と harvest 待ち。revision 2 の判定 C は NO-GO。
- branch: `codex/s9-4c-frame-telemetry`
- implementation base commit: `439553f167abd12c37e3e57b8470d2aebcf2c0a8`
- implementation head commit: 86be87717a3f021cc27fd29699d26bbaa43fe969
- A3 凍結記録: 2026-12-23 JST、owner の会話指示「じゃあ凍結しましょうか」で revision 2 を凍結。承認対象 f0a909a9c46c2c153aa820fc2c8803c98e69107e。外部計画レビュー第2巡と直前試行の結果は §5.1。revision 1 の凍結 commit 1891449e8d50140ac5b8376040a138dae2b07b4c と snapshot を保全する。
- risk: high（公開 wire の追加と、保存側で完全性を判断する契約）
- owner: root
- created: 2026-12-22
- expires: 2027-01-31 または harvest
- harvest to: [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md)、[CLI README](../../tools/DebugStudio/src/DebugStudio.Cli/README.md)、[S-9 program](STREAMING_S9_PROGRAM.md) §3.1・§9
- Phase A snapshot: revision 3 の取得案内は task s9-4c の phase-a-revision3.md。revision 1/2 の snapshot と原記録も保全する。
- Phase B result snapshot: revision 2 はローカル固定済み（未昇格）。取得案内は同一 PC の handoff-guides の task s9-4c にある phase-b-revision2.md。確認済みなのは stage の完了までで、取得側の別 session による fetch と閲覧は未確認（引渡し未完了）。revision 1 の取得案内 phase-b-review2.md、初回実装の案内と既存 raw も保全。いずれも過去の記録。
- 判定 C / C′ evidence bundle: phase-c-revision3.md の固定 packet。C′ の取得範囲は固定 packet のみ。
- 引継ぎ票: Phase D で証拠の取得・閲覧を確認し、恒久仕様を整理する。実装 head と引継ぎ commit を別々に照合する。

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

**revision 2 の変更範囲** 目的・利用者、I1–I4 の保証、AC1–3・AC5 と wire の意味は維持する。§3 の差し替え許容と §5 の AC4 の実経路・観測順を具体化する。§5 には対象 SHA と実行集合を結ぶ条件を追加する。理由と反例は各節に記す。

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
| AC4 Off | Scene の同じ normal/cancel/exception 経路と同一の profiler 更新列で、Off 中に上記観測専用処理が呼ばれないことを spy で確認。有効側の対照は実際に呼ぶ。Warm-up 後に同一操作列を無観測のテスト対照・Off・Verbose で交互に各 5 回。elapsed の各値と中央値（Stopwatch、合否の閾値なし）と別 run の呼出件数を記録。対照はテストの同じ入力と副作用で観測 adapter 呼出だけを省く経路。EditMode の局所費用と実機経路を区別し、全アプリ差を主張しない。常駐 state、level 読取、span cleanup 等は残存。既知割当の正例を持たない Editor Mono byte は欠測とする（#317）。Scene の状態計時、記録開始時刻を遅延取得できないため残る要求計時、状態配線、config より前の AppStartup snapshot、既存 listener は残存経路として明記する。 |
| AC5 実経路 | 描画有効の Editor Built Play の同一 producer session で frame 度数、診断の開始・各 slot・終端、既存 Scene の正常なロード記録を DebugStudio が保存し CLI で照合できる。設定した `Spring_Cell_0_3` の Completed span を session と契機の producerSequence で一意に選び、前・中・後の frame 間隔を示す。完全な 600 slot と比較に必要な前後の有効間隔を両方確認できなければ証拠不成立。 |

- **AC4 の観測境界。** Off の実 Director 経路で phase の時刻・stable 境界・payload・record の組立と span の観測専用 memory・metadata・payload の生成を数える。有効時は同じ入口で実際の組立と送出が発生することを確認する。Summary と Verbose の既存の出力水準を維持する。Scene の状態計時や要求の制御、既存の cleanup は観測専用処理として数えない。Off は開始前と開始済みの双方を扱う。

- **AC2 の開始条件。** 対象は自身の正常な `SceneLoad/Completed` span が出るロード要求。親の要求の中だけで再帰生成される Scene は自身の要求行が無い場合がある。起動時に有効な構成（Profiler 有効、対象指定、Verbose）だけ待機を開始する。Summary / Off 起動から後で Verbose にしても開始しない。待機・取得・送出のどの段階でも、LateUpdate で非 Verbose を観測したら sink を解除し、残りを破棄する。同じ app lifetime では再開しない。起動時は既存 logger へ待機対象、または無効の理由（未指定・Profiler 無効・起動 Level が非 Verbose）を一度出す。待機ログは対象が実在する証明ではない。記録が無い場合はこのログと対象の要求行で確認する。CLI README の対象条件と診断手順へ反映する。
- **AC3 のロード前後。** start 行の契機 producerSequence を同一 session の `SceneLoad/Completed` span に exact join する。targetIdentity、成功、開始 frame S と終了 frame E の存在と順序（S≤E）、capture の予定範囲との整合（capture の開始 E−479、終了 E+120）を照合する。照合するのは capture の両端と E の関係で、ロード開始 frame S は capture 範囲内である必要がない。診断の端点が欠ける、契機を結べない、または矛盾する場合は前後の区分を不明とし、ゼロを返さない。不正な列を invalid と判定した場合は集計値を確定しない。結べた場合は保存済み有効間隔のうち、末尾 frame F が F<S のロード前、S≤F≤E+1 のロードと境界が重なりうる範囲、F>E+1 のロード後を数える。前後が各 1 件以上なら比較できる。片側 0 はその側の標本なしと表示する。比較可否を判定できても記録の完全性は別の結果として返す。たとえば S=E−480 で 600 slot が揃えば記録は完全で、ロード前は 0 件と報告する。

- 分割検討: L4 と Off の変更理由は独立する。新しい frame 観測とその Off の費用・欠落を同一経路で判定し、Scene 側は既存の観測専用処理の早期判定だけに絞る。新規 sink の配送保証・共通監視は後続候補。Frame と phase の厳密な因果は対象外。Player は既定の S-9-6。
- 判定: I1–I4、AC1–AC5 の全てを満たせば GO。欠測を成功にせず、未成立を NO-GO として戻す。範囲外の原因に入って追跡を継続しない。
- A3 後の例外承認・決定記録: revision 3 の AC5 と T2 の変更を末尾に記録する。

## 3. 責務マップ

| 配置・変更理由 | 責務・依存・寿命・テスト境界 | 現行 → 増分の見込 |
|---|---|---|
| Debug/Profiler の新規 `FrameIntervalObservation.cs` | 数値・frame を受け取る internal 集計と capture の境界。Unity I/O 無し。emitter 所有で Play ごとに再生成。入力値だけで test。trigger sink は別 file `FrameCaptureTrigger.cs` に置き、AppTelemetry の登録と不変 cue の一度の受渡し・解除だけを持つ。Debug 層から Scene 型への参照を作らない。 | 集計新規 +150〜220、trigger 新規 +65〜100 |
| Debug/Profiler の `ProfilerTelemetryEmitter.cs`、`ProfilerTelemetryRecordFactory.cs` | 既存 UpdateSystem adapter で早期 level 判定と値の取得。Factory は新形の変換、純粋。sampler と UI/GC の既存意味を変えない。既存 2 引数 constructor を維持し、既存 AppConfig を渡す overload だけを加える。Debug 側で対象 key と起動 Level を読み、既存 logger で診断の待機/無効を知らせる。Game composition は config と既存依存を渡し、Profiler の登録自体を行わない構成の通知は既存登録分岐で行う。実 entry を検査する internal seam は時計/frame、sampler 呼出と GC 読取を置換可能にし、Debug の AssemblyInfo から既存 OneStarMaker.Tests だけに見せる。新規 Debug AssemblyInfo.cs に OneStarMaker.Tests の IVT を追加する。既存 ProfilerUiCostCollector.cs は recorder を最初の有効な Capture で開始し、Off 検知時の internal Stop と Dispose を冪等にする。emitter は具象 collector の internal Stop を使い、公開 IProfilerUiCostSource のメンバーは増やさない。 | emitter 177 +45、factory 111 +45、collector 74 +25 |
| Runtime SceneSystem `Diagnostics/SceneTelemetry.cs`、`SceneDirector.Loading.cs`、`SceneDirector.Unloading.cs`、`SceneDirector.Instances.cs`、`Transitions/SceneTransitions.cs` | phase/要求の観測境界と対象 span。Level/nullable span で telemetry-only 計算を guard。Scene の request・cancel・cleanup の所有者は現行通り。開始が null なら観測専用 before/after と通知を省き、開始済みで Off の終了は既存 FinishSpan の cleanup を通す。遷移の終端 helper は要求の stage と UI の状態を変更しない。保留 Remove の水準は Off 中も TakeRemoveTelemetryLevel で記録し、guard は監視値の構築・出力に置く。既存 TestableSceneDirector の fake backend を実入口から駆動する。下記の internal のみを許容。 | SceneTelemetry 57 +15〜35、Loading 1766 +20〜35、Unloading 774 +15、Instances 1440 +20〜35、Transitions 425 +10。既存大規模ファイルは観測箇所の局所変更とし、独立責務を増やさない |
| SampleGame `DependOnAll/AppInitializer.cs` | App config を既存 Profiler 登録に配線。Off 起動では recorder を開始せず、従来どおり後から Level を読み直せる app lifetime の emitter を登録する。既存 Release 設定・明示無効を維持。 | 471 +15、配線のみ |
| Foundation Core `TelemetryEnums.cs`、Telemetry `TelemetryPayload.cs`、DebugSocket payload mapping、protocol payload yaml と生成物、Unity file sink | 既存 optional の値を再利用できる欄は用い、新しい意味の値は optional、kind は sample/event。旧行は欠測を保持。所有 state なし。Wire roundtrip / schema 検査。 | enum 165 +5、payload 401 +45、mapping 111 +20、schema 53 +15 と生成物、file sink 187 +20。50% 増の可能性のある生成物は生成の所有を維持 |
| DebugStudio export payload・mapper・NDJSON serializer・Elastic schema/mapper | 受信した frame 値を既存保存・export へ渡す。App `TelemetryStore.ClonePayload` も新欄を複製し、既存 clone test で検査。rolling NDJSON を完全性の正本とする。retained snapshot / Elastic は保持した行を同じ意味で扱い、600 slot 区間の完全保持を保証しない。transport と persistence の寿命は既存通り。 | export payload 93 +20、App mapper 209 +20、serializer 39 は既存モデルの serialization を維持、Elastic factory 56 +15、index 202 +20。既存の同型 mapping |
| DebugStudio CLI `Offline/TelemetryQueryCommand.cs`、`TelemetryQueryArguments.cs`、新規 `FrameCaptureReader.cs` | 既存 name/session の検索に診断全件の照合を加える。reader は一回の query に属する純粋な演算。既存 CLI 出力を変えず opt-in で報告。 | query 35 +15、arguments 41 +15、reader 新規 +120〜180。既存 parser と I/O を再利用し、半分以上増える場合も独立した集計は新 reader に隔離 |
| Tests/Scene/SceneTelemetryAssemblyBoundaryTests.cs、SceneTelemetryAssemblyScanner.cs、既存 SceneTransitionsBoundaryTests.cs の SceneContractScanner | テスト所有の IL member token 解決を小さく共用し、列挙した観測 primitive の署名・位置・回数を検査する。Tests asmdef 内、実行ごとの読み取り専用。production の依存と公開 API は変えない。既存 decoder の token 解決を共有し、CFG 解析は追加しない。 | scanner 新規 +100〜180、境界 test +30〜60、既存 decoder +10〜25 |
| Tests/Profiler、Tests/Scene、DebugStudio の既存 CLI/export test、`tools/Harness/s94c-frame-telemetry.ps1` | 純粋集計・Off 専用入力対照、wire/保存と破損 fixture、実機 driver。実機 driver は既存 scenario で操作と原記録回収だけ。 | test 約 +250〜400、driver +120〜200 |

新規 file は既存責務境界に置く。500 行、3 責務、50% 増の警報は Phase B の実差分で再照合する。汎用集計、Scene への Profiler 依存、asmdef 辺と公開の汎用 capture API を追加しない。

### Scene の組立と span の境界

revision 1 §3 は Director の internal 差し替えを memory 呼出しに限定した。base 439553f では Director も遷移も RuntimeTelemetryMetadataFactory.CaptureMemorySnapshot を直接呼ぶ。Director の CaptureTelemetryMemory は revision 1 の Phase B（ba8c537）で導入済みで、revision 2 はその許容を継ぐ。base から新たに実装する際は internal の追加になる。所有者・寿命は Director インスタンス、既定値は CaptureMemorySnapshot、既存 Runtime IVT の OneStarMaker.Tests に限定する。実組立と終了時の文脈のため、以下の境界を追加で許容する。既存基盤の評価。SceneLifecycleManager.PhaseObserver のラッパーは OnPhaseEnded の入口を数えられるが、Off でも呼ばれ、Director が生成する SceneTelemetry 内の時計・stableAt・payload・record の実行を区別できない。sink は WriteRecord 後の送出だけを数える。例えば Write の出力 guard を残したまま payload を先に作っても sink は 0 になる。guard 直後の通知も、実処理だけをその通知と guard の前へ移す変更を検出できない。revision 1 Phase B の memory delegate は取得の実行を数えられるが、phase/record や FinishSpan 後の文脈を観測できない。静的検査だけでは実行時回数を証明できない。

許容する最小の internal 差し替えは SceneDirector の既存 per-instance seam と同じ寿命に限定する。Director が実際に作る各 SceneTelemetry に、その Director の既定の組立処理を使う観測境界を渡す。phase の時計・文字列・stable 境界・payload の生成を実行する builder と、record の生成・ID 採番・既定 payload の生成を実行する builder を、それぞれ raw な入力から呼ぶ。テストは既定処理へ委譲する wrapper で実行回数と結果を数える。引数評価で組立を先行させない。別 new した observer の結果を Director の証拠にしない。production の既定は既存の計算・出力で、テスト専用の通知を guard の目印として置かない。

各 builder 呼出しは該当する Level/有効性 guard の内側に限定し、観測専用の時計読取、ToString、payload、record、採番、memory 分類を外側や呼出し引数に置かない。既定 builder 内の実処理と列挙 primitive の迂回を構造テストで確認する。SceneTelemetry.OnPhaseEnded/Write、Director の load/unload/Remove の開始・終端・早期 return、遷移の開始・FinishSpan では観測専用処理を既定 builder に閉じ込める。構造検査の合格範囲は次の小節を正とし、guard と builder の順序・非到達は実 builder の動的 spy と M3 で確認する。既存の状態計時・要求水準の保存は維持する。

開始済み span は Director の StartSpan が返した対象の同一 ID を使う。Director の memory seam は span 開始直後の同じ文脈で current ID を記録する。base では AlreadyActive の memory が StartSpan より先。ba8c537 では StartSpan を先にし、CanBuildSpan が偽なら memory を読まない。revision 2 でもこの順序を維持する。AlreadyActive は開始済み root の解放正例に含めず、Off/Verbose の memory 呼出しと結果を §5 で照合する。signal で待機に入った後に Off にしてから再開し、終端委譲が受け取る対象 ID と開始時の current ID の一致を照合する。終了の観測には対象 Director の internal な終端委譲だけを許す。既定は既存 FinishSpan を一度呼ぶ。テスト wrapper は実際の FinishSpan の直前・直後を同じ同期呼出し文脈で観測し、対象 ID、直前の current、直後の current を記録する。別 Task から読んだ AsyncLocal の値を解放の証拠にしない。root は既存実装で current を置換し FinishSpan は一致した current を null にする。終端直前が対象と一致した時だけ直後 null を要求し、異なる時は直前の current が維持されることを要求する。正常な解放の正例は Verbose 開始直後と Off 後の終端直前がともに同じ対象 ID の場合に限る。明示 parent の child は ambient を置換しない。別の current を誤って消さないことも対照で確認する。既存の parent/current の意味を変更せず、root に暗黙の parent 復元を要求しない。

seam は Director とその生成 observer の生存期間だけに閉じ、static な差し替え・共有 counter・公開 API を増やさない。通常時は既定実装への呼出しと必要な guard のみ。追加の wrapper、記録リスト、closure はテスト側でのみ作る。delegate の保持・呼出し費用は残存費用として局所測定に含める。Off のために毎回 factory や引数を構築しない。遷移の FinishSpan は base では private static で、Director の内部型を参照できない。SceneTransitions の private 終端を instance にし、SceneTransitions が所有する per-instance internal の memory 取得・実 payload/metadata builder・FinishSpan 委譲を許容する。既定は既存処理に委譲し、共有 static の差し替えは設けない。開始・終了の実入口に接続し、既定は既存の静的処理へ委譲する。遷移の Off/有効で取得と実組立を数え、構造検査で先行評価を検出する。SceneTransitionsBoundaryTests の internal 参照禁止を維持し、Director の内部型や共有 static counter は渡さない。遷移の span も同一実行文脈で ID を照合し、別文脈の null を解放証拠にしない。

### 構造検査の有限な境界

対象は SceneDirector の全 partial に対応する型、SceneTelemetry、SceneTransitions と各入れ子型。生成 MoveNext、local helper、closure を含む全 method の IL member token を走査する。検査対象を列挙した観測 primitive の定義済み完全署名の出現箇所に限る。primitive を含まない method の形・呼出しグラフ・非観測操作は固定せず、許可表に載せない。既存 SceneContractScanner の token 解決を Tests 内で共用し、解決不能な対象 token は不成立とする。

primitive は TelemetryRecord と Metadata の構築、TelemetryPayload.ForStableBoundary、ForLifecycle、WithInstanceSequence、AppTelemetry.GenerateId、NotifyBottleneck、Thresholds getter、ObservationMicroseconds、Stopwatch.GetTimestamp/StartNew/Elapsed、DateTime.UtcNow、TimeSpan.TotalMilliseconds、CaptureMemorySnapshot、ClassifyMemoryDelta、CreateTimingMemoryTelemetry、GetManagedDeltaMb、GetNativeDeltaMb、ZString.Format、Scene の stage ToString とする。許可表の単位は (宣言 method、primitive の署名、IL 上の出現回数)。生成 MoveNext と local/closure は実際の宣言 method を別行にし、親 method に合算しない。Phase B は builder ごとの実装位置と署名・回数をコードと照合して固定し、検査時に自動学習しない。列挙対象型の新規 helper も走査し、許可表に無い出現と回数の過不足は失敗とする。

許可位置は実 builder、既存の状態計時・要求開始、および以下の初期化・換算に限る。SceneDirector の DirectorObservationId 初期化は constructor に GenerateId 1 回。SceneDirector と SceneTransitions の constructor の CaptureMemorySnapshot は既定 delegate の method-group 参照を各 1 回許す。これは IL member token の参照であり実行回数には数えない。SceneTelemetry.ObservationMicroseconds は換算 helper として Stopwatch.GetTimestamp を 1 回許す。許可表では直接呼出しと method-group 参照を opcode と署名で区別する。要求計時の開始値は後から取得できないため、Joined の AddSceneRequest と UnloadSceneCore の開始時だけ UtcNow と StartNew を各 1 箇所許す。非同期 method は生成 MoveNext に対応させる。終了値の UtcNow、Elapsed、TotalMilliseconds は guard 後の builder に各 1 箇所置く。Joined の AddSceneRequest.MoveNext と UnloadSceneCore.MoveNext は UtcNow=1、StartNew=1、Elapsed=0、TotalMilliseconds=0 とする。終了値を builder へ移した後の各 method で照合する。M3b で Joined の終了 UtcNow を MoveNext の guard 前へ戻すと 2 となり失敗する。WriteRemoveOutcome の now は実 builder の guard 後 1 箇所で取得し、同じ値を両端へ渡す。状態計時は宣言元・member・用途と回数を個別に固定し、観測用計時に流用しない。record builder の GenerateId は現行 record と同じ 2 箇所、Metadata と TelemetryRecord の構築は各 1 箇所とし、既定 payload の構築と WithInstanceSequence は該当分岐の各 1 箇所を数える。その他の primitive も用途ごとに必要な出現だけを明記する。

enum の stage ToString は Unity 実 IL を Phase B で先に観測する。constrained. の enum 型 token と直後の callvirt System.Object.ToString() を組で照合する。box 等が出た場合は実際の型 token と呼出しの組を確認して署名・回数を明記する。解決不能または未認識の形を成功にせず、必要なら Phase A に戻す。単なる Object.ToString 全体を許可しない。

builder には identity の string、enum、long、bool、TelemetrySpan?、Stopwatch の参照、snapshot の raw 値を渡す。Identity / Sequence getter、acted?.Sequence ?? 0、from?.Identity ?? "(none)"、Unload の joined と成功値による enum 選択など、観測 primitive を含まない getter・null/enum 選択は引数内に許す。引数ロード形や非観測 method は固定しない。未使用の観測値を先に作る場合も対象型内の primitive の位置・回数で検出する。method 単位の許可より回数照合は強く、Joined の開始 UtcNow 1 箇所に終了 UtcNow を足すと失敗する。一方、同じ method の許可された 1 箇所を guard の前へ移すだけなら回数は変わらない。delegate 呼出し自体も primitive の token には現れない。実 builder と memory の delegate 呼出しの順序・非到達は動的 spy が検査する。要求開始 UtcNow / StartNew は差し替え口が無く spy の順序・回数検査の対象外で、AC4 の残存費用とする。静的検査では指定位置と回数だけを確認する。

Foundation の AppTelemetry.FinishSpan は固定対象 method の context cleanup と record 生成判定の順序だけを局所照合する。
Scene 側の memory/metadata/payload builder と遷移の同等処理は実処理を委譲する。Foundation FinishSpan は context の解放が record の生成判定に先行する。対象 span の終端委譲内で前後の current と ID を採取し、Off 時に Scene 側 builder と FinishSpan 内の record 生成へ到達しないことを確認する。Foundation の既存の早期終了はこの局所照合と span の正例・sink 対照で結び、直接の送出 0 だけを record 未生成の証拠にしない。構造テスト自体の検出能力は §5 の M3 で確認する。

## 4. 実装計画

1. 独立の固定入力で窓・診断の判定と wire の互換を作る。
2. 既存 profiler と Scene 内の観測入口に接続し、App config と Off 起動配線を加える。診断用 ring は起動時の待機条件を満たした時だけ作る。既存 sink registry 上の internal trigger sink は対象の完了 span を一度だけ受け渡し、Unity API を呼ばず値を公開する。安定した 1 個の cue を main thread に渡してから、LateUpdate が ring を固定・送出する。sink は送出と再入を持たず、Verbose 以外を LateUpdate で観測した時と Deactivate 時に解除し、解除後にも届きうる旧の registry snapshot からの callback は無効化する。
3. 新 shape を file・DebugStudio export と CLI に通す。ドキュメントは実装で確定した意味だけを Telemetry v3・CLI README へ反映する。
4. Harness 実機 driver は #319 の installed Built Play、所有 listener 照合、Title 操作、保存回収を再利用。新規な process 管理と保存器は作らない。

ba8c537 の phaseAssembly/recordAssembly と LoadSpanClosedWhileOff は実処理の通知を計数する seam のため、実 builder と同一文脈の終端委譲に置き換えて削除する。別 observer の CheckPhaseAssembly も実 Director の証拠にならないため削除し、実入口の spy に置き換える。CaptureTelemetryMemory は継承する。

Scene の寿命・要求制御・公開 API・asmdef・依存方向を維持する。Load/Unload、個体 Remove、遷移、合流/既存稼働の早期経路を確認し、静的な遷移境界を越えて internal 型を参照しない。保留 Remove は受理時の水準を保持し、Off 中の受理から有効復帰後の Ready/撤去まで元の結果を確認する。既存の例外伝播は入口ごとに維持する。legacy Show/Hide と FinishLoadSpan の例外を一律に握り潰さない。観測 wrapper は値の採取と計数に留める。

差し戻し: Off guard が Scene の寿命や request の制御分岐を変える、既存 asmdef 増設、既存 transport の再送・保証が必要、標準の操作で診断とロードが重ならない場合は Phase A に戻す。

## 5. テストとレビュー計画

| AC | 判定 C の固定 leaf 予定（同じ class が T1 の起点） | 独立な期待 |
|---|---|---|
| AC1 | `OneStarMaker.Tests.Profiler.FrameIntervalObservationTests.WindowCountsSlotsAndEdges` | 境界ちょうどと両側、初回・復帰、無効な時計差、重複、同一窓内と窓をまたぐ frame 飛びを入力。着地 slot も欠測とし、閉じた窓ごとに有効＋欠測＝120 と桶の合計＝有効数を assert。最終桶内で値が異なると最大値も変わり、有効数 0 の場合は最大値なし。 |
| AC2 | `OneStarMaker.Tests.Profiler.FrameIntervalObservationTests.CaptureRespectsLimitAndDoesNotResume` | 対象外・異なる session・worker frame null・Joined・重複の cue を除外し、E−479 と E+120、自前の値欠測、E+120 の未到来、1 tick 8 行を固定列で検査。Summary / Off 起動から Verbose にしても開始せず、Verbose から Summary または Off への切替は待機・取得・送出中のいずれでも解除し、再有効で再開しない。 |
| AC3 | `DebugStudio.Cli.Tests.FrameCaptureReaderTests.RejectsIncompleteOrMixedCapture`、`DebugStudio.App.Tests.FrameTelemetryExportTests.RoundTripPreservesMissingValues` | 順不同、同一 producer 行の二重入力、別 producer identity の同じ slot、末尾半行、両端の欠け、内部行欠け、取得側の値欠測、双方の欠測、別 session と正常を個別に照合。保存変換は null と 0 を見分ける。M2 用の混合列は有効な 600 行から 1 slot を抜いて別 slot を別 producerSequence で重複させ、行数が 600 でも invalid。この列を、同一 producer 行の二重入力とは別に CLI の入口で検査。別ケースで S=E−480 の完全な窓は前 0・後 119、契機行なし / frame null / target 不一致では前後不明。 |
| AC4 | `OneStarMaker.Tests.Profiler.ProfilerTelemetryEmitterOffTests.OffSkipsSources`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes`、`OneStarMaker.Tests.SceneSystem.SceneTransitionsTests.TransitionSkipsAssemblyAndClosesSpan`、`OneStarMaker.Tests.SceneSystem.SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders` | Off で呼出しが 0、有効対照で正数。元の request outcome・元の例外を照合。開始済み span は Verbose 開始→非同期待機→Off 中に signal で完了する leaf 内ケースを作り、before だけ 1 回、after/payload/送出はゼロ、元の outcome と span context 解放を確認。有効へ戻した初回に古い Summary と GcSpike が出ないことも固定。即時 Remove は §5 の nullable span 終端委譲の戻りを signal として Off / Verbose 双方の採取を終端処理後に行う。Scene の別ケースは締切後・Ready 前に Off で Remove → Verbose 復帰 → Ready を signal で進め、保留水準が保持され、元の撤去結果と同一個体の Completed span が得られることを確認。 |
| AC5 | T3 `pwsh tools/Harness/s94c-frame-telemetry.ps1 -Commit <head> -RunId <id>` | #319 と同一の Spring fixture、Title → InGameSession/Cell。CLI と保存行から、範囲内の既存 Scene span と frame を独立に突き合わせる。 |

- AC4 の追加検査 `OneStarMaker.Tests.SceneSystem.SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders` を判定必須とする。実 Director が作る observer を通る normal/cancel/exception の各経路で、phase/record の実 builder、memory、metadata/payload、送出を分けて数える。Off は観測専用処理 0、有効側は各経路で成立する処理を正例として確認する。phase の成功遷移と例外/取消時に実際に生じる phase を区別し、到達しない処理を 0 と推定しない。元の状態・結果・例外の同一性を確認する。
- 開始済み span は signal で停止し、Off 前の対象 ID と current の一致、再開後の同じ ID の FinishSpan 直前/直後、before 1 回・after/payload/送出 0、元の結果を順に確認する。正常・取消・例外の各終端を実経路で扱い、signal と Level/sink は finally で復元する。テストの待機解放と例外の回収を必ず行う。有効側の同じ入口で記録と memory の正例を確認する。normal・cancel・exception の各 leaf で開始時と終端直前が対象 root、直後 null の正例を最低 1 回要求し、0 件は未取得として不成立にする。遷移は director.Transitions の実経路を使い Show の待機中に Off を観測して AddTo 前に再開する。入れ子の root が始まらない条件で同じ ID の正例を最低 1 回要求する。開始済み cleanup の観測を送出の有無で代用しない。終端 wrapper 内の観測は例外を投げず記録し、要求完了後に assertion を行う。SceneLifecycleManager が観測例外を捕捉するため、spy 内の assertion だけを合否に使わない。
- 動的 leaf は §5 表の OneStarMaker.Tests.SceneSystem.SceneTelemetryOffTests.OffSkipsObservationAcrossOutcomes。SceneTransitionsTests の追加 leaf TransitionSkipsAssemblyAndClosesSpan で遷移の Off/有効・待機中 Off を別に確認する。RunGenerationCore の finally を通る本体例外を解放の正例に使う。AlreadyActive と legacy Hide 例外を解放正例に含めない。取消の返り方は legacy Add と SceneRequest の契約ごとに照合し、例外を一律に要求しない。既存の元の例外と結果を維持する。wrapper 内では assertion を投げず、完了後に採取値を検査する。
- 静的 leaf は OneStarMaker.Tests.SceneSystem.SceneTelemetryAssemblyBoundaryTests.AssemblyIsInsideGuardedBuilders。生成 MoveNext と新規 helper を含む primitive の位置・出現回数を §3 の規則で検査する。SceneTransitionsBoundaryTests の既存の名前空間制約も維持する。
- M3 は guard の外へ実際の時計または payload の組立を移す反例も含む。構造検査は §3 の primitive の位置と回数を検査し、動的検査は実 builder/取得の呼出し順と非到達を検査する。列挙対象型の内側で guard 後の通知を残して実処理だけを先行させた反例を、対応する限定 leaf で失敗させる。列挙外の API や対象型外の処理の一般的な検出は保証しない。出力側の別 guard だけを外す反例は送出制御の検査であり、組立の先行を検出した証拠にはしない。
- Phase B は変更箇所と影響 class の T1、T0 と動作確認まで。判定 C はレビュー収束後に表の leaf と M1〜M3 を限定実行し、AC5 は描画有効の T3 を別取得する。T2 は revision 3 で適用除外。代替検証は §7 に記録する。軽い Built Play の Direct3D11 / Title → Spring_Cell_0_3 loaded=True / 正常終了の確認は経路の疎通に限る。正式 AC5 の保存・照合には昇格しない。
- T1 起点には SceneDirectorTelemetryTests、SceneDirectorCancellationTests、SceneDirectorLoadOptionsTests、SceneDirectorFailedLoadCleanupTests、SceneTransitionsTests、SceneTransitionsBoundaryTests、SceneDirectorAddSceneTests、SceneDirectorUnloadSceneTests、SceneDirectorTransitionTests、SceneDirectorConcurrentAddSceneTests、SceneLegacyCompatTests、SceneEventIdentityTests、StreamingObservationTests、StreamingIntegrationTests、TelemetryEnvelopeRoundtripTests、TelemetryContractV3Tests、ProtocolGoldenCrossContractTests、ProfilerTelemetryRecordFactoryTests、ProfilerTelemetryPolicyTests、関連の変更 member 参照テストを含める。変更 member の参照検索で追加し、旧 7 class のみに固定しない。新しい builder・guard・cleanup の挙動は新 head で描画あり T1 を取得する。再利用は下記の tree・対象集合・原記録の鍵に従う。
- Unity 限定: `pwsh tools/run-tests.ps1 -WithGraphics -Filter 'FrameIntervalObservationTests|ProfilerTelemetryEmitterOffTests|SceneTelemetryOffTests|SceneTelemetryAssemblyBoundaryTests|SceneTransitionsTests|SceneTransitionsBoundaryTests'`。起点から変更メンバーを参照する既存 test class を追加。判定 C では表の完全名を `|` で連結し、XML の leaf を照合する。CLI・App は `dotnet test` の FullyQualifiedName filter で上記 class、export schema の既存回帰を追加。namespace と `|` filter は既存 profiler・Scene テストと #319 の実績に合わせた。
- 反例 patch: (M1) 上側の閾値を下の桶へ入れる → AC1 の境界 assertion。 (M2) 受信した有効行数が終端の有効数と同じなら slot 検証を省いて complete → AC3 の「1 slot 欠け＋別 producerSequence の 1 行重複、行数は 600」の invalid assertion。 (M3) Off 判定を値取得の後へ移す → AC4 の spy。M3a は ScenePhase の時計/stage/payload、M3b は要求 point record の引数（ToString/Elapsed/UtcNow）、M3c は span の memory/metadata/payload、M3d は SceneTransitions 内の新規 helper または引数へ遷移の builder を guard 前に移す。各 variant を別 patch とし、下記の経路別対照で指定した単一 leaf を必須とする。M1 は FrameIntervalObservationTests.WindowCountsSlotsAndEdges、M2 は FrameCaptureReaderTests.RejectsIncompleteOrMixedCapture を指定する。各 patch は該当 leaf の限定 run を取り、復元を記録。
- 証拠の対応付け。実行担当は各 T0/T1 の直前と直後に HEAD、tree SHA、tracked/staged/untracked 状態、staged/unstaged binary diff の hash を取り、対象コマンド・filter・Unity 版・graphics・実行時刻・exit・step/watch summary/XML/log の SHA-256 を同一 manifest に結ぶ。差分を含む B 作業 tree は対象内容を固定して識別し、clean な commit の証拠と混同しない。前後が一致しなければ対象を確定できない。登録・選択・実行した leaf 集合を照合し、起点に変更 member の参照 class を検索で追加する。抜け、失敗、skip、Inconclusive、未取得を別々に記録する。
- 旧 T1 の 57 Passed は SHA と対象集合の結合が未確認。再利用は関係する asmdef と推移依存の tree hash、テストの tree、Unity 版、graphics、filter、登録・選択・実行 leaf 集合が一致し、同じ原記録を manifest で照合できる場合に限定する。Scene の変更を含む新 head では該当 T1 を取り直す。T0 は対象 subtree hash、コマンド・入力と原記録が一致する項目だけ再利用し、変更した HANDOFF の docs-audit は再実行する。既知の GraphicsDeviceType.Null の 25 VFX Inconclusive は owner 受容済みで Inconclusive のまま記録する。必要な描画あり検証は維持し、異なる結果や不足証拠は別に判断する。正式 AC5、判定 C、C′ 証拠監査、全回帰は未実施。
- 全回帰 T2: 適用除外。理由、代替証拠、適用限界は revision 3 の記録に従う。
- 実機: Windows、Unity 6000.6.9f1、Direct3D11。実行担当は #319 の scenario から既存と同じ installed spring-planner-whitebox と debugSocket 有効を使う。launch config は Verbose、`SAMPLEGAME_TELEMETRY__PROFILER__CAPTURESCENE=Spring_Cell_0_3`、DebugStudio listener を先に所有確認。既存 player session の CLI ping と Title Stable、および同じ session の欠測 0 の連続した 120-slot 要約 4 窓（接続確認後 60 秒以内）を確認し、既存の Start 操作を送り、InGameSession と Spring_Cell_0_3 の Stable を照合。対象ロード完了後、少なくとも 120 frame の観測と最大 76 回の送出更新を許し、保存に診断 end が見えた時点（60 秒を上限。欠ければ取得不成立）で Editor を正常停止し、DebugStudio も flush と正常終了を確認した後、`telemetry --session <uuid> --name FrameIntervalSummary` と `telemetry --session <uuid> --frame-capture <id>` の出力・入力 NDJSON（どちらも回収した全ファイルを `--input <file>` の繰り返しで渡す）、構成/Unity/target/head・PID/exit・driver log を保存。S≤E の span を使う。S=E は同一フレームで、S と E+1 を重なりに含む。S>E と欠落は不成立。AC3 の前後区分の件数を原記録から独立に求め、CLI と一致し、前後が各 1 以上であることを確認する。境界 frame S、E、E+1 をその旨とともに記録する。Scene span 自体の欠落、capture 欠損、測定窓の不足をそれぞれ不成立にする。収集をプロセス停止の証拠にしない。
- 未知経路: Built Play、listener、Title 操作、NDJSON の保存は #319 で確認済み。診断窓と新しい frame 観測は未確認。初回確認は Phase C、実行担当が起動時の設定値、接続後の Title 操作、対象 span、診断終端、保存窓と frame の照合を順に確認。失敗理由が運用上の準備順なら既存経路で修正、設計に変更が要れば Phase A。
- 独立照合: 判定 C の offline 実行。資格情報・通信を遮断した環境で保存行のコピーを読む。開始/終端/予定範囲と実在する frame の集合、取得側欠測数と保存側不足数、時間の境界、Scene の同一 session と frame の前後関係を製品 reader を呼ばずに求める。正常列（両数 0）、有効行 1 欠け（保存側 1）、端点欠落（総数不明）、別 session 混入（対象外）、別 producer identity の同じ slot（invalid）、1 slot 欠落を別 producer identity の重複 1 行で埋めた同数列（M2、invalid）、完全だが S=E−480（前 0、後 119）、契機行なし（前後不明）、取得側のみ 1 欠測（保存側 0）、双方 1 欠測（それぞれ 1）を入力にした試行を凍結直前に行う。証拠・照合本体は Git 外の所定の Evidence に固定する。revision 3 は S=E と S>E、欠落、誤結合のケースを追加する。旧版の試行は旧版の補助証拠とし、rev3 の 17 ケースを凍結直前に独立試行した。A2 収束と外部計画レビュー反映後、A3 直前に未関与の新 session で固定 copy と合成条件から offline 試行を 1 回行う。版 hash、盲検性、一致/不一致/未実施と読みの分岐を §5.1 に記録し、不一致は本文で閉じる。試行 script と生成物は Git/Phase A snapshot に入れず、凍結予定の条件・期待のみを所定の Evidence に固定する。
- 高コスト証拠: AC5 の実機と raw はレビュー収束後の判定 C で原則 1 回。§5 の独立照合を用い、同一 PC では Artifact Storage stage/fetch を使う。C' には生データと対象・導出規則を所見と隔離して渡す。
- 人間の目視判断: なし。T0 は docs-audit、contract-audit、protocol generator の検査、DebugStudio の Release test。
- A0/A1 主担当: Codex（OpenAI GPT-6）。C' は計画・実装・判定に未関与の別 session を使う。候補は A2 が使っていない系列から選ぶ。

### AC4 の経路別対照

OffSkipsObservationAcrossOutcomes は Off / Verbose を同じ入力で実行し、対象経路の outcome と実 builder、memory、送出を別々に記録する。以下の正例は各経路で到達する処理に限る。非該当の builder は対象外とし、未到達を 0 の証拠にしない。Off は各経路で観測専用処理 0 を要求する。Verbose は表の正例を要求し、phase と record の成功・失敗時の到達を分ける。

| 経路 | 既存 fake による駆動と結果 | Verbose の正例 |
|---|---|---|
| normal / cancel / exception | CheckNormalCancelAndFailure の load/unload、PreLoad gate と取消、LoadedAction の同一例外 | 実際の phase/record、開始済み span の memory と終端。解放正例は §3 の同一 current 条件を別途要求 |
| AlreadyActive | SetupSingleScene で Add 完了後に同名 Add。Stable を維持し待たずに戻る | SceneLoad/AlreadyActive の record と memory 1。Off の memory 0 を必須にして StartSpan 前の読みを検出 |
| Joined | SceneLoadGates で先発を止め、同名 Add を開始して解放。先発 Completed、合流 Joined | 合流の request record。合流者に root span/memory は要求しない |
| NotManaged | 未登録名を Unload、即時に戻る | SceneUnload/NotManaged の request record。span/memory は非該当 |
| Deferred / AlreadyDeferred | SceneLoadGates で load を停止し Unload を 2 回、保留と再要求を区別して解放 | SceneUnload/Deferred と AlreadyDeferred の各 request record。各入口に span/memory は要求しない |
| 新入口の即時 Remove | scenes.Add の Ready と Stable を待ち scenes.Remove(instance)。Ended の Removed と同一個体を確認 | SceneUnload/Completed の span、前後 memory と record。Ended は RemoveScene 内の PublishEnd で決着し、RemoveForRemovalAsync の finally より前になりうる。Ended だけでは採取しない。SceneDirector の per-instance internal な Remove 終端委譲は nullable span を受け、span が null でも finally から必ず一度呼び、既定は既存 FinishRemoveSpan を一度呼ぶ。テスト wrapper は元の委譲が戻った後に対象個体の signal を出す。finally の最後の処理をこの呼出しとし、Verbose / Off とも signal 後に memory・record・結果を採取する。Verbose は前後 memory と record を要求し、Off は終端経路通過後に観測専用処理 0 を要求する。signal は終端処理の完了を示し、context 解放正例は current が実際に一致した場合だけ §3 に従い数える。待機は signal と finally の復元で行い任意 frame 待ちは使わない |
| 新入口の保留 Remove | PreserveDeferredRemoveLevel の StabledAction gate で Off のまま Remove、Verbose 復帰後に解放 | 受理時の水準を保持し、同一個体の Completed を確認。保留時の観測 0 と復帰後の span を区別 |

M3 は各 patch に必須の赤 leaf を一つ指定する。M3a は phase の時計・stage/payload の先行を静的 AssemblyIsInsideGuardedBuilders、M3b は Joined の終了値 UtcNow/Elapsed の先行を同じ静的 leaf、M3c は delegate 越しの memory または実 builder を guard 前に呼ぶ各 patch を動的 OffSkipsObservationAcrossOutcomes、M3d は遷移の delegate 越しの実 builder を guard 前に呼ぶ patch を動的 TransitionSkipsAssemblyAndClosesSpan とする。M3d は遷移 builder の delegate 呼出しを先行させ、静的 token に依存せず遷移 spy で検出する。M3e は AlreadyActive の memory を CanBuildSpan より前へ戻し、OffSkipsObservationAcrossOutcomes を必須の赤 leaf とする。各 patch を個別に戻し、指定 leaf が赤であることを要求する。別 leaf の緑で代替しない。

### 5.1 A2 の独立レビューと A3 の採否

固定入力を先に照合した。目的は §1 原文のみ、正規化 SHA-256 c7ad8ec50a3b027394b42eb23c3c62c15cb9c23d4822885f43fa7c0426e7a9d2。Claude Opus 5.5 の独立 session。A0 代替はClaude Opus 5.5 の別 session、固定 prompt SHA-256 508ac45c37eff2685c906691ff0da92ccd30df41a88bbf91fbda29d499bad4f8。architecture は Claude Opus 5.5 の別 session、base 439553f167abd12c37e3e57b8470d2aebcf2c0a8 の clean HEAD、copy SHA-256 a4ade948150f0cfafdf9d713aa0c6a3d23c91115b39c453e94c6fbf0570fcb4a、ba8c537d3f3dc79beec2c24c16b3032208c257eb の production 8 blobs の照合済み。これらの確認後に所見を突き合わせた。独立担当には他の所見を渡していない。

- 目的は維持。記録単体での照合、欠落を埋めないこと、Off の残存費用の区別を採用する。全プロセスの時計統一、全項目の費用測定や新しい build 情報は現在の問いと AC を越えるため追加しない。
- A0 代替の実組立境界と同一文脈の解放、実経路の陽性対照を採用。static readonly の共有差し替え、公開型の一律非公開化、Off 費用 0 の断定は不採用。既存 API と所有者を維持し、残存費用は局所対照で測る。
- B1 採用。base の直接呼出しと revision 1 Phase B の Director seam を区別した。遷移は SceneTransitions 自身の per-instance seam を選び、Director の internal 型を渡さない。
- B2 採用。新規 helper、生成 MoveNext、引数評価を含む観測 primitive の許可位置と失敗条件を §3 に記した。動的 leaf と静的 leaf、M3 variants を §5 に対応させた。
- N1 採用。対象が current の場合だけ null、別 current は保持。開始直後・終端直前が同じ ID の正例を要求し、AlreadyActive を除く。N2 採用。RunGenerationCore の finally を通る失敗を正例とし、legacy Show/Hide の例外伝播を維持する。UniTask の文脈伝播は固定入力では未確認。B で同一文脈の正例が成立しなければ Phase A に戻す。
- N3 採用。公開 interface を維持し collector の internal Stop を使う。N4 採用。Debug AssemblyInfo の IVT を責務マップへ追加。N5 採用。要求制御の既存時計を残存費用に含める。N6 採用。T1 の依存 tree と実行集合、T0 の再利用条件を §5 に限定した。新しい Scene 経路は T1 を取り直す。
- 第2・3巡で B1/B2 は閉鎖済み。B3 は全 method の形の照合と CFG 支配解析を除き、観測 primitive の token と builder 引数に検査を限定した。Metadata、NotifyBottleneck、Thresholds を追加し、テスト scanner と decoder 共用の所有者・寿命・増分を §3 に記録。非観測 helper の変更を許し、要求計時の意味、同一文脈の正例 0 件の扱い、遷移の Show 待機、証拠再利用の鍵を明確化した。
- Git 外の b3-synthetic.py と b3-synthetic-results.json で抽象 token と probe の 12 ケースを実行し、期待結果 12 一致。結果 SHA-256 297dbddfa29640daefbc0d738d0792e078a7598e1578825682efffae19c4cca。正例、非観測 helper、許可要求計時、M3a〜d、probe を変えない前評価と非 raw 引数、guard 前 builder、陽性 0、root 正例 0、別 current の誤解放を確認。静的 token と動的な実組立・cleanup の判定の対応を確認した。実 IL 解決、Unity、async 実行は未検証。列挙外や対象型外の隠れた処理はこの試行では検出を保証しない。正式 C と AC3/5 の凍結直前試行とは別。
- AC1〜3/5 と保留 Remove の意味は維持。revision 1 snapshot は外側の fetch が exit 0/status passed、両 entry hash 一致。旧 snapshot と raw は保存済みのまま。旧期待値は照合規則と一致した範囲で再利用する。原試行は旧版の証拠。
- architecture 第2・3巡で B1/B2 は閉鎖、B3 は第4・5巡で閉鎖し阻害なし。最終補足の §0〜5 LF copy SHA-256 7f055f199912ca9fa49998a79ead4b9cd986775136f05a83afcaa8fe8e5569b2 と base 439553f167abd12c37e3e57b8470d2aebcf2c0a8 を担当が照合。別フォルダの raw は読取り権限で閲覧できず、B3 は固定計画の差分と base のソースで判断した。合成12件は起草担当の局所ルール試行であり、独立実行結果ではない。
- N-a/N-b を採用。要求計時の開始値だけを builder 外に許し、経過値は guard 後の builder で取得する。M3 の helper と保証を列挙対象型の内側に限定した。いずれも担当自身の提案どおりの限定的な明確化で、責務・受け入れ条件を変えないため再レビュー不要と判断した。
- 以下は外部計画レビュー第1巡より前の記録。外部計画レビュー、凍結直前の offline 合成試行、owner の凍結判断は未実施。owner 用 Draft PR の統合案を提示し外部計画レビューを受ける。指摘反映と影響観点の再レビュー後、未関与 session に固定規則と合成条件を渡して試行する。期待値との照合と採否を記録してから owner の明示的凍結判断を得る。凍結記録、commit、Phase A snapshot はその後の工程。現時点で凍結済みと扱わない。


- 外部計画レビュー第1巡（対象 304d1156a355115d404a40c8cbb260b84b291c30）を base 439553f167abd12c37e3e57b8470d2aebcf2c0a8 と実装 head ba8c537d3f3dc79beec2c24c16b3032208c257eb で照合した。必須1を採用。Joined の同一 MoveNext に開始・終了の時計が入るため method 単位の許可では不足する。primitive の位置と回数、enum IL の確認、M3 の単一必須赤 leaf を §3・§5 に記した。Unity IL は未取得で、.NET 8 の外部試行は参考に限る。
- 必須2を採用。base の AlreadyActive は memory が先、現 head は StartSpan が先。既存 EarlyUnloadAndAlreadyActive_HaveDistinctOutcomes は Verbose のみなので Off の逆順を検出しない。既存 gate と fake の経路を確認し、§5 に早期経路と即時 Remove の正例、M3e の動的検査を追加した。
- 必須3を採用。構造検査は列挙 primitive の位置・回数に限定し、guard と実呼出しの順序は spy と M3 に割り当てた。AC4 の保証は維持し、CFG と汎用 allowlist は追加しない。
- 推奨Aを採用。phaseAssembly/recordAssembly、LoadSpanClosedWhileOff、別 observer の CheckPhaseAssembly は通知や別個体の検査なので、§4 に実 builder と終端委譲への置換・削除を明記した。CaptureTelemetryMemory は既存の寿命を維持する。
- 推奨Bを採用。Identity/Sequence getter と null/enum 選択は観測処理を含まない限り許す。引数ロード形は固定せず、primitive の位置・回数と動的 spy で検査する。
- §4 に置換理由を記録した。A2 の再レビューは不要と判断する。変更は既存の実組立境界と同一文脈の解放保証の具体化で、責務配置、I1–I4、AC1–3/5、保留 Remove の水準と wire は不変。既存 A2 の独立結果を更新したとは扱わない。外部再レビューには今回の HANDOFF 差分だけを渡す。結果待ちで未凍結。凍結直前の offline trial は外部レビュー収束後に行う。

- [外部計画レビュー第2巡](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/324#pullrequestreview-6462461604)（読取 head bab7c38654012442af4c5496aa49c8c6348976c8、base 439553f167abd12c37e3e57b8470d2aebcf2c0a8、実装 ba8c537d3f3dc79beec2c24c16b3032208c257eb）。必須1は署名・宣言 method・回数と constrained. ToString、必須2は早期経路の順序と M3e、必須3は静的な位置・回数と動的な順序・非到達の分担で閉鎖。固定ソースの Loading.cs:118–132、Unloading.cs:72–80、Instances.cs:1358–1405 を照合した。新規阻害なし。
- 軽い指摘1を採用。base SceneDirector.cs:37 の初期化、実装 Instances.cs:1421–1422 の既定 method-group、base SceneTransitions の直接取得と SceneTelemetry.cs:39–42 の時計換算を確認。両型の constructor に置く既定 delegate は参照として区別し、換算 helper の実呼出しを §3 に固定する。既存の直接取得と計画上の delegate 初期化を区別する。
- 軽い指摘2を採用。Loading.cs:118–119 と Unloading.cs:72–73 の開始時計は差し替え口がない。開始 UtcNow / StartNew の順序・回数を動的 spy の保証に含めず、残存費用として扱う。M3b は終了値の先行を静的に検出する。
- 軽い指摘3を採用。Unloading.cs:529、Instances.cs:904・1337・1358–1405 と SceneEventIdentityTests.cs:80 前後を確認。Ended 後にも終端が残るため、既に許容した Director の終端委譲を nullable span にして、既定処理が戻った後にテスト wrapper が signal を出す。Off でも finally の終端通過を観測できる。双方の採取を signal 後に限定し、通知を本番へ追加しない。既存の結果・例外処理・公開 API と Scene 制御を維持する。
- 再レビュー不要。3件は既存の検査範囲と終端観測の明確化で、責務配置、I1–I4、AC1–AC5、wire、保証の意味を変えない。A2 再実施も不要。実 IL と UniTask の実行文脈は Phase B 以降の検証事項として残る。
- revision 1 の固定 HANDOFF とケースの SHA-256 を照合し、AC2/3/5 の規則、ロード前後の区分、§5 の独立照合の10ケースと期待を照合した。意味と期待は同一で旧期待の bytes を再利用した。旧試行は新版の結果に代用しない。
- 凍結直前試行は10一致・不一致0・未実施0。固定 HANDOFF SHA-256 c4fdd9def52df201b44ad8a96b1a9999a25912fb4119ce19c541acb841165ed9、原文抽出 7ce883a3706aac801f1dd27b8752313966e13091e4e4b20d213df07e48e74e8c、合成条件 31c4638a4e69d80c07effbb02abb48a7000eb293987d489cfa196802a19280ed、事前固定比較正本 3d8b5a525f60f9e73481788805f4263bdc10c13cc04f1ceb39a170a47c54aa63。比較正本は revision 1 と同一。比較原記録の SHA-256 は 8ba942884199d703a24bbe4868414e55e9cdf43637a7bc257b2597782fb93f02。
- 新規別系列 Claude CLI claude-opus-5-5、session d0eac11d-3cd0-4376-ac92-e1abd232702e。起動と実出力モデルを確認、tools=[]。§2 の AC2/3/5 と必要補足、§5 の独立照合の規則原文、ID・baseline・変更条件のみを渡した。期待 file・旧結果・所見を隔離した。規則文自体に一部期待があり、その範囲は非盲検。
- generator と verifier を分離した純粋 JS を Node v24.24.0 --permission とホスト API の無い新規 V8 context で synthetic 条件だけを読み1回実行した。環境変数は SystemRoot/WINDIR のみで vm に渡さず、コード生成を無効化。process/require/fetch/XMLHttpRequest/WebSocket/Buffer/module/tools は非公開。比較正本を試行に渡さず別プロセスで全出力を比較した。実行本体と比較原記録は Git と凍結 snapshot の外に保持する。この固定版の合成試行に限り、Unity・製品 reader・CI・正式 C の証拠にはしない。
- 読みの採否。start から query の capture ID を一つ選ぶ簡略化は今回の一窓に限り採用する。正式照合は caller 指定の capture ID と session を exact 照合し、start 欠落時に ID のない条件へ広げない。frame は payload、envelope は送出時刻。範囲外・別 producer の同 slot は invalid とし、invalid では集計値を確定しない。既知の不正があれば invalid、端点欠落かつ不正が認められなければ unknown、契機欠落や矛盾は区分のみ unknown とする。既存 FrameCaptureReader の判定順を確認した。producer は session と sequence の組で、同一行は1標本。不正 JSON と producer identity conflict を試行では便宜上 invalid としたが、正式 CLI は strict reader の入力エラーとし診断レコードを返さない。試行の sample validator は 0 µs も除外した。固定10ケースには影響しないが、I2 と CLI は整数0を許すため、この読みは不採用。S=E−480 の完全な窓はロード前の標本がないため比較不可。端点欠落は unknown、契機欠落は完全性を維持して区分 unknown、同数の欠落と重複は invalid。
- 各ケースの数字・期待・本文は整合する。追加ケース・再試行・外部再レビューは不要。既存保証の読みを明確化し、新たな保証や owner の個別裁定は追加しない。owner が revision 2 の凍結を承認した。変更は凍結記録と引継ぎ票に限り、試行の導出規則・受け入れ条件・期待は今回の確定版に引き継ぐ。same-current 正例と静的 scanner の実 IL が成立しない場合の既存停止規則を維持する。

## 6. Phase B 実装結果

### revision 2 の実装結果

- phase・要求・record・span の組立を、Director ごとの internal な builder に移した。遷移は SceneTransitions が自分の差し替え口を持つ。既定は実処理で、公開 API・asmdef・要求制御・Foundation の変更はない。旧 phaseAssembly / recordAssembly / LoadSpanClosedWhileOff と CheckPhaseAssembly は削除した。
- Remove の終端委譲は、span が null でも finally の最後に必ず 1 回呼ぶ。
- §5 の各経路を実 Director で確認した。normal / cancel / exception と遷移で、開始時と終端直前が同じ対象 span、直後が null の正例を得た。
- Unity 実 IL の stage ToString は 5 箇所とも `constrained. <enum>` と直後の `callvirt Object.ToString()` の組だった。未認識・解決不能の形はなく、凍結の停止条件に当たらない。検査対象は SceneState・SceneLoadOutcome・SceneUnloadOutcome に限り、対象外の enum と box の対照を加えた。
- 責務マップとの差。SceneTelemetry.cs は 218 行で見込みを超えた。Director の各 partial にあった組立を集めたためで、責務は観測の組立と送出に留まる。SceneTelemetryOffTests.cs は 682 行。一つの判定 leaf の経路と spy が同じ採取値を共有するため分割しない。
- T1 の途中経過。1 回目は型名の解決で compile error、2 回目は 37 Passed・1 Failed（検査器が stage でない enum を数えた）。修正後の限定 run は 38 Passed。
- §5 の起点と変更 member の参照 class を合わせた 37 class の描画あり T1（full-3）は、XML で 361 Passed、Failed / Skipped / Inconclusive 各 0。6000.6.9f1 / Direct3D11。XML の完成後に Unity が終了せず、停止規則に従い強制停止した。runner は unity.log の一時的な共有違反で step failed / exit 1。log は後から hash と compile error 0 を別に確認した。扱いは下の決定記録に従う。
- 同じ 37 class の先行 2 run も XML で 361 Passed、いずれも XML の完成後に強制停止した。1 本目は step passed、2 本目は同じ共有違反で step failed。原記録を保全する。
- T1 は commit 前の作業 tree で取得した。取得の前後で fingerprint は一致し、implementation head の 14 file の blob は検査した内容と一致する。
- T0 は contract-audit 違反 0、protocol 生成物 56 一致、DebugStudio Release 566 通過（App 265、Export 132、CLI 121、Contracts 38、Server 10）。この記録に対する docs-audit と最終 head の contract-audit の結果は PR に書く。
- 局所費用（無観測対照 / Off / Verbose の中央値、10 MHz の tick、各 5 回）は Profiler 18 / 90 / 9293、Scene phase 19 / 652 / 150258。Scene phase の Verbose は 25350〜313166 とばらついた。適用先は EditMode の局所対照に限る。Mono の割当 byte は欠測。
- 未実施は revision 2 head の動作確認、正式 AC5、判定 C と反例 patch、独立照合、C′、全回帰。検証用 checkout を revision 2 の head にそろえる作業も未実施。
- 担当は Claude `claude-opus-5-6`、session `0d2b1e1f-0e2c-429a-8870-7b99aebd00a9`。Unity、監査と stage の実行は進行役が行った。この session から追加の AI CLI / subagent は起動していない。

#### A3 後の決定記録（owner、Phase B の T1）

- 適用: revision 2、implementation head `2f57e8c9fdd2ee196b7c32b9abd572c5e0169076` の Phase B の T1（full-3）。
- 決定: owner が会話で、full-3 を Phase B の T1 として受容することと、既知の終了 stall の run を一律に拒む既存の扱いを直すことを指示した。進行役が [PR #324](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/324) に記録した。
- 理由: 対象の全 leaf の合格を収めた XML が既知の stall より前に完成し、取得前後の tree の一致と、復旧した log の hash・compile error 0 を別に確認できている。
- 保持する事実: step は failed / exit 1、Unity は強制停止のまま。原記録を書き換えず、runner の合格や自然終了と読まない。
- 範囲: この受容は Phase B の T1 に限る。正式 AC5、動作確認、判定 C、C′、全回帰の証拠へ自動で昇格しない。凍結した §1〜§5 の受け入れ条件と合否は変えない。
- 既存の扱いを直す作業はこの記録と implementation head に含まない。

#### revision 2 のレビュー差し戻し 1 巡目

- 対象 `402e168ab9f635d203bf49bd96b516fa80d12571`。起動時から有効な Profiler の GC 基準を従来どおり構築時に取り、Off 復帰時の Summary・GC リセットを有効な閾値の正例と照合する。Scene の指定 leaf で新入口の Add と保留 Remove の Off / Verbose を実終端 signal 後に数える。変更は emitter と既存テスト 2 ファイル。凍結済み §1〜§5 は維持。
- 発見 C は `gpt-6-luna`、session `01a2a005-c1de-7e90-8cf2-8e9cdfbd718c`。独立実装レビューは `claude-opus-5-6`、session `63f7e190-75b0-43b7-8850-66e01f2fe11d`。各担当が自分の指摘を修正差分で再確認し、静的な阻害なし。必須の反例実行は判定 C に残す。
- 37 クラスの描画あり T1（Unity 6000.6.9f1 / Direct3D11、`s94c-r2-review1-t1-1`）は 361 Passed、失敗・skip・Inconclusive・コンパイルエラー各 0、leaf 集合は修正前の 37 クラスと一致。watcher 0、強制停止なし、Unity / runner / step 0。固定実装の取得前後の tree と作業状態は一致。
- T0 の契約監査は違反 0、capture driver のオフラインテストは 7 件通過。protocol、DebugStudio と Harness の入力 tree は前回と同じ。Evidence の原記録と各セッションの所見を保全した。

#### 正式 AC5 の初回取得とドライバー修正

- 初回 `s94c-c-r2-1`（実装 `402e168a`）は Verbose / Unity 6000.6.9f1 / Direct3D11 で Title に到達。Editor.log に待機行を探したドライバーが Start 操作の前に exit 1。アプリの rolling JSON に、同じ実行時刻の `OneStarMaker.Debug.ProfilerTelemetryEmitter`、対象 `Spring_Cell_0_3` の待機行があった。Unity と DebugStudio の自然終了、checkout の復元を確認し、失敗 run は原記録として保全。
- `d53a8dd14c552a0edca01744dc91df8993b1843b` で Harness の待機行取得元を、所有 checkout のアプリ rolling log の今回追記分に修正した。時刻・カテゴリ・文言・対象を照合し、同じ期限と Direct3D11 条件を維持。製品コードと凍結済み §1〜§5 は維持。
- ドライバーと待機ログのオフライン検査 19 件、listener 検査 15 件、契約監査は違反 0。判定 C 用の独立照合は凍結合成 10 ケースで一致。正式 AC5 は修正後の `s94c-c-r2-2` として取得する。

以下は revision 1 の実装履歴。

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

- revision 2 の implementation head `2f57e8c9fdd2ee196b7c32b9abd572c5e0169076` で Harness Scenario の軽い Built Play を 1 回実行した（`rev2-light-1`）。対象 checkout の実行前後は同じ head、index と作業差分は空。
- Windows Unity 6000.6.9f1 / Direct3D11。installed `spring-planner-whitebox` の Built route で Title を読み、Start を送り、`Spring_Cell_0_3` の `loaded=True` を確認した。DebugStudio helper は 5011 と 5012 を所有。Unity と DebugStudio はともに停止確認あり・強制停止なし・exit 0。driver は exit 0。
- 原記録は `rev2-light-1` の driver.jsonl、scenario-run.json、entry.json、scene 観測、listener-owners.json、exit.json、helper-exit.json、Editor log。動作確認担当は `claude-opus-5-6`、session `5939a740-f0cb-47c4-9e11-08b30303b8b2`。
- ここでの観測は操作経路の疎通。正式 AC5 と判定 C の照合はレビュー収束後に行う。

### 差し戻し対応

- F1 は採用。phase-b-review1 の固定 raw の package SHA を取得時に照合し、implementation.diff は base から開始 head までの Git diff と SHA-256 が一致した。今回の T0・T1 は修正後の作業 tree で再実行した。
- F2 は今回の再実行に反映。固定 run-slot と step の filter に AppLoggerFactoryJsonTests が含まれ、追加 leaf の通過を確認する。FrameTimeSampler の既存参照は起点の ProfilerTelemetryEmitterOffTests と FrameIntervalObservationTests にある。
- F3 は採用。phase と record の組立入口を個別に数え、Off の 0 と Verbose の各 1 を確認した。Write の Off ガードも直接検査する。
- F4 は採用。実 Director のロード終了時に span と同じ実行文脈で context 解放を確認する。手動 span の検査を置き換えた。
- F5 は不採用。UnloadSceneCore の finally にあった処理は観測処理のみで、joined 等の撤去処理は try 内に残る。F6 は不採用。変更前の ScenePhase の Write も Verbose 水準で、Summary では出力されない。F7 は不採用。共有 driver は sessionId の初期化後に Editor から session と graphics を取得してから pre-roll を待つ。
- 描画あり T1 は 57 Passed、失敗・skip・Inconclusive・compile error は 0。watcher と runner は exit 0、強制停止なし。T0 は contract 違反 0、docs 警告 6、生成物 56 一致、DebugStudio Release は CLI 121、App 265、Contracts 38、Export 132 通過。既存の YamlDotNet NU1903 警告あり。原記録と取得案内は §0 の案内を参照。

## 7. Phase C

- 判定 C: revision 3 GO。実装 86be8771。T0 6 件、描画あり T1 37 class / 361 leaf、指定基準 6 Unity / 2 .NET leaf、反例 10 件の失敗・復元、正式 AC5 の独立照合を確認。
- 全回帰ゲート: 適用除外。owner 指示と代替証拠は revision 3 再凍結欄を参照。全回帰 Passed ではない。
- AC5 は旧 head d53a8dd1 の描画あり実記録を再利用。S=E=912、600 slot、欠測 0/0、479/2/119。旧 exit 1 と NO-GO を保全。

### Revision 2 の停止記録（履歴）

- 状態: 未完了、AC5 不成立で停止。判定担当は `claude-opus-5-6` / `f492806a-15d8-4c67-8978-07d87a4332b7`。凍結 snapshot 2 点と修正前 T1 の原記録を別担当が照合した。初回 AC5 の実行担当は `gpt-6-luna` / `01a2a01f-cc94-7802-b8d2-60ba010257ae`。
- 修正後の正式 Built Play `s94c-c-r2-2` は実装 `d53a8dd14c552a0edca01744dc91df8993b1843b`。Unity 6000.6.9f1 / Direct3D11 / Verbose。今回の待機行、Title の連続 4 窓、Start、対象 `Spring_Cell_0_3` の Stable を確認。Unity と DebugStudio の自然終了はともに 0。checkout の head・index・作業状態は復元済み。
- CLI と独立照合は、同じ capture の frame 433〜1032 の 600 slot、取得側・保存側の欠測 0、ロード前／境界を含む中／後の 479／2／119 で一致。対象の正常 span の開始 S と完了 E がともに frame 912 のため、§5 の E>S を満たさず driver は exit 1。これは今回の標準経路での観測。
- 凍結合成 10 ケースの独立照合と反例 patch 10 本の適用前チェックは通過。修正後 head の正式基準 run と反例 patch の実行・復元確認は未実施。修正前の基準 run は参考として保全し、正式判定に流用しない。
- 再開に必要な入力は、標準操作で対象ロードが複数フレームにまたがる再現条件の確定と凍結、または受け入れ条件に対する owner の新たな判断。追加の正式取得は行わず、凍結 input を維持する。
- 停止時の保存: task s9-4c の取得案内 phase-c-revision2-ac5-stop.md。AC5 の原記録・独立照合 32 点を同一 PC の既存 Artifact Storage に保存。初回失敗と旧 T1 も保全した。
- 全回帰ゲート: 未実施


## 8. Phase C'

- 独立実装レビューは revision 3 の変更に阻害なし。判定 C′ は別の claude-opus-5-6 / b5096f4a-2e25-452a-be81-d71ed25aa439。固定盲検 packet のみを取得し GO。追加原記録で Git object 15 件と logHash 11 run を照合した。
- 取得案内 phase-c-revision3.md と Phase D の固定 bundle を参照。C′ は期待値を評価器作成前に閲覧した。複数 frame の実ロードと統合後の全体状態は未確認。必須 PR checks はマージ直前に照合する。
## 9. Phase D

未着手。PR は develop へ未マージ。Workflow task は active/end-not-recorded、version 1、配送待ち 0。終了 receipt はなく、専用 worktree とブランチを保全。

## 無人進行の停止記録（revision 1 の履歴）

- 対象実装 head: ba8c537d3f3dc79beec2c24c16b3032208c257eb。発見 C の修正差分確認では新たな阻害なし。独立レビューは AC4 の実経路と組立 spy の接続、§3 の許容範囲、T0/T1 の SHA 対応と対象集合に懸念を報告した。
- Phase B 再確認では、既存 observer の入口と sink の計数では内部の組立回数を識別できず、追加 seam は §3 の memory 呼出しだけという限定を越えると判断した。現 head の spy も組立前への処理移動をすべて検出できない。実行文脈の span の正例も追加確認が必要。
- 凍結条件変更が必要なため停止。Phase A で許容する seam と AC4 の実経路検証を整合させ owner が凍結するか、既存基盤だけで組立を計数できる方法を示してから再開する。
- 軽い Built Play 動作確認では Direct3D11 と Title から Spring_Cell_0_3 の loaded=True を観測。正式 AC5、判定 C、C′ 証拠監査、全回帰は未実施。マージ・task end・削除は未実施。既存証拠と取得案内を保全する。




## Revision 3 再凍結と採否

owner 指示 msg_01a2a0dd-1731-7f43-b3c8-d5c88e3ba974「じゃあ再凍結のために別セッション開くか／そこで全部お任せしたいな／というのと全回帰ゲートはオーナー判断でもうやらず必要なものだけにする事」。revision 2 の NO-GO と原記録は保全する。結果 S=E=912 を見た後の受入境界変更である。AC5 の E>S を S≤E に改める。S=E は同一フレームであり、重なりは S≤F≤E+1、前は F<S、後は F>E+1。S>E、欠落、別 session・別 span の誤結合は拒否する。I1–I4、AC1–4、wire は維持する。

描画あり Built Play、Spring_Cell_0_3 の成功した SceneLoad/Completed と同一 session の triggerProducerSequence の exact join、600 slot の取得・保存欠測 0、前後各 1 件以上、CLI と独立原記録照合、終了記録を維持する。複数 frame のロードは今回の実経路では未確認で合成ケースで検査する。前の標本はロードの影響が無い基準値を保証しない。因果推定と複数 frame の実経路の横断は S-9-5 の後続評価へ送る。

T2 は適用除外。owner は全回帰を行わず必要なものだけにするよう指示した。代替は変更 driver の対象テスト、固定実装の影響経路の描画あり T1、T0、AC5 描画あり原記録と独立照合、AC1–4 の指定 leaf と全反例の実行・復元、必須 PR checks。全回帰 Passed としない。対象外の無回帰と統合後の全体状態は未確認。製品変更または develop 統合で影響経路が変われば除外の前提を再評価し、変更経路の対象検証を行う。既知の Null VFX 25 件が -nographics で出れば Inconclusive と記録し、描画あり検証は維持する。

driver は report の status、比較可否、S≤E を検査し、session・対象・完全性・件数を保存出力と照合する。trigger の exact join は reader と独立照合が担当する。S=E、S>E、開始/終了欠落、別 session、別 trigger、対象不一致を fixture の条件に含める。欠落・矛盾した契機では記録完全性と前後区分を別々に報告し、AC5 は不成立とする。別 session の無関係な行は除外する。機械向け期待は固定 Evidence に隔離し B に渡さない。

AC5 再利用は driver 差分が Assert-FrameCaptureReport とその呼び出しに限られ、起動・操作・待機・回収が不変、製品と DebugStudio src tree が d53a8dd1 と一致、保存 CLI 出力に新判定を適用して成功、原行の独立照合一致、manifest 全 hash と終了記録一致の場合に限る。取得 head、旧 exit 1、rev2 NO-GO と事後の条件変更を併記する。欠ければ必要な AC5 を 1 回再取得する。owner は本方針の再凍結を委任した。採用の最終判断は条件照合後に記録する。

T1 の取得元は 402e168a。37 class/361 leaf の対象 tree、Unity 版、graphics、filter、登録・選択・実行集合、原記録と終了状態を照合する。d53a8dd1 までの差分が HANDOFF と driver とそのテストに限られ、対象 tree が一致した場合のみ採用する。T0 は入力 tree、コマンドと原記録一致の項目だけ再利用し、変更した HANDOFF の docs-audit は再実行する。AC1–4 の指定 leaf 基準 run と全反例の失敗・復元は rev3 head で新規取得する。apply --check は実行証拠にしない。

### 独立設計レビューの採否

claude-opus-5-6 / e02f63eb-d46f-4711-aebe-7581ae3d0a92。S≤E と AC3 の整合を確認。本文の矛盾、実経路の保証限界、T2 除外理由、AC5 と T1 の再利用条件、driver と reader の責務、判定必須の新規取得の指摘を採用した。目的・責務・wire は不変のため目的と構造の全面再レビューは省く。driver の恒久テストを必須とする。製品 reader の変更は要求しない。停止 bundle は 31 manifest entry と manifest 自身の計 32 点。
### A3 凍結記録

owner の再凍結委任に基づき revision 3 を凍結する。承認対象はこの HANDOFF の revision 3 と Git 外の合成期待値 snapshot。独立試行は claude-opus-5-6 / 0a4c95d6-28af-4f61-b61d-92fad6c7a6af、17 一致・不一致 0・未実施 0。条件のみの盲検。無効入力の数値と unknown の表記を固定 schema の null に正規化して照合した。07 は moveCueStart をロード開始 S として採用。比較不能と記録不完全は別の状態とした。試行の script は凍結対象に含めない。Codex gpt-6-luna / 01a2a0f9-2ebc-7211-a81f-ac9ed7d510e0 は provisioning 不成立で未実施。独立試行の代用にはしない。
### Revision 3 Phase B 固定

実装担当 claude-opus-5-6 / ed1af85e-0d32-41b9-9bb2-0adfea015f4e。実装 head 86be87717a3f021cc27fd29699d26bbaa43fe969。変更は driver の report 判定と呼び出し、対象テストのみ。保存 CLI に新判定を適用し受理を確認。driver 44、listener 15、contract-audit 0 errors、docs-audit 0 errors、DebugStudio Release 566 Passed、protocol 56 一致。Windows bash の CRLF 失敗は直接 dotnet の同等コマンドで回復。原出力は Phase B snapshot に保存する。

402e168a の T1 manifest の head/tree/clean 前後と 5 原記録 hash を照合。37 class、361 leaf、Direct3D11、Unity 6000.6.9f1、step 0、watch forcedStop=false。402e168a、d53a8dd1、今回の実装の unity と DebugStudio tree は一致。実 IL と同一文脈の span 解放正例は指定 leaf の assertion と XML を照合する。T1 は限定した影響経路の証拠として採用し、判定 C の指定 leaf・反例は別に新規取得する。全回帰は適用除外。
### Revision 3 発見 C と独立実装レビュー

発見 C は claude-opus-5-6 / 7ee9b449-437c-421a-8381-ee4c3ce93a85。独立実装レビューは gpt-6-luna / 01a2a10b-be10-7473-91db-b0f7a48c8032。双方は固定入力を個別に読み、互いの所見を受け取っていない。独立レビュー B1 は配列を 10 要素と誤読した指摘。11 要素で frame 21 が重複し、期待の 12/108 と一致する。指摘者が再照合し撤回した。

発見 C の E1/E2 に対し、402e168a / d53a8dd1 / 86be8771 の unity、DebugStudio、runner、path-budget tree hash と変更パスを照合した。T0 は引継ぎ 896e0223 上で再取得し、実行前後 HEAD/tree/status/index/diff 一致、全 6 check exit 0。実装 head 86be8771 との違いは HANDOFF のみ。前後 manifest、コマンド、時刻、exit、原出力 hash を Evidence に収録する。原出力の照合後に判定 C が採否を確定する。

N1 は reader の S≤E の既存実装と独立照合、driver 恒久テストで対応する。N2 は実 collector の Stop が Off 境界で呼ばれ、両 recorder を Dispose する既存経路を確認。UiSpy は具象 Stop の直接検査を行わない限界を記録する。N3 は ElasticBulkTelemetryNdjsonBuilder が record.Payload をそのまま渡すことを確認。N4 は本欄と §0、§5 の現行案内を修正した。製品 tree は変更しない。
### Revision 3 判定 C / C′

判定 C は claude-opus-5-6 / 5a45b3de-0058-4e19-8a17-41121306878a。最初の NO-GO は T0 docs・dotnet の原出力と driver 差分の不足。取得案内 phase-c-revision3.md の補足 packet を同じ判定者が再照合し GO。実装 head 86be8771、判定 170 項目一致。C′ の追補照合は Git object 15 件、5 path と logHash 11 run が一致。T1 37 class / 361 leaf の描画あり結果と実 IL 正例、指定基準 6 Unity leaf / 2 .NET leaf、反例 10 件の必須失敗箇所・復元・終了を照合した。
C′ は別の claude-opus-5-6 / b5096f4a-2e25-452a-be81-d71ed25aa439。指定 Codex は実行基盤が利用できず未検証だったため、別セッションの Claude に固定 packet のみを渡した。GO。79 検査中 2 件は旧内側 manifest の T0 hash と logHash の定義の留保。T0 manifest と外側 manifest が原記録に一致し、logHash は results.xml と unity.log の大文字 SHA-256 を | で連結した UTF-8 の SHA-256 で全 11 run 一致。Git tree は実 Git object で別途照合した。C′ は tree object を未取得、合成期待値を事前閲覧しており、その限界を記録する。
AC5 は取得 head d53a8dd1、S=E=912、session 211fccac66c647eda0bc08681ac5d634、trigger 252。600 slot [433,1032] 欠測 0/0、前 479 / 重なり 2 / 後 119。旧 driver exit 1 と rev2 NO-GO を保全し、再凍結後の新 driver replay と独立原行照合を採用。複数 frame の実ロードは未確認。T2 全回帰は owner 判断で適用除外、Passed としない。代替は T0、限定描画 T1、AC5、指定 leaf・反例・必須 PR checks。
develop 86be49c9 との統合 tree は 1192642c。変更パスの重複なし。develop の SceneKernel は未配線で、対象 SceneDirector の blob は一致。統合後の全体状態は未確認。