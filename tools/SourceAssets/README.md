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

**定義の管理と配り方。** 定義の JSON は、素材と同じ取得元で管理する。最初の取得では手元に何も無いので、このフォルダと定義だけを先に渡す。`paths` に定義の在るフォルダを書いておけば、取得した作業コピーにも入り、以後は通常の更新で定義が新しくなる。**定義が新しくなっても、取る範囲は変わらない。** 範囲は取得した時の定義で決まる。新しい定義の範囲が要る時は、手元の編集を commit し、新しい保存先へ取り直す。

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
| 取得の時に無かった任意のパス | 入る | 入らない。取り直すか、下のコマンドを 1 回実行する |

SVN で、取得の時に無かった任意のパスを後から取るコマンドは、定義の書き方で違う。作業コピーのフォルダで実行する。

| 定義の書き方の例 | コマンド |
|---|---|
| `castle/light/`（配下の全部）、`castle/light.bin`（ファイル） | `svn update --parents --set-depth infinity --ignore-externals castle/light`（ファイルなら `castle/light.bin`） |
| `castle/light/*`（直下だけ） | `svn update --parents --set-depth files --ignore-externals castle/light` |

- 直下だけの時は、末尾の `/*` を外したフォルダの名前を渡し、深さを `files` にする。`infinity` では、選んでいない下のフォルダまで入る。
- そのフォルダの下も選んでいる定義（`castle/light/*` と `castle/light/lamps/` など）では、`files` のコマンドを使わず、取り直す。取得済みの下のフォルダが、作業コピーから外れる。

取得するのは最新の 1 版だけで、それより前の履歴は作業コピーに無い。

**SVN の更新で選択からずれる場合**

- 取得元で、選んだパスかその親が、削除・置換されたか、ファイルとフォルダの間で変わった時。選択の外が入るか、選択の中が欠ける。どちらも終了 0 なので、取り直す。
- 外部参照（`svn:externals`）の定義が在る時の、`--ignore-externals` を付けない更新。取得の時に在った定義は、結果に表示する。

**設定を変えた時と取り直す時**は、別の新しい保存先へもう一度取得する。既存の作業コピーは変えない。手元の編集は、先に commit して取得元へ返す。

## 失敗した時

| 表示 | する事 |
|---|---|
| 部分取得（filter）に対応していると確認できません | Git の取得元の管理者に、`uploadpack.allowFilter` を有効にしてもらう。ツールは全件の取得に切り替えない |
| 設定 '…' は在りません、2 つ以上の雛形に合います | `-Profile` の値を、表示された設定名の形と比べる |
| 選択したパスを取得できません | `-Profile` の場所の綴りを確かめる。正しければ、設定のパスの綴り、大小文字、末尾の `/` を、取得元と比べる |
| 選択の規則が、選んだパスと一致しません | 取得元に、大小文字だけが違うパスが在る。取得元で名前を直す |
| LFS の実体が入っていません | `git lfs install` を済ませ、`GIT_LFS_SKIP_SMUDGE` を外す。取得元に実体が無ければ、置いた人に push してもらう |
| 取得したファイルが選択と一致しません（SVN）、svn update が失敗しました（`E721113` を含む） | 選んだパスの文字が、この PC の code page で表せない時に起こる。英数字の親フォルダを選ぶ |
| 外側の作業コピーを調べられない | 表示された VCS のクライアントを入れるか、作業コピーの外へ保存する |

