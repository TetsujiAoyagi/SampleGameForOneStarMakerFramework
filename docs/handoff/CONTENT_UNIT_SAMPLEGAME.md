# SampleGame を単位に分けた revision で出して遊ぶ — S4-4b-5

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-5。HANDOFF 名は着手の時に決めると program にあり、本書で `CONTENT_UNIT_SAMPLEGAME` に決めた）
- status: `A`（A3 統合案。外部計画レビュー待ち。未凍結）
- branch: `claude/content-unit-samplegame`（`develop` の `9ed15527` から切った。PR の base は `develop`）
- implementation base commit: `9ed15527`（`develop`、2026-12-07。S4-4b-7 のマージの後）
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `normal`（program の行のまま。§2.3 の D-8 に理由）
- owner: root（依頼者）
- created: 2026-12-07
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md) §4「単位に分けた build」（SampleGame の宣言、SceneResource の定義の asset の持ち主）と「単位に分けた revision を出す入口」、[27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) §3（軸 B と配布の単位の関係）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位に分けた revision の供給元」（host の規約を SampleGame で満たした事実）、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7（起動の失敗の後始末）、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（SampleGame の単位の build と Play）、program §8 の S4-4b-5・S4-4b-8・S4-4b-9 の行・§5.3 の結論・§9.1 の利用者表
- Phase A snapshot の取得案内・状態: 不要（A3 凍結 script・機械向けの期待値 file を置かない。offline の軸の答えは test の結果と §5 の誤った実装の patch の検査、実機の軸の答えは §5 の case の record で、期待は本文の規則から判定 C が導く）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 不要（`risk: normal` で独立レビューと証拠の監査を省く。§5）
- 引継ぎ票:
  - 次の Phase・役割と作業: Phase A の A3 の外部計画レビュー（Draft PR の統合案を読む。1 巡目は全体）。その後、進行役が採否を §5.1 に記録し、owner の凍結の判断を受けて凍結版を commit する。
  - 読む範囲: 既定どおり（Phase A は全節）。
  - 必要な権限: なし（読むだけ）。
  - 停止規則: owner の凍結の前に Phase B へ入らない。
  - 引き渡さないもの: なし（外部計画レビューは本書と PR を読んでよい）。

### 実測の方法

- base `9ed15527` の main checkout（clean）で code と文書を読んだ。行数は `wc -l`。
- **実データの境界の検査（2026-12-07、Unity 6000.6.9f1、窓のある Editor の `eval`）:** Unity の build と test は使わず、製品の `SampleGameContentBuild` の materialize → 宣言の解決 → bootstrap の合成（reflection で private の 3 つを呼んだ）の後に、製品の `SceneResourceUnitLayout.Create` を 2 つの宣言（`spring-full`・`all-full`）と 2 つの境界の組で呼んだ。adapter の結果に加えて、planner の兄弟の検査（`SiblingAssetInClosure`）を、adapter と同じ folder の規則で持ち主を写した近似で数えた（`BuildUnitPlanner` の入力は Framework の internal の projection を通るので、近似は選んだ root の閉包と持ち主の単位の祖先関係だけを見た）。結果は §1 の現況と §2.2。asset は変えておらず、終了の後の `git status` は clean。
- 計画の入力: program §8 の S4-4b-5・S4-4b-6・S4-4b-7 の行、§5.3 の S4-4b-1〜S4-4b-7 の結論、「S4-4b-1 から移送した入力」の S4-4b-2 の (6)、「S4-4b-2 から移送した入力」の S4-4b-5 の (1)〜(4)、「S4-4b-3 から移送した入力」の S4-4b-5 の (1)〜(3) と CP-F4 の (2)、「S4-4b-4 から移送した入力」の S4-4b-5 の (1)〜(3)、「S4-4b-7 から移送した入力」の S4-4b-5 の (1)(2) と「次に判定 C で実機の case と誤った実装の patch の検査を使う行」の (1)〜(4)、§9.1 の基盤の表。
- 読んだ code（主な物）: `SceneResourceUnitLayout`（:106-230）、`BuildUnitPlanner.Plan`（:108-165）、`BuildUnitLayout`、`BuildGraphNode`（:58-116）、`SceneResourceContentMaterializer`（:183-184）、`SampleGameContentBuild.BuildUnchecked`・`Materialize`・`ComposeBootstrap`（:71-108、:224-247）、`SampleGameBootstrapContentComposer`（:28-29、:67）、`SampleGameBuildPurposes`、`SampleGameContentBatch`（終了コード :33-40、結果 file :71-75）、`ContentOriginSettings`（:28、:55-84）、`ContentUnitRelease`（:75-142）、`BuildContentCoordinator.Build`（:41-85）、`BuildContentUnits`（:115-150、:204-208）、`ContentUnitStartup.Install`（:300-366）・`FormatRegistered`（:368-374）、`AbstractApplicationInitializer`（:844-888、:1276-1291）、`PlayEntryInterceptor`（:172-193、:270）、`PlayEntryRecord.ObserveLog`（:288-320）、`TitleScene`（:69-93）、`SceneFlow.EnterInGame`、`tools/s43d-base-selection.ps1`（:94-130 の Play 中の `SceneDirector` への reflection）。

## 1. 目的と対象外

- 目的: Framework を使う実際の game の見本である SampleGame を、単位に分けた revision として取得元へ出せるようにし、開発者が Editor の Play ボタンを押すと、起動に要る単位だけを取って始まり、季節の世界へ入る時にその単位を取り足して遊べるようにする。単位の分け方は SampleGame の置き場（27 章の軸 B）と scene graph から機械で決め、開発者は asset ごとに単位を宣言しない。
- 利用者: SampleGame を Editor で遊ぶ・作る開発者（Play ボタンを押す）と、SampleGame の単位に分けた revision を出す開発者・CI（batch を呼ぶ）。
- 対象外:
  - 単位の base に手元の上書きを重ねる 2 つの経路（Built + local edits、Built + open scenes）を実データで通すこと、起動の組の大きさ、上書きだけが使う script の型（「S4-4b-4 から移送した入力」の S4-4b-5 の (1)〜(3)）: **S4-4b-8** へ分ける（§2.6）。
  - 単位の間で id が同じで bytes の違う shader の file を並べた時の描画（行の問いの後半）: **S4-4b-9** へ分ける（§2.6）。本スライスは実データの単位の間で同じ path・違う bytes の file の一覧を証拠に残し、S4-4b-9 の入力にする。
  - 追加の区間（native の登録と `GetRoots`）の所要の実測（「S4-4b-2 から移送した入力」の (3)）: **S4-4b-6** へ移す（待ちの実測と同じ行で測る。§2.6）。
  - 先読みと取得の並列（S4-4b-6）、HTTP の取得元（S4-3b-2）、Player（S4-5）、Domain Reload 有効。
  - Cell の粒度の単位（§2.3 の D-1）。27 章の軸 B の置き場そのものの変更と asset の移動。
  - Play の入口（候補の選び方・launcher）を Framework へ移すこと（program U11 の (an)）。
  - 版 1（単位に分けない目的 build）の batch・menu と、版 1 の Play の経路。
- 現況:
  - Framework には単位に分けた build・publish・版 2 の head・取得・起動・要求の時点の追加・出す入口（`ContentUnitRelease.Run`）が在る（§5.3 の S4-4b-1〜S4-4b-7）。どれも合成 fixture でだけ通した。SampleGame は単位を宣言していない（18 章 §4「SampleGame の宣言は単位を持たない」）。`SceneResourceUnitLayout.Create` の製品の呼び手は 0 件。
  - S4-4b-3・S4-4b-4 の実機の case は製品の initializer を `content:runtimeMode=addressables` で黙らせ、test が作った key で起動の関数を呼んだ。実際の Play ボタン → 製品の initializer の単位の分岐 → UICommon・SceneResourceMap・初回 Scene の通しは 1 度も走っていない。
  - **実データの境界の検査の結果（§0 の実測の方法）:** 境界 `{OutGameScene（bootstrap）, InGameScene（folder を明示）}` でも、それに季節の node（`Season_<季節>`、folder を明示）を足しても、`SceneResourceUnitLayout.Create` の issue は 0 件だった（`UnitFolderMissing`・`UnownedHostAsset`・`EmptyUnit` も無い）。兄弟の検査の近似で当たったのは 1 種類だけで、bootstrap の合成 root の SceneResourceMap（`Assets/OneStarMakerCommon/SceneMap/SceneResourceMap.asset`、common に入る）の閉包 458 件のうち、`Assets/SampleGame` の下の SceneResource の `.asset` 446 件が子の単位の folder の持ち物になる（`spring-full`・`all-full` とも、境界の組に依らず 446 件）。map は `_sceneResources` で全ての SceneResource を直接参照し、SceneResource は `_parent`・`_children` で SceneResource を直接参照する。SceneResource から Scene への参照は Addressables の GUID の文字列で、閉包に Scene は入らない。Scene の閉包どうしの兄弟の当たりは無かった（program の (6) の LightingData の 6 件は `Spring_Lighting` を境界にした時だけ当たり、`HpGauge` の項は実際は `ConfirmDialog` の folder が親 `HpGauge` の folder の下に無い形で、どちらも本スライスの境界では当たらない。`Seasons/Materials/` は 1 file（`DemoCellLit.mat`）を Full の payload 449 件中 432 件が参照する形で、`InGameScene` の folder の下なので祖先の持ち物になる）。
  - SampleGame の版 1 の batch（`SampleGameContentBatch`）は単位の無い経路で build → publish → head を行う。単位の revision を出す host の入口は無い。
