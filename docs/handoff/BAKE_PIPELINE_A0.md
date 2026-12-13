# 制作データから実行用データを作る工程をどこで管理するか

> **A0 調査・設計提案。未採用。** 2026-12-13〜14（日本時間）。実装の開始、公開 API、保存形式、既存 program の改訂、凍結を指示しない。例の識別子とコマンドは、現行と明記したもの以外は説明用。

- type は research。owner は root。対象は `codex/bake-pipeline-a0`、調査基準は [develop 6471f103](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/6471f103c2e8180c57a6a371dc560a2ee85ef55f)（#284 取込後）。implementation head は未固定。
- 期限案は次の具体的な生成工程の A1 で再評価した時点、または 2027-03-31。採用分の引渡し先はその A1。実証後の harvest 候補は該当する Unity の制作手順、Architecture §18 と §35。現行文書には移していない。
- 読み方は、判断に §1、実例に §2〜4、既存境界と Unity に §5〜6、案と判定規則に §7〜11、着手判断に §12〜14。**確認** は明記したソース・記録の範囲、**推定** はそこからの推論、**提案** は将来の選択肢、**要実測** はまだ観測していないことを指す。

## 第1章　提案の要点

**複数の制作者が別々に変更するデータをまとめて生成し、別の人が生成結果だけを使うゲームには、生成した版とその根拠を照合する価値がある。** 最初に実証したいのは「この変更に対し、いま使える版、取り直す物、作り直す物、決められない理由を表示できること」。作り方を一つに揃える必要はない。

**問い**　Unity と現行 OSM が既に持つ情報に、どれだけ足せばこの判断ができるか。

**推奨**　案 B の最小形を検討する。個々の生成処理が持つ情報を、Game の Editor 側で Build の選択結果・過去の成功記録に突き合わせる。最初は読むだけ。生成の要否を Content の選択と別に判断し、必要時だけ明示実行する。Framework に共通実行器を先に置く根拠はまだ弱い。新しい対象がなくても、既存の成果物が何を証明できるかを調べる価値はある。

**今回の判断を左右した事実**　手元の配布記録では、代表 Lighting の 7 root が同じ 19 資産を参照していた。共有材質は 112 root に届く。どちらの数も計算のやり直し回数には変換できない。もう一つ、Unity 外で使った DCC 原本は、この一覧に入る保証が無い。二つの方向で過不足があるため、どの生成処理が何を読んだかを、その処理が説明できるようにする。

**適用しない例**　ScriptedImporter が依存を網羅でき、別環境で制作履歴を照合する必要が無ければ案 A で終える。逆に、個別ツールの操作が既に一押しでも、取得した結果が手元の入力に対応するか分からないゲームには案 B の検討価値がある。

| 利用者 | 解きたい判断 | 成功の見分け方 |
|---|---|---|
| 制作者、技術アーティスト | 共有材質や建物の変更が、どの照明・経路・モデルに届くか | 変更理由と再作業の最小安全範囲が分かる。無関係な処理は起動しない |
| 部分 checkout の企画・実装担当 | 自分の編集と取得済みの版を組み合わせて何を確認できるか | 元データを持たない範囲を base で再生し、編集の反映されない範囲を読める |
| Build 担当 | どの入力から作った何を、どの版として出したか | 必須の根拠に穴がある版を誤って公開しない。既に有効な版を残す |

**四つの単位を結ぶのは、識別できる入力・出力とその参照である。**

| 単位 | 境界を決める人と理由 | 例 |
|---|---|---|
| 制作 | 制作チームが編集権限、競合、ツールに応じて分割 | 建築、照明、当たり判定を別 Scene、材質を共有 |
| Bake | 個別処理が計算上同時に必要な範囲と安全に交換できる出力組を決める | 影が届く隣室を含め一括計算。歩行データは階と agent 別 |
| 配信 | Build の宣言が同梱、取得、更新のコストと参照制約で決める | 章の単位、共通素材の単位、一括版 |
| ロード | ゲームの要求と寿命の owner が決める | 部屋への入退場、戦闘中の経路、キャラクター 1 体 |

一つの制作物が複数の計算に入り、一回の生成から複数の root に出てよい。逆もよい。**四つの境界を独立に決めても、物理的な制約は残る**。Unity が一つの資産へ書けばその資産を共有する書き手は独立に更新できない。配信先の兄弟間参照が禁止なら、出力配置・表現・配信境界のいずれかを変える。計算の境界を SceneGraph から自動導出しない。

[OSM の目標](../GOALS_AND_STRENGTHS.md)に照らし、計算の複雑さを Game に閉じ、寿命・取得・選択の契約を保つ。Editor だけで使う情報を Player に載せない。

## 第2章　ゲームをまたいで考える制作例

以下は設計を試す仮想例。OSM の実装済み契約の数には含めない。

### 2.1 屋内の駅。制作範囲、生成範囲、配信単位、利用時点が違う

1. 建築担当がコンコース A と階段 B、設備担当が売店 C を別 Scene で更新する。照明担当は A・C と隣の発光看板 D を一緒に焼く。経路担当は A・B・C の衝突形状から歩行者用、A・C から台車用を作る。各 Surface の agent、領域、layer、modifier、取り込み方法を固定する。
2. B の段差だけを変えた。宣言どおり B が照明にも台車にも入らず、共有入力の変更も無ければ、歩行者の 1 件だけが対象。C の衝突形状を変えれば両経路が候補。C の変更が描画に届かないと証明できない粗い Scene 記録なら照明も候補と表示し、勝手に除外しない。
3. 照明は部屋の Scene から、経路は専用 Scene や所有者の参照から使う。配信は駅全体と共通素材に分ける。プレイでは列車から見える部屋だけをロードし、駅員が必要な時に経路を使う。経路境界をまたぐ接続、登録と解放は Navigation 側の実証課題。
4. 台詞担当は確定した駅の Content と手元の台詞だけを使う。B の制作 Scene と D の元テクスチャは不要。B をローカルで変更したのに経路が旧版なら、台詞確認はできても経路の検収はできない。

下図は駅の仮想例。左からは変更の影響を、右からは利用に必要な物を辿る。矢印は入力または利用の関係で、Scene の親子を表さない。

```mermaid
flowchart LR
  subgraph S["制作"]
    A["A コンコース"]
    B["B 階段"]
    C["C 売店"]
    D["D 発光看板"]
  end
  subgraph G["Bake と出力"]
    W["歩行者用経路"]
    T["台車用経路"]
    L["照明一式"]
  end
  A --> W
  B --> W
  C --> W
  A --> T
  C --> T
  A --> L
  C --> L
  D --> L
  W --> P["配信　駅の単位"]
  T --> P
  L --> P
  P --> R["ロード　部屋"]
  P --> N["ロード　経路"]
```

### 2.2 キャラクター制作。Scene が一つも入力にならない場合

衣装と骨格の担当が別々の DCC ファイルを持つ。出力担当は骨格と衣装ごとに版を指定し、固定バージョンのツールと export preset で FBX を出す。骨格変更は対象衣装すべて、衣装の差し替えは該当組だけに届く。再利用できる FBX なら export は省き、Unity の ModelImporter がプラットフォーム別に再 import する。衣装ごとに配信し、同じ衣装を複数のキャラクターに着せる。Unity に入らない rig、外部参照、ツール版は Content の依存閉包に現れない。これが明示記録の価値が大きい例である。

単一の独自拡張子と依存宣言だけで完結する衣装変換なら、以下の案 A で十分。ワールドの大きさや SampleGame 内の再 Bake 頻度を採否の条件にしない。


## 第3章　Spring の代表 Lighting で確認できたこと

### 3.1 現行の実物と制作記録を区別する

[ProjectVersion](../../unity/ProjectSettings/ProjectVersion.txt) は Unity **6000.6.9f1**（8c45277fb9c5）。[lock](../../unity/Packages/packages-lock.json) は URP / Core 17.6.0、AI Navigation 2.0.14、Addressables 2.11.2、Pipeline 0.7.0-exp.1。四季は各 9×6、216 Cell。[在庫](../streaming/STREAMING_CURRENT_SPEC.md)と Git で `Seasons/` 以下の `.unity` は 658 件（Spring 169 件）。代表例に 216 件全部を焼く前提は無い。

確認した履歴は [S-4c の当時の制作手順](../../artifacts/s-4c-phase-c-decision-c93cab0/phase-a-contract.txt) 411〜439 行と [制作結果](../../artifacts/s-4c-phase-c-decision-c93cab0/phase-b-result.txt)、[修正差分](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/1241c8e7b4e475f934fc8931ba783c755508ee2d)。当時の Unity は **6000.6.0f1**。現行 Game と Framework の C# には代表 2 Cell を一括実行する `Lightmapping` 呼出しを見つけなかった。以下は保存物と当時の手順から復元した再作業で、現行 Editor での再実行記録ではない。

**初回だけの制作**　[World Workspace](../../unity/Assets/SampleGame/DependOnAll/Editor/WorldAuthoring/WorldWorkspaceWindow.cs) で欠けた Cell Lighting を 2 件作成し、親・map・resource・登録を整えた。各季節に `SeasonLightingRoot/SeasonSun`、代表の各 Lighting に `LocalFill` を置いた。これは制作側の編集で、以後の Bake が作り直す対象から外す。Game の [preset](../../unity/Assets/SampleGame/InGame/InGameSession/World/SeasonLightingPresetTable.cs) と [SeasonLightingScene](../../unity/Assets/SampleGame/InGame/InGameSession/World/SeasonLightingScene.cs) は Play 中の照明を扱う。春の太陽は色 (1, 0.85, 0.7)、強度 0.8。Scene に保存された `m_Sun` は fileID 0。Editor の見た目から Play 時の fog / ambient 適用を推定しない。

