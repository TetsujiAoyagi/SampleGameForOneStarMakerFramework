# UI System 実証スパイク: InGameMenu で、構造・寿命・Navigation・動的要素・Behaviour・入力・制作の手数を確かめる

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に、問いと判定の規則を記録の文書に固定する）
- status: `A0`（planning packet の初稿。owner の採用は未成立。**採用は着手の指示ではない**）
- 版の経緯: 初稿（2026-12-30）。起草の後に自己レビューを 1 回行い、結果を §20 に書いた。独立の計画レビューは受けていない。
- branch: `claude/trusting-dirac-rlxouq`（計画ブランチ。PR は作っていない。作るなら base は `develop`）
- 調査の base: `c5bed560`（`develop` の head、2026-12-30）。code と文書の事実は全てこの base で読んだ。
- implementation head commit: 該当なし（program）
- risk: UI-SP-1〜UI-SP-6 は全て `research`（スパイク）。実証の後に `develop` へ入れる変更が出たら、その `slice` の HANDOFF が risk を決める。
- owner: root（依頼者）
- created: 2026-12-30
- expires: 2027-03-31（計画の期限。実装の納期ではない）、または UI-SP-6 の記録を owner が受け取った時点
- harvest to: 実証で確定した規約と契約は Architecture [06 章](../../unity/Assets/Docs/Architecture/06-ui.md)（UI）と [05 章](../../unity/Assets/Docs/Architecture/05-scene.md)（Scene）。Framework の変更の候補は、実証の後に切る各 `slice` の HANDOFF。本書は harvest の後に `git rm` する。
- 関連: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md)（Scene の寿命の契約と、作らなかった物）、[UI_ACCESSIBILITY_BUTTON_PILOT.md](UI_ACCESSIBILITY_BUTTON_PILOT.md)（保留中。`UICommon` の同じ file に触る）、[SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md) と PR #387（InGame の同じ file に触る）。順序と重なりは §17。
- 読み方: 採用の判断に要るのは §9.3（スライスの一覧）、§12（人間の確認）、§16（最初の作業）、§18（owner に返す判断）である。§2〜§8 は、その根拠（調査、候補、論点）である。
- この文書が決めない事: API の形、class の名前、Scene と UI 要素の最終的な分け方、Navigation を Framework に置くかどうか、Framework の変更の採否。どれも実証の結果と、その後の `slice` が決める。§6〜§8 は候補と比較の軸で、決定ではない。
- この文書が変えていない物: Runtime・Editor・SampleGame の code と asset。足したのは本書と、`docs/README.md` の作業台の案内（表に載せていない program の一覧への 1 語と、1 段落）だけである。
- 文書にモデル・製品の担当割当を書かない。
- 引継ぎ票:
  - 次の Phase・役割: owner の採用の判断（§18 の O-1〜O-5）。採用と着手の指示の後、UI-SP-1 の計画（問いと判定の規則の固定）。
  - 次の作業: §16。
  - 引き継ぐ commit: 本書を足した commit（この branch の head）。
  - 必要な権限: UI-SP-1 以降は Unity Editor に届く環境（Scene と asset の作成、Play、限定の test run）。Editor の無い環境の担当は、C# と記録だけを書ける（`.agents/skills/osm-unity-editor/SKILL.md`）。
  - 停止規則: §13 の G-1〜G-9 と、各スライスの「計画を変える条件」。
  - 引き渡さないもの: 実装の指示。スパイクの code を `develop` に入れる許可（O-2）。Framework を変える許可（O-4）。
- 検査の注記: `docs-audit` の検査 3 は、本書の §7 と §8 を拾って warning を 1 件出す。既存の program 7 件と同じ誤検知である（本書の §7・§8 は Phase C / C' の欄ではない）。errors は 0。

## 1. 背景と目的

### 1.1 背景