- UC ごとの利用者の入力:

  | UC | 利用者が選ぶ・入れるもの（誰がいつ） | 機械が決めるもの | 目的からの正当化 |
  |---|---|---|---|
  | UC1 単位に分けた revision を出す | 宣言の名前（batch の引数 `-osmPurpose`、実行時。版 1 の batch と同じ入力） | 境界の node・bootstrap の node・単位の folder・host の root・Common の folder（D-1 の規則で宣言の plan と scene graph から導く。規則そのものは SampleGame の code の開発時の宣言で、node の段の 3 つの規則だけを持ち、asset ごとの宣言は無い）、mode（Full）、contentSet（宣言の名前）、artifacts root（今の規則） | 何を遊べる revision にするか（季節の組）は目的の「SampleGame を出す」の中身で、宣言の名前で選ぶ。単位の分け方は目的が「機械で決める」とする |
  | | 取得元の root（既存の設定 file `UserSettings/OSMContentOrigin.json` の `originRoot`、無ければ既定の `artifacts/bs2b/transport`） | head・索引・単位の置き場（`ContentUnitRelease` の規則） | 取得する側（Play の入口）と同じ設定を読むので、出す側だけの入力を足さない |
  | UC2 Play ボタンで遊ぶ | Play ボタンを押す（今の操作のまま）、遊ぶ中の操作（Title の開始、季節へ入る。今の game の操作のまま） | 候補の選び方（pin → 選んだ base の記録 → head）、取る単位（bootstrap の組と、要求された単位とその祖先） | 操作を増やさない（S4-4b-3 の入口のまま） |

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **境界の node:** 単位の名前になる scene graph の node（`SceneResourceUnitLayoutInput.BoundaryNodes`）。
- **定義の asset:** scene graph の node を定義する SceneResource の `.asset`（例 `Seasons/Spring/Cells/Spring_Cell_0_0/Spring_Cell_0_0.asset`）。27 章の軸 B で node の folder に同居する。
- **出す:** S4-4b-7 の `ContentUnitRelease.Run` の 1 回の呼び出し（build・publish・版 2 の head）。
- **季節に入る:** Title から Home を経て `InGameSession` へ切り替え、季節の Scene（`Season_<季節>` の子孫の node の Scene）が読まれること。

### 2.2 理想の形と根

- **理想:** host は「どの宣言を出すか」だけを選び、単位の分け方は置き場（軸 B）と scene graph から機械で決まる。開発者が Play ボタンを押すと、起動に要る物（UICommon・SceneResourceMap・初回 Scene）だけを取って始まり、遊ぶ中で要求した Scene の単位を取り足す。置き場の規約を破る asset は build の前に拒まれ続ける。
- **根 1（実測で見つけた唯一の衝突）:** 軸 B は定義の asset を node の folder に置くと決め（27 章 :248、World Workspace の作成もそこへ書く）、SceneResourceMap は全ての定義の asset を直接参照し、map は起動の時に直接読むので bootstrap の組（common）に要る。folder から持ち主を決める今の adapter は、定義の asset を子の単位の物と読み、common の root（map）の閉包に子の単位の物が入るので planner が拒む。置き場の規則（作る人がどこに置くか）と配布の規則（起動の時に読む索引がどこに要るか）が、定義の asset でだけ食い違っている。
- **根 2:** SampleGame には単位の宣言を作る code と、単位の revision を出す入口が無い。
- **根 3:** 製品の initializer の単位の分岐は実際の Play で走ったことが無く、起動の失敗の後始末（`ContentUnitStartup.Install` の close）は元の例外を失う。

### 2.3 設計の決定（担当が決めた物。理由つき）

- **D-1 SampleGame の境界は 3 段（common の下に `OutGameScene` と `InGameScene`、`InGameScene` の下に季節）。**
  - 境界の node: `OutGameScene`（bootstrap の node。folder は Full の payload の folder `Assets/SampleGame/OutGame`）、`InGameScene`（payload が無いので folder を `Assets/SampleGame/InGame` と明示）、`Season_<季節>`（folder を `Assets/SampleGame/InGame/InGameSession/Seasons/<季節>` と明示）。季節の境界は、宣言の plan が選んだ root のうち、その node の季節が `<季節>` である root を 1 つ以上持つ季節だけにする（選ばない季節を境界にすると `EmptyUnit` になる。宣言の季節の一覧を別に写さず plan から導く）。node の季節は版 1 の季節の選択と同じ関数で決める: `SeasonSceneTagPolicy` の季節の表（`Seasons`）と祖先から季節を探す `FindSeason`（今は private）を internal にして共有し、規則を 2 か所に書かない（A2 の AG-7）。
  - 版 1 の `bs4-spring-full` は版 1 の caller が `Bs4FixtureComposer` を重ねる fixture で、単位の batch はそれを重ねない（単位の batch の準備は版 1 の `BuildUnchecked` の compose なしと同じ）。
  - host の root は `Assets/SampleGame` 1 つ、Common の folder は `Assets/SampleGame/Common`。UICommon（`Assets/OneStarMaker/Scenes/UISystem/UIScene.unity`）と SceneResourceMap は host の root の外にあり、合成の root として common に入る（adapter の規則 (iv)）。
  - 結果の bootstrap の組は `{common, OutGameScene}`。Title・HpGauge・ConfirmDialog・OutGame の背景は `OutGameScene` の単位、PlayerScene・InGameUI・Result・`Seasons/Materials/` は `InGameScene` の単位、季節の Scene と Cell は季節の単位に入る。
  - 置き場: SampleGame の Editor（`SampleGame/DependOnAll/Editor/Build/SampleGameUnitLayout.cs`、新規）。`SampleGame.DependOnAll.Editor` の asmdef は `OneStarMaker.Build.Selection`・`Materialization`・`Content` を既に参照しているので、参照は足さない。
  - **Cell の粒度を採らない理由:** (1) 単位ごとに Unity の build が直列に 1 回走り、季節あたり約 110 の Cell で build の所要が単位の数に比例する。(2) LightingData を兄弟の Cell が参照する形（program の (6)）が当たり、bake の置き場は Unity が決めるので folder の移動で直せない。(3) 配布で利用者が待つ単位は「季節に入る」で、Cell ごとの取得の価値は先読みの policy（S4-4b-6）が決める問い。季節の粒度でも Scene の直接の参照の衝突は 0 件だった（§1）。
- **D-2 定義の asset の持ち主は common にする（Framework の adapter の規則 (vi)）。**
  - `BuildGraphNode` に任意の欄 `DefinitionAssetGuid`（`string?`。constructor の任意の引数 `definitionAssetGuid`、既定 null）を足す。constructor は null か 32 桁の小文字の 16 進だけを受け、それ以外は `ArgumentException`（大文字の GUID は持ち主の表の key と黙って一致しなくなる。A2 の AG-3）。summary を「Selection は解釈しない。Materialization の adapter のために定義の asset を運ぶ欄」と直す（今の summary は identity・親子・ロード種別・表現だけを持つと書く）。
  - `SceneResourceContentMaterializer` が map の各 SceneResource の main asset の GUID を入れる。materializer の `AssetDatabase` は gateway（internal の `IAssetDatabaseGateway`）経由なので、gateway に `string AssetPathOf(UnityEngine.Object)` を足し、Unity の実装は `AssetDatabase.GetAssetPath`、GUID は今の `PathToGuid` で求める。path が空（asset の無い SceneResource）か、その object が path の main asset でない時は null（規則が効かず planner が拒む側。A2 の AG-1）。
  - `SceneResourceUnitLayout.Create` は、(iii) で持ち主を決めた後に、graph の node の `DefinitionAssetGuid` を `common` で上書きする（規則 (vi)）。null の node は今のまま。remarks の (vi) に「定義の asset だけに効き、閉包の他の asset には効かない」「map は全ての定義の asset を直接参照するので、全ての単位の祖先である common にしか置けない」「adapter は `DefinitionAssetGuid` を node の定義の asset と信じる。host が別の asset の GUID を入れるとその asset が common に入るので、欄は materializer だけが入れる」と書く（A2 の AG-4・CX-13）。
  - 理由: 定義の asset は scene graph の索引の中身で、索引（map）が起動の時に直接読まれる限り、配布では common に置くしかない（祖先の単位にしか置けない直接の参照を、全ての単位の祖先である common が受ける）。定義の asset は小さい ScriptableObject で（実データで 446 件）、common に入っても他の単位の閉包を大きくしない。規則は SceneResource を知る adapter の中で閉じ、core の planner は変えない。
  - 採らない案: (a) 446 件の定義の asset を Common の folder へ動かす（27 章 :248 と World Workspace の作成の置き場に反し、Editor の移動が大量）。(b) host が map の閉包の GUID を common の持ち物として渡す入力を足す（map を使う全ての host が同じ code を書く。入力を増やす）。(c) bootstrap の root の閉包を兄弟の検査から外す（定義の asset 以外の置き場の誤りも黙って通る）。
  - 失敗の側（fail-closed）を保つ: 規則は定義の asset の GUID だけに効く。common の root の閉包に定義の asset でない子の単位の asset があれば、今どおり `SiblingAssetInClosure` で拒む（I1）。composer が snapshot を作り直す時に graph を作り直す経路があれば欄が落ち、規則が効かず planner が拒む（黙って誤った単位に入らない）。今の composer（`SampleGameBootstrapContentComposer`、`Bs4FixtureComposer`）は `snapshot.Graph` をそのまま渡し、graph は serialize されないので preflight の bytes も変わらない（A2 の AG-3 が確かめた）。欄を snapshot の別の表でなく node に置いたのは、composer の引数で落ちないため。
