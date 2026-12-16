# Scene System SS-2: 親の個体の 1 回の Remove で、受理済みの要求とロード中の子孫まで閉じる（slice）

## 0. メタデータ

- type: `slice`
- status: `C`（全回帰ゲートは通過（`0590cbf1`。2 回目は owner の決定で落ちた class に絞った。§7）。差し戻し 4 巡目（全回帰ゲートで落ちた描画の test の書き直し）を B で直した。発見 C の修正差分の確認は完了し、阻害の指摘なし。判定 C の再利用の点検は GO を保った（§7、`0590cbf1`。限定 run を取り直し、patch の run は 31 件とも再利用）。修正差分と取り直した証拠の証拠の監査は PASS、判定 C との突き合わせは食い違いなし（§8）。Phase D が残る）
- branch: `claude/ss2-subtree-removal`（`develop` の `2d0a6ad7` から）
- implementation base commit: `2d0a6ad7`（PR #293 のマージ後の `develop`。code の行番号は全部この commit の物）
- implementation head commit: `0590cbf1`（差し戻し 4 巡目の後。test だけの変更。前の head は `09d6cb51`・`271c5204`・`eb184197`・`12626874`）
- A3 凍結記録: owner（root）、2026-12-16、対象 revision 3。revision 4（§4.6・§5.2 の B2 の行と、§5.3・§5.4 の名指しの method の追加）は owner が 2026-12-17 に採った（§5.6）。根拠: owner が「（M1 を）始めて。何もなければ凍結して」と指示し、凍結の前の実測 M1 が凍結条件の意味・合否を変えなかった（§5.6）。U-1 は owner が推奨の R を採った
- risk: `high`（所有者・寿命・公開 API・並行処理を変える）
- owner: root（依頼者）
- created: 2026-12-16
- expires: 2027-03-31、または Phase D の harvest
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md` §5.14（木の契約・失敗の 3 分類・解放の失敗の終端）、`21-scene-streaming.md` §8（季節の枝の閉じ方）、`docs/handoff/SCENE_SYSTEM_PROGRAM.md` §9（SS-2 の完了と SS-3・SS-5 への移送）
- 由来: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-2（C6・C11・R2-5・R2-6、SS-1 から移送した 8 項目）、SS-0 の結果（PR #294、`7a9fc1e1` の `docs/handoff/SCENE_SYSTEM_SS0_SPIKE.md`）、SS-1 の最終の HANDOFF（`c5fa0ba9` の `docs/handoff/SCENE_SYSTEM_SS1_INSTANCE_CONTRACT.md`）、PR #285 の受け入れ条件（`85af2c71^` の `docs/handoff/SCENE_OPERATION_LIFETIME.md`）
- Phase A snapshot の取得案内・状態: 不要（判定 C の照合 script・機械向けの期待値を持たない。凍結した入力は tracked の HANDOFF だけ）
- Phase B result snapshot の取得案内・状態: 不要（判定 C は自分の run の XML で判定する。B の T1 の生の結果は検証用の checkout の `TestResults/b-t1-run5` にあり、正本にしない）
- 凍結の前の実測 M1 の生の証拠の取得案内・状態: 主の checkout の `artifacts/handoff-guides/ss2-subtree-removal/ss2-m1-raw.txt`（git 管理外）。Artifact Storage の task `ss2-subtree-removal` に stage 済み
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の bundle（限定 run・patch 31 件の run の生の結果、patch、diff、機械検査。判定の結論・所見は含まない）。取得案内は主の checkout の `artifacts/handoff-guides/ss2-subtree-removal/judge-c-evidence.md`（git 管理外）。Artifact Storage の task `ss2-subtree-removal` に stage 済み。新しい head `09d6cb51` の取り直しの bundle（限定 run と patch 24 件の run、W5 の当て直し）も同じ取得案内の「取り直しの bundle」の節にある。どちらも送信側の fetch は通った。受け取り側の取得の確認は未。差し戻し 4 巡目の後の限定 run の取り直し（`0590cbf1`）も同じ取得案内の「取り直しの bundle（0590cbf1）」の節にあり、送信側の fetch は通った
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。1 巡目の bundle（凍結した計画 §1〜§5.5、§6 の本文、完全 diff、head の T0・T1）。取得案内は主の checkout の `artifacts/handoff-guides/ss2-subtree-removal/cprime-blind-bundle.md`（git 管理外）。Artifact Storage の task `ss2-subtree-removal` に stage 済み。送信側の fetch は通った。C' 1 巡目の所見（答えの全文・指示書・log）は同じ所の `cprime-r1-findings.md`。2 巡目の追加入力（修正差分・C' 用決定記録 版 1・新しい head の T0／T1）は `cprime-r2-input.md`、2 巡目の所見と決定記録 版 2 は `cprime-r2-findings.md`、新しい head への証拠の監査の所見と決定記録 版 3 は `cprime-r3-audit.md`、差し戻し 4 巡目（`0590cbf1`）の監査の追加入力と所見は `cprime-r4-audit.md`（どちらも stage 済み、送信側の fetch は 2 巡目の追加入力で通った）
- 引継ぎ票:
  - 次の Phase・役割: flow.md の「落ちた時」の順。(1) 修正差分 `09d6cb51..0590cbf1`（test だけ）のレビュー（発見 C の担当）は完了（§7 の 4 巡目。阻害の指摘なし）。(2) 判定 C の再利用の点検: 完了（§7。GO を保つ。限定 run の取り直しの証拠は §0 の案内の「取り直しの bundle（0590cbf1）」）。(3) `risk: high` なので、修正差分と取り直した証拠の証拠の監査（C'）: 完了（§8。PASS、突き合わせに食い違いなし）。(4) 全回帰ゲート: 通過（§7。2 回目は owner の決定で、1 回目に落ちた class を `-WithGraphics` で `75af5a86` に流した）。(3) の C' が PASS なら、判定 C と監査の所見の突き合わせの後に Phase D（owner のマージ判断）
  - その後: 修正差分のレビュー（発見 C。C' の 2 巡目までの範囲の外の test だけの変更なら、修正差分だけ）、判定 C の再利用の点検（`D` が test の file だけなら、flow.md の手順で patch の run は再利用できる見込み。限定 run は取り直す）、証拠の監査（`risk: high`）、最終の head で全回帰ゲート（`-WithGraphics`、空 filter）
  - 読む範囲: B は既定（§0〜§5、§6〜§8）
  - 必要な権限: B は test（必要なら製品）の変更と、検証用の checkout の Unity（`-WithGraphics` で `SampleGame.Tests.Rendering.Vfx.SeasonMajorEventPlayTests` を流す。他の session の Unity と重ねない）
  - 停止規則: 書き直しが §4.6 の行で説明できない言明の変化を要するなら A へ戻す
  - 引き渡さないもの: §7 の発見 C・判定 C の所見と結論、§6 の差し戻しの記録のうち発見 C の所見を C' へ

## 1. A0 planning packet（代替構成のレビューはこの節だけを読む）

### 1.1 目的と利用者

- 目的: 親 Scene の個体に対する 1 回の Remove によって、受理済みの要求、ロード中の個体を含む子孫全体の寿命が安全に収束する契約を完成させる。ゲーム側が Framework 内部の状態や処理順序を理解し、個別に待機・追跡・回収する必要がない状態を目指す。SampleGame の季節の枝の撤去を、親 1 回の await に置き換えられることを具体的な利用者側の成果とする。
- 利用者: (a) OSM で Scene の枝（親とその子孫）を出し入れするゲーム開発者。画面の切替を書く人と、Streaming のように継続して追加・撤去する仕組みを書く人。(b) Scene System を変更する担当（人と AI）。

### 1.2 現況（base `2d0a6ad7`）

**SS-1 が完成させた事（出発点。作り直さない）。** 新しい入口 `IScenes`（`Add` / `AddChild` / `Remove` / `Find`）、個体の参照 `ISceneInstance`（`WhenReady`・`WhenEnded`・`IsClosing`・service の公開）、要求の値 `SceneRequest`・`SceneRemoval`、終わりの理由 `SceneEndReason`（`Removed`・`ParentRemoved`・`Withdrawn`・`Failed`・`DirectorClosed`）、生成の需要と取り下げ、生成の失敗の回収、保留の消費を個体の Ready へ移した事。契約は `05-scene.md` §5.14。そこに「木の契約は未成立」とある〔確認〕。

**親の Remove は、親の個体の終わりで戻る。子孫の全部は待たない**〔調査〕。親の撤去は `CollectLoadedDescendants`（`SceneDirector.Unloading.cs:605-672`）で子孫を同期に分ける。

| 子孫の状態 | 今の扱い | 親が待つか |
|---|---|---|
| Active（Initializing / Stable） | 親の flow が撤去の所有を取り、3 相で一緒に外す（`:637`） | 待つ |
| Active で、別の撤去の flow が所有を持つ | 飛ばす（`:621-624`） | 待たない |
| ロード中で、子の群の締切の前 | 群の取消（`CancelGroup`）。掃除は Forget の flow（`SceneDirector.Instances.cs:667`） | 待たない |
| ロード中で締切の後、または群の根でない NecessaryAlways の子 | 回収の予約（`ParentReclaim`）。子の Ready の後に撤去（`:663-665`） | 待たない |
| 受理済みで未登録 | `CascadeParentRemoved` → `CloseUnregistered`（`Instances.cs:677-689`）。ただし親を `ParentCore` に結んだ世代だけ。親が Active でない時に受理された名前だけの Add は親に結ばれないので届かない（`Instances.cs:289-295`） | 待たない |

取消の経路（`CleanupCanceledSceneCore`、`Unloading.cs:716-878`）は、登録済みの子孫を全部待ってから自分を掃除する。通常の撤去の経路だけが待たない〔調査〕。

**閉じ始めた親の下に、まだ子が作られうる**〔調査〕。

- 名前だけの Add が閉じ始めた祖先を解決した時、祖先を作り直そうとして `LoadSceneBase` が既存の組を返し、`GenerationStop(ParentRemoved)` で止まる（`Loading.cs:670-685`）。旧い入口は `InvalidOperationException`、新しい入口は `SceneNotReadyException(ParentRemoved)` になる（SS-1 の T13）。世代は受理されてから失敗する。
- Director が作る子（NecessaryAlways / IncrementalAlways）と自動生成の祖先は、親の組を引いて結ぶ時に `IsClosing` を見ない（`Loading.cs:1243-1251`）。親の PreLoad の後の子の生成の loop（`:1304-1327`）は閉鎖だけを見る。〔推論〕`PreLoaded` の通知の購読者が同期に親を Remove すると、`CascadeParentRemoved` が列挙を終えた後に IncrementalAlways の子が新しい群で作られうる。
- `AddChild` は閉じ始めた親を同期に拒む（`ParentLeaving` / `ParentEnded`、`Instances.cs:267-275`）〔調査〕。

**同じ名前の次の世代は、前の世代が辞書から外れるのを frame ごとの照合で待つ**（`Loading.cs:608-642` の `while` と `UniTask.Yield`）〔確認〕。前の世代が解放の失敗で残れば、次の世代を `Failed` で止める（`:620-624`）。

**撤去の中の例外**〔調査〕。

| 例外 | 今の扱い |
|---|---|
| 片付けの hook（`OnPreUnLoaded` / `OnAfterUnLoaded`）、ViewOut、取消の callback（`CancellationTokenSource.Cancel` の中で Game の code が投げる） | 生成の失敗の回収（印 `FailureReclaim`）の中だけ、hook の例外をログして進む（`SceneBase.cs:397-413`、`FailedLoadCleanup.cs:133-143`）。通常の撤去では例外が flow を止め、止まった個体は開き直さずに解放の失敗として閉じたまま残る（`Unloading.cs:307-337`。SS-1 の revision 14 の暫定）。ViewOut は回収の中でも包まれない |
| Unity の Scene の unload（実体の解放） | `FixReleaseFailure` で解放の失敗を保存し、投げ直す（`Unloading.cs:587-598`）。`WhenEnded` は完了しない（`Instances.cs:1162-1186` が意図的に完了させない）。2 回目の新しい `Remove` は即座に失敗し、同じ名前の Add は `Rejected(ReleaseFailed)` |
| Director の閉鎖 | `DirectorClosed` で終わり、`Remove` は `ObjectDisposedException`（`SceneDirector.cs:359-445`） |

3 相の各相は全部の個体を settle してから最初の例外を投げ直すので、1 つの失敗が次の相を止める（`Loading.cs:1721-1740`）〔調査〕。

**SampleGame の季節の枝の閉じ方**（`SessionSeasonController.cs:321-367`）〔調査〕。発行元を同期に止めた後、4 段の待ちを重ねる: 名前の旧い `UnloadScene` と個体の終わりの待ち、`_registry.WaitAllIncomplete`、`_tracker.WaitAllLive`（遅れて消える Lighting のため）、`_distance.WaitDrainedAsync`。これを支える Game の code は約 970 行ある（program §2.3）。

| 発行元 | 入口 |
|---|---|
| 季節と源流のセル | 新しい入口の名前の `IScenes.Add`（`ReadyAdder`。`SceneBase` を返し、個体の参照は返さない） |
| 距離のセル | 旧い `ISceneOperations.BeginAdd` / `BeginUnload`（名前） |
| companion、major Event | 旧い `ISceneController.AddScene` / `UnloadScene`（名前） |

**閉じている途中の枝に、発行元がまだ名前で Add を出しうる**〔確認〕。InGame を出る時の撤去では、`SessionSeasonController` を止めるのは `InGameSessionScene.OnPreUnLoadedImpl`（`InGameSessionScene.cs:151-167`）で、3 相では子孫の相の後に走る。子孫が外れている間、発行元はまだ生きている。今、その間に出た名前だけの Add は T13 で失敗して終わる。（**凍結の前の実測 M1-c で訂正:** Play で InGame を出る唯一の経路 `ResultScene.OnStabledImpl` は、`SwitchScene` の前に同期で `StopWorldOperations`（`SessionSeasonController.cs:280-295`）を呼び、距離の Tick・companion・major Event の発行を全部止める（`ResultScene.cs:39-44`）。今の code では、撤去の間に新しい名前だけの Add は出ず、出うるのは Stop の前に発行済みの Add だけ。上の文は、`OnPreUnLoadedImpl` だけを見た誤り）

**季節の切替は Play では起きない**〔調査〕。`RequestSeasonAsync` を切替として呼ぶのは test だけで、Play で枝の撤去を通るのは、InGame を出る時の Session ごとの撤去（`ResultScene.OnStabledImpl` → `SceneFlow.EnterOutGame` → `SwitchScene`）である。

### 1.3 要求

1. SS-1 の公開 API と個体の寿命の契約を出発点とし、不必要に再設計しない。
2. 親の閉鎖と子の受理の競合について、新旧の入口、内部の生成、全部の LoadType に共通する不変条件を定義する。
3. 旧い世代の収束と新しい世代の生成を分ける（R2-5: 旧い世代の名前を key にした資源の解放の前に次の世代を生成しない事と、旧い枝の drain が次の世代の要求を待たない事を対にする）。
4. Game の終了 hook の例外と、Framework の実体の解放の失敗を区別する。前者は原則として記録して撤去を続ける方向で検討する。
5. `IsClosing` の一方向を保つ。
6. 正常な終わり、部分的な解放の失敗、Director の閉鎖を混同しない（R2-6: 正常な終わりは、対象の世代の手順と資源の解放が終わった事）。
7. 外部の処理（hook と I/O）が正常に戻る前提で、収束が有限である事を説明する。polling や timeout による打ち切りを、正常な収束の保証として扱わない。
8. SceneDirector の責務の分割（SS-5）と遷移の再設計（SS-4）を前倒ししない。
9. SS-1 から移送した 8 項目を、主目的との関係で「今回解く」と「後続へ送る」に理由つきで分ける。既存の契約違反を安易に送らない。
10. 既存の test と SS-0 の証拠を再利用し、同じ問題の再調査と同じ保証の重複の検証を避ける。

### 1.4 制約（常時契約から本文へ転記）

`SceneState` の 14 値を減らさず並べ替えず足さない（状態の変更は `SceneLifecycleManager`）。Game → Framework の一方向、asmdef の参照を足さない。資産は `IAssetManagement` 経由。公開 API のログは `ILogger<T>`（`ZLogger*` を出さない。Director のログは SS-1 と同じ `Debug.LogException` のまま）。`record` と `init` を使わない。新規・編集の `.cs` の先頭に `#nullable enable`。破棄されうる `UnityEngine.Object` は `== null`。Editor の code を Runtime に置かない。test で `Task.Delay` / `Thread.Sleep` を使わない。観測の span の名前・stage・`osm.scenes` の既存の項目は変えない（足すだけ）。path は `tools/path-budget.json`。参照 0 を削除の理由にしない。

### 1.5 対象外

- 発行元（距離・companion・major Event・源流）を新しい入口や `AddChild` へ移す事、Game の台帳（`IssuedSceneOperationRegistry`・`SceneTerminalTracker`・`DistanceSceneOperations` 等）の削除、Streaming の backend の統合（SS-3）。
- 遷移（Switch・GoBack・表示・履歴）の再設計（SS-4）。SceneDirector の file・class の分割、印の書き手の構造の整理（SS-5）。
- 同じ名前の 2 個体の共存、周辺の名前 key の変更（program §7）。
- 解放の失敗からの自動の再試行と、資源の回復の仕組み（§2 で理由を書く）。
- Update の Scene 単位の停止、描画の制御。

### 1.6 このスライスが答える問いと、後続へ送る問い

- 答える問い: 「親の個体への 1 回の Remove で、受理済みの要求とロード中を含む子孫の全部が、どの入口・LoadType・受理の時点でも、外部の処理が戻る限り有限の時間で終わる（または解放の失敗として終端する）か。その契約の上で、SampleGame の季節の枝の撤去は、発行元を止めて親を 1 回 await するだけになるか。」
- 後続へ送る問い: §2 の「ここでは答えない問い」。

### 1.7 未決事項（A0 の時点）

- 閉じ始めた祖先の下への名前だけの Add を、拒むか、次の世代の要求として受けるか（program §13 の未確認。program の C11 の文言は後者）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: §1.6。

### 2.1 進める最低条件

**不変条件**（起きてはいけない事）

| # | 守る主張 | 主張を崩しうる既存の経路（洗った範囲） |
|---|---|---|
| N1 | **閉じ始めた個体の部分木に、閉じ始めの後で新しい世代を作らない・結ばない。** どの入口（新しい `Add` / `AddChild`、旧い `AddScene` / `BeginAdd`、遷移の中の Add）でも、内部の生成（NecessaryAlways / IncrementalAlways の子、祖先の自動生成）でも同じ。判定は直接の親だけでなく祖先の鎖の全部を見る | 名前だけの Add の祖先の解決（`Instances.cs:286-300`・`:380-397`、`Loading.cs:670-685`）、内部の生成が親の `IsClosing` を見ない所（`Loading.cs:1243-1251`・`:1304-1327`・`:1495-1523`）、通知の購読者からの同期の再入（`Loading.cs:1299` の `PreLoaded`、撤去の `PreUnloading`）、受理の後に親の Stable を待つ `AddChild`（`Loading.cs:646-652`）、同じ名前の通過待ち（`:608-642`）、直接の親だけを見る `AddChild` の判定（`Instances.cs:272`）と、印の立たない孫（予約の子の NecessaryAlways の子。`Unloading.cs:646-666` は再帰しない、`Instances.cs:693-700` は直接の子だけ）、同じ名前の次の世代 P' が受理された後の名前だけの Add が辞書の旧い P を引いて結ぶ所（`Loading.cs:1132-1136`・`:1243-1251`）。探索した境界: `SceneSystem/` の Runtime の受理と生成の経路。未確認: 遷移計画の中の Add が別の経路を持つか（旧い入口を通る見込み〔推論〕） |
| N2 | **親の撤去の正常な完了は、閉じ始めの時点でその部分木に属した全部の世代の終端の後である。** 完了とは、新しい `Remove` の正常な戻り、親の `WhenEnded`、旧い Unload の戻り、親の `Removed` の通知である | §1.2 の表の「待たない」の 4 行。取消の掃除が Forget の flow（`Instances.cs:667`）。別の leader の所有を飛ばす所（`Unloading.cs:621-624`）。`CascadeParentRemoved` が `ParentCore` の無い受理（`Lineage` だけで祖先を持つ受理。表示の Show の間に受理された旧い Add など、`Loading.cs:592`）を拾わない所（`Instances.cs:289-295`・`:680`） |
| N3 | **同じ名前の次の世代は、旧い世代が正常に終わって辞書から外れた後にしか登録・ロードされない。旧い世代の撤去の完了は、次の世代の要求を待たない**（R2-5） | 通過待ちの loop（`Loading.cs:608-642`）と、そこを通知で起こした時の分岐（旧い世代が `ReleaseFailed` で終わって辞書に残る場合の登録の key の重複。`Loading.cs:1283`）、旧い世代の終端の順（`Unloading.cs:546-581`） |
| N4 | **実体の解放に失敗した個体を、正常に終わったと報告しない。Director の閉鎖を、正常な終わりとも解放の失敗とも報告しない。** 部分木に解放の失敗がある時、親の `Remove` を正常に戻さない。正常な終わりの報告とは、その個体の `SceneEndReason.Removed` / `ParentRemoved`、`Removed` の通知、`Remove` の正常な戻りである | `PerformUnitySceneUnloadOrKeepFailure`（`Unloading.cs:587-598`）、`ReleaseClaims`（`:307-337`）、`DisposeUnloadedScene`（`:546-581`）、取消の掃除の終端（`:860-877`）、閉鎖（`SceneDirector.cs:359-445`）、**解放の失敗の後の再試行**（`ResumeStartedMembersAsync`・`ClearReleaseFailureForRetry`、`FailedLoadCleanup.cs:146-171`・`SceneLifetime.cs:300`、`RemoveForRemovalAsync` の再開 `Instances.cs:1373-1386`、`RemoveSceneOrResume` `FailedLoadCleanup.cs:416-446`）。名前で部分木を列挙する所（`Unloading.cs:607-611`・`:753-758`）は、隔離した個体を次の世代の親の部分木に数えうる |
| N5 | **Game の片付けの code の例外は、撤去を止めない。** 投げた個体も、兄弟も、祖先も、子孫も、Framework の資源の解放と終端まで進み、閉じたまま残らない。例外は 1 回ずつ記録される。通常の撤去、取消の掃除、生成の失敗の回収のどれでも同じ | `SceneBase.InvokeUnloadHook` が handler の無い時に投げる所（`SceneBase.cs:397-413`）、3 相の settle の後の投げ直し（`Loading.cs:1721-1740`）、ViewOut が包まれない所（`Unloading.cs:497`）、取消の callback（`CancelGroup` の `group.Cancel()`、`Instances.cs:667`）、取消の掃除の hook（`Unloading.cs:699-709`・`:854`）、Game が override する `SceneBase.Dispose(bool)`（`SceneBase.cs:480`）、revision 14 の閉じたままにする所（`Unloading.cs:307-337`・`:699-709`） |
| N6 | **`IsClosing` は一方向で、終端した個体には誰も触らない。** 閉じ始めた個体を開き直さない。`ReleaseFailed` で終端した個体の解放をやり直さない | 通過待ちの loop の「合流を開き直した」分岐（`Loading.cs:632-637`）、N4 の再試行の経路 |
| N7 | **このスライスは新しい停止を作らない。** 部分木の子孫の `OnStabled`（親がその完了を待たない hook）が、閉じている祖先の撤去の完了を await しても止まらない（閉じ始めの時点でロード中だった子孫が後で Active になった場合を含む）。旧い世代の撤去と次の世代の生成は互いを待たない。Remove の待ちの取消は撤去を止めない。**保証しない待ち**（止まる。§4.5 に書く）: ロード中の子孫の `OnPreLoaded`・`OnLoaded` と、どの子孫の片付けの code（`OnPreUnLoaded`・`OnAfterUnLoaded`・ViewOut・`Dispose(bool)`）からの、閉じている祖先の撤去の完了の await。親がその完了を待つ hook だからである | `HomeScene.cs:34-40`・`ResultScene.cs:39-43`（`OnStabled` から祖先の撤去を await）、回収の予約の撤去が Ready の後にしか始まらない所（`Loading.cs:1562-1565`、`Instances.cs:812-821`）と、合流者が撤去の所有の完了を待つ所（`Unloading.cs:235-239`）の組み合わせ、N3 の経路 |
| N8 | **SS-1 の不変条件（SS-1 の N1〜N8）と PR #285 の I1〜I6 は、§4.6 の表で「変える」とした行の外で保つ** | SS-1・PR #285 の判定必須の test（§5.3） |

**成立条件**（起きなければならない事）

| # | 成立条件 |
|---|---|
| S1 | `await Scenes.Remove(P)` は、P と、閉じ始めの時点の P の部分木の全部が正常に終わった時に、P の `SceneEnd` を返して正常に戻る。戻った時点で、P を祖先（`ParentCore` の鎖と `Lineage`）に持つ未決着の受理済みの要求は 0、P の部分木の生きた世代は 0。LoadType 3 種と、受理の各時点（Factory の中、登録の直後の None、`PreLoaded` の通知の中、締切の後の Unity ロード中、親が Active でない時の受理）と、3 階層で成り立つ |
| S2 | 部分木の中で実体の解放が失敗した時、`Remove(P)` は `SceneReleaseFailedException`（解放に失敗した個体の一覧と P の `SceneEnd` を持つ）で失敗する。解放に失敗した個体の `WhenEnded` は `ReleaseFailed` で完了する（終端の無い残留にしない）。他の個体（兄弟・P）は終わりまで進む。解放に失敗した名前は隔離され、同じ名前の Add は `Rejected(ReleaseFailed)`、その個体への `Remove` は即座に同じ型で失敗する。P の名前は作り直せ、作り直した P' の `Remove` は正常に戻る。**部分木の撤去の結果（失敗の集合）は世代に結ばれ、その世代への `Remove` を何度・いつ（終端の後、合流者、祖先の撤去に引き取られた後）await しても同じに得られる。** 部分木の結果は、部分木の全部の member が終端し、それらを外す executor の相が全部終わった時に確定する。確定の前の `Remove` は（対象が既に隔離されていても）確定を待つ。個体の `SceneEnd` は個体の終わりで、部分木の結果とは別。作り直した P' には伝わらない |
| S3 | 片付けの code の例外があっても、`Remove(P)` は正常に戻り、Director のログに例外ごとに 1 回出る（識別子・`Sequence`・どの片付けか） |
| S4 | SampleGame の `TearDownActiveBranchAsync` は、発行元を止めた後、捕捉した季節の個体の `Remove` を 1 回 await するだけで旧い枝を閉じる。戻った直後、Game の台帳（`_registry` の未完了、`_tracker` の生存、`_distance` の残件）は全部 0。PR #285 の AC1〜AC9 の順序が、枝の待ちを 1 回にした形で通る |
| S5 | 止まった drain（hook が戻らない）を、`osm.scenes` から「どの個体が閉じ始めていて、部分木に何が残り、どの個体が何の段にいるか」で診断できる |

### 2.2 受け入れ条件

時点の止め方は既存の gate（`SceneLoadGates`、`PreLoadAction`・`LoadedAction`・`StabledAction`・`PreUnLoadAction`・`AfterUnLoadAction`、`UnitySceneUnloadAction`、`FakeLoadingDisplay.ShowGate`）を使う。待ちは 120 frame の上限つきで、到達点で 3 frame 保つ（PR #285・SS-1 と同じ規則）。上限に達した待ちは失敗で、成功に数えない。順の言明で「後」と書いた所は、同じ同期の連鎖の中で同時に決まってもよい（先に来てはいけない、の意味）。

