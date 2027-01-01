# DS-R4 第1段階　DebugStudio の表示通知と終了

## 0. 状態と引継ぎ

- type: slice
- status: Phase D（判定 C は GO、証拠の監査は PASS）
- branch: `codex/debugstudio-r4-notifications-shutdown`
- implementation base commit: `124b8d6712c26a64a0cfa8759ffa5a1bf6831e09`（凍結時の `develop`）
- implementation head commit: `73aca4ca2306868d56cbf900cffc20d1289124b6`
- A3 凍結記録: 2027-01-01、owner（依頼者）が「それ終わったら凍結しよ、develop進んでたら取り込んで」と指示した。第 2 巡の対応後、同日 `develop` が上記 base と一致することを確認し、revision 4 を凍結。凍結 SHA は `9a63ffe585e2b2a3a5499d8b1905d8de3b2a85cb`。owner が「差し戻しはいいけど作業はここでして」「それから凍結してそのままphaseBやって」と指示した。2027-01-01、§5.4 の 5 件と差分再確認を反映した revision 5 を凍結。
- risk: high（受信と並行するリセット・終了、保存購読と transport の寿命）
- owner: root（依頼者）
- created: 2027-01-01
- expires: 2027-03-31 または置換時
- harvest to: [現況案内](../../tools/DebugStudio/README.md) の「起動と終了」「受信、CLI、自動保存」、[全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §4・§6 の後続への入力
- Phase A snapshot: 凍結 commit の本 HANDOFF を Phase B・C・C′ の固定入力とする。Git 外の必須補助ファイルはなし。
- Phase B result snapshot: 基準 commit と implementation head の差分、§6。T1・動作確認の生結果は進行役が保全し、レビュー用の取得案内から参照する。
- evidence bundle: 判定の原本をローカル固定済み（未昇格）。監査の担当が取得・閲覧を確認済み
- C′ blind bundle: 判定と同じ bundle（所見なし）。取得・閲覧を確認済み
- 引継ぎ票: 次は Phase D。恒久の知見を README と全体計画へ移し、この HANDOFF を削除して PR #426 をマージし、task を終える。owner は 2027-01-02 に、AC7 の 1 要素の例外と、監査で製品の不具合が出なければマージする事を承認した（§7）。
- Workflow task: `ds-r4-notifications-shutdown`。Windows で開始済み。証拠の保存・引渡しは §5 に従う。

## 1. 目的と対象外

- 目的: DebugStudio の表示処理が遅延・失敗しても、記録の受信・自動保存と CLI・再接続を進められ、ウィンドウを閉じる時には受理済みの記録を保存して終了できるようにする。
- 利用者: Unity の接続、診断表示、稼働中の CLI、自動保存を使う DebugStudio の利用者。
- 現況: DS-R3 は [PR #420](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420) で統合済み。DS-R1 の残りは独立の移設候補。DS-R2 は保存ログの利用先がある時に進める。次に着手するのは [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md#ds-r4-内の順序) の第1段階。App の手動待受と `--listen` は、受信、CLI、保存を同じ composition から利用する。手動 Close は同期、`--listen` の Close は非同期。現行コードを辿った範囲は §2。
- 対象外: 一覧登録・旧 XML の補完・Shell 移設、新しい Viewer や UX、プロトコル、NDJSON スキーマ、ファイルの耐障害性やリトライ、OS によるプロセス強制終了からの復旧、Commands 期限駆動の寿命移転、Unity 変更。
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
| I2　リセット後に旧試行の通知で現在表示が変わらず、VM 解放後に描画が始まらない。リセット前に履歴へ受け付けた activity は履歴として残る | `SessionService.ConnectAsync` → `SessionResetPolicy.ResetForConnect`、transport の receive loop と state event、VM の解除と Dispatcher に残る callback。transport の上限付き待機はループの実完了を保証しない。受信ループの起動直後に切断されると、同じ試行で終端の後に `Connected` を発行し得る。探索範囲は手動接続・自動待受と VM 解除。WPF の再入を含む順序は Windows 未確認 | AC3 |
| I3　締切前に受理した内容は自動保存が正常な時に欠落・重複せず、締切後の入力は受理しない。解除の失敗が残りの解放を飛ばさない | `MainWindow.OnClosing/OnClosed` → `OrderedAsyncDisposable` → CLI・保存・MainWindow VM → Session VM → SessionService → transport。保存購読が受信停止より先に解け得る。WPF のアプリ終了では Close の取消しが効かず、`OnClosed` の後に Dispatcher が終了し得る。GUI の socket 送信が `_gate` を保持すると、停止側が取消しを出す前に待たされる。transport の 3 秒の待機と GUI 送信停止は第 1 巡で Linux の基準コードによる再現あり。WPF の順序は静的照合。Windows の競合は未実測 | AC4・AC5・AC6 |

**成立条件**　S1 は描画を再開すると現世代の値と既存の表示履歴を確認できること（AC1〜AC3）。S2 は通常の Close と、WPF の `Application.Shutdown()` が取消しを無視する Close が、手動と自動待受の両方で共通の終了処理を完了し、受理した集合と NDJSON を照合できること（AC4〜AC6）。S3 は 6 枠、起動パス、データと依存契約を維持すること（AC7）。

| ID | 受け入れ条件と合否の観測 |
|---|---|
| AC1 / I1・S1 | Dispatcher の表示処理をテスト信号で保留したまま、Log・Telemetry の受理と保存、既存 CLI 応答、同じ設定での自動再待受・新接続・Welcome 属性の反映が進む。UI 解除後だけ進んだ場合は不合格。 |
| AC2 / I1・S1 | Telemetry の Store 通知経由と SessionService の通知経由で、別々に実際の表示処理から例外を起こす。Log と Telemetry の自動保存、後続の表示と処理、CLI / 再接続、Dispatcher の生存を確認。例外後にその表示への次の更新も試行する。 |
| AC3 / I2・S1 | 旧通信から未受理の callback と、既に WPF に投入した旧表示を止め、リセット／新接続後に放す。旧入力による Store 更新・新たな保存と、旧仕事による現在表示の更新や activity の追加は起きず、既に受理した旧記録は保存される。旧試行の終端通知または Hello 完了が新試行の Welcome の後に復帰しても、新試行の接続・交渉・CLI に反映しない。現試行で Welcome または接続の終端が Hello の完了通知より先に処理された場合も、確定した状態を巻き戻さない。接続直後の切断で同じ試行の終端を先に確定した場合、後着の `Connected` は state、購読先、表示に適用されず、手動待受を再開できる。VM 解放後の callback も画面更新ゼロ。新接続が Log を送らない場合も、リセット前の保持 Log が再表示される。Log・Telemetry・Commands の保持内順序と Session の履歴・最新の接続表示を照合する。Dispatcher を止めたまま自動再待受し、旧試行で受け付けた最後の activity と通常切断の行が、新試行の行に続いて既存の順序・合計上限 200 件で描画されることを確認する。GUI Inspector 送信を保留して Stop し、旧試行の Pending が切断の表示に収束すること、遅い完了が確定済み表示や新試行の選択を上書きしないことを確認する。 |
| AC4 / I3・S2 | 通常 Close を CLI の送信開始（保留登録の通知付近）と、送信中の取消し（送信の失敗を捕捉し、`CommandStore.MarkDispatchFailed` の適用を決める直前）に別々に重ねる。後者は Close の締切後にその処理を解放し、CLI が終わり、対象要求の失敗が CommandStore・UI に反映されないことを確認する。開始済み要求は既存の完了・取消し経路で収束し、decode 済みで受理前の CLI 要求を締切後に解放しても、command・inspect の送信に入らない。Commands と Hierarchy の Inspector 要求からの GUI 送信を別々に保留して Close を重ね、送信終了を待つ前に取消しを観測する。取消しに応じる送信は終端まで確認する。応じない送信を作る試行では、上限後の socket 中断、保存と残りの解放、Close と呼出元の操作完了を送信の保留解除より先に観測する。解除後の遅い完了に Store・UI への副作用がなく、transport が自分の残資源を一度だけ解放することを確かめる。連続 Close は一つの終了に合流し、STA 外から Close・CLI の終了を観測する。 |
| AC5 / I3・S2 | Log と Telemetry を流す中で Close。締切を最初に受理した Close が受信許可を閉じた時点とする。製品の受理点で、保存キューから独立に識別子を確認する。Log と Telemetry を別々の試行で対象にし、対象種の 1 件を受理後・enqueue 前に止め、他方の種は事前に受理しておく。Close の締切を通し、transport の停止待ちの開始信号を受けて注入時計を進める。3 秒の待機の打ち切りを示す信号を観測してから配送を解放する。解放前に保存購読がまだ有効で、writer も Close も完了していないことを確認する。別試行では実 transport が入力を decode した後、受理直前で止める。Close の締切の後に解放し、受理口による拒否を観測する。両 NDJSON を終了後に再読し、受理集合の各 ID が 1 回、受理順の種別内列が一致し、拒否 ID は 0 回。受理済み配送が enqueue まで返ってから保存購読を外し、writer の drain を確認してから Close を完了する。CLI と受信ループの実終端も確認する。transport の待機打ち切り、配送の完了、writer の完了は別々の観測点で判定する。 |
| AC6 / I3・S2 | `--listen` の再待受、待受開始前または socket 取得後・loop 登録前の接続処理に Close を重ね、終了中に新規待受や Hello を開始せず、受理集合と終端を AC5 と同じ条件で確認する。送信中の Hello が取消しに応じない場合も、上位の接続試行と自動待受の停止が raw I/O の保留解除より先に完了する。別の検査では通常 Close でレイアウトのシリアライズを失敗させ、保存・通信・全 VM の解放を試みて Close が完了する。writer の書き込み失敗を注入した場合は、保存不能を既存の診断出力に残し、残りの解放を試みる。手動と `--listen` を別々のホストで起動し、受理後かつ enqueue 前の記録を残して実際の `Application.Shutdown()` を STA から呼ぶ。強制 Close の `OnClosed` が入ったまま保存を待つことを STA 外で観測し、STA 外から配送を解放する。レイアウト保存と cleanup が各 1 回、受理済み Log・Telemetry がファイルに各 1 回、後始末の完了後に `OnClosed` と Dispatcher が終了することを確認する。 |
| AC7 / S3 | 同じ 6 ID と配置・テンプレート、手動起動と `--listen`、CLI の応答、NDJSON の主要欄と Welcome 属性を既存検査で確かめる。CLI command と inspect の送信中に Stop または再接続で試行を終え、切断通知を呼出元の帰結より遅らせる。command は既存の切断失敗（終了コード 1）、inspect は `disconnected` を返す。実際の期限切れは従来の timeout、Close で先に終了した control 接続は既存の取消しとして扱い、試行取消しだけで timeout や期限掃除を起こさない。プロトコル、保持容量、プロジェクト依存、Unity、XML の復元ルールは基準版との差分照合で確認する。 |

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
| `Core/Services/SessionReceiveAdmission.cs`（新規） | App 内の受理判定・世代無効化・in-flight 待機。Close と競合する受信・接続開始・CLI・GUI 送信の許可を同じ締切で決める。記録の配送完了を socket I/O の停止期限と独立に追う。session から Close までの寿命、内部型、WPF / transport / I/O を参照しない。合成入力の拒否と drain を単体確認 | 0 → 約 65–100 |
| `Core/Services/DebugStudioServerSessionTransport.cs`、`SessionService.cs`、`SessionResetPolicy.cs` | transport の受信 loop に組み付ける試行 identity を callback の起点に保持する。facade は connect 前の旧試行停止と drain、reset、新試行開始の順を整える。ResetPolicy は Store の初期化と現試行の切断確定時の保留状態の終端に集中。state・Hello の完了を試行 identity に結び、正本に適用する前に現試行と照合する。transport は試行ごとの socket、送信直列化、取消しと資源の最終解放を所有する。寿命のロックは送受信 I/O の待機より先に解く。停止待ちの時計は内部の `TimeProvider` で注入し、製品は `TimeProvider.System` と現行の 3 秒を使う。待機開始・期限到達を観測し、実 loopback と停止を制御できる I/O で確認する。CLI/transport interface の公開変更なし | 536 / 223 / 56 → 約 +60–100 / +35 / +5。transport は既に 500 行超。受理ロジックは別ファイルへ置き、残る変更は試行所有と通信の停止に限る |
| `Core/Services/SessionCapabilityCoordinator.cs`、`Core/Stores/CapabilityStateStore.cs` | Hello の完了を現試行の交渉に適用する。Hello の結果待ちに限る条件付き更新を既存ロック内で実施。既存 handshake 契約と属性反映は維持し、完了順の反例を試す | 52 / 146 → 各約 +5–15 |
| `Core/Services/SessionMessageRouter.cs` | 受理を通過した配送に対し、同じ Store と保存イベントを既存の順で更新する。受理のポリシーを持たない。既存の Router・保存テストで照合 | 124 → 約 +0–10 |
| `Core/Composition/AppShutdown.cs`（新規）、`AppCompositionRoot.cs` | 前者は共通の締切と App 所有物の解放順。後者は Dispatcher、内部受理口、既存 CLI・自動待受・保存の組み立てだけ。順序付き解放は `OrderedAsyncDisposable` を利用。Session VM の最終通信解放の委譲を維持する。結合試験用に内部の composition 入力で transport / CLI の localhost URI、layout / Log / Telemetry の空の出力先、受理前・受理後・実終端の観測、停止待ちの時計と停止を制御する I/O を差し込めるようにする。製品の入口も同じ組み立てを使い、既定値は現行どおり | 0 → 約 50–85 / 302 → 約 +30 |
| `App.xaml.cs` | 通常の App startup を所有。内部の試験用起動だけ自動 Window 生成を抑え、製品と同じ App と辞書を単一 STA に載せる | 19 → 約 +8–15 |
| `MainWindow.xaml.cs` | 最初の Close の同期準備、通常の閉じ直し、取消しが無視された `OnClosed` の待機を仲介する。レイアウトを 1 回保存し、表示購読と Timer を STA 上で停止してから、STA に依存しない解放へ渡す。シリアライズ失敗を注入できる内部入力と WPF の結合検査を持つ | 93 → 約 +15–35 |
| `Features/Shell/MainWindowViewModel.cs` | 各 VM の STA 上の表示停止と、通信・HTTP の最終解放を分ける。Session VM への通信解放の委譲と失敗後の残りの解放を保つ | 100 → 約 +10–25 |
| `Features/Logcat/LogViewerViewModel.cs`、`Features/Telemetry/TelemetryWindowViewModel.cs` | Store の更新要求を新境界へ接続。各 VM が描画と解除を所有し、既存表示状態と順序は現行の読み口を使う。UI 更新コードと単体検査を再利用 | 484 / 488 → 各約 +0〜20。500 行を超えても scheduling を実装せず購読先だけを差し替える。今回の変更と独立な既存表示処理の移動は後続 |
| `Features/Commands/CommandWindowViewModel.cs`、`Features/Hierarchy/HierarchyViewModel.cs`、`Features/Inspector/InspectorViewModel.cs`、`Features/Session/SessionWindowViewModel.cs` | 各 VM の表示購読を非同期化し、解除時に保留を失効。Commands の Timer と Session の最終解放は既存の所有を継続。Commands の送信、Session の接続・切断は VM の寿命付きの操作として開始し、完了後の表示通知を失効できるようにする。製品コマンドの公開型と操作時の二重実行防止を維持する。Session は接続表示と履歴の受け取り方を分ける。既存の表示検査に順序・解除を追加 | 340 / 255 / 216 / 359 → 各約 +5–30 |
| `Core/Services/TransportCommandSender.cs`、`InspectorQueryService.cs` | Commands と Inspector の要求の受理と試行の取消しを送信へ渡す。要求の受付を `TrackPending` / `BeginQuery` の前で照合し、遅い成功・失敗の state 更新も試行／終了の失効に従う。既存の要求・応答の意味を保つ | 104 / 85 → 各約 +10–25 |
| `Core/Stores/InspectorStore.cs` | 既存の Store ロック内で、現在の Pending 文書だけを同じ対象の切断失敗へ移す内部更新。現試行の終端を扱う ResetPolicy から呼ぶ。Store は試行 identity を所持しない。Ready・Unsupported 等を保持する case と Pending を終える case を単体検査 | 200 → 約 +20 |
| `Core/Services/CliReadService.cs` | inspect の要求単位で捕捉した試行の切断を、既存の `disconnected` として返す。既存の期限・呼出元取消し・応答購読を維持する。App 内の SessionService の送信帰結を読み取り、wire と公開 API は維持する | 119 → 約 +5–15 |
| `Core/Services/AutoListenService.cs`、`DebugStudioCliControlService.cs` | 終了開始後の再待受・新規 CLI 操作を締め、実行済みの停止を待つ。CLI は read / command の decode 後、要求ごとに受理を照合する。既存の状態・取消し・応答の所有者。内部の締切確認と command の試行失効を既存の切断失敗へ写す分岐を増やす | 146 / 415 → 各約 +10–20 |
| `tests/DebugStudio.App.Tests` | `UiNotificationSubscriptionTests.cs` と `SessionReceiveAdmissionTests.cs` は単体。 `NotificationIsolationTests.cs` と `ShutdownOverlapTests.cs` は STA・実 App 配線・loopback と手順制御。新規結合と既存の `ShellCompositionTests` の App 生成検査を同じ xUnit collection の fixture に載せ、既存の listener collection と同様に `DisableParallelization = true` を指定する。テストホストに製品 App と STA Dispatcher を一つ立て、実辞書を読み、製品 composition で Window を逐次生成する。fixture は `OnExplicitShutdown` を使い、各 Window の Close と最後の Dispatcher 終了を分ける。通常の Windows CI 一括実行も同じ fixture を使う。強制 shutdown の試行だけは `Application` の寿命を終えるため、同じ App.Tests assembly の名指しのケースを専用の子 testhost で各 1 回実行する。既存 VM テストは同期通知を仮定する箇所だけ pump する | 新規各約 60–200。fixture と検査を責務の違いで分ける |
| `tools/DebugStudio/README.md`、`.github/workflows/debugstudio.yml` | 実装後に現況を更新。既存 Windows CI の下限 6 TRX・631 件を移設なしで維持し、新規テストを含む実成功件数へ更新 | 81 / 144 → 約 +6 / 値の更新 |

## 4. 実装計画

1. 表示通知は Store、SessionService、AutoListenService の購読側から、同一 STA でも必ず非同期で出す。購読先ごとに投入・描画失敗を隔離。受信 thread で WPF の処理をしない。LogViewer・Telemetry・Hierarchy・Inspector・Commands の最新表示は、現世代 Store から読む更新合図にまとめる。Log・Telemetry・Commands は既存の Store が持つ履歴を既存順で読む。Session の activity は現試行で受け付けた時点の値を文字列として写し、試行をまたぐ受付順の FIFO とする。現在表示の世代切替は受付済みの文字列を消さない。旧試行の行から順に反映し、描画再開後、既描画行と受付済みの保留行を合成し、既存の新しい順で最新 200 件とする。表示済みコレクションは STA が更新する。保留キューも 200 件で上限を設ける。失効後の callback は履歴を追加できず、VM 解放時に履歴の保留も失効させる。保存の受理集合は表示の間引きに依存させない。接続・能力の現在表示は新しい状態が古い結果で戻らないようにする。UI へ元 envelope や可変配列をそのまま渡さない。
2. 旧試行の identity は receive loop を作る所で捕捉する。再接続は旧試行を失効→受理済み配送の drain→表示の世代切替→Store の reset→新試行開始。世代は callback 実行時に取り直さない。Connected・Faulted・Disconnected、遅い Hello 完了にも起点の試行を付ける。現試行の判定と state・交渉への適用を直列化し、現試行の終端通知を一度だけ順に届ける。終端確定を主状態と同じ同期区間で扱い、同じ試行でも後着の `Connected` は適用しない。CLI や AutoListen にも旧試行の状態を通知しない。Stop または通信の通常・異常終端では、現試行の終端処理が、既存の切断処理と同じ順序境界で GUI Inspector の Pending 文書を切断として終える。旧試行の受付を閉じ、受理済み Inspector 配送を待ってから、次試行の reset や要求受付に先立って条件付きで更新する。Ready 等の確定済み文書と後続試行の文書は上書きしない。Close 締切後はこの表示用状態変更を行わない。Hello の完了・失敗は、同じ試行で結果待ちの間だけ適用する。Welcome の確定と接続の終端はその適用権を失効させる。表示開始の判定は失効と同じ順序で確定し、描画はその同期区間の外で行う。reset 後に旧世代から現在表示の描画を開始しない。受付済み activity の描画は履歴の経路だけで進める。複数段の UI 反映は次の変更に入る前も失効を確認する。LogStore は再接続で保持を維持するため、新世代で一度再読を要求し、次の Log を待たずに表示する。解除は失効を先に立て、購読解除と積み残しの破棄を続ける。
3. 最初の Close の STA 呼び出し中に、受信・接続開始・CLI・GUI 送信の許可を同じ締切で閉じる。再入し得る処理より先に共有の終了完了を公開する。接続試行の許可時点で取消しと完了の待ち先を登録する。待受・reset・Hello の各段は、現試行かつ受付中であることの判定と開始の確定を同じ同期区間で行う。
   - 通信の停止では GUI と CLI の送信に試行の取消しを結び付ける。停止は `_gate` や送信枠の待機より先に取消しを要求する。リクエスト開始時の試行を送信と応答待ちの両方で使い、試行の失効と要求側の取消し・期限を区別する。試行で中止した送信は App 内の切断結果へ変換する。呼出元が先に成立させた応答や取消しは維持し、実際に要求期限が発火した場合だけ既存の期限切れにする。command は既存 Failed、inspect は既存 `disconnected` を使う。現在の接続状態の再読だけで切断を推測すると、既に再接続済みの場合を区別できない。期限の開始は socket I/O や取消しコールバックの完了を待たない。GUI・CLI・Hello の呼出元の待機は試行の取消しで終了できるようにし、その後も継続中の socket task は transport 側で追う。Commands と Inspector は要求状態を作る前に受理を確認する。CLI と GUI で共有する `TransportCommandSender` では、失敗を捕捉した後の `MarkDispatchFailed` も試行と締切の順序に従う。締切が先なら、CLI の完了・取消しを返し、失敗を Store・UI に適用しない。締切前に確定した失敗は現行の経路で反映する。送信の直列化は試行ごとに維持し、状態と所有権のロックを socket I/O の await に持ち越さない。先に送信が止まれば通常の socket close を試みる。既存の停止待ち上限 3 秒で I/O の実終端が来なければ socket を中断し、未完了の操作を既存の診断へ記録する。実終端まで transport が試行固有の資源と task を保持し、遅い完了は試行固有の資源の解放に限る。終了済みの App の Store、購読、保存、Dispatcher に戻る経路を閉じる。App の残りの解放はこの I/O の終端を待たずに進める。
   - 記録は、受信 callback が試行の一致と締切前であることを原子的に確認して in-flight に入った時に受理する。保存対象の ID はここで観測する。受理済み配送が Store 更新から既存の router イベントと enqueue までを終えた後に保存購読を外し、writer の Dispose を待つ。socket I/O の中断や期限到達から配送完了を推定しない。受理後の配送には socket I/O や STA を待つ処理を置かない。
4. 手動と自動待受の両方で終了処理を共有する。
   - `OnClosing` の同期部分で締切と完了の公開、レイアウト保存、表示通知の失効と STA が必要な解放を一度済ませる。Commands の `DispatcherTimer` もここで止める。Commands と Session の `AsyncRelayCommand` は寿命付き操作の開始を担当し、WPF のコマンド継続に socket 操作の完了を待たせない。VM が実行中状態を管理し、終了後の操作完了や `CanExecuteChanged` の表示通知を失効させる。その後の再待受停止・CLI/transport 停止・受理済み配送の待機・writer と所有物の解放は STA のポンプ、Dispatcher への投入、UI コンテキストに戻る継続を必要とせずに完了する。通常の Close は取り消してこの完了後に閉じ直す。閉じ直しの Dispatcher 処理は共有完了の外に置く。
   - `Application.Shutdown()` などで取り消しが無視され、先に `OnClosed` に入った場合は同じ完了をそこで同期的に待つ。この経路で閉じ直しを予約しない。終了完了が先なら待機済みの結果を使う。どちらの経路でも表示解除、保存、SessionService の最終解放を各 1 回試みる。
   - 失敗後も残りの解放を試み、レイアウト保存と保存不能を既存の診断に出す。writer の既存 `onError` を使い、初期化の失敗も Release で同じ診断先から読めるようにする。書き込み失敗時は正常 drain と区別して記録する。
5. 差し戻し: 同一受理境界を既存の App の依存で構成できない場合、既存の保持・CLI・XML・公開契約に変更が必要な場合、Windows の証拠経路を §5 の前提で確保できない場合は Phase A へ戻す。

## 5. テストとレビュー計画

- 起点 filter: `dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --filter 'FullyQualifiedName~UiNotificationSubscriptionTests|FullyQualifiedName~SessionReceiveAdmissionTests|FullyQualifiedName~NotificationIsolationTests|FullyQualifiedName~ShutdownOverlapTests'` を基本に、修正した VM・transport・保存・CLI の既存クラスを選ぶ。
- 判定必須の新規名（namespace は `DebugStudio.App.Tests`）。単体では偽 scheduler と明示シグナルで確認し、結合は製品と同じ通信・保存・Dispatcher を通す。

| AC | 必須テストと観測 |
|---|---|
| AC1 | `NotificationIsolationTests.PausedDisplayDoesNotBlockReceiveSaveCliOrReconnect` |
| AC2 | `UiNotificationSubscriptionTests.ThrowingDisplayDoesNotPreventLaterWork`、`NotificationIsolationTests.DisplayFailureDoesNotStopOtherSubscribersOrPersistence`（Store・SessionService を別 case） |
| AC3 | `SessionReceiveAdmissionTests.RetiredAttemptCannotEnterAndExistingWorkDrains`、`UiNotificationSubscriptionTests.ResetAndDisposeInvalidateQueuedWork`、`NotificationIsolationTests.ReconnectPreservesCurrentHistoryAndIgnoresOldWork`、`NotificationIsolationTests.OldTerminalAndLateHelloCannotRollBackCurrentSession`（同一試行の終端後に届く `Connected` を含む）、`NotificationIsolationTests.AutoListenPreservesQueuedActivityAcrossReconnect`、`NotificationIsolationTests.StopEndsPendingInspectorWithoutApplyingLateCompletion` |
| AC4 | `ShutdownOverlapTests.ManualCloseCompletesWithCliInFlight`（開始・取消し・締切後の受理拒否の各 case）、`ShutdownOverlapTests.ManualCloseStopsWithGuiSendInFlight`（Command・Inspector と、取消しの応答／非応答の各 case） |
| AC5 | `ShutdownOverlapTests.ManualCloseDrainsExactlyTheAcceptedLogAndTelemetry`（各入力種の打ち切り後 drain と、受理直前の拒否の各 case） |
| AC6 | `ShutdownOverlapTests.AutoListenClosePreventsRestartAndDrains`（再待受・接続準備、Hello の取消しと socket の実終端の分離、受信 drain の各 case）、`ShutdownOverlapTests.LayoutSaveFailureDoesNotSkipCleanup`、`ShutdownOverlapTests.PersistenceFailureIsReportedAndRemainingCleanupRuns`、`ShutdownOverlapTests.ApplicationShutdownDrainsManualWindow`、`ShutdownOverlapTests.ApplicationShutdownDrainsAutoListenWindow` |
| AC7 | `CliControlPlaneRoundtripTests.AttemptCancellationReportsDisconnectWhileSending`（Stop・再接続、command・inspect。実期限切れと control 停止も区別）、`ShellCompositionTests.AppCompositionRoot_既定でServerSessionTransportを組み込む` と `ShellLayoutPersistenceTests`・`DebugStudioServerSessionTransportTests`・`AutoListenTests`・`CliReadServiceTests`・`CliControlLifetimeTests`・`CliControlPlaneRoundtripTests`・`ServerInversionVerticalSliceTests`・`TelemetrySessionIntegrationTests`・`LogPersistenceServiceTests`・`TelemetryPersistenceServiceTests`・`ControlLifetimeTests`・`CapabilityStateStoreTests`・LogViewer/Telemetry/Commands の既存ケースを含む App.Tests 全件。CLI と Hello/Welcome の実 listener、表示と既存テストの同居を確認する。差分で project/Unity/protocol の変化を検査 |

- Windows 検証経路: [DS-R3](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420) と同じ対応済み Windows x64、.NET 8 / Windows Desktop Runtime 8 の担当が、clean checkout で実行する。基準版と DS-R3 のマージ head の間で DebugStudio、プロトコル生成と定義、Windows CI の対象定義、Workflow と Artifact Storage の入口に差分がない。基準版の既存 STA 合成・loopback は同じ入力の Windows CI と DS-R3 のローカル判定の実績を採る。ローカル stage / fetch は DS-R1・R3 の引渡し経路を再利用する。本タスクでの Windows 再実行と evidence の配送は未実施。Cloud の B とは別に動作確認・T1 の Windows 実行担当を置き、判定 C は B から独立した Windows セッション、C′ は同じホストの別セッションに割り当てる。Windows の実行担当は初回着手時に `dotnet --list-runtimes`、隔離出力先、task の開始と既存 stage / fetch の利用可否を確認する。不成立なら担当が経路を整備し、正式な判定は実行・引渡し確認まで保留する。新規の競合試験は候補 head で検証する。 [Windows CI](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53089460303/job/164397374692) · [DS-R3 のローカル判定と監査](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/69c40f38528d32b8bcd97f90a6c1504b3d68f4cf/docs/handoff/DEBUGSTUDIO_REFACTOR_R3.md#7-phase-c) · [DS-R1 の引渡し実績](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/e25c850cc3f56af3ab270471e410c2809302719b/docs/handoff/DEBUGSTUDIO_REFACTOR_R1.md#8-phase-c-と-phase-d)
- 動作確認: B 後に実行担当が Windows で製品を通常起動し待受開始→Close、`--listen` 起動→Close を各 1 回。通常の構成と終了ログを残す。競合と正確な集合は判定 C の限定 run で取得する。
- 判定 C の限定 run: Windows の `tools/DebugStudio` で、`DOTNET_CLI_UI_LANGUAGE=en` を設定してから、候補 head の App.Tests を `--list-tests` で列挙し、既存ケースと上表の新規ケースを照合する。同じ head で App.Tests 全件を filter なしで 1 回実行する。新しい共有 App/STA fixture と既存ケースが同じ testhost で動くことを確認する。各実行の出力は空の専用ディレクトリへ保存する。

  ```powershell
  $env:DOTNET_CLI_UI_LANGUAGE = 'en'
  dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --logger 'trx;LogFileName=app.trx' --logger 'console;verbosity=normal' --results-directory $resultsDir --blame --blame-hang-timeout 120s --blame-hang-dump-type none
  ```

- 競合の制御: 試行の開始・解除はシグナルで制御する。STA 外で最初の Close の受理から cleanup・Window の終端までを 30 秒で監視し、I/O の停止期限は時計を注入して進める。固有ポート・空の保存先を使用し、実 Unity や既存データを使わない。強制 Close の 2 ケースは、それぞれが子プロセスで同じ App.Tests の自身の完全名だけを指定して起動する。子はビルド済みの App.Tests DLL を `dotnet vstest` に渡し、完全名で 1 ケースだけ選ぶ。子の実行モードを明示して再起動を防ぐ。親の fixture は `Dispatcher.Run()` と明示的な終了を使い、子は製品の入口と同じ `Application.Run()` で開始する。子は `Application.Shutdown()` から `Application.Run()` の復帰と STA スレッドの終了を確認し、停止済み Dispatcher を再度操作しない。終了を STA 外で確認してから生ログに印を残す。子の TRX・診断・NDJSON・生出力は各ケース専用で、CI が集計する `TestResults` ツリーの外に保全する。子の Blame の inactivity は 45 秒とし、親は各子を起動から 100 秒で監視する。子の Close 監視 30 秒と Blame 45 秒の合計に、起動と出力確定のため 25 秒を見込む。親側は 120 秒の Blame より前に結果を集約する。子の `dotnet vstest` にも `DOTNET_CLI_UI_LANGUAGE=en` を明示して渡す。子で Close の監視が切れた時は、到達済みの観測点と AC6 の監視時間切れを stdout とケース専用の証拠ファイルへ書き、flush してから失敗を返す。成功時の STA 終端の印も同じファイルに残す。
- App.Tests の合格: 同じ実行の TRX に列挙した全ケースが過不足・重複なく揃い、全件 `Passed`。子の 2 ケースを含む AC の観測と、共有 fixture の Dispatcher 終了も確認する。fixture の終端は `Dispatcher.Run()` からの復帰と STA スレッドの終了を STA 外で確認してから、実行を識別できる印を生ログへ残す。親・子とも通常は終了コード 0 を確認する。子では指定した 1 ケースの TRX `Passed`、STA 終了の印、AC6 の観測と NDJSON も個別に照合する。Windows の既知の testhost 終了ハングによる非ゼロ終了は親・子それぞれに同じ条件を適用する。同じプロセスの全予定ケースの合格と終了観測に加え、同じ実行の生ログに VSTest Blame の設定時間に対応する inactivity の行と `All tests finished running` の両方があり、全件完了後の testhost 停止だけが原因と確認できた場合に限り採用する。この停止に伴う crash/abort 表示は同じ停止の報告として扱い、別のクラッシュやランナーエラーは例外の対象外。AC の実行中のタイムアウトは NO-GO。子の原本で AC6 の期限違反を確認できれば、後続の testhost の停止が重なっても AC の失敗として扱う。AC の成否を確定できない親の監視による子の打ち切りや、終了ハングの原因が不明な場合は、原本を残して判定保留とする。親の TRX に子のケースの失敗が出ても、子の AC 不成立と実行基盤の不成立を子の原本で区別する。 [DS-R3 の判定規則](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/69c40f38528d32b8bcd97f90a6c1504b3d68f4cf/docs/handoff/DEBUGSTUDIO_REFACTOR_R3.md#5-テストとレビュー計画)
- 再取得: 合格した実行は取り直さない。判定保留は原本を先に調べ、環境側の原因を特定して除去した場合だけ同じ head で 1 回取り直す。実装の失敗は B へ差し戻す。
- 出所: AC1〜AC7 は独立した Windows 実行。既存 Windows CI は通常の統合チェック。現行 workflow は通常成功時の TRX を配布せず、CI 緑で Windows の締切・NDJSON を代替できない。
- 証拠: 実行担当が対象 base/head、SDK/Runtime、親・子の `DOTNET_CLI_UI_LANGUAGE`、ケースとコマンド、TRX、親・子の stdout/stderr・終了コード、fixture の Dispatcher 終了と Blame の診断、発生順とタイムアウトの有無、テストで採った受理/拒否 ID・保存前後の NDJSON を保全する。判断担当は、テスト送信側の固有 ID と保存独立の受理観測から集合を導き、終了後にファイルの原本を手で照合する。AC5/AC6 の手順は各入力種別で締切前の sentinel と締切後の sentinel を置き、比較可能な小さい集合を使う。判定 C 専用の照合 script・合成期待値ファイルは用いない。独立した実行の後、Windows で Workflow task を開始済みと確認し、既存 Artifact Storage に stage。同一 Windows ホストの C / C′ が別セッションで fetch し、版・hash・必須内容の閲覧を確認する。凍結前の経路確認は同じ仕組みの過去の引渡し実績を使う。本タスクの取得と独立した閲覧は判定 C と C′ の引渡し時に確認する。
- 高コスト証拠: なし。Windows の STA と loopback の必須証拠は App.Tests 全件 1 回で取得する。列挙と全件実行は子 2 ケースおよび 120 秒の進捗監視を含め計 10 分を見込む。上の条件で再取得する場合は該当 run を最大 10 分追加する。超過を埋める反復は工程規則に従う。
- 誤った実装の patch: なし。失敗例は受理締切・遅着・表示例外を直接テストする。
- 判定 C（2 回目、head `73aca4ca2306868d56cbf900cffc20d1289124b6`）: 判定保留。App.Tests 全件 1 回は 331 件成功・終了コード 0（列挙と過不足なし、強制 Close の子 2 件も成功）、`ReadCommandTests` は 16 件成功。製品の反例は無い。1 回目に保留した要素はすべて埋まり、AC1〜AC6 は成立。AC7 は「試行取消しだけで期限掃除を起こさない」だけが欠落。これを見る assert は、期限を過ぎた Pending が無い状態で `TimedOut` が無い事を見ているので、掃除が誤って走っても通る。CLI の処理が掃除を呼ぶのは、実際の期限切れの分岐だけである（ほかに Commands の画面のタイマーが、15 秒を過ぎた Pending を毎秒掃除する）。
- owner が承認した例外（A3 の後、2027-01-02）: AC7 の「試行取消しだけで期限掃除を起こさない」の観測を、必須証拠から外す。製品は正しく、将来壊れても、履歴に残る古い Pending に `TimedOut` が少し早く付くだけで、デバッグ用の道具として実害が無いため。owner の原文は「ただのデバッグアプリに何を求めてるのかすよね なんか実害ある？」と、例外の受け入れとマージの可否を尋ねた問いへの「良いです」。
- 判定 C（確定）: **GO**。同じ実行を使い、上の例外を前提に、判定の担当が AC1〜AC6 と AC7 の残りの要素の成立を確定した。例外は観測で成立したのではなく、欠落のまま受け入れた物である。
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

### 5.2 外部計画レビュー第 1 巡と採否

対象は revision 2 の `5d55f21f86a9875d6f82d07840f68102f166d66e`。レビューは Windows Desktop Runtime 8.0.11 の終了経路を静的に照合し、停止待ちと GUI 送信の反例を Linux の基準コードで再現した。revision 3 で修正 4 件と提案 2 件を反映した。 [第 1 巡レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#pullrequestreview-6581257989)

| 指摘 | 採否と反映先 |
|---|---|
| サインアウト等の WPF 終了で Close の取消しが無視される | 採用。STA 上の同期準備を先に終え、`OnClosed` が共通の後始末を同期的に待てるようにする。AC6 は実際の `Application.Shutdown()` を手動・自動待受の各起動で通す。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5114812001) |
| 3 秒を待たずに解放すると誤った保存順でも AC5 が通る | 採用。時計と観測点を注入し、待機の打ち切りを観測した後にだけ、受理済み配送を解放する。配送中の保存購読と書き出しまで確認する。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5114812002) |
| GUI の送信停止で Close と保存まで待たされる | 採用。GUI の送信を同じ締切で閉じ、停止は状態ロックや送信枠を待つ前に取消しをかける。I/O の上限後も受理済み配送を守り、遅い I/O の最終解放は transport が所有する。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5114812005) |
| 既知の testhost 終了ハングの判定条件が不足 | 採用。DS-R3 の全件完了後に限る例外を引き継ぎ、共有 fixture の STA 終了確認と子ケースの自然終了を加えた。環境側の原因を特定・除去できた場合に限る再取得を明記した。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5114812008) |
| App.Tests 全件を 1 回で実行し、共有 fixture の listener を並列化しない | 採用。CLI/Hello の実 listener と既存の表示の回帰、共有 App の同居を同じ testhost で検査する。強制終了の 2 ケースには App の終端が必要なので、既存 App.Tests 内の子プロセスに限って分ける。 [提案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5114812009) |
| 同一試行で終端後に届く `Connected` が状態を巻き戻す | 採用。AC3 と §4 に終端後の適用拒否を明記し、接続直後の切断から手動待受を再開できることを観測する。 [提案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5114812013) |

目的・利用者とスライスの問いは同一のため、目的・A0 代替構成の再レビューは不要。終了の所有境界と検査経路を変えたため、A2 のアーキテクチャ担当が revision 3 の固定 copy（SHA-256 `3eb7cb535a6fa233f9b9ff8b32e57339ad29d7224602211cf1165028c356985f`）の該当差分を再確認した。指摘を採用し、GUI・CLI・Hello の呼出元が取消しで終われること、transport が socket task を別に所有すること、後着完了が Store・UI に反映されないことを §3・§4・AC4・AC6 に追記した。その後の第 2 巡で、修正した箇所の解消を確認した（§5.3）。

### 5.3 外部計画レビュー第 2 巡と凍結前の照合

対象は revision 3 の `1d5f1e2348a3988bb922cb1c2c34f242b2a77e5d`。第 1 巡の全 6 件の解消と、新規阻害なしを確認した。外部計画レビューは完了。修正は検査の起動・結果の読み方、および既存の終了境界に沿う CLI の観測点の明確化。 [第 2 巡レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#pullrequestreview-6581338896)

| 指摘 | 採否と反映先 |
|---|---|
| 子の Dispatcher の起動方法 | 採用。WPF 8.0.11 では `Application.Run()` の経路が Dispatcher の所有を設定する。子はこれを使い `Shutdown()` から実終端まで通す。 [提案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5114883606) · [WPF 8.0.11 の実装](https://github.com/dotnet/wpf/blob/v8.0.11/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Application.cs#L2214) |
| 子のテストホストと結果の保管 | 採用。子にも終了ハングの例外を全件完了後に限定して適用する。ビルド済み DLL を指定し、子の出力を CI 集計対象の外へ置く。親の監視が子の Blame より先に発火しないよう上限を決めた。 [提案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5114883610) |
| Close 後の CLI 送信失敗の扱い | 採用。送信失敗の捕捉後、Store への適用直前に止め、締切後に解放する。CLI が収束し、対象の失敗が Store・UI に反映されないことを確認する。 [提案](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5114883613) |

目的、不変条件、依存と所有境界は同じ。子について、第 1 巡で確定した既知の testhost 終了ハングの扱いを同じ条件で明記した。既存の A2 の観点を変える設計変更はなく、外部レビュー第 3 巡と A2 の再実施は要らないと判断した。凍結前に revision 3 の base `8408aa08` から `124b8d67` を取り込んだ。差分は Scene 定義の読み取り分離とそのテスト・文書（PR #424）。DebugStudio、プロトコル、Windows CI、証拠の保存経路、レビュー手順に差分はない。Windows の基準入力とローカル証拠経路は §5 の実績を照合した。今回の Windows 実行と evidence の取得を済ませた扱いにはしない。

### 5.4 凍結後に届いたレビューと revision 5 の採否

対象は revision 4 の `9a63ffe585e2b2a3a5499d8b1905d8de3b2a85cb`。以下の 5 件を採用する。基準コードの読み取りと既存の Windows 経路との照合を行った。今回の Windows 実行は未実施。

| 指摘 | 採否と反映先 |
|---|---|
| 子の監視が早すぎて AC6 の結果を失う | §5 で親の監視を 100 秒に変更し、子が AC の期限違反を原本に残す。Close の 30 秒、子の Blame 45 秒と親の Blame 120 秒を使う。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5115051267) |
| 試行の取消しが CLI のタイムアウトになる | `DebugStudioCliControlService.DispatchCommandAsync` と `CliReadService.ReadAsync` の取消し経路を照合した。§3・§4 と AC7 で、試行の失効を既存の切断応答に写し、実際の期限切れを別に観測する。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5115051299) |
| 自動再待受で旧試行末尾の Session 履歴が消える | `AutoListenService` は正常切断後に直ちに再待受し、基準版の Session は listener 状態とログ等を同じ 200 件の履歴に残す。I2・AC3 と §4 で、現在表示と受付済み activity の寿命を明示し、受付順と既存上限を保つ。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5115051343) |
| Stop で Inspector が Pending のまま残る | 基準版の `SessionResetPolicy.MarkDisconnected` は Command と Capability のみを終端にする。§3・§4 と AC3 で、同じ試行の終端が Pending の Inspector も切断として扱う。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5115051390) |
| 日本語環境の VSTest ログが既知ハングの判定文に一致しない | §5 で DS-R3 と同じ英語ログを親・子で取得し、証拠に設定を残す。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426#discussion_r5115058537) |

