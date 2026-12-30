# UI System 実証スパイク 計画 1（入口）: InGame の上にメニューを 1 枚、出して戻す

## 0. メタデータ

- type: `research`（スパイクの計画と、その結果の記録。**実装キューではない。** Phase C / C' の欄は持たない）
- status: 計画の第 2 稿（PR #390 のレビュー 2 巡を反映した。採否は地図 §7.10）。owner の着手の指示を待つ。§3 の問いと判定の規則は、この版で書いた。着手の時に事実が変わっていれば、直して commit してから始める。
- 親: [地図](UI_SYSTEM_SPIKE_PROGRAM.md)（分け方、題材、仮説、全体の構成の候補、共通の規則）。事実の根拠は [調査記録](UI_SYSTEM_SPIKE_INVENTORY.md)。本文の「地図 §n」「調査記録 §n」は、この 2 つの節を指す。
- 略記: path の略記（`SG/`、`T/` など）と、証拠の印（〔確認〕〔調査〕〔推論〕）の意味は、調査記録 §2.1 に在る。
- スライス: UI-SP-1
- branch: 計画は `claude/trusting-dirac-rlxouq`。実行は統合 branch（着手の時に切る。地図 §6.1）。
- 調査の base: `c5bed560`（`develop` の head、2026-12-30）
- risk: `research`
- owner: root。created: 2026-12-30。expires: 2027-03-31、または結果を owner が受け取った時点
- harvest to: 結果は、地図 §7.1 の答えの材料と、計画 2〜4 の改稿の入力になる。確定した規約は Architecture の 06 章・05 章へ（地図 §0）。その後に本書を `git rm` する。
- 文書にモデル・製品の担当割当を書かない。
- 引継ぎ票:
  - 次の Phase・役割: owner の着手の指示。その後は実行の担当。
  - 次の作業: §6。
  - 必要な権限: Unity Editor に届く環境（Scene と asset の作成、Play、限定の test run）。
  - 停止規則: §3.3 と、地図 §6.3 の G-1〜G-9。
  - 引き渡さないもの: 計画 2 以降の着手。スパイクの code を `develop` に入れる許可。Framework を変える許可。

## 1. この計画が答える事

- **答える判断:** (1) Scene つきの画面を 1 つ足す道は、制作の単位として実用か。(2) ゲームの入力は、メニューとどう切り替わり、閉じた時に必ず戻るか。時間は、run の前の読みで答えた（§3.5）。
- **目的:** InGame を残したままメニューの根を開閉する道を通し、Scene を足す手数と、入力の切替を実測する。時間は、読みの結論と要求の一覧を残す（§3.5）。
- **仮説（地図 §4）:** H-1（手数の部分）、H-3、H-10（場面 1、2）。H-4 は、run の前の読みで答えた（§3.5）。H-5 は判定しない（HUD に操作できる要素が無いので、観測できた範囲だけを記録する。判定は計画 2）。H-12 は、入力の分の材料を出す。
- **依頼の対応:** 3.1（InGameMenu の開閉）、5.5（入力と Update）、5.6 の場面 1 と 2。
- **作る物:** 根の画面 1 枚（見出しと「閉じる」だけ）。地図 §5.2 の構成のうち、`InGameMenu` の Scene だけを作る。子メニュー、一覧、詳細は作らない。
- **この計画だけで残る物:** 画面を足す手順と手数の実測（計画 2 以降は、この手順を使う）。入力の対（切る・戻す）の形。時間についての読みの結論と、要求の一覧（§3.5）。ここで止めても、この 3 つは使える。

## 2. 論点と代替案: 入力と時間

**入力の切替の候補。**

