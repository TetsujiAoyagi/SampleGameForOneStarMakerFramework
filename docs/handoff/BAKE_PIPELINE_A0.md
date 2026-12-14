# 制作データから実行用データを作る工程をどこで管理するか

> **A0 調査・設計提案。未採用。** 2026-12-13〜14（日本時間）。実装の開始、公開 API、保存形式、既存 program の改訂、凍結を指示しない。例の識別子とコマンドは、現行と明記したもの以外は説明用。 第2稿。初稿の診断中心案を見直し、工程を追加する人の実装量と、生成者から利用者へ渡せる物を評価に加えた。**2026-12-14 に A0 を閉じた。案 C は推奨仮説から比較候補へ戻し、採用していない**（§1、第13章の冒頭）。次は S2 → S1 の調査スパイク。

- type は research。owner は root。対象は `codex/bake-pipeline-a0`、調査基準は [develop 6471f103](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/tree/6471f103c2e8180c57a6a371dc560a2ee85ef55f)（#284 取込後）。implementation head は未固定。
- 期限案は S1・S2 の後に次の具体的な生成工程を計画して再評価した時点、または 2027-03-31。採用分の引渡し先はその計画。実証後の harvest 候補は該当する Unity の制作手順、Architecture §18 と §35。現行文書には移していない。
- 読み方は、判断に §1、実例に §2〜4、既存境界と Unity に §5〜6、案と判定規則に §7〜11、着手判断に §12〜14。**確認** は明記したソース・記録の範囲、**推定** はそこからの推論、**提案** は将来の選択肢、**要実測** はまだ観測していないことを指す。

## 第1章　提案の要点

**Bake を一つ追加するたびに、担当者が対象一覧・差分検出・採用履歴・受取手順・Build 前検査まで作り直す費用を減らせるか。** 同時に、生成しない担当者が版を選ぶだけで、目的に合う物を入手できるか。この二つを投資判断の軸にする。

**第2稿が検討した分担（案 C の形。採用していない）**　Game は「どの条件で何を読み、どこまで書き、どうなれば正しいか」を決め、Unity や外部ツールを使う。OSM はその条件で列挙・比較できる範囲を引き受け、既存の供給経路に対応付ける。Game が独自に列挙する必要があっても、以後の検査や操作画面は共用できる。