目的・利用者と A0 の対象は同一。今回変えるのは状態と履歴の境界、試行の終端責務、および Windows の観測。独立の A2 アーキテクチャ差分確認（別コンテキストの Codex、同一モデル系列）は、固定 base と revision 5 案（差分 SHA-256 `1473983c4b1550bb56b78269386e29e578ba7a6bec7f57cafcd9edd66ea48d42`）を照合し、責務・所有配置に阻害指摘なしとした。Inspector の既受理配送と終端の順序、STA 上の履歴合成、CLI が送信と応答で同じ試行を使うこと、子が VSTest の出力転送に依存せず観測を原本に残すことを追記した。

## 6. 実装と動作確認

- 実装担当は Cloud Linux の Codex（OpenAI GPT-6）。6 枠の表示購読は Dispatcher への非同期投入に変更し、現在表示の世代と Session の受付済み activity を分けた。試行単位の受理・取消し・送信直列化を入れ、Close が受理を締めてから配送と writer の完了を待つ。手動、自動待受、`Application.Shutdown()` のための共通終了を組み立てた。CLI の試行失効と要求期限を区別し、Stop で Inspector の保留を終端へ移す。
- App.Tests に 65 ケース（Cloud の実装で 38、差し戻し 2 巡目で 8、3 巡目で 5、4 巡目で 5、5 巡目で 6、6 巡目で 3）、Cli.Tests に 2 ケース（4 巡目）を追加した。既存の表示テストは Dispatcher の表示を待ってから照合する。CI の異常終了時の件数下限は既存 631 件に 67 件を足した 698 件（App.Tests 331 件と、他の 5 プロジェクト 367 件）。

