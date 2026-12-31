# 共有ビルドの供給範囲と Play の利用範囲の分離

## 0. 引継ぎ票

- type: slice（最初の実装単位 SU-1 と、後続の分割案 SU-2・SU-3）。risk: high（公開面、起動と登録の契約、実体の寿命）
- status: 動作確認 完了（期待との差なし、未実施なし）の後、外部実装レビューの指摘を修正し、develop を取り込んだ。レビュー（発見 C・独立レビュー）は阻害 0 件で完了、判定 C は GO。Phase A は revision 6、凍結済み。branch: `claude/project-thread-5t39kf`。PR base: develop
- implementation base commit: b1a69bc42ad951b4ab057ea510b261486b9b90b9（develop の取り込みの後の base。B の時の base は 8ff9a8fe105f24da636689591a10b290bef15d7d）
- implementation head commit: 69e5a8ad82d60dd59761478a90b1ceba2a80f8a7
- A3 凍結記録（revision 6）: 承認者 owner（root）、2026-12-31、対象 `00a90931`。根拠: 主担当が「外部レビューを反映した計画（revision 6）を凍結しますか」と選択肢で問い、owner が「凍結する」を選んだ。問いには「実装には進まず、開始は別に確認する」と書いた。凍結の commit は、この記録と §5 のテストの書き方の補足だけを足し、条件の意味と合否を変えない
- owner: root。created: 2026-12-31。expires: 2027-02-28 または置換 revision
- harvest to: Architecture 35（Play の入口と利用者の設定）、18（上書きの計画と利用可否の判定）、13（範囲外の警告の契約。SU-2）
- Phase A snapshot、Phase B result、evidence bundle、C' blind bundle: 未生成
- owner の決定（2026-12-31、chat。Phase B の開始の時）: (1) Phase B の開始を承認。(2) 凍結した計画に無かった T1 の起点を承認（§5 のテスト class と、変えた型を参照する既存の class だけ）。(3) 全回帰ゲートは全 EditMode を 1 回、マージ前の最終の head で流す（1 回 約 34〜50 分の見込み）
- 引継ぎ票: 証拠の監査まで終わった。次は Phase D の文書を反映した最終の head で、全回帰ゲート（全 EditMode、1 回。結果は PR の本文に書く）。PR・push・状態ブロックは進行役が行う。[PR #402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) は変更しない

## 1. 目的・利用者・現況（A0）

### 1.1 目的と利用者

- 目的: 共有ビルドを開発者の作業範囲ごとに作り分けなくても、広い範囲を含む共有ビルドを使って、開発者が選んだ範囲だけを手元の編集を反映して Play できるようにしたい。開発者には必要なことだけを設定させ、その共有ビルドが使えるかを確かめられない時に、古い内容や違う内容で動いたことにしない。
- 利用者: Unity プロジェクトで編集と Play を繰り返す開発者と、そのプロジェクトの共有ビルドを用意する担当者。

依頼の問いは「何を公開すれば利用者はうまく設定できるのか」である。SampleGame は 1 つの具体例として扱い、季節などのゲーム固有の語彙を BuildSystem に入れない。将来 SceneSystem や AssetManagement を使わない既存の Unity プロジェクトでも同じ仕組みを使えることを考える。

### 1.2 現況（base で確認）

1 つの Build Purpose（名前・root・tag の filter・表現の選び方・runtime 既定値）が、次の 3 つを同時に決めている。

| 決めていること | 場所 |
|---|---|
| 共有ビルドと手元が何を build するか | `BuildPurposeResolver`、`SampleGameBuildPurposes`（6 宣言） |
| どの共有ビルドを取得・pin・保持・選択するか | `ContentAcquireLauncher:486-504`、`ContentPinFile`、`ContentBaseSelection`、`PlayEntryCandidates:93`。どれも宣言の名前を contentSet として使う |
| 何を Play するか（表現の主値、runtime 既定値） | `PurposeLaunchSettings`。値は手元の宣言でなく、**共有ビルドの manifest に記録された宣言**から置く |

目的が違う共有ビルドは次の 4 段で落ちる。

1. 取得・pin・選択が、選んだ宣言と同じ名前の contentSet しか見ない。
2. `VerifyPlayLauncher.CompareDeclaration:359` が、名前・表現の主値・runtime 既定値の完全一致を求める（目的 build と単位の候補の両方。同じ関数を検証 Play と published directory の受け取りも使う）。
3. `BuildContentCoordinator.ValidateOverlay:186` が、base と違う名前の宣言の上書き build を拒む。
4. host の登録（`PlayEntryHostDefinition`）に、選んだ宣言と違う共有ビルドを指す場所が無い。

**Runtime の登録は名前では止まらない。** 上書きは「作った時の base の記録」と「実際に登録した base」を照合する（`BuildContentOverlayBase.FindMismatch`）。両方が `all-full` なら、選んだ目的が `spring-full` でも合う。`ValidateOverlay` の注記は「重ねられない物になる」と書くが、実測（§4.1 の M-2）では登録できた。注記は SU-1 で直す。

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
- 計画の分類（`Classify`）は base の宣言名を見ない。範囲内で base に無い root、範囲外で編集が当たった root（`NotInLocalSelection`）を、別名の base でも区別して返す（M-2 で確認）。
- 1 つの Play に重ねられるのは base 1 つと上書き 1 つ。別の directory へ上書きを足しても、base の Scene が直接参照する asset は base の版のままである（[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）」）。

名前の照合は、同名で中身の違う共有ビルドを黙って使わないために置かれた（[Play Content 解決](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の G08）。同じ文書は「宣言名の一致は互換を意味しない」とも書く。目的の違う共有ビルドを使う設計の検討は、進行中の計画と Architecture を検索した範囲では見つからない。

### 1.3 制約・対象外

- 編集の自動検出、影響する root だけの再 build、再 Play の build 0 回、共有ビルドを書き換えないこと、同じ目的の経路の動作を保つ。
- 依存の一覧、上書きの対象、登録順の手入力を増やさない。
- Game → Framework、Editor の隔離、BuildSystem と AssetManagement の相互非依存を守る。
- 対象外: Player の base の選び方（Player と同じ build に限る現契約）、複数の共有ビルドの同時登録、Play 中の作業範囲の切り替え、CI の設定変更、script・Packages・設定の一致検査の新設（同じ目的の経路にも無い既存の限界。[PR #402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の工程 B が所有する）。

## 2. 設計と最低条件

### 2.1 考え方

**共有ビルドを base に使えるかは、名前でなく中身で決める。** 中身の答えは、計画（`ContentOverlayPlanner`）が既に出している。base の閉包の記録と手元の選択を突き合わせ、範囲内で作り直す root、base に無い root、範囲外で編集が反映されない root を返す。これを唯一の答えにし、別の判定を足さない。名前は、どの共有ビルドかを指す識別子に下げる。

用語は 3 つに分ける。Workset は新しい型にしない。

| 用語 | 意味 | 決める人 |
|---|---|---|
| 利用目的 | 今 Play する宣言。範囲・表現・runtime 既定値を決める（既存の Run Purpose） | 開発者が選ぶ |
| 供給 | その Play の base にする共有ビルド。contentSet・revision・target・digest で特定する | 機械が、担当者の書いた一覧から選ぶ |
| 利用範囲 | 利用目的を手元の graph に当てた root の一覧（logical key・kind・表現・GUID）。作り直しの対象の上限 | 機械が導く |

### 2.2 公開するもの（利用者の設定）

| UC | 利用者が決めること | 誰がいつ | 機械が決めること | 入力の正当化 |
|---|---|---|---|---|
| 共有ビルドを用意する | `SharedBuilds`: 共有ビルドとして発行している目的の名前の一覧。順は優先順。省略可 | 担当者が開発時に host の登録へ 1 回 | どの目的にどの共有ビルドを使うか | 何を発行しているかは project の事実で、手元からは分からない |
| 範囲を選んで Play する | 利用目的と経路（今と同じ） | 開発者が必要な時 | 供給、取得、起動値 | 今日どこを触るかは開発者しか知らない |
| 編集して Play する | なし | — | 編集の検出、作り直す root、再利用、上書きの登録 | — |
| 版を固定する | pin（任意、今と同じ file） | 開発者か project の道具 | pin した供給の検証 | 再現したい版は人が決める |

- 目的ごとの対応表は書かせない。担当者が書くのは発行している名前だけで、`spring-full` に `all-full` を使えることは機械が判定する。
- 開発者に新しい設定は無い。窓は「利用目的 / 使う共有ビルドと revision / 作り直す root の数 / 範囲外で反映されない編集の数 / 使えない理由」を出す。
- 一覧が空なら、今と同じく同名の共有ビルドを使う。

供給の決め方は、上から最初に当たったものとする。(1) 利用目的と同名の pin があれば、その pin。(2) 同名が `SharedBuilds` にあれば同名。(3) `SharedBuilds` の順で、利用目的の root を宣言上すべて含む最初の目的。(4) 同名（今の動作）。含むかは、両方の宣言を同じ手元の graph で解き、選ばれた候補（stable key）の集合の包含で見る。表現が違えば候補も違うので、`all-full` は `spring-whitebox` を含まない。手元の graph で解けない目的は、理由を残して飛ばす。選んだ供給が取得できない・使えない時に、次の候補へ黙って移らない。

**供給を別名にできるのは、経路 Built + local edits だけとする。** Built、Built + open scenes、検証 Play、published directory の受け取り、Player は、`SharedBuilds` を書いても常に同名で、今と同じに動く。同名の共有ビルドを発行していなければ、今の「候補なし」に「Built + local edits なら `SharedBuilds` を使える」と添える。

決める時点:

- `SharedBuilds` が空、同名の pin がある、同名が一覧にある時は、graph を読まずに同名を返す。それ以外は手元の graph を 1 回読む。
- 利用目的自身が手元で解けない時と、host が起動資源か tag の方針を持たない時は、同名を返す（今の失敗の理由がそのまま出る）。
- 決めるのは、押下・取得の開始・Editor の起動後の回収（1 回）だけ。押下の供給は固定し、取得を待った後に選び直して違っていれば「選択が変わった」で止める。
- 画面の表示は計算しない。直近の Play と取得の記録にある供給を出し、記録が無ければ「Play の時に決まる」と出す。

### 2.3 別名の供給を使う条件

1. manifest に記録された宣言が、手元の**供給側**の宣言と一致する（同名で中身の違う共有ビルドを拒む今の守りを残す）。
2. base の閉包の記録が `Present` である。計画が読んだ状態を、計画の結果に載せて見る（編集も欠けも 0 件だと、分類の結果だけでは記録が無い時と区別できない）。無い・未対応・壊れているなら比べられないので使わない。
3. 計画の結果に「範囲内なのに base に無く、手元でも作れない root」（理由 `NotInBase`）が無い。
4. 利用範囲の答えを、base の別の表現が隠さない。key と kind ごとに、手元の選択が主値の表現を持たず Full で答えるはずなのに、base の閉包の記録に同じ key の主値の表現があれば使わない。

3 は計画が返した理由を読むだけで、分類をやり直さない。手元に source が無くて作り直せない root（理由 `SourceAbsent`）は、今の規則のまま通知して続ける（2026-11-23 の owner 裁定）。`NotInBase` だけを止めるのは、要求が必ず失敗するとは限らないためである。Whitebox の root が無く、供給が同じ key の Full を持つと、`Resolve` は Full を返して成功する。入口の文言「requesting them fails」にも反し、違う内容で動くことになる。

4 が要るのは、`Resolve` が要求の表現を上書き → base の順に引いてから Full へ落ちるためである。例: 供給 `spring-full-whitebox` に K の Full と Whitebox があり、手元では K の Whitebox の宣言を外して Full を編集し、`spring-whitebox` で Play する。手元の選択は両方とも K の Full なので供給は選ばれ、計画は K の Full を上書きに入れる。しかし起動の主値は Whitebox なので、上書きの Full より先に base の古い Whitebox が載り、編集が見えない。Whitebox の側に編集が当たらなければ通知も出ない。編集が無くても表現が違う。同名の供給でも同じ事は起きうるが、既存の動作なので SU-1 では変えない（§4.2）。

条件 1 は候補の検証の中で、2〜4 は計画の直後、状態で分岐して早く返る前に見る。どれも build と Play の前に止まる。

別名の供給が単位に分けた revision の時も使わない（SU-3 まで）。これは「候補なし」と別の理由で拒む。候補なしにすると、入口が無駄な取得を始め、直らない回復の案内（検証 Play で利用目的を build する）を出すためである。

同名の供給にはこの条件を足さない（§4.2）。

依頼にある組の答え:

| 供給 → 利用目的 | 結果 | 理由 |
|---|---|---|
| `all-full` → `spring-full` | 使う | 必要な Full の root を全て含む |
| `spring-full` → `all-full` | 選ばれない | Summer 以降の root が無い。3 季節分の手元 build に化けない |
| `spring-full-whitebox` → `spring-full` | 使う | Full の root を全て含む |
| `spring-full-whitebox` → `spring-whitebox` | 使う | root を全て含む。起動の主値は利用目的の Whitebox を置く（I4） |
| `all-full` → `spring-whitebox` | 選ばれない | tag は含むが Whitebox の root が無い |
| `spring-full` → `spring-planner-whitebox` | 選ばれない | 同上。runtime 既定値の違いだけなら利用側の値を置けば足りる |
| `bs4-spring-full` → `spring-full`（同じ選択・違う名前） | 使う | 名前は比べない |
| 必要な root の一部が欠けた古い共有版 → `spring-full` | 条件付き | 手元で作れる root は計画が上書きに入れる。作れなければ条件 3 で使わない |

| 観点 | 扱い |
|---|---|
| 宣言名 | 供給を特定する識別子として残す。使えるかの判断には使わない |
| tag・Variant | 比べない。root と表現に解いた結果で比べる |
| root 集合・Representation | 計画の今の規則（key・kind・表現・GUID）で比べる。余分な root は許す |
| 直接参照先の asset | 共有ビルドの各 root は自分の依存を含む。手元との差は既存の編集検出が見つける |
| 付随 asset・起動用 asset | root として同じ計画に入る |
| runtime 既定値・表現の主値 | 比べない。利用目的の値を起動に置く。build の中身を変える値は宣言の選択に現れるので root の差で分かる |
| target・root schema・digest | 今と同じ完全一致と検証 |
| script・Packages・設定 | 今と同じく検査しない。目的が違うことで増える危険は無い。検査は工程 B が持つ |

### 2.4 共有 asset を編集した時

Spring と Summer の Scene が同じ Texture を直接参照し、供給が `all-full`、利用目的が `spring-full` の例。

1. Spring の参照元だけを上書きに入れる。Summer は作り直さない。
2. Summer の root は base に古い Texture のまま残り、この Play でも読める。Spring を出したまま Summer を読むと、新旧の Texture が同時に載る。
3. Summer に編集が反映されないことは、計画が `NotInLocalSelection` として見つけ、Play の前に入口と Console へ root の名前つきで出す。今の文言は file の欠けや base の新しさを原因に挙げるので、別名の供給では「選んだ範囲の外なので共有ビルドの内容で載る。反映するには広い目的を選び直す」と分け、総数を先に出す。Console の一覧は先頭の 8 件だけで、M-2 では全て Autumn になり Summer の名前が出なかった。残りは入口の窓で見る。読む時の警告は SU-2 が足す（D-1）。
4. Summer だけに効く編集も同じ通知に出る。止めない。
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
| E **root で比べ、既存の計画の答えを使う** | なし（担当者に一覧 1 つ） | 範囲内は高い。範囲外は古い内容がありうる（通知と警告） | 範囲内だけ | **採用**。既存の resolver・閉包の記録・計画・再利用を使う |
| F Workset と互換表の新しい manifest | 定義と保守が要る | 高い | 範囲内だけ | E の一覧は導出できるので、保存する正本を増やす利点が無い |
| G 単位に分けた配布だけで解決 | なし | E と同じ判定が要る | 範囲内だけ | 転送量の対策として E の後に組み合わせる（SU-3） |

E の費用: directory 全体を 1 つで配る形では、範囲外の分も最初に取得・検証・保存する。どの利用目的でも同じ revision を共有するので、目的を切り替えた時の再取得は無い。`all-full` の content は 547 file、約 11.9 MiB だった（M-1）。SampleGame では負担が小さい。大きい project で減らすのは SU-3 が持つ。

### 2.6 進める最低条件（全体の契約）

| 条件 | 崩しうる経路（探索の境界: Editor の Play 入口、`Editor/Build/Content`、`Runtime/BuildContent`） | 担当 |
|---|---|---|
| 不変 I1（別名の供給）: 範囲内の root と表現が揃わないまま Play に入らない | `Resolve` の Full への fallback。base にだけ残る主値の表現が、上書きの Full を隠す経路。供給の包含の比較で表現を落とす変更 | SU-1 |
| 不変 I2（別名の供給）: 閉包の記録が `Present` でない供給を使わない | 記録なし（上限超過を含む）で planner が path 比較に落ちる経路。範囲外の編集の通知も出なくなる | SU-1 |
| 不変 I3（別名の供給）: 範囲外で編集が反映されない root を、Play の前に必ず知らせる | `NotInLocalSelection` を表示から落とす変更、文言が原因を偽る経路 | SU-1 |
| 不変 I4: 起動の表現と runtime 既定値は利用目的の値である | `PlayEntryCandidates` の `recorded.representation` / `runtimeDefaults` | SU-1 |
| 不変 I5: 同名の供給を使う経路の判定・起動値・上書きの鍵・build 回数を変えない | 供給の引数の追加で contentSet・pin・保持の根の key が変わる | 全部 |
| 不変 I6: 選んだ供給と、上書きが記録する base と、登録した base が同じである | 供給の選択の後に pin・記録を読み直す経路。合間の回収（`ContentRetentionHost.ProductInputs`）と起動の根（`PlayEntryRecord.LaunchOf`）は利用目的の名前で根を書く。根は contentSet が違う entry を守らない（`ContentRetentionRecords.Protects`） | SU-1 |
| 成立 S1: 手元の編集が無ければ build 0 回、編集があれば利用範囲内の影響する root だけを作り、同じ編集の再 Play は 0 回 | — | SU-1 |
| 成立 S2: 担当者の一覧 1 つと開発者の利用目的の選択だけで Play に入れる | — | SU-1 |

### 2.7 SU-1 の問いと受け入れ条件

問い: `SharedBuilds` を 1 つ書けば、`all-full` を base に、`spring-full` を選んで手元の編集を反映した Play ができるか。経路は Built + local edits、目的 build の形だけ。

| 受け入れ条件 | 合格例と反例 |
|---|---|
| AC1（S1・S2）編集なし | `all-full` を取得済みで `spring-full` を選び、build 0 回で Play に入る |
| AC2（S1）Spring だけの asset を編集 | 影響する Spring の root だけを作り、表示が変わる。再 Play は build 0 回 |
| AC3（S1・I3）Spring と Summer が共有する asset を編集 | Spring の参照元だけを作る。Summer の root が、範囲外という理由で Play の前の通知に入る。`all-full` へ切り替えると取得 0 で Summer も新しくなる |
| AC4 供給の選択が §2.2 の順に決まる | 本番の宣言 6 件で §2.3 の表の 7 行。含む目的が 2 つなら `SharedBuilds` の順。登録に無い名前・重複は例外。季節でない合成 graph でも同じ |
| AC5（I1・I2）使えない供給で Play に入らない | 反例: 記録が Missing・Unsupported・Invalid で、編集も欠けも 0 件。供給が単位に分けた revision（取得を始めない）。範囲内の Whitebox の root が無く source も無いが、供給に同じ key の Full がある。手元で K の Whitebox の宣言を外し Full を編集したが、供給に K の Whitebox が残る（編集の有無の両方） |
| AC6（I4）起動値が利用目的の値になる | 供給 `spring-full-whitebox`、利用目的 `spring-planner-whitebox` で、起動の主値が Whitebox、`world:cellCompanionSet` が Planner になる（主値と既定値の両方が供給と違う組。`spring-whitebox` は既定値が供給と同じなので、取り違えを見逃す） |
| AC7（I5）同名の経路が変わらない | 既存テストの期待値を変えずに通る（機構の file の一覧を固定する `PlayHostBoundaryTests` に新規 file を足すのは例外）。`SharedBuilds` を書かない host も同じ。反例: `SharedBuilds` に `all-full` だけを書き、install 済みの `spring-full` を経路 Built で Play できなくなる |
| AC8（I6）取得・押下・上書き・回収・起動の根が同じ供給を使う | 反例: 供給が `all-full` の Play の起動の根が `spring-full` の contentSet で書かれ、使用中の `all-full` を守らない（M-2 で名前の食い違いを観測。守られないことは code の読み） |
| AC9（I6）待つ間に供給が変わらない | 反例: 取得の間に同名の pin を書くと、待った供給と違う物で Play に入る |

- GO: AC1〜9 を満たす。NO-GO: 別名の base に上書きを登録できない、または中身を比べるのに計画の外の判定が要る。
- 停止規則: 最低条件を満たし反証がなければ終了する。新しい問いは後続へ送る。
- 答えない問い: 読む時の警告（SU-2）、単位の取得の削減（SU-3）。

### 2.8 人間の裁定と未決事項

- **D-1 利用範囲の外を読もうとした時: 警告だけで読ませる（owner 裁定 2026-12-31）。** 範囲外で古い内容と新しい内容が混ざることを許す。範囲内の root が揃わない場合には当てない（§2.3）。
- **D-2 その警告を出す範囲: 古い内容になる root だけ（owner 裁定 2026-12-31。[PR #403 の記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#issuecomment-8241773791)による）。** 計画が「範囲外で編集が当たった」と挙げた root を読む時に 1 回警告する。範囲外でも内容が正しい root には出さない。
- **D-3 凍結前の実測の費用: 行う（owner 裁定 2026-12-31）。** 実施済み（§4.1）。
- 残る未決事項は無い。

## 3. 責務マップ（SU-1）

パスは `unity/Assets/OneStarMaker/Scripts/Editor/` から。行数は現在の値。

| ファイル | 責務と変更理由 | 公開 |
|---|---|---|
| 新規 `Play/SharedBuildChoice.cs`（約 150） | 経路・利用目的・`SharedBuilds`・pin の有無から供給の宣言を 1 つ決める。候補の集合の包含だけを見る。状態を持たない | internal |
| `Play/PlayEntryHostDefinition.cs`（55）、`Play/PlayEntryHost.cs` | `SharedBuilds`（省略可）を受け、固めた値に写す。登録に無い名前・重複はここで拒む | **public 1: `SharedBuilds`** |
| `Assets/SampleGame/DependOnAll/Editor/Build/SampleGamePlayHost.cs` | `all-full` を登録する | — |
| `Play/ContentAcquireLauncher.cs`（1026） | 取得の写しが供給と利用目的を別に持つ（§4.2） | 変更なし |
| `Play/PlayEntryCandidates.cs`（337） | 供給と利用目的を別の引数で受ける。manifest の照合は供給、起動値と最初の Scene は利用目的 | 変更なし |
| `Play/PlayEntryInterceptor.cs`（533）、`Play/PlayEntrySelection.cs`、`Play/PlayEntryTransaction.cs` | 押下で決めた供給を固定し、pin・記録・候補・計画に同じ値を渡す。待った後の食い違いで止める | 変更なし |
| `Play/PlayEntryDecision.cs`、`Play/PlayRefusal.cs` | 供給の欄。単位の revision と §2.3 の条件による拒否を「候補なし」と分ける | public の enum `PlayRefusalCode` に値を足す |
| `Play/PlayEntryOverlay.cs`（272）、`Play/PlayOverlayPreparation.cs`（96） | 計画の直後に条件 2〜4 を見る。供給の宣言名を build の要求へ渡す。別名の時だけ範囲外の文言を分ける | 変更なし |
| `Play/PlayEntryRecord.cs`（826）、`Play/ContentRetentionHost.cs`（293） | 供給の contentSet を記録に持ち、起動の根と回収の根に使う。reload で閉じる時も欄を写す。欄が空の古い記録は利用目的の名前で読む | 変更なし |
| `Play/PlayStateReader.cs`、`Play/PlayStateView.cs`、`Play/PlayStateRows.cs`、`Play/PlayEntryWindow.cs` | 記録にある供給の行を足す。計算はしない。`PlayEntry.ReadPin` は今のまま利用目的の名前の pin を返し、その意味を文書に書く | 既存の行の仕組みで出す。新しい member なし |
| `Build/Content/ContentOverlayPlan.cs`、`Build/Content/ContentOverlayPlanner.cs`（372） | 計画が読んだ閉包の記録の状態と、base の主値の表現に隠される key を結果に載せる。主値は計画の入力の宣言から取り、解決の順は `ContentDirectoryLayers` と同じ規則を写す。分類は変えない | **public 2: 別名の base として使えない理由の一覧（空なら使える）** |
| `Build/Content/BuildContentReport.cs`（要求の型）、`Build/Content/BuildContentCoordinator.cs`（294） | 要求に base の宣言名を任意で足す。`ValidateOverlay` の (2) は、渡された名前と base の記録の名前を比べる。省略時は今の比較。注記も直す | **public 3: 省略できる引数 1 つ** |

- 要求へ渡す名前は `SharedBuildChoice` の結果から取る。計画の base の記録から写すと、同じ値どうしの比較になり検査の意味が無い。
- public 2 と 3 が要るのは、`OneStarMaker.Editor` から `Build.Content` の internal が見えないためである（friend は test だけ）。
- `ContentSourceClosure` の形式、Runtime、計画の分類、`CompareDeclaration` の中身は変えない。新しい asmdef・参照・friend は無い。
- 起動値を利用目的にすると、供給の宣言との違いを出す Runtime の既存の Warning（`WarnOnDeclarationMismatch`）が出る。M-2 は主値と既定値が同じ組だったので出なかった。違う組（`spring-full-whitebox` → `spring-whitebox`）では毎回出るはずで、内容は事実なので SU-1 では残す。
- 大きい既存 file に決定を足さない。決定は `SharedBuildChoice` に置き、引数と呼び出しだけを足す。

この表は実測とアーキテクチャの再レビューの結果で直した（§5.1）。

## 4. 分割と順序

### 4.1 実測とスライス

**凍結の前の実測（2026-12-31 に実施）。** Windows PC 1 台、Unity 6000.6.9f1、計画の commit 33708071。`all-full` の build は 1 回。原記録はその PC に置き、公開していない。

- **M-1 記録は残る:** `transport.json` は 1,029,582 bytes（上限 4 MiB の約 25%）、`sourceClosure` は版 1（root 454）。単独で直列化した大きさは `sourceFiles` 430,511、`sourceClosure` 350,352、`files` 96,260、`index` 61,536 bytes。content は 547 file、12,521,864 bytes。batch 全体は 791.6 秒（`Library` の無い状態からの import を含む）。
- **M-2 別名の base に重ねられる:** 名前の照合だけを外した使い捨ての変更（4 file）で、Runtime と planner を変えずに、`all-full` の上で `spring-full` を Built + local edits で Play した。

| 場面 | 結果 |
|---|---|
| 編集なし | 上書きの build 0 回。登録は成功 |
| Spring の Scene 1 つを編集 | root 1 件を build。表示が変わり、再 Play は build 0 回 |
| 両季節が使う Material を編集 | 範囲内の 112 件を build（18.9 秒）。範囲外の 324 件は全て `NotInLocalSelection`。Summer も読め、元の色のまま |
| 続けて `all-full` へ切り替え | 取得 0 回。436 件を build（29.9 秒）し、Summer も新しい色になった |

見つかった事: 起動の根が供給と違う名前で書かれる（§2.7 の AC8）。範囲外の通知の文言が原因を偽る（§2.4）。共有する asset は Texture でなく Material で試した（Scene が直接参照する Texture が無い）。確かめていない事: 主値や既定値が違う組の起動値、Texture、別の PC からの取得、入口の窓の表示。

| 順 | スライス | 終わった時に言えること | risk |
|---|---|---|---|
| 1 | **SU-1 別名の供給で Play に入る** | `SharedBuilds` を 1 つ書けば、`all-full` を base に `spring-full` を編集して Play できる | high |
| 2 | **SU-2 読む時の警告** | 範囲外の古い内容を読んだ時に、その場で分かる | SU-2 の A1 で決める |
| 3 | **SU-3 単位の取得** | 範囲外の単位を、要求されるまで取得しない | high |

- 閉包の記録を別 file に分けるスライスは、今は作らない。M-1 の余裕が大きいためである。manifest は root と source の数で増えるので、大きい project で上限に迫れば行う。形は[補足案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#issuecomment-8241828344)を入力にする。`sourceFiles` は記録より大きく manifest に残るので、分けても減るのは約 3 分の 1 になる。
- 最初のスライスを、利用者に届く縦の 1 本にする。呼び手の無い判定だけを先に作っても、設計が成り立つかは分からない。
- SU-2 を SU-1 の前提にしない。閉包の記録が `Present` の供給だけを使うので、範囲外の古い root は SU-1 の時点で Play の前に知らされる。
- SU-2 は、計画が挙げた root の一覧だけを Runtime に渡し、base から読む時（`ContentDirectorySession.ResolveForLoad`）に 1 回警告する。渡らなくても Play の前の通知は出ているので、起動の失敗にはしない。`Loadable` を直接読む参照は対象外になる。
- SU-3 は、SampleGame では効果を測りにくい（約 11.9 MiB）ので、題材を大きい project に寄せてから着手する。先読み・起動の組から外し、要求された時は取得する（対象: `ContentUnitOverlayRequirement`、`ContentUnitSupply`、`RegisteredUnitsProvider`、`ContentUnitStartup`）。

### 4.2 同じ目的の経路を保つ方法

供給と利用目的が同名なら、§2.3 の条件も範囲外の警告も通さず、今の経路をそのまま使う。contentSet・pin・選んだ base の記録・保持の根の key も同じになる。同名で名前・表現・既定値が違う共有ビルドを拒む `CompareDeclaration` は、この経路に残す。

供給と利用目的の名前を使う所を次のように分ける。

| 供給の名前 | 利用目的の名前 |
|---|---|
| 取得の要求と操作の key、pin、選んだ base の記録、候補の contentSet、manifest の宣言の照合、選択・起動の根、取得の結果の contentSet | 起動の表現と runtime 既定値、最初の Scene、手元の選択、上書きの contentSet、再利用の鍵の宣言、記録の利用目的の欄 |

取得の key を供給の名前にするので、`spring-full` と `all-full` から始めた同じ取得は 1 つに合流する。同じ供給を使う利用目的は同じ revision を共有する。上書きの contentSet は利用目的の名前から作るので、利用目的ごとに分かれる。再利用の鍵は base の 5 欄と利用目的の宣言を含むので、供給の revision か利用目的が変われば作り直す。

### 4.3 PR #402（独立化）への影響

| 工程 | 影響 | いつまでに |
|---|---|---|
| X6a 入力と逆引き | なし。無タグの候補と影響する root の計算だけで、宣言名も供給も扱わない | 待たない |
| B 共有版と自動差分 | あり。(1) base の識別と利用側の宣言を別の入力にする。(2) 名前の一致を利用可否の契約にしない。欠けた root を手元で補うかは経路の方針で、完全 checkout を求める B は今の計画どおり拒んでよい | B の凍結前に左の 2 点 |
| C1 起動 | 小さい。起動値を供給でなく利用側から渡す。範囲の一覧は渡さない | C1 の凍結前に SU-1 の結論 |
| C2 登録 | ほぼなし。SU-1 は登録の層を変えない。SU-2 の警告は登録の層に置き、AssetManagement の adapter に置かない | 待たない |
| C3 assembly | なし。root の形式を変えない | — |
| D ホスト接続 | あり。起動値は利用側から渡す。供給と利用が同じなら何も渡さなくてよい | D の凍結前に SU-1 の結論 |
| E 実証 | 今の A・B・C は供給と利用が同じ範囲で、この問題を通らない。範囲外の root 1 件を足して「編集が反映されないと知らされること」を確かめるか、対象外と明記するかを選ぶ | E の凍結前 |

**独立化の前に実装を終える必要は無い。契約の先行で足りる。** 根拠: 独立化の最初の利用形は供給と利用が同じ範囲で、同名の供給の経路をそのまま通る。X6a は供給に触れない。逆に B を名前の一致のまま凍結すると、独立化の利用者向けの契約に「同名の目的ごとに発行する」が入り、後で変えると既存利用者の手順が変わる。よって B の凍結前に、上の表の 2 点の合意だけが要る。

## 5. 検証（SU-1）

| 条件 | 判定必須の証拠 |
|---|---|
| AC1・AC2 | Windows の Editor の Play。作った root・build 回数・取得回数・通知・表示を記録する |
| AC3 | 同上（続けて `all-full` への切り替え）と、`PlayEntryOverlayTests` の通知のテスト |
| AC4 | 新規 `SharedBuildChoiceTests`（合成 graph）と `SampleGameSupplyTests`（本番の宣言と実 map。期待値は表から書く） |
| AC5 | `ContentOverlayPlannerTests`（使えない理由の一覧）、`PlayEntryOverlayTests`（Play の前の拒否）、`PlayEntryUnitTransactionTests`（単位の revision で取得を始めない） |
| AC6 | `PlayEntryCandidatesTests` |
| AC7 | `ContentOverlayPlannerTests`、`PlayEntryCandidatesTests`、`SampleGameBuildPurposesTests` と取得・回収の既存テスト、経路の反例のテスト |
| AC8 | 取得・押下・上書きの base・回収・起動の根に渡る contentSet を 1 つの場面で比べるテスト。起動の根は、記録を保存して読み直した後の値と、供給の欄が無い古い記録の両方を見る |
| AC9 | `PlayEntryAcquisitionTransactionTests` |

誤った実装の patch と、赤になるべきテスト（全て SU-1 で新しく書く。名前はここで固定する）:

| patch | 入れる誤り | 条件 | 赤になるテスト |
|---|---|---|---|
| P1 | 包含を logical key だけで比べる | AC4 | `SampleGameSupplyTests.AllFull_IsNotChosenFor_SpringWhitebox` |
| P2 | 条件 3 を外す | AC5 | `PlayEntryOverlayTests.AliasedBase_MissingWhiteboxWithBaseFull_RefusesBeforePlay` |
| P3 | 起動の根だけ利用目的の名前にする | AC8 | `PlayEntryRecordTests.LaunchRoot_UsesSupplyContentSet_AfterReload` |
| P4 | 計画が条件 2 の理由を返さない | AC5 | `ContentOverlayPlannerTests.ClosureNotPresentWithoutEdits_IsReportedAsUnusableAliasedBase` |
| P5 | 主値を manifest から置く | AC6 | `PlayEntryCandidatesTests.AliasedBase_PlacesRepresentationOfRunPurpose` |
| P6 | runtime 既定値を manifest から置く | AC6 | `PlayEntryCandidatesTests.AliasedBase_PlacesRuntimeDefaultsOfRunPurpose` |
| P7 | 範囲外の通知を結果から落とす | AC3 | `PlayEntryOverlayTests.AliasedBase_OutOfScopeEdits_AreReportedAsOutOfScope` |
| P8 | 経路を見ずに供給を選ぶ | AC7 | `SharedBuildChoiceTests.BuiltRoute_KeepsRunPurposeSupply` |
| P9 | 計画が条件 4 の理由を返さない | AC5 | `ContentOverlayPlannerTests.StalePrimaryHidingLocalFull_IsReportedAsUnusableAliasedBase` |
| P10 | 待った後の供給の比べ直しを外す | AC9 | `PlayEntryAcquisitionTransactionTests.SupplyChangedWhileAcquiring_Refuses` |
| P11 | 入口が、計画の返した使えない理由を見ない | AC5 | `PlayEntryOverlayTests.AliasedBase_UnusableReasons_RefuseBeforePlay` |

- テストの書き方: P2 のテストは、条件 3 を実際に評価する処理を通す。`PlayEntryOverlayTests` は用意済みの計画の結果を渡せるので、拒否の理由をテスト側で作って渡すと P2 の誤りを見逃す。P11 は入口だけを見るテストで、P2 と区別する（外部計画レビューの再確認の注意点）
- 全回帰ゲート: SU-1 は製品経路を変えるので流す想定。範囲と費用は Phase B の開始の時に owner に諮る
- offline .NET の証拠: なし（対象の型は EditMode の assembly にある）。15 分以上の実行: なしの見込み（`all-full` の batch は初回の import 込みで約 13 分）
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

**revision 3（外部の見直し案）**

起草に関与していない session の見直し案（[PR #403 のコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#issuecomment-8241724686)）を、code の該当箇所を読み直して採否した。

- 採用: 使えるかの答えを計画の結果に一本化し、独立の判定（旧 SU-1）を作らない。包含は供給の選び方にだけ使う。最初のスライスを Play に届く縦の 1 本にする。読む時の警告を前提から外す。範囲の一覧の欠落を起動の失敗にする契約をやめる。実測 2 つを凍結の前へ移す。「CI が発行」を「発行している」に直す（content を発行する workflow は無い）。
- 一部採用: 範囲内で base に無く source も無い root を、今の規則のまま通知して続ける案。`SourceAbsent` はそのとおりにする。`NotInBase` は止める。「要求すれば失敗として見える」という根拠が、供給に同じ key の Full がある時は `Resolve` の fallback で成り立たないためである。計画の理由を読むだけなので、判定は増えない。
- 採用（警告の対象）: 古い内容になる root だけに絞る（D-2）。
- 不採用: 読む時の警告を「使ってみて要ると分かったら」とする点。D-1・D-2 は読む時の警告を求めるので、SU-2 を予定に残す。

- 保留（同じ session の[補足案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#issuecomment-8241828344)）: 閉包の記録を別 file に分ける形は、M-1 で余裕が大きいと分かったので今は作らない（§4.1）。

再レビューの要否: 目的・利用者の文は変えていないので、目的レビューは不要。代替構成は、この見直し案が独立の代替案に当たるので不要。**アーキテクチャは必要。** 最初のスライスの責務マップが変わったためで、実測の後、凍結の前に行う。上の revision 1・2 の記録にある SU の番号と判定の節は、当時の版の物である。

**revision 5（アーキテクチャの再レビュー）**

入力は revision 4 の全文（SHA-256 `5ff8ccd34438ea2fc3032dee72eebe7a7d787f82592d7a348bf9211c730c6611`）と固定 base。起案と過去のレビューに関与していない、同じモデル系列の別 session が静的に読んだ。阻害 2、要修正 6、軽微 5。

- 全件採用。閉包の記録の状態を計画の結果に載せる（阻害 1）。供給の宣言名を渡す引数を public と決める（阻害 2）。経路を供給の選択に入れ、Built などを今の動作のままにする。拒否を「候補なし」と分ける。責務マップの漏れを足す。供給と利用目的の名前の分け方を列挙する。計算の時点・費用・固定を決める。反例と patch を足す。
- 選んだ形: 表示用の計算結果の写しは持たず、既にある記録の供給を出す。写しの寿命と無効化の規則を増やさないためである。
- 骨格・目的・利用者・最初のスライスの範囲は変わらず、修正は指摘の直し方に従ったので、A2 の再実施は求めない。

**revision 6（外部計画レビュー）**

revision 5（commit 87df9cd0）への[外部計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#pullrequestreview-6569903072)の 3 件を、code を読んで確かめ、全件採用した。

- base にだけ残る主値の表現が手元の Full を隠す: §2.3 の条件 4、I1、AC5、P9 を足した。`Resolve` の順と `Classify` の分類を読み、3 条件を全て通ることを確かめた。
- AC6 の組が runtime 既定値の取り違えを見逃す: 主値と既定値の両方が違う組に替え、patch を P5 と P6 に分けた。
- patch と反例の対応が曖昧: 赤になるテストの名前を patch ごとに固定し、AC3 に EditMode の証拠を足した。
- 再レビューの要否: 足した条件は計画の結果に理由を 1 種類足すだけで、責務・公開面の数・骨格は変わらない。A2 の再実施は求めない。
- [再確認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#pullrequestreview-6569921260)（対象 `00a90931`）: 3 件とも解消、凍結を阻む新しい指摘なし。

## 6. Phase B 実装結果

- 実装:
  - 登録: `PlayEntryHostDefinition.SharedBuilds`。登録に無い名前と重複は host の登録で例外。SampleGame は `all-full` を書いた
  - 供給の選択: `SharedBuildChoice`（新規、internal）。§2.2 の順で決め、解けずに飛ばした目的の理由を残す。押下・取得の開始・回収が同じ関数を呼ぶ
  - 使えるかの答え: 条件 2・4 は `ContentOverlayPlan.AliasedBaseProblems`、条件 3 は `PlayEntryOverlay` が計画の `NotInBase` を読む。別名の供給の時だけ、計画の直後に止める
  - 上書きの base: `BuildContentRequest` の引数 `baseDeclarationName`。渡さなければ今までどおり同名だけを受ける。`ValidateOverlay` の注記も直した
  - 起動値: 供給と利用目的の名前が違う時だけ、表現の主値と runtime 既定値を利用目的から置く
  - 拒否: `SharedBuildUnusable`（条件 2〜4）と `SharedBuildDivided`（単位に分けた revision。取得を始めない）を「候補なし」と分けた
  - 名前の受け渡し: 取得・pin・選択・回収・起動の根は供給の名前、範囲と起動値は利用目的の名前を使う。取得を待った後に供給を選び直し、違えば止める
  - 表示: 記録に供給を足し、窓に「Shared build」の行を足した。範囲外で反映されない root は、総数を先に出して範囲外という理由で知らせる
- 公開面の追加: 上の `SharedBuilds`、`AliasedBaseProblems`、`baseDeclarationName` の 3 つ（計画どおり）
- HANDOFF との差（責務・依存・公開面は変えていない）:
  - 同名の pin として数えるのは、読めて版が決まる pin だけ。pin の file が読めない時は、供給の pin を読む所で止まる
  - 取得の結果（internal）に利用目的の欄 `runPurpose` を足した。取得の記録から、どの利用目的の取得かを読むため
  - 供給が別名の時だけ、窓の上書きの欄に、作った root の数と範囲外の root の数の 2 行を足した
  - テストから呼ぶため `ContentRetentionHost.ProductInputs` と `PlayEntryInterceptor.RunOverlay` を private から internal にした
- develop の差分の確認（base の後。PR #401・#399・#405、対象 `5cd60302`）: 責務マップの変更は要らない。`ContentAcquireBatch` は取得の入口を通るので供給の選択に従い、`ContentPinFile` の「版を決められない」（`unresolved`）は宣言と target ごとに効き、供給の entry が在ればその pin で続き、無ければ供給の pin を読む所で止まる。どちらも code の読みで、実行はしていない。base は更新していない。`git merge-tree` で衝突なし。develop を合わせた tree の compile とテストは未実行
- 実行した確認（Windows、Unity 6000.6.9f1）:
  - compile: 成功（error 0）
  - T1 1 回目: 59 class、1051 件のうち 1028 件が成功、23 件が失敗、終了コード 2。うち 19 件は `PlayerOverlayEndToEndTests` で、専用の driver が渡す環境変数 `S42_RUN_ID` が無く開始で止まった（`[Explicit]` の実機の test を、filter の書き方で拾った物。このスライスの対象ではない）。残り 4 件は新しく書いたテスト側の誤り（件数の assert の書き方 3、host の登録の前提 1）
  - T1 2 回目: テスト側の 4 件を直し、その 2 class だけを流した。`PlayEntryOverlayTests` 18、`SharedBuildChoiceTests` 10、全 28 件成功。製品の code は 1 回目から変えていない
  - どちらも強制終了なし。commit の前の working tree で流した物なので、判定 C の証拠にはしない
  - `contract-audit`: errors 0、warnings 0
- 未実行（B の出口の時点）: §5 の patch P1〜P11 で赤になることの確認、AC1〜AC3 の実機（下の動作確認で実施）、全回帰ゲート
- implementation head commit: §0 の行
- Phase B 担当: 単一の session（計画とレビューに関与していない）

### 動作確認

- 対象: 記録 commit `9e0ba01b`（implementation head `c6df5fb1` との差は HANDOFF だけ）。2026-12-31、Windows PC 1 台、Unity 6000.6.9f1、窓のある Editor。担当は B と計画に関与していない session
- 準備: `SampleGameContentBatch.BuildAndPublish -osmPurpose all-full` を 1 回（終了コード 0、281.6 秒、`Library` あり）。空の cache で利用目的 `spring-full`・経路 Built + local edits を選んで取得を 1 回。取得の記録は contentSet `all-full`、runPurpose `spring-full`、`Acquired`
- 操作: `OutGameScene` を開いて Play に入り、`InGameSession` を要求して `Spring_Cell_0_4` を、季節の切り替えで `Summer_Cell_0_4` を読む。各 Scene の載った供給と Material の色・Transform を読み、同じ位置の camera で撮る。編集は Editor の API で保存し、終わりに戻した。Play 中の取得は 7 回とも 0 回

| 場面（利用目的） | 上書き | 作った root | 範囲外の通知 | Spring の表示 | Summer の表示 |
|---|---|---|---|---|---|
| AC1 編集なし（`spring-full`） | NotRequired、build 0 回 | 0 | 0 | 元のまま（`all-full` から） | 元のまま |
| AC2 `Spring_Cell_0_4` の `Prop_0` の高さを 6 → 30（`spring-full`） | Built、1 回、17.1 秒 | 2（`Spring_Cell_0_4`、`scene-resource-map`） | 0 | 高さ 30（上書きから） | 元のまま |
| AC2 同じ編集で再 Play | Reused、build 0 回 | 0 | 0 | 高さ 30 | 元のまま |
| AC2 Scene の file だけの編集（`spring-full`） | Built、1 回、11.4 秒 | 1（`Spring_Cell_0_4`） | 0 | 高さ 30 | 元のまま |
| AC3 両季節が使う `DemoCellLit.mat` を赤に（`spring-full`） | Built、1 回、22.7 秒 | 112（Spring 111、`InGameSession:Lit` 1） | 324（Summer・Autumn・Winter 各 108） | 未観測（下の中断） | 未観測 |
| AC3 同じ編集で再 Play | Reused、build 0 回 | 0 | 324 | 赤（上書きから） | 元の色（`all-full` から） |
| AC3 続けて `all-full` へ切り替え | Built、1 回、32.8 秒 | 436（4 季節と `InGameSession:Lit`） | 0 | 赤 | 赤（上書きから） |

- AC2 の 2 件目の root: Editor で Scene を保存すると、隣の `Spring_Cell_0_4.asset` の volume も書かれた。計画はその編集を `scene-resource-map` に結び付けていた。`.asset` だけを戻した編集では 1 件になった
- 通知: Play の前に Console と記録へ「324 root(s) affected by your edits are outside the selected scope and load the shared build's content. Choose a wider purpose ...」が出た。Console の名前は先頭の 8 件で全て Autumn。入口の窓が描く行には 324 件全部があり、Summer の名前も読めた。窓の行は「Shared build: all-full」も出した。行は窓と同じ関数で読み、窓の画面は撮っていない
- 切り替えの取得: `all-full` の Play で取得の開始は 0 回。cache の installed の 550 file は、AC3 の前後で path・大きさ・更新時刻が同じ
- 起動の根: Play の終了後の根は、読んだ 6 回とも contentSet `all-full`（M-2 では `spring-full`）。上書きが記録した base も `all-full`
- Error と Exception は、読んだ全ての Play の起動の観測で 0 件
- 中断 1 回: AC3 の最初の Play は、入場の直後（frame 1）に Editor が一時停止になり、季節の Scene が進まなかった。Error Pause は無効、Error は 0 件、repo の code に Editor を止める呼び出しは無い。何が止めたかは特定していない。一時停止を外して終え、押下の前に一時停止でない事を確かめてから同じ編集で Play し直した。表の build の値は中断した回の入場までの記録による
- 期待と違う観測と、B への差し戻し: なし。AC2 の `scene-resource-map` は、保存が書いた `.asset` の編集が当たる範囲内の root なので、§2.6 の S1（影響する root だけ）の中と読んだ
- `未実施` の条件: なし。確かめていない事: 直接参照の Texture、別の PC からの取得、入口の窓の画面そのもの、主値や既定値が供給と違う組の起動値（AC6 は EditMode の test が持つ）
- 原記録（各 Play の記録・log・画像・build の report）: 未保存（実行した PC に保持。公開していない）
- 終わりの `git status` に差分なし

### develop の取り込み（レビューの前）

- 2026-12-31、develop `b1a69bc4` を merge した（競合なし。両側が変えた file は `docs/README.md`、`ContentAcquireContract.cs`、`PlayEntryCandidatesTests.cs` の 3 つで、変えた所は別）。SU-1 の差分は `git diff <implementation base> <implementation head>` で読める
- 限定テスト（15 class、描画なし、自然終了）: merge commit `c88a2fa9` で compile は error 0、506 件のうち 505 件が成功、1 件が失敗。失敗は `PlayHostBoundaryTests.EveryFileIsClassified_AndTheMechanismHasNoHostValues` で、develop の PR #401 が足した `ContentAcquireBatch.cs` が機構の file の一覧に無かった（develop だけでも落ちる）。一覧へ 1 行足し（`4715f60b`）、その class の 2 件が成功した。製品の code は変えていない

## 7. Phase C

### 発見 C

- 2026-12-31、対象 `4715f60b`（base `b1a69bc4`）。Claude Opus 5.6 の新しい文脈の担当（実装と同じ系列で、共通の見落としはありうる）。静的に読んだ。**阻害 0 件**
- patch P1〜P11 の言明: 11 本とも、誤りを入れた時に名指しの test が赤になる経路が在る。test に見える置き場所は、P2 が `PlayEntryOverlay` の `NotInBase` の評価、P7 が `PlayEntryOverlay` の結果、P10 が `PlayEntryTransaction` の比べ直し
- 後続の入力: (1) 比べ直しの製品の配線（`PlayEntryInterceptor` が `ChooseSupplyAgain` を渡す所）を見る test が無い。(2) `SharedBuildUnusable` の拒否に、Source へ切り替えるボタンが無い（案内の文は在る）。(3) 窓の取得のボタンは利用目的の名前だけを出し、取得する共有ビルドの名前を出さない。(4) 明示の設定でそのまま通した Play でも、記録の共有ビルドの行が埋まる。(5) 条件 4 は主値と Full だけを見る（3 つ目の表現は今の宣言に無い）
- 差し戻し 1 巡（製品の動作は変えていない）: `952157e6` は、`unresolved` の pin と batch の終了コード 0・`playRevision` の説明を code に合わせた（comment と §6 の 1 文）。`69e5a8ad` は、独立レビューの阻害 1 件（§8）を受けて、P2 の test を実際の planner から入口の拒否まで通した。その class の 18 件が成功し、条件 3 を外した版ではこの test の 2 case だけが赤になった（どちらも commit の前の working tree。判定 C の証拠にはしない）。修正差分は発見 C の担当も読み、阻害 0 件

### 判定 C: GO

- 2026-12-31、対象 `0d5f2175`（implementation head `69e5a8ad` との差は HANDOFF だけ）。Claude Opus 5.6 の新しい文脈の担当が実行と判断を兼ねた（実装と同じ系列）。Windows PC 1 台、Unity 6000.6.9f1
- 限定 run（65 class、描画なし、自然終了、787 秒）: 1115 件すべて成功。failed・skipped・Inconclusive 0。0 件の class なし。AC3〜AC9 の test を全部含む
- patch P1〜P11: 11 本とも、名指しの test が言明どおりの理由で赤（compile error 0、Inconclusive 0、自然終了）。P1 だけ、同じ誤りで `SpringFull_IsNotChosenFor_SpringPlannerWhitebox` も赤

| 実機の Play（利用目的） | 上書きの build | 作った root | 範囲外の通知 | Spring | Summer |
|---|---|---|---|---|---|
| AC1 編集なし（`spring-full`） | 0 回 | 0 | 0 | 元のまま | 元のまま |
| AC2 `Prop_0` の高さ 6 → 30（`spring-full`） | 1 回、18.9 秒 | 2（`Spring_Cell_0_4`、保存が一緒に書いた `.asset` の `scene-resource-map`） | 0 | 高さ 30 | 元のまま |
| AC2 再 Play | 0 回（再利用） | 0 | 0 | 高さ 30 | 元のまま |
| AC2 Scene の file だけの編集（`spring-full`） | 1 回、12.6 秒 | 1 | 0 | 高さ 30 | 元のまま |
| AC3 共有 Material を赤に（`spring-full`） | 1 回、22.2 秒 | 112 | 324（Summer 108 を含む） | 赤 | 元の色 |
| AC3 再 Play | 0 回（再利用） | 0 | 324 | 赤 | 元の色 |
| AC3 `all-full` へ切り替え | 1 回、33.0 秒 | 436 | 0 | 赤 | 赤 |

- 空の cache から `all-full` を 1 回取得し、Play 中の取得は 7 回とも 0 回。cache の file は前後で同じ。起動の根は 7 回とも `all-full`。Error・Exception 0 件
- 異常: `all-full` の publish の Unity が、結果の記録を書き終えた後に終わらず、既知の終了 stall と同じ見え方だったので止めた。publish の成立は、その前に書かれた記録と、取得した digest の一致、その後の Play で読んだ。止めた process の終了コードは使っていない
- 確かめていない: 直接参照の Texture、別の PC からの取得、入口の窓の画面そのもの、主値や既定値が供給と違う組の実機（AC6 は EditMode の test）、比べ直しを製品が渡す配線（code の読みだけ）
- 証拠: ローカル固定済み（未昇格）。取得案内は owner の手元の取得案内の置き場。tag `evidence/su1/1`（未 push）

### 全回帰ゲート

未実施

### 外部実装レビュー

[レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#pullrequestreview-6570824425)。2026-12-31T05:49:04Z、読んだ head `3c8785f6b3cbf92ae65fecb8f1180bcfa2c4d9ea`、静的な照合だけ。2 件とも code で確かめて採用し、`cd400c72` で直した。凍結した条件・公開面・責務は変わらない。

- P2 候補が無い時の回復の案内: 別名の供給の時にも「検証 Play で build」を出していた。作るのは利用目的の名前の revision で、次の押下も同じ供給を探すので使われない（§2.3 が避けると書いた案内と同じ）。別名の時だけボタンを出さず、取得の問題を直して Play を押し直すか Source にする案内（`SharedBuildNotInstalled`）にした。取得を始められなかった時の文（`AcquisitionRefused`）にも同じ誤りがあったので一緒に直した。同名の時の案内は変えていない
- P3 取得の後の表示: 別名の revision を、Play が使う物と言い切っていた。条件 2〜4 は Play の時に決まるので、「候補。使えるかは Play を押した時に確かめる」と出す。判定は取得の側に足していない
- テスト: `PlayEntryDecisionTests` と `ContentAcquireLauncherTests` に 1 件ずつ足した。限定 run（11 class、描画なし、commit の前の working tree）は 273 件すべて成功、自然終了。`contract-audit` は errors 0
- [再確認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#pullrequestreview-6570870495)（2026-12-31T05:56:43Z、読んだ head `cc8d28d5bcd68f9cfa858becb494e888f49f1c92`）: P2 は解消。P3 は、取得した版と候補が違う時の警告に言い切りが残っていた。採用し、`4ea1493f` で「the current candidate is …」にした。その経路を通るテストを同名と別名で 1 件ずつ足した。限定 run（3 class、描画なし、commit の前の working tree）は 75 件すべて成功、自然終了
- 修正差分は、発見 C と独立レビューが全差分の中で読む。最後の修正への外部の再確認は受けていない

## 8. Phase C'

### 独立レビュー: 完了

- 2026-12-31、2 巡。OpenAI `gpt-5.6-luna`（実装・計画と別の系列）。PR と履歴を読ませず、凍結した計画、Phase B の結果（外部レビューの所見の前の版）、完全な差分、source、機械検査の結果だけを固定の packet で渡した。1 巡目（対象 `4715f60b`）は、結論だけの報告だったので同じ session に条件ごとの根拠と反例を求め、**阻害 1 件**: P2 の名指しの test が、計画の結果（`NotInBase`）を test の側で作って渡し、planner を通っていなかった（§5 のテストの書き方、AC5）。`69e5a8ad` で直した。2 巡目（修正差分だけ）: 解消、**阻害 0 件**。製品の code への違反の指摘は無い。見ていない物: Unity の実行

### 証拠の監査: PASS

- 2026-12-31。Claude Opus 5.6 の新しい文脈の担当（実装・判定と同じ系列で、共通の見落としはありうる）。所見を除いた固定の入力（完全な差分、source、判定の生の証拠）だけを読み、この HANDOFF・PR・履歴は読ませなかった。**阻害 0 件**
- 件数は XML・step・log・patch の bytes から数え直し、判定 C の値と一致した。共有 Material を含む root を閉包の記録から独立に計算すると 436 件で、「作った 112 件 + 範囲外の 324 件」と集合で一致した
- 止めた publish の Unity: 成果物は止める前に書き終わっており、終了コードを証拠に使っていないので、成立に響かない
- 監査が読めなかった 1 点（判定の対象 `0d5f2175` と implementation head `69e5a8ad` の差が HANDOFF だけである事）は、進行役が Git で確かめた
- 後続の入力: (1) `PlayOverlayPreparation` が `AliasedBaseProblems` を入口の要約へ渡す行を守る test が無い。(2) `PlayEntryInterceptor` が比べ直しを渡す所を守る test が無い（発見 C の後続 1 と同じ）。(3) 実機の証拠に、起動した時の head と差分の SHA を機械で残すとよい

### 所見の突き合わせ

判定 C と証拠の監査の結論は一致した（GO / PASS）。発見 C、独立レビュー、外部実装レビュー、監査に、未解決の阻害の指摘は無い。

## 9. Phase D

未着手
