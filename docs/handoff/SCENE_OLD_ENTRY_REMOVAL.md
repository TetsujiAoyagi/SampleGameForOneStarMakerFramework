# Scene の旧い入口を消す（program の「次の作業」の 7）

## 0. メタデータ

- type: `slice`
- status: `A`（A3 統合案、revision 1。未凍結）
- branch: `claude/scene-old-entry-removal`（PR の base は `develop`）
- implementation base commit: 未定（計画の base は `9cb1ec8a`。B の base は §4 の順の条件が揃った時の `develop`）
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `high`（公開 API の削除、`SceneBase` と `ISceneFactory` の引数の変更、起動処理の変更）
- owner: root
- created: 2026-12-26
- expires: 2027-01-31
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`（§5.5・§5.12・§5.14）、`04-app-startup.md`、`28-telemetry-contract-v3.md`、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md)（§9 の「次の作業」の 7、SS-5 の「SS-4 から移送した入力」の 1 と 5、§10 の 4）
- Phase A snapshot・Phase B result・evidence bundle・C' blind bundle: 未生成
- 引継ぎ票:
  - 次の Phase・役割: 外部の計画レビューと、owner の凍結の判断。
  - 次の作業: owner が §2 の「起動で変わる 7 つ」を含めて凍結するかを決める。凍結の後は、§4 の開始の条件が揃ってから Phase B。
  - 必要な権限: なし（文書だけ）。
  - 停止規則: 凍結の前に製品の code・test・tool を変えない。
  - 引き渡さないもの: なし。

## 1. 目的と対象外

- 目的: Scene を出し入れする入口を `IScenes` と `ISceneTransitions` の 1 組だけにする。同じ操作に、戻り方の違う 2 つの入口が在る状態と、旧い入口のためだけに Director が持つ状態を無くす。アプリの起動の成否と失敗の見え方、新しい入口の寿命の契約は変えない。
- 利用者: OSM で Scene を出し入れするゲーム開発者。Scene System を変更する担当（人と AI）。
- 対象外:
  - 寿命の契約の変更、中核（`Kernel/`）への置き換え（K2c。program の判定 8）。
  - `SceneDirector` を責務で分ける事（SS-5）。このスライスは消すだけで、残った code を動かさない。
  - O9 の直し（program の「次の作業」の 5）。
  - 合流の観測を新しい入口へ足す事（§2 の D6）。
  - `ISceneQuery` の整理。
- 現況（base `9cb1ec8a` で読んで確かめた。Unity の test と Build は流していない）:
  - 旧い入口は `ISceneController`（`AddScene`・`UnloadScene`・`SwitchScene`・`GoBack`・`ClearHistory`）と `ISceneOperations`（`BeginAdd`・`BeginUnload`・`Closed`）。同じ個体の規則の上で、戻り方だけを今までと同じに写す。
  - 製品の呼び手は 8 か所: `AbstractApplicationInitializer.cs` の Add 5・Unload 2（572・587・665・722・729・757・1078 行）と、Editor の検証 probe `SampleGameUnitPlayProbe.cs:489`。SampleGame の Scene は全部、新しい入口を使っている。
  - `ISceneController` は `SceneBase` の constructor と `ISceneFactory.CreateSceneClass` の引数に在り、SampleGame の Scene の class 18 と `GameSceneFactory` がそれを素通しするだけで使っていない。
  - **compile で見つからない呼び手が 4 つ在る。** 検証の道具が、名前の文字列で呼ぶ: `tools/s43a-local-origin.ps1:88`、`tools/s43b2-lan-cross-machine.ps1:488`、`tools/s43d-base-selection.ps1:105`（`GetMethod("AddScene")`）、`tools/Harness/s94a-streaming-stats.ps1:358`（`director.UnloadScene("Title")`）。`tools/Harness/tests/ScenarioDriver.Tests.ps1:603` は 1 つ目の文字列で偽の eval を見分ける。
  - test の呼び出しは 37 file に約 440 か所（名前の検索の 453 行から、遷移の層の同じ名前の呼び出しを除いた概数）。
  - 旧い入口だけのために在る内部の状態: `SceneRequest.Legacy`、`SceneInstance` の `LegacyFailure`・`LegacyCreator`・`LegacyDriver`・`LegacyCompletion`・`ReadyRemoval` と旧い 3 値の終わり、`BuildOptions.BeforeBody`、`ScenePair.PendingUnload`（`RemovalMarked` の別名）。`ISceneInstance` が継ぐ `ISceneLifetime.Ended` は、`BeginAdd`・`BeginUnload` の `Target` のための型で、読むのは test だけ。
  - **名前は旧いが、新しい入口も使う物が 2 つ在る。** `BuildOptions.LegacyOwnsTelemetry`（残った祖先の引き継ぎが、`SceneLoad` の行を二重に出さないために渡す。`Loading.cs:826`）と、`GenerationStop.LegacyFailure`（前の世代の解放の失敗を、個体の `Failure` へ渡す。`Loading.cs:947`）。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れる物（誰がいつ） | 機械が決める物 | 目的からの正当化 |
|---|---|---|---|
| Scene を出す・外す | 名前か個体（開発時の code）。今の新しい入口と同じで、増えない | 祖先と必須の子、合流、撤去の順 | 入口が 1 つになるので、どちらを使うかを選ばなくて済む |
| Scene の class を書く | constructor の引数から `ISceneController` が消える（開発時の code） | `Scenes`・`Transitions`・`Self` の注入 | 使わない引数を渡さなくて済む |
| アプリの起動 | 無し | 起動処理が内部で移る | 起動の見え方を変えない |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 旧い入口を全部消しても、アプリの起動と、test が守っている寿命の契約は保たれるか。

### 決めた事（A1。理由つき）

- **D1. 5 つの method と 2 つの interface を全部消す。** `SwitchScene`・`GoBack`・`ClearHistory` は `ISceneTransitions` の糖衣で、製品の呼び手は 0。残すと `ISceneController` と全部の Scene の constructor の引数が残る。`SceneDirector.CanGoBack` も消し、診断と test は `Transitions.CanGoBack` を読む。`[Obsolete]` の期間は置かない（呼び手は全部この repo に在る）。
- **D2. `ISceneController` を `SceneBase` の constructor と `ISceneFactory.CreateSceneClass` から外す。** 中身の無い interface を残さない。
- **D3. `ISceneLifetime` と `SceneLifetimeEnd` を消し、`ISceneInstance` は `WhenEnded` だけを持つ。** 旧い 3 値は `BeginAdd`・`BeginUnload` のための写しで、解放の失敗を表せない。内部で経路の既定の理由を渡している `Fix(SceneLifetimeEnd)` は `Fix(SceneEndReason)` に変える（`Removed` → `Removed`、`CancelCleanedUp` → `Withdrawn`、`DirectorClosed` → `DirectorClosed`）。今の規則は変えない: 先に決めた理由が勝つ。ただし `DirectorClosed` だけは、先に決めた理由にも勝つ。
- **D4. 起動処理は internal の `StartupSceneRequests`（`Bootstrap/`）を通し、今の旧い入口と同じ結果と、同じ戻る時点に写す。** 新しい入口をそのまま待つと、次の 3 つが壊れる。
  - 元の例外が消える。`SceneNotReadyException` は元の例外を `End.Failure` に持ち、message にも `InnerException` にも出さない。必須の子が親や兄弟の失敗で閉じた時は `ParentRemoved` になり、`End.Failure` も空である（`FailedLoadCleanup.cs:123-133`）。
  - 祖先の Ready を待たない。
  - 片付けより先に戻る。要求は個体の終わりで決着し、祖先と群の片付けはその後に続く。起動処理は失敗の直後に directory を閉じるので（`AbstractApplicationInitializer.cs:772`）、片付けと重なる。

  写しは `Outcome` を値で読み（例外で分岐しない）、Ready でなければ Director の「生成と片付けの終わり」を待ってから返す。元の失敗を祖先が持つ時は、その祖先の「生成と片付けの終わり」も待つ（別の要求が出した祖先は群が違うので、自分の側の待ちだけでは、祖先の解放が directory の close と重なりうる）。待ちは今の `AwaitSettledGeneration` を `WhenGenerationSettled` に改名して internal で残す。中身（`Build`・`Cleanup`・`Reclaim`）は新しい入口の経路も使う物で、旧い入口だけの状態ではない。元の失敗は、同じ assembly の内部の値から「自分の `Failure` → 自分の群の `SceneGroup.Failure` → 祖先の `Failure`（近い方から）」の順に探す（`WhenEnded` は、解放も失敗すると解放の例外に置き換わる。群の根は、先に撤去が決まっていると `Failure` が空の事が在る）。**閉鎖の行は他のどの行にも勝つ。** 写しは返す直前に Director の閉鎖を見る（Ready・元の失敗・`Removed` の時も）。

| Add の結果 | 起動処理へ返す物 | 今との差 |
|---|---|---|
| Ready で、Ready の前の祖先が無い | 正常。個体が閉じ始めていれば、その個体の `Remove` に合流して終わりを待ち、部分木の解放の失敗が在れば元の例外を投げる | 無し。待ちの長さだけ **変わる 5** |
| Ready だが、祖先がまだ Ready の前 | 祖先の Ready を根に近い方から待つ。失敗した祖先が在れば、その片付けを待ってから元の失敗を下の規則で返す | 無し |
| Ready に達せず、自分か祖先に元の失敗が在る | 元の例外をそのまま投げ直す。ただし元の失敗が `OperationCanceledException` なら正常に戻る | 無し。別の要求が出した祖先の失敗だけ **変わる 6** |
| `Failed` で元の失敗が無く、解放の失敗が在る。または `ReleaseFailed` の拒否 | 解放の例外を投げ直す | 無し |
| 途中で外された（`Removed`） | 正常に戻る | 無し |
| 祖先が外された（`ParentRemoved`・`ParentLeaving`・`ParentEnded`）で、失敗した祖先が無い | `InvalidOperationException` | **変わる 1** |
| 名前が未定義 | 新しい `Add` の `ArgumentException`（Scene の名前を含む）をそのまま | **変わる 2** |
| 閉鎖で、起動の token が取消済み | `OperationCanceledException` | **変わる 3**（D5） |
| 閉鎖で、token は取消されていない | `ObjectDisposedException` | 無し |

**Remove の相手は、呼んだ時にその名前で台帳に居る個体**（今の `UnloadScene(name)` と同じ `_currentScenes` の個体。内部の `GetCurrentLifetime` で得る。戻り値は D3 に合わせて `ISceneInstance` にする）で、写しはその個体の `Remove` を待つ。名前の `Remove` は使わない。名前の `Remove` は最新の世代を選ぶので、旧い個体 A の撤去の途中で同名の次の世代 B が受理されていると、A ではなく B を閉じる。B には触れない。

写しは、相手がどの段に居ても、`Remove` の結果（部分木の結果）が決まるまで待つ。今の `UnloadScene(name)` は、(a)〜(e) の時に待たずに正常に戻る（`Unloading.cs:97-161`）。(f) では待つが、撤去を始める時点が違う。この 6 つが **変わる 7** である。

| 呼んだ時の相手 | 今 | 写し | 後始末の `IsSceneLoaded` |
|---|---|---|---|
| (a) 撤去の予約は無いが、すぐには外せない（Unity のロードの完了の前、Ready の公開の最中、群の根が Ready の前の必須の子） | 取消か予約をして戻る | 取消の掃除か、Ready の後の撤去の終わりまで待つ | true |
| (b) 撤去を予約済み（`RemovalMarked`・`RemoveAfterReady`） | 戻る | その撤去の終わりまで待つ | true |
| (c) 祖先の撤去が閉じ、まだ所有を取っていない（`ClosedByAncestor`） | 戻る | 祖先の撤去が外し終えるまで待つ | 状態が `PreUnloading` より前なら true |
| (d) 撤去を開始済み（状態が `PreUnloading` 以降） | 戻る | その撤去の終わりまで待つ | false |
| (e) 解放の失敗（`ReleaseFailed`）で終わり、台帳に隔離されている | 戻る | 部分木の結果が確定済みなら、その呼び出しで元の例外を受ける。個体だけが終わり、部分木の結果が未確定なら、確定まで待ってから受ける | false |

| (f) 群の根が、Unity のロードの後・Ready の前（`Initializing`、または `Stable` で `OnStabled` の途中） | hook の戻りを待たずにその場で撤去を始め、終わりまで待つ。個体は Ready に達しない | 予約し、hook が戻って Ready に達した後に外し、終わりまで待つ。個体は Ready に達する | true |

撤去の所有を取った後の ViewOut の間は、状態がまだ `Stable` なので (d) に入らず、今も合流して待つ。変わらない。(a)(b)(f) は、動作確認の fixture を待つ間に初回 Scene が同名で作り直された時に当たる。待ちに時間切れは無い。今の撤去の hook の待ちと同じである。

動作確認の `unload-player-first-scene` の段（729 行）は、(a)〜(f) の全部に当たる。起動の失敗の後始末（752〜757 行）は、`IsSceneLoaded` が true の時だけ `Remove` を呼ぶ今の条件を変えないので、(a)〜(c) と (f) が当たる。(d)(e) では、今と同じく待たずに directory の close へ進む。ここが撤去と重なりうるのは今からの事で、このスライスは悪くも良くもしない（729 行の写しが投げるのは相手の撤去が終わった後なので、新しい重なりは作らない）。

| Remove の結果 | 起動処理へ返す物 | 今との差 |
|---|---|---|
| 正常に終わった・個体が無い | 正常 | 無し |
| 解放の失敗（`SceneReleaseFailedException`） | 中の元の例外を投げ直す | 無し |
| 閉鎖 | Add の閉鎖の行と同じ | Add と同じ |

- **起動で変わる 7 つ（owner に見せる）。**
  1. 起動の途中で利用者の code が祖先を外した時、今は祖先の状態で「正常」「`InvalidOperationException`」「取消」の 3 通りに分かれる。`InvalidOperationException` に揃える。Scene が出ていないのに起動の成功と記録しない側を選ぶ。
  2. 初回 Scene の名前の誤りの例外の型が `InvalidOperationException` から `ArgumentException` になる。起動の失敗である事と、名前が log に出る事は同じ。
  3. 終了の途中で起動処理が戻った時、起動の失敗として扱わない（D5）。
  4. 起動の Scene の失敗で、元の例外の log が 1 行増える。新しい入口が個体ごとに 1 回 log するため。起動処理の行（`AfterSceneLoad failed at stage`）は変えない。
  5. 起動が求めた Scene が既に Active だが Ready の前の時、今は待たずに戻る（`Loading.cs:91-110`）。Ready まで待ち、その失敗も起動の失敗にする。親が先に出した子を、開いている Scene の登録が重ねて求める時に当たる。
  6. 別の要求が出した祖先が失敗して起動の Scene も閉じた時、今は正常か `InvalidOperationException` に分かれる。祖先の元の例外にする。
  7. Player が初回 Scene を外す時（動作確認の段と、起動の失敗の後始末）、その Scene がロードの途中か、別の要求で撤去を予約・開始済みなら、今は待たずに次の段（directory の close）へ進み、まだ居る Scene を「外した」と receipt に書く。初期化の途中なら、今は初期化の hook を待たずに外す。どちらも、撤去の終わりまで待つ（初期化の途中なら、Ready に達してから外す）（後始末は、撤去を開始済みの時だけ今のまま待たない。D4 の表）。動作確認の段では、解放に失敗していればその元の例外を起動の失敗にする。呼ぶ前に解放の失敗で終わっていた時も同じで、今は正常に戻って directory の close へ進むが、`unload-player-first-scene` の段の失敗になる。外せていない Scene を「外した」と receipt に書かない側を選ぶ。待たない動きを残すには、directory の close が解放と重なる分岐をわざわざ書く事になる。
- **D5. 起動の token は要求に渡さず、終了の途中かどうかの判定だけに使う。** token を取消すのは `ReleaseAll` だけで、同じ同期の処理の中で Director も閉じる（`AbstractApplicationInitializer.cs:1142`・`1166`）。要求も `Remove` もこの閉鎖の中で同期に決着するので、決着だけを待つと、`ReleaseAll` の途中で起動の失敗の後始末（directory の close、失敗の receipt、`Application.Quit(1)`）が走る。4 つで防ぐ。
  - Add の写しは、閉鎖の時も D4 の「生成と片付けの終わり」を待つ。戻る時点は今と同じになる。Remove は閉鎖で同期に戻るので、次の 2 つで受ける。
  - `InitializeAfterSceneLoad` の取消の catch（541 行）は、Player でも token が取消済みなら後始末も通知もせずに抜ける。今は Editor だけが抜ける。判定は、今ある `ShouldNotifyPlayerContentFailure` などと同じ形の internal static の method にし、Unity を起動せずに test する。動作確認用の Player を途中で閉じた時は receipt が書かれず、照合する道具は receipt の欠けとして失敗にする。
  - 起動の失敗の後始末（`CleanupAfterStartupFailureAsync`）は、初回 Scene の `Remove`（757 行）が終わった時に token が取消済みなら、残り（directory の close、通知）をせずに抜ける。閉鎖の `Remove` は正常に戻らず例外で終わるので、判定は今の try/catch（752〜765 行）の後に置き、正常・例外のどちらでも通す。取消済みなら、その例外を後始末の失敗として log しない。取消されていない解放の失敗は今と同じで、log に出して残りへ進み、元の起動の例外を保つ。
  - 起動の失敗の catch（546〜554 行）は、後始末から戻った時に token が取消済みなら、`ReleaseAll()` を呼ばない。token を取消したのは外側の `ReleaseAll` で、`SceneDirector.Dispose` の途中に居る。ここでもう一度呼ぶと、Director が閉じ終わる前に `AssetManagement` を解放する。外側が残りを全部解放するので、漏れない。「後始末 → 取消済みなら抜ける → `ReleaseAll`」の順は、`RunStartupFailureHooksAsync` と同じ形の internal static の method（後始末・解放・token を引数で受ける）にし、実物の Director の閉鎖と組んで test する。
- **D6. 観測の段の名前は変えない。書き手が無くなる段は、無くなると文書に書く。** `SceneLoad` の `AlreadyActive`・`Joined` と `SceneUnload` の `NotManaged`・`Joined` は旧い入口だけが書いていて、SampleGame の動作では今も起動の経路でしか出ない。DebugStudio の読み手は、過去の記録を読むために残す。`SceneUnload` のメモリの警告も、旧い Unload だけが出している（新しい `Remove` は `notify: false`）。Scene は全部新しい入口で外しているので、無くなるのは動作確認用の Player の 1 回だけで、文書に書いて終える。合流を新しい入口でも観測するかは、要求の観測を足す PR #344 の側の問いである。
- **D7. `SceneLoadPhase.Completed` は新しい入口でも出す。** 今これを出すのは旧い Add の後処理だけなので、消すと `SceneAddOptions.Progress` の利用者に完了が届かないまま、値だけが残る。意味は「個体が Ready に達した」ではなく「この要求が Ready で決着した」とする。個体を作った要求が Ready で決着した時だけ、Ready の公開の後に、その要求の `Progress` へ 1 回出す。作った要求だけが先に取り下げられ、合流した要求が Ready になった時は、どちらにも出さない（取り下げた要求に完了は届けない。合流した要求の `Progress` は、今もどの段も受けない）。この 2 つを `SceneAddOptions.Progress` の XML comment に書く。出す所は生成の失敗を拾う try の外に置く（中に置くと、`Report` の例外で Ready の Scene が回収される）。`Report` が投げたら 1 回 log し、個体と要求の結果は変えない。
- **D8. 無くなる機能:** 単独の Add・Unload に付ける表示（`loadingDisplay`）、`afterOnLoadedTask`、`telemetryTags`、群の締切の後の取消を無視する token の規則。使っている製品の code は 0。表示つきで出すのは `Transitions.Switch(null, to)` でできる。残りは、呼び手が `await` の後に書く。もう 1 つ、**初期化の途中（Unity のロードの後、Ready の前）の `UnloadScene` は、その場で撤去を始める。`Remove` は印を付け、Ready の後に外す。** 新しい入口の決まった契約なので変えない。起動処理の 2 つの Unload はどちらも `Add` の決着の後に呼ぶので、普段は当たらない。動作確認の fixture の間に初回 Scene が作り直された時だけ当たり、「変わる 7」の (f) になる。
- **D9. 要求の種類で分かれていた 2 つの判定を 1 つにする。** `HasUnsettledNewRequest` は `HasUnsettledRequest` と同じになる（`Loading.cs:1062`。失敗を根の失敗として log するか）。`HasNewRequest` は「外部の要求が在る」の意味で残す（自動で作られた祖先は要求を持たないので、常に true には畳めない）。個体の終わり方は変わらない。
- **D10. 名前だけが旧い 2 つは、消さずに改名する。** `LegacyOwnsTelemetry` は `SuppressLoadTelemetry`、`GenerationStop.LegacyFailure` は `Failure` にする。
- **D11. 診断の「保留中の撤去」は、`Remove` が Ready の後へ遅らせた物も含める。** 今の写し（`SceneDirector.DebugSnapshot.cs:51`）は、この場面を旧い Unload の時だけ出す。旧い入口を消すと見えなくなるので、`RemovalMarked` か `RemoveAfterReady` のどちらかが立ち、撤去がまだ始まっていなければ出す（`RemoveAfterReady` は、祖先の撤去に引き取られた時に下ろされない）。

### 進める最低条件

- 不変条件:
  - **I1. 起動の失敗が、成功や別の失敗に見えない。** 崩しうる経路: 新しい入口の例外への包み（`SceneRequest.Resolve`）、群の回収が必須の子の元の失敗を落とす事、片付けより先に戻る事、閉鎖の中の同期の決着、`InitializeAfterSceneLoad` の取消の catch（Editor では成功扱い）、起動の失敗の後始末の Unload の失敗、編集中の Scene の複製の取り込みの失敗（取消の時だけ複製を外さない分岐）。
  - **I2. 新しい入口の結果・順序・通知が変わらない。** 崩しうる経路: 共有の手順に在る旧い入口用の分岐（`Withdraw`、`SettleNotReady`、`DecideReclaimReasons`、`CompleteReady` の後半、`RunGenerationCore` の先頭、`StopGenerationAsync`、`FailGenerationAsync`）、`PendingUnload` と `RemovalMarked` が同じ印である事。
  - **I3. 寿命の契約を守る test が、黙って減らない。** 崩しうる経路: 旧い入口の test を一括で消す事、`await` の型だけを置き換えて言明が空になる事。
  - 探索した境界: `unity/Assets/OneStarMaker`・`unity/Assets/SampleGame`・`tools`・`.agents`・`docs` の名前の検索と、上に挙げた method の本文。`Kernel/` は旧い入口の型を参照せず、`Tests/Scene/KernelComparison` は `GatedScene` の constructor の引数だけで参照する。未確認: 各 method の本文のうち、上に挙げていない所。別の branch（K2b の実験）は対象にしない。
- 成立条件:
  - **S1.** 旧い入口の名前が、製品・test・道具・現況の文書から無くなる。
  - **S2.** Editor の Play と Player の起動が、今までと同じ段まで進む。

### 受け入れ条件

| # | 条件 | 検証する条件 | 証拠 |
|---|---|---|---|
| AC1 | 製品・test・道具に、消した名前（`ISceneController`・`ISceneOperations`・`SceneOperation`・`ISceneLifetime`・`SceneLifetimeEnd`、Director の `AddScene`・`UnloadScene`・`SwitchScene`・`BeginAdd`・`BeginUnload` の宣言と呼び出し、`GetMethod("AddScene")`）、Director の `GoBack`・`ClearHistory`・`CanGoBack`、`SceneBase` の `SceneController`・`SceneOperations`、`ReadyRemoval`・`BeforeBody`、`Scripts/Runtime/SceneSystem` と `Tests/Scene` に `Legacy` で始まる内部の名前が残らない。起動処理（`AbstractApplicationInitializer`）に `StartupSceneRequests` を通らない `Add`・`Remove` が無い。不合格例: C# は通るが `tools/` の eval の文字列に残る | S1 | 名前の検索の出力。履歴を述べる文書の文は除き、除いた行を列挙する |
| AC2 | 起動の Scene の hook が例外を投げると、起動処理が受ける例外は元の object と同一である。Add の中の解放の失敗、Ready の後に始まった撤去での自分と子の解放の失敗、Remove の解放の失敗も同じ | I1 | `StartupSceneRequestsTests`（新設。実物の Director と偽の factory） |
| AC3 | 起動の Scene の hook が自分で取消の例外を投げた時と、ロードの途中で外された時は、今と同じく正常に戻る。祖先が外された時は `InvalidOperationException` を受ける | I1 | 同上 |
| AC4 | 起動の Scene が必須の子の時、(a) 祖先の Ready まで戻らない。(b) 子が Ready の前に親が失敗する、(c) 子が Ready の後に親が失敗する、(d) 3 段の必須の子で根が失敗する、(e) 兄弟が失敗する、のどれでも元の例外の object を受ける。(b)〜(e) は、群の片付けが終わる前に戻らない。(f) 起動の Scene が `OnDemand` の子で、自分の PreLoad の途中に、別の要求が出した親が `OnLoaded` で失敗した時も、親の元の例外の object を受ける（自分と自分の群の `Failure` は空で、祖先だけが持つ。**変わる 6**）。(f) も、親の片付けが終わる前に戻らない。不合格例: (c) だけを見て合格にする | I1 | 同上 |
| AC5 | ロードの途中で token の取消と Director の閉鎖が続けて起きると、閉鎖の呼び出しの中では戻らず、生成の手順が終わった後に `OperationCanceledException` を受ける。閉鎖だけなら `ObjectDisposedException`。起動の catch の判定は、取消の例外で token が取消済みなら Player でも「終了の途中」、token が生きていれば Player では「失敗」と答える。Ready の後に撤去の終わりを待つ間の閉鎖も、正常ではなく同じ例外になる。後始末の `Remove` を待つ間の閉鎖（`Remove` は例外で終わる）の後、directory の close と失敗の通知は 0 回で、閉鎖の途中からの `ReleaseAll` の再入も 0 回である。閉鎖が無ければ `ReleaseAll` は後始末の後に 1 回で、`Remove` が解放の失敗で終わっても同じである | I1 | 同上と、判定の method の test |
| AC6 | 旧い入口を呼ばない test は、言明を変えずに通る。許す例外は 2 つ: `Ended` → `WhenEnded` の読み替えと、`SceneTelemetryAssemblyBoundaryTests` の許可表から、消えた method と使われなくなった組立の行を消す事。旧い入口を呼んでいた test で変えた言明は、全件が §5.2 の形のどれかに当たり、表で示す | I2 | 限定 run と、test の差分の表 |
| AC7 | 消した test の 1 件ごとに、同じ保証を守る test の名前か、守る対象が消えた理由が在る（§5.2 の表）。移した test は規則ごとにまとめ、その規則を壊した実装で名指しの test が赤になる（§5.3） | I3 | §5.2 の表と patch の run |
| AC8 | `Progress` を渡した `Add` で、`Completed` が Ready の後に 1 回届く。`Report` が投げても要求は Ready で決着し、個体は `IsAvailable` のままで、撤去の通知は 0 回。Ready で決着しない要求には 0 回。個体を作った要求 A と合流した要求 B に別々の `Progress` を渡し、A だけを締切の前に取り下げると、B は Ready になり、`Completed` は A・B とも 0 回。取り下げが無ければ A に 1 回、B に 0 回 | I2 | 既存の `SceneDirectorMiscTests` の進捗の test の移行と、3 件の追加（§5.3） |
| AC9 | Editor の directory の Play が初回 Scene `Title` まで進み、編集中の Scene を重ねる経路で道具からの `Add` が `Title` と `HpGauge` を出す | S1・S2 | `tools/s43a-local-origin.ps1`（E 系列）の原記録 |
| AC10 | 動作確認用の Player が 6 段を全部記録して exit 0、遊べる Player が初回 Scene の印を log に出す | S2 | `PlayerKindEndToEndTests` の `BuildSmoke`・`LaunchSmoke`・`BuildPlayable`・`LaunchPlayable` |
| AC11 | 現況を述べる文書と、利用者に出る例外の文・XML comment が、消した後の姿を述べる。対象は `unity/Assets/Docs/Architecture/`・`unity/Assets/README.md`・`tools/DebugStudio/src/DebugStudio.Cli/README.md` の名前の検索の全件、`unity/Assets/OneStarMaker/Scripts/` と `unity/Assets/SampleGame/` の comment の名前の検索の全件（公開の型の例と説明の `SceneContext.cs:18`・`ISceneQuery.cs:10`・`SceneBase.cs:286`・`SceneLoadProgress.cs`・`LoadType.cs:10` を含む）、例外の文の `SceneTransitions.cs:463`。残る `RemoveScene` と、telemetry の span の名前の例は対象外で、理由を付けて残す | S1 | 検索の出力（残した行と理由を列挙）と `docs-audit` |
| AC12 | 祖先の引き継ぎが起きる取り下げで、`SceneLoad` の行は要求ごとに 1 本のままである。前の世代の解放の失敗で止まった次の世代の `WhenEnded.Failure` は、今と同じ object である | I2 | 1 件ずつの追加（消す前の code で通る事を先に確かめる） |
| AC13 | Ready の後へ遅らせた `Remove` が、診断の「保留中の撤去」に出る | I2 | `SceneDirectorDebugSnapshotTests` に 1 件 |
| AC14 | 起動の写しの Remove は、呼んだ時に台帳に居る個体だけを外す。旧い個体 A の撤去を gate で止め、同名の次の世代 B を受理させてから呼ぶと、gate の間は戻らず、B は閉じない。gate を開けると A の終わりで戻り、B は Ready に達して残る。D4 の表の (a)・(b)・(c) では、撤去が終わるまで戻らず、戻った時に A は台帳に居ない。(f) では、`OnStabled` の gate を閉じている間は撤去が始まらず、開けると A は Ready に達してから外れ（`ReachedReady` は true）、その後に戻る。(e) では解放の元の例外の object を受ける: 先行する `Remove` が決着済みなら呼び出しの中で決着し、個体だけが終わって子の解放が残っていれば、その確定まで戻らない | I1・I2 | `StartupSceneRequestsTests` |

- ここでは答えない問いと所有: 中核へ置き換えるか（program の判定 8）。Director の分割（SS-5）。合流の観測（PR #344 と S-9）。O9（program の「次の作業」の 5）。
- スライス分割の判断: **分けない。** 契機（独立した変更理由の混在）は、起動処理の移行・test の移行・削除の 3 つに在る。分けると、起動と test を移しただけの中間の版にも全回帰と owner の判断が要り、その版には消すまで価値が無い。代わりに commit を §4 の順に分け、消す前の Director の上で移した test が通る事を途中の確認にする。
- 判定定義: AC1〜AC14 が全部満たされれば GO。1 つでも欠ければ NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: asmdef の参照を足さない。`SceneState` の 14 値と順を変えない。状態変更は `SceneLifecycleManager` が持つ。公開面に `ZLogger*` を出さない。Unity 側で `record` を使わない。編集する `.cs` の先頭に `#nullable enable`。破棄されうる `UnityEngine.Object` は `== null` で判定する。test で `Task.Delay`・`Thread.Sleep` を使わない。path は `tools/path-budget.json` に従う。
- 未決事項: なし

