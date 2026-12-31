# 共有ビルドの供給範囲と Play の利用範囲の分離

## 0. 引継ぎ票

- type: slice（最初の実装単位 SU-1 と、Play に届くまでの分割案 SU-2〜4）。risk: high（公開面、起動と登録の契約、実体の寿命）
- status: A。revision 2（A3 統合案。D-1 の owner 裁定を反映）。未凍結。branch: `claude/project-thread-5t39kf`。PR base: develop
- implementation base commit: 8ff9a8fe105f24da636689591a10b290bef15d7d
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- owner: root。created: 2026-12-31。expires: 2027-02-28 または置換 revision
- harvest to: Architecture 35（Play の入口と利用者の設定）、18（上書きの計画と利用可否の判定）、13（利用範囲の登録と範囲外の警告の契約）
- Phase A snapshot、Phase B result、evidence bundle、C' blind bundle: 未生成
- 引継ぎ票: 次は外部計画レビュー。§1〜§5 を読む。owner の凍結判断まで Phase B に入らない。Unity の build・性能測定は行っていない。[PR #402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) は変更しない（影響は §4.3 に提案として書く）

## 1. 目的・利用者・現況（A0）

### 1.1 目的と利用者

- 目的: 共有ビルドを開発者の作業範囲ごとに作り分けなくても、広い範囲を含む共有ビルドを使って、開発者が選んだ範囲だけを手元の編集を反映して Play できるようにしたい。開発者には必要なことだけを設定させ、その共有ビルドが使えるかを確かめられない時に、古い内容や違う内容で動いたことにしない。
- 利用者: Unity プロジェクトで編集と Play を繰り返す開発者と、そのプロジェクトの共有ビルドを用意する担当者。

依頼の問いは「何を公開すれば利用者はうまく設定できるのか」である。SampleGame は 1 つの具体例として扱い、季節などのゲーム固有の語彙を BuildSystem に入れない。将来 SceneSystem や AssetManagement を使わない既存の Unity プロジェクトでも同じ仕組みを使えることを考える。

### 1.2 現況（base で確認）

1 つの Build Purpose（名前・root・tag の filter・表現の選び方・runtime 既定値）が、次の 3 つを同時に決めている。

| 決めていること | 場所 |
|---|---|
| CI と手元が何を build するか | `BuildPurposeResolver`、`SampleGameBuildPurposes`（6 宣言） |
| どの共有ビルドを取得・pin・保持・選択するか | `ContentAcquireLauncher:486-504`、`ContentPinFile`、`ContentBaseSelection`、`PlayEntryCandidates:93`。どれも宣言の名前を contentSet として使う |
| 何を Play するか（表現の主値、runtime 既定値） | `PurposeLaunchSettings`。値は手元の宣言でなく、**共有ビルドの manifest に記録された宣言**から置く |

目的が違う共有ビルドは次の 4 段で落ちる。

1. 取得・pin・選択が、選んだ宣言と同じ名前の contentSet しか見ない。
2. `VerifyPlayLauncher.CompareDeclaration:359` が、名前・表現の主値・runtime 既定値の完全一致を求める（目的 build と単位の候補の両方。同じ関数を検証 Play と published directory の受け取りも使う）。
3. `BuildContentCoordinator.ValidateOverlay:186` が、base と違う名前の宣言の上書き build を拒む。
4. host の登録（`PlayEntryHostDefinition`）に、選んだ宣言と違う共有ビルドを指す場所が無い。

**Runtime の登録は名前では止まらない。** 上書きは「作った時の base の記録」と「実際に登録した base」を照合する（`BuildContentOverlayBase.FindMismatch`）。両方が `all-full` なら、選んだ目的が `spring-full` でも合う。

名前の一致を緩めるだけでは次が起きる。

- `ContentDirectoryLayers.Resolve:471` は、要求した表現が無いと `Full` を返す。`all-full` で Whitebox の Play を始めると、エラーなしに Full が載る（計画を通る経路 Built + local edits では、欠けた表現は上書きに入る。黙って載るのは計画を通らない経路）。
- 起動値が共有ビルド側の値になる。`spring-full-whitebox` で `spring-whitebox` を選ぶと、主値が Whitebox でなく Full になる。
- 共有ビルドにある key は全て読める。選んだ範囲の外も読め、その範囲を直接 build した時には出るはずの不足が見えない。
- 範囲外の root に編集が効く時、計画は `NotInLocalSelection` として base の版で載ると判断し、入口は通知だけで進む（`PlayOverlayPreparation:36`）。閉包の記録が無い共有ビルドでは、この通知も出ない（`ContentOverlayEditDetection` が選んだ root の手元の閉包しか見ない）。
- 起動値を利用目的に直すと、base の宣言との違いを出す既存の Warning（`WarnOnDeclarationMismatch`）が正しい Play でも毎回出る。

既にある材料は次のとおり。

- 宣言を手元の graph に当てると、必要な (logical key, 表現) と root asset の GUID が決まる。Framework はゲームの語彙を知らずに済む。
- 共有ビルドの manifest は、root ごとの logical key・kind・表現・GUID・依存 asset と、source の SHA-256 を持つ（`sourceClosure`、`sourceFiles`。上限を超えると `sourceClosure` は記録なしになる）。
- `ContentOverlayPlanner` は、この記録と手元の file だけから編集を見つけ、影響する root と、base に無い root を上書きに入れる。同じ編集の再 Play は build 0 回になる。
- 1 つの Play に重ねられるのは base 1 つと上書き 1 つ。別の directory へ上書きを足しても、base の Scene が直接参照する asset は base の版のままである（[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）」）。

名前の照合は、同名で中身の違う共有ビルドを黙って使わないために置かれた（[Play Content 解決](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の G08）。同じ文書は「宣言名の一致は互換を意味しない」とも書く。目的の違う共有ビルドを使う設計の検討は、進行中の計画と Architecture を検索した範囲では見つからない。

### 1.3 制約・対象外

- 編集の自動検出、影響する root だけの再 build、再 Play の build 0 回、共有ビルドを書き換えないこと、同じ目的の経路の動作を保つ。
- 依存の一覧、上書きの対象、登録順の手入力を増やさない。
- Game → Framework、Editor の隔離、BuildSystem と AssetManagement の相互非依存を守る。
- 対象外: Player の base の選び方（Player と同じ build に限る現契約）、複数の共有ビルドの同時登録、Play 中の作業範囲の切り替え、CI の設定変更、script・Packages・設定の一致検査の新設（同じ目的の経路にも無い既存の限界。[PR #402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の工程 B が所有する）。

## 2. 設計と最低条件

### 2.1 考え方

**選んだ範囲の中が、その範囲を直接 build した時と同じ答えになる時だけ、広い共有ビルドを使う。** 名前や tag でなく、宣言を手元の graph に当てて得た root の一覧で比べる。範囲の外は共有ビルドの内容のまま読ませ、手元の編集が入っていないことを警告する（D-1、owner 裁定 2026-12-31）。

用語は 3 つに分ける。Workset は新しい型にしない。

| 用語 | 意味 | 決める人 |
|---|---|---|
| 利用目的 | 今 Play する宣言。範囲・表現・runtime 既定値を決める（既存の Run Purpose） | 開発者が選ぶ |
| 供給 | その Play の base にする共有ビルド。contentSet・revision・target・digest で特定する | 機械が、担当者の書いた一覧から選ぶ |
| 利用範囲 | 利用目的を手元の graph に当てた root の一覧（logical key・kind・表現・GUID）。作り直しの対象の上限で、この外の読み込みは警告になる | 機械が導く |

### 2.2 公開するもの（利用者の設定）

| UC | 利用者が決めること | 誰がいつ | 機械が決めること | 入力の正当化 |
|---|---|---|---|---|
| 共有ビルドを用意する | `SharedBuilds`: CI が発行する目的の名前の一覧。順は優先順。省略可 | 担当者が開発時に host の登録へ 1 回 | どの目的がどの共有ビルドで足りるか | 何を発行しているかは project の事実で、手元からは分からない |
| 範囲を選んで Play する | 利用目的と経路（今と同じ） | 開発者が必要な時 | 供給、取得、利用可否、起動値、警告する範囲 | 今日どこを触るかは開発者しか知らない |
| 編集して Play する | なし | — | 編集の検出、作り直す root、再利用、上書きの登録 | — |
| 版を固定する | pin（任意、今と同じ file） | 開発者か project の道具 | pin した供給の検証 | 再現したい版は人が決める |

- 目的ごとの対応表は書かせない。担当者が書くのは発行している名前だけで、`spring-full` に `all-full` を使えることは機械が判定する。
- 開発者に新しい設定は無い。窓は「利用目的 / 使う共有ビルドと revision / 作り直す root の数 / 範囲外で反映されない編集の数 / 使えない理由」を出す。
- 一覧が空なら、今と同じく同名の共有ビルドを使う。

供給の決め方は、上から最初に当たったものとする。(1) 利用目的と同名の pin があれば、その pin。(2) 同名が `SharedBuilds` にあれば同名。(3) `SharedBuilds` の順で、利用範囲を宣言上すべて含む最初の目的。(4) 同名（今の動作）。選んだ供給が取得できない・使えない時に、次の候補へ黙って移らない。手元の graph で解けない候補は、理由を残して「含まない」と扱う。

別名の供給を使えるのは、最初は経路 Built + local edits だけとする。Built と Built + open scenes は計画の段を通らないので、別名の供給になる時は理由と使える経路を示して拒む。単位に分けた revision を別名の供給にすることも、取得の範囲を確かめる SU-4 まで拒む。検証 Play、published directory の受け取り、Player は今の完全一致のままにする。

### 2.3 利用可否の判定

判定は 2 段。どちらも logical key・kind・表現・root GUID の組で比べ、表現の fallback は使わない。

1. **宣言の段（取得の前）。** 利用目的と供給の宣言を同じ手元の graph で解き、利用範囲が供給の root の集合に含まれるかを見る。含まれなければ利用不可。
2. **実物の段（検証済みの install の後）。** manifest に記録された宣言が、手元の**供給側**の宣言と一致することを見る（同名で中身の違う共有ビルドを拒む今の守りを残す）。次に、利用範囲の各 root が manifest の閉包の記録にあるかを見る。無い root は、手元の source で作れるなら上書きで補い、作れなければ利用不可。閉包の記録が無い・未対応・壊れているなら、比べられないので利用不可。

手元に無い root は path から kind を引けない。この時だけ kind を比べず記録の値を使う（planner の `LocalRoots` と同じ規則を共有する）。部分 checkout で、共有ビルドにある root を「無い」と誤らないためである。

この判定は供給が別名の時だけ使う。同名の供給は今の扱いのままにする（§4.2）。

| 供給 → 利用目的 | 判定 | 理由 |
|---|---|---|
| `all-full` → `spring-full` | 利用可能 | 必要な Full の root を全て含む。範囲外は警告して読ませる |
| `spring-full` → `all-full` | 利用不可 | Summer 以降の root が無い。3 季節分の手元 build に化けるのを避け、宣言の段で止める |
| `spring-full-whitebox` → `spring-full` | 利用可能 | Full の root を全て含む。Whitebox は範囲外にする |
| `spring-full-whitebox` → `spring-whitebox` | 条件付き | root は足りる。起動の主値を利用目的の Whitebox から置くことが条件 |
| `all-full` → `spring-whitebox` | 利用不可 | tag は含むが Whitebox の root が無い。fallback で Full が載るのを成功にしない |
| `spring-full` → `spring-planner-whitebox` | 利用不可 | 同上。runtime 既定値の違いだけなら利用側の値を置けば足りる |
| `bs4-spring-full` → `spring-full`（同じ選択・違う名前） | 利用可能 | 名前は比べない。追加の probe は範囲外になる |
| 必要な root の一部が欠けた共有版 → `spring-full` | 条件付き | 宣言は含むが版が古いだけで、手元の source で作れる root なら補う。それ以外は不可 |

| 観点 | 扱い |
|---|---|
| 宣言名 | 供給を特定する識別子として残す。利用可否には使わない |
| tag・Variant | 比べない。root と表現に解いた結果で比べる |
| root 集合・Representation | 組の完全一致で比べる。余分な root は許し、範囲外にする |
| 直接参照先の asset | 共有ビルドの各 root は自分の依存を含む。手元との差は既存の編集検出が見つける |
| 付随 asset・起動用 asset | root として同じ表に入る |
| runtime 既定値・表現の主値 | 比べない。利用目的の値を起動に置く。build の中身を変える値は宣言の選択に現れるので root の差で分かる |
| target・root schema・digest | 今と同じ完全一致と検証 |
| script・Packages・設定 | 今と同じく検査しない。目的が違うことで増える危険は無い。検査は工程 B が持つ |

### 2.4 共有 asset を編集した時

Spring と Summer の Scene が同じ Texture を直接参照し、供給が `all-full`、利用目的が `spring-full` の例。

1. Spring の参照元だけを上書きに入れる。Summer は作り直さない。
2. Summer の root は base に古い Texture のまま残り、この Play でも読める。Spring を出したまま Summer を読むと、新旧の Texture が同時に載る。
3. Summer を base から読む時に「利用目的 spring-full の範囲外。共有ビルドの内容で、手元の編集は入っていない。反映するには広い目的を選び直す」と root ごとに 1 回警告する。読み込みは成功する。
4. Summer だけに効く編集は、この Play に入らない件数として Play の前に知らせる。止めない。
5. Summer にも編集を反映したい時は `all-full` か Summer を含む目的を選んで Play し直す。範囲が変わるので計画をやり直し、Summer の参照元も上書きに入る。共有ビルドは同じ revision なので取得は走らない。
6. 作業範囲を Play 中に切り替える機能は作らない。上書きは最初の load の前に 1 回だけ登録する契約で、登録の後に作り直した root を足せない。

利用範囲の中でも、手元に source が無く作り直せない root は古いまま載る。これは同じ目的の経路の既存の扱い（通知して続ける。2026-11-23 の owner 裁定）に従う。`Loadable` を直接持って読む参照は、この登録の層を通らないので警告も出ない。独立した利用者の読み込みは工程 D が登録の口へつなぐ。

### 2.5 設計案の比較

| 案 | 開発者の設定 | 正しさ | 手元の build | 判断 |
|---|---|---|---|---|
| A 現状。CI が全ての目的を発行 | なし | 高い | 小さい | 目的が増えるほど CI・保存・取得が増える。目的に反する |
| B `all-full` をそのまま Play し、範囲はゲーム側で絞る | 別の切り替え | 高い | 共有 asset の編集で全季節 | BuildSystem の変更は小さいが、範囲を絞る効果が消え、partial checkout で全範囲が警告になる |
| C 名前の一致を緩める | なし | 低い | 小さい | §1.2 の 4 つの問題がそのまま出る |
| D tag の包含で判定 | なし | 低い | 小さい | 表現の欠けと手元の graph の変更を見逃す（`all-full` → `spring-whitebox`） |
| E **root の一覧で判定し、範囲外は警告して読ませる** | なし（担当者に一覧 1 つ） | 範囲内は高い。範囲外は古い内容がありうる（警告） | 範囲内だけ | **採用**。既存の resolver・閉包の記録・計画・再利用を使う。範囲外を失敗させる形は D-1 で選ばれなかった |
| F Workset と互換表の新しい manifest | 定義と保守が要る | 高い | 範囲内だけ | E の一覧は導出できるので、保存する正本を増やす利点が無い |
| G 単位に分けた配布だけで解決 | なし | E と同じ判定が要る | 範囲内だけ | 転送量の対策として E の後に組み合わせる（SU-4） |

E の費用: directory 全体を 1 つで配る形では、範囲外の分も最初に取得・検証・保存する。どの利用目的でも同じ revision を共有するので、目的を切り替えた時の再取得は無い。範囲外の登録の費用と `all-full` の実容量は未測定（約 881 object・約 22 MiB 以下は見積もり）。減らすのは SU-4 が持つ。

### 2.6 進める最低条件（全体の契約）

| 条件 | 崩しうる経路（探索の境界: Editor の Play 入口、`Editor/Build/Content`、`Runtime/BuildContent`） | 担当 |
|---|---|---|
| 不変 I1（別名の供給）: 必要な root と表現が揃わない供給を利用可能としない | `ContentDirectoryIndex` と `Resolve` の Full への fallback。`CompareDeclaration` を外す変更 | SU-1、SU-3 |
| 不変 I2（別名の供給）: 確かめられない供給を利用可能としない | 閉包の記録なし（上限超過を含む）で planner が path 比較に落ちる経路 | SU-1、SU-3 |
| 不変 I3（別名の供給）: 利用範囲の外の root を base から読んだら必ず警告する。範囲の渡し忘れで警告が消えない | 物理の load は全て `ContentDirectorySession.ResolveForLoad` から `Resolve` を通るので、そこで判定する。候補の問い合わせや先読みは読み込みではないので警告しない。範囲の一覧だけが落ちた起動は、同名の供給と見分けられない | SU-2 |
| 不変 I4: 起動の表現と runtime 既定値は利用目的の値である | `PlayEntryCandidates` の `recorded.representation` / `runtimeDefaults` | SU-3 |
| 不変 I5: 同名の供給を使う経路の判定・起動値・上書きの鍵・build 回数を変えない | 供給の引数の追加で contentSet・pin・保持の根の key が変わる | 全部 |
| 不変 I6: 選んだ供給と、上書きが記録する base と、登録した base が同じである | 供給の選択の後に pin・記録を読み直す経路。合間の回収（`ContentRetentionHost.ProductInputs`）は利用目的の名前で根を宣言する | SU-3 |
| 成立 S1: 手元の編集が無ければ build 0 回、編集があれば利用範囲内の影響する root だけを作り、同じ編集の再 Play は 0 回 | — | SU-3 |
| 成立 S2: 担当者の一覧 1 つと開発者の利用目的の選択だけで Play に入れる | — | SU-3 |

### 2.7 SU-1 の問いと受け入れ条件

問い: 宣言と手元の graph と共有ビルドの記録だけから、名前に頼らず §2.3 の判定と供給の選択を一意に決められるか。SU-1 は判定だけを足し、どの製品経路もまだ呼ばない。

| 受け入れ条件 | 合格例と反例 |
|---|---|
| AC1（I1）宣言の段が §2.3 の表の 7 行と同じ答えを返す（`spring-full-whitebox` → `spring-whitebox` は「root は足りる」。起動値の条件は SU-3） | 本番の宣言 6 件と実 map で判定。反例: `all-full` → `spring-whitebox` は、欠けた Whitebox の root を列挙して不可 |
| AC2（I1）実物の段が、記録にない root を「手元で補える」「補えない」に分ける | 同じ key・表現で GUID が違う root、同じ GUID で表現が違う root は「無い」と扱う。手元に無く kind が分からなくても記録にある root は足りる。root の file はあるが依存が欠けた root は補えない。source の無い root が 1 つでも欠けていれば不可で、その root を列挙する |
| AC3（I2）閉包の記録が Missing・Unsupported・Invalid なら不可で、状態を理由に出す | root の一覧（`index`）だけが読めても利用可能にしない |
| AC4 供給の選択が §2.2 の順に決まり、入力の列挙順に依らない | 含む目的が 2 つある時は `SharedBuilds` の順。登録に無い名前・重複は例外。解けない候補は理由を残して飛ばす。どれも含まなければ同名と、欠けの理由を返す |
| AC5（I5）既存の planner・候補・起動の動作が変わらない | 照合の移設を含め、既存テストの期待値を変えずに通る。製品コードから新しい判定の呼び出しは 0 |
| AC6 ゲームの語彙が無い | Framework のテストは季節でない合成 graph（場所と品質）で同じ判定を通す |

- GO: AC1〜6 を満たす。NO-GO: 宣言の段と実物の段の答えが、§2.3 の表で食い違う例が見つかり、記録の追加なしに解けない。
- 停止規則: 最低条件を満たし反証がなければ終了する。新しい問いは後続へ送る。
- 答えない問い: 範囲外の警告（SU-2）、入口への接続（SU-3）、単位の取得の削減（SU-4）。

### 2.8 人間の裁定と未決事項

- **D-1 利用範囲の外を読もうとした時: 警告だけで読ませる（owner 裁定 2026-12-31）。** 全て失敗させる案（起案者の推奨）と、編集の影響を受けた所だけ失敗させる案は採らない。範囲外を見て回れる代わりに、範囲外で古い内容と新しい内容が混ざることを許す。
- この裁定は範囲の外の読み込みだけに当てる。利用範囲の root が共有ビルドに揃わない・確かめられない場合は、§2.3 のとおり利用不可のままにする。
- 残る未決事項は無い。凍結の判断は外部計画レビューの後に owner が行う。

## 3. 責務マップ（SU-1）

パスは `unity/Assets/OneStarMaker/` から。

| ファイル | 責務と変更理由 | 依存・公開 | 行数 |
|---|---|---|---|
| 新規 `Scripts/Editor/Build/Content/ContentSupplyCheck.cs` | 利用範囲と、宣言の段・実物の段の判定。判定の規則が変わる時だけ変わる。状態を持たない | Selection・Materialization の型と閉包の記録。internal。I/O なし | 0 → 約 170 |
| 新規 `Scripts/Editor/Build/Content/ContentLocalRoots.cs`、変更 `ContentOverlayPlanner.cs` | 手元の選択と記録の root の対応付け。planner の private な `LocalRoots` を動作を変えずに移し、判定と共有する | internal | 0 → 約 60、372 → 約 330 |
| 新規 `Scripts/Editor/Play/SharedBuildChoice.cs` | 担当者の一覧と pin の有無から供給の目的を 1 つ選ぶ。host の設定の意味が変わる時だけ変わる | 判定の型を参照しない。internal。候補の名前と「足りない root を返す関数」を受ける。`OneStarMaker.Editor` から `Build.Content` の internal は見えないため | 0 → 約 90 |
| 新規 `Tests/Editor/Build/ContentSupplyCheckTests.cs` | 合成 graph で AC2・3・6 | 既存の friend | 0 → 約 220 |
| 新規 `Tests/Editor/Play/SharedBuildChoiceTests.cs` | AC4 | 同上 | 0 → 約 120 |
| 新規 `unity/Assets/SampleGame/Tests/Editor/Build/SampleGameSupplyTests.cs` | 本番の宣言と実 map で AC1 | 同上 | 0 → 約 120 |

- 利用範囲の 1 件は既存の `ContentOverlayRootIdentity`（logical key・kind・表現・GUID）を使い、新しい型を作らない。入力は `BuildPlan` と `BuildMaterializationSnapshot` なので、SceneResourceMap を持たない project の候補からも同じ判定ができる。
- 新しい asmdef・参照・friend・公開型なし。判定を入口から呼ぶための公開面は、実際の呼び手がそろう SU-3 で決める。500 行・3 責務・50% 増のどれにも当たらない。

後続の主な変更先（着手時の A1 で確定）:

| スライス | ファイル（現在の行数） | 変更 |
|---|---|---|
| SU-2 | `Runtime/BuildContent/ContentDirectorySession.cs`、新しい小さな型 1 つ | base から選んだ entry が利用範囲に無ければ、root ごとに 1 回警告する。`ContentDirectoryLayers.Resolve` の選び方は変えない |
| SU-2 | `Runtime/Bootstrap/AbstractApplicationInitializer.cs`（1714） | 範囲の受け取りと、違う供給の時の宣言の不一致の Warning の扱い。判断は別の型に置き、ここには呼び出しだけを足す |
| SU-3 | `Editor/Play/PlayEntryHostDefinition.cs`（55）、`PlayEntryCandidates.cs`（337）、`ContentAcquireLauncher.cs`（1026）、`PlayEntryInterceptor.cs`（533）、`ContentRetentionHost.cs`（293） | `SharedBuilds` の公開。供給の決定を 1 か所に置き、取得・押下・回収が同じ結果の contentSet を使う |
| SU-3 | `Editor/Build/Content/ContentOverlayPlanner.cs`（372）、`BuildContentCoordinator.cs`（294） | 範囲外の root を「共有ビルドの内容のまま読める。編集は入らない」情報に分ける。`ValidateOverlay` は、名前の一致か、同じ base について利用可能と判定した結果のどちらかを求める |
| SU-4 | `ContentUnitOverlayRequirement.cs`（49）、`ContentUnitSupply.cs`（要求・先読み）、`RegisteredUnitsProvider.cs`、`ContentUnitStartup.cs` | 範囲内の root を持たない単位を、起動の組と先読みから外す。要求された時は取得し、読み込みで警告する |

## 4. 分割と順序

### 4.1 スライス

| 順 | スライス | 終わった時に言えること | risk |
|---|---|---|---|
| 1 | **SU-1 判定** | どの共有ビルドがどの目的に使えるかを、理由つきで決められる | normal（挙動不変） |
| 2 | **SU-2 範囲外の警告** | 渡した一覧に無い root を base から読むと警告が出る。何が読めるかは変わらない。一覧が無ければ今と同じ | high（起動の失敗の契約が増える） |
| 3 | **SU-3 入口の接続** | `SharedBuilds` を 1 つ書けば、`all-full` を base に `spring-full` を編集して Play できる。目的 build の形だけ | high |
| 4 | **SU-4 単位の取得** | 範囲外の単位を、要求されるまで取得しない | high |

分割の理由: 判定（純粋な規則）、Runtime の登録、Editor の入口、配布の単位は別々に失敗し、確かめ方も違う。SU-2 より先に SU-3 を出すと、範囲外の古い root が警告なしに読める状態で利用者に届く。よって SU-2 → SU-3 の順を変えない。SU-1 と SU-2 は並行できる。

SU-2 の契約（A1 への入力）:

- 範囲の一覧は Play の前に固定し、最初の load の前に登録と一緒に渡す。一覧の digest を base の指定と組にして渡し、digest があるのに一覧が無い・読めない・合わない時は起動の失敗にする。範囲なしで続けない。
- 比べるのは (logical key, kind, 実効の表現)。GUID の照合は Editor で終える（Runtime の Scene の entry は GUID を持たない）。
- 判定は、fallback の後に実際に選んだ entry の表現で行う。上書きから選んだ entry は警告しない。同じ key でも、範囲に無い表現を base から読めば警告する。
- 供給の宣言との違いの Warning は、範囲がある時は出さず、供給・利用目的・範囲の件数を 1 行で出す。
- **着手前の確認（Windows 担当）:** manifest が 4 MiB を超えると publish は閉包の記録を落とす（`ContentTransportPublisher:186`）。`all-full` で落ちるなら、この設計では常に利用不可になる。`all-full` の `transport.json` の大きさと `sourceClosure.version` を 1 回確かめる。Unity の build を伴うので、費用を owner に諮ってから行う。超える時は SU-2 に進まず、記録を別 file に分ける案で §2 を改訂する。
- 警告は読み込みの結果・選ぶ層・取得を変えない。警告の後の失敗は今の失敗の種類のままにする。

SU-3 の実機確認（Windows、限定実行）: `all-full` を発行・取得し、`spring-full` を選び、(1) 編集なしで build 0、(2) Spring だけの asset、(3) Spring と Summer が共有する Texture を編集し、作った root・表示・Summer の読み込みの成功と警告・再 Play の build 0 を確かめる。続けて `all-full` に切り替え、取得 0 で Summer も新しい版になることを確かめる。費用は SU-3 の A1 で owner に諮る。

### 4.2 同じ目的の経路を保つ方法

供給と利用目的が同名なら、判定・範囲の一覧・範囲外の警告を通さず、今の経路をそのまま使う。contentSet・pin・選んだ base の記録・保持の根の key も同じになる。同名で名前・表現・既定値が違う共有ビルドを拒む `CompareDeclaration` は、この経路に残す。

供給が別名の時は、取得・pin・選んだ base の記録・保持の根を供給の contentSet で引く。同じ供給を使う利用目的は同じ revision を共有する。上書きの contentSet は利用目的の名前から作るので、利用目的ごとに分かれる。再利用の鍵は base の 5 欄と利用目的の宣言を含むので、供給の revision か利用目的が変われば作り直す。

### 4.3 PR #402（独立化）への影響

| 工程 | 影響 | いつまでに |
|---|---|---|
| X6a 入力と逆引き | なし。無タグの候補と影響する root の計算だけで、宣言名も供給も扱わない | 待たない |
| B 共有版と自動差分 | あり。(1) base の識別と利用側の宣言を別の入力にする。(2) 名前の一致を利用可否の契約にしない。欠けた root を手元で補うかは経路の方針で、完全 checkout を求める B は今の計画どおり拒んでよい | B の凍結前に左の 2 点 |
| C1 起動 | 小さい。起動に渡す値に、任意の範囲の一覧が増えうる | C1 の凍結前に SU-2 の契約 |
| C2 登録 | あり。C2 が分離する登録の層に SU-2 が警告を足す。範囲の判定は登録の層に置き、AssetManagement の adapter に置かない | SU-2 を先に終えるのが望ましい。C2 が先なら、範囲の差し込み口を C2 の A1 に入れる |
| C3 assembly | なし。root の形式を変えない | — |
| D ホスト接続 | あり。起動値は利用側から渡す。独立の経路では範囲を省略でき、省略時は供給の全 root を使う | D の凍結前に SU-3 の結論 |
| E 実証 | 今の A・B・C は供給と利用が同じ範囲で、この問題を通らない。範囲外の root 1 件を足して「警告して読めること」を確かめるか、対象外と明記するかを選ぶ | E の凍結前 |

**独立化の前に実装を終える必要は無い。契約の先行で足りる。** 根拠: 独立化の最初の利用形は供給と利用が同じ範囲で、本書の判定では「全て含む」の自明な場合になる。X6a は判定に触れない。逆に B を名前の一致のまま凍結すると、独立化の利用者向けの契約に「同名の目的ごとに発行する」が入り、後で変えると既存利用者の手順が変わる。よって B の凍結前に、上の表の 2 点の合意だけが要る。

## 5. 検証（SU-1）

| 条件 | 判定必須のテスト |
|---|---|
| AC1 | `SampleGameSupplyTests`（表の 7 行を 1 件ずつ。期待値は表から書き、判定の出力から作らない） |
| AC2・AC3・AC6 | `ContentSupplyCheckTests` |
| AC4 | `SharedBuildChoiceTests` |
| AC5 | `ContentOverlayPlannerTests`、`PlayEntryCandidatesTests`、`SampleGameBuildPurposesTests` と、呼び出し 0 の検索 |

- 起点の filter: `ContentSupplyCheckTests|SharedBuildChoiceTests|SampleGameSupplyTests`
- offline .NET の証拠: なし（対象の型は EditMode の assembly にある）
- 15 分以上の実行: なし（見込み。Windows 担当が実績で確かめ、超えるなら凍結前に諮る）
- 誤った実装の patch: (P1) 実物の段で表現を比べない判定 → AC2 の「同じ GUID で表現が違う root」が落ちる（宣言の段では Full と Whitebox の GUID が必ず違うので検出できない）。(P2) 記録なしを「全てある」と扱う判定 → AC3 が落ちる
- 全回帰ゲート: 流さない（製品経路から呼ばない）
- 操作・実行時・目視: 対象なし。高コスト証拠: なし。照合 script: なし
- 機械検査: `docs-audit`、`contract-audit`

### 5.1 A2 の独立レビューと A3 の採否

同じモデル系列の別 session が 3 件を並行で見た。互いの所見は渡していない。同系列なので共通の見落としはありうる。固定 base は §0。

| 観点 | 入力（SHA-256） |
|---|---|
| 目的（目的・利用者の原文だけ） | 2f717538d46b79b817e5ca3b752f1272f111e3439cf7f28ecc27f8a7fefe4dfe |
| 代替構成（§1 だけ。初稿は渡していない） | 537210c2770929d8f6681bda43474cdc2bf708f68da8ee9e35050e9aa9ba36c5 |
| アーキテクチャ（A1 の全文と固定 base） | 5b23452c8b616bcad7e474623deb7dc897b730ac18bcd8828458f0f4d74d79f3 |

**目的**

- 採用: 範囲外の編集が反映されないことを知らせる（§2.4）。確かめた共有ビルドと使う物を同じにする（I6）。所在や識別値の手入力、別の版への自動切り替えを作らない（§2.2）。
- 不採用: 警告だけで進む動作を全て無くす案。範囲外の読み込みは、レビューの後の owner 裁定（D-1）で警告にした。範囲内で手元に source の無い root を通知して続けるのは、部分 checkout についての owner の裁定なので変えない。script などの不一致を Play 前に全て確かめる案は、同じ目的の経路にも無い限界で、工程 B が所有する。

**代替構成**

独立に同じ骨格（供給と作業範囲の分離、root での照合、Runtime での範囲外の拒否）に至った。

- 採用: manifest の宣言を供給側の手元の宣言と照合する。範囲を表現まで含めて持つ。最初に開ける経路を Built + local edits に絞る。範囲外であることを利用者に分けて示す。§1.2 の記述の補正。
- 不採用: 担当者が「目的 → 供給」の対応を 1 行ずつ書く案。発行している名前の一覧なら目的が増えても書き足さずに済み、対応は判定から決まる。候補は手元の宣言だけから決まるので、取得元の状態で結果が変わる「自動選択」の欠点は無い。
- 不採用: 供給に無い表現や範囲を件数を示して上書きで補う案。大量の手元 build に化けるので、宣言の段で止める。

**アーキテクチャ**（阻害 3、要修正 6、軽微 3）

- 全件採用（revision 1 の時点）。internal をまたぐ参照の解消（§3）、検出できない patch の置き換え（§5）、I3 の経路の誤りと単位の供給の拒否（§2.2、§2.6、SU-4）、I1〜I3 を別名の供給に限ること、部分 checkout の kind の扱い、範囲の渡し忘れの検出、`all-full` の記録の上限の確認、保持の根、工程 B へ渡す契約の縮小、AC1・AC4 と Runtime の比較項目の明確化。

**revision 2（D-1 の裁定）**

- 代替構成とアーキテクチャの 2 件は、範囲外を拒む設計を前提に見た。警告に変えたので、代替構成の「範囲外の拒否」は不採用になり、アーキテクチャの「取得の経路も塞ぐ」は不要になった。取得の 3 経路は SU-4 の節約の対象として残す。「範囲の渡し忘れの検出」は、警告が黙って消えるのを防ぐために残す。
- 目的・利用者の文は変えていないので、目的レビューのやり直しは不要。
- **この変更は独立レビューを受けていない。** Runtime の変更は拒否をやめて小さくなる方向なので A2 は再実施せず、外部計画レビューで §2.4・§2.6 の I3・§4.1 の SU-2 を見る。

## 6. Phase B 実装結果

未着手

## 7. Phase C

未着手

## 8. Phase C'

未着手

## 9. Phase D

未着手
