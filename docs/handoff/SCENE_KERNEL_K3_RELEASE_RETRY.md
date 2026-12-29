# K3: 失敗した Scene の解放をやり直し、名前をもう一度使えるようにする

## 0. メタデータ

- type: `slice`
- status: `A`
- branch: `claude/scene-kernel-k3`（PR の base は `develop`）
- implementation base commit: `b2ab09f2`（`develop`。B の開始までに `develop` が進んだら、B の担当が取り込んで書き直す）
- implementation head commit: `未固定`
- A3 凍結記録: `未凍結`
- risk: `high`（公開 API、所有者・寿命、`AssetManagement` との境目を変える）
- owner: root（依頼者）
- created: 2026-12-29
- expires: 2027-03-31
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`、`13-resource-system.md`、`tools/SceneKernelOfflineTests/README.md`、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9
- Phase A snapshot: 不要（git の外の補助 file・期待値 file・script を使わない）
- Phase B result snapshot: 未生成
- evidence bundle: 未生成
- C' blind bundle: 未生成
- 引継ぎ票:
  - 次の Phase・役割: Phase A の外部計画レビューと、owner の凍結の判断。凍結の後は Phase B（実装）。
  - 引き継ぐ commit: この票を含む commit。SHA は PR の状態ブロックで渡す。
  - B の担当が読む範囲: この HANDOFF の §0〜§5。経緯が要る時だけ [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9。
  - 必要な権限: Unity Editor の batch の起動、CI。
  - 停止規則: §2.6 と §4 の「Phase A へ戻す条件」。

## 1. 目的と対象外

- 目的: Unity の Scene か、Scene が持つ asset の解放に失敗すると、今はその名前が Director を閉じるまで使えない。これを無くす。失敗した解放をやり直せるようにし、実体が本当に消えた時にだけ、同じ名前をもう一度使えるようにする。実体が残っているかどうかは、実体を持つ側が答える。
- 利用者: Scene を出し入れするゲームの code（例: 季節の切替）。解放の失敗を受けた後にやり直しを頼み、成功すれば同じ名前の Scene をまた出せる。画面を操作する人は、解放の失敗が 1 回起きただけで、季節の切替が最後まで止まったままにならない。
- 対象外:
  - 自動のやり直し、回数・間隔・timer、隔離の一覧を出す画面や command。
  - 一様な入れ子の撤去の順、論理の終わりだけを待つ Remove、遅らせた解放、予算で持つ形（K4）。
  - 画面の遷移（`Transitions`）の中のやり直し。遷移は今と同じく `RemoveFrom` の失敗で終わる。Game は `RetryRelease(外した個体)` の後に、`Switch(null, 行き先)` で進める。
  - 戻らない unload・hook（打ち切りの timeout を持たない、今の契約のまま）。
  - 見限りの公開面、閉鎖の後に戻ったロードの台帳への登録（O12f）。
  - Scene に属さない asset（`Manual`・`App`・`Bind`）の解放の失敗。Content Directory の asset の返却の失敗（今も session が控え、directory を閉じる時に返し直す。Scene の失敗にはならない）。
- 現況（`b2ab09f2` の code を読んで確かめた。行は概数）:
  - 解放の失敗は、中核の枠（`KernelNameSlots` の `Quarantined`）、写しの `_quarantined`（例外の控え）、`SceneKernelHost._leftBehind`（破棄していない `SceneBase`）、`AssetRegistry` の `IsUnloaded` の 4 か所に分かれて残る。隔離を解く code は無い。
  - **成功と偽る経路が在る。** Unity の `SceneManager.UnloadSceneAsync` は、始められない時に例外でなく null を返す。`SceneDirector.UnityScenes.cs` の直接の経路は null を成功として扱う。Addressables（2.11.2）の `UnloadSceneOp` も、null を成功として完了し、ロードの handle を返してしまう。どちらも、Scene が残ったまま名前が空く。ほかに、`isLoaded` が偽なら「もう消えた」と見なして何もせず成功する早期の戻りが、Addressables・Content Directory・直接・Editor の複製の 4 経路に在る。
  - **やり直せない経路が 1 つ在る。** `AssetManagement.ReleaseScene` は、台帳から全部外した後で 1 つずつ返す。途中で投げると、残りの asset は台帳から消え、返す手段が無い。もう一度呼ぶと、何もせず成功する。
  - 季節の切替（`SessionSeasonController.TearDownActiveBranchAsync`）は、失敗の後の要求のたびに、終わった個体の `Remove` を待ち直す。同じ個体の `Remove` は同じ失敗を返し続けるので、セッションの終わりまで切り替わらない。**ただし、今の製品で季節を切り替える操作は無い。** `RequestSeasonAsync` を呼ぶ製品の code は、初回の Spring だけである（ほかは test）。画面を操作する人への効果は、切替の操作が付いた時に出る。
- 始める前の測定（研究 §11.4 の K3 の条件。2026-12-29、Unity 6000.6.9f1、Editor の batch の Play、使い捨ての project、各 1 回）:
  - 残っている Scene が 1 つだけの時、`UnloadSceneAsync` は null を返し、Scene は 2 frame 後も load されたままだった。別の Scene を読んだ後にもう一度呼ぶと、始まって消えた。つまり **null は実際に起き、後のやり直しで直る。**
  - ロードの途中の Scene と、unload が走っている Scene への 2 回目も null だった。どちらも `isLoaded` は偽で、`IsValid()` は真だった。消えた後は `IsValid()` も偽。つまり **`isLoaded` が偽でも、消えたとは言えない。**
  - 同じ名前の 3 世代を順に読んで外すと、`OnDestroy` → 完了の順で、世代ごとに別の handle になり、完了の時点で旧い handle は無効だった。
  - 測っていない物: Addressables と Content Directory を通した同じ事、Player、Scene 所有の asset を実際の backend で返す順。Addressables は AC3、Content Directory は既存の統合 test（§5）が確かめる。設計は、これらの結果で変わらない（どの経路でも、消えた事を確かめてから名前を空ける）。
- UC ごとの利用者の入力:

  | UC | 利用者が渡す物（いつ） | 機械が決める物 |
  |---|---|---|
  | 失敗した解放をやり直す | 個体（`Remove` した個体。実行時）、待ちの取消（任意） | やり直す個体（部分木で失敗した全部）、始める段、順、名前を空ける時 |
  | 季節を切り替える | 今と同じ（季節の名前） | 旧い季節の解放が失敗していれば、切替の要求 1 回につき 1 回やり直す |

  入力の正当化: 個体は、失敗の結果（`SceneReleaseFailedException.Failed`）が既に渡している。段・回数・強制の指定は渡させない（正しい値を利用者が知りえない）。

## 2. 意思決定と受け入れ境界

### 2.1 答える問いと最低条件

- **このスライスが答える問い:** 失敗した解放をやり直して名前を空けても、「同じ名前の実体は 1 つ」と「決着した結果は変わらない」が保たれるか。

**不変条件（起きてはいけない事）**

| # | 主張 | 崩しうる経路（読んで確かめた物と、未確認） |
|---|---|---|
| I1 | 実体（Unity の Scene）が残っている間、その名前は空かない | 上の null の 2 経路。`isLoaded` だけの判定。やり直しの時に Addressables の handle が既に無効で、`CanUnloadViaAddressables` が偽になり、何もせず成功する経路 |
| I2 | Scene 所有の asset は、返し終わるまで台帳から消えず、1 つの取得を 2 回返さない。`ReleaseAll` は、返せない物が在っても最後まで進む | `ReleaseSceneOwned` が先に外す。resident cache の `Store` は、渡した物を入れた後の追い出しで、別の asset の返却が投げる。`ReleaseAll` の loop は例外を捕らえないので、残した物がまた投げると、以後の終了処理が飛ぶ |
| I3 | やり直しが終わるまで、同じ名前の Add は拒否される。やり直しは、次の世代の実体・asset・View に作用しない | 解放も asset の返却も名前で引く。名前を先に空けると、次の世代の物を返す |
| I4 | 決着した結果は変わらない。終わった個体の `Remove` の失敗、`WhenEnded` の `ReleaseFailed`、要求の結果、出した通知 | やり直しの成功を、終わった個体へ書き戻す実装 |
| I5 | やり直しの順が守られる。Scene の unload → asset の返却 → `SceneBase` の破棄 → 名前が空く。済んだ段を 2 回行わない。失敗した個体の子孫が全部終わる前には始めない | 親の unload は、子の終わりより先に失敗しうる。その時点でやり直すと、子が残るうちに親の asset を返す。やり直しの途中で失敗した段が進む（unload は済み、返却で失敗） |
| I6 | 閉鎖の後、やり直しは新しい段を始めない。`SceneBase` は 1 回だけ破棄される。名前も空けない。待ち手は、`Dispose` が戻る前に決着する | やり直しの unload が走っている間の `Dispose`（unload は戻らないかもしれない）。返却・破棄の中からの閉鎖 |
| I7 | 同じ個体の片付けは、同時に 1 本しか走らない | 2 つの呼び手、親を渡した物と子を渡した物、`Remove` の失敗の継続の中からの呼び出し |
| I8 | やり直しを頼まない限り、寿命の規則・観測の行と span・撤去の順は今と同じ | 中核へ入力を足す事で、既存の規則の順が変わる |

- 探索した境界: `SceneSystem/`（中核・Host・Director）、`AssetManagement/`、Content Directory の backend と session、Editor の複製の Scene、Addressables package の `UnloadSceneOp` と `OnSceneUnloaded`、`SceneReleaseFailedException` を読む全部の code。
- 未確認: 製品で null が起きる頻度。Addressables が handle を返した後に残った Scene が、参照していた asset を失って見えるか（隔離中の Scene で、直そうとしている状態なので、見え方は保証しない）。Addressables の asset の返却が途中で投げた時に、返し直せるか（`AsyncOperationBase.DecrementReferenceCount` は、参照数を 0 にした後の破棄が投げると、次の返却を必ず例外にする。この型の失敗は、やり直しても直らず、名前は今と同じく閉鎖まで空かない）。外部の独自 backend。

**成立条件（起きなければならない事）**

- E1: Scene の unload の失敗の原因が消えた後にやり直すと、実体が消え、同じ名前の Add が Ready になる。必須の子の失敗で作れなくなっていた親の名前も、作れるようになる。生きている祖先を後で外すと、正常に外れる。
- E2: 季節の切替が、解放の失敗の後の要求で先へ進む。
- E3: 失敗の控えと、残った `SceneBase` の持ち主が 1 つになる。やり直しが成功した個体は、内部の一覧と診断のどこにも残らない。
- E4: `05-scene.md` と `13-resource-system.md` が、新しい契約を書いている。

### 2.2 変わる契約

| 場所 | 今 | K3 の後 |
|---|---|---|
| `IScenes` | やり直す手段が無い | `UniTask<bool> RetryRelease(ISceneInstance scene, CancellationToken ct = default)` を足す |
| 隔離 | Director の閉鎖まで続く | やり直しが成功した時か、閉鎖で終わる |
| `OnAfterUnLoaded` | 解放に失敗した個体では呼ばれない | 変えない。やり直しでも呼ばない（D4） |
| 失敗した個体の祖先の `Remove` | 部分木に失敗が在れば、いつ外しても失敗 | 外す前に、やり直しが成功していれば正常に終わる。終わった祖先の結果は変わらない |
| 始められなかった unload（null） | 直接の経路と Addressables では成功 | 失敗（隔離される） |
| `ReleaseScene` | 途中で投げると残りが失われる | 残りも全部返そうとし、返せなかった物だけを持ち続けて投げる。次の呼び出しは、その残りだけを返す |

**`RetryRelease` の約束**

- 対象は、**呼んだ時点で**、渡した個体とその子孫のうち解放に失敗して残っている全部。深い個体から順に、1 つずつ行う。途中の失敗で止めず、残りも試す。渡した個体が生きていてもよい（季節を残したまま、失敗したセルだけをやり直せる）。
- 実体が後から自然に消えても、名前は自動では空かない。やり直しを呼べば、済んだ物として真になる。ほかの Scene も使っている asset は、この Scene の取得を返せば済みで、名前を塞がない。
- 失敗した段から続ける。unload の失敗なら unload から、asset の返却の失敗なら返却から。前に済んだ段は行わない。呼んだ中では始めず、次の frame から始める。
- 真 = 対象が全部片付いた（対象が初めから無い時も真で、待たない。撤去の途中でまだ失敗していない物は対象でない。`Remove` の失敗を受けてから呼ぶ）。偽 = まだ残っている、または Director が閉じた。失敗の例外は Director が試みごとに 1 回ログし、以後の同じ名前の Add の `CleanupFailure` は最後の例外になる。例外を結果で投げない（待たない呼び手に未観測例外を出さない、という `IScenes` の約束を守る）。
- 失敗した個体がまだ終わっていなければ（子の終わりを待っている）、終わるのを待ってから始める。走っているやり直しが在る個体は、その結果を受ける。
- `ct` は待ちをやめるだけで（`OperationCanceledException`）、始めたやり直しは続く。戻り値は 1 回だけ待つ。
- 引数の誤り（null、この Director が作っていない個体）は同期の `ArgumentException`。main thread で呼ぶ。
- 閉鎖では、残った `SceneBase` の破棄の後、`Dispose` が戻る前に偽で決着する。走っている unload の戻りは待たない。
- 回復した後も、終わった旧い個体を親に指す `AddChild` は `Rejected(ReleaseFailed)` のまま（終わった個体の結果は変わらない）。
- hook の中で待てるかは、同じ個体の `Remove` と同じ（自分か祖先の終わりを hook の中で待つと止まる）。

### 2.3 担当が決めた事

| # | 決定 | 理由 |
|---|---|---|
| D1 | 名前の枠を丸ごと移さず、**物理の部分だけ**を中核の外へ出す。中核に残すのは、同じ名前の待ちの列・排他・「隔離中」の印。外へ出すのは、失敗の控え、残った `SceneBase`、やり直し | 研究 §11.4 は枠の移動と書くが、K1 で、列の順は祖先から見た順で決まる物（寿命の判断）と分かった。列ごと移すと、`AssetManagement` が個体の親子を知る事になり、総当たりの検査からも外れる。理想の「実体が残っているかは実体を持つ側が答える」は、物理の部分だけで満たせる。排他を移す理由になる使い方（遅らせた解放、予算）は K4 で、今は利用者が居ない |
| D2 | 新しい内部の型 `SceneReleaseHolds`（`KernelHost/`）を、失敗した解放の唯一の持ち主にする。1 件 = 個体（`SceneNode`）・次に行う段・最後の例外・走っているやり直し。`SceneProjection._quarantined` と `SceneKernelHost._leftBehind` を消し、ここへ移す。成功したら、名前を空けるのと同じ区間で、`SceneProjection._scopes` から（同じ node なら）外し、**まだ終わっていない祖先**の `ReleaseFailures` からその個体を外す | 同じ事実を 2 か所に置かない。閉鎖を除けば、`_leftBehind` に入るのは解放に失敗した個体だけである（`SceneKernel.End`。A2 の 2 人が確かめた）。`_scopes` は解放の失敗では外れないので、外さないと診断と `GetContentLoadRecord` が消えた Scene を答え続ける。祖先の一覧を直さないと、回復した後の画面の切替が失敗する |
| D3 | やり直しは、`SceneStageRunner.Run` を `PhysicalUnload`（要る時だけ）→ `ScopeRelease` の順に呼ぶ。別の片付けの手順を書かない。各段の後に main thread へ戻し、閉鎖を見る（今は `SceneKernelHost.RunStage` がしている）。`ScopeRelease` の「最後の段の観測を閉じる」は、個体が終わっていれば行わない | 普通の撤去と同じ code が動く。最後の行を抑えないと、返却の失敗のやり直しで、隔離の間の時間を含む `ScenePhase` の行が、個体の終わりの後に出る |
| D4 | やり直しでは `OnAfterUnLoaded` を呼ばない。今の契約（解放に失敗した個体は、残りの片付けの hook を行わない）のまま。`SceneBase.Dispose` は呼ぶ | 失敗した個体を残して、親は最後まで片付く。後から子の hook を呼ぶと、破棄済みの親の参照と asset に触れ、`05-scene.md` §5.8 の約束（子の片付けの hook は親の物を使ってよい）を破る。代価: Game が `OnAfterUnLoaded` でだけ返す物（例: `PlayerScene` の追従 camera）は、今と同じく返らない。必ず返したい物は `Dispose(bool)` に置く、と文書に書く |
| D5 | 中核へ入力を 1 つ足す: `SceneKernel.Reopen(int name)`。隔離中で、持ち主が居ない時だけ、空きに戻して真を返す。閉鎖の後と、それ以外の状態では何もしない。field を足さない | 隔離された時に、列で待っていた個体は全部閉じるので、戻した時に起こす相手は居ない。field が増えないので、既存の探索の状態は変わらない |
| D6 | Unity の Scene の unload と「消えたか」の判定を、内部の 1 つの関数 `UnitySceneUnload.RunAsync(Scene)`（`AssetManagement/Internal/`）に置く。`IsValid()` が偽なら済み。`UnloadSceneAsync` が null なら例外。完了の後も `IsValid()` が真なら例外。直接の経路・Content Directory・Editor の複製はこれを呼び、`isLoaded` による早期の戻りを消す。直接の経路は、今と同じく名前で引いた `Scene` を渡す | 判定が経路ごとにずれていたのが、成功と偽る原因である。測定のとおり `isLoaded` でなく `IsValid()` で見る |
| D7 | Addressables は、ロードの時に `Scene` を控え、下の表で決める。どの道でも、最後に控えた `Scene` の `IsValid()` が真なら失敗 | 普通の経路（handle と依存の参照数）を変えない。Addressables は null でも handle を返すので、やり直しでは handle を使えない |
| D8 | `ReleaseScene` は、返せなかった backend の asset を、その名前の下の一覧に残す。失敗は、`AssetManagement` の返却の関数（cache の追い出しもこれを通す）の中で捕らえて控える。`Store` の外で捕らえない（どの asset が投げたか分からず、cache に入った物を一覧にも持ってしまう）。返却中の物は、呼ぶ前に一覧から外し、失敗したら戻す。戻す前に `ReleaseAll` が走っていたら戻さない。残った物のやり直しは、cache へ入れず backend へ直接返す。`ReleaseAll` は、残りを最後に 1 件ずつ捕らえてログし、一覧を空にして、投げない | I2。`IAssetManagement` の形を変えない（実装している test の偽物が在る） |
| D9 | `RetryRelease` は個体で受ける。名前では受けない | 旧い個体を持つ呼び手が、同じ名前の後の世代の失敗に触れない |
| D10 | 季節の切替は、`Remove` が `SceneReleaseFailedException` なら `RetryRelease(旧い季節)` を 1 回呼び、真なら外れた物として進み、偽なら元の例外を投げる。待ちには、`Remove` と同じ token（呼び手・停止・閉鎖を束ねた物）と、同じ閉鎖の変換を使う | 要求 1 回につき 1 回なので、回数や間隔の設定が要らない。もう一度切り替えれば、もう一度試す。token を束ねないと、停止の後に `_branchBusy` が残る |
| D11 | `k2a-wide`（33 件、約 3 時間）は流さない | 中核の差分が D5 の追加（独立の method）だけなら、入力 `Reopen` を使わない探索の道は同じである。A2 が、使わない `Reopen` を足した copy で 6 件を流し、所要のほかは全部一致した。AC1 が CI の群の全部で確かめる。既存の規則に手を入れる必要が出たら、§4 により Phase A へ戻る |

**D7 の表（Addressables）**

| handle | 控えた `Scene` の `IsValid()` | する事 |
|---|---|---|
| 有効 | 真で、load 済み | 今のまま handle で unload し、完了の後に `IsValid()` を見る |
| 有効 | 真で、load 済みでない（ロードか unload の途中） | `UnitySceneUnload`。始められなければ失敗 |
| 無効 | 真 | `UnitySceneUnload` |
| どちらでも | 偽 | 済み |

- asmdef の参照、`SceneState` の値、観測の行・span・stage の名前の追加は `なし`。

**未決事項（owner の判断が要る物）**

- **U1: 公開の `RetryRelease` と、季節の切替の変更を、このスライスに入れるか。** [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) の「`NecessaryAlways` の子の解放の失敗が、親の名前の再 Add を止める」の項は、解放の失敗からの回復を「使う利用者が現れた時の後続」としている。今の製品には季節を切り替える操作が無いので、すぐに困る人は居ない。推奨: 入れる。null を失敗に直すと、今は見逃している失敗が隔離に変わる。直す手段を同じスライスで出さないと、名前が塞がる場面が増えるだけになる。季節の切替は、失敗の後に同じ個体を待ち直す唯一の code で、変更は 10 行ほどである。入れない時は、D9・D10・AC11 と公開の約束を外し、内部の口と AC1〜AC10 だけにする。

### 2.4 受け入れ条件

test の置き場所は、断りが無ければ `unity/Assets/OneStarMaker/Tests/Scene/`。新しい test の完全名は B が §6 に表で残し、判定 C は、その全部が XML に在って `Passed` である事を見る。

| # | 条件 | 守る物 | 確かめ方 |
|---|---|---|---|
| AC1 | `Reopen` を使わない既存の群（CI の 8 群）で、件の名前の一覧が base と同じで、全部 `PASS`。状態数・遷移数・hash（`effects=`）の行を持つ件は、その値も base と一致する（`seconds=` は除く）。`Kernel/` の差分が、独立の method `Reopen` の追加と comment だけである | I8 | .NET。base（`b2ab09f2` の CI の run 52431821408）と head の群の出力の比較、差分の目視 |
| AC2 | 新しい群 `k3` が、`Reopen` を任意の時に入れた総当たりで `PASS`。入れる点には、効果を渡している途中（`InstanceEnded`・`RemovalSettled`・`RequestSettled`）を含む。木は、1 個体、親と必須の子、親と必要時の子、同じ名前の次の世代が待つ形の 4 つ以上。見る事: (a) 隔離から `Reopen` までの間、枠を取る個体が無い。(b) `Reopen` の後の Add は Ready に達しうる。必須の子なら親の名前も。(c) 持ち主が残る間・隔離でない時・閉鎖の後の `Reopen` は偽で、状態を変えない。(d) 決着済みの結果が変わらない | I1・I3・I4、E1 | .NET |
| AC3 | **本物の Unity の Scene で確かめる。** (a) 直接の経路: 残りが 1 つだけの Scene を外すと `Remove` が失敗し、Scene は残り、同じ名前の Add は `Rejected(ReleaseFailed)`。別の Scene を読んでから `RetryRelease` すると真で、Scene は無効になる。(b) Addressables の経路: `AssetManagement` で (a) と同じ事。1 回目の失敗の後の 2 回目の `UnloadSceneAsync` で消える。(c) Addressables の**普通の**出し入れ（Scene が 2 つ以上）を、同じ名前で 3 世代。どれも失敗にならない。(d) 直接の経路で、(a) の後に同じ名前を 3 世代。(c)・(d) は、各世代の Ready の時に同名の Scene が有効で前の世代と別の handle であり、完了の時に旧い `Scene` が無効である | I1、E1 | `EnterPlayMode` を使う Editor の test（`OneStarMaker.Tests.Editor`）。Play の開始の時に、残っている Scene の数を言明する（SampleGame の起動を止める。前例は `ContentUnitCases`） |
| AC4 | asset 3 つの Scene で 2 つ目の返却だけが 1 回投げる。`ReleaseScene` は投げ、1 つ目と 3 つ目は 1 回ずつ返っている。もう一度呼ぶと 2 つ目だけを返して成功し、3 回目は何も返さない。cache の追い出しで別の asset が投げる形と、同じ key の古い物の返却が投げる形でも、渡した物は cache か一覧のどちらか 1 か所にだけ在る。どの形でも、`ReleaseAll` の後まで数えて、成功した返却は取得ごとに 1 回。残りがまた投げても、`ReleaseAll` は投げず、ほかは全部返り、一覧は空。返却の中から `ReleaseAll` に再入しても同じ | I2 | `AssetReleaseTests`・`AssetManagementCacheTests` に足す |
| AC5 | unload が 1 回だけ失敗した個体のやり直しで、記録の順が unload → 返却 → 破棄 → Add の受理で、それぞれ 1 回、`OnAfterUnLoaded` は 0 回。各段を止めている間の同じ名前の Add は `Rejected(ReleaseFailed)`。返却が失敗した個体のやり直しは、unload を呼ばない。親が正常に終わり、親の次の世代が Ready の時に子をやり直しても同じで、次の世代の親の asset と `SceneBase` に触れない | I3・I5 | 新しい class `SceneReleaseRetryTests` |
| AC6 | 1 回目は unload の失敗、やり直しでは unload が済んで返却が失敗、その次で成功する列で、unload は合計 2 回、返却は 2 回、破棄は 1 回。失敗の間は偽で、Add の `CleanupFailure` は最後の例外。ログは試みごとに 1 回 | I1・I5 | 同上 |
| AC7 | unload を止めて同じ個体で 2 か所から呼ぶと、unload は 1 回で、2 つとも同じ値を受ける。親と、その失敗した子を別々に渡しても同じ。片方の `ct` を取り消すと、その待ちだけが終わる。`Remove` の失敗の継続の中から呼んでも同じ | I7 | 同上 |
| AC8 | やり直しの unload の途中、失敗した個体の終わりを待っている間、返却・破棄の中のそれぞれで Director を閉じる。**止めた unload を開けないまま**、`Dispose` が戻る前に結果は偽で決着している。その後に unload を開けても、`ReleaseScene` は 0 回、`SceneBase` の破棄は合計 1 回。閉鎖の後の呼び出しは、I/O を始めず偽。やり直しをしない失敗の個体も、閉鎖で 1 回破棄される | I6 | 同上 |
| AC9 | やり直しが成功した後も、旧い個体と、終わっていた祖先の `Remove` は同じ `SceneReleaseFailedException`、`WhenEnded` は `ReleaseFailed`、要求の結果も同じ。`Removed` の通知と、新しい観測の行・span が出ない（unload の失敗と返却の失敗の両方、水準は Verbose） | I4・I8 | 同上 |
| AC10 | 親・子・孫のうち子と孫が失敗した木で、親を渡すと、孫 → 子の順に試す。孫がまた失敗しても子を試し、偽。次の呼び出しは孫だけを試して真。失敗した個体の子が hook で止まっている間に渡すと、その子が終わるまで段の開始が 0 回。**生きている親の下の子**が失敗して回復した後、親の `Remove` は正常に終わり、祖先を外す `Switch` は `Completed` になる | I5、E1 | 同上 |
| AC11 | 季節の切替: 解放が 1 回だけ失敗する時、その要求の中でやり直して次の季節が Ready になる。失敗が続く時は、unload が最初の要求で 2 回（撤去とやり直し）、以後の要求で 1 回ずつ増え、次の季節を出さず、元の例外で終わる。失敗が止まった後の要求は成功する。やり直しを止めたまま、呼び手の取消・停止・閉鎖をすると、要求はそこで終わり、`_branchBusy` が残らない | E2 | `DistanceSeasonIntegrationTests` |
| AC12 | やり直しが成功した直後、次の Add の前に、`SceneReleaseHolds` の件数、`SceneProjection.Scopes`、`osm.scenes` の写し、`GetContentLoadRecord` に、その個体が無い。失敗 → やり直し → 同じ名前の Add → Remove を 50 回繰り返した後、台帳の Scene と asset、返せなかった asset の一覧も 0 | I2、E3 | `SceneReleaseRetryTests` |
| AC13 | `_quarantined` と `_leftBehind` が無い。`UnloadSceneAsync` の Unity の API を直接呼ぶ製品の code が、`UnitySceneUnload.cs` と、`AbstractApplicationInitializer.cs`（起動の失敗の後始末で、名前の枠を持たない）の 2 file だけ。公開面の追加が `IScenes.RetryRelease` だけ。`05-scene.md`・`13-resource-system.md` が §2.2 のとおり | E3・E4 | 検索、`contract-audit`、`docs-audit`、目視 |

合格・不合格の境目:

- AC3 の「失敗」は、`Remove` が `SceneReleaseFailedException` で終わる事。ログに警告が出ただけで `Remove` が正常に戻れば不合格。
- AC5 の「Add の受理」は、`SceneBase` の破棄が戻った後。破棄の中から出した Add が拒否されれば合格、受理されれば不合格。

### 2.5 答えない問いと持ち主

- K4、見限りの公開面、O12f: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9。
- 距離のセルの解放の失敗: 今と同じ（セルの Add は `Rejected` になる）。季節を切り替えれば、部分木としてやり直される。セル単独のやり直しは、要る場面が出てから program §9 で扱う。

### 2.6 分割の判断・判定・停止規則

- **分割:** しない。契機は「独立した変更理由の混在」（`AssetManagement` の直しと、やり直し）。`AssetManagement` の直し（D6〜D8）だけを先に出すと、null が隔離になって、直す手段の無い失敗が増える。commit で分ける。
- **判定定義:** GO = AC1〜AC13 の全部が成り立つ。NO-GO = 1 つでも成り立たない。表の test が XML に無い時は証拠不足で、GO にしない。
- **停止規則:** 最低条件を満たし、致命的な反証が無ければ GO で終える。
- A3 後の例外承認: `なし`
- 決定記録: `なし`

### 2.7 本文へ写した制約

- `SceneState` の 14 値を変えない。asset は `IAssetManagement` 経由。asmdef の参照を足さない。
- 公開面に `ZLogger*` を出さない。Unity 側の C# で `record` を使わない。編集する `.cs` の先頭に `#nullable enable`。
- 破棄されうる `UnityEngine.Object` は `== null` で見る。test で `Task.Delay`・`Thread.Sleep` を使わない。
- `SceneDirector` の 7 引数の constructor と、test が名前で読む private の欄（`_transitions`・`_uiCommon`・`_assetManagement`・`_sceneVariant`・`_useContentDirectory`）を変えない。

