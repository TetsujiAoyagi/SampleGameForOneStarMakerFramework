# 職種と場所を選んで、必要な元アセットだけを取得する

作業者が職種と設定（場所など）を選ぶと、チームが決めたファイルだけが入った、編集できる Git か SVN の作業コピーを作る。選ばなかったファイルの本体は転送しない。

Unity、ゲームのプロジェクト、ビルド済みの Content は要らない。このフォルダと設定の JSON だけを配って使える。

## 要る物

Windows、PowerShell 7.4 以降（確認した版は 7.7.1）と、取得元に合わせたコマンドラインのクライアント。

| 取得元 | クライアント | 確認した版 |
|---|---|---|
| Git | [Git for Windows](https://git-scm.com/)。LFS を使う取得元では [Git LFS](https://git-lfs.com/) も入れ、`git lfs install` を 1 回実行する | 2.56.1、LFS 3.8.1 |
| SVN | [TortoiseSVN](https://tortoisesvn.net/) の command line client tools。インストーラの既定では入らないので、選んで入れる | 1.15.0 |

保存先が、もう一方の VCS の作業コピーの中に在る時は、その VCS のクライアントも要る（例: Git 管理のプロジェクトの下へ SVN から取る時の `git`）。

ツールは認証を尋ねない。初めて使う取得元では、先に `git ls-remote <URL>` か `svn info <URL>` を手で 1 回実行し、クライアントに認証を済ませておく。

## 設定を書く（チーム）

```json
{
  "version": 1,
  "source": { "vcs": "git", "url": "https://example.org/art.git", "branch": "main" },
  "roles": {
    "background": { "town": ["town-art"], "forest": ["forest-art"] },
    "sound":      { "town": ["town-sound"] }
  },
  "groups": {
    "palette":    { "paths": ["shared/colors.ase"] },
    "town-art":   { "paths": ["town/models/"], "requires": ["palette"] },
    "forest-art": { "paths": ["forest/models/"], "requires": ["palette"] },
    "town-sound": { "paths": ["town/audio/"] }
  }
}
```

- `roles` は、職種 → 設定 → グループの一覧。`requires` に書いたグループも、続けて選ばれる。
- `paths` は、末尾が `/` ならフォルダの配下の全部、そうでなければファイル 1 個。取得元の中の相対パスを、大小文字のとおりに書く。ワイルドカードは無い。
- フォルダの隣のファイルは選ばれない。Unity の素材なら、`town/models.meta` も書く。
- 素材同士の依存は調べない。要る共通素材は、チームが `requires` に書く。
- SVN では `source` を `{ "vcs": "svn", "url": "https://example.org/svn/art/trunk" }` にする。パスの基点は、この URL の直下。
- URL は `https://` か `file:///`。資格情報は書けない。

### 場所ごとに同じ構成を、1 回だけ定義する（`version` 2）

場所の数だけ同じ並びのフォルダが在る時は、設定名を雛形にする。場所が増えても、定義は直さない。

```json
{
  "version": 2,
  "source": { "vcs": "git", "url": "https://example.org/art.git", "branch": "main" },
  "roles": {
    "modeling": { "{area}/{room}": ["common", "room"] },
    "lighting": { "{area}/{room}": ["common", "room", "light"] }
  },
  "together": { "lighting": [["castle/hall", "castle/stairs"]] },
  "groups": {
    "common": { "paths": ["shared/*", "shared/materials/", "{area}/*"] },
    "room":   { "paths": ["{area}/rooms/{room}/*", "{area}/rooms/{room}/props/"] },
    "light":  { "optional": ["{area}/rooms/{room}/light/"] }
  }
}
```

`-Role lighting -Profile castle/hall` を選ぶと、`{area}` が `castle`、`{room}` が `hall` になる。`version` 1 の書き方はそのまま使え、`version` 1 の設定では下の 4 つは働かない。

| 書き方 | 意味 |
|---|---|
| `{名前}` | 場所の値。設定名では `/` で区切った要素の全体に、`paths` と `optional` ではどこにでも書ける。名前は英数字と `_`。固定の設定名が雛形より優先し、2 つ以上の雛形に合う場所は失敗する |
| 末尾の `/*` | そのフォルダの直下のファイルだけ。下のフォルダは入らない。`*` はほかの所には書けない |
| `optional` | 在れば取る物。まだ無いのが普通のフォルダに使う。取得元に無ければ、結果に「取得元に無い（任意）」と出る |
| `together` | 職種ごとの、一緒に取る場所の組。どれを選んでも全部の場所を取る。どれかの必須が欠ければ失敗する |

- 雛形の変数の全部を含む**必須**のパスが 1 つ要る（上の例では `{area}/rooms/{room}/*`）。無いと、場所の綴りを誤っても共通の物だけを取って成功するので、設定の誤りとして拒む。
- そのパスは、違う場所なら必ず違うパスになる形にする。`{area}{room}/` や `{area}_{room}/` だけでは、値の切れ目が分からないので拒む。`{area}/` のように 1 つの変数だけの要素が別に在り、残りが 1 つに決まればよい（`{area}/rooms/{area}_{room}/` は通る）。
- `optional` に書いたパスの綴りの誤りは、「無い」と区別できない。最初に、在る場所で 1 回取得し、結果に名指しされない事を確かめる。大小文字だけの誤りは、Git では規則の照合で止まるが、SVN では「無い」と出る。

**定義の管理と配り方。** 定義の JSON は、素材と同じ取得元で管理する。最初の取得では手元に何も無いので、このフォルダと定義だけを先に渡す。`paths` に定義の在るフォルダを書いておけば、取得した作業コピーにも入り、以後は通常の更新で定義が新しくなる。**定義が新しくなっただけでは、取る範囲は変わらない。** 足された物は、下の `update` を 1 回実行すると入る。定義の在るフォルダを `paths` に書いておかないと、作業コピーに定義が無く、`update` を使えない。

## 取得する（作業者）

```powershell
pwsh tools/SourceAssets/source-assets.ps1 plan -Config art.json -Role background -Profile town
pwsh tools/SourceAssets/source-assets.ps1 checkout -Config art.json -Role background -Profile town -Destination work-town
```

`plan` は、選ばれるパスと理由を表示する。接続も書き込みもしない。`checkout` は、終了 0 の時だけ保存先が在り、版・件数・保存先を表示する。

- 保存先は、まだ無いフォルダにする。親は在るフォルダで、ローカルディスクに限る。既存の作業コピーの中でもよい。外側の作業コピーが管理している名前は、ディスクに無くても、大小文字だけが違っても拒む。Git の submodule の中は、その submodule の `.gitignore` などが保存先を無視している時だけ置ける。無視していないと、親の repository の status に submodule の変更として出るので拒む。
- 途中の内容は、保存先と同じ親の `.sa-` で始まるフォルダに在る。取得できたら保存先へ移し、失敗したら消す。
- 取得の最後に、固定した版の一覧と実際のファイルを照合する。不足、余分、LFS の実体の欠けは失敗にする。

## 取得した後

| | 更新 | 編集を返す |
|---|---|---|
| Git | `git pull` | `git commit` と `git push` |
| SVN | `svn update --ignore-externals` | `svn commit` |

**Git の更新で選択の外が入る場合**

- 取得元が、選んだパスと ASCII の大小文字だけが違うパスを足した時。
- 手元で編集したファイルを取得元が削除・改名し、merge か rebase になった時。取得元で足されたファイルの本体を読む。
- `git pull --stat` のように、差分の表示を引数で求めた時と、`git log --follow` で改名を辿った時。

`git lfs pull` と `git lfs fetch` は使わない。LFS の実体は `git pull` で入る。確認した版では、この 2 つは選択の外の本体が無い事を `missing object` として止まった。

ツールは作業コピーの設定に、`merge.stat=false`、`rebase.stat=false`、`branch.<ブランチ>.mergeOptions`（取得の時に効いていた値と `--no-stat`）を書く。差分の表示が、変わった全ファイルの本体を取り寄せるためである。merge オプションを変える時は、この作業コピーの設定を変え、`--no-stat` を残す。

**直下（`/*`）と任意（`optional`）の、更新での違い**

| 取得元で足された物 | Git | SVN |
|---|---|---|
| `/*` の直下のファイル | 入る | 入る |
| `/*` の直下の、選んでいないフォルダ | 入らない | 入らない |
| 取得の時に無かった任意のパス | 入る | 入らない。更新の後に `update` を実行する |
| `/*` の直下のファイル。そのフォルダの下を先に取得していて、`/*` が後から定義に足された時 | 入る | 入らない。更新の後に `update` を実行する（`update` が、該当するフォルダを毎回表示する） |

取得するのは最新の 1 版だけで、それより前の履歴は作業コピーに無い。

**SVN の更新で選択からずれる場合**

- 取得元で、選んだパスかその親が、削除・置換されたか、ファイルとフォルダの間で変わった時。選択の外が入るか、選択の中が欠ける。どちらも終了 0 で終わる。欠けた分は `update` で入る。入った選択の外は、`update` では外れないので、取り直す。
- 外部参照（`svn:externals`）の定義が在る時の、`--ignore-externals` を付けない更新。取得の時に在った定義は、結果に表示する。

**取り直す時**（職種や場所を変える、定義から減った物を外す）は、別の新しい保存先へもう一度取得する。既存の作業コピーは変えない。手元の編集は、先に commit して取得元へ返す。定義に物が足されただけなら、取り直さずに次の `update` を使う。

## 定義に足された物を、今の作業コピーへ入れる（`update`）

通常の更新で新しくなるのは定義だけで、定義に足されたフォルダは入らない。更新の後に `update` を 1 回実行すると、足された物だけが入る。commit していない編集は、そのままでよい。

```powershell
git pull        # SVN では svn update --ignore-externals
pwsh tools/SourceAssets/source-assets.ps1 update -Config tools/SourceAssets/art.json
```

- `-Config` には、作業コピーの中に在る定義を渡す。そのファイルが入っている作業コピーが対象になる。
- 職種と場所は、`checkout` が作業コピーの管理領域（`.git` か `.svn`）に残した記録から読む。`update` より前の版のツールで取得した作業コピーには記録が無いので、最初の 1 回だけ、取得した時と同じ `-Role` と `-Profile` を付ける。
- 版は進めない。職種や場所を変える事と、範囲を狭める事はできない。定義から減った物は、消さずに「残した物」として表示する。
- 「今の版の定義では、足す物は無い」と出た時は、定義がまだ古い事が在る。先に更新する。

**SVN で次の表示が出た時**

```text
[注意] 次のフォルダの直下に後から足されたファイルは、svn update では入りません。
       svn update の後に、もう一度この update を実行してください。
  town/   （下のフォルダ town/models/ の取得を保つため、town/ の範囲は広げていません）
```

失敗ではない。今回足す物は入っている。この後にチームが `town/` の直下へファイルを足した時は、`svn update` だけでは入らず、エラーも出ない。このフォルダが在る作業コピーでは、`svn update` の度に `update` も実行する。

**止まった時**

始める前の確認で止まった時は、「作業コピーのファイルと範囲は変えていません」と出る。表示された直し方のとおりに直し、同じコマンドをもう一度実行する。コマンドが表示された時は、同じ行に書かれた「消える物」を確かめてから、そのまま PowerShell 7.4 以降（`pwsh`）に貼る。Windows PowerShell 5.1 では動かない物が在る。手で書き直すと、名前の `[ ]` が展開され、似た名前の別のファイルの編集を消す事が在る。

| 表示 | する事 |
|---|---|
| 足す位置に、手元の物が在ります | 要る物なら先に別の場所へ移す。要らない物か、途中で止まった `update` の書きかけなら、表示されたコマンドを実行する。今の中身は消える |
| 手元で消した事になっている（Git） | 受け取るなら 1 つ目、消すなら 2 つ目のコマンドを実行する。足す位置に置いた物をどけた後にも出る事が在り、その時は 1 つ目。`git add` した中身が残っていれば、そう表示し、2 つ目はそれも消す |
| 手元で追加・削除・改名の予定に在る（SVN） | commit するか、予定を取り消すか、別の名前にする。取り消すと、その位置に在る手元の物が元の中身で上書きされる事が在るので、先に移す。足す物が無くても、広げるフォルダ自身かその親が予定に在れば止まる |
| 登録せずに消したか、別の種類の物に置き換えた（SVN） | 消した物は、戻すなら 1 つ目、消すなら 2 つ目のコマンドを実行する。1 つ目が一緒に取り消す予定と property の変更は、名前で表示する。ファイルとフォルダを置き換えた物は、先に別の場所へ移す。名前の大小文字だけを変えた物は、元の名前に戻す（名前を変えるには `svn mv` を使う）。どちらも、そのまま `svn revert` を打つと、置いた物が中のファイルごと消える |
| 違う版の物が混ざっています、今の版より後に取得元で消えたか変わっています（SVN） | commit の後か、取得元で親のフォルダごと置き換わった時に起きる。`svn update --ignore-externals` を実行する |
| Git LFS の実体が入っていません（Git） | 先に、`git lfs install`、`GIT_LFS_SKIP_SMUDGE`、取得元に実体が在るかを直す。その後で、表示された 1 行をファイルごとに実行する。実体が届かない間は、入らないだけで、ファイルは残る。失敗したら、原因を直して、同じ行をもう一度実行する。**容量不足などで最後の書き込みだけが失敗すると、ファイルはディスクから消える。** この時も同じ行で戻る。戻さずに commit すると、削除を取得元へ送る事が在る。待つ間に、その位置に自分のファイルを置いたなら、この行は実行しない（上書きする） |
| lock が残っています | 前の実行が途中で止まった跡。Git や SVN を使う道具がほかに動いていない事を確かめ、表示されたコマンドを実行する |
| このツールの書いた形ではありません、範囲を絞っていません（Git） | 取得の範囲（sparse-checkout）が手で変えられている。元に戻すか、手元の編集を commit して取り直す |
| 足すパスが長過ぎて、今の設定では置けません（Git） | `git config core.longpaths true` を実行する。global の設定が `false` だと、作業コピーの設定より強い |
| 選ばれない物が在ります（記録の無い作業コピーの最初の 1 回） | 職種か場所が、取得した時と違う。取得した時の指定が分からなければ取り直す |

「範囲を広げる途中で止まりました」と出た時と、**強制終了か電源断の後は、commit の前に、同じ `update` をもう一度実行する。** 足す物の一部だけが入っていて、Git では書きかけのファイルが変更に見える事が在る。そのまま commit すると、壊れた中身を取得元へ送る。

## 失敗した時

| 表示 | する事 |
|---|---|
| 部分取得（filter）に対応していると確認できません | Git の取得元の管理者に、`uploadpack.allowFilter` を有効にしてもらう。ツールは全件の取得に切り替えない |
| 設定 '…' は在りません、2 つ以上の雛形に合います | `-Profile` の値を、表示された設定名の形と比べる |
| 選択したパスを取得できません | `-Profile` の場所の綴りを確かめる。正しければ、設定のパスの綴り、大小文字、末尾の `/` を、取得元と比べる |
| 選択の規則が、選んだパスと一致しません | 取得元に、大小文字だけが違うパスが在る。取得元で名前を直す |
| `git pull` が、編集していない LFS のファイルを名指しして `Your local changes ... would be overwritten` で止まる | Git LFS を入れていない人が、実体のまま commit した物である。中身が同じでも `git status` に変更と出て、取得元が LFS で入れ直した後の更新が止まる。`git checkout -- <パス>` と `git stash` では直らない。先に、名指しされたパスごとに `git -c filter.lfs.process= -c filter.lfs.clean= -c filter.lfs.required=false status --porcelain -- '<パス>'` を実行する。**何も出なければ編集していない**ので、そのファイルを消して、もう一度 `git pull` を実行する。何か出たら編集が在るので、先に別の場所へ写す |
| LFS の実体が入っていません | `git lfs install` を済ませ、`GIT_LFS_SKIP_SMUDGE` を外す。取得元に実体が無ければ、置いた人に push してもらう |
| 取得したファイルが選択と一致しません（SVN）、svn update が失敗しました（`E721113` を含む） | 選んだパスの文字が、この PC の code page で表せない時に起こる。英数字の親フォルダを選ぶ |
| 外側の作業コピーを調べられない | 表示された VCS のクライアントを入れるか、作業コピーの外へ保存する |

`update` で止まった時は、上の「止まった時」を見る。どの失敗でも、原因を直した後に同じコマンドをもう一度実行できる。強制終了で残った `.sa-` のフォルダは、ツールは触らないので、手で消す。

## 例: SampleGame

[examples/sample-game.json](examples/sample-game.json) は、このリポジトリの SampleGame を、5 職種（`level`、`environment`、`lighting`、`vfx`、`planner`）と 216 か所（4 季節 × 54 Cell）で選ぶ定義である。`source.url` と `source.branch` の両方を、自分の取得元と、そこで SampleGame が在るブランチに変えて使う。

```powershell
pwsh tools/SourceAssets/source-assets.ps1 checkout -Config tools/SourceAssets/examples/sample-game.json -Role lighting -Profile Spring/4_2 -Destination D:/work/spring-4_2
```

取得したフォルダの `unity/` を Unity Editor で開き、World Workspace で同じ職種・季節・座標を選ぶ。

**Spring の 4_2 と 5_2 の Lighting を焼く手順。** この 2 か所は bake の出力を共有するので、`lighting` ではどちらを選んでも両方を取る。ただし、開いていない Scene は bake に入らない。片方だけを開いて焼くと、成功と表示されるのに、もう片方の lightmap が外れるか、出力の場所が割れる。ツールはこれを止めないので、次の 4 つを続けて行う。

1. `Spring_Lighting` と、4_2・5_2 それぞれの Cell（`Spring_Cell_*`）・Environment（`Spring_Environment_*`）・Lighting（`Spring_Lighting_*`）の、計 7 つの Scene を同時に開く。World Workspace が開くのは選んだ 1 か所の分なので、もう片方の 3 つは追加で開く。
2. Hierarchy に 7 つが揃っている事を確かめ、`Spring_Lighting` を active にする。
3. 焼く。片方の場所だけでは焼かない。
4. 4_2 と 5_2 の両方の renderer に lightmap が割り当たっている事を確かめてから commit する。

**取得した範囲だけで開いた時に起きる事**

- 選んでいないフォルダの `.meta` だけが在るので、Unity は警告を出して空のフォルダを作る。無視してよい。SVN では空のフォルダが未管理に見えるが、足さない。`svn add --force .` は足してしまうので使わない。後から取得元に同じ名前のフォルダが足されると、衝突する。
- 逆に、選ぶフォルダの隣の `.meta` は必ず定義に書く。無いと、Unity が別の GUID で作り直す。
- 共有の Addressables の group の file（`unity/Assets/AddressableAssetsData/AssetGroups/`）に、取っていない素材の登録の削除が差分として出る事が在る。Library を別の範囲の作業コピーから写した時などに起きる。commit しない。

## テスト

Git、Git LFS、SVN（`svnadmin` を含む）が要る。使い捨ての取得元を一時フォルダに作り、ネットワークは使わない。CI には載せていない（runner に SVN のクライアントが無い）。

```powershell
pwsh -NoProfile -File tools/SourceAssets/tests/Selection.Tests.ps1
pwsh -NoProfile -File tools/SourceAssets/tests/Workspace.Tests.ps1
pwsh -NoProfile -File tools/SourceAssets/tests/Git.Tests.ps1
pwsh -NoProfile -File tools/SourceAssets/tests/Svn.Tests.ps1
pwsh -NoProfile -File tools/SourceAssets/tests/Update.Tests.ps1
```

`-Record <フォルダ>` を足すと、確かめる元になった記録を `<名前>.jsonl` に残す（`Git` と `Update` は分けた process ごと）。実行した版、起動したコマンドと出力、期待と実際のファイルの一覧と SHA-256 が入る。素材の本体は入らない。この PC のパスが入るので、commit しない。

`-Case '<名前の一部>*'` で絞れる。

`Update` は、試験の準備ができなかったケースを `UNKNOWN` と表示し、失敗に数える。製品の誤りとは限らないので、理由を見て流し直す。

## 設計の理由

- **Git の `core.ignoreCase` は変えない。** `false` にすれば、大小文字だけが違うパスは更新で入らない。ただし、手元でファイル名の大小文字だけを変えた時に、Git が別のファイルとして足し、取得元に 2 つのパスを作る。
- **Git の `merge.renames` は変えない。** `false` にすれば、改名の検出で選択の外を読まない。ただし、改名された先へ編集を運ぶ merge ができなくなる。
- **更新で守れる範囲が VCS で違うのは、選択を覚える物が違うからである。** Git はパスの規則が覚えるので、取得元でフォルダが作り替えられても同じパスに効く。SVN は作業コピーの node が深さを覚え、作り替えられた node には引き継がれない。
- **外側の Git が管理しているかは、index に在るかで決める。** `git rm` した名前は index に無いので、保存先にできる。外側に増えるのは、未追跡の 1 項目だけである。
- **入れ子の SVN は、最寄りの作業コピーだけを調べる。** 内側に置き換わった後の外側の登録は、`svn info` にも `svn status` にも出ない。

- **`update` は、Git の規則を 2 回に分けて書く。** Git は、足すファイルを 1 個でも書けないと前の規則を当て直し、その規則に合わない手元のファイルをディスクから消す。1 回目に、今ディスクに在る物を全部含む規則を書いておくと、2 回目が失敗しても残る。`git sparse-checkout add` は、直下だけの指定を後ろに足した時に、取得済みの深い選択を消すので使わない。
- **`update` は、SVN の深い選択の親を `files` に広げない。** `--set-depth files` は、下のフォルダを作業コピーから外し、手元の削除と改名の予定を消す。代わりに、直下のファイルを 1 つずつ取る。そのフォルダは毎回表示する。
- **`update` は、SVN で足すパスが古くなっていないかを、今の版より後の履歴で確かめる。** 消して commit した物を、古い版から戻さないためである。最新の一覧に出る「最後に変わった版」は、コピーか改名で置かれたフォルダの中では古いままなので、差し替わった事に気付けない。
- **`update` は、足す位置に手元の物が在れば始めない。** Git と SVN は中身を残すが、作業者の知らない変更か競合になる。
- **消すか戻すコマンドは、その位置に失って困る物が無い時だけ示すか、何が消えるかを添えて示す。** SVN は、大小文字だけを変えた名前を「無い」と答え、`svn revert` で編集を上書きするので、ディスクも見る。Git LFS の実体の欠けは、Git が実体を置くはずの所（登録した属性が LFS の対象で、登録した中身が pointer）に、その pointer の文か、同じ実体を指す標準の形の文と全部同じ物が在る時だけである。それ以外の中身は手元の編集として残す。標準の形でない pointer のファイルは、実体が入っていても `git status` に変更として出るので、status では決めない。
- **`update` は、lock と書きかけのファイルを自分で消さない。** 動いている別の process の lock か、作業者の物かを区別できない。消すコマンドだけを示す。
- **戻すコマンドを示す前に、ツールがそのファイルの本体を取り寄せる。** 確認した版の `git checkout -- <パス>` は、本体をまだ持っていないと 1 回目に失敗し、手元のファイルだけを消す。
- **LFS の実体の欠けの案内は、実体を手元の cache へ取り寄せてから、ファイルを書く。** Git の checkout は、書く前に今のファイルを消すので、取得元に実体が無いと、消えたまま終わる。次の `update` はそれを手元の削除と読み、実体が届いても入れない。先に `git cat-file --filters` で取り寄せれば、届かない時はそこで止まり、ファイルが残る。`git lfs pull --include` は使わない。`[ ]` を展開し、名指ししたファイルを入れずに、名前の似た隣のファイルを動かして成功と答えた（Git LFS 3.8.1）。
- **置いた中身を確かめる時は、Git LFS の変換を切った `git status` でも比べる。** LFS の対象なのに実体のまま commit された物（Git LFS を入れていない人が push すると出来る）は、比べる時に git-lfs が pointer へ直すので、中身が同じでも変更と出る。時刻だけで同じと決まる時は出ないので、答えが揺れる。変換を切れば、改行の変換だけを含めて比べられる。pointer の物は、変換を切ると必ず違って見えるので、実体の SHA-256 で決める。
- **取得の範囲は記録しない。** 記録するのは職種と場所だけである。範囲の正本は Git の規則と SVN の深さで、写すとずれる。
- **場所の値は、変数の雛形だけで受ける。** 途中の `*`（全部の場所の、ある職種のフォルダなど）は作らない。作業者は場所を 1 つ選ぶので要らず、更新で新しい場所が入るかが Git と SVN で変わる。
- **`!path` のような除外は作らない。** 「これ以外の全部」と書けると、新しい種類のフォルダが増えた時に黙って余分に取る。列挙なら、足りない時に失敗か compile error で見える。
- **無い物を黙って飛ばさない。** まだ無い事が正常か、綴りの誤りかは、取得元の一覧からは区別できない。だから、チームが `optional` で宣言した物だけを飛ばし、結果に出す。
- **SVN の引数は、文字数だけで分ける。** Windows の起動の上限は合計の文字数（実測で 32,766 文字）で、件数の上限は無い。
- **SampleGame の定義と World Workspace の定義は、別に持つ。** Workspace が持つのは開く Scene で、取得には code・material・`.meta` も要る。ずれた時は、取得の失敗か、Workspace の「Required scenes are missing」で見える。
- **SampleGame の `level` と `planner` は、Environment も取る。** Cell の Scene を保存すると、体積を子の Scene から計算し直し、取っていない子は黙って飛ばされる。今は Lighting・VFX・Events の体積が 0 なので、Environment だけで足りる。0 でなくなれば、その子も定義に足す。

## 後続

### 更新もツールが受け持つ（使って要ると分かった時）

`update` は版を進めない。更新まで受け持てば、上の「更新で選択の外が入る場合」と「更新で選択からずれる場合」も外せる。SVN は、親を `svn update --depth empty` で進めてから、選択を `--set-depth infinity` で新しい版へ進めると、作り替えの後も選択どおりになった。Git は、進める先の版で取得の時と同じ照合を流せば、大小文字だけが違うパスを入る前に止められる。

範囲を狭める事と、職種や場所を変える・足す事も、要ると分かった時に決める。

### `update` で分かっている不足

どれも、手元の編集が消える物ではない。

- 足す物が無い回に LFS の欠けで止まっても、「範囲を広げる途中で止まりました」と出る。
- Git LFS の pointer の文が標準の形でない時（古い `version` の行、CRLF など）、`checkout` は、取得の直後の変更として失敗するか、`git-media` の形では実体の欠けを見逃す。先頭の BOM などで壊れていて git-lfs も pointer と読まない文は、実体のまま commit された物と区別できないので、文のまま入って成功する。逆に、LFS の対象でないファイルに標準の形の文が在ると、`checkout` は失敗し、`update` は通す。
- 標準の形でない pointer の位置に、正しい実体を先に置いておくと、1 回目だけ「中身の違う手元のファイル」で止まる。
- 実体がどこにも無い pointer の文を自分で `git add` すると、実体の欠けとして止まる。`git checkout HEAD -- <パス>` で元の物に戻る。
- pointer の文とほぼ同じ長さ（約 130 byte）の LFS のファイルを、ほかの道具が排他で開いていると、閉じるよう案内して止まる。
- SVN で、足す位置の親が未管理の入れ子の作業コピーだと、コマンドが内側に効いて失敗し、直し方の案内が無い。
- 次は code を読んだだけで、通しでは確かめていない。SVN で、置き換えの予定に在るフォルダは範囲の不足を見分けられない。SVN で、大小文字だけが違う 2 つのファイルが両方とも範囲に入ると、合わない案内で止まる。記録の無い Git の作業コピーで、範囲の外に自分で足して commit した物が在ると、選ばれない物と数えて止まる。

### 堅牢化（実際に使った後に、起きた物だけを作る）

- 選択の中のリンク、`svn:special`、submodule を拒むか。今は辿らないだけである。任意のパスが submodule を指すと、「取得元に無い（任意）」と出る。親の reparse point の扱い。
- Windows で表せない名前、大小文字の衝突、文字コードを戻せない引数の、事前の検出。
- 同じ保存先への同時の取得、取得元と保存先の重なり、広告を守らない取得元、余分な LFS の実体の検出。
- 保存先の親のパスに `;` が在ると、`GIT_CEILING_DIRECTORIES` の区切りと重なり、探索の上限が効かない。取得で外側が変わる順序は見つかっていない。
- 職種・場所・グループの名前が `Keys` だと、設定の読み込みが内部のエラーで止まる（PowerShell が辞書の `.Keys` を同名のキーの値と読む）。
- SVN で、読む権限の無いパスが選択に混ざると、`svn info` の XML が途中で切れる。XML の解析の失敗で止まる見込みで、原因の文が分かりにくい。ツールの通しでは確かめていない。
- 中断が、動いているクライアントの終了まで待つ。
- 一部だけを `svn switch` した作業コピーへの `update`。別の URL の物が混ざっているかは見ていない。
- Git の `update` が途中で失敗すると、足す位置に手で作った空のフォルダが消える事が在る。中にファイルが在れば残る。
- 親の status が変わらない submodule の中でも、保存先を拒む場合が在る。
- SVN のエラー文が、日本語の Windows で文字化けする。`E` で始まる番号は読める。
- `svn:externals` の中の `#` で始まる注釈の行も、外部参照の定義として表示する。
- テストを CI に載せる事。runner に SVN のクライアントと、対象を選ぶ仕組み（`tools/offline-test-inputs.ps1`）の変更が要る。

### まだ答えていない問い

- 複数の場所を 1 回で選ぶか。今は 1 回に 1 か所で、いつも一緒に要る場所は `together` に書く。隣り合う場所を自由に組み合わせる作業が出たら、入力の形を決める。
- World Workspace で、取得していない場所を選んだ時の案内。今は「Required scenes are missing」と出る。

### 確かめていない事

実運用の取得元、HTTPS での取得、認証、Ctrl+C のキー入力での中断。`update` と同時に別の Git・SVN・TortoiseSVN が動く時と、電源断。Git LFS の拡張（pointer の `ext-` の行）を設定した環境と、登録していない `.gitattributes` だけが LFS の対象を決めている作業コピー。SVN の、実際の大きさの作業コピーでの `update`。SVN の作業コピーを Unity Editor で開く事。SampleGame の例で、4_2 と 5_2 のほかの場所を Editor で開く事（216 か所の全部は、取得元の一覧との照合だけ）と、World Workspace を使わずに新しい Scene を作る操作。

計画、実測、判定の経緯は、取得の仕組みが [PR #384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384)、職種と場所の選択が [PR #386](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/386)、`update` が [PR #389](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/389) に在る。
