# UI System 実証スパイク 計画 1（入口）: InGame の上にメニューを 1 枚、出して戻す

## 0. メタデータ

- type: `research`（スパイクの計画と、その結果の記録。**実装キューではない。** Phase C / C' の欄は持たない）
- status: 実行済み（2026-12-31）。Q1・Q2・Q3・Q5 は成立、Q4 は場面 1 の Escape だけ不成立。記録と証拠の照合 1 回を終えた。結果は §7。HC-1 は、owner が 1〜3 を受容し、残す code を `develop` に入れると決めた（§7.9）。残りは、メニューの間に時間を止めるかと、次の計画に進むかの 2 点。
- 親: [地図](UI_SYSTEM_SPIKE_PROGRAM.md)（分け方、題材、仮説、全体の構成の候補、共通の規則）。事実の根拠は [調査記録](UI_SYSTEM_SPIKE_INVENTORY.md)。本文の「地図 §n」「調査記録 §n」は、この 2 つの節を指す。
- 略記: path の略記（`SG/`、`T/` など）と、証拠の印（〔確認〕〔調査〕〔推論〕）の意味は、調査記録 §2.1 に在る。
- スライス: UI-SP-1
- branch: `spike/ui-sp-1-run-plan`（PR #399）。計画の原版は PR #390（`develop` にマージ済み）。
- 調査の base: `c5bed560`（`develop` の head、2026-12-30）
- 実行の base: `8be5d4ca833d847d4ebafda07c9ba84ba7a6af4c`（取り込んだ `origin/develop` の head）
- implementation head commit: 問いの判定は `4ea78a45`（その後は comment 2 行）。`develop` に入れる版は §7.9
- risk: 問いの判定は `research`。`develop` に入れる code は `normal`（地図 §7.6）
- owner: root。created: 2026-12-30。expires: 2027-03-31、または結果を owner が受け取った時点
- harvest to: 結果は、地図 §7.1 の答えの材料と、計画 2〜4 の改稿の入力になる。確定した規約は Architecture の 06 章・05 章へ（地図 §0）。その後に本書を `git rm` する。
- 文書にモデル・製品の担当割当を書かない。
- 引継ぎ票:
  - 次の Phase・役割: owner。PR #399 のマージを決める。HC-1 の残り（時間、次の計画）は、マージの後でもよい。
  - 引き継ぐ commit: この票を含む commit。起動指示と統合 Draft PR の状態ブロックにある SHA を checkout の HEAD と照合し、一致してから始める。
  - 読む範囲: `AGENTS.md`、osm-workflow の Phase B・動作確認の指定文書、osm-unity-editor、Harness README の停止規則、本文 §0〜§6、地図 §4・§5.4・§6・§7.6〜§7.7、調査記録 §2.10・§4。
  - 次の作業: §7.9 の状態を見て、マージするかを決める。
  - 入力と証拠: 本文が固定した入力と §7。証拠はローカル固定済み（未昇格）。取得案内の所在は §7.7（末尾の番号が最も大きい案内を使う）。
  - 必要な権限: Unity Editor に届く環境。
  - 停止規則: §3.3 と、地図 §6.3 の G-1〜G-9。
  - 引き渡さないもの: 計画 2 以降の着手。owner の承認の無い `develop` へのマージ。Framework を変える許可。

## 1. この計画が答える事

- **答える判断:** (1) Scene つきの画面を 1 つ足す道は、制作の単位として実用か。(2) ゲームの入力は、メニューとどう切り替わり、閉じた時に必ず戻るか。時間は、run の前の読みで答えた（§3.5）。
- **目的:** InGame を残したままメニューの根を開閉する道を通し、Scene を足す手数と、入力の切替を実測する。時間は、読みの結論と要求の一覧を残す（§3.5）。
- **仮説（地図 §4）:** H-1（手数の部分）、H-3、H-10（場面 1、2）。H-4 は、run の前の読みで答えた（§3.5）。H-5 は判定しない（HUD に操作できる要素が無いので、観測できた範囲だけを記録する。判定は計画 2）。H-12 は、入力の分の材料を出す。
- **依頼の対応:** 3.1（InGameMenu の開閉）、5.5（入力と Update）、5.6 の場面 1 と 2。
- **作る物:** 根の画面 1 枚（見出しと「閉じる」だけ）。地図 §5.2 の構成のうち、`InGameMenu` の Scene だけを作る。子メニュー、一覧、詳細は作らない。
- **この計画だけで残る物:** 画面を足す手順と手数の実測（計画 2 以降は、この手順を使う）。入力の対（切る・戻す）の形。時間についての読みの結論と、要求の一覧（§3.5）。ここで止めても、この 3 つは使える。

## 2. 論点と代替案: 入力と時間

Q1 の最初の開閉から、OSM の `InputManager` を通す。Scene を足して開閉する手順と、閉じた時の入力復帰を実証するための前提とする。

| 操作 | 経路 |
|---|---|
| メニューを開く | Game の Player map の Menu action を `InputManager` から読む。公開値は level なので、押した瞬間は Game が検出する |
| ゲームの入力を切る | `PlayerScene` が `TrySetMap` で UI map に切り替え、閉じた時に元の map へ戻す。device を直接読む既存の飛行操作は、同じ寿命に合わせて `FlyController.InputEnabled` で切って戻す |
| UI の中の操作 | 既存の UI Toolkit の navigation event と `Button.clicked` を使う。UI module の actions は §3.4 |

**ゲーム進行の停止の候補。**

| | P-0: 止めない（出発点） | P-1: `Gameplay` Layer を pause | P-2: `Time.timeScale = 0` |
|---|---|---|---|
| 止まる物（読み） | 無い。入力を切るので player は動かない | Layer に載っている物だけ（今は VFX の時間） | 物理、scaled の待ちの loop（HUD、streaming）、Library の補間（§3.5） |
| 困る事 | 世界が動き続ける（streaming、VFX） | 今の SampleGame ではほぼ何も止まらない | 入場と退場の補間が進まない。メニューが開かず、撤去もできない（§3.5） |

メニューを P-0 で作る。**P-1 と P-2 は、run で観測しない。** 何が止まり、何が壊れるかは、run の前の読みで答えが出た（§3.5）。止める仕組みは作らない（汎用の Pause System は対象外）。ゲームとして時間を止めたいかどうかは価値の判断なので、owner に返す（HC-1 で決める。P-0 の画面を見れば決められる）。

**依頼 5.5 の論点と、扱う所。**

| 論点 | 扱う所 |
|---|---|
| InGame の操作とメニューの操作の切り替え | UI-SP-1（`InputManager` を通す） |
| 背面の UI への入力の抑止 | UI-SP-2（操作できる親メニューで判定する。H-5）。UI-SP-1 は、HUD で観測できた範囲だけを記録する |
| 入力の二重の消費 | UI-SP-1（Escape。開く入力が、開いた直後の UI にも届くか） |
| 決定とキャンセルの連打 | UI-SP-2、UI-SP-4 |
| focus の移動と復元 | UI-SP-2、UI-SP-3a、UI-SP-4 |
| ゲームの側の Update の停止、UI の側の Update の継続、停止中の UI の演出 | §3.5 の読み（H-4）。run では P-0 だけを見る |
| メニューを閉じた時の復帰の保証 | UI-SP-1、UI-SP-5（H-3） |

## 3. 問いと判定の規則（run の前に固定）

### 3.1 問い

