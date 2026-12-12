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
- risk: スライスごとに決める。S5-d（Framework への移設と公開面）だけが `high`
- owner: root（依頼者）
- created: 2026-12-10
- expires: 2027-02-28（計画の期限。実装の納期ではない。§7 の D-3）、または §5 の各スライスの HANDOFF へ取り込まれた時点
- harvest to: `unity/Assets/Docs/Architecture/35-declared-play-path.md`（「経路は全て SampleGame にある」と書く節を、Framework の入口と host の登録に書き換える）、`04-app-startup.md` §4.6〜§4.8、`13-resource-system.md`（状態の読み口と cache の明示の操作）、`18-asset-description.md`（bootstrap の合成の置き場）、`unity/Assets/README.md`（依存図）、`README.md`「試す」
- 関連: [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)（上位の program。§8 の S5 の行と「移送した入力」の S5 の項、§4.3、§10 の U7〜U9 が入力）、[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md) §9.3、[ASSET_BUILDSYSTEM_INDEPENDENCE.md](ASSET_BUILDSYSTEM_INDEPENDENCE.md) §2.2 の X6・X7、[BUILDSYSTEM_STANDALONE_ENTRY.md](BUILDSYSTEM_STANDALONE_ENTRY.md)（延期中）
- owner の決定（この文書の前提）: **S5 の入口は Framework 側に置く**（2026-12-10）。
- 引継ぎ票:
  - 次の Phase・役割: S5-a の A1（主担当）。S5-e の A1 も始めてよい。
  - 次の作業: S5-a と S5-e の A1。上位の program §8 の S5 の行は 2026-12-12 にこの文書への pointer にした（D-2 の要求の変更と片付けの項の拾う条件はその行に書いた）。`docs/README.md` の一覧にも足した。
  - 引き継ぐ commit: この文書を含む計画 PR の最終 commit。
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

### 2.2 bootstrap の合成は host の知識ではない

Framework の internal（`AssetDependencySnapshotBuilder`、`UnityAssetDatabaseGateway`、internal な `new BuildPlan(...)`・`new BuildMaterializationSnapshot(...)`）を使うのは host の側の 3 file だけで、機構の 33 file は使わない。その 3 file の中身を読んだ。

- `SampleGameBootstrapContentComposer.Compose` は、content から起動する時に読む UICommon の Scene と SceneResourceMap を plan と snapshot に足す。足す key は Runtime の `DirectoryBootstrapKeys.UiCommonScene`・`SceneResourceMap`・`Representation` で、**Framework が所有する起動の規約**である。SampleGame に固有なのは map の path と provenance の文字列 `"samplegame-bootstrap"` だけ。
- `SampleGameContentBuild.ComposeBootstrap` は、その 2 つの asset の閉包を internal な builder で作って `Compose` を呼ぶ。
- `Bs4FixtureComposer` は検証用の fixture の合成。

つまり、SceneResourceMap と UICommon を持つ host（OSM の起動の規約に乗る host の全て）は、同じ合成を要る。これは host が書く物ではなく、Framework の Editor が持つ物である。Framework へ移せば、host は map の path を渡すだけになり、`InternalsVisibleTo("SampleGame.DependOnAll.Editor")` は fixture の合成を除いて要らなくなる。

### 2.3 置き場の事実

- 機構が使う Framework の型は 2 系統の assembly にある。`OneStarMaker.Editor`（`PlaySnapshot`・`ContentOverlay`。参照は `OneStarMaker.Runtime` と Addressables だけ）と、`OneStarMaker.Build.Selection`・`Materialization`・`Content`。両方を参照する Framework の Editor の assembly は今は無い。入口を Framework に置くには、asmdef を 1 つ足すか参照を足す設計判断が要る（S5-d の A1。常時契約の「asmdef 参照の追加は設計判断」）。
- 前例: S4-4b-7 は単位の build・publish を Framework の Editor の公開の入口 `ContentUnitRelease.Run(request, originRoot)` に置いた。
- 機構を参照する test は `SampleGame/Tests/Editor/Build/` にある（directory 全体で 53 file・約 16,000 行。機構に触れる file の数は S5-d の A1 が数える）。
- 起動の `content:*` の key は、受け手（Runtime の `AbstractApplicationInitializer`）が Framework、送り手（`ContentDeliveryPlayBridge`・`PurposeLaunchSettings`）が SampleGame にあり、文字列が複写されている。

