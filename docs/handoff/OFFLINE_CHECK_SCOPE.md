# Offline checks の実行範囲を入力に合わせる

## 0. メタデータ

- type: `slice`
- status: `A3` 統合案（revision 3、未凍結）
- branch: `codex/offline-check-scope`。PR の base は `develop`
- implementation base commit: `30d5984b4049654313d1a292d3381a183ff7b422`（#366 merge）
- implementation head commit: 未固定
- risk: `normal`（製品・公開 API の変更なし。CI の検査漏れは不変条件として重点レビューする）
- owner: root。created: 2026-12-28。expires: 2027-02-28
- harvest 先: workflow のコメント、[SceneKernel の README](../../tools/SceneKernelOfflineTests/README.md)、[Harness README](../../tools/Harness/README.md) の既存 CI 説明
- Phase A snapshot・Phase B result・検証証拠・blind bundle: 未生成。A2 は固定 base と checkout 外の初稿を使用
- 引継ぎ票: 固定 revision 3 を Draft PR で外部計画レビューへ渡す。凍結記録: 未承認。Phase B は凍結後に別 session で着手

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

Harness は `tools/Harness/**`（テスト・adapter・承認済み仕様・起動・watch/timing）、`tools/Workflow/**`（WindowsStoreRoot と fixture 支援）、`tools/` 直下の PowerShell（harness/run-tests、contract-audit とそのテスト、s42/s43 系 scenario driver）、`tools/path-budget.json`、checkout 属性。実際の ProjectVersion / gitignore は fixture で合成する経路があるが、境界に実 ProjectVersion と root .gitignore を保守的に含める。Artifacts/Workflow のパスが Harness の assertion に文字列で登場する場合と、テストが実際にそのファイルを読む場合を区別する。LocalChecks の artifact 子テストはこの CI step の起動対象に含まれていない。scope テストは Harness から移し、Harness の実行フラグに依存させない。Harness の明示入力は manifest の job 入力として管理する。always-run の suite は workflow の Harness 入口と、対象 script が実 checkout のパスを import・子スクリプト・ファイル読み込みへ渡す既知の箇所を、fixture に閉じる I/O と区別して照合する。パスの文字列や渡し先を含めて確認し、新しい外側の読み込みは宣言追加を要する。PowerShell の任意の呼出しを追跡する汎用解析は加えず、監査できない読み込みが入った時は Harness を継続的に常時実行へ戻す。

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
| Harness module、scenario driver、Workflow/store support、path 予算 | Harness |
| analyzer ソース・probe・SDK lock・配布 DLL/meta | Analyzer |
| Offline checks workflow、判定器・そのテスト・manifest、shared build/checkout 入力、差分不明 | 対象全ジョブ |
| 既存 csproj の未対応構文・新規 project の実行時依存が未レビュー | 当該 project の全枠を常時 |
| 既知の宣言が不正・検査 inventory を確定できない | scope をエラーにし、全体の成功を拒否 |

### 設計