- **D-3 SampleGame の単位の revision を出す batch は新しい class 1 つ（`SampleGameUnitReleaseBatch`）。**
  - 入口: `SampleGameUnitReleaseBatch.Run()`（`-executeMethod`、引数 `-osmPurpose <宣言名>`）。流れは materialize → 宣言の解決 → bootstrap の合成（版 1 の `BuildUnchecked` と同じ 3 つの関数を共有し、写さない）→ `SampleGameUnitLayout` → 単位の `BuildContentRequest`（Full、contentSet は宣言の名前、artifacts root は今の `ArtifactsRoot`）→ `ContentUnitRelease.Run(request, 取得元の root)`。取得元の root は `ContentOriginSettings.ResolveRoot`（Play の入口と同じ設定 file と既定）。
  - 終了コードは版 1 の `SampleGameContentBatch` の public の定数を参照し（値を写さない。A2 の AG-8）、0 `Released`、2 引数の誤りと `Rejected`、3 宣言の選択の失敗と layout の issue（release を呼ばない）、4 `BuildFailed`、5 `PublishFailed`、6 `HeadFailed`、1 それ以外の例外。結果 file は `artifacts/bs2b/batch/last-unit-result.json`（版 1 の `last-result.json` は `VerifyPlayLauncher` が読む形なので共有しない）。結果 file は状態・理由・revision・索引の digest・head の path・単位の名前の列・layout の issue を持ち、書き方は単位の batch の中に持つ（形が版 1 と違う）。
  - test のための注入（A2 の AG-2・CX-12）: 差し替える段は `AssetDatabase` が要る所と Unity の build だけにする。internal の `Stages` は 2 つの関数を持つ: **準備**（宣言 → plan・snapshot・requirements。materialize・解決・合成で、既定は `SampleGameContentBuild` の 3 つの関数）と **release**（既定は `ContentUnitRelease.Run`）。`SampleGameUnitLayout` の呼び出し、単位の `BuildContentRequest` の組み立て、取得元の root の解決（`ContentOriginSettings.ResolveRoot(settingsPath, defaultRoot)`）、終了コードの写し、結果 file の書き込みは注入しない core に置く。core は値として、設定 file の path・artifacts root・結果 file の directory を受け、public の `Run()` はそれぞれ製品の値（`UserSettings/OSMContentOrigin.json`、`ArtifactsRoot`、`artifacts/bs2b/batch`）と `Stages.Default` を渡すだけにする。test は run の root に、既定と違う `originRoot` を持つ設定 file を書き、checkout の `UserSettings` と `artifacts/bs2b/batch` に触れない。`Released` の test では準備の段が `SampleGameUnitLayout` の通る合成の graph と plan を返す（この負担は test の側に置く）。
  - 宣言の選択の失敗の例外から合成までの前半（`BuildUnchecked` の :76-85 の 10 行程度）は単位の batch の準備の既定にもう 1 つできる。版 1 の file を変えないために重複を許す（AG-8）。
  - 版 1 の batch（`SampleGameContentBatch`）は変えない。menu は置かない: 版 1 でも publish は batch だけが行い（menu は publish しない Incremental）、出す操作の利用者（開発者・CI）は batch を呼ぶ。
  - **同じ workspace の直列化（「S4-4b-7 から移送した入力」の S4-4b-5 の (2)）は仕組みを足さない。** 理由: (a) Unity は同じ project を 2 つの process で開かない（batch は Editor が閉じている時だけ走る）。(b) artifacts root は checkout ごと（`<checkout>/artifacts/bs2b`）で、別の checkout の build は別の workspace を使う。(c) batch の入口は main thread で同期に走り、遅延の呼び出し（`delayCall`）を使わない。この 3 つが崩れる変更（遅延の呼び出し、checkout をまたぐ artifacts root）を入れる時に lock を決める（18 章の「並んだ呼び出し」に SampleGame の根拠を足す）。取得元の root の別名（junction）は SampleGame の設定が持たない（今の設定は絶対 path の文字列だけ）ので扱わない。
- **D-4 単位の起動の後始末で元の例外を保つ（「S4-4b-3 から移送した入力」の S4-4b-5 の (2)）。** `ContentUnitStartup.Install` の 2 つの catch（install の失敗の後の `session.CloseAsync`、供給の作成・付けの失敗の後の `CloseContentDirectoryAsync`）で、close が例外を投げても `Debug.LogError` で close の失敗を 1 行残し、元の例外をそのまま投げ直す（目的 build の経路の `AbstractApplicationInitializer` :880-888 と同じ形）。2 つの catch はどちらも `onInstalled` の前なので、initializer が同じ session を二重に close する経路は生まれない（A2 の AG-5）。`Install` の remarks の「ここで close の失敗を扱う口を作らない」は上書きの段 (2) の話なので「(2) の段に限る」と直す。所有・再試行の契約（残った登録の片付け）は U11 の (ao) のまま変えない（供給の catch で close が投げた時に `AssetManagement` に directory が残るのは base と同じで、Play の停止が拾う）。
- **D-5 実際の Play ボタンの検証は窓のある Editor の scenario で行う。** batch の test では Play の入口が素通りする（`PlayEntryInterceptor` :270）ので、製品の initializer の単位の分岐を通す唯一の経路として、§9.1 の基盤の窓のある Editor の adapter で `EditorApplication.EnterPlaymode()` を送る（S4-3d の driver と同じ形）。観測は製品を変えずに読む: Editor.log の起動の行（`FormatRegistered`、`[AppInit] Bootstrap UICommon: source=`、`[AppInit] Bootstrap SceneResourceMap: source=`）、Play 中の `SceneDirector.GetContentLoadRecord`（S4-3a・S4-3d と同じ reflection）、initializer の session の `VerifiedUnits.UnitNames`（reflection の読み）、cache の installed の単位、log の種類。record の欄は足さない（観測の口が足りるので host を変えない）。
  - **installed の単位の読み方（A2 の CX-1）:** `ContentCacheStore.ReadUnitStates`（`ContentCacheStore.Units.cs` :57-71）と同じ規則で、索引の各単位について `RevisionRoot(contentSet, 単位の identity)/receipt.json` の `manifestSha256`・target が索引の値と一致するかを見て、4 つの単位の真偽を全て記録する（読む eval で internal の `ReadUnitStates` を reflection で呼んでよい）。`VerifyInstalledSet(null)`（bootstrap の組だけを検証して名前を返す）と cache の directory の一覧（取得は全単位の記録の写しを置くので 4 単位が見える）は使わない。
  - **候補の identity（A2 の CX-2）:** 単位の供給元の候補は、`ProviderId` が `registered-content-units`（`RegisteredUnitsProvider.UnitsId`）、`SourceKind` が content directory、`Identity.Revision` が単位の identity（`<revision>.u.<単位>`）、`Identity.Digest` がその単位の `manifestSha256`、`Facts` の `UnitRevisionIndexSha256` が索引の digest である。AC はこの literal で書く。
  - **log の種類（A2 の CX-3）:** Editor.log の行は種類を持たず、正常な行にも `errors=0` が出る。driver は `EnterPlaymode` を送る前に、送る eval で `Application.logMessageReceived` の記録器を AppDomain の data に置き（検証の道具。製品は変えない。Domain Reload 無効なので Play をまたいで残る）、（時刻、`LogType`、先頭行）を集める。区間ごとに `Error`・`Exception`・`Assert` を数える。
- **D-6 季節に入る操作は game の今の流れを driver が呼ぶ。** Play 中の eval で、Title の開始と同じ `SceneController.SwitchScene(Title → HomeScene)` と `SceneFlow.EnterInGame` と同じ `SwitchScene(OutGameScene → InGameSession)` を reflection で呼ぶ（`SceneDirector` は `ISceneController` を実装する。S4-3d の driver が `SceneDirector.AddScene` を呼ぶのと同じ種類の操作）。初めの季節は Spring（`SessionSeasonController`）、`Spring_Lighting` は NecessaryAlways で季節に入ると読まれる（A2 の CX の確かめ）。この経路で季節に入れることの疎通は未確認（§5 の未知の操作経路）。
  - **「届いた」の判定子（A2 の CX-4）:** 2 つの `SwitchScene` を呼べて、`SceneDirector.IsSceneStable("HomeScene")` と `IsSceneStable("InGameSession")` が読み直しの上限（各 120 秒）の内に真になったら操作は届いた。届いた後に AC-P3 の観測が否定されれば「成り立たない」。上限の内に真にならない時、または `SwitchScene` を呼べない時は「分からない」（NO-GO）で、B 適応で game の経路の呼び方を選び直す。`AddScene("Spring_Lighting")` を直接送る経路は、要求の時点の追加が実データで動くかの補助の観測にだけ使い、S4 を成り立つにしない（届かない原因が単位の不足による読みの失敗でも、直接の要求は季節の単位を取って通るので、問いを薄める）。
- **D-7 測って記録する項目（合否に使わず、証拠に残すことを受け入れ条件にする）:** (a) 子の単位の root の閉包に祖先の単位の root の asset が入る形の件数と一覧（「S4-4b-2 から移送した入力」の (1)。build で拒むかの判断の入力。判断は program の後続の入力に書く）。(b) 単位の間で同じ相対 path・違う SHA-256 の file の一覧（同 (2)。S4-4b-9 の入力）。(c) 単位ごとの build の所要と file の bytes。どれも出した revision の `units.json`・各単位の `transport.json` から offline に数える。
- **D-8 risk は `normal`。** Framework の公開の型に任意の欄を 1 つ足し（`BuildGraphNode.DefinitionAssetGuid`）、adapter の規則を 1 つ足し、起動の後始末の log を足すが、状態・寿命・並行処理・asmdef の依存を変えない。adapter の規則は定義の asset にだけ効き、他の asset の拒否を緩めない（I1 を受け入れ条件で確かめる）。SampleGame の変更は新しい入口と宣言の導出で、版 1 の経路を変えない。

### 2.4 このスライスの問いと、進める最低条件

- **このスライスが答える問い:** SampleGame の単位の分け方を置き場と scene graph から機械で決め、SampleGame の batch から Unity の実 build で単位の revision を出し、実際の Play ボタンで製品の initializer の単位の分岐から起動して、起動に要る単位だけで Title まで進み、季節に入る時に季節の単位を取り足して遊べるか。
- **不変条件:**
  - **I1 置き場の誤りを黙って通さない。** 定義の asset でない asset が、それを閉包に持つ root の単位の祖先でない単位の folder にあれば、今どおり build の前に拒む（`SiblingAssetInClosure`）。崩しうる経路: 規則 (vi) を「common の root の閉包の asset は全て common」と広く書く、定義の asset の判定を folder や拡張子で近似する（`.asset` の全てを common にする）、`DefinitionAssetGuid` を map の閉包の全ての GUID から作る。探索した境界: adapter の (iii)・(iv) と planner の兄弟の検査。planner は変えない。
  - **I2 版 1 の経路を変えない。** `SampleGameContentBatch` の流れ・終了コード・結果 file、`SampleGameContentBuild` の menu と `BuildUnchecked`、版 1 の Play の経路、`SceneResourceUnitLayout` の (i)〜(v) の結果（`DefinitionAssetGuid` が null の node だけの snapshot）は今と同じ。崩しうる経路: 共有する 3 つの関数を単位の都合で変える、版 1 の結果 file を上書きする、materializer の欄の追加で graph の他の欄・順を変える。
  - **I3 起動の失敗の元の例外を失わない。** 単位の起動の install か供給の段が失敗し、その後始末の close も失敗した時、`Install` が投げるのは元の例外で、close の失敗は Error の log に残る。崩しうる経路: close を catch の中でそのまま await する（今の形）、close の例外を握って log しない、元の例外を包み直して型を変える。
  - **I4 Play の前に取るのは起動に要る単位だけ。** Play ボタンで起動した時点で、cache に installed の単位は bootstrap の組 `{common, OutGameScene}` だけで、季節と `InGameScene` の単位は季節に入る要求の時点で取られる。崩しうる経路: 入口が全単位を取る、SampleGame の宣言が bootstrap の node を `InGameScene` か季節にする、定義の asset の規則が季節の Scene まで common に入れる（common が大きくなり、季節の単位が空になる）。
