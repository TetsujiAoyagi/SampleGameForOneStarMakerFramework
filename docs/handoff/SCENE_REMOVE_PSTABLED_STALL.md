# Scene System SS-4a: ロード中に外した個体の OnStabled が投げると撤去が終わらない順を、寿命の契約のまま直す（slice）

## 0. メタデータ

- type: `slice`
- status: `D`（保存・引渡し確認は済んだ。次の commit で harvest し、この HANDOFF を削除する）
- branch: `claude/scene-remove-pstabled-stall`（`develop` の `0bca1e21` から）
- implementation base commit: `0bca1e21`（PR #306 のマージ後の `develop`。code の行番号は全部この commit の物）
- implementation head commit: `7474a93f`
- A3 凍結記録: owner（root）、2026-12-20、対象 revision 1。根拠: 統合案（`09867171`）への外部計画レビュー（PR #312 のコメント、2026-12-19T19:50Z）が「A3 凍結可。D-1 に阻害事項なし」と返し、owner が「外部レビューして blocker なし。凍結しよ」と指示した（会話の指示）。凍結の時に足したのは、同じレビューが勧めた P2 の言明の変更先と D-1 の原因の決定の説明（§5.1 の「外部計画レビュー」）と、この §0 だけで、条件の意味・合否は変えていない
- risk: `high`（撤去の所有と寿命の調停（失敗の回収が誰の終わりを待つか）と、並行する撤去の間の所有を変える）
- owner: root（依頼者）
- created: 2026-12-20
- expires: 2027-01-31、または Phase D の harvest
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md` §5.14 の「確かめていること」（足した test class の名前だけ。契約の本文は変えない）、`docs/handoff/SCENE_SYSTEM_PROGRAM.md` §9 の SS-4a の完了の記録
- 由来: SS-4 の HANDOFF（branch `claude/ss4-transition-contract` の `docs/handoff/SCENE_SYSTEM_SS4_TRANSITION_CONTRACT.md`）の I4・D-10・§4 の「GO までの道」。SS-4 の Phase B の最初の実測で、AC25 の (a)（遷移の層の `Switch(P, Y)` を `P` の `OnStabled` から出す）が止まった。SS-4 はこの slice が `develop` に入るまで判定 C へ進まない（SS-4 の §0 の票）
- Phase A snapshot の取得案内・状態: 不要（判定 C の照合 script・機械向けの期待値を持たない。凍結する入力は tracked の HANDOFF だけ）
- Phase B result snapshot の取得案内・状態: 不要（判定 C は自分の run の XML で判定する。B の base 実測と T1 の生の結果は作業の checkout の `TestResults/`（git 管理外。`ss4a-b1-base`・`ss4a-b2-t1`・`ss4a-b3-t1extra`・`ss4a-b4-xi1`）にあり、正本にしない。§6 に要約した）
- evidence bundle の取得案内・状態: 確認済み（判定 C の担当が Artifact Storage の task `ss4a-pstabled-stall` に stage、locality `local`、送信側の別 process の fetch で確かめた。取得案内は主の checkout の `artifacts/handoff-guides/ss4a-pstabled-stall/judge-c-evidence-7474a93f.md`（git 管理外））
- C' blind bundle の取得案内・状態: 確認済み（同じ task に stage、locality `local`、別 process の fetch で確かめた。取得案内は同じ directory の `cprime-blind-7474a93f.md`。中身は凍結した計画（`21ae45f8` の HANDOFF）、`7474a93f` の HANDOFF の §6 だけ、完全 diff `0bca1e21..7474a93f`（この HANDOFF を除く）、B の T1 の生の結果。発見 C・判定 C・外部レビューの所見は入れていない）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（進行役が準備し、マージの判断は owner）。Phase C の全工程は済んだ: 判定 C の GO（§7）、証拠の監査の PASS（§8）、外部実装レビューの所見の到着と阻害の指摘なし（§7）、判定 C と証拠の監査の突き合わせ（§8）、全回帰ゲートの通過（§7 の「全回帰ゲート」。implementation head `7474a93f`、step `passed`・exit 0、XML 4509 / 4452 / 0 / 57・root `Passed`、自然終了）。
  - する事（進行役）: PR #312 の状態ブロックを最終の head に合わせて更新し、本文に C / C' の結果と全回帰ゲートの通過を要約して、owner にマージの判断を 1 回まとめて渡す。マージの後は `review-evidence.md` の「Phase D の保存・引渡し確認」（採用した Evidence の保存と取得案内の引渡しの確認、`evidence schedule status` が `passed`）、§0 の harvest to への反映、この HANDOFF の削除、owner の完了の指示を受けた `workflow-task.ps1 end`、依頼範囲の後始末（判定 C と全回帰ゲートの worktree `D:/repositories/unity/osm-v/ss4a-j` と run の出力 `D:/repositories/unity/osm-v/ss4a-j-out`）へ進む。
  - 全回帰の流し直しの要否: 全回帰ゲートを通した head は `7474a93f`。マージする head までの差分（`git diff --name-only 7474a93f <マージする head>`）が文書と HANDOFF だけなら流し直さない（`flow.md` の「通過の後に head が変わった時」）。この記録の commit はこの HANDOFF だけを変える。
  - 証拠の所在: 判定 C の evidence bundle と C' blind bundle の取得案内（`judge-c-evidence-7474a93f.md`・`cprime-blind-7474a93f.md`）と、全回帰ゲートの run の取得案内（`gate-full-7474a93f.md`）が、主の checkout の `artifacts/handoff-guides/ss4a-pstabled-stall/`（git 管理外）に在る。どれも task `ss4a-pstabled-stall` に stage（locality `local`）し、別 process の fetch で確かめ済み。
  - 後続の入力（マージを止めない）: 発見 C の移送 1（`ReclaimFailedGroupAsync` の comment の印の出所）、独立レビューの R1-N1（AC3・AC4 の解放の観測）。どちらも program に結ぶ。SS-4 はこの slice が `develop` に入った後に判定 C へ進む（SS-4 の §0 の票）。
  - 読む範囲: §0、§7、§8。harvest では §1.2・§2.3・§5.3 も。
  - 必要な権限: owner のマージの判断。PR の更新、Artifact Storage の通常操作（fetch・`evidence schedule status`）、worktree の後始末は聞かない通常操作。
  - 停止規則: owner がマージを見送るか、阻害の指摘が新しく届いたら、ここで止まり §9 に記録する（B へ戻すかは進行役が決める）。
  - task: Artifact Storage と workflow の taskId は `ss4a-pstabled-stall`（active）。
## 1. A0 planning packet

### 1.1 目的と利用者

- 目的: Game が `IScenes.Remove` で外した個体は、外した後に生成の手順が例外を投げても、有限の時間で終わり、元の要求と `Remove` の結果が決着する。`05-scene.md` §5.14 の「有限性」が言う事を、ロード中（`OnStabled` の途中を含む）に外した個体の `OnStabled` が投げる順でも成り立たせる。寿命の契約（§5.14 の本文）は変えない。
- 利用者: `IScenes.Remove` で個体を外す Game の発行元の作者と、その上に遷移を書く SS-4 の遷移の層（`Switch` は `IScenes.Remove` で外すので、外した個体の `OnStabled` が後で投げると遷移が終わらず、進行の印が下りない）。

### 1.2 現況（base `0bca1e21`）

**実測（この slice の入力）。**

- PR #309 の branch `claude/scene-lifetime-spike` の `SceneNoReadyHoldTests.EveryRemoval_Converges` を、`develop` に test だけを足した `939bcc89` で流すと、`Remove/*/PStabled` の 6 組（外す時点 `PLoad`・`NLoad`・`NLoaded`・`NStabled`・`PLoaded`・`PStabled` のどれでも、`P` の `OnStabled` が投げる）が待ちの上限（600 frame）の内に終わらなかった。同じ run で `Legacy/PStabled/PStabled` は終わり、`Legacy/*/PStabled` の外す時点がそれより前の 5 組は終わらなかった（SS-4 の HANDOFF の I4 と §5.1 の 4-3 の記録）。`EveryRemoval_Converges` の本文は `939bcc89` と PR #309 の branch の head で同じ（行 1〜266 を照合した）。
- SS-4 の branch の 2 本の test: `SceneTransitionsTests.Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal`（遷移の層の `Switch(P, Y)` を `P` の `OnStabled` から出す。止まった）と、`SceneDirectorTransitionTests.SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns`（旧い `SwitchScene`。遷移の層へ転送する前の code（`0932cce7`）では終わり、転送した後は止まった）。木はどちらも上と同じ（Ready の `R` の下に `P`、`P` の `NecessaryAlways` の子 `N`・`M`）。

**根の位置（〔確認: code の読解〕。実行の記録ではない。Phase B の最初の手順で、AC1 の test が base で赤になる事を実測して確かめる）。** `Remove/PStabled/PStabled` の順:

1. `P` は `OnStabled` の途中（Stable、Active、Ready の前）。`N`・`M` は既に Active。
2. `Remove(P)`: Ready の前で締切の後なので、印（`RemovalMarked`）だけを立てて部分木を閉じる（`SceneDirector.Instances.cs:1311-1316`）。`CloseSubtreeOf(P)` は `N`・`M` に祖先の閉鎖の印（`ClosedByAncestor`）を立て、`P` の drain に `N`・`M` を登録する（`SceneDirector.TreeClosure.cs:367-429`）。撤去の flow（executor）は起動しない。印は `P` の Ready の直後に消費される（`CompleteReady` が `SceneDirector.Instances.cs:755-785` で撤去を決め、`:830-844` と `StartRemovalAfterReady` の `:892-906` で始める）。
3. `P` の `OnStabled` が投げる（`SceneDirector.Loading.cs:1558`）。生成の失敗として `FailGenerationAsync` が群（根 `P`、子 `N`・`M`）の回収 `ReclaimFailedGroupAsync` を await する（`SceneDirector.Loading.cs:1056`）。要求の結果は回収の後に固定する。
4. 回収は、回収より前に祖先の閉鎖の印を持っていた member を「別の executor が持つ」と読む（`SceneDirector.FailedLoadCleanup.cs:45-52`）。根 `P` は Active なので `RootReclaimedHere` は false（`:167-178`。条件に `!lifecycle.IsActive` を含む）。だから `N`・`M` は `HeldByOtherExecutor(.., true)`（印があり Active。`:185-189`）で、回収はその終端を待つ（`:74-83`）。
5. `N`・`M` を終わらせうる executor は、`N`・`M` を部分木に持つ祖先の撤去だけで、ここでは `P` 自身の保留の撤去しかない。それは `P` の Ready の後に始まるが、`P` は失敗したので Ready に達しない。回収が `P` を外して `N`・`M` を 1 回の 3 相で引き取る所（`:86` の `ReclaimRootAsync` → `RemoveScene(P)` → `DrainAndRemoveAsync` の (ii)、`SceneDirector.TreeClosure.cs:552-587`）は、この待ちの後にあるので届かない。結果、`P`・`N`・`M` の `WhenEnded`、元の `Add` の要求、`SceneRemoval` のどれも決着しない。

根はもう一段絞れる（A2 の指摘）。回収の中に「根をこの回収が外すか」の判定が 2 つあり、食い違っている。`RootReclaimedHere` は根が Active なら false を返すが、実際に根を外す `ReclaimRootAsync`（`:149-156`）は、根が Active でも `HeldByOtherExecutor(rootPair, root.ClosedByAncestor)` が false なら自分で `RemoveScene(P)` を呼ぶ。この順の `P`（Active、所有なし、撤去の開始なし、祖先の閉鎖の印なし）は、回収が自分で外す根なのに、前者の判定で「外さない根」と読まれ、`P` 自身の閉じが `N`・`M` に立てた印を「別の executor の印」と読み違える。

この読みは実測の 3 つの差と合う。(a) 子が無い木では待つ member が無く、回収は `RemoveScene(P)` へ進んで終わる（SS-4 の I4 の「子なしでは base でも止まらない」）。(b) `Legacy/PStabled/PStabled` は、Stable の相手への旧い `UnloadScene` が保留でなく撤去の flow をすぐ始める（`SceneDirector.Unloading.cs:106-107` のロード中の分岐にも、`:139` の Ready の後の保留にも当たらず、`:177` の `RemoveScene(pair)` へ進む）ので、`P` に所有（`Claim`）があり、その flow が `N`・`M` を引き取る。(c) `Remove` の外す時点が前（`PLoad`〜`PLoaded`）でも、`NecessaryAlways` の子は締切（`Loading.cs:1464`）の前に登録されている（`:659`）ので `P` の drain に入り、同じ保留（`Instances.cs:1311-1316`）で `N`・`M` は印を持ったまま Active に着き、Ready に達せず（`Instances.cs:762-766`）、`P` の `OnStabled` の失敗で同じ待ちに入る。旧い `UnloadScene` の前の 5 組も、ロード中の相手には同じ保留と閉じ（`Unloading.cs:129-134`）なので、同じ待ちに当たると読める。

**規模。** 待ちを決める判定は `SceneDirector.FailedLoadCleanup.cs` の 1 か所（`:45-83`）で、回収の後段（`ReclaimRootAsync` → `RemoveScene` → 既存の drain の (ii)）は印を持つ Active な子を 1 回の 3 相で引き取れる形で既にある（`P` が撤去の所有を持たずに `OnStabled` で投げる既存の経路。`SceneFailureReclaimTests.RootStabledFault_IncrementalSiblingOfFaultedChild_IsReclaimed`）。

**修正の効く範囲（観測）。** D-1 が変える振る舞いは、根が Active で、所有・撤去の開始・祖先の閉鎖の印が無いまま失敗した群の回収（根の `OnStabled` の失敗 `Loading.cs:1558` と、`AddUIView` の失敗 `:1538`）の全部に及び、`Remove` の順に限らない。例: `NecessaryAlways` の子に保留を立てた後で（`Instances.cs:1311` か `:1325`）`P` の `OnStabled` が投げる順も、同じ待ちから終わる側に変わる。これは同じ欠陥の別の入口で、起点 filter の `SceneFailureReclaimTests` で回帰を見る。大きな作り直しは要らない見込みである（D-1）。

### 1.3 制約（本文へ転記した実装の制約）

- `AGENTS.md` の常時契約: 依存は Game → Framework の一方向、asmdef 参照を足さない、`SceneState` の 14 値を変えない、Editor code を Runtime に置かない、Unity 側の C# に `record` を使わない、新規・編集する `.cs` の先頭に `#nullable enable`、`UnityEngine.Object` は `== null` で判定、テストで `Task.Delay` / `Thread.Sleep` を使わない、path の予算（repo 相対 150 文字）、参照 0 を削除理由にしない。
- 寿命の契約は `05-scene.md` §5.14 の本文のまま。特に: Ready の成立点（`OnStabled` が例外なく戻り、撤去の所有が無い時）、保留の消費は個体の Ready、Ready の前の失敗は要求の全員が `SceneNotReadyException`（`Failed`、元の例外）、`NecessaryAlways` の子は `ParentRemoved`、`Remove` は部分木の全部が終わってから戻る、3 相の順（一緒に外す世代の ViewOut・PreUnload は全部の Unity の unload より先）、「有限性」（打ち切りの timeout を持たない。止まった hook の Scene を正常に終えたと偽らない）。
- 公開 API（`IScenes`・`ISceneInstance`・`SceneRequest`・`SceneRemoval`・`SceneEnd`・旧い入口）を変えない。

