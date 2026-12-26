# 退場・入場の演出の失敗後も、その画面の入力遮断と登録を外す（#334、O9）

## 0. メタデータ

- type: slice
- status: 判定 C は GO、証拠の監査は PASS、全回帰ゲートは通過。次は Phase D。A3 は revision 3 で凍結済み。revision 3 は、revision 2 に入場失敗の後始末（O9）を足した版で、両方を含む。revision 1 の公開実装は維持。
- branch: claude/ui-viewout-cleanup
- implementation base commit: 055dd383c54abd4d1d1a3e55c20a6265f6c35411
- implementation head commit: ee9535f0b72838e8df6c69ca86326e49c0cdf999
- A3 凍結記録: 2026-12-25、owner の各計画の Phase A・B 実施指示により revision 1（計画 e5f821a8c5c27951b0b656881e0cc6c953985151）を凍結。§5 の限定経路・対象集合を含む。2026-12-26、owner が会話で「#353 だけ凍結」と指示し、revision 3（計画 `7eae08f41f2c4bb115e43e7b2a4c9740bcdf8465`、revision 2 の差分を含む）を凍結。§5 の限定経路・対象集合と P1〜P14 を含む。この版を対象にした PR の review に追加の指摘は無い。
- risk: high
- owner: root
- created: 2026-12-25
- expires: 2027-02-28 または当該スライスの終了時
- harvest to: Architecture §06 と UICommon の公開契約
- Phase A の凍結原本は、revision 1 が `2f9845e168135011d4395cb9459f393da68024f1`、revision 3 がこの凍結の記録を足した commit（PR の状態ブロックに SHA を書く）。revision 3 に Git 外の補助 file・期待値・照合 script は無い。実装は §0 の SHA。B のテスト原本は実装担当がローカルに保全。Workflow の task は `ui-viewout-cleanup`（2026-12-26 に開始。以前の `store-not-migrated` は仮想化された shell から見た結果で、非仮想化の pwsh では使える）。判定 C の証拠は Artifact Storage に保存し、別 process の取得と全 file の hash の一致を確かめた（同一 PC 内。未昇格）。取得案内は進行役の置き場に在る。証拠を取った head の tag は `evidence/ui-viewout-cleanup/1`（ローカル）。
- 引継ぎ票:
  - 次の Phase・役割: Phase D。
  - 次の作業: 証拠と所見の保存、上位計画への反映、この HANDOFF の削除、PR 本文の仕上げ、マージ、task の終了と後始末。
  - 必要な権限: Unity の実行（PC 全体の順番待ちに従う）。
  - 停止規則: 渡された commit・§0・PR の状態ブロックが一致しない時は始めない。証拠の監査には §7・§8 と、発見 C・独立レビュー・外部実装レビューの所見を渡さない。新しい状態・寿命・公開 API や Director の変更が要る指摘は、B で直さず Phase A へ戻す。
  - develop の取り込み: 2026-12-26 に `055dd383` まで取り込み、§0 の base をそこへ進めた。次に取り込むのは全回帰ゲートの直前までとし、要るかは差分で決める。ゲートの後は、競合した時と、develop の側が同じ領域を実質的に変えた時だけ取り込む（取り込むと head が変わり、ゲートの流し直しになる）。ゲートは条件が揃い次第流す（owner、2026-12-26）。

## 1. 目的と対象外

- 目的: 入場または退場の演出が失敗・取消になっても、その画面が入力を遮ったり、次に開いた同名画面の取得や撤去を妨げたりしない。失敗は呼び出し側で診断できるようにする。
- 利用者: uGUI または UI Toolkit の画面を表示して閉じ、同じ名前で再表示するゲーム開発者とプレイヤー。
- 現況: #334。`UICommon.RemoveUIView` と `RemoveUIToolkitView` は登録ノードを取得してから `ViewOut` を待ち、その後で Blocker、登録、親子関係を外す。失敗時はその後に届かない。Director は撤去を進める。名前検索が先頭一致のため、次の同名 View を隠す。Toolkit の Blocker は Root の兄弟で、View の破棄だけでは外れない。
- 根拠: #327 §4 D、#329 §3 に加え、UICommon の追加・撤去、Toolkit の追加失敗時の巻き戻し、OnDestroy、Scene 撤去の例外経路、既存テストを確認した。前任の b5633d9a の製品ファイルと Unity 等の代替を使う .NET 試験で両方式の登録と Blocker 残留、再表示後の誤取得が出た。現 base まで当該実装に差分なし。Unity の破棄時機・入力は代替試験では未確認。
- 要求・制約: 閉じる対象の登録と付属物だけが離れ、ほかの画面の順序と寿命、既存の成功時の流れ、元の例外・取消が保たれること。公開 API と Scene 撤去の処理は維持する。
- 目的の改訂（revision 3）: 元の文言は「退場演出が失敗しても旧画面が入力を遮ったり、次に開いた同名画面の取得や撤去を妨げたりしない」。owner が 2026-12-26 に、`SCENE_SYSTEM_PROGRAM.md` §9 の「次の作業」の 5（O9 の直し）を本 PR に含めると決めたため、入場の失敗を足した。
- 対象外: 登録より前の失敗（親の付け替えと、挿入位置を決める GetUILayer の例外）、無期限の演出待機、フォーカス政策、同じ View 実体の同時多重登録（先の登録が回収された後の開き直しは対象に含む。AC9）。#344 の Director、#345 の観測点、#348 の Kernel は変更しない。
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

