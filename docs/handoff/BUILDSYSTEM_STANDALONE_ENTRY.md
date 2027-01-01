# BuildSystem 独立化 — 既存プロジェクトで共有版と編集を重ねて Play する

## 0. 引継ぎ票

- type: slice（X6a と、その出口から Play までの分割案）。risk: high（公開 API、後段は登録の寿命）。owner: root。期限 2027-02-28 または置換 revision。
- status: revision 7 の X6a を凍結し、Phase B の実装と、発見 C・独立レビュー・判定 C・証拠の監査を終えた（2027-01-01）。B〜E は未凍結。branch: `codex/buildsystem-independence-a3`。PR base: develop。
- implementation base commit: 226549ae65de2725e649cb9a1d0e3ca072f75506
- implementation head commit: e7e92f7e2f147ee9c6ecedbf56a0d70e68ea3f6e
- 引継ぎ票: 次は Phase D（harvest とマージ）。読む範囲は §0〜§9。判定の入力と証拠はローカル固定済み（未昇格）で、別 session の取得と閲覧を確認済み。取得案内は進行役の手元（git 管理外）。Unity の実行は要らない。§3 に無い公開型・参照・寿命、AC の変更が要れば Phase A に戻す。C' へ所見を渡さない。
- 判定 C の起動前に決めること: なし（§6 の未決は 2027-01-01 に owner が決めた。§5「A3 後の例外承認」）。
- Phase A snapshot（A→B/C）、B result（B→C。生結果は実装した PC の Git 外の作業領域にあり、stage していない）、evidence（判定 C→監査）、blind bundle（別担当→C'）は未生成。実機証拠は Windows 担当が取得。harvest 先は Architecture 18（入力）、13（寿命）、35（Play）、Assets/README（依存）。
- 旧版は [再開前の A1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/8ff9a8fe105f24da636689591a10b290bef15d7d/docs/handoff/BUILDSYSTEM_STANDALONE_ENTRY.md)。2026-11-27 の延期後に S4-4b-2〜9 と S4-5a〜c の実証が進み、依頼者が A3 統合までの再開を指示した。並列取得、登録待ち短縮、reload crash 調査を完了扱いにしない。旧 D4 の順序変更は本案の凍結対象。旧 U1 のテスト専用 asmdef だけを引き継ぐ。

## 1. 目的と利用者（A0）

- 目的: 既存の Unity プロジェクトで共有ビルドに手元の変更を重ねて Play したい
- 利用者: 既存の Unity プロジェクトで作業する開発者

依頼者が今回の再開時に選んだ目的を原文のまま採用。旧 U5 の「自分で選んだ asset を build して生成物を読める」では Play に至らず、終了条件を置き換える。凍結は別途。

### 現況と問い

固定 base `226549ae65de2725e649cb9a1d0e3ca072f75506`。SampleGame では Built + local edits が動く。別 PC の成果物に 1 root を重ねた Editor の build は 74.202 秒。大容量・多数参照時の短縮は未実証。既存の PlayEntryHost が要求する SceneResourceMap や AppConfig を持たないプロジェクトで、編集が反映され、未編集部分は共有版から届き、停止後にも再現できるか。現在の生成物は Windows Player 向け。直接参照は古い版を残し得る。途中の登録解除は生存中の物を壊し得る。

制約は Game → Framework、Editor 隔離、共通契約以外で AssetManagement と BuildSystem の相互依存を作らない、既存利用の非退行。現行の外部パッケージは許す。対象外は全 Runtime の一括分割、他 OS の保証、一般向けパッケージ配布。後続で扱う性能の許容値は未決。終了条件と初回の対応範囲は凍結前の提案。

## 2. 進める最低条件

### 独立化全体の判定（最後の E まで未達）

Windows、Unity 6000.6.9f1、StandaloneWindows64-Player 向けの同じプロジェクトで、提供側が発行した単一の目的ビルドを別 checkout で取得する。完全な source、同一の script・Packages・設定と GUID を前提にする。既存ゲームの起動 Scene とロード箇所への明示的な接続は許す。OSM 本体、SceneResourceMap、AssetManagement、SampleGame、friend 権限は不要。既存プロジェクトの無改修対応、任意の Addressables 産物の読込み、未保存編集、部分 checkout、実行中の差し替えは保証しない。

| UC | 利用者が決めることと理由 | 自動で決めること |
|---|---|---|
| 導入 | プロジェクト担当が論理名と対象 asset の対応、既存のロード箇所を指定。ゲーム固有の選択だから | GUID、依存一覧、ビルド対象。レポートに採用理由を残す |
| 共有 | 提供者が目的と共有先、利用者が使う版を選ぶ。再現する内容を固定するため | manifest 検証、保存先、再利用判定 |
| 編集 | 担当者が保存し、共有版を使うモードで Play。終了は通常の Stop | 変更・影響 root の列挙、上書き、登録と後始末。手動の依存表や登録順の指定は不要 |

**作業内容を壊さない条件。** base を読み取り専用とし、共有先・作業ファイル・.meta・開いている Scene の構成を開始前後で照合する。未保存なら自動保存や破棄をせず中止。比較対象外の script、Packages、設定の不一致、削除や未取得を区別できない状態、依存記録の欠落は理由を出して中止する。成功・取消・失敗の全てで、既存の登録と編集を残す。編集一覧、共有先へのコピー、ビルド手順の手入力を求めない。

### E の実証先と測定条件（実行前に固定）

