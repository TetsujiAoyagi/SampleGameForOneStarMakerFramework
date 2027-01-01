# 世界設計「主題と変奏」— S-3C 構図の正本 (2026-08-29 改訂)

> type: program
> ステータス: **構図は発注者承認済み。**
> **世界は本書。空間の到着契約は [§34](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md)。格子キーを外す M-1〜M-4 は完了し、現況は [STREAMING_CURRENT_SPEC.md](../streaming/STREAMING_CURRENT_SPEC.md)。§33 本文はまだ（空隙レイアウトのまま）。世界についても空間についても、§33 から書き始めない。**
> S-3 の矩形集合化は `develop` にマージ済み。記録は公開面 [STREAMING_CURRENT_SPEC.md](../streaming/STREAMING_CURRENT_SPEC.md)。**実装指示ではない。**
> 旧稿（修飾パース / デコレータ / S-3D を `CellIdentity` の本題にする / 空隙矩形）は git 履歴にある。**本文には残さない。**
> §33 の D-1（空隙で季節矩形を離す）/ 季節↔動詞 / identity に季節名を入れない、とは食い違う。世界については本書が新しい。§33 には退役表がある。本文 harvest は移行の口が通ってから行い、それまで §33 本文は書き換えない。
> §7 / §8 は欠番（HANDOFF の Phase C / C' と番号を重ねない。スライス S-8 と節番号を混同しない）。harvest 期限は §12。`docs-audit.ps1` 検査3の対象にしない。

実装エージェントへ: 本書は構図・実証・スライス順序の正本である。`CellIdentity.TryParse` を修飾対応すること、`StreamingConfig` に qualifier を足すこと、Backend デコレータで id を翻訳することは、**本書の指示ではない。** 距離判断は §34。格子キーを外す M-1〜M-4 は完了済み。既存 16 セルは **S-4b で全廃済み**。

---

## 0. 一文

**世界はひとつの谷（9×6 セル）であり、四季は同じ座標に載る四つの変奏である。**
ディスク上の区別は SampleGame のフォルダ名（`Spring_Cell_4_2` 等）で行う。
季節の入れ替えはトンネル滞在中の Unload → Add で隠す。ワールドは原点直上の
2.25km × 1.5km に収まり、季節間の座標オフセットもセル座標の写像も無い。

距離判断が読むのは identity 文字列ではなく、各シーンが持つ体積（[§34](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md)）である。

---

## 1. 発注者裁定ログ（旧前提のどれが死んだか）

| 日付 | 裁定 | 効果 |
|---|---|---|
| 2026-08-26 | 生成器で大まかに作り、人/AI の編集を正とする | 既存 `HandAuthored`（`AuthoredRoot` 保護）。新 policy 種別なし。**ただし初期配置は Generated**（§4） |
| 2026-08-29 | 各季節をもっと大きく。予算上限（軟 16 / 硬 64）撤廃 | 総セル 216 を目標寸法とする。S-4 冒頭で生成コストを測り、維持か縮小かを裁定する（§6） |
| 2026-08-29 | **季節ごとの動詞割当を廃止**。実証の目的は「多人数・職種別の同時編集、単独ビルド、単独チェックアウト、イテレーションが世界のどこでも簡単」であること | §33 §4 / §5 の季節↔動詞表は退役。§4 の検証マトリクスに置換 |
| 2026-08-29 | 座標帯オフセット（原点から 25km〜75km）は float 精度・物理の理由で却下 | 撤回済み。象限配置も不要になり撤回 |
| 2026-08-29 | **四季は同じ座標を共有する。** ディスク上は接頭辞付きフォルダ名 | FW が季節語を読んではならない。名前から座標を復元する契約を FW に足さない（空間は §34） |
| 2026-08-29 | テーマ「主題と変奏」（時制 × 楽譜の混合）を承認 | §2 |
| 2026-08-29 | 距離の正本を identity 文法にしない。空間の到着契約を公開面へ | [§34](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md)。M-1〜M-4 は完了済み |
| 2026-11-27 | S-9a（純政策ベンチマーク）だけを S-5・S-8a より前に出す | S-9a は FakeBackend だけで測り、Scene のロードも Content Directory も使わない。S-9b・S-9c の位置と前提（y=4 の未昇格の確認）は変えない。§6。**2026-12-01 の裁定で置換** |
| 2026-12-01 | S-9 を [STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md) の構成に置き換える（PR #232 の横断計画レビュー、裁定 6 件） | 2026-11-27 の「S-9a だけ先行」と S-9a〜c の区分は使わない。S-9 は S-5・S-8a を待たない。終了条件は 5 種類（構造の不変条件、参照条件の特性値、回帰の基準、観測の能力、ゲームの評価）。Player の段を含む。当時の y=4 制限は PR #233 の方針更新で置換。§4・§6・§10 |
| 2026-12-30 | S-5 を S-5-1（通過の手順）・S-5-2（トンネルという場所）・S-5-3（遊べる Player の同梱）に分け、S-5 の A0 に答える（この改訂のマージで採用） | 四季は 1 つの revision（`all-full`）に入れ、季節はその中の単位にする。別々に build した物の複数登録は採らない。§5 の「in-flight が 0 になるまで待つ」は「旧い季節の `Remove` 1 回の戻りを待つ」に置き換える（Scene System の契約）。戻りも失敗した時は季節の無いまま失敗を見せる。滞在時間は合否にしない。§3.3・§5・§6・§10・§11 |
| 2026-12-01 | S-9 の計測条件と SampleGame の制作を分離（PR #233、横断レビュー待ち） | 計測目的の y=4 / y=5 昇格禁止と W-8 の desired 全 Generated 前提を外す。現行 Spring は軽い参照 workload の一例で、Telemetry の機能確認に用いる。§4・§6・§10 |