### revision 3 で足す範囲（入場の失敗、O9）

**現況（`86fd6d3c` を読んで確かめた。Unity は流していない）。** UI Toolkit の追加は、ViewIn の失敗・取消で `ReleaseEntry` を呼ぶ。uGUI の追加（`UICommon.AddUIView`）は ViewIn を直接待つだけで、失敗すると登録・Blocker・表示が残る。UI Toolkit でも、登録の後・ViewIn の前（Root の生成、階層への接続）の例外は try の外で、登録が残る。今の Director は失敗した Scene の撤去で `RemoveUIView` を呼ぶので後で消えるが、消えるまで背面の入力は遮られ、表示が成立しなかった View に ViewOut が届く。SceneKernel の候補は表示の失敗の後に ViewOut を要求しないので、残ったままになる（program の O9）。

- I4 追加が登録の後で失敗・取消になった時、`AddUIView` が呼び手へ戻る時点で、その呼び出しが足した登録・Blocker・UICommon への接続が残らない。片付けるのはその呼び出しの登録そのもので、名前で探し直さない。崩しうる経路: uGUI の ViewIn の同期 throw・待機後の失敗・取消、登録後の GetUILayer・Blocker の生成・整列の例外、Toolkit の Root 生成と接続の例外、先に撤去された後の遅い失敗。
- S2 入場に失敗した画面を同じ名前の別個体で開き直せて、取得と撤去がその新しい個体に届く。
- 入場の失敗を `AddUIView` が片付けた後に始まる撤去は、その View の ViewOut を新しく呼ばない。片付けより前に始まっていた ViewOut（AC6）は、そのまま続く。uGUI では今と変わる（今は Director の撤去が呼ぶ）。UI Toolkit は、ViewIn の失敗では既にこの動きで、Root の生成・接続の失敗では今回変わる（今は登録が残り、Director の撤去から ViewOut が届く）。**ViewIn の途中で変えた物（隠した HUD など）は、ViewIn 自身が失敗の時に戻す。** 今の uGUI では ViewOut に書いた戻しが失敗の後も走っていたので、これは画面を作る人の新しい義務である。`06-ui.md` §6.10 と `UIView.ViewIn` の XML コメントに書く。
- 失敗した uGUI の表示は、退場の失敗と同じ規則（I1）で非活性にして親から外す。元の親と activeSelf へは戻さない。戻すと、失敗した画面が元の場所で見える・入力を受ける事になり、退場の失敗と規則が 2 つに分かれる。program の 5 の「表示の階層の変更を戻す」は、この「UICommon から外す」と読む。同じ View の実体を開き直す時は、呼び手が有効にする。親から外した表示が UICommon の側の Scene に残りうる事は、今の撤去（成功・失敗とも同じ分離）と同じで、このスライスでは直さない（code の読みからの見込みで、Unity では確かめていない）。
- **入場の失敗と退場が重なった時は、先に終わった方が片付ける（S1 のまま、両方式で同じ）。** 退場の途中で入場が失敗・取消になると、表示はその時点で消え、退場の演出の残りは見えない。ViewOut は、自分の表示が有効である事や階層に在る事に頼って待ってはならない（表示が消えた後に終わらない待ちは、Scene の撤去を止める）。この 2 つを `06-ui.md` §6.7 に契約として書く。退場が始まった登録の片付けを退場側へ譲る案は、登録に状態を足し、凍結済みの AC3（UI Toolkit）の期待も変えるので採らない。生きた uGUI の画面は今の製品に無い。退場の演出を最後まで見せる要求が出たら、両方式を一緒に変える別スライスにする。
- AC5（I3,I4,S2）uGUI の Modal を、先に開いた Modal（背面）と Dialog（前面）の間に追加し、ViewIn が同期 throw・保留後の例外・取消で終わる 3 系統を見る。保留中は表示と Blocker が在り、失敗の後は取得なし・Blocker なし・親なし・activeSelf false で、前後の画面の順と接続は変わらない。通常の例外は同一の object、取消は同じ token。ViewOut は 0 回。同名の別個体を開き直すと取得先と Blocker 1 個が新しい個体の物で、撤去の ViewOut は新しい個体に 1 回だけ届く。
- AC6（I2,I4）uGUI で、ViewIn の保留中に撤去が先に終わり、同名の別個体を開いた後に旧い ViewIn が失敗しても、新しい登録・表示・Blocker は残る。ViewIn と ViewOut の両方が保留中に ViewIn が先に失敗すると、その時点（退場は未完了）で登録・Blocker・親が無く、activeSelf は false。続けて同名の別個体を開いてから旧い ViewOut を失敗で終えても、新しい登録・表示・Blocker は残り、退場の元の例外が返る。
- AC7（I4）登録の後・ViewIn の前の例外でも残らない。Toolkit は OnRootCreated の例外、uGUI は登録後の GetUILayer の例外で、元の例外の object が返り、取得なし・Blocker なし。uGUI は表示の親なし・activeSelf false・UICommon の子 0、Toolkit は Root の親なし・その層の子 0。同名の別個体を開き直せる。uGUI の Blocker の生成と整列の例外は、間に利用者の code が無く起こせないので、試験を作らず、発見 C が try の範囲を code で確かめる。
- AC8（I4,S2）今の Director を通し、Modal の uGUI を持つ Scene の ViewIn が失敗した後、その View の ViewOut は 0 回。登録が無い事は、撤去の `PreUnloading` の通知（`RemoveUIView` より前）の中の取得で見る（撤去の後に見ると、今の code でも無い）。同名の Scene を出し直して外すと、ViewOut は新しい View に 1 回届く。
- AC9（I2）UI Toolkit で、同じ `UIToolkitView` を、次の 2 つの時点で開き直しても、新しい登録の Root と Blocker が対で残る。(a) 旧い Blocker の `DetachFromPanelEvent` の中で同じ View を同名で追加する。(b) 追加中の Root の `AttachToPanelEvent` の中で、その登録を撤去し、同じ View を同名・同じ層で追加する。どちらも、旧い処理が戻った後に、取得先が同じ View、Root の親がその層、Blocker 1 個が Root の直前、層の子が 2 つで、`Root.panel` と Blocker の `panel` がその層の `panel` と一致する（親だけを見ると、接続を失った Root を見逃す）。続く撤去で全部が外れる。**保証しない範囲:** Root 自身とその子孫の `DetachFromPanelEvent` の中での、同じ View の開き直し。Unity 6000.6.9f1 は、この通知を同期に送った後で、送った要素の panel を元の処理の行き先（撤去なら null）で上書きするので、通知の中で付け直しても接続を失う（公開の source の `SetPanelBatched`。Unity は通知の中で親を変える事を許さず、error を出す）。開き直すのは、通知を起こした処理（撤去、入場の失敗の後始末、パネル再構築での付け直し、View の破棄）が終わり、通知の処理を抜けた後にする。元の `RemoveUIView`・`AddUIView` の呼び手は、その呼び出しが戻った後（失敗を受けた後を含む）なら開き直せる。通知の中から同名の `RemoveUIView` を呼んで待っても、旧い登録はもう外れていて直ちに戻るので、待った事にならない。この契約を `06-ui.md` §6.7 に書く。(a) は通知元が Blocker で、Root の処理はその前か後に閉じているので、当たらない。(b) は、panel を書き換えた後に届く通知で、同じ層なら元の処理が親も panel も戻さない。**revision 1 の実装の欠陥である**: `ReleaseEntry` と、`Attach` の回収済みの分岐は、Root を別の登録が使っているかを見ずに外す（uGUI は `IsSoleOwner` で見ている）。
- O9 の期待 7 単位を候補の配線で通す事は、このスライスでは行わない。期待の test（`KernelWiringOperationTests.O9_ViewInFailsThenShowsAgain`）は未マージの実験の branch にだけ在る。AC8 が同じ場面を今の Director で見る。候補での確認は program の「次の作業」の 8 の前に、実験の branch で行う。
- 分割判断: 分けない。同じ `ReleaseEntry` の呼び手を足すだけで、変わる理由（登録の寿命）が同じである。

