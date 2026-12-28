# Offline checks の実行範囲を入力に合わせる

## 0. メタデータ

- type: `slice`
- status: `C` #367 後の統合差分を再照合
- branch: `codex/offline-check-scope`。PR の base は `develop`
- implementation base commit: `7fd2012b1faf591d4f2ae08b8125248f23769117`（#367 merge）
- implementation head commit: この票を含む commit
- risk: `normal`（製品・公開 API の変更なし。CI の検査漏れは不変条件として重点レビューする）
- owner: root。created: 2026-12-28。expires: 2027-02-28
- harvest 先: workflow のコメント、[SceneKernel の README](../../tools/SceneKernelOfflineTests/README.md)、[Harness README](../../tools/Harness/README.md) の既存 CI 説明、[flow.md](../../.agents/skills/osm-workflow/references/flow.md) の T0 行
- Phase A snapshot: revision 6。凍結 commit `158c8a4d54a29fd70aa0165dac240366888ae360` の HANDOFF §0〜§5 を Git blob で確認し、この PC の固定コピーも同一 blob と照合済み。Phase B result は implementation head と §6。旧 head の判定証拠はローカル保存・受け取り確認済み。この票の head の判定証拠は未生成。C′ は risk normal のため省略。
- 引継ぎ票: 次担当は発見 C と判定 C。凍結元は revision 6。§6 の外部実装レビュー対応の差分と、ローカル・隔離 push の証拠への影響を照合する。

- 凍結記録: owner は 2026-12-28 に「そのあとで凍結頼む」と指示。Harness 復旧の担当・きっかけ・発見方法と統合後の省略率測定を反映した revision 6 を凍結する。直前に提示した検証専用 Draft PR 1件に限り `develop` 以外の base を認める。既存の pr-base 検査を適用し、検証用 PR はマージせず証拠取得後に閉じる。製品・実装 PR の base は `develop`。

## 1. 目的と対象外

- 目的: GitHub Actions の Offline checks で、PR または統合先への push の変更が入力に影響する検査を実行する。必要な検査の実行と結果の確認を保証し、無関係な検査による待ち時間とランナー消費を減らす。
- 利用者: PR を更新する担当者、CI の結果を確認してマージを判断する保守担当者。
- UC: 担当者は従来どおり PR を作成・更新し、保守担当者は CI の結論と選別理由を読む。変更ファイル・対象検査・既存の SceneKernel 群は Git とリポジトリの宣言から機械が決める。ラベル、手入力 filter、skip 指示は加えない。新しい OfflineTests は既存の配置規約で作れば最初から検査される。絞り込みを有効にする開発者だけが、レビュー済みの実行時入力を宣言する。
- 対象外: Unity Runtime・asset・Unity test、既存の test assertion・コマンド・timeout・群・`k2a-wide`・全回帰ゲートの検証内容と品質基準、外部依存・runner の定期監視、GitHub 設定の更新、ワークフローの分割、検査内の個別テスト選別、PR の retarget 時の再起動。

### 現状と計測

| ワークフロー / ジョブ | 起動・入力・現状 |
| --- | --- |
| Offline checks / audit | PR の opened・synchronize・reopened、`develop`/`main` への push。path filter なし。常時。contract-audit は基点と差分、C# と checkout 全体の path 予算、関連設定・モジュール。docs-audit は文書、リンク先、HANDOFF、追跡ファイル一覧を読む。両方とも常時維持 |
| Offline checks / offline-test-scope | 同じ起動条件。常時。checkout、Git 差分、`offline-test-matrix.json`、6 project の csproj。PR の merge commit 対第1親、push 対 `before`。対象は既存 trigger で発行された run。base の retarget (`edited`) や base の前進だけでは Offline checks の新しい run は作られず、対象 head に次の更新が必要 |
| Offline checks / dotnet-offline-tests | Windows、net8.0 が対象、setup-dotnet は `8.0.x`。最大16枠。SceneKernel 11枠は入力依存、残り5枠は常時。既存の timeout 30分と `--group` を維持 |
| Offline checks / unity-null-analyzer | Windows、常時、`tools/UnityNullAnalyzer/verify.ps1`。指定 SDK、locked restore、Release build、LFS から得る配布 DLL と再ビルドの byte 比較、DLL.meta の importer、compile probes |
| Offline checks / harness-tests | Windows、常時。Harness・contract-audit・scope のテストと、Unity gate・observation・runner、scenario base・driver・Unity/Editor、watcher・slot・regression timing の各 offline suite。Unity を実起動するテストは対象外 |
| DebugStudio / test | Windows、PR と統合先 push、対象 path filter あり。DebugStudio、protocol/open generator、Unity DebugSocket、LogEnvelopeV1、golden contract、workflow。#365 では不発。共通 SDK/config を含む filter の完全性と、将来 required にした場合の Pending は別の点検対象 |
| PR base / pr-base | PR の opened・synchronize・reopened・edited。checkout なし、`github.base_ref == develop`。#365 では同一 head に3回。本文編集でも発火するが、base 変更だけ検査を更新する役目がある。edited の action payload で base の変更を識別できるかと、同名 skipped 結論で失敗を覆わないことを確認できる場合に限り別件で検討 |
| CodeQL / Analyze (actions/csharp/python) ほか | checked-in workflow なし。default setup API は configured・weekly・3言語。#365 の Markdown だけでも3解析（40秒、3分16秒、50秒）。path 選別には default setup の運用変更が要るため別件。CodeQL の結論も設定もこのスライスでは扱わない |

公開 API で確認した develop 有効 ruleset は削除・非 fast-forward の禁止、PR 経由・CODEOWNERS review と帰属不明変更への追加承認を要求、通常の required approval count は0、merge/squash/rebase を許可。自動マージは無効。classic protection は 404、required status check の rule は未登録、追跡 CODEOWNERS は見つからず。権限の範囲内の確認。PR base は専用 check が実施する。将来 required にするなら、動的 matrix 枠や scope 単体ではなく、選択した全 job の成功と 0 件を判定する固定名の集約 check が必要（#362 D3）。