| | I-A: 今の形の延長（出発点） | I-B: `InputManager` を使う（範囲を切った試用） |
|---|---|---|
| ゲームの入力を切る | 開いた側が `FlyController.InputEnabled` を切る。開く側が `PlayerScene` なら直接書ける。`InGameSession` なら書く面が 1 つ要る（`IInGameSessionServices` には足さない。G-8） | Player / UI の map を `TrySetMap` で切り替える。ただし `FlyController` は device を直接読むので、map を切っても飛行の入力は止まらない。`InputEnabled` との併用になる |
| メニューを開く入力 | Update System に登録した小さな要素が device を読む（`AGENTS.md` の Update の契約に沿う） | Player の map に action を足して `InputManager` から読む。値は level なので、押した瞬間は Game が検出する |
| UI の中の操作 | UI Toolkit の navigation の event と `Button.clicked` | 同じ（UI の module は別の actions を使っている。調査記録 §2.5） |
| 触る物 | `FlyController`、`PlayerScene` | 上に加えて、`InputManager` の生成と配線（`SampleGame.DependOnAll`）、`.inputactions`（offline の test の入力） |
| 確かめる事 | Escape の二重の処理、復帰の保証 | 何を Game が書く事になるか。重なった UI の戻り（最後の書き手が勝つ）を表せるか。誰が `SetInteractionState` を渡すか |

I-A で動く物を作ってから、I-B を試す。I-B は「既存の Input System でどこまで対応できるか」（依頼 5.5）に答えるための試用で、`FlyController` の飛行の入力を `InputManager` へ移す作業は含めない（要ると分かったら記録する）。

**ゲーム進行の停止の候補。**

| | P-0: 止めない（出発点） | P-1: `Gameplay` Layer を pause | P-2: `Time.timeScale = 0` |
|---|---|---|---|
| 止まる物（読み） | 無い。入力を切るので player は動かない | Layer に載っている物だけ（今は VFX の時間） | 物理、scaled の待ちの loop（HUD、streaming）、Library の補間（§3.5） |
| 困る事 | 世界が動き続ける（streaming、VFX） | 今の SampleGame ではほぼ何も止まらない | 入場と退場の補間が進まない。メニューが開かず、撤去もできない（§3.5） |

メニューを P-0 で作る。**P-1 と P-2 は、run で観測しない。** 何が止まり、何が壊れるかは、run の前の読みで答えが出た（§3.5）。止める仕組みは作らない（汎用の Pause System は対象外）。ゲームとして時間を止めたいかどうかは価値の判断なので、owner に返す（HC-1 で決める。P-0 の画面を見れば決められる）。

**依頼 5.5 の論点と、扱う所。**

| 論点 | 扱う所 |
|---|---|
| InGame の操作とメニューの操作の切り替え | UI-SP-1（I-A、I-B） |
| 背面の UI への入力の抑止 | UI-SP-2（操作できる親メニューで判定する。H-5）。UI-SP-1 は、HUD で観測できた範囲だけを記録する |
| 入力の二重の消費 | UI-SP-1（Escape。開く入力が、開いた直後の UI にも届くか） |
| 決定とキャンセルの連打 | UI-SP-2、UI-SP-4 |
| focus の移動と復元 | UI-SP-2、UI-SP-3a、UI-SP-4 |
| ゲームの側の Update の停止、UI の側の Update の継続、停止中の UI の演出 | §3.5 の読み（H-4）。run では P-0 だけを見る |
| メニューを閉じた時の復帰の保証 | UI-SP-1、UI-SP-5（H-3） |

## 3. 問いと判定の規則（run の前に固定）

### 3.1 問い

上から順に行う。前の問いが不成立なら、次へ進む前に owner に返す。

