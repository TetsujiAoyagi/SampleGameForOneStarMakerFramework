# SS-1: Scene の個体の参照と 1 つの入口（通常の操作と Streaming を同じ公開 API で扱う）

## 0. メタデータ

- type: `slice`（[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) の SS-1）
- status: `Phase D（マージの前の準備まで完了。マージは owner の判断待ち）`（Phase D の記録は §9。全回帰ゲート 通過（head 75919019）。証拠の監査は `592e8e72` で完了〔§8〕。全回帰ゲートは §7。判定 C は `592e8e72` で当て直して完了した〔§7〕。その前に `05e4fd1c` で完了していた〔§7〕。その修正差分への外部再確認の阻害 1 件〔祖先が自分の段で OCE を投げた時の旧い Add〕を implementation head `592e8e72` で直したので、判定 C を当て直す〔§6〕。以下は B までの経緯。revision 13。生成の失敗の回収は片付けの hook の例外で止めない規則に変え、それまでの再開・引き継ぎの仕組みを外した。§4.3 の「生成の失敗の回収の中の片付けの hook の例外」と §6 の「revision 13 の実装」。revision 13 への外部実装レビューの阻害 2 件〔回収の印を、回収が撤去を持つ所でだけ立てる〕は `95de34ed` で直した。修正差分への外部再レビューは 2 件とも GO（`issuecomment-7757878731`・`issuecomment-7757965932`、2026-12-16）で、owner の指示「凍結しよ」により B を implementation head `95de34ed` で確定した。発見 C と独立レビューの 1 巡目が戻した阻害 4 項目〔NA の子への直接の要求の失敗、Reopen をやめる、取消の掃除の AfterUnload の例外の決着、取消によらない OCE〕は `a28d8969` で直した〔§6〕。発見 C の 2 巡目が owner へ返した件は案 1 を revision 14 として記録した。`a28d8969` への外部再レビューの阻害 3 件は `05e4fd1c` で直した〔§6〕。外部実装レビューの 1〜5 巡目への対応の記録は §6 に残す）
- branch: `claude/gallant-hamilton-i6jnhz`（PR の base は `develop`）
- 調査の base: `190f265a`（`develop` の head、2026-12-14。PR #289・#290 のマージ後）。code の事実はこの base で読んだ。行番号もこの base の物である
- implementation base commit: `2c1a2447caed3398f59b3090955f5bad3ad3e644`（A3 の凍結の時の `develop` の head。調査の base `190f265a` からの差分は BuildContent・ContentResolution・Build の test と文書だけで、`Scripts/Runtime/SceneSystem`・`UpdateSystem`・`Tests/Scene`・`Tests/Streaming`・`SampleGame/OutGame`・`SampleGame/InGame`・`SampleGame/Tests/Streaming`・`Docs/Architecture/05-scene.md` は同じ。本文の行番号はそのまま使える）
- implementation head commit: `592e8e72b6aca0aee88f5a200a9ea1d6b1e5d6a2`
- A3 凍結記録: 承認者 owner（root）。日付 2026-12-15。対象 revision 11（revision 10 に owner の判断と凍結の記録を足した版）。承認の根拠: owner の指示「8 点は推奨どおりで、A3 を凍結して」。外部計画レビュー（revision 9 への comment、`8dc0b03c`）が「局所の 3 点の整理と owner の判断の後に凍結へ進んでよい」とし、3 点は revision 10 で反映した。§2 の 8 点は推奨どおり（文言を変えず N/S/AC と UC で受ける）。旧い呼び手の副作用を変える行は §4.10 の 11 行（「変える」10 行と「緩める」1 行。下の §2 に一覧）
- revision 12 の記録: 承認者 owner（root）。日付 2026-12-16。Phase B が戻した 3 か所（§6 の「Phase A へ戻す項目」）を推奨案どおりに決めた（owner の指示「推奨通りでいい」）。変えた行は §2 の旧い呼び手の副作用の一覧（12 行目を足した）と「言明が逆になる test」・「保つ側」、§4.10 の 1 行の追加と N3 の行の括弧書き、§5 の N3・D2 d の行。他の凍結した条件は revision 11 のまま。外部実装レビュー（`474d9a92` への comment、2026-12-15）の 3 か所への意見（Distance の `UnloadCount` は 1 のまま、N3 は `Ready:P` の後に `Removed:N`）も入れた
- revision 13 の記録: 承認者 owner（root）。日付 2026-12-16。PR #293 の方針変更の comment（`issuecomment-7754533997`、2026-12-16 00:25 UTC。owner 承認）に従い、生成の失敗の回収の中の片付けの hook（`PreUnload`・`AfterUnload`）の例外は、ログしてその個体・兄弟・親を止めずに最後まで外す規則に変えた（§4.3・T7）。理由: 外部実装レビューの 3〜5 巡目の阻害 5 件はすべて生成の失敗の回収の中で、うち 4 件は生成の失敗と片付けの hook の例外が重なった場合だった。hook が投げるたびに回収を止めて記録し再開する作りは、直すたびに次の組合せが出た。受け入れる損失: 投げた hook の残りは実行されないので、その Scene が自前で確保した物は漏れ得る（Unity の Scene の解放と Framework が管理する asset の解放までは進める）。境界は 2 件の設計レビュー（`issuecomment-7754584148`・`issuecomment-7754640536`、どちらも GO）で具体化した物を §4.3 に書いた。他の凍結した条件は revision 12 のまま
- revision 14 の記録: 承認者 owner（root）。日付 2026-12-16。発見 C の 2 巡目（§7）が owner の判断へ返した件（通常の撤去が例外で止まった後の個体）で、案 1 を採った。owner の返答「ええっす、どうせ直すし。ss-2は始めるし そして他の誰もsamplegameを触らないのである 例外も出ない」。`a28d8969` の挙動のまま、止まった個体は開き直さず、解放の失敗として閉じたまま残す。変えた行は、§4.3 の「通常の撤去・取消の掃除が例外で止まった個体」の段（対象の例外の範囲、新旧の入口の差、理由名、撤去の条件）、§4.10 の 1 行の追加（N6 の例外）、§2 の旧い呼び手の副作用の一覧の 13 行目。撤去の条件: SS-2 で revision 13 の規則（片付けの hook の例外はログし、止めずに最後まで外す）を通常の撤去へ広げる時に、この扱いを外す。他の凍結した条件は revision 13 のまま
- risk: `high`（公開 API、所有者・寿命、並行処理、旧い呼び手の副作用を変える）
- owner: root（依頼者）
- created: 2026-12-14
- expires: 2027-03-31（program と同じ）
- SS-0 の入力: [SCENE_SYSTEM_SS0_SPIKE.md](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/7a9fc1e10911f16fb3760516b7bf56d69b32fbf6/docs/handoff/SCENE_SYSTEM_SS0_SPIKE.md)（PR #294、branch `claude/ss0-scene-tree-spike` の head `7a9fc1e1`。research で、マージしない前提。取り込みは §4.12）
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md`（§5.14 を新しい入口の契約で置き換える）、`21-scene-streaming.md`（backend の組み立て）、`28-telemetry-contract-v3.md`（個体の連番の追加項目）
- Phase A snapshot の取得案内・状態: 不要（判定 C の照合 script の方式は `なし`、機械向けの期待値・script・fixture を凍結しない。凍結した入力は凍結版の commit の HANDOFF だけ）。凍結の前の実測の証拠は §5.1 の「凍結の前の実測の取り直し」（task `ss1-instance-contract`、promoted。取得案内は tracked の外の main checkout の `artifacts/ss1/evidence-guide.md`）。A2 の入力版は §5.1 に記録した（base `b778a2ef`、本書の sha256 `7482401c…`）
- Phase B result snapshot / evidence bundle / C' blind bundle:
  - Phase B result snapshot: 生成しない（判定 C と C' は commit で固定する。Phase B の実装結果は §6 にあり、C' の blind 入力には §6 から所見と採否を除いた項だけを使う。1・2 巡目の独立レビューと同じ作り方）。
  - 判定 C の evidence bundle: Artifact Storage の task `ss1-instance-contract` に stage した（`locality: local`、2026-12-16、別 process の fetch で確認）。implementation head `592e8e72` の物の取得案内は tracked の外の main checkout の `artifacts/ss1/judge-c-592e8e72-evidence-guide.md`（`05e4fd1c` の物は `judge-c-05e4fd1c-evidence-guide.md`。R1・R2 はこちらにある）。C' には渡さない（判定 C の要約を含む）。
  - C' の証拠の監査用 bundle: 同じ task に別の artifact として stage した（`locality: local`、2026-12-16、別 process の fetch で確認）。中身は判定必須の検証の生証拠だけ（2 つの run root、Player の記録、当てた patch と driver、全 file の hash の一覧）で、判定 C の結論・要約・指摘を含まない。implementation head `592e8e72` の物の取得案内は tracked の外の main checkout の `artifacts/ss1/cprime-evidence-audit-guide-592e8e72.md`（所見を含まない、C' 専用の案内）。`05e4fd1c` の物は `artifacts/ss1/cprime-evidence-audit-guide.md`（§8 の 1 回目の証拠の監査が使った）。凍結した Phase A・完全 diff・T0・T1 の結果は commit から作る（下の「読む範囲」）。
- 外部実装レビュー: `592e8e72` で GO、未解決の阻害なし（`issuecomment-7764072237`、2026-12-16）。それまでの巡と対応は §6
- 引継ぎ票:
  - 次の Phase・役割: Phase D の残り（owner のマージの判断の後）。マージの前の準備（Phase A の記録の漏れ 2 件の訂正、後続への入力の移送、証拠の保存・引渡しの確認、PR 本文、develop との試しのマージ）は済んだ（§9）
  - 次の作業: owner がマージを判断する。マージの後に、harvest（§0 の harvest to の 3 章。§9 の「残っている事」）、この HANDOFF の削除、`workflow-task.ps1 end`、branch と worktree の後始末を行う。通過した head からマージする head までの差分が文書と HANDOFF だけなら全回帰は流し直さない（flow.md の全回帰ゲート）
  - 読む範囲: 既定（Phase D は §0〜§9 と PR）
  - 引き継ぐ commit: この票を含む commit（SHA は tree の外で渡す）
  - 必要な権限: マージの判断と task の終了の指示は owner。Artifact Storage の通常操作（sandbox 外の実行）。Unity は要らない
  - 停止規則: 凍結した条件（revision 14）を変えない。変える判断が要れば Phase A へ戻す。asmdef の参照を足さない。`SceneState` を変えない。research branch（`claude/ss1-measure-spike`、`claude/ss0-scene-tree-spike`）をマージしない・取り込まない。全回帰は最終の head の全回帰ゲートで 1 回
  - 引き渡さないもの: C' に所見・採否の記録（§5.1・§6 の「HANDOFF との差」「Phase A へ戻した項目」「外部実装レビューへの対応」）と外部実装レビューの comment を渡さない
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

### 1.1 現状の公開 API と利用箇所（base `190f265a`）

**公開面**〔確認〕

| 型 | 公開する物 | 戻りの意味 |
|---|---|---|
| `ISceneController` | `AddScene(id, afterOnLoadedTask, ct, context, progress, loadingDisplay, telemetryTags, priority, telemetryLevel)`、`UnloadScene(id, loadingDisplay, …)`、`SwitchScene`、`GoBack`、`ClearHistory` | Add の正常な戻りは Ready を意味しない（下の §1.2）。Unload はロード中の相手に保留・取消を頼んで即時に戻る |
| `ISceneOperations`（PR #285） | `BeginAdd(id, priority, level)`、`BeginUnload(id, display, level)`、`Closed` | `SceneOperation{Identity, Request, Target}`。`Target` は登録された個体の `ISceneLifetime`、無ければ null。各 task は 1 回だけ待てる |
| `ISceneLifetime` / `SceneLifetimeEnd` | `Ended` → `Removed` / `CancelCleanedUp` / `DirectorClosed` | 何度でも待てる。Ready は無い |
| `ISceneQuery` | `GetLoadedScene(id)`、`IsSceneLoaded(id)`、`IsSceneStable(id)` | 名前で引く。撤去が始まった個体は返さない（`SceneDirector.cs:230-255`） |
| `SceneDirector` の具象だけ | `OnSceneEvent`、`GetContentLoadRecord`、`CanGoBack`、`ISceneVolumeQuery` の実装 | — |
| `SceneEvent` | `Type`（StateChanged / Added / Removed / CancelCleanedUp）、`SceneIdentify`、`State`、時刻 | 名前だけを運ぶ（`SceneEvent.cs:30`） |
| `SceneBase` | 注入は `ISceneQuery` と `ISceneController` だけ（`SceneBase.cs:123` の constructor）。`CreateTransitionPlan()`（`:249`） | — |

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
| P5 | `OnStabled` の例外で個体が残る | 要求は失敗したのに個体は Stable のまま。Game は「失敗した Add は回収済み」と書いている（`SessionSeasonController.cs:258`）が、そうではない | `FailedLoadCleanup.cs`、§2 の言明が逆になる test のうち 2 件 |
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
| N1 | Ready に達していない個体を Ready と報告しない。Ready の到達は、その個体の `OnStabled` が例外なく戻り、その時点でその個体に撤去の所有が無く、辞書のその名前の組であり、閉鎖されていない時だけである（`OnStabled` の中で自分が撤去された個体は Ready に達しない） | `Added` の通知と `SceneState.Stable` が `OnStabled` より前に立つ（`Loading.cs:838-844`）。Initializing 中に撤去が勝つ分岐（`:832-835`）。閉鎖が hook の後に来る場合（`SceneBase.cs:ThrowIfDirectorClosed`）。`OnStabled` の後に照合が無い所（`Loading.cs:844`）と、`OnStabled` から祖先の撤去を await する Game（`HomeScene.cs:35-41`・`ResultScene.cs:39-43`） |
| N2 | 1 つの要求と、その合流者は同じ個体の参照を受け、同じ名前の別の世代を混ぜない。旧い個体の Ended で新しい個体の Ready を解かない | 合流の判定（`Loading.cs:83-100`・`:145-154`）、PreLoad の合流（`:542-552`）、撤去中の旧い個体の通過待ち（`:256-284`）、通知からの同期の再入（PR #285 の I1 の経路） |
| N3 | 他の需要が残っている個体の生成を、1 つの要求の取り下げや、他の個体の生成の失敗で止めない。木が求める子・祖先（NA / IA の子、祖先の自動生成）を、外部の取り下げで止めない。Ready に達した個体を、取り下げや無関係な個体の失敗で壊さない（親の回収に伴う子孫の撤去は例外で、理由は `ParentRemoved`） | 先発の token が組の `LoadCts` になる所（`Loading.cs:286-287`・`:634-637`）、PreLoad の合流が先発の token で走る所（`:542-552`）、NA / IA の子の PreLoad が親の token で走る所（`:667-686`）、取消の掃除が作った組を全部戻す所（`:428-446`）、失敗の回収が要求の作った組を全部回収する所（`:478-481`、`FailedLoadCleanup.cs:26-103`）、要求ごとの締切が他の要求の作った祖先に効かない所（`:354-362`・`:368-378`） |
| N4 | 生成の需要が全部無くなった個体を、載ったまま残さない（締切の前は取消の掃除、後は Ready の後に Framework が撤去）。逆に、新しい需要が残っている個体を回収しない。需要は外部の要求から定義し、相互に数え合って残らない | 締切の後は取消が効かない所（`Loading.cs:354-362`）、保留が要求の Add でしか消費されない所（`:400-407`）、IA の子の Forget（`:850-872`） |
| N5 | Ready に達する前に個体の手順が例外で失敗した個体を残さない。その個体を求めていた要求には全員に同じ失敗を返す | Stable の組を回収から外す所（`FailedLoadCleanup.cs` の `ClassifyOrResumeCreatedScene`）、IA の子の失敗の回収（`Loading.cs:867-871`） |
| N6 | 旧い入口の呼び手の戻り方（戻る時点、例外の型、Unload の即時の戻り、窓の中で撤去されたロードの正常な戻り）を §4.10 の表のとおりに保つ。表で「変える」とした行だけが変わる | 同じ本体を通る旧い入口（`AddScene`・`UnloadScene`・`BeginAdd`・`BeginUnload`・`SwitchSceneCore`・`ExecuteTransitionPlan`） |
| N7 | 閉鎖の後に Ready を固定せず（閉鎖の前に固定した Ready は取り消さない。T27）、新しい個体を作らない。閉鎖を Removed と報告しない（PR #285 の I5） | PR #285 の §4.3 の経路の全部と、新しい入口の受理・Ready の公開・回収の予約の消費 |
| N8 | 新しい入口の Remove の待ちは、その個体の Ended より前に正常に戻らない。待ちの取消で撤去を止めない | ロード中の相手で即時に戻る所（`Unloading.cs:96-108`）、親の回収の予約（`:483-491`） |

**成立条件**（起きなければならない事）

| # | 成立条件 |
|---|---|
| S1 | `await Scenes.Add(id)` が、Ready に達した個体の参照を返す。Ready に達せず終わった時は、理由（取り下げ・生成の失敗・撤去・親の撤去・閉鎖）を区別できる例外になる |
| S2 | 要求の発行の戻りで、作用する個体の参照が同期で読める（受理されなかった要求は null と拒否の理由）。その参照で Ready と Ended を何度でも待て、今使えるかを同期で読める |
| S3 | `await Scenes.Remove(instance)` が、その個体の Ended まで待って理由を返す。ロード中の相手でも同じ。`Remove` を await しなくても失敗は Director がログする |
| S4 | 待たない要求の失敗が Director のログに 1 回出て、UniTask の未観測例外を出さない。例外を投げない結果（`Outcome`）でも読める。状態は個体の参照と名前の照合で読み直せる |
| S8 | 子は、親の service を公開の後（親の Stable の後）に `TryGetService` / `WaitService` で得られ、Ready の前の親から service を同期に取らなくて済む |
| S5 | 親の個体を指して子を出せ、その親が撤去を始めた後と終わった後は受理されない（拒否の理由を返す）。同じ名前の次の親へは届かない |
| S6 | `SceneEvent` が個体の参照を運び、Ready の通知が出る。telemetry と `osm.scenes` に個体の連番が足される（既存の項目は変えない） |
| S7 | SampleGame の `InGameSessionScene` が downcast を書かない。`PlayerScene` が親の service を polling で待たない。`HpGauge` / `ConfirmDialog` が新しい入口で開閉と「閉じた事」を書ける。`SessionSeasonController.AddAndCaptureStableAsync` の Stable の polling が無い |

### 受け入れ条件（初稿。test 名は案）

| AC | 検証する条件 | 内容（合格例 / 不合格例） |
|---|---|---|
| AC1 | N1・S1 | `OnStabled` を gate で止める。`Added` と `SceneState.Stable` は立ち、要求は未完了、`HasReachedReady` は false、`IsServicePublished` は true。gate を開けると要求が戻り、`Ready` の通知が `Added` の後・`OnStabled` の後に 1 回出る。不合格例: `Added` の時点で要求が戻る |
| AC2 | N2・S2 | 同じ名前に対する 3 つの要求（新しい入口 2・旧い入口 1）が同じ参照を受ける。撤去の途中の名前への Add は新しい参照を受け、旧い参照の Ended の完了で新しい参照の Ready が完了しない |
| AC3 | N3 | 要求 A・B が同じ個体に合流。A を取り下げる（締切の前）。A は**取り下げの時点で** OCE（共有の祖先の PreLoad の hook を gate で止めたままでも完了する）、B は Ready の参照を受ける。生成は 1 回、取消の掃除は 0 回。A・B の順を入れ替えても同じ（先発・後発に依らない） |
| AC4 | N3 | 共有の祖先: Cell_A と Cell_B が同じ Season を自動生成する。A を取り下げても Season と B は Ready。NA の子に直接 Add して取り下げても、親が求める限り子は続く |
| AC5 | N4 | 唯一の要求を締切の前に取り下げると、取消の掃除で終わる（`Withdrawn`、Ready に達していない）。締切の後に取り下げると、Ready の後に Framework が撤去する（`Withdrawn`、`ReachedReady=true`）。締切の後・Ready の前に新しい Add が来ると、撤去されず新しい要求が Ready を受ける。共有の祖先 S を A が作り、B が先に S の Unity ロードを始めた後に A が取り下げると、S は取り消されない（締切は群ごと。T20）。不合格例: S の取消の掃除が B のロード中に走る。**NA の群**（D1。T29）: NA の子 N を持つ P への唯一の要求を、P の Unity ロードの gate の間に取り下げると、P と N は Ready に達してから `Withdrawn` で終わり、失敗のログは 0。不合格例: N だけが先に取消の掃除で終わり、P が Ready に達しない。**取り下げの継続からの出し直し**（P1。T5）: 締切の前に取り下げた要求の OCE の継続から同期に同じ名前を Add すると、次の世代（別の参照）になり、出し直した要求は `Withdrawn` を受けない。各場合で旧い `Ended` の写し（締切の前は `CancelCleanedUp`、後は `Removed`）も見る（V2-6） |
| AC6 | N4 | IA の子と祖先として作られた個体に、締切の後に Unload の保留が立つと、その個体の Ready で消費されて撤去される（05-scene §5.7 の既知の不具合の修正） |
| AC7 | N5・N3 | `OnStabled` が投げる個体: 全部の要求が同じ例外を受け、個体は回収される（`Failed`）。NA の子の失敗は親の失敗になる。IA / OnDemand の子の失敗は親に作用しない。Ready に達した祖先は残る。NA の子 N1 が Ready、兄弟 N2 の `OnStabled` が投げると、親は `Failed`、N1 は `ParentRemoved`（`ReachedReady=true`）で終わる。**回収の中で解放が投げる組合せ**（E3。T23）: 要求は `SceneNotReadyException`（`Failure` = 元の例外、`CleanupFailure` = 解放の例外）で戻り、`WhenEnded` は未完了、2 回目の `Remove` と同じ名前の後続の Add は待たずに失敗する。不合格例: 要求が戻らない、Removed / Failed の Ended を報告する |
| AC8 | N6 | §4.10 の互換の表の各行を、旧い入口の呼び手で確かめる（窓の中の Unload で旧い Add が正常に戻る、旧い Unload がロード中の相手で即時に戻る、`afterOnLoadedTask` の失敗で個体が残る、遷移計画は旧い入口の要求だけが起動する、保留のある個体で後処理と Hide が撤去の開始の後に走る、合流者の token が効く、`Request` を 2 回待てる）。行ごとの test は §5 の「互換の表の行と test」で閉じる（「など」を使わない） |
| AC9 | N7 | 新しい入口の要求を、受理の後・個体の登録の前、登録の後・Ready の前、`OnStabled` の中の 3 時点で Dispose。どれも Ready を報告せず、`DirectorClosed` で終わり、要求は `ObjectDisposedException` |
| AC10 | N8・S3 | ロード中（締切の前・後）の相手への `Remove` が Ended まで戻らない。待ちの token を取り消すと待ち手は OCE、撤去は最後まで進む。締切の判定は NA の群ごと（他の要求が Unity ロードを始めた共有の祖先は「窓の外」） |
| AC11 | S2・S4 | 待たない Add の生成の失敗が、Director のログに個体ごとに 1 回だけ出る（`LogAssert`。同じ個体への要求 2 つでも 1 回）。要求の結果は値で持つ（案 B）ので、`Outcome` は Succeeded の状態で完了し（faulted の UniTask が無い）、`await` を 2 回すると別々の例外の object が返る。`Outcome` と参照の `WhenEnded` で理由を読める。待たない `Remove` の失敗（T18）も 1 回ログされる。GC と finalizer に頼る観測は判定に使わない（V2-3） |
| AC12 | S5・E5 | 親の個体を指した Add が、親の撤去の開始の後と Ended の後に拒否される。親の名前の次の世代へは結ばれない。名前だけの Add は現役の親に結ぶか祖先を作る。閉じ始めた親の名前だけの Add（T13）は、親を作り直さず、子が残らず、要求が Ready にならない（新しい入口は `ParentRemoved`。内部の状態遷移の失敗を合格例にしない。P6）。別の Director の個体・偽の実装を `AddChild` / `Remove` に渡すと `ArgumentException`（E5。AC19 から移した） |
| AC13 | S6 | `SceneEvent.Instance` が同じ個体の通知で同じ参照。連番は Director の中で単調に増え、同じ名前の次の世代で変わる。既存の span の名前・stage・`osm.scenes` の既存の項目が変わらない |
| AC14 | S7・N6 | SampleGame の Play の既存の経路（OutGame → InGame、Player の ready のログ `Player ready at Cell stream spawn`）が、polling と downcast を消した後も同じに通る。`PlayerScene` の待ちが親の `WaitService` の継続だけで書かれ、NA の子の Ready を待たせない |

| AC15 | N8・T18 | 撤去の中で子の実体の解放が例外を投げる。`Remove` はその例外で失敗し、個体の `Ended` は来ず、Removed の通知も出ない（SS-0 の K11 (1) と同じ観測）。同じ個体への 2 回目の `Remove` は待たずに同じ例外で失敗する（E3）。不合格例: Removed と報告する、2 回目の `Remove` が戻らない |

| AC16 | N3・T19 | 共有の祖先 S を Cell_A と Cell_B が求める。Cell_A の `OnPreLoaded` が投げる。A は `Failed`、S と Cell_B は Ready。不合格例: 今の回収が S を取消の掃除で消し、B が `"Parent scene is no longer managed"` で失敗する（A2 の G1 の順序 b） |
| AC17 | N1・T22 | Home の形: 子の `OnStabled` の中で祖先を撤去し、その撤去が子を外した後に `OnStabled` が戻る。子は Ready に達せず（`WhenReady` は false、Ready の通知 0）、新しい要求は `SceneNotReadyException`、旧い要求は今と同じく正常に戻る（実測 M10a・M10b）。不合格例: Ended の後に Ready を報告する |
| AC18 | N4・G3 | 親 P への要求 A と、P の NA の子 N への要求 R が、どちらも締切の前に取り下げる。P と N は取消の掃除で終わる（相互に数え合って残らない）。IA の子 I は、P が Ready に達した後も、P が生きている間は回収されない。**成功した子の要求**（E1。T28）: P の NA の子 N へ名前で直接 Add した唯一の要求 R が成功し、P も Ready まで進み、明示の `Remove` が無い限り P と N は撤去されない（実 Director の gate で P の `OnLoaded` を止め、R の決着の後に P の需要が残る事を見る）。P を明示に `Remove` すれば N は `ParentRemoved`、P の `OnLoaded` が投げれば P は `Failed`・N は `ParentRemoved` で、どちらも R の成功とは区別される |
| AC20 | N1・N3・E2 | Ready の公開の中の同期の再入（T24〜T27）: Ready の通知の購読者の中で (a) 要求の token を取り消すと要求は Ready の個体、(b) 需要 0 で撤去を決めた個体の名前を Add すると新しい世代（旧い世代と別の参照、旧い世代の Ended の後にロード）、(c) `Remove` すると要求は Ready・`Remove` は Ended まで待つ、(d) Director を閉鎖すると固定済みの要求は Ready の個体・`ReachedReady = true`。不合格例: (a) で OCE、(b) で旧い世代に合流して撤去後の個体を返す、(d) で `ObjectDisposedException` |
| AC21 | S7・UC-b | ダイアログの形（合成の木）: 親 H の下の OnDemand の子 D を `AddChild(Self)` で開き、D が自分で `Remove(Self)` すると、開いた側の `WhenEnded` が `Removed`。別の場合に H ごと撤去すると D の `WhenEnded` は `ParentRemoved`。SampleGame の移行（downcast と polling が 0 件、`HpGaugeScene`・`ConfirmDialogScene` が新しい入口）は §5 の機械検査で見る（V2-4） |
| AC19 | S8・E4 | NA の子が hook の外の継続で親の `WaitService` を待ち、親の Stable の後に service を受ける（hook の中では待たない）。親の Stable の後に受理された OnDemand の子は hook の中で親の `TryGetService` が true。親が Initializing（ViewIn の gate で止める）の間に受理された OnDemand の子は、hook の中の `WaitService` が親の Stable で完了する（止まらない）。撤去が始まった親の `TryGetService` は false、`WaitService` は `SceneServiceUnavailableException`。型の違う `WaitService` は `InvalidCastException` |

AC4・AC5・AC6・AC12 の詳細は SS-0 の取り込みで足した（§4.12 の「AC の更新」）。AC3・AC5・AC7・AC8・AC10・AC11・AC16〜AC19 は A3 で A2 の指摘から足した（§5.1）。AC7・AC15・AC18・AC19 の追記と AC20 は外部計画レビューの 1 巡目（E1〜E5）から足した。AC5・AC8・AC11・AC12 の改訂と AC21 は独立設計レビュー（D1・D2・P1・P6・V2）から足した。

各不変条件の失敗経路を含む受け入れ条件: N1→AC1・AC9・AC17・AC20、N2→AC2、N3→AC3・AC4・AC7・AC16・AC20、N4→AC5・AC6・AC18、N5→AC7、N6→AC8、N7→AC9、N8→AC10・AC15。

- ここでは答えない問いと所有する後続スライス:
  - 親の Remove が受理済みの子と子孫の全部を待つ事（C6）、名前だけの Add が閉じている枝に受理された時の対（R2-5）、資源の解放の失敗の報告（R2-6）→ SS-2
  - 遷移の結果の型、表示の引数の移動、重なった遷移 → SS-4
  - companion・Event・距離の発行元の移行、Game の台帳の削除、backend 2 本の統合 → SS-3
  - Director の内部の境界（調停・手順・実体・観測） → SS-5
  - 締切の後でも、Unity のロードの完了の直後に取消の掃除へ入る案（§4.6 の案 δ） → SS-5 の B（個体の手順の段）の入力
- スライス分割の判断: **分割しない。** 契機は「独立した変更理由の混在」（公開の型、要求の取り下げの規則、生成の失敗の回収）だが、3 つは同じ個体の手順の 1 つの不変条件の群（Ready の公開・取り下げ・回収・保留の消費）を書き、片方だけでは「C4 を欠いた入口を完成した契約として出さない」（program §9）に反する。代わりに Phase B の中の順（§4.13）と、途中で止める点を決める。A2 が分割を求めるなら、分ける線は「新しい入口を internal に置いたまま取り下げと回収を先に入れる SS-1a」と「公開と Game の移行の SS-1b」とする
- 判定定義: GO＝AC1〜AC21 の test が判定必須の限定 run で全部 Passed、誤った実装の patch が全部名指しの test で赤、AC14 の Play の経路が通る。NO-GO＝それ以外
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: `SceneState` の 14 値を減らさず並べ替えず、値も足さない。Game → Framework の一方向、asmdef の参照を足さない（新しい型は全部 `OneStarMaker.Runtime` の `SceneSystem` に置く）。`record` と `init` を使わない（`init` は `IsExternalInit` が internal なので他の asmdef から使えない）。新規・編集の `.cs` の先頭に `#nullable enable`。破棄されうる `UnityEngine.Object` は `== null` で判定。Editor の code を Runtime に置かない。test で `Task.Delay` / `Thread.Sleep` を使わない（gate と signal で待つ）。公開 API のログは `ILogger<T>`（`ZLogger*` を公開面に出さない）。観測の span の名前・stage・`osm.scenes` の既存の項目は変えない（足すだけ）。path は `tools/path-budget.json` に従う
- 未決事項（人間の価値判断）: なし。目的レビュー（§5.1）が §1 の目的・利用者の文言に出した 8 点は、owner が推奨どおり「文言を変えず、下の対応で受ける」と決めた（2026-12-15、A3 の凍結の指示と同時）。目的レビューは取り直さない。
  1. 「ダイアログ」の意味（閉じるまでを待つのか、開くまでか）→ 推奨: UC-b の形（`WhenEnded`）を正とし、文言は変えない
  2. 「何も失わない」が未定義 → 推奨: N4・N5・S2・S4（漏れ・二重撤去・未観測の失敗が無い）が定義を与える
  3. 単純・複雑の境界 → 推奨: 「options と token を省いた 1 行で書ける」を S1 が定義する
  4. 重ねた要求の意味 → 推奨: §4.4 の需要の定義と AC3・AC18 が与える
  5. 束縛の親の種類（直接の親だけか、子孫も可か）→ 推奨: 直接の親だけ（§4.9。代替構成の「子孫も可」は採らない）
  6. 「安全」の中身 → 推奨: N1〜N8 を安全の定義として本文で指す
  7. 「基礎」の範囲（SS-2〜SS-5 に何を残すか）→ 推奨: §2 の「次の slice の入力」と §4.10 が与える
  8. 利用者 (b)（Framework の内部の開発者）のための目的の文言が無い → 推奨: 文言は足さず、S7 と §4.13 の止める点で受ける。owner が足すと決めたら目的レビューを取り直す
  - 旧い呼び手の副作用を変える行（§4.10。program の O-2 で owner が採った向きの中にある）。凍結の時の一覧（「変える」11 行と「緩める」1 行。12 行目は revision 12 で足した）:
    1. 先発の取消で合流者にも OCE が返る → 旧い合流者は個体の結果に従う
    2. 先発の取消で個体が止まる → 他の要求・木の需要が残れば続く
    3. `OnStabled` の例外の後に個体が Stable のまま残る → 回収する（要求は今と同じ例外）
    4. 保留の消費が「その組を対象にした Add」に依る → 個体の Ready で消費する
    5. 保留のある個体で旧い Add の `afterOnLoadedTask` と Hide が撤去の前に走る → 撤去の開始の後に走る
    6. 合流者の token は使われない → 締切の前は合流者の需要の取り下げとして効く
    7. （緩める）`SceneOperation` の `Request`・`Target` は 1 回しか待てない → 何度でも待てる
    8. 祖先のロード中に対象を旧い Unload すると保留になる（D2 b）→ 窓の中として取消（T31）
    9. 保留の後の同じ名前の Add が先発に合流する（D2 c）→ 次の世代の要求（T30）
    10. 窓の中で NA の子を旧い Unload すると要求の全部が取り消される（N3）→ 群は取り消さず、N だけ群の Ready の後に外す
    11. 解放の失敗で残った名前への同じ名前の旧い Add が戻らない（M9）→ 保存した解放の例外で即座に失敗する
    12. （revision 12）親の撤去が、窓の中（群の締切の前）でロード中の子を見つける（Distance の回収）と、取消が無視されて子は Stable に達し、回収の予約で撤去され、子の `OnStabled` の例外は旧い Add に届く → T11 どおり子は取消の掃除で終わり（`Added` 0）、届かない `OnStabled` の例外は無く、旧い Add は正常に戻る
    13. （revision 14）通常の撤去・取消の掃除が例外で止まった後、個体が Active に戻り、同じ名前の旧い `AddScene` がその個体を返す → 個体は閉じたまま解放の失敗として残り、旧い `AddScene` は保存した例外を投げる（§4.3・§4.10）

**旧い副作用に頼る test と購読者（A1 で閉じた。2026-12-15）**

- **言明が SS-1 で逆になる test（5 件。4 件目は revision 12、5 件目は revision 14 の行で、Phase D で記録の漏れとして足した）。** A3 の凍結の時の一覧はこれを正とし、Phase B で言明を書き直す。
  - `SceneDirectorFailedLoadCleanupTests.AddScene_StabledException_KeepsStableScene_WithoutPending`: `OnStabled` の例外の後に Stable で残る、を言明する（N5 で回収に変わる）。
  - `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval`: 前半（`:308-323`）が同じ言明。後半の保留の繰り返し（旧い `BeginUnload` が即時に戻る）は保つ側なので、そのまま guard にする。
  - `SceneOperationTests.CancelAndMissing_DistinguishTarget`: 末尾（`:290-300`）が「旧い Add の先発の取消で、合流した `BeginAdd` も OCE を受け、個体は `CancelCleanedUp`」を言明する（§4.10 の「変える」行。SS-1 では合流者の需要が残るので、個体は続き、合流者は正常に戻る）。前半（窓の中の Unload で取り消したロード、存在しない名前、対象の無い Unload）は保つ側。
  - `DistanceBranchClosureTests` の `ReclaimFromEventAsync` の 3 method（`CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild`・`CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel`・`CloseAtPreLoaded_StabledCancel_ReclaimsChild`）: 子の PreLoading・PreLoaded の通知から親を外し、「取消は子を止めず `Added` 1、回収の予約で実撤去 1、`OnStabled` の例外は元のまま届く」を言明する（revision 12。上の 12 行目）。書き直した後は `CancelCleanedUp` 1・`Added` 0・`UnloadCount` 1（取消の掃除の unload の呼び出しを数える。1 以下に弱めない）・旧い Add は正常に戻る。旧来の例外の伝播を見る対照が要るなら、親の撤去を子の Loading の後に移した場合で見る
  - `SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims`: 子孫の列挙で失敗した親 P が開き直り、通過待ちの Add が P の個体で戻る、を言明していた（revision 14。§2 の 13 行目と §4.10 の revision 14 の行）。書き直した後は、P と P が取った未進行の子 C は閉じたまま解放の失敗として残り（`IsClosing`）、通過待ちの Add はその失敗で決着する。他の先発が持つ所有（X）が残る事と、同じ相の兄弟の部分は保つ側
