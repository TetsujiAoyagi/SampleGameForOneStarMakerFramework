# Streaming — 現状仕様

> ステータス: **今動いている実装の正本**（本文更新 2026-12-14。測定記録の対象日は§6）。到着点ではない。
> 到着契約: [§34 OnDemand の空間政策](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md)
> 対照: [STREAMING_CURRENT_VS_IDEAL.md](STREAMING_CURRENT_VS_IDEAL.md)
> 設計記録・チケット履歴: [§21](../../unity/Assets/Docs/Architecture/21-scene-streaming.md)
> UpdateSystem の [UPDATER_CURRENT_SPEC.md](../updater/UPDATER_CURRENT_SPEC.md) に相当する。

本書は格子キーの一般化先ではない。S-3（矩形集合化）、移行 M-1〜M-4、S-4b（四季 World 生成）後の**現況**である。**実装指示ではない。**

---

## 1. 一文

**desired set は、候補（identity ＋ 体積）を注視点との XZ 点距離で切る。**

```
StreamingCandidateSet（identity ＋ Bounds）→ 体積の中心 → 注視点との XZ 点距離
```

`WorldStreamingController` は identity を組み立てない。格子座標も格子定数も読まない。体積は `SceneResource` のデータであり、Editor が `.unity` の Renderer から自動計算して焼く（§34 §5）。

R-3 は候補フラグで検出する。セル型は SampleGame にあり、FW の公開面に格子文法の型は残っていない。名前文法が残る箇所は §4 に限定する。

---

## 2. 実装値（S-4b 後）

| 項目 | 値 | 所在 |
|---|---|---|
| 本番レイアウト | 四季それぞれ 9×6、54 Cell。active Season の直下にある `StreamByDistance` 子だけを候補にする | `SeasonCandidateSelection` / `WorldCellCatalog` |
| 格子定数 | `Origin = (0,0,0)` / `CellSize = 250` / `CellHeight = 96`。**制作座標・スポーン・HUD 用。距離政策は読まない** | `WorldCellCatalog` |
| 体積 | `SceneResource._volume`（ワールド AABB）。`.unity` の全 Renderer の合併 ＋ 候補でない子の合併 | `SceneResource` |
| 体積の収集範囲 | `SceneVolumeSceneReader` は全 `Renderer` を `includeInactive: true` で拾う。Particle / Trail / 無効デバッグメッシュを足して保存すると中心が跳ね得る。Collider のみは寄与しない。VFX等で収集範囲を変える場合は別途設計・検証する。除外規約を実装済みとしない。配置済み VFX（Cell VFX・Season Atmosphere）は除外規約なしで体積を変えない: 保存時の `VFXRenderer` は無効と読め bounds の寸法が 0 なので収集から落ちる。Cell VFX の描画 bounds（Manual・Local）は親 Cell の体積の内側に収める（Architecture §24 §16.6） | 同上 |
| 候補フラグ | `SceneResource._streamByDistance`。Cell は true、Environment は false。幾何からは導出しない | 同上 |
| 体積の焼き直し | シーン保存フック ＋ メニュー `OneStarMaker/Scene Volume/Recalculate All`。**書くのは体積だけ**でフラグには触らない | `SceneVolumeRecalculator` |
| 半径 | `LoadRadius = 375` / `UnloadRadius = 550` / `MaxInFlight = 2` | 同上 |
| Tick | 0.2s（5Hz 相当） | 同上 |
| スポーン | `Spring_Cell_0_4` 中心上空（高さ 28） | `WorldCellCatalog.SpawnPosition` |
| 飛行速度 | `FlyController._moveSpeed = 42` m/s（ブースト 2.4 倍で約 100 m/s） | `FlyController.cs` |
| 制作 policy | S-4b 生成物は全216 Cellが `Generated`。一回限りの生成器と policy コードは生成後に撤去済み | git 履歴 / 生成物 |
| セル実体 | 四季×54。各 Cell は Full と Whitebox payload、Environment 子を持つ | `SampleGame/.../InGameSession/Seasons/` |
| Variant / representation | 全 Cell のソースは空文字と `Whitebox` payload。通常 Content buildでは Full / Whiteboxを選択し、directory起動中は表現を固定する | SceneResource payloads / `SampleGameBuildPurposes` の宣言 / `content:representation`（旧profileは互換用） |
| S-4b の登録記録 | 生成時の652 Sceneは Scene/Resource/Graph/Map/Addressables の集合整合を検査した。現在の総Scene数や通常build backendを示す値ではない | S-4b生成・撤去記録 / `AddressableAssetsData/` |
| S-4 の職種 Scene | S-4c〜S-4d で必要な Cell・季節だけに 6 件を足し、Scene 実体は 658 件: Cell Lighting `Spring_Lighting_4_2`・`Spring_Lighting_5_2`、VFX `Spring_AtmosphereVFX`・`Spring_VFX_4_2`、Events `Spring_Events_4_2`、major Event `Spring_Event_MultiCellProof`。どれも `StreamByDistance` でなく距離の候補に入らない（分類は Architecture §05 §5.13） | `Seasons/` 配下の `.unity` |
| シーン木 | `InGameSession → Season_* → *_Lighting / *_Cell_{x}_{y} → *_Environment_{x}_{y}` | SeasonはOnDemand、LightingはNecessaryAlways |

