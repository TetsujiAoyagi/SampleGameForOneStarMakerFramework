# 21. SceneStreaming — セルストリーミング設計（現状）

> ステータス: **現状の設計記録。** コア実装、参照フライト、テレメトリの実証、S-9 の撤退判断まで完了。ロード中のセルの撤去は EditMode の統合テストで確認し、Player の実経路では未確認。SampleGame の性能予算の判定は後続。HLOD / Proxy ティアは未着手。
> 到着契約: [§34 OnDemand の空間政策](34-ondemand-spatial-policy.md)
> 実装値の正本: [STREAMING_CURRENT_SPEC.md](../../../../docs/streaming/STREAMING_CURRENT_SPEC.md)
> 対照: [STREAMING_CURRENT_VS_IDEAL.md](../../../../docs/streaming/STREAMING_CURRENT_VS_IDEAL.md)
> 前提資料: [05. シーン管理](05-scene.md) / [13. リソースシステム](13-resource-system.md)
> 関連: HLOD / Proxy ティアの詳細は将来の §22 に分離する（本書はインターフェース予約のみ）
>
> 本書が固定して残るのは政策/メカニズム分離（D-3 / D-4）、生成時の非破壊契約、受入値、チケット履歴である。格子座標をランタイムのキーにしている記述は**当時動いていた経路**であり、一般化先ではない。**距離政策のキーは identity へ、R-3 は候補フラグへ移行済み**（実装値は `STREAMING_CURRENT_SPEC.md`）。factory と `CellScene` は `StreamByDistance` / `Parent` で分類し、距離候補は active Season の子から選ぶ。一回限りの S-4b 生成器は撤去済みである。
>
> 本書の §5 の表と日付つきの完了記録に出る `AddScene` / `UnloadScene` / `SwitchScene`（とその内部の method・引数）は、記録した当時の入口の名前である。今は無く、Scene の出し入れは `IScenes`、画面の切替は `ISceneTransitions` が持つ（[§05](05-scene.md) §5.5・§5.14）。

---

## 目次

