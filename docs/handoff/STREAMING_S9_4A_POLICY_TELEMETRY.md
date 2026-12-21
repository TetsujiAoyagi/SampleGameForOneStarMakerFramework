# S-9-4a 距離 Streaming の状態・待ちを DebugStudio で読む

## 0. メタデータ

- type: `slice`
- status: `B`（revision 1。AC6 の driver 復旧済み、差分再レビュー待ち）
- branch: `codex/s9-4a-streaming-stats`
- implementation base commit: `d529f9fc6115f34a13bc06df31e99666028d23b6`
- implementation head commit: 1be6503e4f65f72b6df63287f5ed72953cf7f987
- A3 凍結記録: owner（root）が 2026-12-21 に revision 1 の凍結を承認（会話で「凍結して」）。承認対象は `652c4b8b71b4d4c150a9ba752af9a767915450a9`。同じ head の [外部再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/319#issuecomment-7912217908) で既出の 7 件が解消し、阻害の追加指摘なし。
- risk: `high`（既存 wire の拡張と Scene 個体の相関、同期・非同期完了の交差）
- owner: root
- created: 2026-12-21
- expires: 2027-01-31、または Phase D の harvest
- harvest to: [Streaming 現況](../streaming/STREAMING_CURRENT_SPEC.md)、[Scene Streaming](../../unity/Assets/Docs/Architecture/21-scene-streaming.md)、[Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md)、[CLI README](../../tools/DebugStudio/src/DebugStudio.Cli/README.md)、[S-9 program](STREAMING_S9_PROGRAM.md) §9
- Phase A snapshot: 同一 PC の取得案内 `phase-a-revision1.md`。Phase B が取得し、収録 HANDOFF の hash、凍結 commit、owner 承認、revision、次担当を照合済み。
- Phase B result snapshot: 最新の限定修正は取得案内 phase-b-ac4.md（同一 PC、ローカル固定・送信側読戻し済み）。製品側の旧レビュー・動作確認は phase-b-review1.md、初回 DebugStudio / codegen は phase-b-result.md。
- 判定 C evidence bundle / C' 証拠監査 bundle: 未生成。
- 引継ぎ票: 次担当は発見 C・独立実装レビュー（AC6 driver の差分のみ）。取得案内 phase-b-ac6.md を使い、固定差分と owner 照合・終了の証拠を読む。A3 条件を保った復旧か確かめ、過去の限定 leaf と局所 patch の取り直し点検、DebugStudio の入力非到達を記録した後、判定 C が同じ Built Play を固定候補で取る。

## 1. 目的と対象外

- 目的: OSM の Streaming を使うゲームで、候補の載り方、需要から Stable までの待ち、追従と不要なロード、retain 外の常駐を、OSM が自動で出す記録から DebugStudio で診断できるようにする。政策の動作を観測のために変えない。
- 利用者: OSM を使うゲームの開発者と OSM の開発者。自分で候補を計装せず、取得した telemetry を対象で絞り、動作中または保存後に機械で読む。
- 対象外: Tick 時間・managed byte・照会数の実行時 telemetry（S4）、政策/Scene の寿命・優先順の変更、個体の汎用 ID、汎用 capture 機構・専用 UI、自動調整、Player での成立、SampleGame の性能評価。Unity の生存アセットや Scene の実体の residency は別の観測。
- 現況:
  - [S-9 program](STREAMING_S9_PROGRAM.md) §4・§9 が順序と観測範囲の正本。S-9-4b [#234](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/234) は Editor Play から wire・保存・CLI を通した。S-9-2 [#239](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/239) の時間・照会・trace・独立 oracle を使う。S-9-2-byte [#317](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/317) は merge 済み。Editor Mono の既知割当を counter が検出せず、Profiler frame 未取得。byte は全欠測で、今回も 0 や測定済みと扱わない。
  - SS-3 後の政策は各候補に `IsLoaded` を 1 回呼び、単一の同期 Tick で Remove → Add を発行し、Add/Remove の既存 continuation が in-flight を解く。標準 backend の `IsLoaded` は同じ親の Ready かつ撤去未開始の個体。Stable や Unity の Scene 存在とは区別する。`SceneRequest.Instance` は受理した個体を同期で返す一方、Await の完了は Ready。取消・終端・親の撤去は Ready と独立して起きる。
  - SampleGame の実経路は `SessionSeasonController.StopGatedBackend` を介して標準 backend を呼ぶ。現行 wrapper のままでは Controller から標準 backend へ相関を明示的に渡せない。停止後の Add 拒否は Game の判断で、判定と faulted UniTask の挙動を維持する。
  - Scene の既存 `InstanceSequence` は Director 内で一意。既存 ScenePhase の Initializing 終了に遷移先は無く、要求 span の完了と UTC 差からは Stable への到達を確定できない。DebugStudio の exporter は instance sequence も未転記。
  - K1a [#316](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/316) は製品から呼ばれない隔離モデル。K1b [#318](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/318) の差分は現時点で計画文書のみ。[#309](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/309) は SceneDirector の変更を含む非マージのスパイクで、実装の前提に含めない。S-9-4a は develop の現行 SceneDirector の観測箇所を扱う。K1b の台本・Kernel の移行と計測は別の作業。

| 操作 | 利用者が選ぶもの | OSM / DebugStudio が決めるもの |
|---|---|---|
| 動作を観測する | 既存の DebugSocket 接続、要約か詳細かを既存の `telemetry:level` で選ぶ。詳細記録の費用を選べるようにする | 既定 Level、識別、候補・時刻・状態・結果を自動で決め、既存保存先に追記する。Game 側の宣言の追加は不要 |
| 動作中または保存後の記録を読む | 既存 CLI に入力 file、必要な name・候補・session を渡す。どの記録を調べるかは読む側が選ぶ | 機械可読の行、欠測と実測 0 の区別、既存の絞り込み・重複規則。動作中も同じ rolling NDJSON を読む |

## 2. 意思決定と受け入れ境界

**問い:** 現行の政策と Scene 寿命のまま、S1〜S3・S5 の診断に必要な事実を OSM が出し、保存した行から DebugStudio で読めるか。

### 2.1 進める最低条件

- I1（無干渉、AC1）: 同じ入力と backend 配送で Off/観測ありの `IsLoaded` 呼出列、Add/Remove の identity・priority・順、例外の伝播、保留の解放と再発行が同じ。既存経路で崩れうるのは即時完了の枠再利用、同時 Add/Remove、同期 throw、合流・取消、停止後の旧親、sink 障害による途中停止。対象は既存 sink と記録を受け取るだけの sink。`Write` からゲームの操作を再入させる sink は Controller の同期・非再入契約の範囲外。Controller・標準 backend・SampleGame の停止 gate・既存の sink 隔離を探索した。任意の独自 backend の thread/reentry は既存 Controller の契約外。
- I2（誤相関の禁止、AC2〜AC4）: 未観測・再入・別個体・Ready による Stable の捏造を防ぐ。ScenePhase の Initializing 終了、Add の Ready、同名の次世代、撤去保留中の loaded を誤読しやすい。既存 `Find`・`SceneRequest.Instance`・phase observer・公開の親個体契約を探索した。実 Editor での新しい相関行は未確認。
- I3（既存読者と費用境界、AC1・AC5）: 既存の番号、欠測、既存行とコマンドの意味を保つ。Off では Streaming 観測用の状態オブジェクト生成・時計・列挙・record 作成を行わない。初回の政策評価かを示す値型のフラグは Level にかかわらず更新する。沈黙している Off で記録行を要求しない。既存 rolling file sink の固定列・CLI 入力検証・MessagePack の生成・Elastic の mapping が壊れうる箇所。
- E1（AC2〜AC4）: 独立した短い列で、候補を載せない理由、需要から発行と Stable までの待ち、backlog、retain 外での Stable 到達、取消と retain 外の resident 数を復元できる。
- E2（AC5〜AC6）: 標準 backend を使う現在の Play 経路で OSM の行が DebugSocket・DebugStudio の保存・既存 CLI を通り、候補、発行、作用した個体、Stable 到達、値と欠測を区別できる。

### 2.2 観測単位と契約

**政策の写し。** Controller の 1 Tick を、距離判定と既存の `IsLoaded` を読み終えた時点 P と、その Tick の発行を終えた時点 Q に分ける。P の候補ごとに desired / retain / reportedResident / AddPending / RemovePending を持つ。同時に複数が成立しうる。P の分類は RemovePending → AddPending → reportedResident → desired の未発行候補 → retain のみ → 範囲外の順。発行後の理由は P と同じ Tick の発行・終了を合わせて読む。P で desired、未 loaded、Add/Remove 保留なしの候補について、詳細行が揃い、同じ Tick の `TickEnd` があり、当該候補の `AddIssued` が無い時に枠待ちと確定する。この候補は P から自分が発行されるまで既存 loop の skip 条件に入らず、正常に終わった Tick で未発行になるのは枠上限の break。`TickEnd` が欠ける Tick は、連番に欠落がなくても後続候補の未発行理由は不明とする。観測できた P・発行・終了の事実は残す。例: desired に戻った loaded+RemovePending は Remove 待ち。retain の外にある loaded は resident と retain 外の両方。距離や候補一覧を二度評価しない。

**要約。** `StreamingStats`（sample、Summary）は `(sessionId, traceId)` で Controller ごとの時系列を識別する。Summary の `traceId` は同じ Controller の同じ session で最初の要約時に `AppTelemetry.GenerateId` で払い出し、その session 中は再使用する。Controller の作り直しと session 切替では新しく取り、Off 中の払出しはない。Verbose の区間 ID は別に発行する。要約は Controller 全体の集計なので `targetIdentity` を省く。各 sample に Tick、候補数・Focus 数・desired 数・reportedResident 数・retain 外 reportedResident 数（P）と発行前の backlog（P）を持つ。backlog は P で desired、AddPending なし、かつ未利用可（`!reportedResident || RemovePending`）の候補数。P に揃えて、Q における再照会を足さず、即時完了を loaded と推測しない。既存 oracle の Q の backlog と区別し、共通の P で検算する。Controller ごとに初回の sample を送り、以降は前回送信から 1 秒以上経ち計数の組が変化した最初の Tick で送る。間引いた変化は復元不能、間引き後の最新値だけを次の送信候補にする。

**詳細。** Verbose の間だけ `StreamingStats`（event）の stage と typed payload を追加する。各 Controller の Verbose 観測区間に既存の `AppTelemetry.GenerateId` で traceId を振る。区間の初回 P と前回の全体の写しから 10 秒以上後の P で全候補の写しを出し、間は状態の差分を `Candidate` 行に出す。全体の写しには期待候補数と真の初回政策評価かを示す欄を持つ。欠けた場合は次の完全な写しから状態を復元する。P の後に `AddIssued`・`RemoveIssued`、既存の終了経路に `AddEnded`・`RemoveEnded`、成功した Tick の末尾に `TickEnd` を出す。発行と終了には実際の観測時刻を載せる。発行先が同期 throw しても発行・終了（エラー）を記録して元の例外を伝え、未完の Tick に TickEnd を作らない。Add の終端は下表の規則で記録する。Remove の要求・正常復帰だけでは、Add の取消や実体解放を確定できない。

観測時刻は同一プロセスの `Stopwatch.GetTimestamp` を整数マイクロ秒に換算して payload に置く。待ちの差は同一 session 内のこの値から導出する。時計の解像度を超える区別はせず、同時刻は政策内の Tick・順番で読む。Scene の境界と P の順を事実から解けないときは前後を欠測とする。UTC、frame、行の到着順は差・同一性に使わない。詳細専用の連番で区間の先頭、Tick の末尾と内側の欠番を識別する。連続性は session 全体の詳細行で確かめる。途中接続・欠けた file・観測した Level 切替・欠番を跨ぐ需要や比は確定しない。詳細の連続取得と取消比を保証する経路は、Level 固定の Play。現行 SampleGame は bootstrap で設定を一度解決する。§5 の run では有効値 Verbose と対象 head を記録し、途中で Level を書く操作や driver を入れず、固定 head の書込み箇所を確認してから完全取得を判定する。発行時の `(sessionId, traceId)` を値で保持し、Tick、完了、flush で現在の `UnitySessionCorrelationContext.SessionId` と所属を照合する。Tick または既存 completion で Level 差を観測したら区間を切る。domain reload 無しの前回 Play の解放や Level を切った旧区間の遅延完了を、現在 session / 区間に再所属させない。観測点の間に Level が戻る切替は識別できないため、設定の継続が分からない区間は完全取得と扱わない。基礎行に session と traceId を付け、全体の `producerSequence` の飛びや要約を連続性と分母に使わない。末尾の後は未取得とし、Scene 側の欠測は未確認。DebugSocket の既存 queue（既定 1024 行）で失った大規模区間は未成立と記録し、queue を無制限にしない。

| 詳細行 | 照合に使う値 |
|---|---|
| `Candidate` / `TickEnd` | 連番、Tick 番号、P の時刻。候補行は identity と P の 5 flag。末尾行は全体写しの有無、候補数、初回政策評価かを表す |
| `AddIssued` / `RemoveIssued` | 対象 identity、要求ごとの spanId、発行 Tick、時刻、Add の実 priority |
| `AddBound` / `AddEnded` / `RemoveEnded` | 同じ attempt の parentSpanId、時刻。bind の個体キーと終端の理由。取れた値だけを型付きで載せる |
| `ScenePhase` の Stable 境界 | 既存 stage `Initializing`、遷移先が Stable の場合だけ個体キーと観測時刻 |

**要求と Stable。** AddIssued ごとに既存 ID 発行器で生成した spanId を AddBound と AddEnded の parentSpanId に使う。標準 backend が同期の `SceneRequest.Instance` を返す内部の Add 経路だけが `AddBound` の元になる。Scene の相関は同じ session 内の `directorObservationId`（既存の ID 発行器から Director ごとに取る internal な診断値）＋既存の `instanceSequence`。SceneLifecycleManager の既存 phase observer に遷移先を渡し、Initializing → Stable の既存 ScenePhase 行にだけ個体キーと観測時計を付ける。`CloseCurrentPhase`、取消、Initializing からの撤去には Stable の欄を付けない。既存の phase 行数・stage・同期 sink 呼出位置を維持し、publish と Ready の意味を変えない。発行・bind・Stable の出力順を仮定しない。

標準 `SceneDirectorStreamingBackend` に観測付きの internal Add 経路を置き、その同期の戻りで個体キーと従来と同じ UniTask を受け取る。通常の公開 Add と同じ処理で要求を一度だけ出し、Controller の既存 continuation がタスクを一度だけ消費する。SampleGame の実経路では、標準 backend の三引数 constructor を加え、追加の `Func<string, Exception?>` を Add 直前の拒否判断に使う。Game の既存 `_stopped` と例外の生成をその引数に移し、private の `StopGatedBackend` を外す。ゲートは Off/Verbose とも同じ位置で候補ごとに 1 回評価する。拒否で返す faulted UniTask、文言、同期 throw の発生箇所を既存の停止テストで照合する。既存の constructor・`ISceneStreamingBackend` と Remove/IsLoaded は維持。引数の追加は既存 Game の同期ゲートを保ち、要求自身から個体を明示的に受け渡すために限る。Game に記録設定や ID の入力は生じない。`Backend is SceneDirectorStreamingBackend` に一致する直接の経路だけで個体 bind を記録する。型は sealed で、wrapper 経由とその他の backend では候補・要求の事実を記録し、個体 bind は欠測とする。Controller は個体や親参照を保存しない。標準経路では `SceneRequest.AsUniTask` の internal overload から、既存の単一 await が返した `SceneAddOutcome` を既存 `Resolve` の直前に値だけで写す。観測の例外を隔離し、結果の Fix/Publish や Resolve の順序と変換を保つ。追加 await は作らない。分類は gate の結果、標準経路の型付き outcome、その他の呼出結果の順に根拠を採る。pending の間は `AddEnded` が出ない。

| 観測した根拠 | `AddEnded` の分類 |
|---|---|
| Game の gate が拒否を返した | `GateRejected` |
| `Ready`、または汎用 backend が返したタスクの正常完了 | `Completed`。後者で Ready / Stable は未確認 |
| `Withdrawn`、または `NotReady + End.Reason=Withdrawn` | `Canceled` |
| `NotReady + End.Reason=Removed` | `RemovedBeforeReady` |
| `NotReady + End.Reason=ParentRemoved` | `ParentRemoved` |
| `NotReady + End.Reason=Failed` または `ReleaseFailed` | `Failed` |
| `Rejected`（`ParentLeaving`、`ParentEnded`、`DirectorClosed`、`ReleaseFailed`） | `Rejected` |
| `NotReady + End.Reason=DirectorClosed`、reason の欠測・未定義値、型付き結果を得る前の同期 throw、汎用 backend の失敗・取消 signal | `Unknown` |

`CleanupFailure` がある時も Add の分類は outcome の `End.Reason` に従う。個体の解放結果は別の事実。標準の距離 Add は token に `default` を渡すため、要求自身の `Withdrawn` は検証用 `IScenes` が確定した `SceneRequest` を返す標準 backend の対照で検査する。現行経路の Remove が先に決着する場合は、実際の outcome に従う。Ready 後の Remove なら Add は `Completed`、Ready 前に `NotReady(Removed)` で終われば `RemovedBeforeReady`。`Canceled` は型付きの取り下げが根拠。

**待ち・stale・取消。** desired 入りは、欠番無しで非 desired → desired を見た P、または真の初回政策評価であることが記録された P。途中取得、Level 再開、欠番後の最初の写しで既に desired なら開始は欠測。需要単位の政策待ちは、その需要区間内の**最初の** `AddIssued` − 開始 P。再試行も個々の attempt の `AddIssued` − 開始 P として読める。[既存ベンチマーク](STREAMING_POLICY_BENCHMARK.md) §5.3 の「最古の待ち」は全 attempt の最大を取るため、attempt 別の値と対応する。Stable 待ちは区間内で関連付けられた個体の最初の確認済み Stable − 開始 P。後続の Ready や再ロードによる上書きはしない。開始以前に Stable だった合流個体は既達として区別し、負の待ちを出さない。入りの P で reportedResident かつ RemovePending でない候補は「既に利用可能、待ち 0」と分類する。既達だが Ready 未成立の場合は利用可能 0 と扱わない。離脱で区間を閉じ、再入は新しい開始。発行済み要求を再入時にも関連付けるには、その attempt が連続した観測内でまだ同じものと確認できることを要する。再入後に発行が無い場合、政策待ちは欄無し。追跡できた同一 attempt の個体が再入後に Stable に達したときは、その再入の P から Stable 待ちを導出できる。bind や Stable が欠けた場合は Stable 待ちを省く。

stale は、該当 AddIssued より前に既達でなかった同一個体の Stable と、その前後を囲む連続した P があり、Stable 直前の P で retain 外のとき 1 個体と数える。分類は最後に評価された注視点に対する値で、既存・同じ個体への合流は追加ロードに二重計上しない。右側の Tick がない場合は暫定で、停止した Controller の状態を外挿しない。再入は過去の stale を消さない。どの P にも現れない短命の滞在は S5 の件数へ足さない。取消比の分母は同じ連続した詳細区間で `AddIssued` と対応する `AddEnded` の両端を観測し、`Unknown` 以外に分類できた距離 Add の件数。分子はそのうち `Canceled` の件数。分母 0 では比を省く。観測中に未解決だった件数と `Unknown` を別々に示す。

**読む側の契約。** 待ち・stale・取消比・完全取得区間・発行後の候補理由は、CLI が返した行を読む担当や利用者の script が、この節の規則から導出する。CLI は既存の絞り込みで原 NDJSON 行を返す。Phase D で [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) の `StreamingStats` 契約に規則を移し、CLI README から案内する。AC2〜AC4 はテスト内の参照 reader が製品の行から独立の期待値を復元できるかを検査する。参照 reader は期待を作る模型・oracle や製品の内部状態に依存せず、発行された行だけを入力にする。

### 2.3 受け入れ条件

| 条件 | 観測できる合格の詳細 |
|---|---|
| AC1 無干渉と Level | 同じ台本を Off、Summary、Verbose、throw する sink 付きで実行。空き枠を即時に再利用する列、先頭 Add の同期 throw → 再試行（空き 2 枠で後続の候補 B が未発行になる列）、Add と Remove が重なる再入、親停止の前後で backend 呼出と結果が同じ。標準 backend を直接 Controller に渡し、最初の Add の受理通知で停止を同期に入れる対照を含める。二件目は IScenes へ届かず、Verbose の記録は GateRejected。Off と Verbose で要求の拒否と政策 trace が同じ。Off は StreamingStats の出力も観測状態の割当も無し。Summary は同じ session の 2 Controller で別系統になり、各系統が最初と 1 秒以上後の変化だけを発行する。時計を手動で進めて境界を検査する |
| AC2 候補と backlog/retain 外 | 手計算と既存 oracle を使って、枠待ち、Add 中、Remove 待ち、Ready で利用可、retain のみ、範囲外を検算。P の snapshot と Q の発行を分け、P で reportedResident でも Remove を待つ desired を、AddPending が無ければ backlog に含める。retain のみにある resident を retain 外と数えない。空き 2 枠で同期 throw を受けた B は未発行理由が不明。完全な Tick で枠が埋まり同じ B が待つ列と判別する。該当候補 0 件の計数や完了 0 件を欠測と区別 |
| AC3 待ち・相関 | 同名別世代、別 Director の同じ sequence、同一 frame の複数 Add、同期完了前後の行順逆転、合流、Stable の後に Ready が遅れる fixture、親撤去、Initializing から Stable を経ない撤去を検査。A の需要 100 ms、発行 120 ms、同一個体 Stable 160 ms、Ready 240 ms なら 20 ms / 60 ms。§5 の再試行と同じ attempt の再入の列でも、需要単位と attempt 別の待ち、欄無しを照合する。撤去保留中の再入により見えている旧個体や次の個体の Stable は、無条件の 0 や旧発行への結合を生まない。標準 backend と Game の停止 gate の現行経路を対象にする。独自 wrapper の未取得 bind、開始前に Stable だった合流個体、途中取得で開始が見えない需要を待ち算出の陰性にする |
| AC4 追従・欠測 | Teleport の前の要求が retain 外で Stable に達する列、typed な取り下げ、`NotReady(Removed)`、Ready 後の Remove、単なる Remove 要求、保持帯への再入を別々に数える。取消済みと未解決を混ぜない。詳細先頭欠落・途中欠番・同名別 stream・Level 切替を混ぜた入力から完結した区間だけを読む。0 と欄無しを両方確認 |
| AC5 wire、保存、既存互換 | Unity DTO → MessagePack → DebugStudio DTO → mapper → rolling NDJSON → CLI、ならびに Unity の file sink と Elastic を検査。追加 key は末尾、旧 reader が追加 key を飛ばし、旧行は新 reader で対象の追加欄無しのまま読める。CLI の対象一致・重複規則と ScenePhase の stage / 行数を保つ。数値 0 は実測時だけ出力。DebugStudio の sample の NDJSON / Elastic では elapsedMs を省略。既存 MessagePack と Unity 固定列の elapsed 欄は互換のまま保つ。新しい Unity 固定列の未観測値は null とし実測 0 と分ける |
| AC6 Play の経路 | §5 の Editor Play で同一 session の OSM 由来 `StreamingStats` に P の候補状態と AddIssued、AddBound があり、既存 ScenePhase の同一個体の Stable を CLI から結合できる。観測されたこの候補の発行待ち・Stable までの待ちを、policy / Scene の同一時計で説明できる。別 session、対象なし、Ready だけ、テスト用の生成行では不合格 |

- スライス分割: 政策と transport は別責務で検査を分ける。観測モデルだけ、受信だけでは利用者の問いに答えないので同じスライスで成立まで運ぶ。S-9-5（参照フライト、診断の実用性と繰返し）、S-9-6（Player）、S-9-3（Scene 費用の帰属。契機がある時）、S-9-4c（観測自体の費用と frame）は独立。共通 capture UI と操作口は Debug Command Vision の範囲。
- 判定と停止: AC1〜AC6 の成立を GO とする。条件への反証は NO-GO、基盤不備・未取得の必須証拠は判定未完了。必要な観測を薄い既存境界から出せないことが分かったら Phase A に戻す。現在の問いに関係しない新条件は次へ送る。
- A3 後の例外承認 / 決定記録: なし。
- 実装制約: Game → Framework。asmdef 参照追加なし。SceneState 14値と各通知順、Ready と Stable を保つ。AssetOwner と Scene の寿命を変えない。UpdateSystem の変更なし。C# は `#nullable enable`、`record` なし、Unity の偽 null 規則。テストは信号・手動時計で進め、`Task.Delay` / `Thread.Sleep` は追加しない。platform/path 予算と VFX の graphics 検証を守る。
- owner の価値判断が要る未決事項: なし。凍結承認は別。

## 3. 責務マップ

既存の概算行数は固定 base。増分は計画時の見積り。新規 Runtime 型は internal。wire の DTO と既存 public enum / payload への加算は互換の範囲で行う。Game の停止ゲートを差し込む標準 backend constructor の一追加で足りる。

| ファイル・配置 | 現在 → 増分見込み | 所有・依存・テスト境界 |
|---|---:|---|
| Runtime/Streaming/WorldStreamingController.cs | 301 → +35〜60 | P の既存集合・Q の発行結果を通知。政策と唯一の await は従来の Controller。独立観測処理をここに抱えず、呼出 trace を OFF と比較 |
| Runtime/Streaming/StreamingObservations.cs、StreamingTelemetry.cs（新規） | 0 → 150〜240 + 70〜130 | Controller 寿命の状態差分・初回/再開・rate limit と、Foundation への出力を分ける。状態の保有は候補数＋未決要求数と当該 Tick の記録に比例。Controller/session ごとの Summary ID と rate limit もここに持つ。個体参照無し、長期イベント履歴無し。時計注入と独立 oracle でテスト |
| Runtime/Streaming/SceneDirectorStreamingBackend.cs | 91 → +25〜45 | 既存 Add と同じ入口で、Game の同期ゲートと受理個体の明示的な相関を扱う。UniTask の既存変換で受け取る typed outcome に §2.2 の終端分類を適用する。公開の追加は Game 用 constructor のみ。停止拒否・標準/汎用の違いを検査 |
| SceneSystem/SceneRequest.cs | 395 → +5〜15 | internal AsUniTask overload が既存 await と Resolve の間の確定 outcome を受け渡す。観測側は値だけを写し、失敗しても元の要求結果を変えない。公開の await 契約や結果の確定と公開の順は維持 |
| SampleGame の SessionSeasonController.cs | 485 → ほぼ同じか減少 | 停止の判定・例外は Game が所有。private wrapper の Add gate を constructor 引数に移す。既存の停止再入を実際の入口で検査 |
| SceneSystem/SceneLifecycleManager.cs、Diagnostics/SceneTelemetry.cs、SceneDirector.cs・SceneDirector.Loading.cs | 146、43、522、1766 → 各 +2〜18 | SceneSystem が時点と個体キーを所有する。既存 phase observer の metadata と構築の引数へ限定。500 行超は既存。Controller を参照せず、局所追加のため寿命コードを分割しない |
| Foundation/Telemetry/TelemetryEnums.cs、TelemetryPayload.cs、JsonFileTelemetrySink.cs、Foundation/DebugSocket/DebugTelemetryPayloadV1.Mapping.cs | 163、312、168、81 → 各 +5〜60 | typed readonly 値と encoder。欠測の nullable 実在、summary/detail の shape、任意値を file sink の固定値 0 と区別する。既存 record の contract tests を拡張 |
| protocol/debugsocket/envelopes/debug_telemetry_payload_v1.yaml、2 系統の生成 `DebugTelemetryPayloadV1.cs` | 30、約 85×2 → 同じ optional key 追加 | 生成物は `tools/protocol-codegen/generate.ps1`。既存 keys 0〜21 を維持し、省略可能な 22 以降の typed 欄。新しい serializable typology は必要な欄に限る |
| DebugStudio TelemetryRecordExportMapper.cs、TelemetryExportRecord.cs、ElasticTelemetryIndexTemplateDefinition.cs と document mapper、既存表示 formatter | 188、111、182、56、86 → 各 +4〜35 | NDJSON と Elastic の値、optional instanceSequence、既存の汎用表示。CLI の `--target` は既存の targetIdentity を使う。実際に read/validate の typed schema 変更が要る箇所だけ追加 |
| Tests/Streaming、Tests/Scene、Tests/Foundation、DebugStudio tests | 新規各 100〜220、既存テストは必要分 | 製品の行を入力にする参照 reader と、固定時刻・対象個体・要求列から独立に決めた期待を照合する。Stable と Ready の gate、旧 reader と欠損/null の roundtrip |
| tools/Harness/s94a-streaming-stats.ps1（新規）、公開 docs | 0 → 100〜180、docs は該当節 | 操作 driver は既存 scenario API で Play を動かして保存原本を回収。製品の記録・集計を代行しない。Telemetry v3 を行と導出の契約の正本にし、CLI README は入力と絞り方を案内 |

追加ファイルが 500 行、3 責務、既存の 50% 増に達する見積りになったら、値モデル、配送 adapter、テスト fixture の理由と置き場所を再点検する。YAML と生成物の増分は同じ wire 型の記述で、鍵の分割で既存 interop を壊さない。Scene の既存 500 行超は今回の配置見直し箇所ではない。

## 4. 実装計画

1. 固定 base の既存短い政策 trace 、Scene テスト、CLI の互換を対照にする。現在の branch gate を含め標準 backend を現行の production entry point で動かす。
2. 既存 Tick の P と Q、発行と終了に観測点を置き、内部モデルと型付き記録を分ける。既存の in-flight 解放を優先し、政策の区間中は出力を貯め、Q または例外で政策から戻る時に flush。同期 throw の時も確定した事実を残す。`TickEnd` は正常に Q に達した時だけ出す。同期 caller に sink の例外を返さない。非同期 Add/Remove では既存の in-flight を解いた後に終了事実を発行し、対応する観測区間が既に閉じていれば破棄する。Controller の政策関数から記録先を呼ばない。ScenePhase の既存 sink 呼出を増やさない。
3. 停止ゲートを標準 backend の一入口へ移して受理個体を関連付け、Scene の既存 phase の終了で Stable の目印を付ける。型付き値の経路を DebugStudio まで通す。
4. §5 の自動判定を加え、Editor と CLI の接続を最小 driver で確認する。B で観測の成立に追加の公開操作 API、asmdef、新しい Game 側計装、寿命/発行順の変更が必要になったら Phase A へ差し戻す。

## 5. テストとレビュー計画

| 判定条件 | 判定必須 leaf（新規名称。OneStarMaker.Tests の完全名は既存 Test フォルダの namespace に合わせる） |
|---|---|
| AC1 | `OneStarMaker.Tests.Streaming.StreamingObservationTests.ObservationPreservesBackendTraceAndFailure` / `OneStarMaker.Tests.Streaming.StreamingObservationTests.LevelAndRateLimitKeepPolicyIndependent` / `OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.StopReenteredDuringTick_BlocksRemainingCellAdds`（既存の wrapper 互換対照） / `OneStarMaker.Tests.Streaming.SceneStreamingBackendTests.ObservedAndPlainAddsPreserveStopGate`（標準 backend を直接渡し、最初の Add の受理通知で停止。二件目は IScenes に届かず、Verbose で GateRejected、Off と同一 trace） |
| AC2 | `OneStarMaker.Tests.Streaming.StreamingObservationTests.CandidateAndBacklogMatchIndependentTrace` |
| AC3 | `OneStarMaker.Tests.Streaming.StreamingObservationTests.BindingComesFromTheIssuedSceneRequest` / `OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests.StableMarkerBindsExactInstanceBeforeReady` / `OneStarMaker.Tests.Streaming.StreamingObservationTests.DemandWaitUsesFirstIssueAndExactStable` |
| AC4 | `OneStarMaker.Tests.Streaming.StreamingObservationTests.StaleCancellationAndCoverageRemainDistinct` / `OneStarMaker.Tests.Streaming.SceneStreamingBackendTests.AddTerminationFollowsTypedOutcome` |
| AC5 | `OneStarMaker.Tests.Foundation.TelemetryEnvelopeRoundtripTests.StreamingStatsOptionalFieldsRoundtrip`、`DebugStudio.App.Tests.TelemetryPersistenceServiceTests.StreamingStatsSurvivesWireAndRollingPersistence`、`DebugStudio.Cli.Tests.TelemetryNdjsonReaderTests.StreamingStatsPreservesZeroAndOmission`、`DebugStudio.Export.Tests.Elastic.ElasticTelemetryDocumentFactoryTests.StreamingStatsUsesTypedFields` |
| AC6 | Editor 操作の run、原 NDJSON と CLI 出力 |

- 差し戻しの起点 filter: `StreamingObservationTests|WorldStreamingControllerTests|WorldStreamingControllerMultiFocusTests|SceneStreamingBackendTests|SceneDirectorTelemetryTests|SessionWorldStreamingDriverTests|DistanceSeasonIntegrationTests|TelemetryContractV3Tests|TelemetryEnvelopeRoundtripTests`。影響する existing test を型参照から足す。判定 C は上表の Unity leaf を XML 上の完全名で連結し、各 leaf の Passed を確認する。全回帰は別。DebugStudio は `dotnet test tools/DebugStudio/DebugStudio.sln -c Release` と上表の必須 leaf を照合。Unity 判定 run は `pwsh tools/run-tests.ps1 -WithGraphics -Filter <上表の完全名を | で連結>`。既存 S-9-2 の [Explicit] performance run は今回の filter へ入れない。
- 誤った実装の patch: 判定 C の局所 patch で (1) 既存 IsLoaded の再照会を一つ足す → AC1 の trace leaf、(2) Ready で Stable の印を付ける → AC3 の Scene leaf、(3) Add の bind に現在の名前だけを使う → AC3 の相関 leaf、(4) export mapper で欠測欄を 0 に埋める → AC5 の rolling-persistence leaf を一件ずつ赤にする。それぞれ完全名を限定 filter にし、製品 head と分離して run を保持する。
- 独立した期待: S-9-2 の pure oracle と手で構成した、枠満杯・保持帯・テレポート往復・再試行の小さい列を使う。P の真値は候補と境界、模型 backend の配送結果から、Q は実際の要求と未決集合から計算する。即時完了でも P の backlog を後書きしない。合成 Scene の期待は `Initializing` と `OnStabled` の別 gate、相関の期待は fixture が持つ個体参照から導出し、実装の telemetry や exporter を期待値として再利用しない。CLI fixture は旧 payload、ゼロ、新欄無し、断片を独立に作る。
  - AC1/2 の同期 throw の対照は最大 2 枠、desired の A と B。先頭 A の同期 throw で B の発行行と `TickEnd` が無く、B の未発行理由は不明。次の Tick で再試行を確認する。枠が実際に満杯の対照では `TickEnd` があり B は枠待ちになる。
  - AC3 の再試行対照は 100 ms に需要開始、120 ms に A1 発行、130 ms に Failed、180 ms に A2 発行、220 ms に A2 の個体が Stable。政策待ち 20 ms、A2 の発行まで 80 ms、Stable 待ち 120 ms。別の列で離脱中も A1 を保留し、200 ms の再入後は新規発行なし、220 ms に同じ A1 の個体が Stable。政策待ちは欄無し、Stable 待ちは 20 ms。
  - AC4 の typed outcome は backend の確定値を受ける分類経路に全行を当てる。取り下げ 1 件、`NotReady(Removed)` 1 件、Ready 後に Remove 1 件、`Unknown` 1 件、未解決 1 件の観測で、取消比は 1/3、分類不能と未解決は各 1 件。`DirectorClosed` の拒否と Ready 前の打切り、`ReleaseFailed` による拒否、解放失敗を伴う `CleanupFailure` も表の値を照合する。
- 動作確認と AC6: Windows・対象 head の detached checkout・Unity 6000.6.9f1・グラフィックス有効、DebugStudio の host/CLI を同じ head の Release から用意する。既存 [S-9-4b の操作確認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/234) と [参照フライト予備確認](STREAMING_REFERENCE_FLIGHT_SPIKE.md) §2.1 の installed `spring-planner-whitebox` Built Play を利用する。Harness の [scenario 基盤](../../tools/Harness/README.md#実機の検証の-scenario) 上の driver を `pwsh tools/Harness/s94a-streaming-stats.ps1 -Commit <head> -RunId <run>` で 1 case 実行する。B の動作確認と C の判定で利用する。
  1. 既存 host の占有を確認し、Harness helper で `DebugStudio.App` を `--listen` で起動。単一の対象接続で Verbose と SendTelemetry を有効にする。標準 host の port 5011 / control 5012 の所有を確認し、起動時に必要なら検証 Editor の環境に既存 config key を渡す。`%LOCALAPPDATA%/DebugStudio/telemetry` の開始時刻と既存 rolling files のサイズを控える。開始・終了、managed file の復元は基盤に任せる。
  2. 検証 checkout の Editor を開き、`PlayEntryWindow.SelectRunPurpose("spring-planner-whitebox")` と `SelectRoute(Built)` の既存入口で選択する。基盤の managed file で `UserSettings/` の設定を戻す。installed revision の検証、空の開始 Scene と overlay 無しを確認してから named `editor_play` を一回実行し、Play entry record の Built・revision と Title 到達を確認。Verify Play は Full build 経路なので、この case では押さない。Title 到達後、CLI の `debugsocket.ping` と `osm.scenes` で対象 Play への接続と Title を確認する。検証 Editor の read eval で `AppTelemetry.Level=Verbose`、同じ Play の bootstrap log で `sendTelemetry=True` を確認して保存してから、`UICommon` の `start-button` へ `NavigationSubmitEvent` を送る。
  3. `osm.scenes` で InGame と `Spring_Cell_0_3` の到達を確認。`Spring_Cell_0_4` は Game が距離 driver の開始前に Ready を待つ初期セルで、発行の証人には使えない。`Spring_Cell_0_3` は現行 Whitebox の距離対象で、保存中心 (125, 7.5, 875) が既存スポーン (125, 28, 1125) から XZ 250 m（LoadRadius 375 m）。fixture の content と P の初回識別を確認する。所定のスポーンで `Spring_Cell_0_3` は等距離候補の identity 順で優先度 0 となり、初回の P と同じ Tick の `AddIssued` を期待する。政策待ちは同じ Tick 内で、時計の解像度で 0 でも合格。枠待ちの対照は AC2 の固定列で検査する。DebugStudio の保存を確認。開始後の 1 session を新規追加された行から同定し、接続の識別と `Spring_Cell_0_3` の ScenePhase で照合する。既存 file に追記されるので file の新旧だけで判定しない。対象の全 rolling input に `telemetry --input <file>... --session <id> --target Spring_Cell_0_3 --name StreamingStats --name ScenePhase` を実行。TickEnd / summary / 詳細区間の照合は対象 filter を外した同じ session の出力を使う。
  4. 生の NDJSON の対象部分と出典・offset、CLI stdout/stderr と exit、対象 head、Unity・host log と driver.jsonl / process exit、contentSet/revision、時刻・backend・Level を保存。C は一候補の P・Add・bound・Stable の独立事実を小さい行集合で照合する。C' に raw と凍結条件を固定して渡し、C の結論を分離する。
- 疎通: 上記の Built Play、開始ボタン、ScenePhase の wire から CLI までの既存経路は #234 で確認済み。新 producer の値、SS-3 後の候補 Add の相関と詳細 NDJSON は未確認。初回確認は Phase B の動作確認で、正式な原証拠は判定 C。installed revision の有無と新しい経路は A では起動せず、B の動作確認で検証する。Unity の設定・fixture の都合で不成立の場合は通信・Play 開始、対象 Scene 到達、producer、wire、保存・CLI のどこまで通ったかを分け、既存 route の復旧で進める。別 fixture と置き換えて条件を変える必要がある場合は Phase A。人間の目視や手動操作を必須にしない。
- 高コスト証拠: なし（Build/外部サービス・長時間 run は不要）。正式な Editor Play はレビュー収束後の候補 head で一度取得。
- 判定 C 照合 script 方式: なし。合成境界はリポジトリの test、AC6 は生の対象行と CLI の小さい同一集合を手順どおり比較する。専用期待値ファイルや照合器の追加は不要。
- 全回帰ゲート: 適用。最終 head で別 session が空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を実行し Inconclusive 0 を期待。既知の `GraphicsDeviceType.Null` による 25 件は描画なし run の既知 Inconclusive として扱い、その受容はこの graphics-enabled ゲートを置き換えない。既知の Unity 終了 stall は Harness の停止規則に従う。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、`git diff --check`、実装後の protocol codegen の check、DebugStudio .NET suite。
- A0/A1 主担当・モデル: Codex / GPT-6 / OpenAI。
- 発見 C・独立実装レビュー・判定・監査の分離: 高リスクの順序を適用。証拠の監査用に Phase A/A2 に関与していない担当を残す。固定入力ごとに新規 session、所見を隔離し、利用できれば別系列を使う。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー: Codex / GPT-6 / OpenAI の別 session。§1 の目的・利用者の原文のみ（SHA-256 `e4b2458c5d8c2890ff4bbe4d1f78961ef1c875cd6870c9544a51c76778fabbf1`）。自動発行、途中取得と欠測、保存中も同じ CLI で読む操作、Game の追加計装不要を採用。任意の実体常駐時間は政策の P からは測れないため、Scene/asset 側の観測に残す。
- A0 からの代替案: 別 session の Codex / GPT-6 / OpenAI。初稿・他の所見を渡さず、A0 の目的・利用者・現況・対象外と固定 base を使用。標準 backend への明示的な相関と、Game の停止判定を最小の additive constructor に移す案を採用。候補の Bounds と全 Focus の telemetry は、今回の問いが P の分類と待ちの根拠で閉じるため採らない。現在の目的・利用者の文言に変更なし。
- アーキテクチャゲート: 別 session の Codex / GPT-6 / OpenAI。固定 base は §0、A1 copy の SHA-256 は `a4d9ca17c7ee7c175cbb970a397d08ef8319208179fd58941b1d034f9553a024`。所見は目的・代替各担当と隔離。同系列の共通の盲点はありうる。
- A3 の採否（主担当 Codex / GPT-6 / OpenAI）: 頻度・Level・session の観測境界、真の初回と途中取得、既達の合流個体、typed な終了理由と旧 session 完了の拒否を採用。同期 scope の誤 bind は scope を廃して明示引渡しに変更。AC6 は初期セルの明示 Add を距離 Add と扱う誤りを修正し、0_3 と installed Built 入口に変更。出力先別の elapsed/0/欠測の契約、P の backlog と停止再入の既存 leaf を追加。sink の書込みは政策中に呼ばず、既存 ScenePhase の callback のままにする。記録 sink が政策 API を呼び出す動作まで許す保証は既存の非再入契約にないため対象外。
- アーキテクチャ再レビュー: 同じ固定 base と改訂 copy（SHA-256 `002c862e048c030e4b738cd4f45ca66edddd27a8c6f41ca28ef0a9f00fee3c61`）。既出の阻害は解消。設定一定の証拠範囲と、Verbose での GateRejected と Off の要求 trace 対照を本文へ明記した。installed revision と wire の実疎通は B/C の確認事項。

**外部計画レビュー 1 巡目の採否。** レビュー対象 head `4b06ac280d57c54a86c79b82251951fe28b20237` の [行レビュー 5 件](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/319#discussion_r4997136493) と [追加 2 件](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/319#issuecomment-7906460877) を採用。§2.2 で型付き終端と取消比、導出の正本、Summary の識別、標準型への直接 bind、再試行と再入、未完 Tick の読みを確定した。§5 では既存 wrapper の対照と直接 gate の責務、初回 P の取得、同 Tick 内の発行の期待を明記した。CLI の既存の読み口と、製品の行を観測する目的・利用者は同じ。新 stage や CLI 集計は追加せずに、既存の配置で合否を定められるため A2 の目的・代替案は再レビュー不要。アーキテクチャと証拠の修正差分は既存の独立担当が固定 base と改訂 copy（SHA-256 `5f864a17851346895fe0d6bd254187df1cc1e46d56ff6f17c3df3a21866f4f63`）で再確認した。残った指摘に対応し、接続・Title の確認に加えて有効 Level を read eval、SendTelemetry を bootstrap log で確かめる手順を明記した。

**外部計画再レビューと凍結。** [再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/319#issuecomment-7912217908) が読んだ head は `652c4b8b71b4d4c150a9ba752af9a767915450a9`。7 件すべて解消、追加の阻害指摘なし。再レビューの非阻害メモは §2.2 と §5 の既存条件の確認として B に渡す。初回 Tick が同期 throw で中断して `TickEnd` を欠いた場合、参照 reader では需要開始が欠測。次の成功 Tick を初回政策評価扱いにしないことを、同期 throw の列に当てて検査する。受け入れ条件と責務配置はレビュー対象版のとおり。

## 6. Phase B 実装結果

- 実装・動作確認担当は Codex / GPT-6。距離政策の P、発行、終了、TickEnd を既存の照会・要求経路に配置した。Scene 側は受理個体のキーを同期で受け渡し、既存の Initializing 終了行のうち Stable 遷移だけに観測時刻を付ける。Game の停止ゲートを標準 backend の constructor に渡し、DebugStudio の保存と CLI まで型付きの値を通した。
- `contract-audit`、`docs-audit`（既存警告 6 件）、`git diff --check`、protocol codegen check（56 ファイル）、DebugStudio Release テスト（562 Passed、0 Failed、0 Skipped）が通過。Unity 6000.6.9f1 の Editor コンパイルを確認。
- 初回同期例外の限定疎通ではコンパイルされた Runtime / Foundation と参照 reader を使用。2 枠の先頭 Add が同期 throw し、元の例外が伝播した。初回 Tick に TickEnd がなく、後続候補 B の理由と A/B の需要開始は欠測。再試行 Tick で Add が再発行され、`firstPolicyEvaluation=false` で需要開始は欠測のままだった。同じ経路を §5 の AC1 leaf に追加済み。
- 初回動作確認 `s94a-phase-b-4` は実装 head `58788a7d432bf8c52afa6d3480da36ca79e1425f` の detached checkout、Direct3D11、Verbose、`sendTelemetry=True`。Built の installed revision `20261130T223045764Z-fc79f0bd6a964398b7a6350da3dacdea` で Title の CLI 接続を確認して開始を送り、InGameSession と Spring_Cell_0_3 の Stable を確認した。同じ session の保存行から `TickEnd(firstPolicyEvaluation=true)` と Tick 1 の Candidate / AddIssued（priority 0）/ AddBound を読み、個体キーが一致する既存 ScenePhase の Stable 境界を観測した。P から発行まで 7,455 µs、P から Stable まで 56,358 µs。Editor、DebugStudio、CLI、driver の終了コードは 0、設定の復元を確認した。
- Play Entry の `initializer` 欄は `unknown`。Editor log に `UnityEditor.Search.SearchDatabase.EnumerateAll` の例外 1 件があり、Title から対象 Scene と CLI までの到達は上記の観測で確認した。収録した Editor log のコピーからライセンス token 通知を除き、Harness に原本を保持している。
- 外部実装レビューの 4 件に対応。既存の AC3 判定 leaf に、Stable 到達後から Ready までの間の合流と、ViewIn を保持した Initializing の子を親撤去で終えた時に Stable 欄が欠測である対照を入れた。参照 reader の対照には、需要開始より前に Stable だった個体も加えた。
- 標準 backend の型付き結果のクロージャは観測専用の入口へ移し、Unity が生成した IL で共通 Add 経路のクロージャ確保 0 件を確認。観測側の例外で詳細区間を閉じる。次の Tick は全候補の写しから再開する。時計を P・発行・終了で個別に失敗させ、要求と元の backend 例外を維持して再発行できることを確認した。
- 描画有効の差し戻し T1 `s94a-review-t1-2` は §5 の起点 filter と型参照から選んだ範囲で 160 Passed、Failed / Inconclusive / Skipped すべて 0。Unity は自然終了し、runner と step は exit 0。初回の 2 失敗は、子が Stable に進めるテスト配置と nullable tuple の期待型を修正して解消した。今回の差分は Unity 側に限られるため、DebugStudio Release と protocol codegen は初回の結果を参照する。
- 差し戻し後の動作確認 `s94a-review-play` は §0 の実装 head、同じ installed revision、Direct3D11、Verbose。Title の接続から InGameSession に進み、Spring_Cell_0_3 の Tick 1 の発行、同一個体の Stable と復元を再確認した。P から発行まで 12,814 µs、P から Stable まで 96,411 µs。Editor・DebugStudio・CLI・driver は exit 0。Play Entry では前回と同じ Editor Search 例外 1 件と `initializer=unknown` を記録した。
- 未実行は正式な判定 C の限定 leaf と局所 patch、C' 証拠監査、全 EditMode 回帰。

- AC4 の差し戻し担当は Claude Code / claude-sonnet-5-5 / 275b421f-4dbc-4c92-9c20-29e1b3753c79。参照 reader と既存 leaf に 5 件混合（取消 1/3・分類不能と未解決各 1）、Remove と再入の対照、先頭・途中欠落と末尾不完全 Tick の対照を追加。製品差分なし。初回の追加 assertion の期待を修正後、描画有効 T1 は自然終了で 14 Passed、Failed / Inconclusive / Skipped 0、step passed / exit 0。T0 の契約・文書・差分検査を確認。

- AC6 driver 復旧：Windows の HTTP.sys request queue の PID 抽出を区切り文字から独立させ、queue/owner が未成立の間だけ待機し、別 PID の検出は失敗、同じ観測で両ポートが今回の helper 一つと確認できた時だけ Play へ進む。早期失敗でも helper の正常終了を確認して記録する。限定 offline 15 件と実 helper の owner 照合を確認済み。正式 Built Play は判定 C。固定結果は phase-b-ac6.md。

## 7. Phase C

- 発見 C: Claude Code / claude-opus-5-5、新規 session 3141d685-6a0b-4d8c-9de5-f5bad9837858、固定実装 head を確認。AC4 の混合列・Remove と再入の証拠不足を B へ差し戻し。4 つの局所 patch は名指し leaf での検出経路を静的に確認。
- 判定 C: 未完了。固定実装 head で Unity 11 leaf と DebugStudio 562 件が Passed。局所 patch 4 件は指定 leaf の assertion failure。AC6 の 2 試行は所有者照合で Unity 起動前に停止。原記録を保全し AC6 の検証 driver を B 適応へ戻す。旧証拠の到達可能性はローカル tag evidence/s-9-4a/1。
- 全回帰ゲート: 未実施

## 8. Phase C'

- 独立実装レビュー: 初回完了（Claude Code / claude-sonnet-5-5、新規 session 49638a6e-1726-418e-9c67-e8994a048ee0、固定された凍結規範・製品差分・B 証拠のみ、所見を隔離）。AC4 の混合観測不足と、参照 reader が欠番のある Tick を枠待ちにする、または後続不完全 Tick で過去の stale を失う 2 件。B 適応。AC4 差分再レビューでは既出の指摘すべて解消、新規阻害なし（新規の盲検 session 5be9a327-1ace-4f78-8552-ff6d17e91093、同じ Sonnet を明示）。
- 証拠の監査: 未実施

## 9. Phase D

保存・引渡し、harvest、マージは未実施。task は継続中。