- **読んで「保つ側」と確かめた test:** `SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest`（窓の中の Unload で旧い Add と合流者が正常に戻る）、`SceneDirectorFailedLoadCleanupTests.IncrementalChild_LoadException_CleansChild_KeepsParent`（IA の子の失敗は親に作用しない）、`DistanceSceneOperationsTests.FaultedRequest_StillTracksLiveTarget`（偽の backend の単体 test で、Director を通らない）。
- **D2 の 3 つの順序で取り直した（2026-12-15。独立設計レビュー）。** 条件: (a) load の gate と取消（`Cancel()`）と Add が 1 つ以上、(b) load の gate と Unload と Add、(c) load の gate と Unload と Add が 2 つ以上。`OneStarMaker/Tests/Scene`・`Streaming`・`SampleGame/Tests/Streaming`・Season の test から 13 件を拾い、全部を読んだ。
  - (a) 締切の後の旧い Add の取消を言明する既存の test は無かった（`SceneDirectorTransitionTests.SwitchScene_CanceledAfterPointOfNoReturn_CompletesTransition` が取り消すのは `SwitchScene` の token で、`SwitchSceneCore` はそれを Show にだけ渡し、中の `AddScene` には `CancellationToken.None` を渡す。`Transitions.cs:139`・`:182`。独立設計レビュー 2 回目の N2）。§4.10 の **保つ** は SS-0 の B6 の観測に依る。この test は切替の guard として残す。`SceneDirectorCancellationTests.PendingUnload_ClearedOnCancelCleanup` は締切の前の取消で、保つ側。
  - (b) `SceneDirectorConcurrentAddSceneTests.Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges` がこの順序（祖先 World のロード中に CellB を Unload）を使う。言明（Add は戻る、CellB は残らない、保留は残らない、World は残る）は「変える」の後も成り立つので通る。comment の「PoNR 通過済みなので保留」だけが逆になる（Phase B で直す）。stage を言明する test（`DeferredUnloadAndRepeat_AreSeparateRequests`）は単独の Scene で、祖先の自動生成を含まない。
  - (c) 保留の後に同じ名前を Add する順序を言明する test は無かった（`OnDemandChild_JoinsEndsAndReenters`・`JoinAndRepeat_ShareOnlyOneLifetime` は保留の前に合流し、撤去の後に Add する）。
- **探し方と限界。** `OneStarMaker/Tests/Scene`・`OneStarMaker/Tests/Streaming`・`SampleGame/Tests/Streaming` の test method を 1 つずつ切り出し、(1) 取消（`Cancel()`）と 2 つ以上の Add、(2) `StabledAction` の例外、(3) IncrementalAlways と Unload / Remove、のどれかを含む物を機械で拾い（7 件）、全部を読んだ。method の本文の 6,000 文字より後と、helper の中の Add は拾えていない。VFX・Play 系の test は、この 3 つの形を含まない事だけを grep で見た。SS-0 §4.3 が試作で見つけた C3 の契約差の 5 件と、C6 の逆の途中状態の 4 件は、SS-1 では旧い Unload と枝の待ちを変えないので対象外（§4.12）。
- **`SceneEventType.Ready` を足した時の購読者。** 本番の購読者（`UpdateSystemHost.cs:113-131`、`VfxSystem.cs:562-575`、`SceneDirectorTerminalEvents.cs:57-60`、`SampleGameUnitPlayProbe.cs:504-516`）と test の購読者（`SceneOperationTests.cs:594-599`、`DistanceSeasonIntegrationTests.cs:572-581`、VFX・Play 系の 5 file）を読んだ。どれも型で絞るか、`default` で例外にしない（`switch` の未知の値は何もしない、`EventName` は `_ => Type:名前`）。DebugStudio（`tools/DebugStudio`）は `SceneEventType` を参照しない。注意点は 1 つ: `Ready` の通知の `State` は `Stable` になるので、型を見ずに `State == Stable` で判断する購読者は、`StateChanged(Stable)`・`Added` に続いて 3 度目の `Stable` を見る。該当する probe（`:514`）は最初の `Stable` で購読を外すので影響しない。今も `Added` が `State == Stable` で 2 度目なので、新しい種類の重複ではない。

## 3. 責務マップ

| file（現在行数〔確認〕） | 責務と変更理由 | 所有者・寿命 | 依存・公開面 | 予想増分 |
|---|---|---|---|---|
| 新規 `SceneSystem/IScenes.cs` | 新しい入口の interface（§4.2） | Director と同じ | 公開。`SceneSystem` の型だけ | +90 |
| 新規 `SceneSystem/ISceneInstance.cs` | 個体の参照の interface、`SceneEnd`・`SceneEndReason` | 個体（世代）ごと | 公開。`ISceneLifetime` を継ぐ | +120 |
| 新規 `SceneSystem/SceneRequest.cs` | 要求の値（await できる、個体を同期で持つ）、`SceneAddOptions`、例外 2 種 | 要求ごと | 公開 | +160 |
| 新規 `SceneSystem/SceneDirector.Instances.cs` | 世代の台帳（世代ごとの flow・NA の群ごとの取消の source・作った組）、生成の需要と取り下げ、回収の予約、Ready・service の公開・Ended の公開、失敗のログ | Director | internal。調停（program §6 の A）の不変条件の群に属する | +450 |
| `SceneDirector.Loading.cs`（996） | 生成の実行者を要求の flow から世代の flow へ移す（`AddSceneCore` の作り直し。G1）。締切を NA の群ごとに。Ready の公開と予約の判定。旧い要求の後処理（`afterOnLoadedTask`・Hide・遷移計画）を旧い入口の側へ | Director | internal | +300 / −350 程度（`AddSceneCore` の約 290 行の大半を書き直す。見積りは粗い） |
| `SceneDirector.Unloading.cs`（641） | 新しい Remove（Ended まで待つ）、保留の印を予約へ | Director | internal | +60 |
| `SceneDirector.FailedLoadCleanup.cs`（354） | 回収の範囲を要求の作った組から「失敗した世代と、需要が 0 になった世代」へ。Stable の組も Ready の前の失敗なら回収する | Director | internal | +80 / −80 |
| `SceneDirector.Operations.cs`（196） | `ISceneOperations` を互換の写しに（`Target` は登録された世代だけ） | Director | 公開（既存） | +40 |
| `SceneDirector.cs`（420） | `IScenes` の実装の宣言、`Find`、閉鎖で世代を終える | Director | 公開 | +40 |
| `SceneBase.cs`（419） | `Scenes`・`Self`・`ParentScene`・`SceneOperations`・`SceneVolumes` の注入（constructor は変えない。`BindAssets` と同じ internal の bind） | 個体 | protected の公開面 +5 | +50 |
| `Bootstrap/AbstractApplicationInitializer.cs` | 変えない（constructor の署名を変えない。ログは `Debug.LogException` のまま） | — | — | 0 |
| `SceneEvent.cs`（61） | `Instance` と `SceneEventType.Ready` を足す | — | 公開（足すだけ） | +20 |
| `Diagnostics/*`（snapshot・telemetry） | 連番を足す | — | 観測 | +30 |
| `Streaming/SceneDirectorStreamingBackend.cs`（69） | `(ISceneOperations, ISceneQuery)` を受ける constructor を足す（具象を受ける constructor は互換で残す）。`IsLoaded` は今と同じ Stable で読む（`IsAvailable` との差は SS-3 の入力） | Session | 公開 | +15 |
| 新規 `SceneSystem/SceneDemandPolicy.cs` | 需要と締切と予約の純粋な判定（G8）。§4.4 の表が正本（V4）。単位は NA の群（D1） | なし（静的） | internal | +80 |
| `SceneLifetime.cs`（77） | 個体の具象（`ISceneInstance` の実装）をここで育てる。SceneBase への参照の外し方。comment の改訂 | 個体 | internal | +150 |
| `SceneDirector.Transitions.cs`（280） | 遷移計画を個体ごとに 1 回にする印 | Director | internal | +15 |
| `ISceneController.cs`・`ISceneOperations.cs` | XML comment（新しいコードは `IScenes`）、`SceneOperation` の何度でも待てる緩和 | — | 公開 | +10 |
| SampleGame `InGameSessionScene.cs`（181）、`PlayerScene.cs`（207）、`HpGaugeScene.cs`（53）・`ConfirmDialogScene.cs`（52）、`SessionSeasonController.cs`（667）、`SceneDirectorTerminalEvents.cs` | §4.16 の after へ | Game | — | −40 程度 |
| test（新規 3 class 案: `SceneInstanceContractTests`・`SceneDemandTests`・`SceneLegacyCompatTests`、§2 の既存 3 件の言明の書き直し） | AC1〜AC20 | — | — | +1,500 程度 |

- **行数の警報。** `Loading.cs` は既に 996 行で 500 行を超え、SS-1 は `AddSceneCore` の大半を書き直す（50% 以上の変更）。世代の flow・需要・予約は `SceneDirector.Instances.cs` に置き、`Loading.cs` には世代の flow が呼ぶ個体の手順（`LoadSceneBase`・`LoadUnityScene`）と旧い入口の写しを残す。正味の増分は 0 前後の見込み（粗い）。`Instances.cs` は 450 行の見込みで、500 行に近い。超えるなら、純粋な判定（`SceneDemandPolicy.cs`）の外へ出せる物をさらに出す。同じ class の partial なので、program §6 の「1 つの不変条件の群を 1 つの持ち主が守る」に反しない（持ち主は Director のまま）。file の割り直しは SS-5 がする。
- **配置の理由。** 新しい型は `SceneSystem` に置く（`Streaming` は `SceneSystem` を参照する向きで、逆は作らない）。`Instances.cs` の台帳は合流・撤去の所有・保留と同じ不変条件の群なので、別の class にしない（PR #285 の I1〜I6 と program §6 の「同じ境界に残す物」）。
- **単体テストの方針。** 需要・締切・予約の判定は純粋な型（`SceneDemandPolicy`）に切り出し、入力の組の全部を表の test で試す（G8。状態の持ち主は Director のまま）。時点と結線（世代の flow、Ready の公開の順、旧い入口の写し）は、実 Director と `TestableSceneDirector` の合成の木（`SceneDirectorTestBase`）で、gate を使って時点を止めて書く。

## 4. 実装計画（設計）

### 4.0 program の 2 巡目の外部レビューの論点への答え

| 論点 | 答え | 節 |
|---|---|---|
| 1. 外部 Add の要求数だけでは生成の需要を決められない（R2-1） | 需要の源を外部の要求・親からの需要（NA / IA の子）・子孫からの需要（自動生成の祖先）の 3 つにし、Ready の前だけで数える。木が求める子・祖先を外部の取り下げで止めない。NA の子の失敗は親の失敗、Ready に達した祖先は残す | §4.4、AC3・AC4・AC7 |
| 2. 締切の後に全部の需要が失われた個体（R2-2） | Ready まで進め、Ready の後に Framework が撤去する（回収の予約）。撤去の開始の前に新しい需要が来たら予約を解く。締切の前は即時に取り消し、取消を決めた世代には合流させない | §4.5 の T1〜T5、§4.6、AC5 |
| 3. 親子の Ready の依存の循環 | 親子の順を変えない。親の Ready は NA の子の Ready を前提にし、子は hook の中で親の Ready を待たない（継続で待つ）。停止する形を規則として書く | §4.3 の hook の規則、§4.7 |
| 4. PlayerScene が親の service を待つ実装 | polling を、hook の外の継続での `ParentScene.WaitService<T>()` に替える（service は親の Stable で公開され、親の Ready を待たない）。Forget で起動する構造は保つ。service の公開・個体の Ready・Game の準備（WorldReady）を分ける | §4.7、§4.16 の UC-g、AC14・AC19 |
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

A3 で A2 の指摘を入れた版（§5.1 の採否 G9・G11・V1・V2・V3・V7・U1）。名前の選び方: `SceneInstance` は Addressables の `SceneInstance` と衝突するので interface を `ISceneInstance` にする。`Handle` は `IAssetHandle` と同じく解放の責任を連想させるので使わない。

```csharp
#nullable enable
namespace OneStarMaker.Runtime.SceneSystem
{
    /// Scene System の公開の入口。SceneBase には Scenes として注入される。寿命の操作と、その観測だけを持つ。
    public interface IScenes
    {
        /// 名前で Scene を出す。祖先と NecessaryAlways / IncrementalAlways の子は木の定義から Framework が作る。
        /// 同じ名前の個体が生きていて撤去に進んでいなければ、その個体に合流する。
        /// ct はこの要求の取り下げ。他の要求や木の需要が残っていれば、個体の生成は続く。
        SceneRequest Add(string identity, CancellationToken ct = default, SceneAddOptions? options = null);

        /// 親の個体の下に子を出す。identity は parent の直接の子（違えば同期の ArgumentException）。
        /// 親が撤去を始めた後・終わった後は受理しない（Instance は null、Status は Rejected）。
        /// 親が受理の時に Active（Initializing / Stable）なら子の生成はすぐ始まる。Active でなければ受理して、
        /// 子の生成は親の OnStabled が戻るまで待つ（今の祖先の自動生成と同じ順。§4.9、D2 d）。
        SceneRequest AddChild(ISceneInstance parent, string identity, CancellationToken ct = default, SceneAddOptions? options = null);

        /// 個体を外す。呼び出しの中で撤去の権限が行使され（IsClosing が立つ）、await はその個体の Ended まで待つ。
        /// ct は待ちをやめるだけで、撤去は止めない。既に終わっていれば即座にその終わりを返す。
        SceneRemoval Remove(ISceneInstance scene, CancellationToken ct = default);

        /// 名前の糖衣。呼び出しの時点の Find(identity) を外す。無ければ、Scene が null で、await が Reason = None を返す SceneRemoval。
        SceneRemoval Remove(string identity, CancellationToken ct = default);

        /// その名前の最新の世代で、終わっていない物（IsClosing でもありうる）。無ければ null。
        /// Add が合流するのは、これが IsClosing でない時だけ（IsClosing なら Add は次の世代を作る）。
        ISceneInstance? Find(string identity);

        /// Director の閉鎖。閉鎖後も取消済みとして読める（ISceneOperations.Closed と同じ値）。
        CancellationToken Closed { get; }

        /// 観測。通知は SceneEvent.Instance を運ぶ。
        Observable<SceneEvent> Events { get; }
    }

    /// Scene の 1 つの個体（世代）。要求の受理の時に作られ、同じ参照は同じ個体を表す。
    /// 観測と service の取得だけを持つ。撤去の権限・所有権・参照カウントは持たない。
    /// SceneBase への参照は撤去の開始で外す（Ended の後も参照を持ち続けても、撤去済みの Scene を保持しない）。
    public interface ISceneInstance : ISceneLifetime
    {
        string Identity { get; }
        ISceneInstance? Parent { get; }      // 受理の時に結ばれた親の個体。root は null。変わらない
        long Sequence { get; }               // 観測用の連番（Director の中で単調に増える。照合には参照を使う）
        bool HasReachedReady { get; }        // Ready に達した事実。一度立てば落ちない
        bool IsClosing { get; }              // この世代への合流を閉じた: Remove（新旧）・親の撤去・閉鎖・取消の決定・回収の予約の確定。単調
        bool IsAvailable { get; }            // HasReachedReady && !IsClosing && 終わっていない
        bool IsServicePublished { get; }     // service の公開の間（Stable に着いていて、IsClosing が立っていない間）
        UniTask<bool> WhenReady { get; }     // true = Ready に達した、false = 達せずに終わった。何度でも待て、例外を投げない
        UniTask<SceneEnd> WhenEnded { get; } // 終わりの詳細。何度でも待て、例外を投げない（継いだ Ended は旧い 3 値の写し）

        /// service の公開の間で、SceneBase が T の時だけ true。
        bool TryGetService<T>(out T service) where T : class;
        /// service の公開を待つ（E4）。公開の間に呼べば同期に完了する。
        /// 公開の時に SceneBase が T でない → InvalidCastException。
        /// 公開されずに撤去・取消・失敗・閉鎖が始まった、または公開が既に終わっている → SceneServiceUnavailableException。
        /// 待ちの ct → OperationCanceledException。公開の後で撤去が始まっても、既に完了した待ちは取り消さない
        /// （返した service を持ち続けた時の安全は保証しない）。
        UniTask<T> WaitService<T>(CancellationToken ct = default) where T : class;
    }

    /// None は「外す物が無かった」（名前の Remove で対象が無い時の SceneRemoval の値）だけに使う。個体の終わりには現れない。
    public enum SceneEndReason { None = 0, Removed, ParentRemoved, Withdrawn, Failed, DirectorClosed }

    public readonly struct SceneEnd
    {
        public SceneEndReason Reason { get; }
        public bool ReachedReady { get; }
        public Exception? Failure { get; }   // Failed の時の元の例外
    }

    public enum SceneRequestStatus { Pending, Ready, Withdrawn, NotReady, Rejected }
    public enum SceneRejectReason { None, ParentLeaving, ParentEnded, DirectorClosed, ReleaseFailed }  // ReleaseFailed: 同じ名前の前の世代が解放の失敗で残っている（T23・P5）

    /// 1 回の Add の要求。結果は値（SceneAddOutcome）で持ち、faulted の UniTask を作らない（例外は await の時に作る。案 B）。
    /// だから await しなくても未観測例外は構造上出ない。失敗は Director が個体ごとに 1 回ログする。何度でも await できる。
    public sealed class SceneRequest
    {
        public string Identity { get; }
        public ISceneInstance? Instance { get; }        // 受理で決まった個体。拒否された要求は null（同期で読める）
        public SceneRequestStatus Status { get; }       // 同期で読める。Pending 以外は一度決まったら変わらない
        public SceneRejectReason Rejection { get; }
        public UniTask<SceneAddOutcome> Outcome { get; } // 例外を投げない結果（Streaming・try/catch を書かない呼び手）
        /// Ready → 個体。自分の ct で取り下げた → OperationCanceledException。
        /// Ready に達せず終わった → SceneNotReadyException（End を持つ）。拒否 → SceneRequestRejectedException。
        /// 閉鎖 → ObjectDisposedException（PR #285 と同じ。Rejected(DirectorClosed) も await では ODE。Outcome では Rejected）。
        public UniTask<ISceneInstance>.Awaiter GetAwaiter();
        /// UniTask.WhenAll などへ渡すための変換（P3）。await と同じ結果。
        public UniTask<ISceneInstance> AsUniTask();
    }

    public readonly struct SceneAddOutcome
    {
        public SceneRequestStatus Status { get; }
        public ISceneInstance? Instance { get; }
        public SceneEnd? End { get; }                // NotReady の時
        public SceneRejectReason Rejection { get; }  // Rejected の時
    }

    /// 1 回の Remove。結果は値で持つ（案 B）。何度でも await できる。await しなくても失敗は Director がログする。
    public sealed class SceneRemoval
    {
        public ISceneInstance? Scene { get; }   // 名前の Remove で対象が無ければ null（await は Reason = None の SceneEnd）
        /// Ended → SceneEnd。待ちの ct → OperationCanceledException（撤去は続く）。
        /// 実体の解放の失敗 → その例外（個体は終わらない。T18）。閉鎖 → ObjectDisposedException。
        public UniTask<SceneEnd>.Awaiter GetAwaiter();
        public UniTask<SceneEnd> AsUniTask();
    }

    public sealed class SceneAddOptions
    {
        public SceneContext? Context { get; set; }     // 個体を作った要求の物だけが入る。合流者の context は使わない（今と同じ）
        public int Priority { get; set; } = 100;       // 合流した後発の値は使わない（今と同じ）
        public TelemetryLevel TelemetryLevel { get; set; } = TelemetryLevel.Summary;
        public IProgress<SceneLoadProgress>? Progress { get; set; }
    }

    /// 要求が Ready に達しないと確定した。End は確定した終わりの理由（ReachedReady は常に false）。
    /// CleanupFailure が null でなければ、回収の中で実体の解放が投げ、個体は終わっていない（WhenEnded は未完了。T18・T23。SS-2 まで既知の制約）。
    /// 「Ready の個体を得られなかった」の共通の基底（P2）。catch 1 つで NotReady と Rejected を受けられる。
    public abstract class SceneAddException : Exception { public SceneAddOutcome Outcome { get; } }
    public sealed class SceneNotReadyException : SceneAddException
    {
        public SceneEnd End { get; }
        public ISceneInstance? Instance { get; }
        public Exception? CleanupFailure { get; }
    }
    /// 個体の service が公開されていない（公開の前に撤去・失敗が始まった、または公開が終わった）。理由は Instance.WhenEnded で読む。
    public sealed class SceneServiceUnavailableException : InvalidOperationException { public ISceneInstance Instance { get; } }
    public sealed class SceneRequestRejectedException : SceneAddException { public SceneRejectReason Reason { get; } }
}
```

- **SceneBase への注入。** `protected IScenes Scenes`、`protected ISceneInstance Self`、`protected ISceneInstance? ParentScene` を足す。加えて、SS-3 まで Game の追跡の code が使う旧い口として `protected ISceneOperations SceneOperations` と `protected ISceneVolumeQuery SceneVolumes` を注入する（今は Director の具象からしか届かない口で、downcast を消すため。`SceneOperations` は SS-3 で backend を新しい入口の上へ移した後に消すかを決める）。constructor と `ISceneFactory` は変えず、Director が登録の直後に internal の bind で入れる（`BindAssets` と同じ時点）。test の偽の Director が作る個体は注入されず、読むと `InvalidOperationException`。`SceneController`・`SceneQuery` は互換として残す。
- **`IScenes` に入れない物**（G11）: 空間政策の体積（`ISceneVolumeQuery`）と、content の記録（`GetContentLoadRecord`）。変わる理由が寿命の操作と違う。体積は上の `SceneVolumes` で渡し、content の記録の読み口は Editor の probe だけが使うので SS-5 の C（実体の出し入れ）の境界で決める（program §8 の「記録の読み口を interface へ出す（SS-1）」は SS-5 へ移す）。
- **表示の引数を新しい入口に持たせない**（C8）。表示が要る呼び手は SS-4 まで旧い入口を使う。新しい入口が遷移計画（`CreateTransitionPlan`）を起動しないのも同じ理由（§4.11）。
- **引数の誤り**（null、存在しない名前、直接の子でない名前）は同期の `ArgumentException`。発行の前の誤りで、要求ではないからである（PR #285 の null と同じ）。**この Director が作っていない個体**（別の Director の個体、Game や test の偽の実装）を `AddChild` の親や `Remove` の対象に渡した時も同期の `ArgumentException` で、名前で引き直さない（E5。個体の具象は internal で、Director は自分の台帳の物かを参照で確かめる）。
- **`SceneLifetime.cs` の comment**（「呼び手から SceneBase や Unity の物へ逆に辿れる参照は持たない」）は、「service の公開の間だけ `TryGetService` で辿れる。撤去の開始で外す」に改める。旧い `BeginAdd` の `Target` を `ISceneInstance` へ cast しても、公開の間の外では SceneBase に届かない。

### 4.3 非同期の操作と寿命の契約

**要求と個体の関係**

```text
Scenes.Add(id, ct) ─受理（発行の呼び出しの中で同期に決まる）─▶ SceneRequest
                                                              ├─ Instance: ISceneInstance（世代）
                                                              └─ await: Ready → Instance / 取り下げ → OCE / 未達 → SceneNotReadyException
ISceneInstance の節目:  受理 ─▶ 登録 ─▶ 締切（その個体の Unity ロードの開始）─▶ Stable（service の公開）─▶ Ready ─▶ 撤去の開始 ─▶ Ended
                         └───────── どこからでも Ended（Withdrawn / Failed / Removed / ParentRemoved / DirectorClosed）へ
```

- **受理は同期**（SS-0 で確定）。(1) 同じ名前の個体が生きていて撤去・取消に進んでいなければ合流する。(2) 進んでいれば、旧い個体の通過を待つ**新しい世代**を作る（参照は今作る）。(3) 無ければ新しい世代を作る。同じ名前の新しい世代を待つ要求が既にあれば、それに合流する。参照は受理の時に作り、登録の時に組（`ScenePair`）へ結ぶ。
- **生成の実行者は世代である**（A2 の阻害の指摘 G1 への答え）。今は要求の flow が、祖先・対象・NA / IA の子の手順を自分の token で実行し、取消の掃除と失敗の回収も自分が作った組（`newlyCreatedScenes`）の単位で行う。SS-1 は、新しい世代の手順（PreLoad から Ready まで）を **Director が世代ごとに起動する flow** で実行し、要求の flow はそれを待つだけにする。
  - 取消の source（今の `LoadCts`）は世代の物にする。要求の token は、その要求の需要を外すだけで、世代の取消は需要が 0 になった時に Director が発火する（§4.4）。
  - 要求の完了は世代の flow の完了から切り離す。自分の token で取り下げた要求は、**取り下げの時点で** OCE で完了する（共有の祖先の hook が戻るのを待たない）。
  - 取消の掃除と失敗の回収の範囲は「需要が 0 になった世代」と「失敗した世代と、その世代のためだけに作られた Ready 前の世代」に限る（`newlyCreatedScenes` の持ち主を要求から世代の台帳へ移す）。他の需要が残る共有の祖先は、兄弟の失敗で消さない（G1 の順序 b）。
  - 旧い入口の要求も同じ世代の flow を待ち、戻り方だけを写す（§4.10）。
- **締切は NA の群ごと**（G2 を D1 で改めた）。**NA の群** は、親の無い世代（root。LoadType が NA でもよい。SampleGame の OutGameScene は NA の root）、または LoadType が NA でない世代（OnDemand・IA の子）を根に、その NA の子を推移的に含む世代の集まりである（NA の子は親の手順の中でロードされ、親の Ready は NA の子の Ready を前提にするので、別々には決められない）。群の根の Unity ロードが始まった時（根の状態が `Loading` に入る時）に、群の全部が締切を越え、群の取消の source を外す。誰の要求の flow がロードを始めたかに依らない。Unload の「窓の中か外か」の判定もこの印で行う。NA の子については今の要求ごとの PoNR と同じ振る舞いになる。
  - 群の需要は根の需要とする（NA の子への要求の閉包は必ず根を含むので、群の全部の需要は根の需要に含まれる）。
  - 群の根でない NA の子への撤去（`Remove(N)`・保留）は、群の締切の前でも群を取り消さず、群の Ready の後に行う（G7 (b) と同じ規則。親の `OnLoaded` は NA の子が居る前提）。群の需要が 0 なら、群ごと §4.6 の規則に従う。
- **Ready の成立点**（G4 で狭めた）。その個体の `OnStabled` が例外なく戻り、**その時点で**、撤去の所有が無く（`Claim == null`）、辞書のその名前の組であり（`IsCurrent`）、閉鎖されていない時に、Ready に達する。満たさなければ Ready に達しない（`WhenReady` は false、`ReachedReady` は false、Ready の通知を出さない）。保留・回収の予約（撤去の所有ではない印）は Ready を妨げない。`afterOnLoadedTask`・Hide・遷移計画は個体の手順ではなく、旧い要求の後処理である（含めない）。Update の活性化・入力・描画の開始も含めない（program §4.2）。
  - 例: `HomeScene.OnStabledImpl` は `SceneFlow.EnterInGame`（`SwitchScene("OutGameScene", "InGameSession")`）を await する。（V3-2 の Player ではこの直後に `TitleScene` が `Unloading → Loading` の Error を 1 行出した。原因は「スタート」の処理が 2 回走り、2 本の `SwitchScene(Title→Home)` が重なった事で、後から Home へ進んだ 1 回目の flow の旧い `AddScene("HomeScene")` が、撤去の始まった祖先の下へ受理された T13 の形である。この Home の形だけでは起きない（M10c）。§5.1 の「凍結の前の実測の取り直し」。）その中で祖先 OutGameScene の撤去が Home を 3 相で外し、Home の `Ended` が決まった後に `OnStabled` が戻る。Home は Ready に達しない（G4）。`ResultScene.OnStabledImpl` も同じ形。
- **受理を閉じる印と撤去の所有を分ける**（E2）。`IsClosing` は「この世代への新しい合流を受けない」印で、`Remove`・親の撤去・回収の予約の確定・閉鎖・取消の決定が**同期に**立てる。立った後の同じ名前の Add は、T5 と同じく旧い世代の通過を待つ新しい世代を作る（`AddChild` でこの世代を親に指せば `ParentLeaving`）。撤去の所有（`Claim`）は、実際に撤去の手順を始める時に取る物で、Ready の前の世代には取らない（締切の後の `Remove` は印だけを立て、所有は Ready の後に取る。T9）。Ready の成立の条件の `Claim == null` は所有を見るので、印だけの `Remove` は Ready を妨げない。`OnStabled` の中の祖先の撤去が自分を外す場合（G4）は、所有が立つので Ready に達しない。
- **Ready の公開の順**（G5・E2）。`OnStabled` が戻ったら、外部の code（購読者の callback、UniTask の継続、Game の hook）を 1 つも呼ばない同期の区間で、次を**確定**する。
  1. 上の条件で Ready を固定する（`HasReachedReady`）。
  2. 保留・回収の予約・需要 0 の印を判定し、撤去を決めたら `IsClosing` を立てる（ここで T4 の「新しい需要で印を解く」窓が閉じる）。
  3. その個体を待つ全部の要求の結果を Ready に固定する（`Status = Ready`）。固定した後、要求の token の取消は何もしない（T6）。
  その後に、確定した結果の**観測**として次を行う。
  4. `SceneEventType.Ready` を通知する。
  5. `WhenReady` と要求の完了の source を完了させ、継続を走らせる。
  6. 2 で決めた撤去を、Ready の手順の外の flow として始める（手順の中で await しない）。NA の子の撤去は、親が Ready に達するか終わるまで遅らせる（親の手順は NA の子が居る前提で `OnLoaded` を呼ぶ。G7 (b)）。
  **どの決着でも同じ規則**（P1）。取り下げ・取消の決定・失敗・拒否・閉鎖で要求を完了させる時も、先に世代の印（`IsClosing`・予約）と需要を確定し、その後に要求の完了の source を完了させる。例: `catch (OperationCanceledException) { Scenes.Add("Stage"); }` の Add は、取消を決めた世代に合流せず新しい世代になる（T5・AC5-f）。
  結果の固定（1〜3）と継続の実行（4〜5）を分けるので、4〜5 の中から同期に再入した操作は、確定した結果を変えない（T24〜T27）。大がかりな scheduler や再入の検出は作らない。旧い入口の要求も 3 で同じく固定し、後処理（`afterOnLoadedTask`・Hide・保留の Ended の待ち）は 6 の後に旧い要求の flow が行う。
- **要求の結果は `WhenReady` と同じ**（G5）。Ready に達したら、その後すぐ撤去が続く場合も、要求は個体を返す（撤去は `WhenEnded` で読む）。Ready に達しない事が確定した時だけ `SceneNotReadyException`。だから `SceneNotReadyException.End.ReachedReady` は常に false である。
- **失敗の回収が解放で投げた時**（E3。T23）。生成が失敗した世代の要求と `WhenReady` の待ち手は、回収の試みが終わった時（成功・失敗のどちらでも）に結果を固定する（今の旧い Add も回収の後に元の例外を投げるので、戻る時点は今と同じ）。回収が成功すれば `SceneNotReadyException`（`End` = `Failed`、`Failure` = 元の例外、`CleanupFailure` = null）で、`WhenEnded` も完了する。回収の中で実体の解放が投げれば、`SceneNotReadyException` の `Failure` に元の例外、`CleanupFailure` に解放の例外を入れ、`WhenReady` は false で完了し、`WhenEnded` は**完了しない**（正常な Ended を偽らない。SS-2 まで既知の制約）。旧い入口の要求は元の例外を今と同じ型で受ける。失敗は Director のログに元の例外と解放の例外を 1 回ずつ出す。
- **生成の失敗の回収の中の片付けの hook の例外**（revision 13。owner 承認 2026-12-16）。
  1. 生成の失敗の回収の中では、片付けの hook（`PreUnload`・`AfterUnload`）の例外をログし、その個体も兄弟も親も止めずに最後まで外す。投げた hook はもう呼ばない。
  2. 失敗した親の部分木にある正常な子は、今までどおり一緒に外す（`ParentRemoved`）。
  3. 要求が受け取るのは、今までどおり元の失敗の例外。片付けの hook の例外はログだけに出す（identity・個体の連番・hook の名前を付ける。新しい telemetry の schema は作らない）。
  - **受け入れる損失:** 投げた hook の残りの処理は実行されないので、その Scene が自前で確保した物は漏れ得る。Unity の Scene の解放と、Framework が管理する asset の解放（`ReleaseScene`）・`Dispose`・辞書と寿命の台帳の更新までは進める。`Ended` は利用者の独自の資源が全部解放された証明ではない。
  - **個体ごとの完了の条件:** Unity の Scene の unload・Framework の asset の解放・SceneBase の破棄・辞書と寿命の台帳の更新が正常に済んだ個体だけを終端として公開する。実体の解放（Unity の Scene の unload）が投げた個体は終わったと報告しない（T18・T23 のまま）。Framework 自身の後始末（`ReleaseScene`・`Dispose`）の例外は hook の例外として握らない。
  - **例外を受ける範囲:** hook 本体の呼び出しと await だけ。閉鎖の確認と正規の遷移（`PreUnloading → PreUnloaded`、`AfterUnloading` からの解放と `Dispose`）は通す。Director の閉鎖の後の例外は握らない（hook が投げた `ObjectDisposedException` と閉鎖は型では区別できないので、閉鎖の状態で見る）。ViewOut・状態の通知・Framework の内部処理の例外は対象外。
  - **規則を当てる撤去:** 生成の失敗の回収が外す個体（失敗した群の member、その回収の撤去・取消の掃除が外す子孫、回収が Ready の後の撤去を予約した別の群の子）に、個体の印（`FailureReclaim`）で持たせる。撤去が非同期に引き渡された先（ロード中だった IA の子が Ready に達して自分で始める Ready の後の撤去を含む）まで印で保つ。`ParentRemoved` や Director 全体の印では決めない（通常の親の `Remove` も同じ予約を使い、並行する無関係な `Remove` に漏れるため）。
  - **3 相の境:** 回収の中も、兄弟の ViewOut・PreUnload が全部済むまで Unity の Scene を外さない。ある相で失敗した個体（実体の解放の失敗など）だけを次の相から外し、正常な兄弟は先へ進める。根からの再試行・中断の記録の引き継ぎは持たない。
  - **回収の前に止まっていた撤去:** 既存の所有者の終わりを待ってから引き取る。`PreUnloading`・`AfterUnloading` に止まっているのは、その hook が呼ばれて投げた個体なので、hook を呼び直さずに正規の遷移・解放・`Dispose` へ進める。まだ呼んでいない後の相の hook は 1 回呼ぶ。汎用の進捗の台帳は作らない（今の状態で区別する）。
  - **対象外:** 通常の `Remove`・Unload の hook の失敗の扱い（SS-2 で扱う）。その再開（`ResumeUnloadFromCurrentState`）は変えない。止まった後の個体の扱いだけは、次の段（revision 14）で決める。
- **通常の撤去・取消の掃除が例外で止まった個体**（revision 14。owner 承認 2026-12-16）。生成の失敗の回収の外の撤去（新しい `Remove`・旧い Unload・親の撤去）と取消の掃除が例外で止まった時、止まった個体（撤去の所有を取った個体、掃除の群の終わっていない member）は開き直さず、止めた例外を解放の失敗として保存して閉じたまま残す（`IsClosing` は一方向。§4.2）。以後は解放の失敗と同じ扱いになる（E3・AC15。新しい `Remove` の 2 回目は即座に失敗し、同じ名前の新しい Add は `Rejected(ReleaseFailed)`、通過待ちの世代と待っている要求は `CleanupFailure` 付きで決着する）。
  - **対象の例外:** 例外の種類で分けない（撤去の所有の解除と取消の掃除は、止めた例外を区別しない）。子孫の片付けの hook（`PreUnload`・`AfterUnload`）の例外と子孫の実体の解放の例外に加え、**その個体自身の ViewOut の例外**（子が無くても起きる）と、**子孫の列挙の例外**も含む。
  - **新旧の入口の差:** 旧い `AddScene` は個体を返さず、保存した例外を投げる。旧い `UnloadScene` の出し直しは解放の失敗を見ないので、その個体の撤去をやり直す（今と同じ）。新しい `Remove` の 2 回目は即座に失敗する。§4.10 の行。
  - **理由名:** `ReleaseFailed` は、ここでは hook の例外で止まった場合も含む（実体の解放の失敗だけではない）。名前と回復の手段は SS-2 で決める。
  - **撤去の条件:** SS-2 で、revision 13 の規則（片付けの hook の例外はログし、止めずに最後まで外す）を通常の撤去へ広げる時に、この扱いを外す。