| Cloud の検査 | 結果 |
|---|---|
| `git diff --check`、`pwsh tools/contract-audit.ps1 -BaseRef 124b8d6712c26a64a0cfa8759ffa5a1bf6831e09` | 差分の空白違反なし。契約エラー 0、警告 0。プロジェクト参照・Unity・wire 定義・生成物・ドック定義／テンプレートの差分なし |
| `pwsh tools/docs-audit.ps1` | エラー 0、既存警告 8 |
| `./tools/protocol-codegen/generate.sh --check` | 生成 56 ファイルが YAML と一致 |
| `dotnet restore tools/DebugStudio/DebugStudio.sln -p:EnableWindowsTargeting=true` と `dotnet build tools/DebugStudio/DebugStudio.sln -c Release --no-restore -p:EnableWindowsTargeting=true -m:1 --disable-build-servers` | .NET SDK 8.0.428 で復元・クロスビルド成功。App.Tests DLL も生成 |
| `dotnet test tools/DebugStudio/DebugStudio.Linux.slnf -c Release --no-build --no-restore -m:1` | 363 成功 / 2 失敗 / 365 件。Export の `ElasticArtifactLayoutTests.Filebeat用artifactの既定パスを安定生成する` と `ElasticFilebeatConfigWriterTests.SampleConfigはL0永続化のflatNDJSONを監視する` は Windows のパス区切りを期待して失敗。基準 SHA の同じテストを同じ Linux SDK で再実行し、同じ期待値・同じ assert で再現した |
| 一時の net8.0 ホストによる App の WPF 非依存ケースと追加の停止・保存プローブ | 製品バイナリで 49 成功 / 0 失敗。CLI の Stop・再接続・期限切れ、受理締切、loopback、保存を含む。受理済み配送を保留して 3 秒の停止待ちを注入時間で打ち切り、配送解放後に両 NDJSON が書き出されることを確認した |
| `pwsh tools/workflow-task.ps1 start -Task ds-r4-notifications-shutdown` | Cloud は `store-root-unavailable`。§5 の Windows 担当が対応済み環境で開始する |

