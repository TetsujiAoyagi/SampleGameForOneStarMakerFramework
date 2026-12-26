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
SceneDirector.Transitions.cs        … 旧い SwitchScene, GoBack, ClearHistory（遷移の層 `Transitions/SceneTransitions` への転送と戻り方の写し）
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

// ✓ こうする: 注入された入口（Scenes・Transitions）から要求を出し、自分の Ready に依存する完了は hook の中で待たない
protected override UniTask OnStabledImpl()
{
    EnterInGameAsync().Forget();   // 自分の Ready と、自分を出した遷移の結果の後に次の遷移を出す（§5.5）
    return UniTask.CompletedTask;
}
```

hook の中の要求の規則は §5.14 の「hook の中からの要求」にある。遷移の宣言（遷移計画を返す virtual method）は SS-4 で消した（遷移の層が `SceneBase` を知らずに済むよう、hook から遷移を出す手段は `Transitions` の注入にした）。

## 5.4 ILoadingDisplay（ローディング表示）

表示を始めた（`Show` を呼んだ）遷移と旧い `AddScene` / `UnloadScene` は、`Show` が戻ったか投げたかに依らず、終わる前に `Hide` を 1 回だけ試みる（`Hide` は `Show` が呼ばれていなければ何もしない契約）。本体（`Show`・撤去・生成）が投げて `Hide` も投げた時は本体の元の例外を返し、`Hide` の例外は 1 回ログする。本体が成功して `Hide` だけが投げた時は `Hide` の例外を返す（遷移の層では結果の `DisplayFailure`）。保証するのは試みた事と失敗を観測できる事で、表示が消えた事ではない。前提は `Show` / `Hide` が有限の時間で戻るか投げる事。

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

## 5.5 遷移（Switch・GoBack・履歴・表示）

画面の切替は、寿命の公開の契約（`IScenes`・`ISceneInstance`。§5.14）だけの上に在る遷移の層 `ISceneTransitions`（`OneStarMaker.Runtime.SceneSystem.Transitions`）が持つ。実装 `SceneTransitions` は `IScenes`・`ILoadingDisplay`・`SceneResourceMap` だけを受け、寿命の調停（`SceneDirector`）の internal・reflection に触れない（IL の参照の検査 `SceneTransitionsBoundaryTests` が確かめる）。`SceneDirector` が作って持ち（`Transitions`）、`SceneBase` には `Transitions` として注入される。

```csharp
public interface ISceneTransitions
{
    SceneTransition Switch(ISceneInstance? from, string to, CancellationToken ct = default, SceneTransitionOptions? options = null);
    SceneTransition GoBack(CancellationToken ct = default, SceneTransitionOptions? options = null);
    void ClearHistory();
    bool CanGoBack { get; }
    bool IsBusy { get; }                       // 進行の印
    SceneTransition? Current { get; }          // 進行の印が立っている間だけ非 null
    IReadOnlyList<SceneHistoryEntry> History { get; }   // 新しい順、最大 8
}
```

外す Scene は名前でなく個体で指す（同じ名前の次の世代を外さない）。外す個体は受けた参照を最後まで使い、名前で引き直さない。出す Scene は名前で指す。

実行順序（製品の手順は 1 つ）:

```
同期: 閉鎖 → R-3 → 重なり → 外す個体の検査 → 進行の印を立てる → SceneTransition を返す
1. Show(display, ct)              ← 呼び手の ct が効くのはここだけ（Director の閉鎖も Show の取消として届く）
   ★ ポイント・オブ・ノーリターン ★
