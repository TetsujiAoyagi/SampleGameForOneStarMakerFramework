# 5. シーン管理

> [ARCHITECTURE.md](../../ARCHITECTURE.md) に戻る

---

## 5.1 設計方針

シーンは**親子階層のツリー構造**で定義され、`SceneDirector` が一元管理する。
SceneDirector は責務ごとに **partial class** で分割する。

ディスク上のフォルダも Scene 親子に揃え、必要なアセット（Scene / Texture / Mesh 等）はそのツリー配下に同居させる。配置ルールは [27-folder-structure.md](27-folder-structure.md)（軸 B）を参照。

```
SceneDirector.cs                    … フィールド, ctor, Dispose, ISceneQuery, テストアクセサ, ヘルパー
SceneDirector.Loading.cs            … AddScene, LoadSceneBase, LoadUnityScene, PerformUnitySceneLoad
SceneDirector.FailedLoadCleanup.cs  … 通常例外で失敗した Add の newlyCreated 回収
SceneDirector.Unloading.cs          … UnloadScene, RemoveScene, 3-Phase, CleanupCanceledScene, PerformUnitySceneUnload
SceneDirector.Transitions.cs        … SwitchScene, GoBack, ClearHistory, ExecuteTransitionPlan
SceneDirector.Operations.cs         … ISceneOperations（BeginAdd / BeginUnload / Closed）、Add の先発と撤去の所有の保持型（§5.14）
```

フォルダ構成は `Scripts/Runtime/SceneSystem/` フラットのまま維持する。
ファイル数が 25 を超えた時点（Phase 2 の操作キュー・SceneValidator 追加時を想定）で
`Director/`, `Lifecycle/`, `Resource/` 等へのサブフォルダ分割を再検討する。

```
Main (ルート、コンテナ)
  ├── OutGame (コンテナ)
  │     └── Title (画面)
  ├── InGame (コンテナ)
  │     ├── InGameMain       [NecessaryAlways]
  │     ├── Pause            [OnDemand]
  │     └── Result           [OnDemand]
  └── Loading (画面)
```

## 5.2 SceneState（ライフサイクル）

```
None → PreLoading → PreLoaded → Loading → Loaded → WaitLoadChildScene
  → Initializing → Stable → PreUnloading → PreUnloaded
  → Unloading → Unloaded → AfterUnloading

※ Initializing → PreUnloading も有効（ViewIn 中の Unload / AddUIView 失敗後の RemoveScene）
※ LoadCanceled は PreLoading〜WaitLoadChildScene からのみ遷移可能
※ LoadCanceled → AfterUnloading（キャンセル後クリーンアップ）も有効
```

13状態 + LoadCanceled の合計14値。

```csharp
public enum SceneState
{
    None,                // SceneBase インスタンス作成直後
    PreLoading,          // OnPreLoaded 実行中
    PreLoaded,           // OnPreLoaded 完了。Unity Scene ロード前の事前準備済み
    Loading,             // Unity Scene のロード中
    Loaded,              // Unity Scene のロード完了
    WaitLoadChildScene,  // NecessaryAlways の子シーンのロード待ちと、自身の OnInitialize / OnLoaded 実行
    Initializing,        // UIView の ViewIn 実行中
    LoadCanceled,        // ロードがキャンセルされた
    Stable,              // 安定状態。ユーザー操作を受け付けられる唯一の状態
    PreUnloading,        // OnPreUnLoad 実行中（ViewOut + リソース解放準備）
    PreUnloaded,         // OnPreUnLoad 完了
    Unloading,           // Unity Scene アンロード中
    Unloaded,            // Unity Scene アンロード完了
    AfterUnloading,      // OnAfterUnLoad 実行中（最終クリーンアップ）
}
```

### 各状態が守るもの

| ガード条件 | 使用する状態範囲 | 目的 |
|---|---|---|
| 既にロード済み/ロード中ならスキップ | `>= Loading && < Unloading` | AddScene の二重呼び出し防止 |
| アンロード進行中なら完了を待つ | `>= AfterUnloading` | Unload 完了を待ってから再 Add |
| ロード中は Unload 禁止 | `>= Loading && <= WaitLoadChildScene` | ロード途中の不整合防止 |
| 既に Unload 開始済みならスキップ | `>= PreUnloaded` | removeScene の二重呼び出し防止 |
| PreLoad 未実行かの判定 | `== None` | 初回 PreLoad の判定 |

### 状態遷移のオーナーシップ

**SceneState の変更は SceneLifecycleManager のみが行う。SceneDirector や SceneBase が直接書き換えてはならない。**

```csharp
internal class SceneLifecycleManager
{
    private SceneState _state = SceneState.None;
    public SceneState State => _state;

    // ヘルパープロパティ: 範囲比較を隠蔽する
    public bool IsInLoadingPhase         // PreLoading 〜 WaitLoadChildScene
        => _state is >= SceneState.PreLoading and <= SceneState.WaitLoadChildScene;
    public bool IsActive                 // Initializing or Stable
        => _state is SceneState.Initializing or SceneState.Stable;
    public bool IsUnloadStarted          // PreUnloading 以降（LoadCanceled は除外）
        => _state >= SceneState.PreUnloading && _state != SceneState.LoadCanceled;
    public bool IsLoadedOrActive         // Loading 〜 Stable（LoadCanceled は除外）
        => _state is >= SceneState.Loading and <= SceneState.Stable
           && _state != SceneState.LoadCanceled;
    public bool IsNone                   // PreLoad 未実行
        => _state == SceneState.None;
    public bool IsLoadCanceled           // ロードがキャンセルされた
        => _state == SceneState.LoadCanceled;
    public bool IsInAfterUnloading       // AfterUnloading 以降
        => _state >= SceneState.AfterUnloading;

    public void TransitionTo(SceneState newState)
    {
        if (!IsValidTransition(_state, newState))
            throw new InvalidOperationException(
                $"Invalid scene state transition: {_state} → {newState}");

        _state = newState;
    }

    private static bool IsValidTransition(SceneState from, SceneState to)
    {
        return (from, to) switch
        {
            (SceneState.None, SceneState.PreLoading) => true,
            (SceneState.PreLoading, SceneState.PreLoaded) => true,
            (SceneState.PreLoaded, SceneState.Loading) => true,
            (SceneState.Loading, SceneState.Loaded) => true,
            (SceneState.Loaded, SceneState.WaitLoadChildScene) => true,
            (SceneState.WaitLoadChildScene, SceneState.Initializing) => true,
            (SceneState.Initializing, SceneState.Stable) => true,
            (SceneState.Initializing, SceneState.PreUnloading) => true,
            (SceneState.Stable, SceneState.PreUnloading) => true,
            (SceneState.PreUnloading, SceneState.PreUnloaded) => true,
            (SceneState.PreUnloaded, SceneState.Unloading) => true,
            (SceneState.Unloading, SceneState.Unloaded) => true,
            (SceneState.Unloaded, SceneState.AfterUnloading) => true,
            // キャンセルはロードフェーズからのみ
            (>= SceneState.PreLoading and <= SceneState.WaitLoadChildScene,
                SceneState.LoadCanceled) => true,
            (SceneState.LoadCanceled, SceneState.AfterUnloading) => true,
            _ => false,
        };
    }
}
```

## 5.3 SceneBase

```
1シーン = 1 SceneBase サブクラス
1シーン = 0 or 1 UIView（明示的なルール。複数 UI が必要なら子シーンに分ける）
```

SceneBase のライフサイクルフック:

| メソッド | 状態遷移 | CancellationToken | 用途 |
|---|---|---|---|
| `OnPreLoadedImpl(ct)` | PreLoading → PreLoaded | **あり** | 事前リソースの準備 |
| `OnInitialize()` | (WaitLoadChildScene 内。`OnLoadedImpl` の前) | なし | MonoBehaviour の参照取得、Initialize メソッド呼び出し |
| `OnLoadedImpl(ct)` | (WaitLoadChildScene 内) | **あり** | Addressable アセットのロード等 |
| `OnPreUnLoadedImpl()` | PreUnloading → PreUnloaded | **なし（非キャンセル）** | リソース解放の準備 |
| `OnAfterUnLoadedImpl()` | Unloaded → AfterUnloading | **なし（非キャンセル）** | 最終クリーンアップ |

アンロードは一度開始したら必ず完了する。途中キャンセルは許可しない。

### 禁止事項: ライフサイクルフック内から SceneDirector を直接呼ばない

```csharp
// ✗ やってはいけない: Unload 中に AddScene を呼ぶ → 再入問題
protected override async UniTask OnPreUnLoadedImpl()
{
    await sceneDirector.AddScene("Loading", null, CancellationToken.None);
}

// ✓ こうする: 遷移プランを宣言的に返す
public override SceneTransitionPlan? CreateTransitionPlan()
{
    return new SceneTransitionPlan
    {
        LoadingDisplay = LoadingDisplayType.BlackScreen,
        NextSceneId = "InGame",
    };
}
```

SceneDirector が Stable 到達後に `CreateTransitionPlan()` を確認し、非 null なら `ExecuteTransitionPlan` で安全な順序で実行する。

## 5.4 ILoadingDisplay（ローディング表示）

ローディング表示の実体は `ILoadingDisplay` インターフェースで抽象化し、Game 層で実装する。
Canvas オーバーレイでも専用シーンでも、実装は自由。

```csharp
public interface ILoadingDisplay
{
    UniTask Show(LoadingDisplayType displayType, CancellationToken ct);
    UniTask Hide(CancellationToken ct);
}

public enum LoadingDisplayType
{
    None,           // 何もしない。サイレントロード
    BlackScreen,    // 黒画面オーバーレイ。フェードイン → ロード → フェードアウト
    Indicator,      // 右下アイコン表示。ノンブロッキング
}
```

### SceneDirector のコンストラクタ

```csharp
public SceneDirector(
    ISceneFactory sceneFactory,
    UICommon uiCommon,
    SceneResourceMap sceneResourceMap,
    ILoadingDisplay loadingDisplay,
    IAssetManagement assetManagement,
    string sceneVariant = "")
```

`sceneVariant` は起動時に一度解決した Scene payload Variant。null は `ArgumentNullException`、空文字は正当な Production 値。公開 setter/getter は持たない。`PerformUnitySceneLoad` は常にこの値を `IAssetManagement.LoadSceneAsync` へ渡す。`FindPayload` と AssetManagement の「要求 Variant が無ければ空 Variant」fallback は変えない。実行中の切替口は無い。解決手順は [§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set)。

## 5.5 SwitchScene・GoBack（兄弟切り替えと履歴戻り）

同じ親の下で兄弟シーンを切り替える最頻出操作。ローディング表示の裏でアンロードとロードを行い、ちらつきを防ぐ。

```csharp
public async UniTask SwitchScene(
    string? fromSceneIdentify,          // null なら Unload なし
    string toSceneIdentify,
    CancellationToken ct,
    SceneContext? context = null,
    LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen)
```

実行順序:

```
1. _loadingDisplay.Show(loadingDisplay, ct)   ← キャンセル可能（フェードイン中のみ）
   ★ ポイント・オブ・ノーリターン ★
2. UnloadScene(fromSceneIdentify)             ← 非キャンセル（メモリ解放）
3. AddScene(toSceneIdentify, None)            ← 非キャンセル（新シーンロード）
4. _loadingDisplay.Hide(None)                 ← 非キャンセル
```

> **Unload → Add の順序は意図的。**
> 旧シーンのメモリを先に解放してから新シーンをロードし、
> 両シーンが同時に存在するメモリピークを回避する。
> ct が効くのは Show のフェードイン中のみ。Show 完了後は PoNR。
> 以降は `CancellationToken.None` で実行し、画面消失を原理的に排除する。

### 例: OutGame 内の画面切り替え

```csharp
// Equipment から Shop へ切り替え。親 (OutGameData) は共有され話替え不要。
await sceneDirector.SwitchScene(
    "Equipment", "Shop", ct,
    loadingDisplay: LoadingDisplayType.BlackScreen);
```

### SceneTransitionPlan からの宣言的切り替え

```csharp
// SceneBase 内で宣言。SceneDirector が Stable 後に自動実行する。
public override SceneTransitionPlan? CreateTransitionPlan() => new()
{
    LoadingDisplay = LoadingDisplayType.BlackScreen,
    NextSceneId = "InGame",
    Context = new SceneContext().Set(new InGameArgs(stageId)),
};
```

### 遷移履歴と GoBack

SwitchScene は実行毎に履歴スタックに `(from, to)` を記録する（PoNR 通過後に Push）。
GoBack はスタックから Pop し、逆方向の SwitchScene を実行する。

```csharp
public async UniTask GoBack(
    CancellationToken ct,
    SceneContext? context = null,
    LoadingDisplayType loadingDisplay = LoadingDisplayType.BlackScreen)
```

```
SwitchScene("Title", "InGame", ct)   → 履歴: [(Title, InGame)]
SwitchScene("InGame", "Result", ct)  → 履歴: [(Title, InGame), (InGame, Result)]
GoBack(ct)                           → Result→InGame に切替、履歴: [(Title, InGame)]
GoBack(ct)                           → InGame→Title に切替、履歴: []
```

- `CanGoBack` プロパティで UI から戻るボタンの表示制御が可能
- `ClearHistory()` でタイトル復帰時などに履歴をリセット
- GoBack のキャンセルポリシーは SwitchScene と同一（Show のみ ct 有効、キャンセル時は履歴そのまま）
- ExecuteTransitionPlan 経由の SwitchScene も履歴に記録される

## 5.6 ISceneQuery（Scene DI の注入経路）

シーンツリーは「シーン版 DI コンテナ」として機能する。親シーンがサービス（データ、リソース）を提供し、子シーンはツリーの正規パスを辿って取得する。

```
ISceneQuery（読み取り専用）
  ↑ implements
SceneDirector ─── 操作 API（AddScene / UnloadScene）は ISceneQuery に公開しない
  │
  └─ CreateSceneClass(sceneResource, this)
       ↓
     ISceneFactory → new XxxScene(sr, sceneQuery, ...)
       ↓
     SceneBase.SceneQuery（protected）
```

### 依存方向

| 方向 | 関係 | 目的 |
|---|---|---|
| SceneDirector → SceneBase | 所有（ライフサイクル管理） | ロード・アンロード |
| SceneBase → ISceneQuery | 読み取り専用参照 | 親・兄弟の SceneBase 取得 |
| SceneDirector implements ISceneQuery | 実装 | `_currentScenes` Dictionary を委譲 |

SceneBase は SceneDirector を **知らない**。ISceneQuery 経由では `GetLoadedScene` / `IsSceneLoaded` のみ可能。遷移 API には触れないため、再入問題や設計規律の崩壊を防ぐ。

### 子シーンが親のサービスを取得する例