### 1.4 対象外

- `Legacy/*/PStabled` の 5 組（旧い `UnloadScene` をロード中に出す順）。根は同じ待ちに読める（§1.2 の (c)）ので、この slice の修正で終わる見込みだが、受け入れ条件にせず test も足さない。判定 C は結果を観測として記録するだけにする（D-3）。
- 解放の失敗が Update の活性化を止める不具合、PR #309 の「保留をやめる」試作の製品 code、PR #310 の設計。どれも入力にしない。
- 保留の規則（締切の後・Ready の前の `Remove` は Ready の後に外す）の変更。
- SS-4 の遷移の層の test（`SceneTransitionsTests`）。遷移の層は `develop` に無い。SS-4 がこの slice を取り込んだ後に AC25 で確かめる。

### 1.5 未決事項

- なし。
- 依頼文は範囲外を「base で止まる残りの 10 組」と書き、SS-4 の記録は止まる組を 11 組（`Remove/*/PStabled` の 6 と `Legacy/*/PStabled` の 5）と書く。この slice は依頼の「範囲は `Remove/*/PStabled` の順だけ」の文字どおり 6 組を受け持つ。6 組は §1.2 の 1 つの待ちに当たるので、1 組だけを受け持っても修正は同じで、受け入れ条件の test が 6 本の場合に増えるだけである。範囲外は `Legacy` の 5 組になる（§1.4）。

### 1.6 UC ごとの利用者の入力

なし（利用者の操作・宣言・入力は増えない。Game が既に呼ぶ `IScenes.Remove` の結果が決着するようになるだけ）。

## 2. 意思決定と受け入れ境界

### 2.1 このスライスが答える問い

ロード中（`OnStabled` の途中を含む）の個体を `IScenes.Remove` で外し、その後で同じ個体の `OnStabled` が例外を投げると撤去が終わらない順（`Remove/*/PStabled`）を、寿命の契約（§5.14）を変えずに直せるか。

### 2.2 進める最低条件

#### 不変条件（起きてはいけない事）

- **I1 寿命の契約の結果を変えない。** 外した後に `OnStabled` が投げた個体は Ready に達せず、`Failed`（元の例外）で終わり、それを求める要求は `SceneNotReadyException`（`Failed`）で決着し、`NecessaryAlways` の子は `ParentRemoved` で終わる。投げずに戻った個体は今までどおり Ready に達してから外れる（保留の消費は個体の Ready）。
  - 崩しうる経路: `Remove` の保留（`Instances.cs:1299-1317`）、`CompleteReady` の Ready の判定と印の消費（`Instances.cs:755-785`）、回収の原因の決定（`FailedLoadCleanup.cs:112-136`）、部分木の閉じの原因の決定（`TreeClosure.cs:367-371`）。修正が保留の撤去をすぐ始める形（Ready の前に撤去の所有が付き、投げなかった個体が Ready に達しない）や、印を見て根の原因を `Removed` に決める形で崩れる。
  - 探索した境界: `SceneDirector.Instances.cs`・`FailedLoadCleanup.cs`・`TreeClosure.cs`・`Unloading.cs` の保留・回収・drain の分岐。未確認: `SceneDemandPolicy` の表の全行（この slice は表を変えない）。
- **I2 他の撤去が持つ世代を、回収が奪わず、二度外さない。** どの member も PreUnload・Unity の unload は高々 1 回で、一緒に外す世代の PreUnload は全部の unload より先。群の外の祖先の撤去（`R` の `Remove`）や、撤去の所有を持つ群の中の撤去（Stable の相手への旧い `UnloadScene`）が持つ世代は、その撤去が外す。
  - 崩しうる経路: 回収の「別の executor が持つ」の判定（`FailedLoadCleanup.cs:45-83`・`:185-189`）、`RemoveScene` の合流（`Unloading.cs:236-244`）、drain の (ii) の所有の取り方（`TreeClosure.cs:568-585`）。修正が判定を広げすぎて、外の祖先が閉じた member を回収が待たずに自分で外す形や、共有の `HeldByOtherExecutor` を変えて `:149` の根の待ちまで変える形で崩れる。
  - 探索した境界: 上の 3 file。未確認: 群の外の祖先も Ready の前に失敗する入れ子（外の祖先の回収と内の回収が重なる）。この slice の木には無く、受け入れ条件にしない（§2.6）。
- **I3 打ち切りで終わらせない。** 待ちに timeout・frame の照合・回数の上限を入れず、止まった個体を正常に終えたと偽らない（§5.14 の「有限性」）。
  - 崩しうる経路: 回収の待ち（`FailedLoadCleanup.cs:81` の `AwaitTerminal`）を上限つきの待ちに替える修正。挙動の test では見分けにくいので、機械検査（§5.2）とレビューで見る。
- **I4 公開面を変えない。** 公開 API、`SceneState`、asmdef、`05-scene.md` §5.14 の契約の本文を変えない。

#### 成立条件（起きなければならない事）