## 3. 責務マップ

`R` = `unity/Assets/OneStarMaker/Scripts/Runtime`。行数は今 → 見込み。

| file | 責務と、変える理由 | 行数 |
|---|---|---|
| `R/SceneSystem/KernelHost/SceneReleaseHolds.cs`（新） | 解放に失敗した個体の唯一の持ち主と、やり直しの進行（段の順、合流、閉鎖での決着）。寿命は Host と同じ。test は偽の I/O の Director から見る。依存は `SceneStageRunner` と、名前を空ける口（中核）。内部 | 0 → 180 |
| `R/SceneSystem/KernelHost/SceneKernelHost.cs` | 入口をつなぐ。`_leftBehind` を消す | 423 → 430 |
| `R/SceneSystem/KernelHost/SceneProjection.cs` | `_quarantined` を消し、失敗を holds へ渡す | 497 → 490 |
| `R/SceneSystem/Kernel/SceneKernel.cs`・`KernelNameSlots.cs` | 入力 `Reopen` を足す | 1515 → 1535、190 → 205 |
| `R/SceneSystem/IScenes.cs`・`SceneDirector.Instances.cs` | 公開の入口 | 72 → 90、130 → 140 |
| `R/SceneSystem/SceneDirector.UnityScenes.cs`・`KernelHost/SceneStageRunner.cs` | 直接の経路を `UnitySceneUnload` へ（`SceneSystem` から `AssetManagement.Internal` を使う初めての所。向きは今の依存と同じ）。D3 の観測の条件 | 176 → 175、334 → 337 |
| `R/AssetManagement/Internal/UnitySceneUnload.cs`（新） | Unity の Scene を外し、消えた事を確かめる。状態を持たない | 0 → 45 |
| `R/AssetManagement/Internal/AddressableBackend.cs`、`R/BuildContent/UnityContentDirectoryBackend.cs`、`R/AssetManagement/AssetManagement.AdoptedScene.cs`、`R/ContentResolution/EditorSnapshot/EditorSnapshotSceneSource.cs` | D6・D7 | 176 → 195、ほかは増減なし |
| `R/AssetManagement/AssetManagement.cs`・`Internal/AssetRegistry.cs` | D8 | 517 → 550、242 → 265 |
| `unity/Assets/SampleGame/.../Season/SessionSeasonController.cs` | D10 | 457 → 465 |
| `tools/SceneKernelOfflineTests/`、`tools/offline-test-matrix.json` | 入力 `Reopen`、群 `k3` | +200 |