### A3 後の例外承認（owner、2026-12-26）

- **AC4 のパネル再構築の条件を、「再挿入できる要素について、再構築の途中の撤去と、残る画面の順序・接続が正しい事」に絞る。** `OnPanelReload` を直接呼ぶ今の試験が確かめる範囲と同じである。実物の `PanelRenderer` の再読込で画面が復元される事は、このスライスの条件から外す。
- 理由: Unity 6000.6.9f1 の `PanelRenderer` は、通知より前に旧い階層の全要素を解放し、解放済みの要素の再挿入を例外で拒む（公開の source の `ReleaseRootVisualElement` と `Hierarchy.Insert` を読んで確かめた。Unity では再現していない）。このスライスの前から在る欠陥で、演出の失敗の後始末とは原因が違う。直すには Root の作り直しと結び付けのやり直しが要る見込みで、`UIToolkitView` の寿命の契約の変更になる。
- 残るリスク: 実行中にパネルの UI が作り直されると（主に Editor の Live Reload）、表示中の UI Toolkit の画面は戻らず、入力の遮断も失われる。`06-ui.md` §6.7 に現況として書く。直しは別スライスにする。

## 3. 責務マップ

起点は `unity/Assets/OneStarMaker/`。既存 Runtime.UISystem と Editor 限定 OneStarMaker.Tests のまま。asmdef 参照・公開面・所有者を増やさない。

| ファイル | 行数と増分 | 変更理由・所有・依存・試験 |
|---|---|---|
| Scripts/Runtime/UISystem/UICommon.cs | 577 +80〜115 | 画面登録の所有者が同じ登録の後始末を完結させる。既存の LinkedList、Unity UI、UniTask だけに依存。500行超だが登録と終了の対応を別クラスに分けない |
| Tests/UISystem/UICommonUIToolkitTests.cs | 251 +175 | 実 panel と既存のフォーカス用 View のゲートをテスト内で拡張。Root と兄弟を観測。50%を超えても同じ fixture・寿命で閉じる |
| Tests/UISystem/UICommonUGuiRemovalTests.cs と .meta | 新規 +175 と Unity 生成分 | 階層・GameObject の生成と破棄が panel と異なるため独立。既存テストアセンブリで Transform と active 状態を観測。UnityEngine.UI への参照を追加しない |
| ../Docs/Architecture/06-ui.md §6.7 | 558 +4 | 両経路の既存フローに異常終了時の契約を併記。UI 契約の既存の正本を維持 |