- **S1** `Remove/*/PStabled` の 6 組で、`P`・`N`・`M` が終わり、`P` を出した元の `Add` の要求と `SceneRemoval` が決着し、何も残らず、同じ名前をもう一度出せる。どれも待ちの上限（600 frame）の内。

### 2.3 受け入れ条件

木は PR #309 の branch の `BuildHeldTree` と同じ: Ready の `R`（`OnDemand`）の下に `P`（`OnDemand`）、`P` の `NecessaryAlways` の子 `N`・`M`。`PLoad`・`NLoad` は `Director.SceneLoadGates` で Unity のロード（締切の後）を止め、他は hook（`OnLoaded`・`OnStabled`）の中で止める。hook と `OnPreUnLoaded`・解放（`UnitySceneUnloadAction`）に記録を付け、外す時点（`point`）のゲートで止め、失敗（`fault`）の所で `InvalidOperationException` を投げる。外す時点は `PLoad`・`NLoad`・`NLoaded`・`NStabled`・`PLoaded`・`PStabled` の 6 つ。外した後に 2 frame 待ってからゲートを開く。test は新しい class `OneStarMaker.Tests.SceneSystem.SceneRemovedLoadFailureTests`（`unity/Assets/OneStarMaker/Tests/Scene/SceneRemovedLoadFailureTests.cs`、基底は `SceneOperationTestBase`）に置き、`EveryRemoval_Converges` の該当の組の手順と言明をそのまま写し、下の追加の言明を足す。

| ID | 条件 | 内容 | test（`SceneRemovedLoadFailureTests.`） |
|---|---|---|---|
| AC1 | S1・I1・I2 | 6 つの外す時点のそれぞれで `Remove(P)`、`fault` は `PStabled`。600 frame の内に `P`・`N`・`M` の `WhenEnded` が完了し、要求が `Pending` でなく、`SceneRemoval.IsSettled`。`EveryRemoval_Converges` の言明（`OnLoaded` を正常に終えた世代は `OnPreUnLoaded` がちょうど 1 回、PreUnload と解放は高々 1 回、`N`・`M` の PreUnload は最初の子の解放より前、`P` の PreUnload は最後の子の解放より後、`InFlightOperationCount` と `UnloadClaimCount` が 0、`LiveGenerationCount` が 1、`AddChild(R, "P")` の次の世代が Ready）。追加: `P` の `WhenEnded` の `Reason` が `Failed` で `Failure` が投げた例外、`P.HasReachedReady` が false、`N`・`M` の `Reason` が `ParentRemoved`、要求の `Status` が `NotReady` で await が `SceneNotReadyException`（`End.Reason` が `Failed`）、`SceneRemoval` の await が例外なく `SceneEnd`（`Reason` が `Failed`）を返す | `Remove_DuringLoad_ThenOwnOnStabledThrows_Converges(point)` |
| AC2 | I1 | 同じ 6 つの時点で `Remove(P)`、`fault` なし。`P.HasReachedReady` が true で、要求の await が `P` を返し、`SceneRemoval` の await が `Reason` `Removed`・`ReachedReady` true を返す。`P`・`N`・`M` が終わり、AC1 と同じ残りの言明（`InFlightOperationCount`・`UnloadClaimCount` が 0、`LiveGenerationCount` が 1） | `Remove_DuringLoad_NoFault_ReachesReadyThenRemoved(point)` |
| AC3 | I2 | 同じ 6 つの時点で `Remove(P)` の直後に `Remove(R)`、`fault` は `PStabled`。`EveryRemoval_Converges` の `RemoveThenRoot` の言明（`R` も終わり `SceneRemoval` が決着、`R` の PreUnload は部分木の最後の解放より後、`P` の PreUnload は子の解放の途中に入らない、`LiveGenerationCount` が 0）と、AC1 の一回性の言明 | `RemoveThenRoot_DuringLoad_ThenOwnOnStabledThrows_Converges(point)` |
| AC4 | I2 | `P` の `OnStabled` の途中に旧い `UnloadScene("P")`、`fault` は `PStabled`（`Legacy/PStabled/PStabled`）。言明は次の 3 つに限る: 収束（600 frame の内に `P`・`N`・`M` の `WhenEnded` が完了し、要求が `Pending` でなく、`UnloadScene` が戻る。正常か例外かは問わない）、AC1 の一回性の言明、残りが 0（`InFlightOperationCount`・`UnloadClaimCount` が 0、`LiveGenerationCount` が 1）。`Reason`・`Status`・`Failure` は言明しない（旧い Unload の撤去は `OnStabled` の戻りを待たないので、`P` の終わりの固定と `OnStabled` の例外のどちらが先かで `Removed` にも `Failed` にもなる。`Unloading.cs:345-358`、`SceneLifetime.cs:351`、`Loading.cs:1049-1053`） | `LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges` |

- AC1 は base で赤（待ちの上限）、AC2〜AC4 は base で緑の見込み（AC3・AC4 は `939bcc89` の run で終わった組。AC2 は `939bcc89` の run で `Remove/*/None` が終わった事と、`RemoveLoading_AfterPoNR_WaitsEnded`（`SceneDemandTests`）と同じ規則の読み（`CompleteReady` が Ready を固定し `Instances.cs:769`、印から撤去を決め `:772-785`、Ready の後に始める `:834-842`））。Phase B の最初の手順で base に test だけを置いて流し、この見込みと違えば §4 の「Phase A へ戻す条件」で扱う。
- I3 と I4 は受け入れ条件の test でなく、§5.2 の機械検査と構造レビューで見る。

### 2.4 ここでは答えない問いと所有する後続

| 問い | 所有 |
|---|---|
| `Legacy/*/PStabled` の 5 組（旧い `UnloadScene` をロード中に出す順）が終わるか | SS-4 の §2.6 の行（寿命の調停を今の契約のまま直す、SS-4 の後の slice）。この slice の修正の後の結果は判定 C が観測として記録する（D-3） |
| 解放の失敗が Update の活性化を止める不具合 | 同上 |
| 群の外の祖先も Ready の前に失敗する入れ子の回収。外の祖先の閉鎖の executor 自体が Ready の後まで遅れていて、その Ready が来ない時の待ち（D-1 の後も残る） | 同上（I2 の未確認） |
| 入れ子の `NecessaryAlways`（`N1` の下に `N2`）で `N1` を Ready の前に外した後に根が投げる順 | 同上。D-1 の理由（§2.5）では終わる側に入るが、この slice の木に無いので受け入れ条件にしない |
| 遷移の層を通した停止（SS-4 の AC25 の (a)） | SS-4。この slice が `develop` に入った後、SS-4 の branch へ取り込んで AC25 を流す |

### 2.5 設計の決定（A1）

- **D-1 回収の「根をこの回収が外すか」の判定を、根を実際に外す分岐と同じ述語にする。** `SceneDirector.FailedLoadCleanup.cs` の `RootReclaimedHere`（`:167-178`）の戻り値を、前段の条件（根が辞書のその世代で、終わっていない）を残したまま `!HeldByOtherExecutor(rootPair, group.Root.ClosedByAncestor)` にする（`ReclaimRootAsync` の `:149` と同じ式）。合わせて `:42-44`・`:71-73` の comment を直す。変わるのは「根が Active で、所有・撤去の開始・祖先の閉鎖の印が無い」場合だけで、根が Active でない場合の値は今と同じ（`Claim == null && !IsUnloadStarted`）。変わった後は、`N`・`M` の待ちを飛ばして `ReclaimRootAsync` → `RemoveScene(P)` へ進み、`CloseSubtreeOf(P)` は済んでいるので `Remove(P)` の時の drain を使い（`TreeClosure.cs:473`）、(ii) で `N`・`M` を 1 回の 3 相で、(iv) で `P` を外す。`P` の原因は、回収に入る前に `FailGenerationAsync` が `Failed` に決め（`RecordOwnFault` が `OwnFault` に保存し `Loading.cs:876-885`、`:1049-1056` が決める。`SceneLifetime.cs:283-294` の `DecideReason` は先に決めた原因を変えない）、回収の `FailedLoadCleanup.cs:119` はそれを保つ。`SceneRemoval` は例外なく `SceneEnd`（`Failed`）で決着する（`TreeClosure.cs:907-912`）。
  - 理由（I2 が保たれる根拠）: 群の member は根からの `NecessaryAlways` の連鎖で、`PlanSubtreeClose` は閉じる世代の下の全部に印を付ける（`TreeClosure.cs:344-375`）ので、群の外の祖先が member に印を付けた時は根にも `ClosedByAncestor` が立ち、今と同じく待つ。群の中の根でない member は、根の Ready の前に撤去の所有を持てない（`Unloading.cs:106-107,139`、`Instances.cs:1311-1316,1325-1335` で保留・遅延になる）。だから、待ちを飛ばすのは根の閉じ（と群の中の保留）だけが立てた印の時に限られる。所有のある member は drain の (ii) が飛ばし（`TreeClosure.cs:577`）、(iii) が待ち、根に所有があれば `Unloading.cs:240` が合流する。新しい状態・helper・祖先の鎖の探索は要らない。
  - 守る所: `HeldByOtherExecutor`・`ReclaimRootAsync`・`Unloading.cs:236-244` の合流の本体は変えない（§5.2 の機械検査）。
- **D-2 退けた案。** (i) 保留の `Remove` で、相手が Active なら撤去をすぐ始める: 投げなかった個体が Ready に達しなくなり、§5.14 の「保留の消費は個体の Ready」と要求の結果が変わる（I1。AC2）。(ii) 回収の待ちに上限を付ける: §5.14 の「有限性」の打ち切りの禁止に反する（I3）。(iii) `OnStabled` の失敗の時に `RemovalMarked` から撤去の flow を起こす: 回収と撤去の flow が同じ群を二重に持ち、回収の `ReclaimRootAsync` と所有を奪い合う。回収の中の判定を直す D-1 のほうが変える所が小さい。(iv) 印に閉鎖の起点（どの撤去が印を立てたか）を記録し、起点に executor があるかで待つかを決める（A1 の初稿の D-1）: 判定できる範囲は今の D-1 と同じで、状態が 1 つ増え、後から外の祖先が閉じた時に起点が古くなる。
- **D-3 `Legacy/*/PStabled` の扱い。** 同じ待ちに当たると読める（§1.2 の (c)）ので、D-1 で終わる見込みである。依頼の範囲に入れないので受け入れ条件にせず、test も足さない。わざと残す code も書かない。判定 C は、PR #309 の branch の `EveryRemoval_Converges` の該当 5 組を、この slice の head に test だけを置いた別の checkout で 1 回流し、結果を §7 に観測として書く（合否にしない。流せなければ `未実施` と書く）。
- **D-4 文書。** 契約の本文は変えない。harvest で §5.14 の「確かめていること」に test class の名前を足す。HANDOFF の中で `05-scene.md` は変えない。

