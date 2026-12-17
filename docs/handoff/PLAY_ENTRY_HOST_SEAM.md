# S5-b　Play 入口の host 登録

## 0. 引継ぎ票

- type: slice
- status: Phase A revision 2 凍結（owner 承認 2026-12-17）。Phase B 完了（2026-12-17）。B 差し戻し 3 を修正済み（§6）。動作確認の取り直し 3 は期待との差なし、発見 C の修正差分の確認と独立レビュー 2 巡目は阻害なし。判定 C 完了（§7）。証拠の監査 PASS（§8）。全回帰ゲート通過（1c4cfdaf、§7）
- branch: codex/s5-b-host-seam
- implementation base commit: 2d0a6ad7fb9ded601cf39ae5fca35ce4d79f2c9f
- implementation head commit: 1c4cfdafb8fdbc6e39112dc53dc6ef53f31004f6
- risk: high（ログ定数の内部可視性と reload 後の監視先を扱うため）
- owner: root。期限は 2027-02-28 または Phase D。harvest 先は Architecture 35・04・18・20 章、README「試す」。
- 次は Phase D（owner のマージ判断）。全回帰ゲートは通過（§7）。判定 C は GO（§7）、証拠の監査は PASS（§8）、両者の突き合わせは済み（§8）。全回帰ゲートの Evidence はローカル固定済み（未昇格）、取得案内は引渡し先の `full-regression-gate-evidence.md`。D では Evidence の保存・引渡し確認、#265 との README の調整、harvest（後続の入力を上位計画へ）、HANDOFF 削除、task 終了を行う。
- Phase A snapshot は不要（照合 script・期待値・patch なし。凍結入力はこの HANDOFF と固定 base だけ）。判定 C の evidence bundle はローカル固定済み（未昇格）、取得案内は引渡し先にあり、別 process の fetch で確認済み。B result（B→C）は未生成。証拠の監査の blind bundle（進行役→C'）は未生成。C' の blind bundle（独立レビュー 1・2 巡目）はローカル固定済み（未昇格）。A3 後の決定記録は PR 上の別記録、未開始。
- task は s5-b-host-seam。Windows 側で 2026-12-17 に start し、status は active/end-not-recorded（version 1）。

## 1. 目的と入力（A0）

- 目的: Editor の Play 入口を別のゲームでも使えるよう、ゲーム固有の宣言や設定を一度定めれば、同じ選択から従来どおりに起動・取得・検証でき、宣言ごとのメニューを保守せずに済むようにする。
- 利用者: ゲームの起動条件を定義する開発者と、Unity Editor で宣言を選んで遊ぶ・検証する開発者。

[上位計画](EDITOR_WORKFLOW_PROGRAM.md) §5 G3 前半。問いは SampleGame 内で機構が host 型を知らず一登録で動き、固定メニューの吸収と §3.1 の誤記録・選択すり替えの防止を除いて挙動を保てるか。S5-a #298 と #260 は develop に反映済み。A1 で open PR #264・265・276・281・282・296・300 の変更ファイルを照合。製品の重複なし。#265 は harvest 先 README.md が重なるため D の前に調整。B 前にも照合し、同じファイルに触れる先行スライス（#265 を含む）の D まで B を待つ。

現況は SampleGame/DependOnAll/Editor/Build の C# 45 本、10,484 行。SampleGame* 7 本、SeasonSceneTagPolicy、Bs4FixtureComposer を除く 36 本が対象。登録前に購読が動き得る。Runtime の起動ログと Editor の判定は同じ文字列を別々に持ち、Runtime internal は SampleGame Editor に見えない。新しい公開 API・asmdef 参照・Framework から Game への型依存を作らない。既存の所有者・寿命、明示設定、保存形式の後方互換性を守る。未決事項はなし。

最低限、未採用と採用済みの失敗を分け、受理後の回収を保ち、別の値で全消費先を検証し、選択から既存の操作へ到達できれば S5-c に進める。状態表示と回復の拡充は S5-c、Framework 移設・公開契約・実 host の対照は S5-d、pin writer と hook は S5-e。新経路と BuildSystem 単独化は対象外。

### 利用者の入力

| UC | 人が決める時と理由 | 自動導出・既定 |
|---|---|---|
| ゲームを組み込む | 開発時に宣言・既定・開始 Scene・表現・成果物の配置と build 関数を定める。ゲームの意味は機構から推測できない | 一つの組立箇所から一覧、名前解決と各操作に供給。宣言追加時の Play 用属性追加は不要 |
| 遊ぶ | 実行時に RunPurpose と経路を選び Play。何をどの資源で試すかを指定 | 保存値を再利用。未設定は spring-full と Source。候補、競合、上書きは既存の判定 |
| 検証する | 同じ宣言で明示的に Verify。時間のかかる再 build の意思を示す。受領時だけ結果ファイルと必要なら移動先を選ぶ | build、publish、install、Play の順序と拒否は既存。受領の宣言は結果から解決 |
| 取得・Player | 必要時だけ取得元・pin・base・予算を指定し取得、または Player 起動。取得先と再現する版を選ぶ | 既存設定と既定値を使用。Player 用宣言は登録が決める |

入力の追加なし。上書きだけを載せる第5経路は増やさない。開いた Scene の扱いを変える独立した要求で、今の Built + local edits の意味を保つ。再検討先は上位計画 §8。

## 2. 進める最低条件

| 主張 | 破り得る経路・調べた境界 |
|---|---|
| N1 未採用以外で準備の失敗を既定 Play に逃がさず、未採用で新たに介入しない | static 初期化順、ExitingEditMode、Toolbar 描画、delayCall の依頼取込・保持、手動取得と直接 Verify |
| N2 受理済みの観測・回収を欠落・重複させず、他の世代や明示設定を壊さない | 待ち中の reload、再 Play、終了後の log、復帰した bridge ledger と旧 callback、Player 監視 |
| N3 他の host の値や既定へのすり替えがない | config 読取と子環境書込、取得元、受領結果、bootstrap、Player の起動・監視、メニュー文字列の再実行 |
| P1 採用済みなら一登録の値で起動・取得・検証・回収が成立する | 4 経路、batch と Editor、別値 fixture |
| P2 固定 12 項目を外して全宣言で選択から Play と Verify ができる | 通常選択と候補なしからの回復 |

調査範囲は上記ディレクトリ、AppInitializer と Runtime のログ生成、Editor テストとツールの参照。静的探索で外部の menu 呼出し、実 Editor の時系列、反射による全参照は未確認。

## 3. 責務と棚卸し

以下は現在行数、括弧は増減見込み（群内は各ファイルの目安）。同じ Editor assembly・namespace の internal を使う。host 側だけが機構の型を知る。