- **行数の警報:** `SceneKernel.cs` は 500 行を越えているが、足すのは入口 1 つで、分けると pump の外に状態を書く口ができる。`AssetManagement.cs` も越えているが、足すのは既にある返却の手順の直しで、分ける独立した責務が無い。どちらも分けない。
- 既存の comment の直し（program §9 の「中核に触れるスライスで行う」3 件）: `KernelContractCases.cs`・`KernelBoundaryCases.cs` の消えた file への参照、`SceneKernel.BeginDispose` の comment（取り消すのは閉鎖の token）、`KernelComparison/Core/ScriptAgreement.cs` の本数。

## 4. 実装計画

1. 中核: `Reopen` と群 `k3`、comment の直し 3 件。AC1・AC2。
2. `AssetManagement`: `UnitySceneUnload` と 4 経路、`ReleaseScene`。**AC3 の (c)（普通の出し入れを誤って失敗にしない事）を、最初に通す。** 通らなければ、全部の撤去が隔離になるので、先へ進まず Phase A へ戻す。続けて (b) と AC4。
3. Host: `SceneReleaseHolds` へ移す（振る舞いは変えない）。既存の `SceneRemovalFailureTests`・`SceneDirectorCloseTests` が通る事を見る。
4. `RetryRelease` をつなぐ。AC3・AC5〜AC10・AC12。
5. 季節の切替。AC11。期待を書き直す既存の test: `SeasonSwitch_CanceledWaitThenReleaseFailure_DoesNotIssueNext` と `OriginFailureWithSeasonReleaseFailure_DoesNotIssueNextSeason`（失敗が続くので結果は同じ。やり直しの失敗のログが 1 つ増える）。
6. 文書（§2.2）と、`ISceneInstance.cs`・`SceneRequest.cs` の「Director の閉鎖まで隔離」の comment。