revision 2 で増える差分は UICommon の登録と挿入位置の決定（現状638行に約20行）、既存の UICommonUGuiRemovalTests 内にある退場中の表示順の試験（現状320行に約80行）。新しい依存・公開 API・所有者なし。

revision 3 で増える差分は、UICommon の 2 つの追加の try の範囲（約 10 行）、UICommonUGuiRemovalTests に入場の gate と試験 3 本（約 120 行）、UICommon の Root の所有の確認（約 12 行）、UICommonUIToolkitTests に 3 本（約 95 行）、UICommonUGuiRemovalTests に比較中の破棄の 1 本（約 35 行）、`Tests/Scene/SceneDirectorFailedLoadCleanupTests.cs`（約 60 行）、`Scripts/Runtime/UISystem/UIView.cs` の ViewIn・ViewOut の XML コメント（約 6 行。code は変えない）、`06-ui.md` の §6.7 と §6.10（約 12 行）、`05-scene.md` の片付けの項に 1 文。Director の code は変えない。

## 4. 実装計画

**revision 2 の差分。** Register が FindInsertPosition に渡す値を一度読み、対応する UIViewEntry に読み取り専用の登録時の層として残す。現存する View についてはこれまで通り GetUILayer で比較し、破棄済みの View のときだけ登録時の層を使う。同層で新しい画面が手前になる厳密な大小比較を保つ。再入のない既存経路での仮想呼出しの回数・時点、表示の再利用判定、撤去の条件、パネル再構築の仕組みは変更しない。フレームごとの処理や新しい参照先を増やさない。破棄後に見ることのできない実行時の層変更を追跡しない。全ての遮断を Modal と仮定すると旧 Dialog の前に新 Modal が出るので採らない。

比較の直前に node.Previous を局所変数へ保存する。GetUILayer から戻った時点で比較中のノードが外れているか、直前のノードが変わっていれば、その値や Next を使わず現リストの先頭から比較を再開する。どちらも変わっていなければ View の生存をもう一度見て、`View == null` なら戻り値を捨てて登録時の層で比べる（GetUILayer が自分の UIView 部品だけを破棄してから、下位の層を返す場合）。再入による撤去がない通常経路で走査を増やさない。既存の直接挿入試験の UIViewEntry 生成経路も保ち、登録時の層の取得を重複させない。無限に新しい登録を作り続ける外部コールバックは対象外。

**revision 3 の差分。** uGUI の `AddUIView` は、`Register` が返した node に対し、その後の全部（GetUILayer、Blocker、整列、ViewIn）を try に入れ、例外なら `ReleaseEntry(node, failed: true)` を呼んで投げ直す。`AddUIToolkitView` は try の始まりを `InsertUIToolkitViewCore` の前へ移すだけにする。`ReleaseEntry` の uGUI の側は変えない（先に外れた node では何もしない事、表示を別の登録に譲った時に触れない事は、revision 1 の規則のまま効く）。UI Toolkit の側は、Root を外す直前に、同じ `ToolkitRoot` を持つ他の登録が無い事を確かめ、在れば Root に触れない。`Attach` の回収済みの分岐も、外す物が Root なら同じ確認をする。旧い Blocker は登録ごとに別の物なので、今と同じく必ず外す。`SetParent` と `Register` の順は変えない。文書は、§6.7 の 2 つの流れに失敗時の後始末と、入場の失敗と退場が重なった時の契約と、Root 自身の detach の通知の中で同じ画面を開き直さない契約（待つ相手は、通知を起こした処理の終わり。AC9）を足し、同じ節の「Toolkit の入場失敗」を両方式に直す。§6.10 は見出しの「必ず呼ぶ」に「表示が成立した画面」の条件を付け、「入場の失敗を `AddUIView` が片付けた後の撤去は、ViewOut を新しく呼ばない。先に始まった ViewOut は続き、先に終わった方が片付ける。ViewIn の途中で変えた物は ViewIn が戻す」を書く。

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

**revision 3 の検査。** 完全名の接頭辞は上と同じ。

| 条件 | 対象 |
|---|---|
| AC5 | `UICommonUGuiRemovalTests.Add_FailedEntryReleasesOwnedObjects`（3 系統。同名の開き直しまで含む） |
| AC6 | `UICommonUGuiRemovalTests.Add_LateEntryFailureKeepsReopenedView`（撤去が先・入場の失敗が先の 2 順） |
| AC7 | `UICommonUGuiRemovalTests.Add_FailureBeforeEntryLeavesNoEntry`、`UICommonUIToolkitTests.Add_FailureBeforeEntryLeavesNoEntry` |
| AC9 | `UICommonUIToolkitTests.Remove_ReopenedDuringDetachKeepsRoot`（(a)）、`UICommonUIToolkitTests.Add_ReopenedDuringAttachKeepsRoot`（(b)）。どちらも実物の panel に付けた層で行う |
| AC3（revision 2 の追加の対照） | `UICommonUGuiRemovalTests.Insert_DestroyedDuringComparisonUsesRegisteredLayer`。退場保留中の Modal の GetUILayer が、Normal の挿入の比較の中で 1 回だけ自分の UIView 部品を破棄して Normal を返す。直下の列は、新しい Normal、旧い Blocker、旧い表示の順 |
| AC8 | `OneStarMaker.Tests.SceneSystem.SceneDirectorFailedLoadCleanupTests.ViewInFailure_ReopenedSceneOwnsItsView` |