上表は日付付きの裁定記録である。その後、S-4 で9×6×4を固定し、一回生成後に生成器を撤去した（現況は [STREAMING_CURRENT_SPEC.md](../streaming/STREAMING_CURRENT_SPEC.md)）。現在の手順・完了状態は§6 / §9 / §11を参照する。

---

## 2. テーマ「主題と変奏」

谷はひとつの**主題**（楽譜 = 座標の純関数）。四季はそれぞれの**変奏**で、
テンポ（密度）・調（光と霧）・アーティキュレーション（形の崩し方）を自由に解釈してよい。
ただし主題（線・見証・背）は必ず透けて見えること。

| 変奏 | 季節 | 性格 | 10 秒で見えるもの |
|---|---|---|---|
| I 素描 | 春 | 夜明け、薄い霧 | 主題が最も裸に近い。線は破線の床、杭と張り糸と灯が続きを予告する。書きかけであることが美しさ |
| II 密 | 夏 | 真昼、強い距離霧 | 最大密度の機械的な総奏。霧の縁 = ロード半径が天候として見える。世界はあなたの周りでだけ組み上がる |
| III 残響 | 秋 | 夕、琥珀の霧と長い影 | 主題は断片で鳴る。線の近くだけ完全な形、離れると台座と輪郭だけが残る。減衰が景色になる |
| IV 静止 | 冬 | 白、影のない光 | 全部あるのに彩度とコントラストが抜かれ、谷は記憶のように平たい。見証の頂きだけが濃い |

- 桜・紅葉・雪などの四季ポスター既定解は使わない
- 描画トーンは各季節の RenderSettings（霧の色/濃度・環境光・太陽角）+ 既存 tint 機構で作る。
  **新メッシュ・新シェーダ・新アセットパイプラインは投入しない**（Cube / Cylinder / Sphere / 共有 Lit のみ）
- 見証の頂きは各変奏の「署名」。その変奏だけを単独リビルドすると頂きが差し替わる（Build 実演の指差し先）

**品質バー（人の目視。自動テスト化しない）:**

1. どの変奏でも、最初の 3 秒で「同じ場所（主題）だ」と分かり、続く 3 秒で「違う変奏だ」と分かる
2. 判別の根拠は完成度パターンと光であり、色名ではない（グレースケール overhead でも I〜IV を区別できる）
3. どの季節のどのセルを開いても、床（`*_Cell_*.unity`）と印（`*_Environment_*.unity`）の 2 ファイルがあり、どちらを開くべきか迷わない
4. 昇格済み identity の演奏レイヤ（`AuthoredRoot` 配下）が 1 個も消えないという編集保護の要求は維持する。対象操作と判定手順はW-4で確定する。旧生成器による判定は撤去後に実行できないため、**S-8a 以降のW-4は判定方法未決**であり、合格・免除にはしない。

S-4bの初期配置は全件Generatedで、昇格の対象・順序は§4を維持する。生成器・制作policyコードは撤去済みであり、変奏調整のために再実行しない。将来の一括生成が必要ならN-8に従う。

---

## 3. 幾何とディスク上の名前

### 3.1 楽譜マップ（全変奏共通、局所座標 9×6）

```
      x0 x1 x2 x3 x4 x5 x6 x7 x8      1 セル = 250m。谷全体 2250m × 1500m
 y5 |  ^  ^  ^  ^  ^  ^  ^  ^  ^     ^ = 背（北の高まり。参照経路候補）
 y4 |  ~  ~  .  .  .  .  .  .  .     ~ = 線（源流は北西）
 y3 |  .  .  ~  ~  .  .  .  .  .
 y2 |  .  .  .  .  ◇  ~  ~  .  .     ◇ = 見証（曲がり角、局所 (4,2)。頂きが変奏の署名）
 y1 |  .  .  .  .  .  .  .  ~  ~     線は南東へ抜ける
 y0 |  .  .  .  .  .  .  .  .  .
```

- 線セル: `(0,4)(1,4)(2,3)(3,3)(4,2)(5,2)(6,2)(7,1)(8,1)`
- 見証セル: `(4,2)`（線の曲がり角。tall vertical、遠くから同定できるシルエット）
- 背: `y=5` の行 9 セル
- グリッド定数は [現状仕様](../streaming/STREAMING_CURRENT_SPEC.md) の写し: `Origin = (0,0,0)` / `CellSize 250` / `LoadRadius 375` / `UnloadRadius 550` / `MaxInFlight 2`
- スポーン座標は春（変奏 I）の源流セル `(0,4)` 中心上空（構図の定点）。S-4b で `WorldCellCatalog.SpawnPosition` と初期 Ensure を同時に移行済み
- 品質バー 1 の判定地点は演奏レイヤがある線上（見証 `(4,2)`、または線の途中 `(2,3)`）。スポーン `(0,4)` ではない。制作状態は identity ごとに扱い、計測の都合で昇格を止めない（§4）

