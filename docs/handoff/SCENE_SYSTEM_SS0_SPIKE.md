# Scene System SS-0: 親の Remove 1 回で木を収束させられるか（research spike）

## 0. メタデータ

- type: `research`（スパイクの記録。**実装指示ではない。** Phase C / C' の欄は持たない）
- 由来: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-0、PR #289 の外部計画レビュー 2 巡目（対象 `01fa9505`）の R2-4・R2-6、owner の SS-0 の着手の指示（2026-12-15）
- branch: `claude/ss0-scene-tree-spike`（`develop` の `190f265a` から）。**この branch の製品 code の変更はスパイク用で、マージしない。** 残すのは本書と test の記録だけで、マージの可否は owner が決める
- 調査の base: `190f265a`（PR #285 の後、SceneSystem の code は program の base `8199d89e` と同じ）
- owner: root。created: 2026-12-15。expires: 2027-03-31、または SS-1 の A3・SS-2 の A1 への取り込み
- harvest to: SS-1 の A1（設計の入力）、SS-2 の A1（受け入れ条件と patch の候補）。取り込んだ後に本書を削除する。公開面（`05-scene.md`）へは移さない
- 範囲: 実 `SceneDirector`（Unity の I/O だけ差し替えた `TestableSceneDirector`）と合成の木、季節の枝の組み立て（`DistanceWorld`）。SS-1 以降の製品の実装、SS-1 の計画文書の変更、公開 API の確定はしない
- 文書にモデル・製品の担当割当を書かない
- 引継ぎ票:
  - 次の担当: owner（結果の確認）。SS-1 の担当は §6 を A1 の入力に取る
  - 引き継ぐ commit: この文書を含む branch の最終 commit（tree の外で渡す）
  - 停止規則: 結果の確認で止める。マージしない。SS-1 の文書を変えない

## 1. 問い（run の前に固定）

| # | 問い |
|---|---|
| Q1 | 今の Director の機構（撤去の所有 `UnloadClaim`、親の回収予約 `ParentReclaim`、保留 `PendingUnload`、受理した親 `AdmittedParent`）の上に、C3（Remove の戻りは対象の終わり）と C6（親の Remove は木を閉じる）を、個体の手順（§6 の B）を切り出さずに置けるか |
| Q2 | 置いた時、受理済みの要求と子孫の個体が 0 になってから親の Remove が戻るか。場合 (a)〜(f) と、owner が足した場合（下の表の K1〜K11）で、止まる所・漏れる個体はどこか |
| Q3 | 季節の枝の 4 段の待ち（`SessionSeasonController.TearDownActiveBranchAsync`）を親の Remove 1 回に替えて、PR #285 の AC1〜AC9 の順序は成り立つか |
| Q4 | 停止（循環の待ち）はどの形で起き、診断できるか。「外部の I/O とフックが戻る」前提で有限と言える範囲と、言えない範囲はどこか |
| Q5 | Q1〜Q4 から、公開 API、Ready / Ended の意味、親を指す要求の契約、取消・合流・生成の需要の契約、SS-2 の実装可能性、責務の分離を先に行う必要性について、SS-1・SS-2 へ何を渡すか |

**答えないこと。** 型名・member 名、製品の取消の規則（R2-1・R2-2 の決定）、表示・遷移（SS-4）、全プラットフォーム。test が通る事は、試作が製品の品質である事を示さない。

## 2. 試作（run の前に固定）

製品の振る舞いを変えないため、試作は Director の instance の印 `SpikeTreeClose` が真の時だけ効く。既定は偽で、環境変数 `OSM_SPIKE_TREE_CLOSE=1` の時だけ構築時に真にする（既存の test を試作の規則で流すため）。スパイクの test は印を直接立てる。

| # | 試作の規則 | 置く場所（今の機構） |
|---|---|---|
| P1 | **閉じ始め。** 親の撤去の所有（`Claim`）を取った時点を「閉じ始め」とする（今の `IsLeaving`） | 変えない |
| P2 | **受理の記録。** Add の先発は、受理の時に結んだ祖先の個体の列（`AdmittedParent` と、Add の途中で解決した祖先）を持つ。列の中の個体が閉じ始めた・去ったら、その Add は取り消される（今の `ThrowIfAdmittingParentLeft` を列に広げる）。受理の記録は先発が終わるまで Director が持つ | `AddFlight`、`AddSceneCore` |
| P3 | **名前だけの Add と閉じ始めた祖先。** 名前だけの Add が祖先を解決する時、その名前の個体が閉じ始めていたら、去るまで待ってから次の世代として作る（今は閉じ始めた祖先の下に子を作りうる） | `AddSceneCore` の祖先の loop |
| P4 | **木の drain。** 親の撤去は、自分の相に入る前に、(i) 現役の子孫を取って 3 相で落とし、(ii) ロード中の子孫には回収を予約し、(iii) 子孫が辞書に 1 つも無く、列にこの親を持つ受理済みの Add が 0 になるまで、frame ごとに (i)〜(iii) を繰り返す | `RemoveSceneCore` |
| P5 | **Remove の戻り（C3）。** Remove は、対象が撤去中・保留・取消の後でも、対象の `Ended` まで戻らない。閉鎖で終われば `ObjectDisposedException`。待ち手の取消（`waitCt`）は待ちだけを止め、撤去は続く | `UnloadSceneCore`、試作の入口 `RemoveTreeAsync` |
| P6 | **親を指す Add（C11）。** 試作の入口 `BeginAddUnder(親の寿命, 名前)`。親が現役で閉じ始めていなければ、その親に結んで受理する。閉じ始めた後・終わった後は失敗の要求を返し、同じ名前の次の親へは届けない | `SceneDirector.Operations` |

