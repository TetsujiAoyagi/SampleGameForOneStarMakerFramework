# Update の活性化の gate: Director の事実を読む

## 0. メタデータ

- type: slice
- status: `D`（保存・引渡しの確認と harvest を完了。§9）。全回帰ゲートは最終の head `a835d99d` で **通過**、判定 C は implementation head `ed632bdf` で GO。残りは owner のマージ判断と、マージの後の task の終了
- branch: `claude/update-activation-gate` / PR base: `develop`
- implementation base commit: `3ff6c35904a1965fad68ecbd0d9ed724ca92ecc7`（2026-12-20、判定 C の後に `develop` を取り込んだ。Scene System の SS-4（PR #308）の後。前の base は `a64b9fe0`。経緯は §6 の base の更新）
- implementation head commit: `ed632bdf6af99aeb1355aa4cbdc8951ec8246f0f`
- A3 凍結記録: revision 2 で凍結（owner、2026-12-20。指示は「レビューのコメントにある通りしてくれるなら凍結する」）。revision 2 は、PR #311 の一次レビュー（2026-12-19 15:18 のコメント。revision 1 の head `e3ba77a8` を読んだ）が「凍結の revision に足す 3 行」とした 3 つ（AC2 の写しの位置づけ、`TransitionSceneState` の comment に残る `VfxSystem` の依存、patch P0）を足し、未決事項を同レビューの 2 にある範囲の限定で閉じた版である。目的の欄の文言と、他の条件は revision 1 と同じ。採否は §5.1 の表の最後の 4 行
- risk: `normal`（変えるのは `UpdateSystemHost` の中の判定と、`SceneDirector` の internal の読み口 1 つ、test。公開 API、asmdef、所有者・寿命、`SceneState`、`SceneEvent`、Scene の寿命の調停、並行処理を変えない。gate が開く時点は、I1 に名指しした例外を除いて、今より早くならない事を I1 と AC2 で固定する）
- owner: root
- created: 2026-12-19
- expires: 2027-01-31 または置換 revision。期限までに凍結されなければ、SS-4 の計画（`SCENE_SYSTEM_SS4_TRANSITION_CONTRACT.md`）が「SS-4 の後の、寿命の調停を今の契約のまま直す slice」と呼んでいる slice の計画へ、§2〜§5 を 1 項目として移してから本書を削除する
- harvest to: `docs/updater/UPDATER_CURRENT_SPEC.md` の「Runtime 側の役割」の `UpdateSystemHost` の節（gate が何を読むか）。`docs/handoff/SCENE_SYSTEM_PROGRAM.md` §2.6 の UpdateSystem の行（参照している行番号と「名前の集合」の記述）は、program の次の revision が直す
- Phase A snapshot の取得案内・状態: 不要（Git 外の補助 file は無い。入力は base commit と本書だけ）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 確認済み。今の head（`ed632bdf`）の判定 C の bundle は、取り直しの判定 C の session が 2026-12-20 に Artifact Storage の task `update-activation-gate` へ `evidence stage`（locality local）し、別 process の fetch で status passed・file 数一致（63 件）を確かめた。取得案内は主の checkout の `artifacts/handoff-guides/update-activation-gate/judge-c-evidence-ed632bdf.md`（git 管理外）。前の head `ff01ee83` の bundle（同じ置き場の `judge-c-evidence-ff01ee83.md`）は、今の判定に再利用していない。全回帰ゲートの Evidence も確認済み（ローカル固定済み（未昇格）。Phase D の session が stage し、別 process の fetch で確かめた。取得案内は同じ置き場の `full-regression-gate-evidence-a835d99d.md`。§9）
- C' blind bundle の取得案内・状態: 未生成（`risk: normal` で独立レビューと証拠の監査を省く）
- 引継ぎ票: Phase D の保存・引渡し確認と harvest は済み（§9）。本書は harvest の後に削除する。次は owner のマージ判断。マージの後、owner の完了の指示を受けた担当が `workflow-task.ps1 end`（task `update-activation-gate`）を記録する。push と PR の状態ブロック・本文の要約の更新は進行役が行う。引き渡さないもの: 無い

現在の承認は、revision 2 の凍結と、その後の Phase の進行まで（owner、2026-12-20）。凍結はマージを承認しない。
今の差分は §3 の 8 file と新しい test file の `.meta`、本書、`docs/README.md` の 1 段落である。asset、asmdef は変えていない。
この計画は Unity で何も実行せずに書いた。行番号と呼び出し元は base commit の source を読んで確かめた。不具合が実際に起きる事は、PR #309 の branch（`claude/scene-lifetime-spike`）の test `AnalysisCounterexampleTests.Quarantine_DoesNotBlockUpdateActivation(True)` が、今の規則でも試作の規則でも落ちる、という同 PR の run の記録に依る（本書の書き手は run していない）。

## 1. 目的と対象外

- 目的: 1 つの Scene の実体の解放が失敗した後、Director を閉じるまで、どの Scene の新しい Update Element も動き始めなくなる不具合を無くす。原因は、`UpdateSystemHost` が「遷移の途中の Scene が在るか」を、`SceneDirector` の通知を名前ごとに積み上げた自分の写しで判定している事にある。写しは、終わりの通知を出さない終わり方が 1 つでも在ると古いまま残る。写しを捨て、gate が判定のたびに `SceneDirector` へ直接たずねる形にする。恩恵を受けるのは、解放の失敗（Addressables の unload の例外など）の後も動き続けるゲームと、次に Scene の終わり方を足す・変える実装の担当である（終わり方を足すたびに「gate のための通知」を出し忘れない、という約束が要らなくなる）。
- 利用者: `なし`
- 対象外:
  - gate を Scene ごとに分ける事（今は、どれか 1 つの Scene が遷移の途中なら、全部の新しい Element の活性化を止める。`SCENE_SYSTEM_PROGRAM.md` §2.6 が前提として記録し、距離セルがロードを続ける間に止まり続けるかは同 §13 で未測定）。本書は「全体で 1 つの gate」という今の意味を変えない
  - 解放に失敗して終わった Scene 自身の Element と GameObject の扱い（実体が残るので、既に動いている Element は今と同じく動き続ける）
  - Framework の想定外の失敗で撤去の flow が途中で抜け、状態が `Unloading` などのまま残った Scene（今も gate は閉じたままで、本書の後も同じ。隔離ではなく、終わっていない個体である）。1 つだけ差が出る。`PreUnloading` の通知の後、状態が `Stable` を離れる前（ViewOut の窓）で flow が抜けて所有が外れた場合は、今は閉じたまま、本書の後は開く。閉鎖の他にこの窓で投げる経路は base commit に見つかっていない（片付けの例外は `RunCleanup` が全部受ける）
  - Tick の中で 1 つの Element が投げた例外の隔離（PR #265。変える file が重ならない。同 PR は `UpdaterDriver.cs`・`SequentialUpdateExecutionBackend.cs` と `UPDATER_CURRENT_SPEC.md` の別の節）
  - Scene の寿命の調停（保留、取消の掃除、3 相の撤去、隔離そのもの）。`SceneDirector` の手順は 1 行も変えない
  - `SceneEvent` の種類と、通知を出す所。製品の code で `OnSceneEvent` を購読しているのは `UpdateSystemHost` と `VfxSystem`（`VfxSystem.cs` 168 行）で、他に Editor の検証の probe（`SampleGameUnitPlayProbe.cs` 467 行）が在る。`VfxSystem` と probe が受け取る通知は変えない
- 現況（base commit の source）:
  - `UpdateSystemHost.cs`（148 行）は、名前の集合 `_unstableSceneIds`（20 行）を持つ。`OnSceneEvent`（113〜131 行）と `TrackSceneStability`（133〜146 行）が通知で出し入れする。`StateChanged` は、状態が `Stable` か `AfterUnloading` なら外し、それ以外なら入れる。`Added`・`Removed`・`CancelCleanedUp` は外す。`StateChanged` で `AfterUnloading` が届く事は無い（`TransitionSceneState` を呼ぶ状態は `Loading`・`Loaded`・`WaitLoadChildScene`・`Initializing`・`Stable`・`Unloading`・`Unloaded`・`LoadCanceled` の 8 つで、手で出す通知は `PreLoading`・`PreLoaded`・`PreUnloading`・`PreUnloaded` の 4 つ）。この枝は使われていない
  - `TryConsumeActivationRequest`（51〜63 行）は、Director が未接続か、要求の印 `_activationRequested` が無いか、集合が空でなければ false を返す。true を返す時に印を下ろす。製品の code で呼ぶのは `UpdaterDriver.Update`（33 行）だけで、true の時に `Coordinator.ActivatePendingRegistrations()` を呼ぶ
  - 印は欄の初期値が true（22 行）で、立てるのは 3 か所: `UpdateSystemRuntime.RegisterElement`（51 行。登録が成功した時）、`BindSceneDirector`（77 行）、`Added` の通知（123 行）。`UpdateBehaviourAdapter` は `Awake` で `UpdateSystemRuntime.RegisterElement` を呼ぶ（29 行）
  - `SceneDirector` で個体が終わる所は 7 つある。通知との対応は次のとおり

    | 終わり方 | 場所 | 状態の通知を出した後か | 終わりの通知 |
    |---|---|---|---|
    | 撤去（`Removed`） | `SceneDirector.Unloading.cs` 502 行 | はい | `Removed`（512 行） |
    | 取消の掃除（`CancelCleanedUp`） | 同 722 行 | はい | `CancelCleanedUp`（726 行） |
    | **解放の失敗（`ReleaseFailed`）** | `SceneDirector.TreeClosure.cs` の `Quarantine`（752〜780 行。呼ぶ所は `Unloading.cs` の 445・492・694・713 行） | **はい** | **無い** |
    | 未登録のまま終わる（2 か所） | `SceneDirector.Instances.cs` の `EndUnregistered`（1238 行）、`TreeClosure.cs` 386 行 | いいえ（組を作る前） | 無い（集合に入っていない） |
    | Director の閉鎖（2 か所） | `SceneDirector.cs` 403・415 行 | 場合による | 無い（閉鎖の後は通知を出さない） |

  - `Quarantine` は、個体を `ReleaseFailed` で終わらせ、組を名前の辞書 `_currentScenes` に残し、撤去の所有を外す。通知は出さない。だから、解放に失敗した Scene の名前は、集合に残り続ける（最後の状態の通知は、呼ぶ所の順に `Unloading`・`Unloaded`・`LoadCanceled`・`LoadCanceled`）
  - `SceneDirector.cs` の `TransitionSceneState` の comment（494〜498 行）は「外部購読者はこのイベントを見て activation 解禁可否を判定するため、SceneDirector 側で遷移通知漏れを作らないことが重要」と書いている。今の作りが、全部の出口の通知に依っている事の記録である
  - 集合は名前が key である。`BindSceneDirector` は集合を空にしない（別の Director を接続し直しても、前の Director の名前が残る）
  - アプリの終了は、`UpdateSystemHost` を破棄した後に `SceneDirector` を閉じる（`AbstractApplicationInitializer.cs` の 1152 行と 1163 行）。閉鎖した Director に host が接続したままになるのは test の中だけである
  - 閉鎖は `_currentScenes` を空にする（`SceneDirector.cs` 418 行）
  - 撤去の 3 相は、所有（`pair.Claim`）を取った executor だけが進める。`PhasePreUnload` を呼ぶ所は 2 つ（`Unloading.cs` 359 行、`TreeClosure.cs` 618 行）で、どちらも先に `TakeClaim` している（`Unloading.cs` 261 行、`TreeClosure.cs` 583 行、取消の掃除の中の Active な子は `Unloading.cs` 620 行）。`PhasePreUnload` は、`PreUnloading` の通知を出した後、ViewOut の間は lifecycle の状態が `Stable` のままである（412〜420 行）
  - gate を読む test は 2 件である。`UpdateSystemHostTests.TryConsumeActivationRequest_BeforeSceneDirectorBinding_ReturnsFalse` と、`InputManagerTests` の 1 件（`InputManagerTests.cs` 137〜161 行）。後者は Director を作らず、private な欄 `_sceneDirectorBound` を reflection で true にして gate を開く（151〜152 行）。ロードの間・撤去の間に gate が閉じる事を言明する test は無い
  - 群の締切は、根の Unity のロードを始める前に立つ（`SceneDirector.Loading.cs` 1486〜1494 行）。締切の後の `Remove` は Ready まで遅らせて通常の撤去になる。取消の掃除へ入るのは締切の前（PreLoad の間など）の `Remove` である
  - `OneStarMaker.Tests` は Editor の assembly で、`UpdaterDriver.Update` は test の中では毎 frame 走らない。test は `TryConsumeActivationRequest` と `Coordinator` を直接呼ぶ
