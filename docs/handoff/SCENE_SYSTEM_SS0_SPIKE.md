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
- evidence の取得案内・状態: ローカル固定済み（未昇格）。task `ss0-scene-tree-spike`。取得案内は main checkout の `artifacts/ss0/evidence-guide.md`（git 管理外）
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

### 3.5 run の後に足した場合（固定の後の追加）

1 回目の run の後、P4 の drain が「自分を対象にした Add を持たない個体の保留」を取りにいく形で K4 (2) を通している事に気づき、同じ個体を親を介さずに直接 Remove する場合を足した。予想と写しは run の前（commit `567bf41e`）に置いた test の中の記録だけで、§3 の表の固定の後である。

| # | 場合 | 予想 | 外れた時の答え |
|---|---|---|---|
| K12 | 締切の後のロード中に直接 Remove する。(1) IncrementalAlways の子、(2) NecessaryAlways の子、(3) 子の Add が祖先として自動で作った親。今の機構と試作の両方 | 今の機構: 保留は消費されず、個体は Stable のまま `Ended` が来ない。試作: P5 の Remove が戻らない | 消費されれば、program §13 の「祖先や NecessaryAlways の子の保留」の疑いは外れる |

## 4. 結果

### 4.0 実行環境の確認

- Unity 6000.6.9f1（`D:\UnityEditor`）、ライセンス・package・`run-tests.ps1` と `watch-unity-run.ps1` は使えた。Library の無い新しい worktree の初回 import は約 9 分。
- 全 run は `-WithGraphics` の限定 filter。強制停止は 0 回（全 run で `forcedStop` 偽、Unity は自然終了）。

| run | head | filter | 環境変数 | step | total / passed / failed |
|---|---|---|---|---|---|
| spike4 | `79b1a362` | `SceneTreeCloseSpikeTests` | なし | passed / exit 0 | 18 / 18 / 0 |
| spike5 | `79b1a362` | 同上 | なし | passed / exit 0 | 18 / 18 / 0 |
| k12a | `567bf41e` | 同上（K12 を含む） | なし | passed / exit 0 | 19 / 19 / 0 |
| k12b | `567bf41e` | 同上 | なし | passed / exit 0 | 19 / 19 / 0 |
| r1off | `79b1a362` | R1（§3.3） | なし | passed / exit 0 | 14 / 14 / 0 |
| r1on | `79b1a362` | R1 | `OSM_SPIKE_TREE_CLOSE=1` | failed / exit 1 | 14 / 11 / 3 |
| r2off | `79b1a362` | R2（§3.3） | なし | passed / exit 0 | 29 / 29 / 0 |
| r2on | `79b1a362` | R2 | `OSM_SPIKE_TREE_CLOSE=1` | failed / exit 1 | 29 / 19 / 10 |

- 同じ head の 2 回（spike4 と spike5、k12a と k12b）で、test の結果と test が書いた記録の行（`SS0 ...`）は全部同じだった。`判定不能`（run ごとの違い）は無い。
- spike の 1〜3 回目（記録だけ。証拠に入れない）は test の側の誤りで落ちた: 要求の完了の前に `Target` を待った（`Target` は要求の完了で読める）、待ち手の取消の試作の書き方、前の test が残した未観測の例外が GC の finalizer の log で後の test を落とした。どれも製品の振る舞いの観測ではないので、test を直して流し直した。
- r1off・r2off は環境変数なしで全部通った。試作は既定で効かない。

### 4.1 今の機構（B）

| # | 判定 | 観測 |
|---|---|---|
| B1 | 成立（予想どおり） | 親の Remove は、締切の後にロード中の子 C が辞書に残り `Ended` 未完了のまま戻った。C は後で回収予約で Removed |
| B2 | 成立 | 受理済みの C の要求が未決着のまま親の Remove が戻った。取消を見ない PreLoad の後、C の Add は `InvalidOperationException`（"Parent scene is no longer managed: P"）で失敗した。親の閉鎖という理由では返らない |
| B3 | 成立 | 閉じ始めた P（`PreUnloading`・所有あり）の下に、名前だけの Add が C を作った。その後 C は `Invalid scene state transition: PreUnloading → Loading` の例外で失敗し、回収された。C6 の「閉じ始めた個体は子を受け取らない」は今は成り立たない |
| B4 | 成立 | ロード中の P の Remove は保留を立てて、P の終わりの前に戻った |
| B5 | 成立 | P の先発の token の取消で P が止まり、P を祖先として求める N への明示の Add は、例外なく、個体なし（`Target` が null）で戻った（R2-1 の今の答え） |
| B6 | 成立 | 締切の後の token の取消は無視され、Add は正常に戻り、個体は Stable で残った（R2-2 の今の答え） |
| B7 | 成立 | 子の Unity の unload の例外で親の Remove は失敗し、C は `Unloading` のまま辞書に残り `Ended` は来ない。P は Stable で所有は外れた。同じ名前の C の Add は 120 frame の間、C の通過待ちで止まり続けた（R2-6） |