グリッド寸法の正本は `WorldCellCatalog` の const。旧 `WorldGridDefinition.asset` は生成器とともに撤去済みである。寸法変更は生成済みアセット全体に波及するため、新しい設計スライスで扱う。

---

## 3. ランタイム経路

| 型 | アセンブリ | 役割 |
|---|---|---|
| `StreamingCandidate` | FW Runtime | identity ＋ `Bounds` の値型。空 identity / 空体積は例外 |
| `StreamingCandidateSet` | FW Runtime | 候補列。**差し替えるときは丸ごと作り直す側。** 空集合と identity 重複は例外。防御的コピー |
| `StreamingPolicySettings` | FW Runtime | 生成後は不変。生成時に両半径が有限で `0 < loadRadius < unloadRadius`、かつ `maxInFlight > 0` であることを検証する。不正値は `ArgumentOutOfRangeException` で拒否する |
| `WorldStreamingController` | FW Runtime | 毎 Tick 候補列を走査し、体積中心と注視点の距離で切る。desired / retain / ヒステリシス / in-flight / 距離順 priority。current は持たず `IsLoaded` で再照合（G-6）。**格子も名前文法も知らない**。`Candidates` 差し替え口は無い（集合は丸ごと作り直す。in-flightを保持する新しい交換口は未採用。現行Season切替はdriverと集合を作り直す） |
| `ISceneStreamingBackend` | FW Runtime | `RequestAdd` / `RequestRemove` / `IsLoaded`。本実装の `SceneDirectorStreamingBackend` は `IScenes` の上で動き、親の個体を持てばその親の下のセルだけを出し・外し・読む（Architecture §21 §8） |
| `ISceneVolumeQuery` | FW Runtime | `TryGetSceneVolume(identity, out Bounds)`。**未ロード**候補の体積を引く口。`ISceneQuery`（ロード済み専用）とは別。未登録 / フラグ off / 空体積を 1 つの `false` に畳む。失敗理由 enum は **開かない**（R-3 は query を使わない） |
| `SceneResource` | FW Runtime | `_volume` / `_streamByDistance` を持つ。体積が空 = 空間に属さない（Title / Pause / Tunnel） |
| `SceneVolumeMath` / `SceneVolumeRecalculator` / `SceneVolumeSceneReader` / `SceneVolumeSaveHook` | FW Editor | 合併規則（純関数）／体積の走査と書き込み／`.unity` 読み取り／保存フック。候補フラグは読むだけ |
| `CellIdentity` | SampleGame Runtime | `Cell_{x}_{y}` の判定・解析・整形。SampleGame の制作座標処理に残る。**距離経路と R-3、Cell / 職種の SceneBase 結線からは外れた** |
| `CellGridConfig` / `CellScene` | SampleGame Runtime | 原点・セルサイズ・高さ。`CellScene` は `StreamByDistance == true` を要求し、identity を parse しない。`ComputeBounds` はテストのみ（本番経路からは呼ばれない） |
| `WorldCellCatalog` | SampleGame | 9×6 制作座標・membership・`(0,4)` スポーン。runtime identity の正本ではない。`CreateGridConfig` は距離経路から外れて参照 0（意図的に残す） |
| `SeasonCandidateSelection` | SampleGame | active Season 直下の `StreamByDistance` 子と `ISceneVolumeQuery` から候補集合を作る純関数 |
| `SessionSeasonController` | SampleGame | Season枝を直列化し、枝ごとの発行元（距離・companion・major Event のドライバと距離の backend）と WorldReady を Session 寿命で所有する。季節・源流は親の個体を指す `AddChild` で出し、切替は発行元を止めてから季節の個体の `Remove` を 1 回 await した後に次の Season を Add する。発行済みの要求の台帳と終端の追跡は持たない。入口は Director の閉鎖 → Session の停止 → 旧枝の終了処理中 → 同名判定の順に見る |
| `SessionWorldStreamingDriver` | SampleGame | 渡された active Season の候補集合で WSC を駆動する。identity は組み立てない |
| `SessionCellCompanionLoadDriver` | SampleGame | resident Cell の `Children` だけを列挙し、起動時 companion set に入る職種 child を、その Cell の個体を親に `AddChild` で出す。季節の個体と resident の出所は枝の生成の時に固定する。距離政策とは別口 |