修正の前に、AC5 の 3 系統・AC6 の入場の失敗が先の順・AC7 の 2 本・AC8・AC9 の 2 本・比較中の破棄の 1 本が失敗する事を確かめる。AC9 が修正の前に失敗しなければ、通知が同期に届くという前提が違うので、直さずに A へ戻す（AC6 の撤去が先の順は、今も通る対照）。T1 と判定 C の範囲は、§6 の B 適応で広げた範囲と同じにする（§5 の起点に、`OneStarMaker.Tests.SceneSystem` の `SceneBoundChildTests`・`SceneDirectorFailedLoadCleanupTests`・`SceneDirectorTelemetryTests`・`SceneUpdateActivationGateTests`・`CellSceneTests`・`KernelComparison`）。既存の試験は言明を変えずに通る。`KernelComparison` の C06・C08 の台本では、今の Director の側から ViewOut の段が消え、比べた答えの行が変わる。これは意図した変化で、その答えは言明されていないので赤にはならない見込みである。

P7 は uGUI の入場の失敗で後始末を呼ばず、AC5 と AC8 を落とす。P8 は入場の失敗の後始末を所有者名で探した登録に行い、AC6 の撤去が先の順を落とす。P9 は Toolkit の try の始まりを ViewIn の直前へ戻し、AC7 の Toolkit を落とす。P10 は uGUI の try の始まりを ViewIn の直前へ動かし、AC7 の uGUI を落とす。P11 は uGUI の ViewIn より前の失敗で登録だけを消して表示を残し、AC7 の uGUI の親と activeSelf の言明を落とす。P12 は `ReleaseEntry` の Root の所有の確認を外し、AC9 の (a) を落とす。P13 は `Attach` の同じ確認を外し、AC9 の (b) を落とす。P14 は比較から戻った後の生存の確認を外し、`Insert_DestroyedDuringComparisonUsesRegisteredLayer` を落とす。

**B の差し戻しで足した検査。** AC4・S1 の `UICommonUIToolkitTests.Reattach_DestroyedDuringLayerQueryKeepsBlockerLayer`。退場保留中の Dialog が、再接続の `GetUILayer` の中で自分の部品を破棄して Background を返しても、Blocker は Dialog の層に残る。P15 は、再接続で `GetUILayer` から戻った後の生存の確認を外して戻り値を使い、この試験を落とす。

**2 回目の B の差し戻しで足した検査。** 登録の後の `ViewIn` の中で `RectTransform` を足し、plain な `Transform` を置き換えた uGUI の画面を使う。どの試験も、登録時の `Transform` の参照が破棄され、表示の `Transform` が `RectTransform` になった事を前提として言明する。クラスはどれも `UICommonUGuiRemovalTests`。

| 条件 | 対象 |
|---|---|
| I1・AC1 | `Remove_ReplacedTransformDetachesDisplay`（同期 throw・保留後の例外・取消・正常終了の 4 系統。取得なし、表示の親なし、activeSelf は正常終了の時だけ true） |
| I1・AC3 | `Remove_ReplacedTransformThenDestroyedComponentDetachesDisplay`（退場の保留中に UIView 部品だけを破棄。表示の親なし、activeSelf false、同名で開き直せる） |
| I1・AC5 | `Add_FailedEntryWithReplacedTransformDetachesDisplay`（入場の失敗の 3 系統。取得なし、表示の親なし、activeSelf false、同名で開き直せる） |
| AC1 の順序 | `Add_AfterReplacedTransformKeepsOrder`（置き換えの後に同じ層の画面を開いても、各 Blocker が対応する表示の直前に在り、後の画面が前面に在る） |

P16 は、登録が GameObject でなく登録時の `Transform` の参照を保持する形に戻し、上の 4 本を全ケースで落とす。

### 5.1 A2 の独立レビューと A3 の採否

**revision 3**。起草と採否は Claude Opus 5.6、A2 は同じ系列の別文脈 2 件（目的、構造と検証）で、互いの所見は渡していない。同系列のため共通の見落としはあり得る。対象は revision 3 で足した部分だけ。Unity は流していない。