- **解放が投げて残った世代への後続の操作**（E3）。その世代への 2 回目以降の**新しい入口の** `Remove` は待たず、保存した解放の例外で即座に失敗する（旧い入口の Unload は失敗させない。今の即座の戻りのまま: `LoadCanceled` では `InvalidOperationException`、`Unloading` では正常に戻る。実測 M9a・M9b）。同じ名前の後続の Add は、旧い世代の通過を待つと止まるので、**世代を作らずに拒否する**（`Rejected`、`ReleaseFailed`。P5）。毎 Tick 出し直す呼び手（`WorldStreamingController`）でも世代とログが増えない（ログは残った世代に 1 回だけ）。解放の失敗より**前に**受理されて通過を待っていた世代も、同じ時点で `SceneNotReadyException`（`Failed`、`Failure` = null、`CleanupFailure` = 保存した解放の例外）で終わる。旧い入口の Add はどちらも保存した解放の例外を投げる（今は止まる。§4.10 の「変える」行）。旧い入口の Unload は今の振る舞いを保つ（下）。再生成を許すか・資源をどう戻すかは SS-2（R2-6）。
  - **今の機構の実測**（凍結の前の実測 M9。§5.1）。回収の中の解放の失敗で残る状態は経路で違う: Unity ロードの後・`OnLoaded` の失敗（取消の掃除）は `LoadCanceled`、ViewIn の失敗（3 相）は `Unloading` に残り、どちらも寿命は終わらない。旧い Add は元の例外で戻る（SS-1 と同じ）。2 回目の旧い Unload は即座に戻る（`LoadCanceled` では `InvalidOperationException`「not active」、`Unloading` では正常に戻るが個体は終わらない）。同じ名前の旧い Add は 60 frame の後も戻らない（止まる）。旧い Unload の即座の戻りは「旧い Unload の即時の戻りを保つ」（§4.10）の中なので変えない。新しい `Remove` はどちらの状態でも保存した解放の例外で即座に失敗する（正常に戻して終わったと誤読させない）。
- **service の公開**（V3、§4.7）。個体が Stable に着いてから撤去が始まるまでの間、`TryGetService<T>` が SceneBase を T として返す。`OnLoaded` と ViewIn の後なので、Scene が `OnLoaded` で作る service は揃っている。公開の終わりで、個体は SceneBase への参照を外す（G9）。
- **今使えるか**は `IsAvailable`（Ready に達していて、撤去・取消が始まっておらず、終わっていない）。名前の query（`Find`、旧い `ISceneQuery`）は「今その名前で生きている世代」を、個体の参照はその個体の節目を答える。
- **Remove の await が正常に戻る事は、その個体が終わった事を表す**（C3）。SS-1 の Ended は、今と同じく `ReleaseScene` の後に辞書から外れた時点（`Unloading.cs:417-452`）なので、正常な撤去では Ended の時に Scene の所有の資源の解放は済んでいる。実体の解放が投げた時は Ended にならない（T18）。正常な終わりの定義の確定は SS-2（R2-6）。閉鎖の後の Remove は `ObjectDisposedException`（SS-0 の K11 (2) と同じ）。
- **待たない呼び手**（C7）。案 B（§4.2）のとおり、`SceneRequest` と `SceneRemoval` は結果を値で持ち、faulted の UniTask を作らない（例外は利用者が await した時に作る）ので、Director は公開の await を呼ばず、UniTask の未観測例外は構造上出ない。失敗は、決着を固定する時に Director の台帳から 1 回だけログする: 生成の失敗（`Failed`）は個体ごとに 1 回、Remove の失敗（T18）は Remove ごとに 1 回、Director のログ（今と同じ `Debug.LogException`。`ILogger<T>` へ替えるのは constructor の署名を変えるので SS-5）に出す。
- **hook の中からの要求の規則**（K5・G4 で狭めた）。hook の中から要求を出す事は許す（今と同じ）。次の 2 つを await しない。どれも停止する（P11、SS-0 の K5）。
  1. 自分の個体の Ready に依存する完了: 自分の子孫の要求の Ready、NA の子から見た親の Ready・service の公開。
  2. **自分がまだ Active でない hook**（`OnPreLoaded`・`OnLoaded`）からの、自分か祖先の `Remove`。C3 の下では、ロード中の自分が Ready に達しないと撤去が終わらない。`OnStabled` からの祖先の撤去の await（Home・Result の `SwitchScene`）は、自分が Active なので 3 相で外れて止まらない（今と同じ）。ただし自分は Ready に達しない（上の成立点）。
  SS-1 は停止を検出する仕組みを作らない（hook の中の await を Framework が観測する手段が無く、外部の呼び手の正当な待ちと区別できない）。止まった時の診断は SS-0 が示した 3 つ（辞書の状態と印、撤去の所有、受理の記録）で足りるので、`osm.scenes` に受理の記録の残数と予約を足す（§4.14）。

### 4.4 生成の需要（R2-1）

- **生成の需要は、Ready の前の世代にだけ意味がある。** Ready の後の個体は、撤去の権限（Remove・親の撤去・閉鎖）でしか終わらない。Ready の後の取り下げは何も起こさない。
- **需要は外部の要求から定義する**（G3。相互参照で定義しない）。受理済みで未決着の外部の要求（新旧の入口のどちらでも 1 つ）は、**必要とする世代の閉包** を持つ: 対象の世代、受理で解決した祖先の世代の列、それらの NA / IA の子孫の世代。ある世代の需要は「その世代を閉包に含む、未決着の外部の要求の数」である。NA の子へ直接 Add した要求 R の閉包は、R の対象（NA の子）と祖先（親）を含む。親への要求 A の閉包は、親と NA の子を含む。A・R がどちらも取り下げれば、どちらの世代の需要も 0 になる（相互に数え合って残る事は無い）。
- **決着の仕方で外し方を分ける**（E1）。
  - **取り下げ・拒否・失敗で決着した要求**は、閉包の全部から直ちに外れる。
  - **成功（対象の Ready）で決着した要求**は、閉包の中で**まだ Ready に達していない世代への需要を、その世代が Ready に達するか終わるまで保つ**（成功した生成に要る祖先と兄弟の手順を完遂させる義務）。例: P の NA の子 N へ名前で直接 Add した唯一の要求 R は、N の Ready で正常に決着するが、その時点で P はまだ Ready の前（P は N の `OnStabled` を待つ）。R は P への需要を P の Ready まで保つので、P は需要 0 で取消・回収の予約に進まず、N も `ParentRemoved` にならない。P が Ready に達した後は、需要は意味を失い（Ready の後の個体は撤去の権限でしか終わらない）、P と N は明示の `Remove` まで残る。
  - これは Ready の後の参照カウントではない。保つのは Ready の前の世代への需要だけで、全部の世代は有限の時間で Ready に達するか終わるので、需要は必ず消える。Game が数えたり手放したりする口は作らない。
  - P が明示の `Remove` か自身の失敗で終われば、保った需要に関わらず N は `ParentRemoved` で終わる（撤去の権限と失敗は需要に優先する）。
- **IA の子** は親の Ready を待たずに読まれるので、親への要求の閉包から外れた後も、「親の世代が生きていて撤去に進んでいない間」は需要を持つと定める（G3）。
- **需要が 0 になった時の扱い**は §4.6 と下の表（締切の前と後で分ける）。締切は NA の群ごと（§4.3、D1）。
- **木が求める子・祖先を、外部の取り下げで止めない。** NA の子へ直接 Add して取り下げても、親への要求が残れば続く。祖先へ直接 Add して取り下げても、子孫への要求が残れば続く。
- **子の生成の失敗。** NA の子が Ready の前に失敗したら、親の生成も失敗する（親の Ready は NA の子の Ready を前提にする）。回収の範囲は、その親の世代の部分木（NA / IA の子。既に Ready の兄弟を含む。理由は `ParentRemoved`）と、その親のためだけに作られて Ready に達していない祖先（需要が 0 になった物）。IA / OnDemand の子の失敗は親に作用しない（今と同じ）。**他の要求の需要が残る祖先と、Ready に達した祖先は残す**。
- **判定は純粋な型に切り出す**（G8）。下の表を internal の静的な型 `SceneDemandPolicy` にし、組の全部を EditMode の表の test（`SceneDemandPolicyTests`）で試す。状態の持ち主（世代の台帳）は Director のままで、判定を適用するのも Director である（持ち主は 2 つにならない）。**この表が正本で、凍結する**（V4）。表の test は関数が表と合う事だけを示す。表が正しいかは AC3〜AC7・AC16・AC18 の実 Director の test が示す。

**`SceneDemandPolicy` の判定の表（正本。単位は NA の群。上の行が優先）**

| # | 閉鎖 | 失敗 | 群の締切 | 根の Ready | 群の需要 | 撤去の印（Remove・親の撤去） | 予約 | 出力 | 終わりの理由 |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 済み | — | — | — | — | — | — | 終える（`DirectorClosed`。固定済みの Ready は残す） | DirectorClosed |
| 2 | — | Ready の前に失敗 | — | 未 | — | — | — | 回収（失敗した世代と、需要 0 になった世代だけ） | Failed（部分木は ParentRemoved） |
| 3 | — | — | 前 | 未 | — | あり | — | 今すぐ取消（`IsClosing`） | Removed / ParentRemoved |
| 4 | — | — | 前 | 未 | 0 | なし | — | 今すぐ取消（`IsClosing`） | Withdrawn |
| 5 | — | — | 前 | 未 | ≥1 | なし | — | 続行 | — |
| 6 | — | — | 後 | 未 | 0 | なし | なし | 続行し、予約を立てる（`IsClosing` はまだ立てない。T4 の窓） | — |
| 7 | — | — | 後 | 未 | ≥1 | なし | あり | 予約を解いて続行 | — |
| 8 | — | — | 後 | 未 | — | あり | — | 続行（`IsClosing` は印の時点で立つ。撤去は Ready の後） | — |
| 9 | — | — | 後 | 達した（公開の順の 2） | — | あり、または予約あり | — | 撤去を決める（`IsClosing`）。撤去は公開の順の 6 | Removed / Withdrawn |
| 10 | — | — | 後 | 達した | — | なし | なし | 載ったまま（以後、需要は意味を持たない） | — |
| 11 | 上のどの行にも当たらない組（例: 締切の後・Ready の前で需要 ≥1・印なし・予約なし、需要 0・印なし・予約あり） | | | | | | | 続行（印と予約を変えない） | — |

入力の定義: 群の需要は §4.4 の閉包で数えた根の需要（成功した要求が保つ需要（E1）と IA の子の規則を含む）。撤去の印は群の根への物（根でない NA の子への印は 8・9 と同じく群の Ready の後に、その子だけに当てる）。旧い入口の要求の token は締切の後は需要を外さない（§4.10、D2 a）。
- **Game の側の API は増やさない。** 需要は Framework の中の数え方で、Game が数えたり手放したりする口は作らない。

### 4.5 要求の取消・合流・失敗・競合の振る舞い（新しい入口）

| # | 場合 | 要求の結果 | 個体の結果 |
|---|---|---|---|
| T1 | 唯一の要求が締切の前に取り下げ | 取り下げの時点で OCE | 取消の掃除で終わる（`Withdrawn`、未 Ready） |
| T2 | 唯一の要求が（群の）締切の後・Ready の前に取り下げ | 取り下げの時点で OCE | Ready まで進み、Ready の後に Framework が撤去する（`Withdrawn`、Ready 済み）。印は §4.3 の公開の順の (2) まで解ける（T4） |
| T3 | A・B が合流、A が取り下げ | A は OCE、B は Ready の個体 | 続く。先発か後発かに依らない。A の flow が共有の祖先の hook を待っていても、A の OCE は待たない |
| T4 | T2 の印の後、Ready の判定の前に新しい Add | 新しい要求は同じ個体の Ready を受ける | 印を解き、撤去しない |
| T5 | T1 の取消を決めた後に新しい Add | 新しい要求は**新しい世代**に作用する（旧い世代の通過を待つ） | 旧い世代は取消の掃除で終わる。取消を決めた世代には合流させない |
| T6 | Ready の後に取り下げ | 要求は既に正常に戻っている（token は何もしない） | 変わらない |
| T7 | Ready の前に個体の手順が例外 | 全員が `SceneNotReadyException`（`Failed`、`Failure` に元の例外） | 回収（今の 3 相か取消の掃除。状態で選ぶ）。部分木は `ParentRemoved`。回収の中の片付けの hook の例外はログして止めない（revision 13。§4.3） |
| T8 | Ready の前に Remove（群の締切の前） | `SceneNotReadyException`（`Removed`） | 取消の掃除。群の根でない NA の子への Remove は群の Ready の後に撤去（T29） |
| T9 | Ready の前に Remove（締切の後） | Ready の個体（要求の結果は `WhenReady` と同じ。G5） | Ready まで進めてから撤去（`Removed`、Ready 済み）。Remove の待ちは Ended まで |
| T10 | Ready の通知の中で同期に Remove | Ready の個体 | Ended が続く |
| T11 | 親の撤去がロード中の子を見つけた | 締切の前: `SceneNotReadyException`（`ParentRemoved`）。後: Ready の個体 | 締切の前は取消の掃除、後は Ready の後に撤去（今の回収の予約）。親の Remove が子の終わりを待つかは SS-2 |
| T12 | 親を指した Add、親が撤去を始めた後 | `Rejected`（`ParentLeaving`）、`Instance` は null | 作らない |
| T13 | 名前だけの Add、親が撤去を始めている | **SS-1:** 閉じ始めた親に結ばれ、子は Ready に達しない。新しい入口は `SceneNotReadyException`（`ParentRemoved`。P6）、旧い入口は今と同じ型（`InvalidOperationException`）。親を作り直さず、子は残らない。今の「内部の状態遷移の失敗」（SS-0 の B3）を再現する事は求めない。SampleGame で起きる例: V3-2 の `Title → Home 失敗`（重なった 2 本の `SwitchScene(Title→Home)` の後の方の Add。§5.1）は旧い入口なので SS-1 の後も `InvalidOperationException` のまま残る。**SS-2 の後:** 親が去るまで待ってから次の世代の祖先を作る（SS-0 の P3） | 子は作らないか、作っていれば回収。直すのは C6 の一部として SS-2 |
| T14 | Director の閉鎖（受理の後のどこでも） | `ObjectDisposedException` | `DirectorClosed`。Ready を報告しない |
| T15 | 閉鎖の後の発行 | `Rejected`（`DirectorClosed`）、await は `ObjectDisposedException` | 作らない |
| T16 | Remove の待ちを取り消す | 待ち手は OCE | 撤去は最後まで進む |
| T17 | 既に Ready の個体へ Add | 即座に Ready の個体（同じ参照） | 変わらない |
| T18 | 撤去の中で Unity の unload（実体の解放）が例外 | `Remove` はその例外で失敗する（SS-0 の K11 (1)） | 終わらない（`Unloading` のまま残り `Ended` も来ない。SS-0 の B7）。Removed とは報告しない。終端の理由と同じ名前の再生成の可否は SS-2（R2-6） |
| T19 | 共有の祖先 S を作った A の対象が Ready の前に失敗、B が S を求める | A は `Failed`。B は S の上で続く | S は消えない（B の需要が残る。G1 の順序 b） |
| T20 | A が S を作り、B が先に S の Unity ロードを始めた後に A が取り下げ | A は OCE | S は締切を越えている（群ごとの締切）ので取り消さない。B の需要で続く（G2） |
| T21 | 対象の祖先が、締切の後の対象の Ready の前に保留の消費で外れた | 対象が締切の前: `SceneNotReadyException`（`ParentRemoved`）。後: Ready の個体 | 祖先の撤去が対象を回収する（G7 (c)） |
| T22 | `OnStabled` の中で自分が撤去された（Home の形） | 自分を対象にした新しい要求は `SceneNotReadyException`（`Removed` か `ParentRemoved`） | Ready に達しない。旧い要求は**今と同じく正常に戻る**（実測 M10a・M10b。祖先が先に載っている場合と自動生成の場合のどちらも、旧い `AddScene(C)` は例外なく戻り、`OnStabled` の中の `UnloadScene(R)` も正常に戻り、C と R は `Removed` で残らず、error の log は 0。code の読み（`Loading.cs:844`・`:383-423`）と合う）。V3-2 の Player の Error はこの形ではなく T13 の形（§5.1） |
| T23 | 生成の失敗の回収の中で実体の解放が例外（E3） | 全員が `SceneNotReadyException`（`Failure` = 元の例外、`CleanupFailure` = 解放の例外）。`WhenReady` は false | 終わらない（`WhenEnded` は未完了。SS-2 まで既知の制約）。残る状態は経路で `LoadCanceled` か `Unloading`（実測 M9）。2 回目の `Remove` は解放の例外で即座に失敗、同じ名前の後続の Add は世代を作らず `Rejected`（`ReleaseFailed`）、通過を待っていた世代は `CleanupFailure` 付きで終わる（旧い Add はどちらも解放の例外。今は止まる）。旧い Unload は今の即座の戻りのまま（§4.3） |
| T24 | Ready の通知・要求の継続の中で、その要求の token を同期に取り消す（E2） | 要求は Ready の個体（結果は通知の前に固定済み） | 変わらない（T6 と同じ） |
| T25 | 需要 0 で撤去を決めた個体の Ready の通知の中で、同じ名前を同期に Add（E2） | 新しい要求は**新しい世代**（`IsClosing` は通知の前に立っている）。旧い世代の Ended の後にロードする | 旧い世代は撤去される。T4 の窓は閉じている |
| T26 | Ready の通知の中で同期に `Remove`（E2。T10 を細かくした） | 要求は Ready の個体。`Remove` は Ended まで待つ | 公開の順の 6 の後に撤去する（Ready の手順の中では始めない） |
| T27 | Ready の通知の中で Director を閉鎖（E2） | Ready に固定済みの要求は Ready の個体。固定していない要求（他の個体の要求）は `ObjectDisposedException` | `DirectorClosed`。Ready は取り消さない（`ReachedReady = true`） |
| T28 | P の NA の子 N へ名前で直接 Add した唯一の要求が成功（E1） | 要求は Ready の N | P は Ready まで進む（R が P への需要を P の Ready まで保つ）。P と N は明示の `Remove` まで残る |
| T29 | NA の子 N を持つ P への唯一の要求を、P の Unity ロードの間に取り下げ（D1） | 取り下げの時点で OCE | 群 {P, N} が締切の後なので、P と N は Ready まで進み、Ready の後に `Withdrawn` で撤去。失敗のログ 0。N を先に取り消さない |
| T30 | 旧い Add（締切の後のロード中）→ 旧い Unload（保留）→ 同じ名前の Add（D2 c） | 3 つ目は**次の世代**の要求（旧い入口は次の世代の Stable の後に正常に戻り、`Target` は次の世代） | 保留は同期に `IsClosing` を立てる。旧い世代は Ready の後に撤去 |
| T31 | 名前だけの Add が祖先 P を自動生成し、P の Unity ロードの間に対象 C を旧い Unload（D2 b） | 旧い Add は正常に戻る（窓の中の Unload と同じ。今と同じ戻り方） | C は自分の群の締切の前なので窓の中: 取消（stage `CancelRequested`）、`CancelCleanedUp`。C の `Added`・`OnStabled` は走らない（今は保留で Stable の後に撤去） |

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

- **今の順を変えない。** NA の子の手順（`OnStabled` まで）は、親の `Initialize`・`OnLoaded` より前に終わる（`Loading.cs:781-818`）。親の Ready は NA の子の Ready を前提にする。だから NA の子の hook の中で親の Ready・service を await すると循環する（R2-4。SS-0 の K5 (1) で停止を観測）。順を変えると、親の `OnLoaded` で子の root の物を引く既存の Scene を黙って壊すので、変えない。
- **3 つを分ける**（A2 の代替構成の V3 を採った）。

| 節目 | 誰が決めるか | いつ立つか | 読み方・待ち方 |
|---|---|---|---|
| service の公開 | Framework | 個体が Stable に着いた時（その個体の `OnLoaded` と ViewIn の後）から、撤去が始まるまで | `TryGetService<T>`・`WaitService<T>`・`IsServicePublished` |
| 個体の Ready | Framework | `OnStabled` の後（§4.3 の成立点） | `WhenReady`、Add の await |
| Game の準備（WorldReady 等） | Game | 季節と源流のセルが揃った時（`SessionSeasonController`） | Game の service の API（`WaitUntilWorldReady`） |

- **公開を Stable に置く理由。** OnDemand の子の手順は、祖先が Active（Initializing / Stable）になった後に始まる（`Loading.cs:368-378`・`:719-723`）。親の Stable は OnDemand の子に依らないので、OnDemand の子は hook の中で親の `WaitService` を await してよい（止まらない）。親の `OnStabled` の中から子の Add を起動する今の書き方（`InGameSessionScene.cs:149-153`）も止まらない。公開を Ready に置くと、この 2 つが止まる。
- **同期の `TryGetService` が true と言える範囲**（E4）。親が Stable に着いた後に受理された OnDemand の子の hook の中だけ。親が Initializing（ViewIn の gate の中）の間に受理された子は、hook の時点で公開の前でありうるので、`WaitService` を使う。親の Stable が OnDemand の子を待たない事は、凍結の前の実測 M8 で確かめた（§5.1。親の ViewIn を止めて Initializing の間に受理した子は、PreLoad / OnLoaded の hook の中で親の Stable を待っても止まらず、親は子より先に Stable と `Added` に着く。子の UIView の有無に依らない）。`SceneBase` がある限り返す（今の `GetLoadedScene`）と、P8 の「いつ使えるか」が曖昧なまま残る。
- **規則。** 子が親の service を使うなら、公開の後に使う。NA の子は、hook の中で親の公開を待たず、hook から戻った後の**継続**で `WaitService` を待つ（子の Ready を妨げない）。
- **PlayerScene の書き方**（§4.16 の UC-g）。今の polling（`UniTask.WaitUntil(() => TryResolveSessionServices() != null)`）は `await ParentScene!.WaitService<IInGameSessionServices>(ct)` に替わる。`OnStabledImpl` から Forget で起動する今の構造は保つ。
- **反例（これは停止する）:** NA の子の `OnLoadedImpl` / `OnStabledImpl` の中で `await ParentScene!.WaitService<...>()` か `await ParentScene!.WhenReady` と書く。子の hook が戻らないので子は Ready に達せず、親は `WaitLoadChildScene` で子を待ち続ける。この反例を test にはしない（「止まったまま」を有限時間で見るだけで、判定の重さに見合わない）。05-scene の規則と §4.3 の診断で扱う。
- **InGameUI は変えない。** NA の子の `InGameUI` は、親の `OnLoaded` より前の自分の `OnStabled` で、旧い `SceneQuery.GetLoadedScene` から親の object を取り、中身は HUD の polling の更新で null を許して読んでいる（`InGameUI.cs:56-73`・`:93-104`）。新しい `TryGetService` はこの時点で false を返す（公開の前）。InGameUI は SS-1 では旧い口のままにし、移すなら `WaitService` の継続に替える（SS-3 の候補）。
- **一般の service-ready の仕組みは作らない**（R2-4 のとおり必須にしない）。公開は Stable と同じ時点で、新しい節目を Scene に書かせない。

### 4.8 Scene の名前と個体の区別

- 名前は定義（`SceneResource`）を指し、時間の上で 1 対多の個体がある。個体は参照の同一性で区別し、`Sequence` は観測のためだけに出す。
- 同じ名前の個体は同時に 1 つだけ辞書にある（C10）。ただし旧い個体の撤去の通過を待つ間は、旧い世代（撤去中）と新しい世代（受理済み・未登録）の 2 つの参照が同時に存在する。`Find` は新しい世代を返す（Add が合流する相手と同じにする）。旧い `GetLoadedScene` は今と同じく撤去中の個体を返さず、未登録の世代も返さない（`SceneBase` が無いから）。
- `AssetOwner.Scene(名前)`、UI、VFX、Update の gate が名前を key にする前提（program §2.6）は変えない。だから同じ名前の新しい世代の登録は、旧い世代の辞書からの除去を待つ（今と同じ）。

### 4.9 親の個体に束縛した子の操作

- `AddChild(parent, id)` は、`id` が `parent.Identity` の直接の子である事を同期で確かめる（違えば `ArgumentException`）。孫は中間の個体を親にして出す（A2 の代替構成の「子孫を許す」は採らない。中間の世代を Framework が暗黙に作ると、親の個体の参照の意味が名前だけの Add と同じに戻る）。
- **親が受理の時に Active でない時**（G12、D2 d）。親が撤去・取消に進んでいなければ受理し、子の生成は**親の `OnStabled` が戻るまで**待つ。今の名前だけの Add が祖先を自動生成する・祖先のロードに合流する時の順（子の Unity ロードは祖先の `OnStabled` の完了の後。`Loading.cs:368-381`・`:726-730`・`:844`）と同じで、親子のロード順を変えない（I3）。親が受理の時に既に Active（Initializing / Stable）なら、今と同じくすぐ始まる（`:719-723`。実測 M8 の形）。親が `OnStabled` を戻す前に終われば、子は `ParentRemoved` で終わる。親の hook（`OnStabled` を含む）の中でこの要求を await すると停止する（§4.3 の規則 1）。OnDemand の子の開始を親の Stable に揃える案（独立設計レビューの案 C）は採らない（親の ViewIn の間に出した子の開始が今より遅れる）。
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
| `OnStabled` の例外の後に個体が Stable のまま残る | **変える**（回収する。要求は今と同じ例外） | O-2・C4（N5）。§2 の 3 件のうち 2 件の言明を書き直す |
| 保留の消費が「その組を対象にした Add」に依る | **変える**（個体の Ready で消費。IA の子と祖先の既知の不具合を閉じる） | O-2（N4）。§4.12 で SS-2 から SS-1 へ移す |
| `afterOnLoadedTask` の例外で要求は失敗、個体は残る | **保つ**（要求ごとの後処理は個体を終わらせない。C4） | — |
| 保留のある個体で、旧い Add の `afterOnLoadedTask` と Hide が撤去の**前**に走る（今は Stable → 後処理 → Hide → 保留の撤去の順。`Loading.cs:381-407`） | **変える。** 保留の撤去は個体の Ready で始まるので、後処理と Hide は撤去の開始の後に走る（旧い要求が戻るのは今と同じく撤去の Ended の後） | 保留の消費を個体へ移す事（§4.11）の帰結（G7 (a)）。`afterOnLoadedTask` の本番の呼び手は 0、Add の表示の本番の呼び手も 0（`SwitchScene` の中の Add は表示なし）なので、影響は test だけ |
| 合流者の token は使われない（SS-0 の K7） | **変える。** 合流者の token も、締切の前は、その合流者の需要の取り下げとして効く（締切の後は下の D2 a の行と同じく無視） | N3。今の無視は、先発の flow が全部を実行する構造の副作用 |
| `SceneOperation` の `Request`・`Target` は 1 回しか待てない | **緩める**（何度でも待てる） | 要求ごとの完了の source を持つので、費用なく緩められる（A2 の代替構成） |
| 遷移計画（`CreateTransitionPlan`）を Add が起動する | **保つ（旧い入口だけ）。** 個体ごとに 1 回、その個体を対象にした旧い要求があれば Ready の後に解釈する。新しい入口は起動しない | §4.11 |
| `BeginAdd` の `Target` は登録された個体だけ、未成立なら null | **保つ。** 受理で作った世代でも、登録の前に終われば null を返す | `DistanceSceneOperations` の数え方 |
| `ISceneLifetime.Ended` の 3 値 | **保つ。** `ISceneInstance` が継ぎ、`SceneEndReason` から写す（Removed・ParentRemoved・Ready の後の Withdrawn → `Removed`、締切の前の Withdrawn・Failed の取消の掃除 → `CancelCleanedUp`、Failed の 3 相 → `Removed`、閉鎖 → `DirectorClosed`。写しは掃除の経路で決める） | — |
| 旧い Add の token を締切の後に取り消すと無視され、Add は正常に戻り、個体は残る（SS-0 の B6。D2 a） | **保つ。** 旧い入口の要求の token は、対象の群の締切の後は需要を外さない（その要求は成功まで需要を保つ）。新しい入口の token は締切の後も取り下げとして効く（T2） | SS-0 の B6（締切の後の Add の取消は無視され、Add は正常に戻り、個体は残る）が今の振る舞い。旧い呼び手の戻り方を SS-4 の前に変えない。新しい test `LegacyCancelAfterPoNR_Ignored_InstanceStays` が言明する |
| 名前だけの旧い Add が祖先を自動生成し、祖先のロード中に対象を旧い Unload すると、保留（stage `Deferred`）になり対象は Stable の後に撤去（D2 b） | **変える。** 対象は自分の群の締切の前なので窓の中: 取消（`CancelRequested`）、`CancelCleanedUp`、`Added` と `OnStabled` は走らない。旧い Add は窓の中の Unload と同じく正常に戻る（T31） | 締切を群ごとにする事（D1）の帰結。`SceneDirectorConcurrentAddSceneTests.Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges` の言明（Add は戻る、対象は残らない、保留は残らない、共有の親は残る）は変わらず通る（comment の「PoNR 通過済み」だけ直す）。stage の値を言明する test は無い（§2） |
| 旧い Add（締切の後）→ 旧い Unload（保留）→ 同じ名前の Add は、先発に合流し、撤去の後に個体なしで正常に戻る（`CanJoinAdd`・`IsLeaving` が保留を見ない。D2 c） | **変える。** 保留も同期に `IsClosing` を立て、3 つ目は次の世代の要求になる（T30） | 1 つの個体の規則は 1 つ（撤去を頼んだ入口で分けない）。保留の後の同じ名前の Add が、撤去される個体に合流して個体なしで成功する事が無くなる（`WorldStreamingController` は先発の Add が戻るまで同じセルを出し直さないので、今の距離の政策はこの順序を作らない。`IssueRemove` の comment）。この順序を言明する既存の test は無い（§2） |
| 窓の中（群の締切の前。N の PreLoad の間）に NA の子 N を旧い Unload すると、N の `LoadCts` が要求の linked CTS そのものなので（`Loading.cs:634-637`・`:676-682`）、要求の全部が取り消され、P と N は取消の掃除で終わり（stage `CancelRequested`）、旧い Add は個体なしで正常に戻る（独立設計レビュー 2 回目の N3） | **変える。** 群は取り消さない。P と N は Ready に達し、N だけが群の Ready の後に外れる（保留）。P は載ったまま残り、旧い Add は正常に戻る | §4.3 の「群の根でない NA の子への撤去は群の Ready の後」。NA の子の撤去が親の要求を消す今の振る舞いは、取消の source の共有の副作用 |
| 親の撤去が、窓の中でロード中の子（Distance の回収の 3 件。子の PreLoading・PreLoaded の通知から親を外す）を見つけると、取消は無視されて子は Stable に達し、回収の予約で撤去され、子の `OnStabled` の例外は旧い Add に届く | **変える**（revision 12）。T11 どおり子は取消の掃除で終わる（`Added` 0、`CancelCleanedUp` 1）。`OnStabled` に届かないので例外は無く、旧い Add は正常に戻る | T11・N4。§2 の 12 行目と「言明が逆になる test」の 4 件目 |
| 名前だけの Add が祖先を自動生成・合流する時、子の手順は祖先の `OnStabled` の完了の後に始まる（D2 d） | **保つ**（新しい入口の `AddChild` も同じ。§4.9） | I3（親子のロード順を変えない） |
| 生成の失敗の回収の中で解放が投げて残った名前（`LoadCanceled` / `Unloading`）への、同じ名前の旧い Add が戻らない（実測 M9） | **変える。** 待たずに、保存した解放の例外で失敗する（新しい入口は世代を作らず `Rejected`（`ReleaseFailed`）、通過待ちの世代は `CleanupFailure` 付きの `SceneNotReadyException`） | E3。無期限に止まる事に頼る呼び手は無い（止まるので頼れない）。test は SS-0 の spike（マージしない）だけが言明している。再生成を許すかは SS-2 |
| 同じく残った名前への旧い Unload が即座に戻る（`LoadCanceled` は `InvalidOperationException`、`Unloading` は正常） | **保つ** | 旧い Unload の即時の戻り（上の行）の中。新しい `Remove` は即座に失敗する（§4.3） |
| 通常の撤去・取消の掃除が例外（子孫の hook・子孫の実体の解放・自身の ViewOut・子孫の列挙）で止まった後、個体は Active に戻り、同じ名前の旧い `AddScene` はその個体を返す | **変える**（revision 14。N6 の例外）。個体は閉じたまま解放の失敗として残り、旧い `AddScene` は保存した例外を投げる。旧い `UnloadScene` の出し直しは解放の失敗を見ないので、その個体の撤去をやり直す（今と同じ）。新しい `Remove` の 2 回目は即座に失敗する（AC15） | 開き直すと、外れた NA の子を欠いた親を生きた個体として返し、失敗が見えなくなる（§4.3）。`IsClosing` の一方向（§4.2）。撤去の条件は §4.3（SS-2 で hook の例外を止めない規則を通常の撤去へ広げる時に外す） |
| `SceneEvent` の既存の型と時点（`Added` は Stable の時点） | **保つ。** `Ready` は新しい値として足す | UpdateSystem の gate、VFX、probe |

**移行の方針**

1. SS-1 で新しい入口を公開し、旧い入口は同じ本体の上の互換として残す（program §10 の 1）。旧い member に「新しいコードは `IScenes` を使う」と XML コメントを足すが、`[Obsolete]` は付けない（test と Game の呼び手が数百あり、警告の量で他の警告を埋めるため。最後の扱いは SS-3 の後に決める。program §10 の 4）。
2. SS-1 で Game が移すのは §3 の 4 か所だけ（downcast、PlayerScene の polling、ダイアログの開閉、`AddAndCaptureStableAsync`）。発行元の移行（距離・companion・Event・源流）は SS-3。
3. 1 つの発行元を移すたびに、その発行元が使っていた Game の待ちを外す（program §10 の 2）。SS-1 で `AddAndCaptureStableAsync` を新しい入口に移すと、そこが登録していた `BindCapturedInstance` の観測は残す（台帳の撤去は SS-3。2 つの追跡を同じ個体に重ねたままの期間は SS-3 まで。重ねても観測するだけなので、個体の規則は変わらない）。
4. 「変える」の 11 行に頼る呼び手と test は §2 の「旧い副作用に頼る test」の一覧を正とし、Phase B で言明を書き直す。

### 4.11 遷移計画の起動と保留の消費（program の SS-1 の依存の判定）

program §9 の SS-1 は「(a) 新しい入口の手順から外し、旧い wrapper の中だけに残す」と「(b) SS-4 のうち計画の起動の分離を先に行う」を比べよと言う。基準は「新しい入口に、Ready の後に同じ Add が個体を外す経路が残らない事」。

- **遷移計画は (a)。** 本番の override は 0（test 2 つ）なので、(b) で SS-4 の一部を先に行っても利用者が居ない。(a) なら新しい入口の要求は Ready で戻り、計画を起動しない。旧い要求は今と同じく計画を待つ。
- **保留の消費は (a) でも (b) でもなく、個体の手順へ移す。** 保留（Unload が締切の後のロード中の相手に立てる印）を「要求した Add」が消費する限り、新しい入口の Add が「Ready の後に同じ Add が個体を外す」経路を持つか、誰も消費しない保留が残る。個体の Ready の直後に Director が消費すれば、外すのは Remove の効果であって Add の効果ではない。消費は Ready の手順の外の flow として始め（手順の中で await しない）、NA の子の消費は親が Ready に達するか終わるまで遅らせる（§4.3 の公開の順、G7 (b)）。祖先が消費で外れた時の対象の要求の結果は T21。これは program が SS-2 に置いた変更（「保留の消費の場所」）だが、C3（Remove は Ended まで待つ）と N4 を SS-1 で成り立たせるのに要るので、SS-1 へ移す（§4.12）。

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
| 締切の後の取り下げは無視され、個体は残る（B6） | 新しい入口は T2（案 α）で直す（AC5-b の不合格例が B6）。旧い入口は保つ（§4.10 の D2 a の行。切替の意味を変えない） |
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