## 3. BuildSystem の単独の入口（X6）との関係

**S5 は X6 を前提にしない。** revision 2 と PR #261 のレビューは「SampleGame の無い host が経路 Built で Play するには X6 が要る」としたが、§2.2 のとおり誤りだった。

- host が internal を要る理由は bootstrap の合成で、これは Framework へ移せば消える。X6 の公開の入口を待たない。
- 延期中の X6 の計画（`BUILDSYSTEM_STANDALONE_ENTRY.md` §1 の対象外）は、「SampleGame の合成を新しい入口へ移すこと」「`InternalsVisibleTo` の削除」「欠けを許す materialize の一般の入口」を対象外にしている。X6 を再開しても、S5 が要る事は X6 の中に無い。
- X6 の利用者は SceneResourceMap を持たない人（U-B）で、S5 の利用者は OSM の起動の規約に乗る host（U-C）。別の利用者である。

S5 が BuildSystem の側へ残す物は 2 つ。(1) `Materialization` と `Selection` の `InternalsVisibleTo` から `SampleGame.DependOnAll.Editor` が消える（S5-d の gate）。X6 の計画が数えた internal なコンストラクタの呼び出し元 35 箇所のうち、SampleGame の production の分が無くなる。(2) X7 の出力先の固定（`artifacts/bs2b`）は、host が成果物の root を渡す形にする時に同じ file を触るので、S5-d の A1 が X7 の出力先を一緒に解くかを決める。target の固定は S4-5 が持つ。

X6 の延期の理由「新しい public を使う物が無い」は S5 では解けない。X6 の再開は S5 と独立に owner が決める。

## 4. 進め方: 継ぎ目を作ってから移す

公開の契約を紙の上で先に決めない。順序は次のとおり。

1. **正しく言う（S5-a）。** 今の file のまま record の照合と寿命を直す。小さく、他に依らない。
2. **SampleGame の中で継ぎ目を作る（S5-b）。** host の登録の型を 1 つ置き、§2.1 の 40 行をその登録から引く形に置き換える。機構の 33 file は host の型を呼ばなくなるが、まだ SampleGame の assembly にある。公開面は増えない。既存の test は変えずに通る（挙動を変えない事の証拠が、今の約 16,000 行の test でそのまま取れる）。
3. **読み口・表示・明示の操作（S5-c）。** 継ぎ目の上で作る。ここで G1・G2 が揃い、上位の program の問いのうち Editor Play の部分が閉じる（上位の S5 の行の完了ではない。§5）。
4. **移して公開する（S5-d）。** 動いている継ぎ目と読み口を Framework へ移し、host が触る型だけを public にする。SampleGame を参照しない fixture の host で確かめる。

この順にした理由:

- **公開面を、動いている形から決められる。** 継ぎ目（登録の型）と読み口は、S5-d の前に SampleGame で使われている。S5-d が凍結する public は、使われた形の写しである。先に契約を決める順（revision 2）では、`high` の A1 が、まだ無い登録の型と読み口の欄を同時に紙で決める。
- **`high` の行が 1 つで、その中心が境界に絞られる。** S5-b の後、host の値の差し替えは SampleGame の中で確かめてある。S5-d に残るのは機械的な移動ではなく、assembly の置き方、`[InitializeOnLoad]` の初期化が届く範囲（§4.1）、public の契約の境界で、`high` はここに掛ける。
- **途中で止めても残る。** S5-c までで上位の program の問いのうち Editor Play の部分（§1）は閉じる。S5-d を後に回しても、S5-a〜c の成果はそのまま使える。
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

順序: S5-a → S5-b → S5-c → S5-d。S5-e は独立で、いつでも。HANDOFF 名は着手の時に決める（下は候補）。名前を `S5-1` からにしないのは、上位の program に「S5-0」（完了）と「S5-1（owner の仮の置き場）」が既にあるため。