- **成立条件:**
  - **S1 宣言が通る:** SampleGame の全ての宣言（`SampleGameBuildPurposes.All`）で、D-1 の境界の導出と D-2 の規則の下で `SceneResourceUnitLayout.Create` の issue が 0 件、`spring-full`・`all-full` で単位の build の計画（planner）が通る。
  - **S2 出せる:** `SampleGameUnitReleaseBatch.Run` を `spring-full` で Unity の実 build で 1 回呼ぶと終了コード 0（`Released`）で、取得元の root に 4 つの単位（`common`・`OutGameScene`・`InGameScene`・`Season_Spring`）と索引と版 2 の head が在る。
  - **S3 Play ボタンで起動する:** 実際の Play ボタンで、製品の initializer が単位の分岐で bootstrap の組を登録し、UICommon・SceneResourceMap・Title をその revision から読み、Error の log が無い。
  - **S4 季節に入れる:** 同じ Play の中で季節に入ると、`InGameScene` と `Season_Spring` の単位が取られて登録され、季節の Scene がその revision から読まれ、Error の log が無い。
  - **S5 測った:** D-7 の (a)〜(c) が証拠に在る。

### 2.5 受け入れ条件

軸は 5 つ: **L**（宣言と置き場。offline）、**R**（出す入口。offline と実 build）、**S**（起動の後始末。offline）、**P**（Play ボタン。実機）、**M**（測定。実機の出力から offline）。offline の小項目は §5 の表で test の完全名を結ぶ。

- **AC-L1（I1、S1。Framework）** 合成の snapshot で、common に入る root（合成の root）の閉包に次を置く（A2 の CX-6）。(1) 子の単位の folder にある定義の asset（その node の `DefinitionAssetGuid` に一致し、file の名前は node の identity と違う任意の名前）。(2) 同じ folder にある、定義の asset でない ScriptableObject の `.asset`。(3) 同じ folder にある、どの node の `DefinitionAssetGuid` でもない SceneResource 型の `.asset`。(4) 同じ folder にある、名前が子の node の identity と同じ `<identity>.asset` で GUID が `DefinitionAssetGuid` と違う asset。(1) だけの時、`Create` の issue は 0 件で `AssetOwners` の (1) の GUID は `common`、planner は通る。(1) に (2)・(3)・(4) のどれか 1 つを足した 3 件では、planner はその path で `SiblingAssetInClosure` を返す。`DefinitionAssetGuid` が全て null の snapshot の結果は今の `SceneResourceUnitLayoutTests` の期待のまま。`BuildGraphNode` の constructor は大文字・32 桁でない `definitionAssetGuid` を `ArgumentException` で拒む。失敗例: 規則を外す実装は (1) で拒む。規則を閉包全体・`.asset` の拡張子・SceneResource の型・file の名前で近似する実装は (2)・(3)・(4) のどれかを通す。
- **AC-L1b（S1。Framework）** materializer の test（今の `SceneResourceContentMaterializerTests` の fake の gateway）で、gateway が返す path の main asset の SceneResource の node に GUID が入り、path が空の SceneResource（`CreateInstance` で作った asset の無い物）の node は null。
- **AC-L2（S1、I1）** 実データ（`SampleGameContentBuild` の materialize）の graph の全ての node の `DefinitionAssetGuid` が、test が `AssetDatabase` で map の `_sceneResources` から独立に求めた「その identity の SceneResource の asset の GUID」と等しい（製品の materializer の値を期待に使わない）。
- **AC-L3（S1、I4）** `SampleGameBuildPurposes.All` の全ての宣言で、単位の batch の準備の既定の段と `SampleGameUnitLayout` の結果の issue が 0 件。`spring-full` と `all-full` で、単位の batch の core が組んだ request（test が request を組まない。A2 の CX-10）を、build だけを fake の adapter（SampleGame の test が自前で持つ。既存の `BuildContentUnitsTests.UnitAdapter` は別の test の assembly で使えない。A2 の AG-6）にした coordinator へ渡すと計画が通り（`BuildFailed` でない）。artifacts root は coordinator が許す `TestResults/bs3-fixture` の下の短い一意の root にして test の終わりに片付ける（Full は単位の workspace を消し、fake の adapter は workspace に manifest と metadata を作る）。実データの閉包を build の前後で hash するので所要が長い。materialize は fixture で 1 回にし、所要を Phase B が §6 に記録する。その `units.json` の単位の集合と bootstrap の組と root の割り当てが次の期待と等しい。期待は 27 章 §3 の置き場の木から test の literal で書く（製品の導出を使わない）: 単位 `spring-full` は `{common, OutGameScene, InGameScene, Season_Spring}`、`all-full` は加えて `Season_Autumn`・`Season_Summer`・`Season_Winter`。bootstrap の組は `{common, OutGameScene}`。`samplegame:bootstrap:uicommon` と `samplegame:bootstrap:scene-resource-map` は `common`、`Title`・`HpGauge`・`ConfirmDialog` は `OutGameScene`、`PlayerScene` は `InGameScene`、`Spring_Cell_0_0` と `Spring_Lighting` は `Season_Spring`（`all-full` では加えて `Summer_Cell_0_0` が `Season_Summer`）。定義の asset（graph の全ての node の `DefinitionAssetGuid`）の持ち主は `common`。失敗例: 季節を宣言から写さず 4 つとも境界にする実装は `spring-full` で `EmptyUnit`。bootstrap の node を誤る実装は bootstrap の組が違う。
- **AC-L4（S3 の前提、13 章 (a)(b)）** AC-L3 の `spring-full` の `units.json` で、(a) UICommon・map・初回 Scene（`Title`）の root が bootstrap の組の単位にある、(b) 付随 asset の root（候補の `Owner` が node の物）が、その node の Scene の単位かその祖先の単位にある。
- **AC-R1（S2、I2）** `SampleGameUnitReleaseBatch` の core（D-3 の値の注入）の終了コードの写し: 注入した release の関数が `Released`・`Rejected`・`BuildFailed`・`PublishFailed`・`HeadFailed` を返す 5 件と例外を投げる 1 件で、終了コードが D-3 の値。layout の issue がある時（準備の段が `SampleGameUnitLayout` の拒む graph を返す）は終了コード 3 で、release の関数の呼び出しは 0 回。`Released` の時、release の関数に渡った request は `Units` が null でなく、bootstrap の単位が `OutGameScene`、`Mode` が `Full`、contentSet が宣言の名前で、取得元の root は test が run の root に書いた設定 file の `originRoot`（既定の `artifacts/bs2b/transport` と違う値）。結果 file は注入した directory の `last-unit-result.json` に書かれ、同じ directory に置いた `last-result.json` は呼び出しの前の bytes と最終書き込み時刻のまま。`-osmPurpose` が無い・知らない宣言は 2。失敗例: 版 1 の `BuildUnchecked`（単位なし）の request を渡す実装は `Units` が null。取得元の root を固定する実装は設定 file の値と違う。
- **AC-R2（I2）** 既存の `SampleGameContentBatchTests`・`SceneResourceUnitLayoutTests`・`BuildContentUnitsTests`・`ContentUnitReleaseTests` が今の期待のまま通る（判定必須の全回帰で読む）。`SampleGameContentBatch.cs` は Phase B の差分に無い。
- **AC-S1（I3）** `ContentUnitStartup.Install` で (a) install の段の失敗（`ContentUnitStartupInstallTests` の `OtherPort` の形）と unregister の失敗（fixture の native の `FailUnregisterCount`）を重ねると、`Install` が投げる例外は install の段の元の例外そのもの（`Is.SameAs`）で、`Install` が投げた時点で close が試みられている（fixture の unregister の試行の回数が増えている。close を待たずに投げっぱなしにする形を殺す）、`LogType.Error` の log に close の失敗が 1 行ある（`LogAssert.Expect(LogType.Error, …)`）。(b) 供給の段の失敗（`SupplyCalls.Throw` の形）と close の失敗を重ねても同じ（A2 の CX-11）。(c) close が成功する単独の失敗は今の test の期待のまま。test は終わりに fixture の登録を片付け、後続の test へ残さない（program の「S4-4b-7 から移送した入力」の判定 C の運用の (3)）。失敗例: 今の形（catch の中で close を await）は (a)(b) で close の例外が出る。
- **AC-P1（S2）** 実機の case E1（§5）: `SampleGameUnitReleaseBatch.Run`（`spring-full`、run ごとの取得元の root）の終了コードが 0、結果 file の状態が `Released`、取得元の root の版 2 の head の JSON を driver が読んだ revision と `manifestSha256` が結果 file の revision・索引の digest と等しく、driver が `<root>/<revision>/revision.json` の bytes から求めた SHA-256 とも等しい（driver は製品の型を参照しない。A2 の CX-15）。索引の単位の名前の集合が `{common, OutGameScene, InGameScene, Season_Spring}`。
- **AC-P2（S3、I4）** 実機の case E2: 窓のある Editor で、§5 の共通の初期状態（経路 Built、RunPurpose `spring-full`、pin の file なし、空の Scene（保存していない新しい Scene）だけを開く）から、取得の internal の口で E1 の revision を取り、Play ボタン（`EnterPlaymode`）で Play に入る。区間は「`EnterPlaymode` を送った時の Editor.log の offset と log の記録器の時刻から、Title の記録が取れた時まで」（A2 の CX-8）。
  - (a) 取得の完了の後、`EnterPlaymode` を送る前に、installed の単位の真偽（D-5 の読み方、索引の順）が `common`・`OutGameScene` で真、`InGameScene`・`Season_Spring` で偽。
  - (b) 区間の Editor.log に `from=units bootstrap=` の行がちょうど 1 行あり、名前の集合が `{common, OutGameScene}`、`identity=` が E1 の revision。区間に `[AppInit] Bootstrap UICommon: source=` と `[AppInit] Bootstrap SceneResourceMap: source=` の行が各 1 行あり、content directory からの読みを示す（値の形は Phase B が動作確認で写し、判定 C は凍結版の本文と §6 に写した形で読む）。
  - (c) 入口の record の `policy.route` が `Built`、`contentForm` が単位（`units`）。
  - (d) `GetContentLoadRecord("Title")` の候補が D-5 の literal: `ProviderId` が `registered-content-units`、`Identity.Revision` が `<E1 の revision>.u.OutGameScene`、`Identity.Digest` が E1 の索引の `OutGameScene` の `manifestSha256`、`Facts` の `UnitRevisionIndexSha256` が E1 の索引の digest。
  - (e) 区間の log の記録器の `Error`・`Exception`・`Assert` が 0（§5 の除外の 1 句を除く）。
  - (f) Title の記録が取れた時点で、`VerifiedUnits.UnitNames` が `{common, OutGameScene}` で、installed の単位の真偽が (a) と同じ（季節に入る前に `InGameScene` を取る経路を殺す。A2 の CX-7）。
