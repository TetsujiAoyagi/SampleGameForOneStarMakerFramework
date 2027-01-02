# DS-R4 第2段階 — 表示枠の一覧登録と保存配置の復元

## 0. メタデータ

- type: slice
- status: 判定 C 2回目は GO、証拠の監査は PASS。Phase D。Phase A は revision 4 凍結済み
- branch: `codex/ds-r4-2`
- implementation base commit: `45a62876dfd1a331e9ad8769354d178cf77616c7`（develop、PR #426 の merge）
- implementation head commit: `07793d43ee5c3f93e4ddbf48f8ca7321bcc5705f`
- A3 凍結記録: 2027-01-01（UTC）、依頼者（owner）が第3巡のコメント対応後の凍結を指示（「そしたら凍結しよ」）。対象は revision 4。第3巡の非阻害1件を反映し、§5 の Windows 基準版疎通が通過した版を凍結した。Phase B は依頼者の指定で Cloud Linux。
- risk: high（起動中の所有権、復元、STA と非同期終了の接点を変更）
- owner: 依頼者
- created: 2027-01-01（UTC）
- expires: 2027-03-31 または置換 revision
- harvest to: [DebugStudio の現況案内](../../tools/DebugStudio/README.md) と [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §3・§4・§6
- Phase A の固定入力: この tracked HANDOFF を含む凍結コミットと上記の implementation base。凍結コミットの SHA は PR #430 の状態ブロックから取得する。追加の Git 外入力なし。Windows 基準版の疎通記録は §5。
- Phase B result: この tracked HANDOFF の §6 と固定した実装差分。判定 evidence と C' blind bundle は未生成。対応済み Windows の各担当が §5 の採取・保管・引渡しを行う。
- Workflow task `ds-r4-2`: 対応済み Windows の既存 store で進行役が開始済み。
- 引継ぎ票: 次は進行役の Phase D。恒久の知見を移してこの HANDOFF を削除し、最終 head の CI を確かめて owner のマージ判断を得る。

## 1. 目的と入力

- 目的: 既存の DebugStudio のウィンドウ配置を使い続けながら、同じドック種別と共有サービスで足りる表示枠を App の一箇所の登録で追加し、保存済みの配置の復元と終了まで通せるようにする。
- 利用者: 既存の配置で DebugStudio を使う利用者と、表示枠を追加する DebugStudio 開発者。
- 入力: [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §2〜6。R3 は [PR #420](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/420)、R4 第1段階は [PR #426](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426) で完了。
- 現況: `AppCompositionRoot` が6 VM を組み、`MainWindowViewModel` と `ShellLayoutViewModel` に6枠の引数が並ぶ。定義、App のテンプレート辞書、表示の解放にも列挙がある。 `ShellLayoutSerializerService` の ID 集合完全一致では新規枠を足したとき旧配置を失う。 `MainWindow.BeginShutdown` と `AppShutdown` が受付締切、保存、表示停止、配送の終端、writer、共有資源を閉じる。既存の接続バーは Session VM、枠数は inventory を参照する。
- 対象外: Shell の assembly 移設と依存検査は R4 第3段階・R7。製品の7枠目、Viewer の移設、ログの差分更新は R5 以降。Commands の期限駆動の所有者変更は R6。通信・CLI・NDJSON・Unity・保存形式の変更、ユーザー向け追加設定、動的プラグイン探索は範囲外。

| UC | 利用者の入力と時点 | App の判断 |
|---|---|---|
| 開発者が表示枠を追加 | 開発時に安定 ID と表示名、既存グループ・種別・順序、VM factory、機能のテンプレート辞書を App に1件登録する。ID は保存との再対応、他は既定表示と共有資源への結線に使う。 | ID 照合、辞書結合、画面の生成と解放、復元先の決定を登録から行う。 |
| 起動・復元・配置保存 | 利用者は通常どおり起動、必要ならドック操作、終了。旧配置を使うための操作は不要。 | 既存の XML を読み、足りない追加枠だけ補う。既存と同じ保存先へ通常の終了時に保存する。 |
| 接続・切断と終了 | 手動待受の URI と開始・停止、または既存の `--listen`、通常の Close。 | 登録済み Session VM と同じ接続状態・コマンド、登録数、受付締切と保存の進行を使う。 |

## 2. 意思決定と受け入れ境界

問いは「現行6枠と追加枠を、App の同じ登録・復元・解放経路で扱えるか」。

### 不変条件

| ID | 守る主張 | 既存経路と調査範囲 |
|---|---|---|
| I1 | 有効な旧6枠の保存配置と live VM の対応を失わない。破損や互換性のない入力から部分配置を表示しない。 | `ShellLayoutCoordinator` の読み込み・既定復帰、serializer の ID 判定と callback、`MainWindow` の構築と保存。確認範囲は App の復元接続まで。AvalonDock の補完時の選択・浮動・非表示は Windows で実測する。 |
| I2 | 一枠につき VM と所有権は一つ。ロールバック、復元の失敗、連続 Close で構成が取得した購読・資源・待受を漏らさない。登録が結ぶ表示通知・reset と、枠の付け替えに伴う View の保留処理は失効後に表示を更新しない。 | `App.OnStartup` の `Show`、`AppCompositionRoot`、表示 reset の購読、Session VM の transport 委譲、`MainWindow` の Close、`AppShutdown`、`UiNotificationSubscription`、`LogViewerView` の DataContext/scroll。 |
| I3 | 接続と終了で利用者が得る状態、受理済み記録、CLI の応答を失わない。 | Session の bar と panel、`DisplayResetting`、`SessionService`・writer の終了順、通常・自動待受・WPF の `Application.Shutdown()`。Windows の既存試験を比較点とする。 |

### 成立条件

- S1: 現在の6枠とテスト用の追加枠を同じ登録経路で構成でき、追加の1件からテンプレート・配置・解放が揃う。
- S2: 旧6枠をそのまま復元し、追加登録がある場合は既存配置を維持しつつ追加枠だけを補い、保存後に同じ7枠を再起動できる。

### 受け入れ条件

| ID | 対応 | 合否を分ける観測 |
|---|---|---|
| AC1 登録と画面 | S1・I2 | 製品の6枠の ID・順序・定義・実テンプレートと既定配置を基準版と照合する。7枠目は test の一登録を同じ構築入口に追記し、実際の docked・floating 表示と終了を通す。別 Window の登録や共有 Style に干渉しない。同じ辞書とキーを再利用して同じ型の VM を複数表示でき、異なる辞書の競合キーは構成を拒否する。空 ID、重複 ID、旧必須登録不足、種別と placement/group の不整合、`CanClose=true` は最初の factory より前に拒否する。 |
| AC2 読み込みと再接続 | I1・S2 | 固定基準版の実 serializer が保存した非既定6枠を現行6枠で開く。タブ順、pane の親子・位置・寸法、選択・アクティブ、浮動と非表示の状態を旧 ID に紐づけて照合する。各 live VM と `Content` が同一参照で、復元 callback から VM factory を呼ばない。破損、未知 ID、旧必須 ID の欠落、重複、種別違い、復元の途中失敗は全体を既定に戻す。保存までは入力ファイルを触らない。 |
| AC3 補完と再起動 | I1・S2 | 旧6枠→7枠→保存→7枠で、補完枠は毎回ただ1つ。同群の枠を移動した場合、複数 pane に分かれた場合、浮動中にしか候補がない場合、および document/anchorable の両種別を実際の AvalonDock で確認する。Telemetry を中央の document pane に移した旧配置では、Telemetry をその場に復元し、追加の `bottom-stack` anchorable が Commands の pane に入ることを確認する。旧6枠を別 pane に動かす、従来選択を追加枠で奪う、既定全面復帰する結果は失敗。 |
| AC4 起動失敗と局所回復 | I2・I3 | **起動を中止する場合。** factory 途中、辞書読込み、reset 購読後、Window 構築、CLI/自動待受開始後の最初の `Show` の失敗を注入する。取得済み表示・購読・writer・共有資源を各1回回収し、個別解放が失敗しても後続を試みる。開始済みの CLI・自動待受は停止まで観測する。不完全な Window を残さず、既存 XML の bytes を維持する。製品起動を通す子では、回収を保留しても STA が動き、診断ファイルに元の起動例外があり、回収完了後に `Shutdown(1)` で `Application.Run()` が 1 を返す。回収中に外から `Application.Shutdown()` が入るケースでは、同じ回収で受理済みの記録を一度だけ書き出してから `Run` と STA が終わる。**起動中に Close を受けた場合。** `Show` が正常に戻っても起動側が一度だけ回収し、既存 XML を維持して終了する。失敗を伴わない中止の終了値は0。**永続化の初期化だけが失敗する場合。** writer の確保から引渡しまでの間に障害を入れ、該当 writer の回収が1回、既存の失敗通知が記録され、他のサービス・Window・終了が通常経路を通ることを観測する。 |
| AC5 bar・通知・終了 | I2・I3 | 実 Window の接続バーとパネルが同じ Session VM を使用し、URI 入力、開始・停止、状態、Session 識別、capability と 6/7 の枠数が正しい。連続 Close・保存失敗・表示停止後の遅着でも、締切、保存の試行、購読解除、writer と Session の最終解放は各1回。古い View の保留 scroll は失効し、再表示で購読は1組。LogViewer をアンロードした間にログを受信し、`IsAutoScrollEnabled` の状態で再表示すると、次の受信を待たず、選択行が表示対象にあればその行、それ以外は最新行が見える。通常待受と `--listen` の受理済み Log・Telemetry は欠落・重複なし。製品 exe の起動成功後、最後の Window の通常 Close でプロセスが終了値0で自然終了する。R4 第1段階の通知隔離・CLI 競合・強制 Close の対象検査を通す。 |

### 保存配置の判定と不足分の補完

1. 現行 inventory とは独立した旧必須集合を定める。 `session`、`logviewer`、`hierarchy`、`inspector`、`telemetry`、`commands`。ID は Ordinal、未登録・空の content ID、重複、登録と異なる content の dock 種別、必須不足は不適合。XML の pane の ID や `PreviousContainerId` は表示枠 ID に数えない。登録は現行6枠と同じ `CanClose=false` に限り、既存の XML から登録済み追加枠の欠落を判別する。閉じた枠の状態を永続化する機能は、必要になった時点で全体計画の後続で扱う。
2. Serializer で既存の XML を live VM に結び直した後、根の dock tree 内の同じ種別・同じ既定グループの枠を調べる。追加 document の候補は `LayoutDocumentPane`、追加 anchorable の候補は `LayoutAnchorablePane` に限る。ユーザーが `LayoutDocumentPane` に移した anchorable は、その位置で復元する。浮動・非表示・auto-hide 中の枠は候補外。候補枠は登録の `DefaultOrder` 昇順、同順位では Ordinal の ID 昇順で一意に選ぶ。追加枠を補う順も同じ。候補の pane の末尾へ追加し、既存枠の親・相対順・寸法・選択・アクティブを維持する。候補は復元した枠の集合から求め、直前に補った枠で候補の優先順位を変えない。
3. 候補なしの場合は現在の4グループと種別の組に沿う docked pane を使う。既定領域に既存の pane があっても別グループをそこへ混ぜず、新規枠用の pane を必要なグループに作る。左・右は主ルートの左右端、下は主ルートの下、document は既存の主ルート内の document group を保持して既定の中央側に pane を用意する。必要なら外側のコンテナを一つ足し、旧 subtree をひとまとまりで保持する。新規寸法は既定規則を使い、旧 pane の寸法値や浮動座標を変更しない。候補なしで複数不足がある同じグループには一つの新 pane を共有させる。
4. 同じ STA で、visual tree に接続しない一時 `DockingManager` に deserialize し、そこで再接続・補完・全件照合を行う。成功なら一時 manager に空 root を設定して候補の結線を解除し、製品 Window の manager へ候補 root を一度渡す。失敗なら serializer の callback を解き、候補を一時 manager から外し、同じ live VM で作った既定 root を製品 manager に一度渡す。製品 manager への適用が失敗した場合も Window は未表示のまま既定へ復帰し、既定まで失敗したら AC4 の経路で構成を回収する。この期間は CLI・自動待受の開始前。AvalonDock 4.74.1 は layout 差し替え時に旧 root の Manager と event を解き、浮動 Window の生成を `IsLoaded` の後に行う。初回表示と移譲後の購読・浮動 Window の終端は Windows の AC2/AC3 で確認する。 [AvalonDock 4.74.1 の実装](https://github.com/Dirkster99/AvalonDock/blob/028a5f328eb86a7abfb2195bbaae37683c818d1e/source/Components/AvalonDock/DockingManager.cs#L179)
5. 互換性の比較は固定 base が同じ XML を再読込して Dispatcher が落ち着いた状態を対照にする。旧 pane の親・兄弟順・DockWidth/DockHeight、ユーザー選択・active ID、浮動座標、hidden/auto-hide と previous container の対応を比較する。外側に新規 pane を作る場合は、旧 subtree の親となる外枠とその占有領域が増え、旧 subtree の表示領域はその分だけ縮み得る。旧 subtree 内の位置関係・保存寸法と選択は維持する。既存登録が GUI で非表示にできないケースの XML は、基準版の実レイアウトモデルと serializer で作る。

### スライスの境界と停止

登録と復元を分ける案を検討した。同じ inventory とその live VM が復元・補完・解放の入力なので、1つの利用経路を通すところまで本段階で扱う。別 assembly への Shell 移設と Viewer の移設はそれぞれ R4 第3段階と R5 に残す。LogViewer の追尾以外の業務操作の完了通知は、Log のものを R5、Hierarchy・Inspector・Telemetry のものを R6 の入力とする。WPF の補完経路が既存配置を維持できない事実が出た場合は Windows で原因を局所化し、保証・所有・依存を変える判断は Phase A へ返す。

判定 C の GO は AC1〜AC5 の直接証拠が揃い、I1〜I3 を破る未解決の指摘が無い場合。未達は NO-GO。A3 後の例外承認・決定記録なし。未決事項なし。

## 3. 責務マップ

すべて App か App.Tests 内。Assembly 参照・friend assembly の追加と Foundation の公開 API 拡張は不要。下記の新規境界は internal。既存 constructor/VM プロパティは製品と test の呼出元を洗ってから同じ差分で置換し、互換の必要がある既存入口は同じ一覧へ委譲する。固定6引数の製品用構築経路を2本持たない。

| 場所・予想規模 | 変更理由、所有と依存 | 確認する境界 |
|---|---|---|
| `Core/Composition/AppCompositionRoot.cs`（304行、縮小見込み）、`ToolWindowRegistration.cs`（新 30–60行）、`ToolWindowComposition.cs`（新 120–180行） | App の組立が機能定義、辞書 URI、VM factory と表示停止を一つの登録に結ぶ。構成の検証・取得済み回収と一覧生成は composition 側。共有 Store/transport は既存 App の一組。Session VM の型付き参照は App の Session 組立から bar に渡す。ライフタイム owner に移譲した資源を二重回収しない。 | 無効登録、裸の descriptor と実登録の区別、欠損/衝突辞書、参照同一性、順序・部分失敗の回収。 |
| `App.xaml.cs`（22行、+30〜50）、`Core/Composition/AppShutdown.cs`（59行、+20前後）、`MainWindow.xaml.cs`（110行、±25前後） | `MainWindow` は本段階では App の起動・終了 host。構成・`Show`・失敗時回収を `AppCompositionRoot` の internal な非同期起動入口にまとめ、`App.OnStartup` と `DebugStudioWindowHarness.OpenAsync` が共有する。App はプロセス終了と起動失敗の診断を所有し、`OnExit` では起動側がまだ所有する回収だけに合流する。表示 lifetime は最初の Close か起動 rollback で STA 上で停止し、AppShutdown が writer の後の Session と共有資源を解放する。未使用 `asynchronousShutdown` と private field reflection の呼出元を同時に整理する。 | 製品起動と harness の同じ経路、`Show` の失敗、同じ終了タスクの再利用、反復/強制 Close、回収失敗時の継続、プロセス終了。 |
| `Features/Shell/MainWindowViewModel.cs`（96行、縮小）、`ShellLayoutViewModel.cs`（76行、縮小）、`ShellLayoutDefinitions.cs`（94行、登録側へ定義を移し削除候補） | Shell は不変の順序付き descriptor と Ordinal の ID 引き、汎用の header 内容・inventory を受け取る。Session の接続判断や具体 VM ごとの解放は App 側。旧必須 ID は復元の互換性契約の下へ置く。 | 6/7 の順序と参照、Shell 側の機能別メンバーが増えないこと。 |
| `MainWindow.xaml`（87行、縮小）、`Features/Session` の bar 用 XAML（新 55–85行）、`App.xaml`（辞書変更）、既存テンプレート辞書から Session、Logcat、Hierarchy、Inspector、Telemetry、Commands 各配下への6辞書（計約150行） | Session が既存の bar と状態表示の内容を自分の VM に結ぶ。Shell の枠数表示は inventory。共通 Style は App 資源、機能のテンプレートは各登録で Window 資源に結合。Session パネルと bar に同じ VM を渡す。 | 実テンプレート、Style と binding、試験 Window 間で辞書が干渉しないこと。 |
| `Features/Shell/ShellLayoutSerializerService.cs`（252行、互換性判定を切り出す）、`ShellLayoutRestorePolicy.cs`（新 70–110行）、`ShellLayoutSupplement.cs`（新 100–170行）、`ShellLayoutCoordinator.cs`（78行、+30前後） | policy は XML と登録値の互換性。serializer は AvalonDock の復元と live VM binding。supplement は dock tree の補完だけを担当し、coordinator が全体復元と既定復帰を一回の操作にする。既存のファイル入出力サービスを使う。 | XML の判定を WPF Window なしで、補完は Windows の実モデル・実 Window と保存の往復で確認する。 |
| `Core/Infrastructure/UiNotificationSubscription.cs`（挙動維持）、必要な VM の reset 結線、`SessionWindowViewModel.cs` の終了入口、`Logcat/LogViewerView.xaml.cs`（約85行、+25〜40） | R4 第1段階の App 内の通知境界を登録で使う。reset の追加購読を登録 lifetime に結び、Session の自己購読と二重化しない。LogViewer View は接続中の DataContext と表示世代に購読を持ち、unload、DataContext 変更、表示の終了で保留 scroll を失効させる。再表示時は購読を1組つなぎ、現行 VM の表示行と追尾設定から scroll の要否を一度判定する。 | 既存の遅着・例外、着信と描画の隔離、旧 View の detach、再表示時の追尾。 |
| App.Tests の `ShellCompositionTests.cs`（974行、固定引数テストを整理）、`AppResourceAssertions.cs`、`DebugStudioWindowHarness.cs`・`DebugStudioStaFixture.cs`（起動経路と観測）、新 `ToolWindowRegistrationTests.cs` / `ShellLayoutRestoreTests.cs` / `AppStartupFailureTests.cs`（各120–250行目安）、`ShutdownOverlapTests` と `DisplayedViewTests`、`.github/workflows/debugstudio.yml` の件数 | 固定6枠の期待は製品構成のテストに留め、追加枠と実配置・寿命の検査を責務ごとに置く。ウィンドウの検査は共有 STA、製品 App 自体の停止を伴う検査は1 App の子プロセスを使う。CI は6 TRX の基準を維持し、実測成功数へ下限を更新する。 | 既存 test 名との差（固定引数検査の置換対応を記録）、表示、終了と CI の選択。既に500行を超える既存ファイルに新シナリオを集積しない。 |

## 4. 実装順と異常時の扱い

1. 基準版の6枠の配線と実 XML を Windows で採取する。Window ごとの資源スコープを用い、起動用と復元用に別の VM を作らない。
2. 登録を全部検証してから生成する。Core/Composition の組立は表示の生成直後に release を引き受け、次の購読・辞書・factory の前に登録する。factory が値を返す前に確保した物は factory 内で回収するか取得時点で回収に渡す。writer の生成直後から persistence service への引渡しまで同じ規則を使い、observer の失敗でも解放して既存の degrade へ進める。CLI と自動待受は Window 構成・復元が成功した後に従来どおり CLI を先に開始する。CLI 開始の既存 degrade を保つ。
   - 共通の非同期起動入口が `Show` 成否まで所有する。起動中の Close はその場では取り消し、起動側に中止を記録する。`Show` が正常に戻っても中止が優先し、通常 Close への所有移譲・レイアウト保存を行わない。中止や起動失敗では STA 上で表示停止と受付締切を済ませ、開始済みのサービス停止と受理済み配送・writer の完了を非同期で待つ。未完の Window を閉じるときは同じ回収へ合流し、通常 Close の同期待ちへ入らない。解放の個別エラーを記録しつつ残りを回収し、起動入口は元の失敗を呼出元に返す。
   - `App.OnStartup` は製品起動中だけ `ShutdownMode.OnExplicitShutdown` を使い、Dispatcher を動かしたまま共通入口を `await` する。中止要求の無い `Show` 成功で通常 Close に所有を渡し、通常の `ShutdownMode` に戻す。失敗時は回収完了後に STA 上で `Application.Shutdown(1)` を呼ぶ。失敗を伴わない起動中止は回収完了後に `Application.Shutdown(0)` を呼ぶ。
   - 起動中の回収では、STA 上の準備を済ませてから、Dispatcher へ戻らず完了する回収タスクを一度だけ開始する。`App.OnExit` は WPF が終了を開始したとき、起動側がまだ所有していれば中止を確定し、必要な STA 準備を済ませ、同じタスクの完了を同期で待つ。Window が先に閉じた場合も App がそのタスクを参照できる。待つ対象に `OnStartup` の継続や Window の Close を含めず、既に WPF が終了を始めている場合は `Shutdown` を重ねない。通常起動後は既存の `OnClosed` が待つ。WPF がログオフで呼ぶ `Application.Shutdown()` もこの経路を通る。保証は WPF が終了コールバックを実行できる範囲とする。 [WPF のログオフ処理](https://github.com/dotnet/wpf/blob/v8.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Application.cs#L2123) · [WPF の終了順](https://github.com/dotnet/wpf/blob/v8.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Application.cs#L1553)
   - 製品起動を中止した元の例外は、起動側が把握した時点で `%LOCALAPPDATA%\DebugStudio\startup-error.log` に時刻と共に最後の1件を記録する。記録先は既存の利用者別ディレクトリとし、試験は専用出力先を使う。書けない場合は既存の `Trace.TraceError` に出し、回収と終了を続ける。共有 fixture の harness は元の失敗をテストで観測し、製品プロセス終了の経路は独立した子プロセスで観測する。
3. 接続 bar・状態の役割を Session へ渡し、共通 Style と登録ごとのテンプレートを実 Window で確認する。Session VM の `StopDisplay` は表示の登録が所有し、WPF App の経路で `SessionService` の最終解放は AppShutdown 側が writer の後に一度行う。従来の Session VM 単独の解放経路と同じ起動単位で併用しない。受付締切→レイアウト保存の試行→STA で表示停止→producer/transport と受理済み配送→writer→Session/共有資源を保つ。締切後の観測 hook や個別処理が失敗しても後続を試み、最終完了を必ず通知する。強制 Close の `OnClosed` が待つ部分は STA への再投入を含まない。
4. 実際の XML の互換性判定、同一 VM への再接続、追加枠だけの補完、既定復帰、往復を通す。旧と新の layout を平行運用しない。
5. 構造境界、実機の AC、判定に必要な証拠をまとめる。公開 API・assembly・寿命の計画外変更、配置を失う互換例、Windows で観測不能な合否条件は §2 の停止線に従う。

## 5. テストとレビュー計画

- 機械検査 T0: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、`bash tools/protocol-codegen/generate.sh --check`、`git diff --check`。Cloud Linux で `dotnet build tools/DebugStudio/DebugStudio.sln -c Release -p:EnableWindowsTargeting=true` と `dotnet test tools/DebugStudio/DebugStudio.Linux.slnf -c Release`。Linux で出る既知の Export の Windows パス期待2件は基準と test 名・メッセージ・位置を照合する。Linux の成功を WPF の実動作に使わない。
- 差し戻し中の起点: Windows の App.Tests、`FullyQualifiedName~ToolWindowRegistrationTests|FullyQualifiedName~ShellLayoutRestoreTests|FullyQualifiedName~ShellCompositionTests|FullyQualifiedName~ShellLayoutPersistenceTests|FullyQualifiedName~AppStartupFailureTests|FullyQualifiedName~ShutdownOverlapTests|FullyQualifiedName~NotificationIsolationTests|FullyQualifiedName~DisplayedViewTests`。変更の経路に合わせて限定して記録する。

| AC | 判定 C の名指しテスト（予定の完全名） |
|---|---|
| AC1 | `DebugStudio.App.Tests.ToolWindowRegistrationTests.ProductionAndAdditionalRegistrationUseTheSameWindowComposition`、`DebugStudio.App.Tests.ToolWindowRegistrationTests.InvalidRegistrationNeverInvokesAFactory` |
| AC2 | `DebugStudio.App.Tests.ShellLayoutRestoreTests.BaselineLayoutRebindsExistingWindowsWithoutLosingPlacement`、`DebugStudio.App.Tests.ShellLayoutRestoreTests.IncompatibleOrFailedRestoreFallsBackAsAWhole` |
| AC3 | `DebugStudio.App.Tests.ShellLayoutRestoreTests.AdditionalWindowRestoresAndRoundTripsWithoutChangingOldPlacement`（移動・複数・浮動/非表示のみ・候補なし、両種別、document pane に移した anchorable） |
| AC4 | `DebugStudio.App.Tests.ToolWindowRegistrationTests.FailedCompositionReleasesAcquiredResourcesWithoutPublishingTheWindow`、`DebugStudio.App.Tests.ToolWindowRegistrationTests.PersistenceInitializationFailureReleasesOnlyTheFailedWriter`、`DebugStudio.App.Tests.AppStartupFailureTests.InitialShowFailureDrainsAndExits`、`DebugStudio.App.Tests.AppStartupFailureTests.ApplicationShutdownDuringStartupRecoveryDrains`、`DebugStudio.App.Tests.AppStartupFailureTests.CloseDuringInitialShowCancelsStartupWithoutSaving` |
| AC5 | `DebugStudio.App.Tests.ToolWindowRegistrationTests.SessionBarUsesTheRegisteredSessionAndReflectsTheInventory`、`DebugStudio.App.Tests.DisplayedViewTests.ReplacedLogViewCannotApplyQueuedScroll`、`DebugStudio.App.Tests.DisplayedViewTests.LogViewResumesFollowingOnReloadWithoutAnotherMessage`、`DebugStudio.App.Tests.ShutdownOverlapTests.RepeatedCloseReleasesEveryRegistrationOnce`、`DebugStudio.App.Tests.ShutdownOverlapTests.ManualCloseCompletesWithCliInFlight`、`DebugStudio.App.Tests.ShutdownOverlapTests.ManualCloseDrainsExactlyTheAcceptedLogAndTelemetry`、`DebugStudio.App.Tests.ShutdownOverlapTests.AutoListenClosePreventsRestartAndDrains`、`DebugStudio.App.Tests.ShutdownOverlapTests.LayoutSaveFailureDoesNotSkipCleanup`、`DebugStudio.App.Tests.ShutdownOverlapTests.ApplicationShutdownDrainsManualWindow`、`DebugStudio.App.Tests.ShutdownOverlapTests.ApplicationShutdownDrainsAutoListenWindow`、`DebugStudio.App.Tests.NotificationIsolationTests.PausedDisplayDoesNotBlockReceiveSaveCliOrReconnect`、`DebugStudio.App.Tests.NotificationIsolationTests.DisplayFailureDoesNotStopOtherSubscribersOrPersistence`。同じ run の `CliControlPlaneRoundtripTests` で締切前の通常応答を、in-flight のケースで既存の締切・切断を確認する。 |

- 判定 C: Windows x64、.NET 8 SDK / Windows Desktop Runtime 8、固定候補 head の clean checkout と新規出力先。最初に同じ project で `dotnet test ... -c Release --list-tests` を実行し、基準にある既存の観測と表の新規ケースを照合する。App.Tests を同一 testhost に載せるため、限定範囲はこの project の全件1回とする。上表の完全名、起動失敗・中止3ケース（うち回収中の WPF 終了1ケース）と起動後の強制 Close 2件の親・child 記録、`DisplayedViewTests` の全件を TRX・生ログで照合する。成功起動から最後の Close でプロセスが終わることは、同じ head の製品 exe の動作確認記録で判定する。

  repo ルートで、実行ごとに別の空ディレクトリを使う。子の結果は TRX 集計の外に置く。

  ```powershell
  $env:DOTNET_CLI_UI_LANGUAGE = 'en'
  $env:DEBUGSTUDIO_R4_EVIDENCE = $rawEvidenceDir
  dotnet test tools/DebugStudio/tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj `
    -c Release --logger 'trx;LogFileName=ds-r4-2.trx' --logger 'console;verbosity=normal' `
    --results-directory $resultsDir --blame --blame-hang-timeout 120s --blame-hang-dump-type none
  ```

  列挙した全ケース（Theory の入力の各行を含む）と一致して全件 Passed で、親の Dispatcher 終了と子の STA 終了を確認する。通常は終了コード0。既知の終了ハング時だけ、同じ実行で上の条件に加えて生ログの VSTest Blame の設定時間に対応する inactivity と `All tests finished running` を確認し、全件完了後の testhost 停止だけによる非ゼロ終了を受理する。AC の途中での timeout・別の crash・原因不明の abort は受理しない。起動・Close の実時間を待たせる試験では既存の STA 外の30秒監視と、子ごとの100秒監視を再利用する。解放の観測は開始通知ではなく処理の完了を取得する。

- AC4 の製品起動: 強制 Close と同じ child testhost の入口と監視を再利用する。子の STA で App を一つだけ生成し、`SkipAutomaticWindow=false` で `Application.Run()` から実際の `OnStartup` を通す。子専用の internal 入力からアプリ引数 `--listen` を渡し、通常は `StartupEventArgs.Args` を読むのと同じ引数解釈を通す。同じ試験入力で専用 URI・出力先と `Show` 中の同期例外（例: 最初の `SourceInitialized`）を指定する。CLI/自動待受の開始後に失敗を起こし、回収をシグナルで保留して STA が別の Dispatcher callback を処理できることを観測する。解除後は試験出力先の `startup-error.log` に注入した例外があること、停止・書き出しと解放の完了、`Application.Run()` の戻り値と WPF の `Environment.ExitCode` がともに1、STA の終了、元 XML の bytes を記録する。App の終了値と、テスト用 child testhost の成否・プロセス終了は別々に照合する。親の共有 fixture は既存の1 App を使い、共通起動入口経由で子を要しない AC4 のケースを確認する。
  独立した `Fact` の `ApplicationShutdownDuringStartupRecoveryDrains` では、試験入力で最初の表示前に待機し、loopback の固有 ID の Log が受付を通ったことを観測してから `Show` を失敗させる。起動側の回収を保留したまま STA で `Application.Shutdown()` を呼ぶ。`OnExit` が同じ回収を待つ地点に達し、`Run` が続いていることを STA 外で確認してから保留を解除する。NDJSON に受理した Log が1件だけあり、回収完了の後に `Run` と STA が終わることを照合する。終了要求時点で Window の有無に頼らず App 側の待機を観測する。実際のユーザーログオフ操作は試験に用いない。
  起動中止の子では、例外の代わりに `Show` 内で Close を再入させ、`Show` 自体の正常復帰を観測する。起動側の回収一回、通常 Close への所有移譲・保存が発生しないこと、回収後の `Application.Run()` の戻り値0を照合する。
  起動失敗・中止の3ケースは個別の `Fact` とし、子の `FullyQualifiedName` フィルターは1回につき1メソッド、TRX は1件にする。
- AC5 の追尾: 実 Window で追加の document タブへの切り替えなどにより LogViewer のアンロードを観測し、固有のログを受信する。VM の更新後、再表示前に最新以外の可視対象行を選ぶケースと、選択を外すケースを作る。LogViewer を再表示し、受信を追加する前に AC5 の行が実際に可視となることを観測する。View の再表示前からキューにあった処理の失効は別に確認する。
- 証拠の出所: AC1〜AC5 は対応済み Windows 上の実行を使用。現行 CI は追加の統合チェック。資源の状態・復元前後の semantic snapshot と child の raw 記録・連続 Close の観測を GitHub Actions の成功表示で代用しない。
- 旧配置の対照取得: 対応済み Windows の実行担当が固定 base の `AppCompositionRoot.Inputs.LayoutPath` と既存 `DebugStudioWindowHarness.OpenAsync` で、試験用ディレクトリに非既定6枠の XML を保存する。原本を固定し、**同じ base で原本の copy を新しい Window に再読込**する。表示が安定した後、§2 の 5 の全項目（pane の親・兄弟順・寸法・選択、active ID、浮動座標、hidden/auto-hide、previous container）を旧 ID ごとに記録する。これを候補版の対照とし、保存前の Window の active 状態は比較に使わない。候補の6枠・7枠は各試験ディレクトリに同じ原本の copy を置き、本番と同じ起動入口で復元する。再起動のケースでは候補の保存 XML を新しい Window で読み、同じ観測項目を記録する。基準と候補で Window のサイズ・表示条件と観測時点をそろえる。
- Windows の動作確認: B の後、試験専用の Windows ユーザープロファイルで製品 exe を手動起動・`--listen` 起動し、loopback の接続・切断と Close を各1回通す。起動ごとに専用プロファイルの `%LOCALAPPDATA%\DebugStudio` を空の試験状態に用意し、固定した旧6枠 XML の copy を `shell-layout.xml` に置く。既定の待受と CLI の port は試験開始前に空きを確認する。起動したプロセスを記録し、最後の Window を通常の Close で閉じた後、そのプロセスが30秒以内に自然終了して終了値0となることを AC5 の合格条件とする。対象版、起動方法、復元した配置、保存 XML と logs/telemetry、プロセスの終了値を記録する。試験の原本・生出力は専用の出力先に残し、普段使いのプロファイルに触れない。候補 head が変わった場合は、起動・終了に届く差分のときに同じ確認を取り直す。競合、正確な計数、6→7 の往復は判定 C の run で取る。
- 経路: 基準の WPF、実 View、手動/自動待受・強制 Close と同一 Windows ユーザー上の Evidence の取得は [PR #426](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/426) で確認済み。その判定 head から固定 base の間で、DebugStudio の製品・試験コードと Workflow / Artifact Storage の入口に差分はない。固定 base の [Windows CI](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53195227917) も成功。
- 凍結前の Windows 疎通: 固定 base `45a62876` に検査と起動定義だけを加えた別ブランチの `7e8621f7333f91b7d58a15d1b99daf19431d1bf9` を Windows Server 2025・Windows Desktop Runtime 8.0.34 で実行し、1件成功。実 Window で Telemetry を LogViewer 隣の document pane へ移して通常 Close し、製品が書いた XML の bytes を別の出力先にコピーした。別 Window の通常起動で同じ場所と6枠すべての live VM への結び直しを確認し、再保存前の XML が原本と同一であることも確認した。観測側の XML は製品と同じ UTF-8 の文字列を解析する（初回の bytes 直読は XML 宣言の encoding により試験側で失敗した）。この疎通は基準版の経路を確認したもので、候補版の AC の証拠は §5 の Windows 担当が取得する。新しい7枠目の補完と終了の判定は候補版で初めて行う。 [疎通結果](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53217252536/job/164799404323)
- 生証拠: 固定 base/head、Windows・SDK版、コマンド・終了コード、試験用の旧 XML と base 再読込の対照、候補の再保存 XML、比較結果・TRX・Dispatcher/child log。試験プロファイルの非秘密出力を明示して、既存 store を利用できる Windows 環境の担当が stage する。判定 C と C' は対応済み Windows 同一ユーザーの別セッションで fetch・閲覧する。別 host が要る場合は既存の対応範囲を事前に確認する。
- 15 分以上の実行: 予算化した追加の長時間 run はなし。判定用 App.Tests は上記1 run、子テストには既存の時間上限を使う。CI 全 solution は既存 workflow の 20 分上限。Unity テスト、全回帰ゲート、誤った実装の patch、判定専用の照合 script、高コスト証拠: なし。恒久テストが fixture・各観測・期待導出を所有する。
- A0/A1 主担当: Codex（OpenAI）。Phase C' の独立レビューと証拠の監査は A/B/C に未関与のセッションで実施。別系列を優先し、担当と取得経路は凍結前に点検する。

### 5.1 A2 の独立レビューと A3 の採否

| A2 の観点と担当 | 固定入力 |
|---|---|
| 目的、起草者と別セッション、Codex（OpenAI GPT-6） | §1 の目的と利用者の原文のみ。SHA-256 `9312708c3343dbcdfafaef105ab021d8cb547b620204ec7b66f6dbdf4ff53e8b` |
| 高リスクの代替構成、起草者と別セッション、Codex（OpenAI GPT-6） | A0 packet のみ。SHA-256 `4737546cbe8e565b3fb8f9a4da2b2402ed2384fe5594b67fcf8c9233b69afb87` |
| アーキテクチャ、起草者と別セッション、Codex（OpenAI GPT-6） | clean detached base `45a62876dfd1a331e9ad8769354d178cf77616c7` と A1 固定 copy、SHA-256 `bc0b978cdeb32ed724330cb18ec9bee3354f5231aba921fc725b7aaff5b70e7a`。担当が HEAD・clean・hash を照合。 |

各担当に他の所見は渡していない。同一系列のため共通の盲点はありうる。A3 は A1 主担当が統合した。目的・利用者の文言はレビュー入力と一致する。

| 所見 | A3 の採否と根拠 |
|---|---|
| 目的: 旧配置を使うための再登録・移行操作を求めず、追加枠を復元と終了の通常経路へ含める | 採用。§1 の操作と AC1〜AC3 に反映。動的プラグインや専用の保存方式はこの目的に不要。 |
| 代替: 固定の旧必須集合、追加分だけの補完、生成と復元の分離 | 採用。現行 registry を必須集合にすると追加のたび旧配置が不適合になる。一方、単なる部分集合では旧枠の破損を受理してしまう。AC2/AC3 と §2 で両方を区別。 |
| 代替・構造: `Show` を含む構成所有、部分取得の回収、writer 後の Session 解放、締切通知例外での継続 | 採用。従来の `CreateMainWindow` から `App.OnStartup.Show` まで失敗点があり、共通 Close の完了も同じ責務のため、AC4/AC5、§3/§4 に追加。 |
| 構造: 選択・寸法の比較、候補 layout の隔離、非表示ケースを生成する経路 | 採用。未接続 manager で候補を構築し、固定 base の同一 XML 再読込を比較の起点にする。§2/§5。旧 pane の位置関係と保存寸法を保ち、新規外側 pane が占める表示領域を区別した。 |
| 構造: 汎用のヘッダー・ステータス枠、登録単位の辞書と実浮動 View での解決 | 採用。Session の状態は登録した同一 VM、枠数は inventory。AC1/AC5、§3。 |
| 構造: LogViewer の旧 View 購読と遅着を遮断、export 等の操作完了も対象にする | 一部採用。付け替え・再表示で新たに通る View の購読・scroll は AC5 と §3 で扱う。業務操作の完了通知全般は既存の描画入力と寿命を見直す R5/R6 へ移送。 |
| 構造: Windows での隔離出力・実 XML の採取、CLI の平常と締切競合、親子 STA の終端 | 採用。AC5 と §5 の名指し・実コマンド・生証拠を具体化。基準 CI は確認済みで、本スライスの Windows 疎通は凍結前の残り。 |
| 構造の修正差分再確認: 起動中止と writer 初期化の局所回復が同じ失敗期待に入っていた | 採用。AC4 と名指しのテストを二つに分け、局所回復で他のサービスが起動する契約を明記。再確認入力は同じ base と統合案 §0〜§5 の固定 copy（SHA-256 `17d5b6cdf5b53e525a9d1e438a5b89afe185b3e6d750895565801f8d7e706d6c`）。同担当が前回指摘の修正差分を確認した。 |

### 5.2 外部計画レビュー第1巡

レビュー対象 head は `acd4abce5e3befbad01f2a5b784c9fc95c7349f9`。7件を revision 2 に反映した。

| 指摘 | 採否と理由 |
|---|---|
| 起動失敗後の終了 | 採用。App は Dispatcher を動かしたまま回収を待ち、元の例外を記録して `Shutdown(1)` する。AC4 と §4 に完了順序を書いた。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119327035) |
| テストが製品の `Show` 失敗経路を通らない | 採用。製品と harness は構成から `Show` までの入口を共有する。製品 App の終了は `OnStartup` を通る子プロセスで判定する。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119327094) |
| 中央の document pane に移された anchorable | 採用。移動済みの枠はその場に復元する。新規 anchorable の補完先は登録の種別に合う `LayoutAnchorablePane` とし、Telemetry を中央へ移したときの AC3 を追加した。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119327170) |
| 基準版の比較時点と観測値 | 採用。固定 base が同じ XML を再読込して表示が安定した時点の全項目を対照として採る。保存直前の active は復元で再現されると仮定しない。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119327235) |
| 再表示で LogViewer の追尾が再開しない場合 | 採用。再表示時に現行 VM の追尾を判定し、次の受信を待たず選択行か最新行が可視になることを AC5 で見る。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119327299) |
| 製品 exe の動作確認が普段の配置を上書きする | 採用。専用プロファイルで固定旧 XML の copy を初期入力にする。検証側の出力だけを回収する。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119335292) |
| 閉じた追加枠が再起動で復活する | 採用。本段階の登録を現行6枠と同じ `CanClose=false` に限る。閉じた状態を記録する機能を必要に応じて後続で設計する。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119335364) |