### 2.6 スライス分割の判断

契機なし。変更理由は 1 つ（回収の待ちの判定）で、独立して失敗しうる未知は「§1.2 の読みが実測と合うか」の 1 つ。`Legacy` の 5 組は依頼で外した。

### 2.7 判定定義

- GO: AC1〜AC4 の test が GO 候補 head の限定 run で全部 `Passed`、§5.3 の patch P1〜P4 のそれぞれで名指しの test が赤、§5.2 の機械検査が通り、I3・I4 に違反が無い。
- NO-GO: 上のどれかが欠ける。

### 2.8 その他

- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.FailedLoadCleanup.cs` | 失敗した群の回収（原因、待ち、根の回収） | D-1 の判定 | `SceneDirector`（partial）、Director の寿命 | 同じ partial の `SceneInstance`・`ScenePair`・`SceneGroup` | なし（private） | 実の Director の合成の木（`TestableSceneDirector`） | 323 → 約 325 |
| `unity/Assets/OneStarMaker/Tests/Scene/SceneRemovedLoadFailureTests.cs`（新規） | AC1〜AC4 | 受け入れ条件 | test | `SceneOperationTestBase`・`TestDoubles` | なし | 同上 | 0 → 約 300〜350 |

- 行数の警報: 該当なし（500 行・3 責務・50% 増のどれにも当たらない）。`TreeClosure.cs`（977 行）と `Instances.cs`（1440 行）は触らない。D-1 は既存の private 2 つの式を揃えるだけで、helper を足さない。
- 新しい中核ロジックの単体テスト: D-1 の判定は private で状態に依るので、単体でなく実の Director の木（AC1〜AC4）で見る。純粋な表（`SceneDemandPolicy`）は変えない。

## 4. 実装計画

1. 最初に `SceneRemovedLoadFailureTests.cs` を書き、base の製品 code のまま AC1〜AC4 を流す（filter は §5 の限定 filter）。AC1 の 6 case が待ちの上限で赤、AC2〜AC4 が緑である事を §6 に書く（§1.2 の読みの確かめ）。
2. D-1 を `SceneDirector.FailedLoadCleanup.cs` の `RootReclaimedHere` に入れ、AC1〜AC4 を流す。
3. §5 の起点 filter を流し、§5.2 の機械検査を通す。
4. §6 を書き、PR（Draft、base `develop`）へ push する。

**Phase B から Phase A へ差し戻す条件。**

- 1 の結果が §2.3 の見込みと違う（AC1 のどれかが base で終わる、AC2〜AC4 のどれかが base で赤）。
- D-1 を入れても AC1 のどれかが終わらない（別の待ちがある）。原因はスパイクとして確かめ（`phases-and-handoff.md` の新しい事実の分類）、`FailedLoadCleanup.cs` の外を変える必要が出たら A へ戻す。
- 直すのに、保留の規則、`CompleteReady`、`SceneDemandPolicy`、公開 API、`SceneState`、§5.14 の契約の本文のどれかを変える必要が出た。この時、大きな作り直しになるなら、その事実と規模を書いて owner に返す（SS-4 の D-10 の末尾）。

**対象外を維持する方法。** `Legacy` の 5 組の test は足さない。PR #309・#310 の製品 code と設計を読まない。

## 5. テストとレビュー計画

- 単体テスト: なし（§3）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker\.Tests\.SceneSystem\.(SceneRemovedLoadFailureTests|SceneFailureReclaimTests|SceneTreeClosureTests|SubtreeDrainTests|SceneRemovalFailureTests|SceneDemandTests|SceneOperationTests|SceneLegacyCompatTests|SceneInstanceContractTests|SceneDirectorTransitionTests)\.`（回収・drain・保留・撤去の失敗・旧い入口の test。C が根拠付きで変えてよい）。`-Filter` は正規表現の部分一致なので、完全名の前方一致する別の class も選ばれる。
- 判定必須テスト（GO 候補 head）: AC1〜AC4 の test の限定 run（filter `OneStarMaker\.Tests\.SceneSystem\.SceneRemovedLoadFailureTests\.`、19 case: AC1 6、AC2 6、AC3 6、AC4 1）。§5.3 の patch の run。実機の証拠はなし。
- 全回帰ゲートの適用除外: なし（実装変更を伴う）。
- 全回帰ゲートの実行条件: `pwsh tools/run-tests.ps1 -WithGraphics`、空 filter、最終の head で 1 回。
- 統合・Unity テスト: 上の EditMode だけ。
- 操作・実行時・目視条件の検証経路: なし（全部 EditMode の test で閉じる）。
- 未知の操作経路: なし。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 判定 C の照合 script の方式: なし。
- A0/A1 主担当: この HANDOFF の起草 session。
- 独立レビュー・証拠の監査の担当: Phase C で選ぶ（`risk: high` なので省かない）。
- 独立性の推奨（別系列）を満たせない場合の記録: Phase C で書く。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の入力版: 固定 base `0bca1e21` の clean な detached checkout と、checkout の外に置いた A1 初稿の固定 copy（sha256 `e0caaa6fb0ee4b7ab27d651dff965ed01685bc8df0428c7bc949d99fe35d550f`）。どの担当も読む前に HEAD・clean・hash を照合した。互いの指摘は渡していない。Git 配布の例外 commit は無い。
- A2 の担当（同じモデルの別 session の subagent 3 件。独立性制約あり: 同じ系列で、共通の盲点がありうる）:
  - R-A アーキテクチャゲートと不変条件の反例: 初稿の全文、`architecture-gates.md`、code を読んだ。
  - R-P 目的レビュー: §1.1 の目的と利用者の原文だけ（sha256 `9bcacb53015a0b43c642c2d1a3d9bcc85f100a50d8014f5873d5c72cb8c25d42`）。
  - R-Z 代替構成（`risk: high`）: §1 の A0 だけと code を読み、§2 以降を読まずに構成案を出した。R-P とは別の担当（R-P はやり直し用に A0 を読んでいない）。
- A3 統合担当: A1 の起草 session。

**採否。**

| # | 指摘 | 採否 | 理由と反映先 |
|---|---|---|---|
| A-1 | 【阻害】AC4 に AC1 の `Reason` の言明まで写すと、旧い Unload の撤去が `OnStabled` の戻りを待たないので `Removed` か `Failed` かが race で揺れ、base で赤になりうる | 採用 | AC4 の言明を収束・一回性・残り 0 に限り、`Reason`・`Status`・`Failure` を言明しないと書いた |
| A-2 / Z-1 | D-1 の (a)(b) は既にある根の守りと同じ結果になる。根は回収の中の 2 つの判定（`RootReclaimedHere` と `ReclaimRootAsync` の分岐）の食い違いで、`RootReclaimedHere` を `!HeldByOtherExecutor(root, root.ClosedByAncestor)` にそろえれば足りる。I2 を守るのは根の待ちと `RemoveScene` の合流 | 採用 | R-A と R-Z が独立に同じ案に行き着いた。D-1 を書き直し、初稿の起点の判定を D-2 の (iv) に退けた。§1.2 に根の絞り込み、§3 の予想行数、§5.2 の守る所、P1・P4 の言明、§5.3 の注記を直した |
| A-3 | `PLoad` のゲートは `OnPreLoaded` でなく `SceneLoadGates`（締切の後の Unity のロード）。`OnPreLoaded` で止めると取消の経路になる | 採用 | §2.3 の木の説明を直した |
| A-4 | I3 の機械検査は字句の列挙だと漏れる | 採用 | 「追加の行に `await` も新しい `UniTask` の式も無い」にした |
| A-5 | 印の消費の行の引き方（`:755-785` は決定で、開始は `:830-844`・`:892-906`） | 採用 | §1.2 を直した |
| A-6 | D-1 は根が Active で失敗する回収の全部に効く（`AddUIView` の失敗、子の保留の後の根の失敗） | 採用 | §1.2 に「修正の効く範囲（観測）」を足した。回帰は起点 filter の `SceneFailureReclaimTests` で見る |
| A-7 | AC2 の base の見込みに `939bcc89` の `Remove/*/None` を根拠に足す | 採用 | §2.3 の注記 |
| Z-2 | 細部: 既存 test は名前で書く、(b) の行は `:177`、`:139` にも当たらない事、`NecessaryAlways` の子が締切の前に登録される事（`Loading.cs:659`・`:1464`） | 採用 | §1.2 |
| Z-3 | 外の祖先の撤去を優先する test（`R` の PreUnload をゲートで止め、開くまで `N`・`M` が終わらない） | 不採用 | R-A の A-2 の読みで、外の祖先が閉じた時は根も印を持ち、根の待ちと `RemoveScene` の合流が二度外しを防ぐので、待ちを広げすぎた誤った実装も契約上の害を出さず、test で落とす誤りを 1 つに絞れない。I2 の根拠は §5.2 の機械検査（守る所を変えない）に置いた。AC3 は回帰の見張りとして残す |
| Z-4 | 入れ子の `NecessaryAlways`（`N1` の下に `N2`）の変形を test にする | 移送 | この slice の木（反例の木）に無い。§2.4 に後続の行を足した |
| Z-5 | 外の祖先の閉鎖の executor 自体が Ready の後まで遅れ、その Ready が来ない時の待ちは残る | 移送 | §2.4 の入れ子の行に足した |
| P-1 | 目的: 遷移の層の `Switch` が上の順で終わり、進行の印が下りる事を保証すべき | 移送 | 遷移の層は `develop` に無く、この slice では流せない。SS-4 の AC25 の (a) が持つ（§2.4。SS-4 はこの slice の取り込みの後に AC25 を流す）。目的の文言は「その上に遷移を書く SS-4 の遷移の層」を利用者に挙げるだけなので変えない |
| P-2 | 目的: 元の要求と `Remove` の結果の両方を別の観測点として保証し、外部の再試行・次の `Remove` に頼らずに終わる | 採用（初稿のまま） | AC1 が要求・`SceneRemoval`・`WhenEnded` を別々に言明し、test は外した後に何もしない |
| P-3 | 作らない物: 作者の新しい操作、遷移の層の回避策、timeout・watchdog、新しい公開 API・option、他の停止を直す一般の機構、寿命の作り直し | 採用（初稿のまま） | I3・I4、§1.4、D-2 |

