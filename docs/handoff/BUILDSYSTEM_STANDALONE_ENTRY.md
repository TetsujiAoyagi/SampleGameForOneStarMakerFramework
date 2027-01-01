# BuildSystem 独立化 — 既存プロジェクトで共有版と編集を重ねて Play する

## 0. 状態と引継ぎ

- type: 複数スライスに跨る計画（未承認候補）。実装キューではない。owner: root。期限 2027-02-28 または置換 revision。
- status: 最初の変更 X6a は [PR #402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) で完了した（2027-01-01）。B の 1 つ目の B-1（利用者が選んだ出力先の保護）は [PR #422](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/422) で完了した（2027-01-02）。B-2（共有版に重ねる上書きの検査）の計画は 2027-01-02 に凍結し、実装はこれからである。C〜E は未凍結で、着手の指示を待つ。各段は着手時に個別の HANDOFF を切り、設計レビューと owner の凍結を経る。
- 上位計画: [AssetManagement / BuildSystem の単独利用と併用](ASSET_BUILDSYSTEM_INDEPENDENCE.md)。harvest 先は Architecture 18（入力）、13（寿命）、35（Play）、Assets/README（依存）。E を終えるか置換した時に、恒久の知見を移して本書を削除する。
- 引継ぎ票: 次は B-2（共有版と自動差分）の実装。読む範囲は §1〜§5 と上位計画 §4.3・§5。B の凍結前に決める入力は §3 と §4 の B にある。B は 2 つのスライスに分けた。B-1（利用者が選んだ出力先の保護。完了。契約は [18 章「利用者が選ぶ出力先」](../../unity/Assets/Docs/Architecture/18-asset-description.md#利用者が選ぶ出力先現況)、全文は [B-1 の記録（マージ前の版）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4a42f9202f5f22a462b94f5094c2b5c4d9eee4a5/docs/handoff/BUILDSYSTEM_STANDALONE_B1.md)）、次に [B-2](BUILDSYSTEM_STANDALONE_B.md)（共有版と手元の食い違いの検査）。B-2 の版と凍結の状態は、その §0 を正とする。
  - B の実装が待っていた公開条件の共通化（R1）は [PR #421](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/421) で完了した。B の実装は、B の計画の凍結の後に始めてよい。公開の条件を変える時は `ContentPublishPolicy` を直す。
- 経緯: X6a の凍結した計画・レビュー・判定の全文は [X6a の記録（マージ前の版）](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/69ed399f857bc8af704f95068fd10f283eb754b2/docs/handoff/BUILDSYSTEM_STANDALONE_ENTRY.md)、延期前の計画は [再開前の A1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/8ff9a8fe105f24da636689591a10b290bef15d7d/docs/handoff/BUILDSYSTEM_STANDALONE_ENTRY.md)。2026-11-27 の延期後に S4-4b-2〜9 と S4-5a〜c の実証が進み、依頼者が再開を指示した。並列取得、登録待ち短縮、reload crash 調査を完了扱いにしない。上位計画 D4 の順序の変更は、本案の凍結対象。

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

**作業内容を壊さない条件。** base を読み取り専用とし、共有先・作業ファイル・.meta・開いている Scene の構成を開始前後で照合する。未保存なら自動保存や破棄をせず中止。比較対象外の script、Packages、設定の不一致、削除や未取得を区別できない状態、依存記録の欠落は理由を出して中止する。このうち、何が違うかを全て挙げられる物は、既定で中止し、利用側が認めた時だけ続けられる（2027-01-01 に owner が決めた。[B-2](BUILDSYSTEM_STANDALONE_B.md) の D-4。依存記録の欠落のように、何が違うかを言えない物は認めても続けられない）。成功・取消・失敗の全てで、既存の登録と編集を残す。編集一覧、共有先へのコピー、ビルド手順の手入力を求めない。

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

## 3. X6a の結果と後続への入力

SceneResourceMap がなくても、ホストが指定した root から既存の規則で依存を取り、共有物を編集した時に作り直す集合を、公開 API だけで求められる。入口は `BuildCandidateMaterializer`、契約と限界は [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md#利用者が指定した-root-からの-materialization現況) にある。保存済みの編集 path を試験入力にしたので、自動検出と実 Play は B〜E が確かめる。単独コンパイルの集合は上位計画 §5.1 に置いた。

X6a が確かめていない事と、後続が受け取る入力:

| 受け取る段 | 入力 |
|---|---|
| B | 担当外の source を一度も import していない Library での動作。`OverlayFromLocalEditsR8Tests` は 2 つの checkout で順に流す前提なので、owner の決定で X6a の判定から外した |
| B | `GetDependencies` から消えた依存、import 時の依存、`Packages/`・script・設定の変更は、X6a の入口では検出しない。§4 B の開始前検査が持つ |
| B | 新しい入口から通す test が無い物: `Packages/` と script の除外、`GetDependencies` が例外を投げた時の `GatewayFailure`（どちらも共有の判定や同じ try の中に在る事は code で確認）。閉包の範囲を決める時に要否を決める |
| B | `BootstrapComposer` は snapshot を作り直す時に tag provider の名前を `SceneResourceMap` 用へ戻す。今の呼び手は `SceneResourceBuildPreparation` だけ。単独経路で合成を使うなら名前を引き継ぐ |
| B | `NotInBase` は 2 種類ある（作り直せない理由と、計画した root の bool）。どちらを拒否に使うかを凍結前に決める |
| B・D | base `226549ae` の時点で、`ContentDirectoryIndex` は internal、`BuildContentCoordinator` の target は Windows 固定、出力は `artifacts/bs2b` と `TestResults/bs3-fixture` の配下。PlayEntryHost は AppConfigPath と SceneResourceMapPath を要求する |

## 4. 分割と順序

この節と §2 の B〜E は独立化の工程名。開発ワークフローの Phase B〜D と区別する。

公開入力、ファイル操作、native 寿命、ゲームへの組込みは独立に失敗する。X6a を最初の実装単位とし、以降は各段の設計レビューと凍結を経る。旧単独 root reader は上書きの優先順位を扱えないため先に公開しない。

0. **依存境界の回復（完了）**。[PR #404](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/404) が計測・更新の接続を Runtime/AssetTelemetry へ分け、U-A の集合は OSM の DLL なしにコンパイルできる。検査は `tools/unit-closure.ps1`。単独での実行は未確認で、公開 API だけの経路の証拠は段階 3 のテスト assembly で取る。C の開始前に、統合 base で両集合の P と併用時の非退行を再確認する。
1. **X6a 入力と逆引き（完了、PR #402）**。結果と後続への入力は §3。
2. **B 共有版と自動差分**。X7 で project ごとの専用出力を確保し、許可外・リンク経由の削除と書込みを拒む。既存の Full build → publish → install → ContentOverlayPlanner.Plan（suppliedSceneKeys は空）→ BuildContentRequest(plan) を接続。変更なし、同じ入力の再利用、.meta 変更、作り直せない root の拒否を実証。実際の target を結果から渡し、固定名をホストに書かせない。取得・pin・cache は Distribution に残す。

   **B-1 から残った入力（どれも B-1 の条件は破らない）。** 該当の code を次に変えるスライスが受ける。
   - `work/<target>`・`work/<target>.units` の配置の知識が `BuildContentCoordinator`・`BuildContentUnits`・`BuildOutputRoot` の 3 か所に在り、ずれを見つける test が無い。
   - `UnityContentDirectoryAdapter` は `AssetDatabase.DeleteAsset` の戻り値を見ないので、一時の folder の片付けの失敗が結果に出ない。
   - 出力先の順番待ちの mutex を別の Windows ユーザーが持つ時は、60 秒待たずに失敗しうる（何も書かない）。code の読みで、実行では確かめていない。
   - test が無い物: 規約の場所自身がリンクの時に拒む事と、それより上の階層のリンクを通す事。`BuildStandaloneOutputRouteTests.FailedFullBuild_KeepsPreviousContent` は失敗の理由を見ていない。

   **B が所有する開始前検査。** 完全 checkout を要求する本経路で、発行時に base と結び付けた root ごとの依存記録と script・Packages（解決版を含む）・設定の比較情報を検証する。毎回、再利用判断や「編集なし」の確定より先に次を拒否する。既存の部分 checkout 経路には適用しない。

   - **凍結前に決める入力（[SU-1](SHARED_BUILD_SUPPLY_AND_PLAY_SCOPE.md#43-pr-402独立化への影響) の結論）。** base の識別と利用側の宣言を別の入力にし、名前の一致を利用可否の契約にしない。口は既にある（ContentOverlayPlan.AliasedBaseProblems、BuildContentRequest の baseDeclarationName）。NotInBase はその一覧に入らないので、完全 checkout を求める本経路は別に拒否する。SU-2・SU-3 は待たない。
   - 記録なし・未対応・破損・必要な root や比較情報の欠落。sourceFiles の path 比較への代替は不可。
   - base の各依存 GUID を手元で解決できない場合。GetDependencies から消えた参照先も照合し、unresolved を affected と独立に検査する。移動と削除・未取得を識別できなければ中止する。
   - import 時だけ読まれる依存と、版の変わらない埋め込み・local package の中身の編集は、閉包にも記録にも現れない。検出して拒否するか保証の対象外と明記するかを、B の凍結前に決める。B-2 は、前者を保証の対象外と明記し、後者を環境の記録で比べる。
   - script・Packages・設定の不一致。B はこれらと記録異常・依存欠損を個別に試験し、D は拒否結果を受けて Play を止める。E で §2 の停止例を通す。
3. **C は以下の順に別スライスで設計・判定する。** 開始前に B の成果物と生成時の assembly・版を固定する。D・E には分割後に再発行した base を使用。旧版の互換性は未確認で、既存利用者への保証を変更しない。
   - **C1 起動**。[起動分離](RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md) が起動ポリシーを OSM 側に集約し、従来の起動順と停止を確認する。起動値は共有版でなく利用側から渡す。
   - **C2 登録**。IContentNativeDirectory の帰属と ContentDirectoryLayers を含む U-B Runtime の P 集合を再定義して単独コンパイルを確認。ContentUnitSupply の帰属も同じ時に決め、U-B へ戻さない物は理由と共に連携側と記録する。実行時に成果物を読む・検証する公開入口（ContentDirectoryIndex 等は internal）の要否と担当もここで決める。既存 ContentDirectoryLayers の照合と解決を共有し、native 登録と AssetManagement adapter を分離。base → 上書き、完全一致を両層で探してから Full。Play ごとの所有者が要求を閉じ、遅れて完了する load を回収し、利用物解放後に上書き → base の順で解除。途中失敗では保持して再試行し二重解除しない。SU-2 の警告を足す場所は登録の層で、AssetManagement adapter に置かない。
   - **C3 assembly**。program §4.3 の asmdef 分割スライスが X1・X4 を所有。A0 で BuildContentRoot の移動前後に B の旧成果物の script 解決・実ロードを比較。互換を失う場合は移動を止め、移行策と保証の変更を owner に返す。U-A / U-B / 連携を分離し、各単独コンパイル、段階 2 の経路と U-C 回帰を確認。
4. **D ホスト接続**。Editor が Play 前に保存済み入力を検査し、ビルド完了後だけ起動。Runtime は検証済みの組とキーを受ける。通常 Play を奪わず、取消・reload・Stop・二重開始時の後始末を確認。既存 PlayEntryHost を無条件に移植しない。起動値は利用側から渡し、共有版と利用の範囲が同じなら追加の入力を求めない。取得の範囲を絞った checkout を受けるか（受けるなら、手元に置かない範囲の宣言を先に作る）は、D の凍結前に決める（理由は [B-2](BUILDSYSTEM_STANDALONE_B.md) §2）。
5. **E 別 project 実証**。§2 を満たして初めて単独 Play 可とする。単位配布は別途 BuildUnitLayout → ContentUnitRelease.Run → ContentRevisionIndex.Read と UnitIdentity の経路で実証し、独立化 program の配布保証を残す。大容量・共有数別の性能評価は Architecture 18 の条件で全体 build と比較。短縮率は未保証。A・B・C は共有版と利用の範囲が同じなので、範囲外の root の通知を確かめるか対象外とするかを E の凍結前に決める。

## 5. 検証と、凍結前に確かめる事

- **C の開始前。** 統合した base で U-A（`tools/unit-closure.ps1`）と、上位計画 §5.1 の U-B の再分類した集合の P を取り直す。全体の Runtime / Foundation の DLL を渡さず、DLL を分けて順にコンパイルする。利用者の test に friend を付けない。合否は DLL ごとの csc の exit code と診断で読む（X6a で使った script は、compile が失敗しても exit 0 で終わる）。集合を縮めただけで旧保証の達成としない。
- **E の実証。** 高コストの scenario として別に凍結する。Windows の実行担当が Harness で 2 つの checkout と窓ありの Editor を操作し、Play 前後の値・ログ・登録とロード元、停止後の差分を保存する。別 project の接続は未確認なので、E の凍結前に疎通させ、できなければ観測の支援を先に分ける。観測と寿命の設計、同一 PC の中での証拠の確認は、E の設計レビューで扱う。
- **採否の記録（後続に効く物）。** 判定できない時の中止、Play ごとの所有、停止時の回収、既存ホストの維持を採用した。単独経路にも IAssetManagement を必須とする案は、U-B の独立性を失うので不採用（併用時の接続には残す）。新しい配布基盤と同期機能は作らず、既存の配布を使う。公開 constructor で手製の閉包を渡す案は、規則を二重にするので不採用。
- **承認の範囲。** X6a の凍結は E の性能比較の費用と B〜E の設計を含まない。§2 の対象作品の採用も、実行費用の承認や凍結を含まない。