```csharp
// OutGameData シーン（コンテナ）: MasterData を公開する
public class OutGameDataScene : SceneBase
{
    public MasterDataRepository MasterData { get; private set; } = null!;

    public OutGameDataScene(SceneResource sr, ISceneQuery sceneQuery)
        : base(sr, sceneQuery) { }

    protected override async UniTask OnLoadedImpl(CancellationToken ct)
    {
        MasterData = await MasterDataRepository.LoadAsync(ct);
    }
}

// Equipment シーン（子）: 親のサービスを SceneQuery 経由で取得する
public class EquipmentScene : SceneBase
{
    public EquipmentScene(SceneResource sr, ISceneQuery sceneQuery)
        : base(sr, sceneQuery) { }

    protected override UniTask OnLoadedImpl(CancellationToken ct)
    {
        // ツリーの正規パスを辿って親のサービスを取得
        var parentId = SceneResource.Parent!.Identity;
        var dataScene = (OutGameDataScene)SceneQuery.GetLoadedScene(parentId)!;
        var masterData = dataScene.MasterData;
        // masterData を使って UI を初期化...
        return UniTask.CompletedTask;
    }
}
```

### 設計規律

| ルール | 理由 |
|---|---|
| 子は親（または祖先）のみ参照する | ツリーの依存方向を守る。子→親は常に安全（親は先に Stable に到達する） |
| 兄弟の直接参照は避ける | 兄弟のロード順は保証されない。必要なら共通の親にサービスを持たせる |
| ISceneQuery から AddScene / UnloadScene は呼べない | 読み取り専用。遷移は SceneTransitionPlan で宣言的に行う |

### 何を親に置くか — シーンツリーはスコープ木である

シーンツリーは**画面遷移の分類図ではなく、Ready 状態と寿命を共有するスコープの木**である。この区別が、親にサービス初期化を置いてよいかを決める。

そう扱える根拠は §5.5 の切り替え規則そのものにある。`SwitchScene` は兄弟だけを差し替え、**親はアンロードしない**。親を明示的に降ろしたときだけ子孫も再帰的に降りる（§5.8 の3フェーズアンロード）。つまり親は「毎回まとめて生死する単位」ではなく、**枝にいるあいだ居残る共有スコープ**として振る舞う。

親にサービス初期化を置く設計は正しい。ただし条件が一つある。

> 親が初期化してよいのは、**その親のスコープに入る全ての子が必要とするもの**だけ。

役割分担はこうなる。

| 層 | 担うもの |
|---|---|
| 手動 DI（[03-di.md](03-di.md)） | インスタンスの配線・所有関係 |
| 親 Scene | そのサービスをいつ Initialize / Load して Ready にするか |
| 子 Scene | 親の Ready を前提にしてよい |

この分担が成り立つので、分割初期化はシーンツリーだけで表現できる。**依存 DAG や `Requires` リストは導入しない。**

#### 判断基準

新しい初期化物が出たら「ツリーに載せるか」ではなく、こう問う。

> **この状態は、どの画面集合で必ず共有され、いつ無効化されるべきか？**

| 答え | 置き場所 |
|---|---|
| その親の全子孫で必要。親を出たら不要 | 親 Scene がロード責務を持つ |
| 特定の子孫だけで必要 | もっと下の子 / Bootstrap Scene |
| 画面木をまたぐ。アプリ / アカウント単位 | App サービス（Camera / Logger / AssetManagement / UICommon が該当）。必要時に遅延初期化 |
| 複数枝で共有するが寿命が一致しない | 無理にツリーに載せない |

#### 「親に置くと巻き込まれる」ときは木が実態と合っていない

```text
OutGame
├─ Title       … Auth 不要
└─ Home        … Auth 必要
```

これは「親に Auth を置くと Title が巻き込まれる」問題ではない。**OutGame を Auth のスコープにしたいのに、Auth 不要の Title を同じスコープに入れている**のが問題である。対処は3つのいずれか。

1. Auth が枝全体で必須なら、**木を実態に合わせて切る**（`AuthenticatedSession` 配下に Home / Shop / Battle を置く）
2. Auth が画面木をまたぐなら、ツリーから外して App サービスにする（構築と初期化は別。遅延初期化してよい）
3. 一部の子だけ違うなら、その差は子 / Bootstrap 側で吸収する

**捨てる前提:** 画面の見た目上の分類と、サービスの寿命スコープは必ず同じ木にできる。
**残す前提:** シーンツリーは Ready 状態を保証するスコープ木であり、親はスコープ全体の初期化責務を持てる。

## 5.7 LoadType

| LoadType | 動作 | 用途 |
|---|---|---|
| `NecessaryAlways` | 親ロード時に同期的（await）にロード | HUD 等、親と同時に必要なもの |
| `IncrementalAlways` | 親からの再帰ロードでは PreLoad の完了を待ち（await）、Unity Scene ロード以降を非同期（Forget）で行う | バックグラウンドで先読みしたいもの |
| `OnDemand` | 明示的な `AddScene` 呼び出し時のみロード | ポーズメニュー、リザルト等 |

**`IncrementalAlways` の既知の不具合（未修正。修正スライスは未作成）:** 親の unload は、ロード中で取消し窓を過ぎた `IncrementalAlways` の子に保留の unload の印（組ごとの `PendingUnload`）を付ける。保留を消費するのは Add が作用した組の Stable 到達時（`AddSceneCore`）だけで、子の `IncrementalLoadAsync` は消費しない。そのため子は Stable まで進んで残り、以後の `UnloadScene` も保留に入っているとして早期 return する。project の `SceneResource` に `IncrementalAlways` は 0 件（Season Atmosphere VFX はこれを避けて `NecessaryAlways` にした）。

LoadType は**親に対する引っ張り**専用である。距離で載せるかは LoadType の値を増やさず、現状は格子キーと `CellIdentity.Format` で決める（[§21](21-scene-streaming.md)）。到着は [§34 OnDemand の空間政策](34-ondemand-spatial-policy.md) が候補集合と体積で決める。Pause / Result のような明示 `AddScene` は、距離政策の候補に入っていない OnDemand である。

### AddScene の祖先ロード

深いシーンを `AddScene` すると、`CollectNecessaryScenes` で祖先チェーン（ルート→…→直接の親）を収集し、
**各祖先も `isLoadChildren: true` / `isLoadChildScene: true` でロードする。**
ターゲット自身と同じ LoadType 再帰規則が祖先にも適用される。

| LoadType | 祖先ロード中の挙動 |
|---|---|
| `NecessaryAlways` | 同期的（await）に PreLoad + Unity Scene ロード |
| `IncrementalAlways` | PreLoad は完了を待ち（await）、Unity Scene ロードをバックグラウンド（Forget）で行う |
| `OnDemand` | ロードしない（明示的 `AddScene` のみ） |

例: `Session` 配下に `Always` [NecessaryAlways] と `Demand` / `OtherDemand` [OnDemand] があるとき、
`AddScene("Demand")` は `Session` と `Always` を Stable までロードするが、`OtherDemand` はロードしない。

例: `Root → Mid` [NecessaryAlways] `→ Leaf` [OnDemand] のとき、
`AddScene("Leaf")` は `Root` / `Mid` / `Leaf` の3つすべて Stable になる。

## 5.8 キャンセル処理

キャンセルは要件として対応する。AddScene のみキャンセル可能、アンロードは常に非キャンセル。

### キャンセル窓とポイント・オブ・ノーリターン（PoNR）

AddScene の処理を2つのフェーズに分離し、キャンセル可能な窓を設ける。