- 目的レビューのやり直し（目的の文言を変えたため、1 回）。渡したのは目的と利用者の原文だけで、SHA-256 は `4EEE8E13F5ABFDC8E5D096EFBB28D96EEFFBA3722F25A0F049460FAF491A38F2`。挙がった保証 7 つは I1〜I4・S1・S2 に在り、作らない物（掃除の API、再試行、専用の診断、時間切れの監視、状態機械）は計画に無い。演出より前の失敗を含めるかの問いには、登録の後なら含めると答える（AC7）。
- 構造と検証は base `86fd6d3c2cd04027aec46a4c536a92f0f2efff4f` の clean detached checkout と、revision 3 の初稿の固定 copy（SHA-256 `2E5A7CD85C49FC6D560089A77CFDCD9D4762CE4B70CE3832A596E0D908E377D1`）。凍結を止める指摘は 0 件、凍結前に直す指摘は 5 件。
- 採用: AC7 が表示を残す誤実装を通す反例（言明と P11 を追加）、試験の範囲の不足と C06・C08 の答えの変化、ViewIn の新しい義務を公開文書へ書く事、元の親へ戻さない理由の記録。任意の指摘 6 件（AC8 の観測の時点、AC6 の開き直し、AC5 の前面の画面、P10、試験を作らない区間の明記、UI Toolkit の現況）も採用。
- 退場中の入場の失敗で退場の演出が消える指摘は、示された 2 案のうち、規則を変えずに契約として書く案を採った。理由は §2 の revision 3 に在る。
- 外部計画レビューは、起草と別の系列（OpenAI GPT-5.6 Luna、Codex CLI、読み取りだけ）が、採用の後の `a8aeed9e15471608784bfd4f72566b23bcfbb5ed` を 1 巡読んだ。対象は revision 3 と、revision 2 との組み合わせ。指摘は 0 件。Unity での実行と、破棄の callback の実際の順は未確認のまま残る。
- PR の review（2026-12-25、`9a0ab092` を対象にした静的レビュー）の 3 件は、code で確かめて全部採用した。UI Toolkit の Root の所有の確認（AC9・P12・P13。指摘のとおり `Attach` にも同じ穴が在る）、比較中に部品だけが破棄される場合（revision 2 の差分・P14）、ViewOut を呼ばない条件の限定。上の外部計画レビューの指摘 0 件は、この 3 件を見落としていた。同じ登録の回収の規則の中の追加なので、責務の配置と目的は変わらない。
- 同じ review の 2 巡目（`a2a9a689`）は 3 件の反映を確認し、AC9 の範囲を 1 件指摘した。Unity の公開の source で確かめて採用した。Root 自身の通知からの開き直しは保証から外して契約に書き、残る 2 つの時点は panel の一致まで見る。通知の後に付け直す仕組みは足さない（Unity が許さない操作を後から直す物になり、求めている利用者もいない）。
- 同じ review の 3 巡目（`0cc6ed7a`）は 2 巡目の反映を確認し、契約の文を 1 件指摘した。入場の失敗の後始末でも Root は外れ、その時に待つべき `RemoveUIView` は無い。code で確かめて採用し、待つ相手を「通知を起こした処理の終わり」に直した（AC9）。code と試験の差分は変わらない。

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

### revision 2・3 の実装（2026-12-26）

- 実装担当は Claude Opus 5.6。計画の起草と同じ系列の別 session なので、共通の見落としはあり得る。§3 の範囲で実装し、公開 API・asmdef・Director の code は変えていない。
- UICommon: 登録は登録時の層を持ち、挿入位置の比較は、View が破棄済みの時（比較の中で破棄された時を含む）だけその層を使う。比較中に、比べた登録が外れるか直前の登録が変われば、先頭から比べ直す。両方式の追加は、登録の直後から入場までを 1 つの try に入れ、失敗・取消ならその登録を解放して元の例外を返す。UI Toolkit の Root は、残る登録が使っていれば `ReleaseEntry` も `Attach` も外さない。
- 直接挿入の試験が使う `UIViewEntry` の 2 引数の生成は残し、層を自分で読む。`Register` は一度読んだ値を渡すので、既存の経路の `GetUILayer` の回数は変わらない。
- 文書: `06-ui.md` §6.7・§6.10、`05-scene.md` の回収の項、`UIView.ViewIn`・`ViewOut` の XML コメントに、入場の失敗の後始末、退場と重なった時の規則、`ViewIn` が自分で戻す義務、Root 自身の切り離しの通知の中で開き直さない契約を書いた。
- B 適応: `ExitProbe` に段の名前を渡せるようにし、uGUI の入場にも同じ終了条件を与えた。既存の試験の言明は変えていない。
- Unity 6000.6.9f1、§5 の監視手順、描画あり、§5 の revision 3 の検査で定めた範囲。修正の前後で XML の完全名 1,449 件が一致した（revision 1 の 1,433 件と新規 16 件）。修正の前は、新規の 14 件だけが計画した言明で失敗した: AC5 の 3 系統、AC6 の入場の失敗が先の順、AC7 の 2 本、AC8、AC9 の 2 本（どちらも Root が残らず層の子が 1 つ）、`Remove_DestroyedComponentKeepsRegisteredLayer` の先頭 2 組、`Insert_ReentrantRemovalPreservesPendingBlocker` の 2 件、`Insert_DestroyedDuringComparisonUsesRegisteredLayer`。対照の 2 件（AC6 の撤去が先の順、旧 Modal と新 Dialog の組）は修正の前も通った。
- 修正の後は 1,449 件すべて Passed。失敗・不確定・スキップ 0、step は passed、終了コード 0、自然終了。前後ともコンパイルエラーと強制停止なし。この run は実装 commit と同じ内容の作業ツリーで、commit の前に取った。
- T0 は契約・文書ともエラー 0（文書の警告 7 件は、進行中の計画と本 HANDOFF の §7・§8 が埋まっている事の案内）。差分検査も通過。
- 未実行: 判定用の限定 run、P1〜P14 の誤実装の patch、全回帰、実機の入力操作。uGUI の Blocker の生成・整列の例外は、計画のとおり試験を作っていない。