Q1〜Q4 は順に行う。Q5 の入力経路は Q1 の準備で配線し、判定は Q3 と同じ証拠で行う。前の問いが不成立なら、次へ進む前に owner に返す。

| # | 問い | 成立 | 不成立 | 記録する物（合否にしない） |
|---|---|---|---|---|
| Q1 | 空の `InGameMenu` の Scene を、`InGameSession` の `OnDemand` の子として足し、通常の Play の経路（Title から InGame へ入る道）で開いて閉じられるか。**開く** と **閉じる** を分けて判定する | **開く:** 開く操作で個体が Ready に達し、`osm.scenes` の木に `InGameSession` の子として現れる。**閉じる:** 閉じる要求の後、観測の上限（表の下）の内に個体が終わり、木から消える。両方が成立した時だけ、Q1 は成立 | **開く:** 通常の Play の経路では開けず、回避の手順（content の作り直し、登録の手作業など）を足しても開けない。**閉じる:** Ready に達した個体が、閉じる要求の後、観測の上限の内に終わらないか、木に残る。どちらか 1 つで、Q1 は不成立 | 触った場所と手順の全部（調査記録 §2.10 の表と同じ形）。動いた既存の test。2 回目以降の変更（UXML を直して見る）に要る手順と時間。通常の経路が通らず、回避の経路だけが通った時は、**両方の結果**（通常の経路の失敗の中身と、回避の手順） |
| Q2 | 根の View を、Fade + Scale で開閉できるか | 入場の演出が終わって個体が Stable に達する。退場の後に、`UICommon` の登録と Blocker が残らない | 入場が終わらない。退場の後に View か Blocker が残る | 入場と退場の所要 |
| Q3 | ゲームの入力を止め、正常に閉じた時に戻せるか。Escape の二重の処理は起きるか。**4 通りの試行**で見る（開く前の cursor の lock が有・無 × 閉じ方がボタン・Escape。§3.4） | 4 通りの全部で、次が成り立つ。開いている間、移動の key と視点の操作を実際に与えても、player が動かず、向きも変わらない。閉じた後、入力の有効・無効と cursor の lock の両方が、開く前と同じ値に戻る。閉じた後に同じ操作を与えると、移動と視点のそれぞれの反応が、開く前と同じになる（期待は表の下）。開く key と Escape を、開いた直後の UI と `FlyController` が二重に処理しない | 4 通りのどれか 1 つで、入力か lock が開く前の値に戻らない。移動か視点の反応が、開く前と違う。開いている間に、player が動くか、向きが変わる。Escape を 2 つの側が処理した（log で判定する。最後の lock の値が偶然一致していても、不成立） | 試行ごとに、開く前・開いている間・閉じた後の、入力の有効・無効と lock の値、player の位置と向き。Escape を処理した側と、その frame（最後の setter が結果を隠すので、結果だけでなく処理の順を残す）。書き口を足した場所 |
| Q4 | 開閉の連打、開いている途中で閉じる、閉じている途中で開く、のそれぞれで、最終状態は期待どおりか | 3 つとも §3.2 の期待に収束する（test） | 1 つでも収束しない。残った物が在る | 閉じている途中の開く要求を落とさなかった時に、Scene System が何をするか（次の世代を作る、という読みの確認） |
| Q5 | `InputManager` の Action Map を、`InGameSession` の子として受理された `InGameMenu` 個体の寿命に結びつけられるか | Menu action で開き、Q3 の 4 通り全部で、同じ子個体の開始から終了まで UI map を保ち、`WhenEnded` で元の map に戻る。途中終了・失敗・拒否・親の終了も §3.4 の条件を満たす | Framework の変更を要する。または親子の対応、map の切替・復帰、終了経路の条件のいずれかが成立しない | Game が書いた配線、押した瞬間の検出、`SetInteractionState` の渡し手 |

- どの問いも、Editor の不調などで実行できなかった時は `判定不能` とし、理由と、答えを得るのに要る物を書く。観測そのものに失敗した時（木の出力が取れない、log が欠けた、など）も `判定不能` で、不成立とは分ける。
- **観測の上限。** 各要求の発行から実時間 10 秒を上限とし、`Stopwatch` 等の単調な時計で測る。Q1 は開く要求から Ready と子の出現まで、閉じる要求から `WhenEnded` と木からの消失までを別々に測る。回避経路も同じ上限で別に記録する。Q2 は開く要求から Stable までと、閉じる要求から登録・Blocker の消失まで、Q4 は各試行の最後の操作から収束までを見る。開く要求が Ready に達しない場合は、Q1 の回避条件も照合して判定する。観測が欠けた場合は上の判定不能の規則を当てる。自動の test は既存のシグナル待ちと timeout に従う（`Task.Delay` と `Thread.Sleep` は使わない）。
- **Q3 と Q5 の期待。** 移動と視点を分けて判定する。`FlyController` は、lock が無の時に mouse の視点だけを止める（`Update`。`SG/InGame/InGameSession/PlayerScene/FlyController.cs:115-139`）。移動の key は、入力が有効なら、lock に関わらず効く（`FixedUpdate`。`:141-175`）。ボタンで閉じる試行と Escape で閉じる試行の両方に、下の表を使う。各操作の反応が、開く前と 1 つでも違えば不成立である。

  | 状態 | W による移動 | mouse の横の移動による旋回 |
  |---|---|---|
  | 開く前と、閉じた後（入力が有効、lock が有） | 在る | 在る |
  | 開く前と、閉じた後（入力が有効、lock が無） | 在る | 無い |
  | メニューが開いている間（入力が無効） | 無い | 無い |

- Q3 と Q5 は同じ 4 試行を使う。Q3 は飛行の停止・復帰と Escape、Q5 はその証拠で親子と Action Map の切替・復帰の順序を照合し、終了経路の境界は §5 の限定 test で確認する。
- 初稿の Q6（時間を止めても入場が終わり、HUD の更新が続くか）は、run の前の読みで答えが出たので、run から外した（§3.5）。
- Q1 の「手数が重いか」は合否にしない。数を記録し、重さは HC-1 で owner が判断する。

### 3.2 期待する最終状態（Q4）

| 場面 | 期待 |
|---|---|
| 開閉の連打 | 「メニューが無く、入力がゲームに在る」か「メニューが 1 つ在り、操作できる」のどちらか。メニューの個体が 2 つ在る時間が無い |
| 開いている途中で閉じる（地図 §6.5 の場面 1） | メニューは無い。入力はゲームに戻る。View と Blocker が残らない |
| 閉じている途中で開く（場面 2） | 開く要求を捨てる。閉じ終わるまで、開く入力を受けない。閉じ終わった後の入力では、新しく開ける |

場面 2 の期待を「捨てる」にしたのは、望まない再表示を避ける側が安全だからである。HC-1 で owner が「続けて開いてほしい」と判断したら、期待を変えて記録する。

### 3.3 停止条件

- Q1 が不成立。または、開くたびに content の作り直しが要るなど、手順が重い。→ 止めて owner に返す（Scene の数を減らす向きを含めて）。
- Framework を変えないと先へ進めない。→ 止めて、台帳に理由と最小の範囲を書く（地図 §6.2）。
- `InputManager` の経路が成立しない、または規模が見込みの約 2 倍を超える。→ 止めて owner に返す（地図 §6.3 の G-7）。
- 既存の不具合と確かめた物を見つけた。→ owner に知らせる。直すのは別の `slice` にする。
- Unity の終了の stall に当たった。→ `tools/Harness/README.md` の停止規則に従う。

