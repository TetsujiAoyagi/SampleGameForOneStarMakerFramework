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

旧 `BuildVariantProfile → Collector → VariantWhitelistBuilder → group snapshot/filter → Packed build` は通常入口から切断済みである。残存ファイル・案内のみのメニューは [§20](20-variant-checkout-workflow.md) に集約し、ここから再実行を指示しない。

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
`OneStarMaker.Build.Materialization`と`OneStarMaker.Tests.Editor`から参照される。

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
置換案内のみで group mutation を実行しない。SampleGame の Editor 入口は本番の `SceneResourceMap` を
materialize し、後述の project policy で選択して Content Directory build へ渡す。季節 policy のあと
bootstrap Scene と SceneResourceMap を compose する。Runtime の directory 管理は BS3、Player build と
Player bootstrap は BS4、配信は DIST で実装済みである。
materialization や Editor build の成功だけをこれらの成立と同一視しない。
`FindDependency` の lookup key は canonical lowercase GUID を渡す契約である。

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
  （workspace 自体は残す）。approved root から workspace までの各 segment と中の directory に reparse point
  （junction・symbolic link 等）が 1 つでもあれば、何も消さずに build 前の失敗にする。他 process の lock で
  消せない場合も Unity の build を始めない。mode は `outcome.json` の `buildMode` に記録する。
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

### 単位に分けた build（現況）

`BuildContentRequest` に任意の単位の宣言 `BuildUnitLayout`（public、`OneStarMaker.Build.Selection`）を渡すと、coordinator は同じ選択・projection から、
1 つの revision を単位ごとの正規の Content Directory に分けて build する。宣言の無い build は今の 1 directory の経路をそのまま通る（単位のために transport manifest の DTO・生成 root の serialize の欄・install の receipt に欄を足していない）。
単位は配布・取得・install・登録の単位で、取得と登録の規則は [13 章](13-resource-system.md)「単位の索引と取得」「単位に分けた revision の登録」にある。
Editor の Play の入口・起動の設定・SampleGame の宣言は単位を使わない（SampleGame は単位に分けていない）。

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
- **確かめた範囲:** 合成 fixture 1 つ（5 単位、単位の木の深さ 3、1 つの texture を 2 つの単位が直接参照）の製品の build・publish・取得・登録（[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)
  「製品の経路で単位を作って載せる（Editor、6000.6.9f1）」）。SampleGame の今の置き場が軸 B に合っているか（payload を持たない論理 node、`Seasons/Materials/` の共有の置き場、
  兄弟の lighting data の参照、SceneGraph と folder の親子のずれ）は、SampleGame を単位に分ける時に adapter の検査が示す。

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
  base と違う宣言の名前、base と違う target、transport manifest の SHA-256 の形（小文字 16 進 64 字。install の receipt の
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
    作り直せない）。記録が「あり」で、欠けた root の記録の閉包に編集が無ければ、その root はどこにも出ない（認めを求めない）。どの root の閉包にも
    当たらない編集は `UnmatchedEdits` に残り、状態を変えない。
  - **作り直せない root の理由（`ContentOverlayUnbuildableReason`）:** `SourceAbsent`（source の欠けた selected の root で、記録の閉包に編集を含む）、
    `NotInBase`（source の欠けた selected の root で、記録に無い。base にも上書きにも無い root になる）、`RecordMissing` / `RecordUnsupported` /
    `RecordInvalid`（記録が無い・未対応の版・壊れている base では、欠けた selected の root を、編集が 0 件に見えても全て作り直せない root にする）、
    `NotInLocalSelection`（記録にあって手元の選択に無い root で、記録の閉包に編集を含む。root の file が手元にある Scene で key が渡されていれば
    他の供給元）。作り直せない root は、当たった編集と手元に無い file（materialize が見た欠けと、記録の asset のうち手元で解決しない物の base の path）
    を持つ。
  - **状態と認める口:** 状態は `NotRequired`（上書きに入れる root も作り直せない root も無い）、`BuildRequired`、`UnbuildableOnly`（上書きに入れる root が
    無く、作り直せない root がある。build は要らないが、編集の影響を受ける root が base の版で動くので `NotRequired` と同じに扱わない）。他の供給元と
    当たらなかった編集はどの状態でも残る。build の request（`BuildContentRequest(ContentOverlayPlan)`）と前回の上書きの受け取り
    （`ContentOverlayPlan.GetReusableResult`）は `BuildRequired` の計画からだけ作れる。作り直せない root が 1 つでもあれば、その集合と完全に一致する
    集合を `Acknowledge` で認めた計画でなければ、report も成果物も作る前に `InvalidOperationException` になる。集合の同一性は logical key・kind・
    表現・root の GUID で、部分集合や前の計画の集合は `ArgumentException` で拒む。作り直せない root は上書きに版を持たず、base の entry から載る
    （[13 章](13-resource-system.md)「base と上書きの登録契約」）。通知して続けるか止めるかは呼び手が決める。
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
  - **検出に現れないもの（既知の制約）:** 閉包が持たない依存（script、`Packages/`、import 時の依存、project の設定）。削除（消した asset は source の
    欠けになり、他の編集が当たれば作り直せない root になる）。記録の無い base で、依存の file だけが欠けた root と、既にある asset だけを指す root の
    宣言を手元で足した場合（後者は base にも上書きにも無い root になり、Play では解決の失敗になる。古い版は出ない）。build の間に書き換えて戻した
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
  （CI は manifest の版で読める）。版 0 でも超える manifest は今までどおり失敗する。記録の無い base では、部分 checkout の計画が欠けた selected の
  root を全て作り直せない root にする（全ての source がある checkout は `sourceFiles` との path の比較で今までどおり決まる）。
- **manifest の大きさ:** JsonUtility は入れ子の欄を省けないので、記録を持たない manifest も版 0 の空の欄を書く（compact な JSON で
  `,"sourceClosure":{"version":0,"roots":[],"assets":[],"groups":[]}` の 65 bytes。publisher の整形した出力ではそれより大きい）。記録を持つ manifest は
  さらに大きい。manifest の bytes に依る判定は、この増分で境目の答えが変わりうる: install の予約（`ContentInstaller` は manifest の bytes を予約に
  数えるので、境目の install は `BudgetUnsatisfied` に変わりうる）、installed の `transport.json` を含む cache の使用量と追い出し（`ContentCacheStore`。
  追い出される revision が変わりうり、pin で追い出せない時は `BudgetUnsatisfied` に変わりうる）、publish の読み直しの上限（記録を版 0 にしても、
  元の manifest が上限の手前の増分の幅にあった publish は失敗に変わりうる）。予約と使用量の数え方、予算と上限の検査は変えていない。

単位に分けた build の result（上の「単位に分けた build」）は `ContentTransportPublisher.PublishUnits(result, 公開先)` だけが publish でき、今の `Publish` は拒む
（`PublishUnits` は 1 directory・`Incremental`・上書きの result を拒む）。1 directory の公開の芯（staging・manifest の生成と読み直し・同じ volume の move）は両方で同じ関数を使う。

- **出力:** 単位ごとに `<公開先>/<単位の identity>/`（今の manifest v1 と `content/`）を、今の 1 directory の公開物と同じ形で公開先の直下に並べる。各単位の manifest の `revision` は単位の identity、
  `files`・`sourceFiles`・`index`・`sourceClosure` はその単位の root と閉包の範囲に絞り、`declaration` は全ての単位で同じである。今の取得元の照会（revision を指定した照会に
  `<revision>/transport.json` で答える）に単位の identity を渡せば見つかる。revision の索引は `<公開先>/<revision>/revision.json`（形と読みは [13 章](13-resource-system.md)「単位の索引と取得」）で、
  計画の digest（宣言と単位ごとの root の key の正規化した列の SHA-256）、単位ごとに名前・親・identity・manifest の SHA-256・content の bytes・build の所要・root の key、複製の表を持ち、並びは値から決まる。
- **公開の完了の境界:** 全ての単位を公開し、各単位の `transport.json` を読み直して digest を求めた後に、最後に索引を staging から公開する（索引の公開が revision の公開の commit point）。
  途中の失敗では索引を公開しないので、公開された索引は欠けた単位を指さない（先に公開した単位は索引から指されない公開物として残り、取得元の掃除は今の publish と同じく対象外）。
  公開の前に、索引の entry の一覧が各単位の manifest の `index` と build の時に記録した単位の root の entry と一致することを確かめる。
- **やり直し:** 同じ result の publish のやり直しで単位の公開物が既に在る時は、その `transport.json` の digest が今回の値と同じなら再利用し、違えば失敗する（索引は公開しない）。
  比べるのは `transport.json` の digest だけで、公開済みの `content/` の file の中身は見ない。公開済みの file の外部での削除・改ざんは、取得の時の検証で見つかり、再公開で直す。
- **head:** 単位の publish は取得元の head を書かない（head は 1 directory の publish の物で、取得元の head と pin の file から単位の revision を見つける形は無い）。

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

`SampleGame/DependOnAll/Editor/Build/` の `SampleGameBuildPurposes` が 6 つの宣言（`all-full`、`spring-full`、`spring-whitebox`、`spring-full-whitebox`、`bs4-spring-full`、`spring-planner-whitebox`）を持ち、`SeasonSceneTagPolicy` が node 水準の tag を導く。`SampleGameContentBuild` は宣言を受けて本番 `SceneResourceMap` の複製、materialization、resolver、Content Directory build を接続する。Framework の selection core と成果物 schema に季節名を持ち込まない。