実装で踏みやすい所:

- `SceneNode.FailureOf(stage)` は、その段の **最初の** 例外を返す。やり直しの例外には使えない（AC6）。
- 中核の `SubtreeReleaseFailed` は、回復の後も真のまま残る。公開の結果と観測は、写しの `ReleaseFailures` だけを読む（今も `CompleteRemoval` と `EndRemove` はそうしている）。
- `IScenes` を実装する test の偽物が 4 つ在る（`StreamingObservationTests`、`DistanceSeasonIntegrationTests.World`、`MajorEventDriverTests`、`SessionCellCompanionLoadDriverTests`）。

**Phase A へ戻す条件**

- `Reopen` のほかに、中核の規則・待ち・field を足すか変えないと、不変条件を満たせない。
- `IAssetManagement` の形、asmdef の参照、`RetryRelease` 以外の公開 API を変える必要が出る。
- 既存の test の期待が、上の 2 つ以外でも変わる（null か、`isLoaded` が偽の Scene を、成功と扱っていた事に依る test を除く。その時は §6 に書いて進める）。

**対象外を保つ方法:** 段の順と pump の code に触れない。`SceneReleaseHolds` に、回数・時刻・予算を置かない。

## 5. テストとレビュー計画

- **単体テスト:** 中核は .NET（AC1・AC2）。やり直しは、偽の I/O の上の EditMode。
- **起点 filter:** `OneStarMaker.Tests.(AssetManagement|SceneSystem|Streaming)`、`SampleGame.Tests.Streaming`、AC3 の class、`SampleGame.Tests.Editor.Build` の `BuildContentDirectoryIntegrationTests`（Content Directory の本物の unload を通る）、Editor の複製の `EditorSnapshotLoaderTests` と `EditorSnapshotCandidateIntegrationTests`。
- **判定必須テスト:** AC3〜AC12 の test（§6 の完全名の表）、§4 の 5 の 2 つ、`BuildContentDirectoryIntegrationTests`。
- **offline .NET の証拠の出所:** AC1 の head 側と AC2 は `CI の群で可`。workflow は `.github/workflows/offline-checks.yml`（`b2ab09f2` の定義に、群 `k3` を足した物）。群は独立で、同居の条件は無い。image は `windows-2025-vs2026`（A3 の時点の版 `20261213.340.1`）。合否のほかに、件ごとの状態数・遷移数・hash の行が要る。AC1 の base 側は、base の commit の CI の log を使う。CI が使えない時は、手元で同じ群を引数で流す。
- **15 分以上の実行:** 起点 filter の Unity の run を、B の出口で 1 回、判定 C で 1 回（上限 30 分ずつ）。`k3` の群は 10 分以内に収める。60 分以上の単位は `なし`（D11）。
- **誤った実装の patch:**

  | # | 入れる誤り | 条件 | 赤になる test |
  |---|---|---|---|
  | P1 | `UnitySceneUnload` が、null なら確認せずに戻る | AC3 | (a) の test |
  | P2 | Addressables の完了の後の確認を外す | AC3 | (b) の test（1 回目が失敗しない） |
  | P12 | handle が無効なら、何もせず成功する | AC3 | (b) の test（2 回目の後に Scene が残る） |
  | P3 | やり直しの前に名前を空ける | AC5 | 段を止めている間の Add の test |
  | P4 | `ReleaseScene` が、返せなかった物を一覧に残さない | AC4 | 2 つ目だけ投げる test |
  | P5 | やり直しが、いつも初めに失敗した段から始める（段を進めない） | AC6 | unload → 返却と失敗が進む test |
  | P6 | やり直しの例外を `FailureOf` で読む | AC6 | 最後の例外の test |
  | P7 | 走っているやり直しを見ずに、もう 1 本始める | AC7 | 2 か所から呼ぶ test、親と子を渡す test |
  | P8 | 段の後の閉鎖の確認を外す | AC8 | unload の途中の閉鎖の test（`ReleaseScene` が 1 回になる） |
  | P13 | 閉鎖で待ち手を決着させない | AC8 | 同じ test（`Dispose` の後も未決着） |
  | P9 | 失敗した個体の終わりを待たずに始める | AC10 | 子が止まっている test（段の開始の数） |
  | P14 | 生きている祖先の `ReleaseFailures` から外さない | AC10 | 回復の後の親の `Remove` と `Switch` の test |
  | P15 | 終わった個体でも最後の段の観測を閉じる | AC9 | 返却の失敗・Verbose の test |
  | P16 | `_scopes` から外さない | AC12 | 次の Add の前に見る test |
  | P10 | `Reopen` が、持ち主が居ても空きにする | AC2 | `k3` の (c) |
  | P11 | 季節の切替が、偽でも次へ進む | AC11 | 失敗が続く test |

