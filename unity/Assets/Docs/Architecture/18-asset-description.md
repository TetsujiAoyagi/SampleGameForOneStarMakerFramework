# 18. AssetDescription — 目的・有用性・実装

本書は `OneStarMaker.Runtime.AssetDescriptions` の `AssetDescription` 系について、**何のために存在し、なぜ有用で、どう実装されているか**を整理する。通常の接続先は Content Directory の materialization / selection / build である。旧 Variant フィルタ BuildScript と Addressables checkout の残存範囲は [§20](20-variant-checkout-workflow.md) を参照する。

---

## 1. 目的

`AssetDescription` は「1 つの論理アセットに対して、複数の差し替え候補（Variant 付き Addressables 参照）をまとめて宣言する」ための仕組みである。

ロード処理の薄い wrapper ではなく、次を担う。

- 1 つの論理アセットに対する複数の `AssetReference` を **Variant 付き**で保持する。
- Editor / Build / Runtime が **同じ Payload 定義**を参照できるようにする。
- Build 時に Payload を列挙できる **共通 API**（`IAssetPayloadProvider`）を提供する。
- ソース（`.asset`）上では **全 Variant を保持**し、通常ビルドでは materialization snapshot と project selection policy から同梱する候補を選ぶ。`BuildVariantProfile` の whitelist は旧 Addressables 互換データであり、通常 Content Directory の選択入力ではない。

### Variant とは何か

Variant は「同じ論理アセットに対する制作・検証用の差し替え候補」を区別する**自由ラベル**。着想は USD の Variant。Framework は名前に意味を持たせず、プロジェクト側が運用を決める。

| 役割 | 使う Variant の例 |
|---|---|
| レベルデザイナー | ホワイトボックスの軽い Scene/Prefab（`Whitebox`） |
| アニメーター | ライティング/重い環境を抜いた Scene（`NoLighting`） |
| ライティングアーティスト | フルセット（`Full`） |
| 実装中 | 仮 Scene / 仮 Prefab / 軽量 Prefab（`Temp`, `Proxy`） |

ソースの空文字 `""` がデフォルト Variant で、Content Directory への materialization では `Representation=Full` に写す。通常の Scene load は directory 内の要求表現が無い場合だけ同じ directory の Full entry へ fallback する。`SceneAssetDescription.Load` の空文字 fallback は Addressables 互換ロード側の処理である。

**重要:** Variant の第一目的は **編集ワークフローの差し替え**であり、実行中の切替 UI ではない。起動時に一度だけ Scene payload Variant を決める配線は実装済み（[§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set)）。実行中の表現切替は提供しない。

**第二用途: 手元範囲のタグ。** Variant を「どの開発領域のアセットを手元に置くか」を示すタグとしても使える。実行の通常入口は DIST の検証済み installed revision であり、sourceFiles の Missing / Changed は編集可否の案内である。リモート Addressables カタログから欠損を埋めて Play する手順は旧経路である（詳細は [20. Variant チェックアウト厳選ワークフロー](20-variant-checkout-workflow.md)）。

ただし Variant の**本来の軸**は品質・制作段階（`Whitebox` / `Full` 等）であり、領域軸（`OutGame` 等）と 1 つの文字列に無秩序に混在させると運用が破綻しうる。Framework は Variant 名を**完全一致**でしか解釈しないため、命名規約はプロジェクト側で統一すること。

| 用途 | 命名の例 |
|---|---|
| 領域タグ（単独） | `OutGame`, `InGame` |
| 領域 + 品質の複合 | `OutGame_Whitebox`, `InGame_Full` |