| 順 | スライス | 答える問い | risk | 開始の条件 | gate（次へ進む最低条件） |
|---|---|---|---|---|---|
| S5-a | record が確かめた事だけを言う（候補 `PLAY_RECORD_TRUTH`） | record は、確かめていない事を「一致」と言わず、Play に入らなかった押下を正しく閉じるか（G1） | normal | 採用の後すぐ | 照合が base の revision と上書きの正規化した path を見る。install の失敗で `matched` にならない。一度の mismatch を同じ Play の中で消さない。`Planned` のまま Play に入らなかった record が、後の Error で `StartupFailed` に書き換わらない（reload で途切れた押下を含む）。誤った実装の patch（照合を identity だけに戻す、閉じを外す）を名指しの test が検出する。コメントの「3 key」を直す |
| S5-b | host の継ぎ目（候補 `PLAY_ENTRY_HOST_SEAM`） | 機構が host の型を 1 つも呼ばず、登録 1 つから全てを引いて、今の挙動が変わらないか（G3 の前半） | normal（公開面を足さず、assembly を跨がない） | S5-a の Phase D と、PR #260 の Phase D | A1 で、型だけでなく host の値・policy・config の読み書き・成果物の root・永続化の key・batch の起動を棚卸しし（§2.1 の 2 つの表が起点）、登録に置く物と Framework の規約に置く物に分ける。機構の 33 file が host の型の名前を含まない事を機械の検査にする（必要条件で、host 非依存の証拠の全部ではない。棚卸しの各行の行き先が証拠の残り）。I1〜I4（§4.1）を状態を読む口と EditMode の test で確かめる（未採用・採用済みで未準備・不正・使えるの 4 つ）。**挙動を変えない部分**（継ぎ目への置き換え）は既存の test を変えずに通す（変える test は A1 が理由と一緒に列挙する）。**挙動を変える部分**（下の menu の吸収）は、その部分だけの差分と test で正しさを示し、「既存の test が無変更で通る」を証拠に使わない。bootstrap の合成を「規約の部分」と「host の値（map の path）」に分ける。batch の結果の file の形・環境変数の接頭辞・起動の key の定義を 1 か所にする。宣言ごとの固定 menu のうち `Play As`・`Verify Play` の 12 個を入口の選択へ吸収する（上位の program §4.3）。`Content/Build <宣言>` は host の menu として残す。`PlayerOverlayLaunch` の `SpringFull` の固定を登録の値にする |
| S5-c | 読み口・表示・明示の操作（候補 `PLAY_STATE_VIEWS`） | 経路・宣言・content の版・取得の出所・pin・選んだ base・cache の状態を 1 つの読み口が返し、窓と GameView が同じ物を表示し、拒む時に次の操作を言うか（G2） | normal | S5-b の Phase D | 読み口の全ての欄が少なくとも 1 つの表示に出る事を機械で確かめる。読み口と表示は policy（どう選ぶか）と record（何が起きたか）を区別し、その区別を A1 の証拠に含める。GameView の中で版を読める。cache の回収（実体は今の `Evict`。`Trim` という操作は足さない。表示の名前は A1 が決める）・`Clear`・`Verify`・予算の設定・根の解除を表示から呼べる。`Clear` は根を越えて消す（使用中だけを残す）明示の操作で、回収は根を越えない。「壊れた install を直す操作」は作らない（確定した破損は取得の中で自動で直る）。表示からの操作は、既存の lease・policy・実行前の再確認を経由し、表示が直接 store を消さない。**操作の結果**（entry ごとの消した・`DeferredBusy`・守った・判定できなかった・失敗した）と**観測の結果**（読みが `Busy` で取れなかった）を分けて返し、分けて表示する。`Verify` の結果（entry ごとの `ContentVerifyStatus`）は、削除の結果と混ぜない。取得元の読みの間も観測でき（`Inspect`）、短い区間の競りで `Busy` が残る事を許す。観測値は削除の許可ではない。回収と隔離は 1 件ごとに log の 1 行に出す。修理で隔離した後に容量の確保が失敗した時に、隔離が取得の結果にも `LastSweep` にも残らない件（上位の program の「S4-3c-2 から移送した入力」の M1）を、この log の検証に含める。進捗・失敗・未確認を、正常の値や 0 として表示しない。具体の型と欄は A1 が書き、見た目は gate にしない。拒む全ての理由に次の操作の文がある。互換な候補が無い時だけ Build を 1 回促す（D3・D7・M-04）。Build の回復は挙動を変えるので、その部分の差分と test で正しさを示す。menu の root を 1 つにする。見た目・文言・配置は受け入れ条件にしない。大きければ A1 が読み口と表示に分ける |
| S5-d | Framework への移設と公開面（候補 `PLAY_ENTRY_RELOCATION`） | 入口が Framework にあり、SampleGame を参照しない host が登録 1 つで Play に入れ、SampleGame の挙動が変わらないか（G3） | high | S5-c の Phase D | SampleGame を参照しない fixture の host（宣言 1 つ、Scene 2 つ、SceneResourceMap）が、public の型だけで登録し、出口（§7 D-1）の経路で Play に入り、同じ読み口で由来を読む。fixture は SampleGame と**違う値**を使う: config の path、環境変数の接頭辞、宣言と Scene の名前、表現の policy、S5-d が host に渡させると決めた成果物の root。SampleGame の値を複製しただけの fixture は一般化の誤りを検出しないので、gate を満たさない。**public だけで組める事**: fixture の host は SampleGame を参照せず、Framework の `InternalsVisibleTo` を production でも test assembly でも使わない。この条件で Built + local edits（通常の base と単位の base のうち、S5-d が公開すると決めた物）が、public の登録だけで上書きの接続と計画まで到達する事を test で確かめる。実 Play は D-1 のとおり Source と Built に限り、4 経路に広げない。Built + open scenes は既存の実証と非退行、必要なら fixture の側の接続の test でよい。local edits が SampleGame 専用のまま残るなら、G3 の「OSM の利用者の入口」を縮めるので、owner の別の裁定を要する。未採用から使えるへの対照（§4.1）を実 Editor で 1 回取る。`Materialization` と `Selection` の `InternalsVisibleTo` から `SampleGame.DependOnAll.Editor` が消え、contract-audit が戻りを検出する。SampleGame の 4 経路と streaming の case が非退行。public にするのは host が触る型（登録、読み口、record の読み、取得・pin・cache の明示の操作の呼び手）だけで、機構は internal のまま移す。asmdef の置き方、test の置き場、X7 の出力先を A1 が決める |
| S5-e | pin を書く道具と hook の例（候補 `PIN_WRITER_AND_HOOK`） | VCS を使う人と使わない人が同じ policy で動き、core が VCS を知らないままか（U7、D8） | normal | いつでも（C# の入口の置き場に依らない。依頼の file と pin の file の形と `tools/content-acquire-request.ps1` だけに依る）。Editor を閉じた batch の入口が S5-b・S5-d の API の形に依るなら、並行してよいかを A1 で確かめ直す | pin の file を、他の entry を失わずに書く道具。未知の key の扱いを決める。pin を書いてから依頼を書く順を道具が守る。Editor を閉じたまま取得を済ませる batch の入口。hook から呼ぶ例 1 本（どの VCS かは §7 D-2）。Runtime と Framework の core が VCS を参照しない事を contract-audit の検査にする。**手動と自動が同じ policy である事:** hook と batch の取得が、手動の取得（Play の入口と `tools/content-acquire-request.ps1`）と同じ取得と選択の契約を通る事を、接続の証拠（同じ入口を呼ぶ）と代表の対照（同じ pin と依頼から、手動と hook・batch が同じ base を選ぶ）で示す。具体は A1 |