2. IScenes.Remove(from) を await   ← 部分木の終わりまで。解放の失敗なら段 RemoveFrom で失敗し、Add しない
3. IScenes.Add(to) の Outcome を await、Ready の前だった祖先の Ready を根に近い方から待つ（段 AddTo）
4. 履歴を確定する
5. Hide（Show を呼んだなら 1 回）  → 進行の印を下ろす → 結果を確定する
```

> **Remove → Add の順序は意図的。** 旧い Scene のメモリを先に解放してから新しい Scene をロードし、両方が同時に存在するメモリの山を避ける。別の順（新しい Scene を先に Ready にしてから旧い Scene を外す）は、test の中の code として公開の契約だけで書ける事を `ReadyFirstTransitionTests` が示している（製品には入れていない）。

- **結果は段ごとに分かれる。** `SceneTransition.Status` は同期に読め、`Result`（`SceneTransitionResult`）は例外を投げない固定の値で、何度・何人が await しても同じ値を返す。状態（Completed / Canceled / Rejected / Failed）、拒否の理由（Busy / FromLeaving / HistoryEmpty / Closed）、最初に失敗した段（Show → RemoveFrom → AddTo。Hide は他に失敗した段が無く取消でもない時だけ）とその例外、外した個体とその撤去・終わり、出した要求とその結果、履歴の変化（Pushed / Popped / Discarded / None）、表示の失敗（`DisplayFailure`）、結果を確定した時点の閉鎖（`ClosedByDirector`）を別々に持つ。
- **重なった遷移は拒否する。** 進行中の遷移（旧い入口の糖衣を含む）がある間の新しい遷移は、同期に `Rejected(Busy)` で、Show も撤去も Add も履歴の変更も行わず、進行中の遷移の結果を変えない。待ち行列は持たない。
- **到着は祖先の Ready を含む。** `NecessaryAlways` の子を名前で出すと、子が親より先に Ready に達しうる。親がその後で失敗すると子も閉じるので、遷移は Ready の前だった祖先の Ready も待ち、達しなければ段 AddTo で失敗する（例外はその祖先の `SceneEnd.Failure`）。
- **hook から遷移の Result を待たない。** 遷移の Result は出す名前の個体と、その Ready の前の祖先の全部の Ready に依る。その個体や祖先の hook（`OnLoaded`・`OnStabled`）の中で、自分を出している遷移の Result を await すると止まる（遷移は Ready を待ち、Ready は hook の戻りを待つ）。§5.14 の「自分の個体の Ready に依存する完了は await しない」の 1 例で、旧い `SwitchScene` も同じ形で止まる。hook は同期の仕事だけをして戻り、続きは継続で待つ。
- **遷移の連鎖は Game が持つ。** 「着いたらすぐ次へ」（Title → Home → InGame）は、前の遷移の結果の後に次の遷移を出して作る。SampleGame の `SceneFlow.SwitchAfterArrival` は、始めた時の `Current` を捕まえ、自分の `WhenReady` を待ち、捕まえた遷移の Result を待ち、自分が `IsAvailable` なら自分の祖先（`Parent` を辿る）を外す遷移を出す。UI の handler から出す Scene（Title）は、Ready の前の操作と遷移の間の連打を `SceneFlow.CanStartSwitch(Self, Transitions.IsBusy)` で落とす。連鎖の途中に別の遷移が割り込めば後の遷移は `Rejected(Busy)` で終わり、遷移の層はそれを成功にも再試行にもしない。
- **R-3。** 距離政策の候補（`StreamByDistance`）を from（個体の名前）・to・GoBack の先頭の 2 つの名前に乗せると、進行の印・Show・履歴に触る前の同期の `InvalidOperationException`（定義の誤りなので拒否の理由にしない）。名前が登録されていない・定義が破棄されている時は拒否しない。
- **閉鎖。** 閉鎖の後の遷移は `Rejected(Closed)`。Show の途中の閉鎖は Show の取消として届き（状態 Failed、`ClosedByDirector`）、呼び手の取消と重なっても閉鎖が勝つ（Canceled になるのは閉鎖が無い時だけ）。表示が取消を受けて投げずに Show から戻っても、引き返さない点の前に閉鎖と呼び手の取消を確かめるので同じ結果になる。ポイント・オブ・ノーリターンの後は `IScenes` が拒否・失敗を返した段の失敗で終わる。撤去の await が閉鎖で投げた `ObjectDisposedException` は段 RemoveFrom の例外としてそのまま持つ。どの経路でも Hide と進行の印の解除を通る。

### 遷移履歴と GoBack

履歴は寿命の段（旧い個体の終わりと新しい個体の Ready）が両方成立した遷移だけが変える。Switch はその時だけ `(from の名前, to)` を積み（from が無ければ積まない。最大 8 件で、溢れたら最古を捨てる）、GoBack はその時だけ先頭を取り出す。失敗・取消・拒否で終わった遷移は履歴を変えない。Hide だけが失敗した遷移は、確定した履歴を保つ。

GoBack は先頭の `(from, to)` の `to` の今の個体（`Find(to)`）を外し、`from` の名前を出す（名前への復帰で、外した個体の復元ではない。同じ名前の個体が生きていれば合流する）。`to` の個体が無ければ外さずに出す。

```
Switch(Title, "InGame")   → 履歴: [(Title, InGame)]
Switch(InGame, "Result")  → 履歴: [(InGame, Result), (Title, InGame)]
GoBack()                  → Result を外して InGame を出す、履歴: [(Title, InGame)]
GoBack()                  → InGame を外して Title を出す、履歴: []
```

- 履歴は版を持つ。遷移は受理の時に版を捕まえ、寿命の段の後に版が変わっていなければ確定し、変わっていれば履歴に触らない（Discarded）。`ClearHistory()` は遷移の間でも即座に消し、確定の前の遷移は消えた entry を戻さず、空の履歴に Pop を当てない。Director の閉鎖は版を進めてから消すので、閉鎖の後の `History` は空で、閉鎖の前に確定した entry も残らない。確定の後の `ClearHistory`・閉鎖は、その遷移の結果の履歴の変化を書き換えない。
- `CanGoBack` は履歴があるかで、GoBack が成功する事の保証ではない。

### 旧い SwitchScene / GoBack / ClearHistory（糖衣）

`ISceneController.SwitchScene` / `GoBack` / `ClearHistory` と `SceneDirector.CanGoBack` は遷移の層の糖衣で、結果を今の戻り方へ写す。from の名前はその時点の個体（`Find`）に変え、無ければ外さずに出す（その時は履歴を積まない）。名前の R-3 は個体に変える前に from と to の名前で行う（from がロードされていなくても検査する）。

| 遷移の層の結果 | 糖衣の戻り |
|---|---|
| R-3 | 失敗したタスクの `InvalidOperationException` |
| Rejected(Closed) | `ObjectDisposedException` |
| Rejected(HistoryEmpty)・Rejected(Busy)・Rejected(FromLeaving) | `InvalidOperationException`（重なりと閉じ始めた from は SS-4 からの規則） |
| Canceled | `OperationCanceledException` |
| Failed・段 Show | Show の元の例外 |
| Failed・段 RemoveFrom | 最初の解放の元の例外（`SceneReleaseFailedException` の `InnerException`）。閉鎖の `ObjectDisposedException` はそのまま |
| Failed・段 AddTo | 旧い `AddScene` と同じ写し（生成の失敗は元の例外、hook が投げた取消の例外と親の撤去で Ready に達しなかった時は正常、閉鎖は `ObjectDisposedException`。祖先が Ready に達しなかった時は祖先の失敗が取消の例外か null なら正常、他はその例外） |
| Failed・段 Hide だけ | Hide の例外 |
| Completed | 正常 |

`ISceneController.AddScene` / `UnloadScene` も糖衣として残す。保証は新しい入口（§5.14）で読む。`ISceneOperations`（`BeginAdd` / `BeginUnload`）と `SceneBase.SceneOperations` は廃止に決めた（製品の呼び手は 0。削除は SS-5）。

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

SceneBase は SceneDirector を **知らない**。ISceneQuery 経由では `GetLoadedScene` / `IsSceneLoaded` のみ可能。寿命の操作は注入された `Scenes`（`IScenes`）、画面の切替は `Transitions`（`ISceneTransitions`）の公開の入口だけで行い、hook の中で待ってよい完了の規則（§5.14）に従う。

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
| ISceneQuery から AddScene / UnloadScene は呼べない | 読み取り専用。要求は `Scenes`、遷移は `Transitions` から出す |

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

**`IncrementalAlways` の子の保留:** 親の unload が、ロード中で締切を過ぎた `IncrementalAlways` の子に付けた保留の unload の印は、その子の Ready の直後に Director が消費して撤去する（§5.14）。以前は Add が作用した組でしか消費されず、子が Stable のまま残る不具合があった（SS-1 で直した）。project の `SceneResource` に `IncrementalAlways` は 0 件（Season Atmosphere VFX は以前この不具合を避けて `NecessaryAlways` にした）。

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

AddScene の処理を2つのフェーズに分離し、キャンセル可能な窓を設ける。取消の単位は要求ではなく `NecessaryAlways` の群（根とその `NecessaryAlways` の子孫）で、群の根の Unity ロードの開始で群の全部が PoNR を越える。取消の source は群が持ち、要求の token はその要求の需要を外すだけで、群の需要が 0 になった時に Director が群を取り消す（§5.14 の「需要と取り下げ」）。

```
┌── キャンセル窓（PreLoad フェーズ）──┐┌── PoNR 通過後（非キャンセル）──────┐
│ SceneBase.ExecutePreLoad(ct)       ││ Addressable Scene ロード            │
│ 親シーンの再帰 PreLoad             ││ SceneBase.ExecuteLoaded             │
│ children の PreLoad                ││ UIView.ViewIn                       │
│ ← 群の需要 0 / Unload で取消可     ││ → CancellationToken.None で実行     │
└────────────────────────────────────┘└────────────────────────────────────┘
```

実装上のポイント: 群の取消は internal の `SceneGroup`（`SceneDirector.Instances.cs`）が持つ。PreLoad は群の token で走り、根の Unity ロードの開始（`PreLoaded → Loading`）で群の `DeadlinePassed` を立てる。以後は群を取り消さず、Unity Scene のロードは `CancellationToken.None` で行う。

### UnloadScene とロード中シーンの連携

UnloadScene が呼ばれた時、対象シーンの状態によって処理が分岐する:

| シーン状態 | UnloadScene の動作 |
|---|---|
| Stable / Initializing | 通常アンロード（RemoveScene） |
| ロード中 + キャンセル窓内 | 群を取り消す → 取消の掃除（`CancelCleanedUp`）。群の根でない `NecessaryAlways` の子は群を取り消さず、群の Ready の後にその子だけを外す |
| ロード中 + PoNR 通過後 | その組に保留の印を付ける → その個体の Ready の直後に Director が自動 RemoveScene（どの Add が作用したかに依らない）。同名の次の個体の保留とは混ざらない |
| アンロード開始済み / ペンディング済み | スキップ |
| 通常例外で Add 失敗 | `ReclaimFailedGroupAsync` が辞書と pending を消す。pending 除去は `finally` |

Scene の phase と記録されたロード / アンロード要求の結末は telemetry として出力される。一部の例外出口では要求行が欠測し、行が無いことだけでは要求の有無や結果を判定できない。結末の語彙と欠測の条件は [Telemetry Contract v3](28-telemetry-contract-v3.md) を参照。

通常例外の回収本体は `SceneDirector.FailedLoadCleanup.cs`。失敗した世代と、その世代のためだけに作られて需要が 0 になった Ready 前の世代を対象にし、SceneState 値は増やさない。Ready に達した個体と、他の要求の需要が残る祖先は触らない（`OnStabled` の例外で Ready に達しなかった個体は回収する。§5.14）。回収の中の片付けの code の例外と実体の解放の失敗は、通常の撤去と同じ規則で扱う（§5.14 の「失敗と撤去」）。Initializing は 3-phase。Loading は `CleanupCanceledScene`。入場（`ViewIn`）に失敗した画面の登録は `AddUIView` が先に外しているので、この回収はその画面の `ViewOut` を新しく呼ばない（[06 章 §6.10](06-ui.md#610-表示が成立した画面は-unload-時に-viewout-を必ず呼ぶ)）。別の撤去が既に持つ member はその終端を待ち、終端した世代の解放はやり直さない。二次例外はログして元の Add 例外を隠さない。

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
    public SceneEventType Type { get; }        // StateChanged / Added / Removed / CancelCleanedUp / Ready
    public string SceneIdentify { get; }
    public SceneState State { get; }           // 通知に載せた状態（SceneBase の実状態と一致するとは限らない。「今の状態の写し」の節）
    public long ElapsedMs { get; }             // 直前フェーズの所要時間 (ms)。テレメトリ用
    public long TimestampUtcTicks { get; }     // イベント発生時刻 (UTC ticks)。テレメトリ用
    public ISceneInstance? Instance { get; }   // 通知の対象の個体（§5.14）。同じ個体の通知は同じ参照
}

public enum SceneEventType
{
    StateChanged,       // 状態遷移
    Added,              // Stable 到達
    Removed,            // アンロード完了
    CancelCleanedUp,    // キャンセルクリーンアップ完了
    Ready,              // 個体が Ready に達した（個体ごとに 1 回。§5.14）
}
```