### 4.2 試作（K）

| # | 判定 | 観測 |
|---|---|---|
| K1 | 成立 | 閉じ始めた P1 を指す Add は失敗（`Target` null）。名前だけの Add は P1 の閉じ始めの後に出しても P1 の下に子を作らず、P1 の Removed（資源の解放の後に出る通知）の後に P2 と C を作った。P1 の Remove はこの Add を待たずに戻った（戻った瞬間、この Add は未決着）。P2 ができた後の P1 を指す Add も失敗し、P2 の下に C は無い |
| K2 | 成立 | Factory の中・登録直後の None・PreLoaded の通知の中・締切の後の Unity ロード中の 4 時点とも、親の Remove が戻った瞬間に C の要求は決着し、C は辞書に無く、受理の記録は 0。親は作り直されない。Factory の中は C の要求が取消（個体なし）、他の 3 つは C が Stable に着いてから drain が取り、要求は正常に戻って `Ended` は Removed。P の PreUnloading の通知から同期で出した P を指す Add は拒まれた |
| K3 | 成立 | 孫 G（C に受理、締切の後のロード中）がある時、P の Remove は G・C の Removed の後に戻った |
| K4 | 成立 | (1) NecessaryAlways の子 N のロード中にロード中の P を Remove すると、P と N の Removed の後に戻った（P の保留の消費から drain が N を取る）。(2) IncrementalAlways の子 I のロード中に P を Remove すると、I が Stable に着いた後に drain が I を取り、I の Removed の後に戻った（I の保留は誰も消費しないので、drain が取らなければ止まる。K12 を参照） |
| K5 | 成立（停止は予想どおりで、診断できた） | (1) N の `OnStabled` が P の Stable を待つと、試作に関係なく P の Add が止まった（P は `WaitLoadChildScene`、N は Stable で `OnStabled` が未完了）。Remove も保留して止まる。外から待ちを解くと最後まで収束した。(2) C の `OnLoaded` が P の Remove を await すると、試作でだけ止まった（P は所有あり、C は `WaitLoadChildScene`・保留・回収予約、受理の記録は C←P）。今の機構では Remove が先に戻るので止まらない。フックの待ちを取り消すと収束した。(3) C の `OnLoaded` が自分の Remove を await すると、試作では止まった（C は保留のまま）。取り消すと収束した |
| K6 | 成立 | drain 中に P の NecessaryAlways の子 N を名前で明示に Add すると、N は閉じ始めた P の下に作り直されず、P の Remove は旧 N の Removed の後に戻った。その Add は P の終わりの後に **P2 と N2 を作った**（木の内部の子への名前だけの Add が、閉じた親の次の世代を作る） |
| K7 | 成立 | 先発だけ・全員の取り下げでは、先発と合流者に取消が返り C は CancelCleanedUp。合流者だけの token は無視され（合流者の token は今の code では使われない）、その後の P の Remove の drain が C を取り消した時、先発と合流者は **正常に戻った**（C は Ready に達していない）。どの組でも P の Remove は両方の要求の決着と C の終わりの後に戻った |
| K8 | 成立 | 締切の後に token を取り消した C は Stable に着き、drain が取って Removed。P の Remove はその後に戻った |
| K9 | 成立 | P1 の AfterUnload のフックを止めている間の名前だけの Add は、P1 の Removed の後に P2 を作り、P2 の生成の時点で P1 の Remove は戻っていた |
| K10 | 成立 | drain 中に Remove の待ち手を取り消すと、呼び手は `OperationCanceledException` を受け、drain は続いて C・P は Removed、所有・進行中の操作・受理の記録は 0 |
| K11 | 成立 | (1) 子の Unity の unload の例外で、Remove は例外で終わり、C は `Unloading` で残り `Ended` 無し、P は Stable で `Ended` 無し、Removed の通知は 0（B7 と同じ。試作は解放の失敗を正常の終わりと報告しない）。(2) drain 中の Director の閉鎖では、Remove は `ObjectDisposedException`、P・C の `Ended` は `DirectorClosed`、Removed の通知は 0 |
| K12 | 成立（予想どおり） | 今の機構: 3 種とも保留が立ったまま個体は Stable で残り、`Ended` は来ない（Remove は先に戻った）。試作: 3 種とも P5 の Remove が戻らない。**program §13 の「祖先や NecessaryAlways の子として作られた個体の保留が消費されるか」は、消費されない（IncrementalAlways も同じ）** |

