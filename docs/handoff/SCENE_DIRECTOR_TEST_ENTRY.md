# SceneDirector: test が複製を作る型付きの入口

## 0. メタデータ

- type: slice
- status: `A`（A1 初稿、A2 2 件、A3 統合案 revision 1。**未凍結。実装キューではない**）
- branch: `claude/scene-director-test-entry` / PR base: `develop`
- implementation base commit: `d6c991a410b2d16723586ae15db056f13694a079`（計画を書いた時の `develop`。凍結の時に `develop` の head へ取り直し、§1 の現況の行番号を確かめ直す）
- implementation head commit: `未固定`
- A3 凍結記録: `未凍結`
- risk: `normal`（変えるのは `SceneDirector` の internal の member と test だけ。公開 API、asmdef、所有者・寿命、`SceneState`、Addressables、並行処理を変えない）
- owner: root
- created: 2026-12-12
- expires: 2027-01-31 または置換 revision。期限までに凍結されなければ、次に `SceneDirector` の constructor か VFX の Play 系 test を触るスライスの計画へ、§2〜§5 を 1 項目として移してから本書を削除する
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md` §5.9 の「内部テストアクセサ」の一覧（足す 3 件、複製の決まり 2 つ、`SampleGame.Tests` も使う事。今の記述は `InternalsVisibleTo("OneStarMaker.Tests")` だけを挙げている）
- Phase A snapshot の取得案内・状態: 不要（Git 外の補助 file は無い。入力は base commit と本書だけ）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 未生成（`risk: normal` で独立レビューと証拠の監査を省く）
- 引継ぎ票: 次は A3 の凍結判断（owner）。凍結の後は Phase B の実装担当が §3〜§5 を読んで始める。読む範囲は既定どおり。必要な権限は、B は file の編集と機械検査だけ（Unity は要らない）、T1・判定 C・全回帰ゲートは Unity を実行できる環境。停止規則は §4 の差し戻し条件。引き渡さないものは無い

現在の承認は、この計画の文書と Draft PR まで（owner、2026-12-12）。本書の公開は Phase B、Unity の実行、マージを承認しない。
今の差分は本書と `docs/README.md` の 1 段落だけで、Runtime、test、asset、`.meta`、asmdef を変えていない。
この計画は Unity で何も実行せずに書いた。行番号と呼び出し元は base commit の source を読んで確かめた。

## 1. 目的と対象外

- 目的: test が製品の private な欄と constructor の引数の数を reflection で読んでいるために、製品の署名を変えられなくなっている状態を無くす。対象は `SceneDirector` の内部 constructor である。VFX の Play 系 test 3 本は「引数が 7 個の constructor」を探して呼ぶので、2026-11-17 に loader を足す変更が 1 度やり直しになり（commit `699ae83a`）、製品 code に「この署名は変えない」という comment と、そのためだけの overload が残った。test が「実アプリの SceneDirector と同じ常駐の依存で、別の SceneDirector を作る」用途に型の付いた内部の入口を与え、署名を変えた時に壊れる所が実行時ではなく compile で分かるようにする。恩恵を受けるのは、次に `SceneDirector` の constructor を変える実装の担当である。
- 利用者: `なし`
- 対象外:
  - 同じ 3 本の test が持つ他の reflection（`SceneResource` の `_children`・`_parent`、`InGameSession` の `_seasonController`、`LocalVfxEventTrigger`・`LocalVfxEventSession` の欄）。製品の署名を固定した実例が無い
  - `BuildContentDirectoryIntegrationTests` の `_contentDirectorySession`・`_sceneDirector` の reflection。Game の asmdef を参照しない方針で選んだ物で、facade の計画（Content Directory 起動の Runtime リファクタ候補）が制約として記録している
  - `FrameworkDebugCommandsTests`・`BeforeSceneLoadServiceStagingTests`・`InvalidCompanionConfigStartupTests`・`ObservationReloadTests` の reflection
  - initializer と常駐物の寿命（設計レビューの提言 2）。S4-4 の Phase D の後に別の計画で扱う
  - `SceneDirector` の公開 constructor、起動の配線（`AbstractApplicationInitializer` の `new SceneDirector(...)`）、loader の挙動
- 現況（base commit の source）:
  - `SceneDirector.cs` に constructor が 3 本ある。公開の 6 引数（134〜143 行）、internal の 7 引数（148〜158 行）、internal の 9 引数（163〜186 行）。7 引数は 9 引数へ `null` と `""` を渡すだけである
  - 7 引数の上の comment（146〜147 行）: 「この 7 引数の署名は変えない: 既存の test（VFX の Play 系）が引数の数で reflection してこの constructor を探し、アプリの SceneDirector の欄を写した複製を作る」
  - commit `699ae83a` の前は、internal の constructor は 1 本で、loader の 2 引数は既定値つき（`contentLoader = null`、`contentFallbackRepresentation = ""`）だった。同 commit が 7 引数を戻し、2 引数の既定値を外した。理由は commit message にあるとおり、VFX の Play 系 test が引数 7 個で探すからである
  - 同じ塊を写して持つ test は 3 file: `VfxScenePlayTests.cs`（372〜392 行）、`LocalVfxEventPlayTests.Scenes.cs`（207〜228 行）、`SeasonMajorEventPlayTests.Scenes.cs`（155〜177 行）。どれも `AppInitializer` の `s_instance`、`AbstractApplicationInitializer` の `_sceneDirector`、`SceneDirector` の `_uiCommon`・`_loadingDisplay`・`_assetManagement`・`_sceneVariant`・`_useContentDirectory` を名前で読み、`GetConstructors(...).Single(c => c.GetParameters().Length == 7)` で constructor を呼ぶ
  - 後ろの 2 file は、読んだ `_assetManagement`（`IAssetDiagnostics` として owner の数を数える）と `_sceneVariant`（`AssetKey.FromDescription` に渡す）を、複製を作った後にも使う
  - 7 引数を型で呼ぶ所が他に 4 つある。公開 constructor の連鎖（141 行）、`SceneDirectorContentLoaderTests.cs` の 88 行・149 行、`SceneVariantForwardingTests.cs` の 116 行（派生 class の `: base(`）。internal の constructor を既定値つきの 1 本に戻せば、4 つとも書き換えずに compile できる
  - `AppInitializer.CurrentSceneDirector`（internal static、40 行）が既にあり、`SampleGameUnitPlayProbe` が型で読んでいる。`SampleGame.Tests` は `SampleGame.DependOnAll` と `OneStarMaker.Runtime` の両方から `InternalsVisibleTo` を受けている
  - `SceneDirector` には internal の「テストアクセサ」の節が既にある（272〜284 行: `ContainsScene`・`GetSceneState`・`HasPendingUnload`・`SceneHistoryCount`）
  - VFX の fixture は Play に入る前に content の mode を addressables にする（`VfxPlayTestFixture.cs` の `EnterPlayModeWithApp`）。loader は directory の Play でだけ非 null なので、この 3 本の中ではアプリの loader は null である
  - loader を持つ `SceneDirector` は、Editor の Play の複製（snapshot）が宣言する identity を「台帳経由で unload する」と印す（`SceneDirector.Loading.cs` の 440〜445 行）。loader を持たない `SceneDirector` が同じ Play で同じ identity を載せると、名前で再利用して名前で unload し、預かった複製を離す。comment が防ぐと書いている事である
- UC ごとの利用者の入力: `なし`（利用者の操作が無い）

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: VFX の Play 系 test 3 本が、`SceneDirector` と initializer への reflection を使わずに今と同じ依存の `SceneDirector` を作り、その結果 `SceneDirector` の internal の constructor を 1 本に戻せるか。
- 進める最低条件:
  - 不変条件:
    - **I1 loader の照合を通す `SceneDirector` から、照合を通らない複製を作らない。** 崩しうる経路は 2 つある。(a) 入口が今の 7 引数と同じく loader に `null` を渡すだけだと、directory の Play で作った `SceneDirector` から loader の無い複製が出来、§1 の最後の行の順序（名前で再利用、名前で unload）が起きる。今の reflection でも同じ事が出来るが、VFX の 3 本は addressables の mode なので起きていない。(b) 入口が自分の loader を複製へ渡すと、預かった複製の宣言を 2 つの `SceneDirector` が共有する。どちらも作らせないので、入口は元が loader を持つ時に例外を投げる。探索した境界: `_contentLoader` を読む所は constructor と `SceneDirector.Loading.cs` の 444・660・695・730 行だけ、記録を入れる所は 731〜734 行だけ（base commit の検索）。directory の Play で複製を作る test は base commit に無い（`EditorSnapshotCandidateIntegrationTests.cs` の 197 行は自前の loader を渡す別の `SceneDirector`）。未確認: (a) の順序は source の読みで、Play で再現していない
    - **I2 複製を作る操作は、元の `SceneDirector` とその常駐の依存に何も書き込まない。** この主張は「作る操作」に限る。崩しうる経路: 入口が元の Scene の台帳・履歴・event の購読を複製と共有する、または元の欄を書き換える。探索した境界: constructor が受ける 9 個の値のうち、複製と共有するのは `UICommon`・loading 表示・`AssetManagement` の 3 つの参照と、variant・mode の 2 つの値で、今の test が reflection でしている事と同じである。台帳（`_currentScenes`）・履歴・`_sceneEventSubject` は欄の初期化子が instance ごとに作る（78〜105 行）。static の状態は無い。未確認ではなく範囲の外: 作った後に、元と複製へ同じ identity を載せると、共有する `AssetManagement` の Scene の台帳が identity 単位なので、複製の unload が元の Scene を消す。今の test と同じ性質で、このスライスは入口の XML doc に「元と複製に同じ identity を載せない」と書くだけにする
    - **I3 公開面と既存の呼び出しを変えない。** 崩しうる経路: constructor を 1 本に戻す時に、公開 constructor の署名か既定値が変わる、または 5〜9 引数の既存の呼び出しが別の overload に解決される。探索した境界: `new SceneDirector(` は base commit に 7 箇所（`AbstractApplicationInitializer.cs` 447 行、`SceneDirectorContentLoaderTests.cs` 88・149・200・370・418 行、`EditorSnapshotCandidateIntegrationTests.cs` 197 行）と公開 constructor の連鎖。派生 class の `: base(` は 3 箇所（`SceneDirectorContentLoaderTests.cs` 401 行が 9 引数、`SceneVariantForwardingTests.cs` 116 行が 7 引数、`TestableSceneDirector.cs` 70 行が 6 引数）。公開は必須 5 個と既定値 1 個、internal は必須 7 個と既定値 2 個なので、引数が 5〜6 個なら公開、7〜9 個なら internal にだけ当たり、曖昧にならない。7 引数の呼び出しは今も `null` と `""` が渡っており、既定値と同じである。この形は `699ae83a` の前に compile していた。名前付き引数で呼ぶ所と、constructor を reflection で探す他の所は無い。未確認: compile そのもの（Unity を実行していない）
  - 成立条件:
    - **S1** `SceneDirector` の internal の constructor が 1 本で、「この 7 引数の署名は変えない」の comment が無い
    - **S2** VFX の 3 file に、`SceneDirector`・`AbstractApplicationInitializer`・`AppInitializer` への reflection が無い
    - **S3** VFX の Play 系 test 16 件（§5 の表）が、graphics のある実行で `Passed` になる
- 受け入れ条件:
  - **AC1a（I1。失敗経路）** loader を渡して作った `SceneDirector` で入口を呼ぶと `InvalidOperationException` になり、複製は返らない
  - **AC1b（I1）** directory の mode で loader 無しに作った `SceneDirector` から複製を作り、元が載せていない identity を複製に載せる。複製の `AddScene` の前後で directory の port の Scene の load が 1 回増え、その表現が元の variant で、複製の `GetContentLoadRecord` が null を返す。不合格の例: port が呼ばれない（元が先に同じ identity を載せていて空振りしている）、記録が非 null
  - **AC2（I2）** test は元とは別の factory と別の map を入口に渡す。複製の `AddScene` の後、渡した factory が Scene を作っていて、元の factory は作っていない。元の map にだけある identity を複製に載せると `SceneResource not found` で失敗する。複製の `SceneVariant` は元と同じ値、`AssetManagement` は元と同じ参照を返す。元の `ContainsScene` は複製に載せた identity に false を返す。複製は test が自分で `Dispose` する
  - **AC3（I3。失敗経路を含む）** 差分が §3 の 5 file だけで、`SceneDirector.cs` に public な member の追加・変更が無く、`SceneDirectorContentLoaderTests.cs` の差分が追加行だけ（削除 0）である。不合格の例: 既存の呼び出しか `: base(` を書き換えて compile を通している
  - **AC4（S1）** `SceneDirector.cs` の `internal SceneDirector(` が 1 件で、`この 7 引数の署名は変えない` が 0 件
  - **AC5（S2）** VFX の 3 file で `GetConstructors`、`typeof(SceneDirector)`、`typeof(AbstractApplicationInitializer)`、`Type.GetType(`、`new SceneDirector(` の検索が 0 件。base commit では前の 4 語は置き換える塊の中にだけ在り、最後の語は 0 件である。最後の語は、test が constructor を直接呼ぶ形に戻らない事（constructor に引数を足しても 3 file を直さずに済む事）を見る
  - **AC6（S3）** §5 の表の VFX の 16 件が XML に在って `Passed`（`-WithGraphics` の限定 run。step が `status=passed`・`exitCode=0`、Inconclusive は 0）
- ここでは答えない問いと所有する後続スライス: 対象外の reflection を型に置き換えるか（所有する計画は今は無い。製品の署名を固定した実例が出た時に、そのスライスが A0 に取る。所有先を作るためだけの文書は足さない）。常駐物の寿命の所有（S4-4 の Phase D の後に書く計画。文書はまだ無い）。directory の Play の中で複製を作れるようにするか（必要とする test が出た時のスライス。それまで入口は拒む）。
- スライス分割の判断: `なし`。変更理由は 1 つ（test のための入口を型にする）で、constructor を 1 本に戻す事はその結果である。入口だけを先に入れて constructor を残す分け方は、固定の comment が製品に残るので取らない。
- 判定定義: GO は AC1a・AC1b・AC2〜AC6 が全部成立。1 つでも不成立なら NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: `なし`
- 決定記録: `なし`
- 本文へ転記した実装制約:
  - 入口は `SceneDirector` の internal の member 3 つに限る。名前と形は §3 のとおり。public にしない。initializer と `AppInitializer` に member を足さない
  - `AssetManagement` は同じ名前の名前空間と class が在る。`SceneDirector` の code はこの名前を単独で使っていない（base commit の検索で comment と `using` だけ）ので通る見込みだが、compile していない。名前が当たって通らない時は、実装の担当が名前だけを変えて本書に記録する。数と形は変えない
  - 複製を作る入口は、元が loader を持つ時に `InvalidOperationException` を投げる。持たない時は loader に `null`、fallback の表現に `""` を渡す。自分の loader を渡す引数や overload を作らない
  - 入口の XML doc に、directory の Play（loader のある `SceneDirector`）では使えない事と、元と複製に同じ identity を載せない事を書く
  - test は `AppInitializer.CurrentSceneDirector` から元を得る。3 file で共有する helper を新しく作らない（置き換えた後は 1 行の呼び出しで、共有する物が残らない）
  - 対象外の reflection の行は差分に出さない
- 未決事項: 1 件。目的レビューが目的の欄の文言そのものに付けた指摘（§5.1 の表の「目的の文言」の行）の採否。規則により、この欄の文言への指摘は owner が裁定する。担当の立場は「文言を変えない」。指摘が求める言い切り（対象は 3 file、private な欄の読み取りも含む、constructor を変えても test は直さない、comment と overload を消す）は、S1・S2 と AC4・AC5 が既に条件として持っている。入口の名前、置き場所、test の置き場所は担当が決めて §3 に書いた。

## 3. 責務マップ

| file | 責務（変えない） | このスライスで変える事 | 所有者・寿命、依存、公開面 | test の境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|
| `OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.cs` | 欄、constructor、Dispose、`ISceneQuery`、テストアクセサ | internal の constructor を 1 本に戻す（7 引数と comment を消し、9 引数の末尾 2 つに既定値）。「テストアクセサ」の節に 3 つ足す: `internal SceneDirector CreateSibling(ISceneFactory sceneFactory, SceneResourceMap sceneResourceMap)`（元が loader を持てば例外）、`internal string SceneVariant`、`internal IAssetManagement AssetManagement` | 状態を足さない。複製の所有者は呼んだ test で、test が `Dispose` する。依存 edge を足さない。public は変えない | `OneStarMaker.Tests` の単体 test で、Play なしに確かめられる | 337 → 約 345 |
| `OneStarMaker/Tests/Scene/SceneDirectorContentLoaderTests.cs` | loader の有無で変わる `SceneDirector` の挙動の test | AC1a・AC1b・AC2 の test を 3 件足す。既存の行は変えない（差分は追加だけ） | 既存の fixture（fake の backend、directory の port、loader）をそのまま使う | 自身が test | 535 → 約 600 |
| `SampleGame/Tests/Rendering/Vfx/VfxScenePlayTests.cs` | 配置済み VFX の Scene の Play test | 372〜392 行の塊を `AppInitializer.CurrentSceneDirector` と `CreateSibling` の呼び出しに置き換える | 変えない | 自身が test | 479 → 約 465 |
| `SampleGame/Tests/Rendering/Vfx/LocalVfxEventPlayTests.Scenes.cs` | 局所 event の VFX の Scene の組み立て | 207〜228 行を同じ形に置き換え、`assets` と `sceneVariant` を複製の `AssetManagement`・`SceneVariant` から取る | 変えない | 自身が test | 377 → 約 363 |
| `SampleGame/Tests/Rendering/Vfx/SeasonMajorEventPlayTests.Scenes.cs` | 季節の大 event の Scene の組み立て | 155〜177 行を同じ形に置き換える | 変えない | 自身が test | 350 → 約 336 |

- 表の path は `unity/Assets/` からの相対である。
- 行数の警報: `SceneDirectorContentLoaderTests.cs` は今も 500 行を超えている。足す 3 件は同じ fixture と同じ変更理由（loader の有無）を使うので分けない。fixture を写した新しい file を作る方が管理する物が増える。
- 入口を 3 つにした理由: 複製を作るだけなら 1 つで足りる。後ろの 2 file は、複製と同じ `AssetManagement` と variant を組み立ての後にも使うので、読み口が 2 つ要る。欄 5 つを全部読み口にして test に constructor を呼ばせる形は、member が 5 つになり、「loader を引き継がない」という決まりが 3 file に散るので取らない。
- 読み口 2 つは private な欄を internal に開ける事になる。reflection を状態の露出に置き換えるだけ、という見方（目的レビュー）に対して: 読み取り専用で状態を足さず、既にある「テストアクセサ」の節と同じ扱いで、名前を変えた時に compile で分かる。`AppInitializer` 側に読み口を足す形は、Game に member が増えるだけで数が減らない。
- `SceneVariant` の読み口: Architecture 5 章は「公開 setter/getter は持たない」と書いている。足すのは internal で、同章 §5.9 の内部テストアクセサと同じ扱いにする。

## 4. 実装計画

- 変更対象: §3 の 5 file。他の file は変えない。
- 順序:
  1. `SceneDirector.cs`: 入口 3 つを足す。constructor を 1 本に戻す。
  2. `SceneDirectorContentLoaderTests.cs`: AC1a・AC1b・AC2 の test を足す。
  3. VFX の 3 file: 塊を置き換え、使わなくなった `using` を file ごとに確かめて消す（`System.Reflection` は対象外の reflection が使うので残る）。
  4. 機械検査（AC3〜AC5 の検索と、`contract-audit`）。
- Phase B から Phase A へ差し戻す条件: 入口を public にしないと test から呼べない。initializer か `AppInitializer` に member が要る。constructor を 1 本に戻すと I3 に挙げた呼び出しか `: base(` のどれかを書き換えないと compile できない。VFX の 3 本のどれかが、loader のある `SceneDirector` から複製を作っている。3 file のどれかが、ここに挙げていない `SceneDirector` の private な欄を読んでいる。
- 対象外を維持する方法: 差分を §3 の 5 file に限る。AC5 の 5 語は、対象外の reflection の行（`GetField("_children"` 等）に当たらない事を base commit で確かめてある。

## 5. テストとレビュー計画

- 単体テスト: AC1a・AC1b・AC2 の 3 件（下の表）。Play に入らない test で、既存の fixture（fake の backend、directory の port、loader）で書ける。
- 差し戻し中の起点 `-Filter`: 下の判定必須テストの限定 run と同じ。
- 判定必須テスト（GO 候補 head）:

| 受け入れ条件 | test の完全名 |
|---|---|
| AC1a | `OneStarMaker.Tests.SceneSystem.SceneDirectorContentLoaderTests.Sibling_FromDirectorWithLoader_IsRejected`（新規） |
| AC1b | `OneStarMaker.Tests.SceneSystem.SceneDirectorContentLoaderTests.Sibling_WithoutLoader_UsesDirectEntry_AndNoRecord`（新規） |
| AC2 | `OneStarMaker.Tests.SceneSystem.SceneDirectorContentLoaderTests.Sibling_UsesGivenFactoryAndMap_AndLeavesOriginalUntouched`（新規） |
| AC6 | `SampleGame.Tests.Rendering.Vfx.VfxScenePlayTests` の 5 件: `Supported_SeasonAndCellVfxScenes_EnableAndEmit`、`Paused_PlacedVfxScenes_DoNotStartUntilResume`、`Unsupported_RealVfxScenes_EnableNothingAndLogNothing`、`Unconfigured_RealVfxScenes_EnableNothingAndLogNothing`、`ParentUnload_RemovesVfxSceneObjects` |
| AC6 | `SampleGame.Tests.Rendering.Vfx.LocalVfxEventPlayTests` の 5 件: `Enter_SpawnsAtTrigger_AndCellUnloadDestroysBeforeSourceRelease`、`Supported_RealBackend_OneEffectAtTrigger_AndNoneTheFrameAfterRemoved`、`DestroyTriggerObject_DestroysInSameFrame_AndCellUnloadDoesNotDestroyAgain`、`ReloadCellAndEvents_TriggerSpawnsAgain_AndOldInstanceStaysDestroyedOnce`、`Unsupported_EnterAndUnload_NoBackendCallsNoExtraLogs_AndNoSourceLeft` |
| AC6 | `SampleGame.Tests.Rendering.Vfx.SeasonMajorEventPlayTests` の 6 件: `Start_SpawnsAtBothAnchors_AndSurvivesCellUnload`、`CompletionAndBranchSwitch_RecordingBackend_DestroyBothBeforeSourceRelease`、`CompletionAndBranchSwitch_RealBackend_EventEffectsGoneTheFrameAfterRemoved`、`Unsupported_StartAndComplete_NoBackendCalls`、`SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected`、`Planner_StartTriggerInCellEvents_StartsEvent_AndCompletionRecoversIt` |

  限定 run のコマンド（`-Filter` は正規表現の部分一致で、`|` でつなぐと 1 本の正規表現になる）:

  ```text
  pwsh tools/run-tests.ps1 -WithGraphics -Filter 'OneStarMaker.Tests.SceneSystem.SceneDirectorContentLoaderTests|SampleGame.Tests.Rendering.Vfx.VfxScenePlayTests|SampleGame.Tests.Rendering.Vfx.LocalVfxEventPlayTests|SampleGame.Tests.Rendering.Vfx.SeasonMajorEventPlayTests'
  ```

  同じ class の既存の test も走るので、XML の `total` は表の 19 件より多い。照合は表の 19 件の名前で行う。AC3〜AC5 は差分と検索で見る（Unity は要らない）。
- 誤った実装の patch:

| patch | 言明 | 受け入れ条件 | 名指しの test |
|---|---|---|---|
| P1 | `CreateSibling` が、元が loader を持つ時の拒否をしない | AC1a | `…SceneDirectorContentLoaderTests.Sibling_FromDirectorWithLoader_IsRejected` |
| P2 | `CreateSibling` が、渡された factory の代わりに自分の `_sceneFactory` を渡す | AC2 | `…SceneDirectorContentLoaderTests.Sibling_UsesGivenFactoryAndMap_AndLeavesOriginalUntouched` |

  限定 filter は `OneStarMaker.Tests.SceneSystem.SceneDirectorContentLoaderTests`。
- 全回帰ゲートの適用除外: `なし`（実装変更を伴うので適用する）
- 全回帰ゲートの実行条件: 空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を最終の head で 1 回。
- 統合・Unity テスト: 上の判定必須テストと全回帰ゲートだけ。新しい Play の test は足さない。
- 操作・実行時・目視条件の検証経路: 操作・目視の条件は無い。実行時の条件は AC6 で、判定 C の実行担当が Unity を実行できる環境で上の限定 run のコマンドを流し、`step.json` が `status=passed`・`exitCode=0` である事と、表の 19 件がそれぞれ XML に在って `Passed` である事を見る。証拠は run の XML・log・`step.json`。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: 未知の経路は無い（既存の runner と既存の test）。ただし Unity の実行は **未確認。初回確認は Phase C**。理由: 計画を書いた環境に Unity が無い。担当: 判定 C の実行担当。確認地点: 判定 C の限定 run。`|` でつないだ filter が意図した 4 class に当たるかも、この run の XML で確かめる（同じ形の前例は他の計画に在るが、この 4 class では流していない）。不成立の時は、落ちた test の失敗を B へ戻す（基盤を足す必要は無い）。
- 人間の判断が必要な条件と合意した担当・証拠の受け入れ方: `なし`
- 高コスト証拠: `なし`
- 判定 C の照合 script の方式: `なし`（XML の test 名と結果を読むだけ）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、AC3〜AC5 の検索。
- A0/A1 主担当・モデル・ベンダー: Claude（Anthropic、cloud の session）。モデルの版は記録しない
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: `省略`（`risk: normal`）
- 独立性の推奨（別系列）を満たせない場合の記録: A2 の 2 件は主担当と同じ系列の別 session である。共通の盲点がありうる

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビューごとの観点・担当・モデル・ベンダー、入力版:
  - アーキテクチャゲート: Claude（Anthropic）の別 session。入力は固定 base `d6c991a410b2d16723586ae15db056f13694a079` の clean な detached checkout と、初稿の copy（sha256 `11f58f8912ad3407a0f91996bc63e55c0a707cb7632c9b983e1b73185be2e32e`）。担当が HEAD・clean・hash を照合してから読んだ。Unity も compile も実行していない
  - 目的レビュー: Claude（Anthropic）の別 session。渡したのは目的の欄の原文だけ（sha256 `4d720eabeb5327c035471328997077234a758f5ead58921eaf58905e64d0979c`。利用者は `なし`）。file も道具も使わせていない
  - 2 件は互いの指摘を見ていない。主担当と同じ系列なので、共通の盲点がありうる。モデルの版は記録しない
- A3 統合担当・モデル・採否: 統合は主担当（Claude、Anthropic）。指摘は出所で確かめてから採否を決めた。

| 出所 | 指摘 | 採否と理由 |
|---|---|---|
| アーキテクチャ（阻害） | AC5 の検索語 `Field("_` が対象外の `GetField("_children"` 等に当たり、AC5 と「対象外の行を差分に出さない」を両立できない | 採用。AC5 の語を 5 つに替えた。base commit で、対象外の行に当たらない事を確かめた |
| アーキテクチャ（阻害） | §0 の implementation head の値が規則の 3 つ（SHA、句、`未固定`）のどれでもない | 採用。`未固定` にした |
| アーキテクチャ | I1 が仕組みで書かれている。loader の無い複製を directory の Play で作ると、預かった複製を名前で unload する順序がある。入口は loader のある元を拒む方が筋が良い | 採用。I1 を主張に書き直し、入口は拒む。AC1 を AC1a・AC1b に分け、P1 を拒否の欠落に替えた。VFX の 3 本は addressables の mode なので影響を受けない |
| アーキテクチャ | I2 は「作る操作」では破れないが、作った後に同じ identity を載せると元の Scene が消える | 採用（範囲の明記）。I2 を作る操作に限ると書き、XML doc に決まりを書く。挙動は今の test と同じなので変えない |
| アーキテクチャ | AC1 の観測の時点が曖昧で、空振りで合格しうる | 採用。AC1b に「元が載せていない identity」「port の load が 1 回増える」を書いた |
| アーキテクチャ | AC2 と P2 は、元と別の factory・map を渡さないと赤にならない | 採用。AC2 に書いた |
| アーキテクチャ | 7 引数を型で呼ぶ所と I3 の一覧に、派生 class の `: base(` が入っていない | 採用。§1 と I3 に 3 箇所を足し、AC3 を「差分は 5 file だけ、既存の test file は追加行だけ」の形にした |
| アーキテクチャ | `-Filter` が実行できる形で書かれていない。件数は run の総数と合わない。合否は step で読む | 採用。コマンドを字面で書き、照合を名前にし、step の条件を足した。総数の見込みは書かない（数えた値を確かめていない） |
| アーキテクチャ（軽微） | 「ここでは答えない問い」に所有する文書の名が無い | 不採用。所有する計画が実際に無い。名を付けるためだけの文書は足さず、無い事と取る時点を書いた |
| アーキテクチャ（軽微） | harvest 先の記述は `OneStarMaker.Tests` だけを挙げている | 採用。§0 の harvest の欄に書いた |
| 目的レビュー（保証） | constructor に引数を足しても test 3 本は直さずに済む事を保証する。試しに足して確かめる | 一部採用。AC5 に `new SceneDirector(` が 0 件を足した。試しの変更と run は取らない（3 file が constructor に触れない事は検索で言える） |
| 目的レビュー（作らない） | private な欄を internal に開けて test に読ませる形にしない | 不採用。理由は §3 の「読み口 2 つ」の行 |
| 目的レビュー（作らない） | 汎用の factory、fallback、互換用の overload、使わない差し替え引数、lint、他の test の掃除を作らない | 初稿と一致。実装制約に在る |
| 目的レビュー（目的の文言） | 手段（入口）が目的に混じる。範囲が曖昧（private な欄も対象か、3 本だけか）。「compile で分かる」が 2 通りに読める。comment と overload を消す事が完了条件として書かれていない | owner の裁定（§2 の未決事項）。担当の立場は「文言を変えない」 |

- 目的・利用者の欄は A1 から変えていない。A2 の後に変えたのは §0 の 3 欄、§1 の現況の 2 行、§2〜§5 で、アーキテクチャの再レビューは取らない。理由: 変更は全部アーキテクチャの指摘への対応で、新しい状態・依存・公開面を足しておらず、拒否の追加は入口を狭める方向である。
