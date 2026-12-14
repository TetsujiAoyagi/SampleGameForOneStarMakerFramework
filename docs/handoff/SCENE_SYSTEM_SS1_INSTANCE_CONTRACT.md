# SS-1: Scene の個体の参照と 1 つの入口（通常の操作と Streaming を同じ公開 API で扱う）

## 0. メタデータ

- type: `slice`（[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) の SS-1）
- status: `A`（A1。SS-0 の結果を取り込んだ revision 2。**A2 未実施、A3 未凍結**）
- branch: `claude/gallant-hamilton-i6jnhz`（PR の base は `develop`）
- 調査の base: `190f2650`（`develop` の head、2026-12-14。PR #289・#290 のマージ後）。code の事実はこの base で読んだ。行番号もこの base の物である
- implementation base commit: 未固定（A3 で固定する）
- implementation head commit: `未固定`
- A3 凍結記録: `未凍結`
- risk: `high`（公開 API、所有者・寿命、並行処理、旧い呼び手の副作用を変える）
- owner: root（依頼者）
- created: 2026-12-14
- expires: 2027-03-31（program と同じ）
- SS-0 の入力: [SCENE_SYSTEM_SS0_SPIKE.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/7a9fc1e10911f16fb3760516b7bf56d69b32fbf6/docs/handoff/SCENE_SYSTEM_SS0_SPIKE.md)（PR #294、branch `claude/ss0-scene-tree-spike` の head `7a9fc1e1`。research で、マージしない前提。取り込みは §4.12）
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`（§5.14 を新しい入口の契約で置き換える）、`21-scene-streaming.md`（backend の組み立て）、`28-telemetry-contract-v3.md`（個体の連番の追加項目）
- Phase A snapshot の取得案内・状態: 未生成（A2 の入力版は A1 の確定後に固定する）
- Phase B result snapshot / evidence bundle / C' blind bundle: 未生成
- 引継ぎ票:
  - 次の Phase・役割: A2（独立レビュー）。アーキテクチャゲート 1 件、目的レビュー 1 件、`high` のための A0 だけを読む代替構成のレビュー 1 件
  - 次の作業: A2 の入力版（固定 base と本書の copy の sha256）を固定して A2 を依頼する
  - 引き継ぐ commit: この文書を含む PR の最終 commit（tree の外で渡す）
  - 必要な権限: なし（文書だけ）。A2 以降も Unity の実行は要らない
  - 停止規則: A2 と外部計画レビューの前に A3 の凍結をしない。製品の code に触れない
  - 引き渡さないもの: 目的レビューには §1 の目的と利用者の欄の原文だけを渡す（この文書の他の節を渡さない）

### 根拠の印

- 〔確認〕は、この担当が base の code・文書を読んで確かめた事。〔調査〕は、調査の subagent 1 件（呼び手の一覧）の報告に依り、この担当は抜き取りで確かめた事。〔推論〕は推論。
- Unity の test と Build は実行していない（クラウド環境に Unity は無い）。実行で確かめる点は §5 に後続の検証項目として書いた。

## 1. 目的と対象外

- 目的: 通常の Scene 操作（画面の追加・撤去・切替、ダイアログ）と Streaming（距離・companion・Event のように継続して追加・撤去する仕組み）を、ゲーム開発者が 1 つの公開 API で安全かつ簡潔に扱えるようにする。その API は、作用した Scene の個体を 1 つの参照で指し、個体が使える状態になった時点（Ready）と終わった時点（Ended）を待てて、待たない使い方でも何も失わない。単純な操作は 1 行で書け、複雑な操作には要求の取り下げ・親個体への束縛・失敗の理由が届き、どちらの場合もゲーム開発者に要求の内部状態や参照カウントの管理を求めない。この API を、後続の SceneDirector の責務分割（SS-5）と Scene 遷移の拡張（SS-4）の基礎にする。
- 利用者: (a) OSM で Scene を出し入れするゲーム開発者（画面の切替・ダイアログを書く人と、Streaming のように継続して要求を出す仕組みを書く人）。(b) Scene System を変更する担当（人と AI）。
- 対象外:
  - 木を閉じる契約（親の Remove が、受理済みの子の要求と子孫の個体が全部終わってから戻る。C6・C11 の完全な形）。SS-2 が持つ。SS-1 は親を指す要求の **型と受理時の拒否** までを持つ（§4.9）
  - Switch・GoBack・履歴・表示を寿命の手順から外す事、遷移の結果の型。SS-4 が持つ。SS-1 の新しい入口は表示の引数を持たないが、旧い入口の表示はそのまま残す
  - companion・major Event・源流・距離の発行元の移行と Game の台帳の削除。SS-3 が持つ。SS-1 で Game が変えるのは §3 の 4 か所だけ
  - Director の内部の境界の分割（SS-5）。`SceneState` の値の追加（C9。しない）
  - 同じ名前の 2 個体の共存（C10。しない）
- 現況: §1.1〜§1.3

### 1.1 現状の公開 API と利用箇所（base `190f2650`）

**公開面**〔確認〕

| 型 | 公開する物 | 戻りの意味 |
|---|---|---|
| `ISceneController` | `AddScene(id, afterOnLoadedTask, ct, context, progress, loadingDisplay, telemetryTags, priority, telemetryLevel)`、`UnloadScene(id, loadingDisplay, …)`、`SwitchScene`、`GoBack`、`ClearHistory` | Add の正常な戻りは Ready を意味しない（下の §1.2）。Unload はロード中の相手に保留・取消を頼んで即時に戻る |
| `ISceneOperations`（PR #285） | `BeginAdd(id, priority, level)`、`BeginUnload(id, display, level)`、`Closed` | `SceneOperation{Identity, Request, Target}`。`Target` は登録された個体の `ISceneLifetime`、無ければ null。各 task は 1 回だけ待てる |
| `ISceneLifetime` / `SceneLifetimeEnd` | `Ended` → `Removed` / `CancelCleanedUp` / `DirectorClosed` | 何度でも待てる。Ready は無い |
| `ISceneQuery` | `GetLoadedScene(id)`、`IsSceneLoaded(id)`、`IsSceneStable(id)` | 名前で引く。撤去が始まった個体は返さない（`SceneDirector.cs:230-255`） |
| `SceneDirector` の具象だけ | `OnSceneEvent`、`GetContentLoadRecord`、`CanGoBack`、`ISceneVolumeQuery` の実装 | — |
| `SceneEvent` | `Type`（StateChanged / Added / Removed / CancelCleanedUp）、`SceneIdentify`、`State`、時刻 | 名前だけを運ぶ（`SceneEvent.cs:30`） |
| `SceneBase` | 注入は `ISceneQuery` と `ISceneController` だけ（`SceneBase.cs:96-101`）。`CreateTransitionPlan()`（`:203`） | — |

**利用箇所**〔調査。行は報告の物で、この担当は太字の行を読んだ〕

| 群 | 主な呼び手 | 何をしているか |
|---|---|---|
| Framework の起動 | `AbstractApplicationInitializer.cs:447-459`・`:569-754` | Director を組み立て、`UpdateSystemHost.BindSceneDirector(具象)` と `Vfx.BindSceneLifecycle(OnSceneEvent, query)` に渡す。最初の Scene を `AddScene` で await し、`IsSceneStable` を 1 回ログに読む（polling ではない） |
| Framework の購読者 | `UpdateSystemHost.cs:113-145`、`VfxSystem.cs:545-588` | `SceneEvent` の `Type`・`SceneIdentify`・`State` を名前で数える。**switch は既知の型だけを扱い、default で例外にしない**〔確認: UpdateSystemHost〕 |
| Streaming | **`SceneDirectorStreamingBackend.cs`**（具象の Director を受ける）、`WorldStreamingController.cs:92`・`:191`・`:215` | 政策は要求を await せず、`IsLoaded` を毎 Tick 照合し直す（G-6） |
| 画面の切替 | **`SceneFlow.cs`**（`SwitchScene` 3）、`TitleScene.cs:80`、`HomeScene.cs:40`・`ResultScene.cs:63`（`OnStabledImpl` から `SceneFlow` を await） | 表示は既定の BlackScreen。`GoBack`・`ClearHistory` の本番の呼び手は 0 |
| ダイアログ | **`HpGaugeScene.cs:50`**（`AddScene("ConfirmDialog", …).Forget()`）、**`ConfirmDialogScene.cs:49`**（自分を `UnloadScene(…).Forget()`） | 開く側は閉じた事を知らない |
| 親の service | **`PlayerScene.cs:147-205`**、`InGameUI.cs:99`、`ResultScene.cs:51`、`TitleScene.cs:101`、`MajorEventStartBinder.cs:84` | `SceneQuery.GetLoadedScene(parent.Identity) as IService`。PlayerScene だけが polling で待つ |
| 季節の枝 | **`InGameSessionScene.cs:121-147`**（唯一の downcast `is not SceneDirector`）、**`SessionSeasonController.cs:317-394`**、`MajorEventDriver.cs`、`SessionCellCompanionLoadDriver.cs`、`DistanceSceneOperations.cs` | 同じ Director を controller・query・volume・backend・終端の event として 5 通りに渡す。Add の後に名前で個体を捕捉し、`IsSceneStable && ReferenceEquals` を毎 frame 照合する |
| Editor の probe | `SampleGameUnitPlayProbe.cs:128`・`:467-516` | `AppInitializer.CurrentSceneDirector`（具象）から `OnSceneEvent`・`GetContentLoadRecord` を読む |

- `afterOnLoadedTask` に null 以外を渡す本番の呼び手は 0（test の `SceneDirectorAddSceneTests.cs:65` だけ）。`CreateTransitionPlan` の override は本番 0（test の 2 つだけ）。`LoadingDisplayType.Indicator` の利用は 0〔調査〕。
- test の呼び手（概数）: Framework の test で `AddScene` 約 190、`UnloadScene` 約 85、`BeginAdd` 37、`BeginUnload` 27。SampleGame の test で `AddScene` 約 22、`IsSceneStable` 20、`IsSceneLoaded` 25。Play 系の 3 file が 7 引数の constructor を reflection で探す（PR #281 が扱う）〔調査〕。

**今の木**（SampleGame の `SceneResource`〔確認〕。`LoadType` は 0=OnDemand、1=NecessaryAlways）

```text
OutGameScene [NA の root]
  ├── Title [OnDemand]
  ├── OutGameSession [OnDemand] ── HomeScene [OnDemand]
  └── HpGauge [OnDemand] ── ConfirmDialog [OnDemand]
InGameScene [OnDemand の root]
  └── InGameSession [NA]
        ├── InGameUI [NA]、PlayerScene [NA]、Result [OnDemand]
        └── Season_Spring 等 [OnDemand]
              ├── Spring_Lighting [NA]、Spring_AtmosphereVFX [NA]、Spring_Event_* [OnDemand]
              └── Spring_Cell_x_y [OnDemand] ── Environment / Lighting / Events / VFX の companion [OnDemand]