### 3.4 開閉の入力と観測点

- 開く key は keyboard の `M`。Game の Player map の Menu action を `InputManager` 経由で読み、立ち上がりで要求を出す。閉じる途中の再開要求は落とす。開き直すには解放後の新しい押下を要する。
- `UIScene.unity:240-244` の参照先は、Input System 1.20.0 同梱の [DefaultInputActions.inputactions](https://github.com/Unity-Technologies/InputSystem/blob/1.20.0/Packages/com.unity.inputsystem/InputSystem/Runtime/Plugins/PlayerInput/DefaultInputActions.inputactions)（隣の meta の GUID は `ca9f5fa95ffab41fb9a615ab714db018`）。`BootstrapUiCommonLoader.cs:169-176` が module を新設する経路でも、同版の `InputSystemUIInputModule.OnEnable` → `AssignDefaultActions` が同じ既定 actions を割り当てる。Game の `InputSystem_Actions.inputactions` に Menu action を置く。
- 既定の UI map の `Navigate` は WASD・矢印・gamepad の左右 stick と d-pad・joystick の stick。`Submit` / `Cancel` は `*/{Submit}` / `*/{Cancel}` で、keyboard では Enter / Escape、gamepad では south / east button（同版の `Keyboard.cs` と `Gamepad.cs`）。`Tab` と Shift+Tab は UI Toolkit の順次フォーカス移動（UnityCsReference `6000.6.9f1` の `KeyboardEvents.cs:358-369` と `VisualElementFocusRing.cs:372-382`）。`M` はこの割り当てにも、`FlyController.cs:115-174,203-214` の Escape・WASD・矢印・Space・左 Ctrl・C・左 Shift・F1〜F4 にも含まれない。
- 開く要求は `PlayerScene` が所有する。`SceneBase.ParentScene`（`SceneBase.cs:154`）で得た実個体 `InGameSession` を渡し、`Scenes.AddChild(parent, "InGameMenu")` とする。直接の子を要求する契約は `SceneDirector.Instances.cs:38-68`。先例は `HpGaugeScene.cs:48-53` の `AddChild` と `ConfirmDialogScene.cs:47-51` の `Remove(Self)`。閉じるボタンと UI Toolkit の `NavigationCancelEvent` は同じ個体の閉じる要求へ繋ぐ。hook の中で子の Ready を待たず、実行の継続側で個体の `WhenEnded` を読む。
- 入力の切替は `PlayerScene`、View は Modal、時計は P-0。PR #387 の実装予定に `InGameSessionScene.cs` と HUD があるため、`InGameSession` 側に開く処理を置く比較は見送る。G-8 を守る。
- 開く前の 2 状態は「入力が有効・lock が有」と「入力が有効・lock が無」（先に Escape を 1 回押す）。`FlyController.InputEnabled` の setter は active/enabled の間に lock も同じ値にする（`FlyController.cs:37-50`）。Escape は入力チェックより前に lock だけを反転する（`:115-127`）。入力と lock をそれぞれ保存し、setter の作用を踏まえた順で両方を復帰する。要求を受け付けてから復帰するまでの条件は下の表に従う。同じ Escape の frame 内に復帰が先に走る場合も、飛行側の toggle を抑止できるようにする。Q3/Q5 は準備完了後に、メニュー以外の入力切替（F1〜F4 の teleport 等）が進行していない状態から試す。
- `InputManager` の生成・登録・破棄は `PlayerScene` 側で行う。`EditorBuildSettings.asset:13` が Game の asset を project-wide actions に指定しているため、既存の Input System 参照を持つ InGame から `InputSystem.actions` の複製を取り、`InputManager` に渡す。`TryRegister` と `SetInteractionState` の渡し手をこの所有者に置き、終了時に manager を Dispose して複製を破棄する。既定の UI module は §3.4 の独立した actions を使う。Action Map の切替と復帰は、以下の条件で判定する。
- **Action Map を結ぶ寿命。** `PlayerScene` と `InGameMenu` は同じ `InGameSession` の子である。開く側の `PlayerScene` が map・飛行入力・lock の元の値を保存し、開く要求を出す時に UI map に切り替えて飛行入力を止める。受理された `SceneRequest.Instance`（`SceneRequest.cs:85-98`）の `Parent` を、要求に渡した親個体と照合し、その子個体の `WhenEnded` に復帰を結びつける。実行時の照合には個体参照を使い、証拠には `ISceneInstance.Sequence`（`ISceneInstance.cs:20-27`）を残す。

  | 終わり方 | Q5 で確かめること |
  |---|---|
  | ボタン・Escape で閉じる | 入場から退場中まで UI map を保つ。同じ子個体の `WhenEnded` の後、元の map・飛行入力・lock に 1 回戻る |
  | 入場途中に閉じる・Ready 前のロードに失敗する | 受理された個体の `WhenEnded` を待つ。親と Player が継続している場合は、元の map・飛行入力・lock に 1 回戻る |
  | 拒否または例外で子個体を得ない | 拒否・例外が確定した時点で切替を解消する。親と Player が継続していれば元の値に戻る |
  | `InGameSession` ごと閉じる | 親または Player が閉じ始めていれば、子の終了の継続から map・飛行入力・lock を復帰しない。`PlayerScene` の撤去で manager の登録と actions の複製を解放する |

  親の撤去は Player 側の撤去 hook に先行しうるので、復帰時は親と自分の個体の `IsAvailable` を照合する。閉じ方の違いは子の終了理由と併せて記録する。複数の画面が同じ map を切り替える場合の優先順位は、階層を扱う計画 2 で検討する。

- **ログの仕込み先。** `FlyController.Update` の Escape 分岐で、lock を実際に反転する直前と、メニューによる抑止で分岐を抜ける時を区別して記録する。`InGameMenuView` の `NavigationCancelEvent` から閉じる要求を受理した所にも記録する。双方で `Time.frameCount`、処理側、入力、結果（処理・抑止）を残し、同一試行内の出力順を保持する。`PlayerScene` 側では Menu action の立ち上がりによる要求、map の切替、終了と map・入力・lock の復帰を記録する。開いた直後は M の押下で UI の閉じる要求が出ていないことも照合する。同じ試行番号で、親と子の `Sequence`、UI map への切替、要求と受理、閉じる要求、`WhenEnded` の結果と復帰または撤去を対応付ける。個体が作られなかった場合は要求の拒否・例外と切替の解消を記録する。

### 3.5 run の前に読みで閉じた問い: 時間（初稿の Q6、H-4）

初稿の Q6 は、「`Time.timeScale = 0`（P-2）でも、メニューの入場は終わり、HUD の更新は続くか」だった。PR #390 のレビューが、lock された版の source を読んで答えを出した。起草者も、同じ行を pin の commit で読んで確かめた（2026-12-30）。**答えは、入場も HUD の更新も不成立である。run では観測しない。**

| 物 | 従う時計 | 根拠 | 印 |
|---|---|---|---|
| Library の補間（`LMotion.Create(...).ToUniTask(ct)`。scheduler の指定なし） | scaled（`Time.timeAsDouble`） | LitMotion `2053ef5c` の `MotionScheduler.cs:12`（既定は `Update`）、`:67`（`Update` は `MotionTimeKind.Time`）、`MotionDispatcher.cs:100`。pin は `unity/Packages/packages-lock.json` | 〔確認〕 |
| HUD の loop（`UniTask.Delay(100, cancellationToken: ct)`） | scaled（`Time.deltaTime` の累積） | `SG/InGame/InGameSession/InGameUI/InGameUI.cs:142`。UniTask `e5acc106` の `UniTask.Delay.cs:147-157`（既定は `DelayType.DeltaTime`）、`:807` | 〔確認〕 |
| Runner の巻き戻しの進み具合 | 実時間（`Stopwatch`） | `UIS/Behaviors/BehaviorRunner.cs:348-351` | 〔確認〕 |
| USS の transition | 実時間（`Time.realtimeSinceStartupAsDouble`）。差し替える口（`TimeSinceStartupFunc`）は internal | UnityCsReference `6000.6.9f1` の `Modules/UIElements/Core/Panel.cs:792`、`:825`、`StylePropertyAnimationSystem.cs:1781` | 〔確認〕 |

読みからの帰結は、次である〔推論〕。1 行ずつは source だが、繋げたのは読みで、実行していない。

- **入場。** P-2 では入場の補間が進まず、`ViewIn` が終わらない。個体は Stable に着かず、新しく登録した Update の要素の活性化が、全体で止まったままになる（調査記録 §2.6）。
- **撤去。** `ViewOut` の補間も scaled で、進まない。`ViewOut` は取り消せないので（調査記録 §2.2）、メニューを撤去できず、祖先の InGame も抜けられない。
- **HUD の更新。** polling の loop が止まる。上の表の 4 つのうち、動き続けるのは、USS の transition と、Runner の巻き戻しの進み具合の計算である。
- **P-1**（`Gameplay` Layer の pause）で止まるのは、VFX の時間だけである（調査記録 §2.7）。入場と HUD は止めないが、世界も止めない。

この結論から、次を決めた。

- **P-1 と P-2 を、run で観測しない。** 結果が source で決まっている。P-2 の run は、撤去できない個体を Editor に残す恐れも在る。`Time.timeScale` は、Architecture 26 章（設計方向のメモ。未実装）が UpdateSystem の外の時計として扱う「Unity 素の時間」の倍率で、Framework の止め方の候補に入っていない（`unity/Assets/Docs/Architecture/26-update-async-time-authority.md:56-59`）。
- **Library の補間に時計の指定を足す試作は、行わない。** 1 つの画面の中に、scaled の時間（補間）と実時間（巻き戻しの進み具合、USS）が、もう混ざっている。使う側が時計を選ぶ口も、VFX（`TimeLayerId`）、Script（`ScriptCommandTimeSource`）、Update（`UpdateFrameContext` の `DeltaTime` と `UnscaledDeltaTime`）に別々に在る。補間に足すと、同じ形の 4 つ目になる。「UI がどの時計に属すか」は、口を 1 つ足して決まる事ではない。時間の権威の再検討（地図 §7.3 の分類 6）である。
- **スパイクが時間について出すのは、観測ではなく要求である。** メニューの間に動いていてほしい物と、止まってほしい物の一覧を、P-0 のまま書く。計画 1 の分は、HUD の polling、入場と退場の演出、世界の streaming、player である。計画 3 が Item の Runner と hover を足し、UI-SP-6 がまとめる。
- P-0 の run の中で、上の表と合わない振る舞いを見た時は、その事実を記録して、この節を直す。

確かめていない事: 上の帰結を、実行で確かめていない。UI Toolkit は、Core の module の上の 3 か所だけを読んだ。

## 4. スライス UI-SP-1 InGameMenu の開閉

- **目的:** InGame を残したままメニューの根を開閉する道を通し、Scene を足す手数と、入力の切替を実測する。時間は、読みの結論と要求の一覧を残す（§3.5）。
- **検証仮説:** H-1（手数の部分）、H-3、H-10（場面 1、2）。H-4 は、run の前の読みで答えた（§3.5）。H-5 は判定しない（HUD に操作できる要素が無いので、観測できた範囲だけを記録する。判定は計画 2）。H-12 は、入力の分の材料を出す。
- **問い:** §3.1 の Q1〜Q5。初稿の Q6 は、run の前の読みで閉じた（§3.5）。
- **実装範囲:** 根の Scene・View・ViewModel・UXML。SceneGraph の node と生成。factory の 1 行。開く入力を読む小さな Update の要素。ゲームの入力を切る書き口。確認用の操作（開く、閉じる）。
- **対象外:** 子メニュー、list、止める仕組み、飛行の入力を `InputManager` へ移す作業、gamepad の対応の完成。
- **先行依存:** owner の着手指示は受領済み。実行には Unity Editor に届く環境が要る。
- **変更対象候補:** 新規の `SG/InGame/InGameSession/InGameMenu/`。`unity/Assets/SceneGraphData/` と、生成物の `unity/Assets/OneStarMakerCommon/SceneMap/`。Addressables の group。`SG/DependOnAll/GameSceneFactory.cs`。開く側として `SG/InGame/InGameSession/PlayerScene/PlayerScene.cs` と `PlayerScene/FlyController.cs`。test は `SG/Tests/`。Menu action は `unity/Assets/InputSystem_Actions.inputactions`。
- **Framework 変更の必要性:** 無い見込み。時間の不足（N-7）は、§3.5 の読みを証拠にして台帳に書く。Library の補間に時計の指定を足す試作は、行わない（§3.5）。
- **完了条件:** Q1〜Q5 のそれぞれに判定と証拠が在る。「メニューを 1 つ足す」の手数の表（1 回目。地図 §6.6）が埋まっている。場面 1 と 2 の最終状態が記録されている。時間の要求の一覧（§3.5）の、計画 1 の分が在る。入力を切る書き口について、台帳の「作用の形」（保持者、対象、寿命。地図 §6.2）が書いてある。
- **自動テスト:** Scene の木の test（実物の `UICommon` の上で、根を開いて閉じる、途中で閉じる、閉じている途中で開く、連打）。開いた側の単体（入力を切る・戻すの対が、どの終わりの理由でも閉じる。開く前の lock が有と無の両方から）。根の ViewModel の単体。Scene を足した事で動く既存の test（期待表や hash を持つ物。調査記録 §2.10 の表の 10）の限定 run。
- **Unity Editor 上での確認事項:** §5 の手順。
- **人間による確認が必要な事項:** HC-1（§5）。
- **想定リスク:** 通常の Play の経路で新しい Scene を開くまでに、content の build や登録の手順が要る。既存の期待表の test が動く。PR #387 が実装に入ると同じ InGame に変更が進む（§6、地図 §7.7）。
- **相対的な作業規模:** 中（基準）。
- **次の計画への引き継ぎ:** Scene を足す手順（2 つ目からそのまま使う）。開いた側の形（入力の対）。画面を起動して確かめる道。`InputManager` の配線と map 復帰の結果。時間の要求の一覧。
- **計画を変える条件:** Q1 が不成立か、手順が重い時は、以降の計画で Scene の数を減らして S-B（地図 §5.1）に寄せるかを owner に返す。入力経路と規模の停止条件は §3.3。

## 5. 実行条件と人間の確認

- **環境:** Unity Editor に届く環境。Unity の版は `unity/ProjectSettings/ProjectVersion.txt`。Editor の操作は `.agents/skills/osm-unity-editor/SKILL.md` に従う。
- **自動の test と置き場。** `SG/Tests/App/`（既存 asmdef `SampleGame.Tests`）に `OneStarMaker.Tests.SampleGame.InGameMenuSceneTests`（実物の `UICommon` と `SceneDirectorTestBase`、Q1 の開閉と Q4 の 3 場面）、`OneStarMaker.Tests.SampleGame.InGameMenuInputTests`（入力と lock の復帰、正常・途中終了・失敗・親の終了、同じ frame の Escape の扱い）、`OneStarMaker.Tests.SampleGame.InGameMenuViewModelTests`（閉じる要求と ViewModel の寿命）を足す。`InGameMenuInputTests` は Menu action の押下 edge と §3.4 の終了経路を確認する。子の終了前は UI map のまま、同じ個体の終了後に復帰が 1 回、子のいない拒否・例外では即時解消、親の終了では入力再有効化なしで登録が解放されることを観測する。終了や遷移はシグナルと手動完了の代役で進める。
- **既存の限定対象。** `SampleGame.Tests.Editor.Build.SampleGameUnitLayoutTests` は実 map から materialize した定義と配置の期待表を検査する。InGameMenu の payload が `InGameScene` 単位、定義が `common` に入る見込みを照合する。`SampleGame.Tests.Editor.Build.SampleGameBuildPurposesTests` は `spring-planner-whitebox` の 70 件を固定している。非季節の Full payload が 1 件加わる見込みを、選択結果の差で確認してから件数と対象の期待に反映する。`OneStarMaker.Tests.SampleGame.GameSceneFactoryTests` と `ReferenceFlightWiringTests` は変更する factory と Player の配線・撤去を参照する。`OneStarMaker.Tests.Streaming.PlayerWorldReadySequenceTests` で入力を有効にする既存の順を確認する。`OneStarMaker.Tests.InputSystem.InputManagerTests` と `InputSystemOfflineTests` も対象にする。
- **hash の影響。** 新しい Scene と map を含む content の revision・manifest digest は、その build の成果物から取る。`BuildContentDirectoryIntegrationTests` は独自の fixture の manifest とファイルの hash を実行時に比較する。`PlayerInputFilesTests` と `SampleGameUnitReleaseBatchTests` も fixture が入力で、実 map の固定 digest の更新は発生しない。実 map を読む限定対象に固定 digest は見当たらない。
- **限定 run。** [Harness README](../../tools/Harness/README.md) の停止規則と runner の成功契約に従う。下の EditMode と offline の限定 run を行う。各 run の `step.json`、XML の対象 class と件数・合否、実終了を照合する。全回帰は流さない。

  ```powershell
  pwsh -NoProfile -File tools/run-tests.ps1 -Platform EditMode -WithGraphics -Filter '^(OneStarMaker\.Tests\.SampleGame\.(InGameMenu(Scene|Input|ViewModel)Tests|GameSceneFactoryTests|ReferenceFlightWiringTests)|OneStarMaker\.Tests\.Streaming\.PlayerWorldReadySequenceTests|SampleGame\.Tests\.Editor\.Build\.SampleGame(UnitLayout|BuildPurposes)Tests|OneStarMaker\.Tests\.InputSystem\.InputManagerTests)\.' -OutputRoot "$runRoot/editmode"
  dotnet run --project tools/InputSystemOfflineTests/InputSystemOfflineTests.csproj
  ```

- **Editor での手順:**
  1. **Q1。** `spring-full` の Built 経路を選び、通常の Play ボタンから Title → Home → InGame へ入る。Play の由来（選んだ revision と実際の供給元）を記録する。新しい map・payload が届かない時は失敗を保存し、`OneStarMaker/Play Entry` の Verify（Architecture 35 章の Full build → publish → install → Play）を回避経路に使う。更新した revision が通常の Built 経路でも使えるかを確かめ、経路ごとの結果を残す。開く要求・Ready・閉じる要求・終了の時刻と個体を記録し、`osm.scenes` で開いている時と閉じた後の木を取る。
  2. **Q2。** Modal で Fade + Scale の入退場を観測し、Stable への到達と登録・Blocker の消失を記録する。
  3. **Q3 と Q5 の 4 通りの試行。** 開く前の lock が有（通常）と、無（先に Escape を 1 回押す）のそれぞれで、`M` で開き、ボタンで閉じる試行と Escape で閉じる試行を行う。試行ごとに、開く前・開いている間・閉じた後に W（移動）と mouse の横の移動（旋回）を別々に与え、player の位置と向き、入力の有効・無効、lock、`InputManager.ActiveMap` の値を記録する。期待は §3.1 と §3.4 の表。Escape の処理側と frame に加え、親子の連番、子の終了と map 復帰の順を §3.4 のログで照合する。
  4. **Q4。** 開閉を連打し、遷移中の各場面は §3.2 の順序が作れる代役付き test で確かめる。
  5. メニューを出したまま（P-0）、後ろで動いている物を見る（HUD の表示、世界）。§3.5 の要求の一覧の材料にする。**HUD の表示が止まって見えても、更新が止まったとは判定しない。** 入力を切って、セルのロードが落ち着くと、polling が続いたまま、表示は変わらなくなる（`SG/InGame/InGameSession/InGameUI/InGameUI.cs:111-142`）。
  6. HUD へ focus が移るか、決定が届くかは、観測できた範囲だけを記録する（H-5 は判定しない。HUD は label が中心で、操作できる要素が無い。`SG/InGame/InGameSession/InGameUI/InGameHudView.cs:27-64` と `InGameHud.uxml`）。
- **証拠。** Git 管理外の `artifacts/ui-sp-1/<run-id>/` を `$runRoot` とする。run-id は UTC の `yyyyMMddTHHmmssZ` と head の短縮 SHA をハイフンで繋ぐ。`run.md` に SHA・設定・経路・時刻・試行番号とファイル名の対応、`q1-steps.md` に手数と 2 回目の編集の実測、`editor.log` に Escape と要求・終了の生ログ、`q1-scenes-open.json` / `q1-scenes-closed.json` に木（通常・回避で試行を分ける時は末尾に試行番号）を置く。`q3-q5-01.mp4` から `q3-q5-04.mp4` に各試行（連続画像なら同じ stem の directory）を置く。`editmode/` に runner の原本、offline 結果は `input-offline.log`。HC-1 の観察は `hc-1.md` に対象版・観察者・操作・結果を残す。
- **保存と取得。** 地図 §6.4 と [レビュー証拠の規約](../../.agents/skills/osm-workflow/references/review-evidence.md#保存先とリモートへの配布) に従い、原本から非秘密のファイルを明示して task `ui-sp-1` の Evidence に stage し、取得側が fetch と閲覧を確かめる。同一 PC の設定済み開発領域での stage/fetch は [Artifact Storage の事前承認](../../tools/Artifacts/README.md#エージェント操作の事前承認) の範囲。別 host/Cloud への配布は同規約の到達性と承認を確認し、未成立なら原本を保持して引渡しの未完了を記録する。取得案内の所在だけを §7 に書く。
- **記録の確認:** 実装した担当とは別の担当が、§7 の結果が生の証拠と合うかを 1 回確かめる。

**人間の確認 HC-1（計画の終わり）。** owner が Editor で、上の手順の 1、3（通常の lock からの 2 通りだけでよい）、4 の開閉の連打、5 を自分で行う。

| 判断する事 | 材料 | この判断で決まる事 |
|---|---|---|
| Scene を足す手数は許せるか | Q1 の手数の表、動いた test、反復に要る手順と時間 | 以降の計画で、Scene の形をどこまで使うか |
| 開閉の感触 | 自分の操作 | 演出と key の出発点を変えるか |
| メニューの間、時間を止めたいか | 自分の操作（P-0 の画面。メニューの後ろで世界が動いている）。§3.5 の読みと、要求の一覧 | 止めたいなら、時間の権威の再検討（N-7。地図 §7.3 の分類 6）を、今後の候補のどこに置くか |
| 次に進む計画 | この計画の結果の全部 | 計画 2、計画 3、止める、のどれか（地図 §2.3） |

## 6. run 前の固定と実行の入口

1. 引継ぎ元 `17ea13c715fa4b3e7fbad798fe74aafed6adeb4d` を起点に統合 branch を切り、§0 の `origin/develop` を merge した（fast-forward）。直後の `docs/handoff/UI_SYSTEM_SPIKE_*.md` は引継ぎ元と同一。owner の着手指示を受領済み。
2. 調査記録 §4 の 2・5・13 の、計画 1 が使う範囲を読み直した。決定と残る確認は下記。実行担当は §0 の照合のあと、Editor に届く環境で `pwsh tools/workflow-task.ps1 start -Task ui-sp-1` で記録を開始する。この文書固定の Cloud では store が `store-root-unavailable` を返したため、記録の開始は実行環境で行う。
3. **Q1 を行う。** §3.4 の Menu action と `InputManager` の配線を用意する。空の `InGameMenu` を `InGameSession` の下に足し、通常の Play の経路で開いて閉じる。下の表と §5 を使い、実際に触った場所、build・install の有無、手順、所要を記録する。§3.3 の停止条件を当ててから Q2〜Q5 に進む。

### Q1 の手順の見込み

調査記録 §2.10 の 10 項目を当てはめた読みの基準。実測では各行に実際の操作・対象・所要を対応させ、手戻りと UXML を直す 2 回目の手順も残す。

| # | 作業 | 触る場所と見込み |
|---|---|---|
| 1 | Scene class、View、ViewModel、UXML | `SG/InGame/InGameSession/InGameMenu/` の `InGameMenuScene.cs`、`InGameMenuView.cs`、`InGameMenuViewModel.cs`、`InGameMenu.uxml`。Q1 は寿命を通す最小の中身 |
| 2 | Scene の実体 | 同じ folder の `InGameMenu.unity` に View component と `_visualTreeAsset` の配線を作る |
| 3 | node | `unity/Assets/SceneGraphData/Nodes/InGameMenu.asset`。非季節の Full payload 1 件、`OnDemand` |
| 4 | edge と配置 | `unity/Assets/SceneGraphData/Graphs/Total.asset` に `InGameSession → InGameMenu` を置き、既存の生成経路を使う |
| 5 | SceneResource と親子 | `unity/Assets/OneStarMakerCommon/SceneMap/InGameMenu.asset` と、同じ folder の `InGameSession.asset` の子の参照 |
| 6 | Map | 同じ folder の `SceneResourceMap.asset` に 1 行。インストール済み map への反映は §5 の Play で確認 |
| 7 | Addressables | `unity/Assets/AddressableAssetsData/AssetGroups/Default Local Group.asset` に Scene payload の entry。UXML は Scene の参照に含む |
| 8 | Factory | `SG/DependOnAll/GameSceneFactory.cs:91-130` の identity switch に 1 行 |
| 9 | 開閉と名前 | `PlayerScene.cs` と同じ folder の `InGameMenuInput.cs`（Menu action の読み取りと Update 登録・解除）、Game の `InputSystem_Actions.inputactions`。開く側・node・factory は `InGameMenu`。閉じる側は自分の個体を Remove。入力切替の既存側は `FlyController.cs` |
| 10 | Content と test | `spring-full` の選択と §5 の限定対象を照合。定義は `common`、実体は既存 `InGameScene` 単位の見込み。選択・登録と反復の手順を記録 |

新規候補は表の 1〜5・9 の新規ファイルと §5 の 3 test。folder と各 `.meta` を含む repo 相対の最長は `unity/Assets/SampleGame/InGame/InGameSession/InGameMenu/InGameMenuViewModel.cs.meta` の 83 文字（予算 150）。実行 checkout は末尾の区切り込みで 109 文字以内とし、runner で出力も含めて確かめる。

### 決定記録

- PR #390 の head は引継ぎ元と一致し、現在は `develop` にマージ済み。統合 Draft PR の差分は run 前の固定から始まる。
- #387 は Draft・OPEN（head `2458c7a7`）。現差分は `SEASON_PASSAGE.md`、`SEASON_WORLD_DESIGN.md`、Architecture 20 章。実装予定の Session と HUD は `PlayerScene` 起点と G-8 で避ける。`InputManager` の生成は既存 asmdef の参照で書ける `PlayerScene` 側に置く。`SampleGame.DependOnAll` は Input System を直接参照せず、#387 の予定する `AppInitializer.cs` も避けられる。ほかの Open PR（#358、#296）の公開差分は SampleGame/InGame、Runtime/UISystem、Runtime/InputSystem、SceneGraph asset、Addressables group に届かない。実行開始時に、最新の公開差分を同じ範囲で照合する。
- `Tab` を `M` に替えた。UI Toolkit のフォーカス移動との重なりを避ける（§3.4）。Escape の処理順は終値で隠れるので両側のログを指定した。移動と視点の期待は現行の Update・FixedUpdate と一致した。owner の指示で最初の開閉から `InputManager` を前提にした。Q3 と Q5 は同じ 4 試行を使い、飛行の停止・復帰と map の切替・復帰を記録する。
- owner の指示で、Action Map の切替を `InGameSession` の子個体の寿命に結びつけることを Q5 の判定に入れた。通常の 4 試行と終了経路の限定 test で、同じ個体の終了と復帰の順、親の撤去時に復帰しないことを確かめる。
- 観測上限は出発点の実時間 10 秒に固定した。個体の所要を測る区間を準備・content の作り直しから切り出せるため、事前の比較 run を要しない。LitMotion `2053ef5c` と UniTask `e5acc106` の pin、HUD の待ち、Runner の時計、Update 活性化の gate は読み直して一致した。HUD の参照範囲は overlay まで広げた。Update の例外については調査記録 §2.12 の 7 から事実が進み、現行 `SequentialUpdateExecutionBackend.cs:22-57` は同期の managed callback ごとに失敗を記録して後続要素を回す。
- Built の Play は選んだ installed revision の map を使う。現在の Editor 既定は Source（Architecture 35 章）なので、Q1 の Content Directory は Built と明示した。単位の見込み、件数の期待、限定 filter、証拠の名前、path 予算を §5・§6 に固定した。
- 読みで閉じたのは actions の実体と割り当て、Tab の重なり、content 単位と test への影響の特定。残るのは、実 Editor での device からの navigation/focus、通常の Play と回避で要る作業・件数の実測、開いている子だけで起動できるか、世代・終了時の実挙動、Q1〜Q5 の観測と HC-1。H-4 の時計の結論は §3.5 の読みを使う。
- owner の判断待ち: なし。

## 7. 結果

実行: 2026-12-31。実装 `957bf246`、修正 `4ea78a45`（その後の実装の差分は comment 2 行だけ）。Unity 6000.6.9f1 の Editor の Play、`spring-full`。入力は全て Input System への合成で、人の手の操作と Player（実行物）では確かめていない。

### 7.1 判定

| # | 判定 | 観測 |
|---|---|---|
| Q1 | **成立**（経路 Built だけ、回避の手順が要る） | §5 で決めた経路 Built は、Scene を足した直後だと、installed の revision の map に行が無く、`SceneResource not found: InGameMenu` で開けない。Verify（Full build、約 4 分半）を 1 回通すと、開く・閉じるが上限の内に終わり、木に現れて消えた。親は、同じ試行の log の `Parent`（`InGameSession` の `Sequence` と一致）で照合した。その後は、build なしの通常の Built でも同じだった。経路の比較は表の下 |
| Q2 | **成立** | 開く要求から Ready まで約 0.25〜0.26 秒、閉じる要求から消えるまで約 0.26〜0.28 秒。開いた後の状態は Stable。閉じた後、Modal の層に View も Blocker も残らない |
| Q3 | **成立** | 4 通りの全部が §3.1 の表のとおり。開いている間は W でも mouse でも位置と向きが変わらず、閉じた後は入力・lock・W と mouse の反応が開く前と同じ。Escape で閉じた frame に、飛行の側の lock の切替は起きない |
| Q4 | **不成立**（場面 1 の Escape だけ） | 場面 2 と連打（間隔 5 通り、各 20 回）は §3.2 の範囲に収まり、メニューが 2 つ在る時間は無い。ただし連打の 2 通り（間隔 25・45 frame）は、最後の Escape が入場の途中に当たり、開いたまま終わった。原因は場面 1 と同じである。場面 1 は、閉じるボタンの click と、閉じる要求を直接出す test では収束する。**入場の途中の Escape は届かず、メニューが開いたまま残る** |
| Q5 | **成立** | 4 通りの全部で、同じ子の個体の開始から終わりまで UI map を保ち、`WhenEnded` の後に Player map へ 1 回戻った。入場の途中の終了・ロードの失敗・拒否・例外は、限定の test で §3.4 の表のとおり。親の終了は、メニューを開いたまま `InGameSession` を撤去する Play で確かめた。map・飛行の入力・lock は戻らず、manager の登録が外れ、actions の複製は次の frame に破棄されて残らない。Framework の変更は要らなかった |

**Q1 の経路の比較（Scene を足した直後）。** Built は前に作った content の map を読むので、Scene の行が無い。Source と Built + local edits では、Full build は要らなかった。owner の質問を受けて、InGameMenu を含まない revision（`20261213T030356752Z-…`）だけを置いた cache で足した観測で、各 1 回である。

| 経路 | 結果 | Play の要求から Play に入るまで |
|---|---|---|
| Source（Editor の既定。始めたい Scene を開いて Play する） | 開閉できた。content の build なし | 約 2 秒 |
| Built | 開けない | — |
| Built + local edits（保存済みの Scene を開いておく） | 開閉できた。上書きは InGameMenu の Scene と `SceneResourceMap` の 2 件だけ | 約 30 秒（build の温まった PC） |
| Verify（Full build） | 開閉できた | publish まで約 4 分半 |

**Q4 の理由。** `UICommon` は、`ViewIn` が終わるまで初期 focus を置かない（`UICommon.cs:424-425`。まだ見えないボタンを決定の対象にしないため）。観測でも、入場の間は focus の在る要素が無く、閉じる要求が出ていない。UI Toolkit の取り消しは focus の在る要素から上がるため、と読んでいる（切り分けの試行はしていない）。不具合とは判断していない。§3.2 の期待を保って Game の側で受けるか、「入場の途中の Escape は捨てる」に期待を変えるかは、HC-1 で owner が決める（決定は §7.9）。自動の test は要求を直接出すので、この差を見つけられない。

**合否にしない記録。** (1) 閉じている途中の開く要求を落とさずに `AddChild` した時は、前の個体が終わった後に次の世代が開く（test `AddChildWhileLeaving_WithoutTheGuard_OpensTheNextGeneration`）。(2) `SetInteractionState` を渡すのは `InGameMenuInput.OnElementUpdate`、押した瞬間の検出は同じ型の `ConsumePress`。(3) 切り替わるのは複製した actions の map だけで、project-wide の actions の Player map は、メニューの間も有効のままである。

### 7.2 「メニューを 1 つ足す」の手数（1 回目）

| 項目 | 実測 |
|---|---|
| 触った場所 | §6 の見込み表の 10 行の全部。見込みに無い場所は無い |
| 画面そのもの | 新規 4 file、237 行（ConfirmDialog は 232 行） |
| 開閉と入力の切替 | 405 行（`InGameMenuInput.cs` 302、`FlyController.cs` 43、`PlayerScene.cs` 60）。画面そのものより大きい |
| 動いた既存の test | 2 件（`spring-planner-whitebox` の件数 70 → 71、単位の配置の期待に 1 項目） |
| 1 回目の Play まで | Source なら content の build は要らず、Built + local edits なら約 30 秒（§7.1 の比較）。Verify は、要求から publish まで約 4 分半（Full build を含む）。最初に開けたのは、要求から約 5 分 10 秒後 |
| 2 回目の編集（UXML を 1 行） | 経路 Built + local edits で、Play を押してから起動まで約 18 秒（上書きの build は約 11 秒）。保存済みの Scene を 1 つ開いておく必要が在る（空の Scene では `NothingToCarry` で拒む） |

- **生成の副作用。** SceneGraph の生成 1 回で、無関係の 454 file に空の `_attachedAssets: []` が付いた。差分がその 1 行だけの file を機械で選んで戻した。次に足す人も同じ後始末が要る。
- **規模。** 製品の側の合計は約 640 行で、根拠にしていた ConfirmDialog の 232 行の約 2.8 倍である。計画 1 は規模の基準なので行数の見込みを持たず、増えた分は計画に在った入力の切替（Q3・Q5）である。§3.3 の「約 2 倍」に当たると見るかは、owner が HC-1 で判断する。

### 7.3 実装の途中で見つけて直した物

- **押し続けた key で開く。** 受け付けの状態になる前の frame は、値が零で公開される。それを「離した」と読み、M を押し続けて InGame に入るとメニューが開きえた。限定の test が見つけ、`4ea78a45` で直した。Q2〜Q5 の Play は直した版で取り直した。Q1 の Verify・Built・UXML の編集の証拠は、直す前の `957bf246` の物である。直した版では、通常の Built での開閉と、§7.1 の経路の比較を通した。

### 7.4 台帳

| 番号 | 足りなかった事 | 回避の code | 分類の候補 | 作用の形（保持者 / 対象 / 寿命） |
|---|---|---|---|---|
| N-1 | Scene を 1 つ足す手数。生成が無関係の file を書き換える | 無し（手作業） | 2 か 4 | — |
| N-7 | メニューの間の時計を選べない（§3.5 の読み） | 無し（P-0 のまま） | 6 | — |
| N-12 | `InputManager` に押した瞬間の口が無い。map の切替は最後の書き手が勝つ | `InGameMenuInput.cs` の `ConsumePress` と `Open` / `Restore`（印 `UI-SP 回避 N-12` が 2 か所。同じ形が現れた画面の数は 1） | 4 か 5 | 開いた側の `InGameMenuInput` / Action Map・飛行の入力・cursor の lock / 開く要求から子の個体の `WhenEnded` まで。親か開いた側が閉じ始めた後は戻さない |
| 新規（番号は未定） | 入場の途中は focus が無く、取り消しが画面に届かない | 無し | 2 か 4 | — |

再現の条件と変更の向きは次のとおり。行数は §7.2 に在る。

- **N-1:** Scene の node を 1 つ足して生成する。向きは、生成が変わらない file を書き換えないようにする事。
  - **結果（2026-12-31、別の PR）:** 直した。生成が全件の親子を一度空にして書き直し、値の同じ asset まで保存していた。`_attachedAssets` を足す前に保存された 454 file に、その時に空の 1 行が付いた。今は内容の変わった file だけを保存する。
- **N-7:** メニューを開いた間も `P-0` の時計が進む。向きは §3.5 と計画 4 で決める。
- **N-12:** M を押し続けると level が真のまま続く。UI map の間に別の画面が map を変えると、戻り先が失われる。向きは、押した瞬間を読む口と、切替の持ち主を表す口。重なる画面での要否は計画 2 で見る。
- **新規:** M の直後、入場が終わる前に Escape を押す。向きは、規約として書くか、入場の間の取り消しを画面へ渡す口を足すか。

Framework の試作は行っていない。

### 7.5 時間の要求の一覧（計画 1 の分、P-0）

| 物 | メニューの間 | 根拠 |
|---|---|---|
| 入場と退場の演出 | 動いていてほしい | 止まると入場も撤去も終わらない（§3.5） |
| HUD の polling | 動いていてほしい | 止める理由が無い。今回の Play では更新の有無を見分けていない |
| 世界の streaming | 動いていてほしい | 読み込みの途中で開いても、閉じた後の待ちを増やさない |
| player の移動と視点 | 止まってほしい | 入力を切る事で止まった（Q3） |
| カメラの追従 | owner の判断 | 旋回の直後に開くと、player の向きが止まった後も、画面が少し動いた |

### 7.6 確かめていない事

- 人の手の key と mouse、gamepad、Player（実行物）。
- UXML だけを直して、上書きなしの Built で Play した時の見え方。
- メニューの間に HUD へ focus や決定が届くか（H-5 の材料。§5 の 6）。
- 「無関係の 454 file」は作業中に数えた値で、git の生の記録は証拠に残していない。
- PR #401・#402 が Play と content の手順に与える影響。

### 7.7 証拠と検査

- 限定の EditMode: 88 件 Passed（`step.json` は passed・exit 0）。その前の 1 回は 2 件 Failed で、1 件が §7.3、1 件が test の書き方の誤りだった。1 回目は `957bf246` に test の期待の更新を足した作業ツリー、2 回目は `4ea78a45` を commit する直前の、同じ内容の作業ツリーで実行した。結果の file に commit の記録は無い。
- `InputSystemOfflineTests`: 13 件 Passed。実行した PC に .NET 8 の runtime が無く、.NET 10 で動かした。
- `contract-audit` と `docs-audit`: errors 0（出力は証拠に入れていない）。
- 観測の script の誤りで無効にした試行が 2 組在る（証拠の `click-script-bug/` と `guard-script-bug/`）。製品の失敗ではなく、判定に使っていない。
- 1 回目の対話 Editor は、観測を取り終えた後の終了で既知の stall に当たり、停止規則に従って止めた。2 回目と、Q5 の親の終了を見た 3 回目は自然に終了した。Q1 の経路の比較に使った 4 回目は、観測の後の終了で再び stall に当たり、同じ規則で止めた。
- 証拠は Git の外に置き、取得案内は既存の引渡し先（store root の `handoff-guides/ui-sp-1/`）に在る。取得する側での確認は、照合の担当が 1 回目の固定分で行った。親の終了と、Q1 の経路の比較の観測を足した分は、固定し直した物で、照合の後に加わっている。

### 7.8 照合の結果と次

実装していない担当が、この節と取得した証拠を 1 回照合した。判定を変える誤りは無かった。Q5 の親の終了に証拠の欠けが 1 つ在り、観測を足した。記述の訂正 5 件と軽微な 8 件は、この節に反映した。照合の後に、owner の質問を受けて Q1 の経路の比較も足した。足した観測と反映した後の文は、再び照合していない。

この時点で owner に決めてもらう事は、Q4 の Escape の期待、Scene を足す手数（触る場所 10 行と生成の後始末。Full build は必須ではない）を許せるか、規模を停止条件に当たると見るか、時間を止めたいか、次の計画だった（決定は §7.9）。

### 7.9 owner の決定と、develop に入れる版（2026-12-31）

| 決める事 | 決定 |
|---|---|
| 入場の途中の Escape | **無視する仕様にする。** §3.2 の場面 1 の期待は、要求が View に届いた時だけに掛かる。入場の途中に閉じたい時は、ボタンの click が通る |
| Scene を足す手数 | 受容する。無関係の 454 file を書き換える生成は、別の PR で直す |
| 規模 | 受容する。§3.3 の停止条件としては扱わない |
| メニューの間の時間 | 未決。入れる版では止めない（P-0） |
| 次の計画 | 計画 2（owner、2026-12-31） |
| code の扱い | 整理して `develop` に入れる（地図 §2.5 と §7.6 を変えた） |

入れる版は、`develop` を取り込み、観測用の log を外した物である。log は、開いた・閉じる要求・終わりの Information と、拒否の Warning、失敗の Error だけを残した（目印は `[InGameMenu]`）。Escape の切替の log と、`FlyController` に渡していた logger は無くした。§7.1〜§7.7 が引く `[UI-SP-1]` の log は、外す前の版の物である。

**入れる版のレビューで直した事。** 実装していない担当のコードレビュー 1 回と、PR #399 のコメントの指摘を反映した。

| 指摘 | 結果 |
|---|---|
| 余白・枠・見出しを 1 回 click すると focus が外れ、その後の Escape が View に届かず閉じない（阻害） | 直した。UXML の一番外の要素（`menu-backdrop`）が押下を受けて focus を持つ。Editor の Play で、直す前は 3 か所とも閉じず、直した後は 3 か所とも閉じた。「閉じる」の click は、余白を押す前も後も通る。余白を押した後の key は、下の矢印と Enter で閉じられる。Tab は、合成の入力では動かなかったが、Tab だけは OS の key の event から作られるので、この試行では製品の振る舞いを判定できない（計画 2 §6.1 の測り直しでは、余白を押す前も後もボタンへ移った） |
| 入場の途中の Escape を捨てた後、もう一度の Escape だけで確実に戻れるか | 戻れる。M の後の 1・2・4・9 frame に Escape を入れ、開いたままなのを見てから、mouse に触らず 2 回目の Escape を入れた。lock の有無と合わせて 8 回とも、閉じ、入力と元の lock が戻り、次の M で開けた |
| Menu action の欠落が例外になり、飛行の開始まで止める | 直した。Error を残して続ける。action の名前と key は test で固定した |
| 親の撤去の test が、戻さない guard に届いていない。製品の配線の test が薄い | test を足した。開いた側が手放す前の親の撤去、factory の行、取り消しの event から閉じるまで、`spring-planner-whitebox` に `InGameMenu` が在る事 |
| 使われない公開の event、Architecture の文書のずれ | 直した。`07-09-services.md` §8 と `18-asset-description.md` の件数 |

入力は Input System に入れた合成の key と mouse の状態で、人の手の key ではない。`PlayerScene` が actions を複製して渡し、破棄する所は、自動の test が無く、Play でだけ見ている。

副作用として、入場の途中に余白を click すると focus が付くので、その後の Escape は途中でも通りうる。無視の仕様は「focus が無い間は届かない」事に頼っている。

次の計画への申し送り: 詳細を閉じて親のメニューに戻った時に、飛行の入力がまだ止まっている事を、計画 2 の確認に入れる。