OSM は UI System（`UICommon`、`UIView`、6 層の `UILayer`）、MVVM（`ViewModelBase` と R3）、Behaviour パイプライン（`BehaviorRunner`、`IUIBehavior`）、Scene System、Update System、Input System、AssetManagement を持つ。Scene System は 2026-12-29 までに、寿命の中核（`SceneKernel`）と利用者の口（`IScenes`・`ISceneTransitions`）の整理を終えた（[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9）。

SampleGame の UI は 5 画面（OutGame の背景、Title、HpGauge、ConfirmDialog、InGame の HUD）である。どれも 1 画面 1 View、静的な要素、重なりは深さ 1 までで、次の物を組み合わせた事が無い（§2.10）。

- 階層のある画面の遷移（進む、戻る、切り替える、まとめて閉じる）
- データから動的に作る要素と、要素ごとの表示状態
- 画面より小さい単位の Behaviour
- 状態の復元（選択、scroll の位置）
- ゲームの入力との排他、ゲーム進行の停止
- 非同期の処理の競合（途中で閉じる、連打、親の終了）

UI System の設計は、「1 画面が自分の寿命の中で完結する」範囲でしか確かめられていない。

### 1.2 目的

SampleGame に InGameMenu を作る事で、次を根拠つきで判断できる状態にする。成功条件は §14。

- 現行の UI System の実用性
- 既存の設計思想と実装の整合
- UI の制作の効率
- Framework とゲーム固有の実装の責務の境界
- Framework に足りない機能と契約
- 今後の UI System の開発方針を決める根拠
- Scene System との連携の課題

本書の「依頼」は、owner が 2026-12-30 にこの計画の策定を求めた依頼文を指す。「依頼 3.4」「依頼 §11」は、その節の番号である。依頼文は repo に無いが、項目は §3.2、§4.2、§8、§14.1 の表に写してあるので、本書だけで読める。

汎用の UI Framework の完成は目的にしない。設計の問題が見つかる事は、このスパイクの成果である。「既存の設計では対応できない」も答えとして認める（その時は、再現の条件、既存の設計の制約、要る変更の向きを書く）。

### 1.3 利用者

Framework を使ってゲームの UI を作る実装者と、UXML・USS・Inspector で見た目と演出を調整する制作者である。評価は Runtime の正しさに加えて、この 2 者の手数で行う（§8.7）。

## 2. 現行アーキテクチャの調査結果

### 2.1 証拠の扱い

- 〔確認〕は、起草者が code か文書を直接読んで確かめた事。〔調査〕は、調査の担当の報告で、起草者は抜き取りでしか確かめていない事。〔推論〕は、読んだ事実からの推論で、実行して確かめていない事。
- **Unity の実行、test、Build は 1 回も流していない。** 「test が在る」は名前と場所の確認で、合否ではない。実行時の振る舞いを書いた文は、全て code の読みである。
- 「文書」は設計文書が書いている事、「実装」は code が今している事を指す。両者が違う所は §2.12 に集めた。
- repo に `CLAUDE.md` は無い。常時の契約は `AGENTS.md`、工程は `.agents/skills/osm-workflow/` に在る。
- path の略記: `UIS/` = `unity/Assets/OneStarMaker/Scripts/Runtime/UISystem/`、`SS/` = `unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/`、`US/` = `unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/`、`IN/` = `unity/Assets/OneStarMaker/Scripts/Runtime/InputSystem/`、`AM/` = `unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/`、`SG/` = `unity/Assets/SampleGame/`、`T/` = `unity/Assets/OneStarMaker/Tests/`、`06` = Architecture の `06-ui.md`、`05` = `05-scene.md`、`PRG` = `SCENE_SYSTEM_PROGRAM.md`。

### 2.2 UI System（`UICommon`・`UIView`・`UILayer`）

| 事実（実装） | 根拠 | 印 |
|---|---|---|
| `UICommon` は常駐の UI の根で、Scene の名前を key に View を 1 つ登録・解除する。公開の口は `AddUIView(ownerId, view, ct)`・`RemoveUIView(ownerId)`・`GetUIView(ownerId)` の 3 つ。**「隠す」「前面に出す」「操作を止める」の口は無い** | `UIS/UICommon.cs:195-283` | 〔確認〕 |
| 層は 6 つ（Background / Normal / Modal / Dialog / Loading / Debug）。同じ層の中は、後から足した View が上に来る | `UIS/UIView.cs:21-35`、`UIS/UICommon.cs:574-603` | 〔確認〕 |
| Modal〜Loading の View には、その直下に全画面の透明な Blocker を自動で作る。Blocker は pointer の picking だけを受け、`focusable = false` である | `UIS/UICommon.cs:23`、`:363-369`、`:389-408` | 〔確認〕 |
| `UIToolkitView` の Root は層の全面を占める host（`pickingMode = Ignore`）で、UXML はその直下に展開する。Root は最初に触った時に作られ、`Initialize()` で先に作る事もできる | `UIS/UIToolkitView.cs:32-47`、`:142-187` | 〔確認〕 |
| 入場は、Root を層へ付ける → `ViewIn(ct)` を待つ → Modal / Dialog だけ初期フォーカス。退場は、`ViewOut()`（取り消せない）を待つ → Blocker と Root を外す | `UIS/UICommon.cs:410-432`、`:255-274` | 〔確認〕 |
| 初期フォーカスは Modal / Dialog の `ViewIn` の後に 1 回だけ。**退場の時のフォーカスの復帰は無い**（code の comment と文書の両方が明記する） | `UIS/UIToolkitView.cs:84-96`、`UIS/UIToolkitInitialFocus.cs:39-42`、06 `:190` | 〔確認〕 |
| 入場の途中の失敗と退場の失敗は、登録・Blocker・接続を外してから例外を返す（退場の側は PR #353） | `UIS/UICommon.cs:420-431`、`:500-545` | 〔確認〕 |
| Play 中に panel が作り直されると（Editor の Live Reload など）、表示中の View は復元されない。文書自身が「source の読みで、実行では確かめていない」と書く | 06 `:176` | 〔確認〕（文書） |

ここから出る推論が 1 つ在る。子の Modal の View は親の Modal の View より上に入り、その Blocker は親の Root と子の Root の間に入る。だから**子が開いている間、親の View の操作部は pointer で押せない**〔推論〕。親の操作部を見せたまま子を切り替える形（tab 型）を、子を Scene に分けて作れるかは、実行で確かめる（§6、UI-SP-2）。

### 2.3 MVVM と Binding

| 事実 | 根拠 | 印 |
|---|---|---|
| `ViewModelBase` は R3 の `CompositeDisposable` を持つ 34 行の基底である | `UIS/Mvvm/ViewModelBase.cs` | 〔確認〕 |
| `BindingExtensions` は `BindText`（2 種）・`BindClick`・`BindVisible` の 4 つだけ。collection、選択、有効・無効、class の切替は無い | `UIS/Mvvm/BindingExtensions.cs:24`、`:55`、`:106`、`:129` | 〔確認〕 |
| View は ViewModel を 1 つ持てる（`SetViewModel`）。購読と Runner は `Track` で View の寿命に結ぶ。**`Track` の入れ物は View に 1 つで、個別に外す口は無い** | `UIS/UIToolkitView.cs:102-137` | 〔確認〕 |
| 破棄の順は、`Track` した購読と Runner → ViewModel → Root → `OnViewDestroy` | `UIS/UIToolkitView.cs:196-212`、06 `:445-447` | 〔確認〕 |
| 文書の不変契約は 4 条。2 条は「要素取得とバインドは `OnRootCreated` に閉じる」、規約は「`Q()` の呼び出しは初期化時のみ」。**後から動的に作る要素の扱いは書かれていない** | 06 `:421-434` | 〔確認〕（文書） |
| 文書は、要素取得の実装を見直す引き金を決めている（実画面が 3 を超え、1 View の配線が 20 行を超える View が常態化した時、ほか） | 06 `:436-441` | 〔確認〕（文書） |
| Unity 組込の Data Binding は使わないと決定済み | 06 `:541` | 〔確認〕（文書） |
| ObservableCollections は SampleGame の asmdef が参照しているが、.cs での利用は 0 件 | `SG/InGame/SampleGame.InGame.asmdef`、grep | 〔確認〕 |
| 既存の画面では、ViewModel は View が `OnRootCreated` の中で作る。Scene は `OnStabledImpl` で View / ViewModel に配線する（Root が `AddUIView` まで無い、という comment つき）。Scene が `OnLoadedImpl` で `Initialize()` を呼んで先に Root を作る道は在るが、製品の前例は見つけていない | `SG/InGame/InGameSession/InGameUI/InGameUI.cs:42-74`、`UIS/UIToolkitView.cs:44-47` | 〔確認〕 |
| 連打の抑止を、文書は「Command 層（`CanExecute` / `IsTransitioning` 購読 / Modal Blocker）」に割り当てる。**Command の型は Framework にも SampleGame にも無い**。`IsTransitioning` を購読する code も Runner の外に無い | 06 `:565`、grep（調査の担当） | 〔調査〕 |

### 2.4 Behaviour パイプライン

| 事実 | 根拠 | 印 |
|---|---|---|
| 契約は `IUIBehavior.ExecuteAsync(UIBehaviorContext, ct)`、任意で `ISnapBehavior.SnapToEnd`、`IRewindableBehavior.RewindAsync` | `UIS/Behaviors/IUIBehavior.cs`、`ISnapBehavior.cs`、`IRewindableBehavior.cs` | 〔確認〕 |
| `BehaviorRunner` は対象の `VisualElement` 1 つと、実行の列 1 本を持つ。新しい `Run` は前の実行に `InterruptPolicy`（Restart / FromCurrent / Rewind）で割り込む。`Dispose` は取り消して、終わりの値へ snap する | `UIS/Behaviors/BehaviorRunner.cs:18-132`、`:303-337` | 〔確認〕 |
| 収束の不変条件（静止時の表示は Stable State から一意に決まる）は EditMode の test で固定している | 06 `:519-521`、`T/UISystem/BehaviorRunner*Tests.cs`（5 class） | 〔確認〕（test の合否は未確認） |
| `TransitionBinder.BindTransition` は Stable State の変化を `Pairwise` で拾って Runner を起動する。購読を始めた時の値では走らない | `UIS/Behaviors/TransitionBinder.cs:28-51` | 〔確認〕 |
| 合成は `ParallelBehavior` と `SequenceBehavior`。Library は Fade / Scale / Flash / Shake / TweenNumber の 5 つ。**位置の補間（Slide）は無い** | `UIS/Behaviors/`、`UIS/Behaviors/Library/` | 〔確認〕 |
| Library の Behaviour は設定の field だけを持ち、実行時の値は Runner ごとの `VisualStateStore` に置く。だから同じ instance を複数の Runner で共有しても干渉しない（Fade と Scale を読んだ）。自作の Behaviour がこれを守る事は、書かれた規則になっていない | `UIS/Behaviors/Library/FadeBehavior.cs:16-27`、`ScaleBehavior.cs`、`UIS/Behaviors/UIBehaviorContext.cs:24-63` | 〔確認〕 |
| `BehaviorAsset`（ScriptableObject、`[SerializeReference] List<IUIBehavior>`、`Build()`）は在る。**asset の実体も、code からの参照も 0 件。専用の Inspector も無い。** 既存の View は全て C# で Behaviour を組む | `UIS/Behaviors/BehaviorAsset.cs:13-40`、grep | 〔確認〕 |
| Library の補間は `LMotion.Create(...).ToUniTask(ct)` で、scheduler を指定していない（`WithScheduler` は製品の code に 0 件）。Runner の進み具合の計算は `Stopwatch`（実時間）。UI の演出は Update System の Layer に載っていない。**LitMotion の既定の時計が `Time.timeScale` に従うかは未確認**（package の source が repo に無い） | `UIS/Behaviors/Library/*.cs`、`UIS/Behaviors/BehaviorRunner.cs:210`、`:348-351` | 〔確認〕（時計は未確認） |
| 1 つの要素に Runner を 2 つ作る事と、2 つの Runner が同じ style を書く事を、防ぐ仕組みも検出する仕組みも無い。Runner は要素が階層に付いているかを見ない（要素を外しても、`Dispose` まで実行は続く） | `UIS/Behaviors/BehaviorRunner.cs` | 〔確認〕 |
| LitMotion を参照する asmdef は `OneStarMaker.Runtime` だけである。SampleGame の asmdef から LitMotion で自作の Behaviour を書くには、asmdef の参照の追加（`AGENTS.md` が設計判断とする変更）が要る | asmdef の grep | 〔確認〕 |
| 文書は、hover / focus / pressed を「UI Toolkit 擬似クラス（誰もモデル化しない）」に、時間を伴う変化を Runner に割り当てる | 06 `:406-417` | 〔確認〕（文書） |
| 文書は、将来の拡張として FE-1（同時トランジション）、FE-2（Dialog の動的生成とプーリング）、FE-3（Modal 内サブナビゲーション。「SceneBase 内で独自の Stack を管理する」）を挙げる。どれも未実装 | 06 `:369-390` | 〔確認〕（文書） |

### 2.5 UI の入力

| 事実 | 根拠 | 印 |
|---|---|---|
| EventSystem と `InputSystemUIInputModule` は `UIScene.unity` に 1 つだけ在る。module が指す actions の asset（guid `ca9f5fa9…`）は project の `InputSystem_Actions.inputactions`（guid `052faaac…`）ではない。`Assets` と `Packages` の下に、その guid の asset は無い（package 同梱の既定の actions と見るが未確認） | `unity/Assets/OneStarMaker/Scenes/UISystem/UIScene.unity:240-244`、`unity/Assets/InputSystem_Actions.inputactions.meta` | 〔確認〕 |
| 製品の code に `NavigationCancelEvent`・`NavigationSubmitEvent`・`NavigationMoveEvent`・`KeyDownEvent` の登録は 0 件。既存の画面の入力は `Button.clicked` だけで、「戻る」を扱う画面は無い | grep | 〔確認〕 |
| focus を画面の中に閉じ込める仕組みと、下の View を操作不能にする仕組みは無い。Blocker が止めるのは pointer だけである。keyboard や gamepad の focus が下の画面へ移るかは未確認 | `UIS/` の grep | 〔確認〕（移るかは未確認） |
| 検証用の probe は、Title のボタンへ `NavigationSubmitEvent` を送って操作している（自動の操作の既存の道） | `SG/DependOnAll/Editor/Verification/SampleGameUnitPlayProbe.cs:244-254` | 〔確認〕 |

### 2.6 Scene System

| 事実 | 根拠 | 印 |
|---|---|---|
| Scene の木は寿命の木である。親の `Remove` は部分木を閉じる。子が先に退場し、子が全部終わってから親が後始末をする。子の終わりの理由は `ParentRemoved` | 05 `:480-493`、`:821-832`、`T/Scene/SceneTreeClosureTests.cs` | 〔確認〕（文書）、test は〔調査〕 |
| 公開の口は `IScenes`（`Add`・`AddChild`・`Remove`・`RetryRelease`・`Find`・`Events`）と `ISceneTransitions`（`Switch`・`GoBack`・`History`・`IsBusy`）。旧い入口は削除済み（PR #357） | `SS/IScenes.cs:25-79`、`SS/Transitions/ISceneTransitions.cs:23-52` | 〔調査〕 |
| 親子は asset の定義だけで決まる（SceneGraph の node → Generate → `SceneResource`）。`AddChild(parent, identity)` は定義上の直接の子だけを受け、違えば同期に `ArgumentException` | `SS/SceneDirector.Instances.cs:50-68` | 〔確認〕 |
| 重ねて出すのは、`OnDemand` の子を `AddChild` するだけである。親の状態は変わらない。**親へ「覆われた」「戻った」の通知は無い。** 子の終わりは `ISceneInstance.WhenEnded` で読める（理由だけで、値は運ばない） | 05 `:383`、`:769`、`SS/ISceneInstance.cs:51` | 〔調査〕 |
| `Switch` は `Remove(from)` → `Add(to)` の置換である。履歴は Director に 1 本、最大 8 件、名前の組。`GoBack` は「名前への復帰で、外した個体の復元ではない」。重なった遷移は同期に `Rejected(Busy)` で、待ち合わせにする需要は「利用者が現れた時」 | 05 `:274`、`:282-296`、`SS/Transitions/SceneTransitions.cs:123-131`、`PRG:445` | 〔確認〕（文書）、code は〔調査〕 |
| `IsBusy` は `Switch` / `GoBack` だけの印で、素の `Add` / `Remove` は見ない。同名の並行 `Add` は合流する。閉じ中の名前への `Add` は、旧い世代の終わりの後に始まる次の世代を作る（拒否でも合流でもない）。親が閉じ中なら同期に `Rejected(ParentLeaving)` | 05 `:768`、`:828`、`SS/Kernel/KernelRequests.cs:44-52` | 〔調査〕 |
| **visible / active / pause / suspend / focus / stack の概念は Scene System に無い。** 意図して作らなかった物である（「個体の Ready は Update の活性化・入力・描画の開始を意味しない」） | 05 `:852`、`PRG:160`、`:321-322`、`:893` | 〔確認〕（文書）、grep は〔調査〕 |
| hook の順は、PreLoad → 実体のロード → `OnInitialize` → `OnLoadedImpl` → `AddUIView`（= `ViewIn`）→ Stable → `OnStabledImpl`。撤去は、`RemoveUIView`（= `ViewOut`）→ `OnPreUnLoadedImpl` → unload → `OnAfterUnLoadedImpl`。`ViewIn` と `ViewOut` は個体に 1 回ずつで、やり直す口は無い | `SS/KernelHost/SceneStageRunner.cs:118-175` | 〔確認〕 |
| 開いている途中の個体を閉じると、走っている段は待つ（PreLoad は取り消して待つ。Unity のロードと `OnLoaded` は待つ。`ViewIn` は待たずに切り離す）。**片付けの hook は、対になる入口に入った個体にだけ呼ばれる** | 05 `:450-462`、`:171-179`、`SS/Kernel/SceneKernel.cs:1178-1185` | 〔確認〕 |
| 段の例外は個体の `Failed` になる。`OnDemand` の子の失敗は親に作用しない。回収の後は同じ名前を再び `Add` できる。自動の再試行は無い | 05 `:785`、`SS/KernelHost/SceneStageRunner.cs:63-81` | 〔調査〕 |
| アンロードは取り消せず、timeout も無い。戻らない `ViewOut` は、その個体と祖先の撤去を止める | 05 `:448`、`:462`、`:815` | 〔確認〕（文書） |
| Scene の寿命に結んだ `CancellationToken` は公開されていない（在るのは PreLoad の ct と Director 全体の `IScenes.Closed`）。SampleGame の Scene は自前の CTS を持つ | `SS/SceneBase.cs`、`SG/OutGame/Title/TitleScene.cs:27` ほか | 〔調査〕 |
| 引数は `SceneAddOptions.Context`（`SceneContext`）で渡す。結果を返す専用の口は無い | `SS/SceneContext.cs:24-80` | 〔調査〕 |
| Update の活性化の gate: どれか 1 つの個体が Stable でないか閉じ中の間、**新しく登録した Update の要素の活性化が全体で止まる**（`ViewIn` の間も非 Stable に数える）。既に動いている要素は止まらない | `US/Hosting/UpdateSystemHost.cs:78-107`、`SS/KernelHost/SceneProjection.cs:456-465` | 〔確認〕 |
| SS-R1 の観測では、活性化の待ちは中央値 約 1.9 ms、最大 15 ms 以下。InGame を閉じる区間は約 250 ms で、原因は未調査 | `PRG:356` | 〔確認〕（文書） |
| 直近の整理（SS-0〜SS-5、K1〜K3）は完了。次の候補（K4、見限りの公開面、ロードの幅）は着手も順も未定である | `PRG:17-18`、`:805-810` | 〔調査〕 |

### 2.7 Update System

| 事実 | 根拠 | 印 |
|---|---|---|
| 登録は `UpdateSystemRuntime.RegisterElement(layerId, element, …)` / `UnregisterElement`。Scene や所有者を渡す引数は無く、解除は呼び手の責任である | `US/Api/UpdateSystemRuntime.cs:37-60` | 〔調査〕 |
| 止める口は Layer 単位だけ（`UpdateLayer.IsPaused`、`SetTimeScale`）。**製品の呼び手は 0 件**（test だけ）。Scene 単位の停止は無く、文書は「Scene 単位の停止を使う利用者が居ない」事を作らない理由にしている | `unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/Layers/UpdateLayer.cs:39`、`PRG:321` | 〔確認〕 |
| 文書は「ゲームを一時停止する・遅くする処理は、この Layer を pause / time scale する」と書く（`Gameplay` Layer） | `US/Layers/UpdateLayerIds.cs:18-22` | 〔確認〕 |
| **`Gameplay` Layer に登録している製品の要素は無い。** SampleGame の player（`FlyController`）は MonoBehaviour の `Update` / `FixedUpdate`、streaming と HUD は `UniTask.Delay` の loop で動く。Layer を止めても、今の SampleGame の進行はほぼ止まらない（VFX の時間は従う） | `SG/InGame/InGameSession/PlayerScene/FlyController.cs:115`、`SG/InGame/InGameSession/InGameUI/InGameUI.cs:142` ほか | 〔確認〕（登録の一覧は〔調査〕） |
| `Time.timeScale` を書く製品の code は 0 件 | grep（調査の担当） | 〔調査〕 |
| Layer の時計（`ILayerClock`）を書いた Architecture 26 章は設計方向のメモで、未実装 | `unity/Assets/Docs/Architecture/26-update-async-time-authority.md` | 〔確認〕（文書） |

### 2.8 Input System

| 事実 | 根拠 | 印 |
|---|---|---|
| `InputManager` は、Player / UI の 2 つの map の排他の切替（`TrySetMap`）を持つ。**最後に書いた者が勝つ。stack、所有者、前の map の記憶は無い** | `IN/InputManager.cs:128-163` | 〔確認〕 |
| 値を公開するのは、所有者が `SetInteractionState(SceneState.Stable)` を渡している間だけ。Director は購読しない | `IN/InputManager.cs:104-113`、`IN/InputAcceptance.cs:13-16` | 〔確認〕 |
| 値は Update ごとの level で、押した瞬間の edge ではない。入力の消費、排他、連打の抑止の API は無い | `unity/Assets/Docs/Architecture/07-09-services.md:45-59` | 〔確認〕（文書） |
| **製品の code で `InputManager` を作っている所は 0 件**（test だけ）。文書も「SampleGame の既存コントローラは利用していない」と書く | grep、`unity/Assets/Docs/Architecture/07-09-services.md:45` | 〔確認〕 |
| SampleGame の `FlyController` は `Keyboard.current` / `Mouse.current` を直接読む。切替は `InputEnabled`（cursor の lock も一緒に切り替える）。**Escape は `InputEnabled` の検査より前に cursor の lock を反転する** | `SG/InGame/InGameSession/PlayerScene/FlyController.cs:37-50`、`:115-125` | 〔確認〕 |
| `InputEnabled` を書ける面は `internal` の `IPlayerReadyActor` で、session の service が出すのは読み取りだけ | `SG/InGame/InGameSession/Streaming/Interfaces/PlayerReady/IPlayerReadyActor.cs:12-18` | 〔確認〕 |
| `InputSystem_Actions.inputactions` の Player の map に、Menu や Pause の action は無い。この asset と `IN/*.cs` は offline の test（`InputSystemOfflineTests`）の入力である | `unity/Assets/InputSystem_Actions.inputactions`、`tools/offline-test-matrix.json` | 〔確認〕（matrix は〔調査〕） |

### 2.9 AssetManagement

| 事実 | 根拠 | 印 |
|---|---|---|
| 寿命は `AssetOwner`（`App` / `Manual` / `Scene(id)` / `Bind(go)`）で宣言する。`Bind` は GameObject だけで、`VisualElement` の寿命には結べない | `AM/Abstractions/AssetOwner.cs` | 〔調査〕 |
| `SceneBase.LoadSceneScopedAssetAsync` / `LoadAttachedAssetAsync` は、Scene が終わった後に届いた asset を返して `OperationCanceledException` を投げる。素の `Assets.LoadAssetAsync(key, SceneAssetOwner, ct)` にこの約束は無い | `SS/SceneBase.cs:177-261` | 〔調査〕 |
| 既存の UI は `IAssetManagement` を 1 回も呼ばない。UXML は View の `[SerializeField] VisualTreeAsset` で、Scene の実体と一緒にロードされる | `UIS/UIToolkitView.cs:19-20`、`SG/OutGame/ConfirmDialog/ConfirmDialog.unity` | 〔確認〕 |
| pool、list、複数生成の helper は無い。Content Directory の mode では Addressables の `InstantiateAsync` は封じられている | grep、`AM/Internal/SealedAssetBackend.cs:38-39` | 〔調査〕 |

### 2.10 SampleGame の既存の UI

| 画面 | 層 | 開き方・閉じ方 | Behaviour | ViewModel |
|---|---|---|---|---|
| OutGame の背景 | Background | OutGame の祖先として常駐 | 無し | 無し |
| Title | Normal | 最初の Scene。`Transitions.Switch` で抜ける | 入退場は Fade + Scale。Runner 2 つ（Rewind と FromCurrent） | `ReactiveProperty<string>` 2 つ |
| HpGauge | Normal | 通常の Play の導線に無い（Scene を Editor で開いて Play する） | `BindTransition` の唯一の利用（TweenNumber + Flash + Shake） | ゲームの状態を ViewModel に持つ |
| ConfirmDialog | Dialog | `HpGaugeScene` が `AddChild(Self, "ConfirmDialog")`。自分で `Remove(Self)` | 入退場は Fade + Scale（Rewind） | 文言は View に固定。決定の値は捨てている |
| InGame の HUD | Normal | `InGameSession` と一緒に在る | 無し | 約 10 Hz の polling（`UniTask.Delay(100)`） |

- 全画面が UI Toolkit である。uGUI は Debug 用の `DebugProfilerView` だけ（06 `:14` の IK-10）。style は UXML の inline で、USS は 1 file だけ。UI の prefab は無い。〔調査〕
- **動的な UI は 0 件。** `ScrollView`・`ListView`・要素の複製・collection の購読は、製品の code と UXML に無い。〔確認〕
- 重なりの前例は ConfirmDialog の 1 つだけ。開く側は引数を渡さず、戻りの `SceneRequest` を捨てている。決定の値は開いた側へ返らない。`Remove(Self)` を重ねて呼ぶ事への guard も無い。〔確認〕
- InGame の木は、`InGameScene` → `InGameSession`（実体なし。service の hub）→ `InGameUI`（HUD）・`PlayerScene`（どちらも `NecessaryAlways`）、`Result`・`Season_*`（`OnDemand`）。player の操作で InGame を抜ける導線は無い。pause・menu・inventory の型も無い。〔調査〕
- `SampleGame.InGame` と `SampleGame.OutGame` は互いを参照できない（27 章 `:77`）。OutGame の `ConfirmDialog*` を InGame から使う事はできない。〔確認〕
- **Scene つきの画面を 1 つ足す手数は、ConfirmDialog の例で約 10 か所である**〔調査〕（factory の switch と、期待表を持つ test は〔確認〕）:

| # | 触る物 | 例 |
|---|---|---|
| 1 | `SceneBase` 派生・View・ViewModel・UXML（4 file、計 232 行） | `SG/OutGame/ConfirmDialog/` |
| 2 | Unity の Scene（View の component と `_visualTreeAsset`） | `ConfirmDialog.unity` |
| 3 | SceneGraph の node | `unity/Assets/SceneGraphData/Nodes/ConfirmDialog.asset` |
| 4 | SceneGraph の edge と配置 | `unity/Assets/SceneGraphData/Graphs/Total.asset` ほか |
| 5 | 生成物の `SceneResource` と、親の `_children` | `unity/Assets/OneStarMakerCommon/SceneMap/ConfirmDialog.asset` |
| 6 | 生成物の Map の行 | `…/SceneMap/SceneResourceMap.asset` |
| 7 | Addressables の entry | `unity/Assets/AddressableAssetsData/AssetGroups/Default Local Group.asset` |
| 8 | factory の switch の 1 行（無いとロード時に落ちる） | `SG/DependOnAll/GameSceneFactory.cs:91-130` |
| 9 | 名前の文字列（factory・開く側・asset に同じ文字列を書く） | `SG/OutGame/HpGauge/HpGaugeScene.cs:52` |
| 10 | 配線を固定している test（期待表、hash） | `SG/Tests/Editor/Build/SampleGameUnitLayoutTests.cs:60-70` ほか |

- この例の Scene は、画面ごとの使い捨ての Editor script（`SG/DependOnAll/Editor/HpGaugeSliceSceneCreator.cs`）が作った。汎用の道具ではない。〔調査〕
- 文書は、source の側の `SceneResourceMap` を更新しただけでは install 済みの directory の map は更新されないと書く（27 章 `:102`）。**通常の Play の経路（Content Directory）で、新しい Scene を開けるまでの手順は未確認**である。

### 2.11 test と確認の道具

- Framework の UI の test は `T/UISystem/` に在る（Runner 5 class、Binding、合成、TransitionBinder、`UICommon`、初期フォーカス、View の寿命 ほか）。代役は `ManualBehavior`（手で完了させる）・`RecordingBehavior`・`SnapOnlyManualBehavior`。実時間の Fade や Scale を流す test は無い。〔確認〕
- Scene の木を実物の `UICommon` つきで動かす土台が在る（`SceneDirectorTestBase`、`TestableSceneDirector`）。`GameSceneCommandTests` は HpGauge の下に ConfirmDialog を開いて閉じる（`SG/Tests/App/GameSceneLoggingTests.cs:320-382`）。〔確認〕
- View だけを Scene も `UICommon` も無しで立てる道が在る（`AddComponent<View>()` → `AssignVisualTreeAssetForEditor` → `Initialize()`）。〔調査〕
- test の asmdef は全て Editor 専用である。`SampleGame.Tests` は InGame を参照するが、`SampleGame.Tests.Editor` は InGame を参照しない。〔確認〕
- 無い物: HUD と `InGameUI` の test、連打の test、画面をまたぐ focus の test、device からの navigation の test。〔調査〕
- Editor の確認の道具は、開いている Scene を初期登録に使う Play（HpGauge の入口）と、Scene の木の snapshot `osm.scenes`。「この画面だけを起動する」menu と、ダミーデータの preview は無い。〔調査〕
- test の規則: `Task.Delay` / `Thread.Sleep` を使わない。待ちは signal か、注入した時間で進める（`AGENTS.md`）。

### 2.12 文書と実装の食い違い（このスパイクに効く物）

| # | 文書 | 実装 | 効く所 |
|---|---|---|---|
| 1 | 「1 シーン = 0 or 1 UIView」は「構造的強制」（06 `:23`） | 最初に見つけた `UIView` を登録するだけ。2 つ目は検出されずに無視される（`SS/SceneBase.cs:332-344`）〔確認〕 | Scene と View の単位（§6） |
| 2 | `SceneContext` は「`OnPreLoadedImpl` 以降で読める」（05 `:564-570`） | PreLoad の hook が戻った後に渡す。PreLoad の中では読めない（`SS/KernelHost/SceneStageRunner.cs:237-243`）〔確認〕 | 詳細画面へ引数を渡す（UI-SP-4） |
| 3 | 「Stable = ユーザー操作を受け付けられる唯一の状態」（05 `:67`） | 入力を Scene の状態で切る code は製品に無い（`SetInteractionState` の呼び手 0）〔確認〕 | 遷移中の入力（UI-SP-2） |
| 4 | 連打の抑止は「Command 層」（06 `:565`） | Command の型が無い〔調査〕 | 連打（UI-SP-2） |
| 5 | UI は「uGUI（Phase 4 で UI Toolkit 段階移行予定）」（`unity/Assets/README.md:22`） | 全画面が UI Toolkit〔確認〕 | 技術の選択（§4.5） |
| 6 | `InputManager` は「未着手」（`unity/Assets/ARCHITECTURE.md` ほか 2 章） | 実装済みで、製品では未使用〔調査〕 | 入力（UI-SP-1） |
| 7 | 「1つの UpdateSystem の例外で、他のシステムの Tick を止めない」（`AGENTS.md`） | 例外は frame を中断して伝播する。test もそれを固定している。PR #265 が扱う〔調査〕 | UI の要素を Update に載せる時 |
| 8 | 要素の取得と配線は `OnRootCreated` に閉じる（06 `:424`） | 動的な要素の前例が無く、契約がどう当たるかが決まっていない（食い違いではなく、未定義） | 動的な要素（UI-SP-3a） |
| 9 | 「目安: 1 UIView の要素数 < 50」（06 `:28`） | 50 件の list は 1 つの View で目安を超える。目安が動的な list を数えるかは書かれていない | Scene と View の単位（§6） |

## 3. 既存機能と不足機能の一覧

### 3.1 分類の読み方

- A: 既存の実装でそのまま対応できる。B: 既存の実装の組み合わせで対応できる。C: SampleGame の側の追加の実装で対応できる。D: Framework の拡張が要る。E: 既存の設計の見直しが要る可能性が在る。F: 実証するまで判断できない。
- 1 つの要求に 2 つの分類を付けた行は、分かっている部分と、実証を要する部分を分けて書いている。
- **分類は実行の前の見込みである。** 確定は UI-SP-6 が、各スライスの証拠から行う。根拠の path は §2 の表に在る物を繰り返さない。

### 3.2 一覧

**InGameMenu の開閉（依頼 3.1）**

| # | 要求 | 分類 | 根拠と補足 | 確かめる所 |
|---|---|---|---|---|
| 1 | InGame を残したままメニューを開き、閉じて戻る | A | `OnDemand` の子を `AddChild` し、`Remove` する。親の状態は変わらない。ConfirmDialog が同じ形（§2.6、§2.10） | UI-SP-1 |
| 2 | メニューの Scene を InGame の木に足す | C、F | 手数は約 10 か所（§2.10）。通常の Play の経路で新しい Scene を開けるまでの手順は未確認 | UI-SP-1 |
| 3 | 開閉の Behaviour（Fade + Scale） | A | Title と ConfirmDialog が同じ組を使う | UI-SP-1 |
| 4 | ゲームの側の入力を切る | C、F | 今の切替は `FlyController.InputEnabled`（書く面は `internal`）。Framework の `InputManager` は製品で未使用で、採用は初めてになる（§2.8） | UI-SP-1 |
| 5 | メニューを開く入力 | C | Player の map に Menu の action が無い。Escape は `FlyController` が先に使う（§2.8） | UI-SP-1 |
| 6 | ゲーム進行の停止・継続 | D、E、F | 止める口は Layer 単位だけで、SampleGame の進行は Layer に載っていない。Scene 単位の停止は意図して作られていない。`Time.timeScale` は UI の演出と待ちの loop を巻き込む恐れが在る（§2.4、§2.7） | UI-SP-1 |
| 7 | 止めている間も UI の演出を動かす | F | Library の補間の時計が未確認（§2.4） | UI-SP-1 |
| 8 | メニュー表示中も必要な UI の更新を続ける | B、F | HUD は `UniTask.Delay(100)` の polling。止め方で結果が変わる | UI-SP-1 |
| 9 | 背面（HUD）への入力の抑止 | A、F | pointer は Blocker が止める。keyboard と gamepad の focus は未確認（§2.5） | UI-SP-1 |

**階層のあるメニュー（依頼 3.2）**

| # | 要求 | 分類 | 根拠と補足 | 確かめる所 |
|---|---|---|---|---|
| 10 | 複数のメニューから選んで進む | B | 根の Scene が `AddChild(Self, 子)`。子は定義上の直接の子（§2.6） | UI-SP-2 |
| 11 | 1 つ前に戻る | B | 子が `Remove(Self)`。親は生きたまま。親が子の終わりを知る口は `WhenEnded`（読んでいる製品の code は無い） | UI-SP-2 |
| 12 | 同じ階層の別のメニューへ切り替える | C、E | `Remove(今の子)` → `AddChild(次の子)` の順を Game が書く。`Switch` は履歴が Director に 1 本で、アプリの遷移と共有になる | UI-SP-2 |
| 13 | 深い階層から全体を閉じる | A | 根の `Remove` 1 回で部分木が閉じる（子が先） | UI-SP-2、UI-SP-4 |
| 14 | 親と子の表示・非表示 | C、D | `UICommon` に隠す口が無い。View が自分の Root の表示を切る事はできる。親へ「覆われた」の通知は無い（§2.2、§2.6） | UI-SP-2 |
| 15 | 親の操作部を見せたまま子を切り替える（tab 型） | E、F | 子を Scene（Modal）にすると、子の Blocker が親を遮る〔推論〕。1 View の中の panel にする道は FE-3（未実装） | UI-SP-2 |
| 16 | 操作できるメニューの制御 | C、D | focus の閉じ込めも、下の View を操作不能にする口も無い（§2.5） | UI-SP-2 |
| 17 | 戻った時の選択の復元 | C、D | focus の復帰は未実装（文書が明記） | UI-SP-2 |
| 18 | 遷移中の要求と連打 | C | 素の `Add` / `Remove` に遷移中の印は無い。Game が落とす（`SceneFlow.CanStartSwitch` が前例。`SG/Common/Scripts/SceneFlow/SceneFlow.cs:71-79`）。Command の型は無い | UI-SP-2 |
| 19 | 「戻る」の入力 | C、F | navigation の event を扱う画面が 0（§2.5） | UI-SP-2 |

**ScrollView と動的な要素（依頼 3.3、5.3）**

| # | 要求 | 分類 | 根拠と補足 | 確かめる所 |
|---|---|---|---|---|
| 20 | ScrollView に 50 件を並べる | A、F | UI Toolkit の標準の control。OSM では未使用。「要素数 < 50」の目安との関係は未定義（§2.12 の 9） | UI-SP-3a |
| 21 | データから Item を動的に作る | C | item の template の複製と、要素ごとの配線は View が書く。helper は無い。契約 2 条（`OnRootCreated` に閉じる）の当て方が未定義 | UI-SP-3a |
| 22 | Item ごとの表示状態、Item の ViewModel、collection | C、B | 親子の ViewModel と collection の binding の型は無い。ObservableCollections は参照だけ在る | UI-SP-3a |
| 23 | Item ごとの購読の解除 | D | `Track` は View に 1 つで、個別に外せない。要素ごとの入れ物は Game が作る（§2.3） | UI-SP-3a |
| 24 | Item の追加・削除・再構築 | C、F | 前例が無い | UI-SP-3a |
| 25 | 個別の選択（focus と選択の関係）、選んだ要素への scroll | F | 前例が無い | UI-SP-3a |
| 26 | 入場の演出の前に list の中身を入れる | B、F | Scene の配線は `OnStabledImpl`（`ViewIn` の後）が慣例。`Initialize()` で先に Root を作る道は在るが前例が無い（§2.3） | UI-SP-3a |

**要素ごとの Behaviour（依頼 3.4、5.4）**

| # | 要求 | 分類 | 根拠と補足 | 確かめる所 |
|---|---|---|---|---|
| 27 | 画面と要素で、別々の Behaviour を並行に動かす | A | Runner は対象ごとに独立。Title が 2 Runner の前例 | UI-SP-3b |
| 28 | 同じ要素への競合 | A、E | 同じ Runner の中は割り込み 3 種で収束する（test つき）。別の Runner や USS が同じ style を書く時の調停は無い（§2.4） | UI-SP-3b |
| 29 | 親の終了で要素の Behaviour を終える | B | `Track` した Runner は View の破棄で `Dispose` される。要素ごとの Runner の置き場は 23 と同じ問題 | UI-SP-3b |
| 30 | 実行中に Item を破棄する | C | Runner は要素の着脱を見ない。Game が `Dispose` する規律になる | UI-SP-3b |
| 31 | 同じ Behaviour を別の要素で再利用する、設定を共有する | A | Library は設定と実行時の値が分かれている。自作の物の規則は書かれていない | UI-SP-3b |
| 32 | Select / Deselect（状態で駆動） | A | `BindTransition`。HpGauge が唯一の前例 | UI-SP-3b |
| 33 | 決定の演出（出来事で駆動） | A | `runner.Run` を直接呼ぶ（Title の pulse が前例） | UI-SP-3b |
| 34 | Hover / Focus | A、F | 文書の方針は USS の擬似 class。USS での制作の前例は 1 file だけ。C# の Behaviour が残す inline の style と競合する恐れ〔推論〕 | UI-SP-3b |
| 35 | 子メニューの Slide | D、F | Library に無い。Game は LitMotion を参照できない。USS の transition で代える道は未確認 | UI-SP-2 |
| 36 | 制作者が Behaviour の組み合わせを変える | F | `BehaviorAsset` は利用 0、専用の Inspector 無し | UI-SP-3b |
| 37 | ゲーム固有の処理からの独立 | A | Behaviour が見るのは `VisualElement` と payload だけ | UI-SP-3b |

**ItemDetail と状態の復元（依頼 3.5）**

| # | 要求 | 分類 | 根拠と補足 | 確かめる所 |
|---|---|---|---|---|
| 38 | 選んだ Item の情報を渡して開く | B | `SceneAddOptions.Context`。読めるのは `OnInitialize` から（§2.12 の 2）。ConfirmDialog は使っていない | UI-SP-4 |
| 39 | 詳細を閉じて一覧へ戻る、詳細から全体を閉じる | B、A | 11 と 13 に同じ | UI-SP-4 |
| 40 | 選択と scroll の位置の復元 | A、F | 一覧が生きたままなら、追加の code 無しで残る見込み。一覧を作り直す場合は、layout の前に scroll の位置を入れても効かない恐れが在る〔推論〕 | UI-SP-4 |
| 41 | 重ねた画面から結果を返す | C | 専用の口は無い（`WhenEnded` は理由だけ。ほかは service か、Context に入れた callback） | UI-SP-4 |

**横断（依頼 5.5、5.6、§6）**

| # | 要求 | 分類 | 根拠と補足 | 確かめる所 |
|---|---|---|---|---|
| 42 | 親の終了で子が必ず終わる | A | Scene の木の規則と test（§2.6） | UI-SP-5 |
| 43 | 開いている途中で閉じる、閉じている途中で開く | A、C | Scene System の規則は在る。入力と表示の後始末は Game の側 | UI-SP-1 |
| 44 | 生成と asset の取得の失敗 | A、C | 個体の `Failed`、登録の巻き戻し、再 `Add` は在る。開いた側の復帰は Game の側 | UI-SP-5 |
| 45 | 取り消した後に古い非同期が完了する | B、C | asset は `LoadSceneScopedAssetAsync` が守る。View と ViewModel の側は、Scene の寿命の token が無いので Game が持つ（§2.6、§2.9） | UI-SP-5 |
| 46 | 特定のメニューだけを起動して確認する | B、F | 開いている Scene を登録する Play。InGame の子で通るかは未確認 | UI-SP-1 |
| 47 | ダミーデータで UI を確認する | C | preview の仕組みは無い | UI-SP-3a |
| 48 | UI の操作を自動で行う | B | `NavigationSubmitEvent` の送出、handler の直接の呼び出し（§2.5、§2.11） | 各スライス |

### 3.3 Framework の不足の候補と、分類 1〜6 の見込み

分類は依頼 §7 の 6 つである（1: SampleGame 固有の実装、2: 利用方法・規約の整理、3: 不具合の修正、4: 小規模な機能の追加、5: 新規の Framework 機能の候補、6: アーキテクチャの再検討）。**見込みであり、スパイクの前に Framework を変える根拠にはしない。**

| # | 不足の候補 | 見込み | 確定に要る証拠 |
|---|---|---|---|
| N-1 | Scene つきの画面 1 つの追加が約 10 か所で、そのうち登録と生成が 6 か所 | 2 か 4 | 2 つ目・3 つ目のメニューを足した時の実測（専用の UI Editor は対象外。記録に留める） |
| N-2 | `UICommon` に「隠す」「操作を止める」が無い。親へ「覆われた」の通知が無い | 2 か 4 | Game の回避の code の量と、画面ごとの重複 |
| N-3 | 子の Blocker が親の操作部を遮る（tab 型を Scene で作れない） | 2 か 4 か 6 | 実行での再現。panel の形で作った時の手数 |
| N-4 | focus の閉じ込めと復帰が無い | 4 | 背面へ focus が移る事の再現、回避の code |
| N-5 | 要素ごとの寿命の入れ物が無い（`Track` を個別に外せない） | 4 | Item の増減で購読と Runner が溜まる事の test、回避の code の量 |
| N-6 | collection の binding と、item の template の helper が無い | 1 か 4 | list 1 つを作るのに Game が書いた行数と、管理した物の数（list は 1 つしか作らないので、重複の証拠は取れない） |
| N-7 | UI の演出の時計を選べない | 4 か 6 | `Time.timeScale = 0` での `ViewIn` の観測。Architecture 26 章（時間の権威）との関係 |
| N-8 | Slide の Behaviour が無く、Game は LitMotion を参照できない | 2 か 4 | 3 つの作り方（USS の transition、既存の Fade で代える、Library への追加の試作）の手数の比較 |
| N-9 | Scene の寿命の `CancellationToken` が公開されていない | 4 | 画面ごとに自前の CTS を書いた数 |
| N-10 | 重ねた画面から結果を返す口が無い | 2 か 4 | 今回は返す値が小さいので、記録だけ |
| N-11 | 素の `Add` / `Remove` に遷移中の印が無い。Command の型が無い | 2 か 5 | 同じ guard を書いた場所の数（§15 の基準） |
| N-12 | `InputManager` が製品で未使用。map の切替は最後の書き手が勝ち、重なった UI の戻りを表せない。edge が無い | 4 か 5 | UI-SP-1 の試用の記録 |
| N-13 | Scene 単位の Update の停止が無い。SampleGame の進行は Layer に載っていない | 1 と、5 か 6 | 止め方 3 案の観測。[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) が「利用者が居ない」として作らなかった物の、最初の利用者になるかどうか |
| N-14 | `BehaviorAsset` を制作者が編集する道が確かめられていない | 2 か 4 | 既定の Inspector で編集できるかの確認 |
| N-15 | §2.12 の食い違い 1〜6 | 2 か 3 | 各スライスで再現した物だけ |
| N-16 | 「この画面だけ起動する」「ダミーデータで確認する」道が無い | 2 か 4 | 開いている Scene の Play で InGame の子を起動できるか |

## 4. 実証ユースケース

### 4.1 論理の構成

依頼 §3 の構成をそのまま使う。これは UI の論理の構成で、Scene・GameObject・class の構成ではない（その候補は §6）。

```
InGame
└ InGameMenu
   ├ ItemMenu
   │  ├ ScrollView（Item A、Item B、… 約 50 件）
   │  └ ItemDetail
   ├ EquipmentMenu（ダミー）
   └ StatusMenu（ダミー）
```

### 4.2 実証する操作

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

### 4.3 代表の Behaviour の組

依頼 3.4 の例を全部は作らない。粒度と駆動の違う 5 つを選ぶ。うち 3 つは同じ Item の要素に掛かるので、並行・競合・終了を 1 か所で見られる。

| 粒度 | 対象 | 演出 | 駆動 | 使う物 | 既存か |
|---|---|---|---|---|---|
| 画面 | InGameMenu の根 | Fade + Scale（入場・退場） | `ViewIn` / `ViewOut` | `ParallelBehavior(Fade, Scale)`、Rewind | 既存（Title・ConfirmDialog と同じ） |
| 画面の部品 | 子メニュー | Slide（入場・退場） | `ViewIn` / `ViewOut` | 無い。N-8 の 3 案を比べる | **不足** |
| 要素（状態） | Item | Select / Deselect の拡大・縮小 | `BindTransition`（選択の状態） | `ScaleBehavior`、FromCurrent | 既存の組み合わせ |
| 要素（出来事） | Item | 決定の Flash | `runner.Run` を直接 | `FlashBehavior` | 既存 |
| 要素（一時） | Item | Hover / Focus | USS の擬似 class と transition | C# 無し | 文書の方針（制作の前例は薄い） |

### 4.4 ダミーデータと、作らない物

- Item は約 50 件。欄は id・名前・種別・説明の 4 つ。`SampleGame.InGame` の中の固定の表（code）で、保存・効果・所持数の変化は持たない。追加と削除は確認用の操作だけが行う。
- EquipmentMenu と StatusMenu は、見出しと「戻る」だけの画面にする。
- 依頼 §8 の対象外（インベントリ、装備、ステータスの計算、アイテムの使用、保存、本番の品質のデザイン、大きな演出、ScrollView の仮想化、汎用の pool、専用の UI Editor、汎用の Navigation と Pause の完成、UI System と Scene System の作り直し）は作らない。関係する設計の問題を見つけたら、記録に「将来の検討」として残す。

### 4.5 UI の技術（推奨）

**UI Toolkit だけで作る。** uGUI は使わない。

- 既存の 5 画面は全て `UIToolkitView` で、文書も「UI Toolkit 直行済み」とする（06 `:14`）。uGUI の経路は Debug 用の `DebugProfilerView` に残るだけである。
- Binding（`Label`・`Button`・`VisualElement` の拡張）と Behaviour（`BehaviorRunner` の対象は `VisualElement`）は UI Toolkit の上に在る。uGUI で作ると、確かめたい物を通らない。
- ScrollView は UI Toolkit の標準の control を使う。`ListView`（Unity が持つ仮想化つきの list）は使わない。要素の使い回しが入ると、要素ごとの寿命の問い（N-5）が別の問いに変わるからである。使わなかった事と理由を記録に残す。
- 両方の技術での実証は依頼の対象外である。

## 5. 検証仮説

仮説は、実行すると「成立」「不成立」「判定不能」のどれかで答えられる形にした。各スライスは着手の時に、自分の仮説を問いと判定の規則へ具体化して、run の前に固定する（§9.1）。

| # | 仮説 | 不成立になる例 | スライス |
|---|---|---|---|
| H-1 | 構造。メニューの根と、寿命と制作の単位が独立した画面は `OnDemand` の子 Scene に、list の Item は View の中の要素にする分け方で、依頼 3.1〜3.5 を作れる | tab 型の切替が Blocker に遮られて作れない。Scene を足す手数が、制作の単位として重すぎる | UI-SP-1、UI-SP-2 |
| H-2 | Navigation。進む・戻る・全体を閉じる・親の終了での子の終了は、Scene の親子（`AddChild`・`Remove`・部分木の閉鎖）で表せる。Game が足すのは、同じ階層の切替の順、遷移中の要求を落とす判定、選択の復元だけで、同じ形の code が画面ごとに増えない | 同じ guard・履歴・復元の code が 2 つ以上の画面に同じ形で現れる。Scene の親子で表せない状態（表示、操作できる）を Game が別に持つ | UI-SP-2、UI-SP-4 |
| H-3 | 入力の復帰。ゲームの入力の停止は「開いた側が切り、子の `WhenEnded` で戻す」形で、どの終わり方（正常、途中で閉じる、失敗、親の終了）でも戻る | 戻らない終わり方が 1 つでも在る。Escape の二重の処理で cursor の状態がずれる | UI-SP-1、UI-SP-5 |
| H-4 | 時間。ゲーム進行を止める場合でも、UI の演出と必要な UI の更新は動く | `Time.timeScale = 0` で `ViewIn` が終わらず、メニューの Scene が Stable に達しない。HUD の更新が止まる | UI-SP-1 |
| H-5 | 背面。Modal の Blocker と初期フォーカスで、keyboard と gamepad でも背面の UI を操作できない | focus が HUD か親メニューへ移る | UI-SP-1、UI-SP-2 |
| H-6 | 動的な要素。Item の生成・配線・破棄は、既存の契約（ViewModel は Stable State だけ、購読は View の寿命へ、時間は Runner）の延長で書け、Item の増減で漏れを作らない | `Track` を外せない事で購読か Runner が溜まる。契約 2 条を破らないと書けない | UI-SP-3a |
| H-7 | Behaviour の粒度。§4.3 の 5 つが独立に動き、同じ設定を約 50 の Item で共有しても干渉しない | ある Item の演出が別の Item の表示を変える。画面の演出が要素の演出を止める | UI-SP-3b |
| H-8 | Behaviour の競合と終了。同じ要素への競合は収束し、Item の破棄と親の終了の後に実行が残らない | 別の Runner か USS との競合で、静止時の表示が Stable State と一致しない。破棄の後も `ExecuteAsync` が走る | UI-SP-3b |
| H-9 | 復元。ItemDetail から戻った時の選択と scroll の位置は、一覧を生かしたままなら追加の code 無しで残る。一覧を作り直す場合も、Game の小さな保存で戻せる | focus が戻らない。scroll の位置が先頭に戻る。復元の code が layout の完了を待つ仕掛けを要る | UI-SP-4 |
| H-10 | 異常系。依頼 5.6 の 11 の場面で、最終状態が「メニューが無く、入力がゲームに戻り、View・Blocker・購読・Runner・Update の要素が残っていない」か「メニューが操作できる」のどちらかに収束する | どちらでもない状態で止まる。残った物が在る | UI-SP-1〜UI-SP-5 |
| H-11 | 制作の手数。メニュー 1 つ、Item の表示の形式 1 つ、Behaviour の変更は、限られた file と手順で済む。制作者は code に触れずに、見た目と演出の値を変えられる | 値の変更に C# の編集が要る。メニュー 1 つの追加に、画面と関係の無い file の編集が多い | UI-SP-2、UI-SP-3b、UI-SP-6 |

依頼 §11 の 11 の問いと、仮説の対応は §14.1 に置いた。

## 6. Scene 構成と UI 構成の候補

### 6.1 3 つの候補

| | S-A: 全部を Scene にする | S-B: 1 つの Scene・1 つの View にまとめる | S-C: 混成（出発点の推奨） |
|---|---|---|---|
| 形 | 根、子メニュー 3 つ、詳細の 5 Scene | 根の Scene 1 つ。子メニューと詳細は View の中の panel | 寿命と制作の単位が独立した画面は Scene、それより小さい物は View の中の要素 |
| 寿命の保証 | Scene の木が保証する（親の終了で子が終わる） | panel の寿命は Game が管理する。Framework の保証は無い | Scene の部分は木が保証。View の中は Game |
| 追加の手数 | 画面ごとに約 10 か所（§2.10） | 最小（Scene は 1 つ） | 画面の形ごとに違う。両方を測れる |
| 制作の単位、並行作業 | 画面ごとに Scene・UXML・class が分かれる | 1 つの UXML と View に集まる | 混在 |
| asset のロード | 画面を開くたびに Scene をロードする。Update の活性化の gate も毎回閉じる（§2.6） | 最初に全部ロードする | 混在 |
| 状態の保持 | 親は生きたままなので残る。切り替えで離れた子は消える | 全部残る | 混在 |
| 背面の入力 | Blocker と初期フォーカスが自動で付く | Game が panel ごとに書く | 混在 |
| 既存の原則 | 「UIView を分けたいなら子シーンを分ける」（06 `:11`）に沿う。tab 型は作れない恐れ〔推論〕 | 「巨大な MainMenu は禁止」「要素数 < 50」（06 `:12`、`:28`）に反する。FE-3 の「独自の Stack」を Game が書く | 原則の当てはまる範囲を、形ごとに確かめられる |

**出発点は S-C にする。** 理由は、依頼 5.1 の問い（どの単位を Scene にし、どの単位を Scene の中の要素にするか）に、両方の形を実際に作って比べないと答えられないからである。S-A と S-B はどちらか片方の形しか測れない。S-C は決定ではなく、UI-SP-2 の結果で変える（§9 の各スライスの「計画を変える条件」）。

### 6.2 S-C の構成（候補）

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
- 置き場所の候補は `unity/Assets/SampleGame/InGame/InGameSession/InGameMenu/`。asmdef は既存の `SampleGame.InGame` を使い、新しい asmdef は作らない。content の単位は、`PlayerScene` と同じ `InGameScene` に入る見込みである〔推論〕（根拠は `SG/Tests/Editor/Build/SampleGameUnitLayoutTests.cs:60-70` の期待表。確かめるのは UI-SP-1。§19 の 5）。path は予算（`tools/path-budget.json`）に収まる。

### 6.3 「1 Scene = 0 or 1 UIView」の当てはまる範囲（確かめる事）

- 原則は「Scene が登録する View は 1 つ」を決めている。View の中に、寿命の違う要素（panel、list の Item）を幾つ持てるかは決めていない。
- S-C は、この原則を変えずに使う。確かめるのは、View の中の要素の寿命を Game が管理する時の手数と事故（N-5）、tab 型を Scene で作れるか（N-3）、「要素数 < 50」の目安が動的な list に当たるか（§2.12 の 9）の 3 つである。
- 原則そのものを変える提案（1 Scene に複数の View、Scene を持たない View）は、このスパイクでは作らない。要ると分かったら、分類 6 として記録する。

## 7. 責務分担と寿命管理の候補

### 7.1 寿命の単位と所有者

| 単位 | 寿命 | 所有者の候補 | Setup / Teardown の置き場 | 親の終了で終わる事を保証する物 |
|---|---|---|---|---|
| InGame（`InGameSession` の部分木） | アプリの遷移 | Scene System | 既存 | 既存 |
| InGameMenu の根 | 開く〜閉じる | Scene System。開く要求を出すのは InGame の側（`InGameSession` か `PlayerScene`。どちらかは UI-SP-1 が決める。HUD の `InGameUI` には置かない。§17） | Scene の hook | Scene の木 |
| 子メニュー（Scene の形） | 進む〜戻る | 親の Scene が `AddChild(Self, …)` で開く | Scene の hook | Scene の木 |
| 子メニュー（panel の形） | 根の View と同じ。表示だけを切り替える | 根の View と ViewModel | View | View の破棄 |
| ItemDetail | 決定〜戻る | ItemMenu の Scene | Scene の hook | Scene の木 |
| ScrollView と Item の要素 | ItemMenu の View の中。Item は list の変更で増減する | ItemMenu の View | View が作り、外す | View の破棄で Root ごと消える。**途中の増減は保証が無い** |
| 画面の ViewModel | View と同じ | View（`SetViewModel`） | 既存 | View の破棄 |
| Item の ViewModel（持つ場合） | Item のデータが list に在る間 | 画面の ViewModel | 画面の ViewModel | ViewModel の破棄 |
| Item の購読と Runner | Item の要素と同じ | ItemMenu の View（要素ごとの入れ物を作る） | View | **仕組みが無い。** 入れ物の集まりを `Track` に 1 回載せる形を試す（N-5） |
| メニューの中の Navigation の状態（今の子、選択、戻り先） | 根が開いている間 | 根の Scene か、根の ViewModel（UI-SP-2 が比べる） | — | 根の終了 |
| ゲームの入力の停止、進行の停止 | 根が開いている間 | **開いた側（InGame）。** 子の hook には置かない | 開く要求の時に切り、根の `WhenEnded` で戻す | 開いた側の `WhenEnded` の購読 |
| ダミーデータ | 根が開いている間（code の固定の表から、開くたびに作る） | メニューの根（`IInGameSessionServices` には足さない。§17） | 根の Scene の hook | 根の終了 |
| UI の asset（UXML、USS、item の template） | Scene の実体と同じ | Scene の実体（View の `[SerializeField]`） | Scene のロードとアンロード | Scene の解放 |

入力の停止を「開いた側」に置く理由は、Scene System の規則に在る。片付けの hook は、対になる入口に入った個体にだけ呼ばれる（05 `:171`）。子が `OnStabledImpl` で入力を切り、`OnPreUnLoadedImpl` で戻す形にすると、入場の途中で閉じた時や失敗した時に、切る・戻すの対が崩れうる。開いた側が、要求を出す時に切り、子の終わり（理由を問わない）で戻せば、対は 1 か所に閉じる〔推論〕。H-3 がこれを確かめる。

### 7.2 寿命の関係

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

### 7.3 非表示と破棄の使い分け（候補の規則）

- 戻れば元に戻る物（親メニュー、一覧）は、子が上に載っている間も存在させたままにする。隠すかどうかは見た目で決める。隠すなら、View が自分の Root の表示を切る（`UICommon` に口が無い事と、親が「覆われた」を自分で知る必要が在る事は、N-2 として記録する）。
- 同じ階層の切り替えで離れた子（Scene の形）は破棄する。再び開いた時の状態は、根が持つ小さな保存から戻す（UI-SP-4 が、要るかどうかも含めて確かめる）。
- panel の形の子は、破棄せずに隠す。
- 購読を、隠している間に止めるかどうかは、UI-SP-3a が「止めない」から始めて、困る事が在るかを見る。

### 7.4 Setup と Teardown の置き場（既存の制約から来る候補）

- View の要素の取得と配線は `OnRootCreated`。Scene から View / ViewModel への配線は、慣例では `OnStabledImpl`（`ViewIn` の後）である。この慣例のままだと、list の中身は入場の演出の後に入る。入場の前に入れたい時は、`OnLoadedImpl` で `Initialize()` を呼んで先に Root を作る道を試す（§3.2 の 26）。
- 引数は `SceneContext` で渡し、`OnInitialize` 以降で読む（§2.12 の 2）。
- 非同期の処理を持つ Scene は、自前の CTS を作り、`OnPreUnLoadedImpl` で取り消す（既存の Scene と同じ。N-9 として数を記録する）。

## 8. 設計上の論点と代替案

### 8.1 Scene と UI の寿命

§6 と §7 に置いた。

### 8.2 Navigation

**状態の区別（依頼 5.2）と、今ある読み口。**

| 状態 | 今ある読み口 | 無い物 |
|---|---|---|
| 存在している | 個体が生きている（`IScenes.Find`、`ISceneInstance.WhenEnded`） | — |
| 表示されている | `UICommon` に登録されている（`GetUIView`）。隠す口が無いので、Framework の上では「存在 = 表示」になる | 隠している状態 |
| 操作できる | 個体の `IsAvailable`（Ready に達していて、閉じ始めていない）まで | 一番上に居るか、focus を持っているか |
| 遷移中 | 個体の `HasReachedReady`・`IsClosing`、Runner の `IsTransitioning`、`Transitions.IsBusy`（`Switch` と `GoBack` だけ） | 素の `Add` / `Remove` をまたぐ、1 つの「遷移中」の印 |
| 戻り先 | 重ねる形では親（`ISceneInstance.Parent`）。置換の形では `History`（Director に 1 本） | メニューの中だけの履歴 |
| 破棄予定 | `IsClosing` | — |

```mermaid
stateDiagram-v2
    state "開いている途中" as Opening
    state "操作できる" as Active
    state "覆われている（子が上に居る）" as Covered
    state "閉じている途中" as Closing
    [*] --> Opening: AddChild
    Opening --> Active: ViewIn が済み Stable
    Active --> Covered: 子を開いた
    Covered --> Active: 子が終わった
    Active --> Closing: Remove
    Covered --> Closing: 自分か祖先の Remove
    Opening --> Closing: Remove
    Closing --> [*]: 終わった
```

「覆われている」は、Framework に読み口が無い状態である。Game が自分で持つ事になる。

**作り方の代替案。**

| | NV-1: 重ねる（出発点） | NV-2: 置き換える | NV-3: View の中の stack |
|---|---|---|---|
| 口 | `AddChild` / `Remove(Self)` | `Transitions.Switch` / `GoBack` | Game の code（FE-3 の向き） |
| 進む・戻る | 子を開く・子が自分を閉じる。親は生きたまま | 前の画面を外して次を出す。戻るは名前への復帰で、状態は戻らない | panel の表示の切り替え |
| 全体を閉じる | 根の `Remove` 1 回 | 根の `Remove` 1 回 | 根の `Remove` 1 回 |
| 履歴 | 木そのもの（持たない） | Director に 1 本、最大 8 件。**アプリの遷移（Title → Home → InGame）と共有になる** | Game が持つ |
| 重なった要求 | 調停が無い。Game が落とす | `Rejected(Busy)` | Game が落とす |
| 状態の復元 | 親が生きているので残る | Game が保存して戻す | 残る |
| 見込み | 依頼 3.2 と 3.5 に合う | メニューの中の遷移には合わない見込み（履歴の共有と、状態が消える事）。UI-SP-2 が読みを 1 回確かめて、記録する | S-C の panel の部分で使う |

**責務の置き場（出発点）。**

| 責務 | 出発点 | 比べる相手 |
|---|---|---|
| Open / Close（根） | InGame の側が `AddChild`。根が `Remove(Self)` | — |
| Push（進む） | 親の Scene が `AddChild(Self, 子)` | 根が全部を開く形。`AddChild` は直接の子しか受けないので、木を平らにする事になり、詳細の寿命が一覧に結ばれなくなる |
| Pop / Back | 子が `Remove(Self)`（ConfirmDialog と同じ） | 親が `Remove(子)` |
| CloseAll | 根の service（例: `CloseMenu()`）を、子が祖先からたどって呼ぶ | 子が根の個体を直接 `Remove` する |
| 遷移の履歴 | 持たない（木が履歴） | 根が list を持つ |
| 選択の復元、focus | 各 View が「最後に focus した要素」を覚え、子の `WhenEnded` で戻す。回避の code として数える（N-4） | Framework が退場の時に戻す |
| 入力の排他 | ゲームと UI の間は開いた側。UI の上下は Blocker（pointer）と Game（focus） | `InputManager` の map の切替（§8.5） |
| 遷移中の要求 | 各 Scene が handler の入口で落とす（`IsAvailable` と、自分が出した子の要求が進行中かどうか） | 根の 1 か所が落とす |

**汎用の Navigation System を作る事は、このスパイクでは決めない。** NV-1 で作り、Game が書いた guard・復元・「覆われている」の管理が、何か所に、どれだけ同じ形で現れたかを数える。独立した Navigation の概念が要るかどうかは、その数から UI-SP-6 が判断する（基準は §15）。

### 8.3 MVVM と動的な要素

| 論点（依頼 5.3） | 既存 | 出発点 | 確かめる事 |
|---|---|---|---|
| 画面の ViewModel | View が作り、View が持つ | 既存のまま | — |
| Item の ViewModel | 前例が無い | **持たない形（M-1）から始める。** 画面の ViewModel が、Item のデータの list と、選択中の id を持つ。Item の要素は、選択中の id から自分の選択の状態を導く | M-1 で Item ごとの表示状態（依頼 3.3）を表せるか。表せなければ Item の ViewModel を持つ形（M-2）へ移り、増えた物を数える |
| 親子の ViewModel の関係 | 型が無い | M-2 の時だけ、画面の ViewModel が Item の ViewModel を持つ | 所有と破棄の順 |
| collection の管理 | ObservableCollections は参照だけ | まず「list を入れ替えたら全部作り直す」。次に、1 件の追加と削除を差分で行う | 作り直しで、進行中の演出と選択がどうなるか。差分にした時に Game が書く量 |
| 動的な Binding と解除 | `Track` は View に 1 つ | 要素ごとの入れ物（disposable の集まり）を View が持ち、Item を消す時に `Dispose` する | 溜まらない事（test）。書いた量（N-5） |
| ViewModel の所有者 | View | 既存のまま | 一覧を作り直す時の状態の置き場（根か、Scene か） |
| 表示状態とゲームのデータの分離 | 契約 1 条 | ダミーの表は読み取りだけ。選択と scroll は ViewModel（Stable State）。拡大・色は Runner | 契約 1 条と 4 条のままで書けるか |
| 選択の状態の保持 | 前例が無い | 選択中の id を画面の ViewModel が持つ。focus とは別の物として扱い、関係を UI-SP-3a が決める | focus と選択がずれた時の見え方 |
| 隠している間の購読 | 前例が無い | 止めない | 困る事が在るか |
| Item を作り直した時の状態の復元 | 前例が無い | 選択は id で戻す。scroll は UI-SP-4 | — |
| ゲーム固有の処理への依存の向き | Game → Framework | ViewModel はダミーの表の型だけに依存する。View と Behaviour はデータの型を知らない | review で確かめる |

記述量は、既存の文書の基準（06 `:436-441`。1 View の配線が 20 行を超える View が常態化したら見直す）と同じ物差しで数える。

### 8.4 Behaviour の責務と実行の単位

| 論点（依頼 5.4） | 実装と文書が意図している範囲 | 範囲の外、または決まっていない事 |
|---|---|---|
| 画面の遷移の Behaviour | `ViewIn` / `ViewOut` の中で Runner を回す。前例が 2 つ在る | 親と子の画面の演出を同時に進める事（FE-1。未実装で、退場 → 入場は直列） |
| UI の部品の Behaviour | Runner は任意の `VisualElement` を対象にできる。HpGauge が画面の中の部品で使う | — |
| Item の Behaviour | 型の上の制約は無い | 約 50 個の Runner の置き場と寿命（N-5）。前例が無い |
| 親子の間の関係 | 関係を持たない（Runner は互いを知らない） | 親の退場の間に子要素の演出をどうするか。決まっていない |
| 並列・直列 | `ParallelBehavior`・`SequenceBehavior`。別の Runner 同士は常に並列 | — |
| 中断・キャンセル | 割り込みは 3 種。外からの取り消しと `Dispose` は snap する。test つき | — |
| 完了の時の表示 | 収束の不変条件（静止時の表示は Stable State から決まる） | 出来事で駆動する演出（決定の Flash）の「終わりの値」は、Stable State から決まらない。元に戻る演出である事を Game が守る |
| 競合の時の表示 | 同じ Runner の中は収束する | 別の Runner、または USS の擬似 class が同じ style を書く時（§3.2 の 28、34） |
| 実行の対象の破棄 | `Dispose` すれば止まる | 要素を外しただけでは止まらない |
| 設定と実行時の状態の分離、設定の共有 | Library は分かれている。`BehaviorAsset.Build()` は同じ instance を包んで返すので、共有が前提 | 自作の Behaviour が field に実行時の値を持つと、共有で壊れる。規則が書かれていない |
| Hover / Focus | USS の擬似 class（文書の方針） | C# の Behaviour が inline の style を残した要素で、USS が効くか |

依頼 3.4 の 7 つの確認は、UI-SP-3b の問いにそのまま写す（並列、同じ要素の競合、親の終了での終了、実行中の破棄、別の要素での再利用、ゲーム固有の処理への依存、制作者による組み合わせの変更）。**`IUIBehavior` を使う事は前提にしない。** Hover と Focus は USS で作り、Slide は 3 つの作り方を比べる（N-8）。既存の契約で書けない物が出たら、書けなかった事を答えにする。

### 8.5 入力と Update

**入力の切替の候補。**

| | I-A: 今の形の延長（出発点） | I-B: `InputManager` を使う（範囲を切った試用） |
|---|---|---|
| ゲームの入力を切る | 開いた側が `FlyController.InputEnabled` を切る。開く側が `PlayerScene` なら直接書ける。`InGameSession` なら書く面が 1 つ要る（`IInGameSessionServices` には足さない。G-8） | Player / UI の map を `TrySetMap` で切り替える。ただし `FlyController` は device を直接読むので、map を切っても飛行の入力は止まらない。`InputEnabled` との併用になる |
| メニューを開く入力 | Update System に登録した小さな要素が device を読む（`AGENTS.md` の Update の契約に沿う） | Player の map に action を足して `InputManager` から読む。値は level なので、押した瞬間は Game が検出する |
| UI の中の操作 | UI Toolkit の navigation の event と `Button.clicked` | 同じ（UI の module は別の actions を使っている。§2.5） |
| 触る物 | `FlyController`、`PlayerScene` | 上に加えて、`InputManager` の生成と配線（`SampleGame.DependOnAll`）、`.inputactions`（offline の test の入力） |
| 確かめる事 | Escape の二重の処理、復帰の保証 | 何を Game が書く事になるか。重なった UI の戻り（最後の書き手が勝つ）を表せるか。誰が `SetInteractionState` を渡すか |

I-A で動く物を作ってから、I-B を試す。I-B は「既存の Input System でどこまで対応できるか」（依頼 5.5）に答えるための試用で、`FlyController` の飛行の入力を `InputManager` へ移す作業は含めない（要ると分かったら記録する）。

**ゲーム進行の停止の候補。**

| | P-0: 止めない（出発点） | P-1: `Gameplay` Layer を pause | P-2: `Time.timeScale = 0` |
|---|---|---|---|
| 止まる物（読みからの見込み） | 無い。入力を切るので player は動かない | Layer に載っている物だけ（今は VFX の時間） | 物理、scaled の待ちの loop（HUD、streaming）、既定の時計の補間 |
| 恐れ | 世界が動き続ける（streaming、VFX） | 今の SampleGame ではほぼ何も止まらない | `ViewIn` が終わらずメニューが開かない恐れ。Update の活性化の gate が閉じたままになる恐れ |

メニューを P-0 で作る。P-1 と P-2 は、**何が止まり、何が壊れるかを観測するだけ**にして、止める仕組みは作らない（汎用の Pause System は対象外）。ゲームとして時間を止めたいかどうかは価値の判断なので、owner に返す（O-5）。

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

### 8.6 非同期の処理と異常系

依頼 5.6 の 11 の場面である。「期待する最終状態」は出発点で、各スライスが run の前に確定する。

| # | 場面 | 期待する最終状態 | 既存の仕組み | Game の側に残る事 | 実証 | スライス |
|---|---|---|---|---|---|---|
| 1 | メニューを開いている途中で閉じる | メニューは無い。入力はゲームに戻る。View と Blocker が残らない | 走っている段を待ってから片付ける。`ViewIn` は待たずに切り離す。入場の途中の登録は巻き戻す（§2.2、§2.6）。`T/Scene/SceneLoadingRemovalTests.cs` | 入力の復帰を、どの終わり方でも通る所に置く（§7.1） | 要る | UI-SP-1 |
| 2 | メニューを閉じている途中で再度開く | 閉じ終わった後に新しい世代が 1 つ開くか、要求を捨てるか。どちらを期待とするかを UI-SP-1 が決める | 閉じ中の名前への `Add` は、次の世代を作る（拒否でも合流でもない） | 望まない再表示を落とす判定。入力の切替が 2 つの世代で食い違わない事 | 要る | UI-SP-1 |
| 3 | 遷移中に戻る | 進む先は終わり、元の画面が操作できる | 1 と同じ。親が閉じ中なら、子の要求は `Rejected(ParentLeaving)` | まだ Ready でない子は入力を受けない。誰が「戻る」を受けるか | 要る | UI-SP-2 |
| 4 | 決定の操作の連打 | 画面は 1 つだけ開く。演出が破綻しない | 同名の要求は合流する（`AddChild` での合流は読みで、未確認）。`Remove` の繰り返しは最初の結果を返す | 違う宛先への連打は両方が開く。Game が落とす | 要る | UI-SP-2、UI-SP-4 |
| 5 | 複数の遷移の要求が同時に起きる | 決めた 1 つだけが通る（最初か最後かは UI-SP-2 が決める） | 素の `Add` / `Remove` に調停は無い | 調停は全部 Game | 要る | UI-SP-2 |
| 6 | Item の Behaviour の実行中に Item を削除する | 例外が出ない。実行は取り消され、Runner と購読が残らない | `Runner.Dispose` は取り消して snap する。要素の着脱は見ない | Item を消す時に Runner を `Dispose` する規律 | 要る | UI-SP-3b |
| 7 | Item の Behaviour の実行中に親メニューを閉じる | 退場の演出は最後まで見える。終わった後に実行が残らない | `ViewOut` を待ってから Root を外す。View の破棄で `Track` した物を `Dispose` する | 要素ごとの Runner が View の寿命に結ばれている事 | 要る | UI-SP-3b |
| 8 | ItemDetail の表示中にメニュー全体を閉じる | 詳細 → 一覧 → 根の順に退場して、全部が終わる。入力はゲームに戻る | 部分木の閉鎖（子が先）。`ViewOut` は取り消せないので、退場の時間は階層の数だけ足される | 退場の時間が長すぎないか（見た目） | 要る（見た目は人間） | UI-SP-4 |
| 9 | メニューの表示中に InGame 自体が終わる | メニューごと終わる。入力・cursor・時間の設定が次の画面に持ち越されない | 祖先の `Remove` が部分木を閉じる。cursor は `PlayerScene` がアンロードで戻す | 開いた側も閉じている最中に、入力を戻す処理が走っても壊れない事 | 要る | UI-SP-5 |
| 10 | UI の生成や asset の取得に失敗する | メニューは無い。入力はゲームに戻る。もう一度開ける | 個体の `Failed`、登録の巻き戻し、名前の解放、再 `Add`（§2.6）。`T/Scene/SceneDirectorFailedLoadCleanupTests.cs` | 開いた側の復帰。list の途中で失敗した時の View の状態 | 要る | UI-SP-5 |
| 11 | 取り消した後に、古い非同期の処理が完了する | 終わった画面の ViewModel と要素に触れない。asset が残らない | asset は `LoadSceneScopedAssetAsync` が守る。Scene の寿命の token は無い | View と ViewModel の側の token を Game が持つ | 要る | UI-SP-5 |

全部の場面に効く汎用の仕組みは作らない。場面ごとに、既存の仕組みで足りた所と、Game が書いた所を分けて記録する。

### 8.7 UI の制作の作業の評価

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

記録する観点（作業ごとに 1 行）: 触った file の数、足した class の数、手で行った DI と登録、boilerplate の行数、Inspector での作業、Scene と Prefab の編集の単位、並行作業（同じ file を 2 人が触る事になるか）、ゲームの処理への依存、Editor での反復（変更から確認までの手順の数）、test のしやすさ（Unity を起動しない test で確かめられた割合）。比べる基準は、ConfirmDialog の約 10 か所（§2.10）である。

「使いやすいか」は数だけでは決まらない。owner が自分の手で行う作業を §12 に置いた。

### 8.8 SampleGame と Framework の境界

- **まず SampleGame の側で作る。** Framework の code は、スパイクの途中で `develop` に入れない（O-2、O-4）。
- Framework の不足を避けるために書いた code には、決まった印（例: comment の `UI-SP 回避 N-5`）を付け、**Framework 変更台帳**に 1 行を足す。回避を黙って積まない。
- Framework を変えないと先へ進めない時は、止めて、理由と最小の範囲を台帳に書く。そのうえでスパイクの branch の上だけで試作してよい。試作は「この形なら足りる」の証拠であって、採用の提案ではない。
- 台帳の欄: 番号（N-x）、足りなかった事、再現の条件、回避の code（場所、行数、同じ形が現れた数）、試作した Framework の変更（在れば、file と行数）、分類 1〜6、変更の向き。
- 既存の不具合（分類 3）と確かめられた物は、見つけた時点で owner に知らせる。直すかどうかと、どの `slice` で直すかは owner が決める。
- 将来に要りそう、という理由だけの抽象化と共通化はしない。同じ形が 2 回現れても、3 回目が無ければ共通化しない。

## 9. 開発スライス

### 9.1 進め方と、既存の工程との対応

各 UI-SP は `research` のスパイクとして進める。工程は、`.agents/skills/osm-workflow/references/flow.md` がスパイクに決めている 4 段（計画: 問いと、失敗を答えに写す判定の規則を run の前に固定 → 実行 → 記録が生の証拠と合うかの確認 1 回 → owner）だけにする。

- **code の置き場。** スパイクの code は 1 本の統合 branch に積む。PR は draft で、マージしない（前例は [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) の SS-0）。`develop` に入れる物が在れば、UI-SP-6 の後に通常の `slice` として切り直す（O-2）。
- **記録の置き場。** 記録は統合 branch の上の 1 つの文書（候補は `docs/handoff/UI_SYSTEM_SPIKE_RECORD.md`、type `research`）に、スライスごとの節として足す。スライスごとに HANDOFF を切らない。小さな 7 スライスに 7 つの文書は、スパイクには過剰である。
- **節の形。** 問い（run の前に固定）、対象と状態、判定の規則、停止条件、実行の条件（test の filter、Editor での手順）、観測の結果、判定と残った事。前半の 5 つを commit してから実装を始める（commit の順が、run の前に固定した事の証拠になる）。
- **判定の語。** 問いごとに `成立` / `不成立` / `判定不能`。スライスの終了には `CONDITIONAL ACCEPT`（条件つきの終了）を認める（工程の規則が、基準を書いたスパイクにだけ許す終わり方）。基準は、判定不能の問いの全部について、理由と、答えを得るのに要る物が記録に書いてある事である。

| 既存の工程 | このスパイクでの扱い |
|---|---|
| Phase A（A0〜A3） | スライスの節の前半を書いて commit する。独立の計画レビュー（A2）と凍結（A3）は置かない。問いが本書の仮説から外れる時だけ、owner に返す |
| Phase B と動作確認 | 統合 branch の上で実装し、節に書いた範囲の限定の test run（T0、T1）と、Editor での動作確認を行う |
| 人間の確認 | §12 の HC-1〜HC-4 |
| 発見 C、独立レビュー、判定 C | 置かない。代わりに、実装した担当とは別の担当が「記録が生の証拠と合うか」を 1 回確かめる |
| Phase C' | 置かない。確認で見つかった食い違いは、記録を直す。code を作り直すのは、答えが変わる時だけ |
| Phase D | owner が記録を受け取る。マージは無い |
| 全回帰ゲート | 流さない（§11.4） |

### 9.2 初期案からの組み替え

| 初期案 | この計画 | 理由 |
|---|---|---|
| UI-SP-0 現状調査・実証設計 | 本書で大半を終えた | 残りは owner の採用と、実行しないと分からない確認。後者は UI-SP-1 の最初の問いに入れた（別のスライスにしない） |
| UI-SP-1 InGameMenu の開閉 | そのまま。最初の問いに「空の Scene を足して開けるか」を置く | 以降の全部のスライスの前提で、今いちばん分かっていない |
| UI-SP-2 階層的なメニュー遷移 | そのまま。子メニューの Slide の作り方の比較をここに置く | Slide は子メニューの入場・退場の演出である |
| UI-SP-3 動的な UI 要素 | **UI-SP-3a（動的な要素と MVVM）と UI-SP-3b（要素ごとの Behaviour）に分ける** | 前例が 0 件の事が 2 つ重なる。3a が決める「要素ごとの入れ物」が、3b の Runner の置き場になる |
| UI-SP-4 詳細画面と状態復元 | そのまま | — |
| UI-SP-5 競合・終了・異常系 | **範囲を絞る** | 11 の場面のうち 8 つは、その場面を初めて作れるスライスで確かめる（§8.6）。UI-SP-5 は、木の全体が要る 3 つと、繰り返しの残留だけを持つ |
| UI-SP-6 横断評価・今後の方針 | そのまま | — |

足したスライスと、消したスライスは無い。

### 9.3 一覧

| # | スライス | 答える仮説 | 先行 | 相対の規模 |
|---|---|---|---|---|
| UI-SP-0 | 現状の調査と実証の設計（本書） | — | — | 済み |
| UI-SP-1 | InGameMenu の開閉 | H-1、H-3、H-4、H-5、H-10（場面 1、2） | owner の採用と着手の指示 | 中（基準） |
| UI-SP-2 | 階層のあるメニューの遷移 | H-1、H-2、H-5、H-10（場面 3、4、5）、H-11 | UI-SP-1 | 中〜大 |
| UI-SP-3a | 動的な要素と MVVM | H-6、H-11 | UI-SP-2 | 中 |
| UI-SP-3b | 要素ごとの Behaviour | H-7、H-8、H-10（場面 6、7）、H-11 | UI-SP-3a | 中 |
| UI-SP-4 | 詳細の画面と状態の復元 | H-2、H-9、H-10（場面 4、8） | UI-SP-2、UI-SP-3a | 小〜中 |
| UI-SP-5 | 横断の異常系と残留 | H-3、H-10（場面 9、10、11） | UI-SP-2、UI-SP-3b、UI-SP-4 | 中 |
| UI-SP-6 | 横断の評価と今後の方針 | 依頼 §11 の 11 の問い | 全部 | 小 |

規模は UI-SP-1 を基準にした相対の見込みである。根拠は、ConfirmDialog の 232 行と約 10 か所（§2.10）しか無い。

### 9.4 UI-SP-0 現状の調査と実証の設計

- **目的:** 既存の実装の棚卸し、仮説、範囲、構成の候補、評価の方法を決める。
- **成果物:** 本書。
- **残り:** owner の採用（§18）。
- **完了条件:** O-1〜O-5 が決まる。
- **人間による確認:** HC-0（本書を読む）。
- **次スライスへの引き継ぎ:** §16。
- 済みのスライスなので、ほかの欄（実装範囲、test、リスクなど）は該当なし。調査の対象外と残った未確認は §19 に在る。

### 9.5 UI-SP-1 InGameMenu の開閉

- **目的:** InGame を残したままメニューの根を開閉する道を通し、Scene を足す手数、入力の切替、時間の扱いを実測する。
- **検証仮説:** H-1（手数の部分）、H-3、H-4、H-5（HUD）、H-10（場面 1、2）。
- **問い（上から順。前の問いが不成立なら、次へ進む前に owner に返す）:**
  1. 空の `InGameMenu` の Scene を、`InGameSession` の `OnDemand` の子として足し、通常の Play の経路で開いて閉じられるか。触った場所と手順を全部数える。
  2. 根の View（見出しと「閉じる」だけ）を、Fade + Scale で開閉できるか。
  3. ゲームの入力の停止と復帰（I-A）は、正常に閉じた時に戻るか。Escape の二重の処理は起きるか。
  4. 開閉の連打、開いている途中で閉じる、閉じている途中で開く、のそれぞれで、最終状態は期待どおりか。
  5. `InputManager` を使う形（I-B）では、何を書く事になり、何が表せないか。
  6. 止め方の 2 案（P-1、P-2）で、何が止まり、何が壊れるか。
- **実装範囲:** 根の Scene・View・ViewModel・UXML。SceneGraph の node と生成。factory の 1 行。開く入力を読む小さな Update の要素。ゲームの入力を切る書き口。確認用の操作（開く、閉じる）。
- **対象外:** 子メニュー、list、止める仕組み、飛行の入力を `InputManager` へ移す作業、gamepad の対応の完成。
- **先行依存:** owner の採用と着手の指示（O-1、O-3）。Unity Editor に届く環境。
- **変更対象候補:** 新規の `SG/InGame/InGameSession/InGameMenu/`。`unity/Assets/SceneGraphData/` と、生成物の `unity/Assets/OneStarMakerCommon/SceneMap/`。Addressables の group。`SG/DependOnAll/GameSceneFactory.cs`。開く側として `SG/InGame/InGameSession/InGameSessionScene.cs` か `PlayerScene/PlayerScene.cs`、`PlayerScene/FlyController.cs`。test は `SG/Tests/`。I-B の時だけ `SG/DependOnAll/AppInitializer.cs` と `unity/Assets/InputSystem_Actions.inputactions`。
- **Framework 変更の必要性:** 無い見込み。`Time.timeScale = 0` で `ViewIn` が終わらない事を再現したら、N-7 として台帳に書く。Library の補間に時計の指定を足す試作を行うかは、owner に返す。
- **完了条件:** 問い 1〜6 のそれぞれに判定と証拠が在る。「メニューを 1 つ足す」の手数の表（1 回目）が埋まっている。場面 1 と 2 の最終状態が記録されている。
- **自動テスト:** Scene の木の test（実物の `UICommon` の上で、根を開いて閉じる、途中で閉じる、閉じている途中で開く、連打）。開いた側の単体（入力を切る・戻すの対が、どの終わりの理由でも閉じる）。根の ViewModel の単体。Scene を足した事で動く既存の test（期待表や hash を持つ物。§2.10 の表の 10）の限定 run。
- **Unity Editor 上での確認事項:** Play で InGame に入り、keyboard と mouse でメニューを開閉する。`osm.scenes` で木を見る。HUD の更新が続くか。cursor の状態。P-1 と P-2 の観測。
- **人間による確認が必要な事項:** HC-1（§12）。
- **想定リスク:** 通常の Play の経路で新しい Scene を開くまでに、content の build や登録の手順が要る。既存の期待表の test が動く。`ViewIn` が止まる。PR #387 と同じ file に触る（§17）。
- **相対的な作業規模:** 中（基準）。
- **次スライスへの引き継ぎ:** Scene を足す手順（2 つ目からそのまま使う）。開いた側の形（入力の対）。画面を起動して確かめる道。I-A と I-B のどちらで先へ進むか。止め方の扱い。
- **計画を変える条件:** 問い 1 が不成立か、手順が重い（開くたびに content の build が要る、など）時は、以降のスライスで Scene の数を減らして S-B に寄せるかを owner に返す。規模が見込みを大きく超えると分かった時は、問い 5 と 6 を UI-SP-1b に分ける。

### 9.6 UI-SP-2 階層のあるメニューの遷移

- **目的:** 根から子メニューへ進む、戻る、切り替える、全体を閉じる、を作り、Navigation の責務を Scene の親子でどこまで表せるかを見る。
- **検証仮説:** H-1、H-2、H-5（親メニュー）、H-10（場面 3、4、5）、H-11（メニューの追加、遷移先の変更）。
- **問い:**
  1. 子メニュー 3 つ（Scene の形 2 つ、panel の形 1 つ）へ進み、戻れるか。
  2. 子が開いている間、親は見えるか、pointer で押せるか（§2.2 の推論の確認）。tab 型は作れるか。
  3. keyboard の focus は、親メニューや HUD へ移るか。
  4. 戻った時に、根の選択を元の項目へ戻せるか。Game は何を書いたか。
  5. 同じ階層の切り替えを、どの順で書く事になるか。
  6. 子から、メニュー全体を閉じられるか。
  7. 遷移中に戻る、決定の連打、同時の要求で、最終状態は期待どおりか。guard を何か所に書いたか。
  8. 子メニューの Slide を、3 つの作り方（USS の transition、既存の Fade で代える、Library への追加の試作）で作った時の手数と見た目。
  9. `Switch` と `GoBack` をメニューの中で使うと何が起きるか（履歴の共有）。読みと小さな test だけで答える。
- **実装範囲:** ItemMenu（枠だけ。list は UI-SP-3a）、EquipmentMenu（Scene）、StatusMenu（panel）、根の項目の list、「戻る」の入力、遷移中の要求を落とす判定、選択の復元。
- **対象外:** list、詳細、汎用の Navigation、履歴の仕組み。
- **先行依存:** UI-SP-1。
- **変更対象候補:** `InGameMenu/` の下の子の folder。SceneGraph と生成物。factory。根の Scene・View・ViewModel。
- **Framework 変更の必要性:** 無い見込み。出うる不足は N-2、N-3、N-4、N-8、N-11。どれも回避を先に作り、台帳に書く。Slide の試作だけは、Framework の Library に file を 1 つ足す形になる（統合 branch の上だけ。O-4）。
- **完了条件:** 問い 1〜9 に判定と証拠が在る。手数の表（メニューの追加 3 回、遷移先の変更 1 回）。「覆われている」と「遷移中」を Game が持った場所の数。
- **自動テスト:** Navigation の状態の遷移（進む → 戻る → 切り替える → 全体を閉じる）を Scene の木の test で。親子の終了の順。多重の Open / Close。遷移中の要求を落とす判定の単体。根の ViewModel（選択の保持）。
- **Unity Editor 上での確認事項:** keyboard と mouse で全部の道を通る。focus の見え方。Slide の 3 案の見え方。
- **人間による確認が必要な事項:** HC-2。
- **想定リスク:** tab 型が作れない。focus が背面へ移る。画面を開くたびのロードの待ちが体感に出る。
- **相対的な作業規模:** 中〜大（メニュー 3 つと、Slide の比較を含む）。
- **次スライスへの引き継ぎ:** 子メニューを足す手順。Navigation の責務の置き場。focus の扱い。Scene の形と panel の形の比較の表。
- **計画を変える条件:** H-2 が不成立（同じ形の code が 2 つ以上の画面に現れた）時は、UI-SP-4 の前に、SampleGame の中で根へ寄せる整理を 1 回だけ試す。Framework に Navigation を作る事はしない。H-1 が不成立（Scene の形が重すぎるか、作れない）時は、ItemDetail を panel の形で作るように UI-SP-4 を変える。tab 型が要ると owner が判断した時は、子メニューを panel の形へ移すかを owner に返す。

### 9.7 UI-SP-3a 動的な要素と MVVM

- **目的:** ItemMenu に ScrollView と約 50 件の Item を作り、生成、配線、選択、増減、作り直しを、既存の MVVM の考え方で書けるかを見る。
- **検証仮説:** H-6、H-11（Item の表示の形式の追加、見た目の変更、ダミーデータでの確認）。
- **問い:**
  1. データから Item の要素を作れるか（template の複製）。契約 2 条（要素の取得と配線は `OnRootCreated` に閉じる）を、後から作る要素にどう当てたか。
  2. 選択を作れるか。focus と選択の関係をどう決めたか。選んだ要素へ scroll するか。
  3. Item ごとの購読の入れ物を、どう作ったか。1 件の追加と削除を繰り返した後、購読の数は元に戻るか。
  4. list を全部作り直した後、選択は id で戻るか。
  5. 入場の演出の前に、list の中身を入れられるか。
  6. 2 つ目の表示の形式（template）を足す手数。
  7. 1 つの View の要素の数は幾つになったか（「要素数 < 50」の目安との関係）。
  8. Item の ViewModel を持たない形（M-1）で足りたか。
- **実装範囲:** ItemMenu の View と ViewModel。item の template（UXML、USS）。ダミーの表。確認用の増減の操作。
- **対象外:** Behaviour（UI-SP-3b）、仮想化、pool、`ListView`、並べ替えと絞り込み、実データ。
- **先行依存:** UI-SP-2（ItemMenu の枠）。
- **変更対象候補:** `InGameMenu/ItemMenu/`。
- **Framework 変更の必要性:** 無い見込み。出うる不足は N-5、N-6。
- **完了条件:** 問い 1〜8 に判定と証拠が在る。配線の行数。Item の増減の後の購読の数の test。
- **自動テスト:** ViewModel の単体（list、選択、増減）。View だけを立てる test で、要素の数と、購読の解除。作り直しの後の選択。
- **Unity Editor 上での確認事項:** 約 50 件の scroll（keyboard、wheel、drag）。選択の移動。増減。
- **人間による確認が必要な事項:** HC-3 の中の「Item の見た目を変える」。UI-SP-4 の後にまとめて行う。
- **想定リスク:** focus と選択がずれる。ScrollView が、focus した要素へ自動で scroll しない。template の参照の持ち方（Inspector の作業が増える）。
- **相対的な作業規模:** 中。
- **次スライスへの引き継ぎ:** 要素ごとの入れ物の形（UI-SP-3b の Runner の置き場になる）。選択の状態の持ち方（UI-SP-4 の復元の前提になる）。
- **計画を変える条件:** H-6 が不成立（漏れを Game の規律で防げない）時は、UI-SP-3b の前に、N-5 の試作を台帳の手順で行うかを owner に返す。

### 9.8 UI-SP-3b 要素ごとの Behaviour

- **目的:** §4.3 の 5 つの Behaviour を載せ、粒度の違う Behaviour の独立、競合、終了、再利用、制作者による変更を見る。
- **検証仮説:** H-7、H-8、H-10（場面 6、7）、H-11（Behaviour の変更と追加）。
- **問い（1〜7 は依頼 3.4 の確認の 7 つ）:**
  1. 複数の Behaviour が並列に動くか（画面、別々の Item、同じ Item の別の列）。
  2. 同じ要素への競合は、どう収束するか（同じ Runner、別の Runner、USS と C#）。
  3. 親の画面の終了で、要素の Behaviour は終わるか。退場の演出の間は、どう見えるか。
  4. 実行中に対象の Item を破棄すると、何が起きるか。
  5. 同じ Behaviour を、別の UI 要素（Item、ボタン、panel）で再利用できるか。1 つの設定を約 50 の Item で共有して干渉しないか。
  6. Behaviour は、ゲーム固有の処理（Item のデータの型）を知らずに書けたか。
  7. 制作者は、組み合わせを code に触れずに変えられるか。`BehaviorAsset` を既定の Inspector で作り、編集できるか。USS で Hover を調整できるか。
- **実装範囲:** Item の Select / Deselect、決定の演出、Hover / Focus（USS）。要る時だけ、自作の Behaviour を 1 つ。
- **対象外:** 大きな演出、毎 frame 変わる値への追従、音や particle の Behaviour。
- **先行依存:** UI-SP-3a。
- **変更対象候補:** `InGameMenu/ItemMenu/` の View、template、USS。`BehaviorAsset` の実体（作れた場合）。
- **Framework 変更の必要性:** 無い見込み。出うる不足は N-5（Runner の置き場）、N-14（Inspector）と、別の Runner 同士の競合（分類 E の候補）。
- **完了条件:** 問い 1〜7 に判定と証拠が在る。場面 6 と 7 の最終状態。制作者の作業 2 つ（値を変える、種類を差し替える）の手順。
- **自動テスト:** 手で完了させる代役（`ManualBehavior`）を使う。2 つの Item の Runner が独立である事。同じ要素の 2 つの Runner の競合の後の表示。実行中に Item を消すと、取り消しが届き、遷移中の印が下りる事。実行中に View を破棄すると、全部の Runner が止まる事。同じ設定を 50 の Runner で共有した時の独立。
- **Unity Editor 上での確認事項:** 選択を速く動かす。決定を連打する。hover しながら選択する。演出の途中でメニューを閉じる。
- **人間による確認が必要な事項:** HC-3。
- **想定リスク:** USS と inline の style の競合。`BehaviorAsset` を既定の Inspector で編集できない。約 50 の Runner の負荷（測るだけで、合否にしない）。
- **相対的な作業規模:** 中。
- **次スライスへの引き継ぎ:** Behaviour の置き場の規約の案。競合の扱いの案。
- **計画を変える条件:** `BehaviorAsset` を既定の Inspector で編集できない時は、制作者の道を USS と、code の中の名前つきの設定に絞って評価する。専用の Inspector は作らない（N-14 に記録する）。

### 9.9 UI-SP-4 詳細の画面と状態の復元

- **目的:** Item の決定で ItemDetail を開き、戻った時の選択と scroll の位置の復元と、詳細からの全体の終了を見る。
- **検証仮説:** H-2、H-9、H-10（場面 4、8）。
- **問い:**
  1. 選んだ Item の情報を、`SceneContext` で渡して表示できるか。
  2. 詳細を閉じて一覧へ戻った時、選択（focus）と scroll の位置は元のままか（一覧を生かした形）。Game は何を書いたか。
  3. 一覧を作り直す形（別のメニューへ切り替えて、戻る）で、選択と scroll の位置を戻せるか。
  4. 詳細から、メニュー全体を閉じられるか。3 階層の退場の順と時間。
  5. 決定の連打で、詳細は 1 つだけ開くか。
  6. 詳細の ViewModel は、詳細の終了の後に残らないか。
- **実装範囲:** ItemDetail の Scene・View・ViewModel。要る時だけ、根が持つ小さな状態の保存。
- **対象外:** アイテムの使用、結果を返す汎用の口。
- **先行依存:** UI-SP-2、UI-SP-3a。UI-SP-3b とは互いに独立だが、同じ View に触るので、担当が 1 人なら UI-SP-3b の後にする。
- **変更対象候補:** `InGameMenu/ItemMenu/ItemDetail/`。SceneGraph と生成物。factory。
- **Framework 変更の必要性:** 無い見込み。出うる不足は N-4（focus の復帰）、N-10。§2.12 の 2（`SceneContext` の文書）は、再現したら分類 2 か 3 として記録する。
- **完了条件:** 問い 1〜6 に判定と証拠が在る。場面 8 の最終状態。
- **自動テスト:** 詳細の ViewModel の単体。Scene の木で、詳細 → 戻る → 一覧が操作できる事。詳細から根を閉じた時の終了の順。作り直しの後の選択の id。
- **Unity Editor 上での確認事項:** scroll の位置（目で見る）。focus の戻り。退場の時間。
- **人間による確認が必要な事項:** HC-3。
- **想定リスク:** scroll の位置の復元が、layout の完了を待つ仕掛けを要る。3 階層の退場が長い。
- **相対的な作業規模:** 小〜中。
- **次スライスへの引き継ぎ:** 復元の置き場の案。`SceneContext` の使い方。
- **計画を変える条件:** 問い 2 が追加の code 無しで成立し、owner が「再び開いた時に状態を戻す必要は無い」と判断した時は、問い 3 を読みと小さな test に縮める。UI-SP-2 が ItemDetail を panel の形に変えた時は、問い 1 と 4 をその形で読み替える。

### 9.10 UI-SP-5 横断の異常系と残留

- **目的:** 木の全体が要る場面と、繰り返しの残留を確かめ、11 の場面の表（§8.6）を完成させる。
- **検証仮説:** H-3、H-10。
- **問い:**
  1. 場面 9。ItemDetail まで開いた状態で InGame が終わった時、全部が終わり、入力・cursor・時間の設定が持ち越されないか。
  2. 場面 10。生成の失敗を 3 か所（Scene の hook、View の Root の生成、Item の生成の途中）に入れた時、メニューは無くなり、入力は戻り、もう一度開けるか。
  3. 場面 11。取り消した後に完了する非同期の処理（手で完了させる）が、終わった画面に触れないか。
  4. 開閉を繰り返した後に、残る物は無いか（`UICommon` の登録、Blocker、購読、Runner、Update の要素、生きている個体）。
  5. 場面 1〜8 の記録に、欠けは無いか。
- **実装範囲:** test と、失敗を入れるための確認用の継ぎ目（スパイクの code の中だけ）。新しい画面は足さない。
- **対象外:** 全部の異常系に効く汎用の仕組み。Scene System の規則の再検証（既存の test が持つ）。
- **先行依存:** UI-SP-2、UI-SP-3b、UI-SP-4。
- **変更対象候補:** `SG/Tests/`。スパイクの code の継ぎ目。
- **Framework 変更の必要性:** 無い見込み。出うる不足は N-9。
- **完了条件:** 11 の場面の全部に、最終状態と証拠が在る。残留が 0 か、残った物の一覧が在る。
- **自動テスト:** このスライスの中身は、ほぼ自動の test である。
- **Unity Editor 上での確認事項:** 場面 9 を Play で 1 回。InGame を player の操作で抜ける導線が製品に無いので、確認用の操作で終わらせる。
- **人間による確認が必要な事項:** 無し。結果は HC-4 で見る。
- **想定リスク:** 残留を数える読み口が足りない（数えられない物は「数えられなかった」と書く）。
- **相対的な作業規模:** 中。
- **次スライスへの引き継ぎ:** 完成した 11 の場面の表。台帳。
- **計画を変える条件:** 残留が見つかり、原因が Framework の側に在ると確かめられた時は、分類 3 として owner に知らせる。直すのは別の `slice` にする。

### 9.11 UI-SP-6 横断の評価と今後の方針

- **目的:** 証拠を集めて、依頼 §11 の 11 の問いに答える。Framework の不足を確定の分類にし、順を付ける。スパイクの code の扱いを決める材料を出す。
- **検証仮説:** 無し（集約）。
- **実装範囲:** 記録だけ。code は書かない。
- **対象外:** Framework の変更の設計。
- **先行依存:** 全部のスライス（早い終了の時は、そこまでの分）。
- **変更対象候補:** 記録の文書。本書の §3 と §18 の更新。
- **Framework 変更の必要性:** 無い。
- **完了条件:** 最終の記録が在る。中身は、11 の問いの答え、A〜F の確定、台帳の確定（分類 1〜6）、作業の評価の表、今後の `slice` と program の候補と順、code の扱いの 3 つの案（§15.4）。
- **自動テスト:** 無し。
- **Unity Editor 上での確認事項:** 無し。
- **人間による確認が必要な事項:** HC-4。
- **想定リスク:** 証拠の無い所を、推測で埋める。記録の確認（§9.1）が、これを見る。
- **相対的な作業規模:** 小。
- **次スライスへの引き継ぎ:** owner の判断（§15）。
- **計画を変える条件:** 無し。

## 10. スライス間の依存関係

```mermaid
flowchart LR
    SP0["UI-SP-0 本書"] --> SP1["UI-SP-1 開閉"]
    SP1 --> SP2["UI-SP-2 階層"]
    SP2 --> SP3a["UI-SP-3a 動的な要素"]
    SP3a --> SP3b["UI-SP-3b 要素の Behaviour"]
    SP2 --> SP4["UI-SP-4 詳細と復元"]
    SP3a --> SP4
    SP3b --> SP5["UI-SP-5 横断の異常系"]
    SP4 --> SP5
    SP5 --> SP6["UI-SP-6 評価"]
```

| 後 | 先 | 受け取る物 |
|---|---|---|
| UI-SP-1 | UI-SP-0 | 仮説、構成の候補、owner の決定 |
| UI-SP-2 | UI-SP-1 | Scene を足す手順、開いた側の形、起動して確かめる道 |
| UI-SP-3a | UI-SP-2 | ItemMenu の枠、Navigation の責務の置き場 |
| UI-SP-3b | UI-SP-3a | 要素ごとの入れ物 |
| UI-SP-4 | UI-SP-2、UI-SP-3a | 進む・戻るの形、選択の状態 |
| UI-SP-5 | UI-SP-2、UI-SP-3b、UI-SP-4 | 木の全体 |
| UI-SP-6 | 全部 | 記録と台帳 |

- 直列が基本である。統合 branch が 1 本で、Scene の定義の asset（graph、map、Addressables の group）は並行の編集に向かない。
- UI-SP-3b と UI-SP-4 は互いに依存しない。担当が 2 人なら並行にできるが、同じ View に触る。
- 止めて owner に返す所は、UI-SP-1 の後（HC-1）と UI-SP-2 の後（HC-2）の 2 つである。ここで構成の向きが変わりうる。

## 11. 検証計画

### 11.1 自動テスト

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

### 11.2 test の置き場と規則

- 置き場は `SG/Tests/`（asmdef `SampleGame.Tests`。InGame を参照している）。`SampleGame.Tests.Editor` は InGame を参照していないので使わない（参照を足すのは asmdef の変更で、G-9 に当たる）。
- Framework の test（`T/`）は足さない。Framework を変えないからである。
- `Task.Delay` と `Thread.Sleep` を使わない。演出の時間は代役で、待ちは signal で進める（`AGENTS.md`）。
- スパイクの code にも、Unity の側の C# の規則を当てる（`#nullable enable`、`record` を使わない、偽 null の判定、Update は `UpdateSystemRuntime` に登録する）。

### 11.3 限定の run

- 各スライスの節が、run の前に、test の filter（起点の class）と対象を書く。書いた範囲の限定の run は、実行の担当が流す。書いていない Unity の run は流さない。
- Scene を足した事で動く既存の test は、検索で見つけて filter に足す（`flow.md` の T1 の範囲の決め方）。
- T0（`contract-audit`、`docs-audit`）は、統合 branch に push する時に流す。

### 11.4 全回帰ゲート

**流さない。** スパイクの code は `develop` に入らず、製品の契約を変えない。統合 branch の上で全 EditMode を流しても、その結果を使う判断（マージ）が無い。既定（流さない）のままにする理由は、これで足りる。実証の後に切る `slice` は、自分の計画で決める。

### 11.5 取らない証拠

- Player（build した実行物）と実機の scenario（T3）は取らない。確かめるのは Editor の Play だけである。Player で確かめていない事は、未確認として残す。
- 性能（約 50 の Runner、画面を開く待ち）は、測って記録するだけで、合否にしない。

### 11.6 自動の test で確かめられない事

実時間の補間の見え方、device からの navigation、focus の見た目、scroll の感触、制作の負担は、自動の test では答えが出ない。§12 の人間の確認に回す。

### 11.7 証拠の置き場

生の証拠（test の結果、log、画面の録画か連続の画像）の置き場は、`.agents/skills/osm-workflow/references/review-evidence.md` の規則に従う。各スライスの節が path を書く。「記録が生の証拠と合うかの確認」は、この path の物と、記録の文を突き合わせる。

## 12. 人間による確認ポイント

owner が Unity Editor を操作する回は 3 つである。回数を増やさないように、UI-SP-3a・UI-SP-3b・UI-SP-4 の確認を 1 回にまとめた。

| # | いつ | 次へ進むのを止めるか | Editor での操作 | 判断する事 |
|---|---|---|---|---|
| HC-0 | 今 | — | 無し（本書を読む） | O-1〜O-5 |
| HC-1 | UI-SP-1 の後 | 止める | Play で InGame に入り、メニューを開閉する。連打する。メニューを出したまま世界を見る | Scene を足す手数は許せるか。開閉の感触。メニューの間、時間を止めたいか（O-5 の確定） |
| HC-2 | UI-SP-2 の後 | 止める | 全部の道を keyboard と mouse で通る。戻った時の選択を見る。子の入場・退場（Slide の 3 案）を見比べる | 構成の向き（Scene の形と panel の形）。drill-down で足りるか、tab 型が要るか。Navigation の code の量をどう見るか |
| HC-3 | UI-SP-4 の後 | 止めない（UI-SP-5 と並行でよい）。UI-SP-6 の前には済ませる | (a) 約 50 件を scroll し、選び、決定し、戻る。(b) 連打する。(c) **自分の手で**、Item の見た目を変える、Behaviour の値を変える、Behaviour の種類を差し替える | 操作感。画面の遷移の自然さ。演出の連続性。focus の違和感。scroll の位置の復元。連打の時の見た目。制作の負担。Inspector での調整のしやすさ |
| HC-4 | UI-SP-6 の後 | — | 無し（記録を読む）。気になる所だけ Play | §15 の判断 |

- 依頼 §10 の人間の確認の候補 8 つは、HC-1〜HC-3 の「判断する事」に全部入れた。
- HC-3 の (c) は、担当が代わりに行っても意味が無い。制作者の立場で触った時の負担は、本人にしか分からないからである。担当は、手順の数を数える所までを行う。
- gamepad は、手元に在れば HC-2 と HC-3 で使う。無ければ keyboard と mouse だけで行い、gamepad は未確認として残す。

## 13. リスクとスコープ拡大防止策

### 13.1 リスク

| # | リスク | 備え |
|---|---|---|
| R-1 | UI-SP-1 以降は、Unity Editor に届く環境が要る。Editor の無い環境の担当は、Scene と asset を作れず、Play も見られない | 実行の担当を、Editor に届く環境に置く。Editor の無い環境では、C#・test・記録だけを進める |
| R-2 | 通常の Play の経路で、新しい Scene を開くまでの手順が重い（§2.10） | UI-SP-1 の最初の問いにした。重ければ、Scene の数を減らす向きを owner に返す |
| R-3 | 統合 branch が `develop` から離れる。Scene の定義の asset は merge しにくい | スライスの境目で `develop` を取り込む。生成物の衝突の直し方を、UI-SP-1 が手順として確かめる |
| R-4 | PR #387（季節の通過）と同じ file に触る | G-8。開く側を HUD に置かない。衝突は統合 branch の側が直す（§17） |
| R-5 | Scene を足すと、期待表や hash を持つ既存の test が動く | UI-SP-1 が、動く test を検索で見つけて数える（手数の一部として記録する） |
| R-6 | `Time.timeScale = 0` で入場が終わらない | メニューは「止めない」で作る。止め方は観測だけ |
| R-7 | スパイクの code が「もう在る物」として残り、確かめないまま製品になる | O-2。PR に「マージしない」と書く。扱いは UI-SP-6 が決める材料を出し、owner が決める |
| R-8 | Framework の試作が広がる | G-1、G-2 |
| R-9 | owner の確認の待ちで止まる | 止める回を 2 つ（HC-1、HC-2）に絞った。HC-3 は止めない |
| R-10 | 起草者の読み違い（〔推論〕と〔調査〕の所） | 各スライスが、自分が頼る事実を run の前に読み直す。推論が外れた時の向きを「計画を変える条件」に書いた |
| R-11 | 評価が、作った人の感想になる | 数（file、行、場所、手順）を先に記録し、感想は別の欄に書く。制作の負担は owner が自分で触る（HC-3） |

### 13.2 スコープを広げないための規則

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

## 14. 成功条件と終了条件

### 14.1 成功条件

依頼 §11 の 11 の問いのそれぞれに、証拠つきの答えが在る事である。**答えが「成立」である必要は無い。**「既存の設計では対応できない」も答えで、その時は再現の条件、既存の設計の制約、要る変更の向きを書く。

| # | 問い | 答えの材料 |
|---|---|---|
| 1 | 現行の UI System で、一般的なゲーム内メニューを制作できるか | U-1〜U-14 のうち、作れた物と作れなかった物。H-1〜H-11 の全体 |
| 2 | 現行の Scene System と UI System の責務の分担は適切か | H-1、H-2。N-2、N-3、N-11。§2.12 の 1〜3 |
| 3 | 画面の単位と部品の単位の寿命を、自然に管理できるか | H-6、H-8。§7.2 の右の枠で起きた事故と、書いた量 |
| 4 | 動的な UI 要素を安全に管理できるか | H-6。場面 6。残留の test |
| 5 | Behaviour を異なる粒度で利用できるか | H-7、H-8 |
| 6 | MVVM が実際の制作の効率に貢献しているか | §8.3 の記述量。Unity を起動しない test で確かめられた割合。M-1 と M-2 の比較 |
| 7 | 非同期の処理の競合を制御できるか | H-10（§8.6 の 11 の場面の表） |
| 8 | ゲーム固有の実装量は妥当か | 台帳の回避の code の量。§8.7 の表 |
| 9 | UI の制作者が、容易に変更・拡張できるか | H-11。HC-3 の owner の作業 |
| 10 | Framework に何が不足しているか | 台帳（分類 1〜6 の確定） |
| 11 | 今後どの順序で改善すべきか | UI-SP-6 の順の案（§15.3） |

動くメニューの出来は、成功条件ではない。

### 14.2 終了条件

- **通常の終了:** UI-SP-6 の記録を owner が受け取った。
- **早い終了:** 次のどれかで終える。(a) UI-SP-1 の最初の問いが不成立で、回避も重い。(b) HC-1 か HC-2 で、owner が「判断に足りる事が分かった」と決めた。(c) Framework の変更が前提になり、owner がそれを先に `slice` として行うと決めた。(d) 期限（2027-03-31）が来た。
- どの終わり方でも、その時点までの記録と台帳を残す。統合 branch を捨てるか残すかは owner が決める。

## 15. 実証後の判断基準

### 15.1 Framework の不足の扱い

| 分類 | こう分かった時に当てる | 次の動き |
|---|---|---|
| 1 SampleGame 固有 | 他のゲームでも同じ code が要る、とは言えない | Framework には何もしない |
| 2 規約の整理 | 既存の口で書けたが、書き方が文書に無いか、文書と実装が違った | Architecture 06 章・05 章への追記（文書の `slice`） |
| 3 不具合 | 文書か test が約束している振る舞いと違う事を、再現できた | 修正の `slice`。時期は owner が決める |
| 4 小さな追加 | 回避の code が 2 つ以上の画面に同じ形で現れ、既存の型に口を 1 つ足せば消える。試作が小さい | 単一の `slice` の候補 |
| 5 新しい機能 | 既存の型への追加では消えず、新しい概念が要る | program の候補。先に利用者と契約を書く |
| 6 再検討 | 既存の原則（1 Scene = 0 or 1 UIView、時間の権威、Scene の状態と入力）を変えないと解けない | owner の判断。Architecture の章の見直しから始める |

物差しは、既存の文書が要素取得の実装に使っている物（06 `:436-441`。数と、常態化）に合わせる。「要りそう」ではなく、「何か所に、何行、同じ形で現れたか」で決める。

### 15.2 Navigation の決め方

先に決めない代わりに、決め方を決めておく。

- **Scene の親子と規約で足りる:** Game が書いた guard、復元、「覆われている」の管理が、画面ごとに数行で済み、根の 1 か所に寄せられた。
- **小さな追加が要る:** 同じ形が 3 か所以上に残り、`UICommon` か `IScenes` に読み口を 1 つ足せば消える（例: 一番上に居るかどうか、退場の時の focus の復帰）。
- **独立した概念が要る:** Scene の親子で表せない状態を Game が持ち続け、その状態が画面をまたぐ（履歴、戻り先の選択、遷移中の要求の調停）。

どれに当たるかは、台帳の数で示す。

### 15.3 順の付け方

1. 事故になる物（漏れ、戻らない入力、終わらない入場）。
2. 全部の画面で払う手数（Scene の追加、配線）。
3. 制作者の道（Behaviour の編集、見た目の調整）。
4. 新しい概念。

進行中の program（§17）と同じ file に触る候補は、その順も一緒に書く。

### 15.4 スパイクの code の扱い

| 案 | 当てる時 | 要る事 |
|---|---|---|
| 捨てる | 答えが出て、InGameMenu を SampleGame に残す理由が無い | 記録と台帳だけを残す |
| 整理して入れる | InGameMenu を、検証の題材として SampleGame に残す価値が在ると owner が判断した | 通常の `slice` として切り直す。回避の code を残すか直すかは、その計画が決める |
| test だけ入れる | Framework の既存の約束を固定する test として、価値が在る物が在る（例: 要素ごとの Runner の終了） | Framework の test として書き直す `slice` |

どの案を勧めるかは、UI-SP-6 が証拠から出す。

## 16. 最初に着手すべき作業

1. **owner:** 本書を読み、O-1〜O-5 を決める（§18）。望むなら、採用の前に独立の計画レビューを 1 回頼む。
2. **着手の指示の後:** 統合 branch を切り、記録の文書に UI-SP-1 の節の前半（問い 1〜6、判定の規則、停止条件、実行の条件）を書いて commit する。
3. **読みだけで潰せる未確認を先に読む**（§19 の 1、2、5）。LitMotion の既定の時計（Editor の在る環境の package の source）。UI の module が使う actions の実体。新しい Scene が、content の単位と、件数を固定している test に効くか。
4. **UI-SP-1 の問い 1 を行う。** 空の `InGameMenu` を `InGameSession` の下に足し、通常の Play の経路で開いて閉じる。触った場所と手順を全部記録する。**これが通らないと、以降の全部の見込みが変わる。**

1 が済むまで、2 以降は始めない。

## 17. 進行中の program・PR との関係

開いている PR と Issue は、2026-12-30 の時点の物である〔調査〕。

| 相手 | 重なり | 順序 |
|---|---|---|
| [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md)（採用済み。次の候補の着手と順は未定） | Scene の契約を使う側である。「Scene 単位の Update の停止」と「重なった遷移の待ち合わせ」は、利用者が現れた時に、とされた物で、このスパイクが利用者の証拠を出しうる | 独立。スパイクは Scene System を変えない。証拠は UI-SP-6 から、その program の次の判断へ渡す |
| PR #387（季節の通過。`slice`、A1 の初稿、未凍結） | `InGameSessionScene.cs`、`InGameUI.cs`、`InGameHud*`、`AppInitializer.cs`（debug の command）。`IInGameSessionServices` に member を足さない方針を持つ | スパイクは `develop` に入らないので、順を問わない。衝突は統合 branch の側が直す。スパイクは G-8 を守る |
| [SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md) の S-5（`InGameSession` の下に Scene を足す） | Scene の定義の asset（graph、map、Addressables の group） | 同上 |
| [UI_ACCESSIBILITY_BUTTON_PILOT.md](UI_ACCESSIBILITY_BUTTON_PILOT.md)（保留。A3 未承認） | 再開すると `UICommon.cs`、`UIToolkitView.cs`、Title に触る。focus の扱いが近い | スパイクは Framework を変えないので、衝突しない。N-4 の証拠は、再開の時の入力になる |
| [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)、[EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md) | Play の入口と登録。新しい Scene を開くまでの手順に効く | 独立。UI-SP-1 の問い 1 が、今の入口での手順を記録する |
| [VERIFICATION_REUSE_PROGRAM.md](VERIFICATION_REUSE_PROGRAM.md)（判定 C に達する次の 3 スライスの集計） | スパイクは判定 C を持たない | 集計に入らない |
| PR #265（Update の例外の隔離。スライス外の提案） | Update の backend | 独立。UI の要素を Update に載せる時は、例外の扱いが今の実装（伝播）である事を前提にする |
| [OFFLINE_TEST_SCOPE.md](OFFLINE_TEST_SCOPE.md) | `.inputactions` と `IN/*.cs` は、offline の test の入力である | I-B の試用で `.inputactions` を変えたら、統合 branch の上で該当の offline の test を流す |
| [DEBUG_COMMAND_VISION.md](DEBUG_COMMAND_VISION.md) | Game の command の名前は `osm.` と `debugsocket.` で始めない | 確認用の command を足す時に守る |
| 開いている PR（14 件、全部 draft） | `Runtime/UISystem`、`Runtime/InputSystem`、`SampleGame/InGame`、`SampleGame/OutGame` の file を変えている物は無い（#387 と #388 は計画の文書だけ）。`docs/README.md` は #329、#310、#309 が触る | 本書の `docs/README.md` への追記は、どれかと衝突しうる。衝突は、後から入る側が直す |
| 開いている Issue（7 件） | UI、MVVM、Behaviour、Input に関する物は無い | 独立 |

## 18. owner に返す判断

価値の判断だけを返す。推奨は付けるが、決めるのは owner である。

| # | 決める事 | 推奨 | 理由 | 認めない時 |
|---|---|---|---|---|
| O-1 | この program を採用するか（スライスの列、進め方、人間の確認 3 回） | 採用 | 依頼の問いに、実装で答える最小の列にした | 指摘を受けて改稿する |
| O-2 | スパイクの code を `develop` に入れない進め方でよいか | 入れない。統合 branch と draft PR に積み、残す物は UI-SP-6 の後に通常の `slice` で入れる | 工程が軽い（独立レビュー、判定 C、全回帰を置かない）。回避の code と試作を、製品として保証せずに済む。前例は SS-0 | 各スライスが通常の `slice` になり、A2 と判定 C を通る。スパイクには重い |
| O-3 | 着手の時期と、PR #387 との順 | いつでもよい（並行でよい） | スパイクは `develop` に入らない | — |
| O-4 | 実証の途中で、Framework の変更が前提になった時の扱い | 統合 branch の上の試作に留める。`develop` への変更は実証の後に決める。不具合（分類 3）は、見つけた時に知らせる | 「不足を回避で隠さない」と「先に汎用の基盤を作らない」を両立する | 途中に Framework の `slice` を挟む。その間、スパイクは待つ |
| O-5 | メニューの間、ゲームの時間を止めるか | スパイクは「止めない（入力だけを切る）」で作り、止める 2 案は観測だけにする。止めたいかは、HC-1 で実物を見て決める | 止める仕組みは今の SampleGame に無い。作ると、対象外（Pause System）に入る | 「止める」を前提にすると、UI-SP-1 に、SampleGame の進行を Layer に載せる作業か、`Time.timeScale` の採用が入り、規模が増える |

未決事項は、上の 5 つの他に無い。

## 19. 未確認

実行していないので、次は確かめていない。番号の後ろは、確かめる所である。

1. LitMotion の既定の時計が `Time.timeScale` に従うか（§16 の 3、UI-SP-1）。
2. UI の module が使う actions の実体と、Navigate・Submit・Cancel の割り当て（§16 の 3）。
3. keyboard と gamepad の focus が、Blocker の下の View へ移るか（UI-SP-1、UI-SP-2）。
4. Unity 6000.6 の `PanelRenderer` で、device の入力から navigation の event が届き、focus が動く事。既存の test は確かめていない（UI-SP-1）。
5. 新しい Scene が、content の単位、build の件数を固定している test（`SampleGameBuildPurposesTests` の 70 件）、hash を持つ test に効くか（§16 の 3、UI-SP-1）。
6. 通常の Play の経路（Content Directory）で、新しい Scene を開くまでの手順（UI-SP-1）。
7. 開いている Scene を登録する Play で、InGame の子の Scene だけを起動できるか（UI-SP-1）。
8. `AddChild` の同名の要求の合流と、同じ個体への `Remove` の繰り返しの実装。文書の約束は在る（UI-SP-1、UI-SP-2）。
9. `BehaviorAsset` の `[SerializeReference]` の list を、既定の Inspector で編集できるか（UI-SP-3b）。
10. `ScrollView` が、focus した要素へ自動で scroll するか。layout の前に入れた scroll の位置が効くか（UI-SP-3a、UI-SP-4）。
11. USS の擬似 class と、inline の style を残す Behaviour の競合（UI-SP-3b）。
12. `UniTask.Delay` の loop（HUD、streaming）の、`Time.timeScale` の下での振る舞い（UI-SP-1）。
13. 〔調査〕の印の事実と、その行番号。各スライスが、頼る物を run の前に読み直す。
14. Player（build した実行物）での振る舞い。このスパイクは見ない。

## 20. 自己レビュー記録

2026-12-30 に、起草者が 1 回行った。独立のレビューではない。

**過剰な設計。**

- 実行しないと分からない事前の確認（Scene を足して開けるか、補間の時計）を、独立のスライスにはしなかった。UI-SP-1 の最初の問いと §16 の 3 に入れた。
- スライスごとの HANDOFF は切らず、記録を 1 つの文書の節にした（§9.1）。
- 本書は長い。依頼が求めた項目（棚卸し、11 の場面、スライスごとの 15 欄）を全部持つためで、工程を重くしているのではない。判断に要る節は §0 の「読み方」に書いた。
- `ListView` との比較と、要素の使い回しは対象外にした。依頼 3.4 が問うのは「Behaviour を別の UI 要素で再利用できるか」で、要素の使い回しではない。
- UI-SP-1 の問い 5（`InputManager` の試用）と問い 6（止め方の観測）は、スライスを重くする。依頼 5.5 が既存の Input System・Update System との整合の確認を求めているので残した。範囲を「試用」と「観測」に切り、規模が超える時に分ける条件を書いた。
- ダミーの 2 つのメニューを違う形にする案は、手数が小さく、依頼 5.1 の比較に要るので残した。

**検証漏れ。**

- 依頼 3.1〜3.5 の項目は、U-1〜U-14 と §3.2 に対応を取った。「メニュー表示中も必要な UI 更新は継続する」は §3.2 の 8 と UI-SP-1 に在る。
- 依頼 5.6 の 11 の場面は、§8.6 に全部在り、場面ごとに確かめるスライスを 1 つ決めた。
- 依頼 §6 の作業 9 つと観点 10、依頼 §10 の自動 test の候補 9 つと人間の確認の候補 8 つは、§8.7、§11.1、§12 に全部在る。
- 残る漏れ: gamepad（実機が無ければ未確認のまま）。Player。性能（測るだけ）。UI の asset を `IAssetManagement` から取る道（既存の UI が 1 回も使っていないので、このスパイクでも Scene の実体に持たせる。動的に asset を取る UI は、場面 11 の手で完了させる非同期でしか触れない）。

**重複作業。**

- 異常系を、各スライスと UI-SP-5 の両方で扱う重複を、場面ごとの担当を 1 つに決めて消した。
- Scene System の規則の再検証はしない。既存の test が持つ。スパイクは、実の木での確認だけを行う。
- 既存の機能を見落として作り直す恐れを、次で確かめた。`InputManager`（在る。試用する）、`SceneContext`（在る。使う）、`ISceneInstance.WhenEnded`（在る。使う）、`BehaviorAsset`（在る。確かめる）、`UIToolkitView.Initialize()`（在る。試す）、`SceneFlow.CanStartSwitch`（在る。guard の前例にする）、`SceneDirectorTestBase` と `ManualBehavior`（在る。test の土台にする）、`osm.scenes`（在る。確認に使う）。

**既存の開発計画との矛盾。**

- [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) が作らないと決めた物（Scene 単位の Update の停止、描画の制御、`UICommon` を port に替える事）は、作らない。証拠だけを出す。
- PR #387 とは、同じ file に触りうる。G-8 と §17 で扱った。
- 全回帰ゲートの既定（流さない）に合わせた。
- `AGENTS.md` の常時の契約（asmdef の参照、Update の登録、`record` を使わない、`#nullable enable`、test の待ち、path の予算、`SceneState` に触らない、PR の base は `develop`）に反する計画は無い。
- 文書の方針: 本書は、追跡されていない層の directory の名前を書いていない。link は、追跡されている file だけを指す。

**この自己レビューで直した事。**

- 記号の重複 3 組（仮説と人間の確認が同じ `H-`、操作と止め方が同じ `U-`、不足の候補と Navigation の案が同じ `N-`）。人間の確認を `HC-`、止め方を `P-`、Navigation の案を `NV-` に分けた。
- 確かめていない引用 1 つ（content の単位の所属を Architecture の章の規則として書いていた）。〔推論〕と、根拠の test の期待表に直した。
- path の予算の数値を本文に写していた所を、正本の file の参照に直した（数値は `tools/path-budget.json` だけが持つ）。
- ダミーデータの寿命と所有者の矛盾（「メニューより長い」のに所有者が「メニューの根」）。根が開いている間、に直した。
- 入力の書き口（I-A）と G-8（`IInGameSessionServices` に足さない）の食い違い。開く側の置き場で分けて書いた。
- 開いている PR の件数（起草の間に 1 件増えた。新しい 1 件は計画の文書だけで、重なりは無い）。
- 節の参照（§）と記号（N、H、HC、U、G、O、R、P、NV、M）が全部、在る物を指す事を機械で確かめた。図 4 つは描画して確かめた。`docs-audit` は errors 0。

**残る弱点。**

- **Unity を 1 回も動かしていない計画である。**〔推論〕が外れると、スライスの中身が変わる（特に、子の Blocker が親を遮る事、補間の時計、UI-SP-1 の最初の問い）。だから、全部の見込みが掛かる問いを UI-SP-1 の最初に置き、HC-1 と HC-2 で止める形にした。
- 規模は相対の見込みで、根拠は ConfirmDialog の 1 例だけである。
- 独立の計画レビューを受けていない。