### 外部実装レビューの後の B の差し戻し（2026-12-26）

- 対象は `5249e79e` から `5954ae48` までの外部実装レビュー（静的な読み。Unity は未実行）。指摘 3 件はどれも code と Unity の公開 source の読みで成立すると判断した。
- 直した 2 件: `ReattachToolkitEntries` は、`GetUILayer` から戻った後に View の生存を見直し、破棄済みなら旧い Blocker の層を使う。uGUI の Blocker は、生成の直後、設定の前に登録へ結び付ける。公開 API・asmdef・Director・永続状態の変更なし。
- 直さない 1 件: 実物の `PanelRenderer` の再読込で画面が復元されない事。§2 の「A3 後の例外承認」のとおり別スライスにし、`06-ui.md` §6.7 に現況を書いた。
- develop（`055dd383`）を取り込んでから、描画ありの監視手順で確かめた。修正の前（`UICommonUIToolkitTests` だけ）は 25 件のうち `Reattach_DestroyedDuringLayerQueryKeepsBlockerLayer` だけが、Blocker が Background の層へ移る言明で失敗した。修正の後は §5 の範囲の 1,454 件すべて Passed、失敗・不確定・スキップ 0、step は passed、終了コード 0。前後ともコンパイルエラーと強制停止なし。修正の後の run は実装 commit と同じ code の作業ツリーで、commit の前に取った。
- T0 は契約・文書ともエラー 0、文書の警告 7 件（前回と同じ）。
- Blocker の設定の例外は起こす手段が無いので試験を作っていない。発見 C が code で確かめる。

### 発見 C の後の B の差し戻し（2026-12-26）

- 実装担当は Claude Opus 5.6（新しい文脈）。対象は発見 C の指摘 C-1。`UIViewEntry` が登録時の `view.transform` を保持するので、登録の後に `AddComponent<RectTransform>()` で `Transform` が置き換わると、保持した参照が破棄済みになり、非活性化・分離・整列が飛んで表示が UICommon の子に残る。base `055dd383` は `view.transform` をその都度引いていたので、このスライスで入った退行である。
- 試験を先に足して成立を確かめた。描画ありの監視手順で `UICommonUGuiRemovalTests` だけを流し、34 件のうち新規の 9 件だけが失敗、既存の 25 件は Passed。置き換えの前提の言明は 9 件とも通った。8 件は「表示の親なし」の言明、`Add_AfterReplacedTransformKeepsOrder` は並びの言明で失敗した。コンパイルエラーと強制停止なし。
- 直し: 登録は `Transform` でなく GameObject を保持し、使う時に `Transform` を引く。生存・直下・他の登録の照合、非活性化と分離の各直前の 2 回の照合、整列の条件は変えていない。公開 API・asmdef・Director・状態・寿命の変更なし。`06-ui.md` は、保持する物を書いていないので変えていない。
- 修正の後は §5 の範囲の 1,463 件すべて Passed、失敗・不確定・スキップ 0、step は passed、終了コード 0、強制停止とコンパイルエラーなし。前回の 1,454 件の完全名は全部在り、増えたのは新規の 9 件だけ。この run は実装 commit と同じ code の作業ツリーで、commit の前に取った。
- T0 は契約・文書ともエラー 0、文書の警告 7 件（前回と同じ）。差分検査も通過。
- 未実行: 修正差分の再確認、判定用の限定 run、P1〜P16 の誤実装の patch、全回帰。

## 7. Phase C

- revision 1 発見 C で再接続中の順序と遮断の指摘を採用。修正の再照合済み。
- 発見 C（revision 1〜3 の全体。2026-12-26、Claude Opus 5.6 の新しい文脈。実装と同じ系列なので共通の見落としはありうる）: `c258fd1c` までの完全差分を読み、成立を示せた阻害の指摘は 0 件、Unity の挙動しだいの確認待ちが 1 件（C-1）。C-1 は登録時の `Transform` の保持で、B が試験で成立を確かめて直した（§6）。`ee9535f0` の修正差分の再確認で、阻害の指摘は残っていない。
- 試験の無い区間（AC7）: 適合。登録の後の全部が try の中に在り、Blocker は生成の直後に登録へ結び付く。設定・親付け・整列の例外は、親の無い Blocker も含めて `ReleaseEntry` が回収し、元の例外が返る。残る隙間は `new GameObject` の constructor が自分で投げる場合だけで、起こす手段は見付からず、起きても UICommon には接続しない。
- P1〜P16 は、名指しの試験が赤になる経路を code で読めた。P4 は、Root 生成後の照合を消すだけでは `Attach` の照合が同じ誤りを防ぐので、`Attach` に渡す node も外して「接続に進ませる」言明を満たす。
- 後続の入力（違反する凍結条件なし）: 登録より前の `GetUILayer` の中で旧い退場を終わらせ、同じ GameObject の別の View を足す順序（F-2）。Root の接続の通知の中でパネルが再構築される順序（F-3。例外になるが残留は無い）。生きている View が呼び出しごとに違う層を返す場合（独立レビュー）。
- 判定: GO（2026-12-26、進行役の session。Claude Opus 5.6）。対象は `ee9535f0`、run の checkout は docs だけが進んだ `2e0ecb21`。Unity 6000.6.9f1、描画あり、§5 の範囲。
  - patch なし: 1,463 件すべて Passed、failed・inconclusive・skipped 0、step は passed、終了コード 0、自然終了。§5 の表の試験は全部在る。
  - P1〜P16: 1 本ずつ当てて流し、名指しの試験が全部、計画の言う誤りの言明で失敗した。P5 は旧 Modal と新 Normal の組、P6 は 2 件、P7 は AC5 の 3 系統と AC8、P16 は 4 本の全 9 ケース。どの run も実行した試験の集合は patch なしと同じで、コンパイルエラーと強制停止なし。
  - P11 は、親の言明で先に止まる。続く activeSelf の言明が落ちる事は、この run では見ていない。
  - T0: 契約・文書ともエラー 0、文書の警告 7 件、差分検査も通過。
  - develop（`e54d447a`）との差分は変更 file の重なりと競合がなく、UICommon・UIView の契約に触れないので取り込まない。