1. 新しい型（`IScenes`・`ISceneInstance`・`SceneRequest`・`SceneRemoval` 他）を internal で置き、世代の台帳を `ScenePair.Lifetime` に結ぶ（振る舞いは変えない）。既存の test が全部通る事を T1 で確かめる。
2. **生成の実行者を世代へ移す**（§4.3。G1）。締切と取消の source は NA の群ごと（D1）。`AddSceneCore` の祖先・対象・子の手順の実行を世代ごとの flow にし、`newlyCreatedScenes` を世代の台帳へ移す。締切を群ごと（群の根の Unity ロードの開始）にする（G2・D1）。旧い入口の戻り方はまだ今のまま写す。既存の test の全部（PR #285 の必須表を含む）が通る事を T1 で確かめる。**ここが最大の変更で、最初の止める点である。** 凍結した条件をこの構造で書けないと分かったら Phase A へ戻す。
3. 需要の判定の純粋な型（§4.4。G8）と、その表の test。
4. 需要と取り下げ（N3・N4、§4.4〜§4.6）、保留の消費を個体の Ready へ（§4.11）。
5. Ready の公開（N1・§4.3 の確定と観測の順、AC20）、service の公開、`SceneEventType.Ready`。
6. 生成の失敗の回収（N5）。言明が逆になる test 3 件の書き直し。
7. 旧い入口を要求ごとの写しに（N6、§4.10）。**2 つ目の止める点:** ここまでで公開の型は internal のまま。旧い入口の AC（AC3〜AC8、AC15〜AC18）を T1 で流す。
8. 公開（`IScenes` を public、SceneBase の注入、`SceneEvent.Instance`、telemetry の連番）。
9. SampleGame の 4 か所の移行（S7）。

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
| I3 同一個体への通常処理で従来の戻り・例外・合流を守る。親子のロード順を変えない | §4.10 の「変える」11 行と「緩める」1 行を除いて保つ。親子の順は変えない（§4.7） |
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
Scenes.Remove(Self);               // hook の外（ボタンの callback）から。SceneRemoval は class なので捨ててよい（Forget 不要。失敗は Director が 1 回ログする）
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
var backend = new SceneDirectorStreamingBackend(SceneOperations, SceneQuery);   // 移行期の注入（§4.2）。IScenes に Volumes を載せない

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

// After: hook の外の継続で、親の service の公開（親の Stable）を待つ。親の Ready は待たない
private async UniTaskVoid BootstrapAsync(CancellationToken ct)
{
    var parent = ParentScene!;                                           // 受理の時に結ばれた InGameSession の個体
    try { _sessionServices = await parent.WaitService<IInGameSessionServices>(ct); }
    catch (SceneServiceUnavailableException) { return; }                 // 公開の前に親の撤去・失敗が始まった
    if (_flyer == null) return;
    await _sessionServices.WaitUntilWorldReady(ct);                      // Game の準備は Game の API
    ...
}

// OnDemand の子（Result 等）は、親が Active の後に受理されるので、hook の中で TryGetService を引いてよい
// 親が Initializing の間に受理されうる時は、hook の中で WaitService を await してよい（親の Stable は OnDemand の子を待たない）
if (!ParentScene!.TryGetService<IInGameSessionServices>(out var services))
    throw new InvalidOperationException("InGameSession が撤去中です。");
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
catch (SceneRequestRejectedException) { /* 親が閉じ始めていた、前の世代が解放の失敗で残っている */ }
catch (ObjectDisposedException) { /* Director が閉じた（アプリの終了など） */ }
// NotReady と Rejected をまとめて受けるなら catch (SceneAddException ex) { ex.Outcome ... } の 1 つで足りる（P2）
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
- **Unity を流す checkout（凍結の前の実測、Phase B の T1、判定 C の全部）。** 主の checkout では流さない。`tools/Harness/README.md` の「実機の検証の scenario」の基盤で、検証用の checkout（linked worktree、detached HEAD、基盤の印つき。既定の置き場は `<主の worktree の親>\osm-v\<scenario>-<checkout>`）を対象の commit に合わせて使う。基盤は lease で run 同士を排他し、主の checkout と他の session の branch を変えない。依頼の文面にも、主の checkout の branch を切り替えさせる手順を書かない。
- 起点 `-Filter`（発見用）: `OneStarMaker.Tests.SceneSystem;OneStarMaker.Tests.Streaming`（PR #285 の T1 と同じ。SampleGame の Streaming・Season の test も namespace `OneStarMaker.Tests.Streaming` に入る）。これに VFX の `VfxSystemSceneDirectorTests` と、`UpdateSystem` の Scene の event の購読の test の class を足す。
- 判定必須テスト（GO 候補 head）: 下の「判定必須テスト」の表の全部。GO 候補の限定 filter は、表の class の完全名を重複なくセミコロンで連結する。

**判定必須テスト（凍結する。F は `OneStarMaker.Tests.SceneSystem.`、G は `OneStarMaker.Tests.Streaming.`。完全名は接頭辞、class 名、ドット、method 名の連結）**

新しい test は 7 class に置く。`SceneInstanceContractTests`（個体・Ready・公開・閉鎖・再入）、`SceneDemandTests`（需要・取り下げ・締切・保留の消費）、`SceneFailureReclaimTests`（失敗の回収・解放の失敗）、`SceneLegacyCompatTests`（§4.10 の行）、`SceneBoundChildTests`（親に束縛した子・service・ダイアログの形）、`SceneDemandPolicyTests`（§4.4 の表。EditMode の純粋な test）、`SceneEventIdentityTests`（通知と telemetry の識別）。どれも `SceneDirectorTestBase` を継ぐ（`SceneDemandPolicyTests` を除く）。待ちは 120 frame の上限つきで、到達点で 3 frame 保つ（PR #285 §5 と同じ規則）。

| AC・場合 | test（新規） | 止める点（道具） | 観測と期待値 |
|---|---|---|---|
| AC1 | F `SceneInstanceContractTests.Ready_AfterStabled_NotAtAdded` | 対象の `StabledAction` の gate | `Added` の時点: 要求 Pending、`HasReachedReady` false、`IsServicePublished` true。解放後: 要求は個体、`Ready` の通知 1 回で `Added` より後 |
| AC2-a | F `SceneInstanceContractTests.Join_NewAndLegacyRequestsShareInstance` | 対象の `SceneLoadGates` | 新しい入口 2・旧い入口 1 の `Instance`・`Target` が同じ参照。Unity ロード 1 回 |
| AC2-b | F `SceneInstanceContractTests.AddDuringUnload_GetsNextGeneration` | 旧い世代の `UnitySceneUnloadAction` の gate | 新しい `Instance` は旧い参照と別。旧い `Ended` の後 3 frame、新しい `WhenReady` は Pending |
| AC3-a | F `SceneDemandTests.WithdrawOneOfTwo_OtherGetsReady` | 共有の祖先の `PreLoadAction` の gate | A の取消の時点で A は OCE（gate は閉じたまま）。解放後、B は Ready の個体、生成 1・取消の掃除 0 |
| AC3-b | F `SceneDemandTests.WithdrawOneOfTwo_ReversedOrder_OtherGetsReady` | 同上（先発と後発を入れ替える） | 同上 |
| AC4-a | F `SceneDemandTests.SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther` | 祖先の `SceneLoadGates` | Cell_A の取り下げの後、Season と Cell_B は Ready、Season の取消 0 |
| AC4-b | F `SceneDemandTests.NecessaryChildDirectAdd_Withdrawn_ParentKeepsChild` | 親の `PreLoadAction` の gate | NA の子への直接の要求を取り下げても、親への要求が残れば子は Ready。逆に親の先発を取り消しても子への要求が残れば木は続く（SS-0 の B5） |
| AC5-a | F `SceneDemandTests.SoleWithdraw_BeforePoNR_CancelCleanup` | 対象の `PreLoadAction` の gate | `Withdrawn`、`ReachedReady` false、旧い `Ended` は `CancelCleanedUp` |
| AC5-b | F `SceneDemandTests.SoleWithdraw_AfterPoNR_ReadyThenRemoved` | 対象の `SceneLoadGates` | `Withdrawn`、`ReachedReady` true、`OnStabled` 1 回、旧い `Ended` は `Removed`。不合格例: 載ったまま（B6） |
| AC5-c | F `SceneDemandTests.WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance` | 同上 | 新しい要求は同じ参照で Ready、撤去 0 |
| AC5-d | F `SceneDemandTests.SharedAncestorLoadStartedByOther_NotCanceled` | 祖先の `SceneLoadGates`（B が先にロードを始める） | A の取り下げの後、祖先の取消 0、B は Ready |
| AC5-e | F `SceneDemandTests.NecessaryGroup_WithdrawDuringParentUnityLoad_ReadyThenWithdrawn` | 親 P の `SceneLoadGates`（P は `Loading`、NA の子 N は未ロード） | P・N とも Ready の後に `Withdrawn`、失敗のログ 0、N の取消の掃除 0（D1） |
| AC5-f | F `SceneDemandTests.WithdrawThenReissueFromCancelContinuation_GetsNextGeneration` | 対象の `PreLoadAction` の gate | OCE の継続から同期に Add。新しい `Instance` は別の参照、旧い世代は `Withdrawn`、新しい要求は Ready（P1・T5） |
| AC6-a | F `SceneDemandTests.PendingUnload_ConsumedAtReady_IncrementalChild` | IA の子の `SceneLoadGates` | 締切の後の Unload の保留が、子の Ready で消費され撤去（`Removed`）。保留 0 |
| AC6-b | F `SceneDemandTests.PendingUnload_NecessaryChild_RemovedAfterParentReady` | NA の子の `SceneLoadGates` | 子の撤去は親の Ready の後（親の `OnLoaded` の時点で子は居る）。保留 0 |
| AC6-c | F `SceneDemandTests.PendingUnload_ConsumedAtReady_AutoCreatedAncestor` | 祖先の `SceneLoadGates` | 祖先の保留が祖先の Ready で消費される。子孫は `ParentRemoved` |
| AC7-a | F `SceneFailureReclaimTests.StabledFault_AllRequestsFail_InstanceReclaimed` | 対象の `StabledAction` が投げる | 全部の要求が同じ例外、`Failed`、辞書に残らない、旧い `Ended` は `Removed` |
| AC7-b | F `SceneFailureReclaimTests.NecessaryChildFault_FailsParent_SiblingParentRemoved` | NA の子 N2 の `StabledAction` が投げる | 親 `Failed`、N1 `ParentRemoved`（`ReachedReady` true） |
| AC7-c | F `SceneFailureReclaimTests.IncrementalChildFault_DoesNotFailParent` | IA の子の `LoadedAction` が投げる | 親は Ready のまま |
| AC7-d | F `SceneFailureReclaimTests.ReclaimReleaseFailure_RequestsSettleWithCleanupFailure` | `LoadedAction` が投げ、`UnitySceneUnloadAction` も投げる（実測 M9 の形） | 要求は `SceneNotReadyException`（`Failure` = 元、`CleanupFailure` = 解放）、`WhenEnded` は 3 frame の後も Pending、同じ名前の Add は `Rejected`（`ReleaseFailed`）で世代を作らない |
| AC8 | 下の「互換の表の行と test」の全行 | 行ごと | 行ごと |
| AC9 | F `SceneInstanceContractTests.Dispose_BeforeRegistration_NoReady`、`Dispose_BeforeReady_NoReady`、`Dispose_InsideStabled_NoReady` | 対象の Factory の `OnCreated`、`SceneLoadGates`、`StabledAction` | どれも Ready の通知 0、`DirectorClosed`、要求は `ObjectDisposedException` |
| AC10-a | F `SceneDemandTests.RemoveLoading_BeforePoNR_WaitsEnded` | `PreLoadAction` の gate | `Remove` は gate の解放と取消の掃除の後に `Removed` で戻る |
| AC10-b | F `SceneDemandTests.RemoveLoading_AfterPoNR_WaitsEnded` | `SceneLoadGates` | `Remove` は Ready の後の撤去の `Ended` まで Pending |
| AC10-c | F `SceneDemandTests.RemoveWaitCanceled_RemovalContinues` | `UnitySceneUnloadAction` の gate | 待ちの token の取消で待ち手は OCE、gate の解放の後に個体は `Removed`、実撤去 1 |
| AC11 | F `SceneInstanceContractTests.UnawaitedFailure_LoggedOnce_OutcomeNotFaulted` | `LoadedAction` が投げる | `LogAssert` で 1 回。`Outcome.Status` は Succeeded、await 2 回で別の例外 object |
| AC12-a | F `SceneBoundChildTests.BoundAdd_RejectedAfterParentClosingOrEnded` | 親の `UnitySceneUnloadAction` の gate | 撤去の開始の後は `ParentLeaving`、Ended の後は `ParentEnded`。次の世代の親へ結ばれない |
| AC12-b | F `SceneBoundChildTests.NameOnlyAdd_ClosingParent_NoRecreateNoResidue` | 親の `PreUnLoadAction` の gate | 親を作り直さない（Factory の回数）、子は残らない、新しい入口は `ParentRemoved`、旧い入口は `InvalidOperationException` |
| AC12-c | F `SceneBoundChildTests.ForeignInstance_RejectedWithArgumentException` | なし | 別の Director の個体と偽の実装で `ArgumentException`（assert だけ。patch は無い） |
| AC13 | F `SceneEventIdentityTests.Events_CarryInstance_SequenceMonotonic` | なし | 同じ個体の通知で同じ参照、次の世代で連番が増える、既存の span の名前と stage が変わらない（assert だけ） |
| AC14 | `OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests.BuildPlayable` → `LaunchPlayableHuman`（既存、`[Explicit]`。実行の担当が desktop の操作で「スタート」を 1 回 click し、InGame の画面を保存して窓を閉じる） | なし | game の log に `OnStabledImpl HomeScene`・`[InGameSession] initial season ensure started`・`Player ready at Cell stream spawn` が各 1 回この順で出る。`<unparsed>` 0。Error 以上の行は 0。**AC14 の正常経路の証拠は、game の log の `Start requested.` が 1 回の run に限る**（その run では Error を例外なく数える）。`Start requested.` が 2 回以上の run は AC14 の証拠に使わず、取り直す。その run の Error は、同じ run の telemetry で V3-2 と同じ因果（`SceneTransition`（HomeScene 行き）が 2 本、後の方の Title の `SceneUnload` が stage `Joined`、`OutGameScene` の `SceneUnload` の開始の後に `targetIdentity=HomeScene` の `SceneLoad` が stage `Failed`、例外が `… → Loading` の状態遷移）を照合できた時だけ、既知の不具合（T13 の形。SS-1 では消えず、別の slice の不具合として記録した。§5.1）として記録する。照合できない Error は既知の不具合として扱わない。AC14 の基準に Error を契約として入れない。下の V3 |
| AC15 | F `SceneFailureReclaimTests.RemovalReleaseFailure_NotReportedRemoved_SecondRemoveFailsFast` | `UnitySceneUnloadAction` が投げる | `Remove` は解放の例外、`Ended` は Pending、Removed の通知 0、2 回目の `Remove` は同じ frame で失敗 |
| AC16 | F `SceneFailureReclaimTests.SharedAncestor_SiblingPreLoadFault_KeepsAncestor` | Cell_A の `PreLoadAction` が投げる | A は `Failed`、祖先と Cell_B は Ready、祖先の取消 0 |
| AC17 | F `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady` | 子の `StabledAction` が祖先の撤去を await する | 子の Ready の通知 0、`WhenReady` false、新しい要求は `SceneNotReadyException`、旧い要求は正常に戻る（M10a・M10b の値） |
| AC18-a | F `SceneDemandTests.MutualDemand_BothWithdrawnBeforePoNR_BothCleaned` | P の `PreLoadAction` の gate | P と N は取消の掃除、残数 0 |
| AC18-b | F `SceneDemandTests.IncrementalChild_KeptWhileParentAlive` | IA の子の `SceneLoadGates` | 親の Ready の後も IA の子は回収されない |
| AC18-c | F `SceneDemandTests.NecessaryChildRequestSucceeds_ParentCompletes` | P の `LoadedAction` の gate | R の決着の後 P は Ready、明示の `Remove` まで P と N が残る。別の場合で P の `Remove` → N は `ParentRemoved`、P の `LoadedAction` が投げる → P `Failed`・N `ParentRemoved` |
| AC19-a | F `SceneBoundChildTests.NecessaryChild_WaitServiceInContinuation` | 親の `LoadedAction` の gate | 子の継続の `WaitService` は親の Stable で完了、子の Ready は親の Stable より前 |
| AC19-b | F `SceneBoundChildTests.OnDemandChildDuringParentInitializing_WaitServiceInHook` | 親の ViewIn の gate（`RootObjectsFactory` と、`SceneDirectorFailedLoadCleanupTests` の `GatedTestUIView` と同じ形の UIView） | 子の hook の `WaitService` が親の Stable で完了（実測 M8 の形） |
| AC19-c | F `SceneBoundChildTests.ServiceWithdrawnAtClosing_AndTypeMismatch` | 親の `UnitySceneUnloadAction` の gate | 親の撤去の開始で `TryGetService` false・`WaitService` は `SceneServiceUnavailableException`。型の違う `WaitService` は `InvalidCastException`。親の Stable の後に受理した OnDemand の子の hook で `TryGetService` true |
| AC20 | F `SceneInstanceContractTests.ReadyNotification_Reentry`（1 つの fixture。場合 a〜d） | Ready の通知の購読者（`OnEvent`） | (a) token の取消で要求は Ready（T6 と同じ言明）、(b) 需要 0 の個体の名前の Add は次の世代、(c) `Remove` で要求は Ready・`Remove` は Ended まで（T10 と同じ言明）、(d) 閉鎖で固定済みの要求は Ready |
| AC21 | F `SceneBoundChildTests.DialogUseCase_OpenWaitClose` | なし | 開いた側の `WhenEnded` が `Removed`。別の場合で親ごと撤去 → `ParentRemoved` |
| 表 | F `SceneDemandPolicyTests.Table_AllRows`（`[TestCase]` で §4.4 の 10 行と、各行の入力を 1 つ外した組） | なし | §4.4 の表の出力と一致 |

**互換の表の行と test（AC8。§4.10 の行ごと）**

| §4.10 の行 | 扱い | test |
|---|---|---|
| 旧い Add の戻りの時点 | 保つ | F `SceneDirectorConcurrentAddSceneTests.Concurrent_AddSameCellTwice_SecondAwaiterCompletesOnlyAfterStable`、F `SceneOperationBoundaryTests.OnDemandChild_JoinsEndsAndReenters`（既存） |
| 窓の中の Unload で旧い Add が正常に戻る | 保つ | F `SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest`、F `SceneDirectorCancellationTests.UnloadScene_DuringPreLoadWindow_CancelsViaLoadCts`（既存） |
| 旧い Unload が即時に戻る | 保つ | SS-0 の C3 の 5 件: F `SceneOperationBoundaryTests.OnDemandChild_JoinsEndsAndReenters`、F `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload`、F `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval`（後半）、G `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry`、G `DistanceSeasonIntegrationTests.RepeatedVisits_KeepOnlyLiveTargets`、F `SceneDirectorTelemetryTests.DeferredUnloadAndRepeat_AreSeparateRequests`（既存） |
| 先発の取消（窓の中）で先発に OCE | 保つ | F `SceneDirectorCancellationTests.PendingUnload_ClearedOnCancelCleanup`、F `SceneOperationTests.CancelAndMissing_DistinguishTarget`（前半。既存） |
| 親の撤去の後の旧い Add は `InvalidOperationException`（B2） | 保つ | F `SceneLegacyCompatTests.ParentRemovedAfterPreLoad_LegacyThrowsInvalidOperation`（新規） |
| 先発の取消で合流者にも OCE | 変える | F `SceneOperationTests.CancelAndMissing_DistinguishTarget`（末尾を書き直す）、F `SceneLegacyCompatTests.LeaderCancel_JoinerReturnsNormally`（新規） |
| 先発の取消で個体が止まる | 変える | AC3-a・AC3-b・AC4-b |
| `OnStabled` の例外の後に個体が残る | 変える | AC7-a、F `SceneDirectorFailedLoadCleanupTests.AddScene_StabledException_KeepsStableScene_WithoutPending` と `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval`（前半）を書き直す |
| 保留の消費が Add に依る | 変える | AC6-a〜AC6-c |
| `afterOnLoadedTask` の例外で要求は失敗、個体は残る | 保つ | F `SceneLegacyCompatTests.AfterOnLoadedTaskFault_RequestFails_InstanceStays`（新規）、F `SceneDirectorAddSceneTests.AddScene_AfterOnLoadedTask_IsExecuted`（既存） |
| 保留のある個体で後処理と Hide が撤去の開始の後 | 変える | F `SceneLegacyCompatTests.PendingInstance_AfterTaskAndHideRunAfterRemovalStarts`（新規。`FakeLoadingDisplay`） |
| 合流者の token | 変える | F `SceneLegacyCompatTests.JoinerToken_WithdrawsBeforePoNR_IgnoredAfter`（新規） |
| `Request`・`Target` を 2 回待てる | 緩める | F `SceneLegacyCompatTests.OperationTasks_AwaitTwice`（新規） |
| 遷移計画は旧い入口だけ | 保つ | F `SceneDirectorTransitionTests.ExecuteTransitionPlan_StreamByDistanceCandidate_UsesCommonGuard`、`SwitchScene_ReplacesScene_AndRecordsHistory`、`GoBack_RestoresPreviousScene_AndConsumesHistory`（既存）、F `SceneLegacyCompatTests.NewEntry_DoesNotStartTransitionPlan`（新規） |
| `Target` は登録された個体だけ | 保つ | F `SceneOperationTests.CancelAndMissing_DistinguishTarget`（前半）、G `DistanceSceneOperationsTests.FaultedRequest_StillTracksLiveTarget`（既存） |
| `Ended` の 3 値 | 保つ（写し） | AC5-a・AC5-b・AC7-a の旧い `Ended` の assert（V2-6） |
| `SceneEvent` の既存の型と時点 | 保つ | F `SceneOperationBoundaryTests.DisposeFromStateEvents_StopsFurtherWork`（既存）、AC13 |
| 締切の後の旧い取消は無視（D2 a） | 保つ | F `SceneLegacyCompatTests.LegacyCancelAfterPoNR_Ignored_InstanceStays`（新規。名指し）。F `SceneDirectorTransitionTests.SwitchScene_CanceledAfterPointOfNoReturn_CompletesTransition`（既存。切替の guard で、Add の token は取り消さない） |
| 窓の中で NA の子を旧い Unload（N3） | 変える | F `SceneLegacyCompatTests.UnloadNecessaryChildInWindow_GroupContinues`（新規。群の締切の前の N の PreLoad の gate の間に `UnloadScene("N")`（revision 12。P の PreLoad の間は N が未登録）。P と N が Ready、`Ready:P` の後に N だけが `Removed`、P は残る、旧い Add は正常に戻る） |
| 祖先のロード中の旧い Unload は窓の中（D2 b） | 変える | F `SceneLegacyCompatTests.UnloadDuringAncestorLoad_CancelsInWindow`（新規。stage `CancelRequested`、`Added` 0）、F `SceneDirectorConcurrentAddSceneTests.Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges`（既存。言明はそのまま通る） |
| 保留の後の同じ名前の Add は次の世代（D2 c） | 変える | F `SceneLegacyCompatTests.AddAfterDeferredUnload_GetsNextGeneration`（新規） |
| 祖先の `OnStabled` の後に子の手順（D2 d） | 保つ | F `SceneLegacyCompatTests.NameOnlyAdd_ChildStartsAfterAncestorStabled`（新規。祖先の `StabledAction` の gate の間、子の Unity ロード 0（Loading に入らない）。revision 12 で「子の `PreLoad` 0」から直した。子の PreLoad は今の順でも祖先の Unity ロードの前に走る） |
| 解放の失敗で残った名前への旧い Add（M9） | 変える | F `SceneLegacyCompatTests.LeftoverAfterReleaseFailure_LegacyAddFails`（新規。`LoadCanceled` と `Unloading` の 2 場合） |
| 同じく旧い Unload は即座に戻る（M9） | 保つ | 同じ test の中の assert |
| 親の撤去が窓の中でロード中の子を見つけた時（Distance の回収の 3 件。revision 12） | 変える | G `DistanceBranchClosureTests.CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild`・`CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel`・`CloseAtPreLoaded_StabledCancel_ReclaimsChild`（言明を書き直す。§2 の「言明が逆になる test」の 4 件目）。Phase D で記録の漏れとして足した行 |
| 通常の撤去・取消の掃除が例外で止まった個体（revision 14。N6 の例外） | 変える | F `SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims`（言明を書き直す。§2 の「言明が逆になる test」の 5 件目）、F `SceneFailureReclaimTests.RemoveStoppedByChildHook_AddDuringRemoval_SettlesAndKeepsLatest`・`DeferredRemoveChildReleaseFailure_ParentStaysClosed_NextRemoveFailsFast`・`WindowRemove_CleanupAfterUnloadFault_RequestsAndRemoveSettle`（旧い `AddScene` が保存した例外を投げる）。Phase D で記録の漏れとして足した行 |

**誤った実装の patch（凍結する。判定 C が 1 件ずつ製品へ入れ、名指しの method を含む class を完全名で単独指定して、表の観測で赤になる事を確かめる。PR #285 §5 と同じ判定の規則）**

| patch | AC | 誤り | 名指しの method | 期待する失敗の観測 |
|---|---|---|---|---|
| Q1 | AC1 | Ready を `Added` の時点で立てる | `Ready_AfterStabled_NotAtAdded` | `StabledAction` の gate の間に要求が完了 |
| Q2 | AC2 | 旧い世代の Ended で新しい世代の `WhenReady` を解く（PR #285 の I1 の経路） | `AddDuringUnload_GetsNextGeneration` | 旧い `Ended` の後 3 frame の間に新しい `WhenReady` が完了 |
| Q4 | AC2 | 撤去中の名前への Add に旧い世代の参照を返す | `AddDuringUnload_GetsNextGeneration` | 新しい `Instance` が旧い参照と同じ |
| Q3 | AC2 | 合流者に別の参照を返す | `Join_NewAndLegacyRequestsShareInstance` | 3 つの参照が一致しない |
| Q5 | AC3・AC4 | 要求の token を世代の取消に直結する（旧 Q5・Q6・Q7 を統合。同じ 1 つの誤りの 3 つの現れ） | `WithdrawOneOfTwo_OtherGetsReady`、`SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther`、`NecessaryChildDirectAdd_Withdrawn_ParentKeepsChild` | B が OCE、祖先の取消 1、子の取消 1 |
| Q8 | AC5 | 全員が締切の後に取り下げた個体を載せたままにする | `SoleWithdraw_AfterPoNR_ReadyThenRemoved` | Ready の後 3 frame、個体が辞書に残り `Ended` Pending |
| Q9 | AC5 | 予約を新しい Add で解かない | `WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance` | 新しい要求の後に撤去 1 |
| Q10 | AC6 | 保留の消費を要求の Add の中だけに置く | `PendingUnload_ConsumedAtReady_IncrementalChild`、`PendingUnload_ConsumedAtReady_AutoCreatedAncestor` | 保留が残り個体が Stable のまま |
| Q11 | AC7 | `OnStabled` の例外の後に個体を残す | `StabledFault_AllRequestsFail_InstanceReclaimed` | 例外の後 3 frame、辞書に Stable で残る |
| Q12 | AC7 | IA の子の失敗で親を失敗にする | `IncrementalChildFault_DoesNotFailParent` | 親が `Failed` |
| Q13 | AC8 | 窓の中の Unload で旧い Add に OCE を返す | `UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest`（既存） | 旧い Add が OCE |
| Q14 | AC8・AC10 | 旧い Unload に C3 を入れる（旧 Q14・Q21 を統合） | `DeferredUnloadAndRepeat_AreSeparateRequests`、`OnDemandChild_JoinsEndsAndReenters` | 保留の Unload の戻りが gate の解放まで Pending（上限で止まる） |
| Q15 | AC9 | 閉鎖を Ready の公開の前に確かめない | `Dispose_InsideStabled_NoReady` | 閉鎖の後に Ready の通知 1 |
| Q16 | AC10 | ロード中の相手への Remove を保留を立てた時点で戻す | `RemoveLoading_AfterPoNR_WaitsEnded` | `Remove` が Ready の前に完了 |
| Q17 | AC11 | 失敗を要求ごとにログする | `UnawaitedFailure_LoggedOnce_OutcomeNotFaulted` | ログ 2 回 |
| Q18 | AC12 | 親を指した Add で親を名前で引き直す | `BoundAdd_RejectedAfterParentClosingOrEnded` | 次の世代の親の下に子が登録される |
| Q20 | AC15 | 解放の例外の後に Removed と報告する | `RemovalReleaseFailure_NotReportedRemoved_SecondRemoveFailsFast` | Removed の通知 1、または `Ended` が完了 |
| Q22 | AC16 | 失敗の回収を要求が作った組の全部に当てる | `SharedAncestor_SiblingPreLoadFault_KeepsAncestor` | 祖先の取消 1、B が失敗 |
| Q23 | AC5 | 締切を要求ごとにする | `SharedAncestorLoadStartedByOther_NotCanceled` | 祖先の取消の掃除 1 |
| Q24 | AC3 | 取り下げた要求の OCE を共有の祖先の hook の後まで返さない | `WithdrawOneOfTwo_OtherGetsReady` | gate を閉じたまま 3 frame、A が Pending |
| Q25 | AC17 | `OnStabled` の戻りの後に照合せずに Ready を立てる | `StabledRemovesOwnAncestor_NotReady` | Ready の通知 1（`Ended` の後） |
| Q26 | AC18 | 需要を親子で相互に数える | `MutualDemand_BothWithdrawnBeforePoNR_BothCleaned` | 両方の取り下げの後 3 frame、P・N が残る |
| Q27 | AC18 | IA の子の需要を親の Ready で 0 にする | `IncrementalChild_KeptWhileParentAlive` | 親の Ready の後に IA の子の撤去 1 |
| Q28 | AC19 | service の公開を Ready の後にする | `ServiceWithdrawnAtClosing_AndTypeMismatch` | 親の Stable の後に受理した OnDemand の子の hook で `TryGetService` false |
| Q29 | AC6 | NA の子の保留の撤去を親の手順の中で await する | `PendingUnload_NecessaryChild_RemovedAfterParentReady` | 親の `OnLoaded` の時点で子が辞書に無い |
| Q30 | AC18 | 成功した要求を閉包から直ちに外す | `NecessaryChildRequestSucceeds_ParentCompletes` | P の取消または撤去 1、N が `ParentRemoved` |
| Q31 | AC20 | 要求の結果を Ready の通知の後に固定する | `ReadyNotification_Reentry` | 場合 (a) で OCE |
| Q32 | AC20 | 撤去の判定と `IsClosing` を通知の後に置く | `ReadyNotification_Reentry` | 場合 (b) で旧い参照に合流 |
| Q33 | AC7 | 回収の中の解放の失敗で要求を完了させない | `ReclaimReleaseFailure_RequestsSettleWithCleanupFailure` | 要求が上限まで Pending |
| Q36 | AC5 | 締切と取消を世代ごとにする（NA の群で揃えない。D1） | `NecessaryGroup_WithdrawDuringParentUnityLoad_ReadyThenWithdrawn` | N の取消の掃除 1、P が Ready に達しない（失敗のログ 1） |
| Q37 | AC5 | 要求を完了させてから世代の印を確定する（P1） | `WithdrawThenReissueFromCancelContinuation_GetsNextGeneration` | 出し直した要求が旧い世代に合流し `Withdrawn` |
| Q38 | AC10 | `Remove` の待ちの token を撤去の flow に渡す（N8 の後半） | `RemoveWaitCanceled_RemovalContinues` | 待ちの取消の後に撤去が止まる（実撤去 0、個体が残る） |
| Q39 | AC8 | 保留を `IsClosing` にしない（D2 c） | `AddAfterDeferredUnload_GetsNextGeneration` | 3 つ目の Add の `Target` が旧い世代、または個体なしで戻る |
| Q40 | AC8 | 祖先のロード中の Unload を保留にする（D2 b） | `UnloadDuringAncestorLoad_CancelsInWindow` | stage `Deferred`、`Added` 1 |
| Q41 | AC8 | 旧い入口の token を締切の後も取り下げにする（D2 a） | `LegacyCancelAfterPoNR_Ignored_InstanceStays` | Ready の後に個体が `Withdrawn` で撤去される |

- 外した patch: 旧 Q19（連番）と旧 Q35（引数の検査）は不変条件ではないので assert だけにした。旧 Q34（解放の失敗の 2 回目の `Remove`）は SS-2 が R2-6 で決め直す暫定の振る舞いなので、Q20・Q33 で足りる。旧 Q6・Q7・Q21 は統合した（Q2 と Q4 は 2 回目の小さな直し 2 で 1 本 1 誤りに戻した）。35 本から 6 本を減らし、Q36〜Q41 の 6 本を足して 35 本になる（欠番は統合と削除の跡）。
- 機械検査（V2-4 の S7。2 回目の N4 で pattern を今の code に当てた）: 次の 3 つを implementation base と GO の head の両方で流し、**base で 1 件以上、GO の head で 0 件** を記録する（base `190f265a` で各 1 件を確かめた）。
  - `git grep -n "is not SceneDirector" -- unity/Assets/SampleGame`（`InGameSessionScene.cs` の downcast）
  - `git grep -c "UniTask.WaitUntil(" -- unity/Assets/SampleGame/InGame/InGameSession/PlayerScene/PlayerScene.cs`（PlayerScene の polling）
  - `git grep -n "IsSceneStable(identity) && ReferenceEquals" -- unity/Assets/SampleGame`（`SessionSeasonController.AddAndCaptureStableAsync` の polling）
  - 加えて、`HpGaugeScene.cs`・`ConfirmDialogScene.cs` が `Scenes.AddChild` / `Scenes.Remove` を使う事（GO の head で 1 件以上）。
- **層の割り当て。** `SceneDemandPolicy` は印と数から動作への写しだけで、閉包と需要の台帳の誤りは実 Director の gate の test（AC3〜AC6・AC16・AC18）で見る。独立設計レビューが勧めた「台帳の計算を Unity の型に依らない部品にして 3 節の木の事象の順を列挙する」は SS-1 では採らない（台帳は Director の組の辞書と状態に結びつき、部品にすると同じ状態の写しを 2 つ持つ。SS-2 の drain も同じ台帳を使うので、そこで再び比べる）。

- 全回帰ゲートの適用除外: なし（実装変更を伴う。最終の head で 1 回）
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す
- 統合・Unity テスト: AC14 は既存の `OneStarMaker.Tests.Editor.Build.PlayerKindEndToEndTests` の `BuildPlayable` と `LaunchPlayableHuman`（`[Explicit]`。遊べる Player を build して起動し、実行の担当が「スタート」を 1 回押す。game の log の probe が `Player ready at Cell stream spawn` などを記録する）で見る（V3）。`LaunchPlayable` は「スタート」を押さず Title で窓を閉じるので、InGame に届かない（凍結の前の疎通 V3-1 で確かめた）。case は足さない
- 操作・実行時・目視条件の検証経路: AC14 だけ。担当は判定 C の実行担当（Unity のある環境）。初期状態は Title。操作は既存の Play の経路（Home → InGame）。観測は game の log の文言（`PlayerKindEndToEndTests` の probe）と、`PlayerScene` の待ちが polling でない事（§5 の機械検査の grep）。目視は要らない
- 未知の操作経路の疎通結果: **疎通済み**（V3-2、§5.1）。`LaunchPlayableHuman` で「スタート」を 1 回 click し、`Player ready at Cell stream spawn` が 1 回記録された。develop の基準の Error 1 件（Title → Home）も記録した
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
8. ~~親が Initializing（ViewIn の中）の間に受理された OnDemand の子の hook が、親の Stable を待っても止まらない~~ → **凍結の前に実測済み**（M8。§5.1）。Phase B では `WaitService` の形で AC19 として再び試す。
9. ~~今の旧い Add が、解放で投げて残った同じ名前の組に対して何をするか~~ → **凍結の前に実測済み**（M9。§5.1）。止まる。SS-1 で「即座に失敗」へ変える（§4.10）。

### 5.1 A2 の独立レビューと A3 の採否

**A2 の入力版（固定）。** base commit `b778a2ef`（本 branch。A1 の未確認を閉じた版）。本書の copy の sha256 `7482401ce345e02e912edde07fe9c9025d4458a1902f56b53e05ecc4a4e46be3`。目的と利用者の原文（LF で結合し、末尾の改行なし）の sha256 `75fd49f9c09ff159edb701b3b49dadc8371fb9312fd36cd38362fc20309783f2`。代替構成に渡した A0 の §1 の sha256 `7d415f500de282fcb47cffe9d4e8d29e55af208b853b23beacdc9ad34cf42ba1`。SS-0 は PR #294 の `7a9fc1e1`。

