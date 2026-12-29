# K3: 失敗した Scene の解放をやり直し、名前をもう一度使えるようにする

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C は GO、証拠の監査は PASS。未解決の阻害の指摘は無い）
- branch: `claude/scene-kernel-k3`（PR の base は `develop`）
- implementation base commit: `b2ab09f2`（`develop`。B の開始の時点で `develop` と同じ。着手の後の `develop` は取り込んでいない。§6）
- implementation head commit: `0d02478a3c018230d0bb055e4fac157952d1af62`
- A3 凍結記録（revision 5）: 承認者 owner（root）、2026-12-29、対象 revision 5（この行を含む commit）。根拠: 主担当の会話で、owner が「外部レビューきて指摘無し。念のため内容確認して対応が必要ならして。そのあと凍結しよ」と指示した。revision 4（`7ae5d6c7`）との差は、再レビューの補足 3 点と、目的レビューのやり直しで明文化した 2 点（§5.1）
- risk: `high`（公開 API、所有者・寿命、`AssetManagement` との境目を変える）
- owner: root（依頼者）
- created: 2026-12-29
- expires: 2027-03-31
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`、`13-resource-system.md`、`21-scene-streaming.md`、`tools/SceneKernelOfflineTests/README.md`、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9
- Phase A snapshot: 不要（git の外の補助 file・期待値 file・script を使わない）
- Phase B result snapshot: 未生成
- evidence bundle: ローカル固定済み（未昇格。判定 C が stage し、別の process で取得して照合した。取得案内は git の外）
- C' blind bundle: ローカル固定済み（未昇格。同じ確かめ方。所見と判定、この HANDOFF を含まない）。2 巡目の追加分（決定記録の版 1 と、足した証拠）は別の包みで固定した。判定用の包みへの追加分も、これを兼ねる
- 引継ぎ票:
  - 次の Phase・役割: Phase D。
  - 次の作業: program への harvest、この HANDOFF の削除、最終の head の CI の緑の確認、マージ、後始末。
  - 引き継ぐ commit: この票を含む commit。SHA は PR の状態ブロックで渡す。
  - 読む範囲: 証拠の監査の担当には、この HANDOFF と PR の本文を渡さない。監査用の包みと、2 巡目の追加分の包みの、取得案内だけを渡す（1 つ目の包みの中に、凍結した計画と、所見を除いた B の結果が在る）。
  - 必要な権限: 証拠の監査は読むだけ（包みの取得に、同じ PC の Artifact Storage を使う）。
  - 記録: AC2 のフライトは B が 1 回流した（§5 のとおり、判定 C はその記録を読む。取り直さない）。記録の全部を、判定用と監査用の両方の包みに入れて stage した。まだ昇格していない。
  - 外部実装レビュー: 済み。`fb78a1829e270afa6c842508747d6f2dc3c2a667` を読んだ 3 回目で、未解決の指摘は無い（§6）。owner が 2026-12-29 に「Blockerなし」と確認した。
  - 証拠の監査の後: PASS なら、CI の緑の確認 → Phase D。全回帰ゲートは流さない。
  - Phase D で直す文: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) の「次は Phase B」と、残る K4 の行。Architecture の文書は B で済んでいる。
  - 後始末: K3 の worktree を消す前に、使った証拠が保存・昇格されている事を確かめる（`TestResults` は git の外で、worktree と一緒に消える）。フライトの検証専用の checkout（`reference-flight-E`）は基盤の物なので残す。task の ID は `scene-kernel-k3`（マージの後に end する）。
  - 停止規則: §2.6。阻害の指摘が在れば B へ差し戻す。引き渡さない物: レビューの所見を、判定 C の後の証拠の監査へ渡さない。

## 1. 目的と対象外

- 目的: Unity の Scene か、Scene が持つ asset の解放に失敗すると、今はその名前が Director を閉じるまで使えない。これを無くす。失敗した解放をやり直せるようにし、実体が本当に消えた時にだけ、同じ名前をもう一度使えるようにする。実体が残っているかどうかは、実体を持つ側が答える。
- 利用者: 遊んでいる人と、Scene を出し入れする code。今の SampleGame で Scene を何度も外して出し直すのは、**距離で出入りするセル**である。セルの解放が 1 回失敗しても、近づき直せばそのセルがまた出て、世界に穴が残らない。季節の切替も、解放の失敗が 1 回起きただけで最後まで止まったままにならない。ほかの Game の code は、解放の失敗を受けた後にやり直しを頼み、成功すれば同じ名前の Scene をまた出せる。
- 対象外:
  - `IScenes` が自分から始めるやり直し（始めるのは、いつも利用者の要求）、回数・間隔・timer、隔離の一覧を出す画面や command。
  - 一様な入れ子の撤去の順、論理の終わりだけを待つ Remove、遅らせた解放、予算で持つ形（K4）。
  - 画面の遷移（`Transitions`）の中のやり直し。遷移は今と同じく `RemoveFrom` の失敗で終わる。Game は `RetryRelease(外した個体)` の後に、`Switch(null, 行き先)` で進める。
  - 戻らない unload・hook（打ち切りの timeout を持たない、今の契約のまま）。
  - 見限りの公開面、閉鎖の後に戻ったロードの台帳への登録（O12f）。
  - Scene に属さない asset（`Manual`・`App`・`Bind`）の解放の失敗。Content Directory の asset の返却の失敗（今も session が控え、directory を閉じる時に返し直す。Scene の失敗にはならない）。
- 現況（`b2ab09f2` の code を読んで確かめた。行は概数）:
  - 解放の失敗は、中核の枠（`KernelNameSlots` の `Quarantined`）、写しの `_quarantined`（例外の控え）、`SceneKernelHost._leftBehind`（破棄していない `SceneBase`）、`AssetRegistry` の `IsUnloaded` の 4 か所に分かれて残る。隔離を解く code は無い。
  - **成功と偽る経路が在る。** Unity の `SceneManager.UnloadSceneAsync` は、始められない時に例外でなく null を返す。`SceneDirector.UnityScenes.cs` の直接の経路は null を成功として扱う。Addressables（2.11.2）の `UnloadSceneOp` も、null を成功として完了し、ロードの handle を返してしまう。どちらも、Scene が残ったまま名前が空く。ほかに、`isLoaded` が偽なら「もう消えた」と見なして何もせず成功する早期の戻りが、Addressables・Content Directory・直接・Editor の複製の 4 経路に在る。
  - **やり直せない経路が 1 つ在る。** `AssetManagement.ReleaseScene` は、台帳から全部外した後で 1 つずつ返す。途中で投げると、残りの asset は台帳から消え、返す手段が無い。もう一度呼ぶと、何もせず成功する。
  - **距離のセルは、解放が 1 回失敗すると、セッションの終わりまで穴になる。** `WorldStreamingController` は 0.2 秒ごとに Add を出し直すが、名前が隔離されているので毎回 `Rejected(ReleaseFailed)` になる。例外は controller が受けて捨てるので、画面の外には出ない。`21-scene-streaming.md` は「失敗したセルは次の再照合で回収する」と書いているが、解放の失敗だけはこれが成り立たない。
  - 遊べる Player の Scene は Content Directory から読む（`BootstrapSourcePolicy` は、directory の無い `Playable` を失敗にする）。Addressables は、明示した時の互換の経路である。
  - 季節の切替（`SessionSeasonController.TearDownActiveBranchAsync`）は、失敗の後の要求のたびに、終わった個体の `Remove` を待ち直す。同じ個体の `Remove` は同じ失敗を返し続けるので、セッションの終わりまで切り替わらない。**ただし、今の製品で季節を切り替える操作は無い。** `RequestSeasonAsync` を呼ぶ製品の code は、初回の Spring だけである（ほかは test）。画面を操作する人への効果は、切替の操作が付いた時に出る。
- 始める前の測定（研究 §11.4 の K3 の条件。2026-12-29、Unity 6000.6.9f1、Editor の batch の Play、使い捨ての project、各 1 回）:
  - 残っている Scene が 1 つだけの時、`UnloadSceneAsync` は null を返し、Scene は 2 frame 後も load されたままだった。別の Scene を読んだ後にもう一度呼ぶと、始まって消えた。つまり **null は実際に起き、後のやり直しで直る。**
  - ロードの途中の Scene と、unload が走っている Scene への 2 回目も null だった。どちらも `isLoaded` は偽で、`IsValid()` は真だった。消えた後は `IsValid()` も偽。つまり **`isLoaded` が偽でも、消えたとは言えない。**
  - 同じ名前の 3 世代を順に読んで外すと、`OnDestroy` → 完了の順で、世代ごとに別の handle になり、完了の時点で旧い handle は無効だった。
  - 測っていない物: Addressables と Content Directory を通した同じ事、Player、Scene 所有の asset を実際の backend で返す順。Content Directory は AC1、Addressables は AC4、SampleGame の実際のセルは AC2 が確かめる。設計は、これらの結果で変わらない（どの経路でも、消えた事を確かめてから名前を空ける）。
- UC ごとの利用者の入力:

  | UC | 利用者が渡す物（いつ） | 機械が決める物 |
  |---|---|---|
  | 失敗した解放をやり直す | 個体（`Remove` した個体。実行時）、待ちの取消（任意） | やり直す個体（部分木で失敗した全部）、始める段、順、名前を空ける時 |
  | セルが近づき直す | 今と同じ（候補と位置） | 前の世代の解放が失敗していれば、Add の要求 1 回につき 1 回やり直してから出す |
  | 季節を切り替える | 今と同じ（季節の名前） | 旧い季節の解放が失敗していれば、切替の要求 1 回につき 1 回やり直す |

  入力の正当化: 個体は、失敗の結果（`SceneReleaseFailedException.Failed`）が既に渡している。段・回数・強制の指定は渡させない（正しい値を利用者が知りえない）。

## 2. 意思決定と受け入れ境界

### 2.1 答える問いと最低条件

- **このスライスが答える問い:** 解放に失敗した Scene を、本物の Unity の上で取り戻せるか。取り戻す途中で、生きている物を壊さないか。どちらも、答えは Unity が実際に持っている物（`Scene.IsValid()`、load 済みの Scene、directory を閉じられるか）で測る。「前の版と同じ」は、どちらの答えにもならない。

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

- 探索した境界: `SceneSystem/`（中核・Host・Director）、`AssetManagement/`、Content Directory の backend と session、Editor の複製の Scene、Addressables package の `UnloadSceneOp` と `OnSceneUnloaded`、`SceneReleaseFailedException` を読む全部の code。
- 未確認: 製品で null が起きる頻度。Addressables が handle を返した後に残った Scene が、参照していた asset を失って見えるか（隔離中の Scene で、直そうとしている状態なので、見え方は保証しない）。Addressables の asset の返却が途中で投げた時に、返し直せるか（`AsyncOperationBase.DecrementReferenceCount` は、参照数を 0 にした後の破棄が投げると、次の返却を必ず例外にする。この型の失敗は、やり直しても直らず、名前は今と同じく閉鎖まで空かない）。外部の独自 backend。

**成立条件（起きなければならない事）**

- E1: Scene の unload の失敗の原因が消えた後にやり直すと、実体が消え、同じ名前の Add が Ready になる。必須の子の失敗で作れなくなっていた親の名前も、作れるようになる。生きている祖先を後で外すと、正常に外れる。
- E0: セルの解放が失敗した後、近づき直すとそのセルが出る。失敗が続く間も、ほかのセルは出入りする。
- E2: 季節の切替が、解放の失敗の後の要求で先へ進む。
- E3: 失敗の控えと、残った `SceneBase` の持ち主が 1 つになる。やり直しが成功した個体は、内部の一覧と診断のどこにも残らない。
- E4: `05-scene.md`・`13-resource-system.md`・`21-scene-streaming.md` が、新しい契約を書いている。

### 2.2 変わる契約

| 場所 | 今 | K3 の後 |
|---|---|---|
| `IScenes` | やり直す手段が無い | `UniTask<bool> RetryRelease(ISceneInstance scene, CancellationToken ct = default)` を足す |
| 隔離 | Director の閉鎖まで続く | やり直しが成功した時か、閉鎖で終わる |
| `OnAfterUnLoaded` | 解放に失敗した個体では呼ばれない | 変えない。やり直しでも呼ばない（D4） |
| 失敗した個体の祖先の `Remove` | 部分木に失敗が在れば、いつ外しても失敗 | 外す前に、やり直しが成功していれば正常に終わる。終わった祖先の結果は変わらない |
| 始められなかった unload（null） | 直接の経路と Addressables では成功 | 失敗（隔離される） |
| 距離のセル（`SceneDirectorStreamingBackend`） | 解放に失敗したセルは二度と出ない | 次の Add の要求が、先にやり直す。成功すれば出し、失敗ならその要求が失敗し、次の要求がまた試す。待つ間に離れたら、出さない |
| セルを出す順（`WorldStreamingController`） | 近い順 | 失敗していない物を近い順に、その後に、失敗した物を直近の失敗の古い順に。失敗が無ければ今と同じ |
| `ReleaseScene` | 途中で投げると残りが失われる | 残りも全部返そうとし、返せなかった物だけを持ち続けて投げる。次の呼び出しは、その残りだけを返す |

**`RetryRelease` の約束**

- 対象は、**呼んだ時点で**、渡した個体とその子孫のうち解放に失敗して残っている全部。深い個体から順に、1 つずつ行う。途中の失敗で止めず、残りも試す。渡した個体が生きていてもよい（季節を残したまま、失敗したセルだけをやり直せる）。
- 実体が後から自然に消えても、名前は自動では空かない。やり直しを呼べば、済んだ物として真になる。ほかの Scene も使っている asset は、この Scene の取得を返せば済みで、名前を塞がない。
- 「消えた」の線は、Unity の Scene が無効になり、この Scene の取得を全部返した所に引く。memory から実際に消えた事までは約束しない。
- 誰もやり直しを頼まなければ、残った実体はそのまま残る（離れたまま戻らないセルなど）。次に同じ名前を求めた時、枝ごとのやり直し、または閉鎖まで持つ。
- 失敗した段から続ける。unload の失敗なら unload から、asset の返却の失敗なら返却から。前に済んだ段は行わない。呼んだ中では始めず、次の frame から始める。
- 真 = 対象が全部片付いた（対象が初めから無い時も真で、待たない。撤去の途中でまだ失敗していない物は対象でない。`Remove` の失敗を受けてから呼ぶ）。偽 = まだ残っている、または Director が閉じた。失敗の例外は Director がログする。同じ段で同じ型と文の失敗が続く間は、初めの 1 回だけ（セルは 0.2 秒ごとに試しうる）。以後の同じ名前の Add の `CleanupFailure` は最後の例外になる。例外を結果で投げない（待たない呼び手に未観測例外を出さない、という `IScenes` の約束を守る）。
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
| D5 | 中核へ入力を 1 つ足す: `SceneKernel.Reopen(int name)`。隔離中で、持ち主が居ない時だけ、空きに戻して真を返す。閉鎖の後と、それ以外の状態では何もしない。field を足さない | 隔離された時に、列で待っていた個体は全部閉じるので、戻した時に起こす相手は居ない。field が増えないので、状態の種類も増えない |
| D6 | Unity の Scene の unload と「消えたか」の判定を、内部の 1 つの関数 `UnitySceneUnload.RunAsync(Scene)`（`AssetManagement/Internal/`）に置く。`IsValid()` が偽なら済み。`UnloadSceneAsync` が null なら例外。完了の後も `IsValid()` が真なら例外。直接の経路・Content Directory・Editor の複製はこれを呼び、`isLoaded` による早期の戻りを消す。直接の経路は、ロードの段で採用した `Scene` を個体（`SceneNode`）に控え、それだけを外す。根を読む前に控える（根を読む所で失敗しても、片付けが相手を知っているように）。控えが無い個体（payload の無い論理 node）は、外す物が無い | 判定が経路ごとにずれていたのが、成功と偽る原因である。測定のとおり `isLoaded` でなく `IsValid()` で見る。名前で引き直すと、旧い Scene が消えた後に Editor などが開いた同じ名前の別の Scene を外す。中核の排他が止められるのは、Director を通る Add だけである |
| D7 | Addressables は、ロードの時に `Scene` を控え、下の表で決める。どの道でも、最後に控えた `Scene` の `IsValid()` が真なら失敗 | 普通の経路（handle と依存の参照数）を変えない。Addressables は null でも handle を返すので、やり直しでは handle を使えない |
| D8 | `ReleaseScene` は、返せなかった backend の asset を、その名前の下の一覧に残す。失敗は、`AssetManagement` の返却の関数（cache の追い出しもこれを通す）の中で捕らえて控える。`Store` の外で捕らえない（どの asset が投げたか分からず、cache に入った物を一覧にも持ってしまう）。返却中の物は、呼ぶ前に一覧から外し、失敗したら戻す。戻す前に `ReleaseAll` が走っていたら戻さない。残った物のやり直しは、cache へ入れず backend へ直接返す。`ReleaseAll` は、残りを最後に 1 件ずつ捕らえてログし、一覧を空にして、投げない | I2。`IAssetManagement` の形を変えない（実装している test の偽物が在る） |
| D9 | `RetryRelease` は個体で受ける。名前では受けない | 旧い個体を持つ呼び手が、同じ名前の後の世代の失敗に触れない |
| D10 | 季節の切替は、`Remove` が `SceneReleaseFailedException` なら `RetryRelease(旧い季節)` を 1 回呼び、真なら外れた物として進み、偽なら元の例外を投げる。待ちには、`Remove` と同じ token（呼び手・停止・閉鎖を束ねた物）と、同じ閉鎖の変換を使う | 要求 1 回につき 1 回なので、回数や間隔の設定が要らない。もう一度切り替えれば、もう一度試す。token を束ねないと、停止の後に `_branchBusy` が残る |
| D11 | **検証は、答えを知りたい問いから決める**（owner、2026-12-29）。(1) 1 つの検査は、1 つの問いに答える。間違っていたら SampleGame で何が起きるかを書けない検査は、置かない。(2) 「前の版と結果が同じ」は、合格の証拠にしない。前の版が正しい保証が無く、今の SampleGame で困る事も示さない。(3) 新しい test は、今の code で赤になるか、名指しの誤り（§5 の表）で赤になる。(4) 重さは、足す理由にも外す理由にもしない。(5) 一度答えの出た検査は、後で何が変わっても、やり直しを義務にしない。やり直すのは、その問いの答えが疑わしくなった時に、その検査だけ | `k2a-wide` と全回帰は、K3 の問いのどれにも答えないので流さない（長いからではない）。反対に、Content Directory の本物の unload は、遊べる Player が通る経路そのものなので入れる |
| D12 | セルのやり直しは `SceneDirectorStreamingBackend` に置く。撤去か生成が解放の失敗で終わったら、その個体をセルの名前で控える。次の `RequestAdd` は、控えが在れば先に `RetryRelease(控えた個体)` を待ち、真なら控えを消して Add を出し、偽なら失敗で終わる。Add を止める gate は、やり直しの後にもう一度見る。**待っている間にそのセルの `RequestRemove` が来たら、その要求の待ちだけを取り消す**（`RetryRelease` に渡した `ct`。始めた片付けは続く）。要求は取消で終わり、枠を返し、Add を出さない。控えは残し、次の要求が走っているやり直しに合流する | 方針（`WorldStreamingController`）は、失敗したセルを次の再照合で出し直す作りを既に持つ。足りないのは、出し直す前に名前を空ける事だけ。個体で控えるのは、セル自身でなく子（companion）の解放だけが失敗する事もあり、`Find` は終わった個体を返さないため。控えは失敗したセルの分だけで、backend（季節の枝）と一緒に消える。枝ごとの残りは、季節の `RetryRelease` が部分木として扱う |
| D13 | 方針（`WorldStreamingController`）は、直前の Add が失敗したセルを、失敗していない候補の後ろに回す。失敗したセルどうしは、**直近の**失敗が古い順に出す。順は、失敗のたびに振り直す単調増加の連番で決める（同じ Tick の中で複数の要求が同期で失敗しても、順が一意になる）。成功した時と、retain の外へ出た時に印を消す。取消は失敗に数えない | やり直しは次の frame から始まるので、失敗し続けるセルは要求のたびに枠を持つ。今の距離順だけでは、手前の失敗したセルが毎回先に枠を取り、枠の数（SampleGame は 2）だけ失敗すると、ほかのセルが全部止まる。今は拒否がその場で返って枠が空くので、D12 だけを入れると悪くなる。古い順にするのは、失敗したセルどうしでも、直ったセルに番が回るように。枠を増やす・失敗したセルに専用の枠を置く案は、数が増えれば同じ事が起きるので採らない |

**D7 の表（Addressables）**

| handle | 控えた `Scene` の `IsValid()` | する事 |
|---|---|---|
| 有効 | 真で、load 済み | 今のまま handle で unload し、完了の後に `IsValid()` を見る |
| 有効 | 真で、load 済みでない（ロードか unload の途中） | `UnitySceneUnload`。始められなければ失敗 |
| 無効 | 真 | `UnitySceneUnload` |
| どちらでも | 偽 | 済み |

- asmdef の参照、`SceneState` の値、観測の行・span・stage の名前の追加は `なし`。

- 未決事項: `なし`。
- **決まった事（owner、2026-12-29）:** 公開の `RetryRelease` と、季節の切替の変更を、このスライスに入れる。[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) の「`NecessaryAlways` の子の解放の失敗が、親の名前の再 Add を止める」の項は、回復を「使う利用者が現れた時の後続」としていた。今の製品に季節を切り替える操作は無いが、null を失敗に直すと、見逃している失敗が隔離に変わるので、直す手段も同時に出す。

### 2.4 受け入れ条件（確かめたい問い）

「今」は、`b2ab09f2` の code を読んだ見込みである。B は、AC1・AC3・AC4 の test を製品の変更の前に 1 回流し、赤になる事を §6 に書く。赤にならない test は、問いに答えていないので直す。

| # | 問いと、間違っていた時に起きる事 | 合格 | 今 | 確かめ方 |
|---|---|---|---|---|
| AC1 | **遊べる Player と同じ経路で、解放に失敗したセルが戻るか。** 戻らなければ、世界に穴が残る | 本物の Content Directory を build・install・登録し、Director・標準の streaming backend・方針を組んで、2 つのセルを位置で出し入れする。(a) セルだけが残る状態で離れると、Unity が unload を始めず、解放が失敗する。近づき直しても、Unity に旧い Scene が在る間は出ない。別の Scene を読むと、次の要求で旧い `Scene` が無効になり、セルが Ready になる。(b) test が同じ Scene の unload を先に始めておくと、Director の unload は null を受ける。新しいセルの Add が受理された時、旧い `Scene` は必ず無効である。どちらも最後に、同じ名前の Scene は Unity に 1 つだけで、全部外した後に directory を閉じられる（返し忘れが在れば閉じられない） | (a) 二度と出ない。(b) 旧い Scene が消える前に名前が空く | `SampleGame.Tests.Editor.Build` の新しい test。`RegisteredDirectoryRouteIntegrationTests`（実測 23〜39 秒）と同じ作り方。失敗は Unity 自身に起こさせ、偽の I/O を使わない |
| AC2 | **SampleGame の本物のセルを飛び回って、穴が出ないか。** 新しい判定（完了の後に `IsValid()` を見る）が普通の unload を失敗と誤れば、セルが順に消えていく。逆に、今まで黙って見逃していた失敗が在れば、ここで初めて見える | 参照フライトの 1 本で、外れたセルが次に要求された時、全部 Ready になる。解放の失敗が 0 件なら合格。1 件でも出たら、原因を分ける: 判定の誤りなら不合格。Unity が本当に残していたなら、その件が次の要求で戻っていれば合格で、件数と原因を §6 に書く | 失敗が見えない | `tools/Harness/reference-flight.ps1 -Group E -Only E-V`（約 4 分半、1 本だけ）。telemetry の `AddEnded`・`RemoveEnded` と log を読む |
| AC3 | **セルの失敗が続く時、世界のほかの所まで止まらないか。** 失敗したセルが同時ロードの枠を塞げば、穴が広がる。log を 0.2 秒ごとに出せば、ほかの記録が読めない | (a) 位置を固定し、枠 1、近い順に A・B で、A の解放だけが失敗し続ける。**A の失敗を直す前に** B が Ready になる。直した後は A も Ready になる。(b) A・B の両方が失敗し続け、B だけを直した後に、A がもう一度失敗しても、次は B に番が回って Ready になる。(c) やり直しを止めたまま圏外へ動かして Tick すると、枠が空き、やり直しが成功しても Add は 0 回。この取消で、失敗の順は変わらない。近づき直すと 1 回だけ出る。(d) 続く失敗の log は 1 回。セルの必須の子だけ・必要時の子だけが失敗した形でも戻る。やり直しの途中で枝を止めると、Add を出さない | 失敗したセルが戻らない | `SceneStreamingBackendTests`（偽の I/O、本物の Director と方針） |
| AC4 | **ほかの 2 つの経路でも、残っている Scene を「消えた」と言わないか。** 言えば、同じ Scene が 2 つ重なって出る | 直接の経路と Addressables で、残り 1 つの Scene を外すと失敗し、Scene は残り、Add は拒否される。別の Scene を読んでからやり直すと、`Scene` が無効になり、また出せる。Scene が 2 つ以上在る普通の出し入れは、失敗にならない。直接の経路で、1 回目の失敗の後に旧い Scene が外で消え、同じ名前の別の Scene が開かれた時、やり直しは真で終わり、新しい Scene は残る | どちらも成功と答え、名前が空く。直接の経路は名前で引くので、別の Scene を外す | `EnterPlayMode` を使う Editor の test。SampleGame の起動を止める（前例は `ContentUnitCases`） |
| AC5 | **やり直しが、生きている物を壊さないか。** 名前で引く返却が次の世代に当たれば、出ているセルの asset が消える | やり直しの各段を止めている間、同じ名前の Add は拒否される。親が終わり、親の次の世代が Ready の時に、旧い子をやり直しても、次の世代の asset・`SceneBase` に触れず、`OnAfterUnLoaded` は呼ばれない。順は unload → 返却 → 破棄 → 名前が空く。空いた直後、次の Add の前に、診断（`osm.scenes`・`GetContentLoadRecord`）にその個体が無い。生きている親を後で外すと、正常に終わる。旧い個体を待っていた人の結果は変わらず、隔離の間の時間を段の所要として記録しない | やり直す手段が無い | 新しい class `SceneReleaseRetryTests`（偽の I/O） |
| AC6 | **失敗が重なったり進んだりしても、同じ物を 2 回片付けないか。** 2 回返せば、ほかの Scene と共有する asset が消える | unload の失敗 → やり直しで返却の失敗 → 次で成功、の列で、済んだ段を繰り返さない。同じ個体を 2 か所から、または親と子から同時に頼んでも、片付けは 1 本で、結果は同じ。失敗した個体の子がまだ終わっていなければ、終わるまで始めない。片方の待ちの取消は、もう片方に響かない | 同上 | 同上 |
| AC7 | **返却の途中の失敗で、asset が行方不明にならないか。** なれば memory が減らないまま、終了の処理も途中で飛ぶ | asset 3 つのうち 2 つ目の返却が 1 回投げても、残りは返る。もう一度呼ぶと、2 つ目だけを返す。cache の追い出しと、同じ key の入れ替えで投げる形でも、1 つの取得の成功した返却は 1 回。`ReleaseAll` は、返せない物が在っても最後まで進む。返却の中からの再入でも同じ | 2 つ目と 3 つ目が台帳から消える | `AssetReleaseTests`・`AssetManagementCacheTests` に足す |
| AC8 | **やり直しの途中でゲームを終えても、固まったり二重に壊したりしないか** | unload の途中・子の終わりの待ち・返却と破棄の中のそれぞれで Director を閉じる。止めた unload が戻らないままでも、待ち手は `Dispose` が戻る前に決着する。後から戻っても、新しい段を始めない。`SceneBase` の破棄は 1 回 | やり直す手段が無い | `SceneReleaseRetryTests` |
| AC9 | **季節の切替が、旧い季節の解放の失敗から抜け出せるか。** 今は切り替える操作が無いので、操作が付いた時に困る事への備えである | 失敗が 1 回なら、その要求で次の季節が Ready になる。続くなら次の季節を出さず、失敗で終わり、次の要求がまた試す。やり直しの途中の停止・取消で、切替の受付が塞がったままにならない | 二度と切り替わらない | `DistanceSeasonIntegrationTests` |
| AC10 | **名前を空ける時が、どんな順序に当たっても、持ち主が 2 人にならないか。** 上の test は、人が思いついた順しか見ない | 群 `k3`: 小さい木（1 個体、親と必須の子、親と必要時の子、次の世代が待つ形）で、`Reopen` を、効果を渡している途中も含む全部の時点に入れた総当たり。持ち主が残る間は空かず、空いた後の Add は Ready に達しうる。隔離でない時と閉鎖の後は、何も変えない | 入力が無い | .NET（CI） |

- **合格に数えない物:** 既存の test と、CI の既存の群が緑である事。push のたびに流れ、赤なら直すが、K3 の問いには答えない。base との数の比較もしない。
- **code を見て確かめる事（test にしない）:** `_quarantined` と `_leftBehind` が無い。Unity の `UnloadSceneAsync` を直接呼ぶ製品の code が、`UnitySceneUnload.cs` と `AbstractApplicationInitializer.cs`（起動の失敗の後始末で、名前の枠を持たない）だけ。公開面の追加が `IScenes.RetryRelease` だけ。文書が §2.2 のとおり。

test の置き場所は、断りが無ければ `unity/Assets/OneStarMaker/Tests/Scene/`。完全名は B が §6 に表で残す。

### 2.5 答えない問いと持ち主

- K4、見限りの公開面、O12f: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9。
- 季節の大きな出来事（`MajorEventDriver`）の Scene の解放の失敗: 今と同じ（log を出し、その季節の間は次が出ない）。季節の切替が部分木としてやり直す。単独のやり直しは、要る場面が出てから program §9 で扱う。

### 2.6 分割の判断・判定・停止規則

- **分割:** しない。契機は「独立した変更理由の混在」（`AssetManagement` の直しと、やり直し）。`AssetManagement` の直し（D6〜D8）だけを先に出すと、null が隔離になって、直す手段の無い失敗が増える。commit で分ける。
- **判定定義:** GO = AC1〜AC10 の問いの全部に、合格の答えが出ている。NO-GO = 1 つでも不合格。test が XML に無い、またはフライトの記録が読めない時は「答えが出ていない」で、GO にしない。
- **停止規則:** 最低条件を満たし、致命的な反証が無ければ GO で終える。
- A3 後の例外承認: `なし`
- 決定記録: §6（独立レビューの IR1、版 1）、§7「証拠の監査の指摘への決定」（EA1〜EA3、版 1）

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
| `R/Streaming/SceneDirectorStreamingBackend.cs` | D12。失敗したセルの個体を控え、出し直す前にやり直す | 143 → 205 |
| `R/Streaming/WorldStreamingController.cs` | D13。失敗したセルの順 | 348 → 380 |
| `R/SceneSystem/KernelHost/SceneNode.cs` | 直接の経路で採用した `Scene` の控え（D6） | 155 → 160 |
| `R/AssetManagement/AssetManagement.cs`・`Internal/AssetRegistry.cs` | D8 | 517 → 550、242 → 265 |
| `unity/Assets/SampleGame/.../Season/SessionSeasonController.cs` | D10 | 457 → 465 |
| `tools/SceneKernelOfflineTests/`、`tools/offline-test-matrix.json` | 入力 `Reopen`、群 `k3` | +200 |

- **行数の警報:** `SceneKernel.cs` は 500 行を越えているが、足すのは入口 1 つで、分けると pump の外に状態を書く口ができる。`AssetManagement.cs` も越えているが、足すのは既にある返却の手順の直しで、分ける独立した責務が無い。どちらも分けない。
- 既存の comment の直し（program §9 の「中核に触れるスライスで行う」3 件）: `KernelContractCases.cs`・`KernelBoundaryCases.cs` の消えた file への参照、`SceneKernel.BeginDispose` の comment（取り消すのは閉鎖の token）、`KernelComparison/Core/ScriptAgreement.cs` の本数。

## 4. 実装計画

1. AC1・AC3・AC4 の test を先に書き（`RetryRelease` を直接呼ぶ所は除く）、今の code で赤になる事を見る。赤の理由が §2.4 の「今」と違えば、前提が違うので、先へ進まず Phase A へ戻す。
2. `AssetManagement`: `UnitySceneUnload` と 4 経路、`ReleaseScene`。AC4 の普通の出し入れを、最初に通す（通らなければ、全部の撤去が隔離になる）。AC7。
3. 中核: `Reopen` と群 `k3`、comment の直し 3 件。AC10。
4. Host: `SceneReleaseHolds` へ移し、`RetryRelease` をつなぐ。AC5・AC6・AC8。AC4 の残り。
5. セル: `WorldStreamingController` の順（D13）を先に、次に `SceneDirectorStreamingBackend`（D12）。AC1・AC3。
6. 季節の切替。AC9。期待を書き直す既存の test: `SeasonSwitch_CanceledWaitThenReleaseFailure_DoesNotIssueNext` と `OriginFailureWithSeasonReleaseFailure_DoesNotIssueNextSeason`。
7. AC2 のフライト。Editor の window が開き、マウスが固定されるので、始める前に owner に時間帯と本数（1 本、約 4 分半）を伝える。
8. 文書（§2.2）と、`ISceneInstance.cs`・`SceneRequest.cs` の「Director の閉鎖まで隔離」の comment。

実装で踏みやすい所:

- `SceneNode.FailureOf(stage)` は、その段の **最初の** 例外を返す。やり直しの例外には使えない（AC6）。
- `WorldStreamingController.ObserveAddCompletionAsync` は、取消も `catch (Exception)` で受ける。失敗の連番を振るのは、取消を除いてから（D13）。
- `RequestAdd` がやり直しを待つと、Add の発行が同期でなくなる。`StreamingObservations.Bound` は同期の戻りで個体の番号を読むので、やり直した Add では `AddBound` の行が出ない。やり直しの後に結ぶ。
- 中核の `SubtreeReleaseFailed` は、回復の後も真のまま残る。公開の結果と観測は、写しの `ReleaseFailures` だけを読む（今も `CompleteRemoval` と `EndRemove` はそうしている）。
- `IScenes` を実装する test の偽物が 4 つ在る（`StreamingObservationTests`、`DistanceSeasonIntegrationTests.World`、`MajorEventDriverTests`、`SessionCellCompanionLoadDriverTests`）。

**Phase A へ戻す条件**

- §2.2 の約束か §2.1 の不変条件を、変えないと成り立たない。中核の規則・待ち・field を足すか変えるだけなら、戻さずに §6 に書いて進める。
- `IAssetManagement` の形、asmdef の参照、`RetryRelease` 以外の公開 API を変える必要が出る。
- 既存の test の期待が変わっても、§2.2 の約束から説明できるなら、戻さずに §6 に書いて進める。

**対象外を保つ方法:** `SceneReleaseHolds` に、回数・時刻・予算を置かない。

## 5. テストとレビュー計画

- **流す物:** §2.4 の AC1〜AC10 の test と、フライト 1 本。それだけを証拠にする。B が触った class の既存の test は、壊した所を早く見つけるために B が使い、証拠には数えない。
- **やり直し:** 指摘で直した後は、答えが疑わしくなった問いの test だけを流す。ほかは前の答えを使う。AC2 のフライトは取り直さない（記録が読めなかった時を除く）。
- **offline .NET の証拠の出所:** AC10 は `CI の群で可`。workflow は `.github/workflows/offline-checks.yml`（`b2ab09f2` の定義に、群 `k3` を足した物）。群は独立で、同居の条件は無い。image は `windows-2025-vs2026`（A3 の時点の版 `20261213.340.1`）。合否のほかに要る出力は無い。CI が使えない時は、手元で群 `k3` だけを流す。
- **15 分以上の実行:** `なし`（AC1 は 1 分以内、AC2 は約 4 分半の見込み）。
- **誤った実装の patch:**

  | # | 入れる誤り | 赤になる test |
  |---|---|---|
  | P1 | `UnitySceneUnload` が、null なら確認せずに戻る | AC1 (a)、AC4 の直接の経路 |
  | P2 | `isLoaded` が偽なら「消えた」と答える | AC1 (b) |
  | P3 | Addressables の完了の後の確認を外す | AC4 の Addressables（1 回目が失敗しない） |
  | P4 | Addressables の handle が無効なら、何もせず成功する | AC4 の Addressables（やり直しの後に Scene が残る） |
  | P5 | backend が、セル自身の失敗だけを控え、子の失敗を見ない | AC3 の子だけが失敗した形 |
  | P6 | backend が、偽でも Add を出す | AC3 の失敗が続く形 |
  | P7 | やり直しの前に名前を空ける | AC5 の段を止めている間の Add |
  | P8 | 生きている祖先の `ReleaseFailures` から外さない | AC5 の親の `Remove` |
  | P9 | `_scopes` から外さない | AC5 の診断 |
  | P10 | 終わった個体でも最後の段の観測を閉じる | AC5 の所要の記録 |
  | P11 | やり直しが、いつも初めに失敗した段から始める | AC6 の失敗が進む列 |
  | P12 | 走っているやり直しを見ずに、もう 1 本始める | AC6 の 2 か所から頼む形 |
  | P13 | 失敗した個体の終わりを待たずに始める | AC6 の子が止まっている形 |
  | P14 | `ReleaseScene` が、返せなかった物を一覧に残さない | AC7 |
  | P15 | 段の後の閉鎖の確認を外す | AC8 の後から戻る unload |
  | P16 | 閉鎖で待ち手を決着させない | AC8 の戻らない unload |
  | P17 | 季節の切替が、偽でも次へ進む | AC9 の失敗が続く形 |
  | P18 | `Reopen` が、持ち主が居ても空きにする | AC10 |
  | P19 | 失敗したセルも距離だけで並べる | AC3 (a) |
  | P20 | 失敗したセルどうしを距離で並べる | AC3 (b) |
  | P23 | 失敗の順を、初めの失敗で固定する | AC3 (b)（A がもう一度失敗した後） |
  | P21 | `RequestRemove` が、待っている要求を取り消さない | AC3 (c) |
  | P22 | 直接の経路が、やり直しで名前から `Scene` を引く | AC4 の同じ名前の差し替え |

- **全回帰ゲート:** `流さない`（K3 の問いに答えない。D11）。
- **検証経路（操作・実行時）:** AC1・AC4 は test が Play に入り、終わったら片付ける。担当は B と判定 C。AC2 は B が 1 回流し、判定 C はその記録を読む。`未確認。初回確認は B`: (1) Addressables を通した「残り 1 つの Scene」、(2) AC1 の組み立て（Director と本物の directory と方針を、1 つの test で組む前例は無い）、(3) フライトに使える content の revision が手元に在るか。無ければ build が要り、その所要は測っていない。作れない時は、その問いを §6 に「答えが出ていない」と書いて Phase A へ戻す。
- 人間の判断が要る条件、高コスト証拠、照合 script: `なし`。
- **機械検査:** `contract-audit`、`pwsh tools/docs-audit.ps1`、`pwsh tools/offline-test-scope.tests.ps1`。
- A0・A1・A3: Claude Opus 5.6。
- 独立レビュー・証拠の監査: Phase A〜C に関与していない新しい session。別系列が使えれば充てる。使えなければ「同じ系列なので共通の盲点がありうる」と §8 に書く。

### 5.1 A2 の独立レビューと A3 の採否

入力: base `b2ab09f2` の clean な checkout と、A1 の固定 copy（sha256 `51258fb8…06a`）。3 つの担当が、互いの所見を見ずに読んだ。どれも同じ系列（Claude Opus 5.6）なので、共通の盲点がありうる。Unity は誰も流していない。

| 観点 | 指摘 | 結果 |
|---|---|---|
| 目的レビュー（§1 の目的・利用者の原文だけ。sha256 `3504e66d…ce90`） | 保証 14、作らない物 10、決まらない事 13 | A3 では目的・利用者の文言を変えなかった（利用者は、その後に下の revision 3 で書き直した）。「作らない物」は、対象外と一致した。決まらない事は、§2.2 の約束と §1 の対象外（戻らない unload、共有の asset、自然に消えた物）で答えた |
| 代替構成（A0 だけから。目的レビューと同じ担当が、答えを記録した後に続けた） | 3 案。推す案は、この計画と同じ形（終わった個体を指してやり直し、中核の入力は 1 つ） | 採用: `isLoaded` の早期の戻りも成功と偽る経路である事、季節を切り替える操作が製品に無い事、遷移での進め方。不採用: 下 |
| アーキテクチャゲート（M1〜M7、m1〜m7） | blocker 0、major 7、minor 7 | 全部採用（D2・D3・D6〜D8、§2.2）。M7（Content Directory の統合 test）は、revision 2 で一度外し、revision 3 で AC1 として、既存の test を流すのでなく、失敗からの回復を見る形で入れた |
| 不変条件を破る順序と、証明の力（1〜18） | blocker 1、major 11、minor 6 | 下の 2 件のほかは、全部採用 |

- **blocker（親が消えた後に、子の `OnAfterUnLoaded` が走る）:** A1 は、やり直しで hook を呼ぶ形だった。呼ばない形へ変えて解いた（D4）。契約の例外を書いて呼ぶ案は採らない。親の破棄の後に走る hook は、親の service を触った所で例外になりえ、その先の片付けは結局行われない。
- **不採用: やり直しを Director で 1 列にする（重なる部分木の並走）。** hook を呼ばなくなったので、違う個体の unload と返却が並んでも、互いの物に触れない（普通の撤去でも、子の解放の失敗は祖先の片付けを止めない）。1 列にすると、戻らない unload が 1 つ在るだけで、ほかの名前のやり直しも止まる。同じ個体の合流（I7・AC6）で足りる。
- **不採用: `BlockedBy` の例外が空になりうる（minor）への専用の処置。** やり直しを次の frame から始めるので（§2.2）、同じ配布の中で名前が空く事が無い。
- **統合の後の変更（どちらも外部レビューの前）:**
  - revision 2: owner「重いテストのやり直しを強要しない」。base との数の一致、「今と同じ」という不変条件、中核を変えたら Phase A へ戻す条件を外した。この時、Content Directory の test を「重い」という理由で外したのは誤りだった（保存されていた結果では、既存の 1 件は 82〜280 秒）。
  - revision 3: owner「何を確かめたいかを決める。前と同じだった、は今の SampleGame で意味が無い」。§2.4 と §5 を問いから書き直した。その過程で、今の SampleGame で本当に困るのは季節でなくセルだと分かり、セルのやり直し（D12）を足した。元の計画は、セルを対象外にしていた。
  - 3 つの独立レビューは、D12 と新しい §2.4 を見ていない。下の外部計画レビューが見た。
- **外部計画レビュー（PR #382、2026-12-29、revision 3 の `52ba94a2`。静的な読みで、Unity は流していない）:** P1 が 1 件、P2 が 2 件。code で確かめ、全部採用した（revision 4）。
  - P1（失敗し続けるセルが、ほかのセルのロードを止める）: D13 と AC3 の (a)。指摘は「未試行の候補を先に」で、失敗したセルどうしの順（AC3 の (b)）はこちらで足した。
  - P2（待っている間に圏外へ出たセルを、後から Add する）: D12 の取消と AC3 の (c)。
  - P2（直接の経路が、同じ名前の別の Scene を外しうる）: D6 と AC4。A2 でも同じ指摘が在り、A3 で一度は採ったのに、統合の後の編集で名前で引く形へ戻していた。
  - 妥当とされた物: D1（待ちの列と排他を中核に残す）、D4（親の破棄の後に hook を呼ばない）。検証は、全回帰と `k2a-wide` の追加を求めない。
- **外部計画レビューの 2 巡目（2026-12-29、revision 4 の `7ae5d6c7`）:** 前巡の 3 件は解消、凍結を妨げる指摘は無し。補足 3 点（失敗の順を単調増加の連番で持つ、AC3 (b) を「A がもう一度失敗した後」で見る、取消で順を更新しない）を全部採用した（D13、AC3、§4、P23）。
- **目的レビューのやり直し（2026-12-29）:** revision 3 で利用者の文言を変えたので、変えた 2 欄の原文だけ（sha256 `5a23037f…0087`）を、計画に関与していない担当が読んだ（同じ系列。Claude Opus 5.6）。保証 15、作らない物 12、決まらない事 7。
  - 保証は、全部が計画に在る。
  - 不採用 1 件:「セル専用の道を framework に入れず、やり直しを頼む役は SampleGame に置く」。D12・D13 の置き場所は、SampleGame のセルでなく、framework の汎用の streaming である。`IScenes` はセルを知らず、streaming は公開の `RetryRelease` を呼ぶ利用者の 1 人になる。SampleGame には、セルを出し入れする独自の code が無い。
  - 決まらない事: 「消えた」の線と、誰も頼まない時の残りを、§2.2 に明文化した。ほかの 5 件は、D10・D12・D13、§2.2、§1 の対象外が既に答えている。
  - 目的・利用者の文言は変えない。
- **不採用の構成:** (1) 解放が済むまで個体を終わらせない形。祖先の終わりが止まり、「同じ世代の `Remove` は同じ結果」を破る。(2) 隔離を持たず、Add の時に実体の持ち主へ聞く形。中核が外の値を読むので、総当たりの検査が成り立たない。
- **A3 の統合担当:** A1 と同じ（Claude Opus 5.6）。A2 の後に変えた契約は、`OnAfterUnLoaded` を呼ばない事と、祖先の `Remove` が回復の後に正常に終わる事の 2 つで、どちらも指摘への対処である。再レビューは、PR の外部計画レビューが受け持つ。

## 6. Phase B 実装結果

- implementation head commit: `0d02478a3c018230d0bb055e4fac157952d1af62`（製品の code・test・Architecture。後の記録 commit は、この HANDOFF だけを変える）。
- 実装: `9c3193b1` が `AssetManagement` の直し（D6〜D8）、`850e666a` が `RetryRelease`・中核の `Reopen`・セル・季節の切替・検査の群 `k3`・文書、`18f0b7e5` と `0d02478a` が外部実装レビューの指摘の直し（下の節）。§2.2 の契約は全部入れた。
- `develop` は、着手の後（2026-12-29 17:12）に `194fe787` へ進んだ。触る file は重ならず、`git merge-tree` で衝突は無い。取り込んでいない。
- Phase B の担当: Claude Opus 5.6（Phase A と同じ系列）。

### HANDOFF との差

どれも §2.2 の約束から説明でき、Phase A へ戻す条件には当たらない。

- **AC3 の test の置き場所。** `SceneStreamingBackendTests` でなく、新しい class `StreamingReleaseRetryTests` に置いた。方針・backend・Director を組んだ形が、既存の class の偽物と合わない。
- **既存の test の期待を変えた物。**
  - `AdoptedSceneTests.AlreadyInvalidScene_IsLeftToTheSource`（改名）: 消えたかを決めるのは Scene を持つ側になったので、無効な Scene でも預け元の unload を 1 回呼ぶ。
  - `AssetReleaseTests.ReentrantReleaseAllReturnsEachCachedAssetOnce`: 割り込みを差し込む所を、cache の返却から backend の返却へ移した。cache からの返却も `ReleaseBackend` を通すようにした（D8）ので、test が cache に渡した返却は呼ばれない。言明は同じ。
  - `DistanceSeasonIntegrationTests` の、§4 の 6 に書いた 2 件: 「直した後の要求で次の季節へ進む」を足した。
  - test だけの突き合わせ `UpdateActivationGateOracle`: やり直しが成功した個体は通知なしに写しから消えるので、`ReleaseFailed` で終わった個体を漏れと数えない。
- **`AddBound` の観測。** やり直しを待つと Add の発行が同期でなくなるので、個体の番号は、Add を出した所で結ぶ（`StreamingAttempt.Owner`）。
- **`offline-test-scope.tests.ps1`** の期待の一覧に、群 `k3` を足した。

### 外部実装レビューの指摘と対応

読んだ head は `52df00d334b500fd98fd0966e9098edc43a86486`（製品の code は `850e666a` と同じ）。静的な確認で、指摘は 2 件。どちらも採用した。

- **P1 閉鎖の通知の中で unload が戻ると、閉鎖の後に asset の返却が走る（I6、AC8）。** `Closed` の取消から `DisposeScopes` までの間、`SceneReleaseHolds` に閉鎖の印が無かった。印だけを取消の前に立てる（`BeginClose`）。破棄と決着の位置は変えない。test `UnloadFinishingInsideTheClosedNotice_StartsNothing` を足し、直す前の code で `return:A` が出て赤になる事を確かめてから直した。
- **P3 やり直しが並ぶ時の順。** §2.2 の「深い個体から順に、1 つずつ」は、その呼び出しで始める分だけの約束で、前の呼び出しで走っている分とは並んで進む。動きは変えず、`IScenes.RetryRelease` の説明と `05-scene.md` に書いた。

2 回目に読んだ head は `e3849fde50892b5feb0b5ebd60d42bc45bd0ab66`。P1・P3 は解消と確認された。新しい指摘は 1 件で、採用した。

- **P2 返却の中で `ReleaseAll` が走ると、cache に asset が残る（I2、AC7）。** 同じ key の入れ替えで旧い asset を返す間に `ReleaseAll` が走ると、まだ登録していない新しい asset が、その後で cache に入った。同じ `ReleaseScene` の残りも同じ。cache（`AssetResidentCache.Store`）は、新しい項目を入れてから旧い項目を返す。`AssetManagement` は、返却を始めた後に `ReleaseAll` が走っていれば、残りを cache へ入れずに返す（`NotifyGameObjectDestroyed` も同じ）。test `ReleaseAllInsideTheReplacement_LeavesNothingInTheCache` を足し、旧い asset の返却が投げる形と投げない形の両方が、直す前の code で赤（cache に 2 件残る）になる事を確かめてから直した。
- **AC2 の `Spring_Cell_2_3` の照合。** 下の「動作確認」に書いた。

3 回目に読んだ head は `fb78a1829e270afa6c842508747d6f2dc3c2a667`。P1・P2・P3 は解消で、追加の修正の指摘は無い。AC2 は、telemetry に 1 行も無い 7 個体の照合を判定 C に求めた。B でも照合し、下の「動作確認」に書いた。

### 独立レビューの指摘と対応

**IR1（子のやり直しの途中で、親の片付けが始まる）: 不採用。** 製品の code・test・公開の説明は変えていない。

- **事実。** 指摘の順は実際に起きる。`RetryRelease(C)` の unload が走っている間に `RetryRelease(P)` を呼ぶと、P が終わっていれば、C を待たずに P の片付けが始まる。
- **根拠 1: 凍結した計画が、この直しを既に不採用にしている。** §5.1 の「不採用: やり直しを Director で 1 列にする（重なる部分木の並走）」。理由もそこに在る。hook を呼ばないので、違う個体の unload と返却が並んでも互いの物に触れない。1 列にすると、戻らない unload が 1 つ在るだけで、ほかの名前のやり直しも止まる。同じ個体の合流（I7・AC6）で足りる。子を待たせる直しは、A3 の採否を覆すので、B では行わない。
- **根拠 2: I5 は破れていない。** I5 の「子孫が全部終わる前」の「終わる」は、個体の終わり（`WhenEnded`）である。I5 の行の右の欄が挙げる危険も「親の unload は、子の終わりより先に失敗しうる」で、個体の終わりの話をしている。`SceneReleaseHolds.Release` は `WhenEnded` を待ってから始め、`Retry_WaitsForTheChildrenOfTheFailedScene` が見る。IR1 の子は、解放に失敗して**既に終わっている**。
- **根拠 3: 子の実体が残ったまま親を片付ける事は、契約が認めている。** §2.2 の「途中の失敗で止めず、残りも試す」と、普通の撤去（子の解放の失敗は祖先の片付けを止めない）。`FailuresInOneSubtree_AreAllTried` が見る。
- **§2.2 の「深い個体から順に、1 つずつ」の読み。** §5.1 と合わせて、1 回の呼び出しで始める分の順の約束と読む。走っている分は、同じ §2.2 の「走っているやり直しが在る個体は、その結果を受ける」に当たる。外部実装レビューの P3 も同じ読みで閉じ、`IScenes.RetryRelease` と `05-scene.md` に書いて在る。凍結した文は変えない。
- **経緯。** B は初め、§2.2 の文だけを見て「直す」と決め、test と直しを書いた。owner が別の担当の指摘を伝え、§5.1 と食い違うと分かって取り消した。書いた物は commit しておらず、Unity でも流していない。

発見 C の N1〜N5 も、この巡では直していない。どれも凍結した条件を破らない。code を変えると、済んだレビューの対象が変わる。N2（直らない失敗の間、例外が増え続ける）は、次に `SceneNode` を開く時に先に直すのがよい。

### 赤の記録（製品の code を変える前。HEAD は `e7712b8a`）

AC1・AC3・AC4 の test を先に流し、全部が §2.4 の「今」と同じ理由で赤になった。

| 問い | 赤の理由 |
|---|---|
| AC1 (a) | A が 600 frame の間に戻らない |
| AC1 (b) | 次のセルの Add が受理された時、旧い Scene がまだ有効だった |
| AC3 | 直した後も A が出ない。やり直しが始まらない |
| AC4 | 直接の経路と Addressables の両方で、Scene が残っているのに成功と答えた |

AC4 の 2 件は、初めの run では test の誤り（Play に入れていない）で落ちたので、直してから取り直した。AC4 の「同じ名前の差し替え」の test はやり直しを直接呼ぶので、実装の後に足し、赤は取っていない。

### 受け入れ条件と test

名前空間は、`Scene.*` が `OneStarMaker.Tests.SceneSystem`、`Streaming.*` が `OneStarMaker.Tests.Streaming`、`Assets.*` が `OneStarMaker.Tests.AssetManagement`、`Build.*` が `OneStarMaker.Tests.Editor.Build`。

| # | test | 結果 |
|---|---|---|
| AC1 | `Build.DirectoryCellReleaseRetryTests`: `LastRemainingCell_ComesBackAfterAnotherSceneLoads`（a）、`CellAlreadyUnloading_IsNotAddedWhileTheOldSceneRemains`（b） | 緑（2 件で 53 秒） |
| AC2 | 参照フライト `E-V` | 解放の失敗 0 件、2 周を完走。telemetry の欠けと、終了の段の異常が在る（下の「動作確認」） |
| AC3 | `Streaming.StreamingReleaseRetryTests`: `FailingCell_DoesNotHoldBackTheOthers_AndComesBackAfterTheRepair`（a・d）、`SeveralFailingCells_TakeTurns`（b）、`LeavingWhileTheRetryRuns_ReturnsTheSlot_AndDoesNotAddLater`（c）、`CellWhoseChildFailed_ComesBack`（必須の子・必要時の子）、`CellThatFailedWhileLoading_ComesBack`、`StoppingTheBranchWhileTheRetryRuns_DoesNotAdd` | 緑 |
| AC4 | `Scene.SceneReleasePathTests`: `SceneManagerScene_LeavesTheNameOnlyWhenTheSceneIsGone`、`AddressablesScene_LeavesTheNameOnlyWhenTheSceneIsGone`、`SceneManagerScene_ReplacedOutside_IsNotUnloadedByTheRetry` | 緑 |
| AC5 | `Scene.SceneReleaseRetryTests`: `Retry_HoldsTheNameUntilEverythingIsReleased`、`Retry_OfAnOldChild_DoesNotTouchTheNextGenerationOfItsParent`、`LivingParent_EndsNormallyAfterTheRetry`、`QuarantineTime_IsNotRecordedAsAStage` | 緑 |
| AC6 | 同じ class: `Retry_ResumesFromTheStageThatFailedLast`、`ConcurrentRetries_ShareOneRun`、`FailuresInOneSubtree_AreAllTried`、`Retry_WaitsForTheChildrenOfTheFailedScene` | 緑 |
| AC7 | `Assets.AssetReleaseTests`: `SceneReturnFailure_ReturnsTheRest_AndLaterOnlyTheFailedAsset`、`SeveralReturnFailures_AreReportedTogether`、`ReentrantReturnThatFails_ReturnsEachAssetOnce`、`ReleaseAll_GoesOnPastAssetsThatCannotBeReturned`。`Assets.AssetManagementCacheTests`: `EvictionThatCannotReturn_IsReturnedByTheNextSceneRelease`、`ReplacementThatCannotReturn_IsReturnedByTheNextSceneRelease`、`ReleaseAllInsideTheReplacement_LeavesNothingInTheCache` | 緑 |
| AC8 | `Scene.SceneReleaseRetryTests`: `ClosingDuringTheUnload_SettlesTheWaiters_AndStartsNothingLater`、`ClosingWhileWaitingForTheChildren_SettlesTheWaiters`、`ClosingInsideTheReturn_DisposesTheSceneOnce`、`ClosingInsideTheDisposal_DisposesTheSceneOnce`、`UnloadFinishingInsideTheClosedNotice_StartsNothing` | 緑 |
| AC9 | `Streaming.DistanceSeasonIntegrationTests`: `SeasonSwitch_ReleaseFailsOnce_TheSameRequestReachesTheNextSeason`、`SeasonSwitch_LeavingDuringTheRetry_DoesNotBlockLaterRequests`、`SeasonSwitch_CanceledWaitThenReleaseFailure_DoesNotIssueNext`、`OriginFailureWithSeasonReleaseFailure_DoesNotIssueNextSeason` | 緑 |
| AC10 | 群 `k3` の 8 検査 | 手元で 8 件とも PASS（約 4 秒）。証拠は CI の群で取る |

上の Unity の test は、触った範囲の既存の test と一緒に 1 回で流した: `0d02478a` と同じ内容で 1,056 件（cache を変えたので、`AssetManagement` と Content Directory の test を足した）、全部 `Passed`（失敗・skip は 0）。`18f0b7e5` では 906 件が全部 `Passed`。指摘の直しの前の `850e666a` では 905 件が全部 `Passed`。その前の run では、test の側の誤り（log の扱い、待ち手の居ない例外、木の形）で 24 件が落ち、直して流し直した。製品の code は、この間に comment 1 か所のほかは変えていない。

### code を見て確かめた事（§2.4）

- 写しの `_quarantined` と Host の `_leftBehind` は無い。中核の `SceneKernel._leftBehind` は別の物（閉鎖の時に知らせる順の控え）で、残る。
- `SceneManager.UnloadSceneAsync` を直接呼ぶ製品の code は、`UnitySceneUnload.cs` と `AbstractApplicationInitializer.cs` だけ。
- 公開面の追加は `IScenes.RetryRelease` だけ（`SceneDirector` の公開の実装を含む）。

### 動作確認（AC2）

- 対象 head: `850e666a`。今の implementation head は、この後に、Director の閉鎖の順、返却の中で `ReleaseAll` が走る時の cache の扱い、説明の文だけを変えた。`tools/Harness/reference-flight.ps1 -Group E -Only E-V -RunId k3-ev1` を 1 本。content は手元に導入済みの `spring-full`（2026-11-20 の revision）。checkout は、script の既定の検証専用の物（`osm-v/reference-flight-E`）。
- 飛行は `rf-1` を 2 周して完了した（`event=complete`）。
- **解放の失敗は 0 件。** 失敗は `SceneReleaseHolds` が必ず `Debug.LogException` で出す。Editor の log の全体に、unload の失敗の 2 つの文、`SceneReleaseFailed`、`[SceneDirector]` の行は 1 件も無い。
- **外れたセルは、また Ready になっている。** telemetry に残った範囲で、距離のセル 26 個の全部に 2 つ以上の世代が在り（出し直しは 61 回）、`AddEnded` は 67 件が全部 `Completed`、失敗の行（`isSuccess=false`）は 0 件。
- **telemetry には欠けが在る。** 送信の queue があふれて 1,466 行が落ちた（Runtime diagnostics の `droppedQueueOverflowCount`。上限 1,024）。`AddIssued` 69 件に対して `AddEnded` は 67 件である。終わりの行が無い 4 件のうち、`Spring_Cell_2_2`・`4_3`・`7_3` は同じ個体の `Stable` か `Ready` の行が在る。`Spring_Cell_2_3` は個体 29 で、下のとおり。
- **欠けた行の照合（外部実装レビューの依頼）。** 保存済みの telemetry と log を、個体の番号で突き合わせた。
  - `Spring_Cell_2_3` の個体 29 は、このセルの**初めての要求**で、再要求ではない（番号 1〜28 は全部ほかの Scene）。Ready の行は無いが、companion（個体 31）が Ready になっている。companion は、親のセルが `IsAvailable` の時にだけ作る（`SessionCellCompanionLoadDriver.FindOwnCell`）。2〜4 回目の要求（個体 77・136・184）は、全部 Ready の証拠が在る。
  - telemetry に現れた再要求の個体は、全部に Ready の証拠が在る。`SceneRequest` の Ready の行が無い物は、companion の個体、`reportedResident`、log の `OnStabledImpl` のどれかで分かる。直接の行が一番少ない `Spring_Cell_5_3` の個体 61 は、log の `OnStabledImpl` と companion の生成が在る。
  - 個体の番号 1〜216 のうち 7 つ（38〜41・54・60・64）は、telemetry に 1 行も無い。番号は作った順に付き、同じ 2 つのセルとその companion を作る順は、行が揃っている後の世代で毎回同じなので、当てはめると 1 通りに決まる。
    - 38〜41 は `4_2` の companion の `Environment`・`Lighting`・`VFX`・`Events`（揃っている 67〜70、145〜148、174〜177 と同じ並び）。54 は `Environment_7_2`（161 と同じ）。64 は `Environment_5_3`（47・154・171 と同じ）。どれもセルではない。
    - 60 は `Spring_Cell_5_2` の 2 つ目の世代で、**7 つのうちセルの再要求はこれだけ**である。companion の個体 62・63 が作られているので、Ready だった（上の `FindOwnCell`）。
  - これは並びからの推定で、7 個体の直接の行ではない。log にも欠けが在る（個体 29 の `OnStabledImpl` が無い）ので、log に無い事は証拠にしない。足りるかは判定 C が決める。
- **script は exit 1 で終わった。** 飛行と記録の保存の後、Editor が終了コード -536870911 で終わり、`Editor exit was not confirmed` になった。強制終了はしていない。log の最後は、mono の後始末と、`com.unity.pipeline` の server の thread を止められない行である。原因は調べていない。検証の checkout は clean に戻り、隔離は残っていない。
- 計画（§5）のとおり取り直していない。記録がこの問いに足りるかは、判定 C が決める。

### 機械検査

`contract-audit` errors 0・warnings 0、`docs-audit` 違反なし、`offline-test-scope.tests.ps1` 453 件成功。

### 未実行

- 誤った実装の patch（P1〜P23）。判定 C が取る。
- 全回帰、`k2a-wide`（D11 のとおり流さない）。
- Player での確認。計画に無い。

## 7. Phase C

### 発見 C

- 種別: 発見。GO 判定はしていない。C' は起動していない。
- 対象: implementation base `b2ab09f2` から implementation head `0d02478a3c018230d0bb055e4fac157952d1af62` までの差分。引き継いだ commit は `eabc6a950e1449f49bb20459fab9504c00084cc2`。開始時に、HEAD の一致、clean な作業ツリー、implementation head の後の差分がこの HANDOFF だけである事を確かめた。
- 使用した evidence bundle: なし（worktree の code を直接読んだ）。
- **現在の問いを阻害する findings: 0 件。**
- 担当・モデル: Claude Opus 5.6。Phase A・B に関与していない新しい session。計画・実装と同じ系列なので、共通の盲点がありうる。独立レビューの所見は読んでいない。

#### 構造適合

- 責務は §2 の表と一致する。何が残り、どの段から続けるかは `SceneReleaseHolds` だけが持ち、中核は「この名前は隔離中」の印だけを持つ。旧い控え（写しの `_quarantined`、Host の `_leftBehind`）は残っていない。計画外の責務は無い。
- asmdef、`IAssetManagement` の形、`SceneState`、`RetryRelease` 以外の公開 API は変わっていない。製品の code で `SceneManager.UnloadSceneAsync` を直接呼ぶのは、`UnitySceneUnload` と、差分の外の `AbstractApplicationInitializer` だけである。
- 行数（実際 / 見込み）: `SceneReleaseHolds.cs` 285 / 180、`AssetManagement.cs` 598 / 550、`SceneDirectorStreamingBackend.cs` 225 / 205。**非分割妥当。** `SceneReleaseHolds` が見込みを超えた分は、合流・閉鎖・部分木の対象選びと comment で、どれも同じ控えを読み書きする。分けると、控えの所有者が 2 つになる。`AssetManagement.cs` の 500 行超えは既存（517 行）で、この差分が足したのは、返せなかった物の控えと、返却の途中の失敗・再入の扱いである。
- 中核の規則（`Reopen`）は、Unity なしの群 `k3` で単独に検査できる。Host の側は `TestableSceneDirector` で検査できる。

#### 契約と失敗経路の読み

| 対象 | 読んだ結果 |
|---|---|
| I1（消えた事を確かめてから成功と言う） | 4 経路とも `IsValid()` で決める。null と、完了した後の残存は、どちらも例外になる |
| I2（返せなかった asset を失わない） | `ReleaseScene` は途中で失敗しても残りを返し、失敗した物を控える。`ReleaseAll` は投げずに最後まで進む |
| I3・I5・I7（名前を空ける時、1 本に合流、始める時） | 名前が空くのは `ScopeRelease` の成功の後だけ。控えを消してから名前を空けるまでに、利用者の code は挟まらない。個体の終わりを待ってから始めるので、`Reopen` を呼ぶ時に持ち主は居ない |
| I4（終わった個体の結果を変えない） | 失敗の一覧から外すのは、生きている祖先だけ |
| I6（閉鎖） | 閉鎖の印は token の取消より先に立つ。待ち手は `Dispose` が戻る前に決着し、`SceneBase` の破棄は 1 回だけ |
| D10・D12・D13 | 計画のとおり。backend が控えないまま、セルの名前だけが隔離される経路は見つからなかった。D13 は下の N1 の隙間を除く |

#### 誤った実装の patch の言明（P1〜P23）

全部の言明で、名指しの test が赤になる経路を code で確かめた。赤にならない理由を示せた言明は無い。実際に赤になる事は、判定 C の patch の run が確かめる。

**P15 だけは、patch の書き方に注意が要る。** 段の後の閉鎖の確認は、`SceneReleaseHolds.Release` の 2 か所（`while (!_closed)` と、`_runStage` の直後の `if (_closed) break;`）に在る。後者だけを外しても、次の周の前に前者が止めるので、`ClosingDuringTheUnload_SettlesTheWaiters_AndStartsNothingLater` は緑のままになる。**2 か所とも外す**と、閉鎖の後に返却の段が走って赤になる。

P10 は、個体の終わりの後も `CloseCurrentPhase` が観測の行を書く事（`SceneTelemetry.OnPhaseEnded` は個体の終わりを見ない）まで読んだ。誤りを入れると `AfterUnloading` の行が 1 つ増える。

#### 後続スライスへ移送する findings

どれも、凍結した条件にも常時契約にも違反しない。B が開く事が在れば、N1〜N3 と N5 はついでに直せる。

- **N1: 自分で外した読み込みも「失敗」に数える。** `WorldStreamingController.ObserveAddCompletionAsync` は、`OperationCanceledException` だけを取消として除く。読み込み中のセルが圏外へ出て、方針が自分で `Remove` すると、その Add は `SceneNotReadyException`（終わりの理由は Removed）で終わり、失敗の番号が付く。圏内へ戻った時、何も失敗していないのに、そのセルが一度だけ後ろへ回る。D13 の「取消は失敗に数えない」、§2.2 の「失敗が無ければ今と同じ」の文言との隙間である。影響は並びの 1 回だけで、成功すれば消え、穴は残らない。破れる AC と不変条件は無い。直すなら、Removed で終わった Add を数えない。
- **N2: やり直しが失敗し続けると、例外が溜まる。** `SceneNode._failures` は、段が失敗するたびに 1 件足す。圏内のセルは約 0.2 秒ごとに試すので、直らない失敗では増え続ける。やり直しが読むのは `LastFailure` だけなので、置き換えで足りる。
- **N3: `ReleaseScene` で返せなかった物を、`ReleaseAll` が最後に返す道（D8）を通る test が無い。** `ReleaseAll_GoesOnPastAssetsThatCannotBeReturned` の summary は「前に返せなかった物も返しに行く」と書くが、先に `ReleaseScene` を失敗させていない。code はその道を持ち、AC7 の文言は満たす。
- **N4: 部分木のやり直しの中で 1 つの unload が戻らないと、まだ始めていない個体も待つ。** 対象の全部に先に印を付け、1 つずつ進めるためである。「1 つずつ」の契約のとおりで、戻らない unload は対象外（§1）。
- **N5: `tools/SceneKernelOfflineTests/README.md` の検査の表で、`reopen:` の行の前に空行が在り、表から外れて表示される。**

#### 検証と未確認

- 実行した検査: `pwsh tools/contract-audit.ps1`（errors 0・warnings 0）。この節を書いた後の `pwsh tools/docs-audit.ps1`。
- 実行したテスト: なし（この工程は読むだけ）。
- 判定必須のうち未実行: AC1〜AC10 の限定 run、群 `k3` の CI の確認、patch の run（P1〜P23）。全部を判定 C が取る。
- AC2 のフライトの記録が問いに足りるかは、見ていない。§6 のとおり判定 C が決める。
- Player での振る舞いは確かめていない（計画に無い）。

### 判定 C

- 種別: 判定。
- **結論: GO。** §2.6 の判定定義のとおり、AC1〜AC10 の全部に合格の答えが出た。現在の問いを阻害する指摘は 0 件。凍結した条件と判定定義は変えていない。
- 対象: base `b2ab09f2` から implementation head `0d02478a3c018230d0bb055e4fac157952d1af62` まで。run の checkout は引き継いだ commit `43e8c7db45a0a2f0ddcac789c205099b4bf239b2` で、implementation head との差はこの HANDOFF だけ。
- 使用した evidence bundle: 判定 C が集めた生の証拠を、判定用の包みに固定した（ローカル固定済み、未昇格）。監査用の包みは、同じ生の証拠からこの HANDOFF を除いた物。
- 担当・モデル: Claude Opus 5.6。計画・実装・レビューに関与していない新しい session。計画・実装と同じ系列なので、共通の盲点がありうる。

#### AC ごとの結果

AC1 と AC3〜AC9 は、patch なしの 1 回の限定 run（56 件、全部 `Passed`、失敗・skip 0、`step` は passed・exit 0、自然に終了、163 秒）で答えた。§6 の表の test は全部 XML に在る。

| # | 結果 | 根拠 |
|---|---|---|
| AC1 | 合格 | `DirectoryCellReleaseRetryTests` の (a)・(b)。Unity 自身が起こした失敗で、旧い `Scene` が残る間は出ず、消えた後に戻る。最後に directory を閉じられる |
| AC2 | 合格 | B のフライトの記録を、別の script で原記録から読んだ（下） |
| AC3 | 合格 | `StreamingReleaseRetryTests` の全部。失敗し続けるセルが枠を塞がず、直したセルに番が回り、離れれば出さない |
| AC4 | 合格 | `SceneReleasePathTests` の 3 件（直接の経路、Addressables、同じ名前の差し替え） |
| AC5・AC6・AC8 | 合格 | `SceneReleaseRetryTests` の全部 |
| AC7 | 合格 | `AssetReleaseTests` と `AssetManagementCacheTests` の、返却の失敗の test |
| AC9 | 合格 | `DistanceSeasonIntegrationTests` の、§6 の表の 4 つの method |
| AC10 | 合格 | CI の群 `k3`（下） |

**AC2 の読み。** 走らせた head は `850e666a`。implementation head との製品の差は、返却の世代の確認、cache の入れ替えの順、閉鎖の印を立てる時、説明の文だけである。普通の unload の判定と、セルを出し直す道は変わっていないので、答えは implementation head にも当たる。

- **解放の失敗は 0 件。** 失敗は `SceneReleaseHolds.Add` が、閉鎖の前なら必ず `Debug.LogException` で出す。出る先の Editor の log は、欠けた telemetry の queue を通らない。同じ log に起動の行は出ていて、`[SceneDirector]` の行と、製品の例外は 1 件も無い（例外は、終了の時の `com.unity.pipeline` の server の 1 件だけ）。残った telemetry にも失敗の行は無く、`RemoveEnded` 62 件は全部 `Completed`。
- **出し直したセルは、全部 Ready になった。** 記録から分かる出し直しは 62 回で、55 回は直接の行、7 回はほかの行から確かめた。内訳と、行の無い 7 個体の扱いは、下の「証拠の監査の指摘への決定」に書いた（初めの版は、`Spring_Cell_5_2` の 2 つ目の世代を番号の並びからの推定で答えていた。companion の行から確かめ直した）。
- 記録はこの問いに足りる。欠けは「直接の行が無い」所を作るが、失敗を隠さない: 解放に失敗すれば、別の経路の log に必ず出る。script の exit 1 は、飛行の完了と記録の保存の後の、Editor の終了の異常で、答えに届かない。

**AC10 の証拠。** workflow run `52511597546`（attempt 1）の job `162458623937`。head は `43e8c7db`、checkout は merge commit `fdd3532f`（`develop` の `b9190e40` と合わせた物）。

- 入力: checkout と implementation head の差は、`tools/offline-test-scope.ps1` の判定で `SceneKernelOfflineTests` を選ばない（中核と検査の入力は同じ）。
- 集合: `--list` の 8 つの ID と、log の `PASS` の行が一致する。失敗 0、`TOTAL pass=8 fail=0 incomplete=0`。
- image は `windows-2025-vs2026` の `20261213.340.1`。手元の同じ群も 8 件 PASS で、状態の数は CI と同じ。

#### code を見て確かめた事（§2.4）

- 写しの `_quarantined` と Host の `_leftBehind` は無い。中核の `SceneKernel._leftBehind` は別の物で残る。
- `SceneManager.UnloadSceneAsync` を直接呼ぶ製品の code は、`UnitySceneUnload.cs` と `AbstractApplicationInitializer.cs` だけ。
- 公開面の追加は `IScenes.RetryRelease`（と `SceneDirector` の実装）だけ。ほかに増えた `public` の行は、全部 internal か private の型の中に在る。asmdef と `IAssetManagement` は変わっていない。
- `05-scene.md`・`13-resource-system.md`・`21-scene-streaming.md`・`tools/SceneKernelOfflineTests/README.md` は §2.2 と一致する。

#### 誤った実装の patch（P1〜P23）

**23 本とも赤。** 1 本ずつ当て、名指しの test を含む限定 filter で流し、run の後に戻した。落ちた言明は、どれも §5 の誤りが壊す所だった。形を変えて取り直した patch は無い。

| patch | 赤 / 流した件数 | 落ちた所 |
|---|---|---|
| P1 | 2 / 2 | AC1 (a) と AC4 の直接の経路の両方 |
| P2 | 1 / 1 | Add の受理の時に旧い `Scene` が有効（2 回流し、2 回とも同じ。下） |
| P3・P4・P22 | 各 1 / 1 | 1 回目が失敗しない・残り 1 つでもやり直しが真になる・同じ名前の別の `Scene` が外れる |
| P5 | 2 / 2 | 必須の子と必要時の子の両方 |
| P6 | 2 / 2 | やり直しが続かない |
| P7・P9 | 各 1 / 1 | 同じ test の別の言明（unload の間の拒否、空いた直後の診断） |
| P8・P10 | 各 1 / 1 | 親の `Remove` が失敗する・最後の段の行が 1 つ増える |
| P11・P12・P13 | 各 1 / 1 | unload の繰り返し・unload が 2 回・子の終わりの前に始まる |
| P14 | 5 / 9 | 控えを後で読む 5 件の全部。残る 4 件は、全部の返却の後で控えない形なので、この誤りでは変わらない |
| P15 | 2 / 2 | 閉鎖の確認を 2 か所とも外した。後から戻る unload で次の段へ進む |
| P16 | 2 / 2 | 待ち手が決着しない |
| P17 | 2 / 2 | 失敗が続いても次の季節へ進む |
| P18 | 4 / 8 | 手元の群 `k3`。再入の在る 4 検査が R1 の違反。`*_plain` の 4 検査は、持ち主が居る間に呼ばないので変わらない |
| P19 / P20・P23 / P21 | 各 1 / 1 | B が出ない / 直した B に番が回らない / 枠が空かない |

#### run の記録

- 基準の run が 163 秒、Unity の patch の run が 1 本 47〜93 秒（P2 を除く）。全部で約 40 分（2026-12-29 20:35〜21:16）。
- **P2 の run は、2 回とも終了処理が止まった。** 2 回とも XML が完成し、1 件が同じ言明で `Failed` になった後に、Unity が終わらなかった。見張りが 120 秒待ち、規則のとおり自分の run の Unity だけを止めた（223 秒と 237 秒。それぞれに note が在る）。2 回目は、強制終了でない終わりを取るために流した物で、3 回目は流していない。強制終了した取得なので、成功の証拠には数えない。使ったのは「誤りを入れると赤になる」という失敗の答えで、これは止める前に完成した XML に在る。AC1 (b) の合格の答えは、自然に終わった基準の run が出している。
- **捨てた run が 2 本在る。** P1 と P2 の初めの試みで、見張りの CIM の問い合わせが一時的な「一般的なエラー」になった。P1 は、Unity の起動の途中で patch が戻ったので、どの code で走ったか言えない（結果は 2 件とも `Passed`）。P2 は Unity が起動していない。P1 の Unity は、XML の完成の後に終了処理で止まったので、自分の run の物と確かめて止めた。どちらも証拠に使わず、記録だけを包みに入れた。その後は、Unity の終わりを確かめてから patch を戻すようにした。
- 作業の後、作業ツリーは clean で、製品の code は implementation head と同じ。

#### 証拠の監査の指摘への決定（版 1、2026-12-29）

1 巡目の EA1〜EA3（§8）への決定。監査の担当には、同じ決定と根拠だけを書いた決定記録と、足した証拠を渡す。**GO は維持する。** 凍結した条件の意味と合否の決め方は変えていない。test もフライトも流していない。

| 指摘 | 決定 | 理由 |
|---|---|---|
| EA1（AC2） | 一次証拠を足す。フライトは取り直さない | 「欠けた所を分けて読んでいない」という指摘は正しい。分けて読み直すと、2 つの問いに答えられた。§5 の「記録が読めなかった時」に当たらない |
| EA2（run の head） | 一次証拠を足す | 指摘のとおり、包みに一次の記録が無かった。git の記録では、2 つの head の差はこの HANDOFF の 1 file だけで、`unity`・`tools` などの tree object は同じ。監査に渡した source も、run の checkout の blob と全部一致した |
| EA3（`_leftBehind`） | 不採用 | §2.3 の D2 と §3 の責務マップが、消す対象を `SceneProjection._quarantined` と `SceneKernelHost._leftBehind` と名指ししている。`SceneKernel.cs` に求めたのは `Reopen` の追加だけである。`SceneKernel._leftBehind` は base から在り、差分は触っていない。閉鎖の時に知らせる順の一時の列で、解放の失敗の控えではない |

**EA1 の答え方。** telemetry の欠けは、全部が飛行の前半（連番 2598、frame 1006 まで）に在る。そこから飛行の完了（frame 7171）の後までは、1 行も欠けていない。

| 問い | 直接の行 | ほかの行・ほかの記録からの確認 | 推定 |
|---|---|---|---|
| 外れたセルが次に要求された時、全部 Ready か | 55 回 | 7 回（在ったという行、companion の行、log の行） | なし |
| 解放の失敗が 0 件か | 欠けの無い範囲: `RemoveEnded` 53 件と `SceneUnload` 57 件が全部 Completed、失敗の行 0 | 欠けの在る範囲: 外れた 37 個体の全部に、同じ名前の次の世代が在る。全体: 失敗を必ず書く Editor の log（欠けた queue を通らない）に、失敗の行が 0 | なし |

- **残る推定:** 行の無い 7 つの番号が、どの個体かの割り当て。`Spring_Cell_5_2` の 2 つ目の世代が在って Ready だった事は、この割り当てに頼らない。推定した番号の中に失敗したセルの要求が隠れていれば、Editor の log に出るが、1 件も無い。
- **Editor の log が失敗を映す事の対照:** わざと失敗させる基準の run の log には、同じ読み方で解放の失敗の行が 34 件見つかる。ただし、対照は batch の test の run で、フライトと同じ Editor の Play ではない。
- **確かめていない事:** あふれの数 1,466 と、連番の穴 1,409 の差の内訳。欠けの無い範囲には入りえない。
- CI の run の一覧の `in_progress`（後続の入力）は、途中で取った一覧だった。終わった後の記録（success）を足した。

#### 後続スライスへ移送する findings

- K3 の code への新しい指摘は無い。発見 C の N1〜N5 は、そのまま移送する。
- 見張り（`tools/Harness/watch-unity-run.ps1`）は、CIM の問い合わせが 1 回失敗すると、起こした Unity を残したまま終わる。K3 の対象外で、検証の基盤への入力にする。

#### 機械検査と未確認

- `contract-audit` errors 0、`offline-test-scope.tests.ps1` 453 件成功、この節を書いた後の `docs-audit` 違反なし。
- 全回帰ゲートと `k2a-wide` は、計画（D11）のとおり流していない。
- Player での振る舞い、Addressables と Content Directory の実際の backend で asset の返却が失敗する形は、確かめていない（計画に無い）。
- `develop` は `b9190e40` まで進んでいる。取り込んでいない。AC10 だけは、合わせた checkout で答えた。

### 全回帰ゲート

- 状態: 流さない（§5、D11）

## 8. Phase C'

- 状態: 独立レビューは完了（2 巡）。証拠の監査は完了（2 巡、PASS）。未解決の阻害の指摘は 0 件。

### 独立レビュー（1 巡目）

- 対象: `b2ab09f2` から `0d02478a3c018230d0bb055e4fac157952d1af62` までの完全な差分と、その head の source。
- 入力: 凍結した計画（revision 5）、外部実装レビューより前の時点の §6 と、その後の変更・T1・機械検査の事実だけの追記、差分、source。外部実装レビューと発見 C の所見は渡していない。差分と source からこの HANDOFF を除いた。
- 担当・モデル: Codex CLI の `gpt-5.6-luna`（effort high）。計画・実装・発見 C と別の系列。新しい session で、読むだけ。
- **現在の問いを阻害する findings: 1 件。**
  - **IR1 子のやり直しの途中で、親の片付けが始まる（違反根拠: I5「失敗した個体の子孫が全部終わる前には始めない」）。** 順序: (1) 親 P と子 C の両方が解放に失敗して残る。(2) `RetryRelease(C)` で C の unload が走っている。(3) `RetryRelease(P)` を呼ぶ。C は走っている分の結果を待つ側に入り、P だけが新しく始まる。(4) P が終わっていれば、C の片付けを待たずに、P の unload・asset の返却・`SceneBase` の破棄へ進む。場所は `SceneReleaseHolds.cs` の 102〜133 行と 167〜180 行。`ConcurrentRetries_ShareOneRun` は各段が 1 回である事だけを見て、C を止めている間に P の unload が始まらない事を見ていない。`IScenes.RetryRelease` の説明と `05-scene.md` の「前の呼び出しで走っている分とは並んで進む」も、I5 と違う契約だと指摘している。
- 後続スライスへ移送する findings: なし。AC2 の記録の欠け（判定 C が読む）と、計画どおり確かめていない経路（Addressables の返却の失敗、外部の backend、Player）を残るリスクに挙げた。
- 監査できなかった範囲: 実行は無し（静的な読みだけ）。
- 進行役の注記: IR1 は、外部実装レビューの P3（§6）と同じ所を指す。P3 は、動きを変えず文書に書いて閉じている。独立レビューの担当は、P3 とその対応を知らされていない。

### 独立レビュー（2 巡目）

- 範囲: IR1 への決定記録（版 1、§6）の確認。head は変わっていないので、修正差分は無い。
- 入力: 1 巡目と同じ入力と、IR1 への決定（結論と、凍結した文を引いた根拠だけ）。外部実装レビューと発見 C の所見は渡していない。
- 担当・モデル: 1 巡目と同じ担当（同じ session の再開。Codex CLI の `gpt-5.6-luna`、effort high）。
- **IR1 は撤回。** 凍結した I5・§2.2・§5.1・AC5・AC6 と code を読み直し、C が既に終わっている時に P のやり直しが並んで進む事は、I5 の「終わる前」に当たらず、§5.1 の採否とも一致する、と判断した。P の返却が C の取得を二重に返す経路も見つからなかった。
- **未解決の阻害の指摘: 0 件。** 新しい指摘も無い。

### 証拠の監査（1 巡目）

- 対象と入力: 監査用の包み（生の証拠、凍結した計画、B の結果、完全な差分、patch の言明）と、head の source、フライトの head から implementation head までの差分、規則の写し。発見 C・判定 C・外部実装レビュー・独立レビューの所見と結論は渡していない。包みは別の process で取得し、中の 362 file の hash は一致した。
- 担当・モデル: Codex CLI の `gpt-5.6-luna`（effort high）の新しい session。計画・実装・判定 C と別の系列。独立レビューと同じモデルの、別の session である。
- **判定: 未達。** P1〜P23 の赤の理由は 23 本とも言明と合い、AC1・AC3〜AC10 は内容を満たすと確かめた。阻害の指摘は 3 件。
  - **EA1（AC2）:** telemetry の欠け（1,466 行、記録の無い 7 個体、`AddIssued` 69・`AddBound` 68・`AddEnded` 67）と Editor の異常終了が在り、「全部 Ready」「失敗 0 件」に答えられない。失敗が無かったのか、観測から落ちたのかを分けられない。フライトの head から implementation head までの差分が、解放と asset の code に届いている。
  - **EA2（AC1・AC3〜AC9 と patch の run）:** run の head は `43e8c7db` で、implementation head との差が HANDOFF だけである事の一次の記録が、包みに無い。
  - **EA3（§2.4「code を見て確かめる事」）:** `SceneKernel._leftBehind` が残っている。計画の本文が消すと書くのは `SceneKernelHost._leftBehind` で、検索の範囲に曖昧さは在るが、文の字面を満たす証拠が無い。
- 後続スライスへ移送する findings: CI の run の一覧が、同じ run を `in_progress` と記録している（job の log は成功の終了を示す）。
- 監査できなかった範囲: 包みの外の file、git の履歴。test は流していない。

### 証拠の監査（2 巡目）

- 範囲: EA1〜EA3 への決定記録（版 1）と、足した証拠。head は変わっていないので、修正差分は無い。
- 担当・モデル: 1 巡目と同じ担当（同じ session の再開。Codex CLI の `gpt-5.6-luna`、effort high）。ほかの工程の所見は渡していない。
- **判定: PASS。未解決の阻害の指摘は 0 件。** EA1 と EA2 は、足した証拠を原記録と source で照合して解消。EA3 は撤回。新しい指摘は無い。
- 監査できなかった範囲: 欠けを数える script の再実行（監査の環境に Python が無い。script の本文・出力・原記録を個別に照合した）。
- 残るリスク: Editor の異常な終了コード（飛行の完了の後）の原因は調べていない。

## 9. Phase D

- C / C' の突合（進行役）: 判定 C の GO と、監査の PASS に食い違いは無い。AC1〜AC10 と P1〜P23 の読みは、2 つの担当で同じだった。監査の 1 巡目の 3 件は、証拠の示し方と文の読みの指摘で、製品の欠陥ではない。発見 C と独立レビューの所見の差は IR1 だけで、指摘した担当が撤回した。
- マージ判断: owner は 2026-12-29 に、判定 C の GO・監査の PASS・最終の head の CI の緑・未解決の指摘なしが揃えば、聞かずにマージまで進めるよう指示した。
- 必要な Evidence: 判定用・監査用・監査の 2 巡目の追加分の 3 つの包みは、ローカル固定済み（未昇格）。それぞれ別の process で取得し、中の file の hash を照合した。レビューと監査の全文は、この commit の後に 4 つ目の包みへ固定する。
- 取得案内の引渡し: owner の手元の取得案内の置き場（この worktree の外）に在る。
- harvest: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9「K3 の結果と残る判断」。Architecture の 3 つの文書と検査の README は、Phase B で書き、判定 C が §2.2 と一致する事を確かめた。
- 全回帰ゲート: 流さない（計画）。