- UC ごとの利用者の入力: `なし`（利用者の操作が無い）

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: gate の判定を「通知を積み上げた写し」から「`SceneDirector` が今持っている事実の読み取り」に替えて、解放の失敗の後に gate が開き、それ以外の時点では今より早く開かないようにできるか。
- 進める最低条件:
  - 不変条件:
    - **I1 接続している Director について、新しい gate は、今の gate が閉じている時に開かない。例外は 2 つだけである。その名前の個体が終わっている時（I2）と、別の Director を接続し直した時（AC5）。** 崩しうる経路: (a) 読み口が lifecycle の状態だけを見ると、撤去の ViewOut の間（`PreUnloading` の通知の後、状態はまだ `Stable`）に開く。(b) 読み口が、取消で `LoadCanceled` に居る組や、`Initializing` の組を「途中でない」と数える。(c) 読み口が辞書に無い組（登録の前）を見落とす。探索した境界: 今の集合に名前が入るのは状態の通知だけで、最初の通知（`PreLoading`、`SceneDirector.Loading.cs` 1292 行）は組を辞書に足した後（1280 行）に出る。撤去の最初の通知（`PreUnloading`）は所有を取った後に出る（§1 の現況）。だから「終わっていない組のうち、所有が在るか、状態が `Stable` でない物が 1 つでも在る」は、今の集合が空でない時に必ず真になる見込みである。A2 は、通知を出す 16 か所（`_sceneEventSubject.OnNext` を直接呼ぶ 8 か所と、`TransitionSceneState` を呼ぶ 8 か所）を 1 つずつ追い、破る順を作れなかった。`PhasePreUnload` へ来る経路（旧い `UnloadScene`、新しい `Remove`、Ready の後に消費する保留、生成の失敗の回収、親の撤去の cohort、取消の掃除の中の Active な子）は、どれも通知の時点でその組の所有を持つ。未確認: この対応は source の読みで、Unity で確かめていない。確かめる方法は AC2（既存の Scene の test に、今の規則の写しを test の中だけで走らせて突き合わせる）
    - **I2 終わった個体は gate を閉じない。** 崩しうる経路: 読み口が、隔離されて辞書に残った組を「途中」と数える（今の不具合と同じ結果になる）。探索した境界: 隔離は 4 か所から呼ばれ、どれも `Quarantine` を通る。`Quarantine` は `FixReleaseFailed` で個体を終わらせ、所有を外す。終わった個体を読み口が飛ばせば、4 か所とも覆う。test の fake で失敗させられるのは、Unity Scene の unload（`TestableSceneDirector.UnitySceneUnloadAction`。撤去の 436 行と取消の掃除の 685 行）と、`ReleaseScene`（`SceneOperationTestBase.DirectorAssets` に包みを渡す。既存の包み `FailingReleaseAssets` は `SceneRemovalFailureTests` の private な class）である。AC は前者の 2 か所を通す
    - **I3 公開面と、他の購読者が受け取る通知を変えない。** 崩しうる経路: 読み口を public にする、`SceneEvent` に種類を足す、通知の順を変える。探索した境界: 読み口は `UpdateSystemHost` と同じ assembly（`OneStarMaker.Runtime`）から読むので internal で足りる。`SceneDirector` の手順と通知は変えない
  - 成立条件:
    - **S1** 解放に失敗して終わった Scene が在っても、Director を閉じずに、別の Scene の新しい Element が動き始め、既に動いている Element は動き続ける
    - **S2** `UpdateSystemHost` に、Scene の名前の集合と、状態の通知を積み上げる code が無い
    - **S3** ロードの間と撤去の間は gate が閉じ、終わると開く（今の振る舞いを test で固定する）
- 受け入れ条件:
  - **AC1（S1・I2。失敗経路）** Scene A と B を Ready にし、B の Element を 1 つ動かしておく。A の Unity Scene の unload を失敗させて `Remove(A)` する。A は `ReleaseFailed` で終わる。Director は閉じない。その後に `UpdateSystemRuntime.RegisterElement` で新しい Element を登録し、`UpdaterDriver.Update` と同じ順（`TryConsumeActivationRequest` が true なら `ActivatePendingRegistrations`、続けて `RunUpdate`）を 1 回流すと、新しい Element の `OnElementStart` と `OnElementUpdate` が 1 回ずつ呼ばれ、B の Element の `OnElementUpdate` も呼ばれる。不合格の例: `TryConsumeActivationRequest` が false のまま。Director を `Dispose` してから開く
  - **AC1b（I2。失敗経路）** 締切の前（`TestSceneBase.PreLoadAction` を止めた状態）で `Remove` して取消の掃除へ入り、その掃除の中の Unity Scene の unload を失敗させた Scene でも、AC1 と同じく gate が開く。取消の掃除を通った事を、その名前の `StateChanged(LoadCanceled)` が在り、`PreUnloading` が無い事で確かめる。隔離の 4 か所のうち、撤去の側（AC1、`Unloading.cs` 436 行）と取消の掃除の側（AC1b、685 行）を 1 つずつ通す。不合格の例: Unity のロードを止めた状態で `Remove` する（締切の後なので Ready まで遅れて通常の撤去になり、AC1 と同じ所を通る）
  - **AC2（I1）** `TestableSceneDirector` を作る test のうち `SceneDirectorTestBase` を継ぐ物の全部で、test の中だけに置いた「今の規則の写し」と読み口を、通知のたびに突き合わせる。写しの規則は base commit の `UpdateSystemHost.cs` 113〜146 行と同じにする（`StateChanged` は状態が `Stable`・`AfterUnloading` なら名前を外し、他は入れる。`Added`・`Removed`・`CancelCleanedUp` は外す。`Ready` は見ない）。突き合わせ: 写しの集合の名前のうち、辞書に在る組の個体が終わっていない物が 1 つでも在る時、読み口は true である。集合に名前が在るのに辞書に組が無い時は、それも違反として記録する（今の規則の別の漏れである）。違反は test の assembly の static な記録に貯め、base の `SetUp` で空にし、`TearDown` の最後（Director の破棄と後片付けの後）で NUnit の言明で落とす。通知の中では投げない。log にも出さない（`LogAssert` を使う test を乱さないため）。突き合わせが空振りでない事を、集合が空でない時に突き合わせた回数が 0 より大きい事で確かめる（下の表の `Oracle_ComparesWhileScenesAreInTransition`）。覆わない物: `TestableSceneDirector` でない Director を作る test（`SceneDirectorContentLoaderTests` の一部、`SceneVariantForwardingTests`、`EditorSnapshotCandidateIntegrationTests`）と、base を継がない test（`FrameworkDebugCommandsTests`）。不合格の例: 突き合わせを新しい test にだけ掛ける。違反を log に出すだけで落とさない。`Director` の欄が最後に指す Director だけを見る（test の途中で作り直した Director と、局所変数の Director を落とす）。写しの位置づけ: 写しと `TearDown` の言明は移行の証拠であり、恒久の契約ではない。恒久の契約は AC1・AC1b・AC3〜AC5 の test である。Director の出口か通知を変える後続の slice（SS-4 の後の寿命の slice、PR #310 の第 1 段など）は、写しと `TearDown` の言明を消して良い
  - **AC3（S3）** Unity のロードを止めた Scene が在る間、`TryConsumeActivationRequest` は false。ロードが終わって Ready になると true。`OnPreUnLoaded` を止めた撤去の間は false。撤去が終わると true。ViewOut を止めた撤去の間も false（I1 の (a) の経路を名指しで通す）。false を期待する読み取りの直前には、必ず `RequestActivation()` を呼ぶ（印が無いだけで false になる空振りを防ぐ。true を返した読み取りは印を下ろす）。同じ時点で `HasSceneInTransition` も直接言明する。AC4・AC5 の読み取りも同じ
  - **AC4（I1 の端）** 接続した Director を `Dispose` した後、`TryConsumeActivationRequest` は false。未接続の時と同じ扱いにする。理由と今との差は「本文へ転記した実装制約」に書く
  - **AC5（今の漏れの 2 つ目）** ロードの途中の Scene を持つ Director X を接続した後、何も載せていない Director Y を接続し直すと、gate は Y に従って開く。今は X の名前が集合に残って閉じたままである
  - **AC6（S2・I3）** 差分が §3 の file と、新しい test file の `.meta` だけ。`UpdateSystemHost.cs` に `_unstableSceneIds` と `TrackSceneStability` が 0 件。`InputManagerTests.cs` に `_sceneDirectorBound` が 0 件。`SceneDirector` と `UpdateSystemHost` に public な member の追加・変更が無い。`SceneEvent.cs` と、`_sceneEventSubject.OnNext` を呼ぶ行に差分が無い
- ここでは答えない問いと所有する後続スライス: gate を Scene ごとに分けるか（`SCENE_SYSTEM_PROGRAM.md` §13 の測定が先。所有する計画は program の次の revision）。SS-4 の計画が「SS-4 の後の slice」に残した、今の規則で終わらない順（PR #309 の 11 組のうち SS-4 の AC25 が再現しなかった物）の修正（その slice。本書は扱わない）。想定外の失敗で途中の状態のまま残った Scene を終わらせる事（Scene の寿命の設計、PR #310）。
- スライス分割の判断: `なし`。変更理由は 1 つ（gate の判定の出所を替える）である。SS-4 の計画は、この不具合を「寿命の調停を直す slice」と同じ行に置いている。本書はそこから切り離す。理由は 3 つ。直す所が寿命の調停の外（`UpdateSystemHost`）に在る。調停の手順を 1 行も変えないので、SS-4 とも PR #310 の第 1 段とも順序の制約が無い。Scene の寿命の設計が決まるまで待つと、今のアプリに在る不具合がその間残る。
- 判定定義: GO は AC1・AC1b・AC2〜AC6 が全部成立。1 つでも不成立なら NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: `なし`
- 決定記録: `なし`
- 本文へ転記した実装制約:
  - 読み口は `SceneDirector` の internal の property 1 つ。名前は `HasSceneInTransition`。置き場所は `SceneDirector.Operations.cs`。意味は「`_currentScenes` の組のうち、個体が終わっておらず、撤去の所有（`Claim`）が在るか、lifecycle の状態が `Stable` でない物が 1 つでも在る」。状態を足さない（field を足さない。読むたびに数える）
  - `UpdateSystemHost` は、接続した Director の参照を持ち、`TryConsumeActivationRequest` で「未接続」「Director が閉鎖済み」「印が無い」「読み口が true」のどれかなら false を返す。印を先に見て、印が無い frame では辞書を数えない。閉鎖は、既に在る public の `SceneDirector.Closed`（`CancellationToken`、`SceneDirector.Operations.cs` 23 行）で見る。閉鎖のために member を足さない。`_sceneDirectorBound` は消す（参照が null かどうかで足りる）
  - 通知の購読は `Added` だけを残す（印を立てる今の振る舞い。`UpdateSystemRuntime.Coordinator` へ直接登録した Element は、次の `Added` か次の `RegisterElement` で活性化される。これを変えない）。`StateChanged`・`Removed`・`CancelCleanedUp` の枝は消す
  - **閉鎖した Director は未接続と同じに扱う（gate は閉じる）。** 今は、閉鎖の時に遷移の途中の Scene が在れば閉じたまま、無ければ開く、と時点で変わる。gate の意味は「Scene の安定を判定できる時だけ開く」なので、閉じる側に揃える。アプリでは host を先に破棄するので差は出ない（§1 の現況）。test で、Director を閉じた後に gate が開く事に依る物は base commit に無い（gate を読む 2 件は、どちらも Director を接続しない）
  - 今より長く閉じる区間が 2 つ出来る。(1) 撤去の所有を取ってから `PreUnloading` の通知まで（子孫の待ち、cohort の 3 相、終端の待ちを含む。このうち譲りの 2 回を除けば、今の gate も別の名前で閉じている）。(2) `Initializing` の間に所有を取られた組が `Stable` に着いた時（親の撤去の cohort か旧い `UnloadScene`。`Loading.cs` 1545 行の検査は撤去の開始だけを見るので `Stable` へ進む。今は `Stable` の通知で開き、`PreUnloading` の通知で閉じ直す。新しい gate は閉じたまま）。どちらも撤去が終われば終わる（所有は終端・隔離・閉鎖・flow の出口で必ず外れる）。A2 は、所有を持ったまま、新しく登録した Element の最初の Tick を待つ経路を探し、今の gate でも閉じている物しか見つけなかった。早く開く方向の差は、I1 の 2 つの例外と、対象外に書いた ViewOut の窓の 1 つだけである
  - 今の規則の写し（AC2）は test の assembly にだけ置く。製品の code に残さない
  - `InputManagerTests` の reflection は、何も載せていない `TestableSceneDirector` を作って `BindSceneDirector` する形に替える（既存の test double で組む。前例は `ScenesDebugCommandTests.cs` 122 行）。言明は変えない
  - 新しい test は、作った `UpdateSystemHost` を必ず破棄する（constructor が static の `UpdateSystemRuntime` に入り、GameObject を作る）
  - `SceneDirector.cs` の `TransitionSceneState` の comment は、gate が通知に依らなくなった事に合わせて直す。ただし「外部購読者は通知を観測する」まで弱めない。`VfxSystem` は `StateChanged(PreUnloading)`・`StateChanged(LoadCanceled)` を受けて Scene 所有の instance を壊している（`VfxSystem.cs` 563 行、`24-rendering-system.md` 414 行）。これは観測ではなく正しさの依存で、Unity の unload の前にこの通知を出さない出口を足すと、VFX が unload の後まで残る（隔離の 4 か所は、どれもこの通知の後なので今は問題が無い）。comment には、この残る依存を `VfxSystem` の名前で書く。`SceneDirector.cs` の差分は comment のこの 1 か所だけ