```

### 1.2 今の手順（読んだ順）

- **Add の受理。** 同じ名前の進行中の Add があり、その先発が選んだ個体が撤去・取消へ進んでいなければ合流する（`SceneDirector.Loading.cs:83-100`）。合流者は先発の完了源を待つだけで、先発の取消・失敗・正常をそのまま受ける。OnDemand の子は受理の時に現役の親の組を記録する（`:160-183`）。
- **締切（PoNR）。** 祖先と対象と NA / IA の子の PreLoad の後に、組の `LoadCts` を外す（`:354-362`）。取消の token は先発の 1 本で、PreLoad に合流した別の Add の取消は効かない。逆に、先発の取消は合流者と共有の祖先の PreLoad も止める〔確認。`LoadSceneBase` の合流 `:542-552` は先発の token で走る〕。
- **個体の手順。** Unity のロード → Loaded → WaitLoadChildScene → **NA の子の Unity のロードから `OnStabled` まで全部を await** → 自分の `Initialize`・`OnLoaded` → Initializing（ViewIn）→ Stable と `Added` の通知 → `OnStabled`（`:756-845`）。IA の子は Forget（`:802-805`）。
- **Add の戻り。** Stable の後に、`afterOnLoadedTask`、Hide、**その Add が対象にした組の保留の消費**（`:400-407`）、**遷移計画**（`:409-420`）を同じ要求の中で await してから戻る。
- **取消の戻り。** 呼び手の取消と親の離脱は呼び手へ OCE。Unload が窓の中で取り消したロードは、Add を**正常に戻す**（`:471-476`、test `SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest` が合流者も正常に戻る事を確かめている）。
- **失敗の回収。** OCE 以外の例外は、その Add が作った組を回収する。ただし Stable に達した組は残す（`SceneDirector.FailedLoadCleanup.cs` の `ClassifyOrResumeCreatedScene`）。`OnStabled` が投げた個体は Stable のまま残る（test `SceneDirectorFailedLoadCleanupTests.AddScene_StabledException_KeepsStableScene_WithoutPending`、`SceneOperationTests.StabledFault_RetainsTargetUntilRemoval`）。
- **Unload。** Stable / Initializing なら 3 相で撤去。ロード中なら窓の中は `LoadCts.Cancel()`、窓の外は組に保留を立てて即時に戻る（`SceneDirector.Unloading.cs:96-108`）。親の撤去はロード中の子に回収を予約して先へ進む（`:483-491`）。保留を消費するのは「その組を対象にした Add」だけなので、IA の子と祖先として作られた組の保留は消費されない（05-scene §5.7 の既知の不具合）。
- **閉鎖。** Dispose は辞書を空にし、寿命を `DirectorClosed` で終える（`SceneDirector.cs:348-399`）。

### 1.3 現行契約の問題点（ゲーム開発者から見て）

| # | 問題 | 起きる事 | 根拠 |
|---|---|---|---|
| P1 | Add の正常な戻りが Ready を意味しない | 戻った後に個体が無い（窓の中で Unload された、保留で撤去された）。Game は名前で引き直して照合する | `Loading.cs:400-407`・`:471-476`、`SessionSeasonController.cs:373-394` |
| P2 | 戻りと個体が結ばれていない | 「どの個体が Ready になったか」を Game が名前と参照比較で作る | 同上、`MajorEventDriver.cs:346-347` |
| P3 | Unload の戻りが終わりを意味しない | ロード中の相手だと即時に戻る。終わりは event で待ち直す | `Unloading.cs:96-108`、`SessionSeasonController.cs:396-409` |
| P4 | 先発の取消が他の要求を巻き込む | 1 人の取消で、合流者と共有の祖先の生成が止まる。逆に、後から合流した呼び手は自分の取消が効かない | `Loading.cs:83-100`・`:542-552` |
| P5 | `OnStabled` の例外で個体が残る | 要求は失敗したのに個体は Stable のまま。Game は「失敗した Add は回収済み」と書いている（`SessionSeasonController.cs:258`）が、そうではない | `FailedLoadCleanup.cs`、上の test 2 件 |
| P6 | 保留の消費が要求に依る | IA の子と祖先の保留が消費されず、載ったまま残る | 05-scene §5.7 |
| P7 | 入口が割れていて具象へ downcast する | `ISceneOperations`・`OnSceneEvent`・`ISceneVolumeQuery` が `SceneBase` から届かない | `InGameSessionScene.cs:125` |
| P8 | 親の service を待つ方法が polling しかない | NA の子の `OnStabled` は親の `OnLoaded` より先に走る（今の順）。子が hook の中で親を await すると循環する | `PlayerScene.cs:80-87`・`:147-170`、`Loading.cs:781-818` |
| P9 | event が名前しか運ばない | 購読者は同じ名前の前後の個体を区別できない | `SceneEvent.cs` |
| P10 | 待たない呼び手の失敗が見えにくい | `.Forget()` の Add の失敗は UniTask の未観測例外として出る。`ISceneOperations` の task は 1 回しか待てない | `HpGaugeScene.cs:50`、`ISceneOperations.cs` の型の comment |
| P12 | 名前だけの Add が、閉じ始めた親の下に子を作る | 子は内部の不正な状態遷移（`PreUnloading → Loading`）で失敗して回収される。C6 の「閉じ始めた個体は子を受け取らない」が今は成り立たない | SS-0 の B3 |
| P13 | 子の Unity の unload が投げると、終端の無い残留になる | 子は `Unloading` のまま辞書に残り `Ended` が来ない。同じ名前の次の Add は通過待ちで止まり続ける | SS-0 の B7 |
| P11 | hook の中で子の Add を await すると止まる | 親の `OnLoaded` から子を await すると、子の手順が親の Unity のロードの完了を待ち、停止する | `InGameSessionScene.cs:151` の comment、`Loading.cs:368-378`・`:726-731` |

### 1.4 UC ごとの利用者の入力

| UC | 利用者が選ぶ・入れる物（誰がいつ） | 機械が決める物 | 目的からの正当化 |
|---|---|---|---|
| UC1 Scene を出す | Scene の名前（実行時の操作）。任意で取り下げの token・context・優先度（実行時） | どの個体に作用するか（合流・新しい世代）、祖先と NA / IA の子の生成、締切、Ready の時点 | 名前は「何を出すか」で、Game にしか決められない。token は「もう要らない」を言う唯一の手段（要求の取り下げ）。context は遷移先へ渡すデータ。優先度は Streaming の政策が決める。他は Framework が木の定義から決める |
| UC2 Scene を外す | 外す個体の参照、または名前（実行時）。任意で待ちをやめる token | 撤去の順（3 相）、ロード中の相手の扱い（締切の前は取消、後は Ready 後に撤去）、子孫の扱い | 外す対象は Game の判断。名前は単純な操作の糖衣。待ちの token は待ちだけに効き、撤去は止めない（寿命の保証のため） |
| UC3 子を親の個体の下に出す | 親の個体の参照と子の名前（実行時） | 受理の時点での親の生死の判定 | 「どの世代の親の下か」は Game が持つ参照でしか言えない（C11） |
| UC4 個体の状態を読む・待つ | 個体の参照（実行時） | Ready・Ended の到達、今使えるか、終わりの理由 | 待つ対象は Game が選ぶ |
| UC5 個体の service を得る | 個体の参照と型（開発時に型を宣言、実行時に引く） | 個体が service を出せる状態か | 型は Game の設計。Framework は「いつ使えるか」だけを決める |
| UC6 待たずに出し続ける（Streaming） | UC1・UC2 と同じ。await しない | 失敗の記録、状態の照合用の読み口 | 政策は要求を待たない（G-6）。待たない事で失うものを作らない |
| UC7 開発時の宣言 | 木の形と `LoadType`（開発時。Scene Graph） | 生成の需要の伝わり方 | 今と同じ。SS-1 は宣言を増やさない |

参照カウント・所有権・要求の状態を利用者の入力にしない（program の原則 3）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 「Scene の個体を 1 つの参照で指し、Ready と Ended と要求の取り下げ・失敗を個体の単位で決めた 1 つの入口を、旧い入口と同じ個体に混在させたまま置けるか。その入口で、Game は downcast と Stable の polling を書かずに今の画面・ダイアログ・親の service の使い方を書けるか。」

### 進める最低条件

**不変条件**（起きてはいけない事）

| # | 守る主張 | 主張を崩しうる既存の経路（この担当が洗った範囲） |
|---|---|---|
| N1 | Ready に達していない個体を Ready と報告しない。Ready の到達は、その個体の `OnStabled` が例外なく戻った後だけである | `Added` の通知と `SceneState.Stable` が `OnStabled` より前に立つ（`Loading.cs:838-844`）。Initializing 中に撤去が勝つ分岐（`:832-835`）。閉鎖が hook の後に来る場合（`SceneBase.cs:ThrowIfDirectorClosed`） |
| N2 | 1 つの要求と、その合流者は同じ個体の参照を受け、同じ名前の別の世代を混ぜない。旧い個体の Ended で新しい個体の Ready を解かない | 合流の判定（`Loading.cs:83-100`・`:145-154`）、PreLoad の合流（`:542-552`）、撤去中の旧い個体の通過待ち（`:256-284`）、通知からの同期の再入（PR #285 の I1 の経路） |
| N3 | 他の需要が残っている個体の生成を、1 つの要求の取り下げで止めない。木が求める子・祖先（NA / IA の子、祖先の自動生成）を、外部の取り下げで止めない。Ready に達した個体を、取り下げ・他の個体の失敗で壊さない | 先発の token が組の `LoadCts` になる所（`Loading.cs:286-287`・`:634-637`）、PreLoad の合流が先発の token で走る所（`:542-552`）、NA / IA の子の PreLoad が親の token で走る所（`:667-686`）、取消の掃除が作った組を全部戻す所（`:428-446`） |
| N4 | 生成の需要が全部無くなった個体を、載ったまま残さない（締切の前は取消の掃除、後は Ready の後に Framework が撤去）。逆に、新しい需要が残っている個体を回収しない | 締切の後は取消が効かない所（`Loading.cs:354-362`）、保留が要求の Add でしか消費されない所（`:400-407`）、IA の子の Forget（`:850-872`） |
| N5 | Ready に達する前に個体の手順が例外で失敗した個体を残さない。その個体を求めていた要求には全員に同じ失敗を返す | Stable の組を回収から外す所（`FailedLoadCleanup.cs` の `ClassifyOrResumeCreatedScene`）、IA の子の失敗の回収（`Loading.cs:867-871`） |
| N6 | 旧い入口の呼び手の戻り方（戻る時点、例外の型、Unload の即時の戻り、窓の中で撤去されたロードの正常な戻り）を §4.10 の表のとおりに保つ。表で「変える」とした行だけが変わる | 同じ本体を通る旧い入口（`AddScene`・`UnloadScene`・`BeginAdd`・`BeginUnload`・`SwitchSceneCore`・`ExecuteTransitionPlan`） |
| N7 | 閉鎖の後に Ready を報告せず、新しい個体を作らない。閉鎖を Removed と報告しない（PR #285 の I5） | PR #285 の §4.3 の経路の全部と、新しい入口の受理・Ready の公開・回収の予約の消費 |
| N8 | 新しい入口の Remove の待ちは、その個体の Ended より前に正常に戻らない。待ちの取消で撤去を止めない | ロード中の相手で即時に戻る所（`Unloading.cs:96-108`）、親の回収の予約（`:483-491`） |

**成立条件**（起きなければならない事）

| # | 成立条件 |
|---|---|
| S1 | `await Scenes.Add(id)` が、Ready に達した個体の参照を返す。Ready に達せず終わった時は、理由（取り下げ・生成の失敗・撤去・親の撤去・閉鎖）を区別できる例外になる |
| S2 | 要求の発行の戻りで、作用する個体の参照が同期で読める（受理されなかった要求は null と拒否の理由）。その参照で Ready と Ended を何度でも待て、今使えるかを同期で読める |
| S3 | `await Scenes.Remove(instance)` が、その個体の Ended まで待って理由を返す。ロード中の相手でも同じ |
| S4 | 待たない要求の失敗が Director のログに 1 回出て、UniTask の未観測例外を出さない。状態は個体の参照と名前の照合で読み直せる |
| S5 | 親の個体を指して子を出せ、その親が撤去を始めた後と終わった後は受理されない（拒否の理由を返す）。同じ名前の次の親へは届かない |
| S6 | `SceneEvent` が個体の参照を運び、Ready の通知が出る。telemetry と `osm.scenes` に個体の連番が足される（既存の項目は変えない） |
| S7 | SampleGame の `InGameSessionScene` が downcast を書かない。`PlayerScene` が親の service を polling で待たない。`HpGauge` / `ConfirmDialog` が新しい入口で開閉と「閉じた事」を書ける。`SessionSeasonController.AddAndCaptureStableAsync` の Stable の polling が無い |

### 受け入れ条件（初稿。test 名は案）

| AC | 検証する条件 | 内容（合格例 / 不合格例） |
|---|---|---|
| AC1 | N1・S1 | `OnStabled` を gate で止める。`Added` と `SceneState.Stable` は立ち、要求は未完了、`IsReady` は false。gate を開けると要求が戻り、`Ready` の通知が `Added` の後・`OnStabled` の後に 1 回出る。不合格例: `Added` の時点で要求が戻る |
| AC2 | N2・S2 | 同じ名前に対する 3 つの要求（新しい入口 2・旧い入口 1）が同じ参照を受ける。撤去の途中の名前への Add は新しい参照を受け、旧い参照の Ended の完了で新しい参照の Ready が完了しない |
| AC3 | N3 | 要求 A・B が同じ個体に合流。A を取り下げる（締切の前）。A は OCE、B は Ready の参照を受ける。生成は 1 回、取消の掃除は 0 回。A・B の順を入れ替えても同じ（先発・後発に依らない） |
| AC4 | N3 | 共有の祖先: Cell_A と Cell_B が同じ Season を自動生成する。A を取り下げても Season と B は Ready。NA の子に直接 Add して取り下げても、親が求める限り子は続く |
| AC5 | N4 | 唯一の要求を締切の前に取り下げると、取消の掃除で終わる（`Withdrawn`、Ready に達していない）。締切の後に取り下げると、Ready の後に Framework が撤去する（`Withdrawn`、`ReachedReady=true`）。締切の後・Ready の前に新しい Add が来ると、撤去されず新しい要求が Ready を受ける |
| AC6 | N4 | IA の子と祖先として作られた個体に、締切の後に Unload の保留が立つと、その個体の Ready で消費されて撤去される（05-scene §5.7 の既知の不具合の修正） |
| AC7 | N5・N3 | `OnStabled` が投げる個体: 全部の要求が同じ例外を受け、個体は回収される（`Failed`）。NA の子の失敗は親の失敗になる。IA / OnDemand の子の失敗は親に作用しない。Ready に達した祖先は残る |
| AC8 | N6 | §4.10 の互換の表の各行を、旧い入口の呼び手で確かめる（窓の中の Unload で旧い Add が正常に戻る、旧い Unload がロード中の相手で即時に戻る、`afterOnLoadedTask` の失敗で個体が残る、遷移計画は旧い入口の要求だけが起動する、など） |
| AC9 | N7 | 新しい入口の要求を、受理の後・個体の登録の前、登録の後・Ready の前、`OnStabled` の中の 3 時点で Dispose。どれも Ready を報告せず、`DirectorClosed` で終わり、要求は `ObjectDisposedException` |
| AC10 | N8・S3 | ロード中（締切の前・後）の相手への `Remove` が Ended まで戻らない。待ちの token を取り消すと待ち手は OCE、撤去は最後まで進む |
| AC11 | S2・S4 | 待たない Add の生成の失敗が、Director のログに 1 回だけ出て、UniTask の未観測例外を出さない。参照の `Ended` で理由を読める |
| AC12 | S5 | 親の個体を指した Add が、親の撤去の開始の後と Ended の後に拒否される。親の名前の次の世代へは結ばれない。名前だけの Add は今と同じ（現役の親に結ぶか、祖先を作る） |
| AC13 | S6 | `SceneEvent.Instance` が同じ個体の通知で同じ参照。連番は Director の中で単調に増え、同じ名前の次の世代で変わる。既存の span の名前・stage・`osm.scenes` の既存の項目が変わらない |
| AC14 | S7・N6 | SampleGame の Play の既存の経路（OutGame → InGame、Player の ready のログ `Player ready at Cell stream spawn`）が、polling と downcast を消した後も同じに通る。`PlayerScene` の待ちが親の `Ready` の継続だけで書かれ、NA の子の Ready を待たせない |

| AC15 | N8・T18 | 撤去の中で子の実体の解放が例外を投げる。`Remove` はその例外で失敗し、個体の `Ended` は来ず、Removed の通知も出ない（SS-0 の K11 (1) と同じ観測）。不合格例: Removed と報告する |

AC4・AC5・AC6・AC12 の詳細は SS-0 の取り込みで足した（§4.12 の「AC の更新」）。

各不変条件の失敗経路を含む受け入れ条件: N1→AC1・AC9、N2→AC2、N3→AC3・AC4・AC7、N4→AC5・AC6、N5→AC7、N6→AC8、N7→AC9、N8→AC10・AC15。

- ここでは答えない問いと所有する後続スライス:
  - 親の Remove が受理済みの子と子孫の全部を待つ事（C6）、名前だけの Add が閉じている枝に受理された時の対（R2-5）、資源の解放の失敗の報告（R2-6）→ SS-2
  - 遷移の結果の型、表示の引数の移動、重なった遷移 → SS-4
  - companion・Event・距離の発行元の移行、Game の台帳の削除、backend 2 本の統合 → SS-3
  - Director の内部の境界（調停・手順・実体・観測） → SS-5
  - 締切の後でも、Unity のロードの完了の直後に取消の掃除へ入る案（§4.6 の案 δ） → SS-5 の B（個体の手順の段）の入力
- スライス分割の判断: **分割しない。** 契機は「独立した変更理由の混在」（公開の型、要求の取り下げの規則、生成の失敗の回収）だが、3 つは同じ個体の手順の 1 つの不変条件の群（Ready の公開・取り下げ・回収・保留の消費）を書き、片方だけでは「C4 を欠いた入口を完成した契約として出さない」（program §9）に反する。代わりに Phase B の中の順（§4.13）と、途中で止める点を決める。A2 が分割を求めるなら、分ける線は「新しい入口を internal に置いたまま取り下げと回収を先に入れる SS-1a」と「公開と Game の移行の SS-1b」とする
- 判定定義: GO＝AC1〜AC15 の test が判定必須の限定 run で全部 Passed、誤った実装の patch が全部名指しの test で赤、AC14 の Play の経路が通る。NO-GO＝それ以外
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない
- A3 後の例外承認: なし（未凍結）
- 決定記録: なし（未凍結）
- 本文へ転記した実装制約: `SceneState` の 14 値を減らさず並べ替えず、値も足さない。Game → Framework の一方向、asmdef の参照を足さない（新しい型は全部 `OneStarMaker.Runtime` の `SceneSystem` に置く）。`record` と `init` を使わない（`init` は `IsExternalInit` が internal なので他の asmdef から使えない）。新規・編集の `.cs` の先頭に `#nullable enable`。破棄されうる `UnityEngine.Object` は `== null` で判定。Editor の code を Runtime に置かない。test で `Task.Delay` / `Thread.Sleep` を使わない（gate と signal で待つ）。公開 API のログは `ILogger<T>`（`ZLogger*` を公開面に出さない）。観測の span の名前・stage・`osm.scenes` の既存の項目は変えない（足すだけ）。path は `tools/path-budget.json` に従う
- 未決事項（人間の価値判断）: なし。旧い呼び手の副作用を変える 4 行（§4.10 の「変える」）は program の O-2 で owner が採った向きの中にあり、A3 の凍結の時に一覧を明示する