- 動作確認と T1 の条件は §5 の Windows x64 / .NET 8 / Windows Desktop Runtime 8 で、App.Tests の起点 filter に今回変更した VM・transport・CLI・保存・Shell のケースを足す。子プロセスの出力は `DEBUGSTUDIO_R4_EVIDENCE` で `TestResults` 外の空の専用ディレクトリに置ける。通常起動は待受開始から Close まで、`--listen` は起動から Close までを確認して記録する。
- `7df2795c` の App.Tests を Windows で実行すると、結合テストの失敗と testhost の異常終了が出た。原因はいずれもテスト側で、終了・通知の製品処理は変えていない。

| Windows で出た失敗 | 原因 | 変更 |
|---|---|---|
| `NotificationIsolationTests` の 30 秒の時間切れと testhost の異常終了 | 書き込み中のファイルは handle を閉じるまで NTFS の変更通知が届かない（単独の確認で、flush 3 回の間は通知なし、close の直後に `Changed`）。監視の callback が破棄後の `SemaphoreSlim` を呼ぶ競合もあった | `FileSystemWatcher` をやめ、writer が 1 件を flush した合図を待ってから実ファイルを読む。合図は `RollingLogFileWriter`・`RollingTelemetryFileWriter` の internal な `Flushed` で、`AppCompositionRoot.Inputs` から設定する。製品の起動では未設定。両 writer は §3 の責務マップに無いファイル |
| `DisplayFailureDoesNotStopOtherSubscribersOrPersistence` の再試行回数の不足 | 表示の集約で、再接続後の件数が 1 から 1 のままになり変更通知が出ない場合がある。Session の case も同じ性質を持つ | 例外の後、値が必ず変わる更新（同じ試行の 2 件目の Telemetry、切断の表示）を 1 つずつ起こし、同じ表示への次の更新を再接続の前に待つ |
| `ManualCloseCompletesWithCliInFlight` 4 件、`LayoutSaveFailureDoesNotSkipCleanup` | テストが STA の外から `Window.DataContext` を読んだ | ViewModel を STA で取得し、表示状態は STA 上で照合する |
| `ManualCloseStopsWithGuiSendInFlight` の取消しに応じる 2 件 | 送信の模擬が `WaitAsync(token)` で取消し callback の中から再開し、観測用の登録を呼ばれる前に解除した（単独の確認で再現） | 取消しの観測を受けてから送信を終える |