目的と利用者は同じため目的レビューは継続して適用する。代替構成の起動単位の所有、旧必須集合、差分の補完も維持する。起動から終了にかけての所有移譲と、復元・実機判定の境界を具体化したため、A2 のアーキテクチャ担当が固定 base と revision 2 の初回修正差分（固定 copy の SHA-256 `4304fb988d1e42f90450e35545bbdddb9660aaed7a42ae571237937e368e7a4f`）を再確認した。再確認を受けて `Show` と再入 Close の優先順位を AC4・§4・§5 で決め、子プロセスの `--listen` の渡し方と追尾テストの選択状態を §5 に追記した。

### 5.3 外部計画レビュー第2巡

レビュー対象 head は `3876bd88bb98bb22ae74d7cca18c47af6d86f8a1`。第1巡の7件の反映をレビュー担当が確認した。以下の3件を revision 3 に反映した。 [第2巡レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#pullrequestreview-6586608774)

| 指摘 | 採否と理由 |
|---|---|
| 起動失敗・中止の回収中に WPF が終了すると書き出しが途切れる | 採用。現行の強制 Close は `OnClosed` が完了を待つ。起動中の所有者に移る分は `App.OnExit` で同じ回収タスクの完了を待たせる。WPF の `DoShutdown` が Window を閉じてから `OnExit` を呼び、Dispatcher はその後に終了することをソースで確認した。検証は既存の子プロセスに `Application.Shutdown()` との競合1ケースを足す。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119398372) |
| 起動例外の記録先 | 採用。未処理例外を捕捉する計画なので、利用者別の既存ディレクトリに最後の起動失敗を残し、後から原因を読めるようにする。ファイル書込みの失敗は既存の Trace に回す。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119398378) |
| 通常起動で `ShutdownMode` の戻し忘れを検出できない | 採用。既存の製品 exe の動作確認で、最後の Window を閉じた後のプロセス終了と終了値0を AC5 の合否に使う。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119398380) |