- **AC-P3（S4、I4）** 実機の case E3: E2 の Play の中で季節に入る（D-6）。区間は「1 つ目の `SwitchScene` を送った時から下の観測まで」。操作が届いたかは D-6 の判定子で決め、届かなければ「分からない」。届いた後に:
  - (a) initializer の session の `VerifiedUnits.UnitNames` が `{common, OutGameScene, InGameScene, Season_Spring}`。
  - (b) installed の単位の真偽が 4 つとも真。
  - (c) `GetContentLoadRecord("Spring_Lighting")` の候補が D-5 の literal で、`Identity.Revision` が `<E1 の revision>.u.Season_Spring`、`Identity.Digest` が E1 の索引の `Season_Spring` の `manifestSha256`、`Facts` の `UnitRevisionIndexSha256` が E1 の索引の digest。記録は上限 120 秒まで読み直し、上限を切れたら「成り立たない」（操作は届いており、季節の Scene が読まれていない）。
  - (d) 区間の log の記録器の `Error`・`Exception`・`Assert` が 0（除外の 1 句を除く）。
  - E4: `ExitPlaymode` を送ってから Editor の Play の状態が止まるまでの区間の log の記録器の `Error`・`Exception`・`Assert` が 0。
- **AC-M1（S5）** D-7 の (a)〜(c) の数と一覧が evidence bundle に在る（E1 の出力から case か判定 C の script が数える。数の大小は合否にしない）。
- **AC-X1（機械検査）** `contract-audit`・`docs-audit` が通り、新しい・編集した `.cs` の先頭に `#nullable enable`、`record` なし、Runtime の asmdef に `UnityEditor` なし、asmdef の参照の追加なし、新しい file の path が `tools/path-budget.json` の予算に収まる。Phase B の commit が変える file は §3 の責務マップの file だけ。`SampleGameContentBuild.cs` と `SeasonSceneTagPolicy.cs` の差分は `private` → `internal` の修飾子だけ（A2 の CX-14）。`SampleGameContentBatch.cs` は差分に無い。

### 2.6 スライス分割の判断（A1 の終わり）

- 契機: 高リスクではないが実データの初回の実機スライスで、独立して失敗しうる未知が複数ある（実データの宣言が通るか、実 build で出せるか、製品の initializer の単位の分岐が実際の Play で通るか、上書きの 2 経路が実データで通るか、同じ id で bytes の違う shader が描画を壊すか）。受け入れ条件に別の問いの判定に使う物が混じる（描画）。
- 判断: 分ける。本スライスは「出して、Play ボタンで起動し、季節に入る」（S1〜S4）までを持つ。
  - **S4-4b-8（新しい行）:** 単位の base に上書きを重ねる 2 経路（Built + local edits、Built + open scenes）を実データで Play ボタンから通す、起動の組の大きさ、上書きだけが使う script の型（「S4-4b-4 から移送した入力」の S4-4b-5 の (1)〜(3) を移す）。上書きは本スライスの「単位の revision で起動できる」の上に重なる別の未知で、`Prepare` が SampleGame の SceneResourceMap を読む経路と複製の付随 asset の直接の読み（`EntryMissing` になりうる）を持つ。本スライスの Play が通らないと上書きの失敗の原因を分けられない。開始の条件は S4-4b-5 の Phase D の後。
  - **S4-4b-9（新しい行）:** 単位の間で id が同じで bytes の違う shader の file を並べた時の描画（行の問いの後半）。描画は graphics device が要り（今の基盤は `-nographics`）、正しい描画の期待（何と比べるか）と Editor の Play で shader が単位の bytes から読まれるかが未確認で、起動と取得の問いと独立に失敗しうる。本スライスの AC-M1 の (b)（同じ path・違う bytes の一覧）を入力にする。開始の条件は S4-4b-5 の Phase D の後。
  - **S4-4b-6 へ移す:** 「S4-4b-2 から移送した入力」の S4-4b-5 の (3)（追加の区間の所要）。製品に時間の口が無く、測る経路（Framework の計測か driver の包み）を決めるのは待ちの実測と同じ問い。
- program の割り当ての変更: 上の 2 行を §8 に足し、移送の項の受領先を書き換える。提供する機能・保証・優先順は変えない移し替えなので担当が決め、program を同じ変更で直す。
- 判定 C の運用の項（「S4-4b-3 から移送した入力」の CP-F4 の (2)、「S4-4b-7 から移送した入力」の判定 C の運用の (1)〜(4)）を §5 の判定 C の手順に取り込む。

### 2.7 判定定義と停止規則

判定 C の答えは軸ごとに 3 つ: **成り立つ**、**成り立たない**（NO-GO。戻り先は B）、**分からない**（証拠不足。NO-GO で、設計の答えにしない）。

| 軸 | 成り立つ | 成り立たない | 分からない（証拠不足） | 分からない時の出口 |
|---|---|---|---|---|
| L・R（offline）・S | AC の小項目ごとに §5 の表が test の完全名を結び、全 EditMode 回帰の XML でその test が `Passed`。小項目に名指しした M の patch を当てると名指しの test が赤（名指しの test が XML で `Failed` で、その test の assert の行に失敗がある） | 小項目の test が `Failed`（既知の受容の条件に当たらない失敗は全て含む） | 小項目に test が無い・XML に無い・`Passed` でない（`Inconclusive`・`Skipped`・`Ignored`）。名指しの M の patch で名指しの test が赤にならない。**M の patch が compile できない・当たらない・名指しの test が XML に無い時は赤と読まず「分からない」とし、判定 C が patch を書き直して取り直す**（A2 の CX-5） | B に戻して test を足すか強める（patch の不成立は判定 C が書き直す） |
| P（実機） | E1〜E4 の record と Editor.log と log の記録器と保存した出力が AC-P1〜P3 の全ての小項目を満たす | 小項目のどれかが観測で否定される（例: Play の前に季節の単位が installed、`from=units` の行が無い、Title の候補が単位の供給元でない、Error の記録がある）。季節に入る操作が届いた後（D-6 の判定子）に AC-P3 の観測が否定される | case が走っていない・record か区間が無い・観測が空（記録が取れない）。季節に入る操作が届かない（D-6 の判定子が上限の内に真にならない・`SwitchScene` を呼べない）。`AddScene` の直接の要求の観測だけでは S4 を成り立つにしない | 判定 C の実行担当が取り直す。操作が届かない時は B に戻して呼び方を選び直す（B 適応） |
| M | AC-M1 の 3 つが在る | — | 無い | 判定 C が出力から数える |
| 構造（D-1〜D-4 の形。規則 (vi) が `DefinitionAssetGuid` だけに効くこと、public の `Run()` が `Stages.Default` に委ねるだけであること、版 1 の batch が差分に無いこと、`Install` の 2 つの catch の形） | 発見 C の構造レビューで責務マップと一致 | 一致しない | 構造レビューの記録が無い | 発見 C を取る |
| 機械検査（AC-X1） | 通る | 違反 | 走っていない・出力が無い | 走らせる |

- **GO:** 全ての軸が「成り立つ」。**NO-GO:** どれかの軸が「成り立たない」か「分からない」。判定 C の結論には、軸ごとの答えと、NO-GO なら理由の種類を書く。
- XML が完成していれば、その後の Unity の終了の stall は答えを変えない（[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)。止めた run も証拠に入れる）。実 build の batch の process の終了の stall も同じで、結果 file と出力が揃っていれば答えを変えない。
- **停止規則:** 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

### 2.8 ここでは答えない問いと所有する後続

- 上書きの 2 経路の実データの Play、起動の組の大きさ、上書きだけが使う script の型: **S4-4b-8**（§2.6）。
- 同じ id で bytes の違う shader の描画: **S4-4b-9**（§2.6）。
- 追加の区間の所要、先読みと取得の並列: **S4-4b-6**。
- 子の単位が祖先の root の asset を直接参照する形を build で拒むか: 本スライスは数と一覧を測る（D-7 の (a)）。拒むかの判断は Phase D で program の後続の入力に書き、所有の行は数を見て決める（判断を受け入れ条件にしない）。
- 起動の失敗の後に残った登録の片付けと再試行（所有の契約）: U11 の (ao) のまま。
- Play の入口を Framework へ移すこと: U11 の (an) のまま。
- 同じ workspace の直列化の仕組み: 作らない（D-3。前提が崩れる変更の時に決める）。

### 2.9 owner の裁定を待つ項目