**旧い副作用に頼る test と購読者（A1 で閉じた。2026-12-15）**

- **言明が SS-1 で逆になる test（3 件）。** A3 の凍結の時の一覧はこれを正とし、Phase B で言明を書き直す。
  - `SceneDirectorFailedLoadCleanupTests.AddScene_StabledException_KeepsStableScene_WithoutPending`: `OnStabled` の例外の後に Stable で残る、を言明する（N5 で回収に変わる）。
  - `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval`: 前半（`:308-323`）が同じ言明。後半の保留の繰り返し（旧い `BeginUnload` が即時に戻る）は保つ側なので、そのまま guard にする。
  - `SceneOperationTests.CancelAndMissing_DistinguishTarget`: 末尾（`:290-300`）が「旧い Add の先発の取消で、合流した `BeginAdd` も OCE を受け、個体は `CancelCleanedUp`」を言明する（§4.10 の「変える」行。SS-1 では合流者の需要が残るので、個体は続き、合流者は正常に戻る）。前半（窓の中の Unload で取り消したロード、存在しない名前、対象の無い Unload）は保つ側。
- **読んで「保つ側」と確かめた test:** `SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest`（窓の中の Unload で旧い Add と合流者が正常に戻る）、`SceneDirectorFailedLoadCleanupTests.IncrementalChild_LoadException_CleansChild_KeepsParent`（IA の子の失敗は親に作用しない）、`DistanceBranchClosureTests` の `ReclaimFromEventAsync` の場合（回収の予約と `OnStabled` の例外・取消。C4 でも撤去は 1 回、旧い要求の戻り方は同じ）、`DistanceSceneOperationsTests.FaultedRequest_StillTracksLiveTarget`（偽の backend の単体 test で、Director を通らない）。
- **探し方と限界。** `OneStarMaker/Tests/Scene`・`OneStarMaker/Tests/Streaming`・`SampleGame/Tests/Streaming` の test method を 1 つずつ切り出し、(1) 取消（`Cancel()`）と 2 つ以上の Add、(2) `StabledAction` の例外、(3) IncrementalAlways と Unload / Remove、のどれかを含む物を機械で拾い（7 件）、全部を読んだ。method の本文の 6,000 文字より後と、helper の中の Add は拾えていない。VFX・Play 系の test は、この 3 つの形を含まない事だけを grep で見た。SS-0 §4.3 が試作で見つけた C3 の契約差の 5 件と、C6 の逆の途中状態の 4 件は、SS-1 では旧い Unload と枝の待ちを変えないので対象外（§4.12）。
- **`SceneEventType.Ready` を足した時の購読者。** 本番の購読者（`UpdateSystemHost.cs:113-131`、`VfxSystem.cs:562-575`、`SceneDirectorTerminalEvents.cs:57-60`、`SampleGameUnitPlayProbe.cs:504-516`）と test の購読者（`SceneOperationTests.cs:594-599`、`DistanceSeasonIntegrationTests.cs:572-581`、VFX・Play 系の 5 file）を読んだ。どれも型で絞るか、`default` で例外にしない（`switch` の未知の値は何もしない、`EventName` は `_ => Type:名前`）。DebugStudio（`tools/DebugStudio`）は `SceneEventType` を参照しない。注意点は 1 つ: `Ready` の通知の `State` は `Stable` になるので、型を見ずに `State == Stable` で判断する購読者は、`StateChanged(Stable)`・`Added` に続いて 3 度目の `Stable` を見る。該当する probe（`:514`）は最初の `Stable` で購読を外すので影響しない。今も `Added` が `State == Stable` で 2 度目なので、新しい種類の重複ではない。

## 3. 責務マップ

| file（現在行数〔確認〕） | 責務と変更理由 | 所有者・寿命 | 依存・公開面 | 予想増分 |
|---|---|---|---|---|
| 新規 `SceneSystem/IScenes.cs` | 新しい入口の interface（§4.2） | Director と同じ | 公開。`SceneSystem` の型だけ | +90 |
| 新規 `SceneSystem/ISceneInstance.cs` | 個体の参照の interface、`SceneEnd`・`SceneEndReason` | 個体（世代）ごと | 公開。`ISceneLifetime` を継ぐ | +120 |
| 新規 `SceneSystem/SceneRequest.cs` | 要求の値（await できる、個体を同期で持つ）、`SceneAddOptions`、例外 2 種 | 要求ごと | 公開 | +160 |
| 新規 `SceneSystem/SceneDirector.Instances.cs` | 世代の台帳、生成の需要と取り下げ、回収の予約、Ready・Ended の公開、失敗のログ | Director | internal。調停（program §6 の A）の不変条件の群に属する | +350 |
| `SceneDirector.Loading.cs`（996） | 受理を世代の台帳へ。締切を需要で判定。Ready の時点の処理（保留・予約の消費）を個体の手順へ。旧い要求の後処理（`afterOnLoadedTask`・Hide・遷移計画）を旧い入口の側へ | Director | internal | +80 / −120（要求ごとの後処理と保留の消費を外す） |
| `SceneDirector.Unloading.cs`（641） | 新しい Remove（Ended まで待つ）、保留の印を予約へ | Director | internal | +60 |
| `SceneDirector.FailedLoadCleanup.cs`（354） | Stable の組も、Ready の前の失敗なら回収する | Director | internal | +30 / −20 |
| `SceneDirector.Operations.cs`（196） | `ISceneOperations` を互換の写しに（`Target` は登録された世代だけ） | Director | 公開（既存） | +40 |
| `SceneDirector.cs`（420） | `IScenes` の実装の宣言、`Find`、閉鎖で世代を終える | Director | 公開 | +40 |
| `SceneBase.cs`（419） | `Scenes`・`Self`・`ParentScene` の注入（constructor は変えない。`BindAssets` と同じ internal の bind） | 個体 | protected の公開面 +3 | +40 |
| `SceneEvent.cs`（61） | `Instance` と `SceneEventType.Ready` を足す | — | 公開（足すだけ） | +20 |
| `Diagnostics/*`（snapshot・telemetry） | 連番を足す | — | 観測 | +30 |
| `Streaming/SceneDirectorStreamingBackend.cs`（69） | `IScenes` を受ける constructor を足す（中で Director を要求する。Framework の中の結合で、Game の downcast を消す） | Session | 公開 | +15 |
| SampleGame `InGameSessionScene.cs`（181）、`PlayerScene.cs`（207）、`HpGaugeScene.cs`（53）・`ConfirmDialogScene.cs`（52）、`SessionSeasonController.cs`（667）、`SceneDirectorTerminalEvents.cs` | §4.16 の after へ | Game | — | −40 程度 |
| test（新規 3 class 案: `SceneInstanceContractTests`・`SceneDemandTests`・`SceneLegacyCompatTests`、既存 2 件の言明の書き直し） | AC1〜AC13 | — | — | +1,500 程度 |