**上位の S5 の行の完了（revision 4 で足した。外部計画レビュー P2-1）。** S5-c の Phase D は G1・G2 の達成で、上位の S5 の行の完了ではない。上位の S5 の行の gate と §4.3 の必須条件を、次のスライスで満たす。上位の S5 の行の完了は、全部が揃った時に判定する。

| 上位の program の条件 | 満たすスライス |
|---|---|
| GameView からも観測できる。観測は policy と record を分けて表示する（§8 S5 の行、§4.3） | S5-c |
| 利用者の明示設定を壊さない。通知は 3 段（§4.3） | S5-a・S5-b（今の入口の挙動を保つ。既存の非退行の証拠を使う）、S5-c（拒む理由と次の操作） |
| 手動の checkout と自動の checkout が同じ policy（§8 S5 の行） | S5-e |
| SampleGame の streaming の case を最後に接続し、共通の core を書き換えずに済む（§8 S5 の行） | S5-d（SampleGame の 4 経路と streaming の case の非退行） |
| Workset の checkout（§8 S5 の行の目的語） | §7 D-2。採るなら、上位の program を pointer にする PR で、Workset の要求を変えた事を明記する |

**README。** `README.md`「試す」の書き直しは、S5-c と S5-d の Phase D の harvest で行う（表示と menu が変わった時に、その手順が変わるため）。スライスにしない。別の機械で clone した人が止まる所（PowerShell 7、Unity の既定の path、path の予算、新しい checkout で書き換わる URP の asset）は入口の問題ではないので、この program の gate にしない。owner が新しい PC で止まった所を記録すれば、それを README の入力にする。

