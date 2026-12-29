# 職種と設定に応じて Git・SVN から元アセットを選択取得する

作業者は職種と設定を選ぶ。チームが定義した対応表を使い、必要なファイルだけが入った編集可能な作業コピーを作る。

| 職種 | 設定 | 取得する素材 |
|---|---|---|
| 背景 | 街 | 街のモデル、共通の色見本 |
| 背景 | 森 | 森のモデル、共通の色見本 |
| 音声 | 街 | 街の音声 |

背景担当が「街」を選んだとき、森のモデルや街の音声は転送しない。

## 0. メタデータ

- type: `slice`
- status: Phase B 完了、外部実装レビュー 1・2 回目の計 7 件を反映済み（計画は revision 7 で凍結済み。PR #384）。発見 C は阻害の指摘 0 件で、その他の指摘のうち 2 件を直した。判定 C の 1 回目は GO で、指摘 2 件を直して取り直した 2 回目も GO。次は Phase D。
- branch: `codex/s5-e-pin-writer`（既存 PR を継続）。Phase A は task `s5-e` の下で進めた。B からは task `source-assets` を start して使い、`s5-e` は S5-e 本体（pin・hook・batch）の作業のために終了させない。
- implementation base commit: `bc767eddf96177868c8837597b5373277e96b2a6`
- implementation head commit: `8c60ab015c609f9fcd69c5291883110e5025b2d5`
- A3 凍結記録（revision 7）: 承認者 owner（root）、2026-12-30（JST）、対象 revision 7（この行を含む commit）。根拠: 統合の担当の会話で、owner が「コメント来たので確認して対応してみて」「きみから見て凍結していい、と思えたら凍結しよか」「残りはスライス担当者でいい気もするし」と指示した。外部計画レビューの最後の巡は、revision 6（`e224d969cb388afefb3bdafed3e593f42581efa4`）で前巡の 3 件の反映を確認し、阻害の指摘なしで、凍結判断に進んでよいとした。統合の担当は、§5 の Git の事実を計画と同じ引数の clone で取り直した上で、凍結してよいと判断した（§5.1）。revision 6 との差は、最後の巡が勧めた文言の明確化と、履歴の実測の訂正である
- risk: `normal`。外部 CLI で新規の作業コピーだけを作る。既存コピーの変更・削除や常駐処理は持たない。
- owner: root（依頼者）
- created: 2026-12-29
- expires: 2027-02-28 または Phase D
- harvest to: `tools/SourceAssets/README.md`（実装と検証を終えた使い方と、§2 の「ここでは答えない問い」）。関連 program から本書へのリンクを差し替える。
- Phase A snapshot / B result / evidence bundle / C' blind bundle の取得案内: 未生成。tracked HANDOFF を使い、同一 PC の各担当へ引き継ぐ。
- 引継ぎ票: 次は Phase D の担当（進行役）。作業は、判定の証拠の保存と取得の確認、`tools/SourceAssets/README.md` への harvest、本書の削除、最終 head の CI の確認、`develop` へのマージ、task `source-assets` の終了と後始末である。マージは、判定 C が GO、最終 head の CI が緑、未解決の阻害の指摘なし、の 3 つが揃えば行ってよい（owner が進行役への指示で承認済み）。task `s5-e`、remote branch `codex/s5-e-pin-writer`、S5-e 本体の worktree は残す。

## 1. 目的と対象外