**レビュー（2026-12-14、クラウド。3 件を並列）。** 3 件とも、本担当と同じ model の subagent を新しい文脈で起こした。**独立性制約あり**（別系列の model・人間ではない。同じ model の偏りを共有しうる）。外部計画レビュー（PR #293）でこの制約を補う。

| レビュー | 観点 | 渡した物 | 結果 |
|---|---|---|---|
| アーキテクチャゲート | 不変条件・所有者・並行処理・責務マップ・AC の判定可能性 | 本書の全文、固定 base の worktree、SS-0、program | 指摘 G1〜G14（G1 は blocker） |
| 目的レビュー | 目的と利用者の原文から、保証と「作らない物」を独立に導く | 目的と利用者の原文だけ | 保証 13 点・作らない物 11 点・文言への指摘 8 点 |
| 代替構成（`high`） | A0 だけから別の設計を作る | A0 の §1 だけ | API・需要・R2-4・旧 API・C4 の対案 |

**A3 の採否。**

| 指摘 | 内容 | 採否 | 反映 |
|---|---|---|---|
| G1（blocker） | 需要の模型に実行者が無い。共有の祖先が兄弟の失敗で回収される（順序 b） | 採る。生成の実行者を世代にし、要求の完了と分ける。回収の範囲を失敗した世代と需要 0 の世代に限る。slice は分けず、§4.13 に 2 つの止める点を置く | §4.3・§4.13・T19・AC16・Q22 |
| G2 | 締切が要求ごとで、他の要求が始めた祖先のロードに効かない | 採る。締切は世代ごと（`Loading` への入口） | §4.3・T20・AC5・AC10・Q23 |
| G3 | 需要の定義が循環する。IA の子の需要の読み違い | 採る。需要を外部の要求の閉包で定義。IA の子は親が生きている間は需要を持つ | §4.4・AC18・Q26・Q27 |
| G4 | `OnStabled` が自分の撤去の後に戻る（Home・Result の形） | 採る。Ready の成立に照合を足す | N1・§4.3・T22・AC17・Q25 |
| G5 | 要求の結果と `WhenReady` の不一致、公開の順 | 採る。結果は `WhenReady` と同じ。公開の 5 段の順 | §4.3・T9・AC1 |
| G6 | N3 と、親の回収に伴う兄弟の撤去が衝突 | 採る。N3 に例外（`ParentRemoved`）を書く | N3・AC7 |
| G7 (a)(b)(c) | 保留の消費の副作用（旧い Add の順、NA の子、祖先） | 採る。旧い後処理は撤去の開始の後（§4.10 の行）、NA の子は親の Ready まで遅らせる、祖先の消費は需要の判定で行う | §4.3・§4.10・§4.11・T21・Q29 |
| G8 | 判定を純粋な型に切り出す | 採る（A1 の「切り出さない」を改める） | §3・§4.13・§5 |
| G9 | 個体の参照が SceneBase を生かし続ける | 採る。撤去の開始で参照を外す | §4.2・§4.3 |
| G10 | backend の constructor は downcast を Framework に移すだけ | 一部採る。`(ISceneOperations, ISceneQuery)` を受け、SceneBase に移行期の注入を置く | §3・§4.2・UC-e |
| G11 | `IScenes` の面が広い | 採る。Volumes と ContentRecord を外す（ContentRecord は SS-5） | §4.2 |
| G12 | 親が Active でない時の AddChild、UC-g の前提の誤り | 採る | §4.9・UC-g |
| G13 | 責務マップの漏れ | 採る | §3 |
| G14 | 誤記（base の SHA、行番号、AC1 の名前、AC11 の方法、UC-b） | 採る | §0・§1.1・AC1・AC11・UC-b |
| 代替: `Outcome`・`Status` | 例外を投げない結果 | 採る | §4.2・S4 |
| 代替: `IsClosing` | 閉じ始めを読める | 採る | §4.2 |
| 代替: service の公開を Stable に | `TryGetService` / `WaitService` | 採る（R2-4 の答えを改める） | §4.7・UC-g・AC19・Q28 |
| 代替: 何度でも待てる緩和、合流者の token | 旧い面の緩和 | 採る | §4.10 |
| 代替: 合流の context の衝突で拒否 | — | 採らない。context は先発のものを使う今の規則を保ち、§4.10 に残す（拒否は旧い呼び手を壊す） | — |
| 代替: `SceneLifetimeEnd` に Faulted | — | 採らない。旧い面は 3 値を保ち、失敗は新しい `SceneEnd` で読む | — |
| 代替: Ready の event を足さない | — | 採らない。DebugStudio・telemetry が個体の Ready を観測する唯一の点（§4.14） | — |
| 代替: `AddUnder` が子孫を親にできる | — | 採らない。束縛は直接の親だけ（§4.9） | — |
| 代替: 循環の警告による検出 | — | 採らない。検出は作らず、規則と osm.scenes で診断する | — |
| 目的: `SceneRemoval` を待たなくてよい | Forget の義務を作らない | 採る（`SceneRemoval` を class に） | §4.2・UC-b |
| 目的: 名前で指す第 2 の道を作らない | — | 採らない。1 行の操作の糖衣として名前を残すが、結果は常に個体で返し、名前を個体の識別に使わない | §4.8 |
| 目的: 取り下げは必ず Ended に至る | — | 採らない。取り下げは要求の操作で、他の需要が残る個体は続く（N3）。要求は必ず決着する | — |
| 目的: 文言への 8 点 | — | 保留（owner の判断） | §2 の未決事項 |

**再レビューの要否。** A3 は G1〜G5 で中核の契約（実行者・締切・需要・Ready の成立）を書き直した。アーキテクチャゲートの観点は再確認が要るが、同じ model の再実行では独立性が増えないので、外部計画レビューの依頼（PR #293）で §4.3〜§4.5・§4.13 を重点に指定する。目的レビューの入力（目的と利用者の原文）は変えていないので取り直さない。代替構成のレビューは A0 だけが入力で、A3 で A0 の §1 を変えていないので取り直さない。

**外部計画レビュー 1 巡目（2026-12-14、PR #293 の comment、対象 `074e642a`）。** 判定は「方向は採用、A3 の凍結は下の契約の修正の後」。目的の文言の 8 点は「文言を変えず N/S/AC で受ける」推奨でよい、との意見（owner の承認ではない）。

| 指摘 | 内容 | 採否 | 反映 |
|---|---|---|---|
| E1（P1） | 成功した子の要求が、その子に要る祖先を取り下げ扱いにする（NA の子への唯一の要求 R の成功で P の需要が 0 になる） | 採る。成功で決着した要求は、閉包の中の Ready 前の世代への需要をその世代の Ready か終わりまで保つ。Ready の後の参照カウントや Game の Release の口は作らない | §4.4・T28・AC18・Q30 |
| E2（P1） | Ready の線形化と同期の再入の優先順位 | 採る。外部の code を呼ぶ前に Ready・撤去の判定と `IsClosing`・要求の結果を固定し、通知と継続は確定の後の観測とする。受理を閉じる印（`IsClosing`）と撤去の所有（`Claim`）を分ける | §4.3・T24〜T27・AC20・Q31・Q32 |
| E3（P1） | 回収の中の解放の失敗で、要求の完了まで失われる | 採る。要求と `WhenReady` は回収の試みの後に固定し、元の失敗と解放の失敗を `SceneNotReadyException.CleanupFailure` で分ける。`WhenEnded` が未完了の既知の制約を明記。2 回目の `Remove` と同じ名前の後続の Add は待たずに失敗。再生成・復旧は SS-2 | §4.2・§4.3・T23・AC7・AC15・Q33・Q34・検証項目 9 |
| E4（P2） | Initializing の親の下の OnDemand の子の `TryGetService`、`WaitService` の型の不一致と撤去の開始 | 採る。同期の true は親の Stable の後の受理に限り、それ以外は hook の中で `WaitService` を await してよい、とする。型の不一致は `InvalidCastException`、公開されない時は新しい `SceneServiceUnavailableException`（`SceneNotReadyException` の `End` では表せないため） | §4.2・§4.7・UC-g・AC19・検証項目 8 |
| E5（P2） | 別の Director の個体・偽の実装を渡した時 | 採る。同期の `ArgumentException`、名前で引き直さない | §4.2・AC19・Q35 |
| E6 | 実装と検証の範囲（止める点 2 つ、全回帰は最終 head で 1 回、途中は関連 test と変えた AC） | 採る。§4.13 と §2 の判定の方針は既にこの形 | 変更なし |
| E7 | 記述の不揃い（書き直す test の件数、互換の変える行数、program / README の初稿の記述、ContentRecord の SS-5 への移動、SS-0 への永続リンク） | 採る | §1.3・§3・§4.10・§4.15・§5、program の SS-1 と記録の読み口の行、`docs/README.md` |

**凍結の前の実測（2026-12-15、owner の手元の Unity。research branch `claude/ss1-measure-spike`、マージしない）。** 今の機構（develop `190f265a`）の上に測定の test だけを足した。製品の code は変えていない。1 回目の run（`5852abeb`）の M9 は、回収の error log で Unity Test Framework が test を途中で失敗にし、TearDown の Director の解体の後の観測が混ざったので捨てた（最初の旧い Add の結果だけは解体の前の観測で、2 回目と同じ）。2 回目（`91d18d7e`）で M9 の中だけ未処理の error log を許し、観測の間に Director が閉じていない事を言明した。

| 測定 | 内容 | 結果 | 反映 |
|---|---|---|---|
| M8（検証項目 8・E4） | 親 P の ViewIn を gate で止め、Initializing の間に OnDemand の子 C を受理。C の PreLoad / OnLoaded の hook で P の Stable を待つ。C の UIView の有無の 4 通り | 4 通りとも Passed。C は P の Initializing の間に受理され hook に入り、P は C を待たずに Stable と `Added` に着き、C の hook の待ちが解けて C も Stable。事象の順: `Initializing:P` → `PreLoading:C` → `Stable:P`・`Added:P` → … → `Stable:C`（OnLoaded の場合は C の `WaitLoadChildScene` まで進んでから `Stable:P`） | E4 の推論を確定（§4.7）。AC19 は Phase B で `WaitService` の形で試す |
| M9a（検証項目 9・E3） | X の `OnLoaded` が投げ、取消の掃除の Unity の unload も投げる | 旧い Add は元の例外。X は `LoadCanceled` に残り寿命は終わらない（unload 1 回）。2 回目の旧い Unload は即座に `InvalidOperationException`（not active）。unload を戻した後の同じ名前の旧い Add は 60 frame の後も戻らない。log は解放の例外と `Failed-load recovery left X in LoadCanceled` | §4.3・T23・§4.10（旧い Add は「変える」、旧い Unload は「保つ」） |
| M9b（同） | X の ViewIn が投げ、3 相の Unity の unload も投げる | 旧い Add は元の例外。X は `Unloading` に残り寿命は終わらない（unload 2 回。回収の再開が 1 回やり直す）。2 回目の旧い Unload は即座に正常に戻るが X は終わらない。同じ名前の旧い Add は戻らない。log は解放の例外 2 回と `left X in Unloading` | 同上 |

**AC14 の検証経路の疎通 V3-1（2026-12-15、owner の手元の Unity。develop `b1c0c94d`、run id `ss1-v3-20261215`。製品の code と test は変えていない）。**
- `BuildPlayable`: XML total 1・Passed。step は `failed`・exitCode 1 だが、原因は build の後の Project Auditor の `CS8773`（57 行。`CONTENT_DIRECTORY_BUILD_FACTS.md` の既知の形）で、Player の build は成功。XML の完成の後に Unity の既知の終了 stall があり、見張りが停止規則のとおり Terminate した（`stall-note.json`）。
- `LaunchPlayable`: XML total 1・Passed、step `passed`・exitCode 0、自然終了。Player は exit 0。初回 Scene（Title、`stable=True`）までの起動の順は今の契約どおり。Error 以上の行 0、`<unparsed>` 0、`stripped` は URP の後処理の 4 行（S4-1 の既知）。
- **`Player ready at Cell stream spawn` は 0 回。** `LaunchPlayable` は初回 Scene を待って 60 秒生き残るのを見てから窓を閉じ、「スタート」を押さない test なので、InGame に届かない。InGame まで進めるのは `LaunchPlayableHuman`（実行の担当が 1 回 click する）。AC14 の経路を `LaunchPlayableHuman` に改め、V3-2 で疎通を取り直す。
- 後始末: build が残す 3 件（URP の asset の書き換え、空の `Resources/BS4`・`StreamingAssets` と `.meta`）は注記どおり戻した。

**AC14 の検証経路の疎通 V3-2（2026-12-15、owner の手元の Unity。Player は V3-1 で `b1c0c94d` から build した写し、run id `ss1-v3-20261215`）。**
- `LaunchPlayableHuman`: step `passed`・exitCode 0、XML total 1・Passed、Unity は自然終了、Player は閉じる要求で exit 0。実行の担当（AI）が desktop の操作で Title を保存し、「スタート」を 1 回 click し、InGame（Player のカプセル、HUD `Cell: Spring_Cell_0_4 [streaming]`、`Pos: 125, 28, 1125`）を保存して窓を閉じた。
- game の log の順: `Loaded.`（Title）→ `OnStabledImpl HomeScene`（1 回）→ Error 1 行 → `[InGameSession] initial season ensure started`（1 回）→ `Player ready at Cell stream spawn (125.0, 28.0, 1125.0)`（1 回）。`<unparsed>` 0。
- **Error 1 行（develop の既存の挙動）:** `SampleGame.OutGame.Title.TitleScene` の `Title → Home 失敗 Invalid scene state transition: Unloading → Loading`（`InvalidOperationException`。`SceneLifecycleManager.TransitionTo` ← `SceneDirector.TransitionSceneState` ← `LoadUnitySceneCore` ← … ← `AddSceneCore`。`TitleScene.cs:91` の `SwitchToHomeAsync`）。`OnStabledImpl HomeScene` の 1 ms 後で、Home の `OnStabled` が祖先 OutGameScene の撤去を始めた後に、Title → Home の旧い要求の flow が撤去中の組のロードへ進んだ形（T22・G4 と SS-0 の B3 と同じ類）。画面は InGame へ進む。観測は 1 回だけ。**revision 7 の読み違いの訂正（独立設計レビュー 2 回目の N1）:** revision 7 はこの Error を T22 の形の旧い要求の結果と読み、T22・AC17 を `InvalidOperationException` に変えたが、code と時刻に合わない（例外は `LoadUnitySceneCore` の入口で、`OnStabled` の開始の 1 ms 後。T22 の形の旧い flow は `OnStabled` の後にロードしない）。revision 8 で T22・AC17 を「今と同じ戻り方（M10 の値）」に戻し、Error の原因は (1) M10c（SampleGame の木を写した合成の木）と、(2) V3-2 の保存した log の、失敗した `SceneLoad` の記録の `targetIdentity` と `Start requested.` の回数で切り分ける。T13（閉じ始めた親の下の名前だけの Add）の形なら T13 の行に結ぶ。→ 切り分けた結果は T13 の形だった（下の「凍結の前の実測の取り直し」）。
- **前提の崩れ（SS-1 の担当の手順の誤り）:** M8・M9・V3 の依頼の文面で、この担当が主の checkout で branch を切り替えて Unity を流させた。repo には、検証用の checkout を分けて他の checkout を変えない基盤（`tools/Harness/README.md` の「実機の検証の scenario」）が既にあり、それを使わせなかったのはこの担当の誤りである。その結果、run の開始（Unity の起動）の 21 秒後に、別の session が同じ checkout を別の branch に切り替えて commit した。以後の Unity の実行は §5 の冒頭の規則（検証用の checkout）に従う。起動した Player は V3-1 の `b1c0c94d` の写しで、`PlayerKindEndToEndTests.cs` は両方の tree で同じ。Editor の側が切り替えの後の tree を読んだかは確かめられていないが、判定に使う観測（Player の log と record）は Player の写しの物なので、疎通の結論は変えない。判定 C は専用の checkout で流す（PR #285 §5 と同じ）。

**凍結の前の実測の取り直し（2026-12-15、この担当がローカルの Unity で実行。独立設計レビュー 2 回目の N1 と証拠の指摘）。**
- **流した場所:** `tools/Harness/README.md` の「実機の検証の scenario」の基盤。検証用の checkout は `D:\repositories\unity\osm-v\ss1-measure-M`（基盤が作った linked worktree、detached HEAD、基盤の印つき）で、HEAD は research branch `claude/ss1-measure-spike` の `949ed04d`。主の checkout と他の session の branch には触れていない。run id `ss1m-20261215a`、driver は scenario `ss1-measure` の case `spike` 1 つ（`Invoke-ScenarioTests -ExpectedTotal 6`）。
- **流した物:** 1 つの限定 run で `SS1MeasureSpikeTests` の M8・M9a・M9b・M10a・M10b・M10c（filter `^OneStarMaker\.Tests\.SceneSystem\.SS1MeasureSpikeTests\.(M8_|M9a_|M9b_|M10a_|M10b_|M10c_)`）。compile error 0 で、test の file は直していない（測る内容は `949ed04d` のまま）。
- **run の成立:** step `passed`・exitCode 0、XML total 6・Passed 6。Unity は自然終了（`Exiting with code 0 (Ok)`、強制の停止なし）。基盤の `case-end` は `base: ok`、復元の照合（status・HEAD・index）は一致。`-WithGraphics` なし。
- **M8・M9 の値:** 前回（owner の手元、`91d18d7e`）と同じ。M8 は 4 通りとも C が P の Initializing の間に受理されて hook に入り、P は C を待たずに Stable、C の hook の待ちが解けて両方 Stable（事象の順も上の表と同じ）。M9a は旧い Add が元の例外、X は `LoadCanceled` に残り（unload 1 回）、2 回目の旧い Unload は即座に `InvalidOperationException`（not active）、同じ名前の旧い Add は 60 frame の後も pending。M9b は X が `Unloading` に残り（unload 2 回）、2 回目の旧い Unload は正常に戻るが X は終わらず、同じ名前の旧い Add は pending。log も前回と同じ。上の表の結論と §4.3・T23・§4.10 の反映は変えない。
- **M10a（祖先 R を先に載せる）・M10b（R を自動生成）:** 子 C の `OnStabled` が `UnloadScene("R")` を await する合成の T22 の形。どちらも旧い `AddScene("C")` は**例外なく正常に戻り**、`OnStabled` の中の `UnloadScene("R")` も正常に戻り、C・R は `Removed` で辞書から外れ、`Warning` 以上の log は 0。事象の順は `Stable:C`・`Added:C` → C の撤去（`Removed:C`）→ R の撤去（`Removed:R`）。→ T22・AC17 の旧い要求の期待を「正常に戻る」で確定した。
- **M10c（SampleGame の木を写した合成の木。`Out`（NA）→ `Title`・`Session`、`Session` → `Home`、`InGame` → `InSession`（NA）。`Home` の `OnStabled` が `SwitchScene("Out", "InSession")` を await）:** 1 本の旧い `SwitchScene(Title→Home)` は正常に戻り、中の切替も正常に戻り、最後は `InGame`・`InSession` だけが Stable、`Warning` 以上の log は 0。→ **1 本の切替では V3-2 の Error は起きない。**
- **V3-2 の記録の切り分け（保存した `TestResults/s41/ss1-v3-20261215/LaunchPlayableHuman/` を読むだけ。game の log `OneStarMakerLocal/Log/2026-12-15_000.log`）:**
  - `Start requested.` は **2 回**（`23:37:40.300` と `40.491`。`TitleScene.HandleStartRequested` から）。実行の担当の操作の記録は「1 回 click」なので、1 回の click で click の通知が 2 回届いたか、操作が 2 回届いたかは、この記録からは分からない。`TitleScene.HandleStartRequested` は再入を防がずに `SwitchToHomeAsync(...).Forget()` を呼ぶ（`TitleScene.cs:69-74`）ので、どちらでも切替が 2 本走る。
  - telemetry: 2 本目（`SceneTransition` trace `208965250`、`40.491` 開始）の Title の `SceneUnload` は stage `Joined` で 1 本目（trace `208965238`、stage `Completed`）に合流した。Title の撤去の完了の継続の中で、2 本目が先に `OutGameSession`・`HomeScene` を作り（`Create HomeScene` の 1 回目）、Home の `OnStabled` が `SwitchScene(OutGameScene → InGameSession)` を始め、`OutGameScene` の `SceneUnload`（trace `208965296`）が同じ tick に始まった。その後に 1 本目の flow の Add が `OutGameSession`・`HomeScene` を作り直し（`Create HomeScene` の 2 回目）、失敗した。
  - **失敗した Add:** 1 本目の `SwitchScene(Title→Home)`（trace `208965236`、`40.300` 開始、`success=False`）の中の旧い `AddScene("HomeScene")`。`SceneLoad` の記録は trace `208965322`、`targetIdentity=HomeScene`、stage `Failed`、0.43 ms。2 本目の `SceneLoad`（trace `208965268`、`HomeScene`、`Completed`）と `SceneTransition` は成功し、画面は InGame へ進んだ。
  - **stack の全文**（保存した log の `Exception.StackTrace`。外側の行）: `SceneLifecycleManager.TransitionTo` ← `SceneDirector.TransitionSceneState` ← `LoadUnitySceneCore` ← `LoadUnitySceneCore` ← `LoadUnityScene` ← `LoadUnityScene` ← `AddSceneCore` ← `AddSceneRequest` ← `AddScene` ← `SwitchSceneCore` ← `UniTaskCompletionSourceCore.TrySetResult` ← `UnloadSceneRequest` ← … ← `PhaseUnityUnload` ← `PerformUnitySceneUnload` ← `AssetManagement.UnloadSceneAsync` ← `ContentDirectorySession.SessionScene.UnloadCore` ← `UnityContentDirectoryBackend.UnloadSceneAsync` ← `Awaitable.RunContinuation`。続く async の行は `ObserveInFlightException`・`ObserveInFlightAddException`・`SwitchScene`・`TitleScene.SwitchToHomeAsync` を経て同じ撤去の完了の継続へ戻る。`LoadUnityScene` が入れ子なので、遷移に失敗した組は対象の Home ではなく、撤去の始まった祖先の組だと読める〔推論。stack は組の名前を持たない〕。
  - **原因:** 重なった 2 本の切替の後の方の名前だけの Add が、撤去の始まった祖先（OutGameScene の系列）の下に受理され、内部の状態遷移（`Unloading → Loading`）で失敗した。SS-0 の B3（`PreUnloading → Loading`）と同じ類で、**T13 の形**である。T22（Home の形）ではない（M10a・M10b・M10c）。
  - **SS-1 での扱い:** 旧い入口なので T13 の行のとおり `InvalidOperationException` のまま残る（SS-1 では消えない）。直すのは、Framework の側は SS-2（C6、SS-0 の P3）、SampleGame の側は Title の「スタート」の再入を止める事で、どちらも SS-1 の範囲外の不具合として記録する（develop の既存の不具合の調査の task へ渡す）。AC14 の証拠は §5 の AC14 の行の規則（`Start requested.` が 1 回の run だけ。2 回以上の run は取り直し、Error は同じ因果を照合できた時だけ既知の不具合として記録する）に従う。
- **証拠:** Artifact Storage の task `ss1-instance-contract` に固定した（`evidence stage` → `evidence promote`、`locality: promoted`、別 process の `fetch` で 24 file と XML を確かめた）。中身は run root の写し（`driver.jsonl`・`scenario-run.json`・`base/spike/1/` の git の前後の記録・`results.xml`・`step.json`・`unity.log`・driver の script）と、V3-2 の保存した記録の写し（game の log・`player.log`・`started.json`・画面 2 枚）。取得案内（reference と packageSha256）は tracked の外の main checkout の `artifacts/ss1/evidence-guide.md` に置いた。

**外部計画レビュー（2026-12-15、PR #293 の comment、対象 `8dc0b03c`。revision 9）。** 判定は「N1〜N4 の修正は受け入れ。下の局所の整理と証拠の照合、owner の判断の後に A3 の凍結へ進んでよい」。追加のスパイクと全回帰の前倒しは求めない。§2 の 8 点は「文言を変えず N/S/AC と UC で受ける」推奨に賛成（owner の承認の代行ではない）。生の証拠（XML・log・packageSha256）は独立に照合していない（取得案内が tracked の外のため）。既存の証拠の監査で同じ package を取得して照合すれば足りる、との意見。

| 指摘 | 内容 | 採否 | 反映 |
|---|---|---|---|
| 1 | §4.3「待たない呼び手」が案 B の前の記述（Director が一度 await する）のまま | 採る。結果は値で持ち、Director は公開の await を呼ばず、決着の固定の時に台帳から 1 回ログする、に揃えた。test と構造は変えない | §4.3 |
| 2 | AC14 の既知の Error の許容が、`Start requested.` の回数と文字列だけで、SS-1 が起こす別の二重発行・別の失敗まで通しうる | 採る。AC14 の正常経路の証拠を `Start requested.` 1 回の run に限り、2 回以上の run は取り直す。その run の Error は、同じ run の telemetry で V3-2 と同じ因果を照合できた時だけ既知の不具合として記録する | §5 の AC14、§5.1 の V3-2 |
| 3 | PR 本文の「変えるのは 4 行」と 10 行の不一致。§4.3 の解放の失敗の後の 2 回目の撤去が「新旧どちらも」で、旧い Unload の即座の戻りと読み分けられない | 採る。2 回目の撤去で即座に失敗するのは新しい `Remove` だけと書き、旧い Unload は M9a・M9b の今の戻りのままと明記した。PR 本文を直した | §4.3、PR |

**独立設計レビュー 2 回目（2026-12-15、PR #293 の review、対象 `c2ee2f39`。差分の確認。1 回目と同じ session の続き）。** D1・D2・V1〜V4 は解消。凍結の NO-GO は残り 4 点（N1〜N4）で、どれも機械で照合できる、との評価。

| 指摘 | 内容 | 採否 | 反映 |
|---|---|---|---|
| N1（阻害） | T22・AC17 の「旧い要求は `InvalidOperationException`」は観測の読み違い。合成の形では今の code は正常に戻る | 採る。T22・AC17 を「今と同じ戻り方（M10 の値）」に戻し、V3-2 の Error を T22 から外して原因を切り分ける。research branch に M10（`949ed04d`）を足した。revision 9 で M10a・M10b（正常に戻る）を T22・AC17 に入れ、V3-2 の Error を T13 の形と特定した。AC14 の基準に Error を契約として入れず、例外を `Start requested.` が 2 回以上の run の 1 行に限った | T22・T13・AC17・§4.3・AC14・§5.1 の V3-2 と取り直し |
| N2（阻害） | Q41 の名指しの既存 test は赤にならない（`SwitchScene` の token は中の Add に渡らない） | 採る。名指しを新規の test だけにし、D2 a の根拠を B6 に替えた | §2・§4.10・§5・Q41 |
| N3 | 窓の中で NA の子を旧い Unload する順序が §4.10 に無い | 採る。「変える」の行と test を足した（10 行） | §4.10・§5 |
| N4（阻害） | S7 の grep が今の code でも 0 件 | 採る。今の code に当たる 3 pattern にし、base で 1 件以上・GO で 0 件を記録する | §5 |
| 小 1〜7 | 表の全域性、Q2 の 1 本 1 誤り、NA の群の根の定義、残った「世代ごと」、§5.1 の V3 の行、D2 c の理由、PR の状態 | 採る | §4.4 の 11 行目・Q2/Q4・§4.3・AC10・T20・§3・§4.13・§5.1・§4.10・PR |
| 証拠 | M8・M9 の証拠の置き場が本文に無い。M8・M9 の run の間に主の checkout が切り替わらなかったか不明 | 採る。M8・M9・M10 を検証用の checkout の同じ run で取り直し、証拠を Artifact Storage に固定した（revision 9） | §5.1 の「凍結の前の実測の取り直し」 |

**独立設計レビュー（2026-12-15、PR #293 の review、対象 `8dfdc61c`。owner の依頼で全体を独立に読んだ。新しい session だが同じ系列）。** 判定: 設計の凍結は NO-GO（阻害 D1・D2）、検証計画の凍結は NO-GO（阻害 V1〜V4）。構造の作り直しは要らず、規則と表の追記で閉じる、との評価。

| 指摘 | 内容 | 採否 | 反映 |
|---|---|---|---|
| D1（阻害） | 世代ごとの締切で、NA の子が親と食い違う（親の Unity ロード中の取り下げで N だけ取り消され、P が Ready に達しない） | 採る。締切・取消の source・需要の単位を NA の群にする（案 A） | §4.3・§4.4 の表・T2・T8・T29・AC5-e・Q36・§4.13 |
| D2 a | 締切の後の旧い取消 | 保つ（旧い入口の token は締切の後は需要を外さない）。根拠は SS-0 の B6（2 回目の N2 で、既存の test の名指しを外した） | §4.10・§4.12・§2・Q41 |
| D2 b | 祖先のロード中の旧い Unload | 変える（窓の中で取消）。既存の言明は通る | §4.10・T31・§2・Q40 |
| D2 c | 保留の後の同じ名前の Add | 変える（保留も `IsClosing`、次の世代）。言明する既存の test は無い | §4.10・T30・API の `Find`・`IsClosing`・Q39 |
| D2 d | 子の手順の開始の時点 | 保つ（受理の時に Active でない親は `OnStabled` の後）。案 C は採らない | §4.9・API の `AddChild`・§4.10 |
| P1 | 確定してから観測する規則を、Ready 以外の決着にも | 採る | §4.3・AC5-f・Q37 |
| P2 | 例外の型と UC-h の漏れ | 採る。共通の基底 `SceneAddException`、UC-h に ODE。閉鎖は ODE のまま（PR #285 と Remove に揃える）と明記 | §4.2・UC-h |
| P3 | `AsUniTask()` | 採る | §4.2 |
| P4 | 名前の Remove で対象が無い時の値 | 採る。`SceneEndReason.None = 0` | §4.2 |
| P5 | T23 の後続の Add が毎 Tick 世代を作る | 採る。世代を作らず `Rejected`（`ReleaseFailed`）。通過待ちの世代も同じ時点で終える | §4.2・§4.3・T23・§4.10・AC7-d |
| P6 | T13・AC12 が内部の状態遷移の失敗を合格例にする | 採る。新しい入口は `ParentRemoved`、旧い入口は今の型 | T13・AC12-b |
| P7 | 用語（公開の終わり、`Find`、`IsClosing`、N7） | 採る。公開は「Stable で `IsClosing` でない間」 | §4.2・N7 |
| 案 B | 要求の結果を値で持ち、例外は await の時に作る | 採る（未観測例外が構造上出ない。AC11 を決定的にする） | §4.2・AC11 |
| 案 C | OnDemand の子の開始を親の Stable に揃える | 採らない（今より遅れる） | §4.9 |
| 案 D | 締切を無くす | 採らない（レビューも退けた） | — |
| V1（阻害） | 名指しの test と patch の対応が無い | 採る。AC の場合ごとの test の完全名・止める点・観測、patch ごとの名指しの method、§4.10 の行ごとの test を凍結する | §5 |
| V2 | 全部の test を通る誤った実装 6 つ | 採る。1→AC5-e・Q36、2→AC5-f・Q37、3→案 B で構造的に消す、4→AC21 と機械検査、5→Q38、6→AC5・AC7 に旧い `Ended` の assert | §2・§5 |
| V3（阻害） | AC14 の検証経路が凍結の前に確かめられていない | 採る。`PlayerKindEndToEndTests.BuildPlayable`→`LaunchPlayableHuman` を名指し（V3-1 で `LaunchPlayable` は InGame に届かないと分かった）。V3-2 で疎通済み | §5、§5.1 の V3-1・V3-2 |
| V4（阻害） | `SceneDemandPolicy` の表の正本が無い | 採る。§4.4 に表を置いて凍結 | §4.4 |
| 削減 | Q14/Q21、Q5〜Q7 の統合、Q19・Q35・Q34 を外す、E5 を AC12 へ、AC20 の a・c を 1 fixture | 採る | §5・AC12・AC19・AC20 |
| 層の割り当て | 台帳の計算を Unity に依らない部品にする | 採らない（SS-2 で再び比べる）。理由は §5 | §5 |
| 境界 | `CleanupFailure` を SS-2 へ送る切り方 | 採らない。外部計画レビュー 1 巡目の E3 が元の失敗と解放の失敗の区別を求めた | — |

E1〜E3 は中核の契約を足したので、外部計画レビューの 2 巡目で、§4.3・§4.4・T23〜T28・AC18・AC20 の確認を受けてから凍結する。目的レビューと代替構成のレビューの入力は変えていないので取り直さない。

- A2: 済み（上の 3 件）
- A3: 統合済み（2026-12-14）。**凍結済み**（2026-12-15、owner の指示。対象 revision 11。§0 の A3 凍結記録）

## 6. Phase B 実装結果

- 実装:
  - **世代（個体）の台帳と生成の手順**（§4.3・§4.4〜§4.6）。`SceneInstance`（`SceneLifetime.cs`）を受理の時に作り、`ScenePair.Lifetime` に結ぶ。生成の手順は要求から切り離した世代ごとの flow（`SceneDirector.Loading.cs` の `RunGeneration`）で、締切と取消の source は NecessaryAlways の群（`SceneGroup`、`SceneDirector.Instances.cs`）ごとに持つ。締切は群の根の Unity ロードの開始。需要は外部の要求の閉包（対象・祖先・Lineage）と IA の子の規則で数え、§4.4 の表は純粋な `SceneDemandPolicy` に置いた。
  - **Ready の公開**（§4.3）。Ready の固定 → 撤去の判定と `IsClosing` → 要求の固定 → `SceneEventType.Ready` → 観測の公開 → 撤去の開始、の順。service は Stable で公開し、撤去の開始で外す。保留（旧い Unload の Deferred・Remove の印・回収の予約）は個体の Ready で Director が消費する（§4.11）。
  - **失敗の回収**（N5）。失敗した群だけを回収し、他の需要が残る祖先と Ready に達した祖先は残す。回収の中で実体の解放が投げた個体は `ReleaseFailure` を保存して残し、要求は `CleanupFailure` 付きで決着する（E3・T23）。
  - **新しい入口**（§4.2）。`IScenes`（`Add`・`AddChild`・`Remove`・`Find`・`Closed`・`Events`）、`ISceneInstance`、`SceneRequest`・`SceneAddOutcome`・`SceneRemoval`・`SceneAddOptions`・例外 3 型。SceneBase に `Scenes`・`Self`・`ParentScene`・`SceneOperations`・`SceneVolumes` を登録の直後に注入する（`BindInstance`。偽の Director の個体では読むと `InvalidOperationException`）。`SceneEvent.Instance`。
  - **旧い入口の写し**（N6・§4.10）。`AddScene`・`BeginAdd` は同じ世代の上で戻り方だけを今と同じに写す。先発の要求が表示（Show / Hide）と SceneLoad の span を持ち、後処理（afterOnLoadedTask・Completed・Hide・保留の撤去の Ended・遷移計画）の後に戻る。`SceneOperation` の `Request`・`Target` は何度でも・同時にも待てる。
  - **telemetry と観測**（§4.14）。`SceneLoad`・`SceneUnload`・`ScenePhase` の payload に個体の連番（`TelemetryPayload.InstanceSequence`）を足した。DebugSocket の wire（`DebugTelemetryPayloadV1` の Key 21、YAML から再生成）と JSON の file sink（`payloadInstanceSequence`）にも写す。span の名前と stage の文字列は変えていない。`osm.scenes` の行に `instanceSeq`・`admittedRequests`（その個体を閉包に持つ受理済みで未決着の要求の数）・`parentReclaim` を後ろに足した。新しい入口の `Remove` も旧い Unload と同じ語彙で SceneUnload を記録する。
  - **SampleGame の 4 か所**（S7・§4.16）。`InGameSessionScene` は注入された口だけで季節枝を組む（downcast を消した。`SceneDirectorStreamingBackend(ISceneOperations, ISceneQuery)` を足した）。`PlayerScene` は hook の外の継続で `ParentScene.WaitService<IInGameSessionServices>` を待つ。`HpGaugeScene` は `Scenes.AddChild(Self, "ConfirmDialog")`、`ConfirmDialogScene` は `Scenes.Remove(Self)`。`SessionSeasonController` の季節・源流の Add は `ReadyAdder(IScenes)`（`Scenes.Add` の await で Ready の個体を得る）で、Stable の polling を消した。
  - **test**。新規 7 class（`SceneInstanceContractTests`・`SceneDemandTests`・`SceneFailureReclaimTests`・`SceneLegacyCompatTests`・`SceneBoundChildTests`・`SceneDemandPolicyTests`・`SceneEventIdentityTests`）。§5 の名指しの method は全部ある（機械で照合。69 件と Q の 32 件）。§2 の 3 件の言明を書き直した（method 名は §5 から辿れるよう据え置き）。