- 新規 PlayEntryHost（0→120）は不変の宣言一覧・既定名・関数群と値の検証。PlayHostAccess（0→80）は状態読取。SampleGamePlayHost（0→80）は唯一の結線。ホスト側 partial で供給関数を実装し、機構から具象型を参照しない。domain ごとに一度、最初の読取で同期構築。再入は未準備、例外・欠落・重複名・既定不在・空 prefix は不正として理由を返す。未採用は明示値のみ。SampleGame は常に採用済み。テストは独立した読取器に factory を渡す。グローバルな交換 API は設けない。
- PlayEntrySettings 36、PlayEntryWindow 277、PlayEntryInterceptor 402、PlayEntryDecision 493、ContentAcquireLauncher 933、ContentRetentionHost 256（各 +5〜25）。SampleGameBuildPurposes 78 の All・SpringFull・FirstSceneOf を登録し検索は一覧から ordinal。保存済み未知名の既存 fallback と明示指定の拒否を区別。UICommon は規約。単体と unit の OverlayPorts、両 content set は SampleGameContentBuild 263（±8）から注入。MapPath の再定義も同じ map 値へ寄せる。登録の構築中に host 関数を呼び戻さない。
- PlayAsLauncher 176、VerifyPlayLauncher 517（各 −15 前後）。宣言定数と属性を撤去。Source は既存の SourceRoute（明示設定・one-play ledger 優先、競合・保存確認・Fast Mode 判定を維持。旧 Launch の強制適用や Delivery リセットを通常 Play に足さない）、Verify は Window の常設ボタンと既存回復ボタンから同じ VerifyAsync(interactive: true) へ。押下時の宣言を捕捉、delayCall で状態・idle・選択を再確認し変わったら理由付き中止。回復は表示した policy の宣言と現在選択が異なれば再選択を案内。多重予約を防ぎ finally で解除。ExecuteMenuItem の旧 path 参照を残さない。Verify の build 関数と artifacts/bs2b は登録から。受領も同じ検索を使う。
- SampleGameContentBatch 251（−30）、新規 ContentBatchResult 0→60。成功・失敗 DTO のフィールドと exit 値をここに集約し既存 nested 型は継承だけの互換層、公開 const は別名。Verify は基底 DTO を読む。executeMethod、-osmPurpose、last-result.json と unit 用の SampleGameUnitReleaseBatch 251 の別形式、Player build coordinator 346、季節 tag・fixture・unit layout、Content/Build は host のまま。これらの機構への入口で宣言と root を同じ供給元に揃える（各 +0〜10）。
- SampleGameBootstrapContentComposer 107（−80）は map path と互換呼出しを残す。新規 BootstrapComposer 0→100 に UI path、論理キー・表現を引数で受ける合成、GUID・closure・衝突検査と plan/snapshot の対を置く。DirectoryBootstrapKeys は登録側で解決。map 読みは Verify と Interceptor で同じ登録値。Selection / Materialization の現行可視性を使い、移設時の公開境界は S5-d。
- PlayerInputFiles 177、PlayerOverlayLaunch 450、PlayerOverlayStartupObserver 270、PlayerCompatibility 162、PlayerBuildProjectMutation 164（各 +0〜12）。PlayableStartScene と meta、ArtifactsRootOf、SampleGame.exe、Player 用 SpringFull、子環境の除去・注入、last attempt の場所、BS4 の Resources・StreamingAssets と marker は登録の Player 設定。ファイル列挙・照合・自己所有確認は規約。実行中の監視は下記の開始時の場所を維持。PlayerOverlayAttemptRecord 148（+25）は従来の Read の null で区別できない不在・読取失敗・破損を監視用に分ける。File.Exists の false だけで消失を決めず、直接読んで不在を確認する。PlayEntryOverlay 269 は具象型 cref の整理のみ（±2）。
- ContentOriginSettings 121、ContentDeliveryWindow 221（各 +8）。samplegame-local-publish、samplegame-lan、transport root、bs4-spring-full、Full と案内の変数名は登録。保存値優先。Windows target と schema は現行の対応形式として規約に固定。cache の既定解決も維持。
- AppInitializer 471（±2）と PurposeLaunchSettings 157（±10）は既存 friend 経由で SampleGame 側の新規 internal LaunchDefaults 0→15 の config path と prefix を共有し Editor は登録経由。Full→空、Whitebox→同名と未知値の扱いも host 関数。ContentDeliveryPlayBridge 293（+35）と新規 LaunchKeys 0→45 に runtimeMode、firstScene、sceneVariant、installed pair、buildIdentity、representation、unit の cache/set/index/budget/両 origin、directoryPath を集約。snapshot と overlay は既存 Framework 定数を参照。環境名変換を一本化し、コマンドライン検査、app-config.json の下層検査、ledger の書込・復元、Player で共用。
- PlayEntryRecord 676（±2）の intake と resolution は Runtime Bootstrap の EditorPlaySnapshotIntake.LogPrefix と AbstractApplicationInitializer 1552（+1、3 出力箇所を置換）の internal const を正本にする。OneStarMaker.Editor に internal の定数転送 0→12 を置き AssemblyInfo 5（+1）で SampleGame.DependOnAll.Editor に friend を追加する。可視性は Editor 内部全体に広がる。利用はこの二定数だけに限り、差分で他の新規 internal 参照を拒む。公開 API 化や反射を避け、既存 Runtime → Editor の friend 経由で単一定義を保つための一時措置。Runtime の friend は増やさない。S5-d の完了条件に、OneStarMaker.Editor の AssemblyInfo から InternalsVisibleTo("SampleGame.DependOnAll.Editor") と一時転送型を削除し、移設先から直接 Runtime の定数を使えることの確認を加える。別 assembly は作らない。
- `SealedLogMarker` は一時転送の二定数に含めない。現行の起動行の判定を維持し、S5-d の移設時に Runtime と Editor の複写を解消する（上位計画にも記載）。path 正規化の写しも S5-d で同じ assembly に移して解消。
- 既存キーは改名・移行なし。EditorUserSettings の OSM.PlayEntry.{RunPurpose,Route}、SessionState の OSM.PlayEntry.{Record.v1,SaveAssetsResponse.v1,WindowOpened}、OSM.ContentAcquire.{Outcomes.v1,RequestWait.v1}、OSM.ContentRetention.IdleReclaimTried.v1、OSM.ContentDelivery.PlayBridge.v1、UserSettings/OSMContent の Delivery、Origin、Pin、BaseSelection、AcquireRequest と AcquireRequest.processing の各 JSON は機構の規約。host 値が入る欄だけ登録を参照し自動上書きしない。

### 受理と終了

6 つの InitializeOnLoad の購読は維持。Interceptor の新規押下、AcquireLauncher の開始、AcquireRequests の claim 前、RetentionHost の新規回収、Delivery の設定適用、Player 起動、両窓と toolbar の新規操作で同じ読取を使う。未採用なら何もせず、未準備・不正なら開始せず Play を止め理由を返す。読み取り表示は無効状態を表示し、依頼は消さない。受理点は既存 transaction・依頼・ledger が所有を取る時。受理した操作にはその値を渡す。再入場、取消、log 購読、beforeAssemblyReload、CloseInterruptedWait、ResumeAwaitingPlay、bridge の世代照合・復元、PlayerOverlayStartupObserver の終了は新規操作の guard の外。購読と予約は domain 当たり一つ、Play ごとに積まない。

- static 入口は既定の読取器を internal 関数に渡すだけにし、状態・値・副作用の port を差し替えて同じ分岐を通す。宣言と経路の扱いは §3.1 に従う。AcquireRequests は既存待機を回収してから未処理ファイルの Move 前で判定する。保持の idle フラグも開始前に消費しない。
- ExitingEditMode は新規押下か既存 transaction の再入かを先に区別する。EnteredPlayMode の OpenOncePerSession は Ready かつ今回の対象押下に限る。EnteredEditMode の記録・保持更新は当該操作を所有する時だけ。古い終了済み record の存在を受理とみなさない。未採用の一周で窓、既存設定・record への書込は 0。テストランナーの既存除外は維持。
### 3.1. 宣言と経路の引き渡し（N2・N3）

base の PlayEntryInterceptor.CollectFacts は毎回保存値を読む。PlayEntryTransaction.TickAcquiring は取得後に候補があれば SameAcquisitionInputs の前に Proceed できる。VerifyPlayLauncher.DirectoryPlayStages は環境だけを渡すため、Receive(A) で保存選択 B を record に書ける。いずれも静的に見つけた既存の経路で、実機での再現は未確認。操作と記録を同じ入力で結ぶのは S5-b。S5-a の照合・終端規則は維持し、表示の追加は S5-c に送る。

| 入口・所有者 | 何を固定し、いつ見直すか |
|---|---|
| 通常 Play / PlayEntryTransaction | 新規 OnExitingEditMode の初回 facts から宣言 ID、解決済み宣言（表現・runtime defaults・初回 Scene を含む）、Route を押下単位で保持する。待機中の二度押しで上書きしない。OnTick、取得開始・合流・Deferred 再試行、TickAcquiring の再判定、Proceed 直前で照合。保存選択または経路の変化、宣言の消失・内容差は候補の有無より先に元の facts で理由付き Blocked。自分の待ちだけを閉じ、共有取得は取り消さない |
| Interceptor と取得 | 製品の CollectFacts と ContentAcquireLauncher.LoadSettings に固定値を渡す内部経路を設ける。StartAcquisition と SameAcquisitionInputs も同じ宣言で key を作る。Scene、明示設定、pin、base、予算、候補は毎回収集する。手動取得と依頼の既存 key 判定を維持。Entering の同期再入は元の選択と自分の ledger 世代で既存の安全判定を通し、別の計画を発行しない |
| Verify / Receive | Verify は予約時の選択を delayCall で再確認してから引き受ける。Receive は ValidatePublished が照合した宣言を採用する。以降は保存選択と独立に A を継続。install 後、Bridge の直前に同じ宣言・内容、CheckBeforePlay、登録状態を再確認し、不成立なら環境を置かず理由付き終了。保存選択は書き換えない |
| Bridge → Interceptor → record | DirectoryPlayStages は BridgeValues と同じ published.DeclarationName と Built を ApplyForOnePlay に渡す。ContentDeliveryPlayBridge の既存 ledger に任意の宣言名・経路を同一世代で保存する（旧 JSON は両方なし）。ExitingEditMode では一致する世代の対を保存選択より優先して facts に取り込み、OnePlayLedger の判定と BeginPlanned に渡す。Receive(A) でも policy は A / Built。通常の再入は transaction の値を優先。旧形式・手動の明示設定の優先順位は変えない |
| 失敗と回収 | 対の片欠け、不明な宣言、意図した世代との不一致なら既定に落とさず中止。環境の書込前に bridge が発行した世代を DirectoryPlayStages に渡して保持し、途中例外、再解決不能、EnterPlaymode 失敗時はその世代だけ ReleaseOnePlayLedger で復元。ResetBridge の無条件 Reset は使わない。新世代と手動設定は触らない。正常な引渡し後は既存の待ち・idle・reload・終了処理で閉じる。reload 後の観測は保存済み record を使い、選択を読み直さない |

既存のテスト用 port の呼び方を維持する。選択の比較は新規 internal PlayEntrySelection（0→60）、保持は transaction、ledger の保存と解除は bridge に集約する。新しい独立の状態機械は置かない。

### 3.2. Player の単一監視（N2）

Player の last-attempt.json は維持。新規 PlayerObservationLocation（0→80、Editor 内部）を監視側が所有する。製品の Pending 書込成功時に正規化した記録先・pid・launchedUtcTicks を SessionState の OSM.PlayerOverlay.Pending.v1 に保存してから Begin。reload 後は登録より先にこれを読む。Editor 再起動でキーがない場合のみ従来の登録 root から Pending を再開する。未準備なら準備後に再試行。Editor 自体を閉じた間の host 移転は保証しない。

