# Scene の旧い入口を消す（program の「次の作業」の 7）

## 0. メタデータ

- type: `slice`
- status: `C`（revision 2、A3 凍結済み。判定 C は GO、証拠の監査は阻害 0 件。全回帰ゲートは通過。Phase D）
- branch: `claude/scene-old-entry-removal`（PR の base は `develop`）
- implementation base commit: `34ef2a58da1f6779855a7e8af08aca5cabcb4dbe`
- implementation head commit: `c1bebb16f01e91efbb6ef68dc8f01667aabb5565`
- A3 凍結記録: 2026-12-26、owner が「コメント来てblocker無し 念のため確認してその後凍結しよ」と指示。対象は revision 1、承認の時の Draft PR head `27c401c8d722ca5bddcc76c6bdda853184a12ece`。[その head への review](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/357#pullrequestreview-6513652346)は、凍結を妨げる追加の指摘なし。主担当が、CI の 24 件の成功と、`develop` が計画の base から動いていない事を確かめて凍結した。「起動で変わる 7 つ」（§2 の D4）を含む
- A3 凍結記録（revision 2）: 2026-12-27、owner が「足して進めて」と指示。対象は、旧い入口を呼んでいた test の言明の許す形（§5.2）に「観測の警告の受け手の例外」を 1 つ足す事だけ。承認の時の Draft PR head は `62476da321db44e59e1670ae2130279ed3cbf871`。ほかの決定・受け入れ条件・patch の言明・code は変えない。A2 の再レビューは行わない。設計も製品の動作も変えず、`Add` のこの動作は消す前の code の run で確かめてあり、当てはまるのは名指しの 2 件だけだからである
- risk: `high`（公開 API の削除、`SceneBase` と `ISceneFactory` の引数の変更、起動処理の変更）
- owner: root
- created: 2026-12-26
- expires: 2027-01-31
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`（§5.5・§5.12・§5.14）、`04-app-startup.md`、`28-telemetry-contract-v3.md`、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md)（§9 の「次の作業」の 7、SS-5 の「SS-4 から移送した入力」の 1 と 5、§10 の 4）
- Phase A の固定入力: この凍結の記録を含む commit の HANDOFF（SHA は PR の状態ブロック）。Git 外の補助 file・期待値・照合 script は無い
- evidence bundle: 判定 C の原記録を `evidence stage` でローカルに固定し、別の process の `fetch` で全 file の一致を確かめた（locality は `local`、task は `scene-old-entry-removal`）。取得案内は、判定を行った PC の利用者領域の `OneStarMaker/handoff-guides/scene-old-entry-removal/judge-c/guide.json`。結論と所見は入れていない
- evidence bundle（判定 C の取り直し）: 取り直した限定 run・検索・test の member ごとの差分・機械検査・`D` の原記録。固定の方法・locality・task は上と同じで、`fetch` で全 file の一致を確かめた。取得案内は同じ領域の `judge-c-2/guide.json`。patch の run と AC9・AC10 の原記録は写しておらず、上の bundle を参照する
- evidence bundle（判定 C の AC6 の判定し直し）: §6 の表ごとの test の差分、表との対応、機械検査、比較の script、消す前の code の run（`b1r-before-removal`）の原記録。固定の方法・locality・task は上と同じで、`fetch` で全 file の一致を確かめた。取得案内は同じ領域の `judge-c-3/guide.json`
- 証拠の監査の blind bundle: `evidence stage` でローカルに固定し、`fetch` で全 file の一致を確かめた。凍結した計画（Phase A snapshot）、所見を除いた Phase B の結果、base と head の file、完全な差分、判定 C と同じ原記録を含む。取得案内は同じ領域の `evidence-audit/guide.json`
- 証拠の監査の 2 巡目の blind bundle: 計画の revision 2、所見を除いた実装の結果、1 巡目の指摘への決定、修正差分、再利用の表、取り直した証拠を含む。固定の方法・locality・task は上と同じで、`fetch` で全 file の一致を確かめた。取得案内は同じ領域の `evidence-audit-2/guide.json`
- 引継ぎ票:
  - 次の Phase・役割: Phase D（進行役）。
  - 次の作業: harvest してこの文書を削除し、CI を確かめてマージし、後始末する。
  - 停止規則: 終了 stall は Harness README の停止規則に従う。受容できない失敗が在れば通過にせず、原因を調べて B へ戻す。
  - owner の指示（2026-12-27）: 「問題なければPhaseDやってマージして後始末して」。

## 1. 目的と対象外

- 目的: Scene を出し入れする入口を `IScenes` と `ISceneTransitions` の 1 組だけにする。同じ操作に、戻り方の違う 2 つの入口が在る状態と、旧い入口のためだけに Director が持つ状態を無くす。アプリの起動の成否と失敗の見え方、新しい入口の寿命の契約は変えない。
- 利用者: OSM で Scene を出し入れするゲーム開発者。Scene System を変更する担当（人と AI）。
- 対象外:
  - 寿命の契約の変更、中核（`Kernel/`）への置き換え（K2c。program の判定 8）。
  - `SceneDirector` を責務で分ける事（SS-5）。このスライスは消すだけで、残った code を動かさない。
  - O9 の直し（program の「次の作業」の 5）。
  - 合流の観測を新しい入口へ足す事（§2 の D6）。
  - `ISceneQuery` の整理。
- 現況（base `3e4334aa` で読んで確かめた。Unity の test と Build は流していない）:
  - 旧い入口は `ISceneController`（`AddScene`・`UnloadScene`・`SwitchScene`・`GoBack`・`ClearHistory`）と `ISceneOperations`（`BeginAdd`・`BeginUnload`・`Closed`）。同じ個体の規則の上で、戻り方だけを今までと同じに写す。
  - 製品の呼び手は 8 か所: `AbstractApplicationInitializer.cs` の Add 5・Unload 2（582・597・675・732・739・767・1088 行）と、Editor の検証 probe `SampleGameUnitPlayProbe.cs:489`。SampleGame の Scene は全部、新しい入口を使っている。
  - `ISceneController` は `SceneBase` の constructor と `ISceneFactory.CreateSceneClass` の引数に在り、SampleGame の Scene の class 18 と `GameSceneFactory` がそれを素通しするだけで使っていない。
  - **compile で見つからない呼び手が 4 つ在る。** 検証の道具が、名前の文字列で呼ぶ: `tools/s43a-local-origin.ps1:88`、`tools/s43b2-lan-cross-machine.ps1:490`、`tools/s43d-base-selection.ps1:105`（`GetMethod("AddScene")`）、`tools/Harness/s94a-streaming-stats.ps1:358`（`director.UnloadScene("Title")`）。`tools/Harness/tests/ScenarioDriver.Tests.ps1:603` は 1 つ目の文字列で偽の eval を見分ける。
  - test の呼び出しは 35 file の約 430 行（`.名前(` の形の検索。遷移の層の同じ名前の呼び出しを少し含む）。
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
- **D3. `ISceneLifetime` と `SceneLifetimeEnd` を消し、`ISceneInstance` は `WhenEnded` だけを持つ。** 旧い 3 値は `BeginAdd`・`BeginUnload` のための写しで、解放の失敗を表せない。内部で経路の既定の理由を渡している `Fix(SceneLifetimeEnd)` は `Fix(SceneEndReason)` に変える（`Removed` → `Removed`、`CancelCleanedUp` → `Withdrawn`、`DirectorClosed` → `DirectorClosed`）。test 用の `GetCurrentLifetime` は消し、test は `GetCurrentInstance` を使う。今の規則は変えない: 先に決めた理由が勝つ。ただし `DirectorClosed` だけは、先に決めた理由にも勝つ。
- **D4. 起動処理は internal の `StartupSceneRequests`（`Bootstrap/`）を通し、今の旧い入口と同じ結果と、同じ戻る時点に写す。** 新しい入口をそのまま待つと、次の 3 つが壊れる。
  - 元の例外が消える。`SceneNotReadyException` は元の例外を `End.Failure` に持ち、message にも `InnerException` にも出さない。必須の子が親や兄弟の失敗で閉じた時は `ParentRemoved` になり、`End.Failure` も空である（`FailedLoadCleanup.cs:123-133`）。
  - 祖先の Ready を待たない。
  - 片付けより先に戻る。要求は個体の終わりで決着し、祖先と群の片付けはその後に続く。起動処理は失敗の直後に directory を閉じるので（`AbstractApplicationInitializer.cs:782`）、片付けと重なる。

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

**Remove の相手は、名前ではなく、起動が自分で出した個体である。** 写しの `Add` は、正常に戻る時にその要求の個体（`ISceneInstance`）を返す。Player の 2 つの初回 Scene の段（動作確認・遊べる）は、それを `StartupProgress` に持つ。撤去は、動作確認の `unload-player-first-scene` の段（739 行）と起動の失敗の後始末（760〜775 行）の両方が、持っている個体の `Remove` を写しで待つ。

- **`StartupProgress` から取り出して（空にして）から待つ。** 待った後に空にすると、動作確認の段が外し終えた後に directory の close が失敗した時、後始末が終わった個体の `Remove` をもう一度待ち、すぐに正常に戻って、失敗の receipt に「初回 Scene を外した」が 2 回載る。
- 後始末の `IsSceneLoaded` の条件は消す。持っていなければ外さず、directory の close に任せる。`CloseContentDirectoryAsync` は、受付を止めた後に、台帳に残った Scene を unload し、Scene が持つ資産も返す。ただし、その Scene の撤去の hook は呼ばれない。
- 返した個体は、もう終わっている事がある（途中で外された時、hook が自分で取消の例外を投げた時）。終わった個体の `Remove` は、部分木の結果で決着するので、分けて扱わない。
- 名前で引き直すと、同名で作り直された別の世代を拾う。個体を持てば、B（次の世代）に触れない事を写しの規則として書かなくて済む。

写しは、相手がどの段に居ても、`Remove` の結果（部分木の結果）が決まるまで待つ。返した個体は Ready に達したか、もう終わっているので、「Ready の前」の段は相手にならない。今と待ち方か結果が変わるのは次の 5 つで、**変わる 7** である。

| 呼んだ時の相手 | 今の `UnloadScene(name)` | 写し |
|---|---|---|
| (a) Ready の公開の最中（`Add` の続きの中で、同期に外す。動作確認の fixture が待たずに戻る時に当たる）。その間に別の要求が撤去を予約した時も同じ | 予約をして戻る | 公開の後の撤去の終わりまで待つ |
| (c) 祖先の撤去が閉じ、まだ所有を取っていない（`ClosedByAncestor`） | 戻る | 祖先の撤去が外し終えるまで待つ |
| (d) 撤去を開始済み（状態が `PreUnloading` 以降） | 戻る | その撤去の終わりまで待つ |
| (e) 解放の失敗（`ReleaseFailed`）で終わり、台帳に隔離されている | 戻る | 部分木の結果が確定済みなら、その呼び出しで元の例外を受ける。個体だけが終わり、部分木の結果が未確定なら、確定まで待ってから受ける |
| (g) 個体は正常に外れて、台帳に居ない | 戻る | 部分木の結果が確定済みなら、その呼び出しで決着する。未確定なら、確定まで待つ。どちらも、部分木の子の解放が失敗して隔離されていれば子の元の例外を受け、無ければ正常に戻る |

（(b) と (f) は欠番。名前で引いた別の世代にだけ起きる場面だった。）撤去の所有を取った後の ViewOut の間は、状態がまだ `Stable` なので (d) に入らず、今も合流して待つ。ただし、今は個体の終わりで戻り、写しは部分木の結果が確定するまで待つ。その後に部分木の解放が失敗すれば、今は正常に戻り、写しは元の例外を受ける（(g) と同じ差）。

**個体の終わりと、部分木の結果の確定は、別の時点である。** 結果が確定するのは、その個体と部分木を外す撤去の相が終わった時で（`IsSubtreeResultSettled` が `_phaseHeld` を見る）、相の印は、同じ束で外す Scene の全部が済んでから下りる。だから (e)・(g) の「未確定」は、解放の失敗が無くても 2 つの場面で起きる。(i) `Removed` の通知の中と `WhenEnded` の続き。台帳からは消えているが、同じ呼び出しの中で通知から戻るまで決着しない。(ii) 祖先の撤去の束で先に終わった時。束のほかの Scene の片付けが済むまで、続けて待つ。待ちに時間切れは無い。今の撤去の hook の待ちと同じである。後始末も同じ規則なので、撤去と directory の close が重なる今の隙間（(d) を後始末が待たない）は無くなる。後始末では、解放の失敗は今と同じく log に出して残りへ進む。

| Remove の結果 | 起動処理へ返す物 | 今との差 |
|---|---|---|
| 正常に終わった・個体が無い | 正常 | 無し |
| 解放の失敗（`SceneReleaseFailedException`） | 中の元の例外を投げ直す | (e)・(g) と、所有を取った後の撤去への合流だけ **変わる 7** |
| 閉鎖 | Add の閉鎖の行と同じ | Add と同じ |

- **起動で変わる 7 つ（owner に見せる）。**
  1. 起動の途中で利用者の code が祖先を外した時、今は祖先の状態で「正常」「`InvalidOperationException`」「取消」の 3 通りに分かれる。`InvalidOperationException` に揃える。Scene が出ていないのに起動の成功と記録しない側を選ぶ。
  2. 初回 Scene の名前の誤りの例外の型が `InvalidOperationException` から `ArgumentException` になる。起動の失敗である事と、名前が log に出る事は同じ。
  3. 終了の途中で起動処理が戻った時、起動の失敗として扱わない。Player でも、どの段でも、例外の型にも依らない（D5）。今は、Editor の取消の例外と、Editor の UICommon の段だけがそうである。
  4. 起動の Scene の失敗で、元の例外の log が 1 行増える。新しい入口が個体ごとに 1 回 log するため。起動処理の行（`AfterSceneLoad failed at stage`）は変えない。
  5. 起動が求めた Scene が既に Active だが Ready の前の時、今は待たずに戻る（`Loading.cs:91-110`）。Ready まで待ち、その失敗も起動の失敗にする。親が先に出した子を、開いている Scene の登録が重ねて求める時に当たる。
  6. 別の要求が出した祖先が失敗して起動の Scene も閉じた時、今は正常か `InvalidOperationException` に分かれる。祖先の元の例外にする。
  7. Player が初回 Scene を外す時（動作確認の段と、起動の失敗の後始末）、別の要求がその Scene の撤去を予約・開始済みなら、今は待たずに次の段（directory の close）へ進む。撤去の終わりまで待つ（D4 の表の (a)(c)(d)）。既に外れた直後でも、一緒に外す Scene の片付けが残っていれば、それも待つ（(g)）。その Scene か子の解放が失敗していれば、今は正常に進むが、動作確認の段では、その元の例外を起動の失敗にする（(e)(g)）。後始末では log に出して残りへ進む。今は、外せていない Scene を「外した」と receipt に書く事が在る（動作確認の段の (a)(c)(d)(e) と、後始末の (a)(c)。後始末の (d)(e)(g) は `UnloadScene` を呼ばず、receipt にも書かない）。書かない側を選ぶ。もう 1 つ、外す相手が名前から個体に変わる。動作確認の fixture が初回 Scene を外して同名で作り直した時と、初回 Scene の段より前に別の Scene の親子として既に出ていて起動が失敗した時は、今はその名前の Scene を撤去の手順で外すが、directory の close が unload する（撤去の hook は呼ばれない）。今の SampleGame の fixture（`PlayerContentSmoke`）は、Scene を出し入れしない。
- **D5. 起動の token は要求に渡さず、終了の途中かどうかの判定だけに使う。** token を取消すのは `ReleaseAll` だけで、同じ同期の処理の中で Director も閉じる（`AbstractApplicationInitializer.cs:1152`・`1176`）。要求も `Remove` もこの閉鎖の中で同期に決着するので、決着だけを待つと、`ReleaseAll` の途中で起動の失敗の後始末（directory の close、失敗の receipt、`Application.Quit(1)`）が走る。次の 3 つで防ぐ。守るのは「後始末・通知・二重の解放が 0 回」であって、写しが戻る時点ではない。
  - **終了の途中かどうかの判定は 1 つにする。** PR #359 が `BootstrapSourcePolicy.IsStartupCancellation` を置き、`InitializeAfterSceneLoad` の catch（549 行）が使っている。今の規則は、Player では token が取消済みでも常に「失敗」、Editor では取消の例外か、UICommon の段で token が取消済みなら「終了」である。これを「**token が取消済みなら、構成・段・例外の型に依らず終了。token が生きていれば、Editor の取消の例外だけが終了**」に変え、段の引数を消す。token を取消すのは `ReleaseAll` だけなので、終了の途中かどうかは段にも構成にも依らない。2 つの規則を並べると、Player を閉じた時の扱いが、閉じた段で変わる。
    - #359 の受け入れ条件の「Player ファイル必須構成では、取消済みでも失敗処理と失敗通知を選ぶ既存方針を確認する」は、この決定で置き換える。#359 は 2026-12-26 にマージ済みで、その HANDOFF は削除されているので、置き換えの記録はここに置く。同じスライスで `BootstrapSourcePolicyTests.RequiredPlayerUiCommonCancellationKeepsFailureRoute` の期待を変え、名前も直す（AC6 の例外）。#359 のほかの 3 件（旧い起動の遅れた失敗が次の Play を壊さない、生きている token の失敗は失敗のまま）は変えない。
    - 終了と判定した時は、段の名前と例外の型を 1 行の情報の log に出す。取消の例外に限らず抜けるので、黙って捨てると、終了と重なった本当の失敗を後から読めない。起動の span は、今の Editor の終了と同じ扱いのままにする。
    - 動作確認用の Player を途中で閉じた時は receipt が書かれず、照合する道具は receipt の欠けとして失敗にする。
  - **起動の失敗の後始末は、段が 1 つ終わるたびに token を見て、取消済みなら残りをせずに抜ける。** 段は「初回 Scene の撤去 → directory の close → 派生への通知（`RunStartupFailureHooksAsync`）→ `ReleaseAll`」の順である。閉鎖は 3 つの待ちのどこでも起きうるので、撤去の後と `ReleaseAll` の前だけを見ると、close を待つ間に閉じた時に失敗の通知が走る。通知の段は中でも見る: 派生の後始末（`OnAfterSceneLoadInitializationFailed`）は、`BootstrapSubsystemRegistration(this)` を呼べば同期に `ReleaseAll` を走らせられるので、`RunStartupFailureHooksAsync` に token を渡し、派生の後始末の後、Player への失敗の通知の直前にも見る（引数は末尾に既定値つきで足し、今の 3 件の test の呼び出しを変えない）。閉鎖の `Remove` は例外で終わるので、段が正常に終わっても例外で終わっても見る。取消済みなら、撤去と close の例外は log しない（閉鎖が作る例外である）。派生の後始末の例外は、取消済みでも今と同じく log する（派生の code の欠陥である）。取消されていない失敗は今と同じで、log に出して次の段へ進み、元の起動の例外を保つ。この順と打ち切りと失敗の境界は、`RunStartupFailureHooksAsync` と同じ形の internal static の method（4 つの段・token・log を引数で受ける）に置き、実物の Director の閉鎖と組んで test する。
  - `ReleaseAll` の前でも同じ判定で抜けるのは、token を取消したのが外側の `ReleaseAll` で、`SceneDirector.Dispose` の途中に居るからである。ここでもう一度呼ぶと、Director が閉じ終わる前に `AssetManagement` を解放する。外側が残りを全部解放するので、漏れない。見る token は、起動の始めに捕まえた物（`ct`）である。`_cts` を読み直すと、次の Play の token を見て、その Play の物を解放する。同じ理由で、directory の close の段は、待った後に `ct` が取消済みなら `_contentDirectorySession` などの field に触れない（次の Play の値かもしれない）。
- **D6. 観測の段の名前は変えない。書き手が無くなる段は、無くなると文書に書く。** `SceneLoad` の `AlreadyActive`・`Joined` と `SceneUnload` の `NotManaged`・`Joined` は旧い入口だけが書いていて、SampleGame の動作では今も起動の経路でしか出ない。DebugStudio の読み手は、過去の記録を読むために残す。`SceneUnload` のメモリの警告も、旧い Unload だけが出している（新しい `Remove` は `notify: false`）。Scene は全部新しい入口で外しているので、無くなるのは動作確認用の Player の 1 回だけで、文書に書いて終える。合流は、PR #344（マージ済み）が足した要求ごとの `SceneRequest` の行（Verbose。個体の連番を持つ）で読める。
- **D7. `SceneLoadPhase.Completed` は新しい入口でも出す。** 今これを出すのは旧い Add の後処理だけなので、消すと `SceneAddOptions.Progress` の利用者に完了が届かないまま、値だけが残る。意味は「個体が Ready に達した」ではなく「この要求が Ready で決着した」とする。個体を作った要求が Ready で決着した時だけ、Ready の公開の後に、その要求の `Progress` へ 1 回出す。作った要求だけが先に取り下げられ、合流した要求が Ready になった時は、どちらにも出さない（取り下げた要求に完了は届けない。合流した要求の `Progress` は、今もどの段も受けない）。この 2 つを `SceneAddOptions.Progress` の XML comment に書く。出す所は生成の失敗を拾う try の外に置く（中に置くと、`Report` の例外で Ready の Scene が回収される）。`Report` が投げたら 1 回 log し、個体と要求の結果は変えない。
- **D8. 無くなる機能:** 単独の Add・Unload に付ける表示（`loadingDisplay`）、`afterOnLoadedTask`、`telemetryTags`、群の締切の後の取消を無視する token の規則。使っている製品の code は 0。表示つきで出すのは `Transitions.Switch(null, to)` でできる。残りは、呼び手が `await` の後に書く。もう 1 つ、**初期化の途中（Unity のロードの後、Ready の前）の `UnloadScene` は、その場で撤去を始める。`Remove` は印を付け、Ready の後に外す。** 新しい入口の決まった契約なので変えない。起動処理が外すのは、`Add` が返した個体だけなので、当たらない（D4）。
- **D9. 要求の種類で分かれていた 2 つの判定を 1 つにする。** `HasUnsettledNewRequest` は `HasUnsettledRequest` と同じになる（`Loading.cs:1062`。失敗を根の失敗として log するか）。`HasNewRequest` は「外部の要求が在る」の意味で残す（自動で作られた祖先は要求を持たないので、常に true には畳めない）。個体の終わり方は変わらない。
- **D10. 名前だけが旧い 2 つは、消さずに改名する。** `LegacyOwnsTelemetry` は `SuppressLoadTelemetry`、`GenerationStop.LegacyFailure` は `Failure` にする。
- **D11. 診断の「保留中の撤去」は、`Remove` が Ready の後へ遅らせた物も含める。** 今の写し（`SceneDirector.DebugSnapshot.cs:51`）は、この場面を旧い Unload の時だけ出す。旧い入口を消すと見えなくなるので、`RemovalMarked` か `RemoveAfterReady` のどちらかが立ち、撤去がまだ始まっていなければ出す（`RemoveAfterReady` は、祖先の撤去に引き取られた時に下ろされない）。

### 進める最低条件

- 不変条件:
  - **I1. 起動の失敗が、成功や別の失敗に見えない。** 崩しうる経路: 新しい入口の例外への包み（`SceneRequest.Resolve`）、群の回収が必須の子の元の失敗を落とす事、片付けより先に戻る事、閉鎖の中の同期の決着、`InitializeAfterSceneLoad` の終了の判定（終了と読めば、後始末も通知もしない）、起動の失敗の後始末の Unload の失敗、編集中の Scene の複製の取り込みの失敗（取消の時だけ複製を外さない分岐）。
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
| AC5 | ロードの途中で token の取消と Director の閉鎖が続けて起きると `OperationCanceledException`、閉鎖だけなら `ObjectDisposedException` を受ける。Ready の後に撤去の終わりを待つ間の閉鎖も、正常ではなく同じ例外になる。戻る時点は問わない（閉鎖の呼び出しの中で戻ってもよい）。終了の判定は、token が取消済みなら Player・Editor とも、取消の例外でも別の例外でも「終了」、token が生きていれば、Player の取消の例外は「失敗」、Editor の取消の例外は「終了」、別の例外はどちらも「失敗」と答える。後始末の途中の閉鎖の後は、残りの段が全部 0 回である: `Remove` を待つ間（`Remove` は例外で終わる）なら directory の close・派生への通知・`ReleaseAll` の再入、close を待つ間なら通知と再入、派生の後始末の中なら Player への失敗の通知と再入、Player への通知を待つ間なら再入。token が生きていて派生の後始末だけが投げた時は、今と同じく log して Player へ通知する。閉鎖が無ければ `ReleaseAll` は後始末の後に 1 回で、`Remove` が解放の失敗で終わっても同じである。不合格例: Player の UICommon の段だけ「失敗」と答える | I1 | 同上と、判定の method の test（`BootstrapSourcePolicyTests`） |
| AC6 | 旧い入口を呼ばない test は、言明を変えずに通る。許す例外は 3 つ: `Ended` → `WhenEnded` の読み替え、終了の判定の `RequiredPlayerUiCommonCancellationKeepsFailureRoute`（D5。期待と名前を変える）、`SceneTelemetryAssemblyBoundaryTests` の許可表から、消えた method と使われなくなった組立の行を消す事。旧い入口を呼んでいた test で変えた言明は、全件が §5.2 の形のどれかに当たり、表で示す | I2 | 限定 run と、test の差分の表 |
| AC7 | 消した test の 1 件ごとに、同じ保証を守る test の名前か、守る対象が消えた理由が在る（§5.2 の表）。移した test は規則ごとにまとめ、その規則を壊した実装で名指しの test が赤になる（§5.3） | I3 | §5.2 の表と patch の run |
| AC8 | `Progress` を渡した `Add` で、`Completed` が Ready の後に 1 回届く。`Report` が投げても要求は Ready で決着し、個体は `IsAvailable` のままで、撤去の通知は 0 回。Ready で決着しない要求には 0 回。個体を作った要求 A と合流した要求 B に別々の `Progress` を渡し、A だけを締切の前に取り下げると、B は Ready になり、`Completed` は A・B とも 0 回。取り下げが無ければ A に 1 回、B に 0 回 | I2 | 既存の `SceneDirectorMiscTests` の進捗の test の移行と、3 件の追加（§5.3） |
| AC9 | Editor の directory の Play が初回 Scene `Title` まで進み、編集中の Scene を重ねる経路で道具からの `Add` が `Title` と `HpGauge` を出す | S1・S2 | `tools/s43a-local-origin.ps1`（E 系列）の原記録 |
| AC10 | 動作確認用の Player が 6 段を全部記録して exit 0、遊べる Player が初回 Scene の印を log に出す | S2 | `PlayerKindEndToEndTests` の `BuildSmoke`・`LaunchSmoke`・`BuildPlayable`・`LaunchPlayable` |
| AC11 | 現況を述べる文書と、利用者に出る例外の文・XML comment が、消した後の姿を述べる。対象は `unity/Assets/Docs/Architecture/`・`unity/Assets/README.md`・`tools/DebugStudio/src/DebugStudio.Cli/README.md` の名前の検索の全件、`unity/Assets/OneStarMaker/Scripts/` と `unity/Assets/SampleGame/` の comment の名前の検索の全件（公開の型の例と説明の `SceneContext.cs:18`・`ISceneQuery.cs:10`・`SceneBase.cs:286`・`SceneLoadProgress.cs`・`LoadType.cs:10` を含む）、例外の文の `SceneTransitions.cs:463`。残る `RemoveScene` と、telemetry の span の名前の例は対象外で、理由を付けて残す | S1 | 検索の出力（残した行と理由を列挙）と `docs-audit` |
| AC12 | 祖先の引き継ぎが起きる取り下げで、`SceneLoad` の行は要求ごとに 1 本のままである。前の世代の解放の失敗で止まった次の世代の `WhenEnded.Failure` は、今と同じ object である | I2 | 1 件ずつの追加（消す前の code で通る事を先に確かめる） |
| AC13 | Ready の後へ遅らせた `Remove` が、診断の「保留中の撤去」に出る | I2 | `SceneDirectorDebugSnapshotTests` に 1 件 |
| AC14 | 起動の写しの `Add` は、正常に戻る時にその要求の個体を返す。写しの `Remove` は、渡された個体の `Remove` の結果が決まるまで戻らない。D4 の表の (a)・(c)・(d) では、撤去が終わるまで戻らず、戻った時に個体は台帳に居ない。(e) では解放の元の例外の object を受ける: 先行する `Remove` が決着済みなら呼び出しの中で決着し、個体だけが終わって子の解放が残っていれば、その確定まで戻らない。(g) では、部分木の結果が確定済みなら呼び出しの中で、未確定なら確定の後に決着し、子の解放が失敗していれば子の元の例外の object を受け、部分木ごと正常に外れていれば正常に戻る。`Removed` の通知の中で呼ぶと、通知の間は決着せず、撤去の相が終わった後に決着する（失敗の在る時と無い時の両方）。不合格例: (a) で、`Add` の続きの中から呼ぶと予約だけして戻る | I1・I2 | `StartupSceneRequestsTests` |

- ここでは答えない問いと所有: 中核へ置き換えるか（program の判定 8）。Director の分割（SS-5）。O9（program の「次の作業」の 5。PR #353 で済み）。
- スライス分割の判断: **分けない。** 契機（独立した変更理由の混在）は、起動処理の移行・test の移行・削除の 3 つに在る。分けると、起動と test を移しただけの中間の版にも全回帰と owner の判断が要り、その版には消すまで価値が無い。代わりに commit を §4 の順に分け、消す前の Director の上で移した test が通る事を途中の確認にする。
- 判定定義: AC1〜AC14 が全部満たされれば GO。1 つでも欠ければ NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: asmdef の参照を足さない。`SceneState` の 14 値と順を変えない。状態変更は `SceneLifecycleManager` が持つ。公開面に `ZLogger*` を出さない。Unity 側で `record` を使わない。編集する `.cs` の先頭に `#nullable enable`。破棄されうる `UnityEngine.Object` は `== null` で判定する。test で `Task.Delay`・`Thread.Sleep` を使わない。path は `tools/path-budget.json` に従う。
- 未決事項: なし

## 3. 責務マップ

行数は初稿の base `9cb1ec8a`（`3e4334aa` までの差は、起動処理 +10 行、`TreeClosure` +6 行、ほかは数行）。増分は見込み。

| file | 責務と変える理由 | 所有・寿命・依存 | 行数 → 増分 |
|---|---|---|---|
| `Bootstrap/StartupSceneRequests.cs`（新設、internal static） | 起動の Scene の要求の結果を、起動の成否と元の失敗へ写す。起動の失敗の見え方を変える時だけ変わる | 状態なし。`SceneDirector`（internal の待ちを含む）と結果の型に依る。Unity の API を呼ばない | 0 → 約 130 |
| `Bootstrap/AbstractApplicationInitializer.cs` | 起動の段の順。7 か所の呼び出しを上へ移し、初回 Scene の個体を持つ。終了の判定は `BootstrapSourcePolicy` を使い、失敗の後始末の段の順と打ち切りを 1 つの method に置く（D5） | 変えない | 1,565 → 約 +25 |
| `Bootstrap/BootstrapSourcePolicy.cs` | 終了の判定の規則を 1 つにする（D5） | 状態なし | 172 → ±3 |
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

- 初回 Scene の個体を持つ所: `StartupProgress`（起動ごとに 1 つ）。取り出して空にする順と、後始末が持っていない時に外さない事と、close の段が取消の後に field へ触れない事は、発見 C が差分で確かめる（起動の callback の中の配線で、写しの test には出ない）。
- 行数の警報: `Loading`・`Instances`・`Unloading`・`TreeClosure`・`AbstractApplicationInitializer` は 500 行を超えているが、全部減るか増えない。分割は SS-5 が持つ。
- `StartupSceneRequests` を initializer の外に置く理由: initializer は Unity の起動 callback に縛られ、実物の Director だけで test できない。変わる理由も、段の順とは別である。Framework の公開 API にはしない（起動以外の呼び手は `SceneRequest` をそのまま読めばよい）。

## 4. 実装計画

- **B を始める条件: 揃っている。** 同じ file を変える PR #344（寿命と要求の観測）と PR #359（資産のロードの寿命。起動の終了の判定）は、2026-12-26 に `develop` へ入った。#344 は、旧い Add の写しには観測を足していない（要求の観測は `SceneRequest` の中に在り、新旧の入口に共通）。残る PR #354（`ReleaseAll` の取消）は同じ file の別の箇所なので待たない。#354 の差分は `Cancel()` を try で囲むだけで、取消と閉鎖が同じ同期の処理に在る前提（D5）は変わらない。
- 順序（commit の単位。1〜3 の終わりで、触った test の限定 run を通す）:
  1. `StartupSceneRequests` とその test。**この時だけ、旧い `AddScene`・`UnloadScene` と写しを同じ場面・同じ失敗で並べ、例外の object・戻る時点・残った Scene を比べる test を置く**（消した後には書けない）。撤去の場面には、D4 の表の (a)・(c)・(d) と、(e)・(g) のそれぞれの確定済みと未確定と、祖先が所有する撤去への合流を含める。(g) は、子の解放の失敗が在る時と無い時を分ける。(a)・(c)・(d) は、残る Scene が最後に同じで、戻る時点だけが違う。(e) と、子の解放が失敗した (g) は、旧が正常に戻り、新が元の例外を返す。失敗の無い (g) は、結果が同じで、未確定の時の戻る時点だけが違う。差はどれも「変わる 7」である。差は D4 の「変わる」の行だけである事を確かめ、結果を §6 に残す。4 で、期待値を固定した test に変える。起動処理と probe を移す。
  2. 道具の eval の文字列を移す。`GetMethod("Add")` は 1 つに決まる。`Remove` は引数違いが 2 つ在るので、`GetMethod` ではなく直接の呼び出しにする。
  3. test を新しい入口へ移す（旧い入口はまだ在る）。§5.2 の「移す」を書き直し、「消す」を消す。始めに D11 を入れ、`HasPendingUnload`（test 用）も診断と同じ条件で読む。新しい `Remove` は、Ready に達した必須の子の保留を `RemoveAfterReady` で持つので、先に入れないと、その保留を見る test（`SceneDirectorFailedLoadCleanupTests` の `ChildA`）が通らない。AC13 もここで足す。**4 の変更が要る test はここで移さない**（下の 4）。
  4. 旧い入口・`ISceneController` の引数・旧い 3 値・旧い入口だけの状態を消す。D7 を入れ、進捗の test（`SceneDirectorMiscTests.AddScene_Progress_ReportsAllPhases`）の移行と AC8 の 3 件を同じ commit に含める。`Completed` を出すのは 3 の時点では旧い Add の後処理だけなので、先に移すと 4 件目の言明が落ち、先に D7 を入れると旧い Add で 2 回出る。同じ理由で、IL の許可表の行、constructor の引数を渡す test と偽の `ISceneController`、1 で並べた test の固定も 4 で直す。
  5. 文書（05・04・28・README・program の §9 と §10）。
- Phase B から Phase A へ差し戻す条件: 新しい入口の契約の test の言明を、AC6 の例外のほかに変えないと通らない。1 の並べた test で、「変わる」の行に無い差が出た。旧い入口だけが守っていて、新しい入口には無い寿命の保証が見つかった。`Add` が返す個体を持つ形で、AC14 の場面が書けない。公開 API を足す必要が出た。
- 対象外を維持する方法: 残る method の移動・改名・分割をしない（`Legacy` が付く名前を除く）。

## 5. テストとレビュー計画

- 単体テスト: `StartupSceneRequestsTests`（`Tests/Scene`。偽の factory が在る所）。AC2〜AC5・AC14。AC5 の終了の判定は `Tests/Bootstrap` の `BootstrapSourcePolicyTests`。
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

PR の一次レビュー（2026-12-26、`8176af56` を対象にした全文の静的レビュー）の 3 点は、`develop`（`3e4334aa`）を取り込んだ code と、候補の配線（`f8a3b026`）で確かめて、全部採用した。

| 指摘 | 採否 |
|---|---|
| 1. 起動の撤去は、名前ではなく、起動が出した個体を外す | 採用。D4・D8・AC14・「変わる 7」・P18。(b)・(f)・P15 と、後始末の `IsSceneLoaded` の条件が消えた。指摘から変えた所が 2 つ在る。(i) 指摘の「持っていれば `Remove` を待つ」だけだと、close の失敗の時に receipt へ「外した」が 2 回載るので、取り出してから待つ。(ii) 指摘は残る場面を「Ready の公開の最中に予約された一瞬」だけとしたが、予約が無くても、`Add` の続きの中で同期に外せば当たるので、(a) として残した |
| 2. 終了の判定が PR #359 と逆 | 採用。D5・AC5・AC6・P20。#359 は指摘の後にマージされ、逆の規則が code と test に入っていた。判定はその method の規則を変えて 1 つにし、始める条件に #359 を足す案は不要になった |
| 3. AC5 の「閉鎖の呼び出しの中では戻らない」を外す | 採用。D5・AC5・P4。候補の配線の `ApplyEnded` は、個体の終わりと同じ呼び出しで `Build` を完了するので、残すと置き換えの候補が満たせない。守る 0 回は、判定・後始末の途中・再入の 3 つで保つ。program の K2c への入力に、`StartupSceneRequestsTests` を候補の配線でも流す事を足した |

同じ時に、`develop` の取り込みで古くなった行番号・開始の条件・test の件数を直し、#344・#353 が足した test の行き先と、書き直しの形を 1 つ（撤去の解放の失敗の型）足した。

この採否で D4・D5 を書き直したので、変えた所だけを、この計画に関与していない別の文脈が再確認した（起草と同じ系列で `独立性制約あり`。入力の sha256 `2001d99216f526afcc76d113b85096ac2d2e2ce5af382865be9df2b688755a29`）。P1 は 0 件、P2 3 件、P3 6 件で、code で確かめて全部採用した。

| 指摘 | 採否 |
|---|---|
| P2: 後始末の途中の閉鎖で、close と通知を止める判定が test できる所に無く、赤になる patch も無い | 採用。段ごとに見る 1 つの method にした（D5・AC5・P21）。途中で抜ける形になったので、P14 の言明も直した |
| P2: 個体は正常に外れ、子の解放だけが失敗した場面が、表と「変わる 7」に無い | 採用。D4 の (g)・AC14・§4 の 1 |
| P2: 生きている token の Player の取消を「終了」と読む誤りに、赤になる test が無い | 採用。P22 |
| P3: close の後に次の Play の field を消しうる | 採用。D5 |
| P3: 祖先が所有する撤去への合流も結果が変わる、返した個体は Ready とは限らない、receipt の誤記は後始末では (a)(c) だけ、(e) の未確定の作り方 | 採用。D4・「変わる 7」・§5.3 |

（最後の行は 4 件をまとめた。）

PR の review（2026-12-26、`ce312ae7` を対象にした静的レビュー）の 3 件は、code で確かめて全部採用した。確かめる中で、主担当が同じ種類の漏れを 3 つ見つけて直した。

| 指摘 | 採否 |
|---|---|
| (g) で即時に失敗を受けるのは、部分木の結果が確定済みの時だけ | 採用。D4・AC14・P19。主担当の追加: 確定の遅れは解放の失敗が無くても起きるので、(g) を「正常に外れた個体」の全部へ広げ、祖先が所有する撤去への合流の待ちも直した |
| 派生の後始末と Player への失敗の通知の間で、終了を見ていない | 採用。D5・AC5・P23 |
| 進捗の test を移す手順 3 が、D7 を入れる手順 4 より先に在る | 採用。§4 の 3 と 4。主担当の追加: 必須の子の保留を見る test も D11 より先に移すと通らないので、D11 を手順 3 の始めへ移した |

もう 1 つ、上の再確認で足した P19 の作り方の文に誤りが在った（「直接 `Remove` しても未確定を作れない」。終わりの通知の中では作れる）ので直した。続く review（`27c401c8`）は、3 件の解消を確認し、追加の阻害なしで終わった。責務の配置と寿命の契約は変えていないので、A2 はやり直さない。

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

呼び出しを置き換えるだけでは通らない、または言明が空になる形は次の 10 に限られる（最後の 1 つは revision 2 で足した）。B はこの規則で直し、直した言明を AC6 の表に載せる。

| 形 | 直し方 |
|---|---|
| 失敗した要求の例外の型 | `SceneNotReadyException` を受け、`End.Failure` を元の例外と比べる。`Message` に Scene の名前が在る事だけを見る言明は、新しい例外の文でも通ってしまうので使わない |
| 撤去の解放の失敗の例外の型 | `SceneReleaseFailedException` を受け、中の元の例外を比べる |
| 失敗した要求の log | 元の例外が 1 回 log される。`LogAssert.Expect` を足す |
| `Remove` された `Add` | 正常に戻らず `SceneNotReadyException`（理由 `Removed`）になる |
| 取り下げた `Add` | 取消の時に決着し、片付けを待たない。「もう居ない」を見る前に `WhenEnded` を待つ |
| ロード中の `Remove` | すぐには戻らない。gate を開ける前に待つと止まる。gate の後で待つ |
| Ready の後に遅れて始まる撤去 | `Add` の決着は撤去より先。撤去を待ってから「もう居ない」を見る |
| `SceneLoad` の行 | 要求の決着の後に書かれうる。行が出た事を待ってから読む |
| 書き手の無くなる段（D6） | その言明を消す。ロード中の 2 回目の `Remove` の段は `AlreadyDeferred` ではなく `Deferred` |
| 観測の警告の受け手の例外（revision 2） | 警告の受け手が投げた例外は、呼び手へ届かず、log に 1 回出る。要求の結果（Ready、または hook の元の例外）は変わらない。`LogAssert.Expect` を足し、要求の結果を見る。`SceneLoad` の行が出ない事は同じ。撤去はメモリの警告を出さない（D6）ので、警告の回数は 1 回で、`SceneUnload` の行は出る。当たるのは `SceneDirectorTelemetryTests` の `MemoryAlertFailure_PreventsLoadAndUnloadRecords` と `RunBodyFailureClockCase` の 2 件だけ |

形の外で、場面から作り直す物:

- `SceneDirectorFailedLoadCleanupTests` の `Recover_FailedPreUnload`・`Recover_FailedUnityUnload`・`Recover_FailedAfterUnload`: 初期化の途中の撤去を前提にしていて、そのままでは止まる（D8）。親の下に置き、親を `Remove` して始める。
- `SceneTreeClosureTests.LineageOnlyAdmission`: 受理だけの状態を表示の gate で作っている。別の止め方が要る。
- `SceneDirectorTelemetryTests` の表示の 7 件、`SceneFailureReclaimTests.LegacyNecessaryChildAdd_*` の 2 件、`SceneRemovalFailureTests.CleanupFaults_LegacyUnload_ReturnsNormally`、`SceneRemovedLoadFailureTests` の旧い Unload の場合、`SceneDirectorAddSceneTests.AddScene_AfterOnLoadedTask_IsExecuted`: 対象が消えるので消す。
- `SceneRequestTelemetryTests` の旧い `AddScene` の 2 か所（既に Active の時に行を作らない、未定義の名前で 1 行書く）: 旧い入口だけの場面なので、その部分だけを消す。同じ test の `Add` の側の言明は残す。
- `TitleStartReadinessTests` の偽の `ISceneController`: 引数ごと消す（D2）。

`develop` の取り込み（PR #345）で足した行:

| file | 直した所 |
|---|---|
| `SceneLoadPeriodTests.ClassifiesEveryClosingRoute` | `await director.AddScene("StableRoute", null, CancellationToken.None)` を `await director.Add("StableRoute")` にした。言明は変えていない。旧い呼び出しはこの 1 か所だけだった |

手直しが要る件数の見積り（全件中。PR #344・#353 が足した test を含む）: Telemetry 18/26、RequestTelemetry 2/9、Cancellation 9/9、FailedLoadCleanup 11/13、FailureReclaim 16/32、ContentLoader 5/14、TreeClosure 4/28、ほかは各 file 0〜2。

### 5.3 誤った実装の patch

名指しの test は下の名前で B が作る。名前を変えない移した test は、元の名前のまま §5.2 の置き場所へ入れる。patch の file は判定 C の担当が言明から書く。class の略: 起動 = `StartupSceneRequestsTests`、寿命 = `SceneRequestLifetimeTests`、閉鎖 = `SceneDirectorCloseTests`、進捗 = `SceneDirectorMiscTests`。

| patch | 言明 | AC | 赤になる test（括弧は場面） |
|---|---|---|---|
| P1 | 起動の写しが、元の例外ではなく `SceneNotReadyException` を投げる | AC2 | 起動 `Add_HookThrows_ReturnsOriginalException` |
| P2 | 起動の写しが、`ParentRemoved` の時に、自分の `Failure` しか見ない（群の `SceneGroup.Failure` と祖先の `Failure` の両方を見ない） | AC4 | 起動 `Add_GroupFailure_ReturnsOriginalAfterCleanup`（(b) 子の Ready の前に親が失敗、(d) 3 段の根が失敗、(e) 兄弟が失敗） |
| P3 | 起動の写しが、祖先の Ready を待たない | AC4 | 起動 `Add_NecessaryChild_WaitsAncestorReady`（(a)）、`Add_GroupFailure_ReturnsOriginalAfterCleanup`（(c) 子の Ready の後に親が失敗） |
| P4 | 起動の写しが、「生成と片付けの終わり」を待たずに返す | AC4 | 起動 `Add_GroupFailure_ReturnsOriginalAfterCleanup`（(b)。親の片付けを gate で止め、その間は戻らない事を見る） |
| P5 | `Completed` の通知を、生成の失敗を拾う try の中へ移す | AC8 | 進捗 `Progress_ReportThrows_RequestStaysReady` |
| P6 | Ready の前に来た `Remove` の印を、Ready の後に消費しない（`PendingUnload` の書き手を消し過ぎた形） | AC7 | 寿命 `Remove_RepeatedWhileLoading_RemovesOnceAfterReady` |
| P7 | 撤去の途中の `Add` に、次の世代ではなく古い個体を渡す | AC7 | 寿命 `Reentry_DoesNotAdoptOldTarget` |
| P8 | 閉鎖の後、撤去を待っていた次の世代を作る | AC7 | 閉鎖 `DisposeDuringOldUnload_DoesNotCreateSuccessor` |
| P9 | 名前だけの `Add` が、祖先の Ready を待たずに子のロードを始める | AC7 | 寿命 `NameOnlyAdd_ChildStartsAfterAncestorStabled` |
| P10 | 締切の前の必須の子の `Remove` で、群の全体を取り消す | AC7 | 寿命 `UnloadNecessaryChildInWindow_GroupContinues` |
| P11 | 遷移の token を、表示の後も見る | AC7 | `SceneTransitionsTests.SwitchScene_CanceledAfterPointOfNoReturn_CompletesTransition` |
| P12 | 祖先の引き継ぎで、行を出さない印を渡さない | AC12 | `SceneDirectorTelemetryTests.AncestorHandover_WritesOneLoadRowPerRequest` |
| P13 | 起動の写しが、返す直前に閉鎖を見ない | AC5 | 起動 `Add_ClosedWhileWaitingRemoval_ReportsClosure` |
| P14 | 起動の失敗の後始末が、token が取消済みで抜ける時にも `ReleaseAll` を呼ぶ | AC5 | 起動 `StartupFailure_ClosedDuringRemove_DoesNotReenterRelease`（外側の解放の中で token を取消し、実物の Director を閉じる。解放の開始が 1 回だけで、「Director の閉鎖の終わり」が「資産の解放」より先に記録される事を見る） |
| P16 | `Completed` を、個体が Ready に達したら、取り下げ済みの作り手にも出す | AC8 | 進捗 `Progress_CreatorWithdrawn_NoOneReceivesCompleted` |
| P17 | 起動の写しが、祖先の `Failure` だけを見ない（自分と群は見る） | AC4 | 起動 `Add_AncestorOfOtherRequestFails_ReturnsAncestorException`（(f)） |
| P18 | 起動の写しの Remove が、撤去を予約・開始済みの個体で待たずに正常に戻る（今の `UnloadScene` の形） | AC14 | 起動 `Remove_AlreadyLeaving_WaitsUntilRemoved`（D4 の (d)。同じ test が (a)・(c) も場面として持つ） |
| P19 | 起動の写しの Remove が、`Remove` の結果ではなく個体の終わり（`WhenEnded`）で戻る | AC14 | 起動 `Remove_Quarantined_ReturnsReleaseFailureWhenSettled`（(e) の未確定。作り方は表の下。同じ test が (e) の確定済みと、(g) の確定済み・通知の中も場面として持つ。(g) は子の解放の失敗が在る時と無い時の両方） |
| P20 | 終了の判定が、Player では token が取消済みでも「失敗」と答える（PR #359 の形のまま） | AC5 | `BootstrapSourcePolicyTests.StartupCancellation_TokenCanceled_IsShutdownInEveryConfiguration`（`RequiredPlayerUiCommonCancellationKeepsFailureRoute` を直した物） |
| P21 | 起動の失敗の後始末が、token を `ReleaseAll` の前でだけ見る（撤去と close の後の判定が無い） | AC5 | 起動 `StartupFailure_ClosedDuringStep_SkipsRemainingSteps`（`Remove`・close・Player への通知のそれぞれを待つ間に閉じる 3 場面。残りの段の回数を見る） |
| P22 | 終了の判定が、token が生きている Player の取消の例外を「終了」と答える | AC5 | `BootstrapSourcePolicyTests.StartupCancellation_LiveToken_OnlyEditorCancellationIsShutdown` |
| P23 | 派生の後始末と Player への失敗の通知の間で、token を見ない | AC5 | 起動 `StartupFailure_ClosedInDerivedCleanup_DoesNotNotifyPlayer`（派生の後始末の中で token を取消し、実物の Director を閉じる。Player への通知と `ReleaseAll` が 0 回） |

P1〜P23 は 1 本ずつ当てる（P15 は欠番。写しの `Remove` は個体を受け取るので、名前で外す誤りは写しに入れられない）。P19 の (e) の「未確定」は、対象の祖先を `Remove` して、対象と子を同じ撤去の束に入れ、対象の unload を失敗させてから、子の解放を gate で止めて作る。対象を直接 `Remove` すると、子の結果が先に決まり、未確定は終わりの通知の中だけになる。(g) の「未確定」は、対象を直接 `Remove` し、`Removed` の通知の中で写しを呼んで作る。P2 と P17 は、元の失敗を探す別々の経路を切る。群の `Failure` だけを見ない誤りは、群の根が同じ例外を持つので (b)〜(e) では赤にならない。根の `Failure` が空になるのは根の撤去が先に決まっていた時だけなので、patch を作らず、発見 C が探す順を code で確かめる。移した test のうち patch の無い物（個体の無い `Remove`、履歴の消去など）は、消した後の code に同じ判定が残る事を差分で読む。

## 6. Phase B 実装結果

- implementation head: §0 の欄。commit は §4 の順の 5 つと、差し戻しの修正の 2 つ（下の「差し戻しの修正」の 1 巡目と 2 巡目）と、`develop` の取り込みの merge commit（下の「`develop` の取り込み」）と、証拠の監査からの差し戻しの修正の 1 つ（下の「差し戻しの修正（3 巡目）」）と、記録の commit。
- 判定・レビューの結論はここに書かない。下の「確かめた事」は実装者が手元で流した結果で、判定の証拠ではない。

### 計画からの差（B 適応。契約・責務・受け入れ条件は変えていない）

- **`Completed` は、生成の手順の終わりではなく、要求の決着を待つ別の flow で出す**（`SceneDirector.Loading.cs` の `ReportCompletedAsync`）。`Admit` が個体を作った時に `Progress` が在れば始め、作った要求の `Outcome` が `Ready` の時だけ 1 回出す。手順の終わりで出すと、親の手順が裏で始めた `IncrementalAlways` の子に名前の要求が個体を作っていた時、子が `OnStabled` の途中のまま手順が先に終わり、`Completed` が届かない。`Progress_ChildLoadStartedByParent_ReceivesCompletedAfterReady` がこの場面を見る（AC8 の 3 件と、Ready で決着しない要求の 1 件のほかに足した）。
- **動作確認の Player の `close` の段の後に `ct.ThrowIfCancellationRequested()` を足した**（`AbstractApplicationInitializer.cs`）。close の待ちの間に終了が始まった時、段を記録せずに抜けるため（D5 の「close の段は、待った後に field へ触れない」と同じ理由）。
- `TelemetryBuilders.UnloadRequest` の組立は引数を `outcome` だけにした。時計の 2 つの引数は旧い Unload だけが渡していた。
- `SceneDirector` の `_loadingDisplay` field を消した（使うのは遷移の層だけになった。constructor の引数と null の検査は残る）。この field を reflection で読んでいた VFX の test の組み立て 3 か所は、遷移の層の field から読む形へ直した。言明は変えていない。
- 編集で触れた SampleGame の `InGameScene.cs`・`OutGameScene.cs`・`OutGameSession.cs` に、無かった `#nullable enable` を足した（contract-audit の検査 1）。
- メモリの警告の文 `after SwitchScene …`（`SceneTransitions.cs`）は変えていない。観測の出力で（D6 の「観測の名前は変えない」）、`SceneTransitionsTests.Switch_OffDuringSpan_SuppressesObservationAndCompletes` が文字列を見ている。
- ロードのメモリの警告の文を `AddScene memory` から `Add memory` に変えた（`SceneTelemetry.cs`）。無くなった method の名前を出さないためである。この文字列を読む tool・test は無い。上の `after SwitchScene` は test が文字列を見ているので残した。扱いは揃っていない（C-N1）。

### 旧新を並べた比較の結果（手順 1。commit `73f0149b` の `StartupSceneRequestsTests`）

消す前の Director の上で、同じ場面・同じ失敗を旧い入口と写しで走らせ、例外の object・戻る時点・残った Scene を比べた。全件通過し、**D4 の「変わる」の行に無い差は無かった。** 手順 4 で、写しの側の期待値だけの test に変えた。

| 場面 | 旧 | 写し | D4 の行 |
|---|---|---|---|
| hook の例外（3 つの hook。PreLoad・OnLoaded・OnStabled）、群の失敗 (b)〜(e)、解放の失敗（回収・Ready の後の自分と子・前の世代） | 元の object | 同じ | 無し |
| hook が自分で投げた取消、ロードの途中で外された | 正常 | 同じ | 無し |
| 祖先が受理の前から閉じている | `InvalidOperationException` | 同じ | 無し |
| 祖先が外された | 正常 | `InvalidOperationException` | 変わる 1 |
| 未定義の名前 | `InvalidOperationException` | `ArgumentException` | 変わる 2 |
| 元の例外の log | 起動処理の行だけ | 個体ごとに 1 行増える | 変わる 4 |
| Active だが Ready の前 | 待たずに戻る | Ready（か失敗）まで待つ | 変わる 5 |
| 別の要求が出した祖先の失敗 (f) | 正常 | 祖先の元の object、片付けの後 | 変わる 6 |
| Remove の (a)・(c)・(d) | 待たずに戻る | 撤去の終わりまで待つ。残る Scene は同じ | 変わる 7 |
| Remove の (e) 確定済み・未確定、(g) で子の解放が失敗 | 正常 | 元の object（未確定なら確定の後） | 変わる 7 |
| Remove の (g) で失敗が無い、祖先が所有する撤去への合流 | 個体の終わりで戻る | 部分木の結果の確定まで待つ。結果は同じ | 変わる 7 |

変わる 3（終了の判定）は `BootstrapSourcePolicyTests` と `StartupFailure_*` の 4 件が見る。旧い判定との並走はしていない。

### test の差分（AC6・AC7）

**旧い入口を呼ばない test の言明の変更は、AC6 の 3 つの例外の中だけである。** (1) `Ended` → `WhenEnded` の読み替え。(2) `BootstrapSourcePolicyTests`（`RequiredPlayerUiCommonCancellationKeepsFailureRoute` を `StartupCancellation_TokenCanceled_IsShutdownInEveryConfiguration`・`StartupCancellation_LiveToken_OnlyEditorCancellationIsShutdown`・`RequiredPlayerStartupFailure_IsNotified` へ）。(3) `SceneTelemetryAssemblyBoundaryTests` の許可表の行。ほかに、constructor の引数が減った組み立てを直した（言明は同じ）。

旧い入口を呼んでいた test の差分は、次の 5 つの表と、最後の「観測の警告の受け手の例外」の表に、全件を載せる。母集合は、判定 C の比較の出力に出る 144 件である（数え方と照合は、下の「差し戻しの修正（4 巡目）」）。形の名前は §5.2 の 10 の形の名前で、「場面から作り直す」は §5.2 の「形の外で、場面から作り直す物」を指す。test の本体が helper に在る物は、helper の名前で書く。

**表 1. 名前が同じ test で、形に当てて直した物。** 言明の前の待ちだけを直した物も載せる。

| file | test・helper | 形 | 補足 |
|---|---|---|---|
| `SceneDirectorCancellationTests` | `UnloadScene_AfterPreLoadNonCancellationException_DoesNotThrow` | 失敗した要求の例外の型、失敗した要求の log | — |
| `SceneDirectorCancellationTests` | `CancelCallbackFailure_LoggedOnce_UnloadCompletes`・`UnloadScene_DuringPreLoadWindow_CancelsViaLoadCts` | `Remove` された `Add` | — |
| `SceneDirectorCancellationTests` | `AddScene_CancelDuringPreLoad_CleansUp`・`CleanupCanceledScene_CallsAfterUnLoad`・`PendingUnload_ClearedOnCancelCleanup` | 取り下げた `Add` | 言明は同じ |
| `SceneDirectorCancellationTests` | `UnloadScene_AfterPNR_RegistersPendingUnload` | ロード中の `Remove` | 言明は同じ（説明の文だけ） |
| `SceneDirectorConcurrentAddSceneTests` | `Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges` | `Remove` された `Add`、ロード中の `Remove` | — |
| `SceneDirectorContentLoaderTests` | `LoaderRejection_FailsAddScene_WithoutDirectEntry_AndAnotherSceneStillLoads`・`DeclaredSnapshotScene_FailedInPreLoad_IsCleanedUpThroughTheRegistryOnly` | 失敗した要求の例外の型、失敗した要求の log | — |
| `SceneDirectorContentLoaderTests` | `FailureAfterLoaderSuccess_RemovesTheRecordWithThePair`・`UndeclaredScene_KeepsTheExistingCleanupFlag` | 失敗した要求の例外の型、失敗した要求の log | base は `AddScene` の結果を見ていなかった。元の例外を見る言明を足した |
| `SceneDirectorContentLoaderTests` | `DeclaredSnapshotScene_CanceledInPreLoad_IsCleanedUpThroughTheRegistryOnly` | 取り下げた `Add` | 言明は同じ |
| `SceneDirectorFailedLoadCleanupTests` | `AddScene_OnLoadedException_RemovesScene_AndAllowsReAdd`・`AddScene_ChildPreLoadFails_WaitsSibling_ThenCleansBoth`・`AddScene_ViewInException_RemovesInitializingScene_AndAllowsReAdd`・`ViewInFailure_ReopenedSceneOwnsItsView`・`UnloadScene_DuringFailedAdd_DoesNotLeavePending`・`Recover_PreUnloadHookFails_RemovesAndLogsHookOnce` | 失敗した要求の例外の型、失敗した要求の log | — |
| `SceneDirectorFailedLoadCleanupTests` | `Recover_ChildPreUnloadHookFails_RemovesWholeGroup` | 失敗した要求の例外の型、失敗した要求の log、ロード中の `Remove` | — |
| `SceneDirectorFailedLoadCleanupTests` | `Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd`・`Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd` | 場面から作り直す | 親の下に置き、親を `Remove` して始める。子の要求は理由 `ParentRemoved`、親の `Remove` は `Removed` で終わる言明を足した |
| `SceneDirectorFailedLoadCleanupTests` | `Recover_FailedUnityUnload_QuarantinesName` | 場面から作り直す、撤去の解放の失敗の例外の型 | 上と同じ場面。子の要求の `CleanupFailure` と、親の `Remove` が返す例外の中身を見る。隔離された名前の次の `Add` は、例外ではなく `Rejected(ReleaseFailed)` |
| `SceneDirectorSceneScopedAssetLoadTests` | `RootLoadedFault_AfterUnloadHookFails_ReleasesAssetsAndEnds` | 失敗した要求の例外の型、失敗した要求の log | — |
| `SceneDirectorSceneScopedAssetLoadTests` | `ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner` | `Remove` された `Add` | 親の撤去なので、理由は `ParentRemoved` |
| `SceneDirectorSceneScopedAssetLoadTests` | `DirectUnloadDuringOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner` | ロード中の `Remove` | 言明は同じ |
| `SceneDirectorLoadOptionsTests` | `AddScene_TelemetryLevelVerbose_EmitsVerboseRecord`・`AddScene_TelemetryLevelDefault_RemainsSummary`・`UnloadScene_TelemetryLevelVerbose_EmitsVerboseRecord` | `SceneLoad` の行 | 言明は同じ。`SceneUnload` の行も同じ理由で待つ |
| `SceneDirectorMiscTests` | `AddScene_Progress_ReportsAllPhases` | `SceneLoad` の行 | 前からの言明は同じ。AC8 の「`Completed` は 1 回」を足した |
| `SceneDirectorTelemetryTests` | `LifecycleTelemetry_ReportsPhasesAndOutcomes` | `SceneLoad` の行 | 言明は同じ。`SceneUnload` の行も待つ |
| `SceneDirectorTelemetryTests` | `RepeatDuringUnload_RecordsAlreadyUnloading` | `SceneLoad` の行、ロード中の `Remove` | 言明は同じ。待つのは `SceneUnload` の行 |
| `SceneDirectorTelemetryTests` | `LastPhaseClosesOncePerInstance` | `Remove` された `Add` | 閉鎖の場面には、撤去の手順の終わりを待つ行も足した。言明は同じ |
| `SceneDirectorTelemetryTests` | `DeferredUnloadAndRepeat_AreSeparateRequests` | 書き手の無くなる段（D6）、ロード中の `Remove` | `AlreadyDeferred` 1 本と `Deferred` 1 本が、`Deferred` 2 本になった |
| `SceneDirectorTelemetryTests` | `DirectorCloseEmitsNoCutPhase`・`ReleaseSceneFailureEmitsNoFinalPhase` | 撤去の解放の失敗の例外の型、失敗した要求の log | 閉鎖の後の片付けの例外は、`Remove` が閉鎖で終わるので、呼び手ではなく log に 1 回出る。段の行の言明は同じ。2 件が使う helper `IgnoreClosure` は、受け取ってよい例外を、元の例外から `SceneReleaseFailedException` の中の元の例外に変えた |
| `SceneTelemetryOffTests` | `CheckNormalCancelAndFailure` | `Remove` された `Add`、失敗した要求の例外の型、失敗した要求の log、`SceneLoad` の行、ロード中の `Remove` | — |
| `SceneTelemetryOffTests` | `ReleaseCanceledSpanWhileOff` | `Remove` された `Add`、`SceneLoad` の行、ロード中の `Remove` | — |
| `SceneTelemetryOffTests` | `ReleaseNormalSpanWhileOff`・`KeepOtherCurrentWhileOff` | `SceneLoad` の行 | 言明は同じ |
| `SceneTelemetryOffTests` | `CheckAlreadyActive`・`CheckJoined` | 書き手の無くなる段（D6）、`SceneLoad` の行 | `AlreadyActive`・`Joined` の行と、その行のための組立の回数が消えた。既に Active の要求の状態の言明は、比べる値の型だけが変わった |
| `SceneTelemetryOffTests` | `CheckNotManaged` | 書き手の無くなる段（D6） | `NotManaged` の行と、その行のための組立の回数が消えた |
| `SceneTelemetryOffTests` | `CheckDeferredUnload` | 書き手の無くなる段（D6）、ロード中の `Remove`、`SceneLoad` の行 | 2 回目の段は `Deferred` |
| `SceneDirectorDebugSnapshotTests` | `Capture_DuringCancelCleanup_ShowsLoadCanceled` | 取り下げた `Add` | 言明は同じ |
| `ScenesDebugCommandTests` | `Handler_PendingUnloadAfterPointOfNoReturn_IsMarkedOnlyOnThatRow` | ロード中の `Remove` | 言明は同じ（説明の文だけ） |
| `SceneFailureReclaimTests` | `RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes` | 失敗した要求の例外の型、失敗した要求の log、ロード中の `Remove` | 遅らせた `Remove` の決着の理由（`Removed`）を見る言明を足した |
| `SceneFailureReclaimTests` | `NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes`・`NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes`・`RootLoadedFault_LoadingIncrementalChild_ReclaimedAfterItsLoad`・`RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce`・`RootStabledFault_IncrementalSiblingOfFaultedChild_IsReclaimed`・`NecessaryChildPreLoadFault_CanceledGrandchildGroupAfterUnloadFails_Reclaimed` | 失敗した要求の例外の型、失敗した要求の log | — |
| `SceneFailureReclaimTests` | `RunUserRemoveOfIncrementalChild` | 失敗した要求の例外の型 | `UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling` の本体 |
| `VfxSystemSceneDirectorTests` | `OnLoadedFailure_DestroysAtObservedTerminalEvent` | 失敗した要求の例外の型、失敗した要求の log | — |
| `VfxSystemSceneDirectorTests` | `CancelDuringPreLoad_DestroysAtLoadCanceled` | 取り下げた `Add` | 言明は同じ |
| `EditorSnapshotCandidateIntegrationTests` | `ExerciseAsync` | 失敗した要求の例外の型、取り下げた `Add` | (8) は `SceneNotReadyException` を受け、`End.Failure` が在り、欠けた Scene の名前を含む事を見る。(7) は `WhenEnded` を待つ行だけを足した |

**表 2. 旧い入口の結果だけを見る言明を消した test の全件（base `34ef2a58` と 1 件ずつ突き合わせた）。** §8 の EA-2 の (2) で決めた読みで数える。 旧い入口の結果だけを見る言明を消す事は「消した言明」、代わりに新しい入口の結果を見る言明は「足した言明」と数える。「無し」は、新しい入口の結果を見る言明が同じ test に前から在るか、見る対象ごと消えた物である。

| test | 消した言明（旧い入口の結果） | 足した言明 |
|---|---|---|
| `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady` | 閉じ始めの後の旧い `AddScene` は `InvalidOperationException` | 閉じ始めの後の `Add` は `Rejected`、理由は `ParentLeaving` |
| `SceneInstanceContractTests.Join_RequestsShareInstance` | 旧い `BeginAdd` の `Target` は同じ個体 | 2 つの要求の戻り値は同じ個体 |
| `SceneInstanceContractTests` の閉鎖の test（helper `AssertClosedWithoutReady`） | 旧い `Ended` は `DirectorClosed` | 無し |
| `SceneBoundChildTests.NameOnlyAdd_ClosingParent_NoRecreateNoResidue` | 旧い `AddScene` は `InvalidOperationException` | 無し |
| `SceneDemandTests` の `SoleWithdraw_BeforePoNR_CancelCleanup`・`SoleWithdraw_AfterPoNR_ReadyThenRemoved`・`MutualDemand_BothWithdrawnBeforePoNR_BothCleaned` | 旧い `Ended` の 3 値（AC6 の例外の (1)） | 無し |
| `SceneDemandTests.WithdrawThenReissueFromCancelContinuation_GetsNextGeneration` | 旧い `Ended` は `CancelCleanedUp`（AC6 の例外の (1)） | `WhenEnded` の `ReachedReady` は偽 |
| `SceneTransitionsTests.Overlapping_IsRejected_AndDoesNotAffectInFlight` | 進行中の旧い `SwitchScene` は即座に `InvalidOperationException` | 無し |
| `SceneTransitionsTests.GoBack_EmptyHistory_IsRejected` | 旧い `GoBack` は `InvalidOperationException` | 無し |
| `SceneTreeClosureTests.ClosingSubtree_RejectsBoundAndNameOnlyAdds` | 旧い `AddScene` は `InvalidOperationException` | 無し |
| `SceneTreeClosureTests.ParentRemove_WaitsChild_LineageOnlyAdmission` | 旧い `AddScene` は `OperationCanceledException`、表示の Show・Hide の回数 | 要求は `SceneNotReadyException`（理由 `ParentRemoved`）、片付けが残る間は `Remove(P)` が決着しない |
| `SceneFailureReclaimTests` の `StabledFault_AllRequestsFail_InstanceReclaimed` | 旧い `AddScene` は元の例外、旧い `Ended` は `Removed` | 無し |
| `SceneFailureReclaimTests` の `NecessaryChildDirectAdd_OwnLoadedFault_RequestFailsWithOriginal`・`NecessaryChildRequestedAlone_SiblingPreLoadFault_LoggedOnce` | 旧い `AddScene` は元の例外 | 無し |
| `SceneFailureReclaimTests.NecessaryChildRequestedAfterParent_OwnLoadedFault_RequestsFailWithOriginal` | 旧い `AddScene` は元の例外 | 合流した要求の `End.Failure` は同じ object |
| `SceneFailureReclaimTests` の `WindowRemove_CleanupAfterUnloadFault_RequestsAndRemoveSettle`・`WindowRemove_ChildCleanupAfterUnloadFault_MemberRequestsSettle` | 旧い `AddScene` は片付けの例外を運ばない | 合流した要求の `End.Failure` と `CleanupFailure` は空 |
| `SceneFailureReclaimTests.RemoveReleaseFailure_JoinedRemoveFails` | 旧い `UnloadScene` は解放の元の例外 | 先に出した `Remove` は解放の元の例外を持つ |
| `SceneRequestTelemetryTests` の `ExerciseOutcomes`・`ExerciseUndefinedIdentity`（helper） | 既に Active の時の旧い `AddScene` は行を書かない。未定義の名前の旧い `AddScene` は例外で、行を 1 本書く | 無し |
| `SceneDirectorDebugSnapshotTests.Capture_AfterSwitchFailsPastPointOfNoReturn_HistoryUnchanged` | 前提: 旧い `SwitchScene` は `InvalidOperationException` | 前提: 遷移の層の `Switch` は `Failed` で終わる |
| `SceneTelemetryOffTests`（観測の組立の回数を数える helper） | 旧い入口の要求の行の組立の回数（組立ごと消えた） | 無し |

**表 3. 改名した物。**

| file | base の名前 | 今の名前 | 形 | 補足 |
|---|---|---|---|---|
| `SceneDirectorCancellationTests` | `UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest` | `RemoveInWindow_CancelsLoadAndEndsEveryRequest` | `Remove` された `Add`、書き手の無くなる段（D6）、`SceneLoad` の行 | `Joined` の行が消え、`SceneLoad` の行は 1 本だけ |
| `SceneDirectorCancellationTests` | `AddScene_CancelDuringPreLoad_NoThrowIfUnloadSceneCanceled` | `AddScene_RemovedDuringPreLoad_IsNotReadyInsteadOfCanceled` | `Remove` された `Add` | — |
| `SceneDirectorFailedLoadCleanupTests` | `AddScene_StabledException_KeepsStableScene_WithoutPending` | `AddScene_StabledException_RemovesScene_AndAllowsReAdd` | 失敗した要求の例外の型、失敗した要求の log | — |
| `SceneDirectorFailedLoadCleanupTests` | `UnloadScene_DuringInitializing_RemovesScene_AndAllowsReAdd` | `Remove_DuringInitializing_RemovesAfterReady_AndAllowsReAdd` | ロード中の `Remove`、Ready の後に遅れて始まる撤去 | D8。待ちに入る事と、終わりが `Removed`・`ReachedReady` である事を足した |
| `SceneDirectorTelemetryTests` | `ConcurrentAdds_RecordOneCompletedAndEachJoin` | `ConcurrentAdds_RecordOneLoadAndEachRequest` | 書き手の無くなる段（D6）、`SceneLoad` の行 | `Joined` 2 本の代わりに、`SceneRequest` の `Ready` 3 本を見る |
| `SceneDirectorTelemetryTests` | `EarlyUnloadAndAlreadyActive_HaveDistinctOutcomes` | `RequestsWithNothingToDo_WriteNoLifecycleRow` | 書き手の無くなる段（D6）、`SceneLoad` の行 | `NotManaged`・`AlreadyActive` の行が無い事を見る |
| `SceneDirectorTelemetryTests` | `ParentUnloadWhileChildUnloads_RecordsJoined` | `RepeatedParentRemoveWhileChildUnloads_RecordsAlreadyUnloading` | 書き手の無くなる段（D6）、`SceneLoad` の行 | `Joined` の代わりに `AlreadyUnloading` |
| `SceneDirectorTelemetryTests` | `Summary_FiltersPhasesAndVerboseEarlyOutcomes` | `Summary_FiltersPhasesAndRequests` | 書き手の無くなる段（D6）、`SceneLoad` の行 | 消えた 2 つの段の代わりに、`SceneRequest` の行が出ない事を見る |
| `SceneDirectorTelemetryTests` | `LoadException_ReportsFailedAndPropagates` | `LoadException_ReportsFailedAndFailsRequest` | 失敗した要求の例外の型、失敗した要求の log、`SceneLoad` の行 | — |
| `SceneFailureReclaimTests` | `LegacyUnloadReleaseFailure_JoinedRemoveFails` | `RemoveReleaseFailure_JoinedRemoveFails` | 撤去の解放の失敗の例外の型 | 言明は表 2 |
| `SceneFailureReclaimTests` | `NecessaryChildRequestedAlone_SiblingPreLoadFault_LoggedOnceAndLegacyThrows` | `NecessaryChildRequestedAlone_SiblingPreLoadFault_LoggedOnce` | 表 2 | — |
| `SceneInstanceContractTests` | `Join_NewAndLegacyRequestsShareInstance` | `Join_RequestsShareInstance` | 表 2 | — |
| `SceneRequestTelemetryTests` | `UndefinedIdentityUsesExistingAdmission` | `UndefinedIdentityWritesNoRow` | 表 2 | 本体の helper `ExerciseUndefinedIdentity` の言明は表 2。母集合の 144 件の外（本体に旧い入口の名前が無い） |
| `SceneTreeClosureTests` | `ParentRemove_ConsumesChildPendingUnloadOnce` | `ParentRemove_ConsumesChildDeferredRemoveOnce` | ロード中の `Remove` | 言明は同じ（説明の文だけ） |
| `SceneTreeClosureTests` | `ResultShape_StabledAwaitsLegacyUnloadOfAncestor_Converges` | `ResultShape_StabledAwaitsRemoveOfAncestor_Converges` | 呼び出しの置き換えだけ | 言明は同じ |

**表 4. 消した物（4 file の外）。** どれも §5.2 の「場面から作り直す物」に名指しされている。

| file | test | 理由 |
|---|---|---|
| `SceneDirectorAddSceneTests` | `AddScene_AfterOnLoadedTask_IsExecuted` | `afterOnLoadedTask` が消えた（D8） |
| `SceneDirectorTelemetryTests` | `HideFailure_IsNotReplacedByAlertException`・`ShowFailure_DoesNotNotifyOrRecord`・`UnloadDisplayFailures_RecordFailed`・`HideInFinallyFailure_StopsBeforeLinkedTokenDisposal`・`FailedShow_RecordsOnlyFailedJoin`・`ShowCancellation_PropagatesWithoutRecord`・`HideFailure_PropagatesWithoutRecord` | 単独の Add・Unload の表示が消えた（D8） |
| `SceneFailureReclaimTests` | `LegacyNecessaryChildAdd_ParentLoadedFault_ThrowsWithoutPostProcess`・`LegacyNecessaryChildAdd_ParentLoadedOwnCancel_ReturnsWithoutPostProcess` | 旧い Add の後処理が消えた（D8） |
| `SceneRemovalFailureTests` | `CleanupFaults_LegacyUnload_ReturnsNormally` | 旧い Unload が消えた |
| `SceneRemovedLoadFailureTests` | `RunAsync`（helper）の旧い Unload の場合と、それだけを使う `LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges` | 同上。残る場合の言明は同じ |

**表 5. 言明が変わっていない物。**

| file | test・member | 変わった所 |
|---|---|---|
| `SceneDirectorDebugSnapshotTests` | `Capture_AfterTwoSwitches_HistoryIsNewestFirst`・`Capture_Repeated_DoesNotChangeStateOrEmitEvents` | `CanGoBack` を遷移の層から読む（D1） |
| `SceneDirectorConcurrentAddSceneTests` | `Concurrent_AddSameCellTwice_SecondAwaiterCompletesOnlyAfterStable` | 「まだ終わっていない」を、`UniTaskStatus` ではなく `SceneRequestStatus` の `Pending` で見る |
| `SceneDirectorConcurrentAddSceneTests` | `Concurrent_AddTwoCells_WhileParentUnitySceneLoading_BothReachStable`・`Concurrent_AddTwoCells_SharedParentUnitySceneLoadsExactlyOnce`・`Concurrent_AddTwoCells_WhileParentPreLoading_WaitsAndPreLoadsOnce` | 呼び出しの置き換えだけ |
| `SceneDirectorGuardTests` | `UnloadScene_AlreadyUnloading_Skips` | 同上 |
| `SceneDirectorLoadOptionsTests` | `AddScene_PriorityArgument_ReachesUnitySceneLoad`・`AddScene_Priority_AppliedToParentLoad` | 同上 |
| `SceneTreeClosureTests` | `LateActiveChild_StabledAwaitsParentRemoval_Converges` | 旧い Unload の場合を、名前で指す `Remove` の場合へ替えた |
| `StreamingIntegrationTests` | `JoinedAdd_AfterLeaderCanceled_EventuallyLoads` | 説明の文だけ |
| `SeasonMajorEventPlayTests` | `SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected` | 引数が減っただけ |
| `SceneTransitionsBoundaryTests` | `ForbiddenTypes` | 旧い入口を呼ばない検査器。禁止の型の一覧から、消えた `ISceneController`・`ISceneOperations` の 2 行を消した。消えた型は IL に現れないので、検査は弱くならない |
| `GameSceneLoggingTests` | `AddScene`・`UnloadScene`・`SwitchScene`・`GoBack`・`ClearHistory` | 偽の `ISceneController` の member が消えた（D2） |
| `OutGameBackgroundControllerTests` | `AddScene`・`UnloadScene`・`SwitchScene`・`GoBack`・`ClearHistory` | 同上 |
| `MajorEventAuthoringTests` | `AddScene`・`UnloadScene`・`SwitchScene`・`GoBack`・`ClearHistory` | 同上 |
| `CellSceneTests` | `AddScene`・`UnloadScene`・`SwitchScene`・`GoBack`・`ClearHistory` | 同上 |
| `TitleStartReadinessTests` | `AddScene`・`UnloadScene`・`SwitchScene`・`GoBack#2`・`Ended` | 同上（`GoBack#2` は `ISceneController` の側の `GoBack`）。`Ended` は偽の個体の member（D3） |
| `SceneBoundChildTests` | `Ended` | 偽の個体の member が消えた（D3） |
| `SceneFlowTests` | `Ended` | 同上 |

**観測の警告の受け手の例外（2 件。§5.2 の形、revision 2）。** 観測の警告の購読者が例外を投げる場面で、その例外の行き先が変わった。revision 1 の 9 つの形はこの場面を含まなかったので、owner の判断で形を 1 つ足した（§0 の revision 2 の凍結記録）。

| file | base の名前 | 今の名前 | base の言明 | 今の言明 |
|---|---|---|---|---|
| `SceneDirectorTelemetryTests` | `MemoryAlertFailure_PreventsLoadAndUnloadRecords` | `MemoryAlertFailure_LoggedOnceAndOnlyLoadRecordIsMissing` | メモリの警告の例外が `AddScene` と `UnloadScene` の呼び手へ届く。警告は 2 回。`SceneLoad` と `SceneUnload` の行はどちらも出ない | `Add` は Ready になり、例外は log に 1 回。警告は 1 回。`SceneLoad` の行は出ない（同じ）が、`SceneUnload` の `Completed` の行は出る |
| `SceneDirectorTelemetryTests` | `RunBodyFailureClockCase` | `RunBodyFailureClockCase` | 警告が投げる場合: 所要時間の警告の例外が、呼び手へ届く失敗を置き換える | 警告が投げる場合: 要求の `End.Failure` は hook の元の例外のままで、警告の例外は log に 1 回。警告が投げない場合の差は「失敗した要求の例外の型」と「失敗した要求の log」だけ |

撤去の側（警告が出ず、`SceneUnload` の行が出る）は、D6 の「`SceneUnload` のメモリの警告は無くなる」の結果で、28 章にも書いてある。ロードの側は、どの決定にも書かれていない。code を読んだ限り、`Add` の経路の動作はこのスライスで変わっていない: base の `Add` も生成の手順を待たずに走らせ（`RunGeneration(...).Forget()`）、手順の終わりの観測の例外を要求へ渡していない。base の `Add` でこの場面を流して確かめてはいない。

進行役が確かめた事: 旧い入口を消す前の code（`a682ff4b` の `unity/` に、直した `AncestorHandover_*` だけを入れた物）で流した `b1r-before-removal` の run に、今の形の 2 件（`MemoryAlertFailure_LoggedOnceAndOnlyLoadRecordIsMissing`・`BodyFailure_UsesCapturedClockForAlertAndZeroControl`）が入っていて、どちらも passed である。同じ code に旧い `AddScene` も在る。したがって、`Add` のこの動作は旧い入口を消した事で変わった物ではなく、旧い入口と新しい入口で元から違っていた。変わったのは、test が見る入口である。

**移した 20 件と消した 33 件は §5.2 の表のとおりで、置き場所も同じである。** 名前が変わった物: `StabledFault_RetainsTargetUntilRemoval` → `Remove_RepeatedWhileLoading_RemovesOnceAfterReady`、`CancelAndMissing_DistinguishTarget` の残り → `Remove_NameWithoutInstance_DoesNotAffectLaterAdd` と `Add_UndefinedName_ThrowsArgumentException`、`LeftoverAfterReleaseFailure_LegacyAddFails` の残り → `StabledFault_OwnReleaseFails_NextAddRejected`、`SwitchScene_AddToHookThrowsOce_ReturnsNormally` → `SwitchScene_AddToHookThrowsOce_FailsAtAddTo`。

AC13 の `SceneDirectorDebugSnapshotTests.Capture_DeferredRemove_ShowsPendingUntilRemovalStarts` を足した。

§5.3 の名指しの test は、全部その名前で在る。AC12 の 2 件（`AncestorHandover_WritesOneLoadRowPerRequest`・`PreviousReleaseFailure_NextGenerationEndsWithSameException`）は、消す前の code で通る事を先に確かめた。ただし前者は、その時の形では引き継ぎが起きていなかった（C-F1）。直した形での確認は、下の「差し戻しの修正」に在る。

### 名前の検索（AC1・AC11）で残した行

| 残した物 | 理由 |
|---|---|
| `AssetRegistry.AddScene` とその呼び出し 3 か所・comment 1 か所 | 資産の台帳の method で、別の物 |
| `GoBack`・`ClearHistory`・`CanGoBack`（JSON の key の `canGoBack` を含む）: `ISceneTransitions`・`SceneTransition`・`SceneTransitions`、`SceneBase`・`SceneDirector`・診断の写しとコマンド・`TelemetryEnums`、`TitleStartReadinessTests` の偽の `ISceneTransitions`、`unity/Assets/README.md`、CLI の README、05・06・15・34 章と 21 章の D-5・R-3 の行 | 遷移の層の公開の口と、その値。どの行も持ち主を遷移の層として書く。消したのは Director の写し |
| 21 章の §5 の書き出し「現行の `SceneDirector` は「一度に1遷移」の利用しか」と、15 章の見積もりの表の `SceneDirector.Transitions` | 作業の前の状態と、過去の計画の記録。15 章の表は Phase D の harvest で見る |
| `SceneTransitions.cs` の警告文と、それを見る `SceneTransitionsTests` の `after SwitchScene` | 上の「計画からの差」 |
| test の名前の `AddScene_*`・`UnloadScene_*`・`SwitchScene_*`、class 名の `SceneOperationTestBase`・`SceneDirectorConcurrentAddSceneTests` ほか | 識別子の一部で、消えた method を指さない（§5.2 は class 名を変えないと決めている） |
| `SceneBaseAttachedAssetTests.LegacyBindAssets_UsesAddressablesWithoutVariant` | `BindAssets` の旧い経路の話で、旧い入口の状態ではない。このスライスは触れていない |
| `s43a-local-origin.ps1` の関数名 `Send-AddScene` と、それを見る `ScenarioDriver.Tests.ps1`、記録の key の `addTitle`・`addHpGauge` | 道具の中の名前。eval の中身は `Add`。key は過去の記録と照合する |
| [21 章](../../unity/Assets/Docs/Architecture/21-scene-streaming.md) の §5 の表と日付つきの完了記録 | 当時の入口の名前での記録。章の頭に、今は無い事と今の入口を書いた |
| `CONTENT_DIRECTORY_BUILD_FACTS.md` の実測の手順、`docs/handoff/` の program と研究の記録、この文書 | 測った時・決めた時の記録（AC11 の対象外） |

### 確かめた事

T1（Windows、Unity 6000.6.9f1、`-WithGraphics`）。全 EditMode 回帰は流していない。

| 時点 | 結果 |
|---|---|
| 変更前の基準（`SceneSystem`・`Bootstrap`） | 1882 件 passed |
| 手順 1 の作業中（最初の commit の前。`SceneSystem`・`Bootstrap`・`PlayerContentConfigurationTests`。動作確認の担当が原記録から足した行） | 1973 件中 4 件 failed。`StartupSceneRequestsTests` の `Add_GroupFailure_ReturnsOriginalAfterCleanup`・`Add_HookCancelsOrSceneRemoved_ReturnsNormally`・`Remove_AlreadyLeaving_WaitsUntilRemoved`・`StartupFailure_ClosedDuringStep_SkipsRemainingSteps`。手順 5 まで入れた後の run では 4 件とも passed |
| 手順 1（触った class） | 49 件 passed |
| 手順 3 | 1898 件、XML は全件 passed。完了の後に Unity が終了しない既知の stall で、process を止めた |
| 手順 4 の最初の run（呼び出しを移した class を足した範囲） | 1973 件中 17 件 failed。全部 `LocalVfxEventPlayTests`・`SeasonMajorEventPlayTests`・`VfxScenePlayTests` の組み立てが、消した `_loadingDisplay` を reflection で読む所の `NullReferenceException`（上の「計画からの差」で直した） |
| 手順 5 まで入れた後（implementation head と同じ内容） | 同じ範囲の 1973 件すべて passed。Unity は自分で終了した |

手順 4 の commit だけの状態では流していない。手順 5 が code の file で変えたのは comment と例外の文である。

`contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0。`docs-audit.ps1` は errors 0（warnings 6 は、触れていない既存の文書の harvest の時期）。`ScenarioDriver.Tests.ps1` は 22 件、failed 0。

**Phase B で流していない物**（AC9 と AC10 は、後の「動作確認」で流した）**:** AC9（`s43a-local-origin.ps1`）、AC10 の Player、§5.3 の patch、全回帰。`s43b2-lan-cross-machine.ps1`・`s43d-base-selection.ps1`・`s94a-streaming-stats.ps1` の eval と `SampleGameUnitPlayProbe` は、書き換えを読んで確かめただけで、動かしていない。

### 動作確認（2026-12-26、Windows、Unity 6000.6.9f1）

対象は implementation head `43ccf17f403486a7bda83850e3b5048e0a7b7bf3`。AC10 は、この文書だけが違う commit `06af379f` の checkout で流した。run id はどちらも `api-oc1` で、原記録は実行した checkout の `TestResults` に在る（証拠としては固定していない）。合否はここに書かない。

**期待との差: 観測した経路には無い。未実施: なし。** そのため implementation base では流していない。

AC9: `pwsh tools/s43a-local-origin.ps1 -RunId api-oc1 -Commit 43ccf17f403486a7bda83850e3b5048e0a7b7bf3`。driver は exit 0、全 case が 1 回目で `base=ok`。Editor は 7 回とも exit 0 で自分で終了した。

| case | 観測 |
|---|---|
| `E1`・`E2`・`E4`・`E5`（built の経路） | 4 つとも `Title` の load の記録が在る（`ContentDirectory`・`VerifiedDigest`）。log に `Editor content directory first scene: scene=Title … stable=True`。Play の記録の error と exception は 0 |
| `E6`（編集中の Scene を重ねる経路） | `addTitle`・`addHpGauge` がどちらも `requested`。その後に `Title`（`ContentOverlay`）と `HpGauge`（`ContentDirectory`）の load の記録が在り、編集した印の文字も `Title` から読めた。開いていた `OutGameScene` は `EditorSnapshot`。Play の記録の error と exception は 0。eval の読み取り 1 回が応答なしで、driver の次の読み取りは答えた |
| `E3`（取得だけ） | `AlreadyInstalled` |
| `P1`・`P2`（publish の batch） | 公開は成功（`last-result.json` の `exitCode` 0、開始から約 6 分と約 1 分）。**その後 Unity が終了せず、driver が 90 分の期限で止めた**（`forced: true`、exit -1） |

AC10: `watch-unity-run.ps1` で `PlayerKindEndToEndTests` の 4 本を 1 本ずつ、完全名で流した。

| test | XML | step | 観測 |
|---|---|---|---|
| `BuildSmoke` | 1 件 passed | failed | log の compile error は `CS8773` だけ（63 行） |
| `LaunchSmoke` | 1 件 passed | passed | Player は exit 0。receipt は `succeeded` が真、`completed` で、段は 10 個（`ui-common-ready`・`content-directory-registered`・`first-scene-stable`・`fixture-loaded`・`fixture-instantiated`・`fixture-behavior-verified`・`fixture-destroyed`・`fixture-handle-released`・`first-scene-unloaded`・`content-directory-closed` の順） |
| `BuildPlayable` | 1 件 passed | failed | `CS8773` は上と同じ。**XML の完成の後に Unity が終了せず、見張りが規則どおり止めた**（`stall-note.json` あり） |
| `LaunchPlayable` | 1 件 passed | passed | Player の log に `Player content first scene: scene=Title … kind=playable stable=True`。60 秒の観測の間動き続け、閉じる要求で exit 0 |

判定 C へ渡す点:

- **AC10 の文は「6 段」だが、`PlayerContentStage` は implementation base でも head でも 10 個で、receipt も 10 個である。** 凍結した文の読みなので、ここでは決めない。
- **`P1`・`P2`・`BuildPlayable` は、強制終了した取得である。** 自然終了の証拠にはならない。`P1`・`P2` は、publish の記録と log の終わりが揃った後の約 84 分と約 89 分を待ちに使った。判定の run でも同じ stall が起きうるので、`last-result.json` と `head.json` が書かれた後は log を見て、進まなければ [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の条件を確かめて止め、note を残す。
- **`BuildSmoke` の途中で、Unity が `UniversalRenderPipelineGlobalSettings.asset` を書き換えた。** 残りの 3 本は、その差分が在る作業ツリーで流れた。差分は原記録に写し、終わった後に戻した。
- `CS8773` は過去の記録では 57 行で、今回は 63 行だった。増えた理由は調べていない。`LaunchPlayable` の log には、URP の `DepthOfField`・Panini の shader が無いという警告が 4 行在る。前からの物かは確かめていない。
- 動作確認の一般の規則は Build と Unity の batch を対象外にするが、§5 は初回の確認を動作確認に割り当てている。§5 と引継ぎ票に従って流した。判定 C の証拠の代わりにはならない。

### 新しく見つけた事（後続スライス。このスライスの合否を変えない）

- **親の撤去で閉じたロード中の子の hook・`ViewIn` の例外は、どこにも出ない。** 要求は `ParentRemoved`（`Failure` なし）で決着し、log にも残らない。新しい入口の今の振る舞いで、このスライスは変えていない。log に出すかは、失敗の観測を持つ SS-5 の入力にする。
- **祖先を作った要求が取り下げられた後に、祖先の hook が自分で取消の例外を投げると、祖先が残ったまま誰も進めない場面が在る**（2 巡目の `r2-before` の run で、P が 120 frame の間 `PreLoading` のまま残る事を見た。P の要求が決着しない事は code の読みである）。順: C1 の手順が P を作り、P の PreLoad の途中で C1 が取り下げられる。P には別の要求が在る。P の hook が自分で取消の例外を投げると、C1 の手順は自分が閉じているので取消と読み（`IsCancellation`）、P を回収しない。P は手順の触れた祖先にまだ入っていないので、引き継ぎもされない。P の要求は決着しない。新しい入口の、この修正より前からの振る舞いである。起動の Scene が同じ P に合流していると、1 巡目の修正では起動もそこで待ち続けた（R2-1）。2 巡目で、起動は正常に戻る形に直した。P が残る事は直していない（C-N5）。
- **失敗していない祖先の片付けは、今も待たない。** 失敗した祖先の更に上の祖先が、需要が無くなって片付く場面が当たる。D4 が待つと決めたのは失敗した祖先だけである。

### 差し戻しの修正（1 巡目、2026-12-27）

B 適応である。状態・所有者・寿命・公開 API・責務の置き場所は変えていない。

**B1（§8）。** `SceneDirector.WhenFailedAncestorsSettled`（internal。`WhenGenerationSettled` の隣）を足し、起動の写しの `Add` は、元の失敗が見つかったら、誰が持っていても、失敗した祖先の片付けの終わりまで待つ。

- 合流した個体が終わる時点では、祖先の `Failure` も回収の記録も空である。残っているのは、失敗で終わった PreLoad の記録（`_inFlightSceneBaseLoads`）だけなので、それを読んで失敗した祖先を選ぶ。回収がまだ始まっていなければ、祖先の個体の終わりを先に待つ（この待ちは 2 巡目で置き換えた）。
- 例外の object では照合しない。hook が自分で投げた取消の例外は、合流した側には作り直した別の object で届く。
- 祖先の側の失敗ではない時（起動の Scene 自身の hook の失敗など）に、失敗していない祖先を待つ事は無い。
- 新しい入口の要求が決着する時点と順は変えていない。待ちは写しだけが使う。前の (f) の待ちもこの method に含まれるので、`FindOriginalFailure` から「失敗を持つ個体」の戻し口を消した。探す順は同じである。

足した test（`StartupSceneRequestsTests`）: `Add_JoinedAncestorPreLoadFails_WaitsAncestorCleanup`（必須の子・`OnDemand` の子 × 親が例外・親が自分で取消、の 4 件）と、`Add_SiblingFailsUnderJoinedAncestor_WaitsAncestorCleanup`（親の hook は投げず、親の PreLoad が待つ兄弟が投げる。親自身には例外が残らない）。

**C-F1（§7）。** `AncestorHandover_WritesOneLoadRowPerRequest` は、C2 を自分の PreLoad で止めたまま、P が Ready に達する事を言明する。C2 は P のロードへ進んでいないので、P を進められるのは引き継いだ手順だけである。その後に C2 を進め、行が 2 本である事を見る。

文書: C-N1・C-N2 はこの節の上の記述、C-N3 は [28 章](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) を直した。

確かめた事（T1。Windows、Unity 6000.6.9f1、`-WithGraphics`。判定の証拠ではない。原記録はこの checkout の `TestResults/`）:

| code | 対象 | 結果 |
|---|---|---|
| 直す前の製品に、P12 の誤り（引き継ぎで `SuppressLoadTelemetry` を渡さない）を当てた物（`b1r-red`） | `StartupSceneRequestsTests`・`SceneDirectorTelemetryTests` | 44 件中 6 件 failed。足した 5 件は全部、片付けを止めている間に戻った（`early`）。`AncestorHandover_*` は `P:Completed` の行が 1 本増えた。2 つの誤りは別の経路なので 1 回の run で見た |
| 消す前の code（`a682ff4b` の `unity/` に、直した `AncestorHandover_*` だけを入れた物。`b1r-before-removal`） | `SceneDirectorTelemetryTests` | 20 件 passed。引き継ぎの test を含む |
| 直した code（`b1r-fixed2`） | `StartupSceneRequestsTests`・`SceneDirectorTelemetryTests` | 44 件すべて passed。Unity は自分で終了した |

直した code の最初の run（`b1r-fixed`）は、test が始まる前に compile error で止まった。`a682ff4b` から出した旧い file 6 つを作業ツリーから消し忘れたためで、消して流し直した。

流していない物: ほかの class（起動の写しと新しい method を使う所は `StartupSceneRequests` だけである）、判定用の限定 run、§5.3 の patch の判定の run、AC9・AC10、全回帰。動作確認の結果は、修正の前の head の物である。

判定 C への申し送り: 足した 5 件に対する誤った実装の言明の案は「起動の写しが、元の失敗を見つけた後に、失敗した祖先の片付けを待たない」（AC4）。赤になるのは足した 5 件と (f) である。(f) の赤は動かして確かめていない。

機械検査: `contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0。`docs-audit.ps1` は errors 0・warnings 7（どれも harvest の時期の知らせ。1 件増えたのは、§7 と §8 に記録が入ったこの文書である）。

### 差し戻しの修正（2 巡目、2026-12-27）

B 適応である。状態・所有者・寿命・公開 API・責務の置き場所は変えていない。

**R2-1（§8）。** `SceneDirector.WhenFailedAncestorsSettled` は、祖先の個体の終わり（`WhenEnded`）を待つのを止めた。失敗した祖先を選んだ後に 1 回 `UniTask.Yield()` で譲り、その後に在る `Build`・`Cleanup`・`Reclaim` だけを待つ（D4 が決めた相手と同じ）。

- 譲ると分けられる理由: 祖先を回収する手順は、失敗を合流した側へ渡す呼び出しから戻ると、途中で待たずに `Reclaim` を立てる。需要が 0 になった祖先の取消も、同じ呼び出しの中で `Cleanup` を立てる。だから、その呼び出しが終わった後にどちらも無ければ、片付ける手順はもう無い。撤去の flow（`DrainAndRemoveAsync`）も、同じ理由で同じ形の譲りを使っている。
- 引継ぎ票の案（祖先を `Lineage` に持つ世代の `Build` を待つ）にしなかった理由: 回収する手順の世代が先に終わっていると、台帳（`_live`）から消えていて見つからない（登録まで進んだ後に取り下げられ、片付けも済んだ世代が、まだ祖先の手順を持っている時）。code の読みである。
- 残る限界（code の読み）: 祖先を片付ける手順が無いまま、祖先の需要が後から 0 になって始まる取消の掃除は待たない。譲った時点では、片付けが決まっていない。

足した test: `Add_JoinedAncestorOfWithdrawnRequestFails_WaitsOnlyForRunningCleanup`。親を作った要求が取り下げられ、親には別の要求が残っている間に、親が失敗する。親が自分で取消の例外を投げた時（R2-1 の筋）は正常に戻り、普通の例外の時は、親の片付けの終わりまで戻らない。後者は、R2-1 を「待ちを外すだけ」で直した時に B1 が戻る事を見つける。前の 5 件は親が自分の `Build` を持つので、それを見つけない。

確かめた事（T1。Windows、Unity 6000.6.9f1、`-WithGraphics`、`StartupSceneRequestsTests` の 26 件。3 回とも Unity は自分で終了した。判定の証拠ではない。原記録はこの checkout の `TestResults/`）:

| code | 結果 |
|---|---|
| 直す前（`20540076` の製品。`r2-before`） | 1 件 failed。R2-1 の筋が 120 frame の間に戻らない（待ちは frame の上限で打ち切る） |
| `WhenEnded` の待ちを外しただけの物（`r2-noyield`） | 1 件 failed。普通の例外の時に、片付けを止めている間に戻った（`early`） |
| 直した code（`r2-fixed`） | 26 件すべて passed |

流していない物: ほかの class（変えた method の呼び手は `StartupSceneRequests` だけである）、判定用の限定 run、§5.3 の patch の判定の run、AC9・AC10、全回帰。

判定 C への申し送り: 1 巡目の案「失敗した祖先の片付けを待たない」に、もう 1 つの言明の案「失敗した祖先の片付けを、譲らずに読む」（AC4）を足す。赤になるのは、足した test の普通の例外の case だけである（`r2-noyield` がこの形）。

機械検査: `contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0。`docs-audit.ps1` は errors 0・warnings 7（1 巡目と同じ、harvest の時期の知らせ）。

### `develop` の取り込み（2026-12-27）

`develop` の `34ef2a58da1f6779855a7e8af08aca5cabcb4dbe`（PR #345）を merge commit で取り込んだ。取り込みで手を入れたのは次の 3 file だけで、ほかは自動で混ざった結果のままである。製品の file には手を入れていない。

| file | 直した所 |
|---|---|
| `SceneTelemetryAssemblyBoundaryTests.cs`（衝突） | PR #345 の許可表を採り、このスライスで消えた method の 7 行（`AddSceneRequest` の 3 行、`UnloadSceneCore` の 3 行、その中の `WriteOutcome` の 1 行）を外した。`SceneRequest..ctor` は引数が 3 つの行にした。使う行の無くなった定数 3 つ（`StartNew`・`Elapsed`・`TotalMilliseconds`）も外した。許可を広げた行は無い |
| `SCENE_SYSTEM_PROGRAM.md`（衝突） | §0 の「次の作業」。7 の進み方はこの branch の文、3 の測る口が済んだ事は PR #345 の文を採り、残るのは基準値の測定（S-9-6）だと書いた |
| `SceneLoadPeriodTests.cs` | §5.2 の「`develop` の取り込みで足した行」 |

**自動で混ざった製品の file を読んだ結果: 2 つの変更の約束は両立する。**

- 個体の閉じ始め: PR #345 の計測は、個体の合流を閉じる所と、終わりを公開する所に付いている。このスライスが消したのは旧い終わりの型と旧い `Ended` の完了だけで、閉じる呼び出しと公開の呼び出しは残っている。失敗の時に、失敗を記録してから閉じる順（計測が `Failed` に分ける条件）も変わっていない。
- `SceneLoad` の行（AC12）: PR #345 は `SceneLoadPeriod` という別の種類の行を個体ごとに足すだけで、`SceneLoad` の span には触れない。`WhenEnded.Failure` を決める所にも触れない。
- 保留中の撤去の診断（AC13）: PR #345 は診断の写しに触れない。
- `AppTelemetry`・`TelemetryEnums`: このスライスの変更は comment だけで、PR #345 の処理と足した 3 つの値（16〜18）はそのまま入った。

**AC1・AC11 の検索。** 取り込んだ file も含めてやり直した。当たる行は、file ごとの数まで取り込みの前と同じで、残した行の表に足す物は無い。

確かめた事（T1。Windows、Unity 6000.6.9f1、`-WithGraphics`。merge commit と同じ内容の作業中の tree で流した。どちらの run も Unity は自分で終了した。判定の証拠ではない。原記録はこの checkout の `TestResults/`）:

| 範囲 | 結果 |
|---|---|
| `OneStarMaker.Tests.SceneSystem` と、取り込みで当たった Foundation・Profiler・Streaming の観測の class（`m345-t1`） | 1790 件すべて passed。AC12 の 2 件、AC13 の 1 件、`SceneLoadPeriodTests` の 4 件、`AssemblyIsInsideGuardedBuilders` を含む |
| `ContentDirectorySessionTests`（`m345-cds`。namespace が違い、上の範囲に入らない） | 51 件すべて passed |

機械検査（merge commit の後）: `contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0。`docs-audit.ps1` は errors 0・warnings 7（harvest の時期の知らせ）。`ScenarioDriver.Tests.ps1` は 22 件、failed 0。

流していない物: `Bootstrap`・SampleGame の class、DebugStudio の test（取り込みの後の `tools/DebugStudio` と `protocol` は、CLI の README を除いて `develop` と同じ）、PR #345 の `scene-load-probes.ps1`、判定用の限定 run、§5.3 の patch の判定の run、AC9・AC10、全回帰。

### 差し戻しの修正（3 巡目、2026-12-27。証拠の監査の EA-1・EA-2）

文書・comment と test 1 件だけの修正である。製品の動作は変えていない。

**EA-1（AC11）。** 履歴と `CanGoBack` の持ち主を、遷移の層（`ISceneTransitions`）として書き直した。

| 場所 | 直した所 |
|---|---|
| CLI の README の `history`・`canGoBack` | 名指しの行。持ち主 |
| `SceneDirectorDebugSnapshot.cs` の `canGoBack` の引数と `CanGoBack` | 名指しの行。持ち主 |
| `06-ui.md` の FE-3 | 名指しの行。「戻る」が使う口 |
| `SceneDirectorDebugSnapshot.cs` の型の説明・`history` の引数・`History` | 検索で見つけた。履歴の正本を遷移の層と書いた。`History` の「遷移の途中や失敗の後にも entry がありうる」は旧い `SwitchScene` の時の振る舞いだったので、05 章と同じ今の規則にした |
| `ScenesDebugCommand.cs` の型の説明 | 検索で見つけた。履歴が `SceneDirector` の物とも読めた |
| `23-camera-system.md` の P-4 | 検索で見つけた。「画面遷移（SceneDirector）」を `ISceneTransitions` にした |

検索は、AC11 の対象の全部で 2 つ行った: 名前 `GoBack`・`ClearHistory`・`CanGoBack`（大文字と小文字を分けない）の全件と、同じ行に `Director` と履歴・遷移の語が在る文の全件。残した行は、上の「名前の検索で残した行」に足した。

**EA-2（AC6）。** (1) `SceneTelemetry_WritesLifecycleWithoutInventedFlatValues` は、段に文字列の `"Joined"` を渡し、言明を base と同じ `"Joined"` へ戻した。base との差は、消えた enum の値を文字列で渡す事だけである。(2) 「test の差分」に、旧い側の比較の行を消した test の全件の表を足した。旧い入口を呼ばない test で、base から変わった物も全部見直した。言明が変わった物は、AC6 の 3 つの例外の中だけだった。

確かめた事（T1。Windows、Unity 6000.6.9f1、`-WithGraphics`。修正の commit と同じ内容の作業中の tree で流した。判定の証拠ではない。原記録はこの checkout の `TestResults/ea-t1`）: `SceneDirectorTelemetryTests` の 20 件すべて passed。Unity は自分で終了した。

機械検査: `contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0。`docs-audit.ps1` は errors 0・warnings 7（harvest の時期の知らせ）。

流していない物: ほかの class、判定用の限定 run の取り直し、§5.3 の patch の run、AC9・AC10、全回帰。

### 差し戻しの修正（4 巡目、2026-12-27。判定 C の取り直しの R-1）

直したのはこの文書だけで、implementation head は動かしていない。「test の差分（AC6・AC7）」を、目で拾った一覧から、母集合の全件を載せる 5 つの表と、返す物の表へ書き直した。R-1（`EditorSnapshotCandidateIntegrationTests`）と、一緒に採用した 2 件（`AddScene_Progress_ReportsAllPhases`・`SceneTransitionsBoundaryTests`）も載せた。

**確かめ方。** 母集合は、判定 C の `ac6-method-diff.txt` の PART2（91 件）と `ac6-caller-diff.txt`（144 件）の和である。PART2 は全部 `ac6-caller-diff.txt` に含まれるので、和は 144 件。script と出力は、この checkout の `TestResults/b4-table/` に在る（`population.py` が母集合と全差分を、`check.py` が照合を、`check.txt` に結果を書く）。照合したのは次の 5 つ。

| 照合 | 結果 |
|---|---|
| 母集合の member で、表に対応の無い物 | 0 件（144 件中） |
| 表に在って、base にも今の code にも無い名前 | 0 件 |
| 消えた・改名した 53 件で、行き先か理由の無い物。行き先が今の code に無い物。消したと書いて残っている物 | どれも 0 件 |
| 表 1・表 3 の形の名前で、§5.2 に無い物 | 0 件 |
| 表 1・表 3 の 69 件で、形の名前と、差分に在る印（足した log の期待、`WhenEnded` の待ちなど）の食い違い。表 5 で言明の行に差が在る物 | 食い違い 7 件、表 5 は 3 件。全部を読み、表の誤りは無かった（下） |

144 件の内訳は、表 1 が 57、表 2 が 22、表 3 が 11、表 4 が 12、表 5 が 40、返す物が 2（2 つの表に在る物は、番号の小さい方で数えた）。食い違いの 7 件は、`first` という名前の `Add` の待ちなどを撤去の待ちと数えた物が 4、「場面から作り直す」の中の `ParentRemoved` を数えた物が 2、log の文だけの差が 1 である。表 5 の 3 件は、読む先（`CanGoBack`）と、比べる値の型だけの差で、表に書いてある。形の印の照合に入れていないのは、「撤去の解放の失敗の例外の型」「Ready の後に遅れて始まる撤去」「書き手の無くなる段」「場面から作り直す」の 4 つで、差分を読んで当てた。

**直さずに返す物: 2 件。** `MemoryAlertFailure_*` と `RunBodyFailureClockCase` の、警告の購読者が投げる場面。内容は「test の差分」の最後の表に在る。形に押し込まずに返し、owner の判断で revision 2 の形になった。

機械検査: `docs-audit.ps1` は errors 0・warnings 7（harvest の時期の知らせ）。`contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0。

流していない物: Unity の test。この文書だけの変更なので、票のとおり流していない。

## 7. Phase C

### 発見 C（2026-12-27）

- 種別: 発見。GO / NO-GO は書かない。
- 対象: implementation base `3e4334aa57af809cb94cedfc8d94297ba461b911` から implementation head `43ccf17f403486a7bda83850e3b5048e0a7b7bf3` までの差分。始める時に、head より後の commit の差がこの文書だけである事を確かめた。
- 使った入力: 上の差分と、この文書の §2・§3・§5・§6。evidence bundle は使っていない。
- 担当・モデル: Claude Opus 5.6（Anthropic）。計画の起草・A2 と同じ系列なので `独立性制約あり`。
- 方法: code と文書の読み取りだけ。Unity は起動せず、patch も当てていない。下の「赤になる」「赤にならない」は、全部 code の読みである。

#### 現在の問いを阻害する findings: 1 件（Phase B へ戻す）

| ID | severity / category | 違反する条件 | 根拠 | 採否・bucket |
|---|---|---|---|---|
| C-F1 | P2 / semantic / unique | AC12（I2）の前半「祖先の引き継ぎが起きる取り下げで」と、§5.3 の P12 | `SceneDirectorTelemetryTests.AncestorHandover_WritesOneLoadRowPerRequest` では、祖先の引き継ぎが起きない。P12 を当てても緑のままである | 採用。test の修正が要る。修正 commit は未定 |

製品の code は正しく見える（`HandOverSurvivingAncestors` は `SuppressLoadTelemetry = true` を渡している）。欠けているのは、それを守る test の場面である。引き継ぎを扱う test はほかに無い。

起きる順（P の下に `OnDemand` の C1・C2。P は PreLoad だけを `release` で止め、Unity のロードには gate が無い）:

1. C1 の手順が `LoadSceneBase("P")` で P を作り、PreLoad で止まる。C2 の手順は同じ PreLoad に合流し、`inFlight.Completion.Task` を待つ。
2. C1 を取り下げる。C1 の手順は P の PreLoad の待ちに残る。
3. `release` を開けると、C1 の側の `LoadSceneBase` が `completion.Completion.TrySetResult()` を呼ぶ。UniTask の `TrySignalCompletion` は待っている継続をその呼び出しの中で走らせるので、**C2 の手順が C1 より先に進む**。P の Unity のロードも hook も同期に終わり、P は Ready に達する。
4. その後で C1 の手順が戻り、`HandOverSurvivingAncestors` へ来る。P は `HasReachedReady` なので飛ばされ、引き継ぎの `RunGeneration` は 1 度も呼ばれない。

行は印の有無に関係なく `C1:Canceled`・`C2:Completed` の 2 本になる。§6 の「消す前の code で通る事を先に確かめた」も、引き継ぎの場面を確かめた事にはならない。

直し方の案（B が決める）: P の Unity のロードも `SceneLoadGates["P"]` で止め、`release` の後、C1 の手順が終わってから gate を開ける。C2 は P のロードで止まり、P は Ready の前なので引き継ぎが起きる。印を渡さなければ `P:Completed` の行が増えるはずである。引き継ぎが起きた事自体も言明すると、同じ空振りを防げる。直した test は、消す前の code で通る事の確認もやり直す。

#### §5.3 の patch の言明の読み

**P12 のほかの 21 本は、名指しの test が赤になる経路が code に在る。** 名指しの test は全部その名前で在る。

次の 5 本は、patch の書き方しだいで誤りが表に出ない。判定 C が patch を書く時の注意として残す。

| patch | 注意 |
|---|---|
| P2・P17 | 祖先を探す loop は `ParentCore` と `Lineage` の 2 つ在る。両方を切る |
| P8 | 閉鎖の検査が何段も在る（前の世代の終わりを待った後、生成の手順の頭、親の終わり、Factory の前後）。1 か所を消しても次の世代は作られない。Factory まで届くように切る |
| P11 | token を遷移先の `Add` へ渡す形か、`AddTo` の後で見る形にする。`Remove` の直前だけで見る形では、test の取消（遷移先のロード中）に当たらない |
| P13 | `Add` の最後の検査だけを消すと、`Remove` の中の検査が閉鎖を返す。両方を切る |

#### 名指しされた点の確認（指摘なし）

- **根の `Failure` が空になる場合に探す順:** 群の回収は、判定より先に同期で `SceneGroup.Failure` を入れる。`FindOriginalFailure` は祖先より先に自分の群を見て、群の根の「生成と片付けの終わり」も待つ。元の例外に届く。
- **取り出して空にする順:** `TakePlayerFirstScene` は待つ前に field を空にする。
- **後始末が持っていない時:** 初回 Scene を持っていなければ、撤去の段は無い。
- **close の段:** close の待ちの後は、取消を見てから field に触れる。
- **patch の無い、移した test:** 個体の無い名前の `Remove`、未定義の名前の `Add`、履歴の消去、距離政策の印が無い遷移のどれも、判定が消した後の code に残っている。
- **test の行き先（I3・AC7）:** 移した 20 件は全部在る（4 件は §6 の改名）。4 file の外で消えた名前は、全部 §6 の改名か削除の記録に対応する。
- **名前の検索（AC1・AC11）:** 残った行は §6 の表の物だけである。起動処理の `Add`・`Remove` は全部 `StartupSceneRequests` を通る。

#### 構造適合

責務マップとの違いは見つからなかった。写しは `StartupSceneRequests` に閉じ、終了の判定と後始末の順は `AbstractApplicationInitializer` に在り、`SceneDirector` の側は減っている（`Loading` 1756 → 1242 行）。行数は見込みより多い。

| file | 行数 | 判断 |
|---|---|---|
| `StartupSceneRequests.cs` | 189（見込み約 130） | 非分割妥当。結果の写しだけを持ち、増えた分は失敗を探す順と閉鎖の検査である |
| `AbstractApplicationInitializer.cs` | 1575 → 1640（見込み約 +25） | 非分割妥当。増えた分は後始末の段と終了の判定で、D5 が置き場所を決めている |

#### 機械検査

`contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0。`docs-audit.ps1` は errors 0・warnings 6（触れていない既存の文書の harvest の時期）。

#### 後続スライス・記録の入力（合否を変えない）

| ID | 内容 |
|---|---|
| C-N1 | ロードのメモリの警告の文が `AddScene memory` から `Add memory` に変わったが、§6 の「計画からの差」に無い。同じ種類の `after SwitchScene` は「観測の出力なので変えない」としていて、扱いが揃っていない。この文字列を読む tool・test は無い |
| C-N2 | §6 の比較表は「4 つの hook」と書くが、`73f0149b` の `Add_HookThrows_ReturnsOriginalException` も今の test も 3 つ（PreLoad・OnLoaded・OnStabled）である |
| C-N3 | [28 章](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) は「Ready の前の個体への `Remove` は、繰り返しても毎回 `Deferred`」と書く。締切の前の群の根では `Deferred` ではなく `CancelRequested` になる |
| C-N4 | `SampleGameUnitPlayProbe` は、ロードの途中で外された要求を以前は成功、今は失敗として記録する。検証の道具だけの差である |

- 実行したテストコマンド・テスト結果: なし（発見 C は Unity を使わない）。
- 判定必須のうち未実行: §5 の判定 C の項目の全部。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: C-F1 の順と patch の赤は、実行しては確かめていない。

### 発見 C（2 巡目、2026-12-27）

- 種別: 発見。GO / NO-GO は書かない。
- 対象: 前の head `43ccf17f403486a7bda83850e3b5048e0a7b7bf3` から implementation head `20540076d0c1223a5e0b0c16970898e1ebaba738` までの修正差分と、その影響経路。始める時に、head より後の commit の差がこの文書だけである事を確かめた。
- 担当・モデル: Claude Opus 5.6（Anthropic）。1 巡目と同じ session。`独立性制約あり`。
- 方法: code と文書の読み取り。Unity は起動していない。§6 の「差し戻しの修正」の 3 つの run は、手元の原記録の XML で件数と test 名を照合し、記録と一致した。

#### 現在の問いを阻害する findings: なし

**C-F1 は解消した。** C2 は自分の PreLoad で止まるので、P のロードへ進めない。P が Ready に達する道は、引き継いだ手順だけになった。その事も test が言明している。P12 の誤りを当てた run（`b1r-red`）では `P:Completed` の行が増えて赤、消す前の code の run（`b1r-before-removal`）では緑である。

**B1 の修正に、凍結した条件への違反は見つからなかった。**

- 合流した個体の手順が終わって起動の写しへ戻るまでは、祖先の PreLoad の失敗を渡す呼び出しの中で同期に進む。`IsLoadFailed` が読む記録は、その時点でまだ在る。
- 回収がまだ始まっていない祖先は、個体の終わりを先に待ち、その後に回収の終わりを待つ。解放の失敗で終わる時と、需要が無くなって取り消される時も、個体は終わるので抜ける。閉鎖でも抜け、写しは返す直前に閉鎖を見る。
- 前の (f) と、群の失敗 (b)〜(e) の待ちも、新しい method が引き継いでいる。元の失敗を探す順は変わっていない。
- 新しい入口の結果・順序・通知は変わらない（I2）。足した 2 つの method は読んで待つだけで、呼び手は起動の写しだけである。

#### 「待ち続ける場面」の判断: 違反ではない。後続スライスの入力（C-N5、P2）

§6 の「新しく見つけた事」の読みは code と合う。成り立つには、P 自身への別の要求が要る。起動の Scene だけが P を求めている時は、起動の Scene が終わった所で P の需要が 0 になり、P は取り消されて終わるので、待ちは抜ける。

違反としない理由:

- **原因は、このスライスより前から在る。** 取消の判定（`IsCancellation`）は implementation base と同じで、引き継ぎ（`HandOverSurvivingAncestors`）の差は印の改名だけである。P の要求が決着しない事は、この修正にも、旧い入口の削除にも依らない。I2 は破れていない。
- **D4 は、失敗した祖先の片付けの終わりまで待つと決めている。** この場面の P は片付いていない。正常に戻ると、P が残ったまま起動が先へ進む。後で起動が失敗すれば、directory の close とも重なりうる。D4 が避けると決めた形である。
- **AC3 の「正常に戻る」は、起動の Scene 自身の hook の話である。** 別の要求が出した祖先の失敗は「変わる 6」に入る。
- **I1 も破れていない。** 失敗が成功や別の失敗に見える事は無い。アプリを閉じれば待ちは抜ける。

ただし、起きた時の害は修正の前より大きい。前は起動が正常に戻り、今は起動が終わらない。直す所は写しではなく Director で、取り下げられた手順が、自分の作った祖先の失敗を回収も引き継ぎもせずに抜ける所である。失敗の観測と回収を持つスライスで扱う。

§6 のもう 1 つの「失敗していない祖先の片付けは待たない」も、D4 の範囲の外で、違反ではない。

#### 判定 C への申し送り（1 巡目の表への追加）

| patch | 注意 |
|---|---|
| P12 | 直した test で赤になる。1 巡目の「赤にならない」は解消した。これで 22 本の全部に、赤になる経路が在る |
| P4 | 待ちは `WhenGenerationSettled(instance)` と `WhenFailedAncestorsSettled` の 2 つ在る。(b) では、前者だけを消しても後者が群の回収を待つので緑のままである。両方を切る。1 巡目の表に漏れていた（その時も待ちは 2 つ在った） |
| §6 の案（失敗した祖先の片付けを待たない） | 足した 5 件は `b1r-red` で赤を確かめてある。(f) も赤になると読める。P は締切の後に失敗するので、D の手順は P の片付けを待たない |

#### 構造・機械検査

- 構造: 置き場所は適合。`WhenFailedAncestorsSettled` は PreLoad の合流の記録を読むので、写しではなく Director に置くのが正しい。`SceneDirector.Loading.cs` は 52 行増えたが、base の 1756 行より少ない。
- 文書: C-N1〜C-N3 の記述は code と合う。C-N4 は後続の入力のまま。
- `contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0。`docs-audit.ps1` は errors 0・warnings 7（harvest の時期の知らせ）。
- 実行したテストコマンド: なし。判定必須のうち未実行: §5 の判定 C の項目の全部。
- 未確認事項: 「待ち続ける場面」と、P4・(f) の赤は、実行しては確かめていない。

### 発見 C（3 巡目、2026-12-27）

- 種別: 発見。GO / NO-GO は書かない。
- 対象: 前の head `20540076d0c1223a5e0b0c16970898e1ebaba738` から implementation head `0f0df45f5d3bf71a74f83006ecdefbef0f8d7d79` までの修正差分と、その影響経路。始める時に、head より後の commit の差がこの文書だけである事を確かめた。
- 担当・モデル: Claude Opus 5.6（Anthropic）。前の巡と同じ session。`独立性制約あり`。
- 方法: code と文書の読み取り。Unity は起動していない。§6 の 2 巡目の 3 つの run（`r2-before`・`r2-noyield`・`r2-fixed`）は、手元の原記録の XML で件数・落ちた test・message を照合し、記録と一致した。

#### 現在の問いを阻害する findings: なし

**R2-1 は解消した。** 祖先の個体の終わりを待たなくなり、待つ相手は D4 が決めた `Build`・`Cleanup`・`Reclaim` だけになった。

「1 回譲れば、片付ける手順の有無が決まる」という前提は、code で確かめた。

- **回収:** 祖先の PreLoad を始めた手順は、例外を受けてから `FailGenerationAsync` を通って `ReclaimFailedGroupAsync` が `Reclaim` を立てるまで、途中で待たない。必須の子の兄弟を待つ所（`AwaitAllSettled`）は祖先の PreLoad の中に在り、合流した側へ失敗が渡るより前に終わっている。`IncrementalAlways` の子の回収も、親の PreLoad の中で済む。
- **需要が 0 になった祖先の取消:** `PublishEnd` は、要求の決着を知らせるより先に需要を評価し直す。`Cleanup` はその中で立つ。
- **祖先が自分の手順を持つ時:** `Build` が、手順と回収の終わりまでを覆う。
- **B1 は戻っていない。** 譲りを外した run（`r2-noyield`）では、足した test の普通の例外の case が赤になる。

失敗した祖先が在る時だけ、写しが戻るのは片付けの終わりから最大 1 frame 遅れうる。譲っている間に閉鎖が来ても、返す直前の閉鎖の検査が受ける。D4・D5・AC4 は、この遅れを禁じていない。

#### §8 の「決定（進行役）」について: 異議なし

**C-N5 を 2 つに分けた事は正しい。2 巡目の私の判断は、起動の写しの待ちの側で誤っていた。** 私は D4 を「祖先が片付くまで待つ」と読んだ。D4 は待つ相手を `Build`・`Cleanup`・`Reclaim` と名指ししていて、`WhenEnded` はその外である。前の head では正常に戻っていたので、修正が入れた退行でもあった。取り残された祖先への要求が決着しない事は、C-N5 のまま後続の入力でよい。

#### 「残る限界」の判断: 違反ではない

片付ける手順が無いまま、後から祖先の需要が 0 になって始まる掃除は待たない。

- D4 が待つのは、写しが戻る前に決まっている片付けである。この場面では、譲った時点で片付けがまだ決まっていない。
- この形になるのは、祖先が自分で取消の例外を投げた時だけである。普通の例外なら、手順は必ず回収へ進む。取消の例外の時は起動が正常に戻るので、directory の close は直後に来ない。
- 後の段で起動が失敗して重なる事は、起動の要求と関係の無い Scene の掃除でも起きる。根は C-N5 と同じ所に在るので、一緒に扱えばよい。

#### 判定 C への申し送り（前の巡への追加）

| patch の案 | 注意 |
|---|---|
| 失敗した祖先の片付けを待たない | 1 巡目の 5 件と (f) に加えて、2 巡目に足した test の普通の例外の case も赤になると読める。取消の例外の case は緑のままである |
| 失敗した祖先の片付けを、譲らずに読む | §6 の記述と合う。赤になるのは、足した test の普通の例外の case だけである |
| P4 | 2 巡目の注意（待ちを 2 つとも切る）は、今の code でも同じ |

#### 構造・機械検査

- 構造: 変わったのは `WhenFailedAncestorsSettled` の中だけで、置き場所・呼び手・公開の口は同じ。譲りは `DrainAndRemoveAsync` に在る形と同じである。
- `contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0。`docs-audit.ps1` は errors 0・warnings 7（harvest の時期の知らせ）。
- 実行したテストコマンド: なし。判定必須のうち未実行: §5 の判定 C の項目の全部。
- 未確認事項: 1 つ目の案の赤（足した test の普通の例外の case）と「残る限界」は、実行しては確かめていない。

### 発見 C（4 回目、`develop` の取り込み、2026-12-27）

- 種別: 発見。GO / NO-GO は書かない。差し戻しの巡には数えない（§0 の決定）。
- 対象: merge commit `cd5a1445d26e541fa8744b692f68fd44f1ee3f60`（親は `d80a3380f01c7c1a1bb13308f085190a4f334f75` と `34ef2a58da1f6779855a7e8af08aca5cabcb4dbe`）。始める時に、その後の commit の差がこの文書だけである事を確かめた。
- 担当・モデル: Claude Opus 5.6（Anthropic）。前の巡と同じ session。`独立性制約あり`。
- 方法: `git show --remerge-diff`、両方が変えた file の両側の差分、PR #345 が足した製品の code を読んだ。Unity は起動していない。§6 の run（`m345-t1` 1790 件、`m345-cds` 51 件）は、手元の原記録の XML で件数と失敗 0 件を照合した。

#### 現在の問いを阻害する findings: なし

**手を入れた所は、§6 の記録の 3 file だけである。** 許可表は、消えた method の行を外し、`SceneRequest..ctor` の引数の数を今の code に合わせただけで、許可は広がっていない。`SceneLoadPeriodTests` は呼び出しを替えただけで、言明は同じである。`SceneSystem` の下では、PR #345 の差分が 1 行も欠けずに入っている。

**PR #345 の計測と、このスライスの約束は両立する。**

| 約束 | 読んだ結果 |
|---|---|
| AC2・D4（元の例外の object） | 新しい計測は、content の Scene のロードの `finally` で記録を書く。書き込みと frame の取得は例外を外へ出さないので、元の例外は置き換わらない。個体の側の 3 つの通知も、呼び手が例外を止める |
| D4・AC4（戻る時点） | 計測は `Build`・`Cleanup`・`Reclaim` に触れず、待ちも足さない。閉じ始めの同期の区間では時計を読むだけで、記録は終わりの公開の時に書く |
| AC1・AC11（名前） | `unity/Assets`・`tools`・`protocol` で検索し直した。当たる行の数は、file ごとに取り込みの前と同じである。PR #345 が足した道具と文書に、消した名前は無い |
| AC12（`SceneLoad` の行） | `SceneLoadPeriod` は別の種類の行で、`SceneLoad` の span と `WhenEnded.Failure` を決める所には触れない |
| AC13（保留中の撤去） | 診断の写しには触れない |

**逆の向き（このスライスが計測を壊さないか）も成り立つ。** 計測が `Failed` に分ける条件は、閉じる前に失敗が記録されている事である。このスライスが書き直した所（生成の停止・失敗・回収の決定）では、どれも原因を決めてから閉じる順が、`develop` と同じである。終わりの固定の引数の型は変わったが、固定の中で閉じ始めを知らせる呼び出しは残っている。閉鎖で終わる個体を計測から外す条件も同じである。

#### 旧い入口が在るように読める文: AC11 への違反ではない

AC11 の対象は、消した名前の検索に当たる行である。票の 2 か所は名前を含まず、書いてある事も誤りではない。似た文を検索して、票に無い 2 か所も見つけた。

| 場所 | 文 | 判断 |
|---|---|---|
| `SessionSeasonControllerTests.cs:21` | 具象 `SceneDirector` の旧い入口は使わない | 今も正しい。もう無い物を「使わない」と書いているだけである |
| `SeasonMajorEventPlayTests.cs:233` | SS-2: Session の旧い Unload は、Season を後に外す | SS-2 の時の記録である。test の本体は `Remove` を使う |
| `21-scene-streaming.md:304` | 名前の旧い Unload は枝の撤去に使わない | 1 つ目と同じ |
| `SceneDirectorSceneScopedAssetLoadTests.cs:92` | 旧い Add は元の例外 | AC11 の対象の folder の外である。test の本体は `Add` を使うので、この一文は今の test の説明になっていない |

4 か所とも挙動に関わらない。判定の前に直して head を動かす理由にはならない。文書の 1 か所は Phase D の harvest で、test の comment 3 か所は、次にその file を触るスライスで直せばよい。

#### 判定 C への申し送り

**前の巡までの patch の注意（P2・P4・P8・P11・P12・P13・P17）と、P24・P25 の赤の読みは、そのまま使える。** 注意が指す code に、PR #345 は触れていない。`StartupSceneRequests`、起動の後始末、待ちの 2 か所、祖先を探す 2 つの loop、閉鎖の検査、遷移の token、引き継ぎの印は、取り込みの前と同じである。

個体の閉じ方や終わり方を変える patch では、名指しの test に加えて `SceneLoadPeriodTests` も赤になりうる。名指しの test が赤になっていれば、patch の判定は変わらない。

#### 構造・機械検査

- 構造: 取り込みで、製品の file に手で足した code は無い。依存の向き、公開の口、置き場所は両側のままである。
- `contract-audit.ps1 -BaseRef origin/develop`（`34ef2a58`）は errors 0・warnings 0。`docs-audit.ps1` は errors 0・warnings 7（harvest の時期の知らせ）。
- 実行したテストコマンド: なし。判定必須のうち未実行: §5 の判定 C の項目の全部。
- 未確認事項: PR #345 の計測の値の正しさは見ていない（PR #345 の判定の範囲）。patch の注意が今も成り立つ事は code の読みで、実行では確かめていない。

### 判定 C

**GO。** AC1〜AC14 は全部満たされている。阻害の欠陥は見つからなかった。

**この節は 1 回目の判定の記録である。** AC6 と AC11 の行は、証拠の監査の EA-1・EA-2 で覆った。今の判定は下の「判定 C（取り直し）」に在る。

- 対象: implementation base `34ef2a58da1f6779855a7e8af08aca5cabcb4dbe`、implementation head `cd5a1445d26e541fa8744b692f68fd44f1ee3f60`。run は、この文書だけが違う commit `17ea3ce95de3550b3a29b623c271228cb78c2cde` の checkout で流した（AC9 の検証用 checkout は implementation head）。2026-12-27、Windows、Unity 6000.6.9f1。
- 担当・モデル: Claude Opus 5.6（Anthropic）。実行と判断の両方。実装とレビューに関わっていない新しい session だが、実装の担当と同じ系列なので `独立性制約あり`。
- 証拠の所在: §0 の evidence bundle。

#### 受け入れ条件との対応

| # | 結果 | 証拠 |
|---|---|---|
| AC1 | 満たす | 名前の検索。型の名前、`GetMethod("AddScene")`、`SceneController`・`SceneOperations`、語としての `ReadyRemoval`・`BeforeBody` は 0 件。残る行は §6 の「残した行」の表と合う。起動処理の `Add`・`Remove` は全部 `StartupSceneRequests` を通る |
| AC2〜AC5・AC14 | 満たす | 限定 run の `StartupSceneRequestsTests`（22 method・26 case）と `BootstrapSourcePolicyTests`。P1〜P4・P13・P14・P17〜P25 で名指しの test が赤 |
| AC6 | 満たす | 限定 run と、base から head までの test の差分。変えた言明は全部、§5.2 の形か AC6 の 3 つの例外に当たる |
| AC7 | 満たす | §5.2 の表の移し先の test が、全部限定 run に在って通った。P5〜P12・P16 で名指しの test が赤 |
| AC8 | 満たす | `SceneDirectorMiscTests` の進捗の test。P5・P16 で赤 |
| AC9 | 満たす | s43a の `E1`・`E2`・`E4`・`E5` で `Title` が `ContentDirectory` から載り、log に `stable=True`。`E6` で `addTitle`・`addHpGauge` が `requested` を返し、その後に `Title`（`ContentOverlay`）と `HpGauge`（`ContentDirectory`）の load の記録。5 回とも Play の記録の error と exception は 0 |
| AC10 | 満たす | `LaunchSmoke`: receipt は `succeeded` が真で `completed`、段は `PlayerContentStage` の 10 個を順に全部、exit 0。`LaunchPlayable`: `Player content first scene: scene=Title … kind=playable stable=True`、60 秒動き続け、閉じる要求で exit 0 |
| AC11 | 満たす | 検索の全件と、`SceneTransitions` の例外の文・公開の型の comment の読み。`docs-audit` は errors 0 |
| AC12 | 満たす | 追加の 2 件が限定 run で通った。引き継ぎの行は P12 で赤 |
| AC13 | 満たす | `Capture_DeferredRemove_ShowsPendingUntilRemovalStarts` が限定 run で通った |

#### 流した物

| 項目 | 結果 |
|---|---|
| 限定 run | 2,130 件が全部通過。skip 0、compile error 0、step は `passed`、自然終了 |
| 誤った実装の patch 24 本（P1〜P14・P16〜P25） | 24 本とも名指しの test が赤。compile error は 0、強制終了は 0。message を読み、赤の理由が言明の誤りである事を確かめた。毎回元へ戻し、差分が無い事を見た |
| `ScenarioDriver.Tests.ps1` | 22 件が全部通過 |
| `contract-audit.ps1 -BaseRef origin/develop` | errors 0・warnings 0 |
| `docs-audit.ps1` | errors 0・warnings 7（harvest の時期の知らせ） |
| s43a（AC9） | driver は exit 0、全 case が 1 回目で `base=ok`。Editor の 7 回は全部自然終了 |
| `PlayerKindEndToEndTests` の 4 本（AC10） | どれも XML は 1 件 passed。`LaunchSmoke`・`LaunchPlayable` の step は `passed`。`BuildSmoke`・`BuildPlayable` の step は、log の `CS8773`（63 行ずつ。ほかの compile error は無い）で `failed`。動作確認の時と同じ |

- P5 の赤の message は「期待した log が出ない」である。XML の assert は 0 件で、要求を待つ所で例外が出て、後の言明へ進んでいない。通知の例外が生成の失敗として拾われた結果なので、言明の誤りによる赤と読んだ。
- P20・P22・P24・P25 は、誤りが表に出る case だけが赤で、出ない case は緑のままである。§7 の申し送りの読みと合う。

#### 決めた読み（合否を変えない）

- **AC10 の「6 段」:** `AbstractApplicationInitializer.RunPlayerContentSmokeAsync` の comment が、smoke の手順を括って数えた数である。receipt の `PlayerContentStage` は、同じ手順を 10 個に分けて記録する。数も中身も、計画の base から変わっていない。「全部を記録」を、10 個が順に全部在る事と読んだ。6 つの括り方がどれでも、これより緩くはならない。
- **強制終了した取得:** s43a の `P1`・`P2`（publish）と `BuildSmoke` は、成果物と記録を書いた後に既知の終了 stall になり、Harness README の条件を確かめて止めた。この 3 回は成功の証拠に数えない。AC9 と AC10 の文が問うのは Editor の Play と Player の起動で、その run（`E1`〜`E6`・`LaunchSmoke`・`LaunchPlayable`）は全部自然終了した。`BuildPlayable` も自然終了した。`driver.jsonl` は `P1`・`P2` を `forced` 偽と書くので、同じ証拠の note と合わせて読む。

#### 未実行・未確認

- `s43b2`・`s43d`・`s94a`・`SampleGameUnitPlayProbe` は**未実行**。直した文字列と呼び出しを、`SceneDirector` の公開の `Add`・`Remove`・`GetContentLoadRecord` と 1 件ずつ突き合わせて読み、引数の形が合う事だけを確かめた。
- `CS8773` の行数が過去の 57 行から増えた理由と、`LaunchPlayable` の URP の shader の警告 4 行が前から在るかは調べていない。どちらも受け入れ条件に当たらない。
- Player の Build は、`UniversalRenderPipelineGlobalSettings.asset` の書き換えと、空の親 folder の `.meta` を作業ツリーに残した。差分と一覧を証拠に写してから戻した。
- 全件の EditMode は流していない（全回帰ゲートの範囲）。

### 判定 C（取り直し）

**NO_GO。** AC6 を満たさない。§6 の表に、旧い入口を呼んでいた test の変えた言明が 1 件載っていない（下の R-1）。ほかの 13 の条件は満たされている。実行時の動作の欠陥は見つかっていない。要る直しは、この文書の表だけである。

- 対象: implementation base `34ef2a58da1f6779855a7e8af08aca5cabcb4dbe`、implementation head `c1bebb16f01e91efbb6ef68dc8f01667aabb5565`。run は、この文書だけが違う commit `04fbb070e57faf96e75249c479435ffeecc478d1` の checkout で流した。前の判定の head は `cd5a1445d26e541fa8744b692f68fd44f1ee3f60`。2026-12-27、Windows、Unity 6000.6.9f1。
- 担当・モデル: Claude Opus 5.6（Anthropic）。1 回目の判定と同じ session で、実行と判断の両方。`独立性制約あり`。
- 証拠の所在: §0 の「判定 C の取り直し」の bundle。再利用した run は 1 回目の bundle。

#### 現在の問いを阻害する findings: 1 件

**R-1（AC6）。`EditorSnapshotCandidateIntegrationTests` の変えた言明が、§6 の「test の差分」に無い。** AC6 は「旧い入口を呼んでいた test で変えた言明は、全件が §5.2 の形のどれかに当たり、表で示す」と決めている。§8 の EA-2 の (2) と同じ種類の漏れである。

- 場所: helper `ExerciseAsync` の (8)。base は `AddScene` が投げた例外そのものを受け、head は `SceneNotReadyException` を受けて `End.Failure` を取り出し、それが在る事と名前を含む事を見る。形は §5.2 の「失敗した要求の例外の型」に当たるので、中身は許された範囲にある。
- 同じ helper の (7) は、取り下げた `Add` の後に `WhenEnded` を待つ行を足した（§5.2 の「取り下げた `Add`」）。言明は同じである。
- 限定 run では通っている。

一緒に決めるとよい物（阻害とはしない）:

- `SceneDirectorMiscTests.AddScene_Progress_ReportsAllPhases` は、旧い入口を呼んでいた test で、`Completed` が 1 回である言明を足した。前から在る言明は同じである。§5 の手順 4 と AC8 に名指しされているが、§6 の表には無い。
- `SceneTransitionsBoundaryTests` は旧い入口を呼ばない test で、検査器の禁止の型の一覧から `ISceneController` と `ISceneOperations` の 2 行が消えた。言明（違反が 0 件）は同じで、消えた型の名前は IL に現れえないので、検査は弱くならない。言明の変更とは読まなかったが、§6 には書かれていない。

#### 修正差分のレビュー

- **EA-1 は解消。** 名指しの 4 行と README の `history` は、持ち主を遷移の層と書く。履歴が積まれる条件の文は、`SceneTransitions.CommitHistory` と 05 章 §5.5 に合う。
- **EA-2 の (1) は解消。** 言明は base と同じ `"Joined"` に戻り、base との差は渡す値の書き方だけである。
- **EA-2 の (2) は、名指しの test は解消。** ただし表の全体には R-1 の漏れが残る。
- 製品の `.cs` 2 つは、comment の行を除くと前の head と同じである。

#### 検証の後に変わった head への再利用

`D`（`cd5a1445..c1bebb16`。`docs/` を除く）は 6 file: `tools/DebugStudio/src/DebugStudio.Cli/README.md`、`06-ui.md`、`23-camera-system.md`、`SceneDirectorDebugSnapshot.cs`、`ScenesDebugCommand.cs`、`SceneDirectorTelemetryTests.cs`。

4 つの点検: patch が触る 6 file は `D` に無い。名指しの test は変わっていない。共有の基底・helper・asmdef・runner・`Packages/`・`ProjectSettings/` は `D` に無い。修正の元の指摘は AC6 と AC11 で、どの patch の条件でもない。取り直しは 0 本。run は、下の head と文書だけが違う `17ea3ce9` の checkout で取った。

| patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| P1 | AC2 | `Add_HookThrows_ReturnsOriginalException` | `cd5a1445` | 再利用 | 4 つの点検に全部当たらない。変わった製品の file は comment だけで、誤りから言明までの経路に届かない |
| P2 | AC4 | `Add_GroupFailure_ReturnsOriginalAfterCleanup` | `cd5a1445` | 再利用 | 同上 |
| P3 | AC4 | `Add_NecessaryChild_WaitsAncestorReady`、`Add_GroupFailure_ReturnsOriginalAfterCleanup` | `cd5a1445` | 再利用 | 同上 |
| P4 | AC4 | `Add_GroupFailure_ReturnsOriginalAfterCleanup` | `cd5a1445` | 再利用 | 同上 |
| P5 | AC8 | `Progress_ReportThrows_RequestStaysReady` | `cd5a1445` | 再利用 | 同上 |
| P6 | AC7 | `Remove_RepeatedWhileLoading_RemovesOnceAfterReady` | `cd5a1445` | 再利用 | 同上 |
| P7 | AC7 | `Reentry_DoesNotAdoptOldTarget` | `cd5a1445` | 再利用 | 同上 |
| P8 | AC7 | `DisposeDuringOldUnload_DoesNotCreateSuccessor` | `cd5a1445` | 再利用 | 同上 |
| P9 | AC7 | `NameOnlyAdd_ChildStartsAfterAncestorStabled` | `cd5a1445` | 再利用 | 同上 |
| P10 | AC7 | `UnloadNecessaryChildInWindow_GroupContinues` | `cd5a1445` | 再利用 | 同上 |
| P11 | AC7 | `SwitchScene_CanceledAfterPointOfNoReturn_CompletesTransition` | `cd5a1445` | 再利用 | 同上 |
| P12 | AC12 | `AncestorHandover_WritesOneLoadRowPerRequest` | `cd5a1445` | 再利用 | 同上。test の file は `D` に在るが、変わったのは別の test の 2 行だけで、この test・helper・SetUp は同じ |
| P13 | AC5 | `Add_ClosedWhileWaitingRemoval_ReportsClosure` | `cd5a1445` | 再利用 | 同上 |
| P14 | AC5 | `StartupFailure_ClosedDuringRemove_DoesNotReenterRelease` | `cd5a1445` | 再利用 | 同上 |
| P16 | AC8 | `Progress_CreatorWithdrawn_NoOneReceivesCompleted` | `cd5a1445` | 再利用 | 同上 |
| P17 | AC4 | `Add_AncestorOfOtherRequestFails_ReturnsAncestorException` | `cd5a1445` | 再利用 | 同上 |
| P18 | AC14 | `Remove_AlreadyLeaving_WaitsUntilRemoved` | `cd5a1445` | 再利用 | 同上 |
| P19 | AC14 | `Remove_Quarantined_ReturnsReleaseFailureWhenSettled` | `cd5a1445` | 再利用 | 同上 |
| P20 | AC5 | `StartupCancellation_TokenCanceled_IsShutdownInEveryConfiguration` | `cd5a1445` | 再利用 | 同上 |
| P21 | AC5 | `StartupFailure_ClosedDuringStep_SkipsRemainingSteps` | `cd5a1445` | 再利用 | 同上 |
| P22 | AC5 | `StartupCancellation_LiveToken_OnlyEditorCancellationIsShutdown` | `cd5a1445` | 再利用 | 同上 |
| P23 | AC5 | `StartupFailure_ClosedInDerivedCleanup_DoesNotNotifyPlayer` | `cd5a1445` | 再利用 | 同上 |
| P24 | AC4 | `Add_JoinedAncestorPreLoadFails_WaitsAncestorCleanup`、`Add_SiblingFailsUnderJoinedAncestor_WaitsAncestorCleanup`、`Add_AncestorOfOtherRequestFails_ReturnsAncestorException`、`Add_JoinedAncestorOfWithdrawnRequestFails_WaitsOnlyForRunningCleanup` | `cd5a1445` | 再利用 | 同上 |
| P25 | AC4 | `Add_JoinedAncestorOfWithdrawnRequestFails_WaitsOnlyForRunningCleanup` | `cd5a1445` | 再利用 | 同上 |

| patch の外 | 扱い | 理由 |
|---|---|---|
| AC9（s43a）・AC10（Player の Build と起動） | 再利用 | 製品の code は comment だけの差で、道具・設定・資産は `D` に無い |
| `ScenarioDriver.Tests.ps1` | 再利用 | 道具とその test は `D` に無い |
| 限定 run、`contract-audit`、`docs-audit`、AC1・AC11 の検索、AC6 の差分 | 取り直し | 票の指定 |

#### 流した物

| 項目 | 結果 |
|---|---|
| 限定 run の 1 回目 | 2,130 件が全部通過。XML の完成の後に既知の終了 stall になり、見張りが Harness README の条件を確かめて止めた（`stall-note.json` は証拠に在る）。**成功の証拠に数えない** |
| 限定 run の 2 回目（同じ head・同じ filter） | 2,130 件が全部通過。skip 0、compile error 0、step は `passed`・exit 0、**自然終了**。test の集合は 1 回目の判定の限定 run と同じで、名指しの test が全部在る |
| `contract-audit.ps1 -BaseRef origin/develop` | errors 0・warnings 0 |
| `docs-audit.ps1` | errors 0・warnings 7（harvest の時期の知らせ） |

票の「1 回」に対して 2 回流した。止めた取得を通過にできる例外は全回帰ゲートだけで、判定 C には広げないと README が決めているためである。

#### 受け入れ条件との対応

| # | 結果 | 証拠 |
|---|---|---|
| AC6 | **満たさない** | R-1。base と head の test 53 file を member ごとに比べた。切り出しが code を取りこぼしていない事も確かめた。旧い入口を直接には呼ばない member で言明が変わった物は、例外の (2) と (3) のほかには、旧い入口を呼ぶ test が使う helper（`SceneTelemetryOffTests` の組立の回数。§6 の表に在る）だけだった。§6 の「比較の行を消した test の全件の表」の各行は base との差分に合い、その表の対象の file に漏れは無い |
| AC11 | 満たす | `GoBack`・`ClearHistory`・`CanGoBack` と、`SceneDirector` を履歴や遷移と並べて書く行を、対象の全部で検索して全件を読んだ。消えた物を今も在ると述べる行は無い。残る旧い姿は、§6 の「残した行」に理由つきで載る 21 章の履歴と 15 章の見積もりの表だけである |
| AC1 | 満たす | 検索を取り直した。結果は 1 回目と同じ |
| AC2〜AC5・AC7・AC8・AC12〜AC14 | 満たす | 限定 run の 2 回目と、再利用した patch の run |
| AC9・AC10 | 満たす | 再利用した run |

#### 未実行・未確認

- 1 回目の判定の「未実行・未確認」は、そのまま残る。
- `develop` は `69724edd` まで進んでいるが、票のとおり取り込んでいない。

### 判定 C（AC6 の判定し直し）

**GO。** revision 2 の形で AC6 を満たす。ほかの 13 の条件は前の 2 回の結果をそのまま使うので、14 の条件が全部満たされた。

- 対象: implementation base `34ef2a58da1f6779855a7e8af08aca5cabcb4dbe`、implementation head `c1bebb16f01e91efbb6ef68dc8f01667aabb5565`、引き継いだ commit `3e289ba3c92b00271f05d8c2ef1ae58b35babedf`。2026-12-27。
- 担当・モデル: Claude Opus 5.6（Anthropic）。前の 2 回と同じ session で、実行と判断の両方。`独立性制約あり`。
- 使い回し: implementation head から引き継いだ commit までに変わったのは、この文書だけである（`D` は空）。patch・run・ほかの条件は、前の節の表のまま使う。Unity は流していない。
- 証拠の所在: §0 の「判定 C の AC6 の判定し直し」の bundle。

#### 前の 2 回の見落とし

前の 2 回の判定は、`MemoryAlertFailure_PreventsLoadAndUnloadRecords` と `RunBodyFailureClockCase` の 2 件が、当時の 9 つの形に当たらない事を見落とした。取り直しの節は AC6 の問題を R-1 の 1 件だけとしたが、足りなかった。2 件は進行役の側が見つけた。今回は件数の照合で済ませず、母集合の全件の差分を読んだ。

#### 照合

| 見た物 | 結果 |
|---|---|
| 母集合 144 件と §6 の表の対応 | 全件が、5 つの表か警告の 2 件の表のどれかに在る。対応の無い物は 0 件。進行役の script は使わず、別の script で照合した |
| 表 1・表 3 | 全件の差分を読んだ。形の名前と補足は差分に合う。読みが要った 2 件は下に書く |
| 表 2 | 消した言明と足した言明は差分に合う。「無し」の行は、同じ場面の新しい入口の言明が残っている物か、見る対象の組立ごと消えた物（`SceneTelemetryOffTests`）である |
| 表 4 | §5.2 に名指しの物だけである |
| 表 5 | 差は、呼び出しの置き換え、読む先、比べる値の型、説明の文だけで、見ている中身は変わっていない |
| 警告の 2 件 | revision 2 の形の文に合う。当てはめたのは名指しの 2 件だけである |
| 旧い入口を直接には呼ばない member の差分 69 件 | 言明が変わった物は、例外の (2)(3)、消えた test の helper、表 2 に在る `SceneTelemetryOffTests` の helper だけである。残りは書き方と引数の減少 |

- **`Capture_AfterSwitchFailsPastPointOfNoReturn_HistoryUnchanged` の当てはめは正しい。** base は旧い `SwitchScene` が `InvalidOperationException` を投げる事を、head は遷移の層の `Switch` の結果が `Failed` である事を、履歴を見る前の前提として見る。旧い入口の結果を見る言明を消し、新しい入口の結果を見る言明を足した物なので、表 2 に入る。履歴の言明は変わっていない。
- **`DirectorCloseEmitsNoCutPhase` と `ReleaseSceneFailureEmitsNoFinalPhase`（表 1）は、9 つの形に当たる。** 撤去の途中で閉鎖し、片付けが例外を投げる場面で、その例外が base では呼び手へ、head では log へ 1 回出る。行き先が変わる点は警告の 2 件に似るが、こちらは要求（`Remove`）が閉鎖で失敗し、その元の例外が 1 回 log されるので、「失敗した要求の log」の文のとおりである。警告の 2 件は、要求が失敗しないか、log に出るのが要求の失敗の元の例外ではないので、この形に当たらなかった。段の行と終わりの理由の言明は同じである。
- **消す前の code の run は、消す前の code の物である。** `b1r-before-removal` の stack が指す `LogUnlessClosed` の行番号は `a682ff4b` の物で、消した後の code の行番号とは違う。警告の 2 件と上の 2 件は、この run で今の形のまま通っている。どちらの例外の行き先も、このスライスが新しい入口の動作を変えた結果ではない。

#### 阻害しない指摘

どれもこの文書の書き方で、判定を変えない。

- §6 の導入の「§5.2 の 9 つの形の名前」は、revision 2 の 10 と合わない。
- §6 の警告の節は `b1r-before-removal` を「`a682ff4b` で流した」と書くが、正確には、直した `AncestorHandover_*` を足した物である（§6 の 1 巡目の表には、そう書いてある）。
- `LastPhaseClosesOncePerInstance` は撤去の手順の終わりを待つ行も足したが、表 1 の行には書かれていない。言明は同じである。
- 上の閉鎖の 2 件が使う helper `IgnoreClosure` は、受け取ってよい例外を元の例外から `SceneReleaseFailedException` の中身へ変えた。形は「撤去の解放の失敗の例外の型」で、表には test の名前だけが在る。

#### 未実行・未確認

- 前の 2 回の「未実行・未確認」は、そのまま残る。
- `contract-audit.ps1 -BaseRef origin/develop` は errors 0・warnings 0、`docs-audit.ps1` は errors 0・warnings 7（harvest の時期の知らせ）。
- 監査の担当の確認と全回帰ゲートは、この判定の後に行う。

### 全回帰ゲート

**通過（`6dde2cc09f64d9e28f1956946ffc382de5ae08d4`）。** 適用除外なし。

- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -OutputRoot <出力先> -WithGraphics`（空 filter、EditMode、描画あり）。2026-12-27、Windows、Unity 6000.6.9f1。
- step: `status=passed`、`exitCode=0`。Unity は自分で終了した（停止なし）。所要 41 分 48 秒。
- XML: total 6,166、passed 6,099、failed 0、inconclusive 0、skipped 67（全部 `Explicit`）、root の result は `Passed`。
- 受容した失敗: なし。

## 8. Phase C'

### 独立レビュー（検証の前。1 巡目、2026-12-27）

- 対象: implementation base `3e4334aa57af809cb94cedfc8d94297ba461b911` から implementation head `43ccf17f403486a7bda83850e3b5048e0a7b7bf3`。
- 担当・モデル: Claude Opus 5.6（Anthropic）、実装に関わっていない新しい session。実装の担当と同じ系列なので `独立性制約あり`。
- 入力: 凍結した計画（`e09ca00f`）、Phase B の実装結果（`06af379f` の §6）、この文書を除いた完全な差分、head の source、T1 の生の結果。発見 C の所見、動作確認の結果、PR は渡していない。入力の状態は `未保存`（進行役の手元の folder だけ）。
- この節は、報告を進行役が要約して写した。方法は読み取りだけで、実行による確認はしていない。

#### 現在の問いを阻害する指摘: 1 件（Phase B へ戻す）

**B1. 祖先の PreLoad に合流した起動の Scene は、祖先の片付けを待たずに戻る。** 違反する条件は D4 の「元の失敗を祖先が持つ時は、その祖先の『生成と片付けの終わり』も待つ」と I1。起動の Scene が必須の子なら AC4 の (b) にも当たる。

1. 別の要求が親 P を足し、P の `OnPreLoaded` が途中で止まっている間に、起動処理が子 C を足す。C は未登録で、群も持たない。
2. C の手順は P の PreLoad に合流して待つ（`SceneDirector.Loading.cs` の `LoadSceneBase`）。P は C の手順の `created` にも `touched` にも入らない。
3. P の `OnPreLoaded` が例外を投げると、合流者へ例外を渡す所で、P の回収より先に C の続きが走る。
4. C の `FailGenerationAsync` は「登録の前の失敗」の分岐へ入り、元の例外を C 自身の `Failure` に付けて終える。
5. `StartupSceneRequests.FindOriginalFailure` は C 自身の `Failure` を見つけるので、祖先を待つ分岐に入らず、P の回収の前に戻る。

返る例外の object は正しく、破れているのは戻る時点だけである。起動の失敗の後始末の directory の close が、P の解放と重なりうる。P の hook が自分で取消の例外を投げた時は、P の片付けの途中で正常に戻る。旧い入口も待っていなかったと読めるので、退行ではなく、凍結した約束の未達である。手順 5 の時点では P の `Failure` も空なので、祖先の `Failure` を探す範囲を広げるだけでは直らない。

進行役が同じ code を読んで、上の順を確かめた。発見 C はこの場面を指摘していない。

#### 後続スライスの入力・読み方の確定（合否を変えない）

- `ScenePair.PendingUnload` が、`false` を書くだけの別名として残っている。
- AC1 の `ReadyRemoval` は、部分一致で探すと `ShouldDeferReadyRemoval`・`RunReadyRemoval` に当たる。§5.2 のとおり語の単位で読む。
- AC6 の例外 (3) は許可表の行を「消す」と書くが、引数の数が変わった行の書き換えも在る。許可の範囲は広がっていない。
- 祖先が外された時の例外の文は、子が Ready で決着した後だと理由が空になりうる。型は計画どおりである。
- 遷移の警告の `after SwitchScene` と、Add の側の `Add memory` で、名前の扱いが揃っていない（C-N1 と同じ所）。

#### 残るリスクと、見られなかった範囲

- 閉鎖が祖先の待ちの間に来ると、`Add` は待っている hook が戻るまで戻らない（D5 は戻る時点を問わない）。
- 丸ごと消した旧い test の本文は 1 件ずつは読んでいない。`04-app-startup.md` の差分は軽く見ただけである。

### 独立レビュー（検証の前。2 巡目、2026-12-27）

- 対象: 前の head `43ccf17f403486a7bda83850e3b5048e0a7b7bf3` から `20540076d0c1223a5e0b0c16970898e1ebaba738` までの修正差分とその影響経路。
- 担当・モデル: 1 巡目と同じ session（Claude Opus 5.6）。`独立性制約あり`。
- 入力: 修正差分、変わった file の今の版、B1 への決定と実装の担当の記録（B1 に関わる所だけ）、直す前と直した後の run の生の結果。発見 C の所見は渡していない。入力の状態は `未保存`。
- 方法は読み取りだけで、実行による確認はしていない。この節は進行役が要約して写した。

**B1 は解消した。** 1 巡目の順序で、写しは祖先の回収の終わりまで待つ。

#### 現在の問いを阻害する指摘: 1 件（Phase B へ戻す）

**R2-1. 進める手順の無くなった祖先を、起動の写しが終わりなく待つ。** 違反する条件は D4。表は、元の失敗が取消の例外なら正常に戻ると決め、待つ相手を祖先の `Build`・`Cleanup`・`Reclaim` と決めている。修正が足した `WhenEnded` の待ちは、その外に在る。

1. 要求 C1 が、まだ居ない親 P を手順の中で作る。P 自身の `Build` は無い。P の `OnPreLoaded` が途中で止まる。
2. 別の要求が P に合流し、起動処理が P の別の子 C を足す。
3. C1 が取り下げられる。P には需要が残るので、P の群は取り消されない。
4. P の `OnPreLoaded` が自分で取消の例外を投げる。C の手順は失敗と読み、写しは P を失敗した祖先に選んで `WhenEnded` を待つ。
5. C1 の手順は同じ例外を取消と読むので、P を回収も引き継ぎもしない。P は `PreLoading` のまま残り、`WhenEnded` は決着しない。起動の flow はそこで止まり、Player の receipt も出ない。

前の head は同じ筋で正常に戻っていた。`WhenEnded` を外すだけでは B1 が戻るので、回収がまだ始まっていない時と、回収する手順がもう無い時を分ける。

#### 決定（進行役）

- **R2-1 は採用し、このスライスで直す。** 発見 C の 2 巡目は同じ場面を後続の入力（C-N5）とした。分かれたのは、起動の写しの待ちの読みである。D4 は待つ相手を `Build`・`Cleanup`・`Reclaim` と決めていて、この場面にはどれも無い。待ちはこのスライスの修正で入ったので、後続へは送らない。
- **取り残された祖先への要求が決着しない事は、C-N5 のまま後続の入力にする。** implementation base からの振る舞いで、直す所は Director である。独立レビューも同じ分け方をした。

#### 後続スライスの入力（合否を変えない）

- 失敗した祖先の上に、その祖先のためだけに作られた祖先が居る時、その掃除が起動の後始末と重なりうる。失敗を持たない祖先なので、D4 の待ちの外である。

### 独立レビュー（検証の前。3 巡目、2026-12-27）

- 対象: 前の head `20540076d0c1223a5e0b0c16970898e1ebaba738` から `0f0df45f5d3bf71a74f83006ecdefbef0f8d7d79` までの修正差分とその影響経路。
- 担当・モデル: 前の巡と同じ session（Claude Opus 5.6）。`独立性制約あり`。
- 入力: 修正差分、変わった file の今の版、R2-1 への決定と実装の担当の記録、`r2-before`・`r2-noyield`・`r2-fixed` の生の結果。発見 C の所見は渡していない。入力の状態は `未保存`。
- 方法は読み取りだけである。この節は進行役が要約して写した。

**R2-1 は解消し、B1 は戻っていない。現在の問いを阻害する指摘は 0 件。**

- 待つ相手は、D4 が決めた `Build`・`Cleanup`・`Reclaim` だけになった。1 回の譲りで足りる事は、祖先の失敗が合流した側へ届く経路を 5 つに分けて確かめた。
- §6 の「残る限界」は、D4・AC4・常時契約のどれにも違反しない。根は C-N5 と同じで、一緒に扱う。
- 後続の注意: 1 回の譲りで足りるのは、失敗を渡す手順が途中で待たずに回収を立てるからである。後のスライスがその間に待ちを足すと、起動の写しは早く戻る。`Add_JoinedAncestorOfWithdrawnRequestFails_WaitsOnlyForRunningCleanup` の普通の例外の case が見張りになる。
- 見られなかった範囲: 実行による確認の全部。今の head では、広い範囲の run をまだ見ていない。

### 独立レビュー（検証の前。`develop` の取り込みの確認、2026-12-27）

- 対象: `0f0df45f5d3bf71a74f83006ecdefbef0f8d7d79` に `develop` の `34ef2a58da1f6779855a7e8af08aca5cabcb4dbe` を取り込んだ `cd5a1445d26e541fa8744b692f68fd44f1ee3f60`。
- 担当・モデル: 前の巡と同じ session（Claude Opus 5.6）。`独立性制約あり`。
- 入力: 手で直した所の差分、`develop` の側の差分、新しい base からの差分の全体、変わった file の今の版、`m345-t1`・`m345-cds` の生の結果。発見 C の所見は渡していない。入力の状態は `未保存`。
- 方法は file の照合と読み取りだけである。この節は進行役が要約して写した。

**現在の問いを阻害する指摘は 0 件。**

- 前の巡で読んだ file に `develop` の差分を当てた結果と、今の file を比べた。違ったのは、手で直した 2 つの test だけだった。取り込みで落ちた変更も、紛れ込んだ変更も無い（`protocol/` の 5 file は照合していない）。
- 両方が触れた製品の code で、終わりの値・要求の決着の順・祖先の片付けの待ちは変わっていない。計測の例外は外へ出ない。
- 残るリスク: 取り込んだ後の run に、`Bootstrap` と SampleGame の test は入っていない。判定 C の限定 run が見る。

**旧い入口が在るように読める文（§7 の 4 回目）の決定（進行役）:** 判定の前には直さない。AC11 への違反ではなく、挙動にも関わらない。`21-scene-streaming.md` の 1 か所は Phase D の harvest で直し、test の comment 3 か所は、次にその file を触るスライスで直す。

### 証拠の監査（検証の後。1 巡目、2026-12-27）

- 対象: implementation base `34ef2a58da1f6779855a7e8af08aca5cabcb4dbe`、implementation head `cd5a1445d26e541fa8744b692f68fd44f1ee3f60`、判定 C と同じ原記録。
- 担当・モデル: 新しい session（Claude Opus 5.6）。実装・レビュー・判定に関わっていないが、同じ系列なので `独立性制約あり`。
- 入力: §0 の blind bundle。判定 C の結論と、ほかのレビューの所見は渡していない。この節は進行役が要約して写した。

**阻害の指摘は 2 件。** 実行時の動作の欠陥は見つかっていない。AC1〜AC5・AC7〜AC10・AC12〜AC14 は、証拠が満たしている。

| ID | 破られる条件 | 指摘 |
|---|---|---|
| EA-1 | AC11 | 消えた `SceneDirector` の `GoBack`・`CanGoBack` を、今も在る物として述べる行が 4 つ残る: CLI の README の 140 行、`SceneDirectorDebugSnapshot.cs` の 35 行と 90 行、`06-ui.md` の 392 行。AC11 の検索の出力は、この 2 つの名前を検索していなかった |
| EA-2 | AC6 | (1) 旧い入口を呼ばない `SceneTelemetry_WritesLifecycleWithoutInventedFlatValues` の言明が `"Joined"` から `"Canceled"` に変わった。許した 3 つの例外に当たらない。(2) `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady` は、旧い `AddScene` の例外の言明が `Rejected`・`ParentLeaving` の言明に変わったが、§6 の表に無い |

残るリスク（合否を変えない）:

- 1 つの test が場面を順に見るので、patch の run は最初の赤で止まる。P2 の (d)(e)、P18 の (c)(d)、P19 の (g)、P21 の close を待つ場面は、個別に赤になった事を示していない。
- P5 の赤は「期待した log が出ない」で、個体が使えなくなる言明が落ちた事は直接は読めない。
- AC14 の (a) の test は、戻った直後ではなく、台帳から消えるのを待ってから見る。code の順では、戻った時には居ない。
- P24 の言明は取消の例外の case を除くが、その 2 case も赤になった。

後続の入力: `15-telemetry-v2.md` の見積もりの表に、消えた `SceneDirector.Transitions` が残る（過去の計画の表）。Phase D の harvest で見る。

#### 突き合わせと決定（進行役）

判定 C は AC1〜AC14 を全部「満たす」とし、監査は AC6 と AC11 を「満たさない」とした。原文と code で確かめ、**2 件とも監査の指摘を採用する。** 判定 C の AC6 と AC11 の行は、修正の後に取り直す。ほかの 12 の条件の判断は一致している。

- **EA-1:** 採用。4 行とも head に在り、宣言は無い。README の `history` の行も、履歴の持ち主を `SceneDirector` と述べるので一緒に直す。
- **EA-2 の (1):** 採用。例外は増やさない。この test は、渡した段の文字列がそのまま書かれる事を見る物で、enum の値は要らない。`SceneTelemetry.Observation` は文字列を受けるので、`"Joined"` を直接渡せば、言明を変えずに通る。`Joined` は過去の記録に残る段の名前である（D6）。
- **EA-2 の (2):** 表の漏れとして採用。読みは次のとおりに確定する: 旧い入口の結果だけを見る言明を、旧い入口と一緒に消す事は「変えた言明」ではなく「消した言明」で、代わりに新しい入口の結果を見る言明を足す事は「足した言明」である。どちらも表に 1 件ずつ載せる。同じ保証（閉じ始めた祖先の下の `Add` は受けない）を新しい入口で、理由まで見るので、条件は緩まない。

### 証拠の監査（2 巡目、2026-12-27）

- 対象: implementation head `c1bebb16f01e91efbb6ef68dc8f01667aabb5565`。
- 担当・モデル: 1 巡目と同じ session（Claude Opus 5.6）。`独立性制約あり`。
- 入力: §0 の 2 巡目の blind bundle。判定 C の結論と、ほかのレビューの所見は渡していない。この節は進行役が要約して写した。

**阻害の指摘は 0 件。** EA-1 と EA-2 は解消し、受け入れ条件は 14 件とも満たす。

- **修正差分:** 違うのは 6 file だけで、製品の code は comment だけの差である。
- **再利用:** patch 24 本と AC9・AC10・`ScenarioDriver.Tests` の再利用は、flow.md の規則に合う。
- **AC6:** 自前の切り出しで全 member を比べ、表に無い言明の変更は見つからなかった。revision 2 で足した形の 2 件が、消す前の code でも同じ動作だった事も、run の原記録で確かめた。
- **AC11:** 検索の 127 行が、自分の検索と一致した。
- 後続の入力: §6 の表 3 に、`UndefinedIdentityUsesExistingAdmission` の改名の行が無い。AC6 の違反ではない。
- 残るリスク: 1 巡目の 4 つは変わらない。観測の警告の受け手の例外に頼っていた呼び手が製品に在るかは、監査では調べていない。
- 見られなかった範囲: run の commit と head の差が計画の文書だけである事は、package の記述に依る。進行役は、push の前に毎回 `git diff --name-only` で確かめている。

#### 突き合わせと決定（進行役）

判定 C と監査は、14 の条件の判断が全部一致した。阻害は残っていない。後続の入力とされた改名の行は、§6 の表 3 に足した。`develop` は `19a8fcc3` まで進んだが、CI と test の見張りの道具だけで、同じ file も衝突も無いので取り込まない。

## 9. Phase D

- C / C' の突合: 14 の受け入れ条件の判断が全部一致した（§8）。
- マージ判断: owner の指示（§0）。全回帰ゲートの通過で条件を満たした。
- Evidence: 全回帰ゲートの記録と、独立レビュー・証拠の監査の報告の原文を `evidence stage` でローカルに固定し、`fetch` で全 file の一致を確かめた。判定の入力は §0 の bundle に在る。清掃 job の状態は `passed`。
- 取得案内: 判定を行った PC の利用者領域の `OneStarMaker/handoff-guides/scene-old-entry-removal/` に在る（`full-regression/guide.json` を足した）。worktree の中には無い。
- harvest: この版の次の commit で行い、この文書を削除する。