S-3 が変えたのは走査範囲だけだった。M-1 が距離政策のキーを変え、M-2 が生成器のキー、M-3 が R-3 の検出、M-4 が型の所有境界を着地させた。`Vector2Int` 列と `CellGridConfig` は政策層から消え、Controller は identity を組み立てない。

`TryGetCoordinate` は Origin / CellSize で floor したあと集合 membership。AABB 内でも空隙なら false。本番は矩形 1 個なので空隙は無い。複数矩形の挙動はテストフィクスチャだけ。

---

## 4. 名前文法が空間になっている箇所

**距離経路からは消えた（M-1）。残っているのはその外だけである。**

| 箇所 | 何をしているか | 片付ける先 |
|---|---|---|
| なし | 距離経路は active Season の子 identity と保存済み体積を使う | 名前文法から分離済み |

`GameSceneFactory` と `CellScene` の結線は `StreamByDistance` / `Parent` に移した。旧 bulk generator、`LegacyWorldAuthoringNames`、無修飾 World identity は削除済み。

Editor の体積再計算（`SceneVolumeRecalculator`）は名前文法を使わない。親子は `SceneResource.Parent` / `Children`、シーンの所在は payload の GUID で引く。

R-3 は `SceneResource.StreamByDistance` で判定する。同一座標の異なる identity は独立に扱う。

---

## 5. 生成物と制作契約

S-4b の 216 Cell と関連 SceneResource は一回限りの生成で確定したアセットである。生成器、`CellPopulationPlan`、`CellAuthoringPolicy`、`WorldGridDefinition`、再実行メニューは最終 HEAD から撤去済みで、通常の制作経路として復活させない。

- Cell / Environment シーン、SceneResource、親子 Graph、SceneMap、Addressables 登録を一つの整合集合として扱う
- `_volume` と `_streamByDistance` は空間政策のデータであり、制作状態を表す `Generated` / `HandAuthored` フラグを `SceneResource` に追加しない
- 将来、格子の再生成や一括置換が必要になった場合は、新しい設計スライスで対象集合、手編集保護、検査、撤去までを定義する
- S-4b の生成時・撤去時の生出力は `artifacts/s-4b-p2/` と `artifacts/s-4b-p3/` に残す

通常の Content Directory build、DIST install、Play / Playerの手順は [§18](../../unity/Assets/Docs/Architecture/18-asset-description.md) / [§20](../../unity/Assets/Docs/Architecture/20-variant-checkout-workflow.md) を参照する。