```
┌── キャンセル窓（PreLoad フェーズ）──┐┌── PoNR 通過後（非キャンセル）──────┐
│ SceneBase.ExecutePreLoad(ct)       ││ Addressable Scene ロード            │
│ 親シーンの再帰 PreLoad             ││ SceneBase.ExecuteLoaded             │
│ children の PreLoad                ││ UIView.ViewIn                       │
│ ← 外部 ct / LoadCts でキャンセル可 ││ → CancellationToken.None で実行     │
└────────────────────────────────────┘└────────────────────────────────────┘
```

実装上のポイント:

```csharp
// 外部 ct とリンクした内部 CTS を作る
var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);

// キャンセル窓: PreLoad フェーズ（ScenePair.LoadCts に登録）
await LoadSceneBase(sceneIdentify, linkedCts.Token, ...);
pair.LoadCts = linkedCts;  // UnloadScene からの外部キャンセルを受付可能

// ★ PoNR 通過: LoadCts をクリア → 以降は外部からキャンセル不可
pair.LoadCts = null;
linkedCts.Dispose();

// 以降は CancellationToken.None で Unity Scene ロード
await LoadUnityScene(sceneIdentify, ..., CancellationToken.None, ...);
```

### UnloadScene とロード中シーンの連携

UnloadScene が呼ばれた時、対象シーンの状態によって処理が分岐する:

| シーン状態 | UnloadScene の動作 |
|---|---|
| Stable / Initializing | 通常アンロード（RemoveScene） |
| ロード中 + キャンセル窓内 | `LoadCts.Cancel()` → AddScene の catch がクリーンアップ |
| ロード中 + PoNR 通過後 | その組に保留の印を付ける → その組を作った Add が Stable 到達後に自動 RemoveScene。同名の次の個体の保留とは混ざらない |
| アンロード開始済み / ペンディング済み | スキップ |
| 通常例外で Add 失敗 | `RecoverFailedLoadAsync` が辞書と pending を消す。pending 除去は `finally` |

Scene の phase と記録されたロード / アンロード要求の結末は telemetry として出力される。一部の例外出口では要求行が欠測し、行が無いことだけでは要求の有無や結果を判定できない。結末の語彙と欠測の条件は [Telemetry Contract v3](28-telemetry-contract-v3.md) を参照。

通常例外の回収本体は `SceneDirector.FailedLoadCleanup.cs`。この Add が作った newlyCreated だけを対象にし、公開 API / SceneState 値 / SceneEventType は増やさない。Stable 個体は触らない。Initializing は 3-phase。Loading は `CleanupCanceledScene`。途中失敗した unload は `ContinuePreUnLoadFromCurrent` / `ContinueAfterUnLoadFromCurrent` で同じ状態へ再遷移しない。二次例外はログして元の Add 例外を隠さない。1個体の再開失敗で兄弟回収と pending 除去を止めない。

### 3フェーズアンロード

sibling 間参照を保証するため、子孫のアンロードを3フェーズに分離する:

```
Phase 1: 全子孫の ViewOut + PreUnload（全 Unity Scene がまだ残っている → sibling 参照可能）
Phase 2: 全子孫の Unity Scene アンロード（AssetManagement.UnloadSceneAsync / Addressables）
Phase 3: 全子孫の AfterUnload + ReleaseScene（所有アセットのみ）+ Dispose + 辞書除去
最後に self を同じ順序で処理
```

Phase 3 の `ReleaseScene` は所有アセット解放専用で、backend Scene Unload は行わない（Phase 2 済みが前提）。
未 Unload の Scene に対して `ReleaseScene` を呼ぶと契約違反として例外になる。

`SceneDirector.Dispose`（Play 終了の Initializer.ReleaseAll から呼ばれる）は論理台帳と SceneBase のみ破棄し、
`AssetManagement.ReleaseScene` / Addressables Unload は呼ばない。実リソースの teardown は直後の
`AssetManagement.ReleaseAll()`（Shutdown 契約: Scene Unload なし・同期解放）に一元化する。

アンロードは完全非キャンセル。`CancellationToken` を引数に取らない。

### ルール

- `catch` で捕まえる。`finally` でキャンセルチェックしない（正常完了時にもガードが必要になり複雑化する）。
- クリーンアップ処理には `CancellationToken.None` を使う。キャンセル済みトークンを渡すと後始末自体が中断される。
- `CleanupCanceledScene`（キャンセル時）と `RemoveScene`（通常アンロード）は分離する。通常アンロードの状態ガードがキャンセルクリーンアップと矛盾するため。
- `CleanupCanceledScene` は `LoadCanceled → AfterUnloading` 遷移を経由し、`OnAfterUnLoadedImpl()` を呼ぶ。**PreLoad で確保したリソースは AfterUnload（または Dispose）で解放すること。**

### Forget() した非同期処理のエラーを握りつぶさない

```csharp
// ✗ やってはいけない: エラーがサイレントに消える
LoadUnityScene(childId, childScene, ct).Forget();

// ✓ こうする: UniTaskVoid メソッドで try-catch ラップ
private async UniTaskVoid IncrementalLoadAsync(string childId, SceneBase child, ...)
{
    try
    {
        await LoadUnityScene(childId, child, ct, isLoadChildScene);
    }
    catch (OperationCanceledException) { /* 親のキャンセルに連動 */ }
    catch (Exception ex)
    {
        Debug.LogError($"[SceneDirector] Incremental load failed: {childId}: {ex}");
        await RecoverFailedLoadAsync(new List<string> { childId });
    }
}
```

## 5.9 テスタビリティ

SceneDirector の Unity Scene I/O (Addressables / SceneManager) を `protected virtual` にし、テスト時にオーバーライドする。

```csharp
// SceneDirector 内:
protected virtual async UniTask<(AsyncOperationHandle<SceneInstance>? Handle, GameObject[] RootObjects)>
    PerformUnitySceneLoad(string sceneIdentify, SceneResource sceneResource) { ... }

protected virtual async UniTask PerformUnitySceneUnload(
    string sceneIdentify, AsyncOperationHandle<SceneInstance>? handle) { ... }

// テストダブル:
class TestableSceneDirector : SceneDirector
{
    protected override UniTask<(...) > PerformUnitySceneLoad(...) => /* fake */;
    protected override UniTask PerformUnitySceneUnload(...) => UniTask.CompletedTask;
}

// ローディング表示のテストダブル:
class FakeLoadingDisplay : ILoadingDisplay
{
    public int ShowCallCount { get; private set; }
    public int HideCallCount { get; private set; }
    public LoadingDisplayType? LastDisplayType { get; private set; }
    public UniTask Show(LoadingDisplayType displayType, CancellationToken ct) { ... }
    public UniTask Hide(CancellationToken ct) { ... }
}
```

内部テストアクセサ (`internal` + `InternalsVisibleTo("OneStarMaker.Tests")`):
- `ContainsScene(string)` / `GetSceneState(string)` / `HasPendingUnload(string)`

## 5.10 並行アクセスの安全性

Phase 1 では遷移プランによる直列化のみ。Phase 2 で操作キューの導入を検討する。

```
呼び出し側 → SceneDirector.RequestAddScene()    → OperationQueue → 1件ずつ実行
             SceneDirector.RequestUnloadScene() → OperationQueue → 1件ずつ実行
```

ただし、遷移プラン（§5.3）との組み合わせが前提。
キュー内から AddScene を呼ぶとデッドロックするため、Unload → Add の連鎖は遷移プランとして SceneDirector が一括実行する。

## 5.11 Shared Context（シーン間データ受け渡し）