### 発火ポイント

| タイミング | SceneEventType | 用途 |
|---|---|---|
| `TransitionSceneState` の遷移ごと（`SceneBase` が自分で遷移する `PreLoading` / `PreLoaded` / `PreUnloading` / `PreUnloaded` は SceneDirector が前後で通知する） | `StateChanged` | 状態の変化 |
| `LoadUnityScene` 完了時 | `Added` | 新シーンが Stable に到達 |
| `PhaseAfterUnloadAndDispose` 完了時 | `Removed` | シーンが辞書から除去 |
| `CleanupCanceledScene` 完了時 | `CancelCleanedUp` | キャンセル後処理完了 |
| 個体の `OnStabled` が例外なく戻り、Ready が成立した時（結果の固定の後） | `Ready` | 個体の Ready。`Added` の位置と意味は変えていない |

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

- **写す物:** 管理集合の Scene の id と各 `SceneState`、個体の連番（`instanceSeq`）、その個体を対象か祖先の列に持つ受理済みで未決着の要求の数（`admittedRequests`）、親の撤去による回収の予約（`parentReclaim`）、閉じ始め（`closing`）、閉じている個体の部分木の残り（`subtreeRemaining`）、締切の後に需要が 0 になった回収の予約（`reserved`）、解放の失敗による隔離（`releaseFailed`）、unload の待ちの id の全集合、遷移の履歴（新しい順の `{from, to}`）、`CanGoBack`。後の 3 つと閉じ始め・部分木の残りは、hook の中の待ちや止まった drain の診断に使う（§5.14）。語彙は `SceneEvent` と同じ（id は `SceneIdentify` と同じ文字列、状態は `SceneState`）。
- **観測は状態と寿命を変えない:** field を読むだけで、field に書かない、event を出さない、`SceneBase` の method・`GetLoadedScene`・`SceneResource` を呼ばない、履歴は列挙だけ。main thread で await を挟まずに読むので、1 回の写しは一つの時点の値で、操作の途中の状態（`PreLoading`、`LoadCanceled` など）はそのまま写る。要求された時だけ作り、継続して作らない（pull）。`OnSceneEvent` も購読しない。
- **存在の意味:** 写しの正本は `_currentScenes`（管理集合）と各 Scene の `Lifecycle.State` で、写しに載るのは管理集合にある Scene、つまり管理集合へ加えた時（PreLoad の前）から `Remove` まで。存在の境界はこの管理集合の追加と除去である。`SceneEvent` は通知された時点のフェーズと状態のラベルであり、`SceneBase` の実状態や管理集合の出入りの記録ではない。`Added` は `Stable` に達した時に出るので、写しには `Added` の前の Scene も載る。`PreLoading` / `PreUnloading` の通知は実際の遷移より前に出る。`AfterUnloading` は単独の `StateChanged` を持たず `Removed` に載る。`CancelCleanedUp` は `LoadCanceled` の状態を載せて出る。通常の経路の参考にはなるが、既存の event だけで写しの状態や所属を正確に再構成できることは確かめていない。event と写しの厳密な対応（再開と失敗の後始末の経路の通知を含む）は、寿命の可視化を担う後続で確かめる。Unity のロード済みの全 Scene とは別の集合である。
- **unload の待ち:** 管理集合の部分集合とは限らない（取消の後始末は先に管理集合から外し、後でまとめて待ちを外す）。
- **履歴:** 遷移の層の `History`（§5.5）。寿命の段（旧い個体の終わりと新しい個体の Ready）が両方成立した遷移だけが積む（`from` が無い遷移は積まない）ので、遷移の途中や、寿命の段が失敗した遷移の後には entry が増えない（Hide だけが失敗した遷移の entry は確定している）。`GoBack` の成功で減り、`ClearHistory` と Director の閉鎖で空になる。最大 8 件で、超えると最古の entry が黙って捨てられる。項目と形は SS-4 の前と同じで、entry が載る時点だけが変わった。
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

`SessionCellCompanionLoadDriver` は resident Cell の `SceneResource.Children` だけを列挙する。Map 全走査、親名からの child 生成、第二の距離政策は持たない。driver は枝ごとに作り、その枝の Season の個体と resident の出所（その枝の距離の driver）を生成の時に固定する。Cell の個体は `IScenes.Find` で引き、`Parent` がその Season の個体と同じ参照で `IsAvailable`（Ready の後で撤去が始まっていない）な物だけを親に、child を `AddChild` で出す。1 回の照合の中では引いた Cell の個体の参照を使い、名前で引き直さない。同じ child への同時 Add は最大一件。

Cell が照合の間に外れていれば、`AddChild` は Framework が `Rejected`（`ParentLeaving` / `ParentEnded`）で拒否する。これは Cell が外れた時の正常な結果なので警告せず、再試行もしない（次の照合が Cell の今の個体を引き直す）。Add の後に親を引き直して child を外す処理は無く、companion は Cell の撤去が部分木として閉じる（§5.14 の「木を閉じる」）。旧い枝の driver が遅れて照合しても、固定した旧い Season の下の Cell しか親にしないので、次の枝（同じ名前の Season の次の世代を含む）に companion を出さない。