起動と通常 Close の所有境界、目的・利用者、復元の設計は revision 2 のまま。今回の差分は起動側に既にある回収への合流と終端の観測であり、A2 はやり直さない。静的に照合した WPF の呼出順を、実装後の子プロセスで確認する。

### 5.4 外部計画レビュー第3巡

レビュー対象 head は `13c8b5486de470e74981e2b3b0af4cab9acbf9af`。第2巡の3件は解消し、新しい阻害の指摘もなく、外部計画レビューは完了した。 [第3巡レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#pullrequestreview-6586712710)

阻害ではない指摘1件を採用した。現行の子プロセス起動は完全修飾メソッド名で絞り、TRX の結果1件を求める。回収中の `Application.Shutdown()` は同じメソッドの追加データ行にせず、独立した `Fact` として §5 に完全名を記録した。設計・検証対象・合否の意味は維持し、試験の選択単位だけを明確にしたため、A2・外部計画レビューの再実施は不要と判断した。 [指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#discussion_r5119492514)

## 6. Phase B 実装と動作確認

### 実装結果

担当は Codex（OpenAI GPT-6）、Cloud Linux。PR #430 の Draft と base `develop`、revision 4 の A3 凍結記録、Phase B の引継ぎ票を clean HEAD `5d75912fdfc89cae284e13d3dc9fc5c9304c9d5e` と照合した。

- App の一つの一覧に6枠の定義・factory・機能辞書・reset/表示停止を集約。Window ごとに機能辞書を結合し、Session の bar・状態表示・パネルを同じ VM に結んだ。試験の追加枠も共通起動入口が扱う。
- 旧6 ID を必須とする互換判定、未接続 manager での再接続と不足分の補完、候補の移譲、既定への全面復帰を実装。既定の構成も同じ inventory を使う。
- 起動側の所有を最初の `Show` 成否まで維持し、Close 再入と `OnExit` を同じ回収へ合流させた。平常 Close は受付停止、配置保存の試行、表示停止、配送・writer の完了、Session と共有資源の解放の順。起動例外の診断と writer 初期化の局所回復を実装。LogViewer はアンロード・DataContext の付け替え・表示停止で保留 scroll を破棄し、再表示時に追尾を再判定する。
- §5 の名指しケースを追加し、強制終了と起動失敗の試験では既存の子 testhost 起動・監視を共用した。固定引数の `ShellCompositionTests` は整理した。旧 `ShellLayoutDefinitions_*` と `MainWindow_*` の構成・順序・配置・実テンプレートの観測は `ProductionAndAdditionalRegistrationUseTheSameWindowComposition` へ移した。固定6枠の `ShellLayout_*` は `ShellInventoryPreservesOrderAndLooksUpOrdinalIds` と製品構成の検査で置換。枠別 null 引数の検査は一覧構築時の null 要素拒否と不正登録の先行拒否に対応する。旧 server transport の構成観測は製品構成の検査に移し、解放は起動失敗・反復 Close の検査で観測する。

### Cloud Linux の検査

.NET SDK 8.0.419、PowerShell 7.4.13。

| §5 の検査 | 結果 |
|---|---|
| `pwsh tools/docs-audit.ps1` | 0。エラー0、既存警告8。 |
| `pwsh tools/contract-audit.ps1` | 0。エラー・警告0。初回は Cloud checkout に `origin/develop` がなく検査1が不成立。取得して同じコマンドを再実行した。 |
| `bash tools/protocol-codegen/generate.sh --check` | 0。生成物56ファイル一致。 |
| `git diff --check` | 0。 |
| `dotnet build tools/DebugStudio/DebugStudio.sln -c Release -p:EnableWindowsTargeting=true` | 0。全ソリューションをクロスターゲットビルド。既存 analyzer 警告あり。 |
| `dotnet test tools/DebugStudio/DebugStudio.Linux.slnf -c Release` | 1。365件成功、Export の既知2件が失敗。固定 base `45a62876dfd1a331e9ad8769354d178cf77616c7` も同じコマンドで365件成功・同じ2件失敗。 |

- `ElasticArtifactLayoutTests.Filebeat用artifactの既定パスを安定生成する` は `ElasticArtifactLayoutTests.cs:18` の `Assert.Equal`。Windows パスを期待し、Linux では区切りが `/`。
- `ElasticFilebeatConfigWriterTests.SampleConfigはL0永続化のflatNDJSONを監視する` は `ElasticFilebeatConfigWriterTests.cs:29` の `Assert.Contains`。Windows の AppData パスを含む文字列の期待に対し、生成結果の Linux 区切りが異なる。両件とも test 名・メッセージ・位置が固定 base と一致した。

### Windows へ渡す項目

- 判定 C としての候補版の実表示・配置・寿命の観測と、判定の証拠の保管は未実施。差し戻し 1 巡目の Windows 実行は B の確認で、判定の証拠ではない。製品の動作確認と、固定 base での旧配置原本・再読込の対照の採取は済んだ（下の「Windows の動作確認と旧配置の対照」）。判定 C 用の App.Tests、子 STA の記録と恒久証拠は後続の Windows セッションが取得する。
- 判定 C で固定 base の対照を使う際は、`DEBUGSTUDIO_R4_BASELINE_LAYOUT` に原本 XML、`DEBUGSTUDIO_R4_BASELINE_OBSERVATION` に固定 base で再読込した結果を渡す。対照の採取には試験側の `ShellLayoutObservation.Capture` を固定 base の観測用コードに使える。原本と対照の取得・受け渡しは §5 に従う。環境変数を省略した場合、統合試験は同じ製品 serializer の6枠入力を作って往復を試す。
- `MIN_EXPECTED_TESTS` は差し戻し 2 巡目の実測（6 TRX・714件成功）で更新済み。TRX 本数の期待は6のまま。Unity テスト、全回帰ゲートは §5 の対象外。
- Workflow task `ds-r4-2` は既存 store で開始済み。証拠の保存は対応済み Windows の担当へ渡す。

### 差し戻し 1 巡目

担当は Claude（Anthropic、Opus 5.6）、Windows。引き継いだ commit は `99b358ad534290fbc2f6c3cf85a6b407943ec2b5`。Cloud Linux では WPF を実行できず、[Windows CI](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53219974244) で App.Tests 340件中10件が失敗したための差し戻し。いずれも凍結条件と責務配置の範囲の B 適応で、Phase A の再開は要らない。

| 失敗（件数） | 原因 | 修正 |
|---|---|---|
| `ManualCloseDrainsExactlyTheAcceptedLogAndTelemetry` の log・telemetry、`AutoListenClosePreventsRestartAndDrains` の drain、`ManualCloseStopsWithGuiSendInFlight` の取消しを無視する2件（5） | 観測口の競合。製品の停止順は正しい。`AppShutdown.ProducerCompletion` は停止処理の戻り値から公開していたが、CLI の停止は同期部分で接続を切るため、切断を見た試験が公開前の null を読めた。手元では5件中2件だけ再現した。 | 停止の所有者を開始前に公開し、`OrderedAsyncDisposable` の既存の lock を通して開始済みのタスクを読む。停止の開始と完了の両方を見る assert はそのまま。同じ入口を使う強制 Close と起動失敗の子の検査にも効く。 |
| `ReleaseFailuresDoNotSkipTheRemainingRelease`（1） | 試験の期待が古い。表示の解放が登録側へ移り、診断の文言が変わっていた。 | 新しい文言で照合し、「1件以上」を「ちょうど1件」にした。 |
| `ProductionAndAdditionalRegistrationUseTheSameWindowComposition`（1） | 試験の前提の誤り。AvalonDock は浮動枠の中身を別の `HwndSource` に置くので、浮動 Window からの visual tree 探索では届かない。 | 全 `PresentationSource` の根から探し、実 View が1つだけ表示中で、主 Window の中に無いことと、浮動 Window のモデルの一致を見る。 |
| `SessionBarUsesTheRegisteredSessionAndReflectsTheInventory`（2） | 試験の前提の誤り。XAML の `Run` の間の改行は空白になる（固定 base も同じ表示）。 | 空白をそろえて語を照合。状態表示の Session 識別と capability も実表示で見る。 |
| `AdditionalWindowRestoresAndRoundTripsWithoutChangingOldPlacement` の floating document（1） | 二つあった。(1) 試験の観測が、旧来の中央 panel を「補完で足した外枠」と取り違えて除いた。(2) 製品が、LogViewer の浮動中に AvalonDock が残す空の document pane の隣へ新しい pane を作った。空の pane は幅0で見えないが次の読込で消え、保存した7枠と再起動後の構造が変わった。 | (1) 除くのを、根の panel が旧い根を包む形だけに絞り、中央の document group は空でも残して比べる。(2) 空の document pane があればそこへ補い、補った枠を選択する。空の pane は既定の中央の領域そのもので他のグループの枠を含まないため、§2 の補完の規則3（グループと種別に沿う docked pane を使い、既存の document group を保つ）の範囲と判断した。 |

同じ原因の周辺で見つけて直した物:

- 製品: 状態表示を Session のテンプレートへ移した際、項目間の縦の区切り線が幅0になって消え、bar と状態表示の入れ物が Tab の停止位置を5つ増やしていた。どちらも固定 base と同じ状態へ戻し、`SessionBar...` の検査に観測を足した。
- 試験: harness が VM を `Loaded` で取得していた。`Show` の復帰より後に届きうるため、`DataContext` の設定時に取得する。

製品の挙動の変更は、空の中央 pane の再利用、区切り線の表示、Tab の停止位置の3点。停止順、解放、公開 API、assembly、寿命は変えていない。固定 base の観測で使う `ShellLayoutObservation.Capture(root)` の出力（除外 ID なし）も変わらない。

| Windows の検査（SDK 8.0.428、Windows Desktop Runtime 8.0.34、Release） | 結果 |
|---|---|
| §5 の起点 filter、修正前 | 終了コード1。110件中7件失敗（競合の3件は手元で再現せず）。 |
| App.Tests 全件を1 testhost で3回（§5 の判定 C と同じ引数、毎回新しい出力先） | 3回とも終了コード0、340件成功。終了ハングなし。 |
| `DebugStudio.sln` 全件（CI と同じ引数） | 終了コード0。6 TRX・707件成功（App 340、Cli 178、Export 134、Contracts 39、Server 10、Core 6）。 |
| `ShellLayoutRestoreTests` に固定 base の原本 XML と再読込の対照を渡した実行 | 終了コード0、16件成功。 |
| `docs-audit`、`contract-audit`、`generate.sh --check`、`git diff --check` | すべて終了コード0（`docs-audit` は既存警告8、`contract-audit` は警告0）。 |

試験は既定の保存先に書かない。配置・log・telemetry・起動診断の出力先はすべて試験ごとの directory を渡している。

### Windows の動作確認と旧配置の対照

2027-01-02、Windows x64、SDK 8.0.428、Windows Desktop Runtime 8.0.34。担当は B に関与していない進行役（Claude、Opus 5.6）。対象は `ca5c9c6d32061fe02699ddb41112f60521505051` の clean checkout から Release で作った製品 exe。未実施: なし。期待との差: なし。

| 操作 | 観測 |
|---|---|
| 手動起動 → `Start Listening` → loopback の接続と Log・Telemetry 各2件 → `Stop Listening` → Close | 起動時は CLI の受付だけが開き、操作後に待受が開いた。旧6枠の配置を復元し、状態表示は Stopped → Attached → Stopped。切断後に待受の port を解放。Close の0.11秒後に終了値0。 |
| `--listen` で起動 → 同じ接続と記録 → 相手側から切断 → Close | 起動直後から待受と CLI の受付が開き、切断後に待受を再開。状態表示は Listening → Attached → Listening。Close の0.11秒後に終了値0。 |

- 両方とも、保存 XML は時刻と自動採番の ID を除いて入力と一致した。Close までは入力の bytes のまま。Log・Telemetry は各2件が1回ずつ保存され、終了後に両 port は空き、`startup-error.log` は無い。
- 専用プロファイルは、子プロセスの `USERPROFILE`・`LOCALAPPDATA`・`APPDATA` を起動ごとの空の directory に向けて用意し、Windows のアカウントは増やしていない。製品が使う `LocalApplicationData` がその directory を返すことを先に確かめ、普段のプロファイルの DebugStudio の全 file の内容と更新時刻が起動の前後で同じことも照合した。§5 の目的（普段使いのプロファイルに触れない）と合否の条件は変えていない。
- 同じ手順を固定 base の製品でも先に流し、同じ観測を得た。
- 旧配置の対照: 固定 base の製品コードと試験 harness に観測用の試験だけを足し、Telemetry を中央の別 pane へ移動、Inspector を座標と寸法を指定して浮動、Hierarchy を非表示、Session を auto-hide にした6枠を通常の Close で保存した。原本の copy を同じ base の新しい Window 2つで読み直し、観測は2回とも一致した。原本と対照は Git 外に保全し、判定 C の担当へ渡す。

### 差し戻し 2 巡目

担当は Claude（Anthropic、Opus 5.6）、Windows。発見 C・独立レビュー（対象 `ca5c9c6d32061fe02699ddb41112f60521505051`）と [外部実装レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#pullrequestreview-6587261215) の所見を突き合わせ、重複を除いた阻害6件を1 commit で直した。製品の欠陥は1件目だけで、残りは製品を壊しても名指しの試験が通る観測の不足。凍結条件と責務配置は変えていない。

| 条件 | 指摘 | 修正と、製品を壊した時の検出 |
|---|---|---|
| AC1 | 一つの登録の辞書が結合した別々の辞書が同じキーを定義しても拒否されず、結合順で表示が決まる（製品） | `ToolWindowComposition` がキーの持ち主を辞書ごとに記録し、別の辞書の同じキーを拒否する。同一性は解決済みの URI で見るので、同じ file を複数の経路から結合した場合は受け入れる。入れ子の競合と再利用の試験は修正前に失敗した。 |
| AC4・I2・I3 | `App.OnExit` が回収を待たなくても `ApplicationShutdownDuringStartupRecoveryDrains` が通る | 受理した Log が未書き込みの間に `Shutdown()` を入れ、STA が `OnExit` の待機で止まった事を確かめてから保留を解く。`Run` が戻った時点の writer・解放・保存済み Log を STA 自身が記録する。待機を外す変更、短時間だけ待つ変更、回収が最終解放より先に完了する変更を検出した。 |
| AC2・AC3 | 配置の観測が戻り先 pane の ID の文字列だけを比べ、その pane の位置を比べない | `ShellLayoutObservation` が戻り先 pane のツリー内の位置・中の枠・寸法を記録する。pane の ID を交換した配置を区別できる事を使い捨ての probe で確かめた。 |
| AC4・I2 | CLI 開始前の構成失敗で Session・共有資源・writer を回収しなくても通る | 各失敗ケースで Session と共有資源の解放が各1回である事、作成済みの writer の完了（未作成の段階では作成数0）を照合する。 |
| AC5・I2 | LogViewer の再表示で購読が増えても通る | `PropertyChanged` と `CollectionChanged` の購読数を、アンロード後に0、再表示後に1と数える。往復を重ねても同じ。 |
| AC1 | 製品の既定配置を基準版と照合していない | 固定 base で採った既定配置を `ShellDefaultLayout.json` として試験に埋め込み、環境変数なしで照合する。左右・幅・高さの変更を検出した。 |

同じ試験の周辺として、登録した reset の結線と、Telemetry writer の初期化失敗の回収の検査を足し、参照の無い `AppStartup.Recovering` を消した。

| Windows の検査（SDK 8.0.428、Release、`a80e23cabaeb4817682a2cf755a047761d6d1522`） | 結果 |
|---|---|
| App.Tests 全件を1 testhost で3回 | 3回とも終了コード0、347件成功。 |
| `DebugStudio.sln` 全件、1回目 | **終了コード1。** App.Tests の既存の `CliControlPlaneRoundtripTests.AttemptCancellationReportsDisconnectWhileSending` が進まず、2分の監視で打ち切られた（228件成功、失敗した assertion なし）。他の5 TRX は成功。 |
| 同、2回目 | 終了コード0。6 TRX・714件成功（App 347、Cli 178、Export 134、Contracts 39、Server 10、Core 6）。 |
| `ShellLayoutRestoreTests` に固定 base の原本と、採り直した対照の試行分を渡した実行 | 終了コード0、19件成功。 |
| `docs-audit`、`contract-audit`、`generate.sh --check`、`git diff --check` | すべて終了コード0（`docs-audit` は既存警告8）。 |

- **既存の停止（未解決、本段階では直さない）:** 上の試験だけを5 process 並列で反復すると、固定 base で100回中2回、修正版で100回中4回止まった。停止は本段階より前からある。発生率の差を言える回数ではなく、製品側か試験側かを含めて原因は未調査。この試験の file と、CLI・Session・server の code は今回の commit で変えていない。
- **構造トリガー:** 行数は `AppShutdown.cs` が59 → 108、`App.xaml.cs` が22 → 71、`AppCompositionRoot.cs` が304 → 362、`DebugStudioWindowHarness.cs` が486 → 533、`ShutdownOverlapTests.cs` が747 → 774（いずれも固定 base 比）。増分は §3 が各 file に割り当てた停止の共有、起動と終了の所有、6枠の登録と試験用の入力で、責務は増えていないため分割しない。発見 C も非分割を妥当と見た。
- **動作確認の取り直し:** 進行役が `a80e23cabaeb4817682a2cf755a047761d6d1522` の clean checkout の製品 exe で、上の「Windows の動作確認」と同じ手動起動・`--listen` を各1回通した。復元、接続・切断、Log・Telemetry 各2件の保存、終了値0、port の解放、`startup-error.log` が無い事、普段のプロファイルの不変は前回と同じ。期待との差なし。
- **対照の採り直し:** 観測の形が変わったので、進行役が固定 base の製品と修正版と同一の観測 code で、同じ原本 XML を読み直した。2つの Window の観測は一致し、既定配置は試験に埋め込んだ値と一致した。判定 C はこの対照を使い、前回の対照は使わない。

### develop の取り込み（[PR #434](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/434) の修正）

2027-01-02、進行役が `develop` の `be39a06fae6d5e9d9ef3b318fc95eae23e321aba` を取り込んだ。競合は CI の件数下限だけ。固定 base からの本段階の差分と、取り込み後の `develop` からの差分は、`tools/DebugStudio` で patch-id が一致した。本段階の製品・試験 code は変わっていない。

| Windows の検査（SDK 8.0.428、Release、`07793d43ee5c3f93e4ddbf48f8ca7321bcc5705f` と同じ内容） | 結果 |
|---|---|
| `DebugStudio.sln` 全件1回 | 終了コード0。6 TRX・735件成功（App 368、Cli 178、Export 134、Contracts 39、Server 10、Core 6）。CI の件数下限を735にした。 |
| 製品 exe の手動起動・`--listen` を各1回 | 「Windows の動作確認」と同じ手順。復元、接続・切断、Log・Telemetry 各2件の保存、port の解放、`startup-error.log` が無い事、普段のプロファイルの不変は前回と同じ。画面の文字の違いは時刻だけ。Close の0.15秒後と0.12秒後に終了値0。期待との差なし。 |

## 7. Phase C

- 発見 C 1巡目: 対象 `ca5c9c6d32061fe02699ddb41112f60521505051`、担当は Claude（Opus 5.6）の新しいセッション。阻害4件（AC4 が2件、AC5、AC1。すべて観測の不足）を B へ戻した。製品コードの阻害なし。非阻害は、reset の結線・Telemetry writer・未使用 property・構造トリガーの記録を差し戻し 2 巡目で反映し、残り（左右や複数グループの補完、選択・active の復元の保険、auto-hide の側の記録）は後続入力とした。
- 発見 C 2巡目（修正差分）: 対象 `a80e23cabaeb4817682a2cf755a047761d6d1522`、同じ担当。1巡目の阻害4件と反映した非阻害の解消を確認し、新しい阻害なし。§6 の変異は commit 前の版での結果なので、主な変異を commit した版で流し直し、すべて検出した。後続入力は1件: Source を持たない入れ子の辞書を含む file へ2経路で届くと、同じ内容でも競合として起動を拒否する（製品の登録辞書に入れ子は無い）。
- 外部実装レビュー: 1巡目（対象 `ca5c9c6d32061fe02699ddb41112f60521505051`）の3件を差し戻し 2 巡目で直した。2巡目（2027-01-02T02:26Z、対象 `a80e23cabaeb4817682a2cf755a047761d6d1522`）は [3件の解消を確認し、新しい指摘なし](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/430#pullrequestreview-6587533967)。静的レビューで、Windows の実行と証拠の監査は含まない。
- 判定 C 1回目: **NO-GO**。対象 `a80e23cabaeb4817682a2cf755a047761d6d1522`、担当は Claude（Opus 5.6）の新しいセッション、2027-01-02T02:32Z。App.Tests 全件を1 testhost で1回流し、終了コード1。列挙347件のうち228件が成功した所で `AttemptCancellationReportsDisconnectWhileSending(inspect: true, ending: "stop")` が2分進まず、監視が打ち切った。残る119件は未実行で、名指しテストには1件も達していない。失敗した assertion はなく、製品が AC を破った観測もない。§5 の終了ハングの受理条件（全件 Passed の後）には当たらない。流し直していない。AC5 のうち製品プロセスの終了だけは、同じ head の動作確認の記録で条件を満たす。
- 停止の原因（2027-01-02）: 製品の欠陥で、固定 base にもある。.NET の HttpListener 側の WebSocket は、自分の lock を持ったまま取消し callback の完了を待ち、その callback も同じ lock を取る。送信と受信が同時に取り消されると互いを待ち続け、切断が終わらない。停止した process 2件の stack で循環を確認し、順序を強制した再現は `develop` の `858fd6423b1afa93b57f589662507d84da203ab5` で20回中20回停止した。§1 が通信と CLI の変更を対象外としているので、owner が別 PR での先行修正を選んだ（2027-01-02）。§2 の不変条件・受け入れ条件と §5 は変えない。
- 発見 C 3巡目（取り込みの範囲）: 対象 `07793d43ee5c3f93e4ddbf48f8ca7321bcc5705f`、担当は Claude（Opus 5.6）の新しいセッション。[PR #434](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/434) の通信の変更と、本段階の起動・接続・自動待受・終了の組み合わせを読み、阻害なし。後続入力は、送信中の CLI の期限切れで接続が切れた時に画面から原因が読めない事と、`ManualCloseStopsWithGuiSendInFlight` のコメントが観測の範囲より広い事。
- 判定 C 2回目: **GO**。対象 `07793d43ee5c3f93e4ddbf48f8ca7321bcc5705f`、担当は Claude（Opus 5.6）の新しいセッション、2027-01-02T05:32Z。clean checkout で App.Tests 全件を1 testhost で1回流し、終了コード0。列挙368件と TRX 368件がケース単位で一致し、全件 Passed・skip 0。AC1〜AC5 の直接証拠が揃い、I1〜I3 の未解決の指摘なし。弱い所は、復元中に VM factory を呼ばない事を回数でなく同一参照と構造で見た事、動作確認の画像が撮影時の画面消灯とみられる白い画面で、見た目を画像では確かめていない事。判定 evidence の head にはローカル tag `evidence/ds-r4-2/1` を付けた。

## 8. Phase C'

- 独立レビュー 1巡目: 対象 `ca5c9c6d32061fe02699ddb41112f60521505051`、担当は Claude（Opus 5.6）の新しいセッションで、入力は blind のものだけ。差し戻しの B と同じ系列なので共通の盲点がありうる。阻害2件（AC4 の `OnExit` の待機、AC5 の購読数。どちらも観測の不足）を B へ戻した。製品コードの阻害なし。
- 独立レビュー 2巡目（修正差分）: 対象 `a80e23cabaeb4817682a2cf755a047761d6d1522`、同じ担当、blind 入力だけ。1巡目の阻害2件の解消を、製品を壊す変異で確かめた。新しい阻害なし。後続入力は3件で、上と同じ入れ子の辞書の拒否、親の辞書が結合先のキーを上書きする形も拒否する事、`OnExit` の改名などで強制終了の試験が誤って失敗しうる事（見逃す側には倒れない）。
- 独立レビュー 3巡目（取り込みの範囲）: 対象 `07793d43ee5c3f93e4ddbf48f8ca7321bcc5705f`、担当は Claude（Opus 5.6）の新しいセッション、blind 入力だけ。阻害なし。後続入力は、送信中の CLI の期限切れが TimedOut でなく Failed で返る競合（固定 base から在る）、停止の上限が socket の `Abort` が戻る事に依存する事、実物の HttpListener で元の停止を再現する恒久の試験が無い事。
- 証拠の監査: **PASS**。対象は判定 C 2回目と同じ。担当は Claude（Opus 5.6）の新しいセッションで、所見を含まない束を Artifact Storage から取得した。manifest の332件の hash、列挙と TRX の368件、原本・再保存 XML、受理記録と NDJSON を自分で照合した。阻害なし。
- 所見の突き合わせ（進行役）: 判定 C と監査の結論は一致し、阻害なし。§2 の補完規則5の「基準版で作る XML」は、固定 base の原本が非表示・auto-hide・浮動を含み、そこからの復元が対照と一致した事で満たすと読む。残る配置の変種は候補版が原本から作る。保存処理と AvalonDock の版は固定 base と同じ。監査が挙げた、画面に Telemetry の行が重なって見える件は、固定 base の製品でも同じ件数だった。判定の前の試行は §7 の判定 C 1回目だけ。

## 9. Phase D

恒久の知見は [現況案内](../../tools/DebugStudio/README.md) と [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §1・§4・§6 へ移す。
