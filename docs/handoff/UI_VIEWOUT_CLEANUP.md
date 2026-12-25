# 退場演出の失敗後も旧画面の入力遮断と登録を外す（#334）

## 0. メタデータ

- type: slice
- status: A3（revision 2、未凍結）。revision 1 の公開実装は維持。
- branch: claude/ui-viewout-cleanup
- implementation base commit: 5249e79ec44a696f792715bf833c4345dd6f2bb2
- implementation head commit: 82fdeb3fb1b2562eb19c21b69ca6a53da42816bc
- A3 凍結記録: 2026-12-25、owner の各計画の Phase A・B 実施指示により revision 1（計画 e5f821a8c5c27951b0b656881e0cc6c953985151）を凍結。§5 の限定経路・対象集合を含む。今回の追加案はこの承認に含まれない。
- risk: high
- owner: root
- created: 2026-12-25
- expires: 2027-02-28 または当該スライスの終了時
- harvest to: Architecture §06 と UICommon の公開契約
- Phase A の凍結原本は `2f9845e168135011d4395cb9459f393da68024f1`、実装は §0 の SHA。B のテスト原本は実装担当がローカルに保全。Workflow は `store-not-migrated` のため、Phase A snapshot（C・C′）と Phase B result（C）は未保存、取得案内は未生成。利用可能になれば進行役と各原本の担当が同じ task ID で開始を確認し、保存・引渡しを行う。判定の evidence と監査用の blind bundle は各担当が後続で生成する。
- 引継ぎ票: 次は revision 2 の外部計画レビューと owner の凍結判断。§0 の実装と本票を含む commit を照合する。§2〜5 の差分を判断し、承認後に限り新しい凍結原本を作る。現時点では判定 C へ進まない。

## 1. 目的と対象外

- 目的: 退場演出が失敗しても旧画面が入力を遮ったり、次に開いた同名画面の取得や撤去を妨げたりしない。失敗は呼び出し側で診断できるようにする。
- 利用者: uGUI または UI Toolkit の画面を表示して閉じ、同じ名前で再表示するゲーム開発者とプレイヤー。
- 現況: #334。`UICommon.RemoveUIView` と `RemoveUIToolkitView` は登録ノードを取得してから `ViewOut` を待ち、その後で Blocker、登録、親子関係を外す。失敗時はその後に届かない。Director は撤去を進める。名前検索が先頭一致のため、次の同名 View を隠す。Toolkit の Blocker は Root の兄弟で、View の破棄だけでは外れない。
- 根拠: #327 §4 D、#329 §3 に加え、UICommon の追加・撤去、Toolkit の追加失敗時の巻き戻し、OnDestroy、Scene 撤去の例外経路、既存テストを確認した。前任の b5633d9a の製品ファイルと Unity 等の代替を使う .NET 試験で両方式の登録と Blocker 残留、再表示後の誤取得が出た。現 base まで当該実装に差分なし。Unity の破棄時機・入力は代替試験では未確認。
- 要求・制約: 閉じる対象の登録と付属物だけが離れ、ほかの画面の順序と寿命、既存の成功時の流れ、元の例外・取消が保たれること。公開 API と Scene 撤去の処理は維持する。
- 対象外: K2b の ViewIn 単独失敗、uGUI 全般の追加失敗、無期限の演出待機、フォーカス政策、同じ View 実体の同時多重登録。#344 の Director、#345 の観測点、#348 の Kernel は変更しない。
- 問い: 退場がどう終わっても UICommon の当該登録だけを片付け、同名の次画面まで安全に操作できるか。次に進むには両方式で後始末と失敗通知の両方が成立すること。未決事項なし。

| UC | 利用者が決めるもの | 自動決定 |
|---|---|---|
| 開く・再表示する | 開発時に画面名、View、表示層を指定。対象の識別と背面遮断の要否に使う。プレイヤーは実行時に表示を選ぶ | UICommon が表示順と遮断要素を作る |
| 閉じる | プレイヤーの退場操作またはゲームの撤去要求。開発者が与えるのは既存の所有者名だけ | 退場と後始末は同じ要求で完結。再試行操作を要求しない |