なし（D-1〜D-8、risk、分割と program の移し替えは担当が決めた。owner には凍結の時に全体の承認だけを求める）。

### 2.10 本文へ転記した実装制約

- 依存は Game → Framework の一方向。SampleGame の Editor から Framework の Editor の public・internal（`InternalsVisibleTo` がある物だけ）を呼ぶ。asmdef の参照を足さない。
- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable`。`record` を使わない。Editor の code（`UnityEditor`）を Runtime の asmdef に置かない（D-4 の変更は Runtime の `ContentUnitStartup` で、`Debug.LogError` は `UnityEngine`）。
- 公開 API の log の抽象は `ILogger<T>`。D-4 の log は今の起動の経路と同じ `Debug.LogError`（公開 API の面を変えない）。
- test で `Task.Delay`・`Thread.Sleep` を使わない。
- Unity の偽 null: 破棄されうる `UnityEngine.Object`（map、SceneResource）に `?.`・`??`・`is null` を使わない。
- path の予算: 新しい file の repo 相対 path と、単位の出力の path（`<revision>.u.Season_Spring` 等）が `tools/path-budget.json` の予算と Harness README の注意に収まること。
- Scene・Prefab・SceneResource・map の asset を変えない（D-2 で移動しない）。Editor の操作で asset を Dirty にしたら戻す。
- Unity の test と build は Phase C（判定 C）が流す。Phase B は T1（§5 の起点 filter）を流してよい（A3 で起点 filter を凍結する）。実機の case の実行は動作確認と判定 C。
- 参照 0 を削除理由にしない。

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Selection/Model/BuildGraphNode.cs` | graph の node の値に定義の asset の GUID を運ぶ欄を足す（Selection は解釈しない） | 定義の asset を graph が運ぶ | 値（不変） | 今のまま（`noEngineReferences` のまま） | `DefinitionAssetGuid`（public の get と constructor の任意の引数、値の検査） | AC-L1 | graph の値の型。composer が graph をそのまま渡すので欄が落ちない | 116 → 約 130 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization/AssetDatabaseGateway.cs` | gateway に `AssetPathOf(Object)` を足す（Unity の実装は `AssetDatabase.GetAssetPath`） | materializer が SceneResource の asset の path を読む | 今のまま | 今のまま | internal の interface に 1 member | fake の gateway | 今の場所（`AssetDatabase` の I/O の境界） | 今 → +約 5 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization/SceneResourceContentMaterializer.cs` | map の各 SceneResource の main asset の GUID を node に入れる（path が空・main asset でない時は null） | 同上 | 今のまま | gateway 経由 | なし | AC-L1b（fake）・AC-L2（実データ） | materialize の場所 | 286 → 約 295 |
| `unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization/SceneResourceUnitLayout.cs` | 規則 (vi): 定義の asset の持ち主を common に（(iii) の後に上書き） | 配布の持ち主の規則 | 状態なし | 今のまま | remarks の規則の文 | AC-L1（合成） | 置き場を読む adapter の中で閉じる（core の planner は変えない） | 258 → 約 270 |
| `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs` | `Install` の 2 つの catch で元の例外を保ち close の失敗を log、remarks の (2) の文を直す | 起動の失敗の後始末 | 今のまま | 今のまま | なし | AC-S1 | 今の場所 | 376 → 約 395 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameUnitLayout.cs`（新規） | SampleGame の境界・bootstrap・folder を plan と graph から導いて adapter を呼ぶ（policy） | SampleGame の単位の分け方 | 状態なし static | `OneStarMaker.Editor.Build.Materialization`、`OneStarMaker.Build.Selection`、`SeasonSceneTagPolicy` の季節の表と `FindSeason` | internal | AC-L3・AC-L4（実データ、Unity の build なし） | host の宣言は host の Editor（版 1 の宣言 `SampleGameBuildPurposes` の隣） | 0 → 約 90 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameUnitReleaseBatch.cs`（新規） | batch の引数・段の順・request の組み立て・取得元の root の解決・終了コード・結果 file（orchestration と IO） | 出す入口の host の形 | 状態なし static | 準備の既定（`SampleGameContentBuild` の 3 つの関数）、`SampleGameUnitLayout`、`ContentUnitRelease`、`ContentOriginSettings`、版 1 の終了コードの定数 | public の `Run()`、internal の `Stages`（準備と release）と値を受ける core | AC-R1（段と値を注入、Unity なし） | 版 1 の batch の隣。版 1 の batch を変えないため別 class | 0 → 約 220 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameContentBuild.cs` | materialize・合成の 2 つの関数を新しい batch から呼べる可視性にする（解決と `ArtifactsRoot` は既に internal） | 共有 | 今のまま | 今のまま | private → internal（2 つ） | 今のまま | 今の場所 | 約 250 → +0（修飾子だけ） |
| `unity/Assets/SampleGame/...`（`SeasonSceneTagPolicy.cs`、今の場所） | `FindSeason` を internal にする | 季節の導出の共有（AG-7） | 今のまま | 今のまま | private → internal | 今のまま | 今の場所 | +0（修飾子だけ） |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/SceneResourceUnitLayoutTests.cs` | AC-L1 を足す | test | test | 今のまま | なし | offline | 今の場所 | 174 → 約 280 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/...SceneResourceContentMaterializerTests.cs`・`MaterializeAllowingAbsentSourcesTests.cs`（今の場所） | fake の gateway 3 つに `AssetPathOf` を足す（interface の追加への追随だけ）、AC-L1b を足す | test | test | 今のまま | なし | offline | 今の場所 | +約 40 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentUnitStartupInstallTests.cs` | AC-S1 を足す | test | test | 今のまま | なし | offline | 今の場所 | 261 → 約 330 |
| `unity/Assets/SampleGame/Tests/Editor/Build/SampleGameUnitLayoutTests.cs`（新規） | AC-L2〜L4 | test | test | 実データ（`AssetDatabase`）、fake の adapter の coordinator | なし | offline（Unity の build なし） | SampleGame の build の test の隣 | 0 → 約 220 |
| `unity/Assets/SampleGame/Tests/Editor/Build/SampleGameUnitReleaseBatchTests.cs`（新規） | AC-R1 | test | test | 段の注入 | なし | offline | 同上 | 0 → 約 220 |
| `tools/s44b5-samplegame-units.ps1`（新規） | 実機の case E1〜E4 の列と、送る・読む eval と照合する値（利用者の driver） | 実機の検証の case | run の間 | §9.1 の基盤（`ScenarioEditor`・`ScenarioUnity` の module） | なし | 基盤の offline test は今のまま | S4-3d の driver と同じ置き場 | 0 → 約 450 |

- 文書（Phase D の harvest）: §0 の harvest to。Phase B は code と test と driver だけを変え、文書は変えない（program §9.1 の利用者表の行は Phase A の commit で足す）。
- 500 行・50% の警報: 新規 file（警報の対象外）以外で 50% を超えるのは `SceneResourceUnitLayoutTests.cs`（174 → 約 250、test の追加だけで責務は同じ）。driver は約 450 行の見込みで、case の列と eval の文字列が大半（S4-3d の driver 709 行と同じ構成）。分けない。

## 4. 実装計画

- 変更対象: §3 の file。
- 順序: (1) `BuildGraphNode`・gateway・materializer・adapter の規則 (vi) と AC-L1・AC-L1b。(2) `SampleGameUnitLayout` と AC-L2〜L4。(3) `SampleGameUnitReleaseBatch` と AC-R1。(4) `ContentUnitStartup` の 2 つの catch と AC-S1。(5) driver（E1〜E4）。(6) T1（§5 の起点 filter）、T0（`contract-audit`・`docs-audit`）。(7) commit して PR へ push。(8) 動作確認（§5 の検証経路を 1 回）。
- Phase B から Phase A へ差し戻す条件: 実データで D-1・D-2 の下でも layout か planner が拒む（実測の近似の外の衝突。asset の移動か規則の追加が要る）。規則 (vi) のために planner か `BuildUnitLayout` の契約を変える必要がある。asmdef の参照が要る。季節に入る操作が game の経路（D-6）の呼び方をどう選び直しても届かない。gateway に口を足す以外の方法で SceneResource の asset の path が取れず、materializer の依存を変える必要がある。`Install` の catch の変更で単独の失敗の結果が変わる。
- 対象外を維持する方法: `SampleGameContentBatch.cs`・Scene・Prefab・SceneResource・map の asset・Play の入口の code に触れない（差分の file の一覧で確かめる）。

## 5. テストとレビュー計画

- 単体テスト: §3 の test の file。AC の小項目と test の対応（test の名前は Phase B が決め、§6 にこの表を完全名で写す。判定 C はその表で読む）:

  | AC の小項目 | test（予定の名前） | 名指しの M |
  |---|---|---|
  | AC-L1 (1)（定義の asset は common、計画が通る） | `SceneResourceUnitLayoutTests.DefinitionAssetInChildFolder_IsOwnedByCommon` | M-1 |
  | AC-L1 (2)〜(4)（定義でない asset は拒む） | `SceneResourceUnitLayoutTests.NonDefinitionAssetInChildFolder_IsStillRejected`（TestCase 3 つ: ScriptableObject、SceneResource 型、`<identity>.asset`） | M-3、M-16、M-17、M-18 |
  | AC-L1（constructor の値の検査） | `BuildGraphNode` の test（今の graph の test の file か `SceneResourceUnitLayoutTests`）の `DefinitionAssetGuid_RejectsNonCanonicalValues` | M-19 |
  | AC-L1b | `SceneResourceContentMaterializerTests.DefinitionAssetGuid_IsTheMainAssetGuid_OrNullWithoutAnAsset` | M-2、M-4 |
  | AC-L2 | `SampleGameUnitLayoutTests.EveryNodeCarriesItsDefinitionAsset` | M-2、M-4 |
  | AC-L3（全宣言の issue 0） | `SampleGameUnitLayoutTests.EveryDeclaration_HasNoLayoutIssue` | M-5 |
  | AC-L3（単位・bootstrap・割り当て。2 宣言） | `SampleGameUnitLayoutTests.UnitPlan_MatchesTheFolderTree`（TestCase 2 つ） | M-1、M-5、M-6、M-7 |
  | AC-L4 | `SampleGameUnitLayoutTests.DirectReads_AreInTheBootstrapOrAncestorUnits` | M-6 |
  | AC-R1（終了コード 6 件・layout の issue・引数） | `SampleGameUnitReleaseBatchTests.ExitCode_FollowsTheReleaseState`（TestCase 6 つ）、`LayoutIssue_ExitsThreeWithoutRelease`、`MissingOrUnknownPurpose_ExitsTwo` | M-8、M-9 |
  | AC-R1（request の中身と結果 file） | `SampleGameUnitReleaseBatchTests.Released_PassesAUnitRequestAndWritesTheUnitResultFile` | M-10、M-11、M-12 |
  | AC-S1 (a) | `ContentUnitStartupInstallTests.InstallFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose` | M-13、M-15、M-20 |
  | AC-S1 (b) | `ContentUnitStartupInstallTests.SupplyFailure_WithCloseFailure_KeepsTheOriginalAndLogsTheClose` | M-14、M-15、M-20 |