1. [目的・スコープ](#1-目的スコープ)
2. [用語定義](#2-用語定義)
3. [設計判断](#3-設計判断)
4. [アーキテクチャ](#4-アーキテクチャ)
5. [SceneDirector 堅牢化（前提作業）](#5-scenedirector-堅牢化前提作業)
6. [セル生成パイプライン](#6-セル生成パイプライン)
7. [セル制作規約](#7-セル制作規約)
8. [WorldStreamingController ポリシー仕様](#8-worldstreamingcontroller-ポリシー仕様)
9. [テレメトリと受け入れ条件](#9-テレメトリと受け入れ条件)
10. [実装チケット](#10-実装チケット)
11. [撤退ライン](#11-撤退ライン)
12. [将来拡張（§22 予約）](#12-将来拡張22-予約)

---

## 1. 目的・スコープ

ワールドをセル（グリッド分割された Unity シーン）単位で動的にロード/アンロードする **SceneStreaming** を実証する。

**実証スライスで証明すること:**

- 注視点の移動に追従してセルが自動的にロード/アンロードされ、表示セル集合が常に「あるべき集合」へ収束する
- 高速移動時、ロード中セルの撤去が正しく機能し、リークしない
- フレームスパイク・メモリが受け入れ条件（§9）内に収まる

**非スコープ:**

- HLOD / Proxy ティアの実装（§22 に分離。本書は Controller のティア構造予約のみ）
- 無限ワールド・実行時のセル動的生成（グリッドはビルド時に確定）
- セル間シームレス物理（実証スライスでは考慮しない）

---

## 2. 用語定義

| 用語 | 定義 |
|---|---|
| セル (Cell) | グリッド分割されたワールドの1区画。実体は Addressable な Unity シーン |
| 注視点 (Focus) | ストリーミングの基準点。通常はプレイヤーまたはカメラ位置 |
| リング | 注視点からの距離帯。Full（フルシーン）/ Proxy（将来: 代替表示）/ Unloaded |
| ロード半径 / アンロード半径 | セルをロード対象にする距離 / アンロード対象にする距離。**ロード半径 < アンロード半径**とし、境界振動を防ぐ（ヒステリシス） |
| あるべき集合 (Desired Set) | 現在の注視点から計算される「ロードされているべきセル」の集合 |
| Full ティア | セルをフルシーンとしてロードする距離帯。SceneDirector が担当 |
| Proxy ティア | （将来）プロキシメッシュで代替表示する距離帯。AssetManagement 直ロードが担当 |

---

## 3. 設計判断

### 3.1 決定事項

| # | 決定 | 根拠 |
|---|---|---|
| D-1 | **セルの実体は Unity シーン**。Prefab はシーンを構築する部品 | Unity Editor の作業単位はシーン。レベルデザイン・ライティング・オクルージョン等のベイクがシーン単位で完結する |
| D-2 | **Full ティアのロード機構は SceneDirector のシーンツリーに乗せる** | セル=シーンである以上、シーンのライフサイクル管理は必須であり、それは SceneDirector の責務そのもの（§3.2 参照） |
| D-3 | **ロード判断は常駐の `WorldStreamingController`（純 C#）に集約**。セル自身は判断しない | アンロード済みセルには判断主体（SceneBase インスタンス）が存在しないため、外部常駐者が構造的に必須。SceneLifecycleManager 唯一オーナー原則とも整合 |
| D-4 | **2層構成**: Controller = ポリシー（あるべき集合の計算）、SceneDirector = メカニズム（Full ティア）、AssetManagement 直 = メカニズム（Proxy ティア予約） | ポリシー/メカニズム分離。バックエンド差し替え（§11 撤退ライン）を Controller 内部の実装交換で済ませられる |
| D-5 | セルは `IScenes`（`AddChild` / `Remove`）専用。遷移（`Switch` / `GoBack`）と履歴には決して乗せない | 画面遷移の語彙とストリーミングの語彙を混ぜない。履歴汚染防止 |

### 3.2 SceneDirector 採用のトレードオフ判定

| 決定 | 採用 | 却下理由 |
|---|---|---|
| Full ティアの機構 | **SceneDirector シーンツリー** | 下記2案を却下 |
| 却下案1: SceneBase 継承クラスが自分でロード判断（自律セル） | — | アンロード済みセルに判断主体がいない。距離判定ロジックがシーン側へ散り、SceneLifecycleManager 唯一オーナー原則（旧プロジェクトの SceneState 二重管理の教訓）と衝突する |
| 却下案2: 完全独立の WorldStreaming サブシステム（AssetManagement 直） | — | SceneDirector が既にテスト付きで解いている収束問題を再発明することになる: ロード中アンロード要求の収束、重複要求の除去、親子逆順の巻き戻し、部分木の撤去の順、テレメトリ/SceneEvent 観測。さらに画面遷移とストリーミングの2つのライフサイクル系が相互作用する境界（InGame 退出時のセル一括破棄等）を自前配線する必要があり、バグの温床になる |

**SceneDirector 採用が前提とする既存機能（実装済み・活用する）:**

| 既存機能 | ストリーミングでの意味 |
|---|---|
| ロード中の個体の `Remove`（[§05 §5.8](05-scene.md#58-キャンセルと撤去)） | どの段に居ても、今走っている段の戻りの後に外れる（PreLoad は取り消す）。Active まで進めてから外す事は無い |
| `Add` の合流 / 旧い個体の終わりを待つ次の世代 | Controller は差分を投げるだけでよい |
| `LoadType.OnDemand` の子シーン | World コンテナ配下にセルをぶら下げ、親ロード時に自動ロードさせない |
| 部分木の撤去 | 親の個体の `Remove` 1回で全ロード済みセルが正しい順序で破棄される（InGame 退出処理） |
| ロードと撤去のテレメトリ span + メモリ差分 | セルロードの観測が既定で付く |
| `SceneBase.BindAssets` + `OnPreLoadedImpl` | セルの重量アセットをキャンセル可能なフェーズでプリフェッチできる（§7 R-1） |

---

## 4. アーキテクチャ

```mermaid
flowchart TB
    subgraph policy ["ポリシー層（純 C#・常駐）"]
        FOCUS["注視点 (プレイヤー/カメラ)"]
        WSC["WorldStreamingController\n(UpdateSystem 駆動)"]
        FOCUS --> WSC
    end

    subgraph mechanism ["メカニズム層"]
        SD["SceneDirector\n(Full ティア: セル = Unity シーン)"]
        AM["AssetManagement\n(Proxy ティア: 将来 §22)"]
    end

    WSC -->|"差分: AddChild(season, cellId) / Remove(cell)"| SD
    WSC -.->|"将来: プロキシメッシュ Load/Release"| AM
```

### シーンツリー構成

```
Main (ルート)
  └── InGameScene (コンテナ)
        └── InGameSession
              └── Season_* (LoadType.OnDemand、active は高々1)
                    ├── *_Lighting (NecessaryAlways)
                    └── *_Cell_{x}_{y} (OnDemand + StreamByDistance)
                          └── *_Environment_{x}_{y} (OnDemand)
```

上図が現況である。四季は同じ 9×6 座標を持ち、論理 Resource は Season 4 + Lighting 4 + Cell 216 + Environment 216 = 440、Scene payload は Lighting 4 + Cell Full/Whitebox 432 + Environment 216 = 652。旧 `World` ノードと一括生成器は残さない。

初期化は `Season_Spring` Ready → `Spring_Cell_0_4` Ready → WorldReady 通知 → Player の Teleport / focus 登録 / 入力 ON → 距離 Tick 開始の順。季節の枝の発行元は、親の個体を指す入口で出す（[§05 §5.14](05-scene.md)）: 季節は `InGameSession` の個体（`Self`）を親に、源流・距離のセル・major Event は季節の個体を親に、companion はセルの個体を親に `AddChild` で出し、撤去は個体の `Remove` で出す。`SessionSeasonController` は `IScenes` と Session の個体を constructor で受け（配線は `InGameSessionScene`）、季節と源流の Add の await で Ready の個体を得る。距離の backend（`SceneDirectorStreamingBackend`）は枝ごとに作り、その枝の季節の個体を親に持つ（§8）。companion の driver は、その枝の季節の個体と距離の driver を生成の時に固定して持つ。major Event の完了の通知先は、要求の context（`MajorEventCompletion`）で Event の個体に渡す。旧い枝の発行元が遅れて出した Add は、親（旧い季節の個体）が閉じているので Framework が拒否し、同じ名前の季節の次の世代にも作用しない。旧い枝の Remove は自分の親の下の個体だけを外す。季節切替では、旧枝の発行元（major Event・距離・companion のドライバ）を同期に止めた後、季節の個体の `Remove` を 1 回 await してから次の Season を Add する。季節の `Remove` は、枝の中の受理済みの要求とロード中の子孫（距離のセル、companion、major Event、`NecessaryAlways` の Lighting・Atmosphere VFX）が全部終わってから戻る（[§05 §5.14](05-scene.md) の「木を閉じる」）。Game は発行済みの要求の台帳と終端の追跡を持たない。待機を取り消した後の再要求は、同じ季節へ戻る場合も、保持した旧い季節の個体の `Remove` をもう一度 await してから発行する（同じ世代の部分木の結果を得る）。季節が Ready の後・源流の Ready の前に切替が取り消された時も、受理された季節の個体を外す対象として残し、次の要求がその `Remove` を待ってから発行する。源流の Add が失敗したら、季節の個体の `Remove` を 1 回 await して枝を外し、元の失敗を投げる。部分木の中で解放が失敗していれば、切替は `SceneReleaseFailedException` で失敗し、次の Season を発行しない（旧い季節の `WhenEnded` が `Removed` でも成功と扱わない）。Director の閉鎖（`IScenes.Closed`）を観測した枝は、切替を `ObjectDisposedException` で失敗させ、次の Season を発行しない。Session 終了は新規発行を止め（停止の印を同期に立てる。距離の Add は停止ゲートが内側へ渡さず失敗したタスクで返し、季節・源流は発行の直前に停止を見る）、lifecycle callback 内で drain を await しない。

### Cell 作業単位と子シーン（CCS / 2026-07-26）

Cell は「距離ストリーミングの境界」であると同時に、**人間が並走作業する大きさの作業単位**でもある。

| ルール | 内容 |
|---|---|
| 距離判断の単位 | 常に Cell。`WorldStreamingController` は Cell identity だけを見る |
| Full ティア | Unity シーンを SceneDirector で Load（Prefab 直ストリーミングへ逃げない） |
| 子の LoadType | 既定 `OnDemand`。Cell を出しても Environment 等は自動ロードされない |
| 子の明示ロード | `SessionCellCompanionLoadDriver` が resident Cell の `Children` を列挙し、起動時 companion set に入る職種 child を、Cell の個体（季節の個体の下で Ready）を親に `AddChild` で出す |
| 子の Unload | 親 Cell Unload の再帰破棄に任せる（ダングリング防止）。ロード時の引っ張りとは別 |
| フォルダ境界 | Scene identity の実行単位とディスクフォルダを揃える。実行物は `SampleGame/.../InGameSession/Seasons/` 配下に集約 |

SampleGame 既定レイアウト（カタログ `SceneResourceMap` は Common/SceneMap に残してよい）:

```
SampleGame/InGame/InGameSession/Seasons/
  Materials/DemoCellLit.mat
  Spring/  (Summer / Autumn / Winter 同型)
    Spring_Lighting/Spring_Lighting.unity
    Cells/Spring_Cell_{x}_{y}/
      Spring_Cell_{x}_{y}.unity
      Variants/Whitebox/Spring_Cell_{x}_{y}.unity
      Spring_Environment_{x}_{y}/Spring_Environment_{x}_{y}.unity
```

- Cell は active Season の子・`LoadType.OnDemand` + `StreamByDistance`。親ロード時に自動ロードされず、距離 Tick の指示でのみ出入りする
- `DemoCellLit.mat` は `InGameSession` の付随 asset `Lit` として 1 回だけ宣言し、各 Season が `LoadAttachedAssetAsync("InGameSession", "Lit")` で自分の所有として PreLoad する（[§18](18-asset-description.md)）
- InGame 退出は Session のツリー Unload（または InGame ごと）で季節枝が再帰破棄される
- `SessionSeasonController` が active Season ごとに距離/companion driver を構築し、InGame Session 寿命で停止する。`WorldStreamingController` 自体は候補の Season 文法を知らない

---

## 5. SceneDirector 堅牢化（前提作業）

現行の SceneDirector は「一度に1遷移」の利用しか経験しておらず、並行 `AddScene` はテストされていない。ストリーミング着手前に以下を塞ぐ。

| # | 問題 | 対策 |
|---|---|---|
| H-1 | **並行 AddScene の親共有競合**: 2つの `AddScene` が同じ親（World）を共有するとき、親が `Loading` 中だと後発も突入し、状態遷移の二重実行と `PerformUnitySceneLoad` の二重 Addressables ロードが起き得る | ✅ 対応済み (2026-07-06)。今は、要求の受理が同じ親の個体に結び、個体の段は中核が 1 回だけ始める（[§05 §5.14](05-scene.md)） |
| H-2 | `SceneLoadOptions` の priority が 100 固定 | `AddScene` 引数へ公開し、Controller が距離順の優先度を渡せるようにする ✅ 対応済み (2026-07-06) |
| H-3 | `AddScene` 毎の `CaptureMemorySnapshot` + Summary span がセル大量出入りで過剰になる可能性 | テレメトリレベルを呼び出し側で指定可能にする（セルは Verbose、画面遷移は Summary 維持）。実測で問題なければ据え置き可 ✅ 対応済み (2026-07-06) |
| H-4 | **PreLoad 中のキャンセル窓が機能しない**（2026-07-06 ベースラインテスト復活で発見）: `LoadCts` の代入が `LoadSceneBase` 完了**後**のため、PreLoad 実行中に `UnloadScene` を呼ぶと `LoadCts.Cancel()` ではなく `_pendingUnloads` 登録に落ちる。PreLoad がキャンセル待ちで永久にブロックしている場合デッドロックする | ✅ 対応済み (2026-07-06): `LoadCts` を SceneBase 生成時（PreLoad 開始前）に代入し、PoNR 通過時とキャンセル/例外経路で従来どおりクリアする |

H-1 は画面遷移側にも潜在する欠陥であり、ストリーミングと無関係に修正価値がある。
H-4 はストリーミングの高速通過（ロード中セルの即キャンセル）の生命線であり、H-1 と同時修正を推奨。

---

## 6. セル生成パイプライン

> **現況 (S-4b P3):** 一括生成器（`WorldCellGenerator` / `WorldCellStreamingSliceCreator` / `SeasonWorld*`）は HEAD から削除した。再実行メニューは残さない。以下は S-4a までの記録であり、現 HEAD の操作手順ではない。

セルの SceneResource は SceneGraph Editor の手編集では量産できない（N×N ノードの手配置は非現実的）。専用のエディタ生成ツールを設ける。

```
グリッド定義 (ScriptableObject: 原点, セルサイズ, N×N, 命名規則 Cell_{x}_{y})
   │  エディタツール「World Cell Generator」
   ▼
セルシーン (.unity) 量産 or 既存シーンの取り込み
   +
SceneResource 量産 (World の子, LoadType.OnDemand)
   +
SceneResourceMap への登録
   +
Addressables グループ登録 (既存の AddressablesGroupSyncFilter を流用)
```

- 実装は `HpGaugeSliceSceneCreator`（シーン+ノード生成）と `SceneResourceGenerator` の既存資産を流用する
- セルは `AssetPayload.Variant` タグを付与でき、[20. Variant チェックアウト](20-variant-checkout-workflow.md) の whitelist ビルド/部分チェックアウトの対象にできる（ワールドの一部だけ Checkout して作業する運用）

#### 生成器の非破壊契約（2026-08-16）

**Cell の `.unity` は「生成物が正本」と「手編集が正本」が同居する。** どちらか一方に決める必要はなく、決めてもいけない — 両方を同居させられることがサンプルの証明対象だからである。

| policy | 意味 | 再生成時 |
|---|---|---|
| `Generated` | 生成物が正本 | Cell / Environment とも常に上書き |
| `HandAuthored` | 手編集が正本 | `AuthoredRoot` があれば触らない。無ければ初回スキャフォールドとして生成する |

判定は **`SampleGame.DependOnAll.Editor.Streaming.Cells.Planning.CellPopulationPlan`（純関数）に閉じる。** `AssetDatabase` / `EditorSceneManager` に依存させない。呼び出し側に `if (policy == HandAuthored)` を書くと単体テストが書けなくなる。

**手編集を壊し得る経路は 3 つしかなく、すべて計画経由でなければならない:**

1. Cell シーンへの書き込み（`AuthoredRoot` の作り直し）
2. Environment シーンへの書き込み（同上）
3. **グリッド範囲外 Cell フォルダの削除** — `HandAuthored` は範囲外でも削除しない

3 番目を忘れやすい。グリッドを縮小すると範囲外の手編集がフォルダごと消える。

**`HandAuthored` を「範囲外だが保持する」状態に置いたら、その状態を知らないコードを探すこと。** 実際に、フォルダと `.unity` を守っても SceneGraph の `SceneNodeData` だけが刈られる欠陥が同じ形で 2 度発生した。

派生ルール:

- **Cell と Environment は独立に判定する。** 片方 Skip でもう片方 Populate があり得る
- **Skip は書き込みだけを飛ばす。配線は必ず続行する。** シーンファイルの生成・`SceneResource` の作成・親子リンク・`SetDirty` を飛ばすと Map と親子関係が壊れる
- **Environment の Skip 条件は `.unity` の有無ではなく `AuthoredRoot` の有無。** シーンファイル生成と中身の焼き込みは 2 段構えなので、前者を条件にすると中断時に空の Environment が永久に残る

#### policy データの所在（2026-08-16）

**「どの Cell が手編集正本か」は SampleGame の運用方針であって FW の契約ではない。** したがって:

- `CellAuthoringPolicy` を `OneStarMaker`（FW）側に置かない
- `WorldGridDefinition`（FW）に policy フィールドを足さない
- `SceneResource`（FW の型）にフラグを足さない

いずれも「FW → Game 参照禁止」に反するか、FW に Game の運用概念を漏らす。

#### グリッド寸法の正本（2026-08-16）

**`WorldCellCatalog`（`SampleGame.InGame.Streaming` の const）が正本である。** `WorldGridDefinition.asset` と一括生成器は S-4b P3 で HEAD から削除した。

**S-4b 後の現行経路では、** `SessionWorldStreamingDriver` は active Season から渡された候補集合を駆動し、identity を組み立てない。`WorldCellCatalog` の const は制作座標・membership・スポーンに残るため、格子寸法を変える場合は生成済みアセットとの整合を新しい設計スライスで扱うこと。

#### エディタ拡張が batchmode で踏む罠（2026-08-16）

**`EditorSceneManager.NewScene(..., NewSceneMode.Additive)` は、未保存の untitled シーンが開いていると必ず失敗する。** `Single` モードの `NewScene` / `OpenScene` は成功するため、この差に気づきにくい。

セルの `.unity` を新規作成する経路は Additive を使う。したがって**その手前で `.unity` を Additive で開閉するコードを足すと、Unity が未保存 untitled を作り直して生成器全体が落ちる。** 症状は「フォルダだけできて `.unity` が 1 つも作られない」。既存の 16 セルが揃っている間は新規作成に到達しないので発火せず、`git clone` 直後の初回実行と、グリッド縮小 → 拡大でだけ表に出る。

対処は、シーンを開閉したあとに**保存済みの実シーンを `Single` で開き直す**こと（`NewScene(EmptyScene, Single)` は dirty な untitled を作るので逆効果）。

---

## 7. セル制作規約

| # | ルール | 施行方法 | 強制力 |
|---|---|---|---|
| R-1 | 重量アセット（テクスチャ群・プレハブ群）は `OnPreLoadedImpl` の `Assets.LoadAsync` でプリフェッチする（PreLoad の間は `ct` が取り消されるので、高速通過の時に中止できる）。Unity シーン本体は参照とレイアウトのみの軽量構成とし、取り消せずに戻りを待つロードを短くする | セルテンプレート + コードレビュー | 規約 |
| R-2 | セルは UIView を持たない | CellScene 基底クラスが UIView 検索を行わない | 構造的強制 |
| R-3 | 距離政策の候補を遷移（`Switch` / `GoBack`）に乗せない（D-5） | 遷移の層が、進行の印・表示・履歴に触る前に対象 `SceneResource.StreamByDistance` を検査し、候補なら `InvalidOperationException` | 構造的強制 |
| R-4 | セルの `LoadingDisplayType` は常に `None` | Controller が固定値で呼ぶ | 構造的強制 |
| R-5 | セル内オブジェクトはセル外のシーンオブジェクトを参照しない（隣接セルとの直接参照禁止） | コードレビュー | 規約 |
| R-6 | **S-4b の一括生成器は HEAD に残さない。** 旧 `HandAuthored` 保護は撤去済みの `CellPopulationPlan` が担っていた | 生成器削除 + 再実行メニューなし | 構造的強制 |

---

## 8. WorldStreamingController ポリシー仕様

```csharp
// 疑似コード
Tick(focusPosition):                       // UpdateSystem 駆動。毎フレーム不要
    desired = ComputeDesiredSet(focusPosition, loadRadius)
    retain  = ComputeDesiredSet(focusPosition, unloadRadius)   // ヒステリシス

    foreach cell in desired - current:      // 入るセル
        EnqueueLoad(cell, priority: DistanceOrder(cell, focusPosition))

    foreach cell in current - retain:       // 出るセル
        backend.RequestRemove(cell)         // 窓内キャンセル/保留は SceneDirector が収束させる

    PumpLoadQueue(maxInFlight)              // 同時ロード数制御
```

| パラメータ | 設計時の初期値（仮） | **SampleGame 実装値** | 備考 |
|---|---|---|---|
| セルサイズ | 100m × 100m | **250m × 250m** | Player カプセル（約 2.2m）を基準に作業単位として拡大 |
| グリッド | 10 × 10 | **9 × 6** | `WorldCellCatalog` |
| ロード半径 | 150m | **375m** | 中心間 250m の約 1.5 セル。**セルサイズに追随させること** |
| アンロード半径 | 250m | **550m** | 差分 = ヒステリシス幅 |
| 同時 in-flight ロード上限 | 2 | 2 | H-2 の priority と併用 |
| Tick 頻度 | 5Hz または注視点が 1/4 セル移動したとき | 同左 | 毎フレーム距離計算はしない |

実装値の正本は `SampleGame/InGame/InGameSession/Streaming/Runtime/Distance/WorldCellCatalog.cs`（半径・グリッド・セルサイズ）。`WorldGridDefinition.asset` は S-4b で削除した。

> **半径はセルサイズに従属する。** セルサイズ 250m に対してロード半径 150m だと、隣接セル中心（250m 先）が desired set に入らず、ストリーミングが成立しない。セルサイズを変えるときは必ず半径を再計算すること。

- Controller は純 C#・MonoBehaviour 非使用。テストは FakeSceneDirector（`ISceneStreamingBackend` インターフェース経由）で行う
- **`ISceneStreamingBackend`**（`AddCell` / `RemoveCell` の2メソッド程度）を Controller と SceneDirector の間に挟む。これが §11 撤退ラインの差し替え点になり、Proxy ティア（§22）も同型のバックエンドとして追加する
- **backend の組み立て。** `SceneDirectorStreamingBackend` は `IScenes` と任意の親の個体（`ISceneInstance`）から組み立てる（具象の `SceneDirector` を受ける constructor は親を持たない互換）。親を持つ backend は、`RequestAdd` を親の下の `AddChild`（priority・Verbose・表示なし）で出し、`RequestRemove` を名前の最新の世代がその親の下に在る時だけ個体の `Remove`（撤去の span は Verbose）で出す。別の親の下の同じ名前の個体には触れない。親は構築の時の個体の参照で持ち、差し替えない。季節の枝は枝ごとに backend を作る（§4）。親が閉じた後の `RequestAdd` は拒否で終わり、`WorldStreamingController` が観測する。`RequestRemove` の完了は個体の寿命の終わり（ロード中のセルは、今の段の戻りの後に外れてから）で、`WorldStreamingController` はその間 in-flight の印を持つ（政策は変わらない）
- **`IsLoaded` の意味。** 名前の最新の世代が Ready に達していて撤去・取消が始まっていない（`ISceneInstance.IsAvailable`）時だけ true。親を持つ backend は、その個体の `Parent` が親と同じ参照である事も求める。Ready の前（Stable を含む）と撤去を受理した後は false
- **枝の閉じ方。** 季節の枝は、発行元を止めた後に季節の個体の `Remove` を 1 回 await して閉じる（§4 の「シーンツリー構成」）。名前だけの撤去と Game の台帳の待ちは枝の撤去に使わない。撤去の間に止まる前の発行元が出した名前だけの Add は、閉じている季節の下には受理されず拒否で終わり、枝を作り直さない（[§05 §5.14](05-scene.md)）

---

## 9. テレメトリと受け入れ条件

**計測（既存 span + 追加カウンタ）:**

- セルロード所要時間の分布（既存 SceneLoad span を identity プレフィックスで集計）
- `StreamingStats` を DebugStudio で読む。Summary は政策の P（距離判定と既存 `IsLoaded` の照会後）の常駐報告数と発行前 backlog を含む。Verbose では同じ Tick の P・発行・完了を追い、標準 backend が受理した個体の Stable、取消と未解決を [Telemetry v3](28-telemetry-contract-v3.md) の規則から導出できる。常駐報告は政策が見た値であり、Unity Scene やアセットの実体を数える観測は別に行う。
- AssetResidentCache のヒット率（セルのプリフェッチアセットに対して）

**受け入れ条件:** T-09 で S-9 が担当する範囲は、判断に使える記録の提供、A-3〜A-5 の構造の確認、§11 の撤退判断。A-1・A-2 の予算と合否は SampleGame の W-8 が持つ。

| # | 条件 | 目安 |
|---|---|---|
| A-1 | フライスルー（等速でグリッドを横断）中のフレームスパイク | 33ms 超のフレームが横断あたり N 回以下 |
| A-2 | セルロード所要時間 p95 | X ms 以下（実測で基準化） |
| A-3 | 横断往復後、常駐セル集合が「あるべき集合」と一致 | 不一致 0 |
| A-4 | 横断往復後、Addressables ハンドル数・managed/native メモリがベースラインへ復帰 | リーク 0 |
| A-5 | 高速横断（ロード半径をロード完了前に通過する速度）でロード中のセルの撤去が機能 | 例外 0・A-3/A-4 を満たす |

**観測（2026-12-27、参照フライト、[PR #363](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/363)）:** 1 台の PC の Player（IL2CPP）で、`spring-full` の中央の横断・boost・teleport・往復を 2 周する飛行を 6 本流した。33.334 ms 以上の frame は 6 本を合わせて 1 回、content の Scene のロードの所要の p95 は 4.29 ms だった。A-1・A-2 の予算はまだ決まっていないので、この値は合否ではなく、予算を決める時の材料である。A-3・A-4 に当たる読みでは、静止の終わりに retain の外の resident は 0、Title に戻った後の `AssetRetention` の保持数は 2 周で増えなかった。この飛行ではロード中に外された個体が 0 なので、A-5 の「ロード完了前に通過する」経路は通っていない。値の一覧は `docs/streaming/STREAMING_CURRENT_SPEC.md` §6 に在る。

**S-9-7 の判定（2026-12-28）**

| 条件 | 根拠と確認範囲 |
|---|---|
| A-1・A-2 | 幅 1 の Player 基準値を W-8 に渡す。予算による判定は未実施。 |
| A-3 | EditMode の統合テストで往復後の resident と desired の一致を確認済み。参照フライトでは載るべきセルが載り、詳細を取った飛行の静止区間の終わりに retain 外の resident は 0。 |
| A-4 | S-9-2 の模型 backend が確認したのは、往復後に retain 外の resident が残らないという政策上の性質。Player の参照フライトでは、Title 復帰後の `AssetRetention` の保持数が 2 周で増えなかった。Player の全 Addressables ハンドル数・managed/native メモリのベースライン復帰は未確認。 |
| A-5 | S-9-7 の後に、寿命の判断を `SceneKernel` へ移した配線（[PR #367](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/367)）の EditMode の統合テストで、信号で順を固定して確認済み（`SceneLoadingRemovalTests`・`SceneGenerationAssetTests`・`DistanceSeasonIntegrationTests`）。ロード中に外れたセルは、ロードの完了の後に外れ、`Add` は途中で Ready に達せず `NotReady`（`Removed`）で 1 回だけ終わる。季節の撤去は、止めたロードの完了と、そのセルの実体の unload・asset の返却を待って終わる。同じ名前の次のセルに、旧いセルの遅れた戻りや取消は作用しない。Player の参照フライトでは、移す前も後もロード中に外れたセルが 0 件で、Player の実経路でのこの撤去は未確認。 |

---

## 10. 実装チケット

| # | 内容 | 受入条件 |
|---|---|---|
| T-01 | ✅ 並行 AddScene 親共有競合の再現テスト（H-1） | 現行コードで競合が失敗として観測できる |
| T-02 | ✅ in-flight タスク共有によるガード実装 | T-01 のテストがグリーン。`OneStarMaker.Tests` 180 本に回帰なし |
| T-03 | ✅ priority / テレメトリレベルの公開（H-2, H-3） | 既存呼び出しの挙動不変 |
| T-04 | ✅ CellScene 基底（セル座標・バウンズのメタデータ運搬のみ。判断ロジック禁止）+ セル identity バリデータ | R-1/R-2 が構造的に守られる |
| T-05 | ✅ World Cell Generator（エディタツール、§6） | グリッド定義から N×N のシーン + SceneResource + Map 登録が生成される |
| T-06 | ✅ `ISceneStreamingBackend` + `WorldStreamingController`（§8） | FakeBackend による純 C# テストで差分発火・ヒステリシス・in-flight 上限を検証 |
| T-06.5 | ✅ Controller × 本物 SceneDirector 統合テスト（`SceneDirectorStreamingBackend`） | 施行表 T-06.5 の 5 テストが全グリーン（A-3 / A-5 の EditMode 版） |
| T-07 | ✅ 参照フライトの実証（S-9-5/6） | `spring-full` の同じ経路を Editor と Player で完走（PR #363）。 |
| T-08 | ✅ テレメトリ計測 + DebugStudio での観測（S-9-4a〜4d、S-9-5/6） | 政策・Scene・資産・フレームを観測し、範囲を定めた 9 問に保存記録と CLI で回答（PR #363）。 |
| T-09 | ✅ S-9 の判定（S-9-7） | §9 に構造と測定範囲、§11 に撤退判断を記録。SampleGame の予算判定は W-8。ロード中の撤去の確認は §9 の A-5。 |

T-01〜T-03 はストリーミングと独立にフレームワークの価値がある（先行着手可・別コミット推奨）。

**T-01 完了記録 (2026-07-06):**
`Tests/Scene/SceneDirectorConcurrentAddSceneTests.cs` に5本のレッドテスト + ハーネス健全性テスト1本を作成。
現行コードでの失敗の観測結果:

| 経路 | テスト | 現行の失敗 |
|---|---|---|
| 親が Loading 中に後発 AddScene 突入 | `Concurrent_AddTwoCells_WhileParentUnitySceneLoading_BothReachStable` ほか2本 | `InvalidOperationException: Invalid scene state transition: Loading → Loading` |
| 親が PreLoading 中に後発が素通り | `Concurrent_AddTwoCells_WhileParentPreLoading_WaitsAndPreLoadsOnce` | `Invalid scene state transition: PreLoading → Loading`（PreLoad 完了を待たない） |
| 同一 identity の並行 AddScene | `Concurrent_AddSameCellTwice_SecondAwaiterCompletesOnlyAfterStable` | 後発が Stable 到達前に即完了する（先頭ガードのスキップは完了を待たない） |

T-02 の受入条件はこの5本のグリーン化（`Sequential_AddTwoCells_SharedParentLoadsOnce` は現行でもグリーンで、回帰検知用）。

**T-02 完了記録 (2026-07-06):**
`SceneDirector` に identity ごとの in-flight 完了通知を追加し、`AddScene` / `LoadSceneBase` / `LoadUnityScene` の後発呼び出しを進行中ロードへ合流させた。
また、`LoadCts` を PreLoad 開始前に設定することで、PreLoad 中の `UnloadScene` がキャンセル窓として機能するよう修正。
検証結果:

- `OneStarMaker.Tests.SceneSystem`: 53 / 53 passed
- `OneStarMaker.Tests`: 180 / 180 passed

設計上の割り切り（in-flight 合流の意味論）:

- 同一 identity で進行中ロードへ合流した後発 `AddScene` の `afterOnLoadedTask` / `context` / `progress` は無視される（旧スキップガードと同等の意味論）
- 先発がキャンセルされた場合、合流側・兄弟セル側の `AddScene` はシーン未ロードのまま OCE または正常終了で収束する。WorldStreamingController（T-06）の desired-set 再照合で吸収する前提

事後修正 (2026-07-06): 非 OCE 例外（factory 失敗・PreLoad 内例外）経路で `LoadCts` が破棄済み CTS を指したまま残り、後続 `UnloadScene` が `ObjectDisposedException` を投げる潜在バグを修正。`AddSceneCore` の `finally` で `linkedCts` を Dispose する前に、当該 CTS を参照する pair の `LoadCts` を null クリアする。再発防止テスト `UnloadScene_AfterPreLoadNonCancellationException_DoesNotThrow` を追加。

**T-03 完了記録 (2026-07-06):**
`AddScene` の `priority` を `AddSceneCore` → `LoadUnityScene` → `PerformUnitySceneLoad` へ引数で伝搬し、対象シーンと親ロードの両方に同一値を適用した。`AddScene` / `UnloadScene` の `telemetryLevel` を `FinishSpan` の引数へ接続し、呼び出し側から Verbose / Summary を選択できるようにした。
検証結果:

- `OneStarMaker.Tests.SceneSystem`: 60 / 60 passed
- `OneStarMaker.Tests`: 187 / 187 passed

設計上の割り切り:

- 同一 identity で in-flight に合流した後発 `AddScene` の `priority` / `telemetryLevel` は無視される（I-5 と同じ意味論。先発の値が使われる）
- `IncrementalLoadAsync` および `NecessaryAlways` 子シーンの `LoadUnityScene` 呼び出しは既定値 100 のままとし挙動不変（セルは葉の OnDemand であり子ロード経路を通らない）
- `SwitchScene` / `GoBack` / `TransitionPlan` 内部の `AddScene` / `UnloadScene` 呼び出しは引数を渡さず既定値のままとし、画面遷移の挙動を変えない（G-3）

**T-04 完了記録 (2026-07-06。当時の所在):**
当時の `Runtime/SceneSystem/Cells/` に `CellIdentity`（`Cell_{x}_{y}` の判定・解析・整形）、`CellGridConfig`（原点・セルサイズ・高さ）、`CellScene`（SceneBase 派生、座標・バウンズのメタデータ運搬のみ）を新設した。現在の所在は `SampleGame/InGame/InGameSession/World/CellScenes/`。
R-2 の構造的強制のため `SceneBase` の UIView 自動検索を `protected virtual UIView? SearchUIView()` へ抽出し、`CellScene` が `sealed override` で null 固定（検索自体を行わない）。既存シーンの挙動は不変。
R-3 を「将来」から本チケットへ繰り上げ、`SwitchSceneCore` 冒頭（span 開始・Show・履歴記録より前）でセル identity を検出したら `InvalidOperationException` を投げるガードを追加。GoBack / ExecuteTransitionPlan も SwitchSceneCore を経由するため全経路が守られる。画面遷移の正常系挙動は不変（G-3。セル identity は元々未定義動作であり、明示的失敗への変更は許容）。
テスト: `SampleGame/Tests/Scene/CellSceneTests.cs` に 8 本（CellIdentity 判定/整形 2、座標解析・不正 identity・バウンズ 3、R-2 UIView 非登録 1 + ハーネス健全性 1、R-3 SwitchScene ガード 1）。TDD サイクル: スケルトン + レッド 7 本（健全性 1 本はグリーン）を確認後に実装。
検証結果:

- `OneStarMaker.Tests.SceneSystem`: 68 / 68 passed
- `OneStarMaker.Tests`: 195 / 195 passed

設計上の割り切り:

- セル座標は非負整数のみ（`Cell_-1_0` は非セル扱い）。グリッドはビルド時確定・原点基準のため
- セルシーンテンプレート（.unity アセット）は T-05 World Cell Generator がシーン量産と併せて生成するため本チケットでは作成せず、規約の構造的強制（R-2 の SearchUIView 封鎖・identity 検証）のみを本チケットで実装した
- ガードは `AddScene` / `UnloadScene` には掛けない（セルの正規経路。D-5）

**T-05 完了記録 (2026-07-06):**
`Editor/Streaming/` に `WorldGridDefinition` と `WorldCellGenerator` を新設した（S-4b P3 で HEAD から削除。再実行メニューは残さない）。
生成ロジックを純関数に分離: `ComputePlan`（グリッド定義 + 既存状態 → Create/Skip の計画）と `ApplyPlan`（計画 → SceneResource 生成・親子設定・Map 登録。.unity 書き込みなし）がテスト対象。`.unity` I/O は `ApplySceneFiles`（Additive 作成 → 保存 → クローズで作業中シーンを破壊しない）と `Generate`（一括実行）に隔離し、施行表どおりテスト対象外。
テスト: `Tests/Editor/WorldCellGeneratorTests.cs` に 6 本（N×N 生成、OnDemand + 親子双方向、`Cell_{x}_{y}` 命名、冪等性、Map 登録、不正定義の例外）。TDD サイクル: スケルトン + レッド 5 本を確認後に実装。
検証結果:

- `OneStarMaker.Tests`: 211 / 211 passed（T-05 6 本 + T-06 10 本を含む）

設計上の割り切り・要点:

- 冪等性は `WorldCellExistingState.FromMap` → `ComputePlan` の Skip 判定で表現。2 回目は Create 0 件・既存インスタンスの再利用（同一参照）・`parent.Children` 非増加をテストで保証
- `SceneAssetDescription` の書き込みは boxedValue を使わず SerializedProperty の要素単位転記（11-scene-graph-editor.md §W-1 と同方針）。GUID 解決は `AssetPathToGUIDOptions.OnlyExistingAssets` で削除済みアセットを除外
- `Generate` は Map 未登録だがディスクに存在するセル .asset を先に Map / 親子へ取り込む（identity がファイル名と食い違う場合は警告してスキップ。取り込みは登録のみで payload 内容は無検証）
- 既存ファイルへの変更は `SceneResourceMap` への `internal RebuildDictionary()` 追加のみ（ApplyPlan 後の辞書整合性用）
- Addressables 登録・セルシーンテンプレートの中身は T-07 以降で判断（生成される .unity は空シーン）

**T-06 完了記録 (2026-07-06):**
`Runtime/Streaming/` に `ISceneStreamingBackend`（施行表で固定した API）、`StreamingConfig`（グリッド + loadRadius / unloadRadius / maxInFlight。引数検証つき）、`WorldStreamingController` を新設。純 C#・MonoBehaviour / SceneDirector 非依存で、`Tick(Vector3)` を外部から手動駆動する。
> 後日: `StreamingConfig` は寿命の違う `StreamingCandidateSet`（候補列）と `StreamingPolicySettings`（半径 + maxInFlight）へ割って削除した。走査対象はグリッドではなく候補列である。
ポリシー: 毎 Tick 全セルの XZ 距離を計算し、loadRadius 内 = desired（距離昇順ソート）、unloadRadius 内 = retain。ロード済み or Add in-flight で retain 外のセルへ RequestRemove、desired かつ未ロード・非 in-flight のセルへ距離順ランク（0 始まり）を priority として RequestAdd。直近の Add が失敗したセルは、失敗していないセルの後ろに、失敗の古い順で並ぶ（失敗し続けるセルが枠を毎回先に取って、ほかのセルを止めないように。成功した時と、retain の外へ出た時に忘れる。取消は失敗に数えない）。current 集合は保持せず毎 Tick `IsLoaded` で再照合（G-6 自己修復）。
テスト: `Tests/Streaming/WorldStreamingControllerTests.cs` に 10 本（desired set、アンロード半径、ヒステリシス、差分発火、距離順 priority、in-flight 上限、キュー取り消し、G-6 再発行、focus 移動収束、Add/Remove 競合）。`FakeStreamingBackend` は即時/手動完了の切替・履歴記録・二重 RequestAdd 検出（例外）を持つ。TDD サイクル: スケルトン + レッド 9 本を確認後に実装。
検証結果:

- `OneStarMaker.Tests`: 211 / 211 passed

設計上の割り切り・要点:

- in-flight の Add は完了観測（`ObserveAddCompletionAsync` の finally）まで解放しない。desired 外へ出たセルは Add 未完了でも RequestRemove を発行するが、Add 枠は完了まで占有し続けることで desired 復帰時の二重 RequestAdd を防ぐ
- Remove in-flight 中のセルへは再 Add しない（Remove 完了後の次 Tick の G-6 再照合に委ねる）
- UniTask の消費は Observe ヘルパー内の 1 箇所の await のみ（二重消費禁止）。例外・キャンセルもそこで観測し、失敗セルは次 Tick の再照合で回収。前の個体の解放が失敗していたセルは、`SceneDirectorStreamingBackend` が次の RequestAdd の中で先に `IScenes.RetryRelease`（[§05](05-scene.md)）を行い、片付いた時だけ Add を出す（片付かなければ、その要求は失敗で終わる）。やり直しの間に RequestRemove が来れば、その要求は取消で終わって枠を返し、後から Add を出さない
- maxInFlight の空き枠は発行ごとに再評価（即時完了バックエンドでは 1 Tick で maxInFlight 超の件数を順次発行可。未完了同時数は常に上限以下）
- Add 保留中に retain 外へ出たセルには Tick ごとに RequestRemove が再発行され得る（バックエンド側 Remove の冪等性で吸収する前提。レビュー Nit として許容）
- UpdateSystem への接続アダプタ・Tick 間引き（5Hz / 1/4 セル移動）はアダプタ側の責務で T-07 にて実装

**T-06.5 完了記録 (2026-07-06):**
`Runtime/Streaming/SceneDirectorStreamingBackend.cs`（`ISceneStreamingBackend` の本実装）を新設。`RequestAdd` → `AddScene(cellId, null, CancellationToken.None, loadingDisplay: None, priority, telemetryLevel: Verbose)`、`RequestRemove` → `UnloadScene(cellId, telemetryLevel: Verbose)` へ委譲（R-4 / H-3）。`IsLoaded` は `GetLoadedScene` + `Lifecycle.State == Stable` で **Stable のみ true**（`ISceneQuery.IsSceneLoaded` は Loading 中も true になるため不使用。G-6 再照合の観測点として Loading/アンロード中/未登録を false に統一）。この委譲と `IsLoaded` の読みは、Scene System の SS-3（PR #306）で `IScenes` の上の 1 本に書き直した。今の振る舞いは §8 の「backend の組み立て」「`IsLoaded` の意味」。
テスト: `Tests/Streaming/StreamingIntegrationTests.cs` に 6 本（施行表の 5 本: グリッド横断で最終常駐集合 == desired の完全一致、高速通過のキャンセル窓内/PoNR 後 2 経路 + 例外ログ 0、先発キャンセル後の合流 Add が再照合で最終ロード（G-6 実機検証）、World アンロードの全セル再帰破棄 + Controller 再生成での desired 復元、保留アンロードの Stable 到達後自動実行。追加 1 本: backend 委譲パラメータの直接検証 = 距離順 priority 0/1 と SceneLoad/SceneUnload スパンの Verbose）。`SceneDirectorTestBase` に `SetupWorldWithCellGrid(gridWidth, gridHeight)` ヘルパーを追加。TDD サイクル: スケルトン（NotImplementedException）+ レッド 5 本を Unity バッチで確認後に実装。
検証結果:

- `OneStarMaker.Tests`: 217 / 217 passed（既存 211 + T-06.5 6 本、回帰ゼロ）

設計上の割り切り・要点:

- SceneDirector / WorldStreamingController 本体は無変更で統合が成立（H-1〜H-4 の堅牢化と G-6 再照合設計の実証）。統合欠陥は検出されなかった
- テストの決定性: Tick 回数依存を排除し、PoNR 到達（`SceneState.Loading`）とアンロード完了（`ContainsScene == false`）を上限つき yield ループで明示待機。収束判定は desired ⊆ resident ⊆ retain の観測で行い、横断テストのみ unloadRadius < セル中心間距離に設定して常駐集合 == desired の完全一致を検証
- キャンセルされ得る PreLoad ゲートは `UniTask.WhenAny(gate, WaitUntilCanceled(ct))` + `ThrowIfCancellationRequested` でキャンセル観測型とし、ハング・未観測例外を排除（施行表 §5）
- `LoadingDisplayType.None` の伝搬は TestableSceneDirector が NullLoadingDisplay 固定のため直接検証していない（実装は R-4 どおり None を明示指定）

**ベースラインテスト復活記録 (2026-07-06):**
初回コミット以来コメントアウトされていた SceneDirector テスト群（AddScene / UnloadScene / Guard / Cancellation / Misc、計 19 本）を現行 API（`AssetManagement` 引数、`progress:` 名前付き引数、同期 `IProgress` 実装）へ合わせて復活。実行結果は SceneSystem 全体で **53 本中 46 グリーン / 7 レッド**。レッドの内訳:

- 5 本 — T-01 の並行 AddScene テスト（H-1、T-02 で修正予定）
- 2 本 — PreLoad 中のキャンセル窓デッドロック（**H-4 として §5 に追加**。`Timeout(10000)` で高速レッド化済み）

---

## 11. 撤退ライン

以下のいずれかに該当した場合、**Controller と `ISceneStreamingBackend` は維持したまま**、Full ティアのバックエンドを AssetManagement 直の実装へ差し替える（SceneDirector 経由を放棄する）。

1. H-1 の修正が SceneDirector の広範な再設計に発展し、既存テストの安定を損なう場合
2. セルあたりのオーバーヘッド（SceneBase 生成・状態遷移・span 発行）が原因で A-1/A-2 を満たせないことが実測で示された場合

判定時期は T-09。差し替えの場合も D-1（セル=シーン）と D-3（Controller 集約）は変更しない。

**S-9-7 の決定（2026-12-28）:** Full ティアのセルは `ISceneStreamingBackend` から `IScenes` を使い、画面・季節と同じ Scene System で寿命を管理する。その寿命の判断は `SceneKernel` が 1 か所で持つ（[§05 §5.1](05-scene.md#51-設計方針)）。親の閉鎖中の受付、旧い親の遅延要求と次の世代の分離、子孫の撤去順を共通の機構が担う。

- H-1 の並行要求のガードと既存の統合テスト（T-01〜T-06.5）が成立している。S-9-5/6 の描画あり全回帰は失敗 0。SceneKernel 候補の参照フライトでも候補側だけ届かなかったセルは 0、フレーム時間は比較の許容範囲内だった。製品へ配線した後の同じ飛行も、配線の前との比較で許容範囲内だった（[PR #367](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/367)）。
- 参照負荷では、セルあたりの Scene System の費用が予算超過の原因だと示す証拠は得ていない。AssetManagement 直結の比較や S-9-3 の層別測定は、より重い負荷で実際に予算を超え、費用の帰属が判断に必要になった時に検討する。基準値は [Streaming 現状仕様](../../../../docs/streaming/STREAMING_CURRENT_SPEC.md#6-テストと計測) にある。

---

## 12. 将来拡張（§22 予約）

- **Proxy ティア**: 中遠距離セルをプロキシメッシュ（セル内静的メッシュのベイク統合）で代替表示。シーンではないため AssetManagement 直ロード。`ISceneStreamingBackend` と同型の ProxyBackend として Controller のリング構造に追加する
- **HLOD ベイカー**: Unity 6.5 に公式 HLOD は存在しない（公式 HLODSystem リポジトリは 2021.3 で停滞、Unity 6.2 の Mesh LOD は単一メッシュ内 LOD でドローコール統合はしない）ため、Editor ベイカーを自作する。プロキシは「far Variant」として Addressables 出力し、既存の Variant ビルド基盤（`Editor/Build/Variants/`）を流用する
- **Mesh LOD 併用**: 近〜中距離の個別メッシュには Unity 6.2+ の Mesh LOD を使い、自作は「セル統合プロキシ」に限定する