| # | 問い | 成立 | 不成立 | 記録する物（合否にしない） |
|---|---|---|---|---|
| Q1 | 空の `InGameMenu` の Scene を、`InGameSession` の `OnDemand` の子として足し、通常の Play の経路（Title から InGame へ入る道）で開いて閉じられるか。**開く** と **閉じる** を分けて判定する | **開く:** 開く操作で個体が Ready に達し、`osm.scenes` の木に `InGameSession` の子として現れる。**閉じる:** 閉じる要求の後、観測の上限（表の下）の内に個体が終わり、木から消える。両方が成立した時だけ、Q1 は成立 | **開く:** 通常の Play の経路では開けず、回避の手順（content の作り直し、登録の手作業など）を足しても開けない。**閉じる:** Ready に達した個体が、閉じる要求の後、観測の上限の内に終わらないか、木に残る。どちらか 1 つで、Q1 は不成立 | 触った場所と手順の全部（調査記録 §2.10 の表と同じ形）。動いた既存の test。2 回目以降の変更（UXML を直して見る）に要る手順と時間。通常の経路が通らず、回避の経路だけが通った時は、**両方の結果**（通常の経路の失敗の中身と、回避の手順） |
| Q2 | 根の View を、Fade + Scale で開閉できるか | 入場の演出が終わって個体が Stable に達する。退場の後に、`UICommon` の登録と Blocker が残らない | 入場が終わらない。退場の後に View か Blocker が残る | 入場と退場の所要 |
| Q3 | ゲームの入力の停止と復帰（I-A）は、正常に閉じた時に戻るか。Escape の二重の処理は起きるか。**4 通りの試行**で見る（開く前の cursor の lock が有・無 × 閉じ方がボタン・Escape。§3.4） | 4 通りの全部で、次が成り立つ。開いている間、移動の key と視点の操作を実際に与えても、player が動かず、向きも変わらない。閉じた後、入力の有効・無効と cursor の lock の両方が、開く前と同じ値に戻る。閉じた後に同じ操作を与えると、移動と視点のそれぞれの反応が、開く前と同じになる（期待は表の下）。開く key と Escape を、開いた直後の UI と `FlyController` が二重に処理しない | 4 通りのどれか 1 つで、入力か lock が開く前の値に戻らない。移動か視点の反応が、開く前と違う。開いている間に、player が動くか、向きが変わる。Escape を 2 つの側が処理した（log で判定する。最後の lock の値が偶然一致していても、不成立） | 試行ごとに、開く前・開いている間・閉じた後の、入力の有効・無効と lock の値、player の位置と向き。Escape を処理した側と、その frame（最後の setter が結果を隠すので、結果だけでなく処理の順を残す）。書き口を足した場所 |
| Q4 | 開閉の連打、開いている途中で閉じる、閉じている途中で開く、のそれぞれで、最終状態は期待どおりか | 3 つとも §3.2 の期待に収束する（test） | 1 つでも収束しない。残った物が在る | 閉じている途中の開く要求を落とさなかった時に、Scene System が何をするか（次の世代を作る、という読みの確認） |
| Q5 | `InputManager` を使う形（I-B）で、開く入力の読み取りと、ゲームと UI の排他を、Framework を変えずに書けるか | 書けて、Q3 と同じ 4 通りの試行で、Q3 と同じ結果になる | Framework を変えないと書けない事が 1 つ以上在る | Game が書いた物（生成と配線、押した瞬間の検出、`SetInteractionState` の渡し手）。表せなかった事（重なった UI の戻り、など） |

- どの問いも、Editor の不調などで実行できなかった時は `判定不能` とし、理由と、答えを得るのに要る物を書く。観測そのものに失敗した時（木の出力が取れない、log が欠けた、など）も `判定不能` で、不成立とは分ける。
- **観測の上限。**「終わらない」「残る」を判定するための、実時間の上限である。出発点は 10 秒とし、run の前の固定（§6 の 2）で、同じ環境の `ConfirmDialog` の開閉の実測を見て直す。自動の test は、既存の待ち（シグナルの待ちと、その timeout）に従い、`Task.Delay` と `Thread.Sleep` を使わない（`AGENTS.md`）。
- **Q3 と Q5 の期待。** 移動と視点を分けて判定する。`FlyController` は、lock が無の時に mouse の視点だけを止める（`Update`。`SG/InGame/InGameSession/PlayerScene/FlyController.cs:115-139`）。移動の key は、入力が有効なら、lock に関わらず効く（`FixedUpdate`。`:141-175`）。ボタンで閉じる試行と Escape で閉じる試行の両方に、下の表を使う。各操作の反応が、開く前と 1 つでも違えば不成立である。

  | 状態 | W による移動 | mouse の横の移動による旋回 |
  |---|---|---|
  | 開く前と、閉じた後（入力が有効、lock が有） | 在る | 在る |
  | 開く前と、閉じた後（入力が有効、lock が無） | 在る | 無い |
  | メニューが開いている間（入力が無効） | 無い | 無い |

- Q5 は、Q1〜Q4 が成立した後に行う。規模が見込みを大きく超えると分かった時は、Q5 を別のスライス（UI-SP-1b）に分けて、owner に知らせる。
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
- 規模が見込みの約 2 倍を超える。→ 止めて owner に返す（地図 §6.3 の G-7）。
- 既存の不具合と確かめた物を見つけた。→ owner に知らせる。直すのは別の `slice` にする。
- Unity の終了の stall に当たった。→ `tools/Harness/README.md` の停止規則に従う。

