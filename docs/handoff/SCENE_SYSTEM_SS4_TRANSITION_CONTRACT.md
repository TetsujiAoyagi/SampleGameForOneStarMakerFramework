# Scene System SS-4: 遷移を公開の契約の上へ移し、遷移の結果と重なりの規則を決める（slice）

## 0. メタデータ

- type: `slice`
- status: `D`（保存・引渡し確認は済んだ。次の commit で harvest し、この HANDOFF を削除する）
- branch: `claude/ss4-transition-contract`（`develop` の `0bca1e21` から）
- implementation base commit: `a64b9fe0`（PR #312（SS-4a）のマージ後の `develop`。計画の code の行番号は元の base `0bca1e21` の物）
- base の更新と照合（D-10）: 2026-12-20、`develop` の `a64b9fe0` を merge した（衝突なし）。`0bca1e21` から `develop` が進んだのは PR #312 だけで、変えたのは `SceneDirector.FailedLoadCleanup.cs`・`SceneRemovedLoadFailureTests.cs`・`05-scene.md` の 1 行・program の HANDOFF。merge の後の T1（run `45f5ac43`）で AC25 の (a)・(b) が Passed（§6.7）
- implementation head commit: `24b95f18b13decde47eec1e04d72c5a2406882cc`（`38b760cc` に独立レビュー 1 巡目の阻害の指摘 R1-B1・R1-B2 の修正を足した物（§6.9）。動作確認は `414395d6` で取った（§6.8））
- A3 凍結記録: owner（root）、2026-12-20、対象 revision 5。根拠: revision 5（`ebbd2b36`）への外部計画レビュー 2 件（PR #308 のコメント、2026-12-19 15:03 と 18:29）がどちらも凍結可・阻害なしと返し、owner が「外部レビューして blocker なし。凍結しよ」と指示した（会話の指示）。凍結の時に足したのは、2 件が勧めた追記（D-4 の `Result` の依存と hook の中の await、D-11 と AC12 の撤去中の閉鎖、§4 の GO までの道と最初の実測の役割。§5.1 の「凍結の前の外部計画レビュー」）と、この §0 だけである。撤去中の閉鎖の行は、今の `SceneRemoval` の戻り方（`SceneRequest.cs:247-270`）と D-11 の閉鎖の行から決まる戻り方を書いて名指しの test と patch P30 を足したもので、他の凍結条件の意味・合否は revision 5 から変えていない
- risk: `high`（program §9。公開 API（新しい遷移の入口と結果の型、`SceneBase` の注入、`CreateTransitionPlan` の削除）、並行処理（重なった遷移）を変える）
- owner: root（依頼者）
- created: 2026-12-17
- expires: 2027-03-31、または Phase D の harvest
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`（§5.3 の遷移計画、§5.4 の表示、§5.5 の Switch・GoBack・履歴、「SceneBase は遷移の API に触れない」の行と §5.14 の注入の行、`osm.scenes` の履歴の意味）、`docs/handoff/SCENE_SYSTEM_PROGRAM.md` §9・§10・§13（SS-4 の完了、旧い member の扱いの決定、SS-5 への入力）
- 由来: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-4（「SS-3 から移送した入力」を含む）、§6 の D、§7、§9 の R2-7、§10 の 4。[SCENE_SYSTEM_SS5_PRE_INVESTIGATION.md](SCENE_SYSTEM_SS5_PRE_INVESTIGATION.md) §6・§7（SS-4 が触る所と 5c・5f の入力）
- Phase A snapshot の取得案内・状態: 不要（判定 C の照合 script・機械向けの期待値を持たない。凍結する入力は tracked の HANDOFF だけ）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 確認済み（判定 C の session が 2026-12-20 に Artifact Storage の task `ss4-transition-contract` へ `evidence stage`、locality local。別 process の fetch で status passed・file 数一致。取得案内は主の checkout の `artifacts/handoff-guides/ss4-transition-contract/judge-c-evidence-24b95f18.md`（git 管理外））
- C' blind bundle の取得案内・状態: 確認済み（同じ task へ `evidence stage`、locality local。別 process の fetch で確かめた。取得案内は同じ directory の `cprime-blind-24b95f18.md`。所見は入っていない）
- 引継ぎ票:
  - 次の Phase・役割: 全回帰ゲート（Phase C の最終段。`flow.md` の「全回帰ゲート」）。実行と合否の読みを 1 つの新しい session で行う（実装の session ではない）。前提は全部済み: 判定 C は GO（§7、補いを含む）、証拠の監査は PASS（§8、2 巡）、外部実装レビューの所見が届いて阻害の指摘なし（§7）、判定 C と証拠の監査の所見の突き合わせ（§8）。
  - する事: 空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を 1 回流す（§5 の実行条件）。対象は implementation head `24b95f18`（この票を含む commit との差分は HANDOFF だけで、全 EditMode の入力に届かない）。判定 C が使った detached worktree `D:/repositories/unity/osm-v/ss4-j`（`24b95f18`、clean、Library は import 済み）を使ってよい。起動の前に `tools/Harness/README.md` の停止規則を読み、`tools/Harness/watch-unity-run.ps1` 越しに流す。既知の終了 stall（XML の完成の後に Unity の終了だけが進まない）は README の停止規則のとおり自分の run の Unity だけを止め、`flow.md` の例外の条件で読む。合否は `flow.md` の「合否」（今回の invocation の `step.json` が `status=passed`・`exitCode=0`、空 filter、自然終了か終了 stall の例外、XML 1 件以上・failed 0、root の result）。
  - 落ちた時: 受容できない失敗は直さず、§7 に記録して止まる（B へ戻すかと、`flow.md` の「落ちた時」の絞った run の可否は進行役が決める）。既知の失敗の受容は `flow.md` の 4 条件を全部満たす時だけ判断して記録する。B の T1 で環境の要る test（計測 7 件・E2E 19 件、§6.4）が落ちていた事に注意する（全件の run で同じ物が出たら、受容の 4 条件で判断する）。
  - 証拠: run の生の結果（XML・log・`step.json`・見張りの summary、止めた run なら `stall-note.json`）を Artifact Storage の task `ss4-transition-contract` に `evidence stage` し、別 process の fetch で確かめ、取得案内を主の checkout の `artifacts/handoff-guides/ss4-transition-contract/gate-full-24b95f18.md`（git 管理外）に置く。判定 C の bundle・C' の bundle には入れない。
  - 記録の書き方: §7 に「全回帰ゲート」の欄（流した head、コマンド、step の `status`・`exitCode`、XML の件数（total / passed / failed / skipped）と root の result、受容した失敗と結んだ既知の課題、所要時間、停止したなら停止の記録）を書く。implementation head 欄は `24b95f18` のまま。巡ごとの経過は PR のコメント 1 件。票は進行役が書き直すので変えない。
  - 起動の形（進行役、2026-12-20）: 各担当は進行役が非対話（`claude -p` 等）で 1 工程ずつ起こす。owner はリモートでしか答えられず、進行役も途中の問いに答えられない。担当は確認を求めず、決められる事は決めて記録し、停止規則に当たったら理由を PR のコメントと最終メッセージに書いて終える。他の担当・session を起こさない。出口で自分の記録 commit を push し、最終メッセージに push した SHA を書く。**PR の状態ブロックと本文は進行役が更新する（担当は触らない）。** Unity を起動する前に、全 checkout の `Unity.exe` を CIM で数え、他の Unity が居れば終わるまで待つ（全回帰を別 worktree の Unity の run と並べない）。長い Unity の run（約 34〜45 分）は `Start-Process` で切り離し、10 分以内の前景の確かめを繰り返して待つ（turn を終えると非対話の session が終わるため）。
  - 読む範囲: §0、§5、§6.4、§7。
  - 必要な権限: Unity の EditMode の全件（sandbox の外）、Artifact Storage の通常操作（stage・fetch）、push（`claude/ss4-transition-contract`）。
  - 停止規則: 上の「落ちた時」。Phase A へ戻す条件は §4 のまま。
  - 引き渡さないもの: 全回帰の結果を判定 C・証拠の監査の入力にしない。
  - task: Artifact Storage と workflow の taskId は `ss4-transition-contract`（進行役が start 済み）。

## 1. A0 planning packet

### 1.1 目的と利用者

- 目的: 画面の切替（Switch・GoBack・履歴・ローディング表示）を、Scene の寿命を調停する部分の外へ出し、寿命の公開の契約（`IScenes`・`ISceneInstance`）だけを使う遷移の層にする。遷移の呼び手が、遷移がどこまで進んでどう終わったか（新しい Scene の Ready、旧い Scene の終わり、表示の後始末、履歴の確定、失敗と取消の時に何が残ったか）を 1 つの結果で読め、重なった遷移の結果が決まっている状態にする。将来、別の遷移の手順（新しい Scene を先に Ready にしてから旧い Scene を外す等）を、寿命の調停と個体の手順を作り直さずに足せる事を示す。
- 利用者: (a) OSM で画面の切替を書くゲーム開発者。(b) Scene System を変更する担当（人と AI）。

### 1.2 現況（base `0bca1e21`）

**SS-1〜SS-3 が完成させた事（出発点。作り直さない）。** 新しい入口 `IScenes`（`Add` / `AddChild` / `Remove` / `Find` / `Closed` / `Events`）、個体の参照 `ISceneInstance`（`Identity`・`HasReachedReady`・`IsClosing`・`IsAvailable`・`WhenReady`・`WhenEnded`）、要求の値 `SceneRequest`（`Outcome` が `SceneAddOutcome`）と撤去の値 `SceneRemoval`（部分木の解放の失敗は `SceneReleaseFailedException`）、木を閉じる契約。契約は `05-scene.md` §5.13・§5.14〔確認〕。

**遷移は寿命の調停（A）の partial の中にある**〔確認〕。

- `SceneDirector.Transitions.cs`（280 行）が `SwitchScene` / `GoBack` / `ClearHistory` / `ExecuteTransitionPlan` を持つ。履歴は `SceneDirector` の field `_sceneHistory`（`Stack<SceneHistoryEntry>`、最大 8。`SceneDirector.cs:101-146`）、表示は `_loadingDisplay`（`:125`）。
- Switch の手順は「Show（`ct` が効くのはここだけ）→ PoNR → 履歴を積む → 旧い Scene の名前の Unload → 新しい Scene の旧い `AddScene` → finally で Hide」に固定（`Transitions.cs:109-217`）。**履歴は Unload と Add の前に積む**ので、失敗した遷移の後にも entry が残る（`:157-171`。`05-scene.md` の `osm.scenes` の履歴の説明もこれを書いている）。GoBack は成功の後にだけ Pop する（`:92-93`）。
- 重なった遷移の規則は無い。2 つの Switch は並行に進み、互いの Unload / Add が交錯する〔確認。直列化の code が無い〕。
- Show が取消・失敗で投げた時は Hide を呼ばない（`:135-140`）。`ILoadingDisplay.Hide` は「Show が呼ばれていない場合は何もしない」契約（`ILoadingDisplay.cs:24-28`）。
- 旧い `UnloadScene` の表示は、撤去が解放の失敗で投げると Hide を通らない（`SceneDirector.Unloading.cs:162-192`。Hide が finally に無い）〔確認〕。旧い `AddScene` の表示は finally で閉じる（`SceneDirector.Loading.cs:209`）。
- R-3 の守り（距離政策の候補を Switch・GoBack・遷移計画に乗せない）は `ThrowIfStreamByDistanceCandidate` が `SceneResourceMap` を引いて同期に `InvalidOperationException`（`Transitions.cs:223-245`）。

**Add の手順からの遷移の起動は、SS-1 で旧い入口の後処理だけに残った**〔確認〕。`RunLegacyPostProcess` の最後に、旧い要求の担い手が個体ごとに 1 回 `CreateTransitionPlan()` を呼び、返れば `ExecuteTransitionPlan` を await する（`SceneDirector.Loading.cs:394-410`、印は `SceneLifetime.TransitionPlanned`）。新しい入口は起動しない。`SceneBase.CreateTransitionPlan` の override は test の外に 0 件（test は `SceneDirectorTransitionTests`・`SceneLegacyCompatTests` の 2 file 4 か所）〔確認〕。なお Switch の中の Add は旧い `AddScene` なので、遷移先が計画を返すと Switch の中で入れ子の遷移が走る（`Transitions.cs:182-186` の NOTE）。

**`SceneBase` は遷移の API に触れている**〔確認〕。`05-scene.md` は「SceneBase は SceneDirector を知らない。…遷移 API には触れない」（`:318`）・「遷移は SceneTransitionPlan で宣言的に行う」（`:361`）と書くが、`SceneBase.SceneController`（`ISceneController`、`SwitchScene` / `GoBack` / `ClearHistory` を含む。`SceneBase.cs:151`）が注入され、SampleGame の 3 つの Scene が hook や UI の handler から Switch を呼ぶ: `TitleScene`（`OnLoaded` で `TitleView.OnStartRequested` を購読し、start-button の操作の handler から `.Forget()`。自動では進まない。`TitleScene.cs:44-95`。購読は Ready の前の `OnLoaded` で、Ready の前の押下と連打を止める所は Title にも `UISystem` にも見当たらない〔code の読解。Play では未確認〕）、`HomeScene`（`OnStabled` で `SceneFlow.EnterInGame` を await。自分の祖先 `OutGameScene` を外す形。`HomeScene.cs:34-42`）、`ResultScene`（`OnStabled` で `StopWorldOperations()` の後に `SceneFlow.EnterOutGame` を await する。自分の祖先 `InGame` を外す。`ResultScene.cs:39-66`）。`SceneFlow`（49 行）は名前の組で `SwitchScene` を呼ぶ 3 つの関数。

**表示の利用者。** `ILoadingDisplay` の実装は SampleGame の `NullLoadingDisplay` だけ。製品の code で `LoadingDisplayType.None` 以外を Add / Unload に渡す呼び手は 0。Switch は既定の `BlackScreen`〔確認〕。test は `SceneDirectorTelemetryTests`・`SceneOperationBoundaryTests`・`SceneLegacyCompatTests`・`SceneTreeClosureTests` が Add / Unload に表示を渡す。

**観測。** Switch は span `SceneTransition`（target は遷移先の名前、memory の差分の payload、閾値を超えると `[⚠ Memory] … after SwitchScene a → b` の bottleneck）を出す（`Transitions.cs:128-216`）。`osm.scenes` の写し（`SceneDirector.DebugSnapshot.cs:60-66`）は履歴（新しい順の `{from, to}`）と `CanGoBack` を載せる。

**旧い member の呼び手（SS-3 の後。program §9 の SS-4 の「SS-3 から移送した入力」）。** `ISceneOperations` は Framework の test 5 file だけ（製品 0、SampleGame 0）。`AddScene` / `UnloadScene` は Framework の `Bootstrap`（7 行）、Framework の test 24 file、SampleGame の test 7 file 40 行、SampleGame の Editor の検証 probe 1 か所。`ISceneController` の Switch は `SceneFlow` 3・`TitleScene` 1。待たれない旧い `BeginAdd` の `Request` の失敗が個体の失敗でない時にログされない件（SS-2 から移送）は、`ISceneOperations` の中に在る。

### 1.3 制約

- AGENTS.md の常時契約。特に Game → Framework の一方向、asmdef の参照を足さない、`#nullable enable`、`record` を使わない、Unity の偽 null、test で `Task.Delay` / `Thread.Sleep` を使わない、`SceneState` の 14 値を変えない。
- program §10: 観測（span の名前・stage・`osm.scenes` の既存の項目）は足すだけ。既存の test は資産として使い、呼び手の戻り方を言明する物は guard として残す。
- program §7: 共存する遷移の製品の手順、写しの遷移、手順の選択の規則、Update・描画の制御は作らない。
- program §6 の D の依存は「A の公開の契約だけ」。
- 寿命の契約（`05-scene.md` §5.14 の hook の中の要求の規則、木を閉じる規則）は変えない。

### 1.4 対象外

- `SceneDirector` の内部の分割（A・B・C・E）。SS-5。
- 旧い member の削除の実行（決定はここ。実行は SS-5 の 5f。§2.5 の D-6）。
- 共存の遷移・写しの遷移・Update と描画の制御（program §7）。
- `ISceneStreamingBackend` の doc comment（SS-3 から残る入力の 1）。このスライスは backend を触らない。
- 遷移の演出（`ILoadingDisplay` の実装）。SampleGame の `NullLoadingDisplay` のまま。

### 1.5 未決事項

なし（担当が決めた事は §2.5）。

### 1.6 UC ごとの利用者の入力

| UC | 利用者が選ぶ・入れる物 | 機械が決める物 | 誰がいつ決めるか | 目的からの正当化 |
|---|---|---|---|---|
| 画面を切り替える | 外す Scene（個体。無ければ null）と出す Scene の名前。必要なら context・表示の種類 | 受理・拒否（重なり、外す Scene が閉じ始めている、R-3）、手順の順序、表示の Show / Hide、履歴の確定、結果 | 実行時に呼び手（Scene の hook・UI の handler）。表示の種類は既定値 `BlackScreen` | 外す Scene を名前でなく個体で指すのは、同じ名前の次の世代を外さないため（program §5 の (5)）。出す Scene は名前しか無い（まだ個体が無い） |
| 戻る | なし（必要なら context・表示の種類） | 履歴の先頭、拒否（履歴が空・重なり）、結果、履歴の Pop | 実行時 | 戻り先は履歴が知っている |
| 履歴を消す | なし | なし | 実行時 | 今と同じ |
| 結果を読む | なし | 結果の各項目 | 自動（遷移の終わり） | 目的の「1 つの結果で読める」 |

## 2. 意思決定と受け入れ境界

### 2.1 このスライスが答える問い

Switch・GoBack・履歴・表示を、寿命の調停（A）の internal を使わない遷移の層（D）に移した時、遷移の結果（新しい個体の Ready、旧い個体の終わり、表示の後始末、履歴の確定、失敗と取消で残った物）を分けて返し、重なった遷移の結果を決められるか。「新しい Scene を先に Ready にしてから旧い Scene を外す」別の手順を、test の中の code として、A と個体の手順（B）を変えずに書けるか。

### 2.2 進める最低条件

#### 不変条件（起きてはいけない事）

- **I1 遷移の層は A の internal に触れない。** D の型（nested・compiler の生成した型を含む）の IL が参照する型・member のうち、`OneStarMaker.Runtime.SceneSystem` の名前空間（D 自身を除く）に宣言された物は全部 public で、`SceneDirector`・`ISceneController`・`ISceneOperations`・`ISceneQuery`・`SceneBase`・`SceneLifecycleManager` を参照しない。reflection（`System.Reflection` の member、`Type.GetType`、`Activator`）と `dynamic`（`Microsoft.CSharp.RuntimeBinder`）を使わない（文字列で A の型を引く迂回を塞ぐ）。
  - 崩しうる経路: `IScenes` を `SceneDirector` へ cast して internal を呼ぶ。`SceneRequest` の internal（`InstanceCore`・`Fix`）を読む。`ISceneInstance` を internal な `SceneInstance` へ cast する。`SceneDirector` の public な名前の query（`IsSceneLoaded`・`GetLoadedScene`）で個体の代わりに名前を照合する。
  - 探索した境界: `IScenes`・`ISceneInstance`・`SceneRequest`・`SceneRemoval`・`SceneAddOutcome`・`SceneEnd`・`SceneResourceMap` の公開面で D の手順が書ける事（§2.5 の D-2）。未確認: compiler が async の state machine に入れる参照の形（IL の走査で拾う。§5.2）。
- **I2 Show を始めた遷移は、どの終わり方でも Hide を 1 回試み、その失敗を観測できる。** D が Show の呼び出しを始めた遷移は、Show が戻ったか投げたかに依らず、結果を返す前に Hide を 1 回だけ呼ぶ（Show を呼ばない遷移（`None`・拒否）は 0 回）。Hide が投げた時に保証するのは、試みた事と、その例外が結果（`DisplayFailure`）に載る事だけで、表示が消えた事ではない。旧い `UnloadScene` / `AddScene` も、Show を始めたら Show の成否に依らず Hide を 1 回試みる（D-7）。前提は `05-scene.md` §5.14 の有限性と同じで、`ILoadingDisplay` の Show / Hide が有限の時間で戻るか投げる事。Director の閉鎖は Show の取消として届く（D-4）ので、Show が token に従う限り閉鎖で表示は残らない。
  - 崩しうる経路: Show が取消・失敗で投げた後に Hide を呼ばない（今の `Transitions.cs:135-140`、旧い Add の `Loading.cs:168-181` の catch、旧い Unload の `Unloading.cs:165`）。旧い Unload の撤去が投げて Hide を飛ばす（今の `Unloading.cs:187-191`）。Director の閉鎖で途中から抜ける。拒否（重なり）で Show の前に抜ける経路は Show を呼んでいないので対象外。
  - 未確認: Hide 自身が投げた時の再試行はしない（Hide の失敗は結果に書く。§2.5 の D-4）。
- **I3 履歴は、寿命の段（旧い個体の終わりと新しい個体の Ready）が両方成立した遷移だけが変える。** Switch はその時だけ積み、GoBack はその時だけ Pop する。寿命の段のどれかが失敗・取消・拒否で終わった遷移は履歴を変えない。Hide だけが失敗した遷移は、寿命の段は成立しているので確定した履歴を保つ（状態は Failed・段 Hide で、履歴の変化は Pushed / Popped）。履歴へ書く時点（寿命の段の後の確定）より前に `ClearHistory` か Director の閉鎖があった時は、遷移は履歴を変えず（積まない・Pop しない・消えた entry を戻さない）、履歴の変化は Discarded（D-5）。確定の後の `ClearHistory`・閉鎖は、その遷移の履歴の変化（Pushed / Popped）を書き換えない（`History` は空になる）。
  - 崩しうる経路: PoNR の後、Unload / Add の前に積む（今の `Transitions.cs:157-171`）。GoBack が Pop を例外の前に行う。重なりの拒否の時に積む。