- 動作確認（2027-01-01、Windows x64、B に関与していない進行役が製品の exe を起動）。未実施: なし。期待との差: なし。

| 対象 head | 操作 | 観測 |
|---|---|---|
| `900ef9011cfcab562578813f0172034d5567e6b6` | 通常起動 → `Start Listening` → ウィンドウを閉じる | 閉じる前に待受と CLI の受付が開き、0.11 秒で終了。終了コード 0、両ポートは解放、レイアウトを保存。製品の診断出力にエラーなし |
| 同上 | `--listen` で起動 → ウィンドウを閉じる | 起動直後に待受と CLI の受付が開き、0.26 秒で終了。終了コード 0、両ポートは解放、レイアウトを保存。製品の診断出力にエラーなし |
| `382d47b6e0fe26151de177a3ecdaa1828f3e2323` | 通常起動 → `Start Listening` → ウィンドウを閉じる | 同じ観測。0.13 秒で終了、終了コード 0、両ポートは解放、レイアウトを保存。製品の診断出力にエラーなし |
| 同上 | `--listen` で起動 → ウィンドウを閉じる | 同じ観測。0.36 秒で終了、終了コード 0、両ポートは解放、レイアウトを保存。製品の診断出力にエラーなし |
| `4b0b60e2d178ee1c1b5a52dff9149c98e34056d9` | 通常起動 → `Start Listening` → ウィンドウを閉じる | 同じ観測。0.11 秒で終了、終了コード 0、両ポートは解放、レイアウトを保存。製品の診断出力にエラーなし |
| 同上 | `--listen` で起動 → ウィンドウを閉じる | 同じ観測。0.35 秒で終了、終了コード 0、両ポートは解放、レイアウトを保存。製品の診断出力にエラーなし |
| `16a3c6906a8d4c8637f71c4aee33cab6d0068891` | 通常起動 → `Start Listening` → ウィンドウを閉じる | 同じ観測。0.12 秒で終了、終了コード 0、両ポートは解放、レイアウトを保存。製品の診断出力にエラーなし |
| 同上 | `--listen` で起動 → ウィンドウを閉じる | 同じ観測。0.28 秒で終了、終了コード 0、両ポートは解放、レイアウトを保存。製品の診断出力にエラーなし |

