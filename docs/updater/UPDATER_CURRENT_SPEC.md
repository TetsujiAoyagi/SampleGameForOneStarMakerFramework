# Updater current specification

## 概要

このドキュメントは、現在の Updater 実装を **final 名だけ** で整理した仕様書です。

視覚メモ（現状 AA / 理想・LayerClock 構想）: [UPDATE_SYSTEM_CURRENT_VS_IDEAL.md](UPDATE_SYSTEM_CURRENT_VS_IDEAL.md)

Updater は次の 3 つを一体で扱います。

1. `UpdateLayer` ごとの更新順制御
2. managed `IUpdateElement` と native `TState` の統一実行
3. フレーム終端での main-thread apply と実行構成変更反映

## 主な構成

### Foundation

- `World`
  - `UpdateCoordinator`
  - `LayerOrderComparer`
- `Layers`
  - `UpdateLayer`
- `Apply`
  - `MainThreadApplyProcessor`
  - `MainThreadApplyHandleBuffer`
  - `MainThreadApplyCommandBuffer`
- `Elements`
  - `UpdateElementRegistry`
- `Configuration`
  - `ExecutionConfigurationCommandKind`
  - `ExecutionConfigurationCommand`
  - `ExecutionConfigurationQueue`
  - `ExecutionConfigurationDispatcher`
- `Native\Pipelines`
  - `NativePipelineCatalog`
  - `NativeExecutionPipeline`
  - `NativeExecutionRuntime<TState>`
- `Native\Registries`
  - `NativeStateRegistry<TState>`

### Runtime

- `Api`
  - `UpdateSystemRuntime`
- `Hosting`
  - `UpdateSystemHost`
  - `UpdaterDriver`
- `Adapters`
  - `UpdateBehaviourAdapter`

## コンポーネント責務

| コンポーネント | 役割 |
| --- | --- |
| `UpdateSystemHost` | Unity 側の寿命管理、driver の設置、activation 解禁制御 |
| `UpdaterDriver` | `Update` / `LateUpdate` を Updater のフレーム進行へ変換 |
| `UpdateCoordinator` | layer、native pipeline、apply、実行構成変更の統括 |
| `UpdateLayer` | managed element 群の保持、pending/active 管理、実行順維持 |
| `UpdateElementRegistry` | `UpdateHandle` と `IUpdateElement` の対応、同期ポリシー管理 |
| `MainThreadApplyProcessor` | dirty handle と apply command をフレーム終端で適用 |
| `ExecutionConfigurationQueue` | owner thread で処理すべき構成変更要求の集約 |
| `ExecutionConfigurationDispatcher` | register / unregister / reorder を layer と pipeline へ配布 |
| `NativePipelineCatalog` | native pipeline の追加、削除、layer 別走査 |
| `NativeStateRegistry<TState>` | native state の正本管理 |
| `JobSystemUpdateProcessorBackend<TState, TProcessor>` | native state を JobSystem で並列更新 |

## フレーム進行

1 フレームは次の順序で進みます。

1. `ActivatePendingRegistrations()`
2. `RunUpdate(...)`
3. `RunLateUpdate(...)`
4. `ApplyMainThreadChanges()`
5. `ApplyStructuralChanges()`

`UpdaterDriver` がこの順序を固定し、`UpdateCoordinator` が各フェーズの実体を実行します。

### Update / LateUpdate の意味

- `RunUpdate(...)`
  - 各 layer の `Update` フェーズを実行する
  - native pipeline と managed element は同じ `UpdateFrameContext` を共有する
- `RunLateUpdate(...)`
  - 各 layer の `LateUpdate` フェーズを実行する
- `ApplyMainThreadChanges()`
  - native 側から publish された dirty handle と command を main thread で反映する
- `ApplyStructuralChanges()`
  - 登録、解除、並び替え要求を owner thread で確定する

### 例外の扱い

managed element の `OnElementUpdate` / `OnElementLateUpdate` が投げた例外は、種類によらず、その element の中に留めます。
同じ layer の後続の element、後の layer、`ApplyMainThreadChanges()`、`ApplyStructuralChanges()` は同じフレームで続きます。

