# S5: Play の入口を OSM の製品にする（program、revision 4.1、採用済み）

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に `slice` の HANDOFF を切る）
- status: **採用**（revision 4.1。owner が 2026-12-12 に採用し、§7 の D-1〜D-3 を推奨どおりに決めた）。S5 の計画はこの文書が正で、上位の program の S5 の行はこの文書への pointer にした
- 版の経緯:
  - 2026-12-10 revision 1。作者の環境の前提の棚卸し（18 行）を基準に 8 スライスへ並べた。
  - 2026-12-11 revision 2。Draft PR #261 のレビューを受け、芯を入口の公開契約に改め、BuildSystem の単独の入口（X6）を S5 の設計の場へ戻した。
  - 2026-12-11 revision 3。owner の依頼で、revision 1・2 とレビューの枠に依らず、上位の program の S5 への入力の原文と base の code から作り直した。変えた点は 3 つ。(1) 順序を「公開契約を先に決めて移す」から「SampleGame の中で継ぎ目を作り、動く形を確かめてから移して公開する」にした（§4）。(2) bootstrap の合成は host の知識ではなく OSM の起動の規約だと code で確かめ、X6 を S5 の前提から外した（§3。revision 2 とレビューの指摘 2 の訂正）。(3) スライスを 5 つにした（§5）。revision 1・2 の本文は PR #261 の履歴にある。
  - 2026-12-12 revision 4。PR #266 の外部計画レビュー（1 巡目、head `11d2c33`）の P1 3 件・P2 3 件を全て採った（§9）。芯・順序・スライスの分け方は変えない。
  - 2026-12-12 revision 4.1（本書）。外部計画レビュー 2 巡目（head `1e7d12d`）の P1 1 件・P2 1 件を採り、§4.1 の I1〜I3 を、入口を採用していない host と、採用したがまだ使えない host を分ける形に書き直した（§9）。