## 3. 責務マップ

行数は base `9cb1ec8a`。増分は見込み。

| file | 責務と変える理由 | 所有・寿命・依存 | 行数 → 増分 |
|---|---|---|---|
| `Bootstrap/StartupSceneRequests.cs`（新設、internal static） | 起動の Scene の要求の結果を、起動の成否と元の失敗へ写す。起動の失敗の見え方を変える時だけ変わる | 状態なし。`SceneDirector`（internal の待ちを含む）と結果の型に依る。Unity の API を呼ばない | 0 → 約 130 |
| `Bootstrap/AbstractApplicationInitializer.cs` | 起動の段の順。7 か所の呼び出しを上へ移し、取消の catch の判定を 1 つの method にする | 変えない | 1,565 → +10 |
| `SceneSystem/ISceneController.cs`・`ISceneOperations.cs`・`SceneDirector.Transitions.cs` | 消す（遷移の層を持つ field と、その注入は `SceneDirector.cs` に残る） | — | 383 → 0 |
| `SceneSystem/SceneDirector.Loading.cs` | 世代の生成。旧い Add の写し（44〜545 行）と、生成の手順の旧い分岐を消す。D7 の通知を足す | 変えない | 1,757 → 約 −500 |
| `SceneSystem/SceneDirector.Unloading.cs` | 木を閉じる撤去。旧い Unload を消す | 変えない | 774 → 約 −195 |
| `SceneSystem/SceneDirector.Operations.cs` | 撤去の所有と照合。`BeginAdd`・`BeginUnload` を消し、`Closed` は残す | 変えない | 228 → 約 −75 |
| `SceneSystem/SceneDirector.Instances.cs`・`.FailedLoadCleanup.cs`・`.TreeClosure.cs`・`.cs` | 要求と個体の台帳。旧い要求の分岐を消す | 変えない | 3,288 → 約 −90 |
| `SceneSystem/SceneLifetime.cs`・`SceneRequest.cs`・`ISceneInstance.cs` | 個体と要求の値。D3 と旧い状態の削除 | 変えない | 1,022 → 約 −75 |
| `SceneSystem/SceneBase.cs`・`ISceneFactory.cs` | constructor の引数と `SceneOperations`・`SceneController` を消す | 変えない | 約 480 → 約 −30 |
| `Diagnostics/SceneTelemetry.cs` | 書き手の無くなった段の値を消す | 変えない | 小 |
| SampleGame の Scene の class 18 と `GameSceneFactory.cs` | 引数を 1 つ外すだけ | 変えない | 各 −2 |
| `SampleGameUnitPlayProbe.cs` | `Add` の `Outcome` を読み、記録に元の失敗の型を残す（今と同じ中身） | 変えない | +10 |
| `Tests/Scene/` の新設 3 本（`SceneOperationTestBase`・`SceneRequestLifetimeTests`・`SceneDirectorCloseTests`） | 土台を test から分ける。移した test を、世代と閉鎖で分けて置く | test だけ | 0 → 約 200・600・300 |
| 上の表に無い file の、消える名前を挙げる comment（`SceneContext`・`ISceneQuery`・`LoadType`・`SceneLoadProgress`・`SceneLifecycleManager`・`SceneTransition`） | comment だけを `Add`・`Remove`・`Transitions` の名前へ直す（AC11） | 変えない | 各 1〜3 行 |
| `tools/` の 4 本と `ScenarioDriver.Tests.ps1` | eval の文字列を `Add`・`Remove` へ | 変えない | 小 |

