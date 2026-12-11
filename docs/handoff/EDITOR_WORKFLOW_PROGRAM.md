# S5: Play の入口を OSM の製品にする（A0 planning packet、revision 3）

## 0. メタデータ

- type: `program`（複数スライスの計画。実装キューではない。各スライスは着手時に `slice` の HANDOFF を切る）
- status: `A`（A0 revision 3、**草案**。owner は採用していない。§7 の判断が返るまで、上位の program の S5 の行が正である）
- 版の経緯:
  - 2026-12-10 revision 1。作者の環境の前提の棚卸し（18 行）を基準に 8 スライスへ並べた。
  - 2026-12-11 revision 2。Draft PR #261 のレビューを受け、芯を入口の公開契約に改め、BuildSystem の単独の入口（X6）を S5 の設計の場へ戻した。
  - 2026-12-11 revision 3（本書）。owner の依頼で、revision 1・2 とレビューの枠に依らず、上位の program の S5 への入力の原文と base の code から作り直した。変えた点は 3 つ。(1) 順序を「公開契約を先に決めて移す」から「SampleGame の中で継ぎ目を作り、動く形を確かめてから移して公開する」にした（§4）。(2) bootstrap の合成は host の知識ではなく OSM の起動の規約だと code で確かめ、X6 を S5 の前提から外した（§3。revision 2 とレビューの指摘 2 の訂正）。(3) スライスを 5 つにした（§5）。revision 1・2 の本文は PR #261 の履歴にある。
- レビューの状態: 未実施（revision 3 に対して）。外部の計画レビューは owner が望む時に Draft PR で受ける。独立レビュー（A2）は各スライスで行う。§5 はスライスの単位の計画で、API の形・変える既存 test・受け入れ条件は各スライスの A1 が書く
- branch: `claude/s5-play-entry-program`（計画ブランチ。PR の base は `develop`。revision 1・2 は別の branch `claude/s5-editor-workflow-program` の PR #261）
- 調査の base: `86dd4cb`（`develop` の head、2026-12-10）。code の事実は全てこの base で読んだ。S4-3c-5（PR #260、作業中）の変更は含まない
- implementation head commit: 該当なし（program）
- risk: スライスごとに決める。S5-d（Framework への移設と公開面）だけが `high`
- owner: root（依頼者）
- created: 2026-12-10
- expires: 2027-02-28、または §5 の各スライスの HANDOFF へ取り込まれた時点（期限は §7 の D-3 で owner が決める）
- harvest to: `unity/Assets/Docs/Architecture/35-declared-play-path.md`（「経路は全て SampleGame にある」と書く節を、Framework の入口と host の登録に書き換える）、`04-app-startup.md` §4.6〜§4.8、`13-resource-system.md`（状態の読み口と cache の明示の操作）、`18-asset-description.md`（bootstrap の合成の置き場）、`unity/Assets/README.md`（依存図）、`README.md`「試す」
- 関連: [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md)（上位の program。§8 の S5 の行と「移送した入力」の S5 の項、§4.3、§10 の U7〜U9 が入力）、[CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md) §9.3、[ASSET_BUILDSYSTEM_INDEPENDENCE.md](ASSET_BUILDSYSTEM_INDEPENDENCE.md) §2.2 の X6・X7、[BUILDSYSTEM_STANDALONE_ENTRY.md](BUILDSYSTEM_STANDALONE_ENTRY.md)（延期中）
- owner の決定（この文書の前提）: **S5 の入口は Framework 側に置く**（2026-12-10）。
- 引継ぎ票:
  - 次の Phase・役割: owner が §1 と §7 を確認する。
  - 次の作業: 採用なら、上位の program §8 の S5 の行をこの文書への pointer にし、`docs/README.md` の一覧に足す（別の PR）。S5-a と S5-e は採用の後すぐ A1 を始められる。
  - 引き継ぐ commit: この文書を含む計画 PR の最終 commit。
  - 必要な権限: なし（文書だけを変える）。
  - 停止規則: S5-b は、PR #260（S4-3c-5）が触る `ContentAcquireLauncher.cs`・`ContentUnitAcquireStep.cs` の Phase D の前に Phase B を始めない。
  - 引き渡さないもの: なし。

