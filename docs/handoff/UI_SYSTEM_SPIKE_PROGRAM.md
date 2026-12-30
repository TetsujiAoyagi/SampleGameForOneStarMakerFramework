# UI System 実証スパイクの地図: InGameMenu を題材にした 4 つの計画と、その順

## 0. メタデータ

- type: `program`（複数の計画の地図。実装キューではない。**program の採用の判断は置かない。** 計画ごとに、owner の着手の指示 1 つで始める）
- status: `A0`（第 2 稿。計画 1 は着手の指示を待つ。計画 2〜4 は下書きで、前の計画の結果で改稿してから着手する）
- 版の経緯: 初稿（2026-12-30）は、7 つのスライスを 1 本の列にまとめ、列の全体の採用を owner に求めた。owner の指摘（採用の判断が要る大きさは、スライスの分割で扱う大きさではない）を受け、同じ日の第 2 稿で、判断の単位ごとに 4 つの計画へ分けた。分け方と理由は §2。起草者の自己レビューは §7.9。独立の計画レビューは受けていない。
- 文書の組（本文では、左の呼び名で指す）:

| 呼び名 | file | 中身 | 状態 |
|---|---|---|---|
| 地図 | 本書 | 目的、分け方と順、題材と仮説、全体の構成の候補、共通の規則、成功条件 | 第 2 稿 |
| 調査記録 | [UI_SYSTEM_SPIKE_INVENTORY.md](UI_SYSTEM_SPIKE_INVENTORY.md) | 現行の実装と文書の調査結果、既存機能と不足の一覧、未確認（UI-SP-0 の成果） | 完了 |
| 計画 1 | [UI_SYSTEM_SPIKE_1_ENTRY.md](UI_SYSTEM_SPIKE_1_ENTRY.md) | 入口: メニューを 1 枚、出して戻す。入力と時間（UI-SP-1） | 着手の指示を待つ |
| 計画 2 | [UI_SYSTEM_SPIKE_2_NAVIGATION.md](UI_SYSTEM_SPIKE_2_NAVIGATION.md) | 階層: 画面から画面へ進む、戻る、まとめて閉じる（UI-SP-2） | 下書き |
| 計画 3 | [UI_SYSTEM_SPIKE_3_ITEMS.md](UI_SYSTEM_SPIKE_3_ITEMS.md) | 一覧: 動的な要素と、要素ごとの Behaviour（UI-SP-3a、UI-SP-3b） | 下書き |
| 計画 4 | [UI_SYSTEM_SPIKE_4_REVIEW.md](UI_SYSTEM_SPIKE_4_REVIEW.md) | 結合と総合評価（UI-SP-4、UI-SP-5、UI-SP-6） | 下書き |

- branch: `claude/trusting-dirac-rlxouq`（計画ブランチ。PR は #390 で、draft、base は `develop`。状態ブロックは PR の本文の先頭に在る）
- 調査の base: `c5bed560`（`develop` の head、2026-12-30）。code と文書の事実は全てこの base で読んだ。
- implementation head commit: 該当なし（program）
- risk: 計画 1〜4 は全て `research`（スパイク）。実証の後に `develop` へ入れる変更が出たら、その `slice` の HANDOFF が risk を決める。
- owner: root（依頼者）
- created: 2026-12-30
- expires: 2027-03-31（計画の期限。実装の納期ではない）、または計画 4 の最終の記録を owner が受け取った時点
- harvest to: 実証で確定した規約と契約は Architecture [06 章](../../unity/Assets/Docs/Architecture/06-ui.md)（UI）と [05 章](../../unity/Assets/Docs/Architecture/05-scene.md)（Scene）。Framework の変更の候補は、実証の後に切る各 `slice` の HANDOFF。この文書の組は harvest の後に `git rm` する。
- 関連: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md)（Scene の寿命の契約と、作らなかった物）、[UI_ACCESSIBILITY_BUTTON_PILOT.md](UI_ACCESSIBILITY_BUTTON_PILOT.md)（保留中。`UICommon` の同じ file に触る）、[SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md) と PR #387（InGame の同じ file に触る）。順序と重なりは §7.7。
- 略記: path の略記（`SG/`、`T/`、`UIS/`、`SS/`、`06`、`05` など）と、証拠の印（〔確認〕〔調査〕〔推論〕）の意味は、調査記録 §2.1 に在る。
- 読み方: **今決める事は 1 つ（計画 1 に着手するか）で、§2.5 に在る。** 判断に要るのは §2（分け方）と計画 1 である。§3〜§7 と調査記録は、その根拠と、後ろの計画の材料である。
- この文書の組が決めない事: API の形、class の名前、Scene と UI 要素の最終的な分け方、Navigation を Framework に置くかどうか、Framework の変更の採否。どれも実証の結果と、その後の `slice` が決める。§5 と各計画の「論点と代替案」は候補と比較の軸で、決定ではない。
- この文書の組が変えていない物: Runtime・Editor・SampleGame の code と asset。足したのは文書 6 つと、`docs/README.md` の作業台の案内（表に載せていない program の一覧への 1 語と、1 段落）だけである。
- 文書にモデル・製品の担当割当を書かない。
- 引継ぎ票:
  - 次の Phase・役割: owner の、計画 1 の着手の指示（§2.5）。その後は実行の担当。
  - 次の作業: 計画 1 §6。
  - 引き継ぐ commit: この文書の組を足した commit（この branch の head）。
  - 必要な権限: 計画 1 以降は Unity Editor に届く環境（Scene と asset の作成、Play、限定の test run）。Editor の無い環境の担当は、C# と記録だけを書ける（`.agents/skills/osm-unity-editor/SKILL.md`）。
  - 停止規則: §6.3 の G-1〜G-9 と、各計画の停止条件、各スライスの「計画を変える条件」。
  - 引き渡さないもの: 計画 2 以降の着手。スパイクの code を `develop` に入れる許可。Framework を変える許可。

## 1. 背景と目的

### 1.1 背景