対象は Unity Technologies の [Bagel Game](https://github.com/Unity-Technologies/BagelGame/tree/5d0348bfa013f3c76299dd582c90a7549f66abce) のリポジトリ直下、commit `5d0348bfa013f3c76299dd582c90a7549f66abce`、`Assets/Scenes/Main.unity`。Unity 6 系の小規模なゲームで、既存の選択画面が複数のモデルを扱い、同じ Play で編集版と共有版の両方を確認できる。旧版の Unity を使う Boat Attack より移行の幅が小さく、Megacity Metro のネットワークや ECS の条件を初回に持ち込まずに済む。

1. **導入前の確認**　[ライセンス](https://github.com/Unity-Technologies/BagelGame/blob/5d0348bfa013f3c76299dd582c90a7549f66abce/LICENSE) に従い、別の作業領域で Git LFS の実体を取得する。原本は 6000.3.9f1。複製を 6000.6.9f1 に移行し、BuildSystem 導入前に Main から選択・ゲーム開始・停止・再開を確認する。移行差分と Packages の解決版を記録し、同じ移行結果と接続差分から提供側と利用側を作る。Library は共有しない。移行や通常 Play が成立しない場合は E を保留し、別作品・別版への変更は計画改訂で行う。
2. **実ゲームの確認**　`Assets/Game/Bagels/BagelTypes/` 配下の `Sesame/BagelTypeSesame.asset`、`PoppySeed/BagelTypePoppySeed.asset`、`Everything/BagelTypeEverything.asset` を順に A、B、C とする。導入時に [BagelSelectionRoom](https://github.com/Unity-Technologies/BagelGame/blob/5d0348bfa013f3c76299dd582c90a7549f66abce/Assets/Game/States/B05_BagelSelection/BagelSelectionRoom.cs) の初期化前に、ロードした 3 件を元の順で実行時専用の collection に渡す。共有モードで元の Scene の直接参照に逃げない。利用側で A の displayName だけを Sesame から Sesame-local に変え、選択操作でゲーム状態に渡った値と取得元を照合する。上書きは A だけ、B・C は base。専用の空 Scene でロードできただけでは不合格。
3. **共有依存の確認**　名前を戻し、両側に同じ試験用 Texture フィールドを BagelType に追加した別の固定構成で base を作り直す。A・B だけに同じ赤い Texture T を割り当てる。利用側で T だけを青に変更し、下記の判定を行う。この参照は試験用に追加したもので、原作の依存として報告しない。

**負荷測定は別集計。** 上記の機能確認を通した構成で、追加の試験用 root を用いる。RGBA32、非圧縮、mipmap なし、最大サイズを各辺以上に設定し、実 import 寸法を記録する。1 root で 1024・4096・8192 四方、1024 四方で直接参照する root を 1・10・100 件に変える。各系列で無関係な root を残し、同一条件の全体ビルドと上書き、変更なしの再 Play を比較する。Architecture 18 の区間別時間・容量に加え、同一機材で初回と反復 3 回の各値・中央値（反復分）を記録。上限超過・失敗も残す。原作規模での速度や大規模ゲーム全体の性能には一般化しない。実行費用は下記の仮予算を E の凍結前に再評価する。

**E の開始前確認。** 各構成で編集前の提供側と利用側を同じ base に照合し、変更 0・上書き root 0・上書き build 0 を確認。改行、LFS 実体、meta 等の差があれば揃えてからやり直す。合成・実作品の測定にも適用する。

**E の停止例。** 正常な A・B・C と T の構成から毎回一つだけ変える。A・B の保存内容を変えず T だけ削除、script だけ変更、Packages の解決版だけ変更、ProjectSettings だけ変更、依存記録のない base をそれぞれ試す。同一編集の再利用候補があっても、§4 B の検査で理由と対象を特定し、上書き build・登録・ゲーム開始はいずれも 0。コンパイル失敗だけでは検出の証拠にならない。復元後の再試行と既存の登録・編集の保全も確認する。

**E の合否。** 提供側の A・B は T を直接参照、C は独立。利用側の別 Library で T だけを赤から青へ変更する。Play 中の A・B の値は青、取得元は上書き、C は共有版の識別値かつ base 由来。C のローカルコピーを読んでも合格しないよう、登録した層・解決元 identity と実ロード値の両方を記録する。全体を作り直しての代用は禁止。停止し、同じ編集で再 Play して A・B が青のまま、再利用判定が成立してビルド呼出 0 回であることも確認。続いて停止、編集の取消、再 Play で A・B は赤、全件 base、上書き生成なし。通常モードも導入前と同じ。各停止後の登録数と所有 handle は開始前に戻り、他者の登録は残る。別 revision の上書き混入、破損、ビルド失敗時は理由と対象を出し、古い版で成功表示せずゲーム開始前に止める。直して再試行できること。

### E の性能比較案（revision 6、未承認）

**役割を分ける。** 導入と停止の判定は上記 Bagel Game。合成系列で容量と参照数を切り分け、多数の参照元の評価には Megacity Metro（M）、大容量と入れ子の評価には Fantasy Kingdom（F）をそれぞれ主対象として採用する。M・F は既存の依存を残した Prefab 群を同一形式の観測用 Scene から使う。原作全体の移植やゲームの速度は判定しない。性能未測定のまま大規模で有効とは言わない。X6a の AC と E の機能合否は変更しない。

#### 入力を再現する

2026-12-31 に原本を静的に集計。容量は十進 MB、種類別は件数 / MB。project は Assets・Packages・ProjectSettings 内の全ファイル（meta 込み、Library 等を除く）、Assets 列と内訳は meta を除く。Git は Windows checkout で LFS pointer を宣言 size で置換（実体未検証、改行差あり）。モデルは FBX・OBJ、画像は PNG・TGA・JPG・PSD・TIF・EXR。F には別に .mesh 1 件 4,600 B。Mesh subasset 数と実 Texture 寸法・展開量は import 後に別計数する。

| 対象 | project MB | Assets | Scene | Prefab | モデル | Material | 画像 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Bagel | 64.592 | 212 / 64.408 | 1 / 0.183 | 18 / 0.084 | 3 / 0.179 | 18 / 0.062 | 12 / 62.029 |
| M | 502.697 | 1716 / 500.981 | 12 / 2.085 | 528 / 11.276 | 137 / 82.045 | 242 / 1.375 | 195 / 263.238 |
| F | 1681.719 | 927 / 1679.685 | 3 / 1.096 | 141 / 6.987 | 370 / 151.122 | 48 / 0.200 | 133 / 1211.756 |

- Bagel は上記 SHA、URP 17.3.0。3 件の ScriptableObject と選択処理の接続が最小。共通の BagelTypeModel.prefab は直接参照元 6 ファイル、3/3 root に届く。Sesame 本体は 1/3。
- [M 固定版](https://github.com/Unity-Technologies/megacity-metro/tree/07652ee74a1f322c2c3e607020f07be720175680) は 6000.1.0f1、URP 17.1.0、Entities Graphics 1.4.12、Netcode 1.3.6。Assets/Prefabs/Environment/ 以下の全 171 Prefab を root にする。原作の Main・SubScene・Traffic の Baker・通信への接続は難しく、計測から外す。通常 GameObject としてロードし、Baking・接続・Scene streaming が入れば無効。パッケージの解決・コンパイル自体は必要。
- [F 配布元](https://assetstore.unity.com/packages/templates/packs/fantasy-kingdom-3d-sample-project-298128) の手元版は ProjectVersion が UnknownUnityVersion。既存 Editor.log は 6000.6.9f1、manifest は URP 17.6.0。配布版番号も正常 Play も未確定。上記 3 ディレクトリの 1997 ファイルを相対パス（/ 区切り）の Unicode 符号位置順に、UTF-8 パス、NUL、内容の SHA-256 生 32 bytes の順で連結した SHA-256 は `a810fe04f3c6f6d536180658fdad4252a50484a7519213e3f4c0faccfe16c9e8`。複製前に照合。Assets/Art/ 以下の全 136 Prefab が対象。RuntimeLoader は Editor でフェード後に抜け、Player で加算ロードする。Demo の直接参照を残したままの置換は難しいが、通常の MeshRenderer・Material と入れ子の評価に向く。
- Git 2 作は各固定版の LICENSE / [LICENCE.md](https://github.com/Unity-Technologies/megacity-metro/blob/07652ee74a1f322c2c3e607020f07be720175680/LICENCE.md)、[Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) と個別通知を確認して各自取得。

#### Fantasy Kingdom の利用と公開範囲

- [公式の配布条件](https://unity.com/demos/fantasy-kingdom) と同梱 Assets/license.txt（Exhibit A §2.2.1、§5 を含む）を踏まえ、個人の非商用の技術学習として、同じ Unity 上で自作 BuildSystem の全体・差分経路を比較する。[Unity 利用規約](https://unity.com/legal/terms-of-service) の競争分析の制限にも留意する。今回の用途について個別の許諾を得たわけではない。取得時の条件と整合しない場合や用途が変わる場合は F を止める。非公開にしても利用条件は変わらない。
- 原本を保全し、自己所有の Windows PC 1 台で一時的な検証用コピーを使う。提供側・利用側の Library を分け、共有先もその PC 内の専用フォルダーに限定する。編集・生成・受け渡し・Play・測定・生の証拠の確認まで同じ PC で完結させる。外部 CI や別 PC には送らない。
- GitHub に出すのは公式取得先、版・測定条件、独自の検証手順・測定コード、集計数値に限る。公開前に素材の混入を確認し、元・編集済みアセット、プロジェクトのコピー、Content Directory 等の生成物、画像・動画、生ログは添付しない。公開範囲に疑義がある結果は手元に留める。追試者は公式 Asset Store から各自取得し、同一入力を確認できない版は別集計とする。

#### 何を変更するか

Assets の .meta の GUID を引き、%YAML ファイル中の guid から Assets 内の別ファイルへ辺を張った。root ごとの最短距離の最大値は Bagel 3、M 0〜6、F 1〜5 辺。全 root を含む到達集合は順に 12 件 0.061 MB、314 件 70.336 MB、611 件 606.335 MB。M の Scene と .asset は LFS、binary・importer・Packages・実行時参照は未解析で、未使用の保存値も拾う。以下は試験選定用の静的予想。直接は全 Assets の参照元ファイル数、波及は対象 root 内の逆到達和集合、MB はその root 群から到達する全入力の重複除外値。

| ケース | 各作品の Assets からの相対パス | 直接 | 波及 | MB |
|---|---|---:|---:|---:|
| M 単独 3.340 MB | Art/Textures/Environment/Skybridges/Skybridge_Box/Skybridge_Box_Concrete_Normal.png | 1 | 1 | 12.038 |
| M 共有 0.879 MB | Art/Textures/FloatingSigns/PosterArray4x2.png | 3 | 62 | 9.287 |
| M 店舗 | Prefabs/Environment/Storefronts/ 以下 27 Prefab | — | 27 | 5.492 |
| F 大容量 23.429 MB | Art/Meshes/Scatter/Grass_A/Grass_A_BaseColor.tif | 2 | 1 | 34.398 |
| F 共有 38.055 MB | Art/Textures/Foliage/Trees and Bushes/Atlas_Color.png | 1 | 43 | 562.556 |
| F 城壁 | Art/Prefabs/Town Wall Border/ 以下 12 Prefab | — | 14 | 562.556 |

城壁は Composition_A とその Variant にも届き、14/136 で入力の約 93% を含む。M では 62 件の入力が 1 件より小さい。root 数だけで損益を予測できない両方向の例になる。

#### 比較手順と停止条件

1. Windows 担当が Harness の実機 scenario で専用時間に直列実行する案。権利・版・LFS 実体を確認し、複製で 6000.6.9f1 の import、コンパイル、通常表示を確認。移行差分・lock・BuildSystem 版・観測用接続を固定し、提供側と利用側を §2 と同条件にする。OSM 本体を入れず、各 Prefab を相対パスの論理名と GUID で 1 件ずつ指定。全件の Content Directory 生成・登録・ロードと shader・script・参照の健全性が初回の関門。未確認で、成立しない場合は該当系列を止め、root の間引きで通さない。
2. 毎回同じ未編集 base から開始。画像は寸法・形式・alpha・meta を保ち RGB を反転、法線だけは赤チャンネルを反転。エリアは表の各 Prefab の最上位 Transform の localScale.x を 1.25 倍にして Editor で保存。編集前後の hash と実 import 結果を固定。計画器とは別に base と編集後の直接依存を列挙し、保存参照・import 記録・欠損診断と照合して両版の逆到達和集合を事前確定する。GetDependencies から消えた辺も調べる。表との差は説明し、欠損・用途不明・変更が観測できない場合は測定前に計画へ戻す。
3. 同じ編集後の全 root の Full と、base 取得＋影響 root だけの Full（上書き）を対にし、各々 Stop 後に同じ編集で再 Play。全体側も生成物を再利用する。合成は共通点を一度だけ数えた 5 条件で、変更対象外 1 root を各条件に足す。初回は import 済み Library、利用側の取得 cache 空。反復 3 回は同じ import 状態で base 取得済み。各対の開始前に両側とも編集後の出力・再利用記録なしに戻し、再 Play だけ残す。順序は初回 Full 先行、以後交互。OS・shader cache は消去せず、初回差を転送単独の効果と解釈しない。提供側の生成・発行は別計上。固定した別 checkout の読み取り専用ローカル共有先を使い、LAN へ外挿しない。
4. 全件を論理名順にロードし、層・identity、実際に辿った Material の Texture の描画読戻し、入れ子を含む Transform 値を編集後の全体版と独立の編集記録に照合。変更 root と無関係な対照の取得元を確認。観測 Scene で変更箇所を固定カメラに表示（画像はロードした参照のプレビュー、エリアは対象の形状）。押下から最初に変更を確認できる描画フレームまでと全件照合完了を別記。事前に画面差分と値の取得経路を確認する。途中解除禁止。利用物解放後に上書き、base の順に解除。旧表示、漏れ・余分な選択、直接参照への逃げ、再 Play の build 呼出、登録残り、原本差分は失敗として停止。
5. 同一 CPU・RAM・GPU・ドライバ・SSD・電源設定、描画あり Editor、target、圧縮、解像度、reload 設定を固定して記録。単調時計で保存・import、依存解析、変更検出、逆引き、build、転送（bytes と hit/miss）、検証・install、登録、ロード、描画、Stop を個別記録。並行区間を足して総時間にしない。入力と出力を層別・合計で記録し、共通 GUID/fileID、同内容ファイルの重複 bytes、ロード実体 ID の分裂を区別。内訳不明の packed bytes は推定しない。100 ms ごとの Editor と子の private bytes 合計の最大・開始差を記録。初回、生の反復値、反復中央値、対ごとの時間差と比（上書き / 全体）を build と押下→表示で別報告。反復比の中央値が 1 超ならその条件で不利、1 をまたぐ場合はばらつきも明示。再 Play は別集計。依存量、重複、固定費、取得待ちと突き合わせ、未測定点の逆転閾値や許容秒数は断定しない。
6. **一巡の仮予算（実測予測ではない）**。準備・移行・共通 base 作成・機能確認に各作品 120 分、各条件に初回＋3 反復の 4 対、1 対は 2 build と再 Play 2 回を含め合成 15 分、M・F 各 30 分を上限案とする。合成用 base は各条件の初回枠に含む。Bagel 420 分、M 480 分、F 480 分。3 作品合計で最大 23 時間（44 対、比較用 88 build）。接続開発・取り直しは含めない。74.202 秒からの比例計算はしない。E 凍結前に観測支援、実績、保存領域、集合と上限を再確認し owner 承認まで起動しない。初回対で残枠を再評価。残枠不足、空き 30 GiB 未満、他の重い実行との競合、観測欠落、異常終了で中断し、失敗分も計上。未完の対は比較不能、無断再試行なし。終了時は Harness の停止規則を守る。

### 最初の変更 X6a の問い

SceneResourceMap がなくても、ホストが指定した root から既存の規則で依存を取り、共有物を編集した時に作り直す集合を public だけで求められるか。ここでは保存済みの編集 path を試験入力にする。自動検出と実 Play の証明は B〜E が持つ。

| 最低条件と崩れる経路 | 受け入れ条件と反例 |
|---|---|
| I1 既存入力不変。snapshot の provider 名変更が旧経路にも波及する | AC1 既存の 3 constructor と全呼出を維持し、従来の StableProviderKey、タグ、欠け、順序が変わらない。既存の欠け許容テストも通す |
| I2 依存の所有を一つに保つ。大文字 GUID の正規化と ordinal 比較の不一致、部分成功が誤選択を生む | AC2 小文字 hex 32 桁だけを受け、root の未解決・file 欠損・folder・GUID 往復不一致と、列挙済み依存の file 欠損・GUID 未解決は既存 builder の issue。依存として列挙された folder は従来どおり閉包に入れない（issue にしない）。別 root 間の同一 GUID・異なる path は DependencyIdentityCollision で snapshot なし。gateway 例外は materializer が GatewayFailure に変換する。列挙から消えた依存は B が base の記録と突き合わせる。1 件でも失敗すれば全体を拒否。無効な入力は下記の例外で判別 |
| I3 独立性。Runtime 一括参照や friend が逆依存を隠す | AC3 production の asmdef・friend 差分ゼロ。テストは許可参照だけ。完全修飾、alias、reflection も調べて OSM 固有型を使わない。§5 の U-B の P 検査に通る |
| S1 既存の選択器に渡せる | AC4 入力順を逆転しても候補・依存の順序と選択結果は同一。別名の同一 GUID は selector の PhysicalKeyCollision で失敗。呼出後の入力変更で結果が変わらない |
| S2 直接参照の取りこぼしを防ぐ | AC5 非 friend から実 prefab A/B/C で T 編集→正確に A/B、A 編集→A、無関係な path→上書き不要と理由。既知の fixture の期待集合と比較し、出力を期待値に使わない |

固定 base での再確認。snapshot の internal constructor は 21・28・37 行。明示的な new は製品 2、Framework test 22、SampleGame test 18（計 42）。Materialization と Content の friend は両 Editor test、Selection はさらに Materialization。旧案の SampleGame 製品からの直接構築は既に解消。ContentDirectoryIndex は internal、BuildContentCoordinator の target は Windows 固定、出力は artifacts/bs2b と TestResults/bs3-fixture 配下。PlayEntryHost は AppConfigPath と SceneResourceMapPath を要求する。

## 3. 責務マップ（OneStarMaker 配下）

- 新規 `Scripts/Editor/Build/Materialization/BuildCandidateMaterializer.cs`（0→約110行）。Editor メインスレッドで呼ぶ public sealed class。引数なし ctor とテスト用 internal gateway ctor。`BuildMaterializationResult Materialize(IEnumerable<BuildContentCandidate> candidates)`。ホスト側 adapter が論理名を stable key にも用い、PhysicalKey に AssetDatabase の GUID、Provenance に出所を写す。最初は無タグ・各論理名 1 件。名前・stable key の ordinal 重複、空集合、無効 GUID、owner 指定、null 要素は ArgumentException、null 列は ArgumentNullException。列挙は一度。同一 GUID は最小 stable key を代表に、GUID ごとに既存の AssetDependencySnapshotBuilder.Build を一度呼ぶ。全 root の Entries を GUID でまとめ、ordinal で異なる path を整列し、先頭を path、残りを順に detailKey として GUID ごとに DependencyIdentityCollision（subject は Dependency）を返す。この検査は SceneResourceContentMaterializer にある物を AssetDependencySnapshotBuilder の internal static `AddCrossRootCollisions` へ移し、両方の入口から呼ぶ（issue の中身と順序は変えない）。同じ GUID・同じ path の共有は許す。タグ表、requirements、graph、absences は空。状態を呼出間で保持しない。引数の検査は gateway の例外を変換する範囲の外で行い、ArgumentException を GatewayFailure にしない。公開型の XML コメントに限界を書く: GetDependencies が返さない欠けは検出しないので、この結果だけで上書き不要と判断しない。
- 同階層 `BuildMaterializationSnapshot.cs`（100行、+8）。internal overload で provider key を渡し、一般入口は `buildsystem.candidate-tags.v1`、従来は `osm.scene-resource-map.representation.v1`。provider の寿命は snapshot。AssetDependencySnapshotBuilder（120行、+約18）は上の検査の移設だけで、依存の列挙規則は変えない。SceneResourceContentMaterializer（約-10）はその呼出への置換だけ。Selection、Content、Runtime は変更なし。公開 constructor で手製の閉包を渡す案は規則を二重化するので採らない。
- `Tests/Editor/Build/BuildCandidateMaterializerTests.cs`（0→200行、fake と入力検証）。`Tests/Editor/BuildStandalone/BuildStandalonePathTests.cs`（0→140行、実 AssetDatabase）。同階層の新規 `OneStarMaker.Tests.BuildStandalone.Editor.asmdef` は Editor test 専用。参照は Build.Selection / Build.Materialization / Build.Content（各 OneStarMaker. 接頭辞）、NUnit、Unity TestRunner のみで、OneStarMaker.Runtime を参照しない（Runtime の型を使えばコンパイルが失敗する）。属性は OneStarMaker.Tests.TestObservation.Editor の asmdef に合わせ、UNITY_INCLUDE_TESTS、overrideReferences と nunit.framework.dll、autoReferenced: false。既存 test assembly への追加では friend 利用を検出できない。個々の新規 file は単一責務。対応する .meta と Assets/README の依存図も更新。
- Game → Framework。UnityEditor を Runtime に入れず、Unity C# は #nullable enable、record 禁止、Unity Object は == null で確認。path-budget 遵守。Runtime での OSM 併用時は IAssetManagement と AssetOwner を維持。新しい参照・公開型・寿命変更が必要なら A に戻す。

## 4. 分割と順序

この節と §2 の B〜E は独立化の工程名。開発ワークフローの Phase B〜D と区別する。

公開入力、ファイル操作、native 寿命、ゲームへの組込みは独立に失敗する。X6a だけを最初の実装単位とし、以降は各段の設計レビューと凍結を経る。旧単独 root reader は上書きの優先順位を扱えないため先に公開しない。

0. **依存境界の回復（完了）**。[PR #404](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/404) が計測・更新の接続を Runtime/AssetTelemetry へ分け、U-A の集合は OSM の DLL なしにコンパイルできる。検査は `tools/unit-closure.ps1`。単独での実行は未確認で、公開 API だけの経路の証拠は段階 3 のテスト assembly で取る。C の開始前に、統合 base で両集合の P と併用時の非退行を再確認する。
1. **X6a** fake → 実依存取得 → 非 friend から BuildTagSelector.Select と ContentOverlaySelection.Select。AC1〜5 を全て満たして次へ。
2. **B 共有版と自動差分**。X7 で project ごとの専用出力を確保し、許可外・リンク経由の削除と書込みを拒む。既存の Full build → publish → install → ContentOverlayPlanner.Plan（suppliedSceneKeys は空）→ BuildContentRequest(plan) を接続。変更なし、同じ入力の再利用、.meta 変更、作り直せない root の拒否を実証。実際の target を結果から渡し、固定名をホストに書かせない。取得・pin・cache は Distribution に残す。

   **B が所有する開始前検査。** 完全 checkout を要求する本経路で、発行時に base と結び付けた root ごとの依存記録と script・Packages（解決版を含む）・設定の比較情報を検証する。毎回、再利用判断や「編集なし」の確定より先に次を拒否する。既存の部分 checkout 経路には適用しない。

   - **凍結前に決める入力（[SU-1](SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md#43-pr-402独立化への影響) の結論）。** base の識別と利用側の宣言を別の入力にし、名前の一致を利用可否の契約にしない。口は既にある（ContentOverlayPlan.AliasedBaseProblems、BuildContentRequest の baseDeclarationName）。NotInBase はその一覧に入らないので、完全 checkout を求める本経路は別に拒否する。SU-2・SU-3 は待たない。
   - 記録なし・未対応・破損・必要な root や比較情報の欠落。sourceFiles の path 比較への代替は不可。
   - base の各依存 GUID を手元で解決できない場合。GetDependencies から消えた参照先も照合し、unresolved を affected と独立に検査する。移動と削除・未取得を識別できなければ中止する。
   - import 時だけ読まれる依存と、版の変わらない埋め込み・local package の中身の編集は、閉包にも記録にも現れない。検出して拒否するか保証の対象外と明記するかを、B の凍結前に決める。
   - script・Packages・設定の不一致。B はこれらと記録異常・依存欠損を個別に試験し、D は拒否結果を受けて Play を止める。E で §2 の停止例を通す。
3. **C は以下の順に別スライスで設計・判定する。** 開始前に B の成果物と生成時の assembly・版を固定する。D・E には分割後に再発行した base を使用。旧版の互換性は未確認で、既存利用者への保証を変更しない。
   - **C1 起動**。[起動分離](RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md) が起動ポリシーを OSM 側に集約し、従来の起動順と停止を確認する。起動値は共有版でなく利用側から渡す。
   - **C2 登録**。IContentNativeDirectory の帰属と ContentDirectoryLayers を含む U-B Runtime の P 集合を再定義して単独コンパイルを確認。ContentUnitSupply の帰属も同じ時に決め、U-B へ戻さない物は理由と共に連携側と記録する。実行時に成果物を読む・検証する公開入口（ContentDirectoryIndex 等は internal）の要否と担当もここで決める。既存 ContentDirectoryLayers の照合と解決を共有し、native 登録と AssetManagement adapter を分離。base → 上書き、完全一致を両層で探してから Full。Play ごとの所有者が要求を閉じ、遅れて完了する load を回収し、利用物解放後に上書き → base の順で解除。途中失敗では保持して再試行し二重解除しない。SU-2 の警告を足す場所は登録の層で、AssetManagement adapter に置かない。
   - **C3 assembly**。program §4.3 の asmdef 分割スライスが X1・X4 を所有。A0 で BuildContentRoot の移動前後に B の旧成果物の script 解決・実ロードを比較。互換を失う場合は移動を止め、移行策と保証の変更を owner に返す。U-A / U-B / 連携を分離し、各単独コンパイル、段階 2 の経路と U-C 回帰を確認。
4. **D ホスト接続**。Editor が Play 前に保存済み入力を検査し、ビルド完了後だけ起動。Runtime は検証済みの組とキーを受ける。通常 Play を奪わず、取消・reload・Stop・二重開始時の後始末を確認。既存 PlayEntryHost を無条件に移植しない。起動値は利用側から渡し、共有版と利用の範囲が同じなら追加の入力を求めない。
5. **E 別 project 実証**。§2 を満たして初めて単独 Play 可とする。単位配布は別途 BuildUnitLayout → ContentUnitRelease.Run → ContentRevisionIndex.Read と UnitIdentity の経路で実証し、独立化 program の配布保証を残す。大容量・共有数別の性能評価は Architecture 18 の条件で全体 build と比較。短縮率は未保証。A・B・C は共有版と利用の範囲が同じなので、範囲外の root の通知を確かめるか対象外とするかを E の凍結前に決める。

## 5. 検証

| 条件 | 自動検査と必須観測 |
|---|---|
| AC1 | BuildCandidateMaterializerTests.LegacySnapshot と既存の SceneResourceContentMaterializerTests、MaterializeAllowingAbsentSourcesTests。既存・新規の provider key を §3 の各固定文字列と直接照合し、既存の absences、順序を旧値と照合 |
| AC2・4 | 同クラスの RejectInvalid、NoPartialSnapshot、StableSelection。fake の呼出数、issue code と subject、入力順反転・入力変更後の出力、AC5 と同じ有効な選択条件で、異なる GUID の A/B/C は issue なし・3 件の plan あり。B の PhysicalKey だけを A と同じ GUID にすると materialize は成功し、selector の issue は PhysicalKeyCollision の Error 1 件のみ、plan なし。別途 RejectInvalid の fake で 2 root の共有依存が同一 GUID・別 path を返すと AC2 の issue（SubjectKey・Path・DetailKey を期待値と直接照合）と snapshot なし、同一 path なら成功。入力逆順でも同じ結果。builder の issue code ごとの case（root 4 種、依存 2 種）と、依存の folder が閉包に入らず成功する case、gateway が投げると GatewayFailure 1 件で snapshot なし、無効入力は ArgumentException のまま出る case を含める |
| AC3 | P の診断、git diff、asmdef の参照と全 friend、経路テストの全参照を判定担当が照合 |
| AC5 | BuildStandalonePathTests.SharedTexture。A・B の prefab は各自の Material を経由して T を参照し、C は T を参照しない Material を使う。schema は dimension Scope に値 All のみ、BuildRequest は Scope=All 1 件。BuildSelectionPolicy は requirements 空・ExcludeUnrequired=false。snapshot の Candidates と TagProviders を BuildTagSelector.Select に渡し、無タグの A/B/C 全 3 件だけを含む plan と issue 0 を確認。その plan と同じ snapshot で ContentOverlaySelection.Select を各 1 path ずつ呼び、Roots、Edits、Unmatched、Plan の有無を AC5 と照合。無関係な Assets 内の path は NotInAnyClosure 1 件かつ上書き Plan なし |

- **P の事前確認（2027-01-01、base の code、Unity 6000.6.9f1 同梱 csc）。** 旧集合は失敗した（CS0246 が 5 件。ContentDirectoryLayers の IContentNativeDirectory 3 件、ContentUnitSupply の ContentDirectorySession 2 件）。以下の再分類案は、Runtime（52 file。Editor と Player の両 define）、Selection（23）、Materialization（7）、Content（19）が全てエラー 0。OSM の DLL は、同じ集合から作った物だけを渡した。旧 script は復元せず csc の手順で作り直した。全入力の hash・rsp・診断は Git 外の作業領域にあり、保存・引渡しは未実施。
- **決定: X6a は再分類した集合で判定する。** 旧集合の失敗は、後から入った登録層と単位供給が除外側の型を参照するためで、X6a の入口とは無関係。両者の登録側への帰属は C2 が設計し、単独利用の保証（program の段階 4）は下げない。
- U-A は `tools/unit-closure.ps1` が AssetManagement、AssetDescriptions、AssetBuildContracts を検査し、X6a では変えない。X6a の P は入力と逆引きの型の閉包だけを示す。登録・ロードの独立性は C2・C3 と E で確認する。U-B Runtime は共通契約と BuildContent からContentDirectorySession、UnityContentDirectoryBackend、PlayerContentConfiguration、PlayerBakedContentConfiguration に加え ContentDirectoryLayers（IContentNativeDirectory）、ContentUnitSupply（session）を連携側へ分類。Editor は Selection、Content と Materialization のうち AssetDatabaseGateway、AssetDependencySnapshotBuilder、BuildDependencySnapshot、BuildMaterializationAbsence、BuildMaterializationIssue、BuildMaterializationSnapshot と実装後の新入口。Scene 固有の BootstrapAssetReader 等は含めない。既存の全体 Runtime / Foundation DLL を渡さない。全 .cs の帰属を列挙し、連携を含む Unity コンパイルと併用回帰も残す。集合縮小だけで旧保証達成としない。新集合の失敗・未帰属は停止。
- U-B の再分類では Runtime 部分を独立にコンパイルし、Runtime/AssemblyInfo.cs の既存の OneStarMaker.Build.Content 向け friend 宣言のみ反映する。ContentOverlayPlanner が internal の ContentEntryMatch を使うため。Editor は OneStarMaker.Build.Selection（外部 OSM 参照なし、既存 AssemblyInfo 含む）、OneStarMaker.Build.Materialization（Selection と分離した Runtime を参照）、OneStarMaker.Build.Content（前二者と分離した Runtime を参照）の順にその名前で DLL を分ける。一括コンパイルを代用しない。利用者の test に friend を付けない。P の事前確認と判定時で、集合の構成・渡す DLL・define・friend に差を残さない。source の差は §3 の Materialization の変更 file だけとする（SceneResourceContentMaterializer は集合の外）。
- A の実機確認は未実施。B は T0（contract-audit、docs-audit）と T1 起点 filter `BuildCandidateMaterializerTests|BuildStandalonePathTests`、変更型の既存参照 test。AC5 は Editor API で一時 Assets 配下に prefab と共有 Texture を作り、保存・再 import 後に照合、finally で所有物だけを消す。別途の動作確認は対象なし（全条件が EditMode と静的検査で閉じる）。判定 C はレビュー後の最新 develop を含む固定 head で U-B の P と T0、Windows の Harness/watch-unity-run.ps1（tools 配下、-WithGraphics）で起点に `SceneResourceContentMaterializerTests|MaterializeAllowingAbsentSourcesTests|ContentOverlaySelectionTests|ContentOverlayPlannerTests|ContentUnitOverlayPlannerTests|BuildContentDirectoryIntegrationTests` を加える。AC1〜5 と XML の各対象 Passed、Unity 正常終了、構造差分を照合。X6a の全回帰ゲートは流さない。既存 constructor の呼出を列挙できるので、B の T1 と判定 C の両方に BuildTagSelectorTests と、Tests 配下で BuildMaterializationSnapshot を直接 new する全クラスのテストを加える（固定 base で Framework 14、SampleGame 14 ファイル）。helper の OverlayPlanWorld・UnitTopology・OverlayFromLocalEditsFixture は利用側のテストまで辿る。対象 head で再検索し、完全クラス名の OR filter と XML の実行対象を突き合わせる。後段の program の回帰条件は維持。対象差分が共有形式・取得に及べば A に戻す。
- X6a は高コスト証拠・変異 patch・専用照合 script なし。限定実行は B・C 各 1 回、1 回の上限 25 分（起動と import を含む。対象の既存 class は 2026-12-27 の全回帰の XML で合計 507 秒）。累計は 60 分未満なので [テストの段](../../.agents/skills/osm-workflow/references/flow.md#テストの段) の表により追加の承認は要らない。超える見込みになれば起動前に owner に聞く。Harness の native stall 停止規則に従う。C' は未関与の新規 session を予約。生 XML・log・step と P 結果を閉じて監査へ。E の初回実証は別の高コスト scenario。Windows 実行担当が Harness で 2 checkout・窓あり Editor の操作、Play 前後の値・ログ・登録とロード元、停止後の差分を保存する。別 project の接続は未確認。E 凍結前に疎通し、不可なら先に観測支援を分ける。

### A3 後の例外承認

2027-01-01、owner が次の 2 件を個別に決めた。X6a の判定 C にだけ当てる。

1. **対象集合からの除外。** 既存の `OverlayFromLocalEditsR8Tests` の 2 件（`R8_ProduceBaseAndSourcesForACleanCheckout`、`R8_PartialCheckout_PlansBuildsAndPlaysLikeR4`）を、上の「snapshot を直接 new する全クラス」と「XML の各対象 Passed」の対象から外す。判定 C の filter に入れず、XML に無い事を確かめる。理由は、2 件目が別の checkout で作った package を前提にし、1 つの checkout の 1 run では成立しないため。諦める保証は、担当外の source を一度も import していない Library での動作を X6a で確かめない事。他の class には広げない。
2. **「Unity 正常終了」の例外。** XML の完成の後に [既知の終了 stall](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) になり、Harness の停止規則で自分の run の Unity だけを止めた場合は、停止の原記録（見張りの summary と `stall-note.json`）を同じ証拠に入れて、判定 C の証拠に使ってよい。test の失敗、XML の未完成、compile error、確かめられない停止には広げない。

### 5.1 独立レビューと採否

主担当と各 A2 は OpenAI Codex（GPT-6 系）の別 session。所見は相互に渡さず、同系列のため共通の見落としはあり得る。固定 base は §0。入力の SHA-256 は内容の照合用。

- 目的担当（目的・利用者の原文のみ、4d00624255598a0a5cc971ca4da0c0086cb2b9a91d37b8a76b26696e9bf597b5）。**採用**　作業と共有物の保全、変更の自動検出、古い状態での見かけ上の成功禁止を §2 に追加。新しい配布基盤と同期機能は作らず、既存の配布を使う。対象の種類と版の選択は §2 の範囲を提案。
- 代替構成担当（A0 のみ、a19fd03dda3674d4e774f8fbfd99abc48dccdef5195c26e978563d8db757e7c0）。**採用**　親までの再生成、判定不能時の中止、Play ごとの所有、停止時の回収、既存ホスト維持。**不採用**　単独経路にも IAssetManagement を必須とする案は U-B の独立性を失う。U-C の接続には残す。
- アーキテクチャ担当（固定 A1、edfb6570f54b2c134f1fd811f9620e89a0b82960fe903e60cdb0e64ec9a602f4）。**採用**　当初は U-A の依存回復を先行し（順序は revision 6 で改訂）、U-B は DLL ごとの既存 friend を明示。非列挙の欠損は後続 B、provider 名は固定値で検査、動作確認は対象外。目的の変更なし。P の条件を変えたため凍結前に同観点で再確認する。

**revision 7 の採否。** 外部計画レビュー第 2 巡は阻害なしで完了。base を 226549ae へ更新し、base 以降の差分を計画と照合した。Selection・Materialization・asmdef・friend は変更なし。変わった事実は、段 0 の完了（#404）、別名の共有版を base にする口（#403。B・C・D・E の入力）、snapshot を直接作る SampleGame test の 2 件増。目的・利用者は同じ。P の結果と再分類の決定を §5 に置いた。

A2 の再確認（Claude Opus 5.6 の別 context 2 件。相互に所見を渡さず、計画の作成に不参加。統合担当と同じ model なので共通の見落としはあり得る。入力は base の clean checkout と計画の固定 copy、sha256 6f195edd9af00b0a0ca24c753aa21a0937e905b99cf5971a70bdd351d5a52396）。

- アーキテクチャ。阻害 1 件: AC2 が、既存 builder の出さない issue（依存の folder、依存の往復不一致）を求めていた。**採用**し、builder の実際の挙動に文言を合わせた。root 間の衝突検査の共通化、AC2 の case の明記、テスト asmdef から Runtime 参照を外すこと、AC5 の fixture の形、P の差の条件も**採用**。NotInBase が 2 種類ある（作り直せない理由と、計画した root の bool）ことは B の凍結の入力とする。
- 代替構成。阻害なし。import 時の依存、ContentUnitSupply の帰属、公開の読み出し入口の担当、XML コメントの限界を**採用**。同一 GUID を materialize で拒否する案は**不採用**（選択器が必ず止め、外部レビュー済みの AC4 を変える利点がない）。

修正差分はアーキテクチャの担当が読み、阻害が閉じたことと新しい阻害が無いことを確認した。衝突 case で issue の中身を直接照合する提案も**採用**。

**凍結記録（2027-01-01）。** 依頼者が PR #402 を示し「これまず今の状態で変わったことが無いかをレビューして、そして再凍結 PhaseBからやってほしい」と指示した。対象は revision 7 の X6a（§2 の AC1〜5、§3、§5）。PR 本文が凍結承認に含めていた、初回の対応範囲・依存の再分類・X6a の検証予算も、この指示に含まれると読んだ。E の性能比較の費用と B〜E の設計は含めない。目的・利用者は変えていない。

**revision 6 の採否（Codex、[外部計画レビュー第 1 巡](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402#pullrequestreview-6568663044)、対象 8837a1575b1a6017826d4668abfbd2957b790ef7）。** 6 件を採用。第 2 巡は指摘 1・2 と今回の差分のみ。まだ凍結しない。

- 1、6。空 request は選択前に失敗し、既存 builder は root 間を検査しない。§3・5 で選択成功の対照、別名衝突と依存衝突を分離した。
- 2。既存 planner は参照先だけの欠損を編集に数えず、記録がない場合も処理を続ける。§4 B が厳格な検査を所有し、§2 E に編集前の差分ゼロと停止例を追加。
- 3、4、5。§5 で X6a の回帰範囲と P を限定し、§4 で U-A 復旧の合流点と C1〜3 の所有者を指定。旧 A2 の U-A 先行案を改訂する。目的・利用者は同じ。P・依存検査・分割の変更は凍結前にアーキテクチャと代替構成の A2 で再確認する。

revision 5 は owner の指示で F を大容量評価の主対象に採用し、同一 PC 内での検証と外部公開の範囲を §2 に記録した。目的・利用者・X6a と E の機能条件は変わらず、既存の A2 の再実施は不要。E の A2 では同一 PC での証拠確認も扱う。対象の採用は実行費用の承認や凍結を含まない。

revision 4 は Codex（GPT-6）の静的調査で §2 に自然な依存の比較と予算案を追加。目的・利用者・X6a は不変。E の観測と寿命の設計は E の A2 で再確認する。今回の調査は独立レビューに数えない。

revision 3 で依頼者の要望により E の対象と比較条件を事前指定した。上記 A2 は revision 2 の入力に対するもの。目的と X6a の条件は維持し、E の接続と測定の実行可能性は E 凍結前に再レビューする。revision 3 時点では外部計画レビュー未実施。凍結後の決定記録は §6。

## 6. Phase B 実装結果

2027-01-01、Claude Opus 5.6 が実装。§3 の範囲で作り、公開型は `BuildCandidateMaterializer` の 1 つ。Selection・Content・Runtime の code、既存の asmdef と friend は変えていない。`BuildCandidateMaterializerTests` は見積もりの 200 行に対して 285 行。issue code ごとの case と、衝突の中身の直接照合の分である。

| 検査 | 結果 |
|---|---|
| contract-audit / docs-audit | エラー 0・警告 0 / エラー 0・既存の警告 7 |
| P（§5 の再分類した集合） | Runtime（Editor と Player）、Selection、Materialization（8 file）、Content が全てエラー 0。旧集合は事前確認と同じ 5 件で失敗 |
| T1（B の 1 回。`-WithGraphics`、36 class） | **step は failed。** 483 件中 Passed 482、Failed 1、skip 0。新規 2 class は 19 件と 1 件が全て Passed。compile error 0 |

- **Failed の 1 件は `OverlayFromLocalEditsR8Tests.R8_PartialCheckout_PlansBuildsAndPlaysLikeR4`。** 別の checkout で作った package を読む `[Explicit]` の test で、通常の回帰では走らない。class 名の filter で選ばれ、最初の `base.json` の読込みで `DirectoryNotFoundException` になった。materialize にも snapshot の生成にも達していない。base での再現は取っていない。
- **Unity は自然終了していない。** XML の完成後に終了処理が止まり、watcher が Harness の停止規則で自分の起動した process だけを止めた。原因の調査はしていない。
- 所要は起動から停止まで 23 分 29 秒（初回 import を含み、test は 574 秒）。上限 25 分に近い。判定 C は import を済ませた checkout で流す。
- **B 適応。** AC2 の衝突の case は `RejectInvalid` でなく `SharedDependencyWithOneGuidAndTwoPaths_IsACollision` に、builder の issue code ごとの case は `NoPartialSnapshot_WhenOneRootFails` に置いた。検査の中身は §5 のまま。

**未決だった 1 件（2027-01-01 に owner が決定。§5「A3 後の例外承認」の 1）。** §5 は「snapshot を直接作る全クラス」の各対象 Passed を求めるが、上の R8 は 1 つの checkout の 1 run では成立しない。提案は、R8 の 2 件を判定 C の filter から外すこと。R8 が通る計画・選択・上書きの経路は、同じ fixture を使う `OverlayFromLocalEditsIntegrationTests` が通り、T1 で Passed だった。外すと、担当外の source を一度も import していない Library での答えは X6a では確かめない。含めるなら、2 つの checkout で順に流す分の時間の承認が要る。

**外部実装レビュー（2027-01-01、読んだ head `d01deea0f9ad076649e30cec0ae02d9925560cea`）。** 阻害なし。行コメント 2 件はどちらも妥当。(1) R8 の 2 件を外す案を支持し、承認の後に §5 の対象集合と XML の照合条件へ例外を書くよう求めた。上の未決と同じで、owner の決定を §5「A3 後の例外承認」に書いた。(2) 公開 API の説明に閉包の範囲が無い、との指摘を採用し、`BuildCandidateMaterializer` の XML コメントに、`Assets/` 配下の asset だけが入り `Packages/` の file は issue なしで外れることを書いた。変更はコメントだけなので T1 は流し直していない。contract-audit と P は修正後も同じ結果。

未実行: 判定 C、全回帰（計画どおり流さない）、Player build、別 project の接続。P の入力と診断、T1 の XML・log の保存と引渡しも未実施で、判定 C は自分で取り直す。

### 動作確認

`対象なし`。受け入れ条件は全て EditMode の test と静的検査で閉じる（§5）。

## 7. Phase C

**発見 C（2027-01-01、head `f44a7b09331f24588541447a7993fabb99cea708`、Claude Opus 5.6 の新しい担当）。** 阻害 0 件。§3 の責務マップ、衝突検査の移設の等価、§5 の検証表の case の有無を code で照合し、contract-audit はエラー 0・警告 0。判定 C の対象集合は、再検索の結果が B の 36 class と一致し、§5 の例外 1 を外すと 35 class。

- 採用して直した 1 件: `BuildCandidateMaterializer` の XML コメントが、issue にする範囲を実装より狭く書いていた。コメント 1 行だけの変更で、implementation head は `e7e92f7e2f147ee9c6ecedbf56a0d70e68ea3f6e` に進んだ。指摘した担当が修正差分を読み、閉じた事と新しい阻害が無い事を確かめた。
- Phase D で直す: Architecture 18 に新しい入口の説明が無く、「現行の production materialization は SceneResourceMap を入力にする」が不完全。同章 §4 の導入文が、追記した小見出しの下に入っている。Selection の参照元の列挙に新しい test assembly が無い。
- 見ていない範囲: Unity の実行、P の取り直し、実 AssetDatabase の境界の挙動（code の読みだけ）。

**判定 C: GO（2027-01-01、Claude Opus 5.6 の新しい担当）。** 証拠を取った head は `427c96f489e74ac5880721571037b0e15b79a470`。implementation head との差は本書だけで、作業ツリーは clean、最新の develop は base と同じ。

| 証拠 | 結果 |
|---|---|
| T0 | contract-audit エラー 0・警告 0。docs-audit エラー 0・警告 8（既存の 7 件と、本書の §7・§8 が埋まった事の 1 件） |
| P（§5 の再分類した集合） | Runtime 52 file（Editor と Player の両 define）、Selection 23、Materialization 8、Content 19 が全てエラー 0。commit 済みの head と、この checkout の Library の package DLL で取った |
| Unity の限定実行（1 回。`watch-unity-run.ps1 -WithGraphics -MaxMinutes 25`、35 class の OR filter） | 481 件が全て Passed。failed・skipped・inconclusive・compile error は 0。step は passed・exit 0。XML の class は対象の 35 と一致し、例外 1 の 2 件は無い。新規 2 class は 19 件と 1 件。13 分 18 秒 |

- **§5 の例外 2 を当てた。** XML の完成（00:05:46Z）の後に Unity が終了せず、見張りが 00:08:17Z に自分の run の Unity だけを止めた。`stopConfirmed` と `runnerExitedAfterStop` は真で、`stall-note.json` と見張りの summary を同じ証拠に入れた。症状の外形は既知の stall と一致する。dump は取っていないので、stack の一致は見ていない。
- AC1〜5: 名指しの test の中身と XML、AC3 は P と asmdef・friend・test の参照の静的な照合で、全て成立。production の asmdef と friend の差分は 0。
- 受容した失敗: なし。検証の後の head の変更: なし。
- 確かめていない事: 例外 1 の動作。終了 stall の原因。凍結した対象集合の外で関連する 6 class（`UnityAssetDatabaseGatewayTests`、`PlayPreparationTests`、`SampleGameUnitLayoutTests`、`ContentInstallTestOperationTests`、`VerifyPlayOutputBoundaryTests`、`DirectoryCellReleaseRetryTests`）は流していない。登録・ロード・実 Play の独立、Player build、別 project。

### 全回帰ゲート

- 状態: 流さない

## 8. Phase C'

- 状態: 独立レビュー 完了、証拠の監査 完了（PASS）。

**独立レビュー（2027-01-01、head `f44a7b09331f24588541447a7993fabb99cea708`、Claude Opus 5.6 の新しい担当）。** 阻害 0 件。凍結した計画、完全 diff、B の結果、T1 の XML、P の結果、source の複製だけを渡した。

- 独立性: 計画・実装に不参加。B と同じ model なので共通の見落としはあり得る。起動時に自動で渡された文脈に、進行役への依頼文（「外部実装レビューは阻害なし」の 1 文を含む）が入っていた。所見の中身は含まれず、判断に使っていないと申告した。
- Phase D で直す: Architecture 18 の入口の説明（import 時の依存が閉包に現れない事も書く）、Architecture 27 の folder 図の `Editor/BuildStandalone/`、上位計画の段階 2 で食い違う 2 文。
- B（共有版と自動差分）の入力: `BootstrapComposer` で合成し直すと provider key が旧名に戻る（X6a の経路からは届かない）。Packages と script の除外は、新しい入口から通す test が無い（共有の `IsContent` の case は在る）。
- 判定 C の証拠への求め: P は commit 済みの head で取り、渡した package の DLL の出所を head の Library に揃え、friend の宣言・rsp・csc の出力を証拠に入れる。

**証拠の監査: PASS（2027-01-01、Claude Opus 5.6 の新しい担当）。** 阻害 0 件。固定した bundle を自分で取得し、判定の script を使わずに計算し直した。

- 確かめた事: 証拠の hash（表の 62 行のうち 61 行。残る 1 行は本書の差分を含むので bundle から除いた完全 diff）、対象集合 35 class と XML の一致、481 件の結果、例外 2 の条件と停止の原記録、P の集合・DLL・define・friend・source の hash、AC1〜5 の test の assert。
- 監査できなかった範囲: P の事前確認の原記録、git の状態と develop の最新性、stall した process の stack、test の DLL の実物。
- 独立性: 計画・実装・レビュー・判定に不参加。入力の外は読んでいない。起動時の自動の文脈に進行役への依頼文と commit の題名が入っていたが、所見の中身は無い。全工程が同じ model なので、共通の見落としはあり得る。
- 後続の入力: P の script は compile が失敗しても exit 0 で終わるので、流用する時は直す（C2）。新しい入口の test に、`GetDependencies` が例外を投げる case が無い（同じ try の中で変換される事は code で確認。B）。

## 9. Phase D

- C / C' の突合: 判定 C（GO）と証拠の監査（PASS）に食い違いは無い。発見 C と独立レビューの指摘は、公開文書の 4 点が重なり、どちらも阻害なし。未解決の阻害の指摘は無い。
- マージ判断: owner が 2027-01-01 に、条件を満たしたら確認を取り直さずに `develop` へマージしてよいと決めた。
- harvest: 入口の契約と限界を Architecture 18、test assembly を Architecture 27 と Assets/README、再分類した P の集合を上位計画 §5.1 へ移す。本書は残る B〜E の計画と E の比較案を持つ複数スライスの計画として残し、X6a の記録だけを外す。