### 3.4 出発点として決めておく事

- メニューを開く key は、keyboard の `Tab` から始める。`FlyController` が読んでいない key である（同じ file が読むのは Escape、移動の key、F1〜F4。`SG/InGame/InGameSession/PlayerScene/FlyController.cs:118-214`）。メニューの中の「閉じる」は、ボタンと Escape の両方で試す（Escape は、Q3 の二重の処理の観測に使う）。
- 開く要求を出す側は、`PlayerScene` から始める。入力の書き口を足さずに済み、PR #387 が触る予定の `InGameSessionScene.cs` を避けられる（地図 §7.7）。`InGameSession` に置く形との比較は、手数が小さければ行い、記録する。HUD の file には置かない（G-8）。
- 層は Modal。時間は止めない（P-0）。入力は I-A から始める。
- Q3 と Q5 の 4 通りの試行の、開く前の状態は 2 つである。「入力が有効で、lock が有」（通常）と、「入力が有効で、lock が無」（開く前に Escape を 1 回押した状態）。`FlyController.InputEnabled` の setter は lock も同じ値にする（`SG/InGame/InGameSession/PlayerScene/FlyController.cs:37-50`）。Escape は、入力の判定の前に lock だけを反転する（`:115-127`）。だから、入力の bool だけを戻す実装は、後者の状態へ戻せない。通常の状態からだけ試すと、これを見逃す。後者の状態でも、移動の key は効く。止まるのは mouse の視点だけである（§3.1 の期待の表）。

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
- **先行依存:** owner の着手の指示。Unity Editor に届く環境。
- **変更対象候補:** 新規の `SG/InGame/InGameSession/InGameMenu/`。`unity/Assets/SceneGraphData/` と、生成物の `unity/Assets/OneStarMakerCommon/SceneMap/`。Addressables の group。`SG/DependOnAll/GameSceneFactory.cs`。開く側として `SG/InGame/InGameSession/PlayerScene/PlayerScene.cs` と `PlayerScene/FlyController.cs`（比べる時だけ `SG/InGame/InGameSession/InGameSessionScene.cs`）。test は `SG/Tests/`。Q5 の時だけ `SG/DependOnAll/AppInitializer.cs` と `unity/Assets/InputSystem_Actions.inputactions`。
- **Framework 変更の必要性:** 無い見込み。時間の不足（N-7）は、§3.5 の読みを証拠にして台帳に書く。Library の補間に時計の指定を足す試作は、行わない（§3.5）。
- **完了条件:** Q1〜Q5 のそれぞれに判定と証拠が在る。「メニューを 1 つ足す」の手数の表（1 回目。地図 §6.6）が埋まっている。場面 1 と 2 の最終状態が記録されている。時間の要求の一覧（§3.5）の、計画 1 の分が在る。入力を切る書き口について、台帳の「作用の形」（保持者、対象、寿命。地図 §6.2）が書いてある。
- **自動テスト:** Scene の木の test（実物の `UICommon` の上で、根を開いて閉じる、途中で閉じる、閉じている途中で開く、連打）。開いた側の単体（入力を切る・戻すの対が、どの終わりの理由でも閉じる。開く前の lock が有と無の両方から）。根の ViewModel の単体。Scene を足した事で動く既存の test（期待表や hash を持つ物。調査記録 §2.10 の表の 10）の限定 run。
- **Unity Editor 上での確認事項:** §5 の手順。
- **人間による確認が必要な事項:** HC-1（§5）。
- **想定リスク:** 通常の Play の経路で新しい Scene を開くまでに、content の build や登録の手順が要る。既存の期待表の test が動く。PR #387 と同じ file に触る（地図 §7.7）。
- **相対的な作業規模:** 中（基準）。
- **次の計画への引き継ぎ:** Scene を足す手順（2 つ目からそのまま使う）。開いた側の形（入力の対）。画面を起動して確かめる道。I-A と I-B のどちらで先へ進むか。時間の要求の一覧。
- **計画を変える条件:** Q1 が不成立か、手順が重い時は、以降の計画で Scene の数を減らして S-B（地図 §5.1）に寄せるかを owner に返す。規模が見込みを大きく超えると分かった時は、Q5 を UI-SP-1b に分ける。