- 未決事項: `なし`。目的レビューが目的の欄の文言そのものに付けた指摘（§5.1 の表の「目的の文言」の行）は、owner が 2026-12-20 に文言を変えずに凍結すると裁定して閉じた。目的の欄の「約束が要らなくなる」が言うのは、gate と終わりの通知についてだけである。`VfxSystem` が `PreUnloading`・`LoadCanceled` の状態の通知を Unity の unload の前に受ける事に依る約束は残る（実装制約の `TransitionSceneState` の comment の項）。指摘が挙げた 2 つの穴（gate の意味を変えない縛りが無い、写しが `SceneDirector` の側へ引っ越すだけの実装を排除していない）は、I1・S3・AC3 と、実装制約の「状態を足さない」が条件として持っている。

## 3. 責務マップ

| file | 責務（変えない） | このスライスで変える事 | 所有者・寿命、依存、公開面 | test の境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|
| `OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdateSystemHost.cs` | Coordinator と driver の寿命、activation の gate | 名前の集合、`TrackSceneStability`、`_sceneDirectorBound` を消す。接続した Director の参照を持ち、gate は読み口を読む。購読は `Added` だけ | 状態は、集合と接続済みの印が「Director の参照」1 つに減る。依存 edge は今と同じ（既に `SceneDirector` を引数に取る）。public は変えない | `OneStarMaker.Tests` から、Play なしで確かめられる | 148 → 約 130 |
| `OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.Operations.cs` | 進行中の操作の表、閉鎖の検査、test が残数を読む口 | internal の `HasSceneInTransition` を足す | 状態を足さない。public は変えない | 同上 | 195 → 約 215 |
| `OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.cs` | 欄、constructor、Dispose、状態の遷移と通知 | `TransitionSceneState` の comment を 1 か所直す。code は変えない | 変えない | なし | 521 → 522 |
| `OneStarMaker/Tests/Scene/SceneUpdateActivationGateTests.cs`（新規。`.meta` も） | gate と Scene の寿命の突き合わせの test | AC1・AC1b・AC3・AC4・AC5 の test と、突き合わせが空振りでない事の test。ViewOut を止める `UIView` の派生を file の中に持つ | `SceneOperationTestBase`（`SceneOperationTests.cs` 527 行。根が 2 つの木を `BuildTree` で作れる）を継ぐ | 自身が test | 0 → 約 260 |
| `OneStarMaker/Tests/Scene/TestDoubles/TestableSceneDirector.cs` | Unity の I/O を除いた test 用の Director | 今の規則の写しを購読として持ち、違反と突き合わせの回数を static な記録へ貯める（AC2） | test の中だけ | 自身が test double | 123 → 約 185 |
| `OneStarMaker/Tests/Scene/SceneDirectorTestBase.cs` | Scene の test の SetUp・TearDown | `SetUp` で記録を空にし、`TearDown` の最後で違反が無い事を言明する | 変えない | 自身が fixture | 201 → 約 212 |
| `OneStarMaker/Tests/InputSystem/InputManagerTests.cs` | Input の登録と Update の順の test | 151〜152 行の reflection を、何も載せていない Director の接続に替える | 変えない | 自身が test | 言明は変えない |
| `docs/updater/UPDATER_CURRENT_SPEC.md` | Updater の現行仕様 | `UpdateSystemHost` の節の 1 行（「Scene 側の安定状態を見ながら」→ 何を読むか） | 文書 | なし | 289 → 約 291 |

- 表の path は、`docs/` で始まる行を除いて `unity/Assets/` からの相対である。
- `SceneDirector.cs` は PR #281（計画）も変える file である。本書が触るのは 494〜498 行の comment だけで、PR #281 は constructor とテストアクセサを変える。行は重ならない。SS-4（PR #308）が同じ file の履歴の欄と constructor を変えた後の `develop` は、衝突なしに取り込めた（§6 の base の更新）。
- `UPDATER_CURRENT_SPEC.md` は PR #265 も変える。節が違う（PR #265 は例外の隔離の記述）。
- 読み口を `SceneDirector` に置く理由: 「遷移の途中の個体が在るか」を知っているのは Director だけで、辞書・所有・終わりの 3 つを見れば答えが出る。host が通知から同じ答えを組み立て直すと、Director の出口が増えるたびに host の写しも直す必要がある。
- 採らなかった形: 隔離の所で終わりの通知を 1 つ出す（`SceneEvent` に種類を足す、または `Removed` を出す）。直す行は少ないが、写しは残り、次の出口でも同じ約束が要る。`Removed` を流用すると、`VfxSystem` が「解放が済んだ」と受け取る。名前が key の写しは、同じ名前の次の個体が前の個体の終わりより先に始まる形（Scene System の program が向かう先）で、前の個体の終わりの通知が次の個体の印を消す。

## 4. 実装計画

- 変更対象: §3 の 8 file と、新しい test file の `.meta`。他の file は変えない。
- 順序:
  1. `TestableSceneDirector.cs` と `SceneDirectorTestBase.cs`: 今の規則の写しと、`TearDown` の言明を足す。写しの規則は AC2 に書いたとおりに写す（base commit の 113〜146 行）。
  2. `SceneDirector.Operations.cs`: 読み口を足す。写しとの突き合わせ（AC2）を有効にする。
  3. `UpdateSystemHost.cs`: gate を読み口に替え、集合と枝を消す。
  4. `SceneUpdateActivationGateTests.cs`: AC1・AC1b・AC3・AC4・AC5 と、突き合わせの回数の test。`InputManagerTests.cs` の reflection を替える。
  5. `SceneDirector.cs` の comment、`UPDATER_CURRENT_SPEC.md`。
  6. 機械検査（AC6 の検索と、`contract-audit`・`docs-audit`）。
- Phase B から Phase A へ差し戻す条件: AC2 の突き合わせが、読み口の定義（終わっていない・所有が在る・`Stable` でない）では通らず、`SceneDirector` に field を足すか手順を変えないと通らない。読み口を public にしないと host から読めない。隔離の 4 か所のどれかが `Quarantine` を通らずに個体を終わらせている。`SceneDirectorTestBase` を使う既存の test が、I1 の例外（個体が終わっている）以外で写しと食い違い、それが test の誤りでなく製品の今の振る舞いである。
- 対象外を維持する方法: 差分を §3 の 8 file と `.meta` に限る。`SceneDirector` の差分は読み口の追加と comment だけで、既存の行の変更は comment の 1 か所（AC6）。

## 5. テストとレビュー計画

- 単体テスト: AC1・AC1b・AC3・AC4・AC5 の test（下の表）。Editor の test で、既存の fixture（`TestableSceneDirector` の `UnitySceneUnloadAction`、`TestSceneBase` の hook の gate、`RootObjectsFactory` で渡す UIView）で書ける。A2 が fixture を読んで確かめた（前例は PR #309 の branch の test、`InputManagerTests.cs` 137〜161 行、`ScenesDebugCommandTests.cs` 122 行）。AC2 は、既存の Scene の test の `TearDown` に掛かる。
- 差し戻し中の起点 `-Filter`: 下の判定必須テストの限定 run と同じ。
- 判定必須テスト（GO 候補 head）:

| 受け入れ条件 | test の完全名 |
|---|---|
| AC1 | `OneStarMaker.Tests.SceneSystem.SceneUpdateActivationGateTests.ReleaseFailed_OnRemoval_DoesNotBlockOtherScenesActivation`（新規） |
| AC1b | `OneStarMaker.Tests.SceneSystem.SceneUpdateActivationGateTests.ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation`（新規） |
| AC3 | 同 class の `Loading_ClosesGate_UntilReady`、`Removal_ClosesGate_UntilEnded`、`Removal_ViewOutInProgress_KeepsGateClosed`（新規） |
| AC4 | 同 class の `ClosedDirector_KeepsGateClosed`（新規） |
| AC5 | 同 class の `Rebind_FollowsTheNewDirector`（新規） |
| AC2 | 同 class の `Oracle_ComparesWhileScenesAreInTransition`（新規。ロードと撤去を 1 回ずつ流し、集合が空でない時に突き合わせた回数が 0 より大きい事を言明する）と、`SceneDirectorTestBase` を継ぐ test の全部の `TearDown` の言明。照合は、限定 run の XML で失敗が 0 件である事 |
| AC6 の一部 | `OneStarMaker.Tests.InputSystem.InputManagerTests` の、reflection を替えた test（既存。名前は変えない） |

  限定 run のコマンド:

  ```text
  pwsh tools/run-tests.ps1 -Filter '^(OneStarMaker\.Tests\.(SceneSystem|Streaming|UpdateSystem|InputSystem|Rendering\.Vfx)|SampleGame\.Tests\.(Streaming|Scene|App))\.'
  ```

  filter は、`SceneDirectorTestBase` を継ぐ class が在る 6 つの名前空間（`OneStarMaker/Tests` の `Scene`・`Streaming`・`Rendering/Vfx`、`SampleGame/Tests` の `App`・`Scene`・`Streaming` の folder）と、`UpdateSystem`・`InputSystem` を選ぶ。同じ形の正規表現は、PR #309 の run が同じ runner で使った記録が在る（本書の書き手は流していない）。描画の無い実行で判定なしになる VFX の test は、AC の照合に使わない。AC6 は差分と検索で見る（Unity は要らない）。
- 誤った実装の patch:

