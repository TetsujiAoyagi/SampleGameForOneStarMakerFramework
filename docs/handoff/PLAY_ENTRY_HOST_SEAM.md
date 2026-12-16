# S5-b　Play 入口の host 登録

## 0. 引継ぎ票

- type: slice
- status: Phase A revision 1 A3 統合案（外部計画レビュー前）、未凍結
- branch: codex/s5-b-host-seam
- implementation base commit: 2d0a6ad7fb9ded601cf39ae5fca35ce4d79f2c9f
- implementation head commit: 未固定
- risk: high（上位の normal 想定に対し、ログ定数の内部可視性と reload 後の監視先を扱うため）
- owner: root。期限は 2027-02-28 または Phase D。harvest 先は Architecture 35・04・18 章、README「試す」。
- 次は Phase A 主担当が外部計画レビューを反映。全節を読む。GitHub と git のみ。凍結承認、対象 revision と B への票が揃うまで実装禁止。
- Phase A snapshot（A→B/C）、B result（B→C）、evidence（C→監査）、blind bundle（進行役→C'）と各取得案内は未生成。証拠の取得はローカル担当。C' には固定した blind 入力だけを渡す。A3 後の決定記録は PR 上の別記録、未開始。
- task は s5-b-host-seam。Cloud の start は store-root-unavailable。対応する Windows 側で start/status を確認してから証拠を扱う。

## 1. 目的と入力（A0）

- 目的: Editor の Play 入口を別のゲームでも使えるよう、ゲーム固有の宣言や設定を一度定めれば、同じ選択から従来どおりに起動・取得・検証でき、宣言ごとのメニューを保守せずに済むようにする。
- 利用者: ゲームの起動条件を定義する開発者と、Unity Editor で宣言を選んで遊ぶ・検証する開発者。

[上位計画](EDITOR_WORKFLOW_PROGRAM.md) §5 G3 前半。問いは SampleGame 内で機構が host 型を知らず一登録で動き、固定メニューの吸収以外は挙動を保てるか。S5-a #298 と #260 は develop に反映済み。A1 で open PR #264・265・276・281・282・296・300 の変更ファイルを照合。製品の重複なし。#265 は harvest 先 README.md が重なるため D の前に調整。B 前にも照合し、同じファイルに触れる先行スライス（#265 を含む）の D まで B を待つ。