- PlayerOverlayLaunch.Run の先頭で、起動に使う記録先を一度決める。監視中の A と異なる B は理由付きで拒否する。LocatePlayer、install、process 起動、WriteAttempt より前で返し、記録を書き換える Stopped は通さない。A の終了後は B を許す。設定が B に変わるだけでは A の観測を変えない。
- 同じ記録先なら従来どおり last-attempt を置換する。Begin が購読済みでも次の pump は新世代を読む。キーと同じ path の disk が別世代なら旧観測を破棄し、disk の Pending を引き取る。終端なら旧キーだけを消す。書込・報告・キー消去・購読解除の直前に対象世代を再照合し、新しい所有者がいれば旧 callback は何もしない。
- location の破損や disk 読取不能は診断して新規起動を保留し、別 root に切り替えない。ファイル不在と読取失敗を区別し、前者は消失を記録して旧世代を終了、後者はキーを維持して次の起動要求または reload で再照合する。成功を推測しない。

### 3.3. 新規開始と回収の境界

| 製品の入口 | 新規開始の判定位置 | 非 Ready でも残す経路 | 証拠 |
|---|---|---|---|
| Interceptor | 既存の待ち・再入を区別し、batch と TestRunnerScene の既存除外を host 取得より先に適用。通常押下だけ開始判定 | log、reload、EnteredEditMode、snapshot 解除と record 終端 | AC1・2・6 |
| Toolbar / Window / Delivery | 選択変更・新規取得・Verify 予約と実行・Receive・設定適用・空 Scene での再試行の各入口 | DrawAcquisition の Cancel、Stop waiting、既存 ledger のリセット。窓全体を無効化しない。実行中・待機中の操作は Source での早期 return より前に表示し、宣言一覧の取得に依存させない | AC1・2・5 |
| AcquireLauncher / Requests / RetentionHost | 直接 Start も対象。依頼・idle 回収は既存 batch 除外の後、Move・idle フラグの前 | 受理済み依頼の待ち、取消、lease 解放、起動済みの保持記録 | AC1・2・3 |
| PlayerOverlayLaunch / Observer | 製品 port の生成前に登録を確認し、Run で §3.2 を適用 | Begin、観測と終端、旧世代の照合 | AC2・3 |

ContentAcquireRequests 377（+5）、PlayEntryTransaction 502（+35）は既存境界に委譲を置く。大きな既存型は値の取得元・呼出しのみ変更し、状態判断、合成、DTO、キー、結線を別ファイルに出す。50% 超の AssemblyInfo は属性のみで分割しない。新規テストは状態・結線・menu 別に各 0→150〜250 行。Unity C# は #nullable enable、record 禁止、Unity 偽 null と path 予算を守り、待ちは信号か注入時計。asmdef・SceneState・資産所有・Update 順序・公開 logger を変えない。

## 4. 受け入れ条件

| ID・最低条件 | 検証方法・テスト名（新規は予定名） | 受け入れ条件（観測する結果） |
|---|---|---|
| AC1 N1 P1 | PlayHostAccessTests.FourStates | 未採用は介入・書込 0、初回 factory 再入と不正は理由付き拒否、起動・取得・claim・掃除 0。正常だけ 1 回開始。未採用で通常 Play を一周して窓・書込 0。例外で既定 Play に落ちれば失敗 |
| AC2 N2 P1 | PlayHostAccessTests.FinishAfterStateLoss と既存 PlayEntryTransactionTests、ContentDeliveryPlayBridgeTests | 受理後に各非 Ready 状態へ。取消・lease 解放・record 終端は各所有分を一度、遅い旧 callback は新 ledger に作用 0。reload 有無を模した再購読・連続押下でも同じ。Player は A で Pending→static 消失→非 Ready または root B でも A を観測し B を変更しない。別 root B の起動要求は副作用 0 で拒否し A 終了後に許可。同一 root 置換、disk 世代差、破損・不在を別々に試す。旧 pump による新キー消去・購読解除 0 |
| AC3 N3 P1 | PlayHostBindingTests.AlternateHost と構造検査 | 既定と一覧順を変え、別名・初回 Scene・map・表現・prefix・config・origin・root・exe・overlay 関数に差し替える。追加宣言で Play・取得・Verify を通し、実際の判定入力、build 引数、受領、子 process 要求と監視先を spy で比較。旧値の残留、未知名の成功を拒む |
| AC4 N3 P1 | PlayHostBindingTests.WireCompatibility と既存 SampleGameContentBatchTests、PublishedDirectoryReceiveTests、SampleGameBootstrapContentComposerTests、PlayEntryRecordTests | 旧 JSON の成功・失敗と不正 digest、合成の衝突、保存設定と環境復元、ログの一致・不一致を検査。旧形式は base から独立に転記し新 DTO 同士の往復だけにしない |
| AC5 N1 N3 P2 | PlayHostMenuTests.SelectedPurpose と PurposeLaunchSettingsTests | 全 6 宣言と追加宣言で Source と Verify の選択値、通常・回復の到達先、二重押下・選択変更・busy の拒否を確認。旧属性 0、Build 保持。既存 Menus_ExistOncePerDeclaration の 2 ケースだけ旧契約のため置換（224 行、±15）。menu 差分を独立して示す |
| AC6 N2 P1 | §5 R1・R2 | reload 後の押下を閉じ、実 Play の観測を取り落とさない |

§3.1 の挙動修正は既存テストの通過と分けて示す。追加の反証例は既存 fixture と新規 PlayHostBindingTests、PlayHostMenuTests で製品の入口を通す。

- AC1・2 は §3.3 各行で開始側の副作用 0 と回収側の呼出し回数を別々に測る。非 Ready の窓でも Cancel と Stop waiting が届き、batch と TestRunnerScene が host 未準備で止まらない。
- AC2・3 は A 受理後に tick 前・取得待ち・Deferred 再試行で宣言だけ、経路だけを変える。互換候補ありでも A の Blocked、B の取得・起動・ledger 残留 0。変更なしなら再入まで A。取得に渡した key、判定 facts と record を照合する。
- AC3・5 は Verify(A) の install 中に保存値を B / Source に変更する場合と、初めから B / Source の Receive(A) を区別する。両方で bridge の環境と policy が A / Built、保存値は B / Source。宣言消失、適用途中の例外、入場失敗、世代置換では旧環境の残留も新世代の解除も 0。旧 ledger の読取も確認する。
- AC5 は通常・回復ボタンと同じ callback を呼び、実際の予約先から VerifyAsync に渡す宣言を spy で確認する。予約から受理までの選択変更・busy では呼出し 0。固定 path の参照は base の tools に 0、README、Architecture 20・35 章、PLAY_CONTENT_RESOLUTION_PROGRAM の現況説明にある。実装と同時に利用手順を更新し、過去の記述は当時のものと区別。D で再検索する。

構造検査は新規 PlayHostBoundaryTests（0→100）。上記 36 本と追加機構を全列挙し、host 除外を明記した許可リスト以外の全 .cs を対象に host 型名（コメント・別名含む）、宣言名・固定 path・prefix・origin・exe と旧 menu 呼出しを検索。namespace 自体は許す。直接参照 0 に加え、§3 各行を差分で追い、反射・文字列合成・機構を除外側へ逃がす変更も不合格。既存テストは AC5 以外変更なし。

## 5. 検証と停止

- T0 は pwsh tools/contract-audit.ps1 と pwsh tools/docs-audit.ps1。Windows、ProjectVersion 指定の Unity、Editor を閉じて runner を使用。B の T1 起点は PlayHost、PurposeLaunchSettingsTests、PlayEntryTransactionTests と変更 member の参照元。判定 C は別 session がレビュー収束後の固定 head で pwsh tools/run-tests.ps1 -WithGraphics -Filter 'SampleGame.Tests.Editor.Build;OneStarMaker.Tests.Editor.Build' を 1 回。対象 Build フォルダの既存全件（AC5 置換を除く）と新規全件を source と XML で突合し全件 Passed、step 成功・終了確認。誤実装 patch は使わない。差替え・失敗注入で観測する。
- 動作確認は B 完了 head、判定 C は GO 候補 head。各ローカル実行担当が pwsh tools/s5a-play-record.ps1 -RunId <一意な英数字> -Commit <SHA> を実行。既存 Scenario の専用 E で R1 は reload 無効設定の合成 Planned を script reload 後 NotEntered・観測終了、後続 Error で不変。R2 は reload 有効、spring-full Source で実際に入場し EnteredPlay、終了後観測なし、設定復元。R1 は実入場の証明には使わない。通常の reload 無効連続操作は AC2 で担保。S5-a で成立した経路。失敗時は基盤と製品を切り分け、観測不能なら未検証で停止。
- AC5 の接続確認は tools/s5a-play-record.ps1（234 行、+30 程度）の S5-b 用オプション `-CheckHostEntry` を上記実行に付ける。従来の既定実行は維持。R2 の入場前に all-full / Built を初期値にして読み戻す。base 174–175 行の Get-EntrySettingsCode は読取時にも書くので、このオプションでは両呼出しを外す。実窓と同じ選択 callback で spring-full / Source を指定し、EditorUserSettings の両キーを既定値補完なしで読み、保存を確認する。通常 Verify の予約 callback に末端だけ build しない spy を渡す。実 EditorApplication.delayCall の後、宣言名と呼出し 1 回を Scenario の eval で読み、実 build 0、ledger 変更なしを確認してから再設定せず既存 R2 の実 Play に進み、record の policy.runPurpose と route が保存した spring-full / Source と一致することを確認する。専用 E で元の選択・経路の未設定も含め finally で復元し、前後値と到達記録を保存。物理クリックや描画の証明は含めない。新規 callback の疎通は未確認。初回は実装後のローカル動作確認、到達不能なら観測支援を直し、未確認のまま合格にしない。
- 高コスト証拠なし（新規 build・LAN・実機行列なし）。照合 script なし。判定担当が XML、step、scenario の前後値・log・終了記録を上の期待と直接比較し、head とともに保存。C' は同じ原記録を blind bundle で読む。全回帰は監査・外部実装レビュー収束後、最終 head で空 filter の pwsh tools/run-tests.ps1 -WithGraphics を 1 回。failed / inconclusive 0、runner と終了は flow のゲートに従う。
- 全 AC 成立かつ常時契約違反なしで GO、反例は NO-GO。契約・寿命・依存を変えるなら A 再開。分割しない。固定メニューも宣言の別定義で、残すと一登録の問いに答えられない。表示刷新や新経路は別の問い。

