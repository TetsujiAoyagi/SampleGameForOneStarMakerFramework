# DebugStudio

Unity から受信したログ、階層、Inspector、Telemetry を調べる .NET 8 のツールです。Windows のデスクトップ画面と CLI の入口があります。CLI の起動とコマンドは [CLI の利用案内](src/DebugStudio.Cli/README.md) を参照してください。Viewer の移設設計は [作業台の索引](../../docs/README.md#作業台docshandoff) の「DebugStudio の Viewer 分離」から全体計画を開いてください。

## プロジェクト構成

[DebugStudio.sln](DebugStudio.sln) は製品 10 プロジェクトとテスト 7 プロジェクトを含みます。App と Wpf.Foundation と Wpf.Shell は WPF を使うためターゲットが `net8.0-windows` です。ほかの 7 製品プロジェクトは `net8.0` です。

| プロジェクト（`DebugStudio.` を省略） | 役割 | 直接の `ProjectReference` |
|---|---|---|
| [App](src/DebugStudio.App/DebugStudio.App.csproj) | 起動と終了、接続・表示・保存の組み立て、各機能の画面 | Client、Core、Export、Server、Wpf.Foundation、Wpf.Shell |
| [Wpf.Foundation](src/DebugStudio.Wpf.Foundation/DebugStudio.Wpf.Foundation.csproj) | 共通の MVVM 型、ドック登録用のデータ型、WPF Style 辞書 | なし |
| [Wpf.Shell](src/DebugStudio.Wpf.Shell/DebugStudio.Wpf.Shell.csproj) | ウィンドウ、AvalonDock のドック配置とその保存・復元 | Wpf.Foundation |
| [Cli](src/DebugStudio.Cli/DebugStudio.Cli.csproj) | 保存済みファイルの検索・比較・診断と実行中の App への要求 | Client、Contracts、Export |
| [Client](src/DebugStudio.Client/DebugStudio.Client.csproj) | DebugSocket の受信処理、CLI の通信クライアント | Contracts |
| [Contracts](src/DebugStudio.Contracts/DebugStudio.Contracts.csproj) | プロトコルの型とシリアライズ契約 | なし |
| [Core](src/DebugStudio.Core/DebugStudio.Core.csproj) | ログの保持・検索、階層・Inspector・コマンド・交渉状態、Telemetry と ServiceStatus の保持、通信契約と受信の振り分け | Contracts、Client |
| [Server](src/DebugStudio.Server/DebugStudio.Server/DebugStudio.Server.csproj) | WebSocket サーバー | なし |
| [Export](src/DebugStudio.Export/DebugStudio.Export.csproj) | 出力モデル、writer、Elastic 向けの変換と送信 | なし |
| [ElasticArtifactGen](src/DebugStudio.ElasticArtifactGen/DebugStudio.ElasticArtifactGen.csproj) | Elastic 用の定義ファイルの生成 | Export |

App からは Client と Core を経由して Contracts の型を参照できます。App のサーバー transport は Client の `internal` な `DebugSocketInboundRouter` を使います。Client は App と Cli.Tests に、App・Server・Export は App.Tests に、Wpf.Shell は App.Tests と Wpf.Shell.Tests に、Cli は Cli.Tests に内部型を公開しています。参照を調べる際はプロジェクト定義と合わせて確認してください。[サーバー transport](src/DebugStudio.App/Core/Services/DebugStudioServerSessionTransport.cs) · [Client](src/DebugStudio.Client/Properties/AssemblyInfo.cs) · [App](src/DebugStudio.App/Properties/AssemblyInfo.cs) · [Server](src/DebugStudio.Server/DebugStudio.Server/AssemblyInfo.cs) · [Export](src/DebugStudio.Export/Properties/AssemblyInfo.cs) · [Wpf.Shell](src/DebugStudio.Wpf.Shell/Properties/AssemblyInfo.cs)

## 起動、接続、終了

1. `App.OnStartup` が `AppCompositionRoot.OpenAsync` を呼びます。構成側は共有 Store、受信・出力サービス、登録した VM を組み立て、配置を復元してから CLI と `--listen` の順に受付を開始します。Log と Telemetry の自動保存は個別に初期化します。保存や CLI の初期化に失敗した場合は該当する資源を回収して起動を続けます。最初の `Show` までの起動失敗では、構成側が取得した資源を回収し、利用者別の `DebugStudio/startup-error.log` に原因を記録します。[起動](src/DebugStudio.App/App.xaml.cs) · [組み立て](src/DebugStudio.App/Core/Composition/AppCompositionRoot.cs)
2. 通常起動では Session の接続操作で Unity からの着信を待ち受けます。`--listen` では自動待受ループが同じ `SessionService` を使い、切断後も待受を再開します。`ConnectAsync` は待受開始前に Hierarchy・Inspector をクリアし、Telemetry・Command・capability をリセットします。Log は保持されます。接続成立後に Hello を送ります。切断・障害通知では Command・capability と、応答待ちの Inspector の状態を更新します。切断中に Hierarchy で選んだノードは、要求を送らず Inspector に未対応と表示します。[Session VM](src/DebugStudio.App/Features/Session/SessionWindowViewModel.cs) · [自動待受](src/DebugStudio.App/Core/Services/AutoListenService.cs) · [セッション](src/DebugStudio.App/Core/Services/SessionService.cs) · [リセット](src/DebugStudio.Core/Services/SessionResetPolicy.cs)
3. 手動起動と `--listen` は同じ終了処理を使います。最初の Close が受信・待受開始・CLI と GUI の送信受付を閉じ、レイアウトの保存、表示停止、Commands のタイマー停止を一度行います。通常の Close は後始末を待ってから閉じ直します。WPF が Close の取消しを無視して `OnClosed` に入った場合は、そこで同じ後始末の完了を待ちます。ウィンドウは App のサービスを参照せず、App が渡した「起動の取消し」と「終了の開始」だけを呼びます。[ウィンドウ](src/DebugStudio.Wpf.Shell/MainWindow.xaml.cs) · [受理境界](src/DebugStudio.App/Core/Services/SessionReceiveAdmission.cs)
4. 通信停止後も受理済みの Log と Telemetry が writer のキューに届くまで保存購読を維持します。writer の drain が終わってから残りの所有物を解放します。レイアウトや保存で失敗した場合は診断に残し、残りの解放を続けます。購読解除、listener の停止、診断の出力のどれか 1 つが失敗しても、同じ所有者の残りの解放を各 1 回試みます。最初の `Show` までの起動失敗の回収も同じ手順を使います。停止が 3 秒の上限を過ぎると通信の socket を中断しますが、受理済みの配送と writer の書き出しは上限なしで待ちます。受理した socket は `AbortOnCancelWebSocket` で包み、送受信の取消しを token でなく `Abort` で伝えます。`HttpListener` の WebSocket に token を直接渡すと、送信と受信の取消しが重なった時に内部の lock で停止するためです。[socket の包み](src/DebugStudio.App/Core/Services/AbortOnCancelWebSocket.cs)[終了手順](src/DebugStudio.App/Core/Composition/AppShutdown.cs) · [順序付き解放](src/DebugStudio.App/Core/Infrastructure/OrderedAsyncDisposable.cs) · [解放の補助](src/DebugStudio.App/Core/Infrastructure/ReleaseSteps.cs) · [診断の出力](src/DebugStudio.App/Core/Infrastructure/AppTrace.cs)

## ドックの 6 枠

Wpf.Shell がウィンドウと配置を受け持ち、機能や接続の型を参照しません。表示する枠、保存した配置に必ず要る 6 ID、テンプレート辞書、配置の保存先は App が渡します。App の一覧で、表示枠の定義、VM factory、機能のテンプレート辞書、表示停止を登録します。定義の ID は AvalonDock の `ContentId` に対応し、Shell VM が一覧の順序と ID の逆引きを持ちます。機能のテンプレート辞書は Window ごとに読み込み、別の辞書が同じキーを定義していれば起動を拒否します。[登録一覧](src/DebugStudio.App/Core/Composition/AppCompositionRoot.cs) · [必須 ID と辞書の検査](src/DebugStudio.App/Core/Composition/ToolWindowComposition.cs) · [Shell VM](src/DebugStudio.Wpf.Shell/ShellLayoutViewModel.cs)

| ID（一覧順） | 既定グループ / グループ内順序 | ドック種別 | 表示 |
|---|---|---|---|
| `session` | `left-stack` / 0 | Anchorable | [SessionPanel](src/DebugStudio.App/Features/Session/SessionPanel.xaml) |
| `logviewer` | `center-documents` / 0 | Document | [LogViewerView](src/DebugStudio.App/Features/Logcat/LogViewerView.xaml) |
| `hierarchy` | `left-stack` / 1 | Anchorable | 辞書内に埋め込まれた `HierarchyViewModel` のテンプレート |
| `inspector` | `right-stack` / 0 | Anchorable | 辞書内に埋め込まれた `InspectorViewModel` のテンプレート |
| `telemetry` | `bottom-stack` / 0 | Anchorable | [TelemetryPanel](src/DebugStudio.App/Features/Telemetry/TelemetryPanel.xaml) |
| `commands` | `bottom-stack` / 1 | Anchorable | [CommandPanel](src/DebugStudio.App/Features/Commands/CommandPanel.xaml) |

ドック外の接続バーとステータスバーの接続状態・セッション情報・交渉結果は、Session パネルと同じ VM にバインドします。ドック枠数は `Shell.Inventory.Count` から取得します。LogViewer はアンロードや VM の付け替えで購読と保留中の scroll を解除し、再表示で追尾を判定します。[ウィンドウ XAML](src/DebugStudio.Wpf.Shell/MainWindow.xaml) · [Session のテンプレート](src/DebugStudio.App/Features/Session/Templates.xaml) · [LogViewer の code-behind](src/DebugStudio.App/Features/Logcat/LogViewerView.xaml.cs)

既存の6 ID がそろった配置 XML では、大文字小文字を区別して各枠を実行中の VM に結び直します。新しい登録が XML にない場合は同じ種別と既定グループのドック位置に補います。必須 ID の欠落、未知・重複 ID、種別違い、読み込みや復元の失敗では、登録から生成した既定配置に戻ります。[復元](src/DebugStudio.Wpf.Shell/ShellLayoutCoordinator.cs) · [互換判定](src/DebugStudio.Wpf.Shell/ShellLayoutRestorePolicy.cs)

既存のグループと共有サービスを使って表示枠を増やす場合は、安定した ID、表示名、既定グループ内の順序、VM factory、テンプレート辞書と表示停止を一件登録します。例えば、Telemetry の履歴を下段で別の順序に並べる VM は、保持列と要素を共有するため、並べ替えや加工に表示用の値を作ります。[登録と実表示の検査](tests/DebugStudio.App.Tests/ToolWindowRegistrationTests.cs) · [短期履歴の生成](src/DebugStudio.Core/Stores/TelemetryStore.cs)

## 受信、CLI、自動保存

手動と自動待受のどちらも、サーバー transport から `SessionService` を経て `SessionMessageRouter` が共有 Store を更新します。自動保存の初期化に成功した場合、Log と Telemetry の各イベントは次の順で保存サービスに届きます。[サーバー transport](src/DebugStudio.App/Core/Services/DebugStudioServerSessionTransport.cs) · [振り分け](src/DebugStudio.Core/Services/SessionMessageRouter.cs)

1. 現在の試行から受理した入力で Store を更新します。VM の購読は Dispatcher に、入力と描画より低い優先度で更新を非同期に投入し、描画例外はその購読内で処理します。[受理境界](src/DebugStudio.App/Core/Services/SessionReceiveAdmission.cs) · [表示購読](src/DebugStudio.App/Core/Infrastructure/UiNotificationSubscription.cs)
2. 各 VM は現在の Store を描画時に読みます。Session の activity は文字列を受付順に保留し、再接続をまたいで最新 200 件を新しい順に表示します。[Session VM](src/DebugStudio.App/Features/Session/SessionWindowViewModel.cs)
3. 保存サービスは router のイベントをキューに入れ、writer がバックグラウンドで NDJSON に書き込みます。Telemetry は受信 envelope の `SessionId` で属性を引きます。[Log 保存](src/DebugStudio.App/Core/Services/LogPersistenceService.cs) · [Telemetry 保存](src/DebugStudio.App/Core/Services/TelemetryPersistenceService.cs)

Welcome は capability とセッション属性を更新します。Welcome や試行の終端が先に確定すると、その試行で遅れて返った Hello は交渉結果を更新しません。試行終了で取り消された CLI の command と inspect は既存の切断失敗として扱います。[Welcome の振り分け](src/DebugStudio.Core/Services/SessionMessageRouter.cs) · [capability](src/DebugStudio.Core/Stores/CapabilityStateStore.cs) · [CLI 読取り](src/DebugStudio.App/Core/Services/CliReadService.cs)

CLI は保存済み NDJSON を読み、`telemetry` で行を検索し、`compare` でセッションを比較し、`telemetry --frame-capture` でフレーム記録を診断します。[CLI の利用案内](src/DebugStudio.Cli/README.md)

稼働中の App への要求は CLI 受付を通り、Hierarchy は保持値を返し、Inspector は接続中に要求ごとに購読してから送信し、同じ `TargetId` の最初の応答を待ちます。GUI からの要求に対する応答も該当し得ます。Commands VM のタイマーと CLI コマンドの応答待ちタイムアウトは、同じ `CommandStore.ExpirePending` を呼び、呼出元の期限を保留中の全件に適用します。[CLI 入口](src/DebugStudio.Cli/Program.cs) · [CLI 受付](src/DebugStudio.App/Core/Services/DebugStudioCliControlService.cs) · [CLI 読取り](src/DebugStudio.App/Core/Services/CliReadService.cs) · [Commands VM](src/DebugStudio.App/Features/Commands/CommandWindowViewModel.cs) · [期限判定](src/DebugStudio.App/Core/Services/TransportCommandSender.cs)

## Telemetry の保持と利用先

| Core の Store 型 | 生成と現在の利用先 |
|---|---|
| [TelemetryStore](src/DebugStudio.Core/Stores/TelemetryStore.cs) | [組み立て](src/DebugStudio.App/Core/Composition/AppCompositionRoot.cs)が 1 個生成。[受信 router](src/DebugStudio.Core/Services/SessionMessageRouter.cs)が Telemetry と ServiceStatus を追加し、[接続前のリセット](src/DebugStudio.Core/Services/SessionResetPolicy.cs)がクリアする。表示と出力も同じインスタンスを使う。 |
| [TelemetryStoreSnapshot](src/DebugStudio.Core/Stores/TelemetryStoreSnapshot.cs) | 最新値・件数・短期履歴（既定で各 20 件）を持つ。[Telemetry VM](src/DebugStudio.App/Features/Telemetry/TelemetryWindowViewModel.cs)は `Changed` を更新の合図に使い、値は `GetSnapshot` で読み直す。`Changed` も同じ型の値を引数で渡すが、VM は使わない。 |
| [TelemetryRetainedSnapshot](src/DebugStudio.Core/Stores/TelemetryRetainedSnapshot.cs) | `GetRetainedSnapshot` が長期保持列（既定で各 256 件）を同じロックで複製する。[明示出力](src/DebugStudio.App/Core/Services/TelemetryExportService.cs)は Telemetry と ServiceStatus、[Elastic 送信](src/DebugStudio.App/Core/Services/ElasticTelemetryPushService.cs)は Telemetry を使う。 |

3 型が参照する他の製品型は Contracts.Protocol の型です。受信イベントに基づく自動保存と、保持列に基づく出力は、いずれもセッション属性を `SessionId` で引きます。属性 Store は Export のモデルを使い、接続前の Store リセットをまたいで属性を保持します。[セッション属性](src/DebugStudio.App/Core/Stores/TelemetrySessionAttributesStore.cs)

## 検査の所在

- Windows の [App.Tests](tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj) は `net8.0-windows` で App・Export・Server を直接参照します。[Wpf.Shell.Tests](tests/DebugStudio.Wpf.Shell.Tests/DebugStudio.Wpf.Shell.Tests.csproj) も `net8.0-windows` で、Wpf.Shell だけを参照します。この 2 つは実際の Window を表示するので、同時に流すとフォーカスを奪い合います。残る [Cli.Tests](tests/DebugStudio.Cli.Tests/DebugStudio.Cli.Tests.csproj)、[Contracts.Tests](tests/DebugStudio.Contracts.Tests/DebugStudio.Contracts.Tests.csproj)、[Core.Tests](tests/DebugStudio.Core.Tests/DebugStudio.Core.Tests.csproj)、[Export.Tests](tests/DebugStudio.Export.Tests/DebugStudio.Export.Tests.csproj)、[Server.Tests](tests/DebugStudio.Server.Tests/DebugStudio.Server.Tests/DebugStudio.Server.Tests.csproj) は `net8.0` です。[Linux 用フィルター](DebugStudio.Linux.slnf)には App・Wpf.Foundation・Wpf.Shell・App.Tests・Wpf.Shell.Tests を除く 7 製品と 5 テストが含まれ、[Windows CI](../../.github/workflows/debugstudio.yml) は全 solution を使います。
- Wpf.Shell 単体の検査は、製品と違う少数の枠を使い、移動した配置への追加枠の補完と再起動後の維持、必須 ID が欠けた配置での既定配置への復帰、表示できない定義の拒否を見ます。[ShellInventoryLayoutTests](tests/DebugStudio.Wpf.Shell.Tests/ShellInventoryLayoutTests.cs)
- 登録の検査は、製品の 6 枠と試験用の 7 枠目を同じ構築入口に通し、実際の Window で枠の順序、VM とテンプレートの対応、共通スタイル、不正な登録の拒否、途中で失敗した時の解放を見ます。起動の失敗・中止は子 process で `Application.Run()` の終了値と書き出しまで確認します。配置の検査は、既定配置と基準版の値の一致、旧 6 枠の復元、7 枠目の補完と再起動後の維持、不適合な XML での既定配置への復帰を見ます。[ToolWindowRegistrationTests](tests/DebugStudio.App.Tests/ToolWindowRegistrationTests.cs) · [AppStartupFailureTests](tests/DebugStudio.App.Tests/AppStartupFailureTests.cs) · [ShellLayoutRestoreTests](tests/DebugStudio.App.Tests/ShellLayoutRestoreTests.cs) · [ShellCompositionTests](tests/DebugStudio.App.Tests/ShellCompositionTests.cs) · [AppResourceAssertions](tests/DebugStudio.App.Tests/AppResourceAssertions.cs) · [ShellLayoutPersistenceTests](tests/DebugStudio.App.Tests/ShellLayoutPersistenceTests.cs)
- 待受の再開と停止、CLI 読取りの購読解除、`OrderedAsyncDisposable` 単体での失敗後も続く順序付き解放、writer 解放時のキュー書き出しをそれぞれ検査します。[AutoListenTests](tests/DebugStudio.App.Tests/AutoListenTests.cs) · [CliReadServiceTests](tests/DebugStudio.App.Tests/CliReadServiceTests.cs) · [ControlLifetimeTests](tests/DebugStudio.App.Tests/ControlLifetimeTests.cs) · [LogPersistenceServiceTests](tests/DebugStudio.App.Tests/LogPersistenceServiceTests.cs) · [TelemetryPersistenceServiceTests](tests/DebugStudio.App.Tests/TelemetryPersistenceServiceTests.cs)
- 描画の停止・例外と試行の遅着の隔離、実際の View を表示した時の選択・追尾の描画、受信・CLI・GUI 送信と Close の競合、`Application.Shutdown()` による強制終了（子 process）を検査します。終了の検査は、受理した ID と NDJSON を照合し、閉じた時に購読・通信・HttpClient が残っていない事を見ます。[NotificationIsolationTests](tests/DebugStudio.App.Tests/NotificationIsolationTests.cs) · [DisplayedViewTests](tests/DebugStudio.App.Tests/DisplayedViewTests.cs) · [ShutdownOverlapTests](tests/DebugStudio.App.Tests/ShutdownOverlapTests.cs)
- Core.Tests はログ検索・整形、階層と Inspector、コマンド相関、Hello と接続状態の遷移、受信時の更新・通知順を検査します。App.Tests は実際の組み立てで再接続後の画面・CLI・明示出力・自動保存を照合します。[受信](tests/DebugStudio.Core.Tests/SessionRouteTests.cs) · [共有状態](tests/DebugStudio.App.Tests/SharedStoreTests.cs)
- Core.Tests は camera、Kind / Payload、相関フィールドの複製と、追加時の通知、種別ごとの履歴・保持上限、保持コピー、Reset を検査します。[TelemetryStoreCloneTests](tests/DebugStudio.Core.Tests/Stores/TelemetryStoreCloneTests.cs) · [TelemetryStoreTests](tests/DebugStudio.Core.Tests/Stores/TelemetryStoreTests.cs)
- App.Tests は接続の成否を問わず接続試行前に両種の保持が空になり、後続の受信が同じ Store に届くことを検査します。短期履歴の表示順は VM のテストで確認します。[TelemetrySessionIntegrationTests](tests/DebugStudio.App.Tests/TelemetrySessionIntegrationTests.cs) · [TelemetryWindowViewModelTests](tests/DebugStudio.App.Tests/Features/Telemetry/TelemetryWindowViewModelTests.cs)

## Windows で検査と製品を動かす時の注意

- .NET 8 の runtime が既定の場所に無い PC では、SDK と .NET 8 の `Microsoft.NETCore.App`・`Microsoft.WindowsDesktop.App` を一つの root に置き、`DOTNET_ROOT`・`DOTNET_ROOT_X64`・`PATH` の先頭をそこへ向けます。runsettings の `DotNetHostPath` は親の testhost にしか効かず、子 process を起動する [AppStartupFailureTests](tests/DebugStudio.App.Tests/AppStartupFailureTests.cs) が runtime を見つけられません。`DOTNET_ROLL_FORWARD` で新しい版へ上げると、確かめたい .NET 8 での結果になりません。
- 普段の配置や保存データに触れずに製品を動かす時は、子 process の `USERPROFILE` を専用のフォルダーへ変えます。`LOCALAPPDATA` だけを変えても、保存先は普段のプロファイルのままです。製品は loopback の 5011（Unity の待受）と 5012（CLI の受付）を使うので、同時に二つは動かしません。
- 製品が保存する配置 XML は、宣言が utf-16、中身が UTF-8 です。ファイルから XML として直接開くと失敗するので、文字列として読んでから解析します。[保存](src/DebugStudio.Wpf.Shell/ShellLayoutPersistenceService.cs)
- 画面を UI Automation で読む時、Hierarchy の名前には深さに応じた先頭の空白が付き、接続中の状態は `Attached` と表示されます。`--listen` は切断後すぐ次の待受を始めるので、その時に Hierarchy は空になります。