## 2. 意思決定と受け入れ境界

- I1 退場完了時に対象の登録、入力を遮る要素、UICommon への View の接続が残らない。例外・取消で await より後に届かない2経路が反例。uGUI の Blocker の Destroy は遅延するので完了時点で非活性かつ親から分離済みとする。UICommon が親の uGUI 表示も、例外・取消または View 消失時は親から外す前に非活性にする。正常終了で表示の activeSelf は書き換えない。View 本体を UICommon が破棄しない。
- I2 旧い非同期操作で新画面や別画面を外さない。検索で再取得する経路、旧 ViewIn の catch、ViewOut 中に旧登録が既に消える経路、重なる Remove を調べた。待機中に先に巻き戻す場合と、撤去後に古い追加が失敗する逆順がある。
- I3 元の ViewOut の例外を二重削除や破棄後の Root 参照で覆わない。`UIToolkitView.OnDestroy` は Root を外し null にする。未知の独立した Unity 内部障害やユーザー実装の複数の同時故障は未確認。
- S1 登録の寿命は退場の完了、同じ登録の別の退場完了、追加失敗の巻き戻しのうち最初の回収時点まで。その間に必要な入力遮断を保ち、先に回収された後は残さない。完了後に同名の別個体が取得でき、その撤去が一度だけ当該個体に届く。
- AC1（I1,I3,S1）Modal uGUI と Dialog Toolkit の双方で失敗前の登録と Blocker の存在を確認し、同期 throw、保留後に例外、取消、正常終了の4系統を判定。先行回収のない待機中は表示維持、完了後に取得なし・旧遮断要素なし・旧 View の親なし、成功なら正常、通常例外は同一インスタンス、取消は同じ token の取消。前後に置いた画面は順序と接続を維持。判定は階層と遮断要素の有効性で行い、機器入力や描画の主張をしない。
- AC2（I2,S1）両方式で失敗後に別個体を同名で開き、取得先・Blocker 1個・2回目の撤去先と呼出数を照合。旧 ViewOut は合計1回、新 ViewOut も1回。存在しない名の撤去は無作用。
- AC3（I1–I3）Toolkit の ViewIn 保留 → 退場保留 → 追加失敗 → 退場失敗、及び退場失敗 → 同名別個体を追加 → 旧追加失敗。前者では追加失敗の直後、退場が未完了の時点で既に遮断と登録が消えていることを確認。双方で元の各例外を保持し、旧登録はなく新規登録を消さない。ViewOut 待機中に View を破棄してから例外を返す場合も両方式で確認。uGUI は GameObject ごとの破棄と UIView コンポーネントだけの破棄を区別し、後者は撤去開始前にコンポーネントだけを破棄した場合も含め、旧 GameObject の activeSelf が false で UICommon に子が残らないこと。撤去中に既に別の親へ移った表示の状態・所属は変更しない。別の撤去も重ね、別親の兄弟順も変わらないことを確認する。さらに旧 Modal の ViewOut 保留中に UIView だけを破棄し、同じ GameObject に別の UIView を付け同名で追加してから旧退場を失敗させる。新しい表示は activeSelf が true のまま直下にあり、取得先が新しい個体で、新 Blocker だけが残ることを確認する。Unity の偽 null が返るだけで登録なしと判定せず、同名再表示の取得で観測する。
- AC4（I1–I3）追加の途中、uGUI の挿入後の GetUILayer と Toolkit の OnRootCreated から、公開済みの同一ノードを同期撤去する。ViewOut の同期例外を呼出側が受けた後、外側の追加が旧表示や Blocker を残さず、旧 ViewIn・初期 Focus は呼ばない。Toolkit は既存の SetTestRoot で初期化を済ませず、VisualTreeAsset から初めて生成する。パネル再構築中も、旧 Dialog の GetUILayer 内から同じ撤去を行い、旧 Root・Blocker なし、残る2画面が新 panel に正しい順で再接続されることを検査する。呼出側が同名の新しい個体を開いた場合も新しい登録を維持する。別組で同じノードへの2件の撤去を逆順に完了し、先の回収の後に追加された同名別個体を古い完了で消さない。
- 分割判断。両経路と Toolkit の巻き戻しは同じ登録の所有に関わる。別の ViewIn 改修や Director の変更は含めない。全 AC と §5 の証拠が揃い反証なしで GO、欠落は NO-GO。成立したら終了。例外承認・決定記録なし。

