# UI System 実証スパイク 計画 1（入口）: InGame の上にメニューを 1 枚、出して戻す

## 0. メタデータ

- type: `research`（スパイクの計画と、その結果の記録。**実装キューではない。** Phase C / C' の欄は持たない）
- status: 計画の初稿。owner の着手の指示を待つ。§3 の問いと判定の規則は、この版で書いた。着手の時に事実が変わっていれば、直して commit してから始める。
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

- **答える判断:** (1) Scene つきの画面を 1 つ足す道は、制作の単位として実用か。(2) ゲームの入力と時間は、メニューとどう切り替わり、閉じた時に必ず戻るか。
- **目的:** InGame を残したままメニューの根を開閉する道を通し、Scene を足す手数、入力の切替、時間の扱いを実測する。
- **仮説（地図 §4）:** H-1（手数の部分）、H-3、H-4、H-5（HUD）、H-10（場面 1、2）。
- **依頼の対応:** 3.1（InGameMenu の開閉）、5.5（入力と Update）、5.6 の場面 1 と 2。
- **作る物:** 根の画面 1 枚（見出しと「閉じる」だけ）。地図 §5.2 の構成のうち、`InGameMenu` の Scene だけを作る。子メニュー、一覧、詳細は作らない。
- **この計画だけで残る物:** 画面を足す手順と手数の実測（計画 2 以降は、この手順を使う）。入力の対（切る・戻す）の形。時間を止めた時に何が起きるかの観測。ここで止めても、この 3 つは使える。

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
| 止まる物（読みからの見込み） | 無い。入力を切るので player は動かない | Layer に載っている物だけ（今は VFX の時間） | 物理、scaled の待ちの loop（HUD、streaming）、既定の時計の補間 |
| 恐れ | 世界が動き続ける（streaming、VFX） | 今の SampleGame ではほぼ何も止まらない | `ViewIn` が終わらずメニューが開かない恐れ。Update の活性化の gate が閉じたままになる恐れ |

メニューを P-0 で作る。P-1 と P-2 は、**何が止まり、何が壊れるかを観測するだけ**にして、止める仕組みは作らない（汎用の Pause System は対象外）。ゲームとして時間を止めたいかどうかは価値の判断なので、owner に返す（HC-1 で決める）。

**依頼 5.5 の論点と、扱う所。**

| 論点 | 扱う所 |
|---|---|
| InGame の操作とメニューの操作の切り替え | UI-SP-1（I-A、I-B） |
| 背面の UI への入力の抑止 | UI-SP-1（HUD）、UI-SP-2（親メニュー）。H-5 |
| 入力の二重の消費 | UI-SP-1（Escape。開く入力が、開いた直後の UI にも届くか） |
| 決定とキャンセルの連打 | UI-SP-2、UI-SP-4 |
| focus の移動と復元 | UI-SP-2、UI-SP-3a、UI-SP-4 |
| ゲームの側の Update の停止、UI の側の Update の継続、停止中の UI の演出 | UI-SP-1（P-0〜P-2、H-4） |
| メニューを閉じた時の復帰の保証 | UI-SP-1、UI-SP-5（H-3） |

## 3. 問いと判定の規則（run の前に固定）

### 3.1 問い

上から順に行う。前の問いが不成立なら、次へ進む前に owner に返す。

