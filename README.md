# OneStarMaker (OSM)

## このリポジトリのモチベーションと概要

Unity のゲーム開発で問題になりそうなことを、事前に Policy を決めることで解決するためのフレームワークの試作リポジトリです。
多人数開発による Scene ファイルの競合、大規模な Scene ファイルが出来上がって分割できない、Scene の前提がコードの中にしか無く分かっている人がいないといじりづらい、膨大な数の Asset があり開くのが重い、など。
これを、USD の Variant に着想を得た Asset 表現（[`AssetDescription`](unity/Assets/Docs/Architecture/18-asset-description.md)）と、親子関係にある Scene で解決しようとしています。
その他、よく作りそうなものもセットにしています。性能計測のための Telemetry、デバッグのために別アプリを作って通信させる仕組み、レイヤー別の UpdateSystem、など。
いま実証に使っている適用先は**準オープンワールド**で、同じ repo の SampleGame が 4 季のセル世界を載せて確かめています。

> OneStarMaker is a Unity 6 framework prototype that settles, up front, the policies a multi-person Unity project otherwise rediscovers the hard way: scene lifetime, ownership and edit units as one scene tree, USD-Variant-inspired asset descriptions, purpose-scoped content builds, and out-of-process observability. The sample game exercises it on a semi-open-world. Docs are in Japanese.

大絶賛工事中です。試作段階で、コードには AI を活用しています。

## OSM はどこから動くのか

一般的な Unity プロジェクトでは、Build Profiles に登録した最初の Scene に配置された MonoBehaviour の Awake / Start などからゲームが動き始めます。OSM では、**Unity の Scene を中心にアプリケーションを構築するのではなく、アプリケーションの論理構造に従って Unity の Scene を利用します。**

そのため、通常の遊べる Player（Playable Player）のビルド対象 Scene は、空の開始 Scene `PlayablePlayerStart` 1 枚だけです。実際のゲーム Scene は起動後に Content Directory からロードします。空の Scene はゲームロジックの起点ではありません（動作確認用の Smoke Player は別の開始 Scene を使います）。

### 最初に見る 4 つの箇所

Framework の内部実装を読む前に、SampleGame を構成する次の 4 つを見てください。

| 起点 | 何が分かるか |
|---|---|
| [SceneGraph](unity/Assets/SceneGraphData/Nodes/) | アプリケーションの構造。Scene の親子関係、寿命・ロード方針と論理 Scene に対応するアセット表現 |
| [AppInitializer](unity/Assets/SampleGame/DependOnAll/AppInitializer.cs) | アプリケーションの起動。Framework とゲーム固有のサービスをどこで構成するか |
| [GameSceneFactory](unity/Assets/SampleGame/DependOnAll/GameSceneFactory.cs) | ゲームロジックの生成と配線。論理 Scene に対応する SceneBase を生成し、必要な依存を渡す |
| [Content の目的宣言（SampleGameBuildPurposes）](unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameBuildPurposes.cs) | 何を使って動かすか。ビルド対象の範囲・季節・職種・Variant、目的ごとの初回 Scene と runtime の既定値 |

SceneGraph は Editor の `OneStarMaker/Scene Graph Editor` からも確認できます。SceneGraph が論理構造を定義し、Content の目的宣言がその構造のどの範囲・表現を利用するかを選びます。例えば `spring-full` と `spring-whitebox` では、同じ論理構造に対して異なるアセット表現を選べます。

```mermaid
flowchart TD
    Unity["Unity Runtime"] --> Init["AppInitializer"]
    Graph["SceneGraph"] --> Map["SceneResourceMap"]
    Graph --> Build["Content Build / Delivery"]
    Purpose["Content Purpose"] --> Build
    Build --> Content["Content / Asset Management"]
    Init --> Director["SceneDirector"]
    Map --> Director
    Director --> Factory["GameSceneFactory"]
    Factory --> Logic["SceneBase / Game Logic"]
    Director --> Content
    Content --> Scenes["Unity Scenes"]
```

### 起動の流れ

Unity の `RuntimeInitializeOnLoadMethod` を起点として AppInitializer が共通サービスを準備し、Content Directory を登録します。SceneGraph から生成した SceneResourceMap を取得し、GameSceneFactory とともに SceneDirector を構成します。通常の Playable Player では、設定で指定された最初の論理 Scene をロードします。

以降、SceneDirector が論理 Scene の寿命を管理し、必要な Unity Scene のロードと SceneBase の初期化・実行開始・終了・解放を進めます。Editor Play は開いている Scene や選択した Content によって起動経路が異なりますが、論理 Scene の寿命を Framework が管理する考え方は共通です。