§20 の旧 Variant 機構（`VariantFilteringBuildScript` / whitelist / Hybrid Play / `LegacyRemoteCatalogProbe.TryLoadAsync` / `RemoteCatalogRuntimeBridge`）は通常経路から切断済み。ファイルは残るがメニュー/CLI は案内のみ。Editor側の在庫は `unity/Assets/OneStarMaker/Scripts/Editor/Build/Variants/`。Runtime側は Bootstrap / AssetManagement に残る。

---

## 6. テストと計測

- テストは全て EditMode。WSC / MultiFocus / 統合、起動時 Season、職種 companion、World Workspace の transaction/recovery を検証する
- **過去の実行記録（S-4b、2026-09-12）:** 全件 **679 / 679 passed・failed 0**、Streaming 絞り込み 122 / 122。現在HEADの件数・今回の再実行結果ではない
- **政策の構造の guard と Tick の費用の測定（S-9-2、PR #239、2026-12-13）:** `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/` の `S92_*` が既定の suite にある。中身は、Add の発行順と保留、照会数が候補数以下であること、収束と 50 Tick の窓、短い往復、重なる Focus、排出、遠方の resident、境界と同距離、長い列、数値域、代表 3 列の ID 別の記録である。正式測定の `S92_AC5_6_Measurement` は `[Explicit]` で、`run-tests.ps1 -Filter 'S92_AC5_6_Measurement(?!Smoke)'` で選んだ時だけ走る。6 条件（scale54・scale1000・scale10000・focus2・dense・move）× 5 反復 × 160 Tick の同期 `controller.Tick` の時間と `IsLoaded` の照会数を、`TestContext.Out` の機械可読の行に出す。時間の値は合否にしない参考値で、Unity 6000.6.9f1 の Editor Mono（`-nographics`）では、反復の中央値が scale54 で約 34 µs、scale1000 で約 0.41 ms、scale10000 で約 3.8 ms だった。scale10000 の p99・最大には計時区間の中の GC が入る。managed byte の確保は測っていない（S-9-2-byte へ送った。0 byte とは扱わない）
- **政策の同期 Tick の managed byte（S-9-2-byte、PR #317）:** 専用の Explicit leaf S92ByteExperiment で、模型 backend を使う同期 Controller.Tick を囲み、模型の発行受付を控除する。後続配送と Tick 外の割当は窓の外にある。既知割当の対照で経路の適格性を確認してから正式測定へ進む。Unity 6000.6.9f1 の描画あり Editor Mono batch では、同一 thread の既知割当に対し counter の前後値が 0 のままで、Profiler の履歴も 120 update にわたり空だった。専用実験は完了し、正式な managed byte は全値欠測。Profiler の観測結果はこの実行の手順・環境に限る。
- **参照フライトと、Player の基準値（S-9-5・S-9-6、[PR #363](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/363)、2026-12-27）:** 決めた経路（版 `rf-1`。静止、移動、中央の横断、boost、teleport、静止、枝の撤去）を Title から 2 周する飛行を、1 台の PC（Unity 6000.6.9f1、`spring-full`）で流した。区間ごとの値・揺れ・9 問の答えは、commit `1a468db5d0217ccfe1fcc6e0267226d289f450cd` に残る計画の記録の §7 に在る。
  - **寿命の契約:** Editor と Player の飛行 24 本の全部で、載るべきセルが載り、届かないセルの要求は 0、同じ identity の native の重なりは 0 だった。Verbose の飛行では、閉じるべき個体が全部閉じ、静止の終わりに retain の外の resident は 0 だった。
  - **Player の基準値（遊べる Player の build、ロードの幅 1、Summary、6 本）:** 1 run（約 244 秒）に content の Scene のロードが 204 件。所要の中央値 1.43 ms、p95 4.29 ms、最大 14〜16 ms。別の identity の保持を待ったロードは 46 件で、待ちの合計は 98〜106 ms。ロード中に外された個体は 0。16.667 ms 以上の frame は 6 本を合わせて 2 回（22.0・34.1 ms）。native memory の最大は 485 MiB（470〜495）。
  - **Update の活性化の gate:** `cross`・`boost` で中央値約 1.9 ms、最大 15 ms 以下。InGame を閉じる区間では毎回約 250 ms 閉じ続けた（理由は調べていない）。
  - **ロードの幅 1 と 2（測定用の build。4 組の中央値）:** 1 run のロードの所要の合計は 413.7 → 358.5 ms、待ちの合計は 101.7 → 6.5 ms、所要の最大は 13.66 → 9.89 ms。native の中央値は 1.224 → 1.379 ms で、幅 2 が遅い。最大の frame 間隔と memory の差は言えない。
  - **基準値は、寿命の判断を `SceneKernel` へ移す前の Player の値で、取り直していない。** 移した後の Player（[PR #367](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/367)）は、同じ飛行で、移す前の Player と 4 本ずつ、順を釣り合わせて比べた。1 frame の平均、窓ごとの最大の間隔の p99、一括の撤去の最大の間隔、飛行中の最大の間隔、16.667 ms 以上の frame の数の 5 つとも、先に決めた差の内だった。比べの前に流した移した後の 4 本（暖機を除く）のうち 1 本に、16.667 ms 以上の frame が 17 回出た。原因は分かっていない。ロード中に外れたセルは、移した後の飛行でも 0 件だった。
  - 値はこの PC・content・build の物で、frame の上限は無い。候補と比べる時は、同じ日に交互に取り直す。`spring-full` の外、Cell の VFX、ロード中に外す経路は、この飛行に出ていない。
- CI（GitHub Actions）は DebugStudio の `dotnet test` のみ。Unity テストはローカル `pwsh tools/run-tests.ps1`
- **距離政策の観測（S-9-4a、PR #319）**。`StreamingStats` の Summary から、政策が照会を終えた時点の候補・常駐報告・保留の集計を読める。Verbose では候補の写し、Add / Remove、受理個体と Stable の境界を DebugStudio の保存行から照合できる。集計と詳細の読み方は [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) の `StreamingStats` に定める。
- **S-9-7（完了、2026-12-28）:** 参照フライトで、実行時に提供する 9 問（L1〜L3、L4 のフレーム時間、L5、S1〜S3、S5）に、Editor と Player の両方で DebugStudio の保存記録と CLI から回答できた。同期 Tick の費用・照会数（S4）は EditMode の記録を使い、managed byte は欠測。実行時の S4、フレーム単位の確保、GPU 時間、Player の管理集合は未提供。構造は既存の自動テストで守り、時間・確保を比較する時は対象を固定して同一機の反復で揺れを確かめる。
  - Full ティアのセルは `IScenes` を使い、画面・季節と共通の寿命の判断を `SceneKernel` が持つ。ロード幅 1 は計測上の基準値。幅を上げるかは owner の判断待ち。幅 2 はロード合計を短縮したが、最大フレーム間隔とメモリの改善は確認できなかった。
  - 静穏な Tick の確保 0 byte は設計目標で、S-9-2-byte は正式値が欠測。集合の再利用などの局所改善は、既知割当を捉えられる経路で Tick の確保を測れた時に判断する。空間索引とロード済み identity の取得口は、実経路で候補走査・照会が費用を支配すると分かった時に、遠方の resident の回収を含む前後比較で判断する。S-9-7 ではこれらの実装変更を見送った。
  - [構造の判定と撤退判断](../../unity/Assets/Docs/Architecture/21-scene-streaming.md#9-テレメトリと受け入れ条件) を記録し、追加計測を行わずに S-9 を閉じた。SampleGame の予算による A-1・A-2 の判定は W-8 が持つ。ロード中のセル撤去は、どの Player フライトにも出ていない。EditMode の統合テストで確認し、Player の実経路では未確認である（上の「構造の判定」の A-5）。
  - この基準値が適用できるのは測定した PC・経路・content まで。重い payload、HLOD や表現 tier などでロードと常駐の特性が変わった段階で、同じ参照経路と記録の契約を使って比較する。

---

## 7. 維持してよい現状判断（到着点でも残る）

政策 / メカニズム分離、LoadType 3 値、ヒステリシス、`maxInFlight`、距離順 priority は**現状でも既にそうなっている**。到着点で残すものの一覧は [§34 §8](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md) が持つ。ここへ逐語で写さない。