- **全回帰ゲート:** `流さない`。触る経路は、起点 filter の test が全部通る。
- **検証経路（操作・実行時）:** AC3 だけ。担当は B（初回）と判定 C。test が使い捨ての Scene を作り、`EnterPlayMode` で Play に入り、終わったら消す。同じ形の test は `AttachedAssetDirectoryIntegrationTests` に在る。Addressables を通した「残り 1 つの Scene」は `未確認。初回確認は B`。(b) が作れない時は、その経路だけ §6 に理由を書いて Phase A へ戻す。
- 人間の判断が要る条件、高コスト証拠、照合 script: `なし`。
- **機械検査:** `contract-audit`、`pwsh tools/docs-audit.ps1`、`pwsh tools/offline-test-scope.tests.ps1`。
- A0・A1・A3: Claude Opus 5.6。
- 独立レビュー・証拠の監査: Phase A〜C に関与していない新しい session。別系列が使えれば充てる。使えなければ「同じ系列なので共通の盲点がありうる」と §8 に書く。

### 5.1 A2 の独立レビューと A3 の採否

入力: base `b2ab09f2` の clean な checkout と、A1 の固定 copy（sha256 `51258fb8…06a`）。3 つの担当が、互いの所見を見ずに読んだ。どれも同じ系列（Claude Opus 5.6）なので、共通の盲点がありうる。Unity は誰も流していない。