## 1. 問いと、終わった時に在る物

**問い:** 上位の program の後半の問い「Play ボタンだけで、説明可能な Editor Play を始められるか」を、SampleGame の作者ではなく **OSM の利用者** に対して閉じられるか。

S4 までで、要求時の解決・取得・pin・cache・上書き・単位の機構は動いた。ただし利用者に届く形が 3 つ欠けている。S5 はこの 3 つを埋める段である。

| | 欠け | 終わった時に在る物 |
|---|---|---|
| G1 | **言う事が正しくない所がある。** record は上書きの identity だけを照合し、install が失敗しても `matched` になりうる。Play に入らなかった押下の record が閉じず、後の無関係な Error で書き換わりうる | record と読み口は、確かめた事だけを「一致」と言う。確かめていない事は「未確認」と言う |
| G2 | **読む場所と操作する場所が散っている。** 由来は Console の 1 行・`Play Entry` の窓・`Delivery` の窓・record に分かれ、GameView の中には無い。cache の `Trim`・`Clear`・`Verify`、pin の書き込み、供給が無い時の Build は、手で JSON を書くか menu を探す。menu の root は `OneStarMaker/` と `Tools/OSM/` に割れ、宣言ごとの固定 menu が 17 個ある | 状態の読み口が 1 つあり、窓と GameView が同じ読み口を表示する。明示の操作は同じ場所から呼べる。拒む時は理由と次の操作を言う |
| G3 | **入口が SampleGame の実装である。** 機構の 33 file・約 8,080 行が `SampleGame/DependOnAll/Editor/Build/` にあり、OSM を自分の game に入れる人は入口を持てない。SampleGame は Framework の `InternalsVisibleTo` で build の入力を組んでいる | 入口は Framework にあり、host は登録を 1 つ渡す。SampleGame はその呼び手の 1 つで、Framework の `InternalsVisibleTo` を使わない |

G1 と G2 で上位の program の S5 の行の問いが閉じる。G3 は owner の決定（入口は Framework）の実現で、OSM の目標（境界・寿命・依存の契約を実装と文書で公開する）に当たる。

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

呼び方はどれも「値を読む」「関数を 1 つ呼ぶ」で、機構が host の型を継承したり状態を共有したりする所は無い。加えて、宣言の名前を compile 時に持つ固定の `[MenuItem]` が `Play As` 6 個、`Verify Play` 6 個、`Content/Build` 5 個ある。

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
3. **読み口・表示・明示の操作（S5-c）。** 継ぎ目の上で作る。ここで G1・G2 が揃い、上位の program の S5 の行の問いが閉じる。
4. **移して公開する（S5-d）。** 動いている継ぎ目と読み口を Framework へ移し、host が触る型だけを public にする。SampleGame を参照しない fixture の host で確かめる。

この順にした理由:

- **公開面を、動いている形から決められる。** 継ぎ目（登録の型）と読み口は、S5-d の前に SampleGame で使われている。S5-d が凍結する public は、使われた形の写しである。先に契約を決める順（revision 2）では、`high` の A1 が、まだ無い登録の型と読み口の欄を同時に紙で決める。
- **`high` の行が 1 つで、中身が機械的になる。** S5-b の後、移設は namespace と assembly の移動が主になる。挙動を変えない事は S5-b で既に確かめてある。
- **途中で止めても残る。** S5-c までで上位の program の問いは閉じる。S5-d を後に回しても、S5-a〜c の成果はそのまま使える。
- 費用: 機構の file を 2 回触る（継ぎ目で 12 file、移設で 33 file）。2 回目は移動なので受け入れる。

採らなかった案: (A) 9,572 行を全部移す（宣言・季節の tag・Player の build の coordinator は host の知識）。(B) 公開の契約を先に決めてから移す（上の理由）。(C) SampleGame に残して文書で補う（owner の決定に反する）。(D) 読み口と表示を移設の後に Framework で直接書く（公開面を 2 回凍結することになる。owner が入口の移設を先に欲しい時は S5-b の直後に S5-d を置けるが、その時は S5-c が public の読み口を足す revision を伴う）。