- 全回帰ゲート: 通過（2026-12-26）。head は `a23301baf90600f26598f63a822cb7b6c14e843f`。コマンドは `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <新しい空 directory>`（filter なし）。
  - step は `status=passed`・`exitCode=0`、failure の行なし。XML は total 6,100 / passed 6,036 / failed 0 / inconclusive 0 / skipped 64（明示実行の試験）、root は Passed。コンパイルエラー 0。所要は約 54 分（試験の時間は約 50 分）。
  - Unity は XML の完成の後に終了だけが進まず、見張りが自分の run の Unity を止めた。`stopConfirmed`・`runnerExitedAfterStop` は真で、`stall-note.json` が在る。既知の終了 stall の例外に当たるので通過とする。受容した失敗はない。

## 8. Phase C'

- revision 1 で Toolkit の再接続と uGUI の同層での並びを修正後、下位層の追加で遮断が損なわれる反例が残った。
- 独立レビュー: 完了（2026-12-26、OpenAI GPT-5.6 Luna、Codex CLI、読み取りだけ）。直近の実装とは別の系列で、revision 1 の実装とは同じ系列。固定入力は凍結計画の §1〜§5（§5.1 を除く）、所見を除いた B の結果、完全差分、head の source で、§6〜§8 と発見 C・外部実装レビューの所見は渡していない。§5 の「差し戻しで足した検査」と §2 の例外承認は計画の一部として渡したので、直した箇所の一部は推測できる。
  - 1 巡目（`c258fd1c`）の指摘 1 件（登録時の層を保存した後も、追加の途中で `GetUILayer` を読み直す）は不採用。base も同じ所で同じ回数を呼び、凍結した §4 は呼び出しの回数・時点を変えないと定める。決定記録を返し、担当も同意した。
  - 修正差分（`ee9535f0`）の再確認で指摘なし。未解決の阻害の指摘なし。
- 突き合わせ（独立レビューと発見 C）: 重なる指摘なし。C-1 は発見 C だけが見つけた。
- 証拠の監査: PASS（2026-12-26、OpenAI GPT-5.6 Luna、Codex CLI の新しい session。実装・レビュー・判定に関わっていない。判定とは別の系列で、独立レビューとは同じモデル）。入力は判定 C と同じ evidence bundle、所見を除いた計画と実装結果、head の source と規則。§7・§8 と PR は渡していない。
  - 1 巡目: run の成立、P1〜P16 の定義と赤の理由、証拠と head の対応を認めた。試験の観測の漏れ 3 件を阻害とした（AC4 の新しい個体の入場回数、AC3 の uGUI の OnDestroy の発火、S2 の失敗の後の撤去で ViewOut が呼ばれない事）。
  - 決定記録（版 1）: 3 件とも不採用。AC4 の本文が求めるのは旧い ViewIn が呼ばれない事で、旧い画面の入場 0 回を言明している。uGUI の基底 `UIView` に OnDestroy は無く、既存ライフサイクル試験は `UIToolkitView` の物である。S2 は AC5 と AC8 の試験が ViewOut 0 回を言明している。
  - 2 巡目: 担当が source と計画で確かめ、3 件とも同意した。残る阻害の指摘なし。
- 突き合わせ（判定 C と証拠の監査）: P1〜P16 の読みは一致。残るリスクは既知の物だけ（uGUI の Blocker の生成・設定・整列の例外に試験が無い事、ViewIn が変えた物を自分で戻す義務は文書だけである事、実物のパネルの再読込）。

## 9. Phase D

- 所見の突合: 済み（§8）。
- owner の判断: 2026-12-26 の進行の依頼が、全部 GO なら Ready にして develop へマージし、task の終了と後始末まで行う事を含む。
- harvest: 公開の契約は実装の commit で `06-ui.md`・`05-scene.md`・XML コメントに反映済み。残課題は `SCENE_SYSTEM_PROGRAM.md` の「次の作業」の 5 に移す。