| patch | 言明 | 受け入れ条件 | 名指しの test |
|---|---|---|---|
| P0 | `UpdateSystemHost.cs` だけを base commit の版に戻す | AC1・AC1b（赤）、AC3（緑） | 赤: `…SceneUpdateActivationGateTests.ReleaseFailed_OnRemoval_DoesNotBlockOtherScenesActivation`、`…ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation`。緑: `…Loading_ClosesGate_UntilReady`、`…Removal_ClosesGate_UntilEnded`、`…Removal_ViewOutInProgress_KeepsGateClosed` |
| P1 | 読み口が、終わった個体を飛ばさない | AC1 | `…SceneUpdateActivationGateTests.ReleaseFailed_OnRemoval_DoesNotBlockOtherScenesActivation` |
| P2 | 読み口が、撤去の所有を見ない（状態だけを見る） | AC3 | `…SceneUpdateActivationGateTests.Removal_ViewOutInProgress_KeepsGateClosed` |
| P3 | `UpdateSystemHost` が読み口を読まない（接続済みなら常に開く） | AC3 | `…SceneUpdateActivationGateTests.Loading_ClosesGate_UntilReady` |
| P4 | `UpdateSystemHost` が、Director の閉鎖を見ない | AC4 | `…SceneUpdateActivationGateTests.ClosedDirector_KeepsGateClosed` |

  P0 は誤った実装ではなく、base の code に戻す patch である。1 回の run で 2 つの証拠を判定 C の記録に残す: 不具合が base の code で再現する事（AC1・AC1b の 2 件が赤。どちらかが緑なら、その AC の test は不具合を捉えていないので不成立）と、AC3 の test が新しい実装の振る舞いではなく今の振る舞い（S3）を言明している事（AC3 の 3 件が緑。どれかが赤なら AC3 は不成立）。限定 filter は `OneStarMaker.Tests.SceneSystem.`。戻した host でも他は compile できる（新しい test が使う host の口は base に全部在り、`InputManagerTests` の接続の形も旧い host で通る）。他の test の結果は記録だけして合否に使わない。

  P2 は AC2 の突き合わせでも赤になるはずである（UIView を持つ Scene の撤去を通る既存の test の `TearDown`）。判定 C は、P2 を当てた限定 run で、名指しの test の他に既存の Scene の test が落ちたかを記録する。1 件も落ちなくても不合格にはしない（ViewOut が同期に済む fixture では、所有だけが閉じている時点に通知が無い）。突き合わせが効いている事の証拠は `Oracle_ComparesWhileScenesAreInTransition` と、次の P5 である。

| patch | 言明 | 受け入れ条件 | 名指しの test |
|---|---|---|---|
| P5 | 読み口が、`LoadCanceled` の組を途中と数えない | AC2 | `…SceneUpdateActivationGateTests.Oracle_ComparesWhileScenesAreInTransition` を除く、取消の掃除を通る既存の test の `TearDown`（判定 C が落ちた test の名前を 1 件以上記録する。0 件なら AC2 は不成立） |

  限定 filter は `OneStarMaker.Tests.SceneSystem.`。
- 全回帰ゲートの適用除外: `なし`（実装変更を伴うので適用する）
- 全回帰ゲートの実行条件: 空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を最終の head で 1 回。
- 統合・Unity テスト: 上の判定必須テストと全回帰ゲートだけ。Play の test は足さない。
- 操作・実行時・目視条件の検証経路: 操作・目視の条件は無い。実行時の条件は AC1〜AC5 で、判定 C の実行担当が Unity を実行できる環境で上の限定 run のコマンドを流し、`step.json` が `status=passed`・`exitCode=0` である事と、表の test がそれぞれ XML に在って `Passed` である事を見る。証拠は run の XML・log・`step.json`。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 未知の経路は無い（既存の runner と既存の fixture）。Unity の実行は **未確認。初回確認は Phase C**。理由: 計画を書いた環境に Unity が無い。担当: 判定 C の実行担当。確認地点: 判定 C の限定 run。
- 人間の判断が必要な条件と合意した担当・証拠の受け入れ方: `なし`
- 高コスト証拠: `なし`
- 判定 C の照合 script の方式: `なし`（XML の test 名と結果を読むだけ）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、AC6 の検索。
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic、cloud の session）。モデルの版は記録しない
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: `省略`（`risk: normal`）
- 独立性の推奨（別系列）を満たせない場合の記録: A2 の 2 件は主担当と同じ系列の別 session である。共通の盲点がありうる

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビューごとの観点・担当・モデル・ベンダー、入力版:
  - アーキテクチャゲート: Claude（Anthropic）の別 session。入力は固定 base `0bca1e213e7f15749cafd49667732dcc39c4db91` の clean な detached checkout と、初稿の copy（sha256 `aa8d46d1f8726f124c873b2d28d82e4afc7b0af31a938261cb721608a748903c`）。担当が HEAD・clean・hash を照合してから読んだ。不具合を再現する test は、PR #309 の branch の commit `05fc8716` から `git show` で読ませた。Unity も compile も実行していない
  - 目的レビュー: Claude（Anthropic）の別 session。渡したのは目的の欄の原文だけ（sha256 `d2092951184c8979b1ca2a89f3f38f7de24d67cb4244774bd209e37e0cbd9b32`。利用者は `なし`）。file も道具も使わせていない
  - 2 件は互いの指摘を見ていない。主担当と同じ系列なので、共通の盲点がありうる。モデルの版は記録しない
- A3 統合担当・モデル・採否: 統合は主担当（Claude、Anthropic）。阻害の 2 件と、事実の訂正は出所の source で確かめてから採った。

| 出所 | 指摘 | 採否と理由 |
|---|---|---|
| アーキテクチャ（阻害） | `InputManagerTests` が `_sceneDirectorBound` を reflection で立てて gate を開く。初稿の「gate を読む test は 1 件」は誤りで、初稿のままでは全回帰ゲートで初めて落ち、AC6 が直しを禁じる | 採用。source で確かめた（151〜152 行）。§1 を直し、この file を §3 に足し、限定 run の filter に `InputSystem` を足した |
| アーキテクチャ（阻害） | AC1b の手順（Unity のロードを止めて `Remove`）は取消の掃除へ入らない。締切の後なので Ready まで遅れ、AC1 と同じ隔離の所を通る。test は緑のまま、取消の掃除の側を 1 度も通らない | 採用。source で確かめた（締切は `Loading.cs` 1457〜1465 行）。PreLoad を止める手順に替え、通った経路を通知で確かめる言明を足した |
| アーキテクチャ | AC2 の「既存の test の全部」は言い過ぎ。`Director` の欄を `TearDown` で見るだけでは、途中で作り直した Director、局所の Director、`TestableSceneDirector` でない Director を落とす。base を継ぐ class は `SceneSystem` の名前空間の外にも在る | 採用。記録を static にし、覆わない物を AC2 に書き、filter を 6 つの名前空間に広げた |
| アーキテクチャ | AC3・AC4 の「false」は、印が無いだけで通る | 採用。読み取りの直前に `RequestActivation()` を呼び、読み口も直接言明する |
| アーキテクチャ | I1 の文言が AC5（接続し直し）と食い違う | 採用。I1 を「接続している Director について」に直し、例外を 2 つ名指しした |
| アーキテクチャ | 写しが今の規則と同じである証拠が、GO 候補の head に残らない。突き合わせが空振りでも分からない | 採用。写しの規則を AC2 に書き、突き合わせの回数の test と P5 を足した。初稿の手順 1 の「今の版で確かめる」は、head に証拠が残らないので消した |
| アーキテクチャ | 「今より長く閉じる区間が 2 つ」が両方向に誤り。`AfterUnloading` の通知は出ないので 2 つ目は無い。`Initializing` の間に所有を取られた組が `Stable` に着く区間が抜けている | 採用。実装制約の段落を書き直し、§1 に `AfterUnloading` の枝が使われていない事を書いた |
| アーキテクチャ（軽微） | 隔離の所での最後の状態、購読者の一覧、印の初期値の記述が違う | 採用。3 つとも直した |
| アーキテクチャ（軽微） | 閉鎖の見方、`.meta`、継ぐ base、ViewOut を止める UIView、host の破棄、`TearDown` の順、log に出さない事が書かれていない | 採用。実装制約と §3・AC2 に書いた |
| アーキテクチャ（軽微） | 対象外の「想定外の失敗で残った Scene は本書の後も同じ」は、ViewOut の窓では成り立たない | 採用。対象外の行に差を書いた |
| 目的 | 「遷移の途中」「動き始めなくなる」「解放が失敗」が曖昧。正常な遷移の途中で待たせる今の振る舞いを変えない事が、目的の文に無い | 条件の側で採用済み。AC1 が「動き始める」を `OnElementStart` と `OnElementUpdate` の呼び出しで定め、I2 が「終わった個体は数えない」を、I1・S3・AC3 が「今より早く開かない」を持つ |
| 目的 | 写しが `SceneDirector` の側へ引っ越すだけの実装（通知の所で増減する数や集合）を、目的の文が排除していない | 条件の側で採用済み。実装制約が「状態を足さない（field を足さない。読むたびに数える）」と書いている |
| 目的の文言 | 「判定のたびに直接たずねる」は手段の先取り。目的の水準では「答えを、`SceneDirector` が遷移の管理に使っている状態そのものから出す」と書き、非退行も文に入れる | 不採用（owner の裁定、2026-12-20）。文言を変えない。範囲の限定（約束が要らなくなるのは gate と終わりの通知についてだけ）を §2 の未決事項に書いて閉じた。文言を変えていないので目的レビューのやり直しは要らない |
| 外部計画レビュー（PR #311 の一次レビュー、revision 1 の `e3ba77a8`）の 1 | AC2 の写しが、いつまで在る物かが計画から読めない。後続の slice の `TearDown` で落ちた時に、守る契約か移行の足場かが分からない | 採用。AC2 の末尾に、写しは移行の証拠、恒久の契約は AC1・AC1b・AC3〜AC5、後続の slice は消して良い、と書いた。合否は変えない |
| 同 2 | `TransitionSceneState` の comment を「観測する」まで弱めると、`VfxSystem` が `PreUnloading`・`LoadCanceled` の通知に持つ正しさの依存が消える | 採用。`VfxSystem.cs` 563 行と `24-rendering-system.md` 414 行で確かめた。実装制約の comment の項を、依存を名前で書く形に替えた |
| 同 3 | patch P0（`UpdateSystemHost.cs` だけを base に戻す）を足す。AC1・AC1b が赤、AC3 が緑で、不具合の再現と AC3 が今の振る舞いを言明する事を 1 回で残す | 採用。§5 の patch の表に足した。A2 の観点の再レビューは要らない（レビューの結論のとおり、3 行とも設計と既存の条件の合否を変えない。P0 は証拠を足すだけ） |

## 6. Phase B 実装結果

