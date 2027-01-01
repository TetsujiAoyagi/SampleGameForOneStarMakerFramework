# DS-R3　DebugStudio の WPF 共通基盤を分ける

## 0. 状態と引継ぎ

- type: slice
- status: A（A3 統合案、revision 2、未凍結）
- branch: `codex/debugstudio-refactor-r3`
- implementation base commit: `bd19e911c966ad54583bb2012d92419efc0b03e1`（着手時の `develop`）
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: high（WPF の assembly 参照、公開型の配置、XAML の読み込み元が変わる）
- owner: root（依頼者）
- created: 2027-01-01
- expires: 2027-03-31 または置換時
- harvest to: [DebugStudio の現況案内](../../tools/DebugStudio/README.md) のプロジェクト構成、[Viewer 分離プログラム](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §6 の DS-R4 以降への入力
- Phase A snapshot: 凍結後に Phase B・C・C′ へ案内、未生成
- Phase B result snapshot: B から発見 C・独立レビューへ案内、未生成
- evidence bundle: 判定 C から証拠の監査・D へ案内、未生成
- C′ blind bundle: 判定 C から証拠の監査へ案内、未生成
- 引継ぎ票: Phase A の外部計画レビュー担当が本案を確認する。統合担当は所見、Windows の疎通と担当、証拠の引渡しを確認し、owner の凍結判断と対象 revision を記録する。
- Workflow task: `ds-r3`。Cloud Linux の開始コマンドは `store-root-unavailable` を返した。対応済み Windows 環境で task を開始し、証拠は tracked HANDOFF の手順で扱う。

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
- 判定・停止規則: AC1〜AC4 の生の証拠が GO 候補 head で揃い、レビューの阻害指摘が解消した時点で GO。境界違反、互換性の差、必須証拠の欠落は NO-GO。条件を満たすために配置・依存・寿命の契約を変える必要があれば A に戻る。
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
| `tools/DebugStudio/README.md` | 80 → 約 +3。現行構成と依存を docs に反映する。Windows CI の定義は現行のまま。 |

新規ファイルは上記の独立した責務に分ける。既存型は移設前と同じ責務・行数を保ち、統合や細分化は行わない。

## 4. 実装計画

1. Windows solution に Foundation を登録し、汎用の 6 型を移す。型の namespace と App 内・テストの名前解決を同じ変更で更新する。App 固有の定義一覧、実行時 descriptor、変換器、VM は各所有箇所に置く。
2. `CommonStyles.xaml` を移し、App の merge URI 1 箇所を更新する。機能テンプレートは従来の辞書を使う。既存 6 枠の ID や configuration を触る必要が出れば差し戻し条件を確認する。
3. App singleton を生成する既存の合成テスト 1 件を拡張し、Windows STA で製品の App リソース初期化と 6 枠の合成を確認する。既存の transport・lifetime の assert は維持し、リソースの assert は専用ファイルに置く。テスト名と件数は保ち、CI の期待値 6 本・631 件に照合する。現況案内の project 表を更新する。
4. 定義の重複、参照の逆転、違う URI、Windows build・実行時の失敗は差し戻す。共通基盤に Shell/機能の責務や新しい公開 API が必要と分かった時は A を再開する。

## 5. テストとレビュー計画

- 小さな検査: 6 型を基準版と比較し、namespace・配置・役割説明以外の差分をゼロにする。AC2 は `ShellCompositionTests.AppCompositionRoot_既定でServerSessionTransportを組み込む` で実際の App の初期化を確認する。値の期待は基準版のソースで決める。`App.xaml` の宣言と読み込まれた URI を照合し、テストが別途作った辞書で代用しない。
- 差し戻し中の起点 filter: `FullyQualifiedName~ShellCompositionTests|FullyQualifiedName~ShellLayoutPersistenceTests|FullyQualifiedName~LogViewerViewModelTests|FullyQualifiedName~TelemetryWindowViewModelTests`。触った型の既存テストを検索で足す。
- 判定 C の限定 run: Windows x64 / .NET 8 の独立した実行担当が GO 候補 head で、`tools/DebugStudio` から `dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --filter <起点 filter> --blame --blame-hang-timeout 120s --blame-hang-dump-type none --logger trx --results-directory <今回専用の結果先>` を実行。同条件で `dotnet build DebugStudio.sln -c Release` と `dotnet build DebugStudio.Linux.slnf -c Release`。TRX の個別 test と build の終了結果を保全する。TRX で次表の対象名が揃い、全件成功・自然終了したことを確認する。0 件、途中打切り、終了コード非ゼロは判定に採らない。CI の既知の終了 stall 救済を限定 run に適用しない。

| AC | 判定必須の検査 |
|---|---|
| AC1 | Windows solution と Linux filter build、project・XAML と全移動対象の静的照合。既存 CI は通常の統合チェックとして確認。 |
| AC2 | `DebugStudio.App.Tests.ShellCompositionTests.AppCompositionRoot_既定でServerSessionTransportを組み込む` と `App.xaml` の URI・順序の照合。 |
| AC3 | `DebugStudio.App.Tests.ShellCompositionTests` と `DebugStudio.App.Tests.ShellLayoutPersistenceTests` の全件。既存の 6 ID の受理、欠落・未知 ID の拒否、既定 6 枠と Document 判定を TRX で確認。全登録値と起動時の復元経路を基準版との差分で照合。 |
| AC4 | `DebugStudio.App.Tests.Features.LogViewer.LogViewerViewModelTests` と `DebugStudio.App.Tests.Features.Telemetry.TelemetryWindowViewModelTests` の全件、および 3 型のソース比較。 |

- offline .NET の証拠の出所: 手元の独立した Windows 実行が必須。現行 GitHub Actions は通常成功時に個別 TRX を残さないため、緑だけを採用しない。
- 検証経路: 既存合成テストの `Application` 生成を置き換え、専用 STA スレッド上で `App` インスタンスを 1 度生成し `InitializeComponent()` を呼ぶ。リソースと 6 VM の確認までを STA で同期的に行い、既存の寿命の assert と後始末を保つ。WPF が予約する `OnStartup` を走らせないよう、`App.Run` や `Dispatcher.Run` / `PushFrame` でメッセージポンプを回さない。STA スレッドから完了・例外を返し、テストは最大 30 秒で結果を要求する。T1 も判定 C と同じ testhost のハング上限を付ける。ビルドや実行で未知が出たら、App の初期化、BAML 解決、STA の寿命のどこかを切り分ける。製品経路の検査を成立させられなければ計画へ返す。
- 実行と引渡しの状況: DS-R1 の Windows ローカル検証と Windows CI の成功履歴までは確認済み。今回の Windows 担当・利用枠・証拠の引渡し先と、新しい STA テスト経路は未確認。凍結前に担当と引渡し先を確定し、基準版で対象 filter、結果の取得、STA での製品 App 初期化と App リソースの読み取りを小さく確認する。対応済み Windows 環境で task を開始してから、判定 C が対象 SHA・コマンド・TRX・生出力を stage し、C′ に所見を除いた取得案内を渡す。
- 実行の見込み: Windows CI の基準 job は 2 分 11 秒。限定テストと build 2 本は各 1 回、総計 15 分未満を見込む。ローカル Windows の実費上限は凍結前の疎通で採り直し、上振れ時は工程の費用規則に従う。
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

目的・利用者の原文は維持した。AC1〜AC4 の目的と移設対象は同じで、統合時に実行経路と証拠の観測範囲を明確にした。変更した Windows 検証経路を外部計画レビューで照合する。凍結の前に §5 の疎通と引渡しを確認する。

## 6. Phase B 実装結果

未着手

## 7. Phase C

未実施

## 8. Phase C′

未実施

## 9. Phase D

未実施