- **行数の警報。** `Loading.cs` は既に 996 行で 500 行を超える。SS-1 は世代と需要の台帳を `SceneDirector.Instances.cs` に置き、`Loading.cs` の正味の増分を 0 以下にする。同じ class の partial なので、program §6 の「1 つの不変条件の群を 1 つの持ち主が守る」に反しない（持ち主は Director のまま）。file の割り直しは SS-5 がする。
- **配置の理由。** 新しい型は `SceneSystem` に置く（`Streaming` は `SceneSystem` を参照する向きで、逆は作らない）。`Instances.cs` の台帳は合流・撤去の所有・保留と同じ不変条件の群なので、別の class にしない（PR #285 の I1〜I6 と program §6 の「同じ境界に残す物」）。
- **単体テストの方針。** 新しい中核（需要の数え方、回収の予約、Ready の公開）は、実 Director と `TestableSceneDirector` の合成の木（`SceneDirectorTestBase`）で、gate を使って時点を止めて書く。需要の判定を純粋な関数に切り出して単体で試すかは Phase B の判断に任せない: 切り出さない（台帳と 1 つの不変条件で結ばれていて、切り出すと持ち主が 2 つになる）。

## 4. 実装計画（設計）

### 4.0 program の 2 巡目の外部レビューの論点への答え

| 論点 | 答え | 節 |
|---|---|---|
| 1. 外部 Add の要求数だけでは生成の需要を決められない（R2-1） | 需要の源を外部の要求・親からの需要（NA / IA の子）・子孫からの需要（自動生成の祖先）の 3 つにし、Ready の前だけで数える。木が求める子・祖先を外部の取り下げで止めない。NA の子の失敗は親の失敗、Ready に達した祖先は残す | §4.4、AC3・AC4・AC7 |
| 2. 締切の後に全部の需要が失われた個体（R2-2） | Ready まで進め、Ready の後に Framework が撤去する（回収の予約）。撤去の開始の前に新しい需要が来たら予約を解く。締切の前は即時に取り消し、取消を決めた世代には合流させない | §4.5 の T1〜T5、§4.6、AC5 |
| 3. 親子の Ready の依存の循環 | 親子の順を変えない。親の Ready は NA の子の Ready を前提にし、子は hook の中で親の Ready を待たない（継続で待つ）。停止する形を規則として書く | §4.3 の hook の規則、§4.7 |
| 4. PlayerScene が親の service を待つ実装 | polling を `ParentScene.WhenReady` の継続に替える。Forget で起動する構造は保つ。service の準備・個体の Ready・Game の準備（WorldReady）を分ける | §4.7、§4.16 の UC-g、AC14 |
| 5. 旧 API の合流・取消の維持と変更（R2-3） | 1 つの個体の規則は 1 つにし、入口は要求の戻り方だけを写す。先発の取消を合流者に返すのはやめ（変える）、先発への OCE・窓の中の Unload での正常な戻り・旧い Unload の即時の戻りは保つ | §4.10 |

### 4.1 API の案の比較

3 案を、同じ 4 つの利用例（ダイアログの開閉、待つ Add、Streaming の待たない要求、子の取り下げ）で比べた。

**案 A: 要求の値を返し、それを await すると個体の参照が出る（推奨）**

```csharp
var dialog = await Scenes.Add("ConfirmDialog", ct);    // Ready の個体
await dialog.WhenEnded;                                  // 閉じた

var cell = Scenes.AddChild(season, "Spring_Cell_1_2");   // await しない。cell.Instance は同期で読める
...
await Scenes.Remove(cell.Instance!);                     // Ended まで
```

**案 B: `UniTask<ISceneInstance>` を返すだけ**

```csharp
var dialog = await Scenes.Add("ConfirmDialog", ct);      // 同じ 1 行
var pending = Scenes.Add("Spring_Cell_1_2");             // UniTask。個体は Ready まで分からない
// 待たない呼び手は個体を持てず、ロード中のセルを外す時は名前に戻る。.Forget() を忘れると未観測例外
```

**案 C: 個体の参照を先に返し、操作を参照の上に置く（`season.AddChild("Cell")`、`dialog.Remove()`）**

```csharp
var dialog = Scenes.Add("ConfirmDialog");                // 参照
await dialog.WhenReady;
await dialog.Remove();
// 取り下げ（要求ごと）を参照（個体ごと）に置けない。参照を受け取った観測者（event の購読者）も撤去できる
```

| 観点 | A | B | C |
|---|---|---|---|
| 単純な Add / Remove | 1 行 | 1 行 | 2 行（Ready を待つ行が要る） |
| 待たない要求で個体を持てる（Streaming） | できる（`Instance` が同期） | できない | できる |
| 要求の取り下げと個体の撤去を分ける | 分かれる（token は要求、Remove は個体） | 分かれる | 混ざる（個体の上に要求の操作が載る） |
| 何度でも待てる | できる（要求は class） | UniTask は 1 回だけ | できる |
| 待たない時の未観測例外 | 出さない（Director がログして観測済みにする） | 出る | 出さない |
| 参照を渡された側が撤去の権限を持つか | 持たない（権限は `IScenes`） | 持たない | 持つ（参照に `Remove` がある） |
| 旧い `ISceneOperations` との対応 | `SceneOperation{Request, Target}` を素直に写せる | 写せない（Target が無い） | 写せる |

推奨は **A**。B は単純な場合は同じ 1 行だが、Streaming の利用者（UC6）が個体を持てず、P2・P10 を残す。C は参照に撤去の権限が載り、`SceneEvent` で参照を配る（S6）と、観測者が撤去できてしまう。program の原則「寿命は木が持つ、呼び手は所有権を持たない」とも合わない。

却下した別の軸: 「Add が所有の token を返し、全員が手放すと撤去」（program の案 5）は参照カウントを Game に渡す。「載っていてほしい集合を宣言する」（案 4）は政策を Framework へ移す。どちらも program が退けた理由のまま退ける。

### 4.2 推奨する公開 API（型とメソッド）

型名と細部は A2 で見直してよい。名前の選び方: `SceneInstance` は Addressables の `SceneInstance` と衝突するので interface を `ISceneInstance` にする。`Handle` は `IAssetHandle` と同じく解放の責任を連想させるので使わない。

```csharp
#nullable enable
namespace OneStarMaker.Runtime.SceneSystem
{
    /// Scene System の公開の入口。SceneBase には Scenes として注入される。
    public interface IScenes
    {
        /// 名前で Scene を出す。祖先と NecessaryAlways / IncrementalAlways の子は木の定義から Framework が作る。
        /// 同じ名前の個体が生きていて撤去に進んでいなければ、その個体に合流する。
        /// ct はこの要求の取り下げ。他の要求や木の需要が残っていれば、個体の生成は続く。
        SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null);

        /// 親の個体の下に子を出す。親が撤去を始めた後・終わった後は受理しない（Instance は null、await は拒否の例外）。
        /// identity は parent の直接の子でなければならない（違えば同期の ArgumentException）。
        SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null);

        /// 個体を外し、その Ended まで待つ。ロード中の個体も同じ（締切の前は取消、後は Ready の後に撤去）。
        /// ct は待ちをやめるだけで、撤去は止めない。既に終わっていれば即座にその理由を返す。
        UniTask<SceneEnd> Remove(ISceneInstance scene, CancellationToken ct = default);

        /// 名前の糖衣。その名前の最新の世代（Find と同じ）を外す。無ければ null。
        UniTask<SceneEnd?> Remove(string identity, CancellationToken ct = default);

        /// その名前の最新の世代で、終わっていない物。Add がそのまま合流する相手でもある。無ければ null。
        /// Ready かどうかは返した参照で読む。
        ISceneInstance? Find(string identity);

        /// Director の閉鎖。閉鎖後も取消済みとして読める（ISceneOperations.Closed と同じ値）。
        CancellationToken Closed { get; }

        /// 観測。通知は SceneEvent.Instance を運ぶ。
        Observable<SceneEvent> Events { get; }

        /// 空間政策が読む体積（ISceneVolumeQuery。今は Director の具象からしか届かない）。
        ISceneVolumeQuery Volumes { get; }
    }

    /// Scene の 1 つの個体（世代）。要求の受理の時に作られ、同じ参照は同じ個体を表す。
    /// 所有権・解放の権利・参照カウントを持たない。撤去は IScenes.Remove だけが行う。
    public interface ISceneInstance : ISceneLifetime
    {
        string Identity { get; }

        /// 受理の時に結ばれた親の個体（root と、名前だけの Add で親を新しく作った時の親を含む）。root は null。
        ISceneInstance? Parent { get; }

        /// 観測用の連番（Director の中で単調に増える。永続 ID ではなく、照合には参照を使う）。
        long Sequence { get; }

        /// Ready に達したか（一度立てば変わらない事実）。
        bool HasReachedReady { get; }

        /// 今使えるか: Ready に達していて、撤去が始まっていない。
        bool IsAvailable { get; }

        /// Ready の到達。true = 達した、false = 達せずに終わった。何度でも待て、例外を投げない。
        UniTask<bool> WhenReady { get; }

        /// 終わりの詳細。何度でも待て、例外を投げない。（継いだ Ended は旧い 3 値の写し）
        UniTask<SceneEnd> WhenEnded { get; }

        /// この個体の SceneBase を T として返す。撤去が始まった後・終わった後は null。
        /// 初期化の完了は保証しない: service が揃うのは Ready の後（§4.7）。
        T? As<T>() where T : class;

        /// 要求時解決の loader で読んだ時の記録（今の GetContentLoadRecord を個体へ移した物）。
        ContentLoadRecord? ContentRecord { get; }
    }

    public enum SceneEndReason
    {
        Removed,        // Remove（名前・参照・旧い Unload）で外れた
        ParentRemoved,  // 親の撤去が子として外した
        Withdrawn,      // 生成の需要が全部無くなった（締切の前は取消の掃除、後は Ready の後の撤去）
        Failed,         // Ready の前に個体の手順が例外で失敗し、回収した
        DirectorClosed, // Director の閉鎖（資源の解放ではない）
    }

    public readonly struct SceneEnd
    {
        public SceneEndReason Reason { get; }
        public bool ReachedReady { get; }
        public Exception? Failure { get; }   // Reason == Failed の時の元の例外
    }

    /// 1 回の Add の要求。await すると Ready の個体を返す。何度でも await できる。
    public sealed class SceneRequest
    {
        public string Identity { get; }
        /// 受理で決まった個体。拒否された要求は null（同期で読める）。
        public ISceneInstance? Instance { get; }
        /// 拒否の理由（受理されたら None）。
        public SceneRejectReason Rejection { get; }
        /// Ready → 個体。自分の ct で取り下げた → OperationCanceledException。
        /// Ready に達せず終わった → SceneNotReadyException（End を持つ）。拒否 → SceneRequestRejectedException。
        /// 閉鎖 → ObjectDisposedException（PR #285 と同じ）。
        public UniTask<ISceneInstance>.Awaiter GetAwaiter();
    }

    public enum SceneRejectReason { None, ParentLeaving, ParentEnded, DirectorClosed }

    public sealed class SceneAddOptions
    {
        public SceneContext? Context { get; set; }     // 対象の個体にだけ入る（今と同じ）
        public int Priority { get; set; } = 100;       // 合流した後発の値は使わない（今と同じ）
        public TelemetryLevel TelemetryLevel { get; set; } = TelemetryLevel.Summary;
        public IProgress<SceneLoadProgress>? Progress { get; set; }
    }

    public sealed class SceneNotReadyException : Exception { public SceneEnd End { get; } }
    public sealed class SceneRequestRejectedException : InvalidOperationException { public SceneRejectReason Reason { get; } }
}
```

- **SceneBase への注入。** `protected IScenes Scenes`、`protected ISceneInstance Self`、`protected ISceneInstance? ParentScene` を足す。constructor と `ISceneFactory` は変えず、Director が登録の直後に internal の bind で入れる（`BindAssets` と同じ時点）。test の偽の Director が作る個体は注入されず、読むと `InvalidOperationException`。`SceneController`・`SceneQuery` は互換として残す。
- **表示の引数を新しい入口に持たせない**（C8）。表示が要る呼び手は SS-4 まで旧い入口を使う。新しい入口が遷移計画（`CreateTransitionPlan`）を起動しないのも同じ理由（§4.11）。
- **引数の誤り**（null、存在しない名前、直接の子でない名前）は同期の `ArgumentException`。発行の前の誤りで、要求ではないからである（PR #285 の null と同じ）。

### 4.3 非同期の操作と寿命の契約