- base の更新: Phase B の前に `develop`（`a64b9fe0`、SS-4a の PR #312 の後）を merge で取り込んだ（`f1d3e045`）。前の base `0bca1e21` からの `develop` の差分は `SceneDirector.FailedLoadCleanup.cs`、`05-scene.md`、`SCENE_SYSTEM_PROGRAM.md`、新しい test `SceneRemovedLoadFailureTests.cs`（と `.meta`）の 5 file で、§1・§3 が行番号を挙げる file に差分は無い（§1 の行番号はそのまま正しい）。program の差分は SS-4a の完了の記録で、本書が harvest を任せる §2.6 の UpdateSystem の行は変わっていない。`SceneRemovedLoadFailureTests` は `SceneOperationTestBase` を継ぐ `OneStarMaker.Tests.SceneSystem` の class なので、AC2 の突き合わせと限定 run の filter に入る。SS-4（PR #308）は 2026-12-20 の時点で `develop` に入っていない（OPEN）ので取り込んでいない
- base の更新（2 回目、2026-12-20、判定 C の後）: 全回帰ゲートの前に SS-4（PR #308）が `develop` へマージされた（`3ff6c359`）ので、merge で取り込んだ（`ed632bdf`。自動で merge でき、衝突は無かった）。前の base `a64b9fe0` からの `develop` の差分は 42 file で、製品の code は `SceneSystem` の 19 file（遷移の層 `Transitions/` の新設、`SceneDirector.Transitions.cs` の転送への置き換え、旧い遷移計画 `SceneTransitionPlan`・`CreateTransitionPlan`・`ExecuteTransitionPlan` の削除、旧い Add・Unload の読込表示の Hide の扱い）と、SampleGame の Scene の 4 file
  - 本スライスの差分は変わらない。`git diff 3ff6c359 ed632bdf` の file は前と同じ 11 file（§3 の 8 file、新しい test の `.meta`、本書、`docs/README.md`）で、本書を除く 10 file は、`git diff a64b9fe0 ff01ee83` と追加・削除の行が同じだった。`SceneDirector.cs` の差分は comment の 1 か所だけのまま
  - 定義が新しい base で成り立つか（source の読み）: 成り立つ。(1) 個体が終わる所は §1 の表の 7 つのままで、増えていない（`Fix(` の呼び出しは `SceneSystem` の中で前と同じ 14 か所、`_currentScenes` から組を外すのは撤去・取消の掃除・閉鎖の 3 か所、`Quarantine` を呼ぶのは同じ 4 か所）。(2) 通知を出す所も 16 か所のまま（`_sceneEventSubject.OnNext` を直接呼ぶ 8 か所、`TransitionSceneState` を呼ぶ 8 か所）。(3) 撤去の所有を取る所と `PhasePreUnload` を呼ぶ所は同じ 3 か所・2 か所で、減ったのは旧い遷移計画が `UnloadSceneRequest` を呼んでいた経路（`ExecuteTransitionPlan`。I1 の探索した境界の経路の中に在った物）だけである。(4) 新しい遷移の層（`SceneTransitions`）は公開の `IScenes`（`Add`・`Remove`・`Find`・`Closed`）だけを使い、Director の internal に触れない（同 class の comment と、IL を検査する `SceneTransitionsBoundaryTests`）ので、終わり方も通知も Director の既存の出口を通る。(5) 読込表示の Hide の変更は、通知・所有・終わりの手順を変えない。よって `HasSceneInTransition` の定義、I1・I2 の探索した境界、`TransitionSceneState` の comment が書く `VfxSystem` の依存は、新しい base でもそのまま成り立つ。§4 の差し戻し条件には当たらない
  - 行番号: §1・§3 の行番号を新しい base（`3ff6c359`）の位置へ直した（`Unloading.cs` は +9、`Loading.cs` は +29、`SceneDirector.cs` は −2 または −3。`Instances.cs`・`TreeClosure.cs`・`Operations.cs`・`UpdateSystemHost.cs` などは変わっていない）。§2・§5.1 は凍結した revision 2 の文なので、行番号を旧い base `a64b9fe0` の位置のまま残す。新しい base での位置は、`Unloading.cs` の 436・685 行 → 445・694 行、`Loading.cs` の 1280・1292・1457〜1465・1545 行 → 1309・1321・1486〜1494・1574 行。§7 の発見 C・判定 C の行番号は、その時の head `ff01ee83` の位置である
  - SS-4 が足した test のうち `SceneOperationTestBase` を継ぐ class（`ReadyFirstTransitionTests`、`SceneTransitionsTests`。どちらも `OneStarMaker.Tests.SceneSystem`）は、AC2 の突き合わせと限定 run の filter に入る。`SampleGame.Tests.Scene.SceneFlowTests` は fake の個体を使い Director を作らないので、突き合わせは掛からない（filter には入る）
  - T1（§5 の限定 run の filter、`-nographics`、`tools/Harness/watch-unity-run.ps1` 越し。起動の直前に全 checkout の Unity の process を CIM で数えて 0 を確かめた）: head `ed632bdf` の clean な tree で、step `status=passed`・`exitCode=0`、自然終了（強制の停止なし）、XML 941 件・passed 941・failed 0・root `Passed`、compile error 0、約 2 分。§5 の判定必須の 9 件と `Added_RequestsActivation_ForDirectCoordinatorRegistration`、`InputManagerTests` の 12 件、SS-4 の `ReadyFirstTransitionTests` 5 件・`SceneTransitionsTests` 31 件・`SceneTransitionsBoundaryTests` 3 件が `Passed`。`SceneDirectorTestBase` を継ぐ test の `TearDown` の突き合わせは全部通った。件数は前の判定 C の 888 件から SS-4 の test の分だけ増えた。この run は B の T1 であり、判定 C の証拠ではない（生の結果は B の session の一時 directory に在り、stage していない）
  - 証拠にしない run が 1 本ある: 上の run の前に同じ filter で流した run は、run の間に B が本書を編集して working tree が dirty になり、`OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyMeasurementTests` の 7 件が `Measured source is not a clean committed tree:  M docs/handoff/UPDATE_ACTIVATION_GATE.md` で落ちた（941 件中 failed 7、他は `Passed`）。原因は B の手順で、code の欠陥ではない。本書の編集を退けて clean な tree で流し直したのが上の run である
  - 発見 C へ渡す事項: (a) SS-4 の遷移の層が、Switch・GoBack の 1 回の遷移の中で `Remove(from)` と `Add(to)` を分けて出すので、その間（from が終わってから to の `PreLoading` まで）は gate が開く。前の host も同じ所で開く（`Removed` で名前を外し、`PreLoading` で入れる）ので I1 の差ではないが、「全体で 1 つの gate」の意味（§1 の対象外）の範囲の観測として確かめる。(b) 旧い遷移計画の削除で、Ready の後に旧い Add の担い手が `UnloadSceneRequest` を呼ぶ経路が消えた。I1 の探索した境界の経路が減っただけである事を確かめる。(c) Hide の失敗の扱いを変えた `UnloadSceneRequest` の `catch when (showCalled)` が、解放の失敗（`FirstSubtreeFailure` を投げ直す所。AC1 の経路）の後に通知・所有・終わりを変えない事
- 実装:
  - `SceneDirector.Operations.cs`: internal の `HasSceneInTransition` を足した（辞書の組のうち、個体が終わっておらず、`Claim` が在るか、状態が `Stable` でない物が在るか。field を足さず読むたびに数える）
  - `UpdateSystemHost.cs`: 名前の集合、`TrackSceneStability`、`_sceneDirectorBound` を消し、接続した Director の参照を持つ。`TryConsumeActivationRequest` は、未接続か印が無ければ false、続けて `Closed` が立っているか読み口が true なら false。購読は `Added` で印を立てるだけ。`Dispose` で参照を外す
  - `SceneDirector.cs`: `TransitionSceneState` の comment を、gate が通知に依らない事と、`VfxSystem` が `PreUnloading`・`LoadCanceled` の通知に依る事を書く形に替えた（code は変えない）
  - `TestableSceneDirector.cs`: constructor で通知を購読し、今の規則の写し（AC2 の規則）を進めて通知のたびに読み口と突き合わせる。違反と、集合が空でない時の突き合わせの回数を、同じ file の internal static class `UpdateActivationGateOracle` に貯める。通知の中では投げず log にも出さない（例外も違反として記録する）。写しが移行の証拠である事を class の comment に書いた
  - `SceneDirectorTestBase.cs`: `SetUp` の最初で記録を空にし、`TearDown` の最後（Director の破棄と後片付けの後）で違反が無い事を言明する
  - `SceneUpdateActivationGateTests.cs`（新規、`.meta` も）: §5 の表の 8 件。ViewOut を止める `UIView` の派生と、`UpdaterDriver.Update` と同じ順を 1 回流す helper を file の中に持つ。作った host は `using` で破棄する
  - `InputManagerTests.cs`: reflection を、何も載せていない `TestableSceneDirector` を作って `BindSceneDirector` する形に替えた（file の中の helper `EmptySceneDirector` が UICommon の GameObject と map を後片付けする）。言明は変えていない
  - `UPDATER_CURRENT_SPEC.md`: `UpdateSystemHost` の節の 1 行を、gate が何を読むかに替えた
- HANDOFF との差: なし。AC3・AC4・AC5 の test は、計画の「同じ時点で `HasSceneInTransition` も直接言明する」を、gate を読む直前の言明として入れた。AC1・AC1b は、隔離の他に `PreUnloading:A` の通知の回数（AC1 は 1、AC1b は 0）も言明する
- 機械検査: `contract-audit` は違反なし、`docs-audit` は検査 1・2 に違反なし（警告 6 件は本書と無関係の既存の物）。AC6 の検索: `UpdateSystemHost.cs` の `_unstableSceneIds`・`TrackSceneStability` は 0 件、`InputManagerTests.cs` の `_sceneDirectorBound` は 0 件、Runtime の差分に `public` を含む行の追加・削除は無い、`SceneEvent.cs` と `_sceneEventSubject.OnNext` の行に差分は無い。base からの差分の file は §3 の 8 file、新しい test の `.meta`、本書、`docs/README.md`
- compile の確認: 2026-12-20 に、他の Unity の process が無い事を確かめてから、この checkout で Editor を開いて確かめた（6000.6.9f1）。`recompile_status` は `compilationFailed: false`、console の error は 0、触った file への警告は 0。確かめた後に Editor を閉じ、working tree に差分が残っていない事を見た
- 外部実装レビュー（2026-12-20 01:43 の PR のレビュー。読んだ head は `06f70eec`）: 阻害の指摘なし。任意の提案 1 件（AC3 の test が閉じた gate を読むたびに要求し直すので、閉じている間の読み取りが要求の印を消す誤りを見逃す。撤去は `Added` を出さないので、その誤りは撤去の間に登録した Element を待たせ続ける）を採った。凍結した条件の合否を変えず、test を強めるだけである。`Removal_ClosesGate_UntilEnded` の最後を、要求し直さずに読んで true、続けて false と言明する形に替えた（`21fd2677`）。base の host も閉じている間は印を消さないので、P0 で AC3 が緑という期待は変わらない。この差分は既に compile を確かめた member だけを使い、Editor での compile は確かめ直していない
- 一次レビュー（2026-12-20 02:36 の PR のコメント。読んだ head は `d91e6fd0`、implementation head `21fd2677`）: 凍結した条件を破る所なし。阻害しない指摘 1 件（`Added` の通知で要求の印を立てる枝を言明する test が無く、枝を消しても全部緑になる。破られるのは AC ではなく実装制約の「Coordinator へ直接登録した Element は次の `Added` で活性化される。これを変えない」）を採った。合否は変えない。`SceneUpdateActivationGateTests.Added_RequestsActivation_ForDirectCoordinatorRegistration` を足した（`ff01ee83`）。印を 1 度消費した後に Coordinator へ直接登録し、gate が開かない事、Scene を 1 つ `Add` した後に要求し直さずに開き、Element が動き始める事を言明する。§5 の判定必須の表には足していない（AC の test ではない）が、限定 run の filter に入る。base の host も `Added` で印を立てるので、P0 で緑になる見込みである。この差分も既に compile を確かめた member だけを使い、Editor での compile は確かめ直していない。同じレビューが Unity の run でしか分からないとした 2 点（AC2 の写しが「名前が在るのに組が無い」を記録するか、`Rebind_FollowsTheNewDirector` の X の後片付けが最後まで進むか）は判定 C の限定 run で見る
- 未実行: Unity の test（限定 run、patch の run、全回帰）。凍結した票のとおり、B は file の編集と機械検査だけで、test は判定 C が流す
- Phase B 担当・ベンダー: Claude（Anthropic）。モデルの版は記録しない

### 動作確認

- `対象なし`（操作・目視の条件が無い。§5 の検証経路）

## 7. Phase C

### 発見 C（2026-12-20）

