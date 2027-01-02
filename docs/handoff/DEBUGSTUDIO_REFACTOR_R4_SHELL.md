# DebugStudio の Shell を独立させる（DS-R4-3）

## 0. メタデータ

- type: slice
- status: 判定 C は GO、証拠の監査は PASS。Phase D の記録。次の commit で知見を移し、この file を削除する
- task: `ds-r4-3`
- branch: `codex/debugstudio-r4-3`
- implementation base commit: `f5c4c3a9320de724299350800f18f1b50829a68d`（`develop`、PR #430 のマージ）
- implementation head commit: `1f91f7adfecc2ef5e8900af7621adbfe1064b4d7`
- A3 凍結記録: 2027-01-02（UTC）、依頼者（owner）が承認（「阻害の指摘なし凍結しよ」）。対象は revision 4、commit `f21d20455a8df873a040ae1323bf0f57dac0d038` の内容。[最終の外部計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#pullrequestreview-6588733260)と、その後の再確認で未解決の指摘なし
- risk: high（assembly の参照と WPF の起動・終了境界を変更する）
- owner: root（依頼者）
- created: 2027-01-02
- expires: 2027-03-31 または置換時
- harvest to: [現況案内](../../tools/DebugStudio/README.md) と [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §4・§6
- Phase A snapshot / Phase B result snapshot / evidence bundle / C' blind bundle: 独立レビュー 2 巡分と証拠の監査 2 巡分の blind 入力（判定の生の証拠を含む）をローカル固定済み（未昇格）。所見と判定の記録は別の bundle に分ける。取得案内は Git 外
- 引継ぎ票: 次の担当は進行役。Phase D の保存・引渡し確認、知見の移動、最終 head の CI の確認、マージ、後始末を行う。実装の差分は上の implementation head で止まり、この後の変更は文書だけ。
  - Workflow task `ds-r4-3` は対応済み Windows で開始済み（version 1）。

## 1. 目的と対象外

- 目的: DebugStudio のウィンドウとドック配置の責務を独立させ、後続で Viewer を別プロジェクトに移すときに Shell の変更を要しない構造にする。利用者は既存の表示・配置・接続・終了をそのまま使える。
- 利用者: DebugStudio で Unity の状態を観測する開発者と、DebugStudio に Viewer を追加・保守する開発者。
- 現況: R4-1 は描画通知と終了を隔離した（[#426](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426)）。R4-2 は App の登録一覧から 6 枠・辞書を組み合わせ、旧 XML と追加枠の復元を成立させた（[#430](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430)）。現在は App が MainWindow、AvalonDock、配置保存も持つ。通信停止の修正 #434 と CLI 試験の修正 #435 は基準版に含まれる。
- 対象外: Viewer・Store・通知契約の別 assembly 化、通信・描画・期限処理の再設計、UI・プロトコル・保存形式変更、Unity、プラグイン探索。製品の登録は現行 6 枠。7 枠目は試験だけに置く。

| UC | 利用者が操作・宣言するもの | 機械が決めるもの |
|---|---|---|
| 起動し観測する | 利用者が手動待受または既存の `--listen` を選ぶ。接続の開始方法を選ぶため | App が起動時に接続入口と既存 6 枠を用意し、一つの Session VM を枠・接続バー・状態欄で使う |
| 並べ替えて閉じ、再起動する | 利用者が調査に必要な位置・寸法・選択を既存操作で変更し、通常の Close を行う | 既存パスから読み、同じ ID の VM に結び直す。保存先・移行・再接続のための追加操作はない |
| 同じ型の配置を使う Viewer を保守する | 開発者が App の既存登録で安定 ID・種別・配置・辞書・VM を宣言する。追加する表示を特定するため | App が宣言順に組み合わせ、Shell が既存の配置規則で表示する。既存のグループ・ドック種別で足りる機能は Shell のコードと XAML の編集を要しない |

## 2. 意思決定と受け入れ境界

このスライスが答える問いは、R4-2 の境界を一つの製品として通したまま、Shell を機能・接続から独立した Windows ライブラリにできるか。

- **I1 依存:** Shell 自身が App・機能・Core／通信の型を参照し、または機能別のリソース名や URI を組み立てて解決する経路がない。App の製品コードに AvalonDock の型・XAML の直接利用がない。Shell が App から渡された WPF 辞書を適用して WPF が表示型を解決する経路と、App の出力に AvalonDock が推移依存として同梱される経路は必要。起点は `MainWindow.xaml(.cs)`、`AppCompositionRoot.Inputs.DockingInitializing`、`ToolWindowComposition.Validate`、辞書 URI、プロジェクト参照と friend。実行時の BAML 解決は Windows で確認する。
- **I2 配置と表示:** 同じ XML と組合せで、旧 6 枠の選択・寸法・順序・戻り先・表示内容と、現在の操作での再起動を維持する。故障 XML は既定配置へ全体復帰する。起点は `ShellLayoutRestorePolicy` → 一時 manager → `ShellLayoutCoordinator` → `ShellLayoutSupplement`、App の辞書、Session の部品と `MainWindow` の binding。製品の旧配置比較は Windows で確認する。
- **I3 起動・終了:** 初回表示に失敗・取消した場合に保存する、資源を二重解放する、受付済みの保存より早く writer を解放する、または UI の終了待ちが Dispatcher に戻る処理を待って停止する経路がない。起点は `OpenAsync`、`MainWindow.OnClosing/OnClosed`、`AppStartup.Recover`、`App.OnExit`、`AppShutdown.Begin/CompleteAsync`。STA 上での初回 Show と強制終了は Windows で確認する。
- **S1:** App を参照しない Shell 単体の Windows テストで、合成の登録数を変えて配置を生成・保存・復元できる。
- **S2:** 製品の通常起動と `--listen` の両方で Windows 上のリソース、接続、表示、配置保存、プロセス終了を確認できる。

| 条件 | 観測する結果 |
|---|---|
| AC1（I1・S1） | Shell の直接 project 参照は Foundation のみ。製品で AvalonDock の明示参照、型、XAML URI を持つのは Shell のみ。Shell 単体のビルドとテストには App・機能の参照・辞書・VM が要らない。単体テストは、既定と違う枠へ移して保存した合成 2 枠から 3 枠へ増やし、移動先が保たれたまま既存枠が元の VM に結び直され、追加枠が一つだけ同じ規則で補われることを観測する。同じ XML から合成の必須 ID を欠かせたときだけ既定配置へ戻る。非対応の配置・種別・グループは Shell の組合せでも早期に拒否し、既定配置で枠が欠けた状態を表示しない。 |
| AC2（I2） | 基準版が保存した非既定幅・高さを含む旧 6 枠 XML と、基準版がそれを再読込して観測した配置を対照にする。候補版 6 枠は ID・種別・live VM・順序・幅・高さ・選択・浮動・非表示・auto-hide とその表示辺・戻り先を維持する。対照には、左幅・右幅・下部高さがそれぞれ既定と違う値で観測に残る状態と、複数のタブを持つ枠で既定でないタブを選んだ状態を含める。候補版 7 枠では旧枠の比較が一致し、再保存・再起動後も追加は一つだけ。必須 ID の欠落・未知・重複・種別違い・壊れた XML と適用時例外は、同じ製品登録で入力 XML が無い場合の全体観測と一致する。故障用 XML は寸法を含む複数の非既定状態を持たせ、妥当な一部だけを適用しても合格しない構成にする。復元だけで XML を書き換えない。 |
| AC3（I1・I2、S2） | 実 Window で 6 枠を順に表示し、各 View の型と live VM に結び付いた DataContext を確認する。専用の View 型が無い Hierarchy と Inspector は、live VM の一覧を表示する ListView で確認する。辞書の単独ロードではこの観測を代用しない。浮動した LogViewer も既存の表示経路を通る。Foundation の辞書は製品起動で解決し、Session の接続バー・状態欄・枠は同じ VM。競合する辞書キーは明示失敗し、途中まで作った VM を解放する。テスト 7 枠は App の登録だけで通る。表示中の Hierarchy 選択・LogViewer の追尾・再接続は R4-1 の結合検査で観測する。 |
| AC4（I3・S2） | 初回 Show が失敗または取消されたら回収し、配置を保存しない。強制終了が回収と重なっても同じ回収完了を待つ。通常／自動待受の Close で受付を先に閉じ、配置保存を一度試み、受理済み Log・Telemetry の配送と書き出しを待つ。保存例外でも後続を進め、通常の製品 Close は終了値 0。正常な再 Close で保存が二度呼ばれる、WPF が取消しを無視する時に未完の保存を残す、のいずれも不合格。 |

分割しない。分離前に通知・終了と登録・復元が別 PR で入っており、ここで新しく確かめる単位は、その境界を跨ぐ一つの Shell 移設。参照だけを増やし製品を旧 Shell で動かす段階には、独立した受け入れ価値がない。LogViewer は DS-R5、残りの Viewer・定期処理は DS-R6、製品参照の恒久ガードは DS-R7 が扱う。

判定は AC1〜4 の固定 head の証拠が揃えば GO。反証があれば NO-GO、未取得なら未完了。必要な条件が揃った時点で終了する。例外承認・未決の価値判断は、現時点でなし。決定記録は §5.6。

## 3. 責務マップ

製品 namespace は `DebugStudio.Wpf.Shell`。単一の STA で Window と配置を所有する。App のサービスの寿命は App が所有する。

| ファイル・配置 | 責務、依存と境界 | 規模の見込みとテスト |
|---|---|---|
| `src/DebugStudio.Wpf.Shell/MainWindow.xaml(.cs)` | Window、AvalonDock、UI 側の Closing/Closed とレイアウト復元。App は不透明な生成済み VM・テンプレート、本番レイアウトパス、`Action` の起動取消しと `Func<Action, Task>` の終了開始を渡す。公開は Window の生成・初期化・初回表示の完了・回収後 Close に必要な面。Docking と試験用の復元直前・Closed ハンドルは internal | XAML 57 行、コード約 114 行、増分 30 行以内。既存子プロセスと WPF 統合テスト |
| `MainWindowViewModel.cs`、`ShellLayoutViewModel.cs`、`ToolWindowDescriptorViewModel.cs` | 表示と在庫、安定 ID と既定の位置、抽象化された WPF 内容。外部から供給された必須 ID は ordinal で照合し、空・重複・未登録の ID を拒否して、外から変更できないコピーを inventory と共に保持する。Shell は製品固有の 6 ID を持たない。入力は Foundation の値・object・WPF テンプレート。App が組合せを作るための ctor と binding getter、および `ShellLayoutViewModel.ValidateDefinitions` を公開し、配置の規則を App の事前検証と Shell の初期化で共用する | 現行 25・36・44 行。各増分 20 行以内。在庫と必須 ID の同一スナップショットを逆引きと一緒に保持するため、在庫の行数が 50% 以上増えても責務は分割しない。旧テスト用の descriptor コンストラクタは新規公開面にせず、テストは定義を明示して現行の ctor を使う。Shell 単体と製品 6/7 枠 |
| `ShellLayoutCoordinator.cs`、`ShellLayoutRestorePolicy.cs`、`ShellLayoutSerializerService.cs`、`ShellLayoutSupplement.cs`、`ShellLayoutPersistenceService.cs` | 順に画面へ適用、XML の構造と必須 ID 検査、AvalonDock の変換、欠けた追加枠の補完、ファイル I/O。Window が所有する internal 実装。配置先は App から渡された値で、既定パスを決める `CreateDefaultLayoutFilePath` は App へ移す。現行の XML・適用順・失敗復帰を保つ | 現行 117・52・200・146・93 行。各増分 15 行以内。既存復元・永続化と Shell 単体 |
| App の `Core/Composition/{AppCompositionRoot,ToolWindowComposition}.cs`、`App.xaml.cs` | App が 6 つの必須 ID、配置先、生成・辞書の検証、全体の寿命を管理。登録の検証は最初の factory より前に Shell の `ValidateDefinitions` を呼ぶ。ID と配置・種別・グループの検証規則を App に二重定義しない。現行 profile の layout と startup-error のパスを同じディレクトリから導出。Window 側に移る型を参照して組み立てる。App の試験用入力は AvalonDock に依存しない。App に対する Shell の friend は作らない | 組合せ起点は現行約 360 行。増分 40 行以内。登録失敗・終了・製品実行 |
| App の `AppStartup.cs` / `AppShutdown.cs` | 起動の回収と終了の所有。App の Window 型参照を Shell に置換し、App 側で既存の `AppShutdown.Begin` に配置保存の処理を渡す。Scope の受理締切、writer drain、Session、共有資源の解放は既存メソッドが所有 | 本体の順序を維持。組合せの型差分と子プロセス観測 |
| `DebugStudio.Wpf.Shell.csproj`、`DebugStudio.App.csproj`、テストと solution／CI | Shell は net8.0-windows、UseWPF、AvalonDock 4.74.1、Foundation。App の AvalonDock PackageReference は Shell へ移す。Shell の friend は App.Tests と Wpf.Shell.Tests のみ。App.Tests は従来の製品結合・障害注入を持ち、少数登録の新テストは `tests/DebugStudio.Wpf.Shell.Tests` に置く。既存の `DebugStudioStaHost` は製品の `App` を生成するので共用せず、Shell.Tests は素の `Application` を一つ持つ自前の STA ホストを置く。ホストは Dispatcher の終了と STA の join を確かめ、`DEBUGSTUDIO_R4_EVIDENCE` があれば `shell-dispatcher-ended.txt` に記録する。`ShellLayoutObservation` は App.Tests に残し、Shell.Tests は枠の ID・件数・VM の同一参照・所属する枠を直接見る | 既存テスト名を維持し新規技術検査のみ追加。既定保存先の既存テストは名前を変えず、App に移した導出を呼ぶ。Windows solution の TRX 本数を 6 → 7、下限は 735 と追加ケースの合計を Windows 全件の成功件数と照合。Linux filter の集合は現行どおり |

現行 `PlaceholderPanelViewModel` は参照の有無で廃止せず、Shell 移設対象から外して App に留める。

## 4. 実装計画

1. Shell プロジェクトを追加し、MainWindow、表示用 inventory、配置の 5 実装を移す。XAML の `x:Class` と partial を揃える。機能別辞書の pack URI は App 登録で解決し、解決済み辞書を Window に渡す。Foundation CommonStyles は App.xaml のまま。
2. App の組合せに、既存 6 ID の必須集合を宣言し、登録前検証と Shell の XML 検証へ同じ値を渡す。登録の追加は必須集合を広げない。有効な任意枠の XML 上の欠落だけを補完し、必須枠の欠落と未知 ID は全体復帰させる。Window を AppStartup に登録してから初期化し、初期化例外でも回収できるようにする。復元完了 → CLI 受付開始 → 自動待受開始 → 最初の `Show` の順と、起動取消し時に後続を始めない境界を維持する。
3. 通常 Close は Shell から App の `Begin` を呼ぶ。一度目の呼出しで App が STA 上の同期区間に締切 → Shell の保存 action → 表示停止を進める。callback は `AppShutdown.Begin` が発行した Dispatcher 非依存の Task を直接返す。async/await で包んで STA へ継続を戻したり、同期区間の callback で入れ子の Dispatcher を回したりしない。Shell は同じ Task を保持し、通常 Close の再発火は従来どおり Dispatcher へ予約する。これにより、通常の完了前には閉じず、強制 Close が取消しを無視した場合は同じ Task を同期で待てる。起動中の Close は起動取消しだけを通知し、App が回収後に閉じる。`Show` と再入する Close が重なれば取消しを優先し、正常に戻っても所有移譲しない。取消しの無い `Show` の直後だけ、Shell の起動取消し callback を切り離し AppStartup を移譲済みにする。強制 Close の `OnClosed` は通常起動後なら通常終了 Task、起動中なら AppStartup 側の取消しへ進む。起動にかかわる強制終了時は App.OnExit が同じ回収 Task を待つ。App 側の保存前の障害注入は、保存 action を App で包むことで維持する。
4. App.Tests の AvalonDock 観測は Shell の internal へ寄せる。復元前 fault は `WindowConstructed` で Shell の internal フックを購読し、保存の重複や writer/producer の観測は App.Tests が App の組合せから `AppShutdown` を取得する。製品型の公開面にテスト用 AvalonDock API を出さない。
5. Windows solution と CI を接続し、単体と製品結合を照合する。Linux solution filter に Windows プロジェクトを入れない。Unity、CLI、Client、Server、個別 Viewer の挙動変更は差分に含めない。

Phase A へ返す条件は、Shell から App・機能への参照、計画外の公開・friend 面、所有者・順序・互換の変更、または旧配置や終了条件を弱める必要が出ること。移設と最小の接続差分を一つの PR で戻せるようにする。

## 5. テストとレビュー計画

- T0 は `git diff --check`、`pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、Release の Windows クロスターゲットビルド（Linux の場合は `-p:EnableWindowsTargeting=true`）。プロジェクト、XAML、source、friend 関係とビルド後の参照を照合する。CI の全件結果は既存のテストの維持確認に使い、候補 XML と製品入口の手元観測は別途取得する。
- T1 の起点は下表。差し戻しは変更先に対応するクラスで確認する。判定 C はレビューが収束した head を、App.Tests を同じプロセスにまとめ、Shell.Tests とは別の testhost で実行する。テスト起動前に固定したコマンド、両 suite の選択と各 TRX の成功件数・終了コードを残す。

| AC | Windows の判定必須テスト（完全名の prefix とクラス） |
|---|---|
| AC1 | `DebugStudio.Wpf.Shell.Tests.ShellInventoryLayoutTests`（新規、少数登録と不正 XML）、`DebugStudio.App.Tests.ShellCompositionTests` 全件（在庫の順序・ordinal 照合・重複拒否・入力からの独立）、Shell のみのプロジェクトビルドと依存照合（直接参照・C#／XAML・BAML／型解決と、推移同梱を区別） |
| AC2 | `DebugStudio.App.Tests.ShellLayoutRestoreTests` 全件（故障 XML の検査を下記のとおり強める）、`DebugStudio.App.Tests.ShellLayoutPersistenceTests` 全件。旧版対照は原本 2 つで計 2 回 |
| AC3 | `DebugStudio.App.Tests.ToolWindowRegistrationTests`、`DebugStudio.App.Tests.DisplayedViewTests`（6 枠の表示を追加）、`DebugStudio.App.Tests.NotificationIsolationTests` 全件 |
| AC4 | `DebugStudio.App.Tests.AppStartupFailureTests`、`DebugStudio.App.Tests.ShutdownOverlapTests` 全件（既存の強制終了子プロセスを含む） |

**`ShellInventoryLayoutTests` の復元と全体復帰の対照。** 復元を丸ごと諦めて 3 枠の既定配置を作る実装を合格させないため、保存前に配置を変える。

1. 左が既定の枠と下が既定の枠の合成 2 枠を開き、下の枠を左の枠の pane へ移して Close で保存する。既定配置では 2 枠が別の pane にあることも確かめる。
2. 下の枠と同じグループの 3 枠目を登録に足し、同じ XML で開く。2 枠が同じ pane に残り、3 枠目がその pane に一つだけ補われ、VM は登録したものと同一参照であることを求める。
3. 同じ XML から必須 ID を一つだけ除いて 3 枠で開く。左の枠と下の枠が別の pane に戻り、3 枠目は下の枠と同じ pane に一つだけあることを求める。

**既存のテストクラスに足す観測。** 1 つ目と 3 つ目は既存テストを名前を変えずに強め、2 つ目は新しく足す。いずれも基準版で成り立つことを試作で確かめた。

- `ShellLayoutRestoreTests.IncompatibleOrFailedRestoreFallsBackAsAWhole`: 故障 XML の元の配置に、非既定の左幅・右幅・下部高さ、中央へ移した Telemetry、選択した Hierarchy を持たせる。8 種の故障それぞれで、同じ登録・XML なしで開いた別 Window の `ShellLayoutObservation.Capture` と全体が一致することを求める。故障を入れない同じ XML の観測が、XML なしの観測と異なることも確かめる。
- `DisplayedViewTests` に 6 ID のデータ行を持つ `EachWindowShowsItsViewOnTheLiveViewModel` を足す。既定配置で枠を選んで pump し、表示中の要素を一つだけ見つけ、その DataContext が live VM と同一参照で、`IsLoaded`・`IsVisible`・幅が 0 より大きいことを求める。要素は Session が `SessionPanel`、LogViewer が `LogViewerView`、Telemetry が `TelemetryPanel`、Commands が `CommandPanel`、Hierarchy が `Nodes` の、Inspector が `Properties` の ListView。浮動の表示は、既存の `ToolWindowRegistrationTests.ProductionAndAdditionalRegistrationUseTheSameWindowComposition` が、LogViewer の登録を複製した 7 枠目を浮動させ、その `LogViewerView` を別の `PresentationSource` で見る。
- `ShellLayoutRestoreTests.BaselineLayoutRebindsExistingWindowsWithoutLosingPlacement` と `AdditionalWindowRestoresAndRoundTripsWithoutChangingOldPlacement`: auto-hide の枠ごとに、親のグループが `LayoutRoot` の四辺のどれに属するかを、入力 XML の辺（`LeftSide` など）と直接比べる。期待値は、最初に読ませた XML から枠の ID ごとに一度だけ取り、6 枠、7 枠、再起動後のすべてで同じ値を使う。再起動時に読む候補版の保存 XML からは取らない。保存で辺が入れ替わると、その XML と再起動後の Window が同じ誤りで一致するためである。`ShellLayoutObservation.Capture` は辺の型名しか記録せず左右を区別できないが、JSON の形式は変えない。

実行は Windows x64、.NET 8 SDK / Windows Desktop Runtime 8、固定 head の clean checkout で行う。`dotnet build tools/DebugStudio/DebugStudio.sln -c Release` の後に、各 csproj へ `dotnet test <csproj> -c Release --no-build --list-tests` と以下の選択で 1 回ずつ実行する。App.Tests だけは、下の「AC2 の旧版対照」手順 4 の「選択」の 1 回を加える。

```text
dotnet test <csproj> -c Release --no-build --filter "<FullyQualifiedName~クラスを | で連結>" --logger trx --logger "console;verbosity=normal" --results-directory <個別出力先> --blame --blame-hang-timeout 120s --blame-hang-dump-type none
```

`DOTNET_CLI_UI_LANGUAGE=en`、`DEBUGSTUDIO_R4_EVIDENCE` は親の TRX 集計と別の、実行ごとに新しい空ディレクトリに設定する。終了記録のファイル名は固定なので、前の実行と共用しない。選択されたケースと TRX の実行結果が入力行単位で一致し、全件 Passed、skip 0、強制終了の子側 STA と対象の App 結果も生記録で確認する。通常は終了値 0。基準側で既知の testhost 終了 stall は、全ケース・親子の Dispatcher 終了・正常なテスト完了後の inactivity を同じ run で確認できたときに限り、最後の testhost 停止を記録して扱う。途中 timeout と出所不明の終了は不成立。AC1〜4 は対応済み Windows の手元実行が必須。比較用環境変数を省いた候補版内の往復は AC2 の旧版比較に使えない。

**AC2 の旧版対照。** Windows の判定担当が固定 base と候補を別 checkout・専用プロファイルで扱う。基準版に限り Git 外の採取コードで既存の `DebugStudioWindowHarness` と `ShellLayoutObservation.Capture` を使う。一つの原本では全項目を観測できないので、次の 2 つを作る。どちらも左 411・右 287・下部 333 を、左右は各枠の親 `LayoutAnchorablePaneGroup` の `DockWidth`、下部は `DockHeight` に設定し、Telemetry を中央の別の document pane へ移す。Commands は下に残す。

| 原本 | 追加の操作 | 主に見る項目 |
|---|---|---|
| 退避 | LogViewer を浮動、Hierarchy を非表示、Session を auto-hide。Inspector は動かさない | 浮動・非表示・auto-hide・戻り先と寸法 |
| 選択 | 左の Session と Hierarchy を残し、既定でない Hierarchy を選択 | 複数タブの選択・順序と寸法 |

退避の割当ては変えない。Inspector を浮動にすると右の枠が保存 XML から消え、Inspector を auto-hide にすると右幅が観測に出ない。

1. 基準版の実 Window で上の状態を作り、Close で製品に書かせる。保存前のメモリ状態を期待値に使わない。
2. XML を複製し、同じ基準版の新 Window で開いて UI を pump した後に JSON を採る。JSON に 411・287・333 の 3 値がすべてあることを確かめ、無ければ原本にしない。「退避」では、XML と基準版の Window の両方で Session が `LeftSide` にあることも確かめる。
3. 候補版へ同じ XML と JSON を `DEBUGSTUDIO_R4_BASELINE_LAYOUT` と `DEBUGSTUDIO_R4_BASELINE_OBSERVATION` で渡す。既存の 6 枠比較で外部対照との同一性を、`central anchorable` の 7 枠比較で同じ XML への補完を確認する。
4. 環境変数は 1 組なので、App.Tests の判定必須テスト全体は「退避」を渡して 1 回、「選択」は `--filter "FullyQualifiedName~BaselineLayoutRebinds|DisplayName~central"` の 2 件だけを別の 1 回で実行する。

XML と観測の原本を別々に保存し、候補試験の書込みと分ける。原本ごとに、渡した XML の hash と両環境変数の設定を記録し、基準 JSON → 候補 6 枠 → 候補 7 枠の比較を同一入力で結ぶ。

**AC3・AC4 の製品入口。** 対応済み Windows 上で B の動作確認担当と、別 session の判定実行担当が、それぞれ Release の `tools/DebugStudio/src/DebugStudio.App/bin/Release/net8.0-windows/DebugStudio.App.exe` を専用テストプロファイル・空いた既定ポート（Unity 待受は loopback 5011、CLI 受付は loopback 5012）・上記「選択」の XML のコピーで起動する。「退避」は Hierarchy を非表示にし、製品に再表示の操作が無いため、受信した Hierarchy をビューで確認できない。専用プロファイルは子プロセスの `USERPROFILE` を変えて作る。`LOCALAPPDATA` だけを変えても保存先は通常プロファイルのままになる。通常プロファイルの保存先が使われないことを、同じ環境で解決した `LocalApplicationData` の値で先に確認し、終了後に通常プロファイルの `DebugStudio` が変わっていないことも確認する。通常起動では接続バーから待受を開始し、`--listen` 起動では入力なしで開始することを確認する。ローカルの試験 peer に Welcome を返させ、既知 ID の Hierarchy・Log・Telemetry を送り、既存ビューと `debugstudio-cli hierarchy` の観測を取る。各ケースで接続と切断の状態遷移を確認する。各ケースで Close と自然終了値 0、配置ファイルと送った試験データが保存に存在することを確認する。Windows XAML の一次証拠は実インスタンスと UI の表示テキスト・テンプレート型。画面の美観評価は行わない。

- Windows での既知経路は PR #430 の同じ製品入口と旧 XML の取得・比較、および同一 PC の Artifact Storage 取得確認。基準版の原本採取は、2027-01-02 に Windows・.NET 8.0.34・固定 base のコードで疎通を確認した。2 つの原本は 3 値とも観測に残り、6 枠・7 枠の比較を通った。左幅・右幅・下部高さ・選択タブを 1 つだけ既定へ戻した XML 7 件は、6 枠比較がすべて検出した。故障 XML と 6 枠の表示の試作 14 件も成功した。表示辺は、Session を右辺へ移した XML を既存の 6 枠・7 枠比較が見逃すことと、辺の直接比較が 6 枠・7 枠・再起動後で左右を区別することを確かめた。復元と全体復帰の対照は、製品の 6 枠と試験の 7 枠目を使い、下の枠を右の枠の pane へ移す形で試し、区別できることを確かめた。合成の枠での確認は Shell の実装後になる。製品 exe は専用プロファイルの「退避」と「選択」の XML でそれぞれ起動し、寸法（「選択」では選択タブも）を保って保存し、終了値 0 で閉じた。この疎通は判定の証拠に使わず、原本は判定担当が採り直す。原本 2 つの採取と試作のコードは同じ PC のローカルブランチ `codex/ds-r4-3-windows-preflight` にある。XML の書換えと製品 exe の起動は手動で行い、コードは残していない。
- 未確認は、別 Shell assembly での WPF リソースの実解決と、`--listen`・接続・送受信を含む製品入口の一巡。前者は実装後の動作確認と判定 C で、後者は同じ時に確認する。不成立なら検証支援または設計を Phase A で見直す。
- .NET 8 が既定の場所に無い PC では、SDK と .NET 8 の `Microsoft.NETCore.App`・`Microsoft.WindowsDesktop.App` を一つの root に置き、`DOTNET_ROOT`・`DOTNET_ROOT_X64`・`PATH` の先頭をそこへ向け、その root の `dotnet` で `dotnet test` を実行する。この方法で `AppStartupFailureTests` の子プロセス 3 件と 6 枠比較の成功を確かめた。runsettings の `DotNetHostPath` で親だけに .NET 8 を渡す方法は、子の testhost が既定の場所の runtime を探して起動に失敗するので使わない。`DOTNET_ROLL_FORWARD` で新しい版へ上げた実行は判定に使わない。
- 生の XML・観測・TRX・コマンド・終了結果・元の版を対応済み Windows で local stage。判定 C と C' は同じ Windows PC の別 session で取得し、所見を含めない blind bundle を用いる。Cloud を Windows 証拠の唯一の閲覧先にしない。取得案内は Git 外の既存引渡し先。
- 15 分以上の実行枠: Windows の基準版採取 1 回 25 分、候補の製品入口 2 ケース合計 20 分（最終ラウンド）。上限合計 45 分。凍結前の短い採取疎通と B の短い製品起動は、最終ラウンドと区別する。
- 高コスト・不可逆の操作、補助の判定 C 照合 script、誤実装 patch、Unity テスト: なし。観測の照合は既存製品テストの期待と一次記録を使用する。T2 全回帰ゲート: 流さない。

### 5.1 A2 の独立レビューと A3 の採否

Phase A の主担当と統合担当は Codex（OpenAI）。各 A2 は初稿担当とは別 session で、互いの所見を渡していない。同系列モデルなので共通の盲点はありうる。C' 用に別系列を使える場合はここでは使わず、実装・発見 C・独立レビュー・判定 C・証拠の監査それぞれの担当を後続で割り当てる。

| A2 担当と入力 | 所見と採否 |
|---|---|
| 目的レビュー、Codex（OpenAI）。目的・利用者の原文 SHA-256 `ee1b0f653596f8cb06d3d6c316de3f1560583df528d086259f1edaa9c6b929a0` | 採用。Viewer の型や定義元を知らないこと、既存操作と結果を維持すること、開発者側の変更が登録で済むことを I1・I2・UC と AC1〜4 に対応付けた。再設定、Viewer の事前移設、動的探索は対象外とした。原文の変更なし。 |
| 高リスクの代替構成、Codex（OpenAI）。A0 のみ、SHA-256 `b69357fe6491f2af132165d6fec41ee5bafe55c144fd997a9b82f60db9a83774` | 採用。独立 Shell、App のパス決定とリソース供給、別 assembly の単体テスト、旧 XML と製品入口のセットを §3〜5 に反映。factory を Shell に渡す案は不採用。生成時の回収・辞書検査を App に残し、復元や再表示で VM が再生成される入口を作らないため。通常の WPF イベント購読だけで終了を組む案も不採用。WPF が取消しを無視した強制 Close と起動回収を処理する既存の override を保ち、App の寿命処理には限定した callback で接続する。 |
| アーキテクチャゲート、Codex（OpenAI GPT-6 系）。固定 base は §0、A1 の SHA-256 `2cde78f7015ef23e8d50a00c153d195656e1eebdca265598adcc9b9b5a213e2c` | 採用。①終了 callback の直接 Task 返却と STA 非ポンプ区間を §4 に固定。既存の同期準備の途中で任意のフックが入れ子の Dispatcher を回すケースまで一般化する案は採らない。App の製品 callback と試験のフックは §4 の契約で縛る。②無効な配置で既定枠が消える経路を AC1 の拒否条件に追加し、配置・必須 ID のチェックを一箇所にする。全体復帰は非既定 XML を入力に既定時の全体観測と比べ、辞書の取得と実 View への適用を別に確認する。③App の内部 XML policy 参照を廃し、辞書の注入と推移同梱を I1・AC1 で明示。④既存の 7 枠テストが要求する Telemetry と Commands の配置と、同一 XML からの観測の連鎖を §5 に固定。 |

A2 の採否は保証と所有者を維持しつつ、Shell の直接 API の検証、終了 callback、Windows 原本採取を具体化した。アーキテクチャ担当が同じ base と統合版 SHA-256 `a868530444b973acccccecfc2168aaff9012d98283c4822882151f9f73a34552` を照合して修正差分を再確認し、設計上の阻害は解消した。再確認後に AC2 の欠落を必須 ID に明記し、既存の検証に使う接続先・CLI コマンドを具体化した。外部計画レビューでは特にこの三箇所を再確認する。この時点で未完了だった Windows の疎通の結果は §5、外部計画レビューの経過は §5.2〜§5.5 に記録する。

### 5.2 外部計画レビュー第1巡

レビュー対象 head は `9d19c89e3e678c327918c287981ea6c1428387ae`。[1 件目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#issuecomment-8300763630) は PR のコメント、[2 件目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#pullrequestreview-6588619921) は行コメント付きのレビュー。revision 1 に全件を反映した。2 件目を書いた Claude Code（Anthropic）の session が owner の指示で Phase A の主担当を引き継ぎ、採否と反映を行った。同じ session の指摘と反映なので、第2巡は別の session が読む。

| 指摘 | 採否と理由 |
|---|---|
| 単一の原本では左右幅が観測から消える（1 件目 P1、[2 件目 P1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#discussion_r5121120903)） | 採用。基準版で実測し、退避する枠によって右幅が XML か観測から消えることを確かめた。割当てを固定し、複数タブの選択を見る原本を足して 2 つにした。採取時に 3 値の有無で弾く。 |
| 故障 XML の一部だけが残っても合格する（1 件目 P2） | 採用。寸法と選択を持つ XML を使い、XML なしの全体観測と比べる。 |
| 6 枠の実表示を見るテストが無い（1 件目 P2） | 採用。6 ID の表示テストを足す。Hierarchy と Inspector は専用の View 型が無いので ListView と一覧の結び付きで見る。 |
| Shell.Tests の STA ホストと終了記録が無い（[2 件目 P2](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#discussion_r5121120905)） | 採用。App を生成する既存ホストは使えない。自前のホストと別名の終了記録を §3 に置いた。 |
| 在庫テストが判定必須に無く、既定パスのテストの扱いが未定（[2 件目 P3](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#discussion_r5121120906)） | 採用。`ShellCompositionTests` を AC1 に足し、既定パスのテストは名前を保って App の導出を呼ぶ。 |

反映中に、専用プロファイルは `LOCALAPPDATA` では作れず `USERPROFILE` で作れることが分かり、製品入口の手順に足した。目的・利用者、所有者、依存、公開面、終了の順序は revision 0 のまま。変えたのは検証の入力と観測、テスト側の置き場だけなので、A2 はやり直さない。

### 5.3 外部計画レビュー第2巡

レビュー対象は `9d19c89e3e678c327918c287981ea6c1428387ae..1cbdb573320c9368f5d62eaca88bb8a328f7975a`。主担当の会話を持たない Claude Code の subagent が、第1巡の指摘の解消と修正差分だけを読んだ。第1巡の指摘は全件解消、阻害の指摘は無し。非阻害の 5 件は主担当が revision 2 で閉じた。

| 指摘（非阻害） | 採否と理由 |
|---|---|
| 製品入口に「退避」を使うと、非表示の Hierarchy をビューで観測できない | 採用。製品入口は「選択」を使う。基準版の製品 exe で起動・保存・終了を確かめた。 |
| 実行回数と証拠ディレクトリの記述が 2 回の実行と合わない | 採用。追加の 1 回を明記し、証拠の置き場を実行ごとに分ける。 |
| 採取コードのブランチが疎通の全部を含むように読める | 採用。コードにあるものと手動で行ったものを分けた。 |
| 浮動を見る既存テストの対象が LogViewer 本体ではない | 採用。複製した 7 枠目と明記した。 |
| .NET 8 を別の場所から使う構成で、子プロセスが未確認 | 採用。実行すると revision 1 の方法では子の 3 件が失敗した。SDK と .NET 8 を一つの root に置く方法へ替え、3 件の成功を確かめた。 |

目的・利用者、所有者、依存、公開面、終了の順序は変えていないので、A2 はやり直さない。

### 5.4 外部計画レビュー第3巡

[レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#pullrequestreview-6588701668)の対象 head は `3062290337584fbd79c3c0cbe195fa7bf2c28a3d`。P2 が 2 件あり、どちらも誤った復元を合格させうるという指摘だった。基準版での実測で確かめ、revision 3 で閉じた。

| 指摘 | 採否と理由 |
|---|---|
| 既定配置のまま保存すると、復元を諦める実装と区別できない（[AC1](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#discussion_r5121194281)） | 採用。保存前に枠を移し、正常な XML と必須 ID を欠く XML の対照を §5 に明記した。 |
| auto-hide の表示辺を比較できない（[AC2](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#discussion_r5121194283)） | 採用。右辺へ移した XML で見逃しを再現した。Session だけでなく、auto-hide の枠すべての辺を入力 XML と比べる。 |

変えたのは検証の入力と観測だけで、目的・利用者、所有者、依存、公開面、終了の順序は変えていない。A2 はやり直さない。

### 5.5 外部計画レビュー第4巡

[レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#pullrequestreview-6588733260)の対象 head は `918d6a8a91889be46072a85efa1433eec6eb6c77`。第3巡の 2 件は解消、凍結を妨げる指摘は無し。[非阻害の 1 件](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/437#discussion_r5121223659)は、表示辺の期待値を再起動後も最初の XML から取ると明記する提案で、採用して revision 4 で §5 に書いた。検証の期待値の出所を明確にしただけなので、A2 はやり直さない。

### 5.6 決定記録

- SDK の版（主担当、2027-01-02、凍結時）: §5 の「.NET 8 SDK」は、`net8.0-windows` を対象にビルドできる SDK と読み、新しい版の SDK でもよい。テストと製品を .NET 8 の runtime で動かす条件は変えない。Windows の疎通も .NET 11 の SDK と 8.0.34 の runtime で行った。使った SDK と runtime の版は実行記録に残す。

## 6. Phase B 実装結果

§3・§4 の範囲で実装した。Phase A へ返す条件には当たらなかった。

**実装**

- `DebugStudio.Wpf.Shell` を追加し、Window、表示用の在庫、配置の 5 実装を移した。直接の project 参照は Foundation だけ、friend は App.Tests と Wpf.Shell.Tests だけ。配置の Coordinator・Serializer・Persistence は internal にした。
- App が 6 つの必須 ID、配置と startup-error のパス、テンプレート辞書を渡す。登録の検証は、最初の factory より前に `ShellLayoutViewModel.ValidateDefinitions` を呼ぶ。App にあった同じ規則は消した。
- 終了は、`AppShutdown.Begin` が発行した Task を callback がそのまま返す。Window の Closing・Closed・起動取消しの順序は変えていない。
- solution に 2 プロジェクトを加え、CI の期待値を 7 本・755 件にした。Linux filter は変えていない。

**計画の文面に無かった適応（B の範囲）**

| 変更 | 根拠 |
|---|---|
| `ShellInventoryLayoutTests` の必須 ID 欠落の検査で、各枠の位置（ルートまでの入れ物の型と順序）も、XML なしで開いた同じ 3 枠と比べる | §5 の手順 3 の観測だけでは、必須 ID の検査を外した一時的な誤実装が合格した。欠けた枠が補われて別の pane に入るため。位置の比較を足すと検出する。復元を常に諦める誤実装は手順 2 の検査が検出する |
| CI の `dotnet test` に `-m:1` を付ける | Window を表示するテストプロジェクトが 2 本になり、並列に流すとフォーカスを奪い合う |
| テスト harness の未解放検査の対象 assembly を、`MainWindow` の assembly から `AppCompositionRoot` の assembly に替える | 移設後に `MainWindow` を起点にすると Shell だけを調べ、App の未解放を見逃す |
| App の試験用入力に `AppShutdown` を渡す口（internal）を足す | §4 の手順 4。Window が `AppShutdown` を持たなくなったため |

`ShellLayoutViewModel.cs` は 36 行から 81 行になり、§3 の見込み（増分 20 行以内）を超えた。App から移した配置の検証と必須 ID のコピーが入ったためで、§3 の決めに従い分割しない。ほかの行数は見込みの範囲内。

**T0・T1**（implementation head、clean tree、Windows x64、SDK 11.0.101、runtime 8.0.34、`DOTNET_ROLL_FORWARD` 不使用）

| 確認 | 結果 |
|---|---|
| `git diff --check`、docs-audit、contract-audit | 違反なし |
| Shell 単独と solution の Release ビルド | どちらもエラー 0。solution の警告 4 件は変更していない箇所（xUnit1030、xUnit1031、MsgPack015 が 2 件） |
| ビルド後の assembly 参照 | Shell は Foundation・AvalonDock・WPF だけを参照する。App の assembly は AvalonDock を参照せず、出力には推移で同梱される |
| App.Tests 全件 | 374 件成功（基準版 368 件と、6 枠の表示 6 件） |
| Wpf.Shell.Tests 全件 | 14 件成功 |
| Contracts・Core・Server・Export・Cli の各 Tests | 39・6・10・134・178 件成功。合計 755 件 |

全プロジェクトが skip 0、終了値 0 で自然終了した。App.Tests と Wpf.Shell.Tests は Dispatcher の終了記録も残った。App.Tests と Wpf.Shell.Tests は順に、ほかの 5 本は App.Tests と並列に流した。

**B の動作確認**（対象 head は implementation head。判定の証拠ではない）

Release の製品 exe を、`USERPROFILE` を変えた専用プロファイルで、通常起動と `--listen` を各 1 回。入力は、動作確認用に手で書いた「選択」の XML。画面は UI Automation で読んだ。

| 観測 | 通常起動 | `--listen` |
|---|---|---|
| 起動直後 | Log・Telemetry・Commands・Inspector・Hierarchy を表示。左は Hierarchy を選択。6 枠 | 同じ |
| 待受 | 接続バーの Start Listening を押すまで 5011 は空き。押すと `Listening` | 入力なしで 5011 を待受 |
| 接続と切断の表示 | `Stopped` → `Listening` → `Attached` → `Stopped` | `Listening` → `Attached` → `Listening` |
| 試験 peer が送ったデータ | 階層 2 件（ID 4101・4102）、Log、Telemetry が各ビューに表示 | 同じ |
| `debugstudio-cli hierarchy` | 終了値 0。送った 2 件を返す | 同じ |
| Close 後 | 終了値 0、ポート解放、`startup-error.log` なし | 同じ |
| 保存 | 411・287・333、中央の別 pane の Telemetry、Hierarchy の選択を維持。Log 3 件と Telemetry 2 件が各 1 回 | 同じ |
| 通常プロファイルの `DebugStudio` | hash・時刻とも変化なし | 同じ |

- 期待との差: 確認用スクリプトの期待と 2 種類（計 3 件）違った。どちらも今回変えていない既存の動作で、製品の差ではない。接続中の表示名は `Connected` でなく `Attached`。`--listen` は切断後すぐ次の待受を始め、その時に `SessionResetPolicy.ResetForConnect` が階層を消すので、切断後に階層は残らない。スクリプトの期待を直した再実行はしていない。
- 製品入口で見ていないもの: Session パネルの表示（選択していないタブの裏にあるため。`DisplayedViewTests` では見ている）、Inspector の要求と応答、起動の失敗、強制終了（後の 2 つは App.Tests の子プロセスで見ている）。

**未実施**: AC2 の旧版対照（原本の採取と比較）、判定 C、独立レビュー、証拠の監査。T2 全回帰ゲートは計画どおり流さない。全体計画の構成の記述の更新は Phase D で行う。

**差し戻し（C' 側 1 巡目）**

- 変更: `ShellInventoryLayoutTests` の正常系で、移した 2 枠の位置（ルートまでの入れ物の型・並ぶ向き・順序）を、3 枠での復元後と再起動後の両方で比べる。期待値は、移した直後、最初に保存する前の Window から取る。追加枠の位置は比べない。製品コード、テスト名、件数は変えていない。
- 並ぶ向きを足した理由: 型と順序だけでは、左端と上端がどちらも「パネルの先頭」になり区別できない。
- 検出の確認: 復元が pane を別の側へ移す誤実装を一時的に入れた。右端へ移す誤りは、直す前のテストでは合格し、直した後は順序の違いで失敗した。上端へ移す誤りは、向きの違いで失敗した。どちらも元に戻し、製品コードに差が無い事を確かめた。
- T0・T1（`ee3bca07ccac2f01137a0c98275dda2311427638`）: `git diff --check`・docs-audit・contract-audit は違反なし。solution の Release ビルドはエラー 0・警告 4。Wpf.Shell.Tests 14 件成功、終了値 0。

**差し戻し（C' 側 2 巡目）**

- 変更: `ShellLayoutRestoreTests.IncompatibleOrFailedRestoreFallsBackAsAWhole` の `malformed` の入力を、ほかの 7 種と同じ非既定 XML から最後の閉じタグだけを落とした物にする。XML として読めない事と、閉じタグを戻せば元の非既定 XML と一致する事を、テストの中で確かめる。製品コード、テスト名、件数、ほかの 7 種の故障は変えていない。
- 証拠: 8 種とも、実際に渡した XML を `fallback.json` と同じ directory に `fallback-input.<故障名>.xml` として残す。`layout.xml` は Close で上書きされるため。
- 検出の確認: 読めない XML に閉じタグを補って復元する誤実装を一時的に入れた。直す前の `malformed` は合格し、直した後は Telemetry が中央に残る事で失敗した。元に戻し、製品コードに差が無い事を確かめた。
- T0・T1（この票を含む commit と同じ内容の作業ツリー）: `git diff --check`・docs-audit・contract-audit は違反なし。solution の Release ビルドはエラー 0・警告 4。`ShellLayoutRestoreTests` 19 件成功、skip 0、終了値 0。旧版対照の環境変数は渡していない。

## 7. Phase C

- 発見 C 1巡目: 対象 `6b00511d23179196dde6f89fd591534765778767`、担当は Claude（Opus 5.6）の新しいセッション。静的な照合で、阻害なし。構造は §3 の範囲内、§6 の適応 4 件は B の範囲で妥当。後続入力は 3 件: startup-error の既定パスを通る自動テストが無く、layout 側も中間のフォルダ名を見ない事、必須 ID の不足が複数ある時に最初の 1 件だけを報告する事（基準版は全部）、配置グループの名前が App と Shell の両方に文字列で在る事（基準版から）。
- 発見 C 2巡目: 対象 `ee3bca07ccac2f01137a0c98275dda2311427638`、同じ担当。修正差分に阻害なし。1 巡目に位置の比較の不足を見落としていた事も確かめた。
- 判定 C: 対象 `ee3bca07ccac2f01137a0c98275dda2311427638`、担当は Claude の新しいセッション。GO と判定した。ただし証拠の監査が AC2 の証拠不足を見つけたので、この判定では Phase D へ進まず、下の範囲を取り直す。
  - 判定必須テスト: App.Tests 123 件（「退避」を渡す）、同 2 件（「選択」を渡す）、Wpf.Shell.Tests 14 件が全件成功。一覧と TRX が一致し、skip 0、終了値 0、終了の停止なし。
  - 旧版対照: 候補の 6 枠の観測が、両原本とも基準版の観測と全文一致。7 枠と再起動後の比較も成立。
  - 製品入口: 通常起動と `--listen` の各 1 回で、待受・接続・表示・CLI・切断・保存を観測し、自然終了で終了値 0。普段のプロファイルは変化なし。
  - 計画と違った事: 基準版の採取の終了値は 1。原本の XML と観測 JSON を保存した後に、採取コードが XML の宣言（utf-16）と中身（UTF-8）の違いで例外を出した。このため、読み直した Window の辺は、メモリ上の値でなく、その Window が Close で保存した XML で確かめた。製品入口の観測 script は、字下げされた階層名を完全一致で待ったため 2 件ずつ不成立と記録したが、画面の記録には全件が在る。
  - 所要: 基準版の採取 約 14 秒（上限 25 分）、製品入口 約 72 秒（上限 20 分）。
- 取り直しの範囲（進行役、2027-01-02）: `ee3bca07` より後の変更は `ShellLayoutRestoreTests.cs` の 1 file と文書だけ。[限定 run の再利用](../../.agents/skills/osm-workflow/references/flow.md#限定-run-と-patch-の-run-の再利用) に従い、判定必須テストは 3 回とも新しい head で取り直す。次の物は再利用する。
  - 旧版対照の原本: 固定 base だけから作られ、候補の変更が届かない。
  - Shell 単独のビルド、依存の照合、製品入口: 製品の source・プロジェクト・protocol が `ee3bca07` と同じで、テストの file は製品の出力に入らない。
- 発見 C 3巡目: 対象 `1f91f7adfecc2ef5e8900af7621adbfe1064b4d7`、同じ担当。修正差分に阻害なし、新しい所見なし。1 巡目に「壊れた XML」の入力の不足を見落としていた事を訂正した。
- 判定 C 2回目: 対象 `1f91f7adfecc2ef5e8900af7621adbfe1064b4d7`、1 回目と同じ担当。**GO**。上の範囲だけを取り直した。
  - App.Tests 123 件（「退避」）、同 2 件（「選択」）、Wpf.Shell.Tests 14 件が全件成功。一覧と TRX が一致し、skip 0、終了値 0、終了の停止なし。子 process 5 件も終了値 0。solution の Release ビルドはエラー 0、警告 4。
  - 故障の入力 8 種を 1 つずつ読み、左右の幅・下部の高さ・中央の Telemetry・Hierarchy の選択が残る事と、故障の種類が名前どおりな事を確かめた。復帰後の観測は 8 種とも既定配置と全文一致。1 回目に AC2 の全体復帰を成立としたのは、入力を見ていなかった誤りと訂正した。
  - 再利用の根拠: 製品の source と protocol の tree が両 head で同じ。製品の assembly の hash は違うが、差はビルドが書き込む commit の SHA だけで、IL・参照・リソースは同じ。
  - 見ていない事: 製品入口での Session パネル、Inspector の要求と応答、接続中の Close、起動の失敗、強制終了（どれもテストでは見ている）。画面の美観は計画どおり評価していない。
- 全回帰ゲート: 流さない

## 8. Phase C'

- 独立レビュー 1巡目: 対象 `6b00511d23179196dde6f89fd591534765778767`、担当は Codex（OpenAI）の新しいセッションで、入力は blind のものだけ。実装とは別の系列だが、Phase A の主担当と同じ系列。阻害 1 件（AC1。`ShellInventoryLayoutTests` の正常系が、移した pane の位置を保存時と比べていない。観測の不足で、製品の誤りは見つかっていない）を B へ戻した。後続入力は 2 件: 強制終了の試験が配置の書込みの完了を見ていない事、CI の終了例外が App.Tests に限られていない事（基準版から）。
- 所見の突き合わせ（進行役）: 発見 C と独立レビューに重複なし。阻害は上の 1 件だけで、後続入力の 5 件は Phase D で全体計画へ移す。
- 独立レビュー 2巡目: 対象 `ee3bca07ccac2f01137a0c98275dda2311427638`、担当は Codex（OpenAI）の新しいセッションで、入力は blind のものだけ。1 巡目の阻害は解消、未解決の阻害なし。後続入力は 1 件: 位置の比較が途中の入れ物の型も含むので、見た目が同じでも入れ物を畳む変更で失敗する事。
- 証拠の監査 1巡目: 対象 `ee3bca07ccac2f01137a0c98275dda2311427638`、担当は Codex（OpenAI）の新しいセッションで、計画・実装・判定に関わっていない。入力は blind のものだけ。FAIL。
  - 阻害 1 件（AC2・I2、必須証拠の欠落）: 故障 XML の 8 種のうち「壊れた XML」だけが、非既定の配置をすべて捨てた `<LayoutRoot` を渡していた。AC2 は、故障用 XML に寸法を含む複数の非既定状態を持たせると決めている。製品の誤りは見つかっていない。採用して B へ戻した。
  - 上の採取の終了値 1 と、読み直した Window の辺の取り方は、原本を採用できると判断した。AC1・AC3・AC4 と、AC2 のほかの項目は充足。
  - 後続入力 1 件: 製品入口の観測 script は、表示の判定を単独ではできない（階層名の字下げ、例外の後も終了値 0）。
- 証拠の監査 2巡目: 対象 `1f91f7adfecc2ef5e8900af7621adbfe1064b4d7`、担当は Codex（OpenAI）の新しいセッションで、入力は blind のものと前巡の自分の所見だけ。**PASS**。前巡の阻害は解消、再利用の扱いは規則に適合、新しい指摘なし。取得した証拠の hash は 781 件すべて一致。
- 判定と監査の突き合わせ（進行役）: どちらも同じ head で AC1〜AC4 を充足とし、食い違いなし。基準版の採取の終了値 1 は、判定と監査が別々に原本を採用できると結論した。採取用の一時コードの誤りで、製品の失敗ではない。未解決の阻害なし。凍結条件の変更と残存リスクの受容は要らない。

## 9. Phase D

- 保存・引渡し: 監査の担当が読んだ入力は、保存した bundle から取り出して hash を照合した写し。所見・判定・この file の最終版は、別の bundle に分けて保存する。
- 移す知見: 構成と動きは現況案内へ反映済み。Windows で検査と製品を動かす時の注意を現況案内へ、段階の完了と後続入力を全体計画 §0・§1・§4・§6 へ移す。索引も直す。