### revision 2 で再確認する既存条件

Unity 6000.6.9f1 で退場を保留した旧 Modal と、新しい Normal の直下の順を確認した。旧 UIView が生きていれば Normal、旧 Blocker、旧表示の順だが、旧 UIView 部品だけが破棄されると旧 Blocker、旧表示、Normal になった。3件中同層と生存の対照は成功、部品破棄時だけ失敗。両者とも退場後の回収は成功。実機の入力操作は未検査。

S1 と AC3。uGUI の退場完了前に UIView だけが破棄された後、別の画面を追加しても、旧表示とその Blocker の背面にあるべき画面が前へ抜けない。先に回収した登録は比較に使わない。登録の寿命と画面の重なり順の契約、利用者の入力は変えない。表示層は登録時に既に決まるが、現行のノードはその値を持たない。比較に必要な層の値を残す変更として再審査する。

## 3. 責務マップ

起点は `unity/Assets/OneStarMaker/`。既存 Runtime.UISystem と Editor 限定 OneStarMaker.Tests のまま。asmdef 参照・公開面・所有者を増やさない。

| ファイル | 行数と増分 | 変更理由・所有・依存・試験 |
|---|---|---|
| Scripts/Runtime/UISystem/UICommon.cs | 577 +80〜115 | 画面登録の所有者が同じ登録の後始末を完結させる。既存の LinkedList、Unity UI、UniTask だけに依存。500行超だが登録と終了の対応を別クラスに分けない |
| Tests/UISystem/UICommonUIToolkitTests.cs | 251 +175 | 実 panel と既存のフォーカス用 View のゲートをテスト内で拡張。Root と兄弟を観測。50%を超えても同じ fixture・寿命で閉じる |
| Tests/UISystem/UICommonUGuiRemovalTests.cs と .meta | 新規 +175 と Unity 生成分 | 階層・GameObject の生成と破棄が panel と異なるため独立。既存テストアセンブリで Transform と active 状態を観測。UnityEngine.UI への参照を追加しない |
| ../Docs/Architecture/06-ui.md §6.7 | 558 +4 | 両経路の既存フローに異常終了時の契約を併記。UI 契約の既存の正本を維持 |

revision 2 で増える差分は UICommon の登録と挿入位置の決定（現状638行に約20行）、既存の UICommonUGuiRemovalTests 内にある退場中の表示順の試験（現状320行に約80行）。新しい依存・公開 API・所有者なし。

## 4. 実装計画

**revision 2 の差分。** Register が FindInsertPosition に渡す値を一度読み、対応する UIViewEntry に読み取り専用の登録時の層として残す。現存する View についてはこれまで通り GetUILayer で比較し、破棄済みの View のときだけ登録時の層を使う。同層で新しい画面が手前になる厳密な大小比較を保つ。再入のない既存経路での仮想呼出しの回数・時点、表示の再利用判定、撤去の条件、パネル再構築の仕組みは変更しない。フレームごとの処理や新しい参照先を増やさない。破棄後に見ることのできない実行時の層変更を追跡しない。全ての遮断を Modal と仮定すると旧 Dialog の前に新 Modal が出るので採らない。

比較の直前に node.Previous を局所変数へ保存する。GetUILayer から戻った時点で比較中のノードが外れているか、直前のノードが変わっていれば、その値や Next を使わず現リストの先頭から比較を再開する。再入による撤去がない通常経路で走査を増やさない。既存の直接挿入試験の UIViewEntry 生成経路も保ち、登録時の層の取得を重複させない。無限に新しい登録を作り続ける外部コールバックは対象外。

以下は revision 1 の既存計画。