## 5. スライス列

順序: S5-a → S5-b → S5-c → S5-d。S5-e は独立で、いつでも。HANDOFF 名は着手の時に決める（下は候補）。名前を `S5-1` からにしないのは、上位の program に「S5-0」（完了）と「S5-1（owner の仮の置き場）」が既にあるため。

| 順 | スライス | 答える問い | risk | 開始の条件 | gate（次へ進む最低条件） |
|---|---|---|---|---|---|
| S5-a | record が確かめた事だけを言う（候補 `PLAY_RECORD_TRUTH`） | record は、確かめていない事を「一致」と言わず、Play に入らなかった押下を正しく閉じるか（G1） | normal | 採用の後すぐ | 照合が base の revision と上書きの正規化した path を見る。install の失敗で `matched` にならない。一度の mismatch を同じ Play の中で消さない。`Planned` のまま Play に入らなかった record が、後の Error で `StartupFailed` に書き換わらない（reload で途切れた押下を含む）。誤った実装の patch（照合を identity だけに戻す、閉じを外す）を名指しの test が検出する。コメントの「3 key」を直す |
| S5-b | host の継ぎ目（候補 `PLAY_ENTRY_HOST_SEAM`） | 機構が host の型を 1 つも呼ばず、登録 1 つから全てを引いて、今の挙動が変わらないか（G3 の前半） | normal（公開面を足さず、assembly を跨がない） | S5-a の Phase D と、PR #260 の Phase D | 機構の 33 file が host の型の名前を含まない事を機械の検査にする。既存の test を変えずに通す（変える test は A1 が理由と一緒に列挙する）。bootstrap の合成を「規約の部分」と「host の値（map の path）」に分ける。batch の結果の file の形・環境変数の接頭辞・起動の key の定義を 1 か所にする。宣言ごとの固定 menu のうち `Play As`・`Verify Play` の 12 個を入口の選択へ吸収する（上位の program §4.3）。`Content/Build <宣言>` は host の menu として残す。`PlayerOverlayLaunch` の `SpringFull` の固定を登録の値にする |
| S5-c | 読み口・表示・明示の操作（候補 `PLAY_STATE_VIEWS`） | 経路・宣言・content の版・取得の出所・pin・選んだ base・cache の状態を 1 つの読み口が返し、窓と GameView が同じ物を表示し、拒む時に次の操作を言うか（G2） | normal | S5-b の Phase D | 読み口の全ての欄が少なくとも 1 つの表示に出る事を機械で確かめる。GameView の中で版を読める。cache の `Trim`・`Clear`・`Verify` と `Evict`・予算・根の解除を表示から呼べ、結果が `Busy`・`DeferredBusy` を含む（CONTENT_CACHE_STRATEGY §9.3）。拒む全ての理由に次の操作の文がある。互換な候補が無い時だけ Build を 1 回促す（D3・D7・M-04）。menu の root を 1 つにする。見た目・文言・配置は受け入れ条件にしない。大きければ A1 が読み口と表示に分ける |
| S5-d | Framework への移設と公開面（候補 `PLAY_ENTRY_RELOCATION`） | 入口が Framework にあり、SampleGame を参照しない host が登録 1 つで Play に入れ、SampleGame の挙動が変わらないか（G3） | high | S5-c の Phase D | SampleGame を参照しない fixture の host（宣言 1 つ、Scene 2 つ、SceneResourceMap）が、public の型だけで登録し、出口（§7 D-1）の経路で Play に入り、同じ読み口で由来を読む。`Materialization` と `Selection` の `InternalsVisibleTo` から `SampleGame.DependOnAll.Editor` が消え、contract-audit が戻りを検出する。SampleGame の 4 経路と streaming の case が非退行。public にするのは host が触る型（登録、読み口、record の読み、取得・pin・cache の明示の操作の呼び手）だけで、機構は internal のまま移す。asmdef の置き方、test の置き場、X7 の出力先を A1 が決める |
| S5-e | pin を書く道具と hook の例（候補 `PIN_WRITER_AND_HOOK`） | VCS を使う人と使わない人が同じ policy で動き、core が VCS を知らないままか（U7、D8） | normal | いつでも（C# の入口の置き場に依らない。依頼の file と pin の file の形と `tools/content-acquire-request.ps1` だけに依る） | pin の file を、他の entry を失わずに書く道具。未知の key の扱いを決める。pin を書いてから依頼を書く順を道具が守る。Editor を閉じたまま取得を済ませる batch の入口。hook から呼ぶ例 1 本（どの VCS かは §7 D-2）。Runtime と Framework の core が VCS を参照しない事を contract-audit の検査にする |