現況は SampleGame/DependOnAll/Editor/Build の C# 45 本、10,484 行。SampleGame* 7 本、SeasonSceneTagPolicy、Bs4FixtureComposer を除く 36 本が対象。登録前に購読が動き得る。Runtime の起動ログと Editor の判定は同じ文字列を別々に持ち、Runtime internal は SampleGame Editor に見えない。新しい公開 API・asmdef 参照・Framework から Game への型依存を作らない。既存の所有者・寿命、明示設定、保存形式を守る。未決事項はなし。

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
- PlayerInputFiles 177、PlayerOverlayLaunch 450、PlayerOverlayStartupObserver 270、PlayerCompatibility 162、PlayerBuildProjectMutation 164（各 +0〜12）。PlayableStartScene と meta、ArtifactsRootOf、SampleGame.exe、Player 用 SpringFull、子環境の除去・注入、last attempt の場所、BS4 の Resources・StreamingAssets と marker は登録の Player 設定。ファイル列挙・照合・自己所有確認は規約。実行中の監視は下記の開始時の場所を維持。PlayerOverlayAttemptRecord 148 と PlayEntryOverlay 269 は注釈・具象型 cref の整理のみ（±2）。
- ContentOriginSettings 121、ContentDeliveryWindow 221（各 +8）。samplegame-local-publish、samplegame-lan、transport root、bs4-spring-full、Full と案内の変数名は登録。保存値優先。Windows target と schema は現行の対応形式として規約に固定。cache の既定解決も維持。
- AppInitializer 471（±2）と PurposeLaunchSettings 157（±10）は既存 friend 経由で SampleGame 側の新規 internal LaunchDefaults 0→15 の config path と prefix を共有し Editor は登録経由。Full→空、Whitebox→同名と未知値の扱いも host 関数。ContentDeliveryPlayBridge 293（±15）と新規 LaunchKeys 0→45 に runtimeMode、firstScene、sceneVariant、installed pair、buildIdentity、representation、unit の cache/set/index/budget/両 origin、directoryPath を集約。snapshot と overlay は既存 Framework 定数を参照。環境名変換を一本化し、コマンドライン検査、app-config.json の下層検査、ledger の書込・復元、Player で共用。
- PlayEntryRecord 676（±2）の intake と resolution は Runtime Bootstrap の EditorPlaySnapshotIntake.LogPrefix と AbstractApplicationInitializer 1552（+1、3 出力箇所を置換）の internal const を正本にする。OneStarMaker.Editor に internal の定数転送 0→12 を置き AssemblyInfo 5（+1）で SampleGame.DependOnAll.Editor に friend を追加する。可視性は Editor 内部全体に広がる。利用はこの二定数だけに限り、差分で他の新規 internal 参照を拒む。公開 API 化や反射を避け、既存 Runtime → Editor の friend 経由で単一定義を保つための一時措置。Runtime の friend は増やさない。S5-d で撤去。path 正規化の写しも S5-d で同じ assembly に移して解消。
- 保存キーは変更・移行なし。EditorUserSettings の OSM.PlayEntry.{RunPurpose,Route}、SessionState の OSM.PlayEntry.{Record.v1,SaveAssetsResponse.v1,WindowOpened}、OSM.ContentAcquire.{Outcomes.v1,RequestWait.v1}、OSM.ContentRetention.IdleReclaimTried.v1、OSM.ContentDelivery.PlayBridge.v1、UserSettings/OSMContent の Delivery、Origin、Pin、BaseSelection、AcquireRequest と AcquireRequest.processing の各 JSON は機構の規約。host 値が入る欄だけ登録を参照し自動上書きしない。

### 受理と終了

6 つの InitializeOnLoad の購読は維持。Interceptor の新規押下、AcquireLauncher の開始、AcquireRequests の claim 前、RetentionHost の新規回収、Delivery の設定適用、Player 起動、両窓と toolbar の新規操作で同じ読取を使う。未採用なら何もせず、未準備・不正なら開始せず Play を止め理由を返す。読み取り表示は無効状態を表示し、依頼は消さない。受理点は既存 transaction・依頼・ledger が所有を取る時。受理した操作にはその値を渡す。再入場、取消、log 購読、beforeAssemblyReload、CloseInterruptedWait、ResumeAwaitingPlay、bridge の世代照合・復元、PlayerOverlayStartupObserver の終了は新規操作の guard の外。購読と予約は domain 当たり一つ、Play ごとに積まない。

- static 入口は既定の読取器を internal 関数に渡すだけにし、状態・値・副作用の port を差し替えて同じ分岐を通す。受理時の宣言 ID と値を取得完了まで固定。保存選択の変化や宣言消失で別宣言へ継続せず、再解決不能なら理由付きで閉じる。AcquireRequests は既存待機を回収してから未処理ファイルの Move 前で判定する。保持の idle フラグも開始前に消費しない。
- ExitingEditMode は新規押下か既存 transaction の再入かを先に区別する。EnteredPlayMode の OpenOncePerSession は Ready かつ今回の対象押下に限る。EnteredEditMode の記録・保持更新は当該操作を所有する時だけ。古い終了済み record の存在を受理とみなさない。未採用の一周で窓、既存設定・record への書込は 0。テストランナーの既存除外は維持。
- Player の last-attempt.json は従来のまま。新規 PlayerObservationLocation（0→60、Editor 内部）を監視側が所有。製品の Pending 書込成功時に正規化済みの記録先・pid・launchedUtcTicks を SessionState の OSM.PlayerOverlay.Pending.v1 に保存してから Begin。reload 後は登録より先にこれを読み、同じ世代だけを観測する。終端・置換時に該当世代だけ消す。読取不能を別 root の成功にせず診断。Editor 再起動でセッション情報が消えた場合は既存の登録 root から Pending を再開し、同じ情報を保持する。登録が未準備なら準備後に再試行。Editor 自体を閉じた間の host 移転は保証しない。