- `7df2795c` でも同じ 2 操作は同じ観測だった。上の T1 の失敗で B へ戻した（差し戻し 1 巡目）。
- 差し戻し 1 巡目の変更後の Windows の実行（Release、SDK 10.0.401）: App.Tests 全件を 1 つの testhost で 6 回、各 304 件成功・終了コード 0。うち 2 回は他の 4 つのテストプロセスと同時。`DebugStudio.sln` は 6 プロジェクト 669 件成功。contract-audit はエラー 0・警告 0、docs-audit はエラー 0・既存警告 8、`git diff --check` は違反なし。
- 差し戻し 2 巡目の製品の変更。

| `900ef901` の挙動 | 変更 |
|---|---|
| 切断後に Hierarchy で別のノードを選んでも、Inspector が前のノードの詳細を表示し続けた。基準版は選んだ対象を Unsupported と表示する | 試行が終わり、次の試行が始まる前で、Close の締切前なら、選んだ対象を Unsupported と表示する。Pending の作成と送信はしない |
| 一度接続を試した後は、不正な待受 URI の入力エラーが表示されなかった | 手動・自動待受とも、試行の前の入力エラーを表示する。activity の見出しも基準版の `[local] invalid listen URI` に戻した。表示までに次の試行が始まっていれば入力エラーで上書きしない |
| 表示更新を Dispatcher の `DataBind` で投入し、ログの連続受信中に入力が待たされた | 入力と描画より低い `Background` で投入する。投入時に待っていた分は 1 回でまとめて描画し、描画中に届いた分は次の回に回す |