- 行数の警報: `Loading`・`Instances`・`Unloading`・`TreeClosure`・`AbstractApplicationInitializer` は 500 行を超えているが、全部減るか増えない。分割は SS-5 が持つ。
- `StartupSceneRequests` を initializer の外に置く理由: initializer は Unity の起動 callback に縛られ、実物の Director だけで test できない。変わる理由も、段の順とは別である。Framework の公開 API にはしない（起動以外の呼び手は `SceneRequest` をそのまま読めばよい）。

## 4. 実装計画

- **B を始める条件:** PR #344（寿命と要求の観測。`Loading`・`Unloading`・`TreeClosure`・`SceneRequest`・`SceneTelemetry` と telemetry の test を変える）がマージされるか閉じている事。#344 は凍結済みで判定 C の途中なので、消す側が後に回る。同じ所を足す変更と消す変更を並べると、消した分岐へ足した観測を手で探す事になる。#344 が旧い Add の写しにも観測を足していたら、その観測が新しい入口から出る事を確かめてから消す。PR #354（`ReleaseAll` の取消）は同じ file の別の箇所なので待たない。#354 の差分は `Cancel()` を try で囲むだけで、取消と閉鎖が同じ同期の処理に在る前提（D5）は変わらない。
- 順序（commit の単位。1〜3 の終わりで、触った test の限定 run を通す）:
  1. `StartupSceneRequests` とその test。**この時だけ、旧い `AddScene`・`UnloadScene` と写しを同じ場面・同じ失敗で並べ、例外の object・戻る時点・残った Scene を比べる test を置く**（消した後には書けない）。撤去の場面には、A の撤去を gate で止めたまま同名の B が居る場面（AC14）と、D4 の表の (a)〜(c)、(e) の 2 つ（部分木の結果が確定済みと未確定）、(f) を含める。(a)〜(c) は、残る Scene が最後に同じで、戻る時点だけが違う。(f) は、gate を閉じたままでも旧は撤去を始めて `ReachedReady` が false で終わり、新は gate を開けた後に始めて true で終わる。(e) は旧が正常に戻り、新が元の例外を返す。差はどれも「変わる 7」である。差は D4 の「変わる」の行だけである事を確かめ、結果を §6 に残す。4 で、期待値を固定した test に変える。起動処理と probe を移す。
  2. 道具の eval の文字列を移す。`GetMethod("Add")` は 1 つに決まる。`Remove` は引数違いが 2 つ在るので、`GetMethod` ではなく直接の呼び出しにする。
  3. test を新しい入口へ移す（旧い入口はまだ在る）。§5.2 の「移す」を書き直し、「消す」を消す。
  4. 旧い入口・`ISceneController` の引数・旧い 3 値・旧い入口だけの状態を消す。D7 を入れる。
  5. 文書（05・04・28・README・program の §9 と §10）。