- **I4 重なった遷移は互いの手順に作用しない。** 進行中の遷移（Switch・GoBack・旧い入口の糖衣を含む）がある間の新しい遷移は、同期に拒否され、Show も撤去も Add も履歴の変更も行わない。進行中の遷移の結果は、後の呼び出しで変わらない。
  - 崩しうる経路: 進行の印を await の後に立てる（同じ frame の 2 回目が通る）。印を例外の経路で下ろさない（以後の遷移が全部拒否される）。旧い入口の糖衣が印を見ない。
  - 前提と、base に在る既知の例外: 進行の印が下りるのは、`IScenes.Remove` と `Add` の結果が有限の時間で決まる時である（I2 と同じ前提）。base には、この前提が破れる順が 1 つ在る。ロード中（`OnStabled` の途中を含む）に `IScenes.Remove` で外した個体の `OnStabled` が、その後で例外を投げると、撤去が終わらない（PR #309 の branch の `SceneNoReadyHoldTests.EveryRemoval_Converges` を、base に test だけを足した `939bcc89` で流した実測。`Remove/PStabled/PStabled` を含む 11 組）。同じ時点（`OnStabled` の途中で外す）の旧い `UnloadScene` は終わった（同じ run の `Legacy/PStabled/PStabled`。旧い `UnloadScene` が終わらないのは、外す時点がそれより前の 5 組）。この順に当たるのは、ロード中の個体の `OnStabled` の中から、その個体か祖先を外す遷移を出し、その後に同じ `OnStabled` が投げる呼び手である。D-9 の後の SampleGame の 3 つの発行元はこの形ではない（Home と Result は Ready の後に出し、Title は handler から出す）。この形を取り得るのは、旧い `SwitchScene` の糖衣を hook から呼ぶ利用者の code と、D を hook から直接呼ぶ利用者の code である。当たれば遷移は終わらず、進行の印が下りない。旧い `SwitchScene` は名前の `UnloadScene` を使うので、今は終わる順が、D へ移すと終わらなくなりうる。D は `IScenes.Remove` を使い、同じ時点の `Remove` は base で終わらない（`Remove/PStabled/PStabled`）ので、再現すると予想する。旧い Switch を D へ移す事で新しい停止と進行の印の固着が生じるかは、AC25 の比較の test で判定する。AC25 は GO の条件で、この前提を理由に外さない。再現した時の扱いは D-10。
- **I5 拒否と PoNR の前の取消では、遷移は何も変えない。** 拒否・Show の取消・Show の失敗で終わった遷移は、`Remove` も `Add` も呼んでおらず、履歴は呼ぶ前と同じ。外部の code が同じ間に旧い個体を外す事は止めない（`IScenes.Remove` は誰でも呼べる。A2 の R-F の指摘で、旧い個体の状態そのものを言う元の文言から改めた）。同じ間の `ClearHistory` と Director の閉鎖による履歴の変化は、遷移の変化ではない（D-5）。
- **I6 A と B の file の変更は §3 に挙げた理由の物だけ。** 「先に Ready、後で Remove」の手順の test を通すための A・B の変更は 0。

#### 成立条件（起きなければならない事）

- **E1 結果が段ごとに分かれる。** 遷移の結果は、状態（完了・取消・拒否・失敗）、拒否の理由、失敗した段、旧い個体とその終わり方、新しい個体とその要求の結果、履歴の変化、表示の失敗を別々に持つ。
- **E2 Switch・GoBack・`ClearHistory`・`CanGoBack` が D の上で今と同じ利用者の操作で動く。** 旧い `ISceneController` の 3 member は D の糖衣として、今の戻り方（成功で正常、取消で `OperationCanceledException`、失敗で元の例外、空の履歴の GoBack で `InvalidOperationException`、R-3 で同期の `InvalidOperationException`）を保つ。重なりの拒否は `InvalidOperationException`（新しい規則）。
- **E3 SampleGame の 3 つの Scene と `SceneFlow` が新しい遷移の入口で、外す Scene を個体で指して切り替える。** 遷移の連鎖（Title → Home → InGame。Home が着いたらすぐ次へ進む）は Game が持ち、前の遷移の結果の後に次の遷移を出す（D-9）。D は待ち行列もゲームの規則も持たない。
- **E4 「先に Ready、後で Remove」の手順が、test の中の code として、公開の契約だけで、実の Scene System の木を通して成り立つ**（R2-7）。新旧の個体が同時に `IsAvailable` である時点があり、新しい Add が失敗した時は旧い個体が残り、旧い個体の Remove が失敗した時と表示が失敗した時は手順の結果が終端まで決まる。
- **E5 観測を保つ。** span `SceneTransition`（target・memory の payload・bottleneck の文言）と `osm.scenes` の履歴・`CanGoBack` の項目は残る。履歴に entry が載る時点は I3 に変わる（§2.5 の D-5）。

### 2.3 受け入れ条件

test の完全名の接頭辞: Framework は `OneStarMaker.Tests.SceneSystem.`（既存の test と同じ namespace。folder は `Tests/Scene/` のまま）。D の test は新しい class `SceneTransitionsTests`、境界の検査は `SceneTransitionsBoundaryTests`、手順の test は `ReadyFirstTransitionTests`。どれも `OneStarMaker/Tests/Scene/` に置き、`SceneDirectorTestBase` の実の Director（`TestableSceneDirector`）と `FakeLoadingDisplay`（Show / Hide の回数と、投げる・止める制御を足す）で組む。

| AC | 検証する条件 | 観測 | 名指しの test（`SceneTransitionsTests.` 以外は class を書く） |
|---|---|---|---|
| AC1 | I1 | D の型の IL の参照の検査が違反 0。検査器が違反を拾う事を、internal を参照する test の中の型と、reflection で型を引く test の中の型で確かめる | `SceneTransitionsBoundaryTests.TransitionLayer_ReferencesOnlyPublicSceneContract`、`SceneTransitionsBoundaryTests.Scanner_FlagsInternalReference`、`SceneTransitionsBoundaryTests.Scanner_FlagsReflection` |
| AC2 | E1・E2 | 成功の Switch: 状態 Completed、旧い個体の `WhenEnded` が完了・`SceneEnd.Reason` が撤去、新しい個体の要求が Ready、履歴が Pushed、Show・Hide 各 1 回 | `Switch_Completes_WithSeparatedResult` |
| AC3 | I5・I2・I3 | Show の取消: 状態 Canceled、旧い個体が `IsAvailable`、新しい名前の個体が無い（`Find` が null）、履歴が呼ぶ前と同じ、Hide が 1 回 | `Switch_CanceledWhileShowing_ChangesNothing_AndHides` |
| AC4 | I2・I3 | Show の失敗（取消でない例外）: 状態 Failed・段 Show、AC3 と同じく何も変えず、Hide が 1 回、失敗の例外を結果が持つ | `Switch_ShowFails_ChangesNothing_AndHides` |
| AC5 | I2・I3・E1 | 新しい個体の生成の失敗（`OnLoaded` が投げる）: 状態 Failed・段 AddTo、旧い個体は終わっている、新しい要求の結果が NotReady、履歴が変わらない、Hide が 1 回 | `Switch_AddToFails_KeepsHistory_AndHides` |
| AC6 | I2・I3・E1 | 旧い個体の解放の失敗: 状態 Failed・段 RemoveFrom、旧い撤去の結果が `SceneReleaseFailedException`、新しい要求を出していない（`Find` が null）、履歴が変わらない、Hide が 1 回 | `Switch_RemoveFromFails_DoesNotAdd_AndHides` |
| AC7 | E1・I3 | Hide の失敗: 新しい個体 Ready・旧い個体の終わり・履歴 Pushed、状態 Failed・段 Hide、表示の失敗の例外を持つ。GoBack の Hide の失敗は Popped | `Switch_HideFails_ReportsDisplayFailure`、`GoBack_HideFails_KeepsPop` |
| AC8 | I4 | 進行中（Show を止めた fake）に 2 回目の Switch・GoBack・旧い `SwitchScene`: 2 回目は同期に Rejected(Busy)（旧い入口は同期でなく即座に失敗したタスクの `InvalidOperationException`）、Show の回数が 1 のまま。1 回目を進めると 1 回目は Completed で、結果は 2 回目が無い時と同じ。完了の後の 3 回目は受理される | `Overlapping_IsRejected_AndDoesNotAffectInFlight` |
| AC9 | I4 | 進行の印は失敗・取消の後に下りる: AC3（Show の取消）・AC4・AC5 の後の次の Switch が受理される | `Busy_IsReleased_AfterFailureAndCancel` |
| AC10 | I5 | 外す個体が閉じ始めている（`Remove` の後）・終わっている時: 同期に Rejected(FromLeaving)、Show 0 回 | `Switch_FromLeaving_IsRejected` |
| AC11 | I3・E2 | GoBack: 成功で Popped・戻り先 Ready。失敗（戻り先の生成の失敗）で履歴が変わらない。空の履歴で Rejected(HistoryEmpty)、旧い `GoBack` は `InvalidOperationException` | `GoBack_PopsOnlyOnCompletion`、`GoBack_EmptyHistory_IsRejected` |
| AC12 | E2・D-11 | 旧い `ISceneController.SwitchScene` / `GoBack` / `ClearHistory` の戻り方が D-11 の表のとおり。既存の `SceneDirectorTransitionTests` の戻り方の言明（R-3 の 7 件は失敗したタスク。そのうち `SwitchScene_StreamByDistanceCandidate_RejectsFromAndTo` の後半は、登録済みでロードしていない候補の from の名前を拒否し、Show 0 回）を保ち、足りない行を足す: 生成の失敗で元の例外、Add の段で hook が取消の例外を投げた時に正常に戻る、解放の失敗で元の例外、閉鎖の後で `ObjectDisposedException`。撤去の途中の閉鎖（凍結の前の外部計画レビュー 18:29 の P2）: from の撤去をゲートで止め（from の hook で止める）、from の `IsClosing` を観測してから Director を閉じ、ゲートを開く。D は状態 Failed・段 RemoveFrom・失敗の例外が `ObjectDisposedException`・`ClosedByDirector` が true・to の Add が無い・Hide が 1 回・`IsBusy` が false。旧い `SwitchScene` は `ObjectDisposedException` を返す | `SceneDirectorTransitionTests` の残す test（§5.3）、`SceneDirectorTransitionTests.SwitchScene_AddToFails_ThrowsOriginal`、`SceneDirectorTransitionTests.SwitchScene_AddToHookThrowsOce_ReturnsNormally`、`SceneDirectorTransitionTests.SwitchScene_RemoveFromReleaseFails_ThrowsOriginal`、`SceneDirectorTransitionTests.SwitchScene_AfterClose_ThrowsObjectDisposed`、`Switch_DirectorClosedDuringRemove_FailsAtRemoveFrom`、`SceneDirectorTransitionTests.SwitchScene_DirectorClosedDuringRemove_ThrowsObjectDisposed` |
| AC13 | I2・D-7 | 旧い入口の表示: (a) 旧い `UnloadScene` の撤去が解放の失敗で投げても Hide が 1 回、(b) 旧い `UnloadScene` の Show が投げても Hide が 1 回、(c) 旧い `AddScene` の Show が投げても（取消・失敗）Hide が 1 回で、合流者の結果は今の test のまま、(d) 撤去の失敗と Hide の失敗が重なると元の解放の例外が投げられ、Hide の例外の log が 1 回、(e) 旧い `AddScene` で本体が成功し Hide だけが投げると、Hide は 1 回だけ呼ばれ（finally で呼び直さない）、Hide の例外が投げられる、(f) 旧い `AddScene` で本体（生成）と Hide が両方投げると、本体の元の例外が投げられ、Hide は 1 回、Hide の例外の log が 1 回 | `SceneLegacyCompatTests.LegacyUnload_ReleaseFailure_HidesDisplay`、`SceneLegacyCompatTests.LegacyUnload_ShowFails_HidesOnce`、`SceneLegacyCompatTests.LegacyAdd_ShowFails_HidesOnce`、`SceneLegacyCompatTests.LegacyUnload_ReleaseAndHideFail_ThrowsOriginal`、`SceneLegacyCompatTests.LegacyAdd_HideFails_HidesOnce`、`SceneDirectorTelemetryTests.HideInFinallyFailure_StopsBeforeLinkedTokenDisposal`（§5.3 で書き直す） |
| AC14 | E4・I6 | 「先に Ready、後で Remove」: (a) 新旧が同時に `IsAvailable` の時点がある → 旧い個体を外す → 新しい個体だけ残る。(b) 新しい Add の失敗で旧い個体が `IsAvailable` のまま。(c) 旧い個体の解放の失敗で、手順の結果が新しい個体 Ready・旧い撤去の失敗で決まる。(d) 表示の Show の失敗で何も変えず、Hide の失敗で新旧の結果が決まったまま表示の失敗を持つ。手順の型も AC1 の検査器で公開の契約だけと確かめる | `ReadyFirstTransitionTests.Coexists_ThenRemovesOld`、`ReadyFirstTransitionTests.AddFails_KeepsOld`、`ReadyFirstTransitionTests.RemoveOldFails_ResultIsTerminal`、`ReadyFirstTransitionTests.DisplayFails_ResultIsTerminal`、`ReadyFirstTransitionTests.Procedure_ReferencesOnlyPublicSceneContract` |
| AC15 | E3・D-9 | SampleGame の製品の code が旧い `ISceneController` の Switch・GoBack・`ClearHistory` を呼ばない（M2）。Editor の Play で、Title が `Stable` になるのを待ち、start-button の操作を 1 回送り（既存の `SampleGameUnitPlayProbe.SendTitleStart`。Game に自動の遷移を足さない）、Home を経て `InGameSession` が `Stable` になる。その時の `osm.scenes` に `InGameSession` が `Stable` で載り、`OutGameScene`・`Title`・`HomeScene` が載らず、Play の開始からの Error の log が 0（T3。§5 の検証経路）。Result → Title は T3 で通さず、AC22 の (b) で示す | 機械検査 M2、T3 の観測、`SampleGame.Tests.Scene.SceneFlowTests.FindAncestor_ReturnsAncestorInstance`、`SampleGame.Tests.Scene.SceneFlowTests.FindAncestor_MissingAncestor_Throws` |
| AC16 | E5 | span `SceneTransition` が成功で success、失敗で failure、target が遷移先の名前。`osm.scenes` の履歴が新しい順の `{from, to}` で、寿命の段が失敗した遷移の後に entry が増えない。Hide だけが失敗した遷移は span が failure で、entry は確定している | `Switch_EmitsTransitionSpan`、`SceneDirectorDebugSnapshotTests` の履歴の test（§5.3） |
| AC17 | §2.5 の D-3 | `CreateTransitionPlan` と `SceneTransitionPlan` が無い（機械検査 M3）。旧い `AddScene` の後処理が遷移を起動しない | 機械検査 M3、`SceneLegacyCompatTests` の書き直し（§5.3） |
| AC18 | I2・I4・D-2 | Show を止めている間に Director を閉じる: 遷移は Failed・`ClosedByDirector`、`Remove`・`Add` を呼んでいない、Hide が 1 回、`IsBusy` が false。閉鎖の後の Switch は同期に Rejected(Closed) | `Switch_DirectorClosedDuringShow_FailsAndHides` |
| AC19 | I2・E1・D-2 | 新しい個体の Add を止めている間（`OnLoaded` を止める）に Director を閉じる: 遷移は Failed・段 AddTo・`ClosedByDirector`、Hide が 1 回、履歴が変わらない、`Result` が完了する | `Switch_DirectorClosedAfterPointOfNoReturn_ResultIsTerminal` |
| AC20 | I5・D-4 | Show を止めている間に外部が外す個体 `A`（1 世代目）を `Remove` し、`Add("A")` で 2 世代目を Ready にする。Show を進めると遷移は 1 世代目の撤去の終わりを待ち、2 世代目は `IsAvailable` のまま残る | `Switch_FromReplacedDuringShow_RemovesOnlyCapturedInstance` |
| AC22 | D-9・I4 | 実の Director で、Game の発行元の形を通す。hook から出す側は、test の中に D-9 と同じ手順（`OnStabled` は await せず、Ready と捕まえた遷移の結果の後に出す）を書く。(a) Title・Home の形: 木 `Root → Out → {Title, Home}`・`Root → In`。Ready の Title に外から `Switch(Title, Home)`、Home の `OnStabled` が手順で `Switch(Out, In)` を出す。両方 Completed、`In` が `IsAvailable`、`Out`・`Title`・`Home` が終わっている、Rejected 0。(b) Result の形: 木 `Root → In → Result`・`Root → Out → Title`。遷移でない `Add` で出した Result の `OnStabled` が、同期の印（`StopWorldOperations` の代わり）を立ててから手順で `Switch(In, Title)` を出す。結果 Completed、印は Switch の受理より前、Result は Ready に達してから終わる、`In`・`Result` が終わり `Title` が `IsAvailable`。(c) Home の Ready の後、外側の Hide を止めている間に Home だけを外す → Home の継続は遷移を出さず、`Out` は `IsAvailable` のまま | `TransitionChain_TitleHomeShape_BothComplete`、`TransitionChain_ResultShape_ExitsAfterReady`、`TransitionChain_IssuerRemovedWhileWaiting_DoesNotSwitch` |
| AC23 | I3・D-5 | 履歴の版: (a) GoBack の Show を止めている間に `ClearHistory` → GoBack は Discarded、`History` は空のまま（Pop を空の履歴に当てない、entry を戻さない）。(b) Switch の途中の `ClearHistory` → Discarded、`History` は空。(c) 新しい個体の Ready の通知（`Scenes.Events` の Ready）の中で Director を閉じる → 状態 Completed、`ClosedByDirector` が true、`History` は空。履歴の変化は、閉鎖が確定より前なら Discarded、後なら Pushed。どちらになるかは A が通知と継続を走らせる順で決まり、契約に無いので、test は「Pushed か Discarded のどちらか」と「どちらでも `History` が空」を言明する。(d) Hide を止めている間に Director を閉じ、Hide を進める → 状態 Completed、履歴の変化 Pushed、`ClosedByDirector` が true、`History` は空 | `History_ClearDuringGoBack_IsDiscarded`、`History_ClearDuringSwitch_IsDiscarded`、`History_CloseAfterReady_ResultTerminal_HistoryEmpty`、`History_CloseDuringHide_ResultTerminal_HistoryEmpty` |
| AC24 | D-4 の R-3・E2 | D の R-3: Switch の from が距離政策の候補、to が候補、GoBack の先頭の entry が候補で、どれも同期の `InvalidOperationException`、Show 0 回、履歴と進行の印が変わらない | `Switch_StreamByDistanceFrom_Throws`、`Switch_StreamByDistanceTo_Throws`、`GoBack_StreamByDistance_ThrowsBeforeAnyChange` |
| AC21 | E1・D-4 | 複合の失敗: (a) AddTo の失敗と Hide の失敗 → `FailedStage` AddTo、`DisplayFailure` あり。(b) Show の取消と Hide の失敗 → Canceled、`DisplayFailure` あり | `Result_CompoundFailures_KeepFirstStage` |
| AC25 | I4・D-10 | 比較。木は PR #309 の branch の `SceneNoReadyHoldTests.BuildHeldTree` と同じ形: Ready の `R` の下に `P`、`P` の `NecessaryAlways` の子 `N`・`M`（子が無いと base でも止まらないので、子なしの形は条件を満たさない）。`P` を `Add` で出し、`P` の `OnStabled` の中で遷移を出してから（hook は遷移を await しない）、ゲートで止める。表示は `None` でない fake で、Show は完了させる。(a) D の `Switch(P の個体, Y)`: `P.IsClosing` が true で、`Y` の Add が始まっていない（`Find("Y")` が null）事を観測してからゲートを開き、`P` の `OnStabled` が投げる。期待: `P`・`N`・`M` の `WhenEnded` が完了、`P` を出した元の `Add` の要求が決着、遷移の `Result` が終端、Hide が 1 回、`IsBusy` が false、次の `Switch` が受理される。(b) 同じ形の旧い `SwitchScene("P", "Y")`: 撤去の要求が先に出ている（`P.IsClosing`）事を観測してからゲートを開く。期待: 糖衣が戻り（正常か例外かは D-11 の表）、`P`・`N`・`M` が終わり、元の `Add` が決着し、Hide が 1 回、次の `SwitchScene` が受理される。どちらも test の待ちの上限（frame 数）の内に終わる。(b) は §4 の 1 のとおり、旧い Switch を D への転送に変える前の code でも流し、その結果を §6 に残す | `Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal`、`SceneDirectorTransitionTests.SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns` |
| AC26 | D-9・E1 | `Current` は進行の印が立っている間だけ非 null。同じ `SceneTransition.Result` を 2 人が await し、完了の後にもう 1 回 await しても、例外を投げず同じ値を返す。Failed の結果でも同じ | `Result_MultipleAwaiters_GetSameFixedValue` |
| AC27 | I3・E1・E2・D-4・D-11 | 祖先の Ready: 木 `P → N`（`N` は `P` の `NecessaryAlways` の子）と、Ready の `A`。`P` の `OnLoaded` をゲートで止め、`Switch(A, "N")` を出す。ゲートを開く前に `N.HasReachedReady` が true で `P.HasReachedReady` が false である事を観測する（観測できなければ test は失敗で、§4 の Phase A へ戻す条件に当たる）。その間、(a) D の遷移は終わっておらず（`Result` が未完了）、履歴が変わらない。ゲートを開いて `P` の `OnLoaded` が投げると、状態 Failed・段 AddTo、失敗の例外が `P` の元の例外、履歴が変わらない、Hide が 1 回。(b) 同じ形の旧い `SwitchScene("A", "N")` は `P` の元の例外を投げ、`SceneHistoryCount` が 0（既存の `SceneFailureReclaimTests.LegacyNecessaryChildAdd_ParentLoadedFault_ThrowsWithoutPostProcess` の形を Switch で通す） | `Switch_TargetAncestorFailsAfterTargetReady_FailsAtAddTo`、`SceneDirectorTransitionTests.SwitchScene_TargetAncestorFails_ThrowsAncestorFailure` |
| AC28 | E3・D-9 | Title の handler の受付: `SceneFlow.CanStartSwitch(ISceneInstance self, bool transitionBusy)` が、`self` が Ready の前・閉じ始めている・終わっている・`transitionBusy` が true のどれでも false で、Ready・`IsAvailable`・busy でない時だけ true。`TitleScene` の handler はこれが false なら遷移を出さない（M6）。通常の操作で 1 回出る事は AC15 の T3 が示す | `SampleGame.Tests.Scene.SceneFlowTests.CanStartSwitch_BeforeReady_IsFalse`、`SampleGame.Tests.Scene.SceneFlowTests.CanStartSwitch_WhileBusy_IsFalse`、`SampleGame.Tests.Scene.SceneFlowTests.CanStartSwitch_Leaving_IsFalse`、`SampleGame.Tests.Scene.SceneFlowTests.CanStartSwitch_ReadyAndIdle_IsTrue` |