AddScene の呼び出し時に、型付き DTO をコンテキストとして渡す。Android の `Intent.putExtra()` や ASP.NET の `TempData` に相当する。
ScenePayload（アセット定義用）とは責務を分離し、専用の `SceneContext` クラスで実現する。

### API

```csharp
// 遷移元: 型付きデータをセットして AddScene
public async UniTask AddScene(
    string sceneIdentify,
    Func<UniTask>? afterOnLoadedTask,
    CancellationToken ct,
    SceneContext? context = null,           // ← 新規パラメータ
    IProgress<SceneLoadProgress>? progress = null);

// 使用例:
var ctx = new SceneContext();
ctx.Set(new InGameArgs(StageId: 3, Difficulty: Difficulty.Hard));
await sceneDirector.AddScene("InGame", null, ct, context: ctx);

// 遷移先: OnPreLoadedImpl 以降で取得
protected override UniTask OnPreLoadedImpl(CancellationToken ct)
{
    var args = Context?.Consume<InGameArgs>();  // 1回取ったら削除（TempData 方式）
    _stageId = args?.StageId ?? 1;
    return UniTask.CompletedTask;
}
```

### SceneContext API

| メソッド | 動作 |
|---|---|
| `Set<T>(T value)` | 型をキーにしてデータを格納。同型は上書き |
| `Get<T>()` | 参照型データを取得。未登録なら null |
| `GetValueType<T>()` | 値型データを取得。未登録なら null |
| `Has<T>()` | 指定型が存在するか |
| `Consume<T>()` | 取得してバッグから削除（TempData 方式） |

**ルール:**
- コンテキストは `AddScene` のターゲットシーンのみにセットされる。親シーン・子シーンには渡らない。
- 親や子が Context に依存するコードを書いてはならない（構造的に強制不可のため規約で担保）。
- `Consume<T>()` を推奨。取得漏れさせない。`Get<T>()` は何度も参照する用途向け。
- DTO は immutable な record または class で定義する。

## 5.12 SceneDirector Observable（イベント監視）

R3 の `Subject<SceneEvent>` で SceneDirector の状態変化を外部から観測可能にする。

```csharp
// SceneDirector が公開する Observable
public Observable<SceneEvent> OnSceneEvent => _sceneEventSubject;

// SceneEvent は readonly struct（GC 負荷最小化）
public readonly struct SceneEvent
{
    public SceneEventType Type { get; }        // StateChanged / Added / Removed / CancelCleanedUp
    public string SceneIdentify { get; }
    public SceneState State { get; }           // 通知に載せた状態（SceneBase の実状態と一致するとは限らない。「今の状態の写し」の節）
    public long ElapsedMs { get; }             // 直前フェーズの所要時間 (ms)。テレメトリ用
    public long TimestampUtcTicks { get; }     // イベント発生時刻 (UTC ticks)。テレメトリ用
}

public enum SceneEventType
{
    StateChanged,       // 状態遷移
    Added,              // Stable 到達
    Removed,            // アンロード完了
    CancelCleanedUp,    // キャンセルクリーンアップ完了
}
```

### 発火ポイント

| タイミング | SceneEventType | 用途 |
|---|---|---|
| `TransitionSceneState` の遷移ごと（`SceneBase` が自分で遷移する `PreLoading` / `PreLoaded` / `PreUnloading` / `PreUnloaded` は SceneDirector が前後で通知する） | `StateChanged` | 状態の変化 |
| `LoadUnityScene` 完了時 | `Added` | 新シーンが Stable に到達 |
| `PhaseAfterUnloadAndDispose` 完了時 | `Removed` | シーンが辞書から除去 |
| `CleanupCanceledScene` 完了時 | `CancelCleanedUp` | キャンセル後処理完了 |

### 使用例

```csharp
// デバッグ UI
sceneDirector.OnSceneEvent
    .Where(e => e.Type == SceneEventType.Added)
    .Subscribe(e => debugLabel.text = $"Loaded: {e.SceneIdentify}");

// Analytics
sceneDirector.OnSceneEvent
    .Where(e => e.Type is SceneEventType.Added or SceneEventType.Removed)
    .Subscribe(e => Analytics.TrackSceneTransition(e.SceneIdentify, e.Type.ToString()));
```

**ルール:**
- `OnSceneEvent` は観測専用。サブスクライバが SceneDirector の動作に影響を与えてはならない。
- Subject は SceneDirector の Dispose 時に自動的に Dispose される。
- Phase 2 以降でシーン間通信が必要になった場合は R3 `EventChannel<T>` パターンを検討する（MessagePipe はそれでも不足な場合）。

### 今の状態の写し（`CaptureDebugSnapshot` と `osm.scenes`）

`OnSceneEvent` は「どう変わったか・どれだけかかったか」を流す。これとは別に、SceneDirector は「今どう在るか」を一つの時点の不変の値に写す internal の `CaptureDebugSnapshot()`（`SceneDirector.DebugSnapshot.cs`）を持つ。写しのモデルは `SceneDirectorDebugSnapshot`（`SceneSystem/Diagnostics/`）で、コマンドや JSON を知らない。

- **写す物:** 管理集合の Scene の id と各 `SceneState`、unload の待ちの id の全集合、遷移の履歴（新しい順の `{from, to}`）、`CanGoBack`。語彙は `SceneEvent` と同じ（id は `SceneIdentify` と同じ文字列、状態は `SceneState`）。
- **観測は状態と寿命を変えない:** field を読むだけで、field に書かない、event を出さない、`SceneBase` の method・`GetLoadedScene`・`SceneResource` を呼ばない、履歴は列挙だけ。main thread で await を挟まずに読むので、1 回の写しは一つの時点の値で、操作の途中の状態（`PreLoading`、`LoadCanceled` など）はそのまま写る。要求された時だけ作り、継続して作らない（pull）。`OnSceneEvent` も購読しない。
- **存在の意味:** 写しの正本は `_currentScenes`（管理集合）と各 Scene の `Lifecycle.State` で、写しに載るのは管理集合にある Scene、つまり管理集合へ加えた時（PreLoad の前）から `Remove` まで。存在の境界はこの管理集合の追加と除去である。`SceneEvent` は通知された時点のフェーズと状態のラベルであり、`SceneBase` の実状態や管理集合の出入りの記録ではない。`Added` は `Stable` に達した時に出るので、写しには `Added` の前の Scene も載る。`PreLoading` / `PreUnloading` の通知は実際の遷移より前に出る。`AfterUnloading` は単独の `StateChanged` を持たず `Removed` に載る。`CancelCleanedUp` は `LoadCanceled` の状態を載せて出る。通常の経路の参考にはなるが、既存の event だけで写しの状態や所属を正確に再構成できることは確かめていない。event と写しの厳密な対応（再開と失敗の後始末の経路の通知を含む）は、寿命の可視化を担う後続で確かめる。Unity のロード済みの全 Scene とは別の集合である。
- **unload の待ち:** 管理集合の部分集合とは限らない（取消の後始末は先に管理集合から外し、後でまとめて待ちを外す）。
- **履歴:** 成功した遷移の記録ではなく、戻り先の管理用の stack。`SwitchScene` が PoNR の後、unload と add の前に積む（`from` が null の遷移は積まない）ので、遷移の途中や失敗の後にも entry がある。`GoBack` の成功で減り、`ClearHistory` で空になる。最大 8 件で、超えると最古の entry が黙って捨てられる。
- **Dispose 済みの SceneDirector は扱わない。** initializer の `ReleaseAll` が SceneDirector の参照を null に戻すことに依存する。