- Phase B から Phase A へ差し戻す条件: 新しい入口の契約の test の言明を、AC6 の例外のほかに変えないと通らない。1 の並べた test で、「変わる」の行に無い差が出た。旧い入口だけが守っていて、新しい入口には無い寿命の保証が見つかった。公開 API を足す必要が出た。
- 対象外を維持する方法: 残る method の移動・改名・分割をしない（`Legacy` が付く名前を除く）。

## 5. テストとレビュー計画

- 単体テスト: `StartupSceneRequestsTests`（`Tests/Scene`。偽の factory が在る所）。AC2〜AC5・AC14。AC5 の判定の method は `Tests/Bootstrap`。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.SceneSystem`（触った test の class に絞ってよい）。
- 判定必須テスト: AC2〜AC8・AC12〜AC14 の限定 run（`OneStarMaker.Tests.SceneSystem`・`OneStarMaker.Tests.Bootstrap` と、呼び出しを移した `Tests/Camera`・`Tests/Rendering/Vfx`・`Tests/Streaming`・`Tests/BuildContent`・`SampleGame.Tests` の class）。AC9・AC10 の実機の証拠。`pwsh tools/Harness/tests/ScenarioDriver.Tests.ps1`。
- 全回帰ゲートの適用除外: なし。`-WithGraphics` を付けて、最終の head で 1 回流す。
- 操作・実行時の条件の検証経路:
  - AC9: 担当は判定 C の実行担当。`pwsh tools/s43a-local-origin.ps1 -RunId <id> -Commit <implementation head>`。見る物は、built の経路の `Title` の記録と、重ねる経路の `addTitle`・`addHpGauge` が `requested` を返した後の load の記録。
  - AC10: 担当は同じ。`PlayerKindEndToEndTests` は `[Explicit]` なので、`BuildSmoke` → `LaunchSmoke`、`BuildPlayable` → `LaunchPlayable` を 1 本ずつ完全名で流す。見る物は、receipt の段の列・exit code と、Player の log の初回 Scene の印。
- 未知の操作経路: なし（2 つとも既存の道具で、過去のスライスの判定で使った）。手元で今も通るかは未確認。初回確認は Phase C の動作確認で、担当は実行担当。base で落ちるなら、このスライスの欠陥と分けて記録する。
- 確かめる手段が検索だけの道具: `s43b2`・`s43d`・`s94a` と検証 probe は、別の PC や installed の content が要るので実行しない。直した文字列を `SceneDirector` の公開の method と 1 件ずつ突き合わせて読み、未実行と記録する。
- 人間の判断が必要な条件: なし
- 高コスト証拠: AC10 の Player の Build 2 回。取得は判定 C で 1 回。期待は AC10 の文と、今の `PlayerContentStage` の列から決まる。
- 判定 C の照合 script の方式: なし（原記録を直接読む）。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef origin/develop`。
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.6（Anthropic）
- 独立レビュー・証拠の監査の担当: 未定（この計画に関与していない session）