**案 C は比較候補の一つで、採用していない**。第2稿は §7 の案 C（薄い共通工程・成果物管理）を推奨仮説にしたが、[第三のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/287#issuecomment-7681614677)と[方針の更新](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/287#issuecomment-7681958946)を受けて推奨から外した。§4 の 8 → 4 工程は Lighting 固有の操作を自動化した場合の試算で、共通実行器を持たない C の効果ではない。既存 Built の再生は今の配信で成立し、FBX を commit して原本を省く効果は通常の運用で成立するので、C の削減分に数えない。§7 の C-3〜C-5 の「導入後」に書いた受取の利点も同じで、C の効果として数えない。比較には「Git を入力の台帳にする」形（§7 の表の後）が抜けていた。**今の判断は設計まで**。次は、Git と既存ツールだけでどこまで答えられるかを測る S2、再生成時の書込みと参照を測る S1 の順の調査スパイク（第13章の冒頭）。どちらの結果も C の採用・否定の十分条件にしない。実在する異種 2 工程の総人時で、Git ＋個別手順と B の低い方を下回らなければ C は採らない。

**今回の判断を左右した事実**　手元の配布記録では、代表 Lighting の 7 root が同じ 19 資産を参照していた。共有材質は 112 root に届く。どちらの数も計算のやり直し回数には変換できない。もう一つ、Unity 外で使った DCC 原本は、この一覧に入る保証が無い。二つの方向で過不足があるため、どの生成処理が何を読んだかを、その処理が説明できるようにする。

**適用範囲**　ScriptedImporter が依存を網羅でき、別環境で制作履歴を照合する必要が無ければ案 A で終える。逆に、操作が既に一押しでも、別工程の追加や原本を持たない担当者への受渡しのたびにツール開発が要るなら案 C の検討価値がある。

| 利用者 | 解きたい判断 | 成功の見分け方 |
|---|---|---|
| 生成工程を追加するゲームエンジニア | どのコードと試験が個別に必要か | 別の工程を追加しても共通側を変更せず、画面・取得・版照合・異常系試験の重複が減る |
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

### 3.3 制作用ファイルを選んで渡せるか

**確認した範囲**　上の 38 件を例に、調査基準の Git tree 全 8,413 path へ [sparse-checkout の cone 規則](https://git-scm.com/docs/git-sparse-checkout) を適用した。ディレクトリ配下に加えて祖先直下のファイルも選ばれる。作業ツリーの切替、ネットワーク転送、欠けた状態での Unity 起動はしていない。

| 指定ディレクトリ | 選択 path 総数 | Spring 配下 | 38 件のうち | 代表 Scene |
|---|---:|---:|---:|---:|
| 出力先 1 個 | 94 | 33 | 24 | 1 / 7 |
| 末端 6 個 | 182 | 119 | 38 | 7 / 7 |
| 38 件の直上すべて、10 個 | 889 | 826 | 38 | 7 / 7 |

**再計算方法**（Git 2.56.1.windows.1、LFS 3.8.1）

1. §3.1 の 7 Scene、設定 1、出力 10 と §3.2 の材質 1 に各 .meta を加えて比較集合を作る。過去の manifest が無くてもこの列挙で表の選択数を追試できる。
2. `S = unity/Assets/SampleGame/InGame/InGameSession/Seasons`、`G = S/Spring` として repo 相対 path を 1 行ずつ展開する。1 個は `G/Spring_Lighting/Spring_Lighting`。6 個はこれに `S/Materials` と `G/Cells/Spring_Cell_{x}_2/Spring_{role}_{x}_2`（x は 4, 5、role は Environment, Lighting）を追加。10 個ではさらに G とその直下の Spring_Lighting、Cells 下の二つの該当 Cell ディレクトリを足す。
3. `git ls-tree -r --name-only 6471f103` の全行を `git sparse-checkout check-rules --cone --rules-file <規則ファイル>` に標準入力で渡し、結果と比較集合の積を数える。出力先だけの 24 件は出力 20、Season Lighting Scene と設定の各 2 件。画像だけでは Scene 参照を引き渡せない。
4. `git lfs ls-files --name-only 6471f103` と比較集合の積は画像 9 件。[属性](../../.gitattributes)と `git show 6471f103:<path>` の pointer を確認。手元で展開済みの 9 / 9 が oid の SHA-256 と size に一致し、計 1,133,701 bytes。[fetch の include](https://github.com/git-lfs/git-lfs/blob/main/docs/man/git-lfs-fetch.adoc) は LFS object の取得範囲を選び、[checkout](https://github.com/git-lfs/git-lfs/blob/main/docs/man/git-lfs-checkout.adoc) は手元の object を展開する。pointer だけでは使えない。

**限界**　この表はファイル選択の差を示す。通常 Git の object 取得、LFS の自動展開と既存 cache、フォルダの .meta、コードや map、import に必要な追加物まで含む転送量・起動条件・最小集合は別に測る。38 件は当時の root から見えた範囲。全体を焼くための入力一覧にも、新しい Build の十分条件にもならない（§11.2）。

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

**反復作業の見積りは 8 → 4、4 工程減**。これは右列の②で左②〜⑥を自動実行できた場合の、Lighting 固有の操作の自動化による試算である。共通実行器を持たない案 C だけでは減らない（§1）。自動化される 5 工程の代わりに生成指示が 1 工程増える。旧手順の「Full を先に開く」と 7 件列挙を重複して開く意味には読まない。[Lighting の選択](../../unity/Assets/SampleGame/DependOnAll/Editor/WorldAuthoring/WorldWorkspaceSelection.cs)は Cell、Environment、Season Lighting、任意の Cell Lighting の順で最大 4 件。[Open](../../unity/Assets/SampleGame/DependOnAll/Editor/WorldAuthoring/WorldWorkspaceSceneOpener.cs) は先頭が Single。2 回押すと最初の組が残らない。手で補うなら 4 件からもう一方の 3 件を Additive で追加する。これを忘れる事故、同名 Whitebox の誤選択、8 件目の混入、画像だけの引渡しを防ぐのが狙い。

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

**複数例で確認できる要求** は、入力範囲を決める主体、変更を検出する根拠、書込み先の所有者、結果を採ってよい時点を説明できること。**共通の登録 API・出力形式・タスク実行器が必要との実証は無い**。体積は既存 hook、Generate は既存ボタンに残す。Lighting と外部 DCC を並べただけで共通の実装契約を確定しない。 その上で、繰り返し書く処理を減らす案を §7 で具体化する。

### 5.3 既存計画との順序

- [四季](SEASON_WORLD_DESIGN.md)と [S-9](STREAMING_S9_PROGRAM.md) はそれぞれ制作実証とテレメトリの計画。全 Cell への展開や性能計測を Bake 採否の条件にしない。
- [HLOD](HLOD_PROGRAM.md) は Gate 0 の問題観測、Gate 1 の半径・LOD・独立した遠景等との比較の後に必要性を判断。[resident pilot](HLOD_RESIDENT_PILOT.md) は手製 proxy 1 と常駐 2 群の未承認候補。自動簡略化、baker、RenderWorld / BRG の契約は前提にできない。
- [Play の上位計画](PLAY_CONTENT_RESOLUTION_PROGRAM.md) と [cache 戦略](CONTENT_CACHE_STRATEGY.md) の実装済み部分を使う。[S5 revision 4.1](EDITOR_WORKFLOW_PROGRAM.md) は採用済み。a の record、b の host 境界、c の表示・操作、d の移設と公開、e の pin と hook に新要件を混ぜない。Bake の診断は別表示から始める。[BuildSystem の独立](ASSET_BUILDSYSTEM_INDEPENDENCE.md)・[単独入口](BUILDSYSTEM_STANDALONE_ENTRY.md)の順序も変えない。
- Storage program は保留項目つき完了。別 PC 委譲の構想だけで再開しない。

**open PR の確認**　GitHub の一覧・本文・変更ファイルを確認。本提案を除く調査対象 7 件が develop 向け Draft。いずれも採用済み動作として扱っていない。

| PR と確認時の head | 影響 |
|---|---|
| [#286](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/286) `2a374596` | LAN 別 PC 取得、ContentArtifactSource の変更と検証中の経路。別 PC の生成依頼・制作物採用を保証しない |
| [#276](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/276) `725f4fc9` | Play 直後の reload と統合の調査は保留。Play から重い処理や reload を誘発させない |
| [#264](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/264) `ca78a49c` | 複数 graph の Generate 時の閉路検出。制作上の生成依存まで SceneGraph に運ばない |
| [#285](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/285) `9687cf8f`・[#282](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/282) `227386f3` | Scene 操作の個体寿命、外部設計評価。Runtime の終了契約に依存しない |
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


## 第7章　新しい Bake を追加する人から見た四案

§2 の駅で階段 B を変えた。経路担当は何を作り直し、原本を持たない人に何を渡せるか。コード・設定・CLI は現行と明記した箇所以外すべて疑似例。比較するのは各案を実現した場合の分担であり、API の凍結ではない。

| 比較軸 | A　個別完結 | B　Build 選択と診断だけ共通化 | C　薄い共通工程・成果物管理 | D　独立した全面管理 |
|---|---|---|---|---|
| 新規工程の担当が書く物 | Unity 設定、手順。必要ならツール一式 | 左に加え入力・履歴収集と照合用の変換 | 既存設定への参照、条件、書込み範囲、固有の起動・検査・許容判断 | 管理基盤に適合する実行単位、環境、保存、再開・回復処理 |
| B の変更を検出 | 担当者が判断 | Build 前の診断で対象 root と影響を突合 | Build 外でも宣言を再評価。歩行者用を示し、同条件の採用版を先に検索 | 左に加え上流から実行を計画、資源や待ち行列も管理 |
| 再生成・失敗 | ツールごとに操作・復旧 | 同左。診断は実行しない | 共通の試行・差分・採用管理。実際の処理・取消はツール別 | 基盤が実行状態を保持。native 処理の安全性は依然個別 |
| 制作用を別の人に渡す | 手順書と VCS | 取得した組を検査。検索・取得・採用は個別 | 採用した出力組から VCS / LFS の必要集合を示し、検証を共用 | 委譲先で作った出力まで同じ管理下に置く |
| 完成済みの版で Play | 既存の選択と配信 | 左に生成根拠の診断を追加 | 左に受取操作と不足分の担当案内を追加 | 同左。実行制御を増やしても受取側の証拠は増えない |
| 費用・適用条件 | 初期小。単発や標準 Import に適する | 小〜中。生成・受渡しが既に整っている場合 | 中。複数の Game ツールが同じ操作、記録、引渡しを保守する場合 | 大。複数の実行環境を継続運用する費用を回収できる場合 |

**C を先に反証したい理由**　B は成果物が届いた後の判断を助けるが、担当ごとの取得画面や版の取り違え防止を残す。C の利益は、Build から独立に「どの組を誰から、どう入手すれば済むか」まで一度の開発で提供できる点にある。D の実行管理を持たずにこの差を出せるかを試す。C が callback 呼出しとログだけに縮み、Game が毎回集合差分・受渡し・画面を作るなら、B に対する追加費用を正当化できない。

**比較に加える形　Git を入力の台帳にする**　工程ごとに Game が入力の pathspec、出力の pathspec、起動コマンドを書き、記録は採用した commit 1 つにする。古いかの判定は、採用 commit と対象の版の tree の比較で行う。入力兼出力の Scene（§8）、部分 checkout の未取得（§9）、前回の一覧に無い新しい入力（§9.1）の一部は、この形なら独自の記録なしで答えられる見込みがある。足りない候補は Git の外の原本、未 commit の編集、環境の差である。この形を A / B / C と並べて比べ、どこまで答えられるかを S2（第13章の冒頭）で測る。Git を Framework の必須依存にする提案ではない。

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

### B　Game が記録し、既存 Build の選択に照合する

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

この案では `Inspect` の中身である入力再列挙、前後の記録、取得と受渡しの UI は各 Game が用意する。既存 Build の準備前に欠けた生成先を検出し、選択後に対象と用途別の判断を照合する部分だけが共通化の候補。準備が失敗すれば元の理由を残す。利用者は「変更影響を確認」→ 必要な工程だけ既存ツールで作成・採用 → 通常の Build と進む。検査から Bake は始めない。

**なぜ BuildPlan・Snapshot・Manifest の欄追加から始めないか。** 選択されない入力からも影が落ちる。生成して初めて root が現れる。Build は計算が終わった状態しか見ない。そこで、選択前の Game の設定と成功記録を入口にし、選択後の対象絞り込みに plan と snapshot を使う。最初は手元に置いた版別の記録を読み、配送契約は増やさない。既存の sourceClosure だけで足りる確認には追加記録を要求しない。

### C　生成の中身は個別に、工程と成果物の扱いは共通にする（設計候補）

#### C-1　何を一度だけ開発するか

| 責務 | 現状・再利用先 | OSM が引き取る処理の候補 | Game が決める意味・残る実装 | 未解決・止める条件 |
|---|---|---|---|---|
| 入力・探索範囲 | Unity 設定、Game の制作台帳、AssetDatabase、版管理の path 一覧 | 明示された台帳・ディレクトリ・参照を固定版で列挙。対象条件を適用し役割、順序、ID、実効設定と新旧集合差を保存 | 母集合、対象条件、完全と言える根拠。固有形式や非公開依存は読み手を追加 | 部分 checkout しか見えず候補の追加を検出不能なら Unknown |
| 必要性・順序 | §5 の hash、plan・snapshot、過去の採用情報 | 全対象を表示し §9 の比較、明示した直接の上流が未確定なら先に提示、確定後に再比較 | 何の結果を何に使うか、変更を無視できる条件と環境互換性 | 再帰的に勝手に実行しない。循環と書込み衝突を表示 |
| 検索・取得 | VCS / LFS、既存 Content の選択・取得・照合 | 同一条件の採用履歴を検索、必要な版・不足 path・容量・担当・取得方法を提示。選んだ出力一式を検証 | 制作用か実行用か、出力の交換単位、所有者、必要な参照 | 取得不能、出所不明、別版混在、未保存編集への上書きは停止 |
| 準備・試行・終了 | [Harness](../../tools/Harness/README.md) の隔離・lease・終了確認の知見、Unity と各 CLI | 固定入力と環境の事前点検、試行 ID、許容書込みと実差分、期限・ログ・中断記録、採用前再照合 | 実際の起動・完了・取消判定、必要ライセンス、出力先の制約、固有の後始末 | 強制終了や終了不明は隔離。安全に完了検出できなければ手動経路だけ |
| 検査・採用 | VCS レビュー、Unity 再読込、既存 Build の前後検査 | ファイル・.meta・参照先一覧と採用組の照合、想定外差分、採否、版間の対応を記録 | 正しい出力形状、参照の意味、画質・通行・骨格の合否基準、許す削除 | 内容の意味、非公開の native 参照、視覚等価性は個別検査が必要 |
| 操作と支援 | Game ごとのメニュー、既存 batch。[DebugStudio CLI](../../tools/DebugStudio/src/DebugStudio.Cli/README.md) は保存済み telemetry の抽出・比較に使える | 同じ判定結果から対象一覧、差分、必要な次の操作、失敗理由を UI と CLI に出す | 操作の名称、担当、禁止操作、プレビュー表示など固有の追加情報 | 現行 capture から採用記録は復元できない。DebugStudio 必須にしない |
| Build / Play | §5 の Selection、Overlay、Artifact Storage と Delivery | 選択 root と出力組を結び、§10 の用途別許容判断へ同じ根拠を返す | consumer と必須用途の指定、旧版で確認してよい内容 | 実際の供給先が読めなければ保証不可。既存の拒否を緩めない |

[Scenario.psm1](../../tools/Harness/Scenario.psm1) は専用の detached checkout を事前確認し、試験用の変更を扱って復元する用途。結果の退避、制作物の採用、sparse / LFS 実体の充足まで任せられるとは限らない。試験時は復元前に生成結果を検査・退避できることが必要。通常制作まで Harness の管理下に入れない。既存 Storage の使える単位は §11.2 に限定する。

#### C-2　同じ操作を成立させるための情報

同じ仕組みで三例を記述した時の Game 側の疑似コード。左辺は議論用の見出し。既存設定への参照と不足する条件だけを書き、起動・検査の中身は C-3〜5 に分けて示す。

```text
# 明示した一組。順序と active を保つ
define("spring.representative", owner=Lighting,
       inputs=ordered(fullSceneGuids) + refs(fullSceneGuids, LightingSettings),
       updates=lightingBindings(fullSceneGuids) + generatedFiles(lightingFolder),
       use=fullRoots, action=manualGI, checks=[assignments, seamAndUnload])

# 同じ母集合、異なる対象。個別の形状を切り出す前の保守的な候補を渡す
for surface in [walkers, carts]:
    define(surface.id, owner=Navigation,
           inputs=stationCatalog.where(floor in coveredFloorsIncludingNeighbors)
                  + surface + surface.buildSettings + upstream(collisionMesh),
           updates=dataAndBinding(surface), use=stationNavigation,
           action=bakeSurface, checks=[agentBinding, routesByAgent])

# 全行を再評価し、上流の rig を共有する衣装にも変更を届ける
for row in costumeCatalog:
    define(row.id, owner=Character,
           inputs=[row.source, upstream(row.rig), row.links, preset, exporter],
           updates=[row.fbx], use=row.prefab,
           action=exportWithBlender, checks=[skeleton, unityReimport])
```

定義の展開時に使う台帳も比較対象。たとえば rig R を参照する衣装が 2 着から 3 着になれば、旧版に載っていない 3 着目も表示する。上の `updates` は書込みを許せる最大範囲で、実際の変更と削除の妥当性は別に確認する。Unity 専用の読み取り、外部プロセスの起動、VCS への操作を一つの基底クラスに集めない。

1. **対象を調べる**　`plan <対象> --against <入力版>`。共通側が宣言された母集合をその版で読み直し、各対象に条件を適用する。台帳自体と条件の版も比較し、前回リスト外の追加、除外、未取得を表示する。旧採用組からの逆引きだけには頼らない。Unity が公開しない依存は、全 Scene・設定等をまとめた広い入力を Game が保証できる場合だけ比較する。
2. **既存版を先に探す**　`find <対象> --for <入力版>`。対象、入力、上流、実効設定、処理版、環境から候補を絞る。初期なら指定されたレビュー済み記録の列挙でよい。書換え対象は §8 の採用後一致も見る。複数解なら承認した出力組を人が選ぶ。入力確定に足りない物、生成を省ける物、取得し直す物を分ける。
3. **必要な時だけ作る**　`run <対象> --input <固定版>`。共通側は許された場所と環境を点検し試行を開始。Game の手動手順、Unity 操作または外部プロセスに渡す。開始拒否・失敗・取消・完了不明を別に記録し、前回成功を維持する。`verify <試行>` で共通の差分検査と固有検査の両方を要求する。
4. **採用と受取**　`adopt <試行> --onto <適用先>` は適用先の事前値が一致した一式だけをレビューへ出す。承認された変更の版を固定する。受取側の `get <採用版> --use build-input` は §11.2 の制作用、`get <Content版> --use play` は配布用を案内する。候補を見せるだけ、利用者が取得、取得後の検証を切り分け、検査に失敗したら必要な処理と担当へ戻す。

一覧画面で同じ対象を選ぶ場合も上の判断は共通。CLI で使えるのは当該ツールで裏付けた操作だけ。例えば手動完了を必要とする例は無人時に「自動実行不可、担当へ」を返す。常駐サービスは不要。

#### C-3　Lighting を追加する場合（現行の実物、共通化後は仮説）

**導入前**　§4 の 8 工程。自動化する人は、対象の組立、余分な Scene の検出から差分画面、失敗時の保護、版と配布先の照合まで別途用意する。現行の World Workspace と Unity の生成操作はそのまま使える。

```text
対象     spring.representative  担当 Lighting
入力     Game の固定した Full 7 GUID を役割順に 1 組指定。active は別に指定
設定     各 Scene から参照先 LightingSettings と実効値を読む。別表に数値を複製しない
更新     指定 Scene の照明参照、当該生成先の LDA・lightmap・probe と .meta
利用先   7 root の該当表現。照明検収では必須
操作     plan spring.representative --against edit42 → find → 該当なしなら明示生成
```

- **Game の仕事**　7 GUID を path に解決した結果を Full の制作条件と照合し、重複・不足・余分な Scene、設定の食違い、GI フラグ、太陽・LocalFill の配置を検査。active と順は実測後に固定する。APV が対象の別ゲームなら所属は Baking Set から取得。ここでは通常の Lighting を扱う。
- **起動と検査**　隔離した Editor で意図しない生成が始まらないことを確認し、先頭を Single、残りを Additive で開く。指定 active と実際の open 集合を再確認して Generate Lighting。完了確認後に対象だけを保存する。取消や完了不明なら採用不可。Scene 再読込後に各 LightingData の割当と画像、renderer の対応、境界と着脱を検査。保存 hook による祖先 Resource の変更は既定で許可外。実物の変化が必要なら理由を審査し、許可範囲を再設計する。
- **導入後**　共通側が候補の対応と試行前後の差分、許可外書込みを列挙し、レビュー済みの組を引き渡す。非生成者は Built なら編集 Scene なしで確認可能。新規 Build では Scene 参照ごと必要。担当が作る試験は入力組、保存、取消、参照、画質に集中できる。§4 の 4 工程案にはさらに操作の自動化が要る。

#### C-4　Navigation を追加する場合（導入済み API ＋ 仮想の駅）

**導入前**　担当者が対象 Scene を開き Surface ごとに Bake、データと参照を保存、通行を検査する想定。前回の対象外から領域へ移った形状を見つける作業、agent ごとの選択 UI、壊れた結果の除外と受渡しは担当者に残る。調査基準の SampleGame の .unity / .prefab に導入済み NavMeshSurface の script GUID 参照は見つからず、駅の実物を観測したわけではない。

```text
対象     station.walk / station.cart  担当 Navigation
入力     駅の制作台帳で当該階と境界に関わる全 Scene。所有 Scene と Surface 参照
設定     各 Surface から agentTypeID、Volume、transform、layerMask、使用形状、
         modifier 条件、GetBuildSettings() を解決。上流の衝突 Mesh は採用版で固定
更新     対象 Surface の NavMeshData と .meta、所有 Scene の対応参照
利用先   StationNavigation / Full。歩行者用・台車用の経路検収は個別に必須
操作     plan station.walk --against stair-edit → find → 既存版が合えば get、違えば Bake
```

- **Game の仕事**　階・境界から安全な候補範囲を定める。共通側に台帳を再列挙させ、台帳に新設された店舗も候補に含める。移動による領域への侵入は旧範囲外も含む Scene の更新から拾う。台帳で対象外の Scene も寄与し得るなら、台帳を広げるか Unknown。実際の形状収集は Surface に任せる。
- **どこまで絞れるか**　§6 の 2.0.14 では `CollectSources` は非公開。Volume は膨張した範囲を回転込みで変換して収集し、modifier、agent / obstacle 除外、追加 volume、Editor の stage も関わる。単純な矩形との交差や layer だけで依存を切らない。階段が台車に一切寄与しないと保証できた場合だけ歩行者用に限定し、それ以外は両方を候補にして過剰分を測る。
- **起動と検査**　隔離先に対象集合だけを開き、指定 Surface の既存 Bake を使用。自動化候補は `NavMeshAssetManager.StartBakingSurfaces`。進行表示からの取消、`IsSurfaceBaking` が false、正常な新規データの保存を区別する。旧資産の削除は単独所有を示せた場合だけ許す。再読込で他の NavMesh の影響を排除し、対象 agent の filter で入口→改札の [CalculatePath](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AI.NavMesh.CalculatePath.html) が `PathComplete` かを検査。部分経路も true を返し得る。禁止した台車経路、隣接部の接続も別に試す。
- **導入後**　データ単独で消費できる設計なら受取側は衝突形状の原本を省ける。Surface の保存参照を使う場合は所有 Scene とその依存も渡す。共通の対象一覧、履歴、採用と取得を再利用し、Game の試験は境界侵入、agent、取消後の旧版保護、通行に集中する。

#### C-5　Unity Scene を一切使わない衣装 export（外部 API ＋ 仮想データ）

**導入前**　担当者が rig と衣装の版を開き、選択して export、受取側で ModelImporter の結果を検査する想定。rig 更新時の対象抽出、出力名と参照の維持、成功版の検索、再配布を各チームで作ることになる。基準版の Git 追跡下に .blend / .fbx の実例は見つからなかった。以下は [Blender 3.6 の引数](https://docs.blender.org/manual/en/3.6/advanced/command_line/arguments.html) と [FBX export](https://docs.blender.org/api/3.6/bpy.ops.export_scene.html) を使った説明例。採用ツールや検証済み環境を示すものではない。

```text
対象     outfit.coat  担当 Character
入力     衣装台帳から rig R を使う全行を再選択。coat.blend、R の確定版、
         リンク先、export.py、preset、Blender と plugin の版を固定
更新     試行別の coat.fbx のみ。Unity 側で既存 .meta の GUID・import 設定を保護
利用先   衣装 Prefab。骨格適合を製品の必須条件にする
操作     plan outfit.coat --against rig-r2 → find → 明示した外部処理 → verify → adopt
起動例   blender --background coat.blend --python-exit-code 1 --python export.py -- coat.fbx
```

- **Game の仕事**　相対参照を保って隔離し、許可された rig・衣装を指定。実行するスクリプト、preset と tool を信頼できる版に限定。起動側は固定版の一覧を渡す。スクリプト側でロードした外部 library と画像の解決先を照合し、欠け・予定外の参照は失敗。動的に読んだ入力を確定できなければ再利用対象外にする。
- **起動と検査**　スクリプトは対象以外の選択を解除し、指定した armature と mesh だけを選択。骨名・bind pose・単位系を確認して `bpy.ops.export_scene.fbx(filepath=out, use_selection=True, **preset)` を呼び、完了以外は例外にする。共通側が終了・期限・今回出力の有無と hash を検査。取消・部分出力を除外する。Unity 側では同じ相対 path に置き、ModelImporter の結果の骨対応、寸法、材質と参照 Prefab を検査。外部変換の成功と Unity で使える判定を分ける。
- **導入後**　`get coat-v2 --use build-input` で FBX と .meta、必要な材質等を取得。Unity が .blend や専用 plugin を再要求せず、Build の他入力が揃えば、受取側は Blender と rig 原本なしで新しい版を作れる。既存 Content を見るだけなら FBX も不要。Game が保守する試験は外部依存漏れ、選択と export、骨格・再 import。外部 export 単体に Unity process は要らない。

#### C-6　新規工程を追加した時の保守範囲

三例とも、Game が既存の候補一覧、対象条件、上流参照、出力・更新の許可範囲、実行結果、用途別の検査を渡せれば、共通側の変更なしで追加できる想定。UI の対象表示、版の検索、未取得と削除の区別、順序・競合、破損検出、遅れて届いた試行の拒否、取得案内、Build 用途の判定表は一度開発・回帰試験する。各工程には固有試験に加え、実際の出力で共通側へ正しく渡る接続試験が残る。行数を別の設定ファイルに移しただけなら削減に数えない。

**境界を超える例**　将来の HLOD がカメラからの被覆と material 統合で分割を毎回変えるなら、前回の固定出力一覧では交換できない。共同で置換すべき範囲、孤立した旧 proxy の扱い、品質検査を個別に証明できるまで対象外。入力台帳や条件では足りない場合は Game 固有の読み手を足す。毎回共通部の schema や実行状態まで変更する必要が出れば C の反証になる。HLOD、BRG を既成の消費者に数えない。

### D　Build から独立して実行環境と工程全体を管理する

```yaml
# 独立案で必要になり得る情報の例。設定値の正本は Surface
id: station.walk
processor: station-navigation
settings: WalkersSurface
inputDomain: station-geometry-catalog   # 既存の候補台帳を参照
writes: [WalkersData, NavigationSceneReference]
consumedBy: [StationNavigation/Full]
environment: licensed-unity-worker
recovery: discard-attempt-and-recheck-inputs
```

```text
bake inspect station.walk --against source-r17
bake run station.walk --input source-r18 --isolated
bake verify station.walk --result attempt-52 --worker licensed-unity-worker
```

この CLI は存在しない。採用は未変更の入力に対する差分審査の後。明示登録した処理だけ呼び、DCC には Unity 不要の経路を残す。別の出力が必要なら版を指定して先に用意する。初期にこの案を選ぶと、APV や Surface の設定・依存、既存 Build の結果管理を二重に書きがちになる。実行順や委譲に実績が生じた段階で再評価する。

### BakeDefinition 仮説の採否

一つの定義に「予定」「前回観測」「誰がどの版を採ったか」を混ぜると、設定を変更した瞬間に過去の根拠が消える。**入力と所有権は既存の制作設定、観測と履歴は別の成功記録、使う時の厳しさは用途側**に分ける。永続的な論理 ID は同じ作業を指し、processor 版は内容の同一性を判定し、試行 ID は実行を区別する。同じ入力の別解を上書きしない。設定に既に安定 ID があればそれを使う。全 Baker 共通の ScriptableObject、インターフェース、reflection 登録は今回は採らない。 C はこの分割を保ったまま、必要な操作にだけ同じ情報を投影する案である。


## 第8章　何を正本にするか

提案する記録は処理ごとに必要な事実の整理であり、全項目を全処理に要求する schema ではない。

| 事実 | 所有者と置き場所 | 代用しないもの |
|---|---|---|
| 何を作るか、何を読むか | 制作者が管理する Game の設定、Unity の Surface・Baking Set・Scene・外部 export 設定。足りない組合せだけ Game の Editor 用宣言。チームで共有する入力は版管理 | Hierarchy の偶然の開き方、フォルダ全探索、Scene 名の座標 parse |
| 必要な入力の確定 | 個別処理が実行前に解決した一覧。入力の役割、順序の有無、GUID と必要なら local fileID、外部 ID、path、内容・.meta、探索条件、上流出力版 | 現在の GetDependencies だけ、Git head だけ |
| 所有権と配置 | 制作チームが出力先、更新可能な既存資産・参照箇所、削除可否を明示。Unity が置き場所を決めるものは許す範囲と実測一覧を照合 | 書ける場所はすべて所有、出力と同じフォルダなら削除可という推定 |
| 実際の出力 | Unity 資産、更新した Scene、.meta と外部成果物の採用済み集合。初期の Lighting では現在どおり Git / LFS。出力組ごとに path・GUID・依存先・長さ・内容 hash を保持 | Library、キャッシュ命中、一つの画像の存在 |
| どう作ったか | 試行別に作業領域外の Editor 用レポートへ、実行前入力、設定と処理版、環境、出力、前後差分、検査と失敗理由を保存。失敗記録と大きなログは試行側に残し、受取に必要な抜粋を次行へ | 更新中の宣言、失敗した試行を最後の成功へ昇格すること |
| 何をチームが採用したか | 受渡し実証から、出力と同じ変更でレビューする小さな成功記録、または版管理した外部成果物への参照。成功記録自体は入力 hash 外。採用履歴は既存 VCS / CI が持つ | 作成時刻が最新のファイル、履歴のための新 DB |
| 何として配ったか | Content の identity、manifest / index digest は既存配信。Build 側が成功記録の digest と実際の出力 hash、選択 root、発行された版の digest の対応だけを外に保存 | 生成前の commit を配信版とみなすこと、Runtime DTO への制作情報の追加 |

**共有時の信頼**　base の発行記録を、信頼する CI 成功結果やレビュー済みの版管理情報から取得する。候補は `(target, purpose, revision, manifest または index の SHA-256) → 採用記録の digest と対象 root` の対応。目的版か単位版かも照合する。第三者から取得した記録が自称する digest だけは信用しない。出力と一緒のコミット自身の SHA を先に埋める必要はない。生成前の入力 revision と差分、採用後の出力一覧で固定し、採用 commit と Content 版の対応を後で結ぶ。共有経路が無い間は Unknown。**生成の根拠が不明でも既存配信の検証結果を改変しない。** 対応のある root が複数の供給元に分かれた場合は、下記の採用後状態と §10.1 の組の検査を追加する。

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

#### 1 root を置換して残り 6 root を base にした場合の判定案

**採用組 → 供給予定 → 実際に使った組** の三つを別々に比較する。7 root のうち一つだけの置換が常に起きるとの予測ではない。§3.2 のように Overlay が複数 root へ広がれば広がった後の全体を調べる。1 ＋ 6 は複製を含む境界試験としても使う。

1. **期待値**　採用時に 7 Scene の役割と版、各 Scene → LightingData の GUID と fileID、画像・Probe、.meta、割当など検査できた関係と hash を残す。Build 時には使った組を出力先の manifest・単位・root に結ぶ。Content 内の変換済み bytes と元画像の hash を直接比較しない。
2. **供給予定**　対象ごとに次表の根拠を集め、同じ参照先が二つの供給元に複製される場合も追う。root が一致しても、画像やデータの版が確定しなければ組の一致を認めない。
3. **適用確認**　利用前に証明できない経路は必須用途に使わない。隔離した検証では実際に選ばれた root・表現、fallback、参照の解決先、ロード・着脱結果を取得可能な Editor 記録と再読込で照合する。既存記録から実際の供給を特定できなければ実利用の判定は Unknown のまま。予定の一致で補完しない。これを理由に Runtime DTO を増やさない。

| 供給元 | 照合するもの | 判定を止める例 |
|---|---|---|
| base | pin、実際の単位と manifest digest、発行時に確認した採用組への対応 | 旧版で対応なし、別単位の同名資産しか見えない |
| Overlay（再利用を含む） | 実際の対象 root 群、上書き時の入力と出力、再利用元、base に残る関連資産 | reuse 判定だけで参照先の版を復元できない |
| Source / 開いた Scene の複製 | 実際の複製の対応元と差分、照明参照、解決されたデータと画像、Dirty な関連資産 | root が supplied でも参照先が欠ける、複製による変換と手編集を区別できない |

**具体的な期待値**　置換した 1 件も同じ採用版 R の割当を保ち、一式が R として成立すると確認できたら構造は合格。LocalFill だけを変更したなら同じ構造でも入力は Stale になり得る。R2 の有効な Scene が R に存在しない fileID を指せば構造不合格。参照の版が追えなければ構造 Unknown。後二者は旧版 preview にも使わない。旧版 preview を選べるのは構造が確認済みで Game が用途を許した時だけ。混在を解けなければ、検証済みの単一版を改めて選ぶ。

### 10.2 必須の生成物に対する提案方針

既存機能への変更は未実施。対象は採用時に各 Game が用途ごとに明示した工程だけ。未採用のゲームには新しい入口条件を課さない。下表の Stale / Unknown は入力との対応に関するもの。構造不合格・構造 Unknown の混在を認めない。確認用プレビューは製品向けの証明に流用しない。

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
- **選択後**　bootstrap 合成後の最終 plan・snapshot・目的に対して consumer root とその依存、明示した必須出力を突合する。`spring-planner-whitebox` のように一部の職種が無くても Season Lighting が選ばれ得る。名前から一括で対象外にしない。生成物の採用でファイルが変わったら古い plan は捨て、refresh と materialize からやり直す。 Overlay を対象にする場合は §10.1 の置換後の組にも同じ条件を掛ける。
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

### 11.2 生成者から受け取る単位と経路

**制作用の候補は既存 VCS / LFS**。論理対象だけで取得先を決めず、信頼できる採用記録の digest、採用 commit、出力組の一覧を指定する。検索に使った入力が一致しても異なる出力を取り違えない。共通側は一覧と現在の作業領域の差から必要な path を割り出し、手動で既存操作を選べるところから始める。

| 使い道 | 受取側で必要なもの | 省略できる候補、成立しない場合 |
|---|---|---|
| 衣装を別の Content に組み込む | 採用 FBX・.meta、材質、texture、参照する Prefab と import・Build 依存 | Build が原本を参照しなければ rig・衣装の DCC 原本と変換ツールを省ける。import が原本を読むなら不可 |
| 駅の経路を再梱包 | 独立ファイルなら NavMeshData・.meta と消費側の参照。Surface 方式は所有 Scene も含む | 計算専用の形状は参照も Build 要求も無い場合に省略。所有 Scene から元形状を辿るなら必要 |
| Lighting を再梱包 | 出力一式、参照のある採用後 Scene 群とその依存。§3.3 では 6 規則で当時の 38 件を含められる | 別作業の原本は省ける可能性があるが、入力兼出力の Scene を捨てて画像だけ渡す案は不可 |
| 配布済みの版を再生 | 既存の revision、manifest、対象と必要な祖先・共通 payload。複製や編集は §10 | Built のみなら制作ファイルは不要。別の Content の素材として逆利用はしない |

受取側は固定版の隔離 checkout で選択したファイルを同じ相対配置に展開する。LFS の実体、サイズ・hash、GUID、参照、未追跡の衝突、適用先の事前値を確認し、import と materialize が成立して初めて新規 Build に進む。手元の編集と衝突すれば処理名・担当と差分を示し、上書きしない。出力だけで閉じない場合は不足した参照先を追加するか、完全な環境で Build した版を受け取る。

[SampleGameContentBuild](../../unity/Assets/SampleGame/DependOnAll/Editor/Build/SampleGameContentBuild.cs) の通常経路は map に対し `Materialize`、Overlay の準備は `MaterializeAllowingAbsentSources` を使う。通常経路では目的外の欠けも準備を妨げ得る。[ContentOverlayPlanner](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content/ContentOverlayPlanner.cs) が複製で供給すると分類できても依存先が揃う保証は無い。既存経路を緩めず、生成物を取得できたか、再梱包できたか、既存版を再生できたかを別に報告する。

**投資判断**　独立した制作物は VCS に置いたまま選択できる見込みがある。実際の取得量と import・Build 成否が未測定のため、対象外ファイルの取得過多、保持期間、アクセス権が問題になった時点で保存単位を再評価する。ここで新 Storage を必要条件にしない。

### 11.3 将来の別 PC・CI

1. 依頼者は確定した source revision ＋必要な差分、LFS 実体、Packages lock、ProjectSettings、ツールと上流出力の版、入力一覧と期待 digest、許す書込みを渡す。部分 checkout のローカルに無い元データは、権限のある生成側が版管理元から取得。依頼者の手元をネットワーク越しに直接編集しない。
2. CI は使い捨て環境で入力・Unity patch・target・graphics・DCC license 等を確認。異なる環境の再利用は同等性を検証済みの範囲に限定。同じ入口から実行し、生成物組、変更一覧、対応記録、検証結果を返す。再試行は別 ID。結果が遅れて届いたら要求元の版と突合する。
3. **制作用** は今ある VCS / LFS でレビューできる候補差分を返すのが第一候補。未信頼の実行ファイルを含めず、受取側で事前値、hash、配置、Unity での参照を再検査する。**実行用だけ**なら生成側で既存 Content Build、信頼する版の digest を渡して既存の取得・install を使う。
4. [ContentContract.psm1](../../tools/Artifacts/ContentContract.psm1) は規定の revision 形式と `transport.json + content/`、[ContentTransfer.psm1](../../tools/Artifacts/ContentTransfer.psm1) は転送と照合を担当。合う一括版は既存 Content 保存を使える。`.u.` を含む単位 identity と `revision.json` 一式を同じ保存口がそのまま受けるとは扱わない。単位版は既存の **Content Origin** を使う。Evidence は診断の引渡しに限り、別 host の権限・取得可能性は別途確認する。
5. 委譲の条件は、実計測した待ち時間の削減が checkout・転送・再検証の時間と環境維持費を上回り、必要な品質を保てること。初期のジョブキュー、新しい転送方式、専用サーバーは不要。


## 第12章　影響範囲、テストで分かること

**今回の変更はこの調査文書だけ。** 下表は将来の候補であり、既存の型を列挙したことは改修を意味しない。パスの起点は `unity/Assets/`。Framework は `OneStarMaker/Scripts/` 以下。

| Assembly / 場所 | 最初の実証で観察するもの | 必要性を確認した後 |
|---|---|---|
| `SampleGame.DependOnAll.Editor`、[WorldAuthoring](../../unity/Assets/SampleGame/DependOnAll/Editor/WorldAuthoring) | 入力組と差分を既存手順で確認。WorldWorkspaceSelection / SceneOpener は 1 Cell 制作用のまま。再利用するなら Resolve だけを検討 | 生成の操作が必要なら専用入口を追加。別ゲームではそのゲームの Editor が同じ責任を持つ |
| 同 Assembly、[Build](../../unity/Assets/SampleGame/DependOnAll/Editor/Build) | SampleGameBuildPurposes、SampleGameContentBuild の選択と OverlayPorts、SampleGameUnitLayout を参照。通常入口の呼出し順は変えない | BuildUnchecked の組立後、SampleGameContentBatch、SampleGameUnitReleaseBatch の Prepare 後、Player・Verify の経路を点検。PlayEntryTransaction / PlayEntryOverlay への接続は S5 の所有境界が決まってから |
| `OneStarMaker.Editor`、[SceneGraph](../../unity/Assets/OneStarMaker/Scripts/Editor/SceneGraph)・[PlaySnapshot](../../unity/Assets/OneStarMaker/Scripts/Editor/PlaySnapshot) | SceneResourceGenerator、SceneVolumeSaveHook、SceneVolumeRecalculator、SceneSnapshotWriter、PlaySnapshotSession の副作用を検査 | 既存の契約に足りない箇所が見つかった場合だけ個別に検討。Bake 用の親子辺や Runtime フラグは増やさない |
| `OneStarMaker.Build.Selection` と `OneStarMaker.Build.Materialization` | Selection/Results/BuildPlan.cs、Selection/Units/BuildUnitPlanner.cs、Materialization/BuildMaterializationSnapshot.cs と AssetDependencySnapshotBuilder.cs の出力を利用 | Unity 非依存の Selection に UnityEditor 依存を持ち込まない。部分環境の欠けと完全な Build の issue の区別を維持 |
| `OneStarMaker.Build.Content`、[Editor/Build/Content](../../unity/Assets/OneStarMaker/Scripts/Editor/Build/Content) | BuildContentReport.cs の BuildContentRequest、BuildContentProjection、ContentSourceClosureRecord、ContentOverlayPlanner、ContentOverlayReuse の既存情報を照合 | 複数ゲームで共通化が成立した時だけ BuildContentCoordinator、BuildContentUnits、ContentTransportPublisher、ContentUnitRelease の公開前検査を検討する。既存の結果 DTO に設定全体を追加しない |
| `OneStarMaker.Runtime`、`SampleGame.InGame`、`tools/Artifacts` | ContentDirectorySession、ContentRevisionIndex、ContentInstaller、ContentUnitAcquisition、ContentResolver、SeasonLightingScene と保存・取得ツールは変更 0 | 制作データを Runtime に渡さず、Storage と配信の新形式も先行導入しない |

Game → Framework の既存の向きと `DependOnAll` の配線を守る。新 asmdef、既存 asmdef の参照追加、internal 開放、public な Baker 基底型を実証の前提にしない。仮に処理を共通化する場合も、アルゴリズムとその入力の意味、品質判断は Game / Unity、§7 C-1 の列挙・版照合・試行・受取・用途判定が Framework 候補。操作中の状態は Editor の当該試行の寿命で閉じる。 比較と採用記録の処理は Unity に依存させず、Editor 側は AssetDatabase と操作画面、外部側は DCC の呼出しを担当する案。共有コードの配置・配布方法は別途評価。

### 読んだテストと残る差

- [WorldWorkspaceSelectionTests](../../unity/Assets/SampleGame/Tests/Editor/WorldAuthoring/WorldWorkspaceSelectionTests.cs) の `BuildOpenPlan_UsesFrozenOrderAndExactVariant`、[CellLightingSceneTests](../../unity/Assets/SampleGame/Tests/Editor/WorldAuthoring/CellLightingSceneTests.cs) の `RepresentativeCellLightingScenes_HaveNoDirectional_AndAtLeastOnePoint`、WorldCompanionRecoveryTests は選択・光源構造・作成時の回復を扱う。Point の色や Bake の鮮度を証明しない。
- [SceneVolumeMathTests](../../unity/Assets/OneStarMaker/Tests/Editor/SceneGraph/SceneVolumeMathTests.cs) の候補を含める規則、[RenderEnvironmentLeaseTests](../../unity/Assets/OneStarMaker/Tests/Rendering/Environments/RenderEnvironmentLeaseTests.cs) の owner・baseline 復帰、SeasonLightingPresetTableTests は実行時の契約に関わる。lightmap の割当・目視・unload は別。
- [Build テスト群](../../unity/Assets/OneStarMaker/Tests/Editor/Build) では BuildContentProjectionTests が選択・閉包・失敗、MaterializeAllowingAbsentSourcesTests が欠け、ContentOverlayPlannerTests の `Detect_MissingAssetDoesNotHideOtherEdits_AndIsNotAnEdit` が欠けと編集の区別、ContentOverlayBuildAndReuseTests が作り直せない組の照合を扱う。Units 以下では BuildUnitPlannerTests、ContentUnitOverlayPlannerTests、ContentUnitReleaseTests が兄弟参照拒否・共通資産の広がり・公開順を扱う。
- [SampleGameUnitLayoutTests](../../unity/Assets/SampleGame/Tests/Editor/Build/SampleGameUnitLayoutTests.cs) と [PlayEntryOverlayTests](../../unity/Assets/SampleGame/Tests/Editor/Build/PlayEntryOverlayTests.cs) は単位の割当と reuse / build の回数、[SceneSnapshotWriterTests](../../unity/Assets/OneStarMaker/Tests/Editor/PlaySnapshot/SceneSnapshotWriterTests.cs) は Dirty な複製と原本保持、[ContentUnitRecordCopyTests](../../unity/Assets/OneStarMaker/Tests/BuildContent/Distribution/ContentUnitRecordCopyTests.cs) は metadata と content を区別。[Storage の取得テスト](../../tools/Artifacts/tests/Content.Fetch.Tests.ps1) は期待 hash と取得先の照合を含む。どれも「今の制作入力で生成した」証明にはならない。

上記はコード調査。テスト成功の新しい報告ではない。[§24 の既存判断](../../unity/Assets/Docs/Architecture/24-rendering-system.md)では境界に明白な明暗差なしという人間の観察がある一方、独立証拠に不足がある。今回は再判定しない。


## 第13章　次に何を確かめ、どこで止めるか

**A0 を閉じた後の順序（2026-12-14）**　[第三のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/287#issuecomment-7681614677)、[方針の更新](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/287#issuecomment-7681958946)、[その所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/287#issuecomment-7683026814)を受け、§13.2 を次の A1 にしない。

1. **S2**　Git と既存ツールだけで、宣言した入力の版差、再生成候補、部分作業環境での版の照合をどこまで答えられるかを測る。問いと判定の規則は run の前に固定する。[PR #288](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/288) で run と記録まで済み、記録の照合と owner の確認が残る（2026-12-14 時点）。採用 commit は生成の正しさの証明ではなく、dirty の有無は内容の同一性を示さない。
2. **S1**　初期状態 → 1 回目 → 2 回目の再生成を別々に取り、実際に書き換わる範囲、保存 hook の波及、再読込後の参照の対応を測る。2 回目の Scene 差分ゼロと、出力単独で受け渡せることを混同しない。GUID・fileID の変化・不変のどちらも、単独では混在の安全性を決めない。対応が壊れる組合せは使わず、既存経路へ一律の制限は加えない。全 Overlay 経路と異常系は今回の必須にしない。
3. **C の採否**　実在する異種 2 工程で、同じ列挙・比較・採用版選択・取得案内を使い、比較期間・変更課題・安全条件を run の前に固定する。同じ安全条件で、共通部の開発・保守、個別アダプター、試験、過剰判定による再作業を含む総人時が、Git ＋個別手順と B のうち低い方を下回らなければ、C は採らない。行数と試験数は負担の内訳として残す。対象は OSM を使うゲーム開発者全般で、SampleGame は題材の一つ。別のゲームでも、実際に消費される独立出力があれば候補にできる。

S2・S1 の成功を C の採用・否定の十分条件にしない。Git が鮮度の診断に足りれば、その責務は既存手段へ委譲する。新しい Bake を追加するゲームエンジニアが、対象選択・生成の起動・検査・採用・受取のツールを毎回作らずに済むか、という問いは別に残る。逆に Git に不足が見つかっただけでも C の採用根拠にはならない。診断機能の先行製品化と、第二の工程の大規模な制作は、今のスパイクの目的ではない。§13.1〜13.3 は第2稿の検討として残し、S1・S2 の後に残った問いで組み直す。

### 13.1 開発順序の比較

| 順序 | 依存と初期費用 | 手戻り・選ぶ条件 |
|---|---|---|
| 個別の消費者から進む | 個別ツールだけで着手可。低い。使われる設定と書込みを先に観察できる | 後から履歴が足りず旧版が Unknown になる。今から入力・出力と採用根拠を保存すれば軽減できる。単一工程や目的がまだ動く時に向く |
| 最小基盤を先に進める | 版との対応、照合、出力の保護範囲を先に共有。複数チームが同時に別ツールを作る場合は重複を減らせる | 登録・形式・互換・移行の費用を先に負う。in-place の Lighting、外部 export、APV を誤って同型に扱うと後の変更が大きい。独立した 2 例が同じ問いに困り、同じ情報が必要な時だけ選ぶ |
| **上位設計を先行し、個別の実証を順に行う** | **推奨**。今は調査だけを行う。次は第13章の冒頭の S2 → S1 で設計の枝を落とし、残った問いで実物の実証を組み直す。具体的な消費者がない期間は保留 | 既存の不足を数値化できた時だけ実行支援を足す。別のゲームや非 Scene の工程が先に成立しても同じ比較で進める |

**現在の価値**　制作と配布を分担し、生成工程を複数追加するゲームほど、取得・照合・操作画面を再開発せずに済む価値がある。SampleGame の利用頻度や HLOD の成否は判断条件にしない。未測定なのは、各 Game の実装・維持費、受取に要する実作業、誤採用の損失、共通部の互換維持費。第2稿は C の利用像を先に設計したが、C は採用していない。実装判断は第13章の冒頭の比較の後に残す。

### 13.2 最小実証の候補　実物を一度作り、原本のない相手へ渡す

**最大の不確実性**　正常な記録を仮定せず、通常の制作から信頼できる記録を作り、受取側が実際に省ける作業まで、継続可能な手間でつなげられるか。以下は第2稿の A1 候補で、S1・S2 の後に組み直す（第13章の冒頭）。生成・受取の実機試行は行っていない。最初は既存手順と小さな対応表で進められる。

1. **事前に基準を作る**　生成担当と受取担当が、従来の対象選択、必要なファイル、確認作業、許可する書込みと期待する影響を列挙。実際に使える既存の手順・ツールの費用を基準とする。逆引きした結果から正解を作らない。記録のない過去の Lighting は Unknown の対照として残す。
2. **生成担当が一度作る**　graphics 有効の隔離環境で §3 の 7 Scene を既存手順で手動 Bake する。開始前に source 版、ローカル差分、LFS 実体、設定、active、順序、環境、全入力候補と事前値を記録。完了、保存 hook を含む変更・追加・削除、再読込時の参照、固定視点の境界を調べる。許可外書込み、入力漏れ、取消・終了不明なら採用しない。元の作業環境と既存採用版は保つ。
3. **採用して比較する**　隔離先の検査とレビューを通った一式だけを試験用の固定版とする。各項目に「既存記録から抽出」「担当者が補記」「取得不能」の別を付ける。採用直後、保存した LocalFill 変更、独立と分かる変更を別々に照合。後二者で再 Bake は不要。新規生成した物の証明を既存の配布版に付け替えない。
4. **生成担当から渡す**　既存 Content に同じ試験用採用組が結び付く根拠があるかを確認。無ければ、同じ採用状態から既存の非公開 Build で比較用の版を作り、選択と発行物の digest を紐付ける。古い版は不明の対照にする。通常の公開先・pin の変更は不要。
5. **別 checkout で使う**　受取担当は元の制作 Scene・出力を持たず、指定された Content と対応表で Built を試す。表示と片側 unload / reload を検査する。その後、別の隔離先で §3.3 の選択と制作用の採用組を試し、足りないファイルを記録して再 Build 可能な境界を探る。全取得で成功しても部分取得の成功には数えない。混在の検査は §10.1 に従い、事前に安全性を示せない組を通常 Play に流さない。

**記録の受渡し例**　入力版と差分 digest → 試行と環境 → 採用した出力一覧・更新した参照・検査結果・担当 → 採用版とその記録 digest → Content の target / purpose / revision / manifest digest → 実際に選んだ供給元と受取結果。各段階で所要時間、追加の手入力、実際に省けた作業、取得したファイル数と転送 bytes を残す。生成記録の digest は対象一覧と検査内容を固定し、後から結ぶ Content 版は含めない。

**数値の追試**　§3.2 の 38 / 38 と 253 / 253 を投資判断に使う前に、再取得できる保存先と権限、完全な対象版 identity と期待 digest、抽出手順、件数・差分・集計表を揃え、別担当が同じ版で再計算する。ローカルの過去版を再取得できない場合は新しい試験版で数え直し、旧値を判定の根拠から外す。

| 対照・異常系 | 期待結果。実機と合成による確認を別に報告 |
|---|---|
| 採用直後、無関係な変更、LocalFill 変更 | 最初の二つは再生成不要。最後は 1 組だけに影響。7 / 112 root という配信用の広がりを計算件数にしない |
| 原本なし、生成記録なし、ローカル編集あり | 取得済みの版と編集込みの判定を分離。未取得だけで Stale にせず、不明を Current にしない |
| 出力欠落、LFS pointer、.meta・参照違い、破損 | 誤採用せず、同じ採用組の取得で直せる時は取得を先に示す |
| 1 件を複製または Overlay、6 件を base | 同じ採用組の保持、構造は保つが入力 Stale、個々は正常でも混在で参照不成立、実際の供給不明を区別。後二者の混在 preview は不可 |
| 新規・除外・移動、同名別 GUID、上流・設定・処理版変更 | 事前表の対象を漏らさず、新規入力・削除・未取得を区別。判断できない場合は不足条件を示す |
| 中断、並列書込み、入力競合、遅着、循環 | 古い試行を採用せず、通常 Play / Build による暗黙の Bake は 0。手動と無人の両方が成立する処理では同条件で同じ判断 |

実機が高価なら、先に表の組合せを合成した fixture とソース調査で誤判定を探せる。fixture の成功は実在する工程の記録作成、実際の供給や運用費の証拠にはならない。試せなかった経路は未確認のまま残す。

### 13.3 C を否定できる比較と撤退条件

**第二の工程で反証する**　第一候補は Unity を起動しない DCC 変換。実在の衣装・rig と export 設定が使える時に、既存の出力と依存一覧を C-5 に当て、原本なしの別環境で import と Build が通るかを試す。独立した出力だけで成立するかを Lighting と比べる。実例が先に得られるなら Navigation で領域への新規侵入と Scene 更新を検査する。既存 API の読解で分かった制約、仮想データで再現した条件、実際の結果を分ける。第二のツール一式の開発を前提にしない。

| 評価軸 | 進める根拠 | 否定された時 |
|---|---|---|
| 安全性 | 試した範囲で誤った Current、影響の見逃し、誤採用、許可外の適用を各 0。既知の無変更と影響を区別 | 一律 Unknown は不合格。安全に終えられないアダプターは除外し、手動か既存の検証済み版に限定 |
| Game の開発削減 | 両工程で不要になる実装・試験を実名で特定し、反対に増える設定・接続試験も数える | callback とログしか共用できず、個別に全 UI・履歴・取得を残すなら A か B |
| 追加時の変更 | §7 の条件と固有アダプターの範囲で第二の工程を説明でき、共通部の変更点を列挙できる | 毎回新しい状態・形式・保存経路を足すなら共有範囲を狭める |
| 担当分離と最小取得 | 受取担当が原本か生成ツールのいずれかを省き、必要な版を自分で検証できる。Built と新規 Build を別に判定 | Built だけなら既存 Delivery の効果を差し引く。毎回全取得・再生成が必要な経路に追加投資しない |
| 継続費 | 導入・保守・教育・版移行を含めて繰返し費用が減る | 既存操作で足りれば A、版の誤用防止にだけ効果があれば B。実測不足なら保留 |

**比較方法**　同じ工程数・導入先数・期間で、A / B / C ごとに「共通部の開発・互換維持 ＋ 各 Game の実装・試験・更新 ＋ 制作と受取の人時」を積み上げる。構成しただけの機能は見積り、実際に省けた操作は実測と分ける。別に待ち時間、取得 bytes、過剰候補数、誤操作の手戻りを記録する。上の表の「進める根拠」には C を試作すれば満たせる項目があるので、それだけで C を進めない。採否の規則は第13章の冒頭の 3 で、run の前に固定する。§4 の 8 → 4 は Lighting の操作を自動化した場合の仮説で、初回観測には記録費が加わる。

**その後の順序案**　実証と異種比較 → 価値が残った列挙・照合・採用組の受取 → 同じ判断を使う UI / CLI → 必要な工程だけ操作支援と Build 接続。製品公開、単位版、取消の保証は各経路の実証後に限る。別 PC への委譲は §11.3、全面管理 D は既存委譲手段でも不足した時に再評価する。既存 PR、S5、HLOD、Storage program の変更を必要条件にしない。

## 第14章　保留、対象外、owner 判断

**今は作らない。** 独自の Import Pipeline と大規模 cache は Unity と重複する。AssetDatabase の常駐監視、汎用グラフ DB、分散ジョブ、独自の転送・配信は規模と必要性が未証明。全制作物の bit 決定性、Unity 全体の rollback、一律の Play 禁止、毎回の自動 Bake は保証費が過大。Runtime の BakeDefinition、SceneGraph の付加辺、Cell の名前規則、HLOD 専用 schema は別の問題を結びつける。形式移行や既存資産の一括再生成も行わない。

**技術的な未確認事項** は、6.6.9f1 での再 Bake による実際の出力差と保存先、active / 開く順・RenderSettings の影響、Scene 参照と LDA の整合、hook が触るファイル、取消時の残り、単位別の重複とロード時の画像・Probe メモリ、部分環境での混在、外部ツールの依存漏れ、広域走査費、異環境で許せる差。これらは上の実証で答える。UnityCsReference は managed 部、既存 manifest はその時点の記録であり、native 内部や現在の再現性は示さない。

**owner の判断が必要になる時点**　今回の調査を閉じるための裁定はない。実装の検討に進む時だけ、次の価値判断を分けて扱う。

| いつ | 判断と推奨 | 選択で変わるもの |
|---|---|---|
| 個別実証に予算を付ける時 | 最初に守る利用者と誤りを選ぶ。推奨は複数担当間で古い結果を使う事故の低減 | 待ち時間短縮が最優先なら CI 委譲の計測を先にする。既存 program の優先順位変更には別の決定が必要 |
| 旧結果での preview を製品機能にする時 | 構造的に安全で確認目的外の見た目だけ明示許可を推奨。経路や製品の必須結果は停止 | 厳格に統一すれば不一致の見逃しは減るが、台詞等の無関係な作業も止まる |
| 採用版の品質を定める時 | 生成ごとに必須の見た目・挙動・再現性、判定者、許容費用を選ぶ | 自動検査だけで済む範囲と、画像やプレイの人間の判断を残す範囲が変わる |

**停止点**　A0 まで（2026-12-14 に閉じた）。次は第13章の冒頭の S2 → S1。案 C は採用していない。実装キューへの投入、A3、承認依頼、既存 program の改訂は行っていない。