- 誤った実装の patch（判定 C が凍結版のこの文から書き、製品の code だけを変え、1 件ずつ元の tree から当てて名指しの test だけを `-Filter` で流す。成り立つの条件は名指しの test のどれかが赤になること）:
  - M-1 `SceneResourceUnitLayout` の規則 (vi) を外す。
  - M-2 materializer が `DefinitionAssetGuid` を入れない（null のまま）。
  - M-3 規則 (vi) を「common に入る root の閉包の asset は全て common」にする。
  - M-4 materializer が node の `DefinitionAssetGuid` に親の node の SceneResource の GUID を入れる。
  - M-5 `SampleGameUnitLayout` が宣言に依らず 4 つの季節を全て境界にする。
  - M-6 bootstrap の node を `InGameScene` にする。
  - M-7 `InGameScene` の folder を明示せず payload の folder に任せる（`UnitFolderMissing`）。
  - M-8 終了コードの写しで `HeadFailed` を 0 にする。
  - M-9 layout の issue があっても release を呼ぶ。
  - M-10 版 1 の `BuildUnchecked` の request（単位なし）を release へ渡す。
  - M-11 結果 file を `last-result.json` に書く。
  - M-12 取得元の root を `ContentOriginSettings` でなく `artifacts/bs2b/transport` に固定する。
  - M-13 `Install` の install の段の catch を base の形（close を catch の中でそのまま await）に戻す。
  - M-14 供給の段の catch を base の形に戻す。
  - M-15 close の失敗を握って log しない（元の例外は投げ直す）。
  - M-16 規則 (vi) を「common に入る root の閉包の `.asset` の拡張子の asset は common」にする。
  - M-17 規則 (vi) を「SceneResource 型の asset は common」にする（`DefinitionAssetGuid` を見ない）。
  - M-18 規則 (vi) を「file の名前が graph の node の identity と同じ `<identity>.asset` は common」にする。
  - M-19 `BuildGraphNode` の constructor の `definitionAssetGuid` の検査を外す。
  - M-20 close を待たずに投げっぱなしにして元の例外を投げ直す（log は出す）。
  - enum の順を動かす M は無い（「S4-4b-3 から移送した入力」の CP-F4 の (2) は該当なし。本スライスは enum を足さない）。

- 差し戻し中の起点 `-Filter`（C が根拠付きで変更可）: `SceneResourceUnitLayoutTests|SampleGameUnitLayoutTests|SampleGameUnitReleaseBatchTests|ContentUnitStartupInstallTests|SampleGameContentBatchTests|BuildContentUnitsTests|ContentUnitReleaseTests|SceneResourceContentMaterializer|MaterializeAllowingAbsentSources|BuildGraph|SeasonSceneTagPolicy|SampleGameBuildPurposes`（変えた型・member と、それを参照する既存の test）。T1 は Phase B の担当が流してよい。
- 判定必須テスト（GO 候補 head）: 全 EditMode 回帰（`pwsh tools/run-tests.ps1`、空 filter）1 回。合格は XML の failed 0 と root result `Passed`（`-nographics` の VFX の `Inconclusive` は既知。[flow.md](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容) の既知の失敗の受容に従う）。M-1〜M-20 の patch の検査。実機の case E1〜E4 を 1 回。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: 上の EditMode と、実機の case（E1 は batch の実 build、E2〜E4 は窓のある Editor）。
- 操作・実行時・目視条件の検証経路（実機の case。driver `tools/s44b5-samplegame-units.ps1` が §9.1 の基盤の上で順に行う。基盤の process・worktree・証拠の退避の規則は Harness README のまま）:
  - **共通の初期状態:** 判定の対象の head の checkout 1 つ（基盤の検証用の worktree）。run ごとの root に取得元の root と cache root を作り、基盤の「Editor を開く前の設定 file の書き込み」で `UserSettings/OSMContentOrigin.json`（`originRoot` を run の取得元の root）と cache root の設定を置き、Play の入口の設定を経路 Built・RunPurpose `spring-full` にし、pin の file を置かない（A2 の CX-9。`PlayEntrySettings` の既定は経路 Source）。Editor は閉じている。Unity の実行は直列（program U11 の (aq)）。
  - **E1（出す）:** 基盤の batch の起動（`Invoke-ScenarioBatch` で `-executeMethod SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run -osmPurpose spring-full`、`-TimeoutMs` と `-KillOnTimeout` は S4-3d の driver と同じ形。A2 の AG-9）。観測: 終了コード、`last-unit-result.json`、取得元の root の head・索引・単位の directory。driver は製品の型を参照せず、head の JSON を読み、`revision.json` の SHA-256 を自分で求めて照合する。build の process の終了の stall は基盤の timeout と Harness の停止規則に委ね（driver は process を止めない）、結果 file と出力が揃っていれば続ける。出力と batch の log は `Save-ScenarioArtifact` で退避する。
  - **E2（Play ボタンで起動）:** 窓のある Editor を起動し ready を待つ。新しい Scene（保存しない）だけを開く送る eval。取得は取得の窓の操作と同じ internal の口（launcher の Play を押した時の取得は使わない。AC-P2 (a) は Play の前に読むので。A2 の AG-9）で E1 の revision を取り、取得の完了を待つ。log の記録器を置く送る eval（D-5）。読む eval で installed の単位の真偽（D-5 の読み方）を取る。`EditorApplication.EnterPlaymode()` を送り、その時の Editor.log の offset を記録し、`-QuietMs` で移行を待つ。読む eval で入口の record（`SessionState` の record の key。S4-3d の driver の `$readRecord` と同じ）と `GetContentLoadRecord("Title")` を、記録が取れるまで上限（120 秒）つきで読み直す。記録が取れた時に `VerifiedUnits.UnitNames` と installed の単位の真偽を読む。Editor.log の区間と log の記録器の中身を退避する。
  - **E3（季節に入る）:** 送る eval で D-6 の 1 つ目の `SwitchScene(Title → HomeScene)` を呼び、読む eval で `IsSceneStable("HomeScene")` を上限（120 秒）まで読み直す。真になったら 2 つ目の `SwitchScene(OutGameScene → InGameSession)` を呼び、`IsSceneStable("InGameSession")` を同じく読み直す（D-6 の判定子）。届いたら、読む eval で session の `VerifiedUnits.UnitNames`、installed の単位の真偽、`GetContentLoadRecord("Spring_Lighting")`（上限 120 秒）を読む。届かなければ「分からない」の観測として、補助の観測（`SceneDirector.AddScene("Spring_Lighting")` を直接送り、同じ 3 つを読む）を取って記録してよいが、S4 の答えには使わない（D-6）。
  - **E4（停止）:** `EditorApplication.ExitPlaymode()` を送り、`-QuietMs` の後に Play の状態が止まったことを読む eval で確かめ、Editor.log の区間と log の記録器の中身を退避する。Editor を基盤の adapter で閉じる。
  - **Error の数え方:** log の記録器（D-5）の `LogType` が `Error`・`Exception`・`Assert` の記録を区間ごとに数える。除くのは `Failed to handle /api/exec request: Main thread operation timed out`（eval を移行中に送った時の既知の行。[実測の事実](../../.agents/skills/osm-unity-editor/references/editor-eval-facts.md)）の 1 句だけ。Editor.log の文字列の grep では数えない（正常な行にも `errors=0` が出る）。
  - **保存する証拠:** E1〜E4 の record（送る eval の code・時刻・原応答、読む eval の応答）、Editor.log の区間と offset、log の記録器の中身、batch の log、`last-unit-result.json`、取得元の root の head・索引・各単位の `transport.json`・`units.json` の写し、D-7 の (a)〜(c) の集計の出力。対象 head は検証用の worktree の HEAD。判定 C は evidence bundle で受け渡す。
  - **担当:** 動作確認は Phase B の session が出口で 1 回行ってよい（観測は判定の入力にしない）。判定 C の実行担当が判定の run を 1 回取る。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点:
  - 実際の Play ボタン（`EnterPlaymode` の eval）で製品の initializer を走らせる経路: 既知（S4-3a・S4-3d の driver が同じ形で通した）。
  - 単位の revision を取得の操作で取る経路: 既知（S4-4b-3 の入口。合成 fixture で通した）。実データでは未確認。初回確認は動作確認。
  - 季節に入る操作（D-6）: **未確認。初回確認は動作確認。** 理由: SampleGame の Title → Home → InGame を eval から切り替えた前例が無い（S4-3d は `AddScene("Title")` だけ。`SwitchScene`・`IsSceneStable` の口が在ることは A2 の CX が確かめた）。担当: Phase B の session。確認地点: 動作確認の E3。不成立時: 呼び方（待つ物、切り替えの引数、Home の context）を driver の中で選び直す（B 適応。§6 に記録）。game の経路でどう呼んでも季節に入れない時は Phase A へ戻す（後退の経路で GO にしない）。
