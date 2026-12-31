# 5. シーン管理

> [ARCHITECTURE.md](../../ARCHITECTURE.md) に戻る

---

## 5.1 設計方針

シーンは**親子階層のツリー構造**で定義され、`SceneDirector` が一元管理する。
寿命の規則（いつ始め、いつ閉じ、いつ終わるか）は、Unity に依存しない中核 `SceneKernel` が 1 か所で持つ。`SceneDirector` は公開の入口で、中核の答えを写す。

ディスク上のフォルダも Scene 親子に揃え、必要なアセット（Scene / Texture / Mesh 等）はそのツリー配下に同居させる。配置ルールは [27-folder-structure.md](27-folder-structure.md)（軸 B）を参照。

```
Kernel/                         … 寿命の中核。Unity・UniTask に依存せず、1 thread で動く（.NET だけで総当たりに検査する）
KernelHost/SceneKernelHost.cs   … 中核の入口と出口。公開の要求を中核の入力に直し、中核が出した効果を下の 3 つへ配る
KernelHost/SceneStageRunner.cs  … 段の実行（factory・hook・Unity の Scene の I/O・UI・asset の返却）。寿命の判断を持たない
KernelHost/ISceneBodySource.cs  … Scene の実体を読む口 ISceneBodySource と、読めた実体 ISceneBody（§5.9）
KernelHost/UnitySceneBodySource.cs … 供給元を選んで Unity の Scene を読み、読んだ所へ返す（Addressables・Content Directory・Editor の複製・既に開いている Scene）
KernelHost/SceneProjection.cs   … 効果を公開の事実へ写す（個体・要求・撤去の結果、通知、SceneState、途中の数）
KernelHost/SceneNode.cs         … 個体 1 つに付く Unity の側の物（SceneBase・読めた実体・root の一覧・段ごとの最初の例外と最後の例外）
SceneDirector.cs                … 組み立て, Dispose, ISceneQuery, ISceneVolumeQuery
SceneDirector.Instances.cs      … IScenes（Add / AddChild / Remove / Find）と、個体を運ぶ通知（§5.14）
SceneDirector.Operations.cs     … 内部の数の読み口（終わっていない個体、決着していない要求と撤去、戻っていない段）
SceneDirector.DebugSnapshot.cs  … 診断の写し（§5.12）
Transitions/SceneTransitions.cs … 遷移の層（Switch / GoBack / 履歴 / 表示。§5.5）
```

`Kernel/` と `KernelHost/` を分けるのは、依存の向きが違うためである。`KernelHost/` は `SceneDirector` の partial にしない（private な状態に触れられると、寿命の判断が中核の外へ戻る）。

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