**スライスに入れない入力。** 付録の「片付け」は上位の program に残す。上位の S5 の行をこの文書への pointer に置き換える時、片付けの項を消さず、移す先（上位の program の残る節）と拾う条件を一緒に書く。移す先は pointer にする PR で owner が承認する。

## 6. 対象外

Android・iOS の Player と target の固定（S4-5）、検証済み content の CI の publish（U9）、X6（§3）、Workset と SVN の実装（§7 D-2）、Player の中の観測、Play の前の検査を軽くする事（owner の裁定を経る別の話）、別の機械での onboarding（§5 の README の段落）。

## 7. owner の判断

2026-12-12、owner が下の 3 つを推奨どおりに決めた（外部計画レビュー 2 巡目も同じ推奨を支持した）。採用の後に owner へ返す判断は 2 つだけ: local edits を SampleGame 専用に残す時（§5 の S5-d の gate）と、S5-d の asmdef の置き方（常時契約の設計判断。§2.3）。どちらも該当するスライスの A1 で返す。

| ID | 判断 | 決定（2026-12-12） | 選ばなかった時に変わったこと |
|---|---|---|---|
| D-1 | S5-d の出口で何を保証するか | fixture の host が、実 Editor の Play で経路 Source と Built に入り由来を読める事。Built + local edits は、fixture の host が public の登録だけで（SampleGame も `InternalsVisibleTo` も使わずに）上書きの接続と計画まで到達する事を test で示す。Built + open scenes は既存の実証と SampleGame の非退行で示す（機構は同じ code なので、fixture での実 Play を 4 経路に広げない） | 4 経路とも fixture の実 Play を求めるなら、fixture に上書きの build と編集の手順が要り、S5-d の検証が約 2 倍になる。出口を置かないなら、「入口は Framework」が SampleGame でしか確かめられない |
| D-2 | 上位の program の S5 の行の目的語「Workset checkout」をどうするか | Workset と SVN は S5 で作らない（code に無い。D8 のとおり VCS は任意の adapter で、手動の checkout と同じ policy で済む）。hook の例は、この repo で test できる git で 1 本作る | SVN の例を求めるなら、S5-e に SVN の環境と、何を checkout の単位にするかの定義が要る |
| D-3 | この文書の期限 | 2027-02-28。計画の期限で、実装の納期ではない。上位の program の期限（2026-12-31）は、S5 をこの文書へ分けた残り（S4 の未完の行）で判断する | — |

担当が決めた事（異議があればその項目だけ指してほしい）:

- この文書を S5 の program として上位の program から分ける。採用の後に上位の S5 の行を pointer にする。
- 順序は「継ぎ目 → 読み口と表示 → 移設」（§4）。
- X6 を S5 の前提にしない（§3）。
- 公開面は host が触る型だけにし、機構は internal のまま移す。取得・pin・cache の明示の操作の呼び手は公開面に入れる（機構の側の file は host の型を呼ばないので、host の知識を持ち込まずに出せる。入れないと host ごとに同じ規則を書き直す）。
- 表示は見た目・文言・配置を受け入れ条件にしない。
- README と onboarding はスライスにしない。