**README。** `README.md`「試す」の書き直しは、S5-c と S5-d の Phase D の harvest で行う（表示と menu が変わった時に、その手順が変わるため）。スライスにしない。別の機械で clone した人が止まる所（PowerShell 7、Unity の既定の path、path の予算、新しい checkout で書き換わる URP の asset）は入口の問題ではないので、この program の gate にしない。owner が新しい PC で止まった所を記録すれば、それを README の入力にする。

**スライスに入れない入力。** 付録の「片付け」は上位の program に残す。

## 6. 対象外

Android・iOS の Player と target の固定（S4-5）、検証済み content の CI の publish（U9）、X6（§3）、Workset と SVN の実装（§7 D-2）、Player の中の観測、Play の前の検査を軽くする事（owner の裁定を経る別の話）、別の機械での onboarding（§5 の README の段落）。

## 7. owner に返す判断

| ID | 判断 | 推奨 | 選ばない時に変わること |
|---|---|---|---|
| D-1 | S5-d の出口で何を保証するか | fixture の host が、実 Editor の Play で経路 Source と Built に入り由来を読める事。Built + open scenes と Built + local edits は、判定の EditMode の test と SampleGame の非退行で示す（機構は同じ code なので、fixture での実 Play を 4 経路に広げない） | 4 経路とも fixture の実 Play を求めるなら、fixture に上書きの build と編集の手順が要り、S5-d の検証が約 2 倍になる。出口を置かないなら、「入口は Framework」が SampleGame でしか確かめられない |
| D-2 | 上位の program の S5 の行の目的語「Workset checkout」をどうするか | Workset と SVN は S5 で作らない（code に無い。D8 のとおり VCS は任意の adapter で、手動の checkout と同じ policy で済む）。hook の例は、この repo で test できる git で 1 本作る | SVN の例を求めるなら、S5-e に SVN の環境と、何を checkout の単位にするかの定義が要る |
| D-3 | この文書の期限 | 2027-02-28。上位の program の期限（2026-12-31）は、S5 をこの文書へ分けた残り（S4 の未完の行）で判断する | — |

担当が決めた事（異議があればその項目だけ指してほしい）:

- この文書を S5 の program として上位の program から分ける。採用の後に上位の S5 の行を pointer にする。
- 順序は「継ぎ目 → 読み口と表示 → 移設」（§4）。
- X6 を S5 の前提にしない（§3）。
- 公開面は host が触る型だけにし、機構は internal のまま移す。取得・pin・cache の明示の操作の呼び手は公開面に入れる（機構の側の file は host の型を呼ばないので、host の知識を持ち込まずに出せる。入れないと host ごとに同じ規則を書き直す）。
- 表示は見た目・文言・配置を受け入れ条件にしない。
- README と onboarding はスライスにしない。

## 8. 未確認

- §2.1 の 40 行は型の名前の grep で数えた。compile して確かめていない。`using static`、反射、文字列による参照は拾えない。
- bootstrap の合成を Framework へ移した時に、Framework の中で `Materialization`・`Selection` の internal をどう使うか（Framework の中の `InternalsVisibleTo` か、合成の public の口か）は決めていない。S5-b と S5-d の A1。
- 上書きの build の port（`OverlayPorts`）が Framework の public だけで組めるかは、呼ぶ側の 4 行だけを読んだ。中身は読んでいない。組めなければ、D-1 の「local edits は SampleGame の非退行で示す」の範囲に残る。
- 機構に触れる test の file の数、S4 の未完の行（S4-3b-2、S4-4b-10、S4-4b-11、S4-4d）が同じ file を触るかは確かめていない。
- Unity も Player も動かしていない。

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