- HANDOFF との差（B 適応。凍結した条件の意味・合否は変えていない、と B は判断した。判定 C で確かめてほしい点を太字にした）:
  1. **§4.13 の段 1〜7 をまとめて入れた。** 段 2（生成の実行者の移し替え）と段 7（旧い入口の写し）は同じ flow の上で書くので、段 2 の時点の旧い戻り方の写しは捨てる前提の code になる。止める点の確認（既存の test が全部通る）は、まとめた head の T1 で行った（下の実行の記録）。公開の型も段 8 を待たずに public で置いた（間に外の利用者が居ない）。
  2. **（revision 12 で決定。下の「Phase A へ戻した項目」の 1）§2 の「保つ側」の一覧と T11 の食い違い。** `DistanceBranchClosureTests` の `ReclaimFromEventAsync` の 3 method（`CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild`・`CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel`・`CloseAtPreLoaded_StabledCancel_ReclaimsChild`）は、子の PreLoading・PreLoaded の通知から親を外し、「取消は子を止めず Stable に達する（`Added` 1）」と言明していた。新しい締切は群の根の Unity ロードの開始なので、PreLoading・PreLoaded は窓の中で、T11 どおり子は取り消される（`CancelCleanedUp` 1、`Added` 0、旧い Add は正常に戻る）。凍結した T11 に合わせて言明を書き直し、method 名と trigger は残した。Stable の後の hook の例外の設定は、子が hook に届かないので効かない（その場合の観測は AC7 と AC6 の test が持つ）。
  3. **§4.10 の「先発の取消で合流者にも OCE」を変える行に当たる、一覧の外の test。** `StreamingIntegrationTests.JoinedAdd_AfterLeaderCanceled_EventuallyLoads` は「合流側は未ロードのまま戻りうる」と言明していた。合流者は自分の需要で続くので、PreLoad の gate を開けてから合流者を待ち、セルが載る事を見る形にした。
     S7 の移行に伴い、`GameSceneCommandTests` の 2 件（偽の controller へ `AddScene("ConfirmDialog")`・`UnloadScene("ConfirmDialog")` が届く事を言明していた）を、実 Director の上で「自分の個体の下に開く」「自分の個体を外し、開いた側が `Removed` を読める」を見る形に書き直し、名前を `HpGaugeScene_HandleOpenDialogRequested_OpensConfirmDialogUnderSelf`・`ConfirmDialogScene_HandleDecided_RemovesSelf` に変えた。`ScenesDebugCommandTests` の期待の JSON に足した 3 項目を入れた。
  4. **§5 の観測の 3 か所を、凍結した本文に合わせて読んだ。**
     - （revision 12 で決定。「Phase A へ戻した項目」の 2）`NameOnlyAdd_ChildStartsAfterAncestorStabled`（D2 d）: §5 は「祖先の `StabledAction` の gate の間、子の `PreLoad` 0」と書くが、今の順（保つ）では子の PreLoad は祖先の Unity ロードより前に走る。§4.9 の本文（「子の Unity ロードは祖先の `OnStabled` の完了の後」）に合わせ、gate の間に見るのは子の Unity ロード（0 回・Loading に入らない）にした。
     - （revision 12 で決定。「Phase A へ戻した項目」の 3）`UnloadNecessaryChildInWindow_GroupContinues`（N3）: N は P の PreLoad の後に登録されるので、P の PreLoad の gate の間には N が居ない。同じ窓（群の締切の前）の N の PreLoad の gate の間に `UnloadScene("N")` する形にした。
     - `UnloadDuringAncestorLoad_CancelsInWindow`（D2 b）: 対象が窓の中で取り消された後、祖先 World は需要が 0 の締切の後の個体なので、§4.6 の α どおり Ready の後に `Withdrawn` で外れる。§5 の行はこの点を書いていないので、α の観測を言明した。
  5. **旧い入口の戻り方の写しで、§4.10 に行の無い経路を今のまま保った。**
     - 締切の後の hook（OnLoaded）が投げた `OperationCanceledException`: 個体は `Failed` で回収し、旧い Add は今と同じく正常に戻る（`SceneDirectorContentLoaderTests.FailureAfterLoaderSuccess_RemovesTheRecordWithThePair("canceled")`）。
     - 親の撤去で止まった子（B2）: 止まった時点で親が辞書から外れていれば `InvalidOperationException`（"Parent scene is no longer managed"）、親が撤去の途中なら今と同じく正常に戻る。
     - 撤去の列挙が失敗し、実際の撤去の前に中断した組: 個体の合流を開き直し（`Reopen`）、中断の間に受理されて通過を待っていた次の世代は前の個体へ戻して終える（旧い入口はその個体で戻る。`SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims`）。
     - 失敗の回収: 回収の前に撤去を始めていた member は子から順に 1 回再開し、回収の前の撤去で解放が投げた個体は 1 回だけやり直す（`Recover_*` の 3 件）。回収の中の解放の失敗は再開せず残す（M9）。
     - 表示の失敗: 先発は受理を先に行い、表示が済むまで生成を始めない。表示の失敗は世代の失敗（取消なら取り下げ）として合流者へ同じ例外の object を返し、先発は span を終えずに同じ例外を投げる。
     - ログ: 新しい入口の要求の失敗は個体ごとに 1 回、元の例外をログする。解放の例外は投げた所（回収・撤去の flow）が 1 回ログする。解放の失敗で残った個体への 2 回目の `Remove` は待たずに失敗し、ログしない。
  6. **telemetry の連番を DebugSocket の wire まで載せた。** PROTO-00 の golden（`protocol/debugsocket/fixtures/proto00/` の telemetry の 3 file）を、意図した契約の変更として更新した（payload の配列が 21 → 22 要素、末尾の nil が 1 つ増える。framed の長さも 1 byte 増える。README に記録）。DebugStudio の契約の test 38 件は通った。§4.14 の「DebugStudio は未知の項目を読み飛ばすか」は、DebugStudio の DTO を同じ YAML から再生成したので、この branch の中では読み飛ばしに依らない。
  7. **`SessionSeasonController` の Add の本体を関数で受け取る。** 偽の Director では `SceneRequest`（internal の constructor）を作れないので、constructor に `Func<string, CancellationToken, UniTask<SceneBase>> addReady` を足した。本番は `ReadyAdder(IScenes)`、`SessionSeasonControllerTests` の偽物は旧い流れ（Add の後に同じ個体の Stable を待つ）を test の側で持つ。発行の記録（停止後の拒否・枝の終了処理の待ち）は今と同じく Add の前に取る。
  8. **編集の手段。** 一部の file の編集を、`Edit` の代わりに置換の script で行った（差分は置換した所だけ。生成物の再生成は codegen）。
- Phase A へ戻した項目（2026-12-15、owner の指示「伝えて」で戻した。**2026-12-16、owner が 3 か所とも推奨案どおりに決めた**（revision 12。§0 の記録）。外部実装レビューの意見で、1 は `UnloadCount` を 1 のまま見る、3 は `Ready:P` の後に `Removed:N` を見る、を足した。test はこの決定に合わせて B が直す）:
  1. **`DistanceBranchClosureTests` の `ReclaimFromEventAsync` の 3 件は「保つ」か「逆になる」か。**
     - 食い違う行: §2 の「読んで『保つ側』と確かめた test」（「C4 でも撤去は 1 回、旧い要求の戻り方は同じ」）と、§4.5 の T11（親の撤去がロード中の子を見つけた時、締切の前は取消の掃除）・N4。§2 の「言明が SS-1 で逆になる test」の 3 件にも入っていない。
     - 観測: base `b5513b47` の test は、子の PreLoading・PreLoaded の通知で親（Spring の季節）を外し、`Added:<cell>` 1・`UnloadCount` 1・`OnStabled` の例外の場合は元の例外が旧い Add へ届く、を言明し、base の T1 で通っていた。新しい締切（群の根の Unity ロードの開始）では PreLoading・PreLoaded は窓の中なので、T11 どおり子は取り消され、`CancelCleanedUp` 1・`Added` 0・旧い Add は正常に戻る。元の言明のままでは新しい code で落ちた（run `ss1b-wip4`）。
     - 推奨: T11 を正とする。§2 の「保つ側」から 3 件を外し、「言明が逆になる test」に足す。旧い呼び手の副作用が変わる（`OnStabled` の例外の場合、元の例外が届かず正常に戻る）ので、§4.10 に「変える」行を 1 行足す。逆に「保つ」を正にすると、親の撤去で見つけた窓の中の子だけ取消を効かせない例外を T11・N4 に作ることになる。
  2. **D2 d の §5 の行の観測は「子の PreLoad 0」か「子の Unity ロード 0」か。**
     - 食い違う行: §5 の D2 d の行（「祖先の `StabledAction` の gate の間、子の `PreLoad` 0」）と、§4.9（「子の Unity ロードは祖先の `OnStabled` の完了の後」。`Loading.cs:368-381`・`:726-730`・`:844`）・§4.10 の D2 d の行（保つ）・I3。
     - 観測: 今の順（base と B の候補の head）では、名前だけの Add の子の PreLoad は祖先の Unity ロードの前に走る（締切は祖先と対象と子の PreLoad の後。§2 の現況）。表のとおり「子の PreLoad 0」を言明すると、`ss1b-wip6` で落ちた。B の候補の head は「gate の間、子の Unity ロードは始まらず Loading に入らない」を言明し、通っている。
     - 推奨: §5 の行を「子の Unity ロード 0」に直す（表の誤記として）。「子の PreLoad 0」を正にすると、親子のロード順を変える（I3・§4.10 の「保つ」に反する）。
  3. **N3 の §5 の行の手順は「P の PreLoad の gate」か「N の PreLoad の gate」か。** （2 と同じ種類の変更なので B が足した）
     - 食い違う行: §5 の N3 の行（「P の PreLoad の gate の間に `UnloadScene("N")`」）。
     - 観測: NA の子 N は P の PreLoad の後に登録される（今の順）ので、P の PreLoad の gate の間は `UnloadScene("N")` の相手が居らず、N3 の場面にならない。B の候補の head は、同じ窓（群の締切の前）の N の PreLoad の gate の間に Unload し、言明（P と N が Ready、N だけ後で `Removed`、P は残る、旧い Add は正常に戻る）はそのまま通っている。
     - 推奨: §5 の行の gate を「N の PreLoad」に直す。言明と合否は変えない。
- 外部実装レビュー（`474d9a92` への comment、2026-12-15 14:58 UTC。Phase C の進行は NO-GO）への対応（B の作業。どれも凍結した N・AC・§4 の本文に実装が届いていない所で、凍結した条件は変えない）。**全部を implementation head `47e4eed4` で直した。** 製品の変更と test（どれも既存の判定必須の class の中。判定 C の class 単位の限定 filter に入る）:
  1. 自動生成した祖先への合流者が取り残される。→ 止まった手順（取り下げ・取消・失敗）が進めていた祖先のうち、他の需要で残り Ready の前の最も深い物を、新しい生成の flow へ引き継ぐ（`HandOverSurvivingAncestors`、span は作らない。自分の flow が動いている祖先には任せる）。test: `SceneFailureReclaimTests.AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady`。
  2. 撤去の予約が名前だけの子の需要で解けない。→ 名前だけの Add で親がまだ Active でない時、受理の時点で生きた祖先を閉包へ足す（`AddLiveAncestorsToLineage`）。手順が後で閉包を広げた時も、足した祖先の群に予約があれば評価し直す（`ExtendLineage`。表の 7）。test: `SceneDemandTests.ReservedAncestor_NameOnlyChildAdd_LiftsReservation`。
  3. `Remove` の失敗が待ち手に届かない。→ 撤去を所有した処理の結果で決着させる: Ready の後の撤去（`RunReadyRemoval`。個体が終われなければ `Remove` は解放の例外か撤去の例外で失敗し、旧い Add もその例外を投げる。base の旧い Add の保留の消費も撤去の例外を投げていた）、新しい `Remove` の撤去（子の解放の失敗で中断し親が合流を開き直した場合も失敗で決着）、親の撤去が所有した子孫（`RemoveScene` の catch）、旧い Unload が所有した撤去（合流した `Remove` を同じ例外で）。回収で終われなかった個体の `Remove` も元の失敗で決着する。test: `SceneFailureReclaimTests.DeferredRemoveReleaseFailure_FirstRemoveFails`・`ParentRemoveChildReleaseFailure_RemoveFails`・`LegacyUnloadReleaseFailure_JoinedRemoveFails`。
  4. Ready の通知からの `Remove` が公開に割り込む。→ 公開の観測（通知と継続）の間の `Remove` は合流を閉じるだけで、撤去は公開の順の 6 で始める。群の根でない NA の子への Ready の後の `Remove` は、群の根の Ready（または終端）まで遅らせる。test: `SceneInstanceContractTests.ReadyNotification_Reentry` の (c) に「通知の中の PreUnloading 0」「要求の継続の時点の PreUnloading 0」を足した。`SceneInstanceContractTests.NecessaryChildRemovedBeforeRootReady_WaitsForRoot`（N の Ready の通知の中と、P の `OnLoaded` の gate の中の 2 場合。P の `OnLoaded` の時に N が居る、`Ready:P` の後に N の PreUnloading）。
  5. IA の子の PreLoad の失敗が親の失敗になる。→ IA の子の PreLoad は別の待ちで、失敗はその子の群だけを回収する（ログは Unity ロード以降の失敗と同じ `Incremental load failed`）。親の Unity ロードは回収済みの IA の子を飛ばす。test: `SceneFailureReclaimTests.IncrementalChildPreLoadFault_DoesNotFailParent`。
  6. Ready の親の群に作り直した NA の子が入る。→ Ready に達した親の下に作る NA の子は自分が群の根になる。終わった member は群から外す。test: `SceneFailureReclaimTests.RecreatedNecessaryChildFault_KeepsReadyParent`（往復 2 回で P の群の member 数が 1 のまま、作り直した N の `OnStabled` の失敗で P が残る）。
  7. 旧い入口の先発に共有の生成と後処理が依る。→ 旧い要求の後処理（`afterOnLoadedTask`・Hide・Ready の後の撤去の Ended・遷移計画）は、Ready の公開で選んだ 1 つの旧い要求（この世代を作った旧い先発、居なければ最初の旧い要求）が行い、他の旧い要求はその完了を待って同じ結果（例外を含む）を受ける。後処理の途中の個体への旧い Add も同じ完了を待つ。旧い先発の Show が呼び手の取消で止まった時は先発の需要の取り下げとして扱い、世代を止めない（他の Show の失敗は今と同じく世代の失敗）。test: `SceneLegacyCompatTests.LegacyLeaderShowCanceled_JoinedNewRequestContinues`・`NewLeaderLegacyJoiner_StartsTransitionPlanOnce`・`LegacyJoiner_SharesLeaderPostProcess`。
  8. Dispose で最新でない未登録の世代が終わらない。→ 終わっていない全部の世代の台帳（`_live`）を名前の最新の索引（`_latest`）と分けて持ち、閉鎖と親の撤去の未登録の世代の検索に使う。test: `SceneInstanceContractTests.Dispose_ClosesSupersededUnregisteredGeneration`。
  - 判定の前に直す test の観測: Q28（`ServiceWithdrawnAtClosing_AndTypeMismatch` は P の `StabledAction` を止め、Stable かつ未 Ready の間に C の hook で取る）、AC4・AC16（`HasReachedReady` と `WhenEnded` の Pending で見る）、AC18-a（N の PreLoad で止め、N の登録の後に両方を取り下げ、両個体の終端の理由 `Withdrawn`・未 Ready・旧い `Ended` の `CancelCleanedUp` を見る）、120 frame の上限（`SceneOperationTestBase` に `Within` を足し、新しい 6 class の全部の await と `CaptureAsync` を上限つきにした）、`SceneEventIdentityTests`（世代ごとに通知と ScenePhase の記録を区切り、両方の世代で空でない事と連番を見る）。revision 12 の 3 か所: `DistanceBranchClosureTests` の 3 件は `UnloadCount` を 1 のまま（`Is.EqualTo(1)`）、N3 は `Ready:P` の後に `Removed:N`。
  - **B が見つけて直した事（B 適応。N3 の実装の不足）:** AC4-b を個体の Ready で見直すと、NA の子 N へ直接 Add した要求を取り下げた時、その要求が受理で作った N の世代（未登録）は自分だけで需要を数えて閉じ、親の手順が別の N の世代を作っていた（名前では Ready なので、Stable で見る旧い観測は通っていた）。未登録の NA の子の需要に、登録の時に入る親の群の根の需要を足した（`GroupRootOf`）。凍結した条件（N3「木が求める子を外部の取り下げで止めない」・§4.4 の閉包）は変えない。
  - **§5 の表の「止める点」との差（revision 12 で B の作業とした観測の直し）:** AC18-a は「P の `PreLoadAction` の gate」から「N の `PreLoadAction` の gate」へ、AC19-c（Q28）は親の `StabledAction` の gate を足した。観測と期待値の向きは表のまま（強めただけ）。§5 の表の名指しの method は 118 件とも存在する（機械で照合）。
- 外部実装レビューの再確認（`47e4eed4` への comment、2026-12-15 22:31 UTC。NO-GO、阻害 2 件、局所の修正で足りる）への対応（B の作業。凍結した条件は変えない）。**implementation head `05dc90a9` で直した。**
  1. 遅らせた `Remove` の撤去が失敗して開き直した個体への次の `Remove` が、所有者の無い予約（`RemoveAfterReady`）に合流して待ち続ける（N8・AC10・AC15）。→ 予約は撤去を始める時（`StartRemovalAfterReady`）に消費し、`Reopen` でも消す。実行中の撤去への合流は撤去の所有（`Claim`）で見る。test: `SceneFailureReclaimTests.DeferredRemoveReopened_NextRemoveSettles`（`Ready:P` の通知の中の `Remove(P)`、C の解放が 1 回だけ投げる。最初の `Remove` は解放の例外、P は開き直し、次の `Remove` は上限の frame の中で撤去を実行して `Removed` で決着する。失敗で決着する場合は `WhenEnded` を完了させない）。
  2. 旧い Unload が、Ready に達した NA の子を群の根の Ready の前に撤去する（N3・T26）。→ 新しい入口の `Remove` と同じ判定（`ShouldDeferReadyRemoval`: Ready の公開の観測の最中か、群の根がまだ Ready でない NA の子）を旧い Unload にも通す。旧い Unload は保留（`Deferred`）を立てて今と同じく即時に正常に戻り、撤去は Ready の後の撤去（保留の消費）で行う。Ready の前でロードの後（`Initializing`・`Stable`）の NA の子も、ロード中と同じ保留にする。test: `SceneLegacyCompatTests.LegacyUnloadNecessaryChildBeforeRootReady_WaitsForRoot`（N の Ready の通知の中と、P の `OnLoaded` の gate の中の 2 場合。P の `OnLoaded` の時に N が居て PreUnloading 0、旧い Unload は正常に戻る、`Ready:P` の後に N の PreUnloading、N は `Removed`、P は残る）。
  - **2 の帰結で直した事（B 適応）:** 既存の `SceneDirectorFailedLoadCleanupTests.Recover_ResumeHookKeepsFailing_DoesNotSkipSiblingCleanup` は、P の ViewIn の間（群の根の Ready の前）に NA の子 ChildA を旧い Unload して撤去を先に始めさせる形で、2 の修正の後は撤去が保留になる（旧い Unload は例外でなく正常に戻る）。その後の P の失敗の回収は、根の撤去の中で ChildA の PreUnload が投げると根が開き直して止まり、兄弟 ChildB と根 P を残していた（回収の「1 個体の失敗で兄弟の回収を止めない」に反する。開き直しで根の `Failed` の決定も消え、旧い Add が正常に戻っていた）。回収は、根の撤去が止まって根が Active で残ったら、回収の決定を置き直し、撤去を始めた member を 1 個体ずつ再開してから根をもう 1 回撤去する（解放が投げた個体は繰り返さない）。test の言明（P・ChildB は残らない、ChildA は PreUnloading に残る、旧い Add は元の例外）は変えず、前半を「旧い Unload は保留で正常に戻り、ChildA の撤去は始まらない」に、ChildA の PreUnload の例外の log を 2 回（根の撤去の中と再開）に直した。§2 の「旧い副作用に頼る test」の一覧には無かった test である。
  - PR 本文の「変える」10 行を 11 行に直した（revision 12 に合わせる）。
- 外部実装レビューの 3 巡目（`05dc90a9` への comment、2026-12-15 23:09 UTC。NO-GO、阻害 2 件。前回の 2 件は元の再現で閉じたと確認）への対応（B の作業。凍結した条件は変えない）。**implementation head `a04718f2` で直した。** どちらも、失敗の回収で根の撤去・取消の掃除が子孫の 1 回の hook の例外で止まった時に、正常な兄弟や根が残る経路。
  1. 根の OnLoaded が投げると（根は WaitLoadChildScene で Active でない）、回収の 2 回目に入れず、根と兄弟が残る（N5・AC7・§4.4）。→ 回収の 2 回目の通過の条件から根の Active を外し、「根の撤去・取消の掃除が子孫の失敗で止まった」記録（下の 2）で入る。止まった取消の掃除は済んだ扱いにしない（`CleanupCompletion` を失敗で外す）ので、2 回目で根の掃除の本体に入れる。取消の掃除は、撤去を始めた子を自分で掃除せず、その所有者（または回収の引き継ぎ）に任せる。test: `SceneFailureReclaimTests.RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes`（P の `OnLoaded` を gate で止め、NA の子 A・B が Ready の後に A を旧い Unload（保留）、gate を例外で開く。A の PreUnload は 1 回だけ投げる。旧い Add は元の例外、P は `Failed`、A は `Removed`（先に保留した旧い Unload の決定が先に立つ）、B は `ParentRemoved`、A の PreUnload は 1 回だけ再開、何も残らず、同じ名前の再発行が上限の frame の中で Ready）。
  2. 回収の 2 回目が群の member に限られ、同じ撤去が所有して途中まで進めた IA の兄弟が残る（N3・N5・§4.4・I4）。→ 根の撤去（`RemoveScene`）と取消の掃除（`CleanupCanceledSceneCore`）が子孫の失敗で止まった時、その試行が所有した子孫を根の組に参照のまま記録し（`StrandedDescendants`）、回収の 2 回目がそれを深い物から再開してから根をもう 1 回回収する。終わった物・別の処理が所有する物・解放が投げた物・撤去を始めていない物は再開しない。再開が失敗した物の `Remove` の待ち手はその例外で決着させ、群の外で残った物もログする。test: `SceneFailureReclaimTests.RootStabledFault_IncrementalSiblingOfFaultedChild_IsReclaimed`（A は NA、B は IA。B の Ready の後に P の `OnStabled` を投げさせ、A の PreUnload は 1 回だけ投げる。旧い Add は元の例外、B は `ParentRemoved`、B の Unity の解放は 1 回、何も残らない）。SS-2 の「親が全子孫を待つ」の前倒しではなく、始めた撤去の実行者が消える事の修正である。
  - test の観測: `SceneDirectorFailedLoadCleanupTests.Recover_ResumeHookKeepsFailing_DoesNotSkipSiblingCleanup` の旧い Add の例外を、ViewIn の元の例外の message で確かめる（ChildA の PreUnload の例外との取り違えを通さない）。前回の 2 回目の通過（根が Active で開き直した時だけ）は、上の記録で入る形に置き換えた。
- 外部実装レビューの 4 巡目（`a04718f2` への comment 2 件、2026-12-15 23:40 UTC と 2026-12-16 00:01 UTC。NO-GO、阻害 2 件。3 巡目の 2 件は元の再現で閉じたと確認）への対応（B の作業。凍結した条件は変えない）。**implementation head `c8924e8a` で直した。**
  1. 親の回収が、Unity ロード中の IA の子を待たずに取消の掃除へ入れ、実体のロードが掃除の後に完了して外す持ち主が居なくなる（N3・N5・§4.4。base は要求が作った組の全部のロードを待ってから分類していた。回収の単位を群にした時に落ちた後退）。→ 取消の掃除は、締切を越えた別の群の子のうち Active でなく撤去も始めていない物の進行中のロードの決着を待ち、待った後の状態で分類する（Ready に達して回収の予約で撤去が始まった子は所有者に任せ、ロードが取り消された子は掃除する）。test: `SceneFailureReclaimTests.RootLoadedFault_LoadingIncrementalChild_ReclaimedAfterItsLoad`（I の Unity ロードを gate で止め、P の `OnLoaded` を投げさせる。gate の前は I の `WhenEnded` が Pending で実体の解放 0、開いた後に解放 1 回・`ParentRemoved`・残留なし、解放はロードの完了の後）。
  2. 取消の掃除が再帰の先（P → M の M）で止まると、記録が M に残り、根 P の回収が 2 回目に入らない（N5・AC7・§4.4）。→ 再帰の先の掃除が止まったら、その記録を親の組へ移して投げ直す（根まで届く）。記録は撤去・取消の掃除の試行の始めに消し、前の試行や開き直した撤去の古い記録を拾わない。止まった掃除は済んだ扱いにしないので、2 回目で根から M まで掃除し直す。再開の上限（1 回）、元の例外、別の所有者・解放が投げた個体を巻き込まない事は前回のまま。test: `SceneFailureReclaimTests.NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes`（P → M → A・B、M の `OnLoaded` が投げ、A の PreUnload は 1 回だけ投げる。元の例外、P は `Failed`、M・A・B は `ParentRemoved`、A の再開 1 回、B の解放 1 回、残留なし、P の再発行が Ready）。
  - 後続への入力（非阻害。SS-5 の A1 で読む）: 同じ comment（00:01 UTC）が、`SceneDirector` の partial の行数（2,947 → 5,385 行）と分割の 3 点（回収の引き継ぎを持つ所を先に 1 つにする、寿命の調停の中の純粋な判定〔需要・回収の対象の選択・子の分類〕を `SceneDemandPolicy` と同じ形で外へ出せるか、「個体の手順を先に切り出さない」を SS-2 の A1 でこの規模を入力に見直す）を出した。SS-1 では割り直さない。原文は PR #293 の comment。5 巡目の comment（2026-12-16 00:14 UTC。partial 8 file の計 5,428 行）は、「記録は届いたが、読む時点が過ぎている」形（上の 5 巡目の 1）を分割の前の回帰の case に残す事、どの個体を誰が引き継ぎ何をもって回収の完了とするかを 1 か所で追える形にする事、ロードの待ちの前後で変わる子の分類を待った後の状態を入力にする判定として分ける事を足した（SS-2・SS-5 の A1 で読む）。
- 外部実装レビューの 5 巡目（`c8924e8a` への comment、2026-12-16 00:14 UTC。NO-GO、阻害 1 件。4 巡目の 2 件は元の再現で閉じたと確認）への対応（B の作業。凍結した条件は変えない）。**implementation head `bf162b83` で直した。**
  1. 根の再試行の中で初めて止まった子孫の記録に受け手が居ない（N5・§4.4・T7）。P → {X, M}、M → {A, B} で、根の掃除がまず X で止まり、X を再開した後の根の再試行で初めて M の先の A で止まると、その記録を読まずに回収が終わり、A・B・M・P が残っていた。→ 回収は、再開を試みた個体を参照で持ち、根の試行が残した記録に、まだ再開を試みていない個体がある間だけ、引き継いで再開し根を回収し直す（固定の回数ではない。同じ個体の再開は 1 回まで。別の所有者・解放が投げた個体の除外は前回のまま）。新しい個体が無ければ止めて、残った物をログする。test: `SceneFailureReclaimTests.NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes`（元の例外、X と A の PreUnload が各 2 回、B の解放 1 回、全員の終端〔P は `Failed`、他は `ParentRemoved`〕、残留なし、P の再発行が Ready）。
- **revision 13 の実装**（PR #293 の方針変更の comment `issuecomment-7754533997` と設計レビュー 2 件。implementation head `81caabbc`）。
  - 規則（§4.3 の「生成の失敗の回収の中の片付けの hook の例外」）: `SceneBase.ExecutePreUnLoad`・`ExecuteAfterUnLoad` に、回収の中だけ渡す hook の例外の受け手を足した。受け手は hook 本体の呼び出しと await の例外だけを受け、閉鎖の確認と正規の遷移は通す（閉鎖の後は握らない）。Director は個体の印 `SceneInstance.FailureReclaim` が立つ個体にだけ受け手を渡し、identity・連番・hook の名前を付けて `LogError` する。
  - 印を立てる所: 失敗した群の member（`DecideReclaimReasons`）、回収の `CascadeParentRemoved`（取消・予約を置いた子。ロード中の IA の子が後で自分で始める Ready の後の撤去もこの印で規則に入る）、回収の撤去が集める子孫（`CollectLoadedDescendants`）、回収の取消の掃除が扱う子（`CleanupCanceledSceneCore`）。
  - 3 相: 全部が回収の個体なら `RunReclaimPhases`（相の境を保ち、相で失敗した個体だけを次の相から外し、最後に最初の失敗を投げる）。それ以外は今の `RunPhases` のまま。
  - 回収の前に止まっていた撤去の引き取り: `ResumeUnloadForReclaim`（所有者の終わりを待った後、`PreUnloading` は hook を呼ばずに `PreUnloaded` へ、`AfterUnloading` は hook を呼ばずに解放と `Dispose` へ。他の状態は今の再開）。通常の `Remove` の再開 `ResumeUnloadFromCurrentState` は変えていない。
  - 外した仕組み（3〜5 巡目の対応で入れた物）: 中断の記録 `ScenePair.StrandedDescendants` と記録・受け渡し（`RecordStranded`、再帰の先から親への移し替え）、根の回収の繰り返し（再開を試みた個体の集合と新しい記録の引き継ぎ）、`ResumeStrandedAsync`・`LogLeftoverStranded`、止まった取消の掃除を済んだ扱いにしない `CleanupCompletion` の外し。残した物: `c8924e8a` の「締切を越えた別の群の子の進行中のロードの決着を待ってから分類する」と、取消の掃除が撤去を始めた子を所有者に任せる事（別の問題。方針変更の「変えない事」）。
  - test の期待を直した: `SceneDirectorFailedLoadCleanupTests` の `Recover_ResumeHookKeepsFailing_ClearsPendingAndLogsLeftover` → `Recover_PreUnloadHookFails_RemovesAndLogsHookOnce`、`Recover_ResumeHookKeepsFailing_DoesNotSkipSiblingCleanup` → `Recover_ChildPreUnloadHookFails_RemovesWholeGroup`（hook が投げた個体も残らず、hook のログは 1 回、旧い Add は元の例外）。`SceneFailureReclaimTests` の `RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes`・`NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes`・`NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes`・`RootStabledFault_IncrementalSiblingOfFaultedChild_IsReclaimed` は PreUnload の呼び出しを 1 回に直した（B の解放 1 回・全員の終端・元の例外・同名の再発行の観測は残す）。
  - 足した test（設計レビューが優先した 2 件）: `SceneFailureReclaimTests.RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce`（ロードの gate 付きの IA の子 I の PreUnload が毎回投げても、呼び出し 1 回・実体の解放 1 回・`ParentRemoved`・元の例外）、`SceneDirectorSceneScopedAssetLoadTests.RootLoadedFault_AfterUnloadHookFails_ReleasesAssetsAndEnds`（Active でない根の AfterUnload が投げても、hook 1 回・Scene 所有の asset が backend に返る・終端・同じ名前の再発行・元の例外）。
  - 規則が成り立たない点は見つかっていない。