## 8. 未確認

- §2.1 の 40 行は型の名前の grep で数えた。compile して確かめていない。`using static`、反射、文字列による参照は拾えない。型の名前に現れない host の知識の表は、レビューが挙げた所と、その周りを読んで見つけた所で、全件の棚卸しではない（S5-b の A1）。
- bootstrap の合成を Framework へ移した時に、Framework の中で `Materialization`・`Selection` の internal をどう使うか（Framework の中の `InternalsVisibleTo` か、合成の public の口か）は決めていない。S5-b と S5-d の A1。
- 上書きの build の port（`OverlayPorts`）が Framework の public だけで組めるか。revision 4 で中身を読んだ: 欠けを許す materialize（`SceneResourceContentMaterializer.MaterializeAllowingAbsentSources`）と計画（`ContentOverlayPlanner.Plan` の通常の base と単位の base の 2 つ）は public。public でないのは、host の file の internal な `Resolve(declaration, snapshot)`（public の `BuildPurposeResolver` に host の `SeasonSceneTagPolicy` を渡す）と、bootstrap の合成（§2.2。Framework へ移す）。compile して確かめてはいない。組めなかった時は S5-d の gate（§5）を満たさず、local edits を SampleGame 専用に残すなら owner の裁定を要する。
- 機構に触れる test の file の数は確かめていない。S4 の未完の行（S4-3b-2、S4-4b-10、S4-4b-11、S4-4d）との file の重なりは、各スライスの A1 の開始の時に最新の `develop` で確かめる（§0 の停止規則）。
- Unity も Player も動かしていない。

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

外部レビュー（PR #280 のコメント、2026-12-12、head `7fee24c6`。cache の戦略の §9.3 をこの文書へ移す変更に対する物。方向は支持、P1 2 件）。この文書に関わる指摘を、base `1005965f` の上位の program と code で確かめて採った。この反映は提案で、owner の裁定の前である（revision の番号は変えていない）。

| 指摘 | 採否 | 反映した所 |
|---|---|---|
| P1-2 S5-c の gate が `Trim` と `Evict` を別々に挙げ、付録の原文を正とすると、新しい `Trim` の API と menu が必須と読める。現行の契約に一本化する | 採用。上位の program が「`Trim` は足さず、今の `Evict` に新しい順と根を当てた」（S4-3c-3 の A1-15）と記録している事、code に `Trim` が無い事、M1 の文を確かめた | §5 の S5-c の gate（回収の実体、`Clear` と回収の違い、`Verify` の結果、観測と `Busy`、M1 と log）。付録の原文は規範でない物にした |
| P2 「壊れた install を直す操作を作らない」を、自動の修理と明示の操作の分担として S5-c に短く残す | 採用 | §5 の S5-c の gate |

## 付録. 上位の program から S5 へ送られた入力の行き先

上位の program §8 の S5 の行と「移送した入力」の S5 の項の原文を読んで振り分けた。中身は元の箇所を正とする。

