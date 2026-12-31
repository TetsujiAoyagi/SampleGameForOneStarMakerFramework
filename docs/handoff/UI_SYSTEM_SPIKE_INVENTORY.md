# UI System 実証スパイクの調査記録: 現行の UI・Scene・入力・Update の事実と、既存機能・不足の一覧

## 0. メタデータ

- type: `research`（調査の記録。UI-SP-0 の成果。**実装指示ではない。** Phase C / C' の欄は持たない）
- status: 完了（2026-12-30）。同じ日に、PR #390 のレビューを受けて、時間の行（§2.4、§3.2 の 6 と 7、§3.3 の N-7 と N-13、§4 の 1・3・12）を直した。事実は、下の調査の base で読んだ時点の物である。base が進んだら、頼る事実を読み直す（§4 の 13）。
- 親: [地図](UI_SYSTEM_SPIKE_PROGRAM.md)（目的、計画の分け方、題材、仮説、共通の規則）。本文の「地図 §n」「計画 n §m」は、地図と、地図 §0 の表に在る各計画の文書の節を指す。
- 調査の base: `c5bed560`（`develop` の head、2026-12-30）
- owner: root。created: 2026-12-30。expires: 2027-03-31、または計画 4 の最終の記録を owner が受け取った時点
- harvest to: §2.12 の食い違いのうち、実証で再現した物は Architecture の 06 章・05 章の修正へ。§3 の分類は、計画 4（UI-SP-6）が確定して、最終の記録へ。その後に本書を `git rm` する。公開面へは移さない。
- 範囲: code と文書を読んだ結果だけである。**Unity の実行、test、Build は 1 回も流していない**（§2.1）。
- 文書にモデル・製品の担当割当を書かない。

## 1. この記録の使い方

- 各計画は、頼る事実をここから引く。ほかの文書は、本書を「調査記録」と呼び、事実を繰り返さずに「調査記録 §2.10」のように指す。
- §2 は現行の実装と文書の事実、§3 は依頼の要求ごとの「既存で足りるか」の見込みと、Framework の不足の候補、§4 は確かめていない事である。
- §3 の分類（A〜F、1〜6）は、実行の前の見込みである。スパイクの前に Framework を変える根拠にはしない。
- 本書の「依頼」は、owner が 2026-12-30 にこの計画の策定を求めた依頼文を指す。「依頼 3.4」「依頼 §7」は、その節の番号である。依頼文は repo に無い。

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

ここから出る推論が 1 つ在る。子の Modal の View は親の Modal の View より上に入り、その Blocker は親の Root と子の Root の間に入る。だから**子が開いている間、親の View の操作部は pointer で押せない**〔推論〕。親の操作部を見せたまま子を切り替える形（tab 型）を、子を Scene に分けて作れるかは、実行で確かめる（地図 §5、UI-SP-2）。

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
| Library の補間は `LMotion.Create(...).ToUniTask(ct)` で、scheduler を指定していない（`WithScheduler` は製品の code に 0 件）。Runner の進み具合の計算は `Stopwatch`（実時間）。UI の演出は Update System の Layer に載っていない。**LitMotion の既定の時計は scaled（`Time.timeAsDouble`）で、`Time.timeScale` に従う**（package の source は repo に無いので、pin の commit の source を読んだ。計画 1 §3.5） | `UIS/Behaviors/Library/*.cs`、`UIS/Behaviors/BehaviorRunner.cs:210`、`:348-351` | 〔確認〕 |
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
| 1 | 「1 シーン = 0 or 1 UIView」は「構造的強制」（06 `:23`） | 最初に見つけた `UIView` を登録するだけ。2 つ目は検出されずに無視される（`SS/SceneBase.cs:332-344`）〔確認〕 | Scene と View の単位（地図 §5） |
| 2 | `SceneContext` は「`OnPreLoadedImpl` 以降で読める」（05 `:564-570`） | PreLoad の hook が戻った後に渡す。PreLoad の中では読めない（`SS/KernelHost/SceneStageRunner.cs:237-243`）〔確認〕。2026-12-31 に 05 と XML の説明を実装に合わせ、食い違いは解消した | 詳細画面へ引数を渡す（UI-SP-4） |
| 3 | 「Stable = ユーザー操作を受け付けられる唯一の状態」（05 `:67`） | 入力を Scene の状態で切る code は製品に無い（`SetInteractionState` の呼び手 0）〔確認〕 | 遷移中の入力（UI-SP-2） |
| 4 | 連打の抑止は「Command 層」（06 `:565`） | Command の型が無い〔調査〕 | 連打（UI-SP-2） |
| 5 | UI は「uGUI（Phase 4 で UI Toolkit 段階移行予定）」（`unity/Assets/README.md:22`） | 全画面が UI Toolkit〔確認〕 | 技術の選択（地図 §3.5） |
| 6 | `InputManager` は「未着手」（`unity/Assets/ARCHITECTURE.md` ほか 2 章） | 実装済みで、製品では未使用〔調査〕 | 入力（UI-SP-1） |
| 7 | 「1つの UpdateSystem の例外で、他のシステムの Tick を止めない」（`AGENTS.md`） | 例外は frame を中断して伝播する。test もそれを固定している。PR #265 が扱う〔調査〕 | UI の要素を Update に載せる時 |
| 8 | 要素の取得と配線は `OnRootCreated` に閉じる（06 `:424`） | 動的な要素の前例が無く、契約がどう当たるかが決まっていない（食い違いではなく、未定義） | 動的な要素（UI-SP-3a） |
| 9 | 「目安: 1 UIView の要素数 < 50」（06 `:28`） | 50 件の list は 1 つの View で目安を超える。目安が動的な list を数えるかは書かれていない | Scene と View の単位（地図 §5） |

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
| 6 | ゲーム進行の停止・継続 | D、E、F | 止める口は Layer 単位だけで、SampleGame の進行は Layer に載っていない。Scene 単位の停止は意図して作られていない。`Time.timeScale` は、UI の演出と待ちの loop も止める（読みで確かめた。計画 1 §3.5） | UI-SP-1 |
| 7 | 止めている間も UI の演出を動かす | F | Library の補間は scaled の時計で動き、選ぶ口が無い（§2.4、計画 1 §3.5） | UI-SP-1 |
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

