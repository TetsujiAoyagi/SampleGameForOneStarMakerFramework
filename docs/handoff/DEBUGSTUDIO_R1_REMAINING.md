# DS-R1 残り — 共有状態と受信処理を Core で検査する

## 0. 引継ぎ票

- type: slice
- status: 判定 C は GO、証拠の監査は PASS。Phase D の記録。次の commit で知見を移し、この file を削除する
- branch: codex/ds-r1-remaining（PR base は develop）
- implementation base commit: c674de2843af10d12a48307729d149a689494054
- implementation head commit: f10b10e792ee0deb5aaaf2a983ff20f75928739e
- risk: high（assembly と通信境界）
- owner: root。期限は DS-R1 完了・置換時または 2027-03-31 の早い方。
- harvest to: [現況案内](../../tools/DebugStudio/README.md)、[全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §4・6、作業台索引。
- 凍結承認: owner（依頼者）が外部レビュー完了後に「凍結しよ」と明示し、revision 2 の §1〜5 を承認した。対象は `17b3023b0e9a5475e20e1ba4faee9d0b63d039d9` の計画。設計・受け入れ条件の変更なし。
- 次の担当: 進行役。Phase D の保存・引渡し確認、知見の移動、最終 head の CI の確認、マージ、後始末を行う。実装の差分は implementation head で止まり、この後の変更は文書だけ。
- 引き渡さないもの: 独立レビューと証拠の監査に、本票全文、PR、他の担当の所見・結論・疑念候補を渡さない。
- 取得案内は同一 PC の Git 外の引渡し先にある。task は開始済み（active）。

| 成果物 | 引渡し先 | 状態 |
|---|---|---|
| Phase A 凍結 snapshot（revision 2） | B・C の担当 | ローカル固定済み（未昇格）、取得照合は確認済み |
| Phase B result | C の担当 | ローカル固定済み（未昇格）、implementation head の分まで取得照合は確認済み |
| C′ blind bundle（独立レビュー用） | 独立レビューの担当 | 7 巡分をローカル固定済み（未昇格）、取得照合は確認済み |
| 判定 C の evidence（監査用の blind 入力） | 証拠の監査の担当 | 3 巡分をローカル固定済み（未昇格）、取得照合は確認済み |

## 1. 目的と対象外

- 目的: DebugStudio の共有データの保持・検索、セッションの状態遷移と受信の振り分けを、画面や保存先に依存せず単独で検査できるようにする。接続から終了まで、画面・CLI・保存が同じ受信結果を使い、現在の操作と結果を保つ。
- 利用者: DebugStudio の GUI と CLI で調査する人、共有データを使う機能を開発・保守する人。
- 現況と要求: #416 で Telemetry の保持 3 型だけ Core。DS-R1 残りの問いは、残る共有状態と通信契約を Core で検査でき、App から同じ実体で受信・リセット・保持・保存を継続できるか。全経路での互換と単独検査が最低条件。全体計画 §2〜6 を適用。Core は net8.0、Contracts と必要な Client 公開型まで。App が組立・具象通信・出力・終了を所有。friend 拡張、移動のためだけの public 化、旧新二重稼働、テスト脱落を禁じる。#437 の Shell 移設を含む develop を基準とする。Unity、通信形式、Viewer 分離・表示通知契約の移設（R5/6）、保存ログ分析（R2）、自動参照監査（R7）、性能改善は対象外。未決事項なし。

| UC | 人が決める入力と理由 | 自動・既定 |
|---|---|---|
| 開発時の組立 | 開発者が App で通信実装、保存先、保持量を従来通り指定し環境に合わせる | 同じ Store を全消費者へ渡す。Core 側への再登録なし |
| 接続・終了 | 実行時に接続先または --listen、切断・終了を選び調査期間を決める | Hello、受信先、再接続時の初期化、保存の締切 |
| 調査 | 実行時に検索条件・行・ノード、CLI の要求・コマンドを選び対象を絞る | 保持順、応答相関、対象外の応答の扱い |
| 出力 | 実行時に既存の形式・出力先を選び共有する | 自動保存は選択と独立。同期・再読込の追加操作なし |

## 2. 問いと最低条件

§1 の問いに対し、次を全て満たすこと。

| 不変条件 | 崩しうる経路（固定 base の App/Core、Features、tests、project、CI を検索） |
|---|---|
| I1 Core は単独でビルド・検査でき、UI、保存先、具象通信の型を使わず、同じデータの正本が増えない | LogRecord と formatter の相互呼出し、属性 Store の Export 型、SessionService の server cast、XAML・friend・テスト helper 経由の逆参照、別 Store の注入 |
| I2 表示・検索・保存・CLI が移設で欠落、重複、順序逆転、別セッションの属性混入を起こさない | ring の折返し、検索の二つの順序、Welcome の同期通知、保持とリセットの違い、表示保留中の自動保存 |
| I3 server の旧試行の完了が次の試行を上書きせず、終了で受理済み記録を失わない | 送信中の Welcome、再選択後の失敗、切断後の遅着、Close と配送の競合、writer 異常時の後始末 |
| I4 既存検査を消さない | assembly 移動、namespace・Theory 行の変更、slnf 漏れ、CI の exit 0 での早期終了 |

成立条件 S1 は Core 単独で保持・検索と通信契約・状態更新・8 経路の振分けを実行できること。S2 は実 App の同じ配線で接続、再接続、検索・表示・出力、終了の既存結果を得ること。未確認は DS-R1 移設後の実行。全競合順の網羅は主張しない。

### 受け入れ条件

各行の新規検査名は §5 の必須 filter に含める。従来の UI は非同期のため、全中間描画と保存件数を等置しない。

| 条件 | 入力・観測と失敗例 |
|---|---|
| AC1 I1/I4/S1 | Core 単体 build、Core.Tests、DebugStudio.Linux.slnf、Windows solution が成立。実 project 参照と推移先、Compile Link、XAML、IVT、完全差分を照合。Client のビルドは必要。Core が使える Client 型は DebugSocketConnectionState、DebugSocketConnectionSnapshot、DebugSocketClientOptions のみ。他の Client 型の使用、Core → App/Export/Server/WPF や残った旧定義、検査 1 件の消失でも不可 |
| AC2 I2/S1 | LogRouteTests で容量 2 に A,B,C を順に投入。各回 Changed の後に同一 LatestRecord が 1 回届き、累計 3、保持・空 QueryLogs は B,C、LogQueryService は C,B。A は Information で本文 Beta、B は Warning で Beta、C は Warning で Gamma。他の検索対象には Beta を含めない。LogQueryService.Query の Kind=Warning、SearchText=`" bEtA "` は A,B 保持時も B,C 保持時も B だけを返す（前者で Kind、後者で本文の欠落を検出）。無一致なら空。LogStore.QueryLogs の TextSearchPattern=`" bEtA "` は前後の空白を除かず 0 件。表示文字列・タグ、既存フィルタ例も維持 |
| AC3 I2/I3/S1 | SessionRouteTests で Welcome 前・非対応の CommandResult は更新も発行も 0、対応時は Pending → 対応結果 → 通知。Welcome は交渉更新 → 同じ envelope の属性反映 → 外部通知の順を各 callback 内で確認。属性反映が投げた時は交渉済み、外部通知 0、同じ例外を伝播。Telemetry と ServiceStatus も保持後に各 1 回通知。GetRetainedSnapshot の要素を変更後、GetTelemetrySnapshot と GetServiceStatusSnapshot を読み直し、元値を確認 |
| AC4 I2/I3/S1 | InspectionRouteTests で snapshot → 不一致 base の delta → 選択ノードを消す正しい delta。無効時は保持不変、有効時は選択解除。Inspector の別 target・古い正 revision は表示を戻さない。Store が無視しても router の delta/detail 通知自体は各入力 1 回。A 開始の Changed で一度だけ同 ID の B を開始し、A の送信失敗を反映しても B が Pending のまま、B の失敗で初めて Faulted。別 ID、既に完了した文書も旧失敗では不変 |
| AC5a I2/I3/S1 | Core.Tests の SessionTransitionTests で server の Hello 完了より先の Welcome（schema 1 採用・範囲外拒否）を遅い成功・失敗が覆さない。試行を切り替えた後に旧送信を完了させ、同期操作が更新を拒否して新交渉の値・通知数が不変なことも見る。現試行の Welcome 前の失敗は NegotiationFaulted、要求済み取消しは再送出し状態不変。legacy は従来通り Welcome 後でも送信成功で Negotiating、失敗・取消しで NegotiationFaulted。Disconnected/Faulted で ApplyConnectionState を呼んだ直後、pending command と問い合わせ、交渉が終わり、階層が残る。再接続前は階層・Inspector・Telemetry・Command の順に初期化し交渉を開始、ログは維持。Connecting では切断扱いしない。App の属性履歴は AC6 で確認 |
| AC5b I2/I3/S2 | App.Tests の SessionNotificationOrderTests。各例で実 SessionService と同じ Store 一式を配線し、交渉済み、コマンドと Inspector が各 1 件 Pending、階層ありの事前状態を確認。fake ISessionTransport から Disconnected、Faulted を別々に発火。SessionService.ConnectionStateChanged の同期 callback 内で同じ状態の通知が 1 回、該当 command は Disconnected で PendingCount=0、Inspector は Faulted、交渉は Disconnected で権限なし、階層は不変と確認。通知後だけの検査は不可。Connecting では通知時も事前状態を維持 |
| AC6 I1/I2/S2 | App の生成箇所と引数を全消費者まで追い、各 Store が 1 個と確認。SharedStoreTests で本番組立から 2 セッション別 ID・属性、異なるログ・Telemetry を流し、旧 ID の属性が残ること、新 ID の表示・明示出力・自動保存の対応、CLI と GUI の選択分離を検査。別 Store で空、二重保存、表示保留で受信停止なら失敗 |
| AC7 I3/S2 | §5 の実 App テストで通常起動と自動待受、切断・再接続、古い送信と描画の遅着、受理中の終了、保存・購読解除失敗を区別。締切後の新規受付なし、受理済みは保存キュー引渡し後に購読解除、正常時 flush、失敗時も他の解放を各 1 回試みる。終了後の再描画・二重解放は不可 |

分割判断。データの移動と通信の変更は独立して壊れ得るので §4 の順にビルド可能な単位で分ける。判定は一つ。Inspector と交渉の internal 更新を呼ぶリセット・通信があり、別々の完成形にすると移行専用 API が残る。各段で失敗したらその段を戻し、途中を R1 完了としない。§1 の対象外は各所有段階へ送る。全 AC の一次証拠が揃い反証なしなら GO で停止。欠落・違反は NO-GO。例外承認・決定記録・未決事項なし。

## 3. 責務マップ

tools/DebugStudio/src の DebugStudio.App/Core から DebugStudio.Core の同名ディレクトリへ。数字は base 行数、移動元は全削除、移動先は 0 から同数程度（差は import・コメント ±5、別記を除く）。既存 public 型は namespace の App を外す。新規ファイルの増加は単位ごとの移動であり、別の責務を足さない。

| ファイル（.cs を省略） | 境界、所有・寿命、テスト |
|---|---|
| Models/LogRecord 155、LogFilterCriteria 234、LogSearchResult 48、CommandDispatchState 18、Formatting/DebugStudioTextFormatter 227、DebugTelemetryTagFormatter 86 | 値と純粋整形。formatter が command 状態とタグも使うため同時移動。入出力値の寿命。AC2 |
| Stores/LogStore 365、LogStoreSnapshot 19、Services/LogQueryOptions 16、LogQueryService 72 | App 所有、既存 Dispose と容量 2048 維持。保持・抽出・カテゴリは同じ ring の読み口で、今回分離するとロック範囲が変わるため維持。AC2 |
| Models/HierarchyNodeRecord 70、InspectorDocumentRecord 92、InspectorPropertyRecord 43、InspectorSectionRecord 38、CommandDispatchRecord 23 | Contracts から作る保持値。出力専用の HierarchyExportRecord、InspectorExportRecord は App に残す。AC3/4 |
| Stores/HierarchyStore 189、InspectorStore 215 (+8)、CommandStore 306、CapabilityStateStore 163、同順の StoreSnapshot（Capability は CapabilityStateSnapshot）14/19/18/20、HierarchyRetainedSnapshot 14、InspectorRetainedSnapshot 13 | App 寿命、値は各更新時。差分・選択、問い合わせ、期限・相関、交渉を各 Store 内で完結。Command の結果・期限・切断は同じ pending 索引への排他的更新なので分けない。AC3〜5 |
| Services/SessionResetPolicy 57 (+10)、SessionMessageRouter 124、ISessionTransport 40 | App が一度組立。接続状態→Store 遷移、受信→更新→通知、通信契約を別に保つ。Client 公開型は接続型のみ。AC3〜5 |
| Core 側 Services/CapabilityHandshakeService 64、SessionCapabilityCoordinator 67 (+5) | 接続元ごとの Hello 生成と交渉。App 所有、server 用 public overload の delegate は呼出し中だけ。AC5 |
| Core 側 Services/InspectorQueryCompletion 0→約30 | App が要求ごとに public Begin で取得し送信完了まで保持、public Fail で自分の文書だけを失敗にできる。Store の無条件更新を公開せず単独検査する。AC4 |
| App 側 Services/SessionService 329 (−5)、InspectorQueryService 99、Composition/AppCompositionRoot 375 | 具象 server の試行管理、送信と終了、組立を維持。既存の接続・購読・転送は同じ facade の購読寿命で、変更は判断の委譲のみ。組立は唯一の注入点のまま。AC6/7 |
| DebugStudio.Core.csproj、App と全 tests の利用元、.github/workflows/debugstudio.yml | Client 参照 1 行、import・型名・引数のみ、CI の件数。§4 の一覧で規模を補足。AC1 |

## 4. 実装計画

1. ログ関連一式と CommandDispatchState を移す。次に階層・コマンド保持を移す。各段で利用側と純粋テストを同時更新。複数の段にまたがる ServiceSafetyTests は検索の移動時に import を更新し、Hello も移した段でクラスごと移す。旧 namespace に転送型を残さない。既存の App.Core.Models / Formatting / Services / Stores には残留型があり、import の一括置換をしない。
2. Inspector、Capability と通信を同じ段で移す。Core に Client への ProjectReference を 1 本追加（ISessionTransport の State、Snapshot、Options のため）。Client は Contracts のみ参照。ISessionTransport の未使用 App.Models import を除く。SessionResetPolicy に public ApplyConnectionState(DebugSocketConnectionSnapshot) を追加し Disconnected/Faulted の時だけ MarkDisconnected。App は転送の直前に呼ぶ。接続開始は DisplayResetting → ResetForConnect → 接続 → Hello のまま。
3. 同段で Services/CapabilityHandshakeService 64 と SessionCapabilityCoordinator 67 (+5) を Core に移す。App の名前を送る Hello の wire 値と instance ID 寿命を変えない。legacy の公開経路は送信例外を従来通り fault にする。server 用 overload は試行を閉じ込めた送信 Func<CapabilityHandshakeHelloEnvelopeV1,CancellationToken,Task> と同期の Action<Action>（App が同じ attempt で ApplyWhileCurrent を呼ぶ）と token を受ける。現在の取消しは再送出、他の失敗は message。更新はこの同期操作内だけで internal CompleteHelloIfPending。判定と更新を分離しない。
4. InspectorStore.FailPending は internal のまま。Core の新規 Services/InspectorQueryCompletion.cs（0→約30、単一要求の失敗判定）に Begin(InspectorStore, id, name, type) を置く。Store に internal BeginQuery の out InspectorDocumentRecord 付き overload を置く。CreatePending した参照を out に固定してから UpdateDocument に渡す。既存 public BeginQuery は out を捨てて同じ実装へ委譲。Begin はこの参照と Store を保持した要求単位の sealed 型（private constructor）を返す。Changed 後に GetDocument で取り直さない。Fail(detail) はその参照付きで FailPending。App の InspectorQueryService は既存の ApplyWhileCurrent 内で Begin、失敗時も同じ試行内で Fail。未接続・非対応・無効 ID、送信、finally の SendEnded は動かさない。切断時のみ ResetPolicy が文書指定なしで失敗させる。
5. Router の末尾引数は必須の Action<CapabilityHandshakeWelcomeEnvelopeV1>（null は構築時拒否）。App が同一 TelemetrySessionAttributesStore.ApplyWelcome を渡す。空 SessionId、同 ID 更新、FIFO、保持量 256 の 3 定義は不変。通知用 event に置換せず同期呼出し、失敗時の続行なし。App の SessionService、SessionReceiveAdmission、具象 transport は同じ Gate・Attempt を使い続ける。legacy と server の分岐、CLI、送信、購読解除、UI dispatcher、保存開始・終了は App のまま。Core に試行の複製、具象キャスト、I/O、時限処理を増やさない。
6. tests 全体を型名と旧 namespace で再検索。下表のほか target-typed new、reflection 文字列、global using も確認。App.Tests の Stores/{LogStoreTests 272、LogStoreFilteringTests 418（内部 enum 含む）、CapabilityStateStoreTests 392}、HierarchyInspectorStoreTests 204、DebugTelemetryTagFormatterTests 30、ServiceSafetyTests 490（検索と Hello の 21 件）を Core.Tests へ同じ相対位置で移す。テスト名・データ・期待を維持し namespace の App.Tests だけ Core.Tests にする。CommandCorrelationTests 316 は先頭の CommandStore_ 5 件（Pending・成功・Orphaned・TimedOut・Disconnected）だけを Core.Tests/Stores/CommandStoreTests.cs（0→約105）へ移す。メソッド名と期待を維持し、送信・VM・fake を含む残りは App.Tests（約−97 行）に残す。新規 Core.Tests の AC2〜5 の各クラス 0→約100〜180、App.Tests/SessionNotificationOrderTests 0→約120、App.Tests/SharedStoreTests 0→約180。各々一経路の fixture。fake は各テスト内、WPF の支援は App.Tests に限定。
7. Phase B で各移動と同じ差分に tools/DebugStudio/README.md（89 行、±10）の現況・参照・テスト所属の更新を含める。特に SessionResetPolicy 2 本、SessionMessageRouter 3 本、CapabilityStateStore 1 本のリンクを src/DebugStudio.App/Core/ から src/DebugStudio.Core/ へ変更。移動と文書を Git に登録後、push 前に repo 直下で pwsh tools/docs-audit.ps1 を通す。
8. #437 統合後の MainWindow は Wpf.Shell。AC6・7 では本番の AppCompositionRoot を通し、Harness の解放検査は typeof(AppCompositionRoot).Assembly を基準に保つ。App 逆参照、内部型の外部公開、試行や解放の所有変更、予定外の依存・公開面・状態が必要なら B を止め A の新 revision へ戻す。

### 利用元の規模

移す 30 ファイルの型名が現れる利用元（.cs 省略、現在行数）。別記以外は各 ±5 行、SessionService は ±10 行。既存の責務・寿命は変えず、500 行を超えても参照の更新だけなら分割しない。移すテストは上記を優先する。Core.csproj は 12 行に参照 1 行追加、debugstudio.yml は 151 行の件数更新のみ。

| 場所 | ファイルと行数 |
|---|---|
| src/DebugStudio.App/Core/Composition | AppCompositionRoot 375 |
| src/DebugStudio.App/Core/Services | CliReadService 126、CommandService 51、DebugStudioCliControlService 435、DebugStudioClientSessionTransport 85、DebugStudioServerSessionTransport 431、HierarchyExportService 84、InspectorExportService 116、InspectorQueryService 99、LogExportService 83、LogPersistenceService 35、LogRecordExportMapper 58、SessionService 329、TelemetryPersistenceService 57、TelemetryRecordExportMapper 257、TransportCommandSender 114 |
| src/DebugStudio.App/Features/Commands | CommandWindowViewModel 354 |
| src/DebugStudio.App/Features/Hierarchy | HierarchyNodeItemViewModel 43、HierarchyViewModel 267 |
| src/DebugStudio.App/Features/Inspector | InspectorPropertyItemViewModel 60、InspectorViewModel 225 |
| src/DebugStudio.App/Features/Logcat | LogFilterState 228、LogSelectionState 211、LogViewerListItemViewModel 115、LogViewerViewModel 524 |
| src/DebugStudio.App/Features/Session | SessionSummaryViewModel 275、SessionWindowViewModel 406 |
| src/DebugStudio.App/Features/Telemetry | TelemetryWindowViewModel 504 |
| tests/DebugStudio.App.Tests | CliControlLifetimeTests 176、CliControlPlaneRoundtripTests 427、CliReadServiceTests 193、CommandCorrelationTests 316、CorrelationExportMapperTests 294、DebugStudioWindowHarness 539、DebugTelemetryTagFormatterTests 30、DisplayedViewTests 408、HierarchyInspectorStoreTests 204、LogPersistenceServiceTests 137、NotificationIsolationTests 647、ServerInversionVerticalSliceTests 307、ServiceSafetyTests 490、ShellCompositionTests 373、ShutdownOverlapTests 774、TelemetryPersistenceServiceTests 308、TelemetrySessionIntegrationTests 140 |
| tests/DebugStudio.App.Tests/Features/Logcat | LogViewerViewModelTests 466 |
| tests/DebugStudio.App.Tests/Features/Telemetry | TelemetryWindowViewModelTests 352 |
| tests/DebugStudio.App.Tests/Services | HierarchyExportServiceTests 113、InspectorExportServiceTests 125、LogExportServiceTests 150 |
| tests/DebugStudio.App.Tests/Stores | CapabilityStateStoreTests 392、LogStoreFilteringTests 418、LogStoreTests 272 |

## 5. テストとレビュー計画

- B は tools/DebugStudio で dotnet build src/DebugStudio.Core -c Release、dotnet test DebugStudio.Linux.slnf -c Release。Windows .NET 8 の対話可能な STA・loopback で dotnet test DebugStudio.sln -c Release -m:1 --filter "FullyQualifiedName~Store|FullyQualifiedName~Route|FullyQualifiedName~Session|FullyQualifiedName~LogQuery" を差し戻しの起点に、変更した型を使う検査を追加。docs-audit、contract-audit、solution と slnf の所属、path 予算も確認。Task.Delay / Thread.Sleep 禁止。同期点と注入時計を使う。
- 判定 C は実装と別 session、全 AC 手元必須。Windows 上で固定 base と候補を別々に同一 SDK・カルチャ・入力で順に実行。各 checkout で dotnet test DebugStudio.sln -c Release -m:1 --blame --blame-hang-timeout 120s --blame-hang-dump-type none --logger "trx;LogFilePrefix=debugstudio" --results-directory <版ごとの空ディレクトリ>。移動前後の全名照合が AC1 のためこの solution 全件が必須。候補の dotnet test tests/DebugStudio.Core.Tests -c Release と Core build、Linux .NET 8 での dotnet test DebugStudio.Linux.slnf -c Release も判定 C 担当が実行し、テストは別出力先に同じ TRX 指定で保存する。各終了 0、全件 Passed。Windows 全件の各テスト project の TRX が 1 本、全結果の class・method・case 表示名の多重集合を突合し、§4 手順 6 の全体移動 6 クラスは所属と namespace の App.Tests を Core.Tests に、CommandCorrelationTests.CommandStore_ の 5 件だけは DebugStudio.Core.Tests.Stores.CommandStoreTests に読み替える。元と移動先の二重計上も不可。追加分を列記。固定 base の CI 期待値 7 本・755 件を実測と照合し、新規分を含む全件成功数に CI の MIN_EXPECTED_TESTS を合わせる。EXPECTED_TEST_PROJECTS は実本数、手元は常に直列。CI も -m:1 を維持。CI の成功だけを代用しない。
- AC2〜5a は Core.Tests、AC5b は App.Tests で fake transport と同期 callback を使用。旧版には新規型がないので §2 の順序と値を期待として直接検査。AC6 は DebugStudioWindowHarness.OpenAsync、AttachAsync、既存 CLI 読み口と一時出力を使う。テスト内で各 ID と payload を固定し受信通知・Dispatcher 処理・writer 完了を待つ。既存の Log/TelemetryPersistenceServiceTests、各 ExportServiceTests、TelemetrySessionIntegrationTests、CliReadServiceTests、CommandCorrelationTests、DisplayedViewTests を両版で同じ入力・期待のまま通す。SharedStoreTests は別の比較用 checkout で base にテストだけを適用し、候補と同じ操作を実行する。適用差分は import・型名だけに制限し、両版のソース差分と出力を残す。全件照合用の base は変更しない。比較用は上記コマンドに --filter FullyQualifiedName~SharedStoreTests を付ける。表示順・選択 ID・保持 ID・出力行の順と値を比較。生成時刻、絶対パス、乱数 ID は入力との対応で比較。画像・目視は不要。
- AC6 の対照は WelcomeAsync で old → current とつなぎ、各回に異なる本文のログとその接続の SessionId の Telemetry を 1 件ずつ投入。再接続後さらに old を SessionId に持つ別名の Telemetry を送り、EndTimestampUtcTicks をミリ秒単位で単調増加する固定値にする。表示の収束後に本番 VM の出力サービスで一時 NDJSON に明示出力。無条件 QueryLogs 経由のログは両件を受信順、Telemetry はリセット後の 2 件を時刻順、属性はそれぞれ current-build、old-build。自動保存は終了後に全ファイル合算でログ 2・Telemetry 3 件を各 1 回照合する。GUI で階層ノードを選んで CLI の ReadHierarchyAsync の前後で選択と応答を比較する。fixture は既存の Harness の SendAsync・FieldOf、実 Store、セッションイベントを使い、製品の公開面を増やさない。
- AC7 は AutoListenTests、SessionReceiveAdmissionTests、ServerInversionVerticalSliceTests、ShutdownOverlapTests、ControlLifetimeTests、NotificationIsolationTests、AppStartupFailureTests。Windows 既存経路を再利用。新規 fixture の疎通は B で最初に確認、支援不足は test 内で補い、製品への口の追加が必要なら A に戻す。未観測は成功に数えない。
- 判定 C の初回予算案は Windows 全件各 10 分、Core build と単体計 3 分、Linux 5 分、比較用 fixture 各 3 分、計 34 分、各 1 回。実装分・直近実測を含め flow の上限規則で再計算。両 SHA、環境・コマンド、終了、TRX、比較した原出力と差分、構造照合を Windows ローカルの Evidence に固定し監査へ。高コスト証拠・誤実装 patch・専用照合 script・別動作確認はなし（offline テストと直接照合）。T2 は流さない。発見 C と独立レビューの後に判定、別の未関与 session が証拠監査。

## 5.1 A2 と A3

主担当と A2 は Codex（GPT-6）、履歴を共有しない別 session で所見を隔離。同系列による共通の盲点は残る。初回 A2 の固定 checkout は 2927a88ada5c26f182d0a8eb0eded1eca84d8683、clean detached。C′ は本計画・実装・判定に未関与の新規担当を確保する。

- 目的レビュー（原文 SHA-256 `6e52e0ba58892536d5942cd826dbb359017be013ce835f6d2801690fe1a589c3`）。画面・保存先なしでの検査、受信結果の共有、既存の操作と結果の維持を採用（AC1〜7）。再同期・追加設定・個別の再解釈・汎用拡張は不要との指摘も採用。UC と配線に追加しない。
- 代替構成（A0 SHA-256 `e103ef32f70ccf7b10ee86e50fabc10cd2bbe687bb96d587b33cb81dd8a4fa6a`）。App の窓口と単一の受信制御を残し、Core へ状態判断を渡す案を採用。具象 server と共有する排他を分けると Close と受信の先後が崩れる。同期の属性反映、試行に束縛した送信、内部更新の非公開も同じ理由で維持。旧 Hello の遅着を AC5 と実 App の両方で確認する。
- アーキテクチャゲート（A1 SHA-256 `8612aa7ff5f5577e60e6361c0220db9e4fa965aebbab30bfdf1cd1aaf868f996`）。次の通り採否を統合した。
  - 採用。通知中の再入で A が B の pending を取り直せるため、§4 の手順 4 と AC4 を修正。既存の送信失敗が別要求に及ぶ場合だけ挙動を正し、同じ対象の protocol 応答の識別方式は変えない。
  - 採用。legacy は試行判定がない。遅着防止を server に限定し、legacy は現在の結果を別に観測する（I3、AC5）。
  - 採用。交渉担当を Core に統一し、公開する操作と所有期間を §3・4 に明記。内部型の単純公開を避ける。
  - 属性の異なる Welcome での照合を採用。AttachAsync の補助を新設する案は不採用。固定 base の WelcomeAsync は ID から 5 属性を作るので既存の引数だけで識別できる。AC6 に旧 ID の再利用を明記した。
  - 採用。CI の件数だけで脱落を検出できないため全名照合を維持し、直列指定の有無と Linux の実行主体・費用を訂正した。
- アーキテクチャ担当が改訂版（SHA-256 `83b9a477ebbe79472bef191321119e0890603395889c248b8a15fac8916adf6b`）の §2〜5 の差分を再確認し、前回の阻害は全て解消、新たな阻害なし。静的確認のみ。保留なし。目的・利用者は原文のまま。revision 1 時点では外部レビュー・凍結は未実施。


### 外部計画レビュー 1 巡目の採否（revision 2）

[対象 94ff2088 のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/439#pullrequestreview-6589203541) の 6 件を採用。保留なし。

1. #437 のマージを確認し §0 の base、配線、規模、CI を更新。Shell 移設で解放検査の assembly が変わった。
2. Phase D まで待つと移動元へのリンクが切れるため §4 手順 7 を追加。
3. 通知順を決めるのは App。AC5 を Core の遷移と App の通知中の検査に分離。
4. 空白を除くのは LogQueryService だけ。AC2 で API ごとの期待と片方の条件を落とすと失敗する入力を指定。
5. 画面を要しない 21 件と 5 件を Core で実行し、移動を §5 の照合に含める。
6. Client のビルド依存と型の使用を I1・AC1 で区別。通信実装の持込みを防ぐ。

目的・利用者と責務分割は変わらず、目的・代替構成の再レビューは不要。基準版と検査の所属が変わるため、A2 アーキテクチャ担当が §0 の clean detached base と改訂案（SHA-256 `be1212434ea699af438d343b7139955b604d11ae0169faecb19297a94a44c792`）で §1〜5 の差分を静的に再確認。配線、AC1・2・5〜7、テスト移動と照合に新たな阻害なし。確認時の補足を受け、ServiceSafetyTests の移動順を §4 に明記。

### 外部計画レビュー 2 巡目の結果（revision 2）

[第 2 巡](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/439#pullrequestreview-6589227652) は `d23f98e009fc9c3ee76eba7b501e41b4d82d6c21` を対象に、前巡の 6 件と計画書の修正差分を静的に確認した。6 件とも解消し、新たな阻害指摘・追加の修正要求はなく、外部計画レビューは完了した。設計・受け入れ条件は変更せず、revision 2 を凍結判断の対象とした。[記録差分の追加確認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/439#pullrequestreview-6589243816) でも指摘なし。owner の承認は §0 に記録した。ビルド・テストは未実施。

## 6. 実装と動作確認

- B 担当は Codex（GPT-6）、Windows 残務の B 担当は Claude（Opus 5.6）。§4 の 30 ファイルを Core に移設。App の同一試行内で Hello 完了を適用し、Inspector は通知前に確保した要求文書だけを失敗にする。Welcome は交渉更新後に App の属性反映を同期実行する。接続状態の反映は外部通知より前。具象通信・受理境界・表示・保存・終了の所有は変更なし。
- AppCompositionRoot の 7 Store 各 1 個から reset、router、送信、CLI、各 VM、出力、自動保存まで追跡。Core → Client / Contracts、Client → Contracts を確認。Core から利用する Client 型は §2 の 3 型のみ。旧定義・XAML・Compile Link・friend の追加なし。solution 17、Linux 12 project の所属を確認。README の 6 リンクと説明を更新。
- 既存 6 クラスと CommandStore 5 件を移設。ソースで本体とテスト属性の維持を照合。LogRoute、SessionRoute、InspectionRoute、SessionTransition に計 20 件、SessionNotificationOrder に 3 件、SharedStore に 1 件、ShutdownOverlap に 1 件を追加。CI は 7 本、755 + 25 = 780 件、直列を維持。
- Linux で失敗していた Export.Tests の 2 件（ElasticArtifactLayoutTests と ElasticFilebeatConfigWriterTests の各 1 件）を、テストだけ直した。Windows の期待 literal、assert の件数と対象は不変で、Windows 以外では渡した root より後ろの区切りだけを `/` に読み替える（新規 HostPathExpectation.cs、Export.Tests 内だけ）。

### 例外承認と決定記録

- A3 後の例外承認（owner、2027-01-02）: Windows の期待と既存の検査内容を維持したまま、OS ごとのパス区切りに対応するテスト修正を今回の作業範囲に含める。製品仕様と受け入れ条件の変更は承認していない。
- 決定（B 担当、適用 head は `8188d227459e2f853ba5cfbc0ff6474ca57a260b`）: 上の修正は B 適応とし、revision 2 のままとする。凍結済みの AC1 と §5 が求める Linux 全件成功を満たすための修正で、所有者・公開面・依存・製品コード・条件を変えない。
- 2 件は既存の問題で、今回の退行ではないと判断した。固定 base と移設の commit で Export と Export.Tests の tree が一致し、両 project は Core を参照しない。Cloud の B 担当は固定 base でも同じ 2 件が同じ行で失敗すると確認した。既知の失敗としての受容はせず、修正した。

### B の検査

対象は全て `8188d227459e2f853ba5cfbc0ff6474ca57a260b`、clean、Release。失敗・skip・再実行は 0。

| 環境 | 検査 | 結果 |
|---|---|---|
| Windows、SDK 8.0.428、ja-JP | Core 単体 build | 成功、警告 0 |
| 同上、直列 | solution の起点 filter | 168/168 |
| 同上、直列 | App.Tests / Core.Tests / Export.Tests の全体 | 290/290、114/114、134/134 |
| Linux（Ubuntu 24.04）、SDK 8.0.134 | DebugStudio.Linux.slnf | 475/475 |

- App.Tests の TRX で SharedStoreTests 1 件と AC7 の 7 クラス 59 件の Passed を確認した。Linux は件数の記録だけで TRX は取得していない。
- contract-audit 違反 0（path 予算を含む）。docs-audit 違反 0、警告 9。git diff --check 成功。solution 17、slnf 12 で、差は net8.0-windows の 5 project。
- 未実施は §5 の判定 C の検査（固定 base と候補の Windows 全件と全名照合、比較用 checkout、判定用の Core 単体と Linux）。

### 差し戻し 1 巡目の修正

対象は `6f95b93b385f44ee5a3f0e9c6a5a676e047c5240`（1 commit）。製品コードの変更は注釈 1 行だけで、製品の挙動、公開面、テスト件数は不変。

- SharedStoreTests（AC6）: 階層を 3 ノードにし、GUI で先頭でも末尾でもないノードを選ぶ。CLI の応答の全ノードの ID と順序、読取り後の GUI の選択、Store の選択を別々に照合する。
- SessionTransitionTests（AC5a）: ServerWelcomeWinsOverLateHello の 4 ケースの中で、空の SessionId と値のある SessionId の両方について、遅い成功・失敗の後の snapshot と通知数の不変を見る。
- 注釈: SessionService の切断判定の説明を SessionResetPolicy の現状に合わせた。CI の件数の経緯に 755 → 779 の内訳を足した。
- 決定（B 担当）: 凍結済みの AC5a・AC6 をテストで確かめるための修正で、条件・所有者・公開面・依存を変えないため、B 適応とし revision 2 のままとする。
- 検査（Windows、SDK 8.0.428、Release、直列、clean）: Core.Tests 114/114、App.Tests 290/290、失敗・skip・再実行は 0。contract-audit 違反 0、docs-audit 違反 0・警告 9、git diff --check 成功。solution の起点 filter は省略した。一致するテストのうち App と Core は全体の実行に含まれ、Cli と Export は変更した file を参照しない。
- 製品コードに誤りを作業ツリーだけで 1 つずつ入れ、上の 2 クラスが失敗する事を各 1 回確かめて元へ戻した。入れた誤りは、Hello 完了の条件から交渉状態の判定を外す物と、CLI の階層の読取りで先頭ノードを選ぶ物。
- この head の Linux 実行と、固定 base に SharedStoreTests を適用した実行は未実施。

### 差し戻し 2 回目の修正

対象は `412ac8b3e957fefa74da9c921bab71ce0372ba71`（1 commit）。テストと CI の件数だけで、製品コードの変更はない。

- SharedStoreTests（AC6）: 再接続後の接続の識別表示を全文一致で照合する。接続先の名前にも同じ値が入るため、部分一致では SessionId の欄を確かめられなかった。
- ShutdownOverlapTests（AC7）: UnsubscribeFailureStillTriesEveryOtherReleaseOnce を 1 件追加。実 App の組立で、CommandWindowViewModel が CommandStore の購読を解除する行だけを失敗させる。その時も 6 画面の表示停止、CLI、自動待受、ログとテレメトリーの保存、session、共有の所有物の解放がそれぞれ 1 回だけ試みられ、終了中にもう一度 Close しても増えない事を数える。受理済みの記録の保存、両接続の終了、全画面の表示停止も見る。
- 回数は、DebugStudioWindowHarness が所有物を数えてから元へ渡す包みに置き換えて取る。製品への口の追加と可視性の変更はない。既存の ReleaseFailuresDoNotSkipTheRemainingRelease は不変。
- CI の最低件数を 780 にし、件数の経緯を合わせた。
- 決定（B 担当）: 凍結済みの AC6・AC7 をテストで確かめるための修正で、条件・所有者・公開面・依存を変えないため、B 適応とし revision 2 のままとする。
- 検査（Windows、SDK 8.0.428、Release、直列、clean）: App.Tests 291/291、失敗・skip・再実行は 0。変えた 2 件だけの実行を続けて 5 回行い、全て 2/2。contract-audit 違反 0、docs-audit 違反 0・警告 9、git diff --check 成功。Core.Tests は、製品コードにも Core.Tests にも変更が無いため省略した。
- 製品コードに誤りを作業ツリーだけで 1 つずつ入れ、上の検査が失敗する事を各 1 回確かめて元へ戻した。入れた誤りは、識別表示の SessionId を n/a に固定する物、最初の失敗で残りの表示停止を止める物、自動待受を 2 回解放する物。
- この head の Linux 実行と、固定 base に SharedStoreTests を適用した実行は未実施。

### 差し戻し 3 回目の修正

対象は `82c0920e997f74afd9d18946701cf862d7332459`（1 commit）。テストだけで、製品コードと CI の変更はない。件数は 780 のまま。

- SharedStoreTests（AC6）: このテストの中で Welcome を送り、接続先の名前と SessionId に別の値を使う。識別表示は全文一致で照合する。属性、受信順、保存される値の期待は不変。
- ShutdownOverlapTests（AC7）: UnsubscribeFailureStillTriesEveryOtherReleaseOnce で、終了処理が独立に試みる解放を名前ごとに数える。対象は画面の表示停止 6 件、DisplayResetting の購読解除 5 件、CLI、自動待受、ログとテレメトリーの保存、session、共有の所有物、transport の切断と解放。画面の 11 件は登録から求めた一覧と照合する。transport の切断は自動待受と終了処理から 1 回ずつで、計 2 回を期待する。
- session の解放は DisplayResetting を空にするため、その解放を止めている間に購読が残っていない事を見る。
- 数えるための置き換えは DebugStudioWindowHarness の中だけで行い、製品への口の追加と可視性の変更はない。
- 決定（B 担当）: 凍結済みの AC6・AC7 をテストで確かめるための修正で、条件・所有者・公開面・依存を変えないため、B 適応とし revision 2 のままとする。
- 検査（Windows、SDK 8.0.428、Release、直列、clean）: App.Tests 291/291、失敗・skip・再実行は 0。変えた 2 件だけの実行を続けて 5 回行い、全て 2/2。contract-audit 違反 0、docs-audit 違反 0・警告 9、git diff --check 成功。Core.Tests は、製品コードにも Core.Tests にも変更が無いため省略した。
- SharedStoreTests を固定 base の source の写しに当て、using 1 行の namespace の差だけで compile でき、1/1 で成功した。適用できる事の確認で、判定 C の比較の代わりではない。
- 製品コードに誤りを作業ツリーだけで 1 つずつ入れ、上の検査が失敗する事を各 1 回確かめて元へ戻した。入れた誤りは、Session 欄に接続先の名前を出す物、DisplayResetting の購読解除を 1 画面だけ一覧に載せない物と、載せるが解除しない物、一覧の同じ項目を 2 回呼ぶ物、終了処理からの transport の切断を飛ばす物。
- この head の Linux 実行は未実施。

### 差し戻し 4 回目の修正

対象は `ae76f4d3e51c43c168351797b59d57ad2ac9d335`（1 commit）。終了時の購読解除が 1 つ失敗しても、同じ所有者の残りの解放を各 1 回試みるようにした。

- 製品: App に internal の ReleaseSteps.RunAll を追加し、6 画面の表示停止、LogViewerView の切離し、SessionService、DebugStudioClientSessionTransport の購読解除に使う。渡された手順を順に 1 回ずつ試し、失敗を最後にまとめて投げる。SessionService と client transport は transport の解放へ、ログとテレメトリーの保存は writer の flush へ、解除が失敗しても進む。
- 失敗が無い時の順序、所有者、公開面、依存は不変。Core は変えていない。要求ごとの購読解除は終了時の解放ではないので対象外。
- テスト: ReleaseFailureTests 4 件と、6 画面で先頭の購読解除を失敗させる FailedUnsubscriptionLeavesOnlyItselfInEveryWindow を追加。UnsubscribeFailureStillTriesEveryOtherReleaseOnce は残る購読を完全一致で見る。ReleaseFailuresDoNotSkipTheRemainingRelease の期待は、失敗した画面だけが残すことから、何も残さないことへ強めた。CI の最低件数を 785 にした。
- 決定（B 担当）: 凍結済みの AC7 を満たすための修正で、条件・所有者・公開面・依存を変えないため、B 適応とし revision 2 のままとする。差し戻し 3 回目の時に置いた「数える単位は終了処理の独立した項目」という読みは取り消し、1 つの所有者の中の購読解除にも条件を当てる。
- 検査（Windows、SDK 8.0.428、Release、直列、clean）: App.Tests 296/296、失敗・skip は 0。足した検査と変えた検査の実行を続けて 5 回行い、全て 7/7。contract-audit 違反 0、docs-audit 違反 0・警告 9、git diff --check 成功。Core.Tests は Core に変更が無いため省略した。
- 途中の全体実行で 1 件失敗した（295/296）。trace の stack に Dispose の名前が出る期待が、JIT の最適化で成り立たなくなったため。製品の誤りではなく、期待を外して残留の照合だけにした。
- 製品コードに誤りを 1 種ずつ入れた 5 種で、上の検査が失敗する事を各 1 回確かめた。client transport の解除の失敗だけは専用の検査が無い。
- この head の Linux 実行は未実施。変更した file は Linux の対象 project に含まれない。

### 差し戻し 5 回目の修正

対象は `c242e6c197fe48e3f654d41493e7523aec59d848`（1 commit）。終了経路で、失敗の記録や listener の停止が失敗しても、残りの解放を各 1 回試みるようにした。

- 製品（App だけ）: 終了経路の trace への記録は投げない。CLI の停止は、取消し、Stop、Dispose、受付 loop の待機、取消し元の破棄を各 1 回試みる。server transport の listener は Stop、Dispose の順に各 1 回試みる。最後に待つ解放の失敗も、先の失敗と一緒に投げる（ReleaseSteps.RunAllAsync）。要求ごとの後始末も同じ形にした。
- 失敗が無い時の順序、所有者、公開面、依存は不変。Core、Server、Export は変えていない。
- テスト: 3 件を追加し、CI の最低件数を 788 にした。両 listener の接続の解放を失敗させて address が空く事と、投げる trace listener の下でも残りの解放と保存が済む事を、実 App の組立で見る。
- 決定（B 担当、版 1、この head に適用）: 凍結済みの AC7 を満たすための修正で、条件・所有者・公開面・依存を変えないため、B 適応とし revision 2 のままとする。
- 検査（Windows、SDK 8.0.428、Release、直列、clean）: App.Tests 299/299、失敗・skip は 0。足した検査と変えた検査を続けて 5 回行い、全て 10/10。contract-audit 違反 0、docs-audit 違反 0・警告 9、git diff --check 成功。Core.Tests は Core に変更が無いため省略した。
- 製品コードに誤りを 1 種ずつ入れた 5 種で、上の検査が失敗する事を確かめた。client transport、LogViewerView の切離し、要求ごとの後始末の解除失敗には専用の検査が無い。
- この head の Linux 実行は未実施。変更した file は Linux の対象 project に含まれない。

### 差し戻し 6 回目の修正

対象は `93bc4400d6f26b2086869d81e65b4d1f8479c84a`（1 commit）。起動に失敗した時の回収と、解放と同時に進む listener の開始で残っていた漏れを閉じた。

- App: 診断出力を internal の AppTrace に統一した。trace の失敗も、メッセージの組立ての失敗も外へ出さない。起動失敗の記録がどう失敗しても回収へ進む。SessionWindowViewModel の解放は両方の失敗を伝える。
- Wpf.Shell: 強制終了の時、観測の失敗に関係なく終了の完了を待つ。
- Server: 破棄済みかどうかを lock の中で見る。解放を待っていた StartListening は listener を開かず、解放の後に握手が終わった接続はその場で閉じる。
- 失敗も競合も無い時の順序、所有者、公開面、依存は不変。Core、Export、Client は変えていない。
- テスト: 4 件を追加し、CI の最低件数を 792 にした。
- 決定（B 担当、版 1、この head に適用）: 凍結済みの AC7 を満たすための修正で、条件・所有者・公開面・依存を変えないため、B 適応とし revision 2 のままとする。Server の file は §3 の責務マップに無いが、責務を足さず、既存の lock の範囲を直しただけである。
- 決定（版 1、この head に適用）: CLI の接続で、同じ WebSocket の Dispose が接続の処理と listener の両方から呼ばれる経路は変えない。2 回目の呼出しは .NET の実装が何もせずに戻り、資源の解放は 1 回だけなので、AC7 の二重解放に当たらない。呼出しを 1 回にするには公開面か所有者の変更が要る。後続スライスの入力とする。
- 検査（Windows、SDK 8.0.428、Release、直列、clean）: App.Tests 303/303、Server.Tests 10/10、Wpf.Shell.Tests 14/14、失敗・skip は 0。足した検査と関係する検査を続けて 5 回行い、全て 14/14。contract-audit 違反 0、docs-audit 違反 0・警告 9、git diff --check 成功。
- 製品コードに誤りを入れた 7 種で、上の検査が失敗する事を確かめた。起動失敗の記録は 2 か所が揃って初めて回収が飛ぶので、2 か所を戻した形で確かめた。
- この head の Linux 実行は未実施。Server は Linux の対象 project なので、判定 C で取り直す。

### 差し戻し 7 回目の修正

対象は `f10b10e792ee0deb5aaaf2a983ff20f75928739e`（1 commit、検査の 1 file だけ）。製品コードと検査の件数は変えていない。

- listener の解放と重なる 2 つの検査の待ち方を直した。lock 待ちに入った事を runtime の通知で受け取り、止めてある解放にはそれ自体の時間の上限を置かない。どの経路でも解放を進めて listener を止める。
- 差し戻しの上限（4 巡）を 1 巡超える事は、owner が承認した（2027-01-02）。
- 検査（Windows、SDK 8.0.428、Release、直列、clean）: App.Tests 303/303、対象の class を続けて 5 回行い各 7/7。製品に誤りを入れた 2 種で、狙った検査だけが失敗する事を確かめた。contract-audit 違反 0、docs-audit 違反 0・警告 9、git diff --check 成功。

### 動作確認

対象なし（§5 のとおり）。Unity・Editor コンパイルは対象外。

## 7. 発見 C と判定 C

- 発見 C: 担当は Codex（OpenAI）の毎回新しいセッション。8 巡で、対象は最初の実装から implementation head まで。阻害として挙がった 13 件のうち 9 件を採用して直した。残る 4 件は、根拠を示して別のセッションが確認し、2 件は不採用（CLI の WebSocket の二重 Dispose、握手の待機の取消し）、2 件は後続入力（listener の検査の時間切れの扱いと後始末）とした。未解決の阻害なし。
- 差し戻し: 発見 C 側 5 巡（上限 4 を 1 巡超える事は owner が承認）、C′ 側 3 巡（上限 3）。
- 判定 C 1 回目（`6f95b93b385f44ee5a3f0e9c6a5a676e047c5240`）と 2 回目（`82c0920e997f74afd9d18946701cf862d7332459`）は GO としたが、証拠の監査が不足を見つけたので使わない。
- 判定 C 3 回目: 対象 `f10b10e792ee0deb5aaaf2a983ff20f75928739e`、担当は Claude の、計画・実装・レビューに関わっていないセッション。**GO**。AC1〜AC7、I1〜I4、S1・S2 を全て充足。
  - Windows（SDK 8.0.428、Release、直列）: 固定 base 755/755、候補 792/792、TRX は各 7 本。Core の単独ビルドは警告・エラー 0、Core.Tests 114/114。失敗・skip・再実行は 0。
  - Linux（Ubuntu 24.04、SDK 8.0.134、直列）: 475/475、TRX 5 本。固定 base から失敗していた 2 件も成功。
  - 名前の照合: 脱落 0、移動元の残り 0、追加 37。Linux の 475 件は Windows の同じ 5 project と一致。CI の 7 本・792 件とも一致。
  - 固定 base との比較: 同じ SharedStoreTests が両版で成功し、自動保存と明示出力の 4 file は全 byte 一致。
  - 再利用: 固定 base の全件と比較、Core の単独ビルドとテストは前の head の時の物。その後の変更が入力に届かない事を project 参照と blob で確かめた。
  - 予算の逸脱: 進行役が Linux を判定の担当への依頼と同時に始めたため、起動が予算の記録より約 4 分先になった。上限 5 分に対し実測 52 秒。結果には影響しない。
- 全回帰ゲート: 流さない。

## 8. 独立レビューと証拠の監査

- 独立レビュー: 完了。担当は Claude の、計画・実装に関わっていないセッションで、入力は blind のものだけ。7 巡で阻害 1 件（起動失敗の記録も失敗すると回収へ進まない）を直し、未解決の阻害なし。6 巡目の入力に、進行役の誤りでこの file の差分（前の修正の記録）が混ざった。他の担当の所見と結論は含まれていない。7 巡目の後の変更は検査 1 file だけで、発見 C と証拠の監査が読んだ。
- 証拠の監査: 完了。担当は Codex（OpenAI）の毎回新しいセッション。1 巡目 FAIL（4 件）、2 巡目 FAIL（1 件）、3 巡目は implementation head を対象に **PASS**。取得した入力 1,172 file の hash は全件一致。阻害 0、決定への異議なし。Linux の予算の記録の順序は規則に合わないが、証拠は有効とした。
- 判定と監査の突き合わせ（進行役）: 同じ head で全条件を充足とし、食い違いなし。未解決の阻害、凍結条件の変更、残存リスクの受容はない。後続入力は全体計画 §6 へ移す。
- 見ていない事: 全ての競合順序。LogViewer の View の切離し、CLI の要求ごとの後始末、使っていない client transport の解除の失敗。ElasticArtifactGen のビルド（凍結した command の対象外）。

## 9. 保存と引渡し

- 判定と監査の入力は保存済みで、別の担当が取り出して照合した。所見・判定・この file の最終版は別の bundle に分けて保存する。
- 移す知見: 終了時の解放の動きを現況案内へ、段階の完了と後続入力を全体計画 §0・§1・§2・§4・§6 へ移し、索引を直す。
- task の終了と後始末はマージの後に行う。