- 種別: 発見。入力は implementation base `a64b9fe0` から head `ff01ee83` までの commit で固定した完全 diff と、凍結した本書（引き継ぐ commit `00b7fda9` の tree）。開始時に引継ぎ票の照合（HEAD・clean・implementation head が祖先で、そこから HEAD までの差分が本書だけ・PR の状態ブロックの SHA）を済ませた。PR の timeline に、§6 に記録した物の後の新着は無かった
- 使用した evidence bundle の取得案内・状態: 未生成（発見 C は commit で固定した diff を直接読んだ。判定 C の bundle は判定 C が作る）
- 機械検査: `contract-audit` は違反なし（検査 1〜9）。`docs-audit` は検査 1・2 に違反なし（警告 6 件は本書と無関係の既存の物）。AC6 の検索: 差分の file は §3 の 8 file、新しい test の `.meta`、本書、`docs/README.md`。`UpdateSystemHost.cs` の `_unstableSceneIds`・`TrackSceneStability` は 0 件、`InputManagerTests.cs` の `_sceneDirectorBound` は 0 件（`unity/Assets` の全体でも 3 つとも 0 件）。Runtime の差分に `public` を含む行の追加・削除は無い。`SceneEvent.cs` と `_sceneEventSubject.OnNext` の行に差分は無い。`SceneDirector.cs` の差分は comment だけ（+3 −2）。触った `.cs` は全部 `#nullable enable` で始まる
- 構造適合: §3 の責務マップと一致する。読み口は `SceneDirector.Operations.cs` の internal の property 1 つで、field を足さず読むたびに辞書を数える。`UpdateSystemHost` は Director の参照 1 つを持ち、購読は `Added` だけ。印を先に見て、印が無ければ辞書を数えない。閉鎖は既存の `Closed` で見る。`SceneDirector` は通常の C# の class なので、host の `== null` に Unity の偽 null の問題は無い。行数の増加の点検: `TestableSceneDirector.cs` は 123 → 229 行（+86%。計画は約 185）で、50% の目安を越える。増えた分は今の規則の写しと、その記録の `UpdateActivationGateOracle` で、§3 がこの file に置くと決めた物である。写しは移行の証拠で後続の slice が消して良いと class の comment に書いてあるので、分けない。新しい test file は 386 行（計画は約 260）で、500 行の目安の内。他は計画どおり
- 失敗経路と I1 の読み（source の読み。Unity は使っていない）: 辞書から組が外れるのは `Unloading.cs` 490 行（撤去）・710 行（取消の掃除）と閉鎖（`SceneDirector.cs` 421 行）だけで、撤去と取消の掃除はどちらも外した直後に `Removed`・`CancelCleanedUp` を出し、その間に通知は無い。写しが「名前が在るのに組が無い」を記録する順は見つからなかった。`Quarantine`（`TreeClosure.cs` 752 行）は組を辞書に残して個体を終わらせ、所有を外すので、読み口は飛ばし、写しの側も終わった個体を例外にしている。取消の掃除は、取り消す組そのものの所有を取らない（`Unloading.cs` 560〜668 行。所有を取るのは Active な子だけ）
- 誤った実装の patch の言明の読み（push した head の code で、限定 filter `OneStarMaker.Tests.SceneSystem.` に入る事、誤りへの到達、観測する assert を追った）。どれも赤になる経路が在り、阻害の指摘は無い
  - P0（host を base に戻す）: base の host は、隔離の後も A の名前を残す（最後の通知は AC1 が `Unloading`、AC1b が `LoadCanceled`）ので、`AssertFreshElementStarts` の `TryConsumeActivationRequest opens` が赤。AC3 の 3 件は、base の host でもロードの間・`OnPreUnLoaded` の間・ViewOut の間（`PreUnloading` の通知で名前が入る）に閉じ、`Added`・`Removed` で開くので緑。閉じた読み取りは印を消さないので `Removal_ClosesGate_UntilEnded` の最後の 2 行も緑。新しい test が使う host の口（`Coordinator`、`RequestActivation`、`TryConsumeActivationRequest`、`BindSceneDirector`）は base に全部在る
  - P1（終わった個体を飛ばさない）: 隔離した A は状態が `Unloading` のまま辞書に残るので、読み口が true になり AC1 の同じ assert が赤
  - P2（所有を見ない）: ViewOut の間は状態が `Stable` で、所有だけが閉じている。`AssertGateClosed` の最初の assert（`HasSceneInTransition` が true）が赤
  - P3（host が読み口を読まない）: `Loading_ClosesGate_UntilReady` の `AssertGateClosed` で `TryConsumeActivationRequest` が true になり赤
  - P4（host が閉鎖を見ない）: 閉鎖は辞書を空にするので読み口は false で、`ClosedDirector_KeepsGateClosed` の最後の assert が赤
  - P5（`LoadCanceled` の組を数えない）: 取消の掃除は取り消す組の所有を取らないので、`LoadCanceled` の通知（`Unloading.cs` 675 行）の時点で、他に途中の組が無ければ読み口は false、写しは閉じている。突き合わせが違反を記録し、`TearDown` が赤になる経路が在る。どの既存の test が落ちるかは判定 C の run で記録する（§5 のとおり 0 件なら AC2 は不成立）
- 現在の問いを阻害する findings: なし
- 阻害しない findings（どれも凍結済み条件・常時契約への違反根拠を持たない。現スライスの実装と受け入れ条件は変えない）:
  - `docs/README.md` の本書の段落が古い（「凍結待ち」「revision 1」「未凍結で、実装キューではない。実装は未着手」と書いてある）。Phase A で足した handoff の索引で、AC の対象外。記録 commit で直すと implementation head の固定が崩れるので、Phase D の harvest で本書を消す時に段落ごと消す
  - `TestableSceneDirector.cs` の `TestableSceneDirector` の閉じ括弧と `UpdateActivationGateOracle` の doc comment の間に空行が無い（体裁だけ）。写しを消す後続の slice で一緒に消える
  - 決定記録（読み方の確定。合否を変えない）: AC1 の「B の Element」は、test では `UpdateSystemRuntime.RegisterElement` で layer に登録した Element である。`UpdateCoordinator` は Element を Scene に結ばない（`UpdateBehaviourAdapter` も layer に登録するだけ）ので、B の Scene に属する Element と同じ経路を通る。AC1 の「既に動いている Element は動き続ける」はこの Element で確かめる事にする
- 後続スライスへ移送する findings: なし
- 判定 C へ渡す事項:
  - P5 で `TearDown` が落ちた既存の test の名前を 1 件以上記録する（§5）。AC1b の新しい test も同じ理由で落ちるはずだが、§5 のとおり数えるのは既存の test
  - P2 で、名指しの test の他に落ちた既存の Scene の test を記録する（0 件でも不合格にしない）
  - 一次レビューが run で見るとした 2 点（AC2 の写しが「名前が在るのに組が無い」を記録しない事は、限定 run の `TearDown` が全部通る事で見える。`Rebind_FollowsTheNewDirector` の X の後片付けが最後まで進む事）
  - `Added_RequestsActivation_ForDirectCoordinatorRegistration` は AC の test ではないが限定 filter に入り、P0 で緑になる見込み
- 実行したテストコマンド: なし（発見 C は読むだけ）
- 判定必須のうち未実行: 全部（限定 run、P0〜P5 の patch の run）。判定 C が流す
- 未確認事項: 上の失敗経路と patch の読みは source の読みで、Unity では確かめていない
- 担当・モデル: Claude（Anthropic）。B の session とは別の新しい session。B と同じ系列なので、共通の盲点がありうる。モデルの版は記録しない

### 判定 C（2026-12-20）

- 入力: 引き継ぐ commit `0fe118b1`（implementation head `ff01ee83` の子孫で、差分は本書だけ）。開始時に HEAD・clean・implementation head が祖先である事を照合した。run の checkout はこの worktree の detached HEAD で、run ごとに clean と HEAD を確かめた
- 担当の交代: 前の判定 C の担当が、限定 run と P0 の run を取った後に消えた。同じ head・同じ script（`judge-runs.ps1`）・同じ patch の file のまま、後の担当が P1〜P5 を流して判定した。patch の 6 file は言明と突き合わせて読んだ（P0 を当てた `UpdateSystemHost.cs` は base `a64b9fe0` の版と一致。P1〜P5 は §5 の言明の誤りを 1 つだけ入れる）
- 限定 run（patch なし、§5 の filter、`-nographics`）: step `status=passed`・`exitCode=0`、自然終了、XML 888 件・passed 888・failed 0・root `Passed`、257 秒。§5 の表の 9 件（AC1・AC1b・AC3 の 3 件・AC4・AC5・AC2 の `Oracle_ComparesWhileScenesAreInTransition`）と `Added_RequestsActivation_ForDirectCoordinatorRegistration` が XML に在って `Passed`、`InputManagerTests` の 12 件も `Passed`。`SceneDirectorTestBase` を継ぐ test の `TearDown` の言明は全部通った（AC2 の写しが「名前が在るのに組が無い」を記録した test は無い）。`Rebind_FollowsTheNewDirector` は X の後片付けまで通った。run の間に他の Unity は無かった
- patch の run（filter `OneStarMaker.Tests.SceneSystem.`、381 件。どれも compile error 0、自然終了、Unity の終了コード 2 と `unity.log` の `Exiting with code 2 (Failed). One or more tests failed.`）:

| patch | 受け入れ条件 | 名指しの test | 結果 |
|---|---|---|---|
| P0 | AC1・AC1b（赤）、AC3（緑） | AC1・AC1b・AC3 の 5 件 | AC1・AC1b が赤（`TryConsumeActivationRequest opens` が false）。AC3 の 3 件は緑。他に AC4（閉鎖の後に開く）と AC5（Y に接続し直しても閉じたまま）が赤で、base の host の振る舞いどおり。`Added_RequestsActivation_ForDirectCoordinatorRegistration`・`Oracle_ComparesWhileScenesAreInTransition` は緑。failed 4 |
| P1 | AC1 | `…ReleaseFailed_OnRemoval_DoesNotBlockOtherScenesActivation` | 赤（`AC1: TryConsumeActivationRequest opens`）。AC1b も赤。failed 2 |
| P2 | AC3 | `…Removal_ViewOutInProgress_KeepsGateClosed` | 赤（`AC3 while ViewOut of A runs: HasSceneInTransition` が false）。既存の Scene の test が 138 件、`TearDown` の突き合わせ（`at PreUnloading:<名前>`）で落ちた（22 class、例 `SceneBoundChildTests.DialogUseCase_OpenWaitClose`）。failed 142 |
| P3 | AC3 | `…Loading_ClosesGate_UntilReady` | 赤（`AC3 while A is loading: the gate is closed` が true）。AC3 の他の 2 件と AC5 も赤。failed 4 |
| P4 | AC4 | `…ClosedDirector_KeepsGateClosed` | 赤（`AC4: the gate is closed after the closure` が true）。failed 1 |
| P5 | AC2 | 取消の掃除を通る既存の test の `TearDown` | 赤。既存の test が 48 件、`TearDown` の突き合わせ（`at LoadCanceled:<名前>`）で落ちた（12 class。例 `SceneDirectorCancellationTests.AddScene_CancelDuringPreLoad_CleansUp`、`SceneDemandTests.RemoveLoading_BeforePoNR_WaitsEnded`）。新しい test では AC1b だけが同じ理由で落ちた。failed 49 |

- P0 の run と他の Unity の重なり: P0 の run（11:56:09〜11:57:25 JST）の開始の 1 秒前に、別 session の全回帰ゲートの Unity（別 project の checkout）が起動し、終わりまで重なった。結果は使った。理由: 4 件の失敗はどれも gate の値の assert で、base の host の規則から決まる値と一致する（AC4・AC5 の赤も同じ）。fake は時間を使わない。crash・強制終了・compile error は無く、自然終了の終了コード 2 と log の目印が揃う。重なりで起きうる物（OOM・crash）はこの run に出ていない。P1〜P5 は他の Unity が居ない間に流した
- 機械検査（head `0fe118b1`）: `contract-audit` は違反なし（検査 1〜9）。`docs-audit` は検査 1・2 に違反なし（警告 7 件は検査 3 の harvest の頃合いで、本書の行は §7 が埋まった事によるもの）。AC6 の検索: 差分の file は §3 の 8 file、新しい test の `.meta`、本書、`docs/README.md`。`_unstableSceneIds`・`TrackSceneStability`・`_sceneDirectorBound` は 0 件。Runtime の差分に `public` を含む行の追加・削除は無い。`SceneEvent.cs` と、code の `_sceneEventSubject.OnNext` の行に差分は無い（検索の出力の該当行は本書の文の中）
- 判定: **GO**。AC1・AC1b・AC2〜AC6 が全部成立する。AC1・AC1b・AC3〜AC5 は限定 run で `Passed`、P0・P1・P3・P4 で名指しの test が赤、AC2 は限定 run で `TearDown` が全部通り、P2・P5 で突き合わせが既存の test を落とし、`Oracle_ComparesWhileScenesAreInTransition` が `Passed`。AC6 は機械検査と検索で成立
- 証拠: evidence bundle を Artifact Storage の task `update-activation-gate` に `evidence stage` し、別 process の fetch で確かめた（§0）。bundle の `commands.txt` に run ごとの条件と時刻がある
- 全回帰ゲートへ渡す事項: 判定 C の runner は `-nographics` で、VFX の test は AC の照合に使っていない。ゲートは §5 のとおり `-WithGraphics`。判定 C の後に製品・test の変更は無い（この記録 commit は本書だけ）
- 未確認事項: なし
- 担当・モデル: Claude（Anthropic）。B・発見 C の session とは別の新しい session（前の判定 C の担当とも別）。同じ系列なので、共通の盲点がありうる。モデルの版は記録しない

