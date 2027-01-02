# 4. アプリケーション起動

> [ARCHITECTURE.md](../../ARCHITECTURE.md) に戻る

---

## 4.1 設計方針

起動処理は Unity の `[RuntimeInitializeOnLoadMethod]` を使い、3 フェーズで実行する。

```
SubsystemRegistration  → 前回セッションのクリーンアップ（Domain Reload 無効対応）
BeforeSceneLoad        → 設定・サービス群の同期初期化（UI / Mapはまだロードしない）
AfterSceneLoad         → content登録・UI / Map・Factory / Director構築 → 既存Scene登録・初回Sceneロード
```

**設計意図:**
- Editor Playはロード済みSceneを登録する。通常directory Playには検証済みcontentの準備が必要で、任意の未取得Sceneが自動取得されるわけではない。
- Player は Player の Scene を 1 つだけ持つ開始 Scene から始め、固定configの論理`firstScene`をcontentからロードする。開始 Scene は、動作確認の Player では BS4 が生成する UICommon bootstrap Scene、遊べる Player では commit した空の Scene `PlayablePlayerStart` である。旧Build Settings Scene 0をそのままゲームの初回Sceneとする案内は使わない。
- Player には build の時に baked config の `content:playerKind` で決める 2 つの種類がある。**動作確認の Player**（`smoke`、menu `OneStarMaker/Content/Build BS4 Spring Player`）は初回 Scene から fixture を確かめ、receipt を書いて自分で終わる。**遊べる Player**（`playable`、menu `OneStarMaker/Content/Build Spring Playable Player`）は初回 Scene を load したまま起動を終え、利用者が窓を閉じるまで動く。どちらも同じ protected config と fail-closed で起動し、構成は IL2CPP・managed stripping High・development build でない、で同じである。起動の順は種類で違い、遊べる Player は Editor の directory Play と同じく content を登録してから UICommon と SceneResourceMap を content から読み、動作確認の Player は exe に写した UICommon と map を使ってサービスの開始の後に登録する（§4.2・§4.6・§4.7）。
- サービスの Dispose は `Application.quitting` で保証する（SubsystemRegistration で二重保護）。

## 4.2 クラス構造

```text
AbstractApplicationInitializer (OneStarMaker.Runtime)
  ├── BootstrapSubsystemRegistration() → ReleaseAll（前回セッション解放）
  ├── BootstrapBeforeSceneLoad()
  │     └── AssetManagement / AppConfig / Content Directoryの構成の決定と封じ / logger / UpdateSystem等の準備
  └── BootstrapAfterSceneLoad()
        ├── 起動の構成を決める（BootstrapSourcePolicy.Plan、stage plan-bootstrap）
        ├── Editor directory・遊べる Player: sessionを先に登録
        ├── UICommon / SceneResourceMapの取得
        │     ├── Editor directory・遊べる Player: contentのbootstrap entry
        │     ├── 動作確認の Player: 生成済みUICommon / graph metadata
        │     └── 明示Addressables互換: 互換ロード
        ├── Framework・アプリサービス開始 → CreateSceneFactory()
        ├── 起動表現確定（動作確認の Playerはここでdirectory登録）→ 条件に応じて要求時解決を配線 → SceneDirector構築
        └── RegisterAlreadyLoadedScenes() / 必要な論理初回Sceneロード

initializer が使う internal の部品（同じ Bootstrap folder・namespace）
  ├── FrameworkServiceSet         … 常駐サービス（logger factory / DebugSocket / UpdateSystemHost / VfxRuntimeHost / AssetRetention sampler）の入れ物と開始・破棄の順序
  ├── BootstrapSourcePolicy       … 登録の位置・UICommon の規則・map の読み口・要求時解決の配線条件と、UICommon を読む先の判定（状態なし、Unity を呼ばない。§4.6「起動の構成」）
  ├── BootstrapUiCommonLoader     … UICommon の取得（借用 / directory / Addressables の 3 経路を policy の判定で選ぶ）と、取得した GameObject の破棄
  └── LegacyRemoteCatalogProbe    … 旧リモート catalog の案内経路（通常起動から切断済み。§20）

Content Directory の起動を受け持つ internal の部品（Bootstrap/ContentDirectory/。置き場所の規則は §27 の 2.2）
  ├── ContentDirectoryStartup              … 起動 1 回ごとの持ち主。封じ・登録・要求時解決の配線・close・Play 停止
  ├── ContentDirectoryStartupConfiguration … directory で始めるか、何を登録するかの判定と、決まった値（Unity を呼ばない。§4.7）
  ├── ContentResolutionWiring              … 登録した session から要求時解決の loader を組み、Editor snapshot の供給元を据える（状態なし。§4.6）
  ├── ContentUnitStartup / ContentOverlayStartup … 単位の起動と上書きの、設定の規則と log の形（§4.7）
  ├── PlayerContentConfiguration / PlayerBakedContentConfiguration … Player の protected の設定の読取と照合（§4.7）
  └── PlayerUnitCacheStartup               … 遊べる Windows Player の起動成功の記録と回収（§4.7）
```

initializer に残るのは、3 フェーズの順序、派生クラス向けの hook、失敗境界、解放の順序、Editor snapshot の取り込みと初回 Scene の段である。派生クラスが構成する常駐サービスは `Create*` hook が作り、`FrameworkServiceSet` は受け取って持つだけにする。BeforeSceneLoad は最初の `Create*` より前に空の set を field に入れ、hook の戻り値を 1 つ作るたびに set へ入れる。こうすると、後の hook は前に作ったサービスを protected accessor（`UpdateCoordinator` / `LoggerFactory` / `Vfx`）で読め、途中の hook が投げても作り済みのものは `ReleaseAll` で破棄される。hook の中で `ReleaseAll` が走って set が外れた場合も、hook が返した値は同じ set を field に戻してから入れるので、次の hook から見え、後の `ReleaseAll` が破棄する。

**Content Directory の起動の持ち主。** `ContentDirectoryStartup` は起動 1 回ごとに 1 つ作る（directory を使わない起動でも作り、`IsDirectory` が偽になる）。決まった構成、登録した session、要求時解決の loader を持ち、AssetManagement は持たずに呼ばれるたびに受け取る。

- 構成の決定と封じは `Begin` の 1 回の呼び出しで行う。directory と決まったのに封じていない起動を作れない。
- Play 停止の後の持ち主は終端である。その後の登録は、native に触る前に `OperationCanceledException` で終わる。
- Domain Reload が無効の Editor では、止まった起動の待ちが次の Play の間に戻りうる。`AfterSceneLoad` は持ち主と token を始めに 1 度だけ取り出して使い続け、SceneDirector を作るまでは、await から戻るたびに取消を確かめてから initializer の field・property に書く。この区間に await を足す時も同じにする。確かめないと、止まった起動が次の Play の `ContentReadiness` や SceneDirector を置き換える。

AssetRetention sampler は SceneDirector を UpdateSystemHost に接続した後、初回 Scene のロード前に FrameworkServiceSet が登録する。

content の Scene の load の計測は、BeforeSceneLoad が AssetManagement を作る時に `ContentSceneLoadObserver`（`Runtime/AssetTelemetry`）を constructor で渡して接続する。UICommon の Scene は SceneDirector より先に読まれるので、後から接続するとその行が欠ける。未接続は単独利用の正常な形で、警告は出ない。計測の水準は生成の後に決まるため、有効かは load ごとに読む。

実際の派生クラスは [SampleGameのAppInitializer](../../SampleGame/DependOnAll/AppInitializer.cs)、共通順序は [AbstractApplicationInitializer](../../OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs) を参照する。3つのRuntimeInitializeOnLoadMethodから対応するBootstrap関数を呼ぶ。Editorのdirectory logical key、互換Addressables key、BS4のrequired file config / 動作確認の Player の graph metadataを同じアドレスとして扱わない。残存するEditor設定読取と旧Variant検証の不一致候補は§4.7 / §4.8に分けて示す。

## 4.3 リソース解放の保証

| タイミング | 呼び出し元 | 目的 |
|---|---|---|
| `Application.quitting` | イベント | Play 終了時の正常クリーンアップ（Shutdown） |
| `SubsystemRegistration` | Unity | Domain Reload 無効時の前回セッション解放（二重保護） |

`ReleaseAll()` は複数回呼び出しても安全。null チェック + null 代入パターン。