## 5. 実行条件と人間の確認

- **環境:** Unity Editor に届く環境。Unity の版は `unity/ProjectSettings/ProjectVersion.txt`。Editor の操作は `.agents/skills/osm-unity-editor/SKILL.md` に従う。
- **自動の test:** 置き場は `SG/Tests/`（asmdef `SampleGame.Tests`）。規則は地図 §6.4。test の class の名前は実装の時に決まるので、限定の run を流す前に、filter（起点の class）と、Scene を足した事で動く既存の test の class を、この節に書いて commit する。全回帰は流さない。
- **Editor での手順:**
  1. Title から InGame へ入る。
  2. **Q3 の 4 通りの試行。** 開く前の lock が有（通常）と、無（先に Escape を 1 回押す）のそれぞれで、`Tab` で開き、ボタンで閉じる試行と、Escape で閉じる試行を行う。試行ごとに、開く前・開いている間・閉じた後に、W（移動）と mouse の横の移動（旋回）を別々に与え、player の位置と向き、入力の有効・無効、lock の値を記録する。期待は §3.1 の表である。Escape を処理した側と frame を、log に残す。
  3. 開閉を連打する。
  4. `osm.scenes` で、開いている時と閉じた後の木を取る。閉じる要求から、木から消えるまでの実時間を取る（Q1 の「閉じる」）。
  5. メニューを出したまま（P-0）、後ろで動いている物を見る（HUD の表示、世界）。§3.5 の要求の一覧の材料にする。**HUD の表示が止まって見えても、更新が止まったとは判定しない。** 入力を切って、セルのロードが落ち着くと、polling が続いたまま、表示は変わらなくなる（`SG/InGame/InGameSession/InGameUI/InGameUI.cs:111-142`）。
  6. HUD へ focus が移るか、決定が届くかは、観測できた範囲だけを記録する（H-5 は判定しない。HUD は label が中心で、操作できる要素が無い。`SG/InGame/InGameSession/InGameUI/InGameHudView.cs:32-57`）。
  7. I-B に切り替えて、2 を繰り返す（Q5）。
- **証拠:** test の結果、log、`osm.scenes` の出力、画面の録画か連続の画像。置き場は地図 §6.4。
- **記録の確認:** 実装した担当とは別の担当が、§7 の結果が生の証拠と合うかを 1 回確かめる。

**人間の確認 HC-1（計画の終わり）。** owner が Editor で、上の手順の 1、2（通常の lock からの 2 通りだけでよい）、3、5 を自分で行う。

| 判断する事 | 材料 | この判断で決まる事 |
|---|---|---|
| Scene を足す手数は許せるか | Q1 の手数の表、動いた test、反復に要る手順と時間 | 以降の計画で、Scene の形をどこまで使うか |
| 開閉の感触 | 自分の操作 | 演出と key の出発点を変えるか |
| メニューの間、時間を止めたいか | 自分の操作（P-0 の画面。メニューの後ろで世界が動いている）。§3.5 の読みと、要求の一覧 | 止めたいなら、時間の権威の再検討（N-7。地図 §7.3 の分類 6）を、今後の候補のどこに置くか |
| 次に進む計画 | この計画の結果の全部 | 計画 2、計画 3、止める、のどれか（地図 §2.3） |

## 6. 最初の作業

1. **owner:** 計画 1 に着手するかを決める（地図 §2.5）。
2. **着手の指示の後:** 統合 branch を切る。§3 と §5 を、その時点の事実で読み直し、変える所が在れば直して commit する（run の前の固定）。
3. **読みだけで潰せる未確認を先に読む**（調査記録 §4 の 2、5）。UI の module が使う actions の実体。新しい Scene が、content の単位と、件数を固定している test に効くか。補間と待ちの時計（同 1、12）は、もう読んで閉じた（§3.5）。
4. **Q1 を行う。** 空の `InGameMenu` を `InGameSession` の下に足し、通常の Play の経路で開いて閉じる。触った場所と手順を全部記録する。**これが通らないと、計画 2 以降の見込みが全部変わる。**

1 が済むまで、2 以降は始めない。

## 7. 結果

未記入。実行の後に、Q1〜Q5 の観測と判定、残った事、台帳の行（地図 §6.2）、HC-1 の決定を書く。