**外部計画レビュー（PR #312 のコメント、2026-12-19T19:50Z、対象 `09867171`）。** 結論は「A3 凍結可。D-1 に阻害事項なし」。

| # | 指摘 | 採否 | 理由と反映先 |
|---|---|---|---|
| X-1 | 【非阻害】P2 の変更先を最初の原因の決定（`FailGenerationAsync` の `Loading.cs:1053`）にする。回収の `:119` だけを変えても先に決めた `Failed` が勝ち、AC1 が緑のままになる | 採用 | §5.3 の P2 の言明を直した。D-1 に、この経路では原因を `FailGenerationAsync` が先に決め、回収はそれを保つと書いた。どちらも patch の言明と説明の正確さの修正で、受け入れ条件の意味・合否は変えない（P2 は誤りを入れる所を正しくして、AC1 が意図どおり赤になるようにした）。A2 の再レビューはしない |
| X-2 | Phase B の冒頭で、製品を変えずに AC1 の 6 件が待ちの上限で落ち、AC2〜AC4 の 13 件が通る事を確かめる | 採用（凍結前から §4 の 1） | 変更なし |

**影響する A2 観点の再レビュー。** 変えたのは D-1 の手段（判定の箇所と式）と AC4 の言明の範囲で、どちらも R-A・R-Z の指摘そのものである。不変条件 I1〜I4 と成立条件 S1 の主張、目的・利用者の文言は変えていない。A2 の再レビューはせず、次の外部計画レビュー（1 巡目は全体を読む）に渡す。

### 5.2 機械検査

- `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。
- 製品 code の差分（`git diff <base> <head> -- unity/Assets/OneStarMaker/Scripts`）が `SceneDirector.FailedLoadCleanup.cs` だけで、追加の行に `await` も新しい `UniTask` の式も無い（判定は同期の private。I3）。`HeldByOtherExecutor` と `ReclaimRootAsync` の本体、`ReclaimFailedGroupAsync` の待ちの loop（`:74-83`）の式は変えない（変わるのは `RootReclaimedHere` の戻り値と comment だけ。I2）。public・internal の member と `SceneState` の変更が無い（I4）。
- 新しい test の file の先頭が `#nullable enable` で、`Task.Delay` / `Thread.Sleep` / `record` が無い。

### 5.3 誤った実装の patch

patch の file は判定 C の担当が言明から書く。名指しの test を含む限定 filter（§5 の判定必須の filter）で流す。

| patch | 言明 | 受け入れ条件 | 名指しの test（赤になる case） |
|---|---|---|---|
| P1 | `RootReclaimedHere` を base に戻す（根が Active なら false を返し、`N`・`M` の印を別の executor の物と読んで待つ） | AC1 | `Remove_DuringLoad_ThenOwnOnStabledThrows_Converges` の 6 case（待ちの上限） |
| P2 | `FailGenerationAsync` の `OwnFault` が一致する分岐（`Loading.cs:1053`）で、群の根かつ `RemovalMarked` の時だけ、原因を `Failed` より先に `Removed` に決める（回収の `FailedLoadCleanup.cs:119` だけを変えても先に決めた原因が勝つので、AC1 は赤にならない） | AC1 | `Remove_DuringLoad_ThenOwnOnStabledThrows_Converges` の 6 case（`P` の `Reason`、要求の `SceneNotReadyException`） |
| P3 | `Remove` が、Ready の前・締切の後の Active な相手（Stable・Initializing）には印を立てずに撤去の flow をすぐ始める | AC2 | `Remove_DuringLoad_NoFault_ReachesReadyThenRemoved` の `PStabled` の case（`HasReachedReady` が false） |
| P4 | 回収が、根の閉じで印を持つ Active な member を、`RemoveScene(根)` の drain に渡さず 3 相（PreUnload・Unity の unload）を経ずに終端させる（終わりの固定と公開だけ） | AC1 | `Remove_DuringLoad_ThenOwnOnStabledThrows_Converges` の 6 case（`OnLoaded` を終えた `N` の PreUnload が 0） |

- AC3・AC4 は回帰の見張りで、patch を持たない。誤りを 1 つに絞って入れると、回収の後段（`RemoveScene` の合流と drain の (ii) の所有の確認）が別の撤去の持つ世代を守るので、名指しの test が赤になる誤りを特定できなかった。I2 を守るのは D-1 ではなく根の待ち（`ReclaimRootAsync` の `:149`）と `RemoveScene` の合流（`Unloading.cs:240`）で、これらを変えない事を §5.2 の機械検査と構造レビューで見る。

## 6. Phase B 実装結果

**base での実測（§4 の 1。§1.2 の読みの確かめ）。** base `0bca1e21` の製品 code に `SceneRemovedLoadFailureTests` だけを置いて限定 filter（§5 の判定必須の filter）で流した。19 case 中 13 Passed・6 Failed。Failed は AC1 の 6 case（`PLoad`・`NLoad`・`NLoaded`・`NStabled`・`PLoaded`・`PStabled`）の全部で、どれも待ちの上限の言明（`did not settle`、`P`・`N`・`M` が Stable のまま）で落ちた。AC2 の 6、AC3 の 6、AC4 の 1 は Passed。§2.3 の見込みと一致し、Phase A へ戻す条件に当たらない。step は `failed`・exit 1（失敗した test があるため。`failure` は「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」の 3 行、`unity.log` に `Exiting with code 2 (Failed). One or more tests failed.`）、compile error 0、見張りは自然終了（`forcedStop` 偽）。

**実装。**

- D-1: `SceneDirector.FailedLoadCleanup.cs` の `RootReclaimedHere` の戻り値を `!HeldByOtherExecutor(rootPair, group.Root.ClosedByAncestor)` にした（前段の条件は残した）。根が Active でない時の値は今と同じ（`Claim == null && !IsUnloadStarted`）。`:42-44`・`:71-73` 相当の comment と `RootReclaimedHere` の summary を、2 つの判定を同じ述語にする理由と、根自身の閉じが立てた印を待たない理由に書き直した。`HeldByOtherExecutor`・`ReclaimRootAsync`・待ちの loop・`Unloading.cs` の合流は変えていない。
- test: `unity/Assets/OneStarMaker/Tests/Scene/SceneRemovedLoadFailureTests.cs`（新規、`.meta` 付き）。木・ゲート・記録・待ちの上限（600 frame）・`EveryRemoval_Converges` の言明（一回性、3 相の順、残り 0、次の世代の Ready）は PR #309 の branch の手順をそのまま写し、AC1〜AC4 の追加の言明を足した。AC4 は収束・一回性・残り 0 だけを言明する。AC2 は `EveryRemoval_Converges` の `Remove/*/None` と同じく、順と次の世代の言明も含めた（base で緑だった）。

**T1（D-1 を入れた working tree。base `0bca1e21` + 上の 2 file）。**

| run | filter | step | XML（total / passed / failed / skipped）・root | 所要 |
|---|---|---|---|---|
| 起点 | §5 の差し戻し中の起点 filter（10 class） | `passed`・exit 0 | 172 / 172 / 0 / 0・Passed（AC1〜AC4 の 19 case は全部 Passed） | 約 56 秒 |
| 追加 | `OneStarMaker\.Tests\.SceneSystem\.(SceneDirectorFailedLoadCleanupTests\|SceneBoundChildTests\|SceneOperationBoundaryTests)\.` | `passed`・exit 0 | 25 / 25 / 0 / 0・Passed | 約 40 秒 |

- どの run も `tools/Harness/watch-unity-run.ps1` 越しで、見張りは自然終了（`forcedStop` 偽）、compile error 0。生の XML・log・`step.json` はローカルの `TestResults/` に在り、Evidence には保存していない（T1 は判定の証拠ではない）。
- 追加の 3 class は、T1 の範囲を変えた member の利用者に広げる規則（`flow.md` のテストの段）で検索して足した。検索: `unity/Assets` の `*Tests.cs` で `StabledAction|OnStabled|FailedLoadCleanup|Reclaim|AddUIView` に当たる file のうち、起点 filter に無い Scene の class。`SceneDemandPolicyTests`（純粋な表）、`ScenesDebugCommandTests`・`SceneStreamingBackendTests`（例外を投げない）、`UICommonUIToolkitTests`（UI 層の `AddUIView` で Director を通らない）、Build・SampleGame の test（Scene の hook の失敗を作らない）は外した。

**機械検査（§5.2）。** `pwsh tools/contract-audit.ps1` は errors 0・warnings 0。`pwsh tools/docs-audit.ps1` は検査 1・2 に違反なし（警告は既存の program HANDOFF の harvest の催促だけ）。製品 code の差分は `SceneDirector.FailedLoadCleanup.cs` だけで、追加の行に `await` も `UniTask` も無く、public・internal の member と `SceneState` の行の変更も無い。新しい test の file は先頭が `#nullable enable` で、`Task.Delay`・`Thread.Sleep`・`record` は無い。

**新しい事実の分類。** なし（Phase A へ戻す条件に当たらず、B 適応も無い）。

**未実行。** 全 EditMode 回帰（全回帰ゲートで流す）。判定 C の限定 run と patch P1〜P4 の run（判定 C）。Editor の対話でのコンパイル確認はしていない（batch の run の compile error 0 で代える）。

**手順の読み。** `phase-b.md` の Unity テストの項は B の Unity テストを A3 で凍結した task に限り、`flow.md`（優先）は A3 で起点 filter を凍結していれば T1 を実装の担当が流してよいとする。この HANDOFF は §5 で起点 filter を、§0 の票で T1 の実行の権限を凍結しているので、T1 を B で流した。