**現在の入力兼更新先**　[Spring フォルダ](../../unity/Assets/SampleGame/InGame/InGameSession/Seasons/Spring) 以下。表現は全て Full。各 Scene の `m_LightingSettings` は同じ GUID `f770f1b668c369745a58960828ef9a23`、fileID `4890085278179872738`。`m_LightingDataAsset` は GUID `0f7e7f4f5b3c44742a12ac17804d764e`、下表の fileID。値は観測値であり、次回も同じ番号を要求する契約にしない。

| Scene | 確認した主な制作入力 | LightingData fileID |
|---|---|---:|
| Spring_Lighting | Mixed Directional の SeasonSun、Contribute GI | 112000014 |
| Spring_Cell_4_2 | Ground・Witness 等、MeshRenderer 7 | 112000004 |
| Spring_Environment_4_2 | EnvProp、同 3 | 112000008 |
| Spring_Lighting_4_2 | 青の Point 1、強度 200、range 80 | 112000006 |
| Spring_Cell_5_2 | Ground 等、同 5 | 112000012 |
| Spring_Environment_5_2 | EnvProp、同 2 | 112000010 |
| Spring_Lighting_5_2 | 赤の Point 1、強度 55、range 60 | 112000002 |

- GI に寄与する MeshRenderer は 17。両 LocalFill は Mixed、Directional は各 0。[設定](../../unity/Assets/SampleGame/InGame/InGameSession/Seasons/Spring/Spring_Representative.lighting) は baked 有効、realtime 無効、Subtractive、解像度 0.5、最大 512、direct / indirect / environment samples 32 / 64 / 64。修正時の GI フラグ・設定割当は制作条件。再 Bake ごとの無断修正はしない。
- **独立ファイル** は [出力フォルダ](../../unity/Assets/SampleGame/InGame/InGameSession/Seasons/Spring/Spring_Lighting/Spring_Lighting) の `LightingData.asset`、`Lightmap-{0..3}_comp_light.exr` 4 枚、`_comp_dir.png` 4 枚、`ReflectionProbe-0.exr` 1 枚。10 資産と対の .meta の計 20 ファイル、展開済みで 1,183,085 bytes。初回はフォルダの .meta も追加。画像には Git LFS が適用される。フォルダ名から active Scene や Probe の種別を逆算しない。
- **既存ファイル** は 7 Scene の参照が揃って初めて有効。作成時の差分には光源配置、2 Scene 新設、GI フラグも混在する。毎回 7 ファイルが必ず変更されるとは言えない。`.lighting` は設定入力。Whitebox の同名 Scene、VFX、Events はこの組から除外する。
- **隠れた書込み先** がある。[SceneVolumeSaveHook](../../unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph/SceneVolumeSaveHook.cs) → [SceneVolumeRecalculator](../../unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph/SceneVolumeRecalculator.cs) は保存 Scene と祖先を辿り、体積が変われば `SceneResource` を dirty にして `SaveAssets` を呼ぶ。7 Scene 限定保存だけでは変更範囲を保証できない。

### 3.2 過去の Content が示す影響範囲

**ローカル観測**　残存する一括版 `spring-full`、target `StandaloneWindows64-Player`、生成時刻部分 `20261213T030356752Z` の `transport.json` を読み取った。新規 Build は実施していない。選択 root 127、`sourceClosure` v1 に 608 資産。`roots` の番号を `groups[].roots` に引き、該当 group の `assets[].path` を集めると、上表の 7 root はそれぞれ**同じ 19 資産**を含む。

| 記録の集合 | root への広がり | 言えること |
|---|---:|---|
| 7 Scene ＋ 設定 1 ＋ 出力 10 の 18 資産 | 各 7 root（この記録の group 58） | 1 Scene の保存編集でも 7 root が Overlay 候補になり得る |
| 残る `Seasons/Materials/DemoCellLit.mat` | 112 root（group 5、付随 asset も含む） | 共有材質が届く root 数と、再計算すべき Lighting の件数とは違う |
| 19 資産と .meta | 38 / 38 の SHA-256 が手元のファイルと一致、19 / 19 の GUID も一致 | その Build の入力ファイルとの対応。Git の `c93cab00` から調査基準までこの 38 ファイルに差分なし |
| 配布物 | `files` 253 項目、実ファイル 253、サイズ・SHA-256 不一致 0 | 当該 manifest と出力の整合。発行者の真正性やロード後の画質は別 |

比較できた v1 記録 5 件では、LightingData.asset が属する組はいずれも 7 root、18 資産だった。番号は版内だけで有効。照合手順は各 path と `path + ".meta"` を `sourceFiles` に突き合わせ、展開済みファイルの SHA-256 と比較し、`files` は `content/` 相対でサイズと SHA-256 を照合した。ローカルの過去出力に依存する観測で、別 checkout に同じ記録がある保証や作成時の Git head の証明は無い。

**反例**　ライトだけ変え、古い画像と一緒に正常に Content Build できたと仮定する。新しい manifest には新しいライトと古い画像の正しい hash が並び得る。記録の検査は通っても、ライト変更後に焼いた証明は無い。逆に代表の形状には直接触れない変更が同じ閉包に含まれ得る。**出力を参照する関係と、出力を作るために読んだ関係を区別する**。[既存の計測範囲](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)も lightmap / lighting data の振る舞いを未測定としている。7 root の記録から、Unity が各単位に同じ 7 Scene 分のデータを格納・常駐させるとは言えない。


## 第4章　同じ変更で比べる Before / After

**対象**　既に上記の Scene 群があり、担当者が LocalFill を直して保存した直後から、次に渡せる状態まで。1 工程は人が開始または判断するまとまり。複数 Scene を揃える作業も 1 工程と数える。ファイル数、クリック数、計算時間ではない。初回のコンテンツ制作と通常のレビュー・コミットは両方から外した。

| Before　現行の手作業を復元 | After　明示実行まで実証できた場合の案 |
|---|---|
| ① 他の作業を保存し、意図しない自動生成を避ける | ① 保存・入力版を確定。対象を選び、内訳・書込み候補・既存版を確認 |
| ② Full から開き直し、残りを Additive で足す | ② 「この組を生成」を指示。隔離した作業領域で左②〜⑥を実行し、結果と差分を返す |
| ③ 7 件一致、余分な Scene・Whitebox 無しを目視 | 同上。パスと GUID を照合し、不足・重複・余分・別表現を拒否 |
| ④ 設定割当、GI フラグ、太陽と局所光を確認 | 同上。条件違いは直す箇所を示して停止。光を勝手に加えない |
| ⑤ Generate Lighting、完了を確認 | 同上。開始失敗・取消・中断を完了と区別 |
| ⑥ 対象 Scene だけを保存 | 同上。保存 hook の波及を含めて検査 |
| ⑦ 差分、参照、画像、.meta、他 Scene の汚染を確認 | ③ 出力と Scene の差分をレビューし、生成元が変わっていないことを確認して採用 |
| ⑧ 境界と着脱の見た目を確認 | ④ 同じ確認を残す。構造検査で代替しない |

**反復作業の見積りは 8 → 4、4 工程減**。自動化される 5 工程の代わりに生成指示が 1 工程増える。旧手順の「Full を先に開く」と 7 件列挙を重複して開く意味には読まない。[Lighting の選択](../../unity/Assets/SampleGame/DependOnAll/Editor/WorldAuthoring/WorldWorkspaceSelection.cs)は Cell、Environment、Season Lighting、任意の Cell Lighting の順で最大 4 件。[Open](../../unity/Assets/SampleGame/DependOnAll/Editor/WorldAuthoring/WorldWorkspaceSceneOpener.cs) は先頭が Single。2 回押すと最初の組が残らない。手で補うなら 4 件からもう一方の 3 件を Additive で追加する。これを忘れる事故、同名 Whitebox の誤選択、8 件目の混入、画像だけの引渡しを防ぐのが狙い。

**先に払う費用** は組の宣言、隔離環境の準備、正常な初回生成と差分確認。初回の観測だけの実証では **0 工程減** で、記録照合の手間が増える。自動実行を作る条件は、複数回の制作で削減時間または事故回避が導入・保守・環境準備を上回ること。時間は未測定。軽い処理を既に 1 操作で安全に完結できるなら案 A を残す。

**取得量も分けて数える。** 既存の Built で駅や Spring を見るだけなら、既に編集用の該当 Scene 群や EXR / PNG の原本を直接開かずに済む。上記の例で生成ファイル 20 件を手動で取得する追加作業は不要。代わりに Content の bytes を取得する。単位版で Spring に入るなら `common`・`OutGameScene` と `InGameScene`・`Season_Spring` が関わり、2 Cell 分だけを取れる保証は無い。未要求の他季節の payload は先読み等が無ければ不要。全単位の metadata を読む場合はある。これは現行配信の利点で、提案による追加の削減として数えない。

一方、7 Scene の一部を手元で焼く担当者には全入力と import 依存が要る。1 Scene を編集中でも、照明の参照が実際に同じ 19 資産に広がるなら、残り 6 件や画像なしで忠実に編集・再生成できるとは約束しない。**追加で省けるのは**、照合記録で利用可と確認できた人が、確認のためだけに外部 DCC 原本や隣室の制作データを取り寄せて同じ生成をやり直す作業。対象版の実行用データは必要。欠けた原本の代用に Content Directory を逆変換しない。


## 第5章　OSM で再利用するものと残る穴

### 5.1 責務と実装の照合