[#362](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/362) と [HANDOFF](OFFLINE_TEST_SCOPE.md) の経緯。初期版は全プロジェクトを絞ったが、2巡目 P1 で4 project の実行時読み込みが csproj から落ちることが判明。revision 3 は5枠（各約30〜45秒）を常時に戻し、手書き path の保守と並列の軽い枠の削減を見送った。Harness は入力の求め方が別、analyzer と audit も対象外。最終版は glob の境界と `.gitattributes`、SceneKernel の root 探索を修正。I/O 見張りの網羅性と、matrix 全体の 0 件は残った。本件では Harness の待ちと併せて、宣言する実行時の入力を検査で確認した上で絞る。

### 入力の根拠

OfflineTests は現在6つとも SDK-style Exe net8.0、独自 import・ProjectReference・package 参照・tracked lock/別 data ファイルなし。合計71個の Compile Include 要素。csproj 自身、既定のローカルソースとデータ、各 Include の宛先を対象にし、Link は論理名として扱う。手元の .NET SDK 8.0.302 と 10.0.401 で `MSBuild -property:Configuration=Release -getItem:Compile,ProjectReference,Content,EmbeddedResource` により6 project を評価し、結果は一致。SceneKernel は Compile 34件（リンク23件）。6件とも ProjectReference、Content、EmbeddedResource は0件。

| project | csproj が参照する外部入力 | 実行時に repo から追加で読むもの |
| --- | --- | --- |
| ScriptCommandOfflineTests | Runtime/ScriptSystem、Foundation/UpdateSystem/Contracts、SampleGame/OutGame/HpGauge の指定ソース（17要素） | 確認できた repo 入力なし |
| InputSystemOfflineTests | Runtime/InputSystem、Runtime/SceneSystem の状態等、Runtime/UpdateSystem/Layers（15要素） | InputSystem 直下の全 `.cs`、`unity/Assets/InputSystem_Actions.inputactions`（root 探索も同ファイル）。InputManager と InputActionAssetReader を含む |
| ContentResolutionOfflineTests | Runtime/ContentResolution/Core の指定ソース（24要素） | Core 以下すべての `.cs`。直下のソース内容と、下位ディレクトリにソースが存在しないことも検査 |
| SoundSystemOfflineTests | Runtime/SoundSystem の指定ソース（9要素） | SoundSystem 直下の全 `.cs` と root マーカー。ISoundBackend、UnitySoundBackend を含む |
| DebugCommandOfflineTests | Runtime/DebugCommands の指定ソース（2要素） | DebugCommands 直下の全 `.cs`。root 探索は DebugCommandCatalog.cs |
| SceneKernelOfflineTests | SceneState.cs、SceneLifecycleManager.cs、Kernel 直下と KernelComparison/Core 直下の `.cs`（4要素） | `gen-sync` は Compile glob 内の GeneratedCases.cs を読み、root 探索は自分の csproj。どちらも既に入力 |

Analyzer は `tools/UnityNullAnalyzer/**`（2つの csproj、親への ProjectReference、ロック、global.json、probe、検証スクリプト）、DLL と DLL.meta、祖先のビルド設定と checkout 設定。compile probe の被験 C# は Tests 内で用意し、Unity の Runtime ソースを走査しない。verify-unity.ps1 と patch はこの job の実行経路外だが、同ディレクトリのため保守的に含める。

Harness の選別に使う入力集合は `tools/Harness/**`（テスト・adapter・module・watch/timing）、`tools/Workflow/**`（WindowsStoreRoot と fixture 支援）、`tools/` 直下の `*.ps1` と `*.psm1`（harness/run-tests、contract-audit とそのテスト、s42/s43 系 driver）、`tools/path-budget.json`、root `.gitignore`、`unity/ProjectSettings/ProjectVersion.txt`、Offline checks の workflow と checkout 設定。driver の外部入力が増えた時はこの集合に明示追加する。この入力集合で初回監査を行い、実 checkout の入力漏れを確認する。実 ProjectVersion は fixture で合成する経路もあるため保守的に含める。LocalChecks が実作業で起動する Artifact の子テストはこの CI step の実行経路に含まれない。Watcher の fake runner は実 checkout の `unity` をプロセス同一性の引数に使い、そこでファイルを読まない。scope suite は独立した常時の audit へ移す。

## 2. 意思決定と受け入れ境界

このスライスが答える問いは、同じ Offline checks の中で入力に応じて起動を減らし、必要な検査の実行と失敗報告を保てるか。

### 不変条件

1. 入力に影響する PR/push では、対応する既存検査の全枠を流す。危険経路は csproj 外の読み込み、共有リンク、構成追加後の次の PR、rename 元の消失、PR の最後の docs-only commit、shallow checkout。未解釈の build/実行時入力を scope に使わない。
2. 既存の発火契機で audit/scope は常に実行される。判定不能な差分は全実行。判定器が壊れて有効な出力を作れない場合は scope を失敗させ、workflow 結論も失敗とする。破損・取消・意図した0件を同一視しない。
3. 既存のコマンド、群、テスト内容、監査、全回帰ゲートを維持する。動的な matrix 行の名前は既存と同じ。required 設定は変更しない。

### 成立条件と判定表

audit + scope は全行で実行する。表は現状で既知の入力が変更された場合の追加ジョブ。

| 条件・代表例 | 追加実行 |
| --- | --- |
| #365 の Markdown 2ファイル、#366 の通常設計文書、空差分 | 0 |
| InputManager.cs または inputactions | InputSystem |
| UnitySoundBackend.cs | SoundSystem |
| ContentResolution/Core 配下の新規/削除 `.cs`（下位を含む） | ContentResolution |
| Runtime/DebugCommands 直下の `.cs` | DebugCommand |
| SampleGame/OutGame/HpGauge/HpGaugeScriptProgram.cs | ScriptCommand |
| Runtime/SceneSystem/Kernel 直下の `.cs`、生成台本 | SceneKernel 11群 |
| SceneState.cs | SceneKernel 11群 + InputSystem |
| Input と Sound の同時変更 | 両 project |
| Kernel 直下の `.cs.meta`、未リンクの下位 `.cs`、VfxSystem の C# | 0（SceneKernel の既存判定） |
| project のテスト・csproj・ローカルデータ | 当該 project、他 project も入力に持つならその枠 |
| Harness module、scenario driver、Workflow/store support、path 予算 | Harness。レビュー済みの入力と不一致の間は、次の PR の差分が文書のみでも Harness を実行 |
| analyzer ソース・probe・SDK lock・配布 DLL/meta | Analyzer |
| Offline checks workflow、判定器・そのテスト・manifest、shared build/checkout 入力、差分不明 | 対象全ジョブ |
| 既存 csproj の未対応構文・新規 project の実行時依存が未レビュー | 当該 project の全枠を常時 |
| 既知の宣言が不正・検査 inventory を確定できない | scope をエラーにし、全体の成功を拒否 |

### 設計

- `offline-test-scope.ps1` の path 正規化、glob、matrix を再利用し、比較に使った SHA、ヒットした入力、強制実行理由、選択なしを log / job summary に出す。JSON は .NET matrix と件数、Analyzer/Harness は個別の文字列出力 `true` / `false` を返す。scope 内の必須 step が実際の step output を検証する。scope 成功時、Analyzer/Harness は各出力が明示的に `false` の場合だけ省略（`!= 'false'`）。step 後の job output 欠落でも対象は走る。Matrix は必須の JSON を job-if で直接評価して件数を見てから展開する。JSON が job output で欠落した場合は評価失敗で、正常な空配列として扱わない。scope の失敗は workflow の失敗となる。job output の名前と consumer の参照は契約テストで照合する。
- scope は checkout・選別・実出力検証に限り、Ubuntu・timeout 5分を維持する。scope suite は常時の Windows `audit` の末尾で独立 step として実行（step timeout 5分、audit の job timeout は20分を維持）。checkout step に ID を付け、suite に `!cancelled() && steps.checkout.outcome == 'success'` を設定する。先行 audit が失敗しても、checkout が成功していれば suite を実行し、先行失敗も run に残す。audit を Analyzer/Harness/.NET の `needs` に含めない。suite の失敗は workflow に反映し、成功済みの scope が選んだ他の検査は実行される。job を増やさず、T0 の証拠には対象 SHA の Offline checks run と、実際に流れた job の結論を使う。現行 ruleset に required check は無く、将来 required 化する場合は選択結果と実行結果を照合する固定名の集約を追加する。
- project 発見は scope が行う。追跡された `tools/<Name>OfflineTests/<Name>OfflineTests.csproj` が規約。例外配置の `*OfflineTests.csproj` や重複名は明示エラー。manifest は既存 SceneKernel の特別な group と、絞り込みを許可する project の runtime inputs（空も明示）だけ。未登録は単一の無指定 group で自動追加し、常時実行。明示済み project の消失や無効設定は黙って捨てず失敗、削除・改名時は同じ PR で宣言を更新。project/group の文字制約、case を区別しない規約名の衝突、行の重複、matrix 最大数を検証。SceneKernel の既存11群と無指定/k2a-wide の不在を manifest から独立したテストの期待集合で照合する。workflow のコマンドは同じ argv を安全に渡す。
- csproj は確認済みの SDK と文字列パスの Include/Update を読む。両属性があれば和集合、安全に除く証拠が無い Exclude/Remove は差し引かない。条件付きの静的パスは全分岐の和、任意の Target・Import・SDK 差替え・外部 ProjectReference・未対応 glob/項目は当該 project 常時。`ApplicationIcon` のように静的文字列でも別ファイルを指す PropertyGroup の属性があるため、現状の入力を増やさない既知の property だけを許可する。新規の SDK、ビルドに入り込む package/analyzer は、入力を監査するまでは当該 job 常時。Analyzer のプロジェクト群に限って監査済みの Roslyn 4.8.0 と既知の参照を許可する。現在の OfflineTests には ProjectReference が無いため独自の再帰 MSBuild を書かない。Analyzer の既知の2 project は同一 root 内の既知 ProjectReference を覆い、外に出る参照や解析不能な形は Analyzer 常時。空文字/絶対/外部参照や Windows glob の不確実な形を除外の根拠に使わない。project root は docs 以外を広めに拾い、明示した Markdown データと runtime データは別に拾う。
- shared config の追加・編集・削除を拾うだけで終えない。repo と tools の祖先で MSBuild/restore が読む設定・response file の候補を inventory と差分の両方で検査。実在するカスタム props/targets/response file が入力を追加しうる場合は次の PR でも影響 job を常時。MSBuild の暗黙 import である `<project>.csproj.user` も、追跡されて存在する間は当該 project/Analyzer を常時とし、追加・削除・編集も入力にする。global.json、NuGet.config、Directory.Packages.props、SDK 設定、ロックは作用範囲を確認し、安全な上限で拾う。Roslyn は物理 Compile パスの祖先からも `.editorconfig` を発見するので、`.editorconfig` と `.globalconfig` の差分は配置を問わず全 .NET 枠・Analyzer を流す。`.lfsconfig` と `.gitmodules` は checkout/LFS の共通入力に含める。外部 SDK/runner/feed の変化だけをトリガーにする保証は無い。
- runtime I/O の宣言は compile inputs と同じ matcher で統合。空宣言の ScriptCommand を含む絞り込み対象全6件のローカル C# とリンクソースを、always-run のテストで見張る。既存の正規表現を型ベースの I/O 検知と読込・探索ルートの確認へ拡張。各宣言の正例、過不足の負例、新しい I/O 呼び出しや root の変更を fixture で検出する。I/O のヒューリスティックは将来の任意の C# 動作を証明しない。外部 reads を足した変更はレビューで宣言を照合し、立証できない project は常時に戻す。
- Git の名前は NUL 区切りで取得。event 種別、期待 checkout SHA（`github.sha`）、PR の head SHA（`pull_request.head.sha`）、push の before を別々に受け取る。PR は HEAD が期待する merge SHA に一致し、親が2つで第2親が PR head SHA と一致した時、第1親対 merge tree の差分を取る。比較と照合はコミットの親を正本とし、`pull_request.base.sha` は使わない。push は完全な before SHA 対 HEAD の2 tree diff とし、before 欠落は `HEAD^1` へ置き換えない。期待 checkout SHA の欠落・不一致は scope を失敗とする。親の確認・比較基点・差分取得・パスの読解が不成立なら全実行。浅い履歴では該当 SHA のみ fetch。rename 無効で delete + add、symlink/gitlink と checkout filter の不確実性は影響を限定できない場合全実行。空差分は正常な0件として扱う。

GO は不変条件を破る反例に自動テストが落ち、既知の判定表・CI 契約を満たす時。監査済み値が登録されている正常系で #365 相当の追加0件を確認する。Harness 1枠の安全側実行は故障系の正解とし、正常系の削減効果とは区別する。必要な検査の欠落、scope 不成立の緑化、既存検査の弱体化は NO-GO。誤った対象追加は安全上の許容範囲とし、#365 の7枠が消えることは成立条件とする。未決事項なし。隔離 PR 1件に限る base の扱いは §0 の凍結記録に従う。A3 後の追加例外・決定記録なし。

### Harness の境界を維持する条件

- **集合と照合。** 上記の入力宣言を case 規則を含む決定的な表現にし、同じ matcher で `git ls-tree -r -z HEAD` の対象を選ぶ。パス、Git のモードとオブジェクト ID を曖昧さのない形にしてパスの ordinal 順で直列化し、宣言と合わせた SHA-256 を求める。追加・削除・移動・内容変更・モード変更・宣言変更を区別できる。workflow の blob 全体を含める。比較する承認済みの値は manifest の Harness 項目に持ち、その項目をハッシュの入力に含めない。比較範囲にある設定を宣言で加えるときは値の影響も含めて照合する。
- **skip の必要条件。** HEAD の値が監査済みの値と一致し、かつ差分が入力に当たらない場合だけ Harness を省略できる。値が未登録・不一致・算出不能の場合は理由を表示し、差分に依存せず Harness を実行する。認識できない宣言の構文は scope の設定エラーにする。この判定は毎回 HEAD で行うため、変更の次の PR でも継続する。例えば `ScenarioUnity.psm1` に新しい読み込みを追加した時、以後の `unity/Packages/manifest.json` だけの PR も Harness が走る。
- **更新の起点と担当。** 入力集合を変更した PR の `offline-test-scope` summary で、Harness の比較値の不一致・未登録・算出不能が出たら、当該 PR の担当者が監査を始める。前回の監査後に変わった入力を workflow の入口から module、子スクリプト、設定・データ、外部呼び出しまでたどり、増えた依存を宣言に入れる。監査できたら同じ matcher の読み取り専用表示で新しい値を取得し、理由と新しい入力を値の更新と一緒にレビューへ出す。監査が途中でも安全側で統合でき、その場合は復旧を当該統合の進行役が引き取る。値の更新自体は manifest 変更の全選択条件に従う。
- **未復旧の発見と完了。** scope の summary に、対象 SHA、Harness の選択／省略と、比較値の状態（一致・不一致・未登録・算出不能）を毎 run 出す。各統合の進行役は `develop` push の run を確認し、未監査状態が残っていたら、既存の統合元 PR に観測した run、復旧担当、確認中の入力または算出失敗の理由を記録する。担当が未定なら進行役が引き受ける。監査できた時点で値の更新をフォローアップ PR に出し、統合後の `develop` run で比較値が一致したことを確認して完了とする。監査や算出ができない間は、理由を表示して Harness を毎回実行する。
- **保証の境界。** I/O の式を検出する規則を持たない。変数経由の root、module 内部の `$PSScriptRoot`、`git -C`、再帰列挙のいずれを追加・変更しても、閉じた入力集合のファイルに変更があれば mismatch で常時化する。監査済み集合の外に既存の参照が残る場合や runner 環境だけが変わる場合は、この比較から新しく分からない。初回監査で外の参照を宣言に入れ、分からなければ値を未登録とする。sparse checkout は存在確認や空の列挙が成功しうる上、既存 runner の checkout/fixture 条件を変えるので採用しない。

### 見積もり・統合後の測定・スライス

[#365 本番 run](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52166567837) は9枠。Harness 15分24秒、Analyzer 1分26秒、5枠の合計2分52秒、削減候補は job 時間合計 **19分42秒**／run。Harness 内の scope テスト50秒を audit に移すと仮定する。#365 相当の文書変更では、Harness が常時実行に倒れていても .NET 5枠と Analyzer の分から **約3分28秒の純削減**を見込む。監査済み値が一致して Harness も省略できる時に **約15分24秒**が上乗せされ、純削減は **約18分52秒**、待ちは約15分24秒から約1分16秒に縮む見込み。外部レビューが調べた直近60統合で入力集合に触れた24回は、Harness 周りを集中的に変更した期間の観測値。省略率は下記の統合後測定で評価する。75件の現行 suite は手元 Windows で4分09秒かかったため、fixture の反復起動を減らす。B で Windows runner の audit 内 suite を計測し、docs-only の測定点で120秒以下を確認する。越えた時は fixture の子プロセス起動を整理して再計測し、条件を満たせなければ Phase A に戻す。Harness は照合不一致が続く間、この削減に含めない。#366 も実ファイル8件すべて設計文書で、旧選択5枠 + Analyzer/Harness、新判定の予定は追加0枠。#362 自身は workflow/selector が差分にあり、前後とも16枠 + Analyzer/Harness。これらの新判定は Phase A 時点で計画上の見積もり。該当 head で実装を再生して照合する。

- **統合後の測定。** 本件の統合の進行役が、マージから最初の14日間に起動した `develop` push の Offline checks を、14日経過後の最初の CI 確認時に集計する。run ID ごとに集計時点の最新 attempt を1件とし、scope が成功し、Harness の実行または意図した省略が確定した完了 run を分母とする。Harness が `skipped` で scope の summary が Harness 省略を示した run を分子にする。失敗・取消・未確定のうち実行／省略を判定できなかった件数と、比較値不一致などで常時実行に倒れた件数も併記する。対象期間、分子・分母、割合、判定不能数、照合した Actions run の取得先を、このスライスの PR #369 にある Phase D の効果測定に追記する。PR・隔離検証の run は集計対象外。運用と測定には既存の scope summary と GitHub Actions の job 結論を使う。

.NET / Analyzer / Harness は内容・所有境界が別だが、依存関係の宣言、差分、理由、出力検証と不成立確認を一度通す同一の問い。1スライスの中で (1) .NET・inventory、(2) Analyzer/Harness と配線、(3) fixture と Actions の結果を順に確認する。追加の workflow や runner 基盤は作らない。将来の外部 drift 監視や CodeQL/PR base は、この PR の測定・合否に含めない。

## 3. 責務マップ

| file（現行→見込み） | 責務・依存・テスト境界 |
| --- | --- |
| `tools/offline-test-scope.ps1`（299行→約180〜240） | 1回の workflow invocation の Git 比較・inventory、job 選択の調停、JSON/summary。Git fixture と出力の検査で確認 |
| `tools/offline-test-inputs.ps1`（新規、約180〜260） | csproj の限定読解、明示的な追加入力、path/glob と共通設定のマッチング。Git・GitHub 出力・Unity に依存せず、パス fixture で確認 |
| `tools/offline-test-matrix.json`（22行→約55） | CI が所有する group と、機械だけで導けない入力の明示宣言、監査済み Harness 入力の比較値。共通 path ルールを使い、同じ Compile 群を手で再列挙しない |
| `tools/offline-test-scope.tests.ps1`（320行→約450） | 固定期待値、Git fixture、実リポジトリの依存と workflow 出力契約。runner のプロセス再起動が大半なら fixture 呼び出しを軽くする。500行近くで Git fixture / 静的ケースの独立性を見直す |
| `.github/workflows/offline-checks.yml`（約160行→約190） | event、依存、skip 条件と既存コマンド。選択ロジックは持たない |
| SceneKernel / Harness の既存 README | 選択の説明、実行時入力追加と Harness 比較値の確認手順 |
| `.agents/skills/osm-workflow/references/flow.md` の T0 行（説明1行更新） | 全6 .NET project・Analyzer・Harness の証拠には当該 head の実行を確認する契約を明記。Phase や全回帰の手順は変えない |

Git/workflow と入力の読み取りの依存方向は scope → inputs の一方向。inputs スクリプトは強制実行対象・テスト対象。モジュール配布や汎用依存グラフ、Unity I/O、公開 API、データストアは追加しない。

## 4. 実装計画

B はまず #362 既存ケースを保ち、Git と inventory、限定 csproj モデルを拡張する。次に実行時入力と2つの Windows job のフラグを足し、scope のテストを移して配線を検証する。最後に実 PR の再生と結果の集計を行う。未知の実依存が既存の保守的範囲を超える時は対象ジョブを常時へ倒して影響を見積もり直す。docs-only の成立条件を満たせない場合、または合否・責務変更が必要なら Phase A に戻す。

## 5. テストとレビュー計画

| ID | 自動テストの入力と観測（期待は実装から生成しない） |
| --- | --- |
| Scope.DocumentAndEmpty / RealPullRequests | #365 の実2パス、#366 の8パス、空配列で matrix `[]` と false×3。従来の選択は軽い5枠。#362 の入力は全。project README と明示された Markdown データを分ける |
| Scope.SingleMultipleShared | 各 project 単独、Input+Sound、SceneState、Kernel/生成台本、Script の共有 Update 契約と SampleGame、独立した test・csproj・data。Runtime 直接読込の positive（UnitySoundBackend、InputManager、inputactions、Debug の未リンク/新規、Content の下位）を必須にし、無関係 project の不実行も確認 |
| Scope.GlobAndProjectInputs | `*`/`**/`、case、Include/Update/Link、Exclude/Remove は誤って差し引かない、root/祖先 config の追加・削除と、その設定が残った後続 PR、`.csproj.user` が参照する外部 C# だけの後続変更、未監査の package/analyzer、リンクした SceneState.cs の物理祖先 `.editorconfig` の追加・編集・削除。ProjectReference、Import、Target、未知 property（外部 ApplicationIcon）・項目、算出パス、壊れた XML で当該全枠。既知依存だけの Analyzer から部外への参照は Analyzer 常時 |
| Scope.InventoryAndRuntimeReads | 新規規約 project が manifest 無しで選択、別配置・重複・stale 名・破損 config は失敗。runtime data path と I/O の変更を宣言漏れ fixture で検出。従来 I/O がない ScriptCommand のローカル/リンクソースへの初回 I/O 追加と、外部データだけを変えた後続差分を組み合わせる。SceneKernel #362 の I/O と glob を回帰し、11群の欠損・重複・無指定置換・wide 混入を失敗にする |
| Scope.GitEvents | 実 Git の2親 PR merge。作成時の古い event base、その後の base 上だけの Input 変更、PR の docs-only 追記を用意し、merge 第1親基準で追加0件を要求（全実行も失敗も不可）。第2親不一致では全実行、期待 checkout SHA 不一致では失敗。push before（分岐した before の削除も2 tree で捕捉）、shallow fetch 成否、missing/zero/invalid before、diff native failure、rename の両端・move in/out・delete/add、空 diff。改行等を含むパスと不正 UTF-8 は Git tree の fixture で用意し、Windows で扱えない名前を作業ツリーに展開しない。 |
| Scope.HarnessReviewedInputs | 宣言済みの実 checkout の入力・無関係な文書、workflow 入口、追加／削除／移動／モード変更、比較不能を独立の期待で確認。負例は (a) `ScenarioUnity.psm1` 内の変数経由と `$PSScriptRoot` から `unity/Packages/manifest.json` を読む、(b) driver で `git -C` から宣言外のファイルを読む、(c) 宣言外のディレクトリを再帰列挙する。各ケースで変更したコードは基準値を更新せずにコミットし、次の外側ファイルだけの差分でも Harness を選ぶ。宣言に新しい範囲を加え、監査済み値に更新した後は、新しい入力変更で選択、無関係な文書で省略。比較の4状態と選択／省略が summary から区別できることも確認。 |
| Scope.CheckJobsAndOutputs | DLL/meta、Probe、Harness、Workflow support、driver、path-budget と似た無関係 path、selector/workflow/checkout 設定（.lfsconfig を含む）、JSON と件数、boolean と reason。選別処理が exit 0 で出力しない・誤った件数を返す場合は scope 内の必須 step が失敗。job output 側で Analyzer/Harness の flag が欠落・不正な時は実行、明示 false だけ省略。matrix JSON が欠落する場合はエラー。YAML の mapping 欠落・誤記と job-if 極性の反転、audit suite が失敗しても選択済み job に依存伝播しない構造を契約テストで確認。checkout 成功→先行 audit 失敗→suite が実行され run failure、checkout 失敗または取消→suite は実行不可、を条件の負例にする。 |
| Actions 実行（Phase B 動作確認 → C） | Workflow 変更を含む実装 PR は全選択。API の run/job から checkout 対象、16群・Analyzer/Harness・audit/scope、conclusion を取得。Windows の scope テストの互換性は手元でも確認、CI の本番 scope は Ubuntu。本番の PR 差分では workflow 自身が全選択を強制するため、統合前に下記の隔離 push で Actions 上の 0件・部分選択・失敗を別に観測する |

- テスト入口 `pwsh -NoProfile -File tools/offline-test-scope.tests.ps1`。上表の ID をテスト名・結果へ対応させる。最低限、runtime input 宣言削除、rename 元差分の喪失、unknown project の欠落、判定失敗を continue-on-error にする変更で当該検査が落ちることを C で確認。独立の期待は上表と実 PR の差分。判定 C 専用の照合 script・高コスト証拠は予定しない。
- 手元の機械検査は scope suite、`pwsh tools/contract-audit.ps1 -BaseRef origin/develop`、`pwsh tools/docs-audit.ps1`。CI で降りる job の本体は同一コマンドで全選択 run を使って確認。判定証拠に使うのは実際に走った job。
- GitHub での隔離検証（B 動作確認と C の証拠）。実装 head から使い捨て branch を切り、Offline checks の push 対象にその branch だけを一時追加した seed を作る。workflow blob の違いで Harness が常時へ倒れるため、seed の workflow 差分が起動対象の追加と下記の欠落再現用 step に限られることを照合し、seed 上だけで Harness 比較値を再計算してから公開する。基点 seed の作成 push は `[skip ci]` で抑え、develop を base とした本 PR には混ぜない。次の変更を1回ずつ push し、GitHub API で expected head、実行 job 名・結論、summary を照合する。(1) docs-only は audit/scope 成功・追加0件・run success、(2) Input のテストだけは Input 1枠を選び、意図的に assertion を失敗させた fixture では run failure、(3) invalid manifest は scope failure、依存ジョブ skip、run failure。(4) 監査済み値が一致する docs-only fixture で、検証済みの matrix JSON が `matrix: []` と `count: 0` のみでマスク対象文字列を含まないことと、2つのフラグがいずれも `false` であることを確認してから、隔離専用 step の `::add-mask::false` でマスクする。フラグ2つが GitHub に除外されたログ、matrix JSON は届き .NET が0件で省略されたこと、scope/audit 成功と Analyzer/Harness の実行、Offline checks の成功をそろえて確認する。(5) Input 1枠を選ぶ差分で、同様に検証後に当該 matrix JSON だけをマスクし、scope/audit 成功、mapping のままで job output が落ちたログ、Offline checks failure を確認する。各マスクの step は専用の fixture でのみ発火させる。fixture の差分は本 PR に転記しない。使い捨て branch の後始末は検証記録を確保した後に扱う。
- PR の隔離検証。実装 head を持つ使い捨て base と別の head で、検証専用の Draft PR 1件を作る。常時契約は PR base を `develop` とするため、同じ repo の使い捨て base を使えるのは §0 に記したこの1件だけ。Draft に「検証専用・マージ禁止」と記載する。既存 `pr-base` の失敗は想定どおりなので、Offline checks の run を読む。この検証で取得した run は本 PR のマージ判定と区別して扱う。(1) docs-only の PR で audit/scope 成功・追加0件、(2) base に別の Input 変更だけを追加し、head に文書を追記して synchronize、今回も audit/scope 成功・追加0件、(3) head に別の Input テストだけを追加し、Input 1枠だけ成功。merge SHA、両親、比較に選んだ第1親、event の base SHA を観測する。(2) は第1親が今回 push した新 base SHA、第2親が今回の synchronize の head SHA と一致した時だけ合格とする。event の base が更新された場合でも hosted run は base 前進時の経路を確認でき、古い値が渡るケースは Git fixture で必ず検証する。診断用の isolated push trigger を入れたコピーとは分け、PR 検証は本 PR の selector と workflow を同じ内容で使う。隔離 push (1) と隔離 PR (1)(2) の追加0件は、監査済み値が一致する正常系の期待。未登録・不一致の fixture では、理由を伴う Harness 1枠のみを期待し、安全側の経路の確認として記録する。後者だけでは正常系の GO 証拠にしない。
- A3 の経路確認。GitHub API で #362 の全枠 run、#365 の scope・5枠展開と job 結論、#366 統合先 push の run を閲覧済み。リポジトリで Actions が有効、作業用 branch の push 権限も確認済み。一時 Git fixture で、PR の第1親基準なら base 側だけの Input 変更が除外されること、監査済み Harness 入力との不一致が次の外部ファイル単独変更にも続くことを確認した。変更後の hosted run は未実施。隔離 push または隔離 PR のイベントが作られない場合は実測不成立とし、静的検査で代替合格にせず Phase A に戻す。
- Unity 全回帰ゲートの適用除外は #362 と同じく製品の code・asset・Unity test と全回帰入口自体が変更対象にないため。代替証拠は上表の実 repo 入力 fixture、Git fixture、CI の全選択 run。全回帰の適用・内容・合否基準の変更は含まない。
- A0/A1: Codex / OpenAI。A2 はアーキテクチャと目的、追加で検査漏れと検出可能性を重点に独立確認。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー: OpenAI GPT-6、新規 session、目的と利用者の原文だけ（SHA-256 `d69a24a93ec0cc631f87c2be066988867b79725607568fa739a2de6f1771a3f9`）。対象 SHA ごとの結果、未知入力の安全側、利用者の追加入力不要、削減計測を採用。「結果の確認」は結果を CI から確認できる意味と §2 に明示。目的原文の任意の言い換えは保留。変更が必須との指摘は無く、原文を維持。
- アーキテクチャゲート・反例検証: OpenAI Codex（GPT-6 系）の別 session 2件。固定 base `30d5984b4049654313d1a292d3381a183ff7b422`、初稿 SHA-256 `34bc84978eef0a69bc1bf51af066a36e4a5947804f78ee68a1238c91f7b6dd8b`。互いの所見を共有せず、同系列に共通の盲点はありうる。
- 採用: bash 風のイベント択一による push before 欠落の取り違えを防止。未知 PropertyGroup とリンク先の compiler config、LFS config を入力に追加。改訂2の反例再確認で見つかった `.csproj.user` の暗黙 import は、存在中の常時実行と後続差分 fixture で塞ぐ。ScriptCommand を含む全対象の I/O、Harness の実 checkout 参照、SceneKernel 11群の独立な期待集合を検証。scope の実 step output と mapping を検証し、固定 JSON 出力に集約。責務を scope と inputs に分割。0件・部分・失敗の hosted run を隔離 push で確認する経路を追加。
- 見送り: Harness を文書以外すべてで流す案。現時点の CI で実 checkout を読む範囲が確認できたため、境界の新設を見張って絞る。任意の呼出しや未監査の読み込みが混在すれば Harness 常時実行へ戻す。開発者の手動スイッチや集約専用 runner は追加しない。
- A3 統合: Codex / OpenAI。固定の改訂2に対し、アーキテクチャゲートと反例検証の影響範囲を再確認。改訂2再確認の copy SHA-256 は `118e0642b0132a6bd181b0b43287a5e35219aa5f8f6a39841df0321463d2c6b1`。改訂3の `.csproj.user` 差分で反例レビュー担当が残る阻害の解消を確認（確認用 copy SHA-256 `24bf9caebd31040e7c048783281e0ac45d5108a16bd92a856cb7bd521ee7aeb3`）。人間の凍結判断は §0 の revision 6 の記録を参照。

### 5.2 外部計画レビュー1巡目の採否

[外部レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#pullrequestreview-6524139498) は `3e8ec20e448d730157d79c164619d9f1fd5bf63d` を確認した。Claude Fable 5.2 の別 session（レビュー本文の申告）。revision 4 に5件を反映した。

- P1-1 採用。REST の PR base と merge commit の第1親が #350・#329・#315 で異なり、第2親は全件で PR head と一致した。event の base は比較から外し、古い base の fixture と、base が進んだ場合の hosted PR 証拠を加えた。[基点](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#discussion_r5068816986) [hosted PR](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#discussion_r5068816992)
- P1-2 採用。既知の I/O 式の照合を廃止し、監査済み入力の全内容を毎回比較する。値が未確認のまま次の PR に進んでも Harness の常時実行が続く。sparse checkout は存在の有無だけを読む検査が黙って通る可能性と、検査条件を変えるコストを踏まえ見送り。[Harness](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#discussion_r5068816997)
- P2-1・P2-2 採用。job output 側の欠落でも Analyzer/Harness は実行する。scope suite を常時の audit に置き、scope 本体と依存を分ける。step/job の上限と実測条件を明記した。[出力と suite](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#discussion_r5068817002)
- P2-3 採用。harvest 先と責務に T0 の既存行を追加した。[T0](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#discussion_r5068817005)
- A2 の影響範囲を別 session のアーキテクチャ・反例担当で再確認（固定 base は §0、改訂4確認用 copy SHA-256 `00cfdecf0f5530bb356ea2d96d95d38aad305b6578cb5c47d97c16c378bd8cc3`）。AGENTS.md の base 契約、先行 audit 失敗時の suite 実行、GitHub が検証後に job output を捨てる実経路を指摘に従って検証計画に追記した。

### 5.3 外部計画レビュー2巡目と凍結判断

- [2巡目レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#pullrequestreview-6524189116) は `8b1ac34a0916d4b4270c668136e24844b230aeaf` の修正差分を確認。前巡5件は解消し、新しい阻害は無し。外部計画レビューは完了。
- N1 は owner の追記に沿って採用。Harness を再び絞る責任と発見のきっかけを、入力を変えた PR の担当者と `develop` の統合の進行役に割り当てた。入力集合は維持し、統合後14日間の実 run で省略率を測る。削減見積もりは Harness の比較値が一致する場合と常時実行の場合を区別する。[owner の追記](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#discussion_r5068925000)
- N2 は採用。フラグ欠落の再現で matrix JSON が届くことも確認し、Harness が常時に倒れる故障系と追加0件の正常系を別の期待で判定する。[隔離検証の期待](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#discussion_r5068861958)
- 注記は維持手順・測定の説明と既存の安全側条件の検証具体化。調査が足りなければ広く拾う判定は維持し、監査未登録を削減達成としない。A2 の再レビューは追加しない。
- 採否: owner の運用指示と凍結承認を反映した。使い捨て Draft PR 1件の例外は §0 と §5 に限定。運用追加は既存の安全側判定を変えないため、Phase A を完了し、引継ぎ先を Phase B とする。

## 6. Phase B 実装結果

- 初回実装は `ebb831b3f7649c7a2f4bbe6a12d674504b4c7169`。凍結版 §0〜§5 に従い、追跡された OfflineTests の自動発見、SceneKernel の既存11群、PR merge の第1親・push の `before` に対する差分、csproj と実行時入力の選別を実装した。
- Harness の初回監査は workflow から suite、module、fixture、scenario driver の呼び出しをたどって実 checkout の読み先を確認した。監査済み値は実装 head の入力 tree と一致。比較状態と選択結果、対象 SHA を scope summary に表示し、既存 README に復旧と14日間の集計を記載した。
- 必須の検証 step は選別 step の JSON、件数、行、厳密な boolean 文字列を確認する。ジョブへの転送後に Analyzer/Harness のフラグが欠けた場合は実行し、matrix JSON が欠けた場合は評価が失敗する。audit 内の scope suite は checkout 成功かつ取消なしで実行する。
- Windows で Git の特殊パスを検証する fixture は Git tree だけで作った。Git fixture と出力契約を別の区画に置き、共有 fixture と単一の suite 入口は維持した。

| ローカル検証 | 結果 |
| --- | --- |
| `pwsh -NoProfile -File tools/offline-test-scope.tests.ps1` | 7カテゴリ、407アサーション通過。実装 head の clean checkout で通過。並行 SceneKernel の優先度を下げた再計測は Windows で30.8秒 |
| `pwsh -NoProfile -File tools/contract-audit.ps1 -BaseRef origin/develop` | エラー0、警告0。検査8は対象外 |
| `pwsh -NoProfile -File tools/docs-audit.ps1` | エラー0、既存 HANDOFF の警告7 |
| 実 Git 差分の再生と出力検証 | #362 は .NET 16枠・Analyzer/Harness を選択。#365 の2パス、#366 の8パスは監査済み値と一致し追加0件。実装 head 自体は .NET 16枠・Analyzer/Harness を選択し、step 出力検証も通過 |
| 既存 .NET offline / Analyzer | 5プロジェクト計118件通過。Analyzer の配布 DLL・importer 照合、locked restore、Release build、compile probes 通過（SDK 8.0.302） |
| SceneKernel | 既存11群290件通過。`--list` で既定290件を重複なく覆い、`k2a-wide` 専用33件を含まないことを照合した。一部の群は `DOTNET_PROCESSOR_COUNT=4` で実行し、重複起動は後発分を取り消した。 ローカル同時実行の最長は k1b-grid-abandon の 2284.4 秒。hosted での30分の枠は §5 の動作確認で照合する。 |
| CI の既存 Harness / contract-audit offline suites | 11本、計266件通過。Unity 系の fixture は fake runner を使用 |

### Hosted Actions の選別動作確認

2026-12-28。初回実装の観測。本 PR の観測時 head は `3f8f072955106e91e3ac80b5834e6d855d20a660`。owner の指示により、全選択 run とフラグ欠落 run の長時間 job は起動までを観測した。0件と失敗を求める経路は workflow の結論を記録した。

| 条件 | 観測 | Actions |
| --- | --- | --- |
| 本 PR の全選択 | scope/audit 成功。.NET 16枠の実行 step、Analyzer、Harness の起動を確認。audit 内の Windows scope suite は 14秒 | [run 52252076094](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52252076094) |
| push・文書のみ | Harness の比較値は一致。追加0件、scope/audit と workflow は成功。Windows scope suite は 19秒 | [run 52253697882](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52253697882) |
| push・Input のテストだけ | Input 1枠が起動。意図した assertion が失敗し、scope/audit は成功、workflow は失敗 | [run 52253725175](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52253725175) |
| push・不正 manifest | scope が JSON の読解エラーで失敗。依存 job は省略、workflow は失敗 | [run 52253764599](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52253764599) |
| push・検証後のフラグ2つの欠落 | scope/audit 成功。両フラグの除外ログ、.NET の0件での省略、Analyzer/Harness の起動を確認。観測時の run は進行中 | [run 52253799995](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52253799995) |
| push・検証後の matrix JSON の欠落 | scope は Input 1枠を選択し、必須の出力検証と audit は成功。GitHub が matrix を除外し、.NET は省略、workflow は成功。§2・§5 が求める workflow 失敗と異なる | [run 52253825501](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52253825501) |
| Draft PR・文書のみ、base 前進後の文書追記、head の Input 変更 | 順に0件、0件、Input 1枠。Offline checks は各 run で成功 | [run 52252638819](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52252638819)、[run 52253108750](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52253108750)、[run 52253148702](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52253148702) |

Draft PR の比較基点は各 run の第1親と一致し、第2親は同期した head SHA と一致した。Draft を閉じる前に run API から取得した base SHA を下記に示す。

| run | checkout merge SHA | 第1親（比較基点） | 第2親 | run API の base SHA |
| --- | --- | --- | --- | --- |
| [run 52252638819](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52252638819) | `535ffe1e78ab484b5d8aaaecea99ad1150d2027b` | `ebb831b3f7649c7a2f4bbe6a12d674504b4c7169` | `f8908f47207ea0baa8c21752e2c0b032fc45b70f` | `ebb831b3f7649c7a2f4bbe6a12d674504b4c7169` |
| [run 52253108750](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52253108750) | `57ac8cc0199aa16c00906c612538782ef15298ef` | `c5512e1b60ecd7bdb77f29a5cd160ea2e4a00b9a` | `7ce46bc6b28ca0cbbf2032d5d0cdd3ab213b3c16` | `ebb831b3f7649c7a2f4bbe6a12d674504b4c7169` |
| [run 52253148702](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52253148702) | `70a73e35c7fe1643c0d406f7d0be5d288510feec` | `c5512e1b60ecd7bdb77f29a5cd160ea2e4a00b9a` | `69015e03ea512acf00a329b264b91352f77257f6` | `ebb831b3f7649c7a2f4bbe6a12d674504b4c7169` |

検証専用 Draft PR は `pr-base` の想定どおりの失敗を確認し、証拠取得後にマージせず閉じた。初期の隔離 push では診断用 YAML の構文と scope suite の静的検査により audit を確定できなかったため、隔離 seed の診断条件を修正して再実行した。[検証専用 Draft PR #371](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/371)

未解決は matrix JSON 欠落時の workflow 結論。Phase B に差し戻す。修正には欠落と正常な0件の区別を保つことが必要。凍結条件や責務配置の変更が必要になった場合は Phase A に戻す。Unity Editor コンパイル確認・Unity バッチテスト・Unity Build、判定 C・C′、マージ、長時間 job の完了確認は未実施。全回帰ゲートは §5 の適用除外。

### matrix 出力欠落の差し戻し修正

- B 適応。空の job output は既存 .NET job の `strategy.matrix.include` まで進め、JSON の評価で失敗させる。正常な JSON は引き続き job-if で件数を評価し、0件なら省略する。選別、step 出力検証、ジョブの責務配置、凍結条件は維持する。契約テストは job-if の欠落分岐と strategy の JSON 評価を照合する。
- workflow と scope suite の変更から Harness の新しい実 checkout 入力は生じないため、既存の宣言で監査済み比較値を再計算した。
- matrix 修正のローカル検査は scope suite 7カテゴリ407アサーション、contract-audit（`-BaseRef origin/develop`）エラー0・警告0、docs-audit エラー0・既存警告7。正常な0件では scope/audit 成功・追加0件・workflow 成功。Input 1枠の検証後に matrix を除外した run では scope/audit が成功し、.NET の strategy が `fromJSON` の空入力で失敗した。[正常0件](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52257568387) [matrix 欠落](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52257579124)

### 外部実装レビューへの対応

- P1・P2 は採用。常時実行が必要な実 checkout で、監査が固定 fixture の期待値を使って失敗していた。Harness の比較状態と正確な0件は固定 Git fixture で検査する。実 checkout の既知入力の選択では、未レビューの project やビルド入力、Git モードに基づく常時実行も期待に含める。修正は scope suite 内で、選別や audit の責務・凍結条件の変更を伴わない。
- P3 は採用。SceneKernel の group 引数と project の配線を契約テストに追加し、リンクの消失時にも全枠を選ぶことを Git tree の fixture で確認する。[外部レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#pullrequestreview-6527942993)
- ローカル検査は scope suite 7カテゴリ432アサーション、contract-audit（`-BaseRef origin/develop`）エラー0・警告0、docs-audit エラー0・既存警告7。suite の本文だけを変えたので新しい実 checkout 入力は生じず、既存入力宣言で Harness 比較値を再計算した。
- `4f20a42e` の隔離 push では正常0件が成功し、matrix 欠落は scope/audit 成功・strategy 評価失敗だった。隔離 run の audit にある scope suite は正常0件で19秒だった。[正常0件](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52260114664) [matrix 欠落](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52260124581)
- 2巡目で前巡4件の解消を確認した。新しい P2 を採用し、実 checkout の状態と独立した固定 csproj に、確認済みの .NET/SceneKernel の property、Analyzer の property・参照・Roslyn lock を含めた。この形で選別可能なことと文書差分で追加0件となることを検査する。選別器と workflow は維持する。[2巡目レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#pullrequestreview-6528085929)
- 2巡目の修正は scope suite 7カテゴリ435アサーション、contract-audit（`-BaseRef origin/develop`）エラー0・警告0、docs-audit エラー0・既存警告7。追加した csproj は suite が一時領域に生成するため、実 checkout の読み込み範囲は維持される。既存宣言で Harness 比較値を再計算した。
- `88ad78a1` の隔離 push では正常0件・workflow 成功、matrix 欠落時は scope/audit 成功・strategy 失敗を確認した。判定 C の証拠はローカル固定し別セッションで取得確認した。[正常0件](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52262123369) [matrix 欠落](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52262134497)
- 3巡目で前巡2件の解消を確認した。新しい P1 を採用。順序なしの matrix 行から生成した SceneKernel job 名が run によって入れ替わっていたため、group 付き行は `project`、`group` の順を固定する。suite は行の型とキーの順序を確認する。選別対象、コマンドと timeout は同じ。既存宣言で Harness 比較値を再計算した。[3巡目レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/369#pullrequestreview-6528189700)
- 3巡目の修正は scope suite 7カテゴリ457アサーション、contract-audit（`-BaseRef origin/develop`）エラー0・警告0、docs-audit エラー0・既存警告7。

### #367 統合後の develop との照合

- マージ再開時の `develop` は `7fd2012b1faf591d4f2ae08b8125248f23769117`。#367 が残した8群を manifest、固定期待値、CI の説明に反映する。旧3群は比較用の K1b の廃止に伴い #367 側で外れているため、11群の旧証拠は当時の head に固定して保管する。受け入れ条件の「既存の群と job 名の維持」は、この統合先の8群で照合する。
- `reference-flight.ps1` の差分は attempt 内の `player.log` の保存。CI の Harness suite は同 driver をコードとして検査し、Player を起動しない。比較値は現在の checkout の宣言済み入力から再計算する。

## 7. Phase C

`fcc5eabb6d226886476f3ccd90606fff3ca031d0` と `4f20a42e014bc55b4ae6b1161d811877214f40bd` で判定 C を行った。どちらも外部実装レビューの指摘から Phase B に戻した。両 head の生証拠と当時の判定はローカル固定・別セッション取得済み。最終判定では修正の影響範囲を照合する。

## 8. Phase C′

未実施

## 9. Phase D

未実施
