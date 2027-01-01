# DebugStudio

Unity から受信したログ、階層、Inspector、Telemetry を調べる .NET 8 のツールです。Windows のデスクトップ画面と CLI の入口があります。CLI の起動とコマンドは [CLI の利用案内](src/DebugStudio.Cli/README.md) を参照してください。Viewer の移設設計は [作業台の索引](../../docs/README.md#作業台docshandoff) の「DebugStudio の Viewer 分離」から全体計画を開いてください。

## プロジェクト構成

[DebugStudio.sln](DebugStudio.sln) は製品 9 プロジェクトとテスト 6 プロジェクトを含みます。App と Wpf.Foundation は WPF を使うためターゲットが `net8.0-windows` です。ほかの 7 製品プロジェクトは `net8.0` です。

| プロジェクト（`DebugStudio.` を省略） | 役割 | 直接の `ProjectReference` |
|---|---|---|
| [App](src/DebugStudio.App/DebugStudio.App.csproj) | WPF、接続・表示・保存の組み立て | Client、Core、Export、Server、Wpf.Foundation |
| [Wpf.Foundation](src/DebugStudio.Wpf.Foundation/DebugStudio.Wpf.Foundation.csproj) | 共通の MVVM 型、ドック登録用のデータ型、WPF Style 辞書 | なし |
| [Cli](src/DebugStudio.Cli/DebugStudio.Cli.csproj) | 保存済みファイルの検索・比較・診断と実行中の App への要求 | Client、Contracts、Export |
| [Client](src/DebugStudio.Client/DebugStudio.Client.csproj) | DebugSocket の受信処理、CLI の通信クライアント | Contracts |
| [Contracts](src/DebugStudio.Contracts/DebugStudio.Contracts.csproj) | プロトコルの型とシリアライズ契約 | なし |
| [Core](src/DebugStudio.Core/DebugStudio.Core.csproj) | Telemetry と ServiceStatus の最新値・履歴・保持 | Contracts |
| [Server](src/DebugStudio.Server/DebugStudio.Server/DebugStudio.Server.csproj) | WebSocket サーバー | なし |
| [Export](src/DebugStudio.Export/DebugStudio.Export.csproj) | 出力モデル、writer、Elastic 向けの変換と送信 | なし |
| [ElasticArtifactGen](src/DebugStudio.ElasticArtifactGen/DebugStudio.ElasticArtifactGen.csproj) | Elastic 用の定義ファイルの生成 | Export |

App からは Client と Core を経由して Contracts の型を参照できます。App のサーバー transport は Client の `internal` な `DebugSocketInboundRouter` を使います。Client は App と Cli.Tests に、App・Server・Export は App.Tests に、Cli は Cli.Tests に内部型を公開しています。参照を調べる際はプロジェクト定義と合わせて確認してください。[サーバー transport](src/DebugStudio.App/Core/Services/DebugStudioServerSessionTransport.cs) · [Client](src/DebugStudio.Client/Properties/AssemblyInfo.cs) · [App](src/DebugStudio.App/Properties/AssemblyInfo.cs) · [Server](src/DebugStudio.Server/DebugStudio.Server/AssemblyInfo.cs) · [Export](src/DebugStudio.Export/Properties/AssemblyInfo.cs)

## 起動、接続、終了

1. `App.OnStartup` が `AppCompositionRoot.CreateMainWindow` を呼びます。`CreateShellComposition` が Dispatcher を取得し、共有 Store、受信・出力サービス、6 個の ViewModel（VM）を組み立てます。Log と Telemetry の自動保存は個別に初期化し、一方が失敗しても起動は続きます。CLI の受付開始は `--listen` の待受開始より先に試みます。受付開始が失敗した場合は CLI サービスを破棄し、UI の起動を続けます。[起動](src/DebugStudio.App/App.xaml.cs) · [組み立て](src/DebugStudio.App/Core/Composition/AppCompositionRoot.cs)
2. 通常起動では Session の接続操作で Unity からの着信を待ち受けます。`--listen` では自動待受ループが同じ `SessionService` を使い、切断後も待受を再開します。`ConnectAsync` は待受開始前に Hierarchy・Inspector をクリアし、Telemetry・Command・capability をリセットします。Log は保持されます。接続成立後に Hello を送ります。切断・障害通知では Command・capability と、応答待ちの Inspector の状態を更新します。切断中に Hierarchy で選んだノードは、要求を送らず Inspector に未対応と表示します。[Session VM](src/DebugStudio.App/Features/Session/SessionWindowViewModel.cs) · [自動待受](src/DebugStudio.App/Core/Services/AutoListenService.cs) · [セッション](src/DebugStudio.App/Core/Services/SessionService.cs) · [リセット](src/DebugStudio.App/Core/Services/SessionResetPolicy.cs)
3. 手動起動と `--listen` は同じ終了処理を使います。最初の Close が受信・待受開始・CLI と GUI の送信受付を閉じ、レイアウトの保存、表示停止、Commands のタイマー停止を一度行います。通常の Close は後始末を待ってから閉じ直します。WPF が Close の取消しを無視して `OnClosed` に入った場合は、そこで同じ後始末の完了を待ちます。[ウィンドウ](src/DebugStudio.App/MainWindow.xaml.cs) · [受理境界](src/DebugStudio.App/Core/Services/SessionReceiveAdmission.cs)
4. 通信停止後も受理済みの Log と Telemetry が writer のキューに届くまで保存購読を維持します。writer の drain が終わってから残りの所有物を解放します。レイアウトや保存で失敗した場合は診断に残し、残りの解放を続けます。停止が 3 秒の上限を過ぎると通信の socket を中断しますが、受理済みの配送と writer の書き出しは上限なしで待ちます。[終了手順](src/DebugStudio.App/Core/Composition/AppShutdown.cs) · [順序付き解放](src/DebugStudio.App/Core/Infrastructure/OrderedAsyncDisposable.cs)

## ドックの 6 枠

定義の ID は AvalonDock の `ContentId` になります。組み立て側が生成した 6 VM を MainWindow VM が定義と組にし、Shell VM が固定順の一覧と ID の逆引きを持ちます。`App.xaml` が読み込む辞書で VM 型から表示を選びます。[定義](src/DebugStudio.App/Features/Shell/ShellLayoutDefinitions.cs) · [MainWindow VM](src/DebugStudio.App/Features/Shell/MainWindowViewModel.cs) · [Shell VM](src/DebugStudio.App/Features/Shell/ShellLayoutViewModel.cs) · [App.xaml](src/DebugStudio.App/App.xaml) · [テンプレート辞書](src/DebugStudio.App/Resources/ViewModelTemplates.xaml)

| ID（一覧順） | 既定グループ / グループ内順序 | ドック種別 | 表示 |
|---|---|---|---|
| `session` | `left-stack` / 0 | Anchorable | [SessionPanel](src/DebugStudio.App/Features/Session/SessionPanel.xaml) |
| `logviewer` | `center-documents` / 0 | Document | [LogViewerView](src/DebugStudio.App/Features/Logcat/LogViewerView.xaml) |
| `hierarchy` | `left-stack` / 1 | Anchorable | 辞書内に埋め込まれた `HierarchyViewModel` のテンプレート |
| `inspector` | `right-stack` / 0 | Anchorable | 辞書内に埋め込まれた `InspectorViewModel` のテンプレート |
| `telemetry` | `bottom-stack` / 0 | Anchorable | [TelemetryPanel](src/DebugStudio.App/Features/Telemetry/TelemetryPanel.xaml) |
| `commands` | `bottom-stack` / 1 | Anchorable | [CommandPanel](src/DebugStudio.App/Features/Commands/CommandPanel.xaml) |

ドック外の接続バーとステータスバーの接続状態・セッション情報・交渉結果は、Session パネルと同じ VM にバインドします。ステータスバー右端のドック枠数は `Shell.Inventory.Count` から取得します。LogViewer の View は `DataContext` が変わると旧 VM と表示ログ列の購読を外し、新しい VM に張り替えます。[ウィンドウ XAML](src/DebugStudio.App/MainWindow.xaml) · [LogViewer の code-behind](src/DebugStudio.App/Features/Logcat/LogViewerView.xaml.cs)

`MainWindow` の構築時に `ShellLayoutCoordinator` が XML を読み、シリアライザーが `ContentId` の集合を大文字小文字を区別して照合します。有効な XML は各 ID を既存の VM に結び直します。読み取れない XML、欠落・未知 ID、復元処理の失敗ではグループと順序による既定配置に戻ります。集合比較では XML 内の同一 ID の重複は検出できません。[復元](src/DebugStudio.App/Features/Shell/ShellLayoutCoordinator.cs) · [XML の検証・既定配置](src/DebugStudio.App/Features/Shell/ShellLayoutSerializerService.cs)

例えば既存の Telemetry 履歴を下段に別の並びで表示する箇所を増やすなら、現在の変更箇所は VM の組み立て、MainWindow VM と Shell VM の固定引数、ID・配置の定義、テンプレート辞書、購読の解放です。並べ替えや加工には表示用の値を作ってください。直近履歴の配列を取得しても、要素は保持列と共有されています。[組み立て](src/DebugStudio.App/Core/Composition/AppCompositionRoot.cs) · [短期履歴の生成](src/DebugStudio.Core/Stores/TelemetryStore.cs)

枠を増やすと、旧 XML には新しい `ContentId` がないため、次の起動で保存済みのレイアウトは既定配置に戻ります。テストも 6 枠に合わせて Shell VM を構築し、件数や ID 一覧を照合しているので、枠の追加に合わせて見直します。[配線の検査](tests/DebugStudio.App.Tests/ShellCompositionTests.cs) · [復元の検査](tests/DebugStudio.App.Tests/ShellLayoutPersistenceTests.cs)

## 受信、CLI、自動保存

手動と自動待受のどちらも、サーバー transport から `SessionService` を経て `SessionMessageRouter` が共有 Store を更新します。自動保存の初期化に成功した場合、Log と Telemetry の各イベントは次の順で保存サービスに届きます。[サーバー transport](src/DebugStudio.App/Core/Services/DebugStudioServerSessionTransport.cs) · [振り分け](src/DebugStudio.App/Core/Services/SessionMessageRouter.cs)

1. 現在の試行から受理した入力で Store を更新します。VM の購読は Dispatcher に、入力と描画より低い優先度で更新を非同期に投入し、描画例外はその購読内で処理します。[受理境界](src/DebugStudio.App/Core/Services/SessionReceiveAdmission.cs) · [表示購読](src/DebugStudio.App/Core/Infrastructure/UiNotificationSubscription.cs)
2. 各 VM は現在の Store を描画時に読みます。Session の activity は文字列を受付順に保留し、再接続をまたいで最新 200 件を新しい順に表示します。[Session VM](src/DebugStudio.App/Features/Session/SessionWindowViewModel.cs)
3. 保存サービスは router のイベントをキューに入れ、writer がバックグラウンドで NDJSON に書き込みます。Telemetry は受信 envelope の `SessionId` で属性を引きます。[Log 保存](src/DebugStudio.App/Core/Services/LogPersistenceService.cs) · [Telemetry 保存](src/DebugStudio.App/Core/Services/TelemetryPersistenceService.cs)

Welcome は capability とセッション属性を更新します。Welcome や試行の終端が先に確定すると、その試行で遅れて返った Hello は交渉結果を更新しません。試行終了で取り消された CLI の command と inspect は既存の切断失敗として扱います。[Welcome の振り分け](src/DebugStudio.App/Core/Services/SessionMessageRouter.cs) · [capability](src/DebugStudio.App/Core/Stores/CapabilityStateStore.cs) · [CLI 読取り](src/DebugStudio.App/Core/Services/CliReadService.cs)

CLI は保存済み NDJSON を読み、`telemetry` で行を検索し、`compare` でセッションを比較し、`telemetry --frame-capture` でフレーム記録を診断します。[CLI の利用案内](src/DebugStudio.Cli/README.md)

稼働中の App への要求は CLI 受付を通り、Hierarchy は保持値を返し、Inspector は接続中に要求ごとに購読してから送信し、同じ `TargetId` の最初の応答を待ちます。GUI からの要求に対する応答も該当し得ます。Commands VM のタイマーと CLI コマンドの応答待ちタイムアウトは、同じ `CommandStore.ExpirePending` を呼び、呼出元の期限を保留中の全件に適用します。[CLI 入口](src/DebugStudio.Cli/Program.cs) · [CLI 受付](src/DebugStudio.App/Core/Services/DebugStudioCliControlService.cs) · [CLI 読取り](src/DebugStudio.App/Core/Services/CliReadService.cs) · [Commands VM](src/DebugStudio.App/Features/Commands/CommandWindowViewModel.cs) · [期限判定](src/DebugStudio.App/Core/Services/TransportCommandSender.cs)

## Telemetry の保持と利用先

| Core の Store 型 | 生成と現在の利用先 |
|---|---|
| [TelemetryStore](src/DebugStudio.Core/Stores/TelemetryStore.cs) | [組み立て](src/DebugStudio.App/Core/Composition/AppCompositionRoot.cs)が 1 個生成。[受信 router](src/DebugStudio.App/Core/Services/SessionMessageRouter.cs)が Telemetry と ServiceStatus を追加し、[接続前のリセット](src/DebugStudio.App/Core/Services/SessionResetPolicy.cs)がクリアする。表示と出力も同じインスタンスを使う。 |
| [TelemetryStoreSnapshot](src/DebugStudio.Core/Stores/TelemetryStoreSnapshot.cs) | 最新値・件数・短期履歴（既定で各 20 件）を持つ。[Telemetry VM](src/DebugStudio.App/Features/Telemetry/TelemetryWindowViewModel.cs)は `Changed` を更新の合図に使い、値は `GetSnapshot` で読み直す。`Changed` も同じ型の値を引数で渡すが、VM は使わない。 |
| [TelemetryRetainedSnapshot](src/DebugStudio.Core/Stores/TelemetryRetainedSnapshot.cs) | `GetRetainedSnapshot` が長期保持列（既定で各 256 件）を同じロックで複製する。[明示出力](src/DebugStudio.App/Core/Services/TelemetryExportService.cs)は Telemetry と ServiceStatus、[Elastic 送信](src/DebugStudio.App/Core/Services/ElasticTelemetryPushService.cs)は Telemetry を使う。 |

3 型が参照する他の製品型は Contracts.Protocol の型です。受信イベントに基づく自動保存と、保持列に基づく出力は、いずれもセッション属性を `SessionId` で引きます。属性 Store は Export のモデルを使い、接続前の Store リセットをまたいで属性を保持します。[セッション属性](src/DebugStudio.App/Core/Stores/TelemetrySessionAttributesStore.cs)

## 検査の所在

- Windows の [App.Tests](tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj) は `net8.0-windows` で App・Export・Server を直接参照します。残る [Cli.Tests](tests/DebugStudio.Cli.Tests/DebugStudio.Cli.Tests.csproj)、[Contracts.Tests](tests/DebugStudio.Contracts.Tests/DebugStudio.Contracts.Tests.csproj)、[Core.Tests](tests/DebugStudio.Core.Tests/DebugStudio.Core.Tests.csproj)、[Export.Tests](tests/DebugStudio.Export.Tests/DebugStudio.Export.Tests.csproj)、[Server.Tests](tests/DebugStudio.Server.Tests/DebugStudio.Server.Tests/DebugStudio.Server.Tests.csproj) は `net8.0` です。[Linux 用フィルター](DebugStudio.Linux.slnf)には App・Wpf.Foundation・App.Tests を除く 7 製品と 5 テストが含まれ、[Windows CI](../../.github/workflows/debugstudio.yml) は全 solution を使います。
- 配線の検査は固定の 6 枠と VM の対応、非公開フィールド経由での transport の型と、所有物への参照が破棄後に外れることを確認します。製品の `App.InitializeComponent()` を通す検査では、読み込んだ辞書の順序と読み込み元、共通の Border スタイルの値、6 枠の VM 型に対応するテンプレートの解決と生成も確認します。レイアウトの検査は、既定配置に 6 枠が揃い LogViewer だけが Document になることと、欠落・未知 ID の拒否を確認します。[ShellCompositionTests](tests/DebugStudio.App.Tests/ShellCompositionTests.cs) · [AppResourceAssertions](tests/DebugStudio.App.Tests/AppResourceAssertions.cs) · [ShellLayoutPersistenceTests](tests/DebugStudio.App.Tests/ShellLayoutPersistenceTests.cs)
- 待受の再開と停止、CLI 読取りの購読解除、`OrderedAsyncDisposable` 単体での失敗後も続く順序付き解放、writer 解放時のキュー書き出しをそれぞれ検査します。[AutoListenTests](tests/DebugStudio.App.Tests/AutoListenTests.cs) · [CliReadServiceTests](tests/DebugStudio.App.Tests/CliReadServiceTests.cs) · [ControlLifetimeTests](tests/DebugStudio.App.Tests/ControlLifetimeTests.cs) · [LogPersistenceServiceTests](tests/DebugStudio.App.Tests/LogPersistenceServiceTests.cs) · [TelemetryPersistenceServiceTests](tests/DebugStudio.App.Tests/TelemetryPersistenceServiceTests.cs)
- 描画の停止・例外と試行の遅着の隔離、実際の View を表示した時の選択・追尾の描画、受信・CLI・GUI 送信と Close の競合、`Application.Shutdown()` による強制終了（子 process）を検査します。終了の検査は、受理した ID と NDJSON を照合し、閉じた時に購読・通信・HttpClient が残っていない事を見ます。[NotificationIsolationTests](tests/DebugStudio.App.Tests/NotificationIsolationTests.cs) · [DisplayedViewTests](tests/DebugStudio.App.Tests/DisplayedViewTests.cs) · [ShutdownOverlapTests](tests/DebugStudio.App.Tests/ShutdownOverlapTests.cs)
- Core.Tests は camera、Kind / Payload、相関フィールドの複製と、追加時の通知、種別ごとの履歴・保持上限、保持コピー、Reset を検査します。[TelemetryStoreCloneTests](tests/DebugStudio.Core.Tests/Stores/TelemetryStoreCloneTests.cs) · [TelemetryStoreTests](tests/DebugStudio.Core.Tests/Stores/TelemetryStoreTests.cs)
- App.Tests は接続の成否を問わず接続試行前に両種の保持が空になり、後続の受信が同じ Store に届くことを検査します。短期履歴の表示順は VM のテストで確認します。[TelemetrySessionIntegrationTests](tests/DebugStudio.App.Tests/TelemetrySessionIntegrationTests.cs) · [TelemetryWindowViewModelTests](tests/DebugStudio.App.Tests/Features/Telemetry/TelemetryWindowViewModelTests.cs)