この構成にする理由は、Unity Scene のロード完了とゲームロジックを実行できる状態が同じではないためです。親 Scene や依存サービスの準備と実行開始を明示的に扱い、画面遷移・ゲームセッション・空間 streaming を共通の寿命管理の上で扱います。また、論理 Scene とアセット表現を分離することで、開発目的に応じて必要な Content を選択できます。

詳細は [アプリケーション起動](unity/Assets/Docs/Architecture/04-app-startup.md)、[Scene 管理](unity/Assets/Docs/Architecture/05-scene.md)、[AssetDescription](unity/Assets/Docs/Architecture/18-asset-description.md)、[宣言からの Play 経路](unity/Assets/Docs/Architecture/35-declared-play-path.md) を参照してください。

## 目的

一番の目的は、**複数の職種が同じ世界を同時に作れる**ことです。そのために、Unity では別々の仕組みに散りがちな 3 つを 1 本の Scene の木に揃えます。

| 軸 | 木が決めること |
|---|---|
| 寿命 | どの Scene がいつ載り、いつ降りるか。親は枝に居る間ずっと居残り、要求で出す子（`OnDemand`）は、親が Active で service を公開していることを前提にしてよい |
| 所有 | 誰がその node の中身に責任を持つか。親は、その枝の全ての子が必要とするものだけを初期化する |
| 編集単位 | 誰がどのファイルを触るか。フォルダ構成も木に揃え、職種ごとに Scene を分ける |

