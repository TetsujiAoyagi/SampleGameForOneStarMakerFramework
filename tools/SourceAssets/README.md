# 職種と設定で、必要な元アセットだけを取得する

作業者が職種と設定を選ぶと、チームが決めたファイルだけが入った、編集できる Git か SVN の作業コピーを作る。選ばなかったファイルの本体は転送しない。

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

取得するのは最新の 1 版だけで、それより前の履歴は作業コピーに無い。

**SVN の更新で選択からずれる場合**

- 取得元で、選んだパスかその親が、削除・置換されたか、ファイルとフォルダの間で変わった時。選択の外が入るか、選択の中が欠ける。どちらも終了 0 なので、取り直す。
- 外部参照（`svn:externals`）の定義が在る時の、`--ignore-externals` を付けない更新。取得の時に在った定義は、結果に表示する。

**設定を変えた時と取り直す時**は、別の新しい保存先へもう一度取得する。既存の作業コピーは変えない。手元の編集は、先に commit して取得元へ返す。

## 失敗した時

| 表示 | する事 |
|---|---|
| 部分取得（filter）に対応していると確認できません | Git の取得元の管理者に、`uploadpack.allowFilter` を有効にしてもらう。ツールは全件の取得に切り替えない |
| 選択したパスを取得できません | 設定のパスの綴り、大小文字、末尾の `/` を、取得元と比べる |
| 選択の規則が、選んだパスと一致しません | 取得元に、大小文字だけが違うパスが在る。取得元で名前を直す |
| LFS の実体が入っていません | `git lfs install` を済ませ、`GIT_LFS_SKIP_SMUDGE` を外す。取得元に実体が無ければ、置いた人に push してもらう |
| 取得したファイルが選択と一致しません（SVN）、svn update が失敗しました（`E721113` を含む） | 選んだパスの文字が、この PC の code page で表せない時に起こる。英数字の親フォルダを選ぶ |
| 外側の作業コピーを調べられない | 表示された VCS のクライアントを入れるか、作業コピーの外へ保存する |

どの失敗でも、原因を直した後に同じコマンドをもう一度実行できる。強制終了で残った `.sa-` のフォルダは、ツールは触らないので、手で消す。

## テスト

Git、Git LFS、SVN（`svnadmin` を含む）が要る。使い捨ての取得元を一時フォルダに作り、ネットワークは使わない。CI には載せていない（runner に SVN のクライアントが無い）。

```powershell
pwsh -NoProfile -File tools/SourceAssets/tests/Selection.Tests.ps1
pwsh -NoProfile -File tools/SourceAssets/tests/Workspace.Tests.ps1
pwsh -NoProfile -File tools/SourceAssets/tests/Git.Tests.ps1
pwsh -NoProfile -File tools/SourceAssets/tests/Svn.Tests.ps1
```

`-Record <フォルダ>` を足すと、確かめる元になった記録を `<名前>.jsonl` に残す（`Git` は分けた process ごと）。実行した版、起動したコマンドと出力、期待と実際のファイルの一覧と SHA-256 が入る。素材の本体は入らない。この PC のパスが入るので、commit しない。

`-Case '<名前の一部>*'` で絞れる。

## 設計の理由

- **Git の `core.ignoreCase` は変えない。** `false` にすれば、大小文字だけが違うパスは更新で入らない。ただし、手元でファイル名の大小文字だけを変えた時に、Git が別のファイルとして足し、取得元に 2 つのパスを作る。
- **Git の `merge.renames` は変えない。** `false` にすれば、改名の検出で選択の外を読まない。ただし、改名された先へ編集を運ぶ merge ができなくなる。
- **更新で守れる範囲が VCS で違うのは、選択を覚える物が違うからである。** Git はパスの規則が覚えるので、取得元でフォルダが作り替えられても同じパスに効く。SVN は作業コピーの node が深さを覚え、作り替えられた node には引き継がれない。
- **外側の Git が管理しているかは、index に在るかで決める。** `git rm` した名前は index に無いので、保存先にできる。外側に増えるのは、未追跡の 1 項目だけである。
- **入れ子の SVN は、最寄りの作業コピーだけを調べる。** 内側に置き換わった後の外側の登録は、`svn info` にも `svn status` にも出ない。

## 後続