- 入力の待ち時間は、ウィンドウに LogViewer を表示して 4 秒間ログを流し、Dispatcher の `Input` に投入した処理が始まるまでの最大値（ms）で測った。同じ PC で他のテストを動かさずに各 3 回。

| 条件 | 基準版 `124b8d67` | `900ef901` の製品コード | 変更後 |
|---|---|---|---|
| 保持 200 行から毎秒 20 件 | 966 / 1048 / 383 | 3097 / 1301 / 1052 | 144 / 143 / 88 |
| 保持 300 行から毎秒 200 件、6 枠のウィンドウ | 830 / 830 / 773 | 3266 / 3381 / 1999 | 95 / 75 / 104 |

- 1 つ目の条件は自動スクロール有効（既定）、2 つ目は無効で測った。2 つ目の条件では、変更後に、送った 800 件のうち 795〜797 件が送信終了の時点で LogViewer の受信数に反映され、表示は受信中も進んだ。
- 追加・強化した試験の観測。Close 後の遅い完了が Store と UI を変えず、transport の解放が 1 回であること。Stop 後に再接続して別ノードを選んだ後の、旧送信の遅い完了。control の停止と試行の失効の区別、再接続が成立した後に帰結を決める CLI 要求。締切後の Telemetry の拒否。受理済み配送が終わるまで Stop が終端・reset・次の試行へ進まないこと。上の製品の変更 3 点。対応する誤った実装 14 通りをコピーで動かし、それぞれ該当の試験が失敗した。
- 差し戻し 2 巡目の変更後の Windows の実行（Release、SDK 10.0.401）: App.Tests 全件を 1 つの testhost で 4 回、各 312 件成功・終了コード 0。うち 1 回は他の 4 つのテストプロセスと同時。`DebugStudio.sln` は 6 プロジェクト 677 件成功。contract-audit はエラー 0・警告 0、docs-audit はエラー 0・既存警告 8、`git diff --check` は違反なし。
- 差し戻し 3 巡目の製品の変更。表示更新を非同期にした影響を、6 枠を前面に出した実際のウィンドウで基準版と比べて点検し、退行した 5 経路を直した。

| 差し戻し前の表示 | 変更 |
|---|---|
| Hierarchy を表示してノードを選ぶと、一覧を空にした時に ListView が書き戻す null を利用者の選択として store へ伝え、作り直しが続いた。store の選択も消えた | 作り直しの間は書き戻しを store へ伝えない。同期の描画へは戻していない（基準版では 2 つ目を選ぶと一覧が重複した） |
| 自動スクロールが有効だと、ログ 1 件ごとに保持行数と同じ数の scroll を表示更新と同じ優先度で積み、他の枠の表示が後ろで待った | 待ちの scroll を 1 つにまとめ、対象は実行時に選ぶ |
| 描画が遅れている間に再接続し、同じ ID のノードが届くと、画面だけが前の試行の選択を引き継いだ | 復元する選択は store だけから取る |
| ログの行を選んで追従を止めている時、作り直しの途中で再接続すると選択が最新行へ移った | 打ち切られた作り直しの選択を、次の作り直しで復元する |
| 状態の描画中に届いた更新を描画の後で積み直したので、後から出た失敗の文を古い状態が上書きした | 届いた時点で積む。1 回に描く件数の上限は変えない |

- 切断してから Session の表示に出るまでの時間（ms）。自動スクロール有効、他のテストを動かさずに各 3 回。1 つ目の条件の変更前は 1 回。

| 条件 | 基準版 `124b8d67` | `382d47b6` | 変更後 |
|---|---|---|---|
| 保持 300 行、毎秒 1 件 | 16 / 15 / 16 | 2215 | 31 / 33 / 32 |
| 保持 1000 行、毎秒 20 件 | 233 / 142 / 111 | 13970（1 回） | 145 / 137 / 116 |

- 入力の待ちの最大値は、保持 300 行・毎秒 200 件・自動スクロール有効で、基準版 879 / 950 / 849 ms、変更後 87 / 77 / 78 ms。送信終了時の反映は 800 件中、基準版 533〜590 件、変更後 792〜796 件。
- 追加した 5 ケースは、上の 5 経路を製品の View を前面に出した状態（1 件は購読の単体）で照合する。修正を外す・変える 8 通りをコピーで動かし、それぞれ該当の試験が失敗した。
- 差し戻し 3 巡目の変更後の Windows の実行（Release、SDK 10.0.401）: App.Tests 全件を 1 つの testhost で 4 回、各 317 件成功・終了コード 0。うち 1 回は他の build・テストと同時。`DebugStudio.sln` は 6 プロジェクト 682 件成功。contract-audit はエラー 0・警告 0、docs-audit はエラー 0・既存警告 8、`git diff --check` は違反なし。
- 差し戻し 4 巡目は試験だけを変えた（製品の差分なし）。§2 の条件を要素に分け、要素ごとに直接見る assert を対応させ、無かった観測を足した。
  - AC1: 表示の停止中に新しい接続の固有の 5 属性が保存済みの記録へ反映される。AC2: 例外の後の Log の保存とほかの枠の表示。
  - AC3: 保持した Log と Commands の 2 件の並び、同じ試行の終端の後に届く `Connected` と Hello の完了（次の試行を始める前）、activity 全行の順序。
  - AC4: 上限後の socket の中断と、保留の解除より前の保存・接続の終了。
  - AC5・AC6: 手動と自動待受で同じ本体を使い、受理・拒否した ID の記録、締切後に送った 1 件、保存購読の解除と writer の完了の順、CLI と受信ループの実終端を照合する。自動待受の drain は 1 ケースから 4 ケースに増やした。強制 Close の子も受理点で ID を残し、NDJSON と照合する。
  - AC6: レイアウト保存の失敗の後、6 枠の ViewModel の表示が変わらず、CLI・Unity の接続と待受が終わる。writer の失敗が既存の診断出力に残る。
  - AC7: command の切断失敗の終了コード 1 と期限切れの 2（`DebugStudio.Cli.Tests`）。引数 `--listen` の読み取りは試験に無く、上の製品の動作確認で見ている。
- 誤った実装 21 通りをコピーで動かし、それぞれ該当の試験が失敗した。うち 2 通り（配送を待たずに保存購読を外す、writer を待たずに閉じる）は最初の版で検出が足りず、観測点を直して 5 回とも対象の 4 ケースが失敗する事を確かめた。
- 差し戻し 4 巡目の変更後の Windows の実行（Release、SDK 10.0.401）: App.Tests 全件を 1 つの testhost で 3 回、各 322 件成功・終了コード 0。うち 1 回は他のテストと同時。`DebugStudio.sln` は 6 プロジェクト 689 件成功。contract-audit はエラー 0・警告 0、docs-audit はエラー 0、`git diff --check` は違反なし。
- 差し戻し 5 巡目も試験だけを変えた（製品の差分なし。製品は `4b0b60e2` から同一なので、動作確認は `16a3c690` の結果を使う）。
  - 手動・自動待受の Close、レイアウト保存の失敗、writer の失敗、強制 Close で、Session と所有する HttpClient の解放を 1 つずつ止め、その間はウィンドウが閉じない事と、閉じた時に未解放の購読・transport・HttpClient・timer・通信のループが無い事を見る。解放の途中の失敗で残りの解放を飛ばさない事も見る。
  - 強制 Close の子は、停止の期限を過ぎて通信が終わった後に、保存を待っている事を見る。GUI 送信の case は、期限の前に socket を中断していない事も見る。
  - CLI の待受の解放は、Close の完了後に調べる（閉じる途中で調べると、正しい製品でも失敗しうる競合があった）。