**担当。** 実装・T1: この Phase B の session（A1 起草・A3 統合とは別の session）。

**XI-1 の追加（§7 の XI-1）。**

- 変えた所: `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges`（AC1）だけに、`AssertNothingLeftAsync` の後で `P`・`N`・`M` の各 `release:<id>` がちょうど 1 回である言明を足した（理由の comment 付き）。`AssertOnce` の「高々 1 回」は AC2〜AC4 と共用のまま変えていない。AC1 の他の言明・AC2〜AC4・製品の code・§1〜§5 は変えていない。
- T1（この追加を含む head。製品の code は `7314f2cf` と同じ）: filter は §5 の判定必須の filter `OneStarMaker\.Tests\.SceneSystem\.SceneRemovedLoadFailureTests\.`。`tools/Harness/watch-unity-run.ps1` 越しで、step `passed`・exit 0、XML 19 / 19 / 0 / 0（total / passed / failed / skipped）・root `Passed`、AC1 の 6 case は全部 `Passed`、compile error 0、見張りは自然終了（`forcedStop` 偽）、所要 約 75 秒（見張りの開始から終了まで）。生の結果は作業の checkout の `TestResults/ss4a-b4-xi1`（git 管理外。正本にしない）。
- `pwsh tools/contract-audit.ps1` は違反なし。
- 新しい事実の分類: なし（AC1 のどの case も release はちょうど 1 回だった）。

## 7. Phase C

- 外部実装レビュー（owner が頼んだ。PR #312 のコメント、2026-12-19T20:06Z、読んだ head `7314f2cf`）: **阻害の指摘なし**。非阻害 1 件。
  - XI-1 AC1 の test は解放を「高々 1 回」と見て、解放の記録が無いと 3 相の順の検査を飛ばす。PreUnload の後に Unity の解放だけを飛ばして終端を公開する誤りを、残りの言明（`LiveGenerationCount` 等）が Director の中で終わっていれば見逃す。AC1 の木では `P`・`N`・`M` はどれもロードを終えてから外れ、解放の失敗も入れないので、各 `release:<id>` がちょうど 1 回と言明できる。
  - 採否（進行役、2026-12-20）: **採用**。理由: AC1 の木では外す時点のどれでも `P`・`N`・`M` の Unity のロードは終わる（`PLoad`・`NLoad` のゲートは締切の後で、開けばロードを終える）ので、S1 の「何も残らず」を満たす実装は各世代を 1 回解放し、I2 の「高々 1 回」と合わせてちょうど 1 回になる。だから追加の言明は凍結した AC1・S1・I2 を満たす実装を落とさず、受け入れ条件の意味・合否を変えない（AC1 の文言の「高々 1 回」は凍結のまま。test が S1 をより直接に観測するだけ）。patch P1〜P4 の言明も変えない。費用は test の 1 か所と限定 run 1 回で、判定 C の前なので取り直しは生じない。
  - 進め方（進行役が決めた）: 判定 C の前に新しい B の session で入れ、発見 C と独立レビューはその後の head（XI-1 を含む）の全体を読む。修正差分のレビューはこの 2 つのレビューが兼ねる（発見 C には XI-1 の追加が AC1 の意味・合否を変えていない事も確かめさせる）。外部実装レビューの担当による再確認は owner が寝ていて頼めないので待たない（所見は阻害なしで届いており、`flow.md` の全回帰ゲートの前提「所見が届いて未解決の阻害の指摘が無い」を満たす）。

### 発見 C（implementation head `7474a93f`）

- 種別: 発見（GO の判定はしない）。開始の照合: 引き継ぐ commit `7474a93f` = HEAD = `origin/claude/scene-remove-pstabled-stall`、作業ツリーは clean。implementation head 欄は句で、`HEAD^..HEAD` に `docs/handoff/` 以外（`SceneRemovedLoadFailureTests.cs`）があるので implementation head は HEAD 自身。PR #312 の状態ブロック（base / head `0bca1e21` / `7474a93f`、引き継ぐ commit `7474a93f`）と一致。PR のコメントは外部計画レビュー・外部実装レビューの依頼と所見の 3 件だけで、新着は無い。
- 使用した evidence bundle の取得案内・状態: 未生成（commit 固定の完全 diff `0bca1e21..7474a93f` を読んだ。Unity は使っていない）。
- 構造適合: 合う。変更 file は §3 の責務マップの 2 つ（と `.meta`、HANDOFF、program の SS-4a の行と節）だけで、asmdef・namespace・フォルダ・Runtime / Editor の境界の変更は無い。`SceneDirector.FailedLoadCleanup.cs` は 323 → 328 行（予想 約 325。超えた分は comment）、test は 382 行（予想 約 300〜350。新規 file で、500 行・3 責務・50% 増の警報には当たらない）。
- §5.2 の機械検査: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0。`pwsh tools/docs-audit.ps1` は検査 1・2 に違反なし（警告は既存の program HANDOFF の harvest の催促だけ）。製品の差分は `FailedLoadCleanup.cs` だけで、追加の行（comment を含む）に `await`・`UniTask`・`public`・`internal` は無い。`HeldByOtherExecutor`・`ReclaimRootAsync`・待ちの loop（head の `:77-85`）の式は不変で、変わったのは `RootReclaimedHere` の戻り値と comment だけ。test の file は先頭が `#nullable enable` で、`Task.Delay`・`Thread.Sleep`・`record` は無い。
- D-1 の読み（I1〜I4）: 新しい戻り値 `!HeldByOtherExecutor(root, root.ClosedByAncestor)` は、根が Active でない時は base と同じ値（`Claim == null && !IsUnloadStarted`）で、Active の時だけ「所有・撤去の開始・祖先の閉鎖の印が無い」で true になる。部分木の閉じ（`PlanSubtreeClose`）は閉じる根自身を飛ばして印を付けない（`TreeClosure.cs:347` の `ContainsReference(roots, x)`）ので、`Remove(P)` の保留の後の `P` は印を持たず、回収は `N`・`M` を待たずに `ReclaimRootAsync` → `RemoveScene(P)` へ進む。群の外の祖先が閉じた時は根にも印が立つので今と同じく待つ（AC3）。所有のある member は `Claim` の条件で今と同じく待つ。原因の決定（`DecideReclaimReasons`・`Loading.cs:1049-1054`）と保留・`CompleteReady` は触っていない（I1）。待ちに上限は入っていない（I3）。公開面の変更は無い（I4）。
- 受け入れ条件と名指しの test: AC1〜AC4 の 4 method（19 case）が head に在り、§2.3 の言明を全部持つ（AC1: 収束・一回性・3 相の順・残り 0・次の世代の Ready・`Failed` と投げた例外・Ready に達しない・`ParentRemoved`・`NotReady` と `SceneNotReadyException`（`Failed`）・`SceneRemoval` の `Failed`。AC2: Ready・要求が `P` を返す・`Removed` と `ReachedReady`・残り 0・次の世代。AC3: `R` の終わりと決着・`R` の PreUnload が部分木の解放の後・残り 0（世代 0）・一回性。AC4: 収束・一回性・残り 0 だけ）。
- XI-1 の追加が AC1 の意味・合否を変えていない事: 変えていない。`7314f2cf..7474a93f` の test の差分は追加 8 行・削除 0 で、AC1 の method の中に `release:P`・`N`・`M` がちょうど 1 回の言明を足しただけ（`AssertOnce` と AC2〜AC4 は不変）。AC1 の木では 6 つの外す時点のどれでも `P`・`N`・`M` は Unity のロードを終える（`PLoad`・`NLoad` のゲートは締切の後の Unity のロードを止めるだけで、開けばロードを終える。`PStabled` の他の hook は投げない）ので、S1 の「何も残らず」（`LiveGenerationCount` 1・次の世代の Ready）を満たす実装は各世代を解放し、I2 の「高々 1 回」と合わせてちょうど 1 回になる。解放の失敗は注入していない。だから凍結した AC1・S1・I2 を満たす実装を落とさない。patch P1〜P4 の言明も変えていない（上の XI-1 の採否の理由と同じ結論）。
- 誤った実装の patch の言明の読み（`phase-c.md`。Unity は使わない）: P1〜P4 の全部で、誤りを入れた時に名指しの test が赤になる経路（判定必須の filter に入る、誤りの所へ到達する、assert が観測する）を head の code で読めた。赤にならない理由を示せた言明は無い。
  - P1: base の `RootReclaimedHere` に戻ると `N`・`M` が `HeldByOtherExecutor(.., true)` で待ちに入り、6 case が `RunAsync` の `settled` の言明で赤（§6 の base の実測と同じ形）。
  - P2: AC1 の要求は `AddChild(R, "P")` で失敗した `generation` は `P`、`OnStabled` の例外は `RecordOwnFault` で `OwnFault` に入るので `Loading.cs:1049` の分岐に到達する。6 つの時点はどれも締切の後なので `Remove(P)` は `Instances.cs:1311` の `RemovalMarked = true` の分岐を通る。`Removed` を先に決めると、回収の `DecideReclaimReasons` の `Failed` は `DecideReason` が上書きしないので、test の `P` の `Reason` の言明で赤。
  - P3: `PStabled` の case では `P` は Stable（Active）で `OnStabled` の途中。撤去をすぐ始めると `Claim` が付き、`CompleteReady` は `Instances.cs:756` の `pair.Claim != null` で Ready を固定せずに戻るので、test の `HasReachedReady` の言明で赤（収束しなければ `settled` で赤）。
  - P4: 6 つの時点のどれでも `N` の `OnLoaded` は正常に終わる（`end:NLoaded` が 1）。drain を経ずに終端させると `N` の PreUnload が 0 で、`AssertOnce` の「`OnLoaded` を終えた世代の `OnPreUnLoaded` はちょうど 1 回」で赤。XI-1 の後は解放がちょうど 1 回の言明でも赤になる。