Editor の Play では、この写しを DebugStudio の CLI から `osm.scenes` で読める（`ScenesDebugCommand`、同じ folder）。対象の SceneDirector は登録の時ではなく実行の時に initializer を通して解決し、SceneDirector が無ければ `unavailable: scene-director-not-created` の失敗になる。出力の項目と読み方は [`tools/DebugStudio/src/DebugStudio.Cli/README.md`](../../../../tools/DebugStudio/src/DebugStudio.Cli/README.md)、コマンドの振り分けは [12-telemetry.md §10.5](12-telemetry.md#105-realtime-transport-と-debugstudio-連携) にある。

旧 Play の DebugSocketService の dispatcher への参照は Dispose の後も残りうる。その handler が動いた場合も、読むのは initializer を通した今の SceneDirector（または null）なので、出力に旧 Play の Scene は出ない。これは読み取り専用のコマンドなので許容した制約であり、Play の世代を区別する仕組みは無い（旧 Play の要求が新しい Play で実行されないことは保証しない）。

## 5.13 Cell と職種 companion の分類

距離ストリーミングの Cell と、その職種 child（Environment / Lighting / VFX / Events）は、identity を座標 parse せず `SceneResource` の構造だけで分類する。Framework は職種名を知らない。

| 判定 | 規則 |
|---|---|
| Cell | `SceneResource.StreamByDistance == true`。`CellScene` は false を constructor で拒否する |
| Cell child | `Parent != null && Parent.StreamByDistance`。同じ lifecycle の `CellCompanionScene` |
| Season Atmosphere VFX | identity が `{Season}_AtmosphereVFX` で、親が `Season_{Season}` かつ親が `StreamByDistance` でない。no-UI の `SeasonAtmosphereVfxScene`（親が streaming の Cell なら constructor で拒否） |
| Season major Event | identity が `{Season}_Event_{slug}`（season は `_` を含まず slug は空でない）、親が `Season_{同じ season}` で `StreamByDistance` でない、`LoadType.OnDemand`。`SeasonMajorEventScene`。名前・親・`LoadType` の全てを要し、構造だけでは判定しない（`Spring_Lighting` を飲み込まない。`NecessaryAlways` の誤設定は分類されず、ロード時に factory の null として失敗が表に出る）。Atmosphere の判定の後、identity の完全一致の前に置く |
| その他 | identity の完全一致（Title / InGameSession 等） |

Unity オブジェクトの null 判定は `== null` / `!= null`。公開 bounds が必要な箇所は `SceneResource.Volume` を返し、格子定数から再計算しない。`DemoCellScene` は identity 由来の tint を持たない。見た目を焼く責務は後続の世界制作スライス。

`SessionCellCompanionLoadDriver` は resident Cell の `SceneResource.Children` だけを列挙する。Map 全走査、親名からの child 生成、第二の距離政策は持たない。parent が Stable になる前は child を Add しない。同じ child への同時 Add は最大一件。

Add 完了後は、fresh resident snapshot に parent が残っていること、parent が Stable であること、捕捉した `SceneBase` と `ISceneQuery.GetLoadedScene(parent)` が `ReferenceEquals` で同一であること、session が未キャンセルであることを再確認する。一つでも偽なら、その Add が載せた child を `LoadingDisplayType.None` で Unload する。通常の parent unload は既存の再帰 unload を正とし、driver は先回り remove を出さない。`SceneBase` は `UnityEngine.Object` ではないため、この `ReferenceEquals` は偽 null 禁止に抵触しない。

職種の選別は SampleGame の制作規約に閉じる。identity を `_` で分割し、末尾二要素の直前一要素だけを `Environment` / `Lighting` / `VFX` / `Events` と完全一致比較する。座標や新しい child identity は生成しない。未知 role は warning して飛ばす。同一 Cell の同一 role が複数ならその role を一件も Add しない。欠落 role は optional として正常。どの集合を載せるかは起動時の `world:cellCompanionSet`（[§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set)）。

Events の child も Scene class は他の職種と同じ `CellCompanionScene` で、職種による分岐は持たない（role の分類器は SampleGame.InGame の internal で、composition から呼べない）。振る舞いは root の内容で決まる。`CellCompanionScene` は `OnInitialize` で root から配置済み VFX の marker と `LocalVfxEventTrigger` を集め、trigger があるときだけ binder を作る（`OnLoadedImpl` で trigger の asset を Scene 所有でロードし、`OnPreUnLoadedImpl` で全 trigger を終わらせる）。trigger も配置済み VFX も置かない companion では何もしない。Events Scene は進行制御（trigger 等）を持ち、Renderer を置かないので親 Cell の `_volume` を変えず、VFX Scene に依存しない（`Planner` でも Events だけで trigger が動く）。trigger から起動する VFX の寿命は [§24 §16.9](24-rendering-system.md#169-cell-events-の-trigger-から起動する-vfx)。

Season Atmosphere VFX は Cell の companion ではない。Season の `NecessaryAlways` の子なので、companion set に関係なく Season と一緒に載り（`Planner` でも載る）、Season の Stable はそのロードを待つ。`SessionSeasonController` は `NecessaryAlways` の子として観測個体に登録するので、Season の枝の交換は Atmosphere の終端も待つ。`StreamByDistance == false` なので距離の候補には入らない。

Season major Event（実例は `Spring_Event_MultiCellProof`）は Cell の companion でも Season の `NecessaryAlways` の子でもない。Season の `OnDemand` の子で、Cell bundle と独立に Add / Unload し、寿命は Season の枝が所有する。

- **所有者。** `SessionSeasonController` が枝ごとに internal の `MajorEventDriver`（純 C#）を作り、枝の終了と `StopWorldOperations` で停止する。1 つの枝に同時に生きる major Event は最大 1 件。driver の状態は Idle → Loading（受理）→ Live（Stable を観測）→ Ending（完了・枝の終了）→ Idle（終端の `Removed` / `CancelCleanedUp` を観測）。
- **受理の優先順位。** 上から順に見て最初に当たった段で答える。(1) driver の停止 → `Rejected(Stopped)`。(2) 枝と Season の生存: 枝の操作中 `BranchBusy`、Season の未ロード（unload の開始後を含む）`SeasonNotLoaded`、捕捉した個体からの差し替え `SeasonReplaced`、Stable でない `SeasonNotStable`。(3) driver の状態: Idle でない間、別 identity は `OtherEventActive`、同じ identity の Ending は `Ending`、Loading・Live は `AlreadyActive`。(4) 構造: active Season の直下でない・`OnDemand` でない・`StreamByDistance` は `NotSeasonChild` / `NotOnDemand` / `StreamByDistance`。段 2 を段 3 より先に見るのは、親が Event を生かせない状態で「動いている」と答えないため。拒否は Warning を 1 回出し、状態を遷移させない。Event の Add 中も Season は Stable のまま（SceneDirector は親の状態を遷移させない）なので、親が健全な間の段 3 の答えは変わらない。
- **発行。** 受理・Loading の記録・`AddScene` の開始を 1 つの同期区間で行う。controller の private な発行は、registry へ op を登録 → `AddScene` を開始（最初の await まで同期に進み、SceneDirector が個体を辞書に入れる）→ **await より前に**個体を捕捉して観測個体に登録し、完了の delegate を個体へ付ける → await。await の後に付けると `OnStabledImpl` の受付が delegate より先に始まる。捕捉できなかった場合も driver は元の Add の task の終わりを観測するまで Idle に戻らず、2 本目の Add を出さない（例外は Error 1 回）。driver が受ける delegate は「発行して捕捉した個体を返す」「unload する」「個体へ完了の delegate を付ける」の 3 つだけ。
- **枝の切替と停止。** `TearDownActiveBranchAsync` は driver を停止してから既存の順で Season を unload する。Event は発行時に観測個体に登録済みなので、切替は Event がどの位相にあってもその終端を待ってから次の Season を Add する。Session の unload（drain しない）では Framework の親子の unload が回収し、停止後の driver は完了の通知で unload を発行しない。
- **祖先の unload との関係。** Session・`InGame` など祖先の unload では、SceneDirector が子孫の収集と同じ同期区間で Season の `PhasePreUnload` に入り、`GetLoadedScene(Season)` が null になる。以後の要求は段 2 で拒否され、unload 中の親の下へ Add が出ない。これは現在の構成（Season は UIView を持たず `PreUnloading` へ同期に進む）に依存する観測で、major Event の契約ではない。要求は物理の callback や frame の処理から届き、`OnSceneEvent` の同期の購読者からは要求しない。
- **入口と開始。** 要求の入口は `InGameSession` の internal `RequestMajorEvent(string)` だけで、public interface も `IInGameSessionServices` も持たない。開始は Cell Events に置いた `MajorEventStartTrigger` で、`CellCompanionScene` が作る `MajorEventStartBinder` が Events → Cell → Season → `InGameSession` の固定の段数で親をたどって要求する（汎用の祖先歩行は無い）。Cell Events に置くので `Planner` の companion set でも動く。Scene を跨ぐ参照は event の identity 文字列だけ。
- **Event Scene 側。** `SeasonMajorEventScene` は完了の受付を `OnStabledImpl` から始め、その後の最初の進入（`MajorEventCompletionTrigger`）で delegate を 1 回呼ぶ。完了の通知は Loading・Live のどちらで届いても Ending にする。Event Scene から driver への逆向きの口は無い。VFX の寿命は [§24 §16.10](24-rendering-system.md#1610-season-直下の-major-event-の-vfx)。
- **起点の Cell からの独立。** 起点の Cell とその Events が unload されても Event は残る（親は Season）。
- **確かめていること。** `MajorEventDriverTests`（受理の優先順位の組み合わせ、`AlreadyActive`・終端の後の再発行、Loading 中の完了、捕捉なしの発行）、`SessionSeasonControllerTests`（Live・Add 中の各位相での枝の切替が Event の終端を待つ）、`GameSceneLoggingTests` の分類、実 Scene の `SeasonMajorEventPlayTests`（起動と Cell unload からの独立、完了と枝の切替での回収、非対応の `VfxSystem`、Event のロード中の Session unload、`Planner` での開始 trigger からの起動）。Content Directory の Planner Play は、S-4d5b では rig の原点への戻り（`FlyController.Teleport` が補間つきの Rigidbody の位置を書かなかった）で実証できなかった。直した後の再検証の検証 Play `spring-planner-whitebox` の 1 回で、Start の後に rig が spawn に留まり、Whitebox の Cell (4,2)、local trigger と major Event の VFX の出現と回収、Cell 単位の Environment・Lighting・VFX が選択にもロードにも 0 件であることを観測した（観測の範囲と残りは [§18 §4「BuildSystem の後続」](18-asset-description.md#buildsystem-の後続bs5abs5b-1-から送った事項) の S-4d5b の行）。

**四季の SceneGraph（S-4）。** 四季は同じ 9×6 の座標と AABB を共有し、論理 Resource の木は次のとおり（季節の間の Tunnel は S-5 で決める）。各職種を別 Scene に分けるのは、レベルデザイン・環境・ライティング・VFX・プランナーが同じ Cell を並行して制作できるようにするためである。

```text
InGameSession
└─ Season_{Season}                      論理ノード（Scene payload なし）/ OnDemand。active は高々 1
   ├─ {Season}_Lighting                 NecessaryAlways
   ├─ {Season}_AtmosphereVFX            NecessaryAlways（必要な季節だけ）
   ├─ {Season}_Cell_{x}_{y}             OnDemand / StreamByDistance（Full と Whitebox の payload）
   │  ├─ {Season}_Environment_{x}_{y}   OnDemand / companion（全 Cell）
   │  ├─ {Season}_Lighting_{x}_{y}      OnDemand / companion（必要な Cell だけ）
   │  ├─ {Season}_VFX_{x}_{y}           OnDemand / companion（必要な Cell だけ）
   │  └─ {Season}_Events_{x}_{y}        OnDemand / companion（必要な Cell だけ）
   └─ {Season}_Event_{slug}             OnDemand / major Event
```

Cell は距離ストリーミングの唯一の単位で、職種の子は `StreamByDistance = false` なので距離の候補にならない。職種ごとの所有物は次のとおり。

- **Cell:** 地形、衝突、移動可能面、ストリーミングの体積。
- **Environment:** 建物、植生、岩、装飾物などの set dressing。
- **Cell Lighting:** local の point / spot light、Reflection Probe、local Volume、局所 bake の調整。global の sun・sky・fog を書き換えない（[§24 §9.1](24-rendering-system.md#91-s-4c-で実証した最小実装)）。
- **Cell VFX:** 霧、煙、流水など、その Cell の常駐中ずっと続く環境エフェクト。
- **Cell Events:** trigger、spawn、encounter anchor、局所の進行制御。
- **Season Lighting:** Directional Light、sky、ambient、fog、全 View 共通の Volume、LightingSettings。
- **Season Atmosphere VFX:** 季節全域の常時エフェクト。
- **major Event:** 次の粒度の条件に当たるイベント。

VFX Scene にゲーム進行の trigger を置かず、Events Scene が VFX の開始・停止を要求する。Scene を跨ぐ `GameObject` の直接参照は禁止し、event の identity、world 座標、service の問い合わせ、`IAssetManagement` で寿命を宣言してロードする asset で接続する（VFX の粒度と寿命は [§24 §16.6](24-rendering-system.md#166-samplegame-の-vfx-graph-backend)）。

**Event Scene の粒度。** 次のいずれにも当たらないイベントは Cell の `{Season}_Events_{x}_{y}` に束ね、いずれかに当たるときだけ `{Season}_Event_{slug}` の major Event にする。小イベント 1 件ごとに Scene を増やさず、Season 単位の巨大な Events Scene にも集めない。

- 複数の Cell に効果が及ぶ。
- 起点の Cell の unload の後も続く必要がある。
- 専用の Timeline / Cinemachine の staging を独立した file として所有したい。
- 別の担当が Cell の bundle と独立に変更する規模である。

## 5.14 要求と個体の寿命（`ISceneOperations`）

同じ名前の Scene は、撤去と追加で別の個体に入れ替わる。名前だけで要求を追うと、表示の待ちや通知の間に入れ替わった次の個体へ古い要求が作用しうる。Add の要求が戻る前にその個体の撤去が終わることがあり、逆に Stable 後のフックの例外で要求が失敗しても個体が残ることがある。そこで SceneDirector は、要求の結果、作用した個体、その個体の終了を別々に返す任意の入口を持つ。

| 公開面 | 意味 |
|---|---|
| `ISceneOperations.BeginAdd(identity, priority = 100, telemetryLevel = Summary)` | 表示なし、外部取消なしで Add を発行し `SceneOperation` を返す。同じ名前の Add が進行中ならその先発に合流し、先発の条件（priority など）を継承する |
| `ISceneOperations.BeginUnload(identity, loadingDisplay = None, telemetryLevel = Summary)` | Unload を発行する。表示を待つより前に相手の個体を選ぶ。対象が無ければ Target は null |
| `ISceneOperations.Closed` | Director ごとの読取専用の `CancellationToken`。個体の有無と無関係に発行の時点から閉鎖を観測でき、閉鎖後も取消済みとして読める。閉鎖を知るために Request を待つ必要は無い |
| `SceneOperation` | readonly struct。`Identity`（再利用される要求名で、個体の識別には使わない）、`Request`（従来の `AddScene` / `UnloadScene` と同じ成否・例外・取消）、`Target`（作用した個体の `ISceneLifetime`、個体が成立しなければ null） |
| `ISceneLifetime.Ended` / `SceneLifetimeEnd` | 個体の終わり。終わった後でも何度でも待て、同じ理由で返る。理由は `Removed`（通常の撤去）、`CancelCleanedUp`（取消の掃除）、`DirectorClosed`（Director の解体で追跡を打ち切った） |

- `SceneDirector` が `ISceneController` と並べて実装し、既存の `AddScene` / `UnloadScene` と同じ本体を通す。既存の呼び手の戻り値・例外・合流、`SceneEvent`、`SceneState`、コンストラクタは変えていない。追跡が要る呼び手だけがこの型を要求する。
- `Target` は例外・取消の時も含めて正常に完了し、遅くとも `Request` の完了時に読める。どちらも `Ended` を待たない。各タスクは要求ごとに一度ずつ消費する。
- 同じ `ISceneLifetime` の参照は同じ個体を表し、同じ名前の次の個体は別の参照になる。永続 ID、参照カウント、所有権や解放の権利は渡さない。`DirectorClosed` は資源の解放でも次の切替の許可でもない。実資源の解放は解体の後の `ReleaseAll`（§5.8）が持つ。
- null の identity は失敗したタスクではなく同期の `ArgumentNullException` になる。`SceneDirectorStreamingBackend` の `RequestAdd` / `RequestRemove` も同じ入口を通るので同じである。

### 対象を決める時点

- 対象は名前ではなく、個体とそのロード状態の組（`ScenePair`）で決める。Add の先発が作用した組を一度だけ記録し、後発と共有する。既存の個体への Add はその組、新しい個体は辞書への登録の直後（ユーザーコードとイベントの前）に決まる。旧個体の撤去・取消の通過を待つ間は未確定である。
- 選んだ組が撤去・取消へ進んだ後の Add は、その先発に合流せず、旧個体の通過を待つ新しい先発になる。PreLoad と Unity ロードの合流も作業中の組と照合する。
- Unload は最初の照合で組を固定する。表示から戻った時に同じ組が現役ならその組だけを撤去する。表示の間に別の要求で撤去され同じ名前の次の個体に入れ替わっていれば、次の個体には触れず、Hide を一度行って正常に戻る。Target は元の個体のままである。Add が起動した遷移計画（§5.5）も元の組を照合し、表示の間に交代していれば履歴・遷移先を変えずに終える。
- 終了の理由は、組を辞書から外す時に通知の前に固定し、通知の `finally` で一度だけ知らせる。通知の購読者が同期で同じ名前へ再入しても、旧個体の理由は変わらず、次の個体の寿命と混ざらない。
- 保留の unload（§5.8）は名前の集合ではなく組の印である。古い要求の `finally` が同じ名前の次の個体の保留を消さない。

### 親子の撤去と準備の順

- **撤去の所有。** 直接の撤去の先発は、通知と ViewOut より前に、自分の組と列挙で選んだ現役の子孫を取る。別の先発が取った枝は重ねて処理しない。取られた組への後発の Unload はその組の完了を待つ側に合流し、二度目の処理を始めない（フック・実撤去・終了の通知は各 1 回）。失敗した時は、同じ相で始めた処理を全部決着させてから、自分が取った未進行の記録だけを外し、合流者を失敗で起こす。別の先発の記録と交代後の組は解かない。
- **親が回収する子。** 親の撤去がロード中（登録直後で状態が `None` の組を含む）の子を見たら、その組に回収を予約してから取り消す。取消が効けば取消の掃除で消える。PreLoaded の通知の後のように取消を検査しない経路でも、Stable に着いた時に保留と同じ出口で一度だけ撤去する。Stable 後のフックが例外・取消を投げても、予約を持つ組だけを回収し、元の例外は呼び手へ届く。予約の無い個体は従来どおり残る（§5.8）。
- **受理した親。** `OnDemand` の子の Add は、受理の時に稼働中の直接の親を記録し、旧個体の通過待ちの後、Factory の前後と登録の直前に、同じ親が撤去を始めていないかを確かめる。始めていれば親を作り直さず、未登録の分を破棄し、対象なし（Target null）・要求の取消で終える。親が初めから居ない Add の祖先の自動ロード（§5.7）は変わらない。
- 親子の Stable の順は変えていない。`NecessaryAlways` は親が子を待ち、`OnDemand` の子は親の Stable の後の明示の Add で載る。LoadType に共通の親を先に待つ仕組みは作っていない。

### 閉鎖

- Dispose は最初に一度だけ閉鎖を固定し、辞書を空にする前に `Closed` を知らせる。以後の Add / Unload は `ObjectDisposedException` で拒否する（通常の API は失敗したタスク、追跡付きは失敗した Request と null の Target）。`Closed` の購読者の例外は記録して隔離し、解体を最後まで行う。二度目の Dispose は何もしない。
- 入口、旧個体の通過待ちの後、表示・I/O・フックからの再開点、Factory の前後と登録の直前、状態遷移（通知の前後と同期で戻るフックの後）で閉鎖を確かめる。`SceneBase` はフックから戻った後の 2 箇所で、内部で渡された閉鎖のトークンを見る。閉鎖の後は状態遷移・登録・履歴の書込・次のロードを行わない。
- 進行中の要求と合流者は、有限の待ちを抜けた所で `ObjectDisposedException` で終わる。選択済みの対象は元の参照のままで、終わっていない寿命は `DirectorClosed` になる。先に決まった通常の終了や元の例外は上書きしない。Dispose は要求の復帰を待たない。始まった利用者コードの内部を止めること、物理 I/O の強制中断、戻らない I/O の解決は保証しない。

### 確かめていること

`OneStarMaker.Tests.SceneSystem` の `SceneOperationTests`・`SceneOperationBoundaryTests`・`SceneDirectorTransitionTests`（通常の OnDemand 子、合流、再入、表示中の交代、親子の撤去の所有、解体）と、`OneStarMaker.Tests.Streaming` の `DistanceSceneOperationsTests`・`DistanceSeasonIntegrationTests`・`DistanceBranchClosureTests`（距離セルと季節の切替。[§21](21-scene-streaming.md) の「シーンツリー構成」）。判定では、受け入れ条件ごとに誤りを 1 つだけ製品の code に入れた patch 22 件を、それぞれ名指しの test が赤で検出した（PR #285）。

### 扱っていない経路

- companion・major Event・Season の源流の Add は、この入口へ移していない（Game の発行済みの台帳と観測した個体で追う）。親の撤去が始まった後に新しく子の要求を受ける一般の規則も無い。
- `IncrementalAlways` の子の保留は消費されない（§5.7 の既知の不具合）。
- SwitchScene・GoBack・重なった遷移の完了は追跡しない。Target の終わりは Ready、可視化、遷移全体の成功を意味しない。
- 外部の独自 backend、全プラットフォーム、資源の解放そのものが投げた後の回復は確かめていない。