- 人間の判断が必要な条件: なし（描画の見た目は S4-4b-9）。
- 高コスト証拠: 実機の case E1〜E4（実 build と窓のある Editor）。取得の手順は上の検証経路。期待の導出: AC-P1〜P3 の値は E1 の結果 file と、case が取得元の root の file から自分で求めた値（`revision.json` の SHA-256、索引の単位の名前）と、本文の literal（単位の集合、bootstrap の組）から導き、製品の method で算出しない。
- 判定 C の照合 script の方式: 判定 C の offline 実行（判定 C が凍結版の本文から、E1〜E4 の record と Editor.log と出力を AC-P1〜P3・AC-M1 と突き合わせる script を書く。合成の場合と期待値の表は持たない）。照合の試行は対象外（合成 fixture の期待を凍結しない）。
- 判定 C の手順に取り込む運用: (1) M の検査を判定 C の実行担当の worktree（元の head と HANDOFF だけが違う commit）で流した時は、元の head との差が HANDOFF だけである `git diff --stat` の出力を evidence bundle に入れる。(2) enum の順を動かす M は無い。(3) 発見 C の構造レビューの記録と機械検査（AC-X1）の生の出力を evidence bundle に入れる。(4) 判定 C の実行担当を並行に起こす時も Unity の実行は直列にする。(5) AC-S1 の test は fixture の登録を片付け、M の赤の読みは名指しの test の assert の行で読む（失敗した `Install` の残りの連鎖で他の test が落ちても、名指しの test の失敗の行で検出を読む）。(6) Play の途中の追加の後の台帳は E3 の `VerifiedUnits.UnitNames` の読みで取る。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`#nullable enable` と `record` の grep、差分の file の一覧と §3 の照合、`SampleGameContentBatch.cs` が差分に無いこと。
- A0/A1 主担当・モデル・ベンダー: Anthropic Claude（進行役の session）。コードの調査は同じ系列の subagent 3 件（読むだけ）を使い、結論を主担当が code と実測で確かめた。
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は同じ系列の別 session（§5.1 に記録する）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-07。3 件とも Anthropic Claude Opus の別 session（subagent）。起草と同じ系列で、共通の盲点がありうる。互いの指摘を渡していない）:
  - **目的レビュー:** 入力は §1 の目的と利用者の原文だけ（sha256 `8308f8c5993a05da3acf66833a62d3a4e665993141a74575221037222e648d13`）。問いは固定の 2 つ。tool は使っていない。
  - **アーキテクチャゲート:** 入力は固定 base `9ed15527` の clean な detached checkout と、A1 の本書の固定 copy（sha256 `3365f9fdcd45c1651f9700017f9105576bb17fa7a5ee3cea2eb9d4ac8b9fa94d`）。architecture-gates.md の 7 項目。
  - **反例と判定 C の答え分け:** 入力は同じ base と copy。計画の対象は実装済みと仮定する枠を prompt に書いた。
- A3 統合担当・モデル: 進行役（Anthropic Claude Opus、A1 と同じ session）。
- A3 の採否:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | 目的-1 | batch 1 回で単位と目録が取得元に在る | 採用（初稿のまま） | S2・AC-P1 |
  | 目的-2 | 単位の分け方が決定的（同じ入力で同じ集合と所属） | 一部採用 | 分け方は plan と graph の純粋な関数（D-1・D-2）で、AC-L3 が literal の期待で固定する。同じ入力を 2 回流す test は足さない（関数が状態を持たず、2 回目は同じ code の同じ入力で、誤った実装を殺す力が増えない） |
  | 目的-3 | SampleGame の asset はどれも 1 つの単位にちょうど 1 回入る | 不採用 | 単位に分けた build の契約で、子の root が直接参照する親の folder の asset と Packages の asset は使う単位の全てに写る（27 章 §3、18 章 §4）。「1 回だけ」は今の契約と食い違う。漏れは planner の閉包の検査が受け持つ |
  | 目的-4 | 参照が単位の中で閉じ、破れたら build が名指しで失敗する | 採用（初稿のまま） | planner の兄弟の検査（I1・AC-L1） |
  | 目的-5 | 置き場に asset を足せば次の batch で単位に入る（宣言の書き足し不要） | 採用（初稿のまま） | D-1（folder の規則）。test は足さない（adapter の (iii) の既存の契約） |
  | 目的-6 | Play の前に取るのは起動に要る単位だけ | 採用（初稿のまま） | I4・AC-P2 (a)(f) |
  | 目的-7 | 季節の単位を取り終えてから世界が始まる | 採用 | AC-P3 (c) で季節の Scene の候補が季節の単位の供給元であることを見る（CX-2 と合わせて literal にした） |
  | 目的-8 | 遊ぶ中身は取得元から取った単位から読まれ、どこから読んだか区別できる | 採用 | AC-P2 (b)(d)・AC-P3 (c) の provider・単位の identity の literal |
  | 目的-9 | 1 回の Play は 1 つの revision だけを使う | 採用 | AC-P2 (d)・AC-P3 (c) の `UnitRevisionIndexSha256` を同じ索引の digest で見る |
  | 目的-10 | 取得の失敗は単位を名指しして止まり、Editor の asset に切り替えない | 不採用（本スライスの AC にしない） | 要求の時点の取得の失敗の契約（`EntryMissing` に単位の名前、黙った切り替えなし）は S4-4b-2 が持ち、本スライスは変えない。判定必須の全回帰がその test を含む |
  | 目的-11 | 分ける仕組みは Framework の汎用、SampleGame 固有の知識は置き場と graph からだけ | 採用（初稿のまま） | D-2 の規則は adapter（Framework）、D-1 の 3 つの node の規則は SampleGame の code |
  | 目的（作らない物） | asset ごとの指定、分け方の調整 UI、Play の前の手操作、先読み、Editor の asset への fallback、配信基盤、Player、Framework の SampleGame 専用の規則、抽象層 | 採用（初稿のどれも作らない） | §1 の対象外、D-3（menu を置かない） |
  | AG-1（阻害） | materializer が SceneResource の GUID を取る口が gateway に無い。fake の gateway が §3 の外 | 採用 | D-2（gateway の `AssetPathOf`、path が空・main asset でない時は null）、§3 に gateway と fake の test 2 file、AC-L1b、差し戻しの条件 |
  | AG-2 | 注入の継ぎ目が広く M-10・M-12 を検出できない | 採用 | D-3（段は準備と release だけ、request・root・終了コード・結果 file は core、値の注入）、AC-R1 |
  | AG-3 | `BuildGraphNode` の summary と値の検査 | 採用 | D-2、AC-L1、M-19 |
  | AG-4 | 規則 (vi) の書き方と remarks | 採用 | D-2 |
  | AG-5 | D-4 の文言（close が結果を返す経路は無い）と remarks の (2) | 採用 | D-4、§3 |
  | AG-6 | fake の adapter は SampleGame の test が自前で持つ、artifacts root と所要 | 採用 | AC-L3 |
  | AG-7 | 季節の導出の規則が 2 か所になる | 採用 | D-1（`SeasonSceneTagPolicy.FindSeason` を internal にして共有）、§3、AC-X1 |
  | AG-8 | 版 1 の定数の参照、`BuildUnchecked` の前半の重複 | 採用 | D-3（定数は参照、結果 file の書き方は単位の batch の中、重複は許すと記録） |
  | AG-9 | 取得は internal の口に決める、E1 の stall は基盤に委ねる | 採用 | §5 の E1・E2 |
  | CX-1（阻害） | installed の読み方で I4 を破る実装が GO になる | 採用 | D-5（`ReadUnitStates` の規則、禁止の 2 つ）、AC-P2 (a)(f)・AC-P3 (b) |
  | CX-2（阻害） | revision と digest が単位の候補の形と合わない | 採用 | D-5 の literal、AC-P2 (d)・AC-P3 (c) |
  | CX-3（阻害） | Error の行の定義が無い | 採用 | D-5 の log の記録器、§5 の Error の数え方 |
  | CX-4（阻害） | 後退の経路で製品の失敗が GO になる | 採用 | D-6 の判定子、後退の経路を補助の観測に、§2.7 の P の行、差し戻しの条件 |
  | CX-5（阻害） | M の patch が compile できない時の答えが無い | 採用 | §2.7 の L・R・S の行 |
  | CX-6（阻害） | AC-L1 (2) の種類が決まらず近似の実装が通る | 採用 | AC-L1 (2)〜(4)、M-16〜M-18 |
  | CX-7 | Title の時点の台帳、UICommon・map の行 | 採用 | AC-P2 (b)(f)、AC-L3 の割り当てに HpGauge・ConfirmDialog |
  | CX-8 | 時点と区間の読み違い | 採用 | AC-P2・AC-P3 の区間、(c) の欄名、読み直しの上限 |
  | CX-9 | 共通の初期状態が足りない | 採用 | §5 の共通の初期状態 |
  | CX-10 | AC-L3 の出力の root・所要・request は core で組む・`bs4-spring-full` | 採用 | AC-L3、D-1 |
  | CX-11 | AC-S1 を強める | 採用 | AC-S1、M-20 |
  | CX-12 | AC-R1 で M-12 を見分けられない | 採用 | D-3、AC-R1（AG-2 と同じ） |
  | CX-13 | adapter は `DefinitionAssetGuid` を無条件に信じる | 採用（remarks に信頼の前提を書く。folder の照合は足さない: 欄は materializer だけが入れ、AC-L2 が実データで照合する） | D-2 |
  | CX-14 | 修飾子だけの差分の機械検査 | 採用 | AC-X1 |
  | CX-15 | AC-P1 と §5 の読み方の食い違い | 採用 | AC-P1 |

- 影響する A2 観点の再レビュー: 行わない。変更は各担当の修正案を採った物で、構成（境界の 3 段、定義の asset の持ち主の規則、単位の batch、起動の後始末、窓のある Editor の検証）は A1 から変えていない。外部計画レビューの 1 巡目（全体を読む）が統合案を見る。目的・利用者の 2 欄の文言は変えていないので、目的レビューのやり直しは要らない。
- 照合の試行: 対象外（判定 C の照合 script は判定 C の offline 実行で、合成 fixture の期待を凍結しない。§5）。

## 6. Phase B 実装結果

未着手。

### 動作確認

未着手。

## 7. Phase C

未着手。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）。

## 9. Phase D

未着手。