この座標は **採用済みの9×6（M）**。S-4bで生成済みであり、縮小判定を後続スライスへ再発注しない（§9）。

格子座標は**SampleGameの制作配置の入力**であり、ランタイムがidentityから復元するキーではない。AABBはEditorがSceneのRendererから計算する（N-7）。

### 3.2 ディスク上の identity（SampleGame のフォルダ規約）

FW は季節語を知らない。次は SampleGame のファイル名の約束である。

```
無修飾:   Cell_{x}_{y}                      （旧 World。S-4b で撤去済み）
修飾付き: {Qualifier}_Cell_{x}_{y}          例: Spring_Cell_4_2
Environment: {Qualifier}_Environment_{x}_{y} 例: Spring_Environment_4_2
季節コンテナ: Season_Spring 等
Qualifier: Spring / Summer / Autumn / Winter（SampleGame 側の値）
```

- フォルダ名 = シーン identity（現行規約を維持）
- 一意キーは **identity 文字列そのもの**。生成器・policy・既存収集は、フォルダ名 / `SceneResource.Identity` を文字列で照合する。`TryParse` して得た座標を辞書キーにしてはならない（4 季節が `(4,2)` に潰れる）
- `unity/Assets/OneStarMaker/` に `Season|Spring|Summer|Autumn|Winter|季節` を出さない（W-1）

### 3.3 シーン木

```
Main
  └── InGameScene
        └── InGameSession
              ├── Tunnel (LoadType.NecessaryAlways, 常設 1 本)
              ├── Season_Spring (OnDemand)
              │     └── Spring_Cell_{x}_{y} (OnDemand)
              │           └── Spring_Environment_{x}_{y} (OnDemand)
              ├── Season_Summer (OnDemand)  … 以下同型
              ├── Season_Autumn (OnDemand)
              └── Season_Winter (OnDemand)
```

- 旧 `World` ノードは S-4b で Season_* 4 つに置き換え済み（§33 D-2 どおり）
- **常駐する季節はトンネル遷移中を除き常に 1 つ。** 全季節が同じ AABB を占めるため、
  遷移は必ず「旧季節 Unload 完了 → 新季節 Add」の順。重畳を作らない
- 実行時の不変条件: `Season_*` が Stable なのは高々 1 つ。破ったら失敗（ログ受入だけにしない）
- 製品の季節遷移の要求は、トンネルからだけ出す（S-5-2）。Editor の debug の口は、同じ通過の手順を呼ぶ（S-5-1。[SEASON_PASSAGE.md](SEASON_PASSAGE.md)）。S-5-2 の後の debug の口は、プレイヤーをトンネルへ移してから同じ手順を呼ぶ。手順を 2 つ持たない。S-4bで実装済みのSession初回Spring Ensure（N-1）とは区別する

### 3.4 空間プロトコルは本書の外

距離・ヒステリシス・候補集合の持ち方は [§34](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md)。
本書が固定するのは「四季は同じ AABB を共有し、候補集合だけが排他」という**使い方**である。

M-1〜M-4 の境界を戻さず、S-4b で 9×6×4 と修飾付き identity を SampleGame 内へ着地させた。

---

## 4. 検証マトリクス — このサンプルが証明する表

季節ごとに別の動詞を陳列するのではなく、**全変奏 × 全ワークフロー**を証明する。
ただし **春（変奏 I）の演奏レイヤが入った時点で 4 動詞は出荷可能** とする（スライス S-8a）。
他変奏の作り込みは品質バー（W-7）であり、動詞の証明条件ではない。

| ワークフロー | 実現手段（全変奏共通） |
|---|---|
| 2 職種の同時編集 | 全セルに床 `*_Cell_*.unity`（地形職）+ 印 `*_Environment_*.unity`（置き物職）。同じ地点を 2 人が同時に触ってもファイルが違うので衝突しない。**ただし衝突しないのは中身。** `SceneResourceMap.asset`、`Season_*.asset` の `_children` は構造変更のたびに全員が触る 1 ファイル。構造編集の担当は単独に固定し、現在の構造追加はWorld Workspaceのtransactionを使う。共有Map / 親子linkは競合対象として扱い、並行する構造編集で競合しないとは主張しない。旧 Addressables 設定も残るが通常 Content build 入口ではない |
| 編集保護 | 昇格済みidentityの演奏レイヤを全て保護する要求は維持する。旧R-6生成器 / policyによる判定は撤去済みのため使わない。**S-8aでW-4の判定方法を決定するまで未達** |
| 単独ビルド | 1 つの contentSet は 1 回の選択。現行入口は All Seasons Full / Spring Full / Spring Whitebox / Spring Full And Whitebox。その再 build は別 contentSet または別 build identity の公開 directory を書き換えない。同一 contentSet の成功成果物は identity ごとの公開先に残る。DIST は同じ revision の内容差し替えを拒否する。共有 Lit / Primitive / Tunnel は選択に含まれればその directory に入る。同一 directory 内の季節グループ単位ハッシュ不変は現行契約にない。旧 Addressables グループのハッシュ独立とも等価ではない。delta 配信は DIST 後続で未所有 |
| 取得済み content からの実行 | DIST が検証した installed revision だけを登録する。sourceFiles の Missing / Changed は編集可否の案内であり、リモート Addressables カタログから欠損を埋めて Play しない。その revision に含まれない季節への遷移は明示失敗とし、出発した季節へ戻す（D-5）。手順は S-5-1、出口での見せ方は S-5-2。Framework は VCS checkout を代行しない。部分 Checkout + リモート補完は未所有。隔離は空隙ではなく **候補集合の排他**（常駐季節が 1 つ） |
| ストリーミング | 全域で動く。計測と観測は S-9（[STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md)）。**実経路の参照フライトは背コリドー `y=5`** を使い、最初は変奏 I（春）で取る |
| イテレーション | 印を1個編集 → 保存 → 選んだcontentSetを再build。Editor Playには別途transport publishとverified installが必要だが、Editor向けpublish入口は未整備。旧生成器は再実行しない。編集保護の独立した判定はW-4に残す |

