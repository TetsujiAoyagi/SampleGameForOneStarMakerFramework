# Scene System SS-5 の事前調査（develop `be0d2c8b` の状態・印・終端処理を読んだ記録）

## 0. メタデータ

- type: research
- 位置づけ: SS-5（[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9「Director を境界に沿って分ける」）の A0・A1 に先立つ、読解だけの調査の記録である。**実装指示でも、採用された計画でもない。** §1〜§5 は確かめた事実と、印を付けた推論である。§6 は調査者の提案で、**owner 未採否**。本書を根拠に実装を始めない
- status: 2026-12-17 の初稿。owner の依頼（SS-2 の完了の後、SS-5 の事前調査だけを独立に行う。実装はしない。下の 5 つの問いに答える）で書いた
- owner: root（依頼者）
- created: 2026-12-17
- expires: 2027-02-28、または下の harvest 先への取り込み。期限時は owner が更新・廃止を判断する
- harvest to: §1〜§5 は SS-5（分けるなら各スライス）の HANDOFF の A0 の入力。§6 は、owner が採る部分だけを `SCENE_SYSTEM_PROGRAM.md` §9 の SS-5 の項へ移す。取り込んだ後、または採らないと決めた後に本書を `git rm` する。公開面へは移さない
- 参照 base: `be0d2c8bcb1098e45b34a26acb1e327c95539925`（2026-12-17 の `origin/develop`。SS-2 の PR #302 の merge の後）。行番号と行数は全てこの commit の値である
- 実測: code と文書の静的な読解だけ。Unity と test は実行していない

文書にモデル・製品の担当割当を書かない。

**答える問い（owner の依頼のとおり）。** (1) 現在の状態・フラグの全種類と書き手。(2) 構造上発生し得ないはずなのに、表現可能になっている状態。(3) 同一の意味を複数のフラグで表現している箇所。(4) 通常撤去・取消・失敗回収の共通部分と本質的な差。(5) 分割によって消える複雑性と、分割しても残る複雑性。§1〜§5 が順に答える。

**読み方。** file 名は `unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/` の下の名前で、`SceneDirector.` の接頭辞を略す（`Instances.cs:752` は `SceneDirector.Instances.cs` の 752 行、`Director.cs` は `SceneDirector.cs`）。それ以外の file（`SceneLifetime.cs`・`SceneBase.cs` 等）は名前をそのまま書く。印は、〔推論〕＝読んだ事実からの推論、〔未確認〕＝読んでいないか、code からは決まらない事。印の無い行番号付きの記述は、その行を base で読んで確かめた事実である。

## 要約

1. **状態の置き場は 8 か所で、個体の印の書き手は 6 file に散っている。** `SceneInstance` には、どの partial からも代入できる member が 22 個ある。合流を閉じる `MarkClosing` は 5 file の 12 か所、終わりの原因を決める `DecideReason` は 5 file の 20 か所、終わりを固定する `Fix` は 4 file の 6 か所から呼ばれる（§1）。SS-1・SS-2 が契約を足した分だけ印は増えた。増えた事は契約の実装で、欠陥ではない。ただし program §13 の完了条件 5（個体の印と終端処理の書き手が 1 か所）までの距離は、program §2.7 が書いた時点（組の 4 つの印を 3 file が書く）より長い。
2. **起きないはずの状態を止めているのは、型ではなく guard の位置である。** 代表は 6 つ（§2）。そのうち 1 つは逆向きで、起きない状態のための分岐が code に残っている（`ParentReclaim` を Ready の手順で読む 2 行。今の書き手の下では真にならない〔推論〕）。
3. **同じ意味の重複は 8 組ある（§3）。** うち 2 組は契約が区別を求める物を含み、畳めない。重いのは「Ready の後に外す」を運ぶ 5 つの印と、「去りつつある」を表す 6 つの表現で、判定の式が呼び出しの場所ごとに違う。
4. **撤去の経路は 3 つだが、終端まで運ぶ code は 2 つである（§4）。** 失敗の回収は自前の終端を持たず、根の `SceneState` を見て通常の撤去か取消の掃除を選ぶ。3 つが共有するのは、閉じ始めの区間、片付けの記録、隔離、終わりの公開、終端の尾である（終端の尾は同じ並びが 2 か所に在る）。本質の差の中心は 3 つ（走らせてよい hook、「ちょうど 1 回」の単位、原因と報告）で、失敗の回収に固有なのは他の実行者との調停だけである。
5. **file を分けて消えるのは、書き手の散らばりと重複である。消えないのは、await と外部の code の呼び出しのたびに世界が変わる事から来る再確認と、木・群・世代の契約そのものである（§5）。** 旧い入口の写像の複雑性は、分割では消えず、旧い入口の置き場所の決定で消える。
6. **提案（§6）: SS-5 は「どの class へ移すか」ではなく「何の書き手を 1 つにするか」で 7 つに分ける。** 表現を畳むスライスを先に、移動を後にする。先頭は終端処理（SS-1 と SS-2 の両方が入力を送った場所）で、SS-3・SS-4 が変える関数と重ならない〔推論〕。

## 1. 現在の状態・印の全種類と書き手

### 1.1 規模

`SceneDirector` は 9 個の partial で 6,298 行である。

| file | 行 | 主な中身 |
|---|---|---|
| `Loading.cs` | 1,737 | 旧い Add の写像（45-519）、世代の生成の手順、PreLoad、Unity のロードと Ready までの段 |
| `Instances.cs` | 1,412 | 群（`SceneGroup`）、`IScenes` の入口、受理、需要、Ready の手順、終わりの公開、新しい Remove |
| `TreeClosure.cs` | 977 | `SubtreeDrain`、結ぶ判定、閉じ始めの区間、drain と cohort の相、片付けの記録、隔離、部分木の結果 |
| `Unloading.cs` | 765 | 旧い Unload の写像、撤去の所有、3 相、取消の掃除、Unity の unload |
| `Director.cs` | 523 | field、`ScenePair`、ctor、閉鎖（`Release`）、query、`TransitionSceneState` |
| `FailedLoadCleanup.cs` | 323 | 失敗した群の回収、取消を決めた群の掃除 |
| `Transitions.cs` | 280 | Switch・GoBack・履歴・遷移計画 |
| `Operations.cs` | 195 | 追跡付きの旧い入口、`UnloadClaim`、`LoadFlight`、`IsLeaving` |
| `DebugSnapshot.cs` | 86 | 観測の写し |

- program §2.7 は旧い base（`8199d89e`）で「7 file・2,947 行」と書いた。その後 `Instances.cs`（SS-1）と `TreeClosure.cs`（SS-2）が加わり、行数は約 2.1 倍になった。
- 状態を持つ型は Director の外にも在る: `SceneLifetime.cs`（`SceneInstance`、477 行）、`SceneRequest.cs`（382 行）、`SceneLifecycleManager.cs`（146 行）、`SceneBase.cs`（448 行）。判定表の `SceneDemandPolicy.cs`（125 行）は状態を持たない。
- test は `unity/Assets/OneStarMaker/Tests/Scene/` の 37 file で、test の属性（`[Test]`・`[UnityTest]`・`[TestCase]`）は 30 file に 342 個ある。
- `Director.cs:23-31` の partial の一覧の comment は `TreeClosure.cs` を挙げていない。

### 1.2 状態の置き場（8 か所）

| # | 置き場 | 定義 | 持つ物 |
|---|---|---|---|
| 1 | `SceneLifecycleManager._state` | `SceneLifecycleManager.cs`、`SceneState.cs` | 個体の手順の段（14 値） |
| 2 | `ScenePair` | `Director.cs:36-98` | 登録済みの個体の組の印（6 個。1 個は別名） |
| 3 | `SceneInstance` | `SceneLifetime.cs` | 世代の印と完了の source（名前の付いた操作の後ろに在る印は §1.5、自由に書ける member 22 個は §1.6） |
| 4 | `SceneGroup` | `Instances.cs:18-82` | 群の締切・取消・掃除と回収の実行の記録 |
| 5 | `SceneRequest` | `SceneRequest.cs` | 要求の結果と需要 |
| 6 | `UnloadClaim` | `Operations.cs:167-180` | 撤去の所有（組・先発・完了） |
| 7 | `SubtreeDrain` | `TreeClosure.cs:28-152` | 閉じている部分木の member ごとの段と残数 |
| 8 | Director の台帳 | `Director.cs`・`Instances.cs`・`TreeClosure.cs` の field | 名前と世代の表、進行中の操作、隔離、閉鎖 |

`SceneLifetime.cs:43` の comment は「状態の持ち主は Director である。この型は印と完了の source を持つだけで、判定はしない」と書く。つまり 3 は入れ物で、書き手は全部 Director の partial の側に在る。

### 1.3 `SceneState`（14 値）を進める所と、通知を出す所

進めるのは `SceneLifecycleManager.TransitionTo`（`SceneLifecycleManager.cs:71`）だけだが、それを呼ぶ所は 2 つの class に分かれる。

| 値 | 進める所 | `StateChanged` の通知 |
|---|---|---|
| `PreLoading` | `SceneBase.cs:324` | `Loading.cs:1291-1292`（Director が手で出す。**遷移より前**） |
| `PreLoaded` | `SceneBase.cs:327` | `Loading.cs:1296-1298`（手で出す） |
| `Loading` | `Loading.cs:1468` | `TransitionSceneState` が遷移の後に出す（`Director.cs:501-521`） |
| `Loaded`・`WaitLoadChildScene` | `Loading.cs:1481`・`:1482` | 同上 |
| `Initializing` | `Loading.cs:1535` | 同上（通知の前に drain の数を減らす。`Director.cs:507-511`） |
| `Stable` | `Loading.cs:1551` | 同上 |
| `LoadCanceled` | `Unloading.cs:675` | 同上 |
| `PreUnloading` | `SceneBase.cs:348` | `Unloading.cs:402-403`（手で出す。**遷移より前**。間に ViewOut が入る。`:407`） |
| `PreUnloaded` | `SceneBase.cs:352` | `Unloading.cs:413-415`（手で出す） |
| `Unloading`・`Unloaded` | `Unloading.cs:429`・`:440` | `TransitionSceneState` |
| `AfterUnloading` | `SceneBase.cs:359` | 出さない（`Removed` の通知が `AfterUnloading` を運ぶ。`Unloading.cs:502-504`） |

- `SceneBase` が進めるのは 5 値、Director が `TransitionSceneState` で進めるのは 8 値（呼び出しは `Loading.cs` に 5、`Unloading.cs` に 3）で、program §2.7 の観察は今も同じである。
- 導出の述語は `SceneLifecycleManager.cs:33-59` に 7 つある（`IsInLoadingPhase`・`IsActive`・`IsUnloadStarted`・`IsLoadedOrActive`・`IsNone`・`IsLoadCanceled`・`IsInAfterUnloading`）。Director の partial はこのうち 5 つを合わせて 42 か所で読む（`IsUnloadStarted` 19、`IsActive` 15、`IsLoadCanceled` 5、`IsNone` 2、`IsInLoadingPhase` 1）。

### 1.4 `ScenePair` の印

| 印 | 定義 | 立てる・書く所 | 消す所 |
|---|---|---|---|
| `Claim`（撤去の所有） | `Director.cs:53` | `Unloading.cs:273`（`TakeClaim`） | `Unloading.cs:283`（`DetachClaim`）、`Director.cs:407`（閉鎖） |
| `PendingUnload`（保留） | `Director.cs:59-63`。`Lifetime.RemovalMarked` の別名 | `Unloading.cs:131`・`:143` | `Instances.cs:897`・`:950`、`TreeClosure.cs:764`、`Unloading.cs:491`・`:711`、`FailedLoadCleanup.cs:99` |
| `ParentReclaim`（親の撤去による回収の予約） | `Director.cs:69` | `TreeClosure.cs:407` | `Instances.cs:964`、`TreeClosure.cs:765`、`Unloading.cs:492`・`:712`、`FailedLoadCleanup.cs:100` |
| `BackendSceneLoaded` | `Director.cs:76` | `Loading.cs:1277`・`:1478` | — |
| `ContentRecord` | `Director.cs:84` | `Loading.cs:1706` | — |
| `CleanupCompletion`（取消の掃除の 1 回） | `Director.cs:87` | `Unloading.cs:548` | — |

`PendingUnload` と `ParentReclaim` は、立てる所が 1〜2 か所なのに、消す所が 4 file の 5〜6 か所に在る。終端の経路が複数あり、各経路が自分で消しているからである（§4.2）。

### 1.5 `SceneInstance` の印（method の後ろに在る物）

setter が private で、名前の付いた操作からしか変わらない。

| 印 | 定義（`SceneLifetime.cs`） | 操作 | 操作を呼ぶ所 |
|---|---|---|---|
| `IsClosing` | `:93` | `MarkClosing`（`:257`）、`MarkClosingQuietly`（`:267`）、`MarkClosedByAncestor`（`:270`）、`FixReleaseFailed`（`:308`）、`Fix`（`:336`） | `MarkClosing` は 12 か所（`FailedLoadCleanup.cs:62`、`Instances.cs:737`・`:785`・`:1268`、`Loading.cs:943`・`:1023`・`:1047`・`:1382`、`TreeClosure.cs:306`・`:311`・`:439`、`Unloading.cs:271`）。`MarkClosingQuietly` は 4 か所（`FailedLoadCleanup.cs:134`、`Instances.cs:727`、`TreeClosure.cs:303`・`:333`） |
| `ClosedByAncestor` | `:135` | `MarkClosedByAncestor` | `TreeClosure.cs:373` だけ |
| `HasReachedReady` | `:91` | `FixReady`（`:292`） | `Instances.cs:769` だけ |
| `DecidedReason`・`Failure` | `:119`・`:122` | `DecideReason`（`:277`。最初の決定が勝つ） | 20 か所（`FailedLoadCleanup.cs:119`・`:123`・`:127`、`Instances.cs:705`・`:726`・`:782`・`:1218`・`:1286`・`:1300`、`Loading.cs:927`・`:1022`・`:1046`・`:1053`・`:1380`、`TreeClosure.cs:371`・`:582`、`Unloading.cs:116`・`:142`・`:610`・`:619`） |
| `_end`（`IsEnded`・`IsFixed`・`End`）、`_legacyEnd`・`_legacyFixed` | `:61-63`、`:108`・`:111` | `Fix`（`:336`） | 6 か所（`Instances.cs:1219`、`TreeClosure.cs:386`、`Unloading.cs:493`・`:713`、`Director.cs:406`・`:418`） |
| `ReleaseFailure`（と `_end`） | `:129` | `FixReleaseFailed`（`:308`） | `TreeClosure.cs:762`（`Quarantine`）だけ |
| `ParentCore` | `:87` | `BindParent`、`BindParentIfKnown` | `Loading.cs:679`・`:1243`・`:1247`、`Instances.cs:302` |
| `_servicePhase`・`_service` | `:59-60` | `PublishService`、`EndService`（`MarkClosing` と `Publish` の中） | `Loading.cs:1552` |

終わりの公開は `PublishEnd`（`Instances.cs:1052`）の 1 関数で、7 か所から呼ばれる（`Instances.cs:1220`、`TreeClosure.cs:444`・`:774`、`Unloading.cs:508`・`:722`、`Director.cs:430`・`:435`）。

### 1.6 `SceneInstance` の印（自由に書ける member。22 個）

`internal { get; set; }` で、Director のどの partial からも代入できる。

| 印 | 定義 | 書く所 | 意味 |
|---|---|---|---|
| `RemovalMarked` | `:152` | `Instances.cs:1285`・`:1294`、`Unloading.cs:115`、別名 `PendingUnload` 経由で §1.4 の 8 か所 | Ready の前に撤去を頼まれた |
| `Reserved` | `:155` | `Instances.cs:692`・`:695` | 締切の後に需要が 0 になった（Ready の後に回収する予約） |
| `RemoveAfterReady` | `:194` | `Instances.cs:1307`（立てる）・`:896`（消す） | 新しい Remove を Ready の公開の後へ遅らせた |
| `PublishingReady` | `:189` | `Instances.cs:806`・`:822` | Ready の通知と継続を走らせている最中 |
| `ReadyRemoval` | `:181` | `Instances.cs:953` | Ready の後の撤去の完了 |
| `SubtreeCloseStarted` | `:146` | `TreeClosure.cs:332`・`:374` | 部分木を閉じ始めた、または閉じられた（§2.6） |
| `Drain` | `:143` | `TreeClosure.cs:428`・`:490`、`Unloading.cs:371`（外す） | この世代を根にした drain |
| `Drains` | `:138` | `TreeClosure.cs:466`、`Instances.cs:1065`（外す）、`Unloading.cs:380`（要素を除く） | この世代を数えている drain の列 |
| `PhaseHolds` | `:149` | `TreeClosure.cs:660`・`:672` | cohort の相が持っている数（台帳 `_phaseHeld` と対） |
| `Removals` | `:186` | `Instances.cs:1170`・`:1238`、`TreeClosure.cs:889` | この世代を待つ `SceneRemoval` の列 |
| `IsRegistered`・`Group` | `:166`・`:158` | `Loading.cs:1267`・`:1266` | 登録済み、属する群 |
| `Lineage` | `:163` | `AddLineage`（`SceneLifetime.cs:244`）の中だけ。呼ぶのは `Instances.cs:463`・`:474` | 受理の時点の祖先の鎖 |
| `Build` | `:175` | `Instances.cs:323` | 生成の手順の完了 |
| `OwnFault` | `:218` | `Loading.cs:884` | 自分の段で投げた例外 |
| `FailureLogged` | `:209` | `Instances.cs:1197` | 失敗をログ済み |
| `HasNewRequest` | `:212` | `Instances.cs:319` | 新しい入口の要求が居る |
| `LegacyFailure` | `:172` | `FailedLoadCleanup.cs:130`、`Loading.cs:930`・`:940`・`:948`・`:1381`、`TreeClosure.cs:385` | 旧い入口へ返す例外 |
| `LegacyCreator` | `:197` | `Loading.cs:158` | この世代を作った旧い要求 |
| `LegacyDriver`・`LegacyCompletion` | `:203`・`:206` | `Instances.cs:939`・`:940` | 旧い後処理を行う要求と、その完了 |
| `TransitionPlanned` | `:178` | `Loading.cs:403` | 旧い後処理が遷移計画を起動した |

22 個のうち 5 個（`LegacyFailure`・`LegacyCreator`・`LegacyDriver`・`LegacyCompletion`・`TransitionPlanned`）は旧い入口の写像のためだけに在る。`SceneLifetime.cs` の private の `_legacyEnded`・`_legacyEnd`・`_legacyFixed` と、`ScenePair.PendingUnload` の別名も同じである。

### 1.7 `SceneGroup`・`SceneRequest`・`SubtreeDrain`

| 印 | 定義 | 書く所 | 意味 |
|---|---|---|---|
| `SceneGroup.DeadlinePassed` | `Instances.cs:38` | `Loading.cs:1464` | 締切（群の根の Unity ロードの開始）を越えた |
| `SceneGroup.Canceled` | `Instances.cs:41` | `MarkCanceled`（`Instances.cs:59`。締切の後は何もしない）を `FailedLoadCleanup.cs:55`、`Instances.cs:730`、`TreeClosure.cs:400` が呼ぶ | 群の取消を決めた |
| `SceneGroup.Cleanup` | `Instances.cs:44` | `FailedLoadCleanup.cs:203` | 取消の掃除の flow（群ごとに 1 回） |
| `SceneGroup.Reclaim` | `Instances.cs:47` | `FailedLoadCleanup.cs:37` | 失敗の回収の flow（群ごとに 1 回） |
| `SceneGroup.Failure` | `Instances.cs:50` | `FailedLoadCleanup.cs:40` | 群の失敗の元の例外 |
| `SceneGroup.DeferredMemberRemovals` | `Instances.cs:53` | `Instances.cs:867`（足す）・`:850`（空にする） | 根の Ready を待つ子の撤去 |
| `SceneGroup.Members` | `Instances.cs:32` | `Instances.cs:25`、`Loading.cs:1259`（足す）、`Instances.cs:1101`（除く） | 群の member |
| `SceneRequest` の結果 | `SceneRequest.cs` | `Fix` を `Instances.cs:361`・`:502`・`:795`・`:1144`・`:1148`・`:1184`、`Director.cs:460` が呼ぶ | 要求の決着 |
| `SubtreeDrain` の member の段 | `TreeClosure.cs:28-152` | `NotifyDrainsActive`（`TreeClosure.cs:495`。`Director.cs:510` から）、`NotifyDrainsTerminal`（`TreeClosure.cs:509`。`Instances.cs:1060` から） | ロード中・Active・終わりの 3 値を member ごとに持つ |

### 1.8 Director の台帳

| 台帳 | 足す所 | 除く所 | 意味 |
|---|---|---|---|
| `_currentScenes` | `Loading.cs:1280` | `Unloading.cs:490`・`:710`、閉鎖（`Director.cs:421`） | 名前 → 登録済みの組。隔離した組は閉鎖まで残る |
| `_latest` | `Instances.cs:310`、`Loading.cs:1268`、`Instances.cs:1092` | `Instances.cs:1085` | 名前 → 最新の世代（未登録を含む） |
| `_live` | `Instances.cs:311`、`Loading.cs:1236` | `Instances.cs:1096` | 終わっていない世代の全部 |
| `_requests` | 受理（`Instances.cs`） | 決着 | 未決着か需要を保つ要求 |
| `_inFlightUnloads` | `Unloading.cs:274` | `Unloading.cs:288` | 名前 → 撤去の所有（`ScenePair.Claim` と対） |
| `_inFlightSceneBaseLoads`・`_inFlightUnitySceneLoads` | `Loading.cs` | `Loading.cs` | 進行中の PreLoad と Unity ロード |
| `_quarantined` | `TreeClosure.cs:763` | 閉鎖 | 解放の失敗で隔離した世代 |
| `_unsettledResults` | `TreeClosure.cs` | `TreeClosure.cs` | 部分木の結果が未確定の世代 |
| `_phaseHeld` | `TreeClosure.cs:662` | `TreeClosure.cs:674` | cohort の相が持っている世代（`PhaseHolds` と対） |
| `_runningBuilds`・`_loggedFailures`・`_sequence` | `Loading.cs`・`Instances.cs` | — | 生成の手順の数、ログ済みの例外、連番 |
| `_closed` | `Director.cs:366` | — | 閉鎖（一方向） |
| `_sceneHistory` | `Transitions.cs` | `Transitions.cs` | 遷移の履歴 |

### 1.9 書き手の散らばり

- 個体の終わりに関わる操作（`MarkClosing`・`DecideReason`・`Fix`・`PublishEnd`）は、`Instances.cs`・`Loading.cs`・`TreeClosure.cs`・`Unloading.cs`・`FailedLoadCleanup.cs`・`Director.cs` の 6 file に呼び出しがある。
- 自由に書ける 22 個のうち、2 file 以上から書かれるのは 5 個である（`RemovalMarked`、`Drain`、`Drains`、`Removals`、`LegacyFailure`）。残りの 17 個は書く file が 1 つで、setter を閉じても呼び手は変わらない〔推論〕。
- `ScenePair` の `PendingUnload` と `ParentReclaim` は 4 file から書かれる。
- 一覧は付録 A の検索で取り直せる。

## 2. 構造上は起きないはずなのに、表現できる状態

どれも、今の code で実際に起きる経路を見つけたのではない。型はその状態を許していて、起きない事を guard の位置が守っている、という所である。

### 2.1 祖先に閉じられた個体が Ready に達する

- `ClosedByAncestor` と `HasReachedReady` は別々の bool である。祖先に閉じられた後に Ready が立つ順は契約が禁じている（05-scene §5.14「閉じ始めの時点でロード中だった世代は Ready に達しない」）。
- 止めているのは `Instances.cs:763-766` の早い return 1 つである。`FixReady`（`:769`）はその後に在る。
- **逆向きの残り。** `ParentReclaim` を真にするのは `TreeClosure.cs:407` だけで、その個体には同じ loop の `:373` で `ClosedByAncestor` が立っている。`ClosedByAncestor` は一方向（`SceneLifetime.cs:270-274`）なので、Ready の手順が `Instances.cs:766` を通り過ぎた個体の `ParentReclaim` は偽である。だから `Instances.cs:778` の `|| pair.ParentReclaim` と、`:782-783` の `pair.ParentReclaim ? ParentRemoved` は真にならない〔推論〕。`Instances.cs:964` の消去も同じである〔推論〕。SS-1 の「回収の予約を Ready の後に消費する」形が、SS-2 で「Active に着いた所で祖先の撤去が引き取る」形に替わった後の残りと読める〔推論〕。`TreeClosure.cs:406` の comment はこの印を「診断の印」と書いていて、`osm.scenes` の `parentReclaim`（`DebugSnapshot.cs:40`）としては生きている。

### 2.2 ロード中の個体が撤去の所有を持つ

- `ScenePair.Claim` は `SceneState` に依らず代入できる。撤去の所有は Active（`Initializing`・`Stable`）の個体にしか意味が無い。
- 止めているのは実行時の throw である（`Unloading.cs:332-336`。`RemoveSceneCore` が `IsActive` でなければ `InvalidOperationException`）。`TakeClaim`（`Unloading.cs:268-276`）自身は段を見ない。呼び手 3 か所（`Unloading.cs:252`・`:611`、`TreeClosure.cs:583`）が、それぞれ別の式で先に確かめている。

### 2.3 取り消した群が締切を越える（またはその逆）

- `SceneGroup.Canceled` と `DeadlinePassed` は別々の bool で、両方が真の群は契約上ありえない（締切の前なら取消の掃除、後なら Ready まで進める）。
- 止めているのは 2 か所である。`MarkCanceled` は締切の後なら何もしない（`Instances.cs:59-67`）。締切を立てる側は、先に `Canceled` を見て取消の例外を投げる（`Loading.cs:1459-1464`）。
- 失敗の回収は、締切の後の群にも `MarkCanceled` を呼ぶ（`FailedLoadCleanup.cs:55`）。この呼び出しは締切の後では効かないので、「取消を決めた」の代わりに `group.Failure`（`:40`）と `group.Reclaim`（`:37`）が群の終わりを表す。群が閉じに向かった事を知る問いが、締切の前後で別の印になる。

### 2.4 終わった個体が、名前の表に残る

- 実体の解放が失敗した個体は `ReleaseFailed` で終わる（`TreeClosure.cs:752-780`）が、`_currentScenes` からは除かれない（隔離。除くのは `Unloading.cs:490`・`:710` の正常な終端だけ）。
- だから「`_currentScenes` に在る」は「生きている」を意味しない。読む側が毎回 `IsEnded` か `ReleaseFailure` を合わせて見ている（例: `Instances.cs:274`、`Loading.cs:1105`、`Unloading.cs:95`、`Instances.cs:1088-1090`）。見落とした読み手は、終わった個体を現役として扱う〔推論〕。
- その個体の `SceneState` は失敗した相で止まり、3 通りある: `Unloading`（2 相目の失敗。`Unloading.cs:434-438`）、`AfterUnloading`（3 相目の失敗。`:481-485`、取消の掃除の `:702-706`）、`LoadCanceled`（取消の掃除の Unity の unload の失敗。`:683-687`）。
- 旧い終わりの 3 値は固定されない（`SceneLifetime.cs:308-318` は `_legacyFixed` を立てない）。新しい終わりは決まっていて旧い `Ended` は未完了、という個体が閉鎖まで在る（閉鎖で `Director.cs:413` が完了させる）。これは意図した互換である（05-scene §5.14「旧い入口との関係」）。

### 2.5 通知が運ぶ段と、実際の段が違う

- `PreLoading` と `PreUnloading` の通知は、実際の遷移より前に出る（§1.3）。`PreUnloading` の通知から遷移までの間に ViewOut の await が入る（`Unloading.cs:402-411`）。`IsLeaving` の comment（`Operations.cs:145-147`）は、このずれを理由に撤去の所有を判定に足している。
- `CancelCleanedUp` の通知は `SceneState.LoadCanceled` を運ぶ（`Unloading.cs:716-718`）が、その時点の実際の段は `AfterUnloading` である（`:692` が `SceneBase.cs:359` を通る）。
- どちらも今の観測の出力で、SS-5 の受け入れ条件（観測の出力が変わらない）の下では保つ対象になる。program §6 の「通知は実際の遷移の後に 1 回」とは両立しない〔推論〕（§6 の提案の 5e で扱う）。

### 2.6 1 つの印が 2 つの意味を持つ

- `SubtreeCloseStarted` は、閉じ始めた根に立ち（`TreeClosure.cs:332`）、閉じられた member にも立つ（`:374`）。根は drain を持ち（`:428`）、member は持たない。
- だから「`SubtreeCloseStarted` で `Drain` が無い」は、member である場合と、撤去の flow が終わって drain を外した根（`Unloading.cs:371`）である場合の両方を表す。後から自分の実行者が付いた member のために、drain を作り直す関数が別に在る（`EnsureDrain`。`TreeClosure.cs:471-492`）。

### 2.7 その他

- **判定表の入力が、適用の所で定数になっている。** `SceneDemandPolicy.Decide` は 7 つの入力から 8 つの action を返す（`SceneDemandPolicy.cs:16-41`・`:75-123`）。呼ぶのは 2 か所である。Ready の前の評価（`Instances.cs:668-675`）は `closed` と `rootReady` を常に false で渡し、返った action のうち `CancelNow`・`Reserve`・`Unreserve` だけを適用する（`:677-697`）。`Reclaim` が返っても何もしない（失敗の回収は `Loading.cs:1009` の `FailGenerationAsync` が別に始める）。Ready の手順（`Instances.cs:772-779`）は 4 つの入力を定数で渡し、`RemoveAfterReady` かどうかだけを読む。`EndClosed` を返させる呼び出しは無い。表は契約の全部の行を持つが、閉鎖と失敗の行は表を通らずに適用されている。
- **`SceneState` の並び。** `LoadCanceled = 7` は `Initializing = 6` と `Stable = 8` の間に在る（`SceneState.cs:30-36`）。範囲で読む述語は `!= LoadCanceled` の除外を持つ（`SceneLifecycleManager.cs:41-48`）。値の順は AGENTS.md の常時契約で変えられない。
- **同じ事実の 2 つの名前。** `IsEnded` と `IsFixed` は同じ式である（`SceneLifetime.cs:108`・`:111`）。
- **固定の上限。** `GroupRootOf` は定義の親を 32 段で打ち切る（`Instances.cs:597` の関数。SS-2 から移送済みの入力 1）。取り消した群の待ちは 4 巡で打ち切る（`Loading.cs:975`）。どちらも、越えた時に何が起きるかを言明する test は見ていない〔未確認〕。

## 3. 同じ意味を複数の印で表している所

| # | 意味 | 表している物 | 読む側の式が揃っていない例 |
|---|---|---|---|
| 1 | Ready の前に撤去を頼まれた | `SceneInstance.RemovalMarked` と `ScenePair.PendingUnload`（同じ field の 2 つの名前。`Director.cs:59-63`） | 新しい入口は `RemovalMarked`（`Instances.cs:1285`・`:1294`）、旧い入口は `PendingUnload`（`Unloading.cs:131`・`:143`）と書く。`osm.scenes` は `PendingUnload` を読む（`DebugSnapshot.cs:51`） |
| 2 | Ready の後に外す | `RemovalMarked`、`Reserved`、`ParentReclaim`、`RemoveAfterReady`、`SceneGroup.DeferredMemberRemovals`（と完了の `ReadyRemoval`） | Ready の手順が 2 回に分けて畳む: `Instances.cs:772-786`（`RemovalMarked \|\| ParentReclaim`、`Reserved`）と `:834`（`removal \|\| RemoveAfterReady \|\| RemovalMarked`）。消すのは `:896-897`・`:950`・`:964` の 3 か所 |
| 3 | 去りつつある | `IsClosing`、`IsLeaving(pair)`（`Operations.cs:148-151`。所有か `IsUnloadStarted` か `IsLoadCanceled`）、`ClosedByAncestor`、`SubtreeCloseStarted`、`Drain != null`、`SceneGroup.Canceled` | `Instances.cs:1265` は `IsLeaving(pair) \|\| IsUnloadStarted`（後ろの項は `IsLeaving` に含まれる）。`Unloading.cs:94-95` は 5 項、`Unloading.cs:240` は 3 項、`FailedLoadCleanup.cs:188` は 3 項で、項の組が全部違う。`IsLeaving` の呼び出しは 10 か所 |
| 4 | 誰かが終端まで運んでいる | `ScenePair.Claim` と `_inFlightUnloads`（対）、`PhaseHolds` と `_phaseHeld`（対）、`ClosedByAncestor`（祖先の flow が引き取る）、`ScenePair.CleanupCompletion`、`SceneGroup.Cleanup`、`SceneGroup.Reclaim` | 「別の実行者が持つか」の式が `FailedLoadCleanup.cs:185-189`、`Unloading.cs:240`、`FailedLoadCleanup.cs:177` で別々に書かれている |
| 5 | Ready に達した | `HasReachedReady`、`_ready` の完了、要求の `Ready`、`PublishingReady`（公開の最中） | `SceneState.Stable`・service の公開・`Added` の通知は `OnStabled` より前に立つ（`Loading.cs:1551-1558`）ので、Ready の代わりに読めない（program §4.2 が既に書いている） |
| 6 | 終わりと原因 | `_end`（`SceneEnd`）、`_legacyEnd`・`_legacyFixed`、`DecidedReason`、`Failure`、`ReleaseFailure`、`OwnFault`、`LegacyFailure`、`SceneGroup.Failure`、`GenerationStop`（`Loading.cs:524`）の原因 | 終わりの理由は `Fix` が `DecidedReason` と経路の既定から作る（`SceneLifetime.cs:343-345`）。旧い入口へ返す例外は `LegacyFailure` を 3 file の 6 か所が `??=` で埋める |
| 7 | 個体の段 | `SceneState`、`SubtreeDrain` の member の段（ロード中・Active・終わり）、節目の印（`IsRegistered`・`HasReachedReady`・`IsEnded`） | drain の段は `Director.cs:510` と `Instances.cs:1060` の 2 つの通知で `SceneState` に追随させている |
| 8 | 生きている世代の表 | `_currentScenes`、`_latest`、`_live`、`SceneGroup.Members`、`_quarantined` | `PublishEnd` が 3 つを同時に直す（`Instances.cs:1083-1102`）。`_currentScenes` は終端の尾が直す（§4.2） |

- 1 と、6 のうち旧い終わりの側は、旧い入口の語彙と新しい入口の語彙が並んでいる物である。
- 2・3・4 は、同じ問いに呼び出しの場所ごとの式で答えている物で、SS-5 の受け入れ条件（印の書き手が境界ごとに 1 つ）に直接かかる。
- 5 と 7 は契約が区別を求めている物で、重複ではあるが畳めない部分を含む（Stable と Ready は別の時点である。drain の段は、閉じ始めの時点の集合に対する数えで、`SceneState` からは求められない）〔推論〕。
- 畳む対象の候補は、5 と 7 を除いた 6 組と、§2.6 の逆向きの 1 つ（1 つの印に 2 つの意味）である。

## 4. 通常の撤去・取消の掃除・失敗の回収

### 4.1 3 つの経路

**通常の撤去（Active な個体を外す）。**

- 決める所は 2 つある。新しい入口の `RemoveInstance`（`Instances.cs:1229-1319`）と、旧い入口の `UnloadSceneCore`（`Unloading.cs:62`〜）。
- 運ぶ所は 1 つである。`RemoveScene`（`Unloading.cs:236-266`）が所有を取り（`TakeClaim`）、`RemoveSceneCore`（`:320-365`）が、部分木の閉じ始め（`:339`）→ drain と子孫の cohort の 3 相（`TreeClosure.cs:529` の `DrainAndRemoveAsync`、`:605` の `RunCohortPhases`）→ 自分の 3 相（`Unloading.cs:388` の `PhasePreUnload`、`:422` の `PhaseUnityUnload`、`:449` の `PhaseAfterUnloadAndDispose`）→ 終端（`Unloading.cs:466-511` の `DisposeUnloadedScene`）と進める。
- 起動する所は 4 つある: 新しい Remove（`Instances.cs:1338`。span 付き）、Ready の後の撤去（`Instances.cs:965`）、旧い Unload（`Unloading.cs:177`。span と表示付き）、失敗の回収（`FailedLoadCleanup.cs:155`）。

**取消の掃除（締切の前の群を、Active に着く前に外す）。**

- 決める所は `CancelGroup`（`Instances.cs:714-743`）と、祖先の閉じ始めの中（`TreeClosure.cs:395-401`）、失敗の回収の中（`FailedLoadCleanup.cs:55`）である。
- 運ぶ所は、群ごとに 1 回の `CleanupCanceledGroupAsync`（`FailedLoadCleanup.cs:195-228`）→ 進行中のロードの決着を待つ（`:206`）→ 根の `CleanupCanceledScene`（`Unloading.cs:534`。組ごとに 1 回）→ `CleanupCanceledSceneCore`（`:559-724`）である。子を 3 種に分けて先に片付け（Active な子は所有を取って通常の 3 相へ。`:611`・`:639`。別の取り消した群の子はその群の掃除へ。`:659`。それ以外は再帰。`:664`）、自分は `LoadCanceled` へ遷移（`:675`）→ Unity の unload（`:681`）→ `AfterUnload`（`:692`）→ 終端（`:698-723`）と進める。
- 未登録の世代は、組を作らずに終わる（`Instances.cs:1211-1221` の `EndUnregistered`、閉じ始めの区間の `TreeClosure.cs:381-389`）。

**失敗の回収（Ready の前に手順が投げた群を外す）。**

- 始める所は `FailGenerationAsync`（`Loading.cs:1009`〜）で、`ReclaimFailedGroupAsync`（`FailedLoadCleanup.cs:29-105`）を 5 か所から呼ぶ（`Loading.cs:1030`・`:1056`・`:1064`・`:1356`・`:1587`）。
- 中身は、原因の決定（`FailedLoadCleanup.cs:112-136` の `DecideReclaimReasons`）→ 閉じ始めの区間（`:55-66`）→ 進行中のロードの決着を待つ（`:69`）→ 別の実行者が持つ member の終わりを待つ（`:75-83`）→ 根の回収（`:139-161` の `ReclaimRootAsync`）である。
- **根の回収は自前の終端を持たない。** 別の実行者が持っていれば終わりを待ち、根が Active なら通常の撤去（`FailedLoadCleanup.cs:155`）、そうでなければ取消の掃除（`:159`）を呼ぶ。

### 4.2 共通の部分

| 共通の物 | 所在 | 使う経路 |
|---|---|---|
| 閉じ始めの区間（(A) 印と部分木の確定、(B) 観測と外部の code） | `PlanSubtreeClose`・`RunSubtreeClosePlan`（`TreeClosure.cs:320-453`） | 3 つとも。呼ぶ所は `CloseSubtreeOf`（`TreeClosure.cs:310-312`）、`CancelGroup`（`Instances.cs:732-740`）、失敗の回収（`FailedLoadCleanup.cs:57-65`） |
| 片付けの code の例外を記録して続ける | `RunCleanup`・`RunCleanupSync`・`CleanupHandler`（`TreeClosure.cs:691-718`） | 3 つとも（`Unloading.cs:407`・`:411`・`:456`・`:488`・`:692`・`:708`） |
| 実体の解放の失敗を隔離して終える | `Quarantine`（`TreeClosure.cs:752-780`） | 3 つとも（`Unloading.cs:436`・`:483`・`:685`・`:704`） |
| 終わりの公開 | `PublishEnd`（`Instances.cs:1052`） | 全部 |
| 取消の callback | `FireGroupCancel`（`TreeClosure.cs:721`） | 取消と失敗の回収 |
| Active な子孫を 1 回の 3 相で外す | `DrainAndRemoveAsync`（`TreeClosure.cs:529`） | 通常の撤去（`Unloading.cs:343`）と取消の掃除（`:639`） |
| **終端の尾** | `Unloading.cs:476-510` と `:698-723` の 2 か所 | 通常の撤去と取消の掃除（失敗の回収はどちらかを通る） |

終端の尾は、`ReleaseScene`（失敗なら隔離して抜ける）→ `Dispose`（片付けとして記録）→ `CloseCurrentPhase` → `_currentScenes` から除く → `PendingUnload` と `ParentReclaim` を消す → `Fix` → 通知 → `PublishEnd`、の並びである。2 か所で違うのは 3 点だけである: `Fix` に渡す旧い終わりの値（`Removed` と `CancelCleanedUp`）、通知の種類と運ぶ段（§2.5）、所有の解除と完了（通常の撤去だけ。`Unloading.cs:494-498`・`:509`）。

同じ印の消去は、尾の 2 か所のほかに、隔離（`TreeClosure.cs:764-765`）と失敗の回収の finally（`FailedLoadCleanup.cs:99-100`）にも在る。§1.4 で消す所が 4 file に散っているのは、この 4 つの出口のためである。

### 4.3 本質の差

1. **走らせてよい hook が違う。** 通常の撤去は Active な Scene を外すので、ViewOut・`OnPreUnLoaded`・`OnAfterUnLoaded` を走らせる。取消の掃除は Active に着いていない Scene を外すので、`OnAfterUnLoaded` だけを走らせ（PreLoad で確保した物を返す。`Unloading.cs:691-692`）、`SceneState` は `LoadCanceled` を通る。これは `SceneState` の遷移の表（`SceneLifecycleManager.cs:114`〜）と Game の hook の契約で決まっていて、畳めない。
2. **「ちょうど 1 回」の単位が違う。** 通常の撤去は個体ごと（`UnloadClaim`。先発と完了を持ち、後から来た撤去が合流する）。取消の掃除は群ごと（`SceneGroup.Cleanup`）と組ごと（`ScenePair.CleanupCompletion`）。失敗の回収は群ごと（`SceneGroup.Reclaim`）。取消は群の決定で、撤去は個体の決定だから、単位が違う事自体は契約から来る〔推論〕。ただし「誰かが運んでいるか」を問う側の式が揃っていない事（§3 の 4）は本質ではない〔推論〕。
3. **原因と報告が違う。** 終わりの理由（`Removed`・`ParentRemoved` と `Withdrawn` と `Failed`）、通知の種類（`Removed` と `CancelCleanedUp`）、旧い終わりの値、旧い入口へ返す例外（`LegacyFailure`）。失敗の回収は、member ごとに理由を分ける規則を持つ（`FailedLoadCleanup.cs:112-136`。根は `Failed`、自分の段で投げて未決着の要求を持つ member は自分の例外で `Failed`、それ以外は `ParentRemoved`）。
4. **失敗の回収に固有なのは調停である。** 終端の code は持たない（§4.1）。持つのは、回収より前に祖先の撤去が印を付けていた member の見分け（`FailedLoadCleanup.cs:45-52`）、別の実行者が持つ member を待つかどうか（`:74-83`・`:185-189`）、回収の中で起きた二次の例外を log に留めて投げない事（`:90-93`）である。
5. **取消の掃除だけが、触る前に進行中のロードの決着を待つ**（`FailedLoadCleanup.cs:206`・`:268`）。Active な個体には進行中のロードが無い。
6. **兄弟の順の保証は Active な個体にしか無い。** cohort の 3 相（全部の ViewOut・PreUnload が、どの Unity の unload よりも先）は `RunCohortPhases` の中だけで、取消の掃除の再帰には無い。

### 4.4 本質でない差

1. **終端の尾が 2 か所に在る**（§4.2）。
2. **撤去を決める梯子が 2 本ある。** `RemoveInstance` と `UnloadSceneCore` は同じ枝を持つ（既に去りつつあれば合流か即時の戻り、締切の前の群の根なら取消、締切の後か根でない `NecessaryAlways` の子なら印を立てて Ready の後、Ready の公開の最中なら遅らせる、それ以外は実行）。印の名前が違う（`RemoveAfterReady` と `PendingUnload`）。
3. **2 本の梯子は、1 つの窓で結果が違う。** 群の根が Active に着いてから Ready に達するまで（`OnStabled` の戻りの前）の撤去を、新しい入口は Ready の後へ遅らせる（`Instances.cs:1281-1297` は `!HasReachedReady` で分ける）。旧い入口は直ちに撤去を始める（`Unloading.cs:106-107` は `IsInLoadingPhase` か、根を待つ子かで分けるので、Active な根は `:177` の実行へ進む）。その個体は Ready に達しない（`Instances.cs:756` が所有を見て戻る）。旧い入口の戻り方の互換として残した差か、梯子が 2 本ある事の帰結かは、code からは決まらない〔未確認〕。梯子を 1 本にするスライスは、この窓を言明する test を先に確かめる必要がある。
4. **Ready の後の撤去の起動が 2 通りある**（`StartRemovalAfterReady`。`Instances.cs:892-906`）。需要 0・保留で決めた撤去は `StartReadyRemoval`（span なし、完了を `ReadyRemoval` で配る）、遅らせた新しい Remove は `RemoveForRemovalAsync`（span 付き）。違いは観測と完了の配り方だけである。
5. **印の消去が出口ごとに書かれている**（§4.2 の最後）。

## 5. 分割で消える複雑性と、分割しても残る複雑性

ここは全部〔推論〕である。根拠にした事実は §1〜§4 の該当の行に在る。

### 5.1 分割（境界を型にする事）で消える物

| 複雑性 | 今の姿 | 消える理由 |
|---|---|---|
| 印の書き手の散らばり | 22 個の member と `ScenePair` の印を、どの partial からも代入できる（§1.6・§1.4） | 印を持ち主の型の private にすれば、書けるのは持ち主の操作だけになる。compiler が守る |
| 終端の尾の重複 | 同じ並びが 2 か所、印の消去が 4 か所（§4.2） | 終端の確定が 1 関数になれば、差は引数 3 つになる |
| 「去りつつある」「誰かが運んでいる」の式の不揃い | 呼び出しの場所ごとに項が違う（§3 の 3・4） | 問いが持ち主の query 1 つになる |
| 実体の出し入れの差し替えが継承である事 | `PerformUnitySceneLoad`（`Loading.cs:1627`）と `PerformUnitySceneUnload`（`Unloading.cs:739`）が `protected virtual` で、test の派生 class 3 つが override する | C の差し替えになれば、test は Director 全体を継がずに済む |
| UI への具象の依存 | `_uiCommon` の呼び出しは 2 か所（`Loading.cs:1538`、`Unloading.cs:407`） | port 1 つになる |
| `SceneState` を進める所と通知を出す所の分かれ | §1.3 | B が進めて B が出す形になる |
| 1 つの関数が 4 つの境界を跨ぐ事 | `LoadUnitySceneCore`（`Loading.cs:1441-1562`）は、群の締切（A）、段の進行（B）、Unity の I/O（C）、UI、通知（E）を 1 本に持つ | 段の列（B）と、段の間で呼ばれる調停（A）に分かれる |

### 5.2 どう分けても残る物

| 複雑性 | なぜ残るか |
|---|---|
| await と外部の code のたびの再確認 | 通知の購読者、UniTask の継続、Game の hook、取消の callback は、同期に Director へ再入できる。だから「外部の code を呼ぶ前に決定を固定する」区間（(A)/(B)）と、await の後の `IsCurrent`・`IsEnded`・`ThrowIfClosed` の再確認は、どの class に置いても要る。分割で変わるのは、区間の境目が型の境目と揃うかどうかだけである |
| 木を閉じる契約 | 部分木の確定、drain、深い順の cohort、隔離の伝播（05-scene §5.14「木を閉じる」）。program §6 が A の中で分けないとした物（合流・所有・保留・回収の予約・閉鎖の確認）と同じ不変条件で結ばれている |
| 群の規則 | 締切、需要、取消と Ready の後の回収の分かれ（`SceneDemandPolicy` の表） |
| 世代の交代 | 同じ名前の旧い世代の通過を待つ事（`Loading.cs:608-634`）、`_latest` と `_currentScenes` が別の時点で替わる事、生き残った祖先の引き継ぎ（`Loading.cs:769`） |
| 原因の優先 | 最初に決めた原因が勝つ規則（`DecideReason`）と、それを 3 経路が別の時点で呼ぶ事。呼ぶ所は減らせるが、「どの経路が先に決めたか」で結果が決まる事は契約である |
| 閉鎖との競合 | 閉鎖は全部の flow と競合する。await ごとの `ThrowIfClosed` は残る |
| §4.3 の本質の差 | hook の集合、単位、原因と報告、調停 |

### 5.3 分割ではなく、別の決定で消える物

| 複雑性 | 何が決まれば消えるか |
|---|---|
| 旧い入口の写像 | `Loading.cs:45-519`（旧い Add と後処理）、`Unloading.cs:62`〜（旧い Unload の梯子）、`Operations.cs`（追跡付きの入口）、§1.6 の旧い入口のための印 5 個と別名。file を分けても、個体の印として残る限り A と B の両方に付いて回る。消えるのは、旧い入口を個体の印から外して、新しい入口の上の写しにした時である。program §10 の 4（旧い member の最後の扱いは SS-3 の後に決める）が消すか残すかを決めるが、写しにする事はどちらの結論でも要る |
| 遷移計画の起動と後処理の担い手 | `TransitionPlanned`・`LegacyDriver`・`LegacyCompletion`。SS-4 が Add の手順から遷移の起動を外すと、要る物が変わる |
| 通知と段のずれ（§2.5） | 観測の出力を保つ（SS-5 の受け入れ条件）か、遷移の後に 1 回に揃える（program §6）かの決定 |
| 起きない状態のための分岐（§2.1） | `ParentReclaim` を診断だけの印にすると決めれば、Ready の手順の 2 行と消去の 1 行は要らない |
| 判定表の定数の入力（§2.7） | 閉鎖と失敗の行を表から外すか、表を通して適用するかの決定 |

## 6. 提案: SS-5 のスライスの分け方

**この節は調査者の提案で、owner の裁定を待つ。** §1〜§5 の事実とは独立に、採る・採らないを決められる。

### 6.1 立場

program は SS-5 を 1 スライスとし、A1 で「B・C と A・E」の 2 つに分けるかを決める、としている。**2 つでは足りない。7 つに分けるべきである。** 理由は 3 つある。

1. **行き先で分けると、1 つのスライスが「表現を変える」と「場所を動かす」を同時に行う。** 今の印は重複していて（§3）、書き手が 6 file に散っている（§1.9）。この状態のまま B・C を切り出すと、B は A の印を読み書きする口を要り、その口は今の重複をそのまま運ぶ。先に表現を畳み、動かすのは後にする。
2. **合否を機械で言える単位にする。** SS-5 の受け入れ条件は「振る舞いが変わらない」と「印の書き手が境界ごとに 1 つ」である。前者は既存の test と patch の再利用で見る。後者は、スライスごとに「この印の setter が private になった」「この関数が 1 つになった」と言えれば compiler と付録 A の検索で確かめられる。6,298 行を 2 回で動かす diff では、どちらも人の読解に頼る。
3. **SS-1 と SS-2 が SS-5 へ送った入力は、1 か所に集まっていない。** 終端処理（SS-1 の teardown policy、SS-2 の 6）、`TreeClosure.cs` の分割（SS-2 の 2）、Ready の手順の順（SS-2 の 3）、`SceneState` の意味を変える案（SS-2 の 7）は、別々の関数を触る。1 つの A1 で全部に答えると、凍結の単位が大きくなりすぎる。

### 6.2 スライス列

| # | 何の書き手を 1 つにするか | 触る所 | 受ける入力 | 依存 |
|---|---|---|---|---|
| **SS-5a** | **終端の確定。** 終端の尾を 1 関数にし、印の消去を 1 か所にする。3 経路の本質の差（§4.3 の 1〜3）を、撤去の policy の値として名前を付ける | `Unloading.cs:466-511`・`:559-724`、`TreeClosure.cs` の `Quarantine`、`FailedLoadCleanup.cs` の finally | SS-1 の teardown policy、SS-2 の 6 | SS-2 だけ |
| **SS-5b** | **実体の出し入れ（C）と UI の port。** `PerformUnityScene*` の override を C の差し替えにし、`BackendSceneLoaded`・`ContentRecord` を C へ寄せる。`_uiCommon` を port にする | `Loading.cs:1627`〜、`Unloading.cs:739`〜、test の派生 class 3 つ | program §8（content の記録の読み口、`UICommon`） | SS-3（Streaming の backend 2 本の統合が、C の供給元の形を変える〔推論〕）。S4-4b-11 と同じ場所なので、先に入った方に合わせる |
| **SS-5c** | **「Ready の後に外す」の表現。** 5 つの印（§3 の 2）を個体の 1 つの値にし、立てる・消費するを 1 か所にする。`ParentReclaim` は診断の印として残し、Ready の手順から読むのをやめる（§2.1） | `Instances.cs` の Ready の手順と `RemoveInstance`、`Unloading.cs` の `UnloadSceneCore`、`TreeClosure.cs:407` | SS-2 の 3（Ready の手順で撤去を決めた個体の順） | 5a、SS-4（旧い Unload と後処理を触るため） |
| **SS-5d** | **「去りつつある」と「誰が運ぶか」の問い。** §3 の 3・4 を持ち主の query にする。`TreeClosure.cs` を、結ぶ判定・閉じ始めと drain・部分木の結果に割る | `TreeClosure.cs`、`Unloading.cs` の所有、`FailedLoadCleanup.cs` の調停 | SS-2 の 2（`TreeClosure.cs` の分割）、SS-2 の 4（受理の判定の置き場所） | 5a、5c |
| **SS-5e** | **個体の手順（B）と、段の進行・通知。** 進める段と巻き戻す段を 1 つの型に置き、`SceneState` を進める決定と通知を B の 1 か所にする | `Loading.cs` の PreLoad から Ready まで、`Unloading.cs` の 3 相と取消の掃除の本体、`SceneBase.cs:321-361` | SS-2 の 7（締切の後でも Unity のロードの直後に取消の掃除へ入る案） | 5a、5b、5d |
| **SS-5f** | **旧い入口の写像。** 旧い入口のための印（§1.6 の 5 個、別名、旧い終わり）を個体から外し、新しい入口の上の写しにまとめる。撤去を決める梯子を 1 本にする | `Loading.cs:45-519`、`Unloading.cs:62`〜、`Operations.cs` | program §10 の 4（旧い member の最後の扱い） | SS-3、SS-4、5c |
| **SS-5g** | **調停（A）の仕上げと観測（E）。** 残った Director を A として閉じ、テレメトリの包みを E へ寄せる。判定表の定数の入力（§2.7）を整える | `Instances.cs`、`Director.cs` | SS-2 の 1（`GroupRootOf` の上限）、SS-2 の 5（隔離の範囲） | 全部 |

- **program の「B・C と A・E」との対応。** C は 5b、B は 5e、A は 5a・5c・5d・5g、E は 5g である。5f は program の SS-5 の項に無い。§5.3 のとおり、旧い入口の写像は分割では消えないので、スライスとして立てる。
- **5a を先頭にする理由。** SS-1 と SS-2 の両方が入力を送った場所で、後の全部のスライスが通る出口である。出口が 1 つになっていれば、5c・5d・5e は印の消去を 4 か所で合わせ直さずに済む。
- **5e は 14 値と並びを変えない。** AGENTS.md の常時契約のとおりである。§2.5 のずれ（通知が遷移より前、`CancelCleanedUp` が運ぶ段）は、5e では保つ。program §6 の「通知は実際の遷移の後に 1 回」に揃えると観測の出力が変わるので、揃えるなら、通知の購読者と `osm.scenes` の読み手を先に読んだ別のスライスにする。
- **5f は、旧い member を消すか残すかの決定を待たない。** 写しにまとめる事は、どちらの結論でも要る（§5.3）。消すと決まれば写しを消し、残すと決まれば写しが糖衣になる。

### 6.3 順序と、program の依存との関係

1. **順は 5a → 5b → 5c → 5d → 5e → 5f → 5g とする。** 5a と 5b は触る関数が重ならないので、入れ替えてもよい。
2. **SS-5 を SS-2・SS-4 の後に置く依存（program §9）は変えない。** 5a が触る関数は、SS-3（Game の側と Streaming の backend）と SS-4（`Transitions.cs`、Add の手順からの遷移の起動、表示の引数）の「変える所」に入っていない〔推論〕。だから依存の上では 5a だけは前倒しできる。それでも前倒しを勧めない。急ぐ理由が見つからなかったからである。SS-3 と SS-4 は公開の契約の上に Game と遷移を載せ替えるスライスで、終端の尾が 1 つかどうかに依らない。全回帰の gate を挟むスライスを、その間に割り込ませる利益が無い。SS-4 が長引いた時に先に切れるのは 5a である、という事だけを残す。
3. **例外は 1 つ。** SS-4 の A1 が旧い Unload の表示（Hide が finally に無い件）を直す時に `UnloadSceneCore` を触る。その diff が撤去を決める梯子に及ぶなら、5c・5f の入力として HANDOFF に残す。

### 6.4 各スライスの合否の言い方

- **振る舞い:** 既存の test（§1.1）が緑である事と、PR #285・#293・#302 の patch の再利用の点検。観測の出力（span の名前、stage、`osm.scenes` の項目、通知の順）を変えない。
- **書き手:** そのスライスが 1 つにすると言った印・関数について、付録 A の検索を A0 と Phase C で取り、行が減った事を示す。setter を private にできた印は compiler が守る。
- **残した物:** §5.2 の再確認（await の後の `IsCurrent`・`IsEnded`・`ThrowIfClosed`）を減らした事を成果に数えない。減らすなら、その再確認が守っていた順序を言明する test を名指しする。

### 6.5 この提案が前提にしている事

- スライスごとの行数と期間は見積もっていない。A1 で取り直す。
- 5c・5d・5f は、§4.4 の 3（2 本の梯子で結果が違う窓）を言明する test が在るかどうかで難しさが変わる。test の中身は読んでいない（§7）。
- 7 つは上限ではない。5e（B の切り出し）は、進める側と巻き戻す側を同じ型に置く（program §6）ので 1 つにしたが、A1 で広いと分かれば「段の列を型にする」と「巻き戻しを同じ型へ移す」に割れる。

## 7. 確かめていない事

- Unity と test は実行していない。§2 の「表現できる状態」は、どれも実際に起こした物ではない。
- test の中身は読んでいない。§1.1 の数は file と属性の数で、どの印・どの窓を言明しているかは見ていない。§4.4 の 3 の窓と、§2.7 の上限を言明する test の有無は未確認である。
- `Transitions.cs`（280 行）は、旧い入口だけを通る事を確かめた範囲でしか読んでいない。SS-4 が変える所なので、状態の一覧では履歴（`_sceneHistory`）を 1 行に留めた。
- `_requests`・`_inFlightSceneBaseLoads`・`_inFlightUnitySceneLoads`・`_unsettledResults`・`_runningBuilds` の足す所・除く所は、file までを書き、行は挙げていない。
- SampleGame の側（`SessionSeasonController` 等）が Director の内部の印に依る所は調べていない。SS-3 が変える所である。
- §2.1 の逆向きの残り（`ParentReclaim` を読む 2 行が真にならない）は、書き手を検索して導いた推論である。その行を通る test が在るかは見ていない。
- SS-1・SS-2 の HANDOFF（harvest の後に削除済み）の本文は読み直していない。program §9 に移送された入力と、05-scene §5.14 の契約だけを使った。

## 付録 A. 書き手の一覧の取り方

§1 の表は、`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/` で次の検索を走らせ、結果の行を 1 つずつ読んで作った（comment の行と、定義の行は除いた）。各スライスの A0 と Phase C で同じ検索を取り直せば、書き手の数の変化を比べられる。

```sh
# 自由に書ける印への代入（member ごと）
for m in Drains Drain SubtreeCloseStarted PhaseHolds RemovalMarked Reserved Group IsRegistered \
         LegacyFailure Build TransitionPlanned ReadyRemoval Removals PublishingReady RemoveAfterReady \
         LegacyCreator LegacyDriver LegacyCompletion FailureLogged HasNewRequest OwnFault \
         PendingUnload ParentReclaim Claim BackendSceneLoaded ContentRecord CleanupCompletion \
         DeadlinePassed Cleanup Reclaim Failure DeferredMemberRemovals; do
  echo "$m: $(grep -nE "\.$m( \?\?=| =|\+\+|--)[^=]" *.cs | grep -v ':\s*///' | cut -d: -f1,2 | tr '\n' ' ')"
done

# 名前の付いた操作の呼び出し
grep -nF -e 'MarkClosing()' -e 'MarkClosingQuietly()' -e 'MarkClosedByAncestor()' -e 'DecideReason(' \
         -e '.Fix(' -e 'FixReleaseFailed(' -e 'FixReady()' -e 'PublishEnd(' -e 'MarkCanceled()' \
         -e 'TakeClaim(' -e 'DetachClaim(' -e 'Quarantine(' -e 'TransitionSceneState(' -e 'IsLeaving(' *.cs
```

- `PhaseHolds` は前置の `--`（`TreeClosure.cs:672`）、`Drains` は `??=` の後の `.Add`（`TreeClosure.cs:466`）で書かれるので、上の式だけでは拾えない。この 2 つは目で足した。
- `.Fix(` は `SceneRequest.Fix` も拾う。個体の `Fix` は引数が `SceneLifetimeEnd` の物である。
