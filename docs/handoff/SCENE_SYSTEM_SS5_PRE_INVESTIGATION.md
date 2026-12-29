# Scene System SS-5 の事前調査（develop `be0d2c8b` の状態・印・終端処理を読んだ記録）

## 0. メタデータ

- type: research
- 位置づけ: SS-5（[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9「Director を境界に沿って分ける」）の A0・A1 に先立つ、読解だけの調査の記録である。**実装指示でも、採用された計画でもない。** §1〜§5 は確かめた事実と、印を付けた推論である。§6 は調査者の提案で、**owner 未採否**。本書を根拠に実装を始めない
- status: 2026-12-17 の初稿を、同日に 2 回改訂した。owner の依頼（SS-2 の完了の後、SS-5 の事前調査だけを独立に行う。実装はしない。下の 5 つの問いに答える）で書いた。1 回目の改訂は、初稿（commit `acdced58`）への独立レビューの指摘を、code と program の行で確かめて反映した物である（要約、§3、§4.2 と §4.4 の一部、§4.5・§4.6（新設）、§5.1 と §5.3 の一部、§6、§7）。2 回目の改訂は、1 回目の版（commit `34b0bf79`）への再レビューと計画レビューの指摘を、同じく code の行で確かめて反映した物である（要約の 3 と 6、§3.3、§4.4 の 4、§4.6、§6.1〜§6.7、§7）。§1 と §2 の事実は変えていない
- owner: root（依頼者）
- created: 2026-12-17
- expires: 2027-02-28、または下の harvest 先への取り込み。期限時は owner が更新・廃止を判断する
- harvest to: §1〜§5 は SS-5（分けるなら各スライス）の HANDOFF の A0 の入力。§6 は、owner が採る部分だけを `SCENE_SYSTEM_PROGRAM.md` §9 の SS-5 の項へ移す。取り込んだ後、または採らないと決めた後に本書を `git rm` する。公開面へは移さない
- 参照 base: `be0d2c8bcb1098e45b34a26acb1e327c95539925`（2026-12-17 の `origin/develop`。SS-2 の PR #302 の merge の後）。行番号と行数は全てこの commit の値である
- 実測: code と文書の静的な読解だけ。Unity と test は実行していない。test は名前と、§6.7 に「読んだ」と書いた物の本文を読んだ

文書にモデル・製品の担当割当を書かない。

**答える問い（owner の依頼のとおり）。** (1) 現在の状態・フラグの全種類と書き手。(2) 構造上発生し得ないはずなのに、表現可能になっている状態。(3) 同一の意味を複数のフラグで表現している箇所。(4) 通常撤去・取消・失敗回収の共通部分と本質的な差。(5) 分割によって消える複雑性と、分割しても残る複雑性。§1〜§5 が順に答える。

**読み方。** file 名は `unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/` の下の名前で、`SceneDirector.` の接頭辞を略す（`Instances.cs:752` は `SceneDirector.Instances.cs` の 752 行、`Director.cs` は `SceneDirector.cs`）。それ以外の file（`SceneLifetime.cs`・`SceneBase.cs` 等）は名前をそのまま書く。印は、〔推論〕＝読んだ事実からの推論、〔未確認〕＝読んでいないか、code からは決まらない事。印の無い行番号付きの記述は、その行を base で読んで確かめた事実である。

## 要約

1. **状態の置き場は 8 か所で、個体の印の書き手は 6 file に散っている。** `SceneInstance` には、どの partial からも代入できる member が 22 個ある。合流を閉じる `MarkClosing` は 5 file の 12 か所、終わりの原因を決める `DecideReason` は 5 file の 20 か所、終わりを固定する `Fix` は 4 file の 6 か所から呼ばれる（§1）。SS-1・SS-2 が契約を足した分だけ印は増えた。増えた事は契約の実装で、欠陥ではない。ただし program §13 の完了条件 5（個体の印と終端処理の書き手が 1 か所）までの距離は、program §2.7 が書いた時点（組の 4 つの印を 3 file が書く）より長い。
2. **起きないはずの状態を止めているのは、型ではなく guard の位置である。** 代表は 6 つ（§2）。そのうち 1 つは逆向きで、起きない状態のための分岐が code に残っている（`ParentReclaim` を Ready の手順で読む 2 行。今の書き手の下では真にならない〔推論〕）。
3. **重複に見える物は 8 組あるが、畳めるのは一部である（§3）。** 種類は 4 つある: 同じ事実の別名（2 つ）、導出できる値、意図した索引と完了の source、独立した事実。「Ready の後に外す」に関わる 5 つの印は、取り消せる予約・取り消せない決定・開始の時期・群の索引・診断という別々の事実で、1 つの値にはならない。開始の時期の印は、他の印との組で、撤去の開始の方法（誰が完了を待つか）も選んでいる（§3.3）。「去りつつある」も、受理の停止・実行の所有・進行という 3 つの問いに分かれる。1 か所に出来るのは印ではなく、呼び手ごとに違う読み方の式である。
4. **撤去の経路は 3 つだが、終端まで運ぶ code は 2 つである（§4）。** 失敗の回収は自前の終端を持たず、根の `SceneState` を見て通常の撤去か取消の掃除を選ぶ。個体が終わる出口は 5 つ（登録済みの通常と取消、隔離、未登録、閉鎖）で、同じ並びを持つのは登録済みの 2 つの後半だけである（§4.5）。本質の差の中心は 3 つ（走らせてよい hook、「ちょうど 1 回」の単位、原因と報告）で、失敗の回収に固有なのは他の実行者との調停だけである。新旧の入口の梯子は、1 つの窓で個体への副作用が違う（§4.4 の 3）。
5. **file を分けて消えるのは、書き手の散らばりと、読み方の式の不揃いである。消えないのは、await と外部の code の呼び出しのたびに世界が変わる事から来る再確認と、木・群・世代の契約そのものである（§5）。** 旧い入口の写像の複雑性は、分割では消えず、旧い member の存廃の裁定で消える。
6. **提案（§6）: 分ける数を前もって決めない。** 今はこの記録までとする。SS-3・SS-4 と旧い member の裁定の後に棚卸しを取り直し、最初は登録済みの個体の終端の確定（5a）だけを計画する。残りの 6 つは候補で、5a の後に 1 つずつ判断し直す。旧い member が廃止の裁定なら、旧い入口だけの部分の削除を 5c の前に置く。5c は、印の集約だけでなく、撤去の開始の方法と、部分木を確定する時点を合否に含める。振る舞いか契約を変える 7 つの課題は、候補に含めず、裁定の対象として分けた（§6.5）。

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
- どちらも今の観測の出力で、SS-5 の受け入れ条件（観測の出力が変わらない）の下では保つ対象になる。program §6 の「通知は実際の遷移の後に 1 回」とは両立しない〔推論〕（§6.5 の 1）。

### 2.6 1 つの印が 2 つの意味を持つ

- `SubtreeCloseStarted` は、閉じ始めた根に立ち（`TreeClosure.cs:332`）、閉じられた member にも立つ（`:374`）。根は drain を持ち（`:428`）、member は持たない。
- だから「`SubtreeCloseStarted` で `Drain` が無い」は、member である場合と、撤去の flow が終わって drain を外した根（`Unloading.cs:371`）である場合の両方を表す。後から自分の実行者が付いた member のために、drain を作り直す関数が別に在る（`EnsureDrain`。`TreeClosure.cs:471-492`）。

### 2.7 その他

- **判定表の入力が、適用の所で定数になっている。** `SceneDemandPolicy.Decide` は 7 つの入力から 8 つの action を返す（`SceneDemandPolicy.cs:16-41`・`:75-123`）。呼ぶのは 2 か所である。Ready の前の評価（`Instances.cs:668-675`）は `closed` と `rootReady` を常に false で渡し、返った action のうち `CancelNow`・`Reserve`・`Unreserve` だけを適用する（`:677-697`）。`Reclaim` が返っても何もしない（失敗の回収は `Loading.cs:1009` の `FailGenerationAsync` が別に始める）。Ready の手順（`Instances.cs:772-779`）は 4 つの入力を定数で渡し、`RemoveAfterReady` かどうかだけを読む。`EndClosed` を返させる呼び出しは無い。表は契約の全部の行を持つが、閉鎖と失敗の行は表を通らずに適用されている。
- **`SceneState` の並び。** `LoadCanceled = 7` は `Initializing = 6` と `Stable = 8` の間に在る（`SceneState.cs:30-36`）。範囲で読む述語は `!= LoadCanceled` の除外を持つ（`SceneLifecycleManager.cs:41-48`）。値の順は AGENTS.md の常時契約で変えられない。
- **同じ事実の 2 つの名前。** `IsEnded` と `IsFixed` は同じ式である（`SceneLifetime.cs:108`・`:111`）。
- **固定の上限。** `GroupRootOf` は定義の親を 32 段で打ち切る（`Instances.cs:597` の関数。SS-2 から移送済みの入力 1）。取り消した群の待ちは 4 巡で打ち切る（`Loading.cs:975`）。どちらも、越えた時に何が起きるかを言明する test は見ていない〔未確認〕。

## 3. 同じ意味を複数の印で表している所

重複に見える物は 8 組ある（§3.1）。ただし種類が 4 つあり、名前や式を 1 つにできるのはそのうち 2 つだけである（§3.2）。残りは、別々の事実か、意図して二重に持っている索引である（§3.3・§3.4）。

### 3.1 重複に見える 8 組

| # | 意味 | 表している物 | 読む側の式が揃っていない例 |
|---|---|---|---|
| 1 | Ready の前に撤去を頼まれた | `SceneInstance.RemovalMarked` と `ScenePair.PendingUnload`（同じ field の 2 つの名前。`Director.cs:59-63`） | 新しい入口は `RemovalMarked`（`Instances.cs:1285`・`:1294`）、旧い入口は `PendingUnload`（`Unloading.cs:131`・`:143`）と書く。`osm.scenes` は `PendingUnload` を読む（`DebugSnapshot.cs:51`） |
| 2 | Ready の後に外す | `RemovalMarked`、`Reserved`、`ParentReclaim`、`RemoveAfterReady`、`SceneGroup.DeferredMemberRemovals`（と完了の `ReadyRemoval`） | Ready の手順が分けて読む: `Instances.cs:772-786`（`RemovalMarked \|\| ParentReclaim`、`Reserved`）、`:834`（`removal \|\| RemoveAfterReady \|\| RemovalMarked`）、起動の方法を選ぶ `:842` と `:858`（§3.3 の「開始の方法」）。消すのは `:896-897`・`:950`・`:964` の 3 か所 |
| 3 | 去りつつある | `IsClosing`、`IsLeaving(pair)`（`Operations.cs:148-151`。所有か `IsUnloadStarted` か `IsLoadCanceled`）、`ClosedByAncestor`、`SubtreeCloseStarted`、`Drain != null`、`SceneGroup.Canceled` | `Instances.cs:1265` は `IsLeaving(pair) \|\| IsUnloadStarted`（後ろの項は `IsLeaving` に含まれる）。`Unloading.cs:94-95` は 5 項、`Unloading.cs:240` は 3 項、`FailedLoadCleanup.cs:188` は 3 項で、項の組が全部違う。`IsLeaving` の呼び出しは 10 か所 |
| 4 | 誰かが終端まで運んでいる | `ScenePair.Claim` と `_inFlightUnloads`（対）、`PhaseHolds` と `_phaseHeld`（対）、`ClosedByAncestor`（祖先の flow が引き取る）、`ScenePair.CleanupCompletion`、`SceneGroup.Cleanup`、`SceneGroup.Reclaim` | 「別の実行者が持つか」の式が `FailedLoadCleanup.cs:185-189`、`Unloading.cs:240`、`FailedLoadCleanup.cs:177` で別々に書かれている |
| 5 | Ready に達した | `HasReachedReady`、`_ready` の完了、要求の `Ready`、`PublishingReady`（公開の最中） | `SceneState.Stable`・service の公開・`Added` の通知は `OnStabled` より前に立つ（`Loading.cs:1551-1558`）ので、Ready の代わりに読めない（program §4.2 が既に書いている） |
| 6 | 終わりと原因 | `_end`（`SceneEnd`）、`_legacyEnd`・`_legacyFixed`、`DecidedReason`、`Failure`、`ReleaseFailure`、`OwnFault`、`LegacyFailure`、`SceneGroup.Failure`、`GenerationStop`（`Loading.cs:524`）の原因 | 終わりの理由は `Fix` が `DecidedReason` と経路の既定から作る（`SceneLifetime.cs:343-345`）。旧い入口へ返す例外は `LegacyFailure` を 3 file の 6 か所が `??=` で埋める |
| 7 | 個体の段 | `SceneState`、`SubtreeDrain` の member の段（ロード中・Active・終わり）、節目の印（`IsRegistered`・`HasReachedReady`・`IsEnded`） | drain の段は `Director.cs:510` と `Instances.cs:1060` の 2 つの通知で `SceneState` に追随させている |
| 8 | 生きている世代の表 | `_currentScenes`、`_latest`、`_live`、`SceneGroup.Members`、`_quarantined` | `PublishEnd` が 3 つを同時に直す（`Instances.cs:1083-1102`）。`_currentScenes` は終端の尾が直す（§4.2） |

### 3.2 4 つの種類

| 種類 | 何か | 当たる物 | SS-5 で出来る事 |
|---|---|---|---|
| **同じ事実の別名** | 1 つの field、または同じ式に、名前が 2 つ在る | `ScenePair.PendingUnload` ＝ `SceneInstance.RemovalMarked`（`Director.cs:59-63`）。`IsEnded` ＝ `IsFixed`（`SceneLifetime.cs:108`・`:111`） | 名前を 1 つにする。前者は旧い入口の語彙なので、旧い member の存廃（program §10 の 4）の裁定の後になる |
| **導出できる値** | 他の印から計算する述語。保存していない | `IsLeaving(pair)`（`Operations.cs:148-151`）、`ShouldDeferReadyRemoval`・`IsWaitingForGroupRoot`（`Instances.cs:878-886`）、`HeldByOtherExecutor`（`FailedLoadCleanup.cs:185-189`）、`SceneLifecycleManager` の述語 7 つ（§1.3）、`Instances.cs:1265` の後ろの項 | 式の置き場を持ち主の 1 か所にする。ただし問いごとに別の query にする（§3.4） |
| **意図した索引・完了の source** | 同じ事実を、別の鍵で引くため、または待ち手へ 1 回だけ配るために、二重に持つ | `Claim` と `_inFlightUnloads`（名前で引く）、`PhaseHolds` と `_phaseHeld`、`SceneGroup.DeferredMemberRemovals`（根の Ready を待つ member の列）、`ReadyRemoval`・`ScenePair.CleanupCompletion`・`SceneGroup.Cleanup`・`SceneGroup.Reclaim`（flow を 1 回にする完了）、`_ready` の完了、`SubtreeDrain` の member の段、§3.1 の 8 の 5 つの表 | 畳まない。対は今も 1 つの関数の中で書かれている（`Unloading.cs:273-274`・`:283`・`:288`、`TreeClosure.cs:660-662`・`:672-674`）。その関数の外から書けなくする |
| **独立した事実** | 立つ時点、取り消せるかどうか、持ち主が違う | `Reserved`、`RemovalMarked`、`RemoveAfterReady`、`ParentReclaim`（§3.3）。`IsClosing`、`Claim`（所有そのもの）、`ClosedByAncestor`（§3.4）。`SceneGroup.Canceled`・`DeadlinePassed`、`HasReachedReady`・`PublishingReady`。原因の側の `DecidedReason`・`Failure`・`ReleaseFailure`・`OwnFault`・`LegacyFailure`・`SceneGroup.Failure` | 畳まない。代入を、持ち主の名前の付いた操作の後ろへ閉じる |

- `SubtreeCloseStarted` は逆向きで、2 つの事実を 1 つの印に載せている（§2.6）。畳む対象ではなく、分ける候補である。
- 契約が区別を求めている物は、重複に見えても畳めない。Stable と Ready は別の時点である（§3.1 の 5）。drain の段は、閉じ始めの時点の集合に対する数えで、`SceneState` からは求められない（§3.1 の 7）〔推論〕。
- 新しい終わり（`_end`）と旧い終わり（`_legacyEnd`・`_legacyFixed`）は、隔離の時に意図して食い違う（§2.4）。別名ではない。

### 3.3 「Ready の後に外す」に関わる印は、別々の事実である

§3.1 の 2 の 5 つを、1 つずつ見る。

| 印 | 表す事実 | 立てる所 | 取り消せるか | 受理（合流）を閉じるか |
|---|---|---|---|---|
| `Reserved` | 締切の後、Ready の前に、群の需要が 0 になった。Ready の後に回収する予約 | `EvaluateDemand` だけ（`Instances.cs:692`）。Ready の後は評価しない（`:651`） | **取り消せる。** 需要が戻れば解く（`Instances.cs:695`、判定は `SceneDemandPolicy.cs:109-112`） | 閉じない（`SceneDemandPolicy.cs:30` の comment「IsClosing はまだ立てない」）。閉じるのは、Ready の手順が撤去を決めた時である（`Instances.cs:780-786`） |
| `RemovalMarked`（別名 `PendingUnload`） | Ready の前の個体が、明示の撤去を受けた | 新しい入口は `Instances.cs:1285`・`:1294`、旧い入口は `Unloading.cs:115`・`:131` | **取り消せない。** 締切の前の群の根なら、同じ枝で原因を決めて群を取り消す（`Instances.cs:1283-1289`、`Unloading.cs:111-118`）。それ以外は、同じ枝で部分木を閉じ始める（`Instances.cs:1294-1295`、`Unloading.cs:131-132`） | 閉じる |
| `RemoveAfterReady` | Ready に達した個体への新しい Remove を、今は始められない（Ready の公開の最中か、群の根の Ready を待つ member。`Instances.cs:878-886`） | `Instances.cs:1307` | 撤去の決定は、この印の前に確定している（`Instances.cs:1300-1301` が原因を決めて部分木を閉じ始める）。この印が運ぶのは開始の時期と、他の印との組で決まる**開始の方法**である（下の「開始の方法」） | （既に閉じている） |
| `SceneGroup.DeferredMemberRemovals` | 事実ではなく索引。根の Ready を待つ member の撤去を、根の Ready の時に始めるための列 | `Instances.cs:867` | 始める前に、同じ世代か・去りつつないか・祖先に閉じられていないかを確かめ直す（`Instances.cs:847-861`） | — |
| `ScenePair.ParentReclaim` | 祖先が部分木を閉じ始めた時点で、締切の後のロード中だった | `TreeClosure.cs:407`（comment は「診断の印」） | 取り消せない（同じ loop の `:373` で `ClosedByAncestor` が立つ） | 閉じる |

- 旧い入口は、新しい入口が `RemoveAfterReady` で表す開始の時期も `PendingUnload` に載せる（`Unloading.cs:139-143`）。だから別名の `PendingUnload` は、旧い梯子の中で 2 つの事実を運んでいる。
- **共存。** `Reserved` と `RemovalMarked` は同じ個体に立ちうる（予約の後に明示の撤去が来る）。Ready の手順は原因を `RemovalMarked` の側で決める（`Instances.cs:782-783`）。`RemovalMarked` と `RemoveAfterReady` も立ちうる（Ready の前に印が立ち、Ready の公開の最中に次の Remove が来る）〔推論〕。`Instances.cs:834` と `:892-906` が、起動を 1 回にまとめる。どちらの方法で始まるかは、次の項に書く。
- **開始の方法（誰が完了を待つか）。** Ready の後の撤去の始め方は 2 つある（`Instances.cs:892-906`）。`StartReadyRemoval`（`Instances.cs:948-955`）は SceneUnload の span を持たず、完了を `ReadyRemoval` で配る。旧い Add はその完了まで戻らず、部分木の解放の失敗を受ける（`Loading.cs:383-393`）。`RemoveForRemovalAsync`（`Instances.cs:1329`）は SceneUnload の span を持ち、`ReadyRemoval` を配らない。旧い Add は 1 回譲るだけで、撤去の終わりを待たずに進む（`Loading.cs:360-363`）。どちらを使うかは、印から 2 か所で選ぶ。その場で始める時の式は `removal || !instance.RemoveAfterReady`（`Instances.cs:842`。`removal` は、通知の前に判定表が出した決定である。`:772-779`）。根の Ready を待った子を始める時の式は `!deferred[i].RemoveAfterReady`（`Instances.cs:858`）。だから `RemoveAfterReady` は、開始の時期だけでなく、他の印との組で開始の方法も選んでいる。次の 4 つの形は、行を読んで辿った物である〔推論: 実行していない〕。
  1. **Ready の通知の中だけで、新しい Remove を受けた個体。** `removal` は偽、`RemoveAfterReady` は真（`Instances.cs:1307`）。`RemoveForRemovalAsync` で始まる。span が在り、旧い Add は待たない。
  2. **締切の後・Ready の前に新しい Remove を受け、Ready の通知の中でもう 1 回 Remove を受けた個体。** 1 回目で `RemovalMarked` が立ち（`Instances.cs:1294`）、2 回目で `RemoveAfterReady` が立つ（`Instances.cs:1300-1307`）。`removal` が真なので `StartReadyRemoval` で始まる。span は無く、旧い Add は撤去の終わりを待つ。2 回目の Remove は方法を変えない。
  3. **2 と同じ印の組を持つ、根の Ready を待つ子。** Ready の前に Remove を受け（`Instances.cs:1294`）、Ready に達して列へ入り（`Instances.cs:836-838`）、根を待つ間にもう 1 回 Remove を受ける（`Instances.cs:1305-1311`）。根の Ready の時の式は `removal` を含まないので、`RemoveForRemovalAsync` で始まる。同じ印の組で、2 とは逆の方法になる。
  4. **Ready の通知の中の旧い Unload。** 旧い入口は `PendingUnload`（＝`RemovalMarked`）で来るので（`Unloading.cs:139-143`）、`RemoveAfterReady` は偽で、`StartReadyRemoval` で始まる（`Instances.cs:830-832` の comment）。同じ窓の新しい Remove（1）とは方法が違う。

  2 と 3 の違いが意図か偶然かは、code からは決まらない〔未確認〕。
- **実際に止めている組合せ（guard の行）。**
  1. 祖先に閉じられた個体は Ready に達しない（`Instances.cs:763-766`）。だから Ready の手順が `ParentReclaim` を読む行は真にならない〔推論〕（§2.1）。
  2. 撤去の所有を取られた個体は Ready に達しない（`Instances.cs:756`）。
  3. `Reserved` は Ready の後に変わらない（`Instances.cs:651`）。
  4. 締切の前の群の根の `RemovalMarked` は、群の取消と同じ枝でしか立たない（上の表）。印が立ったまま群がロードを続ける形は無い。
  5. `Canceled` と `DeadlinePassed` は両立しない（§2.3）。
- **型が止めていない組合せ。** `RemoveAfterReady` かつ Ready の前、`Reserved` かつ締切の前、`ParentReclaim` かつ `ClosedByAncestor` でない、は代入できる。起きない事を守っているのは、書き手の枝の位置である。
- **1 か所にできるのは印ではなく、読み方である。** Ready の手順は、これらを 4 か所で読む（`Instances.cs:772-786` が判定表へ渡す、`:834` が起動するかを決める、`:842` と `:858` が起動の方法を選ぶ。`:892-906` はその方法で始める）。SS-5 で出来るのは、この読み方を 3 つの決定にする事と、各印の代入を持ち主の操作の後ろへ置く事である。3 つは「Ready の後に外すと決まっているか」「今始めてよいか」「どの方法で始めるか（誰が完了を待つか）」である。3 つ目を落とすと、印を整理した後も、旧い Add が待つかどうかと span の有無が、式の書き方で変わる。公開の前の決定（`removal`）は今のとおり手順の局所の値で持てばよく、開始の方法のために持続する印を足す必要は無い〔推論〕。5 つを 1 つの値にすると、取り消せる予約と取り消せない決定の区別、決定と開始の時期の区別が消える。

### 3.4 「去りつつある」と「誰が運ぶか」は、3 つの別の問いである

§3.1 の 3 と 4 の印は、次の 3 つの問いに分かれる。

| 問い | 答える事実 | 性質 |
|---|---|---|
| **新しい合流を受けるか**（受理の停止） | `IsClosing`（`SceneLifetime.cs:93`）。群では `SceneGroup.Canceled` | 一方向。需要 0 の予約（`Reserved`）では立たない |
| **誰が終端まで運ぶか**（実行の所有） | 個体の撤去は `Claim`（先発と完了を持つ。`Operations.cs:167-180`）。祖先の flow が運ぶなら `ClosedByAncestor`。取消の掃除は `CleanupCompletion` と `SceneGroup.Cleanup`。失敗の回収は `SceneGroup.Reclaim` | 単位が違う（個体・組・群。§4.3 の 2） |
| **どこまで進んだか、今始めてよいか**（進行） | `IsUnloadStarted`・`IsLoadCanceled`（`SceneState` の述語）、`PublishingReady`、`IsWaitingForGroupRoot`、`PhaseHolds` | その時点の事実 |

- **受理を止めたが、所有はまだ誰にも無い区間が在る。** Ready の手順が撤去を決めてから（`Instances.cs:785`）、公開の後に撤去が所有を取るまで（`:834` 以降）。祖先に閉じられたロード中の個体が（`TreeClosure.cs:373`）、Active に着いて祖先の flow に引き取られるまで（`TreeClosure.cs:583`）。だから `IsClosing` と `Claim` は同じ値にできない。
- `IsLeaving(pair)` は 2 番目と 3 番目の問いを混ぜた導出の値である。真なら `IsClosing` も真である〔推論〕（所有を取る関数が先に閉じる。`Unloading.cs:271`）。逆は成り立たない。
- §3.1 の 3・4 の式の不揃いは、呼び手がこの 3 つの問いを手で合成している事から来る。揃える先は、問いごとの query（受理できるか、誰が運ぶか、今始めてよいか）である。1 つの万能の述語にすると、今は呼び手ごとに違う項の組（`Unloading.cs:94-95` の 5 項と `Unloading.cs:240` の 3 項）のどれかを変える事になる。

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

同じ 2 つの印の消去は、尾の 2 か所のほかに、隔離（`TreeClosure.cs:764-765`）と、失敗の回収の flow の finally（`FailedLoadCleanup.cs:99-100`）にも在る。前の 3 つは個体が終わる時点の消去である。最後の 1 つは違い、回収の flow が終わった時点で、まだ登録に残っている member の印を消す（§4.5 の 6）。§1.4 で消す所が 4 file に散っているのは、この 4 か所のためである。

### 4.3 本質の差

1. **走らせてよい hook が違う。** 通常の撤去は Active な Scene を外すので、ViewOut・`OnPreUnLoaded`・`OnAfterUnLoaded` を走らせる。取消の掃除は Active に着いていない Scene を外すので、`OnAfterUnLoaded` だけを走らせ（PreLoad で確保した物を返す。`Unloading.cs:691-692`）、`SceneState` は `LoadCanceled` を通る。これは `SceneState` の遷移の表（`SceneLifecycleManager.cs:114`〜）と Game の hook の契約で決まっていて、畳めない。
2. **「ちょうど 1 回」の単位が違う。** 通常の撤去は個体ごと（`UnloadClaim`。先発と完了を持ち、後から来た撤去が合流する）。取消の掃除は群ごと（`SceneGroup.Cleanup`）と組ごと（`ScenePair.CleanupCompletion`）。失敗の回収は群ごと（`SceneGroup.Reclaim`）。取消は群の決定で、撤去は個体の決定だから、単位が違う事自体は契約から来る〔推論〕。ただし「誰かが運んでいるか」を問う側の式が揃っていない事（§3.1 の 4）は本質ではない〔推論〕。
3. **原因と報告が違う。** 終わりの理由（`Removed`・`ParentRemoved` と `Withdrawn` と `Failed`）、通知の種類（`Removed` と `CancelCleanedUp`）、旧い終わりの値、旧い入口へ返す例外（`LegacyFailure`）。失敗の回収は、member ごとに理由を分ける規則を持つ（`FailedLoadCleanup.cs:112-136`。根は `Failed`、自分の段で投げて未決着の要求を持つ member は自分の例外で `Failed`、それ以外は `ParentRemoved`）。
4. **失敗の回収に固有なのは調停である。** 終端の code は持たない（§4.1）。持つのは、回収より前に祖先の撤去が印を付けていた member の見分け（`FailedLoadCleanup.cs:45-52`）、別の実行者が持つ member を待つかどうか（`:74-83`・`:185-189`）、回収の中で起きた二次の例外を log に留めて投げない事（`:90-93`）である。
5. **取消の掃除だけが、触る前に進行中のロードの決着を待つ**（`FailedLoadCleanup.cs:206`・`:268`）。Active な個体には進行中のロードが無い。
6. **兄弟の順の保証は Active な個体にしか無い。** cohort の 3 相（全部の ViewOut・PreUnload が、どの Unity の unload よりも先）は `RunCohortPhases` の中だけで、取消の掃除の再帰には無い。

### 4.4 本質でない差

1. **終端の尾が 2 か所に在る**（§4.2）。
2. **撤去を決める梯子が 2 本ある。** `RemoveInstance` と `UnloadSceneCore` は同じ枝を持つ（既に去りつつあれば合流か即時の戻り、締切の前の群の根なら取消、締切の後か根でない `NecessaryAlways` の子なら印を立てて Ready の後、Ready の公開の最中なら遅らせる、それ以外は実行）。印の名前が違う（`RemoveAfterReady` と `PendingUnload`）。
3. **2 本の梯子は、1 つの窓で個体への副作用が違う。** 群の根が Active に着いてから Ready に達するまで（`OnStabled` の戻りの前）に撤去を受けた時である。新しい入口は印を立てて Ready の後へ遅らせる（`Instances.cs:1281-1297`）。個体は Ready に達し、その後に撤去される。旧い入口は直ちに撤去を始める（`Unloading.cs:106-107` は `IsInLoadingPhase` か、根を待つ子かで分けるので、Active な根は `:177` の実行へ進む）。所有を取られた個体は Ready に達しない（`Instances.cs:756`）ので、Ready の通知は出ず、要求は Ready で決着しない〔推論〕。これは呼び手への戻り方の差ではなく、個体の側の差である。program §4.2 の表と §10 の 1 は、個体の副作用が入口に依らない事を求めているので、この窓は program と一致していない〔推論〕。揃えるかどうかは契約の変更で、owner が決める（§6.5 の 3）。この窓を言明する既存の test は §6.7 の 1 に書く。
4. **Ready の後の撤去の起動が 2 通りある**（`StartRemovalAfterReady`。`Instances.cs:892-906`）。需要 0・保留で決めた撤去は `StartReadyRemoval`（span なし、完了を `ReadyRemoval` で配る）、遅らせた新しい Remove は `RemoveForRemovalAsync`（span 付き）。違いは観測と完了の配り方に加えて、**旧い Add が撤去の終わりを待つかどうか**に及ぶ（`Loading.cs:383-393`。待つ時は、部分木の解放の失敗を旧い Add が受ける）。どちらで始めるかは印の組から選ばれ、同じ印の組でも、その場で始める時と、根の Ready を待った子を始める時で式が違う（§3.3 の「開始の方法」）。2 つを畳む前に、撤去の回数・待ち手ごとの結果・span の有無を characterization で固定する（§6.7 の 8）。
5. **同じ 2 つの印の消去が、個体が終わる出口ごとに書かれている**（§4.5 の 1〜3）。

### 4.5 個体が終わる出口と、回収の flow の終了

「終端」と呼べる所は 1 種類ではない。個体が終わる出口は 5 つあり、別に、個体を終わらせずに印だけを消す所が 1 つある。(a) 実体の解放と Dispose、(b) 台帳・終わりの固定・所有の解除、(c) 通知・終わりの公開・所有の完了、に分けて並べる。

| # | 出口 | 前提 | (a) 実体 | (b) 台帳・固定・所有 | (c) 通知・公開・完了 |
|---|---|---|---|---|---|
| 1 | 登録済み・通常（`DisposeUnloadedScene`。`Unloading.cs:466-511`） | Active から 3 相を通った。所有を持つ | `ReleaseScene`（失敗は 3 へ。`:477-485`）→ `Dispose`（片付けとして記録。`:488`） | `CloseCurrentPhase` → `_currentScenes` から除く → 2 つの印を消す → `Fix(Removed)` → 所有を切り離す（`:489-498`） | `Removed` の通知（運ぶ段は `AfterUnloading`）→ finally で `PublishEnd` → 所有の完了（`:500-510`） |
| 2 | 登録済み・取消（`CleanupCanceledSceneCore` の末尾。`Unloading.cs:673-723`） | Active に着いていない。組ごとに 1 回（`CleanupCompletion`）。所有は無い | `LoadCanceled` へ遷移（`:675`）→ Unity の unload（失敗は 3 へ。`:679-687`）→ `OnAfterUnLoaded`（`:692`）→ `ReleaseScene`（失敗は 3 へ。`:698-706`）→ `Dispose`（`:708`） | 1 と同じ並びで `Fix(CancelCleanedUp)`。所有の切り離しは無い（`:709-713`） | `CancelCleanedUp` の通知（運ぶ段は `LoadCanceled`）→ finally で `PublishEnd`（`:714-723`） |
| 3 | 隔離（`Quarantine`。`TreeClosure.cs:752-780`） | 1・2 の (a) で、解放か unload が失敗した | `Dispose` しない。実体は残る | `FixReleaseFailed`（旧い終わりは固定しない。`SceneLifetime.cs:308-318`）→ `_quarantined` へ足す → 2 つの印を消す → 所有を切り離す。**`_currentScenes` から除かない**（名前は閉鎖まで塞がる） | 通知は出さない。`PublishEnd` → finally で所有の完了 |
| 4 | 未登録（`EndUnregistered`。`Instances.cs:1211-1221`。閉じ始めの区間では `TreeClosure.cs:381-389`） | 組を作る前に終わる。実体も名前の登録も無い | 無い | 原因を決めて `Fix`（`CancelCleanedUp`。閉鎖の後は `DirectorClosed`） | 通知は出さない。`PublishEnd`（閉じ始めの区間で固定した物は、区間の後ろで公開する。`TreeClosure.cs:444`） |
| 5 | Director の閉鎖（`Release`。`Director.cs:359-475`） | 全部の個体を、手順の途中でも同期に終える | `SceneBase.Dispose()` を直接呼ぶ（`:405`）。AssetManagement の解放は呼ばない | `Fix(DirectorClosed)`、`Claim = null`（`:406-407`）、隔離した個体の旧い終わりを完了させる（`:411-414`）、台帳を一括で空にする（`:421-423`・`:451-457`） | 通知の subject を先に閉じる（`:424`）ので `Removed` は出ない。その後に `PublishEnd`（`:428-436`）。所有の完了は例外で行う（`:468-474`） |
| 6 | 失敗の回収の flow の終了（`FailedLoadCleanup.cs:94-104` の finally） | **個体の終端ではない。** flow が終わった時点で、群の member のうちまだ登録に残っている物が対象 | 触らない | 2 つの印だけを消す（`:99-100`）。理由は `:96` の comment「回収が撤去の印を消費した（印を残すと、後続の Unload が保留と読んで何もしない）」 | 何もしない |

- **同じ並びを持つのは、1 と 2 の (b)(c) だけである。** 違いは 3 点（`Fix` に渡す旧い終わりの値、通知の種類と運ぶ段、所有の切り離しと完了）。(a) は走らせてよい hook が違い（§4.3 の 1）、同じにできない。
- **3〜6 は前提が違う、別の契約である。** 1・2 と同じ関数に入れると、名前を除くか、通知を出すか、旧い終わりを固定するか、実体を解放するかを引数で切り替える関数になる。
- **境界との対応〔推論〕。** (a) は個体の手順（B）と実体の出し入れ（C）の仕事で、(b)(c) は寿命の調停（A）の仕事である（program §6）。1 と 2 の (b)(c) を 1 つの関数にすると、その関数は hook も AssetManagement も呼ばない A の操作になり、後で (a) を B と C へ移す時の境目がそこに出来る。

### 4.6 終端の通知をまたぐ順

1 と 2 の (c) は、通知の購読者（外部の code）を同期に呼ぶ。その前後で見える状態を書く。

- **通知の最中に見える状態。** 名前は `_currentScenes` から除かれ、終わりは固定され（`IsEnded` は真）、所有は切り離されている。`_latest`・`_live`・群の member・要求の決着・drain の数・終わりの完了は、まだ直っていない（通知の後の `PublishEnd` が直す。`Instances.cs:1052-1126`）。購読者が同じ名前の Add や Remove を同期に出すと、この中間の状態を見る。
- **購読者が投げる時。** 2 つの場合を分ける。
  1. **購読の callback の中の例外。** 通知は R3 の `Subject` で配る（`Director.cs:142`）。同梱の R3 の README は、pipeline の中の例外は `OnErrorResume` へ流れ、`Subscribe` が処理しなければ `ObservableSystem` の未処理の例外の handler へ渡る、と書いている（`unity/Assets/Packages/R3.1.3.1/README.md:83`・`:476`）。この通りなら、callback の例外は `OnNext` の呼び手（終端の関数）へ戻らず、finally の有無に関わらず次の行へ進む〔未確認: package に在るのは DLL と README だけで、R3 の source は読んでいない。repo の `.cs` に `OnErrorResume` の実装と handler の登録は見つからない〕。
  2. **`OnNext` から実際に例外が出る時**（未処理の例外の handler 自身が投げる等）。`PublishEnd` と所有の完了は finally に在るので（`Unloading.cs:506-510`・`:720-723`）、終わりの公開と所有の完了は行われ、例外はその後に撤去の実行者へ伝わる。

  finally が在る事から言えるのは 2 だけである。1 の伝わり方は finally からは決まらない。
- **`PublishEnd` 自身が投げる時。** `PublishEnd` は、需要の再評価・個体と要求の継続・Remove の待ち手の決着を同期に行う（`Instances.cs:1104-1125`）。ここから例外が出ると、同じ finally の次の行に在る所有の完了（`Unloading.cs:509`）は走らない。通常の撤去では、外側の `RemoveScene` の catch が、まだ完了していない所有を例外で完了させる（`Unloading.cs:258-262`・`:296-317`）〔推論: 途中の相が例外を握らず、その所有が先発の `owned` に入っている時〕。「finally に `PublishEnd` と所有の完了が在る」事と、「`PublishEnd` が投げても所有の完了が保証される」事は別である。欠陥とは言っていない。5a が保つ順を決める時に、外側の扱いまで含めて characterization にする（§6.7 の 2）。
- **隔離。** 通知が無いので購読者の再入は無い。名前は塞がったままで、旧い `Ended` は閉鎖まで未完了である（§2.4）。
- **閉鎖。** 通知の subject を閉じてから公開するので、`Removed` の購読者は呼ばれない。
- **保つ順〔推論〕。** §4.5 の 1 と 2 を 1 つの関数にしても、(b) の全部が通知より前、`PublishEnd` と所有の完了が通知より後で finally の中、という順は変えられない。既存の test がこの順のどこを言明しているかは §6.7 に書く。

## 5. 分割で消える複雑性と、分割しても残る複雑性

ここは全部〔推論〕である。根拠にした事実は §1〜§4 の該当の行に在る。

### 5.1 分割（境界を型にする事）で消える物

| 複雑性 | 今の姿 | 消える理由 |
|---|---|---|
| 印の書き手の散らばり | 22 個の member と `ScenePair` の印を、どの partial からも代入できる（§1.6・§1.4） | 印を持ち主の型の private にすれば、書けるのは持ち主の操作だけになる。compiler が守る |
| 終端の尾の重複 | 同じ並びが 2 か所（§4.5 の 1・2） | 登録済みの個体の終わりの確定が 1 つの操作になれば、差は引数 3 つになる。隔離・未登録・閉鎖・回収の flow の終了は、別の契約として残る |
| 「去りつつある」「誰かが運んでいる」の式の不揃い | 呼び出しの場所ごとに項が違う（§3.1 の 3・4） | 問いごとの query（受理・所有・進行）になる（§3.4）。印そのものは減らない |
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
| 旧い入口の写像 | `Loading.cs:45-519`（旧い Add と後処理）、`Unloading.cs:62`〜（旧い Unload の梯子）、`Operations.cs`（追跡付きの入口）、§1.6 の旧い入口のための印 5 個と別名。file を分けても、個体の印として残る限り A と B の両方に付いて回る。消えるのは、program §10 の 4（旧い member の最後の扱いは SS-3 の後に決める）の裁定の後である。消す裁定なら、呼び手を 0 にして旧い入口と旧い印を削除する。残す裁定なら、個体の印から外して、新しい入口を呼ぶ薄い adapter にする。作業が違うので、裁定の前に旧い入口のための形を作らない |
| 新旧の入口で個体の副作用が違う窓（§4.4 の 3） | 揃えるかどうかの契約の裁定（§6.5 の 3）。旧い入口を消す裁定なら、窓ごと無くなる |
| 遷移計画の起動と後処理の担い手 | `TransitionPlanned`・`LegacyDriver`・`LegacyCompletion`。SS-4 が Add の手順から遷移の起動を外すと、要る物が変わる |
| 通知と段のずれ（§2.5） | 観測の出力を保つ（SS-5 の受け入れ条件）か、遷移の後に 1 回に揃える（program §6）かの決定 |
| 起きない状態のための分岐（§2.1） | `ParentReclaim` を診断だけの印にすると決めれば、Ready の手順の 2 行と消去の 1 行は要らない |
| 判定表の定数の入力（§2.7） | 閉鎖と失敗の行を表から外すか、表を通して適用するかの決定 |

## 6. 提案: SS-5 の進め方と、スライスの候補

**この節は調査者の提案で、owner の裁定を待つ。** §1〜§5 の事実とは独立に、採る・採らないを決められる。実装の開始も、program の更新も、この節からは始めない。

### 6.1 立場

program は SS-5 を 1 スライスとし、A1 で「B・C と A・E」の 2 つに分けるかを決める、としている。**2 つでは足りない。ただし、分ける数を前もって確定すべきでもない。次の順で進めるべきである。**

1. **今は、この記録の修正までとする。** SS-3 と SS-4 を先に進める今の依存（program §9）を保つ。
2. **SS-4 の後、旧い member の存廃（program §10 の 4）の裁定を受けてから、最新の develop で §1〜§4 を差分で取り直す。** 旧い入口の形が決まるまで、§6.2 の 5c と 5f の大きさは決まらない。廃止の裁定なら、5f のうち旧い入口だけの部分（入口・梯子・旧い入口のための印）の削除を 5c より前に置く。5c が扱う組合せ（§3.3 の「開始の方法」の 4 と、旧い Add の待ち）が先に減るからである。残す裁定なら、旧い Add が何を待つかを 5c より前に固定する。
3. **最初に計画する統合は、登録済みの個体の終端の確定（5a）だけとする。** 取り直しで、§4.5 の 1 と 2 の両方の経路が残っている事を確かめてから計画する。小さく、そこで止まれて、後の候補の全部が通る場所である。
4. **5a の後は、実際に減った複雑性を見て、残りの候補を 1 つずつ判断し直す。** 統合する事も、やめる事も結果に含める。スライスの数は成果ではない。並べ方は 2 つだけ先に決めておく。5c と、5d のうち閉じ始めに関わる部分は、1 つの設計として扱い、`TreeClosure.cs` の file の分割は後へ回す。5b は 5e の前に置く。

理由は 3 つある。

1. **行き先で分けると、1 つのスライスが「読み方を変える」と「場所を動かす」を同時に行う。** 今は、同じ問いに呼び手ごとの式で答えていて（§3.4）、書き手が 6 file に散っている（§1.9）。このまま B・C を切り出すと、B は A の印を読み書きする口を要り、その口は今の不揃いをそのまま運ぶ。
2. **6,298 行を 1 回か 2 回で動かす diff は、構造のレビューが出来ない。逆に、下の候補を機械的に全部行う事も勧めない。** 候補のうち 3 つ（5c・5d・5f）は、旧い入口の裁定と 5a の結果で、形も要否も変わる。
3. **SS-1 と SS-2 が SS-5 へ送った入力は、1 か所に集まっていない**（§6.4）。1 つの A1 で全部に答えると、凍結の単位が大きくなりすぎる。

### 6.2 候補の列

「何の書き手を閉じるか」で並べた候補である。採否は 5a から順に、1 つずつ決める。

| 候補 | 目的 | 受ける入力 | 前提 |
|---|---|---|---|
| **5a 登録済みの個体の終端の確定** | §4.5 の 1 と 2 の (b)(c) を、A の 1 つの操作にする。§4.5 の 3〜6 は別の契約として残す | SS-1 の teardown policy、SS-2 の 6 の前半 | SS-2 だけ（取り直しで §4.5 の 1・2 が残っている事を確かめる） |
| **5b 実体の出し入れ（C）** | `PerformUnityScene*` の差し替えを、派生の override から C の差し替えへ移す。`BackendSceneLoaded`・`ContentRecord` と、content の記録の読み口の interface を C に置く。世代ごとの実体の記録は、登録の時から C が持ち、今の世代を選ぶのは A とする | program §8（Content の要求時解決） | SS-3（Streaming の backend 2 本の統合が、C の供給元の形を変える〔推論〕）。S4-4b-11 と同じ場所なので、先に入った方に合わせる |
| **5c 撤去の決定と、開始の時期・方法** | §3.3 の印の代入を A の操作の後ろへ閉じ、Ready の手順の読み方を 3 つの決定（外すと決まっているか、今始めてよいか、どの方法で始めるか）にする。需要 0 の予約を消費する時の、部分木を確定する時点と外部へ知らせる時点を別々に決める。印を 1 つの値にはせず、持続する印も足さない | SS-2 の 3 | 5a、SS-4、旧い member の裁定（廃止なら、5f の旧い入口だけの部分の削除の後）。5d の閉じ始めの部分と一緒に設計する |
| **5d 受理・所有・進行の問いと、`TreeClosure.cs` の分割** | §3.4 の 3 つの問いを、問いごとの query にする。`TreeClosure.cs` を、結ぶ判定・閉じ始めと drain・失敗の分類と部分木の結果に割る | SS-2 の 2、SS-2 の 4 | 5a、5c（閉じ始めの部分は 5c と一緒に設計し、file の分割は後） |
| **5e 個体の手順（B）** | 進める段と巻き戻す段を 1 つの型に置く。`SceneState` を進める決定と通知の発行を B の 1 か所にする（通知の順は変えない）。`UICommon` を B の port にする | program §6（状態遷移の所有）、program §8（UISystem）、SS-2 の 6 の後半 | 5a、5b、5d |
| **5f 旧い入口** | **済み。** 裁定は「消す」で、[PR #357](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/357) が消した（この記録の §1〜§4 の行番号と印の一覧は消す前の code の物）。以下は当時の案: 裁定に従う。消すなら、旧い入口と、旧い入口のための印・別名を削除する（新しい入口も使う照合の helper と保持型は A に残す）。残すなら、新しい入口を呼ぶ薄い adapter にする | program §10 の 4、SS-2 が SS-3 へ送った入力 2（待たれない旧い `BeginAdd` の失敗のログ。program §9 SS-3） | SS-3、SS-4、旧い member の裁定。廃止なら、旧い入口だけの部分の削除は 5c の前 |
| **5g 調停（A）の仕上げと観測（E）** | 残った Director を A として閉じ、テレメトリの包みを E へ寄せる（名前と stage は変えない）。判定表の定数の入力（§2.7）を整える | SS-2 の 1、program §8（Telemetry・起動） | 上の全部 |

- program の「B・C と A・E」との対応: C は 5b、B は 5e、A は 5a・5c・5d・5g、E は 5g。5f は program の SS-5 の項に無い（旧い入口の複雑性は分割では消えない。§5.3）。
- 5a と 5b は触る関数が重ならないので、順を入れ替えられる。
- 5e は `SceneState` の 14 値と並びを変えない（AGENTS.md の常時契約）。

### 6.3 候補ごとの中身

各候補を同じ 6 項で書く: 消す状態・重複する決定、残る正規の持ち主、禁止する依存、足さない責務、既存の test と不足する test、止まれる完了点。test は名前で挙げる（file は `unity/Assets/OneStarMaker/Tests/Scene/` の下。本文を読んだ物は §6.7）。

**5a 登録済みの個体の終端の確定**

- **消す重複:** 同じ並びの 2 か所（`Unloading.cs:489-510` と `:709-723`）。
- **正規の持ち主:** A。登録済みの個体の終わりの確定（名前を除く、2 つの印を消す、`Fix`、所有の切り離し、通知、`PublishEnd`、所有の完了）を 1 つの操作にする。
- **禁止する依存:** この操作から、hook・`ReleaseScene`・Unity の I/O を呼ばない。§4.5 の (a) は呼び手の 2 か所に残す。
- **足さない責務:** 隔離・未登録・閉鎖・回収の flow の finally を同じ関数へ入れない。3 経路の差の全部を運ぶ policy の型を作らない。引数は §4.5 の 3 点（旧い終わりの値、通知の種類と段、所有の有無）だけにする。A・B・C を横断する controller にしない。
- **A1 で決める境目:** 段を閉じる `CloseCurrentPhase`（`Unloading.cs:489`・`:709`）を、A の確定の操作に入れるか、呼び手に残すか。段を閉じるのは 1 個体の手順の事実なので、呼び手（後の B）に残し、A の操作は名前を除く所から始めるべきである〔推論〕。
- **test:** `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload`・`Reentry_DoesNotAdoptOldTarget`、`SceneTreeClosureTests.SameNameNextGeneration_AfterRelease_RemoveDoesNotWait`、`SceneRemovalFailureTests` の隔離の列、`SceneOperationBoundaryTests.DisposeDuringAfterUnload_FailsLeader`。不足は §6.7 の 2（購読の callback の例外、`OnNext` から出る例外、`PublishEnd` 自身の例外を分け、外側の `RemoveScene` の扱いまで含める）。
- **止まれる完了点:** 5a だけで止めても成り立つ。出口の数は変わらず、同じ並びが 1 つ減る。

**5b 実体の出し入れ（C）**

- **消す物:** 継承による差し替え（`PerformUnitySceneLoad`・`PerformUnitySceneUnload` の `protected virtual` と、それを override する test の派生 class 3 つ）。content の記録が個体の組に載っている事（`ScenePair.ContentRecord`）。
- **正規の持ち主:** C（どの台帳から返すか、content の記録。program §6）。世代ごとの実体の記録は、登録の時から C が持つ。今は、Editor の複製の返し先を、PreLoad の前の、組を作る時点で決めている（`Loading.cs:1270-1280`）。content の記録は、await の前に取った組へ書く（`Loading.cs:1689-1707`）。どちらも世代（組）に付く事実で、名前に付く事実ではない。今の世代がどれかを選ぶのは A で、C は A が渡した世代の記録を引く。
- **禁止する依存:** C は `SceneState` と個体の印を参照しない。lifecycle を知らない。
- **足さない責務:** UI の port を C に置かない（B の物。5e）。Streaming の backend の形を決めない（SS-3）。
- **test:** 派生 class を使う test（`TestableSceneDirector` を使う物、`SceneDirectorContentLoaderTests`、SampleGame の `CellSceneTests`）が、差し替えの形だけを変えて同じ言明のまま緑である事。
- **止まれる完了点:** 派生の override が 0 になった所。ただし 0 だけでは合格にしない。次の 2 つを確かめる。PreLoad の取消・失敗で、要求していない Editor の複製を離さない事（既存の `SceneDirectorContentLoaderTests.DeclaredSnapshotScene_IsReadThroughTheLoader_AndUnloadedThroughTheRegistry`・`DeclaredSnapshotScene_CanceledInPreLoad_IsCleanedUpThroughTheRegistryOnly`・`DeclaredSnapshotScene_FailedInPreLoad_IsCleanedUpThroughTheRegistryOnly` が、同じ言明のまま緑である事）。同じ名前の再 Add に、古い世代の記録が混ざらない事（これを言明する test が在るかは見ていない〔未確認〕）。

**5c 撤去の決定と、開始の時期・方法**

- **消す重複:** Ready の手順の読み方（`Instances.cs:772-786`・`:834`・`:842`・`:858`・`:892-906`）。`RemovalMarked` の代入が 2 file に在る事。起きない分岐（§2.1 の 2 行と消去の 1 行。その行を通る test が無い事を確かめてから）。
- **正規の持ち主:** A。決定は 3 つにする: 「Ready の後に外すと決まっているか」「今始めてよいか」「どの方法で始めるか（誰が完了を待つか）」。3 つ目も A が、公開の後と、根の Ready を待った子を始める時に決める。公開の前の決定（`Instances.cs:772-779` の `removal`）は、今のとおり手順の局所の値で持つ。
- **禁止する依存:** 印を 1 つの値に畳まない（§3.3）。開始の方法を新しい持続する印で運ばない。旧い member の裁定の前に、旧い入口のための state を新しく作らない。
- **足さない責務:** §4.4 の 3 の窓を黙って揃えない（契約の変更。§6.5 の 3）。開始の方法の 2 つの式（`Instances.cs:842` と `:858`）の違いを、characterization の前に揃えない。`CloseSubtreeOf` を Ready の通知の前へ単に動かさない（下の項）。
- **SS-2 の入力 3 は、印の集約と query 化では解けない。** 今の順は、撤去の決定と `IsClosing`（`Instances.cs:780-786`）→ Ready の通知と継続（`Instances.cs:806-822`）→ 撤去の開始（`Instances.cs:834-843`）→ 撤去の本体が部分木を閉じ始める（`Unloading.cs:338-339`）、である。読み方を A の決定にしても、この順は変わらない。`CloseSubtreeOf` を通知の前へ単に動かすと、区間の後ろの外部への知らせ（service の公開の終わり、未登録の世代の終わりの公開、群の取消の callback と掃除の開始。`TreeClosure.cs:434-453`）も、Ready の通知の前へ動く。決めるのは 2 つの時点である: **部分木を確定する時点**（membership・印・原因・drain の登録。`PlanSubtreeClose`。`TreeClosure.cs:320-432`）と、**外部へ知らせる時点**（`RunSubtreeClosePlan`）。この 2 つは既に別の関数である（`TreeClosure.cs:310-312`）。確定は Ready の通知の前、知らせるのは公開の後、に分けるべきである〔推論〕。観測が変わるなら裁定に回す（§6.5 の 7）。今の順を言明している test が 1 つ在る（§6.7 の 9）。
- **test:** `SceneDemandTests.RemoveLoading_BeforePoNR_WaitsEnded`・`RemoveLoading_AfterPoNR_WaitsEnded`・`SoleWithdraw_AfterPoNR_ReadyThenRemoved`・`WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance`、`SceneInstanceContractTests.ReadyNotification_Reentry`・`NecessaryChildRemovedBeforeRootReady_WaitsForRoot`、`SceneLegacyCompatTests.LegacyUnloadNecessaryChildBeforeRootReady_WaitsForRoot`・`PendingInstance_AfterTaskAndHideRunAfterRemovalStarts`、`SceneTreeClosureTests.ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent`、`SceneDemandPolicyTests`。不足は §6.7 の 1・8・9。
- **止まれる完了点:** 印の代入が A の操作だけになり、Ready の手順が 3 つの決定を A から読む形になった所。その前に、§3.3 の「開始の方法」の 1〜3 の形で、撤去の回数・待ち手ごとの結果・span の有無が今と同じである事を固定する（§6.7 の 8）。入力 3 は、§6.5 の 7 の採否が決まるまで未解決と書く。印の集約だけで解決済みにしない。5f が続かなくても成り立つ。

**5d 受理・所有・進行の問いと、`TreeClosure.cs` の分割**

- **消す重複:** 呼び手ごとの式（`Unloading.cs:94-95`・`:240`、`FailedLoadCleanup.cs:177`・`:185-189`、`Instances.cs:1265`）。`TreeClosure.cs` に 4 つの責務が同居している事（SS-2 の 2）。
- **正規の持ち主:** A。受理の停止は個体の `IsClosing`、所有は `UnloadClaim` と群の flow、進行は B が進めた段を A が読む。
- **禁止する依存:** 万能の `IsLeaving` を作らない（§3.4）。drain の段を `SceneState` から導出しない（§3.2）。
- **足さない責務:** 隔離と回復の範囲を変えない（§6.5 の 4）。
- **test:** `SceneTreeClosureTests.ClosingSubtree_SynchronousReentry_NoEarlyOrLostCompletion`・`ResultShape_StabledAwaitsLegacyUnloadOfAncestor_Converges`・`LateActiveChild_StabledAwaitsParentRemoval_Converges`・`DisposeDuringDrain_DirectorClosed`、`SubtreeDrainTests`、`SceneFailureReclaimTests`。
- **止まれる完了点:** file の分割だけでも止まれる。ただしそれは中間点で、program の構造の目標（§13 の条件 5）の達成には数えない。query の方は、閉じ始めに関わる部分を 5c と一緒に設計し、残りは 5c の結果を見て要否を判断し直す。

**5e 個体の手順（B）**

- **消す物:** 段を進める所が 2 つの class に分かれている事（§1.3）。`LoadUnitySceneCore` が 4 つの境界を跨ぐ事（§5.1）。`_uiCommon` の具象への依存 2 か所。
- **別の合否で扱う物:** `WaitService` の token で取り消した待ち手が、service の公開か終わりまで列に残る事（`SceneLifetime.cs:431-469`。SS-2 の 6 の後半）。待ち手の列は `SceneInstance` が持つので（`SceneLifetime.cs:449`）、正規の持ち主が B とは限らない。持ち主は A1 で決める。構造の移動（段と巻き戻しを型に置く事）と、残留の改善には、別々に合否を付ける。
- **正規の持ち主:** B（1 個体の `SceneState`、進めた段、取消の token。program §6）。
- **禁止する依存:** B は他の個体・木・群・台帳を知らない（`_currentScenes`・`SceneGroup`・`SubtreeDrain` を参照しない）。
- **足さない責務:** 通知を「実際の遷移の後に 1 回」へ揃えない。締切の後の取消の掃除（SS-2 の 7）を入れない。どちらも振る舞いの変更である（§6.5 の 1・2）。ViewIn・ViewOut の位置を変えない（program §8）。
- **test:** `SceneLifecycleManagerTests`、`SceneEventIdentityTests.Events_CarryInstance_SequenceMonotonic`、`SceneOperationBoundaryTests.DisposeFromStateEvents_StopsFurtherWork`・`DisposeDuringHooks_BlocksFurtherTransitions`、`SceneBoundChildTests` の `WaitService` の 3 本。取り消した待ち手が列に残らない事を言明する test が在るかは見ていない〔未確認〕。
- **止まれる完了点:** この候補は広い。A1 で「段の列を型にする」と「巻き戻しを同じ型へ移す」に割れる。

**5f 旧い入口**

- **消す物:** 裁定による。消す案は、`Loading.cs:45-519`、`Unloading.cs:62` からの梯子、`Operations.cs` のうち `ISceneOperations` の実装（`Closed`・`BeginAdd`・`BeginUnload`・`Shareable`。`Operations.cs:22-92`）、§1.6 の旧い入口のための印 5 個、別名 `PendingUnload`、旧い終わり（`_legacyEnd` 等）を削除する。`Operations.cs:129-193` は消さない。照合の helper（`IsCurrent`・`IsCurrentOrThrowIfClosed`・`IsLeaving`・`ThrowIfClosed`）と保持型（`UnloadClaim`・`LoadFlight`）で、新しい入口と撤去の flow も使うので、A に残す。`Operations.cs:94-127` の test の読み口は、読む test の移し先と一緒に決める。残す案は、同じ物を個体の印から外し、新しい入口を呼ぶ薄い adapter にする。その場合は、旧い Add が何を待つか（§3.3 の「開始の方法」）を先に固定する。
- **正規の持ち主:** 残す案では adapter。個体の印を持たない。
- **禁止する依存:** 裁定の前に、旧い入口のための state を新しく作らない。adapter から個体の印を直接書かない。
- **足さない責務:** 「どちらの結論でも要る作業」を先取りしない。呼び手を 0 に出来るなら、削除の方が小さい。
- **今の呼び手（base の値）:** 下の表。SS-3 が SampleGame の側を変えるので、裁定の時に取り直す。
- **test:** `SceneLegacyCompatTests`、`SceneOperationTests`、`SceneOperationBoundaryTests`。消す案では、これらが言明している契約のうち、残す物の一覧を先に作る。
- **止まれる完了点:** 裁定と取り直しの後に決める。廃止の裁定なら、旧い入口だけの部分の削除を 5c の前に行う（§6.1 の 2）。

| 文字列 | `OneStarMaker/Scripts` | `OneStarMaker/Tests` | `unity/Assets/OneStarMaker/` の外 |
|---|---|---|---|
| `.AddScene(` | 9 | 195 | 30（test でない file は `SessionSeasonController.cs` 2、`SessionCellCompanionLoadDriver.cs` 1、`SampleGameUnitPlayProbe.cs` 1） |
| `.UnloadScene(` | 2 | 72 | 23（test でない file は `SessionSeasonController.cs` 3、`SessionCellCompanionLoadDriver.cs` 1） |
| `BeginAdd(` | 6 | 39 | 8（test でない file は `DistanceSceneOperations.cs` 1） |
| `BeginUnload(` | 3 | 27 | 0 |

数は `unity/Assets` の `.cs` での文字列の一致の行数で、定義と comment を含む。型は解決していないので、同じ名前の別の member を含みうる。

**5g 調停（A）の仕上げと観測（E）**

- **消す物:** 判定表の定数の入力（§2.7）。テレメトリの包みの重複（program §6）。
- **正規の持ち主:** A（台帳・印・合流・閉鎖）と E（状態を変えない）。
- **禁止する依存:** E は書かない（個体の印と台帳への代入を持たない）。A は hook と Unity の I/O を直接呼ばない。
- **足さない責務:** `GroupRootOf` の上限を単独で外さない（§6.5 の 5）。観測の名前と stage を変えない。
- **test:** `SceneDemandPolicyTests`。`osm.scenes` の出力を言明する test は特定していない〔未確認〕。
- **止まれる完了点:** program §13 の完了条件 5 を言えるのは、ここまで終わった時である。途中で止めた場合は、条件 5 は未達と書く。

### 6.4 program の項目との対応

program が SS-5 に置いた物と、SS-5 へ送られた入力の行き先である。「裁定」は §6.5 の項を指す。

| program の項目 | 行き先 |
|---|---|
| §9 SS-5 変える所: 内部を §6 の境界へ | 5b（C）、5e（B）、5g（A・E） |
| §9 SS-5 変える所: 終端処理・回収・合流の型の重複を畳む | 5a（終端）、5d（所有と合流の問い）。畳むのは §3.2 の別名と導出の値、§4.5 の 1・2 に限る |
| §9 SS-5 変える所: 状態遷移の所有を 1 か所にする（§6） | 5e（進める決定と通知の発行）。「通知は実際の遷移の後に 1 回」は裁定 1 |
| §9 SS-5 変える所: `UICommon` を port に（§8 UISystem） | 5e（B の port） |
| §9 SS-5 変える所: Unity の I/O の差し替えを C へ | 5b |
| §9 SS-5 受け入れ: 公開の契約と観測の出力が変わらない（§13 の 6） | 全部の候補の共通の条件 |
| §9 SS-5 受け入れ: 個体の印の書き手が境界ごとに 1 つ（§13 の 5） | 5a・5c・5d・5e・5g。見方は §6.6 |
| §9 SS-5 受け入れ: `AddSceneCore` に当たる所が 1 つの変わる理由だけを持つ | 5e と 5f。base に `AddSceneCore` という関数は無い（名前は `Director.cs:334` の comment に残る）。今それに当たるのは、世代の生成の手順（`Loading.cs:568` の `RunGenerationCore`）、`LoadUnitySceneCore`（`Loading.cs:1441-1562`）、旧い入口の後処理（`Loading.cs:324` の `RunLegacyPostProcess`）である〔推論〕。遷移の起動を外すのは SS-4 |
| §9 SS-5 分割の検討（A1 で B・C と A・E） | この節の全体が入力 |
| SS-1 から: teardown policy | 5a。範囲は §4.5 の 3 点に限る |
| SS-2 の 1: `GroupRootOf` の 32 段の上限と、定義の循環の検査 | 5g で 2 つを一緒に扱う。外すかどうかは裁定 5 |
| SS-2 の 2: `TreeClosure.cs` の分割 | 5d |
| SS-2 の 3: Ready の手順で撤去を決めた個体の順 | 5c。印の集約と query 化だけでは解決しない（順は変わらない。§6.3 の 5c）。部分木を確定する時点と外部へ知らせる時点を分けて決める。観測が変わるなら裁定 7 |
| SS-2 の 4: 名前で解決した親の受理の時点の判定 | 5d（結ぶ判定） |
| SS-2 の 5: `NecessaryAlways` の子の解放の失敗が親の再 Add を止める | 見送る。裁定 4 |
| SS-2 の 6 前半: 撤去の policy を 1 か所の部品へ | 5a |
| SS-2 の 6 後半: `WaitService` の取り消した待ち手の残留 | 5e の A1 で持ち主を決める（待ち手の列は `SceneInstance` が持つ）。構造の移動とは別の合否 |
| SS-2 の 7: 締切の後でも Unity のロードの直後で取消の掃除へ入る | 5e に含めない。裁定 2 |
| SS-2 が SS-3 へ送った入力 2・§10 の 4: 旧い member の最後の扱い | 5f の前提。裁定 6 |
| §8 Content の要求時解決: C の中に閉じる。記録の読み口を interface へ | 5b |
| §8 起動: 公開の constructor と起動の順は SS-5 まで変えない | 5g。変えるかどうかは 5g の A1 で決める |
| §8 Telemetry: E へ寄せる時に名前と stage を変えない | 5g |

### 6.5 振る舞いか契約を変える課題

次の 7 つは、構造の整理ではない。どの候補にも黙って含めない。採るなら、owner の裁定と、既存の test とは別の受け入れ条件が要る。各項に調査者の今の立場を書く。

1. **通知を実際の遷移の後に 1 回に揃える**（§2.5 と program §6）。SS-5 の中では今の順を保つべきである。揃えると観測の出力が変わり、揃えて得をする読み手を見つけていない〔未確認: 通知の購読者と `osm.scenes` の読み手は読んでいない〕。保つ場合、program §6 のこの 1 文と code は一致しないまま残る。揃えるスライスを足すか、この 1 文を SS-5 の完了の外に置くと program に書くか、どちらかが決まるまで SS-5 を完了とは言えない。
2. **締切の後でも Unity のロードの直後で取消の掃除へ入る**（SS-2 の 7）。5e に含めず、5e の後に単独で判断すべきである。`SceneState` の遷移の意味が変わる。これも、採否が決まるまで SS-5 の残りとして残る。
3. **§4.4 の 3 の窓を、新旧の入口で揃える。** 新しい入口の規則（Ready の後に外す）へ揃えるべきである。program §4.2 の表と §10 の 1 は、個体の副作用が入口に依らない事を求めている。ただし同じ表は、旧い呼び手から見て変わる事を 3 つと数えていて、この窓はその中に無い。program がこの窓を見落としたのか、意図して残したのかは、program からも code からも決まらない〔未確認〕。旧い入口を消す裁定になれば、この項は無くなる。
4. **隔離と回復の範囲**（SS-2 の 5）。SS-5 では変えない。program が「使う利用者が現れた時の後続」としている。
5. **`GroupRootOf` の 32 段の上限**（SS-2 の 1）。外すなら、定義の循環の検査と同じスライスにする。上限だけを外さない。
6. **旧い member の存廃**（program §10 の 4）。SS-3 と SS-4 の後の呼び手の数で決めるべきで、今は決めない。base では、Framework の外の test でない呼び手は 4 file である（§6.3 の表）。
7. **需要 0 の予約を消費する時の、部分木を確定する時点と、外部へ知らせる時点**（SS-2 の 3。program §9 SS-5）。今は、Ready の通知と継続の後に部分木を閉じ始める（§6.3 の 5c）。確定は Ready の通知の前、知らせるのは公開の後、に分けるべきである〔推論〕。program がこの入力に書いた向き（閉じ始めの区間の形に揃える）と同じである。ただし、通知の中から見える物が変わりうる。今は、根の Ready の通知の中では子に印が無い（`SceneTreeClosureTests.ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent` がそう言明している）。通知の中から Ready に達した子を Remove すると、子の原因は `Removed` に決まり、子は自分の撤去で外れる（`Instances.cs:1300-1317`）。確定を前へ動かすと、子はその時点で祖先に閉じられていて、原因は `ParentRemoved` か `Withdrawn` に決まっている（`TreeClosure.cs:371-373`。原因は 1 回だけ決まる）〔推論〕。通知の中からの Add・Remove の受理の結果、子の終わりの理由、根の撤去の完了の順を、今の順のまま characterization にしてから比べる（§6.7 の 9）。違うなら契約の変更で、採否は owner が決める。同じだと示せた時だけ、5c の構造の整理として扱える。program は、凍結条件の違反を示す順序は見つかっていないと書いている。本書も、今の順を違反とは言っていない。

### 6.6 合否の見方

- **既存の test が緑である事と、付録 A の検索の行が減った事は、必要であって十分ではない。** 意味の上で書き手が 1 つになった事も、構造が良くなった事も、それだけでは示せない。
- **各候補は §6.3 の 6 項で見る。** 消すと言った状態や決定が型から無くなったか。持ち主の操作の外から書けなくなったか。禁止した依存が無いか。足さないと言った責務を足していないか。
- **最後の形の判定。** B は他の個体と木を知らない。C は lifecycle を知らない。E は書かない。A は hook と Unity の I/O を直接呼ばない。
- setter を private にした事、partial の間で関数を動かした事だけでは合格にしない。
- 5c は、印の代入が 1 か所になった事だけでは合格にしない。§6.7 の 8 の形で、撤去の回数・待ち手ごとの結果・span の有無が保たれた事と、SS-2 の入力 3 の扱い（§6.5 の 7）が書かれている事を見る。
- 5d を file の分割だけで止めた時は、中間点と書く。program の構造の目標（§13 の条件 5）の達成に数えない。
- 5e の構造の移動と、`WaitService` の待ち手の残留の改善には、別々に合否を付ける。
- 5b は、派生の override が 0 になった事だけでは合格にしない（§6.3 の 5b の 2 つ）。
- §5.2 の再確認（await の後の `IsCurrent`・`IsEnded`・`ThrowIfClosed`）を減らした事を成果に数えない。減らすなら、その再確認が守っていた順序を言明する test を名指しする。
- 観測の出力（span の名前、stage、`osm.scenes` の項目、通知の順）を変えない。PR #285・#293・#302 の patch の再利用の点検も今までどおり行う。
- 候補を統合した事、やめた事も正当な結果である。

### 6.7 高リスクの窓と、既存の test

test の本文を読んだのは、ここに「読んだ」と書いた物だけである。ほかは名前で挙げている。実行はしていない。

| # | 窓 | 言明している既存の test | 不足 |
|---|---|---|---|
| 1 | 群の根が Active に着いてから Ready に達するまでの撤去（§4.4 の 3） | 旧い入口: `SceneDirectorFailedLoadCleanupTests.UnloadScene_DuringInitializing_RemovesScene_AndAllowsReAdd`（読んだ。ViewIn の最中の `UnloadScene` で撤去され、Add は正常に戻り、再 Add できる。Ready の有無は言明しない）。近い形: `SceneDemandTests.RemoveLoading_AfterPoNR_WaitsEnded`（読んだ。新しい入口、ロード中）、`SceneInstanceContractTests.NecessaryChildRemovedBeforeRootReady_WaitsForRoot` と `SceneLegacyCompatTests.LegacyUnloadNecessaryChildBeforeRootReady_WaitsForRoot`（根を待つ子の、新旧の対）。`OnStabled` の中から祖先を外す形は在る（`SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady` は読んだ。旧い入口。`SceneRemovalFailureTests.ReclaimAfterReleaseFailure_DoesNotRetry` は新しい入口）が、祖先に閉じられる別の窓である（§2.1） | **新しい入口で、Active かつ Ready の前の群の根そのものを Remove する test は、検索した範囲で見つからない。** 新旧を並べ、Ready の通知の有無・要求の結果・終わりの理由を言明する characterization の候補である。5c より前に要る |
| 2 | 終端の通知（`Removed`・`CancelCleanedUp`）からの同期の再入（§4.6） | `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload`（読んだ。取消・失敗・保留の 3 経路で、終端の通知から旧い入口の同名の Add と Unload を出す）、`Reentry_DoesNotAdoptOldTarget`（読んだ。`PreUnloading` の通知と `Ended` の継続から）、`SceneTreeClosureTests.SameNameNextGeneration_AfterRelease_RemoveDoesNotWait` | 新しい入口（`Add`・`Remove`）での同じ形、終端の通知の中の閉鎖、購読者が投げる形は、検索した範囲で見つからない。5a より前に、少なくとも投げる形を characterization にする。投げる形は 3 つに分ける: 購読の callback の中の例外（R3 が呼び手へ戻すかどうか。§4.6）、`OnNext` から実際に出る例外、`PublishEnd` 自身の例外（外側の `RemoveScene` の扱いを含む） |
| 3 | Ready の通知の中の再入 | `SceneInstanceContractTests.ReadyNotification_Reentry`（読んだ。取消・同名の Add・Remove・閉鎖の 4 形） | — |
| 4 | 閉じ始めの区間の再入 | `SceneTreeClosureTests.ClosingSubtree_SynchronousReentry_NoEarlyOrLostCompletion`（読んだ） | — |
| 5 | 隔離（解放の失敗） | `SceneRemovalFailureTests.ChildReleaseFailure_ParentEnds_ChildQuarantined`・`TargetReleaseFailure_EndsReleaseFailed`・`ReleaseSceneFailure_Quarantined`・`ReclaimAfterReleaseFailure_DoesNotRetry`・`AlreadyQuarantinedChild_ParentRemoveReportsIt`、`SceneFailureReclaimTests.RemovalReleaseFailure_NotReportedRemoved_SecondRemoveFailsFast`・`LegacyUnloadReleaseFailure_JoinedRemoveFails`、`SceneLegacyCompatTests.LeftoverAfterReleaseFailure_LegacyAddFails` | 新しい終わりと旧い `Ended` の差（§2.4）をどれが言明しているかは見ていない〔未確認〕 |
| 6 | 閉鎖 | `SceneOperationBoundaryTests.DisposeDuringAfterUnload_FailsLeader`（閉鎖の後に `Removed` が出ない言明を読んだ）・`DisposeFromStateEvents_StopsFurtherWork`、`SceneTreeClosureTests.DisposeDuringDrain_DirectorClosed`、`SceneInstanceContractTests.Dispose_InsideStabled_NoReady` | — |
| 7 | 回収の flow の終了の、印の消去（§4.5 の 6） | 名前からは特定していない〔未確認〕。近い名前は `SceneDirectorCancellationTests.PendingUnload_ClearedOnCancelCleanup` | 5a はこの消去に触らないので、5a の前提にはならない |
| 8 | Ready の後の撤去の開始の方法（§3.3 の「開始の方法」の 1〜4） | 1 の形: `SceneInstanceContractTests.ReadyNotification_Reentry`（読んだ。通知の中の `Scenes.Remove` で、要求は Ready、Remove は Ended まで待ち、通知の中で `PreUnloading` は出ない。span と旧い Add の待ちは言明しない）。旧い Add の待ち: `SceneLegacyCompatTests.PendingInstance_AfterTaskAndHideRunAfterRemovalStarts`（読んだ。ロード中の旧い Unload で保留を立てた個体で、旧い Add は撤去の Ended の後に戻る）。保留の stage: `SceneDirectorTelemetryTests.DeferredUnloadAndRepeat_AreSeparateRequests`（読んだ。旧い入口の `Deferred` と `AlreadyDeferred` が 1 回ずつ） | **2 の形（Ready の前の Remove と、通知の中の 2 回目の Remove）と、3 の形（根を待つ子での同じ組）は、検索した範囲で見つからない。** 1〜4 を並べ、撤去の回数・Remove と旧い Add の待ち手ごとの結果・SceneUnload の span の有無を言明する characterization の候補である。5c より前に要る |
| 9 | 需要 0 で撤去を決めた根の、Ready の通知の中の子の Add・Remove（§6.5 の 7） | `SceneTreeClosureTests.ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent`（読んだ。締切の後に取り下げた根の Ready の通知の中では、`NecessaryAlways` の子に閉じの印が無い事と、その子への `AddChild` と名前だけの `Add` が `ParentLeaving` で拒まれる事を言明する。**印が無い事の言明は、今の順そのものである**）。近い形: `SceneInstanceContractTests.ReadyNotification_Reentry`（読んだ。需要 0 で引き上げた個体への同名の Add が次の世代になる）、`SceneDemandTests.SoleWithdraw_AfterPoNR_ReadyThenRemoved` | 同じ通知の中から、その根の子を Remove する形は、検索した範囲で見つからない。子の終わりの理由と、根の撤去の完了の順を、今の順のまま言明する characterization の候補である。5c の A1 より前に要る |

### 6.8 program の依存との関係

1. **SS-5 を SS-2・SS-4 の後に置く依存（program §9）は変えない。** 5a が触る関数は、SS-3（Game の側と Streaming の backend）と SS-4（`Transitions.cs`、Add の手順からの遷移の起動、表示の引数）の「変える所」に入っていない〔推論〕。だから依存の上では 5a だけは前倒しできる。それでも前倒しを勧めない。急ぐ理由が見つからなかったからである。
2. **SS-4 の A1 が旧い Unload の表示（Hide が finally に無い件）を直す時に `UnloadSceneCore` を触る。** その diff が撤去を決める梯子に及ぶなら、5c・5f の入力として HANDOFF に残す。
3. スライスごとの行数と期間は見積もっていない。各候補の A1 で取り直す。

## 7. 確かめていない事

- Unity と test は実行していない。§2 の「表現できる状態」は、どれも実際に起こした物ではない。
- test の本文は、§6.7 に「読んだ」と書いた物だけを読んだ。ほかは名前だけである。「検索した範囲で見つからない」は、`unity/Assets/OneStarMaker/Tests/Scene/` の test の名前と、`StabledAction`・`Scenes.Remove(`・`SceneEventType.Removed`・`CancelCleanedUp`・`throw new` を含む行の前後を検索した結果で、無い事の証明ではない。
- §6.3 の呼び手の数は文字列の一致で、型を解決していない。
- R3 の source は読んでいない。package に在るのは DLL と README だけである。§4.6 の「購読の callback の中の例外」は、README の記述からの読みである。
- §3.3 の「開始の方法」の 1〜4 は、行を読んで辿った物で、実行していない。2 と 3 で方法が逆になる事が意図かどうかは、code からは決まらない。
- §6.7 の 8・9 の「見つからない」は、Ready の通知の handler から `Scenes.Remove(`・`UnloadScene(`・`AddChild(` を呼ぶ行の前後を検索した結果である。
- 同じ名前の再 Add に古い世代の content の記録が混ざらない事を言明する test が在るかは、見ていない（§6.3 の 5b）。
- §6.5 の 7 で、確定の時点を動かした時に観測がどう変わるかは、行からの推論である。動かした code は書いていない。
- 通知の購読者と `osm.scenes` の読み手は読んでいない（§6.5 の 1）。
- §2.7 の上限（32 段、4 巡）を越えた時を言明する test の有無は見ていない。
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