- root は全宣言で `InGameScene` / `OutGameScene`。filter は `Season` と `Role` で、tag の無い dimension は中立。`Season` は祖先の `Season_*` から、`Role` は SampleGame.InGame の `CellCompanionRoleClassifier` から導き、規則を複製しない。
- 各宣言の Role の filter は `RuntimeDefaults` の `world:cellCompanionSet` から `SeasonSceneTagPolicy.RolesIncludedBy`（SampleGame.InGame の `CellCompanionPolicy` から導出）で作る。`spring-planner-whitebox` は Planner（Role = Events のみ）、表現 `First [Whitebox, Full]` で、Environment・Cell Lighting・Cell VFX を含まない 70 件になる。
- 表現の対応: Full = `First [Full]`、Whitebox = `First [Whitebox, Full]`、Full と Whitebox の同梱 = `All [Full, Whitebox]`。
- Editor メニュー `Tools/OSM/Content/Build <contentSet>` が宣言ごとにある。BS4 coordinator は `bs4-spring-full` 宣言を引数に呼び、Player の baked config（`cellCompanionSet`・representation）を宣言から写す。bootstrap composer と BS4 の fixture composer は resolver の後に合成する。
- 付随 asset の実例は `Spring_Events_4_2:Burst`・`Spring_Event_MultiCellProof:Burst`（`.vfx`）と `InGameSession:Lit`（`DemoCellLit.mat`）。
- menu の `Build <contentSet>` は `Incremental` で build し、publish しない。BS4 coordinator と batch 入口は `Full` で build して publish する。
- batch 入口 `SampleGameContentBatch.BuildAndPublish` は `-batchmode -executeMethod … -osmPurpose <宣言名>` で呼び、宣言を `SampleGameBuildPurposes.Find` で引いて `Full` build と publish（`artifacts/bs2b/transport/<identity>`）を行う。結果 file `artifacts/bs2b/batch/last-result.json`（identity・publishPath・manifestSha256・declaration・buildMode・exitCode）は開始時に消し、一時 file から move で確定する。終了コードは 0 成功、2 引数の誤り、3 選択の issue、4 Unity build の失敗、5 publish の失敗、1 その他で、全ての分岐で `EditorApplication.Exit(code)` を呼ぶ。0 以外では結果 file に `exitCode` と理由だけを書き、その実行が作った published directory だけを消す（結果 file の確定の失敗を含む）。
- 成否の正は process の終了コードで、呼ぶ側は終了コード 0 の時だけ結果 file を読む（Unity が method を呼ぶ前に終わる場合、たとえば project の lock や compile error では、前回の結果 file が残る）。結果 file の欄は BS5b-2 の From published directory が期待値として読む。pwsh の wrapper は持たない。
- **既知の制限（2026-11-03）:** 成功した batch の後に Unity process が終了しないことがある（Unity 6000.6.0f1 の既知の native 終了 stall。[Harness README](../../../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)）。clean checkout の batch（約 23〜29 分）では、結果 file の確定と publish の log の後、30 分待っても process handle が signal しなかった。CI が成功した batch を終了コードだけで判定できることは未実証である。失敗経路の実 process の終了コード（未知の宣言名で 2）は観測済み。

この入口は Editor の content 生成用である。生成 directory の Runtime 登録・ロード・寿命管理と Editor Play 接続は BS3、固定 Windows x64 Player build と bootstrap は BS4 の上記経路が担う。batch 入口と publish の `Full` 必須は BS5b-1、宣言からの Play 経路は BS5b-2（下記）で上の経路に入った。

### 宣言からの Play 経路（現況）

同じ宣言を日常 Play・検証 Play・published directory の受け取りに接続する。宣言を 1 つ選ぶと mode・表現・runtime 既定値・成果物が手入力なしに揃い、揃わない時は別の経路で黙って動かずに拒否する。経路は全て `SampleGame/DependOnAll/Editor/Build/` にあり、Framework は宣言の意味を知らない。