- 外部実装レビュー（revision 13 の `81caabbc` への comment 3 件、2026-12-16。`issuecomment-7754984568` は GO で非阻害の申し送りだけ、`issuecomment-7755056262` は NO-GO・阻害 1、`issuecomment-7756375299` は NO-GO・既報の阻害 1 と阻害 2）への対応（B の作業。凍結した条件は revision 13 のまま。根の再試行は戻していない）。**implementation head `95de34ed` で直した。** どちらも「この撤去を失敗回収が持っているか」の判定の直し。
  1. 回収の印が、取り消した別の群の先にある孫の群へ届かない（§4.3 の「規則を当てる撤去」）。P → {A: NA, I: IA}、I → {G: IA} で A の PreLoad が投げ G の AfterUnload も投げると、`CancelGroup` の中の cascade が印を渡さず、G の掃除が I の掃除より先に同期で AfterUnload まで進んで例外が抜け、G が `AfterUnloading` のまま残っていた。→ `CancelGroup` は回収の取消である事を引数で受け、掃除が始まる前に群の根へ印を立て、その cascade へ渡す（印の無い通常の取消は変わらない）。test: `SceneFailureReclaimTests.NecessaryChildPreLoadFault_CanceledGrandchildGroupAfterUnloadFails_Reclaimed`（G の AfterUnload 1 回、G は `ParentRemoved`、旧い Add は A の例外、残留なし、P の再発行が Ready）。
  2. 通常の `Remove` が既に持っている IA の子に、回収が印を上書きする（§4.3 の「対象外」、方針変更の「通常の Remove / Unload の hook の扱いは変えない」）。P の `OnLoaded` の間に利用者が Ready の I を Remove し、その PreUnload の途中で P が失敗すると、I に印が立ち、通常の Remove の AfterUnload の例外がログだけになって Remove が成功していた。→ 印は、回収がその撤去の取消・予約・所有の取得・掃除の開始を決めた所でだけ立てる: cascade は取消（`CancelGroup` 経由）と、先の予約（`ParentReclaim`・`PendingUnload`・`RemoveAfterReady`）が無い子の予約。`CollectLoadedDescendants` と取消の掃除は Claim の判定の後、所有を取る時・取消を決めた時。取消の掃除の Active でない子は、先の掃除が無い時だけ。失敗した群の member は、撤去の所有者が居ない物だけをすぐに、所有者が居た物は、その所有者が終わって回収が引き取る時（`ResumeStartedMembersAsync`・`ReclaimRootAsync`）に立てる。test: `SceneFailureReclaimTests.UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling`（P が失敗する木と失敗しない木で同じ gate の順に流し、Remove の結果・PreUnload と AfterUnload の回数・I の終わり・回収のログの件数〔どちらも 0〕が同じ。通常の Remove は AfterUnload の例外で失敗する）。
  - SS-2 / SS-5 への入力（非阻害。SS-1 では直さない）〔Phase D で [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-2・SS-5 の「SS-1 から移送した入力」へ移した〕: (a) 生成の失敗と Framework 側の実体の解放の失敗が重なると、`RunReclaimPhases` は同じ相の正常な兄弟を進めるが最後に例外を投げ直すので、根の相（`RemoveSceneCore`）や取消の掃除の後続の Active でない枝に届かない場合がある。hook の例外だけなら相の失敗にならないので revision 13 の規則とは別。解放の失敗を含む複合の障害の回復の範囲は SS-2 で整理し、SS-1 に一般の再試行の仕組みを戻さない。(b) `FailureReclaim` は個体の印なので、Framework 側の失敗で撤去が止まり Reopen した個体への後続の通常の撤去に印が残る（SS-2 の所有・再開の契約の入力）。(c) 通常の撤去と生成の失敗の回収の違いを teardown policy として整理する案（今回の分割の前倒しは不要。SS-5 の A1 で読む）。
- 修正差分（`81caabbc..95de34ed`）への外部再レビュー（2026-12-16）: `issuecomment-7757878731` GO、`issuecomment-7757965932` GO（`ss1b-r13b-95de34ed` の SHA・step・XML 742/742 と unity.log も照合）。阻害なし。owner の指示「凍結しよ」により B を implementation head `95de34ed` で確定した。判定 C の担当への申し送り（非阻害）: (a) 足した test 2 件（`NecessaryChildPreLoadFault_CanceledGrandchildGroupAfterUnloadFails_Reclaimed`・`UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling`）が修正の前の code で赤になる事は未実測。判定 C の誤った実装の patch の run に含められるならそこで確かめる。(b) 対照 test は `LogAssert.ignoreFailingMessages` を使うので、判定の時は意図しないエラーログが無い事も log で確かめる。(c) `Claim.Completion` と通常の Remove の catch の後の再開が同じ所有期間でない事、回収の途中で Framework 自身の解放が失敗する複合の経路は SS-2 / SS-5 の入力（前の行の SS-2 / SS-5 への入力と同じ扱い）。SS-2 / SS-5 で所有の境界を整理する時は、対照 test と回収の予約の test を対で残す。
- 発見 C の 1 巡目（`issuecomment-7758366015`、§7）と独立レビューの 1 巡目（§8）の突き合わせ（`issuecomment-7758382507`）が B へ戻した阻害 4 項目への対応（B と発見 C の往復の 1 巡目。凍結した条件は revision 13 のまま）。**implementation head `a28d8969` で直した。**
  1. D1（T7・N5・S4・N6）: NA の子 N へ名前で直接 Add した要求が、N 自身の段の失敗を `ParentRemoved`（`Failure` なし）で受け、元の例外がログされず、旧い `AddScene("N")` が正常に戻っていた（段の名前が祖先 P になるので、失敗した群は P の群になる）。→ 個体は自分の段（PreLoad・`OnLoaded`・ViewIn・`OnStabled`）が投げた最初の例外を `SceneInstance.OwnFault` に持つ。生成の失敗で、要求の世代が失敗した群の根でない member で、その例外が世代自身の物なら、世代を `Failed`（元の例外）にする。群の他の子は今までどおり `ParentRemoved`（P への要求で NA の子が投げた時の §5 の既存の期待も変わらない）。test: `SceneFailureReclaimTests.NecessaryChildDirectAdd_OwnLoadedFault_RequestFailsWithOriginal`（`Failed`・元の例外・ログ 1 回、旧い `AddScene("N")` は元の例外を投げる）。
  2. Reopen（D2・D3・C'-1。原因は 1 つ）: 子孫の失敗で撤去・回収が止まった個体を、自分の撤去を始めていなければ開き直していた。→ 開き直さない。`ReleaseClaims` は、自分の撤去を始めていない所有の組に、止めた例外を解放の失敗として保存し（`FixReleaseFailure`）、閉じたまま残す。取消の掃除が自分か子孫の失敗で止まった組も同じ（`CleanupCanceledScene`）。`SceneLifetime.Reopen` は使う所が無くなったので外した。終わった世代が名前の最新から外れる時、辞書に生きた前の個体があれば、それを最新へ戻す（`PublishEnd`。生きた個体を `Find` から消さない）。結果: 2 回目の `Remove` は待たずに同じ例外で失敗し（AC15）、同じ名前の Add は世代を作らずに `Rejected(ReleaseFailed)` で拒まれ（E3）、回収の要求は `CleanupFailure` 付きで決着し（T23）、撤去の間に受けた世代は `Withdrawn` でなく `Failed`（`CleanupFailure` 付き）で終わる（S1）。
     - 開き直さない理由（凍結の文言ではなく中身の比較で選んだ。owner の求め。Phase D で [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-2・SS-5 の「SS-1 から移送した入力」へ移した）: (a) 開き直すと、子の撤去が始まった後の親を生きた個体へ戻す事になる。その親は既に外れた NA の兄弟を欠いたまま Ready・合流を受けるので、§4.3 の「親は NA の子を必要とする」が破れたまま、失敗が見えなくなる。(b) `IsClosing` の一方向性を崩すと、どこで判定しても前提が揺れる。D2・D3・C'-1 の 3 件は、どれもここから出ている。(c) 閉じたまま解放の失敗を返せば、2 回目の `Remove` も同じ名前の Add も、待たずに同じ失敗で答えられる。
     - test の期待を直した: `SceneFailureReclaimTests.DeferredRemoveReopened_NextRemoveSettles` → `DeferredRemoveChildReleaseFailure_ParentStaysClosed_NextRemoveFailsFast`（開き直しを期待しない。外部実装レビュー 1 巡目の阻害 1 の条件「次の Remove が実行か例外で決着する」は、同じ frame の例外の決着で守る。P は閉じたまま、Add は `ReleaseFailed`、`Find` は P）。`SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims` は、子孫の列挙の失敗の後に旧い入口の通過待ちの Add が P へ戻って完了し、C を改めて撤去できる事を期待していた。P と C は閉じたまま残るので、通過待ちの Add は P の保存した失敗で決着し、C は閉じたままとする期待に直した（状態を巻き戻さない事、所有の外し方、X の所有が残る事の観測はそのまま）。
     - 旧い入口から見える変化（§4.10 に行の無い物。発見 C に確かめてほしい）: 撤去が子孫の失敗（解放・hook・列挙）で止まった個体への旧い `AddScene` は、その個体を返さず保存した失敗を投げる（base は止まった撤去の後も個体が Active で、旧い Add はそれを返していた）。止めた子孫が hook の例外だけでも、その名前は SS-2 が回復を決めるまで再利用できない。
     - test: `RemoveStoppedByChildHook_AddDuringRemoval_SettlesAndKeepsLatest`（D2。子の PreUnload の例外で止まった Remove(P) の間に受けた Add は `Withdrawn` でなく `CleanupFailure` 付き、`Find` は P、次の Add は拒まれ、次の Remove は待たずに失敗）、`RootStabledFault_ChildReleaseFails_RootStaysFailed`（D3。回収の中の子の解放の失敗で、要求は `CleanupFailure` 付き、P は閉じたまま、service は公開し直さない、Add は拒まれ、Remove は同じ frame で失敗）。
  3. D4（N6・S3・T8）: 窓の中の取消の掃除で `AfterUnload` の hook が投げると、要求・`Remove`・旧い `AddScene` が決着しなかった。revision 13 の規則との関係: この掃除は生成の失敗の回収の外（印 `FailureReclaim` が無い）なので、hook の例外は今までどおり掃除を止める。→ 止まった掃除の組は 2 と同じく例外を解放の失敗として保存し、群の掃除が根の要求・`Remove` を `CleanupFailure` で決着させる。旧い入口の Add も、base と同じく例外で戻す（根の `LegacyFailure` に保存）。回収の中なら、revision 13 のとおりログして進む（変えていない）。test: `WindowRemove_CleanupAfterUnloadFault_RequestsAndRemoveSettle`。
  4. C'-2（T7）: 締切の前に hook が取消によらない `OperationCanceledException` を投げると、`ParentRemoved`（`Failure` なし）で終わっていた。→ `IsCancellation` は、世代が閉じたか、触れた群のどれかの取消の token が実際に立っている時だけ取消とする（締切の前でも、それ以外は生成の失敗）。test: `RootPreLoadOwnCancellationException_FailsNotParentRemoved`（親の無い R。`Failed`・その例外・ログ 1 回）。
  - SS-2 への入力（この対応で出た物）〔Phase D で [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-2・SS-5 の「SS-1 から移送した入力」へ移した〕: 子孫の解放の失敗で親を止めずに、親の Unity Scene までは外し、失敗した子孫だけを解放の失敗として隔離する。そうすれば親の名前を再利用できる。木を閉じる契約と復旧の設計なので SS-2 で扱い、SS-1 では AC15 のまま（親も閉じたまま解放の失敗）とする。止めた子孫が hook の例外だけの時の再利用の可否も同じ所で決める。
- `a28d8969` への外部再レビュー（`issuecomment-7758716522`、2026-12-16。NO-GO、阻害 3 件。どれも code を追った再現）への対応（B の作業。凍結した条件の変更は revision 14 の範囲だけ）。**implementation head `05e4fd1c` で直した。** 直す前に、3 件の順序を test にして直す前の code（`79fb21dd`。test だけを足した commit）で流し、5 本とも赤になる事を確かめた（run id `ss1b-red-79fb21dd`。下の実行の記録）。
  1. 合流した子と、取り消された共有の祖先: OnDemand の子 D の要求が PreLoad 中の親 P の手順へ合流し、P が `Remove` されると、D は `ParentRemoved` でなく `Failed`（OCE）で終わり、例外がログされていた（D の群は未登録で、P はまだ touched に無い）。→ 手順が受けた OCE を取消と見る判定で、需要の閉包（`Lineage`）の祖先の群の取消も見る。test: `JoinedChild_ParentRemovedDuringPreLoad_EndsParentRemoved`（直す前は OCE のログで赤）。
  2. 名前で求めた NecessaryAlways の子の失敗が、要求の形によって届かない。
     - 回収の決定（`DecideReclaimReasons`）で、自分の段で投げ（`OwnFault`）、自分への要求がある member は、段を進めた手順の持ち主に依らず `Failed`（自分の例外）にする。P だけへの要求の時の子の `ParentRemoved` は変えない。test: `NecessaryChildRequestedAfterParent_OwnLoadedFault_RequestsFailWithOriginal`（P を先に出して N が合流する順。直す前は `ParentRemoved` で赤）。
     - 群の失敗で `ParentRemoved` になる member には、旧い入口のために元の失敗を `LegacyFailure` に入れる（OCE は入れない。旧い入口は OCE の失敗では正常に戻るため）。旧い後処理（`RunLegacyPostProcess`）は、祖先が生成の失敗で Ready に達しなかった時、回収の後にその失敗を投げ、`afterOnLoadedTask` へ進まない。test: `LegacyNecessaryChildAdd_ParentLoadedFault_ThrowsWithoutPostProcess`（直す前は正常に戻って赤）。
     - 失敗した群の根への新しい要求が無く、この手順の新しい要求が元の例外を持たずに決着する時は、回収の後に根の失敗として 1 回ログする（根の要求が報告するなら、その 1 回に合わせる）。新しい入口の `ParentRemoved` と、Ready に達した要求の決着（AC18-c）は凍結の形のまま。test: `NecessaryChildRequestedAlone_SiblingPreLoadFault_LoggedOnceAndLegacyThrows`（N1 だけを求め兄弟 N2 の PreLoad が投げる。直す前はログが無く赤）。
  3. 取消の掃除が止まった時に、群の根だけが決着していた: 掃除が止まったら、群の終わっていない member の全部に止めた例外を解放の失敗として保存し、根と同じ形（`CleanupFailure` 付き、旧い入口は例外、`Remove` は失敗）で決着させる。test: `WindowRemove_ChildCleanupAfterUnloadFault_MemberRequestsSettle`（根でない N への新旧の要求、兄弟 S の名前の Add。直す前は N への要求が 120 frame で決着せず赤）。
  - 既存の test の言明と comment から、レビューの指摘の番号を外した（挙動で書く）。挙動と期待は変えていない。
- `05e4fd1c` の修正差分への外部再確認（2026-12-16。阻害 1 件）への対応（B の作業。凍結した条件は revision 14 のまま）。**implementation head `592e8e72` で直した。**
  1. 祖先の hook 自身の取消: P → N（NecessaryAlways）に旧い `AddScene("N")` だけを出し、N の Ready の後に P の `OnLoaded` が自前の OCE を投げる（呼び手の取消でも群の取消でもない）と、P は `Failed`（OCE）になり、旧い後処理が祖先の失敗の OCE をそのまま投げていた。base の旧い Add は、この順序では回収の後に正常に戻り `afterOnLoadedTask` を走らせない（§6 の「旧い入口は OCE の失敗では正常に戻る」と N6）。→ 旧い後処理は、祖先の失敗が OCE なら回収を待った後に投げずに戻り、`afterOnLoadedTask`・Hide・遷移計画へ進まない（Hide は旧い Add の finally が行う）。`CompleteLegacyAdd` は false を返し、telemetry を Completed にしない（担い手を待つ他の旧い要求も同じ）。test: `LegacyNecessaryChildAdd_ParentLoadedOwnCancel_ReturnsWithoutPostProcess`（例外なしで戻る事、`afterOnLoadedTask` が走らない事、戻る時に P と N が残らない事。直す前の code `a05acbe4`〔rebase の後の `4c0a4e2f` と同じ内容〕では OCE を投げて赤。run id `ss1b-red-a05acbe4`）。元の `LegacyNecessaryChildAdd_ParentLoadedFault_ThrowsWithoutPostProcess` は残す。
  - 同じ head で、既存の test `RootStabledFault_ChildReleaseFails_RootStaysFailed` が失敗した `Remove` を待たずに捨てていたのを、待って例外を確かめる形に直した（未観測の例外のログが後の test に出ていた。下の実行の記録）。
  - SS-2 / SS-5 への入力（非阻害。SS-1 では直さない）〔Phase D で [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-2・SS-5 の「SS-1 から移送した入力」へ移した〕: (a) `Scenes.Add("N")` だけを出し、N の Ready の後に P の `OnLoaded` が投げると、元の例外がログされない。(b) 合流した N1 が、兄弟 N2 の PreLoad の失敗で `ParentRemoved` でなく `Failed` で終わる。
- 未実行:
  - 全回帰（最終の head の全回帰ゲートで 1 回。Phase B では流さない）。
  - AC14（SampleGame の Play の経路。判定 C の実行担当）と `PlayerKindEndToEndTests`。
- 実行の記録（T1。検証用の checkout `osm-v/ss1-measure-M`、Harness の scenario、主の checkout では流していない）:
  - base `b5513b47`: 471 件すべて合格。
  - 途中の head では、回帰の切り分けと新しい test の誤りの修正のために 7 回流した（run id `ss1b-wip2`〜`ss1b-wip8`。うち 2 回は test のコンパイルの誤りで止まった。主な失敗と直し方は上の「HANDOFF との差」の 2〜5）。
  - implementation head `474d9a92`（run id `ss1b-head-474d9a92`。filter: `OneStarMaker.Tests.SceneSystem`・`OneStarMaker.Tests.Streaming`・`OneStarMaker.Tests.Rendering.Vfx.VfxSystemSceneDirectorTests`・`OneStarMaker.Tests.UpdateSystem.UpdateSystemHostTests`・`OneStarMaker.Tests.Foundation`・`OneStarMaker.Tests.SampleGame`・`SampleGame.Tests.Editor.OutGame`）: 719 件すべて合格（failed 0）。記録は検証用の checkout の `TestResults/scenario/ss1-measure/ss1b-head-474d9a92/`（tracked の外）。
  - DebugStudio（.NET 8）: `dotnet build DebugStudio.sln` エラー 0、`dotnet test DebugStudio.sln` 559 件すべて合格（Contracts 38・Export 131・App 263・Cli 117・Server 10。PROTO-00 の golden を含む）。
  - 外部実装レビューへの対応の途中の head `eeeb872e`（run id `ss1b-fix1-eeeb872e`、同じ filter）: 731 件中 failed 1（`ReadyNotification_Reentry` の (c) の新しい観測。`Within` の継続が完了の source の中で同期に走らず、撤去の開始の後に読んでいた。test の読み方の誤りで、通知の中の観測は 0 だった）。要求の完了の source の直接の継続で読む形に直した。
  - implementation head `47e4eed4`（run id `ss1b-fix2-47e4eed4`、同じ filter）: 731 件すべて合格（failed 0）。step `status=passed`・`exitCode=0`、Unity の終了コード 0、終了の確認あり。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-fix2-47e4eed4/`（tracked の外）。
  - 再確認への対応の途中の head `9fc71b02`（run id `ss1b-fix3-9fc71b02`、同じ filter）: 733 件中 failed 2（上の「2 の帰結」の `Recover_ResumeHookKeepsFailing_DoesNotSkipSiblingCleanup` と、その未観測の例外の log を拾った `NecessaryChildFault_FailsParent_SiblingParentRemoved`）。`293c3772`（`ss1b-fix4-293c3772`）: 733 件中 failed 1（同じ test。根の `Failed` の決定が開き直しで消えていた）。`16ba2388`（`ss1b-fix5-16ba2388`）: 733 件すべて合格。
  - implementation head `05dc90a9`（run id `ss1b-fix6-05dc90a9`、同じ filter。上の 3 commit を 1 つにまとめた commit で、tree は `16ba2388` と同じ）: 733 件すべて合格（failed 0）。step `status=passed`・`exitCode=0`、Unity の終了コード 0。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-fix6-05dc90a9/`（tracked の外）。
  - 3 巡目への対応の途中の head `a02430de`（run id `ss1b-fix7-a02430de`、同じ filter）: 735 件中 failed 1（新しい test の期待の誤り。A は先に保留した旧い Unload が `Removed` を決めているので、`ParentRemoved` ではなく `Removed` が正しい）。
  - implementation head `a04718f2`（run id `ss1b-fix8-a04718f2`、同じ filter）: 735 件すべて合格（failed 0）。step `status=passed`・`exitCode=0`、Unity の終了コード 0。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-fix8-a04718f2/`（tracked の外）。
  - 同じ head の最初の run（run id `ss1b-fix9-c8924e8a`）: 737 件すべて合格だが、Harness が終了の直後に `unity.log` を読めず（他の process が開いていた）step は `failed`。テストの結果ではないので同じ head で流し直した。
  - implementation head `c8924e8a`（run id `ss1b-fix10-c8924e8a`、同じ filter）: 737 件すべて合格（failed 0）。step `status=passed`・`exitCode=0`、Unity の終了コード 0。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-fix10-c8924e8a/`（tracked の外）。
  - implementation head `bf162b83`（run id `ss1b-fix11-bf162b83`、同じ filter）: 738 件すべて合格（failed 0）。step `status=passed`・`exitCode=0`、Unity の終了コード 0。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-fix11-bf162b83/`（tracked の外）。
  - implementation head `81caabbc`（revision 13。run id `ss1b-r13a-81caabbc`、同じ filter）: 740 件すべて合格（failed 0）。step `status=passed`・`exitCode=0`、Unity の終了コード 0。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-r13a-81caabbc/`（tracked の外）。
  - implementation head `95de34ed`（revision 13 への外部実装レビューの阻害 2 件の修正。run id `ss1b-r13b-95de34ed`、同じ filter）: 742 件すべて合格（failed 0。足した 2 件を含む）。step `status=passed`・`exitCode=0`、Unity の終了コード 0。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-r13b-95de34ed/`（tracked の外）。足した 2 件が修正の前の code で赤になる事は流して確かめていない（レビューの再現の筋を code で追った）。
  - 発見 C の 1 巡目への対応の途中の head `7201a9a3`（run id `ss1b-dc1a-7201a9a3`、同じ filter）: 747 件中 failed 3。名前で求めた NA の子を `Failed` にする初めの直しが、P への要求で投げた NA の子まで `Failed` にしていた（`NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes`・`NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes` の M の `ParentRemoved` の期待。直しを要求の世代だけに絞った）。`SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims` は開き直しを期待していた（上の 2 のとおり期待を直した）。
  - implementation head `a28d8969`（発見 C と独立レビューの 1 巡目の阻害 4 項目の修正。run id `ss1b-dc1b-a28d8969`、同じ filter）: 747 件すべて合格（failed 0。足した 5 件を含む）。step `status=passed`・`exitCode=0`。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-dc1b-a28d8969/`（tracked の外）。足した 5 件が修正の前の code で赤になる事は流して確かめていない（指摘の再現の筋を code で追った）。
  - 直す前の code（`79fb21dd`。上の 5 本の test だけを足した commit。run id `ss1b-red-79fb21dd`、filter は 5 本の名前だけ）: 5 件すべて失敗（想定どおりの赤。理由は上の各項）。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-red-79fb21dd/`（tracked の外）。
  - implementation head `05e4fd1c`（run id `ss1b-r14a-05e4fd1c`、同じ filter）: 752 件すべて合格（failed 0。足した 5 件を含む）。step `status=passed`・`exitCode=0`。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-r14a-05e4fd1c/`（tracked の外）。
  - 直す前の code（`a05acbe4`。上の 1 本の test だけを足した commit で、rebase の後の `4c0a4e2f` と同じ内容。run id `ss1b-red-a05acbe4`、filter はその test の名前だけ）: 1 件失敗（旧い Add が OCE を投げた。想定どおりの赤）。
  - 直しの commit `887270d9`（rebase の後の `56c5b2bb` と同じ内容。run id `ss1b-r14b-887270d9`、同じ filter）: 753 件中 failed 1。`StabledFault_AllRequestsFail_InstanceReclaimed` が、前に走った `RootStabledFault_ChildReleaseFails_RootStaysFailed` の解放の例外のログを拾った。その test が待たずに捨てた `Remove` の失敗の UniTask が、GC の時に未観測の例外としてログされていた（GC の時期で出たり出なかったりする。`05e4fd1c` の run では出なかった）。test がその `Remove` を待って同じ例外を確かめる形に直した（他の 2 か所の同じ確かめ方に合わせた。runtime は変えていない）。
  - implementation head `592e8e72`（run id `ss1b-r14c-df5d83d0`、同じ filter。run は rebase の前の同じ内容の commit `df5d83d0` で流した。§8 の記録の 2 commit の上へ載せ直した `592e8e72` との差は `docs/handoff` だけで、`unity/` の差は無い）: 753 件すべて合格（failed 0。足した 1 件を含む）。step `status=passed`・`exitCode=0`。記録は `osm-ss1` の `TestResults/scenario/ss1-measure/ss1b-r14c-df5d83d0/`（tracked の外）。
- implementation head commit: `592e8e72b6aca0aee88f5a200a9ea1d6b1e5d6a2`
- 機械検査（§5 の S7 の 3 つ。implementation base `2c1a2447` → implementation head `592e8e72`）: `is not SceneDirector` 1 → 0、PlayerScene の `UniTask.WaitUntil(` 1 → 0、`IsSceneStable(identity) && ReferenceEquals` 1 → 0。`pwsh tools/contract-audit.ps1` は errors 0・warnings 0。
- Phase B 担当: SS-1 の Phase B の実装担当（エージェント）

## 7. Phase C

- 発見 C 1 巡目（2026-12-16、head `95de34ed`、Claude Opus 5.5 の別 session。所見と根拠の行は PR の `issuecomment-7758366015`）: **B へ差し戻す（阻害 4 件）。** 独立レビューには所見を渡していない。
  - 機械検査: `contract-audit` errors 0・warnings 0。`docs-audit` 違反なし。§5 の S7 の grep 3 本は base で各 1 件・head で 0 件。`HpGaugeScene`・`ConfirmDialogScene` は新しい入口を使う。
  - D1（T7・N5・S4・N6）: NA の子へ名前で直接 Add した要求が、その子自身の hook の失敗を `ParentRemoved`（`Failure` なし）で受ける。元の例外はログされず、旧い `AddScene` は正常に戻る（base は例外）。
  - D2（T17・S1・S2）: 撤去が中断して前の個体へ戻る（`ReturnedTo`）と、`PublishEnd` が `_latest` を消す。Ready の個体が `Find` で null になり、新しい入口の Add が毎回 `Withdrawn` で終わる。
  - D3（T23・E3・N5）: 失敗の回収で子の実体の解放が投げると、失敗した根が `Reopen` され、合流と service を受ける。後続の Add と `Remove` が待ち続け、要求の `CleanupFailure` が欠ける。§6 の SS-2 への入力 (a)(b) は、この帰結を書いていない。
  - D4（N6・S3・T8）: 取消の掃除で `AfterUnload` の hook が投げると、要求と `Remove` が決着せず、旧い `AddScene` が戻らない（base は例外で戻った）。
  - 誤った実装の patch 35 本の言明: 名指しの method は全部ある。赤にならない理由を code で示せた言明は無い。Q15・Q23・Q25・Q27・Q36 は patch の形で決まるので、判定 C の patch の run で確かめる。
  - 後続への入力（非阻害）: 表の test が §4.4 の「組の全部」でない（§5 の定めは満たす）、表を通らない Remove の判定、§3 からの配置と行数の乖離、DebugStudio が連番を表示しない、SS-2 への撤去の中断の 3 経路。一覧は PR の comment にある。
  - 次: B が D1〜D4 を直す（B と発見 C の往復の 1 巡目）。発見 C は修正差分だけを読む。判定 C は修正の head で始める（限定 run の filter と patch は準備済み）。
- 発見 C と独立レビュー（§8）の所見の突き合わせ（1 巡目、両方の記録の後。PR の `issuecomment-7758382507`）: B が直す阻害は 4 項目にまとまる。
  1. D1。
  2. 子孫の失敗で止まった撤去・回収の個体の `Reopen`（D2・D3 と C'-1）。AC15 の 2 回目の `Remove`、`_latest` の欠け、回収の根の開き直しを含む。
  3. D4。
  4. 締切の前の取消によらない OCE が `ParentRemoved` になる（C'-2。発見 C は確かめられない疑いに置いていたが、`Loading.cs:813` を読み直して阻害とした）。
  - どちらのレビューも Claude Opus 5.5 の別 session で、共通の盲点がありうる。
- 発見 C 2 巡目（2026-12-16、修正差分 `95de34ed..a28d8969`。PR の `issuecomment-7758668097`）: D1〜D4 と C'-2 は閉じた。**ただし owner の判断が 1 件要るので、ここで止める（Phase A の revision）。**
  - 判断が要る件: 子孫の `PreUnload`・`AfterUnload` の hook の例外だけで止まった **通常の** 撤去で、`a28d8969` は親を解放の失敗として閉じたまま残す。そのため旧い `AddScene` は個体を返さずに例外を投げ、名前は SS-2 まで使えない。
  - これは §4.3 の「対象外: 通常の `Remove`・Unload の hook の失敗の扱い（SS-2）。その再開は変えない」と、N6 の §4.10 の表に合わない。開き直せば §4.2 の `IsClosing` の単調に反するので、凍結した条件同士がぶつかり、担当は決められない。
  - 子の実体の解放の失敗の場合は、AC15・E3 が凍結の中で決めているので含めない。
  - 推奨: 1（B の修正のまま、§4.3 の対象外の文と §4.10 に行を足す。head は変わらない）。他の選択肢は、2（この経路だけ開き直す）と 3（revision 13 の規則を通常の撤去へ広げる）。
  - 判定 C は、owner の判断の後に始める（1 なら `a28d8969` のまま）。

- **（置き換えた: 下の `592e8e72` の判定 C）** 判定 C（2026-12-16、implementation head `05e4fd1c`、凍結した条件は revision 14。担当は発見 C と同じ session。流したのは記録の commit `80108ee7`（製品と test の code は `05e4fd1c` と同じ）。全 run は検証用の checkout `osm-v/ss1-measure-M` で、scenario `ss1-measure` の基盤を使った）: **GO。**
  - 限定 run（§5 の判定必須の 17 class。run id `ss1c-judge-05e4fd1c`、case `limited`）: 202 件すべて合格（failed 0・inconclusive 0）。step `passed`・exitCode 0。XML の class は 17 個すべてある。`a28d8969..05e4fd1c` で足した 5 本（`SceneFailureReclaimTests`）と期待を変えた 1 本（`SceneOperationTests`）は filter の中にあり、合格した。
  - `LogAssert.ignoreFailingMessages` を使う 6 本（`SceneFailureReclaimTests`）の log: どれも test が投げた例外だけで、他の Error は無い。回数も test の言明と合う（P と N の要求が各 1 回で 2、OnStabled と解放の例外が各 1、成功・失敗の 2 回の run が同じ数で 4、他は 1）。
  - 誤った実装の patch 35 本（同じ run id、case `Q1`〜`Q41`。名指しの method を含む class の完全名で単独指定）: 名指しの test は全部赤。どの case も compile error は無い（XML あり、failed ≥ 1）。
    - 当て直し: `30e9a38d` で書いた 35 本のうち 34 本は `05e4fd1c` にそのまま当たった。B の修正の近くに当たる 7 本（Q2・Q13・Q22・Q28・Q29・Q33・Q38）は当てた結果を読み、言明どおりの誤りのままと確かめた。Q1 だけは `RecordOwnFault` の行の変化で当たらず、同じ言明（`CompleteReady` を `OnStabled` の前へ移す）で書き直した。
    - Q5: 凍結前に書いた最小の形（要求の取り下げで閉包の世代を `CancelGroup` する）は、名指しの 3 本のうち `WithdrawOneOfTwo_OtherGetsReady`・`NecessaryChildDirectAdd_Withdrawn_ParentKeepsChild` を赤にしたが、`SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther` は緑のまま。`CancelGroup` は締切の後の群を取り消さず（`SceneDirector.Instances.cs:646`）、この test の祖先 Season は Unity ロード中（締切の後）なので、最小の形では言明の誤りが起きない。言明どおり token を締切を見ずに世代の取消に直結する形（Q5b。run id `ss1c-judge-05e4fd1c-q5b`）で流し、名指しの 3 本とも赤（`SceneDemandTests` 20 件中 failed 10）。Q5 の判定は Q5b で行う。
  - 修正の前の code での赤（§0 の「未実測」の 2 組。同じ run id、case `R1`・`R2`。filter は足した test の名前だけ）: R1（製品は `81caabbc`、test は `95de34ed`。revision 13 で足した 2 本）は 2 件すべて失敗。R2（製品は `95de34ed`、test は `a28d8969`。発見 C・独立レビューの 1 巡目で足した 5 本と、名前を変えた 1 本、期待を変えた `SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims`）は 7 件すべて失敗。`05e4fd1c` で足した 5 本は B が確認済み（`ss1b-red-79fb21dd`、§6）。
  - AC14（run id `ss1c-ac14-05e4fd1c`、`S41_RUN_ID` も同じ）: `BuildPlayable` は XML total 1・Passed。step は `failed`・exitCode 1 だが、原因は V3-1 と同じ build の後の Project Auditor の `CS8773`（57 行。§5.1 の V3-1 の行・`CONTENT_DIRECTORY_BUILD_FACTS.md` の既知の形）で、Player の build は成功（Unity 6000.6.9f1、写しの最長 path 202）。`LaunchPlayableHuman` は step `passed`・exitCode 0。実行の担当（AI）が Title の画面を保存し、「スタート」を 1 回 click し（PowerShell の Win32 呼び出し。desktop の操作の承認の UI は owner の不在で使えないため）、InGame の画面（Player のカプセル、HUD `Cell: Spring_Cell_0_4 [streaming]`、`Pos: 125, 28, 1125`）を保存して、閉じる要求で窓を閉じた（Player は exit 0）。
    - game の log（70 行、`<unparsed>` 0、全部 Information）: `Loaded.`（Title）→ `Start requested.`（**1 回**）→ `OnStabledImpl HomeScene`（1 回）→ `[InGameSession] initial season ensure started`（1 回）→ `Player ready at Cell stream spawn (125.0, 28.0, 1125.0)`（1 回）。Error 以上の行は 0。`player.log` に exception・error の行は 0。→ §5 の AC14 の行を満たす。
  - 機械検査（`05e4fd1c`）: §5 の S7 の grep 3 本は base `2c1a2447` で各 1 件・head で 0 件。`contract-audit` errors 0・warnings 0。`docs-audit` 違反なし（警告 7 件。この HANDOFF の §7・§8 が埋まった印を含む）。
  - 全回帰は流していない（判定必須に含めない。最終の head の全回帰ゲートで 1 回）。発見 C の所見と判定 C の結果は独立レビューの session に渡していない。修正差分 `a28d8969..05e4fd1c` の発見 C の読みはしていない（依頼の範囲外。外部再レビューの阻害 3 件の修正で、限定 run と patch の run がこの head で通った）。
  - 証拠: Artifact Storage の task `ss1-instance-contract` に stage した（`locality: local`。別 process の fetch で 5 file と限定 run の XML を確認）。中身は 3 つの run root・AC14 の Player の記録・当てた patch と driver・全 file の hash の一覧。取得案内（reference と packageSha256）は tracked の外の main checkout の `artifacts/ss1/judge-c-05e4fd1c-evidence-guide.md` に置いた。
  - 次: C' の証拠の監査（この head の判定 C の生証拠と機械検査）→ 全回帰ゲート。

- 判定 C の当て直し（2026-12-16、implementation head `592e8e72`、凍結した条件は revision 14。担当は上と同じ session。流したのは記録の commit `07d30511`（製品と test の code は `592e8e72` と同じ）。全 run は検証用の checkout `osm-v/ss1-measure-M`）: **GO。** 上の `05e4fd1c` の項を置き換える。
  - `05e4fd1c` からの code の差分: `SceneDirector.Loading.cs`（旧い後処理の `CompleteLegacyAdd`・`RunLegacyPostProcess`。祖先が自分の段で OCE を投げた時に正常に戻る）と `SceneFailureReclaimTests`（1 本を足し、1 本に await を足した）。
  - 限定 run（§5 の 17 class。run id `ss1c-judge-592e8e72`、case `limited`）: 203 件すべて合格（failed 0・inconclusive 0）。step `passed`・exitCode 0。XML の class は 17 個すべてある。足した `LegacyNecessaryChildAdd_ParentLoadedOwnCancel_ReturnsWithoutPostProcess` は filter の中にあり、合格した。
  - `LogAssert.ignoreFailingMessages` を使う 6 本の log: `05e4fd1c` と同じく、test が投げた例外だけが同じ回数（2・1・各 1・4・1・1）。他の Error は無い。足した test は `ignoreFailingMessages` を使わない。
  - 誤った実装の patch 35 本（同じ run id。Q5 は Q5b の形）: 名指しの test は全部赤。compile error の case は無い。当て直し: 35 本とも `592e8e72` にそのまま当たった。今回の code の差分（`Loading.cs` の旧い後処理、新しい行で 285〜413）に重なる hunk は無く、`Loading.cs` に当たる patch（Q1・Q12・Q13・Q22・Q23・Q28・Q29・Q33・Q36）は行がずれただけ。変えた hunk は無い。
  - 修正の前の code での赤: R1・R2 は `05e4fd1c` の項で実測したので流し直していない。足した 1 本の赤は B が確認済み（`ss1b-r14c-df5d83d0`、§6）。
  - AC14（run id `ss1c-ac14-592e8e72`）: `BuildPlayable` は XML total 1・Passed。step の `failed` は前と同じ Project Auditor の `CS8773` 57 行（既知の形）で、Player の build は成功（写しの最長 path 202）。`LaunchPlayableHuman` は step `passed`・exitCode 0。前と同じ手順で Title を保存し、「スタート」を 1 回 click し、InGame（HUD `Cell: Spring_Cell_0_4 [streaming]`、`Pos: 125, 28, 1125`）を保存して、閉じる要求で窓を閉じた（Player は exit 0）。game の log は 70 行、`<unparsed>` 0、全部 Information: `Loaded.` → `Start requested.`（**1 回**）→ `OnStabledImpl HomeScene` → `[InGameSession] initial season ensure started` → `Player ready at Cell stream spawn (125.0, 28.0, 1125.0)`（各 1 回、この順）。Error 以上 0。`player.log` に exception・error の行は 0。→ §5 の AC14 の行を満たす。
  - 機械検査（`592e8e72`）: S7 の grep 3 本は head で 0 件（base は前の項のとおり各 1 件）。`contract-audit` errors 0・warnings 0。`docs-audit` 違反なし（警告 7 件）。
  - 全回帰は流していない。判定 C の結果は C' の session に渡していない。
  - 証拠: task `ss1-instance-contract` に 2 つ stage した（どちらも `locality: local`、別 process の fetch で確認）。判定 C 用（要約を含む）の取得案内は main checkout の `artifacts/ss1/judge-c-592e8e72-evidence-guide.md`、C' の証拠の監査用（生証拠だけ）は `artifacts/ss1/cprime-evidence-audit-guide-592e8e72.md`。`05e4fd1c` の C' 用の案内は §8 が指す名前（`cprime-evidence-audit-guide.md`）のまま残した。
  - 次: C' の証拠の監査（`592e8e72`）→ 判定 C と証拠の監査の所見の突き合わせ → 全回帰ゲート。

- 判定 C と証拠の監査の突き合わせ（2026-12-16。Phase B の session が §7 の `592e8e72` の項と §8 の `75919019` の記録を突き合わせた）: 判定 C は GO、証拠の監査は阻害なしで、食い違いは無い。監査が挙げた非阻害の点（Phase A の記録の漏れ 2 件、後の課題 2 件〔`BuildPlayable` の step の status、1 つの例外が 2 回ログに出る事〕）は Phase D で扱う。

### 全回帰ゲート

- 状態: **通過（head `75919019`）。** 製品と test の code は implementation head `592e8e72` と同じ（`592e8e72..75919019` は HANDOFF だけ）。2026-12-16、判定 C の実行担当（この節の判定 C と同じ session）。
- 流した所とコマンド: 検証用の checkout `osm-v/ss1-measure-M`（HEAD `75919019` に detached で合わせた）で `pwsh tools/Harness/watch-unity-run.ps1 -RepoRoot <checkout M> -WithGraphics -OutputRoot <checkout M>/TestResults/ss1-gate-592e8e72`（空 filter の `tools/run-tests.ps1 -WithGraphics` を見張りつきで 1 回）。
- 結果: step `status=passed`・`exitCode=0`・`failure` なし、filter 空、`withGraphics` true。XML の root は `Passed`、total 4319・passed 4262・failed 0・inconclusive 0・skipped 57（57 件とも label `Explicit`）。compile error 0。Unity は自然終了（`Exiting with code 0 (Ok)`）。見張りの summary は `watchExit` 0・`watchReason` runner-exited・`forcedStop` false で、終了 stall は起きず、止めていない。受容した失敗は無い。
- 所要: 48 分（XML の duration 2838 秒）。
- 証拠: task `ss1-instance-contract` に判定 C・C' の bundle とは別の artifact として stage した（`locality: local`、別 process の fetch で確認）。中身は見張りの出力 root の写し（watch-summary.json、launcher.json、runner の出力、results.xml・step.json・unity.log）と hash の一覧。取得案内は tracked の外の main checkout の `artifacts/ss1/full-regression-gate-592e8e72-guide.md`。

## 8. Phase C'

### 独立レビュー（検証の前。1 巡目、implementation head `95de34ed`）

- 状態: 完了（判定は判定 C と証拠の監査の後に Phase D が突き合わせる）。2026-12-16。
- 担当と独立性: 実装・発見 C・判定 C に関わっていない新規 session（Claude Opus 5.5）。code の読みの一部（生成の失敗の回収、旧い入口・公開 API・SampleGame）は、同じ blind 入力だけを渡した同じモデルの subagent 2 本に分け、所見を自分で抜き取りで確かめた。全部が同じ系列なので、共通の盲点がありうる。発見 C の所見、§5.1・§6 の採否の記録、外部実装レビューの comment、PR は読んでいない。
- blind 入力（tracked の外の scratchpad に作った。所定の bundle の stage はしていない）:
  - 凍結した Phase A: revision 13 を記録した `b9a68573` の本書の §1〜§5（§5.1 の前まで）。sha256 `07f84f9b…`。§1〜§5 は `30e9a38d` と同じ。
  - Phase B の実装結果: `30e9a38d` の §6 から「実装」「revision 13 の実装」「未実行」「実行の記録（T1）」「implementation head」「機械検査」「担当」の項だけを抜いた物。sha256 `105da780…`。
  - 完全 diff: `190f265a..95de34ed`、`docs/handoff` を除く。sha256 `22f7cc6a…`。§0 の implementation base `2c1a2447` は head の祖先ではない（head の merge-base は `190f265a`）。`2c1a2447..95de34ed` の 2 点の diff は BuildContent 等の develop の差分を逆向きに含むので、diff は merge-base から取った。§5 の S7 の機械検査は `2c1a2447` と `190f265a` で対象の file が同じなので結果は変わらない。
  - T1 の結果は上の §6 の写しの中の記録だけ。Unity は流していない（所見はどれも code の読みによる）。

**現在の問いを阻害する欠陥（2 件）**

- **C'-1 子孫の実体の解放の失敗で、撤去・回収の対象の個体が開き直り、解放の失敗として固定されない。** 確信度: 中〜高。
  - 違反する条件: §4.2 の `IsClosing`「単調」（`ISceneInstance.cs` の doc も同じ）、AC15（「撤去の中で子の実体の解放が例外を投げる。… 同じ個体への 2 回目の `Remove` は待たずに同じ例外で失敗する」）、T23・E3（回収の中の解放の失敗で、要求は `CleanupFailure` 付き、同じ名前の後続の Add は `Rejected(ReleaseFailed)`）、N5。
  - 一次証拠: `RemoveSceneCore`・`CleanupCanceledSceneCore` は子孫の 3 相（`RunPhases`）を自分の PreUnload の前に済ませる（`SceneDirector.Unloading.cs:362-368`）。子孫の unload が投げると `PerformUnitySceneUnloadOrKeepFailure`（`:584-594`）は子孫にだけ `FixReleaseFailure` を立てる。根は撤去を始めていないので `ReleaseClaims`（`:319-325`）が `Reopen`（`SceneLifetime.cs:294-310`）を呼び、`IsClosing` を false に戻し、原因を消し、service を公開し直す。拒否（`SceneDirector.Instances.cs:279`）、2 回目の `Remove`（`:1244`）、回収の決着（`SceneDirector.Loading.cs:995-1003`）は、どれも根の `ReleaseFailure` しか見ない。
  - 順序 (a) 通常の Remove: P（OnDemand）の下に NA の子 C。`Remove(P)` の中で C の unload が投げる。1 回目の `Remove` は C の例外で失敗する（正しい）。P は `IsClosing = false`・`IsAvailable = true` に戻る。2 回目の `Remove(P)` は待たずに失敗せず、新しい撤去を走らせ、C が直れば P は `Removed` で終わる。`SceneFailureReclaimTests.DeferredRemoveReopened_NextRemoveSettles` はこの開き直しを期待として言明し、2 回目の `Remove` の成功と失敗の両方を合格にしている。§5 で AC15 に名指しした test は子の無い `Solo` の自分の解放だけを見る。1 回目の撤去の間に受理された `Scenes.Add("P")` の世代は `ReturnedTo` で止まり（`Loading.cs:583-587`）、新しい入口の要求は取り下げていないのに `SceneNotReadyException(Withdrawn)` を受ける（S1）。
  - 順序 (b) 生成の失敗の回収: P の下に NA の子 C。P の `OnLoaded` が投げ（取消の掃除の経路）、または `OnStabled` が投げ（3 相の経路）、回収の中で C の unload が投げる。P の `ReleaseFailure` は null のままなので、要求は `CleanupFailure == null` で決着する。取消の掃除の経路では P は閉じたまま辞書に残り、後続の `Scenes.Add("P")` は拒否されずに通過待ち（`Loading.cs:557-583`）で止まる。3 相の経路では P が開き直し、失敗した P に旧い Add が `AlreadyActive` で成功し、新しい Add は生成の flow の無い Ready 前の P に合流して決着しない。回収の印 `FailureReclaim` も開き直した個体に残り、後の利用者の `Remove(P)` で片付けの hook の例外が握られる（revision 13 の「並行する無関係な Remove に漏らさない」）。
  - 修正の向き（案）: 子孫の解放の失敗で撤去・回収が止まった個体を開き直さず、その個体にも解放の失敗を記録して T18・T23 の経路に乗せる。開き直しを契約として残すなら、§4.2 の「単調」と AC15 の文を変える事になるので Phase A へ戻す判断になる。
- **C'-2 締切の前に hook が取消によらない `OperationCanceledException` を投げると、個体は `ParentRemoved` で終わる。** 確信度: 中。
  - 違反する条件: S1（Ready に達しない理由を区別できる）、N5（手順が例外で失敗した個体の要求には全員に同じ失敗を返す）、T7。
  - 一次証拠: `IsCancellation`（`SceneDirector.Loading.cs:790-814`）は、世代が閉じておらず群の取消も無くても、自分の群が締切の前なら true を返す。`catch (OperationCanceledException)`（`:695-703`）はそれを `GenerationStop(DecidedReason ?? ParentRemoved)` にする。
  - 順序: 親の無い OnDemand の R。`OnPreLoaded` が自前の timeout などで `OperationCanceledException` を投げる（群の token は取り消されていない）。R は `ParentRemoved` で終わり、`Scenes.Add("R")` は `SceneNotReadyException`（`End.Reason = ParentRemoved`、`Failure = null`）を受ける。親は無く、元の例外は失われる。締切の後の同じ例外は `Failed` になる（`:788` の comment）ので、締切の前後で扱いが分かれる。旧い入口は今と同じく正常に戻る（`ThrowLegacyNotReady`）ので N6 には触れない。新しい入口のこの経路を見る test は無い。

**後続スライスの入力（違反根拠を伴わない、または凍結文の読みの確定で足りる物）**

- Remove の失敗のログの単位: §4.3 は「Remove ごとに 1 回」、実装は撤去の flow ごとに 1 回で、解放の失敗で残った個体への 2 回目以降の `Remove` はログしない。`RemovalReleaseFailure_NotReportedRemoved_SecondRemoveFailsFast` は 2 回の Remove でログ 1 回を期待する。AC11 の「待たない Remove の失敗が 1 回ログされる」を単独で言明する test は無い。読みの確定か test の追加。
- 待たれない旧い `BeginAdd`・`BeginUnload` の `Request` の失敗が、`Shareable` の観測済みの扱い（`SceneDirector.Operations.cs:68-93`）で、どこにもログされなくなった（base は GC の時の UnobservedTaskException で出ていた。`LogFailureOnce` は新しい入口の要求がある時だけ）。§4.10 の「緩める」行に書かれていない副作用。
- `SessionSeasonController.AddAndCaptureStableAsync`（`:401-427`）の非正常経路: 締切の後の session の取消が取り下げとして効く（T2 どおり）、失敗の型が `SceneNotReadyException` になり Game の側でもログされる、`RegisterObservedInstance`・`BindInstance` が try の外に出た。AC14 は正常経路だけを見る。
- `CascadeParentRemoved`（`SceneDirector.Instances.cs:715-720`）は旧い Unload の保留を除かずに回収の印を立てる。`CollectLoadedDescendants` は除く。条件が 2 か所で食い違う。
- `osm.scenes` の回収の予約は `ParentReclaim` だけで、締切の後に需要 0 で立てた予約（`Reserved`）を出さない（§4.14 の「回収の予約の有無」に含むかは文から決められない）。
- 誤った実装でも緑のまま残りうる test: `SceneDirectorFailedLoadCleanupTests.Recover_ResumesFailedPreUnload_AndAllowsReAdd` と `Recover_ResumesFailedAfterUnload` は hook の呼び出し回数を言明しない（回収が hook を呼び直す実装でも通る）。回収の途中の閉鎖を見る test が無い（code は閉鎖の例外を握っていないと読めた）。
- 軽微: `WaitService` の ct で取り消した待ち手が、公開か終わりまで `_serviceWaiters` に残る（`SceneLifetime.cs:436-438`）。

**確かめて欠陥を見つけなかった範囲:** `SceneDemandPolicy` と §4.4 の表（行ごと）、受理・需要の閉包・取り下げ・Ready の公開の順（1〜6）・終わりの公開（`SceneDirector.Instances.cs`）、群ごとの締切（`LoadUnitySceneCore`）、閉鎖（`Release`）、公開 API の signature と制約（`#nullable enable`、`record`・`init` 無し、asmdef・`SceneState` の差分無し、E5）、§4.10 の各行、§4.14 の追加（protocol の fixture・DebugStudio の契約を含む）、S7 の機械検査（3 つの grep を自分で流し、`190f265a` で各 1、head で各 0）、PlayerScene の `WaitService` の継続、revision 13 の hook の例外の受け手の範囲（ViewOut・`ReleaseScene`・`Dispose`・閉鎖の後の例外を握らない）。

**見られなかった範囲と残存リスク:** Unity の test・AC14 は流していない。`SceneDirector.Transitions.cs` の呼び出し先の細部、DebugStudio の消費側、`SceneDemandTests`・`SceneFailureReclaimTests` の全 method の読み、`RunGenerationCore` の祖先の引継ぎ（`HandOverSurvivingAncestors`）と、受理の後に閉包へ入る前の祖先が他の要求の取り下げで取り消される窓は深く追っていない。

### 独立レビュー 2 巡目（implementation head `a28d8969`、修正差分 `95de34ed..a28d8969`）

- 状態: 完了。2026-12-16。担当・モデル・独立性は 1 巡目と同じ（Claude Opus 5.5 の同じ session。今回は subagent を使っていない）。
- 入力: 凍結した Phase A は 1 巡目と同じ（`ac8ba7f8` の §1〜§5 は `b9a68573` と同じ。Phase A の revision は変わっていない）。Phase B の実装結果は `ac8ba7f8` の §6 の「未実行」「実行の記録（T1）」「implementation head」「機械検査」「担当」の項（sha256 `1636c2df…`）。修正差分は `95de34ed..a28d8969`（`docs/handoff` を除く。sha256 `aaa15f8a…`）。C' 用の決定記録は渡されていない。§6 の発見 C への対応の項と §7 は読んでいない。修正差分の code・test の comment と T1 の記録の 1 行に、発見 C の指摘の記号（D1〜D4）とその要約が書かれており、読んだ。blind は完全ではない。Unity は流していない。

**前巡の指摘の解消**

- **C'-1: 指摘した経路は解消した。** `Reopen` を消し、`ReleaseClaims` は自分の撤去を始める前に止まった組へ止めた例外を `FixReleaseFailure` で保存する（`SceneDirector.Unloading.cs:317-327`）。取消の掃除が止まった組も同じにした（`:696-709`）。これで `IsClosing` は一方向になる。2 回目の `Remove` は保存した例外で待たずに失敗する。同じ名前の Add は `Rejected(ReleaseFailed)` になる。通過待ちの世代は `CleanupFailure` 付きで終わる（`Withdrawn` にならない）。回収の決着も `CleanupFailure` 付きになる。開き直した個体に `FailureReclaim` の印が残る問題も、開き直しが無くなったので消えた。test は `DeferredRemoveChildReleaseFailure_ParentStaysClosed_NextRemoveFailsFast`・`RemoveStoppedByChildHook_AddDuringRemoval_SettlesAndKeepsLatest`・`RootStabledFault_ChildReleaseFails_RootStaysFailed` を足した。
- **C'-2: 解消した。** `IsCancellation`（`SceneDirector.Loading.cs:786-819`）は、世代が閉じたか、触れた群の取消が実際に立った時だけ取消とする。hook が自分で投げた `OperationCanceledException` は、締切の前でも `Failed` になる。旧い入口は `ThrowLegacyNotReady` で今と同じく正常に戻る。test は `RootPreLoadOwnCancellationException_FailsNotParentRemoved`。

**修正差分が持ち込んだ、現在の問いを阻害する欠陥（1 件）**

- **C'-3: 撤去・取消の掃除が実体の解放以外の例外で止まった時も、旧い入口の戻り方が変わった。** 確信度: 中〜高。
  - 違反する条件: N6、§4.10。「変える」行の 11（M9）が対象にするのは「解放の失敗で残った名前」だけである。§4.3 は、通常の `Remove`・Unload の hook の失敗の扱いを対象外（SS-2）とし、`ResumeUnloadFromCurrentState` も変えないとする。§2 の「言明が SS-1 で逆になる test」は 4 件が正とされている。
  - 一次証拠: 修正の後の `ReleaseClaims` と `CleanupCanceledScene` の catch は、止めた例外の種類を見ずに `FixReleaseFailure` を立てる。子の PreUnload・ViewOut の hook、取消の callback、子孫の列挙の例外も対象になる。立った後は `Admit`（`SceneDirector.Instances.cs:279`）が旧い入口の Add も拒み、`CompleteLegacyAdd` はその例外を投げる。
  - 順序: base（`190f265a`）では、`ReleaseClaims` は所有を外して完了させるだけで、P は Stable のまま再び使えた。修正の後は、旧い `UnloadScene("P")`／`BeginUnload("P")` の撤去が子の PreUnload の例外で止まると、P は閉じたまま「解放の失敗」として残る。その後の同じ名前の旧い `AddScene("P")`／`BeginAdd("P")` は、今の正常な戻り（P で完了する）でなく、その hook の例外で失敗する。P が取った子 C への旧い `BeginUnload("C")` も、C を外せなくなった。
  - 既存の test の言明の書き換え: `SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims`（取消の callback の例外で P の撤去が止まる場合）で、「通過待ちの旧い Add は P で完了する」「C は改めて撤去できる」を、「その Add は失敗で決着する」「P と C は閉じたまま」に書き換えた。この test は凍結した 4 件に入っていない。新しい入口でも、hook の失敗で残った個体への Add が `ReleaseFailed`（「前の世代が解放の失敗で残っている」）で拒まれ、理由の名と合わない。
  - 直し方の向きと判断: §4.2 の `IsClosing` の一方向（開き直さない）と、N6 の旧い戻り方を保つ事の両方を満たす形は 2 つ考えられる。(i) 実体の解放の失敗だけを `ReleaseFailure` として扱い、hook の失敗で止まった個体には旧い入口の今の戻り方（P で完了する Add、改めて出せる Unload）を写す。(ii) 旧い戻り方を変える行として §4.10 に足す。(i) は凍結した条件の中で B が直せる見込み。(ii) は凍結した条件を変えるので、owner の判断で Phase A を新しい revision として開くことになる。この担当は (ii) を選ばない。(i) で直せるかは B が確かめる。

**後続の入力（今回の差分から）:** `OwnFault`（`SceneLifetime.cs:206-210`）を使った NA の子への直接の要求の扱いと、`PublishEnd` で最新の世代を生きた前の個体へ戻す変更（`SceneDirector.Instances.cs:1068-1078`）は、読んだ範囲で凍結した条件に反しない。1 巡目の後続の入力 6 件は、今回の差分の対象外で未解消のまま。

### 証拠の監査（検証の後、implementation head `05e4fd1c`）

**置き換えた:** この項は、下の「証拠の監査（implementation head `592e8e72`）」で置き換えた。`05e4fd1c` の監査の記録として残す。

- 担当・日付: 実装と判定 C に関わっていない session（1・2 巡目の独立レビューと同じ session。モデルは Claude Opus 5.5。実装・発見 C・判定 C の担当と同じ系列なので、見落としが重なりうる）。2026-12-16。Unity は流していない（同じテストの再実行は必須でない）。
- 入力: 引き継いだ commit `2286ccac` の HANDOFF の §1〜§5（revision 14）。§6 の「実装」「revision 13 の実装」「未実行」「実行の記録（T1）」「implementation head」「機械検査」「担当」。修正差分 `a28d8969..05e4fd1c`（2 巡目の独立レビューの head 以降。`docs/handoff` を除く）。C' の証拠の監査用 bundle（取得案内 `artifacts/ss1/cprime-evidence-audit-guide.md`）。§6 の所見と採否、§7、PR は読んでいない。
- bundle の取得: `fetch` は `unconfirmed` で終わった（outputPath なし）。transfers に残った `download.zip` の sha256 が取得案内の packageSha256 `1809fff8…` と一致し、`manifest.json` の sha256 が reference の manifestSha256 `6bf2e91f…` と一致し、manifest の 4 file の sha256・bytes も一致した。`inventory.tsv` の 716 行は、3 つの zip を展開した 716 file の path・sha256・bytes と全部一致した（欠落 0・余剰 0）。この展開を入力にした。
- 検証した commit: 3 つの run は、どれも `80108ee7` の上で流れた（`scenario-run.json`・`driver.jsonl`）。`05e4fd1c..80108ee7` は `docs/handoff` の 1 file だけなので、code は implementation head と同じ。各 case の前後で head は同じ、index は空、作業木の差分は当てた patch だけで、戻した後に作業木は元に戻った（`restore` の 3 つの真偽が全部 true）。当てた差分（`restore-before.work.diff`）の +/- の行は、`judge-inputs/patches` の同じ名前の patch と 38 本とも一致した。
- 限定 run（`limited`）: filter は §5 の判定必須の表の class 17 個（新しい 7 class と互換の表の既存 10 class）の完全名を重複なく連結した物で、§5 の規則と一致する。202 件すべて合格（failed・skipped・inconclusive 0。step `status=passed`、子 process と Unity の終了コード 0、終了の確認あり）。§5 の表が名指しする method 76 個は全部この XML にあり、全部合格した。`SceneDemandPolicyTests.Table_AllRows` は `TestName` で 23 件の名前に展開され、全部合格した。2 巡目の独立レビューの head 以降に足した 5 件（`JoinedChild_ParentRemovedDuringPreLoad_EndsParentRemoved` ほか）も、この run で合格した。
- 誤った実装の patch: §5 の 35 本は全部 bundle にあり、どれも、名指しの method を含む class の完全名を単独で指定した run で赤になった。名指しの method は、Q5 を除いて全部赤。
  - **Q5 と Q5b。** 凍結の表の Q5 の patch（要求の取下げで、締切の前の世代だけを `CancelGroup` で取り消す）では、名指しの 3 つのうち `SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther` は赤にならなかった（祖先は Unity ロードの中、つまり締切の後なので、patch が取り消さない）。別の run `ss1c-judge-05e4fd1c-q5b` の Q5b（取消の対象は同じで、締切を見ずに群を取り消す。差はこれだけ）では、名指しの 3 つが全部赤になった（Cell_B が `ParentRemoved`、つまり祖先が取り消された）。凍結した文言「要求の token を世代の取消に直結する」には、締切を見ない Q5b の方が近い。Q5 の形の誤りも、AC3 の 2 件と AC4-b で赤になる。このため、patch を作り直した事は判定を弱めていない、と読んだ。
  - 期待した失敗の形と観測の差（どれも赤になる事は変わらず、誤りと同じ因果）:
    - Q5b の AC3。期待は「B が OCE」。観測は、新しい入口の B が `SceneNotReadyException`（`Withdrawn`）だった。
    - Q11。表の観測の代わりに、製品の診断の Error（`Failed-load recovery left Solo in Stable`）が unhandled log として test を赤にした。この log 自身が「辞書に Stable で残る」事を述べている。
    - Q33。名指しの method は「元の例外の log が出ない」（要求が決着しないので、決着の時の log が出ない）で赤になった。上限まで Pending である事そのものは、同じ run の `RootStabledFault_ChildReleaseFails_RootStaysFailed` が「120 frame で完了しない」で示している。
    - Q38。patch は Unity の解放の後で止めるので、表の「実撤去 0」ではなく、実撤去の後に `Removed` へ届かない形（lastEvent `Unloaded:Solo`）で赤になった。解放の前で止める誤りも同じ待ちで赤になる。
    - Q14。名指しの 2 件は、120 frame の上限ではなく NUnit の 180000 ms の timeout で止まった。Pending のまま止まる事は同じ。
  - R1・R2（凍結の表の外。修正の前の赤）: R1 は製品の code を `81caabbc` に、R2 は `95de34ed` に戻す patch（どちらも、`git diff 05e4fd1c <その commit>` の製品の行と一致した）。R1 は名指しの 2 件、R2 は名指しの 7 件が全部赤になった。R2 の 7 件には、独立レビューの 1 巡目の C'-1（`DeferredRemoveChildReleaseFailure_ParentStaysClosed_NextRemoveFailsFast`・`FailedParent_ReleasesOnlyUnstartedClaims`）と C'-2（`RootPreLoadOwnCancellationException_FailsNotParentRemoved`）の test が入る。`79fb21dd` で足した 5 件の修正の前の赤は、§6 の T1（`ss1b-red-79fb21dd`）にあるが、bundle には生証拠が無い。
- AC14: `build-playable` の Player の identity（`20261216T064128981Z-…`）が、`launch-human` の起動した Player と一致する（同じ run で build した物）。game の log は 70 行で、全部 JSON として読め（`<unparsed>` に当たる行は 0）、全部 `Information` だった（Error 以上 0）。`Start requested.` は 1 回。`OnStabledImpl HomeScene` → `[InGameSession] initial season ensure started` → `Player ready at Cell stream spawn` が各 1 回、この順で出た。player.log にも error・exception の行は無い。窓は exit code 0 で閉じた（`killed` false、`timeout` false）。AC14 の基準を満たす。
  - `build-playable` の step は `status=failed`（子 process の終了コード 1、`failure`「C# コンパイルエラーを検出しました」）。XML は 1 件合格、Unity の終了コード 0。Harness が拾ったのは unity.log の中の `-langversion:9.0` の BeeAssemblyBuilder のコンパイルで、ZLogger の補間文字列の CS8773 が 57 行出ていた。どれも SS-1 が変えていない file（`TitleScene.cs`・`InGameScene.cs` など。`190f265a..05e4fd1c` で差分なし）にある。Player は build されて起動した。SS-1 の欠陥ではないと読んだ（下の後続の入力）。
- 機械検査（§5 の S7）: `190f265a` と `05e4fd1c` で git grep を流し直した。`is not SceneDirector` 1 → 0、PlayerScene の `UniTask.WaitUntil(` 1 → 0、`IsSceneStable(identity) && ReferenceEquals` 1 → 0、`HpGaugeScene.cs`・`ConfirmDialogScene.cs` の `Scenes.AddChild`/`Scenes.Remove` 0 → 2。§6 の記録と一致する。
- `LogAssert.ignoreFailingMessages = true` を使う test（`SceneFailureReclaimTests` の 6 件）: 限定 run の出力に出た例外は、どれもその test が自分で注入した物だけで、想定外の例外は無かった。log の回数はこの 6 件では言明されない。

**現在の問いを阻害する欠陥:** なし。凍結した §5 の判定必須の test は全部合格した。35 本の patch は全部赤になり、名指しの method も全部赤になった（Q5 の名指しは Q5b で）。AC14 は基準を満たし、機械検査も一致する。

**C' 用決定記録（2 巡目の C'-3）:** revision 14（owner、2026-12-16）が §4.10 に N6 の例外の行を足して受けた。2 巡目で示した向き (ii) に当たる。撤去の条件は §4.3 にある。決定が不変条件を破る事も、凍結条件の意味・合否を変える事も示せないので、異議は出さない。

**Phase A の記録の食い違い（阻害でない。人間または Phase D の担当へ）:**

- §5 の AC8 の「互換の表の行と test」には、§4.10 の revision 12 の行（Distance の回収の 3 件）と revision 14 の行（通常の撤去が例外で止まった個体）に当たる行が無い。revision 14 の行は、`SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims` と `SceneFailureReclaimTests` の該当 test が限定 run の class に入るので、合格の証拠がある。revision 12 の行の `DistanceBranchClosureTests` は限定 run の filter の外で、判定 C の bundle に証拠が無い（§6 の T1 では `OneStarMaker.Tests.Streaming` の filter で流れている。全回帰ゲートでも流れる）。
- §2 の「言明が SS-1 で逆になる test」は 4 件のままで、revision 14 で言明が逆になった `SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims`（2 巡目の C'-3 の対象）が入っていない。

**後続の入力:**

- 判定 C の基盤: `PlayerKindEndToEndTests.BuildPlayable` の step は、Unity 内部の `-langversion:9.0` のコンパイルの CS8773 を拾い、test が合格でも `failed` を返す。AC14 の判定が step の status に頼らないよう、Harness の分類を後続で見直す価値がある。
- `NecessaryChildRequestedAfterParent_OwnLoadedFault_RequestsFailWithOriginal` では、同じ例外が 2 回 log された。`ignoreFailingMessages` のため回数は言明されない。1・2 巡目の「失敗の log の回数」の入力と合わせて SS-2 で見る。
- 1・2 巡目の後続の入力は、そのまま開いている。

**見られなかった範囲と blind の注記:**

- 読む範囲の規定どおり、§0 の全文は読まない事になっていた。この担当は、引継ぎ票を探す時に §0 の metadata の行（status の行と revision 12〜14 の記録）を読んだ。そこには、発見 C の 2 巡目が owner に返した件の要約と、外部レビューの comment の id がある。
- bundle の R1・R2 の patch（test の comment）にも、発見 C の D1〜D4 の名前と外部レビューの comment の id が入っている。
- 監査を始める前の `git log` で、判定 C の記録の commit `71d462ea` の件名を見た。件名は判定 C の結論の要約（限定 run 202 合格、Q5 は Q5b で名指しが赤、R1/R2、AC14 通過、GO）を含む。上の照合は全部生証拠から行ったが、結論を先に知っていた事は独立性を下げる。
- 生証拠の外（osm-ss1 の T1 の run、`79fb21dd` の赤）は見ていない。全回帰ゲートの結果は入力にしていない。

### 証拠の監査（検証の後、implementation head `592e8e72`）

- 担当・日付: 実装と判定 C に関わっていない session（1・2 巡目の独立レビューと `05e4fd1c` の証拠の監査と同じ session。モデルは Claude Opus 5.5）。2026-12-16。Unity は流していない。
- 入力:
  - 引き継いだ commit `1083daa9` の HANDOFF の §1〜§5（revision 14）。`2286ccac` と同じ文字列である事を照合した。
  - §6 の「実行の記録（T1）」「implementation head」「機械検査」。
  - 前の監査の head 以降の差分 `05e4fd1c..592e8e72`（`docs/handoff` を除く。`SceneDirector.Loading.cs` と `SceneFailureReclaimTests.cs` の 2 file）。
  - C' の証拠の監査用 bundle（取得案内 `artifacts/ss1/cprime-evidence-audit-guide-592e8e72.md`）。
  - §6 の所見と採否、§7、PR は読んでいない。今回は `git log` を `--format=%h` だけで読み、commit の件名を見ていない。
- bundle の取得: `fetch` は前回と同じく `unconfirmed` で終わった。transfers に残った `download.zip` を照合した。
  - zip の sha256 は `a147d1f8…` で、取得案内の packageSha256 と一致した。
  - `manifest.json` の sha256 は `bca34d5a…` で、reference の manifestSha256 と一致した。manifest の 4 file も一致し、manifest の head は `592e8e72` だった。
  - `inventory.tsv` の 661 行は、展開した file と全部一致した（欠落 0・余剰 0）。
- 検証した commit: 2 つの run は、どれも `07d30511` の上で流れた。`592e8e72..07d30511` は `docs/handoff` の 1 file だけ。各 case の前後で head は同じ、index は空で、`restore` の真偽は全部 true だった。当てた差分の +/- の行は、bundle の patch と 35 本とも一致した。
- 限定 run: filter は §5 の 17 class で、前回と同じ。203 件すべて合格した（failed・skipped 0、step `passed`、終了コード 0）。
  - §5 の名指しの method 76 個と、`Table_AllRows` の 23 件は、全部合格した。
  - 今回の差分で足した `LegacyNecessaryChildAdd_ParentLoadedOwnCancel_ReturnsWithoutPostProcess` も合格した。修正の前の赤は §6 の T1 に記録がある（`ss1b-red-a05acbe4`）。生証拠は bundle に無い。
- 誤った実装の patch: 35 本（Q5 は Q5b で当てた）は、どれも名指しの method を含む class を単独で指定した run で赤になり、名指しの method も全部赤になった。Q5b の名指しの 3 つも全部赤。
  - 35 本の patch の +/- の行は、`05e4fd1c` の bundle の同じ名前の patch と全部同じ。
  - 名指しの method の失敗の文言は、`05e4fd1c` の監査と同じ形だった。期待した観測との差（Q5b の AC3、Q11、Q33、Q38、Q14）も変わらず、どれも同じ誤りの因果である。
  - 凍結の表の Q5 そのものは今回は流していない。Q5 を Q5b に替えて判定を弱めていない、という読みは前の項のとおり。
- AC14:
  - `launch-human` の起動した Player の identity（`20261216T075502211Z-…`）は、`build-playable` の XML の時間（07:55〜07:57 UTC）に build された物である。
  - game の log は 70 行が全部読め、全部 `Information` だった。
  - `Start requested.` は 1 回。`OnStabledImpl HomeScene` → `[InGameSession] initial season ensure started` → `Player ready at Cell stream spawn` が各 1 回、この順で出た。
  - player.log に error・exception の行は無い。exit code 0、`killed`・`timeout` は false。AC14 の基準を満たす。
  - `build-playable` の step は前回と同じく `failed`。XML は 1 件合格、Unity の終了コード 0。理由は CS8773 の 57 行で、前の項で書いた、SS-1 が触れない file のコンパイルの物と同じ。
- 機械検査: `592e8e72` で git grep を流し直した。`is not SceneDirector` 0、PlayerScene の `UniTask.WaitUntil(` 0、`IsSceneStable(identity) && ReferenceEquals` 0、`HpGaugeScene.cs`・`ConfirmDialogScene.cs` の `Scenes.AddChild`/`Scenes.Remove` 2。§6 と一致する。
- `ignoreFailingMessages` を使う 6 件: 出力の例外は、どれもその test が注入した物だけ。
- 今回の差分の読み: 祖先の生成の失敗が `OperationCanceledException` の時、旧い Add は投げずに戻り、後処理へ進まない。§4.10 の旧い入口の戻り方を保つ向き（N6）で、新しい入口の振る舞いは変えない。test の 1 行の追加（`RootStabledFault_ChildReleaseFails_RootStaysFailed` で `Remove` の失敗を待って照合する）は言明を強める方向で、凍結条件を緩めない。

**現在の問いを阻害する欠陥:** なし。

**Phase A の記録の食い違い・後続の入力:** 前の項のまま開いている。AC8 の表に revision 12・14 の行が無い。§2 の「言明が逆になる test」に `FailedParent_ReleasesOnlyUnstartedClaims` が無い。`BuildPlayable` の step の分類。同じ例外の 2 回の log。

**見られなかった範囲と blind の注記:** 前の項の注記（§0 の metadata の行、判定 C の commit の件名を先に見た事）はこの監査にも当てはまる。今回の bundle に R1・R2 は無い。生証拠の外の T1 の run は見ていない。全回帰ゲートの結果は入力にしていない。

## 9. Phase D

- マージの前の準備（2026-12-16、Phase B の実装の session。owner の指示によりマージ・Draft の解除・HANDOFF の削除・task の終了・後始末はまだ行わない）。
- **Phase A の記録の漏れ 2 件を直した**（証拠の監査が挙げた食い違い。凍結した条件・合否は変えず、記録だけを直した）:
  - §5 の「互換の表の行と test（AC8）」に、§4.10 の revision 12 の行（Distance の回収の 3 件）と revision 14 の行（通常の撤去・取消の掃除が例外で止まった個体）に当たる 2 行を足した。test はどちらも判定 C の限定 run か T1・全回帰ゲートで合格している（revision 12 の `DistanceBranchClosureTests` は限定 run の filter の外で、T1 の `OneStarMaker.Tests.Streaming` と全回帰ゲートで合格）。
  - §2 の「言明が SS-1 で逆になる test」に `SceneOperationTests.FailedParent_ReleasesOnlyUnstartedClaims` を足した（5 件）。
- **後続への入力を移した:** §6 の SS-2・SS-5 への入力（非阻害の 4 件〔元の例外がログされない、合流した N1 が `Failed`、`BuildPlayable` の step の status、1 つの例外が 2 回ログに出る〕、revision 14 の撤去の条件、開き直さない理由、子孫だけを隔離する案、複合の障害の回復の範囲）と、§8 の 1 巡目の後続の入力の残りを、[SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-2・SS-5 の「SS-1 から移送した入力」へ移した。`BuildPlayable` の step の status は Scene の契約ではなく Harness の分類の件なので、同じ所の 8 に「所有する後続なし」として置いた（`PLAY_CONTENT_RESOLUTION_PROGRAM.md` §10 の U11 は `develop` で直後に U12 の行が足されていて、同じ所へ足すとマージで衝突したため、そこには置かなかった）。§6 の元の行には移した先を書いた。
- **証拠の保存・引渡しの確認:** task `ss1-instance-contract` の 3 つの bundle を、stage した process とは別の pwsh の process で取得案内どおり `fetch` した（2026-12-16）。3 つとも `status=passed`・`reasonCode=complete`・`stagingMissing=0`。
  - 判定 C（`judge-c-592e8e72-evidence-guide.md`）: zip の中の 661 file が `inventory.tsv` と全部一致（欠落 0・余剰 0）。
  - C' の証拠の監査用（`cprime-evidence-audit-guide-592e8e72.md`）: 661 file が全部一致。
  - 全回帰ゲート（`full-regression-gate-592e8e72-guide.md`）: 7 file が全部一致。
  - 取得案内は main checkout の `artifacts/ss1/` にあり、引渡し先は各案内のとおり。`05e4fd1c` の物（`judge-c-05e4fd1c-evidence-guide.md`、`cprime-evidence-audit-guide.md`。R1・R2 の生証拠を含む）も同じ task に残る。保存していない物: Phase B の T1 の run（`osm-ss1` の `TestResults/`。判定の入力ではなく、結果は §6 にある）。
  - Evidence の日次清掃 job: `evidence schedule status` は `status=passed`（scheduler は登録済み、次回 2026-12-17 03:00）。
- **PR 本文:** 判定 C と証拠の監査の結果の要約を足し、状態ブロックを最後の head に合わせた。
- **develop との試しのマージ:** `git merge-tree --write-tree origin/develop <この記録の commit>` で衝突なし（実際のマージはしていない）。`develop`（`ee0cc367`）は調査の base `190f265a` から 48 commit 進んでいて、製品の code の差は BuildContent・ContentResolution・SampleGame の Editor の Build などで、`Scripts/Runtime/SceneSystem`・`Tests/Scene`・`Tests/Streaming`・`UpdateSystem` には無い。flow.md の「マージの後の `develop` の全回帰」に当たるか（統合した結果が検証した入力と実質的に違うか）は、マージの判断の時に判断担当が決める。
- **残っている事（マージの前と後）:** owner のマージの判断と Draft の解除。マージの後の harvest（§0 の harvest to: `05-scene.md` の §5.14 を新しい入口の契約で置き換える、`21-scene-streaming.md` の backend の組み立て、`28-telemetry-contract-v3.md` の個体の連番。木の契約は SS-2 まで未成立と書く。program §9 の止める gate）、この HANDOFF の削除、`workflow-task.ps1 end`、branch と worktree の後始末。全回帰は、通過した head `75919019` からマージする head までの差分が文書と HANDOFF だけなら流し直さない。
