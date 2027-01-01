# DS-R4 第1段階　DebugStudio の表示通知と終了

## 0. 状態と引継ぎ

- type: slice
- status: A（A3 統合案、revision 2、未凍結）
- branch: `codex/debugstudio-r4-notifications-shutdown`
- implementation base commit: `8408aa08f8984c2a7fcadfa0336bad1c91c95731`（A3 統合時の `develop`）
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: high（受信と並行するリセット・終了、保存購読と transport の寿命）
- owner: root（依頼者）
- created: 2027-01-01
- expires: 2027-03-31 または置換時
- harvest to: [現況案内](../../tools/DebugStudio/README.md) の「起動と終了」「受信、CLI、自動保存」、[全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §4・§6 の後続への入力
- Phase A snapshot: tracked HANDOFF を固定入力にする。Git 外の必須補助ファイルは現時点でなし。
- Phase B result snapshot: 発見 C と独立レビューへ案内、未生成
- evidence bundle: 判定 C から証拠の監査・D へ案内、未生成
- C′ blind bundle: 証拠の監査へ案内、未生成
- 引継ぎ票: 次は Phase A の外部計画レビュー。統合担当が所見の採否、Windows 担当と検証・証拠経路、owner の凍結判断を確認して記録する。
- Workflow task: `ds-r4-notifications-shutdown`。Cloud Linux の開始は `store-root-unavailable`。対応済み Windows 環境で task を開始し、証拠の保存・引渡しは §5 に従う。

## 1. 目的と対象外

- 目的: DebugStudio の表示処理が遅延・失敗しても、記録の受信・自動保存と CLI・再接続を進められ、ウィンドウを閉じる時には受理済みの記録を保存して終了できるようにする。
- 利用者: Unity の接続、診断表示、稼働中の CLI、自動保存を使う DebugStudio の利用者。
- 現況: DS-R3 は [PR #420](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420) で統合済み。DS-R1 の残りは独立の移設候補。DS-R2 は保存ログの利用先がある時に進める。次に着手するのは [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md#ds-r4-内の順序) の第1段階。App の手動待受と `--listen` は、受信、CLI、保存を同じ composition から利用する。手動 Close は同期、`--listen` の Close は非同期。現行コードを辿った範囲は §2。
- 対象外: 一覧登録・旧 XML の補完・Shell 移設、新しい Viewer や UX、プロトコル、NDJSON スキーマ、ファイルの耐障害性やリトライ、Commands 期限駆動の寿命移転、Unity 変更。
- 制約: 通常起動と `--listen`、既存 6 枠、レイアウトと既存 CLI の操作・応答を維持する。独立した Windows の観測で判定する。

| 利用者の操作 | 利用者が実行時に決めるものと理由 | 宣言・既定値・自動導出 |
|---|---|---|
| 接続して観測する | 手動待受の開始・停止、または `--listen` での起動を選ぶ。接続したい時点と待受方法を選ぶため | 既存の接続設定から待受し、自動待受なら既存ルールで再開する。表示更新と保存の動作は自動 |
| 稼働中の CLI を使う | 既存のコマンドと引数を入力する。取得・実行する内容を指定するため | 既存の応答・取消し・タイムアウト契約を適用する |
| ウィンドウを閉じる | 通常の Close を行う。作業を終了する時点を選ぶため | 受理締切、既存レイアウトの保存、受理済み記録の書き出しと解放は自動。追加入力なし |

## 2. 意思決定と受け入れ境界

**問い**　App 内の既存 6 枠で、表示が止まっても受信・保存・CLI・再接続が進み、Close 時には受理済み記録が保存される境界を作れるか。

| 不変条件 | 破りうる経路（基準版でソースを照合） | 検証 |
|---|---|---|
| I1　表示処理の遅延・例外で、受信、保存、CLI、再接続、後続の表示購読が止まらない | 各 VM が Store、SessionService、AutoListenService を同期購読し、同じ STA では inline、別スレッドでは `Dispatcher.Invoke`。`TrackPending` と取消し時の `MarkDispatchFailed` も Commands に通知。Store の通知が throw すると Router の Log / Telemetry 保存通知や Welcome の属性・受信通知に到達しない。Session VM の例外も Router の保存より前に戻り得る。探索範囲は製品 composition の外部入力から VM、CLI、writer enqueue まで | AC1・AC2 |
| I2　リセット後と VM 解放後に旧通知の画面反映が始まらない | `SessionService.ConnectAsync` → `SessionResetPolicy.ResetForConnect`、transport の receive loop と state event、VM の解除と Dispatcher に残る callback。transport の上限付き待機はループの quiescence を保証しない。探索範囲は手動接続・自動待受と VM 解除。WPF の再入を含む順序は Windows 未確認 | AC3 |
| I3　締切前に受理した内容は自動保存が正常な時に欠落・重複せず、締切後の入力は受理しない。解除の失敗が残りの解放を飛ばさない | `MainWindow.OnClosing/OnClosed` → `OrderedAsyncDisposable` → CLI・保存・MainWindow VM → Session VM → SessionService → transport。保存購読が受信停止より先に解け得る。CLI accept の終了待ち、transport の 3 秒の待機、writer の drain、レイアウト保存失敗を別々に照合。競合は未実測 | AC4・AC5・AC6 |

**成立条件**　S1 は描画を再開すると現世代の値と既存の表示履歴を確認できること（AC1〜AC3）。S2 は通常と自動待受の Close が共通の終了経路で完了し、受理した集合と NDJSON を照合できること（AC4〜AC6）。S3 は 6 枠、起動パス、データと依存契約を維持すること（AC7）。

| ID | 受け入れ条件と合否の観測 |
|---|---|
| AC1 / I1・S1 | Dispatcher の表示処理をテスト信号で保留したまま、Log・Telemetry の受理と保存、既存 CLI 応答、同じ設定での自動再待受・新接続・Welcome 属性の反映が進む。UI 解除後だけ進んだ場合は不合格。 |
| AC2 / I1・S1 | Telemetry の Store 通知経由と SessionService の通知経由で、別々に実際の表示処理から例外を起こす。Log と Telemetry の自動保存、後続の表示と処理、CLI / 再接続、Dispatcher の生存を確認。例外後にその表示への次の更新も試行する。 |
| AC3 / I2・S1 | 旧通信から未受理の callback と、既に WPF に投入した旧表示を止め、リセット／新接続後に放す。旧入力による Store 更新・新たな保存と、旧仕事の画面更新は起きず、既に受理した旧記録は保存される。旧試行の終端通知または Hello 完了が新試行の Welcome の後に復帰しても、新試行の接続・交渉・CLI に反映しない。現試行で Welcome または接続の終端が Hello の完了通知より先に処理された場合も、確定した状態を巻き戻さない。VM 解放後の callback も画面更新ゼロ。新接続が Log を送らない場合も、リセット前の保持 Log が再表示される。Log・Telemetry・Commands の保持内順序と Session の履歴・最新の接続表示を照合する。 |
| AC4 / I3・S2 | 通常 Close を CLI の送信開始（保留登録の通知付近）と、送信中の取消し（失敗通知付近）に別々に重ねる。開始済み要求は既存の完了・取消し経路で収束、decode 済みで受理前の CLI 要求を締切後に解放しても、command・inspect の送信に入らない。連続 Close は一つの終了に合流し、STA 外から Close・CLI の終了を観測する。 |
| AC5 / I3・S2 | Log と Telemetry を流す中で Close。締切を最初に受理した Close が受信許可を閉じた時点とする。製品の受理点で、保存キューから独立に識別子を確認する。Log と Telemetry を別々の試行で対象にし、対象種の 1 件を受理後・enqueue 前に止めて締切を通す。他方の種は事前に受理しておく。別試行では実 transport が入力を decode した後、受理直前で止める。Close の締切の後に解放し、受理口による拒否を観測する。両 NDJSON を終了後に再読し、受理集合の各 ID が 1 回、受理順の種別内列が一致し、拒否 ID は 0 回。Close より前に writer の drain が完了し、CLI とループが終了し、購読を外す。表示や transport timeout だけでは完了としない。 |
| AC6 / I3・S2 | `--listen` の再待受、待受開始前または socket 取得後・loop 登録前の接続処理に Close を重ね、終了中に新規待受や Hello を開始せず、受理集合と終端を AC5 と同じ条件で確認する。別の検査では通常 Close でレイアウトのシリアライズを失敗させ、保存・通信・全 VM の解放を試みて Close が完了する。writer の書き込み失敗を注入した場合は、保存不能を既存の診断出力に残し、残りの解放を試みる。 |
| AC7 / S3 | 同じ 6 ID と配置・テンプレート、手動起動と `--listen`、CLI の応答、NDJSON の主要欄と Welcome 属性を既存検査で確かめる。プロトコル、保持容量、プロジェクト依存、Unity、XML の復元ルールは基準版との差分照合で確認する。 |

- ここでは答えない問い: 新規枠の一覧登録・旧 6 枠の XML を 7 枠で復元する規則は DS-R4 第2段階。Shell の別 assembly は第3段階。Viewer の公開契約と Commands の期限駆動の移転は DS-R5・R6。
- 分割判断: 通知の変更と終了の変更を責務と検査で分ける。Close 中の受信・CLI が表示を待てば drain 自体が成立しないため、第1段階では両者を一体の受け入れ境界とする。レイアウト復元・Shell 移設は独立した変更理由と Windows 検査を持つため後続の個別計画に渡す。
- GO: AC1〜AC7 が固定 head の証拠で成立し、阻害指摘が閉じている。NO-GO: 反例が成立する。必須証拠の欠落・ハング理由不明は判定保留。全条件を確認したらこの問いの検証を終える。
- 実装制約: App 内で完結。既存の Core / Wpf.Foundation への参照方向、transport/CLI の wire、保存形式を維持する。UI の実行・ディスク・transport の待ちを ingress の同期区間に含めない。テストはシグナルか注入時間で進め、`Task.Delay` / `Thread.Sleep` を使わない。
- A3 後の例外承認 / 決定記録 / 未決事項: なし。

## 3. 責務マップ

パスは特記以外 `tools/DebugStudio/src/DebugStudio.App` から。行数は基準版と予定増分。

| ファイル | 責務・公開範囲・所有と寿命・テスト境界 | 行数 |
|---|---|---|
| `Core/Infrastructure/UiNotificationSubscription.cs`（新規） | App が Dispatcher の非同期待ち行列を渡す。内部型が VM ごとの捕捉値、投入・集約、世代、解除、表示例外の遮断を扱う。受信データの解釈と保存を持たない。偽 scheduler と実 STA の両方で試す | 0 → 約 110–160。新規の分離は scheduling の理由と VM の表示の理由が異なるため |
| `Core/Services/SessionReceiveAdmission.cs`（新規） | App 内の受理判定・世代無効化・in-flight 待機。Close と競合する受信・接続開始・CLI の許可を同じ締切で決める。session から Close までの寿命、内部型、WPF / transport / I/O を参照しない。合成入力の拒否と drain を単体確認 | 0 → 約 65–100 |
| `Core/Services/DebugStudioServerSessionTransport.cs`、`SessionService.cs`、`SessionResetPolicy.cs` | transport の受信 loop に組み付ける試行 identity を callback の起点に保持する。facade は connect 前の旧試行停止と drain、reset、新試行開始の順を整える。ResetPolicy は現行の Store 初期化に集中。state・Hello の完了を試行 identity に結び、正本に適用する前に現試行と照合する。内部の配線に限り、CLI/transport interface の公開変更なし。実 loopback と fake で確認 | 536 / 223 / 56 → 約 +35 / +35 / +5。transport は既に 500 行超。受理ロジックは別ファイルへ置き、transport 内は既存 loop 構築と終了の変更に留める |
| `Core/Services/SessionCapabilityCoordinator.cs`、`Core/Stores/CapabilityStateStore.cs` | Hello の完了を現試行の交渉に適用する。Hello の結果待ちに限る条件付き更新を既存ロック内で実施。既存 handshake 契約と属性反映は維持し、完了順の反例を試す | 52 / 146 → 各約 +5–15 |
| `Core/Services/SessionMessageRouter.cs` | 受理を通過した配送に対し、同じ Store と保存イベントを既存の順で更新する。受理のポリシーを持たない。既存の Router・保存テストで照合 | 124 → 約 +0–10 |
| `Core/Composition/AppShutdown.cs`（新規）、`AppCompositionRoot.cs` | 前者は共通の締切と App 所有物の解放順。後者は Dispatcher、内部受理口、既存 CLI・自動待受・保存の組み立てだけ。順序付き解放は `OrderedAsyncDisposable` を利用。Session VM の最終通信解放の委譲を維持する。結合試験用に内部の composition 入力で transport / CLI の localhost URI、layout / Log / Telemetry の空の出力先、受理前・受理後・実終端の観測を差し込めるようにする。製品の入口も同じ組み立てを使い、既定値は現行どおり | 0 → 約 50–85 / 302 → 約 +30 |
| `App.xaml.cs` | 通常の App startup を所有。内部の試験用起動だけ自動 Window 生成を抑え、製品と同じ App と辞書を単一 STA に載せる | 19 → 約 +8–15 |
| `MainWindow.xaml.cs` | 同じ STA 上で最初の Close と最終 Close を仲介し、レイアウト保存を 1 回試みる。合成した寿命へ締切と解放を委譲。レイアウトのシリアライズ呼び出しを失敗させる内部テスト入力と、Dispatcher を実際に動かす結合検査を持つ | 93 → 約 -10〜+12 |
| `Features/Logcat/LogViewerViewModel.cs`、`Features/Telemetry/TelemetryWindowViewModel.cs` | Store の更新要求を新境界へ接続。各 VM が描画と解除を所有し、既存表示状態と順序は現行の読み口を使う。UI 更新コードと単体検査を再利用 | 484 / 488 → 各約 +0〜20。500 行を超えても scheduling を実装せず購読先だけを差し替える。今回の変更と独立な既存表示処理の移動は後続 |
| `Features/Commands/CommandWindowViewModel.cs`、`Features/Hierarchy/HierarchyViewModel.cs`、`Features/Inspector/InspectorViewModel.cs`、`Features/Session/SessionWindowViewModel.cs` | 各 VM の表示購読を非同期化し、解除時に保留を失効。Commands の Timer と Session の最終解放は既存の所有を継続。Session は接続表示と履歴の受け取り方を分ける。既存の表示検査に順序・解除を追加 | 340 / 255 / 216 / 359 → 各約 +5–30 |
| `Core/Services/AutoListenService.cs`、`DebugStudioCliControlService.cs` | 終了開始後の再待受・新規 CLI 操作を締め、実行済みの停止を待つ。CLI は read / command の decode 後、要求ごとに受理を照合する。既存の状態・取消し・応答の所有者。内部の締切確認だけを増やす | 146 / 415 → 各約 +10–20 |
| `tests/DebugStudio.App.Tests` | `UiNotificationSubscriptionTests.cs` と `SessionReceiveAdmissionTests.cs` は単体。 `NotificationIsolationTests.cs` と `ShutdownOverlapTests.cs` は STA・実 App 配線・loopback と手順制御。新規結合と既存の `ShellCompositionTests` の App 生成検査を同じ xUnit collection の fixture に載せる。テストホストに製品 App と STA Dispatcher を一つ立て、実辞書を読み、製品 composition で Window を逐次生成する。fixture は `OnExplicitShutdown` を使い、各 Window の Close と最後の Dispatcher 終了を分ける。通常の Windows CI 一括実行も同じ fixture を使う。既存 VM テストは同期通知を仮定する箇所だけ pump する | 新規各約 60–200。fixture と検査を責務の違いで分ける |
| `tools/DebugStudio/README.md`、`.github/workflows/debugstudio.yml` | 実装後に現況を更新。既存 Windows CI の下限 6 TRX・631 件を移設なしで維持し、新規テストを含む実成功件数へ更新 | 81 / 144 → 約 +6 / 値の更新 |

## 4. 実装計画

1. 表示通知は Store、SessionService、AutoListenService の購読側から、同一 STA でも必ず非同期で出す。購読先ごとに投入・描画失敗を隔離。受信 thread で WPF の処理をしない。LogViewer・Telemetry・Hierarchy・Inspector・Commands の最新表示は、現世代 Store から読む更新合図にまとめる。Log・Telemetry・Commands は既存の Store が持つ履歴を既存順で読む。Session の activity は発生時の値を文字列として写し、同世代の発生順を保つ FIFO で扱う。保留中の activity は直近 200 件を残す。再接続時は旧世代の未表示分を捨て、表示済みの分と新世代の分に既存の新しい順・上限 200 件を適用する。保存の受理集合は表示の間引きに依存させない。接続・能力の現在表示は新しい状態が古い結果で戻らないようにする。UI へ元 envelope や可変配列をそのまま渡さない。
2. 旧試行の identity は receive loop を作る所で捕捉する。再接続は旧試行を失効→受理済み配送の drain→表示の世代切替→Store の reset→新試行開始。世代は callback 実行時に取り直さない。Connected・Faulted・Disconnected、遅い Hello 完了にも起点の試行を付ける。現試行の判定と state・交渉への適用を直列化し、現試行の終端通知を一度だけ順に届ける。CLI や AutoListen にも旧試行の状態を通知しない。Hello の完了・失敗は、同じ試行で結果待ちの間だけ適用する。Welcome の確定と接続の終端はその適用権を失効させる。表示開始の判定は失効と同じ順序で確定し、描画はその同期区間の外で行う。reset 後に旧世代から新たな描画を開始しない。複数段の UI 反映は次の変更に入る前も失効を確認する。LogStore は再接続で保持を維持するため、新世代で一度再読を要求し、次の Log を待たずに表示する。解除は失効を先に立て、購読解除と積み残しの破棄を続ける。
3. 受理は、受信 callback が試行の一致と終了前であることを原子的に確認し、in-flight に入った時。保存対象の ID をここで観測する。受理済みの配送は Store 更新から既存の router イベントと enqueue までを完了する。最初の Close を受理した STA 呼び出し中に受信・接続開始・CLI の許可を同じ締切で閉じる。再入し得る処理より先に共有 cleanup を公開する。接続試行は開始の許可を得る時点で取消しと実完了の待ち先を登録し、await 後の待受・reset・Hello は、現試行かつ受付中の判定と各段の開始確定を同じ同期区間で行う。先に確定した段は登録済みの取消しと終端待ちの対象とし、締切が先ならその段を開始しない。テストでは段の開始確定前に止め、Close と競合させる。切断した試行も、accept・receive・終端処理の実完了まで待ち先を保持する。レイアウト保存を同じ STA で試み、再待受停止・CLI 取消し・transport 停止を要求した後、CLI と transport の実完了および受理済み配送の完了を待つ。保存購読をそこで外し、writer の Dispose、VM と共有物の解放、最終 Close の順に進む。transport の停止 timeout は実完了と区別し、停止を打ち切った段階でも配送を保護する。
4. 手動と自動待受の両方から共通経路を使う。cleanup 中も Dispatcher は動ける。失敗を記録して残りを試す責任は既存の順序付き解放に寄せる。二重の SessionService.Dispose を作らない。保存不能とレイアウト保存エラーは既存の診断の経路に出す。writer には既存の onError を使い、初期化時の失敗も Release 実行で読める同じ診断先に送る。書き込み失敗時は正常 drain の証拠と区別し、保存完了を記録しない。
5. 差し戻し: 同一受理境界を既存の App の依存で構成できない場合、既存の保持・CLI・XML・公開契約に変更が必要な場合、Windows の証拠経路を §5 の前提で確保できない場合は Phase A へ戻す。

## 5. テストとレビュー計画

- 起点 filter: `dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --filter 'FullyQualifiedName~UiNotificationSubscriptionTests|FullyQualifiedName~SessionReceiveAdmissionTests|FullyQualifiedName~NotificationIsolationTests|FullyQualifiedName~ShutdownOverlapTests'` を基本に、修正した VM・transport・保存・CLI の既存クラスを選ぶ。
- 判定必須の新規名（namespace は `DebugStudio.App.Tests`）。単体では偽 scheduler と明示シグナルで確認し、結合は製品と同じ通信・保存・Dispatcher を通す。

| AC | 必須テストと観測 |
|---|---|
| AC1 | `NotificationIsolationTests.PausedDisplayDoesNotBlockReceiveSaveCliOrReconnect` |
| AC2 | `UiNotificationSubscriptionTests.ThrowingDisplayDoesNotPreventLaterWork`、`NotificationIsolationTests.DisplayFailureDoesNotStopOtherSubscribersOrPersistence`（Store・SessionService を別 case） |
| AC3 | `SessionReceiveAdmissionTests.RetiredAttemptCannotEnterAndExistingWorkDrains`、`UiNotificationSubscriptionTests.ResetAndDisposeInvalidateQueuedWork`、`NotificationIsolationTests.ReconnectPreservesCurrentHistoryAndIgnoresOldWork`、`NotificationIsolationTests.OldTerminalAndLateHelloCannotRollBackCurrentSession` |
| AC4 | `ShutdownOverlapTests.ManualCloseCompletesWithCliInFlight`（開始・取消し・締切後の受理拒否の各 case） |
| AC5 | `ShutdownOverlapTests.ManualCloseDrainsExactlyTheAcceptedLogAndTelemetry` |
| AC6 | `ShutdownOverlapTests.AutoListenClosePreventsRestartAndDrains`（再待受・接続準備と受信 drain の各 case）、`ShutdownOverlapTests.LayoutSaveFailureDoesNotSkipCleanup`、`ShutdownOverlapTests.PersistenceFailureIsReportedAndRemainingCleanupRuns` |
| AC7 | `ShellCompositionTests.AppCompositionRoot_既定でServerSessionTransportを組み込む` と `ShellLayoutPersistenceTests`・`DebugStudioServerSessionTransportTests`・`AutoListenTests`・`CliReadServiceTests`・`CliControlLifetimeTests`・`TelemetrySessionIntegrationTests`・`LogPersistenceServiceTests`・`TelemetryPersistenceServiceTests`・`ControlLifetimeTests` の既存名全件。対象 head のソース／列挙で確定し、TRX と照合する。差分で project/Unity/protocol の変化を検査 |

- Windows 検証経路: [DS-R3](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420) と同じ対応済み Windows x64、.NET 8 / Windows Desktop Runtime 8 の担当が、clean checkout で実行する。基準版の DebugStudio、protocol、Windows CI の対象定義は DS-R3 マージ head と差分がない。同じ入力で Windows の Restore and test ステップが成功済み。凍結前には担当の割当、`dotnet --list-runtimes`、既存 STA 合成・loopback・隔離出力先と、§5 の stage / fetch の利用可否を確認する。今回の担当・Windows のローカル疎通は未確認。新しい競合試験の初回は候補 head の検証で行う。 [Windows CI](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53089460303/job/164397374692)
- 動作確認: B 後に実行担当が Windows で製品を通常起動し待受開始→Close、`--listen` 起動→Close を各 1 回。通常の構成と終了ログを残す。競合と正確な集合は判定 C の限定 run で取得する。
- 判定 C の限定 run: Windows の `tools/DebugStudio` で上表の新規 4 クラスと既存クラスを 2 群に分け、群ごとに新しい testhost と空の出力先で 1 回ずつ流す。filter は群のクラス名を `FullyQualifiedName~` と `|` で連結する。

  ```powershell
  dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --filter $filter --logger 'trx;LogFilePrefix=ds-r4' --results-directory $resultsDir --blame-hang-timeout 120s --blame-hang-dump-type none
  ```

  TRX の全必須 case が PASS し、exit 0 で testhost が自然終了することを確認。試行の開始・解除はシグナルで制御し、STA 外で最初の Close の受理から最終 Close・CLI・受信終端までを 30 秒で監視する。VSTest のハング打ち切りを別の監視として使い、打ち切りで終わった run は採用しない。各試行は固有ポート・空の保存先を使用し、実 Unity や既存データを使わない。後着の拒否は受理直前で止めた専用試行で観測する。
- 出所: AC1〜AC7 は独立した Windows 実行。既存 Windows CI は通常の統合チェック。現行 workflow は通常成功時の TRX を配布せず、CI 緑で Windows の締切・NDJSON を代替できない。
- 証拠: 実行担当が対象 base/head、SDK/Runtime、ケースとコマンド、TRX、stdout/stderr、発生順とタイムアウトの有無、テストで採った受理/拒否 ID・保存前後の NDJSON を保全する。判断担当は、テスト送信側の固有 ID と保存独立の受理観測から集合を導き、終了後にファイルの原本を手で照合する。AC5/AC6 の手順は各入力種別で締切前の sentinel と締切後の sentinel を置き、比較可能な小さい集合を使う。判定 C 専用の照合 script・合成期待値ファイルは用いない。独立した実行の後、Windows で Workflow task を開始済みと確認し、既存 Artifact Storage に stage。同一 Windows ホストの C / C′ が別セッションで fetch し、版・hash・必須内容の閲覧を確認する。計画はこの受渡し経路を凍結前に確認する。
- 高コスト証拠: なし。Windows の STA と loopback の必須証拠は C の限定 run を各群 1 回で取得する。15 分以上の実行は予定なし。限定 run は 120 秒の進捗監視を含め各群上限 10 分、2 群で計 20 分を見込む。超過を埋める反復は工程規則に従う。
- 誤った実装の patch: なし。失敗例は受理締切・遅着・表示例外を直接テストする。
- 全回帰ゲート: 流さない。

### 5.1 A2 の独立レビューと A3 の採否

| 観点と担当 | 固定入力 |
|---|---|
| 目的、別セッションの Codex（OpenAI GPT-6） | §1 の目的・利用者の原文のみ。SHA-256 `98e6e4ee2f4aabde3645a76effd3b02c5b30a624de294e898f4f566cbac27771` |
| アーキテクチャ、別セッションの Codex（OpenAI GPT-6） | clean detached base `736b9205128b44eccd0343bfaa5b91f8c76f8071`、revision 1 の固定 copy。SHA-256 `d9099a6519ada6105241ccafc01aefc289c97b0f0589a35e1077a4ed16628dbd`。担当が HEAD・clean・hash を確認 |
| 高リスクの代替構成、別セッションの Codex（OpenAI GPT-6） | 全体計画 §3・§4 を基に固定した第1段階の A0 packet（目的、現況、制約、対象外、Windows 検証、停止条件）。初稿・他の所見・コードは渡していない |

各担当は所見を共有せずに回答した。同一モデル系列のため共通の盲点がありうる。A3 統合は起草担当が行った。アーキテクチャ担当には統合の差分を再提示し、段の開始と締切の原子性、現試行の終端後の Hello 完了の 2 点を追記した。実装の独立レビュー・証拠監査の担当にはこの Phase A に未関与のセッションを割り当てる。

| 所見 | A3 の採否と理由 |
|---|---|
| 目的・代替構成。画面に出ていない受理済み記録も Close で保存し、追加操作を求めない | 採用。共通の受付締切と drain、CLI の既存完了・取消し、NDJSON の独立照合を AC4〜AC6 と §4 に明記。新しいモードや操作は目的に要らない |
| 目的。保存に失敗した時に保存済みとしない | 採用。writer の既存エラー通知で保存不能を記録し、残りの解放を試みる。診断は既存経路を使い、通常 Close の確認 UI や新しい復旧機構は追加しない |
| アーキテクチャ。Close と接続試行・CLI の受理と実終端 | 採用。受理の共通締切、試行開始時の完了待ち先、受信 task 切り離し後の所有、decode 後の CLI 受付を §4 と AC4〜AC6 に反映した |
| アーキテクチャ・代替構成。旧 callback と遅い Hello | 採用。起点の試行 ID を配送・状態・Hello に適用し、正本と表示の両方で反例を閉じる。Hello は同じ試行内の先行 Welcome も保持する。AC3 と責務マップに追加した |
| アーキテクチャ・代替構成。最新値の集約と履歴、例外後の回復 | 採用。再接続後の新着なしで Log を再読し、Session の表示済み履歴と旧世代の保留分を区別した。次の通知が描画を再試行できることを AC2 とする。Session のための永続カーソルは不要。既存保持からの再読と最大 200 件の保留で今回の表示契約を扱えるため不採用 |
| アーキテクチャ・代替構成。受理と拒否の観測 | 採用。同じ受信 loop での同時保留をやめ、Log と Telemetry は個別試行、デコード済みの拒否も別試行にする。各回で保存から独立した ID と実ファイルを照合する |
| アーキテクチャ。Windows の App singleton と実データ隔離 | 採用。既存合成と新規結合を共有 STA fixture に載せ、既定の製品起動と同じ composition を隔離入力で使う。Windows 担当・ローカル疎通と Evidence 取得は凍結前の確認事項 |
| 基準版更新 | A1 の `736b9205` から A3 の `8408aa08` は CI-H1 の Harness README と offline scope の 4 ファイルのみ。DebugStudio、Windows CI・プロトコル、レビュー・Evidence 規約に差分がなく、基準から導いた所見を維持する。目的・利用者の原文も同一 |

## 6. 実装と動作確認

未実施。

## 7. 判定

- 判定 C: 未実施
- 全回帰ゲート: 流さない

## 8. 独立レビュー、証拠の監査と引渡し

- 実装の独立レビュー: 未実施
- 証拠の監査: 未実施
- 保存・引渡し・Phase D: 未実施