## 5.1. A2 と A3

主担当と独立 3 件は GPT-6 Codex の別 session。互いの所見を渡していない。同系列のため共通の盲点があり得る。B・判定 C・C' は別 session、C' はここに未関与の担当を予約する。固定 base は §0。入力の SHA-256 は以下。

| A2 | 入力 | A3 の採否と理由 |
|---|---|---|
| 目的 | 目的・利用者原文のみ 08e21d59a4008c855f95fed7a851feb16a71bc0965fc6c1c6970d9fcdd43bf92 | 採用。宣言追加だけで選択から全操作へ届く対照を AC3・5 に追加。取得中の選択変更を §3 で閉じる。再入力・メニュー生成・動的 host 探索は不要。元の目的・利用者は維持 |
| 代替構成 | A0 のみ 074406bd8c4d653daa66f7362abfe9d6e120e33183b98507f23c86ccdb506e83 | 一括検証、選択 ID と受理済み操作の分離、A 受理後に B が選ばれる反例を採用。操作だけを公開する案は値を必要とする判定・表示を host に戻すため不採用。ログの複写を一致テストだけで保つ案も上位の単一定義を満たさないため不採用 |
| 構造 | A1 固定 copy f6e3818291783ec7d86529375144bf97a8f01b111cb0eab958b98a4f651a8253 | 全件採用。監視先の reload 越しの保持、未採用の窓抑止、実入口への読取器注入、依頼の Move 境界、friend の影響と撤去、cref の検査を §3・AC1〜3 に反映 |

保留指摘なし。第1巡前の記録。監視先の保持を追加したため、同じ構造担当が §0〜5 の改訂 copy（SHA-256 3d77e3ad40d68c11bb5dd81789a83449b34c75aec3fdc4d8b8cb6f2d6af51058）で修正差分を再確認。前回指摘は解消、新たな構造上の阻害なし。owner の凍結判断は未取得。

### 外部計画レビュー第1巡 → revision 2