| 正本と現行実装 | 使えるもの | 足りないもの、または守る線 |
|---|---|---|
| [§5](../../unity/Assets/Docs/Architecture/05-scene.md)・[§11](../../unity/Assets/Docs/Architecture/11-scene-graph-editor.md)・[§34](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md) | 実行時の親子、SceneResourceMap、payload と Variant、SceneDirector の寿命。Cell は StreamByDistance、companion は親の構造で分類。§34 の desired set は到着設計 | 兄弟にまたがる制作上の依存と別。親子、14 個の SceneState、距離判定に手を入れない |
| [§24](../../unity/Assets/Docs/Architecture/24-rendering-system.md)・[§27](../../unity/Assets/Docs/Architecture/27-folder-structure.md) | 季節全体の照明は App の RenderEnvironment が lease を調停。職種 Scene の生成・回復は Game Editor。フォルダは制作配置と単位割当の入力 | 既存の [生成 transaction](../../unity/Assets/SampleGame/DependOnAll/Editor/WorldAuthoring/WorldCompanionCreationTransaction.cs) は新規作成とその所有証明に限定。人が既に編集した Scene 群の巻戻しには使えない |
| [§18](../../unity/Assets/Docs/Architecture/18-asset-description.md)・[Selection](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Selection)・[Materialization](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization) | SceneResourceContentMaterializer が graph・候補・tag・root ごとの参照閉包を BuildMaterializationSnapshot に固定。BuildPurposeResolver が目的から表現と root を BuildPlan に選ぶ。空 Variant は Full | BuildPlan は必要な結果を選べる。どの演算をどう実行したかは含まない。未生成で参照先が無い時は materialize の前にも検査が要る |
| [BuildContentCoordinator](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/BuildContentCoordinator.cs)・[BuildContentUnits](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/BuildContentUnits.cs) | projection、preflight、閉包ファイルと .meta の前後 hash、UnityContentDirectoryAdapter、staging、成功結果。Full と Incremental | 同じ入力のまま古い生成物を Build できる可能性を排除しない。欠損が前後とも同じ場合もある。Incremental は照明等の再生成指示ではない |
| [§20](../../unity/Assets/Docs/Architecture/20-variant-checkout-workflow.md)・[UnitLayout](../../unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameUnitLayout.cs)・[BuildUnitPlanner](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Selection/Units/BuildUnitPlanner.cs) | 一括、または revision を木の単位に分割。root の割当と資産の持ち主を検査。兄弟への依存を拒否、祖先資産は子に複製され得る。同じ key・kind の表現を別単位に分けない | 設計した計算境界と配信境界が両立するかを既存 planner で確認。GUID の同じ実体が複数の directory で共有されるとは限らない。通常経路は直接の Content Directory。Addressables の互換用途と混同しない |
| [§13](../../unity/Assets/Docs/Architecture/13-resource-system.md)・[Distribution](../../unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/Distribution) | transport.json の files、単位版 revision.json の索引と各 manifest の digest、既存の取得・cache 修理・install・lease。最初に bootstrap と祖先を登録し、許された追加経路で要求単位を足し、終了時に逆順解除 | 配信の完全性と利用可能性を判定できる。生成理由は判別しない。別の resolver、登録、実行時 cache を作らない。IAssetManagement と AssetOwner の寿命は現状維持 |
| [Overlay](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentOverlayPlanner.cs)・[§35](../../unity/Assets/Docs/Architecture/35-declared-play-path.md) | sourceFiles と任意の sourceClosure を使った編集検出、base と手元の閉包の両方への照合、複製が供給する root、作り直せない root、上書きの再利用 | Script、Packages、ProjectSettings、外部工程の入力や未保存変更を全部は表さない。Unity が返さなくなった参照もある。Overlay の再利用判定は生成との対応を保証しない |
| [Artifact Storage](../../tools/Artifacts/README.md)・[保存 program](BUILD_SYSTEM_ARTIFACT_STORAGE_PROGRAM.md) | Evidence、Build、Content の保存、取得、検証、保護と清掃。Evidence は作業中と終了後 30 日。Build / Content は系列の保持規則 | Build は Player、Content は規定の配布物。任意の Unity 制作資産への永続ストアではない。Evidence の寿命に製品の再現性を依存させない |

[AssetDatabaseGateway](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization/AssetDatabaseGateway.cs) は `GetDependencies(path,true)` を使用。[AssetDependencySnapshotBuilder](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Materialization/AssetDependencySnapshotBuilder.cs) は Assets 外や script 等を除外する。`ContentSourceHashes`（[定義](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentOverlayLocalSource.cs)）の hash 規則は再利用候補。ただし internal 型の参照を広げるための asmdef 変更は行わない。`ContentOverlaySelection.Select` の簡易逆引きと、欠損・移動・旧版を扱う `ContentOverlayPlanner` の違いを保つ。

### 5.2 実在する別の生成処理との比較

| 生成 | 入力 → 更新先 | 既に実証されている共通点と差 |
|---|---|---|
| [SceneResourceGenerator.Generate](../../unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph/SceneResourceGenerator.cs) | node、payload、辺 → SceneResource 群・map、孤立資源の整理 | ValidateAll、生成後検査、ComputeCurrentHash と [IsGenerateStale](../../unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph/ViewModel/SceneGraphViewModel.cs)。identity・load type・payload GUID / Variant・辺等の hash の先頭 8 bytes は生成忘れの検出用。出力一式の完全性まで示さない |
| Scene 体積 | 保存 Scene の形状と子の体積 → 当該 Resource と祖先 | 影響範囲は親の鎖。候補外の子を畳み、変化時に保存する。計算が軽く、その場で更新する意味がある |
| 代表 Lighting | 指定 Scene 群・設定・共有物 → 出力と複数の参照 | 範囲が親の鎖で決まらず、処理に時間がかかり、編集ファイルも触る。保存の時点で体積更新を誘発し得る |
| Content Build | plan と snapshot → 実行可能な directory | 既に前後検査と公開の境界を持つ。後段の所有者としてそのまま使う |

**複数例で確認できる要求** は、入力範囲を決める主体、変更を検出する根拠、書込み先の所有者、結果を採ってよい時点を説明できること。**共通の登録 API・出力形式・タスク実行器が必要との実証は無い**。体積は既存 hook、Generate は既存ボタンに残す。Lighting と外部 DCC を並べただけで共通の実装契約を確定しない。

### 5.3 既存計画との順序

- [四季](SEASON_WORLD_DESIGN.md)と [S-9](STREAMING_S9_PROGRAM.md) はそれぞれ制作実証とテレメトリの計画。全 Cell への展開や性能計測を Bake 採否の条件にしない。
- [HLOD](HLOD_PROGRAM.md) は Gate 0 の問題観測、Gate 1 の半径・LOD・独立した遠景等との比較の後に必要性を判断。[resident pilot](HLOD_RESIDENT_PILOT.md) は手製 proxy 1 と常駐 2 群の未承認候補。自動簡略化、baker、RenderWorld / BRG の契約は前提にできない。
- [Play の上位計画](PLAY_CONTENT_RESOLUTION_PROGRAM.md) と [cache 戦略](CONTENT_CACHE_STRATEGY.md) の実装済み部分を使う。[S5 revision 4.1](EDITOR_WORKFLOW_PROGRAM.md) は採用済み。a の record、b の host 境界、c の表示・操作、d の移設と公開、e の pin と hook に新要件を混ぜない。Bake の診断は別表示から始める。[BuildSystem の独立](ASSET_BUILDSYSTEM_INDEPENDENCE.md)・[単独入口](BUILDSYSTEM_STANDALONE_ENTRY.md)の順序も変えない。
- Storage program は保留項目つき完了。別 PC 委譲の構想だけで再開しない。

**open PR の確認**　GitHub の一覧・本文・変更ファイルを確認。調査時点で全 7 件が develop 向け Draft。いずれも採用済み動作として扱っていない。