時点の読み方: 「同期に拒否」は呼び出しが戻った時点で結果の状態が Rejected で、`Result` の await が同じ結果を返す事。AC8 の合格例: 1 回目の Show を止めたまま 2 回目を呼び、2 回目が Rejected、Show の回数が 1、止めを解くと 1 回目が Completed。不合格例: 2 回目が 1 回目の完了を待ってから走る（直列化）、2 回目が Show を呼ぶ。

### 2.4 SS-3 から移送した入力の扱い

| 入力 | 扱い |
|---|---|
| 旧い member の最後の扱い（program §10 の 4） | §2.5 の D-6 |
| 待たれない旧い `BeginAdd` の `Request` の失敗のログ | D-6 で `ISceneOperations` を廃止に決めるので、ログを足さない。削除は SS-5 の 5f（削除までの間、製品の呼び手は 0） |
| `ISceneStreamingBackend.RequestAdd` の doc comment | このスライスは backend を触らないので対象外（§1.4） |

### 2.5 設計の決定（A1）

- **D-1 遷移の層の型と置き場所。** `OneStarMaker.Runtime` の中に folder `SceneSystem/Transitions/` と名前空間 `OneStarMaker.Runtime.SceneSystem.Transitions` を作る。公開の `ISceneTransitions`（`Switch(ISceneInstance? from, string to, CancellationToken ct = default, SceneTransitionOptions? options = null)`・`GoBack(CancellationToken ct = default, SceneTransitionOptions? options = null)`・`ClearHistory()`・`CanGoBack`・`IsBusy`・`Current`・`History`）、要求の値 `SceneTransition`（同期に読める `Status` と `Result`）、結果 `SceneTransitionResult`（readonly struct）、`SceneTransitionOptions`（`Context`・`LoadingDisplay`（既定 `BlackScreen`）・`TelemetryTags`）、enum 3 つ（状態・拒否の理由・失敗した段）、履歴の entry の型を置く。実装 `SceneTransitions`（sealed、public）は `IScenes`・`ILoadingDisplay`・`SceneResourceMap` だけを constructor で受ける。
  - 理由: program §6 の D は「A の公開の契約だけ」に依存する。別 asmdef にすると、`SceneDirector` が旧い `ISceneController` の Switch を D へ転送する所と、`Bootstrap` が組み立てる所で `OneStarMaker.Runtime` → 新しい asmdef の参照が要り、循環になる。asmdef の参照を足すのも常時契約で設計判断なので、同じ assembly に置いて境界を IL の機械検査（I1・AC1）で守る。
- **D-2 D の組み立てと所有（閉鎖を含む）。** `SceneDirector` が constructor で `SceneTransitions(this, loadingDisplay, sceneResourceMap)` を作って持ち、public な `Transitions` property で公開する。`SceneBase` には `BindInstance` で `Transitions`（`ISceneTransitions`）を注入する（`protected ISceneTransitions Transitions`）。旧い `ISceneController.SwitchScene` / `GoBack` / `ClearHistory` と `SceneDirector.CanGoBack` は D への転送になる。`osm.scenes` の写しは `Transitions.History` と `CanGoBack`（public）を読む。Director の閉鎖（`Release`）は今の `_sceneHistory.Clear()`（`SceneDirector.cs:423`）の代わりに `Transitions.ClearHistory()` を呼ぶ。D は閉鎖を `IScenes.Closed` で知る: 閉鎖の後の新しい遷移は同期に Rejected(Closed)、進行中の遷移は Show に呼び手の `ct` と `Closed` を結んだ token を渡すので Show の途中なら取消で終わり（状態 Failed、`ClosedByDirector`）、PoNR の後は `IScenes` が拒否・失敗を返した段で失敗として終わる。どの経路でも finally で Hide と進行の印の解除を通る。
  - 理由: D の状態（履歴・表示中・進行の印）と手順は D の中に在り、A は D の public だけを呼ぶ。D の寿命は Director と同じ（Director の閉鎖の後は `IScenes` が拒否するので D の遷移も失敗で終わる）。組み立てを Director の外（`Bootstrap`）へ出すと、test の組み立て（`TestableSceneDirector`・SampleGame の test の `SceneDirector` の reflection の組み立て 3 か所）が全部変わるので、SS-5 の分割で A の境界を出す時に一緒に動かす。
- **D-3 `CreateTransitionPlan` と `SceneTransitionPlan` を消す。** 参照の全部（base の `git grep`）: `SceneBase.cs:287`、`SceneTransitionPlan.cs`、`SceneDirector.Loading.cs:394-410`（旧い Add の後処理の起動）、`SceneDirector.Transitions.cs:184-186`・`:247-278`（`ExecuteTransitionPlan`）、`SceneLifetime.cs:177-178`（`TransitionPlanned`）、`SceneDirector.cs:28`（file 割りの comment）、`ISceneQuery.cs:11`（doc）、test の `SceneDirectorTransitionTests.cs:247`・`:449`・`:479`、`SceneLegacyCompatTests.cs:88`・`:643`（override は 2 file 3 か所）、文書の `05-scene.md:19`・`:174-184`・`:258-266`・`:292`・`:361`。`21-scene-streaming.md:386` は経緯の記録なので変えない。code と test の物は全部消すか書き直し（§5.3）、文書は D の記述へ直す。
  - 理由: override は製品に 0 件（§1.2）。D の Switch は新しい入口の Add を使うので、遷移先の計画を起動する経路を残すなら D が `SceneBase` を知る必要があり I1 に反する。hook から遷移を要求する手段は `Transitions` の注入（D-2）で足りる。SS-5 の事前調査（§6.4）の `TransitionPlanned`・遷移の担い手の重さもここで減る。
- **D-4 Switch の手順（製品は 1 つ）。** 同期の部分: 閉鎖・R-3・重なり・外す個体の検査 → 進行の印を立てる → `SceneTransition` を返す。拒否はこの同期の区間で結果を確定してから返す（`Status` が Rejected、`Result` は完了済み）。外す個体は呼び出しの時に受けた参照を最後まで使い、名前で引き直さない。非同期の部分: Show（`ct` が効く）→ PoNR → `IScenes.Remove(from)` を await（解放の失敗なら段 RemoveFrom で失敗。Add しない）→ `IScenes.Add(to, ct: None, context)` の Outcome を await（Ready でなければ段 AddTo で失敗）→ 新しい個体の祖先（`Parent` を辿る）のうち、その時点で `HasReachedReady` が false の物の `WhenReady` を根に近い方から順に await し、どれかが false なら段 AddTo で失敗（失敗の例外はその祖先の `WhenEnded` の `SceneEnd.Failure`。null なら例外なしの失敗）→ 履歴を積む → finally で、Show を呼んだなら Hide を 1 回（Hide の失敗は段 Hide。それまでの段の結果は保つ）→ span を閉じる → 進行の印を下ろす → 結果を確定する。順序は今の「旧い Scene を先に外す」（メモリの山を避ける）を保つ。
  - **到着は祖先の Ready を含む（外部計画レビュー 3 巡目 P1-2）。** `NecessaryAlways` の子を名前で出すと、子が親より先に Ready に達しうる（旧い Add の後処理が祖先の Ready を待つのはこのため。`Loading.cs:332-355`）。親がその後で失敗すると子も閉じるので、子の Ready だけで Completed にして履歴を積むと、着いていない画面を履歴に載せる。旧い Switch の戻り方（祖先の元の例外）もこの待ちで保つ。祖先の `WhenReady`・`WhenEnded` は `ISceneInstance` の public で、I1 に触れない。
  - Show が投げた時も Hide を呼ぶ（I2。`ILoadingDisplay.Hide` は Show が呼ばれていない時に何もしない契約なので安全）。
  - PoNR の後の `ct` は今と同じく見ない。Director の閉鎖で `IScenes` が拒否・失敗を返したら、その段の失敗として終える（`ClosedByDirector` を立てる）。撤去の await が閉鎖で投げた `ObjectDisposedException`（`SceneRequest.cs:247-270`。閉鎖が解放の失敗より優先）は段 RemoveFrom の失敗で、例外はそのまま持つ（`SceneReleaseFailedException` の展開は、その型の時だけ）。`ClosedByDirector` は結果を確定する時の値で、それだけで先に決まった段の失敗を書き換えない（凍結の前の外部計画レビュー 18:29 の P2）。
  - Show の間に外部の code が外す個体を外し始めていた時も、受けた参照に `Remove` を呼んで、その撤去の終わりを待つ（同じ世代への 2 回目の `Remove` は最初の撤去に合流する）。同じ名前の次の世代には触れない。
  - **結果の決め方。** `Status` は、拒否なら Rejected、Show の取消（呼び手の `ct`）なら Canceled、どれかの段が失敗したら Failed、全部の段が成功したら Completed。`FailedStage` は手順の順（Show → RemoveFrom → AddTo）で最初に失敗した段。Hide の失敗は `DisplayFailure` に別に持ち、他に失敗した段が無い時だけ `FailedStage` を Hide にする（Canceled・他の段の失敗は Hide の失敗で上書きしない）。Director の閉鎖は `ClosedByDirector` で別に読む。`ClosedByDirector` は、結果を確定する時点で `IScenes.Closed` が要求済みなら true で、状態と履歴の変化を変えない。
  - **進行の印を下ろす時点。** Hide の後、進行の印を下ろしてから結果を確定する（`Result` の継続が走る時には次の遷移を受理できる）。D-9 の連鎖はこの順に頼る。
  - **R-3。** 定義の誤りなので今と同じく同期の `InvalidOperationException` で、拒否の理由にはしない。Switch は `from.Identity` と `to`、GoBack は履歴の先頭の 2 つの名前を、進行の印を立てる前・Show の前・履歴に触る前に検査する。名前が登録されていない・定義が破棄されている時は今と同じく拒否しない（`Transitions.cs:223-245`）。from が null の時は to だけを検査する。旧い `SwitchScene` / `GoBack` の糖衣は同じ例外をそのまま返す。
  - **GoBack。** 履歴の先頭 `(from, to)` の `to` の今の個体（`Find(to)`）を外し、`from` の名前を出す。`Find(to)` が null なら外さずに出す（今の旧い GoBack の名前の Unload が何もしない場合と同じ）。閉じ始めていれば Rejected(FromLeaving)。GoBack は名前への復帰で、外した個体の復元ではない（同じ名前の個体が既に生きていれば合流する）。
  - 外す個体の検査は `IsClosing` か終わっている（`WhenEnded` が完了している）時に拒否 FromLeaving。Ready の前（`OnStabled` の中）の個体は外せる（D-9 の後の SampleGame にこの形の発行元は無い。I4 の既知の停止に当たりうるのはこの形）。hook の中で自分か祖先を外す遷移の完了を await してよい場合は `05-scene.md` §5.14 の hook の規則のとおりで、遷移はそれを変えない。`Result` は `to` と、`to` の Ready の前の祖先の全部の Ready に依る（上の「到着は祖先の Ready を含む」）。その祖先の hook（`OnLoaded`・`OnStabled`）の中で `Result` を await すると止まる（遷移は祖先の Ready を待ち、祖先の Ready は hook の戻りを待つ）。§5.14 の「自分の個体の Ready に依存する完了は await しない」の 1 例で、旧い `SwitchScene` も同じ形で止まる（`Transitions.cs:182` の `AddScene` の await と `Loading.cs:324-340` の後処理）。遷移の層の doc と `05-scene.md` にこの例を書く。test は足さない（AC27 の (a) が「祖先の Ready の前は `Result` が未完了」を言明する）（凍結の前の外部計画レビュー 15:03）。
- **D-5 履歴は完了で確定し、途中の消去と閉鎖に勝たせない。** 履歴は版（`ClearHistory` と Director の閉鎖のたびに進む数）を持つ。遷移は受理の時に版を捕まえ（GoBack は先頭の entry も捕まえる）、寿命の段の後に版が変わっていなければ確定し（Pushed / Popped）、変わっていれば履歴に触らない（Discarded）。`ClearHistory` は遷移の間でも即座に消す。閉鎖は版を進めてから消すので、閉鎖の後の `History` は空で、閉鎖の前に確定した entry も残らない。遷移の `Result` はどの順でも終わる（閉鎖が確定の前なら Discarded・`ClosedByDirector`、後なら Pushed / Popped のまま。どちらも状態は寿命の段と Hide の結果で決まる）。 Switch は旧い個体の終わりと新しい個体の Ready の後に `(from.Identity, to)` を積み（from が null なら積まない。最大 8 と最古を捨てる規則は今のまま）、GoBack は同じ条件で Pop する。`osm.scenes` の履歴の項目と形は変えず、entry が載る時点だけが変わる（`05-scene.md` の説明を直す）。履歴の entry は名前の組のまま（GoBack は名前で戻り先を出し、外す個体は `Find(to)` の今の個体）。
- **D-6 旧い member の最後の扱い（program §10 の 4）。** `ISceneController.AddScene` / `UnloadScene` は残す。「糖衣であり、保証は新しい入口を読め」を doc comment と `05-scene.md` に書く。`ISceneController` の Switch・GoBack・`ClearHistory` は D の糖衣として残す（D-2）。`ISceneOperations`（`BeginAdd` / `BeginUnload`）と `SceneBase.SceneOperations` は廃止に決め、削除は SS-5 の 5f で行う（5c の前。SS-5 の事前調査 §7 の順）。
  - 理由: `AddScene` / `UnloadScene` は `Bootstrap` と test 31 file が使い、消すと test の書き直しがこのスライスの問いと無関係に広がる。`ISceneOperations` は「SS-3 まで」の移行期の口で（`SceneBase.cs:166`）、製品の呼び手は 0。
- **D-7 旧い Add / Unload の表示の引数。** 表示の手順は今も旧い入口の包み（`AddSceneRequest`・`UnloadSceneCore`）の中に在り、個体の手順（B）は表示を知らない（受理の後に生成を待たせる汎用の `BeforeBody` だけ）。この形を「旧い入口の糖衣」として doc に書く。直すのは Hide の経路だけで、受理・`BeforeBody`・合流の契約は変えない: 旧い Add は Show が投げた catch で Hide を 1 回試み、旧い Unload は Show の失敗と撤去の失敗の両方で Hide を 1 回試む（finally へ移す）。旧い Add の「表示中」の印は、Hide を呼ぶ前に下ろす（今は Hide が成功してから下ろすので、Hide が投げると finally でもう 1 回呼ぶ。`Loading.cs:184-210`）。これで Hide はどの経路でも 1 回だけ試みる。本体（Show・撤去・生成）が失敗し Hide も投げた時は、本体の元の例外を投げ、Hide の例外は Director が 1 回ログする（元の例外を隠さない。D の結果の決め方（最初に失敗した段を保つ）と同じ規則）。本体が成功し Hide だけが投げた時は、今と同じく Hide の例外を投げる。D の helper へは寄せない。
  - 旧い Add の本体と Hide が両方投げた時の戻り方は、今（Hide の例外を投げる。`SceneDirectorTelemetryTests.HideInFinallyFailure_StopsBeforeLinkedTokenDisposal`）から変わる。意図した変更で、§5 の「戻り方の言明は変えない」の例外として §5.3 に挙げる。製品の code で旧い Add に表示を渡す呼び手は 0（§1.2）。
  - 理由: 旧い Add は「表示の間に来た合流者を同じ世代へ合流させるため、受理を先に行い生成を表示の後まで待たせる」（`Loading.cs:146-157`）。これを公開の契約の上で書くには `IScenes` に「生成の開始を待つ」口が要り、公開面を増やす。製品の呼び手は 0 なので、増やす理由が無い。
- **D-8 test はどれも実の Scene System を通す。** D の test と「先に Ready、後で Remove」の test は `SceneDirectorTestBase` の実の Director で組む。`IScenes` の fake は作らない。
  - 理由: `SceneRequest`・`SceneRemoval` の constructor は internal で、fake が返す値を作るには A の internal（`SceneInstance`）が要る。A の契約を fake で写すと、fake の振る舞いが A と食い違った時に D の test が誤りを隠す。R2-7 が求める「実の木を少なくとも 1 つ」は全部で満たす。
- **D-9 遷移の連鎖は Game が持つ（外部計画レビュー 1 巡目 P1-1、2 巡目 P1-1）。** base の発行元は 3 つで、形が違う。(a) Title: start-button の操作の handler（購読は `OnLoaded` で、押下は Ready の前にも届きうる）から `SwitchScene(Title → Home)` を `.Forget()`。(b) Home: `OnStabled` で `SceneFlow.EnterInGame`（`OutGameScene → InGameSession`）を await する。Home を出しているのは (a) の Switch で、その Add が Home の Ready を待つ間に (b) が出る。Home の祖先の撤去が始まるので、外側の Switch の Add は Ready に達しない（`05-scene.md:789` の「Home の形」）。(c) Result: `OnStabled` で `StopWorldOperations()` の後に `SceneFlow.EnterOutGame`（`InGame → Title`）を await する。自分の祖先を外す、hook の中の要求である。D-4 の重なりの拒否の下で (b) をそのまま写すと Rejected(Busy) になる。
  - 決定: hook から遷移を出す Scene（Home・Result）は、`OnStabled` の中で遷移も前の遷移の結果も await しない。`OnStabled` は同期の仕事（Result の `StopWorldOperations()`）だけをして、`SceneFlow.SwitchAfterArrival(...)` を `.Forget()` で始めて戻る。この関数は順に、(1) 始めた時の `Transitions.Current` を捕まえる（null でもよい）、(2) `Self.WhenReady` を待ち、false なら出さずに終わる、(3) 捕まえた遷移があればその `Result` を待つ（状態は問わない。前の遷移が Hide の失敗や Failed で終わっても、(4) が成り立てば進む）、(4) `Self.IsAvailable` が false なら出さずに終わる（Ready は到達の事実で、今生きている事ではない。Home だけが外された後に、生きている `OutGameScene` を外さない）、(5) `FindAncestor(Self, 名前)` の個体を from にして `Switch` を出す、(6) 結果が Completed でなければ Error を 1 回ログする（今の Title の catch と同じ扱い。Rejected(Busy) もここに入る）。Title は handler から `Switch(Self, Home)` を出し、(6) だけを行う。Title の handler は、出す前に `SceneFlow.CanStartSwitch(Self, Transitions.IsBusy)` を見て、false なら何もしない（log は Information まで。Error にしない）。`CanStartSwitch` は `self.IsAvailable && !transitionBusy`（`IsAvailable` は Ready に達していて閉じ始めていない事で、Ready を含む。`ISceneInstance.cs:39`）。Ready の前の押下（購読は `OnLoaded` で、Ready の前に届きうる。§1.2）と、遷移の間の連打を Game の側で落とす（外部計画レビュー 3 巡目 P2 と、revision 4 への追加の指摘 2）。D に Ready の前の from を拒む規則は足さない（D-4 は Ready の前の個体を外せる）。D は進行中の遷移を `ISceneTransitions.Current`（`SceneTransition?`。進行の印が立っている間だけ非 null）で読ませるだけで、待ち行列を持たない。`SceneTransition.Result` は例外を投げない固定の値で、何人が何回 await しても同じ値を返す（AC26。`SceneRequest.Outcome` と同じ）。外す個体は `Self` と `Parent` を辿って得る（`SceneFlow.FindAncestor(ISceneInstance, string)`。名前の `Find` を使わない）。Result が `OnStabled` で await しなくなって変わるのは、Result が Ready に達してから `InGame` が外れる事だけで、`StopWorldOperations()` が先に走る順は変わらない。SampleGame の Result の経路は EditMode の test にも T3 にも載らないので、形は AC22 の (b) で示す。
  - 守らない物: 連鎖の途中で別の遷移が割り込めば、後の Switch は Rejected(Busy) で終わり、Game はそれを結果で読める。D はそれを成功にも再試行にもしない。
  - 寿命の契約は変えない（hook の中の要求の規則は `05-scene.md` §5.14 のまま。`OnStabled` から「自分を出している遷移の完了」を await しない事を、遷移の層の doc と `05-scene.md` に例として書く）。