### 5.1 A2 の独立レビューと A3 の採否

A2 は 3 件とも Claude Opus 5.6 の別の文脈で、起草と同じ系列である（`独立性制約あり`）。互いの指摘は渡していない。base は `9cb1ec8a`。

| 観点 | 入力 | 結果 |
|---|---|---|
| 目的 | 目的と利用者の原文だけ。sha256 `03a6c37aacd85c2db5022d974affd484f47e7927ba7fa7fbe0e100678a5b9205` | 保証 12、作らない物 9 |
| アーキテクチャゲート | 初稿の全文。sha256 `df795faef50bbabc0eeb3d21e602f37679dd5109d0f0638cb52c1e4412e26044` | P1 2 件、P2 6 件、P3 8 件 |
| 代替構成 | A0 だけ。sha256 `cb87016b63b160474a9119c89cb7d8b3e1c7075f82a400636dca0fbc60cc8dd1` | 同じ骨格を推奨（起動の写しを先に置き、1 スライスで消す） |

採否（主担当が code で確かめてから決めた）:

| 指摘 | 採否 |
|---|---|
| P1: 必須の子が Ready の前に親か兄弟の失敗で閉じると、元の例外が消える（3 件とも） | 採用。D4 の表と AC4 の (b)〜(e) |
| P1: 閉鎖の決着は `ReleaseAll` の途中へ同期に戻る。初稿の D5 の理由は誤り | 採用。D5 を書き直した。案の「解放中の印」は足さず、今ある token の取消を読む（取消すのは `ReleaseAll` だけなので同じ意味になる） |
| 片付けより先に戻り、directory の close と重なる（3 件とも） | 採用。`WhenGenerationSettled` |
| hook の取消と途中の撤去を起動の失敗に変えるのは、目的の「起動の成否を変えない」に反する | 採用。初稿の決定を取り消し、今と同じ正常に戻す |
| Remove の写し、写しを通らない呼び出しの検査、名前が旧いだけの 2 つ、`Completed` の置き場所、IL の許可表 | 採用。D4・D7・D10・AC1・AC6・AC8・AC12 |
| 消す前に旧新を並べて比べる test | 採用。§4 の 1 |
| 診断の保留の表示、メモリの警告、文書と例外の文の漏れ、道具の確かめ方、log の 1 行 | 採用。D11・D6・AC11・§5・D4 |
| 失敗した祖先の無い `ParentRemoved` を `InvalidOperationException` に揃える | 採用。「起動で変わる」の 1 |
| 未定義の名前の例外を今の型へ写す | 不採用。失敗である事と名前は残り、型だけのための分岐を持たない。「起動で変わる」の 2 |
| `FailedParent_*` の前半と `Join_NewAndLegacyRequestsShareInstance` の行き先 | 採用。§5.2 |
| 公開の例外に `InnerException` を足す、起動を `Transitions.Switch` に乗せる | 不採用。前者は公開の契約の変更で対象外。後者は初回 Scene の hook が出す遷移を Busy で拒む |