- **Play ボタンの入口**（`PlayEntryInterceptor`。規則は `PlayEntryDecision`、順序は `PlayEntryTransaction`、候補は `PlayEntryCandidates`）: 通常の Play を押すと `ExitingEditMode` で判定し、設定を補う必要がある時だけ Play を取り消し、次の idle tick で判定をやり直して 1 回の Play の ledger を置き、`EnterPlaymode` で入り直す。利用者が選ぶのは RunPurpose と経路（Source / Built / Built + open scenes / Built + local edits）で、`EditorUserSettings`（git 管理外）に残り、初回は `spring-full` / Source。判定は上から最初に当たった行で決まる。
  1. batch、または開いている Scene の名前が `InitTestScene` で始まる Play（PlayMode テスト）は素通り。同じ接頭辞の利用者の Scene も素通りし、record に理由が出る。EditMode テストの `EnterPlayMode` は Scene 名で区別できないので通常の Play と同じ判定に通る。
  2. 実効 mode が directory（ledger、mode の明示、pair だけの暗黙）で、起動が再利用しうる Scene が開いていれば拒否する（回復: 空 Scene で Play）。ただしその直前に 1 行だけ例外がある: 1 回の Play の ledger があり、手で戻す ledger が無く、入口が準備した snapshot の session が今開いている Scene と一致する時は素通りする（`SnapshotReentry`。入口自身の `EnterPlaymode` の中だけで、それ以外の `ExitingEditMode` で当たれば取り消して `Blocked` にする）。
  3. 1 回の Play の ledger があれば素通り（Play As、検証 Play、入口自身の再 Play）。
  4. 明示設定（`content:runtimeMode`・`installedRevisionPath`・`manifestSha256`・`editor:contentOverlayPath`・`editor:contentOverlayIdentity` のいずれかが JSON・環境変数・コマンドラインのどこかにある。空文字を含む）があれば素通りし、値を書かない。実効 mode は上書きの 2 key を見ず、mode の 3 key だけで決める。上書きの key だけがある時も入口は介入せず、起動が key を読む（[§4.7](04-app-startup.md#47-設定の読み込みappconfig)「上書きの起動の設定」）。上の行 1〜3 は、上書きの key があっても今までどおり先に当たる。実効 mode が addressables で Play Mode Script が `BuildScriptFastMode` でない時は拒否せず「既存 build を読みうる」と Warning に出す。
  5. Variant profile、制御する key の外の値、コマンドラインの同じ key で拒否する。経路 Source では app-config の下位の層が空でないことも拒否する。
  6. 経路 Source は `PurposeLaunchSettings.PlayAs` の環境変数を置いて入る。Play Mode Script が Fast Mode でなければ揃えて 1 行出す。保存先は `Library/AddressablesConfig.dat` で元に戻さない。
  7. 経路 Built は installed cache から、新しい install から順に検証し最初に通った revision を使う（取得で選んだ base の記録があれば、その entry の時刻を選んだ時刻と比べて新しい方で読む。下の「選んだ base の記録」）。checkout の pin の file にその宣言と target の pin があれば、pin の組の install だけを検証し、他の install へ切り替えない（下の「pin の file」）。飛ばした revision は Warning に出る。候補が無ければ取得元から取得して待ち（下の「Play を押した時の取得」）、取れなければ拒否し、黙って Source にしない。再利用しうる Scene が開いていれば拒否する。
  8. 経路 Built + open scenes は、Built と同じ候補の選び方で、開いている全 Scene を Play 前の複製（Dirty の in-memory の内容を含む）にして同じ Play に載せる（S0-d）。Scene reload が無効、`playModeStartScene` が既に非 null、JSON の層に空でない `content:firstScene`、新規未保存・UICommon・同名 2 つの Scene、載せる Scene が無い（空の新規 1 つだけ）の時は拒否する。`content:firstScene` は置かない（開いている Scene から始まる）。複製と空の開始 Scene は `Assets/OsmPlaySnapshot/<pid>_<process 開始時刻>_<乱数>/`（git 管理外）に置き、元の Scene の file・Dirty・path は変えない。複製の SHA-256・由来（`snapshot` / `directory`）・取り込み・複製の残りは record と詳細窓に出し、Console の 1 行は Play の後にも出す。停止、Play に至らない idle、準備の例外で `PlaySnapshotSession` が置き場を消し `playModeStartScene` を戻す。Editor の異常終了で残った置き場は、次の Editor の起動と次の準備で、folder 名の pid と開始時刻から死んだ process の物だけを回収する。入口は起動時に要求する Scene の規則（SceneResourceMap にある Scene 名）を `PlaySnapshotSession.Prepare` に渡し、map にある複製は全て lifecycle に入る（S3-3。規則の引数は必須で、Framework は既定を持たない）。複製は要求時解決の候補になり、起動の後に unload して再要求しても複製から読み直す（[§13](13-resource-system.md)「Editor snapshot の供給元」）。同名の Scene が複製以外の path から載った時は、由来を `snapshot->other` と record に書き Warning を 1 回出す。複製の準備（`EditorSceneManager.SaveScene(…, saveAsCopy: true)`）は、その時点で Dirty の asset を file に書く（S3-3 の動作確認で、保存していない asset の編集が file に書かれ Dirty が倒れた。元の Scene の file と Dirty は変わらない）。実測（S0-d の判定 C、Unity 6000.6.0f1、1 回ずつ）: 押下から Play 開始まで約 10〜15 秒（Domain Reload 有効で約 101 秒）、そのうち複製の準備は約 0.8〜4.3 秒。経路 Built の拒否（G18）と明示の directory 設定の拒否は変えない。
  9. 経路 Built + local edits（S3-4b）は、取得した目的 build（base）に手元の編集の上書きを重ねる。候補の選び方・拒否の行と順・複製は Built + open scenes と同じで、通った時だけ rule が `LocalEditsRoute` になる（今ある 3 経路の判定と置く値は変えない。保存した経路の値を知らない古い code は `Source` と読む）。tick の順は、未保存の asset の列挙 →（1 件以上なら確認 →「保存して続ける」なら保存）→ 複製の準備 → `AssetDatabase.Refresh()` → compile 中・import 中なら止める → 上書きの段 → compile 中・import 中なら止める → 1 回の ledger → 計画の公開 → `EnterPlaymode` で、判定が拒否した Play ではどの段も走らない。例外は今までどおり複製を解除して `Blocked` にする。
     - **未保存の asset:** 複製の保存（`saveAsCopy`）は Scene が参照しない物も含めて Dirty の asset を全て file に書く（[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「Editor の Play の入口からの上書き（6000.6.9f1）」）。入口は複製の前に `Assets/` の下の load 済み・persistent・Dirty の object（`.unity` を除く）を挙げ、1 件以上なら、その一覧と「続けると、project の保存していない asset を全て保存する」の文で確認を出す。保存して続けるなら `AssetDatabase.SaveAssets()` の後に進み、保存した編集は計画に入る。やめるなら何も書かずに `Blocked`。0 件なら確認を出さない。0 件は未保存の asset が無いことの証明ではなく、列挙に掛からない Dirty（Undo の履歴、sub-asset、Dirty の Scene、prefab の編集中、未適用の import の設定は測っていない）は確認なしで複製の保存に書かれうる（既知の限界）。確認を省く設定と「今後表示しない」は無い。判定用に `SessionState` の `OSM.PlayEntry.SaveAssetsResponse.v1` に `save` か `cancel` を先に置くと、dialog の代わりに確認の段で 1 回読んで消す（0 件の時も消す）。
     - **上書きの段:** host の関数（`SampleGameContentBuild`）が、検証した install の結果を base に、欠けを許す materialize → 選択 → 合成（欠けの記録を引き継ぐ）→ 計画を呼ぶ。「他の供給元」は今準備した複製のうち SceneResourceMap にある Scene、上書きの contentSet は `<宣言の名前>-local-edits`、成果物の root は `artifacts/bs2b`。計画が `NotRequired` か `UnbuildableOnly` なら build も再利用の確かめもせず、置く値は Built + open scenes と同じ。`BuildRequired` なら今回の作り直せない root の集合をそのまま認め、前回の上書きを受け取れればそれを使い、無ければ build して、上書きの key 2 つ（[§4.7](04-app-startup.md#47-設定の読み込みappconfig)「上書きの起動の設定」）を足す。build の失敗（issue の code と対象を理由に含む）と、計画・再利用の確かめの例外は `Blocked` で、検査を省いた結果（`NotRequired`・`Reused`）を作らず、他の経路の値で Play に入らない。成功した上書きの成果物は失敗の後も消さない。
     - **作り直せない root:** 止めずに Play に入り、今回の計画の集合を Play のたびに Warning（組ごとに 1 行、8 件を超える分は残りの件数）・record・詳細窓（全件）に出す。組は Play で起きることで分ける: base の版で載る（`SourceAbsent`・`NotInLocalSelection`）、要求すると失敗する（`NotInBase`。base にも上書きにも無く、古い版も別の物も出ない）、どちらか見分けられない（`RecordMissing`・`RecordUnsupported`・`RecordInvalid`）。黙らせる設定は無い。Play に入れたことは、編集が全ての root に反映されたことを意味しない。記録の失敗（`ReuseRecordFailure`）も Warning と record に出して Play に入る。
     - **検査を省かない:** 「build 0 回」の Play でも、選択の準備と計画（閉包の file の hash）は毎回走り、`BuildRequired` では再利用の確かめ（成果物の全 file の hash）も走る。record は所要を 4 つの欄（選択の準備、計画、再利用の確かめ、build）で持ち、行わなかった段は `not-run` と出す。上書きに入れた root の数と、作り直せない root の数（組ごと）も出す。閾値は持たない。
     - **起こること（構造から）:** 開いている Scene だけの編集は、保存していてもいなくても複製が届けて build しない（Scene の保存の hook が `SceneResource` などを書き換えた時は、その asset の編集として上書きが作られる。複製の保存でもこの hook は走る）。編集の無い Play と、前回の上書きと同じ編集の Play は build 0 回。部分 checkout では作り直せない root の通知が出るだけで、Play は止まらない。記録の無い base と部分 checkout の組では、欠けた root が編集が無くても毎回作り直せない root として出る。shader の検証を通さない script の編集（例: URP の Lit の material の `_BaseColor` だけを変える）は、Unity が保存と再 import で他の property を揃えて Dirty に戻すので、入口の保存の後の `Refresh()` で再び未保存になり、次の Play で確認がもう一度出る。保存し直すと source が変わり、上書きは作り直される。Inspector の編集では起きない。
     - **record の突き合わせ:** 入口がこの経路で介入した Play では、record は計画した上書きの identity と、起動の log の上書きつきの登録の行（`ContentOverlayPlayConfig.RegisteredLogMarker`）の identity を突き合わせる。違う identity、計画に無い登録、計画したのに要求時解決の行（`[AppInit] Content resolution: `）か Play の終わりまでに登録の行が無い時は、`overlayCheck=mismatch` で `StartupFailed` にし、後の `EnteredPlay` で上書きしない。素通りした Play では観測した identity だけを出す。照合は identity だけで base の revision と path を見ず、登録の行は session を `AssetManagement` に install する前に出るので、install の失敗でも `matched` になりうる（後続は program §8 の S5）。

  Console の 1 行と詳細窓（`Tools/OSM/Play Entry`。Toolbar の要素は既定で見えないことがあるので、Editor セッションの最初の Play で focus を奪わずに開く）は、同じ `PlayEntryRecord` から policy（Play の前の規則と計画）と record（観測した事実）を別々に示す。record の状態は `EnteredPlay`、`Blocked`、`StartupFailed`（取得を待つ間は `Acquiring`。下の「Play を押した時の取得」）で、`EnteredPlayMode` から 15 秒の Error / Exception を起動の失敗として数える。initializer の成功は Runtime の log だけでは判定できないので `unknown` と出す。
- **「known-good の自動適用はしない」と Play ボタンの入口の境界:** [§4.7](04-app-startup.md#47-設定の読み込みappconfig) の文は、Runtime が未指定時に cache の pin を見ないことを指す。入口は別で、(a) どの層にも key が無い時にその Play の間だけ `content:runtimeMode=addressables` を置くことは directory を選ばないので自動適用ではなく、(b) 利用者が Built の経路を選んだ時に、その Play の中で再検証した revision の pair を 1 回の ledger で置き record に残すことは、利用者の選択の下で候補を使う行為である。入口は JSON や既定値を commit せず、明示設定を書き換えない。
- **Play As**（`Tools/OSM/Play As/<宣言名>`、`PlayAsLauncher`）: `PurposeLaunchSettings.PlayAs` が宣言を config の key=value と環境変数名（`SAMPLEGAME_` + key の `:` を `__` にした大文字）へ写し、`content:runtimeMode=addressables`・表現（`Full` は `assets:sceneVariant` を置かない）・runtime 既定値を Editor process の環境に置いて Play する。Play の前に、Play mode・compile 中、Variant profile の選択（Production の `""` を含む）、制御する key の外の値、コマンドラインの同じ key、`Full` で app-config の下位の層が空でないこと、Addressables の Play Mode が `BuildScriptFastMode` でないことを拒否する（[§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set)）。
- **共通の ledger**（`ContentDeliveryPlayBridge`、`SessionState` の `OSM.ContentDelivery.PlayBridge.v1` と process 環境変数。どちらも Editor process と共に消える）: Delivery 窓の「Use For Next Play」（手で戻す）と Play As・検証 Play（1 回の Play で戻す、欄 `resetAfterOnePlay`）が同じ ledger に元の値を残す。1 回の Play で戻す ledger は `EnteredEditMode`、または `isPlaying` と `isPlayingOrWillChangePlaymode` が両方偽の idle で戻す（`ExitingPlayMode` の間は `isPlaying` だけが真なので戻さない）。手で戻す ledger が残っている間は 1 回の Play の経路を拒否し、欄の無い旧 ledger は手で戻す ledger と読む。
- **検証 Play**（`Tools/OSM/Content/Verify Play/<宣言名>`、`VerifyPlayLauncher`）: `VerifyPlaySequence`（Unity 非依存の段の列）が `Full` build → publish → manifest の宣言の照合 → install → bridge → `EnterPlaymode` の順に進み、bridge 以降の失敗では ledger を戻す。2 つの入口は 1 つずつしか走らない。開始前に、起動時に開いている Scene が content directory の代わりに再利用される場合（SceneResourceMap の Scene 名、`UICommon`）を拒否する（menu からは Scene を閉じて空 Scene で続けるかを確認する）。install の後と bridge の直前に取り消しを確かめる。
- **From published directory**（Delivery 窓の Published directory モード）: batch の結果 file（`last-result.json`）を選び、`transport.json` の SHA-256 → identity → 宣言の順に照合してから install し、検証 Play と同じ段で Play する。照合に落ちた directory は install しない。窓は標準経路の実効 cache root を表示し、窓を閉じると進行中の受け取りを取り消す。
- **取得の操作**（`Tools/OSM/Play Entry` の窓の「Acquire content: <RunPurpose>」と Cancel、`ContentAcquireLauncher`。経路が Source でない時に出る）: 入口で選んである RunPurpose の宣言について、host の取得元の列（`ContentOriginSettings`）から、checkout の pin の file にその宣言と target の pin があれば pin の組を、無ければ head の 1 件を取得・検証・install する（[13 章](13-resource-system.md)「取得元と取得」、下の「pin の file」）。利用者の入力はボタンの押下だけで、所在・digest・revision は入れない。取得元の列は、手元の publish 済みの directory（既定は `artifacts/bs2b/transport`、id `samplegame-local-publish`）と、任意の LAN の取得元（id `samplegame-lan`。13 章「HTTP の取得元」）で、当たる順は手元 → LAN、どちらも申告の digest を認める（`AcceptDeclared`）。設定は任意で `UserSettings/OSMContentOrigin.json`（git 管理外）を手で編集する: `originRoot`（手元の root の絶対 path）と `lanBaseUrl`（LAN の server の絶対の http(s) の URL。空なら LAN の取得元を足さない）。この file は取得の開始のたびに 1 回だけ読み、無い・空・壊れている・相対 path の時は既定の root を使い、`lanBaseUrl` が絶対の http(s) の URL でない時は LAN の取得元を足さずに手元だけで取得する（どれも壊れている・相対・URL でない理由を Warning に出す）。場所の directory が無くても拒まず、取得元が「無い」と答える。cache root と budget は Delivery の窓の設定を使う。
  - **始まる条件と走り方:** Play の間・Play への移行の間・compile と import の間は、設定を読まずに `Rejected` と理由を返す（cache に触れない）。`Start` は main thread の同期の区間で設定を 1 回だけ読み、その写しから要求と取得元の列を作り、調停・install は thread pool の上で走らせる（Editor の main thread を塞がない）。結果の後の処理（選んだ base の記録、Play が使う revision の確かめ、Console）と、直近の結果を置いて走っていない状態にすることは main thread で、この順に行う。設定の読みや要求の作りで例外が出た時は、その番号の `Failed`（理由つき）を直近の結果に置き、`Start` の外へ出さない。dialog は出さない。走っている操作と直近の結果と進捗は domain の間だけ持ち、domain reload で失われる。終わった操作の結果は、別に操作の id ごとに `SessionState` の `OSM.ContentAcquire.Outcomes.v1` へ直近 8 件まで残り、reload をまたいで Editor の process と共に消える（待ち手は id で結果を読む。番号は reload の後に 1 から振り直される）。選んだ base の記録は残る。
  - **合流:** 走っている間の `Start` は、取得の入力（宣言、cache root（大小文字と末尾の区切りを無視して比べる）、budget、`originRoot`、`lanBaseUrl`、pin の file から読んだその宣言と target の pin の組）が走っている操作と同じなら合流し、走っている操作の番号を返す（取得元への取得は 1 回）。どれかが違えば新しい番号の `Rejected` で、走っている操作は古い設定のまま続く（変えた設定は次の操作から効く）。取消（Cancel）は操作の全体に効く。合流した要求の数と、番号ごとの終わりを待つ口は無い。
  - **進捗:** 走っている間、窓は 1 行（`#<番号> Acquiring content from <取得元の id>: <渡した bytes> of <全体の bytes> bytes`。content の bytes がまだ無ければ `(looking up the origins)`）を出す。値は 13 章「進捗」で、`ProgressJson`（public static。欄は `operation`・`originId`・`deliveredBytes`・`totalBytes`。新しい操作の始めに `operation` をその番号にし bytes を 0 に戻す。どの thread から読んでもよい）でも読める。
  - **取得の間の Play:** 取得の操作が走っている間（`IsRunning`）は、入口の候補の段は候補を検証せずに拒否する（固定の句 `Content acquisition is running; cancel it or wait until it finishes, then press Play again.`。判定の規則と回復の値は変えず、候補なしとして扱う）。候補なしの判定になった Play は、下の「Play を押した時の取得」で走っている操作に合流して終わりを待ち、終わった後に候補を検証し直す（取得を配線しない呼び手では今までどおり拒否で止まる）。取得は Play の間と移行の間に始まらず、入口の検証・ledger・`EnterPlaymode` は 1 つの同期の呼び出しの中で続き、依頼の処理は入口が何もしていない時だけ取得を始めるので、同じ Editor の中では、入口が検証した revision を登録の前に取得が消す順は起きない。転送の間は cache の lock も持つので、Delivery の窓の install も `Busy` になる。
  - **script の reload の直前の取消:** script の reload（実 compile と `RequestScriptReload`。domain の unload）は取得の終わりを待たない。launcher は `AssemblyReloadEvents.beforeAssemblyReload` で、(1) その domain の受け付けを閉じ（以後の開始は設定を読まずに `Deferred`、理由は reload の後に始められる旨。新しい domain で開く）、(2) 走っている操作を取り消し、(3) worker の task の終わりを上限 5 秒まで待ち、(4) その操作の結果を保存して走っていない状態にする。結果は `Canceled` で、欄 `interruption` が `CodeUnload`、理由は reload で取り消した旨の文になる。利用者が既に Cancel していた操作は `interruption` を空のまま利用者の取消として残す（例外は下の「at-least-once の範囲」）。reload の直前の結果は、Play が使う revision の確かめ（content の tree の全体の検証）を行わない（reload を待たせない）。上限までに worker が止まらなかった時は、止まらなかった旨の理由の `Canceled`・`CodeUnload` を残して Warning を出し、reload は worker が止まるまで Unity が待つ。**5 秒は callback が main thread を返すまでの上限で、reload が始まるまでの上限ではない**（worker が取消を見ない区間の長さは [13 章](13-resource-system.md)「まだ保証しないこと」）。取得は reload をまたいで続かず、**reload の後に自動で始め直さない**: 窓と Play は利用者がもう一度押し、依頼は処理中の file が戻って処理し直される。reload で止まった取得の後の cache の状態は、下の実測の切り所で見た範囲だけを言う。Console は `#<番号> reload: canceling …`・`#<番号> reload: waited <ms> ms, stopped=<真偽>.` と、end の行の末尾の ` interruption=CodeUnload` で、各 domain の始まりに `[ContentAcquire] domain initialized` を出す（走っている操作が無ければ `reload: no acquisition is running; …` の 1 行）。窓は取得の間に「script の reload はこの取得を取り消し、5 秒まで止まるのを待ち、止まらなければ reload が待つ」の 1 行を出す。reload の保留（`LockReloadAssemblies`）は使わない。
  - **結果:** 状態は 13 章の 8 つ（`Acquired`・`AlreadyInstalled`・`NotFound`・`IntegrityFailure`・`TargetUnusable`・`ArrivalDigestConflict`・`ArrivalFailure`・`Canceled`）と、始まらなかった `Rejected`、予期しない例外の `Failed`。取得の成否と、Play（経路 Built）が使う revision とその理由を分けて書き、対象の組、対象を決めた取得元と bytes を得た取得元、digest の出所（`Pinned` / `Declared`）、試行ごとの段と理由、消えた install（観測の差として Warning にも出す）、診断を持つ。加えて、操作の id（`operationId`）、始めたきっかけ（`trigger`: 窓と public の `Start()` は `Manual`、Play の入口は `PlayEntry`、依頼は `Request`）、合流の key の 7 つの値（pin の revision と digest を含む。終わった後に今の設定と比べ直すため）、中断の理由（`interruption`）を持つ。待ち手（Play の入口・依頼の処理）は状態と `interruption` の欄で分け、理由の文では分けない。取得した revision を Play が使わない時は Warning がそう言う。窓の文と、Console の始まりと終わりの 1 行ずつ（`[ContentAcquire] #<番号> start <contentSet> cache=<cache root>`、`[ContentAcquire] #<番号> end state=<状態> revision=<revision> play=<Play の revision>`）で示す。
  - **`eval` からの読み:** `Start()` は Editor の process の中で 1 ずつ増える操作の番号を返し（拒否した時も番号と理由を直近の結果に残す）、`LastResultJson`（直近の結果の JSON。番号の欄は `operation`）、`LastOperation`、`IsRunning` も public static である。今回の操作は番号で結び付けて読み、`IsRunning` が偽で番号が今回なら終わりと読む（直近の結果を置いてから走っていない状態にする）。
- **選んだ base の記録**（`ContentBaseSelection`、`UserSettings/OSMContentBaseSelection.json`。git 管理外で Editor を閉じても残る）: 取得が `Acquired` か `AlreadyInstalled` で終わると、cache root・contentSet・target ごとに、対象の組、対象を決めた取得元、bytes を得た取得元、digest の出所、選んだ時刻（UTC の `O` 形式）を書く。key の cache root は `Path.GetFullPath` の後に末尾の区切りを除き、大小文字を区別せずに比べる（書き手と入口で同じ関数）。entry は cache root ごとに足し、消す所有者は無い（今の cache root と違う entry は読まれないだけ）。記録の file が壊れていて読めない時に書くと、他の cache root の entry も失われる。
  - **入口の並び:** Play ボタンの入口（`PlayEntryInterceptor` が記録を読んで `PlayEntryCandidates.Select` に渡す）は、記録の組（revision と digest）と同じ entry の時刻を「install の時刻と選んだ時刻の新しい方」と読み、UTC で比べて新しい順に検証する。「直近の明示の操作が先」ではなく「選んだ後の新しい install が先」の限定した規則で、既にある revision の再利用（Delivery の窓・検証 Play）は receipt の時刻を変えないので後の install に数えない。receipt の時刻は installer が copy の前に作るので、「後の install」は receipt の時刻の順で、同時の操作の公開の順ではない。記録で並びが変わっても入口の Warning の文（`using the latest`）は変わらず、「並びの先頭」の意味で読む。記録を渡さない時は今までの並びである。
  - **使えない記録:** 記録の revision が cache に無い・digest が違う・記録の file が壊れている・読めない時は、例外を出さず、記録を使わずに install の時刻の順で答え、Warning に出して Play を拒まない。記録を保存できなかった時は、取得の結果を `Acquired`（`AlreadyInstalled`）のまま Warning を付け、Play が使う revision を書く。取得の操作が走っている間の Play は、lock の有無に依らず上の「取得の間の Play」のとおり拒否する。
  - **実測（S4-3a の判定、6000.6.9f1、1 台の PC の 1 run）:** 別の checkout（別の `Library`）で batch が publish した 2 つの revision を、手元の checkout の窓のある Editor で取得して経路 Built で Play すると、各 Play の `Title` の load の記録が取得した revision と digest（`ContentDirectory` / `VerifiedDigest`）だった。head の bytes だけを置いた取得元からの取得は `AlreadyInstalled` で bytes を読まず、新しい Editor の process で後から install した revision が残っていても記録した revision が Play に使われ、取得元が無い時と head が到着点と違う digest を申告した時は `NotFound`・`ArrivalDigestConflict` で cache と記録を変えなかった。別の `Library` の base に手元の上書きを重ねた答えは [実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「別の `Library` の base と手元の上書き（Editor、6000.6.9f1）」。
  - **実測（S4-3b の判定、6000.6.9f1、1 台の PC の 1 run。LAN の取得元は同じ PC の loopback の模擬の HTTP server で、実の 2 台の LAN ではない）:** 別の checkout が batch で publish した revision を模擬の server が配り、手元の取得元に head が無い時、窓のある Editor の取得は LAN から `Acquired`（対象を決めた取得元と bytes を得た取得元が `samplegame-lan`、`Declared`）で、経路 Built の Play の `Title` の load の記録が同じ revision と digest だった。server が content の file の途中で止まっている間も読む `eval` は答え、進捗は 0 より大きく全体より小さい渡した bytes を示し、`Inspect` は `Busy`、Play は上の固定の句で拒否され、Cancel から約 0.01 秒で `Canceled` になった。途中の切断は切断から約 0.04 秒、応答の head と body の止まりはそれぞれの期限の句で止まり始めから約 30.1 秒で `NotFound` になり、どれも `installed/` は前と同じで `staging/` は空、止まりを外した取得し直しは LAN から `Acquired` だった。LAN の bytes を 1 byte 変えると `IntegrityFailure`、手元の bytes が壊れて LAN が正しい時は LAN から `Acquired`。同じ入力の 2 つの `Start` は同じ番号に合流し、各 content の file の GET は 1 回だった。
- **pin の file**（`ContentPinFile`、checkout ごとの `UserSettings/OSMContentPin.json`。git 管理外。S4-3d）: 「自分の base」（開発者の checkout に対応する目的 build の revision）を名指す。形は `{"version":1,"pins":[{"contentSet","target","revision","manifestSha256"}]}` で、target を entry に持たせるのは、head と選んだ base の記録が (contentSet, target) の key なので、target の無い pin が後で足す target に黙って当たらないようにするためである。書くのは利用者と外部の道具（checkout の hook・VCS の adapter・CI）で、製品の code はこの file を書かない（壊れた file を書き直して他の entry を失わせる経路を作らない。書く口は program §8 の S5）。checkout と revision の対応の正しさは判定しない。
  - **規則:** その宣言と target の entry があれば、取得の対象はその組（digest の出所は `Pinned`、対象を決めた取得元は空。[13 章](13-resource-system.md)「取得元と取得」の pin）。無ければ今までどおり申告を認める取得元の head、どちらも無ければ `NotFound`。revision の名前の大小・install の時刻・publish の新しさでは選ばない。取得元の revision の一覧と、互換でない head の下の古い互換な revision へ進むことは作らない（古い revision が要る人は pin で名指す）。
  - **読む時点:** 取得の `Start` が設定と同じ main thread の同期の区間で 1 回読み（読んだ pin を要求の `Pin` と合流の key に入れ、worker は読み直さない）、Play ボタンの入口は候補の段（`CollectFacts`）で 1 回読む。Editor の中に写しを持たない。既定の path は相対で、Editor の作業 directory が project の root であることに依る（選んだ base の記録と同じ前提）。依頼の処理は処理の時点の pin で取るので、pin を書く者は pin の更新を終えてから依頼を書く（順は依頼の側では保証しない。program §8 の S5）。
  - **読めない pin:** file が無い（file か親の directory が無いと分かった）時と path が空の時だけ pin なしで、`"pins": []` が明示の「pin なし」の唯一の書き方である。存在を確かめられない（権限・path が directory など。`File.Exists` で先に分けず、直に読んで不存在の例外だけを pin なしにする）、壊れた JSON、最上位が object でない、`version` が整数の 1 でないか 2 つある、最上位に `pins` の配列がちょうど 1 つ無い（key が無い・`null`・配列でない・2 つ）、要素が object でない、entry の 4 つの値が文字列でないか同じ key が 2 つある、値か key の名前に対にならない surrogate の escape がある、同じ (contentSet, target) の entry が 2 件以上、どれかの entry が `ContentPin` の検査に落ちる時は、聞かれた宣言と target の entry が正しくても file 全体を読めないとする（1 つの file の一部だけを信じる規則を作らない）。最上位と entry の未知の key は無視する。読みは例外を漏らさず、理由に file の path と `cannot be read` を入れる。
  - **拒否の形:** 読めない pin は設定の読みの失敗で、取得の `Start(trigger)` は `Refused`（Play の入口は `Blocked`、依頼の処理は Warning を出して依頼を消す）、public の `Start()` は新しい番号の `Failed`（`reason` に path）になり、cache root の下と選んだ base の記録に触れない。head に戻らない（pin を置いた利用者は head を使わない意思を示している）。pin の revision が取得元に無い時は `NotFound`、bytes が pin の digest と違う時は `IntegrityFailure` で、どちらも install を足さず消さず記録を変えない。制御は状態と始まり方で分け、`reason` の文字列で分けない。
  - **合流:** 合流の key は、読んだ pin のうちその宣言と target の組（revision と digest。pin なしは空）を持つ。他の contentSet の entry だけを書き換えても合流は変わらない。走っている操作と pin が違えば、きっかけでは走っている操作の id を持つ `Deferred`、窓では新しい番号の `Rejected` で、違う pin の操作に合流しない。結果は key の pin の 2 欄（`keyPinRevision`・`keyPinManifestSha256`）を持ち、`SameInputsAsNow` は終わった操作の key をそこから作り直す（pin を変えずに比べれば真、書き換え・消去・破損の後は偽）。
  - **Play の候補:** その宣言と target の pin がある時、経路 Built 系の候補は pin の組（revision と digest）の install だけで、選んだ base の記録と install の時刻の並びを使わない。他の install があれば「pin の revision を使い、他の install を使わない」の Warning を出し、「最新を使う」の Warning は出さない。pin の組の install が無い・digest が違う・検証に通らない（installed の directory が無い時を含む）時は候補なしで、理由の先頭に pin の行（`The pin file <path> pins <contentSet> <target> to <revision> (manifest <digest>).`）を置く。pin の file が読めない時も候補なしで、理由は読めない理由と path。判定（`PlayEntryDecision`）は変えず、どちらも `NoVerifiedCandidate` になって「Play を押した時の取得」が pin の組を取って Play するか、理由を示して止まる。`NoVerifiedCandidate` より前の行（明示の設定・1 回の ledger）は今までどおり pin より先に当たる。取得の結果の `playRevision` も同じ pin で選ぶ。pin が無い利用者（file が無い、他の contentSet の pin だけ）の取得・Play・記録は pin の前と同じである。
  - **待ちの間の pin の変更:** pin A の取得を Play が待つ間に pin を B に書き換えると、取得は A を取って記録を書くが、待ちの後の再判定は A を候補にせず、合流の比べ直し（⑤）で「取得の間に設定が変わった。もう一度 Play を押す」の `Blocked` になる。もう一度押すと B を取って B で Play に入る。A で Play に入ることは無い。
  - **遊べる Player の入口は pin を読まない:** Player の base は Player 自身の build に固定されている（下の「遊べる Player に上書きを重ねて起動する」）ので、content の build を名指す pin は当たらない。複数の Player から選ぶ UI も無い。
  - **読み手:** 本文は `System.Text.Json` の `JsonDocument` の既定の options の 1 回の解釈だけで読む（末尾のカンマ・comment・root の後の余分な文字は壊れた JSON。`JsonUtility` や字面の走査と組み合わせない。2 つの解釈が食い違うと片方だけが通す字面で「pin なし」に落ちうるため）。asmdef の参照は足しておらず、compile の参照は Unity の BCL の `System.Text.Json` である。`unity/Assets/Packages` にも NuGet の `System.Text.Json` があり、実行時にどちらの DLL が読まれるかは確かめていない。escape を戻す API は値の `GetString` と key の名前の比較 `NameEquals` で、対にならない surrogate の escape でどちらも `InvalidOperationException` を投げうるので、その例外だけを読めない理由にする（`Parse` の全体は広く捕まえない）。`NameEquals` が投げるかは runtime ではなく比べる名前の長さに依る（unescape の前に、探す名前が escape の字面より長ければ偽を返す。.NET 8 の in-box の library の観測）。そうした名前は escape の字面だけで 6 byte 以上あり、最上位は `pins`（4 字）、entry は `target`（6 字）の比較が全ての property に当たるので、位置や他の key に依らず読めない pin になる。`ContentPinFile` の `Find` の doc の注釈は、投げることを「Unity の Mono で確かめた」とだけ書く（条件は上の長さ）。
  - **既知の制約:** (1) base より古い checkout で、pin した base が新しい asset と参照の guid の変更を持つ時、古い checkout の上書きの計画はその root を作り直せない root（`SourceAbsent`）にして base の版で載せる（上の「作り直せない root」）。「新しい base を pin すると触っていない差が上書きに入る」は既にある file の変更について確かめた答えで、新しい file の場合は上書きではなく base の版になる。(2) pin がある時に cache の `Inspect` が失敗する（install の lock など）と、候補の理由は「The content cache cannot be read」だけで pin の行を足さない（候補は無いので別の revision では入らない）。(3) 最上位の key の名前を比べられない時、理由の後ろに原因と関係の無い添え書き（`(expected 1)` か `(write "pins": [] for no pins)`）が付く。(4) 最上位と entry の未知の key は無視するので、書き手の key の書き違いは entry の値の検査に落ちない限り見えない（`pins` の key の書き違いは読めない pin になる）。後続は program §8 の「S4-3d から移送した入力」。
  - **実測（S4-3d の判定、6000.6.9f1、1 台の PC、各 case 1 回。取得元は手元の directory と同じ PC の loopback の模擬の LAN の server）:** 別の checkout X が固定 patch つきで publish した R1 と patch なしで publish した R2（head）について、同じ patch を当てた checkout Y で pin を R1 にすると、取得は R1 を `Pinned` で取り、経路 Built + local edits の Play は上書きの計画が `NotRequired`（root 0、build なし）で、Title の load の記録が R1 と D1（`ContentDirectory` / `VerifiedDigest`）だった。`"pins": []` にすると head の R2 を `Declared` で取り、patch の差が上書きに入った（root 1、`Built`）。patch の無い Y で pin を R1 にすると触っていない差が上書きに入り（root 1）、R2 にすると root 0 だった。壊れた pin の file の取得は理由に path と `cannot be read` を出し、cache と記録の前後の bytes が同じだった。取得元に無い revision の pin は取得が `NotFound`（`Target` の段が無い）、Play は `Blocked`・rule `NoVerifiedCandidate` で理由に pin の revision と path、壊れた pin の file の Play も `Blocked` で理由に path だった。Play の待ちの間の取消と pin の変更は、`Joined` の待ち、`Canceled`、「設定が変わった」の `Blocked`、2 回目の押下の R2 の Play で、R1 で入った record は無かった。LAN の取得元と依頼と pin を 1 つの run で通すと、依頼の取得は R1 を `Pinned` で取り（bytes は LAN から）、Play は R1 で入り、依頼の file は残らなかった。この通しの run で Play が走っている取得に合流したことは、3 回の run のうち最初の 1 回でしか観測していない（後の 2 回は依頼の後の読みが「走っている」でも、Play の record の取得の欄が空で、押すまでに取得が終わっていたと読める）。Play の合流は単体の test と待ちの間の取消・pin の変更の case（取得を barrier で止めた）に依る。
- **きっかけの取得の始まり方**（`ContentAcquireLauncher.Start(trigger)`。Play の入口と依頼の処理が呼ぶ internal の口）: 合流するか・待つか・始めるかは今までの合流の規則（`Admit`）だけが決め、始まり方はその答えと Editor の忙しさと設定の読みの成否を写す 4 つ: `Started`（新しい操作）、`Joined`（同じ取得の入力で走っている操作に合流）、`Deferred`（今は始められない。Play・移行・compile・import の間、reload の直前に受け付けが閉じた後、または合流の key が違う操作が走っている時で、最後の場合だけ待つべき走っている操作の id を返す）、`Refused`（設定の読みが投げた。読めない pin の file を含む。同じ入力では何度呼んでも始まらない）。`Deferred`・`Refused` は番号を使わず直近の結果を変えず、`[ContentAcquire] <trigger> deferred|refused: <理由>` の 1 行だけを出す（窓の直近の結果を入口や依頼の拒否で上書きしない）。public の `Start()` の番号と直近の結果の `Rejected`・`Failed` の契約は変わらない。
- **Play を押した時の取得**（`PlayEntryTransaction` の相 `Acquiring`）: 経路 Built 系の Play を押し、次の idle の tick の判定が「検証済みの候補が無い」（rule `NoVerifiedCandidate`。取得が走っている間の候補の段の拒否を含む）になった時だけ、入口はきっかけ `PlayEntry` で取得を始めるか走っている操作に合流し、その操作の id の結果が残るまで Play を待たせる。他の拒否の行（明示設定・ledger・競合など）は今までどおり止まり、候補がある Play は取得しない（head が新しくても取り直さない）。ledger は待ちの前に置かない。待ちの終わりは update の tick で id の結果を読んで知り、非同期の継続で状態を動かさない。
  - **始まり方ごとの扱い:** `Started`・`Joined` は待つ。合流の key が違う操作が先に走っている `Deferred` は、その操作の終わりを待ち、終わった後に候補が無く取り消されてもいなければ自分の取得を 1 回だけ始める。Editor が忙しい `Deferred`（判定から開始までの間に忙しくなった）と 2 度目の `Deferred` は「Editor の状態が変わった」で止まる。`Refused` は候補なしの計画に開始できなかった理由を足して止まる。
  - **待ちの後（結果が残った次の idle の tick）:** 判定を候補の検証つきでやり直し、上から最初に当たった物で決める。① 待ちの間に Play・移行に入った、または今 compile・import 中なら止める。② 再判定が候補なしより前の行（素通りの行を含む）に当たれば止める（入口は待ちの後に判定の外で Play を許さず、他の入口の ledger の下で Play に入らない）。③ 介入なら今の順（未保存の asset の確認 → 複製 → 上書きの段 → ledger → 計画の公開 → `EnterPlaymode`）を同じ tick で続ける。待っていた取得が `Canceled` で別の install 済みの base が候補になった時は、その revision で入る旨の Warning を足す。④ 上の先行の待ちの後の自分の取得。⑤ 待っていた取得の合流の key と今の設定が合流にならない（待ちの間に設定を変えた）なら止める。⑥ 候補なしのまま、または ⑦ 候補の後の拒否の行なら、その計画の rule・回復の値のまま取得の結果を 1 文足して止める。待っている id が走っていないのに結果が見えない時（押し出された、process をまたいだ）は Play に進まずに止める。
  - **待ちをやめる 3 つの操作:** 待ちの間の 2 度目の Play の押下は取り消すだけで、計画も取得も増やさず待ちも続ける（重複の抑止）。窓の取得の Cancel は取得の全体を取り消す（合流した依頼の取得も止まる。別の install 済みの base があれば ③ で Play に入る）。窓の「Stop waiting for Play」（`PlayEntryInterceptor.AbandonWait`。eval からも呼べる）はこの Play の待ちだけを捨て、取得は取り消さずに続ける（取得がまだ終わっていない時だけ効く）。待ちの間、窓は RunPurpose・経路・「Acquire content」を無効にし、2 つの操作の違いを 1 行と tooltip で示す。
  - **止まった record:** ①②⑤、結果が見えない、待ちをやめた、下の reload で途切れた待ちの `Blocked` は、rule `NoVerifiedCandidate`・回復なしで、理由に「もう一度 Play を押す」と取得の欄の 1 文（再判定に当たった行の rule と理由があれば足す）を書く。⑥⑦ と `Refused` は計画の rule と回復の値のまま。
- **record の取得の欄**（`PlayEntryRecord` の `acquisition`。詳細窓と Console の 1 行の ` | acquisition: trigger=… #<番号> start=<始まり方> …` の部分）: 入口が取得を待った Play だけに、きっかけ、操作の番号と id、始まり方、結果の状態・理由、取得した revision と digest、対象を決めた取得元と bytes を得た取得元、digest の出所、Play が使う revision を書く（待ちの間は状態が空で `running`）。合流した待ちのきっかけは走っている操作を始めたきっかけ（窓の `Manual`、依頼の `Request`）で、先行の待ち（`Deferred`）の番号は待ちの間は 0 で、結果が出た時に結果の番号ときっかけを写す。待ちの間の record の状態は `Acquiring`（状態の enum の末尾に足した値）で、観測はまだ始めない。取得の待ちを通らない Play の欄は空。
- **reload で途切れた Play の待ちと押下:** 入口も `beforeAssemblyReload` を購読し、どの相でも transaction を閉じる（その domain では以後の tick・`ExitingEditMode`・待ちをやめる操作は何もせず、依頼の処理から見て入口は idle でない）。押下が理由なしに消えないよう、2 つの場合を理由つきで閉じる。
  - **判定の前の押下**（取り消した押下の次の tick を待っていた相）: reload の直前に record を `Blocked`・rule `EntryFailed`・理由 `A script reload interrupted this Play before the Play entry decided it; press Play again.`・回復なしで保存する（判定表をまだ通っていないので判定表の行を書かない。窓は reload の直前なので開かず、reload の後に record から出る）。この record の policy の RunPurpose と経路は空になる（下の待ちの閉じ方は前の record から写すので、2 つの閉じ方で揃っていない）。
  - **取得の待ち:** 待ちはメモリにあり reload で消えるので、Editor の起動と各 reload の後の初期化（`[InitializeOnLoad]`）で、record が `Acquiring` のまま残っていれば `Blocked`（理由 `A script reload interrupted Play's wait for content acquisition; press Play again.` と取得の欄の 1 文）にする。待っていた id の結果が `SessionState` に残っていれば、閉じる前に取得の欄へ写す（取得が成功したのに record から結果が消える読みを防ぐ）。RunPurpose と経路は前の record のまま残す。Play は自動で入り直さない。
  - **閉じない順:** 入口が `EnterPlaymode` を要求した後、Play に入る前に reload が先に起きる順では、record は `Planned` のまま残る（transaction の再 Play の待ちが reload で消え、Play に至らなかった時の閉じが走らない。program §8 の後続の入力）。
  - 両方の callback は本体を囲んで例外を外へ出さず、launcher の取消と入口の閉じは購読の順に依らない。
- **取得の依頼**（`ContentAcquireRequests`、公開入口 `tools/content-acquire-request.ps1`）: checkout の hook か利用者が script で依頼の file（`<project>/UserSettings/OSMContentAcquireRequest.json`、git 管理外。版 1 の `version`・`requestId`（呼び出しごとの GUID）・`requestedUtc`・`source`）を書くと、窓のある Editor が約 1 秒ごとの poll で拾って、きっかけ `Request` の取得を 1 回走らせる。script は Unity を起動せず、cache・設定・source に触れず、同じ directory の一時名に書いてから上書きの rename で置く（Unity project でなければ exit 1）。依頼は対象の値を持たず、処理の時点の checkout と Play Entry の RunPurpose と取得元の設定で取る。Editor が閉じていれば次の起動の後に拾い、batch（content build、test）は拾わない。VCS の hook の file は repo に置かない（VCS ごとに置き場が違い、tracked の hook はこの repo の開発者の checkout の動きを変える）。最小の hook は checkout の後に `pwsh <repo>/tools/content-acquire-request.ps1` を呼ぶ 1 行で、VCS の型は OSM に入らない。手で checkout する人は同じ script か窓のボタンを使う。
  - **合流する通知:** 依頼は積み上がる queue ではない。処理は依頼の file を処理中の名前（`OSMContentAcquireRequest.processing.json`）へ rename して取るので、処理中に書かれた新しい依頼は元の名前に残って次に処理され、まだ処理されていない古い依頼は新しい依頼に置き換わる。拾うのは Editor が Play でも移行中でもなく、compile・import 中でなく、取得が走っておらず、入口が何もしていない時だけ（入口の検証から登録までの間に取得の install を入れない）。
  - **始まり方と終わりで決める:** `Deferred` は処理中の file を元の名前へ戻す（後で処理し直す）。`Refused` は Warning を 1 回出して消す（同じ入力では始まらないので毎秒の再試行にしない）。`Started`・`Joined` は待ち、終わった時に結果に依らず消す（成功以外は Warning）。待っていた結果の `interruption` が `CodeUnload`（reload の直前の取消）なら、取得を 1 回走らせたに数えず戻す。走っていないのに結果が見えない時は Warning を出して戻す。戻す rename は上書きしない 1 回で、宛先に新しい依頼がある時だけ処理中の file を消す（合流）。それ以外の I/O の失敗では残して次の機会に戻し直す（新しい依頼を失わない）。消せなかった・戻せなかった・対応を書けなかった Warning は、続いている間は 1 回だけ出す。
  - **reload をまたぐ待ち:** 待っている操作の id はメモリにあり reload で消えるので、同じ Editor の process の reload をまたぐため、`Started`・`Joined` の時に「処理中の依頼の `requestId` と待っている操作の id」の対応を 1 件、`SessionState` の `OSM.ContentAcquire.RequestWait.v1` に書く（開始と同じ main thread の同期の区間で書くので、間に reload は入らない）。reload の後に処理中の file が残っていれば、対応の `requestId` が処理中の file と同じ時だけ、その id の結果を上と同じ規則で消費する（利用者の取消・成功・`Failed` の後の reload で同じ通知を取り直さない）。対応は処理中の file に結び、結果を消費して file を消す枝では削除が成功した時だけ消す（消せなかった時は次の poll が同じ結果を消費して消し直し、取得し直さない）。照合は `requestId` が依頼ごとに一意であることに依る。
  - **at-least-once の範囲（保証すること・しないこと）:** 依頼は失わない側に倒す。対応が無い（process をまたいだ、書けなかった）・読めない・欄が空・`requestId` が違う時と、結果が 8 件の保持から押し出された時は、処理中の file を戻して処理し直す（取得が済んでいれば `AlreadyInstalled` で bytes を読まない）。永続の queue と process をまたぐ exactly-once は無い。**例外:** 利用者が Cancel した後に reload が来ても、worker が上限 5 秒までに止まらなかった時と、launcher の reload の callback が結果を作る途中で例外を受けた時は、結果の `interruption` が `CodeUnload` になる（その 2 つの道は利用者の取消を見ずに reload の中断と書く）ので、依頼の処理は利用者が取り消した依頼を戻して取り直す。launcher のこの 2 つの道が利用者の取消を区別するようになれば、この例外は無くなる（program §8 の後続の入力）。pin を書く者が pin の更新を終えてから依頼を書く順は、依頼の側では保証しない（VCS の adapter の問い）。
- **実測（S4-3c の判定、6000.6.9f1、1 台の PC、各 case 1 回。取得元は手元の directory と同じ PC の loopback の模擬の LAN の server）:** 別の checkout が batch で publish した revision について、空の cache で経路 Built の Play を押すと `(PlayEntry, Started)` の取得が `Acquired` で終わって `EnteredPlay` になり、Title の load の記録が取得した revision と digest（`ContentDirectory` / `VerifiedDigest`）だった。取得元の root が無い時は `NotFound` を取得の欄に足した `Blocked`（回復 `VerifyPlayBuild, SwitchToSource`）で、`installed/` に revision は無かった。1 つの `eval` で窓の `Start()` と `EnterPlaymode()` を続けて呼ぶと、入口は `(Manual, Joined)` で待って `EnteredPlay` になり、「取得が走っている」の理由は出なかった。Editor が開いている時と閉じている時の依頼は、どちらも `Request`・`Acquired` で終わり、2 つの名前の file は残らなかった（閉じていた時は起動の後の番号 1）。reload の直前の取消は、取得の切り所を content の 1 つ目の file の EOF の前（`RequestScriptReload` と実 compile の 2 種類）と LAN の送信の途中の 2 種類に置き、worker は 12〜16 ms で止まった。どれも結果は `Canceled`・`CodeUnload`、reload の後に走っていない、cache の lock は開ける、`installed/` と `staging/` は空、次の取得は `Acquired` だった。取得の待ちの間の reload では Play に入らず（crash の行も無い）、record は待ちの閉じの `Blocked`・取得の欄 `Canceled` で、もう一度押すと取得から `EnteredPlay` まで進んだ。判定の前の押下の reload では record が `Blocked`・`EntryFailed`・取得の欄は空だった。依頼の tick と reload の厳密な交差、worker が上限を超える区間、callback の例外の道は実機で作っていない（単体の test で守る）。
- **遊べる Player に上書きを重ねて起動する**（`Tools/OSM/Content/Play Playable Player With Local Edits`、`PlayerOverlayLaunch`。S4-2）: 手元の編集の上書きを 1 つ、検証済みの base を載せた Windows の遊べる Player に重ねて、窓つきで起動する。止めるのは「入れた物が信用できない」時だけで、base だけの起動に縮退しない。Player は build の時の script で動き、script の code・field の違いや、上書きが Player に無い型を使うことでは止めも知らせもしない（Unity の扱いのとおり、その component か参照だけが欠ける）。順は次のとおり。
  1. **Player:** `artifacts/playable/players/*/build-receipt.json` を読み、`identity` が ordinal で最大の Player を選んで Console に出す（identity は build の UTC の時刻で始まる。`PlayablePlayerLocator`）。folder が無い、最新の Player の receipt が読めない・identity が folder 名と違う・`transportManifestSha256` が無い・`player-compat.json` が無い時は `NoPlayablePlayer` で止め、古い Player へ戻らない。
  2. **base:** Delivery の窓の設定の cache root から、宣言（`spring-full`）と target が合い、revision が Player の identity と同じで、manifest の digest が Player の `transportManifestSha256` と同じ install を 1 つだけ取り、Play ボタンの入口と同じ検証（`PlayEntryCandidates`）に通す。無ければ `BaseNotInstalled`（`artifacts/playable/transport/<identity>` を Delivery の窓で install する案内）、検証に落ちれば `BaseInvalid`。最新の install や別の revision へ縮退しない。Delivery の ledger と Editor の process の `content:` の値は読まず書かない（Play ボタンの入口の状態を変えない）。
  3. **保存:** 未保存の Scene は `EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo`、未保存の asset は Play ボタンの入口と同じ検出で一覧を取り、この入口の「Save and continue / Cancel」の dialog に通す（Play ボタンの入口の先置きの応答の `SessionState` は読まない）。Cancel なら `Cancelled`。0 件なら確認を出さない。
  4. **Player の入力の指紋:** 保存の後の disk で、content 以外に Player に焼き込む入力の指紋を Player の `player-compat.json` と比べ、違えば違う file を示して `PlayerInputDiffers` で止める（「遊べる Player を build し直す。Unity が書き換えただけの file なら元へ戻す」の案内）。保存の後に比べるのは、Inspector で変えて未保存の Player の入力が、比べた後の保存で disk に書かれてすり抜けないためである。指紋の file は 1 つの口（`PlayerInputFiles`）が集め、規則は `PlayerCompatibility` が持つ: `ProjectSettings/` の下の全 file（再帰。Player に入らないと言える `EditorSettings`・`EditorBuildSettings`・`PackageManagerSettings`・`VersionControlSettings`・`PresetManager`・`ProjectAuditorSettings`・`SceneTemplateSettings.json`・`CsprojModifierSettings.json` を除く）、`Packages/manifest.json` と `Packages/packages-lock.json`、render pipeline の asset（`GraphicsSettings` の既定、`QualitySettings` の全ての level、`GraphicsSettings` の global settings の表を起点にした依存の閉包のうち `Assets/` の下の file と各 `.meta`）、`Assets/` の下の全ての `Resources` folder と `Assets/StreamingAssets/` の file（Player の build の mutation が一時に書く `Resources/BS4/`・`bs4-runtime.json` とその `.meta` を除く）、遊べる Player の開始 Scene とその `.meta`。指紋は各 file の相対 path と SHA-256 から上書きの digest と同じ書式で作る。遊べる Player の build（`SampleGamePlayerBuildCoordinator`）は project の mutation の前に同じ口で指紋を取り、Unity の Player の build が返った後・publish の前に `player-compat.json` を Player の出力に入れる（動作確認の Player には書かない）。build を返した同じ Editor でも差分が出ないよう、mutation の戻しは戻した設定を disk に保存する。
  5. **上書き:** Play ボタンの入口の上書きの段（`PlayEntryOverlay.Run`）を、`suppliedSceneKeys` を空にして呼ぶ（Player には snapshot の供給元が無いので、開いている Scene の編集も上書きに入れる）。contentSet は `<宣言の名前>-player-local-edits` で、Play ボタンの入口の `-local-edits` と再利用の記録を取り合わない。成果物の root は同じ `artifacts/bs2b` で、上書きの build は毎回新しい identity の directory に出て、既にある directory を書き換えも消しもしない（動いている Player の上書きは次の build で変わらない。古い上書きは溜まる）。build したら入口が build の時の digest を `artifacts/playable/overlays/<identity>/overlay-record.json` に書く。再利用は、既存の照合が通っても、この記録が無い・読めない・記録の digest と今の digest が違えば使わずに build し直す。計画・build の例外は `EntryFailed`。
  6. **digest と起動:** 起動の直前に上書きの digest（[§4.7](04-app-startup.md#47-設定の読み込みappconfig)「上書きの起動の設定」の規則）を取り直し、記録と違えば `OverlayChangedAfterBuild` で process を作らない。子 process の環境は、Editor から継承した `SAMPLEGAME_*` を全て消してから、installed の pair の 2 key と、上書きがあれば path・identity・digest の 3 key だけを置く（protected の値・初回 Scene・runtime の既定値・Editor の snapshot の印は置かない）。`SampleGame.exe` を `-logFile`（`artifacts/playable/overlays/logs/` の下）だけを引数にして起動し、menu はすぐ戻る。content の編集が無い（`NotRequired`）か作り直せない root だけ（`UnbuildableOnly`。Play ボタンの入口と同じ通知を出す）の時は上書きの key を置かずに base だけで起動し、Console に「上書きなし（content の編集なし）」を 1 行出す（照合の失敗の縮退ではない）。
  - **記録と観測:** 入口は 1 回ごとに `artifacts/playable/overlays/last-attempt.json` を別名に書いて置き換える。`outcome` は process を作るか止めるかを決めた時点の結果（`Launched`、`LaunchedWithoutOverlay`、`NoPlayablePlayer`、`BaseNotInstalled`、`BaseInvalid`、`PlayerInputDiffers`、`OverlayChangedAfterBuild`、`Cancelled`、`EntryFailed`）で、止めた時は理由を `detail` に書き、Console と dialog に出す。記録は選んだ Player の identity、上書きに入れた root の logical key、再利用の結果（`Reused` / `Built`）、上書きの identity と digest、子 process に置いた `SAMPLEGAME_*` の名前、pid と process の開始時刻、Player の log の path も持つ。`startup` は process を作らなければ `NotStarted`、作れば `Pending` で始まり、観測（`PlayerOverlayStartupObserver`）が 1 回だけ書き換える: Player の log に初回 Scene の行（`ContentOverlayPlayConfig.PlayerFirstSceneLogMarker`）が出たら `Observed`（上書きつきの起動でその前に上書きの登録の行が無ければ `Failed`）、初回 Scene の行の前に process が終わったら `Failed`、起動から 120 秒を超えたら `TimedOut`。`Failed` は Player の log の `Exception` を含む最初の行を `startupReason` に写し、`Failed`・`TimedOut` は Console の Error と dialog に出す。観測の 1 回分は Unity を呼ばない関数（`Step`）で、`EditorApplication.update` が約 1 秒ごとに呼ぶ。Player の log は起動中の Player と共有して読める指定（`FileShare.ReadWrite | FileShare.Delete`）で開く。domain reload の後と Editor の起動の時（`[InitializeOnLoad]`）は、`Pending` の記録を読み直して観測を続け、pid と開始時刻の process がもう無ければ Player の log だけで決める。記録は 1 つなので、前の Player の観測の途中で入口をもう一度実行すると、前の観測はそこで終わる。
  - **既知の制約:** 前の Player を開いたまま入口を実行すると、新しい identity の上書きで 2 つ目の Player を同じ folder の exe から起動する（止めない）。2 つの process の Player の log は分かれるが、game の log（exe の横の `OneStarMakerLocal/Log/`）は同じ 1 file に書かれ、行が混ざる。入口は base・installed cache の revision・Player の出力・source・既存の上書きの directory・Delivery の ledger を書き換えず、書くのは新しい上書きの artifacts と `artifacts/playable/overlays/` の記録だけである。
  - **実測（S4-2 の判定、6000.6.9f1、1 台の PC の 1 run）:** 別の checkout（別の `Library`）で build した Player と base を手元の checkout の `artifacts/playable/` に写して install し、入口から Title の Scene・UICommon の UXML・SceneResourceMap の編集が Player で上書きの版で出て、「スタート」から Home まで進み、窓を閉じて exit 0 で終わった。入口の各停止、Player の各拒否（exit 1）、編集なしの起動、Player を開いたままの 2 回目の起動も通った（[実測の事実](../../../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「遊べる Player に製品の口で上書きを重ねる（6000.6.9f1）」）。domain reload をまたぐ観測の読み直しと、停止の dialog の実窓は確かめていない。
- **初回 Scene:** 宣言ごとの起動 Scene は App が決める（`SampleGameBuildPurposes.FirstSceneOf`。今は 6 宣言とも `Title`）。検証 Play の bridge は `content:firstScene` を置き、Runtime の Editor directory 分岐がそれをロードする（[§4.6](04-app-startup.md#46-play-from-any-sceneeditor-対応)）。BS4 coordinator も同じ関数を使う。
- **観測の注意:** `eval` で Editor を操作して検証する時、build 中や Play mode の移行中に送った `eval` は main thread が塞がれて 5 秒で timeout し、Pipeline が `Failed to handle /api/exec request: Main thread operation timed out after 5000ms` を Console の Error として出す。印で切った区間の Error を数える時はこの行を App の Error と区別して読む（BS5b-2 の判定で採った読み）。Reload Domain が無効のこの project では、PlayMode テストはコンパイルまたは script reload の後の最初の実行でだけ走り、以降は `total=0` のまま `Passed` になった（原因は未調査）。PlayMode の結果は XML の `total` で読む。
  - 経路 Built + local edits の実 Editor の検証（S3-4b の判定、6000.6.9f1）で分かったこと。上書きの build の間に送った状態読みの `eval` も同じく timeout して Console に Error を残す（record の Error は数えない）。Play の中の `SceneDirector` には、`eval` から App の initializer の instance と `_sceneDirector`（private）に reflection で届き、`AddScene` と `GetContentLoadRecord` を呼べる（届く口は製品に無い）。開いている Scene の file を `git checkout` で戻すと Unity の modal（外部で変更された Scene）が main thread を止めて `eval` が返らないので、戻す前に別の Scene を開く。判定用の先置きの応答は、確認の段より前で拒否された Play では消費されずに残るので、拒否の後に消してからやり直す。
  - 入口の保存で、URP は編集した property の他に `_ScreenSpaceReflections*` の 2 行を同じ material に足した（別の file は増えなかった）。保存後の material の差分は、編集した値だけではない。
  - 記録の欠け（S3-4b の判定の生の記録で見つかった。合否は変えていない）: 検査の費用の記録のうち、検査の対象の file と再利用の確かめの対象の成果物の件数・容量は回ごとの記録に無く、判定の要約にだけあった。Play の中の要求の記録の欄（`reqlog`）は前の回の `SessionState` の値が残り、その回の要求の記録として読めない回があった。次に検証の記録を取る時は、件数・容量を回ごとの記録に書き、`SessionState` の欄を回の始めに消す。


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
- **CI 組み込み（BS5b-1 から）:** 成功した batch の後に Unity process が終わらない場合の、呼ぶ側の終了監視・timeout・結果 file と manifest の照合。R2・HTTP への publish と別 PC での受け取り。`.staging` と `work/` の残置の清掃は Storage program §6「ローカルの残置の清掃」。
- **入力 identity:** 宣言と選択候補の source 状態と設定 snapshot の hash、`content/index`、build を skip する再利用。revision の形式は変えていない。
- **未着手の問い:** 経路の連鎖（source → local の object store → LAN / R2）、object 単位の格納と差分更新、再 build の決定性、Player の実行時差し替え、複数 directory と cross-directory 参照、設定の宣言化と Player の Debug の剥離、known-good の pin の呼び手、日常 Play で宣言に無い content を読んだ時の検出、`outcome.json` の選択・閉包の記録形式、directory に無い OnDemand content を要求した時の振る舞い。
- **検証の残り:** directory mode の封鎖と宣言の不一致 Warning の配線には自動テストが無い（Editor Play と BS4 Player のログで観測済み）。Player の `content/` の manifest は `Object` entry を `ObjectIdHash` でしか持たないので、付随 asset を名前で同定する材料が無い。

---

## 5. 拡張ガイド

### 新しい Variant を運用する

Scene 側の Payload リストに参照と Variant を宣言し、通常経路では materialization と project selection policy が要求する表現を選択できるか確認する。現在の SampleGame の標準入口は Full / Whitebox（§4）であり、任意の名前を旧 whitelist に足すだけでは通常 build / Play へ接続されない。新しい選択規則が必要なら別スライスで採否を決める。選択済み content を build・install し、起動表現を固定する手順は [§20](20-variant-checkout-workflow.md) と [§4.8](04-app-startup.md#48-起動時-scene-variant-と職種-companion-set) を使う。

### Scene 以外のアセット種別を AssetDescription 化したくなったら

現行の production materialization は SceneResourceMap を入力にする。Prefab / Texture を含む fixture build の成功は、本番の非 Scene Description の探索・選択が実装済みであることを意味しない。実需要が出たら、型と探索 adapter、logical / physical identity、依存閉包、選択要件の境界を別の実装 HANDOFF で決める。旧 `AssetDescriptionCollector` / `IAssetDescriptionSource` への登録だけを通常 Content Directory の拡張手順として使わない。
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