- `offline-test-scope.ps1` の path 正規化、glob、matrix、PR/push 起点を再利用。scope が対象ごとにヒットした入力・強制実行理由・選択なしを log / job summary に出す。Workflow は scope が返す1個の JSON 出力（matrix・件数・Analyzer/Harness の boolean）を消費する。scope の別の必須 step が実際の step output を読み、欠落・型・件数と行の整合を検査する。job output の名前と consumer の参照を契約テストで照合し、欠落を空に強制変換しない。ジョブの `if` で skip。matrix は job-if が真の場合だけ展開。マージ判断に使う単一の結論は対象 SHA の Offline checks run。scope の summary で意図した skip を確認する。現行 ruleset に required check が無いため集約用の runner は見送り、required 化を行う場合は固定名の集約を追加する。
- project 発見は scope が行う。追跡された `tools/<Name>OfflineTests/<Name>OfflineTests.csproj` が規約。例外配置の `*OfflineTests.csproj` や重複名は明示エラー。manifest は既存 SceneKernel の特別な group と、絞り込みを許可する project の runtime inputs（空も明示）だけ。未登録は単一の無指定 group で自動追加し、常時実行。明示済み project の消失や無効設定は黙って捨てず失敗、削除・改名時は同じ PR で宣言を更新。project/group の文字制約、case を区別しない規約名の衝突、行の重複、matrix 最大数を検証。SceneKernel の既存11群と無指定/k2a-wide の不在を manifest から独立したテストの期待集合で照合する。workflow のコマンドは同じ argv を安全に渡す。
- csproj は確認済みの SDK と文字列パスの Include/Update を読む。両属性があれば和集合、安全に除く証拠が無い Exclude/Remove は差し引かない。条件付きの静的パスは全分岐の和、任意の Target・Import・SDK 差替え・外部 ProjectReference・未対応 glob/項目は当該 project 常時。`ApplicationIcon` のように静的文字列でも別ファイルを指す PropertyGroup の属性があるため、現状の入力を増やさない既知の property だけを許可する。新規の SDK、ビルドに入り込む package/analyzer は、入力を監査するまでは当該 job 常時。Analyzer のプロジェクト群に限って監査済みの Roslyn 4.8.0 と既知の参照を許可する。現在の OfflineTests には ProjectReference が無いため独自の再帰 MSBuild を書かない。Analyzer の既知の2 project は同一 root 内の既知 ProjectReference を覆い、外に出る参照や解析不能な形は Analyzer 常時。空文字/絶対/外部参照や Windows glob の不確実な形を除外の根拠に使わない。project root は docs 以外を広めに拾い、明示した Markdown データと runtime データは別に拾う。
- shared config の追加・編集・削除を拾うだけで終えない。repo と tools の祖先で MSBuild/restore が読む設定・response file の候補を inventory と差分の両方で検査。実在するカスタム props/targets/response file が入力を追加しうる場合は次の PR でも影響 job を常時。MSBuild の暗黙 import である `<project>.csproj.user` も、追跡されて存在する間は当該 project/Analyzer を常時とし、追加・削除・編集も入力にする。global.json、NuGet.config、Directory.Packages.props、SDK 設定、ロックは作用範囲を確認し、安全な上限で拾う。Roslyn は物理 Compile パスの祖先からも `.editorconfig` を発見するので、`.editorconfig` と `.globalconfig` の差分は配置を問わず全 .NET 枠・Analyzer を流す。`.lfsconfig` と `.gitmodules` は checkout/LFS の共通入力に含める。外部 SDK/runner/feed の変化だけをトリガーにする保証は無い。
- runtime I/O の宣言は compile inputs と同じ matcher で統合。空宣言の ScriptCommand を含む絞り込み対象全6件のローカル C# とリンクソースを、always-run のテストで見張る。既存の正規表現を型ベースの I/O 検知と読込・探索ルートの確認へ拡張。各宣言の正例、過不足の負例、新しい I/O 呼び出しや root の変更を fixture で検出する。I/O のヒューリスティックは将来の任意の C# 動作を証明しない。外部 reads を足した変更はレビューで宣言を照合し、立証できない project は常時に戻す。
- Git の名前は NUL 区切りで取得。event 種別・期待 checkout SHA・PR base SHA・push before を独立した値で受け取る。PR は期待 merge SHA の2親を確認し、第1親（event の base SHA）対 merge tree。push は完全な before SHA 対 HEAD の2 tree diff。欠落した before を `HEAD^1` へ置き換えない。比較基点を確定できなければ全実行。checkout 自体が期待 SHA と違う時は scope を失敗にする。浅い履歴は該当 SHA のみ fetch。rename 無効で delete + add、差分失敗・読めないパスは全実行。symlink/gitlink と checkout filter の不確実性は影響を限定できない場合全実行。空差分だけは既知の0件として扱う。

GO は不変条件を破る反例に自動テストが落ち、既知の判定表・CI 契約を満たす時。必要な検査の欠落、scope 不成立の緑化、既存検査の弱体化は NO-GO。誤った対象追加は安全上の許容範囲とし、#365 の7枠が消えることは成立条件とする。未決事項は計画全体の凍結承認。A3 後の例外・決定記録なし。

### 見積もりとスライス