### 4.3 既存の受け入れ test を試作の規則で流した結果（Q3）

**R1（Framework、実 Director）。** 14 件のうち 11 件が通った。落ちた 3 件は全部、ロード中の相手への Remove を `await` してから、その相手のロードのゲートを開ける test だった。C3 では Remove が対象の終わりまで戻らないので、test 自身が待ちを作って 180 秒の timeout になった。

| test | AC | 写し |
|---|---|---|
| `SceneOperationBoundaryTests.OnDemandChild_JoinsEndsAndReenters` | AC6 | 契約差（C3）。`await deferred.Request` の後の assert は未観測 |
| `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload` | AC2 | 契約差（C3）。`await successorRemove.Request` の後は未観測 |
| `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval` | AC3 | 契約差（C3）。保留の繰り返しの `await deferred.Request` の後は未観測 |

**R2（Game）。** 29 件のうち 19 件が通った。`SessionSeasonControllerTests`（13 件）は偽の controller と手で出す終端の event で組み立てる test で、試作の Director を通らない。環境変数で 4 段の待ちを外した `SessionSeasonController` だけが効くので、**Q3 の証拠に数えない（判定不能）**。落ちた 4 件（major Event の 4 件）は、偽の controller が木を閉じないので Event の終端の前に Summer を作った物である。

実 Director を使う 15 件（`DistanceBranchClosureTests` 6、`DistanceSceneOperationsTests` 4、`DistanceSeasonIntegrationTests` 5）の結果:

| test | AC | 写し |
|---|---|---|
| `DistanceBranchClosureTests.CloseDuringFactory_RejectsLateRegistration`、`CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild`、`CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel`、`CloseAtPreLoaded_StabledCancel_ReclaimsChild` | AC9 | 成立。枝の待ちを親の Remove 1 回にしても通った |
| `DistanceBranchClosureTests.Closed_RejectsSameSeasonBeforeNoOp` | AC7 | 成立 |
| `DistanceSceneOperationsTests` の 4 件 | AC1・3・4 | 成立（枝の閉じ方を通らない） |
| `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry` | AC1 | 契約差（C3）。距離の Remove が保留で戻るのを待つ所で止まる |
| `DistanceSeasonIntegrationTests.RepeatedVisits_KeepOnlyLiveTargets` | AC5 | 契約差（C3）。保持圏外の Tick の間、距離の Remove が戻らないので、未復帰の要求の数が 1 ではなく 2 |
| `DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell`、`CanceledSwitch_ReentryWaitsForOldBranch`、`OriginReturnsAsDistanceCell_WaitsForSecondLifetime`、`DistanceBranchClosureTests.DisposeBeforeRequestReturns_FailsSwitch` | AC4・AC5・AC7 | **不成立（§3.3 の写しのとおり）。** 落ちた assert は「セルのロードを止めたまま、季節の親が辞書から外れるのを待つ」途中の状態で、C6（親は子の終わりの後に終わる）の逆を求める。止まった時の状態は全部「`Season_Spring` が Stable で所有あり、セルが `Loading`、Summer は未生成」で、試作の停止・漏れは示していない。この後の assert（Summer の生成の前に旧枝の残件が 0）は未観測 |

C3 の契約差は §3.3 で写しを決めてあった。親が先に外れる途中の状態は、写しの決めの時に C3 以外の契約差として挙げていなかったので、規則どおり `不成立` と書く。SS-2 は、これらの test の途中の assert を C6 の順に書き直してから、AC4・AC5・AC7 の成立を確かめる必要がある。

## 5. 記録と生の証拠の照合

- 生の証拠: 8 run の `results.xml`・`step.json`・`unity.log`・`watch-summary.json` と run の表（`runs.txt`）を、Artifact Storage の task `ss0-scene-tree-spike` に `evidence stage` でローカル固定した（`locality: local`、未昇格）。取得案内は tracked の外（main checkout の `artifacts/ss0/evidence-guide.md`）に置いた。
- §4 の表の件数・test 名・`SS0 ...` の記録の行は、上の XML から機械で抜き出して照合した（spike4 と spike5、k12a と k12b の記録の行は一致）。
- 照合は本書の担当が 1 回行った。独立の照合は行っていない。