| 入力（元の箇所） | 行き先 |
|---|---|
| record と起動の観測の突き合わせの強化、install の失敗で `matched` になりうる事（S5 の行の S3-4b (1)）。コメントの「3 key」（同 (2)）。`BeginPlanned` の後に Play に入らない時に record が閉じない事（S0-c）。reload で途切れた押下の record の欄、入口の record の寿命（S4-3c (3)(4)） | S5-a |
| 入口の Framework への一般化（S3-4b）。取り込みの log の接頭辞の二重定義、`ContentResolutionLogMarker` の複写（S0-d・S3-4b） | S5-b（定義を 1 か所に）、S5-d（移設） |
| 経路の統合と menu の整理（S3-4b、U8） | S5-b（宣言ごとの固定 menu）、S5-c（root の統一） |
| policy と record の観測 UI、GameView（S5 の行、§4.3）。Play の record に取得の出所（U11 (u)）。`Rejected` の expected identity と probe の理由 code（S0-a・S1）。供給の組ごとの進捗の UI（S4-4b-6）。宣言が空・重複の時の段と文（S3-3）。空白を含む Scene 名で token が切れる事（S0-d） | S5-c |
| cache の状態の読み口、`Trim`・`Clear`・`Verify`、`Busy`・`DeferredBusy`、隔離と回収の記録（CONTENT_CACHE_STRATEGY §9.3、S4-3c-2 の M1）。`CapacityHolders` の公開面、`Evict`・予算・根の解除の menu と `Inspect` の表示（S4-3c-3） | S5-c（公開面は S5-d で public にする） |
| Build の明示回復、source-only Play は選択肢（U9、D3・D7、M-04） | S5-c |
| 上書きが使う型のうち Player に無い物を一覧で見る debug menu（S4-2 から。上位の program の「S5-1（owner の仮の置き場）」） | S5-c の A1 が入れるか決める（表示の 1 つ） |
| pin を書く者が依頼を書く順、batch の入口、VCS の adapter と hook の file（S4-3c (1)(2)）。pin を書く道具と未知の key（S4-3d）。`ContentPinFile` の注釈と添え書き（S4-3d の「次に触る行」） | S5-e |
| Workset（S5 の行、S4-3c (2)） | §7 D-2 |
| 開いている Scene を載せずに上書きだけを重ねる Play（S3-4b） | S5-b の A1 が経路に入れるか決める |
| 未保存の asset の検出の境界の実 Editor の test（S5 の行の S3-4b (3)、§9.1） | **片付け。** 全ての利用者の Play の正しさの問題で、S5 の 3 つの欠けのどれでもない。上位の program に残す |
| 判定の単体の欠けた場合（S0-d）、PlayMode テストの record が `StartupFailed` になる事（S0-c）、`EditorSnapshotSceneSource.cs` の I/O の分け方（S3-3）、利用の順を Play の外で進める事（S4-3c-3 (2)）、SampleGame の実データでの索引の大きさ（S2-3）、経路 Built が `CheckEmptyLowerLayer` を呼ばない事（S0-c） | **片付け。** 上位の program に残す（条件付きの項は条件が来た時に拾う） |

### cache の戦略から S5-c へ渡された契約の原文（規範ではない）

上の表の「cache の状態の読み口」の行が指す [CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md) §9.3 の文を、ここへ移した（2026-12-12 の提案。文は変えていない）。計画の時点の文で、規範ではない。現役の要求は §5 の S5-c の行が正である。その文書が削除された後も元の文を読めるように残す。

- **状態の読み口:** entry ごとの contentSet・revision・単位・bytes・入れた時刻・最終利用・分類（根なら持ち主）・使用中か、全体の使用量・予算・回収できる量・ごみの量、最後の sweep と回収の結果。観測値であり、削除の許可ではない（今の `Inspect` の規則）。
- **明示の操作:** `Trim`・`Clear`・`Verify`。どれも entry ごとの結果（消した・使用中で見送った（`DeferredBusy`）・守った・判定できなかった・失敗した）を返す。
- **記録:** 回収と隔離は 1 件ごとに、何を・どの分類から・何のために消したかを log の 1 行に出す（「なぜ消えたか」を後から読める）。
- UI は取得の途中でも状態を読める必要がある。lock を狭めるまでは、観測用の読みが `Busy` になりうる事を S5 の制約とする（S4-3c-2 の A1 が、lock を取らない観測の読みを足すかを決める）。

原文と今の違い（`develop` `1005965f` で確かめた事）:

- `Trim` は足していない。S4-3c-3 が、今の `Evict` に新しい順と根を当てた（上位の program の「S4-3c-2 から移送した入力」、S4-3c-3 の A1-15）。Framework の code にも `Trim` という操作は無く、cache の store の明示の操作は `Evict(budgetBytes)`・`Clear`・`Verify` である。
- 最後の項の未決の入力（lock を取らない観測の読みを足すか）は閉じている。S4-3c-5（PR #260）の後、取得元の読みの間も `Inspect` は予約を示して返る。`Busy` は「上限まで待っても lock が取れない」の意味で残る（13 章「DIST transport と disk cache の境界」）。
- 「記録」の項（回収と隔離の 1 件ごとの log の 1 行）は、要求として §5 に残した。実装済みかは確かめていない。