木は画面遷移の分類図ではなく、Ready と寿命を共有するスコープの木です。「親に置くと子が巻き込まれる」は機能の問題ではなく木の形が実態と合っていない印で、木を切り直すか、App サービスに出すか、子で吸収するかのどれかで直します。何を独立した node にするかにも規則があり、たとえば起点の Cell より長く生きるイベントは flag ではなく、Season の子という別の親を持ちます。詳細は [`05-scene.md` §5.6「何を親に置くか」](unity/Assets/Docs/Architecture/05-scene.md#何を親に置くか--シーンツリーはスコープ木である) と [§5.13](unity/Assets/Docs/Architecture/05-scene.md#513-cell-と職種-companion-の分類) にあります。

部品そのものは目新しくありません。寿命管理、Update の順序、手動 DI の配線、構造化ログ、部分 build は、多くの現場が毎回作り直しているものです。この repo の成果物は部品ではなく、それらを同じ契約で繋ぐ決め方と、その理由と却下した案の記録です。性能についても「速い」とは言わず、外から計測でき、境界で原因を局所化できる状態を目指しています。

契約そのものは世界の広さに依りません。準オープンワールドは、その契約に一番負荷がかかる適用先として選んだもので、SampleGame が距離で stream するセル世界を載せて確かめています。

ゲームルールを簡単にする道具ではありません。何を主張し、何をまだ主張しないかは [`docs/GOALS_AND_STRENGTHS.md`](docs/GOALS_AND_STRENGTHS.md) に線を引いてあります。

## 見る箇所

今日この repo で動いているものと、それをどこで触り、どのコードを読み、どの文書が正本かの対応です。Editor で触る手順は次の「試す」にあります。文書の章番号は `unity/Assets/Docs/Architecture/` のものです。

| 何が見られるか | Editor で触る | コード | 文書 |
|---|---|---|---|
| **Scene の木。** 寿命・所有・編集単位を 1 本の木で持つ。親子と LoadType（NecessaryAlways / OnDemand / IncrementalAlways）で「いつ居るか」を宣言し、14 状態の lifecycle を単一の owner が進める。要求で出す子（`OnDemand`）は、親が Active になってから始まり、親のサービスを `ISceneQuery` で引く。兄弟の直接参照は避ける（現状は規約とレビューで守り、機械では強制していない） | `OneStarMaker/Scene Graph Editor` で木を検証して `SceneResource` を生成する。node は [`SceneGraphData/Nodes/`](unity/Assets/SceneGraphData/Nodes/) | [`SceneDirector.cs`](unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneDirector.cs)、[`SceneLifecycleManager.cs`](unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneLifecycleManager.cs)、[`ISceneQuery.cs`](unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/ISceneQuery.cs) | [§05 §5.6「何を親に置くか」](unity/Assets/Docs/Architecture/05-scene.md#何を親に置くか--シーンツリーはスコープ木である)、[§11 Scene Graph Editor](unity/Assets/Docs/Architecture/11-scene-graph-editor.md)、[§27 フォルダ構成](unity/Assets/Docs/Architecture/27-folder-structure.md) |
| **職種ごとの Scene。** 床（Cell）と置き物（Environment）を別 Scene に持ち、Lighting / VFX / Events は必要な Cell にだけ companion として足す。companion は Cell と同じ寿命。Season の直下には季節全体の Lighting と Atmosphere VFX、それに major Event（複数 Cell に効く、起点 Cell の unload 後も続く、専用の staging を独立 file で持つ、別担当が Cell と独立に直す、のどれかに当たるもの）を置く | `OneStarMaker/World Workspace/Open Window`（構造追加の transaction）。Scene 実体は [`Seasons/<Season>/Cells/`](unity/Assets/SampleGame/InGame/InGameSession/Seasons/) | [`CellCompanionScene.cs`](unity/Assets/SampleGame/InGame/InGameSession/World/CellCompanionScene.cs)、[`SessionSeasonController.cs`](unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime/Season/SessionSeasonController.cs)、[`SeasonSceneTagPolicy.cs`](unity/Assets/SampleGame/DependOnAll/Editor/Build/SeasonSceneTagPolicy.cs) | [§05 §5.13](unity/Assets/Docs/Architecture/05-scene.md#513-cell-と職種-companion-の分類)、[§33 サンプルの実証境界](unity/Assets/Docs/Architecture/33-sample-demonstration-boundaries.md) |
| **同じ論理 Asset の Variant。** 1 つの論理 Scene に Full / Whitebox などの表現を持ち、Play と build が同じ宣言から選ぶ。Variant 名は自由ラベル | node asset の Payload 欄（例: `Spring_Cell_0_4.asset` は空の Variant と `Whitebox` を持つ） | [`AssetDescription.cs`](unity/Assets/OneStarMaker/Scripts/Runtime/AssetDescriptions/AssetDescription.cs) | [§18 AssetDescription](unity/Assets/Docs/Architecture/18-asset-description.md) |
| **距離 streaming。** 飛行 rig の位置から LoadRadius 375 m / UnloadRadius 550 m でセルを load / unload する。政策計算とロードの重さは分けて測れる設計（数字はまだ無い） | 「試す」1 | [`WorldStreamingController.cs`](unity/Assets/OneStarMaker/Scripts/Runtime/Streaming/WorldStreamingController.cs)（Framework の政策）、[`WorldCellCatalog.cs`](unity/Assets/SampleGame/InGame/InGameSession/Streaming/Runtime/Distance/WorldCellCatalog.cs)（SampleGame の格子と半径） | [§21 Scene Streaming](unity/Assets/Docs/Architecture/21-scene-streaming.md)、[§34 到着契約](unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md)、[`STREAMING_CURRENT_SPEC.md`](docs/streaming/STREAMING_CURRENT_SPEC.md) |
| **目的ごとの部分 build。** `spring-full`、`spring-whitebox`、`spring-planner-whitebox`、`all-full` などの宣言から、その季節・職種・表現に必要な Scene だけを Content Directory にする。成功した revision は上書きせず、再 build は新しい revision になる | `OneStarMaker/Content/Build <宣言>`（「試す」2） | [`SampleGameBuildPurposes.cs`](unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameBuildPurposes.cs)（宣言の表）、[`OneStarMaker/Scripts/Editor/Build/`](unity/Assets/OneStarMaker/Scripts/Editor/Build/)（選択・materialization・Content Directory） | [§18 §4](unity/Assets/Docs/Architecture/18-asset-description.md#4-buildsystem-との接続) |
| **宣言から Play する 3 経路。** source のまま Play、build から publish・install・Play を一続き、published directory を受け取って Play | `OneStarMaker/Play Entry` の窓（Run Purpose と経路を選んで Play ボタン、同じ窓の Verify）、`OneStarMaker/Content/Delivery`（「試す」1・3） | [`PlayEntryWindow.cs`](unity/Assets/OneStarMaker/Scripts/Editor/Play/PlayEntryWindow.cs)、[`PlayAsLauncher.cs`](unity/Assets/OneStarMaker/Scripts/Editor/Play/PlayAsLauncher.cs)、[`VerifyPlayLauncher.cs`](unity/Assets/OneStarMaker/Scripts/Editor/Play/VerifyPlayLauncher.cs)、[`ContentDeliveryWindow.cs`](unity/Assets/OneStarMaker/Scripts/Editor/Play/ContentDeliveryWindow.cs) | [§18 §4](unity/Assets/Docs/Architecture/18-asset-description.md#4-buildsystem-との接続)、[§04 §4.6](unity/Assets/Docs/Architecture/04-app-startup.md#46-play-from-any-sceneeditor-対応)・[§4.8](unity/Assets/Docs/Architecture/04-app-startup.md#48-起動時-scene-variant-と職種-companion-set)、[§13 リソース](unity/Assets/Docs/Architecture/13-resource-system.md) |
| **レイヤー別 UpdateSystem。** MonoBehaviour に依らず、登録した system を決まった順序（Update → LateUpdate → main thread への反映 → 構造変更の適用）で回す。1 つの system が Update / LateUpdate で例外を投げても、記録して残りの system と後の段を続ける | （Editor の入口は無い） | [`UpdateSystemRuntime.cs`](unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Api/UpdateSystemRuntime.cs)、[`UpdaterDriver.cs`](unity/Assets/OneStarMaker/Scripts/Runtime/UpdateSystem/Hosting/UpdaterDriver.cs)、[`Foundation/UpdateSystem/`](unity/Assets/OneStarMaker/Scripts/Foundation/UpdateSystem/)（layer と backend） | [`UPDATER_CURRENT_SPEC.md`](docs/updater/UPDATER_CURRENT_SPEC.md)、[§26 時間の権威](unity/Assets/Docs/Architecture/26-update-async-time-authority.md) |
| **外からの観測。** ZLogger の構造化ログと telemetry を DebugSocket で出し、.NET 8 の DebugStudio で読む | DebugStudio を起動する（下の節）。App のログ file は `unity/OneStarMakerLocal/Log/` | [`AppLoggerFactory.cs`](unity/Assets/OneStarMaker/Scripts/Foundation/Logging/AppLoggerFactory.cs)、[`Runtime/DebugSocketServices/`](unity/Assets/OneStarMaker/Scripts/Runtime/DebugSocketServices/)、[`Runtime/DebugCommands/`](unity/Assets/OneStarMaker/Scripts/Runtime/DebugCommands/)、[`tools/DebugStudio/src/`](tools/DebugStudio/src/) | [§12 Telemetry](unity/Assets/Docs/Architecture/12-telemetry.md)、[§15 Telemetry v2](unity/Assets/Docs/Architecture/15-telemetry-v2.md)、[§28 契約 v3](unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) |
| **依存の向きと配線点。** Game → Framework の一方向を asmdef で強制し、全体配線は `DependOnAll` の 1 箇所に集める | （asmdef を Inspector で見る） | [`AppInitializer.cs`](unity/Assets/SampleGame/DependOnAll/AppInitializer.cs)、[`GameSceneFactory.cs`](unity/Assets/SampleGame/DependOnAll/GameSceneFactory.cs)、各 `*.asmdef` | [`unity/Assets/README.md`](unity/Assets/README.md)「Assembly 依存ルール」、[§03 DI](unity/Assets/Docs/Architecture/03-di.md)、[§27](unity/Assets/Docs/Architecture/27-folder-structure.md) |

## 試す

Unity **6000.6.9f1** で `unity/` を開きます（正確な版は `unity/ProjectSettings/ProjectVersion.txt`）。

1. **まず飛ぶ。** `Assets/SampleGame/OutGame/Title/Title.unity` を開いておきます（Editor は開いている Scene を初期登録に使うので、空の Scene から始めると Title は載りません）。Addressables の Play Mode Script は `Use Asset Database` にします（`Window > Asset Management > Addressables > Groups` の `Play Mode Script`）。`OneStarMaker/Play Entry` の窓で Run Purpose を `spring-full`、経路を Source にして Play を押すと source から Play に入ります。Title の「スタート」で InGame に入り、Spring の `(0,4)` セルの `(125, 28, 1125)` に spawn して、周囲のセルが距離で load されます。飛行 rig で移動すると、離れたセルが unload され、近づいたセルが load されます。Variant profile などが条件と違うときは、入口が理由を出して入る前に止まります（`A Variant profile is active` なら `Project Settings > OneStarMaker > Variant`（表示名 `Variant Checkout`）で `Active Profile` を `(None)` にする）。
2. **必要な分だけ build する。** `OneStarMaker/Content/Build spring-full` で Spring の Full 表現だけを Content Directory として build します。`spring-whitebox` にすると、Whitebox 変種を持つ床の Scene だけが Whitebox になり、置き物の Scene は Full のまま入ります。
3. **build した物で Play する。** `OneStarMaker/Play Entry` の窓で Run Purpose を `spring-full` にして Verify を押すと、build → publish → install → Play を一続きで行います（宣言ごとの menu は S5-b で窓に置き換えました）。途中で失敗したら後続の段へ進まず、Play 用に置いた設定を戻して止まります（build の出力と、開始前に閉じた Scene は戻しません）。cache root などは `OneStarMaker/Content/Delivery` の窓で設定します。
4. **外から見る。** DebugStudio を起動して Play 中のログと telemetry を読みます（下の DebugStudio の節）。
5. **Windows の Player で遊ぶ。** `OneStarMaker/Content/Build Spring Playable Player` で `spring-full` の content と IL2CPP の Player を build します（数分〜十数分）。出力は repo 直下の `artifacts/playable/players/<identity>/` で、`SampleGame.exe` と同梱の `content/` が並びます。`SampleGame.exe` を起動すると Title が出て、「スタート」で InGame に入ります。窓を閉じると終わります。project の設定は枠の無い全画面なので、窓で動かすなら `SampleGame.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720` で起動します。content や初回 Scene は build の時に固定され、起動の引数や環境変数では変えられません（変えようとすると起動に失敗して終わります。[§04 §4.7](unity/Assets/Docs/Architecture/04-app-startup.md#47-設定の読み込みappconfig)）。起動に失敗すると、Unity の Player の log に失敗の段と例外が出て exit 1 で終わります。ゲームのログは exe の横の `OneStarMakerLocal/Log/` に出ます。
6. **手元の編集を Player で見る。** Scene や asset を編集してから `OneStarMaker/Content/Play Playable Player With Local Edits` を選ぶと、未保存の物を保存の確認に通し、最新の Player の base がまだ install されていなければ、手順 5 の Player と一緒に出る `artifacts/playable/transport/<identity>/` から検証して install し（進捗の表示から取り消せます。2 回目からは install しません）、編集から上書きを作って（編集が前回と同じなら作り直さない）、その Player に重ねて起動します。別の checkout や CI から Player を受け取る時は、`artifacts/playable/players/<identity>/` と `artifacts/playable/transport/<identity>/` を一緒に写します。menu はすぐ戻ります。試行を記録できた場合は Console と `artifacts/playable/overlays/last-attempt.json` の `outcome`・`startup` に結果が出ます。試行ファイルに書けなかった起動前の拒否は、Play Entry の Player 欄に理由と次の操作が表示されます。content の編集が無ければ Console に「上書きなし（content の編集なし）」と出て、install した base だけで起動します。Player は build した時の script で動くので、script の変更は Player に届きません（止めずに起動し、知らせもしません）。`ProjectSettings/`、`Packages/` の 2 file、render pipeline の asset、`Resources`・`StreamingAssets`、Player の開始 Scene のように content 以外で Player に焼き込む物が build の時と違うと、違う file を示して止まるので、手順 5 で Player を build し直します。新しい checkout を Unity で最初に開くと `unity/Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` が書き換わることがあり、これでも止まります。自分で変えていなければ `git checkout` で戻します。Player の folder に別の Player の `player-compat.json` が入っている、transport が無いか install に失敗した、Content Delivery の窓や検証 Play の install が走っている、上書きが build の後に書き換わった、などの時も理由を出して止まり、base だけで起動することはありません。Player を開いたまま menu をもう一度選ぶと、2 つ目の Player が同じ folder の exe から起動します。その時、2 つの Player はゲームのログ（`OneStarMakerLocal/Log/`）の同じ file に書くので、行が混ざります（既知の制約。Unity の Player の log は `artifacts/playable/overlays/logs/` に起動ごとに分かれます）。
7. **publish した content を取得して Play する。** 手順 3 の検証 Play か content の batch（`SampleGameContentBatch.BuildAndPublish`）で publish すると、`artifacts/bs2b/transport` の head がその revision を指します。`OneStarMaker/Play Entry` の窓で経路を Built にして「Acquire content: <RunPurpose>」を押すと、head の revision を取得・検証・install し、Play の base に選びます（所在・digest・revision は入れません。Cancel で止められます）。結果は窓と Console に出て、取得の成否と、Play が使う revision を分けて書きます。そのまま Play を押すと、その revision で入ります。窓の現在の設定と今回の Play の記録は別々に表示されます。Play 中は GameView でも経路・宣言・版の要約を読めます。取得の後に別の revision を新しく install すると、そちらが先になります。経路を Built + local edits にすると、手元の編集を重ねて Play します。この経路だけは、`spring-full` のような狭い範囲を選んでも、その範囲を含む発行済みの共有ビルドを base に使います。SampleGame の登録は `all-full` なので、先に `all-full` を publish しておきます（`spring-full` の pin が無ければ、`spring-full` だけの publish はこの経路の base になりません。[§35](unity/Assets/Docs/Architecture/35-declared-play-path.md#共有ビルドの供給と利用目的)）。別の場所の publish を取得するなら `unity/UserSettings/OSMContentOrigin.json` に `{"originRoot": "<transport の絶対 path>"}` と書きます。手元に無い content を LAN の HTTP の server から取得するなら、同じ file の `lanBaseUrl` に `http://<server>:<port>/` を書きます（LAN は手元の取得元の後に当たり、手元に無い時と手元の bytes が digest と食い違った時に LAN から取ります）。server は publish した PC の `artifacts/bs2b/transport` を root にして static に配る物を自分で用意します（OSM は配りません。満たす条件は [§13](unity/Assets/Docs/Architecture/13-resource-system.md)「HTTP の取得元」。`python -m http.server` で足ります）。別の PC が publish した content を LAN から取って遊ぶこと（手元の上書きを重ねる Play と単位に分けた revision を含む）は、2 台の PC で確かめました（検証の driver は [`tools/s43b2-lan-cross-machine.ps1`](tools/s43b2-lan-cross-machine.ps1)、範囲は §13「実の 2 台の LAN での確認」）。取得の間は窓に進み具合が出て、Editor の操作は塞がれません。経路 Built で install 済みの content が無いまま Play を押すと、入口が自分で取得を始めて（取得が走っていればそれに乗って）終わるまで Play を待たせ、取れたらその revision で入り、取れなければ理由を出して止まります。待ちの間にもう一度 Play を押しても待ちが続くだけです。待ちをやめるには、窓の Cancel（取得ごと止める。別の install 済みの base があればそれで入る）か「Stop waiting for Play」（この Play だけやめる。取得は続く）を使います。取得の間に script を編集すると、reload の直前に取得が取り消され（最大 5 秒止まるのを待ち、止まらなければ reload が待ちます）、Play の待ちは理由を出して閉じます。reload の後に自動では再開しないので、もう一度押します。cache が budget を超えると、取得は古い install を消すことがあります（結果に出ます）。
8. **checkout の後に content を取得する。** `pwsh tools/content-acquire-request.ps1` を走らせると、取得の依頼を `unity/UserSettings/` に書きます（Unity は起動しません）。開いている Editor は数秒以内に拾って手順 7 と同じ取得を 1 回走らせ、閉じていれば次の起動の後に拾います。取る物はその時点の checkout と、Play Entry の窓の RunPurpose・経路と、取得元の設定で決まり、依頼を何度書いても、まだ処理されていない依頼は 1 つにまとまります。Git の版を切り替えた時に、その版に合う content を自動で取るには、[`tools/ContentPin`](tools/ContentPin/README.md) の hook を入れます（自動では入りません。CI が版ごとに書く対応が要ります）。他の VCS なら、その hook に `pwsh <repo>/tools/content-acquire-request.ps1` の 1 行を自分で足します。結果は Console の `[ContentAcquireRequest]` と `[ContentAcquire]` の行に出ます。

9. **Editor の cache を確認する。** `OneStarMaker/Content/Delivery` の cache 欄で Refresh を押すと、観測時刻と予約、使用中の状態、予算を確認できます。Trim、Evict、Clear、Verify、共有予算の更新、checkout の根の解除もこの欄から行い、操作結果は観測とは別の欄に出ます。Play Entry と GameView には最新の観測の要約が出ます。

自分のゲームを Unity の Play ボタンに接続する場合は、ゲームの Editor assembly に provider を一つ登録します。宣言と最初の Scene、必要な asset、Built の出力先の指定方法は [Play の入口の host 登録](unity/Assets/Docs/Architecture/35-declared-play-path.md#play-の入口の-host-登録) を参照してください。

手順 5 は 2026-11-24 に Unity 6000.6.9f1 で確認しました（S4-1a の判定。menu と同じ coordinator を test から呼んで build し、窓で起動すると UICommon と SceneResourceMap を exe の写しではなく同梱の content から読んで Title が出て、「スタート」の click から InGame の spawn まで進み、Title と InGame の上で閉じる要求を送って exit 0 で終わった。最初の確認は 2026-11-23 の S4-1）。menu の選択そのもの、窓の × の click、InGame での移動の先は確かめていません。手順 6 は 2026-11-25 に Unity 6000.6.9f1 で確認しました（S4-2 の判定。menu と同じ入口を test から呼び、別の checkout で build した Player と base に、手元の Title の Scene・UICommon・SceneResourceMap の編集を重ねて起動すると、編集が Player の画面と log に出て、「スタート」から Home まで進み、窓を閉じて exit 0 で終わった）。menu の選択そのものと、止まった時の dialog の窓は確かめていません。手順 7 は 2026-11-27 に Unity 6000.6.9f1 で確認しました（S4-3a の判定。別の checkout が batch で publish した revision を、窓のある Editor で窓のボタンと同じ入口を `eval` から呼んで取得し、経路 Built で Play すると、取得した revision の content で入った）。LAN の取得元は 2026-11-29 に S4-3b の判定で、同じ PC の loopback の模擬の server から同じ入口で取得し、経路 Built で取得した revision の content で入りました（実の 2 台の LAN は確かめていません）。ボタンの click そのものは確かめていません。Play を押した時の取得と、手順 8 の依頼（Editor が開いている時と閉じている時）は 2026-12-01〜02 に S4-3c の判定で確かめました（Play と Play の中の操作は `eval` から入口と同じ口で呼び、取得の途中の script の reload は `RequestScriptReload` と実 compile で起こした）。窓のボタンと「Stop waiting for Play」の click そのものと、VCS の実の hook は確かめていません。手順 1 は 2026-11-07 に Unity 6000.6.0f1 で 1 回確認しました。確認したのは起動・Start・spawn 位置・距離によるセルの load / unload で、起動は menu と同じ入口の直接呼び出し、移動は Teleport で行ったため、menu のクリックとキー入力での飛行は未確認です。手順 2 と 3 は menu と経路をコードで照合しただけで、実走はまだです。

テストは Unity を batchmode で起動して回します。対象 project を開いている Editor は先に閉じます。既定では `D:\UnityEditor\<版>\Editor\Unity.exe` を探すので、Unity Hub の標準の場所に入れている場合は `-UnityExe` で指定します。

```powershell
pwsh tools/run-tests.ps1 -UnityExe "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe"
```

## まだできないこと

- **季節の遷移。** 4 季の Scene と `all-full` の build はあるが、Play 中に季節を跨ぐ遷移はまだ無い（Spring 固定で起動する）。
- **構造編集の衝突。** 床と置き物の Scene を分けたので中身の編集は衝突しないが、`SceneResourceMap` と `Season_*` の子リストは構造変更のたびに全員が触る 1 file のままで、並行する構造編集の衝突は解けていない。
- **編集保護。** 手を入れたセルを生成物から守る判定は未着手。
- **性能の数字。** Streaming の計測は設計だけで、公開できる数値はまだ無い。
- **Windows 以外。** Content Directory の target は `StandaloneWindows64-Player` だけ。
- **配信の作り込み。** 署名・差分配信・CDN・latest channel は無い。
- **複雑なゲームルール。** InGame に載っているのは飛行とセル streaming で、ゲームルールの複雑さはまだ投入していない。

## 構成

```
.
├── unity/                       Unity プロジェクト（ここを Unity Hub で開く）
│   └── Assets/
│       ├── OneStarMaker/        フレームワーク本体
│       ├── SampleGame/          検証用ゲーム（Game → Framework の一方向依存）
│       └── Docs/Architecture/   設計ドキュメント
├── tools/
│   ├── DebugStudio/             .NET 8 デスクトップデバッグツール
│   ├── SourceAssets/            職種と設定で、Git・SVN から元アセットだけを取得するツール
│   ├── ContentPin/              Git の版に合うビルド済み Content を Editor に揃えるツール
│   └── Artifacts/, Harness/     開発用の成果物保存と作業の記録
└── docs/                        目標・現況仕様・作業台（handoff）・研究記録（research）
```

## ドキュメント

- 何を主張し、何を主張しないか: [`docs/GOALS_AND_STRENGTHS.md`](docs/GOALS_AND_STRENGTHS.md)
- Unity 内の設計の入口: [`unity/Assets/ARCHITECTURE.md`](unity/Assets/ARCHITECTURE.md)
- 設計の各章: [`unity/Assets/Docs/Architecture/`](unity/Assets/Docs/Architecture/)
- Play As / Verify Play / Delivery の現況: [`18-asset-description.md` §4](unity/Assets/Docs/Architecture/18-asset-description.md#4-buildsystem-との接続)
- Content Directory と DIST の背景: [`20-variant-checkout-workflow.md`](unity/Assets/Docs/Architecture/20-variant-checkout-workflow.md)（Editor Play の入口は §18 §4 の方が新しい）
- UpdateSystem の正本仕様: [`docs/updater/UPDATER_CURRENT_SPEC.md`](docs/updater/UPDATER_CURRENT_SPEC.md)
- Streaming の現状仕様: [`docs/streaming/STREAMING_CURRENT_SPEC.md`](docs/streaming/STREAMING_CURRENT_SPEC.md)（到着契約は [§34](unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md)）
- 文書の置き方の方針: [`docs/README.md`](docs/README.md)

現行の仕様と案内は公開文書、進行中の作業指示と計画は `docs/handoff/` に置きます。作業台を閉じる時は、恒久的な契約を `Docs/Architecture/` などの現況文書へ、再利用する価値のある調査の要点を [研究記録](docs/research/README.md) へ移します。研究記録には対象版と採否を添えて、過去の評価を読める形で残します。

## DebugStudio

Unity の DebugSocket（connect モード）とペアで動作します。

```powershell
cd tools/DebugStudio
dotnet build DebugStudio.sln
dotnet test DebugStudio.sln
```

アプリ起動（WPF）:

```powershell
dotnet run --project src/DebugStudio.App/DebugStudio.App.csproj
```

既定の接続先は `ws://127.0.0.1:5011/debugsocket/`（`app-config.json` の `debugSocket:connectUri` と一致させる）。

## ブランチ

**統合先は `develop`。`main` は Initial commit しか持たない。**

| ブランチ | 役割 |
|---|---|
| `develop` | GitHub の既定ブランチ・統合先。PR の base は常にこれ |
| `main` | Initial commit のみ。リリースタグ用に空けてある |
| `feat/*` `fix/*` `chore/*` `docs/*` | 1 スライス = 1 ブランチ。`develop` から切る |

```bash
gh pr create --base develop
```

GitHub の既定も `develop` だが、作業環境の既定値に依存せず `--base develop` を明示する。`main` を base にした PR は統合後の全履歴を含み得るため作らない。

## 環境

| 項目 | バージョン |
|---|---|
| Unity | **6.6 (6000.6.9f1)** |
| .NET SDK | 8.0+（DebugStudio 用） |

## 使用ライブラリ

版はここに書きません。各ライブラリの版は次のファイルが正です。

- Unity（UPM）: `unity/Packages/manifest.json`（宣言）と `unity/Packages/packages-lock.json`（解決結果）
- NuGet（NuGetForUnity 経由）: `unity/Assets/packages.config`
- DebugStudio: `tools/DebugStudio` 配下の各 `.csproj` の `PackageReference`

### Unity（UPM）

| ライブラリ | 取得元 | 用途 |
|---|---|---|
| [URP](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest) | Unity Registry | レンダリング |
| [Addressables](https://docs.unity3d.com/Packages/com.unity.addressables@latest) | Unity Registry | 互換 backend（通常経路は Content Directory） |
| [Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@latest) | Unity Registry | 入力 |
| [uGUI](https://docs.unity3d.com/Packages/com.unity.ugui@latest) | Unity Registry | UI |
| [Test Framework](https://docs.unity3d.com/Packages/com.unity.test-framework@latest) | Unity Registry | Unity テスト |
| [UniTask](https://github.com/Cysharp/UniTask) | Git (UPM) | async/await |
| [LitMotion](https://github.com/annulusgames/LitMotion) | Git (UPM) | Tween |
| [CsprojModifier](https://github.com/Cysharp/CsprojModifier) | Git (UPM) | `.csproj` 生成調整 |
| [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity) | Git (UPM) | NuGet → Unity 取り込み |

### NuGet（NuGetForUnity 経由）

| ライブラリ | 用途 |
|---|---|
| [VContainer](https://github.com/hadashiA/VContainer) | **未使用**（手動 DI を採用。パッケージは将来削除予定） |
| [R3](https://github.com/Cysharp/R3) | Reactive Extensions |
| [ObservableCollections](https://github.com/Cysharp/ObservableCollections) | コレクション変更通知 |
| [ZLogger](https://github.com/Cysharp/ZLogger) | 構造化ログ（`ILogger<T>` + ZLogger 拡張） |
| [ZString](https://github.com/Cysharp/ZString) | ゼロアロケ文字列 |
| ZStringFormatExtension | ZString 拡張 |
| [MessagePack](https://github.com/MessagePack-CSharp/MessagePack-CSharp) | DebugSocket / テレメトリ直列化 |

推移的依存として [Microsoft.Extensions.*](https://www.nuget.org/packages/Microsoft.Extensions.Logging)、[System.Text.Json](https://www.nuget.org/packages/System.Text.Json) などを同梱。

### DebugStudio（`tools/DebugStudio`）

| ライブラリ | 用途 |
|---|---|
| MessagePack | DebugSocket プロトコル |
| [AvalonDock](https://github.com/Dirkster99/AvalonDock) | WPF ドッキング UI |
| xUnit | テスト（開発時のみ） |