試作は frame ごとの yield で待つ（製品の形は SS-2 が決める）。

## 3. 場合と予想と判定の写し（run の前に固定）

各 test は 1 つの場合を見る。待ちは全部 frame の上限（120）つきで、上限に達したら診断（状態・所有・受理の残数）を出して失敗する。

**判定の語。** `成立` = 予想した順序が通り、親の Remove が「子孫 0・受理済み 0・各個体の `Ended` が期待の理由」の後に戻った。`不成立` = 予想した順序が 1 つ以上通らず、止まった所か漏れた個体を示せる。`判定不能` = 組み立てが作れない、または同じ head の 2 回の run で結果が違う。`未実行` = run に含めなかった。**timeout と、辞書から外れただけの事は成功に数えない**（`Ended` の理由・AfterUnload のフック・Removed の通知を見る）。予想と違う結果は、下の「外れた時の答え」に写す。

### 3.1 今の機構の観測（試作なし。B は baseline）

| # | 場合 | 予想 | 外れた時の答え |
|---|---|---|---|
| B1 | 親 P の Remove の時、OnDemand の子 C が締切の後のロード中 | Remove は C の終わりより先に戻る（C は後で回収予約で消える） | 今も木の待ちがある。program §2.3 の前提が誤り |
| B2 | 子 C の Add が P に受理され、Factory の中にある時に P を Remove | Remove は C の要求の決着より先に戻る | 同上 |
| B3 | P が PreUnload のフックで止まっている間に、名前だけで C を Add | C は閉じ始めた P の下に作られる（C6 の「閉じ始めた個体は子を受け取らない」が今は成り立たない） | 今も名前だけの Add は閉じ始めた親を避けている |
| B4 | ロード中の P を Remove | 保留を立てて、P の終わりより先に戻る（C3 の差） | 今も C3 が成り立つ |
| B5 | P の Add（先発）と、P の NecessaryAlways の子 N への明示の Add が合流し、P の先発の token だけを取り消す | P も N も取り消され、N の明示の Add は例外なく戻る（N の要求が P を求めていても、先発の取消が木を止める。R2-1） | 今も明示の要求が残れば生成は続く |
| B6 | 締切の後に Add の token を取り消す | 個体は Ready まで進んで残り、Add は正常に戻る（R2-2 の「締切の後に需要が消えた」の今の答え） | 今も締切の後の取消が個体を外す |
| B7 | 子 C の Unity の unload が例外を投げる時に P を Remove | Remove は例外で終わり、C は `Unloading` のまま辞書に残り、`Ended` は来ない。P は Stable で所有が外れる。その後の同じ名前の C の Add は C の通過待ちで止まる（R2-6） | 今も解放の失敗の後に同じ名前を作り直せる |

### 3.2 試作の上の場合（P1〜P6 を立てる）

