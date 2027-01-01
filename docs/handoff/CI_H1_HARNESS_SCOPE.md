# CI-H1 Harness 実行範囲の正常化

## 0. 状態と参照

- type: implementation
- status: Phase D / 作業中（正式な発見 C・独立レビュー・判定 C・証拠の監査は、owner の例外承認で省略）
- branch: `codex/ci-h1-harness-scope`
- implementation base commit: `0f754968f927cfcc495e018b7204e6ab45b34bf3`
- implementation head commit: `4c613d306b47e57cc9d0a3bfcebfa60a17f3f74d`
- risk: high
- owner: root
- created: 2027-01-01（base の作業日）
- expires: CI-H1 の統合・harvest 時
- harvest to: [Harness README の Offline checks 節](../../tools/Harness/README.md#offline-checks-の-harness-入力) と PR
- 記録方式: tracked HANDOFF。Cloud の Workflow task 開始は `store-root-unavailable`。Artifact Storage 取得・配布は未確認。Phase A のレビュー入力は同じ Cloud の固定 Git checkout と固定 copy。
- 凍結記録: revision 1。依頼の「人間の判断が必要な事項がなければそのまま Phase B に進んでよい」を適用。目的と受け入れ境界は依頼の範囲内で確定した。追加の裁定事項なし。
- 引継ぎ票: 発見 C と独立レビューの担当。A3 凍結版、実装の完全差分、§6 の結果を確認する。証拠監査では発見 C の所見を受け取らない。

## 1. 目的と対象外

- 目的: Offline checks で、Harness の検証能力を維持しながら、Harness に影響しない PR と develop push で約15分の Harness ジョブを省く。
- 利用者: PR の起草者、レビュー担当、develop の統合担当。
- 入力: 起草者の通常の Git 変更、判定器が使う PR merge commit の両親または push の before。入力を変えるときだけ担当が依存を宣言し、監査後に digest 更新をレビューへ出す。スキップを指示するユーザー入力は設けない。
- 対象外: CI-H2、テストの削減・高速化、ScenarioDriver 等のリファクタリング、Unity 実機、全回帰ゲート、CI 全体の設計。他の検査の選択は既存契約を使う。

### 原因調査

`-PrintHarnessDigest` を各版の PowerShell 実装と Git tree で実行した。最後の正常な develop は #409 の統合 `055f721b`。承認値と実測値は `bb82a31dfbc27cfcf8c882ace61cfcbecdc34dc8722b87c844152635517db011`。この値は `49678541` で登録され、`cf723842^` でも一致した。`cf723842` の変更で `tools/*.ps1` に該当する `tools/unit-closure.ps1` が入力に加わり、実測は `8b6c677c92107f3f1a013af036db195b930c0d447beaa3ca429900740dd91309` へ変わった。#404 の統合 `37d019ab` で develop に入った。`055f721b` から `37d019ab` への `tools/`、workflow、属性・ignore 設定の差分にある Harness 入力はこの追加1件。現 develop `0f754968` でも同値で、scope は `mismatch` と Harness 選択を出した。

#369 の契約は、監査後に検査コードが新しい repo 入力を読み始めると、その変更が統合された後も再監査まで Harness を走らせるもの。#416 と #418 は承認値の更新が無いためこの保護が発動した。Git の merge pair と Actions の観測を照合する。対象ジョブは #409 が [skip](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52931913630/job/163876735661)、#416 が [15分38秒](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53072613714/job/164343500243)、#418 が [15分35秒](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53077207594/job/164358347183)。値は `gh pr checks` が返すジョブ開始から完了までの経過時間。

### 実入力の棚卸し

| 入力・経路 | 判断 |
|---|---|
| `offline-checks.yml` が直接起動する Harness 内の 11 suite と `contract-audit.tests.ps1` | `tools/Harness/**/*` とルートの audit テストを維持。テストから `contract-audit.ps1` と `path-budget.json` を読む。contract-audit の本番 repo 全体の検査は workflow の独立した常時 `audit` が担当し、Harness の contract-audit テストは一時 Git fixture を対象にする。 |
| Harness の module、dot-source、watcher、ledger、runner、store | `tools/Harness/**/*`、`tools/run-tests.ps1`、`tools/harness.ps1`。`Workflow/tests/StoreRootTestSupport.ps1` の dot-source と `Workflow/WindowsStoreRoot.psm1` の import からストア OS 層へ達するため、`tools/Workflow/**/*` を保守的に維持。`docs-audit.ps1` は local adapter の入口として維持。 |
| `ScenarioDriver.Tests.ps1` が起動または AST 解析するルートの driver | `s42-player-overlay.ps1`、`s43a-local-origin.ps1`、`s43b-lan-origin.ps1`、`s43b2-lan-cross-machine.ps1`、`s43b3-eol-fingerprint.ps1`、`s43b4-lan-outage.ps1`、`s43c-acquire-triggers.ps1`、`s43d-base-selection.ps1`、`s5e-git-content.ps1` を明示。動的な checkout root から読む `s43b-lan-server.ps1`、`content-acquire-request.ps1` と `unity-editor.cmd` → `unity-editor.ps1` も依存として採る。 |
| checkout の設定、条件付き子プロセス、patch とデータ | Git checkout の `.gitattributes`、`.lfsconfig`、`.gitmodules`、既存の `.gitignore` を維持。`ProjectVersion.txt` は runner の製品版選択に使うため既存の監視を維持する。runner の offline fixture は同名ファイルを生成する。ScenarioDriver の patch はテスト内で生成するが、保守的に driver が参照する `PlayerOverlayEdits/**/*.patch` を含める。s5e が子 pwsh と Git archive で使う `tools/ContentPin/**/*` も保守的に含める。 |
| 実機・製品データと他ツール | offline の実行経路は fake runner、fake CLI、一時 Git fixture、dry-run を使う。DebugStudio の capture と Unity の製品コードを動かすのは別の実機経路。Artifact Storage の実ストアや成果物を使う gate も別経路。`unit-closure.ps1` は単位の C# 依存を検査し、`UnityProcess.psm1` を利用する。workflow と Harness の suite、driver から当該ツールを呼ぶ箇所はない。 |
| 選択と監視ルール | workflow、`offline-test-scope.ps1`、`offline-test-inputs.ps1`、`offline-test-scope.tests.ps1` を明示。manifest 自身の変更は既存の shared 条件で全選択。ハッシュには自己参照を避けて Harness 宣言だけを含める。 |

## 2. 意思決定と受け入れ境界

- 問い: 実際の CI 入力を監視して、新規依存を監査するまでの保護を保ったまま、無関係な後続変更を省略できるか。
- 不変条件: 入力の変更と判定不能時に Harness が欠けない。ルール変更も検出する。観測する経路は PR の merge 第1親、push before、不正 SHA、rename 両端、宣言外の新しい読み込み、実入力の Git mode、入力未登録・不一致・算出不能。workflow と出力契約、.NET と Analyzer の選択は既存のまま比較する。
- 成立条件: 新しいレビュー済み基準からの無関係な追加・更新で digest が一致し Harness をスキップする。比較値と比較対象の差分をレビュー担当が読み取り専用で取得できる。
- 判定: 次節の選択結果と受け入れテストが揃い、必須条件に反する未解決指摘が無ければ GO。確認できない必須証拠があれば保留。
- CI-H2 の実行時間短縮と、統合後の実 run における省略率の測定は後続へ送る。今回の変更組は同じ判定境界と保守運用を扱うため一つのスライスとする。
- A3 後の例外承認: owner、2027-01-01T04:46Z。`risk: high` で必須の、正式な発見 C・独立レビュー・判定 C・証拠の監査を省いてマージ準備へ進む。置き換える条件は、§4 の 3 と §5 の「判定担当が CLI 出力を期待と直接照合する」工程。受け入れ条件そのものは変えない。owner には、この PC での検証を勧めたうえで、誤りがあれば必要な Harness の検査が気付かれずに省かれうる事、過去 PR の再現は Cloud での確認だけになる事を示した。
- 人間の価値判断を要する未決事項なし。

## 3. 責務マップと方式の選択

| 案 | 採否と理由 |
|---|---|
| 広い glob を維持して値を再登録 | 一時復旧には使える。別用途の root スクリプトの変更でも digest がずれ続けるので、実行頻度の問題は残る。 |
| 実依存の明示宣言と既存の digest | 採用。既存の manifest と照合器で済む。専用ディレクトリの追加を自動監視し、ルート共有スクリプトと外部入力は列挙する。新しい依存を読む変更は既存の reader・test・workflow のいずれかを変えるので未更新 digest が後続差分も全実行へ送る。解決不能な動的な読取りが入る場合は digest の登録を見送り、全実行を続ける。 |
| 無関係なツールを別ディレクトリへ移す | 既存の呼び出し・文書・利用者の path の変更が必要で、CI の分類と他ツールの配置を結び付ける。今回は見送る。 |
| AST 解析などで依存を自動発見する | PowerShell の変数・子プロセス・Git による入力を完全に追えず、別の判定器の保守が増える。今回は見送る。 |

- `tools/offline-test-matrix.json`（53 行から約 70 行）は CI が所有する入力宣言と承認値。特定ファイルの除外ルールを作らない。
- `tools/offline-test-scope.ps1`（314 行、追加約 15 行）は従来の Git tree inventory から診断用 JSON を読み出し、summary の mismatch で承認値と計算値を示す。診断は `-PrintHarnessInputs`。`-PrintHarnessDigest` の単一行出力は維持。CI はパス台帳を保存しない。既知の監査済み Git ref と対象 ref の同じ順序の inventory を比較する。基準側の計算値が承認値に一致することを先に確認する。
- `tools/offline-test-scope.tests.ps1`（約 675 行、追加約 45 行）は既存 fixture と selector の検査を所有する。実宣言での正負のルーティングと、小さな独立 Git fixture による時系列・再承認を同じテスト境界で確認するため既存ファイルに置く。既存の行数警報は責務を増やさない範囲で受け入れる。
- `tools/Harness/README.md` の既存節を更新する。状態は Git と人が承認する manifest が所有する。Harness の再帰 glob は `/**/*` を使う。既存 matcher の末尾 `/**` は LF を含む Git path を見落とすため、他の選択の matcher を維持しながら Harness の入力を捕捉する。新規の保管・自動更新・ランナー・Workflow の変更は不要。

## 4. 実装計画

1. manifest の宣言と診断、恒久テスト、保守手順を変更する。既存のマッチ条件、shared 条件、出力と workflow を維持する。
2. 入力差分を監査してコミットした tree から再計算し、承認値をレビューへ出す。Phase B で監査から漏れた読取りを発見したら本表に戻す。
3. B の出口で PR へ固定版を push。発見 C と独立レビューを終えてから、別 session で判定 C を行う。C' の証拠監査には C の所見を渡さない。

## 5. テストとレビュー計画

| 条件 | 期待と観測経路 |
|---|---|
| Runtime C# のみ、DebugStudio のみ、通常の文書 | Harness skip。修正後の一致する Git base から各子 commit を作り、出力を見る。Runtime の例は InputSystem で従来の .NET 1 枠を選ぶ。 |
| 無関係なルート `.ps1`・`.psm1` の追加と更新 | Harness skip。既存 `unit-closure.ps1` の変更と、別名の新規追加を分ける。 |
| Harness 本体、suite、共有 runner、間接依存（LAN server または Workflow store support） | run。各 path への後続変更で確認する。実 Git で不一致になる経路とは別に、一致する inventory を用いた変更 path の選択も検査する。 |
| 入力削除と入力→範囲外への rename | run。実 Git の digest 変化と、Git 比較で消えた旧 path が見えることを別々に確認する。読み手の fixture はルートの `tools/driver.ps1` を明示宣言する。 |
| workflow、manifest、scope の変更 | Harness、他の .NET 全枠、Analyzer を選択。digest を再登録した head でも shared 差分で選ぶ。 |
| digest 一致・不一致・未登録・算出不能 | 正常一致かつ無関係な差分でのみ skip。実 Git の不正モードまたは非 UTF-8 path も fixture で観測する。比較差分を取得できる状態のまま digest 算出不能になるケースを含める。Harness ディレクトリ中の LF を含む合法な Git path を synthetic tree で確認する。新しい読取りを導入した後、外部入力単体を変更しても未登録ではなく mismatch が残る。監査後に登録した外部入力の変更でも run。 |
| diff 不可、関係する変更と無関係な変更の混在 | 前者は全ジョブを選択。後者は Harness を選択。正常な空 diff は skip。checkout SHA を照合できないときは既存どおり scope がエラー終了し、成功した全選択と区別する。 |
| 比較診断 | Git rule・path・mode・object id の決定的な出力。登録値と計算値の表示。CI の 3 出力と check 名の契約を既存 suite で検証。 |
| 実 PR replay | #409、#416、#418 の Actions merge SHA と第1親で旧版を評価。各 PR ごとに当時の第1親へ CI-H1 の selector と入力宣言を重ねて一致する比較親を作り、当時の実 diff を載せた第2親から merge HEAD を作る。旧版と同じ path・状態の差分であることを Git の raw diff で照合。期待は Harness が #409 skip→skip、#416 と #418 run→skip、.NET が #409 と #416 は0枠、#418 は InputSystem の1枠、Analyzer は全て skip。 |

- 起点と判定必須: `pwsh -NoProfile -File tools/offline-test-scope.tests.ps1` 全体と上表の Git replay。判定担当が実際の CLI 出力を各条件の期待と直接照合する。生の観測と公開可能な要約を区別する。追加の照合 script・高コスト証拠・Unity 実機はなし。ローカルの selector 一巡は 5 分以内。実 PR の通常 CI での Windows Harness 実行は約 15–16 分を見込む。
- 機械検査: `tools/docs-audit.ps1`、`tools/contract-audit.ps1 -BaseRef origin/develop`、`git diff --check`。全回帰ゲートは流さない。
- 現地での技術検証: 同じ Cloud 環境の detached checkout と PowerShell 7.5.5 を使い、判定担当が CLI の終了値、scope 出力、Git の比較元・対象・raw tree diff、suite 結果を保全する。証拠監査は同じ固定入力・生出力を別 session で照合し、判定所見は入力から外す。対応 Windows host への Artifact Storage 引渡しは未確認のまま記録する。
- A0/A1 担当: Codex（GPT-6 / OpenAI）。同系列の別 session で A2、C' を確認する場合は共通の盲点があり得る。

### 5.1 A2 と A3

- アーキテクチャ・テスト計画レビューは Codex（GPT-6 / OpenAI）の別 session。固定 base は §0、HANDOFF の SHA-256 は `4e3281243c8c37da2bcec9a5c77e93264fb052a46547dcac88d2b392318eea71`。採用した指摘は、過去 PR ごとの比較親と raw diff の照合、一致時の path 判定と古い digest の後続判定の仮説分離、root reader の明示宣言とエラー経路の区別。ProjectVersion の fixture 説明を訂正した。
- 目的レビューは Codex（GPT-6 / OpenAI）の別 session。原文 SHA-256 は `6f3a298a75ceb5bcfe6bc7f9386dcca00ebb62e5491287a8b30ed2b5706b1460`。追加の起草者操作・通知経路・承認スイッチは不要という判断を採用。
- A0 からの代替案レビューは Codex（GPT-6 / OpenAI）の別 session。実依存の明示宣言と既存照合を推奨。Git path の LF の指摘を採用。ContentPin は今回 dry-run 中に実起動されないため、宣言の余裕として明記して残す。旧版のホストログと新基準の replay を区別する。
- 各レビューは別入力または同時点の固定版を読み、相互の所見を受け取らなかった。同系列のため共通の盲点はあり得る。
- Draft PR #423 の公開計画 `bafeecff` を別 session がレビューし、A2 の反映を確認した。技術検証の固定入力と Artifact Storage の未確認事項を追記した。
- A3 時点で develop は #421 の `edfa28ad` に進んだ。差分は文書と Unity Editor の Content build code・tests。Harness の入力と offline selector に変更が無く、Git の自動統合も成立するため、調査の固定基点を維持し、PR の merge 結果を検証する。

## 6. Phase B

- 実装: `harness.inputs` の汎用 root glob を明示した依存パスへ置換し、既存の安全側判定を維持した。診断用一覧と mismatch の値の表示、保守手順、退行テストを追加。登録値は変更後の Git tree から計算し、診断一覧をレビューしたうえで manifest に記録した。
- 担当・モデル: Codex（GPT-6 / OpenAI）。検証対象は selector の CLI。Unity 実操作の動作確認は対象なし。
- 実装時の検査: scope suite 499 assertions 成功。contract-audit 0 errors・0 warnings、docs-audit 0 errors・既存の harvest 警告7件。初回 Windows Actions の scope suite で Git index 経由の改行名が生成できなかった。既存の `mktree` fixture を再利用し、対象名が実際に差分へ入ることを別途検証するよう修正した。

## 7. Phase C

省略（owner の例外承認。§2）。PASS・GO とは扱わない。代わりに在る物は次のとおり。

- implementation head の CI は全 23 チェックが成功した。Windows の `audit` は scope suite を含む。
- Cloud の別 session（実装と同系列のモデル）が、差分・観測出力・過去 PR の再現を照合し、阻害の指摘は無かった。証拠を Artifact Storage から取得できないため assist である。
- PR 本文と HANDOFF を読んだうえでのレビューが 1 件あり、指摘 1 件（Windows の fixture）は implementation head で解消した。
- マージ準備の担当が、implementation head と develop `736b9205` を手元で試しに統合した tree で Harness の比較値を計算し、承認値と一致する事を確かめた。

確かめていない事: 過去 PR の再現の Windows での実行、統合後の省略率。

## 8. Phase C'

省略（owner の例外承認。§2）。PASS とは扱わない。

## 9. Phase D

- harvest: 入力の宣言・比較・承認の手順は Harness README の Offline checks 節に在る。追加で移す物は無い。
- 正式な判定の証拠 bundle は作っていないので、Artifact Storage へ保存する物は無い。Workflow task は未登録で、終了の操作も無い。