**要求と個体の関係**

```text
Scenes.Add(id, ct) ─受理（発行の呼び出しの中で同期に決まる）─▶ SceneRequest
                                                              ├─ Instance: ISceneInstance（世代）
                                                              └─ await: Ready → Instance / 取り下げ → OCE / 未達 → SceneNotReadyException
ISceneInstance の節目:  受理 ─▶ 登録（SceneBase の生成）─▶ 締切（PoNR）─▶ Ready ─▶ 撤去の開始 ─▶ Ended
                         └───────── どこからでも Ended（Withdrawn / Failed / Removed / ParentRemoved / DirectorClosed）へ
```

- **受理は同期。** どの個体に作用するかは発行の呼び出しの中で決まる: (1) 同じ名前の個体が生きていて撤去・取消に進んでいなければ合流する、(2) 撤去・取消に進んでいれば、旧い個体の通過を待つ**新しい世代**を作る（参照は今作る）、(3) 無ければ新しい世代を作る。同じ名前の新しい世代を待っている要求が既にあれば、それに合流する。今の `ISceneLifetime` は組（`ScenePair`）の登録の時に作るが、新しい参照は受理の時に作り、登録の時に組へ結ぶ。
- **Ready の成立点。** 個体の手順の最後の段（`OnStabled`）が例外なく戻った時。祖先・NA・IA の子・対象のどれでも、個体ごとに立つ。`afterOnLoadedTask`・Hide・遷移計画は個体の手順ではなく、旧い要求の後処理である（含めない）。Update の活性化・入力・描画の開始も含めない（program §4.2 のとおり）。
- **今使えるか**は `IsAvailable`（Ready に達していて撤去が始まっていない）。Ready に達した事実（`HasReachedReady`）は Ended の後も残る。名前の query（`Find`、旧い `ISceneQuery`）は「今その名前で生きている世代」を、個体の参照はその個体の節目を答える。
- **Add の await が正常に戻る事は、その個体が Ready に達した事だけを表す**（C2）。戻った後に生きている保証ではない（競合する Remove があれば Ended が続く）。
- **Remove の await が正常に戻る事は、その個体が終わった事を表す**（C3）。正常な終わりの意味（辞書から外れた事か、資源の解放まで終わった事か）は SS-2 が R2-6 で確定する。SS-1 の Ended は今と同じ「辞書から外れた時点」（`Unloading.cs:417-452`）である。
- **待たない呼び手**（C7）。要求を await しなくても、Director は要求の task を観測済みにし、生成の失敗（`Failed`）は個体ごとに 1 回だけ Director のログ（`ILogger<SceneDirector>` を使う。無ければ今と同じ `Debug.LogException`）に出す。待つ呼び手が居ても、ログは個体ごとに 1 回のまま（要求ごとには出さない）。
- **hook の中からの要求の規則。** hook の中から要求を**出す**事は許す（今と同じ）。hook の中で、自分の個体の Ready に依存する完了（自分の子孫の要求、NA の子から見た親の Ready）を **await しない**。hook の中で、自分か祖先の `Remove` を **await しない**（C3 の下では、自分が Ready に達しないと Remove が戻らない）。どれも停止する（P11、SS-0 の K5 (1)〜(3)）。出す事は許すので、閉じたいなら `Remove(...)` を await せずに出す（失敗は Director がログする）。SampleGame の hook の中に Remove を await する所は無い（SS-0 §6.2 の grep）。SS-1 は停止を検出する仕組みを作らない（hook の中の await を Framework が観測する手段が無く、外部の呼び手の正当な待ちと区別できない。検出のために手順へ待ちの台帳を足すのは program の「使い道の無い機構」に当たる）。止まった時の診断は、SS-0 が示したとおり辞書の状態と印・撤去の所有・受理の記録の 3 つで足りるので、`osm.scenes` の行に受理の記録の残数と回収の予約を足す（§4.14）。代わりに 05-scene に規則を書き、AC14 の PlayerScene と §4.16 の UC-g で、正しい書き方（継続で待つ）を示す。

### 4.4 生成の需要（R2-1）

- **生成の需要は、Ready の前の個体にだけ意味がある。** Ready の後の個体は、撤去の権限（Remove・親の撤去・閉鎖）でしか終わらない。Ready の後の取り下げは何も起こさない。
- **需要の源は 3 つ。**
  1. **外部の要求:** その個体を対象にした、まだ決着していない Add（取り下げていない）。新旧の入口のどちらでも 1 つと数える。
  2. **親からの需要:** NA / IA の子は、生成中の親が需要を持つ間、親から求められる。親の生成が取り下げで止まれば、子も需要を失う。
  3. **子孫からの需要:** 自動生成された祖先は、それを必要とする子孫の生成が需要を持つ間、子孫から求められる。共有の祖先（2 つのセルが同じ Season を作る）は、どちらかが需要を持つ間続く。
- **需要が 0 になった時の扱い**は §4.6（締切の前と後で分ける）。需要が 0 になった時点で、その個体の生成を求める物が無い事が決まる。
- **木が求める子・祖先を、外部の取り下げで止めない。** NA の子へ直接 Add して取り下げても、親が求める限り続く。祖先へ直接 Add して取り下げても、子孫が求める限り続く。
- **子の生成の失敗。** NA の子が Ready の前に失敗したら、親の生成も失敗する（親の Ready は NA の子の Ready を前提にする）。回収の範囲は、その親の世代と、その親のために作られて Ready に達していない個体（NA / IA の子、その親だけが求めていた祖先）。IA / OnDemand の子の失敗は親に作用しない（今と同じ）。**Ready に達した祖先は残す**（Ready の後の個体は撤去の権限でしか終わらないから。今も Stable の祖先は残る）。
- **Game の側の API は増やさない。** 需要は Framework の中の数え方で、Game が数えたり手放したりする口は作らない。
- **今の機構との対応。** 今は先発の 1 本の `LinkedCts` が、合流した要求と作った組の全部の取消を兼ねる。SS-1 は世代ごとに取消の source を持ち、需要が 0 になった時だけそれを取り消す。各要求の token はその要求の需要だけを外す。

### 4.5 要求の取消・合流・失敗・競合の振る舞い（新しい入口）

| # | 場合 | 要求の結果 | 個体の結果 |
|---|---|---|---|
| T1 | 唯一の要求が締切の前に取り下げ | OCE | 取消の掃除で終わる（`Withdrawn`、未 Ready） |
| T2 | 唯一の要求が締切の後・Ready の前に取り下げ | OCE | Ready まで進み、Ready の後に Framework が撤去する（`Withdrawn`、Ready 済み）。回収の予約は撤去の開始まで取り消せる（T4） |
| T3 | A・B が合流、A が取り下げ | A は OCE、B は Ready の個体 | 続く。先発か後発かに依らない |
| T4 | T2 の予約の後、Ready の前に新しい Add | 新しい要求は同じ個体の Ready を受ける | 予約を解き、撤去しない |
| T5 | T1 の取消を決めた後に新しい Add | 新しい要求は**新しい世代**に作用する（旧い世代の通過を待つ） | 旧い世代は取消の掃除で終わる。取消を決めた世代には合流させない |
| T6 | Ready の後に取り下げ | 要求は既に正常に戻っている（token は何もしない） | 変わらない |
| T7 | Ready の前に個体の手順が例外 | 全員が `SceneNotReadyException`（`Failed`、`Failure` に元の例外） | 回収（今の 3 相か取消の掃除。状態で選ぶ） |
| T8 | Ready の前に Remove（締切の前） | `SceneNotReadyException`（`Removed`） | 取消の掃除 |
| T9 | Ready の前に Remove（締切の後） | `SceneNotReadyException`（`Removed`） | Ready まで進めてから撤去（今の保留）。Remove の待ちは Ended まで |
| T10 | Ready と同時に Remove が競合（Ready の通知の中で同期に Remove） | 要求は Ready の個体を受ける（Ready は到達の事実） | Ended が続く。`HasReachedReady` は true |
| T11 | 親の撤去がロード中の子を見つけた | `SceneNotReadyException`（`ParentRemoved`） | 締切の前は取消の掃除、後は Ready の後に撤去（今の回収の予約）。親の Remove が子の終わりを待つかは SS-2 |
| T12 | 親を指した Add、親が撤去を始めた後 | `SceneRequestRejectedException`（`ParentLeaving`）、`Instance` は null | 作らない |
| T13 | 名前だけの Add、親が撤去を始めている | **SS-1 では今と同じ:** 閉じ始めた親の下に作られ、内部の状態遷移の失敗で終わる（`SceneNotReadyException`、`Failed`。SS-0 の B3）。**SS-2 の後:** 親が去るまで待ってから次の世代の祖先を作る（SS-0 の P3） | SS-1 では回収。program §4.2 の C11 の「今と同じ」は B3 で誤りと分かった。直すのは C6 の一部として SS-2 |
| T14 | Director の閉鎖（受理の後のどこでも） | `ObjectDisposedException` | `DirectorClosed`。Ready を報告しない |
| T15 | 閉鎖の後の発行 | `Rejection = DirectorClosed`、await は `ObjectDisposedException` | 作らない |
| T16 | Remove の待ちを取り消す | 待ち手は OCE | 撤去は最後まで進む |
| T17 | 既に Ready の個体へ Add | 即座に Ready の個体（同じ参照） | 変わらない |
| T18 | 撤去の中で Unity の unload（実体の解放）が例外 | `Remove` はその例外で失敗する（SS-0 の K11 (1)） | 終わらない（`Unloading` のまま残り `Ended` も来ない。SS-0 の B7）。Removed とは報告しない。終端の理由と同じ名前の再生成の可否は SS-2（R2-6） |

### 4.6 締切の後に需要が全部無くなった個体の終端（R2-2）

比べた案:

| 案 | 内容 | 「誰も求めない個体を載せない」 | 「載ったまま残らない」 | 新しい需要との競合 | 今の手順との差 |
|---|---|---|---|---|---|
| α（推奨） | Ready まで進め、Ready の後に Framework が撤去する。撤去の開始までは予約で、新しい需要が来たら解く | 一時的に載る（締切の後は止められない） | 残らない | 決まっている（T4） | 今の親の回収の予約（`ParentReclaim`）と同じ出口を使う |
| β | 載せたまま残す | 反する | 反する | — | 今の先発の取消の窓の外の挙動 |
| γ | Ready を立てずに、Stable の後で撤去する | 一時的に載る | 残らない | 予約を解く点が曖昧（Ready が無いまま新しい要求が来る） | `OnStabled` を呼ぶかが決まらない |
| δ | Unity のロードの完了の直後（Loaded）で取消の掃除へ入る | 最も短い | 残らない | 決められる | `SceneState` の遷移（Loaded → LoadCanceled）と「締切の後は取り消さない」の意味を変える |

**α を採る。** 締切の後は、既に始まった Unity のロードとその後の hook を途中で切らない、という今の契約（05-scene §5.8）を保ったまま、残らない事を保証できる。β は program の向き（誰も求めない個体を載せない）と矛盾する。δ は資源の点で優れるが、個体の手順の段を足す変更で、SS-5 の B（個体の手順）の入力に送る。
`Withdrawn` で終わった個体の `HasReachedReady` は true になりうる（Ready の通知と `OnStabled` は走る）。Game がこの個体の service を使う事は無い（求めた要求は全部 OCE で終わっている）。
これに合わせ、program §4.2 の「要求の取り下げ」の行の「Ready の前に、その個体を求める要求が 1 つも残らなくなったら、Framework が生成を取り消して回収する」は、「締切の前は取り消し、後は Ready の後に撤去する」と読む。互換の表（§4.10）も同じ規則で書いた。

### 4.7 親子の Ready と service（R2-4、PlayerScene）

- **今の順を変えない。** NA の子の手順（`OnStabled` まで）は、親の `Initialize`・`OnLoaded` より前に終わる（`Loading.cs:781-818`）。親の Ready は NA の子の Ready を前提にする。だから NA の子の hook の中で親の Ready を await すると循環する（R2-4）。順を変えると、親の `OnLoaded` で子の root の物を引く既存の Scene（`InGameSession` が子を前提にする等）を黙って壊すので、変えない。
- **3 つを分ける。**

| 節目 | 誰が決めるか | いつ立つか | 待ち方 |
|---|---|---|---|
| 個体の Ready | Framework | その個体の `OnStabled` の後 | `instance.WhenReady`、Add の await |
| 親が出す service が揃う | 親の Scene の作り（Game） | 親の `OnLoaded`（今の `InGameSession` は `SessionSeasonController` をここで作る）。Framework から見ると親の Ready に含まれる | **親の Ready を待つ**（Framework は service ごとの準備の仕組みを作らない） |
| Game の準備（WorldReady 等） | Game | 季節と源流のセルが揃った時（`SessionSeasonController`） | Game の API（`WaitUntilWorldReady`） |