- 現在の問いを阻害する findings: なし。
- 阻害しない findings（担当の決定。凍結条件の意味・合否は変えない）:
  1. `ReclaimFailedGroupAsync` の待ちの前の comment（head の `:73-75`）は、根をこの回収が外す時に member が持ちうる印の出所を「根自身の閉じの物か、Active でない根の終端を待つ祖先の drain の物」と挙げるが、群の中の根でない `NecessaryAlways` の子の保留（入れ子の `N1` の `Remove` が `N2` に立てる印。§2.4 の入れ子の行）も出所になる。その時も `N1` の保留の撤去は `N1` の Ready の後にしか始まらず、根の失敗で `N1` は Ready に達しないので、待たない結論は同じで code は正しい。直すと head が変わり独立レビューの対象とずれるので、この slice では直さない（下の移送 1）。
- 後続スライスへ移送する findings:
  1. 上の comment の印の出所の列挙に、群の中の根でない member の保留を足す事。所有は §2.4 の入れ子の行（SS-4 の §2.6 の後続の行）。
- 実行したテストコマンド: なし（発見 C は読むだけ。`pwsh tools/contract-audit.ps1` と `pwsh tools/docs-audit.ps1` だけを流した）。
- テスト結果: なし。判定必須のうち未実行: 全部（限定 run 19 case、patch P1〜P4 の run は判定 C）。D-3 の `Legacy/*/PStabled` の観測も判定 C。
- 検証の後に head が変わった場合の再利用: なし。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: P3 の撤去の flow が `OnStabled` の戻りより前に `Claim` を付けるかは、patch の書き方（判定 C の担当が言明から書く）に依る。Ready の後に撤去を始める今の形と変わらない書き方は言明（「撤去の flow をすぐ始める」）に合わないので、赤の経路は言明の範囲で成り立つと読んだ。
- 担当・モデル: Claude（Anthropic）、Phase A〜B と別の新しい session（非対話の起動）。Phase A〜B と同じ系列なので、共通の盲点がありうる。独立レビューの所見は読んでいない。

### 判定 C（implementation head `7474a93f`）

- 結論: **GO**。AC1〜AC4 の 19 case が限定 run で全部 `Passed`、patch P1〜P4 のどれでも名指しの test（の case）が入れた誤りに由来する理由で赤、§5.2 の機械検査が通り、I3・I4 の違反なし（§2.7）。
- 開始の照合: 引き継ぐ commit `5e96a88d` = HEAD = `origin/claude/scene-remove-pstabled-stall` = PR #312 の head、作業ツリーは clean。implementation head 欄 `7474a93f` は HEAD の祖先で、`7474a93f..5e96a88d` の差分はこの HANDOFF だけ。PR のコメントに新着は無い（最後は発見 C の記録）。**食い違い 1 件:** PR の状態ブロックが独立レビューの出口で更新されておらず、`引き継ぐ commit` が `c41eed4d`・独立レビューが `未実施` のままだった。判定 C の担当が決めた扱い: 引き継がずに止まる規則が守るのは「どの commit を引き継ぐか」で、HEAD・origin・PR の head・§0 の票（`5e96a88d` の tree）・§8 の独立レビューの記録が全部一致し、tree の外の写しだけが 1 工程遅れていると読めるので、引き継いだ。状態ブロックは進行役が更新する（票のとおり、この担当は書かない）。
- 検証用の checkout: `7474a93f` の新しい detached worktree（主の checkout の外。repo 相対の予算 150 + root 32 文字）。Unity 6000.6.9f1、EditMode、`-WithGraphics` なし。各 run の前後で `git status --porcelain` が空である事を確かめた。他の Unity は起動の前に 0 個（CIM）。どの run も `tools/Harness/watch-unity-run.ps1` 越しで、見張りは exit 0・自然終了（`forcedStop` 偽）、compile error 0。
- 限定 run（patch なし、filter `OneStarMaker\.Tests\.SceneSystem\.SceneRemovedLoadFailureTests\.`）: step `passed`・exit 0、XML 19 / 19 / 0 / 0（total / passed / failed / skipped）・root `Passed`。XML の case 名で AC1 `Remove_DuringLoad_ThenOwnOnStabledThrows_Converges` の 6（`PLoad`・`NLoad`・`NLoaded`・`NStabled`・`PLoaded`・`PStabled`）、AC2 `Remove_DuringLoad_NoFault_ReachesReadyThenRemoved` の 6、AC3 `RemoveThenRoot_DuringLoad_ThenOwnOnStabledThrows_Converges` の 6、AC4 `LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges` の 1 を確かめた。所要 約 9.5 分（Library の初回の import を含む）。
- 誤った実装の patch（§5.3 の言明から書いた。製品の code だけを変え、`git apply --check` で当たる事を確かめ、run の後に `git checkout -- unity/Assets/OneStarMaker/Scripts` で戻した）:

| patch | 変えた所 | 受け入れ条件 | step・XML（total / passed / failed） | 赤になった case と理由（XML の message） |
|---|---|---|---|---|
| P1 | `FailedLoadCleanup.cs` の `RootReclaimedHere` の戻り値を base の `Claim == null && !IsUnloadStarted && !IsActive` に戻す | AC1 | `failed`・exit 1、19 / 13 / 6 | AC1 の 6 case 全部。`did not settle: P=Stable N=Stable M=Stable`（待ちの上限） |
| P2 | `Loading.cs` の `OwnFault` が一致する分岐で、群の根かつ `RemovalMarked` の時だけ `DecideReason(Removed)` を `Failed` より先に呼ぶ | AC1 | `failed`・exit 1、19 / 13 / 6 | AC1 の 6 case 全部。`P reason`（`P` の `Reason` の言明） |
| P3 | `Instances.cs` の `Remove` の「締切の後・Ready の前」の分岐で、相手が Active なら印を立てずに `DecideReason(Removed)`・`CloseSubtreeOf`・`RemoveForRemovalAsync(pair).Forget()` | AC2 | `failed`・exit 1、19 / 17 / 2 | 名指しの AC2 `PStabled`: `P reached Ready`（`HasReachedReady` の言明）。名指しの外で AC1 `PStabled` も `P reason` で赤（patch が原因を `Removed` に先に決めるため。名指しの case の赤には影響しない） |
| P4 | `FailedLoadCleanup.cs` の待ちの loop で、根をこの回収が外す時、根の閉じで印を持つ Active で所有の無い根でない member を、辞書から外して `Fix(Removed)`・`PublishEnd` だけで終端させる（drain・3 相を経ない） | AC1 | `failed`・exit 1、19 / 13 / 6 | AC1 の 6 case 全部。`OnLoaded without OnPreUnLoaded: N`（一回性の言明） |

  - どの patch の run も、step の `failure` は失敗した test による物だけで、compile error 0。所要は各 約 45 秒。
- §5.2 の機械検査（`7474a93f` の clean な checkout）: `pwsh tools/contract-audit.ps1` は exit 0、errors 0・warnings 0。`pwsh tools/docs-audit.ps1` は exit 0、検査 1・2 に違反なし（警告 6 件は既存の program HANDOFF の harvest の催促）。製品 code の差分（`git diff 0bca1e21 7474a93f -- unity/Assets/OneStarMaker/Scripts`）は `SceneDirector.FailedLoadCleanup.cs` だけ（追加 12・削除 7）で、追加の行に `await`・`UniTask`・`public`・`internal` は無い。`HeldByOtherExecutor`・`ReclaimRootAsync` の本体は base と同じ（抜き出して比べた）、待ちの loop の式は不変（差分は comment だけ）、変わった式は `RootReclaimedHere` の戻り値だけ。asmdef・`SceneState` の変更なし。test の file は先頭が `#nullable enable` で、`Task.Delay`・`Thread.Sleep`・`record` は無い。
- I3・I4: 待ちに上限・timeout・frame の照合は入っていない（上の差分）。公開 API・`SceneState`・asmdef・`05-scene.md` の変更なし。違反なし。
- D-3 の観測（合否にしない）: PR #309 の branch（`05fc8716`）の `SceneNoReadyHoldTests.cs`（と `.meta`）だけを同じ checkout に置き、filter `SceneNoReadyHoldTests\.EveryRemoval_Converges\(.Legacy/(PLoad|NLoad|NLoaded|NStabled|PLoaded)/PStabled.\)` で 1 回流した。step `passed`・exit 0、XML 5 / 5 / 0 / 0。`Legacy/PLoad/PStabled`・`Legacy/NLoad/PStabled`・`Legacy/NLoaded/PStabled`・`Legacy/NStabled/PStabled`・`Legacy/PLoaded/PStabled` の 5 組が全部 `Passed`（600 frame の内に終わった）。run の後に file を消し、checkout は clean に戻した。
- 使用した evidence の取得案内・状態: evidence bundle（限定 run・patch の run・D-3 の run の生の結果、patch の file、D-3 の test の file、機械検査の出力、run の条件の `commands.txt`。結論・所見は入れていない）と C' blind bundle を、Artifact Storage の task `ss4a-pstabled-stall` に `evidence stage` し、別 process の fetch で確かめた（取得案内は主の checkout の `artifacts/handoff-guides/ss4a-pstabled-stall/`）。
- 現在の問いを阻害する findings: なし。後続スライスへ移送する findings: なし。
- 判定必須のうち未実行: なし（実機の証拠は凍結でなし）。未確認事項: なし。検証の後に head が変わった場合の再利用: なし（head は変わっていない）。
- 全回帰ゲート: 未実施（証拠の監査の後、最終の head で 1 回）。
- 担当・モデル: Claude（Anthropic）、実行と判断を 1 つの新しい session（非対話の起動）で行った。実装・発見 C・独立レビューとは別の session。Phase A〜C と同じ系列なので、共通の盲点がありうる。

### 全回帰ゲート（implementation head `7474a93f`）