| AC | 検証する条件 | 内容（合格例 / 不合格例） |
|---|---|---|
| AC1 | N2・S1 | **受理の時点 × LoadType。** P（Stable）の OnDemand の子 C が (1) Factory の中、(2) 登録の直後の None、(3) `PreLoaded` の通知の中、(4) 締切の後の Unity ロード中の時に `Remove(P)` を出す。(5) NecessaryAlways の子 N が締切の後のロード中に、ロード中の P を `Remove`（SS-0 の K4 (1)）。(6) IncrementalAlways の子 I が Unity ロード中に P を `Remove`（K4 (2)）。(7) P が Loading の間に、表示つきの旧い `AddScene("C")` を `ShowGate` で止めて受理させ（`ParentCore` が無く `Lineage` だけの受理）、P が Ready の後に `Remove(P)` を出す。この要求は閉じ始めの同期の区間で決着し、C の世代は作られずに終わるので、(7) は Pending を求めない: `Remove(P)` の完了の後に Show を外しても、C の Factory・登録・P の作り直しが起きない事と、旧い要求が旧い入口の今の型で終わる事を言明する（表示は旧い要求の flow が持ち、drain の対象にしない。Show / Hide の回数は今と同じ）。(1)〜(6) の各場合で、子を止めている間は `Remove(P)` と P の `WhenEnded` が Pending、P は辞書に残る。止めを外すと、子の `WhenEnded` の後に P の `WhenEnded` と `Remove(P)` の完了が来て、完了の時点で P を祖先に持つ未決着の要求 0・部分木の生きた世代 0、P の Factory の回数は増えていない。子の要求は (1)(2)(3)(7) が `SceneNotReadyException(ParentRemoved)`（(3) は締切の前なので取消。`Loading.cs:1299` は締切 `:1468` の前）、(4) は §4.2 の規則で `SceneNotReadyException(ParentRemoved)`（Ready に達しない）。不合格例: 子を止めたまま `Remove(P)` が完了する（今の振る舞い。SS-0 の B1・B2）、(7) で C が P を作り直す |
| AC2 | N2・S1 | **3 階層**（K3）: P > C > G。G は C に受理され締切の後のロード中、C は Stable。G の止めを外すまで `Remove(P)` も C の `WhenEnded` も Pending。止めを外すと G の `WhenEnded` → C → P の順（§4.2 の順: 部分木の全部が Active か終端になってから 1 回の 3 相）。不合格例: G が残ったまま完了する、C が G より先に終わる |
| AC3 | N1 | **閉じている部分木への受理**（drain の窓の中で試す）。P の子 C を締切の後のロードで止め、P の撤去が drain で待っている間に: (a) `AddChild(P, "D")` は `Rejected(ParentLeaving)`、(b) 名前だけの新しい `Add("D")` と旧い `AddScene("D")` は §4.3 の規則のとおり（推奨案では同期に `Rejected(ParentLeaving)` / 失敗したタスク `InvalidOperationException`、世代を作らない）、(c) 予約の子 C の NecessaryAlways の子 N を親にした `AddChild(N, "Y")` と名前だけの `Add("Y")` も拒否（祖先の鎖の判定）、(d) P の `PreUnloading` の通知から同期に出した `AddChild(P)` も拒否（K2 (5)）、(e) P の `PreLoaded` の通知から同期に `Remove(P)` を出した時、P の IncrementalAlways の子は作られない（Factory の回数 0）、(f) `Add("P")` で次の世代 P' を受理した後の `Add("D")` は P' に結ばれ、旧い P の下に登録されない（P' の Ready の後に P' の子として作られる）。(g) **同期の再入**: 閉じ始めの区間で決着した要求の継続（OCE の catch）、取消の callback、`PublishEnd` の継続から、同期に子孫への `Remove`・`AddChild`・名前だけの Add を出す。drain が数え始める前に終端の通知が来ても取りこぼさず、二重に減らさず、0 になる前に完了しない。どの場合も、旧い P の Factory の回数は 1 のまま、`Remove(P)` の完了の時点で旧い P の部分木は 0。不合格例: 閉じている P の部分木に子が作られる（SS-0 の B3）、(c) で Y が受理される、(e) で I が作られる、(f) で D が旧い P の下に登録される、(g) で `Remove(P)` が子の終端の前に完了するか上限まで Pending |
| AC4 | N3 | **同じ名前の次の世代（R2-5）**（K1・K9）。P に `AssetOwner.Scene(P)` の asset を持たせ、P の `AfterUnLoadAction` を止めた間に `Add("P")` を出す。新しい要求は次の世代の参照を同期に受け、旧い P の `ReleaseScene`（`FakeAssetBackend` の解放の記録に P の asset が出る）と `Removed:P` の通知の後にしか次の世代の Factory が呼ばれない。`AfterUnLoadAction` を外すと `Remove(P)` が完了し、その時点で次の世代の要求は Pending でよい（`Remove(P)` は次の世代を待たない）。不合格例: 旧い P の asset の解放の前に次の世代が作られる。`Remove(P)` が次の世代の Ready まで完了しない |
| AC5 | N5・S3 | **片付けの code の例外**（全部の撤去の経路）。(a) 通常の撤去: `Remove(P)` の中で、子 C1 の `PreUnLoadAction`、子 C2 の `AfterUnLoadAction`、UIView を持つ子 C3 の ViewOut、子 C4 の `Dispose(bool)` の override が投げる。(b) 取消の掃除: 締切の前の子 D の取消の callback（PreLoad に渡った token の登録）と D の `AfterUnLoadAction` が投げる。(c) 生成の失敗の回収の中: 子 E の `OnStabled` の失敗の回収で E の `PreUnLoadAction` が投げる。(d) 旧い `UnloadScene("P")` で (a) と同じ形。どの場合も全部の個体が終わり（理由は `Removed` / `ParentRemoved` / `Withdrawn` / `Failed` の今の規則）、`Remove(P)` と旧い Unload は正常に戻り、Director のログは例外ごとに 1 回（`LogAssert`）。同じ名前の `Add("P")` は新しい世代を作る。不合格例: `Remove(P)` が失敗し P が閉じたまま残る（今の revision 14）、取消の掃除の側だけ閉じたまま残る、ログが 0 回か 2 回 |
| AC6 | N4・N6・S2 | **実体の解放の失敗。** (a) `Remove(P)` の中で子 C の Unity の unload が投げる。兄弟 S と P は終わりまで進み（S は `ParentRemoved`、P は `Removed`、`Removed:P` の通知 1）、`Remove(P)` は `SceneReleaseFailedException`（`Failed` の一覧が C だけ、`End.Reason == Removed`、`InnerException` が元の例外）。C の `WhenEnded` は `ReleaseFailed`（`ReachedReady` は true、`Failure` が元の例外）で完了し、`Removed:C` の通知は 0。`Add("C")` は `Rejected(ReleaseFailed)`、`Remove(C)` は即座に `SceneReleaseFailedException`。`Add("P")` は新しい世代 P' を作り、`Remove(P')` は正常に戻る（隔離した C を P' の部分木に数えない）。(b) P 自身の unload が投げると、P の `WhenEnded` が `ReleaseFailed`、`Remove(P)` は同じ例外型（`End.Reason == ReleaseFailed`）。(c) `ReleaseScene` が投げる場合も (a) と同じ。(d) X > P > C（C は P の NecessaryAlways の子）で、P が `OnStabled` の途中に `Remove(X)` を出し、C の unload が投げ、その後 P の `OnStabled` が投げる（生成の失敗の回収が走る）。C は `ReleaseFailed` のまま、回収は C の解放をやり直さず、`Removed:C` の通知 0。(e) **結果の再取得と集約**: (a) の後に `Remove(P)` をもう一度 await しても、合流者が await しても、同じ `Failed`（C）で `SceneReleaseFailedException`。X > P > C で C が失敗し P は `Removed` の時、`Remove(X)` も、その後の `Remove(P)` も `Failed` に C を持つ。P' の `Remove` には伝わらない。X > P > C で、C の Unity の unload は成功し、P の Unity の unload が失敗し（P は `ReleaseFailed` で終端）、次の相で C の `ReleaseScene` が失敗する順では、P の `WhenEnded` の継続から出した `Remove(P)` は結果の確定まで Pending で、`Remove(X)` の完了の後の `Remove(P)` と同じく `Failed` が {P, C}。`Remove(X)` の `Failed` も {P, C}。(f) C が自分の `Remove(C)` で既に隔離された後に `Remove(P)` を出すと、P は終わり、`Remove(P)` は `Failed` に C を持つ（部分木は正常に解放されていない）。不合格例: `Remove(P)` が正常に戻る、C を `Removed` と報告する、`Remove(P)` が完了しない、P が閉じたまま残る、`Remove(P')` が毎回失敗する、(d) で C が後から `Removed` になる、(e) で 2 回目の await か祖先の撤去の後の `Remove(P)` が正常に戻る、P の終端の継続からの `Remove(P)` が {P} だけで失敗する |
| AC7 | N4 | **drain の途中の閉鎖**（K11 (2)）。C を止めた drain の間に Director を Dispose する。`Remove(P)` は `ObjectDisposedException`、P・C の `WhenEnded` は `DirectorClosed`、`Removed` の通知 0。解放の失敗の後に閉鎖が来た場合は、`Remove` の await は `ObjectDisposedException`（閉鎖が優先）、既に `ReleaseFailed` で終端した個体の `WhenEnded` は変わらない |
| AC8 | N7 | **停止を作らない。** (a) Home の形（SS-1 の AC17 の `StabledRemovesOwnAncestor_NotReady` を guard として残す）。(b) Result の形: 祖先 R の部分木に締切の後のロード中の子 L があり、Stable の子 H の `OnStabled` が旧い `UnloadScene(R)` を await する。(c) 閉じ始めの後に Active になる子の形: P の撤去の drain の間に、締切の後のロード中だった子 L の `StabledAction` が `await Remove(P)`（と、別の場合に旧い `UnloadScene(P)`）をする。(c) は L の `StabledAction` が実際に始まって await に入った事（hook の中の印）を言明してから止めを外す（hook が走らずに通る偽の GO を避ける）。(b)(c) とも止めを外すと全部の個体が終わり、`Remove` と hook が戻る（上限の内）。(c) の L は Ready に達しない。(d) `Remove(P)` の待ちの token を drain の途中で取り消すと、待ち手は OCE、drain は続き P と子が終わる（K10）。不合格例: (b)(c) で上限まで止まる |
| AC9 | N2 | **撤去の所有と合流。** (a) 子 C が自分の `Remove(C)` で `AfterUnLoadAction` に止まっている時に `Remove(P)` を出す。`Remove(P)` は C の終わりの後に完了し、C の Unity の unload は 1 回。(b) 子 C に旧い Unload の保留（締切の後）が立っている時に `Remove(P)` を出す。C は 1 回だけ外れ、`Remove(P)` はその後に完了する。(c) P の drain の間に子 C へ新しい `Remove(C)` を出すと、例外なく C の終わりで完了する（P と同じ撤去に合流する）。(d) **重なる drain**: C が自分の `Remove(C)` で drain 中（孫 G を締切の後で止める）の時に `Remove(P)` を出す。G の Active への到達と終端は C と P の両方の drain に届き、どちらも 0 になる前に完了せず、G の止めを外すと G → C → P の順に完了する。不合格例: (a) で P が C を待たずに終わる、C が 2 回 unload される、(c) で例外、(d) で P の drain が G の通知を受けずに上限まで Pending か、G の前に完了 |
| AC10 | N2・S1 | **木の中の保留の消費**（K12 を親の閉鎖の経路で）。IncrementalAlways の子と、子の Add が祖先として自動生成した個体が、締切の後のロード中に祖先の `Remove` を受ける。どちらも 1 回だけ外れ、祖先の `Remove` はその後に完了する |
| AC11 | S4・N1・N2 | **SampleGame の枝**（実 Director、`DistanceWorld`）。(a) 距離のセルを Loading で止めたまま季節の切替を始める。季節の `Remove` が Pending の間、`Removed:Season_Spring` は無く、Summer は未発行。止めを外すと、セルと Lighting の `WhenEnded` の後に季節が終わり、Summer の発行は 1 回。`Remove` が戻った直後に `_registry` の未完了 0、`_tracker` の生存 0、`_distance` の残件 0。(b) 同じ枝に companion の Add と major Event の Add が飛んでいる場合も同じ（実 Director で初めて確かめる。SS-0 §6.8）。(c) 待ちを取り消した後の同じ季節への再要求は、旧い季節の個体への remover をもう一度 await してから発行される。別の場合として、待ちを取り消した後にセルの解放が失敗すると、再要求は `SceneReleaseFailedException` で失敗し、次の季節を発行しない（旧い季節の `WhenEnded` が `Removed` でも成功と扱わない）。(d) drain の途中の Director の閉鎖で切替は `ObjectDisposedException`、次の季節を発行しない。(e) InGame を出る形: `InGameSession` に当たる祖先の撤去の drain の間に、距離の Tick がセルの名前だけの Add を出しても、撤去の後に季節・祖先の Factory は呼ばれない（推奨案では Add は拒否で終わる）。不合格例: セルが生きている間に Summer が発行される、(e) で季節が作り直される |
| AC12 | §2.4 の移送 5・6 | **失敗の記録の単位。** (a) NecessaryAlways の子 N だけを `Add` し、N の Ready の後に親 P の `OnLoaded` が投げると、元の例外が 1 回ログされる。(b) `NecessaryChildRequestedAfterParent_OwnLoadedFault_RequestsFailWithOriginal` の順で、同じ例外のログが 1 回。(c) 合流した NecessaryAlways の子 N1 が、兄弟 N2 の PreLoad の失敗で `ParentRemoved` で終わり、N1 自身の要求は `SceneNotReadyException(ParentRemoved)`。不合格例: (a) ログ 0、(b) ログ 2、(c) N1 が `Failed` |
| AC13 | S5 | **診断。** C の `LoadedAction` を止めた drain の間の `CaptureDebugSnapshot` に、P の行で閉じ始め（`closing`）と部分木の残り（項目名の案 `subtreeRemaining`）が 1 以上、C の行で回収の予約（`ParentReclaim` と、需要 0 の `Reserved` の両方を出す）と段（`SceneState`）。止めを外した後は P・C の行が無い。解放の失敗で隔離した名前は行に `releaseFailed` が出る |
| AC14 | N8 | §5.3 の「guard として残す既存の test」が全部 Passed。§5.2 の「言明が変わる test」は、書き直した言明で Passed |
| AC15 | S4 | **機械検査。** base で 1 件以上、GO の head で 0 件: `git grep -n "WaitAllIncomplete\|WaitAllLive\|WaitDrainedAsync" -- unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime/Season/SessionSeasonController.cs`。GO の head で `TearDownActiveBranchAsync` の本文に、捕捉した個体を渡す `_removeBranch(` の呼び出しが 1 件（§4.9 の delegate） |

各不変条件の失敗経路を含む受け入れ条件: N1→AC3・AC11 (e)、N2→AC1・AC2・AC9・AC10・AC11、N3→AC4、N4→AC6・AC7、N5→AC5、N6→AC6 (d)、N7→AC8、N8→AC14。

### 2.3 ここでは答えない問いと所有する後続スライス

- 発行元を `AddChild`（親の個体を指す形）へ移し、名前だけの Add で枝を作り直す余地を無くす事。Game の台帳・終端の追跡・距離の待ちの削除 → SS-3。
- 解放の失敗からの回復（再試行、隔離した名前を解く手段） → 利用者が現れた時の後続（program の候補に登録する）。理由は §4.4。
- 遷移の結果の型、Switch・GoBack の重なり → SS-4。
- 撤去の policy（片付けの例外の扱い・印・所有）を 1 か所の部品へ寄せる構造の整理 → SS-5（SS-2 は規則を 1 つにし、記録して続ける関数を 1 つにするが、file の割りは変えない）。
- `WaitService` の token で取り消した待ち手が公開か終わりまで残る（SS-1 の移送 7）→ SS-5。個体の寿命で有界で、契約違反ではない。
- `AddAndCaptureStableAsync` の非正常経路（SS-1 の移送 7）→ SS-3。
- 待たれない旧い `BeginAdd` の `Request` の失敗が、個体の失敗でない時にログされない（移送 5 (d) の一部）→ SS-3（旧い入口の最後の扱い。program §10 の 4）。
- Harness の `step.json` の分類（移送 8）→ Player の build を判定に使う次のスライス。SS-2 は Player の build を判定に使わない（§5.4）。
- 締切の後でも Unity のロードの直後（Loaded）で取消の掃除へ入り、閉じている部分木の子に `OnStabled` を呼ばない案 → SS-5 の B（SS-1 の §4.6 の案 δ と同じ。`SceneState` の遷移の意味を変えるため）。

### 2.4 SS-1 から移送した 8 項目の分類

| # | 項目（program §9 の SS-2） | 分類 | 理由 |
|---|---|---|---|
| 1 | 止まった撤去を revision 13 の規則へ移す | **今回解く**（N5・AC5） | 止まった個体は終わらないので、drain が有限に終わる事（要求 7）と両立しない |
| 2 | 開き直さない理由 | **今回の前提として採る**（N6） | 片付けの例外は止めずに進め、実体の解放の失敗は終端にするので、開き直す必要そのものが無くなる |
| 3 | 子孫だけを隔離して親の名前を再利用する | **今回解く**（S2・AC6） | 解放の失敗を部分木の中に閉じ込めないと、親の Remove が有限に終わらないか、親の名前が使えなくなる |
| 4 | 複合の障害の回復の範囲 | **終端と所有に関わる部分を今回解く**（§4.2 の所有の表・§4.8 の印の表、AC5 (c)・AC6 (d)・AC9）。構造の整理は SS-5 | 終端した個体の再試行（`ResumeStartedMembersAsync` 等）は N4・N6 を破る（A2 の阻害 G1）。片付けの例外を全部の撤去で止めない規則にすると、`FailureReclaim` の区別と、止まった撤去の再開は要らなくなる。待つ側を個体の終端だけに揃えると、`Claim.Completion` と所有期間のずれは待ちの正しさに効かなくなる |
| 5 | 失敗のログの回数と単位 | (a)(b)(c) と、(d) のうち解放の失敗に由来する物は**今回解く**（AC12、§4.4）。(d) の残りは SS-3 | (a)(b) は 05-scene §5.14 の「個体ごとに 1 回」への既存の違反で、送らない。(c) は SS-2 が失敗の分類を決め直すので単位を同じ所で決める（個体の失敗は個体ごとに 1 回、片付けの例外は例外ごとに 1 回、解放の失敗は個体ごとに 1 回。`Remove` ごとの追加のログは出さない） |
| 6 | 合流した NA の子の終わり方 | **今回解く**（AC12 (c)） | 05-scene §5.14 の「NA の子の失敗は親の失敗で、親の部分木は `ParentRemoved` で外れる」への既存の食い違い |
| 7 | SS-1 のレビューの残り | (i) `CascadeParentRemoved` と `CollectLoadedDescendants` の保留の条件の食い違い: **事実で閉じる**（`PendingUnload` は `RemovalMarked` の別名で、両方とも同じ印を除く。`SceneDirector.cs:59-63`・`Unloading.cs:657`・`Instances.cs:717`〔確認〕。違いは前提の分岐だけで、§4.2 の drain が両方を置き換える）。(ii) `osm.scenes` の予約: **今回解く**（AC13）。(iii) 回収の test が hook の回数を言明しない・回収の途中の閉鎖の test が無い: **今回解く**（AC5 (c)・AC7 で同じ経路を言明する）。(iv)(v): §2.3 | (ii)(iii) は drain の診断と終端の言明そのもの |
| 8 | Harness の build の step の分類 | 後続（§2.3） | Scene の契約ではない |

### 2.5 スライス分割の判断

契機は「独立した変更理由の混在」（木の閉鎖と drain、失敗の 3 分類、SampleGame の枝）。**分割しない。** 失敗の 3 分類は drain の有限性の前提である（片付けの例外で止まった個体と終端の無い解放の失敗が残る限り、親の Remove は終わらないか失敗のまま閉じる）。SampleGame の枝は program §10 の 3（Framework だけを変えて Game を後で合わせるスライスを作らない）と目的の成果そのもの。移送 5・6 のログと終わりの理由は小さく、同じ失敗の経路を触る。代わりに §4.9 の実装の順に止める点を置く。

- 判定定義: GO＝§5.3 の判定必須の test が限定 run で全部 Passed、§5.4 の誤った実装の patch が全部名指しの test で赤、AC15 の機械検査が base と head で期待どおり。NO-GO＝それ以外。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。program §9 の SS-2 の停止規則（待ちが有限である事を示せない経路が残るなら、その経路を契約から外す案を owner に返す）を適用する。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: §1.4。
- 未決事項（人間の価値判断が要るもの）: なし。
  - **U-1（owner の決定、2026-12-16）: 推奨の R（拒む）を採る。** 外部計画レビューの 2 巡目の後、owner が「推奨でよい」と答えた（2 巡目の指摘は部分木の失敗の結果の確定点で、U-1 に関わらない）。program §4.2 の C11 の文言と互換の表は、凍結の commit で直す（§4.3）。以下は返した時の文面。
  - **U-1. 閉じ始めた祖先の下への名前だけの Add。** owner が採用した program の C11 の文言は「閉じ始めている時は次の世代の祖先を作って載せる」で、この担当の推奨はそれを改めて「拒む」にする（§4.3）。owner が個別に採った向きの文言を変えるので返す。推奨（拒む）では、閉じている枝の中の遅れた発行元が枝を作り直さず、InGame を出る時の撤去が今と同じく安全に終わる。program どおり（次の世代）なら、InGame を出る時に止まる前の発行元の Add が Session ごと作り直しうるので、SS-2 の中で SampleGame の全発行元を `AddChild` へ移す（SS-3 の大半の前倒し）か、発行元の停止を撤去の前へ動かす変更が要る。A0 だけから代替構成を出した担当も、独立に「拒む」を選んだ（§5.6）。返答に依らない作業（AC1〜AC2・AC4〜AC14）は進める。

## 3. 責務マップ

| file（現在行数〔確認〕） | 責務と変更理由 | 所有者・寿命 | 依存・公開面 | 予想増分 |
|---|---|---|---|---|
| 新規 `SceneSystem/SceneDirector.TreeClosure.cs` | (1) 結ぶ前の判定の 1 か所 `CanAttachUnder`（世代の参照の祖先の鎖に閉じ始めた世代・隔離した世代が無いか。N1）。(2) drain の状態を持つ internal の小さな class `SubtreeDrain`（閉じる個体ごと。部分木の生きた世代の数、Active か終端でない世代の数、完了の source。減らす点は世代の終端の公開 `PublishEnd` と Active への到達の 2 か所だけ）。(3) 片付けの code の例外を記録して続ける関数 `RunCleanup`（全部の撤去の経路がここを通る） | Director（調停の不変条件の群） | internal。`SubtreeDrain` は Unity の型に依らず、数の増減と完了だけを持つので単体の test を書ける | +250 |
| `SceneDirector.Instances.cs`（1452） | `Admit` の祖先の判定（§4.3）、`CascadeParentRemoved` を `Lineage` の受理まで広げて drain の登録へ、`RemoveInstance` の完了を drain の後へ、`SettleUnendedFailure` を解放の失敗の終端へ、`RemoveForRemovalAsync` の再開を消す | Director | internal | +60 / −60 |
| `SceneDirector.Unloading.cs`（919） | `RemoveSceneCore` の順を「閉じ始め → drain（部分木が Active か終端）→ 部分木の 1 回の 3 相 → 自分」へ（§4.2）。片付けの例外を `RunCleanup` で。失敗した個体だけを次の相から外す（今の `RunReclaimPhases` の形を全部の撤去へ）。revision 14 の閉じたままにする処理を消す。解放の失敗を終端にする | Director | internal | +80 / −120 |
| `SceneDirector.Loading.cs`（1742） | 内部の生成と結ぶ所の `CanAttachUnder`（`:1243-1251`・`:1304-1327`・`:1495-1523`）。通過待ちの loop を前の世代の終端の通知へ（`:608-642`。起きた後の分岐は §4.2）。T13 の分岐を受理の時点の拒否へ移し、結ぶ時点の検査は残す（`:670-685`）。移送 5 (a)(b) のログ | Director | internal | +40 / −50 |
| `SceneDirector.FailedLoadCleanup.cs`（483） | `FailureReclaim` の印と、止まった撤去の再開（`ResumeStartedMembersAsync` の解放のやり直し、`RemoveSceneOrResume`、`ResumeUnloadFromCurrentState`）を消し、終端を待つ形へ。移送 6 の終わりの理由 | Director | internal | −80 |
| `SceneLifetime.cs`（449） | 解放の失敗の終端（`WhenEnded` を `ReleaseFailed` で完了）。`ClearReleaseFailureForRetry` と `FailureReclaim` の除去 | 個体 | internal | +20 / −20 |
| `ISceneInstance.cs`（128）・`SceneRequest.cs`（354） | `SceneEndReason.ReleaseFailed`、`SceneReleaseFailedException`、文書の意味の改訂（§4.7） | — | 公開（足すだけ） | +50 |
| `IScenes.cs`（58） | XML comment（木の契約、hook の中の撤去の規則） | — | 公開 | +10 |
| `SceneBase.cs`（499） | `InvokeUnloadHook` と `Dispose` の呼び出しを `RunCleanup` 経由に（handler を必須に） | 個体 | internal | +5 / −5 |
| `SceneDirector.DebugSnapshot.cs`（82） | `closing`・`subtreeRemaining`・`Reserved`・`releaseFailed` を足す（AC13） | 観測 | 足すだけ | +25 |
| SampleGame `SessionSeasonController.cs`（701）、`InGameSessionScene.cs`（:127-136 の配線） | §4.9。adder が `ISceneInstance` を返す delegate と、remover の delegate の 2 つを constructor で受ける（`SessionSeasonController` は `IScenes` を持たない形を保ち、偽の controller の test の境界を変えない） | Game | — | −40 |
| test | §5 | — | — | +1,300 程度 |

- **行数の警報。** `Loading.cs`・`Instances.cs`・`Unloading.cs` は既に 500 行を超える。新しい規則は新規の partial の `TreeClosure.cs` に置き、既存の 3 file には呼び出しと削除だけを足す（正味は減る見込み）。同じ class の partial なので、program §6 の「1 つの不変条件の群を 1 つの持ち主が守る」に反しない。file の割り直しは SS-5。`SubtreeDrain` は SS-5 で調停を切り出す時の種になる。
- **配置の理由。** 結ぶ前の判定と drain は、合流・撤去の所有・保留と同じ不変条件の群（調停）に属するので、Director の partial に置く。`SubtreeDrain` だけは状態の持ち主が「閉じる個体ごと」で Director 全体と寿命が違うので、別の internal class にする。
- **単体テストの方針。** `SubtreeDrain` の数の増減と完了（終端・Active への到達・閉鎖）は Unity なしの表の test（`SubtreeDrainTests`）。時点と結線は実 Director と `TestableSceneDirector` の合成の木で、gate で時点を止めて書く（SS-1 と同じ）。SampleGame の枝は `DistanceWorld`（実 Director）で書く。

### 3.1 印の書き手と消し手（SS-2 の後）

| 印 | 今の書き手（〔調査〕） | SS-2 の後 |
|---|---|---|
| `IsClosing`（`MarkClosing`） | `TakeClaim`・`Fix`・`FixReleaseFailure`・予約・取消の決定・`Remove` | 残す。一方向。閉じ始めの同期の区間で部分木の全部の世代に立てる（今も Active・予約の子には立つ。未登録・`Lineage` の受理へ広げる） |
| `Claim`（`UnloadClaim`） | `TakeClaim`（`Unloading.cs:278-286`） | 残す。executor の印。合流者は `Claim.Completion` ではなく世代の終端を待つ（`Unloading.cs:235-239` を置き換える） |
| `RemovalMarked`（= `PendingUnload`） | 旧い Unload の保留、`Remove` の印、予約 | 残す（Ready の後の撤去の印。部分木の外の個体への撤去で使う）。閉じている部分木の中では drain が Active への到達で引き取るので、Ready の後の消費まで待たない |
| `ParentReclaim` | `CollectLoadedDescendants`・`CascadeParentRemoved` | 残す（診断と、閉鎖の経路の判別）。消し手は世代の終端 |
| `RemoveAfterReady` | `RemoveInstance` | 残す（部分木の外の Ready の後の撤去） |
| `FailureReclaim` | 10 か所超（`Unloading.cs:616-664`・`:768-832`、`Instances.cs:654`・`:717`、`FailedLoadCleanup.cs:125`・`:164`・`:192`） | **消す。** 片付けの例外の扱いが全部の撤去で同じになるため |
| `ReleaseFailure` | `FixReleaseFailure` | 残す。終端の印。**消し手は無い**（`ClearReleaseFailureForRetry` を消す） |
| `ReadyRemovalFailure` | `RunReadyRemoval` | 解放の失敗の終端へ置き換え、消す |
| `CleanupCompletion` | 取消の掃除 | 残すが、待つ側は世代の終端を待つ |
| `ReturnedTo` | 通過待ちの loop（`Loading.cs:632-637`） | N6 の後は通らない見込み。Phase B で到達しない事を確かめた上で、置き換えの残骸として消す候補（参照 0 だけを理由にしない） |
| `DecidedReason` | 各経路 | 残す |
| 群の `DeferredMemberRemovals` | `ShouldDeferReadyRemoval` | 残す（部分木の外） |
| `SubtreeDrain`（新規） | 閉じ始め | 閉じる個体ごと。消し手は drain の完了と閉鎖 |

## 4. 設計

### 4.1 あるべき姿と、今との距離

```text
親の個体 P の閉じ始め（撤去の呼び出しの中、同期）
  ├─ 閉じ始めの時点の P の部分木 = { 祖先の鎖（ParentCore と Lineage）に P を持つ世代 }  ← 以後は増えない（N1）
  ├─ drain: 部分木の全部の世代が「Active か終端」になるまで待つ（ロード中は Active へ進むか取消で終わる。polling しない）
  ├─ 部分木の Active な世代を 1 回の 3 相で外す（今の順。兄弟・親を引ける）。別の executor が持つ世代は、その終端を待つ
  └─ P 自身の相 → P の終端
Remove(P) の await = P の終端。正常な戻りは「部分木の全部が正常に終わった」時だけ（N4）
```

今との距離は 3 つで、どれも調停（program §6 の A）の中の規則の追加と置換で、個体の手順（B）と実体の出し入れ（C）の切り出しは要らない（SS-0 §6.7 の答えと同じ）。

1. **結ぶ判定が経路ごとに散り、直接の親しか見ない**（N1 の経路）。→ 受理と内部の生成の全部が、1 つの判定 `CanAttachUnder`（世代の参照の祖先の鎖に、閉じ始めた世代か隔離した世代があるか）を通る。
2. **drain が無い**（§1.2 の表の「待たない」の 4 行）。→ 閉じ始めの時点で部分木を数え、通知で減らし、0 になってから 3 相と P 自身の相へ進む。
3. **撤去の中の失敗が終端を持たない**（片付けの例外で閉じたまま、解放の失敗で `WhenEnded` が未完了、解放のやり直しで終端の後に `Removed`）。→ 片付けの例外は記録して進め、解放の失敗は `ReleaseFailed` の終端にし、終端した個体には触らない。

### 4.2 木を閉じる契約（drain・順・所有）

**閉じ始め。** P の `IsClosing` が立つ時（`Remove`・旧い Unload・保留・回収の予約の確定・取消の決定・閉鎖。SS-1 の定義のまま）を P の閉じ始めとする。閉じ始めの同期の区間で、次を外部の code を呼ぶ前に確定する（SS-1 の「印を確定してから観測を走らせる」と同じ規則。AC3 (d)）。

**線形化点**（外部計画レビューの P1-2）。閉じ始めの区間は、次の (A) を全部確定してから (B) を行う。(A) の間は外部の code（購読者の callback、UniTask の継続、`CancellationTokenSource.Cancel` の callback、Game の hook）を 1 つも呼ばない。

(A) 確定する物:
1. 部分木の membership: 登録済み・未登録、`ParentCore` の鎖でも `Lineage` でも P を祖先に持つ世代の全部。
2. 各 member の状態（ロード中 / Active / 終端）と `IsClosing`、締切の前の群の根の取消の決定、所有の予約（どの executor が持つか。下の表）、未登録の世代と世代を持たない要求の決着の値（`ParentRemoved`）。
3. `SubtreeDrain` の登録: 部分木の生きた世代の数と、Active でも終端でもない世代の数。各 member の状態は一方向（ロード中 → Active → 終端）で、`SubtreeDrain` はその遷移ごとに 1 回だけ減らす（Active を経ずに終端した member は 2 つの数を同時に 1 回ずつ減らす）。

(B) その後に行う物: 要求の完了の source の完了（今の `CloseUnregistered` を `Lineage` の受理へ広げた物。AC1 (7)）、群の `Cancel()`（取消の callback）、`IsClosing` と予約の観測（通知）。(B) から同期に再入した操作は (A) で確定した物を見る（AC3 (g)）。

**重なる drain。** 1 つの世代は、閉じている祖先の数だけの `SubtreeDrain` の member になりうる（C が自分の撤去で drain 中に P が閉じ始めた等）。member の状態の遷移は、その世代を member に持つ全部の drain に届く。既に閉じている C を P の drain に登録する時は、その時点の状態で登録し、C の executor は変えない（AC9 (d)）。

**順。** P の flow は (i) Active でも終端でもない世代が 0 になるまで待つ → (ii) 部分木の Active な世代のうち、別の executor が持たない物の撤去の所有を取り、1 回の 3 相（post-order。今の `RunPhases`）で外す → (iii) 別の executor が持つ世代の終端を待つ → (iv) P 自身の相（ViewOut・PreUnload → Unity の unload → AfterUnload・解放・Dispose）。

- (i) の待ちで、締切の前の世代は取消の掃除で終端へ、締切の後の世代は Unity のロードと `OnLoaded` を経て Active（Initializing）へ進む。**閉じ始めの時点でロード中だった世代は、Active に入った時点で P の flow の対象になり、Ready に達しない**（終わりの理由 `ParentRemoved`。Initializing の途中で撤去の所有が勝つ今の分岐のとおり）。これは SS-1 の T11 の「締切の後: Ready の個体」を、親の閉鎖の経路だけ変える（§4.6）。理由は N7: 締切の後の子が Ready まで進むのを待つと、その子の `OnStabled` が閉じている祖先の撤去を await した時に、親は子の Ready を、子は親の終わりを待って止まる（A2 の阻害の指摘）。
- **3 相の保証の範囲**（外部計画レビューの P1-3）。P の flow が所有する世代（(ii) の cohort）の中では、全部の ViewOut・PreUnload が、どの Unity の Scene の unload よりも先に走る（遅れて Active になった世代を含む）。閉じ始めの時点で別の executor（その世代自身の撤去、取消の掃除、回収）が持っていた世代は、その executor の順で外れ、cohort の 3 相との前後は保証しない。これは今の `CollectLoadedDescendants` が所有を持つ子を飛ばすのと同じで、既存の兄弟参照の保証を弱めない。P の Unity の Scene と service の object は (iv) まで生きている。
- Active な世代は、その Ready（`OnStabled` の戻り）を待たずに外す（Home・Result の形。N7）。

**待ち方。** `SubtreeDrain` の数は閉じ始めの時点で決まり、N1 により以後は増えない。減らす点は、世代の終端の公開（`PublishEnd`）と、世代の Active への到達の 2 か所だけで、0 で `UniTaskCompletionSource` を完了させる。frame の照合と timeout を使わない。要求は、閉じ始めの同期の区間（2）か、その世代の終端で決着するので、要求は別に数えない（S1 の「受理済みの要求 0」は観測で確かめる）。

**同じ名前の通過待ち**（N3）も、前の世代の終端の通知で起こす。起きた後の分岐: 前の世代が正常に終わって辞書から外れていれば登録へ進む。`ReleaseFailed` で終わっていれば、今の `Loading.cs:620-624` と同じくこの世代を `Failed`（`CleanupFailure` 付き）で止める。閉鎖なら閉鎖で終える。

**撤去の所有（executor）の表。** 1 つの世代を終端まで進める executor は、どの時点でも 1 つである。待つ側は executor の完了（`Claim.Completion`）や辞書からの除去ではなく、世代の終端だけを待つ。終端した世代には、どの executor も触らない（N6）。

| 閉じ始めの時の子孫の状態 | executor | 所有の移譲 | P が待つ物 |
|---|---|---|---|
| Active（`OnStabled` の途中を含む） | P の flow（(ii) の 3 相） | P が撤去の所有を取る | 3 相の完了（同じ flow） |
| Active で、別の leader が撤去の所有を持つ | その leader | 移さない | その世代の終端 |
| ロード中、群の締切の前、群の根 | 群の取消の掃除 | 群へ | 群の全 member の終端 |
| ロード中、締切の後（群の根でない NA の子、旧い Unload の保留・需要 0 の予約が立っている物を含む） | Active に入った時点で P の flow（(ii)） | 予約・保留の Ready の後の消費は行わない（P の flow が引き取る。1 回だけ外れる） | Active への到達（または途中の失敗の回収の終端） |
| 受理済みで未登録、世代を持たない要求 | なし（閉じ始めの同期の区間で終える） | — | 決着（同期に済む） |
| 生成の失敗の回収の途中 | 回収の flow | 移さない | その世代の終端 |
| `ReleaseFailed` で終端済み（隔離） | なし（誰も触らない） | — | 待たない（終端済み） |

- **executor が失敗した時。** 片付けの例外は executor の中で記録して続ける（§4.4）。実体の解放の失敗は、その世代を `ReleaseFailed` の終端にして、その世代を次の相から外し、executor は残りを進める。どちらでも世代は終端に着くので、待つ側は止まらない。所有を別の executor へ移し直す事は無い（再試行しない）。
- **生成の失敗の回収と通常の撤去が重なる時**（AC6 (d)）。回収は、別の executor の撤去の終端を待ってから、まだ終端していない世代だけを回収する。終端した世代の解放のやり直しはしない（今の `ResumeStartedMembersAsync`・`ClearReleaseFailureForRetry` を消す）。

**有限性の説明**（要求 7）。前提: 外部の処理（Game の hook、Unity と Content の I/O、`ILoadingDisplay`）が有限の時間で戻るか投げる。

1. drain の集合（部分木の世代）は閉じ始めの時点で有限で、N1（祖先の鎖の全部を見る判定、内部の生成も同じ判定、次の世代 P' への名前だけの Add は P' に結ぶ）により増えない。
2. 各世代は有限の時間で Active か終端に着く。締切の前の群は取消の掃除（前提で有限）。締切の後の世代は Unity のロードと `OnLoaded` を経て Active へ（前提で有限。途中で失敗すれば回収で終端）。未登録は同期に終わる。別の executor の撤去と回収も同じ手順で終端に着く。片付けの例外は手順を止めず、解放の失敗は終端になるので、途中で止まったまま残る世代は無い。
3. (ii) の 3 相と (iv) は有限の手順。
4. 待ちの依存: P は子孫が Active か終端になる事と、別の executor の終端を待つ。子孫が Active になるまでの手順（Unity のロード・`OnLoaded`）は、P の撤去の完了を await しない限り P を待たない。Active になった後の hook（`OnStabled`）が P の撤去を待っても、P は Ready を待たずに外すので閉路にならない（N7・AC8 (c)）。同じ名前の次の世代は旧い世代の終端を待ち、旧い世代は次の世代を待たない（N3）。
5. 前提が破れた時（hook が戻らない）と、N7 の「保証しない待ち」（ロード中の子孫の `OnPreLoaded` / `OnLoaded`、どの子孫の片付けの code からの、閉じている祖先の撤去の完了の await）は止まる。保証しない範囲として 05-scene に書き、診断（S5・AC13）で止まった所を示す。timeout による打ち切りは入れない（打ち切ると、止まった hook の Scene を正常に終えたと偽るか、閉じたまま残すかのどちらかになる）。

### 4.3 閉じ始めた祖先の下への受理（C11、U-1 の推奨）

**規則（推奨）。** 名前だけの Add（新旧）は、受理の時に定義の祖先の鎖を、各名前の最新の世代で解決する。

- 鎖の中の最新の世代が閉じ始めていて終わっていなければ、要求を同期に拒否する（新しい入口は `Rejected(ParentLeaving)`、旧い入口は世代を作らずに失敗したタスク `InvalidOperationException`。今の T13 と同じ型）。
- 鎖の中の名前の最新の世代が隔離されていれば `Rejected(ReleaseFailed)`。
- 鎖の中の名前の最新の世代が、旧い世代の通過を待つ次の世代 P' なら、P' に結ぶ（子の生成は P' の `OnStabled` の後。今の `AddChild` で親が Active でない時と同じ順）。結ぶのは世代の参照で、名前で引き直さない。結ぶ時点にも `CanAttachUnder` を当てる（受理の後に祖先が閉じ始めた時の検査を残す）。
- 対象の名前そのものの世代だけが閉じ始めている時は、SS-1 のとおり次の世代を作る（T5・T30）。
- 内部の生成（NA / IA の子、祖先の自動生成）も同じ判定で、閉じ始めた世代の下には作らない。

| 案 | 内容 | 閉じている枝の中の遅れた発行元 | 時点への依存 | 今との差 |
|---|---|---|---|---|
| **R（推奨）拒む** | 閉じ始めた祖先の下の名前だけの Add は受理しない | 枝を作り直さない。InGame を出る時、`SessionSeasonController` が止まる前に出たセルの Add は拒まれて終わる（今の T13 と同じ結果を、世代を作らずに同期で返す） | 閉じ始めから終わりまでの窓だけを拒む。祖先が終わった後の名前だけの Add は祖先を作る（C11 の「防がない」のまま） | T13 の失敗を受理の時点の拒否へ早める。新しい入口の結果が `NotReady(ParentRemoved)` から `Rejected(ParentLeaving)` に変わる |
| N（program の文言）次の世代 | 閉じ始めた祖先が去るのを待って、次の世代の祖先から作る | 閉じている部分木の中の発行元が、撤去の間に名前だけの Add を出すと、祖先ごと作り直す（今の SampleGame は InGame を出る前に発行元を同期に止めるので、この形は出ない。M1-c。止め忘れた発行元が 1 つあれば起きる） | 時点に依らず「名前の個体が在る事を求める」 | SampleGame の全発行元を SS-2 の中で `AddChild` へ移すか、停止の順を変える必要がある |

推奨の理由: (1) 閉じている途中に名前だけの Add を出しうるのは、閉じている部分木の中に住む発行元（その寿命が部分木に結ばれている物）で、それは部分木が終われば止まる。拒む窓は、ちょうどその「遅れた発行元」が生きている窓である。(2) 部分木の外から「外してすぐ載せ直す」呼び手は、`await Remove(P)` の後に Add すれば同じ事を 1 行増やすだけで書ける。対象そのものの載せ直し（T5）は今のまま 1 行で書ける。(3) N は SampleGame を壊すので、SS-3 の前倒し（発行元の移行）を SS-2 に混ぜる事になり、要求 8 の範囲を超える。(4) N で受けた要求を drain が待てば R2-5 に反し、待たなければ閉じた木の外で枝が蘇る（A0 だけから代替構成を出した担当の指摘）。

**M1-c による根拠の訂正。** 今の SampleGame は撤去の前に発行元を同期に止める（§1.2 の訂正）ので、理由 (3) の「N は SampleGame を壊す」は、今の code では起きない。R を採る理由は (1)(2)(4) の、時点に依らず閉じている部分木を作り直さない事と、R2-5 との両立である。owner は R を採った（§2.5）。

**R の限界**（外部計画レビューの P2）。R が抑えるのは「閉じ始めた祖先が、その名前の最新の世代である窓」だけである。明示の `Add("P")` で次の世代 P' が受理された後は、名前だけの Add は P' に結ばれる（AC3 (f)）。Framework は旧い枝の発行元と新しい枝の発行元を区別できないので、R は旧い発行元の完全な fencing ではない。完全な保証は、発行元を親の個体を指す `AddChild` へ移す SS-3 に置く。

**C11 の文言の直し。** 推奨が採られたら、凍結の commit で、program §4.2 の C11 の「居ない時・閉じ始めている時は次の世代の祖先を作って載せる要求になる（今と同じ）」を「居ない時は祖先を作る。閉じ始めている時は拒む」に直す（SS-0 が「今と同じ」は誤りと示した。SS-1 の HANDOFF §4.12）。program §4.2 の互換の表と 05-scene §5.14 の「旧い入口との関係」（harvest）も同じ規則に揃える。

### 4.4 失敗の 3 分類と、解放の失敗の終端（R2-6）

| 分類 | 何か | 扱い | 個体の終わり | `Remove` の await |
|---|---|---|---|---|
| **片付けの code の失敗**（Game の code） | `OnPreUnLoaded`・`OnAfterUnLoaded`、UIView の ViewOut、取消の callback（`CancellationTokenSource.Cancel` が投げる Game の callback）、`SceneBase.Dispose(bool)` の override | `RunCleanup` が Director のログに例外ごとに 1 回（identity・`Sequence`・どの片付けか）。投げた片付けの残りは実行されない。撤去は止めず、その個体も兄弟・祖先・子孫も先へ進む。全部の撤去（通常の撤去、取消の掃除、生成の失敗の回収）で同じ規則 | 理由は変えない（`Removed` / `ParentRemoved` / `Withdrawn` / `Failed`） | 正常に戻る（Framework の資源の解放と終端は済んでいる。Game の独自の資源の漏れは Game の誤りとしてログで知らせる） |
| **実体の解放の失敗**（Framework の資源） | Unity の Scene の unload、`IAssetManagement.ReleaseScene` | その個体を次の相から外し、`ReleaseFailed` の終端にする（`WhenEnded` を完了、`ReachedReady` は保つ、`Failure` に元の例外）。`Removed` の通知は出さない。ログは個体ごとに 1 回。名前を隔離する（辞書に残し、同じ名前の Add は `Rejected(ReleaseFailed)`、その個体への 2 回目の `Remove` は即座に同じ型で失敗）。兄弟と祖先は先へ進む。部分木の列挙は世代の参照の鎖で行い、名前で引かない（隔離した個体を次の世代の親の部分木に数えない） | `ReleaseFailed` | 部分木に 1 つでもあれば `SceneReleaseFailedException`（失敗した個体の一覧、対象の `SceneEnd`、最初の元の例外を `InnerException`） |
| **Director の閉鎖** | Dispose | 今のまま。解放の失敗と重なった時も、まだ終わっていない `Remove` の await は `ObjectDisposedException`（閉鎖が優先）。既に `ReleaseFailed` で終端した個体の `WhenEnded` は変えない | `DirectorClosed` | `ObjectDisposedException` |

- **部分木の撤去の結果は世代に結ぶ**（外部計画レビューの P1-1）。個体の `SceneEnd`（`WhenEnded`）は個体の終わりで、部分木の撤去の結果とは別である。閉じた世代は、自分の部分木で解放に失敗した個体の集合（閉じ始めの時点で既に隔離されていた個体を含む）を持つ。**部分木の結果の確定点**は、その世代の部分木の全部の member（その世代自身を含む）が終端し、それらを外す executor の相が全部終わった時である。個体の終端（`WhenEnded`）とは別の時点で、相をまたぐ失敗（ある相で自分が `ReleaseFailed` で終端した後、次の相で子孫の `ReleaseScene` が失敗する）は確定の前に集合へ入る。その世代への `Remove` は、何度・いつ（drain の途中の合流、終端の後、その世代が祖先の撤去に引き取られた後）await しても、確定を待ち、集合が空でなければ同じ集合で `SceneReleaseFailedException` を投げる。隔離した個体への `Remove` が即座に失敗するのは、確定の後だけである（確定は executor の有限の相の後なので、待ちは有限）。祖先 X の撤去の結果は、X の部分木の全部の失敗（P の部分木の分を含む）を持つ。作り直した P' は新しい世代なので、旧い P の失敗を持たない。公開 API は足さない（既存の `Remove` を再び await する）。
- **`SceneBase.Dispose` の分類。** Director が呼ぶ `SceneBase.Dispose()` のうち、Framework の後始末（`ReleaseScene` は Dispose の前に済む。`Unloading.cs:557-558`）は解放、Game が override する `Dispose(bool)` の例外は片付けの code として扱う（A2 の指摘）。Game の誤り 1 つで名前を Director の閉鎖まで隔離しないため。
- **隔離した名前の行方。** Director の閉鎖と、その後の `ReleaseAll`（05-scene §5.8 の Shutdown 契約）で片付く。自動の再試行はしない: 再試行して安全かは失敗の原因（Scene の handle が無効、Addressables の参照の不整合）で違い、Framework は判定できない。隔離した名前を解く API は、使う利用者が居ないので作らない（§2.3）。
- **隔離した名前の下の世代。** 親 P の名前を作り直すと、P の NecessaryAlways の子の名前が隔離されていれば、その子の生成は拒否で失敗し、P' の生成は `Failed` になる（決まった失敗で、止まらない）。
- **旧い入口の戻り方は保つ**（N8）。旧い Unload は今と同じく元の例外を投げる（ラップしない）。旧い `ISceneLifetime.Ended` の 3 値には解放の失敗に当たる値が無いので、今と同じく完了させない（旧い 3 値に値を足すと、旧い購読者の switch を変える）。
- **revision 14 の暫定と再開を外す。** 通常の撤去・取消の掃除が片付けの例外で止まった個体を閉じたままにする処理（`Unloading.cs:307-337`・`:699-709`）、`FailureReclaim`、止まった撤去の再開（`ResumeUnloadFromCurrentState`・`RemoveSceneOrResume`・`ResumeStartedMembersAsync` の解放のやり直し）を消す。片付けの例外は止めないので撤去は途中で止まらず、実体の解放の失敗は終端になるので、再開する対象が無くなる。

### 4.5 hook の中からの要求と循環（K5 の続き）

- **止まる待ち（禁じる。05-scene に書く）:** SS-1 の規則（自分の Ready に依存する完了と、Active でない hook からの自分か祖先の `Remove` の完了）に、次を足す。(a) 旧い入口の `UnloadScene` / `SwitchScene` で自分か祖先を外す完了も同じ。SS-2 の後は旧い Unload でも親の撤去がロード中の子孫を待つので、ロード中の子孫の `OnPreLoaded`・`OnLoaded` から祖先の撤去を await すると止まる（今は親の撤去が先に戻るので止まらない）。(b) どの子孫の片付けの code（`OnPreUnLoaded`・`OnAfterUnLoaded`・ViewOut・`Dispose(bool)`）からも、閉じている祖先の撤去の完了を await しない。親の flow がその片付けの完了を待つので閉路になる（今も同じ形は止まる）。
- Active な hook（`OnStabled`）からの祖先の撤去の await は止まらない。閉じ始めの時点でロード中だった子孫が後で Active になった場合も同じ（§4.2 の順）。その子孫は Ready に達しない。
- SampleGame の hook は、季節の枝の中で祖先の撤去を await していない〔調査〕（`InGameSessionScene` の `OnPreUnLoadedImpl` は同期、`SeasonMajorEventScene.OnLoadedImpl`・`CellCompanionScene.OnLoadedImpl` は asset のロードだけを await）。Home・Result は `OnStabled` からなので止まらない。
- 停止の検出の仕組みは作らない（SS-1 と同じ理由）。診断は AC13 の `osm.scenes`。

### 4.6 新旧の入口の互換と、SS-1 の契約の行の変更（SS-1 §4.10 の表への追加）

1 つの個体の規則は 1 つで、入口は戻り方だけを変える。

| 振る舞い | 扱い | 理由 |
|---|---|---|
| Active な親への旧い `UnloadScene` / `BeginUnload` / `SwitchScene` の旧い側の撤去は、親の個体の終わりで戻り、ロード中の子孫が後に残りうる | **変える。** 部分木の drain の後に戻る（戻る時点が遅くなる。例外の型は変えない） | 木の規則は入口で分けない（C6）。旧い Unload の戻りの時点は「対象の終わり」で、その終わりが部分木の後になる |
| ロード中の相手への旧い Unload が即時に戻る（窓の中は取消を頼み、外は保留） | **保つ** | SS-1 と同じ。drain は親の撤去の規則で、対象自身がロード中の時の戻り方は変えない |
| 撤去中・隔離の名前への旧い Unload が即時に戻る（`Unloading.cs:92-96`） | **保つ** | 旧い Unload の「既に撤去中ならスキップ」の戻り方。正常な終わりの報告ではない |
| 親の撤去で、締切の前の群の取消として終わる子への旧い `AddScene`（SS-1 では、取消を見ない PreLoad が戻った時に親が辞書から外れていて「Parent scene is no longer managed」の `InvalidOperationException`） | **変える（revision 4）。** 窓の中の取消として正常に戻る（PR #285 の AC9 と同じ規則）。新しい入口は `SceneNotReadyException(ParentRemoved)` | N2 で親は子の決着まで辞書に残るので、SS-1 の例外の条件が親の撤去の経路で成り立たない。1 つの個体の規則は 1 つなので、AC9 の 3 件（窓の中の取消は正常に戻る）と同じ戻り方になる（§5.6 の外部実装レビュー P1-2） |
| 閉じ始めた祖先の下への名前だけの旧い `AddScene` が、受理の後に `InvalidOperationException` で失敗する（T13） | **保つ（型）**。推奨案では受理の時点で世代を作らずに同じ型で失敗する | U-1 |
| （新しい入口、SS-1 の T11 の行）親の撤去が締切の後のロード中の子を見つけた時、子の要求は Ready の個体を受ける | **変える。** 子は Active に入った時点で親の flow に外され、Ready に達しない。新しい入口の要求は `SceneNotReadyException(ParentRemoved)`。旧い Add の戻り方は SS-1 の T22（祖先の撤去で Ready に達しなかった旧い要求は正常に戻る）と同じ | N7（§4.2 の順の理由）。T11 の表は「親の Remove が子の終わりを待つかは SS-2」とこの所を SS-2 に残していた |
| 撤去の中の片付けの例外で旧い Unload が失敗し、個体が閉じたまま残る（revision 14） | **変える。** 旧い Unload は正常に戻り、個体は終わる（AC5 (d)） | N5 |
| 撤去の中の実体の解放の失敗で旧い Unload がその例外で失敗する | **保つ**（ラップしない） | 例外の型を保つ |
| 旧い `ISceneLifetime.Ended` は解放の失敗で完了しない | **保つ** | §4.4 |
| 解放の失敗で残った名前への旧い `AddScene` が保存した例外で失敗する | **保つ** | SS-1 のまま |

### 4.7 公開 API の変更（SS-1 の型への追加と、文書の意味の改訂）

```csharp
public enum SceneEndReason { None = 0, Removed, ParentRemoved, Withdrawn, Failed, DirectorClosed, ReleaseFailed }  // ReleaseFailed を足す

/// Remove の部分木の中で実体の解放が失敗した。失敗した個体は ReleaseFailed で終わり、名前は隔離された。
/// 同じ世代への 2 回目以降の Remove も、部分木の結果の確定の後に同じ値でこの型を投げる（隔離した個体への Remove も同じ）。
public sealed class SceneReleaseFailedException : Exception
{
    public SceneEnd End { get; }                                // 対象の終わり（対象自身が失敗なら ReleaseFailed）
    public IReadOnlyList<ISceneInstance> Failed { get; }        // 対象自身を含む、その世代の部分木で解放に失敗した全部の個体
}
```

- **文書の意味の改訂**（値・member は足さない）: `SceneEnd.Failure`（`ISceneInstance.cs:107`。`Failed` の時だけ → `Failed` と `ReleaseFailed` の時）、`ISceneInstance.WhenEnded`（`:48`。解放の失敗でも `ReleaseFailed` で完了する）、`SceneRemoval`（`SceneRequest.cs:241`。正常な戻りは部分木の全部の正常な終わり、解放の失敗は `SceneReleaseFailedException`。同じ世代への `Remove` は何度・いつ await しても同じ部分木の結果）、`SceneNotReadyException.CleanupFailure`（`:204`・`:324`。生成の失敗の回収の中の解放の失敗。`End.Reason` は `Failed` のまま、個体の `WhenEnded` は `ReleaseFailed`）、`SceneRejectReason.ParentLeaving`（親か祖先が撤去を始めている。U-1 の推奨が採られた時）、`IScenes.Remove` と `IScenes.AddChild` の XML comment（木の契約）。
- 片付けの例外の数を `SceneEnd` に持たせる案は採らない（ログで足り、使う利用者が居ない。A2 の指摘）。`SceneEnd` の公開の constructor は変えない。
- SS-1 の公開の型の作り直しは要らない（program §9 の止める gate に当たらない）。`SceneEndReason` に値を足す事は SS-1 が予告した（05-scene §5.14、SS-1 の HANDOFF §4.12）。

### 4.8 実装の順と止める点（Phase B の入力）

1. 失敗の 3 分類（§4.4）: `RunCleanup` で片付けの例外を全部の撤去で記録して続ける、`ReleaseFailed` の終端、revision 14・`FailureReclaim`・再開の除去。既存の test の言明の書き直し（§5.2）。**最初の止める点:** SS-1 の判定必須（§5.3）を T1 で流す。
2. 結ぶ前の判定 `CanAttachUnder`（N1、§4.3）を受理と内部の生成の全部に入れる。
3. `SubtreeDrain` と §4.2 の順、通過待ちの通知化。**2 つ目の止める点:** AC1〜AC4・AC8〜AC10 を T1 で流し、待ちが有限に書けない経路が見つかれば Phase A へ戻す（停止規則）。
4. ログの単位と終わりの理由（移送 5・6）、診断（AC13）。
5. SampleGame の枝（S4）と、言明が変わる Game の test の書き直し。

### 4.9 利用者の code の before / after

**季節の枝の撤去**（`SessionSeasonController.TearDownActiveBranchAsync`）

```csharp
// Before（:321-367）: 発行元を止めた後、4 段の待ち
await UnloadCapturedAsync(oldSeason, waitCts.Token);              // 旧い名前の Unload。戻りは寿命の終わりではないので個体の終わりを待ち直す
await _registry.WaitAllIncomplete(waitCts.Token);                 // Game が記録した発行済みの要求
await _tracker.WaitAllLive(waitCts.Token);                        // Game が捕捉した個体（遅れて消える Lighting を含む）
if (_distance != null) await _distance.WaitDrainedAsync(waitCts.Token);   // 距離のセルの要求と個体

// After（SS-2）: 発行元を止め（今と同じ）、捕捉した季節の個体を 1 回 Remove する
var old = _activeSeasonInstance;                                  // ReadyAdder が返した ISceneInstance（名前の文字列ではない）
_majorEventDriver?.Stop(); _streamingDriver?.Dispose(); _distance?.Stop(); _companionDriver?.Dispose();
try
{
    await _removeBranch(old, waitCts.Token);                      // 中の要求と子孫が全部終わってから戻る
}
catch (ObjectDisposedException) { ThrowIfDirectorClosed(); throw; }   // Director の閉鎖
// SceneReleaseFailedException はそのまま上へ（切替は失敗。隔離された名前は Director の閉鎖まで残る）
```

- **注入の形**（A2 の指摘）。`SessionSeasonController` は `IScenes` を持たない今の形を保ち、constructor で 2 つの delegate を受ける: `ISceneInstance` を返す adder（今の `ReadyAdder` を変える）と、remover（`Func<ISceneInstance, CancellationToken, UniTask<SceneEnd>>`）。配線は `InGameSessionScene.cs:127-136`（`Scenes.Add` / `Scenes.Remove` から作る）。偽の controller の test は、偽の adder・remover を渡す。
- 台帳（`_registry`・`_tracker`・`_distance`）は SS-3 まで残すが、撤去では待たない。SS-2 の test は、`Remove` が戻った直後に台帳が全部 0 である事を、Framework の契約を Game の外から確かめる独立の観測として使う（AC11）。
- 待ちを取り消した後の再入は、保持した旧い季節の個体へ remover をもう一度 await する（同じ世代の部分木の結果を得る。`WhenEnded` だけを見ると、セルの解放の失敗を成功と読み違える。外部計画レビューの P1-1）。台帳は待たない。閉鎖の検出は `ObjectDisposedException` と `IScenes.Closed` で行う（`_distance.HasObservedClose` に頼らない）。

**InGame を出る時**（code は変わらない。意味が変わる）

```csharp
// ResultScene.OnStabledImpl → SceneFlow.EnterOutGame → SwitchScene(InGameSession → OutGame)
// SS-2 の後: InGameSession の撤去は、締切の後にロード中のセルが Active になるのを待ち、部分木を 1 回の 3 相で外してから、
// InGameSession 自身の PreUnload（SessionSeasonController の Dispose）へ進む。
// その間に出た距離・companion の名前だけの Add は、推奨案では拒否されて終わる（枝を作り直さない）。
```

**失敗の扱い**（新しい利用者の code。書かなくても止まらない）

```csharp
try { await Scenes.Remove(branch, ct); }
catch (SceneReleaseFailedException ex)
{
    logger.LogError(ex, "branch release failed: {Count}", ex.Failed.Count);   // 隔離された名前は Add できない
}
```

### 4.10 UC ごとの利用者の入力

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 目的からの正当化 |
|---|---|---|---|
| 枝を閉じる | 閉じる親の個体（実行時の操作。Add の戻りで得た参照）、待ちをやめる token（任意） | 部分木の範囲、子孫の撤去の順と executor、受理の拒否、待ちの完了 | 「親 1 回の await」以外の入力を求めない（目的の「個別に待機・追跡・回収する必要がない」）。順序・部分撤去・force・timeout・retry の選択肢を足さない（目的レビュー） |
| 閉じた後の失敗を知る | 例外を catch するか（任意） | 失敗の分類、隔離 | 正常・部分的な失敗・閉鎖を混同しない（要求 6） |
| 枝の中で子を出す | なし（SS-2 では入力を増やさない。発行元の `AddChild` への移行は SS-3） | 閉じ始めた枝への受理の拒否 | 閉じている枝の作り直しを Game が防がなくて済む |

## 5. テストとレビュー計画

### 5.1 既存の test と SS-0 の証拠の再利用

- **SS-0 の試作の test**（`7a9fc1e1` の `SceneTreeCloseSpikeTests`、K1〜K12）は、場合の組み立てと gate の置き方をそのまま Phase B の新しい test の下書きに使う（AC1〜AC4・AC7〜AC10 は K の番号と対応させてある）。試作の入口（`BeginAddUnder`・`RemoveTreeAsync`）は SS-1 の `AddChild`・`Remove` に置き換える。SS-0 の結果のうち、SS-1 で変わらない経路の観測（K1・K2・K3・K10・K11 の閉鎖）は、同じ現象を再調査しない。
- **PR #285 の 22 件の patch の言明**と SS-1 の 35 件の patch の言明は、言明が変わらない物を guard として判定必須に残す（§5.3）。
- SS-0 の「C3 の契約差」の 3 件（`OnDemandChild_JoinsEndsAndReenters`・`ReentrantRemoval_KeepsSuccessorPendingUnload`・`StabledFault_RetainsTargetUntilRemoval`）は、旧い Unload のロード中の相手への即時の戻りを保つので、SS-2 でも変わらない〔調査〕。
- test の基盤の観測の口は実在する〔調査〕: `SceneLoadGates`・各 Action の gate・`UnitySceneUnloadAction`・`CaptureDebugSnapshot`（`ParentReclaim`・`AdmittedRequests`）・`TrackedRequestCount`・`LiveGenerationCount`・投げる UIView（`SceneDirectorFailedLoadCleanupTests.cs:599`）・`FakeAssetBackend` の解放の記録（`FakeAssetBackend.cs:32`・`:91`。backend の asset の解放だけを記録するので、AC4 の P に asset を持たせる）。

### 5.2 言明が変わる既存の test（Phase B で書き直す）

| test | 今の言明 | SS-2 の後 |
|---|---|---|
| G `DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell`（:98） | セルを Loading で止めたまま `Removed:Season_Spring` を待つ（:112） | 季節の `Remove` が Pending で、`Removed:Season_Spring` が無い事を言明し、止めを外した後の順を見る（AC11 (a)） |
| G `DistanceSeasonIntegrationTests.CanceledSwitch_ReentryWaitsForOldBranch`（:139） | 同じ（:154） | 取消の時点を「撤去の開始の後」にする（AC11 (c)） |
| G `DistanceSeasonIntegrationTests.OriginReturnsAsDistanceCell_WaitsForSecondLifetime`（:272） | 源流 B を Unloading で止めたまま親の Removed を待つ（:304） | 親の Removed が B の後である事を言明する |
| G `DistanceBranchClosureTests.DisposeBeforeRequestReturns_FailsSwitch`（:26） | セルの Loading の間に親の Removed を待ってから Dispose（:42） | 親の撤去の開始の後に Dispose（AC11 (d)） |
| G `SessionSeasonControllerTests` の 4 段の待ちを言明する 7 件（:114・:147・:178・:214・:287・:316・:362） | 偽の controller が子の終端より先に季節の Removed を出し、4 段の待ちを見る | 偽の controller は木を閉じないので、撤去の順の言明は実 Director の `DistanceSeasonIntegrationTests` へ移す。偽の側は、発行元の停止の後に remover を 1 回呼び、その完了まで次の季節を出さない事だけを言明する（major Event の Idle への戻り（:287 系）は残す） |
| F `SceneLegacyCompatTests.ParentRemovedAfterPreLoad_LegacyThrowsInvalidOperation`（:36） | 子 C が取消を見ない PreLoad の間に、P が辞書から外れるのを待つ（:54-55） | P は C の決着の後に外れる。旧い Add は窓の中の取消として正常に戻る（revision 4。§4.6 の行。method 名は履歴のため変えない） |
| F `SceneBoundChildTests.NameOnlyAdd_ClosingParent_NoRecreateNoResidue`（:81） | 閉じ始めた P の下の名前だけの Add が `SceneNotReadyException(ParentRemoved)`、旧い入口は `InvalidOperationException` | 推奨案: 新しい入口は同期に `Rejected(ParentLeaving)`、旧い入口は同じ型。`parentCreated == 1` と残留 0 は保つ |
| F `SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims`（:426） | 取消の callback の例外で失敗した P が閉じたまま解放の失敗で残る（revision 14） | P は例外を記録して進み、X の終わりの後に終わる。`Remove` は正常に戻る |
| F `SceneFailureReclaimTests` の解放の失敗の 6 件（:1019・:402・:1063・:1378・:192・:150） | 片付けの例外で P が閉じたまま、解放の失敗で `WhenEnded` が未完了、`Remove` は元の例外 | 片付けの例外の場合は P が終わる。解放の失敗の場合は、失敗した個体の `WhenEnded` が `ReleaseFailed`、兄弟と P は進む、新しい `Remove` は `SceneReleaseFailedException`。2 回目の `Remove` の即座の失敗と `Rejected(ReleaseFailed)` は保つ。`RootStabledFault_ChildReleaseFails_RootStaysFailed`（:1063）は AC6 (d) の形で、回収が終端した子に触らない事を言明する |
| F `SceneDirectorFailedLoadCleanupTests.Recover_ResumesFailedPreUnload_AndAllowsReAdd`・`Recover_ResumesFailedAfterUnload` | 片付けの例外で止まった撤去を再開する | 止まらないので、再開ではなく「例外を記録して最後まで外す」の言明に書き直す |
| F `SceneDirectorSceneScopedAssetLoadTests.ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner`（:67。M1-d で見つけた唯一の近い test。新しい入口で T11 の締切の後を言明する test は 0 件） | 子の `OnLoaded` の途中（締切の後）に親を旧い `UnloadScene` で外すと、旧い Add は正常に戻り、子が Stable に達してから PreUnloading が 1 回（:84・:212-216） | 子は Active で親の flow に引き取られる。旧い Add の正常な戻り、PreUnloading 1 回、owner の残り 0 は保つ。「Stable に達してから」は言明しない（§4.2） |

| G `SeasonMajorEventPlayTests.SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected`（`-WithGraphics` でしか走らない。Phase A と B の探索・T1 で漏れ、全回帰ゲートで見つけた。B の差し戻し 4 巡目で追記） | Session の旧い Unload の開始の次のフレームに Season の unload が始まり、その後の要求が Season の未ロードで拒否される | §4.6 の 1 行目の順: Season の unload は Event の決着と drain の後。unload の直後の要求は同じ identity のロード中として `AlreadyActive`（Add しない）、Event は Session の unload が戻る前に終端し、Season の unload（PreUnloading）の時点で Event はロード中でない（drain の後。Event は Season と同じ cohort で外れる）。VFX と source が残らない事、Add が 1 回だけである事は保つ。method 名は変えない |
探し方と限界: 調査の subagent が `OneStarMaker/Tests/Scene`・`Streaming` と `SampleGame/Tests/Streaming` を、親の撤去の後の辞書・Removed の待ち、片付けと解放の例外、T13 の形で読んだ。helper の中の待ちは拾い切れていない。Phase B の T1 で落ちた test は、この表に無ければ §4.6 の表と照合し、表に無い言明の変化なら Phase A へ戻す。

### 5.3 判定必須テスト（GO 候補 head）

新しい test は 3 class に置く。F `SceneTreeClosureTests`（AC1〜AC4・AC7〜AC10・AC13）、F `SceneRemovalFailureTests`（AC5・AC6・AC12）、F `SubtreeDrainTests`（`SubtreeDrain` の単体。Unity の型に依らない）。前の 2 つは `SceneOperationTestBase` を継ぐ。G は SampleGame の `DistanceSeasonIntegrationTests` に足す。F は `OneStarMaker.Tests.SceneSystem.`、G は `OneStarMaker.Tests.Streaming.`。

| AC | test（新規は案） |
|---|---|
| AC1 | F `SceneTreeClosureTests.ParentRemove_WaitsChild_AdmittedAtFactory`・`_AdmittedRegisteredNone`・`_AdmittedInPreLoadedEvent`・`_AfterDeadline`・`_NecessaryChildLoading`・`_IncrementalChildLoading`・`_LineageOnlyAdmission`・`ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild`（revision 4 で追加。(4) の失敗の対、NecessaryAlways の孫あり／なし） |
| AC2 | F `SceneTreeClosureTests.ParentRemove_WaitsGrandchild` |
| AC3 | F `SceneTreeClosureTests.ClosingSubtree_SynchronousReentry_NoEarlyOrLostCompletion`・`ClosingSubtree_RejectsBoundAndNameOnlyAdds`・`ClosingSubtree_RejectsGrandchildOfReservedChild`・`ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent`（revision 4 で追加。W5 の赤の正本）・`ClosingParent_RejectsFromPreUnloadingEvent`・`RemoveFromPreLoadedEvent_DoesNotSpawnIncrementalChild`・`NameOnlyAddAfterNextGeneration_BindsToNextGeneration` |
| AC4 | F `SceneTreeClosureTests.SameNameNextGeneration_AfterRelease_RemoveDoesNotWait` |
| AC5 | F `SceneRemovalFailureTests.CleanupFaults_NormalRemoval_ContinueLoggedOnce`・`CleanupFaults_CancelCleanup_ContinueLoggedOnce`・`CleanupFaults_FailureReclaim_ContinueLoggedOnce`・`CleanupFaults_LegacyUnload_ReturnsNormally` |
| AC6 | F `SceneRemovalFailureTests.ChildReleaseFailure_ParentEnds_ChildQuarantined`・`TargetReleaseFailure_EndsReleaseFailed`・`ReleaseSceneFailure_Quarantined`・`ReclaimAfterReleaseFailure_DoesNotRetry`・`SubtreeReleaseResult_StableOnReawaitAndAncestor`・`SubtreeReleaseResult_CrossPhaseFailure_SettledBeforeReturn`・`AlreadyQuarantinedChild_ParentRemoveReportsIt` |
| AC7 | F `SceneTreeClosureTests.DisposeDuringDrain_DirectorClosed` |
| AC8 | F `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady`（既存）、F `SceneTreeClosureTests.ResultShape_StabledAwaitsLegacyUnloadOfAncestor_Converges`・`LateActiveChild_StabledAwaitsParentRemoval_Converges`・`RemoveWaitCanceled_DrainContinues` |
| AC9 | F `SceneTreeClosureTests.ParentRemove_WaitsChildOwnedByOtherRemoval`・`ParentRemove_ConsumesChildPendingUnloadOnce`・`ChildRemoveDuringParentDrain_Joins`・`OverlappingDrains_ChildAndParent_BothCompleteInOrder` |
| AC10 | F `SceneTreeClosureTests.ParentRemove_ConsumesPendingOfIncrementalAndAutoAncestor` |
| AC11 | G `DistanceSeasonIntegrationTests.SeasonSwitch_CanceledWaitThenReleaseFailure_DoesNotIssueNext`・`SeasonSwitch_SingleRemove_DrainsBranch`・`SeasonSwitch_WithCompanionAndEvent_DrainsBranch`・`SessionExit_LateCellAdd_DoesNotRecreateBranch` と §5.2 の書き直した 4 件 |
| AC12 | F `SceneRemovalFailureTests.NecessaryChildOnly_ParentLoadedFault_LoggedOnce`・`JoinedNecessaryChild_SiblingFault_EndsParentRemoved`、既存の `NecessaryChildRequestedAfterParent_OwnLoadedFault_RequestsFailWithOriginal`（ログ 1 回の言明を足す） |
| AC13 | F `SceneTreeClosureTests.StuckDrain_SnapshotShowsSubtreeAndReservations` |
| AC14 | SS-1 の判定必須の 7 class と、PR #285 の判定必須の F・G の class（§5.2 で書き直した method を含む）の全 method |
| — | F `SubtreeDrainTests`（全 method。数の増減・Active への到達・終端・閉鎖での完了） |

限定 run の filter は、上の class の完全名をセミコロンで連結する（`SceneTreeClosureTests`・`SceneRemovalFailureTests`・`SubtreeDrainTests`・SS-1 の 7 class・PR #285 の `SceneOperationTests`・`SceneOperationBoundaryTests`・`SceneDirectorTransitionTests`・`DistanceSceneOperationsTests`・`DistanceSeasonIntegrationTests`・`DistanceBranchClosureTests`・`SessionSeasonControllerTests`・`SceneLegacyCompatTests`・`SceneDirectorFailedLoadCleanupTests`）。

### 5.4 誤った実装の patch（判定 C が 1 件ずつ製品へ入れ、名指しの method を含む class を単独で指定して赤を確かめる）

| patch | AC | 誤り | 名指しの method | 期待する失敗の観測 |
|---|---|---|---|---|
| W1 | AC1 | drain が Active な子孫だけを待つ（今の振る舞い） | `ParentRemove_WaitsChild_AfterDeadline` | 子を止めたまま `Remove(P)` が完了 |
| W2 | AC1 | 閉じ始めと drain が `ParentCore` の鎖だけを見て、`Lineage` だけの受理を数えない | `ParentRemove_WaitsChild_LineageOnlyAdmission` | Show を外した後に C が P を作り直す（P の Factory 2 回）か、C の要求が `Remove(P)` の完了の後に決着 |
| W3 | AC1 | 締切の前の群の取消の掃除を待たない | `ParentRemove_WaitsChild_AdmittedInPreLoadedEvent` | 掃除の hook を止めたまま完了 |
| W4 | AC2 | drain を直接の子だけにする | `ParentRemove_WaitsGrandchild` | G が残ったまま完了 |
| W5 | AC3 | 結ぶ前の判定が直接の親の `IsClosing` だけを見る | `ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent`（revision 4 で正本を移した。`ClosingSubtree_RejectsGrandchildOfReservedChild` は閉じ始めの区間が N にも印を立てるので、この patch では赤にならない。§7 の F1） | `AddChild(N, "Y")` が受理される（C の Ready の通知の中、N に印が無い窓） |
| W6 | AC3 | 名前だけの Add の祖先の判定を外す | `ClosingSubtree_RejectsBoundAndNameOnlyAdds` | 要求が `Rejected` でない、または P の Factory が 2 回 |
| W7 | AC3 | 内部の生成で親の閉鎖を見ない | `RemoveFromPreLoadedEvent_DoesNotSpawnIncrementalChild` | I の Factory が 1 回 |
| W8 | AC3 | 閉じ始めの印を通知の後に立てる | `ClosingParent_RejectsFromPreUnloadingEvent` | 通知の中の `AddChild` が受理される |
| W9 | AC3 | 次の世代 P' の後の名前だけの Add を、辞書の名前で親を引いて結ぶ | `NameOnlyAddAfterNextGeneration_BindsToNextGeneration` | D が旧い P の下に登録される |
| W10 | AC4 | 次の世代を旧い世代の解放の前に作る | `SameNameNextGeneration_AfterRelease_RemoveDoesNotWait` | 旧い P の asset の解放の記録の前に Factory |
| W11 | AC4 | drain に同じ名前の次の世代を数える | 同上 | `AfterUnLoadAction` を外しても、次の世代の Ready まで `Remove(P)` が Pending |
| W12 | AC5 | 通常の撤去の片付けの例外で止める（revision 14） | `CleanupFaults_NormalRemoval_ContinueLoggedOnce` | `Remove(P)` が失敗、P が閉じたまま |
| W13 | AC5 | 取消の掃除の片付けの例外で止める | `CleanupFaults_CancelCleanup_ContinueLoggedOnce` | D が閉じたまま、`Remove(P)` が失敗 |
| W14 | AC5 | 片付けの例外を記録しない、または 2 回記録する | `CleanupFaults_NormalRemoval_ContinueLoggedOnce` | `LogAssert` の回数の不一致 |
| W15 | AC6 | 解放の失敗を `Removed` と報告する | `ChildReleaseFailure_ParentEnds_ChildQuarantined` | `Removed:C` の通知 1、または `Remove(P)` が正常に戻る |
| W16 | AC6 | 解放の失敗の個体の `WhenEnded` を完了させない（今の振る舞い） | 同上 | `Remove(P)` が上限まで Pending |
| W17 | AC6 | 子孫の解放の失敗で親を止める | 同上 | P の `WhenEnded` が Pending か `ReleaseFailed`、`Add("P")` が `Rejected` |
| W18 | AC6 | 部分木を名前で列挙する（隔離した C を P' の部分木に数える） | 同上 | `Remove(P')` が `SceneReleaseFailedException` |
| W19 | AC6 | 回収が終端した個体の解放をやり直す | `ReclaimAfterReleaseFailure_DoesNotRetry` | `Removed:C` の通知 1 |
| W20 | AC7 | 閉鎖を `Removed` と報告する | `DisposeDuringDrain_DirectorClosed` | `Removed` の通知、または `Remove` が正常に戻る |
| W21 | AC8 | 閉じ始めの時点でロード中だった子を、Ready の後の予約で外す（Ready を待つ） | `LateActiveChild_StabledAwaitsParentRemoval_Converges` | 上限まで止まる |
| W22 | AC8 | 待ちの token を drain に渡す | `RemoveWaitCanceled_DrainContinues` | 取消の後に子と P が残る |
| W23 | AC9 | 別の leader が持つ子を drain から外す | `ParentRemove_WaitsChildOwnedByOtherRemoval` | C の `AfterUnLoadAction` を止めたまま `Remove(P)` が完了 |
| W24 | AC10 | 親の閉鎖の経路で IA の子の予約を引き取らない | `ParentRemove_ConsumesPendingOfIncrementalAndAutoAncestor` | 上限まで Pending |
| W25 | AC11 | 季節の切替で remover を await せず次の季節を出す | `SeasonSwitch_SingleRemove_DrainsBranch` | セルが生きている間に Summer の発行 |
| W27 | AC3 | `SubtreeDrain` の登録を、要求の決着と取消の callback の後に置く | `ClosingSubtree_SynchronousReentry_NoEarlyOrLostCompletion` | 子の終端の前に `Remove(P)` が完了、または上限まで Pending |
| W28 | AC6 | 部分木の撤去の結果を最初の `Remove` の flow だけに持たせる（世代に結ばない） | `SubtreeReleaseResult_StableOnReawaitAndAncestor` | 2 回目の await か、祖先の撤去の後の `Remove(P)` が正常に戻る |
| W29 | AC9 | member の遷移を 1 つの drain にしか届けない | `OverlappingDrains_ChildAndParent_BothCompleteInOrder` | P の drain が上限まで Pending |
| W30 | AC11 | 待ちの取消の後の再入で旧い季節の `WhenEnded` だけを見る | `SeasonSwitch_CanceledWaitThenReleaseFailure_DoesNotIssueNext` | 次の季節が発行される |
| W31 | AC6 | 部分木の結果を個体の終端の時点で確定する | `SubtreeReleaseResult_CrossPhaseFailure_SettledBeforeReturn` | P の終端の継続からの `Remove(P)` の `Failed` が {P} だけ |
| W26 | AC12 | 合流した NA の子を `Failed` で終える（今の振る舞い） | `JoinedNecessaryChild_SiblingFault_EndsParentRemoved` | N1 の理由が `Failed` |

外した物: AC13（診断）は不変条件でなく、assert だけにする。AC15 は機械検査。AC11 (e) は U-1 の決定に依るので、patch は W6 で足りる（同じ判定の誤り）。

- 起点 `-Filter`（発見用）: `OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming`（SS-1 と同じ）に、`VfxSystemSceneDirectorTests` と UpdateSystem の Scene の event の購読の test を足す。
- 全回帰ゲートの適用除外: なし。全回帰ゲートの実行条件: `-WithGraphics`。
- 統合・Unity テスト: Player の build は判定に使わない。Play で SS-2 の変更を通るのは InGame を出る時の撤去だけで、その経路の順（`ResultScene` の `OnStabled` からの祖先の撤去、ロード中のセルの drain、遅れた Add の拒否）は AC8 (b)・AC11 (e)・AC3 が実 Director で見る。
- 操作・実行時・目視条件の検証経路: なし。人間の判断が必要な条件: なし。高コスト証拠: なし。判定 C の照合 script の方式: なし（XML で判定する）。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、AC15。

### 5.5 凍結の前の Unity の実測（M1）と検索（M1-d）

静的な調査で確定できず、凍結する条件の読みを変えうる前提が 3 つある。SS-0 の観測は SS-1 の前の base（`190f265a`）で、SS-1 は生成の flow を書き直したので、今の base で取り直す。

| # | 何を判断するためか | 場合 | 答えの写し |
|---|---|---|---|
| M1-a | W1・W2 の言明（今の振る舞いが不合格例である事）が今の base で成り立つか | SS-0 の B1・B2 を SS-1 の `Remove` で: 締切の後のロード中の子と、Factory の中の受理を持つ P を `Remove`。AC1 (7) の `Lineage` だけの受理 | 子より先に完了 → AC1 の不合格例のまま。子を待つ → AC1 の該当の場合は既に成り立つので、patch の言明を直す |
| M1-b | N1 の内部の生成の経路（`PreLoaded` の通知からの同期の `Remove` の後の IA の子。〔推論〕）と、予約の子の NA の子への `AddChild` が実在するか | P に IA の子 I。P の `PreLoaded` の通知の購読者から `Remove(P)`。予約の子 C の NA の子 N へ `AddChild(N, "Y")` | 作られる・受理される → AC3 (c)(e) と W5・W7 を必須にする。作られない → AC3 は guard、patch で誤りを入れて確かめる（patch の言明は変えない） |
| M1-c | U-1 の推奨の根拠（InGame を出る時に、閉じている枝の中の名前だけの Add が出るか） | `DistanceWorld` の木の上に `InGameSession` に当たる祖先を置き、その撤去の間に距離の Tick を続ける | Add が出る → U-1 の根拠に記録。出ない（Tick が止まる） → 根拠を「止まる前の発行元の Add は今の code の形からは出ない」に直し、推奨は時点への依存の議論（§4.3 の (1)(2)(4)）だけで残す |
| M1-d | §5.2 の最後の行（SS-1 の T11 の締切の後の場合を言明する test）の列挙（Unity は使わない） | `OneStarMaker/Tests/Scene` と `SampleGame/Tests/Streaming` を、親の撤去・回収の予約・締切の後の子の Ready の言明で検索して読む | 列挙して §5.2 に書く。0 件なら行を消す |

- 担当と時期: Phase A の主担当が、外部計画レビューの後、A3 の凍結の前に行う。捨てる test file を検証用の checkout（`tools/Harness/README.md` の「実機の検証の scenario」の基盤）に置き、限定 filter の `run-tests.ps1 -WithGraphics` を `watch-unity-run.ps1` 越しに同じ head で 2 回流す。結果が違えば `判定不能` で、凍結の前に原因を書く。
- test file は git にも Phase A の commit にも入れない。結果（場合ごとの観測と写し）は §5.6 の A3 の採否に記録し、生の XML と log は Artifact Storage の task `ss2-subtree-removal` に stage する。
- 取らない物: 片付けの例外と解放の失敗の今の振る舞い（SS-1 の test が言明していて、§5.2 の表に書いた）。

### 5.6 A2 の独立レビューと A3 の採否

- A0/A1 主担当・A3 統合担当: Claude Code の desktop の session（Anthropic の Claude）。
- A2 の入力版: base `2d0a6ad7` の clean な detached checkout、HANDOFF の A1 の copy（sha256 `57f7499303e7b9becadc26ceace0e05b03e32876b2cae496370eb0bc3aa312b3`）。目的レビューは §1.1 の目的と利用者の原文（sha256 `7dac2ab488ab9beeb45fa2bd2e7fb4f4c42b36afb60e9c99e06c04a0ec33a675`）。代替構成は §1 の copy（sha256 `647b775c7ac9755412d6abfb49c06cf5331b03358b35bd3a6f3e881ffe602bbd`）。
- A2 の担当: 4 観点とも主担当と同じ model の別の subagent（新しい文脈、互いの所見を渡さない）。`独立性制約あり`（同じ系列で、共通の盲点がありうる）。目的レビューと代替構成は同じ担当で、目的レビューの回答を記録した後に A0 を渡した（目的レビューのやり直しが要る時は未関与の担当を使う）。

| A2 | 観点 | 結果 |
|---|---|---|
| A2-1 | 目的レビュー | 保証 10 項・作らない物 9 項 |
| A2-2 | A0 だけからの代替構成 | 1 つの同期の結ぶ関数、部分木の数の通知での待ち、§1.7 は「拒む」、壊れやすい所 10 |
| A2-3 | アーキテクチャゲート | 条件付き（阻害 1、要修正 5、提案 2） |
| A2-4 | 不変条件の反証と patch の判定可能性 | 阻害 1、要修正 7、提案 2 |

**A3 の採否**（A1 からの変更は全部この revision に入れた）

| 指摘 | 採否 | 反映 |
|---|---|---|
| A2-3 G1（阻害）回収の再試行が `ReleaseFailed` の個体の解放をやり直し `Removed` を出す | 採用 | N4・N6 の経路、§4.2 の所有の表の 2 行（回収の途中、終端済み）、§4.4 の再開の除去、AC6 (d)、W19 |
| A2-4 #1（阻害）閉じ始めの後に Active になった子の `OnStabled` が親の撤去を待つと止まる | 採用 | §4.2 の順を「drain（Active か終端）→ 1 回の 3 相 → 自分」にし、閉じ始めの時点でロード中だった子は Active で引き取る（Ready に達しない）。§4.6 に SS-1 の T11 の行の変更、AC8 (c)、W21 |
| A2-4 #2 3 相と drain を並行にすると AC11 (a)・AC2 の順と食い違う | 採用 | 同じ順の変更で解消。AC2 に順、AC11 (a) を「セルと Lighting の後に季節」に |
| A2-4 #3 予約の子の NA の子への `AddChild` が通る（直接の親だけの判定） | 採用 | N1 を祖先の鎖の判定に、AC3 を drain の窓の中で試す形に、AC3 (c)、W5 |
| A2-4 #4 次の世代 P' の後の名前だけの Add が旧い P に結ばれる | 採用 | §4.3（最新の世代に結ぶ、結ぶ時点の検査を残す）、AC3 (f)、W9 |
| A2-4 #5 W2 に検出力が無い。本当の穴は `Lineage` だけの受理 | 採用 | AC1 (7)、閉じ始めの 2 を `Lineage` へ、W2 を差し替え |
| A2-4 #6 AC1 (3) の期待値の誤り（`PreLoaded` は締切の前） | 採用 | AC1 の期待値を直した |
| A2-4 #7 名前で部分木を列挙する実装が `Remove(P')` を壊す。N4 の文言 | 採用 | AC6 (a) に `Remove(P')` の正常な戻り、W18、N4 を個体ごとの文言に、§4.4 に参照の鎖での列挙 |
| A2-4 #8 AC5・AC6 の範囲（取消の掃除・回収・旧い Unload・`ReleaseScene`・`Dispose`） | 採用 | AC5 (a)〜(d)、AC6 (c)、W13 |
| A2-3 G4・A2-4 #8 `Dispose(bool)` は Game の code | 採用 | §4.4 で片付けの code へ |
| A2-4 #9 AC4 の観測の口（asset）と無意味な止め、AC1 の順の書き方、AC7 の優先 | 採用 | AC4・AC1・AC7 と §2.2 の冒頭を直した |
| A2-4 #10・A2-3 G6 `_activeSeason` は名前、注入の形が割れている | 採用 | §4.9 の delegate 2 つ、AC15 の形 |
| A2-3 G2 印の書き手と消し手の表 | 採用 | §3.1 |
| A2-3 G3 通過待ちを終端で起こした後の分岐、隔離した祖先 | 採用 | §4.2 の通過待ち、§4.3 の `Rejected(ReleaseFailed)` |
| A2-3 G5 公開の文書の意味、`CleanupFaults`、2 回目の `Remove` の型 | 採用 | §4.7。`CleanupFaults` は足さない（ログで足り、利用者が居ない） |
| A2-3 G7 drain の状態の持ち主と数え方、記録して続ける関数の置き場 | 採用 | §3 の `SubtreeDrain`・`RunCleanup`、`SubtreeDrainTests`、要求は数えない |
| A2-3 G8 `ReturnedTo` の分岐の削除 | 保留 | §3.1 に削除の候補として書いた。到達しない事を Phase B で確かめてから消す（参照 0 だけを理由にしない） |
| A2-2 1 つの同期の結ぶ関数 | 採用 | `CanAttachUnder` |
| A2-2 解放の失敗の `WhenEnded` は完了させない（今のまま） | 不採用 | 待つ側が永久に止まる（要求 7 の「終端の無い残留」）。終端を足す（§4.4） |
| A2-2 壊れやすい所 G（親の drain 中の子孫への 2 回目の Remove は合流） | 採用 | AC9 (c) |
| A2-2 壊れやすい所 J（InGame を出る時の遅れた Add） | 採用 | AC11 (e)、M1-c |
| A2-1 目的レビューの保証のうち「Remove の受理後に活性化させない」 | 一部採用 | 閉じ始めの時点でロード中だった子は Ready に達しない（§4.2）。Active（Initializing）へは進む（Loaded の直後で止める案は `SceneState` の遷移の意味を変えるので SS-5。§2.3） |
| A2-1 「完了の後に枝の callback や Tick が走らない」 | 採用（既存の終端の定義で足りる） | 終端は `Dispose` と台帳の更新の後（§4.4 の扱いのまま） |
| A2-1 作らない物（Remove の options、Game の追跡の道具、新しい状態値、名前・一括撤去） | 採用 | §4.10 に書いた。この計画はどれも作らない |
| A2-4 の §2.4 の移送 4 の AC | 採用 | AC6 (d) |

- 影響する A2 観点の再レビュー: §4.2 の順（drain → 3 相）と T11 の行の変更は、A2-3・A2-4 の両方の観点に効くので、外部計画レビューの 1 巡目でこの 2 点を重点として依頼する（A2 を重ねず、外部レビューで受ける）。
- 独立レビュー・証拠の監査の担当（C'）: Phase A で使っていない系列（Codex が使えればそれ）を残す。
- 外部計画レビュー: 1 巡目（PR #302 のコメント、対象 `3f4c2412`、2026-12-16）は「方向は賛成、A3 の凍結は P1 の解消の後」。文書のレビューで、Unity の実測と実装の検証は行っていない、と回答に書かれている。採否は下の表で、全部 revision 2 に入れた。2 巡目は前巡の指摘の解消と修正差分だけを読む（`flow.md` の「計画の外部レビュー」）。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1-1 部分木の解放の失敗の結果が、待ち直しで消える（個体の End と部分木の結果が別物） | 採用 | S2、§4.4 の「部分木の撤去の結果は世代に結ぶ」（既存の `Remove` を再び await する。公開 API は足さない）、§4.7 の `SceneRemoval` の文書、§4.9 の再入を remover の再 await に、AC6 (e)(f)、AC11 (c)、W28・W30 |
| P1-2 drain の線形化点と同期の再入（登録前の終端の取りこぼし、二重の減算、重なる drain、既に閉じている子） | 採用 | §4.2 の線形化点（(A) 確定 → (B) 外部の code）、member の状態の一方向と遷移ごとに 1 回の減算、重なる drain の規則、AC3 (g)・AC9 (d)、W27・W29。汎用の scheduler は作らない |
| P1-3 有限性と 3 相の保証の範囲を一致させる | 採用 | N7 を `OnStabled` の経路に絞り、保証しない待ち（ロード中の子孫の `OnPreLoaded` / `OnLoaded`、全子孫の片付けの code）を N7・§4.2 の 5・§4.5 に明記。§4.2 に 3 相の保証の範囲（P の cohort の中だけ。別 executor の世代はその executor の順で、今と同じ）。AC8 (c) に hook の開始の言明 |
| P2 R の限界（旧い発行元の完全な fencing ではない）、C11 と互換の表を同時に直す | 採用 | §4.3 の「R の限界」、凍結の commit で program の C11・互換の表を直す事、05-scene の harvest |
| P2 AC1 (7) と §4.2 の同期の決着の衝突 | 採用 | AC1 (7) を「Pending を求めず、Show を外しても Factory・登録・作り直しが起きない」に直した。表示は旧い要求の flow が持ち、drain の対象にしない |

- 外部計画レビューの 2 巡目（PR #302 のコメント、対象 `5d6c1791`、2026-12-16）: 1 巡目の P1-2・P1-3・P2 は解消と判断。P1-1 の再取得について 2 点。文書のレビューで、Unity の実測と実装の検証は行っていない。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1 個体の終端の時点では部分木の失敗の集合が確定しない（相をまたぐ失敗） | 採用 | §4.4 に部分木の結果の確定点（全 member の終端と executor の相の終わり）を書き、確定の前の `Remove` は隔離済みでも確定を待つ。S2、AC6 (e) に相をまたぐ順、W31 |
| P2 公開 API の説明が単独の失敗を前提にしている | 採用 | §4.7 の XML comment を「対象自身を含む、その世代の部分木で解放に失敗した全部の個体」に |

- 影響する A2 観点の再レビュー: 1 巡目の修正は §4.2（線形化点・重なる drain・3 相の範囲）と §4.4（部分木の結果）で、A2-3（所有・寿命）と A2-4（不変条件の反証）の観点に効く。A2 を重ねず、外部計画レビューの 2 巡目（修正差分）で受ける。
- 凍結の前の実測 M1（2026-12-16）: 実行担当（主担当と同じ model の別の subagent）が、検証用の checkout（detached `d5298045`、code は `2d0a6ad7` と同じ）で捨てる probe を限定 filter の `run-tests.ps1 -WithGraphics` で 2 回流した（2 回とも step passed・exit 0・XML 4/4、強制停止 0、`SS2M1` の行は 2 回で文字単位で一致。1 回目の前に probe 自身の compile error の run が 1 本ある）。生の XML・log・step は検証用の checkout に残し、Artifact Storage への stage はしていない（Phase B の着手前に stage する）。

| # | 観測 | 写し |
|---|---|---|
| M1-a | a1: 子 C を締切の後で止めたまま `Remove(P)` と P の `WhenEnded` が完了し、P は辞書から消え、C は Loading のまま残った。止めを外すと C は Ready に達してから `ParentRemoved`。a2: Factory の中の `Remove(P)` は同期に完了し、C の要求は `NotReady(ParentRemoved)` で既に決着していた | a1 は AC1 (4) の不合格例のとおり（W1 の言明はそのまま）。a2 は AC1 (1) が今も成り立つ形で、AC1 (1) は guard（patch は W2 の `Lineage` の受理で別に見る） |
| M1-b | b1: P の `PreLoaded` の通知からの同期の `Remove(P)` の後に、I の Factory が 1 回呼ばれた。b2: 予約の子 C の NA の子 N は `IsClosing` が false のまま、`AddChild(N, "Y")` と名前だけの `Add("Y")` が同期に受理された（Y は作られず、後で `ParentRemoved`） | 経路は実在する。AC3 (c)(e) と W5・W7 を必須のまま |
| M1-c | 撤去の前に発行元は同期に止まる（§1.2 の訂正） | U-1 の根拠を §4.3 で直した。U-1 の決定と AC11 (e)（発行を人工に入れる guard）は変えない |
| M1-d | 新しい入口で T11 の締切の後を言明する test は 0 件。旧い入口の近い test が 1 件 | §5.2 の最後の行をその test に置き換えた |

凍結条件（不変条件・成立条件・受け入れ条件・patch・判定定義）の意味と合否を変えた観測は無い。

- 外部実装レビュー（PR #302 のコメント、対象 `5ab3109b`、2026-12-17）: 判定は HOLD（Phase C の判定の run の前に P1 を解消）。静的なレビューで、Unity は実行していない。採否と反映は下の表。P1-2 は凍結した §5.2 の行の意味の変更なので、該当の行だけを revision 4 として Phase A に戻した（発見 C の F3 と同じ件）。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1-1 閉鎖中のロード失敗で drain と回収が互いを待つ | 採用（実在を確かめた） | §6 の差し戻し 1 巡目。修正前の head で反例 test が赤（`Remove(P)` が 120 frame で未完了）。回収は、印だけで Active に着いていない失敗世代を終端まで受け持つ |
| P1-2 B 適応 3 は凍結した互換の契約の変更 | 採用（revision 4、限定の再凍結） | 2 案の比較: (a) `InvalidOperationException` を保つ案は、取消で終わる子に SS-1 の例外を持たせる事になり、PR #285 の AC9 の 3 件（判定必須）と `FailedParent_ReleasesOnlyUnstartedClaims` の言明を変える（B で一度入れて 4 件が落ちた）。入口や撤去の手段で子の戻り方を分けない限り両立しない。(b) 窓の中の取消として正常に戻る案は、AC9 と同じ 1 つの規則で、製品と test の変更は無い。**(b) を採る。** §4.6 に「変える」の行、§5.2 の B2 の行を直した。旧 API の利用者から見える差は、親の撤去の窓で取り消された子への旧い Add が失敗から正常な戻りになる事（新しい入口の `ParentRemoved` は変えない） |
| P1-2 後半 B 適応 4 の両方の許容は U-1 の証拠にならない | 採用 | U-1 の受理の拒否は `ClosingSubtree_RejectsBoundAndNameOnlyAdds`（AC3 (b)）が旧い入口の `InvalidOperationException` を決定的に言明している。`StabledRemovesOwnAncestor_NotReady` は旧い Add を 1 つの結果に固定した（両方の場合で閉じ始めの後に出るので §4.3 の `InvalidOperationException`、T13。正常な戻り（T22）は別の test が言明する。§6 の差し戻し 1 巡目。発見 C の F2）。※ 当初この欄は「正常な戻り（T22）に固定」と書いていた。test の言明と食い違うので、発見 C の 2 巡目が直した |
| P2 W5 の偽 GO | 採用 | 発見 C の F1。直接の親と祖先の鎖が分かれる窓の test を足した |
| P2 取消・回収の経路で drain が外れない | 採用 | 個体の終端の公開（`PublishEnd`）で drain との相互参照を外す。経路に依らず 1 か所 |

- revision 4 の凍結: 対象は §4.6 の 1 行と §5.2 の 1 行（B2 の旧い Add は窓の中の取消として正常に戻る）、および §5.3・§5.4 の名指しの method の追加（W5 の赤の正本を `ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent` へ移し、AC1 に `ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild` を足す。どちらも判定必須を足す側で、既存の言明は変えない）。他の凍結条件の意味と合否は変えない。**owner が採った（2026-12-17）。** 外部実装レビュー 2 巡目も revision 4 の比較と変更に賛成（owner の承認の代行ではないと明記）。

- 外部実装レビュー 2 巡目（PR #302 のコメント、対象 `7c1697d5` / 実装 `eb184197`、2026-12-17）: 判定は HOLD（P1-1 の同じ経路の反例 1 件）。修正差分の静的なレビューで、Unity は実行していない。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1 Active な NecessaryAlways の孫がいる失敗群では、回収が孫を祖先の引き取りに任せて終端を待ち、祖先の drain は失敗した子の Active か終端を待つ | 採用 | §6 の差し戻し 2 巡目。反例 test を孫あり／なしで回す形にした |
| revision 4・F2・drain の寿命 | 解消と判断（revision 4 は owner の確認で解消） | — |
| W5 の名指しの method が旧い method のまま | 採用 | §5.3 の AC3 と §5.4 の W5 に新しい method を載せ、W5 の赤の正本を明示した |

- 外部実装レビュー 3 巡目（PR #302 の review、読んだ head `d7255c88` / 実装 `271c5204`、2026-12-17）: 前回の P1 は解消、修正差分 `7c1697d5..d7255c88` に新しい阻害の指摘なし。既存の results.xml と step.json を照合した静的なレビューで、Unity は実行していない。W5 の patch での赤の確認は判定 C に残る。

## 6. Phase B 実装結果

- 実装: §4.8 の 1〜5 を全部入れた（implementation base `2d0a6ad7` から 37 file、+4215 / -1226）。
  - 木の閉鎖: `SceneDirector.TreeClosure.cs`（新規）に `SubtreeDrain`（数の増減・Active への到達・終端・閉鎖での完了）、閉じ始めの同期の区間 `PlanSubtreeClose`（§4.2 の (A)）と観測の区間 `RunSubtreeClosePlan`（(B)）、`CanAttachUnder`（祖先の鎖）、`DrainAndRemoveAsync`（(i) ロード中が無くなるまで待つ → (ii) cohort の 1 回の 3 相 → (iii) 別の executor が持つ member の終端を待つ）、片付けの例外の記録（`RunCleanup`、例外ごとに 1 回）、隔離（`Quarantine`、個体ごとに 1 回）、部分木の結果の確定（`SettleRemovalsWhenReady`・`TrySettleResults`）、終端の通知（`AwaitTerminal`）。
  - 失敗の 3 分類: `SceneEndReason.ReleaseFailed`、`SceneReleaseFailedException`（`End`・`Failed`・最初の元の例外を `InnerException`）。revision 14 の閉じたまま残す撤去、`FailureReclaim`、再開（`ResumeStartedMembersAsync` 等）、`ReturnedTo` を消した。
  - 受理: 束ねた親と名前だけの Add の両方を `CanAttachUnder` に通し、閉じ始めた祖先は `Rejected(ParentLeaving)`、隔離した祖先は `Rejected(ReleaseFailed)`。同じ名前の通過待ちは Yield の繰り返しから終端の通知へ。
  - ログの単位（AC12）: 生成の失敗のログを例外ごとに 1 回にした（`ConditionalWeakTable` で記録。例外を保持しない）。NecessaryAlways の子の Ready の後の祖先の失敗も、その子を求めた新しい入口の要求があれば 1 回ログする（`SceneInstance.HasNewRequest`）。
  - 診断（AC13）: `SceneDirectorDebugSnapshot.SceneEntry` と `osm.scenes` の行に `closing`・`subtreeRemaining`・`reserved`・`releaseFailed` を末尾に足した。
  - SampleGame（S4）: `SessionSeasonController` は adder（`ISceneInstance` を返す）と remover（`Func<ISceneInstance, CancellationToken, UniTask<SceneEnd>>`）を受け、`TearDownActiveBranchAsync` は発行元を止めた後に捕捉した季節の個体へ `_removeBranch(` を 1 回だけ await する。配線は `InGameSessionScene`（`ReadyAdder(Scenes)`・`BranchRemover(Scenes)`）。
  - test: 新規 `SceneTreeClosureTests`・`SceneRemovalFailureTests`・`SubtreeDrainTests`（§5.3 の method 名のまま）、`DistanceSeasonIntegrationTests` に AC11 の 4 件。§5.2 の書き直しの全部。test の基盤に `TestSceneBase.DisposeAction` と `SceneOperationTestBase.DirectorAssets`（`ReleaseScene` の失敗を差し込む包み）を足した。
- HANDOFF との差（新しい事実。分類は `phases-and-handoff.md` の 4 分類。A 再開に当たる物は無い）:
  1. **B 適応: 失敗の回収と締切の前の群の取消は、閉じ始めを群の根だけで行う。** 初稿は群の全 member を別々の root として閉じ始めたため、根の drain に NecessaryAlways の子が入らず、根だけが外れて子が Stable で残った（T1 の `Recover_ChildPreUnloadHookFails_RemovesWholeGroup` 等で「Failed-load recovery left ChildA in Stable」）。回収の中で終端を待つ member は、この回収の前に祖先の撤去が引き取っていた物だけにした（この区間が立てる祖先の閉鎖の印と区別する）。取り消した群の member には締切の後の印（`ParentReclaim`）を立てない。
  2. **B 適応: 祖先の撤去が所有を取った子（cohort）への旧い `UnloadScene` / `BeginUnload` は、その撤去に合流して終端まで待つ。** 所有の無い閉じた子への旧い Unload は今までどおり即時に戻る。SS-1 の `ParentOwnsChild_DuplicateUnloadJoins`（AC2）を保つため。
  3. **B 適応（§5.2 の表と AC9 の食い違い）: `SceneLegacyCompatTests.ParentRemovedAfterPreLoad_LegacyThrowsInvalidOperation` の旧い Add は、§5.2 の「`InvalidOperationException` を保つ」ではなく正常に戻る形に書き直した。** SS-1 の例外は、取消を見ない PreLoad が戻った時に親が既に辞書から外れていた事（「Parent scene is no longer managed」）から来ていた。SS-2 では親が子の決着を待つので、その時点で親は辞書に残り、子は締切の前の群の取消で終わる。同じ状況を `DistanceBranchClosureTests` の AC9 の 3 件（判定必須、§5.2 に無い）が「窓の中の取消として正常に戻る」と言明していて、両方は 1 つの規則で満たせない。取消で終わる子に `InvalidOperationException` を持たせる実装を一度入れたところ、AC9 の 3 件と `FailedParent_ReleasesOnlyUnstartedClaims` が落ちた。AC9 の規則に揃えた。新しい入口の `ParentRemoved` と、親が子の後に外れる事は言明している。
  4. **B 適応（§4.6 の表に無い行）: `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady`（AC17、AC8 (a) の guard）の旧い Add は、正常に戻るか `InvalidOperationException` のどちらかを許す形にした。** 根が先にある場合、子の `OnStabled` の中の `UnloadScene("Root")` が根の部分木を同期に閉じ始めた後に旧い `AddScene("Child")` が出るので、§4.3 の規則（閉じ始めた祖先の下の名前だけの Add は世代を作らずに `InvalidOperationException`）に当たる。停止を作らない事（AC8 の目的）の言明は変えていない。
  5. **B 適応（§4.6 の表に無い行）: 隔離した名前への旧い `UnloadScene` は、`LoadCanceled` で残った場合も即時に正常に戻る**（SS-1 は「Cannot unload scene that is not active」の `InvalidOperationException`）。§4.6 の「撤去中・隔離の名前への旧い Unload が即時に戻る（保つ）」に揃えた（`LeftoverAfterReleaseFailure_LegacyAddFails`）。
  6. **B 適応（§5.2 の表に無い test）: `SceneDirectorFailedLoadCleanupTests.Recover_ResumesFailedUnityUnload_AndAllowsReAdd` を `Recover_FailedUnityUnload_QuarantinesName` に書き直した**（AC6 の隔離: 名前は Director の閉鎖まで残り、旧い Add は失敗する）。片付けの例外の 2 件（§5.2 の行）は `Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd`・`Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd` に改名した。他に §5.2 に無く書き直した test: `SceneDirectorCancellationTests.CancelCallbackFailure_LoggedOnce_UnloadCompletes`（取消の callback の例外で旧い Unload が失敗する言明 → 記録して正常に戻る）、`SceneFailureReclaimTests` の `DeferredRemoveReleaseFailure_FirstRemoveFails`・`LegacyUnloadReleaseFailure_JoinedRemoveFails`・`WindowRemove_CleanupAfterUnloadFault_RequestsAndRemoveSettle`・`WindowRemove_ChildCleanupAfterUnloadFault_MemberRequestsSettle`・`UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling`、`ScenesDebugCommandFormatTests` の JSON の期待値（AC13 の列）。
  7. **観測: 撤去の span（`SceneUnload`）は `Remove` の待ち手の決着（部分木の結果の確定）の後に閉じる。** `SceneEventIdentityTests.Events_CarryInstance_SequenceMonotonic` は 2 つの span が閉じるまで上限つきで待つ形にし、世代の間の記録の順は言明しない形にした。span の payload の連番の言明は保つ。
  8. **観測: NecessaryAlways の子の Unity ロードは Ready まで親の `OnLoaded` の前に済む（`WaitLoadChildScene`）。** AC12 (a) は親の `OnLoaded` の中で子の Ready を記録して言明する（待つと手順が止まる）。
  9. **観測: companion の driver は親が `CellScene` の時だけ、実時間の tick で companion を Add する。** `DistanceWorld` の木（`TestSceneBase`）では driver が動かないので、AC11 (b) の test は driver が出すのと同じ旧い名前だけの `AddScene` を test が出す。偽の controller の `SessionSeasonControllerTests` は、偽の remover が季節の木を外して終端を出す形にした（7 件を「発行元の停止の後に remover を 1 回、その完了まで次の季節を出さない」の言明へ）。
  10. **後続スライス（SS-5 へ）: NecessaryAlways の子の解放が失敗すると、その名前の隔離で親の名前の再 Add も失敗する**（次の世代の生成が隔離した子の名前に当たる）。AC6 の隔離の帰結で、§4.4 の「親の名前は使える」は OnDemand の子についてだけ成り立つ。AC6 (a) の test は OnDemand の子で言明している。
  11. **観測: `UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling` の「回収のログ 0」の言明は空になった**（回収と通常の撤去が同じ「Cleanup failure」の記録を使うので、旧い「Failed-load recovery」の文面は出ない）。結果・hook の回数・終わりの比較は保つ。
  12. **判定 C への注記: W5（直接の親だけを見る判定）は、閉じ始めの区間が部分木の全 member に `IsClosing` を立てるので、名指しの test で赤にならない可能性がある。** W27 は drain の登録を (A) の区間に置いたので観測できる。
  13. 規模: `SceneDirector.TreeClosure.cs` は 977 行（計画の見積もり +250 を大きく超えた）。分割は SS-5 の構造の整理で扱う。
- 未実行:
  - 全回帰（最終ゲート。判定 C の後）と、§5.4 の誤った実装の patch（判定 C）。
  - 実 Editor の対話のコンパイル確認（batch の T1 がコンパイルを通った。`dotnet build` の `OneStarMaker.Runtime`・`OneStarMaker.Tests`・`SampleGame.Tests` も通った）。
- 機械検査: `pwsh tools/contract-audit.ps1` errors 0、`pwsh tools/docs-audit.ps1` errors 0（警告 6 は他の HANDOFF）、AC15 は base で 3 件・head で 0 件、`TearDownActiveBranchAsync` の本文の `_removeBranch(` は 1 件。
- T1（検証用の checkout `D:/repositories/unity/osm-v/ss2m1`、§5.4 の起点 filter `OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming`、`watch-unity-run.ps1`）: implementation head で 628 件 Passed 628（`TestResults/b-t1-run5`）。途中の run（run1〜run4）の失敗は上の 1〜7 の修正の入力。§4.8 の 2 つの止める点（SS-1 の判定必須、AC1〜AC4・AC8〜AC10）はこの run に含まれる。待ちが有限に書けない経路は見つからなかった。
- implementation head commit: §0 の欄を正とする。
- Phase B 担当・モデル・ベンダー: Claude（Anthropic）。

### 差し戻し 1 巡目（2026-12-17、発見 C の F1〜F3 と外部実装レビューの P1・P2）

- 入力: §7 の発見 C の 1 巡目（F1・F2・F3、nit の §6 の 11）と、§5.6 の外部実装レビュー（P1-1・P1-2・P2）。外部レビューの P1-1 と drain の寿命は発見 C の記録に無かった（発見 C はレビューの前に点検した）。
- 製品:
  - **P1-1（実在を確かめた）:** 祖先の撤去が閉じ始めた後に、締切の後の子 C が `OnLoaded` の例外で失敗すると、C は Active に着かず、C の群の回収は「祖先の閉鎖の印」だけを根拠に C の終端を待ち、祖先の drain は C の Active か終端を待って、互いを待った。修正前の head（`14ea2da8`、test だけを足した commit）で反例 test が赤（`Remove(P)` が 120 frame で未完了、C は `WaitLoadChildScene`。検証用の checkout の `TestResults/b2-p11-red`）。修正: 回収が待つ member を「撤去の所有があるか撤去が始まっている物、または印があり Active に着いている物」に限った（`SceneDirector.FailedLoadCleanup.cs` の `HeldByOtherExecutor`）。印だけで Active に着いていない失敗世代は、回収が終端まで受け持つ。§4.2 の所有の表（途中で失敗すれば回収で終端）のとおりで、新しい規則ではない。
  - **P2 drain の寿命:** 取消の掃除・非 Active の回収で終わった世代は、自分の drain と member の側の参照を外していなかった。個体の終端の公開（`PublishEnd`）で、経路に依らず相互参照を外す（撤去の flow が待っている drain は flow の局所の参照で生きる）。
- test:
  - `SceneTreeClosureTests.ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild`（新規。AC1 (4) の対。C の終端・要求の決着・P の完了・C と P の実体の解放 1 回・drain の参照 0）。
  - `SceneTreeClosureTests.ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent`（新規、F1）: 需要 0 の予約で Ready に達した C の Ready の通知の中で、N に印が無い事を言明した上で、`AddChild(N, "Y")` と名前だけの `Add("Y")` が `Rejected(ParentLeaving)`、Y の Factory 0。直接の親だけを見る判定（W5）では受理される窓。
  - `RunCanceledChildCase`（AC1 (2)(3)）に drain の参照 0 を足した（P2）。
  - `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady`（F2）: 旧い Add を 1 つの結果に固定した。最初に「両方の場合で正常に戻る（T22）」と固定したところ赤になり、原因は test の I/O が待たないので新しい Add が同期に Child の `OnStabled` まで進み、旧い Add が閉じ始めの後に出る事だった（2 つの場合とも）。したがって両方の場合で §4.3（T13）の `InvalidOperationException` に当たる。前提（旧い Add の前に `OnStabled` が走った）も言明した。閉じ始めの前に合流した旧い Add の正常な戻り（T22）は `ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner` が言明する。§6 の 4 の「正常に戻るか例外かのどちらか」は撤回する。
  - `UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling`（nit、§6 の 11）: 常に通る「回収のログ 0」を、子の AfterUnload の例外の「Cleanup failure」の記録が P の失敗の有無で同じ 1 回である言明に置き換えた。
- 計画（revision 4、§5.6）: F3 / P1-2 の B2 の旧い Add は、窓の中の取消として正常に戻る（§4.6 に行を足し、§5.2 の行を直した）。§6 の 3 の書き直しをそのまま使う。
- T1（検証用の checkout、§5.4 の起点 filter `OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming`、`watch-unity-run.ps1`）: implementation head `eb184197` で 630 件 Passed 630（step passed・自然終了・compile error 0、log に `ObjectDisposedException` 0。`TestResults/b2-t1-run2`）。途中の run: 触った 4 class の限定 run（`b2-touched1`、81/82）と T1 の 1 回目（`b2-t1-run1`、628/630）の失敗は、上の F2 の 2 回の固定の入力（2 件目の失敗は 1 件目が待たなかった旧い Add の例外の漏れ）。

### 差し戻し 2 巡目（2026-12-17、外部実装レビュー 2 巡目の P1）

- 入力: §5.6 の外部実装レビュー 2 巡目。1 巡目の修正（印だけで Active に着いていない失敗世代は回収が受け持つ）は、個体ごとに Active かだけを見ていた。失敗した子 C の下に Active な NecessaryAlways の孫 N がいると、回収は N を「印があり Active」として祖先の引き取りに任せて N の終端を待ち、祖先の drain は C の Active か終端を待って、互いを待った。
- 赤の確認: 反例 test を孫あり／なしで回す形にし、test だけの commit（`ed4b0a10`、製品は `eb184197` と同じ）で流した。孫なしは通り、孫ありで `Remove(P)` が 120 frame で未完了（最後の通知は `Ready:N`。検証用の checkout の `TestResults/b3-p11na-red`）。
- 修正（`SceneDirector.FailedLoadCleanup.cs`）: 群の根をこの回収が外す時（根が Active でなく、撤去の所有も撤去の開始も無い。`RootReclaimedHere`）、祖先の閉鎖の印だけを持つ Active な member を待たない。根の取消の掃除（`CleanupCanceledSceneCore`）が、所有の無い Active な子孫の所有を取って 3 相で外す（既存の処理）。所有か撤去の開始がある member の終端を待つ規則は変えない（二重の実行はしない）。
- T1（検証用の checkout、§5.4 の起点 filter、`watch-unity-run.ps1`）: implementation head `271c5204` で 630 件 Passed 630（step passed・自然終了・compile error 0、log に `ObjectDisposedException` 0。`TestResults/b3-t1-run1`）。

### 差し戻し 3 巡目（2026-12-17、C' 1 巡目の R1）

- 入力: §8 の R1。`CanAttachUnder`・`IsUnder`・`DepthOf` が祖先の鎖を 64 段で打ち切り、§2.1 N1 の「祖先の鎖の全部」を破っていた（base に無く、SS-2 で足した上限）。
- 赤の確認: `SceneTreeClosureTests.DeepChain_ClosesAndRejectsBeyondAnyFixedDepth` を足し、test だけの commit（`6e8a39cd`、製品は `271c5204` と同じ）で流した。最深の段への `AddChild` が `Rejected` でなく受理された（`NotReady`。検証用の checkout の `TestResults/b4-r1-red`）。段数は 140: 65 段では、根から 64 段までの世代に印が立つので、最深から 64 段辿ると印のある世代に当たって拒まれ、打ち切りの誤りが赤にならない。最深から 64 段辿っても印の無い区間に留まる深さにした。
- 修正（`SceneDirector.TreeClosure.cs`）: 3 つの走査の固定の上限を外した。祖先の鎖（`ParentCore`・`Lineage`）は作成時に生きた親を指すので循環しない。凍結条件の意味は変えない（N1 の文言どおりにした）。
- test は §5.3 の名指しに足していない（凍結条件を足す変更になるので。B の test として置き、判定 C の再利用の点検と C' の 2 巡目の入力にする）。
- T1（検証用の checkout、§5.4 の起点 filter、`watch-unity-run.ps1`）: implementation head `09d6cb51` で 631 件 Passed 631（step passed・自然終了・compile error 0、log に `ObjectDisposedException` 0。`TestResults/b4-t1-run1`）。

### 差し戻し 4 巡目（2026-12-17、全回帰ゲートの不成立）

- 入力: §7 の全回帰ゲート（`218cf849`、failed 1）。`SampleGame.Tests.Rendering.Vfx.SeasonMajorEventPlayTests.SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected` が、SS-1 の順（Session の旧い Unload の開始の次のフレームに Season の unload が始まる）を前提にしていた。`-WithGraphics` でしか走らないので、Phase A・B の探索と B の T1・判定 C の run（描画なし）で漏れた。§4.6 の 1 行目が既に書いている振る舞いの変更で、凍結条件の意味は変えない。
- 書き直し（test だけ。製品の変更なし）:
  - Session の unload の直後（同じフレーム）の要求は、Season の unload がまだ始まっていない（drain の窓）ので、同じ identity のロード中として `AlreadyActive`（Add しない）。method 名は履歴のため変えない。
  - Session の unload が戻った時点で Event は終端している。Season の PreUnloading（3 相の最初）の時点の Event の段は、ロード中（Loading・Loaded・WaitLoadChildScene）でない（drain の後に 3 相が始まる。SS-1 の順ならロード中で赤）。最初の書き直しは「Event の Removed の時点で Season の unload が始まっていない」と言明して赤になった: ロード中の Event は Active に着いた所で Season と同じ cohort に入り、1 回の 3 相で外れるので、Removed（最後の相）の時点では Season の PreUnloading は済んでいる（§4.2 の (ii) のとおり）。言明をこの順に合わせた。
  - VFX と source が残らない事、Event の Add が 1 回だけである事（AC9 の目的）は保つ。
  - 観測の口として `SessionScenes` に Season の PreUnloading の時点の Event の段を足した（test の helper）。
- 同じ前提の test の検索: `SampleGame/Tests/Rendering`・`OneStarMaker/Tests/Rendering` で親（Session・Season・Cell）を旧い Unload で外す描画の test を検索した（`LocalVfxEventPlayTests`・`VfxScenePlayTests`・`VfxSystemSceneDirectorTests` 等）。どれも `218cf849` の全回帰ゲート（描画あり）で通っていて、落ちたのはこの 1 件だけ。§5.2 の表に行を足した。
- 確認の run（検証用の checkout、`-WithGraphics`）: `SampleGame.Tests.Rendering.Vfx.SeasonMajorEventPlayTests` の 6 件が `0590cbf1` で Passed 6（step passed・自然終了。`TestResults/b5-vfx-ac9-2`）。1 回目の書き直し（`af2e5efb`）は上の言明で failed 1（`b5-vfx-ac9`）。
- T1 は流し直していない（製品と `OneStarMaker.Tests` の変更なし。変えた file は `SampleGame/Tests/Rendering/Vfx` の 2 つだけで、T1 の起点 filter の入力に届かない）。

### 動作確認

対象なし（§5.3 の検証経路に操作・実行時・目視の条件が無い）。

## 7. Phase C

### 発見 C（1 巡目、2026-12-17）

- 種別: 発見。対象 implementation base / head `2d0a6ad7` / `12626874`（引き継いだ commit `5ab3109b`。差分は HANDOFF だけ、PR の状態ブロックと一致を確かめた）。
- 使用した evidence bundle の取得案内・状態: 未生成（発見 C は固定した commit の diff と B の T1 の生の結果で行った。判定 C 用の bundle は判定 C で作る）。
- 機械検査: `pwsh tools/contract-audit.ps1` errors 0・warnings 0。`pwsh tools/docs-audit.ps1` errors 0（警告 6 は他の HANDOFF）。AC15 は base で 3 件・head で 0 件、`TearDownActiveBranchAsync` の本文の `_removeBranch(` は 1 件。
- 構造適合: 変更した file は §3 の責務マップのとおり（`SceneDirector.cs` の +55 は閉鎖での drain の打ち切りと部分木の結果の決着で、§4.4 の閉鎖の行の実装）。asmdef・namespace・Runtime / Editor・Game → Framework の境界は計画どおり。SampleGame は §4.9 の delegate 2 つの形で、`IScenes` を持たない形を保つ。`SceneDirector.TreeClosure.cs` は 978 行（§6 の 13）で、計画の 3 責務（結ぶ判定・drain・片付けの記録）に、失敗の分類の側（`Quarantine`・部分木の結果の確定）が同じ file に入っている。変更の理由が違うので、SS-5 の分割の入力にする（後続）。
- 現在の問いを阻害する findings:
  - **F1（B へ、B 適応）W5 は名指しの test で赤にならない。** 違反: §2.5 の判定定義（§5.4 の patch が全部名指しの test で赤）。理由（code）: 閉じ始めの区間 `PlanSubtreeClose` は部分木の全 member に `MarkClosedByAncestor` で `IsClosing` を立てる（`SceneDirector.TreeClosure.cs:372-375`、`SceneLifetime.cs:270-274`）。`ClosingSubtree_RejectsGrandchildOfReservedChild` は P の drain の窓で `AddChild(N, "Y")` を出すので、直接の親 N だけを見る判定（`CanAttachUnder` の `TreeClosure.cs:223` の 1 段目）でも拒まれる。直接の親と祖先の鎖の判定が分かれる状態は code に在る: 需要 0 の予約で Ready に達した C は、Ready の手順で C だけに `IsClosing` が立ち（`SceneDirector.Instances.cs:780-786`）、部分木の印は撤去の開始（`StartRemovalAfterReady` → `RemoveSceneCore` の `CloseSubtreeOf`）まで立たない。その間に Ready の通知（`Instances.cs:810`）が走る。直し: 名指しの method に、この窓の場合（C の要求を締切の後に取り下げて需要 0 の予約にし、C の Ready の通知から `AddChild(N, "Y")` と名前だけの `Add("Y")` を出し、`Rejected(ParentLeaving)` と Y の Factory 0 を言明する）を足す。W5 の言明（`AddChild(N, "Y")` が受理される）は変えない。
  - **F2（B へ、B 適応）§6 の 4 の `StabledRemovesOwnAncestor_NotReady` の旧い Add の言明が、両方の場合に「正常に戻るか `InvalidOperationException`」を許す。** 違反: AC14・N8（SS-1 の T22 の guard。§5.2 の「表に無い言明の変化は §4.6 と照合する」）。根が先に在る場合と自動生成の場合のそれぞれで、旧い Add が閉じ始めの前に出るか後に出るかは決まるはずで、§4.6 の行（T22 の正常な戻り、T13 の `InvalidOperationException`）のどちらか 1 つに当たる。両方を許すと、閉じ始めの前に出た旧い Add が失敗する誤り（T22 の破れ）でも通る。直し: 場合ごとに当たる行の結果を言明する。時点が本当に決まらないなら、その理由を code で示して comment に書く。
  - **F3（owner へ。凍結条件の意味の変更）§6 の 3 の `ParentRemovedAfterPreLoad_LegacyThrowsInvalidOperation` は、凍結した §5.2 の行の言明（旧い Add は `InvalidOperationException` を保つ）と逆の言明（正常に戻る）に書き直されている。** 違反: §5.2・AC14、N8（SS-1 §4.10 の保つ行。§4.6 に「変える」の行は無い）。B の説明は事実と合う: SS-1 の例外は、取消を見ない PreLoad が戻った時に親が辞書から外れていた事だけから来ていた（`SceneDirector.Loading.cs:933-941` の条件）。SS-2 の N2 では親は子の決着まで辞書に残るので、この条件は親の撤去の経路では成り立たず、B2 は PR #285 の AC9 の guard（`DistanceBranchClosureTests` の 3 件。窓の中の取消は正常に戻る）と同じ状況になる。両方の言明を満たす規則は、入口や撤去の手段で子の戻り方を分けない限り無い（§4.6 の「1 つの個体の規則は 1 つ」）。したがって凍結した 2 つの言明は両立せず、どちらかの意味を変える。§0 の停止規則により判定へ進まない。推奨: B の書き直し（正常に戻る）を採り、Phase A の revision 4 で §4.6 に「親の撤去で窓の中で取り消された子への旧い Add は、SS-1 の『親が管理外』の `InvalidOperationException` ではなく、窓の中の取消として正常に戻る（変える）」の行を足し、§5.2 の行を直す。製品と test の変更は要らない。owner が `InvalidOperationException` を保つ方を採る時は、PR #285 の AC9 の 3 件の言明を変える事になり、同じく Phase A で扱う。
- §6 の B 適応のうち阻害にしない物（読み方の確定）: 1・2（`ParentOwnsChild_DuplicateUnloadJoins` を保つ形で、base の振る舞い）、5（§4.6 の「隔離の名前への旧い Unload が即時に戻る」の文言どおり。base の LoadCanceled の場合だけ `InvalidOperationException` だった事は §4.6 の行が拾っていなかった）、6（`CancelCallbackFailure_LoggedOnce_UnloadCompletes` は §4.6 の「片付けの例外で旧い Unload が失敗する（変える）」の行）、7（span の名前・stage は変えていない。§1.4 の範囲）、8、9、10（§4.4 の「隔離した名前の下の世代」に既に書かれた帰結で、新しい事実ではない）、11（下の nit）、13（構造適合の欄）。
- §5.4 の patch の言明の読み（push した head の code。Unity は使っていない。W1〜W14・W27 と W15〜W31 は同じ model の別の subagent 2 本が読み、阻害と判断した物と W26 は判断担当が自分で読んだ）:
  - 赤になる経路を確かめた: W1・W2・W3・W4・W6・W7・W9・W10・W12・W13・W14・W15・W16・W17・W18・W20・W21・W22・W23・W24・W25・W26・W28・W29・W30。
  - 赤にならない: W5（F1）。
  - 当て方で結論が分かれる（判定 C が patch を書く時の注記。阻害にしない）: W8 は PreUnloading の通知の前に `IsClosing` を立てる全部の所（`TreeClosure.cs:304`・`:334`、`Unloading.cs:271` の `TakeClaim`）を通知の後へ動かさないと、残りが隠す。W11 は membership に入れる形では `Seal` の後の登録が拒まれて隠れるので、結果の確定（`TreeClosure.cs:796-802`）か撤去の flow に次の世代の待ちを足す形で書く。W27 は登録を (B) の後へ動かすだけでは、`RegisterDrainMember`（`TreeClosure.cs:456-469`）が登録の時点の状態を読むので数が合い、赤にならない。言明の失敗の観測（終端の取りこぼし）は、(A) で読んだ状態で後から登録する形で生じるので、その形で書く。W31 は確定の判定を個体の終端だけにする形（`TreeClosure.cs:855`）で書く。`_phaseHeld` だけを外す形では、C がまだ生きているので隠れる。
  - 確かめられない（判定 C の patch の run に残す）: W19。回収が始まる時、C は群の member から外れている（`Instances.cs:1093-1096`）ので、群の member を回る解放のやり直しは C に届かない。名前で辞書を引くやり直しなら赤になる。名指しの test（`ReclaimAfterReleaseFailure_DoesNotRetry`）が回収と撤去の重なりを作れているかも、この読みでは確かめていない。
  - 観測の形が §5.4 の文と違うが赤になる（判定 C の照合の注記）: W9（旧い P の下の登録ではなく、同期の `ParentRemoved` で `Within` が投げる）、W10（早い生成ではなく次の世代の `InvalidOperationException`）、W13（失敗ではなく上限まで Pending）、W23（`Remove(P)` の完了ではなく P の終わりの順）、W25（Summer の発行の時点ではなく、戻った直後の台帳の値）、W30（次の季節の発行ではなく remover の 2 回目の呼び出しの待ち）、W14 の 0 回の側（明示の Assert ではなく `LogAssert.Expect` の後検査）。
- 後続スライスへ移送する findings・注記:
  - `Instances.cs:780-786`: Ready の手順で撤去を決めた個体は、`IsClosing` を立てた後、部分木の印と drain の登録の前に外部の code（Ready の通知・継続）を走らせる。§4.2 の線形化点の文（閉じ始めの区間で外部の code の前に確定する）と字面が違うが、`CanAttachUnder` の祖先の鎖の判定と、結ぶ時点の検査（`Loading.cs:1368`）が N1 を保つので、凍結した条件の違反を示す順序は見つからなかった。SS-5 の調停の整理の入力。F1 の直しではここを変えない（§0 の停止規則）。
  - `Instances.cs:295-302`: 名前で解決した親には受理の時点で `CanAttachUnder` を当てず、結ぶ時点（`Loading.cs:637`）で落ちる。AC の違反は無い。SS-5 の入力。
  - `TreeClosure.cs:215`・`:260`: 鎖の深さ 64 を超えると `CanAttachUnder` は true、`IsUnder` は false を返す（受理・非 member の側に倒れる）。今の利用で届かない。nit。
  - §6 の 11: `UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling` の「回収のログ 0」は常に通る言明になった。消すか、同じ意味の言明に置き換える。nit（F1・F2 の直しと一緒でよい）。
  - `TreeClosure.cs` の分割（構造適合の欄）→ SS-5。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由:
  - B の T1（`b-t1-run5`、検証用の checkout `12626874`、`OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming`、`-WithGraphics` なし）の XML を読んだ。step passed・exit 0・自然終了、628 件 Passed。§5.3 の新規と既存の名指しの method（AC1〜AC13 の 44 件）は全部 XML に在り Passed。§5.3 の class は全部この 2 つの namespace に入る。
  - §5.4 の起点 filter のうち B の T1 に入っていなかった分を流した: 検証用の checkout（`12626874`、clean）、`pwsh tools/Harness/watch-unity-run.ps1 -Filter 'OneStarMaker.Tests.Rendering.Vfx.VfxSystemSceneDirectorTests;OneStarMaker.Tests.Rendering.Vfx.VfxSystemSceneLifecycleFaultTests;OneStarMaker.Tests.UpdateSystem.UpdateSystemHostTests' -WithGraphics`（Scene の event を購読する test。§5.4 の「VfxSystemSceneDirectorTests と UpdateSystem の Scene の event の購読の test」に当たる物を検索で選んだ）。
- テスト結果: 上の追加の run は 12 件 Passed（failed 0・skipped 0・inconclusive 0）、step passed・exit 0、自然終了（`forcedStop` 偽）、compile error 0。生の結果は検証用の checkout の `TestResults/c-disc-extra1`。
- 判定必須のうち未実行: 全部（判定 C は未着手）。
- 検証の後に head が変わった場合の再利用: なし（検証は未実施）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし（上の追加の run は起点 filter の範囲の T1 の不足分）。
- 未確認事項: W19 の名指しの test が回収と撤去の重なりを作れているか。F2 の 2 つの場合の旧い Add の時点（B が確かめる）。
- 担当・モデル: 発見 C の判断担当は Claude（Anthropic）の desktop の session（B と別の新しい session）。patch の言明の読みの一部は同じ model の subagent 2 本（新しい文脈。所見は判断担当が突き合わせた）。同じ系列で、B と共通の盲点がありうる。

### 発見 C（2 巡目、差し戻しの確認、2026-12-17）

- 種別: 発見（差し戻しの確認）。引き継いだ commit `d7255c88`（PR の状態ブロックと一致。implementation head `271c5204` は祖先で、その後の差分は HANDOFF だけ）。読んだ範囲: 修正差分 `5ab3109b..271c5204` の製品 2 file と test 3 file、revision 4 の行（§4.6・§5.2・§5.3・§5.4）、§5.6・§6 の差し戻しの記録。
- 機械検査: `pwsh tools/contract-audit.ps1` 違反なし。`pwsh tools/docs-audit.ps1` errors 0（警告 6 は他の HANDOFF）。
- 1 巡目の指摘の解消:
  - **F1 解消。** `ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent` は、Ready の手順で C だけに `IsClosing` が立ち（`Instances.cs` の Ready の手順の 2）、部分木の印は撤去の開始まで立たない窓の中（Ready の通知）で、N に印が無い事を前提として言明してから `AddChild(N, "Y")` と名前だけの `Add("Y")` の `Rejected(ParentLeaving)` と Y の Factory 0 を言明する。正しい実装では `Admit` の `CanAttachUnder` が鎖の C で拒み、名前だけの側は `ResolveNameOnlyParent` が最新の C の `IsClosing` で同期に拒む。W5（直接の親の `IsClosing` だけを見る）では N で止まらず受理されるので、`bound.Status` の言明で赤になる経路がある（patch の run は判定 C）。`Instances.cs` の閉じ始めの区間に部分木の印は足されていない（§0 の旧い停止規則に当たらない）。§5.3 の AC3 と §5.4 の W5 は新しい method を名指す。
  - **F2 解消。** `StabledRemovesOwnAncestor_NotReady` は両方の場合で旧い Add の前に Child の `OnStabled` が走った事を前提として言明し、旧い Add を `InvalidOperationException`（§4.6 の T13 の行）の 1 つに固定した。閉じ始めの前に合流した旧い Add の正常な戻り（T22）は `ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner` が `await add` で言明する（読んで確かめた）。1 巡目の未確認事項（2 つの場合の旧い Add の時点）もこの前提の言明で閉じた。
  - **F3 解消。** revision 4 の §4.6 の行（B2 の旧い Add は窓の中の取消として正常に戻る、変える）と §5.2 の B2 の行は、B の書き直し（§6 の 3）と一致し、owner の採用が §0・§5.6 に記録されている。
  - nit（§6 の 11）解消: 常に通る「回収のログ 0」は、子の AfterUnload の例外の「Cleanup failure」の記録が P の失敗の有無で同じ 1 回である言明に置き換わった。
- 外部実装レビューの指摘の解消:
  - **P1-1（孫あり／なし）解消。** `HeldByOtherExecutor` は、所有か撤去の開始がある世代、または祖先の印があり Active な世代だけを待つ。群の根をこの回収が外す時（`RootReclaimedHere`: 根が Active でなく所有も撤去の開始も無い）は印だけの Active な member を待たず、根の取消の掃除が所有を取って外す。祖先の drain は根が Active か終端になるまで (ii) の所有の取得へ進まないので、回収の掃除と祖先の flow が同じ世代を取り合う順は無い。NecessaryAlways の子は親の `OnLoaded` の前に Ready に達する（§6 の 8）ので、「根が Active で、印のある非 Active の NecessaryAlways の member が失敗した群」は作れない。赤の証拠（`b2-p11-red`: 孫なし、`b3-p11na-red`: 孫あり、どちらも `ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild` が 120 frame で未完了）と修正後の T1（`b3-t1-run1`）の XML・`step.json` を検証用の checkout で読んだ。
  - **P2 解消。** `PublishEnd` が `NotifyDrainsTerminal` の後に `Drains` と自分の drain を外す。撤去の flow は drain を `DrainAndRemoveAsync` の局所の list で持ち、部分木の結果の確定（`IsSubtreeResultSettled`）と閉鎖（`CollectDrains`）は終わった世代の drain に依らないので、外しても待ち・確定は変わらない。test は AC1 (2)(3)(4) の経路で drain の参照 0 を言明する。
- 記録の修正: §5.6 の P1-2 後半の欄が「`StabledRemovesOwnAncestor_NotReady` は旧い Add を正常な戻り（T22）に固定」と書いていて、test の言明（T13）と食い違っていたので直した。外部実装レビュー 3 巡目（阻害の指摘なし）を §5.6 に記録した。
- 現在の問いを阻害する findings: なし。
- 実行したテスト: なし（Unity は使っていない）。B の T1（検証用の checkout `D:/repositories/unity/osm-v/ss2m1`、HEAD `271c5204`、`TestResults/b3-t1-run1`）の XML を読んだ: root の result Passed、630 / 630、failed 0・inconclusive 0・skipped 0、`step.json` は passed・exitCode 0、見張りの理由 `runner-exited`。修正で足した・書き直した test（`ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent`・`ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild`・`StabledRemovesOwnAncestor_NotReady`・`UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling`・`ParentRemovedAfterPreLoad_LegacyThrowsInvalidOperation`）と T22 の guard は XML に在り Passed。この run は B の証拠で、判定 C の限定 run の代わりにしない。
- 未確認事項: W5 の patch での赤（判定 C）。W19 は 1 巡目のまま判定 C の patch の run に残る。
- 担当・モデル: Claude（Anthropic）の desktop の session（B・発見 C の 1 巡目と別の新しい session）。同じ系列で、B と共通の盲点がありうる。

### 発見 C（3 巡目、差し戻し 3 巡目（C' の R1）の確認、2026-12-17）

- 種別: 発見（差し戻しの確認）。引き継いだ commit `b5c6d48b`（PR の状態ブロックと一致。implementation head `09d6cb51` は祖先で、その後の差分は HANDOFF だけ）。読んだ範囲: 修正差分 `271c5204..09d6cb51`（`SceneDirector.TreeClosure.cs` の 3 つの走査と `SceneTreeClosureTests` の 1 件）、§6 の差し戻し 3 巡目、§8 の R1。
- **R1 解消。** `CanAttachUnder`・`IsUnder`・`DepthOf` から `depth < 64` の打ち切りが外れ、`ParentCore` の鎖を根まで辿る。Runtime の SceneSystem に固定の段数の上限は残っていない（`< 64` の検索 0 件）。`CanAttachUnder` の各段の `Lineage` の検査と、`IsUnder` の `Lineage` の照合は変わっていない（`Lineage` の要素の鎖は辿らない。base から同じ）。
- 打ち切りを外した走査が終わる事: `ParentCore` は `BindParent` で 1 回だけ結ばれ、結ぶ先は全部、自分の SceneResource の親の名前の世代である（`AddChild` は親の個体の名前が SceneResource の親と一致しなければ `ArgumentException`、名前だけの Add・祖先の自動生成・登録の時の結びは SceneResource の親の鎖から解く）。したがって鎖は SceneResource の親の鎖を厳密に上り、その長さで終わる。SceneResource の親の鎖の有限性は base の `ResolveNameOnlyParent`・`AddLiveAncestorsToLineage` が上限なしの走査で既に前提にしている。code の comment の理由（「作成時に生きた親を指す」）より、この理由の方が正確だが、結論は同じなので直しは求めない（nit）。
- 他の言明を変えない事: 64 段以下の鎖では、新旧の走査は同じ世代の集合を同じ順で見る（旧い `CanAttachUnder`・`IsUnder` は最大 64 個の世代、`DepthOf` は 64 で頭打ち。どれも 64 段以下では打ち切りに届かない）。§5.3 の判定必須の test と既存の test の木はどれも浅く、結果は変わらない。`DepthOf` の利用は cohort の外す順の並べ替え（`TreeClosure.cs` の (ii)）だけで、65 段より深い鎖でだけ順が正しくなる側に変わる。凍結条件の意味は変えていない（N1 の文言どおり）。
- 足した test `DeepChain_ClosesAndRejectsBeyondAnyFixedDepth`: 140 段は、根から 64 段までにしか印が立たず、最深から 64 段辿っても印の無い区間に留まる深さで、旧い走査の誤りに届く（§6 の段数の説明と合う）。§5.3 の名指しに足さない B の判断は、凍結条件を足さない側で妥当と読む。
- 証拠（検証用の checkout `D:/repositories/unity/osm-v/ss2m1`、HEAD `09d6cb51`）: `b4-r1-red`（`6e8a39cd`、名指しの 1 件）は Failed 1、`R1: AddChild under the deepest level is rejected` で Expected `Rejected` / But was `NotReady`。`b4-t1-run1`（§5.4 の起点 filter）は root の result Passed、631 / 631、failed 0・inconclusive 0・skipped 0、`step.json` は passed・exitCode 0、見張りの理由 `runner-exited`、足した test は Passed。B の証拠で、判定 C の再利用の点検の代わりにしない。
- 1 巡目の記録との関係: 発見 C の 1 巡目は、この上限を「今の利用で届かない」として nit・後続へ送った（§7 の 1 巡目）。N1 の文言（祖先の鎖の全部）への反例として読まなかったのは発見 C の見落としで、C' の R1 の判断が正しい。
- 現在の問いを阻害する findings: なし。
- 実行したテスト: なし（Unity は使っていない）。
- 未確認事項: なし（判定 C の再利用の点検は §0 の引継ぎ票の (2)）。
- 担当・モデル: Claude（Anthropic）の desktop の session（発見 C の 2 巡目と同じ session。B・判定 C・C' と別）。同じ系列で、B と共通の盲点がありうる。

### 発見 C（4 巡目、差し戻し 4 巡目（全回帰ゲートで落ちた描画の test）の確認、2026-12-17）

- 種別: 発見（差し戻しの確認）。引き継いだ commit `8399c15e`（PR の状態ブロックと一致。implementation head `0590cbf1` は祖先で、その後の差分は HANDOFF だけ）。読んだ範囲: 修正差分 `09d6cb51..0590cbf1`（`SampleGame/Tests/Rendering/Vfx` の 2 file だけ。製品の変更なし）、§6 の差し戻し 4 巡目、§5.2 の追加の行、§4.6 の 1 行目。
- **AC9（この test の元の AC: Event は保留の後に終端し、VFX と source が残らない）と §4.6 の 1 行目に合う。** 消した言明は SS-1 の順の前提（Session の unload の開始の次のフレームに Season の unload が始まる、その後の要求は Season の未ロードで `Rejected`）だけで、§4.6 の 1 行目（旧い Unload は部分木の drain の後に戻る）の帰結として説明できる。要求の結果が `Rejected` から `AlreadyActive` に変わるのは、drain の間 Season が Stable で同じ identity のロード中が在るという順の帰結で、どちらも Event の Add を出さない（Add 1 回の言明は unload の前後とも保つ）。VFX・source・Event の個体が残らない言明と、Event の窓の外のロード中（Loading・Loaded・WaitLoadChildScene）で unload する前提の言明は変えていない。frame を進めずに要求を出すので、drain の窓の中である事は frame の数に依らない。凍結条件の意味は変えない（§0 の停止規則に当たらない）。
- **SS-1 の順の誤りで赤になる。** SS-1 の順（Season の unload が Event の決着の前に始まり、旧い Unload が Session の終わりで戻る）なら、(a) `await unload` の直後の `EventRemovedCount == 1` が落ちる（元の test は戻った後に Event の終端を待っていた）、(b) Season の PreUnloading の時点の Event の段がロード中になり、`EventStateAtSeasonUnload` の言明が落ちる。Event の段はロード中から PreLoading へ戻らないので、除く 3 段で足りる。観測の口（`SessionScenes` の Season の `StateChanged(PreUnloading)` の最初の 1 回）は Event の段を読むだけで、他の観測を変えない。確認の run の log は `season PreUnloading eventState=PreUnloaded`（Event は同じ cohort で先に PreUnload を終えている。§4.2 の (ii)）。
- **検索の範囲は足りる。** 全回帰ゲート（`218cf849`、`-WithGraphics`、空 filter）が全 EditMode の test を描画ありで流し、SS-1 の順を実行時に言明する test はそこで落ちる。落ちたのはこの 1 件だけで、B の Rendering の検索の結果と合う。全回帰の外にある test も見た: `ContentUnitDemandCases`・`ContentUnitOverlayCases` は `[Explicit]` で別 process の driver が呼び、観測を record に書くだけで合否を決めない。`PlayerKindEndToEndTests`・`PlayerOverlayEndToEndTests` は `[Explicit]` の Player の E2E で、Director の旧い Unload を出さない。PlayMode だけの test assembly は無い（Test の asmdef は Editor か全 platform）。B の検索の対象の 3 class（`LocalVfxEventPlayTests`・`VfxScenePlayTests`・`VfxSystemSceneDirectorTests`）の旧い Unload は、どれも子孫が Stable の木を外す（ロード中の子孫が無い）ので、§4.6 の 1 行目の順の変更が届かない事を読んで確かめた。前提を言明せずに空に通る test が他に残る可能性は、検索でも全回帰でも消せない（残存リスク）。
- 証拠（検証用の checkout `D:/repositories/unity/osm-v/ss2m1`、HEAD `0590cbf1`、描画あり）: `b5-vfx-ac9`（`af2e5efb`）は failed 1、`Event の終端より前に Season の unload が始まった`（§6 の 1 回目の書き直しの言明。§4.2 の (ii) の順と合わない言明で、製品の誤りではない）。`b5-vfx-ac9-2` は root の result Passed、6 / 6、failed 0・inconclusive 0・skipped 0、`step.json` は passed・exitCode 0、見張りの理由 `runner-exited`。
- 記録の修正: §5.2 の追加の行が「Event は Session の unload が戻る前に終端し、その時点で Season の unload は始まっていない」と書いていて、§6 の 1 回目の書き直しが赤になった言明（Event の Removed の時点で Season の unload が始まっていない）と同じ読みになり、最終の test の言明（Season の PreUnloading の時点で Event はロード中でない）と食い違っていたので直した。
- 現在の問いを阻害する findings: なし。
- 実行したテスト: なし（Unity は使っていない）。
- 未確認事項: なし（判定 C の再利用の点検は §0 の引継ぎ票の (2)）。
- 担当・モデル: Claude（Anthropic）の desktop の session（発見 C の 2・3 巡目と同じ session。B・判定 C・C' と別）。同じ系列で、B と共通の盲点がありうる。

### 判定 C（2026-12-17）

- 種別: 判定。対象 implementation base / head `2d0a6ad7` / `271c5204`（引き継いだ commit `dee3f31a`。PR の状態ブロックと一致し、head からの差分は HANDOFF だけ）。
- **結論: GO。** §2.5 の判定定義の 3 点（§5.3 の限定 run が全部 Passed、§5.4 の patch 31 件が全部名指しの test で赤、AC15 の機械検査が base と head で期待どおり）を満たす。
- 使用した evidence bundle の取得案内・状態: §0 と同じ案内（ローカル固定済み（未昇格））。判定の結論・所見を含まないので、証拠の監査にもそのまま渡せる。
- 機械検査: `pwsh tools/contract-audit.ps1` 違反なし。`pwsh tools/docs-audit.ps1` errors 0（警告 6 は他の HANDOFF）。AC15: base で 3 件（`WaitAllIncomplete`・`WaitAllLive`・`WaitDrainedAsync`）・head で 0 件、`TearDownActiveBranchAsync` の本文の `_removeBranch(old, waitCts.Token)` は 1 件。
- 構造適合: 発見 C の欄のとおり（判定 C は読み直していない）。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし（発見 C の移送の欄に足す物は無い）。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: どれも検証用の checkout（`osm-v/ss2m1`、detached、HEAD `271c5204`、各 run の前後で clean）で `pwsh tools/Harness/watch-unity-run.ps1 -Filter <filter> -OutputRoot TestResults/<run>`（`-WithGraphics` なし。§5.3・§5.4 は描画の条件を置いていない）。
  - 限定 run（`c-judge-limited1`）: §5.3 の末尾の class の完全名 18 個をセミコロンで連結した filter（`SceneTreeClosureTests`・`SceneRemovalFailureTests`・`SubtreeDrainTests`・SS-1 の 7 class・PR #285 の 8 class）。
  - patch の run（`c-judge-W<n>`）: 判定 C が §5.4 の言明から書いた patch を 1 件ずつ製品にだけ当て、名指しの method を含む class の完全名だけを filter にした（`SceneTreeClosureTests`・`SceneRemovalFailureTests`・`DistanceSeasonIntegrationTests` のどれか 1 つ）。run の後に `git checkout -- .` で戻し、clean を確かめた（31 件とも）。patch は同じ model の subagent 3 本が書き、§5.4 の言明・§7 の発見 C の当て方の注記に合うかを判断担当が読んだ（W8・W21・W27 は差分を読んだ）。製品の file の dotnet の build は、patch ごとに 0 エラー（SampleGame の 2 件は offline で build できず、Unity の compile error 0 で確かめた）。
- テスト結果:
  - 限定 run: step `passed`・exit 0、自然終了（`forcedStop` 偽）、compile error 0。XML の root は Passed、234 / 234（failed・skipped・inconclusive 0）。§5.3 の名指しの method は全部 XML に在り Passed。class ごとの集合は B の T1（`b3-t1-run1`）の同じ class の集合と一致した（欠け・余り 0）。
  - patch の run: 31 件とも compile error 0、自然終了、名指しの test が Failed（step は test の失敗で `failed`・exit 1）。名指しの test の失敗の観測:

    | patch | 名指しの test の失敗の message（要旨） | §5.4 の観測との関係 |
    |---|---|---|
    | W1 | `AC1(4) held` の frame 1 で偽（P が子より先に終わる） | 形が違う: `Remove(P)` は部分木の結果の確定で Pending のまま、P の終わりで観測した |
    | W2 | `AC1(7)` 受理した世代が閉じ始めの区間で終わらない | 同じ（C の要求が P の完了の後に決着する側） |
    | W3 | `AC1(3) held` の frame 1 で偽（掃除を止めたまま P が終わる） | 形が違う（W1 と同じ理由） |
    | W4 | `AC2 held` の frame 1 で偽（G が残ったまま進む） | 形が違う（W1 と同じ理由） |
    | W5 | `F1: AddChild(N, Y) is rejected` が `NotReady`（受理された） | 同じ |
    | W6 | `AC3(b) new entry` が `NotReady`（名前だけの Add が受理された） | 同じ |
    | W7 | `AC3(e)` I の Factory が 1 | 同じ |
    | W8 | `AC3(d)` 通知の中の `AddChild` が `NotReady`（受理された） | 同じ |
    | W9 | `SceneNotReadyException`（D が `ParentRemoved`） | §7 の発見 C の注記と同じ形 |
    | W10 | `AC4` 次の世代の Factory の時点の旧い asset の解放の記録が 0 | 同じ |
    | W11 | `:754` の `Remove(P)` が 120 frame で未完了 | 同じ |
    | W12 | 投げ直した `c1 PreUnload fault` の未処理のログ（TearDown に `c4 Dispose fault`） | 形が違う: `Remove(P)` の失敗の前に、撤去の flow から漏れた例外のログで落ちた |
    | W13 | 投げ直した `d AfterUnload fault` の未処理のログ | 形が違う（§7 の注記の上限まで Pending の前に、同じ理由のログで落ちた） |
    | W14 | 2 回目の `Cleanup failure` の Error のログが未処理（2 回記録する側の patch） | 同じ（`LogAssert` の回数の不一致） |
    | W15 | `AC6(a): C is not reported Removed` が 1 | 同じ |
    | W16 | `:319` の `Remove(P)` が 120 frame で未完了 | 同じ |
    | W17 | `:319` の `Remove(P)` が 120 frame で未完了 | 同じ（P の `WhenEnded` が Pending の側） |
    | W18 | `SceneReleaseFailedException`（隔離した C を P' の部分木に数えた） | 同じ |
    | W19 | `AC6(d) C stays ReleaseFailed` の frame 1 で偽（解放をやり直した） | 形が違う: `Removed:C` 1 ではなく、同じ hold の C の unload の回数・状態で観測した（test は C の unload の失敗を残すので、やり直しは再び失敗する）。§7 の「確かめられない」は、回収と撤去の重なりが作れていて赤になる事で閉じた |
    | W20 | `AC7` `Remove` の例外が `ObjectDisposedException` でなく null（正常に戻った） | 同じ |
    | W21 | `:878` の `Remove(P)` が 120 frame で未完了 | 同じ |
    | W22 | `:902` の P の終わりが 120 frame で未完了（取消の後に子と P が残る） | 同じ |
    | W23 | `AC9(a) held` の frame 1 で偽（P が終わる） | §7 の発見 C の注記と同じ形（P の終わりの順） |
    | W24 | `:1042` の `Remove(R)` が 120 frame で未完了 | 同じ |
    | W25 | 製品の `AssertSingleStableSeason` の `InvalidOperationException`（Spring と Summer が両方 Stable） | 形が違う: 台帳の値の前に、旧い季節が生きている間に Summer が Stable に達した事を製品の検査が投げた（§5.4 の「セルが生きている間に Summer の発行」の帰結） |
    | W26 | `AC12(c)` N1 の理由が `Failed` | 同じ |
    | W27 | `:698` の完了が 120 frame で未完了 | 同じ（上限まで Pending の側） |
    | W28 | `AC6(e) later` 後の `Remove(P)` が正常に戻った | 同じ |
    | W29 | `:1003` の `Remove(P)` が 120 frame で未完了 | 同じ |
    | W30 | 期待したログ（`ss2 cell release fault after a canceled wait`）が出ない | 形が違う: patch は再入で remover を呼ばない形なので、`:440` の 2 回目の呼び出しの待ちは成り立たず、門を開ける前に test が抜ける。報告された message は終わりの `LogAssert` の検査で、`:440` の `Assert.Fail` の message は XML に残っていない |
    | W31 | `AC6(e')` 終端の継続からの `Remove(P)` が確定の前に決着した | 同じ（確定を個体の終端だけにした帰結） |

  - 「形が違う」の行は、どれも名指しの test の中で、入れた誤りの帰結として落ちた（patch を外した限定 run では同じ test が Passed）。凍結した言明・判定定義の意味は変えない読みなので、判定は担当が決めた。
- 判定必須のうち未実行: なし（§5.4 に T3（実機・操作・目視の条件）は無い）。
- 検証の後に head が変わった場合の再利用: なし（判定 C の後に head は変わっていない）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: W30 の `:440` の `Assert.Fail` の message（XML に残らない）。独立レビュー（C' の前半）は判定 C の前に済んでいない（§0 の引継ぎ票が判定 C を先にした）。独立レビューが head を変える指摘を出したら、§7 の限定 run と patch の run は flow.md の「限定 run と patch の run の再利用」で点検する。
- 担当・モデル: 判断担当と実行担当は同じ session（Claude（Anthropic）の desktop の session。B・発見 C の 1 巡目・2 巡目と別の新しい session）。patch を書いた subagent 3 本は同じ model の新しい文脈。同じ系列で、B と共通の盲点がありうる。

### 判定 C の再利用の点検（新しい head `09d6cb51`、2026-12-17）

- 種別: 判定（検証の後の head の変更）。元の head `271c5204`（判定 C の run を取った head）、新しい head `09d6cb51`（C' 1 巡目の R1 の修正）。引き継いだ commit `6cc6e7cf`（`09d6cb51` から HANDOFF だけの差分）。
- **結論: 新しい head で GO を保つ。** 限定 run は新しい head で全部 Passed、patch 31 件は全部が新しい head で取り直して赤か、再利用の点検を満たす元の run で赤、AC15 は対象の file が変わっていない（`D` に無い）ので元の結果のまま。
- `D`（`git diff --name-only 271c5204 09d6cb51 -- . ':!docs'`）: `SceneDirector.TreeClosure.cs`（`CanAttachUnder`・`IsUnder`・`DepthOf` の 64 段の打ち切りの撤去。+5 / -6）と `SceneTreeClosureTests.cs`（`DeepChain_ClosesAndRejectsBeyondAnyFixedDepth` の追加。+50 / -0、1 hunk で既存の method・helper に変更なし）。
- 限定 run（手順 2、`c-judge2-limited`、§7 の判定 C と同じ filter）: step `passed`・exit 0、自然終了、compile error 0。root の result は Passed、235 / 235（failed・skipped・inconclusive 0）。元の run の 234 件は全部在り Passed で、足した `DeepChain_ClosesAndRejectsBeyondAnyFixedDepth` が 1 件増えた。
- patch の run（取り直しの 24 件、`c-judge2-W<n>`）: どれも新しい head に当て、名指しの method を含む class だけを流し、後に clean に戻した。24 件とも compile error 0、自然終了、名指しの test が Failed。失敗の message は元の head の run と同じ（`SceneTreeClosureTests` の `Within` の行番号は test の追加で 50 行ずれた）。§7 の判定 C の表の「形が違う」の読みも同じ。
- 足した名指しの test と、それに対する patch: なし（`DeepChain_ClosesAndRejectsBeyondAnyFixedDepth` は §5.3・§5.4 の名指しではなく、限定 run の class に入るので限定 run で Passed を見た）。
- patch ごとの扱い:

| patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| W1 | AC1 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_WaitsChild_AfterDeadline` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W2 | AC1 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_WaitsChild_LineageOnlyAdmission` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W3 | AC1 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_WaitsChild_AdmittedInPreLoadedEvent` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W4 | AC2 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_WaitsGrandchild` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W5 | AC3 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent` | `09d6cb51` | 当て直して取り直し | 点検 1（`SceneDirector.TreeClosure.cs`）。元の patch は修正で消えた `depth` の変数を使うので当たらない。`depth == 0 && node.IsClosing` を同じ意味の `node == parent && node.IsClosing` に書き直した（変えた hunk はこの 1 行で、`Lineage` の印の判定を外す hunk と `Instances.cs` の hunk は同じ）。言明（直接の親の `IsClosing` だけを見る）は変えていない。元と書き直しの両方を取り直しの bundle に入れた |
| W6 | AC3 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ClosingSubtree_RejectsBoundAndNameOnlyAdds` | `09d6cb51` | 取り直し | 点検 1〜3 は満たすが点検 4: R1 の違反根拠は N1（AC3・AC11）と、64 段より深い世代を待たずに `Remove(P)` が完了する N2 の順。この patch の受け入れ条件がそれに当たる |
| W7 | AC3 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.RemoveFromPreLoadedEvent_DoesNotSpawnIncrementalChild` | `09d6cb51` | 取り直し | 点検 1〜3 は満たすが点検 4: R1 の違反根拠は N1（AC3・AC11）と、64 段より深い世代を待たずに `Remove(P)` が完了する N2 の順。この patch の受け入れ条件がそれに当たる |
| W8 | AC3 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ClosingParent_RejectsFromPreUnloadingEvent` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W9 | AC3 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.NameOnlyAddAfterNextGeneration_BindsToNextGeneration` | `09d6cb51` | 取り直し | 点検 1〜3 は満たすが点検 4: R1 の違反根拠は N1（AC3・AC11）と、64 段より深い世代を待たずに `Remove(P)` が完了する N2 の順。この patch の受け入れ条件がそれに当たる |
| W10 | AC4 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.SameNameNextGeneration_AfterRelease_RemoveDoesNotWait` | `271c5204` | 再利用 | 点検 1〜4 を満たす（patch は `D` の file を触らない。名指しの test の file の変更は新しい method 1 件の追加だけで削除 0、既存の method・SetUp・helper に変更なし。`D` に test の入力・runner の file は無い。R1 の違反根拠にこの受け入れ条件は無い）。手順 4: `SceneDirector.Unloading.cs` の解放と終端の順だけを変える。test の木は 2 段で、修正（64 段の打ち切りの撤去）は 64 段未満の鎖では同じ結果を返すので、誤りから assert（次の世代の Factory の時点の解放の記録）までの経路に届かない |
| W11 | AC4 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.SameNameNextGeneration_AfterRelease_RemoveDoesNotWait` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W12 | AC5 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.CleanupFaults_NormalRemoval_ContinueLoggedOnce` | `271c5204` | 再利用 | 点検 1〜4 を満たす（patch は `D` の file を触らない。名指しの test の file の変更は新しい method 1 件の追加だけで削除 0、既存の method・SetUp・helper に変更なし。`D` に test の入力・runner の file は無い。R1 の違反根拠にこの受け入れ条件は無い）。手順 4: `SceneDirector.Unloading.cs` の hook の例外の投げ直しだけ。test の木は 2〜3 段で、修正の走査は同じ結果を返す。経路（hook の例外 → 撤去の flow → ログ・`Remove(P)`）に届かない |
| W13 | AC5 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.CleanupFaults_CancelCleanup_ContinueLoggedOnce` | `271c5204` | 再利用 | 点検 1〜4 を満たす（patch は `D` の file を触らない。名指しの test の file の変更は新しい method 1 件の追加だけで削除 0、既存の method・SetUp・helper に変更なし。`D` に test の入力・runner の file は無い。R1 の違反根拠にこの受け入れ条件は無い）。手順 4: `SceneDirector.Unloading.cs` の取消の掃除の例外の投げ直しだけ。W12 と同じ理由 |
| W14 | AC5 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.CleanupFaults_NormalRemoval_ContinueLoggedOnce` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W15 | AC6 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.ChildReleaseFailure_ParentEnds_ChildQuarantined` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W16 | AC6 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.ChildReleaseFailure_ParentEnds_ChildQuarantined` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W17 | AC6 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.ChildReleaseFailure_ParentEnds_ChildQuarantined` | `271c5204` | 再利用 | 点検 1〜4 を満たす（patch は `D` の file を触らない。名指しの test の file の変更は新しい method 1 件の追加だけで削除 0、既存の method・SetUp・helper に変更なし。`D` に test の入力・runner の file は無い。R1 の違反根拠にこの受け入れ条件は無い）。手順 4: `SceneDirector.Unloading.cs` の `RemoveSceneCore` で部分木の解放の失敗の後に戻るだけ。部分木の数えは 2 段の木で修正の前後に同じで、経路に届かない |
| W18 | AC6 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.ChildReleaseFailure_ParentEnds_ChildQuarantined` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W19 | AC6 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.ReclaimAfterReleaseFailure_DoesNotRetry` | `271c5204` | 再利用 | 点検 1〜4 を満たす（patch は `D` の file を触らない。名指しの test の file の変更は新しい method 1 件の追加だけで削除 0、既存の method・SetUp・helper に変更なし。`D` に test の入力・runner の file は無い。R1 の違反根拠にこの受け入れ条件は無い）。手順 4: `SceneDirector.FailedLoadCleanup.cs` の回収の最後のやり直しだけ。やり直しの対象を選ぶ `IsUnder` は修正で打ち切りが外れたが、test の木は 2 段で同じ結果を返す |
| W20 | AC7 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.DisposeDuringDrain_DirectorClosed` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W21 | AC8 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.LateActiveChild_StabledAwaitsParentRemoval_Converges` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W22 | AC8 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.RemoveWaitCanceled_DrainContinues` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W23 | AC9 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_WaitsChildOwnedByOtherRemoval` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W24 | AC10 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_ConsumesPendingOfIncrementalAndAutoAncestor` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W25 | AC11 | `OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.SeasonSwitch_SingleRemove_DrainsBranch` | `09d6cb51` | 取り直し | 点検 1〜3 は満たすが点検 4: R1 の違反根拠は N1（AC3・AC11）と、64 段より深い世代を待たずに `Remove(P)` が完了する N2 の順。この patch の受け入れ条件がそれに当たる |
| W26 | AC12 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.JoinedNecessaryChild_SiblingFault_EndsParentRemoved` | `271c5204` | 再利用 | 点検 1〜4 を満たす（patch は `D` の file を触らない。名指しの test の file の変更は新しい method 1 件の追加だけで削除 0、既存の method・SetUp・helper に変更なし。`D` に test の入力・runner の file は無い。R1 の違反根拠にこの受け入れ条件は無い）。手順 4: `SceneDirector.FailedLoadCleanup.cs` の終わりの理由の決定だけ。経路（回収の理由 → N1 の `End.Reason`）に修正の走査は無い |
| W27 | AC3 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ClosingSubtree_SynchronousReentry_NoEarlyOrLostCompletion` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W28 | AC6 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.SubtreeReleaseResult_StableOnReawaitAndAncestor` | `271c5204` | 再利用 | 点検 1〜4 を満たす（patch は `D` の file を触らない。名指しの test の file の変更は新しい method 1 件の追加だけで削除 0、既存の method・SetUp・helper に変更なし。`D` に test の入力・runner の file は無い。R1 の違反根拠にこの受け入れ条件は無い）。手順 4: `SceneDirector.Instances.cs` の終わった世代への `Remove` の返し方だけ。部分木の結果の集合は 2 段の木で修正の前後に同じで、経路に届かない |
| W29 | AC9 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.OverlappingDrains_ChildAndParent_BothCompleteInOrder` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |
| W30 | AC11 | `OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.SeasonSwitch_CanceledWaitThenReleaseFailure_DoesNotIssueNext` | `09d6cb51` | 取り直し | 点検 1〜3 は満たすが点検 4: R1 の違反根拠は N1（AC3・AC11）と、64 段より深い世代を待たずに `Remove(P)` が完了する N2 の順。この patch の受け入れ条件がそれに当たる |
| W31 | AC6 | `OneStarMaker.Tests.SceneSystem.SceneRemovalFailureTests.SubtreeReleaseResult_CrossPhaseFailure_SettledBeforeReturn` | `09d6cb51` | 取り直し | 点検 1（patch が `SceneDirector.TreeClosure.cs` を触り、それが `D` に在る）。同じ bytes が新しい head に当たった |

- 使用した evidence bundle: 取り直しの run は新しい bundle（§0 の案内の「取り直しの bundle」）。再利用した 7 件は元の bundle のまま。
- 実行したコマンド: 検証用の checkout（`osm-v/ss2m1`、HEAD `09d6cb51`、clean）で `watch-unity-run.ps1`（`-WithGraphics` なし。§7 の判定 C と同じ）。他の Unity の process が無い事を起動の前に確かめた。
- 未確認事項: W30 の `:440` の `Assert.Fail` の message（元の run と同じく XML に残らない）。
- 担当・モデル: §7 の判定 C と同じ session（Claude（Anthropic））。B・発見 C・C' と別の session。

### 判定 C の再利用の点検（新しい head `0590cbf1`、差し戻し 4 巡目の後、2026-12-17）

- 種別: 判定（検証の後の head の変更）。新しい head `0590cbf1`（全回帰ゲートで落ちた描画の test の書き直し）。引き継いだ commit `dc7ab022`（`0590cbf1` から HANDOFF だけの差分）。
- **結論: 新しい head で GO を保つ。** 限定 run は新しい head で取り直して全部 Passed。patch の run は 31 件とも再利用（新しい head の差分は test の側の file だけで、点検 1〜4 を満たす）。AC15 の対象の file は変わっていない。
- `D`（run を取った head からの累積）:
  - `09d6cb51` 起点（取り直した 24 件）: `SampleGame/Tests/Rendering/Vfx/SeasonMajorEventPlayTests.cs`（+16 / -8）と `.Scenes.cs`（+14 / -0）だけ。製品の file は無い。
  - `271c5204` 起点（再利用した 7 件）: 上の 2 file に、前回の点検で読んだ `SceneDirector.TreeClosure.cs`・`SceneTreeClosureTests.cs` を加えた物。
- 限定 run（手順 2）: 1 回目（`c-judge3-limited`）は 235 / 235 Passed だが、runner が `unity.log` を読めず（「別の process が使用中」）step が `failed`・exit 1 で、成功証拠にしない（実行基盤の不成立。test の結果ではない）。同じ head・同じ filter で 1 回取り直した（`c-judge3-limited2`）: step `passed`・exit 0、自然終了、compile error 0、root の result は Passed、235 / 235（failed・skipped・inconclusive 0）。test の集合は `09d6cb51` の限定 run と同じ。
  - **重ねの記録:** 取り直しの起動の時点で、別の worktree（`s4-3b-3-compat-policy-a9d37b`）の窓のある Editor（22:34:44Z 起動、Hub から）とその import worker・`unity command eval` が動いていた。起動の前の確認で数を見たが止めずに起動した（担当の手落ち）。他の Unity は止めていない。重ねは資源の規則で、取り直しの run は自然終了・step passed で終わったので、証拠として使う。1 回目の `unity.log` の読み取りの失敗がこの Editor の起動と関係するかは確かめていない。
- patch ごとの扱い（全部 `再利用`）:

| patch | 受け入れ条件 | run を取った head | 扱い | 理由 |
|---|---|---|---|---|
| W1〜W9（W5 は当て直しの `W5r`）・W11・W14〜W16・W18・W20〜W25・W27・W29〜W31 の 24 件 | §5.4 の各行 | `09d6cb51` | 再利用 | 点検 1: patch の file（製品）は `D` に無い。点検 2: 名指しの test を定義する file は `D` に無い。点検 3: `D` の 2 file は `SeasonMajorEventPlayTests`（partial）の test と、その class の中の helper（`SessionScenes`）だけで、名指しの test の基底・SetUp・共有の helper・data・asmdef ではない（`DistanceSeasonIntegrationTests` と同じ test assembly だが、その class から参照されない）。runner の入力は無い。点検 4: 修正の元（§7 の全回帰ゲートの不成立）は受け入れ条件を違反根拠に挙げていない（§4.6 の 1 行目の変更で前提が古くなった test）。`D` が test の側の file だけなので手順 4 は要らない |
| W10・W12・W13・W17・W19・W26・W28 の 7 件 | §5.4 の各行 | `271c5204` | 再利用 | 前回の点検（`09d6cb51` の節）の点検 1〜4 と手順 4 の判断に、今回の `D` の増分（上の 2 file）は届かない。増分は test の側だけで、上の行と同じ理由で点検 2〜4 を満たす |

- 使用した evidence bundle: 取り直した限定 run は新しい bundle（§0 の案内の「取り直しの bundle（0590cbf1）」の節）。patch の run は前の 2 つの bundle のまま。
- 未確認事項: なし（W30 の注記は前の節のまま）。
- 担当・モデル: §7 の判定 C と同じ session（Claude（Anthropic））。

### 全回帰ゲート

- 状態: **通過（`0590cbf1`。owner の決定で、2 回目は 1 回目に落ちた class に範囲を絞った）**。
- **2 回目（範囲を絞った流し直し、2026-12-17）:**
  - owner の決定: 「全回帰ゲートは流石に落ちた分でいいのでは」（2026-12-17、進行役の session（Phase B 実装）が伝えた owner の発言）。flow.md の「落ちた時」は新しい最終の head で全件を流し直す規則で、範囲を絞るのはその例外なので owner の決定として記録する。理由: 1 回目（`218cf849`、全 EditMode・描画あり、4436 件）で落ちたのは 1 件だけで、そこから最終の head までの差分は、落ちた test の class とその helper の 2 file（`SampleGame/Tests/Rendering/Vfx/SeasonMajorEventPlayTests.cs`・`.Scenes.cs`）と文書だけ。製品と framework は変わっていない（`git diff --name-only 218cf849 75af5a86 -- . ':!docs'` がこの 2 file だけ）。
  - 流した head: `75af5a86`（implementation head `0590cbf1` から HANDOFF だけの差分）。検証用の checkout `osm-v/ss2m1`（detached、clean）。起動の前に他の session の Unity（batch の 1 本と import worker）が終わるのを止めずに待ち（約 90 秒）、Unity の process が 0 の事を確かめてから起動した。
  - コマンド: `pwsh tools/Harness/watch-unity-run.ps1 -Filter 'SampleGame.Tests.Rendering.Vfx.SeasonMajorEventPlayTests' -WithGraphics -OutputRoot TestResults/c-gate2-75af5a86`。step `status=passed`・`exitCode=0`、compile error 0、自然終了（`forcedStop` 偽、見張りの理由 `runner-exited`）。XML: total 6 / passed 6 / failed 0 / skipped 0 / inconclusive 0、root の result Passed。1 回目に落ちた `SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected` を含む 6 件が Passed。
  - 受容した既知の失敗: なし。所要時間: 約 1.3 分。生の結果は検証用の checkout の `TestResults/c-gate2-75af5a86`。
- **1 回目（全件、不成立）:** 以下。受容できない failed 1 件で B へ戻した（差し戻し 4 巡目）。
- 流した head（最終の head）: `218cf849`（implementation head `09d6cb51` から HANDOFF だけの差分）。検証用の checkout `osm-v/ss2m1`（detached、clean）。起動の前に他の Unity の process が無い事を確かめた。
- コマンド: `pwsh tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot TestResults/c-gate-218cf849`（空 filter の `run-tests.ps1 -WithGraphics`）。step `status=failed`・`exitCode=1`、`failure` は「失敗したテストがあります」「XML root result が Passed ではありません」の 2 行、compile error 0。XML: total 4436 / passed 4378 / failed 1 / skipped 57 / inconclusive 0、root の result `Failed(Child)`。skipped 57 は `[Explicit]` 等の Player・Build の end-to-end と計測の test（`StreamingPolicyMeasurementTests`・`ContentUnit*Cases`・`PlayerKindEndToEndTests`・`PlayerOverlayEndToEndTests`・`OverlayFromLocalEditsR8Tests`）。
- 失敗: `SampleGame.Tests.Rendering.Vfx.SeasonMajorEventPlayTests.SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected`（`:243`）。message「前提不成立: Session の unload の開始の次のフレームに Season の unload が始まっていない」。test は base から変わっていない。test は Event をロード中（窓の外）のまま旧い `UnloadScene(Session)` を出し、次のフレームに Season が外れている事を前提として言明する。SS-2 では §4.6 の 1 行目（Active な親への旧い Unload は部分木の drain の後に戻る。変える）と §4.2 の順（ロード中の子孫が Active か終端になるまで待ち、その後に部分木を 1 回の 3 相で外す）により、Season は Event の決着まで外れない。したがってこの slice の凍結した変更が言明を変えた test で、§5.2 の表に無かった（描画を要するので `AssumeGraphicsSupported` で、`-WithGraphics` なしの B の T1 と判定 C の run では走らなかった）。flow.md の既知の失敗の受容の 1（今回の受け入れ条件の変更そのものによる）に当たり、受容できない。§5.2 の「表に無い言明の変化は §4.6 と照合する」により、§4.6 の行に当たるので Phase A ではなく B の書き直し。
- 終了の確認: XML の完成（22:16:24Z）の後、120 秒の猶予を過ぎても Unity が終わらず、見張りが停止規則どおりに自分の run の Unity（PID 9688、親は runner の pwsh）だけを止めた（既知の終了 stall。`forcedStop`・`stopConfirmed`・`runnerExitedAfterStop` が真、`stall-note.json` あり）。flow.md の例外で止めた run も自然終了と同じに読めるが、failed 1 で不成立は変わらない。
- 受容した既知の失敗と結んだ課題: なし。
- 所要時間: 起動から終わりまで約 52 分（XML の完成まで 49 分）。担当・モデル: 判定 C と同じ session（Claude（Anthropic））。生の結果は検証用の checkout の `TestResults/c-gate-218cf849`（XML・`unity.log`・`step.json`・`watch-summary.json`・`stall-note.json`）。

## 8. Phase C'

### 1 巡目（2026-12-17、対象 base / head `2d0a6ad7` / `271c5204`、引き継いだ commit `ed53203a`）

- 入力: §0 の C' blind bundle（独立レビュー）と、それに判定 C の evidence bundle を加えた物（証拠の監査）。どちらも Artifact Storage から fetch した写しを加工せずに渡し、head の `git archive`（Runtime の SceneSystem、Tests の Scene、SampleGame、Architecture の 2 文書、AGENTS.md）と規則の写しを足した。発見 C・判定 C の所見、§5.6、§6 の差し戻しの記録、PR は渡していない。blind の注記: 凍結した計画（revision 4）の本文と diff の中の test のコメント 2 か所が、改訂の理由として発見 C の F1・F2 と外部実装レビューの P1-2 を名指しする（凍結文と固定差分なので加工していない）。
- 担当・モデル: 独立レビューと証拠の監査は、別々の新しい Codex CLI の session（OpenAI `gpt-5.6-luna`、effort medium、静的。テストの再実行なし）。B・発見 C・判定 C（どれも Anthropic）と別系列。進行役（bundle の作成・指摘の採否）は Anthropic の新しい session で、判定 C の記録を読んでいるので、レビュー自体はしていない。
- 独立レビュー: **完了（阻害 1 件）**。
  - **R1（阻害・採る）:** `SceneDirector.TreeClosure.cs` の `CanAttachUnder`（`:215`）・`IsUnder`（`:260`）・`DepthOf`（`:288`）が祖先の鎖を `depth < 64` で打ち切る。§2.1 N1 は「判定は直接の親だけでなく祖先の鎖の全部を見る」。順序: 65 段を超える親子の鎖を作り、最上位 P の `Remove` の drain の間に最深の世代の下へ `AddChild` を出すと、閉じ始めた P が走査に入らず受理される。部分木の数え（`IsUnder` を使う `:356`・`:420`・`:484`・`:798` ほか）からも 64 段より深い世代が漏れ、`Remove(P)` がそれらの終端の前に完了しうる。進行役が code で上限を確かめた（base には無く、SS-2 で足した）。凍結条件の明示の文言に対する反例なので blocker の基準を満たす。B へ戻す。
  - 他に確かめた事（担当の答え）: §5.3 の名指しの test の在処、head の T1（630 / 630、自然終了）と T0（errors 0）、`SceneState` 14 値・`#nullable enable`・`record`・`Task.Delay` / `Thread.Sleep`・Runtime の `UnityEditor` 依存に違反なし、SampleGame の `TearDownActiveBranchAsync` が捕捉した個体を remover へ 1 回渡す形。
- 証拠の監査: **未完了（担当の答えは FAIL。阻害 1 件を進行役が不採用にし、C' の 2 巡目で担当が確認するまで未解決）**。限定 run（234 / 234、自然終了、§5.3 の 18 class を含む filter）、W1〜W4・W6〜W31（patch が言明どおり・名指しの test が Failed・誤りの帰結）、AC15 の機械検査は妥当とした。
  - **E1（担当は阻害。不採用）:** W5 の名指しの test の失敗が `Rejected` の期待に対して `NotReady` で、「受理された」と断定できない、という指摘。**C' 用決定記録（2026-12-17、版 1）:** 不採用。`SceneRequestStatus.Rejected` は発行の呼び出しの中（`SceneDirector.Instances.cs:264`〜`:291` の `Rejected(...)`、受理の前）でしか決まらず、`NotReady` は「受理された後、Ready に達せずに終わる事が確定した」状態（`SceneRequest.cs:13`〜`:28`）。したがって `NotReady` は `AddChild(N, "Y")` が受理された事を示し、§5.4 の W5 の観測（受理される）と一致する。凍結条件の意味・合否は変えない読みである。
- 残存リスク・見られなかった範囲: どちらの担当も静的に読んだだけで、答えは短い（独立レビュー 約 4 分）。独立レビューは R1 以外の待ちの有限性・二重解放の経路を個別に列挙していない。Codex luna は規則・事実の読み違いの blocker を出す事がある（E1 がその例）。
- 突き合わせ: 下の「判定 C と証拠の監査の所見の突き合わせ」。

### 2 巡目（2026-12-17、対象 implementation head `09d6cb51`、引き継いだ commit `b5c6d48b`。記録の時点の branch の先は `6cc6e7cf`）

- 入力: 1 巡目と同じ blind 入力（packet を再利用）に、修正差分 `271c5204..09d6cb51`（SS-2 の HANDOFF を除く）、C' 用決定記録 版 1（R1・E1 の結論と理由だけ）、新しい head の T0・T1（`b4-t1-run1`、631 / 631）と R1 の赤の確認の run（`b4-r1-red`）を足した bundle（§0 の案内）と、新しい head の `git archive`。発見 C の 3 巡目の記録と §6 の差し戻しの記録は渡していない。
- 担当・モデル: 1 巡目と同じく、別々の新しい Codex CLI の session（`gpt-5.6-luna`、effort medium、静的）。独立レビュー 2 巡目、E1 の決定の確認、R2-1 の決定の確認の 3 本。
- 独立レビュー: **完了（未解決の阻害なし）**。
  - **R1: 解消。** 3 つの走査の打ち切りが全部外れた。`ParentCore` は `BindParent` で一度だけ設定され、後から変わらないので循環は作れない（担当が source で確かめた）。足した test は 140 段の鎖で拒否・drain・終端の順・要求 0・生きた世代 0 を言明し、製品が前の head のままの run（`b4-r1-red`）で `Rejected` の期待に対して `NotReady`（受理）で赤。新しい head の T1 は 631 / 631（自然終了、failed 0）、T0 は errors 0。
  - **R2-1（担当は阻害。不採用、後続へ）:** `SceneDirector.Instances.cs` の `GroupRootOf`（`:599`）に `depth < 32` の打ち切りが残る、という指摘。**C' 用決定記録（版 2）:** 阻害として採らない。理由: (1) base `2d0a6ad7` に同じ形で在り、SS-2 は変えていない。(2) 使う所は Ready の前の需要の評価（`ExtendLineage`・`EvaluateOnce`・`EvaluateDemand`）だけで、N1 の受理（`CanAttachUnder`）にも S1 の部分木の数え（`IsUnder`）にも使わず、閉じ始めた親で止まる時も何も結ばない。(3) N1・S1 が破れる具体的な順序が示されていない。(4) `SceneResource.Parent`（data の定義）を名前で引くので、上限は定義の循環の保護も兼ね、外すなら循環の検査と一緒に決める。**指摘した担当（新しい session）が決定に同意した**（「決定に同意し解消（後続へ）」）。後続の入力: Scene System program の SS-5（構造の整理）で、`GroupRootOf` の段数の上限と `SceneResource` の親の定義の循環の検査を合わせて扱う。
- 証拠の監査: **E1 は解消**（指摘した担当が決定記録 版 1 に同意した。`Rejected` は `Admit` の受理の前の判定でしか返らず、受理された要求だけが世代を作り、`NotReady` はその個体が Ready の前に終わった時に決まる、と source で確かめた）。これで `271c5204` の判定 C の証拠への監査に未解決の阻害は無い。新しい head への再利用の点検（§0 の (2)）の後の証拠の監査（(3)）は未。
- 残存リスク・見られなかった範囲: 静的なレビューだけ（テストの再実行なし）。2 巡目は修正差分と、その影響経路を中心に見た。同じ種類の固定の上限は、SceneSystem の source で `GroupRootOf` のほかに担当は挙げていない。


### 新しい head（`09d6cb51`）への証拠の監査（2026-12-17、引き継いだ commit `1b7737d0`）

- 入力: 判定 C の evidence bundle の 1 本目（元の head `271c5204`、3 本目の版）と 2 本目（新しい head の取り直しの bundle。`runs.zip` は展開した写しを足した。展開しただけで、`runs-index.txt` の hash と担当が照合した）、§7 の判定 C の再利用の点検の記録のうち事実の部分（`D` と patch ごとの扱いの表。「結論」の行と §7 の判定 C の表は除いた）、1・2 巡目と同じ blind 入力、新しい head の source。
- 担当・モデル: 新しい Codex CLI の session（`gpt-5.6-luna`、effort medium、静的）。監査と、E2-1 の決定の確認の 2 本。
- 結論: **PASS**（E2-1 の決定の確認の後に担当が更新した）。担当が確かめた事: 新しい head の限定 run（235 / 235、自然終了、§5.3 の 18 class、filter は元と同じ）、取り直しの 24 件（名指しの test が Failed、compile error 0、強制停止なし、失敗が誤りの帰結）、W5 の当て直し（`W5r` は hunk 1 行だけを同じ意味に書き直し、言明を変えない）、再利用の 7 件（W10・W12・W13・W17・W19・W26・W28 は点検 1〜4 と手順 4 を満たす）、31 件の照合の漏れなし、足した test（`DeepChain_…`）に patch が無い扱い。
  - **E2-1（担当は阻害。不採用、担当が同意）:** 取り直しの run の記録（`run-log.jsonl`）に run ごとの head の SHA と patch の hash が無く、driver の `ExpectedHead` の既定値が元の head なので、新しい head に同じ bytes を当てた結果と確定できない、という指摘。**C' 用決定記録（版 3）:** 阻害として採らない。生の証拠で結合が成り立つ: (1) stack の `SceneDirector.TreeClosure.cs` の行番号が、取り直しの 23 件と限定 run の全部で元の run より 1 小さく、修正で 1 行減った新しい head の行に合う（例 `:313` → `:312` は `RunSubtreeClosePlan(plan);`）。(2) `SceneTreeClosureTests` の run の XML に、新しい head の test の file にしか無い `DeepChain_…` が在り、経路に触れない patch の run では Passed（製品に 64 段の打ち切りが無い）。(3) `W5r` の文脈は修正の後の走査で、元の head に当たらない。(4) W30 は run の記録で W29 と W31 の間に在り、driver は 1 回の起動の中で patch ごとに HEAD を同じ値と比べる。(5) driver が当てた directory の patch は元の bundle の patch と SHA-256 が全部一致（進行役が照合）。**指摘した担当（新しい session）が決定に同意した。** 後続の入力: 判定の driver の記録に、run ごとの head の SHA と patch の hash を残す（ワークフローの改善。凍結条件の合否は変えない）。
- 残存リスク・見られなかった範囲: 静的な監査で、テストの再実行はしていない。patch の hash の一致（決定記録の 5）は packet の外の原 source で進行役が照合した。

### 判定 C と証拠の監査の所見の突き合わせ（2026-12-17）

- 突き合わせた物: §7 の判定 C（元の head の GO、patch 31 件の表と「形が違う」の読み、未確認事項）と判定 C の再利用の点検（新しい head）、この節の C' の証拠の監査（元の head の 1 巡目と、新しい head）。どちらも記録の後に初めて並べた。
- 結論: **食い違いなし。** 両方とも、§5.3 の限定 run が全部 Passed、§5.4 の patch 31 件が全部名指しの test で赤（元の head の 7 件の再利用を含む）、AC15 の機械検査が期待どおり、で凍結条件を満たすとした。
  - W5: 判定 C は `NotReady` を「受理された」と読み、監査の E1 は同じ観測を疑ったが、決定記録 版 1 で同じ読みに揃い、担当が同意した。
  - 判定 C が「形が違う」とした W1・W3・W4・W12・W13・W19・W25・W30 は、監査も 1 巡目で、入れた誤りの帰結として妥当とした（どれも疑義なし）。
  - 判定 C の未確認事項（W30 の `:440` の `Assert.Fail` の message が XML に残らない）は、監査も W30 を妥当とし、新しい阻害の根拠は出ていない。残存リスクとして残す。
  - 監査だけが挙げた E2-1（driver の記録の項目）は、決定記録 版 3 で閉じ、後続の改善に送った。判定 C の結論には影響しない。
- 未解決の阻害の指摘: なし。後続の入力: R2-1（SS-5、`GroupRootOf` の段数の上限と `SceneResource` の親の定義の循環の検査）、E2-1（判定の driver の記録の項目）。


### 差し戻し 4 巡目（`0590cbf1`）の修正差分と取り直した証拠の証拠の監査（2026-12-17、引き継いだ commit `75af5a86`、記録の時点の branch の先は `ca3f4f21`）

- 入力: 判定 C の bundle 3 本（3 本目は新しい head の限定 run 2 回。`runs.zip` は展開した写しを足した）、修正差分 `09d6cb51..0590cbf1`（test の 2 file だけ）、実装の担当が書き直した test の class を描画ありで流した run 2 回（`b5-vfx-ac9`・`b5-vfx-ac9-2`）の写し、§7 の判定 C の再利用の点検（`0590cbf1`）の事実の部分（`D`、限定 run の取り直しの経過と他の Unity との重なりの記録、patch ごとの扱い。「結論」の行は除いた）、前の C' と同じ blind 入力、新しい head の source。経緯は「base から在る描画の test 1 件が全回帰で落ち、製品を変えずに test だけを書き直した」の事実だけを渡し、§7 の全回帰ゲートの記録・発見 C の 4 巡目は渡していない。追加入力は stage し、取得案内は §0。
- 担当・モデル: 新しい Codex CLI の session（`gpt-5.6-luna`、effort medium、静的）。
- 結論: **PASS**（阻害・後続の指摘なし）。担当が確かめた事:
  - 修正差分: 製品の file は無い。書き直した test は AC9 の目的（Event が保留の後に終端、VFX と source が残らない、Event の Add 1 回、Season の終端 1 回）を保ち、§4.6 の 1 行目（旧い Unload は部分木の drain の後に戻る）に合う。足した helper は Season の PreUnloading の時点の Event の段を記録するだけで、他の観測を変えない。1 回目の書き直しの run は対象の test が Failed（5 / 6）、新しい head の run は 6 / 6 Passed。
  - 限定 run: 1 回目（`c-judge3-limited`）は XML が 235 / 235 でも step が failed・exit 1（runner が `unity.log` を読めない）で成功契約を満たさず、証拠にしないのが正しい。2 回目（`c-judge3-limited2`）は step passed・exit 0、自然終了、compile error 0、235 / 235、filter は元と同じ、§5.3 の名指しの test が全部 Passed。
  - patch の run 31 件の再利用: 累積の `D`（`09d6cb51` 起点は test の 2 file、`271c5204` 起点はそれに R1 の修正の 2 file）で点検 1〜4 を満たす。`D` の 2 file は名指しの test の入力に当たらず、同じ test assembly の `DistanceSeasonIntegrationTests` からも参照されない。31 件の漏れなし。
  - **E4-1（nit）:** 取り直しの限定 run の時に別の worktree の Unity が動いていた。採用した run は自然終了・step passed・全件 Passed で、同じ checkout の run でもないので、結果の読みは変わらない。
- 順序の注記: §7 の全回帰ゲートの 2 回目（`75af5a86`）は、この監査の前に流れた（flow.md は監査と突き合わせの後に流す）。この監査は head を変える指摘を出していないので、ゲートの対象の head は最終の head のまま変わらない。
- 残存リスク・見られなかった範囲: 静的な監査で、テストの再実行はしていない。全回帰ゲートの結果は入力にしていない（flow.md）。

### 判定 C と証拠の監査の所見の突き合わせ（差し戻し 4 巡目、2026-12-17）

- 突き合わせた物: §7 の判定 C の再利用の点検（`0590cbf1`）と、上の監査。
- 結論: **食い違いなし。** どちらも、新しい head の限定 run は 2 回目が証拠（1 回目は実行基盤の不成立）、patch の run 31 件は全部再利用できる、とした。監査の E4-1（他の Unity との重なり）は、判定 C が自分で記録した事実と同じで、どちらも結果の読みを変えないとした。
- 未解決の阻害の指摘: なし。後続の入力は前の突き合わせのまま（R2-1、E2-1）。

## 9. Phase D

未着手
