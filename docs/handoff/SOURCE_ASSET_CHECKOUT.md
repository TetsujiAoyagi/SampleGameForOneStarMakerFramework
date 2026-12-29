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
- status: `A`、revision 3（Draft PR #384）
- branch: `codex/s5-e-pin-writer`（既存 PR を継続。task は `s5-e`）
- implementation base commit: `bc767eddf96177868c8837597b5373277e96b2a6`
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `normal`。外部 CLI で新規の作業コピーだけを作る。既存コピーの変更・削除や常駐処理は持たない。
- owner: root（依頼者）
- created: 2026-12-29
- expires: 2027-02-28 または Phase D
- harvest to: `tools/SourceAssets/README.md`（実装と検証を終えた使い方）。関連 program から本書へのリンクを差し替える。
- Phase A snapshot / B result / evidence bundle / C' blind bundle の取得案内: 未生成。tracked HANDOFF を使い、同一 PC の各担当へ引き継ぐ。
- 引継ぎ票: Phase A 主担当が外部計画レビューを反映して owner の凍結判断を受ける。凍結までは B を始めない。疎通にはローカルの使い捨てリポジトリだけを使う。実素材・実運用先・資格情報は渡さない。

## 1. 目的と対象外

- 目的: 職種と設定に応じて、作業に必要なビルド前のアセットだけを SVN または Git から取得できるようにする。
- 利用者: 素材を使う制作担当者と、職種や作業ごとに必要な素材を定義するチームの担当者。
- 改訂の根拠: [revision 2 の目的と利用者の原文](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/c37480e1e1c32e47708deb5ff3500d03862f5f2f/docs/handoff/PIN_WRITER_AND_HOOK.md#1-目的と対象外) はプロジェクトへの直接配置と配布物の取得までを一つにしていた。2026-12-29、owner が上記の目的と、特定のエンジンやゲームの前提を外す方針を明示した。これを今回の入力とする。
- 現況: [既存の checkout の案内](../../unity/Assets/Docs/Architecture/20-variant-checkout-workflow.md#1-概要) では取得は手動。[既存の通知](../../tools/content-acquire-request.ps1) は取得後に配布物を要求するもので、元ファイルを選べない。[この repo の属性](../../.gitattributes) には画像・音声等の LFS 指定がある。旧案はどの職種でも全素材を取得して通り得た。
- 対象外: 自動依存解析、配布物の取得・ビルド・インポート、サーバー構築、既存作業コピーの同期・切替・掃除、複数リポジトリの合成。職種は選択の便宜であり、閲覧権限は取得元が管理する。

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

| UC | 人が決める入力と理由 | ツールが決めるもの |
|---|---|---|
| 定義する | チームが取得元（Git はブランチも）、職種と設定の組ごとのグループ、各パスと必要な共通グループを宣言する。制作上の依存はチームが知る | 共通素材の重複を除き、指定された組から到達するものだけを選ぶ |
| 範囲を確認する | 作業者が設定ファイルと職種・設定を指定する。`plan` は任意 | 接続・書き込みなしで、対象パスと選択理由を表示する。フォルダ内の実在や件数は未確認とする |
| 取得する | 同じ入力と新しい保存先。作業者が置き場所を選ぶ | 現在の版を 1 度だけ決め、同じ選択規則で部分作業コピーを作る。実際の版・対象・件数・保存先を返す |

**選択の規則。** `roles[職種][設定]` の非空のリストから `requires` を推移的にたどり、`paths` の和集合を取る。`requires` の省略は空。グループごとに空でない `paths` が必要。末尾 `/` はフォルダ配下全体、それ以外は単一ファイル。基点は Git のリポジトリ直下、SVN の場合は指定した URL の直下。パスは文字どおり扱い、ワイルドカードや除外規則はない。フォルダ自身に隣接する管理ファイルが必要なら別パスとして書く。例えば Unity なら `town/models.meta` と `town.meta` を足せる。選択フォルダの中でファイルに隣接する `.meta` はフォルダに含まれる。

`checkout` は選択した各パスの存在・種類を確認してから親フォルダに含まれる子をまとめ、同じファイルは一度だけ取得する。順序は Ordinal。名前は大文字小文字を区別する。設定全体の形式・参照を検証し、重複キー、未知の項目・版・職種・組・参照、循環、空指定を拒む。パスの実在確認は選択分だけ。誤指定時の既定職種や全件取得は設けない。

## 2. 意思決定と受け入れ境界

**問い**　両 VCS で、職種と設定が選んだ元アセットだけを転送し、編集できる作業コピーを得られるか。

「必要」は設定に宣言した範囲を指す。素材同士の依存や付随ファイルの対応を漏れなく定義する責任はチームにある。内容が同じファイルは同じ実体を共有し得る。対象外に固有のファイル本体と LFS 実体を取らない。履歴・ツリー・名前・プロパティ、VCS の管理情報、Git が適用する属性・無視規則・LFS 設定は区別する。選択した各フォルダはファイルを 1 件以上含むこと。配下にある空ディレクトリの有無は問わない。認可された範囲でリポジトリが公開する一覧を基準にし、アクセス権で隠された項目を推測しない。

**成立条件**　例の 3 組で取得結果が変わり、同じ構成なら Git と SVN の素材集合が一致する。選択したファイルの編集を各 VCS が変更として認識する。

**不変条件と破り得る経路**　既存の通知・手動取得の境界、リポジトリの LFS 属性、下記の実 CLI を調べた。実運用サーバー、権限構成、他のクライアント版は未確認。

- I1　指定外の素材を取得しない。全 clone 後の絞り込み、Git の cone 規則が含める祖先直下の兄弟、パターンへの誤変換、LFS 一括取得、SVN の親の再帰取得・externals・ファイルからディレクトリへの変更で破れる。
- I2　別の版・不足・代替ファイルを成功にしない。HEAD の移動、存在しない SVN パスのスキップ、ローカル引数の文字化け、LFS pointer のままの checkout、部分失敗でも終了コードだけなら見落とす。
- I3　既存の編集を変更せず、未完の結果を指定先に見せない。誤った相対指定、リンク、既存先への上書き、同じ宛先の同時取得、途中中断で破れる。

| ID | 受け入れ条件 | 不合格になる例 |
|---|---|---|
| AC1 / I1 | `plan` と `checkout` が同じ選択関数を使う。例の `background/town` は `town/models/` と `shared/colors.ase`、`background/forest` は `forest/models/` と同じ色見本、`sound/town` は `town/audio/` だけ。設定不正なら VCS を呼ぶ前に失敗 | 全職種の和集合、同名設定の混入、未定義の `sound/forest` での代替、宣言順による変化 |
| AC2 / I1・I2 | Git で初期の blob が 0、取得後の素材 blob と LFS 実体は選択したものだけ。適用する管理ファイルは別に列挙する。固定 commit の選択パス、実ファイル、LFS のサイズと SHA-256 が合い、編集を検出できる | filter 非対応・不明で clone に進む、対象外の固有 blob がある、選択した LFS が取れないのに成功 |
| AC3 / I1・I2 | SVN で同じ数値 revision の対象、必要な親だけを取得。親の深さ、実ファイル、作業コピーの URL・版・状態が予定どおりで、編集を検出できる | 後着版、兄弟や外部参照の取得、要求パス欠落、種類の違い、競合、文字化けを成功扱い |
| AC4 / I2・I3 | 全件確認後の新規作成だけが成功。失敗は非 0 と原因・対象を返し、既存先は編集・未追跡を含め不変。同時実行は一方だけが公開できる | 途中結果の公開、別コピーへの書き込み、再試行での既存先の削除、成功の表示後に検査失敗 |

**分割の判断**　選択と転送の両方を同じ例で確かめる。設定の解釈は共通化し、VCS の違いは取得部分に閉じる。配布 Content の pin 更新・hook・batch は [Editor program §5 の S5-e](EDITOR_WORKFLOW_PROGRAM.md#5-スライス列) に残す。取得成功でそれらを起動せず、S5-d2 の移設に依存しない。最新 develop と open PR を照合し、#383・#276 が触る上位の Play 計画への変更を取り下げた。§3 の実装予定パスに重複は無い。B の着手時に再確認する。既存コピーの変更や別の設定への同期は、この取得ツールの後続候補。今回は再取得も別の新規保存先を使う。手元の編集の破棄・マージを自動判定しないためである。

- 判定と停止: AC1〜4 の全証拠が揃い、常時契約違反と反証が無ければ GO で終了。未達は NO-GO。実環境で成立しない場合も全件取得に切り替えない。
- A3 後の例外承認・決定記録: なし。未決事項は revision 3 の凍結判断。

## 3. 責務マップ

`tools/SourceAssets/` にまとめ、CLI と設定だけを公開する。PowerShell 7 と .NET の標準機能を使い、実行には選んだ側のクライアントだけを要する（LFS 利用時は Git LFS も必要）。各行は新規、寿命は 1 呼び出し。別々に変更・検査できる単位で分ける。

| ファイル | 責務・依存と検査 | 現在 → 見込み行数 |
|---|---|---|
| `source-assets.ps1` | 引数、共通選択から取得・公開までの順序、結果と終了コード。CLI の成否を検査 | 0 → 65 |
| `Selection.psm1` | JSON の検証と選択理由付きのパス集合。VCS・ディスクを使わず文字列で単体検査 | 0 → 135 |
| `Workspace.psm1` | パス境界、今回だけの一時領域、実ファイル集合の照合と新規公開。ローカルの衝突・中断を検査 | 0 → 120 |
| `GitCheckout.psm1`、`SvnCheckout.psm1` | 各 CLI での版確定、一覧からの対象確認、部分取得、各 VCS の事後検査。一時領域だけを受け取り、選択の意味を変えない。別々の実リポジトリで検査 | 0 → 200 / 140 |
| `tests/Selection.Tests.ps1`、`tests/Workspace.Tests.ps1`、`tests/Git.Tests.ps1`、`tests/Svn.Tests.ps1` | 選択、保存先、Git、SVN の各条件と失敗対照。テストが作成した一時領域だけを所有 | 0 → 各 100〜180 |
| `README.md` | 設定例、配り方、必要なクライアントと取得元の条件、診断と再取得手順。例を両 VCS で実行する | 0 → 65 |

## 4. 実装計画

1. **入力を検証する。** `System.Text.Json` でキーの重複も検査し、一度読んだ設定から選択する。信頼する取得元とクライアントを使う。URL は資格情報を含まない `file:///` または HTTPS。実証は同じ PC の別フォルダの `file:///`。Git は通常のブランチだけを許す。シェルへ文字列を渡さず、非対話で起動する。単一パスでも文字列の配列として扱い、`ProcessStartInfo.ArgumentList` へ 1 引数ずつ入れる。取得元の認証は既存クライアントに委ねる。ログに秘密や生の通信記録を残さない。
2. **保存先を分ける。** Windows のローカルディスクを対象とする。選択パスは `/` 区切り。絶対指定、空要素、`.`、`..`、管理領域、Windows で表現できない名前・衝突、ルート外への解決を拒否。取得元の一覧から展開した名前にも適用する。選択内のリンク、特殊ファイル、submodule は拒否し、辿らない。保存先は存在する親の下の未作成の 1 ディレクトリ。親の途中の reparse point、取得元と保存先の重なりを拒む。同じ親に一意の作業領域を確保し、各コマンドの作業ディレクトリを明示する。既存作業コピーの環境変数や設定を流用しない。
3. **Git。** [partial clone](https://git-scm.com/docs/git-clone) で転送を絞り、[sparse checkout](https://git-scm.com/docs/git-sparse-checkout) で展開を絞る。
   - `git -c protocol.version=2 ls-remote --exit-code` で対象 `refs/heads/<branch>` の完全 SHA と [fetch の filter 広告](https://git-scm.com/docs/gitprotocol-v2) を確認する。能力の確認は子プロセスだけの `GIT_TRACE_PACKET=1` の受信行をメモリで判定。不明・非対応なら clone 前に終了。
   - `clone --no-local --no-checkout --single-branch --branch <branch> --depth=1 --no-tags --filter=blob:none`。ローカルも URL 経由。対象ブランチと HEAD を照合し、SHA のずれ、filter 無視、想定外の blob があれば展開前に止める。対応が途中で変わる、または広告を守らないサーバーが既に送ったバイトを取り消す保証はない。全量への再試行は禁止。
   - `ls-tree -rz -t` で種類とパスを突合する。選択したパスと必要な管理ファイルを区別し、`[` 等の特殊文字をエスケープした先頭 `/` の規則に変換する。`sparse-checkout set --no-cone --stdin` に渡すのはこの規則だけ。`sparse-checkout check-rules -z` には固定ツリーの全ファイル名を NUL 区切りで渡す。結果が展開予定の集合と一致した場合だけ、ローカルの対象ブランチを checkout する。最初から `--sparse` でルート直下を広く取らない。
   - LFS は選択パスの [smudge](https://github.com/git-lfs/git-lfs/blob/main/docs/man/git-lfs-smudge.adoc) だけを使う。取得済み blob を読み、pointer の oid・size と実ファイルを比較する。実体の欠落、変換のスキップは失敗。`--no-lazy-fetch cat-file --batch-all-objects --batch-check` でローカル blob を列挙し、初期は空、完了時は選択分と管理用（選択した階層と祖先の `.gitattributes`・`.gitignore`、ルートの `.lfsconfig`・`.gitmodules`）の範囲内と確認する。LFS の保存先は今回の `.git/lfs` に限定し、保存された実体の OID 集合が選択した pointer の OID 集合と一致することも確認する。検査自体で未取得 blob を取得しない。
4. **SVN。** [深さを指定した checkout](https://svnbook.red-bean.com/en/1.8/svn.advanced.sparsedirs.html) を使う。`svn info --xml -r HEAD URL@HEAD` の `entry.revision` を N とし、以降の URL は `@N`、操作は `-r N` に固定。`svn info --xml` の `kind` と `svn list --xml -R` の選択フォルダ内の一覧を確認する。`svn proplist --xml -R -r N URL/path@N` を単一ファイルにもフォルダにも適用し、`svn:special` 付きの項目や検査失敗は update 前に拒否する。URL は各要素を UTF-8 で符号化。`svn --version --verbose` で文字コードを確認し、ローカル引数の文字を元に戻せない場合や判別できない場合は該当パスを示して更新前に拒む。`@` を含むローカル名は末尾に `@` を付ける。
   - `svn checkout --depth empty --ignore-externals -r N URL@N WC` の後、WC 内で選択したパスだけを `svn update --parents --set-depth infinity --ignore-externals -r N -- <paths>` に渡す。中間の親は empty。`svn info --xml -R` と `svn status --xml --ignore-externals` で各 URL・版・深さ・状態を確認する。最終変更版 `commit.revision` とは区別する。
5. **照合と公開。** 固定版から導いたファイル集合と管理領域を除く実ファイル集合を、隠しファイルも含めて照合し、作業コピーが clean であることを確認する。全件合致したら同じボリュームで `Directory.Move` により未作成の宛先へ一度で公開する。Move 成功が確定点で、その後にだけ CLI が選択理由・版・件数・保存先と成功を返す（終了 0）。不成立なら不足や衝突があったパスと再試行の方法を示す。失敗時は自分の一時領域だけを回収し、残った場合は場所を示す。中断で残った別の領域には触れない。既存先への `force`、自動 stash、hook 登録、配布通知は行わない。

実装の範囲は §3 の外部ツールだけとする。既存の Framework、ゲーム、asmdef、配布・選択経路、Harness は変更しない。全件取得、既存領域の書き換え、新たな依存や上記の保証変更が必要になったら Phase A に戻す。

## 5. テストとレビュー計画

**経路の試行（2026-12-29、実装前）。** Windows の使い捨てリポジトリで次を確認した。完成した CLI の合否は B・C で別に取る。

- Git 2.56.1.windows.2、Git LFS 3.8.1。filter 対応時は clone と規則設定まで blob 0。展開後 17 個中 6 個（属性 2 個を含む）、LFS は 2 個中 1 個。非対応時は広告に filter が無く、直接 clone すると警告だけで全 17 個を取得した。別の 27 個の対照では空白・日本語・角括弧のパスを選び、展開 6 個に加え、祖先の `.gitignore` 3 個と `.lfsconfig` がローカルに入った。
- Subversion 1.15.0。別フォルダのリポジトリの HEAD が r2 に進んでも指定した 2 フォルダと単一ファイル等を r1 で取得。全 13 entry が r1 で、兄弟と外部参照は無く、編集は modified。不存在の update は終了 0。ファイルが次の版で同名ディレクトリに変わると単純な更新では配下も入った。CP1252 の実行環境では日本語を含むローカル引数が化けた。URL の符号化と、英数字の選択フォルダ内の日本語ファイルの取得は成功。
- §1 の JSON から 3 組を引き、同じ 7 ファイルから Git と SVN の計 6 回とも選択パスと内容が期待に一致した。初回は PowerShell の単一文字列の展開で `town/audio` が 1 文字ずつ別引数になり、SVN は空のまま終了 0。配列に直し、全 6 回を新規保存先で再確認した。Git では LFS 展開を止めても clean だったため、status と別に実体照合を求める。

**B と判定 C の入口。** Windows、PowerShell 7、上のクライアントと `svnadmin` を用意する。差し戻しの起点は変更した行のテスト。判定 C はレビュー済みの同一 head で以下を全て実行する。各行を `pwsh -NoProfile -File tools/SourceAssets/tests/<名前>.Tests.ps1` で呼び、実行件数・各ケースの結果を確認する。実クライアント不足、対象 0 件、skip は未充足。

| 名前 | 条件 | 必須の対照 |
|---|---|---|
| `Selection` | AC1 | 例の 3 組、別名の職種と配置、多段・ダイヤ形依存、重複と親子、明示した付随ファイル、未指定の隣接ファイル、未知・空・循環・重複キーの拒否、plan で副作用なし |
| `Git` | AC2・AC4 | 空の bare origin に固有内容の兄弟・祖先直下・LFS 2 個を置き `uploadpack.allowFilter` を on/off。非対応は clone 呼び出し 0。別の版への移動、パターン誤一致、未展開 pointer、選択ファイルの欠落、余分な LFS 実体だけの混入を拒む。規則の確認前後と取得後の OID、専用 LFS 保存先、実ファイルを取得元と比較 |
| `Svn` | AC3・AC4 | `svnadmin create` で別に作る。選択外の兄弟と externals 用の別素材、版の途中変更、同名ファイルの種類変更、存在しない指定、空白・非 ASCII、単一とフォルダ配下の `svn:special`、競合状態を検査。1 件の指定も 1 つの引数であり、対象外が更新引数・展開結果に無い。前後の一覧、深さ、版、状態を比較 |
| `Workspace` | AC4 | 空の既存先、編集済み・未追跡ファイル、親への脱出・リンク、衝突、途中失敗と再試行。同じ宛先に対する公開をシグナルで競合させ、完成 1 件と敗者の失敗を両方の標準出力と終了値で確認。待機時間に頼らない |

- 両 VCS の正例は同じ素材で §1 の 3 組を別の空の環境から実行。期待は fixture 作成時のパスと元データから導き、ツールが返す計画を正解にしない。改行変換を避けたバイナリのサイズと内容、選択外の固有実体の不在、公開後の編集による status の変化も確認する。
- B の動作確認は README の例を同じローカル fixture で両 VCS 各 1 回。判定 C は B とは別の担当。実行版、コマンド、終了値、事前の一覧と版、取得後の実ファイル・VCS の観測を同一 PC の Evidence として引き継ぎ、原記録を表と直接照合する。専用の照合 script・高コスト証拠・人間の目視・誤実装の patch・offline .NET の群・Unity 実行はなし。各テスト 1 回、計 10 分見込み。15 分以上の実行は予定しない。
- 機械検査は `pwsh tools/docs-audit.ps1` と `pwsh tools/contract-audit.ps1`。全回帰ゲートは流さない。独立レビューと証拠の監査は normal のため省略する計画。
- A0/A1 主担当は Codex / GPT-6 / OpenAI。SVN の疎通は同系列の別 session。

### 5.1 A2 の独立レビューと A3 の採否

- revision 1・2 の採否は[旧案の記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/c37480e1e1c32e47708deb5ff3500d03862f5f2f/docs/handoff/PIN_WRITER_AND_HOOK.md#51-a2-の独立レビューと-a3-の採否)に残す。目的が変わったため旧案のレビュー結果を今回へ流用しない。
- 目的レビュー（原文 SHA-256 `b28969f3a205c4b6431b0a38d6b2ae4dc1fb926a1791b8ea7afd5cd5bbd3521c`）は目的と利用者だけを入力。職種別の定義、関連ファイル、両 VCS の一致、取得漏れの通知、編集保護を採用した。依存の指定はチームが担い、制作担当者の個別指定、先に全件取得する方法、自動削除を除いた。
- アーキテクチャレビューは clean detached base `bc767eddf96177868c8837597b5373277e96b2a6` と固定 copy SHA-256 `5cf5d439d59127b575e819c891eafdbc49f1ee0c92951972547dcef1216ac629` を照合。通常ファイルと見分けられない SVN 特殊属性の事前検査、公開に勝った側だけの成功表示、余分な LFS 実体の検出を採用。既存の I1〜I3 を検査する手順を具体化し、責務と目的は維持した。
- A2 は各々別 session の Codex / GPT-6 / OpenAI。所見は共有せず、A3 統合は主担当。同系列の共通の盲点はあり得る。同じアーキテクチャ担当が固定 copy `24f3f355397ad170f2006468788d0416945360e04260cf94ff021b371377ba55` の修正差分で 3 件の反映と新しい阻害なしを確認。外部計画レビューの対象と結果は [Draft PR #384](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/384) で管理する。

## 6. Phase B 実装結果

- 未着手。動作確認は未実施。

## 7. Phase C

- 発見: 未実施
- 判定: 未実施
- 全回帰ゲート: 流さない

## 8. Phase C'

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

- 未着手。保存・引渡し・後始末は未実施。