- **D-10 base の既知の停止と SS-4 の関係（2 巡目 P1-2、追補）。** I4 に書いた順が、旧い Switch を D へ移す事で新しい停止と進行の印の固着になるかを、D を通した比較の test（AC25）で判定する。B は §4 の 1 のとおり、旧い側を転送の前の code で先に流し、D の型を書いた直後、他の移行の前に D の側を流し、結果を §6 に書く。通れば記録して進む。落ちれば（再現）、B は A を直さず（I6）、D に timeout・成功の偽装・A の内部への接触を入れず、他の実装を続ける。直すのは別の slice（寿命の契約は今のまま。入力は PR #309 の branch の `Remove/*/PStabled` の反例の test だけ。保留をやめる試作の code、Update の活性化の不具合、PR #310 の設計は入力にしない）で、`develop` に入った後にこの branch へ取り込み、base の更新と照合を §0 に記録する。AC25 はどちらの場合も GO の条件である。別の slice が大きな作り直しでしか直せないと分かった時は、既知の回帰を受け入れて入れるかを owner に返す（Phase A の新しい revision）。
- **D-11 旧い `SwitchScene` / `GoBack` の糖衣の戻り方（2 巡目 P1-3、追補 2）。** 糖衣は `SceneDirector.Transitions.cs`（A の側）の async の method のままで、D の結果を今の戻り方へ写す。新しい互換の機構は作らない。Add の段は、旧い `AddScene` が使う既存の写し（`SceneDirector.Loading.cs` の `ThrowLegacyNotReady` と、`CompleteLegacyAdd` の Rejected の枝）を、D の結果が持つ `SceneAddOutcome` に当てる。戻る時点は D の結果の後（Hide の後）で、今と同じ。

  | D の結果 | 糖衣の戻り |
  |---|---|
  | R-3（D の同期の例外） | 失敗したタスクの `InvalidOperationException`（今と同じ。同期には投げない） |
  | Rejected(Closed) | `ObjectDisposedException`（今の `ThrowIfClosed` と同じ） |
  | Rejected(HistoryEmpty) | `InvalidOperationException`（今と同じ） |
  | Rejected(Busy)・Rejected(FromLeaving) | `InvalidOperationException`（新しい規則。今は並行に進む・進行中の撤去に合流する） |
  | Canceled | `OperationCanceledException` |
  | Failed・段 Show | Show の元の例外 |
  | Failed・段 RemoveFrom | `SceneReleaseFailedException` の `InnerException`（最初の解放の元の例外。今の旧い Unload が投げる物）。無ければ `SceneReleaseFailedException`。撤去の await が閉鎖で投げた `ObjectDisposedException` はそのまま返す（展開は `SceneReleaseFailedException` の時だけ） |
  | Failed・段 AddTo | 既存の写しのとおり。生成の失敗は元の例外。hook が投げた取消の例外と、親の撤去で Ready に達しなかった場合は正常に戻る。閉鎖は `ObjectDisposedException`。閉じ始めた親は `InvalidOperationException`。祖先が Ready に達しなかった時（D-4）は、今の旧い Add の後処理と同じく、祖先の `SceneEnd.Failure` が取消の例外なら正常に戻り、他の例外ならその例外を投げ、null なら正常に戻る |
  | Failed・段 Hide だけ | Hide の例外（今と同じ） |
  | Completed | 正常 |

  - 名前の R-3 は、名前を個体に変える前に、今の `ThrowIfStreamByDistanceCandidate` を from と to の名前で呼んで行う（失敗したタスク、Show 0 回。今と同じ）。from の名前がロードされていなくても検査する（D の R-3 は from の個体が無いと to しか見ないので、糖衣の側で保つ。外部計画レビュー 3 巡目 P1-3）。GoBack の糖衣は D の GoBack の R-3（履歴の先頭の 2 つの名前）に任せる。
  - from の名前は `Find` で個体にし、無ければ from なしの遷移にする。この時は履歴を積まない（今は名前だけで積む）。意図した変更で、存在しない from の履歴は作らない。旧い名前のための内部の API や履歴の偽装は作らない。
  - 正常に戻るが Ready に達しなかった場合に履歴を積まないのも、I3 による意図した変更である。

### 2.6 ここでは答えない問いと所有する後続

| 問い | 所有 |
|---|---|
| D の組み立てを Director の外へ出す、A の境界の切り出し | SS-5（§6 の A） |
| `ISceneOperations` の削除の実行 | SS-5 の 5f |
| 共存する遷移・写しの遷移の製品の手順、手順の選択 | program §7（今回は作らない） |
| 遷移の重なりを拒否でなく待ち合わせにする需要 | 利用者が現れた時の後続（program §9 の入力にする） |
| base の寿命の調停の停止（I4 の 11 組）のうち、AC25 が再現しなかった順。解放の失敗が Update の活性化を止める不具合 | SS-4 の後の、寿命の調停を今の契約のまま直す slice（反例の test は PR #309 の branch）。AC25 が再現した順の修正だけは、D-10 のとおり SS-4 の GO の前提 |
| 遷移の span・memory の bottleneck の発行を観測（E）へ寄せる | SS-5（program §6 の「テレメトリの包みは E へ寄せる」。このスライスは今の発行を D へ移すだけで形を変えない） |

### 2.7 スライス分割の判断

契機: 独立した変更理由の混在（D の移設と、旧い member の決定と `CreateTransitionPlan` の削除）。分割しない。`CreateTransitionPlan` を残すと D が `SceneBase` を知る必要があり D の境界（I1）が成り立たないので、削除は移設と同じ問いに属する。旧い member の決定は決定と doc だけで code の変更が無い。

### 2.8 判定定義

- **GO:** AC1〜AC28 の名指しの test が限定 run の XML に在って `Passed`、§5.2 の機械検査が全部通る、§5.4 の patch ごとに名指しの test が赤、I6 の diff の点検（A・B の file の hunk が §3 の行に対応する）が通る、AC15 の T3 の観測が §5 の検証経路の期待どおり。
- **NO-GO:** どれかが満たない。証拠が欠ける（XML に無い・patch の run が無い）時も NO-GO で、判定不能を GO にしない。

### 2.9 その他

- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 未決事項: なし

## 3. 責務マップ

| file | 責務 | 変更 | 現在行数 → 予想 |
|---|---|---|---|
| `SceneSystem/Transitions/ISceneTransitions.cs`（新） | 遷移の公開の入口 | 新規 | 0 → 70 |
| `SceneSystem/Transitions/SceneTransition.cs`（新） | 要求の値・結果・options・enum・履歴の entry | 新規 | 0 → 220 |
| `SceneSystem/Transitions/SceneTransitions.cs`（新） | D の実装（手順・履歴・表示・進行の印・R-3・span） | 新規。`Transitions.cs` の手順と telemetry を移す | 0 → 320 |
| `SceneDirector.Transitions.cs` | 旧い Switch・GoBack・`ClearHistory` の D への転送と戻り方の写し | 手順・履歴・計画を消して転送だけにする。名前の R-3 の検査（`ThrowIfStreamByDistanceCandidate`）は糖衣の先頭に残す（D-11） | 280 → 90 |
| `SceneDirector.cs` | A | 履歴の field と entry の型を消し、D を作って持つ。`CanGoBack` を転送に | 523 → 515 |
| `SceneDirector.Loading.cs` | A・B | 遷移計画の起動（`:394-410`）を消す。旧い Add の表示の Hide の経路（D-7: Show の catch で Hide、印を Hide の前に下ろす、本体と Hide の複合の失敗で元の例外と Hide の log） | 1737 → 1730 |
| `SceneDirector.Unloading.cs` | 旧い Unload の包み | Hide を finally へ（I2）。本体と Hide の複合の失敗で元の例外と Hide の log（D-7） | 765 → 775 |
| `SceneDirector.Instances.cs` | A | `BindInstance` に `Transitions` を渡す | ±2 |
| `SceneDirector.DebugSnapshot.cs` | E | 履歴を `Transitions.History` から読む | 86 → 86 |
| `SceneLifetime.cs` | A | `TransitionPlanned` を消す | −1 |
| `SceneBase.cs` | Scene の基底 | `CreateTransitionPlan` を消し、`Transitions` を注入する | 448 → 450 |
| `ISceneQuery.cs` | 名前の query | doc の遷移計画の案内を `Transitions` へ直す | ±1 |
| `SceneTransitionPlan.cs` | — | 削除 | 22 → 0 |
| `ISceneController.cs` | 旧い入口 | doc（糖衣、重なりの拒否） | 115 → 120 |
| SampleGame `SceneFlow.cs`・`TitleScene.cs`・`HomeScene.cs`・`ResultScene.cs` | 画面の流れ（連鎖の所有者） | `ISceneTransitions` と外す個体で切り替える（`FindAncestor`・`SwitchAfterArrival`・`CanStartSwitch`。D-9） | 49 → 90、他は小 |
| SampleGame `Tests/Scene/SceneFlowTests.cs`（新） | `FindAncestor`・`CanStartSwitch` の test（`ISceneInstance` の小さな fake） | 新規 | 0 → 100 |
| `05-scene.md` | 契約の文書 | §5.3・§5.4・§5.5・`:318`・`:361`・履歴の説明・§5.14 の注入の行 | — |

行数の警報: `SceneDirector.Loading.cs`（1737）と `SceneDirector.Instances.cs` は既に 500 行を超えるが、このスライスは減らすか 2 行だけ触る。分割は SS-5。新しい 3 file は 500 行の内。D の責務は 1 つ（遷移の手順と状態）。

I6 の点検の対象: A・B の file（`SceneDirector*.cs`・`SceneLifetime.cs`・`SceneBase.cs`・`SceneLifecycleManager.cs`・`SceneRequest.cs`）の hunk が全部、上の表の「変更」の行に当たる事。

## 4. 実装計画

**GO までの道（凍結の時に足した）。** §4 の 1 の AC25 の実測で道が分かれる。通れば §6 に記録して進む。再現したら（I4 は再現を予想する）、その実測の直後に、D-10 の修正の slice の Phase A を切る（寿命の契約は今のまま。入力は PR #309 の branch の `Remove/*/PStabled` の反例の test だけ）。その slice の大きさはそこで初めて分かり、大きな作り直しでしか直せないと分かったら owner に返す（D-10 の末尾）。B は他の実装を続け、その slice が `develop` に入ってこの branch へ取り込むまで判定 C へ進まない。

**最初の実測は revision 5 で足した設計の検査を兼ねる。** 祖先の Ready の待ち（D-4）、`CanStartSwitch`（D-9）、旧い Add の Hide の順（D-7）は、読むレビューを 1 巡しか受けていない。残る未知は読んでも分からないので、AC25・AC27・AC28 を早く流して測る。食い違いが出たら §4 の「Phase A へ戻す条件」で判断する。

1. 最初に、AC25 の (b)（旧い `SwitchScene`）の test を書き、旧い Switch を D への転送に変える前の code で流し、結果（終わったか、戻り方、`P`・`N`・`M` の終わり方）を §6 に書く。次に D の型（`Transitions/` の 3 file）を書き、AC25 の (a) を流して結果を §6 に書く（D-10）。続けて D の test（AC2〜AC11・AC16・AC26・AC27 の (a)）。
2. `SceneDirector` の配線（D-2）、旧い Switch の転送（AC12・AC27 の (b)）と、転送の後の AC25 の (b)、`CreateTransitionPlan` の削除（D-3）、Unload の Hide（AC13）。
3. IL の境界検査（AC1）と「先に Ready、後で Remove」の test（AC14）。
4. SampleGame の移行（AC15・AC28）。
5. `05-scene.md`、`ISceneController` の doc。

Phase A へ戻す条件: D の手順が `IScenes`・`ISceneInstance`・`SceneRequest`・`SceneRemoval` の public で書けない（public を足す必要が出た）時。`SceneState` か寿命の契約を変える必要が出た時。D-11 の表と食い違う戻り方を言明する既存の guard が、§5.3 の表に無いのに見つかった時。

## 5. テストとレビュー計画

- **既存の test の書き直し（D-7）:** 旧い Add / Unload の Show の失敗の後に Hide が呼ばれない事を言明する既存の test（`SceneDirectorTelemetryTests` の `ThrowingDisplay`・`GatedFailingDisplay` を使う物、`SceneLegacyCompatTests` の表示の物）は、B が言明を読んで、Hide の回数の言明を I2 に合わせて書き直し、§5.3 の表に足す。戻り方（例外の型・span）の言明は変えない。例外は 1 つで、本体と Hide が両方投げた時の旧い Add の例外（D-7。§5.3 に挙げた test）だけを変える。
- **起点 filter（T1）:** `OneStarMaker.Tests.SceneSystem.SceneTransitions|OneStarMaker.Tests.SceneSystem.ReadyFirstTransitionTests|OneStarMaker.Tests.SceneSystem.SceneDirectorTransitionTests|OneStarMaker.Tests.SceneSystem.SceneLegacyCompatTests|OneStarMaker.Tests.SceneSystem.SceneDirectorDebugSnapshotTests|OneStarMaker.Tests.SceneSystem.SceneDirectorTelemetryTests|OneStarMaker.Tests.SceneSystem.ScenesDebugCommandTests|OneStarMaker.Tests.SceneSystem.SceneFailureReclaimTests|SampleGame\.Tests|OneStarMaker\.Tests\.(SampleGame|Streaming|Bootstrap)`（SampleGame の test は namespace が 2 系統ある。画面の流れと test の fake の `ISceneController` 実装があるので全体）。B は変えた型・member を参照する test を検索で足す。
- **判定必須テスト:** §2.3 の表の test の限定 run（patch なし）1 回と、§5.4 の patch の run。全 EditMode 回帰は含めない。
- **全回帰ゲート:** 最終の head で空 filter・`-WithGraphics` を 1 回（`flow.md`）。適用除外なし。
- **実機の証拠（T3）:** AC15 の Editor の Play を判定 C で 1 回。SampleGame に画面の流れの EditMode の test は無い〔確認。`SampleGame/Tests` に `TitleScene`・`HomeScene`・`SceneFlow` を使う test は Build の end-to-end の 3 file と背景の controller の 1 file だけ〕。`ILoadingDisplay` の実装は Null のままで、見た目の条件は無い。
- **検証経路（AC15）:** 誰が: 動作確認の実行担当（B の後）と判定 C。環境: 判定の head の clean な checkout、`osm-unity-editor` の手順の Editor。操作: 既定の起動の Scene で Play に入り、`SampleGameUnitPlayProbe.ReadTitleStart` が「送れる」を返すまで待ち、`SendTitleStart` を 1 回送り、`osm.scenes` の写しで `InGameSession` が `Stable` になるまで待つ（各待ちの上限 120 秒。超えたら不成立）。観測: その時点の `osm.scenes` の写し（`InGameSession` が `Stable`、`OutGameScene`・`Title`・`HomeScene` が無い）と、Play の開始からの Console の Error の件数（0）。保存: 写しの JSON と Console の log を evidence bundle に入れる。状態: Start の操作の口は base に在る（`SampleGameUnitPlayProbe.cs:216-229`）。`osm.scenes` の全管理集合の写し（JSON か、それと同じ全部の id と状態）を Play の中で読む口の初回確認は動作確認（B の後）。取れなければ AC15 は判定不能で、判定不能は NO-GO にする（`Stable` の log の行だけでは旧い Scene が無い事を示せないので代えない）。

### 5.1 A2 の独立レビューと A3 の採否

**A2 の入力版。** 固定 base `0bca1e21` の clean な detached checkout と、HANDOFF の A1 初稿の固定 copy（sha256 `05ec372ee79d98e0c37f37ba9ce3517cc2959f3d3660acedc8c54277d8875d67`）。R-X は A1 の §1 だけを切り出した A0 の copy（sha256 `ed281fed02d0e96269ddb018f243ea9b2df68a761b16fa8ed578c91a80ec2763`）。R-P は §1.1 の目的・利用者の原文だけ（sha256 `e431ae31a3f6cf9967f7c8b2e0679d62c0ec3e272056d8bc26400483ce7ae897`）。4 件とも開始時に HEAD・clean・hash を照合した（R-P は原文だけ）。互いの所見は渡していない。担当はどれも OpenAI の Codex（同じ model の別の 4 session。起草は Anthropic の model なので系列は違う。4 件は互いに同じ系列で、共通の盲点がありうる）。

| A2 | 観点 | 入力 |
|---|---|---|
| R-A | アーキテクチャゲート（`architecture-gates.md` の項目と、計画が依拠する code の事実） | 上の base と copy |
| R-F | 不変条件の反証と、誤った実装が GO になる反例（計画の変更は実装済みと仮定） | 上の base と copy |
| R-X | A0 だけから代替の構成（risk: high） | base と A0 の copy |
| R-P | 目的レビュー（問いは固定の 2 つ） | 目的・利用者の原文だけ |

**A3 の採否**（統合担当: 起草と同じ session）。

| # | 指摘（要点） | 出所 | 採否 | 反映 |
|---|---|---|---|---|
| 1 | §1.2 の行番号が base と違う（`Transitions.cs` は 231 行） | R-A（阻害） | 不採用 | base の file は CRLF の 280 行で、`:139` Show・`:158` 履歴・`:176` Unload・`:184` NOTE・`:193` Hide は A1 の範囲どおり（`wc -l` と `grep -n` で確かめた）。担当の読み方（`cmd /c type`）の数え違い |
| 2 | Director の閉鎖の時の D の終端・進行の印・Hide・履歴が決まっていない | R-A（阻害）、R-F（I2 の阻害: Show が戻らない間の閉鎖） | 採用 | D-2 に閉鎖の規則（Show に `Closed` を結ぶ、`ClosedByDirector`、閉鎖で履歴を消す）。I2 に有限性の前提を明記。AC18・AC19、P15 |
| 3 | D の test が全部実の Director で、中核の判定を単体で試せない | R-A（阻害） | 不採用 | `TestableSceneDirector` は Unity の I/O（Addressables・`SceneManager`）を除いた test 用の Director で（`TestableSceneDirector.cs:15`・`:83`・`:113`）、D の test は Unity の I/O 無しで決定的に走る。D の判定（重なり・履歴・段）は `IScenes` の結果の読み方なので、`IScenes` の fake を作ると A の契約の写しを test に持つ事になる。`SceneRequest` の constructor を public にする理由も無い（D-8） |
| 4 | D に telemetry（E）が混ざる | R-A（要修正） | 不採用（後続へ） | program §6 は「テレメトリの包みは E へ寄せるが独立の層にはしない」で、寄せるのは SS-5。このスライスは今の span と bottleneck の発行を形を変えずに D へ移すだけ（§2.6 に SS-5 の行を足した） |
| 5 | D-3 の削除の参照の一覧が足りない（override は 2 file 3 か所） | R-A（要修正） | 採用 | D-3 に base の `git grep` の全参照と扱いを書いた。§3 に `ISceneQuery.cs` を足した |
| 6 | reflection・文字列で A の型を引く迂回を IL の走査が拾わない | R-F（要修正） | 採用 | I1 に reflection と `dynamic` の禁止を足した。AC1 に `Scanner_FlagsReflection`、P13 |
| 7 | I5 は外部の `Remove` を止められないので、旧い個体の状態を言う文言は成り立たない | R-F（阻害） | 採用 | I5 を「遷移は `Remove`・`Add`・履歴を変えない」に改めた |
| 8 | PoNR の後に外す個体を名前で引き直す誤った実装を殺す AC が無い | R-F（要修正） | 採用 | D-4 に「受けた参照を最後まで使う」。AC20、P14 |
| 9 | GoBack が名前への復帰か個体の復元かが曖昧 | R-F（要修正） | 採用 | D-4 に GoBack の定義（`Find(to)` を外し、`from` の名前を出す。名前への復帰）を書いた |
| 10 | 同期の拒否の時点、Hide の回数の基準、複合の失敗の優先が曖昧 | R-F（要修正） | 採用 | D-4 に同期の区間での確定と結果の決め方、I2 に「Show の呼び出しを始めた遷移」を書いた。AC21、P16 |
| 11 | 重なりは拒否でなく FIFO の直列化がよい | R-X | 不採用 | 待たせた遷移が持つ外す個体は、前の遷移の後には外れているか別の画面になっている事が多く、実行の時に評価し直すと呼び手の意図と違う結果になる。拒否は同期に分かり、ボタンの二重押しを落とす用途にも合う。待ち合わせの需要は §2.6 の後続 |
| 12 | 製品の Switch を「先に Add、後で Remove」にする | R-X | 不採用 | program §7 が「共存する遷移の製品の手順は今回作らない」と決めている。今の「先に外す」はメモリの山を避ける理由で選ばれている（`Transitions.cs:30-33`）。手順は test の中で示す（AC14） |
| 13 | `CreateTransitionPlan` は残し、呼ばずに `Obsolete` にする | R-X | 不採用 | 呼ばれない virtual を残すと override した利用者の計画が黙って無視される。製品の override は 0 件なので消す（D-3） |
| 14 | `ISceneOperations` は残す | R-X | 不採用 | D-6 のとおり（移行期の口と明記され、製品の呼び手は 0） |
| 15 | 先に捕捉した個体を使い、名前で引き直さない事が最も危ない所 | R-X | 採用（8 と同じ） | 8 の反映 |
| 16 | 目的レビュー: 寿命を遷移の層が所有しない、内部状態を推測させない、重なりの規則、失敗で暗黙に変えない、演出・ゲームの規則を基盤に入れない、全手順を先に作らない | R-P | 採用（初稿と一致） | 初稿に無い保証・初稿が作る要らない物は無かった（D-1・D-4・§1.4・§2.6 と突き合わせた）。目的・利用者の欄は変えていない |

**外部計画レビュー 1 巡目**（PR #308 のコメント、対象 `1cba9645`、2026-12-17）。NO-GO、阻害 3・要修正 3。

| # | 指摘（要点） | 採否 | 反映 |
|---|---|---|---|
| P1-1 | Busy の拒否と、Home の `OnStabled` からの自動の連鎖（AC15）が両立しない | 採用 | D-9（連鎖は Game が持ち、前の結果の後に出す。D は `Current` を読ませるだけ）、D-4 の「進行の印を下ろしてから結果を確定する」、E3、AC22、P17。寿命の契約は変えない |
| P1-2 | `ClearHistory`・閉鎖と履歴の確定が競合する | 採用 | D-5 を履歴の版に書き直した。I3、AC23、P18 |
| P1-3 | I3 と AC7、I2 と Hide の失敗が矛盾する | 採用 | I2 を「Hide を 1 回試み、失敗を観測できる」に、I3 を「寿命の段が成立した遷移だけが履歴を変え、Hide だけの失敗は確定を保つ」に直した。I5 に `ClearHistory`・閉鎖を区別する文。AC7 に GoBack、P19 |
| P2-1 | 旧い Add / Unload の表示の保証と検証が一致しない | 採用 | base で確かめた: 旧い Add は Show の catch（`Loading.cs:168-181`）、旧い Unload は Show の失敗（`Unloading.cs:165`）で Hide を呼ばない。D-7 に直す所と本体と Hide の失敗が重なった時の扱いを書いた。AC13 を 4 件に、P20・P21。`BeforeBody`・合流の契約は変えない |
| P2-2 | R-3 の表し方と、from の名前の検査 | 採用 | D-4 に R-3（同期の例外、拒否の理由にしない、from の名前と to と GoBack の entry を検査、未登録は今と同じく拒否しない）。AC24、P22 |
| P2-3 | AC15 の観測の代替と Result → Title の経路 | 採用 | 全管理集合の写しを必須にし、取れなければ判定不能（NO-GO）。Result → Title は AC22 と `SceneFlowTests` で補う |
| 複雑さ | 難所は固定点・再入・履歴の所有・閉鎖と後始末 | 了解 | D-4・D-5・D-9 に固定点を書いた。B が仕様を補わずに済むよう、決まっていない順序を残さない方針で直した |