ContentAcquireRequests 377（+5）、PlayEntryTransaction 502（+0〜10）は既存境界に委譲を置く。大きな既存型は値の取得元・呼出しのみ変更し、状態判断、合成、DTO、キー、結線を別ファイルに出す。50% 超の AssemblyInfo は属性のみで分割しない。新規テストは状態・結線・menu 別に各 0→150〜250 行。Unity C# は #nullable enable、record 禁止、Unity 偽 null と path 予算を守り、待ちは信号か注入時計。asmdef・SceneState・資産所有・Update 順序・公開 logger を変えない。

## 4. 受け入れ条件

| ID | 条件 | 観測と EditMode の証拠（新規は予定名） |
|---|---|---|
| AC1 N1 P1 | PlayHostAccessTests.FourStates | 未採用は介入・書込 0、初回 factory 再入と不正は理由付き拒否、起動・取得・claim・掃除 0。正常だけ 1 回開始。未採用で通常 Play を一周して窓・書込 0。例外で既定 Play に落ちれば失敗 |
| AC2 N2 P1 | PlayHostAccessTests.FinishAfterStateLoss と既存 PlayEntryTransactionTests、ContentDeliveryPlayBridgeTests | 受理後に各非 Ready 状態へ。取消・lease 解放・record 終端は各所有分を一度、遅い旧 callback は新 ledger に作用 0。reload 有無を模した再購読・連続押下でも同じ。Player は A で Pending→static 消失→非 Ready または root B でも A を観測し B を変更しない。旧 pid・時刻の結果を新世代に書かない |
| AC3 N3 P1 | PlayHostBindingTests.AlternateHost と構造検査 | 既定と一覧順を変え、別名・初回 Scene・map・表現・prefix・config・origin・root・exe・overlay 関数に差し替える。追加宣言で Play・取得・Verify を通し、実際の判定入力、build 引数、受領、子 process 要求と監視先を spy で比較。旧値の残留、未知名の成功を拒む |
| AC4 N3 P1 | PlayHostBindingTests.WireCompatibility と既存 SampleGameContentBatchTests、PublishedDirectoryReceiveTests、SampleGameBootstrapContentComposerTests、PlayEntryRecordTests | 旧 JSON の成功・失敗と不正 digest、合成の衝突、保存設定と環境復元、ログの一致・不一致を検査。旧形式は base から独立に転記し新 DTO 同士の往復だけにしない |
| AC5 N1 N3 P2 | PlayHostMenuTests.SelectedPurpose と PurposeLaunchSettingsTests | 全 6 宣言と追加宣言で Source と Verify の選択値、通常・回復の到達先、二重押下・選択変更・busy の拒否を確認。旧属性 0、Build 保持。既存 Menus_ExistOncePerDeclaration の 2 ケースだけ旧契約のため置換（224 行、±15）。menu 差分を独立して示す |
| AC6 N2 P1 | §5 R1・R2 | reload 後の押下を閉じ、実 Play の観測を取り落とさない |

構造検査は新規 PlayHostBoundaryTests（0→100）。上記 36 本と追加機構を全列挙し、host 除外を明記した許可リスト以外の全 .cs を対象に host 型名（コメント・別名含む）、宣言名・固定 path・prefix・origin・exe と旧 menu 呼出しを検索。namespace 自体は許す。直接参照 0 に加え、§3 各行を差分で追い、反射・文字列合成・機構を除外側へ逃がす変更も不合格。既存テストは AC5 以外変更なし。

## 5. 検証と停止