D4・D5 を書き直したので、アーキテクチャゲートの担当が直した所だけを再確認した（入力の sha256 `58728354672ab6d42e14737711375a0428639aa49d25167817a5aa36be04f326`）。P1 の 2 件は塞がり、P2 3 件・P3 4 件が出た。全部採用した: 後始末の `Remove` の途中の終了、閉鎖の行の優先、Ready の後の撤去での解放の失敗、「変わる」の行の 5 と 6、元の失敗を探す順、AC1 の範囲、D11 の条件。この採用の後の本文は再確認を受けていない。

外部計画レビューの 1 巡目は、起草と別の系列（OpenAI GPT-5.6 Luna、Codex CLI、読み取りだけ）が `16ec9ff440ca8f9f6a594cb5a73ac4e3a63bddd0` の全文を読んだ。阻害 1 件（ロード中の同じ個体への反復した `Remove` を守る test が無くなる）と、凍結前に直す 1 件（公開の型の comment に消える名前が残る）を、code で確かめてから両方採用した。§5.2 の 1 件を「消す」から「移す」へ変え、AC11 の範囲を広げた。受け入れ境界と責務は変えていないので、A2 はやり直さない。2 巡目（`ec76ef7b`）で 2 件とも閉じた。

PR の review（2026-12-25、`ec76ef7b` を対象にした静的レビュー）の 4 件は、code で確かめて全部採用した。起動の撤去の相手（D4・AC14・P15・「変わる 7」）、閉鎖の途中からの `ReleaseAll` の再入（D5・AC5・P14）、先発だけが取り下げられた時の `Completed`（D7・AC8・P16）、patch ごとの test の名前（§5.3）。初稿の A2 と上の外部計画レビューは、どれも見落としていた。同じ review の 2 巡目（`7989542b`）は 4 件の反映を確認し、2 件を足した。どちらも code で確かめて採用した: 呼ぶ前に隔離済みの個体の扱い（D4・AC14・「変わる 7」）、P2 が切る経路の範囲（P2・P17・AC4 の (f)）。

外部計画レビューの 3 巡目（`7989542b` の修正差分）は 2 件を阻害とした。(1) 後始末の `Remove` が例外で終わる経路の判定が無い: 採用（D5・AC5・P14）。(2) `IsSceneLoaded` の条件のため AC14 が起動の経路で実行できない: 729 行はこの条件を通らないので、AC14 は成り立つ。後始末の側の扱いが書かれていなかった点だけを採用し、今の条件を変えない事を D4 に書いた。

同じ PR の review の 3 巡目（`6999ee7d`・`240e7474`）は 2 件を指摘し、code で確かめて両方採用した: 隔離済みの個体で直ちに戻れるのは部分木の結果が確定した後だけである事、撤去を予約済みの個体は `IsSceneLoaded` が true なので後始末でも待ちが変わる事。あわせて主担当が全文を code と突き合わせ直し、次を直した: 予約の無いロード中と、祖先が閉じただけの個体でも同じ差が出る事（D4 の表の (a)・(c)）、D8 の「当たらない」の誤り、祖先だけが失敗した時に祖先の片付けを待つ規則の欠け（D4・AC4 の (f)）。P18・P19 を足した。同じ review の 4 巡目（`c1c101b3`）は 2 件の解消を確認し、初期化の途中の群の根では旧い入口がその場で撤去を始める事が表に無いと指摘した。code で確かめて採用した（D4 の表の (f)、D8、AC14、§4 の 1）。

目的と利用者の文言は変えていないので、目的レビューのやり直しは要らない。

### 5.2 旧い入口の test の行き先

読み取りだけの照合で決めた（test は流していない）。旧い入口を主題にする 4 file の 53 件は、**消す 33・移す 20**。「消す」は、名指しの test の言明を読んで同じ保証が在るか、守る対象そのものが消える物に限る。