[対象 e77139f のコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/301#issuecomment-7771304756) は静的レビュー。全件採用し、目的・利用者は変更なし。追加の分割、全宣言の実 build、LAN、複数 Player 監視は不要。

| 指摘 | 採用理由と反映先 |
|---|---|
| P1-1 | 保存値の再読で起動と記録がずれる。§3.1、AC2・3・5 で待ちと受領を区別 |
| P1-2 | 監視先一つで異なる記録を同時に持てない。§3.2 と AC2 で別 root の開始を制限 |
| P2-1 | 窓全体の無効化で取消も失う。§3.3 と AC1・2 に除外順と回収先を明記 |
| P2-2 | 従来の R2 は設定を直接書く。AC5 と §5 で実 callback と予約を検証 |
| friend | 可視性の拡大を限定する。§3 の二定数以外の利用を差分監査し、S5-d の撤去対象を明記。旧 JSON の独立 fixture も維持 |

受理と寿命が変わるため構造観点を再レビューした。GPT-6 Codex の別 session が §0 の clean detached base と修正 copy（SHA-256 783c54f00a197ccf292fe9fb65003893d55eff23aca47f46cc9ba1e7fa10ad66）を照合。受理・世代に追加の阻害なし。R2 が保存不良を隠せる指摘を採用し、§5 に異なる初期値、直接再設定の禁止、生の保存値と policy の照合を追加。目的・代替構成の前提は同じため両観点の再実施なし。

### 外部計画レビュー第2巡と追加レビュー（revision 2）

[第2巡](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/301#issuecomment-7772457066) と [追加レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/301#pullrequestreview-6372263924) の対象は `9ac25664a8ac94687c8e5add5efbc44267948213`。第1巡の P1 2 件・P2 2 件は解消し、両レビューとも新たな阻害指摘なし。静的な計画レビューは完了。

第2巡の B 向け確認事項は両方採用する。

- §3.1・AC3 で、ApplyValues が途中例外でも finally で ledger を保存するため、最初の環境書込前に呼び手へ世代を渡す。成功時の戻り値だけに依存すると、失敗した世代を解放できない。
- §3.3・AC2 で、非 Ready でも受理済みの取消・終了・回収に到達できることを確認する。新規操作の拒否で後始末を止めない。

追加の非阻害 4 件も採用。HANDOFF 削除後も残るよう上位計画で S5-b の risk と S5-d の撤去条件を更新し、3 つ目のログ文字列の統一を S5-d に割り当てた。§4 の列名を直し、§0 と本節にレビュー結果を記録した。目的・設計・合否条件は revision 2 のままで、A2 の再実施は不要。

### A3 凍結

owner が 2026-12-17 に revision 2（`84f5f10b` の内容）の凍結を承認した。次担当は B。B 前の照合で、固定 base 以降の develop は対象 36 本と追加機構に触れず、open PR の製品ファイルの重なりもない。#265 は README.md の別の行（UpdateSystem）だけが重なり、owner の判断待ちの draft である。owner は同日、#265 の D を待たずに B を始め、README の衝突を S5-b の D の前に調整すると決めた（§1 の「#265 の D まで B を待つ」をこの読みで置き換える）。

## 6. B と動作確認

### B の結果（2026-12-17）

- 実装は §3 のとおり。新規の機構は PlayEntryHost・PlayHostAccess・PlayEntrySelection・PlayerObservationLocation・LaunchKeys・ContentBatchResult・BootstrapComposer（Editor/Build）、host は SampleGamePlayHost と DependOnAll の LaunchDefaults、一時の friend は OneStarMaker.Editor の RuntimeLogMarkers（S5-d で撤去）。宣言ごとの Play As・Verify Play の menu を撤去し、窓の選択（`SelectRunPurpose`・`SelectRoute`）と Verify の予約（`PlayEntryVerifyReservation`）に置き換えた。
- 新規テスト: PlayHostAccessTests（AC1・2）、PlayHostBindingTests（AC3・4。別の登録 `PlayHostFixture` を同じ file に置く）、PlayHostMenuTests（AC5）、PlayHostBoundaryTests（構造検査。機構 43 本・host 10 本を全列挙）。既存テストの変更は PurposeLaunchSettingsTests の `Menus_ExistOncePerDeclaration` 2 ケースの置換だけ（AC5）。
- 機械検査: `pwsh tools/contract-audit.ps1` errors 0、`pwsh tools/docs-audit.ps1` errors 0（警告 6 は既存の handoff の harvest の催促）。
- Editor のコンパイル: T1 の runner の Unity（6000.6.9f1、batch）で compile error 0。
- T1（B の session の観測。判定の入力にしない）: filter は SampleGame.Tests.Editor.Build の unit の 39 class と OneStarMaker.Tests.Editor.Build.SampleGameBootstrapContentComposerTests（Explicit の EndToEnd 2 class と *IntegrationTests は除く。判定 C の範囲）。779 件中 778 Passed、1 件（PlayHostBindingTests の書込途中の例外の注入。Mono では 32767 文字を超える値で投げなかった）を注入の方法だけ直し、PlayHostBindingTests の 17 件を再 run して全 Passed・自然終了。

### B 適応

- 初回の T1 の filter（namespace 指定）は Explicit の PlayerOverlayEndToEndTests も拾い、`S42_RUN_ID` 未設定で失敗した。PublishedOriginAcquireIntegrationTests は Unity の build system の内部 error（Bee の backend）で失敗し、その後の run は `Library/Bee` の CodeGen が欠けて compile できなかった。この worktree の `Library/Bee`（生成物）だけを消して取り直した。製品の失敗ではない。
- `tools/s5a-play-record.ps1` の `-CheckHostEntry` は §5 の見込み（+30 程度）より大きい（+80 行）。窓の callback と予約の口が internal なので eval から reflection と式木で呼ぶため。

### 動作確認（2026-12-17）

- 対象 head `3f96c351`。実行担当は B 以外のローカル担当（別 session）。コマンド `pwsh tools/s5a-play-record.ps1 -RunId s5b-oc1 -Commit 3f96c351d43aca4f231853e570a5b029ab114015 -CheckHostEntry`。基盤が checkout E（`osm-v\s5a-E`）を新規に作り、Editor 6000.6.9f1 を 1 回起動。driver の exit 0、case-end の base ok、Editor は signal・終了コード 0・強制なし、checkout の復元一致。原記録は driver の checkout の `TestResults/scenario/s5a/s5b-oc1/`（ローカル、未保存）。
- R1: 期待との差なし。script reload の後に record は `state=NotEntered`・`observing=false`・`enteredPlayTime=0`（policy spring-full / Source）。無関係な Error の後も record は不変（errors=0）。
- R2 と接続確認: **期待との差あり。** 初期値の書込と読戻しは `all-full|Built`、窓の callback の後の保存値は `spring-full|Source`（既定値の補完なしの読取）。`RequestVerify` の戻りは `reason=<none>`、ledger は空。その後の実 delayCall を待つ読取（3 秒の静止、期限 60 秒）は最初から期限まで `calls=|reserved=True|ledger=` のままで、spy の呼出し 0、予約は解除されず、driver は `状態が期限までに条件を満たしませんでした` で R2 を中断した。このため R2 の実 Play（EnterPlaymode）は送られず、EnteredPlay と record の policy（`recordPolicy` 空）は観測なし。finally の復元: Play 設定 `True|1` に戻り、入口の保存値は元の未設定へ書き戻して読戻しは `|`（空文字。`<unset>` ではない）。
- 原因は調べていない（製品の予約の実行条件か、観測支援の呼び方かは未切り分け）。§5 の「到達しなければ観測支援を直し、未確認のまま合格にしない」に当たるので B へ戻す。未実施の条件: R2 の実 Play と policy の照合（上の中断による）。

### B の差し戻し 1（2026-12-17。動作確認の差と外部実装レビュー）

B 適応として直した（Phase A は再開しない）。外部実装レビューは PR #301 の 2026-12-16T22:22:54Z のコメントで、読んだ head は `3f96c351d43aca4f231853e570a5b029ab114015`。

- **動作確認の差（Verify の予約が spy に届かない）: 観測支援の原因。** 予約の再確認は `EditorApplication.delayCall` に積まれ、窓の OnGUI には依らない。窓のない・非フォーカスの Editor では delayCall の tick が来ない（[実測の事実](../../.agents/skills/osm-unity-editor/references/editor-eval-facts.md)「eval と main thread」と同じ）。B の Editor（6000.6.9f1、この worktree）で再現した: 予約の後 `calls=|reserved=True`、Unity 自身の delayCall の配り `EditorApplication.Internal_CallDelayFunctions` を 1 回呼ぶと `calls=spring-full;|reserved=False`（spy は 1 回、ledger は空のまま）。製品は変えず、`tools/s5a-play-record.ps1` の `-CheckHostEntry` が予約の後に配りを 1 回呼び、その前後の spy を `spyBeforeDispatch`・`spy` に残す。予約の口と spy は変えていない。B の確認は eval の写しを B の Editor へ送っただけで、driver の実行（R2 の実 Play を含む）は取り直しで確かめる。復元の読戻しが `<unset>` でなく空文字になる点は、`EditorUserSettings.SetConfigValue(key, null)` の結果で、入口は空と未設定を同じ既定に読む（差として残さない）。
- **P1-1（採用）:** EnteredEditMode の後始末を、観測中（受理済みの押下の所有）の record だけに行う。`PlayEntryInterceptor.OnPlayModeStateChanged` は observing でない record を書かず、`PlayEntryRecord.MarkCopiesRemoved` も observing を確かめる。登録の状態は見ない（非 Ready でも受理済みの観測は閉じる）。テスト `PlayHostAccessTests.FourStates_PlayEnd_RewritesOnlyTheRecordItObserves` は製品の分配を通し、終わった snapshot の record の不変と、観測中の record を閉じる対照を見る。
- **P1-2（採用）:** `PlayerOverlayRecords.ReadAttemptForObservation` が、既知の outcome・startup と、起動した記録の pid・起動の時刻を確かめ、欠ければ Corrupt（キーを残し次の起動を保留）。起動前の拒否の記録（NotStarted、pid なし）は通る。`PlayerObservationLocation.Read` も pid と時刻の欠けを壊れた値にする。テスト `FinishAfterStateLoss_SemanticallyBrokenRecords_KeepTheKeyAndRefuseB`（`{}`・未知の startup・世代の欠け・未知の outcome）。
- **P1-3（採用）:** `PlayerOverlayLaunch.Run` は観測中の別の記録先に当たると、拒否の前に `RecheckObserved`（製品は `PlayerOverlayStartupObserver.Recheck`。1 回 pump し、続けるなら購読を戻す）で照合し直す。テスト `FinishAfterStateLoss_PausedObservation_IsRecheckedByTheNextLaunchRequest`（休止 → 戻って Pending なら拒否 → 終端なら B へ進む）。
- **P2（採用）:** pump は別の世代の Pending の引き取りを読んだ観測先のままの時だけ書き（`ReplaceIfSame`）、読めない記録の休止でも新しい観測先があれば購読を続ける。テスト `FinishAfterStateLoss_OldPump_KeepsTheSubscriptionAndKeyOfANewerLocation` は実 PumpOnce の生存の照会と診断の境界で新しい観測先を置き、戻り値・新キー・報告を見る（旧 `EraseIfSame` 単体のテストを置き換え）。
- 検査（B の session の観測。判定の入力にしない）: T1 は前回と同じ 40 class の filter で 782 件中 781 Passed、1 件（上の P2 のテストで log を null にしたため終端にならなかった。テストの入力だけを直した）の後、PlayHostAccessTests の 14 件を再 run して全 Passed・自然終了。compile error 0。contract-audit・docs-audit はエラー 0。

### 動作確認の取り直し（2026-12-17、B 差し戻し 1 の後）

- 対象 head `6845e4f5`。実行担当は B 以外のローカル担当（初回と同じ別 session）。コマンド `pwsh tools/s5a-play-record.ps1 -RunId s5b-oc2 -Commit 6845e4f572ec322d83050833c9c8509fca4f4e38 -CheckHostEntry`。checkout E（`osm-v\s5a-E`）を基盤が対象 head へ切り替え、Editor 6000.6.9f1 を 1 回起動。driver の exit 0、case-end の base ok、Editor は signal・終了コード 0・強制なし、checkout の復元一致。原記録は driver の checkout の `TestResults/scenario/s5a/s5b-oc2/`（ローカル、未保存）。
- R1: 期待との差なし。script reload の後に record は `state=NotEntered`・`observing=false`・`enteredPlayTime=0`（policy spring-full / Source）。無関係な Error の後も不変（errors=0）。
- R2 と接続確認: 期待との差なし。入場前の保存値は元が `|`（空文字。前回の run の復元が残した値）、初期値の書込と読戻し `all-full|Built`、窓の callback の後 `spring-full|Source`。`RequestVerify` の戻り `reason=<none>`、ledger 空。spy は配りの前の読取で既に `calls=spring-full;|reserved=False|ledger=`（呼出し 1 回、予約解除、ledger 不変）、配りの後も同じ。Play 前の保存値 `spring-full|Source`（再設定なし）。EnterPlaymode の後 log に `[PlayEntry] policy: purpose=spring-full route=Source action=Intervene rule=SourceRoute keys=2 … | record: state=EnteredPlay … errors=0 exceptions=0`、Play 中の record は `EnteredPlay`・observing true・isPlaying true、policy `spring-full|Source` は保存値と一致。ExitPlaymode の後 record は observing false、isPlaying false。Play 設定は `True|1` に、入口の保存値は `|` に戻った。
- 観測の注記（差ではない）: 今回は配りを呼ぶ前に予約の delayCall が走っていたので、追加した配りの呼出しが予約を解いた場面は観測していない。初回（`s5b-oc1`）は 60 秒解けなかった。

### B の差し戻し 2（2026-12-17。外部実装レビューの残りの P1）

外部実装レビューは PR #301 の 2026-12-16T22:57:34Z のコメントで、読んだ head は `6845e4f572ec322d83050833c9c8509fca4f4e38`。B 適応として直した。

- **P1（採用）:** `PlayerOverlayAttempt.startup` の初期値が NotStarted なので、`{"outcome":"Launched"}` が起動前の記録として Found になり、観測先を消して B を許していた。`PlayerOverlayRecords.ReadAttemptForObservation` は、初期値を番兵にした別の型で outcome と startup の欄の有無を読み（JsonUtility は欠落と既定値を区別しない）、欠けた記録を Corrupt にする。`SemanticProblem` は outcome と startup の組を照合する: 入口は Launched / LaunchedWithoutOverlay を Pending と一緒に書き（`PlayerOverlayLaunch.cs` の起動の段）、拒否・失敗を NotStarted と一緒に書く（`Refused`・`Stopped`）ので、起動した outcome と NotStarted、拒否・失敗の outcome と起動した startup を破損にする。入口が書く拒否の記録はそのまま通る。
- テスト: `FinishAfterStateLoss_SemanticallyBrokenRecords_KeepTheKeyAndRefuseB` に、startup の欠け・outcome の欠け・起動した outcome と NotStarted・拒否の outcome と Pending を足し、実 PumpOnce でキーの保持と B の拒否（照合し直しの後も副作用 0）を確かめる。入口の書込関数で書いた拒否の記録が Found になる対照も足した。
- 検査（B の session の観測。判定の入力にしない）: T1 は同じ 40 class の filter で 782 件全て Passed・自然終了、compile error 0。contract-audit・docs-audit はエラー 0。

### 動作確認の取り直し 2（2026-12-17、B 差し戻し 2 の後）

- 対象 head `a3b5ae05`。実行担当は B 以外のローカル担当（前回と同じ別 session）。コマンド `pwsh tools/s5a-play-record.ps1 -RunId s5b-oc3 -Commit a3b5ae0525f642f80002ba7a87256e528f713fd6 -CheckHostEntry`。checkout E を対象 head へ切り替え、Editor 6000.6.9f1 を 1 回起動。driver の exit 0、case-end の base ok、Editor は signal・終了コード 0・強制なし、checkout の復元一致。原記録は driver の checkout の `TestResults/scenario/s5a/s5b-oc3/`（ローカル、未保存）。
- R1: 期待との差なし。reload の後に record は `NotEntered`・`observing=false`・`enteredPlayTime=0`（spring-full / Source）、無関係な Error の後も不変（errors=0）。
- R2 と接続確認: 期待との差なし。保存値の元 `|`、初期値 `all-full|Built`、窓の callback の後 `spring-full|Source`。`RequestVerify` の戻り `reason=<none>`、ledger 空。spy は配りの前から `calls=spring-full;|reserved=False|ledger=`（呼出し 1 回、ledger 不変）、配りの後も同じ。Play 前の保存値 `spring-full|Source`。log に `state=EnteredPlay … errors=0 exceptions=0`（policy spring-full / Source、keys=2）、Play 中の record は observing true・isPlaying true、policy は保存値と一致。Exit の後 observing false・isPlaying false。Play 設定 `True|1`、入口の保存値 `|` に戻った。
- 観測の注記（差ではない）: 前回と同じく、配りを呼ぶ前に予約の delayCall が走っていた。

### 外部実装レビュー 3 件目（2026-12-17）

PR #301 の 2026-12-16T23:27:38Z のコメント。読んだ head は `a3b5ae0525f642f80002ba7a87256e528f713fd6`。前回の P1 は解消、修正差分に新たな阻害の指摘なし（静的。修正差分に限る）。

### B の差し戻し 3（2026-12-17。発見 C の C-1・N-1 と独立レビュー 1 巡目の F1）

引き継いだ commit は `2b9192441d362981c290506a8608e18e7d8216db`。発見 C（§7）と独立レビューの所見（§8、全文は引渡し先の `cprime-r1-findings.md`）は、どちらも head `a3b5ae0525f642f80002ba7a87256e528f713fd6` を読んだもの。B 適応として直した（契約・責務配置は変えない）。

- **C-1（採用）:** 押下の途中で製品の登録を読み直していた 2 つの消費先を、押下の facts の登録へ替えた。(a) 上書きの環境: `PlayEntryOverlayResult.EnvironmentFor(host)` を足し、`PlayEntryPlan.WithOverlay(overlay, host)` を transaction が `facts.Host` で呼ぶ（`Environment` は製品の登録の互換の口として残す）。(b) 複製の準備: transaction の port に `PrepareSnapshotFor(facts)` を足し、入口は `PlayEntryInterceptor.PrepareSnapshot(facts, prepare)` で facts の登録の map から要求する Scene を決める（既存の `PrepareSnapshot` の口は残し、既存テストは変えない）。
- **F1（採用。C-1 と同じ根）:** 下の「F1 への決定記録」。
- **N-1（採用）:** `PlayEntryVerifyReservation` と `PlayEntryVerifyPorts` を同じ assembly・namespace の `PlayEntryVerifyReservation.cs`（機構）へ移した（中身は変えない）。`PlayEntryWindow.cs` は 434 → 326 行（base 277 から +49）。残りの増分は窓の選択・Verify の常設のボタン・非 Ready の表示で、窓の描画の責務なので分けない。`PlayHostBoundaryTests` の機構の列挙に足した（44 本）。`PlayerOverlayAttemptRecord.cs` と `PlayerOverlayStartupObserver.cs` は §7 の決定のとおり分けない。
- **反証の確認（B の session の観測）:** 修正の前の誤りと F1 の 2 つの差し替えを同時に当てた作業木（commit しない）で `PlayHostBindingTests` を流し、新しいテスト 4 件だけが赤（21 件中 17 Passed）。当てた物: `PlayerOverlayLaunch` の子の環境を接頭辞なしの `BuildEnvironment`（製品の接頭辞）に、`CollectFacts` の `PlayAs(declaration, host)` を `PlayAs(declaration)` に、transaction の `WithOverlay(overlay, facts.Host)` を `WithOverlay(overlay)` に、複製の準備の map を製品の登録に。元に戻してから commit した。
- **検査（B の session の観測。判定の入力にしない）:** T1 は implementation head `1c4cfdaf` を commit した後に、40 class の filter（足したテストは既存の class の中）で取り、786 件全て Passed・自然終了・compile error 0。contract-audit はエラー 0・警告 0、docs-audit はエラー 0・警告 7（この HANDOFF の §7・§8 が埋まった harvest の催促が 1 件増えた）。原記録はローカル（B の scratchpad の `t1-<head>`。head の SHA を置いた file を同じ場所に置いた）。

### F1 への決定記録（独立レビュー 2 巡目へ渡す）

- **結論:** 採用。別の登録で製品の入口を通すテストを足し、AC3 の Play の判定入力と Player の子 process の要求を、関数単位でなく製品の経路で観測する。AC3 の読みは変えない（Phase A は再開しない）。
- **Play の判定入力:** `PlayEntryInterceptor.CollectFacts` を、batch の除外と Editor の Scene の読取（製品の口）と、Scene を受ける本体 `CollectFacts(access, validate, pinned, openScenes, loadedScenes)` に分けた。製品の口は本体へ渡すだけで、batch と Test Runner の Scene の除外が登録より先なのは変わらない。テスト `PlayHostBindingTests.AlternateHost_PressFacts_AreCollectedWithItsRegistration` は別の登録の読取器で本体を通し、Source の判定入力の名前が別の登録の接頭辞・表現だけで作られることを見る。
- **子 process の要求:** テスト `AlternateHost_PlayerLaunch_RequestsItsExecutableAndPrefixOnly` は `PlayerOverlayLaunch.ProductPorts(別の登録)` の実行 file・接頭辞・記録先の口をそのまま使い、上流の段だけを fake にして `PlayerOverlayLaunch.Run` を動かし、`StartProcess` の spy で実行 file 名と子の環境の名前（継承した旧い値の除去を含む）を見る。
- **同じ根の 2 か所:** 押下の途中の上書きの環境と複製の map も、押下の登録を使うよう直し、テスト `AlternateHost_LocalEditsPlay_PlacesTheOverlayKeysWithItsPrefix` と `AlternateHost_SnapshotPreparation_UsesItsMap` を足した。
- **理由:** 製品の登録が 1 つの間は、製品の登録を読み直しても実行時の差が出ない。凍結した AC3 は別の値を製品の入口に通して旧値の残留を拒むことを求めるので、証拠をテストで持つ。F1 が挙げた 2 つの差し替え（`PlayerOverlayLaunch` の子の環境を製品の接頭辞に、`CollectFacts` の `PlayAs(declaration, host)` を `PlayAs(declaration)` に）は、どちらも上のテストを赤にすることを確かめた。

### 動作確認の取り直し 3（2026-12-17、B 差し戻し 3 の後）

- 対象 head `1c4cfdaf`。実行担当は B 以外のローカル担当（前回と同じ別 session）。コマンド `pwsh tools/s5a-play-record.ps1 -RunId s5b-oc4 -Commit 1c4cfdafb8fdbc6e39112dc53dc6ef53f31004f6 -CheckHostEntry`。checkout E を対象 head へ切り替え、Editor 6000.6.9f1 を 1 回起動。driver の exit 0、case-end の base ok、Editor は signal・終了コード 0・強制なし、checkout の復元一致。原記録は driver の checkout の `TestResults/scenario/s5a/s5b-oc4/`（ローカル、未保存）。
- R1: 期待との差なし。reload の後に record は `NotEntered`・`observing=false`・`enteredPlayTime=0`（spring-full / Source）、無関係な Error の後も不変（errors=0）。
- R2 と接続確認: 期待との差なし。保存値の元 `|`、初期値 `all-full|Built`、窓の callback の後 `spring-full|Source`。`RequestVerify` の戻り `reason=<none>`、ledger 空。spy は配りの前から `calls=spring-full;|reserved=False|ledger=`（呼出し 1 回、ledger 不変）、配りの後も同じ。Play 前の保存値 `spring-full|Source`。log に `state=EnteredPlay … errors=0 exceptions=0`（policy spring-full / Source、keys=2）、Play 中の record は observing true・isPlaying true、policy は保存値と一致。Exit の後 observing false・isPlaying false。Play 設定 `True|1`、入口の保存値 `|` に戻った。
- 観測の注記（差ではない）: 前回と同じく、配りを呼ぶ前に予約の delayCall が走っていた。

### 未実行

- なし（全回帰ゲートは §7 で通過）。

## 7. 発見 C・判定 C

- 発見 C（1 回目、2026-12-17）: implementation head `a3b5ae05`（base `2d0a6ad7`）の完全 diff を、凍結した §2〜§5 と照合した。担当は B・動作確認に関わっていない別 session。独立レビューの所見は見ていない。Unity は使っていない（静的）。`pwsh tools/contract-audit.ps1` は errors 0・warnings 0。誤った実装の patch は凍結していないので、読む言明はない。経過と根拠の行は PR のコメントに置く。
  - 構造の適合: 新規の機構 7 本・host 2 本の配置、namespace、asmdef の参照なし、Framework → Game の型依存なし、一時の friend の利用が二定数だけ（OneStarMaker.Editor の internal で差分が使うのは `RuntimeLogMarkers` だけ。`AssetDependencySnapshotBuilder` 等は別 assembly の既存 friend）、Runtime の friend の増加なし、旧 menu の撤去と Build の menu の保持は計画どおり。受理・寿命・Player の単一監視・Verify の予約・ledger の世代は §3.1〜§3.3 と食い違いを見つけなかった。
  - **C-1（阻害。違反根拠: §3「受理と終了」の「受理した操作にはその値を渡す」、AC3、N3）:** 受理した押下の途中で、押下の facts の登録（`facts.Host`）ではなく製品の登録（`PlayHostAccess.Default`）を読み直す消費先が 2 つ残る。(a) `PlayEntryOverlay.cs` 151–155 行の `PlayEntryOverlayResult.Environment` が host を受けない `PurposeLaunchSettings.EnvironmentName` で上書きの key（path・identity・単位の組）の環境変数名を作り、`PlayEntryDecision.cs` 168 行で `facts.Host` の接頭辞の値に連結される。(b) `PlayEntryInterceptor.cs` 55 行の `PrepareSnapshot` が `RequireDefault()` の map で要求する Scene を決める（同じ押下の `RunOverlay` は `facts.Host` の map を読む）。順序: 接頭辞と map を変えた別の登録を読取器に渡して `CollectFacts(access, …)` → 経路 Built + local edits で上書きがある → 計画の環境に製品の接頭辞の上書きの key が入り（別の登録の接頭辞の競合検査とも食い違う）、Built + open scenes では製品の map で複製の要求を決める。製品（登録 1 つ）では両者が同じ物なので実行時の差は出ないが、AC3 の別の値の検証がこの 2 つの消費先を通らず、旧値の残留を示せない。修正先は B 適応（契約・責務配置は変えない）: 上書きの環境は押下の登録の接頭辞で作り、複製の準備は押下の登録の map を使う。`PlayHostBindingTests` に、別の登録で local edits の環境変数名と複製の準備の map を見る対照を足す。
  - **N-1（非阻害。配置の決定）:** `PlayEntryWindow.cs` が 277 → 434 行（+56%。§3 の見込みは +5〜25）。増分の大半は Verify の予約（`PlayEntryVerifyReservation`・`PlayEntryVerifyPorts`。予約の状態と delayCall の結線）で、§3.3 の「状態判断…を別ファイルに出す」に合わない。§6 に分割・非分割の判断の記録もない。決定: B の差し戻し 3 で予約と port を同じ assembly・namespace の別 file へ出す（`PlayHostBoundaryTests` の機構の列挙に足す）。`PlayerOverlayAttemptRecord.cs`（148 → 233、+57%）と `PlayerOverlayStartupObserver.cs`（270 → 369、+36%）は、増分が同じ責務（記録の読みと pump の本体）なので非分割とする。
  - 後続スライスの入力（S5-d）: host を省いた互換の口（`PurposeLaunchSettings.EnvironmentName(key)`、`ContentOriginSettings.LocalPublishOriginId` 等）は製品の登録へ委ねている。Framework へ移す時に、操作の値を渡す口へ寄せて省ける口を整理する。
  - 未確認: `CollectFacts` を別の登録で実際に通すこと（Unity の Scene の状態が要る）は静的に読んだだけ。
- 発見 C（2 回目、2026-12-17。修正差分の確認）: `a3b5ae05..1c4cfdaf` の製品とテストの差分だけを読んだ（静的。Unity は不使用）。前回と同じ別 session で、独立レビューの所見は見ていない。`pwsh tools/contract-audit.ps1` は errors 0・warnings 0。**阻害の指摘なし。**
  - C-1 は解消: 上書きの環境変数名は `PlayEntryOverlayResult.EnvironmentFor(host)` で作り、`PlayEntryTransaction.RunOverlay` が押下の `facts.Host` を渡す。複製の準備は新しい port `PrepareSnapshotFor(facts)` → `PlayEntryInterceptor.PrepareSnapshot(facts, …)` が `facts.Host` の map を読む（facts が無い時だけ製品の登録）。`AlternateHost_LocalEditsPlay_PlacesTheOverlayKeysWithItsPrefix` は transaction の押下 → tick → Proceed を通して、準備の登録と置いた全ての key の接頭辞を見る。`AlternateHost_SnapshotPreparation_UsesItsMap` は製品の口が別の登録の map を読むことを見る。
  - N-1 は解消: `PlayEntryVerifyReservation`・`PlayEntryVerifyPorts` を `PlayEntryVerifyReservation.cs` へ移した。窓から消した行と新しい file の本体は、字下げと file の枠（`#nullable enable`・using・namespace）を除いて一致する（挙動の変更なし）。`PlayHostBoundaryTests` の機構の列挙は 44 本。
  - 他の修正差分（`CollectFacts` を Scene の列を受ける本体に分けた所と、その別の登録のテスト）は、batch の除外を登録の読取より先に置く順と、返す facts の欄を変えていない。
- 判定 C（2026-12-17）: **GO。** GO 候補 head は implementation head `1c4cfdaf`（base `2d0a6ad7`）。担当は実装・発見 C・独立レビュー・動作確認に関わっていない新しい session（Claude Opus 5.5）で、実行担当と判断担当を兼ねた。誤った実装の patch は凍結していない（§5）。evidence bundle は Artifact Storage に evidence stage で固定（ローカル固定済み（未昇格））。取得案内は引渡し先の `judge-c-evidence.md`。中身は完全 diff、T0、下の 2 run、T3 の原記録の全体、source と XML の突合。
  - 開始の照合: 渡された commit `a17aef7b` と HEAD が一致し clean、implementation head は HEAD の祖先で差分は HANDOFF だけ、PR の状態ブロックと一致。PR の新着は外部実装レビューの `1c4cfdaf` の確認（2026-12-17T00:23:52Z、阻害なし）だけ。
  - T0: `pwsh tools/contract-audit.ps1` errors 0・warnings 0、`pwsh tools/docs-audit.ps1` errors 0（警告 7 は handoff の harvest の催促）。
  - 限定 run（凍結コマンド 1 回）: `pwsh tools/run-tests.ps1 -WithGraphics -Filter 'SampleGame.Tests.Editor.Build;OneStarMaker.Tests.Editor.Build'` を `watch-unity-run.ps1` 越しに。Unity は自然終了（強制なし）、compile error 0。XML は total 1562・passed 1528・failed 34・inconclusive 0・skipped 0。step は `failed`・exit 1（理由は失敗した test と、それに伴う Unity の終了コード 2）。
  - 対象集合: 2 つの namespace の source の test method 1155 本は全て XML に case がある（`TestName`・`TestCaseSource` の 15 本は名前の grep で確認）。AC5 で置換した `Menus_ExistOncePerDeclaration` は XML に無い。受け入れ条件の表の class は全件 Passed: PlayHostAccessTests 14、PlayHostBindingTests 21、PlayHostMenuTests 5、PlayHostBoundaryTests 2、PurposeLaunchSettingsTests 18、PlayEntryTransactionTests 36、ContentDeliveryPlayBridgeTests 13、SampleGameContentBatchTests 18、PublishedDirectoryReceiveTests 11、SampleGameBootstrapContentComposerTests 5、PlayEntryRecordTests 32。
  - 失敗 34 件の読み（既知の失敗の受容、flow.md の 4 条件）: (a) 33 件は `[Explicit]` の scenario の段の test で、自分の前提の検査で落ちた。PlayerKindEndToEndTests 13 件は `Set S41_RUN_ID …`（同 file 361 行）、PlayerOverlayEndToEndTests 19 件は `Set S42_RUN_ID …`（886 行）、OverlayFromLocalEditsR8Tests.R8_PartialCheckout_PlansBuildsAndPlaysLikeR4 は準備の package `TestResults/s34a-r8-package/base.json` の不在（96 行）。3 つの file は base..head の差分に無く、製品の code に届く前の検査で、head に依らない実行条件（env と準備物の不在）で落ちる。受け入れ条件・常時契約の不成立ではない。凍結した filter が部分一致で `[Explicit]` を拾うことは Harness README「読み違えやすい結果」の既知の挙動で、§6 の未実行にも予告がある。(b) `ContentUnitReleaseTests.Run_OriginRootUnderTheWorkspace_IsRejectedAndKeepsTheHead("unit")` は test の Snapshot が読む path が 260 文字（Unity 同梱 Mono の上限）で `DirectoryNotFoundException`。path は checkout の root（99 文字）に依り、test が動的に作る path は path 予算の保証の外（Harness README）。`Units/` の test は差分に無い。同じ head の検証用 checkout E（root 33 文字）で同じ class を 1 回流し、19 件全て Passed・step passed・自然終了、run の後の E は clean。以上から 34 件を受容し、このスライスの欠陥ではないと読む。
  - T3（AC6・AC5 の接続確認）: 動作確認の取り直し 3（`s5b-oc4`）の原記録を判定の入力にした。対象 head が GO 候補 head と同じで、B 以外の実行担当が取った生の観測なので再実行しない（phases-and-handoff「動作確認（Phase B の後）」の判定 C との関係）。原記録を §5 の期待と直接比べた: R1 は script reload の後 `NotEntered`・observing false・enteredPlayTime 0、無関係な Error の後も record は同じ bytes。R2 は reload 有効（log に `Reloading assemblies for play mode.`）で初期値 `all-full|Built` の読戻し、窓の callback の後 `spring-full|Source`、`RequestVerify` の理由なし・ledger 空、spy は Unity の配りの呼出しの前から `calls=spring-full;`（1 回）・予約解除、配りの後も同じ、Play 前の保存値 `spring-full|Source`、`EnteredPlay`・observing true・record の policy `spring-full|Source`（keys=2、errors 0・exceptions 0）、Exit の後 observing false、Play 設定 `True|1`・入口の保存値 `|` に復元。Editor は signal・終了コード 0・強制なし、checkout の復元一致。log の `Exception` の語は stack の型の名前と、終了時の Pipeline の破棄だけ。
  - 独立レビューの入力の読み: 「`-CheckHostEntry` が内部 API で積まれた delayCall を全部走らせる」は、`s5b-oc4` で配りの前に予約が既に解けていたので、AC5 の到達は Unity 自身の delayCall による観測と読む。R2-1（Built 系の競合検査の key 名の別登録の対照なし）は AC3 の経路ごとの列挙を求めておらず、上書きの key の接頭辞は `AlternateHost_LocalEditsPlay_PlacesTheOverlayKeysWithItsPrefix` が見るので阻害にしない（S5-d の入力のまま）。
  - 後続の入力（阻害しない）: 判定の起点 filter を namespace の部分一致で書くと `[Explicit]` の scenario の段を拾い、毎回 33 件の失敗の読みが要る。後続の計画は判定 filter から `[Explicit]` の段を外す形で凍結する（検証の層の program の入力）。
  - 判定必須のうち未実行: なし。誤った実装の patch の run は凍結なし。
- 全回帰ゲート（2026-12-17）: **通過（1c4cfdaf）。** 実行担当は判定 C の session。checkout は検証用 checkout E（`osm-v\s5a-E`、root 33 文字。この worktree の root 99 文字では判定 C の限定 run で 260 文字の path に当たったため）を記録 commit `5f7633d6`（implementation head からの差分は HANDOFF だけ）に合わせて使った。コマンドは `pwsh tools/Harness/watch-unity-run.ps1 -WithGraphics`（runner は空 filter の `pwsh tools/run-tests.ps1 -WithGraphics`）を 1 回。step は `status=passed`・`exitCode=0`、filter 空・withGraphics true、Unity は自然終了（終了コード 0、見張りの停止なし・`forcedStop` false）。XML は root `Passed`、total 4423・passed 4366・failed 0・inconclusive 0・skipped 57（skip は全て `[Explicit]` の test）、compile error 0。受容した失敗なし。所要 48 分 47 秒（01:14:02Z〜02:02:49Z）。run の後の checkout E は clean。XML・log・step.json と見張りの記録は Evidence としてローカル固定済み（未昇格）、取得案内は引渡し先の `full-regression-gate-evidence.md`（判定 C・C' の bundle には入れていない）。

## 8. C' と D

- 独立レビュー: 1 巡目完了（head a3b5ae05、阻害 1・後続 8）。新しい session（Claude Opus 5.5）が blind bundle（取得案内は §0 の引渡し先、所見を含まない）と固定 head の code だけを読んだ。実装と同じ系列で、共通の盲点がありうる。送信側の fetch は通ったが、受信側の fetch は `unconfirmed` で、残った download.zip の packageSha256・manifestSha256・15 file の hash を照合して読んだ。所見の全文は取得案内と同じ引渡し先の `cprime-r1-findings.md`。
  - F1（阻害、AC3）: 別の登録で、製品の入口を通した Play の判定入力と、Player の子 process の要求を spy で比べるテストが無い。CollectFacts は batch 実行で登録を読む前に返る。`PlayerOverlayLaunch.cs:275` を製品の接頭辞に、`PlayEntryInterceptor.cs:367` の `PlayAs(declaration, host)` を `PlayAs(declaration)` に替えても、どのテストも赤にならない。読んだ範囲の製品は正しく登録を渡しており、足りないのは証拠。
  - 後続・判定 C への入力 8 件: T1 の run が head の commit より前で head を示せない（判定 C の限定 run で閉じる）／壊れた観測先を回復する口が無い（S5-c）／`-CheckHostEntry` は内部 API で積まれた delayCall を全部走らせる（判定 C の読み）／friend の機械検査は Editor/Build の中だけ（手で全体を照合済み）／Verify の bridge 直前の再確認は同じ domain で常に同じ答え（S5-d）／未採用で Delivery の Use For Next Play が理由を出す・非 Ready の窓が既定値を空で保存しうる／欄の欠落だけの破損の形がテストに無い／非 Ready の実 Play は未観測（F1 と同根）。
  - 2 巡目完了（head 1c4cfdaf、前巡の head a3b5ae05 からの修正差分。阻害 0・後続 1）。同じ session が、F1 への決定記録・修正差分・完全 diff・新 head の T0 と T1 を入れた 2 巡目の blind bundle（取得案内は引渡し先の `cprime-blind-bundle-r2.md`）を読んだ。受信側の fetch は今回も `unconfirmed` で、zip の hash を照合して読んだ。所見の全文は `cprime-r2-findings.md`。
    - F1 は解消（別の登録で製品の口を通す 4 テストが、前巡の 2 つの差し替えを赤にすると読んだ。code を読んだ判断）。前巡の後続の入力 1（T1 の head）は、head の commit の 11 秒後に始まった run で閉じた。
    - R2-1（後続、阻害しない）: 別の登録で本体を通すテストは Source の経路だけを比べ、Built 系の競合検査に渡す key の名前は見ていない。今の code は押下の登録を渡している。判定 C の読みか S5-d の入力。前巡の入力 2〜8 は残る。
- 証拠の監査: **PASS**（阻害なし、2026-12-17）。独立レビューと同じ session（Claude Opus 5.5。実装・判定 C に関わっていない。実装と同じ系列で、共通の盲点がありうる）が、1・2 巡目の blind bundle に判定 C の evidence bundle（結論を含まない）を加えて読んだ。fetch は sandbox の外でも `unconfirmed` で、zip と 115 file の hash を照合して読んだ。所見の全文は引渡し先の `cprime-audit-findings.md`。
  - 限定 run: Unity は自然終了（exit 2 は failed test による）、source と XML の漏れ 0（取り直した突合。parameterized の 15 件は XML に在る）、受け入れ条件の名指しの test は全件 Passed。failed 34 件は受容の条件 1〜3 を生の記録から満たす（Explicit の 33 件は製品の code の前の前提の検査、`ContentUnitReleaseTests` の 1 件は root の長さによる 260 文字で、短い root の checkout E で 19/19）。条件 4 は blind のため判定 C の記録が前提。
  - T3: R1・R2・`-CheckHostEntry` の各項目は §5 の期待どおり。spy の呼出しは明示の配りより前に記録済みで、delayCall が自然に走ったと読む（予約の中の同期の呼出しと区別する記録は無い）。
  - 後続への入力: 凍結した判定 filter が Explicit を拾い「全件 Passed」を凍結のままでは満たせない形だった／path 予算が test の作る `TestResults/` 下の path を覆わない／`-CheckHostEntry` に予約の直後の spy の読みを足す／元の選択の空文字が未設定と区別されず書き戻される。
- 判定 C と証拠の監査の突き合わせ（2026-12-17、進行役）: 結論は GO と PASS で一致。限定 run の受容 34 件の分類と理由は両者で同じ。監査が前提にした条件 4 は、判定 C の記録が (a) Explicit の 33 件を Harness README「読み違えやすい結果」の既知の挙動と、検証の層の program への後続の入力に、(b) 260 文字の 1 件を Harness README の path 予算の保証の外（test が動的に作る path）に結んでおり、満たす。T3 の読み（自然な delayCall による到達）も一致。食い違いなし。両者の後続の入力（判定 filter の Explicit、path 予算の範囲）は同じ課題を指しており、Phase D で program へ送る。
- D の保存・引渡し（2026-12-17、進行役）: 採用した Evidence は全て Artifact Storage にローカル固定済み（未昇格）。C' の blind bundle 2 本（独立レビュー 1・2 巡目）、判定 C の evidence bundle（115 file）、全回帰ゲートの Evidence（8 file）。取得案内 4 つと C' の所見 3 つ（1・2 巡目・監査）、B の最終 T1 の写しは git 管理外の引渡し先 `artifacts/handoff-guides/s5-b-host-seam/` にある。送信側の fetch と hash の照合は各担当が確かめた。C' の受信側の fetch は 3 回とも `unconfirmed` で、残った zip の hash を照合して読んだ（原因は未調査）。動作確認の原記録（s5b-oc1〜oc4）は oc4 だけを判定 C の bundle に収めた。oc1〜oc3 は差し戻し前の head の観測で、ローカルの worktree にだけある。`evidence schedule status` は passed。
- #265 との README の重なり: #265 は未マージの draft のまま。S5-b の README の変更は「試す」1・3 と機能の表の Play の行で、#265 の UpdateSystem の行と別の行。develop へのマージに conflict はない。#265 の側が後で rebase する時に解消する。
- harvest: 35 章「Play の入口の host 登録（S5-b）」、04 章 §4.8 の接頭辞、program §5 の S5-b の行と §8「S5-b から移送した未確認」、docs/README.md の S5-b の項。全回帰ゲートの通過（1c4cfdaf）からの差分は文書と HANDOFF だけで、全 EditMode の実行の入力に届かない。
- task 終了・後始末: マージの後に行う（この HANDOFF は harvest の後に削除する）。