**影響する A2 観点の再レビュー（1 巡目の反映）。** D-9 で SampleGame の 3 Scene と `SceneFlow` の責務（連鎖の所有）と `ISceneTransitions.Current` を足したが、依存の向き・所有者・寿命の配置（R-A の観点）は変えていない。不変条件の文言を変えた（I2・I3・I5）ので、反証の観点は外部計画レビューの 2 巡目が修正差分で読む。A2 の再レビューはしない。

**影響する A2 観点の再レビュー（A3 の統合）。** 2・6〜10 は受け入れ条件と D-2・D-4 を足したが、責務配置・依存・所有者（R-A の観点）は変えていない。I5 の文言は弱めたが、残る主張（遷移は何も変えない）は AC3・AC4 のままで足りる。外部計画レビューが修正差分を読むので、A2 の再レビューはしない。

**revision 3 での主担当の確認**（2026-12-19。2 巡目の前）。

- 計画が頼る公開面を base `0bca1e21` の code で確かめた: `IScenes` の `Add`・`Remove(ISceneInstance)`・`Find`・`Closed`（`CancellationToken`）・`Events`、`ISceneInstance` の `Identity`・`Parent`・`IsClosing`・`IsAvailable`・`WhenReady`（`UniTask<bool>`）・`WhenEnded`、`SceneBase` の `Self`・`Scenes`、`SceneRequest.Outcome`、`SceneRemoval` の await。D-1〜D-9 が使う member は全部 public に在る。
- 足した事 1: I4 に、前提（`Remove`・`Add` の有限性）と、それを破る base の既知の順を書いた。§2.6 に所有する後続の行を足した。条件の意味と合否は変えていない（AC・patch の表は revision 2 のまま）。
- 足した事 2: D-9 に、`Self.WhenReady` が false の時は次の遷移を出さない、と書いた（AC22 は Ready に達する場合なので合否は変わらない）。
- 引継ぎ票を、凍結の後の Phase B の物に書き換えた。
- A2 の再レビューはしない（責務配置・依存・所有者・不変条件の文言を変えていない）。

**外部計画レビュー 2 巡目と追補**（PR #308 のコメント 2 件、対象 `ddf0b550`、2026-12-19）。限定の NO-GO（方向は採用、凍結の前に直す）。指摘は base の code で確かめ、全部当たっていた。

| # | 指摘（要点） | 採否 | 反映 |
|---|---|---|---|
| 2-P1-1 | Title は start-button の handler、Result は `OnStabled` の await で、計画の発行元が逆。T3 は自動では到達しない | 採用 | §1.2 を直した。D-9 を実際の 3 つの形で書き直し、Home と Result は `OnStabled` で await せず `SwitchAfterArrival` で出す（Ready・捕まえた遷移の結果・`IsAvailable` の順）。AC15 の T3 は既存の probe で Start を送る。AC22 に Result の形と、発行元が外された場合を足した。`Result` の複数の待ち手は AC26・P24 |
| 2-P1-2 | base の既知の停止は、D への移行で進行の印の固着に波及しうるので、後回しにできない | 採用 | D-10、AC25（D を通した比較。GO の条件）。再現した順の修正は別の slice で、SS-4 の GO の前提。I4・§2.6 を直した |
| 2-P1-3 | 旧い糖衣の戻り方が、結果の enum だけでは決まらない | 採用 | D-11 の表（既存の写しを使う）。AC12 に名指しの test 4 件、P23 |
| 2-P2 | AC16 と AC7 の矛盾、I3 と D-5 の書き分け、AC23 の期待値、M2 の検索 | 採用 | AC16・I3・AC23 の (c)(d)・`ClosedByDirector` の定義・M2 を直した |
| 追補 1 | T1 の filter と test の完全名の namespace が実物（`OneStarMaker.Tests.SceneSystem`）と違う | 採用 | 接頭辞と filter を直した。SampleGame の test の 2 系統の namespace も filter に入れた |
| 追補 2 | 未ロードの from の履歴を期待する既存の test 2 件と、D-5 が衝突する | 採用 | D-11（存在しない from の履歴は作らない）。§5.3 に 2 件の期待値の変更 |
| 追補 3 | snapshot の guard の実名と、`_sceneHistory` の reflection | 採用 | §5.3 |

**影響する A2 観点の再レビュー（2 巡目の反映）。** 責務配置・依存・所有者（R-A の観点）は変えていない（`SwitchAfterArrival` は Game の `SceneFlow`、糖衣の写しは A の既存の関数）。不変条件の文言は I3 の書き分けと I4 の前提だけで、反証の観点は次の外部計画レビューが修正差分で読む。A2 の再レビューはしない。

**revision 4 への追加の指摘**（PR #308 のコメント、対象 `6e920249`、2026-12-19 09:37）。code の読解による指摘 2 件と、書き方の提言 1 件。

| # | 指摘（要点） | 採否 | 反映 |
|---|---|---|---|
| 4-1 | I4 と D-4 の「Title の形（`OnStabled` から自分を外す遷移を出す）」は revision 3 までの前提のまま。D-9 の後の 3 つの発行元はどれもこの形ではない | 採用 | I4 を「この形を取り得るのは、hook から旧い糖衣か D を呼ぶ利用者の code」に直した。D-4 の `TitleScene` の参照を消した。AC25 は残す |
| 4-2 | Title の handler の購読は `OnLoaded` で、Ready の前の押下が届きうる。D-9 (a) の「Title は Ready」は code から言えない | 採用（3 巡目 P2 と同じ） | §1.2 に書いた。D-9 で Title の handler は `SceneFlow.CanStartSwitch`（Ready・`IsAvailable`・busy でない）を見てから出す。AC28、M6、P28・P29 |
| 4-3 | base の振る舞いを書く文は、行の読解でなく probe か test の実行の記録を根拠にする | 一部採用 | Phase A では Unity を流さない（`phases-and-handoff.md` の検証経路の成立）。代わりに、base の振る舞いに頼る受け入れ条件は、頼る事実を test の中で観測し、観測できなければ test が落ちる形にした（AC25 の (a)(b) の `IsClosing`、AC27 の `HasReachedReady`）。この HANDOFF の〔確認〕は code の読解の印で、実行の記録ではない。I4 の `Legacy/PStabled/PStabled` が通り `Remove/*/PStabled` の 6 組と `Legacy/*/PStabled` の 5 組が落ちた事は、対照の run（`939bcc89`）の XML で確かめた |

**外部計画レビュー 3 巡目**（PR #308 のコメント、対象 `6e920249`、2026-12-19 14:39）。方向は支持、凍結は下の修正の後。指摘は base の code と既存の test で確かめ、全部当たっていた。

| # | 指摘（要点） | 採否 | 反映 |
|---|---|---|---|
| 3-P1-1 | AC25 は子なしの形でも書け、子なしでは base でも止まらないので、既知の停止を見逃しうる | 採用 | AC25 を PR #309 の branch の木（`R → P → {N, M}`、`N`・`M` は `NecessaryAlways`）に固定し、`P` の `OnStabled` のゲート、Show の完了、`IsClosing` と `Y` の未開始の観測、終わりの言明（`P`・`N`・`M`、元の `Add`、`Result`、Hide 1 回、busy の解除、次の受理）を書いた。旧い Switch は転送の前の code でも流して §6 に残す（§4 の 1）。D は `IScenes.Remove` を使い、同じ時点の `Remove` は base で終わらないので、再現すると予想する（I4） |
| 3-P1-2 | 旧い Switch は対象の Ready の後に祖先の Ready を待ち、祖先の失敗を投げる。D の AddTo が対象の Ready だけで Completed にすると、履歴を積んだ後で例外へ写せない | 採用（互換を保つ側） | D-4 の AddTo の段に、まだ Ready でない祖先の `WhenReady` を待ち、false なら段 AddTo の失敗（例外は祖先の `SceneEnd.Failure`）を足した。着いていない画面を履歴に載せないためで、owner の裁定が要る互換の変更はしない。D-11 の表の AddTo の行、AC27、P25 |
| 3-P1-3 | (a) 糖衣が from を `Find` してから R-3 を検査すると、ロードしていない候補の from を拒否しない。(b) 旧い Add は Hide の失敗で finally からもう 1 回 Hide する。§3 の `Loading.cs` に D-7 が無い。(c) 旧い Add の本体と Hide の複合の失敗は、既存の test が Hide の例外を期待する | 採用 | (a) D-11 に名前の R-3 を個体に変える前に行うと書き、P26（既存の guard が名指し）。(b) D-7 に印を Hide の前に下ろすと書き、AC13 の (e)、P27、§3 の `Loading.cs` の行。(c) D-7 の本体の例外を優先する規則を保ち、既存の test の書き直しを §5 と §5.3 に例外として挙げた。AC13 の (f) |
| 3-P2-1 | Title の Ready の前の押下と連打 | 採用 | 4-2 と同じ |
| 3-P2-2 | 旧い Switch の Show の取消の test は Hide 0 回を期待する。AC9 に取消を足す | 採用 | §5.3 に Hide の言明だけを 0 から 1 に直すと書いた。AC9 に AC3 を足した |
| 3-P2-3 | M3 は D-3 が残す `21-scene-streaming.md:386` に一致する | 採用 | M3 からその file を除いた |

**影響する A2 観点の再レビュー（3 巡目と追加の指摘の反映）。** 責務配置・依存・所有者（R-A の観点）は変えていない。D-4 の祖先の待ちは `ISceneInstance` の public だけを使い（I1 の内）、`CanStartSwitch` は Game の `SceneFlow` に置く。不変条件の主張は変えていない（I4 は前提の説明を直しただけ）。受け入れ条件は AC27・AC28 を足し、AC9・AC12・AC13・AC25 を強めた。どれも誤った実装を落とす側への変更なので、A2 の再レビューはしない。`flow.md` の「3 巡目が要るなら、読むレビューを重ねない」に従い、4 巡目の読むレビューは頼まない。残る未知（AC25 が再現するか）は Phase B の冒頭の実測（§4 の 1）で測る。

**凍結の前の外部計画レビュー**（PR #308 のコメント 2 件、対象 `ebbd2b36`、2026-12-19 15:03 と 18:29）。どちらも凍結可・阻害なし・4 巡目の読むレビューは不要とした。勧められた追記を凍結の時に入れた。

| 指摘 | 内容 | 採否 | 反映 |
|---|---|---|---|
| 15:03-1 | 祖先の Ready の待ちで、`to` の Ready の前の祖先の hook の中で `Result` を await すると止まる。旧い Switch も同じ、§5.14 の 1 例、計画の呼び手は当たらない | 採用（記述だけ） | D-4 の外す個体の検査の項に、`Result` の依存と await しない例を足した。test は足さない（AC27 の (a)） |
| 15:03-2 | AC25 が再現した時の GO までの道が 1 か所で読めない | 採用 | §4 の冒頭「GO までの道」、§0 の引継ぎ票 |
| 15:03-3 | revision 5 の足した設計は読むレビューを 1 巡しか受けていない | 採用 | §4 の冒頭「最初の実測は revision 5 で足した設計の検査を兼ねる」 |
| 18:29-P2 | 撤去の途中の閉鎖で `SceneRemoval` が投げる `ObjectDisposedException` を D-11 が書いていない。AC12・AC18・AC19 では誤変換が通る | 採用 | D-4 と D-11 に戻し方を書き、AC12 に撤去の途中の閉鎖の例と test 2 件、§5.4 に P30 を足した。今の `SceneRequest.cs:247-270` と D-11 の閉鎖の行から決まる戻り方を書いただけで、他の条件の合否は変えない |

影響する A2 観点の再レビュー: 行わない（責務配置・依存・所有者と不変条件は変えていない。足したのは記述と、誤った実装を落とす側の test・patch だけ）。

### 5.2 機械検査

| # | 検査 | 方法 |
|---|---|---|
| M1 | I1 | AC1 の IL の走査（`System.Reflection` の `MethodBody.GetILAsByteArray` と `Module.ResolveMember` で、call・field・type の operand を解く。外部の依存を足さない）。走査の対象は名前空間 `OneStarMaker.Runtime.SceneSystem.Transitions` の型の全部と nested。AC14 の手順の型にも同じ検査器を当てる |
| M2 | AC15 | `git grep -nE "[sS]ceneController\s*\.\s*(SwitchScene|GoBack|ClearHistory)\s*\(" -- unity/Assets/SampleGame ':!unity/Assets/SampleGame/Tests'` が 0 件（旧い入口の呼び出しだけを見る。新しい `Transitions.GoBack` 等と comment は拾わない） |
| M3 | AC17 | `git grep -n "CreateTransitionPlan\|SceneTransitionPlan\|TransitionPlanned\|ExecuteTransitionPlan" -- unity/Assets ':!unity/Assets/Docs/Architecture/21-scene-streaming.md'` が 0 件（`21-scene-streaming.md:386` は経緯の記録で D-3 が残すので除く） |
| M4 | 常時契約 | 新しい・編集した `.cs` の先頭の `#nullable enable`、`record` 0、`contract-audit`・`docs-audit` |
| M5 | I6 | `git diff <base> <head> -- <§3 の A・B の file>` の hunk を §3 の行と突き合わせる（判定 C の担当が読む） |
| M6 | AC28 | `git grep -n "CanStartSwitch" -- unity/Assets/SampleGame/OutGame/Title/TitleScene.cs` が 1 件以上で、その行が start-button の handler の中に在り、遷移を出す呼び出しより前に false で戻る（判定 C の担当が読む） |

### 5.3 書き直す・消す test の対応

| 既存の test | 扱い |
|---|---|
| `SceneDirectorTransitionTests` の R-3 の 7 件、取消の 2 件、GoBack・`ClearHistory`・from なし | 残す（旧い入口の戻り方の guard。AC12）。`SwitchScene_ReplacesScene_AndRecordsHistory` の履歴の言明は完了の後の値なので変わらない。例外は次の行 |
| `SceneDirectorTransitionTests.SwitchScene_CanceledWhileShowing_DoesNotChangeScenesOrHistory` | Hide の回数の言明だけを 0 から 1 に直す（I2。Show を始めた遷移は Hide を 1 回試みる）。取消の例外、`A` が `Stable`、`B` が無い、履歴 0 の言明は保つ |
| `SceneDirectorTelemetryTests.HideInFinallyFailure_StopsBeforeLinkedTokenDisposal` | 投げられる例外の言明を Hide の例外（`InvalidOperationException` "hide failure"）から本体の元の例外（`ArgumentException` "body failure"）に直し、Hide の例外の log 1 回の言明を足す（D-7。AC13 の (f)）。呼び出しの列 `{Show, Hide}`（Hide 1 回）、alert 0、span 0、linked token の言明は保つ |
| `ExecuteTransitionPlan_StreamByDistanceCandidate_UsesCommonGuard`、`PlanDisplayWait_DoesNotSwitchReplacement` | 削除（D-3。言明の対象が無くなる）。R-3 の共通の守りは D の `Switch` が持つ（`Switch` と `GoBack` の R-3 の test が覆う） |
| `SceneLegacyCompatTests` の遷移計画の 2 か所 | 削除か、計画を返さない形へ書き直す（言明が計画の起動なら削除、戻り方なら書き直す）。B が言明を読んで表に書く |
| `SceneDirectorDebugSnapshotTests.Capture_AfterSwitchFailsPastPointOfNoReturn_HistoryEntryRemains` | I3 に合わせて改名して書き直す（`Capture_AfterSwitchFailsPastPointOfNoReturn_HistoryUnchanged`。失敗の後に entry が無い）。AC16 の名指しはこの名前 |
| 同 file の `ReadHistory`（private の `_sceneHistory` を reflection で読む。`:317-319`） | `Transitions.History`（D の public）を読む形に直す。写しとの突き合わせは残す（写しと写しの比較にしない） |
| `SwitchScene_UnregisteredIdentity_IsNotRejectedByR3`、`SwitchScene_DestroyedResource_IsNotRejectedByR3` | 履歴の期待値だけを 1 から 0 に直す（D-11）。R-3 で拒否されない事と Title が Stable になる事の言明は保つ |
| SampleGame の test の `ISceneController` の fake（4 file） | 変えない（interface は変えない） |
| `SceneLegacyCompatTests.NewEntry_DoesNotStartTransitionPlan`・`NewLeaderLegacyJoiner_StartsTransitionPlanOnce`（上の「遷移計画の 2 か所」。B が読んだ） | 削除。どちらも言明が遷移計画の起動の回数（新しい入口は 0 回、旧い要求は個体ごとに 1 回）で、起動の経路が無くなる（D-3）。後者の合流者が戻る事は `LegacyJoiner_SharesLeaderPostProcess` 等が覆う。偽物 `PlanCountingFactory` も削除 |
| `SceneDirectorTelemetryTests.ShowFailure_DoesNotNotifyOrRecord`（B が読んだ。§5 の「Hide の回数の言明を I2 に合わせて書き直す」に当たる） | 呼び出しの列の言明だけを `{Show}` から `{Show, Hide}` に直す（D-7。旧い Add の Show の catch で Hide を 1 回試みる）。Show の例外、alert 0、span 0 の言明は保つ |
| `SceneDirectorTelemetryTests` の他の表示の test（`UnloadDisplayFailures_RecordFailed`・`FailedShow_RecordsOnlyFailedJoin`・`ShowCancellation_PropagatesWithoutRecord`・`HideFailure_*`） | 変えない（B が読んだ。Hide の回数を言明しておらず、戻り方と span の言明は D-7 で変わらない） |
| `SceneOperationBoundaryTests.DisplayWait_DoesNotUnloadReplacement`（B が T1 で見つけた。§5 の「Hide の回数の言明を I2 に合わせて書き直す」に当たる） | 旧い Unload の Show の失敗の後の Hide の回数の言明だけを 2（呼ばない）から 3（1 回試みる）に直す（D-7）。Show の例外が伝わる事、撤去しない事の言明は保つ |
| `SceneDirectorDebugSnapshotTests.Capture_AfterSwitchFailsPastPointOfNoReturn_HistoryUnchanged`（上の改名の行） | 加えて `LogAssert.ignoreFailingMessages` を立てる。旧い Switch の Add が新しい入口（`IScenes.Add`）になり、生成の失敗を Director が個体ごとに 1 回ログするため（新しい入口の既存の規則。§5.14） |
| `SceneDirectorTransitionTests` の基底 class | `SceneDirectorTestBase` から `SceneOperationTestBase`（`SceneDirectorTestBase` の派生。合成の木と frame 上限つきの待ち）へ変える。既存の test の言明は変えない（AC25・AC27 の (b) と AC12 の足した test が待ちの helper を使う） |

### 5.4 誤った実装の patch

各 patch は製品の code に誤りを 1 つだけ入れる。判定 C の担当が言明から書く。