**先に行う事:** `SceneOperationTestBase` は `SceneOperationTests.cs` の末尾に在り、新しい入口の test の大半が継ぐ。`Tests/Scene/SceneOperationTestBase.cs` へ出し、`Ops` だけを消す。class の名前は変えない（AC1 の検索は語の単位で行うので当たらない）。

#### 移す 20 件

| 元の test | 移した後に見る事 | 置き場所 |
|---|---|---|
| `JoinAndRepeat_ShareOnlyOneLifetime` | Ready の個体への `Add` は同じ個体を返し、Unity のロードは 1 回。撤去の途中の 2 つの `Remove` は両方 `Removed` で決着し、解放と `Removed` の通知は 1 回 | A |
| `StabledFault_RetainsTargetUntilRemoval`（`Remove_RepeatedWhileLoading_RemovesOnceAfterReady` に改名） | 後半: ロード中の同じ個体へ `Remove` を 3 回出すと、Ready までは 3 つとも決着せず、個体も残る。Ready の後に 3 つとも `Removed`（`ReachedReady` は true）で決着し、解放と `Removed` の通知は 1 回。前半（`OnStabled` の失敗）は `SceneFailureReclaimTests.StabledFault_AllRequestsFail` が守るので消す | A |
| `Reentry_DoesNotAdoptOldTarget` | 自分の PreUnloading の通知の中の `Add` は次の世代を得て、それは残る。古い `WhenEnded` の続きから出した `Add` と `Remove` は新しい個体だけに効く | A |
| `ReentrantRemoval_KeepsSuccessorPendingUnload` | 古い世代の終わりの通知の中で出した次の世代の `Remove` が、古い世代の片付けに消されず、Ready の後に効く（取消・失敗・保留の 3 つ） | A |
| `ParentOwnsChild_DuplicateUnloadJoins` | 親の撤去の途中で子に出した `Remove` は合流し、通知・hook・解放は 1 回ずつ | A |
| `FailedParent_ReleasesOnlyUnstartedClaims` | 前半: 取消の callback の中から子の `Remove` と親の `Add` を出して callback が投げても、親の `Add` は次の世代で叶う。後半: 兄弟の片方の PreUnload が投げても、もう片方が終わるまで親の `Remove` は決着しない | A |
| `NameOnlyAdd_ChildStartsAfterAncestorStabled` | 自動で作られた親の `OnStabled` が戻るまで、子の Unity のロードを始めない | A |
| `UnloadNecessaryChildInWindow_GroupContinues` | 締切の前に必須の子を `Remove` しても群は取り消されず、その子だけが親の Ready の後に外れる | A |
| `UnloadDuringAncestorLoad_CancelsInWindow` | 自動で作られた祖先のロード中に対象を `Remove` すると、対象は出ずに終わり、祖先も残らない | A |
| `AddAfterDeferredUnload_GetsNextGeneration` | ロード中の `Remove` の後、Ready の前の `Add` は次の世代になり、残る | A |
| `DisposeDuringOldUnload_DoesNotCreateSuccessor` | 撤去を待つ次の世代は、閉鎖の後に撤去の gate が開いても作られない。閉鎖の後の `Add` は `Rejected(DirectorClosed)` | B |
| `DisposeFromStateEvents_StopsFurtherWork` | 5 つの状態の通知の中の閉鎖の後、ロード・hook・通知・解放が進まない | B |
| `DisposeDuringAfterUnload_FailsLeader` | AfterUnload の途中の閉鎖の後に gate を開けても、`Removed` の通知は出ず、所有も残らない | B |
| `DisposeDuringHooks_BlocksFurtherTransitions` | hook の途中の閉鎖の後、状態が進まない。`IScenes.Closed` の購読者の例外で `Dispose` が止まらない | B |
| `CancelAndMissing_DistinguishTarget` の残り | 個体の無い名前の `Remove` は理由 `None` で、後の `Add` に効かない。未定義の名前の `Add` は同期の `ArgumentException` | `SceneDirectorGuardTests` |
| `LeftoverAfterReleaseFailure_LegacyAddFails` | 1 つ目（OnLoaded の失敗）は `ReclaimReleaseFailure_RequestsSettleWithCleanupFailure` が守るので消す。2 つ目: `OnStabled` の失敗に自分の解放の失敗が重なると、`CleanupFailure` が立ち、次の `Add` は `Rejected(ReleaseFailed)` | `SceneFailureReclaimTests` |
| `ClearHistory_MakesGoBackUnavailable` | 遷移の外の `ClearHistory` の後、`GoBack` は `Rejected(HistoryEmpty)` | `SceneTransitionsTests` |
| `SwitchScene_CanceledAfterPointOfNoReturn_CompletesTransition` | 遷移先のロード中の取消を無視して `Completed`。今の遷移の test の取消は、全部表示の途中に在る | 同上 |
| `SwitchScene_FlagOffResources_AreAllowed` | 距離政策の印が無ければ、セルの名前でも遷移できる | 同上 |
| `SwitchScene_AddToHookThrowsOce_ReturnsNormally` | 期待を変える。遷移先の hook が自分で投げた取消の例外は `Canceled` ではなく、段 `AddTo` の `Failed` になる | 同上 |

A は新設の `Tests/Scene/SceneRequestLifetimeTests.cs`、B は新設の `Tests/Scene/SceneDirectorCloseTests.cs`。

#### 消す 33 件

| 元の test | 同じ保証を持つ test、または消えた対象 |
|---|---|
| `OnDemandChild_JoinsEndsAndReenters` | `SceneInstanceContractTests.Join_NewAndLegacyRequestsShareInstance`（自身も旧い入口を使うので、`Add` 2 つの合流に書き直し `Join_RequestsShareInstance` に改名する）、`SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved` |
| `DisplayWait_DoesNotUnloadReplacement` | `Switch_FromReplacedDuringShow_RemovesOnlyCapturedInstance` |
| `ParentRemovedAfterPreLoad_LegacyThrowsInvalidOperation` | `SceneTreeClosureTests` の `ParentRemove_WaitsChild_*` |
| `LegacyCancelAfterPoNR_Ignored_InstanceStays` | 新しい入口は逆の規則。`SceneDemandTests.SoleWithdraw_AfterPoNR_ReadyThenRemoved` |
| `LeaderCancel_JoinerReturnsNormally`、`JoinerToken_WithdrawsBeforePoNR_IgnoredAfter` | `SceneDemandTests` の `WithdrawOneOfTwo_*` と `WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance` |
| `OperationTasks_AwaitTwice` | 型が消える。再 `await` は `UnawaitedFailure_LoggedOnce`、`SubtreeReleaseResult_StableOnReawaitAndAncestor` |
| `LegacyUnloadNecessaryChildBeforeRootReady_WaitsForRoot` | `SceneInstanceContractTests.NecessaryChildRemovedBeforeRootReady_WaitsForRoot` |
| `AfterOnLoadedTaskFault_RequestFails_InstanceStays`、`PendingInstance_AfterTaskAndHideRunAfterRemovalStarts`、`LegacyJoiner_SharesLeaderPostProcess` | 旧い Add の後処理が消える（D8） |
| 単独の Add・Unload の表示の 6 件（`LegacyLeaderShowCanceled_*`、`LegacyUnload_*` の 3 件、`LegacyAdd_*` の 2 件） | 機能が消える（D8）。遷移の表示は `Switch_ShowFails_*`・`Switch_HideFails_*`・`Switch_RemoveFromFails_*`・`Result_CompoundFailures_KeepFirstStage` |
| `SceneDirectorTransitionTests` の残り 16 件 | 糖衣が消える。遷移の層の同じ場面を `SceneTransitionsTests` が持つ。うち `SwitchScene_UnregisteredIdentity_*`・`SwitchScene_DestroyedResource_*` の 2 件は、`from` が名前から個体に変わり場面が無くなる |

定義が破棄された個体を `from` に渡す場面だけは、対応する test が無い。判定の code（`ThrowIfStreamByDistanceCandidate`）を変えないので足さない。

#### ほかの file の旧い呼び出し

呼び出しを置き換えるだけでは通らない、または言明が空になる形は次の 8 つに限られる。B はこの規則で直し、直した言明を AC6 の表に載せる。