OSM は UI System（`UICommon`、`UIView`、6 層の `UILayer`）、MVVM（`ViewModelBase` と R3）、Behaviour パイプライン（`BehaviorRunner`、`IUIBehavior`）、Scene System、Update System、Input System、AssetManagement を持つ。Scene System は 2026-12-29 までに、寿命の中核（`SceneKernel`）と利用者の口（`IScenes`・`ISceneTransitions`）の整理を終えた（[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9）。

SampleGame の UI は 5 画面（OutGame の背景、Title、HpGauge、ConfirmDialog、InGame の HUD）である。どれも 1 画面 1 View、静的な要素、重なりは深さ 1 までで、次の物を組み合わせた事が無い（調査記録 §2.10）。

- 階層のある画面の遷移（進む、戻る、切り替える、まとめて閉じる）
- データから動的に作る要素と、要素ごとの表示状態
- 画面より小さい単位の Behaviour
- 状態の復元（選択、scroll の位置）
- ゲームの入力との排他、ゲーム進行の停止
- 非同期の処理の競合（途中で閉じる、連打、親の終了）

UI System の設計は、「1 画面が自分の寿命の中で完結する」範囲でしか確かめられていない。

### 1.2 目的

SampleGame に InGameMenu を作る事で、次を根拠つきで判断できる状態にする。成功条件は §7.1。

- 現行の UI System の実用性
- 既存の設計思想と実装の整合
- UI の制作の効率
- Framework とゲーム固有の実装の責務の境界
- Framework に足りない機能と契約
- 今後の UI System の開発方針を決める根拠
- Scene System との連携の課題

この文書の組の「依頼」は、owner が 2026-12-30 にこの計画の策定を求めた依頼文を指す。「依頼 3.4」「依頼 §11」は、その節の番号である。依頼文は repo に無いが、項目は調査記録の一覧、地図の表、各計画の論点とスライスに写してあるので、この文書の組だけで読める。

汎用の UI Framework の完成は目的にしない。設計の問題が見つかる事は、このスパイクの成果である。「既存の設計では対応できない」も答えとして認める（その時は、再現の条件、既存の設計の制約、要る変更の向きを書く）。

### 1.3 利用者

Framework を使ってゲームの UI を作る実装者と、UXML・USS・Inspector で見た目と演出を調整する制作者である。評価は Runtime の正しさに加えて、この 2 者の手数で行う（§6.6）。

## 2. 計画の分け方

### 2.1 1 つの計画にしない理由

初稿は、7 つのスライスを 1 本の直列の列にして、列の全体の採用を owner に求めた。この形には 3 つの無理が在った。

- **後ろの見込みが、最初の 1 問に掛かっている。** 最初の問い（新しい Scene を足して、通常の Play の経路で開けるか）が通らないと、後ろの全部の見込みが変わる。それなのに、後ろの 6 スライスの中身まで、同じ 1 回の判断に載せていた。
- **題材は 1 つだが、答える判断は別々である。** 画面を足す道の実用性、画面から画面への遷移、画面の中の動的な要素は、Framework の違う部分を見ている。片方の答えは、もう片方が無くても使える。
- **小さな確認を始めるだけの事に、判断を 5 つ求めていた**（採用、code の扱い、時期、Framework の変更の扱い、時間の止め方）。

そこで、**1 つの計画は、1 つの判断に答える所で切る。** 計画は、owner の着手の指示 1 つで始まり、人間の確認 1 回で終わる。その結果だけで、次へ進むか、止めるか、向きを変えるかを決められる。

### 2.2 計画の一覧

| 計画 | 題 | 答える判断 | スライス | 仮説（§4） | 終わりの確認 | 相対の規模 | 状態 |
|---|---|---|---|---|---|---|---|
| 調査 | 現行の事実の棚卸し | — | UI-SP-0 | — | — | 済み | 完了（調査記録） |
| 計画 1 | 入口: InGame の上にメニューを 1 枚、出して戻す | Scene つきの画面を足す道は、制作の単位として実用か。ゲームの入力と時間は、メニューとどう切り替わり、閉じた時に必ず戻るか | UI-SP-1 | H-1（手数）、H-3、H-4、H-5、H-10（場面 1、2） | HC-1 | 中（基準） | 着手の指示を待つ |
| 計画 2 | 階層: 画面から画面へ進む、戻る、まとめて閉じる | 画面の遷移は、Scene の親子と規約で足りるか。Navigation の概念が Framework に要るか。どの単位を Scene にするか | UI-SP-2 | H-1、H-2、H-5、H-10（場面 3、4、5）、H-11 | HC-2 | 中〜大 | 下書き |
| 計画 3 | 一覧: 画面の中の動的な要素と、要素ごとの Behaviour | 要素ごとの寿命を安全に管理できるか。MVVM は制作に効いているか。Behaviour は要素の粒度で使え、制作者が変えられるか | UI-SP-3a、UI-SP-3b | H-6、H-7、H-8、H-10（場面 6、7）、H-11 | HC-3 | 中、中 | 下書き |
| 計画 4 | 結合と総合評価: 詳細の画面、状態の復元、横断の異常系、まとめ | 依頼の 11 の問い（§7.1）の答えと、今後の改善の順 | UI-SP-4、UI-SP-5、UI-SP-6 | H-2、H-3、H-9、H-10（場面 4、8、9、10、11） | HC-4 | 小〜中、中、小 | 下書き |

- **今の時点で着手できる詳細を持つのは、計画 1 だけである**（問い、判定の規則、期待する最終状態、停止条件を書いた）。計画 2〜4 は、初稿で書いた中身（論点、スライスの 15 欄）を下書きとして置いた。着手の前に、前の計画の結果で改稿する。実証の前に、後ろの設計を固めないためである。
- **どの計画も、単独で答えを残す。** 計画 1 だけで止めても、画面を足す手数、入力の復帰、時間の扱いの実測が残る。計画 2 と 3 は、片方だけを行ってもよい。
- 規模は計画 1 を基準にした相対の見込みで、根拠は ConfirmDialog の 232 行と約 10 か所（調査記録 §2.10）しか無い。

### 2.3 順序と依存

```mermaid
flowchart LR
    R["調査（済み）"] --> P1["計画 1 入口"]
    P1 --> P2["計画 2 階層"]
    P1 --> P3["計画 3 一覧"]
    P2 --> P4["計画 4 結合と総合評価"]
    P3 --> P4
```

| 後 | 先 | 受け取る物 |
|---|---|---|
| 計画 1 | 調査 | 事実、仮説、構成の候補 |
| 計画 2 | 計画 1 | Scene を足す手順、開いた側の形（入力の対）、起動して確かめる道 |
| 計画 3 | 計画 1 | 一覧を載せる View が 1 つ在る事（根の View で足りる） |
| 計画 4 | 計画 2、計画 3 | 進む・戻るの形、一覧と選択の状態、木の全体、各計画の結果と台帳 |

- **計画 2 と計画 3 は、互いに依存しない。** 計画 3 の一覧は View 1 つの中で完結するので、載せる View が在れば作れる（計画 2 が済んでいれば ItemMenu の View、済んでいなければ根の View の中の panel）。どちらを先にするか、片方だけにするかは、HC-1 で owner が決める。
- 推奨の順は 2 → 3 である。一覧を最終の置き場に作れるので、後で移す手間が出ない。ただし、計画 1 で「Scene を足す手数が重い」と分かった時は、3 を先にする（3 は Scene を足さなくても進められる）。
- **並行にはしない。** 統合 branch は 1 本で、Scene の定義の asset（graph、map、Addressables の group）は並行の編集に向かない。「依存しない」は、順と取捨を選べる、の意味である。
- 計画 4 は、計画 2 と 3 の両方が要る物（Item の決定から詳細を開く、戻った時の復元）と、木の全体が要る物（横断の異常系、残留）と、まとめを持つ。片方しか行わなかった時は、在る分だけで行う。

### 2.4 依頼の初期案（UI-SP-0〜UI-SP-6）との対応

スライスの記号は、依頼の初期案のままにした。足したスライスと、消したスライスは無い。

| 初期案 | 置いた所 | 変えた事と理由 |
|---|---|---|
| UI-SP-0 現状調査・実証設計 | 調査（調査記録） | 済み。実行しないと分からない確認は、計画 1 の最初の問いに入れた（別のスライスにしない） |
| UI-SP-1 InGameMenu の開閉 | 計画 1 | そのまま。最初の問いに「空の Scene を足して開けるか」を置いた。以降の全部の前提で、今いちばん分かっていない |
| UI-SP-2 階層的なメニュー遷移 | 計画 2 | そのまま。子メニューの Slide の作り方の比較をここに置く |
| UI-SP-3 動的な UI 要素 | 計画 3 | **UI-SP-3a（動的な要素と MVVM）と UI-SP-3b（要素ごとの Behaviour）に分けた。** 前例が 0 件の事が 2 つ重なる。3a が決める「要素ごとの入れ物」が、3b の Runner の置き場になる |
| UI-SP-4 詳細画面と状態復元 | 計画 4 | 計画 2（進む・戻る）と計画 3（一覧）の両方が要るので、結合の計画に置いた |
| UI-SP-5 競合・終了・異常系 | 計画 4 | **範囲を絞った。** 11 の場面のうち 8 つは、その場面を初めて作れるスライスで確かめる（§6.5）。UI-SP-5 は、木の全体が要る 3 つと、繰り返しの残留だけを持つ |
| UI-SP-6 横断評価・今後の方針 | 計画 4 | そのまま |

### 2.5 owner が決める事と、人間の確認

**今決める事は 1 つである: 計画 1 に着手するか。** 着手の指示は計画 1 だけへの指示で、計画 2 以降を約束しない。

次の 3 つは、既定にした。工程の既存の規則と前例に沿う物である。変えたい時だけ、着手の指示と一緒に言えばよい。

| 既定 | 理由 | 変えた時に起きる事 |
|---|---|---|
| スパイクの code は `develop` に入れない。統合 branch と draft PR に積み、残す物は、後で通常の `slice` として入れる（§7.6） | 工程が軽い（独立レビュー、判定 C、全回帰を置かない）。回避の code と試作を、製品として保証せずに済む。前例は [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) の SS-0 | 各スライスが通常の `slice` になり、計画レビューと判定 C を通る。スパイクには重い |
| Framework の変更は、統合 branch の上の試作に留める。`develop` への変更は実証の後に決める。不具合と確かめた物は、見つけた時に知らせる（§6.2） | 「不足を回避で隠さない」と「先に汎用の基盤を作らない」を両立する | 途中に Framework の `slice` を挟む。その間、スパイクは待つ |
| メニューの間、ゲームの時間は止めない（入力だけを切る）。止め方の 2 案は観測だけにする（計画 1 §2） | 止める仕組みは今の SampleGame に無い。作ると、対象外（Pause System）に入る。止めたいかは、HC-1 で実物を見て決められる | 「止める」を前提にすると、計画 1 に、SampleGame の進行を Layer に載せる作業か、`Time.timeScale` の採用が入り、規模が増える |

人間の確認は、計画ごとに 1 回、計画の終わりに置く。Unity Editor での操作は、各計画の「実行条件と人間の確認」に書いた。

| # | 計画 | 判断する事 | この判断で決まる事 |
|---|---|---|---|
| HC-1 | 計画 1 | Scene を足す手数は許せるか。開閉の感触。メニューの間、時間を止めたいか | 次に進む計画（2、3、止める）と、その順。Scene の数を減らすか |
| HC-2 | 計画 2 | 構成の向き（Scene の形と panel の形）。drill-down で足りるか、tab 型が要るか。画面の遷移の自然さ、focus の違和感。Navigation の code の量をどう見るか | 計画 4 の詳細の画面の形。Navigation を規約で済ませるか（§7.4） |
| HC-3 | 計画 3 | 一覧の操作感、連打の時の見た目、演出の連続性。**自分の手で**見た目と Behaviour を変えた時の負担、Inspector での調整のしやすさ | 制作者の道の評価。要素の寿命の不足（N-5）をどう扱うか |
| HC-4 | 計画 4 | 詳細から戻った時の選択と scroll の位置の復元。最終の記録を読んで、§7.3〜§7.6 の判断 | 今後の `slice` と program の候補と順。スパイクの code の扱い |

- 依頼 §10 の人間の確認の候補 8 つ（操作感、画面遷移の自然さ、アニメーションの連続性、フォーカスの違和感、スクロール位置の復元、入力連打時の見た目、UI 制作時の作業負担、Inspector での調整のしやすさ）は、HC-1〜HC-4 の「判断する事」に全部入れた。
- HC-3 の「自分の手で」は、担当が代わりに行っても意味が無い。制作者の立場で触った時の負担は、本人にしか分からないからである。担当は、手順の数を数える所までを行う。
- gamepad は、手元に在れば HC-2 と HC-3 で使う。無ければ keyboard と mouse だけで行い、gamepad は未確認として残す。

## 3. 実証ユースケース

### 3.1 論理の構成

依頼 §3 の構成をそのまま使う。これは UI の論理の構成で、Scene・GameObject・class の構成ではない（その候補は §5）。

```
InGame
└ InGameMenu
   ├ ItemMenu
   │  ├ ScrollView（Item A、Item B、… 約 50 件）
   │  └ ItemDetail
   ├ EquipmentMenu（ダミー）
   └ StatusMenu（ダミー）
```

### 3.2 実証する操作

| # | 操作 | 依頼の節 | スライス |
|---|---|---|---|
| U-1 | InGame の最中にメニューを開く、閉じて InGame に戻る | 3.1 | UI-SP-1 |
| U-2 | 開閉を連打する。開いている途中で閉じる。閉じている途中で開く | 3.1、5.6 | UI-SP-1 |
| U-3 | 根のメニューで Item / Equipment / Status を選んで進む | 3.2 | UI-SP-2 |
| U-4 | 子メニューから 1 つ戻る | 3.2 | UI-SP-2 |
| U-5 | 子メニューの間を切り替える | 3.2 | UI-SP-2 |
| U-6 | 戻った時に、根のメニューの選択が元の項目に在る | 3.2 | UI-SP-2 |
| U-7 | 子メニューから、メニュー全体を閉じる | 3.2 | UI-SP-2 |
| U-8 | 約 50 件の Item を scroll し、選ぶ | 3.3 | UI-SP-3a |
| U-9 | Item を足す、消す、list を作り直す（確認用の操作で） | 3.3 | UI-SP-3a |
| U-10 | Item の Hover・Select・決定の演出が、Item ごとに独立に動く | 3.4 | UI-SP-3b |
| U-11 | Item を決定して ItemDetail を開く。選んだ Item の情報が出る | 3.5 | UI-SP-4 |
| U-12 | ItemDetail を閉じて一覧に戻る。選択と scroll の位置が元のまま | 3.3、3.5 | UI-SP-4 |
| U-13 | ItemDetail から、メニュー全体を閉じる | 3.5 | UI-SP-4 |
| U-14 | メニューを出したまま InGame が終わる | 5.6 | UI-SP-5 |

### 3.3 代表の Behaviour の組

依頼 3.4 の例を全部は作らない。粒度と駆動の違う 5 つを選ぶ。うち 3 つは同じ Item の要素に掛かるので、並行・競合・終了を 1 か所で見られる。

| 粒度 | 対象 | 演出 | 駆動 | 使う物 | 既存か |
|---|---|---|---|---|---|
| 画面 | InGameMenu の根 | Fade + Scale（入場・退場） | `ViewIn` / `ViewOut` | `ParallelBehavior(Fade, Scale)`、Rewind | 既存（Title・ConfirmDialog と同じ） |
| 画面の部品 | 子メニュー | Slide（入場・退場） | `ViewIn` / `ViewOut` | 無い。N-8 の 3 案を比べる | **不足** |
| 要素（状態） | Item | Select / Deselect の拡大・縮小 | `BindTransition`（選択の状態） | `ScaleBehavior`、FromCurrent | 既存の組み合わせ |
| 要素（出来事） | Item | 決定の Flash | `runner.Run` を直接 | `FlashBehavior` | 既存 |
| 要素（一時） | Item | Hover / Focus | USS の擬似 class と transition | C# 無し | 文書の方針（制作の前例は薄い） |

### 3.4 ダミーデータと、作らない物

- Item は約 50 件。欄は id・名前・種別・説明の 4 つ。`SampleGame.InGame` の中の固定の表（code）で、保存・効果・所持数の変化は持たない。追加と削除は確認用の操作だけが行う。
- EquipmentMenu と StatusMenu は、見出しと「戻る」だけの画面にする。
- 依頼 §8 の対象外（インベントリ、装備、ステータスの計算、アイテムの使用、保存、本番の品質のデザイン、大きな演出、ScrollView の仮想化、汎用の pool、専用の UI Editor、汎用の Navigation と Pause の完成、UI System と Scene System の作り直し）は作らない。関係する設計の問題を見つけたら、記録に「将来の検討」として残す。

### 3.5 UI の技術（推奨）

**UI Toolkit だけで作る。** uGUI は使わない。

- 既存の 5 画面は全て `UIToolkitView` で、文書も「UI Toolkit 直行済み」とする（06 `:14`）。uGUI の経路は Debug 用の `DebugProfilerView` に残るだけである。
- Binding（`Label`・`Button`・`VisualElement` の拡張）と Behaviour（`BehaviorRunner` の対象は `VisualElement`）は UI Toolkit の上に在る。uGUI で作ると、確かめたい物を通らない。
- ScrollView は UI Toolkit の標準の control を使う。`ListView`（Unity が持つ仮想化つきの list）は使わない。要素の使い回しが入ると、要素ごとの寿命の問い（N-5）が別の問いに変わるからである。使わなかった事と理由を記録に残す。
- 両方の技術での実証は依頼の対象外である。

## 4. 検証仮説

仮説は、実行すると「成立」「不成立」「判定不能」のどれかで答えられる形にした。各計画は着手の時に、自分の仮説を問いと判定の規則へ具体化して、run の前に固定する（§6.1）。

| # | 仮説 | 不成立になる例 | スライス |
|---|---|---|---|
| H-1 | 構造。メニューの根と、寿命と制作の単位が独立した画面は `OnDemand` の子 Scene に、list の Item は View の中の要素にする分け方で、依頼 3.1〜3.5 を作れる | tab 型の切替が Blocker に遮られて作れない。Scene を足す手数が、制作の単位として重すぎる | UI-SP-1、UI-SP-2 |
| H-2 | Navigation。進む・戻る・全体を閉じる・親の終了での子の終了は、Scene の親子（`AddChild`・`Remove`・部分木の閉鎖）で表せる。Game が足すのは、同じ階層の切替の順、遷移中の要求を落とす判定、選択の復元だけで、同じ形の code が画面ごとに増えない | 同じ guard・履歴・復元の code が 2 つ以上の画面に同じ形で現れる。Scene の親子で表せない状態（表示、操作できる）を Game が別に持つ | UI-SP-2、UI-SP-4 |
| H-3 | 入力の復帰。ゲームの入力の停止は「開いた側が切り、子の `WhenEnded` で戻す」形で、どの終わり方（正常、途中で閉じる、失敗、親の終了）でも戻る | 戻らない終わり方が 1 つでも在る。Escape の二重の処理で cursor の状態がずれる | UI-SP-1、UI-SP-5 |
| H-4 | 時間。ゲーム進行を止める場合でも、UI の演出と必要な UI の更新は動く | `Time.timeScale = 0` で `ViewIn` が終わらず、メニューの Scene が Stable に達しない。HUD の更新が止まる | UI-SP-1 |
| H-5 | 背面。Modal の Blocker と初期フォーカスで、keyboard と gamepad でも背面の UI を操作できない | focus が HUD か親メニューへ移る | UI-SP-1、UI-SP-2 |
| H-6 | 動的な要素。Item の生成・配線・破棄は、既存の契約（ViewModel は Stable State だけ、購読は View の寿命へ、時間は Runner）の延長で書け、Item の増減で漏れを作らない | `Track` を外せない事で購読か Runner が溜まる。契約 2 条を破らないと書けない | UI-SP-3a |
| H-7 | Behaviour の粒度。§3.3 の 5 つが独立に動き、同じ設定を約 50 の Item で共有しても干渉しない | ある Item の演出が別の Item の表示を変える。画面の演出が要素の演出を止める | UI-SP-3b |
| H-8 | Behaviour の競合と終了。同じ要素への競合は収束し、Item の破棄と親の終了の後に実行が残らない | 別の Runner か USS との競合で、静止時の表示が Stable State と一致しない。破棄の後も `ExecuteAsync` が走る | UI-SP-3b |
| H-9 | 復元。ItemDetail から戻った時の選択と scroll の位置は、一覧を生かしたままなら追加の code 無しで残る。一覧を作り直す場合も、Game の小さな保存で戻せる | focus が戻らない。scroll の位置が先頭に戻る。復元の code が layout の完了を待つ仕掛けを要る | UI-SP-4 |
| H-10 | 異常系。依頼 5.6 の 11 の場面で、最終状態が「メニューが無く、入力がゲームに戻り、View・Blocker・購読・Runner・Update の要素が残っていない」か「メニューが操作できる」のどちらかに収束する | どちらでもない状態で止まる。残った物が在る | UI-SP-1〜UI-SP-5 |
| H-11 | 制作の手数。メニュー 1 つ、Item の表示の形式 1 つ、Behaviour の変更は、限られた file と手順で済む。制作者は code に触れずに、見た目と演出の値を変えられる | 値の変更に C# の編集が要る。メニュー 1 つの追加に、画面と関係の無い file の編集が多い | UI-SP-2、UI-SP-3b、UI-SP-6 |

依頼 §11 の 11 の問いと、仮説の対応は §7.1 に置いた。

仮説と計画の対応は §2.2 に在る。

## 5. 全体の構成と寿命の候補

題材の全体（どれを Scene にし、どれを View の中の要素にするか。誰が何の寿命を持つか）の候補である。全部の計画がここを参照する。決定ではなく、計画 2 の結果で変える。

### 5.1 3 つの候補

| | S-A: 全部を Scene にする | S-B: 1 つの Scene・1 つの View にまとめる | S-C: 混成（出発点の推奨） |
|---|---|---|---|
| 形 | 根、子メニュー 3 つ、詳細の 5 Scene | 根の Scene 1 つ。子メニューと詳細は View の中の panel | 寿命と制作の単位が独立した画面は Scene、それより小さい物は View の中の要素 |
| 寿命の保証 | Scene の木が保証する（親の終了で子が終わる） | panel の寿命は Game が管理する。Framework の保証は無い | Scene の部分は木が保証。View の中は Game |
| 追加の手数 | 画面ごとに約 10 か所（調査記録 §2.10） | 最小（Scene は 1 つ） | 画面の形ごとに違う。両方を測れる |
| 制作の単位、並行作業 | 画面ごとに Scene・UXML・class が分かれる | 1 つの UXML と View に集まる | 混在 |
| asset のロード | 画面を開くたびに Scene をロードする。Update の活性化の gate も毎回閉じる（調査記録 §2.6） | 最初に全部ロードする | 混在 |
| 状態の保持 | 親は生きたままなので残る。切り替えで離れた子は消える | 全部残る | 混在 |
| 背面の入力 | Blocker と初期フォーカスが自動で付く | Game が panel ごとに書く | 混在 |
| 既存の原則 | 「UIView を分けたいなら子シーンを分ける」（06 `:11`）に沿う。tab 型は作れない恐れ〔推論〕 | 「巨大な MainMenu は禁止」「要素数 < 50」（06 `:12`、`:28`）に反する。FE-3 の「独自の Stack」を Game が書く | 原則の当てはまる範囲を、形ごとに確かめられる |

**出発点は S-C にする。** 理由は、依頼 5.1 の問い（どの単位を Scene にし、どの単位を Scene の中の要素にするか）に、両方の形を実際に作って比べないと答えられないからである。S-A と S-B はどちらか片方の形しか測れない。S-C は決定ではなく、計画 2 の結果で変える（各スライスの「計画を変える条件」）。

### 5.2 S-C の構成（候補）

```mermaid
flowchart TD
    Session["InGameSession（既存。実体なし）"]
    Hud["InGameUI（既存。HUD、Normal）"]
    Player["PlayerScene（既存）"]
    Menu["InGameMenu（新。OnDemand、Modal）"]
    Item["ItemMenu（新。OnDemand、Modal）"]
    Equip["EquipmentMenu（新。OnDemand、Modal。ダミー）"]
    Detail["ItemDetail（新。OnDemand。層は UI-SP-4 が決める）"]
    Status(["StatusMenu（根の View の中の panel。ダミー）"])
    List(["ScrollView と Item（ItemMenu の View の中の要素）"])
    Session --> Hud
    Session --> Player
    Session --> Menu
    Menu --> Item
    Menu --> Equip
    Menu -.-> Status
    Item --> Detail
    Item -.-> List
```

四角は Scene、丸は View の中の要素である。実線は Scene の親子（寿命を木が保証する）、点線は View の中の所属（寿命を Game が管理する）。

- **ダミーの 2 つを、わざと違う形にする。** EquipmentMenu は Scene、StatusMenu は根の View の中の panel にする。「メニューを 1 つ足す」手数を、2 つの形で 1 回ずつ測るためである。中身はどちらも見出しと「戻る」だけなので、足す費用は小さい。
- ItemDetail は、まず ItemMenu の子 Scene として作る（一覧は下で生きたまま）。panel の形との比較と、一覧を作り直す場合の復元は UI-SP-4 が扱う。
- 層は、根・子メニュー・詳細とも Modal を出発点にする（Blocker と初期フォーカスが付く）。HUD は Normal のまま下に残る。
- 置き場所の候補は `unity/Assets/SampleGame/InGame/InGameSession/InGameMenu/`。asmdef は既存の `SampleGame.InGame` を使い、新しい asmdef は作らない。content の単位は、`PlayerScene` と同じ `InGameScene` に入る見込みである〔推論〕（根拠は `SG/Tests/Editor/Build/SampleGameUnitLayoutTests.cs:60-70` の期待表。確かめるのは UI-SP-1。調査記録 §4 の 5）。path は予算（`tools/path-budget.json`）に収まる。

### 5.3 「1 Scene = 0 or 1 UIView」の当てはまる範囲（確かめる事）

- 原則は「Scene が登録する View は 1 つ」を決めている。View の中に、寿命の違う要素（panel、list の Item）を幾つ持てるかは決めていない。
- S-C は、この原則を変えずに使う。確かめるのは、View の中の要素の寿命を Game が管理する時の手数と事故（N-5）、tab 型を Scene で作れるか（N-3）、「要素数 < 50」の目安が動的な list に当たるか（調査記録 §2.12 の 9）の 3 つである。
- 原則そのものを変える提案（1 Scene に複数の View、Scene を持たない View）は、このスパイクでは作らない。要ると分かったら、分類 6 として記録する。

### 5.4 寿命の単位と所有者

| 単位 | 寿命 | 所有者の候補 | Setup / Teardown の置き場 | 親の終了で終わる事を保証する物 |
|---|---|---|---|---|
| InGame（`InGameSession` の部分木） | アプリの遷移 | Scene System | 既存 | 既存 |
| InGameMenu の根 | 開く〜閉じる | Scene System。開く要求を出すのは InGame の側（`InGameSession` か `PlayerScene`。どちらかは UI-SP-1 が決める。HUD の `InGameUI` には置かない。§7.7） | Scene の hook | Scene の木 |
| 子メニュー（Scene の形） | 進む〜戻る | 親の Scene が `AddChild(Self, …)` で開く | Scene の hook | Scene の木 |
| 子メニュー（panel の形） | 根の View と同じ。表示だけを切り替える | 根の View と ViewModel | View | View の破棄 |
| ItemDetail | 決定〜戻る | ItemMenu の Scene | Scene の hook | Scene の木 |
| ScrollView と Item の要素 | ItemMenu の View の中。Item は list の変更で増減する | ItemMenu の View | View が作り、外す | View の破棄で Root ごと消える。**途中の増減は保証が無い** |
| 画面の ViewModel | View と同じ | View（`SetViewModel`） | 既存 | View の破棄 |
| Item の ViewModel（持つ場合） | Item のデータが list に在る間 | 画面の ViewModel | 画面の ViewModel | ViewModel の破棄 |
| Item の購読と Runner | Item の要素と同じ | ItemMenu の View（要素ごとの入れ物を作る） | View | **仕組みが無い。** 入れ物の集まりを `Track` に 1 回載せる形を試す（N-5） |
| メニューの中の Navigation の状態（今の子、選択、戻り先） | 根が開いている間 | 根の Scene か、根の ViewModel（UI-SP-2 が比べる） | — | 根の終了 |
| ゲームの入力の停止、進行の停止 | 根が開いている間 | **開いた側（InGame）。** 子の hook には置かない | 開く要求の時に切り、根の `WhenEnded` で戻す | 開いた側の `WhenEnded` の購読 |
| ダミーデータ | 根が開いている間（code の固定の表から、開くたびに作る） | メニューの根（`IInGameSessionServices` には足さない。§7.7） | 根の Scene の hook | 根の終了 |
| UI の asset（UXML、USS、item の template） | Scene の実体と同じ | Scene の実体（View の `[SerializeField]`） | Scene のロードとアンロード | Scene の解放 |

入力の停止を「開いた側」に置く理由は、Scene System の規則に在る。片付けの hook は、対になる入口に入った個体にだけ呼ばれる（05 `:171`）。子が `OnStabledImpl` で入力を切り、`OnPreUnLoadedImpl` で戻す形にすると、入場の途中で閉じた時や失敗した時に、切る・戻すの対が崩れうる。開いた側が、要求を出す時に切り、子の終わり（理由を問わない）で戻せば、対は 1 か所に閉じる〔推論〕。H-3 がこれを確かめる。

### 5.5 寿命の関係

```mermaid
flowchart LR
    subgraph Tree["Scene の木が保証する"]
        MenuScene["InGameMenu の個体"] --> ItemScene["ItemMenu の個体"] --> DetailScene["ItemDetail の個体"]
    end
    subgraph ViewLife["View の破棄が保証する"]
        ItemView["ItemMenu の View"] --> ItemVm["画面の ViewModel"]
        ItemView --> Tracked["Track した購読と Runner"]
        ItemView --> Root["Root（要素の木）"]
    end
    subgraph GameLife["Game が管理する（保証する仕組みが無い）"]
        ItemEl["Item の要素"] --> ItemSub["Item の購読"]
        ItemEl --> ItemRunner["Item の Runner"]
        Nav["Navigation の状態"]
        InputStop["ゲームの入力の停止"]
    end
    Opener["開いた側（InGame）"] --> MenuScene
    Opener --> InputStop
    ItemScene --> ItemView
    Root --> ItemEl
    MenuScene --> Nav
```

右の枠（Game が管理する）に入っている物が、このスパイクで事故と手数を測る対象である。

### 5.6 非表示と破棄の使い分け（候補の規則）

- 戻れば元に戻る物（親メニュー、一覧）は、子が上に載っている間も存在させたままにする。隠すかどうかは見た目で決める。隠すなら、View が自分の Root の表示を切る（`UICommon` に口が無い事と、親が「覆われた」を自分で知る必要が在る事は、N-2 として記録する）。
- 同じ階層の切り替えで離れた子（Scene の形）は破棄する。再び開いた時の状態は、根が持つ小さな保存から戻す（UI-SP-4 が、要るかどうかも含めて確かめる）。
- panel の形の子は、破棄せずに隠す。
- 購読を、隠している間に止めるかどうかは、UI-SP-3a が「止めない」から始めて、困る事が在るかを見る。

### 5.7 Setup と Teardown の置き場（既存の制約から来る候補）

- View の要素の取得と配線は `OnRootCreated`。Scene から View / ViewModel への配線は、慣例では `OnStabledImpl`（`ViewIn` の後）である。この慣例のままだと、list の中身は入場の演出の後に入る。入場の前に入れたい時は、`OnLoadedImpl` で `Initialize()` を呼んで先に Root を作る道を試す（調査記録 §3.2 の 26）。
- 引数は `SceneContext` で渡し、`OnInitialize` 以降で読む（調査記録 §2.12 の 2）。
- 非同期の処理を持つ Scene は、自前の CTS を作り、`OnPreUnLoadedImpl` で取り消す（既存の Scene と同じ。N-9 として数を記録する）。

## 6. 共通の規則

### 6.1 進め方と、既存の工程との対応

各計画は `research` のスパイクとして進める。工程は、`.agents/skills/osm-workflow/references/flow.md` がスパイクに決めている 4 段（計画: 問いと、失敗を答えに写す判定の規則を run の前に固定 → 実行 → 記録が生の証拠と合うかの確認 1 回 → owner）だけにする。

- **着手。** 計画は、owner の着手の指示で始める。計画 2〜4 は、着手の前に、前の計画の結果で文書を改稿する（問い、判定の規則、期待する最終状態、停止条件、実行の条件を、その時点の事実で書く）。改稿で問いが §4 の仮説から外れる時だけ、owner に返す。
- **run の前の固定。** 計画の文書の「問いと判定の規則」と「実行条件」を commit してから、実装を始める（commit の順が、run の前に固定した事の証拠になる）。スライスが 2 つ以上在る計画は、スライスごとに固定する。
- **code の置き場。** スパイクの code は 1 本の統合 branch に積む。PR は draft で、マージしない（§2.5 の既定）。`develop` に入れる物が在れば、実証の後に通常の `slice` として切り直す（§7.6）。
- **結果の置き場。** 結果は、その計画の文書の「結果」の節に書く（統合 branch の上で）。結果だけの別の文書は作らない。計画が終わったら、結果を書いた文書だけを docs の PR で `develop` に入れてよい（code は入れない）。入れる時期は owner が決める。
- **判定の語。** 問いごとに `成立` / `不成立` / `判定不能`。スライスの終了には `CONDITIONAL ACCEPT`（条件つきの終了）を認める（工程の規則が、基準を書いたスパイクにだけ許す終わり方）。基準は、判定不能の問いの全部について、理由と、答えを得るのに要る物が結果に書いてある事である。

| 既存の工程 | このスパイクでの扱い |
|---|---|
| Phase A（A0〜A3） | 計画の文書の「問いと判定の規則」と「実行条件」を書いて commit する。独立の計画レビュー（A2）と凍結（A3）は置かない。問いが §4 の仮説から外れる時だけ、owner に返す |
| Phase B と動作確認 | 統合 branch の上で実装し、計画に書いた範囲の限定の test run（T0、T1）と、Editor での動作確認を行う |
| 人間の確認 | §2.5 の HC-1〜HC-4（計画ごとに 1 回） |
| 発見 C、独立レビュー、判定 C | 置かない。代わりに、実装した担当とは別の担当が「記録が生の証拠と合うか」を 1 回確かめる |
| Phase C' | 置かない。確認で見つかった食い違いは、記録を直す。code を作り直すのは、答えが変わる時だけ |
| Phase D | owner が結果を受け取る。code のマージは無い |
| 全回帰ゲート | 流さない（§6.4） |

### 6.2 SampleGame と Framework の境界

- **まず SampleGame の側で作る。** Framework の code は、スパイクの途中で `develop` に入れない（§2.5 の既定）。
- Framework の不足を避けるために書いた code には、決まった印（例: comment の `UI-SP 回避 N-5`）を付け、**Framework 変更台帳**に 1 行を足す。回避を黙って積まない。
- Framework を変えないと先へ進めない時は、止めて、理由と最小の範囲を台帳に書く。そのうえでスパイクの branch の上だけで試作してよい。試作は「この形なら足りる」の証拠であって、採用の提案ではない。
- 台帳の欄: 番号（N-x）、足りなかった事、再現の条件、回避の code（場所、行数、同じ形が現れた数）、試作した Framework の変更（在れば、file と行数）、分類 1〜6、変更の向き。
- 既存の不具合（分類 3）と確かめられた物は、見つけた時点で owner に知らせる。直すかどうかと、どの `slice` で直すかは owner が決める。
- 将来に要りそう、という理由だけの抽象化と共通化はしない。同じ形が 2 回現れても、3 回目が無ければ共通化しない。

### 6.3 スコープを広げないための規則

| # | 規則 |
|---|---|
| G-1 | Framework の code を `develop` に入れない。試作は統合 branch の上だけで行い、行う前に台帳に書く |
| G-2 | 試作は、1 つの不足につき 1 つ、最小の範囲にする。公開の型か member を足す試作は、足す前に owner に知らせる |
| G-3 | 汎用の Navigation、Pause、pool、仮想化、専用の Editor を作らない。要ると分かったら、記録する |
| G-4 | データはダミーだけにする。ゲームの処理（使用、装備、計算、保存）を足さない |
| G-5 | 作業の評価のために、画面や機能を足さない |
| G-6 | スライスの問いに無い事を見つけたら、記録の「見つけた事」に書き、追わない。追うなら owner に返す |
| G-7 | 1 つのスライスが見込みの約 2 倍を超えると分かったら、止めて owner に返す（分けるか、問いを削る） |
| G-8 | HUD の file（`InGameUI*`、`InGameHud*`）と `IInGameSessionServices` に触らない |
| G-9 | asmdef の参照を足さない。新しい asmdef を作らない。要ると分かったら、止めて owner に返す（`AGENTS.md`） |

### 6.4 検証の規則

**自動テストの候補と作り方。**

依頼 §10 の候補 9 つの、作り方と置き場である。

| 候補 | 作り方 | スライス |
|---|---|---|
| Navigation の状態の遷移 | Scene の木の test（`SceneDirectorTestBase`、実物の `UICommon`、代役の asset の backend）。`GameSceneCommandTests` が前例 | UI-SP-2、UI-SP-4 |
| 入力の排他性 | 開いた側の単体（切る・戻すの対）。`InputManager` を使う時は、既存の `InputManagerTests` の形 | UI-SP-1 |
| ViewModel の寿命 | 単体と、View だけを立てる test（破棄の後に購読が無い事） | UI-SP-3a、UI-SP-4 |
| Binding の解除 | View だけを立てる test。Item の増減の後の購読の数 | UI-SP-3a |
| Behaviour の完了・中断 | 手で完了させる代役（`ManualBehavior`） | UI-SP-3b |
| キャンセルの後の状態 | Scene の木の test（途中で閉じる）と、Runner の test | UI-SP-1、UI-SP-3b、UI-SP-5 |
| 親子の終了の順 | `IScenes.Events` の順 | UI-SP-2、UI-SP-4、UI-SP-5 |
| 多重の Open / Close | Scene の木の test | UI-SP-1、UI-SP-2 |
| 繰り返しの開閉の後の残留 | 数える test | UI-SP-5 |

**test の置き場と規則。**

- 置き場は `SG/Tests/`（asmdef `SampleGame.Tests`。InGame を参照している）。`SampleGame.Tests.Editor` は InGame を参照していないので使わない（参照を足すのは asmdef の変更で、G-9 に当たる）。
- Framework の test（`T/`）は足さない。Framework を変えないからである。
- `Task.Delay` と `Thread.Sleep` を使わない。演出の時間は代役で、待ちは signal で進める（`AGENTS.md`）。
- スパイクの code にも、Unity の側の C# の規則を当てる（`#nullable enable`、`record` を使わない、偽 null の判定、Update は `UpdateSystemRuntime` に登録する）。

**限定の run。**

- 各計画の文書が、run の前に、test の filter（起点の class）と対象を書く。書いた範囲の限定の run は、実行の担当が流す。書いていない Unity の run は流さない。
- Scene を足した事で動く既存の test は、検索で見つけて filter に足す（`flow.md` の T1 の範囲の決め方）。
- T0（`contract-audit`、`docs-audit`）は、統合 branch に push する時に流す。

**全回帰ゲート。**

**流さない。** スパイクの code は `develop` に入らず、製品の契約を変えない。統合 branch の上で全 EditMode を流しても、その結果を使う判断（マージ）が無い。既定（流さない）のままにする理由は、これで足りる。実証の後に切る `slice` は、自分の計画で決める。

**取らない証拠。**

- Player（build した実行物）と実機の scenario（T3）は取らない。確かめるのは Editor の Play だけである。Player で確かめていない事は、未確認として残す。
- 性能（約 50 の Runner、画面を開く待ち）は、測って記録するだけで、合否にしない。

**自動の test で確かめられない事。**

実時間の補間の見え方、device からの navigation、focus の見た目、scroll の感触、制作の負担は、自動の test では答えが出ない。§2.5 の人間の確認に回す。

**証拠の置き場。**

生の証拠（test の結果、log、画面の録画か連続の画像）の置き場は、`.agents/skills/osm-workflow/references/review-evidence.md` の規則に従う。各計画の文書が path を書く。「記録が生の証拠と合うかの確認」は、この path の物と、記録の文を突き合わせる。

### 6.5 非同期の処理と異常系

依頼 5.6 の 11 の場面である。「期待する最終状態」は出発点で、各スライスが run の前に確定する。

| # | 場面 | 期待する最終状態 | 既存の仕組み | Game の側に残る事 | 実証 | スライス |
|---|---|---|---|---|---|---|
| 1 | メニューを開いている途中で閉じる | メニューは無い。入力はゲームに戻る。View と Blocker が残らない | 走っている段を待ってから片付ける。`ViewIn` は待たずに切り離す。入場の途中の登録は巻き戻す（調査記録 §2.2、調査記録 §2.6）。`T/Scene/SceneLoadingRemovalTests.cs` | 入力の復帰を、どの終わり方でも通る所に置く（§5.4） | 要る | UI-SP-1 |
| 2 | メニューを閉じている途中で再度開く | 閉じ終わった後に新しい世代が 1 つ開くか、要求を捨てるか。どちらを期待とするかを UI-SP-1 が決める | 閉じ中の名前への `Add` は、次の世代を作る（拒否でも合流でもない） | 望まない再表示を落とす判定。入力の切替が 2 つの世代で食い違わない事 | 要る | UI-SP-1 |
| 3 | 遷移中に戻る | 進む先は終わり、元の画面が操作できる | 1 と同じ。親が閉じ中なら、子の要求は `Rejected(ParentLeaving)` | まだ Ready でない子は入力を受けない。誰が「戻る」を受けるか | 要る | UI-SP-2 |
| 4 | 決定の操作の連打 | 画面は 1 つだけ開く。演出が破綻しない | 同名の要求は合流する（`AddChild` での合流は読みで、未確認）。`Remove` の繰り返しは最初の結果を返す | 違う宛先への連打は両方が開く。Game が落とす | 要る | UI-SP-2、UI-SP-4 |
| 5 | 複数の遷移の要求が同時に起きる | 決めた 1 つだけが通る（最初か最後かは UI-SP-2 が決める） | 素の `Add` / `Remove` に調停は無い | 調停は全部 Game | 要る | UI-SP-2 |
| 6 | Item の Behaviour の実行中に Item を削除する | 例外が出ない。実行は取り消され、Runner と購読が残らない | `Runner.Dispose` は取り消して snap する。要素の着脱は見ない | Item を消す時に Runner を `Dispose` する規律 | 要る | UI-SP-3b |
| 7 | Item の Behaviour の実行中に親メニューを閉じる | 退場の演出は最後まで見える。終わった後に実行が残らない | `ViewOut` を待ってから Root を外す。View の破棄で `Track` した物を `Dispose` する | 要素ごとの Runner が View の寿命に結ばれている事 | 要る | UI-SP-3b |
| 8 | ItemDetail の表示中にメニュー全体を閉じる | 詳細 → 一覧 → 根の順に退場して、全部が終わる。入力はゲームに戻る | 部分木の閉鎖（子が先）。`ViewOut` は取り消せないので、退場の時間は階層の数だけ足される | 退場の時間が長すぎないか（見た目） | 要る（見た目は人間） | UI-SP-4 |
| 9 | メニューの表示中に InGame 自体が終わる | メニューごと終わる。入力・cursor・時間の設定が次の画面に持ち越されない | 祖先の `Remove` が部分木を閉じる。cursor は `PlayerScene` がアンロードで戻す | 開いた側も閉じている最中に、入力を戻す処理が走っても壊れない事 | 要る | UI-SP-5 |
| 10 | UI の生成や asset の取得に失敗する | メニューは無い。入力はゲームに戻る。もう一度開ける | 個体の `Failed`、登録の巻き戻し、名前の解放、再 `Add`（調査記録 §2.6）。`T/Scene/SceneDirectorFailedLoadCleanupTests.cs` | 開いた側の復帰。list の途中で失敗した時の View の状態 | 要る | UI-SP-5 |
| 11 | 取り消した後に、古い非同期の処理が完了する | 終わった画面の ViewModel と要素に触れない。asset が残らない | asset は `LoadSceneScopedAssetAsync` が守る。Scene の寿命の token は無い | View と ViewModel の側の token を Game が持つ | 要る | UI-SP-5 |

全部の場面に効く汎用の仕組みは作らない。場面ごとに、既存の仕組みで足りた所と、Game が書いた所を分けて記録する。

### 6.6 UI の制作の作業の評価

依頼 §6 の 9 つの作業を、スパイクの中で実際に 1 回ずつ行い、10 の観点で記録する。**作業のために画面や機能を足す事はしない。** 各スライスが元から作る物を、測る機会として使う。

| 作業 | 測る所 | 測る人 |
|---|---|---|
| 新しいメニューを 1 つ足す | UI-SP-2（Scene の形で 2 回、panel の形で 1 回） | 担当が数える。重さの評価は owner |
| 新しい Item の表示の形式を足す | UI-SP-3a（2 つ目の template を 1 つ） | 担当 |
| Item の見た目を変える | UI-SP-3a（UXML と USS だけで済むか） | owner が 1 回やってみる |
| Behaviour を変える（値、種類） | UI-SP-3b | owner が 1 回やってみる |
| Behaviour を足す | UI-SP-2（Slide の試作）、UI-SP-3b | 担当 |
| メニューの遷移先を変える | UI-SP-2 | 担当 |
| 制作者がレイアウトと演出を調整する | UI-SP-3b の後 | owner |
| 特定のメニューだけを確認する | UI-SP-1（道の確認）、UI-SP-2 | 担当 |
| ダミーデータで UI を確認する | UI-SP-3a | 担当 |

記録する観点（作業ごとに 1 行）: 触った file の数、足した class の数、手で行った DI と登録、boilerplate の行数、Inspector での作業、Scene と Prefab の編集の単位、並行作業（同じ file を 2 人が触る事になるか）、ゲームの処理への依存、Editor での反復（変更から確認までの手順の数）、test のしやすさ（Unity を起動しない test で確かめられた割合）。比べる基準は、ConfirmDialog の約 10 か所（調査記録 §2.10）である。

「使いやすいか」は数だけでは決まらない。owner が自分の手で行う作業を §2.5 に置いた。

### 6.7 リスク

| # | リスク | 備え |
|---|---|---|
| R-1 | UI-SP-1 以降は、Unity Editor に届く環境が要る。Editor の無い環境の担当は、Scene と asset を作れず、Play も見られない | 実行の担当を、Editor に届く環境に置く。Editor の無い環境では、C#・test・記録だけを進める |
| R-2 | 通常の Play の経路で、新しい Scene を開くまでの手順が重い（調査記録 §2.10） | UI-SP-1 の最初の問いにした。重ければ、Scene の数を減らす向きを owner に返す |
| R-3 | 統合 branch が `develop` から離れる。Scene の定義の asset は merge しにくい | スライスの境目で `develop` を取り込む。生成物の衝突の直し方を、UI-SP-1 が手順として確かめる |
| R-4 | PR #387（季節の通過）と同じ file に触る | G-8。開く側を HUD に置かない。衝突は統合 branch の側が直す（§7.7） |
| R-5 | Scene を足すと、期待表や hash を持つ既存の test が動く | UI-SP-1 が、動く test を検索で見つけて数える（手数の一部として記録する） |
| R-6 | `Time.timeScale = 0` で入場が終わらない | メニューは「止めない」で作る。止め方は観測だけ |
| R-7 | スパイクの code が「もう在る物」として残り、確かめないまま製品になる | §2.5 の既定。PR に「マージしない」と書く。扱いは UI-SP-6 が決める材料を出し、owner が決める |
| R-8 | Framework の試作が広がる | G-1、G-2 |
| R-9 | owner の確認の待ちで止まる | 確認は計画ごとに 1 回で、計画の終わりに置いた。次へ進むかをその確認が決めるので、待つ間は次の計画を始めない |
| R-10 | 起草者の読み違い（〔推論〕と〔調査〕の所） | 各スライスが、自分が頼る事実を run の前に読み直す。推論が外れた時の向きを「計画を変える条件」に書いた |
| R-11 | 評価が、作った人の感想になる | 数（file、行、場所、手順）を先に記録し、感想は別の欄に書く。制作の負担は owner が自分で触る（HC-3） |

## 7. 成功条件、終了条件、判断基準、付記

### 7.1 成功条件

依頼 §11 の 11 の問いのそれぞれに、証拠つきの答えが在る事である。**答えが「成立」である必要は無い。**「既存の設計では対応できない」も答えで、その時は再現の条件、既存の設計の制約、要る変更の向きを書く。

| # | 問い | 答えの材料 |
|---|---|---|
| 1 | 現行の UI System で、一般的なゲーム内メニューを制作できるか | U-1〜U-14 のうち、作れた物と作れなかった物。H-1〜H-11 の全体 |
| 2 | 現行の Scene System と UI System の責務の分担は適切か | H-1、H-2。N-2、N-3、N-11。調査記録 §2.12 の 1〜3 |
| 3 | 画面の単位と部品の単位の寿命を、自然に管理できるか | H-6、H-8。§5.5 の右の枠で起きた事故と、書いた量 |
| 4 | 動的な UI 要素を安全に管理できるか | H-6。場面 6。残留の test |
| 5 | Behaviour を異なる粒度で利用できるか | H-7、H-8 |
| 6 | MVVM が実際の制作の効率に貢献しているか | 計画 3 §2 の記述量。Unity を起動しない test で確かめられた割合。M-1 と M-2 の比較 |
| 7 | 非同期の処理の競合を制御できるか | H-10（§6.5 の 11 の場面の表） |
| 8 | ゲーム固有の実装量は妥当か | 台帳の回避の code の量。§6.6 の表 |
| 9 | UI の制作者が、容易に変更・拡張できるか | H-11。HC-3 の owner の作業 |
| 10 | Framework に何が不足しているか | 台帳（分類 1〜6 の確定） |
| 11 | 今後どの順序で改善すべきか | UI-SP-6 の順の案（§7.5） |

動くメニューの出来は、成功条件ではない。

### 7.2 終了条件

- **計画の終わり:** その計画の結果を owner が受け取り、人間の確認（§2.5）で次を決めた。
- **全体の通常の終わり:** 計画 4 の最終の記録を owner が受け取った。
- **早い終わり:** 次のどれかで終える。(a) 計画 1 の最初の問いが不成立で、回避も重い。(b) どれかの計画の終わりで、owner が「判断に足りる事が分かった」と決めた。(c) Framework の変更が前提になり、owner がそれを先に `slice` として行うと決めた。(d) 期限（2027-03-31）が来た。
- どの終わり方でも、その時点までの結果と台帳を残す。計画 4 を行わずに終える時は、まとめ（UI-SP-6）だけを、在る証拠で行うかを owner が決める。統合 branch を捨てるか残すかは owner が決める。

### 7.3 Framework の不足の扱い

| 分類 | こう分かった時に当てる | 次の動き |
|---|---|---|
| 1 SampleGame 固有 | 他のゲームでも同じ code が要る、とは言えない | Framework には何もしない |
| 2 規約の整理 | 既存の口で書けたが、書き方が文書に無いか、文書と実装が違った | Architecture 06 章・05 章への追記（文書の `slice`） |
| 3 不具合 | 文書か test が約束している振る舞いと違う事を、再現できた | 修正の `slice`。時期は owner が決める |
| 4 小さな追加 | 回避の code が 2 つ以上の画面に同じ形で現れ、既存の型に口を 1 つ足せば消える。試作が小さい | 単一の `slice` の候補 |
| 5 新しい機能 | 既存の型への追加では消えず、新しい概念が要る | program の候補。先に利用者と契約を書く |
| 6 再検討 | 既存の原則（1 Scene = 0 or 1 UIView、時間の権威、Scene の状態と入力）を変えないと解けない | owner の判断。Architecture の章の見直しから始める |

物差しは、既存の文書が要素取得の実装に使っている物（06 `:436-441`。数と、常態化）に合わせる。「要りそう」ではなく、「何か所に、何行、同じ形で現れたか」で決める。

### 7.4 Navigation の決め方

先に決めない代わりに、決め方を決めておく。

- **Scene の親子と規約で足りる:** Game が書いた guard、復元、「覆われている」の管理が、画面ごとに数行で済み、根の 1 か所に寄せられた。
- **小さな追加が要る:** 同じ形が 3 か所以上に残り、`UICommon` か `IScenes` に読み口を 1 つ足せば消える（例: 一番上に居るかどうか、退場の時の focus の復帰）。
- **独立した概念が要る:** Scene の親子で表せない状態を Game が持ち続け、その状態が画面をまたぐ（履歴、戻り先の選択、遷移中の要求の調停）。

どれに当たるかは、台帳の数で示す。

### 7.5 順の付け方

1. 事故になる物（漏れ、戻らない入力、終わらない入場）。
2. 全部の画面で払う手数（Scene の追加、配線）。
3. 制作者の道（Behaviour の編集、見た目の調整）。
4. 新しい概念。

進行中の program（§7.7）と同じ file に触る候補は、その順も一緒に書く。

### 7.6 スパイクの code の扱い

| 案 | 当てる時 | 要る事 |
|---|---|---|
| 捨てる | 答えが出て、InGameMenu を SampleGame に残す理由が無い | 記録と台帳だけを残す |
| 整理して入れる | InGameMenu を、検証の題材として SampleGame に残す価値が在ると owner が判断した | 通常の `slice` として切り直す。回避の code を残すか直すかは、その計画が決める |
| test だけ入れる | Framework の既存の約束を固定する test として、価値が在る物が在る（例: 要素ごとの Runner の終了） | Framework の test として書き直す `slice` |

どの案を勧めるかは、UI-SP-6 が証拠から出す。

### 7.7 進行中の program・PR との関係

開いている PR と Issue は、2026-12-30 の時点の物である〔調査〕。

| 相手 | 重なり | 順序 |
|---|---|---|
| [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md)（採用済み。次の候補の着手と順は未定） | Scene の契約を使う側である。「Scene 単位の Update の停止」と「重なった遷移の待ち合わせ」は、利用者が現れた時に、とされた物で、このスパイクが利用者の証拠を出しうる | 独立。スパイクは Scene System を変えない。証拠は UI-SP-6 から、その program の次の判断へ渡す |
| PR #387（季節の通過。`slice`、A1 の初稿、未凍結） | `InGameSessionScene.cs`、`InGameUI.cs`、`InGameHud*`、`AppInitializer.cs`（debug の command）。`IInGameSessionServices` に member を足さない方針を持つ | スパイクは `develop` に入らないので、順を問わない。衝突は統合 branch の側が直す。スパイクは G-8 を守る |
| [SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md) の S-5（`InGameSession` の下に Scene を足す） | Scene の定義の asset（graph、map、Addressables の group） | 同上 |
| [UI_ACCESSIBILITY_BUTTON_PILOT.md](UI_ACCESSIBILITY_BUTTON_PILOT.md)（保留。A3 未承認） | 再開すると `UICommon.cs`、`UIToolkitView.cs`、Title に触る。focus の扱いが近い | スパイクは Framework を変えないので、衝突しない。N-4 の証拠は、再開の時の入力になる |
| [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)、[EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md) | Play の入口と登録。新しい Scene を開くまでの手順に効く | 独立。計画 1 の Q1 が、今の入口での手順を記録する |
| [VERIFICATION_REUSE_PROGRAM.md](VERIFICATION_REUSE_PROGRAM.md)（判定 C に達する次の 3 スライスの集計） | スパイクは判定 C を持たない | 集計に入らない |
| PR #265（Update の例外の隔離。スライス外の提案） | Update の backend | 独立。UI の要素を Update に載せる時は、例外の扱いが今の実装（伝播）である事を前提にする |
| [OFFLINE_TEST_SCOPE.md](OFFLINE_TEST_SCOPE.md) | `.inputactions` と `IN/*.cs` は、offline の test の入力である | I-B の試用で `.inputactions` を変えたら、統合 branch の上で該当の offline の test を流す |
| [DEBUG_COMMAND_VISION.md](DEBUG_COMMAND_VISION.md) | Game の command の名前は `osm.` と `debugsocket.` で始めない | 確認用の command を足す時に守る |
| 開いている PR（14 件、全部 draft） | `Runtime/UISystem`、`Runtime/InputSystem`、`SampleGame/InGame`、`SampleGame/OutGame` の file を変えている物は無い（#387 と #388 は計画の文書だけ）。`docs/README.md` は #329、#310、#309 が触る | この文書の組の `docs/README.md` への追記は、どれかと衝突しうる。衝突は、後から入る側が直す |
| 開いている Issue（7 件） | UI、MVVM、Behaviour、Input に関する物は無い | 独立 |

### 7.8 依頼の項目との対応

依頼が計画書に求めた 16 の項目は、文書の組の次の所に在る。

| # | 依頼の項目 | 在る所 |
|---|---|---|
| 1 | 背景と目的 | 地図 §1 |
| 2 | 現行アーキテクチャの調査結果 | 調査記録 §2 |
| 3 | 既存機能と不足機能の一覧 | 調査記録 §3 |
| 4 | 実証ユースケース | 地図 §3 |
| 5 | 検証仮説 | 地図 §4 |
| 6 | Scene 構成と UI 構成の候補 | 地図 §5.1〜§5.3 |
| 7 | 責務分担と寿命管理の候補 | 地図 §5.4〜§5.7 |
| 8 | 設計上の論点と代替案 | 計画 1 §2（入力と Update）、計画 2 §2（Navigation）、計画 3 §2 と §3（MVVM、Behaviour）、地図 §6.5（異常系）、§6.6（制作の作業）、§6.2（境界） |
| 9 | 開発スライス | 地図 §2.2 と §2.4（一覧）、各計画のスライスの節（15 欄） |
| 10 | スライス間の依存関係 | 地図 §2.3 |
| 11 | 検証計画 | 地図 §6.4、各計画の「実行条件と人間の確認」 |
| 12 | 人間による確認ポイント | 地図 §2.5、各計画 |
| 13 | リスクとスコープ拡大防止策 | 地図 §6.7、§6.3 |
| 14 | 成功条件と終了条件 | 地図 §7.1、§7.2 |
| 15 | 実証後の判断基準 | 地図 §7.3〜§7.6 |
| 16 | 最初に着手すべき作業 | 計画 1 §6 |

### 7.9 自己レビュー記録

2026-12-30 に、起草者が 2 回行った（初稿の後と、計画を分けた第 2 稿の後）。独立のレビューではない。

**分け方の点検。**

- 過剰な設計: 文書は 1 つから 6 つに増えた。ただし、今読む必要が在るのは §2 と計画 1 だけである。計画 2〜4 の下書きは、初稿の中身を捨てずに置いた物で、新しく書き足した設計は無い。採用の判断と、着手の前の判断 4 つを無くした。
- 人間の確認は 3 回から 4 回になった。計画ごとに 1 回、の形にしたためである。増えた 1 回（HC-4 の Editor の操作）は、初稿で HC-3 に入れていた「詳細から戻った時の復元」を、計画 4 へ移した物である。
- 重複: 題材の全体の候補（§5）、11 の場面（§6.5）、制作の作業の表（§6.6）、規則（§6）は、地図に 1 か所だけ置いた。計画は、節と記号で指す。調査の事実は調査記録に 1 か所だけ在る。
- 独立の読み: 「計画 2 と計画 3 は互いに依存しない」は〔推論〕である。一覧を根の View に載せても同じ問いに答えられる、という前提に立つ。順を入れ替えた時に、一覧を移す手数が出る事は、計画 2 と 3 の「着手の前に改稿する事」に書いた。

**検証漏れ。**

- 依頼 3.1〜3.5 の項目は、U-1〜U-14（§3.2）と調査記録 §3.2 に対応を取った。「メニュー表示中も必要な UI 更新は継続する」は調査記録 §3.2 の 8 と、計画 1 の Q6 に在る。
- 依頼 5.6 の 11 の場面は §6.5 に全部在り、場面ごとに確かめるスライスを 1 つ決めた。
- 依頼 §6 の作業 9 つと観点 10 は §6.6、依頼 §10 の自動 test の候補 9 つは §6.4、人間の確認の候補 8 つは §2.5 に全部在る。依頼がスライスに求めた 15 欄は、各計画のスライスの節に在る。
- 残る漏れ: gamepad（実機が無ければ未確認のまま）。Player。性能（測るだけ）。UI の asset を `IAssetManagement` から取る道（既存の UI が 1 回も使っていないので、このスパイクでも Scene の実体に持たせる。動的に asset を取る UI は、場面 11 の手で完了させる非同期でしか触れない）。

**重複作業。**

- 異常系を、各スライスと UI-SP-5 の両方で扱う重複を、場面ごとの担当を 1 つに決めて消した。
- Scene System の規則の再検証はしない。既存の test が持つ。スパイクは、実の木での確認だけを行う。
- 実行しないと分からない事前の確認（Scene を足して開けるか、補間の時計）を、独立のスライスにはしなかった。計画 1 の最初の問いと、計画 1 §6 の 3 に入れた。
- `ListView` との比較と、要素の使い回しは対象外にした。依頼 3.4 が問うのは「Behaviour を別の UI 要素で再利用できるか」で、要素の使い回しではない。
- 既存の機能を見落として作り直す恐れを、次で確かめた。`InputManager`（在る。試用する）、`SceneContext`（在る。使う）、`ISceneInstance.WhenEnded`（在る。使う）、`BehaviorAsset`（在る。確かめる）、`UIToolkitView.Initialize()`（在る。試す）、`SceneFlow.CanStartSwitch`（在る。guard の前例にする）、`SceneDirectorTestBase` と `ManualBehavior`（在る。test の土台にする）、`osm.scenes`（在る。確認に使う）。

**既存の開発計画との矛盾。**

- [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) が作らないと決めた物（Scene 単位の Update の停止、描画の制御、`UICommon` を port に替える事）は、作らない。証拠だけを出す。
- PR #387 とは、同じ file に触りうる。G-8 と §7.7 で扱った。計画 1 は、開く側を `PlayerScene` から始めるので、その PR が触る予定の file を避けられる。
- 全回帰ゲートの既定（流さない）に合わせた。
- `AGENTS.md` の常時の契約（asmdef の参照、Update の登録、`record` を使わない、`#nullable enable`、test の待ち、path の予算、`SceneState` に触らない、PR の base は `develop`）に反する計画は無い。
- 文書の方針: この文書の組は、追跡されていない層の directory の名前を書いていない。link は、追跡されている file だけを指す。

**初稿の自己レビューで直した事（第 2 稿に引き継いだ）。**

- 記号の重複 3 組（仮説と人間の確認、操作と止め方、不足の候補と Navigation の案）。人間の確認を `HC-`、止め方を `P-`、Navigation の案を `NV-` に分けた。
- 確かめていない引用 1 つ（content の単位の所属）。〔推論〕と、根拠の test の期待表に直した。
- path の予算の数値を本文に写していた所を、正本の file の参照に直した。
- ダミーデータの寿命と所有者の矛盾、入力の書き口と G-8 の食い違い、開いている PR の件数。

**機械で確かめた事。** 節の参照（文書をまたぐ物を含む）と記号（N、H、HC、U、G、R、P、NV、M、Q）が全部、在る物を指す事。表の列の数。図は描画して確かめた。`docs-audit` と `contract-audit` は errors 0。

**残る弱点。**

- **Unity を 1 回も動かしていない計画である。**〔推論〕が外れると、計画の中身が変わる（特に、子の Blocker が親を遮る事、補間の時計、計画 1 の最初の問い）。だから、全部の見込みが掛かる問いを計画 1 の最初に置き、後ろの計画を下書きに留めた。
- 規模は相対の見込みで、根拠は ConfirmDialog の 1 例だけである。
- 独立の計画レビューを受けていない。