1. 先に退場が失敗する試験を追加。故障を返す前に対象の存在を確認し、旧実装で AC1・2 の残留を捕捉する。
2. ViewOut の呼び出し自体を try に置き、finally で待機前に確定したノードの所属を確認して一度だけ片付ける。Toolkit の Add でも挿入時のノードを保持し、`CleanupFailedUIToolkitAdd` が名前で再検索しないよう同じ対象限定の片付けを使う。先に外れたノードでは何もしない。先行回収がある時にその回収が遮断を外す既存の時機を保つ。登録は再入可能な階層操作より先に外す。既存の Root を保持して扱い、破棄後に取り直さない。
3. uGUI は Blocker を無効化し親から外し、Play 中は Destroy、それ以外は DestroyImmediate。表示の Transform は追加時に UIViewEntry に保持する。撤去開始時に View が既に破棄済みなら ViewOut を呼ばず回収する。Transform と UICommon が生き、まだ直下にある時だけ I1 の通りに扱い、非活性化と分離の各直前に、生存・直下・同じ Transform を参照する他の登録がないことを照合する。非活性化で再入した場合も二度目の検査を省かない。別の登録が使う表示には触れず、旧ノードと旧 Blocker だけを外し、残りを再整列。Toolkit は旧 VisualBlocker と登録が接続した Root の参照を使う。片付けの段で二次例外が出た場合は残る段も試す。先に ViewOut が失敗していれば二次例外を記録し元の失敗を返す。成功時に片付けだけが失敗したら最初の片付け例外を伝播し、以後の失敗も記録する。通常時に delegate の割り当てを増やさない。
4. 両 Add で挿入したノードを保持。登録公開後の仮想呼出し、Root 生成、階層への接続・整列、ViewIn 復帰の各再入点で所属を調べる。回収済みなら以後の追加を行わず正常に戻り、途中の旧 Blocker や旧接続だけを除く。例外があれば伝播する。接続前に対象を登録へ紐付け、生成中の回収で代入前に作られた Blocker も残さない。既存の直接試験用 InsertUIToolkitViewCore は維持。パネルの ReattachToolkitEntries でも同じ回収済み判定を行う。再構築時だけ開始時のノード列を一時保持して順に処理し、仮想呼出し・接続から戻るたびに所属を確認。回収されたノードの Next に依存しない。uGUI の RefreshSiblingOrder は UICommon 直下の生きている対象に限る。再入で Add 自体が失敗する別の経路は広げない。
5. Unity Object は `== null` または `!= null`。`#nullable enable` を先頭に置き record、Runtime の Editor 依存、待機用 Delay/Sleep、フレーム単位の追加処理なし。テストは UniTaskCompletionSource の合図で進め、退場後に親が消えたテスト所有物も片付ける。新しい状態・寿命・API や Scene の変更が必要なら A へ戻す。

## 5. テストとレビュー計画

テスト完全名は接頭辞 `OneStarMaker.Tests.UISystem.` と下記クラス・メソッドの連結。各ケースは個別 fixture を用いる。