今のツールは、パスを文字どおり列挙した設定から取得する。何を取るかをフォルダ構成から導く事と、敵対的な入力や競合への備えは、まだ無い。

### 何を取るかの定義（次に作る）

職種別のフォルダが場所ごとに在る構成（OSM の [27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) の軸 B）では、手で書く設定が場所の数だけ要り、場所が増えるたびに古くなる。職種と場所から選択を導く定義を足して、初めて実用になる。

**先に確かめる問い:** チームが少ない設定で必要な素材を定義でき、作業者がその選択だけで仕事を始められるか。例えば、bake の出力を共有する 2 つの Cell で、片方の担当が、もう片方の全素材を取らずに作業できるか。場所が増えた時に、設定を何か所直すか。

確かめた事:

- **フォルダの親子で決まる範囲は、目的に合う。** SampleGame の Cell 1 個（Spring の 4_2）の Scene 6 個と、季節の Scene 2 個で text の参照を辿ると、自分のフォルダ、祖先の直下のファイル、祖先の下の別のフォルダ、code に閉じた。
- **親子で決まらない単位が在る。** bake の出力（`LightingData.asset`）はバイナリで、一緒に bake した別の Cell（5_2）の Scene も指す。5_2 を取らずに 4_2 の作業が成り立つかは、確かめていない。
- **定義の元は、SampleGame の Editor の World Workspace に在る。** 職種・季節・座標から開く Scene の組を code で持つ。Editor の code のままでは、取得の前に読めない。
- **パターンで場所の列挙を省ける。** Git の規則 `/S/Cells/*/VFX_*/` は、全部の Cell の職種フォルダだけを選び、後から足された Cell も `git pull` で入った。SVN は、取得と更新の時に展開する形になる。
- **直下だけを選ぶ形は、両方に在る。** Git は `/dir/*` と `!/dir/*/`、SVN は深さ `files`。
- **ツールが更新を受け持てば、上の表の「更新でずれる場合」を外せる。** SVN は、親を `svn update --depth empty` で進めてから、選択を `--set-depth infinity` で新しい版へ進めると、作り替えの後も選択どおりになった。Git は、進める先の版で取得の時と同じ照合を流せば、大小文字だけが違うパスを入る前に止められる。

決める事と、確かめる事:

- 選択の形（パターン、直下だけ）と、`update` を足すか。設定の `version` で、今の形と分けられる。
- 定義を data に出すか。共有する物のフォルダと、別の職種の Scene のフォルダが同じ階層に並ぶ時に、名前で見分けるか、置き場を決めるか。SampleGame の構成は変えてよい。
- 選んでいないフォルダの `.meta` だけが在る時の、Unity Editor の動き。
- 選択が増えた時の、SVN の起動の引数の長さ。今は 100 件ずつに分けるだけで、長いパスを 100 件ほど選ぶと、Windows の上限を超えて失敗する（何も残らない）。件数と長さの両方で分ける。

### 堅牢化（実際に使った後に、起きた物だけを作る）

- 選択の中のリンク、`svn:special`、submodule を拒むか。今は辿らないだけである。親の reparse point の扱い。
- Windows で表せない名前、大小文字の衝突、文字コードを戻せない引数の、事前の検出。
- 同じ保存先への同時の取得、取得元と保存先の重なり、広告を守らない取得元、余分な LFS の実体の検出。
- 保存先の親のパスに `;` が在ると、`GIT_CEILING_DIRECTORIES` の区切りと重なり、探索の上限が効かない。取得で外側が変わる順序は見つかっていない。
- 中断が、動いているクライアントの終了まで待つ。
- 親の status が変わらない submodule の中でも、保存先を拒む場合が在る。
- SVN のエラー文が、日本語の Windows で文字化けする。`E` で始まる番号は読める。
- `svn:externals` の中の `#` で始まる注釈の行も、外部参照の定義として表示する。
- テストを CI に載せる事。runner に SVN のクライアントと、対象を選ぶ仕組み（`tools/offline-test-inputs.ps1`）の変更が要る。

### 確かめていない事

実運用の取得元、HTTPS での取得、認証、Ctrl+C のキー入力での中断。既存の作業コピーの設定の切替と同期は、手元の編集の扱いを自動で決めないために、作っていない。

計画、実測、判定の経緯は [PR #384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384) に在る。