**制作状態の方針（2 段。撤去済みpolicyコードの再導入指示ではない）:**

| 段階 | 領域 | policy | 備考 |
|---|---|---|---|
| 初期（S-4 生成直後） | 全セル（216） | `Generated` | S-4b生成時の状態。生成器の再実行口は無い。S-8の目視より先に昇格しない |
| 昇格後 | 人が手を入れた identity のみ | `HandAuthored` | 目安は各変奏の線沿い 8〜10 + 見証周辺。**キーは座標ではなく修飾付き identity**。春の `(4,2)` を昇格しても夏の `(4,2)` は Generated のまま |
| 計測目的の固定なし | 各季節の背 `y=5` と `y=4` | Game の制作目的に従う | 参照 workload の content と候補・体積・経路は測定時に記録し、別条件を同一 workload として比較しない |

`HandAuthored` は「全セルを手作業で作る」ではない。初回は生成器のスキャフォールド、
手を入れたidentityだけ昇格する。Generated → 編集 → 昇格の実演と編集保護の証明は後続の要求であり、
記録方法・判定手順をW-4で決める。撤去済みのpolicy型が現在も存在するとは扱わない。

W-8 は制作状態を条件にしない。参照フライトの workload と実際の記録の範囲を manifest に残す。Generated は制作履歴であり、負荷の軽さや均質性の保証ではない。

---

## 5. トンネルと季節遷移

トンネルは未取得季節を空隙で隔離する装置ではない。ロード隠蔽用の滞在空間であり、
次の変奏を要求する入口である。取得・installはDISTの責務であり、トンネルがVCS checkoutや旧リモートカタログ補完を行う契約ではない。

- `InGameSession` 直下・`NecessaryAlways`・常設 1 本（§33 D-4）
- 物理位置は谷 AABB の外、かつ谷 AABB から **UnloadRadius（550m）以上**離す。
  「重ならない」だけでは、滞在中に谷が先読みされて入れ替えが見える
- **プレイヤーはトンネルへ移動し、入れ替え後に谷へ戻る。**
  「入った場所と同じ座標に出る」は採らない。セル座標の写像は無い。プレイヤー移動はある
- 遷移シーケンス（3〜5 が「通過」。S-5-1 が Game の手順として書く。1・2・6 は S-5-2）:
  1. プレイヤーがトンネルに入る
  2. 入口と出口を閉じ、通過を要求する。**受理が引き返さない点である。** 受理の後に取り消す口は無い
  3. 距離政策の Tick を止め、旧 Season を `Remove` する。待つのはこの `Remove` 1 回の戻りだけである。戻りは配下の Cell・companion・Event を含む枝の全部の終わりを表す（[Architecture §05 §5.14](../../unity/Assets/Docs/Architecture/05-scene.md)）。Game は in-flight の数を数えない
  4. 新 Season を `AddChild` する。Ready に達しなければ（content に無い、hook の失敗）、出発した季節を出し直し、失敗を見せる（D-5）。出発した季節も出せなければ、季節の無いまま失敗を見せる。**出発した季節のほかの季節で代えない**（暗黙フォールバック禁止）
  5. 着いた季節の候補集合で距離政策を再開する
  6. 結果を表示して出口を開く。戻った時と季節が無い時は、要求した季節へは着いていない事が出口で読める
- 入れ替えを隠すのは、閉じた扉と 550m の距離である。**滞在時間は合否にしない。** content が仮の間の所要は、条件を添えた記録に留める
- 旧い季節の Lighting が返してから次の季節の Lighting が取るまで、描画の設定は baseline に戻る（[Architecture §24 §9.1](../../unity/Assets/Docs/Architecture/24-rendering-system.md)）。トンネルの中でこれが見えて困るかは S-5-2 の目視で判定する。困る時の直し方は、この順に試す: トンネルの中を、季節の設定に依らない自前の灯りだけで照らす → 照明の lease を baseline を挟まずに引き継ぐ口を Rendering に足す → トンネルの中で明示的な `LoadingDisplay` に落とす。先回りして作らない
- テレポート写像（季節 A の `(x,y)` を季節 B の別座標へ送る関数）は存在しない

---

## 6. スライス順序