- 最終版の試験に対し、誤った実装の代表 12 通り（最終解放を消す・待たない、Session の解放を待たない、配送待ち、締切、受理の拒否、writer の完了、レイアウト保存、通信の終了、期限前の中断、Close の合流、`OnClosed` の待ち）をコピーで動かし、すべて該当の試験が失敗した。途中の版で広く流した変異のうち残った物は、二重の防御の片側、停止の内訳、部品どうしの購読で、§2 が名指しする観測に当たらないと判断して試験を足していない。ただしこの判断は、待受の開始直前の締切確認を消す 1 通りについては誤りだった（§8 の 5 巡目）。
- 差し戻し 5 巡目の変更後の Windows の実行（Release、SDK 10.0.401）: App.Tests 全件を 1 つの testhost で 3 回、各 328 件成功・終了コード 0。変更したクラスを 4 プロセス同時に 2 回、全件成功。`DebugStudio.sln` は 6 プロジェクト 695 件成功。contract-audit はエラー 0・警告 0、docs-audit はエラー 0、`git diff --check` は違反なし。
- 差し戻し 6 巡目も試験だけを変えた（製品の差分なし。動作確認は引き続き `16a3c690` の結果を使う）。待受の開始直前で Close の締切を通してから試行を続けさせ、締切後に待受も Hello も始まらない事を、手動・自動待受の初回・再待受で見る。製品の待受開始直前の確認を消すと 3 case とも失敗する（3 回中 3 回）。受信の開始直前の確認は、消しても受信のループが最初の読取りの前に取消しを見て終わり、Hello と接続の通知は別の段が拒否するので、外から見える結果は変わらない（手動・自動待受で各 3 回確認）。試験は足していない。
- 差し戻し 6 巡目の変更後の Windows の実行: App.Tests 全件を 1 回、331 件成功・終了コード 0。変更したクラスを単独で 1 回、4 プロセス同時に 2 回、全件成功。contract-audit はエラー 0・警告 0、docs-audit はエラー 0、`git diff --check` は違反なし。製品と他のプロジェクトは 5 巡目から変わらないので、誤った実装の代表 12 通りと `DebugStudio.sln` の他の 5 プロジェクトは 5 巡目の結果を使う。
- WPF の STA 描画、実際の `Application.Shutdown()`、Windows testhost の終了観測、Unity Editor のコンパイルは Cloud では未実施。Windows の App.Tests は前 3 点を含めて実行した。判定用 Evidence は未生成。

## 7. 判定

- 判定 C: 未完了（`4b0b60e2d178ee1c1b5a52dff9149c98e34056d9` は判定保留）。App.Tests 全件 1 回は 317 件成功・終了コード 0 で、製品の欠陥は見つからなかった。§2 が求める観測のうち、AC1 の属性値、AC3 の Commands の並び、AC5 の CLI の終端、AC6 の自動待受の受理・拒否の記録と終端、レイアウト保存の失敗時の全 ViewModel の解放を直接見る assert が無かった。code の読みで補わず、必須証拠の欠落として B へ戻した（差し戻し 4 巡目）。最新の head で取り直す。
- 全回帰ゲート: 流さない

## 8. 独立レビュー、証拠の監査と引渡し

- 実装の独立レビュー: 完了（head `73aca4ca2306868d56cbf900cffc20d1289124b6`）。発見 C も同じ head で完了。どちらも未解決の阻害の指摘なし。

| 巡（対象 head） | 阻害の指摘 | 扱い |
|---|---|---|
| 1 巡目（`900ef901`） | 切断後に選んだノードの Inspector 表示（両者）、接続を試した後の不正 URI のエラー表示（両者）、AC3・AC4・AC7 の必須観測の欠落（両者）、AC5 の締切後 Telemetry の観測の欠落（発見 C） | 全件採用。`382d47b6` で修正し、両者が解消を確認 |
| 2 巡目（`382d47b6`） | 表示中の Hierarchy の選択で作り直しが続く（発見 C）、自動スクロールが他の枠の表示を待たせる（独立レビュー） | 全件採用。`4b0b60e2` で修正し、両者が解消を確認 |
| 3 巡目（`4b0b60e2`） | なし | 判定 C へ |
| 4 巡目（`16a3c690`、試験だけの差分） | AC6 の「後始末の完了後に `OnClosed` と Dispatcher が終了する」「全 VM の解放」のうち、`AppShutdown` の最後の段（`MainWindowViewModel` の最終解放。session の購読、transport、HttpClient）を見る assert が無い。この段を消した製品でも App.Tests 322 件が全件成功した（発見 C）。独立レビューは阻害なし | 指摘は妥当。製品は正しく待っており、試験の観測だけの欠落。差し戻しの上限に達したので owner に返し、2027-01-01 に owner が試験だけを直す 5 巡目を認めた（「良いです」）。`624c781c` で修正 |
| 5 巡目（`624c781c`、試験だけの差分） | AC6「終了中に新規待受を開始せず」を見る試験が、製品の締切確認まで届いていない。`before-listen` と `restart` の case は、観測用の待ちが試行の取消しで先に抜けるので、`DebugStudioServerSessionTransport` の待受開始直前の確認を消した製品でも App.Tests 328 件が全件成功した。完了済みの待ちを返す probe では、消した製品だけが締切後に待受を開始した（手動・`--listen` とも 3 回中 3 回）（発見 C）。独立レビューは阻害なし | 指摘は妥当。現在の製品は probe に通り、試験の観測だけの欠落。受信の開始直前を見る `before-receive` も同じ形なので、一緒に確かめる事にし、2027-01-02 に owner が 6 巡目を認めた（「直す、で良いです」）。`73aca4ca` で修正 |
| 6 巡目（`73aca4ca`、試験だけの差分） | なし。発見 C は、製品に挟む観測用の口 12 個のうち、取消しで先に抜けて確認に届かない試験が AC の観測を欠く物は残っていない事も確かめた | 判定 C へ |

- 差し戻しは計 6 巡（Windows の T1 の失敗 1、レビュー 2、判定 C の観測の欠落 1、owner が認めた追加の 2）。
- 決定: §1 の「操作・応答を維持する」は、切断後・連続受信中・タブを前面にした時の 6 枠の表示と入力の待ちを含むと読み、基準版からの退行を阻害とした。AC7 の「Close で先に終了した control 接続」は、試行が生きている間に control 接続・control service が先に終わった場合を指す。製品の Close では試行の失効が先なので、inspect は `disconnected` を返す。どちらも凍結した合否を変えない。
- 独立性: 元の実装は OpenAI GPT-6。差し戻しの B、発見 C、独立レビューは Claude Opus 5.6 の互いに会話を共有しない別の担当。独立レビューには blind 入力と本人の前巡の指摘への決定だけを渡した。発見 C・独立レビュー・差し戻しの B は同じモデルなので、共通の盲点がありうる。
- 4 巡目で届いた、阻害ではない試験の改善: CLI の待受の解放を Close の完了前に調べる 1 か所は、製品の正しい途中状態で失敗しうる（通常の実行 96 回では 0 回）。強制 Close の子は、停止の打ち切りを過ぎてから「保存を待っている」事を見るとより強い。上限後の socket 中断は、時計を進める前に未中断である事も見るとよい。5 巡目で 3 件とも直した。
- 5 巡目で届いた、阻害ではない入力: `decode-inspect` の case は締切の確認を外した製品をほとんど区別しない。GUI 送信中の取消しの試験は、停止が終わらない製品では失敗でなく停止になりうる。誤った実装の 1 つを 4 process 同時に流した時に `CliControlPlaneRoundtripTests` の途中で約 6 分進まない事が 1 回あり、原因は不明（その後、現在の head で同じクラスを 18 回、全件を 13 回実行して再現せず。今回の差分の外）。
- 6 巡目で届いた、阻害ではない入力: 待受の開始直前の確認は、連結した token の取消しと、締切の照合（`Allows`）の 2 行から成る。取消しは lock の外で後から伝わるので、2 行目は冗長ではない（伝わりを遅らせると、2 行目を消した製品だけが待受を始める）。今の試験は 2 行目だけを消した製品を区別しない。製品には 2 行とも在る。
- 後続スライスの入力（今回は変えない）: LogViewer の全行再構築、Hierarchy の選択ごとの一覧の作り直し（矢印キーで先頭へ戻る。基準版から）、表示の callback から入れ子の Dispatcher を回す場合の描画順、未接続時の CLI command の失敗の文言、`MainWindow` の公開 constructor の未使用の引数 `asynchronousShutdown`、Export・Elastic の完了表示に残る `Dispatcher.Invoke`、強制 Close が受理済みの配送を期限なしで待つこと。
- 証拠の監査: **PASS**（head `73aca4ca2306868d56cbf900cffc20d1289124b6`、実装・レビュー・判定に関与していない担当。Claude Opus 5.6）。判定と同じ bundle を取得し、列挙と TRX の一致、受理した ID と NDJSON の突き合わせを原本からやり直した。製品の不具合なし、例外の外の必須証拠の欠落なし。後続の入力 3 件: 動作確認の診断出力 2 行の中身が bundle に無い、締切後に送った 1 件は読んで拒否した記録ではなく受理されなかった事だけを見ている（読んだ後の拒否は別の 4 ケースが見る）、監査の入力に前の巡の所見に触れる 1 文が残っていた。
- 判定 C と証拠の監査の突き合わせ: 食い違いなし。
- 保存・引渡し: 判定の原本、レビューの入力、所見と判定・監査の全文、この HANDOFF の削除前の版を、ローカル固定（未昇格）で保存した。保持は task の終了から 30 日。Evidence の日次清掃は `passed`。