| # | 問い | 成立 | 不成立 | 記録する物（合否にしない） |
|---|---|---|---|---|
| Q1 | 空の `InGameMenu` の Scene を、`InGameSession` の `OnDemand` の子として足し、通常の Play の経路（Title から InGame へ入る道）で開いて閉じられるか | 開く操作で個体が Ready に達し、`osm.scenes` の木に `InGameSession` の子として現れる。閉じる操作で個体が終わり、木から消える | 通常の Play の経路では開けず、回避の手順（content の作り直し、登録の手作業など）を足しても開けない | 触った場所と手順の全部（調査記録 §2.10 の表と同じ形）。動いた既存の test。2 回目以降の変更（UXML を直して見る）に要る手順と時間 |
| Q2 | 根の View を、Fade + Scale で開閉できるか | 入場の演出が終わって個体が Stable に達する。退場の後に、`UICommon` の登録と Blocker が残らない | 入場が終わらない。退場の後に View か Blocker が残る | 入場と退場の所要 |
| Q3 | ゲームの入力の停止と復帰（I-A）は、正常に閉じた時に戻るか。Escape の二重の処理は起きるか | 開いている間、player が動かない。閉じた後、入力と cursor の lock が、開く前と同じ状態に戻る。開く key と Escape を、開いた直後の UI と `FlyController` が二重に処理しない | 戻らない状態が 1 つでも在る。cursor の状態がずれる | ずれた時の手順。書き口を足した場所 |
| Q4 | 開閉の連打、開いている途中で閉じる、閉じている途中で開く、のそれぞれで、最終状態は期待どおりか | 3 つとも §3.2 の期待に収束する（test） | 1 つでも収束しない。残った物が在る | 閉じている途中の開く要求を落とさなかった時に、Scene System が何をするか（次の世代を作る、という読みの確認） |
| Q5 | `InputManager` を使う形（I-B）で、開く入力の読み取りと、ゲームと UI の排他を、Framework を変えずに書けるか | 書けて、Q3 と同じ結果になる | Framework を変えないと書けない事が 1 つ以上在る | Game が書いた物（生成と配線、押した瞬間の検出、`SetInteractionState` の渡し手）。表せなかった事（重なった UI の戻り、など） |
| Q6 | ゲームの時間を止めても（P-2: `Time.timeScale = 0`）、メニューの入場は終わり、HUD の更新は続くか（H-4） | 入場が終わって Stable に達し、HUD の表示が更新され続ける | 入場が終わらない。または HUD の更新が止まる | P-1（`Gameplay` Layer の pause）と P-2 のそれぞれで、止まった物と止まらなかった物の一覧。Update の活性化の gate への影響 |

- どの問いも、Editor の不調などで実行できなかった時は `判定不能` とし、理由と、答えを得るのに要る物を書く。
- Q5 と Q6 は、Q1〜Q4 が成立した後に行う。規模が見込みを大きく超えると分かった時は、Q5 と Q6 を別のスライス（UI-SP-1b）に分けて、owner に知らせる。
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

## 4. スライス UI-SP-1 InGameMenu の開閉

- **目的:** InGame を残したままメニューの根を開閉する道を通し、Scene を足す手数、入力の切替、時間の扱いを実測する。
- **検証仮説:** H-1（手数の部分）、H-3、H-4、H-5（HUD）、H-10（場面 1、2）。
- **問い:** §3.1 の Q1〜Q6。
- **実装範囲:** 根の Scene・View・ViewModel・UXML。SceneGraph の node と生成。factory の 1 行。開く入力を読む小さな Update の要素。ゲームの入力を切る書き口。確認用の操作（開く、閉じる、時間の止め方の切り替え）。
- **対象外:** 子メニュー、list、止める仕組み、飛行の入力を `InputManager` へ移す作業、gamepad の対応の完成。
- **先行依存:** owner の着手の指示。Unity Editor に届く環境。
- **変更対象候補:** 新規の `SG/InGame/InGameSession/InGameMenu/`。`unity/Assets/SceneGraphData/` と、生成物の `unity/Assets/OneStarMakerCommon/SceneMap/`。Addressables の group。`SG/DependOnAll/GameSceneFactory.cs`。開く側として `SG/InGame/InGameSession/PlayerScene/PlayerScene.cs` と `PlayerScene/FlyController.cs`（比べる時だけ `SG/InGame/InGameSession/InGameSessionScene.cs`）。test は `SG/Tests/`。Q5 の時だけ `SG/DependOnAll/AppInitializer.cs` と `unity/Assets/InputSystem_Actions.inputactions`。
- **Framework 変更の必要性:** 無い見込み。`Time.timeScale = 0` で `ViewIn` が終わらない事を再現したら、N-7 として台帳に書く。Library の補間に時計の指定を足す試作を行うかは、owner に返す。
- **完了条件:** Q1〜Q6 のそれぞれに判定と証拠が在る。「メニューを 1 つ足す」の手数の表（1 回目。地図 §6.6）が埋まっている。場面 1 と 2 の最終状態が記録されている。
- **自動テスト:** Scene の木の test（実物の `UICommon` の上で、根を開いて閉じる、途中で閉じる、閉じている途中で開く、連打）。開いた側の単体（入力を切る・戻すの対が、どの終わりの理由でも閉じる）。根の ViewModel の単体。Scene を足した事で動く既存の test（期待表や hash を持つ物。調査記録 §2.10 の表の 10）の限定 run。
- **Unity Editor 上での確認事項:** §5 の手順。
- **人間による確認が必要な事項:** HC-1（§5）。
- **想定リスク:** 通常の Play の経路で新しい Scene を開くまでに、content の build や登録の手順が要る。既存の期待表の test が動く。`ViewIn` が止まる。PR #387 と同じ file に触る（地図 §7.7）。
- **相対的な作業規模:** 中（基準）。
- **次の計画への引き継ぎ:** Scene を足す手順（2 つ目からそのまま使う）。開いた側の形（入力の対）。画面を起動して確かめる道。I-A と I-B のどちらで先へ進むか。止め方の扱い。
- **計画を変える条件:** Q1 が不成立か、手順が重い時は、以降の計画で Scene の数を減らして S-B（地図 §5.1）に寄せるかを owner に返す。規模が見込みを大きく超えると分かった時は、Q5 と Q6 を UI-SP-1b に分ける。