- 捕まえるのは、既定の backend `SequentialUpdateExecutionBackend` の element 1 件の呼び出しです。`UpdateCoordinator` と `UpdateLayer` は捕まえません。managed element を実行する backend を別に作るなら、その backend が element ごとに例外を隔離する責任を持ちます。
- 例外 1 回につき、Unity のログ（`Debug.LogError`）と `ILogger<UpdateCoordinator>` へ 1 件ずつ出します。どちらも element の型、handle（`slot:generation`）、phase、layer、frame と例外を含みます。間引かないので、毎フレーム投げる element は毎フレーム記録されます。
  - Unity のログへ直接出すのは、[Architecture 10.7](../../unity/Assets/Docs/Architecture/10-coding-rules.md#107-ログ) の「`Debug.LogError` を直接使用しない」の例外です。`ILogger` の出力は Console と Player.log に出ないので、`ILogger` だけにすると失敗が開発者の手元と Unity の test から見えなくなります。
  - `ILogger` は `UpdateCoordinator.SetLogger(...)` で結びます。製品の起動では、logger factory を作った直後に結びます。結ぶ前と、logger factory の破棄の後の例外は、Unity のログだけを保証します。
  - 記録の失敗（logger が投げる、例外の情報を読めない、handle を取れない）でも、後続の element は止まりません。handle を取れない時は `handle=unknown index=<batch 内の位置>` と出します。
  - `ILogger` の先の formatter は例外を logger の worker で読み、そこで投げると行が丸ごと消えます。元の例外の object を渡すのは、`InnerException` の連なりのどれも `Message`・`StackTrace`・`ToString()` を override していない時（連なりは 32 段まで）だけです。他の例外（`ArgumentException` など、override を持つ BCL の例外を含む）は、element を実行した thread で読んだ文字列だけを持つ代わりの例外にして渡します。
    - JSON の `Exception.Name` は代わりの例外の型になり、元の型名は `Exception.Message` の先頭に入ります。33 段目からは省き、省いた印を `Message` に付けます。
    - Unity のログと、代わりの例外の `ToString()` は、元の `ToString()` の全文です。それを読めない時だけ、読めた部分（型名、`Message`、`StackTrace`）をつなげた文字列になります。一番外側と内側の例外が合わせて 256 件を超える時は、全文を作ると stack が溢れうるので元の `ToString()` と override された `Message`・`StackTrace` を呼ばず、どちらの記録も 32 段で切った写しから作ります。
- 投げた element は止めず、登録も外しません。同じフレームの LateUpdate も次のフレームも呼びます。
- 続ける事は、状態の整合の保証ではありません。投げた element は、途中までの変更を持ったまま次に呼ばれます。失敗の後に続けてはいけない element は、自分で例外を捕まえて止まってください。

次の例外は留めず、呼び出し元へ伝播します: `OnElementStart`、native pipeline の実行、main-thread apply、構造変更の適用、backend へ渡した batch の誤り（不正な phase、null の要素、要素のリストが投げる例外）。
`OnElementStart` が投げると、同じ回の残りの活性化と、そのフレームの `RunUpdate(...)` は走りません。

既知の限界:

- 例外の `ToString()` が空の文字列を返すと、Unity のログは識別の行だけになり、例外の型名は出ません。
- 件数を数えるのは `InnerException` と `AggregateException` の内側だけです。`ArgumentOutOfRangeException.ActualValue` に入れた例外や、override した `ToString()` が自分で深く再帰する例外は数えないので、極端に深いと stack が溢れます。
- `AggregateException` を何重にも入れ子にすると、256 件の内側でも全文を作る時間が急に伸びます（Unity 同梱の Mono 単体で、128 段は約 1 秒、200 段は 5 秒以上）。その間フレームは止まりますが、後続の element は同じフレームで走ります。

例外が無いフレームは managed heap を確保しません。
これを見る test は `ProfilerRecorder` の `GC.Alloc` で数え、先に陽性対照で確保を検出できる事を確かめます。`GC.GetAllocatedBytesForCurrentThread` は、Unity 同梱の Mono（6000.6.9f1）で 4 MB を確保しても差が 0 だったので（2026-12-30）、確保が無い事の確認に使いません。

## データモデル

### `UpdateLayer`

`UpdateLayer` は次の状態を持ちます。

- `LayerId`
- `LayerOrder`
- `IsPaused`
- `TimeScale`
- pending 登録集合
- active 実行集合
- pending removal 集合

layer は managed element の順序付き集合を持ち、activation 時に pending を active へ昇格します。

### `UpdateHandle`

`UpdateHandle` は `UpdateElementRegistry` 上の参照キーです。

- element 登録時に採番される
- native state から main-thread apply 対象を指す
- unregister 後は registry から解決できなくなる

### `UpdateElementSyncPolicy`

`UpdateElementSyncPolicy` は handle 解決先 element に対して許可する同期経路を表します。

- `AllowMainThreadApply`
- `AllowFullSyncFallback`

## 登録フロー

### managed element 登録

`UpdateCoordinator.RegisterElement(layerId, element, layerOrder, executionOrder)` を使います。

仕様:

- `element` は registry へ登録され、`UpdateHandle` を得る
- 同一 element の二重登録は許可しない
- 登録直後は pending 状態
- `ActivatePendingRegistrations()` 後に active 実行列へ入る

直接登録で層が増えても、活性化・Update・LateUpdate の各走査は処理中の層の次から続けます。
処理中の層より後に追加した層は同じ走査の対象です。前に追加した層には次の走査で到達します。
並びは layerOrder、同順位なら ID の序数順です。

- managed の Start は層ごとの活性化開始時に pending だった要素だけに届きます。Start 中に未処理の層へ直接登録すると同じ活性化で開始できます。
- Update または LateUpdate 中に直接登録した managed 要素は、登録先の層を次に活性化するときに Start します。native はその段で未処理の層に直接登録すると同じ段で実行され得ます。
- キューを介した要求の取り出し時点は変わりません。活性化を入れ子で呼んだ場合も、外側の走査の位置は独立です。

### native pipeline 登録

2 段階で扱います。

1. `RegisterNativePipeline(pipelineId, registry, backend, layerId, layerOrder)`
2. `RegisterNative(pipelineId, element, initialState, executionOrder, syncPolicy)`

仕様:

- pipeline は `NativePipelineId` で識別する
- `NativeStateRegistry<TState>` が state 正本を保持する
- 必要時だけ dirty handle を publish し、main thread で element を同期する

## main-thread apply

native 側は直接 Unity オブジェクトへ触れず、apply 要求を publish します。

`MainThreadApplyProcessor` は次を処理します。

1. dirty handle を取り出す
2. registry から element と policy を解決する
3. `AllowMainThreadApply` がある要素へ apply を流す
4. command buffer に積まれた apply command を順に実行する

これにより、native 更新と Unity main thread 更新を分離します。

## 実行構成変更

実行中の登録変更は即時反映せず、`ExecutionConfigurationQueue` に積みます。

`ApplyStructuralChanges()` では `ExecutionConfigurationDispatcher` が次を解釈します。

- `Register`
- `Unregister`
- `Reorder`

反映先は layer と native pipeline の両方です。これにより、実行中の列挙を壊さずに構成変更を確定できます。

## Runtime 側の役割

### `UpdateSystemHost`

- `UpdateCoordinator` を生成、保持、破棄する
- `UpdaterDriver` を常駐 GameObject に接続する
- activation を解禁するかを、判定のたびに接続した `SceneDirector` の今の事実（internal の `HasSceneInTransition`: `SceneBase` を持ち、終わっていない個体のうち、閉じているか、状態が `Stable` でない物が在るか）から決める。Scene の通知を積み上げた写しは持たない。未接続の間と、接続した Director の閉鎖の後は解禁しない。解放の失敗で終わった Scene（`ReleaseFailed`）は解禁を止めない
  - gate は全体で 1 つである。どれか 1 つの Scene が遷移の途中なら、全部の新しい Element の活性化を止める（Scene ごとの gate は無い）。個体が閉じてから終わるまで（子孫の終わりを待つ、状態が `Stable` のままの区間を含む）と、ロードの途中で閉じて `LoadCanceled` に居る間も途中と数える。受理しただけで親や同じ名前の旧い世代を待つ個体は数えない
  - 解禁の要求の印は、`UpdateSystemRuntime.RegisterElement` の成功、`BindSceneDirector`、`SceneEvent.Added` の通知で立ち、解禁した読み取りで下りる。閉じた gate の読み取りは印を消さない。`Coordinator` へ直接登録した Element は、次の `Added` か次の `RegisterElement` で活性化される
  - test の `TestableSceneDirector` が持つ「通知を積み上げた旧い規則の写し」と `SceneDirectorTestBase` の `TearDown` の突き合わせは、この判定へ移した時の移行の証拠で、恒久の契約ではない。恒久の契約は `SceneUpdateActivationGateTests` が持つ。Director の出口か通知を変える後続の変更は、写しと突き合わせを消して良い
  - `SceneEvent` の状態の通知への依存は、gate からは無くなった。`VfxSystem` は `StateChanged(PreUnloading)`・`StateChanged(LoadCanceled)` を Unity の unload の前に受ける事に依って Scene 所有の instance を壊すので、通知を出さない終わり方を足す時はこちらを確かめる（[05 章 §5.12](../../unity/Assets/Docs/Architecture/05-scene.md#512-scenedirector-observableイベント監視) の発火ポイント）
- `UpdateSystemRuntime` を install / uninstall する

### `UpdateSystemRuntime`

ゲームコードから Updater を使うための静的入口です。

主な責務:

- `UpdateSystemHost` へのアクセス集約
- element / native 登録 API の公開
- host 未導入時の誤用防止

## 公開 API の要点

### `UpdateCoordinator`

- `RegisterElement(...)`
- `UnregisterElement(...)`
- `RequestElementApply(IUpdateElement element)`
- `RequestElementApply(UpdateHandle handle)`
- `RegisterNativePipeline(...)`
- `RegisterNative(...)`
- `RunUpdate(...)`
- `RunLateUpdate(...)`
- `ApplyMainThreadChanges()`
- `ApplyStructuralChanges()`
- `SetLogger(ILogger<UpdateCoordinator> logger)`

### `UpdateSystemRuntime`

- host 導入後に使用する静的 facade
- managed / native 登録を外部コードから呼び出す入口

## シーケンス図

### 1. managed element 登録から初回実行まで

```mermaid
sequenceDiagram
    participant Caller
    participant Runtime as UpdateSystemRuntime
    participant Host as UpdateSystemHost
    participant Coordinator as UpdateCoordinator
    participant Registry as UpdateElementRegistry
    participant Layer as UpdateLayer
    participant Driver as UpdaterDriver

    Caller->>Runtime: RegisterElement(...)
    Runtime->>Host: Coordinator
    Host->>Coordinator: RegisterElement(...)
    Coordinator->>Registry: Register(element, syncPolicy)
    Registry-->>Coordinator: UpdateHandle
    Coordinator->>Layer: EnqueuePendingRegistration(...)
    Driver->>Coordinator: ActivatePendingRegistrations()
    Coordinator->>Layer: ActivatePendingRegistrations()
    Driver->>Coordinator: RunUpdate(...)
    Coordinator->>Layer: RunManaged(Update)
```

### 2. native state 更新から main-thread apply まで

```mermaid
sequenceDiagram
    participant Driver as UpdaterDriver
    participant Coordinator as UpdateCoordinator
    participant Catalog as NativePipelineCatalog
    participant Backend as JobSystemUpdateProcessorBackend
    participant Registry as UpdateElementRegistry
    participant Apply as MainThreadApplyProcessor
    participant Element as IUpdateElement

    Driver->>Coordinator: RunUpdate(...)
    Coordinator->>Catalog: RunLayer(...)
    Catalog->>Backend: ExecuteNative(...)
    Backend-->>Coordinator: dirty handle publish
    Driver->>Coordinator: ApplyMainThreadChanges()
    Coordinator->>Apply: Flush pending applies
    Apply->>Registry: Resolve(handle)
    Registry-->>Apply: element, syncPolicy
    Apply->>Element: ApplyMainThreadChanges()
```

### 3. 実行中の構成変更反映

```mermaid
sequenceDiagram
    participant Caller
    participant Coordinator as UpdateCoordinator
    participant Queue as ExecutionConfigurationQueue
    participant Driver as UpdaterDriver
    participant Dispatcher as ExecutionConfigurationDispatcher
    participant Layer as UpdateLayer
    participant Catalog as NativePipelineCatalog

    Caller->>Coordinator: Register / Unregister / Reorder request
    Coordinator->>Queue: Enqueue(command)
    Driver->>Coordinator: ApplyStructuralChanges()
    Coordinator->>Queue: Drain()
    Queue-->>Coordinator: commands
    Coordinator->>Dispatcher: Dispatch(commands)
    Dispatcher->>Layer: Apply layer-side changes
    Dispatcher->>Catalog: Apply pipeline-side changes
```

## 実装上の前提

- Unity main thread に触る処理は `ApplyMainThreadChanges()` に集約する
- 実行中の列挙を壊す変更は `ApplyStructuralChanges()` まで遅延させる
- native state を正本とし、必要な場合だけ element を同期する
- final 名だけを公開面として扱い、互換名は実装に残さない