- **規則。** 子が親の service を使うなら、親の Ready の後に使う。NA の子は、hook の中で親の Ready を待たず、hook から戻った後の**継続**で待つ（子の Ready を妨げない）。`ParentScene.As<T>()` は型を返すだけで、初期化の完了は Ready が表す。
- **PlayerScene の書き方**（§4.16 の UC-g）。今の polling（`UniTask.WaitUntil(() => TryResolveSessionServices() != null)`）は、`await ParentScene!.WhenReady` と `ParentScene.As<IInGameSessionServices>()` に替わる。`OnStabledImpl` から Forget で起動する今の構造は保つ（hook の中で待たない）。
- **反例（これは停止する）:** `OnStabledImpl` の中で `await ParentScene!.WhenReady;` と書く。子の `OnStabled` が戻らないので子は Ready に達せず、親は子の Ready を待ち続ける。AC14 の test に、この形が停止する事（有限の gate の観測で親が Ready に達しない事）を反例として置くかは A2 で決める（停止を確かめる test は「止まったまま」を有限時間で見るだけなので、判定の重さに見合うか）。
- **`As<T>()` は Ready の前でも型を返す**（今の `GetLoadedScene` と同じ。撤去が始まった後だけ null）。NA の子の `InGameUI` は、親の `OnLoaded` より前の自分の `OnStabled` で親の参照を取り、中身は polling の HUD の更新で null を許して読んでいる（`InGameUI.cs:56-73`・`:93-104`）。この使い方は SS-1 で変えない（Ready の前に引いた参照の中身の完全さは保証しない、と書くだけ）。
- **一般の service-ready の仕組みは作らない**（R2-4 のとおり必須にしない）。

### 4.8 Scene の名前と個体の区別

- 名前は定義（`SceneResource`）を指し、時間の上で 1 対多の個体がある。個体は参照の同一性で区別し、`Sequence` は観測のためだけに出す。
- 同じ名前の個体は同時に 1 つだけ辞書にある（C10）。ただし旧い個体の撤去の通過を待つ間は、旧い世代（撤去中）と新しい世代（受理済み・未登録）の 2 つの参照が同時に存在する。`Find` は新しい世代を返す（Add が合流する相手と同じにする）。旧い `GetLoadedScene` は今と同じく撤去中の個体を返さず、未登録の世代も返さない（`SceneBase` が無いから）。
- `AssetOwner.Scene(名前)`、UI、VFX、Update の gate が名前を key にする前提（program §2.6）は変えない。だから同じ名前の新しい世代の登録は、旧い世代の辞書からの除去を待つ（今と同じ）。

### 4.9 親の個体に束縛した子の操作

- `AddChild(parent, id)` は、`id` が `parent.Identity` の直接の子である事を同期で確かめる（違えば `ArgumentException`）。孫は中間の個体を親にして出す。
- **SS-1 が保証する事:** 受理の時に親が撤去・取消に進んでいれば拒否する（`ParentLeaving`）。終わっていれば拒否する（`ParentEnded`）。受理の後、子の登録の前に親が撤去を始めたら、子を作らずに終わる（`SceneNotReadyException`、`ParentRemoved`）。登録の後は今の回収の予約で外す。親の名前で引き直さないので、同じ名前の次の世代の親へは届かない。今の `FindAdmittingParent` / `ThrowIfAdmittingParentLeft`（`Loading.cs:160-201`）の組の照合を、呼び手が渡した親の参照で行う形である。
- **SS-1 が保証しない事（SS-2）:** 親の `Remove` の戻りが、受理済みの子の要求と子孫の個体の全部を待つ事（C6）。SS-1 では親の `Remove` は親の個体の Ended で戻り、ロード中の子が回収の予約のまま残りうる（今と同じ）。05-scene にはこの事を「未成立」と書く（program §9 の止める gate）。
- **受理の記録は先発が終わるまで Director が持つ**（SS-0 §6.4。SS-2 の drain の数え先になる）。SS-1 の要求の値がこれを持つ。記録するのは直接の親だけでなく、名前だけの Add が解決した**祖先の個体の列**（SS-0 の P2）。SS-1 は列を生成の需要（§4.4 の子孫からの需要）の伝わり先に使い、列の中の個体が閉じ始めた時に要求を終わらせる規則（C6）は SS-2 が全部の経路に入れる。
- **名前ごとの先発は 1 つ（最新の世代）に保つ。** SS-0 §6.4 は、親を指す Add と名前だけの Add が同じ名前で別の世代に同時に飛ぶ場合を SS-1 に問う。親を指す Add は、閉じ始めた親を拒むので、受理されるのは現役の親の下だけである。名前だけの Add も現役の親に結ぶ。だから受理された 2 つは同じ世代に合流し、別の世代の同時は起きない（親が閉じ始めた後の名前だけの Add は、SS-1 では T13 で失敗し、SS-2 で親が去った後の次の世代になる）。
- **名前だけの Add**（`Add("Spring_Cell_0_0")`）は糖衣のまま（C11）: 現役の親が居ればその個体に結ぶ。居なければ祖先を作る。親が閉じ始めている時は、SS-1 では T13（失敗）、SS-2 の後は次の世代の祖先を作る要求になる。NecessaryAlways の子の名前で出しても同じで、閉じた親の次の世代の親ごと作る（SS-0 の K6）。05-scene の契約の文にこの事を書く。

### 4.10 新旧の入口の互換と移行（R2-3）

**1 つの個体が持つ規則は 1 つ**で、入口は要求の戻り方だけを変える（program §4.2）。SS-1 は要求ごとに完了の source を持ち、個体の結果を入口ごとの戻り方へ写す。今の「先発の完了を合流者が共有する」構造（`AddFlight.Completion`）は、個体の結果（世代の Ready・Ended）と要求の結果に分ける。

| 旧い入口の振る舞い | 扱い | 理由 |
|---|---|---|
| 旧い Add の正常な戻りの時点（Stable の後、`afterOnLoadedTask`・Hide・保留の撤去・遷移計画の後） | **保つ。** 旧い要求は個体の Ready の後に後処理を行い、保留で撤去が始まったらその Ended まで待ってから戻る | 戻る時点に頼る呼び手（`SessionSeasonController` の捕捉）がある |
| 窓の中の Unload で撤去されたロードで、旧い Add（先発・合流者）が正常に戻る | **保つ** | `UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest` が言明している。新しい入口は同じ場合に `SceneNotReadyException(Removed)` |
| 旧い Unload（`UnloadScene`・`BeginUnload`）がロード中の相手で即時に戻る（窓の中は取消を頼んで、外は保留を立てて） | **保つ。** C3 は新しい入口の `Remove` だけに入れる | Streaming の政策が待たない前提（G-6）と telemetry の stage（`CancelRequested`・`Deferred`）。SS-0 は試作で旧い Unload にも C3 を入れ、`await deferred.Request` の後でロードの gate を開ける既存の test 5 件が自分の待ちで止まった（SS-0 §4.3 の「契約差（C3）」）。SS-1 は旧い Unload を変えないので、この 5 件は C3 では落ちない。言明の書き直しは、距離の発行元を新しい入口へ移す SS-3 と、木を閉じる SS-2 で行う |
| 先発の取消（窓の中）で先発に OCE が返る | **保つ** | — |
| 受理の後に親が撤去され、取消を見ない PreLoad の後で旧い Add が `InvalidOperationException`（"Parent scene is no longer managed"）で失敗する（SS-0 の B2） | **保つ**（旧い入口の例外の型）。新しい入口は `SceneNotReadyException(ParentRemoved)` | 旧い入口は例外の型を保つ（N6）。理由を区別するのは新しい入口の役目（SS-0 §6.3） |
| 先発の取消で合流者にも OCE が返る | **変える。** 旧い合流者は個体の結果に従う（個体が Ready なら正常に戻る） | 個体は続く（新しい規則）のに OCE を返すと、合流者は「載らなかった」と誤読する。合流者は自分で取り消していない。program §4.2 で未決定とした行（R2-3）をここで決める |
| 先発の取消で個体が止まる | **変える**（他の要求・木の需要が残れば続く） | O-2 で採った向き（N3） |
| `OnStabled` の例外の後に個体が Stable のまま残る | **変える**（回収する。要求は今と同じ例外） | O-2・C4（N5）。test 2 件の言明を書き直す |
| 保留の消費が「その組を対象にした Add」に依る | **変える**（個体の Ready で消費。IA の子と祖先の既知の不具合を閉じる） | O-2（N4）。§4.12 で SS-2 から SS-1 へ移す |
| `afterOnLoadedTask` の例外で要求は失敗、個体は残る | **保つ**（要求ごとの後処理は個体を終わらせない。C4） | — |
| 遷移計画（`CreateTransitionPlan`）を Add が起動する | **保つ（旧い入口だけ）。** 個体ごとに 1 回、その個体を対象にした旧い要求があれば Ready の後に解釈する。新しい入口は起動しない | §4.11 |
| `BeginAdd` の `Target` は登録された個体だけ、未成立なら null | **保つ。** 受理で作った世代でも、登録の前に終われば null を返す | `DistanceSceneOperations` の数え方 |
| `ISceneLifetime.Ended` の 3 値 | **保つ。** `ISceneInstance` が継ぎ、`SceneEndReason` から写す（Removed・ParentRemoved・Ready の後の Withdrawn → `Removed`、締切の前の Withdrawn・Failed の取消の掃除 → `CancelCleanedUp`、Failed の 3 相 → `Removed`、閉鎖 → `DirectorClosed`。写しは掃除の経路で決める） | — |
| `SceneEvent` の既存の型と時点（`Added` は Stable の時点） | **保つ。** `Ready` は新しい値として足す | UpdateSystem の gate、VFX、probe |

**移行の方針**

1. SS-1 で新しい入口を公開し、旧い入口は同じ本体の上の互換として残す（program §10 の 1）。旧い member に「新しいコードは `IScenes` を使う」と XML コメントを足すが、`[Obsolete]` は付けない（test と Game の呼び手が数百あり、警告の量で他の警告を埋めるため。最後の扱いは SS-3 の後に決める。program §10 の 4）。
2. SS-1 で Game が移すのは §3 の 4 か所だけ（downcast、PlayerScene の polling、ダイアログの開閉、`AddAndCaptureStableAsync`）。発行元の移行（距離・companion・Event・源流）は SS-3。
3. 1 つの発行元を移すたびに、その発行元が使っていた Game の待ちを外す（program §10 の 2）。SS-1 で `AddAndCaptureStableAsync` を新しい入口に移すと、そこが登録していた `BindCapturedInstance` の観測は残す（台帳の撤去は SS-3。2 つの追跡を同じ個体に重ねたままの期間は SS-3 まで。重ねても観測するだけなので、個体の規則は変わらない）。
4. 変える 4 行に頼る呼び手と test は、A3 の凍結の時に一覧を明示し（§2 の未確認を閉じる）、言明を書き直す。

### 4.11 遷移計画の起動と保留の消費（program の SS-1 の依存の判定）

program §9 の SS-1 は「(a) 新しい入口の手順から外し、旧い wrapper の中だけに残す」と「(b) SS-4 のうち計画の起動の分離を先に行う」を比べよと言う。基準は「新しい入口に、Ready の後に同じ Add が個体を外す経路が残らない事」。

- **遷移計画は (a)。** 本番の override は 0（test 2 つ）なので、(b) で SS-4 の一部を先に行っても利用者が居ない。(a) なら新しい入口の要求は Ready で戻り、計画を起動しない。旧い要求は今と同じく計画を待つ。
- **保留の消費は (a) でも (b) でもなく、個体の手順へ移す。** 保留（Unload が締切の後のロード中の相手に立てる印）を「要求した Add」が消費する限り、新しい入口の Add が「Ready の後に同じ Add が個体を外す」経路を持つか、誰も消費しない保留が残る。個体の Ready の直後に個体の手順が消費すれば、外すのは Remove の効果であって Add の効果ではない。これは program が SS-2 に置いた変更（「保留の消費の場所」）だが、C3（Remove は Ended まで待つ）と N4 を SS-1 で成り立たせるのに要るので、SS-1 へ移す（§4.12）。

### 4.12 SS-0 に依らない判断と、SS-0 の結果の取り込み