**横断（依頼 5.5、5.6、地図 §5）**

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
| N-7 | 時間の権威。UI の演出と待ちの時計を、使う側が選べない。世界だけを止めて UI を動かす口が無い（N-13 を束ねた） | 6（SampleGame の進行が Layer に載っていない部分は 1） | 計画 1 §3.5 の読み（`Time.timeScale = 0` では、入場も撤去も進まない）。メニューの間に動いていてほしい物と、止まってほしい物の一覧。Architecture 26 章（時間の権威）との関係 |
| N-8 | Slide の Behaviour が無く、Game は LitMotion を参照できない | 2 か 4 | 3 つの作り方（USS の transition、既存の Fade で代える、Library への追加の試作）の手数の比較 |
| N-9 | Scene の寿命の `CancellationToken` が公開されていない | 4 | 画面ごとに自前の CTS を書いた数 |
| N-10 | 重ねた画面から結果を返す口が無い | 2 か 4 | 今回は返す値が小さいので、記録だけ |
| N-11 | 素の `Add` / `Remove` に遷移中の印が無い。Command の型が無い | 2 か 5 | 同じ guard を書いた場所の数（地図 §7.4 の基準） |
| N-12 | `InputManager` が製品で未使用。map の切替は最後の書き手が勝ち、重なった UI の戻りを表せない。edge が無い | 4 か 5 | UI-SP-1 の試用の記録 |
| N-13 | Scene 単位の Update の停止が無い。SampleGame の進行は Layer に載っていない。**N-7 に束ねた**（同じ不足の別の面。記号は、参照を保つために残す） | N-7 と同じ | N-7 と同じ。[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) が「利用者が居ない」として作らなかった物の、最初の利用者になるかどうか |
| N-14 | `BehaviorAsset` を制作者が編集する道が確かめられていない | 2 か 4 | 既定の Inspector で編集できるかの確認 |
| N-15 | §2.12 の食い違い 1〜6 | 2 か 3 | 各スライスで再現した物だけ |
| N-16 | 「この画面だけ起動する」「ダミーデータで確認する」道が無い | 2 か 4 | 開いている Scene の Play で InGame の子を起動できるか |

## 4. 未確認

実行していないので、次は確かめていない。番号の後ろは、確かめる所である。

1. **閉じた。** LitMotion の既定の時計は scaled で、`Time.timeScale` に従う（計画 1 §3.5）。残る未確認は、その帰結（`Time.timeScale = 0` で、入場と撤去が進まない事）を、実行で確かめていない事である。このスパイクでは実行しない。
2. UI の module が使う actions の実体と、Navigate・Submit・Cancel の割り当て（計画 1 §6 の 3）。
3. keyboard と gamepad の focus が、Blocker の下の View へ移るか（UI-SP-2。UI-SP-1 は、HUD で観測できた範囲だけ）。
4. Unity 6000.6 の `PanelRenderer` で、device の入力から navigation の event が届き、focus が動く事。既存の test は確かめていない（UI-SP-1）。
5. 新しい Scene が、content の単位、build の件数を固定している test（`SampleGameBuildPurposesTests` の 70 件）、hash を持つ test に効くか（計画 1 §6 の 3、UI-SP-1）。
6. 通常の Play の経路（Content Directory）で、新しい Scene を開くまでの手順（UI-SP-1）。
7. 開いている Scene を登録する Play で、InGame の子の Scene だけを起動できるか（UI-SP-1）。
8. `AddChild` の同名の要求の合流と、同じ個体への `Remove` の繰り返しの実装。文書の約束は在る（UI-SP-1、UI-SP-2）。
9. `BehaviorAsset` の `[SerializeReference]` の list を、既定の Inspector で編集できるか（UI-SP-3b）。
10. `ScrollView` が、focus した要素へ自動で scroll するか。layout の前に入れた scroll の位置が効くか（UI-SP-3a、UI-SP-4）。
11. USS の擬似 class と、inline の style を残す Behaviour の競合（UI-SP-3b）。
12. **閉じた。** `UniTask.Delay` の既定は scaled の delta の累積で、`Time.timeScale = 0` では進まない（計画 1 §3.5）。
13. 〔調査〕の印の事実と、その行番号。各スライスが、頼る物を run の前に読み直す。
14. Player（build した実行物）での振る舞い。このスパイクは見ない。