## 6. SS-1・SS-2 への入力

### 6.1 Q1・Q2 の答え

**C6・C11 は、個体の手順（§6 の B）を先に切り出さずに、今の機構の上に置ける。** 試作は既存の 3 file への小さな差し込み（`Loading` 34 行・`Unloading` 26 行・`Operations` 7 行の変更）と、別の partial（286 行）で、K1〜K11 が全部通り、2 回の run で同じだった。B を先に切り出す必要はない。**SS-5 の B の部分を SS-2 の前へ動かす必要はない。**

ただし、次の 3 つは C6・C3 を書く前提であり、責務の分離ではなく調停の中の規則の追加である。

1. **保留の消費を「その個体を対象にした Add」から「個体が Ready に着いた時」へ移す事は、SS-2 ではなく C3 の前提（SS-1）である。** K12 のとおり、自分を対象にした Add を持たない個体（IncrementalAlways の子、NecessaryAlways の子、祖先として作られた個体）の保留は消費されない。C3（Remove は対象の終わりまで戻らない）を入れると、この 3 種への直接の Remove は戻らなくなる。試作の drain は親の Remove の中でだけこれを拾った（K4 (2)）。
2. **受理を「祖先の個体の列」に結ぶ事（P2）。** 今の `AdmittedParent` は直接の親 1 つで、OnDemand の子にしか付かない。名前だけの Add が祖先を解決した後に、その祖先が閉じ始める場合（B3）を拾うには、解決した祖先を全部持つ必要があった。
3. **名前だけの Add が閉じ始めた祖先を「去るまで待って次の世代を作る」（P3）。** これが無いと閉じ始めた親の下に子を作り、内部の不正な状態遷移で失敗する（B3）。

drain（P4）は frame ごとの照合で書いた。製品では、終わりの通知（`Ended`、受理の記録の決着）を待つ形にできる見込みだが、K12 の 1 を先に直さないと通知の来ない個体が残る〔推論〕。

### 6.2 公開 API への影響

- **親を指す要求の入口が要る（C11）。** 試作では親の寿命（`ISceneLifetime`）と名前で足りた。親の個体の参照が、子の要求の受理の相手になる。閉じ始めた後・終わった後の拒否は、発行の呼び出しの中で同期に決められた（K1・K2 (5)）。
- **Remove の待ち手の取消（token）は、待ちだけを止める形で書けた（K10）。**
- **フックの中から Remove を await する使い方は、C3・C6 で停止になる（K5 (2)(3)）。** 今は Remove が先に戻るので止まらない。新しい入口は、(a) 自分か祖先の Remove をフックの中から await する事を禁じて検出する、(b) そうした Remove を「待たない要求」として返す、のどちらかを決める必要がある。SampleGame のフックの中にこの形の await は見つからなかった（`grep` で `await ...UnloadScene(` は driver と season controller だけ）。
- 名前だけの Add は、木の内部の子（NecessaryAlways）に向けても次の世代の親を作る（K6）。C11 の「名前だけの Add は防がない」が、内部の子への明示の Add にも及ぶ事を、契約の文に書く必要がある。

### 6.3 Ready / Ended の意味への影響

- **今の「Unload が取り消したロードは Add を正常に戻す」規則は C2 と両立しない。** K7 の合流者だけの取り下げの後、親の drain が C を PreLoading で取り消すと、先発と合流者は正常に戻った（C は Ready に達していない）。B2 では同じ場面の理由が `InvalidOperationException` になる。新しい入口は、親の閉鎖・取消の掃除を「Ready に達せず終わった」理由として区別して返す必要がある（§4.2 の互換の表で、旧い member にこの戻り方を残すかを決める）。
- **K2 の 3 時点では、受理された子は Ready に達してから drain で外れ、要求は正常に戻った。** C2 の「到達の事実」の読みで矛盾は無い。戻った時に個体がもう無い事が普通に起きる。
- **解放の失敗は `Ended` を出さない（B7・K11 (1)）。** 個体は `Unloading` のまま辞書に残り、同じ名前の次の Add は止まり続ける。R2-6 の「正常な終わりは資源の解放まで」は今も試作でも守られている（Removed と報告しない）が、**終端の無い残留** になる。SS-2 の A1 は、解放の失敗を `Ended` の理由（例: 解放の失敗）として出し、同じ名前の再生成を許すか拒むかを決める必要がある。閉鎖は `DirectorClosed` で区別できた（K11 (2)）。