[#365 本番 run](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52166567837) は9枠。Harness 15分24秒、Analyzer 1分26秒、5枠の合計2分52秒、削減候補は job 時間合計 **19分42秒**／run。Harness 内の scope テストは50秒で、これを同じ所要と見積もると純削減は **約18分52秒**。#365 の audit 26秒・scope 14秒の実績に50秒を移した場合、待ちは約15分24秒から約1分に縮む見込み。75件の現行 suite は手元 Windows で4分09秒かかったため、子 pwsh をケースごとに起動しない経路を用意し、scope は Ubuntu で実測する。#366 も実ファイル8件すべて設計文書で、旧選択5枠 + Analyzer/Harness、新判定の予定は追加0枠。#362 自身は workflow/selector が差分にあり、前後とも16枠 + Analyzer/Harness。これらの新判定は Phase A 時点で計画上の見積もり。該当 head で実装を再生して照合する。

.NET / Analyzer / Harness は内容・所有境界が別だが、依存関係の宣言、差分、理由、出力検証と不成立確認を一度通す同一の問い。1スライスの中で (1) .NET・inventory、(2) Analyzer/Harness と配線、(3) fixture と Actions の結果を順に確認する。追加の workflow や runner 基盤は作らない。将来の外部 drift 監視や CodeQL/PR base は、この PR の測定・合否に含めない。

## 3. 責務マップ

| file（現行→見込み） | 責務・依存・テスト境界 |
| --- | --- |
| `tools/offline-test-scope.ps1`（299行→約180〜240） | 1回の workflow invocation の Git 比較・inventory、job 選択の調停、JSON/summary。Git fixture と出力の検査で確認 |
| `tools/offline-test-inputs.ps1`（新規、約180〜260） | csproj の限定読解、明示的な追加入力、path/glob と共通設定のマッチング。Git・GitHub 出力・Unity に依存せず、パス fixture で確認 |
| `tools/offline-test-matrix.json`（22行→約55） | CI が所有する group と、機械だけで導けない入力の明示宣言。共通 path ルールを使い、同じ Compile 群を手で再列挙しない |
| `tools/offline-test-scope.tests.ps1`（320行→約450） | 固定期待値、Git fixture、実リポジトリの依存と workflow 出力契約。runner のプロセス再起動が大半なら fixture 呼び出しを軽くする。500行近くで Git fixture / 静的ケースの独立性を見直す |
| `.github/workflows/offline-checks.yml`（約160行→約190） | event、依存、skip 条件と既存コマンド。選択ロジックは持たない |
| SceneKernel / Harness の既存 README | 選択の説明、証拠には当該 head の実行を確認する契約、実行時入力追加時の手順 |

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
| Scope.GitEvents | 実 Git の PR merge 第1親（base 側の非対象変更を含む）・複数 commit と docs-only 追記、push before（diverged before の削除も2 tree で捕捉）、shallow fetch 成否、実 event 入口で missing/zero/invalid before、期待 checkout SHA 不一致、diff native failure、rename の両端・move in/out・delete/add、改行等を含む path と不正 UTF-8 の fallback（Ubuntu fixture）、空 diff。fixture の期待 job は固定 |
| Scope.CheckJobsAndOutputs | DLL/meta、Probe、Harness、Workflow support、driver、path-budget と似た無関係 path、selector/workflow/checkout 設定（.lfsconfig を含む）、Harness の driver が `tools/ScenarioFixtures/variants.json` を新たに読む変更→data 単独変更の2段の反例、boolean と matrix 件数の整合、reason。選別処理が exit 0 で出力しない・誤った件数を返す場合も必須 step が失敗することと、job output mapping の欠落/誤記を確認。YAML は従来 event と job-if が scope の成功と flag を要求することを確認。scope のテストは Harness と独立に失敗する |
| Actions 実行（Phase B 動作確認 → C） | Workflow 変更を含む実装 PR は全選択。API の run/job から checkout 対象、16群・Analyzer/Harness・audit/scope、conclusion を取得。Windows の scope テストの互換性は手元でも確認、CI の本番 scope は Ubuntu。本番の PR 差分では workflow 自身が全選択を強制するため、統合前に下記の隔離 push で Actions 上の 0件・部分選択・失敗を別に観測する |

- テスト入口 `pwsh -NoProfile -File tools/offline-test-scope.tests.ps1`。上表の ID をテスト名・結果へ対応させる。最低限、runtime input 宣言削除、rename 元差分の喪失、unknown project の欠落、判定失敗を continue-on-error にする変更で当該検査が落ちることを C で確認。独立の期待は上表と実 PR の差分。判定 C 専用の照合 script・高コスト証拠は予定しない。
- 手元の機械検査は scope suite、`pwsh tools/contract-audit.ps1 -BaseRef origin/develop`、`pwsh tools/docs-audit.ps1`。CI で降りる job の本体は同一コマンドで全選択 run を使って確認。判定証拠に使うのは実際に走った job。
- GitHub での隔離検証（B 動作確認と C の証拠）。実装 head から使い捨て branch を切り、Offline checks の push 対象にその branch だけを一時追加。基点 seed の作成 push は `[skip ci]` で抑え、develop を base とした本 PR には混ぜない。次の変更を1回ずつ push し、GitHub API で expected head、実行 job 名・結論、summary を照合する。(1) docs-only は audit/scope 成功・追加0件・run success、(2) Input のテストだけは Input 1枠を選び、意図的に assertion を失敗させた fixture では run failure、(3) invalid manifest は scope failure、依存ジョブ skip、run failure。fixture の差分は本 PR に転記しない。使い捨て branch の後始末は検証記録を確保した後に扱う。
- A3 の経路確認。GitHub API で #362 の全枠 run、#365 の scope・5枠展開と job 結論、#366 統合先 push の run を閲覧済み。リポジトリで Actions が有効、作業用 branch の push 権限も確認済み。変更後の hosted run は未実施。隔離 branch でイベントが作られない場合は実測不成立とし、静的検査で代替合格にせず Phase A に戻す。
- Unity 全回帰ゲートの適用除外は #362 と同じく製品の code・asset・Unity test と全回帰入口自体が変更対象にないため。代替証拠は上表の実 repo 入力 fixture、Git fixture、CI の全選択 run。全回帰の適用・内容・合否基準の変更は含まない。
- A0/A1: Codex / OpenAI。A2 はアーキテクチャと目的、追加で検査漏れと検出可能性を重点に独立確認。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー: OpenAI GPT-6、新規 session、目的と利用者の原文だけ（SHA-256 `d69a24a93ec0cc631f87c2be066988867b79725607568fa739a2de6f1771a3f9`）。対象 SHA ごとの結果、未知入力の安全側、利用者の追加入力不要、削減計測を採用。「結果の確認」は結果を CI から確認できる意味と §2 に明示。目的原文の任意の言い換えは保留。変更が必須との指摘は無く、原文を維持。
- アーキテクチャゲート・反例検証: OpenAI Codex（GPT-6 系）の別 session 2件。固定 base `30d5984b4049654313d1a292d3381a183ff7b422`、初稿 SHA-256 `34bc84978eef0a69bc1bf51af066a36e4a5947804f78ee68a1238c91f7b6dd8b`。互いの所見を共有せず、同系列に共通の盲点はありうる。
- 採用: bash 風のイベント択一による push before 欠落の取り違えを防止。未知 PropertyGroup とリンク先の compiler config、LFS config を入力に追加。改訂2の反例再確認で見つかった `.csproj.user` の暗黙 import は、存在中の常時実行と後続差分 fixture で塞ぐ。ScriptCommand を含む全対象の I/O、Harness の実 checkout 参照、SceneKernel 11群の独立な期待集合を検証。scope の実 step output と mapping を検証し、固定 JSON 出力に集約。責務を scope と inputs に分割。0件・部分・失敗の hosted run を隔離 push で確認する経路を追加。
- 見送り: Harness を文書以外すべてで流す案。現時点の CI で実 checkout を読む範囲が確認できたため、境界の新設を見張って絞る。任意の呼出しや未監査の読み込みが混在すれば Harness 常時実行へ戻す。開発者の手動スイッチや集約専用 runner は追加しない。
- A3 統合: Codex / OpenAI。固定の改訂2に対し、アーキテクチャゲートと反例検証の影響範囲を再確認。改訂2再確認の copy SHA-256 は `118e0642b0132a6bd181b0b43287a5e35219aa5f8f6a39841df0321463d2c6b1`。改訂3の `.csproj.user` 差分で反例レビュー担当が残る阻害の解消を確認（確認用 copy SHA-256 `24bf9caebd31040e7c048783281e0ac45d5108a16bd92a856cb7bd521ee7aeb3`）。外部計画レビューと人間の凍結判断は別途記録。

## 6. Phase B 実装結果

未着手

## 7. Phase C

未実施

## 8. Phase C′

未実施

## 9. Phase D

未実施
