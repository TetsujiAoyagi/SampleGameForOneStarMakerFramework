# DS-R3　DebugStudio の WPF 共通基盤を分ける

## 0. 状態と引継ぎ

- type: slice
- status: 証拠の監査まで完了。Phase D で harvest、本書の削除、マージを行う。
- branch: `codex/debugstudio-refactor-r3`
- implementation base commit: `0f754968f927cfcc495e018b7204e6ab45b34bf3`（取り込んだ `develop`）
- implementation head commit: `f14c319c5b43092f943fde99897bc0ee16b34719`
- A3 凍結記録: 2027-01-01（JST）。owner（依頼者）が「それ終わったらdevelop取り込んで凍結しよ」と指示した。外部レビュー第 2 巡の残件と `develop` の取り込みを §5.3 に記録し、Windows 疎通を §5.4 で確認した revision 5 を凍結する。
- risk: high（WPF の assembly 参照、公開型の配置、XAML の読み込み元が変わる）
- owner: root（依頼者）
- created: 2027-01-01
- expires: 2027-03-31 または置換時
- harvest to: [DebugStudio の現況案内](../../tools/DebugStudio/README.md) のプロジェクト構成、[Viewer 分離プログラム](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §6 の DS-R4 以降への入力
- Phase A の固定入力: PR #420 の状態欄に記す凍結 commit の本書。Phase B・C・C′ に同じ版を渡す。追加の補助 snapshot は対象外。
- Phase B の固定入力: implementation head の差分と本書 §6。独立レビューは凍結版、§6、完全 diff、T1 の結果だけを固定した入力で行った。
- evidence bundle: 判定用。ローカル固定済み（未昇格）。取得案内は既存の非公開引継ぎ先。読戻しは確認済み。対象 head は軽量 tag `evidence/ds-r3/1` で保つ。
- C′ blind bundle: 監査用。ローカル固定済み（未昇格）。取得案内は判定用と分けて既存の非公開引継ぎ先に置いた。監査の担当が別セッションで取得・照合・閲覧まで確認済み。
- 引継ぎ票: 次は Phase D（進行役）。最終の記録を保存し、§9 の harvest と本書の削除を行う。最終 head の CI がすべて成功したらマージし、task を終了する。
- Workflow task: `ds-r3`。対応済み Windows 環境で判定 C の担当が開始した。

## 1. 目的と対象外

- 目的: DebugStudio の Shell と Viewer を別々に移設できるよう、両者が使う WPF 共通部品を独立させる。現行のアプリの表示と操作を保つ。
- 利用者: DebugStudio の Shell や Viewer を開発する担当者と、既存の Windows 版 DebugStudio を使う調査担当者。
- 現況:
  - App 内の `Core/Mvvm` に `ObservableObject`、`RelayCommand`、`AsyncRelayCommand` がある。App の合成と 6 枠の機能がここから基底型やコマンドを使う。
  - `ToolWindowDefinition`、`ToolWindowDockKind`、`ToolWindowPlacement` は Shell 配下のデータ型。値を登録する `ShellLayoutDefinitions`、VM を束ねる `ToolWindowDescriptorViewModel`、AvalonDock に渡す変換、復元は App 内にある。
  - `App.xaml` は共通 Style と機能のテンプレートを順にマージする。`WorkbenchPanelBorderStyle` の参照は現行 XAML に無い。辞書自体は起動時に解決される。
  - 基準版の DebugStudio と Windows CI 定義は [DS-R1 の統合版](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/9a20c9b05895903ec4baac15b3432af12a57ef67) と同じ。[Windows CI](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53074509526) の test job は成功。既存の local Windows 手順は [DS-R1 の結果](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/416) を参照。
- 対象外: Viewer の移設・追加、一覧登録や旧 XML の補完、AvalonDock・Shell の移設、表示通知と終了の変更、CLI・通信・保存・Unity の変更。

| UC | 利用者が選ぶもの、目的との関係 | 宣言から機械が決めるもの |
|---|---|---|
| 開発者が既存の VM または Shell の定義を変更する | 開発時に従来どおり VM の処理または ID・配置をソースで宣言する。Viewer の表示や操作に必要な入力だけを維持する | .NET が型の参照先を解決し、WPF が既存の Style と VM のテンプレートを解決する |
| 調査担当者が Windows で DebugStudio を使う | 従来どおりアプリを起動し、調査に必要な枠を使う | 起動時に辞書と既存の配置を解決する。移設用の設定入力はゼロ |

## 2. 意思決定と受け入れ境界

**問い**　現在の Windows App が同じ共通部品と 6 枠を使い続ける状態で、後続の Shell と Viewer が依存できる WPF 基盤を独立した assembly にできるか。

| 最低条件 | 既存経路と確認の境界 | 対応する受け入れ条件 |
|---|---|---|
| I1　XAML の辞書・テンプレートの解決、値、順序を保つ | `App.xaml` の相対 URI は App を起点にする。`ViewModelTemplates.xaml` は機能 VM と View を名前空間で解決する。移設先の BAML、URI、マージ順で失敗しうる。Windows の実行は §5 | AC2 |
| I2　6 枠の ID、配置、保存 XML の互換判定と、コマンド・通知の振る舞いを保つ | `ShellLayoutDefinitions.All` → descriptor → `ShellLayoutSerializerService` が `ContentId` を組み立てて検証する。定義の既定値、enum 値、Shell の参照型のずれで壊れる。VM の基底・コマンドは `Core/Mvvm` の処理を通る | AC3、AC4 |
| I3　非 WPF 側のビルドに WPF を導入しない | `DebugStudio.sln` と `DebugStudio.Linux.slnf` は別の集合。Core や Export への逆参照、リンクしたソース、Linux の project 追加で壊れる | AC1 |
| S1　App から共通型と辞書を使える独立した参照先が成立する | Foundation の project、App の参照、XAML の assembly 名、移設元の削除と全 call site がそろう | AC1、AC2 |

| 条件 | 判定に使う観測 |
|---|---|
| AC1　依存とビルド | `DebugStudio.Wpf.Foundation` は `net8.0-windows` の WPF クラスライブラリ。製品の直接参照は App → Foundation の 1 本を追加し、Foundation に製品 ProjectReference、外部 PackageReference、リンクソース、friend の追加はゼロ。既存 6 型の定義が新 assembly に 1 つずつあり、公開型の追加は移設対象だけ。AvalonDock、App、Core、個別機能を型・XAML・依存 graph に持たない。Windows solution と既存 Linux filter が build できる。既存 filter のメンバーは基準版と同じ。filter が選ぶ各 project の推移参照をたどり、WPF・Windows Desktop SDK の入口が無いことを確認する。Windows 上の filter build は Linux での起動の証拠にしない。 |
| AC2　辞書 | App のマージ順は共通 Style → `Resources/ViewModelTemplates.xaml`。前者を `/DebugStudio.Wpf.Foundation;component/Resources/CommonStyles.xaml` で解決し、後者は従来の URI を使う。Windows STA で製品の `App.InitializeComponent()` を実行し、実際にマージされた辞書の順序とリソース元を確認する。App のリソースから `WorkbenchPanelBorderStyle` を引き、Border に適用した背景・枠色・枠厚・角丸・余白が基準版と一致することを確認。実際に合成した 6 枠の VM 型に対する `DataTemplateKey` を App のリソースから引き、各 `DataTemplate.LoadContent()` のルートを基準版と照合する。Session・LogViewer・Telemetry・Commands は対応する View 型、Hierarchy・Inspector は各 `DockPanel` 内の `Nodes` / `Properties` のバインディングまで見る。辞書の削除、誤った assembly 名、順序の逆転は不合格。 |
| AC3　登録値と復元 | 6 枠の ID、タイトル・説明、順序、Placement、DockKind、GroupKey、DefaultOrder、CanClose/CanHide と、値型の ctor 検証・既定値を基準版と照合する。従来の 6 ID の XML は互換判定を通り、必須 ID 欠落・未知 ID は拒否される。既定配置では `logviewer` だけが Document。XML 読み込みと live VM の再接続の処理は参照型の namespace 変更以外の差分がゼロであることを確認する。DS-R4 が保存 XML の再接続を実機検証する。 |
| AC4　MVVM | 3 型の公開・protected シグネチャ、通知条件、CanExecute、非同期の実行中ガードと通知、例外・`finally` の扱いが基準版と一致する。namespace と配置以外の実行コードが同じことを比較し、App 側の既存 VM テストを実行する。 |

- ここでは答えない問い: 一覧登録、共有表示通知、終了、旧 XML に追加枠を補う規則は DS-R4。機能 assembly は DS-R5/R6。全体の依存規則の常設検査は DS-R7。
- 分割の判断: 型の移設と辞書解決は別々に失敗しうる。責務と検査は型と辞書に分け、1 つの WPF project を成立させる 1 スライスにまとめる。同じ Windows build と STA の検査で両者を確かめ、辞書の置き場だけが問題ならその経路に絞って A へ返す。
- 判定・停止規則: AC1〜AC4 の生の証拠が GO 候補 head で揃い、レビューの阻害指摘が解消した時点で GO。境界違反や互換性の差を確認した場合は NO-GO。必須証拠の欠落や終了原因の未確定があれば判定未完了とする。条件を満たすために配置・依存・寿命の契約を変える必要があれば A に戻る。
- 実装制約: Foundation は .NET/WPF と汎用の表示資源に限定。登録値は不変の metadata のまま。6 枠の生成・購読・破棄、テンプレートの選択、XML の入出力は従来の所有者に置く。互換 wrapper、二重定義、リンクソース、type forwarder、friend の追加や public 化による迂回を使わない。テストの待ちは完了シグナルを使う。
- A3 後の例外承認、決定記録、個別の人間判断: なし。

## 3. 責務マップ

パスは `tools/DebugStudio/` からの相対。予想増分は内容の変更行数で、移設では新規ファイル側の合計も併記する。

| ファイル | 現在行数 → 見込み、配置・依存・所有・テスト |
|---|---|
| `src/DebugStudio.Wpf.Foundation/DebugStudio.Wpf.Foundation.csproj` | 0 → 約 10。Windows/WPF の参照境界を所有する SDK library。依存は既定フレームワークのみ。solution build と project graph で確認。 |
| `src/DebugStudio.Wpf.Foundation/Mvvm/ObservableObject.cs` | App の 29 → 約 29。変更通知だけを所有する公開基底型。`Wpf.Foundation.Mvvm` に置く。VM が継承し、通知は従来のスレッドと寿命。比較と VM テスト。 |
| 同 `RelayCommand.cs` / `AsyncRelayCommand.cs` | 44 / 53 → 約 44 / 53。前者は同期コマンドの委譲、後者は VM が所有する非同期コマンドの実行ガード。公開面は既存同等。App 側の VM から入力を渡す。比較と VM テスト。 |
| `src/DebugStudio.Wpf.Foundation/Docking/ToolWindowDefinition.cs` | App の 72 → 約 72。ID・既定配置・表示情報の不変な公開値型。`Wpf.Foundation.Docking` に置き、Shell または機能が登録時に作る。WPF/AvalonDock の型に依存しない。値の検査と XML テスト。 |
| 同 `ToolWindowDockKind.cs` / `ToolWindowPlacement.cs` | 13 / 15 → 約 13 / 15。同じ値型の語彙。enum 値の並びと整数値を保つ。AvalonDock 上の解釈は App。 |
| `src/DebugStudio.Wpf.Foundation/Resources/CommonStyles.xaml` | App の 12 → 12。汎用 Border Style 1 件を WPF Page/BAML として出荷。マージした App が使用中の資源を保持する。Windows STA のローダーで確認。 |
| `src/DebugStudio.App/DebugStudio.App.csproj`、`App.xaml` | 21 / 12 → 約 +1 / 0。App が共通 project を参照し、辞書マージと機能テンプレートの合成を所有する。Windows build と辞書読み込みで確認。 |
| App の `Features/Shell` と MVVM 利用側 | `ShellLayoutDefinitions.cs` 93、`ShellLayoutSerializerService.cs` 251、`ToolWindowDescriptorViewModel.cs` 43。必要な using だけ追加・置換し、他の MVVM 利用ファイルは既存 import の置換。同じファイルで異なる責務を追加しない。 |
| `DebugStudio.sln`、`DebugStudio.Linux.slnf` | solution 235、Foundation と build configuration の数行を追加。Linux filter の集合は既存どおり。 |
| `tests/DebugStudio.App.Tests/ShellCompositionTests.cs`、`ShellLayoutPersistenceTests.cs` | 960 / 205、既存の合成テストの起動と import の変更でそれぞれ約 +10 / +1 行。Composition は 500 行を超えるため、共通リソースの検査を専用ファイルへ置く。既存の Shell テストはそのまま使う。 |
| `tests/DebugStudio.App.Tests/AppResourceAssertions.cs` | 0 → 約 50〜80。Windows STA の App 起動リソースの検査を担当するテスト専用コード。App と実際の 6 枠を受け取って値を照合する。App の生成・終了、接続、ファイル操作は担当しない。 |
| `tools/DebugStudio/README.md` | 80 → 約 +3。project 表、製品数と WPF の対象、Linux filter が除外する project を実装後の構成に合わせる。Windows CI の定義は現行のまま。 |

新規ファイルは上記の独立した責務に分ける。既存型は移設前と同じ責務・行数を保ち、統合や細分化は行わない。

## 4. 実装計画

1. Windows solution に Foundation を登録し、汎用の 6 型を移す。型の namespace と App 内・テストの名前解決を同じ変更で更新する。App 固有の定義一覧、実行時 descriptor、変換器、VM は各所有箇所に置く。
2. `CommonStyles.xaml` を移し、App の merge URI 1 箇所を更新する。機能テンプレートは従来の辞書を使う。既存 6 枠の ID や configuration を触る必要が出れば差し戻し条件を確認する。
3. App singleton を生成する既存の合成テスト 1 件を拡張し、Windows STA で製品の App リソース初期化と 6 枠の合成を確認する。既存の transport・lifetime の assert は維持し、リソースの assert は専用ファイルに置く。テスト名と件数は保ち、CI の期待値 6 本・631 件に照合する。現況案内では project 表と冒頭の製品数を 9 に更新し、`net8.0-windows` は App と Foundation、`net8.0` は残る 7 製品と記す。「検査の所在」では Linux filter の対象から App・Foundation・App.Tests が外れることを記す。Phase D の harvest では [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §1 の製品数も 9 に更新する。
4. 定義の重複、参照の逆転、違う URI、Windows build・実行時の失敗は差し戻す。共通基盤に Shell/機能の責務や新しい公開 API が必要と分かった時は A を再開する。

## 5. テストとレビュー計画

- 小さな検査: 6 型を基準版と比較し、namespace・配置・役割説明以外の差分をゼロにする。AC2 は `ShellCompositionTests.AppCompositionRoot_既定でServerSessionTransportを組み込む` で実際の App の初期化を確認する。値の期待は基準版のソースで決める。`App.xaml` の宣言と読み込まれた URI を照合し、テストが別途作った辞書で代用しない。
- 差し戻し中の起点 filter: `FullyQualifiedName~ShellCompositionTests|FullyQualifiedName~ShellLayoutPersistenceTests|FullyQualifiedName~LogViewerViewModelTests|FullyQualifiedName~TelemetryWindowViewModelTests|FullyQualifiedName~CommandCorrelationTests`。原因を絞る確認に使い、実装の出口と判定 C では App.Tests 全件を実行する。
- Windows の実行条件: 対応済み Windows x64 の clean checkout の `tools/DebugStudio` を起点とし、基準版と GO 候補 head で `dotnet --version` と `dotnet --list-runtimes` の実出力を保存する。両版で同じ SDK を使い、対象の .NET 8 / Windows Desktop Runtime 8 を確認する。
- 判定 C の実行: 独立した担当が、基準版で `dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --list-tests` を実行して全ケースの一覧を保存する。DS-R1 の統合時と同じ 266 件が見込み。候補版の TRX は完全修飾メソッド名と Theory の引数表示で全ケースを照合する。ランナーが発行する GUID の一致は条件に含めない。列挙結果と件数が食い違う場合は、版と列挙方法を照合してから進める。
- 候補 head で `dotnet build DebugStudio.sln -c Release`、`dotnet build DebugStudio.Linux.slnf -c Release`、App.Tests 全件の順に実行する。各コマンドの終了コードと生ログを保全する。`$resultsDir` は今回専用の空ディレクトリの絶対パスとする。

```powershell
dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --blame --blame-hang-timeout 120s --blame-hang-dump-type none --logger 'trx;LogFileName=app.trx' --logger 'console;verbosity=normal' --results-directory $resultsDir
```

- App.Tests の合格: 同一実行の TRX に期待する全ケースが過不足・重複なく揃い、全件 `Passed` である。通常は終了コード 0 を確認する。非ゼロ終了時の例外は、同じ実行の生ログに Blame の設定した inactivity time の経過と `All tests finished running` の両方があり、全件完了後の testhost の停止だけが原因と確認できる場合に限る。この停止に伴う `Test host process crashed`、`Test Run Aborted` と TRX の `ResultSummary outcome="Failed"` は同じ停止の報告として扱う。これらの行の出力順には依存しない。AC2 の `Passed` は Dispatcher の終了後に返るため、今回の STA の後始末が完了した証拠にする。`IsBackground = true` は終了ハングを防げた証拠には使わない。別のクラッシュやランナーエラーがあれば例外を適用しない。ケースの失敗（STA の 30 秒タイムアウトを含む）は NO-GO、結果の欠落や停止原因の不明は判定未完了。終了コード・TRX・生ログ・生成された Blame の診断を保全する。 [DS-R1 の判定規則と結果](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/e25c850cc3f56af3ab270471e410c2809302719b/docs/handoff/DEBUGSTUDIO_REFACTOR_R1.md)
- 再取得: 合格した実行は取り直さない。原因不明のハングは記録を先に調べる。環境側の原因を特定して除去できた時に限り、同じ head で未成立の単位を 1 回まで取り直す。実装の失敗は B に差し戻し、head が変わった場合は工程の取り直し規則に従う。

| AC | 判定必須の検査 |
|---|---|
| AC1 | Windows solution と Linux filter build、project・XAML と全移動対象の静的照合。既存 CI は通常の統合チェックとして確認。 |
| AC2 | `DebugStudio.App.Tests.ShellCompositionTests.AppCompositionRoot_既定でServerSessionTransportを組み込む` と `App.xaml` の URI・順序の照合。 |
| AC3 | `DebugStudio.App.Tests.ShellCompositionTests` と `DebugStudio.App.Tests.ShellLayoutPersistenceTests` の全件。既存の 6 ID の受理、欠落・未知 ID の拒否、既定 6 枠と Document 判定を TRX で確認。全登録値と起動時の復元経路を基準版との差分で照合。 |
| AC4 | `DebugStudio.App.Tests.Features.LogViewer.LogViewerViewModelTests`、`DebugStudio.App.Tests.Features.Telemetry.TelemetryWindowViewModelTests`、`DebugStudio.App.Tests.CommandCorrelationTests` を含む App.Tests 全件と、3 型のソース比較。AC2 の App singleton の変更と同じ testhost で、他のケースも通ることを確認する。 |

- offline .NET の証拠の出所: 手元の独立した Windows 実行が必須。現行 GitHub Actions は通常成功時に個別 TRX を残さないため、緑だけを採用しない。
- 検証経路: 既存合成テストの `Application` 生成を置き換え、`IsBackground = true` の専用 STA スレッドで `App` を 1 度生成し `InitializeComponent()` を呼ぶ。STA でリソースと 6 VM を確認し、既存の寿命の assert と `DisposeAsync` による解放を保つ。WPF が予約する `OnStartup` が走らないようメッセージポンプを回さず、同じ STA の `finally` で `Dispatcher.InvokeShutdown()` を呼んで待機中の処理を破棄する。Dispatcher の終了後に完了または例外を返し、テスト側では最大 30 秒で結果を待つ。T1 も判定 C と同じ testhost のハング上限を付ける。ビルドや実行で未知が出たら、App の初期化、BAML 解決、STA の寿命を切り分け、製品経路の検査を成立させられなければ計画へ返す。
- 実行と引渡し: Phase B の実装は Cloud Linux。Windows の T1 と判定 C は DS-R1 で使用した対応済み Windows 環境の担当に分け、判定 C は実装から独立したセッションで行う。判定 C は task の開始確認後、対象 SHA・コマンド・TRX・生出力を既存 Artifact Storage にローカルで stage し、既存の非公開引継ぎ先に案内を残す。同じ Windows 環境の C′ 担当が別セッションで fetch し、照合と閲覧を行う。DS-R3 の正式な証拠は候補 head ができてから取得する。凍結前の疎通結果と保存経路の実績は §5.4 に記録した。
- 実行の見込み: DS-R1 の Windows での App.Tests 全 266 件は build 込みで 9.7 秒。DS-R3 の凍結前 Windows 疎通は、環境設定とテスト列挙を含めて 1 分 27 秒だった。通常は基準版の列挙、候補の App.Tests 全件、build 2 本を各 1 回、総計 15 分未満と見込む。再取得の条件が発動した場合は、該当単位を 1 回追加した費用を累計に含める。上振れ時は工程の費用規則に従う。
- 誤った実装の patch、高コスト証拠、判定 C の照合 script、人間の目視条件、Unity 統合試験: なし。
- 全回帰ゲート: 流さない。
- 機械検査: `git diff --check`、`pwsh tools/docs-audit.ps1`、配線・パス変更後に `pwsh tools/contract-audit.ps1`。
- A0/A1 主担当: Codex（OpenAI GPT-6）。
- 実装から独立した判定 C、さらに独立した C′ のセッションを設ける。利用可能なら別系列を優先し、実績は担当時に記す。

### 5.1 A2 の独立レビューと A3 の採否

| 担当と観点 | 固定入力 |
|---|---|
| 目的レビュー、別セッションの Codex（OpenAI GPT-6） | §1 の目的・利用者の原文のみ。SHA-256 `ac66c7c33645bc7cb38fc5440c39f1c7e3b10ccdab1d72129d0515efc4dda7c8` |
| アーキテクチャレビュー、別セッションの Codex（OpenAI GPT-6） | §0 の base と A1 copy。SHA-256 `740ad143b41d4d05dcf2dd9a90859ce06d6a7bbecfff8738e8d25d7a2a02c392` |
| 高リスクの代替構成レビュー、別セッションの Codex（OpenAI GPT-6） | §0 の base と A0 のみ。SHA-256 `533dacb2de62ecc4bf5811eb22df1c770b002e0e00b2dc858be8d32efee7aab8` |

A3 統合担当は Codex（OpenAI GPT-6）。各担当を新しいセッションで起動し、各回答まで所見を共有していない。同一系列のため共通の見落としはあり得る。判定 C と C′ は設計未関与の別セッションで行う。

| 指摘 | 採否と反映先 |
|---|---|
| 目的・代替構成。Shell と Viewer の相互参照や新しい利用者の入力を避け、実際の起動経路で既存の表示を確認する | 採用。依存と利用者の入力の範囲を維持し、AC2 を製品の `App.InitializeComponent()` と 6 枠のテンプレートの生成に強化した。実ウィンドウの起動・操作の検査は不採用。製品リソースの生成と既存の VM 操作テストで移設の影響を観測できる。ランチャー、モード選択、登録操作は不要。 |
| アーキテクチャ。テスト側で pack URI をロードするだけでは App 自体の merge 設定の回帰を取り逃がす | 採用。製品の App 初期化を唯一の lookup の起点にし、6 型のキーと既存の意味を照合する。アーキテクチャ側の App singleton 回避案は不採用。現行で唯一 Application を生成する合成テストを置き換えて競合を避ける。製品の OnStartup は起動しない。 |
| アーキテクチャ。Windows の既知の testhost stall と結果の受け渡し | 採用。120 秒のハング上限、TRX と自然終了の判定、STA の完了待機、Windows の担当・引渡し・疎通の確認点を §5 に明記した。 |
| アーキテクチャ・代替構成。互換判定と XML の実復元は入口が異なる | 採用。現行テストで証明できる範囲を AC3 に明記し、6 枠の全設定と再接続のコード差分を照合する。実際の XML の再接続と追加枠の復元を新規に検査する提案は DS-R4 へ保留。 |
| アーキテクチャ・代替構成。Linux filter の列挙だけでは推移参照が分からない | 採用。AC1 に全参照 graph の照合を追加する。native Linux run の追加は不採用。ここで判定する主張は WPF を引き込まないプロジェクト境界であり、既存 filter の build と参照 graph で閉じる。 |
| 代替構成。値型だけを共有し、live VM 付きの descriptor は App に保持する | 採用。固定の 6 枠、descriptor、AvalonDock への変換、Application の辞書合成を App に置く。共通型と辞書の project を分ける案は不採用。両方の現行利用者が Windows のため、参照と配布が 1 つで済む WPF project を選ぶ。 |
| アーキテクチャ再確認。Inspector のバインディング名と STA での起動回避 | 採用。AC2 の Inspector に `Properties` を指定し、`OnStartup` を予約する WPF のメッセージポンプを回さないことを §5 に明記した。 |

### 5.2 外部計画レビュー第 1 巡と採否

対象は revision 2 の head `3eaf9dc67440e116902bb98f18d6863dcf2b5142` と §0 の base。移設の範囲・参照方向・AC3 の境界は妥当とされた。Windows の実行は未実施。 [外部計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#pullrequestreview-6580724360)

| 所見 | revision 3 に反映したこと |
|---|---|
| 既知の終了ハングの判定（阻害） | 採用。DS-R1 と同じ証拠条件を §5 に指定し、欠落や原因不明を判定未完了とした。原因を特定して解消した場合の再取得も規定した。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#discussion_r5114337274) |
| App.Tests の対象と SDK の記録 | 採用。Application の変更が同一 testhost 全体に及ぶため、実装の出口と判定 C は全件とし、基準版の一覧と候補版の TRX を照合する。AC4 に Commands の検査を明記し、SDK とランタイム一覧を保存する。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#discussion_r5114337279) |
| STA の終了処理 | 採用。バックグラウンド STA と同一 STA での Dispatcher 終了を指定し、基準版の疎通で自然終了を確認する。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#discussion_r5114337284) |
| README と全体計画の記載 | 採用。README の構成表・製品数・WPF の対象・Linux filter、Phase D での全体計画の製品数を更新するよう §3・§4 に明記した。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#discussion_r5114337291) |

目的・利用者の原文、移設範囲と依存・所有の契約を維持したため、目的レビューと代替構成レビューの再実施は不要。アーキテクチャ担当の別セッション（Codex、OpenAI GPT-6）は、同じ固定 base と revision 3 の確認用 copy（SHA-256 `9e7e3c794a05f1644a2ea5234f90b1903f6195abf0eff56255041c4d7e4bfbb1`）で変更した Windows 検証を限定再確認した。ケース照合のキーと、既知の終了ハングを識別する生ログの条件を §5 に追記した。外部計画レビュー第 2 巡で、第 1 巡の指摘の解消と修正差分を照合する。凍結前に §5 の疎通と引渡しを確認する。

### 5.3 外部計画レビュー第 2 巡と採否

対象は revision 3 の `d07cbd7664f92883b4432f25fd90ee184397219d`。第 1 巡の App.Tests 全件実行と SDK 記録、STA の後始末、文書の更新箇所は解消を確認した。 [第 2 巡レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#pullrequestreview-6580761601)

終了ハングの残り 1 件を採用した。Linux の xUnit 試行で Blame が停止させた testhost にもクラッシュ表記が出たため、§5 で同一実行の終了時タイムアウトを識別するログと、AC2 の `Passed` が示す STA の終了を明記した。Windows の App.Tests が同じログを出すことは未確認として扱う。試行の前景スレッドに関する訂正も反映し、バックグラウンド指定をハング解消の証拠にしない。採否の条件は同じで、観測の読み方を修正したため、A2 の再実施は不要とした。 [終了ハングの指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#discussion_r5114370522) · [STA の補足](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#discussion_r5114370572)

`develop` の `bd19e911` から `0f754968` までは、DebugStudio の製品・テスト、Windows CI 定義、ワークフローと証拠の保存経路に差分がない。プロトコル生成設定の差分は Unity 側の出力先だけで、DebugStudio 側の生成物に変更はない。implementation base を `0f754968` に更新した。

### 5.4 凍結前の Windows 疎通

- `0f754968` に疎通用のテストだけを重ねた別ブランチの commit `604a5e392933d2e808ff15af7db46745a6d2c7da` で、Windows 上の App.Tests の列挙と全 266 ケースの `Passed`、testhost の自然終了を確認した。製品の `App.InitializeComponent()`、共通 Style、6 枠分のテンプレートの読み込み、VM の解放、同一 STA の `Dispatcher.InvokeShutdown()` を通した。試作の同期的な待機には xUnit1031 の警告が出た。実装では凍結済みの終了順序を満たす形で、同警告も確認する。試作のテストと workflow は実装ブランチに含めていない。 [Windows 疎通ジョブ](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53082759086/job/164376110577)
- 正式な判定・監査には、DS-R1 で別セッション間のローカル stage／fetch・閲覧が成立した Windows の経路を再利用する。今回の疎通は基準版の検査経路の確認であり、移設後の候補 head の正式な証拠は未生成。正式な引渡しは判定 C から証拠の監査への移行時に確認する。 [DS-R1 の Windows 判定・引継ぎ記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/e25c850cc3f56af3ab270471e410c2809302719b/docs/handoff/DEBUGSTUDIO_REFACTOR_R1.md#8-phase-c-と-phase-d)

revision 4 の AC1〜AC4、依存、所有と検証の合否は維持した。revision 5 は既存の検証経路の確認結果と、owner 指定の Cloud Phase B の引継ぎを記録する。

## 6. Phase B 実装結果

- 担当: Cloud Linux の Codex（OpenAI GPT-6）。開始時に凍結コミット `a5beb6ec20c537ca50fcbace61bdf669678f2da8`、clean HEAD、Draft PR #420 の head・引継ぎ SHA・base と §0 の凍結記録を照合した。
- MVVM 3 型、ドック登録のデータ 3 型、共通 Style 辞書を `DebugStudio.Wpf.Foundation` に移した。製品の直接参照追加は App → Foundation の 1 本。App が登録・6 枠の合成・機能テンプレート・XML 復元を引き続き所有する。
- 既存合成テストを製品の `App.InitializeComponent()` を通る専用 STA へ移した。辞書の順序・URI、Border の 5 プロパティ、実際に合成した 6 枠のテンプレートとバインディングを確認する。既存の transport・寿命の検査を保ち、VM の解放と Dispatcher 終了を確認してからテストへ完了を通知する。

### Cloud Linux で実施

- 静的照合: 6 型の一意な移設と namespace・役割説明以外のコード一致、6 枠の全登録値と XML 復元・再接続経路の一致、機能テンプレートの一致、共通辞書の pack URI とマージ順を確認。Linux filter の 12 project とその全推移参照を照合し、WPF への参照が入っていないことを確認した。App.Tests の既存テスト宣言に増減はなかった。
- .NET SDK 8.0.428 で `dotnet build DebugStudio.Linux.slnf -c Release` 成功。エラー 0 件。Contracts.Tests の `MsgPack015` 警告 2 件は同じ SDK の基準版でも再現した。
- `dotnet test DebugStudio.Linux.slnf -c Release --no-build` は 5 アセンブリ、365 件中 363 件成功、2 件失敗（終了コード 1）。`ElasticArtifactLayoutTests.Filebeat用artifactの既定パスを安定生成する` と `ElasticFilebeatConfigWriterTests.SampleConfigはL0永続化のflatNDJSONを監視する` は Windows のパス区切りを期待する。基準版でも同じ Linux 環境・SDK で同名、同じメッセージ、同じ失敗行を確認した。Export と Export.Tests は基準版と同じソース・参照関係で、Foundation への依存経路はない。
- `dotnet build DebugStudio.sln -c Release -p:EnableWindowsTargeting=true` の Linux クロスビルドが成功。エラー・警告 0 件。共通 Style の BAML は Foundation、App と機能テンプレートの BAML は App に入ることを確認した。
- `git diff --check` は指摘 0 件。`docs-audit` はエラー 0 件、既存の警告 7 件。`contract-audit -BaseRef 0f754968f927cfcc495e018b7204e6ab45b34bf3` はエラー・警告 0 件。

### 候補 head の更新と Windows の T1

- `133e4f72e726bf7b229e913c403532d13ea8b8ff` の後に、README の「検査の所在」へ、製品の `App.InitializeComponent()` を通す検査の対象と `AppResourceAssertions` へのリンクを加えた。この commit を implementation head とする。製品・テストの code は変わらない。
- `ShellCompositionTests.cs` は 960 → 1009 行（+62 / -13）で、§3 の見込み約 +10 行を超えた。増分は専用 STA の起動と Dispatcher の終了、解放を保証する `try/finally`、既存 assert の字下げで、使うのは App を生成する既存の合成テスト 1 件だけである。起動・終了と寿命の assert は同じ理由で変わり、§3 は App の生成・終了を `AppResourceAssertions.cs` の責務から外しているため、非分割とした。
- 対応済み Windows x64 の clean な detached checkout で、implementation head の App.Tests 全件を §5 のコマンドで 1 回実行した。SDK 10.0.401、`Microsoft.WindowsDesktop.App` 8.0.31 を含む環境。TRX は 266 件（重複 0）で全件 `Passed`、終了コード 0、自然終了。製品 App の初期化を通す合成テストも `Passed`。この環境のコンソール出力は日本語で、判定 C の証拠には使わない。
- Windows CI は `133e4f72e726bf7b229e913c403532d13ea8b8ff` に HANDOFF の記録だけを重ねた PR head で、6 アセンブリ・631 件（App.Tests 266 件）が成功し、終了 stall の救済を使っていないことを生ログで確認した。 [Windows CI](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53084230013)
- `git diff --check` は指摘 0 件、`docs-audit` はエラー 0 件・既存の警告 7 件、`contract-audit` はエラー・警告 0 件。

### 動作確認

対象なし（§5 に人間の目視・実操作の条件が無い）。

### 未実行と残る条件

- 候補 head の Windows ネイティブの solution／Linux filter ビルド、基準版でのケース列挙、判定用の App.Tests 全件は、Phase B では未実施。判定 C の独立した担当が §5 の手順で行い、証拠の stage／fetch は §5 の非公開引継ぎ経路を使う。
- 全回帰ゲートは計画どおり流さない。独立レビューと証拠の監査は未実施。

## 7. Phase C

発見 C と判定 C は完了。

### 発見 C

- 種別と対象: 発見（差し戻し 0 巡）。§0 の implementation base から head まで。GO 判定はしていない。evidence bundle は作らず、固定した commit の差分を直接読んだ。
- 構造適合: 責務マップと一致。計画外の責務・依存・公開 API は無い。6 型の定義は新 assembly に 1 つずつ、製品の参照追加は App → Foundation の 1 本、Linux filter の 12 project の推移参照に WPF の入口は無い。3 型の MVVM と値型の差分は namespace・役割説明だけ、XML の復元経路の差分は `using` だけ。
- STA の寿命: メッセージポンプを回さず、同じ STA の `finally` で Dispatcher を終了し、終了の確認後に完了を通知する。解放の同期待ちが相互待ちになる経路は見つからなかった。
- 行数の警報: `ShellCompositionTests.cs`（960 → 1009 行）は非分割妥当。500 行超は既存由来で、増分は App を生成する 1 件の起動・終了・解放に限られる。
- 阻害する findings: なし。
- 後続への入力:
  1. DS-R4 以降で App を使うテストを増やす時は、App と STA の起動を共有する形を先に決める。`Application` は 1 プロセスに 1 つで、2 件目の `new App()` は例外になる。独立レビューも同じ点を挙げた。
  2. DS-R5・R6 で機能別の辞書を足す時は、`AppResourceAssertions` が固定で照合する辞書 2 枚と 6 枠の期待値の更新を責務マップに入れる。
- 実行した検査: `git diff --check` は指摘 0 件、`contract-audit` はエラー・警告 0 件、`docs-audit` はエラー 0 件・既存の警告 7 件。App.Tests と build は流していない。
- 未確認: §6 の T1 と Cloud Linux の生の出力、実ウィンドウの操作、保存 XML の実際の再接続（後の 2 つは計画の対象外）。
- 担当・モデル: Claude Opus 5.6 の新しいセッション。計画と移設の実装（Codex、OpenAI GPT-6）とは別系列。外部実装レビューの 2 件は読む過程で見ている。

### 判定 C

- 種別と対象: 判定（1 回目）。§0 の implementation base から head まで。実行と判断は同じ担当。
- 判定: GO。AC1〜AC4 の証拠が候補 head で揃い、未解決の阻害指摘は無い。

| AC | 結果と根拠 |
|---|---|
| AC1 | 満たす。solution と Linux filter の build はどちらも終了コード 0、エラー 0 件。製品の参照追加は App → Foundation の 1 本。Foundation に製品参照・外部 package・リンクソース・friend・type forwarder は無く、公開型は移設した 6 型だけ。filter の 12 project は基準版と同じで、restore 結果に Windows Desktop は無い |
| AC2 | 満たす。名指しの合成テストが `Passed`。共通 Style と機能テンプレートの XAML は基準版と同文で、共通 Style の BAML は Foundation だけに入る |
| AC3 | 満たす。`ShellCompositionTests` 46 件と `ShellLayoutPersistenceTests` 8 件が全件 `Passed`。登録値と XML の復元・再接続の差分は `using` だけ。値型の ctor・既定値と enum の整数値は基準版と一致 |
| AC4 | 満たす。3 型は namespace を除いて同文で、build 済み assembly の公開・protected の member も一致。`LogViewerViewModelTests` 16 件、`TelemetryWindowViewModelTests` 8 件、`CommandCorrelationTests` 10 件を含む全件が AC2 と同じ実行で `Passed` |

- 実行（各 1 回、取り直しなし、`DOTNET_CLI_UI_LANGUAGE=en`）: 基準版の `--list-tests` は終了コード 0、14.1 秒。候補版は §5 の順に、solution の build（12.1 秒、既存の `MsgPack015` 警告 2 件）、Linux filter の build（2.8 秒）、App.Tests（7.2 秒）がどれも終了コード 0。
- テスト結果: 基準版の一覧 266 件と候補版の TRX 266 件は、完全修飾名と Theory の引数表示で過不足・重複なく一致し、全件 `Passed`。自然終了で、終了 stall の例外は使っていない。進行役も原本の TRX と一覧で同じ一致を確かめた。
- 環境: 両版とも SDK 10.0.401、`Microsoft.NETCore.App` と `Microsoft.WindowsDesktop.App` の 8.0.31 を含む。両 checkout は実行の前後とも clean。
- 機械検査: `git diff --check` は指摘 0 件、`contract-audit` はエラー・警告 0 件、`docs-audit` はエラー 0 件。
- 阻害する findings、後続への新しい入力、判定必須のうち未実行: なし。
- 未確認（計画の対象外）: 実ウィンドウの表示と操作、保存済み XML の実際の再接続、Linux 上の起動。
- 担当・モデル: Claude Opus 5.6 の新しいセッション。計画・実装・レビューに関与していない。発見 C・独立レビューと同じモデルなので、共通の盲点はありうる。

### 全回帰ゲート

- 状態: 流さない

### 外部実装レビュー

- owner の依頼による。読んだ head は `b6bba474516099bbab99afc91bc1f2ebbd8b53d9`（2027-01-01 受領）。阻害指摘 0 件、記録と文書の指摘 2 件。 [レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#pullrequestreview-6580952751)

| 指摘 | 採否 |
|---|---|
| `ShellCompositionTests.cs` の増分が見込みを超えた理由と分割判断の記録が無い | 採用。§6 に実際の増分と非分割の理由を記した。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#discussion_r5114542052) |
| README の検査の説明に、辞書と 6 枠のテンプレートの確認が無い | 採用。README に検査の対象とリンクを加え、implementation head を更新した。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420#discussion_r5114542055) |

## 8. Phase C′

独立レビューと証拠の監査は完了。

### 独立レビュー（1 巡目、全体）

- 担当方式: AI。受け取った決定記録は無い。固定入力の hash は全件一致し、完全 diff は commit 間の差分と一致した。
- 判定: 阻害する findings なし。AC1〜AC4 に反する実装は見つからなかった。T1 の TRX は 266 件（重複 0）で全件 `Passed`、終了コード 0、xUnit1031 の警告なし。
- 補助の試行: repo の外の複製で AC2 のテスト 1 件だけを流した。辞書の順序の逆転、誤った assembly 名、共通辞書の削除は、どれも 0.5 秒以内に失敗した。製品の `OnStartup` は、解放の同期待ちの間も走らなかった。判定 C の証拠には数えない。
- 後続への入力: 動作確認の要否の記録（§6 に反映）、判定 C の出力の言語（§0 の引継ぎ票に反映）、Phase D での全体計画の製品数と個別計画へのリンクの更新、DS-R4 以降で App を使うテストを増やす時の共有方法。
- 残存リスク: 保存済み XML からの再接続（DS-R4）と実ウィンドウの表示は、計画どおり実行で確かめていない。T1 の生ログに対象 head の SHA は無く、対応は §6 の記録による。
- 見られなかった範囲: Windows の solution／Linux filter のビルド、基準版の列挙との照合と App.Tests の実行、CI と Cloud Linux の生の出力。
- 独立性: 充足。計画・実装・発見 C に関与せず、発見 C と外部実装レビューの所見を受け取っていない。凍結版の §5.1〜§5.3 にある計画段階の採否は入力に含まれる。
- 担当・モデル: Claude Opus 5.6 の新しいセッション。発見 C と同じモデルなので、共通の盲点はありうる。

### 証拠の監査（1 巡目、最終）

- 担当方式: AI。受け取った決定記録は無い。
- 判定: PASS。阻害する findings なし。
- 取得・照合・閲覧: 監査用の取得案内だけで別セッションから取得した。package の hash は期待値と一致し、manifest の 93 file は sha256・size とも全件一致。完全 diff と凍結版は commit の内容と byte 一致。TRX、生ログ、終了コード、SDK・ランタイム、基準版の列挙を開いて読んだ。
- AC1〜AC4: すべて充足。実行の前後の HEAD は対象の commit と一致し、コマンドは計画どおり各 1 回、終了コードは全て 0。基準版の列挙 266 件と TRX 266 件は過不足・重複なし。候補版の App に共通 Style の BAML は残っておらず、旧い資源で通った可能性は無い。
- 後続への入力: 型情報と静的検査の出力に、実行時の HEAD と対象 DLL の hash を併記すると対応を直接示せる（今回は source と再実行で確認済み）。保存 XML の実際の再接続は DS-R4。
- 残存リスク: 実ウィンドウの起動・`OnStartup`・画面操作は観測していない（計画の対象外）。XML の再接続と MVVM の例外・`finally` の扱いは、主にソースの一致で示した。
- 監査できなかった範囲: build とテストは再実行していない。CI の対象 commit と implementation head の差は確かめていない（判定の根拠に使っていない）。
- 独立性: 充足。計画・実装・レビュー・判定に関わらず、PR、他の案内、他の担当の所見を読んでいない。
- 担当・モデル: Claude Opus 5.6 の新しいセッション。判定 C と同じモデルなので、共通の盲点はありうる。

## 9. Phase D

- 突き合わせ: 発見 C・独立レビュー・判定 C・監査の所見に食い違いは無く、阻害指摘は 0 件。外部実装レビューの 2 件は対応済み。
- マージ判断: owner が 2027-01-01T04:16Z に「監査が通ったらマージまで進めて、そのあと後始末して」と承認した。条件の監査は PASS。
- harvest: 全体計画の §0・§1・§4・§6 と作業台の索引へ移す。README の構成・検査の説明は implementation head に含む。