**SS-0 に依らない判断（初稿のまま）:** §4.1 の案 A、§4.2 の型の構成（名前は A2 で変えてよい）、Ready の成立点（§4.3）、需要の 3 つの源（§4.4）、締切の後の案 α（§4.6）、親子の Ready の 3 つの区別と PlayerScene（§4.7）、§4.10 の互換の表の枠、遷移計画の (a)、event・telemetry の追加（§4.14）。

**SS-0 の結果の取り込み**（PR #294、head `7a9fc1e1`。Unity 6000.6.9f1 で 8 run、同じ head の 2 回で結果が一致、強制停止 0）

| 初稿で SS-0 に依るとした判断 | SS-0 の答え | 取り込んだ結果 |
|---|---|---|
| 受理は発行の呼び出しの中で同期に決まり、参照を同期で返す | 成立。閉じ始めた親を指す Add は発行の呼び出しの中で同期に拒めた。旧い世代へも、同じ名前の次の世代へも届かなかった（K1・K2 の 5 時点） | **確定。** S2・AC2 のまま |
| `AddChild` の拒否の 2 理由 | 成立。3 階層でも、孫の受理は親の閉鎖の後に決着した（K3） | **確定。** 受理の記録は先発が終わるまで持ち、祖先の列を記録する（§4.9 に追記）。名前ごとの先発は 1 つ（§4.9） |
| hook の中の要求の規則と、PlayerScene の継続の形 | NA の子の `OnStabled` が親の Stable を待つと、試作に関係なく止まる（K5 (1)。R2-4 のとおり）。hook の中で自分か祖先の Remove を await すると、C3 の下で止まる（K5 (2)(3)）。どれも、状態・所有・受理の記録で止まった所を示せ、待ちを解けば収束した | **確定し、規則を広げた。** Remove の await も禁じる（§4.3）。検出の口は作らず、`osm.scenes` に受理の記録と予約を足す（§4.14） |
| Remove の待ちの取消で撤去が最後まで進む | 成立（K10） | **確定。** T16・AC10 のまま |
| `SceneEndReason` の値 | 実体の解放の失敗は `Ended` を出さない残留になる（B7・K11 (1)）。閉鎖は `DirectorClosed` で区別できた（K11 (2)） | **SS-1 の値は変えない。** 解放の失敗の時の `Remove` の振る舞いを T18 に書いた。終端の値は SS-2 が R2-6 で足す（値を足しても壊れないよう、05-scene に「switch に default を書く」を書く） |
| 個体の手順（B）を先に切り出す必要 | 不要。C6・C11 は調停（A）の中の規則の追加で書けた（§6.1・§6.7） | **確定。** program の SS-5 を前へ動かさない |
| 保留の消費を SS-1 へ移す提案（§4.11） | 同じ結論。自分を対象にした Add を持たない個体（IA の子、NA の子、祖先）の保留は消費されず、C3 を入れるとこの 3 種への直接の Remove が戻らない（K12） | **確定。** AC6 を K12 の 3 種に広げる（下） |

**SS-0 が見つけた、初稿に無かった事**

| 見つけた事 | SS-1 での扱い |
|---|---|
| program の C11 の「名前だけの Add は、親が閉じ始めている時は次の世代を作る（今と同じ）」は誤り。今は閉じ始めた親の下に子を作り、内部の状態遷移の失敗で終わる（B3） | 初稿の T13 を直した。SS-1 では今と同じく失敗（新しい入口では `Failed`）。直すのは C6 の一部として SS-2（SS-0 の P3）。program §4.2 の C11 の文言は SS-2 の A1 で直す（この担当は program の本文の契約の向きを変えない） |
| 先発の取消は、祖先を求める子の明示の要求が残っていても木を止め、その要求は個体なしで**正常に**戻る（B5）。合流者の token は今の code で使われていない（K7） | §4.4 の需要の数え方で直す（N3）。AC4 に B5 の場合（NA の子への明示の Add と、親の先発の取消）を足す |
| 締切の後の取り下げは無視され、個体は残る（B6） | 初稿の T2（案 α）で直す。AC5 の不合格例に B6 を書く |
| NA の子の名前の Add も、閉じた親の次の世代の親ごと作る（K6） | §4.9 に追記。05-scene に書く |
| SS-0 は試作で旧い Unload にも C3 を入れたので、既存の test 5 件が「契約差（C3）」で落ちた | SS-1 は旧い Unload を変えない（§4.10）。5 件は SS-1 では落ちない見込み。言明の書き直しは SS-2・SS-3。判定 C の限定 run に 5 件を guard として入れる |
| 枝の 4 段の待ちを親の Remove 1 回にした時、途中の状態（セルを止めたまま親が先に外れる）を言明する test 4 件が「不成立」（C6 の逆） | SS-2 の入力（SS-0 §6.6 のとおり）。SS-1 は枝の待ちを変えない |

**AC の更新（SS-0 による）**

- AC4: B5 の場合（P の先発と、P の NA の子への明示の Add が合流し、P の先発だけが取り下げる）を足す。合格例: 子の明示の要求が P を求めるので、P と子は Ready に達し、明示の要求は Ready の個体を受ける。不合格例: B5 の今の結果（両方が止まり、明示の要求が個体なしで正常に戻る）。
- AC6: K12 の 3 種（IA の子、NA の子、祖先として作られた親）に、締切の後に直接 `Remove` する。3 種とも Ready で保留が消費されて `Ended` が来て、`Remove` が戻る。不合格例: K12 の今の結果（Stable で残り `Ended` が来ない）。
- AC12: T13 の SS-1 の結果（閉じ始めた親の下の名前だけの Add は `Failed` で終わり、親を作り直さない）を、合格例として明示する（SS-2 で変わる事を test の comment に書く）。
- 新しい AC15（T18）: 撤去の中の実体の解放の例外で、`Remove` が例外で失敗し、`Ended` を Removed と報告しない。

**program の順序の変更の提案**

1. **保留の消費の場所（個体の Ready で消費）を SS-2 から SS-1 へ移す。** 根拠は §4.11（C3 と N4 を SS-1 で成り立たせるのに要る）。提供する機能・保証・優先順位は変わらない（既知の不具合の修正が早く来るだけ）ので、この担当が決め、program §9 を同じ変更で直す。
2. **遷移計画の起動の分離（SS-4 の一部）は先に行わない。** (a) で足りる（§4.11）。program の表の依存は変えない。
3. SS-5 の B（個体の手順）を前へ動かさない。SS-0 が不要と示した（§6.1・§6.7）。

### 4.13 実装の順と止める点（Phase B の入力。凍結で固める）

1. 新しい型（`IScenes`・`ISceneInstance`・`SceneRequest` 他）を internal で置き、世代の台帳を `ScenePair.Lifetime` に結ぶ（振る舞いは変えない）。既存の test が全部通る事を T1 で確かめる。
2. Ready の公開（N1）と `SceneEventType.Ready`。
3. 生成の需要と取り下げ（N3・N4、§4.4〜§4.6）、保留の消費を個体の Ready へ（§4.11）。
4. 生成の失敗の回収（N5）。test 2 件の言明の書き直し。
5. 旧い入口を要求ごとの写しに（N6、§4.10）。
6. 公開（`IScenes` を public、SceneBase の注入、`SceneEvent.Instance`、telemetry の連番）。
7. SampleGame の 4 か所の移行（S7）。

1〜5 のどこかで凍結した条件が書けないと分かったら、Phase A へ戻す（公開の前なので、公開の型は作り直せる）。

### 4.14 SceneEvent と Telemetry における個体の識別

- `SceneEvent` に `ISceneInstance? Instance` を足す（既存の public constructor は残し、Instance は null。Director は新しい constructor で必ず入れる）。名前（`SceneIdentify`）は今のまま。
- `SceneEventType.Ready` を足す。`OnStabled` の後、個体ごとに 1 回。`Added` の位置と意味は変えない（UpdateSystem の gate は `Added` で活性化を解く。動かすと Update の開始が遅れる）。
- telemetry: `SceneLoad`・`SceneUnload`・`ScenePhase` の payload に個体の連番（項目名の案 `instanceSeq`）を足す。span の名前・stage の文字列・`targetIdentity` は変えない。`osm.scenes`（`CaptureDebugSnapshot`）の行に、連番と、停止の診断に要る 2 つ（その個体を祖先の列に持つ受理済みの要求の数、回収の予約の有無）を足す（SS-0 §6.6 の「3 つの写し」）。DebugStudio は未知の項目を読み飛ばすか（`RunComparison` の比較が項目の追加で壊れないか）を Phase B の前に確かめる（§5 の未確認）。
- 連番は Director の中で受理の順に 1 から振る。永続 ID ではない（run ごとに変わり、比較の key にしない）。

### 4.15 SceneDirector の既存の不変条件との対応

| PR #285 の不変条件 | SS-1 での扱い |
|---|---|
| I1 旧個体の要求を別の個体の終了で閉じない | 保つ。世代を受理の時に作り、要求と結ぶので強くなる（N2） |
| I2 生きた対象・実行中の要求が残る間に旧枝の終了を成功させない | 保つ（Game の待ちは SS-3 まで残る）。新しい Remove が Ended まで待つので、親 1 回の待ちに近づく（C6 は SS-2） |
| I3 同一個体への通常処理で従来の戻り・例外・合流を守る。親子のロード順を変えない | §4.10 の「変える」4 行を除いて保つ。親子の順は変えない（§4.7） |
| I4 片付いた距離往復の個体と要求を手放す | 保つ。世代の台帳は Ended で要素を外す（AC5 の往復の残数 0 の型の test を新しい入口にも置く） |
| I5 閉鎖の後に生成・登録・切替成功を許さない | 保つ（N7、T14・T15） |
| I6 親が回収する子から漏れた要求が旧枝を復活させない | 保つ。`AddChild` の拒否で強くなる。木の全部の経路は SS-2 |

### 4.16 主要なユースケースの before / after

After の名前は §4.2 の案である。「SS-1」と書いた所は SS-1 で実現する。「SS-2」「SS-3」「SS-4」と書いた所は、その後続で実現する形で、SS-1 では書けない。

**UC-a 単純な Scene の追加と撤去**（SS-1）

```csharp
// Before
await SceneController.AddScene("Result", null, ct);
// 戻っても Result が今あるとは限らない。名前で照合し直す
await SceneController.UnloadScene("Result");
// ロード中なら保留して即時に戻る

// After
var result = await Scenes.Add("Result", ct);     // Ready の個体
...
await Scenes.Remove(result);                      // 終わってから戻る（理由を返す）
```

**UC-b ダイアログを開いて閉じるまで待つ**（SS-1）

```csharp
// Before（HpGaugeScene.cs:50、ConfirmDialogScene.cs:49）
SceneController.AddScene("ConfirmDialog", null, CancellationToken.None).Forget();   // 開いた側は閉じた事を知らない
// ダイアログの側
SceneController.UnloadScene(SceneResource.Identity).Forget();

// After: 開く側
var dialog = await Scenes.AddChild(Self, "ConfirmDialog", ct);   // HpGauge の直接の子
var end = await dialog.WhenEnded;                                 // 閉じた。理由も読める
if (end.Reason == SceneEndReason.ParentRemoved) { /* 開いた画面ごと閉じられた */ }

// After: ダイアログの側（自分を閉じる）
Scenes.Remove(Self).Forget();      // hook の外（ボタンの callback）から。待たないなら Forget でよい（失敗は Director がログする）
```

**UC-c Title / Home / InGame の切替**（SS-1 では変えない。SS-4 の形は参考）

```csharp
// Before = SS-1 の after（SceneFlow.cs。表示と履歴は旧い入口のまま）
await sceneController.SwitchScene("OutGameScene", "InGameSession", ct);
var session = Scenes.Find("InGameSession");      // SS-1 で足せる事: 切替の後の個体を参照で持てる

// SS-4 の形（SS-1 では書けない。遷移の層の API は SS-4 が決める）
var result = await Transitions.Switch(from: outGame, to: "InGameSession", ct);
// result.Next（新しい個体の Ready）、result.PreviousEnded、result.DisplayClosed、result.HistoryCommitted を区別する
```

**UC-d 子 Scene の動的な追加**（SS-1）

