# Scene System の再設計: 利用者の契約を先に決め、SceneDirector をその契約に沿って分ける（A0 planning packet、revision 3）

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に `slice` の HANDOFF を切る）
- status: `A`（A0 revision 3。owner が 2026-12-14 に program として採用した（§12 の裁定）。外部の計画レビュー 1 巡目（対象 `af0166a2`）を反映し、2 巡目（対象 `01fa9505`）の指摘は SS-0〜SS-4 の設計入力・受け入れ条件として §9 に記録した。採否は §14。**採用は着手の指示ではない。実装キューではない**）
- branch: `claude/scene-system-program`（計画だけの branch。PR の base は `develop`。各スライスは自分の branch を `develop` から切る）
- 調査の base: `8199d89e`（`develop` の head、2026-12-14。[PR #285](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/285) のマージ後）。code の事実は全てこの base で読んだ。各スライスの着手時に head を取り直す
- implementation head commit: 該当なし（program）
- risk: スライスごとに決める。公開 API・所有者・寿命・並行処理を変える SS-1・SS-2・SS-4 は `high`。SS-3 も backend の公開面を変えるので `high`（SS-3 の Phase A で上げた）
- owner: root（依頼者）
- created: 2026-12-14
- expires: 2027-03-31、または §9 の各スライスの HANDOFF へ取り込まれた時点。期限時は owner が更新・廃止を判断する
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`（公開契約と責務の境界）、`21-scene-streaming.md`（Streaming の backend と Game 側の構成）、`docs/GOALS_AND_STRENGTHS.md`（寿命の契約の到達点）
- 関連: PR #285（要求と個体の寿命。この program の出発点）、[PR #282](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282)（アーキテクチャ評価の賭け 1）、[PR #281](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/281)（SceneDirector の test 用の入口。2026-12-20 に未マージで閉じた）、[STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md)、[SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md)（S-5）、[HLOD_PROGRAM.md](HLOD_PROGRAM.md)、[VERIFICATION_LAYERS_PROGRAM.md](VERIFICATION_LAYERS_PROGRAM.md)、[PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)
- 引継ぎ票:
  - 次の Phase・役割: SS-0（スパイク、PR #294。マージしない）、SS-1（PR #293、2026-12-16 にマージ）、SS-2（PR #302、2026-12-17 にマージ）、SS-3（PR #306、2026-12-17）、SS-4a（PR #312、2026-12-20）、SS-4（PR #308、2026-12-20）は済んだ。SS-1〜SS-4 の契約は `05-scene.md` §5.5・§5.13・§5.14 と `21-scene-streaming.md` へ harvest し、HANDOFF は削除した。K1a（PR #316）で寿命の中核を作り、K1b（PR #318・#320）で現行と比較した。この時点では、製品の寿命判断は `SceneDirector` が持っていた。K2a（PR #321）で見限りを中核へ足した。K2b（仮配線の測定、PR #325）は 2026-12-23 に `部分` で終えた（中核で公開面を動かせる所まで確かめた。Q1 は `未判定`）。owner は同じ日に、中核への置き換えを条件つきで続けると決めた（§9 の「K2b の結果と、その後の進め方」）。K2c（[PR #367](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/367)）で、製品の寿命の判断は `SceneKernel` の 1 か所になり、`SceneDirector` の旧い寿命の手順は消えた（§9 の「K2c の結果と残る判断」）。
  - 次の作業: **中核への置き換え（§9 の「次の作業」の 1〜8 と K2c）は終わった。K3（失敗した解放のやり直し）も終わった（PR #382）。SS-5 の残りも終わった（PR #385）。** 次の候補は K4、見限りの公開面で、入力は §9 の「K2c の結果と残る判断」の「owner が決める物」と「K3 の結果と残る判断」に在る。置き換えの経緯と根拠は §9 の「K2b の結果と、その後の進め方」に在る。着手は owner が決める（O-3）。
  - 引き継ぐ commit: この文書を含む計画 PR の最終 commit（tree の外で渡す）。
  - 必要な権限: なし（文書だけ）。
  - 停止規則: この文書の採用は、どのスライスの着手の指示でも、§4 の保証の変更の凍結でもない。§4.2 は向きであり、詳細な契約は各スライスの A3 が凍結する（O-2）。型名・引数・file の割りは各スライスの A1 が決める。
  - 引き渡さないもの: なし。

### 調査の方法と根拠の印

- 〔確認〕は起草の担当が code・文書を読んで確かめた事。〔調査〕は調査の担当 3 件（SceneDirector の内部、周辺のサブシステム、SampleGame の利用）の報告に依り、起草の担当は抜き取りで確かめた事。〔推論〕は推論。
- Unity の test と Build は実行していない。行数は `wc -l`、行番号は base `8199d89e` の物である。

## 1. 目的と利用者

- **目的:** Scene System 全体（通常の Scene 操作と Streaming）について、利用者から見た API と契約を確定し、SceneDirector が抱える責務をその契約に沿って分け、将来の Scene 遷移の拡張で寿命管理とロード機構を再び大きく作り直さずに済む構造にする（owner、2026-12-14）。
- **利用者:** (a) OSM で Scene を出し入れするゲーム開発者。画面の切替を書く人と、Streaming のように継続して追加・撤去する仕組みを書く人。(b) Scene System を変更する担当（人と AI）。(c) owner。
- **この program が答える上位の問い:** 「要求・個体・木の 3 つの寿命を Framework の契約にすれば、Game が今書いている追跡・待機・調停は移植せずに消せるか。その契約の上に、寿命・更新・描画・演出を混ぜない構造を、今の code から段階的に置けるか。」
- **保つ事:** 既存の 14 個の `SceneState` と遷移の所有者、Game → Framework の一方向、`IAssetManagement` 経由の資産、観測の契約（span の名前・stage・`osm.scenes` は足すだけ）、PR #285 が確かめた不変条件（I1〜I6）。
- **避ける事（owner の指定）:** Game の処理を Framework へそのまま移す事。行数の削減・class の数を目的にする事。使い道の無い拡張機構の先行実装。計画そのものの肥大。

## 2. 現況（base `8199d89e`）

### 2.1 公開面が 3 つの interface と具象に割れている

| 入口 | 持つ物 | 持たない物 |
|---|---|---|
| `ISceneController` | `AddScene` / `UnloadScene` / `SwitchScene` / `GoBack` / `ClearHistory`。戻りは `UniTask` だけ | 作用した個体、利用可能の到達、寿命の終わり |
| `ISceneOperations`（PR #285） | `BeginAdd` / `BeginUnload` / `Closed`。`SceneOperation` の `Request` と `Target`、`ISceneLifetime.Ended` | 取消の token・context・進捗・`afterOnLoadedTask`、利用可能（Ready）の到達、Switch と GoBack |
| `ISceneQuery` | 名前で引く `GetLoadedScene` / `IsSceneLoaded` / `IsSceneStable` | 個体の区別 |
| 具象の `SceneDirector` だけ | `OnSceneEvent`、`GetContentLoadRecord`、`SceneDirectorStreamingBackend` の constructor の引数 | — |

- `SceneBase` に注入されるのは `ISceneController` だけなので、追跡が要る Game は具象へ downcast する。`InGameSessionScene.cs:125` は `SceneController is not SceneDirector` なら例外にし、同じ物を 5 通りに渡す（`:133-143`。controller・query・operations・backend・終端の event）〔確認〕。
- `SceneEvent` は名前だけを運ぶ（`SceneEvent.cs:30`）。個体を区別したい購読者は自分で世代を数える〔確認〕。

### 2.2 要求の戻りの意味が一定でない

- **Add の戻りは利用可能を意味しない。** `AddSceneCore` は Stable の後に、保留の撤去の消費（`SceneDirector.Loading.cs:402-407`）と `CreateTransitionPlan` の実行（`:411-420`）までを同じ要求の中で await する〔確認〕。戻った時に個体がもう無い事があり、逆に Stable 後のフックの例外で要求が失敗しても個体は残る（`05-scene.md` §5.14）。
- **Unload の戻りは寿命の終わりを意味しない。** ロード中の相手には、取消を頼んで戻るか（`SceneDirector.Unloading.cs:98-104`）、保留を立てて戻る（`:106-108`）〔確認〕。直接の Unload が取消を頼んで戻った後、PreLoad のフックが token を見ずに正常に終わると、保留が無いので個体は Stable まで進んで残りうる〔調査・推論。test は未確認〕。
- **利用可能を表す型が無い。** あるのは名前で引く `IsSceneStable` と、名前だけの `Added` の event である。Game は捕捉した `SceneBase` の参照と `IsSceneStable` を毎 frame 照合して待つ（`SessionSeasonController.cs:373-394`）〔確認〕。
- `SceneOperation` の `Request` と `Target` は 1 度しか await できない（`ISceneOperations.cs` の型の comment）。

### 2.3 木の収束を Game が書いている

季節の枝を閉じる `TearDownActiveBranchAsync`（`SessionSeasonController.cs:317-363`）は、親の Unload の後に 3 種類の待ちを重ねる〔確認〕。

```csharp
await UnloadCapturedAsync(oldSeason, waitCts.Token);      // 親の Unload。戻りは寿命の終わりではないので event で待ち直す
await _registry.WaitAllIncomplete(waitCts.Token);         // Game が記録した発行済みの要求
await _tracker.WaitAllLive(waitCts.Token);                // Game が捕捉した個体（遅れて消える Lighting を含む）
if (_distance != null) await _distance.WaitDrainedAsync(waitCts.Token);   // 距離セルの要求と個体
```

この待ちを支える Game の code は、`IssuedSceneOperationRegistry`（286 行）、`SceneTerminalTracker`（215）、`SceneDirectorTerminalEvents`（93）、`ISceneTerminalEvents`（35）、`DistanceSceneOperations`（231）と、`SessionSeasonController` の中の decorator と捕捉（約 110 行〔調査〕）で、合わせて約 970 行ある。PR #285 は距離セルの分だけを Framework の寿命へ移し、companion・major Event・季節の源流は Game の台帳のまま残した（`05-scene.md` §5.14「扱っていない経路」）。

Framework の側は、親の撤去がロード中の子の終わりを待たない。現役の子だけを集めて 3 相で落とし、ロード中の子には回収の予約を付けて先へ進む（`SceneDirector.Unloading.cs:483-491`〔確認〕、`:296-303`〔調査〕）。親の要求が戻った後も子が残りうるので、Game が待ち直している。

### 2.4 Game が Framework の内部の順序に頼っている

調査で 12 件を拾った。1・2・6・7 は起草の担当も読んだ〔確認〕。残りは〔調査〕である。

| # | Game が前提にしている事 | 場所 |
|---|---|---|
| 1 | Add の戻りは Stable ではない | `SessionSeasonController.cs:380` |
| 2 | Unload はロード中だと保留して戻る | `SessionSeasonController.cs:407` |
| 3 | 親が Stable なら、子の Add は最初の await より前に辞書へ入る（だから await の前に捕捉する） | `MajorEventDriver.cs:89-96`・`:337` |
| 4 | Stable の処理は Add の await の中で走る（だから完了の通知先は捕捉の時点で付ける） | `MajorEventDriver.cs:94-95` |
| 5 | 季節の Scene は unload の開始と同時に `GetLoadedScene` から消える | `MajorEventDriver.cs:176-178` |
| 6 | `NecessaryAlways` の子の Removed は親の終端より遅い | `SessionSeasonController.cs:344` |
| 7 | `NecessaryAlways` の子の `OnStabled` は親の `OnLoaded` より先に走りうる（だから親の service を polling で待つ） | `PlayerScene.cs:151-158` |
| 8 | `OnLoaded` → UIView の追加 → Stable → `OnStabled` の順 | `InGameUI.cs:58` |
| 9 | 終端の event は `Removed` と `CancelCleanedUp` の 2 種だけ | `ISceneTerminalEvents.cs:7-12` |
| 10 | 同じ名前の個体は辞書の上で重ならず、終端は名前だけで照合できる | `SceneTerminalTracker.cs:56-64`・`:171` |
| 11 | `IsSceneLoaded` はロード中も true（だから Stable は状態を直接読む） | `SceneDirectorStreamingBackend.cs:59-66` |
| 12 | Loaded の通知より前に content の記録が付く | `SampleGameUnitPlayProbe.cs:510-511` |

この他に、`OnLoaded` の中で Add を await すると親のロード完了待ちと停止しうる、という注意が Game の comment にある（`InGameSessionScene.cs:151`）。これらは契約として書かれていないので、Framework の内部を変えると Game が黙って壊れる。

**分類（SS-3 で済んだ）。** 12 件は SS-3 で、契約（1・2・3・6・7・8）、不要（4・5・9・10・11）、残る（12。Framework の観測の口が無い事による。SS-5 の入力）に分けた。行ごとの示し方は [SS-3 の HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/27dd1b3b6908e51a5d0fa4cd630120e379d5b5fd/docs/handoff/SCENE_SYSTEM_SS3_ISSUER_MIGRATION.md) の §2.4。`InGameSessionScene` の「OnLoaded 中の AddScene は停止しうる」の comment は `IScenes` の remarks の参照に書き直した。

### 2.5 寿命の手順に、表示と遷移が入っている

- `LoadingDisplayType` は `AddScene` / `UnloadScene` / `SwitchScene` の引数で、Director が `ILoadingDisplay.Show` / `Hide` を要求ごとに inline で await する。Switch では Show の完了が取消の締切（PoNR）を兼ねる（`SceneDirector.Transitions.cs:134-143`）〔確認〕。
- Switch の手順は「Show → 旧 Scene の Unload → 新 Scene の Add → Hide」に固定されている（`:173-194`）〔確認〕。
- Add の手順の中から遷移が起動される。Stable の後に `CreateTransitionPlan` を呼び、返れば Switch を await する（`SceneDirector.Loading.cs:411-420`）〔確認〕。この override は test の外に 0 件である〔確認〕。
- `SceneState` の値にも表示が入っている。`Initializing` は UIView の ViewIn、`PreUnloading` は ViewOut を含む（`SceneState.cs`）。
- `ILoadingDisplay` の実装は SampleGame の `NullLoadingDisplay` だけで、`GoBack` / `ClearHistory` を呼ぶ Game の code は decorator の転送だけである〔確認〕。表示と履歴の契約は、実際の利用者に試されていない。

### 2.6 周辺が「名前 = 個体」と「全体で 1 つの安定」を前提にしている

| 接点 | 今の前提 | 場所 |
|---|---|---|
| AssetManagement | 資産の持ち主は `AssetOwner.Scene(名前)`。Scene の台帳も名前が key | `SceneBase.cs:156`〔確認〕、`AssetRegistry`〔調査〕 |
| UISystem | UIView の持ち主は名前。Director は具象の `UICommon` に依存する | `UICommon.cs:16`〔確認〕、`SceneDirector.cs:116` |
| UpdateSystem（PR #311 後に更新） | 終わっていない個体に撤去の所有があるか、状態が `Stable` でなければ、全体の新しい Element の活性化を待つ。解放失敗で終わった個体は数えない | `UpdateSystemHost.TryConsumeActivationRequest`・`SceneDirector.HasSceneInTransition`〔確認〕 |
| VFX | 同じ名前の次の PreLoading は、前の個体の Removed の後にしか来ない | `VfxSystem.cs`〔調査〕 |
| Input | `SetInteractionState(SceneState)` | `InputManager.cs:109`〔確認〕 |
| Telemetry・DebugStudio | span の名前 `SceneLoad`、stage の文字列（`Joined` など）、`targetIdentity` が名前である事、`osm.scenes` の項目 | `RunComparison.cs`〔調査〕 |
| 起動 | 組み立ては `AbstractApplicationInitializer` の 1 か所。直後に Update と VFX を接続してから最初の Scene を出す | `AbstractApplicationInitializer.cs:447-459`〔調査〕 |

距離セルがロードを続ける間、Update の gate が全体の活性化を止め続けるかは測っていない（§13）。

### 2.7 SceneDirector の内部

partial は 7 file・2,947 行ある〔調査〕。file の割りは状態の所有と対応していない。

- **1 つの不変条件の群を 3 file が書く。** 個体の組（`ScenePair`）の 4 つの印（撤去の所有・保留・親の回収予約・取消の CTS）を、Loading・Unloading・FailedLoadCleanup がそれぞれ書く。保留と回収予約を戻す組み合わせは 6 か所にある〔調査〕。
- **同じ処理が複数ある。** 辞書から外す時の終端処理が 2 か所（`Unloading.cs:428-451` と `:582-599`）、作った組の逆順の回収が 2 か所（Add の取消の catch と `RecoverFailedLoadAsync`）、合流と完了の型が 4 種類で同じ手順を繰り返す〔調査〕。
- **状態遷移の所有が割れている。** 14 値のうち 5 つは `SceneBase` が自分で遷移させ（`SceneBase.cs:286`・`:289`・`:306`・`:325`・`:331`〔確認〕）、残りは Director が遷移させる。前者の通知は Director が前後に手で出すので、通知が実際の遷移より先に届く所がある（PR #285 の HANDOFF §4.4、S-9 の program §9）。
- **`AddSceneCore` は約 290 行**で、待ち・表示・PreLoad・締切・Unity のロード・保留・遷移計画・取消・失敗・テレメトリを 1 つの method が持つ〔調査〕。
- **test の継ぎ目が偶然に依る。** Unity の I/O は `protected virtual` の 2 method を派生で差し替える。`UICommon` は具象なので test でも GameObject を作る。VFX の Play 系 test 3 本は「引数が 7 個の constructor」を reflection で探す（扱う予定だった PR #281 は未マージで閉じた）〔調査〕。
- **文書と code のずれ〔調査〕。** `05-scene.md` は「SceneBase は遷移の API に触れない」と書くが、`SceneBase` は `ISceneController` を受け取る。context は「`OnPreLoadedImpl` 以降で読める」と書くが、入るのは PreLoad の後である（`SceneDirector.Loading.cs:346-349`〔確認〕）。

### 2.8 この契約を待っている利用者

- [SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md) の S-5（季節の遷移。未着手）は手順に「Director 上の当該枝の in-flight が 0 になるまで待つ」を持つ〔調査〕。
- [HLOD_PROGRAM.md](HLOD_PROGRAM.md) は後続の問いに「ready まで旧表示を保持」を挙げる（PR #282 の賭け 1）。
- `05-scene.md` §5.7 の `IncrementalAlways` の既知の不具合（子の保留が消費されない）は、保留を消費するのが「その個体を対象にした Add」だけである事から来る（`SceneDirector.Loading.cs:402`）〔確認〕。祖先や `NecessaryAlways` の子として作られた個体にも同じ形の疑いがある（S-9 の program §12）。

## 3. あるべき姿

```text
定義（名前・SceneResource）──時間の上で 1 対多──▶ 個体 ◀──作用── 要求（Add / Remove / 遷移）

個体の節目   受理（どの個体かが決まる）→ Ready（個体の手順が終わった。到達の事実）→ Ended（理由つき）
個体の面     更新に参加しているか・描画されているか      ← 寿命とは別の軸。SceneState に足さない
木           親の個体は、子の個体と「子に向けた要求」の囲い。親の Remove は囲いを閉じ、中が全部終わってから終わる。子の要求は親の名前ではなく親の個体に結ぶ
遷移         公開の契約の上に書く手順。表示・履歴・取消の締切は遷移の持ち物で、寿命の手順は知らない
```

| 層 | 答える問い | 知らない事 |
|---|---|---|
| 寿命の調停（木・個体・要求） | この要求はどの個体に作用し、いつ Ready になり、いつ終わったか。親を閉じたら中は全部終わったか | 表示、履歴、遷移の手順 |
| 個体の手順（1 個体のロードと撤去の段） | この個体を次の段へ進める・巻き戻す | 他の個体、合流、木 |
| 実体の出し入れ | この Scene の実体を、どの供給元から読み、どう返すか | 状態機械、フック |
| 遷移 | どの順で出し入れし、何を見せ、どこまで取り消せるか | 調停の内部 |
| 観測 | 何が起きたかを個体の単位で外へ出す | 状態を変える事 |

原則は 5 つである。

1. **節目で待つ。** 利用者が待つのは「Ready」と「Ended」で、Director の内部処理の戻りではない。
2. **個体は 1 つの参照で指す。** 名前は定義を指し、個体は指さない。
3. **寿命は木が持つ。** 呼び手は所有権も参照カウントも持たない。親を閉じれば中は終わる。
4. **待たない使い方を同じ入口で書ける。** Streaming の政策は要求を await せず、状態を照合し直す（G-6）。
5. **寿命・更新・描画・演出を 1 つの状態に束ねない。** `SceneState` は寿命の手順だけを表し、値を足さない。

## 4. API と契約の設計案

### 4.1 案の比較

| 案 | 形 | 通常の操作 | Streaming の安全 | Game の追跡 code | 将来の遷移 | 難点 |
|---|---|---|---|---|---|---|
| 1. 今の 2 入口を広げる | `ISceneOperations` に Ready・token・context を足し、発行元を全部移す | 変わらない（入口が 2 つのまま） | 個体は追える | 台帳は薄くなるが残る。枝の待ちは Game が合成する | 変わらない | 「どちらを使うか」を利用者が選び続ける |
| 2. 個体の参照を中心に 1 入口にする | Add が個体の参照（Ready・Ended）を返す。Remove は個体か名前を取る | 1 行。戻りが Ready を保証する | 個体は追える | 枝の待ちは、Game が参照を集めて待つ形で残る | 遷移を公開の契約の上へ出せる | 受理済みでまだ個体の無い要求を Game は集められない（PR #285 の I6 の穴が Game に残る） |
| **3. 案 2 に木の収束を足す（推奨）** | 親の個体の Remove が、受理を閉じ、中の要求と個体が全部終わってから終わる | 案 2 と同じ | 親 1 回の await で枝が閉じる | 台帳・終端の追跡・距離の待ちが要らなくなる | 案 2 と同じ | 親の Remove の戻りが遅くなる。停止（deadlock）を作らない事の確認が要る（SS-0） |
| 4. 目標の集合を宣言する入口を第一にする | Game が「載っていてほしい集合」を渡し、Framework が差分を出す | 単発の操作には回りくどい。失敗の報告が間接になる | 政策と機構が Framework の中で混ざる | 政策ごと Framework へ移る | 遷移の手順を集合で表しにくい | `WorldStreamingController` が既にこの役で、政策と機構の分離を崩す |
| 5. 呼び手に所有を渡す | Add が所有の token を返し、全員が手放すと撤去される | 手放し忘れが残留になる | 複数の発行元が同じ Scene を持てる | 参照カウントの追跡が Game に移る | — | 「寿命は木が持つ」と逆。PR #285 も所有と解放の権利を渡さないと決めた |

案 3 を推す理由は、Game の約 970 行が埋めているのが「個体が分からない」と「枝が閉じたか分からない」の 2 つで、案 2 は前者しか消さないからである。後者を Framework に書けるのは、受理・合流・回収予約を知っている Director だけである。

### 4.2 この program が定める契約の向き（詳細は各スライスの A3 が凍結する）

下の C1〜C11 は、owner が採用した保証の向きである（O-2）。各スライスの A1 は向きを変えず、文言と境界の場合を詰め、A3 で凍結する。2 巡目の計画レビューが指摘した、この節の中の詰め切れていない所（生成の需要の数え方、締切の後に要求が全部取り下げられた個体の終端、親子の Ready の待ち方）は、§9 の「2 巡目のレビューから受けた入力」に送った。program の中では解かない。

**4 つを分ける。** 今の「Add が失敗した」は次の 4 つを混ぜている。契約はこれを別々に書く。

| 分ける物 | 意味 | 属する先 |
|---|---|---|
| 要求の結果 | その呼び手の要求がどう終わったか（Ready に達した・要求を取り下げた・個体が Ready に達せず終わった・受理されなかった） | 要求（呼び手ごと） |
| 個体の生成の結果 | その個体が Ready に達したか、途中の失敗・取消で回収されたか | 個体（合流した全員に同じ） |
| 要求の取り下げ（Add の token） | その呼び手の要求を取り下げる。他の要求が残っていれば個体には作用しない。Ready の前に、その個体を求める要求が 1 つも残らなくなったら、Framework が生成を取り消して回収する（誰も求めていない個体を載せない）。「求める要求」に木の内部の需要（`NecessaryAlways` の子、祖先の自動生成、`IncrementalAlways` の生成）を含める事と、締切の後に要求が全部取り下げられた時の終端は SS-1 の A1 が決める（§9 の R2-1・R2-2）。Ready の後の取り下げは何も起こさない | 要求 |
| 撤去の権限 | 個体を終わらせる事。Remove、親の閉鎖、Director の閉鎖だけが持つ | 木 |

| # | 決める事 | 今との違い |
|---|---|---|
| C1 | **入口は 1 つ。** Add / Remove は要求を同期で返し、要求は await できる。token（Add では要求の取り下げ、Remove では待つのをやめる事）・context・優先度は同じ入口で渡す | 2 入口の使い分けが無くなる |
| C2 | **Add の await が正常に戻る事は、その個体が Ready に達した事を表す。** 到達の事実であり、戻った後も生きている保証ではない（競合する Remove があれば Ended が続く）。Ready に達せず終わった時は、理由（取消の掃除・生成の失敗・親の閉鎖・Director の閉鎖）を区別できる | 今は戻りが Stable を保証しない |
| C3 | **Remove の await が戻る事は、その個体が終わった事を表す。** ロード中の相手でも同じ。待ちを取り消しても、始まった撤去は最後まで進む | 今は保留して戻る |
| C4 | **生成に失敗した個体は回収する。** Ready に達する前に個体の手順が例外で失敗したら、Framework がその個体を回収し、求めていた全員に同じ失敗を返す。他の要求が残っている時の 1 人の取り下げ、既に Ready の個体への Add、要求ごとの後処理の失敗は、個体を終わらせない | 今は、Stable に達した後に `OnStabled` が投げた個体が残る（親の回収予約がある時だけ回収する。`SceneDirector.FailedLoadCleanup.cs:74`）〔確認〕 |
| C5 | **個体は 1 つの参照で指す。** Ready と Ended は何度でも待てる。event・観測も同じ参照を運ぶ（足すだけ）。Scene の service を型で引く口を個体の参照に持たせる。名前の query は「今その名前で現役の個体」を、個体の query はその個体の節目を答える | 今は `ISceneLifetime` と `SceneBase` の 2 通り |
| C6 | **親の個体の Remove は木を閉じる。** 閉じ始めた個体は、それより後に子を受け取らない。親を指した要求は拒まれ（C11）、内部の生成（定義の親からの引っ張り、祖先の自動生成）も閉じ始めた個体へ子を足さない。どの入口を通っても同じである。受理済みの要求と子孫の個体が全部終わってから終わる。LoadType に依らない | SS-2（PR #302）で成立した（`05-scene.md` §5.14 の「木を閉じる」）。以下は base `8199d89e` の観測: 親の Unload の戻りがロード中の子を待たない。受理した親が去った子の Add を取り消す所までは今もある（`SceneDirector.Loading.cs:186-198`）〔確認〕 |
| C7 | **待たない呼び手は何も失わない。** 要求を await しなくても例外は観測済みになり、状態は名前で照合し直せる | 今と同じ（`WorldStreamingController` は変えない） |
| C8 | **表示・履歴・取消の締切は寿命の契約に入れない。** Add / Remove の表示の引数は、遷移の層の糖衣へ移す | 今は Director の手順の中 |
| C9 | **`SceneState` の 14 値は変えない。** Ready・Ended は個体の参照が持つ節目で、`SceneState` に値を足して表さない。更新・描画・演出の状態も足さない | — |
| C10 | **同じ名前の個体は同時に 1 つ。** 周辺の「名前 = 個体」の前提（§2.6）は変えない | — |
| C11 | **子の要求は親の個体を指して出せる。** 受理は発行の呼び出しの中で決まる。親を指した要求は、その親が閉じ始めた後と終わった後は必ず拒まれ、同じ名前の次の親へは届かない。名前だけの Add は糖衣で、発行の時点に現役の親が居ればその個体に結ばれ、居ない時は祖先を作って載せる要求になる。親か祖先が閉じ始めている時は拒まれる（SS-2 の A3 で owner が決めた。2026-12-16。SS-2（PR #302）で受理の時点の同期の拒否になり、世代を作らない。新しい入口は `Rejected(ParentLeaving)`、旧い入口は失敗したタスクの `InvalidOperationException`）。旧い枝の発行元が名前だけで出して枝を作り直す事は防がない | 今も、OnDemand の子の Add は受理の時に現役の親の組へ結ばれる（`SceneDirector.Loading.cs:160-181`）〔確認〕。呼び手が親の世代を指定する手段は無く、旧い発行元を止めるのは Game である |

**Ready の意味。**

- **成立点:** 個体の手順の最後の段が例外なく終わった時点である。フック、UIView の追加、`NecessaryAlways` の子の Ready、Stable への遷移、`OnStabled` までを含む。利用者が Add の戻りで頼るのは、個体の手順が全部終わった事だからである。`SceneState.Stable` と `Added` の通知は `OnStabled` より前に立つ（`SceneDirector.Loading.cs:838-845`）〔確認〕ので、Ready より先に見える。Stable を Ready の代わりに読まない。Ready の通知を `Added` と別に出すか、`Added` を後へ動かすかは SS-1 の A1 が決める。
- **含めない物:** 要求ごとの後処理（`afterOnLoadedTask`、保留の消費、遷移計画の起動、表示の Hide）。Update の活性化、入力の受け付け、描画の開始（§2.6 の全体の gate の下では、Stable と同じ時点ではない）。
- **今使えるか**は「Ready に達していて、撤去が始まっていない」で、個体の query が答える。Ready は一度立てば変わらない事実で、Ended の後も「達した」と読める。
- **親子:** `NecessaryAlways` の子の Ready は親の Ready の前提である。`OnDemand` と `IncrementalAlways` の子は親の Ready に含めない。今の Stable の順は変えない。

**新旧の入口が混在する間、何を保つか。** 1 つの個体が持てる規則は 1 つなので、保つのは要求の戻り方までである。

| 物 | 旧い member を通る呼び手に保つか |
|---|---|
| 要求の戻り方（戻る時点、例外の型、Unload がロード中の相手に保留して戻る事） | 保つ。合流者が先発の結果（取消を含む）を受け続けるかは、次の行のとおり未決定 |
| 旧い Add の先発の取消（今は窓の中でロードを取り消し、合流者も同じ取消を受ける。`SceneDirector.Loading.cs:84-99`〔確認〕） | 先発の呼び手に取消が返る事は保つ。個体が続くかは新しい規則 1 つで決まり、他の要求が残っていれば生成は続く。旧い member で合流していた呼び手に先発の取消を返し続けるかは SS-1 の A1 が決める（どちらでも個体の規則は変わらない） |
| 個体と木の副作用（生成に失敗した個体が残るか、求める要求が残っている個体が先発の取消で止まるか、保留を誰が消費するか） | **保たない。** 入口に依らず C4・C6 と上の分離の規則にする。旧い呼び手から見て変わるのは、`OnStabled` の例外の後に個体が残らなくなる事、他の要求が残っている個体が先発の取消で止まらなくなる事、保留の消費が「その個体を対象にした Add」に依らなくなる事（`IncrementalAlways` の子と、祖先として作られた個体。既知の不具合の修正）の 3 つである |

C3・C4・C6・C11 は今より強い保証で、最後の行の 3 つは旧い呼び手の振る舞いも変える。owner はこの向きを採用した（O-2）。変わる副作用に頼る呼び手と test の一覧は SS-1 の A1 が作り、A3 の凍結で明示する。この表で両立できない組み合わせが A1 で見つかったら、移行の順を変えるか、契約の変更として owner に返す。

### 4.3 各スライスの A1 が決める事（この program では決めない）

型と member の名前、要求の型を struct にするか、`ISceneLifetime` を育てるか別の型にするか。Ready に達せず終わった時を例外で返すか値で返すか。親の個体を指す形（個体の参照の member か、入口の引数か）。取消の締切（今の PoNR）を過ぎてから要求が全部取り下げられた個体を、Ready の後に外すか残すか（R2-2）。生成の需要に木の内部の需要をどう数えるか（R2-1）。親子の Ready の待ち方（R2-4）。旧い member で合流した呼び手に先発の取消を返し続けるか。フックの中からの要求の規則（何を許し、停止する待ちをどう検出するか）。`CreateTransitionPlan` を残すか。旧 member を最後に消すか糖衣として残すか。file・namespace・asmdef の配置。

## 5. 利用者の code はどう変わるか

After の型名と引数は例である（§4.3）。

**(1) 開いた Scene が閉じるのを待つ。**

```csharp
// Before（HpGaugeScene.cs:50、ConfirmDialogScene.cs:49）: 開く側は、閉じた事を知る手段を自分で作る
SceneController.AddScene("ConfirmDialog", null, CancellationToken.None).Forget();
// ……ダイアログの側……
SceneController.UnloadScene(SceneResource.Identity).Forget();

// After: 戻った時点でこの個体は Ready。閉じたのは「この」ダイアログ
var dialog = await Scenes.Add("ConfirmDialog", ct);
await dialog.Ended;
```

**(2) 載せて、使えるまで待つ。**

```csharp
// Before（SessionSeasonController.cs:373-394）
await _issuedScenes.AddScene(identity, afterOnLoadedTask: null, ct: ct);
var captured = _query.GetLoadedScene(identity);                   // 名前で引き直して個体を捕捉する
if (captured == null) throw new InvalidOperationException(...);
BindCapturedInstance(identity, captured);                         // Game の台帳へ結ぶ
await UniTask.WaitUntil(                                          // 同じ個体の Stable を毎 frame 照合する
    () => _query.IsSceneStable(identity) && ReferenceEquals(_query.GetLoadedScene(identity), captured),
    cancellationToken: ct);

// After
var season = await _scenes.Add(identity, ct);
```

**(3) 枝を閉じて、次の枝へ入る。**

```csharp
// Before: §2.3 の 4 段の待ちと、それを支える約 970 行

// After: 距離・companion・Event の発行元は、季節の個体を指して子を出す（C11）
_streamingBackend = new SceneStreamingBackend(_activeSeason);   // 中では _activeSeason を親に指して Add する

_majorEventDriver?.Stop(); _streamingDriver?.Dispose(); _companionDriver?.Dispose();   // 政策を止めるのは Game の判断
await _scenes.Remove(_activeSeason, ct);     // 閉じ始めた時点で、この季節を指した Add は拒まれる。中が全部終わってから戻る
_activeSeason = await _scenes.Add(next, ct); // 旧い季節の発行元が遅れて出した Add は、同じ名前の次の季節へ届かない
```

名前だけの `Add("Spring_Cell_0_0")` は糖衣である。発行の時点に現役の親が居ればその個体に結ばれ、居なければ次の世代の親を作って載せる。旧い枝の発行元がこの形で出すと枝を作り直しうるので、枝をまたいで生き残りうる発行元（距離の Tick、companion の照合）は親の個体を指す形で書く。通常の画面の操作は、名前だけの形のままでよい。

**(4) 組み立て。**

```csharp
// Before（InGameSessionScene.cs:125-143）
if (SceneController is not SceneDirector sceneDirector) throw new InvalidOperationException(...);
_terminalEvents = new SceneDirectorTerminalEvents(sceneDirector);
var backend = new SceneDirectorStreamingBackend(sceneDirector);
_seasonController = new SessionSeasonController(
    sceneDirector, sceneDirector, sceneDirector, backend, _terminalEvents, _companionSet, () => FocusWorldPosition, _logger);

// After
_seasonController = new SessionSeasonController(Scenes, _companionSet, () => FocusWorldPosition, _logger);
```

**(5) 変わらない物。** 画面の切替は今も 1 行で、行数は減らない（`SceneFlow.cs`）。変わるのは、切替元を個体で指せる事と、戻りの意味が決まる事である（SS-4）。`WorldStreamingController` は今も要求を待たず `IsLoaded` で照合し直しており、この形は正しいので変えない。

**残る物。** どの季節へいつ切り替えるか、companion を載せる条件、major Event の受理の規則は Game の判断で、Framework へ移さない。`MajorEventDriver` が完了の通知先を Scene へ渡すために「最初の await の前に捕捉する」技巧（`MajorEventDriver.cs:89-96`）は、新しい入口が context を受ければ要らなくなる見込みだが、SS-3 の A1 で確かめる〔推論〕。

## 6. 目標とする責務の分割

責務は「状態の持ち主」と「変わる理由」で分ける。今の partial の file 割りは引き継がない。

| 境界 | 持つ状態（今の所在） | 変わる理由 | 依存の向き | 試し方 |
|---|---|---|---|---|
| **A. 寿命の調停** | 管理中の個体の表、個体ごとの印（撤去の所有・保留・回収予約）、合流の記録、閉鎖（`_currentScenes`・`ScenePair`・`_inFlight*`・`_closed`） | 契約（誰が何をいつ待つか、木の規則）の変更 | B を呼ぶ。Unity の型は `SceneResource` と `SceneBase` だけ | 個体の手順を差し替えた合成の木 |
| **B. 個体の手順** | 1 個体の `SceneState`、進めた段、取消の token | 段の追加・順序（content の解決、UIView、将来の「見せる前で止める」） | C とフックを呼ぶ。他の個体を知らない | 1 個体を段ごとに進めて巻き戻す |
| **C. 実体の出し入れ** | 実体をどの台帳から返すか、content の記録（`ISceneBody` が持つ） | 供給元の追加（Addressables・Content Directory・Editor の複製・既に在る Scene） | `IAssetManagement`、content の loader、`SceneManager` | **済み（SS-5）。** `ISceneBodySource`（読む）と `ISceneBody`（返す） |
| **D. 遷移** | 履歴、表示中か、遷移の直列化（`_sceneHistory`・`_loadingDisplay`） | 手順と演出の追加 | A の公開の契約だけ | 公開の契約の fake |
| **E. 観測** | 観測の写し（`SceneEvent`・span・`osm.scenes`） | 観測の項目の追加 | A・B の通知を読む。状態を変えない | 通知の列 |
| **F. 定義の照会** | なし（`SceneResourceMap` を読む） | Scene Graph の属性の追加 | `SceneResource` | — |

**同じ境界に残す物。** A の中の「合流」「撤去の所有」「保留」「親の回収予約」「閉鎖の確認」は、PR #285 の不変条件 I1〜I6 で互いに結ばれている。合流だけ・保留だけを別の class に出すと、1 つの不変条件を 2 つの持ち主が守る事になるので分けない。B の中の「進める」と「失敗・取消で巻き戻す」も、巻き戻しは進めた段の逆なので分けない（今の Loading・Unloading・FailedLoadCleanup の 3 分割はこれを割っている）。

**分ける根拠がある物。** D は持つ状態が履歴と表示だけで、変わる理由（演出）も依存（公開の契約だけで足りる）も A と違う。C は供給元が既に 4 通りあり、test の差し替えも要るので、実装が複数ある境界である。E は読むだけである。

**境界にしない物。** テレメトリの包み（同じ形が 3 回ある）は E へ寄せるが、独立の層にはしない。A を Unity に依存しない assembly へ出す事は、この program では行わない（`SceneResource` が `ScriptableObject` で、木の読み口の抽象が要る。[検証の層の program](VERIFICATION_LAYERS_PROGRAM.md) の「次の境界」の入力にする）。

**状態遷移の所有。** `SceneState` を進めるのは `SceneLifecycleManager` で、進める事を決めるのは B の 1 か所にする。今は `SceneBase` が 5 値、Director が残りを進め、通知を Director が手で出している（§2.7）。通知は実際の遷移の後に 1 回、を B の規則にする。

## 7. 将来の Scene 遷移への備え

今回は機能を作らない。備えは「どこに足せば、寿命の調停と個体の手順を作り直さずに済むか」を決める事に限る。

| 将来の機能 | 今それを塞いでいる物 | この program が残す継ぎ目 | 今回作らない物 |
|---|---|---|---|
| 新旧 Scene の一時的な共存 | Switch の手順が Unload → Add に固定（`Transitions.cs:173-182`） | 遷移が公開の契約の上の手順になる（SS-4）。新しい個体の Ready を待ってから旧い個体を Remove する手順を、調停を変えずに書ける | 共存する遷移の製品の手順 |
| 旧 Scene の画面を写して使う遷移 | 表示が `Show` / `Hide` と 3 値の enum だけで、遷移の段を知らない | 表示は遷移の持ち物になる。遷移の手順が「旧い個体を外す前」の段を持てる | 写しの取得、RenderTexture、別カメラ |
| メモリの制約に応じた手順の選択 | 手順が 1 つ | 手順が差し替えられる値になる | 選択の規則 |
| ロードと演出の独立した進行 | ロードは Show の完了を待って始まる。取消の締切が Show の完了と同じ | 取消の締切を「遷移の手順が決める区間」と言い直す。進捗は個体の節目から読める | 演出の実装 |
| 寿命を保ったまま Update を止める | Scene 単位の Update の単位が無い。gate は全体で 1 つ（§2.6） | 個体の参照が、更新の単位を結ぶ相手になる（C5）。`SceneState` に停止の値を足さない（C9） | UpdateSystem の Scene 単位の group、停止の API |
| 描画と Update の独立した制御 | 実体は読んだ時に一括で有効になる（`activateOnLoad: true` 固定〔調査〕）。root を制御する口が無い | 個体の手順が段の列になり、「見せる前で止める」段を足す場所が 1 つに決まる（B） | root の制御、カメラ、段そのもの |

- **継ぎ目が効く事の確かめ方（SS-4）。** 「新しい Scene を先に Ready にしてから旧い Scene を外す」手順を、公開の契約だけを使う test の中の code として書き、調停と個体の手順の file を変えずに通す。製品には入れない。
- **同じ名前の新旧の共存（同じ Stage の読み直しを重ねる等）は備えない。** 周辺 4 か所が名前を key にしていて（§2.6）、Unity も Scene を名前で引く。要る時は、資産の持ち主の key から先に変える別の program になる。
- **Update の停止を今入れない理由。** UpdateSystem の本番の登録元は少なく（PR #282 の評価）、Scene 単位の停止を使う利用者が居ない。先に要るのは、今の全体の gate が Streaming の下で何を起こしているかの観測である（SS-R1）。

## 8. 横断の関係

| 相手 | 関係 | この program での扱い |
|---|---|---|
| 起動（`AbstractApplicationInitializer`） | Director の組み立ては 1 か所 | 公開の constructor と起動の順は変えていない。VFX の Play の test の組み立ては `AppSceneSetup` 1 つにまとめた（SS-5） |
| Scene Graph・`SceneResource` | 親子と LoadType はここで決まり、Runtime が従う。表示の種類は持たない | 変えない。`IncrementalAlways` は 0 件だが消さない。C6 が LoadType に依らず効けば、既知の不具合は同じ修正で閉じる（SS-2） |
| AssetManagement | 持ち主は名前。撤去は「Scene の unload → 持ち主の解放」の順を AM が強制する | 変えない（C10）。B の段の順はこの順を保つ |
| Content の要求時解決 | loader の呼び出しは締切の後に取消なしで走る。記録は個体の組が持つ | C の中に閉じた（SS-5）。記録の読み口は interface へ出さない（読むのは Editor の検証 probe 1 つで、具象を既に持っている）。S4-4b-11（追加の待ちの短縮）は実体のロードの時期を変えるので、`ISceneBodySource` と同じ場所を触る |
| Streaming | 政策（`WorldStreamingController`）は名前と照合だけを見る。backend が 2 本（追跡なし・あり）ある | 政策は変えない。backend は新しい入口の上の 1 本にする（SS-3） |
| UpdateSystem | `OnSceneEvent` を購読する全体の gate | 購読の形は保つ（event は足すだけ）。gate の実測は SS-R1 |
| UISystem | UIView の出し入れが `Initializing` と撤去の第 1 相に入っている。`UICommon` は具象 | 具象のままにする（SS-5 で決めた。実装が 1 つで、差し替える test も無い。UI の側に 2 つ目の実装が出た時に、段の実行が呼ぶ `AddUIView`・`RemoveUIView` を切り出す）。ViewIn / ViewOut の位置は変えない |
| Telemetry・DebugStudio | span の名前・stage・`osm.scenes`。S-9-4b（PR #234）が Scene の phase と要求の結末を DebugStudio まで通した | 足すだけ。個体を区別する項目は追加で出す（SS-1）。E へ寄せる時に名前と stage を変えない |
| SampleGame | §2.3・§2.4 | 各スライスの実証の場（§10） |
| 検証の基盤 | Scene の test は全部 Unity の EditMode。合否の正本は Unity（検証の層の program の V4 まで） | 従う。各スライスは受け入れ条件ごとに、誤った実装の patch と名指しの test を A3 で凍結する。PR #285 の 22 件の言明は、契約を変えない限り再利用の対象になる |

## 9. スライス列

1 スライス = 1 branch = 1 HANDOFF。範囲は読解からの見込みで、各 A1 で取り直す。

| # | スライス | 答える問い | 依存 | risk |
|---|---|---|---|---|
| **SS-0** | 木の収束と受理の成立（スパイク） | C6・C11 を今の機構（撤去の所有・回収予約・保留・受理した親の記録）の上に、停止を作らずに置けるか。季節の枝の 4 段の待ちを親の Remove 1 回に替えて、PR #285 の順序（AC1〜AC9）は成り立つか | なし | research |
| **SS-1** | 個体の契約と 1 つの入口 | C1〜C5・C7 を個体の単位で完成させられるか。新旧の入口が同じ個体に混在しても §4.2 の表のとおりに振る舞うか。downcast 無しで Game が全部の口へ届くか | A1 は SS-0 と並行できる。**A3 の凍結は SS-0 の結果を取り込んだ後** | high |
| **SS-2** | 木を閉じる契約 | C6・C11 を、全部の受理の経路に共通の保証にできるか。季節の枝の閉じ方は親 1 回の await になるか | SS-0 の成立、SS-1 | high |
| **SS-3** | 残る発行元の移行と Game の台帳の撤去 | companion・major Event・源流を新しい入口へ移した時、Game の台帳・終端の追跡・距離の待ちは消せるか。残る物は Game の判断だと言えるか | SS-2 | high（Game と Streaming の backend。backend の公開面と `IsLoaded`・`RequestRemove` の意味を変えるので、SS-3 の Phase A の外部計画レビューで normal から上げた） |
| **SS-4** | 遷移を公開の契約の上へ移す | Switch・GoBack・履歴・表示を A の外に置けるか。遷移の結果と、重なった遷移の規則は何か。別の手順を調停を変えずに足せるか | SS-1 | high |
| **SS-4a** | 外した個体の生成の失敗の回収 | ロード中（`OnStabled` の途中を含む）に `IScenes.Remove` で外した個体の `OnStabled` が後で投げると撤去が終わらない順（`Remove/*/PStabled`）を、寿命の契約を変えずに直せるか | なし（SS-4 の判定 C の前提） | high |
| **SS-5** | Director を境界に沿って分ける | §6 の A・B・C・E に、振る舞いを変えずに分けられるか。印の書き手と終端処理は 1 か所になるか | SS-2・SS-4 | high（振る舞いは変えない。広い） |
| **SS-R1** | Update の gate の観測 | 距離セルが出入りし続ける間、新しい Element の活性化はどれだけ待たされるか | 参照フライト（PR #363）で値は取れた: セルの出入りが続く `cross`・`boost` で中央値約 1.9 ms、最大 15 ms 以下。InGame を閉じる区間は毎回約 250 ms 閉じ続け、理由は未調査 | research |

**止める gate。** SS-0 の結果が、親を指す要求の形、Ready と Ended の意味、取消と合流の結果を変えるなら、SS-1 の A1 を直してから凍結する。SS-2 の A1 で SS-1 の公開の型の作り直しが要ると分かったら、SS-2 を止めて SS-1 の契約を新しい revision にする。新しい入口を完成した契約として `05-scene.md` に書くのは個体の契約（SS-1）が揃った時で、木の契約（C6・C11）は SS-2 まで「未成立」と明記する。C4 を欠いた入口を完成した契約として出さない。

### 2 巡目のレビューから受けた入力

外部の計画再レビュー（PR #289 のコメント、対象 `01fa9505`）の指摘は、owner の指示（2026-12-14）により、各スライスの設計入力・受け入れ条件として記録する。program の中では解かない。各スライスの A1 は、該当する行を A0 の入力に取り、A3 で採否を残す。

| # | 指摘の要点 | 受けるスライス | A1 が答える事 |
|---|---|---|---|
| R2-1 | 「その個体を求める要求が 0」を外部の Add の待ち手の数で決められない。`NecessaryAlways` の子・祖先の自動生成・`IncrementalAlways` の生成は、外部の Add が無くても木が求めている | SS-1 | 明示の要求と木の内部の需要を分けた生成の需要。外部の Add が合流して取り下げても、木が求める子・祖先を取り消さない事。共有の祖先を求める最後の要求が消えた時の回収の範囲。既に Ready の個体を取り下げで壊さない事。子の生成の失敗の時の親の成否と回収の範囲。Game 側の所有権・参照カウントの API は求めない |
| R2-2 | 「誰も求めていない個体を載せない」「載ったまま残らない」と、締切（PoNR）の後に残す選択肢が両立していない | SS-1 | 締切の後に需要が全部消えた個体の終端（不可逆な処理の完了の後に回収する等）を比べ、契約・受け入れ条件・§4.2 の互換の表を一致させる。取消と同時に新しい需要が入る場合を受け入れに入れる |
| R2-3 | 互換の表の「合流者が先発の結果を受ける事を保つ」と、その下の「先発の取消を返すかは A1 が決める」が一致していない | SS-1 | 決めるまでは未決定と書く（revision 3 で表を未決定に直した）。決めた結果を互換の表に戻す |
| R2-4 | `NecessaryAlways` の子の Ready を親の Ready の前提にすると、今の順（子の処理を await してから親の Initialize・`OnLoaded`。`SceneDirector.Loading.cs:756-845`）の下で、親の `OnLoaded` が作る service を子が待つ `PlayerScene.BootstrapAsync`（`PlayerScene.cs:151-170`）が循環しうる | SS-1（SS-0 の (d) から引き継ぐ） | 親が公開する service の準備・個体の Ready・Game の準備（WorldReady 等）を区別し、今の `PlayerScene` をどの契約で書くかを before / after と反例で示す。polling 0 件の受け入れ条件のために親子の順を暗黙に変えない。一般の service-ready の仕組みは必須にしない |
| R2-5 | 名前だけの Add が旧い枝を閉じている間に受理された時の対の条件 | SS-2 | 旧い世代の名前を key にした資源（`AssetOwner`・UI 等）の解放の前に次の世代を生成しない事と、旧い枝の drain が次の世代の要求を待たない事を、対の受け入れ条件にする。拒む案との比較は既定どおり SS-2 の A1 |
| R2-6 | C3・C6 の正常な終わりは、辞書から外れた事ではなく、対象の世代の手順と資源の解放が終わった事である | SS-0・SS-2 | SS-0 の (f) の結果から、解放の失敗と Director の閉鎖を正常な Removed と区別し、再試行・診断・同じ名前の再生成の可否を SS-2 の A1 で決める |
| R2-7 | SS-4 の「先に Ready、後で Remove」の手順は、公開の契約の fake だけでは共存の成立を示せない | SS-4 | fake の test に加えて、少なくとも 1 つは実の Scene System の木と個体の手順を通す。実証の範囲は、異なる Scene identity の共存だけとする。共存の製品の演出、Update・描画の制御は作らない |

2 巡目の owner への推奨のうち「SS-5 の機械的な class の分割を先に始めない」は、§9 の表の依存（SS-5 は SS-2・SS-4 の後）のとおりで、変更は要らない。

### SS-0（スパイク）

- **範囲:** 一時 branch。製品の code は残さない。実 Director と `OneStarMaker.Tests` の合成の木、`DistanceSeasonIntegrationTests`・`DistanceBranchClosureTests` の組み立てを使う。
- **判定の規則（run の前に固定する）:** `成立`＝親の Remove 1 回で、受理済みの子の要求と子孫の個体が 0 になってから戻り、AC1〜AC9 の順序と下の場合が全部通る。`不成立`＝通らない順序を 1 つ以上、止まる場所か漏れる個体とともに示せる。`判定不能`＝test の組み立てが作れない、または結果が run ごとに変わる。`不成立` と `判定不能` は SS-2 を始める根拠にしない。timeout で抜けた事と、辞書から外れただけの事は、成功に数えない。
- **判定に入れる場合:** (a) 旧い世代の発行元が遅れて出した Add が、同じ名前の親が作り直された後に着く（親を指した要求は拒まれ、名前だけの要求は次の世代へ届く、の両方を見る）。(b) 親の閉じ始めと受理が競合する（通知からの同期の再入を含む）。(c) 複数の階層（孫に向けた受理済みの要求）。(d) フックの中で親子が互いを待つ（生成の依存の循環として SS-1 の判断へ引き継ぐ。R2-4）。(e) Remove の待ち手が待ちを取り消した後も、収束が最後まで進む。(f) 実体の解放が例外を投げた時に、何が終わり、何が残ったと報告されるか（R2-6）。
- **有限性の書き方:** 「外部の I/O とフックが戻る」前提の下で待ちが有限である事を示す。戻らない場合は、どこで止まっているかを診断できる事と、保証しない範囲を分けて書く。
- **併せて答える事:** 個体の手順（B）を先に切り出さないと C6 を書けないか（書けないなら SS-5 の B の部分を SS-2 の前へ動かす）。

### SS-1

- **変える所:** `SceneSystem` の公開の型（入口と個体の参照）、`SceneDirector` の発行の部分、生成の失敗の回収（C4）と要求の取り下げの規則、`SceneEvent`（個体の参照を足す）、`SceneBase` への注入、`SceneDirectorStreamingBackend` の引数。Game は `InGameSessionScene` の組み立て、`AddAndCaptureStableAsync`、`ConfirmDialog` の開閉、`PlayerScene` の親の待ち。
- **A1 で比べる事（依存の判定）:** 今の Add は、Stable の後に保留の消費と遷移計画の起動を同じ要求の中で行う（§2.2）。これを (a) 新しい入口の手順から外し、旧い wrapper の中だけに残す、(b) SS-4 のうち計画の起動の分離を先に行う、で比べる。基準は、新しい入口に「Ready の後に同じ Add が個体を外す」経路が残らない事である。(b) なら §9 の表の依存を直す。
- **受け入れの向き:** C2 の Ready の成立点が §4.2 のとおりである事。Ready に達せず終わる全部の経路（取消の掃除・生成の失敗・保留の消費・親の閉鎖・Director の閉鎖）で理由を区別できる事。合流者が同じ参照を受ける事。同じ名前の次の個体と混ざらない事。SampleGame の `is not SceneDirector` と Stable の polling が 0 件になる事。
- **混在と競合の場合（受け入れに入れる）:** 旧い先発に新しい呼び手が合流する場合と、その逆。合流者 1 人が要求を取り下げても個体が続く事。要求が全部取り下げられた個体が、載ったまま残らない事（締切の後の扱いは R2-2 で決める）。既に Ready の個体への Add。Ready の直後に Remove が競合し、Ready の到達と Ended の両方が読める事。生成の失敗で、求めていた全員が同じ失敗を受け、個体が回収される事。旧い member の呼び手の戻り方が §4.2 の表のとおりである事。
- **誤った実装の例（A1 で patch にする）:** Ready を `OnStabled` の完了より前に立てる。保留で消えた個体を「今も使える」と返す。合流者に別の参照を返す。旧個体の Ended で新個体の Ready を解く。他の要求が残っているのに、1 人の取り下げで個体を回収する。全員が取り下げた個体を載せたままにする。
- **2 巡目の入力:** R2-1〜R2-4 を受け入れ条件と誤った実装の例に取る。A3 の凍結は、この 4 行に答えてからにする（2 巡目の判定の条件）。
- **完了（2026-12-16、PR #293）。** 2026-12-14 に A1 の初稿、2026-12-15 に A3 を凍結（revision 11、owner の指示）。revision 14 まで改訂し、判定 C・証拠の監査・全回帰ゲートを通過してマージした。契約は `05-scene.md` §5.14・`21-scene-streaming.md` §8・`28-telemetry-contract-v3.md` §3 へ harvest した。後続への入力は SS-2・SS-5 の「SS-1 から移送した入力」へ移した。HANDOFF は削除した。最後の版は [`c5fa0ba9` の SCENE_SYSTEM_SS1_INSTANCE_CONTRACT.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/c5fa0ba9f4cbe3ed6288ffe71e2f9db5b4c598f0/docs/handoff/SCENE_SYSTEM_SS1_INSTANCE_CONTRACT.md)（以下で「SS-1 の HANDOFF」と書く物）。SS-0 の結果（PR #294、マージしない）は [`7a9fc1e1` の SCENE_SYSTEM_SS0_SPIKE.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/7a9fc1e10911f16fb3760516b7bf56d69b32fbf6/docs/handoff/SCENE_SYSTEM_SS0_SPIKE.md) を正とする。SS-2 固有の入力（同 §6: 解放の失敗の残り B7 / K11、C6 と逆の既存の途中状態の言明、実 Director で未検証の Event / companion の経路、通知型の drain の有限性）もこの commit を参照する。R2-1〜R2-4 への答えは SS-1 の HANDOFF の §4.0。上の「A1 で比べる事」は、遷移計画は (a)、保留の消費は個体の Ready へ移すと決めた（SS-1 の HANDOFF の §4.11）。保留の消費の場所の変更は、下の SS-2 から SS-1 へ移した（C3 を SS-1 で成り立たせるのに要るため。提供する機能・保証・優先順位は変わらない）。
- **後続へ送る:** 木の契約（SS-2）、表示の引数の移動と遷移の結果（SS-4）。

### SS-2

- **変える所:** A の撤去と受理の規則、親の個体を指す要求（C11）の木の全部の経路への適用。保留の消費の場所（要求した Add ではなく、個体が Ready に着いた時）は SS-1 へ移した（SS-1 の HANDOFF §4.11）。SS-2 は、それが親の閉鎖の経路でも成り立つ事を受け入れに残す。Game は `SessionSeasonController` の枝の閉じ方と `DistanceSceneOperations`。
- **受け入れの向き:** 親の Remove が戻った時、その親の下で受理された要求と子孫の個体が 0 である事を、LoadType 3 種と、受理の時点（Factory の中・登録の直後・PreLoaded の通知の中・締切の後）ごとに示す。閉じ始めた個体が、どの経路（新旧の入口、定義の親からの引っ張り、祖先の自動生成）からも子を受け取らない事。親を指した Add が、その親の閉鎖の後と、同じ名前の次の親に対して拒まれる事。親が閉じ始めている時の名前だけの Add が、次の世代の要求として扱われ、閉じている親の Remove を待たせない事。`IncrementalAlways` の子と、祖先として作られた個体の保留が消費される事。PR #285 の AC1〜AC9 が、枝の待ちを親 1 回に替えた形で通る事。
- **誤った実装の例:** 現役の子だけを待つ。受理済みで未登録の要求を数えない。締切を過ぎた子を待たずに戻る。締切の後の要求を、入口に依らず、閉じ始めた個体の下へ載せる。親を指した要求を、親を名前で引き直して次の世代へ届ける。閉鎖を Removed と報告する。
- **2 巡目の入力:** R2-5・R2-6 を受け入れ条件に取る。
- **停止規則:** 待ちが有限である事を示せない経路が残るなら、その経路を契約から外す案を owner に返す（保証の縮小）。
- **完了（2026-12-17、PR #302）。** 2026-12-16 に A3 を凍結（revision 3、owner の指示）、2026-12-17 に revision 4（親の撤去で窓の中で取り消された子への旧い Add は正常に戻る）を owner が採った。B の差し戻し 4 巡と、判定 C・証拠の監査・全回帰ゲートを通過してマージした。木の契約（drain と 1 回の 3 相、閉じている部分木への受理の拒否、失敗の 3 分類と `ReleaseFailed` の終端、部分木の結果、新旧の入口の互換、有限性の保証の範囲）は `05-scene.md` §5.14 の「木を閉じる」「失敗と撤去」「旧い入口との関係」へ、季節の枝の閉じ方（発行元を止めて季節の個体の `Remove` を 1 回 await する）は `21-scene-streaming.md` §4 の「シーンツリー構成」と §8 へ harvest した。C6・C11 と R2-5・R2-6 への答え、下の「SS-1 から移送した入力」8 項目の分類は、SS-2 の HANDOFF の §2.4・§4。後続への入力は SS-3・SS-5 の「SS-2 から移送した入力」へ移した。HANDOFF は削除した。最後の版は [`2809c629` の SCENE_SYSTEM_SS2_TREE_CLOSURE.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/2809c6295326cf9078827e1630275e153333404b/docs/handoff/SCENE_SYSTEM_SS2_TREE_CLOSURE.md)（以下で「SS-2 の HANDOFF」と書く物）。
- **ワークフローの改善（Scene の契約ではない。所有するスライスなし）:** 判定 C の patch の run を取り直す driver の記録（`run-log.jsonl`）に、run ごとの head の SHA と patch の hash を残す（SS-2 の証拠の監査の E2-1。生の証拠で結合を示して閉じたが、記録だけで結合を確かめられるようにする）。
- **SS-1 から移送した入力（2026-12-16。SS-1 の Phase D。どれも SS-1 の凍結条件の合否を変えない。根拠の行は [`c5fa0ba9` の SS-1 の HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/c5fa0ba9f4cbe3ed6288ffe71e2f9db5b4c598f0/docs/handoff/SCENE_SYSTEM_SS1_INSTANCE_CONTRACT.md)）:**
  1. **止まった撤去の扱いを revision 13 の規則へ移す（SS-1 の revision 14 の撤去の条件）。** SS-1 は、通常の撤去（新しい `Remove`・旧い Unload・親の撤去）と取消の掃除が例外（子孫の片付けの hook・子孫の実体の解放・その個体自身の ViewOut・子孫の列挙）で止まった時、止まった個体を開き直さず、止めた例外を解放の失敗として保存して閉じたまま残す（`IsClosing` は一方向。旧い `AddScene` は保存した例外を投げ、旧い `UnloadScene` の出し直しは撤去をやり直し、新しい `Remove` の 2 回目は即座に失敗する。§4.10 の N6 の例外の行）。SS-2 で、生成の失敗の回収に入れた revision 13 の規則（片付けの hook の例外はログし、止めずに最後まで外す）を通常の撤去へ広げる時に、この扱いを外す。理由名 `ReleaseFailed` は hook の例外で止まった場合も含んでいる。名前と回復の手段はここで決める。
  2. **開き直さない理由（SS-2 で変える時の前提）。** (a) 開き直すと、子の撤去が始まった後の親を生きた個体へ戻す事になり、外れた NA の兄弟を欠いたまま Ready・合流を受け、「親は NA の子を必要とする」が破れたまま失敗が見えなくなる。(b) `IsClosing` の一方向性を崩すと、どこで判定しても前提が揺れる（SS-1 の発見 C・独立レビューの 1 巡目の阻害 3 件は、どれもここから出た）。(c) 閉じたまま解放の失敗を返せば、2 回目の `Remove` も同じ名前の Add も、待たずに同じ失敗で答えられる。
  3. **子孫だけを隔離して親の名前を再利用する案。** 子孫の解放の失敗で親を止めずに、親の Unity Scene までは外し、失敗した子孫だけを解放の失敗として隔離すれば、親の名前を再利用できる。木を閉じる契約と復旧の設計なので SS-2 で扱う（SS-1 は AC15 のまま、親も閉じたまま解放の失敗）。止めた子孫が hook の例外だけの時の再利用の可否も同じ所で決める。
  4. **複合の障害の回復の範囲。** 生成の失敗と Framework 側の実体の解放の失敗が重なると、`RunReclaimPhases` は同じ相の正常な兄弟を進めるが最後に例外を投げ直すので、根の相（`RemoveSceneCore`）や取消の掃除の後続の Active でない枝に届かない場合がある。`FailureReclaim` は個体の印なので、撤去が止まって閉じたまま残った個体への後続の撤去（旧い Unload のやり直し）に印が残る。`Claim.Completion` と通常の Remove の catch の後の処理は同じ所有期間でない。所有の境界を整理する時は、対照 test と回収の予約の test を対で残し、SS-1 に一般の再試行の仕組みを戻さない。
  5. **失敗のログ。** (a) `Scenes.Add("N")`（NA の子）だけを出し、N の Ready の後に親 P の `OnLoaded` が投げると、元の例外がログされない。(b) `NecessaryChildRequestedAfterParent_OwnLoadedFault_RequestsFailWithOriginal`（P を先に出し、N の要求が合流する順）では、同じ例外が 2 回ログされる（test は `LogAssert.ignoreFailingMessages` を使うので回数を言明しない）。(c) Remove の失敗のログは撤去の flow ごとに 1 回で、§4.3 の「Remove ごとに 1 回」と単位が違う。AC11 の「待たない Remove の失敗が 1 回ログされる」を単独で言明する test は無い。(d) 待たれない旧い `BeginAdd`・`BeginUnload` の `Request` の失敗は、どこにもログされない（base は GC の時の未観測の例外で出ていた）。ログの回数と単位をまとめて決める。
  6. **合流した NA の子の終わり方。** 合流した N1 が、兄弟 N2 の PreLoad の失敗で `ParentRemoved` でなく `Failed` で終わる（N1 自身の要求がある時の `OwnFault` の扱いの帰結）。群の失敗で、自分の要求を持つ member をどう終えるかを決める。
  7. **SS-1 のレビューが挙げた残り。** `CascadeParentRemoved` は旧い Unload の保留を除かずに回収の印を立て、`CollectLoadedDescendants` は除く（条件が 2 か所で食い違う）。`osm.scenes` の回収の予約は `ParentReclaim` だけで、締切の後に需要 0 で立てた予約（`Reserved`）を出さない。`SceneDirectorFailedLoadCleanupTests.Recover_ResumesFailedPreUnload_AndAllowsReAdd`・`Recover_ResumesFailedAfterUnload` は hook の呼び出し回数を言明せず、回収の途中の閉鎖を見る test が無い。`WaitService` の ct で取り消した待ち手が、公開か終わりまで残る。`SessionSeasonController.AddAndCaptureStableAsync` の非正常経路（締切の後の session の取消が取り下げとして効く、失敗の型が `SceneNotReadyException` になる、観測の登録が try の外）は SS-3 で発行元を移す時に読む。
  8. **検証の基盤（Scene の契約ではない。所有する後続なし）。** Player の build を含む EditMode の case（`PlayerKindEndToEndTests.BuildPlayable`）の `step.json` は、test が合格しても `failed` になる（Unity 内部の `-langversion:9.0` の compile が `TitleScene.cs`・`InGameScene.cs` などの ZLogger の補間文字列で `CS8773` を 57 行出し、Harness が compile error として拾う。[PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の S4-0 の J2 と同じ形）。SS-1 の AC14 は XML と Player の記録で判定した。SS-2 以降で AC14 の経路を判定に使う時も同じ読み方になる。step の status で読めるよう Harness の分類を見直すかは、Player の build を判定に使う次のスライスが決める。

### SS-3

- **変える所:** `SessionCellCompanionLoadDriver`・`MajorEventDriver`・源流の Add、Streaming の backend 2 本の統合。`IssuedSceneOperationRegistry`・`SceneTerminalTracker`・`SceneDirectorTerminalEvents`・`ISceneTerminalEvents`・`DistanceSceneOperations` の削除。
- **受け入れの向き:** §2.4 の 12 件を、「契約が保証するようになった」「頼らなくなった」「Game の判断として残る（理由つき）」に 1 件ずつ分類し、最初の 2 つは test か code の削除で示す。削除は、同じ保証が Framework の test に在る事を対応の表で示してから行う。Game の test の assert は弱めない。
- **数で測らない。** 行数は結果として記録するが、合否にしない。
- **SS-2 から移送した入力（2026-12-17。SS-2 の Phase D。どれも SS-2 の凍結条件の合否を変えない。根拠の行は SS-2 の HANDOFF の §2.3）:**
  1. **発行元を親の個体を指す `AddChild` へ移す。** SS-2 の受理の拒否は「閉じ始めた祖先が、その名前の最新の世代である窓」だけを抑える。明示の `Add` で次の世代が受理された後は、名前だけの Add はその次の世代に結ばれ、Framework は旧い枝と新しい枝の発行元を区別できない。旧い発行元の完全な遮断はここで行う。
  2. **待たれない旧い `BeginAdd` の `Request` の失敗が、個体の失敗でない時にログされない**（SS-1 から移送した 5 (d) のうち、解放の失敗に由来しない残り）。旧い入口の最後の扱い（§10 の 4）と一緒に決める。
  3. `AddAndCaptureStableAsync` の非正常経路は、SS-1 から移送した 7 のとおりここで読む。
- **完了（2026-12-17、PR #306）。** 2026-12-17 に A3 を凍結（revision 4、risk は外部計画レビューの指摘で `high` に上げた）。外部実装レビューの阻害の指摘 2 件（EX-1: 季節の Ready の通知からの停止の再入の後に発行元が残る、EX-2: 源流の失敗の回収で季節の解放が失敗すると次の季節を出せる）を B が直し、判定 C の取り直し（patch 28 件、13 件を取り直し 15 件を再利用）・証拠の監査・全回帰ゲートを通過した。5 つの発行元（季節・源流・距離のセル・companion・major Event）は親の個体を指す `AddChild` と個体の `Remove` で出し、Game の台帳（`IssuedSceneOperationRegistry`・`SceneTerminalTracker`・`SceneDirectorTerminalEvents`・`ISceneTerminalEvents`・`DistanceSceneOperations`）と Framework の `ITrackedSceneStreamingBackend` を消した。距離の backend は `IScenes` と親の個体の上の 1 本で、`IsLoaded` は「Ready の後で撤去が始まっていない」、`RequestRemove` は寿命の終わりで完了する。`IScenes.Remove` に撤去の span の水準（`SceneRemoveOptions`）を足した。上の「SS-2 から移送した入力」の 1・3 はここで閉じ、2 は SS-4 へ移した。§2.4 の 12 件の分類は §2.4。契約は `05-scene.md` §5.13・§5.14、`21-scene-streaming.md` §4・§8 へ harvest した。HANDOFF は削除した。最後の版は [`27dd1b3b` の SCENE_SYSTEM_SS3_ISSUER_MIGRATION.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/27dd1b3b6908e51a5d0fa4cd630120e379d5b5fd/docs/handoff/SCENE_SYSTEM_SS3_ISSUER_MIGRATION.md)（以下で「SS-3 の HANDOFF」と書く物）。
- **SS-3 から残る入力（2026-12-17。SS-3 の Phase D。どれも SS-3 の凍結条件の合否を変えない）:**
  1. **`ISceneStreamingBackend.RequestAdd` の公開の doc comment が「Ready で完了」を明記していない**（SS-3 の独立レビューの R1-N1。`ISceneStreamingBackend.cs`）。次に `ISceneStreamingBackend` を触るスライスが明文化する。
  2. **季節が `InGameSession` の個体を親に出る事を、名指しの test が言明していない**（SS-3 の発見 C。AC8）。`DistanceSeasonIntegrationTests` の組み立ては Session の親を持たず、実 `InGameSession` を載せる `SeasonMajorEventPlayTests` は経路を通るが季節の `Parent` を assert しない。code（`SessionSeasonController.RequestSeasonAsync` の親の分岐）は計画どおり。assert を足すかは、次に季節の枝を触る担当（S-5 の A1 を含む）が決める。

### SS-4

- **変える所:** Switch・GoBack・履歴・表示を D へ移す。Add の手順からの遷移の起動（`Loading.cs:411-420`）を外す（SS-1 が先に外した場合は残りだけ）。Add / Unload の表示の引数を糖衣にする。`05-scene.md` の「SceneBase は遷移の API に触れない」と code のずれを、どちらかに合わせて閉じる。
- **遷移の結果を分けて返す。** 「新しい個体の Ready」だけでは足りない。新しい個体の Ready、旧い個体の Ended、演出の終了と回収、履歴の確定、失敗と取消の時にどこまで戻したか、を区別できる結果にする。
- **受け入れの向き:** D が A の internal を使わない事（機械で検査する。方法は A1）。重なった遷移の結果が決まっている事。表示の失敗と取消で表示が残らない事（今は Unload の Hide が finally に無い〔調査〕）。
- **test の中の手順で示す事（製品には入れない）:** §7 の「先に Ready、後で Remove」の手順が A・B の file を変えずに通る事。その手順で、新しい Add が失敗した時に旧い個体が残る事。旧い個体の Remove が失敗した時と、演出が失敗した時に、結果が終端まで決まる事。
- **2 巡目の入力:** R2-7。上の手順のうち少なくとも 1 つは実の Scene System を通す。
- **PR #285 が送った問い**（任意の重複遷移、Switch・GoBack の完了）はここが持つ。
- **SS-3 から移送した入力（2026-12-17。SS-3 の Phase D）:** 旧い member の最後の扱い（§10 の 4）を、`ISceneController` の糖衣化と同じ所を触るこのスライスで決める。SS-3 の後の呼び手（`32924053` で `git grep` で数えた。宣言・constructor の引数は数えない）:
  1. SampleGame の製品の code: `ISceneOperations` は 0。`AddScene` / `UnloadScene` は Editor の検証 probe（`SampleGameUnitPlayProbe.cs`）の具象の `AddScene` 1 か所だけ。`ISceneController` の利用は `SwitchScene`（`SceneFlow.cs` 3・`TitleScene.cs` 1）だけ。
  2. SampleGame の test: `AddScene` / `UnloadScene` の呼び出しが 7 file 40 行（`VfxScenePlayTests` 16、`EditorSnapshotCandidateIntegrationTests` 10、`LocalVfxEventPlayTests`（2 file）9、`SeasonMajorEventPlayTests`（2 file）3、`CellSceneTests` 2）。`ISceneOperations` は 0。
  3. Framework: 製品の code で `AddScene` / `UnloadScene` を呼ぶのは `Bootstrap`（`AbstractApplicationInitializer` の 7 行。最初の Scene の Add と Content Directory の切替）だけ。test は `Tests/Scene` の 22 file と `Tests/Rendering/Vfx`・`Tests/Streaming` の 2 file。`ISceneOperations` の呼び手は test（`SceneOperationTests`・`SceneOperationBoundaryTests`・`SceneDirectorTransitionTests`・`SceneLegacyCompatTests`・`SceneInstanceContractTests`）だけ。
  4. **待たれない旧い `BeginAdd` の `Request` の失敗が、個体の失敗でない時にログされない**（SS-2 から SS-3 へ移送した入力の 2。SS-3 は扱っていない）。旧い member の扱いと一緒に決める。
- **完了（2026-12-20、PR #308）。** 2026-12-20 に A3 を凍結（revision 5、owner の指示）。Switch・GoBack・履歴・表示を、`IScenes`・`ISceneInstance` の公開の契約だけで書いた遷移の層 `ISceneTransitions`（`OneStarMaker.Runtime.SceneSystem.Transitions`）へ移した。結果は段ごとに分かれた固定の値（`SceneTransitionResult`）で返り、重なった遷移は同期に `Rejected(Busy)`、履歴は寿命の段が両方成立した時だけ変わり（版で途中の `ClearHistory`・閉鎖に勝たせない）、到着は Ready の前の祖先の Ready を含む。`SceneDirector` が層を作って持ち、`SceneBase` に `Transitions` を注入する。旧い `SwitchScene` / `GoBack` / `ClearHistory` は糖衣。`CreateTransitionPlan` / `SceneTransitionPlan` を消し、旧い Add / Unload は Show を始めたら Hide を 1 回試みる。SampleGame の Title・Home・Result・`SceneFlow` を遷移の層へ移した（連鎖は Game が持つ）。Phase B の最初の実測で base の寿命の調停の停止（ロード中の個体の `OnStabled` から自分を外す遷移の後に同じ hook が投げる）が遷移の層でも再現し、寿命の契約を変えない修正 SS-4a（PR #312）を先に入れて取り込んだ。外部実装レビュー 3 巡（阻害 2 件を直した）、発見 C（阻害なし）、独立レビュー 2 巡（1 巡目の阻害 2 件: 偽 null の `??`、Show の途中の閉鎖と呼び手の取消の優先。B で直した）、判定 C（GO。限定 run 114 件、patch P1〜P30 は名指しの test が全部赤。P30 は証拠の監査 1 巡目の指摘で旧い入口からも見える形に当て直した）、証拠の監査（2 巡目で PASS）、全回帰ゲート（4562 件、failed 1 を既知の失敗として受容。Issue #314）を通過した。契約は `05-scene.md` §5.5・§5.14 へ harvest した。HANDOFF は削除した。最後の版は [`62488ae3` の SCENE_SYSTEM_SS4_TRANSITION_CONTRACT.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/62488ae3a4087e9c9314b0722c5132f64352494f/docs/handoff/SCENE_SYSTEM_SS4_TRANSITION_CONTRACT.md)（以下で「SS-4 の HANDOFF」と書く物）。上の「SS-3 から移送した入力」は旧い member の扱い（§10 の 4）で閉じた。4 の待たれない `BeginAdd` のログは `ISceneOperations` の削除（SS-5）と一緒に消える。
- **SS-4 から残る入力（2026-12-20。SS-4 の Phase D。どれも SS-4 の凍結条件の合否を変えない。SS-4 の HANDOFF の §2.6・§7・§8）:**
  1. **base の寿命の調停の停止（I4 の 11 組）のうち、AC25 が再現しなかった順**は、寿命の調停を今の契約のまま直す後続の slice が持つ（反例の test は PR #309 の branch の `SceneNoReadyHoldTests.EveryRemoval_Converges`）。`Remove/*/PStabled` の 6 組は SS-4a で直り、`Legacy/*/PStabled` の 5 組も SS-4a の head で終わった（観測。SS-4a の HANDOFF の §7）。
  2. **解放の失敗が Update の活性化を止める不具合**は、PR #311 が持った（owner の指示、2026-12-20。SS-4 の §2.6 では 1 と同じ後続の行に入っていた）。PR #311 で実装した（2026-12-20。gate は判定のたびに `SceneDirector` の internal の読み口 `HasSceneInTransition` を読み、通知の写しを持たない。判定 C は GO、全回帰ゲートは通過）。契約は `docs/updater/UPDATER_CURRENT_SPEC.md` の `UpdateSystemHost` の節へ harvest し、HANDOFF `UPDATE_ACTIVATION_GATE.md` は削除した。§2.6 の UpdateSystem の行にも反映した。
  3. **遷移の重なりを拒否でなく待ち合わせにする需要**は、利用者が現れた時の後続とする。
  4. 全回帰ゲートで受容した失敗（Build を伴う test の URP Lit の shader の compile の out of memory。SS-4 の差分は届かない）は Issue #314 に結んだ。

### SS-4a

- **由来（2026-12-20）:** SS-4 の Phase B の最初の実測で、遷移の層の `Switch(P, Y)` を `P` の `OnStabled` から出し、その後で同じ `OnStabled` が投げると、遷移が終わらなかった（SS-4 の HANDOFF の I4・D-10。HANDOFF は branch `claude/ss4-transition-contract` に在る）。根は base の寿命の調停の停止で、遷移の層ではない。
- **範囲:** `Remove/*/PStabled` の 6 組だけ（反例は PR #309 の branch の `SceneNoReadyHoldTests.EveryRemoval_Converges`）。`Legacy/*/PStabled` の 5 組、解放の失敗が Update の活性化を止める不具合は入れない（SS-4 の §2.6 の後続の行のまま。行き先は SS-4 の Phase D で決めた。上の SS-4 の「SS-4 から残る入力」）。
- **SS-4 との関係:** SS-4 は、この slice が `develop` に入って branch へ取り込むまで判定 C へ進まない。
- **完了（2026-12-20、PR #312）。** 2026-12-20 に A3 を凍結（revision 1、owner の指示）。失敗した群の回収の「根をこの回収が外すか」の判定（`SceneDirector.FailedLoadCleanup.cs` の `RootReclaimedHere`）を、根を実際に外す分岐と同じ述語 `!HeldByOtherExecutor(root, root.ClosedByAncestor)` にした。`Remove` の保留で自分の `NecessaryAlways` の子に印を立てた個体が `OnStabled` で投げても、回収はその印を別の撤去の物と読まず、`RemoveScene` の既存の drain で子を 1 回の 3 相で引き取る。寿命の契約（§5.14 の本文）・公開 API・`SceneState` は変えていない。test は `SceneRemovedLoadFailureTests`（AC1〜AC4、19 case。外部実装レビューの非阻害の指摘で、AC1 は各世代の解放がちょうど 1 回である事も言明する）。発見 C・独立レビュー・判定 C（GO、patch P1〜P4 は名指しの test が赤）・証拠の監査（PASS）・全回帰ゲート（4509 件、failed 0）を通過した。`05-scene.md` §5.14 の「確かめていること」へ harvest した。HANDOFF は削除した。最後の版は [`7ded669b` の SCENE_REMOVE_PSTABLED_STALL.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/7ded669bcd4e71335f2d4f2abd551cec43a5d7d0/docs/handoff/SCENE_REMOVE_PSTABLED_STALL.md)（以下で「SS-4a の HANDOFF」と書く物）。
- **SS-4a から残る入力（2026-12-20。SS-4a の Phase D。どれも SS-4a の凍結条件の合否を変えない）:**
  1. **SS-4 へ:** SS-4 の branch へ `develop` を取り込み、AC25 の (a)（遷移の層の `Switch(P, Y)` を `P` の `OnStabled` から出す）を流す。判定 C の観測（D-3）で、PR #309 の branch の `EveryRemoval_Converges` の `Legacy/*/PStabled` の 5 組（旧い `UnloadScene` をロード中に出す順）も、SS-4a の head で全部終わった（合否にしていない観測。SS-4a の HANDOFF の §7）。SS-4 の §2.6 の後続の行のうち、この 5 組の分は閉じたと読める（SS-4 の A1 で確かめる）。
  2. **AC3・AC4 の解放の観測**（独立レビューの R1-N1）。`SceneRemovedLoadFailureTests` の AC3（`R` の撤去が部分木を引き取る）・AC4（旧い `UnloadScene`）は解放を「高々 1 回」でしか見ない。SS-4a が変えていない既存の撤去の経路の観測なので、Scene の test を次に強めるスライスが決める。
  3. **回収の comment の印の出所の列挙**（発見 C の移送 1）。`ReclaimFailedGroupAsync` の待ちの前の comment は、群の中の根でない `NecessaryAlways` の子の保留が立てる印を挙げていない（code は正しい）。§2.4 の入れ子の行（SS-4 の §2.6 の後続）と一緒に直す。

### SS-5

- **変える所:** `SceneDirector` の内部を §6 の境界へ。終端処理・回収・合流の型の重複を畳む。状態遷移の所有を 1 か所にする。`UICommon` の具象への依存を port に替える。Unity の I/O の差し替えを、派生の override から C の差し替えへ移す。
- **受け入れの向き:** 公開の契約と観測の出力が変わらない事（既存の test と patch の再利用の点検で示す）。個体の印の書き手が境界ごとに 1 つである事。`AddSceneCore` に当たる所が、1 つの変わる理由だけを持つ事（構造レビューで見る）。
- **分割の検討:** 広いので、A1 で B・C（個体の手順と実体）と A・E（調停と観測）に分けるかを決める。
- **完了（2026-12-30、[PR #385](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/385)）。** 個体の印と終端処理の書き手、回収・合流の型の重複、`SceneState` を書く所は、K2c（[PR #367](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/367)）で 1 か所になった。その後の残りは、次のとおり決めた。下の移送した入力のうち、ここに無い物は済んだか、対象の code が無くなった。契約は [Architecture §05](../../unity/Assets/Docs/Architecture/05-scene.md) の §5.9・§5.14 に在る。計画・採否・patch の一覧は、[削除する前の HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/2733bac754e3a207ffa9e4a5a120810d6e07feb9/docs/handoff/SCENE_SYSTEM_SS5_SCENE_BODIES.md) に在る。

  | 残り | 決定 |
  |---|---|
  | 実体の I/O の差し替え口 | **した。** `SceneDirector` の `protected virtual` 2 つを消し、internal の `ISceneBodySource`・`ISceneBody` へ移した |
  | 親の定義の循環 | **した。** 最初の `Add` が、循環した identity を並べた例外を投げる |
  | 解放のやり直しが失敗し続けると、控える例外が増える（K3 の「残る入力」の 1） | **した。** 段ごとの最初の 1 件と、最後の 1 件だけを持つ |
  | test の comment に残る旧い入口の名前 | **した** |
  | `NecessaryAlways` の子の解放の失敗が、親の再 Add を止める | 済み（K3 の `RetryRelease` が回復の口になった） |
  | `UICommon` を port に替える | しない。実装が 1 つで、差し替える test も無い |
  | 遷移の層の組み立てを Director の外へ出す | しない。寿命の調停は K2c で `SceneKernelHost` へ移り、Director は入口と組み立てになった。外へ出すと、2 段の結線と「未結線」の状態が増える |
  | content の記録の読み口を interface へ出す | しない。読むのは Editor の検証 probe 1 つである |
  | `WaitService` の token で取り消した待ち手が残る | しない。残るのは個体が公開か終わりに着くまでで、上限が在る |
  | 遷移の memory の警告の文 `after SwitchScene` | しない。観測の出力なので変えない |
  | 遷移の span と memory の警告の発行を観測へ寄せる | しない。観測の項目を変えるスライスが、変える時に寄せる |
  | IL の検査器が `Type.InvokeMember` を拾わない | しない。製品の code に使う所が無い |

  検証: 判定 C は GO、証拠の監査は PASS。受け入れ条件の Unity の test が全部通り、誤った実装の patch 14 種は全部、名指しの test を赤にした。Player の構成で Runtime の script が compile できる事も確かめた。全回帰は、計画のとおり流していない。Player の build と起動では確かめていない。
  後続の入力:
  - 登録された `A1` の親が表に無い `B'`、登録された `B2` の親が表に無い `A'` のように、同じ identity の別 object が表の外に在る定義は、1 つの鎖の中では循環しないので拒まない（SS-5 の前と同じ。process は落ちない）。同じ identity の別 object を拒むかは、Generate の時の検査（[PR #264](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/264)）の問いである。
  - `SceneKernelHost.cs` は 486 行で、500 行の警報に近い。次に触るスライスが、定義を読む処理を分けるかを決める。**分けた（2027-01-01、[PR #424](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/424)、OSM のリファクタの R2）。** 定義の規則と実行中の寿命は、変わる理由も失敗の仕方も違うためで、定義を読む処理は `SceneDefinitionReader` に移し、寿命の判断は中核に残した。`SceneKernelHost.cs` は 394 行になった。
  - `RegistryBody.Unload` は分岐なしに台帳の unload を呼ぶ 1 行なので、宣言の在る論理 node で台帳が呼ばれた事を直接に見る test は無い。ここに分岐を足すスライスが test も足す。
- **SS-4 から移送した入力（2026-12-20。SS-4 の Phase D。どれも SS-4 の凍結条件の合否を変えない。SS-4 の HANDOFF の §2.5 の D-6、§2.6、§7 の発見 C）:**
  1. **`ISceneOperations`（`BeginAdd` / `BeginUnload`）と `SceneBase.SceneOperations` を削除する**（SS-4 で廃止に決めた。§10 の 4）。**「次の作業」の 7（[PR #357](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/357)）で消した。** `SCENE_SYSTEM_SS5_PRE_INVESTIGATION.md` の 5f はこれで済み、SS-5 には残らない。
  2. **遷移の層の組み立てを Director の外へ出す**（今は `SceneDirector` の constructor が作る）。test の組み立て（`TestableSceneDirector`、SampleGame の test の reflection の組み立て 3 か所）が全部変わるので、A の境界を出す時に一緒に動かす。
  3. **遷移の span と memory の bottleneck の発行を観測（E）へ寄せる。** SS-4 は今の発行を遷移の層へ移しただけで形を変えていない。`SceneTransitionOptions.TelemetryTags` は受けるだけで span に載らない（base の `SwitchScene` も載せていなかった。発見 C の C-4）。
  4. **IL の参照の検査器は `System.Type` の上で完結する reflection（`Type.InvokeMember` 等）を拾わない**（発見 C の C-2）。SS-4 の I1 の定め（`System.Reflection` の member、`Type.GetType`、`Activator`）のとおりで、製品の code も使っていない。A の境界を検査器で守る時に範囲を決める。
  5. **距離政策の候補の検査（R-3）が、旧い糖衣（`SceneDirector.Transitions.cs`）と遷移の層（`SceneTransitions.cs`）に同じ文言で 2 つ在る**（発見 C の C-3。D-11 の決定どおり）。**「次の作業」の 7 で糖衣を消し、遷移の層の 1 つだけになった。**
- **旧い入口の削除（「次の作業」の 7、[PR #357](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/357)）から移送した入力（2026-12-27。どれも、そのスライスの凍結条件の合否を変えない）:**
  1. **取り残される祖先が在る。** 要求 C1 の手順が祖先 P を作り、P の PreLoad の途中で C1 が取り下げられ、P には別の要求が在るとする。ここで P の hook が自分で取消の例外を投げると、P は `PreLoading` のまま残り、P への要求が決着しない。C1 の手順は自分が閉じているので取消と読んで P を回収せず、P は手順の触れた祖先にまだ入っていないので引き継ぎもされない。P が残る事は run で見た。要求が決着しない事は code の読みである。旧い入口を消す前からの振る舞いで、直す所は Director である。起動処理は、この場面でも正常に戻る。**済み（K2c）。** P への要求は、投げた例外で `NotReady(Failed)` になり、P は終わり、次の Add は Ready になる。
  2. **親の撤去で閉じた、ロード中の子の hook・`ViewIn` の例外が、どこにも出ない。** 要求は `ParentRemoved`（`Failure` なし）で決着し、log にも残らない。log に出すかを、失敗の観測を整理する時に決める。**済み（K2c）。** 閉じた後に戻った失敗は、Warning で 1 回出す（`OperationCanceledException` は出さない）。
  3. **起動処理が失敗の時に待つのは、失敗した祖先の片付けだけである。** その上に、その祖先のためだけに作られた祖先が居ると、その片付けは起動の後始末と重なりうる。**済み（K2c）。** 起動は、閉じている祖先の全部の終わりを待つ。
  4. **`StartupSceneRequests` の待ちは、失敗を渡す手順が、途中で待たずに回収を立てる事に依っている**（1 回の譲りで足りる理由）。その間に待ちを足すと、起動処理が早く戻る。`StartupSceneRequestsTests` の `Add_JoinedAncestorOfWithdrawnRequestFails_WaitsOnlyForRunningCleanup` が見張る。**済み（K2c）。** 待ちは、閉じている祖先の `WhenEnded` を読む形に替わり、譲りの回数に依らない。
  5. **小さな残り。** `ScenePair.PendingUnload` は `false` を書くだけの別名として残る（K2c で型ごと消えた）。遷移のメモリの警告の文は `after SwitchScene` のままで、ロードの側の `Add memory` と揃っていない（`SceneTransitionsTests` が文字列を見る）。test の comment 3 か所（`SessionSeasonControllerTests`・`SeasonMajorEventPlayTests`・`SceneDirectorSceneScopedAssetLoadTests`）に、旧い入口が在るように読める文が残る。次にその file を触るスライスで直す。
- **K1a の結果と、K1b・K2 への入力（2026-12-21。PR #316 の Phase D。研究の文書（PR #315、未マージ）の §11 がまだ program へ移っていないので、ここに書く）:**
  1. **答え: 成り立った。** 研究 §6 の中核の規則の組を C# で書いた（`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/`、9 file、全部 `internal`、製品から呼ばれない）。組み合わせごとの例外は足していない。閉じる規則は 2 つのままで、子の種類・定義の順による分岐は無く、片付けを始める箇所は 1 つである。検査は `tools/SceneKernelOfflineTests/`（使い方と作りは同じ folder の README）。判定 C は GO で、誤った実装の patch 47 本と「中核の無い状態」の 1 本は、どれも名指しの検査を赤にした。言えるのは、§5 の予算と 3 個までの名前の形の中だけである
  2. **探索の規模と所要（判定の run、16 論理 core の Release、単独）:** 57 シナリオ・契約の例 21 件・await の地図 15 件・鍵の検査 3 件の全 96 件が 292.7 秒で、状態は約 1,233 万、遷移は約 4,606 万。CI（4 vCPU）では約 16.5 分（job の上限は 30 分）。予算を広げるか、形を 4 個の名前へ広げる時は、所要が CI の上限に先に当たる
  3. **計画の途中で見つかった誤りと、その形:** revision 4 は外部レビューの反例（閉じる規則を 1 個体ずつ当てると、終わりの理由が見る順で入れ替わる、など）で revision 5 へ改めた。revision 5 の実装では、外部実装レビューが 2 件（撤去の後に戻った `OnStabled` の失敗の記録、同期の完了の後の通知の探索）、発見 C が 1 件（根でない個体が実体へ下りる guard が、同じ閉鎖の仲間だけでなく閉鎖の根の部分木の全部を待っていた）を見つけた。最後の 1 件は全部の検査を通っていた。S6・S16 は撤去の順の必要条件だけを見るので、guard が表より長く待っても見分けない。**K1b の入力:** 待ちの過不足は、今の `SceneDirector` と効果の順を突き合わせる時に差として現れる
  4. **K1b が答える事:** 今の `SceneDirector` を、偽の factory と偽の実体の I/O で、完了の順を握って決定的に動かせるか。K1a の契約の例と同じ入力列で観測（hook の順、`SceneState` の通知、要求と Remove の結果）を記録し、Δ を除いて一致するか。ViewIn の失敗の後の ViewOut。`SceneState` の通知の順。見る順（作った順）で決まる再入の結果が今の製品と合うか（Δ を外した中核の変種で、除外なしの一致を見る 1 本。PR #315 のコメント 7885888791 の 3）。K1a の契約の例と await の地図は、K1b で現行の実装に当てられるように、観測の語彙で書いてある
  5. **K1b か、K2 の前の規則の組の改訂で owner が決める事:** 戻らない段からの出口を、事実として持つか（同じコメントの 2）
  6. **K2 の A0 の入力:** Δ1・Δ4・Δ5・Δ6・Δ7 の採否。既存の test の書き直しの量。Unity の上の振る舞い（同じ frame の完了の順、unload の失敗の形、VfxSystem の回収）。pump の走査の費用（streaming の個体の数）。閉鎖（`Dispose`）の時に残った実体・scope・走っている段の片付け（中核は出口を走らせない）。中核を engine を参照しない独立の asmdef へ移すか（owner の承認が要る）。K2 は製品へ配線するので `risk: high` にする
  7. **一様な入れ子の撤去の順（研究の `uniform`）、遅らせた解放、予算で持つ形、隔離の解除** は K3・K4 が持つ
- **K1b の結果と、K2 への入力（2026-12-22。PR #318 の Phase D。最後の版は [`f3350273` の SCENE_KERNEL_K1B_COMPARISON.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/f3350273623bdd9cbea0218eb91bbbe21382d808/docs/handoff/SCENE_KERNEL_K1B_COMPARISON.md)（以下「K1b の HANDOFF」）。答えの行ごとの原因と根拠は判定 C の evidence bundle（task `scene-k1b-comparison` の `evidence stage`、`judge-v4/ac6-classification.tsv`。形の記号は前の判定 C の bundle の `judge/today-clusters.json`）。上の K1a の 4 への答え）:**
  1. **答え: 動かせた。Δ を全部外した中核の変種（`today`）は、今の Director と除外なしでは一致しない。** 今の `SceneDirector` を、偽の factory と偽の実体の I/O で、段の完了の順を台本で握って決定的に動かせた（同じ台本の 2 回と、静まりの frame を 4 倍にした 1 回で観測が全部同じ）。Director の code と既存の test の double は変えていない。同じ台本の 607 本（K1a の契約の例と await の地図を写した 36、K1b の台本 31、`today` の探索から生成した 540）を、7 つの組（`today`・`default`・`delta-<Δ>` 5 つ）× 9 つの観測の種類で比べた。`today` で全部の種類が `MATCH` の台本は 2 本、`notice` を除いて全部 `MATCH` は 220 本（生成 185 本）。`today` の `MISMATCH` 2,532 行（台本, 種類）は全部、原因 1（変種の表が今の契約を写し損ねた）1,628 行か、原因 3（Δ の外の中核の規則が今の契約と違う）904 行に分かれ、原因 2（変種の実装の誤り）・4（今の Director の欠陥）・5（道具の誤り）と「分からない」は 0。5 つの Δ は全部、閉じる規則 2 つ・片付けの始まり 1 つのまま切替として書けた（「今の形で切れない」Δ は無い）。道具は test の code として残る（`unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/`、使い方と出力の読み方は同じ folder の README。変種と生成は `tools/SceneKernelOfflineTests/README.md`）
  2. **判定と検証:** 判定 C は GO（head `a67b566e`）。AC-1〜AC-10 を満たし、誤った実装の patch 21 本は全部、名指しの検査を赤にした。その前の判定 C（head `f1a8fc77`）は NO-GO で、J1（CI の job が遅い runner で 30 分の上限を越えた）と J2（2 つの adapter が Remove の結果の key を違う順に振り、同じ写しを `outcome` の `MISMATCH` にした。原因 5）だった。J2 は中核の adapter で直し、行ごとに取り直した答えでは J2 の 2 行だけが `MATCH` に変わり、他の行は歩・左・右まで同じだった。J1 は A3 後の例外承認 E1（owner、2026-12-21）で、探索の予算・シナリオ・検査の中身と各 job の上限を変えずに、CI の job を検査の群 `k1a`・`k1b` の 2 つに分けた（PR head で 10 分・14 分）。全回帰ゲートは head `d34d6129` で通過（`-WithGraphics`、5,801 件・failed 0、自然終了）。`risk: normal` で独立レビューと証拠の監査は省き、担当は全部同じ系列の別 session である（共通の盲点がありうる）
  3. **所要（K2 の A0 が、今の Director の完了の順の総当たりを判断する入力）:** Director の 1 本は最大 38 ms・89 frame（607 本の最大）。.NET の引数なしの run は 192 件で 542 秒（手元の判定の run）
  4. **原因 1（変種の表の写し損ね。K2 で Δ を採るか、今の契約のまま配線するかを決める時に、表の行をこう直して読む）:** Δ7 (i): 自動生成の祖先の子の実体のロードは、祖先の `LoadUnityScene` の完了（Ready）の後（形 C01、208 本。最大の形）。Δ1 (c): 必須の子の未登録の世代への Remove はその場で閉じる（C05）。Δ1 (i): 祖先を作る途中・次の世代として待つ世代への Remove は、その場で閉じず決着させず、祖先の PreLoad も取り消さない（C12・C14・C18・C27・C36）。Δ1 (d): 需要 0 でも Ready まで進めて Ready を出す（C13・C25・C26）。Δ6 (a) の Active: 親の `Initializing` で子を始める（C19）。Δ5: drain の間に子は `Stable` まで進む（C28・C29）。Δ1 (ii): 遅らせた Remove の下の必須の子に Ready が成立しない（C31・C33）。Δ1 (b)（C37。`default` が `MATCH` で `today` が `MISMATCH` の唯一の形）
  5. **原因 3（Δ の外の中核の規則が今の Director と違う。新しい Δ の候補として K2 の A0 へ）:** 実体の無い世代への unload（Director は呼ぶ。C02・C10・C22）、`PreUnloading` を書く時点（C03・C09）、`LoadCanceled` を書く個体（C04・C08〜C10・C20）、ViewIn の失敗の後の ViewOut（C06・C08）、世代の生成の手順の中の失敗の終わりの理由（C07・C11・C20）、祖先の個体を作る時点（C15・C21）、実体のロードの失敗の後の unload（C17・C35）、必須の子の失敗の終わりの理由（C22）、通知の中の `Dispose`（C23）、上の物だけが効く時の終わりの理由（C24）、再入の結果（C30）、待つ次の世代の取り下げ（C32）、取り下げた子の終わりの理由（C34）。`SceneState` の通知の順: Director は `PreLoading`（と `PreUnloading`）の通知を遷移の前に出す（`SceneDirector.Loading.cs:1319-1323`、`SceneDirector.Unloading.cs:411-421`）。中核は通知と遷移が同じ物なので、`notice` の 598 行は全部、最初の `PreLoading` の通知のその場の状態の 1 項目で違う（原因 3。後の通知は `K1B-DUMP` の `notice` 列を直接比べる。`transition` は状態遷移の列）
  6. **Δ ごとの影響（`delta-<Δ>` の組が `today` と違った行の数 / 全 5,463 行。その Δ だけを入れた変種と `today` の差）:** Δ1 1,025、Δ4 64、Δ5 28、Δ6 22、Δ7 2,148。変種の表の行ごとに、その行を使って差が出た台本（`EFFECTIVE`）の数: `Δ1.i` 5、`Δ1.ii` 51、`Δ1.a` 17、`Δ1.b` 19、`Δ1.c` 14、`Δ1.d` 43、`Δ4` 28、`Δ5` 2、`Δ6.b` 3、`Δ6.c` 1、`Δ6.d` 1、`Δ7.i` 19、`Δ7.iii` 23。`Δ6.a`（受理の時に親が Active なら子をすぐ始める）は 0 本で、外した規則と入れた規則が同じ行である（観測が変わりえない。判定 C が code で確かめた）
  7. **await の地図の 15 本:** 今の Director は 11 本で止まる。K1a の既定の中核の 8 本に、`stabled_awaits_self_removal`・`required_stabled_awaits_root_removal`・`nested_required_awaits_root_removal` の 3 本が加わる。`today` の変種も同じ 11 本で止まり、15 本とも `today` と Director の `script` は `MATCH`
  8. **K2 の前の規則の組の改訂（戻らない段からの出口。上の K1a の 5）への入力:** owner は 2026-12-21 に、K1b では扱わず K2 の前の改訂で決めると決めた（K1b の HANDOFF の §2.6 の U1。今の Director には同じ出口が無く比べる相手が無いため）。入力: (1) 「待ち手の決着・名前の隔離」と「遅れて戻る hook の完了・通常の片付け」を別の問いとして書く（待ち手を決着させても、走っている hook が触る祖先の資源を破棄してよい根拠にはならない）。(2) 循環待ち、遅延復帰、永久未復帰の 3 つで、待ち手の残数と資源の残存を別々に K1a の探索器で検査する。(3) PR #315 のコメント 7899386324 の Python の model の結果は C# の合格の根拠に含めない。(4) 上の 7（今の Director は K1a の中核より 3 本多く止まる）
  9. **K2 の A0 の入力（上の K1a の 6 に足す）:** Δ1・Δ4・Δ5・Δ6・Δ7 の採否は、上の 4〜6 の差で決める（どれも、今の契約のまま配線した時に残る差か、Δ を採った時に変わる振る舞いかとして読める）。今の契約のまま配線するなら、先に 4 の写し損ねと 5 の原因 3 を変種と中核の規則へ入れ、`today` と Director の一致を取り直す。原因 4 は 0 だが、判定 C は `05-scene.md` の契約と照らす深さでは読んでいない。C04・C22・C32・C34 の根拠は写しの観測と規則の読みで、Director の code の行までは辿っていない。比べていない物: `today` の `UNVERIFIED` 7 本（`ancestor_with_own_demand_survives`・`child_end_restarts_parent`・`demand_lost_in_two_branches`・`demand_lost_together_withdraws_all`・`ondemand_child_starts_at_parent_active`・`reentry_follows_creation_order`・`release_failed_waits_children`）、生成で写せなかった遷移の種類 23（`ScopeRelease` が処理待ちの間の入力）、名前つきと `grid` の外の形、手で書いた台本と生成した台本の外の完了の順。変種の表が書いていない重なり: Δ5 で drain を待つ個体は閉じていないので、それを親に指す `AddChild` を受理しうる。旧い世代が外れる途中の親の名前の次の世代を名前だけの `Add` が作った時、変種は `Δ7.i` を当て `Δ6.d` を当てない（K1b の HANDOFF の §7.1 の N1・N2）。後始末として K2 が持つ物: K1a の契約の例が 2 箇所（`tools/SceneKernelOfflineTests/KernelContractCases.cs` と `KernelComparison/Core/` の写し）に在る事の解消（それまでは .NET の `k1a-copy` が 2 つを結ぶ）、採った Δ が決まった後の変種の切替（`KernelContractVariant`。Runtime の assembly に入っている）の撤去。比べる道具の答えの行は今は assert ではないので、配線の後に assert へ替えられる。.NET の検査を足す時は、id の接頭辞が CI のどちらの群に入るかを確かめる（`tools/SceneKernelOfflineTests/README.md`）。K2 は製品へ配線するので `risk: high`（K1a の 6 のまま）
- **K2 の分け方（2026-12-22。K2a の A1。担当の決定）:** K2 は 3 つに分ける。独立に失敗しうる未知が 3 つ在るからである。
  1. **K2a 規則の改訂**（完了。2026-12-22、[PR #321](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/321)。最後の版は [`273521bb` の SCENE_KERNEL_K2A_ABANDON.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/273521bb14270d6898f2c7b5109fea72107e9fc4/docs/handoff/SCENE_KERNEL_K2A_ABANDON.md)（以下「K2a の HANDOFF」））: 上の K1b の 8 の「戻らない段からの出口」を中核へ足した。製品からはまだ呼ばれない。
     - **答え: 言えた。** 外から 1 回書く見限りの事実（`SceneKernel.Abandon`）を足しても、変わるのは待ち手の決着と名前の扱いだけで、撤去の順・片付けの待ち・関係の無い個体の進行は変わらない。規則の意味と検査の読み方は `tools/SceneKernelOfflineTests/README.md` の「見限り」。言えるのは、そこに書いた予算と 3 個までの名前の形の中だけである（2 回の見限り、2 つ以上の戻らない段、再入との組み合わせは、契約の例の外では見ていない）。
     - **検証:** 判定 C は GO（引数なしの 266 件、広い形 `k2a-wide` の 33 件が全部 `PASS`。見限りを書かない入力の探索は base と数が全部同じ。誤った実装の patch 17 本は全部、名指しの検査を赤にした）。全回帰ゲートは head `865e950a` で通過（`-WithGraphics`、5,823 件・failed 0。XML の完成の後に既知の終了 stall で止めた run）。`risk: normal` で独立レビューと証拠の監査は省き、担当は全部同じ系列の別の文脈である（共通の盲点がありうる）。`k2a-wide` は CI に入らないので、中核の規則を変えるスライスは手元で流す。
     - **await の地図:** 既定の中核で止まる 8 本は、待っている hook の個体を見限れば全部流れる。Δ を全部外した変種では 11 本が止まり、見限れば流れるが、保留された退場が `OnStabled` の戻りより先に始まる（Δ1 への依存。下の K2c の入力）。
  2. **K2b 仮配線の測定**（完了。終え方は `部分`。2026-12-23、[PR #325](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/325)。スパイクで、code は採らない）: 既定の中核を `SceneDirector` の後ろへ仮に繋ぎ、今の Director と同じ test・同じ操作を流して比べた。結果と owner の決定は、下の「K2b の結果と、その後の進め方」。
  3. **K2c 本配線**（[PR #367](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/367)）: 製品へ配線し、旧い寿命の code・変種の切替を同じスライスの中で消した。結果は下の「K2c の結果と残る判断」。
     - K2a の A2 から K2c への入力（扱いは「K2c の結果と残る判断」の表）: 受理の拒否に理由が無く、見限り（後で空く）と隔離（空かない）を呼び手が区別できない。見限りの `Remove` を成功に写さない。見限りが無い時の走査の費用。止まっている個体を値で読む口（今の `KernelSnapshot` は表示用の文字列）。Δ1 を採らない時は、K2a の規則（A2 の (a)）を「保留の待ちは飛ばさない」形に改めてから配線する。ほかの Δ を 1 つでも採らない時は、その規則の組で K2a の検査を流し直してから配線する。配線前の契約の判断: 子の OnAfterUnLoaded が走っている間も、祖先の scope を使えると約束するか（今の中核は、閉鎖の根でない祖先の scope を先に返す。見限りとは関係なく起きる。約束するなら guard の変更になる）。見限りの結果の解放の失敗は、偽が「まだ分からない」なので、最終の失敗は `InstanceEnded` と `NameQuarantined` から拾う（失敗した個体の下に戻らない hook が居ると、`InstanceEnded` は来ない）。
  - **Δ の採否は、K2b の差を見て owner が 2026-12-23 に決めた**（下の「K2b の結果と、その後の進め方」。Δ1・Δ4・Δ5 は条件つきで採り、Δ6・Δ7 は当時保留）。2026-12-28 に owner が Δ6・Δ7 も採ると決めた（次の作業の 8）。影響は均等ではない（K1b の 6: Δ7 が 2,148 行、Δ1 が 1,025 行、残りの 3 つは合わせて 114 行）。Δ を 1 つでも採らないと決める時は、今の契約の行を K1b の 4 のとおりに書き直し、K1a の判断点（閉じる規則が 3 つ目に増えないか、子の種類か定義の順の分岐が増えないか、片付けの始まりが 2 つにならないか）を当て、K2a の検査をその規則の組で流し直す。K1b が切替として書けたのは写し損ねた行なので、戻せる事はまだ確かめられていない。この作業は .NET の上だけで出る。
- **SS-1 から移送した入力（2026-12-16。SS-1 の Phase D）:** 通常の撤去と生成の失敗の回収の違い（片付けの hook の例外の扱い、回収の印、所有の解除）を teardown policy として 1 か所に整理する案。SS-1 の中での分割の前倒しは要らないと判断した。SS-2 の上の「SS-1 から移送した入力」の 1・4 と同じ所を触るので、SS-2 の結果の後に A1 で読む。
- **SS-3 から移送した入力（2026-12-17。SS-3 の Phase D。どれも SS-3 の凍結条件の合否を変えない）:**
  1. **content の記録の読み口**（§2.4 の 12）。Editor の検証 probe（`SampleGameUnitPlayProbe.cs`）が具象の `GetContentLoadRecord` を Loaded の通知の中で読む。Game の判断ではなく Framework の観測の口が無い事による。記録の読み口を interface へ出す（§8 の Content の行）。
  2. **`RunReadyRemoval` は Director の閉鎖の後に撤去が失敗した時、開いた撤去の span を閉じない**（SS-3 の発見 C の nit。`RemoveForRemovalAsync` は常に閉じる）。root の span で親の stack は持たず、閉鎖の後なので観測に残る害は無い。撤去の経路を 1 か所へ寄せる時（上の 6）に揃える。
- **SS-2 から移送した入力（2026-12-17。SS-2 の Phase D。どれも SS-2 の凍結条件の合否を変えない。根拠の行は SS-2 の HANDOFF の §6・§7・§8）:**
  1. **`GroupRootOf` の段数の上限と、`SceneResource` の親の定義の循環の検査**（C' の R2-1）。`SceneDirector.Instances.cs` の `GroupRootOf` は定義の親を 32 段で打ち切る。base から在り、使う所は Ready の前の需要の評価（`ExtendLineage`・`EvaluateOnce`・`EvaluateDemand`）だけで、受理の拒否（`CanAttachUnder`）にも部分木の数え（`IsUnder`）にも使わない。定義（`SceneResource.Parent`）を名前で引くので、上限は定義の循環の保護を兼ねる。外すなら循環の検査と一緒に決める。
  2. **`SceneDirector.TreeClosure.cs` の分割。** 977 行（計画の見積もり +250）。計画の 3 責務（結ぶ判定・drain・片付けの記録）に、失敗の分類の側（`Quarantine`・部分木の結果の確定）が同じ file に入っている。変更の理由が違うので、調停の切り出し（§6 の A）で割る。`SubtreeDrain` はその種になる。
  3. **Ready の手順で撤去を決めた個体の順。** `SceneDirector.Instances.cs` の Ready の手順は、需要 0 の予約で撤去を決めた個体に `IsClosing` を立てた後、部分木の印と drain の登録の前に外部の code（Ready の通知・継続）を走らせる。05-scene §5.14 の「閉じ始めの区間で外部の code の前に部分木を確定する」と字面が違う。祖先の鎖の判定と結ぶ時点の検査が閉じている部分木への受理を拒むので、凍結条件の違反を示す順序は見つかっていない。調停の整理で閉じ始めの区間の形に揃える。
  4. **名前で解決した親の受理の時点の判定。** 名前だけの Add で解決した親には受理の時点で `CanAttachUnder` を当てず、結ぶ時点の検査で落ちる。受け入れ条件の違反は無い。受理の判定の置き場所を整理する時に揃える。
  5. **`NecessaryAlways` の子の解放の失敗が、親の名前の再 Add を止める。** 子の名前の隔離で、親の次の世代の生成が隔離した子の名前に当たって `Failed` になる（親の名前を作り直せるのは、失敗した子が `OnDemand` の時だけ）。隔離と回復の範囲を決める時に扱う。解放の失敗からの回復（再試行、隔離した名前を解く手段）は、K3 で `IScenes.RetryRelease` として入れた（「K3 の結果と残る判断」）。
  6. **撤去の policy を 1 か所の部品へ寄せる構造の整理。** SS-2 は片付けの例外の規則を 1 つにし、記録して続ける関数を `RunCleanup` 1 つにしたが、file の割りは変えていない。上の「SS-1 から移送した入力」の teardown policy の案はこの形で読む。`WaitService` の token で取り消した待ち手が公開か終わりまで残る件（SS-1 から移送した 7）もここ。
  7. **締切の後でも Unity のロードの直後で取消の掃除へ入る案。** 閉じている部分木の子に `OnStabled` を呼ばずに済むが、`SceneState` の遷移の意味を変えるので B の切り出しと一緒に決める。

### K2 で製品への接続を判断する材料

以下は `develop` の `439553f1` を読んだレビューからの提案。K2a（見限り）、K2b（仮配線）、K2c（本配線）の呼び方は [PR #321 の計画](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/321) に従う。K2a の凍結条件、契約変更の採否、着手の順は変えない。

**なぜ中核を試すか。** #309 で見つけた停止の既知の 11 組は SS-4a の head で終わった。保留だけを外す試作では、後から投げた例外が要求に返らなくなった。#310 の「片付けを始める所を一つにする」は残したい。#315 から K1a へ進んだ利点は、誰かが撤去を引き取るはずだと複数の手順が推測する箇所を減らし、実際に使う候補の C# で完了順を入れ替えられることにある。独立な枝の I/O は重ねられること、Unity 側に同じ寿命判断がもう一組できないことを仮配線で見る。

**差の読み方。** K1b の GO は比較する道具についての判定。`today` は現行の近似で、`delta-<Δ>` はその近似に一つの変更を加えた時の差である。現行との互換性も、複数の変更を合わせた時の結果も、この差の行数からは決まらない。例えば両者が同じ待ちで止まれば `script` は `MATCH` になりうる。K2b では現行と候補に同じ操作を出し、先に書いた利用者の期待にもそれぞれ照らす。意図した変更、保つ保証の退行、未確認を分ける。現行の結果を一律に正解にせず、上の K1b の原因 3（Δ の外の差）も処理ごとに判断する。

**同じ歩の中で必要な順序。** K1b の `TraceRecorder.Render` は事象を個体ごとに並べる。同じ撤去で一緒に外す X・Y のうち、X の実体の unload が Y の論理の退場より先に始まっても、同じ歩の中なら `stage` の比較では区別できない。3 相の保証は「最初の unload を呼ぶ時に全員の ViewOut と PreUnload が済んだか」を実体の入口で確かめる。別の枝どうしに不要な順序を課さない。

| 操作 | 見分けること |
|---|---|
| `NecessaryAlways` が P → N → M と続く木を `Add(P)` で作り、M の `OnStabled` が P または N の撤去を待つ | 現行は両方停止。既定の中核は P 宛てだけ進む。保留をやめる Δ1 でも N は P の Ready を待つ。Ready 済みの親の撤去が後から Active になった子を外せる例と対にする（§05 §5.14、`KernelHazards`） |
| Ready 済みの親の下でセルの実体ロード開始 → retain 外で Remove → ロード成功 → 同名で再入 | Δ1 で最初の Add が Ready から `NotReady(Removed)` に変わると、#319 の `AddEnded` は `Completed` から `RemovedBeforeReady` になる。取消とは区別する。Stable 到達、解放、次世代の開始を別々に見る。Δ4 は別の操作（最後の要求の取り下げ直後の再要求）で世代の違いを見る |
| 親の撤去中にロード中の子が戻る（Δ5）。親が Active になる前の `AddChild`（Δ6）と、祖先を自動生成する名前だけの `Add`（Δ7） | Δ5 は呼ばれなかった hook と必要な片付けを照合する。Δ6・Δ7 は親の `OnStabled` を止め、子の PreLoad・実体ロードの開始を別々に記録する。親の service が使える時点、独立な枝の進行、到着までの時間を見る |
| 通常の UIView が登録後の `ViewIn` で失敗 → 同じ名前で再度表示（C06・C08） | `UICommon.AddUIView` は表示前に登録し、レイヤーによっては blocker も作る。中核は表示失敗時に ViewOut を要求しない。旧登録と blocker を誰が戻すかを決め、再表示と撤去が新しい View に届くかを見る |

**見限った後に利用者が進めるか。** K2a が決着させるのは要求と Remove。K2c で公開面を決める前に、次の二つを分けて試す。

- `Switch(A, "N")` で必須の子 N が Ready、親 P の `OnLoaded` は戻らない（`Switch_TargetAncestorFailsAfterTargetReady_FailsAtAddTo` の gate を開けない形）。ここで P を見限っても、N の要求は決着済み。`SceneTransitions.AwaitAncestorsReady` は P の `WhenReady` が false でも `WhenEnded` を待つ。提案は、公開の契約から祖先の見限りを知り、終了を先取りせず `AddTo` 失敗、履歴不変、Hide 1 回、Busy 解除まで進めること。遅れて P が戻っても遷移の結果は変えない。
- 非 Stable の P が残る間に別の Scene B が新しい Element を登録する。§2.6 のままなら B も活性化を待つ。P を判定から除くだけでは P の保留分まで一緒に活性化しうる。既存の Tick、B の新規登録、P の保留分を区別し、どこまで進めるかを決める。

**長時間の出入りと一度に進む量。** 次は `439553f1` の既定の中核を .NET 8（Release）で直接動かした観測。全段を `IKernelPort.StartStage` から同期に成功で返した。実機の所要や製品での上限は未測定。

- 親一つを Ready に保ち、同じ `OnDemand` の子を `AddChild` → Ready → `Remove` → 終了まで 4,096 回繰り返した。未終了は親 1 件、子の名前の待ち列は空、`Instances` は 4,097 件、親の `Children` は 4,096 件。`End` が枠を返しても `ApplyClosingRules` は過去の全世代を見る。生存数を固定して往復数だけを増やし、保持件数と 1 往復の走査量が増え続けない形を試す。古い個体への Remove の結果、遅れて戻る `OnStabled` の失敗の一度だけの記録、定義の子を生成済みという事実は残す。
- 別の中核で異なる名前の `OnDemand` の子を一つずつ Ready にしてから親を 1 回外した。子 1,024 件は全員終了。1,200 件では 2 回とも `InstanceEnded` 999 件の後に `PumpStepLimit`（10,000）を超えて例外になった。有限の木でも一度に進む量で上限に届く。対象規模での同期完了と分割完了を比べ、進行中の処理を中断せずに循環を検出できるかを見る。

**本配線の判断。** K2a の見限りは Δ1 が前提。保留を残す場合は、見限りがその待ちを飛ばさないよう規則を改める。他の Δ を外す場合も選んだ組で `abandon-*` を再検査する（#321 §2.4）。その上で、残す契約、変更を認める挙動、その根拠となる操作と結果を対応させる。見限りや終了を Game の台帳で補う必要が残る場合、または旧い調停を残さないと成立しない場合は、§1 の目的に戻って境界を見直す。SS-5 の構造整理は、その時点で残る責務を §6・§13 と照合して切り直す。

### K2b の結果と、その後の進め方（2026-12-23）

K2b の最後の版は [`b994cb04` の SCENE_KERNEL_K2B_WIRING_SPIKE.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b994cb042c3ba4b1cb3325ec6fec075a2084dc63/docs/handoff/SCENE_KERNEL_K2B_WIRING_SPIKE.md)（以下「K2b の記録」）。実験の code は branch `claude/scene-kernel-k2b-wiring` の `6be7b089` に在り、製品へ入れない（K2c の A3 まで残す）。生の証拠は task `scene-kernel-k2b` の `evidence stage`（ローカル固定。昇格していない）。`risk: normal` のスパイクで、実行・記録の確認・Phase D の担当は同じ系列の別の文脈である（共通の盲点がありうる）。

**前提（owner、2026-12-23）。** Streaming は Scene System の主な使い方ではなく、端の使い方である。端でない使い方だけなら、寿命の中核は要らない。それでも、端の使い方とその更に端まで追う事に価値を認めて、やれる所まで進める。ただし、性能が出ない安全性に意味は無い。追うのは、性能を出す安全性である。だから、費用（下の 4）を最初の関門にする。規模には上限を決め、その中で性能と安全を出す。上限の外は保証しない。

**K2b で分かった事。** 比べたのは「Δ を全部採った既定の中核」と「今の Director」の 2 つだけで、Δ を 1 つずつ採らない組は測っていない。数は Editor の EditMode・偽の I/O の物で、Player と実機は見ていない。

1. **中核で公開面を動かせる。ただし Q1（中核を唯一の寿命判断にできるか）の答えは `未判定`。** 配線した Director は、公開面（`SceneRequest`・`SceneRemoval`・通知・旧い入口）、`UICommon`、Streaming、VFX、Update の活性化の gate を、旧い寿命の手順へ 1 回も入らずに動かした。配線の正しさを見る test は 457 件中 456 件が通った（457 件は台本 456 本と、台本の数の検査 1 件）。台本 456 本のうち、9 種類の観測が全部中核だけの駆動と一致したのは 454 本で、1 本は両方が同じ歩で止まった未検査（`remove_deferred_closes_staged_child`。比べる test は不一致が無ければ通るので、通過の数に入っている）、1 本は先に名指しした観測の口の差である。`未判定` の理由は、旧い `UnloadScene` の相手の選び方（`TryGetHolder`）に配線の誤りが 1 か所残り、直して取り直していない事である（owner が、凍結した停止規則を文字どおり当て、取り直さないと決めた。直しても次にする事は変わらない）。規則を変えないと繋がらない所は見つかっていない。中核の外に残った判断 10 行と、足りない口 4 行には、無くすために中核へ足す入力・効果の名前が付いた（K2b の記録の §6.2 の Q1 の表）。
2. **先に書いた利用者の期待 105 単位のうち、100 は今も候補も満たす。退行は 4 単位で、全部 O9 である。** 通常の UIView の `ViewIn` が登録の後に失敗すると、候補では旧い View の登録と blocker が残る。同じ名前の次の世代の View も登録されるが、旧い登録が先に見つかるので、参照と撤去の `ViewOut` が旧い View へ届く。原因は、中核が `ViewIn` に失敗した個体の `ViewOut` を要求しない事である（K1b の 5 の C06・C08）。残りの 1 単位（O12f: 閉鎖の後に遅れて戻ったロードが、台帳へ登録される）は今の製品にも在る欠陥で、寿命の中核では直らない（`AssetManagement.LoadSceneAsync` が、閉鎖を確かめずに台帳へ登録する）。
3. **既存の test: 対照で通り候補で落ちた物は 94 件（method で 84 本）。85 件（75 本）は、安全かどうか分かっていない。** 落ちた言明の後ろに「残らない」「次の世代が始まれる」などの保証の言明が在り、落ちた後は走っていないためである。`契約の変更` と言い切れたのは 2 本、`test だけの書き直し` が 2 本、順序依存（単独では通る）が 5 件。退行と書いた test は無い。75 本の中に、原因を言えない 5 本（中核に当たる事実の無い読み口で落ちた）、測らない 8 本（配線が telemetry を書かない）、上の配線の誤りに当たる 3 本が在る（名前は K2b の記録の §6.4）。
4. **費用。** (a) 出入りの繰り返し（O15）: 中核は終わった個体を捨てない。同じ子の Add → Ready → Remove を 1,024 回繰り返すと 1,025 個体を持ち、64 往復の所要は 38 ms から 142 ms へ伸びた（今は 65 ms のまま）。初めは今より速く、約 280 回の往復で並ぶ見当である（線形に延ばした読み）。(b) 子の多い親の撤去（O16）: 子 1,200 の親を外すと、約 156〜158 秒の後に、1 回の pump の歩の上限（10,000）の例外で止まり、子 200 個体と親が残る（今は約 1.1 秒で全部終わる）。pump は 1 歩ごとに全個体を走査する。残りは、次に誰かが中核を呼ぶと最後まで進む（中核だけの試し）。どちらも段が同期に終わる形の数である。
5. **`Δ の外` で、利用者から見える差が 2 つ在る。** N7: 論理の段（`OnInitialize` から `OnLoaded` の戻りまで）を終えずに外れた個体には、`OnInitialize` が済んでいても `OnPreUnLoaded` が来ない。`CellCompanionScene` は `OnInitialize` で作った binder を `OnPreUnLoaded` で回収するので、回収が来ない形が在る（実害は測っていない）。N13: `ViewIn` の途中の撤去が、`ViewIn` の戻りを待つ。`TitleView`・`ConfirmDialogView` は入場の演出を待つので、演出の途中で閉じても、演出の終わりまで撤去が始まらない。ほかの差（N1〜N6・N8〜N12）は、頼っている製品の code が見つかっていない（K2b の記録の §6.3 の表）。
6. **Δ ごとの材料**（K2b の記録の §6.3 に 1 枚ずつ）: 変わる test は Δ1（Δ4 を含む）が 29 本、Δ5 が 6 本、Δ7 が 5 本、Δ6 が 0 本。操作の単位では、どの Δ にも退行は見つかっていない。Δ1 を採ると、ロード中に外した要求は Ready ではなく `Removed` で終わり、`OnStabled` の途中で外すと資源が返った後も `OnStabled` が走り続け、`MajorEventDriver` は正常な完了でもエラーのログを、`SessionCellCompanionLoadDriver` は Warning を出す。Δ5 を採ると、親を外した時にロード中の子は今の段の後で外れ、残りの hook は呼ばれない。Δ6 と Δ7 は子の始まる時点が逆の向きに変わる。Δ7（名前だけの Add）は、子の PreLoad が祖先の実体のロードと重ならなくなる（遅くなる向き）。偽の I/O では子の Ready までの frame に差が出ず、代価は測れていない（O6）。Δ6（親が Active になる前に受理した `AddChild`）は、親の `OnStabled` の戻りを待たずに子が進む（早くなる向き）。親の `OnStabled` を握る間、今の子は `Pending`、候補の子は Ready だった（O5）。
7. **見限りの後の遷移（O13。観測だけ）:** 今の公開の code のままでは、親を見限っても遷移は止まったままで、親が戻ると、行き先が Ready に達しているのに `Failed` で終わり、履歴に載らない。

**owner の決定（2026-12-23、2026-12-28 更新）。**

| 対象 | 決定 |
|---|---|
| Δ1（Δ4 を含む）・Δ5 | 条件つきで採る。次の作業の 4 で保証の破れは 0 件、N7 の修正は次の作業の 1 で済んだ。K2c の受け入れ条件に、`MajorEventDriver`・`SessionCellCompanionLoadDriver` が `Removed`・`ParentRemoved` で終わった要求を Error・Warning にしない確認を入れる |
| Δ6・Δ7 | **2 つとも採る（owner、2026-12-28）。** 子の到着時間の追加測定は行わない（owner、2026-12-27。理由は下の「次の作業」の 6）。規則の組は 8 で確定した |
| N7・N13 | 今の振る舞いを保つ（親か自分が外されて `OnLoaded` の前に中断した個体にも、`OnInitialize` が済んでいれば `OnPreUnLoaded` が来る。`OnInitialize`・`OnLoaded` が自分で例外を投げた個体には、今と同じく来ない。入場の演出の途中でも撤去は始まる）。中核の規則の側を直す（済み。下の「次の作業」の 1） |
| O9 | `UICommon.AddUIView` が、失敗・取消の時に自分の足した登録を戻す形を第一候補にする。表示が成立しなかった View に余分な `ViewOut` を出す修正は採らない |
| 置き換え（中核を製品の寿命判断にする事） | **進めると決定（owner、2026-12-28）。** 候補の規則の組と根拠は次の作業の 8。製品の保証と費用は K2c の受け入れ条件で確認する。条件を満たせなければマージを保留して owner に返し、中核の扱いは「owner に返す事」の 3 で決める。**K2c（PR #367）で置き換えた** |
| K2c の着手、K3・K4、見限りの公開面 | K2c は 2026-12-28 に着手を決めた。K3・K4・見限りの公開面の着手は K2c の後に決める |

owner が特に気にしているのは、上の 4 の (b)（子の多い親の撤去が途中で止まり、子と親が残る事）と、3（安全か分からない 85 件）である。前者は次の作業の 1、後者は次の作業の 4 が答える。

**進め方の見直し（2026-12-24。担当の案）。** owner の問いは 3 つである: 中核は、性能を犠牲にして複雑な事をしていないか。割り切りは要らないか。強い並列・そこそこの並列・ほぼ直列を、一緒に扱わなくてもよいのではないか。code と記録を読んで答えた。run は流していない。見積もりは〔推論〕と書き、規則を写した手元の計算に依る数には「模型」と添える。上の 2026-12-23 の決定は変えない。決定に触れる事は、下の「owner に返す事」に分けた。

- **機構は分けない。** 寿命の規則は 1 組、判断する中核は 1 つのまま、全体の置き換えを続ける。並列の強さで機構を分ける案（Streaming のセルとその子だけを中核が判断し、画面の木は今の `SceneDirector` に残す）は、成り立つ形まで組んでから反証し、退けた。理由は 4 つである。
  - 境界が、寿命の一番難しい所（ロード中のセルと、閉じる親）に来る。「親が閉じた」「領域が全部終わった」の 2 つの信号では足りず、個体の型と連番・隔離・通知・検索・診断の数・閉鎖の順を、2 つの機構で共有する事になる。閉じる順の保証も狭くなる。今は、一緒に外す子孫の中では、全部の ViewOut と `OnPreUnLoaded` が、どの Unity の Scene の unload よりも先に走る（`05-scene.md` §5.14 の「3 相の保証の範囲」。閉じる親自身の `OnPreUnLoaded` は、今も子孫の unload の後である）。分けると、先に外されていないセルと別の子孫が同じ 3 相に入る時に、セルが先に unload され、もう一方の `OnPreUnLoaded` の間にセルが残っている保証を失う。`21-scene-streaming.md` §3.2 が別系統の案を退けた理由（画面の遷移と Streaming の 2 つの系の境界を自前で配線する）と同じ形である。
  - 中核が記録の上で今より良い所は、主に必須の子を持つ側に在る（上の K1b の項の 7 の await の地図。15 本のうち止まるのは、今の Director が 11 本、中核が 8 本。差の 3 本のうち 2 本が、必須の子を持つ形である）。セルは必須の子を持たないので、セルの側だけに入れた中核は、その 2 本に届かない。
  - 分けても速くならない（下の「性能」）。
  - 契約が場所で 2 つになる。Scene の種類で規則を変える形は、寿命の分析（PR #309 の §1）が退けている。
  - セルの backend の選択は S-9-7 で決めた。Full ティアのセルは `IScenes` を使い、共通の Scene System で寿命を管理する。AssetManagement 直結を検討する条件と今回の根拠は [Architecture §21 §11](../../unity/Assets/Docs/Architecture/21-scene-streaming.md#11-撤退ライン) に記録した。
- **級は、中核の外の 3 か所で表す。** 発行元の政策（同時に出す数と周期）、実体のロードの幅と順（AssetManagement）、性能の線（級ごとの予算と規模の上限。下の「性能の測り方」）。
- **性能。** 中核の判断だけなら、Player で線に入る（次の作業の 2。2026-12-24）。実験の配線を足しても線に入る。評価の直しの後は、teleport の余裕が 28%、上限の 256 個体の撤去が今の 1.26 倍である（下の「owner に返す事」の 4 の「結果」。2026-12-26。直す前は 3% と 10.9 倍）。実体を含めた飛行の frame 時間も、今の揺れの内だった（次の作業の 6。2026-12-28）。分かっている事は次のとおり。
  - 中核は既に割り切りの結果で、今の Director が持つ保留と救済を外している（Δ1・Δ4・Δ5）。通常の出入りで高いのは、規則の数でなく評価の仕方（1 歩ごとに全個体を見直す）である。製品で届く規模（生きている個体 約 47。計算）では、子 1 個の往復が .NET で約 22 µs の見込みである〔推論。模型〕。
  - 一括の撤去は軽くない。1 の値（.NET、256 個体で 8.90 ms）から個体の数の二次で見積もると、116 個体で約 1.8 ms になる〔推論〕。次の作業の 2 の測定では、.NET で 1.7 ms、Player で 3.8 ms だった（線は 8.3 ms）。走査のうち約 3 分の 1 は、仲間を待つ規則の答え方が占める〔推論。模型〕。
  - Δ7 は、到着が遅くなる向きの変更である。遅れるのはロード中の祖先へ合流する時だけで、各処理の所要が両側で同じと置けば、最大でも、要求から祖先が Active になるまでの残り時間（実体のロード、必須の子の完了待ち、`OnLoaded`）と、子の PreLoad の短い方である。測定は行わない（上の Δ6・Δ7 の決定）。
  - 実経路の Player の値は、今の Director は次の作業の 3、候補は 6 で取れた（2 の値は、最小の project で中核だけを呼んだ物）。「強い並列」を今止めているのは、中核でなく実体と政策である。content の Scene のロードは全体で 1 本ずつ進み（`AssetManagement.ContentDirectory.cs` の `_contentSceneLoadGate`）、セルの Add は 0.2 秒周期・同時 2 である（`WorldCellCatalog.cs`）。機構を分けても、この 2 つは変わらない。
  - だから、費用の関門を前へ出し（次の作業の 2）、実体の側を測る口を足す（次の作業の 3）。
- **割り切り（担当が決めた事）。**
  - 規模の上限（1 回の撤去で閉じる個体 256。次の作業の 1）は変えず、外は保証しない。frame の線は、製品の規模（通常の出入りは生きている個体 約 100、一括の撤去は 116 個体）で引く。116 個体を超えて 256 個体までの撤去は、1 回で終わる事だけを約束し、frame の線は約束しない。
  - 大きな撤去を frame に分けない。中核の pump は 1 回で終える。
  - K2c は分けて入れない。分ける境界は、上の理由で作らない。危険は、最終の判定の前に、候補を既存の test（K2b と次の作業の 4）と Player の飛行（次の作業の 6）で流しておく事で下げる。
  - 256 個体を超える規模は、契機が出るまで後ろに置く。見限りの公開面・K3・K4 は、上の決定のとおり、K2c の後に着手を決める。
- **採る時に示す得（最終の判定の材料に足す）。** 次の作業の基準は「今より悪くない」を確かめる物なので、良くなる事を 3 つ名指しする。await の地図で止まる所が減る事（11 本 → 8 本）。`SceneDirector` の寿命の手順を消せる事。ロード中に外された個体が、外されてからロードに使う時間が減る事（次の作業の 3 の口で測る。飛行の中で 0 回なら「得なし」と書く）。**3 つ目の結果（2026-12-28）: 得なし。** 6 の飛行では、ロード中に外された個体が両側とも 0 だった。
- **終わり方。** 通れば、置き換えと同じスライスで Director の寿命の手順を消し、切替を製品に残さない。外れた時の中核の扱いは、「owner に返す事」の 3 で返す。
- **owner に返す事（4 つ。2 と 4 は回答済み、1 は未回答、3 は置き換えたので不要になった）。** 1 の材料は次の作業の 3 の結果に在る。
  1. （材料は揃った。次の作業の 3 の「結果」。）強い並列を、どこまで目指すか。実体のロードの幅を 1 から上げる作業（AssetManagement）を、この program に入れるか。推奨: 次の作業の 3 で幅 1 と 2 を測ってから決める。入れない時は、「到着の時間は、ロードが 1 本ずつ進む事が上限になる」と `21-scene-streaming.md` に書く。
  2. 上の決定の「費用の基準を満たせない時は、置き換えを中止して owner に報告する」の前に、規則と見る順を変えない評価の直しを、1 回だけ試してよいか。**回答: 認める（owner、2026-12-24）。**次の作業の 2 が線の内だったので、そこでは使わなかった。4 で 2 倍の基準を外れた後の使い方は、下の 4。
  3. （不要になった。中核は製品の code になった。）費用か保証で外れた時に、中核を検査の道具として残すか、消すか。推奨: 消す（中核、`KernelComparison`、`tools/SceneKernelOfflineTests`、CI の検査の行）。残すと、製品が使わない code と検査を持ち続ける。
  4. **中間の判定（次の作業の 4 の結果。2026-12-25）。** 正しさの条件は満たし、費用の基準の 1 つ（256 個体で今の 2 倍以下）を外れた。上の決定の「費用の基準を満たせない時」に当たるので、続けるかを返す。
     - **推奨: 5 と 7 へは進まず、2 で認めた 1 回の評価の直しを、「見る順を保ったまま、変わった個体だけを見直す形」に使う。** 用意した方式では届かないと分かったので、当てる方式を替える。中核の直し（1）の D6 は、見る順が変わると再入の契約が変わるという理由でこの形を採らなかった。だから先に .NET の写しで、効果の順が全部の台本で変わらないかと、256 個体の所要が今の 14% 以下になるかだけを見る。両方通れば中核へ入れて Player で測り直し、どちらかを外せば、そこで止めて owner に返す。
     - 理由: 256 個体は製品の最大（116 個体）を超えるので、それだけなら実害は無い。しかし同じ原因で teleport の余裕も 3% しか無く、製品の配線を足す前に減らす必要が在る。5 と 7 は置き換えを続ける時だけ要る製品の改修なので、先に進めると、中止の時に無駄になる。
     - 別の案 (a): 2 倍の基準を外し（116 個体までの線だけを約束する）、このまま 5 と 7 へ進む。季節の撤去は今の約 6 倍（4.3 ms）、teleport は線の際のまま進む。
     - 別の案 (b): 置き換えを中止し、3 の扱い（中核を消すか）を決める。
     - **回答: 推奨の案で進める（owner、2026-12-25）。** 2 で認めた 1 回の評価の直しを、「見る順を保ったまま、変わった個体だけを見直す形」に使う。[`203773a9` の SCENE_KERNEL_COST.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/203773a939a48abd94d6c6477d09ccb6d1d3a021/docs/handoff/SCENE_KERNEL_COST.md) の D6 と、[`d66ac4ab` の SCENE_KERNEL_UNITY_COST.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d66ac4aba2c45d98aa350f71c4e124d58fe6b6e0/docs/handoff/SCENE_KERNEL_UNITY_COST.md) の §3 がこの形を採らなかった点は、この決定で試してよい事になった（2 つの記録は書き換えない）。
       - 順: 製品の code を変えずに、中核の写しを .NET で試す。続ける条件は 2 つで、(a) 毎周、全員を見直す今の版と、閉じる個体・進める個体・効果の列が全部一致する事、(b) 256 個体の撤去の中央値が今の 14% 以下（約 1.0 ms）の事。**どちらかを外したら、中核へ入れずに止めて owner に返す。別の方式を続けて試さない。**
       - 両方通れば中核へ入れて検査を流し、4 の配線と費用の口で Player を測り直す。256 個体の撤去が今の 2 倍以内か、teleport の p95 の余裕がどう変わったかを答える。
       - 変えない物: 寿命の規則、見る順、歩の上限の数え方、公開 API。5 と 7 へは、この結果の後の owner の判断まで進まない。
       - 計画と記録: 最後の版の [`71382e80` の SCENE_KERNEL_RECHECK.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/71382e8032e575ccada99c52ea18478de55bea38/docs/handoff/SCENE_KERNEL_RECHECK.md)。
     - **結果（2026-12-26、[PR #348](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/348)。中核の code は `1ecd933d`）: 続ける条件は 2 つとも通り、中核へ入れた。256 個体の撤去は、今の `SceneDirector` の 1.26 倍（p95 は 1.21 倍）で、2 倍以内。**
       - 決定: 毎周全員を見直す版と、閉じる個体・進める個体・効果の列が全部一致した（引数なしの検査 287 件、費用の 14 場面、乱数の列 12,000 本）。わざと見落とす版 7 つは、全部不一致になった。寿命の規則、見る順、歩の上限の数え方、公開 API は変えていない。
       - .NET の所要: 256 個体の撤去は 8.31 ms → 0.65 ms（今の 7.8%。線は 14%）。個体を見る回数は 1,421,458 → 121,336。
       - Player（4 と同じ配線・口・測り方。IL2CPP、偽の I/O。中央値 / p95、ms）:

         | 場面 | 前 | 直した後 | 今の `SceneDirector` |
         |---|---|---|---|
         | 上限の規模の撤去（256 個体） | 18.6 / 19.1（10.9 倍） | 2.09 / 2.16（**1.26 倍**） | 1.66 / 1.79 |
         | teleport（9 件の Remove で 22 個体） | 0.435 / 0.483（余裕 3%、線を超えた標本 25/600） | 0.338 / 0.359（**余裕 28%**、1/600） | 0.209 |
         | 季節の一括の撤去（116 個体） | 4.34 / 4.42 | 1.05 / 1.10 | 前の測定で 0.725（待ちを除く） |
         | 通常の出入り（C1） | 0.158 / 0.179 | 0.140 / 0.153 | 0.135 |
         | 出入りの 1,024 往復（最後 ÷ 最初） | 0.89 | 0.91 | 0.90 |

       - 検証: 判定 C は GO（引数なしの 290 件、`k2a-wide` の 33 件、Unity の `KernelComparison` 1,286 件。判定の担当が自分で書いた誤りの版 7 つも、足した検査 `recheck:diff` が全部落とした）。全 EditMode 回帰は `917c0adc` で 6,021 件、failed 0（終了 stall の例外で通過）。`risk: normal` で独立レビューと証拠の監査は省き、判定の担当は同じ系列の別の文脈である（共通の盲点がありうる）。
       - 答えの範囲: 1 台の PC の、描画の無い Player、偽の I/O、実験の配線の値で、測定は 1 回。個体が 256 を超える時の費用は見ていない。残る差（256 個体で +0.43 ms、teleport で +0.13 ms）の、中核と配線の内訳は分けていない。
       - 残った事（次に `Kernel/` を触る時の入力）: .NET の 14 場面のうち B2 だけは 1.29 倍に遅くなった（0.644 → 0.828 ms。候補の出し入れの手間。Player の場面には出ていない）。N2 は frame ごとにまとめて数えると 1.25 倍になる。`KernelGuards` の冒頭の注釈「その条件が偽の間に変わらない個体を waitFor に返す」は逆に読めるので、「その個体が変わらない限り、条件が偽のままである個体」と直す。pump をまたいで候補を持ち越す形は採っていない（pump の始めに全部の個体を 1 回見る）。
       - 別の課題（この program の外）: `VerifyPlaySequenceTests` の 4 件は、その PC の Editor で Variant profile が選ばれていると落ちる（全回帰の 1 回目で出た。test の側で選択を退避するか注入する）。
       - **この後:** owner は 2026-12-26 に、5 と 7 へ進むと決めた（次の作業の 4 の「この後の中間の判定」）。
- **ほかに owner が決める事（今は返さない）。** 次の作業の各段の着手の時期（§12 の O-3）と、S-9-5・S-9-6 の着手（3 は済み、6 がその値を使う）。Δ1・Δ5 を採ると、診断の 2 項目に当たる事実が無くなり、完了条件の 6（観測は足すだけ）を文面のままでは満たせない事（下の「K2b から K2c への入力」。最終の判定で返す）。→ K2c は、2 項目（`parentReclaim`・`reserved`）を残し、常に `false` を返す。項目は消えていない。

**次の作業（この順。どれも着手の時に HANDOFF を切る。順と基準は担当の案で、数は各段の Phase A で凍結する）。** 2 と 3 は 2026-12-24 に足した。3 は、2・4 と並行に進められる。

1. **中核の直し（.NET だけ。製品からは呼ばれないまま）**（完了。2026-12-24、[PR #326](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/326)。最後の版は [`203773a9` の SCENE_KERNEL_COST.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/203773a939a48abd94d6c6477d09ccb6d1d3a021/docs/handoff/SCENE_KERNEL_COST.md)）。
   - **答え: 基準を満たした。** 閉じる規則 2 つ・片付けの始まり 1 つのまま、費用と N7・N13 を直せた。置き換えを中止する理由は、この段では出ていない。
   - 費用: 同じ子の出入りを 1,025 回繰り返しても、持つ物と 1 往復で調べる数が増えない（O15）。**規模の上限は、1 回の撤去で閉じる個体 256**（SampleGame で最大の親は、自分を含めて 116 個体）。その中の撤去は 1 回の呼び出しで終わり、.NET での中央値は 5 つの形の最大で 8.90 ms（O16。基準は 50 ms）。1 回で終わる条件、上限の外の振る舞い、数え方は `tools/SceneKernelOfflineTests/README.md` に在る。
   - 規則: N7（`OnInitialize` の後に外されて中断した個体にも `OnPreUnLoaded` が来る。自分で例外を投げた個体には来ない）と N13（退場してよくなれば、`ViewIn` の戻りを待たずに `ViewOut` を始める）を直した。Δ1・Δ5 の採用の条件のうち、「N7 を塞ぐ事」は中核の側で済んだ。
   - 検証: 判定 C は GO（引数なしの 287 件、`k2a-wide` の 33 件、Unity の `KernelComparison` 1,286 件が全部通り、誤った実装の patch 24 件は全部、名指しの検査を赤にした）。全 EditMode 回帰は `2a17a6d0` で 5,901 件中 1 件が落ちて不成立で、owner が受容した（`ContentUnitReleaseTests` の staging の移動の access denied。この PR の差分は届かない。課題は [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の U11 (ca)）。 `risk: normal` で独立レビューと証拠の監査は省き、判定の担当は同じ系列の別の文脈である（共通の盲点がありうる）。
   - 4 と K2c への入力:
     - 中核の API と port は、番号でなく個体の参照で相手を指す。実験の branch（`6be7b089`）の配線は番号で引いているので、載せる時に書き換える。
     - 費用は個体の数の二次のまま残る（1 歩ごとに 1 周見直す）。この見直しは 2026-12-26 に「変わった個体だけを見直す形」へ替えた（下の「owner に返す事」の 4 の「結果」）。歩の上限 10,000 は 1 回の pump 全体で数えるので、通知の受け手から出入りを続けると、閉じる個体が 1 つでも上限の例外になる。
     - N13 で残すと決めた「入場の演出の途中でも撤去は始まる」は、今の製品では旧い入口（`UnloadScene`）の振る舞いで、新しい入口（`Scenes.Remove`）は Ready まで保留する。Δ1 を採らない時は、新しい入口での N13 の扱いを決め直す。
     - CI に入らない `k2a-wide` は、中核の規則を変えても、流す義務は無い。流すかどうかは、そのスライスの計画で決める（流す時は手元で、1 件ずつの process で約 3〜3.5 時間。最大の 1 件は、空きメモリ 12 GB 以上で単独に流す）。
   - 中核の口の追加（K2b の記録の §6.2 の Q1 の表の判断・足りない口の 14 行のうち、旧い入口のためだけの 12・13・20 と、O9 の 7 を除いた 10 行）は、4 の後、K2c の計画の前でよい。
2. **中核だけの費用を Unity で測る（スパイク。code は採らない。配線は要らない）**（完了。2026-12-24、[PR #341](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/341)。場面・測り方・全部の数は、最後の版の [`d66ac4ab` の SCENE_KERNEL_UNITY_COST.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d66ac4aba2c45d98aa350f71c4e124d58fe6b6e0/docs/handoff/SCENE_KERNEL_UNITY_COST.md)。測った code は `9eb4421e` で、マージしない）。
   - **答え: `線の内`。** IL2CPP の Player で、判定する 7 場面の全部が p95 で線以下だった。評価の直しは要らず、4 へ進む。中核の所要は、この段では置き換えを止める理由にならない。
   - 通常の出入り（生きている個体 約 100。1 frame の合計で 0.5 ms 以下）: 一番近いのは、子を持つセルの teleport（9 件の Remove で 22 個体が閉じる）で、中央値 0.281 ms、p95 0.311 ms（余裕 37.9%）。葉だけの 17 件の teleport は p95 0.259 ms、ほかは 0.12 ms 以下。
   - 一括の撤去（116 個体。1 回の呼び出しで 8.3 ms 以下）: 中央値 3.82 ms、p95 3.97 ms（余裕 52.1%）。同じ撤去の段が 1 つずつ完了する形は、一番重い frame の p95 が 1.22 ms。
   - 上限の 256 個体: 5 つの形の全部が 1 回の呼び出しで終わり、中央値は 17.6〜21.5 ms。60 fps の 1 frame を超える（frame の線は約束していない）。
   - 答えの範囲: 1 台の PC で、描画の無い、最小の project の Player の、中核の判断だけ。hook・配線・I/O は含まない。製品より速い側へ寄りうる。製品がこの値の約 1.6 倍を超えると、teleport の場面が線を外れる。
   - 確かめ方: 測った担当と別の文脈が、固定した証拠から計算し直し、答えと数の不一致は 0 だった（同じ系列の model なので、共通の盲点がありうる）。
   - 4 と 6 への入力:
     - Editor の Mono では、中核だけで線を超える場面が在る（code の最適化が `Debug` の run で、Player の 6〜9 倍。上の teleport は 2.48 ms、一括の撤去は 29 ms）。4 で配線つきの所要を絶対値の線と比べる時は、EditMode の値で合否を決めない。どこで測るかは 4 の Phase A で決める。
     - .NET の値から Player の値を、1 つの倍率で見積もれない（Player ÷ .NET の中央値は、上の teleport が 0.94 倍、一括の撤去が 2.2 倍、256 個体が 2.3〜2.5 倍。原因は調べていない）。
     - 配線に残る余裕は、teleport で p95 に約 0.19 ms、一括の撤去で約 4.3 ms である（最小の project の値からの差）。
3. **測る口と、今の Director の基準値（製品の小さなスライスと、S-9 の測定）（済み。2026-12-27、[PR #363](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/363)）。** 置き換えの採否に依らない。口の定義と読み方は [観測の契約](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md#scene-load-probes)。既存 Built の Title → InGame で 4 種の出力を確認した。Player の基準値と幅の対照は S-9-5・S-9-6 のスライスで取った。値は `docs/streaming/STREAMING_CURRENT_SPEC.md` §6、区間ごとの値は [最後の版の HANDOFF（`1a468db5`）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/1a468db5d0217ccfe1fcc6e0267226d289f450cd/docs/handoff/STREAMING_REFERENCE_FLIGHT_BASELINE.md) の §7。
   - 理由（着手の時）: 実経路の Player の値が、今の Director にも候補にも 1 つも無かった（2 の値は、最小の project で中核だけを呼んだ物。実経路の値は Editor の 1 試行だけで、内訳が無い）。6 の比較にも、SS-R1 にも、「owner に返す事」の 1 にも、同じ口と基準値が要る。
   - 足す口（既存の観測の名前と中身は変えず、足す。足し方は、スライスの A1 で S-9 の観測の契約に合わせる）: Player の frame 時間の桶の、16.7 ms と 33.3 ms の境界。content の Scene のロードの、順番待ちと native の所要を分けた値。Update の活性化の gate の待ち（SS-R1 の値）。ロード中に外された個体の数と、その個体がロードに使った時間。
   - 基準値: Player の値は S-9-6 で取る（S-9-5 は Editor の飛行。[STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md)）。飛行の経路に、常駐の多い中央の横断・boost・teleport・枝の撤去を含める事と、下のロードの幅の切替は、S-9-5 の A1 への入力にする（軽い経路だけでは、通常の出入りの山が出ない）。口は飛行の前に入れる。
   - 実体の幅: S-9-6 の Player で同じ飛行を使い、content の Scene のロードの幅が 1 の時と 2 の時を比べる（S-9-5 で作る測定用の切替。製品へは入れない）。距離セルの 2 と companion の 1 で同時の要求は 3 に届きうる。今の gate は、幅の制限と、台帳の保護（照合から、ロードの完了と登録まで）を兼ねている。切替は、違う identity のロードだけを重ね、同じ名前の重複と、close 中の新しい受付を防ぐ前提は保つ。native 区間で Unity に渡した操作の重なりを確認し、切替の成立を確かめる。試行順を釣り合わせ、幅ごとの `ContentSceneLoad.elapsedMs` と `SceneLoadPeriod.elapsedMs` を「owner に返す事」の 1 の材料にする。手順は [STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md) §9 の S-9-6。
   - **結果（「owner に返す事」の 1 の材料）:** 幅を 1 から 2 にすると、約 244 秒の飛行で、ロードの所要の合計は 413.7 → 358.5 ms（約 13% 減）、待ちの合計は 101.7 → 6.5 ms、所要の最大は 13.66 → 9.89 ms になった。native は 1 件ずつ約 0.16 ms 遅くなる。最大の frame 間隔と memory の差は言えない。幅 1 でも、待ちの合計は 1 run に約 0.1 秒である。
   - **測定用の切替の撤去:** ロード幅を owner が決めた時と 2027-02-28 の早い方に、`OSM_SCENE_LOAD_WIDTH_MEASUREMENT` の guard 内の測定用 code と `PlayerKindEndToEndTests.BuildSceneLoadWidth` を撤去する。幅 1 は測定上の基準値で、幅を上げる作業を採るかは owner の判断待ち。
   - **6 の Phase A への入力（飛行を候補との比較に使う時）:**
     - 飛行の間も、入場の瞬間と退出の時に game がマウスを固定し、PC を使えなくする。飛行では固定しない形にする（`FlyController`、`ReferenceFlightDriver` の退出）。**直さない（owner、2026-12-27）。**
     - 測定用の code に求める確認は、数字の正しさに効く物に絞る案を、計画の時に owner に見せる。PR #363 では、測定用の幅の切替の test が誤りを拾えないという理由で、値と関係なく判定が 1 回 NO-GO になった。
     - 飛行は owner が席を外す時間にまとめ、本数と所要（1 本 約 4 分半）を先に伝える。
     - 照合の規則の「周の始まり」は、飛行の log の event の名前（`start`・`lap-end`）で書く。区間の行と取り違えると、正しい記録が不成立に見える。
     - 限定 run の記録に head の SHA を残す。`step.json` には無い。
4. **`未確認` の test の追加測定（スパイク。code は採らない）**（完了。2026-12-25、[PR #342](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/342)。件ごとの答え・測り方・全部の数は、最後の版の [`8eb519b3` の SCENE_KERNEL_UNVERIFIED_TESTS.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/8eb519b3fe978d3826456135df4cc054c9c6a04e/docs/handoff/SCENE_KERNEL_UNVERIFIED_TESTS.md)。実験の code は branch `claude/scene-kernel-unverified-tests-probe` に在り、マージしない）。
   - **答え: 保証の `破れ` は 0 件。費用は、線の内だが、上限の規模の撤去が今の 10.9 倍で、2 倍の基準を外れた。** 中核は 1 の物から変えていない。
   - **正しさ（K2b の 75 本と、新しく落ちた 1 本の、計 76 本）:** `破れなし` 54、`破れなし（前提は起きえない）` 13、`破れなし（代わりの検査）` 6、`測れない` 3（telemetry を言明する test。候補の配線は span を書かない）。Δ1（Δ4 を含む）の 33 本と Δ5 の 5 本は、両方に付く 1 本も含めて全部 `破れなし` なので、**2 つの Δ の採用の条件の 1 つ目を満たす。** Δ7 の 5 本にも破れは無い。
   - **費用（配線つき。IL2CPP の Player、偽の I/O。中央値 / p95、ms）:**

     | 場面 | 候補 | 今 | 基準 | 答え |
     |---|---|---|---|---|
     | teleport（9 件の Remove で 22 個体） | 0.435 / 0.483 | 0.206 | 0.5 以下 | 内。余裕 3%（3 回の起動のうち 1 回は、p95 が 0.511 で線を超えた） |
     | 季節の一括の撤去（116 個体） | 4.34 / 4.42 | 0.725（待ちを除く） | 8.3 以下 | 内。余裕 47% |
     | 上限の規模の撤去（256 個体） | 18.6 / 19.1 | 1.70 | 今の 2 倍以下 | **外。10.9 倍** |
     | 出入りの 1,024 往復 | 最後 ÷ 最初 = 0.89 | — | 1.2 倍以内 | 溜まらない。持ち続ける参照も増えない |

   - **遅い原因は中核である**（256 個体の 18.6 ms の約 95%）。1 歩進むたびに、全部の個体を見直す（閉じる規則の当て直し、仲間が退場したかの問い、進める個体の探し直し）。
   - **評価の直しの見込み:** 2 の Phase A で用意した方式（自分の欄だけで外せる個体を、見直しから外す）では、256 個体は約 8〜9 倍に残る見込みで、2 倍に届かない。仲間の問いの控えも直すと約 5 倍。2 倍には中核を今の 14%（2.4 ms）以下にする必要が在り、変わった個体だけを見直す形が要る。.NET の写しで見た見込みで、Player では測っていない。
   - 答えの範囲: 既存の test が見ていた操作だけ。G5・G7〜G11 は、test が破れを拾う事を誤りの注入で確かめていない。費用は 1 台の PC の、描画の無い Player、偽の I/O、実験の配線の値で、製品の hook・I/O・配線は含まない。
   - 確かめ方: 測った担当と別の文脈の 3 人が、test の書き換えと数を読み直した（同じ系列の model なので、共通の盲点がありうる）。言明の弱い所が見つかり、直して全部を流し直した。答えは変わらず、変わったのは分類の数である。
   - 6 と K2c への入力: teleport には余裕が無いので、製品の配線（span、hook、実体の I/O の受け渡し）を足すと線を超えうる。旧い `UnloadScene` の相手は「その名前の枠を持つ、終わっていない個体。無ければ最後の世代」で引けば、K2b で残った配線の誤りが直る。落ちずに通ったが、候補では定数を返す読み口を呼んでいる test（K2b の 104 件）は、まだ見直していない。
   - **この後の中間の判定（owner）。** 2026-12-25 に、先に評価の直しを 1 回試すと決まり、2026-12-26 に済んだ（上の「owner に返す事」の 4 の「結果」。256 個体の撤去は 2 倍以内に入った）。**答え（owner、2026-12-26）: 製品の側の改修（5 の O9 の直し、7 の旧い入口を消す）へ進む。**（5 は、owner が単独で凍結を承認し、先に済んだ。）性能を出すために中核の規則を増やす必要が出た時、または要る保証が破れて規則の追加なしに直らない時は、ここで止める（上の決定の「置き換え」の行）。ここで進めても、置き換えの採用は決まらない。それは 8 で決める。
5. **O9 の直し（済み。2026-12-26。製品の側は [PR #353](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/353)。候補の配線での確認も済み）。** `UICommon.AddUIView` は、登録の後に失敗・取消になると、その呼び出しが足した登録・blocker・表示の接続を外してから、元の失敗を返す。名前で引き直さない。失敗を片付けた後に始まる撤去は、その View の `ViewOut` を呼ばない。退場の失敗（#334）も同じ処理で片付ける。契約は `06-ui.md` §6.7・§6.10 に在る。今の Director を通した同じ場面は `SceneDirectorFailedLoadCleanupTests.ViewInFailure_ReopenedSceneOwnsItsView` が守る。
   - **候補の配線での確認（済み。2026-12-26）:** K2b の配線の凍結 head `6be7b089` に、PR #353 の merge commit（`086608e5`）の `UICommon.cs`・`UIView.cs` と試験だけを載せ、Editor の EditMode の限定 run で確かめた（実験の branch。マージしない）。配線・中核・期待は変えていない。
     - O9 の期待の 7 単位（`KernelWiringOperationTests.O9_ViewInFailsThenShowsAgain`）は、候補で全部通った。K2b で退行だった 4 単位も通り、表示に失敗した View に `ViewOut` は来ていない。
     - 配線の正しさの台本に、余分な `ViewOut` は出なかった。457 件中 456 件が通り、答えの行 4,104 は K2b の結果（`w1-3`）と全部同じである。落ちた 1 件（`release_failed_waits_children` の `quarantine`）と、未検査の 1 本（`remove_deferred_closes_staged_child`）も、K2b の時と同じ物である。
     - 今の中核でも同じである。1 の直し（N7・N13）と 2026-12-26 の評価の直しを含む中核（`develop` と同じ版）に載せた配線（`f8a3b026`）へ PR #353 の差分を当て、同じ確認を流した。O9 の 7 単位は全部通り、台本は 498 件中 497 件が通った。答えの行 4,473 は、4 の配線の凍結の時（`w1-1`）と全部同じで、残る 1 件と未検査の 1 本も上と同じ物である。
     - 答えの範囲: Δ を全部採った既定の組だけである。8 で組が変わる時の取り直しは、8 の規則に従う。
   - **別のスライスへ:** 実行中にパネルの UI が作り直された時（主に Editor の Live Reload）、表示中の UI Toolkit の画面が戻らない（`06-ui.md` §6.7 の現況）。以前からの欠陥で、`UIToolkitView` の寿命の契約の変更になる見込みである。
   - **確かめていない順序（欠陥とは示されていない）:** 登録より前の `GetUILayer` の中で旧い退場を終わらせ、同じ GameObject に別の View を足す順序。Root の接続の通知の中でパネルが再構築される順序（例外になるが残留は無い、という読み）。生きている View が呼び出しごとに違う層を返す場合。
6. **候補の Player の frame 時間（8 の材料。スパイク。code は採らない）**（完了。2026-12-28、[PR #365](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/365)。測り方・飛行の一覧・全部の数は、最後の版の [`d8cb4fb1` の SCENE_KERNEL_CANDIDATE_FLIGHT.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/d8cb4fb12ec2da2758fa87818eb1258f29921e5b/docs/handoff/SCENE_KERNEL_CANDIDATE_FLIGHT.md)。実験の code は branch `claude/scene-kernel-candidate-flight-probe` の `368c0731` に在り、マージしない）。
   - **答え: `線の内`。frame 時間は、置き換えを止める理由にならない。** 3 と同じ飛行を、1 つの Player の build で、今と候補（Δ を全部採った既定の組）を 4 本ずつ、順を釣り合わせて比べた。許す差は、今どうしの 4 本の幅から決め、候補の本番の飛行の前に固定した。

     | 値（4 本の中央値。5 行目は合計） | 今 | 候補 | 許した差 |
     |---|---|---|---|
     | 1 frame の平均 | 0.622 ms | 0.621 ms | 0.05 ms |
     | 飛行中の、窓ごとの最大の間隔の p99 | 2.749 ms | 2.775 ms | 0.5 ms |
     | 一括の撤去（`leave` と続く `rest`）の最大の間隔 | 3.078 ms | 3.333 ms | 8.3 ms |
     | 飛行中の最大の間隔 | 4.355 ms | 4.628 ms | 9.712 ms |
     | 16.667 ms 以上の frame | 0 回 | 1 回 | 2 回 |
     | 候補だけが届かないセル | — | 0 件 | 0 件 |

   - **候補の停止 1 回:** 21.6 ms で、セルのロードの完了・同じ長さの gate の閉鎖と重なっていた。本番の 12 本で、ロードと重なる 16.667 ms 以上の停止はこれだけである。1 回なので、候補が原因とは言えないが、否定もできない。原因は調べていない。
   - **言えない事:** 最大の間隔の 2 つは許した差が大きいので、数 ms の差は区別できない。1 台の PC・1 つの経路の値である。Δ を採らない組は測っていない。
   - ロードの所要・待ち・native の所要・gate・memory の中央値にも、目立つ差は無い（最後の版の §6.6）。Verbose の 1 組では、要求したセルの個体が、両側とも全部 Ready と Stable になった。
   - **候補の対照（§9 の「次の作業の 6 の観測の口」で `未確認` だった 3 つ）は通った。** 切替なしの実験の branch は、`develop` と共通の `OneStarMaker.Tests.SceneSystem` の 1,732 件で合否が全部同じ。候補で落ちた 7 件は、今の側の作りか振る舞いを正解に書いた言明で、保証の破れは見つかっていない（同 §6.2）。
   - **到着の時間（Δ6・Δ7 の採否の材料）は測らない（owner、2026-12-27）。** Δ7 で遅くなるのは、ロード中の祖先へ合流する時だけで、上限は code から見積もれる（上の「性能」）。今の製品には、差が出る形（重い祖先の下へ、PreLoad を持つ Scene を名前だけで Add する）が見つからない。PreLoad を持つのは `SeasonScene` と `OutGameScene` だけで、季節は session を親に指した `AddChild` で出す。Δ6 は子が早く始まる向きである。重い祖先を持つ Scene が製品に出た時に測る。
   - 確かめ方: 起動した 18 本は全部有効で、取り直しは無い。測った担当と別の文脈が、生の記録から値を計算し直して一致した（同じ系列の model なので、共通の盲点がありうる）。
   - **K2c への入力:** `SceneLoadPeriodTests` の 2 件（`ClassifiesEveryClosingRoute`・`AncestorFailureIsFailedForEveryDescendant`）は、候補の値（Δ1・Δ5、`InstanceCore.Group` が無い事）で書き直す。同じ経路を両側で言明する見本は、実験の branch の `KernelWiringTelemetryTests` に在る。撤去の後の失敗を、候補は `LogException` でなく Error の log で出す。
7. **旧い入口を消す**（`AddScene`・`UnloadScene`・`SwitchScene`・`BeginAdd`・`BeginUnload`）: 製品の呼び手は `AbstractApplicationInitializer.cs` の 7 か所と Editor の検証 probe だけである。新しい入口へ移して消すと、Q1 の表の 12・13・20・21 と、配線の誤りに当たる 3 本が無くなる。上の「SS-4 から移送した入力」の 1 と同じ向き。§10 の 4 は、SS-4 の時点で `AddScene`・`UnloadScene`・Switch・GoBack・`ClearHistory` を糖衣として残すと決めている。ここで消すのは置き換えを続ける時の案なので、中間の判定で進むと決まった時に、§10 の 4 と `05-scene.md` を同じスライスで直す。`SwitchScene` は GoBack・`ClearHistory` と同じ遷移の層の糖衣なので、3 つの扱いは、そのスライスの A1 で一緒に決める。`ISceneOperations`（`BeginAdd`・`BeginUnload`）の削除は SS-4 で決まっていて、置き換えの採否に依らない。持ち主は SS-5 のままで、7 が先に進む時は 7 で一緒に消す。**済み（2026-12-27、[PR #357](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/357)。計画・判定の記録は [最後の版の HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/39b251d93adc6c8431cd242ab00a56c713aae479/docs/handoff/SCENE_OLD_ENTRY_REMOVAL.md)）:** Director の `GoBack`・`ClearHistory`・`CanGoBack`（遷移の層の写し）と `ISceneController` も同じスライスで消した。起動処理の写し（`StartupSceneRequests`）の規則は [04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md#起動処理が出す-scene-の要求) に、後続への入力は §9 の SS-5 に在る。残る入口は `IScenes` と `ISceneTransitions` だけである。K2c への入力として、`StartupSceneRequestsTests`・`SceneRequestLifetimeTests`・`SceneDirectorCloseTests` が、旧い入口の test から移した規則を新しい入口で言明している。
8. **置き換えの判定（2026-12-28、owner 決定）。** Δ6・Δ7 を両方採り、Δ を全部採った既定の組で K2c の本配線へ進む。次の作業の 1〜7 が揃い、保証の確認、直した後の中核の費用、候補フライトのフレーム時間が採用を止める条件に当たらなかった。採る組は 2・4・6 で確かめた組と同じなので、この判定のための取り直しは要らない。K2c の受け入れ条件の凍結、本配線の検証、製品へのマージ判断は K2c で行う。S-9-7 のセル backend の判断は `21-scene-streaming.md` §11 に記録した。

**性能の測り方（2・4・6 に共通）。** 通常の出入り（Streaming の 1 子ずつの往復）と、上限の規模の一括の撤去を、別に評価する。今と候補は、同じ機械・同じ経路・同じ負荷で比べる。Player では、frame 時間の分布・最大・予算を超えた frame の数を残す（ロードが終わるまでの時間が同じでも、途中の一瞬の停止は残りうる）。許容の値は、測る前に各段の Phase A で決める。1 の .NET の 50 ms は、明らかに重い案を落とすための物で、ここの許容の値に使わない。正しさを取る run と、費用を取る run は分ける。実験の配線は、段の開始ごとに記録の文字列を組み立て、1 行ずつ同期で書き込む。費用の run では、この記録を引数を作る前で止め、製品の観測の level と測る区間を、両方の側で揃える。

**級ごとに分けて評価する（2026-12-24 に足した）。** 強い並列・そこそこの並列・ほぼ直列は、寿命の規則でなく、発行元の政策・実体のロードの幅・性能の線で分ける。強い並列は、Streaming の距離セルと companion である（セルの Add は同時 2・0.2 秒周期で、Remove に上限は無い。常駐するセルは、計算で山が 10〜13、上界が 17）。通常の出入りの線で見る。そこそこの並列は、session・季節・major Event である（発行は 1 つずつ。季節は必須の子を持つ）。必須の子を持つ親のロードと、季節の規模の一括の撤去で見る。ほぼ直列は、画面の遷移である（同時 1）。ただし InGame を閉じる遷移は、生きている個体 約 46（計算）をまとめて閉じるので、一括の撤去の線で見る。半径・季節の排他・Event の 1 本ずつの発行も規模を抑えるが、個体の数を数えて断る政策は無い。上限は保証の文として書き、外は保証しない。

**次の作業の 6 の観測の口（済み。2026-12-26、[PR #344](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/344)）。** 個体の段の行（Stable の時刻を含む）と、Add 要求が決着するまでの時間（`SceneRequest` の行）を、今の `SceneDirector` と候補の配線の両方が通る箇所（`ScenePair` の構築、`RunCleanupSync`、`SceneRequest.Publish`）から出す。行の定義と読み方は [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) の「SceneRequest」にある。上の 6 の「実験の配線に両方を足してから測る」は、実験の branch へ `develop` を取り込む事に替わる。計画・判定の記録は [最後の版の HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/ced0ab48bf3fa6c5b206bff8c6e9febeb331247a/docs/handoff/SCENE_OBSERVATION_SHARED_POINTS.md)。

- **確かめた事:** 今の Director で、Unity から DebugStudio の保存と CLI まで、1 つのセルの要求・Stable・Streaming の発行を同じ個体に結べた（installed の Built の Editor Play で 1 回）。
- **候補での対照（済み。2026-12-28、次の作業の 6）:** `develop` を取り込んだ実験の branch で、次の 3 つを候補の配線で流し、全部通った。(1) `StableMarkerBindsExactInstanceBeforeReady` の telemetry の言明が通る。(2) Ready、Ready 前の合流、PreLoad の段の Remove、閉じ始めた親の下の要求の行が出る（Δ1 の下で、締切の後の Remove が `Ready` でなく `NotReady.Removed` になるのは契約の差）。(3) 撤去した個体に `ScenePhase/AfterUnloading` が 1 行出る。
- **行を読む時の注意:** どちらの仕組みの行かは行に載らないので、run の記録に残す（6 では、Player の log に側の行を 1 つ書いた）。要求を出した側の件数と行の件数を突き合わせる。合流と Ready の後の要求も同じ個体の行になるので、個体を作った要求は台本で選び、一意に決まらない標本は欠測に数える。
- **K2c への入力:** 新しい入口の `SceneLoad`・`SceneUnload` は、候補では今も出ない。段の効果から行を書く時に、上の 3 か所を残すか効果の側へ寄せるかを見直す。`FrameIntervalCapture` は `SceneLoad/Completed` を合図にするので、それまで候補の新しい入口の Scene では始まらない。
- **3 の口のスライス（PR #345）との関係:** `SceneLoadPeriod` の結び付けは、`ScenePair` の構築の同じ結び目を使う。`TelemetryStartType` の末尾の値（`SceneRequest` は 15）と重ならない事を確かめる。

**K2b から K2c への入力**（K2b の記録の §6.4）: 旧い `UnloadScene` の相手に、祖先や旧い世代を待つ個体（受理済みで `SceneBase` が無い）を含めるか、旧い入口ごと消すか（次の作業の 7）は、7 で消したので問いごと無くなった。残りの入力: 起動の写しの test（`StartupSceneRequestsTests`）を候補の配線でも流す（元の失敗を探す経路のうち、群の `Failure` は候補に無い。兄弟の失敗を含めて、祖先の `Failure` だけで見つかるかを見る）。見限りの後の遷移が「行き先の Ready」と「旧い側の終わり」のどちらを待つか（上の「K2b で分かった事」の 7）。配線は寿命の span を書かなかったので、本配線では段の開始と終わりの効果から書く（S-9-4c の観測 Off の約束も同じ口で満たす）。内部の数を読む test（`LiveGenerationCount`・`GroupMemberCount` ほか）は中核に当たる事実が無いので、残数を読む口を作るか、公開の結果へ書き直すかを決める。Δ1・Δ5 を採ると診断の `parentReclaim`・`reserved` に当たる事実が無くなるので、05 §5.12 の 2 項目を消すかを決める。O12f は K2c とは別に直せる。

**K2b が答えられなかった事:** 上の 3 の 75 本の意味（次の作業の 4 が答えた。`破れ` 0 件）。配線の正しさの台本の未検査（`remove_deferred_closes_staged_child` の 1 本と、台本に写せなかった遷移の種類 22）。Δ を 1 つずつ採らない組。Player と実機。実際の季節の数のセルでの費用。Unity の実体の残数（EditMode の test の中で閉じたので、Unity の解体を経ていない）。

**S-9-7 から K2c への確認項目（2026-12-28）:** [参照フライト（PR #363）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/363) と [候補の比較（PR #365）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/365) では、ロード中に撤去されたセルは両側とも 0 件だった。K2c の製品配線を使う EditMode 統合テストで、`IScenes.AddChild` → `Remove` による Ready 前の撤去を確認する。親付きの `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` の (b) と (c) を起点に、信号で順序を固定し、締切（PoNR）の前の PreLoad 中と、締切を過ぎたロード中の両方で次を照合する。

- 撤去がロード中の対象個体に届き、Add と Remove がそれぞれ一度決着する。締切後の Δ1 の経路では Add が `NotReady.Removed` となり、途中で Ready に達しない。
- 親の Season を閉じた後に対象個体とそのロード・保持が残らず、同名セルの次の世代に旧い撤去が作用しない。`SceneRequest` と実行した撤去の `ScenePhase/AfterUnloading` を、対象の個体に対応付けて読む。

**結果（PR #367）: EditMode の確認は済み。** 上の 2 つは、信号で順を固定した統合テストで成り立った（[Architecture §21 §9](../../unity/Assets/Docs/Architecture/21-scene-streaming.md#9-テレメトリと受け入れ条件) の A-5）。**Player では未確認のまま残る。** K2c の参照フライトでも、ロード中に外れたセルは 0 件だった。

### K2c の結果と残る判断

2026-12-28、[PR #367](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/367)。以下の「飛行」は、次の作業の 3・6 と同じ参照フライトである。

**結論。** 中核 `SceneKernel` が、製品の唯一の寿命の判断になった。`SceneSystem/KernelHost/` が、公開の要求を中核の入力へ、中核の効果を公開の事実へ写す。`SceneDirector` の旧い寿命の手順（`Loading`・`Unloading`・`TreeClosure`・`FailedLoadCleanup`・`SceneDemandPolicy`）と、変種の切替は消えた。`SceneDirector*.cs` は 5,337 行から 735 行になった。Δ1・Δ4〜Δ7 を採った契約は [Architecture §05](../../unity/Assets/Docs/Architecture/05-scene.md) に在る。K2c で新しく足した約束は、祖先の後始末と Scene 所有の asset の返却が、子の全部の終わりの後になる事である（§5.8 の「撤去の順」）。

**残した物。** 公開 API の型と member、`SceneState` の 14 値、観測の項目の名前、実体の I/O の差し替え口（派生の override）、7 引数の constructor。中核の見限り（`Abandon`）は、規則と検査を残し、公開していない。

**検証。** 判定 C は GO。.NET の引数なしの 244 件と `k2a-wide` の 33 件、Unity の限定 run 1,856 件（同じ台本で中核と配線を比べる 401 件を含む）が通り、誤った実装の patch 25 種は全部、名指しの検査を赤にした。証拠の監査は PASS（2 巡）。全回帰ゲートは head `0d2b78db` で通過した（5,535 件中 5,467 件が通り、failed 0。残りは明示の指定でだけ動く 68 件。Unity は既知の終了 stall で止めた）。

- 変種を消す前と後で同じ出力になる事は、共通の 214 件で確かめた。このうち 54 件ずつは、判定の担当が流し直さず、owner の承認で実装の時の記録を使った。
- 計画、採否、run ごとの値は、[削除する前の HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/b37ad5ee6f5264f5df241e03ea5f88a8b3d4adc2/docs/handoff/SCENE_KERNEL_K2C_WIRING.md) に在る。

**飛行の値（4 本の中央値。5 行目は合計）。** 移した後の Player の最初の 4 本は、5 行目だけが計画の線（4 本の合計で 2 回）を超えた。そこで計画の規則どおり、移す前の Player を同じ機械で build し、前と後を 4 本ずつ、順を釣り合わせて流した。表はその値で、5 つとも許した差の内だった。

| 値 | 移す前 | 移した後 | 上限（移す前 + 許した差） |
|---|---|---|---|
| 1 frame の平均 | 0.613 ms | 0.616 ms | 0.663 ms |
| 窓ごとの最大の間隔の p99 | 2.854 ms | 2.831 ms | 3.354 ms |
| 一括の撤去の最大の間隔 | 3.201 ms | 3.234 ms | 11.501 ms |
| 飛行中の最大の間隔 | 4.324 ms | 4.607 ms | 14.036 ms |
| 16.667 ms 以上の frame | 0 回 | 0 回 | 2 回 |

- 移した後の飛行（暖機を含む 9 本）は全部完走し、Error・例外は 0、作ったセルは全部 Stable に届き、範囲の外に残ったセルは 0 だった。
- **原因の分からない事が 1 つ残る。** 最初の 4 本のうち、1 本目だけに 16.667 ms 以上の frame が 17 回出た。2 周目の止まる区間の約 1.2 秒の間に、60〜109 ms の frame が続いた。セルのロードが終わった約 2 秒後で、その間に Scene の出し入れの記録は無い。その後の 7 本では 0 回だった。値に数えない暖機の 1 本にも 7 回出た（50 ms 以上は 0。どこで出たかは調べていない）。中核が原因とも、そうでないとも示せていない。似た停止がまた出たら、これと突き合わせる。
- 1 台の PC・1 つの経路の値である。最大の間隔の 2 つは許した差が大きく、数 ms の差は区別できない。

**移送されていた入力の扱い**

| 入力 | 扱い |
|---|---|
| S-9-7: ロード中のセルの撤去 | EditMode で済み。Player は未確認（上の「S-9-7 から K2c への確認項目」の結果） |
| K2a: 拒否の理由と、見限り・隔離の区別 | 中核の結果が理由と相手の名前を返す。見限りは公開していないので、公開の理由は無い |
| K2a: 見限りの `Remove` を成功に写さない | 済み。写しは、見限りで決着した撤去を失敗にする |
| K2a: 子の `OnAfterUnLoaded` の間、祖先の scope を使えると約束するか | 約束した（§05 §5.8） |
| K2a: 止まっている個体を値で読む口 | 作っていない。見限りの公開面と一緒に決める |
| K2b: 起動の test を配線で流す、寿命の span、内部の数の読み口、`parentReclaim`・`reserved` | 済み。元の失敗は、閉じた個体が持つ例外から探す。span は中核の効果から書く。数の口は 4 つ（§05 §5.9）。2 項目は常に `false` で残した |
| K2b: 見限りの後の遷移が、どちらを待つか | 残る。見限りの公開面で決める |
| K2b: O12f（閉鎖の後に戻ったロードが台帳へ登録される） | 残る。直す所は `AssetManagement` で、中核とは別に直せる |
| 次の作業の 4: 定数を返す読み口を呼んでいた test | 済み。読み口を 4 つの数か公開の結果へ付け替えた |
| 次の作業の 6: `SceneLoadPeriodTests` の 2 件の書き直し | 済み。撤去の後に戻った失敗は、Error でなく Warning で 1 回出す |
| 取り残される祖先（SS-5 の「旧い入口の削除から移送した入力」の 1） | 済み |

中核の検査の入力に残っていた comment と出典の文 3 件（消えた file への参照、`BeginDispose` の「hook の取消」、`ScriptAgreement` の本数）は、K3（PR #382）で直した。

**owner が決める物。** どれも、着手するかと順は未定である。

- **見限りの公開面。** 戻らない hook の個体を、利用者が指して待ち手を先に解放する口を出すか。入力: (1) 祖先の後始末は子の終わりを待つので、見限った個体の子孫か、見限った個体自身が残る間、祖先の `OnAfterUnLoaded` は来ず、Scene 所有の asset も返らない。(2) 見限りの後の遷移は、今の公開の code のままでは止まる（「K2b で分かった事」の 7 と「見限った後に利用者が進めるか」）。(3) 止まっている個体を値で読む口が要る。(4) 見限りの結果の解放の失敗は、偽が「まだ分からない」なので、最終の失敗は個体の終わりと名前の隔離から拾う。
- **K4。** 一様な入れ子の撤去の順、遅らせた解放、予算で持つ形（「K1a の結果」の 7）。隔離の解除は K3 で済んだ（下の「K3 の結果と残る判断」）。
- **SS-5 の残り。** 済み（[PR #385](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/385)）。項目ごとの決定は、上の SS-5 に在る。
- **実体のロードの幅を 1 から上げるか。** 「owner に返す事」の 1。

### K3 の結果と残る判断

2026-12-29、[PR #382](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/382)。解放に失敗した Scene をやり直し、同じ名前をもう一度使えるようにした。契約は [Architecture §05](../../unity/Assets/Docs/Architecture/05-scene.md)・[§13](../../unity/Assets/Docs/Architecture/13-resource-system.md)・[§21](../../unity/Assets/Docs/Architecture/21-scene-streaming.md) に在る。

**検証。** 判定 C は GO、証拠の監査は PASS（2 巡）。受け入れ条件の Unity の test 56 件と、CI の群 `k3` の 8 検査が通り、誤った実装の patch 23 種は全部、名指しの検査を赤にした。SampleGame の参照フライト 1 本で、解放の失敗は 0 件、出し直した 62 回は全部 Ready になった。全回帰は、計画のとおり流していない。Player では確かめていない。

- フライトの telemetry は、前半（frame 1006 まで）に queue のあふれで 1,466 行の欠けが在る。前半に失敗が無かった事は、queue を通らない Editor の log で確かめた。飛行の後、Editor は終了コード -536870911 で終わった。原因は調べていない。
- 計画、採否、run ごとの値は、[削除する前の HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/05caf83c51d13dfb7a15be4631b18d1489015bbc/docs/handoff/SCENE_KERNEL_K3_RELEASE_RETRY.md) に在る。

**決めた事のうち、後で効く物**

- やり直しを Director で 1 列にしない。違う個体の片付けは、並んでも互いの物に触れない。1 列にすると、戻らない unload 1 つで、ほかの名前のやり直しも止まる。
- 名前の待ちの列と排他は、中核に残した。実体の側へ移す理由になる使い方（遅らせた解放、予算）は K4 に在る。

**残る入力。** どれも、凍結した条件を破らない。

1. やり直しが失敗し続けると、`SceneNode._failures` に例外が増え続ける。**済み（SS-5、PR #385）。** 段ごとの最初の 1 件と、最後の 1 件だけを持つ。
2. `WorldStreamingController` は、ロード中に圏外へ出て自分で外したセルも「失敗」に数える。圏内へ戻った時、そのセルの順が 1 回だけ後ろへ回る。
3. `ReleaseScene` で返せなかった asset を `ReleaseAll` が最後に返す道を、通る test が無い。
4. `tools/SceneKernelOfflineTests/README.md` の検査の表で、`reopen:` の行が、前の空行のせいで表から外れて表示される。
5. 1 つの Scene の unload が戻らないと、同じ `RetryRelease` が片付ける部分木の残りも、それを待つ。
6. 検証の基盤: `tools/Harness/watch-unity-run.ps1` は、CIM の問い合わせが 1 回失敗すると、起こした Unity を残したまま終わる。

## 10. 移行の方針

1. **旧い member は新しい入口の上の互換にする。** `ISceneController.AddScene` / `UnloadScene` と `ISceneOperations` は、SS-1 から SS-3 の間、同じ本体を通る互換として残す。保つのは呼び手ごとの戻り方で、個体と木の副作用は入口に依らず新しい規則になる（§4.2 の表）。閉じ始めた個体は、旧い member を通っても子を受け取らない（C6）。旧い member は名前だけの要求なので、C11 の「名前だけの Add が防がない事」はそのまま当てはまる。枝をまたぐ発行元は、SS-3 までに親を指す形へ移す。
2. **移行は発行元の単位で行う。** 1 つの発行元（距離・companion・major Event・源流・通常の画面）を移すたびに、その発行元が使っていた Game の待ちを外す。2 つの追跡を同じ個体に重ねたままにしない。
3. **SampleGame は実証の場である。** 各スライスの受け入れ条件に、Game の code が何を書かなくて済むようになったかを入れる。Framework だけを変えて Game を後で合わせるスライスは作らない（SS-5 を除く）。
4. **旧い member の最後の扱いは SS-3 の後に決める。** 残すなら「糖衣であり、保証は新しい入口を読め」と文書に書く。消すなら SampleGame と test の呼び手が 0 になってからにする。SS-3 は済み、移行の後の呼び手の数は §9 の SS-4 の「SS-3 から移送した入力」にある。**SS-4 で決めた（2026-12-20、PR #308）:** `ISceneController.AddScene` / `UnloadScene` と Switch・GoBack・`ClearHistory` は新しい入口・遷移の層の糖衣として残し、doc comment と `05-scene.md` に「保証は新しい入口を読め」と書いた。`ISceneOperations`（`BeginAdd` / `BeginUnload`）と `SceneBase.SceneOperations` は廃止に決め、削除は SS-5 で行う（§9 の SS-5 の「SS-4 から移送した入力」）。**2026-12-26 に owner が中間の判定で進むと決めたので、糖衣として残す決定は [PR #357](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/357) の計画の凍結（2026-12-26）で置き換えた。** 糖衣は `ISceneOperations` と一緒に、そのスライスで全部消した。
5. **観測は足すだけ。** span の名前、stage の文字列、`osm.scenes` の既存の項目は変えない。
6. **既存の test は資産として使う。** PR #285 の受け入れ条件と 22 件の patch の言明のうち、呼び手の戻り方を言明する物は、契約を強める SS-1・SS-2 でも guard として残す。変える副作用（§4.2 の表の最後の行）を言明している物は、該当するスライスの A1 が一覧にして、言明を書き直す。

## 11. 進行中の program・PR との関係

| 相手 | 重なり | 順序 |
|---|---|---|
| PR #281（VFX の test が Director の複製を型付きの入口で作る） | constructor と internal の member | 2026-12-20 に未マージで閉じた。7 引数の constructor を reflection で探していた test は、SS-5（PR #385）で `AppSceneSetup` にまとめ、constructor を型付きで呼ぶ |
| S-9（[STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md)）の S-9-4a・4c・4d | 政策と frame の観測。Director の観測（S-9-4b）は完了 | 独立。E へ寄せる時（SS-5）に S-9 の name・payload を変えない |
| S-9-5（参照フライト）・S-9-6 | 「出入りを繰り返しても寿命の契約は保たれるか」を実経路で問う | **済み（2026-12-27、PR #363）。寿命の契約の破れは 0 件。** SS-3 の後に取ったので、台帳の撤去の後の実経路の確認を兼ねる。以下は計画の時の記述。SS-3 の後に取ると、台帳の撤去の後の実経路の確認を兼ねる。SS-R1 の値をここで取れるかを S-9-5 の A1 で見る。§9 の次の作業の 3 の口は、飛行の前に入れる |
| S-9-7（完了） | Full ティアのセルは `IScenes` を使い、共通の Scene System で寿命を管理する | [Architecture §21 §11](../../unity/Assets/Docs/Architecture/21-scene-streaming.md#11-撤退ライン)。K2c（PR #367）が寿命判断を `SceneKernel` に移し、「S-9-7 から K2c への確認項目」を EditMode で確かめた |
| S-5（季節の遷移。[SEASON_WORLD_DESIGN.md](SEASON_WORLD_DESIGN.md)） | 手順が「枝の in-flight が 0 になるまで待つ」を持つ | SS-2 の完了に加えて、S-5 が頼る発行元（距離・companion・源流）が親の個体を指す形へ移り、枝の保証が実経路で示されている事を開始の条件にする。発行元の移行は SS-3（PR #306）で済んだ。枝の保証は実 Director の EditMode の test で示した（Play の実経路の確認は S-9-5 の参照フライトか S-5 の A1 が決める） |
| HLOD（[HLOD_PROGRAM.md](HLOD_PROGRAM.md)） | 「ready まで旧表示を保持」 | Gate 0 の観測は独立。保持の設計は SS-1（Ready）の後 |
| Content（[PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)）の S4-4b-11・S4-4d | 実体のロードの時期、初回の Scene の統合 | SS-5 の C と同じ場所。先に着手した側の head を、後の側が A1 で読み直す |
| 起動の再編（BuildSystem 独立化の C1。[PR #433](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/433) で完了） | Director の組み立ての前後の段 | 独立。SS-5 は起動の順を変えない |
| 検証の層（[VERIFICATION_LAYERS_PROGRAM.md](VERIFICATION_LAYERS_PROGRAM.md)） | A を Unity 非依存にできるか | この program は assembly を動かさない。SS-5 の結果（A が触る Unity の型の一覧）を V5 の入力に送る |
| [PR #265](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/265)・[PR #264](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/264) | Update の例外の隔離、Scene Graph の閉路 | 独立 |
| PR #282 の賭け 2（ゲームの規則を 1 本載せる） | Pause・Update・親子の Ready を通る | SS-1 の後なら、迂回の数え方に Ready の契約を使える。§7 の Update の停止の利用者になりうる |

2026-12-14 の時点で、`SceneSystem`・`Streaming`・SampleGame の Streaming の code を変えている未マージの branch は無い〔確認。open の PR の branch を `develop` と比べた〕。

## 12. owner に返す判断

| # | 決める事 | 推奨 | 理由 | 認めない時 |
|---|---|---|---|---|
| O-1 | §3・§4.1 の向き（個体の参照を中心にした 1 入口と、木の収束）を program として採用するか | 採用 | Game の約 970 行が埋めている 2 つの穴（個体が分からない、枝が閉じたか分からない）を、移植ではなく契約で消せるのは案 3 だけである | 案 1（今の 2 入口を広げる）になる。発行元は移せるが、枝の待ちと台帳は Game に残る |
| O-2 | 個体と木の規則を今より強くするか（C3: Remove の戻りは寿命の終わり、C4: 生成に失敗した個体は回収する、C6: 親の Remove は木を閉じる、C11: 子の要求を親の個体に結ぶ）。個体の規則は入口ごとに分けられないので、旧い member を通る呼び手にも 3 つが変わる（§4.2 の表の最後の行: `OnStabled` の例外の後に個体が残らない、他の要求が残っている個体が先発の取消で止まらない、保留の消費が要求した Add に依らない） | 4 つとも採用。旧い member は呼び手ごとの戻り方だけを保つ | 利用者が待ちたいのはこの節目で、今は Game が event と polling で作っている。変わる 3 つは、残留と取りこぼしを減らす向きである。SampleGame の枝の組み立ては「失敗した Add は Framework が回収済み」を前提に書かれている（`SessionSeasonController.cs:258`）〔確認〕。変わる副作用に頼る呼び手と test の一覧は SS-1 の A1 が作る | 強くしない保証の分だけ Game の待ちが残る。C6・C11 を外すと SS-2・SS-3 の大半が成り立たない。旧い呼び手の副作用を変えない場合は、新旧の入口を同じ個体に混在させられないので、発行元の移行を 1 回で行う順に変える |
| O-3 | 着手の時期と、S-9・S-5・Content の残りとの優先順位 | SS-0 と SS-1 の A1 は採用の後すぐ始められる。SS-1 の凍結は SS-0 の結果の後にする。S-5 は、SS-2 と、S-5 が頼る発行元の移行の後に置く | code の重なる未マージの branch が無い（§11）。S-5 はこの契約の最初の利用者になる | 時期は owner が決める。採用は着手の指示ではない |

これ以外（型の名前、スライスの中の分割、旧い member の最後の扱い）は担当が決め、各スライスの HANDOFF に記録する。

**owner の裁定（2026-12-14）**

- **O-1: 採用。** 個体の参照を中心にした API と、木の寿命の管理（案 3）。
- **O-2: 方向を採用。** 強い寿命の保証を目標とする。詳細な契約は各スライスの A3 で凍結する（§4.2 は向きとして読む）。
- **O-3: 着手の時期は別途判断する。** program の採用と実装の開始を分ける。SS-0・SS-1 の A1 も、owner の着手の指示まで始めない。
- 2 巡目の計画レビューの指摘は、SS-0〜SS-4 の設計入力・受け入れ条件として記録し（§9「2 巡目のレビューから受けた入力」）、program の中では解かない。

## 13. Program の完了条件と、残す物

**完了条件**

1. 利用者の契約が `05-scene.md` に 1 つの入口として書かれ、C1〜C11 の各項が test か、守れない範囲の明記で裏付けられている。合否は Game の行数や class の数ではなく、ゲームが Scene を安全に使える契約がある事と、遷移が公開の契約だけで書ける事で見る。
2. SampleGame に、Framework の具象への downcast、Stable の polling、Game 独自の「発行済みの要求の台帳」と「終端の追跡」が無い。残る待ちは Game の判断として理由が書かれている。
3. §2.4 の 12 件が全部分類されている（SS-3。済んだ）。
4. 遷移が公開の契約だけで書かれ、別の手順を調停と個体の手順を変えずに足せる事が test で示されている（SS-4。済んだ: 遷移の層の IL の参照の検査 `SceneTransitionsBoundaryTests` と、「先に Ready、後で Remove」の手順の `ReadyFirstTransitionTests`）。
5. Director の内部が §6 の境界で分かれ、個体の印と終端処理の書き手が 1 か所である（SS-5。済んだ: 書き手は K2c で 1 か所になり、実体の出し入れは `ISceneBodySource`・`ISceneBody` へ分かれた。分けないと決めた物は §9 の SS-5 の表）。
6. 既存の観測の出力（span・stage・`osm.scenes`）が、項目の追加だけで保たれている。
7. 残す物（下）が `05-scene.md` か後続の候補に書かれている。

**今回行わず、残す物**

- 共存する遷移・写しを使う遷移・手順の選択の製品機能、Update の Scene 単位の停止、描画の制御（§7）。
- 同じ名前の 2 個体の共存と、周辺 4 か所の key の変更（§7）。
- 寿命の調停を Unity に依存しない assembly へ出す事（§6）。
- `IncrementalAlways` を LoadType として残すかの判断。利用は 0 件だが、参照 0 を削除の理由にしない。
- 外部の独自の backend と全プラットフォームでの確認（PR #285 と同じ）。

**途中で止められる点。** SS-1 が済めば、Ready の到達と個体の区別が契約になり、downcast が消える。SS-2 が済めば、枝の閉じ方が契約になる。S-5 が使えるのは、S-5 が頼る発行元が親を指す形へ移った後である（§11）。SS-3〜SS-5 は 1 つずつ独立に価値が出る。

**未確認**

- 距離セルが出入りを続ける間、Update の gate が全体の活性化をどれだけ止めるか（SS-R1）。
- 直接の Unload が取消を頼んで戻った後、フックが token を見ない時に個体が残るか（§2.2。SS-2 の A1 で test にする）。
- 祖先や `NecessaryAlways` の子として作られた個体に、締切の後で立った保留が消費されるか（§2.8）。
- ~~`MajorEventDriver` の捕捉の技巧が、context を受ける入口で要らなくなるか（§5）~~ → SS-3 で要らなくなった（完了の通知先は `SceneAddOptions.Context` で渡し、受理した個体は `SceneRequest.Instance` で読む）。
- `InGameUI`・`ResultScene`・`MajorEventStartBinder` が親の service を `GetLoadedScene` で引く所（発行元ではない。SS-3 の HANDOFF §2.6）。所有するスライスは無い。`WaitService` へ移すかは、その画面を触る次のスライスが決める。
- 調査の担当の報告のうち、起草の担当が抜き取りで確かめていない行（〔調査〕の印の所）。各スライスの A1 が、依拠する前に読み直す。
- `OnStabled` の例外の後に残る個体や、先発の取消が合流者へ届く事に頼っている呼び手・test が在るか（O-2 で変わる副作用の範囲。SS-1 の A1 が一覧にする）。
- ~~親が閉じ始めている時の名前だけの Add を、拒まずに次の世代の要求として受ける事が、利用者の期待に合うか~~ → SS-2 で拒むと決めた（owner、2026-12-16。[SS-2 の HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/2809c6295326cf9078827e1630275e153333404b/docs/handoff/SCENE_SYSTEM_SS2_TREE_CLOSURE.md) §4.3）。
- 2 巡目の計画レビュー（対象 `01fa9505`）の指摘 R2-1〜R2-7 は解いていない。各スライスの A1 が答える（§9）。
- 各 test の中身の網羅性は読んでいない。Unity では何も実行していない。

## 14. 外部の計画レビューの採否

### 1 巡目（PR #289 のコメント、対象 `af0166a2`、2026-12-14 に反映）

判定は「方向は支持、revision 2 を要求」。指摘は 4 件で、全部採用した。静的なレビューで、Unity の実行と base の全 source の独立の監査は行っていない、と回答に書かれている。

| 指摘 | 採否 | 反映 |
|---|---|---|
| P1-1 C2・C4 が要求の失敗と個体の生成の失敗を混ぜていて、合流と旧い入口の互換と両立する条件が無い | 採用 | §4.2 に 4 つの分離を置いた。token は「要求の取り下げ」で、他の要求が残っていれば個体に作用せず、求める要求が 0 になった生成だけを取り消す。C4 を「生成に失敗した個体の回収」に限った。新旧の混在で保つのは呼び手ごとの戻り方までとし、個体と木の副作用は入口に依らず 1 つの規則にすると書いて、変わる 3 つを owner に返した（O-2）。C6 を全部の経路に共通の規則にした。SS-1・SS-2 に混在・取り下げ・Ready 済みの個体・Remove との競合の場合を入れ、C4 を SS-1 へ移した |
| P1-2 木の受理を、親の名前ではなく世代に結ぶ必要がある | 採用 | C11 を足した（親の個体を指す要求、発行の呼び出しの中で決まる受理、閉鎖の後と次の世代への拒否、名前だけの Add が防がない事）。§5 の (3) を親の個体を指す形に直した。SS-0 の判定に 6 つの場合と、成功に数えない物、有限性の書き方を足した。反映の時に code と照合し、OnDemand の子の Add が今も受理の時の親の組へ結ばれている事（`FindAdmittingParent`）を C11・C6 の「今との違い」に書いた。欠けているのは、呼び手が親の世代を指す手段である。名前だけの Add は、親が閉じ始めている時も拒まず、次の世代の要求として受ける（今と同じ。通常の操作で「外してすぐ載せ直す」を 1 行のままにするため）。この選び方は未確認に載せた |
| P1-3 Ready の意味と、SS-1 から SS-4 への依存 | 採用 | C2 を「到達の事実」に直し、§4.2 に成立点・含めない物・今使えるかの読み方・親子の関係を書いた。SS-1 の A1 に、遷移の起動と保留の消費を新しい入口から外す 2 案の比較を依存の判定として足した。SS-4 を、遷移の結果を分けて返す形と、失敗の場合の test の中の手順に直した |
| P2 SS-0 の結果で SS-1 の API が変わらないか | 採用 | SS-1 の A3 の凍結を SS-0 の結果の後にし、SS-2 で作り直しが要る時に止める gate を §9 に置いた。S-5 の開始の条件を §11 で直した |

影響する A2 の観点の再レビューは、この文書が program の A0 で A2 を行っていないので該当しない。各スライスの A2 が行う。

### 2 巡目（PR #289 のコメント、対象 `01fa9505`、2026-12-14 に記録）

判定は「program の向き・採用と SS-0 の着手は支持。SS-1 の契約の凍結には指摘の解消を条件とする」。大きな再計画は要らない、とある。静的なレビューで、Unity の実行と全部の呼び手の独立の監査は行っていない。

指摘（P1-1・P1-2・P2）は、owner の指示により program の中では解かず、R2-1〜R2-7 に分けて §9 に各スライスの設計入力・受け入れ条件として記録した。採否は各スライスの A3 が残す。program の本文で直したのは、互換の表の食い違い（R2-3。未決定と書いた）、§4.2 を向きとして読む事の明記、関係する箇所（§4.2・§4.3・SS-0〜SS-4）から R2 の行への参照だけである。レビューが挙げた行番号（`SceneDirector.Loading.cs:756-845`・`PlayerScene.cs:151-170`）は、記録の時に base で場所を確かめた。