どの失敗でも、原因を直した後に同じコマンドをもう一度実行できる。強制終了で残った `.sa-` のフォルダは、ツールは触らないので、手で消す。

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
```

`-Record <フォルダ>` を足すと、確かめる元になった記録を `<名前>.jsonl` に残す（`Git` は分けた process ごと）。実行した版、起動したコマンドと出力、期待と実際のファイルの一覧と SHA-256 が入る。素材の本体は入らない。この PC のパスが入るので、commit しない。

`-Case '<名前の一部>*'` で絞れる。

## 設計の理由

- **Git の `core.ignoreCase` は変えない。** `false` にすれば、大小文字だけが違うパスは更新で入らない。ただし、手元でファイル名の大小文字だけを変えた時に、Git が別のファイルとして足し、取得元に 2 つのパスを作る。
- **Git の `merge.renames` は変えない。** `false` にすれば、改名の検出で選択の外を読まない。ただし、改名された先へ編集を運ぶ merge ができなくなる。
- **更新で守れる範囲が VCS で違うのは、選択を覚える物が違うからである。** Git はパスの規則が覚えるので、取得元でフォルダが作り替えられても同じパスに効く。SVN は作業コピーの node が深さを覚え、作り替えられた node には引き継がれない。
- **外側の Git が管理しているかは、index に在るかで決める。** `git rm` した名前は index に無いので、保存先にできる。外側に増えるのは、未追跡の 1 項目だけである。
- **入れ子の SVN は、最寄りの作業コピーだけを調べる。** 内側に置き換わった後の外側の登録は、`svn info` にも `svn status` にも出ない。

- **場所の値は、変数の雛形だけで受ける。** 途中の `*`（全部の場所の、ある職種のフォルダなど）は作らない。作業者は場所を 1 つ選ぶので要らず、更新で新しい場所が入るかが Git と SVN で変わる。
- **`!path` のような除外は作らない。** 「これ以外の全部」と書けると、新しい種類のフォルダが増えた時に黙って余分に取る。列挙なら、足りない時に失敗か compile error で見える。
- **無い物を黙って飛ばさない。** まだ無い事が正常か、綴りの誤りかは、取得元の一覧からは区別できない。だから、チームが `optional` で宣言した物だけを飛ばし、結果に出す。
- **SVN の引数は、文字数だけで分ける。** Windows の起動の上限は合計の文字数（実測で 32,766 文字）で、件数の上限は無い。
- **SampleGame の定義と World Workspace の定義は、別に持つ。** Workspace が持つのは開く Scene で、取得には code・material・`.meta` も要る。ずれた時は、取得の失敗か、Workspace の「Required scenes are missing」で見える。
- **SampleGame の `level` と `planner` は、Environment も取る。** Cell の Scene を保存すると、体積を子の Scene から計算し直し、取っていない子は黙って飛ばされる。今は Lighting・VFX・Events の体積が 0 なので、Environment だけで足りる。0 でなくなれば、その子も定義に足す。

## 後続

### 既存の作業コピーを、新しい定義に合わせる（`update`。次に作る）

通常の更新で新しくなるのは定義だけで、定義に足されたフォルダは作業コピーに入らない。今は取り直すしか無い。

**先に確かめる問い:** 手元の編集を失わずに、`git pull` か `svn update` の後の 1 回のコマンドで、新しい定義で足された物だけが、選んだ範囲へ入るか。最初は、範囲を広げるだけにする（狭める事は含めない）。場所を足しただけなら定義は変わらず、通常の更新で足りる。

- ツールは、取得した時の職種・場所と定義の版を作業コピーに残さない。もう一度選ばせるか、残すかを決める。
- Git は、`git sparse-checkout add` で足した規則の物だけが展開された。SVN は、`svn update --set-depth infinity <パス>` で入った。
- SVN で、取得済みの深い選択の親に `--set-depth files` を打つと、深い選択が作業コピーから外れる（手元で変えたファイルと未管理のファイルはディスクに残った）。直下だけの指定が後から足される定義を、別に扱う必要が在る。
- 更新をツールが受け持てば、上の表の「更新で選択からずれる場合」も外せる。SVN は、親を `svn update --depth empty` で進めてから、選択を `--set-depth infinity` で新しい版へ進めると、作り替えの後も選択どおりになった。Git は、進める先の版で取得の時と同じ照合を流せば、大小文字だけが違うパスを入る前に止められる。

### 堅牢化（実際に使った後に、起きた物だけを作る）

- 選択の中のリンク、`svn:special`、submodule を拒むか。今は辿らないだけである。任意のパスが submodule を指すと、「取得元に無い（任意）」と出る。親の reparse point の扱い。
- Windows で表せない名前、大小文字の衝突、文字コードを戻せない引数の、事前の検出。
- 同じ保存先への同時の取得、取得元と保存先の重なり、広告を守らない取得元、余分な LFS の実体の検出。
- 保存先の親のパスに `;` が在ると、`GIT_CEILING_DIRECTORIES` の区切りと重なり、探索の上限が効かない。取得で外側が変わる順序は見つかっていない。
- 職種・場所・グループの名前が `Keys` だと、設定の読み込みが内部のエラーで止まる（PowerShell が辞書の `.Keys` を同名のキーの値と読む）。
- SVN で、読む権限の無いパスが選択に混ざると、`svn info` の XML が途中で切れる。XML の解析の失敗で止まる見込みで、原因の文が分かりにくい。ツールの通しでは確かめていない。
- 中断が、動いているクライアントの終了まで待つ。
- 親の status が変わらない submodule の中でも、保存先を拒む場合が在る。
- SVN のエラー文が、日本語の Windows で文字化けする。`E` で始まる番号は読める。
- `svn:externals` の中の `#` で始まる注釈の行も、外部参照の定義として表示する。
- テストを CI に載せる事。runner に SVN のクライアントと、対象を選ぶ仕組み（`tools/offline-test-inputs.ps1`）の変更が要る。

### まだ答えていない問い

- 複数の場所を 1 回で選ぶか。今は 1 回に 1 か所で、いつも一緒に要る場所は `together` に書く。隣り合う場所を自由に組み合わせる作業が出たら、入力の形を決める。
- World Workspace で、取得していない場所を選んだ時の案内。今は「Required scenes are missing」と出る。

### 確かめていない事

実運用の取得元、HTTPS での取得、認証、Ctrl+C のキー入力での中断。SVN の作業コピーを Unity Editor で開く事。SampleGame の例で、4_2 と 5_2 のほかの場所を Editor で開く事（216 か所の全部は、取得元の一覧との照合だけ）と、World Workspace を使わずに新しい Scene を作る操作。

計画、実測、判定の経緯は、取得の仕組みが [PR #384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384)、職種と場所の選択が [PR #386](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/386) に在る。
