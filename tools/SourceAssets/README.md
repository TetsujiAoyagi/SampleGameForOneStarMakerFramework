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