| patch | 言明（入れる誤り） | AC | 名指しの test |
|---|---|---|---|
| P1 | 履歴を Show の後・Remove の前に積む | AC5 | `Switch_AddToFails_KeepsHistory_AndHides` |
| P2 | Show が投げた時に Hide を呼ばない | AC3・AC4 | `Switch_CanceledWhileShowing_ChangesNothing_AndHides`、`Switch_ShowFails_ChangesNothing_AndHides` |
| P3 | 進行の印を見ない（重なりを拒否しない） | AC8 | `Overlapping_IsRejected_AndDoesNotAffectInFlight` |
| P4 | 進行の印を失敗の経路で下ろさない | AC9 | `Busy_IsReleased_AfterFailureAndCancel` |
| P5 | `SceneTransitions` の中で `IScenes` を `SceneDirector` へ cast して internal の member を読む | AC1 | `SceneTransitionsBoundaryTests.TransitionLayer_ReferencesOnlyPublicSceneContract` |
| P6 | 旧い個体の解放の失敗を無視して Add へ進む | AC6 | `Switch_RemoveFromFails_DoesNotAdd_AndHides` |
| P7 | Hide の失敗を握りつぶして Completed にする | AC7 | `Switch_HideFails_ReportsDisplayFailure` |
| P8 | GoBack が戻り先の生成の失敗でも Pop する | AC11 | `GoBack_PopsOnlyOnCompletion` |
| P9 | 外す個体の `IsClosing` を見ない | AC10 | `Switch_FromLeaving_IsRejected` |
| P10 | 旧い `UnloadScene` の Hide を finally から元の位置へ戻す | AC13 | `SceneLegacyCompatTests.LegacyUnload_ReleaseFailure_HidesDisplay` |
| P11 | 旧い `SwitchScene` の糖衣が AddTo の失敗を正常の戻りにする | AC12 | `SceneDirectorTransitionTests` の失敗の戻り方の test（B が足す: `SwitchScene_AddToFails_ThrowsOriginal`） |
| P12 | span を失敗でも success で閉じる | AC16 | `Switch_EmitsTransitionSpan` |
| P13 | `SceneTransitions` が `Type.GetType` で `SceneDirector` を引き、reflection で member を呼ぶ | AC1 | `SceneTransitionsBoundaryTests.TransitionLayer_ReferencesOnlyPublicSceneContract` |
| P14 | PoNR の後に外す個体を `Find(from.Identity)` で引き直す | AC20 | `Switch_FromReplacedDuringShow_RemovesOnlyCapturedInstance` |
| P15 | Show に `Closed` を結ばず、呼び手の `ct` だけを渡す | AC18 | `Switch_DirectorClosedDuringShow_FailsAndHides` |
| P16 | Hide の失敗で `FailedStage` を Hide に上書きする | AC21 | `Result_CompoundFailures_KeepFirstStage` |
| P17 | 結果を確定してから進行の印を下ろす | AC22 | `TransitionChain_TitleHomeShape_BothComplete` |
| P18 | 確定の時に履歴の版を見ない | AC23 | `History_ClearDuringGoBack_IsDiscarded`、`History_ClearDuringSwitch_IsDiscarded` |
| P19 | Hide の失敗の時に確定した履歴を戻す | AC7 | `Switch_HideFails_ReportsDisplayFailure` |
| P20 | 旧い `AddScene` の Show の catch で Hide を呼ばない | AC13 | `SceneLegacyCompatTests.LegacyAdd_ShowFails_HidesOnce` |
| P21 | 旧い `UnloadScene` で本体の失敗の後の Hide の例外を投げる | AC13 | `SceneLegacyCompatTests.LegacyUnload_ReleaseAndHideFail_ThrowsOriginal` |
| P22 | D の R-3 で from を検査しない | AC24 | `Switch_StreamByDistanceFrom_Throws` |
| P23 | 旧い `SwitchScene` の糖衣が、Add の段で hook が投げた取消の例外を例外として返す | AC12 | `SceneDirectorTransitionTests.SwitchScene_AddToHookThrowsOce_ReturnsNormally` |
| P24 | `SceneTransition.Result` が 2 回目の await で例外を投げる（1 回きりの待ちを返す） | AC26 | `Result_MultipleAwaiters_GetSameFixedValue` |
| P25 | D の AddTo の段が、新しい個体の Ready だけで成功にする（祖先の Ready を待たない） | AC27 | `Switch_TargetAncestorFailsAfterTargetReady_FailsAtAddTo`、`SceneDirectorTransitionTests.SwitchScene_TargetAncestorFails_ThrowsAncestorFailure` |
| P26 | 旧い `SwitchScene` の糖衣が、from の名前を個体に変えた後にだけ R-3 を検査する（ロードしていない from の名前を検査しない） | AC12 | `SceneDirectorTransitionTests.SwitchScene_StreamByDistanceCandidate_RejectsFromAndTo` |
| P27 | 旧い `AddScene` の表示の印を、今と同じく Hide の成功の後に下ろす（Hide が投げると finally でもう 1 回呼ぶ） | AC13 | `SceneLegacyCompatTests.LegacyAdd_HideFails_HidesOnce` |
| P28 | `SceneFlow.CanStartSwitch` が busy を見ない | AC28 | `SampleGame.Tests.Scene.SceneFlowTests.CanStartSwitch_WhileBusy_IsFalse` |
| P29 | `SceneFlow.CanStartSwitch` が `IsAvailable` の代わりに `HasReachedReady` を見る（閉じ始めた・終わった Title から出す） | AC28 | `SampleGame.Tests.Scene.SceneFlowTests.CanStartSwitch_Leaving_IsFalse` |
| P30 | D の RemoveFrom の段が、撤去の await の例外を型に依らず `SceneReleaseFailedException` として扱う（閉鎖の `ObjectDisposedException` を解放の失敗に変える） | AC12 | `Switch_DirectorClosedDuringRemove_FailsAtRemoveFrom`、`SceneDirectorTransitionTests.SwitchScene_DirectorClosedDuringRemove_ThrowsObjectDisposed` |

## 6. Phase B 実装結果

担当: Phase B の session（新しい session。A の会話を持たない）。implementation head は §0 の欄。

### 6.1 AC25 の実測（§4 の 1、D-10）

| 順 | 対象の code | test | 結果 |
|---|---|---|---|
| 1 | 旧い Switch を転送する前（`1d8fcac9` に test だけを足した `0932cce7`） | `SceneDirectorTransitionTests.SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns`（(b)） | **終わった**（Passed、run `61316476`、自然終了）。糖衣は正常に戻り、P は `Failed`、N・M は `ParentRemoved`（ReachedReady）で終わり、P を出した元の Add は `NotReady`、Show / Hide 1 / 1、Y は Ready、次の SwitchScene は受理された |
| 2 | 遷移の層の 3 file を足しただけ（他の移行の前。`5d60b010`） | `SceneTransitionsTests.Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal`（(a)） | **再現した**（run `f74ac433`。待ちの上限 600 frame の内に終わらない）。P・N・M の `WhenEnded` は未完了、元の Add は `Pending`、遷移は `Pending`、進行の印が立ったまま、Show / Hide 1 / 0、lastEvent `Added:P`、ops/claims 2/0。base の `Remove/PStabled/PStabled`（I4）と同じ形 |
| 3 | 転送の後（implementation head） | (b) を再び | **再現した**（T1 の run `a3e78700` で Failed。(a) と同じ観測）。旧い Switch は D の `IScenes.Remove` を使うので、I4 が予想したとおり、転送の前は終わった順が転送の後は終わらない |

最初の run の (a) は test の誤りで落ちた（run `23c8a907`）: fake の load は待ちが無いと `Add` の中で同期に `OnStabled` まで進むので、hook の時点で外の変数の P がまだ null で、from なしの遷移になった。hook の中で `Find("P")` で個体を引く形に直して 2 の run を取った。

扱い（D-10・§4 冒頭）: B は A を直さず（I6）、D に timeout・成功の偽装・A の内部への接触を入れず、他の実装を続けた。修正は寿命の契約を変えない別の slice（入力は PR #309 の branch の `Remove/*/PStabled` の反例と、この 2 本の test）が持ち、その slice が `develop` に入ってこの branch へ取り込むまで、このスライスは判定 C へ進まない。slice の Phase A は owner が別の session で起こす（2026-12-20、会話の指示）。AC25 はどちらの場合も GO の条件のまま。

### 6.2 実装（§4 の順）

1. 遷移の層: `Transitions/ISceneTransitions.cs`（53 行）・`SceneTransition.cs`（256 行。状態・拒否の理由・段・履歴の変化・種類の enum、履歴の entry、options、結果、要求の値）・`SceneTransitions.cs`（425 行。§6.9 の修正の後。手順・履歴と版・進行の印・R-3・span）。D-4 の手順、D-5 の版、結果の決め方、進行の印を下ろしてから結果を確定する順をそのまま書いた。
2. 配線（D-2）: `SceneDirector` が constructor で `SceneTransitions(this, loadingDisplay, sceneResourceMap)` を作り、public の `Transitions` で公開。`CanGoBack`・`SceneHistoryCount`（test 用）は D の転送、閉鎖は `_sceneHistory.Clear()` の代わりに `Transitions.ClearHistory()`。`SceneBase.BindInstance` に `ISceneTransitions` を足し、`protected Transitions` を注入。旧い `SwitchScene` / `GoBack` / `ClearHistory` は D-11 の表の写し（`ThrowLegacyTransition`。Add の段は既存の `ThrowLegacyNotReady` と Rejected の枝）。名前の R-3 は糖衣の先頭に残した。`osm.scenes` は `Transitions.History` を読む。遷移計画（D-3）は製品・test・文書から全部消した。旧い Add / Unload の Hide の経路（D-7）を直した。
3. IL の境界検査（`SceneTransitionsBoundaryTests`。検査器 `SceneContractScanner` は同じ file の internal class）と「先に Ready、後で Remove」の手順（`ReadyFirstTransitionTests`。手順の型は名前空間 `OneStarMaker.Tests.SceneSystem.ReadyFirst`）。
4. SampleGame: `SceneFlow`（`SwitchAfterArrival`・`EnterInGameAfterArrival`・`EnterOutGameAfterArrival`・`CanStartSwitch`・`FindAncestor`）、`TitleScene`（handler で `CanStartSwitch` を見て `Switch(Self, Home)`）、`HomeScene`・`ResultScene`（`OnStabled` は同期の仕事だけをして手順を `.Forget()` で始めて戻る）。test は `SampleGame.Tests.Scene.SceneFlowTests`。
5. 文書: `05-scene.md`（§5.3 の禁止事項の例、§5.4 の Hide の規則、§5.5 を遷移の層の契約・糖衣の表・履歴の版へ書き直し、§5.6 の依存方向と設計規律、`osm.scenes` の履歴、§5.14 の注入・旧い入口・扱っていない経路（既知の停止を含む））、`ISceneController` の doc（糖衣、重なりの拒否）。

§3 の予想との差: `SceneDirector.Transitions.cs` は 280 → 215 行（予想 90）。D-11 の表の写しと名前の R-3 が残るため。`SceneTransitions.cs` は 425 行（予想 320。§6.9 の修正の後）で 500 行の内。

### 6.3 B 適応（新しい事実の分類。どれも契約・責務配置を変えない）

- **`BindInstance` の呼び出し場所。** §3 は `SceneDirector.Instances.cs` に置いたが、呼び出しは `SceneDirector.Loading.cs`（生成の手順）に在る。そこを 1 行変えた。`Instances.cs` の hunk は D-3 に伴う comment の 1 行（「遷移計画と後処理の担い手」→「後処理の担い手」）だけ。同じく D-3 に伴う comment だけの hunk が `SceneDirector.Unloading.cs`（`UnloadSceneRequest` の summary）・`SceneLifetime.cs`（`LegacyDriver` の summary）に在る（M5 の点検の入力）。
- **M3 が D-3 の一覧に無い文書に当たった。** `unity/Assets/ARCHITECTURE.md:162`（Phase 1 の完成物の表）。識別子を外して「遷移計画（SS-4 で削除。遷移は `ISceneTransitions`）」と書き直した。
- **凍結した test 名の名前空間 `SampleGame.Tests.Scene` が、同じ assembly の Vfx の test 2 file（`PlacedVfxAuthoringTests`・`VfxSceneRenderPlayTests`）の `Scene`（`UnityEngine.SceneManagement.Scene`）と衝突して compile error になった**（T1 の 1 回目、run `3a80df3f`）。test 名は変えず、2 file の名前空間の内側に `using Scene = UnityEngine.SceneManagement.Scene;` を置いた（言明は変えない）。
- **`SceneFlow` はログを出さない。** `SampleGame.Common` の asmdef は logger を参照しない（asmdef の参照は足さない）。D-9 の (6)「Completed でなければ Error を 1 回ログ」は、`SwitchAfterArrival` が結果を返し、発行元の Scene（Home・Result・Title）が自分の logger で行う。
- **GoBack の同期の検査の順。** 閉鎖 → 先頭の entry の R-3 → 重なり → 履歴が空 → 外す個体。AC8（進行中の GoBack は Busy）を履歴の有無に依らず満たすため、Busy を HistoryEmpty より先に見る。旧い `GoBack` はどちらも `InvalidOperationException`。
- **旧い Add の本体の成功の後に Hide だけが投げた時は、今と同じく span を終えない。** 最初の実装は印を Hide の前に下ろしたため finally の span を終えてしまい、T1 の 2 回目で `SceneDirectorTelemetryTests.HideFailure_*` の 2 件が落ちた（実装の誤り）。Hide の失敗を印で覚えて span を終えない形に直した。
- **旧い Switch の生成の失敗が 1 回ログされる。** 遷移の Add は新しい入口なので、Director が個体の失敗を 1 回ログする（新しい入口の既存の規則）。戻り方（例外）は変わらない。`SceneDirectorDebugSnapshotTests` の 1 件が LogAssert で落ちたので §5.3 に足した。
- 書き直し・削除した test の対応は §5.3 の表（B が読んで足した行を含む）。

### 6.4 T1（起点 filter）

- 起点 filter は §5 のまま、検索で足した `OneStarMaker.Tests.SceneSystem.SceneOperationBoundaryTests`・`OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests`（表示を旧い Add / Unload に渡す test。`FakeLoadingDisplay` を使う test は他は filter の内）を `|` で足した。`-WithGraphics`、`tools/Harness/watch-unity-run.ps1` 越し。
- B の出口の run（`a3e78700`、implementation head と同じ tree。自然終了、forcedStop なし、compile error 0）: total 1747 / passed 1704 / failed 28 / skipped 15 / inconclusive 0。step は `failed`（失敗あり、root result 非 Passed、Unity の終了コード 2）。所要 約 18 分。
  - §2.3 の名指しの test 58 件: 56 件 Passed。落ちたのは AC25 の (a)・(b) の 2 件で、§6.1 の既知の停止。
  - 他の 26 件は、部分一致で走った環境の要る test: `OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyMeasurementTests`（7 件。「Measured source is not a clean committed tree」）と `SampleGame.Tests.Editor.Build.PlayerOverlayEndToEndTests`（19 件。「Set S42_RUN_ID …」）。この変更の失敗ではない（計測は clean な commit を、E2E は run id の環境変数を要る）。判定 C の限定 run は §2.3 の名指しの test だけを選ぶので当たらない。
- それまでの run: 1 回目 `3a80df3f`（上の compile error）、2 回目 `aabc08d6`（32 件失敗。上の 26 件、AC25 の 2 件、実装の誤り 2 件と test の言明 2 件。§6.3）。

### 6.5 機械検査（§5.2）

- M1: AC1 の 3 件と AC14 の `Procedure_ReferencesOnlyPublicSceneContract` が T1 で Passed。
- M2: 0 件。M3: 0 件（`git grep`）。M6: `TitleScene.cs:73` の handler の先頭で `CanStartSwitch` が false なら戻る（判定 C の担当が読む）。
- M4: 新しい・編集した `.cs` は全部 `#nullable enable` で始まる。`record` 型 0。`contract-audit` errors 0 / warnings 0。`docs-audit` errors 0（warnings 6 件は他の HANDOFF の既存の物）。
- M5: 判定 C の担当が読む（§6.3 の hunk の注記を入力にする）。

### 6.7 D-10 の取り込みと外部実装レビューの修正（B の続き）

- **取り込み。** `develop` の `a64b9fe0`（PR #312、SS-4a）を merge した（§0 の base の更新と照合）。
- **外部実装レビュー（head `c0e189fc` を読んだ所見、2026-12-19 19:41、PR #308 のコメント）。** 阻害の指摘 1 件（P2、AC18・D-2）: Show を止めている間に Director を閉じても、表示の実装が取消を受けて投げずに Show から戻ると、閉鎖を確かめずに引き返さない点を越え、`Remove` / `Add` を呼ぶ。`ILoadingDisplay.Show` は取消で必ず投げる契約を持たない。**採用。** Show の await の直後、同じ try の中で `IScenes.Closed` を確かめ、Show の失敗（段 Show、`ClosedByDirector`）として扱う（`SceneTransitions.cs`）。寿命の側は変えない。`AC18` の名指しの test `Switch_DirectorClosedDuringShow_FailsAndHides` に、取消を受けて投げずに戻る表示（`FakeLoadingDisplay.ShowReturnsOnCancel`）で閉じる場合を from あり・なしで足した（Failed・段 Show・`ClosedByDirector`・`FromRemoval` と `ToRequest` が null・Hide 1 回・進行の印が下りる）。§5.4 の P15 の言明は変えない（P15 は取消を投げる表示の経路で、足した場合は P15 と別の経路を覆う）。
- **外部実装レビュー 2 巡目（head `414395d6` を読んだ所見、2026-12-20 00:52、PR #308 のコメント）。** 前回の指摘と AC25 は解消を確認、D-10 の待ちの解除は妥当とした。阻害の指摘 1 件（P1、I5・AC3）: 前回の修正は Show の正常な戻りの後に閉鎖だけを見るので、表示が呼び手の取消を受けて投げずに戻ると、取り消した遷移で Remove(from) へ進む。**採用。** 閉鎖の後に呼び手の ct も確かめ、既存の catch で Canceled にする（閉鎖を先に見る順は同じ）。`AC3` の名指しの test `Switch_CanceledWhileShowing_ChangesNothing_AndHides` を、取消で投げる表示と投げずに戻る表示の両方で同じ言明（Canceled・A は利用可能・B なし・履歴は同じ・`FromRemoval` と `ToRequest` が null・Hide 1 回・進行の印が下りる）を通す形にした。修正の後に `SceneTransitionsTests` を流した（run `81c78f71`）: total 31 / passed 31、step passed・exit 0、自然終了。
- **T1（取り込みと修正の後。implementation head と同じ tree）。** 1 回目（run `77f47d68`）は途中で Unity が native crash した（`BuildContentDirectoryIntegrationTests.CreateFixture` の中、`Got a UNKNOWN while executing native code`）。同じ時刻に別の checkout の Unity Editor が動いていた（重なりで commit charge が尽きた疑い。原因は確定していない）。Editor が閉じてから取り直した 2 回目（run `45f5ac43`、XML の完成の後の終了 stall で見張りが Unity を止めた。forcedStop）: total 1747 / passed 1699 / failed 33 / skipped 15 / inconclusive 0、所要 約 19 分。
  - §2.3 の名指しの test 58 件は全部 Passed（AC25 の (a)・(b) を含む。どちらも P・N・M の終わり、元の Add の決着、Hide 1 回、次の遷移の受理まで通った）。
  - 26 件は §6.4 と同じ、環境の要る test（計測 7 件・E2E 19 件）。
  - 7 件は `OneStarMaker.Tests.Editor.Build.ContentInstallTestOperationTests`（`AssertClean` で `Assets/OneStarMakerGenerated/BS3Tests` が在る）。1 回目の run の crash で fixture が残した folder（未追跡）が原因で、この変更の失敗ではない。folder を消して、その class だけを流し直した（run `4b54ebee`）: total 7 / passed 7、step passed・exit 0、自然終了。

### 6.6 未実行・未確認

- AC15 の T3（Editor の Play）は判定 C。`osm.scenes` の全管理集合の写しを Play の中で読む口の初回確認は動作確認で済んだ（§6.8）。
- 全 EditMode 回帰は流していない（全回帰ゲート）。
- AC25 は §6.7 のとおり、取り込みの後に通った。

### 6.8 動作確認（Phase B の後）

担当: 動作確認の実行担当（新しい session。B の会話を持たない）。対象 head `414395d6`（動作確認の時点の head。implementation head `38b760cc` との差と、取り直さない理由は §0 の票）。生の記録は PR #308 のコメント（2026-12-20）、原記録は同じ PC の `osm-s4v` worktree の `artifacts/ss4-operation-check/`（git 管理外。判定 C の evidence bundle には入れていない）。

- **AC15 の検証経路の操作・観測の口: 期待との差なし。** 環境: clean な `414395d6` の worktree、Unity 6000.6.9f1 の Editor（Pipeline CLI の eval）、Play の入口は既定（設定なしの route `Source`）、Build Settings の 0 番の `Title.unity` を開いて Play。DebugStudio の host（Release、`--listen`）を立て、`osm.scenes` は CLI の `send --command osm.scenes --payload "{}"` で読んだ。Play の開始から約 31 秒で `ReadTitleStart` が `titleStable`・`startButtonFound` とも真、`SendTitleStart` を 1 回送った（`sent: true`）。送ってから 8 秒、2 回目の読みで `success=true message=captured`、`InGameSession` が `Stable`（管理集合 19 件が全部 `Stable`。`OutGameScene`・`Title`・`HomeScene` は無い）、`history` は新しい順に `OutGameScene → InGameSession`・`Title → HomeScene`、`canGoBack: true`。1 回目の読み（送って約 2 秒）は `OutGameScene` が `Unloading`（`closing: true`）の 1 件だけだった。
- **Error の件数: 0。** probe の記録器（Play の直前に開始）は 12 件で全部 `Log`（Error・Exception・Assert 0）。Console の `LogEntries.GetCountsByType` は Play の後も Play の停止の後も error 0。
- **観測の口の結論。** 全管理集合の写し（全部の id と状態の JSON）は Play の中で DebugStudio の CLI から読める。判定 C は同じ経路で取れる。
- **実行担当の手順の誤りで成り立たなかった run 2 本（製品の観測ではない）。** 1 本目は Scene を何も開かずに Play に入り（新しい worktree）、Title が読み込まれず 120 秒で止めた。2 本目は driver の一致の条件が escape された JSON に当たらず、Title が `Stable` になった時点を記録できずに止めた。どちらも検証経路の手順（既定の起動の Scene、待ちの観測）を満たしていないので、手順を直して 3 本目を取った。判定 C の担当への注意: 新しい worktree では Play の前に `Assets/SampleGame/OutGame/Title/Title.unity` を開く。
- **未実施の条件:** なし。

### 6.9 独立レビュー 1 巡目の修正（B の差し戻し）

担当: Phase B の差し戻しの session（新しい session。前の B・動作確認・レビューの会話を持たない）。直したのは §8 の R1-B1・R1-B2 と、§6.2 の行数（§8 の R1-N1）だけ。§1〜§5 は変えていない。

- **R1-B1。** `Transitions/SceneTransitions.cs` の constructor で、`sceneResourceMap`（`ScriptableObject`）を `??` でなく `== null` で判定して `ArgumentNullException` を投げる形にした。
  - 検索: `git diff -U0 a64b9fe0..HEAD -- '*.cs'` の足した・変えた行（30 file）から `?.`・`??`・`is null`・`is not null`・`ReferenceEquals` を拾い、当てている式の型を宣言で確かめた。`UnityEngine.Object` に当たるのは上の 1 か所だけだった。
  - 対象外とした物（どれも `UnityEngine.Object` でない）: C# の interface（`ISceneInstance` の `From?.Identity`・`Find(..)?.IsAvailable`・`ToOutcome?.Instance?.IsAvailable`、`SceneBase` の `ISceneTransitions`、constructor の `IScenes`・`ILoadingDisplay`）、struct の nullable（`SceneEnd?`・`SceneAddOutcome?`）、plain な class（`SceneInstance` の `acted?.Sequence`、`SceneTransitionOptions` の `options ??`、`SceneTransition` の `ReferenceEquals(_current, transition)`）、`Exception`（`InnerException ??`・`Failure ??`・`failure?.GetType()`）、delegate（`OnShow?.Invoke` 等）、`System.Type` と `MethodBody`（IL の境界検査）。`is null`・`is not null` は 0 件。