本機構の通常入口は Content Directory の選択と起動時の表現固定である。ランタイムで作業者が Variant を切り替える UI ではない。起動時に一度だけ Scene payload Variant を決めて `SceneDirector` へ渡す配線は実装済み（[§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set)、[§5.4](05-scene.md#54-iloadingdisplayローディング表示)）。実行中の切替口は無い。旧 Addressables カタログ構成は残ファイルとしてあり、通常手順ではない。

---

## 2. 有用性

### メリット

- **Payload 列挙の共通口を持つ。** `IAssetPayloadProvider.Payloads` に参照を集める。通常の production materializer が走査するのは SceneResourceMap であり、新しい Description 型が自動で build 対象になるわけではない。
- **作業者ごとの `.asset` を分けずに済む。** 差し替え候補を Payload リストへ並べ、通常の同梱内容は外側の project selection policy で制御する。
- **欠損や選択不整合を build 前に拒否する。** materialization / selection の構造化 Error があれば成功 snapshot / BuildPlan を公開しない（§4）。
- **ソースは全 Variant を保持。** Git 差分を汚さず、Editor/開発中は全 Variant を参照可能（IK-B3）。

### 限界・注意

- Variant 名の規約は Framework が強制しない。命名はプロジェクト規約として別途決める必要がある。
- Payload は **primary GUID のみ**を宣言する。通常 build は materializer が AssetDatabase 依存閉包を snapshot に固定し、Unity の Content Directory build へ渡す。Addressables 依存解決は互換側の話であり、通常 build の依存収集とは分ける。
- 起動表現と互換 Scene Variant は [§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set) が所有する。実行中の切替口ではない。
- Editor の World Workspace は runtime fallback を使わず、`SceneResource.GetPayloads()` の ordinal 完全一致だけを要求する。必須 payload が無いときは一件も開かない。S-4b で全216 Cellに空文字と `Whitebox` の payloadを設定済みである。

---

## 3. 実装構造

```
IAssetPayloadProvider   (interface)        BuildSystem が Payload を列挙する共通口
        ▲
        │ implements
AssetDescription        (abstract, [Serializable], NOT ScriptableObject)
        ▲
        │ inherits
SceneAssetDescription   ([Serializable])    SceneResource に埋め込まれる
```

### 型一覧

| 型 | 形態 | 役割 | ファイル |
|---|---|---|---|
| `AssetPayload` | `[Serializable]` class | `AssetReference Reference` + `string Variant`。`[FormerlySerializedAs("SceneReference")]` 付き | `AssetPayload.cs` |
| `IAssetPayloadProvider` | interface | `IReadOnlyList<AssetPayload> Payloads` + `string DisplayName` | `IAssetPayloadProvider.cs` |
| `AssetDescription` | abstract `[Serializable]` class | Payload 列挙の共通基底。**SO ではない**（埋め込み用） | `AssetDescription.cs` |
| `SceneAssetDescription` | `[Serializable]` class（基底継承） | シーン Payload 宣言 + Addressables 互換ロード | `SceneAssetDescription.cs` |
| `ScenePayload` | `[Obsolete]` alias（→ `AssetPayload`） | 後方互換 alias。通常の新規 API には使わない | `ScenePayload.cs` |
| `LoadType` | enum | OnDemand / NecessaryAlways / IncrementalAlways | `LoadType.cs` |

### なぜ ScriptableObject ではなく `[Serializable]` 基底なのか（設計の要）

`SceneAssetDescription` は `SceneResource`（ScriptableObject）に **埋め込まれる**（`SceneResource.cs:22-23`）。
基底を abstract ScriptableObject にすると、`SceneResource` を生成するたびに別ファイルの `.asset` を切り出す必要が生じ、`SceneResourceGenerator` のフローと既存 `.asset` の YAML 構造が壊れる。
そのため `AssetDescription` は **abstract `[Serializable]` クラス**として埋め込み型のまま統一している。独立 SO 化が必要なアセット種別が将来出たら、その型だけを SO として追加すればよい（現状は SceneResourceMap 経由の埋め込みのみ）。

### シリアライズ後方互換

既存 `.asset`（例: `OneStarMakerCommon/SceneMap/Title.asset`）には旧フィールド名 `SceneReference:` が残る。`AssetPayload.Reference` に `[FormerlySerializedAs("SceneReference")]` を付与しているため、リネーム後もデシリアライズで参照が失われない。
注意: `SerializedProperty` のパス（Editor の `FindPropertyRelative`）は `FormerlySerializedAs` の影響を受けないため、Generator 等のコード側は新名 `Reference` を使う必要がある。

---

## 4. BuildSystem との接続

通常の流れは `SceneResourceMap → production materialization → project selection → BuildContentCoordinator → Content Directory` である。Runtime の登録・ロード・寿命、BS4 Player、DIST は後述の各境界が所有する。
`SceneResourceMap` を持たないプロジェクトは、materialization の入口だけを「利用者が指定した root からの materialization」に替えられる。

旧 `BuildVariantProfile → Collector → VariantWhitelistBuilder → group snapshot/filter → Packed build` は通常入口から切断済みである。残存ファイル・案内のみのメニューは [§20](20-variant-checkout-workflow.md) に集約し、ここから再実行を指示しない。

### 共有ビルドに手元の変更を重ねる前提

`Built + local edits` では、共有した Content Directory（base）を使い、手元の編集が影響する Scene や Prefab などのビルド起点（root）を選び直す。
**差分を取る単位は root。上書きに選んだ root は依存先を含めて `Full` でビルドする。** 変更ファイルが 1 件でも、作り直す量は参照の張り方で変わる。

たとえば Scene A と B が同じ Texture を直接参照し、A だけを作り直した実測では、A は新しい色、base の B は古い色を表示した。
両方に編集を反映するには B も更新する必要がある。ID でロードしたときの上書き結果を、Scene の直接参照にも当てはめると更新を見落とす。
また、同じ asset が複数の directory に入ると、直接参照では実体が分かれうる。状態を共有するものは所有する単位の root にしてキーで引く。

- **比較の基準を揃える。** 上書きは作成時の base の contentSet・revision・target・宣言名（別名の共有ビルドを使う時は、呼び手が明示した base の宣言名）・manifest または索引の digest と照合する。編集を保存し、import を済ませ、計画からビルド完了まで入力を変えない。
- **手元にない依存先を考慮する。** 部分 checkout では `GetDependencies` から欠けた依存先が消えるため、base に記録した root ごとの依存関係も使う。削除と未取得は区別できない。script・Packages・import 時の依存・プロジェクト設定の変更も、この比較だけでは検出できない。記録がない場合の扱いと作り直せない root の判定は下の「上書きの build と逆引き」を参照。
- **登録の寿命を揃える。** base → 上書きの順に登録し、Play 中は保持する。ロードしたものをすべて解放した後、上書き → base の順に解除する。途中で解除すると使用中のオブジェクトがエラーなしで壊れた例がある（[13 章の登録契約](13-resource-system.md)、[Unity での実測](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md#部分-checkout-の上書き600069f1)）。

#### 大きなアセットの待ち時間をどう読むか

Unity 6000.6.9f1 の Editor で、[別 PC から取得した base に 1 root を重ねた実測](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md#別の-pc-から-lan-で取るeditor600069f1)は、準備 1.869 秒、計画 1.947 秒、ビルド 74.202 秒。
この 1 例から、容量あたりの処理時間、root 数に対する伸び方、全体を作り直す場合との差は分からない。

| 確かめたいこと | 比較する条件 |
|---|---|
| 大容量の Texture や Mesh 自体の負荷 | 参照する root を 1 件に固定し、同じ形式・import 設定で容量を変える |
| 共有によって広がる再ビルドの負荷 | 同じ容量の asset を編集し、直接参照する root 数だけを変える |
| 開発中に短縮できる待ち時間 | 同じ編集後の状態で目的全体のビルドと上書きを比べ、変更なしの再実行も別に記録する |

比較時はマシン・Unity 版・target・ビルド目的を揃え、初回とキャッシュ利用時を分ける。
変更元の容量、選ばれた root 数、依存先を含む入力の合計容量（重複を除く）、出力容量を併記する。
Play を押して変更を確認できるまでの総時間と、保存・import、base の取得、準備、計画、ビルド、登録・ロードの各時間を区別する。
作り直せなかった root や古い表示が残るケースは、同じ変更を反映できたケースと分ける。

### ホワイトリスト規則（要点）

以下は旧 whitelist の互換データ規則で、通常 build の選択規則ではない。

- whitelist は完全一致、空ならデフォルト Variant のみ。
- 複数 Variant は同時同梱を表し、fallback の指定ではない。
- 必須 Description の選択を空にしない。空 GUID / null Reference は除外・診断する。
- これらの旧規則を、通常の Content Directory selection policy の代わりにしない。

### Pure content-selection core（現況）

`Editor/Build/Selection/` には、Unity APIやbuild backendから独立した
`OneStarMaker.Build.Selection` assemblyがある。Editor限定だが
`noEngineReferences: true`、`autoReferenced: false`、assembly参照0であり、
`OneStarMaker.Build.Materialization`・`OneStarMaker.Build.Content`・`OneStarMaker.Editor`と、
SampleGame の Editor 配線、各テスト assembly から参照される。

このcoreは、呼出側がmaterializeした`BuildContentCandidate`、project定義の
`BuildTagSchema`、`BuildSelectionPolicy`、`IBuildTagProvider`を受け取り、
immutableな`BuildPlanResult`を生成する。candidate探索、AssetDatabase、
Addressables、Content Directories、VCSへのアクセスは行わない。

- tagを持たないcandidateはneutral contentとして選択対象になる。
- 同一dimension内のrequest値はOR、candidateが持つ複数dimensionはANDで照合する。
- unknown dimension/value、candidate identity衝突、tag競合、required group欠落、
  cardinality違反は構造化issueになる。
- Errorが1件でもあれば`BuildPlan`を公開しない。Warningだけならplanを公開する。
- request、candidate、provider、tagの入力順に依存せず、plan、issue、provenanceを
  ordinal順のcanonical snapshotとして保持する。
- FrameworkはSeason、Scene role等のproject固有語彙を解釈しない。

### SceneResource の production materialization（現況）

`Editor/Build/Materialization/` の `OneStarMaker.Build.Materialization` は Editor-only の
production adapter である。`SceneResourceContentMaterializer` が `SceneResourceMap` と
AssetDatabase の現況を検証し、成功時に `BuildMaterializationSnapshot` を返す。
Selection core は引き続き Unity / AssetDatabase / Addressables を参照しない。

- `SceneResource.Identity` を logical key、canonical lowercase 32桁 GUID を physical key とする。
  stable key は version付きの長さ前置 tuple で、列挙順や表示文言に依存しない。
- 空の payload variant は `Representation=Full`、非空は大小文字を変えずそのままタグへ写す。
  有効な各 SceneResource に `ExactlyOne` requirement を置き、provenance に root GUID と path を保持する。
- root 自身を含む AssetDatabase 依存閉包を root ごとに正規化・整列して snapshot に固定する。
  GUID/path の不一致、欠損、衝突などは構造化 issue になり、issue があれば部分 snapshot を公開しない。
- AssetDatabase I/O は狭い gateway に隔離し、mapping・依存閉包の正規化とは責務を分ける。
  tag provider は snapshot 所有で、未知 candidate には空のタグ集合を返す。

既存の `VariantWhitelistBuilder` と Addressables build 経路は通常入口から切断した。メニューと CLI は
置換案内のみで group mutation を実行しない。SampleGame の Editor 入口は本番の `SceneResourceMap` と
後述の project policy を公開の Build 準備 API に渡し、選択と起動資源の合成を行う。Runtime の directory 管理は BS3、Player build と
Player bootstrap は BS4、配信は DIST で実装済みである。
materialization や Editor build の成功だけをこれらの成立と同一視しない。
`FindDependency` の lookup key は canonical lowercase GUID を渡す契約である。

### 利用者が指定した root からの materialization（現況）

`BuildCandidateMaterializer.Materialize(candidates)` は、`SceneResourceMap` の代わりに root の一覧
（`BuildContentCandidate`）を受け、同じ形の `BuildMaterializationSnapshot` を返す公開の入口である。
結果の `Candidates` と `TagProviders` を `BuildTagSelector.Select` へ、できた plan と snapshot を
`ContentOverlaySelection.Select` へ渡すと、編集した asset から、それに届く root だけが選ばれる。
`OneStarMaker.Tests.BuildStandalone.Editor` が、`InternalsVisibleTo` を受けずにこの経路を実 AssetDatabase で通す
（`OneStarMaker.Runtime` は、次の「利用者が選ぶ出力先」の取得の型のためだけに参照する）。**確かめたのは依存の逆引きまで**で、登録・ロード・Play を OSM 本体なしで
使えることの証拠ではない。

- **入力:** logical key と stable key は一覧の中で一意、physical key は asset の GUID（小文字 16 進 32 桁）。
  空の一覧、null の要素、名前の重複、GUID の形の違い、owner の指定は `ArgumentException`（一覧が null なら
  `ArgumentNullException`）で返す。AssetDatabase 側の失敗は例外にせず `GatewayFailure` の issue にする。
- **別名の同じ GUID** はここでは拒まない。選択器が `PhysicalKeyCollision` で止める。
- **全部か無しか:** root の未解決・欠損・folder・GUID の往復の不一致、列挙された依存の欠損・GUID の未解決、
  root 間で同じ GUID が違う path を指す衝突のどれかが 1 件でもあれば snapshot を返さない。
  root 間の衝突の検査は `SceneResourceContentMaterializer` と同じ実装を使う。
- **タグの出所:** tag provider の `StableProviderKey` は `buildsystem.candidate-tags.v1`。`SceneResourceMap` から作った
  snapshot は `osm.scene-resource-map.representation.v1` のままで、出所を取り違えない。
- **閉包の範囲:** `Assets/` 配下の asset だけで、script・DLL・asmdef・asmref と folder は入らない。`Packages/` の file は
  issue を出さずに外れるので、編集してもどの root も選ばれない。import の時だけ読まれる依存も現れない。
- **「上書きは不要」の根拠にしない。** 手元で参照先を消すと `AssetDatabase.GetDependencies` がその path を返さないことがあり、
  閉包が小さく見えるだけで issue は出ない。消えた依存は、共有ビルドが持つ依存の記録と照合して見つける。

### SceneResource を使うゲームの Build 準備

`OneStarMaker.Build.Materialization` の `SceneResourceBuildPreparation` は、ゲームの宣言と
node tag provider を使って選択し、`BootstrapAssets` で指定された起動用 Scene と
`SceneResourceMap` を plan と snapshot に加える。両資源の asset path・logical key・表現・出所は
ゲームが持つ。選択失敗時は issue を持つ `Resolution` を返し、`Plan` と `Snapshot` は空になる。
追加資源の型・GUID・依存閉包を検証し、元の候補や依存との衝突があれば合成を拒む。
宣言が要求した `Resolution.Requirements` と追加分の snapshot の `ExactlyOne` は別に保持する。

- `Prepare` は選択元の資産が揃っていることを要求する。ゲームの smoke ビルドでは、依存が
  自身だけの検証用 prefab を `BuildProbePrefab` で最大1件追加できる。生成、回収と用途はゲームが管理する。
- `PrepareAllowingAbsentSources` は上書き用で、選択元の欠けを `Snapshot.Absences` に残す。
  追加の起動資源は実体が必要で、検証用 prefab は受け取らない。
- 単位の common 所有の定義 asset 数は `SceneResourceUnitLayout.CountCommonDefinitionAssets` で求める。
  所有が common の定義 GUID を ordinal で重複を除いて数える。

### 選択済み content の Content Directory build（現況）

`Editor/Build/Content/` の `BuildContentCoordinator` は成功した `BuildPlan` と対応する
`BuildMaterializationSnapshot` を受け取る。純粋な projection が stable / logical / physical key、
root と依存閉包を照合し、欠損・衝突を build 前の構造化 issue にする。選択 policy と依存閉包は
再計算しない。Unity API を使う root 生成と build は Editor adapter に隔離している。

- 固定 target は StandaloneWindows64 Player（`BuildContentCoordinator.TargetName` は `StandaloneWindows64-Player`）。
  `artifacts/bs2b/work/StandaloneWindows64-Player/<content-set>/` を再 build 用 workspace とし、成功した directory 一式を build identity ごとの
  `artifacts/bs2b/content/<identity>/` へ staging を経て公開する。失敗成果物は成功 path として返さない。
  staging → final の同じ volume の移動（`ContentStagingMove`）は、Windows の一時的な lock の失敗（access denied・共有違反・lock 違反）の後、
  `staging` があり `final` が無い時に限って移し直す（変更の通知を受けて file を開く監視の一瞬の open に耐えるため。状態から成功を推定しない）。
  待ちは 50 ms ごとで合計 2,000 ms・試行 41 回を超えず、上限を超えたら最後の失敗を内側に持つ `IOException` で失敗する。
- build mode（`BuildContentRequest.Mode`、既定 `Incremental`）。`Full` は adapter を呼ぶ前に workspace の中身を消す
  （workspace 自体は残す）。他 process の lock で消せない場合は Unity の build を始めない。workspace のリンクの検査は
  どの mode にも掛かる（下の「利用者が選ぶ出力先」）。mode は `outcome.json` の `buildMode` に記録する。
  `Incremental` は workspace を再利用する日常の build 用で、publish には使えない（次節）。
- 生成した単一 `BuildContentRoot` に schema version、build identity、target と entry 配列を保存する。
  entry は logical key、stable key、`Representation`、Scene / Object 種別と Unity の
  `LoadableSceneId` / `Loadable<UnityEngine.Object>` を持つ。複数表現を同一 directory に格納できる。
  ファイル GUID 単独を Object の load identity としない。
- preflight report は選択・除外理由・root・閉包・issue、outcome report は成否・summary・公開 path・
  `BuildManifestHash.txt` と metadata directory を同じ identity に結び付ける。Unity 内部ファイルを
  OSM の公開 protocol として解釈しない。
- Scene、Prefab、Texture と同じ logical key の High / Low 表現を含む fixture で実 build を確認した。
  同じ workspace で 2 回 build し、公開 directory の移設後に PlayMode で単一 root を登録・発見した。
  この build 側 fixture だけでは本番非 Scene Description、型付き load、サブアセット一般化、
  Runtime の所有・解放、Player への接続を証明しない。型付き Runtime load と寿命は次節の BS3 で検証した。

### 利用者が選ぶ出力先（現況）

`BuildContentRequest.ArtifactsRoot` は、OSM の規約の 2 か所（`artifacts/bs2b` と test 用の `TestResults/bs3-fixture`）の外も
受ける。選んだ出力先で使えるのは、1 つの directory の `Full` の build と上書きの build だけで、`Incremental` と単位に分けた build は
何も書かずに拒む。取得の要求などに書く target の名前は `BuildContentCoordinator.TargetName` を使う。
`OneStarMaker.Tests.BuildStandalone.Editor` が、build → publish → 取得 → 計画（検査なしと検査つき）→ 上書き → 再利用を公開 API だけで通す。

- **印:** 無いか空の folder を選ぶと、build は `osm-build-output.mark`（版と project の root）を置いて使う。印の在る出力先の中は、
  build が消してよい場所である。次は何も書かず、消さずに `ArgumentException` で拒む: 印の無い中身の在る folder、別の project の印の
  在る folder、印の在る folder の配下（自分の project の印でも）、project の `Assets`・`Packages`・`ProjectSettings`・`Library`・
  `Temp`・`Logs`・`UserSettings`・`obj` の中、途中にリンクの在る path、build の workspace（`work/<target>` と `work/<target>.units`）の中。
  workspace は規約の出力先では印を持たず、空に見えても build が空にして成果物へ写す場所なので、使用中かに依らず path の形で拒む。
  project を別の path へ移すと、前の出力先の印は別の project の物になる。
- **規約の出力先**は印なしで使い、印も置かない。Play の入口の判定（`PreflightOutput`）は規約の 2 か所だけを通す。
- **どの出力先でも掛かる規則:** リンク（junction・symbolic link 等の reparse point）を通って書かず、既に在る file を開いて書かない。
  報告・staging・content・再利用の記録の folder は最初の書き込みの前に、workspace は Unity を呼ぶ前にその中の全ての folder と file まで
  調べる（単位の build は全ての単位を先に調べ、各単位を使う直前にもう一度調べる）。再利用の記録の別名は、消してから新しい file として作る。別の project の印が出力先か
  上の階層に在れば書く前に、workspace までの途中か中に印が在れば Unity を呼ぶ前に、何も消さずに失敗する。
  リンクの検査は規約の場所自身（`artifacts/bs2b`・`TestResults/bs3-fixture`）を含む。それより上の階層のリンクは、規約の出力先では通す。
- **印が見分ける範囲:** 印は project を絶対 path だけで見分けるので、別の PC の同じ path の project は区別しない。規約の出力先は印を
  持たないので、同じ規約の出力先と `contentSet` を使う 2 つの project は、同時でなくても見分けない（後の `Full` は前の workspace を空にする）。
- **同時の build:** 出力先の確認から最初の書き込みまでは、同じ PC の全ての project の間で 1 つずつ行う。2 つの project が同じ空の folder を
  同時に使い始めても、後の側は先の側の印か報告を見て止まる。順番が 60 秒来なければ、build を始めず、何も書かずに失敗する。印の project の root は正規化した絶対 path だけを認め、相対 path の印は別の project の印として扱う。

利用条件: 規約の出力先でも選んだ出力先でも、別の build の `work/<target>`・`work/<target>.units` 自身とその配下を、出力先に指定しない。
実行中かどうかを問わない。選んだ出力先では上の規則で拒むが、規約の出力先どうしでは自動で拒まれない場合が在り、指定すると、
指定した側の報告と成果物が、その workspace を使う build の成果物に混ざるか、次の `Full` で消える。

保証しない事:

- 上の利用条件に反して、別の build の workspace を出力先に指定した場合。
- 規約の出力先の `Incremental` の build で、前回の workspace の中の file が外の file へのハードリンクである場合（前回の出力を
  開いて書き直すのは Unity で、その再利用が `Incremental` の目的である）。
- build の検査が済んでから終わるまでに、他の process が出力先の中をリンクに置き換える事。
- 別の PC から、共有 folder の同じ出力先を同時に使う場合（1 つずつ行う保証は、同じ PC の中だけである）。
- 利用者が、出力先の中の OSM の folder（`reports`・`work`・`staging`・`content`・`overlay`）へ後から置いた file その物。

共有版と手元の script・package・設定の食い違いは、検査つきの計画（`PlanChecked`。下の「検査つきの計画」）だけが検査する。
検査なしの `Plan` は今もこの食い違いを見ない。

build の一時 asset を置く `Assets/OneStarMakerGenerated/BS2b` は、その build が作った親だけを片付ける。前から在った空の folder と
`.meta` は残すので、異常終了した build が残した空の親も次の build は消さない。

### 単位に分けた build（現況）

`BuildContentRequest` に任意の単位の宣言 `BuildUnitLayout`（public、`OneStarMaker.Build.Selection`）を渡すと、coordinator は同じ選択・projection から、
1 つの revision を単位ごとの正規の Content Directory に分けて build する。宣言の無い build は今の 1 directory の経路をそのまま通る（単位のために transport manifest の DTO・生成 root の serialize の欄・install の receipt に欄を足していない）。
単位は配布・取得・install・登録の単位で、取得と登録の規則は [13 章](13-resource-system.md)「単位の索引と取得」「単位に分けた revision の登録」にある。
Editor の Play の入口と起動の設定は単位に分けた revision を受ける（[35 章](35-declared-play-path.md)「単位に分けた revision の入口」、[04 章](04-app-startup.md#47-設定の読み込みappconfig) §4.7。単位の base に手元の上書きを重ねる計画は下の「上書きの build と逆引き」の「単位に分けた base」）。SampleGame は宣言の plan と scene graph から単位の宣言を導き、単位に分けた revision を batch で出す（下の「SampleGame の宣言と Editor build」）。

- **宣言:** 単位の木（単位の名前と親。親の無い単位は予約名 `common` の 1 つ）、bootstrap の単位、root（logical key と表現）→ 単位、asset の GUID → 持ち主の単位を持つ値である。
  core（Selection）は folder も SceneGraph も知らず、Unity を参照しない。BuildSystem を単独で使う利用者は宣言を自分で作って渡す。
- **配置の検査**（`BuildUnitPlanner.Plan`。public の static な関数）: root ごとの閉包と宣言から、単位ごとの root と閉包、祖先の列、複製の表（どの GUID が何個の単位の閉包に入るか）と issue（`BuildUnitIssueCode`）を返す。
  issue があれば Unity を呼ばずに build の前に失敗する。単位 X の root の閉包に、持ち主が X でも X の祖先でもない単位の asset（兄弟・従兄弟の物）があれば `SiblingAssetInClosure` で、
  理由に単位・root の logical key・asset の path・持ち主・直し方（X と持ち主の最寄りの共通の祖先の単位の folder へ移す）を書く。同じ `(logical key, kind)` の表現が 2 つ以上の単位に分かれれば
  `RepresentationSplit`、root の無い単位は `EmptyUnit`、宣言の形の違反（木の環・親の無い単位が `common` でない・root の単位が木に無い・同じ GUID の root が 2 つの単位にある・
  同じ (logical key, 表現) を違う単位へ置く `DuplicateRootAssignment`・大文字小文字だけ違う名前）も issue である。値の同じ割り当てを 2 回渡しても 1 つにまとめる。検査は入力の並びに依らない。
  持ち主が祖先（`common` を含む）の asset を子の root が直接参照することと、持ち主の無い asset（host の root の外）は許し、Unity はそれを子の directory に写す（値は同じで実体は別。13 章の「保証しないこと」）。
  `GetDependencies` の閉包と Unity の content build が実際に集める集合の違いは検査しない。
- **SceneResourceMap を使う host の adapter**（`SceneResourceUnitLayout`、`OneStarMaker.Build.Materialization`、Editor）: 入力（`SceneResourceUnitLayoutInput`）は単位の境界の node、bootstrap の node、
  host の asset の root の folder（1 つ以上。空の列は `ArgumentException`）、Common の folder、境界の node ごとの単位の folder（任意。省いた node は Full の Scene の payload の folder）で、
  snapshot の graph と asset の path から宣言を作る（独自の graph の探索や閉包の取り直しはしない）。規則は [27 章](27-folder-structure.md) §3 の軸 B を前提にする:
  境界でない node は最寄りの境界の祖先の単位に入り、境界の祖先が無い node の root は `common` に入る。folder は `/` の区切りの segment の列として大文字小文字を区別せずに比べ（文字列の prefix で比べない）、
  2 つの単位の folder は片方が他方の祖先の単位の時だけ入れ子にしてよい。Common の folder と単位の folder が重なる時、payload も明示も無い境界の node も issue である。
  asset の持ち主はその path を含む最も深い単位の folder の単位（Common の folder の下なら `common`）。host の root の下で、どの単位の folder にも Common の folder にも入らない asset が閉包にあれば
  `UnownedHostAsset`（理由に path とそれを閉包に含む root）。持ち主の無い root は宣言した node の単位、node も無い root（host が選択の後に合成した root）は `common` に入る。
  **定義の asset の持ち主（規則 (vi)）:** node を定義する SceneResource の `.asset`（定義の asset）は、folder の持ち主がその node の単位と同じ時だけ、配布の持ち主を `common` に変える。
  定義の asset は scene graph の索引（SceneResourceMap）の中身で、map は全ての定義の asset を直接参照し、起動の時に直接読まれるので、全ての単位の祖先の `common` に置く（置き場は軸 B の node の folder のまま）。
  定義の asset の GUID は internal の `BuildGraphNode.DefinitionAssetGuid` で運び、入れるのは materializer だけで（SceneResource の実物が path の main asset である時の GUID。asset の無い物と sub-asset は null）、host は入れられない。
  folder の持ち主が node の単位と違う（軸 B の誤り）・持ち主が無い・GUID が null の定義は変えず、planner の `SiblingAssetInClosure` と `UnownedHostAsset` が今どおり拒む。
  root の単位と持ち主の無い asset の検査は規則 (vi) の前の持ち主で決め、規則 (vi) は root の単位を変えない。定義の asset でない asset の拒否は緩めない。
- **identity と出力:** 単位の identity は `<revision>.u.<unit>`（単位の名前は `.` を除く Segment の文字の 1〜48 字）で、directory の build 名・root の identity・installed の identity に使う。
  `.u.` を含む identity は単位の identity として予約し、宣言の無い build の identity（`.` を含まない）と重ならない。各単位の root はその単位の root の entry だけを持つ。
  workspace は単位ごとに `artifacts/bs2b/work/StandaloneWindows64-Player.units/<content-set>/<unit>/` に置き、成果物は `artifacts/bs2b/content/<単位の identity>/` へ staging を経て公開する。
  workspace を宣言の無い build の workspace（`work/StandaloneWindows64-Player/<content-set>/`）の外に置くのは、同じ contentSet の宣言の無い Incremental の build が自分の workspace を写す時に
  単位の workspace まで出力へ写さないためである。source の hash は revision 全体の閉包で、全ての単位の build の後に取り直し、変わっていれば失敗する。
- **記録:** 単位の計画（単位、root の key、複製の表、issue）と、build の後の単位ごとの成果物と所要は、report の directory（outcome と同じ directory）の `units.json` に書く。
  単位の記録のために宣言の無い build の preflight と outcome の欄は足していない。利用者が読む観測（単位ごとの bytes・所要・複製・bootstrap の閉包の大きさ）は revision の索引の public の読み口にある（13 章）。
- **失敗:** 途中の単位で失敗したら、先に公開した単位の directory を消し、消せなかった path を outcome の issue（`UnitContentLeftBehind`）と `units.json` に残す（revision の一部の単位を成功に見せない）。
- **配布での共有の意味:** 軸 B の「複数の子が使う物は親の folder へ上げる」は、配布では共有にならない。祖先の単位に入るのは祖先の Scene と、key で引く root だけで、
  子の root が直接参照する祖先の持ち主の asset は、それを使う単位の全てに写る。状態を共有する物は持ち主の単位の root にして key で引く（13 章「単位に分けた revision の登録」）。
- **出す入口:** build・publish・版 2 の head を 1 回で行う公開の入口は `ContentUnitRelease.Run`（下の「配信用 transport の公開境界」の「単位に分けた revision を出す入口」）。
- **確かめた範囲:** 合成 fixture 1 つ（5 単位、単位の木の深さ 3、1 つの texture を 2 つの単位が直接参照）の製品の build・publish・取得・登録（[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)
  「製品の経路で単位を作って載せる（Editor、6000.6.9f1）」）と、SampleGame の実データ（6 つの宣言の layout と、`spring-full` の Unity の実 build・publish・Play。実測の事実「SampleGame を単位に分けて出し、Play ボタンで遊ぶ（Editor、6000.6.9f1）」）。
  SampleGame の境界（下の「SampleGame の宣言と Editor build」の 3 段）では、規則 (vi) の下で adapter の issue も planner の拒否も 0 件だった。兄弟の lighting data の参照は Cell や lighting の node を境界にした時だけ当たり、
  `Seasons/Materials/` の共有の material は `InGameScene` の単位に入り、それを直接参照する季節の単位に写る（複製の表の 1 件）。

### 上書きの build と逆引き（現況）

取得した目的 build（base）に、手元で編集した asset の影響を受ける root だけを build した上書きを重ねるための Editor の入口
（S2-2）。base と上書きを重ねる登録は internal の登録の口が持ち（S3-2）、手元の編集から上書きを決めて作る計画は下の「手元の編集からの計画」
（S3-4a）、上書きを Play に載せる入口は SampleGame の経路 Built + local edits（下の「宣言からの Play 経路」。S3-4b）、起動の設定は
[04 章](04-app-startup.md#47-設定の読み込みappconfig) §4.7「上書きの起動の設定」。登録の契約は [13 章](13-resource-system.md)「base と上書きの登録契約」。

- **逆引き:** `ContentOverlaySelection.Select(plan, snapshot, editedPaths)` は I/O を持たない。編集した path を正規化し
  （`\` を `/`、`X.meta` を `X`、その後の重複を 1 件）、plan の selected の root のうち、snapshot の依存閉包に編集を 1 つでも含む root を選ぶ。
  閉包との突き合わせだけ大文字小文字を無視する。当たらなかった編集は理由つきで結果に残る（`OutsideAssets`: ordinal の `Assets/` の外、
  `NotInAnyClosure`: どの selected の root の閉包にも無い）。編集が空か当たる root が 0 なら、plan を持たない「上書き不要」の結果
  （`IsOverlayRequired == false`）を返し、呼び手は build しない。selected の root に閉包がちょうど 1 つ対応しない入力は例外で拒む。
  `SharedAssets` は「上書きの root の閉包の和集合」と「上書きに入らなかった selected の root の閉包の和集合」の共通部分で、
  上書きの Scene と base の Scene で実体が 2 つになる候補の一覧である。
- **plan の絞り:** `BuildPlan.WithSelectedSubset(stableKeys)` は selected の部分集合を残し、外れた候補を
  `BuildExclusionReasonCode.NotInSubset` の除外にする（key は変えず、元の除外を残す）。空・selected に無い key・null は拒む。
  Selection は上書きの語彙を持たない。
- **build:** `BuildContentRequest(selection, baseIdentity, contentSet, artifactsRoot, declaration, requirements)` は plan と snapshot を
  逆引きの結果からだけ取り、mode を `Full` に固定する。coordinator は report を書く前に、base と同じ contentSet（大文字小文字を無視）、
  base の記録と違う宣言の名前（比べるのは上書きの宣言の名前。計画から作る request だけは、下の `baseDeclarationName` で別の名前を明示できる）、
  base と違う target、transport manifest の SHA-256 の形（小文字 16 進 64 字。install の receipt の
  `manifestSha256` と同じ値）でない base の digest を拒む。`ContentOverlayBaseIdentity` は base の contentSet・revision・target・
  transport manifest の digest（と任意の宣言の名前）を持ち、空の欄を拒む。
- **root の上書きの印:** adapter は上書きの build の root（`BuildContentRoot.OverlayBase`、型 `BuildContentOverlayBase`）に、base の 5 欄・
  上書き自身の contentSet・build した Editor の Unity の版を書き、読み戻した root で全欄を比べる。Editor の `ContentOverlayBaseIdentity` から
  Runtime の記録への変換はこの 1 か所だけである。上書きでない build の root は記録無し（Unity の直列化は class の欄を null にしないので、
  必須の欄が空なら記録無しと読む）で、root の schema の版は上げていない。登録は、記録を持つ root を上書きの層としてだけ受け付ける
  （[13 章](13-resource-system.md)「base と上書きの登録契約」）。
- **report の追加の欄:** preflight と outcome の両方に `overlay`（上書きの印）。preflight だけに `overlayBase`
  （`contentSet`・`revision`・`target`・`manifestDigest`・`declarationName`）、`overlayEdits`、`overlayRoots`（`stableKey`・`logicalKey`・`edits`）、
  `overlayUnmatched`（`path`・`reason`）、`overlaySharedAssets`。上書きでない build では印が false、配列が空、`overlayBase` の各欄が空文字。
  計画から作った上書きの build は、preflight に `overlayUnbuildable`（root・理由・編集・足りない file）・`overlaySupplied`・`overlayKey`、outcome に
  `overlayKey` も書く。全ての build の preflight は `rootClosures`（root ごとの閉包）・`sourceHashRecord`（1 が下の hash の記録の印）・`sourceHashes` を持つ。
- **publish の拒否:** `ContentTransportPublisher.Publish` は、outcome の `overlay` か、preflight の `excluded` に `NotInSubset` があれば拒む。
  上書きと、selected を絞っただけの build は配らない。
- **build の前後の hash（全ての build）:** coordinator は preflight の前に、projection の閉包の file と `.meta` の SHA-256 を取り、Unity の build の後に
  取り直す。1 つでも違えば、上書きでなくても `SourceChangedDuringBuild` で失敗にし、成果物の directory を残さない（publish の `sourceFiles` と閉包の記録は
  この build の前の値を書くので、hash の後から Unity が読むまでに変わった source が記録と食い違わないように）。hash の時点で無い file は「無い」と記録し、
  前後とも「無い」なら等しい（上書きでない build は、今までどおり閉包の file が無くても失敗にしない）。build の間に書き換えて Unity の後までに
  元へ戻した変更は見分けない。build の間に source を変えないことは呼び手の前提である。
- **手元の編集からの計画（S3-4a）:** `ContentOverlayPlanner.Plan(baseInstall, plan, snapshot, suppliedSceneKeys, overlayContentSet, artifactsRoot,
  declaration, requirements)` は、install した base の記録と手元の file だけから、開発者が編集を入力せずに、上書きが要るか、上書きに入れる root、
  編集の影響を受けるが手元で作り直せない root を build の前に決める。build を起こさず、利用者の source、installed cache、base の directory を書かない。
  上の `ContentOverlaySelection.Select` は public のまま残り、計画はその中身を対象の root を絞って使う。
  - **base の読み方:** `ContentInstallResult` の `RevisionRoot` の `transport.json` の bytes を 1 回読み、上限・digest（install の値）・UTF-8 の JSON かを
    `ContentPurposeIndex.Read` と同じ規則で、contentSet・revision・target を install の結果と照合してから、その bytes だけを使う。照合に落ちた manifest は
    例外で、閉包の記録の「壊れている」に読み替えず、`sourceFiles` も使わない。read lease は取らない（読んだ後の差し替えは登録の照合が拒む）。
  - **呼び手の順と前提:** 欠けを許す materialize → 選択 → 合成 → `Plan`。合成は欠けの記録を引き継ぐ（引き継がない合成は、閉包も欠けの記録も無い
    selected の root で `ArgumentException`）。計画は disk の file の内容で決めるので、保存していない編集を file に書くこと、import
    （`AssetDatabase.Refresh`）を済ませること、計画から build が終わるまで source を変えないことは呼び手の前提である。
  - **欠けを許す materialize:** `SceneResourceContentMaterializer.MaterializeAllowingAbsentSources` は、root の GUID が解決しない（`RootUnresolved`）・
    root の file が無い（`RootFileMissing`）・Unity が返した依存の path の file が無い（`DependencyMissing`）payload（宣言が選ばない表現、到達しない node、
    付随 asset を含む）を、閉包を持たない候補として残し（stable key は path を使わないので今と同じ）、`BuildMaterializationSnapshot.Absences` に
    欠けの記録（stable key・logical key・root の GUID と path・理由・足りない path）を付ける。選択は今の規則で全ての候補を見るので、宣言が選ばない
    表現が欠けても除外されるだけである。構造の失敗（GUID と path の不一致、衝突、graph の欠損、map の null）は今と同じく issue で snapshot は null。
    今の `Materialize` は変えていない（欠けがあれば snapshot は null）。この snapshot を上書きでない build に渡さない（閉包の無い selected の root は
    projection が止める）。
  - **編集の検出:** 種類は `Changed`（file か `.meta` の SHA-256 が `sourceFiles` の値と違う。`.meta` だけの変更も本体の path で出る）、`Moved`
    （閉包の記録の asset が手元では base と違う path にある。大文字小文字だけの違いは数えない）、`Added`（selected の root の手元の閉包にあり、記録に
    GUID が無い file）。記録のある base では GUID で突き合わせるので、移動が「追加」と「欠け」に割れない。記録が無い・未対応・壊れている base では、
    selected の root の手元の閉包の file を path で `sourceFiles` と比べる（`sourceFiles` に path が無い file は `Added`）。除外した候補の閉包だけに
    ある file は見ない。手元に無い file は編集に数えず（削除と未 checkout を区別できない）、source の欠けとして分類に使う。手元で解決するかは
    `GUIDToAssetPath` に加えて file の有無で決める（一度 import した `Library` は、file を退かした後も GUID と path の対応を返し続ける。
    [実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「部分 checkout の上書き（6000.6.9f1）」）。
  - **分類:** 手元の選択の selected の root と閉包の記録の root のうち、閉包（手元の閉包か記録の閉包）に編集を 1 つでも含む root は、「上書きに入れる」
    「他の供給元が届ける」「作り直せない」のちょうど 1 つに入る。source の欠けた root は、欠けの記録を持つ root か、記録の閉包の asset が手元で
    解決しない root である（依存の file だけが欠けても Unity はその path を返さないので、後者で見分ける）。優先は、root の file が手元に無い →
    作り直せない、root の file がある Scene で logical key が `suppliedSceneKeys` にある → 他の供給元（依存が欠けていても。開いている Scene は snapshot が
    手元の版で届ける。key は Scene の node の全ての表現に効き、付随 asset の root には効かない）、残りの source の欠けた root → 作り直せない、
    それ以外 → 上書き。記録が「あり」で、その root の集合に無い root（手元で足した root）は、編集が無くても上書きに入れる（source が欠ければ
    作り直せない）。記録が無い・未対応・壊れている base では、記録の代わりに base の root の一覧（目的 build は manifest の `index` が版 1 の時の entry、
    単位に分けた base は revision の索引の単位ごとの `Roots` の和で、単位の記録の `index` の和は使わない）と selected の root を、logical key・kind
    （root の kind が分からない時は比べない）・実効の表現（`ContentEntryMatch.EffectiveRepresentation`。旧 build の未タグの `""` は `Full`）で比べる。
    一覧に完全一致の entry が無い root は、編集が無くても上書きに入れる（`ContentOverlayPlannedRoot.NotInBase` が真。`Full` への fallback で base から
    解決できる root も、作れる表現を base の `Full` で済ませない）。`index` が版 0・未対応の版の base は一覧が無く、今までどおり見分けない（手元で
    足した root を拾わない）。一覧は検出には使わず、他の供給元の判定と分類の優先は一覧によらない。記録が「あり」で、欠けた root の記録の閉包に編集が無ければ、その root はどこにも出ない（認めを求めない）。どの root の閉包にも
    当たらない編集は `UnmatchedEdits` に残り、状態を変えない。
  - **作り直せない root の理由（`ContentOverlayUnbuildableReason`）:** `SourceAbsent`（source の欠けた selected の root で、記録の閉包に編集を含む）、
    `NotInBase`（source の欠けた selected の root で、記録が「あり」なら記録の root の集合に無い。この分岐は GUID まで比べ `Full` への fallback を
    見ないので、実行時の解決の失敗を保証しない。記録の無い base では、一覧のどの entry にも、今回の上書きに入る root のどれにも、完全一致でも
    `Full` への fallback でも当たらない root で、要求すると解決の失敗になる。上書きの root との突き合わせは全ての root の分類の後に行うので、答えは
    root の順に依らない。kind の分からない欠けた root は kind を比べず、当たる側へ倒す）、`RecordMissing` / `RecordUnsupported` /
    `RecordInvalid`（記録が無い・未対応の版・壊れている base で、欠けた selected の root のうち `NotInBase` でない root。編集が 0 件に見えても全て
    作り直せない root にする。base の版・上書きの版（`Full` への fallback を含む）・要求の失敗のどれになるかを計画は断定しない）、
    `NotInLocalSelection`（記録にあって手元の選択に無い root で、記録の閉包に編集を含む。root の file が手元にある Scene で key が渡されていれば
    他の供給元）。作り直せない root は、当たった編集と手元に無い file（materialize が見た欠けと、記録の asset のうち手元で解決しない物の base の path）
    を持つ。
  - **別名の base として使えない理由（`ContentOverlayPlan.AliasedBaseProblems`）:** 計画に渡す `declaration` は手元の選択を作った宣言で、base を build した
    宣言と違ってよい（広い範囲の共有ビルドに、狭い範囲の選択を重ねる）。分類は base の宣言の名前を見ない。違う宣言の base を使う呼び手は、この一覧が
    空であることを確かめる。空でない理由は 2 種類で、編集の有無と計画の状態に依らず答える。(1) base の閉包の記録が「あり」でない（編集がどの root に
    効くかを言えない）。(2) `declaration` の主値の表現が `Full` でない時に、手元の選択が主値の表現を持たず `Full` で答える key（と kind）に、base の
    記録が主値の表現の root を持つ。実行時の解決は要求の表現を上書き → base の順に引いてから `Full` へ落ちる（[13 章](13-resource-system.md)
    「base と上書きの登録契約」）ので、base の表現が手元の `Full` を隠す。(2) が見るのは主値と `Full` だけである。範囲の中の欠けた root（`NotInBase`）は
    この一覧に入らず、`Unbuildable` に出る。分類と状態は変えない。同じ宣言の base ではこの一覧を見ない。Play の入口での扱いは
    [35 章](35-declared-play-path.md)「共有ビルドの供給と利用目的」。
  - **状態と認める口:** 状態は `NotRequired`（上書きに入れる root も作り直せない root も無い）、`BuildRequired`、`UnbuildableOnly`（上書きに入れる root が
    無く、作り直せない root がある。build は要らないが、編集の影響を受ける root が base の版で動くので `NotRequired` と同じに扱わない）。他の供給元と
    当たらなかった編集はどの状態でも残る。build の request（`BuildContentRequest(ContentOverlayPlan, baseDeclarationName)`）と前回の上書きの受け取り
    （`ContentOverlayPlan.GetReusableResult`）は `BuildRequired` の計画からだけ作れる。作り直せない root が 1 つでもあれば、その集合と完全に一致する
    集合を `Acknowledge` で認めた計画でなければ、report も成果物も作る前に `InvalidOperationException` になる。集合の同一性は logical key・kind・
    表現・root の GUID で、部分集合や前の計画の集合は `ArgumentException` で拒む。作り直せない root は上書きに版を持たず、base の entry から載る
    （[13 章](13-resource-system.md)「base と上書きの登録契約」）。通知して続けるか止めるかは呼び手が決める。
    `baseDeclarationName` は、base の manifest が記録しているはずの宣言の名前で、省けば計画の宣言と同じ名前を求める。計画の宣言と違う宣言で build した
    共有ビルドを base にする時だけ、呼び手がその宣言の名前を渡す（計画の base の記録から写すと照合にならない）。base の記録と違えば report の前に拒む。
  - **計画から作った上書きの build:** mode は `Full`。Unity を呼ぶ前に selected の閉包の file が全て手元にあることを確かめ（無ければ
    `SourceFileMissing` で失敗し、Unity を呼ばない）、Unity の後に取り直した hash を build の前の値に加えて計画の時の値とも比べ、違えば
    `SourceChangedDuringBuild` で失敗にする。
  - **再利用:** 上書きの入力の鍵（SHA-256）は、base の識別の 5 欄、上書きの contentSet、target、build する Editor の Unity の版、root に写る宣言の値、
    上書きの root ごとの stable key・logical key・表現・root の GUID と path、上書きの閉包の全ての file の GUID・path・file と `.meta` の SHA-256、
    鍵の版の定数（`ContentOverlayReuse.KeyVersion`）から作る。認めた集合は入れない（上書きの中身を変えないので。認めは受け取りの口が毎回求める）。
    成功した上書きの outcome に鍵を書き、成果物の root の下の `overlay/<contentSet>.json`（`reports/`・workspace・publish 先・installed cache の外）に、
    contentSet ごとの最後の成功 1 件として、鍵と `content/<identity>/` の全ての file の相対 path と SHA-256 を記録する。`GetReusableResult` は呼んだ時に、
    鍵が同じで、outcome が同じ鍵の成功した `Full` の上書きで、記録した file が全て同じ内容で残る時だけ前回の結果を返す。それ以外（記録か outcome が
    読めない、file が欠けた・書き換わった）は null で、呼び手は build する。記録に無い file が増えただけでは拒まない。返す結果の preflight は前回の
    build の記録で、今回の分類と理由の正本は今回の計画である。鍵に入らない入力（script、project の設定、package）は既知の制約で、Framework の
    build の code の意味を変えた時は `KeyVersion` を上げる。
  - **単位に分けた base（S4-4b-4）:** `ContentOverlayPlanner.Plan(ContentUnitOverlayBase, plan, snapshot, suppliedSceneKeys, overlayContentSet, artifactsRoot, declaration, requirements)` は、単位に分けて publish した revision を base にする
    （`ContentUnitOverlayBase` は cache root・contentSet・target・revision（`.u.` の無い名前）・索引の digest）。base の読み方だけが違い、manifest を読んだ後の分類・逆引き・認め・再利用の規則は目的 build の overload と同じ芯を通る（目的 build の overload は今の読みの検査を芯の外で保つ）。
    - **記録の和:** cache の索引の写しを索引の digest で照合し、全ての単位の記録（[13 章](13-resource-system.md)「単位の索引と取得」の「単位の記録の写し」。写しか installed の `transport.json` を索引の digest で照合し直した物）を 1 つの base の記録に合わせる（internal の `ContentUnitBaseRecord`）。
      `sourceFiles` と `index` は和、`sourceClosure` は root と asset の和を取ってから group を振り直す（group の番号は単位ごとに振られ、同じ asset が単位ごとに別の group に入るのが正しい記録の形なので、group は比べない）。作った記録は今の閉包の記録の読みの検査にそのまま通す。
      同じ path（大文字小文字を無視）の `sourceFiles` が単位の間で違う sha256、同じ GUID の asset が違う path、`index` の和が索引の root の和と違う、宣言の名前が単位の間で違う記録は `RecordInvalid`、どれかの単位の閉包の記録が版 0 なら `RecordMissing`、未対応の版なら `RecordUnsupported` の規則が当たる。
      **単位の記録そのもの（`transport.json`）が無い・照合に合わない単位があれば、計画は例外で止まる**（`sourceFiles` も欠けるので、目的 build の版 0 と同じ分類にしない。理由に単位の名前を書く。S4-4b-4 より前の取得で作った cache はこの形になり、取得の操作をやり直せば写しが置かれる）。
    - **base の identity:** （contentSet、revision、target、索引の digest、宣言の名前）。上書きの build はこれを root の上書きの印の 5 欄に書き、欄も型も足さない（`BaseManifestSha256` の欄は「base の revision の入口の file の SHA-256」と読み、目的 build なら `transport.json`、単位の revision なら `revision.json`）。
      再利用の鍵も同じ identity から作るので、索引の digest が違えば再利用しない。登録の照合は [13 章](13-resource-system.md)「単位の base に重ねる上書き」。
    - **起動の組:** 計画が `BuildRequired` の時だけ `ContentOverlayPlan.RequiredBaseUnits`（上書きの層より前に登録する単位。bootstrap の組とその祖先を含み、索引の登録の順）と、それを `,` で連ねた `UnitOverlayBaseUnitsValue`（起動の key の値。空にならない）を持つ。
      導出の規則は [13 章](13-resource-system.md)「単位の base に重ねる上書き」の「起動の組」。目的 build の base と `NotRequired`・`UnbuildableOnly` の計画では null で、上書きの key を置かない。
  - **検出に現れないもの（既知の制約）:** 閉包が持たない依存（script、`Packages/`、import 時の依存、project の設定）。削除（消した asset は source の
    欠けになり、他の編集が当たれば作り直せない root になる）。依存の file だけが欠けて Unity がその path を返さない root（6000.6.9f1 の既定の観測）で、
    記録が無いか、記録の「あり」の base で手元で足した root（記録の無い base では一覧に完全一致の無い root も）は、欠けが計画に現れず上書きの root
    になる。一覧の無い base（`index` が版 0・未対応の版）で、既にある asset だけを指す root の宣言を手元で足した場合（base にも上書きにも無い root に
    なり、Play では解決の失敗になる。古い版は出ない）。記録の無い base で、logical key が同じまま別の既にある asset を指すようにした root（一覧は
    GUID を持たないので base の版で載る）。build の間に書き換えて戻した
    変更。偽の編集（改行の違い、取得していない LFS の pointer）と base より古い checkout は、編集として計画に出る（黙らないが、上書きが要らずに
    大きくなる）。検出と鍵は計画のたびに閉包の file を hash する（速くする cache は無い）。古い上書きの directory は掃除しない。
  - **再利用の記録の書き込み（S3-4b）:** 記録の失敗は、成功した上書きも既存の記録も壊さない。coordinator は成功の outcome を書いた後、その `try` の
    外で記録を書き、失敗を build の失敗にせず `BuildContentResult.ReuseRecordFailure`（public の読み取り専用の欄。null なら失敗なし）に写して成功を返す
    （`content/<identity>/` と成功の outcome は残り、outcome の file には書かない）。成功の outcome 自体の書き込みの失敗は今までどおり build の失敗である。
    記録は別名の file に書いてから `File.Replace` で置き換え、既存の記録を先に消す段を持たないので、置き換えが終わるまで既存の記録が読める。別名の file は
    成否によらず消す（消す時の I/O の失敗は握って元の失敗だけを返すので、別名の `*.tmp` が残りうる。後続は program §8）。記録が書けなかった build の後も
    記録は前の build のままなので、今回の鍵の計画には `GetReusableResult` が null を返して build し直し（古い上書きは出ない）、前の鍵と同じ計画には前の結果を返す。
- **Scene に焼き込む prefab と model の編集:** `UnityContentDirectoryAdapter` は Scene の file と `.meta`、既にある利用者の
  file を書かない（build の間も後も。除くのは製品の `AssetDatabase.Refresh()` が作る `.meta` と、adapter が所有する生成 folder
  だけ）。Scene に焼き込まれた prefab と model の編集が同じ `Library` の差分 build の出力に入ることは、Unity（6000.6.3f1 以降、
  UUM-151103）の差分 build に依拠する。adapter は Unity の版を検査しない（project の版は `ProjectVersion.txt` で固定されている）。
  Scene に置いた prefab の版の印を `.meta` に書く仕組みは S2-2b で入れ S2-2c で外した。確かめた範囲と測っていない範囲
  （override・unpack、Player の build、別の PC・`Library`）は[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)にある。
  開いている未保存の Scene の build は batch で確かめた。対話の Editor では、Dirty の Scene を開いたまま Play の外の同期呼び出しから build を起こし、
  開いている Scene の path・Dirty・内容が変わらず、保存も求められなかった（S3-4b。[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「Editor の Play の入口からの上書き（6000.6.9f1）」）。
  - **撤去より前の印の残り:** `userData` が `osm-prefab-stamp-` で始まる Scene の `.meta` は、撤去より前の版の build が異常終了して残した印で、
    `userData` を空に戻してよい。`Library/OneStarMaker/ScenePrefabStamp/` は消してよい。残っても出力の正しさは変わらず、build は止まらない。
  - **古い cache を持つ `Library`:** 6000.6.3f1 より前の Unity で Content Directory を build したことのある `Library` は、印の無い `.meta` を
    鍵にした古い Scene の cache を持つことがあり、印を外すとその鍵に戻る。当たると build は成功し Warning も出ずに古い Scene を出す。
    そうした `Library` では、この撤去の後に `BuildPipeline.CleanBuildCache()` を 1 回実行する。build の手順には入れない。

### 検査つきの計画（現況）

`ContentOverlayPlanner.PlanChecked(baseInstall, plan, snapshot, overlayContentSet, artifactsRoot, declaration, accepted)` は、共有版と手元の
食い違いを黙って通さない入口である。共有版（install した 1 つの directory の `Full` の build）を取った、完全な checkout の開発者を対象にする。
欠けを許す materialize の snapshot（`Absences` を持つ物）は例外で拒み、単位に分けた base は受けない。SampleGame の Play の入口は検査なしの
`Plan` を使い続け、その答え・鍵・build の所要は変わらない。

結果 `ContentOverlayCheckedPlan` は次の 3 つを持つ。

- `Blockers`: 認めても続けられない理由。閉包の記録か環境の記録が共有版に無い・読めない、手元の環境が取れない、共有版の主値の表現が手元の
  選択の `Full` を隠す、の 4 種類である。共有版の宣言の名前が手元と違うだけでは止めない（build の時に `baseDeclarationName` で名前を渡す）。
- `Differences`: 共有版と手元の違いの全て（種類・対象・両側の値）。種類は script・package・設定・Unity の版・手元に無い asset。
- `Plan`: 理由が無く、違いが無いか、`accepted` が今回の違いの集合と両側の値まで完全に一致した時だけ在る。null の時は、上書きを作らず、
  共有版だけで動かす事もしない。

`accepted` には、前回認めた集合をそのまま渡してよい。違いの中身が変わっていれば一致せず、また止まる。認めた違いは計画の
`AcceptedDifferences`、上書きの preflight の `overlayAcceptedDifferences`、再利用の鍵に入る。鍵には検査つきの印も入るので、検査なしの計画が
作った上書きを検査つきの計画が受け取る事は無く、認めた違いの中身が違えば前回の上書きも受け取らない。

- **手元に無い asset:** 見るのは、手元の選択の root と GUID が同じ記録の root の閉包だけ（logical key と表現は違ってよい）。同じ path に別の
  GUID の asset が在っても「無い」と答える。認めると編集の種類 `Removed` になり、その asset を使っていた root を手元の版で作り直す。
  共有版にだけ在る root は、その asset を使っていても共有版の版のまま動き、`Acknowledge` も求めない。消したのか取得していないのかは
  見分けられないので、取得していないだけなら認めずに取得する。
- **環境の違いを認めた時:** 上書きに入る root は、違いが無い時と同じである。上書きに入らない root には、手元の script・package・設定は反映されない。
  どの root に影響するかは特定できないので挙げない。全ての root に反映したい時は、条件を揃えた共有版を作り直す。
- **環境の記録:** `Full` で 1 つの directory の build が、Unity の build の前後で project の file から組の hash を取り、同じだった時だけ
  outcome に書く。publish はそれを manifest の任意の欄 `environment`（版 1。記録が無い時は欄ごと省く）へ写す。組は、`Assets/` の script（shader の include と
  `.meta` を含む。最寄りの asmdef・asmref の folder ごと）、解決した package ごとと `Packages/manifest.json`、`ProjectSettings/` の file ごと
  （`ProjectVersion.txt` を除く）、`GraphicsSettings.asset`・`QualitySettings.asset` が指す `Assets/` の asset ごと（閉包の全体）である。
  text の file は改行を LF に揃えて比べる。残すのは名前と hash だけで、local package の絶対 path は残さない。
- **記録が書かれない時:** compile の途中か失敗、読めない file、名前・source・版（registry・built-in・local の外の package は hash も）の無い package、text でない描画・品質の設定、build の間の変化、別の Unity の版での publish、manifest の
  上限（閉包の記録より先に落とす）。build と publish は成功し、publish が理由を警告に出す。その共有版への検査つきの計画は `Blockers` で止まる。
- **上書きの build:** 検査つきの計画の build は、Unity を呼ぶ前と後に環境を計画の時の値と比べ、違うか取れなければ
  `BuildContentIssueCode.EnvironmentChangedDuringBuild` で失敗する。

保証しない事:

- 閉包にも環境の記録にも現れない依存の違い。importer が import の時に読む任意の file、`Library` や PC に残る個人の Editor の設定
  （texture の圧縮・最大の大きさの上書き、有効な Build Profile の選択など）、sprite を使う root の閉包に現れない sprite atlas がこれに当たる。
- 手元の root と GUID が同じ記録の root が使っていない asset への、手元の壊れた参照（手元で足した root や参照の先）。通常の Play と同じ壊れ方をする。
- 保存していない編集・設定と、`AssetDatabase.Refresh` の前の変更。提供する側も利用する側も、済ませてから呼ぶ。
- 環境の違いを認めた時に、共有版の root が手元の script で読める事。直列化の形が変わった時の振る舞いは、実際のロードで確かめていない。
- 取得していないだけの asset の欠けを認めた時の内容。その asset を使う root が欠けたまま作り直され、共有版の正しい版を隠す。取得の範囲を絞った
  checkout では欠けを認めない（手元に置かない範囲を宣言する口は無い）。
- 違いが build の結果を実際に変えるか。comment だけの script の変更も違いに挙げる。どれを認めてよいかの方針は host が決める。
- 計画の後に条件を変えてから、`GetReusableResult` で前回の上書きを受け取る事。条件を変えた時は計画を作り直す。

2 つの checkout の間の経路は `tools/standalone-b-shared-base.ps1` が通す（case と record はその file の冒頭の説明）。この経路が checkout の file
（tracked・未追跡・index）を、case の編集の他に変えない事を確かめた範囲は、操作ごとに違う（6000.6.9f1、各 1 回の判定の run）。

| 操作（case） | 確かめた範囲 |
|---|---|
| 共有版の build と publish（`provide`）、編集なしの計画（`no-edit`）、script だけの違いの計画（`script-only`） | Unity の終了の後まで |
| `.meta` の編集からの上書きの build（`edit`）、asset の削除を認めた上書きの build（`delete`） | 終了 stall で止めた時点まで。Unity が終了の時に書く file は未確認 |

### Runtime の Content Directory 解決とロード（現況）

`Runtime/BuildContent/` の `ContentDirectorySession` は、移設済み local directory を
登録して単一の `BuildContentRoot` を発見する。schema、build identity、target、entry と
Unity locator を登録時に検証し、`ContentDirectoryIndex` は選択済み entry だけを
`logical key + representation + kind` で索引化する。schema v1 の未記録 representation
は `Full` として扱う。Scene は要求表現が欠ける場合だけ `Full` entry へ fallback し、
Object は完全一致で解決する。Unity の実型を load 後に検証し、欠損・曖昧選択・型不一致は
`ContentDirectoryException` の reason code で返す。source の AssetDatabase や
materialization を Runtime で再実行しない。

`IAssetManagement` の `LoadContentAssetAsync<T>`、`LoadContentSceneAsync`、
`InstantiateContentAsync` が型付きの入口である。既存の Addressables 入口は維持する。
`AssetManagement` が owner 台帳と resident cache を所有し、directory token は session の
利用権を保持する。取消した caller の代わりに native operation の終端まで session が追跡し、
明示 close では live resource の解放を待ってから unregister する。同一 process の
revision 削除は `ContentRevisionGate.TryAcquireDelete` の lease を必要とする。

Editor Play は Delivery の verified pair、または明示 `content:runtimeMode=directory` で
この経路を使い、起動時に一度選んだ表現を Scene lifecycle に渡す。未指定は pair が無ければ失敗する。
明示 `addressables` だけが Addressables 互換口である。
directory path、build identity、representation の欠損や不整合は起動失敗であり、
Addressables へ暗黙 fallback しない。SampleGame の Content build は季節選択のあと、UICommon Scene と
SceneResourceMap を bootstrap content entry として同じ directory に合成する。DIST の transport
`files` 規則と install レイアウトは変えない。
動作確認の directory Player（`smoke`）は build transaction が生成した bootstrap Scene、
graph metadata、runtime config を使う。遊べる directory Player（`playable`、S4-1a）は commit した空の開始 Scene
（`SampleGame/DependOnAll/PlayerStart/PlayablePlayerStart.unity`）と runtime config だけを使い、UICommon Scene と SceneResourceMap は
起動の時に content の bootstrap entry から読む（[§04](04-app-startup.md) §4.6「起動の構成」）。遊べる Player の build は
bootstrap Scene と graph metadata の写し（`CopyBootstrapScene`・`CopyGraphClosure`）を作らず、開始 Scene の root の GameObject が 0 であることを
確かめてから build する。どちらも対応 Content BuildReport directory を Player build へ渡す。
Player Scene は開始 Scene 一件に固定し、選択済み content root GUID の packed assets 混入を拒否する。遊べる Player ではさらに、
map が参照する各 SceneResource の GUID が packed assets に無いこと（渡す GUID が 0 件なら検査の空振りとして build を失敗にする）、
packed assets の元の path に mutation の root（`Resources/BS4/<identity>/`）の下の物が無いこと、開始 Scene の GUID を持つ pack が 1 つ以下であることを
検査する。`build-receipt.json` の `scenes` と `bootstrapSceneName` は、動作確認の Player では生成した `UICommon.unity` と `UICommon`、
遊べる Player では開始 Scene の path と `PlayablePlayerStart` になる（欄は同じ）。content の UICommon Scene の形（root が 1 つで EventSystem がある）の
build の時の検査は `CopyBootstrapScene` の中にあるので動作確認の Player の build でだけ走り、遊べる Player では Runtime の loader が root と component を検査し、
EventSystem が無ければ作る。
publish 後の shipping tree は content root 一件だけを持ち、Unity の backup directory は除外する。
物理削除、取得済み成果物だけからの起動、別 process の OS lease は DIST が所有する。disk cache と known-good の契約は `13-resource-system.md`、installed override と Player 起動は `04-app-startup.md` を正とする。
同一 session 内で Whitebox 要求を Full entry へ fallback した後に、同じ Scene identity を
Full として別要求すると台帳の要求表現が異なり `EntryAmbiguous` になり得る。現行の
Editor Play と directory Player は起動時に表現を固定する。同一 session の表現切替は提供しない。
切替が必要なら別スライスで設計する。

### 配信用 transport の公開境界

`ContentTransportPublisher` は成功した Content Directory build result と preflight の identity を照合し、
公開 directory の opaque files と OSM transport manifest v1 を staging へ生成して公開する。
publish は outcome の `buildMode` が `Full` の result だけを受け付け、それ以外（欄の無い旧 outcome を含む）は
publish 先も staging も作らずに `InvalidOperationException` で拒否する。staging は
`<final の親>/.staging/<guid32>` に作り、staging の各 path が final の同じ file の path より長くならないようにする
（同じ volume の move で確定し、失敗時は staging だけを消す）。
move は coordinator と同じ `ContentStagingMove` を通り、同じ条件と上限で移し直す。
BuildReport の内容を配信層で独自に再検証するものではない。manifest の `files` は配信する content subtree の
完全な集合であり、各 path、size、SHA-256 を記録する。`sourceFiles` は build 時の選択依存閉包（file と `.meta`）を
path/hash で案内する metadata で、手元の編集から上書きを決める Editor の計画の比較の相手でもある。転送先 path、Unity load identity、
Runtime 起動条件には使わない。hash は coordinator が build の前に取った値（preflight の `sourceHashes`）を書き、publish の時点の disk を読まない
（build の後に source を変えてから publish しても、記録が build した中身と食い違わない）。hash の記録の無い旧 preflight だけ publish の時点で取る。
どちらも、その時点で在る file だけを書く。

manifest の `unityVersion` は build した Unity の版の記録である。受け取る側（install・取得・検証）は空・空白だけを不正とし、版の値を実行中の Unity と照合しない（登録の時に違いを Warning で知らせるだけ。[13 章](13-resource-system.md)「Unity の版の違い」）。install・取得の要求（`ContentInstallRequest`・`ContentAcquisitionRequest`・`ContentUnitAcquisitionRequest`）は Unity の版を引数に持たない。

publish は manifest に、その目的 build が含む root の一覧を任意の欄 `index`
（`ContentTransportIndex { version, entries }`）として書く。entry は build が root に書いた entry と同じ
`(logicalKey, kind, representation)` で、projection の root から 1 つの関数（`BuildContentRootKeys.Describe`）で出し、
adapter の root の作成と coordinator の outcome の記録の両方がそれを使う。表現は root と同じ生の値で書き
（Representation の tag の無い root は空のまま）、logical key、kind の文字列、表現の順にそれぞれ ordinal で並べる。
coordinator が一覧を記録した outcome（`indexRecord` が 1）からは版 1 を、記録の無い outcome（0）からは版 0 の
空の索引を書く。publisher は書いた bytes を `ContentPurposeIndex.Read` で読み直し、期待の状態でなければ
（同じ `(logical key, kind, 実効表現)` の重複、空白だけの値など）公開先を作らずに拒む。索引を足しても manifest の
`version` と `rootSchemaVersion` は変わらない。索引の読みと選択の規則は
[13 章](13-resource-system.md)「目的 build の索引と選択」にある。

publish は manifest に、base の build の時点の root ごとの依存閉包を任意の欄 `sourceClosure`
（`ContentSourceClosure { version, roots, assets, groups }`）として書く。読むのは手元の編集から上書きを決める Editor の計画
（上の「上書きの build と逆引き」）だけで、install と再検証（`ContentManifestValidation.ValidateRequiredFields`）はこの欄を見ず、型も検査しない
（版を上げても古い runtime が install できるように）。欄を足しても manifest の `version` と `rootSchemaVersion` と `index` の版は変わらない。

- **形（版 1）:** root の表（`index` の entry と同じ `(logicalKey, kind, representation)` に root の asset の GUID）、asset の表（GUID・path・所属の組の番号）、
  所属の組の表（その組の asset を閉包に持つ root の番号の集合を 1 回だけ）。hash は持たず、asset の path で `sourceFiles` と突き合わせる。
  大きさは閉包の大きさの和ではなく、asset の数と異なる所属の組の大きさの和で決まる（広く共有された asset は 1 組）。並びは値から決まる。
- **値の規則:** Editor の `ContentSourceClosureRecord` だけが持つ。GUID は小文字 16 進 32 字で重複せず、path は空でなく大文字小文字を無視して重複せず
  `sourceFiles` にあり、番号は範囲内で、root の集合は `index`（版 1）の entry の集合と等しく、各 root は自分の閉包に root の GUID を持つ。
  欄が無いか版 0 は「記録なし」、版 2 以上は「未対応」、規則に合わない記録は「壊れている」で、どれも閉包を返さない。
- **書く条件:** build の前の hash が閉包の全ての file と `.meta` で取れ、索引が版 1 の時だけ版 1 を書く。hash の記録の無い旧 preflight、hash の時点で
  無い file がある build、索引が版 0 の publish は版 0（記録なし）にする。書いた bytes を読み口で読み直し、期待の状態でなければ公開しない。
  manifest が上限（4 MiB。読み直しの `ContentPurposeIndex.Read` の `TooLarge`）を超える時は、記録を版 0 にして `Debug.LogWarning` を出して publish する
  （CI は manifest の版で読める）。版 0 でも超える manifest は今までどおり失敗する。記録の無い base では、計画は base の root の一覧（`index`）で
  root が base にあるかを見分け（上の「上書きの build と逆引き」の「分類」）、一覧にある欠けた selected の root は全て作り直せない root にし、
  一覧にある source の揃った root は `sourceFiles` との path の比較で決める。
- **manifest の大きさ:** JsonUtility は入れ子の欄を省けないので、記録を持たない manifest も版 0 の空の欄を書く（compact な JSON で
  `,"sourceClosure":{"version":0,"roots":[],"assets":[],"groups":[]}` の 65 bytes。publisher の整形した出力ではそれより大きい）。記録を持つ manifest は
  さらに大きい。manifest の bytes に依る判定は、この増分で境目の答えが変わりうる: install の予約（`ContentInstaller` は manifest の bytes を予約に
  数えるので、境目の install は `BudgetUnsatisfied` に変わりうる）、installed の `transport.json` を含む cache の使用量と追い出し（`ContentCacheStore`。
  追い出される revision が変わりうり、pin で追い出せない時は `BudgetUnsatisfied` に変わりうる）、publish の読み直しの上限（記録を版 0 にしても、
  元の manifest が上限の手前の増分の幅にあった publish は失敗に変わりうる）。予約と使用量の数え方、予算と上限の検査は変えていない。

単位に分けた build の result（上の「単位に分けた build」）は `ContentTransportPublisher.PublishUnits(result, 公開先)` だけが publish でき、今の `Publish` は拒む
（`PublishUnits` は 1 directory・`Incremental`・上書き・部分選択の result を拒む）。1 directory の公開の芯（staging・manifest の生成と読み直し・同じ volume の move）は両方で同じ関数を使う。

- **出力:** 単位ごとに `<公開先>/<単位の identity>/`（今の manifest v1 と `content/`）を、今の 1 directory の公開物と同じ形で公開先の直下に並べる。各単位の manifest の `revision` は単位の identity、
  `files`・`sourceFiles`・`index`・`sourceClosure` はその単位の root と閉包の範囲に絞り、`declaration` は全ての単位で同じである。今の取得元の照会（revision を指定した照会に
  `<revision>/transport.json` で答える）に単位の identity を渡せば見つかる。revision の索引は `<公開先>/<revision>/revision.json`（形と読みは [13 章](13-resource-system.md)「単位の索引と取得」）で、
  計画の digest（宣言と単位ごとの root の key の正規化した列の SHA-256）、単位ごとに名前・親・identity・manifest の SHA-256・content の bytes・build の所要・root の key、複製の表を持ち、並びは値から決まる。
- **公開の完了の境界:** 全ての単位を公開し、各単位の `transport.json` を読み直して digest を求めた後に、最後に索引を staging から公開する（索引の公開が revision の公開の commit point）。
  途中の失敗では索引を公開しないので、公開された索引は欠けた単位を指さない（先に公開した単位は索引から指されない公開物として残り、取得元の掃除は今の publish と同じく対象外）。
  公開の前に、索引の entry の一覧が各単位の manifest の `index` と build の時に記録した単位の root の entry と一致することを確かめる。
- **やり直し:** 同じ result の publish のやり直しで単位の公開物が既に在る時は、その `transport.json` の digest が今回の値と同じなら再利用し、違えば失敗する（索引は公開しない）。
  比べるのは `transport.json` の digest だけで、公開済みの `content/` の file の中身は見ない。公開済みの file の外部での削除・改ざんは、取得の時の検証で見つかり、再公開で直す。
- **head:** `PublishUnits` 自身は取得元の head を書かない。単位に分けた revision の head（版 2。[13 章](13-resource-system.md)「取得元と取得」の head）は、呼び手が publish の結果を `ContentOriginHeadWriter.WriteUnits(result)` に渡して書く。head の digest は公開先の `<revision>/revision.json` の bytes から作り、publish の結果の digest と違えば（publish の後に索引が変わった）書かない。置き換えと失敗の規則は下の head の書き手と同じで、版 1 と版 2 の head は互いに置き換えられる。3 つの段を順に呼ぶ製品の入口は次の `ContentUnitRelease`（S4-4b-7）で、host は自分で順に呼ばずにそれを使う。head と pin の file から単位の revision を選ぶ入口は [§35](35-declared-play-path.md)「単位に分けた revision の入口」。

**単位に分けた revision を出す入口**（`ContentUnitRelease.Run(request, originRoot)`、`OneStarMaker.Build.Content`、Framework の Editor。S4-4b-7）: 単位に分けた build、`PublishUnits`、`WriteUnits` を、この順に 1 回の呼び出しで行う。host（menu、CI の batch、build の script）は単位に分けた build の request と取得元の root だけを渡し、単位・索引・head の置き場は取得元の root の下の今の規則で決まる。Framework は host の宣言を作れないので menu を持たず、menu と batch は host がこの入口を呼んで作る（SampleGame は batch の `SampleGameUnitReleaseBatch`。下の「SampleGame の宣言と Editor build」）。log と Editor の UI（dialog・progress bar）は出さず、batch mode の CI から呼べる。

- **受け付け（build の前）:** `Units` が null、`Mode` が `Full` でない、plan の除外に `NotInSubset` がある、取得元の root が `<request.ArtifactsRoot>/work` と同じかその下にある、のどれかに当たれば Unity の build を呼ばず、取得元の root に何も作らずに `Rejected` を返す（`Reason` は当たった条件の語 `Units`・`Mode`・`Subset`・`OriginRoot` を含む）。最後の条件は、Full の build が adapter を呼ぶ前に workspace の中身を消すので、workspace の下に置いた取得元の前の公開物と head を消さないためである。比べるのは `Path.GetFullPath` で正規化した path の字面だけで、junction・symbolic link の別名は解決しない。取得元の root が `<ArtifactsRoot>` やその祖先である形は入口では拒まず、publish の段の今の検査が止める。上書きは検査しない（上書きの request は `Units` を持てない）。publish できる条件は `ContentPublishPolicy` の 1 か所にあり、版 1 の publisher と単位の publisher は `ContentPublishReports` が読む report の値で、入口は request の値で、同じ判定を使う。publish の段の検査（build の後の report の照合）は残る。
- **段の順と結果:** 結果 `ContentUnitReleaseResult` の `State`（`ContentUnitReleaseState`）は `Released`・`Rejected`・`BuildFailed`・`PublishFailed`・`HeadFailed` で、欄（`Build`・`Published`・`Head`・`Failure`）は到達した段の成果物だけを持つ。成功でない build は `BuildFailed`、publish の例外は `PublishFailed`（head を書かない。先に置いた単位が残るのは `PublishUnits` の今の契約）、head の例外は `HeadFailed`（公開物は消さない。消すと書き手の置き換えの成功の後の後片付けの失敗と区別できず、head が消えた revision を指しうる）。head の後片付けの診断は `Released` を変えない。段の例外は結果に入れて返し（`Failure` は包み直さない同じ instance）、外へ投げるのは呼び手の誤りだけ（引数の検査と、build の段が投げる `ArgumentException`）。enum の値の順は契約にしない。
- **head:** head は最後の段で、同じ呼び出しで索引の公開まで終えた revision だけを指す。失敗した呼び出しは今の head の bytes と最終書き込み時刻を変えない。例外は書き手が backup を戻せなかった時で、head が無く、backup の path が `Failure`（`ContentOriginHeadWriteException`）の診断にある。
- **並んだ呼び出し:** 入口は lock を持たない。同じ取得元の root への head の書き込みは書き手の規則どおり後から書いた方が勝つが、これは head の書き手の競合の話で、入口全体の並行を許す意味ではない。build の workspace（`<ArtifactsRoot>/work/<target>.units/<contentSet>/<unit>`）は同じ artifacts root・contentSet の呼び出しで共有され、Full の build がその中身を消すので、host は同じ workspace を使う呼び出しを直列にする（S4-4b-7 の外部実装レビューの非阻害の指摘）。
- **確かめた範囲:** offline の EditMode（段を注入した分岐の test と、fake の adapter の coordinator で既定の publish と head の実 file を通し、今の取得の調停 `ContentAcquisition.AcquireAsync` と索引の探索が出した revision を見つける test）。Unity の実 build を通した呼び出しは、SampleGame の batch（`spring-full`、4 単位）で確かめた（実測の事実「SampleGame を単位に分けて出し、Play ボタンで遊ぶ（Editor、6000.6.9f1）」）。

consumer は manifest の contentSet/revision、固定 target `StandaloneWindows64-Player`、互換 schema と
受信 bytes の digest を照合する。配信層は logical key、Variant、Unity Object の依存解決を再実装せず、
install 後の `content` directory を既存の `ContentDirectorySession` へ渡す。manifest の revision は
既存 BuildIdentity と同値であり、revision 文字列の大小を鮮度の根拠にしない。

publish の後、batch（`SampleGameContentBatch`）と検証 Play は、公開先の親の directory（取得元の root。SampleGame では
`artifacts/bs2b/transport`）の head を今回の publish に向ける（`ContentOriginHeadWriter.Write(公開先)`。呼び手は root を渡さない）。
head の bytes は `ContentOriginHead.Create` が公開した `transport.json` の bytes から作り、互換は見ない（形と読みは
[13 章](13-resource-system.md)「取得元と取得」）。

- **置き換え:** 同じ directory に別名の file（`<head>.<token>.tmp`）を書いてから、head が在れば backup つきの `File.Replace`、
  無ければ `File.Move` で置き換え、読み手に head が無い瞬間を見せない。`File.Move` が「既にある」で失敗した時（並んだ最初の書き込み）は
  `File.Replace` でやり直す。一時的な失敗は `ContentStagingMove` と同じ判定・上限・待ちでやり直す。置き換えの成功が head の段の
  成功で、その後の backup の削除の失敗は診断（`ContentOriginHeadWriteResult.Diagnostics`）に残すだけである。
- **失敗:** 失敗は `ContentOriginHeadWriteException` で、head は前の bytes のまま（無かった時は無いまま）。別名の file は、書き込みの
  途中の失敗でも置き換えの失敗でも消し、消せなかった時は例外の `Message` に path が入る。置き換えが head を backup へ移したまま
  失敗した時は、head が無ければ backup を `File.Move` で戻す（別の書き手の head が在れば戻さない）。戻せなかった backup だけが
  残り、診断に path が出る。今ある head が未対応の版か壊れている時は、書き換えずに失敗する（古い道具が新しい版の head を潰さない）。
  lock は持たず、同じ root の書き手は同時に 1 つを前提にする（破れた時は後から書いた方が勝つ）。
- **batch:** head は成功の結果 file（`last-result.json`）の確定の後の最後の段で書き、巻き戻しを持たない（読み手は確定していない
  publish を指す head を見ない）。書き終えたら最後の log の行
  `[SampleGameContentBatch] origin head written path=<head> revision=<revision> manifestSha256=<digest>` を書く。head の失敗は
  公開先を消さず（正しく作れた公開物を消さない）、結果 file を成功の欄のまま `exitCode` 6 と `originHeadFailure`（理由）を足した結果で
  置き換え、終了コード `SampleGameContentBatch.ExitOriginHeadFailed`（6）で終わる。結果 file の確定は既にある file を `File.Replace` で
  置き換える。その置き換えも失敗すると欄の無い成功の結果 file が残りうるので、batch の成否の正は process の終了コードで、結果 file
  だけで成功と読まない。head の置き換えの成功の後の掃除と log の失敗は終了コードを変えない。From published directory は `exitCode` が
  0 でない結果 file を受け付けないので、終了コード 6 の publish は公開先を直接選ぶか、batch をやり直して受け取る。
- **検証 Play:** `Produce` の宣言の照合の後に head を書き（`VerifyPlayLauncher.RecordOriginHead`）、書けなければ Play を止めずに
  Warning を出す（head は前の値のまま）。

source 診断は取得済み install の固定 digest を再検証してから `Assets/` / `Packages/` の案内対象を
Missing / Changed / Complete に分類する。Missing / Changed は source を編集できるかの案内であり、
検証済み content からの Player 起動を拒否する条件ではない。未 checkout Scene を Hierarchy で
直接編集できることは意味しない。

### 目的の宣言からの選択（現況）

build の目的は `BuildPurposeDeclaration`（`OneStarMaker.Build.Selection`、pure）1 つで表す。欄は `Name`（contentSet と同じ規則）、`Roots`（logical key の列）、`Filter`（OnDemand の子に適用する tag の述語）、`Representation`（優先順の列と `First` / `All`）、`RuntimeDefaults`（Game が決める不透明な key=value。`content:` で始まる key は拒否）である。target・compression・defines 等の設定は宣言の欄にしない。

`BuildPurposeResolver` は graph node（`BuildGraphNode`。SceneGraph に固有ではない）と node 水準の tag（`IBuildNodeTagProvider`。Game が供給）と宣言から requirement を作る。

- 到達規則: `required(n) ⇔ n ∈ roots ∨ (required(parent) ∧ (LoadType ≠ OnDemand ∨ filter(tags(n))))`。filter の述語は `BuildTagSelector` の request と実装を共有し、2 つ目の解釈を作らない。payload の無い中間 node も到達の経路になる。
- graph の検証: identity の重複、root の不在、orphan、親子リンクの不一致（多親）、全 node から祖先をたどるサイクル検査。到達しない島のサイクルも issue で止め、`Unreachable` として黙って通さない。
- requirement は (logical key, 表現) ごとの `ExactlyOne`。表現は node の宣言済み payload から選ぶ（`First` は優先順で最初の 1 つ、`All` は優先順にある全て）。期待集合は宣言から、存在と一意性は materialize 済み候補で検査するので、候補が欠けても合格しない。
- requirement ごとに root からの到達経路を持ち、`preflight.json` の後方互換の追加項目 `requirements[]`（`logicalKey` / `representation` / `path`）に「なぜ入っているか」が残る。除外は `excluded` の理由 code（`Unreachable`、`RepresentationNotPreferred`）に残る。
- selector 側は `BuildSelectionPolicy(excludeUnrequired, representationDimension)` で、requirement の無い logical key の候補を `Unreachable` で除外し、cardinality を (logical key, 表現) で数える。

宣言は `BuildContentRoot.Declaration` と transport manifest の `declaration`（どちらも任意 field。schema version は変えない）へ写る。directory mode の起動はそれを config と突き合わせる（[§4](04-app-startup.md)）。Framework は `content:*` 以外の key の意味を解釈しない。

### 付随 asset（現況）

Scene payload ではない asset（`.vfx`、共有 material 等）は、所有する `SceneResource` に `AttachedAssetDescription`（名前と payload 列。埋め込み `[Serializable]`）として宣言する。payload の無い node（例: `InGameSession`）も宣言できる。

- materializer は付随 asset ごとに logical key `<所有 identity>:<名前>` の候補と閉包を作る。所有 identity は候補の `Owner` metadata で、selector の tag にはしない。所有 node が到達すれば選ばれ、Content Directory に `Object` entry として入る。
- 同じ physical GUID を宣言できる node は 1 つだけ。共有は祖先に 1 回宣言し、子孫が所有者を指定して読む。名前の重複・空名・参照欠損・node identity との衝突は materialize の issue になる。
- 読む側は `SceneBase.LoadAttachedAssetAsync<T>(name)` / `(ownerIdentity, name)`。`ownerIdentity` は自分か祖先に限る（読む Scene が到達するなら祖先も到達するので、directory に必ずある）。directory mode では `LoadContentAssetAsync(<owner>:<name>, sceneVariant, Scene(自分))`、Addressables mode では `AssetKey.FromDescription` 経由で同じ呼び出しが解決する。所有者は常に読む Scene で、寿命と回収順序は従来の `Scene(id)` 所有と同じ。
- `ContentDirectoryIndex.TryResolveObject` は Scene と同じ Full fallback を持つ。
- `.vfx` と material の Addressables entry は Addressables mode の読み口が要するので残している。

### SampleGame の宣言と Editor build（現況）

`SampleGame/DependOnAll/Editor/Build/` の `SampleGameBuildPurposes` が 6 つの宣言（`all-full`、`spring-full`、`spring-whitebox`、`spring-full-whitebox`、`bs4-spring-full`、`spring-planner-whitebox`）を持ち、`SeasonSceneTagPolicy` が node 水準の tag を導く。`SampleGameContentBuild` はこの宣言と本番 `SceneResourceMap` から公開 API で plan と snapshot を準備し、Content Directory build または上書きの計画へ渡す。季節の選択規則は SampleGame が所有する。

- root は全宣言で `InGameScene` / `OutGameScene`。filter は `Season` と `Role` で、tag の無い dimension は中立。`Season` は祖先の `Season_*` から、`Role` は SampleGame.InGame の `CellCompanionRoleClassifier` から導き、規則を複製しない。
- 各宣言の Role の filter は `RuntimeDefaults` の `world:cellCompanionSet` から `SeasonSceneTagPolicy.RolesIncludedBy`（SampleGame.InGame の `CellCompanionPolicy` から導出）で作る。`spring-planner-whitebox` は Planner（Role = Events のみ）、表現 `First [Whitebox, Full]` で、Environment・Cell Lighting・Cell VFX を含まない 71 件になる。
- 表現の対応: Full = `First [Full]`、Whitebox = `First [Whitebox, Full]`、Full と Whitebox の同梱 = `All [Full, Whitebox]`。
- Editor メニュー `OneStarMaker/Content/Build <contentSet>` が宣言ごとにある。BS4 coordinator は `bs4-spring-full` 宣言を引数に呼び、Player の baked config（`cellCompanionSet`・representation）を宣言から写す。検証用 prefab を準備に渡すのは smoke だけで、SampleGame は所有が確認できる生成先から回収する。
- 付随 asset の実例は `Spring_Events_4_2:Burst`・`Spring_Event_MultiCellProof:Burst`（`.vfx`）と `InGameSession:Lit`（`DemoCellLit.mat`）。
- menu の `Build <contentSet>` は `Incremental` で build し、publish しない。BS4 coordinator と batch 入口は `Full` で build して publish する。
- batch 入口 `SampleGameContentBatch.BuildAndPublish` は `-batchmode -executeMethod … -osmPurpose <宣言名>` で呼び、宣言を `SampleGameBuildPurposes.Find` で引いて `Full` build と publish（`artifacts/bs2b/transport/<identity>`）を行う。結果 file `artifacts/bs2b/batch/last-result.json`（identity・publishPath・manifestSha256・declaration・buildMode・exitCode）は開始時に消し、一時 file から move で確定する。終了コードは 0 成功、2 引数の誤り、3 選択の issue、4 Unity build の失敗、5 publish の失敗、1 その他で、全ての分岐で `EditorApplication.Exit(code)` を呼ぶ。0 以外では結果 file に `exitCode` と理由だけを書き、その実行が作った published directory だけを消す（結果 file の確定の失敗を含む）。
- **単位に分けた revision を出す batch**（`SampleGameUnitReleaseBatch.Run`、`-batchmode -executeMethod … -osmPurpose <宣言名>`）: 版 1 と同じ materialize・宣言の解決・bootstrap の合成の後、`SampleGameUnitLayout` が単位の境界を 3 段で導き（`common` の下に `OutGameScene`（bootstrap の node）と `InGameScene`、`InGameScene` の下に、宣言の plan が選んだ root を持つ季節の `Season_<季節>`。季節は版 1 の季節の選択と同じ `SeasonSceneTagPolicy` の関数で決める）、host の root `Assets/SampleGame`・Common の folder `Assets/SampleGame/Common` で `SceneResourceUnitLayout` を呼び、Full の単位の request を `ContentUnitRelease.Run` に渡す。bootstrap の組は `{common, OutGameScene}` で、UICommon と SceneResourceMap は合成の root として `common` に入る。版 1 の `bs4-spring-full` の fixture composer は重ねない。
  取得元の root は Play の入口と同じ設定（`UserSettings/OSMContentOrigin.json` の `originRoot`、無ければ `artifacts/bs2b/transport`）から読む。終了コードは版 1 の定数を使い、0 `Released`、2 引数の誤りと `Rejected`、3 宣言の選択の失敗と layout の issue（release を呼ばない）、4 `BuildFailed`、5 `PublishFailed`、6 `HeadFailed`、1 その他の例外。結果 file は `artifacts/bs2b/batch/last-unit-result.json`（版 1 の `last-result.json` とは形が違うので分ける。状態・理由・revision・索引の digest・head の path・取得元の root・単位・layout の issue・単位ごとの持ち主の件数・common に入った定義の asset の件数）。menu は置かない（版 1 でも publish は batch だけが行う）。
  同じ build の workspace を使う呼び出しを直列にする仕組み（上の「並んだ呼び出し」）は足していない。Unity は同じ project を 2 つの process で開かず、artifacts root は checkout ごとで、batch の入口は main thread で同期に走るためである。遅延の呼び出しや checkout をまたぐ artifacts root を入れる時に lock を決める。
- 成否の正は process の終了コードで、呼ぶ側は終了コード 0 の時だけ結果 file を読む（Unity が method を呼ぶ前に終わる場合、たとえば project の lock や compile error では、前回の結果 file が残る）。結果 file の欄は BS5b-2 の From published directory が期待値として読む。pwsh の wrapper は持たない。
- **既知の制限（2026-11-03）:** 成功した batch の後に Unity process が終了しないことがある（Unity 6000.6.0f1 の既知の native 終了 stall。[Harness README](../../../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)）。clean checkout の batch（約 23〜29 分）では、結果 file の確定と publish の log の後、30 分待っても process handle が signal しなかった。CI が成功した batch を終了コードだけで判定できることは未実証である。失敗経路の実 process の終了コード（未知の宣言名で 2）は観測済み。

この入口は Editor の content 生成用である。生成 directory の Runtime 登録・ロード・寿命管理と Editor Play 接続は BS3、固定 Windows x64 Player build と bootstrap は BS4 の上記経路が担う。batch 入口と publish の `Full` 必須は BS5b-1、宣言からの Play 経路は BS5b-2（下記）で上の経路に入った。

### 宣言からの Play 経路（現況）

同じ宣言を日常 Play・検証 Play・published directory の受け取りに接続する経路（Play ボタンの入口、候補の選び方、pin の file、選んだ base の記録、Play を押した時の取得、検証 Play の bridge、観測の注意）は [§35 宣言からの Play 経路](35-declared-play-path.md) に移した。本章は asset の記述を主題とし、入口の手順はそちらを正とする。

宣言と build の組み立てはゲームが所有する。Play に接続するゲームは [host 登録](35-declared-play-path.md#play-の入口の-host-登録) で `BootstrapAssets` と tag policy、承認済みの出力 root を渡す。上書きの準備と計画は Framework の公開 Build API に接続する。Verify Play は `OneStarMaker.Build.Content` が出力先を事前に確認し、`OneStarMaker.Editor` がその結果に応じて build 関数を呼ぶか理由を示して拒否する。

### BuildSystem の後続（BS5a・BS5b-1 から送った事項）

- **S-4d5b から（Planner 実証未達、2026-11-03）:** Content Directory の上の Planner Play（検証 Play `spring-planner-whitebox`: `content:representation=Whitebox`・`world:cellCompanionSet=Planner`）の実証は NO-GO で閉じた。S-4 の目的を達成した完了ではない。
  - 引き取った後続: BuildSystem program §7 の「directory mode の rig の spawn と Planner 実証」の行（2026-11-07 完了、PR #160）。
  - 未達の条件: Title の Start の後に `InGameSession` と Spring `(0,4)` が Stable になり、`Player ready at Cell stream spawn` が出て、rig の `Rigidbody.position` が `WorldCellCatalog.SpawnPosition()` から 1 m 以内にあること。
  - 観測した欠陥: 1 回の検証 Play で、rig が `(0,0,0)` に留まり（spawn `(125,28,1125)` から 1132 m）、`Spring_Cell_0_4` が loaded の直後に unload されて `Spring_Cell_0_0` が載り、`Player ready` が約 3 分出なかった。Start は reflection で `TitleView.OnStartRequested` を呼んで発火していた。rig を spawn に置き直した後の診断では、Whitebox の Cell (4,2) と Events の load、local trigger の VFX 1 件の出現と Cell の unload での回収、major Event `Spring_Event_MultiCellProof` の VFX 2 件の出現と完了での回収が動き、Environment / Cell 単位の Lighting・VFX は build の選択にもロードにも現れなかった（診断であって実証ではない）。一次証拠は判定を行った PC の `artifacts/s-4d5b-phase-c-verdict/`（git 管理外、`SHA256SUMS.txt` 付き。identity `20261103T091410930Z-d377543307574cafa829b30d94255025`、製品は `fb97da0d`）。経緯は commit `771bf66a` 時点の S-4d5b の HANDOFF の §4.2・§5・§7.3（Phase D で削除済み）。
  - 原因（後続の A1 で特定）: `FlyController.Teleport` が `transform.position` だけを書き、補間つき（`Interpolate`）の Rigidbody の位置を書かなかった。Teleport の次のフレームで transform が Rigidbody の古い位置（原点）へ戻り、距離 streaming の最初の Tick が原点を Focus として読んで `Spring_Cell_0_4` を外し `Spring_Cell_0_0` を載せた。Title の `start-button` の submit でも reflection の Start でも、directory mode でも Addressables mode でも同じ現象で、mode に依らない。transform の書き込みが Rigidbody に入らない内部の機構は未解明。`Teleport` は `Rigidbody.position` と `transform.position` の両方を書くように直し、補間つきの Rigidbody で Teleport の後の毎フレームの位置を確かめる EditMode テスト（`FlyControllerTeleportTests`）を足した。
  - `Player ready` が出なかった原因（同じ A1）: bootstrap は止まっておらず（`Flight registered` と入力 ON は起きていた）、行がログから落ちていた。`PlayerScene` がこの行の値に `Vector3` を渡し、App のログの JSON formatter が値を書けずに行ごと黙って落とす（機構は [§12 §3.2](12-telemetry.md#32-ギャップ) の G5）。S-4d5b の Play と後続の A1 の全てのログで、この行は 1 度も出ていない。行の値は 3 成分の `float` に直した（文言は変えていない）。直した後の下の再検証の Play では、この行が 3 成分つきで App のログに出た。
  - 再検証の条件: 後続の修正を含む head で、untitled の空 Scene から検証 Play `spring-planner-whitebox` を 1 回行い、上の未達の条件に加え、`preflight.json` で `Spring_Cell_4_2` が Whitebox の 1 件だけ、local trigger と major Event の VFX の出現と回収、Environment と Cell 単位の Lighting・VFX が選択にもロードにも 0 件、`ContentDeclarationMismatch` と App の Error が 0 件であることを、同じ 1 回の Play で確かめる。App の Error の 0 件は、上の formatter の欠落が残る間は「観測できた行の Error が 0 件」の意味に限る。
  - 再検証の観測（program §7 の行の作業、2026-11-06。製品コードは上の 2 つの修正を含む head）: 上の条件どおりの 1 回の検証 Play（Title の `start-button` の submit で Start）で、次を観測した。`IsSceneStable("InGameSession")` が true、`Spring_Cell_0_4` が Stable（App のログの `OnStabledImpl`）で、Start から最初の診断の移動までの間に unload が 0 件、`Spring_Cell_0_0` の load が全区間で 0 件。`Player ready at Cell stream spawn (125.0, 28.0, 1125.0)` が出て、その直後と約 1.8 秒後の 2 点で rig の `Rigidbody.position` と `transform.position` が spawn と一致した。`preflight.json` の `Spring_Cell_4_2` は Whitebox の 1 件だけで、Full は `RepresentationNotPreferred` で除外された。local trigger の VFX（`Spring_Events_4_2_Burst`）と major Event の VFX（`Spring_Event_MultiCellProof_Burst`）が trigger への進入から 1 秒以内に現れ、rig を戻した後と完了の後に消えた。Cell 単位の Environment・Lighting・VFX は選択にもロードにも 0 件、`ContentDeclarationMismatch`・封鎖の拒否・観測できた App の Error 以上は 0 件。scene の load / unload は Play に入る直前に掛けた Editor の hook で数えたので、その登録より前の区間は観測していない（登録は Title の load より前）。「全ての streaming の Tick で Focus が spawn に在った」ことは観測していない。
- **BS5b-2 から（凍結条件の違反ではない、2026-11-03）:**
  - テストの隙間: AC2 の 2 つの拒否（profile の選択、Addressables の Play Mode が `BuildScriptFastMode` でない）を呼ぶテストが無い。`RunsPlayerContentSmoke` のテストは恒等で分岐の反転を落とさず（S4-1 で `RouteFirstScene` の 3 値の表のテストに置き換えた）、Editor の初回 Scene のロード失敗（別 Scene へ逃がさない）は注入テストが無い。初回 Scene のテストが `"Title"` と等値で比べる（「決まっている」までに弱めてよい）。窓の `OnDisable` の取り消しは EditMode が無い。
  - 局所の整理: `ContentDeliveryPlayBridge.Reset` の Play 状態の検査が `isPlayingOrWillChangePlaymode` だけで、`Apply` と揃っていない（`ExitingPlayMode` の窓で明示の Reset が通る）。`SampleGameBuildPurposes.FirstSceneOf` が `public`（呼び手は同じ asmdef）。`PurposeLaunchSettings` と `ContentDeliveryPlayBridge` が class の間で互いを参照する。Play As の app-config の下位の層の検査は相対 path で読み、file が無ければ空として通す。宣言の照合（`CompareDeclaration`）は記録側の重複 key と手元の別 key の欠落の組を通す（今の宣言の形では起きない）。`OnUpdate` が手で戻す ledger の間も毎 update で JSON を parse する。menu の経路で、直せない拒否より先に Scene を閉じる・ledger を戻す dialog が出る。
  - 既定 cache root の `installed/<contentSet>` が空になっていた観測（From published directory の検証 Play の後。install は成功していた）: 元の観測の手順と、見た root の絶対 path は残っておらず、事後に因果は確定できない。事実として、既定 cache root（`%LOCALAPPDATA%\OSM\ContentCache`）には空の `installed\spring-full` だけがあり、その子の作成・更新時刻が同じ日の EditMode 全件回帰で `PublishedDirectoryReceiveTests` の既定 root への install のテストが走った時刻と一致した。このテストは既定 root に `spring-full/<テスト用 revision>` を install し、teardown で自分の revision だけを消すので、空の `spring-full` が残る。最有力の仮説は、テストが既定 root に残した跡を From published directory の結果と読み違えたこと。install した revision の寿命は [§13「DIST transport と disk cache の境界」](13-resource-system.md#dist-transport-と-disk-cache-の境界) のとおり、次の install の容量確保と明示の Evict でだけ消え、Play の終了・ledger の Reset・窓を閉じることでは消えない。S-5 の W-6（検証済み installed revision だけを登録）の前提とは、この条件つきで矛盾しない。テストは既定 root へ install しないように直した（`EmptyCacheRoot_ResolvesToTheDefaultRoot` は解決の値の比較だけ）。このため保証は、既定 path の解決（このテストと `PurposeLaunchSettingsTests`）と、任意に指定した root への install（Framework の `ContentInstallerTests` 等の一時 root）の組み合わせに縮み、**既定 root への実 install はどのテストも確かめない**。program §7 の「directory mode の rig の spawn と Planner 実証」の行の作業の検証 Play（上の S-4d5b の行の再検証の観測と同じ Play。cache root は Delivery 窓に設定した非既定の root）では、`VerifyPlayLauncher` が install と報告した revision root が、Play を止めた後も `receipt.json` とともに残っていた。この観測は、その 1 件の revision root が停止後も在ったことに限り、全ての revision の寿命や、既定 root での振る舞いは主張しない。
  - 未調査の観測: From published directory の検証 Play の間に `There are 2 audio listeners in the scene` の Warning が多数出た（検証 Play `spring-full` の run では 0 件）。clean worktree の batch の 1 回目が CoreCLR のメモリ確保失敗（`0x8007000E`）で落ち、同じコマンドの 2 回目は通った。
- **S5-0 から（凍結条件の違反ではない、2026-11-23）:** staging の移動が上限を超えて失敗した後に、呼び手の後片付けの `Directory.Delete(staging, true)` も拒まれると、coordinator は outcome を書かずに例外を外へ投げ、publisher は元の失敗を後片付けの例外で覆う（今の振る舞い）。SampleGame の `PlayerBuildPublisher.MoveDirectory`（Player の build の公開）は同じ再試行を通らない。
- **CI 組み込み（BS5b-1 から）:** CI の job そのもの（成功した batch の後に Unity process が終わらない場合の、呼ぶ側の終了監視と timeout を含む）。batch の後に commit と revision の対応を書く道具と、結果 file を消す・写す順は [`tools/ContentPin`](../../../../tools/ContentPin/README.md) に在る（結果 file と入口の file の digest はこの道具が照合する）。R2・HTTP への publish と別 PC での受け取り。`.staging` と `work/` の残置の清掃は Storage program §6「ローカルの残置の清掃」。
- **入力 identity:** 宣言と選択候補の source 状態と設定 snapshot の hash、`content/index`、build を skip する再利用。revision の形式は変えていない。
- **未着手の問い:** 経路の連鎖（source → local の object store → LAN / R2）、object 単位の格納と差分更新、再 build の決定性、Player の実行時差し替え、複数 directory と cross-directory 参照、設定の宣言化と Player の Debug の剥離、known-good の pin の呼び手、日常 Play で宣言に無い content を読んだ時の検出、`outcome.json` の選択・閉包の記録形式、directory に無い OnDemand content を要求した時の振る舞い。
- **検証の残り:** directory mode の封鎖と宣言の不一致 Warning の配線には自動テストが無い（Editor Play と BS4 Player のログで観測済み）。Player の `content/` の manifest は `Object` entry を `ObjectIdHash` でしか持たないので、付随 asset を名前で同定する材料が無い。

---

## 5. 拡張ガイド

### 新しい Variant を運用する

Scene 側の Payload リストに参照と Variant を宣言し、通常経路では materialization と project selection policy が要求する表現を選択できるか確認する。現在の SampleGame の標準入口は Full / Whitebox（§4）であり、任意の名前を旧 whitelist に足すだけでは通常 build / Play へ接続されない。新しい選択規則が必要なら別スライスで採否を決める。選択済み content を build・install し、起動表現を固定する手順は [§20](20-variant-checkout-workflow.md) と [§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set) を使う。

### Scene 以外のアセット種別を AssetDescription 化したくなったら

SampleGame の本番経路の materialization は SceneResourceMap を入力にする。root の GUID を直接渡す入口（§4「利用者が指定した root からの materialization」）は型を問わないが、探索と選択要件は持たない。Prefab / Texture を含む fixture build の成功は、本番の非 Scene Description の探索・選択が実装済みであることを意味しない。実需要が出たら、型と探索 adapter、logical / physical identity、依存閉包、選択要件の境界を別の実装 HANDOFF で決める。旧 `AssetDescriptionCollector` / `IAssetDescriptionSource` への登録だけを通常 Content Directory の拡張手順として使わない。
- 注意: 計画段階で Prefab/Audio/Texture/Generic の個別 Description 型を作ったが、**実需要が出るまで作らない方針で剪定済み**。「あるけど使われない型」を増やさないこと。
  AssetType 自体は `AssetKey` のメタ情報として採用済みで、カテゴリ別 cache / budget の次パスで使用する。

### 起動時の Scene Variant

起動時の一回解決は実装済み（[§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set)）。通常は `content:representation`、`SceneAssetDescription.Load(variant)` は Addressables 互換側である。実行中切替や第二の解決源は作らない。Play / Player の再起動が切替である。

---

## 6. 既知の制約・落とし穴

- transport v1 の SHA-256 pin は bytes 同一性を保証するが、配信元の真正性を単独では保証しない。署名、認証、latest channel、delta/resume、CDN、他 target は後続範囲である。
- sourceFiles と sourceClosure は案内と Editor の上書きの計画のための metadata である。Runtime は source AssetDatabase、materialization、checkout report を再走査しない。
- `AssetDescription` を SO に変えてはいけない（埋め込み構造が壊れる、§3 参照）。
- フィールド名変更時は `[FormerlySerializedAs]` を必ず付け、Editor 側の `FindPropertyRelative` は新名へ追従させる。
- Payload は primary GUID のみ宣言。通常 build の子依存は §4 の materialization snapshot と Content Directory build で扱う。
- 旧 group snapshot/filter は通常入口から切断済み。旧経路の中断時堅牢性はここで検証済みとせず、再利用する場合も別途確認する。通常 build の前提作業として旧経路を復活させない。
- `ScenePayload`（Obsolete alias）は実質未使用。削除候補。

---

## 7. 関連ファイル

- Runtime: `unity/Assets/OneStarMaker/Scripts/Runtime/AssetDescriptions/`
- BuildSystem: `unity/Assets/OneStarMaker/Scripts/Editor/Build/`
- Pure selection: `unity/Assets/OneStarMaker/Scripts/Editor/Build/Selection/`
- Production materialization: `unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization/`
- Content Directory build: `unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/`
- Build content root と Runtime directory owner / index / gate: `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/`
- SampleGame selection と Editor 入口: `unity/Assets/SampleGame/DependOnAll/Editor/Build/`
- Scene 連携: `unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/SceneResource.cs`, `SceneResourceMap.cs`
- 既存資料: [13. リソースシステム](13-resource-system.md)（AssetType は cache 用メタとして採用済み。AssetResidentCache(常駐キャッシュ + per-category budget)実装済み）
- ワークフロー: [20. Variant チェックアウトワークフロー](20-variant-checkout-workflow.md)

> 注: 旧「17. Variant BuildScript レビュー」はファイル未保存のまま失われたため欠番（git 履歴にも存在しない）。