起動トークンの取消はサービスを解放する前に通知する。通知先が例外を投げても残りの通知を実行し、`Cancel()` が返した集約例外の直接の内部例外を Unity のログに1件ずつ記録する。集約されていない例外はそのまま記録する。取消通知の失敗後も、初回の `ReleaseAll()` の中で解放を続ける。

**Shutdown 契約（通常の[撤去の順](05-scene.md#撤去の順)とは別）:**

Play Mode 終了時は Unity が先に Scene を解体する。そのあとで `Addressables.UnloadSceneAsync` を呼ぶと
`Cannot find handle for scene` になるため、teardown では Scene backend Unload を行わない。

```
Initializer.ReleaseAll()
  ├── cancel CTS
  ├── FrameworkServiceSet.Dispose() … 保持観測の停止 → VFX（Tick 解除 → VfxSystem.Dispose → backend Dispose）→ DebugSocket → UpdateSystemHost → logger factory。
  │                                    VFX は logger・SceneDirector・AM より前（§24 §16.5）。テスト用の ActiveVfxRuntimeHost はその前に外す
  ├── CTS.Dispose()                 … 起動トークンの発行元を破棄し、参照を外す
  ├── SceneDirector.Dispose()       … 論理 Scene 台帳と SceneBase のみ破棄（AM Unload は呼ばない）
  ├── AssetManagement.ReleaseAll()  … directory Scene は token だけ返す。Addressables Scene Unload も native UnloadSceneAsync も呼ばない
  ├── ContentDirectoryStartup.CompletePlayStop(AssetManagement) … directory の受付停止、cache 退避、unregister、OS read lease 解放。UniTask.GetResult は使わない
  ├── BootstrapUiCommonLoader.Dispose() … 取得した UICommon の GO → scene handle の参照 → 作った EventSystem の順に手放す。scene の unload はしない（AM が担う）
  └── AppTelemetry.Shutdown()
```

directory の解除は、`AssetManagement.ReleaseAll()` の後、initializer が AssetManagement の参照を手放す前に行う。登録していれば、native の load の終わりを待たずに同じ呼び出しの中で解除し、2 回目の呼び出しは何もしない。参照を先に手放すと load の終わりを待つ停止になり、load 中の directory が解除されずに残る。明示の close（動作確認の Player の終わりと、起動の失敗の後始末）では、成功した時だけ持ち主が session を手放す。close に失敗した session は持ち続け、続く `ReleaseAll` が解除をやり直す。

ゲーム中の正式アンロードは `IScenes.Remove`（画面の切替なら `Transitions`）→ `UnloadSceneAsync` → `ReleaseScene`（[§5.8](05-scene.md#撤去の順)）が担う。

### 起動処理が出す Scene の要求

起動処理は、internal の `StartupSceneRequests` を通して `IScenes` へ要求を出し、結果を起動の成否へ写す。

- **Add は、祖先も含めて Ready に達するまで待つ。** 既にある個体へ合流した時も待つ。失敗した時は、元の例外を包まずに投げ、その個体と、一緒に閉じた祖先の片付けが全部終わった後に戻る（直後に directory を閉じられる。Ready のまま残る祖先は待たない）。別の要求が出した祖先が失敗した時は、その祖先の元の例外を投げる。失敗した祖先が無いまま祖先が外されて出せなかった時は `InvalidOperationException`、定義に無い名前は `ArgumentException` である。要求した Scene 自身が途中で外された時と、hook が自分で取消の例外を投げた時は、起動の失敗にしない。
- **元の例外は 2 か所に出る。** `SceneDirector` が個体の失敗として 1 回、起動処理が段の名前つき（`AfterSceneLoad failed at stage`）で 1 回、log に出す。
- **Remove の相手は名前でなく個体である。** Player が初回 Scene を外す時（動作確認の段と、起動の失敗の後始末）は、起動が自分で出した個体を外し、部分木の撤去の結果が決まるまで待つ。別の撤去が先に始まっていても待つ。解放の失敗は元の例外で返る（動作確認の段では起動の失敗、後始末では log に出して残りへ進む）。
- **起動の途中の終了は失敗として扱わない。** 起動の token が取消済みなら、構成・段・例外の型に依らず終了とみなし、段の名前と例外の型を情報の log に 1 行出して抜ける。失敗の後始末（初回 Scene の撤去 → directory の close → 派生への通知 → `ReleaseAll`）も、段が終わるたびに token を見て、取消済みなら残りをしない。

## 4.4 サービス注入パターン（手動 DI）

`ISceneFactory` を通じた手動 DI でサービスを注入する。

```csharp
// Game 層の SceneFactory
class GameSceneFactory : ISceneFactory
{
    private readonly SoundService _soundService;

    public GameSceneFactory(SoundService soundService)
    {
        _soundService = soundService;
    }

    public SceneBase? CreateSceneClass(SceneResource sr, ISceneQuery sceneQuery) => sr.Identity switch
    {
        "Title" => new TitleScene(sr, sceneQuery, _soundService),
        "InGame" => new InGameScene(sr, sceneQuery, _soundService),
        _ => null,
    };
}
```

> **決定 (2026-07-06):** 当初予定していた VContainer への移行は取り止め、手動 DI を正式採用（[03-di.md](03-di.md) 参照）。Factory の配線が破綻し始めた場合に再評価する。

## 4.5 実装ルール

### コンストラクタは軽量にする

```csharp
// ✗ やってはいけない
public AbstractApplicationInitializer(string loadingSceneId)
{
    var task = SomeAsyncMethod();
    task.Wait();                  // メインスレッドの同期ブロック
    CreateGameObject();           // Unity API をコンストラクタで呼ぶ
}

// ✓ こうする
public AbstractApplicationInitializer(string loadingSceneId)
{
    this.loadingSceneId = loadingSceneId;  // 値の保持のみ
}
```

**理由:**
- static フィールドの初期化経由でコンストラクタが呼ばれた場合、Unity API の呼び出しタイミングが保証されない。
- コンストラクタでの例外は呼び出し元で捕捉しづらい。

### async が不要なメソッドを async にしない

```csharp
// ✗ やってはいけない
public static async Task<Config> CreateSettings()
{
    var settings = new Config();
    settings.Port = 8080;               // 同期処理
    await Task.Delay(19);               // 意味のない遅延
    settings.IP = ReadEnvVariable();    // 同期処理
    return settings;
}

// ✓ こうする
public static Config CreateSettings()
{
    var settings = new Config { Port = 8080 };
    settings.IP = ReadEnvVariable();
    return settings;
}
```

### UniTask の同期待ちが必要な場合は `.GetAwaiter().GetResult()` を使う

完了済みの UniTask に対してだけ使う。未完了の UniTask で `GetResult` すると throw する（`Task.Result` のような完了待ちではない）。
Play 停止の directory drain は PlayerLoop 待ちを含むので、`GetResult` せず同期の `CompleteContentDirectoryPlayStop` で閉じる。

```csharp
// ✗ バグ: 待てていない（Awaiter を取得して捨てているだけ）
host.StartServicesAsync(token).GetAwaiter();

// ✓ 同期的に完了を待つ（完了済み、または完了まで PlayerLoop を必要としない場合）
host.StartServicesAsync(token).GetAwaiter().GetResult();

// ✓ 完了を待たない場合は明示的に Forget
host.StartServicesAsync(token).Forget();
```

### CancellationTokenSource は適切に管理する

`SubsystemRegistration` から呼ぶ `ReleaseAll()` で前回の CTS を回収する。取消通知、サービスの解放、CTS の破棄と参照のクリアの順は [リソース解放の保証](#43-リソース解放の保証) に従う。

### 起動シーケンスにはエラーハンドリングを入れる

```csharp
// BeforeSceneLoad の失敗を次フェーズへ渡し、部分初期化を回収する
protected static void BootstrapBeforeSceneLoad(AbstractApplicationInitializer instance)
{
    instance._beforeSceneLoadSucceeded = false;
    try
    {
        instance.InitializeBeforeSceneLoad();
        instance._beforeSceneLoadSucceeded = true;
    }
    catch (Exception ex)
    {
        Debug.LogException(ex);
        try { instance.ReleaseAll(); }
        catch (Exception cleanupException) { Debug.LogException(cleanupException); }
    }
}

// BootstrapAfterSceneLoad は成功フラグが false なら非同期初期化を開始しない。
// 不正な明示設定を既定 Addressables 起動として扱わない。

// AfterSceneLoad の async 本体も catch で例外を捕捉
private async UniTaskVoid InitializeAfterSceneLoad()
{
    try { /* ... */ }
    catch (OperationCanceledException) { /* アプリ終了 — 正常 */ }
    catch (Exception ex)
    {
        Debug.LogError($"[AppInit] AfterSceneLoad failed: {ex}");
    }
}
```

## 4.6 Play-from-any-scene（Editor 対応）

`AfterSceneLoad` で `SceneManager.sceneCount` を走査し、既にロード済みのシーンを `Add` で登録する（上の「起動処理が出す Scene の要求」）。
Editorでは開いているSceneを初期登録の入力にする。通常directory Playでも、Content Directory / Deliveryの起動条件（§4.7）は先に満たす必要がある。

GameView の Play 状態表示は、登録が Ready な通常の Editor Play に付く。Scene に保存しない表示用の部品を Play 中に一つ作り、同じ Play の domain reload 後に再接続する。退場時に部品を片付ける。表示は押下記録と設定を読むだけで、起動の段・Scene の登録・失敗の観測を変えない。表示の条件と状態の意味は [§35](35-declared-play-path.md) に記載する。

- 既に登録済みの Scene への `Add` は、その個体へ合流し、Ready まで待つ（二重にロードしない）。
- 実体の供給元（`UnitySceneBodySource`）が `SceneManager.GetSceneByName` でロード済みシーンを検出し、再ロードしない。
- `SceneResourceMap` に未登録のシーン（テストシーン等）はスキップしてログ出力する。
- Editor の Play ボタンで始める Play は、§4.7 の key がどの層にも無い時、入口が `content:runtimeMode` などを 1 回の Play の間だけ補う（[§35](35-declared-play-path.md)「宣言からの Play 経路」）。経路 Built で再利用しうる Scene が開いていれば Play に入らない。
- **上書きの Play（経路 `Built + local edits`、S3-4b）。** 入口は経路 `Built + open scenes` と同じ複製と key に、手元の編集から作った上書きの key 2 つを足す（上書きが要らない Play では足さない）。起動の段の列は snapshot の Play と同じで、directory を登録する段（`register-content-directory`）だけが base → 上書きの 2 層で登録する（§4.7「上書きの起動の設定」）。登録に成功すると `[AppInit] Content overlay registered: identity=… baseRevision=… path=…` の 1 行を出し、要求時解決の配線は 2 層の session からそのまま作られる（上書きの供給元が base より前に並ぶ。[§13](13-resource-system.md)「登録した directory の供給元」）。上書きの登録の失敗は起動の失敗で、base だけの Play として続けない。
- **上書きの起動（遊べる Player、S4-2）。** SampleGame の Editor の menu（[§35](35-declared-play-path.md)「宣言からの Play 経路」）が installed の pair と上書きの key 3 つを環境変数で渡して遊べる Player を起動すると、directory を登録する段（遊べる Player では `AfterSceneLoad` の最初。位置は下の「起動の構成」のまま）が base → 上書きの 2 層で登録し、続く UICommon と SceneResourceMap も 2 層の session から読む。この上書き起動は content 入口を直接使い、層の選び方と id による影をその入口が守る（[§13](13-resource-system.md)「base と上書きの登録契約」）。上書きの由来は登録の 1 行で示す。設定と拒否は §4.7「上書きの起動の設定」。
- **Editor snapshot の取り込み（経路 `Built + open scenes`）。** 入口が開いている Scene を Play 前の複製にし、空の開始 Scene を `playModeStartScene` にして directory の Play に入る（[§35](35-declared-play-path.md)「宣言からの Play 経路」）。Runtime は `AfterSceneLoad` の段（`#if UNITY_EDITOR` だけ）で、宣言の複製を並び順に 1 つずつ additive で load して完了を待ち、全部を照合し、active Scene を合わせ、Scene ごとに 1 行 log（末尾に ` requested=true|false`）を出す。宣言は `OneStarMaker.Editor` の `PlaySnapshotSession` が Runtime の `EditorPlaySnapshotBridge` に置く（`SceneVariantRuntimeBridge` と同じ形）。段は config に `editor:playSnapshotExpected` が真の時だけ bridge を読み、key があって bridge が無ければ起動の失敗にする（Domain Reload 有効でも `[InitializeOnLoad]` が `SessionState` から置き直す）。load が null を返す、完了しても Scene が有効でない、照合が合わない、のどれも起動の失敗で、この段が load した複製を全て unload してから例外を出す。snapshot の Play の段の列は `plan-editor-snapshots` →（単位の session で複製を要求する時だけ `ensure-snapshot-units`。§4.7「単位に分けた revision の起動の設定」）→ `intake-editor-snapshots` → `request-snapshot-scenes` で、`register-loaded-scenes` は走らない。起動の計画（`EditorPlaySnapshotIntake.PlanStartup`）は複製を load する前に、key と mode の組を決める: key が無いか偽なら今までの既ロード登録、key が真で directory mode・要求時解決を配線済み・宣言ありなら snapshot の Play、key が真でそれ以外（directory mode でない、検証済みでない directory で配線していない、宣言が無い）は起動の失敗。起動時に要求する印のある Scene が SceneResourceMap に無い時も起動の失敗にする。`request-snapshot-scenes` は印のある Scene だけを宣言の並び順に `Add` で要求し（要求ごとに `[AppInit] Editor play snapshot request: scene=… stable=…`）、印が 0 件なら何も要求しない。未要求の複製は load 済みのまま lifecycle の外に居る。複製は台帳に預かって loader の経路で採り、起動の後に unload して再要求しても複製から読み直す（[§13](13-resource-system.md)「Editor snapshot の供給元」）。key は `content:` の名前空間に置かないので、Player の protected config の照合の対象にならない。Player にこの段は無い。
- **要求時解決の配線。** `AfterSceneLoad` は directory を登録し、UICommon と SceneResourceMap を読んだ後、`SceneDirector` を作る前に、session があり `BootstrapSourcePolicy.Plan` が配線を選んだ場合に stage `wire-content-resolution` で `RegisteredDirectoryRoute.TryCreate` を呼ぶ（[§13](13-resource-system.md)「登録した directory の供給元」）。登録が検証済みの installed revision からなら、できた loader を `SceneDirector` に渡し、`[AppInit] Content resolution: wired=true provider=… contentSet=… revision=… target=… manifestSha256=…` の 1 行を出す。経路 Built・検証 Play・Delivery の Play は検証済みの登録なので、利用者の新しい入力なしに `SceneDirector` が directory から読む Scene に record が付く。検証済みでない登録（`directoryPath` の明示など）は `wired=false reason=…` の 1 行を出して配線せず、今までどおり content 入口を直接呼ぶ。検証済みの登録で組み立てが失敗した時（例外）と、asset manager が実物の `AssetManagement` でない時は握らず起動の失敗にする。黙って直接の経路で Play を続けない。遊べる Windows Player の単位起動では、検証済みの単位の session と `AssetManagement` から `RegisteredUnitsProvider` を持つ route を組み立て、同じ `ContentRequestLoader` を `SceneDirector` と protected の `ContentLoader` に渡す。単位の route の組み立ては成功か例外で、例外は起動の失敗になる。通常の Player と smoke は直接の経路を使う。Addressables の起動には配線に使う session が無い。host は protected の `ContentLoader` で同じ loader を受け取り、`SceneDirector` を通さずに Scene / Object を要求できる（配線しない時は null。解放は `AssetManagement` の既存 API）。snapshot の Play では、配線は預け元と snapshot の供給元を作り、預け元を `AssetManagement` に据え、供給元を policy の先頭に置いて `[AppInit] Content resolution: snapshot provider=editor-play-snapshot scenes=… requested=…` の 1 行を出す。複製の Scene は loader を通るので `EditorSnapshot` の record が付く。snapshot の無い Play で `register-loaded-scenes` が登録した既ロードの Scene は loader を通らないので record は無い。配線は static な状態を持たず、Play 停止と Player の終了の `ReleaseAll` で loader を手放す。
- Playerは開始 Scene（動作確認の Player は生成済みbootstrap Scene、遊べる Player は空の `PlayablePlayerStart`）と、そこからロードする論理`firstScene`を区別する。`RegisterAlreadyLoadedScenes`だけでPlayerの初期contentロードが完了するわけではない。content から読んだ UICommon の Scene の Unity の上の名前は `UIScene` で、開始 Scene と同じく SceneResourceMap に無いので既ロードの登録は飛ばす（log の `未登録のシーンをスキップ`）。
- **起動の構成（`BootstrapSourcePolicy`、internal、S4-1a）。** `AfterSceneLoad` は try の最初に stage `plan-bootstrap` で `Plan(Player の構成か, 種類, directory か, 単位の構成か)` を 1 回呼び、登録を先にするか・UICommon の規則・map の読み口・要求時解決を配線するかを一度に決める。種類は `RouteFirstScene` と同じ検証済みの baked の値で、重ねた後の値ではない。

  | Player の構成 | 種類 | directory | 登録を先に | UICommon の規則 | map の読み口 | session がある時の配線 |
  |---|---|---|---|---|---|---|
  | 偽 | — | 真 | 真 | `BorrowOrLoad` | content | 有効 |
  | 偽 | — | 偽 | 偽 | `BorrowOrLoad` | Addressables | 対象 session なし |
  | 真 | `Smoke` | 真・偽 | 偽 | `BorrowOnly` | Player の `Resources`（`LoadPlayerSceneResourceMap`） | 無効 |
  | 真 | `Playable` | 真 | 真 | `ContentOnly` | content | 単位の構成だけ有効 |
  | 真 | `Playable` | 偽 | 起動の失敗（`A playable Player requires a content directory.`） | — | — | — |

  loader は active な Scene の検査（名前が `UICommon` で、root `UICommon` に component がある）の結果と規則を `DecideUiCommon` に渡す。`BorrowOrLoad` は、あれば借用、無ければ directory なら content・そうでなければ Addressables。`BorrowOnly` は、あれば借用、無ければ `The Player bootstrap scene must contain UICommon; Addressables fallback is forbidden.` の失敗。`ContentOnly` は、あれば借用せずに `A playable Player must not start from a scene that contains UICommon.` の失敗、無ければ content（directory が無ければ失敗）。このため、開始 Scene の名前と baked の種類が食い違う exe（`bs4-runtime.json` を手で書き換えた時だけ起きる）は、どちらの向きでも stage `load-ui-common` の起動の失敗になり、別の種類として動き続けない（S4-1a で 2 つの向きを Player の実機で確かめた）。起動の順と読んだ先は、Editor と 2 つの種類の Player のどれでも次の 3 行で外から読める: 登録に成功した時に `[AppInit] Content directory registered: identity=… from=<installed|directory|units>`（`installed` は検証済みの pair、`directory` は path の指定で同梱の directory を含む。`units` は単位の起動）、`[AppInit] Bootstrap UICommon: source=<active-scene|content|addressables>`、`[AppInit] Bootstrap SceneResourceMap: source=<player-resources|content|addressables> hash=<読んだ map の GenerateHash>`。map の行の `hash=`（S4-2）は、上書きの map が読まれたことを log だけで見分ける印で、Runtime の判断には使わない（行の先頭と `source=` の値は変えていないので、先頭の一致で読む既存の読み手は壊れない）。上書きつきの起動では、上書きの登録の行（§4.7「上書きの起動の設定」）が `Content directory registered:` の行より前に出る。protected virtual の `UseRequiredPlayerFileConfiguration` は「`BeforeSceneLoad` が始まってから同じ起動の間は、副作用なしに同じ値を返す。Framework はどの時点でも何度でも読む」を契約にする（`Plan` は UICommon より前に読む）。`GetDirectoryBootstrapSceneLogicalKey`・`GetDirectoryBootstrapMapLogicalKey` は Editor の directory Play と遊べる Player の両方で、読む経路が決まった後にだけ呼ぶ。
- Editor の directory Play で `content:firstScene` があれば、directory の登録の後にその Scene をロードし、Play の間ロードしたままにする（stage `load-editor-first-scene:<Scene 名>`、ロード後に `[AppInit] Editor content directory first scene: scene=… identity=… stable=…` の 1 行）。空 Scene から始める検証 Play（[§18](18-asset-description.md)）がこれを使う。Editor では失敗しても別の Scene へ逃がさない。値を決めるのは App で、Framework は Scene 名の意味を知らない。
- **初回 Scene の経路（`RouteFirstScene`、internal）。** `AfterSceneLoad` の末尾は、Player の構成かどうかと baked の種類（§4.7「Player の種類」）から 3 値を選ぶ。`Editor`（Player の構成でない）は上の `load-editor-first-scene`。`Smoke` は動作確認の段（`RunPlayerContentSmokeAsync`: 初回 Scene の load → fixture → 初回 Scene の unload → directory close → 完了通知 `OnPlayerContentShutdownCompletedAsync`。SampleGame はここで receipt を書いて `Application.Quit(0)` を呼ぶ）。`Playable` は stage `load-player-first-scene:<Scene 名>` で初回 Scene を load し、`[AppInit] Player content first scene: scene=… identity=… kind=playable stable=…` の 1 行を Player の log に出して、load したまま起動を終える（成功の hook は無く、receipt も書かない）。分岐が読む種類は検証済みの baked の値で、環境変数や command line で重ねた後の値ではない。初回 Scene が空なら何もしない。
- **遊べる Player の終わり方。** 起動を終えた後は利用者が窓を閉じるまで動き、閉じると `Application.quitting` → `ReleaseAll` が登録したままの directory を `CompletePlayStop` で解除して exit 0 で終わる（Title と InGame の上の両方を 6000.6.9f1 の実機で確かめた。S4-1a からは UICommon と SceneResourceMap を content から保持したままで通る）。`OnApplicationQuitting` は始めに `[AppInit] Application quitting.` を Unity の log に出す。Player の log を閉じる前と閉じた後に分ける境に使える（Editor の Play の停止でも出る）。
- **起動の失敗（Player）。** `AfterSceneLoad` の例外の後始末は、Player の構成なら種類によらず初回 Scene を unload し（`UnloadsFirstSceneOnStartupFailure`）、directory を close し、派生の `OnAfterSceneLoadInitializationFailed` と `OnPlayerContentStartupFailedAsync` を**別々の** try で呼ぶ（`RunStartupFailureHooksAsync`。前者が投げても失敗の通知は必ず呼ぶ）。SampleGame の失敗の通知は、動作確認の Player なら失敗の receipt を書き、遊べる Player なら書かず、どちらでも `finally` で `Application.Quit(1)` を呼ぶ。遊べる Player の失敗は Player の log（stage と例外）と exit 1 で示す。遊べる Player は登録を UICommon より前に行うので、登録の失敗は stage `register-content-directory` で UICommon を読む前に起き、session も UICommon も無いまま後始末と通知が動いて exit 1 になる。UICommon と map を content から読んだ後の失敗では、map の handle が生きているので後始末の directory の close が `Content directory cleanup after startup failure also failed` で失敗し、log に出して通知へ進み、exit 1 で終わる（native の登録は process の終了で消える。同じ process の中で登録を解いて再試行できることは確かめていない）。**起動の段が終わらない（hang）時は fail-closed にならない。** 起動の段に時間の上限は無く、どこかの await が終わらなければ、Player は失敗も成功もしないまま動き続ける（動作確認の Player も同じ）。

## 4.7 設定の読み込み（AppConfig）

AppConfigはJSON・環境変数・コマンドラインをマージする。一般キーは後のソースが前のソースを上書きするが、**BS4 Playerのprotected keyは後述の固定値との不一致を拒否する**。JSONの取得方法もEditor / 互換とBS4 Playerで異なる。

```
優先順位（低 → 高）:
  1. JSON              … GetConfigFilePathのkey / BS4のrequired file config
  2. 環境変数          … プレフィックス付き（例: ONESM_SERVER__PORT=8080）
  3. コマンドライン引数 … --Server.Port=8080
```

### クラス構成

```
AppConfig                         … 統合クラス。型安全アクセス（GetString/GetInt/GetBool/GetFloat/GetSection）
IConfigProvider                   … プロバイダインターフェース
JsonConfigFlattener               … JSON 文字列を ":" 区切りへ展開する純粋ロジック
├── EnvironmentVariableConfigProvider … "__" → ":" 変換、プレフィックスフィルタ
└── CommandLineConfigProvider     … --Key=Value / --Key Value / --Flag 形式
Runtime.JsonFileConfigProvider    … 残存するAddressables TextAsset設定読取（整合性の未決は下記）
RequiredJsonFileConfigProvider    … BS4のbs4-runtime.jsonを必須読取・固定
```

### キー形式

| ソース | 表記例 | 内部キー |
|---|---|---|
| JSON | `{ "Server": { "Port": 8080 } }` | `Server:Port` |
| 環境変数 | `ONESM_SERVER__PORT=8080` | `Server:Port` |
| コマンドライン | `--Server.Port=8080` | `Server:Port` |

- 内部区切り文字は `:` （Microsoft.Extensions.Configuration 互換）。
- API 呼び出し時は `.` でも `:` でもどちらでもよい（内部で正規化）。
- キーは大文字小文字を区別しない。

### 使い方

```csharp
// AbstractApplicationInitializer 内で自動構築される。
// 派生クラスからは Config プロパティで参照可能。
protected override ISceneFactory CreateSceneFactory()
{
    var host = Config!.GetString("Server:Host", "localhost");
    var port = Config!.GetInt("Server:Port", 8080);
    return new MySceneFactory(host, port);
}

// カスタマイズ
protected override string GetConfigFilePath()
    => "Assets/SampleGame/Config/app-config.json"; // 現行Editor側providerはAddressables keyを取る。下記の未決に注意
protected override string GetEnvironmentVariablePrefix() => "MYAPP_";
```

### 制限事項

- JSON パーサは標準 JSON のみ対応（コメント非対応）。

### Content Directory の起動時選択

`content:runtimeMode` 未指定の Editor Play は Delivery「Use For Next Play」の verified installed pair が無ければ BeforeSceneLoad で失敗する。pair があれば directory。明示 `addressables` だけが Addressables 互換口。未知 mode は失敗する。known-good の自動適用はしない。app-config の未指定を directory に書き換えない。これは Runtime の判定で、Editor の Play ボタンの入口が Play の前に環境変数を補う経路との境界は [§35](35-declared-play-path.md)「宣言からの Play 経路」にある。
`directory` は Editor Play（verified pair または明示 directoryPath）と、専用 runtime config を組み込んだ directory Player の経路である。
未知 mode、必須値の欠損、不一致は起動失敗とし、Addressables へ暗黙 fallback しない。
BeforeSceneLoad で失敗した起動回は AfterSceneLoad を開始しない。

判定は `ContentDirectoryStartupConfiguration.Decide` が行い、単位の key → 上書きの key → Player の protected の照合 → `addressables` → installed の pair → mode の順に見る。
規則に合わない key は、その段で起動の失敗にする。後の段へ流すと、key を残したまま base だけや Addressables で始まるためである。
表現と初回 Scene は利用側の設定（Player では exe と対の baked）の値で、共有版の宣言からは取らない。installed の receipt から読むのも、照合に要る contentSet だけである。
Editor の Play か、Player の構成か、検証済みの baked、同梱の directory の起点は呼び手が渡す。

package-relative directory を使う従来経路は維持する。DIST が管理する install を使う場合は
`content:installedRevisionPath` と `content:manifestSha256` を pair で指定し、片方だけの指定は拒否する。
単位の key を使わない Player では required JSON から固定した `schemaVersion`、`runtimeMode`、`contentSet`、`buildIdentity`、
`target`、`representation`、`firstScene`、`relativeDirectory`、`probeToken`、`playerKind` を起動時に保持し、
環境変数や command line との不一致を拒否する。この protected-key 契約は Player に限り、
Editor Play は明示された install result の identity と digest を使う。遊べる Windows Player の単位起動での照合は、下の「単位に分けた revision の起動の設定」を参照。
installed override は receipt、受信した transport manifest bytes の digest、contentSet、revision、target、
全 content files を照合してから登録する。target は `StandaloneWindows64-Player` に固定する。

**上書きの起動の設定（S3-4b、Player は S4-2）:** 検証済みの base に手元で build した上書きを 1 つ重ねる時は、base の pair と今ある directory の key に加えて
`editor:contentOverlayPath`（上書きの directory の絶対 path）と `editor:contentOverlayIdentity`（上書きの build の identity）を置き、遊べる Player では
`editor:contentOverlayDigest`（上書きの directory の digest）も置く。
`ContentDirectoryStartupConfiguration.Decide` は、Player の分岐と addressables の時に構成を返さない分岐より前に、この 3 key と起動の状態から上書きの扱いを決める
（`ContentOverlayStartup.Decide`。internal、Unity を呼ばない）。Player の種類は検証済みの baked の値で、重ねた後の値ではない。
3 key のどれも無ければ今までと同じ登録。1 つでもあれば（digest だけでも）判定に入り、path と identity の 2 key とも空でなく、mode が無いか `directory` で、
installed の pair がある時だけ `Overlay` にする。重ねられる起動は 2 つで、Editor の Play（Player の構成でない）と、種類が `playable` の Player である。
遊べる Player では digest の key が必須で、無い・空なら `Content overlay on a Player needs editor:contentOverlayDigest.` で拒む。Editor の Play では digest の key は任意で、
あれば照合する（無視しない）。それ以外の設定は BeforeSceneLoad の `InvalidConfiguration` の起動の失敗にし、key を無視して base だけで始めない:
path か identity の欠け・空（`Content overlay needs both …`）、動作確認の Player（`smoke`）と、Editor の Play でも Player の構成でもない起動
（pair の有無より前に `Content overlay is only available in Editor Play Mode.`）、`addressables` と `directory` 以外の mode、installed の pair が無い
（`Content overlay can only be layered on a verified installed revision …`。exe の横の同梱の directory から起動する遊べる Player もこれに当たる）。
Player の分岐は `PlayerContentConfiguration.Resolve`（protected の照合と installed の照合）の後に、決めた `Overlay` を configuration に渡す。
`Overlay` の時、directory を登録する段（遊べる Player では UICommon より前。§4.6「起動の構成」）は、digest の値があれば native の登録より前に、
登録と同じ正規化をした path（`ContentRevisionGate.TryNormalize`）で digest を取り直して比べ、違えば `Content overlay digest does not match the overlay directory.` の
起動の失敗にする（上書きの中身は 1 つも load されない）。digest の規則は、上書きの content の directory の下の全 file を相対 path（`/` 区切り）の ordinal 順に並べ、
各 file の `<相対 path>\n<SHA-256 の小文字 16 進>\n` を UTF-8 で連ねた bytes の SHA-256（小文字 16 進）で、空の folder は数えず、root か中に reparse point
（symlink・junction）があれば辿らずに失敗にする。取り直しから native の登録までの間の書き換えは見分けない（開発用の Player で受け入れている窓）。
その後、検証済みの base の分岐が `ContentDirectorySession.RegisterVerifiedWithOverlay` で base → 上書きの順に登録する（[§13](13-resource-system.md)「base と上書きの登録契約」）。
登録の例外（上書きの directory が無い、上書きの記録と base の照合の不一致、identity が上書きの root と合わない等）も握らず起動の失敗にする。
成功すると `[AppInit] Content overlay registered: identity=… baseRevision=… path=…` の 1 行を出す（path は最後）。
key は `content:` の名前空間の外に置くので Player の protected config の照合に入らず、baked の値と installed の pair の照合（Player と同じ build の revision だけ）を迂回しない。
key の名前、digest の算法、log の marker の正本は Runtime の internal の定数と関数で、`OneStarMaker.Editor` の public の `ContentOverlayPlayConfig`
（`OverlayPathKey`・`OverlayIdentityKey`・`OverlayDigestKey`・`RegisteredLogMarker`・`PlayerFirstSceneLogMarker`（遊べる Player の初回 Scene の行の先頭）・
`ComputeOverlayDigest`）が公開し直す。host の入口はこの定数と関数を使い、文字列と算法を複写しない。
上書きを作る手順は [§18](18-asset-description.md)「上書きの build と逆引き」、SampleGame の入口（Editor の Play と遊べる Player）は [§35](35-declared-play-path.md)「宣言からの Play 経路」。
digest を置かない Editor の Play の登録は上書きの中身の hash を見ないので、build の後に上書きの directory が書き換わったことは見分けない（directory が無い時だけ失敗する）。

**単位に分けた revision の起動の設定（Editor の Play と遊べる Windows Player）。** 単位に分けた revision（[§13](13-resource-system.md)「単位に分けた revision の登録」）を bootstrap の組で始めるには、
`content:runtimeMode=directory`・`content:buildIdentity`（revision）・`content:representation` に加えて単位の 6 key を置く。`content:unitCacheRoot`（content cache の root の絶対 path）・
`content:unitContentSet`・`content:unitRevisionIndexSha256`（索引 `revision.json` の SHA-256）・`content:unitDiskBudgetBytes`（正の整数）は必須で、要求の時点の供給の取得元の
`content:unitOriginDirectory`（手元の取得元の root の絶対 path）と `content:unitOriginHttp`（http/https の絶対 URI）は少なくとも 1 つ要る（供給の無い単位の起動を、bootstrap だけで遊べる成功に見せない）。
`content:firstScene` は Editor では通常の directory Play と同じ扱いで、Player では baked の値を使う。bootstrap の組は起動が key の digest で照合した cache の索引から導く。起動前に索引の写しと bootstrap の組を cache に揃える。
`ContentDirectoryStartupConfiguration.Decide` は `ContentUnitStartup.Decide`（internal、純関数）を上書きの判定、`addressables` の早い return、通常の Player の分岐より先に呼び、Player では検証済みの baked の種類を渡す。
6 key のどれも無ければ今までと同じ分岐である。1 つでもあれば（空文字を含む）単位の設定として読み、次は全て BeforeSceneLoad の `InvalidConfiguration` の起動の失敗にし、key を無視して別の分岐で始めない:
必須の key の欠け・空・形の違い、取得元が 0、`content:runtimeMode` が `directory` でない（`addressables` と無指定を含む）、installed の pair・`content:directoryPath`・`editor:contentOverlayDigest` のどれかとの同時、上書きの 2 key（path・identity）を下の「単位の base に重ねる上書きの起動の設定」の組で置かない同時、
動作確認の Player（smoke）、Player でも Editor の Play でもない起動。遊べる Player は `editor:contentOverlayPath`・`editor:contentOverlayIdentity`・`content:unitOverlayBaseUnits` を伴う単位起動も拒む。

遊べる Windows Player が別途 publish した revision を指定するのは、owner が承認した開発・検証で明示的に起動する場合に限る。`PlayerContentConfiguration.ResolveUnits` は登録前に、baked の `content:schemaVersion`・`content:runtimeMode`・`content:contentSet`・`content:target`・`content:representation`・`content:firstScene`・`content:relativeDirectory`・`content:probeToken`・`content:playerKind` と、重ねた設定の一致を確認する。対応する schema 版、baked の空でない contentSet と `content:unitContentSet` の一致、実行ファイルの target、空でない representation と初回 Scene も確認する。設定の不一致や欠損は `InvalidConfiguration`、baked と実行ファイルの target の不一致は `TargetMismatch` になる。`content:relativeDirectory` は baked の値との一致だけを確認する。単位起動は cache の session を使い、同梱の content directory へ切り替える経路を持たない。

`content:buildIdentity` は単位起動に限り索引の revision を指定できる。`InstalledRevisionUnits.VerifyBootstrap` は cache の索引を contentSet・revision・`content:unitRevisionIndexSha256`・実行ファイルの target に照合し、bootstrap の組を登録前に検証する。この照合が保証するのは指定した索引と cache の内容の同一性・整合性までである。実際の content の表現や Player の script との互換、署名や配布元の信頼性は保証の範囲外とする。登録後の `WarnOnDeclarationMismatch` は Warning を出す。初回 Scene と要求の表現は baked の値を使う。

directory を登録する段（`ContentDirectoryStartup.RegisterAsync`）は、上書きと installed の分岐より前に単位の分岐を置き、`ContentUnitStartup.Install` が cache の索引の写しを key の digest で照合し、
bootstrap の組を検証して `RegisterVerifiedUnits` で登録し、AssetManagement に install し、要求の時点の供給（`ContentUnitSupply`。取得元の id は `content-units-directory`・`content-units-http`、
当たる順は directory → HTTP、どちらも申告を認める）を付ける。native の登録の前の失敗（写しの digest の違い、索引の contentSet・revision・target の違い、`content:buildIdentity` が索引の revision と違う、
組の単位の欠け）は何も登録しない。install の前の失敗は session を閉じ、install の後の失敗（供給の作成・付けの失敗）は AssetManagement ごと閉じてから起動の失敗にする（閉じた session を握り続けない）。
閉じる処理そのものが失敗した時も、投げるのは元の例外のままで、close の失敗は Error の log に 1 行残す（目的 build の起動の経路と同じ形）。
install・供給のどちらの段の失敗も呼び手が session を受け取る前なので、後始末の close が失敗したら、残った登録をここで保留の巻き戻し（次の登録の前の再試行。予約は解除が通るまで gate に残る）へ預け、
供給の段の失敗では AssetManagement の directory も外す（呼び手の起動の失敗の後始末は AssetManagement の directory を閉じない）。目的 build の起動の経路の install の失敗の後の close の失敗は、
Error の log を残して元の例外を投げ直すが、残った登録を預けない（session の持ち主が居なくなる。program の U11 の (ao)）。
成功すると `[AppInit] Content directory registered: identity=<revision> from=units bootstrap=<名前の列>` の 1 行を出し（名前の列は `Install` が返った時点で登録済みの全単位で、上書きのある起動では下の「単位の base に重ねる上書きの起動の設定」の起動の組の残りを足した後の値になる。bootstrap の組そのものは入口の record の `bootstrapUnits` で読む。S4-4b-8 の実測）、route の行（`[AppInit] Content resolution: wired=true provider=registered-content-units …`）は
単位の供給元の id と identity を出す。単位の session の宣言（下の「宣言と config の不一致」の比較の相手）は `common` の単位の宣言である。
key の名前の正本は Runtime の internal の `ContentUnitStartup` で、SampleGame の入口は単位の 6 key の同じ文字列を書き、同じ集合であることを test で照合する（6 key を Framework の Editor が公開し直す定数は無い）。
Editor の入口がこの key を置く規則は [§35](35-declared-play-path.md)「単位に分けた revision の入口」。SampleGame の Windows Player の検証は `SAMPLEGAME_` の環境変数で明示する。既存の Player build の target は `StandaloneWindows64-Player` で、Player の単位起動用の Editor の menu は設けていない。Editor Play と Windows Player の検証の条件と観測は [実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) を参照。

**初回 Scene の後の先読み。** 単位に分けた revision を Editor の Play または遊べる Windows Player で起動し、初回 Scene の load が成功した後に、起動処理が `ContentUnitStartup.StartPrefetch(session)` を 1 回呼ぶ（遊べる Windows Player では、下の記録と回収の後）。供給は未登録の単位を索引順に cache へ取り、登録は要求の時点で行う。先読みを始める条件は単位 session と初回 Scene の load 成功で、smoke は専用の起動経路を通る。Editor の上書き付き起動では上書きの層を載せた後に先読みを始める。先読みの失敗は供給の warning に記録し、起動は続く。取得と登録の規則は [§13](13-resource-system.md)「単位の追加」を参照。

**遊べる Windows Player の起動成功の記録と回収（S4-5c）。** 単位の Playable では、起動で要求した初回 Scene の同じ個体が利用可能になり service が公開され、session が受付中かつ起動が未取消の時に、その時点までに登録した単位と revision・索引 digest を成功根へ保存する。成功根の更新が `Written` の時だけ、session の lease を保ったまま worker で `Trim` を行う。保存・回収の結果は別々に記録し、session が受付中かつ未取消なら先読みに進む。保持の持ち主と回収の規則は [§13](13-resource-system.md)「根」を参照。

initializer は `CreateSceneFactory` の直前に、起動ごとの `ContentReadiness` を作る。`ContentReadiness` は呼び出しのたびに、その起動の持ち主が今持つ session を見る。SampleGame はこれを Title に渡し、スタート押下後の遷移前に `EnsureAllAsync` の結果を待つ。待機は最大 120 秒で、連打は待機と遷移の間に無視する。失敗・時間切れでは Title に留まり、再試行を案内する。退場・破棄で待機を取り消し、遅れて届いた結果による画面更新や遷移を抑える。[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) に Editor と Windows Player の観測条件を記す。

開いた Scene の複製の単位を揃える段（S4-4b-8）: 単位の session で snapshot の計画が複製を要求する時（`RequestsSnapshotScenes`）、initializer は複製を load する段 `intake-editor-snapshots` の前に段 `ensure-snapshot-units` を置き、その完了を待ってから取り込みと要求へ進む（並行に起こさない）。
段は internal の `ContentUnitStartup.EnsureSnapshotUnitsAsync(session, identities, representation, token)` を呼び、要求する複製の identity ごとに索引の `FindUnitOf(Scene, identity, representation)`（表現は起動の設定の表現で、その表現の entry が無ければ Full。loader の単位の供給元と同じ引き方）で単位を引き、登録済みでない単位を索引の順に重複なく供給の `EnsureRegisteredAsync` で揃える（祖先は供給が足す。cache にあれば取得元を開かない）。
複製の load は loader の準備を通らないので、この段が無いと、複製の Scene の付随 asset の直接の読みがその単位の未登録で `EntryMissing` になりうる（[§13](13-resource-system.md)「単位に分けた revision の供給元」の「直接の経路は取得しない」）。索引に無い identity（base に無い新しい Scene の複製）は飛ばす。
供給の失敗は起動の失敗にする（複製を load する前なので、片付ける複製は無い）。Play の終了による取消は今の起動と同じく取消で、単位の session に供給が付いていない時は `InvalidOperationException` の起動の失敗にする。単位の session でない時と複製を要求しない時は段を置かない。
段の終わりに `[AppInit] Editor play snapshot units: ensured=<揃えた単位の名前を , で連ねた値、無ければ -> skipped=<索引に無い identity の数>` の 1 行を出す（取り込みの行より前。要求の中の祖先の load でも供給の行は出るので、揃えた段が取り込みより前に走ったことを外から読めるのはこの行だけである）。
上書きのある起動では、この段は上書きの層の後に走り、足す単位は後から足す単位と同じ扱いになる（上書きの root と native の id が重なれば今の追加の検査が `EntryAmbiguous` で拒む）。SampleGame の実データの Play は [実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「SampleGame の単位の base に重ねる Play（Editor、6000.6.9f1）」。

**単位の base に重ねる上書きの起動の設定（S4-4b-4）:** 単位に分けた revision の Editor の Play に手元の上書きを 1 つ重ねる時は、単位の 6 key に加えて上書きの 2 key（`editor:contentOverlayPath`・`editor:contentOverlayIdentity`）と
`content:unitOverlayBaseUnits`（上書きの層より前に登録する単位の組。上書きの計画の `RequiredBaseUnits` の名前を登録の順に `,` で連ねた値で、bootstrap の組を含むので空にならない）を置く。3 つは組で、欠けを空と読まない（fail closed）。
判定は `ContentUnitStartup.Decide` に集め、上から順に当てる: 単位の 6 key も新しい key も無ければ今までの分岐（上書きの判定・目的 build の起動へ進む）。単位の 6 key が無く新しい key がある、単位の key があり上書きの 2 key が無く新しい key がある、上書きの 2 key の片方だけ、
上書きの 2 key があり新しい key が無い、path か identity が空・空白、新しい key の値が空文字・空の要素（`a,,b`）・重複・単位の名前の形でない要素を持つ、は全て BeforeSceneLoad の `InvalidConfiguration` の起動の失敗にする（新しい key だけの config も、目的 build の判定へ流さずに拒む）。
値の単位が索引に在り bootstrap の組を全て含むことは、索引を読む `ContentUnitStartup.Install` が native の登録の前に確かめ、外れれば何も登録しない起動の失敗にする（値の中の bootstrap の単位の位置は見ない）。
`editor:contentOverlayDigest` は今のまま単位の key と排他で、単位の判定が今までの分岐でない時は `ContentOverlayStartup.Decide`（installed の pair を要る上書きの判定）を呼ばない。
起動の段は `ContentUnitStartup.Install` の中で順に進む: (1) bootstrap の組を登録し、AssetManagement に install して供給を付け、呼び手から受けた `onInstalled(session)` を呼ぶ（`ContentDirectoryStartup` はここで session を持ち、以後の Play 停止と起動の失敗の後始末がこの session を今の経路で解除する）。
(2) 新しい key の値から bootstrap の組を除いた各単位を値の順に供給の `EnsureRegisteredAsync` で足して待ち（祖先は供給が足す。cache にあれば取得元を開かない。取消は initializer の token）、その後に上書きの層を足す（[§13](13-resource-system.md)「単位の base に重ねる上書き」）。
どの段も最初の Scene と asset の load の前に終わる。上書きの設定がある時は `onInstalled` を必須にし（無ければ native の登録の前に `InvalidConfiguration`）、(2) の失敗（供給の取得の失敗、上書きの層の失敗）は起動の失敗で、受けた呼び手が今の起動の失敗の経路で session を閉じ（close の解除が失敗したら Play 停止の解除と巻き戻しの保留に渡す）、
単位だけの Play へやり直さない。(2) の待ちの間の Play 停止は、session の停止が供給を止めて待ちを終わらせ、登録と gate を今の経路で返す。
成功すると単位の登録の行に加えて上書きつきの登録の行（`[AppInit] Content overlay registered: identity=… baseRevision=<revision> path=…`）を出し、route の行は単位の供給元に加えて ` overlayProvider=registered-content-overlay` を書く。
Runtime が network から起動しない契約（[§13](13-resource-system.md)「DIST transport と disk cache の境界」）は変わらない（取得元の列は起動の key で渡され、Play の途中の取得と同じ供給の口を通る）。新しい key の名前の正本は `ContentUnitStartup.UnitOverlayBaseUnitsKey` で、`ContentOverlayPlayConfig.UnitOverlayBaseUnitsKey` が公開し直す。
入口がこの key を置く規則は [§35](35-declared-play-path.md)「単位に分けた revision の入口」の「重ねる経路」、実測は [実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「単位の base に上書きを重ねる（Editor、6000.6.9f1）」。

Editorのdirectory sessionと遊べる Player の session はAfterSceneLoadでUICommon / SceneResourceMapより先に登録する（§4.6「起動の構成」）。起動時に選んだ
representation は Scene lifecycle の間固定する。通常の Editor directory Play と遊べる Player は UICommon Scene と
SceneResourceMap を Content Directory の bootstrap entry（SampleGame 固定 logical key）から読む。
UICommon / SceneResourceMapのAddressablesロードは明示`addressables`互換起動だけが使う。config読取には下記の実装整合の未決がある。
動作確認の Player は生成した `UICommon` bootstrap Scene と graph metadata（`Resources/BS4/<identity>/` の写し）、
`StreamingAssets/bs4-runtime.json` を使い、サービスの開始の後に対応する local content directory を登録して論理初回 Scene を
ロードする。遊べる Player は commit した空の開始 Scene と `StreamingAssets/bs4-runtime.json` だけを使い、UICommon と map を exe に写さない
（build の検査は [§18](18-asset-description.md)「Runtime の Content Directory 解決とロード」）。
この Player mode は開始 Scene の runtime 名（ordinal に `UICommon` か `PlayablePlayerStart`。SampleGame の `IsBs4PlayerMode`、名前の定数は
`DirectoryBootstrapKeys`）と Player 実行で latch し、環境変数や command line だけでは有効にならない。marker を `bs4-runtime.json` の有無にしないのは、
file が欠けた exe が Player の構成でなくなり Addressables の起動へ落ちる（fail-closed を弱める）ためである。種類（`content:playerKind`）は
baked を読む前に決まる latch の材料にできないので、開始 Scene の名前と種類の食い違いは §4.6 の UICommon の規則が起動の失敗にする。

**Player の種類（`content:playerKind`、S4-1）:** coordinator が `bs4-runtime.json` に `smoke` か `playable` を書く。key は必須で、
無い・空・この 2 つ以外（大小違いの `Playable` を含む）は `InvalidConfiguration` の起動の失敗にする。`PlayerContentConfiguration.Resolve` は
他の protected key と同じく、baked の**生の値**と重ねた後の `GetString("content:playerKind","")` を ordinal に比べる（enum に直した値と比べない）ので、
環境変数で種類を切り替えた起動は `Protected Player content configuration was overridden.` で失敗し、別の種類として動き続けない。
失敗の通知は `ReleaseAll` の後に呼ばれて baked が残らないので、`BuildConfig` は `bs4-runtime.json` を読んだ直後（必須の検査より前）に
生の値が ordinal に `playable` の時だけ種類を `Playable` に latch し、派生に protected `IsPlayablePlayerKind` で見せる（latch は起動ごとに
`BootstrapBeforeSceneLoad` の冒頭で `Smoke` に戻し、`ReleaseAll` では消さない）。このため、**`bs4-runtime.json` を読めなかった（file の欠け・壊れ）か
`playerKind` が欠け・不正な値の Player は、遊べる Player として build したものでも動作確認の失敗の receipt（`bs4-smoke-receipt.json`）を書く。**
今の coordinator は種類と同じ build の exe と対で baked を書くので、この形は file を手で壊した時にだけ起きる。
遊べる Player は `artifacts/playable/`（transport・work・players）に出し、動作確認の Player の `artifacts/bs4/` と混ぜない。
content は probe の無い `spring-full` で、`probeToken` は空である。

**`bs4` の名を改名しない理由:** `bs4-runtime.json`、`Resources/BS4/`、`.bs4-owner`、`bs4-smoke-receipt.json`、SampleGame の bootstrap の latch（`_useBs4PlayerMode`）は
遊べる Player も使うが（遊べる Player の `Resources/BS4/<identity>/` には所有の印だけが入る）、改名しない。動作確認の Player の receipt と出力の名前は、repo の外で BS4 の Player を起動して receipt を読む担当と
Artifacts の Player の保存の経路（`build collect`）が名前で読む契約で、改名するとそれらが黙って変わるためである。

事前検証の結果は利用 lease ではない。directory session は登録 reservation を取得した後に
installed revision を再検証し、成功した場合だけ native 登録へ進む。登録、発行済み native operation、
root、token、drain、unregister は引き続き `ContentDirectorySession` が所有する。

動作確認の Player（`smoke`）の正常終了は、UICommon ready、directory 登録、初回 Scene stable、代表 Object の
load / instantiate / verify / destroy / release、初回 Scene unload、directory close の順序を完了してから
行う。完了段階は immutable snapshot と schema v2 receipt に記録する。この段の列（`PlayerContentStage`）は動作確認の Player の receipt 専用で、
起動の汎用の時系列ではない。遊べる Player は登録を UICommon より前に行うが、列への `ContentDirectoryRegistered` の追加はサービスの開始の後の位置のままなので、
遊べる Player の進捗や診断にこの列を使うと、実際の登録と記録の順が逆になる。fixture failure でも instance と
handle を finally で回収し、実際に完了した段階だけを記録する。

診断用 hold は代表 Prefab の検証後から destroy 前までに限り、有限 deadline と明示 signal で解除する。
失敗、取消、timeout の場合も instance と handle は既存の `finally` で回収する。

**directory mode の Addressables 封鎖:** Editor は mode を決めるために config を Addressables で 1 回読む（`BuildConfig()` の `JsonFileConfigProvider`、SampleGame の `GetConfigFilePath()` は Addressables key）。これが directory mode で Addressables を使う唯一の例外である。`ContentDirectoryStartup.Begin` は、構成が directory と決まった直後に `AssetManagement.SealAddressables()`（internal）が backend を `SealedAssetBackend` に 1 回だけ差し替え、以後の取得系（同期・非同期ロード、Scene ロード、instantiate）はどの公開 member から到達しても `InvalidOperationException` で拒否する。`Release` / `UnloadSceneAsync` は内側へ通す。backend を経由しない経路も閉じる: 封じる時点で in-flight があれば例外、resident cache の Addressables 由来 entry を落とし、registry はその時点の address key（config の `TextAsset`）以外を返さない。起動ログに封じた 1 行を出す。Addressables mode では封じない。BS4 Player は config を required JSON から読むので封じる前にも Addressables を使わない。封じの対象は `IAssetManagement` の Addressables の取得経路である。Editor snapshot の取り込み（§4.6）は `IAssetManagement` を通らない Editor 専用の別の口で、Play の前に宣言した複製だけを照合つきで読み、失敗は起動の失敗にする。封じの位置・強さ・許可する key はこの口のために変えない。

**宣言と config の不一致:** directory 登録後、root の `Declaration`（[§18](18-asset-description.md)）の runtime key=value を config と、表現の主値を実効表現と比べ、違いがあれば key と両方の値を Warning 1 行で出す（`ContentDeclarationMismatch`。不透明な文字列の比較で、値の意味は解釈しない）。目的違いの directory を Play したことが 1 行で分かる。

## 4.8 起動時 Scene Variant と職種 companion set

Scene payload の Variant と Cell 職種のロード集合は、**起動時に一度だけ**決まる。Play Mode / Player の実行中に切り替えない。反映には再起動が必要。

### Scene Variant

**通常directory経路:** 最終的な表現は`content:representation`の`Full` / `Whitebox`を使う。Content buildで同梱し、Deliveryのverified installを選択して起動する。BS4 Playerではrequired configの固定表現と一致させる。active `BuildVariantProfile`を通常経路の選択手順にしない（[§18](18-asset-description.md) / [§20](20-variant-checkout-workflow.md)）。

**Addressables互換経路:** `ResolveSceneVariant()`でnon-nullの文字列を解決する。nullは拒否し、空文字`""`はProductionの正当なdefault payloadとする。以下の優先順位・profile規則はこの互換設定の説明である。

優先順位は既存 AppConfig と同じ（低 → 高）:

```
JSON `assets:sceneVariant`  <  環境変数  <  コマンドライン
```

- key 欠落時は空文字。trim や大小文字変換はしない。
- Player は AppConfig だけを読む。Editor resolver をコンパイルしない。
- 宣言からの Play As（[§18](18-asset-description.md)）は、Variant を環境変数 `SAMPLEGAME_ASSETS__SCENEVARIANT` に置く（接頭辞は Play の入口の登録の値。[§35](35-declared-play-path.md)「Play の入口の host 登録」。`Full` は置かず、app-config の下位の層が空であることを Play の前に確かめる）。profile が選ばれている時、同じ key が外の環境やコマンドラインにある時は Play の前に拒否する。置いた値は 1 回の Play の後に戻す。
- Editor では active `BuildVariantProfile.SceneVariant` が config より優先する。`SceneVariantRuntimeBridge.EditorSceneVariantResolver` の戻り値 `null` は active profile なし（config へ戻る）、`""` は Production profile の明示選択。この二つを混ぜない。directory Play の representation は `content:representation` だけを使い、profile SceneVariant を暗黙入力しない。
- Player の通常経路は BS4 coordinator。旧 `VariantPlayerBuild` メニューは案内のみで `app-config.json` を書き換えない。
- 空でない `BuildVariantProfile.SceneVariant` は、同 profile の whitelist に ordinal 完全一致で含まれなければ settings / Editor startup を失敗させる。不整合を default へ隠さない。

`Production.asset` の Scene Variant は空、whitelist に Whitebox を含めない。`WorldWhitebox.asset` は Scene Variant `Whitebox`、whitelist は `""` と `"Whitebox"`。

**旧profile検証の未決:** 現行`InitializeAfterSceneLoad()`はdirectory表現を上書きする前に`ResolveSceneVariant()`を呼ぶ。Editor resolverは`DeveloperVariantSettings.GetActiveSceneVariant()`で旧profileを検証するため、不正な旧profileがdirectory起動へ影響する可能性がある。これは静的な不一致候補で、Unity再現・修正判断は未実施。有効な旧profileを通常起動の新しい必須条件にはしない。

### 職種 companion set

`AppInitializer.CreateSceneFactory` は `world:cellCompanionSet` を SceneDirector 構築前に一度 parse し、immutable な集合を `GameSceneFactory` → `InGameSession` → `SessionCellCompanionLoadDriver` へ constructor 注入する。static な可変状態は使わない。

| 値 | 含める職種 |
|---|---|
| `Full`（key 欠落時の既定） | Environment + Lighting + VFX + Events |
| `Planner` | Events |
| `Lighting` | Environment + Lighting |
| `VFX` | Environment + Lighting + VFX |

空・空白・大小文字違い・未知値は `FormatException` で起動失敗。暗黙に Full へ戻さない。invalid config のあと、Framework はロード済み UI / map / App owner asset を release する。