順序: **M-1〜M-4（完了）→ S-4 → S-5-1 → S-5-2 → S-8a（春）→ S-8b〜d（他変奏）**。S-5-3 は S-5-1 の後ならいつでもよい（下の「S-5 の分け方」）。S-6 / S-7 実装スライスは WCD で廃止。現行 Content build と DIST が担う。
**S-9 はこの列と独立に完了した（2026-12-28）。** T-07〜T-09 のうち S-9 が担当した範囲と構造の判定は [Architecture §21 §9〜§11](../../unity/Assets/Docs/Architecture/21-scene-streaming.md#9-テレメトリと受け入れ条件)、参照フライトと観測の記録は [Streaming 現状仕様 §6](../streaming/STREAMING_CURRENT_SPEC.md#6-テストと計測) にある。SampleGame が自分の予算で A-1・A-2 を判定する作業は W-8 が持つ。
1 スライス = 1 ブランチ = 1 HANDOFF（着手時に切り出す）。

Editor操作は [AGENTS.md](../../AGENTS.md) と [osm-unity-editor](../../.agents/skills/osm-unity-editor/SKILL.md) を正とする。ローカルでは対象project / 版 / pathを確認し、必要ならEditorを起動してよい。人間の手動起動は前提でない。Phase BはEditor操作・compile確認まで、UnityテストとBuildはPhase C。`unity test` / `unity run`、CloudのUnity CLI、Scene / asset YAML手編集は禁止し、人間のEditorを強制終了しない。`record` 禁止・`#nullable enable`・破棄されうる `UnityEngine.Object` への `?.` / `??` 禁止も維持する。

**退役:** S-3D（`CellIdentity` の修飾パース）。§34 が identity を不透明キーにすれば不要。復活させない。

| # | 内容 | 補足 |
|---|---|---|
| 前提（完了） | M-1〜M-4: 体積の口、生成器 identity key、候補フラグによる R-3、セル型の SampleGame 移動 | 現況は [STREAMING_CURRENT_SPEC.md](../streaming/STREAMING_CURRENT_SPEC.md)。完了済み HANDOFF は harvest 後に削除済み |
| S-4 | 制作基盤（a〜d5a 完了。d5b の Planner 実証は未達で BuildSystem の後続へ送った。[§18 §4](../../unity/Assets/Docs/Architecture/18-asset-description.md#buildsystem-の後続bs5abs5b-1-から送った事項)） | 4 Season・9×6×4・旧16 Cell撤去・Spring初回Ensure・名前文法からの分離・最小RenderEnvironment / 代表bake・VFX Graph と Cell / Season の VFX・local / major Event は完了。候補フラグによるR-3を維持する。現況は [Architecture §05 §5.13](../../unity/Assets/Docs/Architecture/05-scene.md#513-cell-と職種-companion-の分類)・[§24 §16](../../unity/Assets/Docs/Architecture/24-rendering-system.md#16-vfx-抽象)・[§27](../../unity/Assets/Docs/Architecture/27-folder-structure.md)・[STREAMING_CURRENT_SPEC.md](../streaming/STREAMING_CURRENT_SPEC.md) |
| S-5-1 | 季節の通過の手順 | §5 の 3〜5。入口は Editor の debug の口。実際の 4 季節の Scene を、製品の経路で初めて載せる。Scene は作らない。HANDOFF は [SEASON_PASSAGE.md](SEASON_PASSAGE.md) |
| S-5-2 | トンネルという場所 | §5 の 1・2・6 と N-3。Editor で Scene を作る。入れ替えが見えない事を人が見る |
| S-5-3 | 遊べる Player に四季を入れる | 同梱の宣言を `all-full` にする。Play Entry（S5-d2）のマージの後。[Play と Content 解決の program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の S4-5 の残りと、同じ build の設定を触るので順を合わせる |
| S-6 | 廃止（WCD） | 1 変奏 = 1 Addressables グループは現行契約にない。Content Directory の contentSet 選択が担う |
| S-7 | 廃止（WCD） | 未チェックアウト経路は DIST。部分 Checkout 再燃は Architecture §20 どおり未所有 |
| S-8a | 春の演奏レイヤ | 線沿い + 見証。4動詞の出荷判定にはW-4の判定方法の確定と実証が必要。`HandEditProbe`はS-4bで撤去済みで、復活させない |
| S-9 | Streaming の計測と観測、撤退判断（下記） | 順序はこの表と独立。3 層の参照実験（純政策 / 実 SceneDirector と合成 Scene / 実経路）、診断の問いから決めた観測、Player での参照フライト、評価と判断。計画は [STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md)、完了済みの純政策の測定器の定義は [STREAMING_POLICY_BENCHMARK.md](STREAMING_POLICY_BENCHMARK.md) |
| S-8b〜d | 夏・秋・冬の演奏レイヤ | 品質バー W-7。動詞の証明条件ではない |

### S-5 の分け方と、A0 の答え（2026-12-30）

S-5 を S-5-1・S-5-2・S-5-3 に分ける（番号にしたのは、[Editor の作業の program](EDITOR_WORKFLOW_PROGRAM.md) の S5-a〜e と読み違えないためである）。S-5 には、独立に失敗しうる未知が 3 つ在る。寿命と content の上の手順、Editor で作る Scene と見え方、Player の build である。1 本にすると、どれが止めたかを分けられない。

入れ替えの手順そのものは、SS-3 で Scene System の契約の上へ移してある（`SessionSeasonController`）。S-5 が新しく足すのは次の 3 つである。

- 製品の経路で Spring のほかの季節を出す事。今の製品の code が要求する季節は Spring だけで、Summer・Autumn・Winter の Scene は製品の経路で 1 度も載っていない
- 失敗から戻る段を持つ手順を、Game が公開の契約の上に書く事（D-5）
- 入れ替えを隠す場所

**A0 の答え: 四季は 1 つの revision に入れる。** 宣言は `all-full` を使う。季節は、その revision の中の単位（`Season_<季節>`）である。別々に build した purpose build を複数登録して四季を揃える形は採らない。理由:

- 4 つの季節は、Session・Player・HUD などの共通の Scene を共有する。別々に build した物を混ぜると、共通の部分の版が季節ごとにずれうる。1 つの revision なら、ずれが構造として起きない
- [Play と Content 解決の program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) は、目的別の build 同士を同時に登録する混ぜ方を主にしない、と決めている（共通の asset の実体が増え、重複と解除の寿命を決められない）。四季のために例外を足さない
- 単位に分けた revision では、取得と登録は単位ごとである。「四季を 1 つの revision に入れる」は「四季を先に全部落とす」と同じではない。今の単位の起動は Title で全部の単位を待つ。これを季節ごとに遅らせるかは S4-5 が持つ問いで、どちらでも S-5 の手順は変わらない（落とせなかった季節は、Ready に達しない季節として戻る）
- `spring-full` のような、季節を絞った宣言は残す。制作の checkout と、W-6（含まれない季節は明示失敗）の確認に使う

**S-5-2 の A0 で固定しておく事**（A1 は S-5-1 のマージの後に、この上に書く）:

- Tunnel は `InGameSession` の必須の子（`NecessaryAlways`）で、`InGameScene` の単位に入る。季節に依らない Scene なので、どの宣言にも入る
- 位置は、谷の AABB から 550m 以上の外。線が南東へ抜けた先（`(8,1)` の東の延長、x が 2800 以上、z は 375 の辺り）を第一の候補にする。線の続きとして読め、北西の源流から最も遠い。地形との納まりは A1 で Editor を開いて決める
- 扉は入口と出口の両方を閉じる。トンネルの中から谷が見える開口を作らない
- trigger は、`MajorEventStartTrigger` と同じく、Session の internal の口へ通過を要求するだけである。トンネルの Scene は通過の結果を写しから読み、扉と表示を動かす。扉の面（閉じる・結果つきで開く）は、使い手が在る S-5-2 で足す
- 途中の Scene が居る間、Update の活性化の gate は閉じていて、新しく登録した更新の要素は動き始めない（[Architecture §05](../../unity/Assets/Docs/Architecture/05-scene.md) の `HasSceneInTransition`）。扉と表示の更新は、通過の受理より前に動いている物だけで書く
- Scene は Editor で作る。YAML を手で書かない

**S-5 が Scene System の後続へ渡す物:** S-5-1 の計画の読解では、通過は K4 と「見限りの公開面」のどちらの使い手にもならない。content の取得は有限の時間で失敗に決着し、解放を遅らせる要求も無い。足りないのは寿命の契約ではなく、その上の層である。Framework の遷移の層（`ISceneTransitions`）は行き先を名前だけで出し、結果に依らず表示を閉じるので、親の個体の下の枝の入れ替えに使えない。枝を指す遷移を Framework に入れるかは、S-5-1 と S-5-2 が済んで、公開の契約の上の手順が製品に 2 つ並んでから、その 2 つを比べて決める。

### S-9 — Streaming の計測と観測

計画・スライス列・終了条件は [STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md) が持つ（owner 採用 2026-12-01）。本書は世界の側の条件だけを持つ。

- S-9 は S-5・S-8a を待たない。S-8b〜d も S-9 を待たない。
- 初回の Spring 参照経路は背の北縁を候補にする。これは現在の軽い workload における経路・観測の実証で、各季節の制作状態を固定しない。
- 測定時には content と候補・volume・経路を記録し、比較時だけ同じ条件を揃える。条件が異なる場合は別 workload として扱う。
- 演奏レイヤなどで payload・依存・常駐の特性が変わった時点（S-8a、S-8b〜d）で、同じ参照経路と記録の契約で Player の frame・memory・ロードの分布を取り直す（program §5）。
- Megacity は大きな workload の証拠であり、OSM の性能を代弁しない。

**S-4b で既存 16 セルは全廃済み。** 谷は新規生成し、移送も座標補正も行わなかった。
`move_asset` も `set_transform` によるワールド Δ も、破壊経路 3 に旧 12 枚を任せる手順も使っていない。
旧 `Cell_0_0`（南辺の手編集）を `Spring_Cell_0_4` へ移して昇格する案は採らなかった。源流 `(0,4)` は新規 Generated。stamp で生存を見ていない。当時の y=4 行の昇格禁止は PR #233 の方針更新で外す（§4）。

M-1〜M-4 の移行中は旧 16 枚を動かさず、S-4b で全廃した。

S-4b の一時 `CellPopulationPlan` は target identity の集合で削除対象を決めた。旧南辺4枚を含む16枚は明示ワイプし、修飾付き identity の生成後に plan / policy / generator を撤去した。S-4c 以降で復活させない。

実施記録:

1. M-1〜M-4 の受入が現行 4×4 で通っていること（完了済み）
2. 旧 `HandAuthored` 4 枚を含む `Cell_*` / `Environment_*` を明示ワイプ
3. 南辺4座標を持っていた旧 policy を生成前に解消
4. 修飾付き identity の四季アセットを一回生成
5. 全件 Generated を確認後、一時生成器と policy を撤去。昇格は S-8a

旧 `CellAuthoringPolicy.HandAuthoredCells`、`WorldCellStreamingSliceCreator.EnvironmentSproutCells`、`HandEditProbe.TargetCells` は一時生成器とともに撤去済み。南辺4座標の旧ハードコードを S-4c 以降の入力にしない。

**S-4b で名前文法を外した口:**

- `SessionWorldStreamingDriver`: active Season から渡された候補集合を駆動する。`GameSceneFactory` / `CellScene` の結線は S-4a で `StreamByDistance` / `Parent` へ移し、`EnvironmentIdentity` は削除済み
- R-3 は M-3 で `SceneResource.StreamByDistance` の検査へ移行済み。S-4b の SceneResource に候補フラグを設定し、修飾付き identity でもガードを維持した

スポーン: `WorldCellCatalog.SpawnPosition` は S-4b で春の源流 `(0,4)` 中心へ移行済み。

**Catalog / Driver（SampleGame 側）:** 谷は矩形 1 つ `{ origin=(0,0), size=(9,6) }`。局所54セルは制作座標であり、距離政策の入力ではない。
**距離政策の候補は identity、体積は AABB**（[§34](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md)）。Catalog の矩形・格子列挙を desired にしない。
アクティブ季節が候補集合を決める。FW に季節語を出さない。
S-4b で Season_* 4ノードが `World` を置き換え、全セルに Environment を配置済み。生成器は撤去済みである。

**テスト:** 既存 WSC / MultiFocus / 統合に加え、Season 起動・切替・companion の寿命境界を残す。撤去済み生成器のテストは復活させない。
入力は完了済み M-1〜M-4 の identity／体積契約に追随させる（現況は `STREAMING_CURRENT_SPEC.md`）。
旧 T-A（矩形間空隙ガード）の本番 assert は不要（本番は単一矩形 × 共有座標）。フィクスチャとしては残してよい。
テストで `Task.Delay` / `Thread.Sleep` 禁止。全件実行は Phase C。実装者は「実装完了。テスト未実行」と報告する。

---

（§7 / §8 は欠番。スライス番号の S-8 と節番号を混同しない。「スライス S-8a」は春の演奏レイヤ。次は §9。）

## 9. スケール（Mを採用・S-4bで生成済み）

次の表は2026-08-29の比較時点の概算であり、現在のScene総数や再実行手順ではない。値は履歴として保持する。

| 案 | 季節寸法 | 総セル | 長軸横断 (42 m/s) | `.unity` Cell+Env | 生成器のシーン開閉（目安） |
|---|---|---:|---:|---:|---:|
| S | 6×4 | 96 | 36s | 192 | ~192 |
| **M** | **9×6** | **216** | **54s** | **432** | **~432**（生成器 2 回ならその倍） |
| L | 12×8 | 384 | 71s | 768 | ~768 |

旧 4×4 は Cell 16 + Environment 4 + World ほかで `.unity` 20 枚前後だった。S-4b 当時の基本生成結果は 9×6×4、652 Scene。
`SceneResourceMap.asset` は 1 ファイルの平坦リストで、M ではエントリが数百になる（R-6 の構造衝突）。

現在は S-4 で固定した9×6×4を生成済みで（[STREAMING_CURRENT_SPEC.md](../streaming/STREAMING_CURRENT_SPEC.md)）、一時生成器は撤去済みである。S-4bの基本652 Sceneは当時の生成結果で、後続の職種Scene追加後の総数ではない。生成時間による縮小判定や旧生成器の再実行を後続の受け入れ条件に戻さない。寸法変更や再生成が必要ならN-8の新しい制作スライスで判断する。

---

## 10. 受入条件（プログラム全体）

| # | 条件 | 判定 |
|---|---|---|
| W-1 | FW に季節の語彙が無い | `unity/Assets/OneStarMaker/` を `Season\|Spring\|Summer\|Autumn\|Winter\|季節` で grep → 0 件 |
| W-2 | identity 重複 0 | SceneResourceMap 生成時の Duplicate 警告 0 |
| W-3 | 遷移の排他 | 旧季節の `Remove` の戻り → 新季節 Add。重畳 0。同時に Stable な `Season_*` は 1 つ。desired が完全に入れ替わる。S-5-1 の AC1・AC13 |
| W-4 | 編集が消えない | **判定方法未決・未達。** 昇格済みの演奏レイヤとEnvironment増加分を全て保護する要求は維持する。旧「生成器2回＋stamp全生存」はN-8の撤去により実行不能。S-8a Phase Aで対象・前後比較・成功条件を固定するまで、合格にも免除にも扱わない |
| W-5 | 単独ビルド | 選んだ contentSet の再 build が別 identity の公開 directory を書き換えない。グループ単位ハッシュ不変は主張しない |
| W-6 | 取得済み content からの実行 | 検証済み installed revision だけを登録。欠損はリモートカタログで埋めない。含まれない季節は明示失敗し、出発した季節へ戻る（S-5-1 の AC2・AC13 / D-5） |
| W-7 | 品質バー | §2 の 4 項目を人が目視（自動化しない）。S-8a 時点では春について見る。全変奏は S-8d |
| W-8 | 計測 | [STREAMING_S9_PROGRAM.md](STREAMING_S9_PROGRAM.md) §6 の終了条件のうち「ゲームの評価」を含む 5 種類を満たす。W-8 は S-9 の基盤を使う SampleGame の側の条件で、S-9 の完了は W-8 を待たない（program §6 は「ゲームの評価」を S-9 の完了条件から外している）。構造の不変条件は合否、参照条件の特性値は条件を添えた記録、§21 の A-1・A-2 は Player の段で SampleGame が宣言した予算で判定し、A-3〜A-5 は構造の不変条件で判定する。参照 workload の条件を manifest に残し、S-9-7 の判断記録がある |
| W-9 | 空間の口 | 完了済み M-1〜M-4 の境界を維持し、名前から座標を復元して desired を組んでいない。修飾付き候補にも R-3 が効く |

レビュー時の grep: `?.` / `??` / `is null` / `ReferenceEquals`（破棄されうる `UnityEngine.Object` 対象）。

---

## 11. 未決事項と解決済みの前提

| # | 論点 | 決定時期 |
|---|---|---|
| N-1 | **解決済み:** Sessionの初回Spring Ensureと`WorldCellCatalog.SpawnPosition`の`(0,4)`移行はS-4bで実装済み。Tunnel遷移演出はS-5-2に残る | S-4b。現況はSTREAMING_CURRENT_SPEC |
| N-2 | **解決済み:** SeasonLightingSceneがLoad時にleaseを取得し、Unity sinkがLight / RenderSettingsへ適用する。Unload時に解放・baseline復元する | S-4c。Architecture §24 §9.1 |
| N-3 | トンネルの内装と、入れ替えが見えない事の目視（距離条件と扉は §5・§6 で固定済み）。滞在時間は合否にしない。所要は条件を添えた記録に留める | S-5-2 |
| N-4 | Environment を距離政策の候補にしないこと（CCS: 距離の単位は Cell）。子は親 Stable 後の明示 Add のまま | 現状仕様で確認済み。S-4 でも維持する |
| N-5 | 第三声部（照明職 `*_Lighting_*.unity`）を標準装備にするか | 全Cellへの標準装備はS-8までに発注者判断。S-4cは代表2 Cellに追加済みであり、未実装扱いにも全域採用扱いにもしない |
| N-6 | `unityyamlmerge` ドライバ設定（前提条件ではない） | 任意 |
| N-7 | ~~AABB の置き場~~ **決定済み（M-1）: `SceneResource` 直下**（`_volume` ＋ `_streamByDistance`）。値は生成器が格子定数から焼くのではなく、Editor がシーン保存フックと全件メニューで `.unity` から自動計算する | [STREAMING_CURRENT_SPEC.md](../streaming/STREAMING_CURRENT_SPEC.md) に harvest 済み |
| N-8 | **解決済み:** S-4b の生成器と制作 policy は生成後に撤去した。実証項目として復活させない。将来の一括生成は新しい制作スライスで扱う | S-4b |
| N-9 | **解決済み（S-4d3）:** 体積収集は全 `Renderer`（`includeInactive: true`）のまま。VFX Scene 2 件の作成・保存の前後で Cell 216 件の体積は完全一致し、除外規約は作らなかった（保存時の `VFXRenderer` は bounds の寸法が 0 で収集から落ちる）。Cell VFX の描画 bounds は親 Cell の体積の内側に収める authoring 規約（[Streaming 現状仕様](../streaming/STREAMING_CURRENT_SPEC.md)）。Particle / 無効デバッグメッシュで中心が跳ね得ることは変わらない | — |
| N-10 | `WorldStreamingController.Candidates` 差し替え口。候補集合は丸ごと作り直す型。現行はSeason枝ごとにdriver / 候補集合を作り直す。in-flightを保持した集合差し替えは未実装の拡張案であり、自動的に追加しない | 必要性が出たスライスのPhase A |

W-4の未決はこの項目だけを保留する。日常のWorld Workspace編集・保存・content再buildを対象に保護を実証するか、一括生成自体が再び必要でN-8の新規制作スライスを先行させるかを所有者が裁定する。ここではいずれも採用しない。昇格対象・非昇格コリドー・編集保護要求を緩和しない。

---

## 12. harvest 方針（§33 本文は今は書き換えない。期限を混ぜない）

空間契約は [§34](../../unity/Assets/Docs/Architecture/34-ondemand-spatial-policy.md) へ移した。S-3 実測は [STREAMING_CURRENT_SPEC.md](../streaming/STREAMING_CURRENT_SPEC.md) へ移した。`SCENE_WORLD_BOUNDS.md` と `SEASON_LEVELS_IMPLEMENTATION.md` は git 履歴に残し、本文は復活させない。

§33 本文の世界構図に関する harvest は S-4 で行う。空間移行 M-1〜M-4 の現況は公開面へ harvest 済み:

- §33 D-1: 空隙配置 → 同座標 + 候補集合の排他 + §34。identity 文法を FW 契約にしない
- §33 D-6 / §5 表: 季節↔動詞・季節別 policy → §4 の検証マトリクスと 2 段 policy
- §33 §7: 空隙の幾何 → §3.3 / §5
- §33 §8: シーン木の identity 例を修飾付きフォルダ名へ（FW は読まない、と注記）
- `pwsh tools/docs-audit.ps1` を通す

移行 M-1〜M-4 の HANDOFF と横断計画は、実装値を現状仕様へ移したうえで削除済み。
本書は全スライス harvest 後に `git rm`。