- 目的: 職種と設定に応じて、作業に必要なビルド前のアセットだけを SVN または Git から取得できるようにする。
- 利用者: 素材を使う制作担当者と、職種や作業ごとに必要な素材を定義するチームの担当者。
- 改訂の根拠: [revision 2 の目的と利用者の原文](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/c37480e1e1c32e47708deb5ff3500d03862f5f2f/docs/handoff/PIN_WRITER_AND_HOOK.md#1-目的と対象外) はプロジェクトへの直接配置と配布物の取得までを一つにしていた。2026-12-29、owner が上記の目的と、特定のエンジンやゲームの前提を外す方針を明示した。これを今回の入力とする。
- revision 4 の入力（2026-12-29）: 外部計画レビューが §4 の手順を両 VCS で実測し、取得後の更新、編集の戻し、保存先の置き場所、規模を指摘した（§5.1）。owner は反映を指示した。同じ日に owner は次の 5 点を述べた。
  - この計画は、OSM が前提にするフォルダ構成を基にするつもりだった。上の「特定のエンジンやゲームの前提を外す」とは矛盾しない。OSM は Unity を前提にしていない（BackEnd が漏れ出している所は在る）。
  - 何を取るかを定義しなければ、取得の基盤を作っても意味が無い。それが計画から漏れているのが良くない。
  - その定義を、取得の基盤（本書）の後に作る順でよい。
  - SampleGame はサンプルなので、フォルダ構成を変えてよく、提案してよい。
  - 場所ごとにパスを列挙する問題は、正規表現の類を入れれば解決するのではないか。どうするかは後で決めてよい。
- この入力の扱い: revision 3 までは、何を取るかを「チームが手で書くパスの一覧」に任せ、フォルダ構成から導く事を計画に入れていなかった。revision 4 は、それを 2 本目として切り出す（§2）。本書の取得だけでは、OSM のフォルダ構成のプロジェクトで目的を満たさない。
- revision 5 の入力（2026-12-29）: revision 3 を起草した session が、revision 4 を使い捨てのリポジトリで試し、更新での保証を破る手順 3 件と、検証上の 2 点を指摘した（[PR のコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8188656661)、§5.1）。owner は対応を指示し、「SVN は諦めるのも一つの手で、全部を取るしかないより、それでもずっと良い」と述べた。revision 4 は、見つかった穴を「保証の外側」として並べていた。revision 5 は、更新での保証を「選択を何が覚えているか」から書き直した（§2 の I1）。
- revision 6 の入力（2026-12-30）: 同じ session が revision 5 の修正差分を確かめ、前回の 5 件の反映と、新しい 3 件を報告した（[PR のコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8196951471)、§5.1）。外側の作業コピーが管理している場所へ公開できる、取得元が大小文字だけ違うフォルダを足すと Git の更新で入る、公開先でだけ効く Git の設定を見落とす、の 3 件である。owner は対応を指示し、この方法ではファイルの移動の履歴を辿る操作が遅くなるかもしれないが、やむを得ないと述べた。3 件は 2 つの見落としから出ていた。計画はパスを大小文字を区別する文字列として扱っていたが、作業コピーを置く Windows のファイルシステムは区別しない。また、利用者の設定と外側の作業コピーの状態を、1 つの時点と 1 つの形で読んで判断していた。revision 6 は、名前の比べ方をファイルシステムに合わせ、設定は読んで書き分けずに必ず書く形に直した（§2 の I1・I3、§4 の 2・3）。
- revision 7 の入力（2026-12-30）: 同じ session が revision 6 を読み直し、前巡の 3 件の反映を確認して、1 本目は現行の設計で凍結判断に進んでよいとした（[PR のコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8197714323)、§5.1）。重要度を、起こりやすさ・実害・復旧の手間・対策の費用で見直し、追加の検査とテストは求めず、保証の文言を実測に合わせる 2 点を勧めた。owner は対応を指示し、統合の担当が凍結してよいと判断したら凍結する事と、残りはスライスの担当に任せてよい事を述べた。
- 現況: [既存の checkout の案内](../../unity/Assets/Docs/Architecture/20-variant-checkout-workflow.md#1-概要) では取得は手動。[既存の通知](../../tools/content-acquire-request.ps1) は取得後に配布物を要求するもので、元ファイルを選べない。[この repo の属性](../../.gitattributes) には画像・音声等の LFS 指定がある。旧案はどの職種でも全素材を取得して通り得た。
- 現況（何を取るかの定義）: OSM のフォルダ構成（[27 章](../../unity/Assets/Docs/Architecture/27-folder-structure.md) の軸 B）は、Scene のフォルダにその Scene が要る物を閉じ、共有する物を最寄りの共通の親へ上げる。同章は部分 checkout との相性を狙いに挙げている。SampleGame の実データでは、text の参照は自分のフォルダと祖先の側に閉じた。バイナリの bake の出力は、一緒に bake した別の Cell の Scene を指す（§5）。職種ごとに開く Scene の組は、SampleGame の Editor の World Workspace が code で持つ。フォルダの親子で決まる範囲は、目的に合う。無いのは、構成から取得の選択を導く定義である。bake を共有する Cell の組のように、親子で決まらない単位の扱いも、その定義が決める。
- 対象外: 自動依存解析、配布物の取得・ビルド・インポート、サーバー構築、既存作業コピーの同期・切替・掃除、複数リポジトリの合成。フォルダ構成の規約（OSM の 27 章）から選択を導く事は 2 本目へ、敵対的な入力と競合への備えは 3 本目へ送る（§2）。職種は選択の便宜であり、閲覧権限は取得元が管理する。

### 利用例と入力

チームは素材を全取得せずに使い始められるよう、ツールと小さな UTF-8 JSON を別途配布できる。以下は実装予定の例。職種名・設定名・配置はすべて設定で変えられる。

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

```powershell
pwsh tools/SourceAssets/source-assets.ps1 plan -Config art.json -Role background -Profile town
pwsh tools/SourceAssets/source-assets.ps1 checkout -Config art.json -Role background -Profile town -Destination work-town
```

SVN では `source` を `{ "vcs": "svn", "url": "file:///.../art/trunk" }` に差し替える。1 回に 1 取得元、職種と設定はそれぞれ 1 つ。複数の担当を兼ねる設定は同じグループを並べて作れる。

取得した後の更新と、編集を取得元へ返す操作は、各 VCS の通常の操作で行う（`git pull`・`git push`、`svn update`・`svn commit`）。このツールは取得の時に、通常の更新で選択が広がらない状態を作業コピーに残す。保たれる範囲は VCS で違う。Git は、パスの規則と local の設定が保つ。取得元が、選択したパスと ASCII の大小文字だけが違うパスを足した時だけは、それも入る。SVN は、選択したパスとその親が取得元で作り替えられない間だけ保たれ、更新には `svn update --ignore-externals` を使う。条件は §2 の I1 に在る。

| UC | 人が決める入力と理由 | ツールが決めるもの |
|---|---|---|
| 定義する | チームが取得元（Git はブランチも）、職種と設定の組ごとのグループ、各パスと必要な共通グループを宣言する。制作上の依存はチームが知る | 共通素材の重複を除き、指定された組から到達するものだけを選ぶ |
| 範囲を確認する | 作業者が設定ファイルと職種・設定を指定する。`plan` は任意 | 接続・書き込みなしで、対象パスと選択理由を表示する。フォルダ内の実在や件数は未確認とする |
| 取得する | 同じ入力と新しい保存先。作業者が置き場所を選ぶ。既存の作業コピーの中（例: Git 管理のプロジェクトの下）でもよい | 現在の版を 1 度だけ決め、同じ選択規則で部分作業コピーを作る。実際の版・対象・件数・保存先を返す |
| 取得した後に使う | 作業者が各 VCS の通常の操作で更新し、編集を取得元へ返す。作業の中身は作業者が決める | 取得の時に、選択の範囲（Git は sparse の規則と partial clone の設定、SVN は深さ）と、Git の更新が選択外を読まない設定を作業コピーに残す。SVN の選択の中に外部参照の定義が在れば、結果に列挙する。取得の後は何もしない |

**選択の規則。** `roles[職種][設定]` の非空のリストから `requires` を推移的にたどり、`paths` の和集合を取る。`requires` の省略は空。グループごとに空でない `paths` が必要。末尾 `/` はフォルダ配下全体、それ以外は単一ファイル。基点は Git のリポジトリ直下、SVN の場合は指定した URL の直下。パスは文字どおり扱い、ワイルドカードや除外規則はない。フォルダ自身に隣接する管理ファイルが必要なら別パスとして書く。例えば Unity なら `town/models.meta` と `town.meta` を足せる。選択フォルダの中でファイルに隣接する `.meta` はフォルダに含まれる。

`checkout` は選択した各パスの存在・種類を確認してから親フォルダに含まれる子をまとめ、同じファイルは一度だけ取得する。順序は Ordinal。名前は大文字小文字を区別する（作業コピーを置くファイルシステムが区別しない時の扱いは、§2 の I1）。設定全体の形式・参照を検証し、重複キー、未知の項目・版・職種・組・参照、循環、空指定を拒む。パスの実在確認は選択分だけ。誤指定時の既定職種や全件取得は設けない。

## 2. 意思決定と受け入れ境界

**問い**　両 VCS で、職種と設定が選んだ元アセットだけを取得でき、編集を取得元へ返せ、通常の更新で選択外へ広がらないか。

「必要」は設定に宣言した範囲を指す。素材同士の依存や付随ファイルの対応を漏れなく定義する責任はチームにある。内容が同じファイルは同じ実体を共有し得る。対象外に固有のファイル本体と LFS 実体を取らない。履歴・ツリー・名前・プロパティ、VCS の管理情報、Git が適用する属性・無視規則・LFS 設定は区別する。選択した各フォルダはファイルを 1 件以上含むこと。配下にある空ディレクトリの有無は問わない。認可された範囲でリポジトリが公開する一覧を基準にし、アクセス権で隠された項目を推測しない。

**成立条件**　例の 3 組で取得結果が変わり、同じ構成なら Git と SVN の素材集合が一致する。選択したファイルの編集を各 VCS が変更として認識し、commit して取得元へ返せる（Git は push、SVN は commit）。取得元が進んだ後の通常の更新（`git pull`、`svn update`）で、選択内の変更と追加が入る。

**不変条件と破り得る経路**　既存の通知・手動取得の境界、リポジトリの LFS 属性、下記の実 CLI を調べた。実運用サーバー、権限構成、他のクライアント版は未確認。revision 4 で、取得後の更新と、保存先の親が既存の作業コピーの場合を足した。revision 6 で、名前の比べ方（大小文字）と、設定が場所と時点で変わる場合を足した。

- I1　指定外の素材を取得しない。取得の時だけでなく、取得後の通常の更新でも守る。全 clone 後の絞り込み、Git の cone 規則が含める祖先直下の兄弟、パターンへの誤変換、LFS 一括取得、SVN の親の再帰取得・externals・ファイルからディレクトリへの変更、取得後の更新が出す diffstat（変わった全ファイルの新旧の blob を読む）で破れる。更新で守れる範囲は、選択を何が覚えているかで決まり、VCS で違う（実測は §5）。
  - **Git は、パスの規則が覚える。** 取得元でフォルダが作り替えられても、規則は同じパスに効く。パスが同じかどうかは、Git の規則の比べ方で決まる。Windows の既定（`core.ignoreCase=true`）では、規則は ASCII の大小文字を区別しない。取得元が、選択したパスと ASCII の大小文字だけが違うパスを足すと、それも選択に入る（`models/` を選んだ作業コピーに、取得元の `Models/` の中身が入った。実測）。守れるのは、取得元がそういうパスを使わない間である。ASCII でない文字の大小文字だけが違うパス（`Ärt` と `ärt`）は、規則が別のパスとして扱うので、入らない（実測）。取得の時は、規則の結果が展開予定の集合と違えば、照合（§4 の 3）が展開の前に止める。大小文字の衝突の全般を事前に見つける事は、3 本目の問いのままにする。`core.ignoreCase=false` にすれば入らないが、設定しない。手元でファイル名の大小文字だけを変えた時に、Git が別のファイルとして追加し、取得元に大小文字だけが違う 2 つのパスを作るからである（実測）。
  - **Git の更新の後の差分の表示は、ツールが設定で止める。** 差分の表示（diffstat）は、変わった全ファイルの新旧の本体を読む。有効にする設定は 3 つで、ツールが 3 つとも local に必ず書く（§4 の 3）。local の値は利用者の設定より後に読まれるので、公開先でだけ効く設定や、取得の後に足された設定でも、結果は変わらない。設定で止められない場合が 2 つ在る。手元で編集したファイルを取得元が削除か改名した時の merge と rebase は、改名の検出が、取得元で追加されたファイルの本体を読む（LFS で管理するファイルは pointer だけ）。`merge.renames=false` で止まるが、改名された先へ編集を運ぶ merge ができなくなるので設定しない。利用者がコマンドの引数で差分の表示を求めた時も読む。
  - **Git の履歴を見る操作は、更新ではない。** 取得は最新の 1 版だけを取る（`--depth=1`）ので、取得した版より前の履歴は、作業コピーに無い。取得の後の更新で入った版の履歴は見える。本体を持たない clone では、Git がその時に要る本体を取りに行く。パスを指定した `git log` と `git log -p` は、選択外を取らなかった。改名を辿る `git log --follow` は、辿るファイルが足された commit の親が作業コピーに在ると、その親の版の全ファイルの本体を取った（選択外の 10 個を全部。実測）。取得の直後は親が無いので、取らなかった。LFS で管理するファイルは、Git が持つのが pointer なので、取るのは pointer である（この対照では確かめていない）。作業コピーに残せる設定で止める方法は見つけていない（環境変数 `GIT_NO_LAZY_FETCH` は、その起動にだけ効く）。README に書く。owner は、履歴を辿る操作が遅くなる事はやむを得ないとした。
  - **SVN は、作業コピーの node が深さを覚える。** 取得元が node を作り替えると、深さは引き継がれない。守れるのは、選択したパスとその親が、取得の後に取得元で削除・置換・種類の変更をされていない間である。その間は、`svn update --ignore-externals` で選択内だけが入る。作り替えの後は、選択外が入る場合（親が同名の別のフォルダに置き換わると深さが infinity になる。選択した単一ファイルが同名のフォルダに変わると配下が入る）も、選択内が欠ける場合（削除して戻したファイルは入らない）も在る。どちらも終了 0 である。その時は取り直す。取得元が、大小文字だけが違うフォルダを足しても、SVN では入らない（別の node である。実測）。
  - **SVN の `svn:externals` は、深さで止まらない。** `--ignore-externals` は 1 回のコマンドにだけ効き、作業コピーには残せない。選択の中に定義が在れば、素の `svn update` が外部参照の先を取る。ツールは定義を結果に列挙する。取得の後に取得元が定義を足した場合は知らせられない。SVN の更新に常に `--ignore-externals` を付ければ避けられる。
  - **ツールが更新を受け持てば、どちらの前提も外せる。** SVN は、取得と同じ手順を新しい版で打ち直すと、作り替えの後でも選択どおりになった（実測）。Git は、進める先の版で取得の時と同じ照合を流せば、ASCII の大小文字だけが違うパスを、入る前に止められる（照合がそのパスを見つける事は実測した）。この `update` は、パターンの展開と一緒に 2 本目で計画する。
- I2　別の版・不足・代替ファイルを成功にしない。HEAD の移動、存在しない SVN パスのスキップ、ローカル引数の文字化け、LFS pointer のままの checkout、部分失敗でも終了コードだけなら見落とす。
- I3　既存の編集を変更せず、未完の結果を指定先に見せない。誤った相対指定、リンク、既存先への上書き、途中中断、保存先の親が既存の Git 作業コピーの中に在る時の repository の探索（一時領域が repository になる前に Git を呼ぶと、親をたどって外側を操作する）、ディスクに無い保存先の名前を外側の作業コピーが管理している場合（Git は sparse か削除の作業中、SVN は管理下のフォルダが欠けているか削除の予約中。大小文字だけが違う名前も、Windows では同じ場所である。公開した内容が、外側の追跡ファイルの変更に見える）で破れる。同じ宛先への同時取得も破り得るが、本書は対照を置かず、「ここでは答えない問い」へ送る。

| ID | 受け入れ条件 | 不合格になる例 |
|---|---|---|
| AC1 / I1 | `plan` と `checkout` が同じ選択関数を使う。例の `background/town` は `town/models/` と `shared/colors.ase`、`background/forest` は `forest/models/` と同じ色見本、`sound/town` は `town/audio/` だけ。設定不正なら VCS を呼ぶ前に失敗 | 全職種の和集合、同名設定の混入、未定義の `sound/forest` での代替、宣言順による変化 |
| AC2 / I1・I2 | Git で clone の直後の blob が 0。取得後の実ファイルは固定した commit の選択パスと一致し、LFS は実体で、サイズと SHA-256 が合う。fixture では、手元の素材 blob と LFS 実体が選択したものだけである（適用する管理ファイルは別に列挙する）。編集を検出でき、commit して push できる。取得元が、選択したパスと ASCII の大小文字だけが違うパスを使っていなければ、取得元が進んだ後の `git pull`（fast-forward と、選択内の別のファイルを手元で commit した後の merge）の後も、選択外の固有の blob と LFS 実体が無い。選択した単一ファイルが取得元で同名のフォルダに変わっても、配下が入らない。取得の時に、sparse の規則の結果が展開予定の集合と違えば、展開の前に失敗する。利用者の設定（branch の merge オプション、`rebase.stat`）が差分の表示を有効にしていても同じである。その設定が公開先でだけ効く場合と、取得の後に足された場合を含む | filter 非対応・不明で clone に進む、対象外の固有 blob がある、選択した LFS が取れないのに成功、pointer のままを成功、pull の後に選択外のファイル本体が入る、取得の時に見えなかった設定で差分の表示が出る |
| AC3 / I1・I2 | SVN で同じ数値 revision の対象と、必要な親だけを取得する。親の深さ、実ファイル、作業コピーの URL・版・状態が予定どおりで、編集を検出でき、commit できる。選択したパスとその親が取得元で作り替えられていなければ、取得元が進んだ後の `svn update --ignore-externals` の後も、選択外のファイルが無い。選択の中に外部参照の定義が無ければ、素の `svn update` でも同じである。定義が在れば、結果がそれを列挙する | 後着版、兄弟や外部参照の取得、要求パス欠落、種類の違い、文字化けで空のままを成功扱い、選択の中の外部参照の定義を結果に出さない |
| AC4 / I2・I3 | 全件確認後の新規作成だけが成功。失敗は非 0 と原因・対象を返し、既存先は編集・未追跡を含め不変。保存先の親は既存の作業コピーの中でもよい。ただし、外側の作業コピー（Git・SVN）が保存先と同じ名前を管理していれば、ディスクに無くても取得の前に拒む。名前は大小文字を区別せずに比べる。SVN が深さで除外した名前は、管理していない物として通す。外側の SVN の検査は、管理下の親のディスク上の名前が、SVN に登録された名前と一致している事を前提にする。外側の管理情報が在るのに調べられない時（そのクライアントが無い等）も、取得の前に拒む。その他の時、外側の追跡ファイルと設定は成功でも失敗でも変わらず、成功の時に外側の status に増えるのは、未追跡の保存先の 1 項目までである（外側が無視していれば 0） | 途中結果の公開、外側の作業コピーの変更、外側が管理する名前（大小文字だけが違う名前を含む）への公開、外側を調べられないまま進む、再試行での既存先の削除、成功の表示後に検査失敗 |

**分割の判断**　取得ツールを 3 本に分け、本書は 1 本目だけを作る。

| | 問い | 中身 |
|---|---|---|
| 1 本目（本書） | 上の問い | 設定の解釈、両 VCS の取得、取得後の照合、新規の保存先だけへの公開、取得後の更新と編集の戻し |
| 2 本目 | OSM のフォルダ構成に載せたプロジェクトで、職種と場所を選ぶと、取得する物が決まるか | 何を取るかの定義。27 章の軸 B から選択を導き、1 本目の取得へ渡す。選択の形（パターン、直下だけ）と、ツールが更新を受け持つ `update` を、ここで決める。1 本目のマージの次に着手し、その時に HANDOFF を切る（順序は owner が 2026-12-29 に承認） |
| 3 本目 | 敵対的な入力と競合の下で、不変条件が保たれるか | 下の「ここでは答えない問い」の堅牢化の項目。実運用の取得元で 1 本目を使った後に、起きた物だけを計画する |

- **VCS ごとには分けない。** 成立条件の「Git と SVN の素材集合が一致」は両方が揃って初めて判定でき、設定の解釈と保存先も同じ例を両方に通して確かめる。両 VCS の取得の仕組みは、§5 の試行と計画レビューの実測で動いている。
- **1 本目でも I1〜I3 は落とさない。** 環境が黙って別物を返す経路は、手順の中の 3 つの検査が拾う。filter 非対応は、§4 の 3 の広告の確認と、clone の直後の blob 0 の確認。存在しない SVN パスと、引数が化けて空のままの終了 0 は、§4 の 5 のファイル集合の照合（不足になる）。LFS が pointer のままは、§4 の 5 の pointer との照合。I3 は「未作成の保存先だけ」と repository の探索の上限で守る。3 本目へ送るのは、原因を名指しする事前の検査と、ツール自身の誤りを実行時に検出する自己監査である。
- **目的は 1 本目だけでは満たさない。** 1 本目の設定は、パスを文字どおり列挙する。§1 の例のような平らな配置なら数行で書ける。OSM のフォルダ構成では、職種別のフォルダが場所ごとに在るので、手で書く設定は場所の数だけ行が要り、場所が増えるたびに古くなる。目的の達成は 2 本目までで判定し、1 本目の GO は「取得の仕組みが成り立つ」までを意味する。
- 配布 Content の pin 更新・hook・batch は [Editor program §5 の S5-e](EDITOR_WORKFLOW_PROGRAM.md#5-スライス列) に残す。取得成功でそれらを起動せず、S5-d2 の移設に依存しない。最新 develop と open PR を照合し、#383・#276 が触る上位の Play 計画への変更を取り下げた。§3 の実装予定パスに重複は無い。B の着手時に再確認する。

**ここでは答えない問い**　どれも、マージの時に `tools/SourceAssets/README.md` の「後続」へ harvest する。program からは [Editor program §7 の D-2 の段落](EDITOR_WORKFLOW_PROGRAM.md#7-owner-の判断) が指す。

- **何を取るかの定義（2 本目）。** 計画レビューで確かめた入力は次のとおり。
  - **フォルダの親子で決まる範囲は、目的に合う。** SampleGame の Spring の Cell 1 個（4_2）の Scene 6 個と、季節の Scene 2 個で、text の参照を GUID で辿った（§5）。参照先は、自分のフォルダ、祖先の直下のファイル（`Spring/Spring_Representative.lighting`）、祖先の下の別のフォルダ（`Seasons/Materials/`、`Spring/Spring_Lighting/`）、code に閉じた。兄弟の Cell と、祖先の外の素材は、text では参照しなかった。サンプルなので量は小さく（Scene 1 個で 0.1 MB 以下）、確かめたのは形である。
  - **親子で決まらない単位が在る。** 参照先のバイナリ `LightingData.asset`（bake の出力）は、一緒に bake した Scene の GUID を持つ。4_2 と 5_2 の Cell・Environment・Lighting が見つかった（54 個の Cell のうち 2 個。[既存の調査](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/7fd2012b1faf591d4f2ae08b8125248f23769117/docs/handoff/BAKE_PIPELINE_A0.md#L99-L124) は、季節の Lighting を合わせた 7 つの Scene が同じ出力を共有すると記録している）。5_2 を取らずに 4_2 の作業が成り立つかは、まだ言えない。2 本目の Phase A で確かめる。Lighting の作業の単位は「一緒に bake する Cell の組」で、フォルダの親子からは決まらない。定義がこれを持つ必要が在る。
  - **定義の元は既に在る。** 職種 × 季節 × 座標から開く Scene の組は、SampleGame の Editor の World Workspace が code で持つ（例: VFX は、Environment と季節の Lighting を参照用に開く）。Framework は職種を知らない。取得の選択は、開く Scene の組と同じ定義から導くのが筋である。ただし定義が Editor の code に在ると、取得の前（プロジェクトが手元に無い時）に読めない。定義を data に出すかを 2 本目で決める。
  - **1 本目の規則との距離。** 職種別の Scene は、Cell ごとのフォルダの下に在る（例: `Seasons/Spring/Cells/Spring_Cell_4_2/Spring_VFX_4_2/`。Spring の Cell は 54 個）。本書の規則はパスを文字どおり列挙するので、場所の数だけ行が要る。共有する物は祖先の直下に在る。本書の規則は「フォルダ配下の全部」か「ファイル 1 個」で、直下だけを選べない。ファイルを 1 個ずつ渡すと、取得の後に足された共有のファイルは更新で入らない。
  - **直下だけを選ぶ形は、両 VCS に在る（実測）。** Git の sparse の規則（`/dir/*` と `!/dir/*/`）と SVN の深さ `files` は、フォルダの直下のファイルだけを選べ、取得後の更新でも保たれる。本書の選択の形に足すかは、2 本目の Phase A で決める。設定に `version` が在るので、形の追加は既存の設定を壊さない。
  - **パターンを選択の形に足せば、場所ごとの列挙は要らない**（owner の指摘。Git は実測）。Git の sparse の規則は glob なので、`/…/Cells/*/VFX_*/` の 1 行で全 Cell の VFX を選べ、取得後に足された Cell も `git pull` で入った。文字の範囲（`Cell_[3-4]_[1-2]`）で、座標の範囲も選べた。SVN にはパターンが無いので、ツールが固定した版の一覧で展開して渡す事になる。その場合、取得後に足された Cell は `svn update` で入らず、取り直しになる。owner は、SVN ではそこを諦める案も示した（全部を取るより、それでもずっと良い）。諦めずに済む手順は在る（次の項目）。revision 3 がワイルドカードを置かなかった理由は、パターンへの誤変換（I1）である。固定した版の一覧での展開と、§4 の 5 の照合を通せば、今の検査で確かめられる。パターンで足りるなら、2 本目は選択の形を足すだけに近づく。それでも残るのは、下の `.meta` の扱いと、World Workspace の定義との二重持ちである。
  - **SVN は、ツールが更新を受け持てば、Git と同じ範囲を守れる（実測）。** 取得と同じ手順を、新しい版で打ち直す。親を `svn update --depth empty` で先に進め、次に選択を `--set-depth infinity` で進める。親が同名の別のフォルダに置き換わり、選択したファイルが削除して戻された後でも、結果は選択どおりで、全 node が同じ版になり、深さも元のままだった。選択外は転送されなかった。作り替えが無い普通の更新では、変わったファイルだけが転送された。手元に編集が在る時は、素の更新と同じ tree conflict になり、編集は残った。パターンの展開をこの手順の前に置けば、取得後に足された Cell も入る。これを `update` として 2 本目で計画する。1 本目に入れない理由は、パターンが無い 1 本目では、効くのが取得元の作り替えと外部参照の時だけだからである。Git でも、`update` が進める先の版で取得の時と同じ照合を流せば、ASCII の大小文字だけが違うパスを、入る前に止められる（I1）。
  - **2 本目で先に確かめる事（外部計画レビューの提案）。** チームが少ない設定で必要な素材を定義でき、作業者がその選択だけで仕事を始められるか。例えば、bake の出力を共有する 2 つの Cell で、片方の担当が、もう片方の全素材を取らずに作業できるか。場所が増えた時に、チームが設定を何か所直すか。パターンと `update` の費用と効果は、この実例で判断する。Unity や SampleGame の事情は実例として使い、取得ツールの前提には持ち込まない。
  - **Unity の `.meta` は未確認。** 直下のファイルを取ると、選んでいない兄弟のフォルダの `.meta` も付く。相手の無い `.meta` を Editor がどう扱うかは実測していない。2 本目の Phase A で、実 Editor で確かめる。
  - **SampleGame のフォルダ構成は変えてよい**（owner、2026-12-29）。今の構成で参照は閉じていて、変える必要は見つかっていない。候補は 1 つ在る。祖先の下に「下の全部が共有する物」（`Seasons/Materials/`）と「別の職種の Scene のフォルダ」（`Spring/Spring_Lighting/`、`Spring/Spring_AtmosphereVFX/`）が同じ階層に並び、置き場所では見分けられない。Cell の Scene は、後者の中の `LightingData.asset` を参照している。名前で見分ける規則を定義に書くか、共有する物の置き場を決めるかを、2 本目で比べる。
- **堅牢化（3 本目）。** 選択内のリンク・`svn:special`・submodule を拒むか、親の reparse point、Windows で表せない名前と大小文字の衝突の事前の検出、文字コードを戻せない引数の事前の検出、同じ宛先への同時取得、取得元と保存先の重なり、取得元が広告を守らない場合、余分な LFS 実体の実行時の検出、テストを CI に載せる事。更新で守れない場合（I1）も、ここの入力にする。
- **既存コピーの設定の切替と同期。** 今回は、再取得も別の新規保存先を使う。手元の編集の破棄・マージを自動判定しないためである。
- **実運用の取得元。** 初回の認証と、HTTPS・LFS・SVN の実サーバーでの疎通。

**owner の判断**

| | 決める事 | この版の扱い | 理由 | 採らない時 |
|---|---|---|---|---|
| 1 | 取得後の通常の更新でも選択外を取らない事を、保証に入れるか | 入れた。Git は、パスの規則と local の設定で守る（取得元が、選択したパスと ASCII の大小文字だけが違うパスを使わない間）。SVN は、選択したパスとその親が取得元で作り替えられない間だけ守る（I1、AC2・AC3）。owner は 2026-12-29 に反映を指示し、SVN については「諦めるのも一つの手で、全部を取るより、それでもずっと良い」と述べた | 作業コピーは取得の後に何日も使う。SVN の深さは node に付くので、作り替えの後は、作業コピーの状態だけでは守れない。Git の規則は、Windows では ASCII の大小文字を区別せずにパスを比べる。どちらも、守るには、ツールが更新を受け持つ `update` が要る。手順は実測で在り、パターンの展開と一緒に 2 本目で計画する | `update` を 1 本目に入れる。AC3 は「作り替えの後でも、`update` の結果が選択どおり」に変わり、verb が 1 つと、その対照が増える |
| 2 | 保存先を既存の作業コピーの下に置く使い方を通すか | 通した（AC4）。外側の作業コピーが管理している名前は、取得の前に拒む。外側を読むには、その VCS のクライアントが要る（例: Git 管理のプロジェクトの下へ SVN から取る人は、`git` も要る）。無ければ取得の前に止まる | revision 2 で owner が示した「プロジェクトの中でそのまま編集・ビルドに使う」に要る。外側には未追跡のフォルダ 1 個が増えるだけである | 親が作業コピーの中なら、取得の前に拒む。repository の探索の上限は、拒む場合も入れる |
| 3 | 何を取るかの定義（2 本目）を、いつ作るか | 1 本目（本書）の後に作る。owner が 2026-12-29 に承認した | 取得の仕組みはどの案でも下の層として要り、Unity を使わずに検証できる。定義は、職種ごとに開く Scene の組と `.meta` の規則を扱うので、設計の問いが別である | 2 本目を先に計画するなら、本書の凍結を止める |

- 判定と停止: AC1〜4 の全証拠が揃い、常時契約違反と反証が無ければ GO で終了。未達は NO-GO。実環境で成立しない場合も全件取得に切り替えない。
- A3 後の例外承認・決定記録: なし。未決事項: なし。

## 3. 責務マップ

`tools/SourceAssets/` にまとめ、CLI と設定だけを公開する。PowerShell 7 と .NET の標準機能を使い、実行には選んだ側のクライアントを要する（LFS 利用時は Git LFS も必要）。保存先が、もう一方の VCS の作業コピーの中に在る時は、外側を読むために、そのクライアントも要る。各行は新規、寿命は 1 呼び出し。別々に変更・検査できる単位で分ける。

| ファイル | 責務・依存と検査 | 現在 → 見込み行数 |
|---|---|---|
| `source-assets.ps1` | 引数、共通選択から取得・公開までの順序、結果と終了コード。CLI の成否を検査 | 0 → 80 |
| `Selection.psm1` | JSON の検証、パスの形の検査、選択理由付きのパス集合。VCS・ディスクを使わず文字列で単体検査 | 0 → 150 |
| `Workspace.psm1` | 保存先の検査（外側の作業コピーが管理する名前の拒否を含む）、今回だけの一時領域、実ファイル集合の照合と新規公開、失敗時の回収。ローカルの既存先・失敗・再試行を検査 | 0 → 130 |
| `GitCheckout.psm1`、`SvnCheckout.psm1` | 各 CLI での版確定、一覧からの対象確認、部分取得、取得後の検査（Git は LFS の実体と clean、SVN は版・URL・深さ・clean と、外部参照の定義の列挙）、取得後に残す設定。Git の起動は 1 つの関数を通す。一時領域だけを受け取り、選択の意味を変えない。別々の実リポジトリで検査 | 0 → 220 / 150 |
| `tests/Selection.Tests.ps1`、`tests/Workspace.Tests.ps1`、`tests/Git.Tests.ps1`、`tests/Svn.Tests.ps1` | 選択、保存先、Git、SVN の各条件と失敗対照。テストが作成した一時領域だけを所有 | 0 → 150 / 120 / 320 / 240 |
| `README.md` | 設定例、配り方、必要なクライアントと入手元、初回の認証、取得後の更新と編集の戻し（更新で守れる範囲、ツールが local に書く Git の設定、`git lfs pull` を使わない事、取得した版より前の履歴が作業コピーに無い事、履歴で改名を辿る操作が選択外の本体を取る事を含む）、診断、再取得手順、後続。例を両 VCS で実行する | 0 → 100 |

行数は、既存の同種（`tools/s43b-lan-server.ps1` は 617 行でテストが 455 行、`tools/Artifacts/tests/ArtifactTransfer.Tests.ps1` は 370 行）に合わせて、revision 3 から上方へ直した見積もりである。500 行を超えるファイルは無い。テストの対照は、取得元と環境を run の前に作るだけで成立させる。ツールの段の途中へ割り込む口を、製品のコードに足さない。

## 4. 実装計画

1. **入力を検証する。** `System.Text.Json` でキーの重複も検査し、一度読んだ設定から選択する。信頼する取得元とクライアントを使う。URL は資格情報を含まない `file:///` または HTTPS。実証は同じ PC の別フォルダの `file:///`。Git は通常のブランチだけを許す。シェルへ文字列を渡さず、非対話で起動する。単一パスでも文字列の配列として扱い、`ProcessStartInfo.ArgumentList` へ 1 引数ずつ入れる。取得元の認証は既存クライアントに委ねる。ログに秘密や生の通信記録を残さない。
2. **保存先を分ける。** Windows のローカルディスクを対象とする。選択パスは `/` 区切りで、絶対指定、空要素、`.`、`..`、管理領域（`.git`、`.svn`）を拒否する。保存先は、存在する親の下の未作成の 1 ディレクトリ。親は既存の作業コピーの中でもよい。同じ親に、名前が `.` で始まる一意の作業領域を確保し、各コマンドの作業ディレクトリを明示する（`.` で始まるフォルダを import しない Editor が在る。例: Unity）。
   - Git の起動は `GitCheckout.psm1` の 1 つの関数を通す。その関数が、子 process の Git に、repository を探す範囲の上限（`GIT_CEILING_DIRECTORIES` に保存先の親）を必ず渡す。`GIT_DIR`・`GIT_WORK_TREE`・`GIT_INDEX_FILE` など、repository の場所を指す環境変数は引き継がない。それ以外の環境変数と利用者の設定は、既存クライアントのまま使う。
   - 保存先の親から上へたどり、Git か SVN の管理情報（`.git`、`.svn`）が在れば、その作業コピーが保存先と同じ名前を管理していないかを、取得の前に調べる。名前は、Windows のファイルシステムに合わせて、大小文字を区別せずに比べる（.NET の `OrdinalIgnoreCase`）。
     - Git は、外側の index の全パスを `git ls-files -z` で読み、保存先と同じパスか、その配下のパスが在れば拒む。外側が sparse の時と、削除の作業中の時は、ディスクに無くても index に在る。pathspec の `icase` は使わない。ASCII の大小文字しか畳まず、ほかの文字の大小文字の違いを見落とした（実測）。
     - SVN は、`svn info --xml --depth immediates <保存先の親>` で親の直下の名前を読み、保存先と同じ名前が在れば拒む。管理下のフォルダが欠けている時と、削除の予約中の時は、ディスクに無くてもここに出る。深さで除外した名前（`depth` が `exclude`）だけは通す。公開しても、外側の status に未管理の項目が増えるだけだからである（実測）。親が管理下に無い時（`W155010`）も通す。この調べ方は、管理下の親のディスク上の名前が、SVN に登録された名前と一致している事を前提にする。親の名前の大小文字を SVN を通さずに変えた作業コピーでは、親が未管理に見える。その時は、公開の前から、外側の status が親を欠落として示している（実測）。祖先を 1 段ずつ照合する手順は足さない。
     - 管理情報が在るのに調べられない時（そのクライアントが無い、読み取りが失敗する）は、取得の前に止め、クライアントの導入か、作業コピーの外の保存先を案内する。
     - この読み取りだけは、探索の上限を付けずに外側を読む。書き込みはしない。
   - 選択内のリンク、`svn:special`、submodule は辿らない（Git は submodule を再帰せず、SVN は `--ignore-externals`）。5 の照合と失敗時の回収も、リンクを辿らない。
3. **Git。** [partial clone](https://git-scm.com/docs/git-clone) で転送を絞り、[sparse checkout](https://git-scm.com/docs/git-sparse-checkout) で展開を絞る。
   - `git -c protocol.version=2 ls-remote --exit-code` で対象 `refs/heads/<branch>` の存在と [fetch の filter 広告](https://git-scm.com/docs/gitprotocol-v2) を確認する。能力の確認は子プロセスだけの `GIT_TRACE_PACKET=1` の受信行をメモリで判定。不明・非対応なら clone 前に終了。
   - `clone --no-local --no-checkout --single-branch --branch <branch> --depth=1 --no-tags --filter=blob:none`。ローカルも URL 経由。clone が取った commit を版として固定し、以後は全部をこの clone から導く。clone の直後に `--no-lazy-fetch cat-file --batch-all-objects --batch-check` でローカルの blob が 0 である事を確かめ、0 でなければ展開前に止める（filter が無視された）。対応が途中で変わる、または広告を守らないサーバーが既に送ったバイトを取り消す保証はない。全量への再試行は禁止。
   - `ls-tree -rz -t` で、固定した commit の種類とパスを読む。選択した各パスの存在と種類を確かめ、展開予定のファイル集合を導く。`[` 等の特殊文字をエスケープした先頭 `/` の規則に変換し、`sparse-checkout set --no-cone --stdin` に渡す。単一ファイルの選択には、同名のフォルダを外す規則（`!/<path>/`）を続けて書く。取得後にそのファイルがフォルダへ変わっても、配下を展開しないためである。`sparse-checkout check-rules -z` には固定ツリーの全ファイル名を NUL 区切りで渡す。結果が展開予定の集合と一致した場合だけ、ローカルの対象ブランチを checkout する。最初から `--sparse` でルート直下を広く取らない。
   - LFS は checkout の [smudge](https://github.com/git-lfs/git-lfs/blob/main/docs/man/git-lfs-smudge.adoc) に任せ、一括取得（`git lfs pull`・`git lfs fetch`）を呼ばない。
   - 取得の後に、作業コピーの local config へ、差分の表示を有効にする 3 つの設定を必ず書く。`merge.stat=false`、`rebase.stat=false`、取得した branch の merge オプション（`branch.<branch>.mergeOptions`）である。merge オプションの値は、その時に効いている値の末尾に `--no-stat` を足した物にし、効いている値が無ければ `--no-stat` だけにする。効いているかどうかで書き分けない。一時領域で読んだ値は、公開先でだけ効く設定（`includeIf` の `gitdir`）と、取得の後に足される設定を含まないからである。local の値は利用者の設定より後に読まれるので、どちらの場合も差分の表示は出ない（実測）。その代わり、公開先でだけ効く設定と、取得の後に足した設定が与える、この branch の merge オプションは、この作業コピーでは効かなくなる。公開の後に読み直して書き足す形は採らない。公開（5 の Move）の後に失敗し得る書き込みが増えるからである。README に、local に書いた値と、変える時は `--no-stat` を残す事を書く。`merge.renames` と `core.ignoreCase` は変えない（I1）。
4. **SVN。** [深さを指定した checkout](https://svnbook.red-bean.com/en/1.8/svn.advanced.sparsedirs.html) を使う。`svn info --xml -r HEAD URL@HEAD` の `entry.revision` を N とし、以降の URL は `@N`、操作は `-r N` に固定。`svn info --xml` の `kind` と `svn list --xml -R` で、選択した各パスの存在と種類を確かめ、展開予定のファイル集合を導く。URL は各要素を UTF-8 で符号化。`@` を含むローカル名は末尾に `@` を付ける。
   - `svn checkout --depth empty --ignore-externals -r N URL@N WC` の後、WC 内で選択したパスだけを `svn update --parents --set-depth infinity --ignore-externals -r N -- <paths>` に渡す。中間の親は empty。`svn update` は、存在しないパスも化けた引数も `Skipped` として終了 0 で返すので、成否は 5 の照合で決める。
   - 取得の後に、作業コピーの中の `svn:externals` の定義を `svn propget svn:externals -R` で読む（通信しない）。在れば結果に列挙し、更新に `svn update --ignore-externals` を使うよう示す。
5. **照合と公開。** 固定版から導いたファイル集合と、管理領域を除く実ファイル集合を、隠しファイルも含めて照合する。不足も余分も失敗にする。Git は、選択したファイルのうち LFS の pointer を持つ物について、取得済みの blob から pointer の oid・size を読み、実ファイルの SHA-256 とサイズと比べる。pointer のままと不一致は失敗。作業コピーが clean である事（`git status`、`svn status --ignore-externals`）を確かめる。SVN は `svn info --xml -R` で、全 node の URL・版 N・深さを確かめる。最終変更版 `commit.revision` とは区別する。全件合致したら同じボリュームで `Directory.Move` により未作成の宛先へ一度で公開する。Move 成功が確定点で、その後にだけ CLI が選択理由・版・件数・保存先と成功を返す（終了 0）。不成立なら不足・余分・衝突があったパスと再試行の方法を示す。失敗時は自分の一時領域だけを回収し、残った場合は場所を示す。中断で残った別の領域には触れない。既存先への `force`、自動 stash、hook 登録、配布通知は行わない（LFS の hook は git-lfs が自分で入れる）。

実装の範囲は §3 の外部ツールだけとする。既存の Framework、ゲーム、asmdef、配布・選択経路、Harness、CI の workflow は変更しない。全件取得、既存領域の書き換え、新たな依存や上記の保証変更が必要になったら Phase A に戻す。

## 5. テストとレビュー計画

**経路の試行（2026-12-29、実装前）。** Windows の使い捨てリポジトリで次を確認した。完成した CLI の合否は B・C で別に取る。

- Git 2.56.1.windows.2、Git LFS 3.8.1。filter 対応時は clone と規則設定まで blob 0。展開後 17 個中 6 個（属性 2 個を含む）、LFS は 2 個中 1 個。非対応時は広告に filter が無く、直接 clone すると警告だけで全 17 個を取得した。別の 27 個の対照では空白・日本語・角括弧のパスを選び、展開 6 個に加え、祖先の `.gitignore` 3 個と `.lfsconfig` がローカルに入った。
- Subversion 1.15.0。別フォルダのリポジトリの HEAD が r2 に進んでも指定した 2 フォルダと単一ファイル等を r1 で取得。全 13 entry が r1 で、兄弟と外部参照は無く、編集は modified。不存在の update は終了 0。ファイルが次の版で同名ディレクトリに変わると単純な更新では配下も入った。CP1252 の実行環境では日本語を含むローカル引数が化けた。URL の符号化と、英数字の選択フォルダ内の日本語ファイルの取得は成功。
- §1 の JSON から 3 組を引き、同じ 7 ファイルから Git と SVN の計 6 回とも選択パスと内容が期待に一致した。初回は PowerShell の単一文字列の展開で `town/audio` が 1 文字ずつ別引数になり、SVN は空のまま終了 0。配列に直し、全 6 回を新規保存先で再確認した。Git では LFS 展開を止めても clean だったため、status と別に実体照合を求める。

**計画レビューでの実測（2026-12-29、実装前）。** 起草に関わっていない session が、§4 の Git・SVN のコマンドを使い捨てのリポジトリで流した。版は上と同じで、記録は [PR #384 のコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8187425910) に在る。

- 取得は上の試行と同じ結果だった。Git は clone の直後が blob 0、展開後は選択の 3 ファイルと、LFS 実体が 3 個中 1 個。SVN は選択の 3 ファイル。
- 取得した作業コピーから、Git は commit と push（LFS の実体を含む）、SVN は commit が通った。
- 取得元を進めた後の素の `git pull` は、選択外の LFS でないファイルの新旧 2 版（200,000 と 210,000 byte）を転送した。`merge.stat=false` では選択内だけだった。`svn update` は、選択内の変更と追加だけを入れた。
- 既存の Git 作業コピーの中の、repository になっていないフォルダで `git sparse-checkout set` を呼ぶと、外側の追跡ファイルが作業ツリーから消えた。`GIT_CEILING_DIRECTORIES` を付けると止まった。
- filter の広告の行は、`file://` と HTTPS（GitHub の公開リポジトリ）で同じ形だった。
- Git Bash からは `file:///C:/…` の URL が Git に通らなかった。PowerShell からは通る。テストは PowerShell から起動する。

**修正差分の確認での実測（2026-12-29、実装前）。** 2 巡目の指摘（§5.1）を、同じ版のクライアントと使い捨てのリポジトリで確かめた。

- 選択フォルダに `svn:externals` を付けた取得元。`--ignore-externals` を付けて取得した作業コピーに素の `svn update` を打つと、取得元が進んでいなくても、外部参照の先のファイルが入った。`svn update --ignore-externals` では入らなかった。定義は、取得した作業コピーの `svn propget svn:externals -R` で読めた。
- 選択した単一ファイルを、取得元で同名のフォルダに変えた。SVN は更新で配下の 2 ファイルが入り、深さは infinity になった。Git は、規則が `/shared/colors.ase` だけだと配下の 2 ファイルが展開され、`!/shared/colors.ase/` を続けた規則では展開されなかった（blob も取らなかった）。
- Git で、手元と取得元が分岐した後の pull。選択内の別のファイルを双方が編集し、取得元が選択外を変更・追加・削除した場合は、merge でも rebase でも、local の blob は選択内だけだった。手元で編集したファイルを取得元が削除し、選択外にファイルを足した場合は、merge が選択外の追加ファイル 2 個の本体を取った。`merge.renames=false` では取らなかった。この場合の rebase は確かめていない。
- 分岐した時の素の `git pull` は、この PC では merge になった（system の設定に `pull.rebase=false` が在る）。system と global の設定を外すと `fatal: Need to specify how to reconcile divergent branches` で止まった。テストは `git pull --no-rebase` と明示する。
- 保存先の外側。外側が SVN の作業コピーの時、その中の作業コピーでないフォルダで `svn update --set-depth` を呼ぶと `Skipped`（終了 0）で、外側の status と深さは変わらなかった。外側が Git・SVN の作業コピーの中へ SVN で取得すると、外側の status には未追跡の項目が見えるだけだった。

**revision 4 への計画レビューの再現（2026-12-29、実装前）。** [コメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8188656661) の 5 件を、同じ版のクライアントと使い捨てのリポジトリで確かめた。

- SVN の親の置き換え。r1 で `town/models/` と `shared/colors.ase` を取得した（`town` は深さ empty）。r2 で取得元の `town` を別名へ移し、別のフォルダを同名の `town` にして、`shared/colors.ase` を削除した。更新の後、`town` の深さは infinity になり、`shared/colors.ase` は消えた。r3 で `town/models/v2` と選択外の `town/additional.dat` を足し、`shared/colors.ase` を戻した。`svn update --ignore-externals` は終了 0 で、選択外の `town/additional.dat` を取り、`shared/colors.ase` は戻らなかった。
- 同じ取得元で、取得と同じ手順を r3 で打ち直した。親（`.`、`town`、`shared`）を `svn update --depth empty` で進め、次に選択を `--parents --set-depth infinity` で進めると、結果は r3 の選択どおり（`shared/colors.ase`、`town/models/a`、`town/models/v2`）で、全 node が r3、深さは取得の時と同じ、status は clean だった。選択外は転送されなかった。続けて、作り替えの無い r4 へ同じ手順で進めると、変わった 1 ファイルだけが転送された。手元に編集が在る時は、素の更新と同じ tree conflict になり、編集したファイルは残った。親を `--set-depth empty` で進める形は、毎回選択を消して取り直すので使わない。
- 外側の Git の index。外側が `Assets/Art/models/a.txt` を追跡し、sparse でディスクに無い時、そこへ別の repository を公開すると、外側の status は ` M Assets/Art/models/a.txt` になった。取得の前の `git ls-files --stage -- ':(literal)Assets/Art'` は、この場合に項目を返し、未追跡の場所では空だった。外側が保存先を無視している時、公開の後の外側の status は 0 件だった。外側が SVN で、保存先のパスを深さで除外している時は、公開の後の外側の status は未管理の 1 項目だけで、後で外側の親を広げても `Skipped`（obstructing working copy）で、中身は変わらなかった。
- Git の利用者の設定。global に `branch.main.mergeOptions=--stat` が在ると、local が `merge.stat=false` でも、fast-forward の素の `git pull` が、選択外のファイルの新旧 2 版を取った。local に `--stat --no-stat` と書くと取らなかった。global に `pull.rebase=true` と `rebase.stat=true` が在ると、分岐後の素の `git pull` が同じく取り、local の `rebase.stat=false` で止まった。
- `GIT_TRACE2_EVENT` を渡して clone を起動すると、記録に `cmd_name` が `clone` の行が 1 つ残った。

**revision 5 への計画レビューの再現（2026-12-30、実装前）。** [コメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8196951471) の 3 件を、同じ版のクライアントと使い捨てのリポジトリで確かめた。

- 大小文字だけが違うフォルダ。`/models/` だけを選んだ作業コピー（`core.ignoreCase=true`）で、取得元が `models` を `previous` へ移し、同じ commit で `Models/unrelated.txt` を足した。素の `git pull` は fast-forward で終了 0、status は clean で、`Models/unrelated.txt` の本体を取り、展開した。`models` を残したまま `Models/x.txt` を足した取得元でも、本体を取り、`models/x.txt` として展開した。`core.ignoreCase=false` にした作業コピーでは、どちらも取らなかった。取得の時の照合（`sparse-checkout check-rules`）は、`core.ignoreCase=true` では `Models/x.txt` を規則に合うと答えた。同じ版に両方が在れば、展開予定の集合と一致せず、展開の前に止まる。SVN は、`models` を選んだ作業コピーで、取得元が `Models/x.txt` を足した後の `svn update --ignore-externals` で、何も入らなかった。
- `core.ignoreCase=false` の副作用。false にした作業コピーで、取得元が大小文字だけを変える改名（`a.txt` を `A.txt`）をした後の pull は通った。手元でファイル名の大小文字だけを変える（`A.txt` を `a.TXT`）と、status は未追跡の `a.TXT` を示し、`git add -A` の後の index に `models/A.txt` と `models/a.TXT` の両方が入った。true の作業コピーでは、status も index も変わらなかった。
- 公開先でだけ効く設定。利用者の設定に `includeIf "gitdir/i:project/Art/"` を置き、その先で `branch.main.mergeOptions=--no-ff --stat` を与えた。一時領域 `project/.pre` では値が無く、`project/Art` へ移した後に効いた。revision 5 の手順（効いていれば書く）では、素の `git pull` が差分の表示を出し、選択外の `other/b.txt` の新旧 2 版を取った。local に必ず `--no-stat` を書く手順では、取らなかった。この時は `--no-ff` も効かず、merge commit を作らずに fast-forward した。取得の後に利用者が global へ同じ値を足した場合も、2 つの手順の結果は同じだった。local が `--no-ff --no-stat` の時は、merge commit を作り、選択外は取らなかった。
- 設定名の範囲。Git 2.56.1 の `git help --config` が挙げる `merge.`・`rebase.`・`pull.`・`branch.` の設定名のうち、差分の表示を切り替えるのは `merge.stat`、`rebase.stat`、`branch.<name>.mergeOptions` だった。
- 外側の Git と大小文字。外側の index が `Assets/Art/models/a.txt` と `Assets/Ärt2/b.txt` を追跡し、sparse でディスクに無い時、`Assets/art` へ公開すると ` M Assets/Art/models/a.txt`、`Assets/ärt2` へ公開すると ` M Assets/Ärt2/b.txt` になった。`:(literal)Assets/art` は 0 件、`:(top,icase,literal)Assets/art` は 1 件、`:(top,icase,literal)Assets/ärt2` は 0 件だった。`git ls-files -z` の全パスを `OrdinalIgnoreCase` で比べると、3 つとも見つかった。未追跡の名前と、名前の前半だけが同じパス（`Assets/Ar`）は見つからなかった。この repository の index（8,826 パス、0.8 MB）は、2 回読んで 0.3 秒だった。
- 外側の SVN。管理下の `Assets/Art` を作業コピーの外へ移すと、status は `!` になり、`svn info` は通常の node として答えた。そこへ公開すると `M Assets\Art\models\a.txt` と `? Assets\Art\.git` になった。`Assets/art` へ公開しても同じ `M` が出た。この時の `svn info Assets/art` は、見つからない（`W155010`）と答えた。削除の予約中（`svn rm`）の場所へ公開すると、公開した内容は削除の予約の中に入った（`D Assets\Del` と `? Assets\Del\.git`）。深さで除外した場所と、未管理の場所は、未管理の 1 項目が増えるだけだった。`svn info --depth immediates Assets` は、欠けている名前、削除の予約中の名前、除外した名前（`Depth: exclude`）を全部挙げた。
- 改名を辿る履歴。選択内に 2 個、選択外に変わっていないファイルが 10 個の取得元で、`/art/` を選んだ。取得の直後の local の blob は 2 個だった。`git log -- art/new.psd` と `git log -p -- art/new.psd` の後も 2 個だった。`git log --follow -- art/new.psd` の後は 12 個で、取得元の全 blob が入った。この対照の clone は `--depth=1` を付けていない。計画と同じ引数での結果は、下の「凍結の前の確認」に在る。

**凍結の前の確認（2026-12-30、実装前）。** revision 5・6 の Git の対照は、clone に `--depth=1` を付けていなかった。clone の形に依る物を、§4 の 3 と同じ引数（`--no-local --no-checkout --single-branch --depth=1 --no-tags --filter=blob:none`）と、取得の後に書く 3 つの設定で取り直した。[revision 6 への計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8197714323) の 2 点も、同じ環境で確かめた。

- 変わらなかった物。`/models/` を選んだ作業コピーで、取得元が `models` を移して `Models/unrelated.txt` を足した後の素の `git pull` は、その本体を取り、展開した。公開先でだけ効く `--no-ff --stat` は、local の `--no-stat` が後に読まれ、選択外を取らなかった。取得の時に効いていた `--no-ff` は local に `--no-ff --no-stat` として残り、pull は merge commit を作って、選択外を取らなかった。選択内の別のファイルを手元で commit した後の `git pull --no-rebase` は通り、local の blob は選択内だけだった。
- 変わった物（履歴）。取得の直後に見える commit は 1 個で、`git log --follow` は本体を取らなかった（blob は 2 個のまま）。取得元が 1 版進み、pull した後は、見える commit が 2 個になった。新しい版で足されたファイルを `git log` で見ても blob は増えず、`git log --follow` で辿ると、3 個から 13 個になり、取得元の全 blob が入った。
- ASCII でない文字の大小文字。`/Ärt/` を選んだ作業コピーで、取得元が `ärt/b.txt` を足した後の素の `git pull` は、その本体を取らず、展開もしなかった。`sparse-checkout check-rules` は `Ärt/a.txt` だけを規則に合うと答えた。
- 外側の SVN の親の名前。管理下の `Assets/Art` を作業コピーの外へ移し、親を SVN を通さずに `Assets` から `assets` へ変えた。外側の status は、公開の前から `! Assets` と `? assets` を示した。`svn info --depth immediates assets` は `W155010` で、未管理の親と同じ答えだった。`assets/Art` へ公開すると、`M Assets\Art\models\a.txt` と `? Assets\Art\.git` になった。

**何を取るかの定義の入力（2026-12-29、checkout `7fd2012b`）。** `unity/Assets` の `.meta` 4,615 個から GUID とパスの対応を作り、Scene から text の asset を推移的に辿った。対象は `Seasons/Spring/Cells/Spring_Cell_4_2` の Scene 6 個（Whitebox の variant を含む）と、季節の Scene 2 個（`Spring_Lighting`、`Spring_AtmosphereVFX`）。参照先は、どの Scene も自分を含めて 4 個以下だった。自分のフォルダの外は、`Seasons/Spring/Spring_Representative.lighting`、`Seasons/Materials/DemoCellLit.mat`、`Seasons/Spring/Spring_Lighting/Spring_Lighting/LightingData.asset`、`.cs` だけである。package と組み込みの GUID は辿っていない。この走査が読むのは、text の `guid:` だけである。バイナリの `LightingData.asset`（24,753 byte）を GUID のバイト列で探すと、4_2 と 5_2 の Cell・Environment・Lighting の Scene が見つかった。ほかの 52 個の Cell の Scene は見つからなかった。

同じ日に、使い捨てのリポジトリで、Git の sparse の規則へパターンを書いて確かめた。`/S/Cells/*/VFX_*/` は 4 個の Cell の VFX だけを展開し、local の blob は 14 個中 4 個だった。取得元が Cell を 2 個足した後の `git pull` で、足された Cell の VFX が入り、同じ Cell の別の職種は入らなかった。`/S/Cells/Cell_[3-4]_[1-2]/VFX_*/` は範囲内の Cell だけを選び、後から足された範囲内の Cell は入り、範囲外は入らなかった。祖先の直下の規則（`/S/*` と `!/S/*/`）は、後から足された共有のファイルを入れた。

**B と判定 C の入口。** Windows、PowerShell 7、上のクライアントと `svnadmin` を用意する。`svn` と `svnadmin` は TortoiseSVN の command line client tools で入る（インストーラの既定では入らない。導入の前に開いた shell の PATH には無い）。差し戻しの起点は変更した行のテスト。判定 C はレビュー済みの同一 head で以下を全て実行する。各行を `pwsh -NoProfile -File tools/SourceAssets/tests/<名前>.Tests.ps1` で呼び、実行件数・各ケースの結果を確認する。実クライアント不足、対象 0 件、skip は未充足。

| 名前 | 条件 | 必須の対照 |
|---|---|---|
| `Selection` | AC1 | 例の 3 組、別名の職種と配置、多段・ダイヤ形依存、重複と親子、明示した付随ファイル、未指定の隣接ファイル、未知・空・循環・重複キーの拒否、絶対指定と `..` の拒否、plan で副作用なし |
| `Git` | AC2・AC4 | 空の bare origin に、固有内容の兄弟、祖先直下のファイル、LFS 2 個以上、LFS でない大きいファイル（選択内と選択外）を置く。`uploadpack.allowFilter` が off なら失敗し、保存先も一時領域も残らず、テストが渡した `GIT_TRACE2_EVENT` の記録に clone の起動が無い。on で例の 3 組を取り、実ファイルの集合と内容、手元の blob が選択と管理ファイルの範囲内である事、LFS 実体の OID 集合が選択した pointer と一致する事を、取得元と比較する。空白・日本語・角括弧を含む名前。存在しないパスと種類違いの指定は失敗。sparse の規則の結果が展開予定の集合と違う時は、展開の前に失敗する（対照は、選択したパスと ASCII の大小文字だけが違うパスが、固定した版に在る取得元）。取得元の LFS 実体を消した時と、`GIT_LFS_SKIP_SMUDGE=1` の時（pointer のまま）は失敗。取得後の編集を commit して push すると取得元へ届く。取得元で選択内と選択外の両方を変えた後の pull で、選択内が更新され、選択外の固有 blob と LFS 実体が無い（fast-forward の素の `git pull` と、選択内の別のファイルを手元で commit した後の `git pull --no-rebase` の 2 通り）。選択した単一ファイルを取得元で同名のフォルダに変えた後の pull で、配下が入らない。利用者の設定（テスト用の `GIT_CONFIG_GLOBAL`）が `branch.<branch>.mergeOptions=--stat` の時の fast-forward と、`pull.rebase=true`・`rebase.stat=true` の時の分岐後の素の `git pull` でも、選択外の固有 blob が無い。その merge オプションを、公開先でだけ効く `includeIf` で与えた時と、取得の後に足した時も、選択外の固有 blob が無い。取得の時に効いていた `--no-ff` は、取得の後も効く。保存先の親が既存の Git 作業コピーの時、成功なら外側の status に増えるのは未追跡の 1 項目だけで、外側が保存先を無視していれば 0 である。外側が sparse で保存先のパスを追跡している時、その保存先を大小文字だけ変えて指定した時（ASCII の文字と、ASCII でない文字の両方）、外側で保存先を削除して未 commit の時は、取得の前に失敗し、外側の status が変わらない。存在しないパスの指定で clone の後に失敗した時は、外側の追跡ファイル・`core.sparseCheckout`・status が変わらない。Git の起動関数を、外側の作業コピーの中の repository でないフォルダで呼ぶと、外側を見つけずに失敗する（上限の渡し忘れは、この対照が見分ける） |
| `Svn` | AC3・AC4 | `svnadmin create` で別に作る。選択外の兄弟と、`town/models` に付けた externals 用の別素材を置く。例の 3 組を取り、実ファイル、親の深さ、全 node の版と URL、status を確かめる。出力の版 N は開始時の HEAD で、全 node が N に在る。存在しないパスと種類違いの指定は失敗（`svn update` の終了 0 を成功にしない）。空白・非 ASCII・`@` を含む名前。1 件の指定も 1 つの引数である。取得後の編集を commit すると取得元へ届く。`background/town` の結果は外部参照の定義を列挙し、`sound/town` の結果には無い。取得元で選択内・選択外・新しい兄弟フォルダを変えた後、定義が無い `sound/town` は素の `svn update` で、定義が在る `background/town` は `svn update --ignore-externals` で、選択内だけが入る。保存先の親が既存の Git の作業コピーの時と、SVN の作業コピーの時、成功なら外側の status に増えるのは未追跡の 1 項目だけ。外側の SVN が管理するフォルダを作業コピーの外へ移した場所、その名前を大小文字だけ変えた場所、削除を予約した場所は、取得の前に失敗し、外側の status が変わらない。深さで除外した場所は成功し、増えるのは未管理の 1 項目だけ |
| `Workspace` | AC4 | 既存の保存先（空、編集済み・未追跡ファイル入り）は失敗し、中身が変わらない。親が無い保存先は失敗。失敗の後に自分の一時領域が残らず、他の run が残した領域には触れない。失敗の後の再試行が成功する。保存先の親の側に `.git` か `.svn` が在るのに、そのクライアントが見つからない時は、取得の前に失敗する |

**判定の規則（2026-12-30、外部実装レビューの指摘で足した。受け入れ条件と、上の「未充足」の意味は変えない）。** 判定 C は、4 本を `-Record <新しいフォルダ>` 付きで呼ぶ。原記録（`<名前>.jsonl`）を、表の対照と AC1〜4・I1〜I3 に照合し、条件ごとに次のどれかを、根拠の記録と一緒に書く。テストの終了値だけで決めない。

| 結果 | 条件 |
|---|---|
| PASS | 有効な観測が、期待と一致した。不正な入力を正しく拒んだ場合を含む |
| FAIL | 有効な観測で、条件の違反を確かめた |
| UNKNOWN | どちらとも決められない。クライアントの不足、取得元や作業コピーの準備の失敗、必須のケースの欠落・skip、記録の不足 |

FAIL が 1 件でも在れば NO-GO。FAIL が無く UNKNOWN が残れば、GO にせず保留し、足りない観測だけを取り直す。必須の項目が全部 PASS なら GO。FAIL と UNKNOWN が両方在る時は、UNKNOWN の項目も書く。記録の `run` の `head` が対象の head で、`changed` が空である事も確かめる。原記録にはこの PC のパスが入るので、commit も PR への添付もしない。

- 両 VCS の正例は同じ素材で §1 の 3 組を別の空の環境から実行。期待は fixture 作成時のパスと元データから導き、ツールが返す計画を正解にしない。改行変換を避けたバイナリのサイズと内容、選択外の固有実体の不在、公開後の編集による status の変化も確認する。
- B の動作確認は README の例を同じローカル fixture で両 VCS 各 1 回。判定 C は B とは別の担当。実行版、コマンド、終了値、事前の一覧と版、取得後の実ファイル・VCS の観測を同一 PC の Evidence として引き継ぎ、原記録を表と直接照合する。専用の照合 script・高コスト証拠・人間の目視・誤実装の patch・offline .NET の群・Unity 実行はなし。各テスト 1 回、計 10 分見込み。15 分以上の実行は予定しない。
- 機械検査は `pwsh tools/docs-audit.ps1` と `pwsh tools/contract-audit.ps1`。全回帰ゲートは流さない。独立レビューと証拠の監査は normal のため省略する計画。
- テストは CI に載せない。runner に SVN のクライアントが無く、載せるには対象を選ぶ仕組み（`tools/offline-test-inputs.ps1`）の変更が要る。README に手元で流すコマンドを書き、載せるかは 3 本目の入力にする。
- A0/A1 主担当は Codex / GPT-6 / OpenAI。SVN の疎通は同系列の別 session。revision 4〜7 の統合は Claude Fable 5.2 / Anthropic。

### 5.1 A2 の独立レビューと A3 の採否

- revision 1・2 の採否は[旧案の記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/c37480e1e1c32e47708deb5ff3500d03862f5f2f/docs/handoff/PIN_WRITER_AND_HOOK.md#51-a2-の独立レビューと-a3-の採否)に残す。目的が変わったため旧案のレビュー結果を今回へ流用しない。
- 目的レビュー（原文 SHA-256 `b28969f3a205c4b6431b0a38d6b2ae4dc1fb926a1791b8ea7afd5cd5bbd3521c`）は目的と利用者だけを入力。職種別の定義、関連ファイル、両 VCS の一致、取得漏れの通知、編集保護を採用した。依存の指定はチームが担い、制作担当者の個別指定、先に全件取得する方法、自動削除を除いた。
- アーキテクチャレビューは clean detached base `bc767eddf96177868c8837597b5373277e96b2a6` と固定 copy SHA-256 `5cf5d439d59127b575e819c891eafdbc49f1ee0c92951972547dcef1216ac629` を照合。通常ファイルと見分けられない SVN 特殊属性の事前検査、公開に勝った側だけの成功表示、余分な LFS 実体の検出を採用。既存の I1〜I3 を検査する手順を具体化し、責務と目的は維持した。
- A2 は各々別 session の Codex / GPT-6 / OpenAI。所見は共有せず、A3 統合は主担当。同系列の共通の盲点はあり得る。同じアーキテクチャ担当が固定 copy `24f3f355397ad170f2006468788d0416945360e04260cf94ff021b371377ba55` の修正差分で 3 件の反映と新しい阻害なしを確認。外部計画レビューの対象と結果は [Draft PR #384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384) で管理する。
- **revision 4（外部計画レビューの 1 巡目と反映）。** 起草・A2・A3 に関わっていない session（Claude Fable 5.2 / Anthropic）が、head `6c8ff5b80d64c0135ae1753e9f75e524a6d5b0af` を読み、§4 の手順を実測した（上の「計画レビューでの実測」）。owner の指示で、同じ session が指摘を反映した。採否は次の表のとおり。

| 指摘 | 採否 | 反映先 |
|---|---|---|
| 取得後の素の `git pull` で、選択外のファイル本体が入る | 採用 | §1 の UC、§2 の I1・AC2・AC3、§4 の 3、§5 の `Git`・`Svn` |
| 保存先の親が既存の Git 作業コピーの時、外側を書き換えうる | 採用 | §2 の I3・AC4、§4 の 2、§5 の `Git` |
| 編集を取得元へ返せる事が、成立条件に無い | 採用 | §2 の成立条件・AC2・AC3、§5 |
| 規模の見込みが小さく、否定の対照の作り方が決まっていない | 採用 | §2 の分割の判断、§3、§5 の対照 |
| Git の版を clone の後に固定する | 採用 | §4 の 3 |
| 選択内のリンク・`svn:special`・submodule の拒否 | 採用。辿らない扱いに留め、拒むかは 3 本目へ送った | §4 の 2、§2 |
| task の名前 | 採用 | §0 |
| テストを CI に載せるかを書く | 採用。載せないと決めた | §5 |
| 検証環境、初回の認証、`git lfs pull` の案内 | 採用 | §5 の入口、§3 の README |
| 本線と堅牢化に分ける | 採用。owner の発言を受けて、何を取るかの定義を 2 本目に足した | §2 |

- revision 3 が A2 で採用した「SVN 特殊属性の事前検査」「公開に勝った側だけの成功表示」「余分な LFS 実体の検出」は、3 本目へ送った。1 本目では、§4 の 5 の照合と、未作成の保存先への `Directory.Move`（先に在れば失敗する）が同じ不変条件を守る。
- 目的と利用者の 2 欄は変えていないので、目的レビューはやり直さない。ファイルの分け方と依存は revision 3 のままで、減らしたのは検査の項目、足したのは Git の設定 1 行、環境変数 1 個、単一ファイルの規則 1 行、外部参照の定義の列挙、取得後の対照である。責務の置き場を変えていないので、アーキテクチャの再レビューは求めない。
- **修正差分の確認（2 巡目）。** 反映した session がレビューも書いたので、起草・レビュー・反映に関わっていない別の session（Claude Opus / Anthropic）が、revision 3 からの差分と 1 巡目の指摘を突き合わせた。阻害 1 件、その他 6 件。反映した session が実測で確かめ（§5）、全部を同じ commit に入れた。

| 指摘（2 巡目） | 採否 | 反映先 |
|---|---|---|
| 阻害: 選択の中に `svn:externals` が在ると、取得後の素の `svn update` が外部参照を取る | 採用。実測で再現した。更新での保証を「定義が無い時」に狭め、ツールが定義を結果に列挙する | §1、§2 の I1・AC3・owner の判断 1、§4 の 4、§5 の `Svn` |
| 選択した単一ファイルが取得後にフォルダへ変わると、更新で配下が入る | 採用。実測で再現した。Git は規則 1 行で防ぎ、SVN は保証の外側と書いた | §2 の I1・AC2、§4 の 3、§5 の `Git` |
| 分岐した後の `git pull` が、改名の検出で選択外の本体を読みうる | 採用。実測で再現した。`merge.renames=false` は merge の結果を悪くするので設定せず、保証の外側と書いた | §2 の I1、§4 の 3 |
| VCS ごとの取得後の検査の持ち主が、§3 に無い | 採用 | §3 |
| 「5 の照合が filter 非対応を拾う」は正しくない | 採用。1 巡目のコメントの同じ文も誤りで、拾うのは §4 の 3 である | §2 の分割の判断 |
| 外側の保護の失敗の対照が clone の前に止まる。外側が SVN の対照が無い | 採用。失敗の対照を clone の後に替え、Git の起動関数の対照と、外側が SVN の成功の対照を足した | §4 の 2、§5 の `Git`・`Svn` |
| `git lfs pull` の案内が、README の行に無い | 採用 | §3 |

- **阻害の解消の確認（3 巡目）。** 同じ担当が、2 巡目の後の修正と、owner の発言の記録を読んだ。阻害 0 件、その他 2 件（取得の後に足された外部参照の定義はツールが知らせられない事と、修正に追いついていない文）。どちらも同じ commit に入れた。2 本目の入力に書いた SampleGame の事実は、この確認では照合していない（反映した session の実測である）。
- **revision 5（revision 4 への外部計画レビューと反映）。** revision 3 を起草した session（Codex / GPT-6 / OpenAI）が、head `a5304cdeaa5fa3e5a15746f4a6eb71c9d42b92d8` を使い捨てのリポジトリで試した（[コメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8188656661)）。反映した session が 5 件とも再現した（§5）。2 巡目と 3 巡目の確認は、この 3 件を見つけていない。

| 指摘（revision 4） | 採否 | 反映先 |
|---|---|---|
| SVN で中間の親が同名のフォルダに置き換わると、次の更新で選択外が入る。削除して戻したファイルは欠ける | 採用。SVN の更新での保証を「選択したパスとその親が作り替えられない間」に狭めた。3 版の対照は、保証の外の挙動なので受け入れ条件に足さず、§5 に実測として残した。守る手順（`update`）は実測し、2 本目へ送った | §1、§2 の I1・AC3・owner の判断 1、§5 |
| ディスクに無い保存先でも、外側の Git が追跡している場合が在る | 採用。取得の前に外側の index を調べて拒む。status の期待は「未追跡の 1 項目まで」に直した | §2 の I3・AC4、§3、§4 の 2、§5 の `Git`・`Svn` |
| 利用者の設定次第で、fast-forward だけでも選択外の blob を取る | 採用。`rebase.stat=false` を足し、branch の merge オプションは末尾に `--no-stat` を足して残りを保つ。公開の前に止める経路は作らなかった（末尾に足せば抑えられる事を実測した） | §2 の I1・AC2、§4 の 3、§5 の `Git` |
| filter 非対応の対照は、全件 clone の後に落とす実装でも通る | 採用。`GIT_TRACE2_EVENT` の記録に clone の起動が無い事を確かめる | §5 の `Git` |
| 「兄弟の Cell を参照しなかった」は、text の GUID の範囲に限る | 採用。バイナリの bake の出力が 5_2 の Scene を指す事を確かめ、記述を直した。revision 4 の「構成は目的に合う」は言い過ぎだった | §1 の現況、§2 の 2 本目の入力、§5 |

- revision 4 は、更新での保証に見つかった穴を「外側」として 3 つ並べていた。同じ形の穴がさらに 3 つ見つかったので、revision 5 は並べ方をやめ、「選択を何が覚えているか」から I1 を書き直した。Git はパスの規則、SVN は node の深さである。SVN で守る手順は実測で在るが、1 本目には入れない（owner の判断 1）。
- 目的と利用者の 2 欄は変えていない。責務の置き場は、保存先の検査に外側の Git の確認を足しただけである。修正差分は、レビュー担当が PR で確かめる。
- **revision 6（revision 5 への外部計画レビューと反映）。** 同じ session（Codex / GPT-6 / OpenAI）が、head `932fd8b13f1880f455673bba118401b49295131e` の修正差分を確かめ、前回の 5 件の反映を確認した上で、新しい 3 件を報告した（[コメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8196951471)）。反映した session が 3 件とも再現した（§5）。

| 指摘（revision 5） | 採否 | 反映先 |
|---|---|---|
| 外側の作業コピーが管理している場所へ公開できる（SVN は欠けているフォルダ、Git は大小文字だけが違う名前） | 採用。調べ方を、外側が管理する名前の一覧と、大小文字を区別しない比較に変えた。修正案の `icase` の pathspec は、ASCII でない文字の大小文字の違いを見落としたので使わない。SVN も、大小文字だけが違う名前で同じ結果になったので、同じ比べ方にした。外側を調べられない時は、取得の前に止める | §2 の I3・AC4・owner の判断 2、§3、§4 の 2、§5 |
| 取得元が大小文字だけ違うフォルダを足すと、Git の更新で入る | 採用。更新での保証の前提に入れた。`core.ignoreCase` は変えない（副作用を実測した）。更新の対照は、保証の外の挙動なので受け入れ条件に足さず、§5 に実測として残した。取得の時に同じ版で両方が在る場合は照合が止めるので、その対照を足した | §1、§2 の I1・AC2、§5 |
| 公開先でだけ効く Git の設定を見落とす | 採用。条件を足す形ではなく、3 つの設定を必ず書く形にした。公開先でだけ効く設定と、後から足した設定が与える、その branch の merge オプションは効かなくなる。公開の後に読み直す形は採らなかった | §2 の I1・AC2、§4 の 3、§5 |
| PR 本文の表が「計画（revision 4）」のまま | 採用 | PR 本文 |

- 3 件は 2 つの見落としから出ていた。パスを大小文字を区別する文字列として扱っていた事と、設定や外側の状態を 1 つの時点・1 つの形で読んで判断していた事である。revision 6 は、名前の比べ方をファイルシステムに合わせ、設定は読んで書き分けずに必ず書く形にした。更新での保証に残る前提は 2 つで（Git は大小文字だけが違うパス、SVN は node の作り替え）、どちらも、ツールが更新を受け持つ `update`（2 本目）で外せる。
- owner が挙げた履歴の件を実測し、I1 と README の行に書いた。改名を辿る操作は、遅くなるだけでなく、選択外の本体を取る。
- 目的と利用者の 2 欄は変えていない。責務の置き場は変えていない。修正差分は、レビュー担当が PR で確かめる。
- **revision 7（revision 6 への外部計画レビューと凍結）。** 同じ session（Codex / GPT-6 / OpenAI）が head `e224d969cb388afefb3bdafed3e593f42581efa4` の計画の全体を読み直し、前巡の 3 件の反映を確認して、1 本目は現行の設計で凍結判断に進んでよいとした（[コメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8197714323)）。阻害の指摘は無い。重要度を、起こりやすさ・実害・復旧の手間・対策の費用で見直し、追加の検査とテストは求めないとした。

| 指摘（revision 6） | 採否 | 反映先 |
|---|---|---|
| 外側の SVN の検査は、管理下の親のディスク上の名前と登録名が一致している事を前提にする、と明記する | 採用。再現した。その状態では、公開の前から、外側の status が親を欠落として示す。祖先を 1 段ずつ照合する手順は足さない | §2 の AC4、§4 の 2、§5 |
| Git は、sparse の規則の結果が展開予定の集合と違う時に、展開の前に止める、と書く。大小文字の衝突の全般の事前検出は後続のままにする | 採用。再現した。Git の規則が畳むのは ASCII の大小文字だけで、`Ärt` と `ärt` は別のパスとして扱い、後者は取らなかった。revision 6 の「大小文字だけが違うパス」を「ASCII の大小文字だけが違うパス」に直した | §2 の I1・AC2、§5 の `Git` |
| 浅い clone の履歴の制限と、`--follow` の追加の転送を README に書く | 採用。revision 6 の履歴の実測は、clone に `--depth=1` を付けていなかった。計画と同じ引数で取り直し、I1 の記述を直した | §2 の I1、§3 の README、§5 |
| 2 本目で先に確かめる事（少ない設定で定義できるか、その選択だけで仕事を始められるか） | 採用。2 本目の入力に書いた | §2 の「ここでは答えない問い」 |

- 凍結の前に、revision 5・6 の Git の対照のうち、clone の形に依る物を、計画と同じ引数で取り直した（§5）。履歴の対照だけ結果が変わり、ほかは変わらなかった。取り直していないのは、取得の後に利用者が global へ設定を足す対照（仕組みは、公開先でだけ効く設定の対照と同じ）と、外側の作業コピーの対照（clone の形に依らない）である。
- この版の変更は、文言を実測に合わせる物と、事実の訂正である。設計と責務の置き場は変えていない。AC4 は、外側の SVN の親の名前が登録名と一致している事を前提に足した分だけ、保証が狭くなった。AC2 の前提は「ASCII の大小文字だけが違うパス」に絞った。修正差分の再レビューは求めない。最後の巡が勧めた文言を入れた事と、阻害の指摘が無い事が理由である。
- 統合の担当は、次の 3 つから、凍結してよいと判断した。外部計画レビューの完了条件（前巡の阻害が閉じ、修正差分に新しい阻害が無い）を満たした。§4 の手順と §5 の事実は、計画と同じ引数で確かめてある。残る前提（Git は ASCII の大小文字、SVN は node の作り替え、外側の SVN は親の名前の一致）は本文に書いてあり、外す手順（`update`）の置き場が決まっている。
- 目的と利用者の 2 欄は変えていない。

## 6. Phase B 実装結果

- 実装: §3 の外部ツールとテスト、README を `tools/SourceAssets/` に置いた。計画の 4 つの検査（filter の広告、clone 直後の blob 0、ファイル集合の照合、LFS の実体の照合）と、外側の作業コピーの検査を含む。既存の file は変えていない（この文書を除く）。
- 未実行: 実運用の取得元、HTTPS、認証、Ctrl+C での中断。Unity は対象外。
- implementation head commit: §0 の欄。
- Phase B 担当・モデル・ベンダー: Claude Opus 5.6 / Anthropic（計画の起草とレビューに関わっていない session）。

### HANDOFF との差と、B が決めた細部

どれも凍結した条件の意味と合否を変えない（B 適応）。

| 決めた事 | 理由 |
|---|---|
| file を 2 個足した。`ClientProcess.psm1`（子 process の起動だけ）と `tests/TestSupport.ps1`（テストの枠と、両 VCS に置く同じ素材） | 起動は `GitCheckout.psm1` と `SvnCheckout.psm1` の両方が使う。どちらかに置くと、もう一方が無関係の VCS に依存する。Git の起動が 1 つの関数を通る事は変えていない（`Invoke-Git`） |
| Git に `core.fsmonitor=false`、`maintenance.auto=false`、`gc.auto=0` を、起動ごとの引数で渡す | 利用者の設定で常駐・切り離しの process が一時領域を開いたまま残ると、公開の移動が失敗し得る。作業コピーの設定には書かない |
| 外側を読む時は、利用者の `GIT_CEILING_DIRECTORIES` も外す。保存先の親の綴りは、ディスクに在る名前へ揃える | 前者は、外側を見つけられずに止まるのを避ける。後者は、上限と作業ディレクトリの綴りの違いで、上限が効かなくなる事を避ける |
| 公開の移動と一時領域の削除は、使用中の失敗の時だけ 0.2 秒おきに 10 回まで試す | 直前まで動いたクライアントや、フォルダを見張る常駐 process が handle を持つ事が在る。保存先が現れていれば試さず失敗する |
| SVN の一覧は、選択したフォルダごとに読む | 取得元の全体を列挙しない。各パスの種類は `svn info` でまとめて読む |
| 設定のパスに `:` とバックスラッシュを許さない。URL の `?` と `#` を許さない | 前者は Windows でドライブや代替ストリームを指す。後者は、結果に表示する URL に秘密が入り得る |
| 結果は人が読む行で出す。標準出力を渡す時は UTF-8 | 使う人は制作担当者である。機械で読む形式は、使う側が現れてから決める |
| `Git` のテストは、6 個の process に分けて流す。呼び方は計画のまま（`-Record` は任意） | 最初の 18 件を 1 列に流すと約 105 秒だった。分けて約 45 秒。同じケースを 2 回流した時は失敗にする |
| 最低版を PowerShell 7.4 にする（計画は「PowerShell 7」） | 使っている `[IO.Path]::Exists` は 7.2（.NET 6）に無い。確かめたのは 7.7.1 だけなので、古い版のための代わりの処理は足さない |
| README の「`git lfs pull` を使わない」の理由を、観測に合わせた | Git LFS 3.8.1 では、選択の外の実体を取らずに `missing object` で止まった |

### 外部実装レビューへの対応

1 回目。読んだ head は `440a439c91e67bc4033b22070a1a7eaee4166f52`、所見は 2026-12-29T20:50:47Z（判定 C の前）、担当は別 session の Codex（GPT-6）。[所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#pullrequestreview-6551228076) の 3 件を全部採用した。

| 指摘 | 対応 |
|---|---|
| Git の作業コピーが入れ子の時、最寄りの 1 つしか調べず、その外側が追跡する名前へ公開できる（AC4・I3 の違反） | 再現した。祖先に在る Git の作業コピーを全部、それぞれの index と照合する。取得元へ接続する前に拒み、外側の status が変わらない事をテストに足した。直す前の実装では赤になる |
| `[IO.Path]::Exists` が PowerShell 7.2 に無い | 最低版を 7.4 に上げた（上の表） |
| ブランチ名 `HEAD` が `plan` を通る（AC1 の違反） | 大小文字を区別して拒む。Git が受け付ける `head` や `a.LOCK` は通す。両方をテストに足した。直す前の実装では赤になる |

同じ穴を SVN でも調べ、AC4 の読み方を次に決めた。外側が追跡するファイルは変わらない。

- **SVN の入れ子は、最寄りの 1 つだけを調べる。** 外側の SVN が登録したフォルダを別の SVN の作業コピーで置き換えると、`svn info` も `svn status` も、配下を内側の物として答える。外側の登録はクライアントから読めず、公開の後に外側の status へ増えるのは未追跡の 1 項目である。2 回目のレビューの担当も、同じ配置で同じ結果を得た。

2 回目。読んだ head は `00cfca51da33bdcf70e0e1ccb98af54bb8c71b69`、担当は同じ。[所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#pullrequestreview-6551342970)（2026-12-29T21:00:23Z）の 1 件と、[判定方法の指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384#issuecomment-8199833565)（2026-12-29T21:04:41Z）の 3 件を、全部採用した。1 回目の 3 件は解消したと確認された。受け入れ条件は変えていないので、再凍結は要らない。

| 指摘 | 対応 |
|---|---|
| submodule の中へ公開すると、親の status に submodule の変更が出る（AC4 の違反） | 1 回目の対応で「通す」と読んだのは、条件を緩めていた。取り消して、取得元へ接続する前に拒む。submodule が保存先を無視している時は、親の status が変わらない（実測）ので、AC4 の「無視していれば 0」のとおり通す。拒否、無視された名前での成功、gitlink の不変、無視しない時に親の status が変わる対照を、テストに足した。直す前の実装では赤になる |
| 更新のテストが `git pull -q` で、設定の欠落を隠す | §5 が求める素の `git pull` に直した（fast-forward と、ファイルがフォルダに変わる場合）。ツールが書く設定を外した写しでは、どちらも単独で赤になる。SVN の更新からも `-q` を外し、更新の後に全 node が HEAD に在る事を足した |
| 判定の規則が無い | §5 に「判定の規則」を足した |
| 成功の時に、照合に要る原記録が残らない（§5 は求めていた） | テストに `-Record` を足した。版、コマンドと出力と終了値、期待と実際の一覧と SHA-256、手元の blob と LFS の実体、SVN の URL と深さ、外側の status が残る。付けない時の動きは変わらない |

### 実装の担当の確認（判定の証拠ではない）

- Windows、PowerShell 7.7.1、Git 2.56.1.windows.2、Git LFS 3.8.1、Subversion 1.15.0。`Selection` 10 件、`Workspace` 8 件、`Git` 20 件、`Svn` 9 件で、失敗 0 件。
- 最初の実装（`440a439c`）を 1 か所ずつ壊した写し 14 種で、対応するテストが全部赤になった（探索の上限、同名フォルダの除外、LFS の照合、差分の表示の設定 2 つ、filter の確認、規則の特殊文字、`check-rules`、外側の名前の大小文字 2 つ、SVN の除外の深さ、固定する版、外部参照の表示、親の深さ）。このうち merge オプションの 1 種は、壊した写しが取得の途中で失敗して赤になった。`--stat` の効果を見分ける事は、テストの中の対照（local の設定を外すと選択の外が入る）が示す。
- 機械検査: `docs-audit` エラー 0 件・警告 8 件（7 件は既存。1 件は本書で、§8 に `省略` と書くと「harvest の頃合い」と数えられる。削除は Phase D で行う）、`contract-audit` エラー・警告 0 件。

### 動作確認

- 対象: implementation head と同じ内容のツール（外部実装レビューの反映の後に、もう一度流した）。
- 担当・手順: B の session が、README の JSON（取得元だけを差し替え）とコマンド（`plan`、`checkout`）を、同じ素材のローカルの取得元に対し、両 VCS で各 1 回流した。
- 観測: 4 回とも終了 0。`background/town` の実ファイル 4 個の集合と SHA-256 が、両 VCS で元データと一致した。
- 検証経路の期待と違う観測: なし。未実施の条件: なし。

## 7. Phase C

- 発見: 完了（2 巡。阻害の指摘 0 件）。判定 C の指摘を直した差分も、同じ担当が確かめた（阻害の指摘 0 件）
- 判定: **GO**（`8c60ab015c609f9fcd69c5291883110e5025b2d5`、2 回目）。1 回目も GO（`d6ad056ed6963dbe719f2551bd7257a723e20810`）
- 全回帰ゲート: 流さない

### 発見 C

1 巡目。読んだ head は `6356c9bc94fd8e185e6f7cc5e3eca73ebfeb8df6`、担当は Claude Opus 5.6 / Anthropic（計画・実装・これまでのレビューに関わっていない新しい session。実装と同じ系列なので、共通の盲点は残りうる）。

- **阻害の指摘: 0 件。** AC1〜4、I1〜I3、責務マップ、§5 の表の必須の対照を全部照合した。テストの期待値を、ツールの出力から作っている所は無い。`contract-audit` はエラー・警告とも 0 件。
- **§6 の読み方:** SVN の入れ子で最寄りの 1 つだけを調べる事と、B が決めた細部は、どれも条件を緩めていない。入れ子の配置を作り直し、公開の後に外側の status へ増えるのが未追跡の 1 項目だけである事を確かめた。

| ID | 指摘（どれも severity は低） | 扱い |
|---|---|---|
| C-1 | 外側の Git で `git rm` した（未 commit の）名前は通る | 決定記録で読みを確定した（下） |
| C-2 | 外側の設定が成功の時に変わらない事（AC4）を、テストが観測していない | 直した。成功の正例で、外側の Git の設定 3 file と追跡ファイル、外側の SVN の全 node の URL・版・深さ・予約と追跡ファイルを、取得の前後で比べる。失敗の正例の比較も、前後の値が `-Record` に残る形にした |
| C-3 | SVN で長いパスを 100 件ほど選ぶと、起動の引数の上限を超えて失敗する。何も残らない | 2 本目の入力。場所ごとの展開で選択が増えるので、件数と長さの両方で分ける |
| C-4 | 保存先の親のパスに `;` が在ると、Git の探索の上限が効かない（区切りの文字なので）。取得では、外側は変わらなかった | 3 本目の入力 |
| C-5 | 中断が、動いているクライアントの終了まで待つ。回収は正しい。pipeline の停止で試し、実際の Ctrl+C は試していない | 3 本目の入力 |
| C-6 | 親の status が変わらない submodule の中でも、拒む場合が在る（安全な側） | 3 本目の入力 |
| C-7 | SVN のエラー文が、日本語の Windows で文字化けする | 3 本目の入力。見分ける番号は C-8 で README に足した |
| C-8 | code page で表せない文字の時の実際の表示が、README の表に無い | 直した（`E721113`） |

修正の担当（別の session）は、外側の設定か深さを 1 か所変える誤りをツールの写しに入れ、足した比較が赤になる事を確かめた。製品の code は変えていない。

2 巡目（修正差分の確認）。読んだ head は `d6ad056ed6963dbe719f2551bd7257a723e20810`、担当は 1 巡目と同じ。阻害の指摘 0 件、C-2・C-8 は解消、決定記録への異議なし。

### 判定 C（1 回目）

head は `d6ad056ed6963dbe719f2551bd7257a723e20810`、担当は Claude Opus 5.6 / Anthropic（計画・実装・発見 C・修正に関わっていない新しい session。実装と同じ系列）。4 本を同時に各 1 回流し、`Selection` 10 件、`Workspace` 8 件、`Git` 20 件、`Svn` 9 件で、失敗・重複・skip は 0 件、全体で約 1 分。必須の対照、AC1〜4、I1〜I3 は全部 PASS、UNKNOWN 0 件で、GO。4 本の記録に値が直接無い 3 つ（clone の直後の blob 0、更新の後の LFS の実体、既存の保存先の前後の SHA-256）は、同じ head の補助観測で確かめた。C-1 と、AC4 の SVN の入れ子の読み方は、条件を緩めていないと判断した。

| ID | 指摘（どちらも severity は低。凍結した条件への違反ではない） | 扱い |
|---|---|---|
| J-1 | 外部参照の定義の表示で、場所が一時領域の絶対パスになる。公開の後は無い場所である | 直した。作業コピーの根からの相対パスで出す。直す前の実装では、テストが赤になる |
| J-2 | 更新のテストが、選択の外の LFS の実体を、新しい版の OID だけで探す | 直した。旧版の OID も探し、両方を `-Record` に残す |

差分の確認（発見 C の 3 巡目）で、J-1・J-2 の解消を確かめた。選択の外の LFS の旧版を手元へ置くと、新しいテストは赤、直す前のテストは緑だった。任意の指摘が 1 件出た。C-9: `svn:externals` の中の `#` で始まる注釈の行も、定義として表示する（前から在る動きで、害は無い）。3 本目の入力にする。

### 判定 C（2 回目）

head は `8c60ab015c609f9fcd69c5291883110e5025b2d5`、担当は 1 回目と同じ。4 本を同時に各 1 回流し直し、`Selection` 10 件、`Workspace` 8 件、`Git` 20 件、`Svn` 9 件で、失敗・重複・skip・期待との不一致は 0 件、全体で約 1 分。必須の対照、AC1〜4、I1〜I3 は全部 PASS、UNKNOWN 0 件で、GO。新しい指摘は無い。

| 補助観測 | 扱い | 理由 |
|---|---|---|
| clone の直後の blob 0、更新の後の LFS の実体、既存の保存先の SHA-256、C-1 の事実 | 1 回目（`d6ad056ed6963dbe719f2551bd7257a723e20810`）を再利用 | 通る code が、2 つの head の差分に無い |
| SVN の入れ子 | 取り直した | 変わった `Invoke-SvnCheckout` を通る。外側の node と追跡ファイルは不変で、増えたのは未追跡の 1 項目だけ |

確かめていない範囲: 実運用の取得元、HTTPS、認証、実際の Ctrl+C、取得の実行中に取得元が進む場合。

### 決定記録

- **C-1（2026-12-30、進行役が決定。適用は判定 C から）:** 外側の Git が「管理している」とは、index に在る事を指す。§5 の表の「外側で保存先を削除して未 commit の時」は、index に残る削除（ディスクからの削除）を指す。根拠は、凍結した §4 の 2 が index で決めると定めている事と、`git rm` の後の公開でも、外側の追跡ファイルと設定は変わらず、増えるのは未追跡の 1 項目だけで、AC4 の求める結果を満たす事である。条件の意味と合否は変えない。
- **C-3〜C-7、C-9:** 凍結した条件にも常時契約にも違反しないので、後続へ送る。マージの時に `tools/SourceAssets/README.md` の「後続」へ移す。

## 8. Phase C'

- 独立レビュー: 省略（risk: normal）
- 証拠の監査: 省略（risk: normal）

## 9. Phase D

- 未着手。保存・引渡し・後始末は未実施。