| 形 | 直し方 |
|---|---|
| 失敗した要求の例外の型 | `SceneNotReadyException` を受け、`End.Failure` を元の例外と比べる。`Message` に Scene の名前が在る事だけを見る言明は、新しい例外の文でも通ってしまうので使わない |
| 失敗した要求の log | 元の例外が 1 回 log される。`LogAssert.Expect` を足す |
| `Remove` された `Add` | 正常に戻らず `SceneNotReadyException`（理由 `Removed`）になる |
| 取り下げた `Add` | 取消の時に決着し、片付けを待たない。「もう居ない」を見る前に `WhenEnded` を待つ |
| ロード中の `Remove` | すぐには戻らない。gate を開ける前に待つと止まる。gate の後で待つ |
| Ready の後に遅れて始まる撤去 | `Add` の決着は撤去より先。撤去を待ってから「もう居ない」を見る |
| `SceneLoad` の行 | 要求の決着の後に書かれうる。行が出た事を待ってから読む |
| 書き手の無くなる段（D6） | その言明を消す。ロード中の 2 回目の `Remove` の段は `AlreadyDeferred` ではなく `Deferred` |

形の外で、場面から作り直す物:

- `SceneDirectorFailedLoadCleanupTests` の `Recover_FailedPreUnload`・`Recover_FailedUnityUnload`・`Recover_FailedAfterUnload`: 初期化の途中の撤去を前提にしていて、そのままでは止まる（D8）。親の下に置き、親を `Remove` して始める。
- `SceneTreeClosureTests.LineageOnlyAdmission`: 受理だけの状態を表示の gate で作っている。別の止め方が要る。
- `SceneDirectorTelemetryTests` の表示の 7 件、`SceneFailureReclaimTests.LegacyNecessaryChildAdd_*` の 2 件、`SceneRemovalFailureTests.CleanupFaults_LegacyUnload_ReturnsNormally`、`SceneRemovedLoadFailureTests` の旧い Unload の場合、`SceneDirectorAddSceneTests.AddScene_AfterOnLoadedTask_IsExecuted`: 対象が消えるので消す。

手直しが要る件数の見積り（全件中）: Telemetry 15/22、Cancellation 9/9、FailedLoadCleanup 10/12、FailureReclaim 16/32、ContentLoader 5/14、TreeClosure 4/28、ほかは各 file 0〜2。

### 5.3 誤った実装の patch

名指しの test は下の名前で B が作る。名前を変えない移した test は、元の名前のまま §5.2 の置き場所へ入れる。patch の file は判定 C の担当が言明から書く。class の略: 起動 = `StartupSceneRequestsTests`、寿命 = `SceneRequestLifetimeTests`、閉鎖 = `SceneDirectorCloseTests`、進捗 = `SceneDirectorMiscTests`。

| patch | 言明 | AC | 赤になる test（括弧は場面） |
|---|---|---|---|
| P1 | 起動の写しが、元の例外ではなく `SceneNotReadyException` を投げる | AC2 | 起動 `Add_HookThrows_ReturnsOriginalException` |
| P2 | 起動の写しが、`ParentRemoved` の時に、自分の `Failure` しか見ない（群の `SceneGroup.Failure` と祖先の `Failure` の両方を見ない） | AC4 | 起動 `Add_GroupFailure_ReturnsOriginalAfterCleanup`（(b) 子の Ready の前に親が失敗、(d) 3 段の根が失敗、(e) 兄弟が失敗） |
| P3 | 起動の写しが、祖先の Ready を待たない | AC4 | 起動 `Add_NecessaryChild_WaitsAncestorReady`（(a)）、`Add_GroupFailure_ReturnsOriginalAfterCleanup`（(c) 子の Ready の後に親が失敗） |
| P4 | 起動の写しが、「生成と片付けの終わり」を待たずに返す | AC4・AC5 | 起動 `Add_GroupFailure_ReturnsOriginalAfterCleanup`（(b)。親の片付けを gate で止め、その間は戻らない事を見る）、`Add_ClosedWhileLoading_ReturnsAfterGeneration`（取消と閉鎖） |
| P5 | `Completed` の通知を、生成の失敗を拾う try の中へ移す | AC8 | 進捗 `Progress_ReportThrows_RequestStaysReady` |
| P6 | Ready の前に来た `Remove` の印を、Ready の後に消費しない（`PendingUnload` の書き手を消し過ぎた形） | AC7 | 寿命 `Remove_RepeatedWhileLoading_RemovesOnceAfterReady` |
| P7 | 撤去の途中の `Add` に、次の世代ではなく古い個体を渡す | AC7 | 寿命 `Reentry_DoesNotAdoptOldTarget` |
| P8 | 閉鎖の後、撤去を待っていた次の世代を作る | AC7 | 閉鎖 `DisposeDuringOldUnload_DoesNotCreateSuccessor` |
| P9 | 名前だけの `Add` が、祖先の Ready を待たずに子のロードを始める | AC7 | 寿命 `NameOnlyAdd_ChildStartsAfterAncestorStabled` |
| P10 | 締切の前の必須の子の `Remove` で、群の全体を取り消す | AC7 | 寿命 `UnloadNecessaryChildInWindow_GroupContinues` |
| P11 | 遷移の token を、表示の後も見る | AC7 | `SceneTransitionsTests.SwitchScene_CanceledAfterPointOfNoReturn_CompletesTransition` |
| P12 | 祖先の引き継ぎで、行を出さない印を渡さない | AC12 | `SceneDirectorTelemetryTests.AncestorHandover_WritesOneLoadRowPerRequest` |
| P13 | 起動の写しが、返す直前に閉鎖を見ない | AC5 | 起動 `Add_ClosedWhileWaitingRemoval_ReportsClosure` |
| P14 | 起動の失敗の catch が、token が取消済みでも `ReleaseAll` を呼ぶ | AC5 | 起動 `StartupFailure_ClosedDuringRemove_DoesNotReenterRelease`（外側の解放の中で token を取消し、実物の Director を閉じる。解放の開始が 1 回だけで、「Director の閉鎖の終わり」が「資産の解放」より先に記録される事を見る） |
| P15 | 起動の写しが、個体ではなく名前で `Remove` する | AC14 | 起動 `Remove_CurrentLeaving_WaitsItAndKeepsNextGeneration` |
| P16 | `Completed` を、個体が Ready に達したら、取り下げ済みの作り手にも出す | AC8 | 進捗 `Progress_CreatorWithdrawn_NoOneReceivesCompleted` |
| P17 | 起動の写しが、祖先の `Failure` だけを見ない（自分と群は見る） | AC4 | 起動 `Add_AncestorOfOtherRequestFails_ReturnsAncestorException`（(f)） |
| P18 | 起動の写しの Remove が、撤去を予約済みの個体で待たずに正常に戻る（今の `UnloadScene` の形） | AC14 | 起動 `Remove_BeforeReadyOrReserved_WaitsUntilRemoved`（D4 の (b)。同じ test が (a)・(c)・(f) も場面として持つ） |
| P19 | 起動の写しの Remove が、`Remove` の結果ではなく個体の終わり（`WhenEnded`）で戻る | AC14 | 起動 `Remove_Quarantined_ReturnsReleaseFailureWhenSettled`（(e) の未確定。親の unload の失敗の後、子の解放を gate で止める） |

P1〜P19 は 1 本ずつ当てる。P2 と P17 は、元の失敗を探す別々の経路を切る。群の `Failure` だけを見ない誤りは、群の根が同じ例外を持つので (b)〜(e) では赤にならない。根の `Failure` が空になるのは根の撤去が先に決まっていた時だけなので、patch を作らず、発見 C が探す順を code で確かめる。移した test のうち patch の無い物（個体の無い `Remove`、履歴の消去など）は、消した後の code に同じ判定が残る事を差分で読む。

## 6. Phase B 実装結果

未着手

## 7. Phase C

未着手

## 8. Phase C'

未着手

## 9. Phase D

未着手
