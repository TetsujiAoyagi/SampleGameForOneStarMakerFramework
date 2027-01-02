# 共有ビルドの供給範囲と Play の利用範囲の分離

SU-1（別名の共有ビルドを base に、選んだ範囲を Play する）は [PR #403](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403) で完了した。契約は [35 章「共有ビルドの供給と利用目的」](../../unity/Assets/Docs/Architecture/35-declared-play-path.md#共有ビルドの供給と利用目的)と [18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「上書きの build と逆引き」にある。この文書は、残る SU-2・SU-3 の設計の入力だけを持つ。**SU-2・SU-3 は着手の指示を待つ。凍結していない。**

## 0. メタデータ

- type: program（SU-2・SU-3 の分割計画。実装キューではない。着手する時に、スライスごとの `slice` の HANDOFF を切る）
- status: 計画の入力。SU-1 は完了。SU-2・SU-3 は A1 も未着手
- branch: 未着手（着手の時に切る。PR の base は develop）
- implementation base commit: 未着手
- implementation head commit: 未着手
- A3 凍結記録: 未凍結。SU-1 の凍結は SU-1 の条件だけに当たり、SU-2・SU-3 の凍結には使わない
- risk: SU-2 は A1 で決める。SU-3 は high（取得と登録の契約、実体の寿命）
- owner: root
- created: 2026-12-31
- expires: 2027-02-28 または置換 revision
- harvest to: Architecture 35（Play の入口と利用者の設定）、18（上書きの計画と利用可否の判定）、13（範囲外の警告と、単位の取得・登録の契約）
- Phase A snapshot、Phase B result、evidence bundle、C' blind bundle の取得案内・状態: 未生成（SU-2・SU-3）
- 引継ぎ票:
  - 次の Phase・役割: owner が SU-2 か SU-3 の着手を指示した時に、そのスライスの A1 の担当
  - 作業: §1〜§4 と、上の 35 章・18 章の節を読み、最新の develop の code で確かめてから A1 を書く
  - 必要な権限: 着手の指示だけ
  - 停止規則: D-1・D-2（§2.1）の意味を変える時、別名の供給を使う条件（35 章）を緩める時は、owner に返す
  - 引き渡さないもの: なし。[PR #402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) は変更しない

## 1. 目的・利用者・現況

### 1.1 目的と利用者

- 目的: 共有ビルドを開発者の作業範囲ごとに作り分けなくても、広い範囲を含む共有ビルドを使って、開発者が選んだ範囲だけを手元の編集を反映して Play できるようにしたい。開発者には必要なことだけを設定させ、その共有ビルドが使えるかを確かめられない時に、古い内容や違う内容で動いたことにしない。
- 利用者: Unity プロジェクトで編集と Play を繰り返す開発者と、そのプロジェクトの共有ビルドを用意する担当者。

依頼の問いは「何を公開すれば利用者はうまく設定できるのか」だった。SampleGame は 1 つの具体例として扱い、季節などのゲーム固有の語彙を BuildSystem に入れない。将来 SceneSystem や AssetManagement を使わない既存の Unity プロジェクトでも同じ仕組みを使えることを考える。

### 1.2 現況と残る問い

用語は 35 章に合わせる（**利用目的**は今 Play する宣言、**供給**はその base にする共有ビルド）。Workset は新しい型にしない。

| 残る問い | 今の動き | 担当 |
|---|---|---|
| 範囲外の古い内容を読んだ時に、その場で分かるか | Play の前に、反映されない root の数と名前を知らせるだけ。読む時の警告は無い | SU-2 |
| 範囲外の分を、要求されるまで取得しないで済むか | 供給は directory 全体を 1 つで配った物だけ。範囲外の分も最初に取得・検証・保存する。単位に分けた revision の別名の供給は `SharedBuildDivided` で止める | SU-3 |

### 1.3 制約・対象外

- 編集の自動検出、影響する root だけの再 build、再 Play の build 0 回、共有ビルドを書き換えないこと、同じ目的の経路の動作を保つ。
- 依存の一覧、上書きの対象、登録順の手入力を増やさない。
- Game → Framework、Editor の隔離、BuildSystem と AssetManagement の相互非依存を守る。
- 1 つの Play に重ねられるのは base 1 つと上書き 1 つ。別の directory へ上書きを足しても、base の Scene が直接参照する asset は base の版のままである（[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）」）。
- 対象外: Player の base の選び方（Player と同じ build に限る現契約）、複数の共有ビルドの同時登録、Play 中の作業範囲の切り替え（上書きは最初の load の前に 1 回だけ登録するので、登録の後に作り直した root を足せない）、CI の設定変更、script・Packages・設定の一致検査の新設（同じ目的の経路にも無い既存の限界。[PR #402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の工程 B が所有する）。

## 2. 裁定と設計の入力

### 2.1 owner の裁定

- **D-1 利用範囲の外を読もうとした時: 警告だけで読ませる（owner 裁定 2026-12-31）。** 範囲外で古い内容と新しい内容が混ざることを許す。範囲内の root が揃わない場合には当てない（35 章の「別名の供給を使う条件」で止める）。
- **D-2 その警告を出す範囲: 古い内容になる root だけ（owner 裁定 2026-12-31。[PR #403 の記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#issuecomment-8241773791)による）。** 計画が「範囲外で編集が当たった」と挙げた root を読む時に 1 回警告する。範囲外でも内容が正しい root には出さない。
- **D-3 凍結前の実測の費用: 行う（owner 裁定 2026-12-31）。** SU-1 の凍結の前に実施済みで、使い切った。結果のうち後続に要る分は §4.1。SU-2・SU-3 の実測の費用は承認していない。

### 2.2 範囲外の root の扱い

供給が `all-full`、利用目的が `spring-full` で、Spring と Summer の Scene が同じ asset を直接参照する例。

1. Spring の参照元だけが上書きに入る。Summer の root は base の古い版のまま残り、この Play でも読める。Spring を出したまま Summer を読むと、新旧の asset が同時に載る。
2. Summer に編集が反映されないことは、計画が `NotInLocalSelection` として見つけ、Play の前に知らせる（SU-1 で実装済み）。Summer だけに効く編集も同じ通知に出る。止めない。
3. Console の一覧は先頭の 8 件だけで、残りは入口の窓で読む。324 件が範囲外だった実測では、8 件は全て Autumn になり、Summer の名前は Console に出なかった。読んだ時の警告（SU-2）が補うのはここである。
4. `Loadable` を直接持って読む参照は登録の層を通らないので、SU-2 の警告も出ない。独立した利用者の読み込みは、独立化の工程 D が登録の口へつなぐ。

範囲の中でも、手元に source が無く作り直せない root（`SourceAbsent`）は古いまま載る。これは通知して続ける既存の扱い（2026-11-23 の owner 裁定）で、D-2 の警告の対象ではない。

### 2.3 後続が崩してはいけない物

契約の正本は 35 章。ここには、SU-2・SU-3 の変更で崩れうる経路だけを挙げる。

- 同名の供給を使う経路の判定・起動値・上書きの鍵・build 回数を変えない。警告や単位の供給の引数を足した時に、contentSet・pin・保持の根の key が変わりうる。
- 範囲内の root と表現が揃わないまま Play に入らない。`Resolve` の `Full` への fallback は、欠けた表現を成功に見せる。SU-3 で未取得の単位にある root を「無い」と読むと、同じ誤りになる。
- 閉包の記録が「あり」でない供給を使わない。範囲外の編集の通知もこの記録に依る。
- 選んだ供給、上書きが記録する base、登録した base、起動の根が同じ共有ビルドを指す。
- 読む時の警告は、Play の前の通知の代わりにしない。

### 2.4 採った案の費用と、後続に関わる不採用

root で比べ、既存の計画の答えを使う形（SU-1）を採った。費用は、directory 全体を 1 つで配る形では、範囲外の分も最初に取得・検証・保存することである。どの利用目的でも同じ revision を共有するので、目的を切り替えた時の再取得は無い。

- 単位に分けた配布だけで解く案は、同じ利用可否の判定が要るので単独では採らず、転送量の対策として SU-3 で組み合わせる。
- 利用範囲の一覧を新しい manifest（Workset と互換表）として保存する案は採らない。一覧は導出でき、正本を増やす利点が無い。
- 範囲の一覧の全体を Runtime へ渡し、欠けたら起動の失敗にする案は、D-2 で要らなくなった。警告 1 行のために起動の失敗の契約が増える。
- 警告だけで進む動作を全て無くす案は採らない（D-1）。

## 3. 責務マップ

未着手

## 4. 分割と順序

### 4.1 スライスと着手の条件

| スライス | 終わった時に言えること | 着手の条件 | risk |
|---|---|---|---|
| **SU-1 別名の供給で Play に入る** | 完了（[PR #403](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403)） | — | high |
| **SU-2 読む時の警告** | 範囲外の古い内容を読んだ時に、その場で分かる | owner の着手の指示。D-1・D-2 が求めるので予定に残す | SU-2 の A1 で決める |
| **SU-3 単位の取得** | 範囲外の単位を、要求されるまで取得しない | owner の着手の指示と、効果を測れる大きい題材。SampleGame の `all-full` は約 11.9 MiB で、効果を測りにくい | high |

**SU-2 の設計の入力:**

- 計画が挙げた root（`NotInLocalSelection`）の一覧だけを Runtime に渡し、base から読む時（`ContentDirectorySession.ResolveForLoad`）に root ごとに 1 回警告する。範囲の一覧の全体は渡さない。
- 一覧が渡らなくても Play の前の通知は出ているので、起動の失敗にしない。
- 警告は登録の層に置き、AssetManagement の adapter に置かない（§4.3 の C2）。
- 決めていない事: 一覧を Runtime に渡す口、上書きの build が無い Play（範囲外だけに編集が当たった時）での渡し方、受け入れ条件と反例。

**SU-3 の設計の入力:**

- 範囲外の単位を先読みと起動の組から外し、要求された時は取得する。対象の型: `ContentUnitOverlayRequirement`、`ContentUnitSupply`、`RegisteredUnitsProvider`、`ContentUnitStartup`。
- 今の `SharedBuildDivided` の拒否を外すのは SU-3 である。batch の取得が終了コード 5 で終わる扱いも一緒に変わる（35 章）。
- 決めていない事: 単位ごとの閉包の記録の和を別名の供給の条件にそのまま使えるか、受け入れ条件と反例。

**実測 M-1 記録の大きさ（2026-12-31、Windows PC 1 台、Unity 6000.6.9f1、`all-full` の build 1 回。原記録は公開していない）:** `transport.json` は 1,029,582 bytes（上限 4 MiB の約 25%）、`sourceClosure` は版 1（root 454）。単独で直列化した大きさは `sourceFiles` 430,511、`sourceClosure` 350,352、`files` 96,260、`index` 61,536 bytes。content は 547 file、12,521,864 bytes。

**閉包の記録を別 file に分ける変更は、今は作らない。** 上限までの余裕が大きいためである。manifest は root と source の数で増えるので、大きい project で上限に迫れば行う。上限を超えると記録は「なし」になり、別名の供給は使えなくなる。形は[補足案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/403#issuecomment-8241828344)を入力にする（補足案の「SU-4」は今の SU-3）。`sourceFiles` は記録より大きく manifest に残るので、分けても減るのは約 3 分の 1 になる。[Play Content 解決](PLAY_CONTENT_RESOLUTION_PROGRAM.md) が実データの集計を待って残した「閉包の記録が上限を超える規模の置き場」には、M-1 がその集計になる。

### 4.2 SU-1 から移送した入力

どれも SU-1 の合否を変えない。1〜6 は、その code に次に触るスライスか、困った時に起こす。

1. **計画から入口への受け渡しを守る test が無い。** `PlayOverlayPreparation` が計画の `AliasedBaseProblems` を入口の要約へ渡す 1 行は、渡し忘れても計画の test と入口の test の両方が通る（この行を通る test は理由が空の計画だけを使い、空でない理由の test は要約を直接作る）。空でない理由を、計画から入口の拒否まで通す case を 1 つ足すと塞げる。今の code は渡している。
2. **取得を待った後の比べ直しの配線を守る test が無い。** `PlayEntryInterceptor` が `ChooseSupplyAgain` を渡す所で、比べ直しそのものの test は偽の口を使う。今の code は渡している（読みだけで確かめた）。
3. `SharedBuildUnusable` の拒否に、Source へ切り替えるボタンが無い（案内の文は在る）。
4. 窓の取得のボタンは利用目的の名前だけを出し、取得する共有ビルドの名前を出さない。
5. 明示の設定でそのまま通した Play でも、記録の共有ビルドの行が埋まる。
6. 別名の供給を使う条件 4 は、主値と `Full` だけを見る（3 つ目の表現は今の宣言に無い）。
7. **pin を置かずに `all-full` へ上書きを重ねる Play を、繰り返し通す実機の case が無い。** SU-1 の判定では通した（35 章の実測）。`tools/s44b8-samplegame-overlay-play.ps1` の上書きの case は、単位に分けて公開した `spring-full` を base にするので、BuildSystem 独立化の C1（PR #433）で `spring-full` の pin を置く形にした。case が要るかは、SU-2 と SU-3 のうち先に着手する方の A1 で決める。

実機で確かめていない事: 直接参照の Texture の編集（共有する asset は Material で試した。Scene が直接参照する Texture が無い）、別の PC からの取得、入口の窓の画面そのもの、主値や既定値が供給と違う組の起動値（EditMode の test だけ）。

SU-1 の動作確認で 1 回、Play の入場の直後に Editor が一時停止になり Scene が進まなかった。原因は特定していない。判定の 7 回の Play では起きていない。

### 4.3 PR #402（独立化）への影響

SU-1 の結論を反映した。[PR #402](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/402) の工程の名前で書く。

| 工程 | 影響 | いつまでに |
|---|---|---|
| X6a 入力と逆引き | なし。無タグの候補と影響する root の計算だけで、宣言名も供給も扱わない | 待たない |
| B 共有版と自動差分 | あり。(1) base の識別と利用側の宣言を別の入力にする。(2) 名前の一致を利用可否の契約にしない。公開の口は在る: 計画に渡す宣言は base の宣言と違ってよく、違う時に使えない理由は `ContentOverlayPlan.AliasedBaseProblems`、base の宣言の名前は `BuildContentRequest` の `baseDeclarationName` で明示する（18 章）。`AliasedBaseProblems` に `NotInBase` は入らないので、欠けた root を手元で補うか止めるかは経路の方針で決める。完全 checkout を求める B は今の計画どおり拒んでよい | 反映済み（PR #432） |
| C1 起動 | 小さい。起動値は供給でなく利用側から渡す（SU-1 の結論）。範囲の一覧は渡さない | 反映済み（PR #433） |
| C2 登録 | ほぼなし。SU-1 は登録の層を変えなかった。SU-2 の警告は登録の層に置き、AssetManagement の adapter に置かない | 待たない |
| C3 assembly | なし。root の形式を変えない | — |
| D ホスト接続 | あり。起動値は利用側から渡す（SU-1 の結論）。供給と利用が同じなら何も渡さなくてよい | D の凍結前に反映する |
| E 実証 | 今の A・B・C は供給と利用が同じ範囲で、この問題を通らない。範囲外の root 1 件を足して「編集が反映されないと知らされること」を確かめるか、対象外と明記するかを選ぶ | E の凍結前 |

**独立化は SU-2・SU-3 を待たない。** 独立化の最初の利用形は供給と利用が同じ範囲で、同名の供給の経路をそのまま通る。B を名前の一致のまま凍結すると、独立化の利用者向けの契約に「同名の目的ごとに発行する」が入り、後で変えると既存利用者の手順が変わる。よって B の凍結前に、上の表の 2 点の合意だけが要る。

## 5. テストとレビュー計画

未着手

## 6. Phase B 実装結果

未着手

## 7. Phase C

未着手

## 8. Phase C'

未着手

## 9. Phase D

未着手