## 5. 実行条件と人間の確認

- **環境:** Unity Editor に届く環境。Unity の版は `unity/ProjectSettings/ProjectVersion.txt`。Editor の操作は `.agents/skills/osm-unity-editor/SKILL.md` に従う。
- **自動の test:** 置き場は `SG/Tests/`（asmdef `SampleGame.Tests`）。規則は地図 §6.4。test の class の名前は実装の時に決まるので、限定の run を流す前に、filter（起点の class）と、Scene を足した事で動く既存の test の class を、この節に書いて commit する。全回帰は流さない。
- **Editor での手順:**
  1. Title から InGame へ入る。
  2. `Tab` で開く。ボタンで閉じる。もう一度開いて、Escape で閉じる。
  3. 開閉を連打する。
  4. `osm.scenes` で、開いている時と閉じた後の木を取る。
  5. メニューを出したまま、HUD の表示が動いているかを見る。
  6. 開く前、開いている間、閉じた後の cursor の状態を見る。
  7. 確認用の操作で P-1 と P-2 を切り替え、メニューを開閉して、止まった物を記録する。
- **証拠:** test の結果、log、`osm.scenes` の出力、画面の録画か連続の画像。置き場は地図 §6.4。
- **記録の確認:** 実装した担当とは別の担当が、§7 の結果が生の証拠と合うかを 1 回確かめる。

**人間の確認 HC-1（計画の終わり）。** owner が Editor で、上の手順の 1、2、3、5 を自分で行う。P-2 の状態でも 1 回開閉する。

| 判断する事 | 材料 | この判断で決まる事 |
|---|---|---|
| Scene を足す手数は許せるか | Q1 の手数の表、動いた test、反復に要る手順と時間 | 以降の計画で、Scene の形をどこまで使うか |
| 開閉の感触 | 自分の操作 | 演出と key の出発点を変えるか |
| メニューの間、時間を止めたいか | 自分の操作、Q6 の観測 | 止めるなら、何を先に要るか（進行を Layer に載せる、補間の時計）を別の `slice` の候補にする |
| 次に進む計画 | この計画の結果の全部 | 計画 2、計画 3、止める、のどれか（地図 §2.3） |

## 6. 最初の作業

1. **owner:** 計画 1 に着手するかを決める（地図 §2.5）。
2. **着手の指示の後:** 統合 branch を切る。§3 と §5 を、その時点の事実で読み直し、変える所が在れば直して commit する（run の前の固定）。
3. **読みだけで潰せる未確認を先に読む**（調査記録 §4 の 1、2、5）。LitMotion の既定の時計（Editor の在る環境の package の source）。UI の module が使う actions の実体。新しい Scene が、content の単位と、件数を固定している test に効くか。
4. **Q1 を行う。** 空の `InGameMenu` を `InGameSession` の下に足し、通常の Play の経路で開いて閉じる。触った場所と手順を全部記録する。**これが通らないと、計画 2 以降の見込みが全部変わる。**

1 が済むまで、2 以降は始めない。

## 7. 結果

未記入。実行の後に、Q1〜Q6 の観測と判定、残った事、台帳の行（地図 §6.2）、HC-1 の決定を書く。