| 観点 | 指摘 | 結果 |
|---|---|---|
| 目的レビュー（§1 の目的・利用者の原文だけ。sha256 `3504e66d…ce90`） | 保証 14、作らない物 10、決まらない事 13 | 目的・利用者の文言は変えない。「作らない物」は、対象外と一致した。決まらない事は、§2.2 の約束と §1 の対象外（戻らない unload、共有の asset、自然に消えた物）で答えた |
| 代替構成（A0 だけから。目的レビューと同じ担当が、答えを記録した後に続けた） | 3 案。推す案は、この計画と同じ形（終わった個体を指してやり直し、中核の入力は 1 つ） | 採用: `isLoaded` の早期の戻りも成功と偽る経路である事、季節を切り替える操作が製品に無い事、遷移での進め方。不採用: 下 |
| アーキテクチャゲート（M1〜M7、m1〜m7） | blocker 0、major 7、minor 7 | 全部採用（D2・D3・D6〜D8、§2.2、AC3・AC4・AC9・AC10・AC12、起点 filter） |
| 不変条件を破る順序と、証明の力（1〜18） | blocker 1、major 11、minor 6 | 下の 2 件のほかは、全部採用 |

- **blocker（親が消えた後に、子の `OnAfterUnLoaded` が走る）:** A1 は、やり直しで hook を呼ぶ形だった。呼ばない形へ変えて解いた（D4）。契約の例外を書いて呼ぶ案は採らない。親の破棄の後に走る hook は、親の service を触った所で例外になりえ、その先の片付けは結局行われない。
- **不採用: やり直しを Director で 1 列にする（重なる部分木の並走）。** hook を呼ばなくなったので、違う個体の unload と返却が並んでも、互いの物に触れない（普通の撤去でも、子の解放の失敗は祖先の片付けを止めない）。1 列にすると、戻らない unload が 1 つ在るだけで、ほかの名前のやり直しも止まる。同じ個体の合流（I7・AC7）で足りる。
- **不採用: `BlockedBy` の例外が空になりうる（minor）への専用の処置。** やり直しを次の frame から始めるので（§2.2）、同じ配布の中で名前が空く事が無い。
- **不採用の構成:** (1) 解放が済むまで個体を終わらせない形。祖先の終わりが止まり、「同じ世代の `Remove` は同じ結果」を破る。(2) 隔離を持たず、Add の時に実体の持ち主へ聞く形。中核が外の値を読むので、総当たりの検査が成り立たない。
- **A3 の統合担当:** A1 と同じ（Claude Opus 5.6）。A2 の後に変えた契約は、`OnAfterUnLoaded` を呼ばない事と、祖先の `Remove` が回復の後に正常に終わる事の 2 つで、どちらも指摘への対処である。再レビューは、PR の外部計画レビューが受け持つ。

## 6. Phase B 実装結果

未着手。

## 7. Phase C

未着手。

## 8. Phase C'

未着手。

## 9. Phase D

未着手。