職種の選別は SampleGame の制作規約に閉じる。identity を `_` で分割し、末尾二要素の直前一要素だけを `Environment` / `Lighting` / `VFX` / `Events` と完全一致比較する。座標や新しい child identity は生成しない。未知 role は warning して飛ばす。同一 Cell の同一 role が複数ならその role を一件も Add しない。欠落 role は optional として正常。どの集合を載せるかは起動時の `world:cellCompanionSet`（[§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set)）。

Events の child も Scene class は他の職種と同じ `CellCompanionScene` で、職種による分岐は持たない（role の分類器は SampleGame.InGame の internal で、composition から呼べない）。振る舞いは root の内容で決まる。`CellCompanionScene` は `OnInitialize` で root から配置済み VFX の marker と `LocalVfxEventTrigger` を集め、trigger があるときだけ binder を作る（`OnLoadedImpl` で trigger の asset を Scene 所有でロードし、`OnPreUnLoadedImpl` で全 trigger を終わらせる）。trigger も配置済み VFX も置かない companion では何もしない。Events Scene は進行制御（trigger 等）を持ち、Renderer を置かないので親 Cell の `_volume` を変えず、VFX Scene に依存しない（`Planner` でも Events だけで trigger が動く）。trigger から起動する VFX の寿命は [§24 §16.9](24-rendering-system.md#169-cell-events-の-trigger-から起動する-vfx)。

Season Atmosphere VFX は Cell の companion ではない。Season の `NecessaryAlways` の子なので、companion set に関係なく Season と一緒に載り（`Planner` でも載る）、Season の Stable はそのロードを待つ。Season の枝の交換は Season の個体の `Remove` を 1 回 await するので、部分木の Atmosphere の終端も待つ（§5.14 の「木を閉じる」）。`StreamByDistance == false` なので距離の候補には入らない。

Season major Event（実例は `Spring_Event_MultiCellProof`）は Cell の companion でも Season の `NecessaryAlways` の子でもない。Season の `OnDemand` の子で、Cell bundle と独立に Add / Remove し、寿命は Season の枝が所有する。

- **所有者。** `SessionSeasonController` が枝ごとに internal の `MajorEventDriver`（純 C#）を作り、枝の終了と `StopWorldOperations` で停止する。1 つの枝に同時に生きる major Event は最大 1 件。driver の状態は Idle → Loading（受理）→ Live（要求の Ready を観測）→ Ending（完了・失敗）→ Idle（要求の決着と、受理された個体の `WhenEnded` の両方を観測）。
- **受理の優先順位。** 上から順に見て最初に当たった段で答える。(1) driver の停止 → `Rejected(Stopped)`。(2) 枝と Season の生存: 枝の操作中 `BranchBusy`、枝の Season の個体が終わった `SeasonNotLoaded`、その名前の最新の世代（`Find`）が枝の Season の個体と違う `SeasonReplaced`、`IsAvailable` でない（Ready の前か、撤去の開始後）`SeasonNotStable`。(3) driver の状態: Idle でない間、別 identity は `OtherEventActive`、同じ identity の Ending は `Ending`、Loading・Live は `AlreadyActive`。(4) 構造: active Season の直下でない・`OnDemand` でない・`StreamByDistance` は `NotSeasonChild` / `NotOnDemand` / `StreamByDistance`。段 2 を段 3 より先に見るのは、親が Event を生かせない状態で「動いている」と答えないため。拒否は Warning を 1 回出し、状態を遷移させない。Event の Add 中も Season は `IsAvailable` のまま（SceneDirector は親の状態を遷移させない）なので、親が健全な間の段 3 の答えは変わらない。
- **発行。** 受理・Loading の記録・`AddChild` の発行を 1 つの同期区間で行う。Event は枝の Season の個体を親に `AddChild` で出し、完了の通知先（`MajorEventCompletion`）を `SceneAddOptions.Context` で個体に渡す。受理で決まった個体は `SceneRequest.Instance` で同期に読める（名前で引いて捕捉しない）。状態は `AddChild` の前に立てる（`AddChild` の中で生成が同期に進み、完了の通知まで届きうる）。同期の拒否（`Instance` が null）は Error を 1 回出して Idle に戻る。完了の後は、その個体の参照で `Remove` を 1 回出す（名前で外さないので、同じ名前の次の枝の Event に触れない）。Season が閉じ始めた後の `AddChild` は Framework が拒否するので、旧い枝の要求は次の枝に Event を作らない。
- **枝の切替と停止。** `TearDownActiveBranchAsync` は driver を停止してから Season の個体の `Remove` を 1 回 await する。Event は Season の部分木に入るので、切替は Event がどの位相にあってもその終端を待ってから次の Season を Add する。Session の unload（drain しない）では Framework の親子の撤去が回収し、停止後の driver は完了の通知で撤去を発行しない。
- **祖先の unload との関係。** Session・`InGame` など祖先の unload では、Season は部分木の drain（ロード中の Event などの子孫が Active か終わりになるまで）の後に、部分木と一緒に 1 回の 3 相で外れる（§5.14 の「木を閉じる」）。drain の間の Season は撤去が始まっていて `IsAvailable` でないので、要求は段 2 の `SeasonNotStable` で拒否され、Add しない（`SeasonMajorEventPlayTests` で観測）。閉じている Season の下への Add は Framework が受理の時点で拒むので、unload 中の親の下へ Event の世代は作られない。要求は物理の callback や frame の処理から届き、`OnSceneEvent` の同期の購読者からは要求しない。
- **入口と開始。** 要求の入口は `InGameSession` の internal `RequestMajorEvent(string)` だけで、public interface も `IInGameSessionServices` も持たない。開始は Cell Events に置いた `MajorEventStartTrigger` で、`CellCompanionScene` が作る `MajorEventStartBinder` が Events → Cell → Season → `InGameSession` の固定の段数で親をたどって要求する（汎用の祖先歩行は無い）。Cell Events に置くので `Planner` の companion set でも動く。Scene を跨ぐ参照は event の identity 文字列だけ。
- **Event Scene 側。** `SeasonMajorEventScene` は `OnStabledImpl` で要求の context から通知先を読んで完了の受付を始め、その後の最初の進入（`MajorEventCompletionTrigger`）で通知先を 1 回呼ぶ。完了の通知は Loading・Live のどちらで届いても Ending にする。Event Scene から driver への逆向きの口は無い。VFX の寿命は [§24 §16.10](24-rendering-system.md#1610-season-直下の-major-event-の-vfx)。
- **起点の Cell からの独立。** 起点の Cell とその Events が unload されても Event は残る（親は Season）。
- **確かめていること。** `MajorEventDriverTests`（受理の優先順位の組み合わせ、`AlreadyActive`・終わりの後の再発行、`AddChild` の戻りの前と Loading 中の完了、同期の拒否、完了の撤去が個体の参照である事）、`SessionSeasonControllerTests`（Live・Add 中の各位相での枝の切替が Event の終端を待つ）、`GameSceneLoggingTests` の分類、実 Scene の `SeasonMajorEventPlayTests`（起動と Cell unload からの独立、完了と枝の切替での回収、非対応の `VfxSystem`、Event のロード中の Session unload、`Planner` での開始 trigger からの起動）。Content Directory の Planner Play は、S-4d5b では rig の原点への戻り（`FlyController.Teleport` が補間つきの Rigidbody の位置を書かなかった）で実証できなかった。直した後の再検証の検証 Play `spring-planner-whitebox` の 1 回で、Start の後に rig が spawn に留まり、Whitebox の Cell (4,2)、local trigger と major Event の VFX の出現と回収、Cell 単位の Environment・Lighting・VFX が選択にもロードにも 0 件であることを観測した（観測の範囲と残りは [§18 §4「BuildSystem の後続」](18-asset-description.md#buildsystem-の後続bs5abs5b-1-から送った事項) の S-4d5b の行）。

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

## 5.14 要求と個体の寿命（`IScenes`）

同じ名前の Scene は、撤去と追加で別の個体（世代）に入れ替わる。名前だけで要求を追うと、待ちや通知の間に入れ替わった次の個体へ古い要求が作用しうる。そこで SceneDirector は、要求と個体を分けて扱う入口 `IScenes` を持つ。新しいコードはこの入口を使う。旧い `ISceneController`（`AddScene` / `UnloadScene`）と `ISceneOperations`（`BeginAdd` / `BeginUnload`）は、同じ個体の上の互換として残している（下の「旧い入口との関係」）。

| 公開面 | 意味 |
|---|---|
| `IScenes.Add(identity, ct, options)` | 名前で Scene を出し `SceneRequest` を返す。祖先と `NecessaryAlways` / `IncrementalAlways` の子は木の定義から Framework が作る。同じ名前の個体が生きていて合流を閉じていなければ合流する。`ct` はこの要求の取り下げで、他の要求や木の需要が残れば生成は続く |
| `IScenes.AddChild(parent, identity, ct, options)` | 親の個体の下に直接の子を出す。親か祖先が撤去を始めた後・親が終わった後は受理しない（`Rejected`） |
| `IScenes.Remove(scene, ct, options)` / `Remove(identity, ct, options)` | 個体を外し `SceneRemoval` を返す。撤去の権限は呼び出しの中で行使され、その時点の部分木（受理済みの要求とロード中の子孫を含む）が閉じる。await は部分木の全部とその個体が終わるまで待つ（下の「木を閉じる」）。`ct` は待ちをやめるだけで撤去を止めない。名前の形は呼び出しの時点の `Find` を外し、無ければ `Reason = None` を返す。`options`（`SceneRemoveOptions`）は撤去の span の水準（`TelemetryLevel`、既定は `Summary`）だけを持ち、その世代の撤去の権限を最初に取った `Remove` の値が、その撤去の span（取消・保留の印と、Ready の後に始まる撤去を含む終わり）に効く。後から来た別の値は効かない |
| `IScenes.Find(identity)` | その名前の最新の世代で終わっていない物（撤去中でもありうる）。無ければ null |
| `IScenes.Closed` / `Events` | Director の閉鎖（`ISceneOperations.Closed` と同じ値）と、個体を運ぶ通知（§5.12） |
| `ISceneInstance` | 1 つの個体。`Identity`、`Parent`、`Sequence`（観測用の連番。照合には参照を使う）、`HasReachedReady`、`IsClosing`、`IsAvailable`、`IsServicePublished`、`WhenReady`（bool、例外を投げない）、`WhenEnded`（`SceneEnd`、例外を投げない）、`TryGetService<T>` / `WaitService<T>`。撤去の権限・所有権・参照カウントは持たない。旧い `ISceneLifetime` を継ぎ、`Ended` は旧い 3 値の写しを返す |
| `SceneRequest` | 1 回の Add。`Instance`（受理で決まった個体。拒否なら null）と `Status`（`Pending` / `Ready` / `Withdrawn` / `NotReady` / `Rejected`）は同期に読める。`Outcome` は例外を投げない結果の値。await は Ready の個体を返すか、取り下げで `OperationCanceledException`、Ready に達しない確定で `SceneNotReadyException`、拒否で `SceneRequestRejectedException`、閉鎖で `ObjectDisposedException` を投げる |
| `SceneRemoval` | 1 回の Remove。await は `SceneEnd` を返す。部分木の中の実体の解放の失敗では `SceneReleaseFailedException`、閉鎖では `ObjectDisposedException` |
| `SceneEnd` / `SceneEndReason` | 個体の終わりの理由（`Removed`、`ParentRemoved`、`Withdrawn`、`Failed`、`DirectorClosed`、`ReleaseFailed`）、Ready に達していたか、`Failed` と `ReleaseFailed` の元の例外 |
| `SceneReleaseFailedException` | 部分木の中で実体の解放が失敗した Remove の結果。`End`（対象の終わり）、`Failed`（対象自身を含む、その世代の部分木で解放に失敗した全部の個体）、`InnerException`（最初の元の例外） |

- 要求と撤去の結果は値で持ち、faulted の UniTask を作らない（例外は利用者が await した時に作る）。だから await しなくても未観測例外は出ない。Director のログは、個体の失敗と実体の解放の失敗は個体ごとに 1 回、片付けの code の例外は例外ごとに 1 回で、Remove ごとの追加のログは出さない。どちらの型も何度でも await できる。
- 引数の誤り（null、存在しない名前、直接の子でない名前、この Director が作っていない個体）は、失敗した要求ではなく同期の `ArgumentException` になる。
- `SceneBase` には `Scenes`（`IScenes`）、`Self`、`ParentScene`、`Transitions`（`ISceneTransitions`。§5.5）が注入される。移行期の口として `SceneOperations`（`ISceneOperations`。廃止に決めた）と `SceneVolumes`（`ISceneVolumeQuery`）も注入される。空間政策の体積は寿命の操作と変わる理由が違うので `IScenes` に入れていない。表示（`ILoadingDisplay`）の引数は新しい入口には無い。表示つきの切替は `Transitions` を使い、表示つきの単独の Add / Unload が要る呼び手は旧い入口を使う。

### 個体の節目と Ready

受理 → 登録 → 締切 → Stable（service の公開）→ Ready → 撤去の開始 → 終わり、の順に進み、どこからでも終わりへ進みうる。

- **受理は同期。** 同じ名前の個体が生きていて合流を閉じていなければ合流し、閉じていれば旧い個体の通過を待つ新しい世代を作り、無ければ新しい世代を作る。参照は受理の時に作る。
- **生成は世代が実行する。** 世代の手順（PreLoad から Ready まで）は Director が世代ごとに起動し、要求はそれを待つだけである。だから 1 つの要求の取り下げは、他の要求や木の需要が残る生成を止めない。取り下げた要求は、共有の祖先の hook が戻るのを待たずにその時点で終わる。
- **Ready の成立点。** その個体の `OnStabled` が例外なく戻り、その時点で撤去の所有が無く、辞書のその名前の組であり、閉鎖されていない時に Ready に達する。`OnStabled` の中で祖先の撤去が自分を外した場合（自分の祖先を外す遷移を hook の中で出した形）は Ready に達しない。Ready の結果は外部の code を呼ぶ前に固定し、その後で `Ready` の通知と継続を走らせるので、通知や継続から同期に再入した操作は固定した結果を変えない。
- **要求の結果は `WhenReady` と同じ。** Ready に達したら、その直後に撤去が続く場合も要求は個体を返す。`SceneNotReadyException` は Ready に達しない事が確定した時だけである。
- **`IsClosing`。** その世代への新しい合流を受けない印で、`Remove`・親の撤去・保留・回収の予約の確定・取消の決定・閉鎖が同期に立てる。一方向で、立った後の同じ名前の Add は次の世代を作る。

### 需要と取り下げ

- 生成の需要は、Ready の前の世代にだけ意味がある。Ready の後の個体は、撤去の権限（Remove・親の撤去・閉鎖）でしか終わらない。
- ある世代の需要は、その世代を閉包（対象、受理で解決した祖先の列、それらの `NecessaryAlways` / `IncrementalAlways` の子孫）に含む、未決着の外部の要求の数である。取り下げ・拒否・失敗で決着した要求は閉包の全部から外れる。成功で決着した要求は、閉包の中でまだ Ready の前の世代への需要を、その世代が Ready に達するか終わるまで保つ（`NecessaryAlways` の子へ直接出した要求が成功しても、親が途中で止まらない）。`IncrementalAlways` の子は、親が生きていて撤去に進んでいない間は需要を持つ。
- **締切は `NecessaryAlways` の群ごと。** 群は、根（親の無い世代か、`NecessaryAlways` でない世代）とその `NecessaryAlways` の子孫の集まりで、根の Unity ロードの開始で群の全部が締切を越える。需要が 0 になった世代は、締切の前なら取消の掃除で終わり（`Withdrawn`）、後なら Ready まで進めてから Framework が撤去する。撤去の開始までに新しい需要が来れば撤去しない。
- 判定は internal の `SceneDemandPolicy` の表に切り出し、状態の持ち主と適用は Director である。Game が需要を数えたり手放したりする口は無い。

### 失敗と撤去

- **Ready の前の失敗。** 個体の手順が例外を投げたら、その個体を求める要求の全員が `SceneNotReadyException`（`Failed`、元の例外）を受け、個体は回収される。`NecessaryAlways` の子の失敗は親の失敗で、親の部分木は `ParentRemoved` で外れる。他の要求の需要が残る祖先と、Ready に達した祖先は残す。`IncrementalAlways` / `OnDemand` の子の失敗は親に作用しない。`OnStabled` の例外の後に個体が Stable のまま残る事はもう無い。
- **失敗の 3 分類。** 撤去の中の失敗は次の 3 つに分け、どの撤去の経路（新しい `Remove`・旧い Unload・親の撤去・保留の消費・取消の掃除・生成の失敗の回収）でも同じ規則で扱う。
  - **片付けの code の例外（Game の code）。** `OnPreUnLoaded`・`OnAfterUnLoaded`、UIView の ViewOut、取消の callback（`CancellationTokenSource.Cancel` の中で投げる Game の callback）、Game が override する `SceneBase.Dispose(bool)` の例外は、Director のログに例外ごとに 1 回（identity・`Sequence`・どの片付けか）出し、撤去を止めない。投げた個体も兄弟・祖先・子孫も、Framework の資源の解放と終端まで進み、終わりの理由は変えない。`Remove` と旧い Unload は正常に戻る。投げた片付けの残りは実行されないので、その Scene が自前で確保した物は漏れうる。終わりは利用者の独自の資源が全部解放された証明ではない。
  - **実体の解放の失敗（Framework の資源）。** Unity の Scene の unload か `IAssetManagement.ReleaseScene` が投げた個体は、次の相から外れて `ReleaseFailed` で終わる（`WhenEnded` が完了し、`HasReachedReady` は保ち、`Failure` に元の例外）。`Removed` の通知は出さない。名前は隔離され（辞書に残る）、同じ名前の Add は世代を作らず `Rejected(ReleaseFailed)`、通過を待っていた世代は `CleanupFailure` 付きの `SceneNotReadyException` で終わる。兄弟と祖先は終わりまで進む。部分木は世代の参照の鎖で数えるので、隔離した個体は作り直した親の部分木に入らない。自動の再試行と、隔離を解く手段は無い。隔離した名前は Director の閉鎖と、その後の `ReleaseAll`（§5.8）で片付く。
  - **Director の閉鎖。** 下の「閉鎖」。
- **部分木の結果。** `Remove` の結果は個体の `SceneEnd` とは別に、閉じた世代に結ばれる。その世代の部分木で解放に失敗した個体の集合（閉じ始めの時点で既に隔離されていた個体を含む）が空でなければ、`Remove` は `SceneReleaseFailedException` で失敗する。結果は、部分木の全部の member が終わり、それらを外す撤去の相が全部終わった時に確定する。ある相で自分が `ReleaseFailed` で終わった後に次の相で子孫の解放が失敗する場合も、確定の前に集合へ入る。同じ世代への `Remove` は、何度・いつ（drain の途中の合流、終わりの後、祖先の撤去に引き取られた後）await しても確定を待ち、同じ集合を得る。隔離した個体への `Remove` が即座に失敗するのは確定の後だけである。祖先の撤去の結果は、その部分木の全部の失敗を持つ。作り直した次の世代には伝わらない。
- **Remove の正常な戻りは、その個体と、閉じ始めの時点の部分木の全部が正常に終わった事を表す。** 正常な撤去では、終わりの時に Scene が所有する資源の解放は済んでいる。部分木に解放の失敗が 1 つでもあれば正常に戻らない。
- **保留の消費は個体の Ready。** 締切の後のロード中の個体への撤去は保留になり、その個体の Ready の直後に Director が撤去を始める。どの Add が作用したかに依らないので、祖先として作られた個体と `IncrementalAlways` / `NecessaryAlways` の子の保留も消費される。ただし群の根と一緒に作られた `NecessaryAlways` の子は、自分が Ready に達しても群の根が Ready に達するか終わるまで撤去を遅らせる。

### 親子と service

- **service の公開。** 個体が Stable に着いてから撤去が始まるまで、`TryGetService<T>` が `SceneBase` を T として返す。撤去の開始で個体は `SceneBase` への参照を外す。`WaitService<T>` は公開を待ち、公開されずに撤去・失敗・閉鎖が始まれば `SceneServiceUnavailableException`、型が違えば `InvalidCastException` を投げる。
- **service の公開、個体の Ready、Game の準備を分ける。** `OnDemand` の子は、親が Stable に着いた後に hook の中で親の `WaitService` を待ってよい。`NecessaryAlways` の子の手順は親の `OnLoaded` より前に終わるので、`NecessaryAlways` の子の hook の中で親の公開や Ready を待つと止まる。hook から戻った後の継続で待つ（`PlayerScene` の形）。
- **`AddChild`。** 受理の時に親か祖先（祖先の鎖の全部）が撤去・取消に進んでいれば `Rejected(ParentLeaving)`、祖先に隔離した個体があれば `Rejected(ReleaseFailed)`、親が終わっていれば `Rejected(ParentEnded)`。受理の後、子の登録の前に親が撤去を始めたら、子を作らずに `SceneNotReadyException(ParentRemoved)` で終わる。親が Active でない時に受理した子の生成は、親の `OnStabled` が戻るまで待つ（名前だけの Add の祖先の自動生成と同じ順）。親の名前で引き直さないので、同じ名前の次の世代の親へは届かない。
- **hook の中からの要求。** 出してよいが、次の完了は await しない。どれも止まり、Framework は停止を検出しない。
  - 自分の個体の Ready に依存する完了（自分の子孫の要求の Ready、`NecessaryAlways` の子から見た親の Ready・公開）。
  - 自分がまだ Active でない hook（`OnPreLoaded` / `OnLoaded`）からの、自分か祖先の撤去の完了。新しい `Remove` も旧い `UnloadScene` / `SwitchScene` も同じ（親の撤去はロード中の子孫を待つ）。
  - どの子孫の片付けの code（`OnPreUnLoaded`・`OnAfterUnLoaded`・ViewOut・`Dispose(bool)`）からの、閉じている祖先の撤去の完了（祖先の撤去がその片付けの完了を待つ）。

  **`OnStabled` の中でも、その hook が戻るまで進めない撤去は待たない。** `Stable` に着いた時点では、親がまだ子の `OnStabled` の戻りを待っていることがある。

  | `OnStabled` で待つ操作 | 結果と理由 |
  |---|---|
  | 親 P の初回ロードで P が `NecessaryAlways` の子 N を待つ間に、N が `Remove(P)` を待つ | 止まる。締切を越えた P の撤去は P の Ready まで保留される |
  | 同じ初回ロードで N がさらに `NecessaryAlways` の子 M を待つ間に、M が `Remove(N)` を待つ | 止まる。N は M の戻りを待つ。必須の子 N の撤去には群の根 P の Ready 待ちもある |
  | Ready 済みの親 P の撤去が進行中に、`OnDemand` の子が Active に達して `Remove(P)` を待つ | 子の Ready 待ちは生じない。P の撤去はその子を Active で引き取れる（`SceneTreeClosureTests.LateActiveChild_StabledAwaitsParentRemoval_Converges`） |

  保留になる場合は hook から要求だけを出して戻り、完了は hook の外で待つ。`IsClosing` は保留中にも立つので、撤去が子を引き取れるかをこの値だけでは判断できない。診断には `osm.scenes` の `admittedRequests`・`parentReclaim`・`closing`・`subtreeRemaining`（§5.12）を使う。

### 木を閉じる

親の個体の 1 回の `Remove` は、その個体の部分木（受理済みの要求とロード中の子孫を含む）を閉じ、全部が終わってから戻る。旧い Unload と保留の消費・回収の予約・取消の決定による撤去も、同じ規則で部分木を閉じる。

- **閉じ始めの部分木。** 個体の `IsClosing` が立つ同期の区間で、外部の code（購読者の callback、UniTask の継続、取消の callback、Game の hook）を呼ぶ前に、部分木を確定する。部分木は、登録済みか未登録かに依らず、受理した親の参照（`AddChild` と名前だけの Add の両方）か受理の時の祖先の列でその個体を祖先に持つ世代の全部である。未登録の世代と世代を持たない要求は、この区間で `ParentRemoved` に決着する。部分木の各 member の状態の遷移（ロード中 → Active → 終わり）は、その世代を member に持つ全部の閉じている祖先に届く。
- **順。** (i) 部分木のロード中の世代が全部 Active か終わりになるまで待つ（drain）。締切の前の群は取消の掃除で終わり、締切の後の世代は Unity のロードと `OnLoaded` を経て Active に入る。待ちは終わりと Active への到達の通知で数を減らし、frame の照合と timeout を使わない。(ii) 部分木の Active な世代のうち別の撤去が持たない物を、1 回の 3 相（§5.8）で外す。(iii) 閉じ始めの時点で別の撤去（その世代自身の `Remove`、取消の掃除、生成の失敗の回収）が持っていた世代は、その終わりを待つ。(iv) 個体自身の相。
- **閉じ始めの時点でロード中だった世代は Ready に達しない。** Active に入った所で親の撤去に外され、`ParentRemoved` で終わり、新しい入口の要求は `SceneNotReadyException(ParentRemoved)` を受ける。Active な世代は `OnStabled` の戻りを待たずに外す。保留・回収の予約が立っていた世代も、Ready の後の消費を待たずに同じ撤去で 1 回だけ外れる。
- **3 相の保証の範囲。** (ii) で一緒に外す世代の中では、全部の ViewOut・PreUnload がどの Unity の Scene の unload よりも先に走る（遅れて Active になった世代を含む）。(iii) の世代はその撤去の順で外れ、(ii) の 3 相との前後は保証しない。親の Unity の Scene と service の object は (iv) まで生きている。
- **閉じている部分木には世代を作らない。** 新しい `Add` / `AddChild`、旧い `AddScene` / `BeginAdd`、遷移の中の Add、内部の生成（`NecessaryAlways` / `IncrementalAlways` の子、祖先の自動生成）のどれも、受理と結ぶ時の両方で祖先の鎖の全部（段数の上限なし）を見て、閉じ始めた世代の下には結ばない。名前だけの Add は、定義の祖先の各名前を最新の世代で解決し、その中に閉じ始めて終わっていない世代があれば同期に拒む（新しい入口は `Rejected(ParentLeaving)`、旧い入口は世代を作らずに失敗したタスクの `InvalidOperationException`）。隔離した世代があれば `Rejected(ReleaseFailed)`。祖先が終わった後の名前だけの Add は祖先を作る。対象の名前そのものの世代だけが閉じ始めている時は、次の世代を作る（上の「個体の節目と Ready」の `IsClosing`）。
- **同じ名前の次の世代。** 閉じ始めた世代の名前への Add は、旧い世代が正常に終わって辞書から外れた後にだけ、次の世代を登録してロードする（旧い世代の名前を key にした資源の解放の後）。旧い世代の撤去の完了は次の世代の要求を待たない。旧い世代の通過は終わりの通知で待ち、旧い世代が `ReleaseFailed` で終われば次の世代は `CleanupFailure` 付きで `Failed` になる。明示の Add で次の世代 P' が受理された後は、名前だけの Add は P' に結ばれ、P' の `OnStabled` の後に作られる。Framework は旧い枝と新しい枝の発行元を区別しないので、旧い発行元の完全な遮断は親の個体を指す `AddChild` で行う。
- **合流と所有。** 部分木の 1 つの世代を終わりまで進める撤去は、どの時点でも 1 つである。閉じている部分木の子への新しい `Remove` と、親の撤去が所有を取った子への旧い Unload は、その撤去に合流してその子の終わりで戻る。所有の無い閉じた子への旧い Unload は即時に戻る。待つ側は撤去の完了や辞書からの除去ではなく、世代の終わりだけを待つ。終わった世代には誰も触らない。
- **`Remove` の待ちの取消。** `ct` を取り消すと待ち手は `OperationCanceledException` を受け、drain と撤去は続く。
- **有限性。** 外部の処理（Game の hook、Unity と Content の I/O、`ILoadingDisplay`）が有限の時間で戻るか投げる前提で、部分木は閉じ始めの時点で有限で以後増えず、各世代は有限の時間で Active か終わりに着き、3 相と個体自身の相は有限なので、`Remove` は有限の時間で戻る。祖先が保留を経ずに部分木の撤去を進めているときは、子孫が後から Active に達しても、その `OnStabled` の戻りを待たずに外す。祖先の撤去が祖先自身の Ready まで保留され、祖先が必須の子孫の `OnStabled` の戻りを待っているときに、その hook から祖先の撤去を待つと、上の「hook の中からの要求」の循環待ちに当たる。同じ名前の旧い世代の撤去と次の世代の生成は互いを待たない。保証するのはこれらの経路だけで、前提が破れた時（hook が戻らない）と、上の「hook の中からの要求」で await しないとした完了は止まる。止まった drain は `osm.scenes` の `closing`・`subtreeRemaining`・`parentReclaim`・`reserved` と各個体の段で、どの個体が閉じ始めていて部分木に何が残っているかを読める。打ち切りの timeout は持たない（止まった hook の Scene を正常に終えたと偽るか、閉じたまま残すかのどちらかになるため）。

### 閉鎖

- Dispose は最初に一度だけ閉鎖を固定し、辞書を空にする前に `Closed` を知らせる。以後の Add / Remove は拒否する（新しい入口は `Rejected(DirectorClosed)` で await は `ObjectDisposedException`、旧い入口は失敗したタスク、追跡付きは失敗した Request と null の Target）。`Closed` の購読者の例外は記録して隔離し、解体を最後まで行う。二度目の Dispose は何もしない。
- 進行中の要求は、有限の待ちを抜けた所で `ObjectDisposedException` で終わる。drain の途中の閉鎖では、`Remove` の await は `ObjectDisposedException`、終わっていない部分木の個体は `DirectorClosed` で終わり、`Removed` の通知は出さない。解放の失敗の後に閉鎖が来た時も、終わっていない `Remove` の await は `ObjectDisposedException`（閉鎖が優先）で、既に `ReleaseFailed` で終わった個体の `WhenEnded` は変えない。Ready に固定済みの要求の結果は変えない。終わっていない個体は `DirectorClosed` で終わる。`DirectorClosed` は資源の解放でも次の切替の許可でもない。実資源の解放は解体の後の `ReleaseAll`（§5.8）が持つ。Dispose は要求の復帰を待たず、始まった利用者コードの内部・物理 I/O の強制中断は保証しない。

### 旧い入口との関係

SceneDirector の閉鎖後に AssetManagement まで戻ってきたロードについては、[13 章の Shutdown をまたぐロード](13-resource-system.md#shutdown-をまたぐロード) を参照。

1 つの個体が持つ規則は 1 つで、入口は要求の戻り方だけを変える。

- 旧い `AddScene` は今までどおり Stable の後の後処理（`afterOnLoadedTask`・Hide）の後に戻り、保留で撤去が始まったらその終わりまで待つ。旧い `UnloadScene` / `BeginUnload` は、ロード中の相手で即時に戻る（窓の中は取消を頼み、外は保留を立てる）。Active な相手への旧い Unload（`SwitchScene` の旧い側を含む）は、新しい `Remove` と同じく部分木の drain の後に戻る（例外の型は変えない）。撤去中・隔離の名前への旧い Unload は即時に戻る。これは正常な終わりの報告ではない。
- 旧い Add の token は、対象の群の締切の後は無視される。合流者の token は締切の前なら、その合流者の需要の取り下げとして効く。先発の取消で合流者に `OperationCanceledException` が返る事はもう無く、合流者は個体の結果に従う。
- 名前だけの Add の祖先が閉じ始めていた時、旧い入口は世代を作らずに失敗したタスクの `InvalidOperationException`、新しい入口は `Rejected(ParentLeaving)` になる（受理の時点で決まる）。受理の後に親の撤去が閉じ始めた子への旧い `AddScene` は、子が締切の前の群の取消として終わる時（窓の中の取消。旧い入口の取消の規則と同じ）も、締切の後に Active に入った所で親の撤去に外される時も、正常に戻る。新しい入口はどちらも `SceneNotReadyException(ParentRemoved)`。Ready の前に祖先が自分の段で取消の例外を投げた場合、旧い Add は回収の後に正常に戻り、後処理へ進まない。
- 撤去の中の片付けの code の例外で、旧い Unload は失敗せず、個体は終わる。実体の解放の失敗では、旧い Unload は元の例外を（ラップせずに）投げる。旧い `ISceneLifetime.Ended` の 3 値には解放の失敗に当たる値が無いので、解放の失敗では完了しない。解放の失敗で残った名前への旧い `AddScene` は保存した例外で失敗する。
- **`ISceneOperations`**（`BeginAdd` / `BeginUnload` / `Closed`）は追跡付きの旧い入口で、`SceneOperation`（`Identity`、`Request`、`Target`）を返す。`Target` は作用した個体（登録の前に終われば null）、`Request` は旧い `AddScene` / `UnloadScene` と同じ成否で、どちらも何度でも待てる。`BeginUnload` は表示を待つより前に相手の個体を固定し、表示の間に同じ名前の次の個体へ入れ替わっていれば次の個体には触れない。`SceneDirectorStreamingBackend` と SampleGame の製品の code は使っていない（呼び手は Framework の test だけ）。
- `ISceneLifetime.Ended` の 3 値（`Removed` / `CancelCleanedUp` / `DirectorClosed`）は掃除の経路で決まる。`SceneEndReason` との対応は `ISceneInstance` の XML コメントにある。

### 確かめていること

`OneStarMaker.Tests.SceneSystem` の `SceneTreeClosureTests`・`SceneRemovalFailureTests`・`SubtreeDrainTests`・`SceneInstanceContractTests`・`SceneDemandTests`・`SceneDemandPolicyTests`・`SceneFailureReclaimTests`・`SceneRemovedLoadFailureTests`・`SceneLegacyCompatTests`・`SceneBoundChildTests`・`SceneEventIdentityTests`・`SceneOperationTests`・`SceneOperationBoundaryTests`・`SceneDirectorTransitionTests`、遷移の層の `SceneTransitionsTests`・`SceneTransitionsBoundaryTests`・`ReadyFirstTransitionTests`（§5.5。SampleGame の `SceneFlowTests` が画面の切替の受付を見る）と、`OneStarMaker.Tests.Streaming` の `SceneStreamingBackendTests`・`DistanceSeasonIntegrationTests`・`DistanceBranchClosureTests`・`SessionSeasonControllerTests`・`MajorEventDriverTests`（距離セル・companion・major Event と季節の切替。[§21](21-scene-streaming.md) の「シーンツリー構成」）。判定では、受け入れ条件ごとに誤りを 1 つだけ製品の code に入れた patch を、名指しの test がそれぞれ赤で検出した（PR #285・#293・#302・#306・#312・#308）。ロード中の個体の `OnStabled` の中から自分か祖先を外す遷移を出し、その後で同じ `OnStabled` が投げる順も、撤去と遷移が終わる（`SceneTransitionsTests.Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal`、旧い `SwitchScene` は `SceneDirectorTransitionTests.SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns`。PR #312 の修正の上で）。

### 扱っていない経路

- SampleGame の Scene の発行元は新しい入口を使う: 季節の枝（季節・源流・距離のセル・companion・major Event。親の個体を指す `AddChild` と個体の `Remove`。[§21](21-scene-streaming.md) の「シーンツリー構成」）、ダイアログの開閉（`HpGaugeScene` の `AddChild`、`ConfirmDialogScene` の `Remove(Self)`）、`PlayerScene` の `WaitService`。画面の切替（`SceneFlow`・`TitleScene`・`HomeScene`・`ResultScene`）は遷移の層（§5.5）を使い、外す Scene を自分か自分の祖先の個体で指す。旧い入口に残るのは、Editor の検証 probe（`SampleGameUnitPlayProbe`）の具象の `AddScene`、test である。`InGameUI`・`ResultScene`・`MajorEventStartBinder` は親の service を `GetLoadedScene` で引く（発行元ではない）。`ISceneController` / `ISceneOperations` に `[Obsolete]` は付けていない。
- 遷移の結果は遷移の層の `SceneTransitionResult` で読む（§5.5）。重なった遷移の待ち合わせ（拒否でなく待つ）は無い。個体の Ready は Update の活性化・入力・描画の開始を意味しない。
- 解放の失敗からの回復（再試行、隔離した名前を解く手段）は無い。`NecessaryAlways` の子の解放が失敗すると、その名前の隔離で親の名前の次の世代の生成も `Failed` になる（親の名前を作り直せるのは、失敗した子が `OnDemand` の時だけ）。
- 外部の独自 backend と全プラットフォームは確かめていない。