### 発見 C（2 回目、base の更新の後、2026-12-20）

- 種別: 発見。入力は implementation base `3ff6c359` から head `ed632bdf` までの commit で固定した差分と、`develop` が持ち込んだ差分（`git diff a64b9fe0 3ff6c359`）の相互作用（§0 の票のとおり、本スライスの差分そのものは読み直していない）。開始時に引継ぎ票を照合した（HEAD と渡された SHA が一致、clean、`ed632bdf` が HEAD の祖先で、そこから HEAD までの差分は本書だけ、PR の状態ブロックの引き継ぐ commit と implementation base / head が一致）。最初の起動指示の SHA は誤っていて照合で止め、進行役が状態ブロックと起動指示を直してから始めた。PR の timeline に、§6 に記録した物（2026-12-20 02:36 のコメント）の後の新着は無かった
- 使用した evidence bundle の取得案内・状態: 未生成（commit で固定した diff を直接読んだ）
- 機械検査（HEAD の記録 commit の前の tree）: `contract-audit` は違反なし（検査 1〜9）。`docs-audit` は検査 1・2 に違反なし（警告 7 件は検査 3 の harvest の頃合い）。AC6 の検索: `git diff --name-only 3ff6c359 HEAD` は §3 の 8 file、新しい test の `.meta`、本書、`docs/README.md`。`_unstableSceneIds`・`TrackSceneStability`・`_sceneDirectorBound` は `unity/Assets` で 0 件。Runtime の差分に `public` を含む行の追加・削除は無く、`_sceneEventSubject.OnNext` の行に差分は無い
- 新しい base での数え直し（source の読み）: `_sceneEventSubject.OnNext` を直接呼ぶ所は 8 か所（`Instances.cs` 810、`Loading.cs` 1320・1325・1582、`Unloading.cs` 411・422・511・725）、`TransitionSceneState` を呼ぶ所は 8 か所、`TakeClaim` は 3 か所、`PhasePreUnload` を呼ぶ所は 2 か所、`Quarantine` を呼ぶ所は 4 か所、`_currentScenes` から組を外すのは撤去・取消の掃除・閉鎖の 3 か所で、§6 の数と一致する。製品の code で `OnSceneEvent` を購読するのは今も `UpdateSystemHost` と `VfxSystem`（と Editor の probe）だけで、SS-4 は購読者を足していない（I3）
- §6 の「発見 C へ渡す事項」の読み:
  - (a) Switch・GoBack の 1 回の遷移の中の開いた区間: `SceneTransitions.RunAsync`（237〜252 行）は `_scenes.Remove(from)` の終わり（`fromEnd`）を待ってから `_scenes.Add(to)` を出す。from の組は終わりの時に辞書から外れ（`Unloading.cs` 499 行）、to の組は `Loading.cs` 1309 行で辞書に入るので、その間は読み口が false で gate が開く。前の base の旧い `SwitchSceneCore` も `UnloadSceneRequest` を待ってから `AddScene` を呼んでいた（`a64b9fe0` の `SceneDirector.Transitions.cs` 176・182 行）ので、この区間は SS-4 で新しく出来た物ではない。前の host も `Removed` で名前を外し `PreLoading` で入れるので同じ区間で開く。I1 の差ではなく、「全体で 1 つの gate」の意味（§1 の対象外）も変えない。from の解放が失敗した時は、遷移の層が `Fail(RemoveFrom)` で Add しない。from は隔離されて終わるので新しい gate は開き、前の host は閉じたままになる。これは I2・AC1 が狙う差そのものである
  - (b) 旧い遷移計画の削除: `ExecuteTransitionPlan`・`CreateTransitionPlan`・`TransitionPlanned` は source から消えた。`UnloadSceneRequest` を呼ぶ所は `UnloadScene`（`Unloading.cs` 37 行）と `BeginUnload`（`Operations.cs` 64 行）の 2 か所だけになった。新しい `SceneDirector.Transitions.cs` は `_transitions` へ転送するだけで、撤去の本体を直接呼ばない。I1 の探索した境界の経路が 1 つ減っただけで、所有を取る所と `PhasePreUnload` へ来る経路は増えていない
  - (c) `UnloadSceneRequest` の `catch when (showCalled)`（`Unloading.cs` 190〜195 行）: 捕まえるのは `RemoveScene` の await が戻った後に `FirstSubtreeFailure` を投げ直す所と、Show・`ThrowIfClosed` の例外である。解放の失敗の時は、`RemoveScene` の中で `Quarantine`（`TreeClosure.cs` 752〜780 行）が個体を終わらせ、所有を外して（`DetachClaim`）、終わりを公開してから戻る。`RemoveScene` は `ReleaseClaims` で所有を外し終えてから戻る（`Unloading.cs` 269・274 行）。catch の中は `TryHideAfterBodyFailure`（読込表示の Hide とログだけ）で、通知・所有・終わり・辞書に触れない。旧い Add の側の Hide の変更（`Loading.cs` 180〜240 行）も、表示と span だけを扱う。どちらも読み口の入力（辞書、`IsEnded`、`Claim`、lifecycle の状態）を変えない
- 現在の問いを阻害する findings: なし
- 阻害しない findings: なし（前の発見 C の「阻害しない findings」2 件は変わらず、扱いも同じ）
- 後続スライスへ移送する findings: なし
- 判定 C へ渡す事項:
  - 再利用の点検（flow.md の「限定 run と patch の run の再利用」）の入力: 前の run を取った head は `ff01ee83`。`D`（`git diff --name-only ff01ee83 ed632bdf -- . ':!docs'`）は `develop` の 32 file（`.meta` を除く）で、製品の file を含むので手順 2 の限定 run は取り直しになる。発見 C の読みでは、`D` は patch が触る `UpdateSystemHost.cs`・`SceneDirector.Operations.cs` を含まず、名指しの test の file（`SceneUpdateActivationGateTests.cs`）と、その入力の基底・fake（`SceneOperationTestBase`、`SceneDirectorTestBase`、`TestableSceneDirector`、`TestSceneBase`）も含まない（`FakeLoadingDisplay.cs` は `D` に在るが、`SceneDirectorTestBase` は `TestableSceneDirector` の `NullLoadingDisplay` を使う）。runner・`Packages/`・`ProjectSettings/` も含まない。手順 4 は、`D` の製品の file（`Unloading.cs`・`Loading.cs`・`SceneDirector.cs` など）が patch の経路に届くかを判断担当が決める。上の (c) の読みでは、Hide の扱いの変更は読み口の入力と通知を変えない
  - B の T1（head `ed632bdf`、941 件 Passed）は B の観測なので判定の入力にしない（§6）
- 実行したテストコマンド: なし（読むだけ）
- 未確認事項: 上の読みは source の読みで、Unity では確かめていない
- 担当・モデル: Claude（Anthropic）。B・前の発見 C・判定 C の session とは別の新しい session。同じ系列なので、共通の盲点がありうる。モデルの版は記録しない

### 判定 C（取り直し、base の更新の後、2026-12-20）

- 入力: 引き継ぐ commit `b1f3760a`（implementation head `ed632bdf` の子孫で、差分は本書だけ）。開始時に引継ぎ票を照合した（HEAD と渡された SHA が一致、clean、`ed632bdf` が HEAD の祖先で、そこから HEAD までの差分は本書だけ、PR の状態ブロックの引き継ぐ commit と implementation base / head が一致）。PR の timeline に、§6 に記録した物（2026-12-20 02:36 のコメント）の後の新着は無かった。run の checkout はこの worktree の detached HEAD で、run ごとに clean と HEAD を script が確かめた
- 再利用の点検（flow.md の「限定 run と patch の run の再利用」）: 前の run を取った head は `ff01ee83`。`D`（`git diff --name-only ff01ee83 ed632bdf -- . ':!docs'`）は `develop` の SS-4 の 41 行（`.meta` を含む）で、製品の file（`SceneDirector.Loading.cs`・`Unloading.cs`・`SceneDirector.cs`・`Instances.cs`・`Transitions/` など）を含むので、手順 2 の限定 run は取り直した。patch は 6 本とも取り直した（下の表）。点検 1（patch の file は `UpdateSystemHost.cs`・`SceneDirector.Operations.cs` で `D` に無い。新しい head で `git apply --check` が通り、同じ bytes のまま流した）と点検 3（`SceneOperationTestBase`・`SceneDirectorTestBase`・`TestableSceneDirector`・`TestSceneBase`・runner・`Packages/`・`ProjectSettings/` は `D` に無い）と点検 4（阻害の指摘による修正ではない）は満たす。点検 2 は P0〜P4 の名指しの test（`SceneUpdateActivationGateTests.cs`、`D` に無い）では満たし、P5 の名指しの集合（取消の掃除を通る既存の test の `TearDown`）では満たさない（`SceneDirectorTransitionTests.cs`・`SceneLegacyCompatTests.cs` などが削除の行を持って `D` に在る）。手順 4: どの patch も、誤りから assert までの経路が `D` の製品の file を通る（AC1・AC1b・P2 は `Remove` から `UnloadSceneRequest`・撤去・取消の掃除の `Unloading.cs`、P3 は `Add` の `Loading.cs`、P4 は閉鎖の `SceneDirector.cs`、P0 はその全部）ので、届かないとは言えない

  | patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 理由 |
  |---|---|---|---|---|---|
  | 限定 run | 表の全部 | §5 の表の 9 件と `TearDown` の突き合わせ | `ed632bdf` | 取り直し | 手順 2（`D` が空でない） |
  | P0 | AC1・AC1b・AC3 | AC1・AC1b・AC3 の 5 件 | `ed632bdf` | 取り直し | 手順 4。経路が `Unloading.cs`・`Loading.cs` の変わった撤去と追加を通る |
  | P1 | AC1 | `…ReleaseFailed_OnRemoval_DoesNotBlockOtherScenesActivation` | `ed632bdf` | 取り直し | 手順 4。`Remove` から隔離までが `Unloading.cs` の変わった `UnloadSceneRequest` を通る |
  | P2 | AC3 | `…Removal_ViewOutInProgress_KeepsGateClosed` | `ed632bdf` | 取り直し | 手順 4。撤去の所有と ViewOut が `Unloading.cs` を通る |
  | P3 | AC3 | `…Loading_ClosesGate_UntilReady` | `ed632bdf` | 取り直し | 手順 4。ロードが `Loading.cs` を通る |
  | P4 | AC4 | `…ClosedDirector_KeepsGateClosed` | `ed632bdf` | 取り直し | 手順 4。閉鎖が `SceneDirector.cs` を通る |
  | P5 | AC2 | 取消の掃除を通る既存の test の `TearDown` | `ed632bdf` | 取り直し | 点検 2（名指しの集合の test の file が `D` に在る）と手順 4 |