```csharp
// Before（SessionCellCompanionLoadDriver.cs:198-218 の要点）
if (!_sceneQuery.IsSceneStable(parentIdentity)) return;
await _sceneController.AddScene(childIdentity, null, ct, loadingDisplay: LoadingDisplayType.None);
var currentParent = _sceneQuery.GetLoadedScene(parentIdentity);   // 親が入れ替わっていないかを名前で照合し直す
if (currentParent != parentToken || !_sceneQuery.IsSceneStable(parentIdentity)) await _sceneController.UnloadScene(childIdentity);

// After（発行元の移行そのものは SS-3。SS-1 で型は使える）
var companion = Scenes.AddChild(cell, childIdentity, ct);   // cell は親の個体。閉じ始めていれば Instance == null
if (companion.Instance == null) return;                        // 拒否（ParentLeaving / ParentEnded）
await companion;                                               // 親が先に外れたら SceneNotReadyException(ParentRemoved)
```

**UC-e 距離 Streaming による継続的な要求**（政策は変えない。backend の組み立ては SS-1、発行元の移行は SS-3）

```csharp
// 政策（WorldStreamingController）は今と同じ: 要求を待たず、毎 Tick IsLoaded で照合し直す（G-6）
Backend.RequestAdd(cellId, priority).Forget();      // 実際は観測の継続で 1 回 await して例外を観測する（今と同じ）
if (!Backend.IsLoaded(cellId)) { /* 次の Tick で照合し直す */ }

// Before（InGameSessionScene.cs:125-143）
if (SceneController is not SceneDirector sceneDirector) throw new InvalidOperationException(...);
var backend = new SceneDirectorStreamingBackend(sceneDirector);

// After（SS-1）: downcast が Game から消える
var backend = new SceneDirectorStreamingBackend(Scenes);

// SS-3 の形: backend は季節の個体の下に子を出す（親を指す要求）。距離の Remove は個体を指す
// RequestAdd(cellId) => Scenes.AddChild(_season, cellId, ct, new SceneAddOptions { Priority = priority })
// IsLoaded(cellId)  => Scenes.Find(cellId) is { IsAvailable: true } found && found.Parent == _season
```

**UC-f 季節の部分木の撤去と再生成**

```csharp
// Before（SessionSeasonController.cs:317-363）: 4 段の待ちと約 970 行の Game の台帳
await UnloadCapturedAsync(oldSeason, waitCts.Token);
await _registry.WaitAllIncomplete(waitCts.Token);
await _tracker.WaitAllLive(waitCts.Token);
if (_distance != null) await _distance.WaitDrainedAsync(waitCts.Token);

// SS-1 で変わる事: 季節の確立の Stable の polling が消える
_activeSeason = await Scenes.Add(seasonIdentity, ct);          // AddAndCaptureStableAsync の WaitUntil が不要
var origin = await Scenes.AddChild(_activeSeason, originIdentity, ct);
// 撤去の側は、親の Remove が子を待たない（C6 が未成立）ので、SS-1 では 4 段の待ちを残す

// SS-2・SS-3 の形
_majorEventDriver?.Stop(); _streamingDriver?.Dispose(); _companionDriver?.Dispose();   // 政策を止めるのは Game の判断
await Scenes.Remove(_activeSeason, ct);   // 閉じ始めた時点で、この季節を指した Add は拒まれる。中が全部終わってから戻る（SS-2）
_activeSeason = await Scenes.Add(nextSeasonIdentity, ct);
```

**UC-g Scene の service の取得**（SS-1）

```csharp
// Before（PlayerScene.cs:80-87・147-170・196-205）
protected override UniTask OnStabledImpl()
{
    _bootstrapCts = new CancellationTokenSource();
    BootstrapAsync(_bootstrapCts.Token).Forget();      // 親の OnLoaded より先に走りうるので、hook の中で待たない
    return UniTask.CompletedTask;
}
private async UniTaskVoid BootstrapAsync(CancellationToken ct)
{
    await UniTask.WaitUntil(() => (_sessionServices = TryResolveSessionServices()) != null, cancellationToken: ct);  // polling
    await _sessionServices.WaitUntilWorldReady(ct);
    ...
}
private IInGameSessionServices? TryResolveSessionServices()
    => SceneQuery.GetLoadedScene(SceneResource.Parent!.Identity) as IInGameSessionServices;

// After: hook の外の継続で、親の Ready を待つ（子の Ready を妨げない）
private async UniTaskVoid BootstrapAsync(CancellationToken ct)
{
    var parent = ParentScene!;                                           // 受理の時に結ばれた InGameSession の個体
    if (!await parent.WhenReady.AttachExternalCancellation(ct)) return;  // 親が Ready に達せず終わった
    _sessionServices = parent.As<IInGameSessionServices>();              // 撤去が始まっていれば null
    if (_sessionServices == null || _flyer == null) return;
    await _sessionServices.WaitUntilWorldReady(ct);                      // Game の準備は Game の API
    ...
}

// OnDemand の子（Result 等）は、親が Ready の後に受理されるので、hook の中で As<T>() を引いてよい
var services = ParentScene!.As<IInGameSessionServices>()
    ?? throw new InvalidOperationException("InGameSession が撤去中です。");
```

**UC-h 取消と失敗の処理**（SS-1）

```csharp
using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
var request = Scenes.Add("HeavyStage", cts.Token);
ui.OnCancelButton += cts.Cancel;            // 自分の要求だけを取り下げる。他の要求が残れば生成は続く
try
{
    var stage = await request;
}
catch (OperationCanceledException) when (cts.IsCancellationRequested)
{
    // 自分で取り下げた
}
catch (SceneNotReadyException ex)
{
    switch (ex.End.Reason)
    {
        case SceneEndReason.Failed: logger.LogError(ex.End.Failure, "Stage load failed"); break;   // 個体は回収済み
        case SceneEndReason.Removed: case SceneEndReason.ParentRemoved: break;                     // 他の誰かが外した
    }
}
catch (SceneRequestRejectedException) { /* 親が閉じ始めていた */ }
```

**UC-i 将来の新旧 Scene 共存型の遷移**（SS-4。SS-1 は継ぎ目だけ）

```csharp
// SS-4 で test の中の手順として書く形（製品には入れない。異なる identity の共存だけ）
var next = await Scenes.Add("StageB", ct);   // 旧い StageA を残したまま、新しい個体が Ready になる
try
{
    await display.CrossFade(from: current, to: next);      // 演出は遷移の層の持ち物（SS-4）
}
finally
{
    await Scenes.Remove(current);                           // 旧い個体を外す。Ended まで
}
// 新しい Add が失敗したら current は残る（SceneNotReadyException で finally の前に抜ける）
```

SS-1 がこの手順のために残す継ぎ目は 2 つ: 「新しい個体の Ready を待ってから旧い個体を外す」が公開の契約（Add の await と Remove の await）だけで書ける事、表示が寿命の手順に入らない事（新しい入口に表示の引数が無い）。

## 5. テストとレビュー計画

- 単体テスト: §3 の方針。新しい test は `OneStarMaker.Tests` の `Scene` の folder に置く（`SceneDirectorTestBase` を継ぐ）。gate と `UniTaskCompletionSource` で時点を止め、`Task.Delay` を使わない。
- 差し戻し中の起点 `-Filter`（案）: `OneStarMaker.Tests.SceneSystem`（Scene の folder の test 全部）、`OneStarMaker.Tests.Streaming`、`SampleGame.Tests.Streaming`、VFX の `VfxSystemSceneDirectorTests`、`UpdateSystem` の Scene の event の購読の test。正確な namespace は A3 で `-Filter` の書式に合わせて固定する（このクラウド環境では filter を流して確かめられない）。
- 判定必須テスト（GO 候補 head）: AC1〜AC13・AC15 の新しい test、SS-0 §4.3 で C3 の契約差になった既存の 5 件（旧い Unload を変えない事の guard）、§2 の書き直す test 2 件、PR #285 の必須表の 40 件のうち §4.10 の「保つ」行を言明する物（guard として残す）。表は A3 で test の完全名で固める。
- 誤った実装の patch（初稿。言明と名指しの test は A3 で固める）:

| patch | 受け入れ条件 | 言明 |
|---|---|---|
| Q1 | AC1 | Ready を `Added` の時点（`OnStabled` の前）で立てる |
| Q2 | AC2 | 撤去中の名前への Add に、旧い世代の参照を返す |
| Q3 | AC2 | 合流者に別の参照を返す |
| Q4 | AC2 | 旧い世代の Ended で新しい世代の WhenReady を解く |
| Q5 | AC3 | 1 人の取り下げで、他の要求が残る個体を取り消す（先発の token を世代の取消にする今の形） |
| Q6 | AC4 | NA の子への外部の取り下げで、親が求める子を取り消す |
| Q7 | AC4 | 共有の祖先を、需要の 1 つの取り下げで取り消す |
| Q8 | AC5 | 全員が締切の後に取り下げた個体を載せたままにする |
| Q9 | AC5 | 回収の予約を、新しい Add が来ても解かない |
| Q10 | AC6 | 保留の消費を、要求の Add の中だけに置く（IA の子と祖先で消費されない） |
| Q11 | AC7 | `OnStabled` の例外の後に個体を残す（今の形） |
| Q12 | AC7 | IA の子の失敗で親を失敗にする |
| Q13 | AC8 | 窓の中の Unload で撤去されたロードで、旧い Add に OCE を返す |
| Q14 | AC8 | 旧い Unload を Ended まで待たせる |
| Q15 | AC9 | 閉鎖を、Ready の公開の前に確かめない |
| Q16 | AC10 | ロード中の相手への Remove を、保留を立てた時点で戻す |
| Q17 | AC11 | 待たない要求の失敗を要求ごとにログする（同じ個体で 2 回） |
| Q18 | AC12 | 親を指した Add で、親を名前で引き直す（次の世代へ届く） |
| Q19 | AC13 | 同じ名前の次の世代に同じ連番を振る |
| Q20 | AC15 | 解放の例外の後に個体を辞書から外し、Removed と報告する |
| Q21 | AC10・§4.10 | C3 を旧い Unload にも入れる（SS-0 の試作の形。guard の 5 件が止まる） |

- 全回帰ゲートの適用除外: なし（実装変更を伴う。最終の head で 1 回）
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す
- 統合・Unity テスト: AC14 は SampleGame の Play の既存の経路で見る（OutGame → InGame の切替、`Player ready at Cell stream spawn` のログ）。既存の Play の検証の scenario（`tools/Harness/README.md` の「実機の検証の scenario」）に case を足すかは A3 で決める
- 操作・実行時・目視条件の検証経路: AC14 だけ。担当は判定 C の実行担当（Unity のある環境）。初期状態は Title。操作は既存の Play の経路（Home → InGame）。観測はログの文言と、`PlayerScene` の待ちが polling でない事（code を読む）。目視は要らない
- 未知の操作経路の疎通結果: 未確認。初回確認は Phase C（このクラウド環境に Unity が無い）。不成立なら、AC14 を EditMode の SampleGame の test（`SessionSeasonControllerTests` の組み立て）で PlayerScene の待ちを確かめる形に分ける
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし（test の XML で判定する）
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`（このクラウド環境には `pwsh` が無いので、この初稿では流していない。PR の CI の offline-checks が流す）
- A0/A1 主担当・モデル・ベンダー: Claude Code のクラウドの session（Anthropic の Claude）
- 独立レビュー・証拠の監査の担当: 未定（A2 で決める。`high` なので別系列を推奨）
- 独立性の推奨（別系列）を満たせない場合の記録: 未記録（A2 で書く）

**後続の検証項目（実行が要る点。Phase C か A3 の前の照合で確かめる）**

1. 世代の参照を受理の時に作っても、既存の test（PR #285 の 22 件の patch の言明を含む）が通る（§4.13 の 1）。
2. 需要の取り下げで、共有の祖先の PreLoad の合流が別の要求の取消を受けない（AC4。今の `LoadSceneBase` の合流が先発の token で走る事の反例を先に取る）。
3. `SceneEventType.Ready` の追加で、購読者（UpdateSystem、VFX、probe、DebugStudio）の挙動が変わらない。
4. telemetry の payload に項目を足しても、DebugStudio の `RunComparison` が壊れない。
5. PlayerScene の継続の形で、Player の ready のログが今と同じ順に出る（AC14）。
6. SS-0 で C3 の契約差になった既存の 5 件が、旧い Unload を変えない SS-1 で通る（§4.10）。
7. 締切の後の回収の予約（案 α）で、`OnStabled` が走った個体を撤去しても、`AssetOwner.Scene(名前)` の解放と同じ名前の次の世代の登録の順が保たれる。

### 5.1 A2 の独立レビューと A3 の採否

- A2: 未実施
- A3: 未実施

## 6. Phase B 実装結果

未着手。

## 7. Phase C

未着手。

### 全回帰ゲート

- 状態: 未実施

## 8. Phase C'

未着手。

## 9. Phase D

未着手。