- レビューの状態: 外部計画レビュー 2 巡目まで済み（採否は §9）。2 巡目は前巡の P1・P2 の解消を確認し、revision 4 で新しく足した I1/I2 の境界に P1 を 1 件出した。revision 4.1 はその修正差分だけ。独立レビュー（A2）は各スライスで行う。§5 はスライスの単位の計画で、API の形・変える既存 test・受け入れ条件は各スライスの A1 が書く
- branch: `claude/s5-play-entry-program`（計画ブランチ。PR の base は `develop`。revision 1・2 は別の branch `claude/s5-editor-workflow-program` の PR #261）
- 調査の base: `86dd4cb`（`develop` の head、2026-12-10）。code の事実は全てこの base で読んだ。S4-3c-5（PR #260、作業中）の変更は含まない
- implementation head commit: 該当なし（program）
- risk: スライスごとに決める。S5-b（ログ定数の内部可視性と reload 後の監視先）と S5-d（Framework への移設と公開面）が `high`
- owner: root（依頼者）
- created: 2026-12-10
- expires: 2027-02-28（計画の期限。実装の納期ではない。§7 の D-3）、または §5 の各スライスの HANDOFF へ取り込まれた時点
- harvest to: `unity/Assets/Docs/Architecture/35-declared-play-path.md`（「経路は全て SampleGame にある」と書く節を、Framework の入口と host の登録に書き換える）、`04-app-startup.md` §4.6〜§4.8、`13-resource-system.md`（状態の読み口と cache の明示の操作）、`18-asset-description.md`（bootstrap の合成の置き場）、`unity/Assets/README.md`（依存図）、`README.md`「試す」
- 関連: [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)（上位の program。§8 の S5 の行と「移送した入力」の S5 の項、§4.3、§10 の U7〜U9 が入力）、[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md) §9.3、[ASSET_BUILDSYSTEM_INDEPENDENCE.md](ASSET_BUILDSYSTEM_INDEPENDENCE.md) §2.2 の X6・X7、[BUILDSYSTEM_STANDALONE_ENTRY.md](BUILDSYSTEM_STANDALONE_ENTRY.md)（2026-12-31 に再開。X6a・B・C1 は完了、C2〜E は未凍結）
- owner の決定（この文書の前提）: **S5 の入口は Framework 側に置く**（2026-12-10）。
- 引継ぎ票:
  - 次の Phase・役割: なし。S5-a〜S5-e は全て完了した（S5-e は [PR #401](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/401)、2026-12-31）。
  - 次の作業: §8 に残る項目は、書いてある条件が来た時に、個別のスライスとして起こす。Play 入口の S5-d2 は [PR #383](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383) で完了。
  - 引き継ぐ commit: 着手時の `develop`。Play の登録と読み口は [§35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md#play-の入口の-host-登録)。
  - 必要な権限: なし（文書だけを変える）。
  - 停止規則: 各スライスの A1 は、開始の時に最新の `develop` と開いている PR を見て、同じ file を触る作業中のスライスを列挙し、その Phase D の前に自分の Phase B を始めない。revision 3 の時点で当たるのは PR #260（S4-3c-5）の `ContentAcquireLauncher.cs`・`ContentUnitAcquireStep.cs` で、S5-b に掛かる。これを固定の一覧にしない。
  - 引き渡さないもの: なし。

## 1. 問いと、終わった時に在る物

**問い:** 上位の program の後半の問い「Play ボタンだけで、説明可能な Editor Play を始められるか」を、SampleGame の作者ではなく **OSM の利用者** に対して閉じられるか。

S4 までで、要求時の解決・取得・pin・cache・上書き・単位の機構は動いた。ただし利用者に届く形が 3 つ欠けている。S5 はこの 3 つを埋める段である。

| | 欠け | 終わった時に在る物 |
|---|---|---|
| G1 | **言う事が正しくない所がある。** record は上書きの identity だけを照合し、install が失敗しても `matched` になりうる。Play に入らなかった押下の record が閉じず、後の無関係な Error で書き換わりうる | record と読み口は、確かめた事だけを「一致」と言う。確かめていない事は「未確認」と言う |
| G2 | **読む場所と操作する場所が散っている。** 由来は Console の 1 行・`Play Entry` の窓・`Delivery` の窓・record に分かれ、GameView の中には無い。cache の `Trim`・`Clear`・`Verify`、pin の書き込み、供給が無い時の Build は、手で JSON を書くか menu を探す。menu の root は `OneStarMaker/` と `Tools/OSM/` に割れ、宣言ごとの固定 menu が 17 個ある | 状態の読み口が 1 つあり、窓と GameView が同じ読み口を表示する。明示の操作は同じ場所から呼べる。拒む時は理由と次の操作を言う |
| G3 | **入口が SampleGame の実装である。** 機構の 33 file・約 8,080 行が `SampleGame/DependOnAll/Editor/Build/` にあり、OSM を自分の game に入れる人は入口を持てない。SampleGame は Framework の `InternalsVisibleTo` で build の入力を組んでいる | 入口は Framework にあり、host は登録を 1 つ渡す。SampleGame はその呼び手の 1 つで、Framework の `InternalsVisibleTo` を使わない |

G1 と G2 で閉じるのは、上位の program の問いのうち **Editor Play の部分**（Play ボタンから入り、正しく言い、同じ場所で読み操作できる）である。上位の S5 の行の完了には、ほかに手動と自動の checkout が同じ policy で動く事と、SampleGame の streaming の case の接続が要る。対応は §5 の「上位の S5 の行の完了」に書く。G3 は owner の決定（入口は Framework）の実現で、OSM の目標（境界・寿命・依存の契約を実装と文書で公開する）に当たる。

## 2. 現況（base `86dd4cb`。自分で測った物）

### 2.1 機構と host の結び付きは 40 行

`SampleGame/DependOnAll/Editor/Build/` は 42 file・9,572 行。host の知識の 9 file（`SampleGame*` の 7 file、`SeasonSceneTagPolicy`、`Bs4FixtureComposer`）を除く機構の 33 file が host の型を呼ぶ行を grep で数えた。**12 file・40 行**で、残りの 21 file は host の型を 1 つも呼ばない。

| host から要る物 | 呼ぶ形（今の code） | 呼ぶ file |
|---|---|---|
| 宣言の一覧・既定・名前からの検索・宣言ごとの初回 Scene | `SampleGameBuildPurposes.All`・`SpringFull`・`Find(name)`・`FirstSceneOf`（関数として渡している） | `PlayEntrySettings`、`PlayEntryWindow`、`PlayEntryInterceptor`、`ContentAcquireLauncher`、`ContentRetentionHost`、`PlayAsLauncher`、`VerifyPlayLauncher` |
| SceneResourceMap の path | `SampleGameBootstrapContentComposer.SceneResourceMapPath` | `PlayEntryInterceptor`、`VerifyPlayLauncher` |
| 常に載る UI の Scene の path | 同 `UiCommonPath`。値は `Assets/OneStarMaker/Scenes/UISystem/UIScene.unity`（**Framework の asset**） | `PlayEntryDecision`、`VerifyPlayLauncher` |
| 上書きの build の port と content set の名前 | `SampleGameContentBuild.OverlayPorts(...)`・`OverlayContentSetOf`・`PlayerOverlayContentSetOf` | `PlayEntryInterceptor`、`PlayerOverlayLaunch` |
| 目的 build の関数と、batch の結果の file の形 | `SampleGameContentBuild.BuildResult(declaration, mode)`、`SampleGameContentBatch.SuccessFile`・`ExitSuccess` | `VerifyPlayLauncher`（14 行。最も多い） |
| Player の成果物の root と開始 Scene | `SampleGamePlayerBuildCoordinator.ArtifactsRootOf`・`PlayableStartScene` | `PlayerOverlayLaunch`、`PlayerInputFiles`、`PlayerOverlayStartupObserver` |
| 環境変数の接頭辞 | `PurposeLaunchSettings.EnvironmentPrefix = "SAMPLEGAME_"`（Runtime 側の `AppInitializer` と二重の定義） | `PurposeLaunchSettings` ほか |

呼び方はどれも「値を読む」「関数を 1 つ呼ぶ」で、機構が host の型を継承したり状態を共有したりする所は無い。

**型の名前に現れない host の知識（revision 4 で足した。外部計画レビュー P1-1）。** 上の表は型の名前の grep なので、path・文字列・値・policy の依存を落とす。base で読んで見つけた物:

| host の知識 | 今の置き場 | 二重の定義 |
|---|---|---|
| app の config の path `Assets/SampleGame/Config/app-config.json` | `PurposeLaunchSettings.AppConfigPath`。`PlayEntryInterceptor.CollectFacts` が読む | Runtime の `AppInitializer.GetConfigFilePath()` と一致する必要がある |
| 環境変数の接頭辞 `SAMPLEGAME_` | `PurposeLaunchSettings.EnvironmentPrefix`（型の名前ではなく値で使われる） | `AppInitializer.GetEnvironmentVariablePrefix()`。protected なので Editor から引けず、コメントで同じ値と言っているだけ |
| 表現の policy（主値 `Full` を Variant の空へ、`Whitebox` をそのまま） | `PurposeLaunchSettings.SceneVariantOf`。コメント自体が SampleGame の決まりと言う | — |
| 成果物の root `artifacts/bs2b` | `SampleGameContentBuild.ArtifactsRoot` と、`VerifyPlayLauncher` の Produce の中の再計算（型を呼ばずに同じ path を組む） | 2 か所 |
| batch の起動 | `SampleGameContentBatch`・`SampleGameUnitReleaseBatch`・`PlayerOverlayLaunch` | — |

`SessionState` の key は `OSM.PlayEntry.*`・`OSM.ContentAcquire.*`・`OSM.ContentRetention.*`・`OSM.ContentDelivery.*` で、host の名前を含まない。全ての棚卸しは S5-b の A1 が行う（§5 の S5-b の gate）。

加えて、宣言の名前を compile 時に持つ固定の `[MenuItem]` が `Play As` 6 個、`Verify Play` 6 個、`Content/Build` 5 個ある。

### 2.2 bootstrap の合成とゲームの値

S5-d1 で Selection と Materialization の内部参照を使っていた経路を公開 API に移した。

- `SceneResourceBuildPreparation` が UICommon の Scene と SceneResourceMap を選択結果に加える。両 asset の path、論理 key、表現、出所は host が渡す。DirectoryBootstrapKeys は SampleGame.DependOnAll にあり、Runtime とゲーム側の登録で共有する。
- smoke 用 prefab の生成と回収を host が持ち、Framework は検証用の一件を厳格な準備でのみ受ける。
- SampleGameUnitReleaseBatch は `SceneResourceUnitLayout.CountCommonDefinitionAssets` から common 所有の件数を得る。

### 2.3 置き場の事実

- 機構が使う Framework の型は 2 系統の assembly にある。`OneStarMaker.Editor`（`PlaySnapshot`・`ContentOverlay`。参照は `OneStarMaker.Runtime` と Addressables だけ）と、`OneStarMaker.Build.Selection`・`Materialization`・`Content`。両方を参照する Framework の Editor の assembly は今は無い。入口は既存の OneStarMaker.Editor に置く（§7 の決定）。追加参照の確認は §5 の d2 に割り当てる。
- 前例: S4-4b-7 は単位の build・publish を Framework の Editor の公開の入口 `ContentUnitRelease.Run(request, originRoot)` に置いた。
- 機構を参照する test は `SampleGame/Tests/Editor/Build/` にある。S5-c2 完了後の再調査は §5 の d2 の設計入力を参照。
- 起動の `content:*` の key は、受け手（Runtime の `AbstractApplicationInitializer`）が Framework、送り手（`ContentDeliveryPlayBridge`・`PurposeLaunchSettings`）が SampleGame にあり、文字列が複写されている。

## 3. BuildSystem の単独の入口（X6）との関係

**S5 は X6 を前提にしない。** revision 2 と PR #261 のレビューは「SampleGame の無い host が経路 Built で Play するには X6 が要る」としたが、§2.2 のとおり誤りだった。

- §2.2 の三経路は SceneResourceMap を使う host のために S5-d1 で実装した。
- 延期していた時の X6 の計画（`BUILDSYSTEM_STANDALONE_ENTRY.md` の再開前の版の §1 の対象外）は、「SampleGame の合成を新しい入口へ移すこと」「`InternalsVisibleTo` の削除」「欠けを許す materialize の一般の入口」を対象外にしている。X6 を再開しても、S5 が要る事は X6 の中に無い。
- X6 の利用者は SceneResourceMap を持たない人（U-B）で、S5 の利用者は OSM の起動の規約に乗る host（U-C）。別の利用者である。

S5 が BuildSystem の側へ残す物は 2 つ。(1) `Materialization` と `Selection` の `InternalsVisibleTo` から `SampleGame.DependOnAll.Editor` が消える（S5-d の gate）。X6 の計画が数えた internal なコンストラクタの呼び出し元 35 箇所のうち、SampleGame の production の分が無くなる。(2) X7 の出力先の一般化は分離し、d2 は許可済みの root 配下で別の値を使う。target の固定は S4-5 が持つ。

X6 の延期の理由「新しい public を使う物が無い」は S5 では解けない。X6 の再開は S5 と独立に owner が決める。

## 4. 進め方: 継ぎ目を作ってから移す

公開の契約を紙の上で先に決めない。順序は次のとおり。

1. **正しく言う（S5-a）。** 今の file のまま record の照合と寿命を直す。小さく、他に依らない。
2. **SampleGame の中で継ぎ目を作る（S5-b）。** host の登録の型を 1 つ置き、§2.1 の 40 行をその登録から引く形に置き換える。機構の 33 file は host の型を呼ばなくなるが、まだ SampleGame の assembly にある。公開面は増えない。既存の test は変えずに通る（挙動を変えない事の証拠が、今の約 16,000 行の test でそのまま取れる）。
3. **読み口・表示・明示の操作（S5-c1、S5-c2）。** 継ぎ目の上で S5-c1 が読み口と表示を作り、S5-c2 が cache の操作を整える。S5-c2 の Phase D で G1・G2 と上位 program の Editor Play の部分が揃う（§5）。
4. **移して公開する（S5-d）。** 動いている継ぎ目と読み口を Framework へ移し、host が触る型だけを public にする。SampleGame を参照しない fixture の host で確かめる。

この順にした理由:

- **公開面を、動いている形から決められる。** 継ぎ目（登録の型）と読み口は、S5-d の前に SampleGame で使われている。S5-d が凍結する public は、使われた形の写しである。先に契約を決める順（revision 2）では、`high` の A1 が、まだ無い登録の型と読み口の欄を同時に紙で決める。
- **S5-b と S5-d で別々の境界を確認する。** S5-b は SampleGame 内で host の値を差し替え、Runtime のログ定数を Editor に渡す範囲と reload 後の監視先を確認する。S5-d は assembly の配置、`[InitializeOnLoad]` の初期化が届く範囲（§4.1）、公開契約と一時的な内部参照の撤去を確認する。
- **途中で止めても残る。** S5-c2 までで上位の program の問いのうち Editor Play の部分（§1）は閉じる。S5-d の前から、S5-a〜S5-c2 の成果は使える。
- 費用: 機構の file を 2 回触る（継ぎ目で 12 file、移設で 33 file）。2 回目は主に移動なので受け入れる。

### 4.1 S5 の不変条件（revision 4 で足した。外部計画レビュー P1-2）

今の入口は `[InitializeOnLoad]` で常に動く。`PlayEntryInterceptor` は static constructor で mode の変化・update・log を購読し、`ContentAcquireLauncher` も `[InitializeOnLoad]`、`ContentRetentionHost` は Editor の起動の後の合間の回収を `delayCall` で登録する。SampleGame の assembly にある今は SampleGame の project でしか発火しないが、Framework に置くと **Framework を入れただけの全ての project** で発火する。上位の program §4.4 は Editor adapter を任意の部品とし、SampleGame の無い素の project の最小の public 利用経路を求める。よって各スライスの A1 は次を自分の範囲の不変条件として採る。

入口から見た host の状態を 4 つに分ける。どう知るか（登録と採用の意思の表し方）と、初期化の順をどう保証するかは A1 が設計する。中間の状態を外から観測できない設計（例: 採用の宣言と登録を同じ時点で有効にする）でもよい。

| 状態 | 新しい操作（Play の介入、取得、回収）への振る舞い |
|---|---|
| 未採用（host が OSM の入口を採っていない） | 介入しない。Play ボタンは Unity の既定の Play になり、取得と回収は始まらない |
| 採用済みで、まだ使えない（domain reload の直後、compile 中、登録の初期化の前など） | 素通しにしない。新しい操作を待たせるか、理由を言って拒む。候補の検査と明示の directory-only の保護（上位の program §4.3）を経ずに Play を始めない |
| 採用済みで、登録が不正（宣言が空・重複、path が無い、値の組が矛盾する） | 理由を言って拒む。誤った設定のまま操作を続けない |
| 使える | 今の入口と同じ |

- **I1 未採用だけを素通しにする。** 素通しは「host が入口を採っていない」時だけである。採用済みの host では、初期化の順で同じ設定の Play の意味が変わってはならない。callback が登録より先に動いた時に Unity の既定の Play へ落ちる実装は I1 を破る。
- **I2 採用済みの未準備と不正を、未採用と混ぜない。** どちらも新しい操作を始めず、理由を言う（未準備は待たせてもよい）。
- **I3 既に受理した操作の後始末は、新しい操作の拒否と別である。** 既に受理した transaction の取消、record の閉じ、lease の解放、reload をまたぐ観測は、上の状態に依らず今の寿命の契約のまま行う。今の `PlayEntryInterceptor` は、ExitingEditMode から BeforeSceneLoad の間の reload をまたいで log と record を観測し、`beforeAssemblyReload` で transaction を閉じ、起動と reload の後に `CloseInterruptedWait` で取得の待ちを閉じる。上の状態の判定を、これらの callback に一律の guard として掛けない。
- **I4 寿命は Domain Reload の有無で変わらない。** 登録・購読・回収の予約は、Domain Reload が有効でも無効でも、二重にならず、取りこぼさない。購読は状態に依らず張ってよい（起動の失敗を取りこぼさないため）。

I1〜I4 の確かめ方: S5-b は継ぎ目に状態を読む口を置き、未採用・採用済みで未準備・不正・使えるの 4 つを EditMode の test で確かめる（SampleGame は常に採用済みなので、実 Editor の対照は要らない）。S5-d は最小の fixture で、未採用から使えるへの対照を実 Editor で 1 回取る。I3・I4 の証拠（Domain Reload の有無、reload をまたぐ後始末）は、各 A1 が既存の実機の case の流用を含めて割り当てる。4 経路と Domain Reload の有無の全ての組の実 Play や、追加の全回帰は置かない。

採らなかった案: (A) 9,572 行を全部移す（宣言・季節の tag・Player の build の coordinator は host の知識）。(B) 公開の契約を先に決めてから移す（上の理由）。(C) SampleGame に残して文書で補う（owner の決定に反する）。(D) 読み口と表示を移設の後に Framework で直接書く（公開面を 2 回凍結することになる。owner が入口の移設を先に欲しい時は S5-b の直後に S5-d を置けるが、その時は S5-c が public の読み口を足す revision を伴う）。

## 5. スライス列

順序: S5-a → S5-b → S5-c（S5-c1 → S5-c2。2026-12-17 に S5-c1 の A1 が分けた。理由は S5-c1 の HANDOFF §2 のスライス分割の判断）→ S5-d。S5-e は独立で、いつでも。HANDOFF 名は着手の時に決める（下は候補）。名前を `S5-1` からにしないのは、上位の program に「S5-0」（完了）と「S5-1（owner の仮の置き場）」が既にあるため。

| 順 | スライス | 答える問い | risk | 開始の条件 | gate（次へ進む最低条件） |
|---|---|---|---|---|---|
| S5-a | record が確かめた事だけを言う（`PLAY_RECORD_TRUTH`、完了、2026-12-16、Phase D、PR #298。照合は identity・base の revision・正規化した path の 3 つと install の後の要求時解決の行で `matched`、一致の後に起動が失敗すれば `unconfirmed`、`mismatch` は同じ Play で消えない。入場の前の Error は保留し、入らなかった押下は `NotEntered` で閉じる（素通り・reload の後の引き取りを含む）。reload と tick の収集の失敗の `Blocked` は押下の facts を持つ。判定 C は誤った実装の patch 20 本を全て名指しの test が検出し、実 Editor の R1・R2 で GO。全回帰ゲートは `d30b9a14` で通過（4269 件、failed 0、inconclusive 0。XML の完成の後の既知の終了 stall を見張りが止めた）。結論は [35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「record の突き合わせ」と「reload で途切れた Play の待ちと押下」。B 適応で `ContentDeliveryPlayBridge` の 1 回の ledger に世代を足した。後続は §8 の S5-a の項） | record は、確かめていない事を「一致」と言わず、Play に入らなかった押下を正しく閉じるか（G1） | normal | 採用の後すぐ | 照合が base の revision と上書きの正規化した path を見る。install の失敗で `matched` にならない。一度の mismatch を同じ Play の中で消さない。`Planned` のまま Play に入らなかった record が、後の Error で `StartupFailed` に書き換わらない（reload で途切れた押下を含む）。誤った実装の patch（照合を identity だけに戻す、閉じを外す）を名指しの test が検出する。コメントの「3 key」を直す |
| S5-b | host の継ぎ目（`PLAY_ENTRY_HOST_SEAM`、完了、2026-12-17、Phase D、PR #301。機構はゲームの型を参照せず、1 つの登録（`PlayEntryHost`）から宣言・接頭辞・path・成果物の root・取得元・build と上書きの関数・Player の配置を引く。登録は `Unadopted`・`NotReady`・`Invalid`・`Ready` の 4 つで、新しい操作の入口だけが状態を見て、受理した操作の回収は見ない。押下は宣言・解決した内容・経路を固定して途中の変化を理由つきで止め、Verify と受け取りは 1 回の ledger の同じ世代に宣言と経路を持つ。Player の観測先は `SessionState` に 1 つで、別の記録先の起動を拒む。`Play As`・`Verify Play` の 12 個の menu は窓の選択と Verify に置き換えた。判定 C は別の値の登録で製品の口を通す test と構造検査を含む限定 run と実 Editor の R1・R2・`-CheckHostEntry` で GO、証拠の監査は PASS。全回帰ゲートは `1c4cfdaf` で通過（4423 件、failed 0、inconclusive 0、自然終了）。結論は [35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「Play の入口の host 登録」。B 適応で Runtime のログ定数を `OneStarMaker.Editor` の一時の friend の転送で渡した（S5-d で撤去）。後続は §8 の S5-b の項） | 機構が host の型を 1 つも呼ばず、登録 1 つから全てを引いて、今の挙動が変わらないか（G3 の前半） | high（Runtime と Editor のログ定数共有、reload 後の監視先） | S5-a の Phase D と、PR #260 の Phase D | A1 で、型だけでなく host の値・policy・config の読み書き・成果物の root・永続化の key・batch の起動を棚卸しし（§2.1 の 2 つの表が起点）、登録に置く物と Framework の規約に置く物に分ける。機構の全 file（S5-b の固定 base では 36 本と実装で追加する分）が host の型の名前を含まない事を機械の検査にする（必要条件で、host 非依存の証拠の全部ではない。棚卸しの各行の行き先が証拠の残り）。I1〜I4（§4.1）を状態を読む口と EditMode の test で確かめる（未採用・採用済みで未準備・不正・使えるの 4 つ）。**挙動を変えない部分**（継ぎ目への置き換え）は既存の test を変えずに通す（変える test は A1 が理由と一緒に列挙する）。**挙動を変える部分**（下の menu の吸収）は、その部分だけの差分と test で正しさを示し、「既存の test が無変更で通る」を証拠に使わない。bootstrap の合成を「規約の部分」と「host の値（map の path）」に分ける。batch の結果の file の形・環境変数の接頭辞・起動の key の定義を 1 か所にする。宣言ごとの固定 menu のうち `Play As`・`Verify Play` の 12 個を入口の選択へ吸収する（上位の program §4.3）。`Content/Build <宣言>` は host の menu として残す。`PlayerOverlayLaunch` の `SpringFull` の固定を登録の値にする |
| S5-c1 | 状態の読み口・表示・拒む時の次の操作（`PLAY_STATE_VIEWS`、A1 で S5-c から分けた。2026-12-17） | 経路・宣言・content の版・取得の出所・pin・選んだ base・cache の設定を 1 つの読み口が policy と record を分けて返し、窓と GameView が同じ物を表示し、確かめていない事を確かめた値として見せず、拒む全ての理由が次の操作を言うか（G2 のうち cache の明示の操作を除く部分） | normal | S5-b の Phase D | 元の S5-c の行の gate のうち、読み口の全ての欄が少なくとも 1 つの表示に出る事の機械の確認、policy と record の区別、GameView の中で版を読める事、進捗・失敗・未確認を正常の値や 0 として表示しない事、拒む全ての理由に次の操作の文がある事、互換な候補が無い時だけ Build を 1 回促す事（D3・D7・M-04。挙動を変える部分の差分と test）、menu の root を 1 つにする事。実装と判定は PR #307 に記録。製品契約は [Architecture §35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md#play-の状態を読む) |
| S5-c2 | cache の観測と明示の操作（候補 `CACHE_EXPLICIT_OPERATIONS`、A1 で S5-c から分けた） | cache の中身を取得の途中でも観測でき、`Trim`・`Clear`・`Verify`・`Evict`・予算・根の解除を表示から既存の lease・policy・実行前の再確認を経由して呼べ、操作の結果と観測の結果を分けて返し表示するか（G2 の残り） | A1 が決める（Framework の `ContentCacheStore` の API と lock の契約を変えるなら `high` を検討する） | S5-c1 の Phase D | 元の S5-c の行の gate のうち、cache の `Trim`・`Clear`・`Verify` と `Evict`・予算・根の解除を表示から呼べる事（CONTENT_CACHE_STRATEGY §9.3）、表示が直接 store を消さない事、**操作の結果**（entry ごとの消した・`DeferredBusy`・守った・判定できなかった・失敗した）と**観測の結果**（読みが `Busy` で取れなかった）を分けて返し分けて表示する事、取得の途中でも観測でき `Busy` を許す事、観測値は削除の許可ではない事、回収と隔離を 1 件ごとに log の 1 行に出す事。S5-c1 の A1 の調査で分かった Framework の欠け（観測の `Busy` が例外、`Protected` が一度も出ない、`CapacityHolders` に公開の読みが無い、`Trim` が API に無い、entry の使用中の印が無い、entry ごとの log が無い、`Evict` が lock を全区間握る、戦略の文書 §2.4 (3) の「待たずに Busy」は今の 10 秒の待ちと食い違う）を A1 の入力にする。読み口の cache の欄（S5-c1 は設定と保持の宣言の結果だけ）を広げる |
| S5-d | Framework への移設と公開面（S5-d1・d2 完了。下の分割表） | 入口が Framework にあり、SampleGame を参照しない host が登録 1 つで Play に入れ、SampleGame の挙動が変わらないか（G3） | high | S5-c2 の Phase D | SampleGame を参照しない fixture の host（宣言 1 つ、Scene 2 つ、SceneResourceMap）が、public の型だけで登録し、出口（§7 D-1）の経路で Play に入り、同じ読み口で由来を読む。fixture は SampleGame と**違う値**を使う: config の path、環境変数の接頭辞、宣言と Scene の名前、表現の policy、S5-d が host に渡させると決めた成果物の root。SampleGame の値を複製しただけの fixture は一般化の誤りを検出しないので、gate を満たさない。**public だけで組める事**: fixture の host は SampleGame を参照せず、Framework の `InternalsVisibleTo` を production でも test assembly でも使わない。この条件で Built + local edits（通常の base と単位の base のうち、S5-d が公開すると決めた物）が、public の登録だけで上書きの接続と計画まで到達する事を test で確かめる。実 Play は D-1 のとおり Source と Built に限り、4 経路に広げない。Built + open scenes は既存の実証と非退行、必要なら fixture の側の接続の test でよい。local edits が SampleGame 専用のまま残るなら、G3 の「OSM の利用者の入口」を縮めるので、owner の別の裁定を要する。未採用から使えるへの対照（§4.1）を実 Editor で 1 回取る。`Materialization` と `Selection` の `InternalsVisibleTo` から `SampleGame.DependOnAll.Editor` が消え、contract-audit が戻りを検出する。S5-b でログ定数を共有するために置く `OneStarMaker.Editor` の `InternalsVisibleTo("SampleGame.DependOnAll.Editor")` と一時転送型も撤去し、移設した機構が Runtime の定数を直接参照できることを確認する。SampleGame の 4 経路と streaming の case が非退行。public にするのは host が触る型（登録、読み口、record の読み、取得・pin・cache の明示の操作の呼び手）だけで、機構は internal のまま移す。asmdef の配置は §7、X7 は §3 のとおり。test の置き場は d2 の A1 で決める |
| S5-e（完了、[PR #401](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/401)） | commit と Content の版の対応、pin を書く道具、hook の例（[tools/ContentPin](../../tools/ContentPin/README.md)） | Git の版を切り替えたら、合う Content が手作業なしで揃うか。VCS を使う人と使わない人が同じ policy で動き、core が VCS を知らないままか（U7、D8） | normal | いつでも（C# の入口の置き場に依らない。依頼の file と pin の file の形と `tools/content-acquire-request.ps1` だけに依る）。Editor を閉じた batch の入口が S5-b・S5-d の API の形に依るなら、並行してよいかを A1 で確かめ直す | **版の対応（2026-12-31 に S5-e の A1 で範囲に足した。revision の名前は commit から計算できないため）:** CI が、publish の後に commit と revision の対応を取得元の root に書く。合う版が不明な時は、前の版や head で黙って Play に入らない。pin の file を、他の entry を失わずに書く道具。未知の key の扱いを決める。pin を書いてから依頼を書く順を道具が守る。Editor を閉じたまま取得を済ませる batch の入口。hook から呼ぶ例 1 本（どの VCS かは §7 D-2）。Runtime と Framework の core が VCS を参照しない事を contract-audit の検査にする。**手動と自動が同じ policy である事:** hook と batch の取得が、手動の取得（Play の入口と `tools/content-acquire-request.ps1`）と同じ取得と選択の契約を通る事を、接続の証拠（同じ入口を呼ぶ）と代表の対照（同じ pin と依頼から、手動と hook・batch が同じ base を選ぶ）で示す。具体は A1 |

### S5-d の分割（2026-12-29、A3 統合案）

§5 の S5-d 行を **d1 → d2** で満たす。G3 と D-1 の出口は d2 の Phase D。どちらも high。S5-e の独立性は変えない。

| 順 | 問いと出口 | 前提 |
|---|---|---|
| S5-d1（完了、[PR #379](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/379)） | 公開の準備で通常・単位・手元編集・smoke の入力を組み、Selection と Materialization の製品用 SampleGame friend を両方撤去した。ソースは検査10、実属性と準備経路は描画ありの限定 EditMode で確認（122件通過）。契約は [Architecture 18章](../../unity/Assets/Docs/Architecture/18-asset-description.md) | S5-c2 完了 |
| S5-d2（Play の登録・移設と公開、完了、[PR #383](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/383)、Phase D） | `OneStarMaker.Editor.Play` に移設し、ゲームの公開登録、状態・起動記録の読み口、取得・取消・pin・cache の明示操作を公開した。SampleGame の一時 friend と転送型を撤去し、再導入を契約検査で検出する。非 SampleGame fixture の Source／Built、公開登録からの local edits 計画、SampleGame の非退行を確認。判定 C は GO、証拠の監査は PASS。利用方法は [§35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md#play-の入口の-host-登録) | d1 の Phase D と、対象 file に重なる作業の Phase D |

**分ける根拠。** 0540d3da の調査で §2.2 を訂正する。二つの起動資源を要求する仕組みは共通だが、DirectoryBootstrapKeys は SampleGame/DependOnAll 側で、logical key も samplegame: から始まる。ゲームの値と Runtime の読取を揃え、機構だけを共通化する。さらに BS4 の一時 prefab と単位配信の定義 asset 数の集計も内部参照を使う。ここを公開の入力と集計で閉じる検査は、reload 後の購読・実 Play の検査と独立に成立する。d1 が API を外へ出す範囲はこの準備に限る。

**d2 の設計入力（d1 の実装範囲外）。** 2026-12-29、owner が §7 の配置を既存 OneStarMaker.Editor に決めた。Build.Selection / Materialization / Content と Foundation への参照を加える案。Runtime の既存 friend でログを読める。d2 A1 で d1 後の依存図を再照合し、次を閉じる。

1. PlayHostBoundaryTests の機構 53 本（d1 前）のうちトップレベル型名 148 個の単語検索で SampleGame/Tests/Editor/Build の 71 本中 48 本が一致した（コメントを含む候補。menu 文字列、partial、ツール内の完全名は別に調べる）。PlayHostAccess の partial は assembly を跨げない。採用を assembly 属性一つで宣言して同期に provider を解決する案を第一候補とする。宣言ゼロだけ未採用、複数・壊れ・構築失敗は Invalid、再入は NotReady。属性発見の失敗をゼロと混ぜない。新規操作だけに適用し、受理済みの ledger・観測・lease の回収を止めない。未採用の窓からの保存も調べる。
2. 登録に Editor Play と無関係の Player build の mutation 情報を必須にしない案を検証する。SampleGamePlayerBuildCoordinator が使う指紋・mutation、batch が使う終了コード・結果 file・取得元の読みは、製品側に内部参照を戻さず解く。状態・record は読み取り専用、取得・pin・cache は窓と同じ再確認を経る口とし、内部 transaction や store を公開しない。通常と単位の両 base の上書き計画を維持する。X7 全般は分離し、fixture は既に許される artifacts/bs2b 配下の別 root で通す。出力制限の緩和を前提にしない。
3. Harness の隔離 checkout で SampleGame を含めない fixture と SampleGame の対照を別に取る。fixture の未採用時に Unity 既定の Play と書込なし、採用時に Source / Built の実入場・由来を別の値で確認し、public だけの local edits は二種の base で計画まで。SampleGame は 4 経路と streaming を残す。s5a-play-record の R1/R2 と CheckHostEntry は既存 host の証拠であり、fixture の代用にしない。d2 A1 で固定 base の再調査・独立 A2・操作経路の確認を行う。
4. §8 の R4-1 は d2 の公開操作と窓で確認を共有する際に採る。CacheWindowTests の現行テストは callback 内で B にして戻った後に A を保存する。callback 内で A→B→A に戻る場合は値比較だけでは防げない。R4-3・R2-1・R2-2 は表示上の区別で、今回の権限撤去にも移設にも要らない。配信窓の表示改善まで保留し、§8 に残す。公開結果型が元情報を失う設計なら d2 の公開前に再評価する。

**上位の S5 の行の完了（revision 4 で足した。外部計画レビュー P2-1）。** S5-c2 の Phase D で G1・G2 が揃う。S5-c1 は読み口と表示を完了し、G2 の cache 操作は S5-c2 が持つ。上位の S5 の行の gate と §4.3 の必須条件を、次のスライスで満たす。上位の S5 の行の完了は、全部が揃った時に判定する。

| 上位の program の条件 | 満たすスライス |
|---|---|
| GameView からも観測できる。観測は policy と record を分けて表示する（§8 S5 の行、§4.3） | S5-c1 |
| 利用者の明示設定を壊さない。通知は 3 段（§4.3） | S5-a・S5-b（今の入口の挙動を保つ。既存の非退行の証拠を使う）、S5-c（拒む理由と次の操作） |
| 手動の checkout と自動の checkout が同じ policy（§8 S5 の行） | S5-e |
| SampleGame の streaming の case を最後に接続し、共通の core を書き換えずに済む（§8 S5 の行） | S5-d（SampleGame の 4 経路と streaming の case の非退行） |
| Workset の checkout（§8 S5 の行の目的語） | §7 D-2。採るなら、上位の program を pointer にする PR で、Workset の要求を変えた事を明記する |

**README。** `README.md`「試す」の書き直しは、S5-c と S5-d の Phase D の harvest で行う（表示と menu が変わった時に、その手順が変わるため）。スライスにしない。別の機械で clone した人が止まる所（PowerShell 7、Unity の既定の path、path の予算、新しい checkout で書き換わる URP の asset）は入口の問題ではないので、この program の gate にしない。owner が新しい PC で止まった所を記録すれば、それを README の入力にする。

**スライスに入れない入力。** 付録の「片付け」は上位の program に残す。上位の S5 の行をこの文書への pointer に置き換える時、片付けの項を消さず、移す先（上位の program の残る節）と拾う条件を一緒に書く。移す先は pointer にする PR で owner が承認する。

## 6. 対象外

Android・iOS の Player と target の固定（S4-5）、検証済み content の CI の publish（U9）、X6（§3）、Workset と SVN の実装（§7 D-2）、Player の中の観測、Play の前の検査を軽くする事（owner の裁定を経る別の話）、別の機械での onboarding（§5 の README の段落）。

## 7. owner の判断

2026-12-12、owner が下の 3 つを推奨どおりに決めた（外部計画レビュー 2 巡目も同じ推奨を支持した）。2026-12-29 に owner が Play の入口を既存の OneStarMaker.Editor に置くと決めた（§5 の d2）。local edits を SampleGame 専用に残す場合は owner の別裁定が要る。現案は通常・単位の両 base で公開の登録から計画までを保証する。

| ID | 判断 | 決定（2026-12-12） | 選ばなかった時に変わったこと |
|---|---|---|---|
| D-1 | S5-d の出口で何を保証するか | fixture の host が、実 Editor の Play で経路 Source と Built に入り由来を読める事。Built + local edits は、fixture の host が public の登録だけで（SampleGame も `InternalsVisibleTo` も使わずに）上書きの接続と計画まで到達する事を test で示す。Built + open scenes は既存の実証と SampleGame の非退行で示す（機構は同じ code なので、fixture での実 Play を 4 経路に広げない） | 4 経路とも fixture の実 Play を求めるなら、fixture に上書きの build と編集の手順が要り、S5-d の検証が約 2 倍になる。出口を置かないなら、「入口は Framework」が SampleGame でしか確かめられない |
| D-2 | 上位の program の S5 の行の目的語「Workset checkout」をどうするか | Workset と SVN は S5 で作らない（code に無い。D8 のとおり VCS は任意の adapter で、手動の checkout と同じ policy で済む）。hook の例は、この repo で test できる git で 1 本作る | SVN の例を求めるなら、S5-e に SVN の環境と、何を checkout の単位にするかの定義が要る |
| D-3 | この文書の期限 | 2027-02-28。計画の期限で、実装の納期ではない。上位の program の期限（2026-12-31）は、S5 をこの文書へ分けた残り（S4 の未完の行）で判断する | — |

**D-2 と元アセットの取得（2026-12-29。3 本目までは 2026-12-30 に完了、[PR #384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384)、[PR #386](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/386)、[PR #389](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/389)）。** 職種と設定で元アセットだけを取る [SourceAssets](../../tools/SourceAssets/README.md) は、Git・SVN の作業コピーを作る独立の外部ツールである。職種とパスの対応は制作チームの設定に置く。Play の Workset、配布 Content の pin、hook、batch を入力にも完了条件にもしない。S5-e が受け持つ配布物の取得依頼と手動・自動の同一性は §5 のまま残り、このツールの完成を S5-e の完了には数えない。このツールは分けて作る（取得の仕組み、何を取るかの定義、`update`、堅牢化）。`update` までの 3 本が完了し、OSM のフォルダ構成のプロジェクトで、職種と場所を選んで必要な素材を取得し、定義に足された物を、手元の編集を残したまま今の作業コピーへ入れられる。堅牢化は、確実に起きる 6 件（`Keys`・`Values` などの名前、足す物が無い `update` の表示、submodule の表示、`svn:externals` の注釈、SVN のエラー文の文字化け、読む権限の無いパスの名指し）だけを、owner の判断で前倒しして直した（2026-12-30）。残りは、実際に使った後に起きた物だけを作る（順序は owner が 2026-12-30 に決めた）。入力は [README の「後続」](../../tools/SourceAssets/README.md#後続) に在る。

担当が決めた事（異議があればその項目だけ指してほしい）:

- この文書を S5 の program として上位の program から分ける。採用の後に上位の S5 の行を pointer にする。
- 順序は「継ぎ目 → 読み口と表示 → 移設」（§4）。
- X6 を S5 の前提にしない（§3）。
- 公開面は host が触る型だけにし、機構は internal のまま移す。取得・pin・cache の明示の操作の呼び手は公開面に入れる（機構の側の file は host の型を呼ばないので、host の知識を持ち込まずに出せる。入れないと host ごとに同じ規則を書き直す）。
- 表示は見た目・文言・配置を受け入れ条件にしない。
- README と onboarding はスライスにしない。

## 8. 未確認

S5-c1 では、Play Entry・MainToolbar・GameView の表示、型付きの拒否と次の操作、Build の回復、壊れた Player 観測先の回復、メニューの統一を確認した。表示は現在の cache 設定と記録済みの保持の結果までを読む。S5-c2（[PR #368](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368)）では、使用中の取得や lease を保ちながら cache を観測し、明示操作を実行して項目ごとの結果を確認する経路を閉じた。Source Play 中の実描画と、閉窓・再オープン・reload 後に旧結果を届けない経路を確認した。G1・G2 の成果を S5-d の Framework への移設・公開面に引き継ぐ。

S5-c2 からの 4 件の扱いは §5 の分割案に記載。R4-1 を d2 に割り当て、表示の 3 件は保留。

- S5-d の追加テスト候補（R4-1）。確認の callback 内で cache 設定を A→B→A と保存し、古い確認を承認しても store 呼出が 0 回で、根の記録の bytes が同じまま、操作を始めなかった旨が出ることを確かめる。
- 配信窓の表示（R4-3）。receipt の再読失敗の理由と、読めた receipt が列挙時から変わった場合を区別する。
- 配信窓の表示（R2-1）。確認済みの予約保持者が一覧で重複して見える場合の表示を整理する。
- 配信窓の表示（R2-2）。列挙後に消えた entry の見送り理由を、同じ場所に別の実体が入った場合と区別する。

- §2.1 の 40 行は型の名前の grep で数えた。compile して確かめていない。`using static`、反射、文字列による参照は拾えない。型の名前に現れない host の知識の表は、レビューが挙げた所と、その周りを読んで見つけた所で、全件の棚卸しではない（S5-b の A1）。
- S5-d1 で SampleGame の両 overlay の準備と計画への引数を確認した。d2 では SampleGame を参照しない fixture の登録から、公開 API だけで通常・単位の両 base の上書き計画に到達することを確かめる（§5・D-1）。
- **S5-d1 の外部レビューからの引継ぎ。** 検査10は `.asmref` で所属するソースの friend 宣言も検査する。将来、別フォルダを参照で同じ assembly に入れ、friend 宣言を加えずに内部 API を呼ぶ経路は、依存境界の追加検査の候補。d1 の最終 head に tracked `.asmref` はない。smoke の回収を停止した後にディスクを手作業で片付け、AssetDatabase にだけ旧記録が残る場合の自動同期も保留した。 [外部実装レビュー2巡目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/379#pullrequestreview-6541642980)
- 機構の型名と一致する test の候補数は §5 に記録した。進行中の S4 との file の重なりは、各スライスの A1 の開始の時に最新の `develop` で確かめる（§0 の停止規則）。
- program の初稿での調査は静的読解だった。S5-c1 の描画と再接続は実 Editor の Source 経路で確認した。実 Player は S5-c1 の動作確認の対象外だった。
- **S5-a から移送した未確認（2026-12-16）:** (1) Play に入った Play の移行の間（`ExitingEditMode` から BeforeSceneLoad まで）に Editor が出した Error（例: 移行の間の `eval` の timeout）を、record は起動の失敗に数える。アプリの起動の中の Error と区別するには Unity の状態（`Application.isPlaying` など）の時点の意味の実測が要る。S5-c の A1 が読み口の「起動の失敗の出所」の欄を決める時に拾うかを決める。(2) 照合の欄が空の時の「対象外」と「未確定」の見分け、`NotEntered`・`unconfirmed`・観測した base の revision と path の表示は S5-c。(3) reload を挟んだ時の `PlaySnapshotSession` の解除が複製を消すか、record の `copiesRemoved` を書くかは見ていない（S5-c）。(4) 照合は「要求時解決の行は install の後」に依る。S4-4b-11 が単位の登録の順を変えるなら、その A1 が record の照合を一緒に直す。(5) path の規則の写しの撤去は S5-b か S5-d。
- **S5-b から移送した未確認（2026-12-17）:** S5-c へ: (1) 壊れた Player の観測先を消す明示の口（S5-c1 の Play Entry 窓に実装）。(2) 登録が `Ready` でない時の窓（Delivery の Use For Next Play が未採用でも理由を出す、非 Ready の窓が既定値を空で保存しうる）と、非 Ready の実 Play は実 Editor で観測していない。(3) 窓に戻した選択の空文字が未設定と区別されずに書き戻される（入口は同じ既定に読む）。S5-d へ: (4) host を省いた互換の口（`PurposeLaunchSettings.EnvironmentName(key)`、`ContentOriginSettings.LocalPublishOriginId` など）は製品の登録へ委ねている。Framework へ移す時に、操作の値を渡す口へ寄せて省ける口を整理する。(5) 別の登録で比べた判定の入力は Source の経路と上書きの key で、Built 系の競合の検査に渡す key の名前を別の登録で比べる test は無い（今の code は押下の登録を渡す）。(6) Verify の bridge の直前の登録の再確認は、同じ domain では最初の読取と同じ答えになる。移設で登録の寿命が変わる時に意味を決め直す。(7) 一時の friend（`OneStarMaker.Editor` の `InternalsVisibleTo("SampleGame.DependOnAll.Editor")` と `RuntimeLogMarkers`）の撤去、`Addressables backend sealed` の印と path の正規化の写しの解消（S5-a の (5) を含む）。friend の利用の機械検査は `Editor/Build` の中だけで、他は手で照合した。検証の層の program へ: (8) 判定の filter を namespace の部分一致で書くと `[Explicit]` の scenario の段を拾い、毎回 33 件の失敗の読みが要る（凍結した「全件 Passed」をそのままでは満たせない）。後続の計画は判定の filter から `[Explicit]` の段を外す形で凍結する。(9) path 予算は test が動的に作る `TestResults/` の下の path を覆わない（長い root の checkout で 260 文字を超えた 1 件）。観測支援: (10) `tools/s5a-play-record.ps1 -CheckHostEntry` は予約の直後の spy を読まない（予約の中の同期の呼出しと自然な `delayCall` を記録で区別できない）。(11) 欄の欠落だけの観測の記録の破損の形は test に一部しか無い。開いている Scene を載せずに上書きだけを重ねる経路は S5-b で足さなかった（今の Built + local edits の意味を保つ。開いた Scene の扱いを変える独立の要求として、上位の program の入力に残す）。

- **S5-e から移送した項目（2026-12-31）:** どれも、今の形で困った時に起こす。
  - 版の食い違いの検出: hook を入れていない人と、hook の動かない操作（`git reset --hard` など）の後は、合わない版のまま Play に入れる。core が VCS を知らない（D8）ので、Play の直前に比べる口が無い。
  - CI が後から終わった時に、pin を新しい対応へ進める仕組み。今は次の版の切り替えか、`sync-git-content-pins.ps1` の手動の実行で進む。
  - LAN に届かない時に、前に使った対応を手元から引く口。今は「不明」で止まる。
  - 取得元の古い revision と対応の掃除。revision を消す時は、それを指す対応も消す。
  - `contract-audit` の検査 11 は、`git ` で始まる普通の文字列も違反にする（厳しい側の誤り。2026-12-31 の時点で 0 件）。
  - `tools/content-acquire-request.ps1` の `-ProjectPath` は、相対の path を PowerShell の今の directory ではなく process の directory から読む。
  - 道具の進み具合の表示は日本語なので、UTF-8 として読む側（Git の GUI など）では化ける。失敗の理由は英語である。
  - 確かめていない事: 実の LAN の server での所要（test は loopback の HTTP だけ）、Windows 以外での hook と道具、製品の batch の入口で実際に reload を起こした時の終わり方（code の読みと、使い捨ての入口の実測だけ）。

## 9. 計画レビュー記録

外部計画レビュー 1 巡目（PR #266 のコメント、2026-12-11、revision 3・head `11d2c33`。方向は支持、P1 3 件の gate の補強を推奨）。主担当が指摘を base `86dd4cb` の code で確かめ、全て採った。

| 指摘 | 採否 | 反映した所 |
|---|---|---|
| P1-1 型の名前の grep は host 非依存の証拠として足りない。fixture は SampleGame と違う値を使う | 採用。config の path・接頭辞・表現の policy・成果物の root の再計算を code で確かめた | §2.1 の 2 つ目の表、§5 の S5-b と S5-d の gate |
| P1-2 Framework を入れただけの project に自動で介入しない契約 | 採用。3 つの `[InitializeOnLoad]` と `delayCall` の回収を確かめた | §4.1 の I1〜I3（revision 4.1 で I1〜I4 に書き直した）、§5 の S5-b と S5-d の gate |
| P1-3 local edits の public だけの接続を S5-d の gate にする | 採用。`OverlayPorts` の中身を読み、public でない所を 2 つに絞った | §5 の S5-d の gate、§7 の D-1、§8 |
| P2-1 S5-c で閉じるのは Editor Play の部分。上位の S5 の行の完了と分ける。片付けを消さない | 採用 | §1、§4、§5 の「上位の S5 の行の完了」と「スライスに入れない入力」 |
| P2-2 操作の結果と観測の結果を分ける。既存の lease・policy を経由する。未確認を 0 と表示しない | 採用 | §5 の S5-c の gate |
| P2-3 挙動を変える部分は無変更の test と分けて示す。S5-e の並行の再確認。S4 との重なりは各 A1 で最新の develop を見る | 採用 | §5 の S5-b・S5-c・S5-e、§0 の停止規則、§8 |
| owner の判断への提案（D-1 は public だけの接続の証拠つきで採る、D-2 に同意、D-3 は計画の期限） | 推奨に取り込んだ。決めるのは owner | §7 |
| S5-d を機械的な移設と決めつけない | 採用 | §4 の理由の 2 つ目 |

外部計画レビュー 2 巡目（PR #266 のコメント、revision 4・head `1e7d12d`）。前巡の P1 3 件・P2 3 件は反映済みと確認された。新しい指摘は revision 4 で足した §4.1 に対するもので、主担当が base の `PlayEntryInterceptor`（reload をまたぐ観測、`beforeAssemblyReload` での transaction の閉じ、`CloseInterruptedWait`）で根拠を確かめ、両方を採った。

| 指摘 | 採否 | 反映した所 |
|---|---|---|
| P1 未登録と、採用済みでまだ使えない状態を同じ素通しにしない。受理済みの操作の後始末は新しい操作の拒否と分ける | 採用。現 I1 は初期化の順で保護を経ない Play を許す契約上の反例を持つ | §4.1（4 つの状態と I1〜I4）、§5 の S5-b と S5-d の gate |
| P2 上位の条件の対応表と個々の gate の証拠を揃える（手動と自動が同じ policy、policy と record の区別） | 採用 | §5 の S5-e と S5-c の gate、対応表 |

## 付録. 上位の program から S5 へ送られた入力の行き先

上位の program §8 の S5 の行と「移送した入力」の S5 の項の原文を読んで振り分けた。中身は元の箇所を正とする。

| 入力（元の箇所） | 行き先 |
|---|---|
| record と起動の観測の突き合わせの強化、install の失敗で `matched` になりうる事（S5 の行の S3-4b (1)）。コメントの「3 key」（同 (2)）。`BeginPlanned` の後に Play に入らない時に record が閉じない事（S0-c）。reload で途切れた押下の record の欄、入口の record の寿命（S4-3c (3)(4)） | S5-a |
| 入口の Framework への一般化（S3-4b）。取り込みの log の接頭辞の二重定義、`ContentResolutionLogMarker` の複写（S0-d・S3-4b） | S5-b（定義を 1 か所に）、S5-d（移設） |
| `PlayEntryRecord.SealedLogMarker` と `AbstractApplicationInitializer` のログに重複する `Addressables backend sealed`（S5-b 追加レビュー） | S5-d の移設時に Runtime 側の定数へ統一し、起動行の検出結果を維持する |
| 経路の統合と menu の整理（S3-4b、U8） | S5-b（宣言ごとの固定 menu）、S5-c（root の統一） |
| policy と record の観測 UI、GameView（S5 の行、§4.3）。Play の record に取得の出所（U11 (u)）。`Rejected` の expected identity と probe の理由 code（S0-a・S1）。供給の組ごとの進捗の UI（S4-4b-6）。宣言が空・重複の時の段と文（S3-3）。空白を含む Scene 名で token が切れる事（S0-d） | S5-c1 |
| cache の状態の読み口、`Trim`・`Clear`・`Verify`、`Busy`・`DeferredBusy`、隔離と回収の記録（CONTENT_CACHE_STRATEGY §9.3、S4-3c-2 の M1）。`CapacityHolders` の公開面、`Evict`・予算・根の解除の menu と `Inspect` の表示（S4-3c-3） | S5-c（公開面は S5-d で public にする） |
| Build の明示回復、source-only Play は選択肢（U9、D3・D7、M-04） | S5-c1 |
| 上書きが使う型のうち Player に無い物を一覧で見る debug menu（S4-2 から。上位の program の「S5-1（owner の仮の置き場）」） | S5-c の A1 が入れるか決める（表示の 1 つ） |
| pin を書く者が依頼を書く順、batch の入口、VCS の adapter と hook の file（S4-3c (1)(2)）。pin を書く道具と未知の key（S4-3d）。`ContentPinFile` の注釈と添え書き（S4-3d の「次に触る行」） | S5-e |
| Workset（S5 の行、S4-3c (2)） | §7 D-2 |
| 開いている Scene を載せずに上書きだけを重ねる Play（S3-4b） | S5-b の A1 が経路に入れるか決める（入れなかった。§8 の S5-b の項） |
| 遷移の巻き戻しと PoNR の後に取り直す口、Game view の待ちの表示、全ての単位を Play の前に取る操作（上位の program の「S4-3b-4 から移送した入力」の S5 の項。2026-12-15。採用の後に届いたので、S5-a の A1 の横断確認で足した） | S5-c（表示と明示の操作。「要る時」の条件は元の箇所のまま） |
| 未保存の asset の検出の境界の実 Editor の test（S5 の行の S3-4b (3)、§9.1） | **片付け。** 全ての利用者の Play の正しさの問題で、S5 の 3 つの欠けのどれでもない。上位の program に残す |
| 判定の単体の欠けた場合（S0-d）、PlayMode テストの record が `StartupFailed` になる事（S0-c）、`EditorSnapshotSceneSource.cs` の I/O の分け方（S3-3）、利用の順を Play の外で進める事（S4-3c-3 (2)）、SampleGame の実データでの索引の大きさ（S2-3）、経路 Built が `CheckEmptyLowerLayer` を呼ばない事（S0-c） | **片付け。** 上位の program に残す（条件付きの項は条件が来た時に拾う） |