- **R1-B2。** Show の段の catch の Canceled の枝を、呼び手の取消が立ち、かつ `_scenes.Closed` が立っていない時だけにした。閉鎖が立っていれば、Show が投げた場合も投げずに戻って直後の確かめで投げた場合も、次の catch で Show の失敗（`ClosedByDirector`）になる。呼び手の取消だけの経路は変えていない。
  - test: AC18 の名指しの test `Switch_DirectorClosedDuringShow_FailsAndHides` に、閉鎖 → 呼び手の取消 → Show の継続の順の場合を、取消で投げる表示と投げずに戻る表示の両方で足した（言明は AC18 と同じ: Failed・段 Show・`ClosedByDirector`・`FromRemoval` と `ToRequest` が null・Hide 1 回・進行の印が下りる）。継続が閉鎖の中で同期に走らないよう、`FakeLoadingDisplay` に `ShowObservesCancelAfterGate`（gate の待ちは ct を見ず、gate が開いた後に ct を見る。既定は false）を足した。AC3 の test は変えていない。修正の前の code では、足した 2 つの場合は Canceled になって赤になる（code の読み。修正の前の code では流していない）。
- **§6.2 の行数。** `SceneTransitions.cs` を修正の後の 425 行にした。
- **T1。** run の head は一時 commit `d04d6560`（この票を含む commit と製品・test の tree が同じ。違いは HANDOFF だけ）、clean な tree。filter は `OneStarMaker\.Tests\.SceneSystem\.(SceneTransitionsTests|SceneTransitionsBoundaryTests|ReadyFirstTransitionTests|SceneDirectorTransitionTests|SceneDirectorDebugSnapshotTests|SceneLegacyCompatTests|SceneOperationBoundaryTests|SceneTreeClosureTests)\.`（遷移の層の型か `FakeLoadingDisplay` を参照する test の class の全部）、`-WithGraphics`、`tools/Harness/watch-unity-run.ps1` 越し。run `4f2052c5`: step `passed`・exit 0、自然終了（forcedStop なし）、compile error 0。total 121 / passed 121 / failed 0 / skipped 0 / inconclusive 0（class ごとに 31・3・5・20・8・20・6・28）。AC3 と AC18 の名指しの test は Passed。所要 約 1 分 15 秒。起動の前に別の checkout の Unity Editor（Hub から起動した物）が動いていたので、終わるのを待ってから起動した。
- `contract-audit`: errors 0 / warnings 0。
- 全 EditMode 回帰は流していない（全回帰ゲート）。

## 7. Phase C

- 外部実装レビュー（owner が頼んだ。PR #308 のコメント）: 3 巡。最新の 3 巡目（2026-12-20 01:05Z、**読んだ head `38b760cc`**、base `a64b9fe0`）は **阻害の指摘なし**。読んだ head は implementation head と同じ。
  - 1 巡目（読んだ head `c0e189fc`）の P2（AC18・D-2）と 2 巡目（読んだ head `414395d6`）の P1（I5・AC3）は採用して直した（§6.7）。3 巡目は 2 巡目の P1 の解消を確かめた。
  - 3 巡目の非阻害 1: Show から戻った時に閉鎖と呼び手の取消が両方立っていれば、結果は `Canceled`・`ClosedByDirector` になり、Remove / Add は出ない。採否（進行役、2026-12-20）: 初めは不採用（両方が重なった時の優先は凍結条件に無いと読んだ）。**独立レビューの R1-B2（§8）で採用に改めた。** D-2 は「Show の途中で閉じたら Failed・`ClosedByDirector`」と凍結しており、閉鎖の後に呼び手が取り消す順でこれを破る。直し方は §0 の票（B）。
  - 3 巡目の非阻害 2: §6.8 の「implementation head と同じ」は今の head と合わない。採否: **採用**（§6.8 を「動作確認の時点の head」に直した。文書だけ）。

### 発見 C

- 対象: implementation head `38b760cc` の、base `a64b9fe0` からの完全 diff。引き継ぐ commit `852efd2f` で開始の照合を通した（HEAD 一致・clean、`38b760cc` は HEAD の祖先で差分は HANDOFF だけ、PR の状態ブロックと §0 の欄が一致）。Unity は流していない。担当: Anthropic の Claude Opus 5.5（新しい session。B・動作確認の会話を持たない。起草・実装と同じ系列の可能性があり、共通の盲点がありうる）。
- **阻害の指摘: なし。**
- 構造: §3 の責務マップと一致する。遷移の層は `Transitions/` の 3 file（`SceneTransitions.cs` 417 行で 500 行の内）、同じ asmdef、名前空間 `OneStarMaker.Runtime.SceneSystem.Transitions`。A・B の file の hunk は全部 §3 の行か §6.3 の B 適応に当たる（M5）。`SceneRequest.cs`・`SceneLifecycleManager.cs` は変わっていない（I6）。`SceneDirector.Loading.cs` は予想（減る）と違い約 30 行増えたが、D-7 の Hide の経路の分で、§3 の行の内。
- 機械検査（静的に読める物）: M2 0 件、M3 0 件、M6 は `TitleScene.cs:73`（handler の先頭で `CanStartSwitch` が false なら遷移を出さずに戻る）、M5 は上。M4 も見た: 新規・編集の `.cs` は全部 `#nullable enable` で始まり、`record` 0、`contract-audit` errors 0 / warnings 0。
- 受け入れ条件の test: §2.3 と §5.4 が名指す test は全部 head に在る。各 test の assert が §2.3 の観測を言明どおりに見ている事を読んだ（AC3 と AC18 の、投げずに戻る表示の場合を含む）。
- 誤った実装の patch: P1〜P29 は、誤りを入れる所への到達、限定 filter（§2.3 の名指し）、結果を見る assert の経路を head の code で読めた。P17 は、`SceneTransition.Result` の `UniTaskCompletionSource` が `TrySetResult` の中で継続を同期に走らせる事に頼る（`SwitchAfterArrival` の継続が印の解除の前に `Switch` を呼び、Rejected(Busy) になる）。P30 は、D の側の `Switch_DirectorClosedDuringRemove_FailsAtRemoveFrom` は patch の形に依らず赤になる（`Failure` が `ObjectDisposedException` でなくなる）。旧い側の `SwitchScene_DirectorClosedDuringRemove_ThrowsObjectDisposed` は、patch が `ObjectDisposedException` を `InnerException` に持つ `SceneReleaseFailedException` にする形だと、糖衣が `InnerException` を取り出すので赤にならない。その形でも旧い入口の戻り方は D-11 のとおりで、観測の穴ではない。どちらの形で赤になるかは **確かめられない**ので、判定 C の patch の run に残す（`SceneReleaseFailedException` の constructor は internal で、D の中で作る patch は AC1 の検査器にも当たる）。
- 外部実装レビューの修正 2 件（§6.7）: どちらも Show の await の直後、同じ try の中の確かめ（閉鎖、次に呼び手の ct）だけで、ct を見るのは引き返さない点の前に留まる。D-2・D-4・I2・I5 の意味と合否は変えていない。閉鎖と呼び手の取消が重なった時は Canceled・`ClosedByDirector` で、外部実装レビュー 3 巡目の非阻害 1 の不採用の記録どおり。
- 非阻害（後続スライスの入力・文書）:
  - C-1（文書の事実の誤り）: `05-scene.md:861`（§5.14 の「扱っていない経路」）は、AC25 の形の停止が「遷移の層を通しても再現した。修正は別の slice が持つ」と書く。SS-4a（`a64b9fe0`）の取り込みの後の T1（run `45f5ac43`）で AC25 の (a)・(b) は通っており、head の事実と合わない。凍結条件・常時契約の違反ではない。直すなら文書だけで、取り直しは要らない（`flow.md` の取り直し）。
  - C-2（SS-5 の A の境界の切り出し）: IL の検査器は `System.Type` の member のうち `GetType` だけを reflection として拾う。`Type.InvokeMember` のように `System.Type` の上で完結する呼び出しは拾わない。I1 は reflection を「`System.Reflection` の member、`Type.GetType`、`Activator`」と定めており、検査器はその定めのとおりで、製品の code もそれを使っていない。
  - C-3（SS-5）: 距離政策の候補の検査（R-3）が、糖衣（`SceneDirector.Transitions.cs`）と遷移の層（`SceneTransitions.cs`）に同じ文言で 2 つ在る。D-11 の決定（名前の R-3 は糖衣に残す）どおり。
  - C-4（既存。SS-5 の観測の寄せ先）: `SceneTransitionOptions.TelemetryTags` は受けるだけで span に載らない。base の `SwitchScene` も載せていなかった。
- 見られなかった範囲: diff の中で、§2.3 と §5.4 の名指しに入らない既存の test の書き直し（`SceneLegacyCompatTests`・`SceneDirectorTelemetryTests`・`SceneDirectorDebugSnapshotTests`・`SceneOperationBoundaryTests` の、§5.3 の表の行以外の hunk）、AC13 の (c) の合流者の結果、`05-scene.md` の diff のうち §5.3・§5.4・§5.6（§5.5、`osm.scenes` の履歴、`:318`・`:781`・`:859`・`:861` は読んだ）、Vfx の test 2 file の `using` の別名、`ARCHITECTURE.md` の 1 行。

### 判定 C

- **結論: GO（判定 C の補いの後）。** §2.8 の GO の条件（AC1〜AC28 の名指しの test が限定 run の XML に在って `Passed`、§5.2 の機械検査、§5.4 の patch ごとの赤、I6 の diff の点検、AC15 の T3）を全部満たす。1 回目の判定 C の時点では、P30 の名指しの 2 本のうち旧い側が `Passed` で §5.4 の patch ごとの赤を満たしておらず、M4 の `record` の検査に件数の記録が無かった（証拠の監査 1 巡目の A1-B1・A1-B2、§8）。下の「判定 C の補い」で P30 を当て直した run の 2 本とも赤と、M4 の件数つきの再検査を取って満たした。
- 対象: implementation head `24b95f18`、base `a64b9fe0`。引き継ぐ commit `af3e6890` で開始の照合を通した（HEAD 一致・clean、`24b95f18` は HEAD の祖先で差分は HANDOFF だけ、PR の状態ブロックの引き継ぐ commit・base / head が §0 と一致、PR の timeline に発見 C の記録の後の新着なし）。担当: Anthropic の Claude Opus 5.5（新しい session。実装・発見 C・独立レビューの会話を持たない。実装・発見 C と同じ系列の可能性があり、共通の盲点がありうる）。実行と判断を同じ session で行った。
- 検証用の checkout: `24b95f18` の detached worktree `D:/repositories/unity/osm-v/ss4-j`（clean。Library は `osm-s4v` の `unity/Library` を写してから起動した）。Unity 6000.6.9f1。Unity は 1 本ずつ動かし、各 run の前に全 checkout の `Unity.exe` を CIM で数えて 0 を確かめた。どの run も `-WithGraphics`、`tools/Harness/watch-unity-run.ps1` 越し、自然終了（forcedStop なし）、compile error 0。
- **限定 run（patch なし）:** filter は §2.3 の名指しの test の class の完全名（`SceneTransitionsTests`・`SceneTransitionsBoundaryTests`・`ReadyFirstTransitionTests`・`SceneDirectorTransitionTests`・`SceneLegacyCompatTests`・`SceneDirectorTelemetryTests`・`SceneDirectorDebugSnapshotTests`・`SampleGame.Tests.Scene.SceneFlowTests`）。run `3d8741f7`: step `passed`・exit 0、total 114 / passed 114 / failed 0 / skipped 0 / inconclusive 0、root `Passed`、所要 約 2 分 30 秒。§2.3 の名指しの test 58 件（AC1 の 3 件、AC12 の足した test、AC18 の `24b95f18` で足した場合を含む test、AC25 の (a)・(b) を含む）は全部 XML に在って `Passed`（名前で照合した）。AC12 の「残す test」（§5.3）と AC16 の `SceneDirectorDebugSnapshotTests.Capture_AfterSwitchFailsPastPointOfNoReturn_HistoryUnchanged` も class ごと走って `Passed`。
- **誤った実装の patch（§5.4）:** patch は §5.4 の言明から書き、1 つずつ製品の code にだけ当て、名指しの test の class を filter にして流し、run の後に tree を戻した（`git status` が clean）。P1〜P29 は名指しの test が全部、入れた誤りに由来する理由で赤になった（XML の message・stack で確かめた）。P30 は元の run で旧い側の名指しの test が `Passed` だったので、言明を変えずに patch を当て直して取り直し、2 本とも赤になった（下の表と「判定 C の補い」）。どの run も head `24b95f18`（patch を当てた tree）、step `failed`（test の失敗だけ）。

  | patch | AC | 名指しの test | run | 結果（名指しの test の message の要点） |
  |---|---|---|---|---|
  | P1 | AC5 | `Switch_AddToFails_KeepsHistory_AndHides` | `6e5893a0` | 赤。履歴の変化が None でなく Pushed |
  | P2 | AC3・AC4 | `Switch_CanceledWhileShowing_ChangesNothing_AndHides`、`Switch_ShowFails_ChangesNothing_AndHides` | `7a32fe2f` | 両方赤。Hide の回数 1 でなく 0 |
  | P3 | AC8 | `Overlapping_IsRejected_AndDoesNotAffectInFlight` | `723519ba` | 赤。2 回目が Rejected でなく Pending |
  | P4 | AC9 | `Busy_IsReleased_AfterFailureAndCancel` | `5b38741a` | 赤。取消の後に `IsBusy` が true |
  | P5 | AC1 | `SceneTransitionsBoundaryTests.TransitionLayer_ReferencesOnlyPublicSceneContract` | `1877840f` | 赤。`SceneDirector` の参照と internal の `ContainsScene`・`GetSceneState` を検査器が挙げた |
  | P6 | AC6 | `Switch_RemoveFromFails_DoesNotAdd_AndHides` | `5b38df58` | 赤。Failed でなく Completed |
  | P7 | AC7 | `Switch_HideFails_ReportsDisplayFailure` | `7b075694` | 赤。Failed でなく Completed |
  | P8 | AC11 | `GoBack_PopsOnlyOnCompletion` | `76e5658a` | 赤。失敗の GoBack の履歴の変化が None でなく Popped |
  | P9 | AC10 | `Switch_FromLeaving_IsRejected` | `82d684a0` | 赤。閉じ始めた from の Switch が Rejected でなく Pending |
  | P10 | AC13 | `SceneLegacyCompatTests.LegacyUnload_ReleaseFailure_HidesDisplay` | `372dd502` | 赤。解放の失敗の後の Hide が 1 でなく 0 |
  | P11 | AC12 | `SceneDirectorTransitionTests.SwitchScene_AddToFails_ThrowsOriginal` | `284eddbe` | 赤。元の例外（`B OnLoaded fault`）が投げられない |
  | P12 | AC16 | `Switch_EmitsTransitionSpan` | `daf1f9aa` | 赤。失敗の span の success が false でなく true |
  | P13 | AC1 | `SceneTransitionsBoundaryTests.TransitionLayer_ReferencesOnlyPublicSceneContract` | `2c5e5008` | 赤。`ClearHistory` の `System.Type.GetType` を reflection として挙げた |
  | P14 | AC20 | `Switch_FromReplacedDuringShow_RemovesOnlyCapturedInstance` | `c7d06eba` | 赤。2 世代目が残らない |
  | P15 | AC18 | `Switch_DirectorClosedDuringShow_FailsAndHides` | `49eaaaf6` | 赤。閉鎖の後も Show が止まったまま、120 frame の内に終わらない |
  | P16 | AC21 | `Result_CompoundFailures_KeepFirstStage` | `0848b1aa` | 赤。(a) の `FailedStage` が AddTo でなく Hide |
  | P17 | AC22 | `TransitionChain_TitleHomeShape_BothComplete` | `f4a9a693` | 赤。連鎖の 2 本目が Completed でなく Rejected |
  | P18 | AC23 | `History_ClearDuringGoBack_IsDiscarded`、`History_ClearDuringSwitch_IsDiscarded` | `b9ad6a25` | 両方赤。GoBack は空の履歴に Pop を当てて Completed でなく Failed、Switch は Discarded でなく Pushed |
  | P19 | AC7 | `Switch_HideFails_ReportsDisplayFailure` | `b6bf318b` | 赤。履歴の変化が Pushed でなく None |
  | P20 | AC13 | `SceneLegacyCompatTests.LegacyAdd_ShowFails_HidesOnce` | `aaaeb81e` | 赤。Show の失敗の後の Hide が 1 でなく 0 |
  | P21 | AC13 | `SceneLegacyCompatTests.LegacyUnload_ReleaseAndHideFail_ThrowsOriginal` | `91ceba1f` | 赤。投げられたのが元の解放の例外でなく Hide の例外 |
  | P22 | AC24 | `Switch_StreamByDistanceFrom_Throws` | `75d9c4c8` | 赤。`InvalidOperationException` が投げられない |
  | P23 | AC12 | `SceneDirectorTransitionTests.SwitchScene_AddToHookThrowsOce_ReturnsNormally` | `082e961f` | 赤。正常に戻らず `OperationCanceledException` |
  | P24 | AC26 | `Result_MultipleAwaiters_GetSameFixedValue` | `f504fdb9` | 赤。2 回目の await で `InvalidOperationException`（Already continuation registered） |
  | P25 | AC27 | `Switch_TargetAncestorFailsAfterTargetReady_FailsAtAddTo`、`SceneDirectorTransitionTests.SwitchScene_TargetAncestorFails_ThrowsAncestorFailure` | `aa0d865c` | 両方赤。祖先の Ready の前に遷移・糖衣が Pending でなく Succeeded |
  | P26 | AC12 | `SceneDirectorTransitionTests.SwitchScene_StreamByDistanceCandidate_RejectsFromAndTo` | `0b53aa5d` | 赤。ロードしていない候補の from で `InvalidOperationException` が投げられない |
  | P27 | AC13 | `SceneLegacyCompatTests.LegacyAdd_HideFails_HidesOnce` | `a95ff5db` | 赤。finally の 2 回目の Hide が投げた例外の log（`[Exception] InvalidOperationException: hide failure`）が LogAssert に当たった。この log を出すのは本体の失敗の後の Hide（`TryHideAfterBodyFailure`）だけで、patch が表示の印を残したので finally が Hide をもう 1 回呼んだ |
  | P28 | AC28 | `SampleGame.Tests.Scene.SceneFlowTests.CanStartSwitch_WhileBusy_IsFalse` | `5399febb` | 赤。busy でも true |
  | P29 | AC28 | `SampleGame.Tests.Scene.SceneFlowTests.CanStartSwitch_Leaving_IsFalse` | `b12cea05` | 赤。閉じ始めた self で true |
  | P30 | AC12 | `Switch_DirectorClosedDuringRemove_FailsAtRemoveFrom`、`SceneDirectorTransitionTests.SwitchScene_DirectorClosedDuringRemove_ThrowsObjectDisposed` | 元の run `3e71ce9e`、当て直した run `547bb92a` | 元の run: D の側だけ赤（`Failure` が `ObjectDisposedException` でなく `SceneReleaseFailedException`）、旧い側は `Passed`（元の patch は閉鎖の例外を `InnerException` に持つ `SceneReleaseFailedException` を作り、糖衣が `InnerException` を取り出して投げるので旧い入口から見えなかった）。§5.4 の赤を満たさない（A1-B1）。当て直した run: 2 本とも赤。どちらも `Expected: instance of <System.ObjectDisposedException> But was: <OneStarMaker.Runtime.SceneSystem.SceneReleaseFailedException>`（D の側は `SceneTransitionsTests.cs:439`、旧い側は `SceneDirectorTransitionTests.cs:465` の assert） |

- **機械検査（§5.2）:** M1 は限定 run で AC1 の 3 件と AC14 の `Procedure_ReferencesOnlyPublicSceneContract` が `Passed`。M2 0 件、M3 0 件（`git grep`）。M4: `a64b9fe0..24b95f18` で追加・変更した `.cs` 29 file は全部 `#nullable enable` で始まり、`record` 0（1 回目の出力は `exit=123` だけで件数が無かった（A1-B2）。補いの再検査で、対象 29 file・`record` の型宣言 0 件・`#nullable enable` の欠け 0 件を件数つきで出した。「判定 C の補い」）、`contract-audit` errors 0（exit 0）、`docs-audit` errors 0（exit 0。warnings 7 件はどれも検査 3 の「§7・§8 が埋まった HANDOFF の harvest の時期」の案内）。M5: A・B の file（`SceneDirector*.cs` 6 file・`SceneLifetime.cs`・`SceneBase.cs`。`SceneLifecycleManager.cs`・`SceneRequest.cs` は差分なし）の hunk は全部 §3 の行（履歴の field と entry の型の削除、D の生成と `Transitions`、`CanGoBack`・`SceneHistoryCount` の転送、閉鎖の `ClearHistory`、D-3 の遷移計画の削除、D-7 の Hide の経路、`osm.scenes` の履歴、`Transitions` の注入、糖衣の写し）か §6.3 の B 適応（`Loading.cs` の `BindInstance`、`Instances.cs`・`Unloading.cs`・`SceneLifetime.cs` の D-3 に伴う comment、file 割りの comment）に当たる。M6: `TitleScene.cs:73` の start-button の handler の先頭で `CanStartSwitch(Self, Transitions.IsBusy)` が false なら log して戻り、遷移を出す呼び出しはその後。
- **AC15 の T3（Editor の Play）:** §5 の検証経路と §6.8 の手順のとおり。Editor を `24b95f18` の worktree で開き、`Title.unity` を開いて Play、DebugStudio の host（Release、`--listen`）を立て、`osm.scenes` は CLI の `send --command osm.scenes --payload "{}"` で読んだ。Play の開始（02:21:31Z）から約 31 秒で `ReadTitleStart` が `titleStable`・`startButtonFound` とも真、`SendTitleStart` を 1 回送った。送ってから約 6 秒、2 回目の読みで `success=true message=captured`、管理集合 19 件が全部 `Stable`（`InGameSession` を含む）で、`OutGameScene`・`Title`・`HomeScene` は無い。`history` は新しい順に `OutGameScene → InGameSession`・`Title → HomeScene`、`canGoBack: true`。Error の件数 0: probe の記録器（Play の直前に開始）は 12 件で Error・Exception・Assert 0、Console の `LogEntries.GetCountsByType` は Play の前・Play の中・停止の後とも error 0。各待ちは 120 秒の内。Editor は Assets の Dirty 0・Scene の Dirty なしを確かめてから閉じ、閉じた後の `git status` は空。
- **動作確認の未実施:** なし（§6.8）。
- 所要: 限定 run 約 2.5 分、patch の run 30 本の step の合計 約 22 分、T3 約 2.5 分。
- 未実行・未確認: 全 EditMode 回帰は流していない（全回帰ゲート）。
- 証拠: evidence bundle と C' blind bundle を Artifact Storage の task `ss4-transition-contract` に `evidence stage` し、別 process の fetch で確かめた（§0）。巡ごとの経過は PR のコメント。