- T0 は pwsh tools/contract-audit.ps1 と pwsh tools/docs-audit.ps1。Windows、ProjectVersion 指定の Unity、Editor を閉じて runner を使用。B の T1 起点は PlayHost、PurposeLaunchSettingsTests、PlayEntryTransactionTests と変更 member の参照元。判定 C は別 session がレビュー収束後の固定 head で pwsh tools/run-tests.ps1 -WithGraphics -Filter 'SampleGame.Tests.Editor.Build;OneStarMaker.Tests.Editor.Build' を 1 回。対象 Build フォルダの既存全件（AC5 置換を除く）と新規全件を source と XML で突合し全件 Passed、step 成功・終了確認。誤実装 patch は使わない。差替え・失敗注入で観測する。
- 動作確認は B 完了 head、判定 C は GO 候補 head。各ローカル実行担当が pwsh tools/s5a-play-record.ps1 -RunId <一意な英数字> -Commit <SHA> を実行。既存 Scenario の専用 E で R1 は reload 無効設定の合成 Planned を script reload 後 NotEntered・観測終了、後続 Error で不変。R2 は reload 有効、spring-full Source で実際に入場し EnteredPlay、終了後観測なし、設定復元。R1 は実入場の証明には使わない。通常の reload 無効連続操作は AC2 で担保。S5-a で成立した経路。失敗時は基盤と製品を切り分け、観測不能なら未検証で停止。
- 高コスト証拠なし（新規 build・LAN・実機行列なし）。照合 script なし。判定担当が XML、step、scenario の前後値・log・終了記録を上の期待と直接比較し、head とともに保存。C' は同じ原記録を blind bundle で読む。全回帰は監査・外部実装レビュー収束後、最終 head で空 filter の pwsh tools/run-tests.ps1 -WithGraphics を 1 回。failed / inconclusive 0、runner と終了は flow のゲートに従う。
- 全 AC 成立かつ常時契約違反なしで GO、反例は NO-GO。契約・寿命・依存を変えるなら A 再開。分割しない。固定メニューも宣言の別定義で、残すと一登録の問いに答えられない。表示刷新や新経路は別の問い。

## 5.1. A2 と A3

主担当と独立 3 件は GPT-6 Codex の別 session。互いの所見を渡していない。同系列のため共通の盲点があり得る。B・判定 C・C' は別 session、C' はここに未関与の担当を予約する。固定 base は §0。入力の SHA-256 は以下。

| A2 | 入力 | A3 の採否と理由 |
|---|---|---|
| 目的 | 目的・利用者原文のみ 08e21d59a4008c855f95fed7a851feb16a71bc0965fc6c1c6970d9fcdd43bf92 | 採用。宣言追加だけで選択から全操作へ届く対照を AC3・5 に追加。取得中の選択変更を §3 で閉じる。再入力・メニュー生成・動的 host 探索は不要。元の目的・利用者は維持 |
| 代替構成 | A0 のみ 074406bd8c4d653daa66f7362abfe9d6e120e33183b98507f23c86ccdb506e83 | 一括検証、選択 ID と受理済み操作の分離、A 受理後に B が選ばれる反例を採用。操作だけを公開する案は値を必要とする判定・表示を host に戻すため不採用。ログの複写を一致テストだけで保つ案も上位の単一定義を満たさないため不採用 |
| 構造 | A1 固定 copy f6e3818291783ec7d86529375144bf97a8f01b111cb0eab958b98a4f651a8253 | 全件採用。監視先の reload 越しの保持、未採用の窓抑止、実入口への読取器注入、依頼の Move 境界、friend の影響と撤去、cref の検査を §3・AC1〜3 に反映 |

保留指摘なし。外部計画レビューは未実施。監視先の保持を追加したため、同じ構造担当が §0〜5 の改訂 copy（SHA-256 3d77e3ad40d68c11bb5dd81789a83449b34c75aec3fdc4d8b8cb6f2d6af51058）で修正差分を再確認。前回指摘は解消、新たな構造上の阻害なし。owner の凍結判断は未取得。

## 6. B と動作確認

未着手。

## 7. 発見 C・判定 C

- 発見 C: 未実施
- 判定 C: 未実施
- 全回帰ゲート: 未実施

## 8. C' と D

- 独立レビュー: 未実施
- 証拠の監査: 未実施
- D の保存・引渡し・task 終了・後始末: 未着手