| 条件 | 対象 |
|---|---|
| AC1 | `UICommonUGuiRemovalTests.Remove_OutcomeDetachesOwnedObjects` と `UICommonUIToolkitTests.Remove_OutcomeDetachesOwnedObjects`。異常時の旧表示の activeSelf が false、正常時は変更なし。旧 Blocker と親の参照、残る兄弟の順を確認 |
| AC2 | 両クラスの `Remove_FailureThenReopenTargetsNewView`。表示・取得・撤去を同じ UICommon で行う |
| AC3 | `UICommonUIToolkitTests.Remove_OverlapsFailedAdd` の前後2順、両クラスの `Remove_DestroyedDuringExitPreservesFailure`。OnDestroy は既存ライフサイクル試験にならって発火を確認。uGUI は同一 GameObject の別個体への移譲も後者に含める。非活性化と分離の両直前の照合は発見 C で実コードも確認する |
| AC4 | 両クラスの `Add_ReentrantRemovalLeavesNoOrphans`、`Remove_SecondFinishesFirst` と `UICommonUIToolkitTests.Reattach_RemovalKeepsFollowingEntries`。初回だけ再入し、再入元で例外の同一性、追加終了後に旧付属物・入場回数・同名の取得先を確認する |
| 既存保証 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.CleanupFaults_NormalRemoval_ContinueLoggedOnce` を含む既存の撤去・フォーカス・Blocker 試験 |

P1 は uGUI の異常時だけ片付けを飛ばして AC1 の uGUI 試験、P2 は Toolkit で同様に AC1 の Toolkit 試験、P3 は追加失敗時の登録解除を名前検索に戻して AC3 の `Remove_OverlapsFailedAdd` 後半を落とす。P4 は Toolkit の Root 生成後に回収済みでも接続と Blocker 挿入に進ませ、`UICommonUIToolkitTests.Add_ReentrantRemovalLeavesNoOrphans` の旧接続か旧 Blocker の残留を検出する。

- T0 は `pwsh tools/contract-audit.ps1 -BaseRef origin/develop` と `pwsh tools/docs-audit.ps1`、差分検査。T1 の起点は `OneStarMaker.Tests.UISystem|OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests`。B はこの範囲と参照検索で見つけた影響先に絞り、テストを先に追加して旧実装で指定した失敗、その後で修正を確認する。
- Unity 6000.6.9f1、対象 checkout の Editor を閉じた状態で `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter '<上記の正規表現>' -OutputRoot <毎回新しい空ディレクトリ>`。標準 runner の PC 全体の順番待ちに従う。終了時の停止は Harness README の既知 stall 規則に限る。終了コードだけで通過としない。
- B と別の新規セッションで発見 C、独立レビューの収束後、判定 C が GO 候補で同 filter の限定 run を取り直す。表の各テストと全ケースが XML で Passed、失敗・不確定 0、自然終了と step の成功を照合する。誤実装の patch は判定 C が本節で指定した誤りを1つずつ戻し、同じ範囲で名指しした失敗を確認する。コンパイル失敗は検出の証明にならない。
- head・引数、XML、ログ、step、監視 summary、patch と結果を保存し、所見を除いた固定入力を独立の C′ に渡す。独立レビューと証拠監査には設計・実装・判定に未関与の別セッションを予約。別系列を優先し、同系列の場合は共通の盲点が残ることを記録する。証拠監査と依頼分の外部実装レビュー後、最終 head で同じコマンドから `-Filter` と値を外して全 EditMode 回帰を1回行う。適用除外なし。
- Unity は未実行。既存 EditMode 経路で閉じる。追加の操作・目視・高コスト証拠・人による判定・専用照合スクリプトはなし。初回の試験が成立しなければ環境と製品を切り分け、観測条件を変える場合は A に戻す。
- A0/A1 は OpenAI GPT-6（Codex）。前回の計測を補助資料とし、正式な判定は当該 head で行う。

**revision 2 の検査。** 既存の同層と再利用の対照は残す。AC3 の UICommonUGuiRemovalTests.Remove_DestroyedComponentKeepsRegisteredLayer を追加する。別の GameObject の組を使い、旧 Modal と新 Normal、旧 Dialog と新 Modal、旧 Modal と新 Dialog で、旧退場の完了前に旧 UIView 部品だけを破棄してから新画面を開く。直下の Transform の並びを列で確認し、各 Blocker が対応する表示直前にあり、下位の新画面だけが旧 Blocker の背面にあることを確かめる。完了時に元の退場例外が返り、新しい登録と表示・必要な遮断だけが残ることを検査。旧実装で先頭2組が順序不一致で失敗することを確認する。P5 は FindInsertPosition で破棄済みの登録を再び飛ばし、同試験の旧 Modal と新 Normal の組で新表示が最後に来て失敗すること。上の T1・判定 C の範囲、自然終了条件、P1〜4 は維持する。

AC3 の追加対照として同 fixture の Insert_ReentrantRemovalPreservesPendingBlocker を用意する。先頭の Modal A の後に退場保留中で部品だけ破棄済みの Dialog B がある。新 Modal C の挿入で A の層を取得する時、1回だけ A を同期撤去して退場例外を捕捉する。挿入後の列は C の Blocker、C、B の Blocker、B。B の退場失敗後は C の組だけになり、C を取得できることを確かめる。もう一つの対照では Debug A だけの列へ Normal C を挿入する。比較で A の層を取得する途中、1回だけ Modal B を追加し、退場を保留させて UIView 部品だけを破棄する。B は A の直前に加わる。表示順は C、B の Blocker、B、A。退場失敗後は C、A。P6 は比較後の走査の再開を省き、同試験で先の対照は C の組が B の前面に、後の対照は C が B の前面に出て失敗すること。

### 5.1 A2 の独立レビューと A3 の採否

**revision 2**。A2 は OpenAI GPT-6 の別セッション。目的・利用者は変更なし。原文限定の SHA-256 は `00E34FCB61161A0188109BAE4FE9B04530C79E3090F866BFE776BE7720EABCFD`。構造担当と検証担当は base `5249e79ec44a696f792715bf833c4345dd6f2bb2`、既存実装 `82fdeb3fb1b2562eb19c21b69ca6a53da42816bc`、固定 A1 の SHA-256 `798AB55A62E973EF538BC22033EF383A34B6E28B70D169C31A93BC94BABAC4D0` を使用。A1 は旧版の履歴を含み、今回の相互の所見は共有していない。同系列のため共通の見落としは残る。

- 目的レビューの遮断解除、同名再表示、診断を維持。追加の入力を利用者に要求しない。新しい実機操作は不要で、既存の階層と登録の観測を使う。
- 構造・検証の両担当が指摘した、層を比較する仮想呼出しで現在のノードが回収される反例を採用。比較結果と後続への移動の前に所属を確認し、回収時のみ走査を再開する。§5 に中間順序の対照を追加した。新しい依存や別の所有者は不要。既存の登録の整列と同じ責務のため分割しない。
- 外部計画レビュー1巡目は起草・A2 と別の OpenAI GPT-6。`34db73fc` で、比較中のノードが残ったまま直前に別の登録が挿入される反例を受けた。直前ノードの確認と追加の対照を採用。既存の順序保証を検査し、同じ局所的な再走査の条件を補うため、受け入れ境界と責務配置の変更はなく A2 の再実施は不要。人間による revision 2 の凍結は未実施。

以下は revision 1 の記録。

- A3 統合担当は OpenAI GPT-6（Codex）。A2 は観点ごとに別の新規セッションで実施。互いの所見は回答の記録まで隔離した。同系列のため共通の見落としはあり得る。
- 目的レビュー（OpenAI GPT-6）は目的と利用者の原文のみ。SHA-256 `00E34FCB61161A0188109BAE4FE9B04530C79E3090F866BFE776BE7720EABCFD`。
- 構造・責務・寿命・検証経路（OpenAI GPT-6）は §0 の固定 base の clean detached checkout と A1 全文の固定 copy。SHA-256 `E1BD38A7659DCFCC6667FB555851B1B47EE627618F823DBF4607236C0020ECE2`。
- 代替構成（OpenAI GPT-6）は同じ固定 base と A0 限定の原文。限定 copy の SHA-256 `B2EC6D1CB2A4832B89B8E159F75697CEED59D05C67F4F3CCA1C0C8279FFE01C3`。A1 を渡していない。
- 目的レビューの旧入力遮断の解消、同名再表示と診断を採用。代替構成で指摘された待機前の対象確定、二次例外時の退場失敗の保持を採用。新しい再試行機構は置かない。
- 構造レビューの反例2件を採用。追加の巻き戻しが先に完了すればその時点で対象の登録寿命が終わると明記し、AC3 に中間観測を追加。uGUI のコンポーネントだけが破棄された場合に備えて Transform で分離する。
- 目的と利用者の変更なし。外部計画レビューは下記。凍結は §0 に記録した。

- Draft PR #353 外部計画レビュー1巡目（OpenAI GPT-6、起草・A2 と別の新規セッション）。同系列のため共通の見落としは残る。固定 head `e7736e7e6c19ebb5ea6e188f25d829955988d60d` と base の実装を静的に照合。挿入後の同期撤去による再接続、撤去前に View だけ破棄された場合、独立の入力を持つ子 Canvas の反例を採用。回収時点の所属確認と旧表示の状態、逆順の撤去完了を追加する。目的・利用者は不変。
- A2 構造担当（OpenAI GPT-6）が変更箇所を再確認。再構築で旧 Root が再接続され、後続が欠落する反例と、別親へ移った表示が再整列される反例を採用。既存の接続・整列の範囲に同じ所属の確認を適用する。追加中の退場に絞り、一般の追加失敗やパネルの作り直し方は変更しない。

- 同担当が `a96e63af` の前巡の指摘と変更差分を再確認。旧コンポーネントだけ破棄して別個体を同じ GameObject に追加する I2 の反例を採用した。3巡目の再読に代えて登録と表示の参照だけを扱う小実験を行った。新しい表示に古い処理が書き込むか、旧表示が回収されない場合を失敗とし、再利用の有無と取得時機5通りを各方式で比較。親だけの検査で3件、非活性化直前だけの検査で1件、分離直前も再確認する方式で0件の違反。最後を採用する。主担当（OpenAI GPT-6）が事前条件を固定して実施し、別セッション（OpenAI GPT-6）が条件と原記録30行を照合した。Unity のコールバック順や実際の破棄を実証するものではなく、AC3 の Unity 検査を残す。目的・所有者・受け入れ条件は不変で、A2 で確認した所属の判定を具体化した。

## 6. Phase B 実装結果

- 実装担当は OpenAI GPT-6（Codex）。両方式の退場と Toolkit の追加失敗を、登録時のノードを一度だけ解放する処理に集約した。表示と Blocker の参照を保持し、uGUI では非活性化と分離の直前に所有を再確認する。パネル再構築と追加の途中に回収された表示は再接続しない。公開 API・依存・Scene の変更なし。Architecture §6.7 に反映。
- B 適応として同じ終了条件を両方式に与える試験用の `ExitProbe` を uGUI 試験ファイルに置いた。新規 23 ケース。§5 の起点に、ViewIn・ViewOut・取得の参照から同じ `OneStarMaker.Tests.SceneSystem` 内の `SceneBoundChildTests`、`SceneDirectorFailedLoadCleanupTests`、`SceneDirectorTelemetryTests`、`SceneUpdateActivationGateTests`、`CellSceneTests`、`KernelComparison` を追加した。
- Unity 6000.6.9f1、§5 の監視手順と描画あり。起動前に中断した待ちを除き、修正前後で XML の完全名 1,430 件が一致。修正前は既存試験が通り、新規の 20 件が失敗した。両方式で例外・取消時の登録残留と同名再表示時の不整合を確認。修正後は全件 Passed、失敗・不確定・スキップ 0、step は passed、終了コード 0。両回ともコンパイルエラーと強制停止なし。
- 差し戻しの B 適応では、再構築中に新しい Dialog が開いた場合、既に接続した後続登録の直前に元の画面を挿入する。退場中に View が消えた場合、Toolkit は旧パネルの層と Blocker の親を照合して遮断だけを移し、uGUI は他の登録が使っていない直下の表示を整列対象に残す。既存の登録と階層だけを使い、新しい永続状態や責務を追加せず、受け入れ条件を維持した。
- 同じ T1 に `Reattach_ReopenedDialogStaysAboveFollowingEntries`、`Reattach_DestroyedDialogKeepsBlockerUntilExit`、`Remove_DestroyedComponentKeepsDisplayBehindNewModalUntilExit` を追加。修正前はこの 3 件だけ失敗し、修正後は同じ 1,433 件がすべて Passed。スキップ・不確定・コンパイルエラー・強制停止 0。修正後の step は passed、終了コード 0。
- §5 の T0 は契約・文書ともエラー 0、文書の警告 6 件は別の既存計画。差分検査も通過。動作確認は対象なし。指摘 3 件は差分の再確認待ち。判定用の限定再実行、誤実装の検出、全回帰は後続工程で行う。

## 7. Phase C

- revision 1 発見 C で再接続中の順序と遮断の指摘を採用。修正の再照合済み。
- 判定: 未実施
- 全回帰ゲート: 未実施

## 8. Phase C'

- revision 1 で Toolkit の再接続と uGUI の同層での並びを修正後、下位層の追加で遮断が損なわれる反例が残った。
- 証拠の監査: 未実施

## 9. Phase D

所見の突合、owner の判断、保存・引渡し、harvest、task 終了と後始末は未実施。