- 限定 run（patch なし、§5 の filter、`-nographics`、`tools/Harness/watch-unity-run.ps1` 越し）: step `status=passed`・`exitCode=0`、自然終了（強制の停止なし）、XML 941 件・passed 941・failed 0・root `Passed`、compile error 0、122 秒。§5 の表の 9 件（AC1・AC1b・AC3 の 3 件・AC4・AC5・AC2 の `Oracle_ComparesWhileScenesAreInTransition`）と `Added_RequestsActivation_ForDirectCoordinatorRegistration` が XML に在って `Passed`、`InputManagerTests` の 12 件も `Passed`。SS-4 が足した `ReadyFirstTransitionTests`・`SceneTransitionsTests` を含め、`SceneDirectorTestBase` を継ぐ test の `TearDown` の突き合わせは全部通った（写しが「名前が在るのに組が無い」を記録した test は無い）。`Rebind_FollowsTheNewDirector` は X の後片付けまで通った
- patch の run（filter `OneStarMaker.Tests.SceneSystem.`、428 件。どれも compile error 0、自然終了、step の `failure` は「失敗したテストがあります」「XML root result が Passed ではありません」と `Unity process が正常終了しませんでした: 2` で、`unity.log` に `Exiting with code 2 (Failed). One or more tests failed.` が在る。crash の記録は無い）:

  | patch | 受け入れ条件 | 名指しの test | 結果 |
  |---|---|---|---|
  | P0 | AC1・AC1b（赤）、AC3（緑） | AC1・AC1b・AC3 の 5 件 | AC1・AC1b が赤（`TryConsumeActivationRequest opens`）。AC3 の 3 件は緑。他に AC4（閉鎖の後に開く）と AC5（Y に接続し直しても閉じたまま）が赤で、base の host の振る舞いどおり。`Added_RequestsActivation_ForDirectCoordinatorRegistration`・`Oracle_ComparesWhileScenesAreInTransition` は緑。failed 4（前の head と同じ 4 件） |
  | P1 | AC1 | `…ReleaseFailed_OnRemoval_DoesNotBlockOtherScenesActivation` | 赤（`AC1: TryConsumeActivationRequest opens`）。AC1b も赤。failed 2 |
  | P2 | AC3 | `…Removal_ViewOutInProgress_KeepsGateClosed` | 赤（`AC3 while ViewOut of A runs: HasSceneInTransition`、lastEvent `PreUnloading:A`）。既存の Scene の test が 172 件、`TearDown` の突き合わせ（`at PreUnloading:<名前>`）で落ちた（24 class、例 `ReadyFirstTransitionTests.Coexists_ThenRemovesOld`）。新しい test では他に AC1・`Removal_ClosesGate_UntilEnded`（`TearDown` の突き合わせ）と `Oracle_ComparesWhileScenesAreInTransition` が落ちた。failed 176 |
  | P3 | AC3 | `…Loading_ClosesGate_UntilReady` | 赤（`AC3 while A is loading: the gate is closed`）。AC3 の他の 2 件と AC5 も赤。failed 4 |
  | P4 | AC4 | `…ClosedDirector_KeepsGateClosed` | 赤（`AC4: the gate is closed after the closure`）。failed 1 |
  | P5 | AC2 | 取消の掃除を通る既存の test の `TearDown` | 赤。既存の test が 58 件、`TearDown` の突き合わせ（`at LoadCanceled:<名前>`）で落ちた（15 class。例 `ReadyFirstTransitionTests.AddFails_KeepsOld`、`SceneDemandTests.MutualDemand_BothWithdrawnBeforePoNR_BothCleaned`）。新しい test では AC1b だけが同じ理由で落ちた。failed 59 |

- 前の head との差: patch の run の件数は 381 → 428 件、P2・P5 で落ちた既存の test は 138 → 172 件・48 → 58 件で、増えた分は SS-4 が足した `SceneOperationTestBase` の class（`ReadyFirstTransitionTests` など）の分である。名指しの test の赤・緑は前の head と同じ
- run と他の Unity: 起動の前に CIM で全 checkout の Unity.exe が 0 である事を確かめ、script が run ごとに 0 を確かめてから起動した。どの run の開始時にも他の Unity は無かった（`unityAtStart` が空）。run の間に working tree は変えていない
- 機械検査（head `b1f3760a`）: `contract-audit` は違反なし（検査 1〜9）。`docs-audit` は検査 1・2 に違反なし（警告 7 件は検査 3 の harvest の頃合い）。AC6 の検索: `git diff --name-only 3ff6c359 HEAD` は §3 の 8 file、新しい test の `.meta`、本書、`docs/README.md`。`_unstableSceneIds`・`TrackSceneStability`・`_sceneDirectorBound` は `unity/Assets` で 0 件。Runtime の差分に `public` を含む行の追加・削除は無く、`SceneEvent.cs` と `_sceneEventSubject.OnNext` の行に差分は無い。`SceneDirector.cs` の差分は comment の +3 −2 だけ
- 判定: **GO**（implementation head `ed632bdf`）。AC1・AC1b・AC2〜AC6 が全部成立する。AC1・AC1b・AC3〜AC5 は限定 run で `Passed`、P0・P1・P3・P4 で名指しの test が赤（P0 で AC3 は緑）、AC2 は限定 run で `TearDown` が全部通り、P2・P5 で突き合わせが既存の test を落とし、`Oracle_ComparesWhileScenesAreInTransition` が `Passed`。AC6 は機械検査と検索で成立
- 証拠: evidence bundle を Artifact Storage の task `update-activation-gate` に `evidence stage` し、別 process の fetch で確かめた（§0）。bundle の `commands.txt` に run ごとの条件と時刻がある。前の head の bundle は再利用していない
- 全回帰ゲートへ渡す事項: 判定 C の runner は `-nographics` で、VFX の test は AC の照合に使っていない。ゲートは §5 のとおり `-WithGraphics`。この判定 C の後に製品・test の変更は無い（この記録 commit は本書だけ）。ゲートの run の間も working tree を変えない（§6 の `StreamingPolicyMeasurementTests`）
- 未確認事項: なし
- 担当・モデル: Claude（Anthropic）。B・発見 C 2 回・前の判定 C の session とは別の新しい session。判断担当が自分で Unity を実行した。同じ系列なので、共通の盲点がありうる。モデルの版は記録しない

### 全回帰ゲート

- 状態: 通過（`a835d99d`）
- 流した head: `a835d99df397a12d1a8d117d7dc584c99f9aaeb7`（implementation head `ed632bdf` の後は本書の記録 commit だけ。`git diff --name-only ed632bdf a835d99d` は本書の 1 file）
- コマンド: 空 filter の `pwsh tools/run-tests.ps1 -WithGraphics`。`tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <worktree>\TestResults\full-gate-20261220-135556` を `Start-Process` で切り離して起動した（step の `filter` は空、`withGraphics` は真、Unity 6000.6.9f1）
- step: `status=passed`・`exitCode=0`、`failure` は空、compile error 0。Unity は自然終了（`unity.log` に `Exiting with code 0 (Ok)`、process の exitCode 0）。見張りは exit 0（`runner-exited`）、`forcedStop` 偽で、止めていない（`stall-note.json` は無い）
- XML: total 4571 / passed 4514 / failed 0 / skipped 57 / inconclusive 0、root の result `Passed`。skipped は `StreamingPolicyMeasurementTests` の計測 7 件、`ContentUnits` の case 16 件、`OverlayFromLocalEditsR8Tests` 2 件、`PlayerKindEndToEndTests` 13 件、`PlayerOverlayEndToEndTests` 19 件（`[Explicit]` 等。合否は見ない）
- 受容した失敗と結んだ既知の課題: なし
- 所要時間: 約 52 分（見張りの起動 13:55:56 JST〜終了 14:48:16 JST。step の `durationMs` は 3117360、XML の duration は 3071 秒）
- 他の Unity と working tree: 起動の直前に CIM で全 checkout の Unity.exe が 0 である事を確かめた（summary の `unityAtStart` も空）。run の終了（14:47:54 JST）の後、14:48:05 JST に別の checkout の Unity が起動したが、run とは重なっていない。触っていない。run の間に working tree は変えていない
- 証拠: XML・`unity.log`・`step.json`・`watch-summary.json` は worktree の `TestResults\full-gate-20261220-135556\`（git 管理外）。判定 C の bundle と C' の blind bundle には入れない。Phase D で主の checkout へ写して Artifact Storage に stage した（§9）
- 担当・モデル: Claude（Anthropic）。判定 C までの session とは別の新しい session。モデルの版は記録しない

## 8. Phase C'

- 状態: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）

## 9. Phase D

- 引継ぎの照合（2026-12-20）: 渡された SHA `d4a6adf4` と HEAD が一致、clean、implementation head `ed632bdf` が HEAD の祖先で、そこから HEAD までの差分は本書だけ。`develop`（`3ff6c359`）は HEAD の祖先。PR #311 の timeline に、§6 に記録した物（2026-12-20 02:36 のコメント）の後の新着は無かった
- C / C' の突合: 対象なし（`risk: normal` で独立レビューと証拠の監査を省いた）
- マージ判断: owner（未）
- 必要な Evidence の保存・取得・必須内容の閲覧確認: 判定 C の bundle（head `ed632bdf`、63 file）は判定 C の session の確認済みの結果を再利用し、Phase D でも別 process の fetch で status passed・63 file を確かめた。全回帰ゲートの Evidence（7 file: results.xml・unity.log・step.json・見張りの summary・launcher・runner の標準出力と標準エラー）は、worktree の原 source を主の checkout の artifacts 配下へ写し（file ごとの hash の一致を確かめた）、task `update-activation-gate` へ `evidence stage`（locality local、未昇格）し、別 process の fetch で status passed・7 file・results.xml（total 4571 / failed 0 / root `Passed`）を読めた。C' の blind bundle は未生成（省略）。Phase A snapshot・Phase B result snapshot は不要・未生成（§0）。削除前の本書は git の履歴に残る（この記録 commit）
- Evidence の日次清掃 job: 非仮想化の pwsh で `evidence schedule status` が `passed`
- 取得案内の引渡し確認: 取得案内は主の checkout の `artifacts/handoff-guides/update-activation-gate/`（git 管理外。削除予定の worktree ではない）に `judge-c-evidence-ed632bdf.md`・`judge-c-evidence-ff01ee83.md`・`full-regression-gate-evidence-a835d99d.md` の 3 つ
- harvest: `docs/updater/UPDATER_CURRENT_SPEC.md` の `UpdateSystemHost` の節に、gate が全体で 1 つで途中と数える区間、要求の印の立ち下がり、test の写しが移行の証拠である事、`VfxSystem` に残る通知の依存を足した（gate が何を読むかの 1 行は Phase B で直してある）。`SCENE_SYSTEM_PROGRAM.md` の SS-4 の「SS-4 から残る入力」の 2 を完了の記録に替えた。§2.6 の UpdateSystem の行は §0 の harvest to のとおり program の次の revision が直す（その旨を同じ項に書いた）。`docs/README.md` の本書の段落（発見 C の阻害しない findings の 1）を完了の項に替えた。`TestableSceneDirector.cs` の空行（同 2）は写しを消す後続の slice で消えるので直さない。全回帰ゲートの通過（`a835d99d`）からの差分は文書と本書だけで、全 EditMode の実行の入力に届かない（flow.md の「通過の後に head が変わった時」）
- 重なる open PR: `UPDATER_CURRENT_SPEC.md` は PR #265 も変える（例外の隔離の節で、本書の harvest の `UpdateSystemHost` の節と別）。`SCENE_SYSTEM_PROGRAM.md` は PR #309・#310 の側が後で取り込む時に解消する
- 削除確認: 本書は harvest の後の次の commit で削除する。`docs/` と `unity/Assets/Docs/` に本書への link は無く、名前を挙げるのは `SCENE_SYSTEM_PROGRAM.md` と `docs/README.md` の削除済みと書いた所だけ
- 通常の task 終了・後始末の状態と未完了事項: task `update-activation-gate` は `active/end-not-recorded`（version 1、配送待ち 0）。`end` は owner のマージ・完了の判断の後に記録する（未）。worktree の `TestResults\full-gate-20261220-135556\` は原 source として残す（Artifact Storage の copy と主の checkout の写しが在る）。worktree の後始末はマージの後
- 担当・モデル: Claude（Anthropic）。全回帰ゲートまでの session とは別の新しい session。モデルの版は記録しない