### 判定 C の補い

- 対象: 証拠の監査 1 巡目（§8）の阻害の指摘 A1-B1・A1-B2 に答える証拠だけ。head `24b95f18`、base `a64b9fe0`（変わらない）。引き継ぐ commit `2c97cc77` で開始の照合を通した（HEAD 一致・clean、§0 の implementation head と一致）。担当: Anthropic の Claude Opus 5.5（新しい session。実装・発見 C・独立レビュー・1 回目の判定 C の会話を持たない。実装・発見 C・1 回目の判定 C と同じ系列の可能性があり、共通の盲点がありうる）。実行と判断を同じ session で行った。他の run は取り直していない（head も入力も変わっていない）。
- **A1-B1（P30）への答え: 満たした。** patch を言明を変えずに書き直した。元の patch の追加行 `ex as SceneReleaseFailedException ?? new SceneReleaseFailedException(default, Array.Empty<ISceneInstance>(), ex)` の第 3 引数だけを `null` にした（同じ 1 hunk、同じ行。constructor の `firstFailure` は `Exception?` で null を許す（`SceneRequest.cs:370`））。撤去の await の例外を型に依らず `SceneReleaseFailedException` として扱い、閉鎖の `ObjectDisposedException` を解放の失敗に変える、という言明の行は変えておらず、変えたのは作る例外の `InnerException` に元の例外を残さない事だけである。検証用の checkout `D:/repositories/unity/osm-v/ss4-j` を `24b95f18` の detached にし（clean）、起動の前に全 checkout の `Unity.exe` を CIM で数えて 0、書き直した patch を製品の code にだけ当て、元の P30 と同じ限定 filter（`SceneTransitionsTests`・`SceneDirectorTransitionTests` の 2 class）で `tools/Harness/watch-unity-run.ps1 -WithGraphics` 越しに 1 run 流した。run `547bb92a`: 自然終了（forcedStop なし、`Exiting with code 2 (Failed). One or more tests failed.`）、compile error 0、step `failed`・exit 1（`failure` は test の失敗の 2 行と Unity の終了コード 2 の行）、total 51 / passed 49 / failed 2、root `Failed(Child)`。Failed は名指しの 2 本だけで、message はどちらも `Expected: instance of <System.ObjectDisposedException> But was: <OneStarMaker.Runtime.SceneSystem.SceneReleaseFailedException>`、stack は各 test の例外の型の assert（`SceneTransitionsTests.cs:439`、`SceneDirectorTransitionTests.cs:465`）。入れた誤り（閉鎖を解放の失敗に変え、inner を残さない）に由来する。run の後に tree を戻し、`git status` が clean。
- **A1-B2（M4）への答え: 満たした。** `git diff --name-only --diff-filter=ACMR a64b9fe0..24b95f18 -- 'unity/*.cs'` の 29 file を、`24b95f18` の blob で検査した（`scripts/m4_recheck.py`）。`record` の型宣言（`record`・`record class`・`record struct`、修飾子つきを含む）は 0 件（厳しい正規表現・緩い正規表現・`git grep -E` の 3 通りとも 0。同じ正規表現が合成した 4 行の宣言を 4 件拾う陽性対照つき）。`#nullable enable` で始まらない file は 0。出力は file ごとの行と合計を持つ（`checks/m4-recheck.txt`、exit 0）。
- 新しい evidence bundle（補い）: Artifact Storage の task `ss4-transition-contract` に `evidence stage`（locality local、16 file。元の patch・書き直した patch・変えた hunk の diff、run の XML・log・`step.json`・見張りの summary・launcher・runner の標準出力、当てた diff、M4 の出力、script）。別 process の fetch で status passed・file 数一致・results.xml を読めた。packageSha256 `9d4d86c407cc880109345785a980a776d7edf545bcb46b27e5a4315873f4a2a1`。取得案内は主の checkout の `artifacts/handoff-guides/ss4-transition-contract/judge-c-supplement-24b95f18.md`（git 管理外）。1 回目の bundle は書き換えていない。
- 所要: run の step 約 1 分。

### 全回帰ゲート

- **結果: 通過（既知の失敗 1 件を受容）。** 担当: Anthropic の Claude Opus 5.5（新しい session。実装・レビュー・判定 C・証拠の監査の session ではない）。引き継ぐ commit `72a0e1be` で開始の照合を通した（`72a0e1be` と `24b95f18` の差分は HANDOFF だけ）。
- 流した head: `24b95f18`（判定 C の detached worktree `osm-v/ss4-j`、HEAD 一致・clean）。起動の前に全 checkout の `Unity.exe` を CIM で数え、別の checkout の run（11:51 開始）が終わるのを待ってから起動した。別の session の Unity の run が 11:56:11〜11:57:19 の約 1 分だけ重なった（落ちた時刻には動いていない）。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <空の新しい directory>`（`-Filter` なし。step の `filter` は空、`withGraphics` は真）。
- step: `status=failed`・`exitCode=1`。`failure` は「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」の 3 行。Unity は自然終了（見張りの `forcedStop` 偽、停止なし、stall-note なし）。終了コード 2 の run の `unity.log` に `Exiting with code 2 (Failed). One or more tests failed.` が在り、crash の記録は無い（test の失敗による通常の終了）。compile error 0。
- XML: total 4562 / passed 4504 / failed 1 / skipped 57（inconclusive 0）、root `Failed(Child)`。
- 落ちた test: `OneStarMaker.Tests.Editor.Build.AttachedAssetDirectoryIntegrationTests.AttachedObject_IsResolvedWithFullFallback_FromTheBuiltDirectoryOnly`（79 秒）。message は「Unhandled log message: '[Error] Shader error in 'Universal Render Pipeline/Lit': Compilation failed (other error) 'out of memory during compilation' at line 515 (on dx11)」（Pass `MotionVectors` の fragment）。assert の失敗ではない。
- **受容（`flow.md` の「既知の失敗の受容」の 4 条件）:**
  1. SS-4 の受け入れ条件・常時契約の不成立ではない。Build の content の directory の test で、shader の compiler の資源の不足の Error を `LogAssert` が拾った物。
  2. base との照合: base 相当の SS-4a の全回帰ゲート（`7474a93f`、XML 4509 / 4452 / 0 / 57、root Passed）では同じ test が実行されて Passed だった（73.6 秒。その run の bundle を fetch し、XML の leaf で確かめた。この test は Player の target が無い時に `Assert.Ignore` するので、skip でない事も見た。test の file は `7474a93f` から `24b95f18` まで変わっていない）。SS-4 の差分（`git diff --name-only a64b9fe0 24b95f18`、42 file）に Build・shader・content・asmdef・`ProjectSettings`・`Packages` の file は無い。同じ signature（URP Lit の shader の compile の `out of memory`、dx11）は S4-3d-2 の判定の Player の build を伴う case Y14 で別の code で出て、取り直しでは出なかった（`35-declared-play-path.md` の S4-3d-2 の実測の行）。同じ原因で悪化したとは言えない。
  3. 単独では通る: 同じ head・同じ条件（`-WithGraphics`）でこの class だけを流した run（filter `OneStarMaker.Tests.Editor.Build.AttachedAssetDirectoryIntegrationTests`、他の Unity なし）は 1 / 1 Passed（26 秒）、`unity.log` に `out of memory` の行は 0 件。この run は XML の完成の後に既知の終了 stall で見張りが止めた（`stopConfirmed`・`runnerExitedAfterStop` 真、stall-note あり）。受容の判断の補助の観測で、成功の証拠にはしない。順序・共有状態への SS-4 の影響の疑い: 失敗は shader の compile の memory の不足で、SS-4 の変更（SceneSystem の遷移の code と、fake を使う SceneSystem の test）はこの test の build・shader の compile の経路にも共用の asset・cache にも触れない。疑いは残らないと判断し、全件は流し直さない。
  4. 既知の課題: Issue #314（Build を伴う EditMode の test で URP Lit の shader の compile が out of memory で落ちる事がある。不定、原因未調査）を作って結んだ。
- 所要: 全件の run 約 51 分（step 3,050 秒、XML 2,997 秒）。class の run 約 4 分。
- 証拠: 全件の run と class の run の生の結果（XML・log・`step.json`・見張りの summary・launcher・runner の標準出力、class の run の stall-note）を Artifact Storage の task `ss4-transition-contract` に `evidence stage`（locality local、14 file）し、別 process の fetch で status passed・file 数一致・XML を読めた。取得案内は主の checkout の `artifacts/handoff-guides/ss4-transition-contract/gate-full-24b95f18.md`（git 管理外）。判定 C の bundle・C' の bundle には入れていない。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 完了（1 巡目 `38b760cc` で阻害 2 件、B の修正の後の 2 巡目 `24b95f18` で解消・阻害なし）、証拠の監査 完了（1 巡目 `24b95f18` で阻害 2 件、判定 C の補いの後の 2 巡目で PASS）
- 独立レビュー 1 巡目（読んだ head `38b760cc`）: 担当は OpenAI Codex（`gpt-5.6-luna`、effort high、`codex exec`、read-only、新しい session）で、Phase A〜C に関与していない別系列。blind の入力は進行役が固定 commit から作った packet だけ: 凍結版 `1d8fcac9` の HANDOFF、`38b760cc` の HANDOFF の §6（§6.7 の外部実装レビューの所見の 2 項目を進行役が除いた。§6.7 の見出しは残した）、`a64b9fe0..38b760cc` の完全 diff（HANDOFF を除く）、`38b760cc` の `unity/Assets/OneStarMaker`・SampleGame の `.cs`・`.asmdef`・`05-scene.md`・`AGENTS.md`、B の T1 の生の結果 4 run、規則の文書。発見 C・外部実装レビューの所見と PR は渡していない。静的レビューで test は流していない。packet の入力は主の checkout の `artifacts/ss4-cprime-blind-src/`（git 管理外）に保存した。
  - **R1-B1（阻害）** AGENTS.md の偽 null の契約: `Transitions/SceneTransitions.cs:44` が `SceneResourceMap`（`ScriptableObject`）を `??` で判定する。破棄された map を拒否できない。採否（進行役）: **採用**。新しい code が常時契約の名指しの形（`??`）をそのまま使っており、blocker の基準の常時契約違反に当たる。B で `== null` にし、diff の全体を同じ形で検索して直す。
  - **R1-B2（阻害）** D-2・AC18: Show の段の catch が `when (ct.IsCancellationRequested)` を先に当てるので、Show の途中で Director が閉じ、その継続が走る前に呼び手も取り消すと、結果は Canceled（`ClosedByDirector` は真）になり、D-2 の「Show の途中で閉じたら Failed・`ClosedByDirector`」にならない。Show が投げずに戻った後の確かめ（閉鎖を先に `ThrowIfCancellationRequested`）でも、同じ catch の filter で Canceled になる。AC18 の test は閉鎖だけの場合しか見ない。採否（進行役）: **採用**。凍結した D-2 を破る具体的な順序（閉鎖 → 呼び手の取消 → Show の継続）が在り、呼び手の ct が閉鎖に結ばれた形なら普通に起きる。I5（何も変えない）はどちらでも守られるが、結果の状態が凍結した値と違う。B で閉鎖を呼び手の取消より優先し、AC18 の test に両方が立つ場合を足す。外部実装レビュー 3 巡目の非阻害 1（§7）はこれと同じ順を指していた。
  - R1-N1（非阻害）§6.8 の head と、§6.2 の `SceneTransitions.cs` の行数（412、実物は 417）が implementation head と合わない。採否: **採用（文書だけ）**。§6.8 は `852efd2f` で直してあった（packet の §6 は `38b760cc` の物）。§6.2 は B の修正で直す。動作確認の再利用の理由は §0 の票に書いてある。
  - 確かめた事（担当の報告の要約）: 遷移の層・糖衣・注入・SampleGame の配線の通常の経路、`#nullable enable`・`record`・`Task.Delay`/`Thread.Sleep`・Editor の依存・asmdef に違反なし、T1 の生の結果（`45f5ac43` 1747/1699/33/15/0、`4b54ebee` 7/7、`81c78f71` 31/31、`ss4-b-t1-4` の native crash）が §6 と合う。
  - 見られなかった範囲: test の実行、動作確認の生の記録、判定 C の T3、`a3e78700` の生の結果（packet に入れていない）。
  - 独立性: 別系列（OpenAI）。
- 独立レビュー 2 巡目（読んだ head `24b95f18`）: **阻害の指摘なし。R1-B1・R1-B2 とも解消。** 担当は OpenAI Codex（`gpt-5.6-luna`、effort high、`codex exec`、read-only、新しい session）。入力は 1 巡目の packet（凍結した計画、完全 diff `a64b9fe0..38b760cc`、規則）に、修正差分 `38b760cc..24b95f18`（HANDOFF を除く）、`24b95f18` の §6（1 巡目と同じく外部実装レビューの所見の 2 項目を除いた）、修正の後の T1 の生の結果（run `4f2052c5`）、`24b95f18` の `unity/Assets/OneStarMaker` を足した物と、自分の 1 巡目の指摘への決定記録だけ。修正差分だけを読み、全 diff の初見には戻っていない。
  - 確かめた事（担当の報告の要約）: R1-B1 は `SceneTransitions.cs:46` が `== null`、1 巡目の完全 diff の追加行に、破棄されうる `UnityEngine.Object` への `?.`・`??`・`ReferenceEquals` 等の漏れは無い（§6.9 と一致）。R1-B2 は `SceneTransitions.cs:220` の filter で閉鎖が勝ち、足した test（`SceneTransitionsTests.cs:498-518`）は閉鎖 → 呼び手の取消の順を両方の表示で作り、直す前の code なら Canceled で赤になる。逆の順はコードの経路で確かめた（test が直接作るのは閉鎖 → 取消の順だけ）。AC3 は変わらず Passed。T1 の生の結果（121/121、step passed・exit 0、自然終了）は §6.9 と合う。
  - 見られなかった範囲: test の実行、全回帰、packet の外。
  - 独立性: 別系列（OpenAI）。
- 証拠の監査 1 巡目（読んだ head `24b95f18`）: **阻害の指摘 2 件**。担当は OpenAI Codex（`gpt-5.6-luna`、effort high、`codex exec`、read-only、独立レビューとは別の新しい session）で、実装にも判定にも関わっていない別系列。入力は判定 C が stage した C' blind bundle と evidence bundle（進行役が `artifacts.ps1 fetch` で packageSha256 を照合して取得し、加工せずに packet に置いた）、`24b95f18` の `unity/Assets/OneStarMaker`・SampleGame の `.cs`・`.asmdef`・`AGENTS.md`・`tools/Harness/README.md`、規則の文書、指示書。
  - **A1-B1（阻害）** P30 の名指しの test 2 本のうち `SceneDirectorTransitionTests.SwitchScene_DirectorClosedDuringRemove_ThrowsObjectDisposed` が Passed（§2.8 の「patch ごとに名指しの test が赤」に反する）。採否（進行役）: **採用**。1 回目の判定 C の票に進行役が書いた「D の側が赤なら満たす」は判定定義を緩める読みだったので撤回し、元の例外を inner に残さない形で P30 を当て直す（§0 の票）。
  - **A1-B2（阻害）** M4 の `record` の検査の出力が `exit=123` だけで、0 件の記録が無い。採否: **採用**。件数を明示した再検査を取る。
  - 確かめた事（担当の報告の要約）: 限定 run は `24b95f18`・`-WithGraphics`・step passed・exit 0・自然終了、114 件全部 Passed で名指しの 58 件が全部在る。P1〜P30 は全部 `24b95f18` に製品の code だけを変える patch で、P1〜P29 は名指しの test が全部 Failed（複数を名指す P2・P18・P25 も全部）。M2・M3・M5・M6 は期待どおり。T3 は手順・観測とも §5 の検証経路を満たす。
  - 見られなかった範囲: test の再実行、PR、git、packet の外。
- 証拠の監査 2 巡目（読んだ head `24b95f18`）: **PASS。A1-B1・A1-B2 とも解消、阻害の指摘なし。** 担当は OpenAI Codex（`gpt-5.6-luna`、effort high、`codex exec`、read-only、新しい session）。入力は 1 巡目の packet に、判定 C の補いの bundle（fetch で packageSha256 を照合、加工なし）と、自分の 1 巡目の指摘への決定記録だけを足した物。1 巡目に確かめた範囲には戻っていない。
  - 確かめた事（担当の報告の要約）: 書き直した P30 は元の patch から `SceneReleaseFailedException` の第 3 引数（`ex` → `null`）だけが違い、製品の 1 file・1 hunk で test を変えていない。run `547bb92a` は同じ head・同じ filter・`-WithGraphics`・compile error 0・自然終了で、名指しの 2 本が両方とも `Expected: ObjectDisposedException / But was: SceneReleaseFailedException` で Failed（Unity の終了コード 2 は test の失敗による通常の終了）。M4 は対象 29 file（完全 diff の C# 30 件から削除の `SceneTransitionPlan.cs` を除いた数と一致、修正差分の 3 file を含む）で `record` 0 件・`#nullable enable` の欠け 0 件、正の対照 4/4。
  - A2-N1（非阻害）P30 の当て直しの run の見張りの summary が `xmlCompletedAt=null`（`xmlComplete=true`、XML・`step.json` は在る）。採否（進行役）: **不採用（記録だけ）**。凍結条件は完了時刻を求めず、XML・step・自然終了で合否が読める。
- 判定 C と証拠の監査の所見の突き合わせ（進行役、2026-12-20）: 1 回目の判定 C は P30 を「遷移の層の側が赤なら満たす」で GO と読んだ。この読みは進行役が発見 C の注記から判定 C の票に書いた物で、凍結した §2.8 を緩めていた。証拠の監査 1 巡目がこれを阻害（A1-B1）として拾い、言明を変えない当て直しで名指しの 2 本とも赤になった（判定 C の補い、§7）。M4 の `record` の出力の欠け（A1-B2）も補いで埋まった。他の項目（限定 run、P1〜P29、M2・M3・M5・M6、T3）は両者の読みが一致した。製品の code は 1 回目の判定 C から変わっていない（`24b95f18`）。教訓: 判定の読みを担当の票に書き込む時は、凍結した判定定義の文言を引いて、緩めていないかを確かめる。

## 9. Phase D

- マージの判断: owner の指示（2026-12-20T01:08Z、進行役の session の会話）「全部通ったら Phase D を進める。harvest、HANDOFF の削除、PR 本文の結果の要約と状態ブロックの更新、PR の Ready 化、develop へのマージ（owner がこの指示で承認済み）、マージ後の後始末までをやる」。進行役の読み: 発見 C（阻害なし）、独立レビュー（2 巡目で阻害なし）、判定 C（GO、補いを含む）、証拠の監査（2 巡目で PASS）、外部実装レビュー（3 巡目で阻害なし）のどれにも未解決の阻害の指摘が無く、全回帰ゲートが最終の head で通過し（既知の失敗の受容 1 件、Issue #314）、保存・引渡し確認が済んだので、指示の条件を満たす。非阻害の指摘の採否は担当が決めた（§7・§8）。owner の価値判断が要る事柄には当たらなかった。
- 保存・引渡し確認（`review-evidence.md` の「Phase D の保存・引渡し確認」、進行役、2026-12-20）: 採用した Evidence は 4 つで、どれも Artifact Storage の task `ss4-transition-contract` に stage 済み（locality `local`）: 判定 C の evidence bundle、判定 C の補いの evidence bundle、C' blind bundle、全回帰ゲートの run の生の結果。取得案内は主の checkout の `artifacts/handoff-guides/ss4-transition-contract/`（git 管理外）の `judge-c-evidence-24b95f18.md`・`judge-c-supplement-24b95f18.md`・`cprime-blind-24b95f18.md`・`gate-full-24b95f18.md`。受け取り側の確認: 進行役（送信した担当とは別の session）が 4 つとも取得案内の reference と packageSha256 で `fetch` し、status passed（manifest と全 entry の照合）で、中身を読めた（前の 3 つは証拠の監査の packet に使った。全回帰ゲートの bundle は 15 file、全件の run の XML 4562 / 4504 / 1 / 57 と単独の run の XML 1 / 1 / 0 / 0 を読めた）。独立レビューの packet（進行役が固定 commit から作った）の入力は C' blind bundle に全部入っており、証拠の監査の packet は上の bundle と tracked の commit から再生できるので、別に保存しない。C' の担当（Codex）の最終メッセージ 4 本の原文は PR #308 のコメント（issuecomment-7880241539）に保存した。未保存の採用 Evidence は無い。`evidence schedule status`（非仮想化の pwsh）は `passed`（job の前回の run は 2026-12-20 03:00 JST、次は 2026-12-21 03:00 JST）。
- harvest（次の commit）: `05-scene.md` §5.5 の閉鎖（呼び手の取消と重なっても閉鎖が勝つ、表示が投げずに戻っても同じ）、§5.14 の「確かめていること」（遷移の層の test と PR #308）、§5.14 の「扱っていない経路」の AC25 の行（SS-4a の取り込みで通った。発見 C の C-1）。`SCENE_SYSTEM_PROGRAM.md` の §0 の票、§9 の SS-4 の完了と残る入力（§2.6 の後続の行の行き先。解放の失敗が Update の活性化を止める不具合は owner の指示（2026-12-20、会話）で PR #311 へ）、§9 の SS-5 へ移す入力、§10 の 4 の決定（D-6）、§13 の完了条件 4。harvest は文書だけを変えるので、全回帰を流し直さない（`flow.md` の「通過の後に head が変わった時」）。
- 効果の測定（`flow.md`）は PR の本文に書く。
