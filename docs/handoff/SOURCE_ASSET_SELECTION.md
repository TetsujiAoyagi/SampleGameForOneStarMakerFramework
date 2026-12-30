# 職種と場所を選ぶと、取得する元アセットが決まるようにする

作業者は `-Role lighting -Profile Spring/4_2` のように、職種と場所を選ぶ。チームは「職種ごとに、場所の中のどのフォルダが要るか」を 1 回だけ定義する。場所が増えても、定義は直さない。

元アセット取得ツール（[tools/SourceAssets](../../tools/SourceAssets/README.md)）の 2 本目。1 本目（取得の仕組み、[PR #384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384)）の上に、選択の形を足す。

## 0. メタデータ

- type: `slice`
- status: D（判定 C は GO。harvest と削除へ）
- branch: `claude/source-asset-selection`
- implementation base commit: `40c5cca914d7b882d4f692a6ba763ae1ed992fdd`（`develop`）
- implementation head commit: `93baa1e64975d516c19d6b4fffa0ae0693d47a70`
- A3 凍結記録: 承認者 owner（root）、2026-12-30（JST）、対象 revision 3（この行を含む commit）。根拠: 起草の会話で、owner が「作るものはそれでいい気がする」とし、定義を VCS で管理する事と `update` を次のスライスにする順番の提案に「その順番でいいので revision 3 にして それで凍結しよ」と答えた。外部計画レビューの 2 巡目は、revision 2（`7d3aef2d`）に凍結を妨げる指摘は無いとした。revision 2 との差は §5.1 の最後に在る
- risk: `normal`。新規の作業コピーを作る外部ツールの、選択の形だけを足す。既存の作業コピーの変更・削除は持たない。
- owner: root（依頼者）
- created: 2026-12-30
- expires: 2027-02-28 または Phase D
- harvest to: `tools/SourceAssets/README.md`（使い方、設計の理由、後続）。[Editor program §7 の D-2 の段落](EDITOR_WORKFLOW_PROGRAM.md#7-owner-の判断) の状態を更新する。
- Phase A snapshot / Phase B result / evidence bundle / C' blind bundle: 未生成。tracked HANDOFF を使い、同一 PC の各担当へ引き継ぐ。
- 引継ぎ票: 次は Phase D の担当。判定した head は上の値で、この票を含む commit との差はこの file だけである。知見を README と program へ移し、この file を削除してマージする。owner は 2026-12-30 の開始の指示で、判定 C が GO で最終 head の CI が緑ならマージしてよいとした。task `s5-e`、remote branch `codex/s5-e-pin-writer`、S5-e 本体の worktree には触らない。

## 1. 目的と対象外

- 目的: OSM のフォルダ構成のプロジェクトで、作業者が職種と場所を選ぶだけで、作業に必要なビルド前のアセットが決まり、それだけを取得して仕事を始められるようにする。チームはその対応を少ない設定で定義でき、場所が増えても設定を直さずに済む。
- 利用者: 素材を使う制作担当者と、職種や場所ごとに必要な素材を定義するチームの担当者。
- 対象外: 自動の依存解析、既存の作業コピーの切替・同期（`update`。次のスライスで作る。§2 の owner の判断 1）、堅牢化、World Workspace と Framework の code の変更、SampleGame のフォルダ構成の変更、配布物の取得。
- 現況:
  - 設定（`version` 1）はパスを文字どおり列挙する。SampleGame の 1 か所（Lighting、Spring の 4_2）だけで 145 行になり、場所は 216 か所（4 季節 × 54 Cell）在る。
  - 選べるのは「フォルダの配下の全部」か「ファイル 1 個」だけで、祖先の直下に在る共有の物を、下の場所を巻き込まずに選べない。
  - 取得元に無いパスは失敗になる。ところが職種別のフォルダは、作業を始めるまで無いのが普通である（SampleGame の Cell 別の Lighting は 216 か所中 214 か所に無い）。
  - 職種・季節・座標から開く Scene の組は、SampleGame の Editor の World Workspace が code で持つ。プロジェクトを取得する前には読めない。

### 利用例と入力

SampleGame を例にした定義の、場所に関わる部分の全部（`S` は `unity/Assets/SampleGame/InGame/InGameSession/Seasons`、`C` は `S/{season}/Cells/{season}_Cell_{cell}` の略記。実際の file には略さずに書く）。

```json
{
  "version": 2,
  "source": { "vcs": "git", "url": "https://example.org/game.git", "branch": "main" },
  "roles": {
    "level":       { "{season}/{cell}": ["project", "cell", "whitebox"] },
    "environment": { "{season}/{cell}": ["project", "cell"] },
    "lighting":    { "{season}/{cell}": ["project", "cell", "season-light", "cell-light"] },
    "vfx":         { "{season}/{cell}": ["project", "cell", "season-light", "cell-vfx"] },
    "planner":     { "{season}/{cell}": ["project", "cell", "whitebox", "cell-events"] }
  },
  "together": { "lighting": [["Spring/4_2", "Spring/5_2"]] },
  "groups": {
    "project":      { "paths": ["unity/Packages/", "unity/ProjectSettings/", "unity/Assets/*", "tools/SourceAssets/", "…（code と設定。計 31 行）"] },
    "cell":         { "paths": ["S/*", "S/Materials/", "S/{season}/*", "C.meta", "C/*", "C/{season}_Environment_{cell}/"] },
    "whitebox":     { "paths": ["C/Variants/"] },
    "season-light": { "paths": ["S/{season}/{season}_Lighting/"] },
    "cell-light":   { "optional": ["C/{season}_Lighting_{cell}/"] },
    "cell-vfx":     { "optional": ["C/{season}_VFX_{cell}/"] },
    "cell-events":  { "optional": ["C/{season}_Events_{cell}/"] }
  }
}
```

```powershell
pwsh tools/SourceAssets/source-assets.ps1 checkout -Config sample-game.json -Role lighting -Profile Spring/4_2 -Destination work-4_2
```

| UC | 人が決める入力と、要る理由 | ツールが決めるもの |
|---|---|---|
| 定義する（チーム、開発時に 1 回） | 場所の名前の形（`{season}/{cell}`）と、職種ごとのパス。フォルダの役割はチームだけが知る | 選ばれた場所の値を入れた、実際のパス |
| 任意の物を宣言する（チーム、開発時） | 在れば取る物（`optional`）。まだ無い事が正常か、綴りの誤りかは、取得元の一覧からは区別できない | 在るかどうか。無ければ結果に名指しで出す |
| 一緒に取る場所を宣言する（チーム、出力を共有した時） | 出力を共有する場所の組（`together`）。共有は制作の判断で、フォルダの親子からは決まらない | どちらを選んでも両方を取る |
| 取得する（作業者、実行時） | 職種、場所、新しい保存先。引数は 1 本目と同じ | 取るパスと理由、版、件数 |

**定義の管理と配り方。** 定義の JSON は、ゲームと同じ repository で管理する。最初の取得では手元に何も無いので、チームは `tools/SourceAssets/` のフォルダ（ツールと定義）だけを先に渡す。`project` が `tools/SourceAssets/` を含むので、取得した作業コピーにもツールと定義が入り、以後は通常の更新（`git pull`、`svn update --ignore-externals`）で定義が新しくなる。定義が新しくなっても、取る範囲は変わらない。範囲は、取得した時の定義で決まっている。範囲を新しい定義に合わせるのは、次のスライスの `update` で、それまでは取り直す。

**選択の規則（`version` 2 で足す物）。** `version` 1 の規則はそのまま使え、`version` 1 の設定の意味は変わらない。

- **場所の雛形。** 設定名のキーは `/` で区切った要素の並びで、各要素は文字どおりの名前か `{変数}` 1 個。`-Profile` の値と要素の数が同じで、文字どおりの要素が一致すれば、残りが変数の値になる。固定の名前が雛形より優先する。2 つ以上の雛形に合えば、両方を名指しして失敗する。変数の名前は英数字と `_` で、1 つのキーに同じ変数は 1 回だけ書ける。値は空にできず、`*`、`{`、`}` を含められない。値を入れた後のパスにも、1 本目のパスの検査を通す。
- **変数の検証。** 読み込みの時に、パスの変数が全部キーで決まる事と、キーの変数の全部が、`paths`（必須）の同じ 1 つのパスに現れる事を確かめる（例では `C.meta`）。後者が無いと、場所の綴りを誤っても、共通の物だけを取って成功する。別々のパスに分かれて現れるだけでは、季節と Cell がそれぞれ在っても、その組み合わせが在るとは言えない。
- **場所の識別。** その 1 つのパスは、違う場所なら必ず違うパスになる形に限る。パスを `/` で区切り、まだ決まっていない変数が 1 種類だけの要素から順に値を決めていき、全部の変数が決まれば通す。決まらなければ、読み込みで拒む。`S/{season}/Cells/{season}_Cell_{cell}.meta` は、`{season}` だけの要素で季節が決まり、次に最後の要素で Cell が決まるので通る。`cells/{area}{cell}/` は拒む。`A/12` と `A1/2` がどちらも `cells/A12/` になり、片方しか無い場所が成功し、組の宣言も漏れるからである。`{area}_{cell}` のように文字を挟んでも、値がその文字を含み得るので拒む。
- **直下だけ。** 末尾が `/*` なら、そのフォルダの直下のファイルだけ。`*` はここ以外では使えない（設定の誤りとして拒む）。
- **任意。** `optional` のパスは、取得元に無くても失敗にしない。種類が違う時（フォルダの指定でファイルが在る）は失敗にする。同じパスが `paths` にも在れば、必須として扱う。グループには `paths` か `optional` の少なくとも一方が要る。
- **ファイルが 0 件の時。** フォルダは在るが、選ばれるファイルが 0 件なら、必須は失敗、任意は「無い」と同じに扱う（直下だけの指定も同じ）。選択の全体で 0 件なら、任意だけの選択でも、無いパスを名指しして失敗する。
- **一緒に取る。** `together` は、職種 → 場所の組の一覧。組の 1 つを選ぶと、組の全部の場所の選択の和集合を取る。どちらかの場所の必須のパスが 1 つでも欠ければ、取得は失敗する。組は 2 か所以上で、同じ場所は職種の中で 1 つの組にだけ書ける。書いた場所が、その職種の固定名か、ただ 1 つの雛形に合う事を、読み込みの時に確かめる。
- **`version` 1。** `optional` と `together` は、今と同じく未知の項目として拒む。

## 2. 意思決定と受け入れ境界

**問い**　OSM のフォルダ構成のプロジェクトで、職種と場所を選ぶと、取得する物が決まるか。チームが少ない設定で定義でき、作業者がその選択だけで仕事を始められるか。

**成立条件**

- G1　SampleGame の 5 職種 × 216 か所が、1 つの定義から決まる。場所を足した時に直す所は 0。
- G2　その選択だけで取得したプロジェクトを Unity Editor で開き、その職種の Scene を開いて、編集し、保存できる。
- G3　同じ定義の形で、Git と SVN が同じファイルの集合を取る。

**不変条件**

- I1　選択の規則に合わない素材を取得しない。取得の時も、取得後の通常の更新でも守る（1 本目の I1 の範囲を、新しい形にも当てる）。
  - 破り得る既存の経路: `ConvertTo-SparseRule` は `*` を文字として逃がす。`/dir/*` だけでは下のフォルダも選ばれる。`Get-MinimalSelection` は、フォルダの選択だけを親と見なす。`Get-SvnListing` は `-R` で配下を全部読む。`Assert-SvnCheckout` は、選択の外の深さが `empty` である事しか知らない。
- I2　無い物を、取れたと言わない。必須のパスが無い時は失敗し、任意のパスが無い時は結果に名指しで出す。
  - 破り得る経路: `Get-ExpectedFile` は無い物を全部失敗にするので、任意を足す時に、必須まで通す変更をしやすい。SVN は、無いパスへの更新を終了 0 で返す。
- I3　`version` 1 の設定の結果を変えない。
  - 破り得る経路: `version` 1 では `*`、`{`、`}` は文字である。
- I4　組を宣言した職種に、共有の出力の片方だけが揃った取得結果を渡さない（実測は §5 の E）。取得した後に片方だけを開いて焼く事は、ツールでは止めない。README の手順で守る。
- 探索した境界: `tools/SourceAssets/` の全 file、World Workspace の開く組と検査の code、Git 2.56.1、SVN 1.15.0、Unity 6000.6.9f1。未確認: 実運用の取得元、SVN の作業コピーを Editor で開く事。

**受け入れ条件**

| ID | 条件 | 検証する物 | 不合格の例 |
|---|---|---|---|
| AC1 | 雛形・固定名・`together` から決まるパスの集合が、手で書いた期待と一致する。§1 の規則に反する設定と、合わない場所の名前は、VCS を呼ぶ前に失敗する | I2・I4 | 2 つの雛形の片方を黙って使う。`optional` にしか現れない変数を通す。季節と Cell が別々のパスにだけ現れるキーを通す。`cells/{area}{cell}/` だけを必須に持つキーを通す。値の `*` が `/*` として働く。組の片方からだけ両方が選ばれる |
| AC2 | Git で、取得したファイルの集合が期待と一致し、選択外の固有の本体を取らない。取得元が進んだ後の `git pull` で、直下に足されたファイルと、後から出来た任意のフォルダは入り、直下に足された別のフォルダは入らない | G3・I1 | `S/*` が下のフォルダを取る。深い選択が、浅い `!/S/*/` に消される |
| AC3 | SVN で、同じ素材から Git と同じ集合を取り、各フォルダの深さが選択の形と一致する。`svn update --ignore-externals` で、直下のファイルは入り、直下の別のフォルダは入らない。連続する 100 個以内のパスで、起動の引数の合計が 32,767 文字を超える選択でも取得できる | G3・I1 | 浅い指定を後に打ち、深い選択を消す。長いパスが多いと起動に失敗する |
| AC4 | 無い必須のパスと、在るはずの場所の綴りの誤りは、名指しで失敗し、保存先を作らない。無い任意のパスは、成功の結果に「取得元に無い（任意）」と出る。種類の違う任意は失敗する。組のうち、指定していない側だけに必須の欠けが在っても、そのパスを名指しして失敗し、保存先を作らない。任意だけの選択が全部無ければ、名指しで失敗する | I2 | 場所を誤っても共通の物だけで成功する。季節も Cell も在るが、その組み合わせが無い場所で成功する。直接指定した側の必須だけを確かめる。任意が無い事を表示しない |
| AC5 | `version` 1 の既存のテストが、期待を変えずに通る。例外は「未知の版」を拒むケースの 1 件だけで、未知の版の値を 2 から 3 に変える。`version` 1 の設定に書いた `*` と `{season}` は、文字として扱われる | I3 | 既存の設定の `*` がパターンになる |
| AC6 | SampleGame の定義の選択が、World Workspace の `BuildOpenPlan` が返す Scene を、5 職種（Level は Full と Whitebox）× 216 か所で全部含む。必須は欠け 0、任意は取得元に在る物の欠け 0。開く組は Workspace の code から取り、定義から導かない。Scene に限らず、定義を展開した必須のパスの全部が、5 職種 × 216 か所で取得元に在る（種類の違い 0、ファイル 0 件 0）。取得した作業コピーに、ツールと定義の JSON が入っている | G1 | 1 か所だけで確かめる。定義を写した表と比べる。Scene は揃うが、ある場所の `.meta` だけが無く、そこの取得が失敗する |
| AC7 | 5 職種それぞれの Spring/4_2 を新しく取得し、Editor で開く。compile error 0、必須の Scene の欠け 0。その職種の Scene を開き、object を 1 つ動かして保存した後、VCS の差分は、編集した Scene とその場所の定義の asset（体積の更新）だけで、`.meta` の変更と削除が無い（Addressables の group の登録の削除は、合否に数えない。§5 の F） | G2 | 選ばなかった職種への参照が保存で消える。隣の `.meta` の GUID が変わる |
| AC8 | `lighting` の Spring/4_2 と Spring/5_2 が、同じ集合を取る。その作業コピーで、README に書いた bake の手順（7 つの Scene を開いて確かめ、季節の Lighting を active にして焼く）のとおりに焼いた後、4_2 と 5_2 の renderer が全部 lightmap を持つ | I4 | 片方しか取らず、bake が成功して、もう片方の lightmap が外れる。両方を取ったのに、4_2 の Scene だけを開いて焼く |

**ここでは答えない問い**

- 定義を変えた時と、SVN で任意のフォルダが後から出来た時の、既存の作業コピーの更新（`update`）。次のスライスが、堅牢化より先に答える（下の owner の判断 1）。
- 堅牢化。`update` の後。
- 複数の場所を 1 回で選ぶ事（目的レビューの問い）。今回は 1 回に 1 か所で、いつも一緒に要る場所は `together` に書く。隣り合う場所を自由に組み合わせる作業が出たら、入力の形を決める。
- World Workspace が、取得していない場所を開こうとした時の案内。今は「Required scenes are missing」と出る。

**決めた事**

| 決める事 | 決定 | 理由（実測は §5） | 採らなかった形 |
|---|---|---|---|
| 選択の形 | 場所は変数の雛形で受ける。`*` は末尾の「直下だけ」に限る | 変数で場所の列挙が消える。作業者は場所を 1 つ選ぶので、場所をまたぐ `*` は 5 職種のどれにも要らない | 途中の `*`（例: 全 Cell の VFX）。Git では更新で新しい場所が入り、SVN では入らない差も出る。要る職種が出たら足せる |
| 無いかもしれない物 | `optional` で宣言する | 無いのが普通のフォルダが、216 か所中 214〜215 か所に在る | 無い物を全部黙って飛ばす（綴りの誤りが成功になる） |
| 引数 | 今の `-Profile` に `Spring/4_2` と書く | 作業者の操作が増えない | `-Season`・`-Cell` のような引数（特定のゲームの語が入る） |
| 定義の置き場 | ツールの設定 JSON を、取得の定義の正本にする。SampleGame の定義は、例として `tools/SourceAssets/examples/sample-game.json` に置く | 取得の前に読め、ツールと一緒に配れる | World Workspace の定義を data に出して共用する。Workspace が持つのは「開く Scene」で、取得には code・material・`.meta` も要る。共用しても定義の大半は残り、Editor の code の変更だけが増える |
| 二重持ちのずれ | AC6 で 1 回照合する。その後にずれても、取得の失敗か、Workspace の「Required scenes are missing」で見える | 黙って違う結果にはならない | 常設の照合テスト（ツールのテストに SampleGame の知識が入る） |
| bake を共有する組 | `together` に 1 行書き、Lighting では自動で両方を取る | 片方だけの bake は「成功」と表示され、もう片方を壊す。両方が手元に無ければ、正しい手順で焼けない。焼く時に両方を開く事は、README の手順で守る（§5 の E）。取る量の増分は 16 ファイル、38 KB | 焼く時だけ別の設定を選ばせる（選び忘れると壊れる）。組のパスを文字どおり書く（季節の共通の行も二重になる） |
| Level と Planner に Environment を含めるか | 含める | Cell の Scene を保存すると、体積を子から計算し直す。取っていない子は黙って飛ばされるので、体積が縮み得る。今は、ほかの子（Lighting・VFX・Events）の体積が全部 0 なので、Environment だけでよい。0 でなくなれば、その子も含める（README の後続に書く） | 含めない（1 フォルダ減るが、保存で定義の asset が変わり得る） |
| 除外の形（`!path`） | 作らない | 「場所以外の全部」と書ければ、code の 31 行は数行になる。ただし、新しい種類の場所が増えた時に、黙って余分に取る。列挙なら、足りない時に compile error で見える | — |
| SVN の引数の分け方 | 件数の 100 をやめ、文字数だけで分ける。実行ファイルのパス、固定の option、引用符を含めて、1 回の合計を 30,000 文字以下にする | 上限は文字数（実測で 32,766 文字）だけで、件数の上限は無い | 件数と文字数の両方（件数の値に根拠が無い） |
| SampleGame の構成 | 変えない | 共有の物と別の職種のフォルダが同じ階層に在るが、名前で 1 行ずつ書けば足りた | 共有の物を専用のフォルダへ集める（移す GUID とパスに対して、減る行は 0〜1） |

**スライス分割の判断。** 分けない。雛形・直下だけ・任意・組は、どれか 1 つが欠けても §1 の定義が書けず、問いに答えられない。変更は 4 つの module に収まる。`update` は、これが無くても問いに答えられ、既存の作業コピーを触る別の保証が要るので、次のスライスに分ける。

**判定定義。** AC1〜AC8 が全部 PASS なら GO。1 件でも FAIL なら NO-GO。FAIL が無く UNKNOWN が残れば保留し、足りない観測だけを取り直す。語の意味は §5。

**停止規則。** 最低条件（G・I）を満たし、問いに致命的な反証が無ければ GO で終える。未達のまま終えない。

**A3 後の例外承認:** なし。**決定記録:** なし。

**未決事項（owner の判断）**

| | 決める事 | この計画の扱い | 理由 | 採らない時 |
|---|---|---|---|---|
| 1 | 既存の作業コピーを、変わった定義に合わせる `update` を、今回作るか | 決着（owner、2026-12-30）。今回は作らず、次のスライスで、堅牢化より先に作る。最初は範囲を**広げるだけ**にする。それまでは、手元の編集を commit し、新しい保存先へ取り直す | owner は、定義も VCS で管理し、それで更新する使い方を前提にしている。`git pull` で新しくなるのは定義だけで、足りないフォルダは入らないので、この使い方には `update` が要る。今回に含めないのは、編集中の作業コピーを触り、手元の変更と途中の失敗の扱いを別に確かめる必要が在るからである。場所を足しただけなら定義は変わらず、通常の更新で足りる | — |
| 2 | 計画の凍結 | 決着（§0 の凍結記録） | — | — |

**次のスライス（`update`）の入力。** 問い: 手元の編集を失わずに、`git pull`・`svn update` の後の 1 回のコマンドで、新しい定義で足された物だけが、選んだ範囲へ入るか。今のツールは、取得した時の職種・場所と定義の版を作業コピーに残さない。もう一度選ばせるか、残すかを、そこで決める。範囲を狭める事は含めない。確かめた事: Git は規則を足すと、足した物だけが展開された（`git sparse-checkout add`。実測）。SVN は `svn update --set-depth infinity <パス>` で入った（§5 の I）。Phase D で README の「後続」の先頭へ移す。

## 3. 責務マップ

寿命は全部 1 呼び出し。公開面は CLI の引数（変えない）と、設定の JSON だけ。

| ファイル | 責務・変更理由・依存 | 検査 | 現在 → 見込み行数 |
|---|---|---|---|
| `Config.psm1`（新規） | JSON の形と、その中の名前・パス・雛形・組の検証。パスの文字列を、種類（ファイル・フォルダ・直下）と変数を持つ値へ 1 回だけ変える。変数へ値を入れて検査する関数も公開する。変わる理由は設定の書式。VCS・ディスクに依存しない | `Selection.Tests.ps1` | 0 → 230 |
| `Selection.psm1` | 職種と場所から、選択の集合と理由を決める。固定した版の一覧から、期待するファイルを導く。変わる理由は選択の意味。パスの文字列の書式を解釈せず、値の展開は `Config.psm1` の関数を呼ぶ（依存は `Selection → Config` の一方向） | `Selection.Tests.ps1` | 212 → 170 |
| `GitCheckout.psm1` | 選択の種類を sparse の規則へ変える（直下は `/dir/*` と `!/dir/*/`。浅い順に、深い選択より先に書く）。無い任意のパスの規則も書く | `Git.Tests.ps1` | 198 → 210 |
| `SvnCheckout.psm1` | 選択の種類を深さへ変える（直下は `files`、配下全部は `infinity`。浅い直下を先に打つ）。引数を文字数で分ける。種類ごとの深さを照合する。無い任意のパスは打たない | `Svn.Tests.ps1` | 143 → 170 |
| `source-assets.ps1` | module の読み込みと、無い任意のパスの表示 | 4 本のテスト | 70 → 75 |
| `Workspace.psm1`、`ClientProcess.psm1` | 変更なし | 既存 | 132、70 |
| `examples/sample-game.json`（新規） | SampleGame の定義の例。ツールの code は読まない | AC6〜AC8 | 0 → 90 |
| `tests/Selection.Tests.ps1`、`Git.Tests.ps1`、`Svn.Tests.ps1`、`TestSupport.ps1` | 新しい形の正例と失敗。素材は架空の名前（`areas/north/cells/…`）で作り、SampleGame と Unity の語を入れない | — | 133 → 230、405 → 470、212 → 290、212 → 240 |
| `README.md` | 設定の書き方（`version` 2）、場所を選ぶ取得、更新で入る物・入らない物（SVN で、任意のパスの大小文字の誤りが「無い」に見える事を含む。Git は規則の照合で止まる）、SampleGame の例（bake の手順、選んでいないフォルダの警告と空のフォルダは無視してよく、空のフォルダは SVN に足さない事、共有の Addressables の group の file に登録の削除の差分が出たら commit しない事）、定義の管理と配り方、設計の理由、後続 | docs-audit | 163 → 200 |

`Selection.psm1` は、分けないと約 320 行（50% 以上の増加）になる。設定の書式と選択の意味は別の理由で変わり、分ければ選択の側が文字列を解釈しなくなるので、分ける。`Git.Tests.ps1` は 500 行に近いが、取得元の fixture を共有するので分けない。asmdef、CI、Harness、Unity 側の file は変えない。

## 4. 実装計画

1. `Config.psm1` を切り出し、`version` 1 の既存のテストを期待を変えずに通す（AC5 の例外の 1 件は 2 で変える）。
2. `version` 2 の雛形・直下・任意・組を `Config.psm1` と `Selection.psm1` に足す（AC1、AC4、AC5）。
3. Git の規則（AC2）。展開の前の `check-rules` の照合は、今のまま新しい規則にも効かせる。
4. SVN の深さと、引数の分け方（AC3）。
5. `examples/sample-game.json` を置き、AC6 の照合を取る。
6. README を直し、例を両 VCS の fixture で 1 回ずつ流す。
7. §5 の動作確認（AC7、AC8）を取る。

- Phase A へ差し戻す条件: §1 の選択の規則では AC6 か AC7 を満たせない。`version` 1 の意味を変えないと実装できない。既存の作業コピーの変更か、Unity 側の code・構成の変更が要る。
- 対象外を維持する方法: `Workspace.psm1` と CLI の引数を変えない。ツールの code とテストに、Unity・SampleGame の語を書かない（例の JSON と README の例だけに書く）。

## 5. テストとレビュー計画

### 実装前の実測（2026-12-30）

Unity 6000.6.9f1、Git 2.56.1、Git LFS、SVN 1.15.0。取得元は `develop` の `40c5cca9` の repository の使い捨ての写し。完成した CLI の合否ではなく、計画の根拠である。

- **A. 部分的な取得で Editor が開く。** §1 の `lighting` に当たる選択を 145 個の文字どおりのパスへ展開し、1 本目のツールで取得した（4,899 ファイル、13 秒）。Library の無い状態から、compile error 0 で開いた（約 8.5 分）。
- **B. 定義の行数。** §1 の定義は、実測の時は 41 行（code と設定 30、場所 11）で、その後に `tools/SourceAssets/` の 1 行を足して 42 行になった。取得元の一覧で計算すると、5 職種 × 216 か所で、必須のパスの欠けは 0 だった。任意の Lighting は 214 か所、VFX と Events は 215 か所で無かった。場所の中の選択は、職種ごとに最大 50〜187 KB（`Seasons` 全体は 8.7 MB、3,125 ファイル）。
- **C. 選んでいないフォルダの `.meta` だけが在る時。** Unity は警告を出し、同じ名前の空のフォルダを作り、`.meta` は残した。Git の status は clean のまま。全部を取った checkout にも、同じ形の `.meta` が元から在る。SVN では空のフォルダが未管理（`?`）に見える。`svn update` は妨げないが、`svn add --force .` はそれを足し、取得元が後から同じ名前のフォルダを足すと、深さが infinity の親の中では tree conflict になる。
- **C'. 逆に、選んだフォルダの隣の `.meta` を取り忘れた時。** Unity が別の GUID で `.meta` を作り、Git には追跡ファイルの変更に見えた。commit すると GUID が変わる。だから §1 の `cell` に `C.meta` が要る。
- **D. Lighting の「開く・調整・保存」は、5_2 が無くても成り立つ。** World Workspace の必須の欠けは 0。4_2 の Cell は renderer 7 個、Environment は 3 個の全部が lightmap を持ち、script と material の欠けは無かった。光の強さと object の位置を変えて保存した差分は、触った 2 つの Scene と `Spring_Cell_4_2.asset`（体積と、空の `_attachedAssets`）だけ。取っていない Cell や VFX への参照は消えなかった。
- **E. Lighting の bake は、5_2 が無いと、もう片方を壊すか、出力の場所が割れる。** どの条件でも、bake は成功と表示された。

  | 条件 | 結果 |
  |---|---|
  | 4_2 だけ、季節の Lighting が active | 共有の `LightingData.asset` が書き換わり、後で開いた 5_2 の Cell と Environment の lightmap が全部外れた（2 回とも同じ） |
  | 4_2 だけ、Cell が active（World Workspace の開き方） | 出力が `Spring_Cell_4_2/` の下の新しいフォルダへ移り、共有の lightmap 2 枚が消えた。5_2 の lightmap は残った |
  | 4_2 と 5_2 の 7 つの Scene、季節の Lighting が active | Scene の差分 0。全部の renderer が lightmap を持ち、画素は commit 済みの物と同じ |

  **焼く時の手順。** 両方をディスクに取っても、開いていない Scene は bake に入らない。上の表の 1 行目と同じ構成で焼けてしまう。README の SampleGame の例に、次の 4 つを 1 組で書く。ツールと Unity 側での強制は、このスライスでは作らない。

  1. `Spring_Lighting` と、4_2・5_2 それぞれの Cell・Environment・Lighting の、計 7 つの Scene を同時に開く。World Workspace が開くのは選んだ 1 か所の分なので、もう片方の 3 つは追加で開く。
  2. Hierarchy に 7 つが揃っている事を確かめ、`Spring_Lighting` を active にする。
  3. 焼く。片方の場所だけでは焼かない。
  4. 4_2 と 5_2 の両方の renderer に lightmap が割り当たっている事を確かめてから commit する。
- **F. 範囲を狭めると、共有の Addressables の登録が消える（懸念の記録）。** Editor を開いたまま 5_2 をディスクから外すと、共有の Addressables の group から 5_2 の登録 4 件が消え、保存で書き込まれた。最初から無い Cell の登録は残った。別の選択で作った Library を写して開いた時も、その Library が覚えている 6 件（照明の Scene 2 件と 5_2 の Scene 4 件）が消えた。このプロジェクトは Addressables を使わない（owner、2026-12-30。通常の経路は Content Directory で、Addressables は互換用に残っている）ので、対策は作らず、懸念として記録するだけにする。Library の再利用（写す、CoW で複製する）は妨げない。この group の file に差分が出たら、commit しない。Addressables を使うプロジェクトがこのツールを使う時は、ここから考え直す。
- **G. 照明を取らない職種。** 季節と Cell の Lighting を外して 4_2 を開くと、焼き込みの無い見た目で開き、dirty にならず、保存しても照明の参照は残った。
- **H. Git の形。** `/dir/*` と `!/dir/*/` に深い選択を重ねる規則は、`git pull` の後も保たれ、直下の新しいファイルだけが入った。取得元に無いフォルダの規則を入れておくと、手元で作った物を `git add` でき、後から取得元に足された物も pull で入った。規則に無い新しいフォルダは `git add` が拒んだ。
- **I. SVN の形。** 直下を深さ `files`、選択を `infinity` で、浅い順に打つと同じ結果になった。後から浅い親に `files` を打つと、深い選択が消えた。無い任意のフォルダが後から取得元に出来ても、`svn update` では入らなかった（`svn update --set-depth infinity <パス>` で入る）。
- **J. SVN の引数の長さ。** 起動の合計が 32,766 文字なら通り、32,767 で起動に失敗した。一覧を file で渡す `--targets` は `info` に在り、`update`・`list`・`checkout` に無い。§1 の `lighting` の組の選択は 42 個で、合計は約 4,800 文字だった。
- **K. Planner。** §1 の `planner` に当たる選択（146 個のパスに展開、4,880 ファイル）を新しく取得して開いた。compile error 0、必須の欠け 0。Whitebox の Cell と Events の Scene が開き、object を 1 つ動かして保存できた。Scene の差分は動かした 1 行だけで、`.meta` の変更は無かった（Addressables の差分は、写した Library による F の物）。

確かめていない事: Level・Environment・VFX での Editor の起動（AC7 で取る）、World Workspace が無い任意の Scene を作る操作、SVN の作業コピーを Editor で開く事。

### テストと判定

- 単体テスト: 4 本を並列に流せる（一時フォルダは別々）。

  ```powershell
  pwsh -NoProfile -File tools/SourceAssets/tests/Selection.Tests.ps1 -Record <新しいフォルダ>
  pwsh -NoProfile -File tools/SourceAssets/tests/Workspace.Tests.ps1 -Record <新しいフォルダ>
  pwsh -NoProfile -File tools/SourceAssets/tests/Git.Tests.ps1 -Record <新しいフォルダ>
  pwsh -NoProfile -File tools/SourceAssets/tests/Svn.Tests.ps1 -Record <新しいフォルダ>
  ```

- 差し戻し中の起点: 変えた module に当たるテスト 1 本（`-Case` で絞ってよい）。Unity の `-Filter` は無い（Unity のテストに変更が無い）。
- 判定必須テスト（GO 候補の head で、上の 4 本を各 1 回。足すケースの名前は B で付け、下の対応を保つ）:

  | AC | テスト | 期待の出し方 |
  |---|---|---|
  | AC1 | Selection: 雛形と固定名の優先、2 つの雛形に合う名前、値の検査、変数の検証（組み合わせが 1 つのパスに現れる事と、`A/12` と `A1/2` が同じパスになる形を拒む事を含む）、直下だけの書式、組の和集合と検証。拒む例では VCS を起動していない事 | 手で書いた集合 |
  | AC2 | Git: 祖先の直下・深い選択・任意（在る／無い）を重ねた取得と、取得元を進めた後の pull。選択外の blob と LFS の実体が無い事 | fixture を作る時のパスと内容から |
  | AC3 | Svn: 同じ素材で同じ集合、深さ、更新。連続する 100 個以内で引数の合計が 32,767 文字を超える選択の取得（URL で長くなる文字を名前に使い、ローカルのパスは短く保つ）。分ける関数へ直接、長い名前の一覧を渡すケースも置く | AC2 と同じ期待。長さは fixture の側で計算し、記録に残す |
  | AC4 | Git と Svn: 無い必須、綴りを誤った場所、無い任意、種類の違う任意。A と B を組にし、A の必須は揃え、B だけに要る必須のファイルを 1 つ抜いて A を指定する | 終了コード、名指し、保存先が無い事 |
  | AC5 | 既存のケース（期待を変えない）と、`version` 1 の `*` と `{…}` | 既存の期待。base との差分で、既存のケースの期待が、AC5 の例外の 1 件のほかに変わっていない事を読む |

- 操作の検証経路（AC6〜AC8。B の担当が動作確認として取り、判定 C の担当が原記録と照合する）:
  1. **準備。** 判定する head の `tools/SourceAssets/examples/sample-game.json` の `source` だけを、`file:///` の使い捨ての写しに差し替える。5 職種の Spring/4_2 と、`lighting` の Spring/5_2 を、別々の新しい保存先へ取得する。`lighting` の 2 つのファイルの一覧を比べる（AC8 の前半）。
  2. **AC6。** `lighting` の作業コピーを Editor で開き、eval で `BuildOpenPlan` を 5 職種（Level は Full と Whitebox）× 216 か所について呼び、Scene の名前・variant・必須かどうかを書き出す。場所の一覧は取得元の Cell のフォルダから作る。各 Scene の `.unity` を取得元の一覧で探し、`plan` が示す選択に含まれるかを照合する。Full と Whitebox はファイル名が同じなので、variant が `Whitebox` なら `Variants/Whitebox/` の下、空なら `Variants/` の外だけを探す。必須の Scene は、0 件でも 2 件以上でも欠けと数える。216 か所 × 6 の件数と、欠けの一覧を残す。
     続けて、`plan` は取得元に接続せず、Scene だけの照合では `.meta` や共有のフォルダの欠けを見落とすので、必須のパスを全部照合する（Editor は要らない）。判定する head の JSON を製品の関数で 5 職種 × 216 か所へ展開し、取得元の一覧（`git ls-tree -r -t`）と比べ、無い・種類が違う・選ばれるファイルが 0 件の数を、職種ごとに残す。一覧は先にフォルダごとの件数へまとめ、場所ごとに全体を走査しない。
  3. **AC7。** 職種ごとに Editor を開き（Level は、Full と Whitebox の両方を調べ、Full を編集する）、compile error の数、`WorldWorkspaceSceneOpener.Resolve` の必須の欠け、開いた Scene、保存の後の `git status` と差分を記録する。最初に `environment` を Library なしで開く。残りの 4 つは、Editor を閉じた後に、その Library を写してから開く。`environment` の選択は他の 4 つの部分集合なので、この順なら F の差分が混ざらない。編集は、4 つへ写し終えてから行う。
  4. **AC8 の後半。** `lighting` の作業コピーで、判定する head の README の手順のとおりに焼く。焼く直前に開いている Scene の一覧と active の Scene、焼いた後の 4_2 と 5_2 の renderer と lightmap の数を記録する。
- 未知の操作経路の疎通: 1 と 4、`lighting` と `planner` の 2 と 3 の手順は、上の実測で通した。Library を写して開く手順も通った（起動から操作の完了まで 2 分弱）。
- 15 分以上の実行: Editor の動作確認が 1 単位。5 回の起動と bake 1 回で、上限 55 分、1 回。判定 C は取り直さず、原記録を照合する。テストの 4 本は並列で計 10 分以内の見込み。
- 判定の語: PASS は有効な観測が期待と一致。FAIL は有効な観測で違反を確かめた。UNKNOWN はどちらとも決められない（準備の失敗、必須のケースの欠落、記録の不足）。終了コードだけで決めない。記録の `head` が対象の head で、`changed` が空である事も確かめる。原記録にはこの PC のパスが入るので、commit も PR への添付もしない。
- 誤った実装の patch: なし。AC1〜AC4 は集合の完全一致と、名指しの失敗で確かめるので、§2 の不合格の例はどれも赤になる。
- 統合・Unity テスト、offline .NET の証拠、人間の目視、高コスト証拠、照合 script: なし。
- 全回帰ゲート: `流さない`。
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`。
- 独立レビュー・証拠の監査: `省略`（risk: normal）。判定 C は B と別の担当が行う。
- A0/A1 主担当・モデル・ベンダー: 本 HANDOFF の起草の session、Claude Opus 5.6、Anthropic。

### 5.1 A2 の独立レビューと A3 の採否

**入力版。** 固定 base `40c5cca914d7b882d4f692a6ba763ae1ed992fdd`（clean な detached checkout）。

| 観点 | 担当 | 入力 |
|---|---|---|
| アーキテクチャゲートと反証 | 起草と別の session、Claude Opus 5.6、Anthropic | HANDOFF copy の sha256 `4c72cd1753c03e0a8e361a2d5ae9c99af1f52e2fa0714fd490a2a35fe0604948` |
| 目的レビュー | 上とも別の session、Claude Opus 5.6、Anthropic | 目的と利用者の原文だけ。sha256 `e7b19cff04d9f8724641eb2113fff45c93dcd530cb48b025ea94207a3cece357` |

起草と同じモデルなので、共通の盲点が残り得る。

**A3 の採否（統合の担当は起草と同じ session）。**

| 指摘 | 採否 |
|---|---|
| 1. 既存のテストの 1 件が「version 2 は拒む」を期待していて、AC5 と両立しない（阻害） | 採用。AC5 に例外を 1 件書いた |
| 2. 任意だけの選択が全部無いと、名指しの無い内部のエラーになる（阻害） | 採用。0 件の選択は名指しで失敗にする。止めるのは期待を導く側で、`Workspace.psm1` は変えない |
| 3. 変数が別々のパスに現れるだけでは、無い組み合わせの場所が成功する（阻害） | 採用。全部の変数が、必須の同じ 1 つのパスに現れる事を求める |
| 4. AC6 の照合が、同じ名前の Full の Scene に当たり、Whitebox の欠けを見落とす（阻害） | 採用。variant ごとに探す場所を分けた |
| 5. AC3 の長さのテストが、今の 100 件ずつの code でも通り得る | 採用。100 個以内で上限を超える条件にした |
| 6. 0 件のフォルダ、10. キー・変数名・組・`version` 1 の細かい未定義 | 採用。§1 に規則を足した |
| 7. 任意のパスの大小文字の誤りが、SVN では「無い」に見える | 採用。README に書く。検査は足さない |
| 8. 体積の縮みは、ほかの子にも当たる | 採用。前提と、広げる条件を §2 に書いた |
| 9. 値を入れた後の検査の持ち主と、依存の向きが無い | 採用。§3 に書いた |
| 事実の誤り（README の行数、status） | 直した |
| 目的レビュー: 欠けず・余分なく揃う、入力は職種と場所だけ、不足は名指し、場所を足しても直さない、手元の変更を失わない、取得の前に選択を見られる | 計画に在る（G1〜G3、I1・I2、新しい保存先だけ、`plan`）。文は変えない |
| 目的レビュー: 場所の一覧、職種 × 場所の表、素材ごとのタグ、条件分岐を書ける設定言語、権限、自動の推定を作らない | 計画に無い。`{変数}`・`/*`・`optional`・`together` より先の書式は足さない |
| 目的レビュー: 複数の場所を同時に選べるか | 「ここでは答えない問い」に足した |

A2 の後に、実測の K と、F の Library の観測を足し、AC7 の順序を「いちばん小さい選択から」に直した。4 件の阻害の直しは、レビューの提案どおりの文の修正で、責務の分け方と選択の形は変わらないので、アーキテクチャのレビューはやり直さない。目的と利用者の文は変えていない。

**外部計画レビュー 1 巡目（2026-12-30、revision 1 = `07fd9b94`）の採否。** 指摘は [PR #386](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/386) のインライン 3 件と、[コメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/386#issuecomment-8203544228) 1 件。

| 指摘 | 採否 |
|---|---|
| 両方を取っても、5_2 の Scene を開かなければ、壊れた時と同じ構成で焼ける（P1） | 採用。7 つの Scene を開く・確かめる・active にする・焼いた後に確かめる、を 1 組の手順にし、AC8 をその手順で取る |
| AC6 が Scene だけを見て、`.meta` などの必須のパスの欠けを見落とす（P2） | 採用。必須のパスの全部を、5 職種 × 216 か所で取得元の一覧と照合する |
| 変数を続けて書くと、違う場所が同じパスになる（P2） | 採用。違う場所なら違うパスになる形だけを通す規則を §1 に足し、AC1 の拒む例にした |
| `together` のどちらの必須が欠けても失敗、空のフォルダの警告は許容し SVN に足さない | 採用。§1 と README の内容に書いた |
| bake の強制を Unity 側で作る事は、完了条件から外す | 採用。I4 に、ツールが守る範囲を書いた |
| `update` は見送る | 採用。owner の判断 1 は決着 |
| Library の再利用を認める | 採用。毎回の全 import は求めない |
| 広い範囲の Library を狭い方へ写すケースを AC7 に足す。Addressables の登録を build の直前に組み直す後続を作る | 不採用。owner が 2026-12-30 に、Addressables はこのプロジェクトで使わないので、懸念の記録だけでよいと決めた（§5 の F）。広い方から狭い方へ写した例は 1 つ在り（§5 の K）、Addressables のほかに意図しない差分は無かった |

設計の変更は、変数の検証を 1 つ強めた事だけで、責務の分け方・公開面・VCS の規則は変わらない。アーキテクチャのレビューはやり直さない。

**外部計画レビュー 2 巡目と、owner の指示（2026-12-30、revision 2 = `7d3aef2d`）の採否。** レビューは、1 巡目の 3 件の解消を確かめ、凍結を妨げる指摘は無いとした。

| 入力 | 採否 |
|---|---|
| 組の、指定していない側だけに必須の欠けが在るケースを、Git と SVN で確かめる | 採用。AC4 と、そのテストの行に書いた |
| Addressables の登録の削除を commit しない事を、README にも書く | 採用。README の内容に足した |
| 定義も VCS で管理し、それで更新する使い方が前提（owner） | 採用。定義の管理と配り方を §1 に書き、取る物に `tools/SourceAssets/` を足した（revision 2 では漏れていて、更新しても手元の定義が新しくならなかった）。AC6 で確かめる |
| `update` を次のスライスで、堅牢化より先に作る（owner） | 採用。revision 2 の「困った例が出たら作る」を置き換えた |

どれも、テストの 1 例、定義の 1 行、文書の内容と、スライスの順番の変更である。責務の分け方と選択の規則は変わらないので、レビューはやり直さない。

## 6. Phase B 実装結果

- 実装: §4 の 1〜7 を順に行った。
  - 設定の `version` 2（場所の雛形 `{変数}`、直下だけの `/*`、`optional`、`together`）。検証と値の展開は `Config.psm1`、選択の決定と期待するファイルの導出は `Selection.psm1`。
  - Git の直下と任意の規則、SVN の深さ（直下は `files`、配下は `infinity`、浅い順）、文字数による引数の分割（上限 30,000 文字）。無い任意のパスは、結果に名指しで出す。
  - `examples/sample-game.json`（42 パス）、README（書き方、定義の管理と配り方、SampleGame の例と bake の手順、設計の理由、後続）、テストの追加。
- HANDOFF との差:
  - 行数の見込みとの差: `Config.psm1` 312（見込み 230）、`Selection.psm1` 87（170）、`TestSupport.ps1` 289（240）、README 224（200）。設定の検証が `Config.psm1` に寄った。責務の分け方と依存の向きは §3 のまま。ほかの file は見込みの ±15% 以内。
  - `SvnCheckout.psm1` の、名前から版を引く表を、大小文字を区別する形に変えた。大小文字だけが違う 2 つのパスを、同じ物として扱わないため。
  - 既存のケースの期待の変更は、AC5 の例外の 1 件（未知の版を 2 から 3 へ）だけ。
  - 動作確認の手順の差は、下の「検証経路の期待と違う観測」に書いた。
- 未実行: 判定必須テストの判定 C での実行。Unity のバッチテストと Build（計画で「なし」）。
- implementation head commit: `436318f9b2d5633b6b2931887aee646d443ab7f4`
- Phase B 担当・モデル・ベンダー: 起草とは別の session、Claude Opus 5.6、Anthropic
- 発見 C の差し戻し（1 巡目、`93baa1e6`。上の B とも別の session、Claude Opus 5.6、Anthropic）: 変数の名前に依らず、場所の値を全部検査する形に直し、拒むケースを足した。README は、無かった任意のパスを SVN で後から取るコマンドを定義の書き方で分け（直下だけの指定では深さ `files`、下のフォルダも選んでいる定義では取り直す）、例の設定は `url` と `branch` の両方を変えると書いた。`Selection.Tests.ps1` は 18 件で失敗 0（直す前の code では 2 件が赤）。契約・責務・例の JSON は変えていない。

### 動作確認

- 対象 head: `436318f9b2d5633b6b2931887aee646d443ab7f4`
- 条件ごとの実行担当・環境・実行したコマンド: B の担当。Windows 11、PowerShell 7、Unity 6000.6.9f1、Git 2.56.1、SVN 1.15.0。取得元は対象 head の使い捨ての写し（Git LFS の実体つき）で、`sample-game.json` は `source` だけを差し替えた。
  - テスト: §5 の 4 本を `-Record` つきで並列に実行。
  - 取得: `source-assets.ps1 checkout -Config <差し替えた定義> -Role <職種> -Profile Spring/4_2 -Destination <新しい保存先>` を 5 職種。`lighting` は `Spring/5_2` も。
  - AC6: `lighting` の Editor で、eval から `BuildOpenPlan` を呼んで書き出し、取得元の一覧と `plan` の選択に照合。必須のパスは、`Config.psm1` と `Selection.psm1` の関数で展開し、`git ls-tree -r -t` の一覧と照合。
  - AC7: `unity open` で開き、eval で `Resolve`・`Open`、object を x に 0.25 動かして保存、`git status` と `git diff`。
  - AC8 の後半: 編集を戻した `lighting` で、README の手順のとおりに焼いた。
- 生の観測:
  - テスト: Selection 18 件、Workspace 8 件、Git 23 件、Svn 14 件。失敗 0、終了コード 0。SVN の長い引数のケースは 95 パス、合計 39,140 文字で、分割後はどれも 30,000 文字以下。
  - 取得: 6 回とも終了コード 0、status は clean。ファイル数は `environment` 4,792、`level` 4,795、`planner` 4,801、`vfx` 4,823、`lighting` 4,837。`lighting` の 4_2 と 5_2 は、ファイルの一覧が一致した。6 つとも `tools/SourceAssets/` のツールと `sample-game.json` が入っていた。
  - AC6（Scene）: 216 か所 × 6 = 1,296 組。場所の一覧は取得元の Cell のフォルダと一致した。

    | 職種 | 必須の Scene | 必須の欠け・重複 | 任意の Scene | 取得元に在る任意 | その欠け |
    |---|---|---|---|---|---|
    | Level（Full） | 216 | 0 | 0 | 0 | 0 |
    | Level（Whitebox） | 216 | 0 | 0 | 0 | 0 |
    | Environment | 432 | 0 | 0 | 0 | 0 |
    | Lighting | 648 | 0 | 216 | 2 | 0 |
    | Vfx | 648 | 0 | 216 | 1 | 0 |
    | Planner | 216 | 0 | 216 | 1 | 0 |

  - AC6（必須のパス）: 216 か所の延べで `environment` 7,992、`level`・`planner`・`vfx` 8,208、`lighting` 8,214。無い 0、種類の違い 0、ファイル 0 件 0。
  - AC7: どの職種も compile error 0、必須の Scene の欠け 0、missing script 0。最初の `environment` は Library なしで開いた（約 6 分）。保存の後の差分は次の file だけで、`.meta` と Addressables の差分は無かった。

    | 職種 | 開いた Scene | 保存の後の差分 |
    |---|---|---|
    | Level（Whitebox と Full。編集は Full） | Cell | `Spring_Cell_4_2.unity`、`Spring_Cell_4_2.asset`（体積と空の `_attachedAssets`） |
    | Environment | Cell、Environment | `Spring_Environment_4_2.unity`、`Spring_Environment_4_2.asset`（同上） |
    | Lighting | Cell、Environment、季節の Lighting、Cell の Lighting | `Spring_Lighting_4_2.unity` |
    | Vfx | Cell、Environment、季節の Lighting、VFX | `Spring_VFX_4_2.unity`（位置と、`_unscaledTime: 0` の 1 行） |
    | Planner | Whitebox の Cell、Events | `Spring_Events_4_2.unity` |

  - AC8 の後半: 焼く直前に 7 つの Scene が開き、active は `Spring_Lighting`。焼いた後、4_2 の renderer 10 個（Cell 7、Environment 3）と 5_2 の 7 個（Cell 5、Environment 2）の全部に lightmap が割り当たり、lightmap は 4 枚、出力の場所は `Spring_Lighting/` のまま。Scene の差分は無く、`LightingData.asset` と `.exr` 4 枚が変わった。
  - 保存先・状態: 原記録は B と同じ PC の使い捨ての作業場所に在る（commit も PR への添付もしない）。テストの記録の `head` は対象 head。
- 検証経路の期待と違う観測と、B への差し戻し: B への差し戻しは無い。
  - Editor を 2 列で並べて起動した時、終わらない Editor が残って 4 つになり、メモリの不足で eval が失敗した。この回の `environment`・`lighting`・`planner` の観測は使わず、そのうち 2 つの Editor は途中で止めた。その後、同時に 1 つだけで起動し直した。`level` の観測は並べて起動した回の物、`vfx` はその Editor が落ち着いてから取り直した物。Editor の起動は、計画の 5 回に対して 9 回になった。
  - console のエラーは、`level` 5 件、`vfx` 3 件、`planner` 4 件、`environment` 3 件、`lighting` 1 件。log では全部が、eval の応答が 5 秒を超えたという Pipeline の記録だった。
  - `level` は保存の後に、Scene がもう一度「未保存」の表示になった。その時の中身を別名で書き出すと、保存済みの file と同じだった。
  - `.exr` のバイト列は変わったが（§5 の E では画素が同じ）、画素の差は最大でも 0.000005 未満だった（値の最大は 2.5）。
- `未実施` の条件と理由・担当: なし

## 7. Phase C

### 発見 C

- 担当: B と別の session、Claude Opus 5.6、Anthropic。計画・実装と同じモデルなので、共通の盲点が残り得る。対象は 1 回目 `40c5cca9..436318f9`、2 回目は修正差分 `ac04057c..93baa1e6`。
- 構造: 責務・依存の向き・配置は §3 のとおり。見込みを超えた `Config.psm1`・`tests/Selection.Tests.ps1`・`tests/TestSupport.ps1` は非分割妥当、`Selection.psm1` は分割済み。
- 阻害の指摘 1 件（解消）: C-1。変数の名前が `Values` の雛形では、ほかの変数の値の検査が働かず、`a/*` のような場所が成功した（§1 の値の規則、AC1、I2）。`93baa1e6` で直り、修正を外すと足したケースが赤になる。
- 阻害しない指摘: N-1（SVN で後から取るコマンドが、直下だけの指定で選択の外まで取る）と N-2（例は `branch` も変える）は、README で直した。次の 3 件は後続（README の「堅牢化」）へ送る。
  - N-3: 職種・場所・グループの名前が `Keys` だと、読み込みが内部のエラーで止まる（1 本目から在る）。
  - N-4: 任意のパスが Git の submodule を指すと、「取得元に無い（任意）」と出て成功する。選択の外は入らない。
  - N-5: SVN で読む権限の無いパスが混ざると、XML の解析の失敗で止まる見込みで、原因の文が分かりにくい（ツールの通しでは未確認）。
- 確かめた範囲: `version` 1 の設定 1,500 件（乱数）で base と結果・エラー文が一致。乱数の木と選択 35 組を両 VCS で取得し、別に作った正解と一致。§2 の不合格の例に当たる誤り 13 通りで、対応するケースが赤。
- 機械検査: `contract-audit` errors 0、`docs-audit` errors 0。
- 差し戻し: 1 巡で収束。

### 判定 C

- 結論: **GO**。AC1〜AC8 は全部 PASS、FAIL 0、UNKNOWN 0、阻害の指摘 0。対象 head は `93baa1e64975d516c19d6b4fffa0ae0693d47a70`。
- 担当: 計画・実装・差し戻し・発見 C と別の session、Claude Opus 5.6、Anthropic。同じモデルなので、共通の盲点が残り得る。
- テスト 4 本（同時に各 1 回、98 秒）: Selection 18、Workspace 8、Git 23、Svn 14。失敗 0、終了コード 0。記録の `head` は対象 head、`changed` は空。

  | AC | 決め手 |
  |---|---|
  | AC1 | 選択と拒否の 7 ケース。VCS を起動していない事は、正しい設定なら「git が見つかりません」になる対照で確かめた |
  | AC2 | pull の後の 13 ファイルが期待と一致し、選択外の blob と LFS の実体が 0 |
  | AC3 | 取得 3 通りと組 2 通りで、パスと SHA-256 の集合が Git と一致。長い引数は 95 パス、39,140 文字で、分割後の最大は 29,990 文字 |
  | AC4 | 無い組み合わせ、綴りの誤り、組の相手だけの欠け、任意だけで全部無い選択が、両 VCS で終了 1 と名指しになる |
  | AC5 | base の 47 ケースが全部残り、期待の変更は未知の版の 1 件だけ |
  | AC6 | 1,296 組の Scene と、必須のパスの全部で、欠け・重複・種類の違い・0 件が 0。6 つの作業コピーにツールと定義が在る |
  | AC7 | 5 職種とも compile error 0、必須の Scene の欠け 0。差分は編集した Scene とその場所の定義の asset だけ |
  | AC8 | 4_2 と 5_2 の一覧（4,837 件）が一致。焼く直前は 7 つの Scene、active は `Spring_Lighting`。焼いた後の lightmap は 4_2 が 10/10、5_2 が 7/7 |

- AC6〜AC8 の証拠（対象 head `436318f9`）を使う理由: `Config.psm1` の変更は場所の値の列挙の書き方だけで、両方の head で 5 職種 × 216 か所を展開した 41,480 行が一致した。README の bake の手順は同文。`Selection.Tests.ps1` は取得にも Editor にも使わない。`unity/` と `examples/sample-game.json` は同一。
- §6 の要約と原記録の違い（合否に影響しない）:
  - 保存の直後に「未保存」と出た記録は、`planner` の Events の Scene にも在る。保存は成功し、差分は動かした 1 行だけだった。原因は確かめていない。
  - `level` の 2 度目の「未保存」と、別名で書き出した中身が同じだった事は、原記録に残っていない。
  - `level` と `environment` の log には、Pipeline の `ObjectDisposedException` と、`environment` の終了時の abort も在る。compile と Scene の error ではない。
- 未実行: なし。確かめていない範囲: 4_2 以外の場所の Editor の観測（計画の範囲外）、SVN の作業コピーを Editor で開く事。

全回帰ゲート: `流さない`。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 省略（risk: normal）、証拠の監査 省略（risk: normal）

## 9. Phase D

- harvest: README の「後続」（`update` の入力、堅牢化の N-3〜N-5、まだ答えていない問い）と、Editor program の D-2 の段落。この commit の次の commit で行い、この file を削除する。
- 証拠: 判定の原記録は、同じ PC の Artifact Storage に固定する。取得は task `source-asset-selection` の `evidence inspect`。