| # | 場合（program の (a)〜(f) と owner の項目） | 予想 | 外れた時の答え |
|---|---|---|---|
| K1 | (a) 親を指す Add と同名再生成: P1 の Remove の後と、P2 ができた後に、P1 を指して C を Add。名前だけの C の Add を P1 の閉じ始めの後に出す | P1 を指す Add は両方とも失敗し、P2 の下に C を作らない。名前だけの Add は P1 の終わり（Removed と資源の解放）の後に P2 と C を作り、P1 の Remove はこの Add を待たない（R2-5 の対） | 不成立。受理の記録を名前で引いている所がある |
| K2 | (b) 閉じ始めと受理の競合: C の Add が P に受理され、(1) Factory の中、(2) 登録直後の None、(3) PreLoaded の通知の中、(4) 締切の後の Unity ロード中、の各時点で P の Remove が始まる。(5) P の PreUnloading の通知から同期で P を指す Add を出す | (1)〜(4) とも、P の Remove は C の要求の決着と C の終わりの後に戻り、P の個体は作り直されない。(5) は拒まれる | 不成立。drain が受理済みの要求を数えていない時点がある |
| K3 | (c) 3 階層: P > C > G。G は C に受理され締切の後のロード中、C は Stable | P の Remove は G・C の終わりの後に戻る | 不成立。drain が孫の受理を見ていない |
| K4 | LoadType の 3 経路: (1) NecessaryAlways の子 N が締切の後のロード中に、ロード中の P を Remove。(2) IncrementalAlways の子 I が Unity ロード中（P は Stable）に P を Remove。(3) OnDemand は K2・K3 | (1) Remove は P と N の終わりの後に戻る。(2) Remove は I の終わりの後に戻る（I の保留は I の Add が消費しないので、drain が Stable に着いた I を取る） | (2) が止まれば、保留の消費を「個体が Ready に着いた時」へ移す（SS-2）前に C6 は書けない |
| K5 | (d) フックの中の循環: (1) N の `OnStabled` が親 P の Stable を待つ。(2) C の `OnLoaded` が P の Remove を await する（P は C を drain で待つ）。(3) C の `OnLoaded` が自分の Remove を await する | (1) 試作に関係なく P の Add が止まる（子の処理を await してから親の OnLoaded。R2-4）。(2)(3) は試作でだけ止まる（今は Remove が保留して戻る）。どれも、止まった所を状態・所有・受理の残数で示せる。(1)(2) は待ちを外から解くと最後まで収束する | 止まらなければ、循環の心配は今の順序では起きない。診断できなければ、SS-1 は検出の口を必須にする |
| K6 | 明示の Add と木の内部の需要: P の Remove の drain 中に、P の NecessaryAlways の子 N を名前で明示の Add | N の Add は閉じ始めた P の下に N を作り直さない（N の要求は取り消されるか、P の終わりの後の次の世代になる）。P の Remove は N の個体の終わりの後に戻る | 不成立。木の内部の個体への明示の Add が drain をすり抜ける |
| K7 | 合流の取り下げ: P に受理された C の Add の先発と合流者の一部・全部が token を取り消した時に P を Remove | 先発の取消は合流者にも取消を返す（今と同じ。合流の取り下げは試作に入れない）。どの組み合わせでも P の Remove は C の要求と個体の決着の後に戻る | 不成立 |
| K8 | 締切の後に需要が消えた: C の Add の締切の後に token を取り消し、続けて P を Remove | C は Ready に達し、drain が取って Removed で終わる。P の Remove はその後に戻る | 不成立 |
| K9 | 旧個体の終了処理と同名の次世代: P1 の AfterUnload のフックを止めている間に、名前だけで P（と C）を Add | P2 は P1 の Removed の後に作られ、P1 の Remove の戻りは P2 の生成を待たない | 不成立（R2-5 の対の片方が破れる） |
| K10 | (e) Remove の待ち手の取消: P の Remove を drain の途中で `waitCt` で取り消す | 呼び手は取消を受け、drain は続き、子孫・受理・P が全部終わる | 不成立。待ちの取消が撤去を止める |
| K11 | (f) 実体の解放の失敗: drain の中で C の Unity の unload が例外を投げる。別に drain の途中の Director の閉鎖 | Remove は C の例外で終わり、C は `Unloading` のまま残り `Ended` は来ない（B7 と同じ）。閉鎖では `Ended` が `DirectorClosed` になり、Remove は `ObjectDisposedException` で、Removed とは報告しない | C が終わったと報告されれば不成立（R2-6） |

### 3.3 既存の受け入れ test を試作の規則で流す（Q3）

- **R1（Framework）:** PR #285 の F の test（`SceneOperationTests`、`SceneOperationBoundaryTests`、`SceneDirectorTransitionTests.PlanDisplayWait_DoesNotSwitchReplacement`）を、`OSM_SPIKE_TREE_CLOSE=1` で流す。
- **R2（Game）:** PR #285 の G の test（`DistanceSeasonIntegrationTests`、`DistanceBranchClosureTests`、`DistanceSceneOperationsTests`、`SessionSeasonControllerTests`）を、同じ環境変数で流す。環境変数が立つ時、試作の `SessionSeasonController` は枝の 4 段の待ちを親の Remove 1 回に替える（`_registry`・`_tracker`・`_distance` の待ちを外す）。
- **写し:** 落ちた assert のうち、主張が「Remove（Unload）が対象の終わりより先に戻る」だけの物は `契約差（C3）` と記録し、その test のそれより後の assert は `未観測` とする。それ以外の失敗は、その AC の `不成立` とし、落ちた順序を書く。通った test は `成立`。
- 対照として同じ filter を環境変数なしで 1 回流す（試作が既定で効かない事の確認）。

### 3.4 run

- 限定 filter の `run-tests.ps1 -WithGraphics` を `watch-unity-run.ps1` 越しに流す。§3.1・3.2 は同じ head で 2 回流し、結果が違えば `判定不能`。
- 合否は step と XML で読む。強制停止した run は成功の証拠にしない（[Harness README](../../tools/Harness/README.md#unity-の-run-を見張る)）。

## 4. 結果

（run の後に書く）

## 5. 記録と生の証拠の照合

（run の後に書く）

## 6. SS-1・SS-2 への入力

（run の後に書く）