- 結論: **通過**。step `passed`・exit 0、空 filter、`-WithGraphics`、対象は最終の head、Unity は自然終了、XML 4509 件・failed 0・root `Passed`。既知の失敗の受容・絞った run・終了 stall の例外のどれも使っていない。
- 開始の照合: 引き継ぐ commit `37b4557c` = HEAD = `origin/claude/scene-remove-pstabled-stall` = PR #312 の head、作業ツリーは clean。implementation head 欄 `7474a93f` は HEAD の祖先で、`7474a93f..37b4557c` の差分はこの HANDOFF だけ（全 EditMode の入力に届かない）。PR のコメントに判定 C の記録の後の新着は無い。前提（判定 C の GO、証拠の監査の PASS、外部実装レビューの所見の到着と阻害の指摘なし、判定 C と証拠の監査の突き合わせ）は §7・§8 の記録で全部済んでいる。
- 流した head と checkout: `7474a93f`。判定 C が残した detached worktree `D:/repositories/unity/osm-v/ss4a-j`（HEAD `7474a93f`、run の前後で `git status --porcelain` が空）。起動の前に CIM で数えた `Unity.exe` は 0 個（見張りの `unityAtStart` も空）。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <worktree>/TestResults/ss4a-gate-full`（`Start-Process` で切り離して起動。runner へは `-WithGraphics` だけが渡り、`-Filter` は空）。step の `filter` は空、`withGraphics` は真、Unity 6000.6.9f1、EditMode。
- step: `status=passed`・`exitCode=0`、`failure` なし、compile error 0、Unity の process の終了コード 0（`unity.log` の `Test run completed. Exiting with code 0 (Ok).`）。
- 見張り: `watchExit` 0（`runner-exited`）、`forcedStop` 偽、`xmlComplete` 真、`stepPresent` 真。停止はしていない（`stall-note.json` なし）。
- XML: total 4509 / passed 4452 / failed 0 / skipped 57 / inconclusive 0、root `Passed`。skipped 57 は全部 `[Explicit]` 等の既存の手動実行の test（`StreamingPolicyMeasurementTests` 7、`ContentUnits` の case 16、`OverlayFromLocalEditsR8Tests` 2、`PlayerKindEndToEndTests` 13、`PlayerOverlayEndToEndTests` 19。見張りの `nonPassedCases` で確かめた）で、failed・Inconclusive は無い。
- 受容した失敗: なし。
- 所要時間: 約 49.5 分（Unity の process 06:11:24〜07:00:52 JST。XML の duration 2920 秒）。`flow.md` の目安（約 34〜45 分）より長いが、test の件数（4509）が目安の時より増えている事と合い、合否には関わらない。
- 証拠: run の生の結果（`results.xml`・`unity.log`・`step.json`、見張りの `watch-summary.json`・`launcher.json`・runner の標準出力と標準エラー。計 7 file）を Artifact Storage の task `ss4a-pstabled-stall` に `evidence stage`（locality `local`）し、別 process の fetch で status passed・file 数一致・`results.xml` を読めた事を確かめた。取得案内は主の checkout の `artifacts/handoff-guides/ss4a-pstabled-stall/gate-full-7474a93f.md`（git 管理外）。判定 C の bundle・C' の bundle には入れていない。
- 担当・モデル: Claude（Anthropic）、実行と合否の読みを 1 つの新しい session（非対話の起動）で行った。実装の session ではない。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 完了（`7474a93f`）、証拠の監査 完了（`7474a93f`、PASS）
- 独立レビュー 1 巡目（読んだ head `7474a93f`）: **阻害の指摘なし**。担当は OpenAI Codex（`gpt-5.6-luna`、effort high、`codex exec`、read-only、新しい session）で、Phase A〜C に関与していない別系列。blind の入力は進行役が固定 commit から作った packet だけ（凍結版 `21ae45f8` の HANDOFF、`7474a93f` の HANDOFF の §6、`0bca1e21..7474a93f` の完全 diff（HANDOFF を除く）、`7474a93f` の `unity/Assets/OneStarMaker` と `AGENTS.md`、B の T1 の生の結果 3 run、規則の文書）。発見 C・外部実装レビューの所見と PR は渡していない。静的レビューで test は流していない。
  - 確かめた事: D-1 は `RootReclaimedHere` を `ReclaimRootAsync` と同じ所有の判定に揃え、新しい待ち・timeout・公開 API・`SceneState` の変更は無い。I1〜I4・AC1〜AC4・§5.2 の機械検査の対象に違反なし。新しい test は `#nullable enable` で `record`・`Task.Delay`・`Thread.Sleep` は無い。T1 の生の結果（172/172、25/25、19/19、compile error 0、強制停止なし）は §6 と合う。
  - 非阻害: R1-N1 AC3・AC4 も解放を「高々 1 回」でしか見ず、解放を飛ばして終端と数だけを整える誤りを通す余地がある（凍結した AC3・AC4 の言明は「高々 1 回」で、この diff は解放の経路を変えていないので blocker の基準に当たらない）。採否（進行役、2026-12-20）: **不採用（後続の入力）**。理由: XI-1 を採ったのは、D-1 が変えた経路（回収 → `RemoveScene(P)` → drain）を AC1 が観測するからである。AC3（`R` の撤去が部分木を引き取る）と AC4（旧い `UnloadScene` の撤去）の解放は D-1 が触らない既存の経路で、AC3・AC4 は patch を持たない回帰の見張り（§5.3 の注記）である。ここで足すと B の往復が 1 回増えるが、この slice の問いの証拠は増えない。既存の撤去の経路の解放の観測を強めるのは、Scene の test の後続の改善の入力として program に結ぶ。
  - 見られなかった範囲: test の実行、base の実測の生の結果（packet に入れていない。§6 の記録だけ）、§2.4 の入れ子と SS-4 の遷移の層（凍結の対象外）。
  - 独立性: 別系列（OpenAI）。
- 証拠の監査 1 巡目（読んだ head `7474a93f`）: **PASS（阻害の指摘なし）**。担当は OpenAI Codex（`gpt-5.6-luna`、effort high、`codex exec`、read-only、独立レビューとは別の新しい session）で、実装にも判定にも関わっていない別系列。入力は判定 C が stage した C' blind bundle と evidence bundle（進行役が `artifacts.ps1 fetch` で packageSha256 を照合して取得し、加工せずに packet に置いた）、`7474a93f` の `unity/Assets/OneStarMaker`・`AGENTS.md`・`tools/Harness/README.md`、規則の文書だけ。発見 C・判定 C・外部レビュー・独立レビューの所見と PR は渡していない。
  - 確かめた事: 限定 run は implementation head・凍結した filter・19 case（AC1 6・AC2 6・AC3 6・AC4 1）が XML で全部 `Passed`、step `passed`・exit 0、自然終了、compile error 0。patch P1〜P4 は製品の code だけを変え、P1・P2・P4 は AC1 の 6 case が、P3 は名指しの AC2 `PStabled` が、入れた誤りに由来する理由で Failed。機械検査は凍結した期待どおりで、I3・I4 の違反なし。D-3 の 5 組は観測として読めた（合否に入れていない）。
  - 非阻害: A1-N1 blind bundle の diff は HANDOFF を除くが、機械検査の出力の製品の差分の検査には HANDOFF の追加の行が出る（製品の code・AC・I3・I4 の対象に影響しない）。A1-N2 P3 の run では名指しの外の AC1 `PStabled` も赤（同じ誤りの波及で、判定定義の「名指しの test が赤」を満たす）。どちらも対処しない（記録だけ）。
  - 見られなかった範囲: test の再実行、全回帰（ゲートの範囲）、PR。
- 判定 C と証拠の監査の所見の突き合わせ（進行役、2026-12-20。両方の記録の後に初めて並べた）: 結論は GO と PASS で一致する。限定 run 19/19、patch P1〜P4 の赤の case と理由（P3 の名指しの外の AC1 `PStabled` の赤を含む）、機械検査、I3・I4、D-3 の観測の読みも一致し、食い違う所見は無い。証拠の監査の A1-N1・A1-N2 は判定 C の結論を変えない。独立レビューの R1-N1（AC3・AC4 の解放の観測）と発見 C の移送 1（comment の印の出所）は後続の入力として残す。全回帰ゲートへ進める。


## 9. Phase D

- マージの判断: owner の指示（2026-12-19T20:08Z、Phase B の session の会話）「何も指摘なければ phase D やってマージ、後始末までやってもらう感じで頼む」。進行役の読み: 発見 C・独立レビュー・判定 C（GO）・証拠の監査（PASS）のどれにも阻害の指摘が無く、全回帰ゲートを最終の head で通過し、Phase D の保存・引渡し確認が済んだ時だけマージする。条件は全部そろった（§7・§8・下）。非阻害の指摘の採否は担当が決めた（XI-1 は採用、R1-N1・A1-N1・A1-N2・発見 C の 1 件は記録か後続の入力。§7・§8）。Phase A へ戻す条件にも owner の価値判断が要る事項にも当たらなかった。
- 保存・引渡し確認（`review-evidence.md` の「Phase D の保存・引渡し確認」、進行役、2026-12-20）: 採用した Evidence は 3 つで、どれも Artifact Storage の task `ss4a-pstabled-stall` に stage 済み（locality `local`）: 判定 C の evidence bundle、C' blind bundle、全回帰ゲートの run の生の結果。取得案内は主の checkout の `artifacts/handoff-guides/ss4a-pstabled-stall/`（git 管理外）の `judge-c-evidence-7474a93f.md`・`cprime-blind-7474a93f.md`・`gate-full-7474a93f.md`。受け取り側の確認: 進行役（送信した担当とは別の session）が 3 つとも取得案内の reference と packageSha256 で `fetch` し、status passed（manifest と全 entry の照合）で、中身を読めた（前の 2 つは証拠の監査の packet に使った。全回帰ゲートの `results.xml` は Passed・4509 件・failed 0 を読めた）。独立レビューの packet（進行役が固定 commit から作った物）は scratchpad に在り、入力は全部 tracked の commit と上の B の T1 の生の結果から再生できるので保存しない。未保存の採用 Evidence は無い。`evidence schedule status`（非仮想化の pwsh）は `passed`（job の前回の run は 2026-12-20 03:00 JST、次は 2026-12-21 03:00 JST）。
- harvest（次の commit）: `05-scene.md` §5.14 の「確かめていること」に `SceneRemovedLoadFailureTests` と PR #312 を足す（契約の本文は変えない。D-4）。`SCENE_SYSTEM_PROGRAM.md` の §0 の票と §9 の SS-4a に完了の記録と残る入力（独立レビューの R1-N1、発見 C の移送 1、D-3 の観測の結果）を書く。harvest は文書だけを変えるので、全回帰を流し直さない（`flow.md` の「通過の後に head が変わった時」）。
- 効果の測定（`flow.md`）は PR の本文に書く。