### 6.4 親個体を指す要求の契約への影響

- 受理の線形化点を「発行の呼び出しの中の照合」に置き、照合の相手を「親の閉じ始め（撤去の所有を取った時）」にすれば、K1・K2 の全時点で旧世代へ漏れず、次の世代へも届かなかった。
- 受理の記録は **先発が終わるまで** Director が持つ必要がある（drain の数え先）。AddFlight の寿命と同じで足りた。
- 親を指す Add と名前だけの Add が同じ名前で同時に飛ぶ時（別の世代）は、試作では拒んだ（今の `_inFlightAddScenes` が名前に 1 つ）。SS-1 は、名前ごとの先発を 1 つに保つか、世代ごとに持つかを決める。

### 6.5 取消・合流・生成の需要の契約への影響

- **R2-1:** 今は、先発の token が木の生成を止める（B5）。祖先を求める子の明示の要求が残っていても止まり、その要求は個体なしで正常に戻る。合流者の token は使われていない（K7）。「求める要求が 0 になった時だけ取り消す」は、今の機構（先発の `linkedCts` を組の `LoadCts` に共有する）の上には無い。需要の数え方を SS-1 で新しく持つ必要がある。数える単位は「個体」で、外部の要求と木の内部の需要（祖先・NecessaryAlways・IncrementalAlways）を足した物になる。
- **R2-2:** 締切の後の取り下げは今は無視され、個体は残る（B6）。親の閉鎖の drain は、締切の後に需要が消えた個体を Ready の後に取って終わらせた（K8）。「Ready の後に外す」案は、木の閉鎖の中では今の機構で成り立つ。単独の個体で需要が全部消えた時に同じ事をするかは SS-1 が決める。
- 合流の一部・全部の取り下げの後でも、親の Remove の収束は崩れなかった（K7）。

### 6.6 SS-2 の実装可能性

- **C6 は今の機構の上で実装できる見込みが高い。** 受理の 4 時点、3 階層、LoadType の 3 経路、待ち手の取消、閉鎖で、親の Remove は「子孫 0・受理 0」の後に戻った。
- **SS-2 の前に必要な事:** 6.1 の 1（保留の消費の場所。C3 を入れる SS-1 で）、R1 と R2 の既存の test のうち C3・C6 の逆の途中の状態を言明する物の書き直し（§4.3 の 7 件）。
- **有限性:** 外部の I/O とフックが戻る前提の下で、全場合の待ちは有限だった。戻らない場合（K5）は、状態・所有・受理の記録の 1 行で止まった所を示せた。SS-2 の受け入れ条件の診断は、この 3 つの写し（辞書の状態と印、撤去の所有、受理の記録と祖先の列）で足りる見込み。
- **季節の枝の 4 段の待ちを 1 回にする事（Q3）:** AC9 の 4 件と AC7 の 1 件は、親の Remove 1 回で通った。AC1・AC5 は C3 の契約差、AC4・AC5・AC7 の 4 件は途中の assert が C6 の逆で、成立を確かめるに至っていない。major Event・companion の枝は、偽の controller の test だけで、実 Director では確かめていない。

### 6.7 責務分離を先行させる必要性

**先行させる必要はない。** 試作は B（個体の手順）にも C（実体）にも手を入れず、A（寿命の調停）の中の規則（受理の列、閉じ始めた祖先の待ち、drain、Remove の待ち）だけで書けた。ただし、A の印の書き手は試作でさらに増えた（drain の中で `CollectLoadedDescendants` を繰り返し呼び、回収予約と保留を何度も立てる）。SS-2 は、保留・回収予約・受理の記録を誰が立てて誰が消すかを 1 つの表にしてから実装するのがよい〔推論〕。SS-5 の構造の整理の入力にもなる。

### 6.8 確かめていない事

- 製品の Addressables・Content Directory の I/O（test の I/O の差し替えだけ）、表示つきの Remove、遷移計画（`CreateTransitionPlan`）を持つ個体の drain。
- 親を指す Add と名前だけの Add の同時の別世代（試作は拒んだだけ）。
- major Event・companion・Lighting の実 Director での枝の閉じ方。
- 製品の drain を通知で書いた時の有限性（試作は frame の照合）。
- 独立の照合（§5）。