| PR と確認時の head | 影響 |
|---|---|
| [#286](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/286) `f152bb95` | LAN 別 PC 取得、ContentArtifactSource の変更と検証中の経路。別 PC の生成依頼・制作物採用を保証しない |
| [#276](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/276) `725f4fc9` | Play 直後の reload と統合の調査は保留。Play から重い処理や reload を誘発させない |
| [#264](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/264) `ca78a49c` | 複数 graph の Generate 時の閉路検出。制作上の生成依存まで SceneGraph に運ばない |
| [#285](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/285) `04e79889`・[#282](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282) `227386f3` | Scene 操作の個体寿命、外部設計評価。Runtime の終了契約に依存しない |
| [#281](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/281) `53732a54`・[#265](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/265) `dcf53376` | VFX テスト入口、Update の例外隔離。今回の対象に直接の変更なし |


## 第6章　Unity 6.6 に残す処理

**判断の順**　ある source が import されるたびに、その import 結果として閉じる処理か。そうなら Unity の依存宣言と cache に任せる。次に既存の生成ツールだけで解けるかを見る。プロジェクト固有の複数入力の選び方、元データなしの引渡し、複数箇所の書込み、公開前の適合判断が残った場合だけ明示工程を検討する。

### 6.1 Import と明示工程はどこが違うか

| 例 | Unity が知ること | 残る判断 |
|---|---|---|
| `.roadshape` から Mesh と補助データを import | [refresh](https://docs.unity3d.com/6000.6/Documentation/Manual/AssetDatabaseRefreshing.html) が importer の版・target 等の静的依存と import 中に見つける動的依存を扱う。[ScriptedImporter](https://docs.unity3d.com/6000.6/Documentation/Manual/ScriptedImporters.html) の OnImportAsset で同じ source の出力に安定した識別子を付ける | 別ファイルを読む場合も宣言できるならここで完結。独自の stale 判定・ジョブ・cache は不要 |
| 配置済み道路 Scene 群と建物から経路を作り、Surface の参照を更新 | Native の計算とパッケージの保存手順を利用可能 | どの配置・agent で作り、誰の Scene を書き、どの版と合わせるか。source の再 import が他人の Scene 保存を起こす構造を避ける |
| 既存 Scene 群に Generate Lighting | Unity が光の相互作用を計算し、生成した画像を import する | 焼く範囲、active Scene、完了、保存、次に使える版の確定。EXR の再 import だけでは照明は再計算されない |

入力の個数だけで分類しない。[AssetImportContext の実装](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.6.9f1/Editor/Mono/AssetPipeline/AssetImportContext.bindings.cs#L61-L200)には以下の区別がある。

- 素の設定ファイルの bytes を読むなら [DependsOnSourceAsset](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AssetImporters.AssetImportContext.DependsOnSourceAsset.html)。別モデルの import 後の形状に依るなら [DependsOnArtifact](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AssetImporters.AssetImportContext.DependsOnArtifact.html)。後者は未 import の依存を登録できる。
- 外部設定の値は、その所有者が import の外で [RegisterCustomDependency](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AssetDatabase.RegisterCustomDependency.html) に名前と hash を登録・更新し、importer が [DependsOnCustomDependency](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AssetImporters.AssetImportContext.DependsOnCustomDependency.html) を宣言する。外部変更を誰が観測して登録し直すかまで必要。既成の Lighting をこれで起動しない。
- [GetDependencies](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AssetDatabase.GetDependencies.html) は参照を列挙し recursive なら自身も含む。実際に Build に入る物や演算が読み取る値の完全な一覧ではない。[GetAssetDependencyHash](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AssetDatabase.GetAssetDependencyHash.html) は path、source、meta、target、importer 版等を反映する変更の手掛かり。[C# 側](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.6.9f1/Modules/AssetDatabase/Editor/ScriptBindings/AssetDatabase.bindings.cs#L654-L775)の先は native。単独で他 PC の入力同一性や出力の完全性を認定しない。
- [Accelerator](https://docs.unity3d.com/6000.6/Documentation/Manual/UnityAccelerator.html) は import 結果、shader variant のコンパイル、texture 圧縮の再利用を支援。[GI Cache](https://docs.unity3d.com/6000.6/Documentation/Manual/GICache.html) は GI の中間計算を再利用する。まずこれらを使う。どちらの hit も制作上の採用記録にはしない。Library を配信物にしない。

### 6.2 個別の生成と実行環境

**複数 Scene の Lighting と従来の Probe**　[6.6 の手順](https://docs.unity3d.com/6000.6/Documentation/Manual/bakemultiplescenes.html)では Scene 間で影・間接光が影響し、lightmap は Scene 別に着脱できる。従来の Light Probe データは同時に焼いた範囲で共有。[BakeMultipleScenes](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Lightmapping.BakeMultipleScenes.html) の一般説明だけで OSM の Content 分割時の実メモリは確定しない。加算ロード等での [再四面体化](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/LightProbes.Tetrahedralize.html) の要否と時点は消費側の別課題。

- [正確な版の C#](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.6.9f1/Editor/Mono/GI/Lightmapping.bindings.cs#L598-L644)で `BakeMultipleScenes` は void。重複 path を拒み、保存確認後に先頭を開き、残りを Additive で開く。loadedSceneCount で開始し `BakeAsync()` の戻り値を消費しない。完了時は `SaveOpenScenes()`、元の setup があれば復帰。呼出しから戻ったことは成功を意味しない。取消時にも同じ復帰が保証されるとは読めない。
- 当時の「Auto Generate off」は現行の操作名として転記しない。[giWorkflowMode は obsolete で setter が空](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.6.9f1/Editor/Mono/GI/Lightmapping.bindings.cs#L110-L126)。[BakeOnSceneLoadMode](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Lightmapping.BakeOnSceneLoadMode.html) には Never と IfMissingLightingData がある。隔離先で Scene を開く前から意図しない開始を防げるかを確かめる。
- 代替は隔離した Editor で明示した集合と active を照合後、同期 [Bake](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Lightmapping.Bake.html) か [BakeAsync](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Lightmapping.BakeAsync.html) を使う方式。後者の bool は開始。完了・取消・例外・期限超過を区別し、保存・再読込も検証する。実際の active、順序依存、再 Bake 時の GUID 維持、取消直後のファイル状態は要実測。
- 参照した [6000.7 の snapshot](https://github.com/Unity-Technologies/UnityCsReference/blob/5806a4be2e81a3112ff65fa25835b23efbd4d0a8/Editor/Mono/GI/Lightmapping.bindings.cs) ではこの `BakeMultipleScenes` メソッド本体は 6.6.9f1 と同一。Enlighten realtime GI 廃止予定の注記はある。native の互換性や出力一致には広げない。

**APV**　[URP Baking Set](https://docs.unity3d.com/6000.6/Documentation/Manual/urp/probevolumes-usebakingsets.html) は 1 Scene が属せる集合が一つで、[同時に active にできる集合も一つ](https://docs.unity3d.com/6000.6/Documentation/Manual/urp/probevolumes-concept.html)。一部を外す試行は不完全になり得る。Core 17.6.0 の `Editor/Lighting/ProbeVolume/ProbeGIBaking.LightTransport.cs` 329 行以降では loaded Scene の LightingDataAsset を更新・必要時作成する。集合の正本は Unity に置き、別の重複集合を作らない。通常の照明と書込み先が衝突しないか実測する。Spring で APV を使用した証拠はない。

**Navigation**　[AI Navigation の NavMeshSurface](https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/NavMeshSurface.html) に収集と構築を任せる。導入済み 2.0.14 の `Runtime/NavMeshSurface.cs` 267〜301、380 行以降で収集・構築・更新を確認。`Editor/NavMeshAssetManager.cs` 149〜172 では完了後に旧資産を条件付きで削除し、データを差し替え、新規作成と Scene の dirty 化を行う。新しいファイルだけ回収すれば安全とは限らない。複数 Scene の収集対象、境界の接続、agent 別の再利用は個別に検証する。

**Mesh・HLOD・DCC**　[Mesh LOD と LOD Group](https://docs.unity3d.com/6000.6/Documentation/Manual/LevelOfDetail.html)、[MeshLodUtility.GenerateMeshLods](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/MeshLodUtility.html)、[Mesh.CombineMeshes](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Mesh.CombineMeshes.html) で足りる処理を除外。複数の入力群を一つの proxy がどこまで覆うか、material・lightmap UV・表示切替・品質をどう扱うかは個別設計。BRG の採用からオフライン生成の必要性は導けない。[DCC の交換形式](https://docs.unity3d.com/6000.6/Documentation/Manual/3D-formats.html) は FBX 等の既存 import を使う。外部変換が必要な場合に限り、入力確定と出力検査を export の前後に足す。

**無人実行**　[Editor 引数](https://docs.unity3d.com/6000.6/Documentation/Manual/EditorCommandLineArguments.html) の `-batchmode -projectPath … -executeMethod … -logFile …` が候補。静的入口から対話なしで同じ処理へ入る。GI に `-nographics` を使わない。非同期に `-quit` を付けて待機を代用しない。graphics・lightmapper・ライセンス・ログ・今回の run 固有の結果・process 終了を個別に検証する。古い結果ファイル、完了通知だけ、終了コードだけを採用根拠にしない。契約は [Harness の停止規則](../../tools/Harness/README.md) も参照。今回は起動・Bake・Build・Unity テストをしていない。


## 第7章　三案を同じ変更で比較する

想定は §2 の階段 B の変更、元データの無い台詞担当、旧版を壊さない再生成。下のコード、YAML、CLI は比較用の疑似例。新しいファイル形式や公開 API を定めない。

| 比較軸 | A　個別ツールのまま | B　既存の選択・公開前検査に接続 | C　独立した工程管理 |
|---|---|---|---|
| 誰が対象を決めるか | 各ツールの設定と担当者 | 各ツールが宣言、Game の Editor が照合 | 工程ごとの明示定義と共通の実行側 |
| 階段 B の影響 | Surface の担当者が列挙 | 旧・新の入力一覧で歩行者用を指し、選択された消費先に照合 | Build 要求なしでも同じ影響を一覧化、必要なら既存ツールへ渡す |
| 元データなし | 取得済みの版は使える。製作根拠は個別確認 | 確定版の記録があれば対応を表示。未記録は不明 | 同左。独立させても証拠欠落は直らない |
| 初回に出力が無い | 各ツールから作る | plan より前に個別宣言を読める必要がある | 定義から作成依頼可。Unity の書込み制約は残る |
| 複数処理と失敗 | それぞれ隔離・検査 | 工程固有の隔離を残す。照合と公開判断の重複を減らす | 実行記録・競合管理を再利用できるが、取消・リカバリは処理ごとに必要 |
| 初期費用・継続負担 | 最小。担当間の引渡しが増えるほど人の照合が増える | 中。版を結ぶ記録と読めない時の規則が必要 | 大。実行環境、形式移行、状態管理、失敗境界の保守 |
| 選ぶ条件 | 単一担当、既存機構で依存・鮮度が完結 | 複数人、部分環境、旧生成物の混入を判別したい | 独立した複数工程が Build 外の同種の運用に繰り返し困る |

### A　既存の入口で個別に完結する

```text
NavMeshSurface  Walkers  / Collect Objects = Volume / A・B・C の対象 layer
NavMeshSurface  Carts    / Collect Objects = Volume / A・C の対象 layer
担当者が Walkers の Bake → Scene と NavMeshData の差分を確認
Spring の場合は Generate Lighting → Tools/OSM/Content/Build spring-full
```

上の layer は例。volume への出入りと対象 Scene の開き方は Game が確認する。1 source に閉じる場合は例えば次で足りる。

```csharp
// ScriptedImporter.OnImportAsset 内の利用像
ctx.DependsOnSourceAsset("Assets/Roads/widths.json");
ctx.DependsOnCustomDependency("Transit/RoadRules");
var mesh = ConvertRoad(ctx.assetPath);
ctx.AddObjectToAsset("surface", mesh);
ctx.SetMainObject(mesh);
```

現行の `Tools/OSM/Content/Build spring-full` は Incremental、publish なし。個別処理の誤った組合せを発見できる仕組みは自動では増えない。

### B　Game で結果を照合し、既存 Build に渡す（推奨）

```text
制作時の既存設定     Walkers Surface と対象範囲、agent、layer
Game の対応付け例    station.walk → 利用先 StationNavigation / Full → 必須
前回の採用記録例     入力 A@a B@b C@c、設定 p、生成器 v、出力 N@n、参照 Scene@r
差分の説明例         B@b → B@b2。station.walk に影響。station.cart は対象外
```

```csharp
// Game Editor 内の利用像。Inspect、Check、Decide は仮名
var observation = station.Inspect(purpose, selectedBase, localChanges);
var prepared = PrepareContent(purpose);  // 既存の materialize・選択・bootstrap
var relevant = station.Check(observation, prepared.Plan.SelectedContent, prepared.Snapshot);
var decision = Decide(relevant, buildUse);
if (decision.CanBuild) RunExistingBuild(prepared);
```

初めは上の観測と説明だけ。`Inspect` は明示的なリストを起点にし、欠けた生成先も返す。準備に失敗したら手前の理由を残し既存 Build の失敗を隠さない。導入が進んだ場合の利用者操作は、対象を選んで「変更影響を確認」、必要な工程だけ既存ツールで作成・採用、通常の Build。実行と判定の関数を分け、検査が暗黙に Bake しない。

**なぜ BuildPlan・Snapshot・Manifest の欄追加から始めないか。** 選択されない入力からも影が落ちる。生成して初めて root が現れる。Build は計算が終わった状態しか見ない。そこで、選択前の Game の設定と成功記録を入口にし、選択後の対象絞り込みに plan と snapshot を使う。最初は手元に置いた版別の記録を読み、配送契約は増やさない。既存の sourceClosure だけで足りる確認には追加記録を要求しない。

### C　Build から独立して生成を管理する

```yaml
# 独立案で必要になり得る情報の例。設定値の正本は Surface
id: station.walk
processor: station-navigation
settings: WalkersSurface
reads: [Hall, Stairs, Shop]
writes: [WalkersData, NavigationSceneReference]
consumedBy: [StationNavigation/Full]
```

```text
bake inspect station.walk --against source-r17
bake run station.walk --input source-r18 --isolated
bake verify station.walk --result attempt-52
```

この CLI は存在しない。採用は未変更の入力に対する差分審査の後。明示登録した処理だけ呼び、DCC には Unity 不要の経路を残す。別の出力が必要なら版を指定して先に用意する。初期にこの案を選ぶと、APV や Surface の設定・依存、既存 Build の結果管理を二重に書きがちになる。実行順や委譲に実績が生じた段階で再評価する。

### BakeDefinition 仮説の採否

一つの定義に「予定」「前回観測」「誰がどの版を採ったか」を混ぜると、設定を変更した瞬間に過去の根拠が消える。**入力と所有権は既存の制作設定、観測と履歴は別の成功記録、使う時の厳しさは用途側**に分ける。永続的な論理 ID は同じ作業を指し、processor 版は内容の同一性を判定し、試行 ID は実行を区別する。同じ入力の別解を上書きしない。設定に既に安定 ID があればそれを使う。全 Baker 共通の ScriptableObject、インターフェース、reflection 登録は今回は採らない。


## 第8章　何を正本にするか

提案する記録は処理ごとに必要な事実の整理であり、全項目を全処理に要求する schema ではない。

| 事実 | 所有者と置き場所 | 代用しないもの |
|---|---|---|
| 何を作るか、何を読むか | 制作者が管理する Game の設定、Unity の Surface・Baking Set・Scene・外部 export 設定。足りない組合せだけ Game の Editor 用宣言。チームで共有する入力は版管理 | Hierarchy の偶然の開き方、フォルダ全探索、Scene 名の座標 parse |
| 必要な入力の確定 | 個別処理が実行前に解決した一覧。入力の役割、順序の有無、GUID と必要なら local fileID、外部 ID、path、内容・.meta、探索条件、上流出力版 | 現在の GetDependencies だけ、Git head だけ |
| 所有権と配置 | 制作チームが出力先、更新可能な既存資産・参照箇所、削除可否を明示。Unity が置き場所を決めるものは許す範囲と実測一覧を照合 | 書ける場所はすべて所有、出力と同じフォルダなら削除可という推定 |
| 実際の出力 | Unity 資産、更新した Scene、.meta と外部成果物の採用済み集合。初期の Lighting では現在どおり Git / LFS。出力組ごとに path・GUID・依存先・長さ・内容 hash を保持 | Library、キャッシュ命中、一つの画像の存在 |
| どう作ったか | 試行別に作業領域外の Editor 用レポートへ、実行前入力、設定と処理版、環境、出力、前後差分、検査と失敗理由を保存。初期実証はローカルのみ | 更新中の宣言、失敗した試行を最後の成功へ昇格すること |
| 何をチームが採用したか | 共有が必要な段階で、出力と同じ変更でレビューする小さな成功記録、または版管理した外部成果物への参照。成功記録自体は入力 hash 外。採用履歴は既存 VCS / CI が持つ | 作成時刻が最新のファイル、履歴のための新 DB |
| 何として配ったか | Content の identity、manifest / index digest は既存配信。Build 側が成功記録の digest と実際の出力 hash、選択 root、発行された版の digest の対応だけを外に保存 | 生成前の commit を配信版とみなすこと、Runtime DTO への制作情報の追加 |

**共有時の信頼**　base の発行記録を、信頼する CI 成功結果やレビュー済みの版管理情報から取得する。候補は `(target, purpose, revision, manifest または index の SHA-256) → 採用記録の digest と対象 root` の対応。目的版か単位版かも照合する。第三者から取得した記録が自称する digest だけは信用しない。出力と一緒のコミット自身の SHA を先に埋める必要はない。生成前の入力 revision と差分、採用後の出力一覧で固定し、採用 commit と Content 版の対応を後で結ぶ。共有経路が無い間は Unknown。**生成の根拠が不明でも既存配信の検証結果を改変しない。**

### 入力にも出力にもなる Scene を扱う

単純な「実行前の Scene hash と現在の Scene hash が同じなら新鮮」は成立しない。Bake 自身が参照を変え、参照先が同じ Scene 群へ戻るからである。前後の比較を分け、必要に応じて判定を細かくする。

1. **初期は前後を分ける。** 隔離した入力版の全ファイルと実行条件を固定し、実行中に許された書込み以外が無いことを確認する。更新する Scene は対象ごとに事前値と採用後の値の両方を残す。想定した参照差分だけと確認できた回の**採用後の状態**を次回の比較基準にする。入力が変わらない再点検で自分の出力を原因に Stale を繰り返さない。
2. **同じ採用済み状態への一致と別環境での再計算省略を分ける。** 既知の採用後状態が丸ごと一致すればその場で利用可能。差分を意味ごとに分解できない時は変更候補または Unknown。出力参照の変更を一律に無視しない。キャッシュ探索のため Scene YAML から一部フィールドを正規表現で落とさない。
3. **必要性が出た時だけ精密化。** 個別処理が Unity API から GI に寄与する値と参照、または衝突形状等を漏れなく抽出できると検証した場合だけ、その範囲で別入力版への再利用を広げる。Scene の保存だけで hash が動くコストと過剰な再生成の幅を測る。初期の粗い比較で足りればここへ進まない。

## 第9章　変更影響と再利用のルール

### 9.1 どの処理に届くか

**導出の単位**　旧成功時の入力集合と現在の設定から解決した入力集合を突き合わせる。小規模なら各宣言を順に走査する。大規模で必要なら成功記録から GUID → 処理の逆引きをメモリに作り直す。これは候補抽出の補助で、正本にしない。

| 変更 | 検出と次の動作 |
|---|---|
| 入力の追加・削除・差替え | 旧と新の和集合に当たる処理を調べ、集合自体の差も比較。旧にしか無いものも拾う。完全な入力版で削除が確定した場合だけ削除と判断。必須入力の実体が無ければ実行不能 |
| layer・領域・filter・Scene の出入り | 対象候補を生む範囲と条件も記録。前回含まれなかった物の侵入は旧逆引きでは見えない。範囲を再列挙できない部分環境なら Unknown。新しい宣言と廃止した宣言も比較し、残存出力は自動削除しない |
| 移動・改名 | GUID を先に比較。path に意味がある import・出力先・外部相対参照では再判定。依存しないと証明した移動のみ再利用。GUID 再発行、同名異物、衝突、欠けた .meta は無条件に追従しない |
| 共有 asset、設定、processor の変更 | 内容と .meta、実効設定、生成器やスクリプト、必要な package・Unity 版、target、品質設定、外部 tool と plugin を比較。同じ名前でも版違いは再判定。影響外を証明できる値だけ除外 |
| 他の生成結果を読む | 上流の明示した出力と採用版・内容 digest を固定。上流が未確定なら下流の現版利用を保留。再生成後に依存した出力が同じで、読んだのが bytes だけなら下流は再計算不要。循環要求は経路を示して拒否し、一つの共同計算か明示した前版入力へ分解 |
| 出力消失・破損・孤立 | 必須一覧と実体、参照解決を照合。採用済みの同じ組があれば再取得を先に試す。失敗しても制作者のファイルを消さない |

**差分の計算例**　B の階段を外した時、旧の歩行者入力 {A,B,C} と新 {A,C} から B の影響を拾う。上流の DCC で C の材質表現だけが変わり、経路が読む衝突 Mesh の digest は不変なら、その限定を実証した経路は再利用できる。影響判定 → 上流の確定 → 必要な下流の再判定で足りる。汎用依存グラフの保存、スケジューラ、最適化器を作らない。

### 9.2 Current / Stale / Unknown / Missing を単一 enum にしない

| 独立して答える質問 | 例 |
|---|---|
| 何に対して比べるか | 指定した base、base ＋ローカル編集、固定された製品入力 |
| その版の入力が見えるか | 全部、部分、未取得、削除確定、未保存変更あり |
| 何を利用できるか | 必須の成果物一式が検証済み、取得可能、ローカルに無い、破損、参照が解決不能 |
| 入力と出力の対応をどこまで証明できるか | 全条件が合う Current、影響する差が確定した Stale、情報が足りない Unknown、生成不要 |
| いつ採用できるか | 実行中、検査待ち、採用済み、失敗・中断。直近の試行と最後の採用は別 |

**Missing は必要な物の所在を伴う。** ローカルの生成済み asset が Missing でも base の配布物は利用可の場合がある。欠落した出力は Stale と同時に成立する。hash 不一致は破損や未採用編集を疑い隔離する。判定例は次のとおり。

- 入力・処理・実効設定と出力検査が一致した採用版を使う。条件そのものに明確な不一致があれば Stale。照合範囲の保証が無い場合は Unknown。既知の不一致と追加の不明点は両方報告する。範囲の広い hash の差だけなら影響候補に留め、当該処理の入力だと確定してから Stale とする。
- **制作ソース未取得だけでは Stale にしない。** pin に対応する有効な生成記録と検証済み配布物があれば「その base に対して Current」。手元の差分の影響が確定すれば「ローカル編集込み」は Stale。影響の有無を示せなければ Unknown。欠けたファイルに空の hash を割り当てない。
- **信頼できる一致と利用可能性が揃えば生成 0 回**。生成物が手元に無いだけなら取得・検証。変化が確定すれば対象のみ明示生成。不明なら記録・不足入力の回収か、完全な環境での再生成を選ぶ。記録が無い代表 Lighting を最初から Current と遡及認定しない。

**台詞担当が見る診断の例（提案）**　配布物が利用できても手元の経路確認を保証できない例。判定の範囲を必ず添える。

| 対象 | 比較先・根拠 | 操作 |
|---|---|---|
| 駅の歩行者用経路 | base R。採用記録と manifest の照合済み。元の階段 Scene は未取得 | 既存の Built で駅を確認可。Bake 0 回 |
| 同じ経路 | R ＋ 手元で保存した階段 B の形状変更。歩行者用の入力が異なる。経路の生成物は旧版のみ | 変更後の通行を確認する前に、担当へ歩行者用 1 件を依頼。台車用と照明はこの変更では不要 |
| 衣装の FBX | base R の Content は検証済み。export 時の rig の版が不明 | R の表示は可。手元の rig に合わせた製品 Build には、記録を回収するか export をやり直す |

### 9.3 同じ入力に異なる出力があり得る

照合用の入力には、正規化した役割別メンバー、出力に効く順序と active、ファイル・.meta、設定、処理版、上流結果、実行環境の適合条件を含める。順不同の集合だけ安定順にし、順序に意味がある引数は保存する。GPU、driver、乱数 seed 等は必要性を測定し、分からない間は異環境での同等性を仮定しない。

- **対応** はその入力・条件で生成した証拠。**完全性** は採用した具体的な出力 bytes、.meta、参照が揃うこと。**再現性** は再試行間でどこまで一致すべきか。**品質** は見た目や経路の利用結果。各々を独立に判定する。
- データ表なら同一 bytes、NavMesh なら到達可否・禁止領域・経路コスト許容幅、照明なら固定カメラ・露出での境界と意図した差の観察など、用途ごとに基準を決める。一致を要求しない生成でも配布・取得する一つの結果は hash で固定する。異なる結果を同じ digest として流通させない。


## 第10章　Editor Play と Content Build にどう接続するか

### 10.1 現在の入口を変えずに読む

1. **利用対象を確定**　Play の選んだ purpose・target・base と digest を読む。checkout の `UserSettings/OSMContentPin.json` が指定する版を勝手に最新に替えない。単位版は `revision.json`、一括版は `transport.json` の digest に結ぶ。新しい base 選択器を作らない。
2. **入力範囲を確認**　base の `sourceClosure` は版別の root・資産と所属の組、`sourceFiles` は path 別 hash。前者は欠け得る。単位版では各単位の manifest の写しを照合して合わせる。全単位の metadata と payload 全取得は異なる。写しも installed の manifest も使えない単位があると既存の上書き計画は止まる。生成の Unknown を理由に既存の拒否を緩めない。
3. **供給経路を区別**　Source は手元、Built は検証済み配布物。Built + open scenes は Dirty も含む開いた Scene の Play 前複製を優先、Built + local edits は加えて上書きを計画。複製は Scene の参照先全てを同じ生成版にするものではない。複製保存が Dirty な他 asset に書く場合があり、既存の保存確認を保つ。単位版では snapshot に必要な単位も準備される。
4. **既存の Overlay に任せる**　`MaterializeAllowingAbsentSources` が表す欠け、手元と記録の差分、`suppliedSceneKeys` を用いる。`NotRequired / UnbuildableOnly / BuildRequired` は上書き Build の状態。承認対象の既存照合を維持し、必要な時だけ `ContentOverlayReuse` が base、root、閉包 hash、Unity 版等で再利用を判定。記録なしの旧版でも #284 の一覧と fallback の分類を尊重する。上書き 0 回は Bake 不要の証拠にはならない。
5. **別に説明**　診断には対象、比較先、使う結果、古い・不明な範囲、次の操作を出す。入口で計画した供給と実際にロードされた供給は区別する。Play 記録が観測していないことを成功扱いしない。起動のたびに全プロジェクトを走査せず、診断の明示実行と選択済み対象の確認から始める。

**具体例**　`Spring_Lighting_4_2` を Dirty のまま開いている。複製に新しい Point の値があっても隣の床には base の光が残り得る。出すべき表示は「入力は手元の複製、照明データは版 R。未保存差分の影響は未確認。照明確認には保存して対象を再点検」。保存後の時間だけで判定を変えない。変更内容を証明できないまま「隣も更新済み」と表示しない。台詞だけなら base を選び直して続けられる。異なる生成版の資産を合わせると参照やロードが壊れ得る場合は、対象全体を検証済みの base に戻す選択を明示し、戻せない場合はその経路を拒む。黙ってローカル編集を捨てない。

### 10.2 必須の生成物に対する提案方針

既存機能への変更は未実施。対象は採用時に各 Game が用途ごとに明示した工程だけ。未採用のゲームには新しい入口条件を課さない。下表の確認用プレビューは製品向けの証明に流用しない。

| 状態 | Editor Play | 開発用 Build | 製品用 Build / 公開 |
|---|---|---|---|
| 対象の版に一致、検査済み | 既存の経路で Play | そのまま Build | 出力版と検査記録を固定して進む |
| Missing、取得先あり | 既存の取得で base を補える場合は利用。手元で作る分は別途回収 | 該当する採用済み制作物を先に回収。Build 済み版を使うだけなら install | 固定した正規の組を取得・再検査できた時だけ進む |
| Missing、回収不能または破損 | 破損版を使わない。安全な別経路を明示選択できなければ停止 | 必須なら停止。工程固有の代替を宣言した別目的に限り続行 | 停止。再取得か明示した再生成 |
| Stale | 構造的に安全かつ目的外の見た目なら明示的な旧版 preview を許す案。変更の検収は不可 | 既定停止。承認した preview 用途だけ理由つきで許可し、正規 head へ出さない | 停止。対象だけ再生成し再選択 |
| Unknown | 検証済み base を版指定で見ることは可能。手元の変更を含む結果は保証外と表示 | 根拠を回収。足りない場合は Stale と同じ制約 | 停止。根拠を回収するか確定入力で作り直す |
| 未取得の原本だけが無い | 対象の base が利用可能なら Play 可 | その原本が不要な既存結果・別の root だけ使える | 権威ある対応記録と必要な Build 入力一式があれば原本の再取得は要求しない |

台詞の確認での古い影と、通行不可の壁を通り抜ける古い経路を同じ扱いにしない。品質低下を許せるか、参照と挙動が安全かは Game の用途別判断。高コストな Bake はどの欄でも自動で始めない。

### 10.3 Build への差込み点

- **準備前**　既存設定から必要な組と期待する出力を解決する。必須の生成物が完全に消えた時に、選択後の参照検索だけでは見逃すため。目的外の欠けは Bake 側の理由で止めない。ただし現行の厳格な materialize は別途失敗し得る。
- **選択後**　bootstrap 合成後の最終 plan・snapshot・目的に対して consumer root とその依存、明示した必須出力を突合する。`spring-planner-whitebox` のように一部の職種が無くても Season Lighting が選ばれ得る。名前から一括で対象外にしない。生成物の採用でファイルが変わったら古い plan は捨て、refresh と materialize からやり直す。
- **Build と公開の間**　既存の preflight と Build 前後 hash を残し、記録対象と使われた出力の一致を再検査。発行候補と採用記録の対応が確定するまで公開先の head を進めない。`ContentUnitRelease.Run` は Build → publish → head を連続実行するため、戻った後の検査だけでは遅い。初期は隔離した非公開出力で検証する。将来の製品 gate は事前に不変な入力を用意し、必要なら既存公開処理の head 更新前の境界で検査できることを別途実証する。
- **出口の網羅**　menu、batch、Verify Play、Player の組立、単位版、Overlay で対象と用途が違う。入口一つに検査を足して全経路が保護されたとは言わない。単位版の発行と一括版の publish をテストするまで製品保証にしない。

新しい結果だけ再生成しても、現行の目的 Build が同じ細かさで再発行する保証は無い。取得の下限は既存の単位、実行時利用の下限は実際に参照・ロードする形で決まる。単位配信をさらに細かくする要否は別の計測結果から判断する。

## 第11章　実行と副作用、別 PC への委譲

### 11.1 書込みの形ごとに守る境界

| 処理 | 生成中の境界 | 失敗・取消後 |
|---|---|---|
| 独立した新規 Asset | 試行固有の場所へ出し、全ファイルと参照を検証。Unity の GUID と配置先を固定する必要があれば同一相対 path の隔離 checkout で作る | 採用済み版に触れない。今回の所有が明確なものだけ回収対象 |
| 既存 Asset の更新 | 既存 GUID、参照元、変更を許す項目を固定。別コピーで更新し、同名の新規 asset に置き換えない | 元をそのまま使用。直接上書きしかできないツールを担当者の作業環境で自動実行しない |
| 複数 Scene・関連資産 | 専用 checkout と専用 Editor、対象版・project・Scene 順・active・hook・生成先を確認。変更前と後の一覧で想定外の追加・削除・変更を検出 | 途中結果を隔離。最後の採用版を維持。差分の一部だけ適用せず、競合は新しい入力からやり直す |
| 外部 DCC | 版を固定した実行ファイル・plugin・相対参照・作業ディレクトリ、明示出力先、期限、終了コード、ログ、成果物と再 import 結果を検査 | 途中の export は不採用。終了コード 0 でも出力欠損は失敗。外部処理が編集原本に書き戻すなら原本コピーも隔離 |

**手順案**　対象を解決 → 入力と書込み先を固定 → 隔離して既存処理を実行 → 実際の差分・再読込・意味を検査 → 適用先の版を再照合 → 出力組をレビュー・採用 → Content の検査。完了した生成、採用、配布を別の出来事として残す。どこかで失敗すれば次段へ進めない。

- **人の編集**　未保存 Scene・asset・Prefab Stage から勝手に採用版を作らない。保存を利用者が決め、保存済み revision または内容を固定した差分一式を使う。成功した計算の後に担当者が Scene を変えていたら差分を適用しない。自動 stash、reset、全保存、YAML の手直し、Library の一括削除はしない。
- **並行**　初期は 1 checkout に書き手 1、1 Editor で高コスト実行 1。異なる checkout でも同じ出力 GUID・path・既存 Scene を書く結果は一緒に採用しない。採用時に元の入力版と出力の事前値を比較し、版管理の競合を解消するまで保留する。読み取りの共有は可。Unity の全域状態や同じ書込み先を使う Lighting と APV を並列化しない。
- **入力の変化**　外部入力も固定コピーにする。開始と終了の hash 比較だけでは途中で変わって元に戻った操作を検出できない。固定できない読み手の結果は承認対象を限定する。収集中に変更された入力、途中 import、compile や reload で途切れた実行の結果は未確定。
- **中断**　試行 ID と log を残し、成功の印を先に置かない。再起動時は途中結果を再検証できるまで採用しない。Unity の一括 rollback を仮定しない。Scene への反映途中に止まった場合は最後の採用版から別の clean checkout を用意して比較し、人の編集を保全する。直接操作していた既存 Editor の正常復帰は保証しない。
- **同じ意味**　UI・batch・CI は同じ対象解決、入力、処理版、結果検査、理由を使う。対話は作業の保存と採用判断に限定。無人時に選択が不足したら拒否し、既定で別範囲を焼かない。

### 11.2 将来の別 PC・CI

1. 依頼者は確定した source revision ＋必要な差分、LFS 実体、Packages lock、ProjectSettings、ツールと上流出力の版、入力一覧と期待 digest、許す書込みを渡す。部分 checkout のローカルに無い元データは、権限のある生成側が版管理元から取得。依頼者の手元をネットワーク越しに直接編集しない。
2. CI は使い捨て環境で入力・Unity patch・target・graphics・DCC license 等を確認。異なる環境の再利用は同等性を検証済みの範囲に限定。同じ入口から実行し、生成物組、変更一覧、対応記録、検証結果を返す。再試行は別 ID。結果が遅れて届いたら要求元の版と突合する。
3. **制作用** は今ある VCS / LFS でレビューできる候補差分を返すのが第一候補。未信頼の実行ファイルを含めず、受取側で事前値、hash、配置、Unity での参照を再検査する。**実行用だけ**なら生成側で既存 Content Build、信頼する版の digest を渡して既存の取得・install を使う。
4. [ContentContract.psm1](../../tools/Artifacts/ContentContract.psm1) は規定の revision 形式と `transport.json + content/`、[ContentTransfer.psm1](../../tools/Artifacts/ContentTransfer.psm1) は転送と照合を担当。合う一括版は既存 Content 保存を使える。`.u.` を含む単位 identity と `revision.json` 一式を同じ保存口がそのまま受けるとは扱わない。単位版は既存の **Content Origin** を使う。Evidence は診断の引渡しに限り、別 host の権限・取得可能性は別途確認する。
5. 委譲の条件は、実計測した待ち時間の削減が checkout・転送・再検証の時間と環境維持費を上回り、必要な品質を保てること。初期のジョブキュー、新しい転送方式、専用サーバーは不要。


## 第12章　影響範囲、テストで分かること

**今回の変更はこの調査文書だけ。** 下表は将来の候補であり、既存の型を列挙したことは改修を意味しない。パスの起点は `unity/Assets/`。Framework は `OneStarMaker/Scripts/` 以下。

| Assembly / 場所 | 観測だけの最小案 | 必要性を確認した後 |
|---|---|---|
| `SampleGame.DependOnAll.Editor`、[WorldAuthoring](../../unity/Assets/SampleGame/DependOnAll/Editor/WorldAuthoring) | Game の明示した入力組、診断、差分確認をここに閉じる。WorldWorkspaceSelection / SceneOpener は 1 Cell 制作用のまま。再利用するなら Resolve だけを検討 | 生成の操作が必要なら専用入口を追加。別ゲームではそのゲームの Editor が同じ責任を持つ |
| 同 Assembly、[Build](../../unity/Assets/SampleGame/DependOnAll/Editor/Build) | SampleGameBuildPurposes、SampleGameContentBuild の選択と OverlayPorts、SampleGameUnitLayout を参照。通常入口の呼出し順は変えない | BuildUnchecked の組立後、SampleGameContentBatch、SampleGameUnitReleaseBatch の Prepare 後、Player・Verify の経路を点検。PlayEntryTransaction / PlayEntryOverlay への接続は S5 の所有境界が決まってから |
| `OneStarMaker.Editor`、[SceneGraph](../../unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph)・[PlaySnapshot](../../unity/Assets/OneStarMaker/Scripts/Editor/PlaySnapshot) | SceneResourceGenerator、SceneVolumeSaveHook、SceneVolumeRecalculator、SceneSnapshotWriter、PlaySnapshotSession の副作用を検査 | 既存の契約に足りない箇所が見つかった場合だけ個別に検討。Bake 用の親子辺や Runtime フラグは増やさない |
| `OneStarMaker.Build.Selection` と `OneStarMaker.Build.Materialization` | Selection/Results/BuildPlan.cs、Selection/Units/BuildUnitPlanner.cs、Materialization/BuildMaterializationSnapshot.cs と AssetDependencySnapshotBuilder.cs の出力を利用 | Unity 非依存の Selection に UnityEditor 依存を持ち込まない。部分環境の欠けと完全な Build の issue の区別を維持 |
| `OneStarMaker.Build.Content`、[Editor/Build/Content](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content) | BuildContentReport.cs の BuildContentRequest、BuildContentProjection、ContentSourceClosureRecord、ContentOverlayPlanner、ContentOverlayReuse の既存情報を照合 | 複数ゲームで共通化が成立した時だけ BuildContentCoordinator、BuildContentUnits、ContentTransportPublisher、ContentUnitRelease の公開前検査を検討する。既存の結果 DTO に設定全体を追加しない |
| `OneStarMaker.Runtime`、`SampleGame.InGame`、`tools/Artifacts` | ContentDirectorySession、ContentRevisionIndex、ContentInstaller、ContentUnitAcquisition、ContentResolver、SeasonLightingScene と保存・取得ツールは変更 0 | 制作データを Runtime に渡さず、Storage と配信の新形式も先行導入しない |

Game → Framework の既存の向きと `DependOnAll` の配線を守る。新 asmdef、既存 asmdef の参照追加、internal 開放、public な Baker 基底型を実証の前提にしない。仮に処理を共通化する場合も、アルゴリズムとその入力の意味、品質判断は Game / Unity、一般的な照合と Build に対する結果の扱いだけが Framework 候補。操作中の状態は Editor の当該試行の寿命で閉じる。

### 読んだテストと残る差

- [WorldWorkspaceSelectionTests](../../unity/Assets/SampleGame/Tests/Editor/WorldAuthoring/WorldWorkspaceSelectionTests.cs) の `BuildOpenPlan_UsesFrozenOrderAndExactVariant`、[CellLightingSceneTests](../../unity/Assets/SampleGame/Tests/Editor/WorldAuthoring/CellLightingSceneTests.cs) の `RepresentativeCellLightingScenes_HaveNoDirectional_AndAtLeastOnePoint`、WorldCompanionRecoveryTests は選択・光源構造・作成時の回復を扱う。Point の色や Bake の鮮度を証明しない。
- [SceneVolumeMathTests](../../unity/Assets/OneStarMaker/Tests/Editor/SceneGraph/SceneVolumeMathTests.cs) の候補を含める規則、[RenderEnvironmentLeaseTests](../../unity/Assets/OneStarMaker/Tests/Rendering/Environments/RenderEnvironmentLeaseTests.cs) の owner・baseline 復帰、SeasonLightingPresetTableTests は実行時の契約に関わる。lightmap の割当・目視・unload は別。
- [Build テスト群](../../unity/Assets/OneStarMaker/Tests/Editor/Build) では BuildContentProjectionTests が選択・閉包・失敗、MaterializeAllowingAbsentSourcesTests が欠け、ContentOverlayPlannerTests の `Detect_MissingAssetDoesNotHideOtherEdits_AndIsNotAnEdit` が欠けと編集の区別、ContentOverlayBuildAndReuseTests が作り直せない組の照合を扱う。Units 以下では BuildUnitPlannerTests、ContentUnitOverlayPlannerTests、ContentUnitReleaseTests が兄弟参照拒否・共通資産の広がり・公開順を扱う。
- [SampleGameUnitLayoutTests](../../unity/Assets/SampleGame/Tests/Editor/Build/SampleGameUnitLayoutTests.cs) と [PlayEntryOverlayTests](../../unity/Assets/SampleGame/Tests/Editor/Build/PlayEntryOverlayTests.cs) は単位の割当と reuse / build の回数、[SceneSnapshotWriterTests](../../unity/Assets/OneStarMaker/Tests/Editor/PlaySnapshot/SceneSnapshotWriterTests.cs) は Dirty な複製と原本保持、[ContentUnitRecordCopyTests](../../unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentUnitRecordCopyTests.cs) は metadata と content を区別。[Storage の取得テスト](../../tools/Artifacts/tests/Content.Fetch.Tests.ps1) は期待 hash と取得先の照合を含む。どれも「今の制作入力で生成した」証明にはならない。

上記はコード調査。テスト成功の新しい報告ではない。[§24 の既存判断](../../unity/Assets/Docs/Architecture/24-rendering-system.md)では境界に明白な明暗差なしという人間の観察がある一方、独立証拠に不足がある。今回は再判定しない。


## 第13章　次に何を確かめ、どこで止めるか

### 13.1 開発順序の比較

| 順序 | 依存と初期費用 | 手戻り・選ぶ条件 |
|---|---|---|
| 個別の消費者から進む | 個別ツールだけで着手可。低い。使われる設定と書込みを先に観察できる | 後から履歴が足りず旧版が Unknown になる。今から入力・出力と採用根拠を保存すれば軽減できる。単一工程や目的がまだ動く時に向く |
| 最小基盤を先に進める | 版との対応、照合、出力の保護範囲を先に共有。複数チームが同時に別ツールを作る場合は重複を減らせる | 登録・形式・互換・移行の費用を先に負う。in-place の Lighting、外部 export、APV を誤って同型に扱うと後の変更が大きい。独立した 2 例が同じ問いに困り、同じ情報が必要な時だけ選ぶ |
| **上位設計を先行し、個別の実証を順に行う** | **推奨**。今は調査だけを行う。次は読み取りの実証 1 件。具体的な消費者がない期間は保留 | 既存の不足を数値化できた時だけ実行支援を足す。別のゲームや非 Scene の工程が先に成立しても同じ比較で進める |

**現在の価値**　照明・Navigation・DCC 等を複数人で作る OSM 利用者には、変更の影響と取得済み版の説明を先に設計する価値が高い。とくに元ファイルが一部しか無く、制作と配布の担当が異なる時に効く。SampleGame が小さいことは反証にならない。一方、実際の再作業時間、同じミスの頻度、誤検出、人の品質確認費は未測定。いま共通実行器に投資するより、見落とした時の損失と照合費を測る方が判断材料になる。

### 13.2 最小実証の候補　再生成せず、変更の説明ができるか

**問い**　既存の Content の記録と、個別の処理が宣言する最小限の追加情報から、判定不能を隠さず、再作業の候補を配信用の依存関係だけで判断するより正確に示せるか。

- 入力は版を固定した成功記録のある小さな例、証拠が無い既存の代表 Lighting、同じ構造を持たない §2 の駅または衣装の例。後者の合成データは誤った一般化を検出する反例にだけ使う。既存の Lighting へ過去の生成証明を創作しない。
- 期待値は担当者が先に列挙した入力・書込み先・影響の表から作る。テストする逆引き自身から期待集合を作らない。機械判定は使い捨ての fixture 上で変化させ、制作 Scene は変更しない。将来の実証の候補で、今回は実施していない。
- **成果物** は単独の読み取りレポート 1 件。各行は対象の作業、影響する差分、必要な出力、比較した版、分かる範囲、次の操作。全宣言の件数、検査したファイル数と bytes、所要時間、旧経路での誤判断件数、追加記入項目数も取る。GUI・自動生成・通常 Play への介入は不要。

| 用意するケース | 合格条件案 |
|---|---|
| 正常、採用直後に再点検、無関係な変更 | 対象 0。自分が保存した参照だけで再度 Stale にしない。試行による原本・旧出力・pin の変更 0 |
| LocalFill の変更、共有材質の変更 | 対象の同時生成は 1 組。7 root、112 root は既存例での配信上の候補として別に報告。処理回数と混ぜない |
| 旧入力を除外、新入力を追加、同 GUID の移動、同名別 GUID、設定・処理版・上流の更新 | 個別に事前指定した対象を漏らさない。移動の意味が判断不能なら理由を返す。駅の階段だけの変更では台車を巻き込まない |
| source が無いが base は健全、旧記録なし、ローカルで一部だけ変更 | base とローカルを別表示。未取得だけで古いとせず、記録不明を Current にしない。裏付けのない再利用 0 |
| 出力 1 件欠落、LFS pointer のみ、.meta 違い、画像の破損、参照違い | 不完全な組を採用可にしない。回収可能な場合は再取得が先 |
| 手動と無人、結果が逆順に届く、対象が循環 | 同一入力で同一判断。期限切れ候補を採用せず、循環は理由つきで止める。Play・Build・Bake の新規実行 0 |

**進める最低条件**　上の具体例で誤った Current、影響の見逃し、意図しない書込みを各 0 にする。確定できる変更まで全部 Unknown に逃がさない。さらに既存の逆引きだけでは判断できなかった一例で、次に取る行動が実際に絞れること。**撤退**　既存情報だけで同じ答えなら追加記録をやめる。個別の宣言に同じ情報を二重入力する、または信頼できる版との対応を得られないなら共通化を止め、個別の作業チェックに戻す。広すぎる候補は原因を測ってから個別に細分化する。

### 13.3 実証後の順序案

1. **個別の実機試行**　明確な利用者がいる工程を選ぶ。Lighting なら graphics 有効の隔離 checkout で 7 Scene の現状・active・開く順を記録し、正常、再試行、余分な 1 Scene、設定欠け、取消、入力競合、保存 hook を別ケースで確認。Scene と出力の差分、再読込後の割当、固定視点の境界、片側 unload / reload と季節 lease を別々に見る。旧版を壊す、参照が混ざる、取消後に誤採用するなら書込み支援は中止。画像の bit 一致を既定にしない。
2. **部分環境と Build の実証**　完全な側で一致版と不一致版を分け、別 checkout で一括 / 単位、Built / 複製 / Overlay を比較。明示的に編集した 1 Scene だけが届く場合の見た目と由来、非表示の兄弟・単位・共有 asset の欠け、未知記録、余分な取得量、起動時間、誤った公開 0、通常押下で Bake 0 を検査。Content が安全に混在できない場合は一つの版での利用に限定する。
3. **独立した第二の用途**　例えばチームの DCC export と経路生成。互いの用語、Scene、空間座標、GPU、Unity process を必要条件にしなくても同じ判断が残るか調べる。二つの実運用で重複した照合だけを Framework 候補へ。必要が無ければ Game 側で完了する。HLOD や BRG の完成を待つ必要は無い。
4. **実行支援と委譲**　人手の選択ミス、計算待ち、引渡し費用を測り、個別ツールで不足する時だけ案 C を再検討する。別 PC の運用は §11.2 の条件を満たしてから。S5、HLOD、Storage の順序や受け入れ条件は変えない。

## 第14章　保留、対象外、owner 判断

**今は作らない。** 独自の Import Pipeline と大規模 cache は Unity と重複する。AssetDatabase の常駐監視、汎用グラフ DB、分散ジョブ、独自の転送・配信は規模と必要性が未証明。全制作物の bit 決定性、Unity 全体の rollback、一律の Play 禁止、毎回の自動 Bake は保証費が過大。Runtime の BakeDefinition、SceneGraph の付加辺、Cell の名前規則、HLOD 専用 schema は別の問題を結びつける。形式移行や既存資産の一括再生成も行わない。

**技術的な未確認事項** は、6.6.9f1 での再 Bake による実際の出力差と保存先、active / 開く順・RenderSettings の影響、Scene 参照と LDA の整合、hook が触るファイル、取消時の残り、単位別の重複とロード時の画像・Probe メモリ、部分環境での混在、外部ツールの依存漏れ、広域走査費、異環境で許せる差。これらは上の実証で答える。UnityCsReference は managed 部、既存 manifest はその時点の記録であり、native 内部や現在の再現性は示さない。

**owner の判断が必要になる時点**　今回の調査を閉じるための裁定はない。実装の検討に進む時だけ、次の価値判断を分けて扱う。

| いつ | 判断と推奨 | 選択で変わるもの |
|---|---|---|
| 個別実証に予算を付ける時 | 最初に守る利用者と誤りを選ぶ。推奨は複数担当間で古い結果を使う事故の低減 | 待ち時間短縮が最優先なら CI 委譲の計測を先にする。既存 program の優先順位変更には別の決定が必要 |
| 旧結果での preview を製品機能にする時 | 構造的に安全で確認目的外の見た目だけ明示許可を推奨。経路や製品の必須結果は停止 | 厳格に統一すれば不一致の見逃しは減るが、台詞等の無関係な作業も止まる |
| 採用版の品質を定める時 | 生成ごとに必須の見た目・挙動・再現性、判定者、許容費用を選ぶ | 自動検査だけで済む範囲と、画像やプレイの人間の判断を残す範囲が変わる |

**停止点**　A0 まで。次の候補は §13.2 の判断が役に立つかの検証。実装キューへの投入、A3、承認依頼、既存 program の改訂は行っていない。