※ Initializing → PreUnloading も有効（ViewIn の途中の撤去、入場に失敗した後の片付け）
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
    Initializing,        // 自身の OnLoaded が戻った後。UIView の ViewIn 実行中
    LoadCanceled,        // OnLoaded が戻る前に閉じた（撤去・取り下げ・失敗のどれでも）
    Stable,              // 安定状態（Active）。service を公開した。ユーザー操作を受け付けられる唯一の状態
    PreUnloading,        // OnPreUnLoad 実行中（ViewOut + リソース解放準備）
    PreUnloaded,         // OnPreUnLoad 完了
    Unloading,           // Unity Scene アンロード中
    Unloaded,            // Unity Scene アンロード完了
    AfterUnloading,      // OnAfterUnLoad 実行中（最終クリーンアップ）
}
```

### 状態は写しである

寿命の判断は `SceneState` を読まない。中核は個体がどの段まで入ったかを自分で持ち、段を 1 つ進めるたびに、対応する `SceneState` を書き出す。`SceneState` を読むのは次の照会だけである。

| 照会 | 使用する状態範囲 | 意味 |
|---|---|---|
| `IsSceneLoaded` / `GetLoadedScene` | `PreUnloading` より前で、`LoadCanceled` でない | `SceneBase` が在り、片付けがまだ始まっていない。撤去を受理しただけ（`IsClosing`）では断らない |
| `IsSceneStable` | `== Stable` | Active に着いていて、片付けがまだ始まっていない |
| `HasSceneInTransition`（internal） | `!= Stable`、または閉じている | `SceneBase` が在る個体のうち途中の物が居る（Update の活性化の gate が読む） |

閉じた個体は、入った段の出口だけを逆順に通る。だから `OnLoaded` が戻る前に閉じた個体は `LoadCanceled → AfterUnloading`、戻った後に閉じた個体は `PreUnloading` からの列を通る。

### 状態遷移のオーナーシップ

**SceneState の変更は SceneLifecycleManager のみが行う。SceneDirector や SceneBase が直接書き換えてはならない。** 製品の code で `TransitionTo` を呼ぶのは、中核の効果を写す `SceneProjection` の 1 か所だけである。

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
| `OnPreLoadedImpl(ct)` | PreLoading → PreLoaded | **あり**（個体が閉じると取り消される。Director の閉鎖では取り消されない。§5.14 の「閉鎖」） | 事前リソースの準備 |
| `OnInitialize()` | (WaitLoadChildScene 内。`OnLoadedImpl` の前) | なし | MonoBehaviour の参照取得、Initialize メソッド呼び出し |
| `OnLoadedImpl(ct)` | (WaitLoadChildScene 内) | 引数はあるが取り消されない | Addressable アセットのロード等 |
| `OnStabledImpl()` | Stable の後 | なし | Active になった後の開始処理。戻ると Ready（§5.14） |
| `OnPreUnLoadedImpl()` | PreUnloading → PreUnloaded | **なし（非キャンセル）** | リソース解放の準備 |
| `OnAfterUnLoadedImpl()` | Unloaded → AfterUnloading | **なし（非キャンセル）** | 最終クリーンアップ |

アンロードは一度開始したら必ず完了する。途中キャンセルは許可しない。

**呼ばれる hook の対。** 片付けの hook は、対になる入口に入った個体にだけ呼ばれる。

| 片付け | 呼ばれる条件 |
|---|---|
| `ViewOut` | 入場（`ViewIn`）を始めた画面 |
| `OnPreUnLoadedImpl()` | `OnInitialize` が済み、`OnLoadedImpl` が例外を投げなかった（`OnInitialize` の途中で個体が閉じ、`OnLoadedImpl` を呼ばなかった時も呼ぶ） |
| Unity の Scene の unload | Unity の Scene を読めた |
| `OnAfterUnLoadedImpl()` | `OnPreLoadedImpl` を始めた（失敗・取消を含む） |
| Scene 所有の asset の返却と `Dispose` | factory を始めた |

PreLoad で確保した物は `OnAfterUnLoadedImpl`（または `Dispose`）で返す。

**Scene 所有の asset のロードと破棄。** `LoadSceneScopedAssetAsync`・`LoadAttachedAssetAsync` は、`SceneBase` が破棄された後なら、始めずに `OperationCanceledException` を投げる。待っている間に破棄されていれば、受け取った handle を 1 つ返してから `OperationCanceledException` を投げる。`OnStabledImpl` は撤去の途中でも走っていてよい（撤去は戻りを待たない）ので、ここで守らないと、次の世代の資源として残る。`Assets` と `SceneAssetOwner` を直接使うロードは、この入口を通らないので守れない。

### 禁止事項: ライフサイクルフック内から SceneDirector を直接呼ばない

```csharp
// ✗ やってはいけない: 片付けの hook の中で、具象の SceneDirector へ出した要求の完了を待つ
protected override async UniTask OnPreUnLoadedImpl()
{
    await sceneDirector.Add("Loading");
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

表示を始めた（`Show` を呼んだ）遷移は、`Show` が戻ったか投げたかに依らず、終わる前に `Hide` を 1 回だけ試みる（`Hide` は `Show` が呼ばれていなければ何もしない契約）。本体（`Show`・撤去・生成）が投げて `Hide` も投げた時は本体の元の例外を返し、`Hide` の例外は 1 回ログする。本体が成功して `Hide` だけが投げた時は `Hide` の例外を返す（結果の `DisplayFailure`）。表示を出すのは遷移だけで、単独の Add / Remove に表示の引数は無い。表示つきで 1 つ出すには `Transitions.Switch(null, to)` を使う。保証するのは試みた事と失敗を観測できる事で、表示が消えた事ではない。前提は `Show` / `Hide` が有限の時間で戻るか投げる事。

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

`sceneVariant` は起動時に一度解決した Scene payload Variant。null は `ArgumentNullException`、空文字は正当な Production 値。公開 setter/getter は持たない。`UnitySceneBodySource` は常にこの値を `IAssetManagement.LoadSceneAsync` へ渡す。`FindPayload` と AssetManagement の「要求 Variant が無ければ空 Variant」fallback は変えない。実行中の切替口は無い。解決手順は [§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set)。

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
- **重なった遷移は拒否する。** 進行中の遷移がある間の新しい遷移は、同期に `Rejected(Busy)` で、Show も撤去も Add も履歴の変更も行わず、進行中の遷移の結果を変えない。待ち行列は持たない。
- **途中で外された行き先は到着にならない。** 遷移の途中で行き先の個体か祖先が外されると、結果は段 AddTo の `Failed`（例外は null）で、履歴に積まない。
- **到着は祖先の Ready を含む。** `NecessaryAlways` の子を名前で出すと、子が親より先に Ready に達しうる。親がその後で失敗すると子も閉じるので、遷移は Ready の前だった祖先の Ready も待ち、達しなければ段 AddTo で失敗する（例外はその祖先の `SceneEnd.Failure`）。
- **hook から遷移の Result を待たない。** 遷移の Result は出す名前の個体と、その Ready の前の祖先の全部の Ready に依る。その個体や祖先の hook（`OnLoaded`・`OnStabled`）の中で、自分を出している遷移の Result を await すると止まる（遷移は Ready を待ち、Ready は hook の戻りを待つ）。§5.14 の「自分の個体の Ready に依存する完了は await しない」の 1 例である。hook は同期の仕事だけをして戻り、続きは継続で待つ。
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

## 5.6 ISceneQuery（Scene DI の注入経路）

シーンツリーは「シーン版 DI コンテナ」として機能する。親シーンがサービス（データ、リソース）を提供し、子シーンはツリーの正規パスを辿って取得する。

```
ISceneQuery（読み取り専用）
  ↑ implements
SceneDirector ─── 操作 API（IScenes の Add / Remove）は ISceneQuery に公開しない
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
| SceneDirector implements ISceneQuery | 実装 | `SceneBase` を持つ個体の写しから答える |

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
| 子は親（または祖先）のみ参照する | ツリーの依存方向を守る。子→親は安全（下の「子が前提にしてよい事」） |
| 兄弟の直接参照は避ける | 兄弟のロード順は保証されない。必要なら共通の親にサービスを持たせる |
| ISceneQuery から Scene の出し入れは呼べない | 読み取り専用。要求は `Scenes`、遷移は `Transitions` から出す |

### 何を親に置くか — シーンツリーはスコープ木である

シーンツリーは**画面遷移の分類図ではなく、Ready 状態と寿命を共有するスコープの木**である。この区別が、親にサービス初期化を置いてよいかを決める。

そう扱える根拠は §5.5 の切り替え規則そのものにある。遷移（`Switch`）は指した個体だけを外して別の名前を出し、**親はアンロードしない**。親を明示的に降ろしたときだけ子孫も再帰的に降りる（§5.8 の「撤去の順」）。つまり親は「毎回まとめて生死する単位」ではなく、**枝にいるあいだ居残る共有スコープ**として振る舞う。

親にサービス初期化を置く設計は正しい。ただし条件が一つある。

> 親が初期化してよいのは、**その親のスコープに入る全ての子が必要とするもの**だけ。

役割分担はこうなる。

| 層 | 担うもの |
|---|---|
| 手動 DI（[03-di.md](03-di.md)） | インスタンスの配線・所有関係 |
| 親 Scene | そのサービスをいつ Initialize / Load して Ready にするか |
| 子 Scene | 親が Active で、service を公開している事を前提にしてよい（`OnDemand` の子。下の表） |

**子が前提にしてよい事は、子の種類で違う。** 親の Ready（`OnStabled` の戻り）は、どの子の hook の前にも保証しない。

| 子の種類 | 子の PreLoad を始める時点 | 子の hook の中で前提にしてよい事 |
|---|---|---|
| `OnDemand`（`Add` / `AddChild`） | 親が Active になった後 | 親が `Stable` で、`OnLoaded` を終え、service を公開している |
| `NecessaryAlways` / `IncrementalAlways` | 親が PreLoad を終えた後 | 親の PreLoad が済んでいる。Unity の Scene のロードからは、親の Unity の Scene も在る。親の `OnLoaded` は済んでいるとは限らない |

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
**残す前提:** シーンツリーは、`OnDemand` の子が始まる時に親の service が公開済みである事を保証するスコープ木であり、親はスコープ全体の初期化責務を持てる。

## 5.7 LoadType

| LoadType | 動作 | 用途 |
|---|---|---|
| `NecessaryAlways` | 親と一緒に作る。親は、この子が Ready になるのを待ってから自分の `OnLoaded` を呼ぶ。子の失敗は親の失敗 | HUD 等、親と同時に必要なもの |
| `IncrementalAlways` | 親と一緒に作る。親は、この子の PreLoad の完了だけを待つ。子の失敗は親に作用せず、ログに 1 回出る | バックグラウンドで先読みしたいもの |
| `OnDemand` | 明示的な要求（`IScenes.Add` / `AddChild`）の時だけロード | ポーズメニュー、リザルト等 |

LoadType は**親に対する引っ張り**専用である。距離で載せるかは LoadType の値を増やさず、現状は格子キーと `CellIdentity.Format` で決める（[§21](21-scene-streaming.md)）。到着は [§34 OnDemand の空間政策](34-ondemand-spatial-policy.md) が候補集合と体積で決める。Pause / Result のような明示の `Add` は、距離政策の候補に入っていない OnDemand である。

### 祖先のロード

深いシーンを `Add` すると、定義の祖先（ルート→…→直接の親）のうち今居ない物も作る。祖先にも、対象と同じ LoadType の規則が当たる（`NecessaryAlways` / `IncrementalAlways` の子は一緒に作り、`OnDemand` の子は作らない）。

始まる時点は、祖先も対象も自分の LoadType で決まる（§5.6 の表）。`OnDemand` なら、直接の親が Active になった後に PreLoad を始める。`NecessaryAlways` / `IncrementalAlways` なら、親が PreLoad を終えた後に始める。

例: `Session` 配下に `Always` [NecessaryAlways] と `Demand` / `OtherDemand` [OnDemand] があるとき、
`Add("Demand")` は `Session` と `Always` を Stable までロードし、その後で `Demand` をロードするが、`OtherDemand` はロードしない。

例: `Root → Mid` [NecessaryAlways] `→ Leaf` [OnDemand] のとき、
`Add("Leaf")` は `Root` / `Mid` / `Leaf` の3つすべて Stable になる。

## 5.8 キャンセルと撤去

ロードは、どの段に居ても止められる。`Remove`・親の撤去・最後の要求の取り下げ・失敗は、どれも同じ 1 つの事をする: 個体を閉じ、今走っている段の戻りを待ち、入った段の出口だけを逆順に通って終わらせる。残りの入口の hook は呼ばない。アンロードは常に非キャンセルで、`Remove` の `ct` は待ちをやめるだけである。

### ロード中の個体を閉じた時

| 閉じた時に走っている段 | 待つか | その後 |
|---|---|---|
| まだ始まっていない（親が Active になるのを待つ、同じ名前の旧い世代の終わりを待つ） | 待たない | hook を 1 つも呼ばずに終わる |
| `OnPreLoadedImpl` | `ct` を取り消して、戻りを待つ | `OnAfterUnLoadedImpl` → asset の返却 → `Dispose` |
| Unity の Scene のロード | 待つ（取り消さない） | 読めた Scene を unload し、上と同じ。`OnInitialize` と `OnLoadedImpl` は呼ばない |
| 必須の子の待ち | — | 子が先に片付き、Scene を unload し、上と同じ |
| `OnLoadedImpl` | 待つ（取り消さない） | `OnPreUnLoadedImpl` → unload → 上と同じ |
| `ViewIn` | 待たない | `ViewOut` → `OnPreUnLoadedImpl` → 上と同じ |
| `OnStabledImpl` | 待たない | 同上。Ready には達しない |

戻らない hook を持つ個体の片付けは、その hook が戻るまで進まない（待たないのは `ViewIn` と `OnStabledImpl` だけ）。

### `Remove` の結果

どの段でも `IsClosing` は呼び出しの中で立ち、await は部分木の全部とその個体の終わりまで待つ。

| 相手の個体 | `Remove` の動作 | その個体への要求の結果 |
|---|---|---|
| Ready の前 | その場で閉じる（上の表） | `NotReady`（終わりの理由は `Removed`。子孫は `ParentRemoved`） |
| Ready の後 | その場で閉じる | 決着済み。変わらない |
| `NecessaryAlways` の子で、必須の鎖の上に Ready の前の親が居る | 受理して覚え、その親が Ready に達した時か閉じた時に効く。`IsClosing` は受理の時に立つ | 効く前に Ready に達すれば `Ready` |
| 閉じている | 進んでいる片付けの終わりを待つ | — |
| 終わっている | 終わりの値をすぐ返す | — |

`NecessaryAlways` の子だけを遅らせるのは、親がその子の Ready を待っているためである。先に外すと、親は永久に Ready になれないか、失敗として巻き込まれる。全部の `Remove` がこの条件に当たらなければ、相手の片付けの hook が同期に戻る限り、撤去は 1 回の呼び出しの中で終わる。

Scene の phase と記録されたロード / アンロード要求の結末は telemetry として出力される。一部の例外出口では要求行が欠測し、行が無いことだけでは要求の有無や結果を判定できない。結末の語彙と欠測の条件は [Telemetry Contract v3](28-telemetry-contract-v3.md) を参照。

### 撤去の順

閉じた個体を**根**、同じ時に一緒に閉じた子孫を**仲間**と呼ぶ。

```
1. 仲間の全部の退場: ViewOut → OnPreUnLoaded（子が先、親が後。全 Unity Scene がまだ残っている → sibling 参照可能）
2. 仲間の全部の Unity Scene の unload
3. 仲間のそれぞれの後始末: OnAfterUnLoaded → Scene 所有の asset の返却 → Dispose → 名前の枠を空ける（子が終わってから親）
4. 根が 1〜3 を 1 人で行う（子孫が全部終わってから）
```

- **祖先の物は、子が全部終わるまで残る。** どの個体も、子の全部が終わる（`OnAfterUnLoaded` が戻り、asset を返し、`Dispose` した）まで、自分の `OnAfterUnLoaded` と asset の返却を始めない。根は、自分の退場も Unity の Scene の unload も、子孫の終わりの後である。だから子の片付けの hook は、撤去の前に得た親の参照と親の asset を使ってよい。service の公開は撤去の受理で終わるので、片付けの中で新しく `TryGetService` で引く事はできない。
- **代価。** 戻らない子が 1 つ居ると、その祖先の `OnAfterUnLoaded` は来ず、Scene 所有の asset も返らない。`OnAfterUnLoaded` が frame をまたぐ hook を木の複数の段が持つと、その分は直列になり、撤去の終わりと同じ名前の出し直しが遅くなる。
- **先に自分で閉じていた枝**（その枝自身の `Remove`・取り下げ・失敗）は、自分の根を持つ別の仲間である。親は、その枝の hook が静かになってから退場し、その枝の終わりの後に後始末をする。

`AssetManagement.ReleaseScene` は所有アセット解放専用で、backend Scene Unload は行わない（unload 済みが前提）。未 Unload の Scene に対して `ReleaseScene` を呼ぶと契約違反として例外になる。

`SceneDirector.Dispose`（Play 終了の Initializer.ReleaseAll から呼ばれる）は寿命の中核を閉じて SceneBase を破棄するだけで、
`AssetManagement.ReleaseScene` / Addressables Unload は呼ばない。実リソースの teardown は直後の
`AssetManagement.ReleaseAll()`（Shutdown 契約: Scene Unload なし・同期解放）に一元化する。

## 5.9 テスタビリティ

Unity の Scene の実体を読み・返す処理は、internal の 2 つの口に分かれている。供給元を足す・替える時に、Director・段の実行・`SceneNode` を変えない。test（`TestableSceneDirector`）は load・unload の method を override せず、偽の供給元を internal の constructor へ渡す。

```csharp
internal interface ISceneBodySource      // 読む所。個体も Director も知らず、状態を持たない
{
    UniTask<ISceneBody> Load(string identity, SceneResource resource, int priority);
}

internal interface ISceneBody            // 読めた実体 1 つ。返し方は自分が知る
{
    ContentLoadRecord? Record { get; }   // loader で読んだ時だけ
    GameObject[] GetRoots();
    UniTask Unload();
}
```

- **個体は、自分の load が返した実体だけを返す。** 解放のやり直しも同じ実体に対して行い、名前で引き直さない。既に開いていて引き取った Scene は、その Scene だけを外す（外で閉じられた後に同じ名前で開いた別の Scene には触れない）。
- **`Load` が例外で抜けたら、段の実行は `Unload` を呼ばない。** 取得の途中の失敗の後始末は、取得した側（loader と `AssetManagement`）が持つ。Scene を取得した後に失敗しうる処理は `Load` に書かず、実体を返してから `GetRoots` で行う。`GetRoots` の失敗（取消の例外を含む）は「読めた後の失敗」で、同じ実体が 1 回返され、要求は元の例外を受ける。供給元の中に unload を足すと、兄弟の片付けの順と、閉鎖の後に何も始めない約束を中核が守れなくなる。
- **閉鎖の後は `Unload` を始めない。** 直後の `AssetManagement.ReleaseAll` が台帳の印と token を片付け、Scene は Play の終了で Unity が解体する。台帳の外に返す物を持つ供給元を足す時は、閉鎖の時の返し方を自分で決める。
- **`Load` と `GetRoots` の間に `await` を足さない。** 供給元の load が同期に終わる時、次の段（`OnLoaded`）は frame を待たずに始まる。

```csharp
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

実体のロードと unload をいつ呼ぶかは中核が決める。個体が控える例外は、段ごとの最初の 1 件と最後の 1 件だけで、解放のやり直しが何度失敗しても増えない。読めなかった Scene の unload は呼ばない（読めた後の失敗では 1 回呼ぶ）。

内部の読み口（`internal` + `InternalsVisibleTo("OneStarMaker.Tests")`）は、配線が実際に持つ数を返す: 終わっていない個体（`LiveGenerationCount`）、決着していない要求（`OpenRequestCount`）、決着していない撤去（`OpenRemovalCount`）、戻っていない段（`OpenStageCount`）。個体の状態は `GetSceneState(string)`・`ContainsScene(string)`・`CaptureDebugSnapshot()`（§5.12）で読む。

寿命の規則そのものは、Unity を使わない .NET の検査（`tools/SceneKernelOfflineTests/`）が、小さい木の全部の順を総当たりで確かめる。Unity の側の test は、中核と `SceneDirector` に同じ台本を流して、公開の結果が一致する事を見る（`KernelComparisonTests`）。

## 5.10 並行アクセスの安全性

操作のキューは持たない。要求の受理は main thread で同期に行い、直列化は個体と遷移の規則が持つ。

- **Scene の出し入れ。** 同じ名前への並行した Add は同じ個体へ合流し、撤去中の名前への Add は旧い個体の終わりの後に次の世代を作る（§5.14）。呼び手が順に並べる必要は無い。
- **遷移。** 進行中の遷移がある間の新しい遷移は、待たせずに `Rejected(Busy)` で返す（§5.5）。「外してから出す」連鎖は `Transitions.Switch` が 1 回の操作で持つ。

## 5.11 Shared Context（シーン間データ受け渡し）

Scene を出す時に、型付き DTO をコンテキストとして渡す。Android の `Intent.putExtra()` や ASP.NET の `TempData` に相当する。
ScenePayload（アセット定義用）とは責務を分離し、専用の `SceneContext` クラスで実現する。

### API

```csharp
// 出す側: 型付きデータをセットして、要求か遷移の options に載せる
var ctx = new SceneContext();
ctx.Set(new InGameArgs(3, Difficulty.Hard));
Scenes.Add("InGame", ct, new SceneAddOptions { Context = ctx });
// 画面の切替なら:
Transitions.Switch(Self, "InGame", ct, new SceneTransitionOptions { Context = ctx });

// 遷移先: OnInitialize 以降（OnLoadedImpl など）で取得。OnPreLoadedImpl の中ではまだ null
protected override UniTask OnLoadedImpl(CancellationToken ct)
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
- コンテキストは `OnPreLoadedImpl` が正常に終わった後にセットされ、`OnInitialize` 以降で読める。`OnPreLoadedImpl` の中では、渡していても `null` である。渡した値で選ぶ asset は `OnLoadedImpl` で読む。
- コンテキストは要求が名指しした Scene だけにセットされる。親シーン・子シーンには渡らない。既にある個体へ合流した要求の値は使わない（個体を作った要求の値だけが効く）。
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
    Added,              // Stable 到達（service の公開）
    Removed,            // OnLoaded を終えた個体の終わり
    CancelCleanedUp,    // OnLoaded を終える前に閉じた個体の終わり
    Ready,              // 個体が Ready に達した（個体ごとに 1 回。§5.14）
}
```

### 発火ポイント

| タイミング | SceneEventType | 用途 |
|---|---|---|
| `SceneState` を書いた直後。`PreLoading`・`PreUnloading` は、対応する hook を呼ぶ前に出る。`AfterUnloading` は単独では出ない | `StateChanged` | 状態の変化 |
| 個体が `Stable` に着き、service を公開した時（`OnStabled` の前） | `Added` | 新シーンが Stable に到達 |
| `OnLoaded` を終えた個体が、片付けを全部終えた時（名前の枠を空けた後） | `Removed` | シーンが管理集合から除去 |
| `OnLoaded` を終える前に閉じた個体が、片付けを全部終えた時（同上） | `CancelCleanedUp` | ロードの途中で終わった |
| 個体の `OnStabled` が例外なく戻り、Ready が成立した時（結果の固定の後） | `Ready` | 個体の Ready |

`ReleaseFailed` と閉鎖で終わった個体は、`Removed` も `CancelCleanedUp` も出さない。`SceneBase` を作る前に閉じた個体と、factory が失敗した個体は、`StateChanged`・`Removed`・`CancelCleanedUp` を出さない。

`StateChanged(PreUnloading)` か `StateChanged(LoadCanceled)` は、どの個体でも Unity の Scene の unload の前に出る。`VfxSystem` はこれに依って Scene 所有の instance を壊すので、この順を変えない。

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

- **写す物:** 管理集合の Scene の id と各 `SceneState`、個体の連番（`instanceSeq`）、その個体を対象か祖先の列に持つ受理済みで未決着の要求の数（`admittedRequests`）、閉じ始め（`closing`。自分か祖先が閉じているか、遅らせた `Remove` を持つ）、閉じている個体の部分木の残り（`subtreeRemaining`。自分を含む）、解放の失敗による隔離（`releaseFailed`）、遅らせた `Remove` が効くのを待つ id の全集合（行の `pendingUnload`）、遷移の履歴（新しい順の `{from, to}`）、`CanGoBack`。閉じ始めと部分木の残りは、戻らない hook の診断に使う（§5.14）。`parentReclaim` と `reserved` は常に `false` である（親の撤去や需要の消失を「予約」して後で外す、という状態は無くなった。項目は足すだけで消さない約束なので残す）。語彙は `SceneEvent` と同じ（id は `SceneIdentify` と同じ文字列、状態は `SceneState`）。
- **観測は状態と寿命を変えない:** `SceneBase` を持つ個体の field を読むだけで、field に書かない、event を出さない、`SceneBase` の method・`GetLoadedScene`・`SceneResource` を呼ばない、履歴は列挙だけ。main thread で await を挟まずに読むので、1 回の写しは一つの時点の値で、操作の途中の状態（`PreLoading`、`LoadCanceled` など）はそのまま写る。要求された時だけ作り、継続して作らない（pull）。`OnSceneEvent` も購読しない。
- **存在の意味:** 写しに載るのは `SceneBase` を持つ個体で、factory が戻った時（PreLoad の前）から、名前の枠を空けた時（`Removed` / `CancelCleanedUp` の直前）まで。受理しただけで親や旧い世代を待つ個体は載らない。解放に失敗した個体は、やり直しが成功して名前が空くか、閉鎖まで残る。通知は状態を書いた後に出るので、通知の中で読んだ写しは、その通知の状態と同じか、それより先の状態である。`AfterUnloading` は単独の `StateChanged` を持たず `Removed` に載る。`CancelCleanedUp` は `LoadCanceled` の状態を載せて出る。event だけで写しの状態や所属を正確に再構成できることは確かめていない。Unity のロード済みの全 Scene とは別の集合である。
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

- **所有者。** `SessionSeasonController` が枝ごとに internal の `MajorEventDriver`（純 C#）を作り、枝の終了と `StopWorldOperations` で停止する。1 つの枝に同時に生きる major Event は最大 1 件。driver の状態は Idle → Loading（受理）→ Live（要求の Ready を観測）→ Ending（完了・失敗）→ Idle（要求の決着と、受理された個体の `WhenEnded` の両方を観測）。Loading の間に Event か祖先が外されて要求が `Removed`・`ParentRemoved` で終わるのは正常な終わりで、Error も Warning も出さない。
- **受理の優先順位。** 上から順に見て最初に当たった段で答える。(1) driver の停止 → `Rejected(Stopped)`。(2) 枝と Season の生存: 枝の操作中 `BranchBusy`、枝の Season の個体が終わった `SeasonNotLoaded`、その名前の最新の世代（`Find`）が枝の Season の個体と違う `SeasonReplaced`、`IsAvailable` でない（Ready の前か、撤去の開始後）`SeasonNotStable`。(3) driver の状態: Idle でない間、別 identity は `OtherEventActive`、同じ identity の Ending は `Ending`、Loading・Live は `AlreadyActive`。(4) 構造: active Season の直下でない・`OnDemand` でない・`StreamByDistance` は `NotSeasonChild` / `NotOnDemand` / `StreamByDistance`。段 2 を段 3 より先に見るのは、親が Event を生かせない状態で「動いている」と答えないため。拒否は Warning を 1 回出し、状態を遷移させない。Event の Add 中も Season は `IsAvailable` のまま（SceneDirector は親の状態を遷移させない）なので、親が健全な間の段 3 の答えは変わらない。
- **発行。** 受理・Loading の記録・`AddChild` の発行を 1 つの同期区間で行う。Event は枝の Season の個体を親に `AddChild` で出し、完了の通知先（`MajorEventCompletion`）を `SceneAddOptions.Context` で個体に渡す。受理で決まった個体は `SceneRequest.Instance` で同期に読める（名前で引いて捕捉しない）。状態は `AddChild` の前に立てる（`AddChild` の中で生成が同期に進み、完了の通知まで届きうる）。同期の拒否（`Instance` が null）は Error を 1 回出して Idle に戻る。完了の後は、その個体の参照で `Remove` を 1 回出す（名前で外さないので、同じ名前の次の枝の Event に触れない）。Season が閉じ始めた後の `AddChild` は Framework が拒否するので、旧い枝の要求は次の枝に Event を作らない。
- **枝の切替と停止。** `TearDownActiveBranchAsync` は driver を停止してから Season の個体の `Remove` を 1 回 await する。Event は Season の部分木に入るので、切替は Event がどの位相にあってもその終端を待ってから次の Season を Add する。Session の unload では Framework の親子の撤去が回収し、停止後の driver は完了の通知で撤去を発行しない。
- **祖先の unload との関係。** Session・`InGame` など祖先の unload では、Season とその部分木（ロード中の Event などを含む）は祖先と同時に閉じ、§5.8 の「撤去の順」で一緒に外れる。閉じた Season は `IsAvailable` でないので、要求は段 2 の `SeasonNotStable` で拒否され、Add しない（`SeasonMajorEventPlayTests` で観測）。閉じている Season の下への Add は Framework が受理の時点で拒むので、unload 中の親の下へ Event の世代は作られない。要求は物理の callback や frame の処理から届き、`OnSceneEvent` の同期の購読者からは要求しない。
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

同じ名前の Scene は、撤去と追加で別の個体（世代）に入れ替わる。名前だけで要求を追うと、待ちや通知の間に入れ替わった次の個体へ古い要求が作用しうる。そこで SceneDirector は、要求と個体を分けて扱う入口 `IScenes` を持つ。Scene を出し入れする入口はこれだけで、画面の切替（§5.5）もこの上に組む。

| 公開面 | 意味 |
|---|---|
| `IScenes.Add(identity, ct, options)` | 名前で Scene を出し `SceneRequest` を返す。祖先と `NecessaryAlways` / `IncrementalAlways` の子は木の定義から Framework が作る。同じ名前の個体が生きていて合流を閉じていなければ合流する。`ct` はこの要求の取り下げで、他の要求や木の需要が残れば生成は続く |
| `IScenes.AddChild(parent, identity, ct, options)` | 親の個体の下に直接の子を出す。親か祖先が閉じた後・親が終わった後は受理しない（`Rejected`） |
| `IScenes.Remove(scene, ct, options)` / `Remove(identity, ct, options)` | 個体を外し `SceneRemoval` を返す。撤去の権限は呼び出しの中で行使され、その時点の部分木（受理済みの要求とロード中の子孫を含む）が閉じる。await は部分木の全部とその個体が終わるまで待つ（下の「木を閉じる」）。`ct` は待ちをやめるだけで撤去を止めない。名前の形は呼び出しの時点の `Find` を外し、無ければ `Reason = None` を返す。`options`（`SceneRemoveOptions`）は撤去の span の水準（`TelemetryLevel`、既定は `Summary`）だけを持ち、その世代への最初の `Remove` の値が、その撤去の行と span に効く。後から来た別の値は効かない |
| `IScenes.RetryRelease(scene, ct)` | 解放に失敗して残った個体の片付けをやり直す。渡した個体とその子孫が対象で、終わった個体も渡せる。全部片付いて名前が空けば真、まだ残るか閉鎖なら偽（下の「解放の失敗のやり直し」）。この Director が作っていない個体は `ArgumentException` |
| `IScenes.Find(identity)` | その名前の最新の世代で終わっていない物（撤去中でもありうる）。無ければ null |
| `IScenes.Closed` / `Events` | Director の閉鎖（閉鎖の後も取消済みとして読める）と、個体を運ぶ通知（§5.12） |
| `ISceneInstance` | 1 つの個体。`Identity`、`Parent`、`Sequence`（観測用の連番。照合には参照を使う）、`HasReachedReady`、`IsClosing`、`IsAvailable`、`IsServicePublished`、`WhenReady`（bool、例外を投げない）、`WhenEnded`（`SceneEnd`、例外を投げない）、`TryGetService<T>` / `WaitService<T>`。撤去の権限・所有権・参照カウントは持たない |
| `SceneRequest` | 1 回の Add。`Instance`（受理で決まった個体。拒否なら null）と `Status`（`Pending` / `Ready` / `Withdrawn` / `NotReady` / `Rejected`）は同期に読める。`Outcome` は例外を投げない結果の値。await は Ready の個体を返すか、取り下げで `OperationCanceledException`、Ready に達しない確定で `SceneNotReadyException`、拒否で `SceneRequestRejectedException`、閉鎖で `ObjectDisposedException` を投げる |
| `SceneRemoval` | 1 回の Remove。await は `SceneEnd` を返す。部分木の中の実体の解放の失敗では `SceneReleaseFailedException`、閉鎖では `ObjectDisposedException` |
| `SceneEnd` / `SceneEndReason` | 個体の終わりの理由（`Removed`、`ParentRemoved`、`Withdrawn`、`Failed`、`DirectorClosed`、`ReleaseFailed`）、Ready に達していたか、`Failed` と `ReleaseFailed` の元の例外 |
| `SceneReleaseFailedException` | 部分木の中で実体の解放が失敗した Remove の結果。`End`（対象の終わり）、`Failed`（対象自身を含む、その世代の部分木で解放に失敗した全部の個体）、`InnerException`（最初の元の例外） |

- 要求と撤去の結果は値で持ち、faulted の UniTask を作らない（例外は利用者が await した時に作る）。だから await しなくても未観測例外は出ない。Director のログは、生成の失敗・実体の解放の失敗・片付けの code の例外・閉じた後に戻った失敗のどれも、例外ごとに 1 回で、要求や Remove ごとの追加のログは出さない。閉鎖の後は出さない。どちらの型も何度でも await できる。
- `IScenes` の操作と `SceneDirector.Dispose` は main thread で呼ぶ。`ct` の取消は別の thread からでもよく、main thread へ送ってから取り下げる。
- hook は別の thread で戻ってもよい。次の段は main thread で始まる。
- 終わった個体（`ISceneInstance`）の参照を持ち続けても、寿命の中核の個体は残らない。残るのは、終わりの値、部分木で解放に失敗した個体の一覧、`Parent` の参照だけである。
- 定義の木（`SceneResourceMap`）は、最初の要求の時に 1 回読む。その後に作り直しても読み直さない。
- **親の定義が循環していれば、`Add` は `InvalidOperationException` を同期に投げる。** message に、循環した identity が `A → B → A` の形で並ぶ。1 つの親の鎖に同じ identity が 2 度出る事を循環とし、object でなく identity で比べる。循環が 1 つでも在る間は、循環に入っていない名前への `Add` も拒む（壊れた定義の一部だけで動き出さない）。失敗は覚えないので、定義を直した後の `Add` は読み直して通る。
- 引数の誤り（null、存在しない名前、直接の子でない名前、この Director が作っていない個体）は、失敗した要求ではなく同期の `ArgumentException` になる。
- `SceneBase` には `Scenes`（`IScenes`）、`Self`、`ParentScene`、`Transitions`（`ISceneTransitions`。§5.5）が注入される。`SceneVolumes`（`ISceneVolumeQuery`）も注入される。空間政策の体積は寿命の操作と変わる理由が違うので `IScenes` に入れていない。表示（`ILoadingDisplay`）の引数は `IScenes` には無く、表示つきで出す時は `Transitions` を使う（§5.4）。Ready の後に続ける処理は、呼び手が要求の await の後に書く。
- **進捗。** `SceneAddOptions.Progress` は、個体を作った要求の値だけが使われる。`SceneLoadPhase.Completed` は「この要求が Ready で決着した」の意味で、Ready の公開の後に 1 回だけ届く。`PreLoadCompleted` と `UnitySceneLoading` は、対象と、一緒に作る子孫（`NecessaryAlways` / `IncrementalAlways`）の PreLoad が全部終わった後、対象の Unity の Scene のロードの直前に続けて届く。その中で個体を閉じれば、ロードは始まらない。その要求が先に取り下げられた・Ready に達しなかった時は届かず、合流した要求の `Progress` にはどの段も届かない。`Completed` の `Report` が投げた例外は 1 回ログし、個体と要求の結果を変えない。ほかの 3 つの通知の `Report` が投げると、その通知を出した段の失敗になる。

### 個体の節目と Ready

受理 → scope の生成（factory）→ PreLoad → Unity の Scene のロード → 必須の子の Ready → `OnLoaded` → `ViewIn` → Active（`Stable`、service の公開）→ Ready → 閉じる → 終わり、の順に進み、どこからでも閉じて終わりへ進みうる。

- **受理は同期。** 同じ親の下に同じ名前の個体が生きていて閉じていなければ合流し、閉じていれば旧い個体の終わりを待つ新しい世代を作り、無ければ新しい世代を作る。参照は受理の時に作る。
- **始まる時点。** 要求で作る子（`OnDemand`）は、親が Active になってから PreLoad を始める。名前だけの `Add` でも `AddChild` でも同じで、親の `OnStabled` の戻りは待たない。`NecessaryAlways` / `IncrementalAlways` の子は、親が PreLoad を終えてから始める。
- **生成は世代が実行する。** 要求はそれを待つだけである。だから 1 つの要求の取り下げは、他の要求や木の需要が残る生成を止めない。取り下げた要求は、hook の戻りを待たずにその時点で終わる。
- **Ready の成立点。** `OnStabled` が例外なく戻り、その時点で個体が閉じていなければ Ready に達する。`OnStabled` の中か途中で自分か祖先が外された場合は Ready に達しない。Ready の結果は外部の code を呼ぶ前に固定し、その後で `Ready` の通知と継続を走らせるので、通知や継続から同期に再入した操作は固定した結果を変えない。
- **要求の結果は `WhenReady` と同じ。** Ready に達したら、その直後に撤去が続く場合も要求は個体を返す。`SceneNotReadyException` は Ready に達しない事が確定した時だけである。
- **`IsClosing`。** その世代への新しい合流を受けない印で、`Remove`・親の撤去・最後の要求の取り下げ・失敗・閉鎖が同期に立てる。一方向で、立った後の同じ名前の Add は次の世代を作る。一度閉じた個体は、求め直しても戻らない。
- **同期に読める値と、順に見える値。** `IsClosing`・`IsAvailable`・`Find` の相手・要求の `Instance` と `Status`・service の公開の終わりは、呼び出しが戻る時点で決まっている。`SceneState`・`HasReachedReady`・service の公開の始まり・通知・await の継続は、中核が決めた順に 1 つずつ届く。通知の受け手の中から `Add` / `Remove` を呼ぶと、事実はその場で決まり、それによる通知と継続は、今の受け手が戻った後に届く。

### 需要と取り下げ

- 生成の需要は、Ready の前の世代にだけ意味がある。Ready の後の個体は、撤去の権限（`Remove`・親の撤去・閉鎖）でしか終わらない。
- 要求で作られた世代の需要は、その世代を対象に持つ要求（未決着か、Ready で決着した物）と、閉じていない子の需要である。0 になった世代は、その場で閉じて `Withdrawn` で終わる（§5.8 の表のとおり、走っている段の戻りの後に片付ける）。`NecessaryAlways` / `IncrementalAlways` の子は親と一緒に生き、自分の需要では閉じない。
- Ready で決着した要求は、まだ Ready の前の祖先の需要として残る。`NecessaryAlways` の子へ直接出した要求が成功しても、親は途中で止まらない。
- Game が需要を数えたり手放したりする口は無い。

### 失敗と撤去

- **Ready の前の失敗。** 個体の段が例外を投げたら、その個体は `Failed` で閉じ、その個体を求める要求の全員が `SceneNotReadyException`（`Failed`、元の例外）を受ける。`NecessaryAlways` の子の失敗は、Ready の前の親の失敗でもあり、同じ例外が必須の鎖を上へ伝わる。閉じた個体の子孫は `ParentRemoved` で外れる。その失敗で需要が無くなった Ready の前の祖先は `Withdrawn` で外れ、他の要求の需要が残る祖先と、Ready に達した祖先は残る。`IncrementalAlways` / `OnDemand` の子の失敗は親に作用しない。取消を頼まれていない個体の hook が自分で投げた `OperationCanceledException` も、同じ失敗として扱う（その個体を作った要求が先に取り下げられていても、残る要求の全員が元の例外を受ける）。
- **閉じた後に戻った失敗。** 撤去が待たない `OnStabled`・`ViewIn` や、閉じた後に戻った段の例外は、結果を変えず、ログに 1 回出す（`OperationCanceledException` は出さない。閉じた個体の hook の正しい終わり方である）。
- **失敗の 3 分類。** 撤去の中の失敗は次の 3 つに分け、閉じた理由に依らず同じ規則で扱う。
  - **片付けの code の例外（Game の code）。** `OnPreUnLoaded`・`OnAfterUnLoaded`、UIView の ViewOut、取消の callback（`CancellationTokenSource.Cancel` の中で投げる Game の callback）、Game が override する `SceneBase.Dispose(bool)` の例外は、Director のログに例外ごとに 1 回（identity・`Sequence`・どの片付けか）出し、撤去を止めない。投げた個体も兄弟・祖先・子孫も、Framework の資源の解放と終端まで進み、終わりの理由は変えない。`Remove` は正常に戻る。投げた片付けの残りは実行されないので、その Scene が自前で確保した物は漏れうる。終わりは利用者の独自の資源が全部解放された証明ではない。
  - **実体の解放の失敗（Framework の資源）。** Unity の Scene の unload か `IAssetManagement.ReleaseScene` が投げた個体は、残りの片付けを行わず、子の全部が終わった後に `ReleaseFailed` で終わる（`HasReachedReady` は保ち、`Failure` に元の例外）。`Removed` の通知は出さない。名前は、失敗した時点で隔離される: 同じ名前の Add は世代を作らず `Rejected(ReleaseFailed)`、旧い世代の終わりを待っていた世代は `CleanupFailure` 付きの `SceneNotReadyException` で終わる。兄弟と祖先は終わりまで進む。隔離は、下の「解放の失敗のやり直し」が成功した時に解ける。やり直さなければ、Director の閉鎖と、その後の `ReleaseAll`（§5.8）で片付く。Unity の Scene が消えたかは、どのロードの経路でも `Scene.IsValid()` で決める（`UnitySceneUnload`）。Unity は、残り 1 つの Scene や、別の unload が走っている Scene では unload を始めず、その間も Scene は残るので、失敗になる。
  - **Director の閉鎖。** 下の「閉鎖」。
- **部分木の結果。** 部分木の中に `ReleaseFailed` で終わった個体（先に隔離されていた個体を含む）が 1 つでもあれば、`Remove` は `SceneReleaseFailedException` で失敗し、`Failed` に全部を持つ。同じ世代への `Remove` は、何度・いつ await しても（終わりの後でも）同じ結果を返す。作り直した次の世代には伝わらない。
- **解放の失敗のやり直し（`IScenes.RetryRelease`）。** 渡した個体とその子孫のうち、解放に失敗して残っている全部の片付けを、深い個体から順にやり直す。渡す個体は、終わっていても、生きている祖先でもよい（`SceneReleaseFailedException` を受けた `Remove` の相手をそのまま渡せる）。
  - 失敗した段から始め、済んだ段は繰り返さない（unload → asset の返却 → `SceneBase` の破棄 → 名前が空く）。`OnAfterUnLoaded` は呼ばない。次の frame から始まり、失敗した個体がまだ子の終わりを待っていれば、終わってから始める。
  - 真は、対象が全部片付いて名前が空いた事（対象が初めから無い時も真）。偽は、まだ残っているか、Director が閉じた事。失敗は例外にせずログする（同じ失敗が続く間は初めの 1 回）。途中の 1 つの失敗で、残りの対象を止めない。
  - 1 つの個体の片付けは同時に 1 本で、後から頼んだ者も同じ結果を受ける。深い個体から順に行うのは、その呼び出しで始める分だけである。前の呼び出しで走っている分とは並んで進み（子のやり直しの途中で親のやり直しを頼むと、親は子の終わりを待たない）、結果は全部を待つ。`ct` は待ちだけをやめる。やり直しの間、名前は隔離のままである。
  - 終わった個体の `WhenEnded` と、決着した `Remove` の結果は変わらない。まだ終わっていない祖先の、後の `Remove` は正常に終わる。
  - いつ・何回やり直すかは呼び手が決める。自動のやり直しは無い。標準の streaming backend は、次にそのセルを要求した時にやり直す（[§21](21-scene-streaming.md)）。
- **`Remove` の正常な戻りは、その個体と部分木の全部が正常に終わった事を表す。** 正常な撤去では、終わりの時に Scene が所有する資源の解放は済んでいる。

### 親子と service

- **service の公開。** 個体が Stable に着いてから撤去が受理されるまで、`TryGetService<T>` が `SceneBase` を T として返す。`WaitService<T>` は公開を待ち、公開されずに閉じれば `SceneServiceUnavailableException`、型が違えば `InvalidCastException` を投げる。
- **service の公開、個体の Ready、Game の準備を分ける。** `OnDemand` の子は、親が Active になってから始まるので、hook の中で親の service をそのまま引ける。`NecessaryAlways` の子は親の `OnLoaded` より前に Ready になるので、`NecessaryAlways` の子の hook の中で親の公開や Ready を待つと止まる。hook から戻った後の継続で待つ（`PlayerScene` の形）。
- **`AddChild`。** 受理の時に、親が解放に失敗していれば `Rejected(ReleaseFailed)`、親が終わっていれば `Rejected(ParentEnded)`、親か祖先（祖先の鎖の全部）が閉じていれば `Rejected(ParentLeaving)`、祖先か対象の名前が隔離されていれば `Rejected(ReleaseFailed)`。親が Active でない時に受理した子は、親が Active になるまで始まらず、その前に親が閉じれば hook を 1 つも呼ばずに `SceneNotReadyException(ParentRemoved)` で終わる。親の名前で引き直さないので、同じ名前の次の世代の親へは届かない。
- **名前だけの `Add`。** 定義の祖先の各名前を今の世代で解決し、その中に閉じていて終わっていない世代があれば `Rejected(ParentLeaving)`、隔離された名前があれば `Rejected(ReleaseFailed)`。祖先が終わった後なら、祖先を作り直す。対象の名前そのものの世代だけが閉じている時は、次の世代を作る。旧い枝と新しい枝の発行元は区別しないので、旧い発行元の完全な遮断は、親の個体を指す `AddChild` で行う。
- **拒否の理由が重なる時。** 次の順で最初に当たった物を返す。`AddChild` は、指した親の解放の失敗 → 指した親の終わり → 親から根へ近い順に、その個体の解放の失敗か離脱 → 対象の名前の隔離。名前だけの `Add` は、対象の名前の隔離を先に見て、次に祖先を近い順に見る。
- **hook の中からの要求。** 出してよい。その完了を hook の中で待てるかは、hook と相手で決まる。止まる待ちを Framework は検出しない。

  | 待つ hook | 待つ完了 | 結果と理由 |
  |---|---|---|
  | `OnStabled` | 自分の `Remove`、親か祖先の `Remove`、兄弟の `Remove`（自分が `NecessaryAlways` の子でも、祖先の撤去は待てる） | 進む。撤去は `OnStabled` の戻りを待たない。自分も外れる撤去なら、自分は Ready に達しない |
  | `NecessaryAlways` の子の `OnStabled` | 自分の `Remove` | 止まる。撤去は親の Ready まで遅れ、親は自分の `OnStabled` の戻りを待つ |
  | `NecessaryAlways` の子 N の、`NecessaryAlways` の子 M の `OnStabled` | `Remove(N)` | 止まる。N の撤去は N の親の Ready まで遅れ、その Ready は M の戻りを待つ |
  | `OnPreLoaded` / `OnLoaded` | 自分か祖先の `Remove` | 止まる。撤去はこの hook の戻りを待つ |
  | 片付けの hook（`OnPreUnLoaded`・`OnAfterUnLoaded`・ViewOut・`Dispose(bool)`） | 自分か祖先の `Remove`、一緒に外れている兄弟の `Remove` | 止まる。その終わりはこの hook の戻りを待つ |
  | `NecessaryAlways` の子の hook | 親の Ready・親の service の公開 | 止まる。親は子の Ready を待つ |
  | どの hook でも | 自分の Ready を要る完了（自分を出した要求、自分を出している遷移の `Result`） | 止まる |

  遷移の `Result` を待つ事も、遷移が外す個体への `Remove` と、出す個体の Ready の両方を待つ事と同じである（§5.5）。迷う時は、hook からは要求だけを出して戻り、完了は hook の外で待つ。`IsClosing` は遅らせた `Remove` でも立つので、撤去が進んでいるかをこの値だけでは判断できない。診断には `osm.scenes` の `pendingUnload`・`closing`・`subtreeRemaining`（§5.12）を使う。

### 木を閉じる

個体を閉じると、その部分木（受理済みでまだ始まっていない子孫と、ロード中の子孫を含む）が、同じ時に、外部の code を呼ぶ前に閉じる。子孫の終わりの理由は `ParentRemoved` である。

- **ロード中の子孫も、今の段の戻りの後で外れる。** Active になるのを待たない。残りの入口の hook は呼ばれず、要求は `SceneNotReadyException(ParentRemoved)` を受ける。
- **順**は §5.8 の「撤去の順」。
- **閉じている部分木には世代を作らない。** 受理が祖先の鎖の全部（段数の上限なし）を見て拒む（上の「親子と service」）。部分木は閉じた時点で有限で、以後増えない。
- **同じ名前の次の世代。** 閉じた世代の名前への Add は、旧い世代が正常に終わって名前の枠を空けた後にだけ始まる（旧い世代の名前を key にした資源の解放の後）。旧い世代の撤去の完了は次の世代の要求を待たない。旧い世代が `ReleaseFailed` になれば、次の世代は `CleanupFailure` 付きで `Failed` になる。待っている間に要求が全部取り下げられた世代は、順番を待たずに終わる。
- **合流。** 個体の片付けは 1 本で、同じ個体や閉じている部分木の子への `Remove` は、その終わりを待つだけである。
- **`Remove` の待ちの取消。** `ct` を取り消すと待ち手は `OperationCanceledException` を受け、撤去は続く。
- **有限性。** 外部の処理（Game の hook、Unity と Content の I/O）が有限の時間で戻るか投げ、hook が上の表の止まる待ちをしなければ、`Remove` は有限の時間で戻る。前提が破れて止まった撤去は、`osm.scenes` の `closing`・`subtreeRemaining` と各個体の `state` で、どの個体が残っているかを読める。打ち切りの timeout は持たない（止まった hook の Scene を正常に終えたと偽るか、閉じたまま残すかのどちらかになるため）。
- **1 回の呼び出しで進む量には上限がある。** 1 回の撤去で閉じる個体 256 までは、片付けの hook が同期に戻る限り、1 回の呼び出しの中で終わる。上限を越えた続きは次の frame で進み、ログに Error を 1 回出す。結果は変わらない。通知の受け手の中から出した `Add` / `Remove` も、同じ量に数える。続きは `UpdateSystemRuntime` に登録しない: 途中の Scene が在る間は新しい Element の活性化が止まるので（`HasSceneInTransition`）、撤去の続きをそこへ置くと互いに待って止まる。

### 閉鎖

- Dispose は最初に一度だけ、次の順で閉じる: (1) 閉鎖の事実を固定する。以後の Add / Remove は拒否し（Add は `Rejected(DirectorClosed)`。どちらも await は `ObjectDisposedException`）、走っている hook が戻っても何も始めない。(2) `Closed` を取り消して知らせる。(3) 残っている `SceneBase` を破棄する。(4) 未決着の要求と撤去を決着させる。(4) までを `Dispose` の中で行い、hook の戻りは待たない。二度目の Dispose は何もしない。
- 閉鎖は、走っている `OnPreLoadedImpl` の `ct` を取り消さない（`ct` が取り消されるのは、`Remove`・親の撤去・取り下げ・失敗で個体が閉じた時だけ）。閉鎖で待ちをやめたい hook は、`Scenes.Closed` も見る。`ct` だけを待つ hook は、閉鎖の後も戻らない。
- **(3) が終わりを待たない `SceneBase` が 1 つだけ在る。** 閉鎖が撤去の `Dispose(bool)` の中から（直接か、そこで起こした継続を通って）呼ばれた時の、その途中の `SceneBase` である。もう一度は破棄せず、外側の 1 回が `SceneDirector.Dispose` の戻りの後に終わる。その個体の決着は、その破棄が終わる前に届く。
- `Closed` の購読者と `Dispose(bool)` の例外は記録して隔離し、解体を最後まで行う。
- 未決着の要求と `Remove` の await は `ObjectDisposedException`、終わっていない個体は `DirectorClosed` で終わり、`Removed` の通知は出さない。閉鎖の前に固定した結果（Ready、`ReleaseFailed` の終わり、決着した撤去）は変えない。閉鎖の前に固定してまだ届いていなかった結果は、その値のまま (3) の後に届く。
- `DirectorClosed` は資源の解放でも次の切替の許可でもない。実資源の解放は解体の後の `ReleaseAll`（§5.8）が持つ。始まった利用者コードの内部・物理 I/O の強制中断は保証しない。

SceneDirector の閉鎖後に AssetManagement まで戻ってきたロードについては、[13 章の Shutdown をまたぐロード](13-resource-system.md#shutdown-をまたぐロード) を参照。

### 確かめていること

寿命の規則は `tools/SceneKernelOfflineTests/`（.NET。小さい木の総当たりと、名指しの契約の例。規則に誤りを 1 つ入れた時に赤くなる事も同じ道具が確かめる）が見る。配線は `OneStarMaker.Tests.SceneSystem` の `KernelComparisonTests`（中核と同じ台本で、公開の結果が一致する）・`SceneTreeClosureTests`・`SceneRemovalFailureTests`・`SceneInstanceContractTests`・`SceneDemandTests`・`SceneFailureReclaimTests`・`SceneRemovedLoadFailureTests`・`SceneBoundChildTests`・`SceneEventIdentityTests`・`SceneRequestLifetimeTests`・`SceneDirectorCloseTests`、遷移の層の `SceneTransitionsTests`・`SceneTransitionsBoundaryTests`・`ReadyFirstTransitionTests`（§5.5。SampleGame の `SceneFlowTests` が画面の切替の受付を見る）と、`OneStarMaker.Tests.Streaming` の `SceneStreamingBackendTests`・`DistanceSeasonIntegrationTests`・`DistanceBranchClosureTests`・`SessionSeasonControllerTests`・`MajorEventDriverTests`（距離セル・companion・major Event と季節の切替。[§21](21-scene-streaming.md) の「シーンツリー構成」）が見る。

### 扱っていない経路

- SampleGame の Scene の発行元: 季節の枝（季節・源流・距離のセル・companion・major Event。親の個体を指す `AddChild` と個体の `Remove`。[§21](21-scene-streaming.md) の「シーンツリー構成」）、ダイアログの開閉（`HpGaugeScene` の `AddChild`、`ConfirmDialogScene` の `Remove(Self)`）、`PlayerScene` の `WaitService`。画面の切替（`SceneFlow`・`TitleScene`・`HomeScene`・`ResultScene`）は遷移の層（§5.5）を使い、外す Scene を自分か自分の祖先の個体で指す。起動処理は internal の `StartupSceneRequests` を通して出す（[04 章](04-app-startup.md#起動処理が出す-scene-の要求)）。`InGameUI`・`ResultScene`・`MajorEventStartBinder` は親の service を `GetLoadedScene` で引く（発行元ではない）。
- 遷移の結果は遷移の層の `SceneTransitionResult` で読む（§5.5）。重なった遷移の待ち合わせ（拒否でなく待つ）は無い。個体の Ready は Update の活性化・入力・描画の開始を意味しない。
- 解放の失敗は、呼び手が `RetryRelease` を呼ぶまで残る。`NecessaryAlways` の子の解放が失敗すると、その名前の隔離が解けるまで、親の名前の次の世代の生成も `Failed` になる（失敗した子が `OnDemand` なら、親の名前は作り直せる）。戻らない unload は、やり直しでは解けない。
- 戻らない hook を持つ個体を見限る口は公開していない（中核は規則を持つ）。
- 外部の独自 backend と全プラットフォームは確かめていない。
