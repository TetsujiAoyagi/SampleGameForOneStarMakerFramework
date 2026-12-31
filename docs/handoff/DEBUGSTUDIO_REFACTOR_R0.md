# DS-R0　DebugStudio の Viewer をどこで分けるか

[全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) の最初の判断。現在の呼出しと所有関係を調べ、移設を始める場所と、触れる前に別の設計が必要な場所を区別する。

## 0. 引継ぎ

- type: slice
- status: 判定 C（2 回目）は GO で完了。Phase D 待ち
- branch: `codex/debugstudio-refactor-r0` → `develop`
- implementation base commit: b1a69bc42ad951b4ab057ea510b261486b9b90b9
- implementation head commit: 29031b8a9ccff2a9297239a70f9e6c4bb17817a9
- A3 凍結記録: 2026-12-31（JST）、owner（依頼者）がレビュー対応後の凍結を指示した。対象は revision 4。第 2 巡のレビュー対象 `3099a16b2edf8d6272c234c27db5aad13b0430b3` で前巡の 5 件が解消され、阻害指摘がないことを確認した。凍結版には §5.4 の R4 向け設計入力を含む。
- risk: normal。R0 の変更は設計と現況の記述だけ。プロジェクト参照、コード、所有者を動かさない。
- owner: root（依頼者）。created: 2026-12-31。expires: 2027-03-31 または完了・置換時。
- harvest to: 現況は `tools/DebugStudio/README.md`、未実装の境界と次の作業は全体計画。完了時に上位計画のこの文書へのリンクを外す。
- Phase A の固定入力: PR #411 の状態欄にある Phase A の凍結 commit の本書と全体計画。別配布の snapshot は対象なし。
- B result / evidence bundle: 成果物は Git の固定 head で配布。別配布の B result snapshot は対象なし。判定 C（2 回目）の evidence bundle はローカル固定済み（未昇格）で、別の担当の取得と閲覧を確認した。取得案内は既存の非公開引継ぎ先の `debugstudio-refactor-r0-judgement-c-2`。1 回目の bundle（`debugstudio-refactor-r0-judgement-c-1`）は修正前の head の証拠で、ローカル固定済み（未昇格）、引渡し未完了。C' blind bundle は省略のため未生成。
- 引継ぎ票: 次は Phase D の担当（Windows のローカル環境）。起動指示と PR #411 の状態欄の引継ぎ commit、クリーンな作業ツリーの HEAD を照合する。読むのは既定の §0〜§8。判定 C の証拠を取った head は implementation head 欄の `29031b8a9ccff2a9297239a70f9e6c4bb17817a9` で、その後の commit は本書の記録だけ。この head はローカルの軽量 tag `evidence/debugstudio-refactor-r0/2` で保つ。作業は、証拠の保存・引渡しの確認、harvest、本書の削除、最終 head の CI 確認、owner のマージ承認。harvest では §6 の「後続への入力」と §7 の後続の入力を扱い、索引の「次の作業」と本書へのリンクを更新する。GO は R1 の設計入力が揃ったことだけを表し、R1 の着手は別に判断する。§7 の F1 の修正は済んでおり、未解決の阻害指摘はない。

## 1. 目的と範囲

- 目的: DebugStudio に目的別の Viewer を増やしても、既存の表示・接続・記録を保ち、無関係な機能の変更を増やさずに済むよう、どの責務をどの順で分離できるかを現行コードから判断できるようにする。
- 利用者: DebugStudio の基盤を保守する開発者と、新しい Viewer を追加する開発者。
- 現況: `net8.0-windows` の App だけが WPF を有効にし、テストのうち App.Tests も Windows 対象。画面は 6 枠。CLI に保存ログの読取りがあり、App の受信・保存とは別の入口を持つ。
- 対象外: 機能の追加・移動・改名、API、起動手順、データ形式、接続や破棄の動作変更、CI 改変、Windows / Unity 実行。#409 の判定も変更しない。

| 読者の作業 | 読者が決めることと理由 | 自動導出・既定 |
|---|---|---|
| UC1　移す単位を選ぶ | 設計時に変更したい責務を選ぶ。必要な参照と影響する利用先が変わるため | 対象版は §0。現行の参照先と対象環境は project 定義から読む |
| UC2　Viewer 追加の影響を見積もる | 設計時に利用するデータと既存の配置で足りるかを示す。追加範囲を区別するため | 比較の基準は既存 6 枠。R0 で新しい実行時入力や手動の登録作業は増えない |

## 2. 意思決定と受け入れ境界

**問い**　既存の利用先と終了順を見落とさず、最初の純 .NET の切り出しを DS-R1 の設計に渡せるか。

### 進める最低条件

| ID | 守ること、または成立させること | 崩し得る経路と調べた境界 |
|---|---|---|
| I1 | 現行の依存や観測を将来像と取り違えず、利用先や非公開型を取り落とさない | csproj だけでは Client の friend 指定、App.Tests の非公開メンバー参照、XAML と間接参照が消える。solution、App とテスト、Client / Server の assembly 属性を調査 |
| I2 | 移設案で 6 枠の識別と共有資源の所有を失わず、表示の有無が接続や保存を左右しない | 登録 → XML 復元 → 終了、接続失敗・切断 → 再接続、閉じる操作の再入を追った。画面での実測、例外の全組合せ、全外部利用者は未確認 |
| I3 | R0 の差分から実行時挙動や外部契約が変わらない | 新規プロジェクト、テストの移動、生成物や CI の変更が混ざる経路を全差分で確認する |
| S1 | 最初の移設候補について型、上流、下流、検査の所在、見送る条件が一意に読める | §3 の Store とテストを基準版で照合する |
| S2 | 同じデータ源とドック領域を使う Viewer について、現状の変更箇所と分割後に触らずに済む場所を対比できる | §3 の 6 枠と仮想の追加例で点検する |

### 受け入れ条件と判定

以下は文書と固定したソースの照合。動く製品の合格条件は各移設の計画で決める。

| AC | 対応 | 合格とする観測 | 不合格例 |
|---|---|---|---|
| 1 | I1 | 現況案内から全 7 製品の直接参照、5 テストの対象環境、Linux の対象外、内部型の例へ戻れる | App が Contracts を直接参照と書く、または transport を無条件に Core に移せると書く |
| 2 | I1・I2 | 6 ID を定義、一覧、表示、既定配置、XML 復元の順に照合できる。接続バーと 2 枠の埋込み表示を含む | 6 枠を 6 個の独立した UserControl と扱う。基準版が欠落 ID を補えると書く |
| 3 | I1・I2 | 手動と自動待受で、受信から保存までの 2 段の同期通知、Welcome の属性更新と例外時の到達点、CLI、切断とリセット、Close の責任を追える | Store 更新に成功すれば必ず保存されると書く。切断と接続開始を同一視する。Session VM の最終解放を落とす |
| 4 | S1・I1 | §3 の 3 型と既存テスト、移設で影響する利用先を追える。現在の検査と不足する検査を分ける | clone の既存テストだけで通知・リセット・WPF 結合も確認済みとする |
| 5 | S2・I2 | 既存データの別表示を 1 例当て、現状の変更と提案の変更を区別する。禁止した参照を必要とせず、R4 が旧配置への追加、表示通知の隔離、解放を担うと辿れる | 新 VM を Shell で型判定する。表示側で旧配置の補完や通知の隔離を作り直す。共有値を書き換える |
| 6 | I3 | §4 の許可した文書だけが変わり、現況案内は追跡中の実体へリンクし、文書・契約の監査でエラーなし | 新規 csproj、試作用 XAML、未来の API を現行として公開 |

- 分割判断: 依存と所有の照合は同じ移設判断の両面として一緒に扱う。実際の切り出しと検査の実装は別の失敗原因を持つため R0 から外す。
- 後続の問い: Core の公開面と最初のビルドは R1、CLI と共有する判定は R2、UI 共通部は R3、登録・終了・旧配置と表示通知の隔離は R4、移設の再現性は R5 / R6、自動強制は R7。全体計画の同名の段階が所有する。
- 判定定義・停止: AC1〜6 がすべて成立し反証が無ければ GO。欠落、反例、未確認が残れば NO-GO として該当箇所を戻す。GO は R1 の設計入力が揃ったことだけを表す。次の実装を始めない。
- 未決事項と A3 後の例外承認: いずれもなし。A3 後の決定記録は §6。

## 3. 責務マップと A1 の調査結果

### 現行の境界

以下のパスの起点は [DebugStudio](../../tools/DebugStudio)。`App/` は `src/DebugStudio.App/` の略。各行は基準版の読み取りであり、動作試験の結果を含まない。

| 構成 | 直接の ProjectReference（DebugStudio. を省略） |
|---|---|
| App | Client、Export、Server。Contracts の型は Client 経由でも見える |
| Cli | Client、Contracts、Export |
| Client / ElasticArtifactGen | 順に Contracts / Export |
| Contracts、Server、Export | なし |

[Linux の構成](../../tools/DebugStudio/DebugStudio.Linux.slnf) は App と App.Tests を外し、残る 6 製品と Cli.Tests、Contracts.Tests、Export.Tests、Server.Tests を含む。Server と Server.Tests の csproj は各々同名のフォルダが 2 段ある。App.Tests は App、Export、Server を直接参照する。

- [Client の公開先](../../tools/DebugStudio/src/DebugStudio.Client/Properties/AssemblyInfo.cs) は App と Cli.Tests。`App/Core/Services/DebugStudioServerSessionTransport` は internal の `DebugSocketInboundRouter` を使用する。Server・Export・App から App.Tests へ、Cli から Cli.Tests への friend 指定もある。`ShellCompositionTests` は private フィールドから transport と所有物を調べる。移動時にコンパイルが通ると仮定しない。
- `App/Core/Composition/AppCompositionRoot` は Dispatcher を取得し、Store、受信、保存、6 VM を構築する。現 Core フォルダ全体を .NET ライブラリに移せない。VM への直接参照は App が組み立てる場所へ限定する案とする。
- `App/Features/Shell/MainWindowViewModel` と `ShellLayoutViewModel` は 6 引数を個別に列挙する。[定義](../../tools/DebugStudio/src/DebugStudio.App/Features/Shell/ShellLayoutDefinitions.cs) と [表示](../../tools/DebugStudio/src/DebugStudio.App/Resources/ViewModelTemplates.xaml) は別管理。後者は `App.xaml` から読み込む。

| ID（現行一覧順） | グループ / 順番 | 表示元 | 将来の担当 |
|---|---|---|---|
| session | left-stack / 0 | SessionPanel と MainWindow の接続・状態の Binding | Session |
| logviewer | center-documents / 0（唯一の Document） | LogViewerView。フォルダ名は Logcat | LogViewer |
| hierarchy | left-stack / 1 | 辞書の中の HierarchyViewModel 用テンプレート | Inspection |
| inspector | right-stack / 0 | 辞書の中の InspectorViewModel 用テンプレート | Inspection |
| telemetry | bottom-stack / 0 | TelemetryPanel | Telemetry |
| commands | bottom-stack / 1 | CommandPanel | Commands |

残る 5 枠は Anchorable。`ShellLayoutSerializerService` は XML の ContentId を大文字小文字を区別する集合で比較する。欠落・未知は拒否し、`ShellLayoutCoordinator` が既定配置を作る。正常時は ID に対応する現行 VM を再利用する。集合での一致だけでは XML 内の重複を検出できない。登録時の重複拒否と混同しない。

### 共有物はどこまで生きるか

1. `App.OnStartup` → [CreateMainWindow](../../tools/DebugStudio/src/DebugStudio.App/Core/Composition/AppCompositionRoot.cs)。通常は手動接続、`--listen` は自動待受。CLI の受付開始を先に試み、失敗時はそのサービスを破棄して UI の起動を続ける経路がある。Log / Telemetry の保存初期化も別々に失敗を扱う。
2. `SessionService` は transport を購読し、`SessionMessageRouter` が共有 Store に反映する。ログ保存は追加後の LogRecord、Telemetry 保存は追加後に配信される envelope を受ける。`CliReadService` は Hierarchy の保持値を読み、Inspector は要求ごとに購読し、接続中に送信して同じ TargetId の先着応答を待つ。GUI の応答も該当し得る。表示が無くても必要な経路。
3. 接続成否が分かる前に呼ぶ `SessionResetPolicy.ResetForConnect` は Hierarchy / Inspector を clear、Telemetry / Command と capability を reset。ここで LogStore は消さない。切断・障害通知の `MarkDisconnected` は Command と capability を更新する。切断と次の接続を区別する。
4. `MainWindow` は通常の Close で保存後に OnClosed で同期解放する。自動待受では OnClosing で再入を同じ task に合流させ、保存失敗時も非同期解放を試み、Dispatcher から閉じ直す。保存先の I/O 例外等は保存サービスが処理するが、シリアライズ例外まで外で捕捉するのは自動待受側だけ。
5. 存在するものを AutoListen → CLI 受付 → Log 保存 → Telemetry 保存 → MainWindow VM の順に処理。`OrderedAsyncDisposable` は失敗後も残りを試す。メイン VM は Commands、Telemetry、LogViewer、Hierarchy、Inspector の購読解除を順に試み、Session VM が購読を外して SessionService と transport を破棄する。最後に所有する HTTP クライアントの解放を試みる。
6. `CommandWindowViewModel` の DispatcherTimer と CLI 側の応答待ちのタイムアウトが、同じ `TransportCommandSender` 経由で `CommandStore.ExpirePending` を呼ぶ。1 回の呼出しで、渡した期限を保留中の全件に適用する。GUI の定期処理は 15 秒を使うため、CLI が 60 秒待つ要求も先に履歴上は `TimedOut` になり得る。その後の結果は履歴では `<orphan-result>` になり、CLI は自身の待機期限内なら同じ RequestId の結果を受け取れる。逆に短い CLI の期限で古い GUI の要求も期限切れになり得る。VM の破棄でタイマーが止まるため、現行では非表示にするだけで破棄してはならない。`LogViewerView` は DataContext の交替時に旧 VM と表示列への購読を張り替える。

### 画面への通知と自動保存の順序

`CreateMainWindow` は最初に `CreateShellComposition` を呼ぶ。この中で [SessionService](../../tools/DebugStudio/src/DebugStudio.App/Core/Services/SessionService.cs) が router を購読し、[SessionWindowViewModel](../../tools/DebugStudio/src/DebugStudio.App/Features/Session/SessionWindowViewModel.cs) が SessionService を購読する。その後に Log / Telemetry の保存サービスがそれぞれ router を購読する。初期化が成功した場合も次の 2 箇所を通る。

1. Store が追加中に `Changed` を同期通知する。ここから例外が出れば、router はその記録の受信イベントを配信するところまで進まない。
2. 追加が正常に戻っても、router の `LogReceived` / `TelemetryReceived` は先に SessionService の `ForwardLogReceived` / `ForwardTelemetryReceived` を通る。Session VM の `PostToUi` が UI 上で直接、他スレッドなら `Dispatcher.Invoke` で履歴を更新する。この更新から例外が戻ると、同じイベントの後続の保存サービスはその記録をキューに入れられない。

両方の経路で VM の `Dispatcher.Invoke` は受信側を待たせ、後続の購読先と保存の受付を遅らせ得る。R4 では Store と SessionService から画面に渡る両方を扱う。キューへの到達とファイルへの書込みは別の観測である。

Welcome は `RouteCapabilityWelcomeMessage` → `CapabilityStateStore.ApplyWelcome`（内部で `Changed` を同期発行）→ `TelemetrySessionAttributesStore.ApplyWelcome` → `CapabilityWelcomeReceived` の順。LogViewer 以外の 5 VM が購読する `Changed` の時点では交渉結果が更新済みで、属性の反映はこれから行われる。ここで例外が戻れば、属性更新も Welcome イベントの発行も飛ばされる。

### R1 に渡す最小単位

`App/Core/Stores/` の [TelemetryStore](../../tools/DebugStudio/src/DebugStudio.App/Core/Stores/TelemetryStore.cs)、`TelemetryStoreSnapshot`、`TelemetryRetainedSnapshot`。3 型から見た外部の製品型は Contracts.Protocol に閉じている。App が 1 インスタンスを構築し、router、reset、Telemetry VM、明示出力、Elastic で共有する。自動保存はこの保持列を読み出さず、router のイベントを購読する。保持の契機を View の生存に結び付けない。

別の [TelemetrySessionAttributesStore](../../tools/DebugStudio/src/DebugStudio.App/Core/Stores/TelemetrySessionAttributesStore.cs) は移設しない。router が Welcome を反映し、各レコードの SessionId で属性を引く。接続前に消さず、上限 256 セッションは保持列の既定容量以上を意図する。Export.Models に依存するので router の移設前に境界を再検討する。自動保存は元の Telemetry、明示出力は保持した Telemetry と ServiceStatus、Elastic 送信は保持した Telemetry だけを使う。

既存の [TelemetryStoreCloneTests](../../tools/DebugStudio/tests/DebugStudio.App.Tests/Stores/TelemetryStoreCloneTests.cs) は camera と Kind / Payload の複製を検査する。`TelemetryWindowViewModelTests.RecentHistory_最新順でTelemetryとServiceStatusを表示する` は短期容量 3 に対して Telemetry を 4 件入れた後の表示を確認する。R1 では純 .NET で更新を反映した通知、短期履歴（既定 20）と保持列（既定 256）のあふれ、`TelemetryStore.Reset()` の効果、保持値の取得を確認する。`Changed` を呼出元スレッドで配信し、描画の完了まで同じスタックで待つ性質は現況の観測として記録する。移設の互換テストでは更新した状態を通知から観測できることを固定する。接続の成功前に `SessionService.ConnectAsync` が `SessionResetPolicy` を通じてリセットする順序は Windows の App 結合で確かめる。App への逆参照や transport の移設が要るなら R1 の境界を再検討する。

**安易に購読先を増やせない理由。** 次はコードで追える反例。障害が実際に起きたという記録ではない。

- [RouteTelemetryMessage](../../tools/DebugStudio/src/DebugStudio.App/Core/Services/SessionMessageRouter.cs) は Store への追加後に自動保存向けのイベントを送る。追加中の `Changed` はロック外でも同期実行。新しい購読先が通常例外を外へ出すと、保持後でも保存への通知に届かない。[受信ループ](../../tools/DebugStudio/src/DebugStudio.Client/Internal/DebugSocketReceiveLoop.cs) まで戻ると現役の接続も Faulted になり得る。`Reset` 中なら後続のリセットと接続開始を妨げる。
- 短期履歴は配列を作り直しても、その[要素](../../tools/DebugStudio/src/DebugStudio.Contracts/Protocol/DebugTelemetryEnvelopeV1.cs)は保持列と共有する。表示用の加工で要素の Name を上書きすると、その後の明示出力も変わり得る。受信時の複製だけでは防げない。

### 追加例と変更ファイル

既存 Telemetry の短期履歴を別の並びで既存の下段に表示し、受信やリセットに合わせて更新すると仮定する。現行は構築、2 つの固定引数列、定義、辞書、購読の破棄に変更が及ぶ。移設後は App が R4 の表示向け通知と読み取り関数を渡す。新しい機能は表示する値を自分の行へコピーして並べ、テンプレートと購読の後始末を登録に含める。Shell は同じ登録から配置を得て、旧 XML から復元する場合も全体計画 §3 の規則で新しい枠を補う。R0 ではこの責務分担を机上で照合し、復元と通知の実動作は R4 と R7 で確認する。

| ファイル | 所有・理由・検証境界 | 基準行数 → 増分見込み |
|---|---|---|
| この HANDOFF | R0 の終了まで主担当が照合条件と引渡しを管理 | 0 → 約 +210 |
| 全体計画 | program owner が未実装の到達点と移行順を管理 | 0 → 約 +120 |
| `docs/README.md`（A のみ） | 作業台の索引で program に到達できるようにする | 146 → +2 |
| `tools/DebugStudio/README.md`（B のみ） | 保守者が現在の構造と辿り方を管理。ソースへのリンクと AC1〜4 で照合 | 0 → 約 +70 |

各文書は読者と更新時期に合わせて分ける。新規文書の増加率だけでさらに分割しない。該当するツール直下の案内は未作成であり、CLI 固有の利用手順とは更新理由が違う。製品ファイルは全て増分 0。

## 4. 凍結後の実施手順

1. Phase B は §0 の基準版と引継ぎ票を照合し、§3 の各経路を宣言側と利用側から再確認する。対象の定義が変化していたら影響を切り分け、結論が変わる時は A に戻す。
2. `tools/DebugStudio/README.md` に、現行のプロジェクト、起動から終了までの経路、6 枠の追加時に読む箇所、検査の所在をソースへの相対リンク付きでまとめる。完全な型一覧の写しは作らず、定義の所在と追い方を示す。R1 候補の現行の利用先も含める。将来像は公開面へ移さない。案と現況の差は全体計画で扱う。
3. 変更可能なのは §3 の 4 文書だけ（A は全体計画、本書、作業台の索引への案内 1 段落。B でツールの現況案内を追加）。新規参照、所有権変更、機能実装、独自の検証基盤を必要とする場合は停止して A に戻す。提案が実行時にも成立するかの実証は R1 以降に残す。

## 5. テストとレビュー計画

- 起点は `tools/DebugStudio` 下の `git ls-files '*.csproj' '*.sln' '*.slnf'` と `git grep -n -E 'ProjectReference|UseWPF|TargetFramework|InternalsVisibleTo'`。AC1 は solution の所属と照合し、XML の出現回数をプロジェクト数と見なさない。
- AC2〜4 は §3 の各名で定義と呼出元を逆引きし、XAML と code-behind も読む。AC3 は Log と Telemetry の両方で構築順と例外時の保存への到達を確認し、Welcome の状態更新、同期通知、属性更新、イベント発行の順も照合する。`ShellCompositionTests` の固定 6 枠・非公開フィールドの検査、`ShellLayoutPersistenceTests` の欠落 / 未知 ID、`ControlLifetimeTests` の失敗後の継続、Store の既存検査の主張と限界を確認する。テストを読んだことを実行済みとしない。
- AC5 は上の追加例を現行と提案の双方に当てる。AC6 はリポジトリ直下で `git diff --name-status <base> <head>`、`git diff --check <base> <head>`、`pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef <base>`。base は §0、head は判定対象。部分取得で全体監査の成功を宣言しない。
- 判定必須は固定版での AC1〜6 の照合すべて。B と別セッションの判定担当が該当箇所と不一致を条件別に記録する。機械検査は完全な checkout で実施する。正式な証拠の保存・取得は対応済み Windows のローカル担当が同一 PC・同一ユーザーの承認済み Artifact Storage で stage し、別セッションで fetch と閲覧を確認する。成立しない場合は未完了。Cloud 単体で判定まで完了とは扱わない。
- 新規ロジック、判定用 .NET / Unity テストと filter、CI 代用、操作・目視・未知経路、高コスト証拠、照合 script、誤り patch、15 分以上の実行はなし。全回帰ゲートは流さない。発見 C と判定 C を分離し、C' は normal のため省略。B でツール直下の README を追加すると [Windows CI](../../.github/workflows/debugstudio.yml) のパスに該当する。自動実行と R0 の判定を区別する。
- A0 / A1 は OpenAI GPT-6（Codex）。

### 5.1 A2 の独立レビューと A3 の採否

A2 は OpenAI GPT-6（Codex）の新規 2 セッション。相互の所見、起草の会話、PR は渡していない。同系列のため共通の盲点は残る。統合担当は A1 と同じ。

- 目的レビュー。§1 の原文のみ。SHA-256 `13333cffb1e86dbcf335793512a7df5e3010272b886cc4d1cd3e1878826b0ea2`。
- 構造レビュー。§0 の固定 base（clean detached、対象ファイルの部分取得）、A1 本文の SHA-256 `61b15b717bff77c3f9f81e97235632e0be6ab41cbb3bc5f7b6c8a7859a033ae0`、上位計画の SHA-256 `2105d1600796dcef0a7a14160324f67791a476ab14a8008eebef54dbb319d82a`。読取りの前後に照合した。

| 指摘 | 採否と反映 |
|---|---|
| 目的　分割の順、影響と既存機能の確認方法を結ぶ | 採用。全体計画 §4 で段階ごとの検査を示し、事実、案、未確認を区別。動的読込み、新しい手入力、機能一覧の二重管理を増やさない |
| 構造　同期購読の例外と共有値の変更が接続・記録に届く | 採用。AC5 と §3 で失敗順を示し、追加例を一時点の読取りに限定。隔離機構の実装は R0 の対象外 |
| 構造　属性 Store を含めると許可外の参照が要る | 採用。3 型から外し、router 移動前の停止条件を全体計画に追加。既存の表示側の検査も明記 |
| 構造　タイマーと View の寿命、内部公開、CLI 応答、保存例外、README 変更時の CI | 採用。§3 と §5 に実際の経路を補足し、移動可能と誤認させない |

構造担当が同じ固定 base で修正箇所を再確認した（記録欄を除く。統合案の SHA-256 は本文 `da155e019a883010f289262a49a6312df7c558275db8e2322ee7cb15550b64f4`、上位計画 `a1c6f2cb9c89783994908d6187291c051a89d5a055560f655cbf7fd7b6098db3`）。阻害指摘は解消。追加の指摘を採用し、Store 単体で分かる Reset の効果と App で分かる呼出し順を分けた。

当時の案内は PR と 2 文書間のリンクに絞った。索引は revision 3 の §5.3 で追加した。既存の設計・保証は変わらず、構造の再審査は不要。目的と利用者の文言は維持した。owner による凍結は未実施。

### 5.2 外部計画レビューと revision 2 の採否

起草・A2 に関わっていない OpenAI GPT-6（Codex）の別セッションが [PR #411 の初版](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/commit/8412844475cb05971ac2b17fa42afcd88b9bf517) の 2 文書全体と基準版を静的に照合。同系列によるレビューであり、実機確認は含まない。

- I1・I2 / AC3 の阻害指摘を採用。Store の通知後にも既存の Session 画面が自動保存より前に呼ばれる。§3 に 2 段目を追記し、AC3 と §5 に確認対象を明記した。現行の順序を正しく説明するための修正。目的と利用者は同一のため目的レビューのやり直しは不要。
- 通常 Close と CLI 送信の相互待ちの可能性は、実測していない既存の動作に関する指摘。終了経路の変更を担う R4 の確認へ送り、R6 でも再確認する。R0 に製品修正は加えない。

同じ A2 構造担当が §0 の固定 base と改訂案（本文 SHA-256 `11fa6da294c073f62b600407a1c22b8905d7f53c65e15971c2e4721a77fb31ad`、上位計画 `82e7311dbe4f14b54c2c32f069d79a07e8674cd8e89ba61ecf7ee023fbddc792`）を照合し、AC3、同期通知と終了競合の修正箇所を再確認した。阻害指摘なし。

### 5.3 外部計画レビューへの対応と revision 3 の自己レビュー

[外部所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/411#pullrequestreview-6571938280) が対象にした head は `259ca5572a989f631bc59e76556e64c963efaef1`。統合担当は OpenAI GPT-6（Codex）。

| 指摘 | 採否と反映 |
|---|---|
| 旧配置の補完と表示通知の隔離に先行する担当が必要 | 採用。両方を R4 の出口に置き、R5 の着手条件と R7 の追加実証に接続。R1 の通知検査では更新を観測できることを固定する |
| Close と CLI 送信取消し、Log / Telemetry 受信の競合 | 採用。R4 と R6 の Windows 検証を追加し、終了時間と自動保存ファイルの最終記録を観測する |
| Welcome の属性反映順とコマンドの共有期限判定 | 採用。§3 に現行の順序と影響を記録し、R1 後半と R6 の設計へ渡す |
| 作業台の索引 | 採用。`docs/README.md` に未承認の構成案として入口を加える |

同じ担当が修正後の全差分を自己レビューした。

- 旧配置の検査に非既定の XML を使い、壊れた配置の復帰と補完後の再起動も確認する。既定配置へ戻っただけの実装や、新規枠を重ねて作る実装を検出できる。
- 表示の非同期化を前提に、解除済みの購読やリセット前の通知が残る経路を検査対象にした。保持列に入ること、保存キューに入ること、ファイルに書き終わることを区別し、終了時の保存対象は保存キューとは独立に観測する。通常 Close でシリアライズが失敗した場合も解放を確かめる。
- 期限判定の定期処理は CLI からも使う共有状態を更新する。R6 では App に寿命の担当を置き、Commands の表示を登録していなくても期限判定が進むことを確認する。

目的・利用者と R1 の最初の移設境界を維持したため、R0 の目的・構造レビューのやり直しは不要と判断した。変更した復元・通知・終了の設計は R4、期限判定の所有は R6 の個別計画でレビューする。Windows での実測は各段階に残る。

### 5.4 外部計画レビュー第 2 巡と revision 4 の採否

[第 2 巡の所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/411#pullrequestreview-6572059220) は `3099a16b2edf8d6272c234c27db5aad13b0430b3` の修正差分を対象とし、前巡の 5 件の解消と新規の阻害指摘がないことを確認した。追加の 3 件は全体計画へ R4 の設計入力として反映した。

| 指摘 | 採否と反映 |
|---|---|
| 旧 XML に既定グループと pane の対応がない | 採用。全体計画 §3 に登録と `ContentId` から補う先を決める設計入力を追加。同グループの枠をすべて移動した配置、複数の移動先、フロート中の場合を R4 の検査に含める |
| R4 に変更の原因が異なる作業が集まっている | 採用。全体計画 §4 で通知と終了、一覧登録と復元、Shell の移設の順に分け、それぞれに個別計画を置く |
| 表示通知の契約型を機能から参照できるようにする | 採用。全体計画 §2 に Core または Wpf.Foundation に置く制約と、App が Dispatcher への引渡しを行う責任を明記 |

統合担当（OpenAI GPT-6、Codex）が基準版の既定配置の生成と XML の復元を照合し、上の 3 件の反映先を確認した。変更は後続で検討する設計入力に限り、DS-R0 の目的・利用者・受け入れ条件と R1 の最初の移設単位は同一のため、R0 の A2 の再実施は不要と判断した。R4 の配置規則と契約型の確定、実動作の確認は各段階の計画とレビューで行う。

## 6. Phase B

- 担当: OpenAI GPT-6（Codex）。固定基準版と凍結版の DebugStudio ソースを照合し、[現況案内](../../tools/DebugStudio/README.md) を追加した。Phase B の差分は README と本書の §0・§6。
- AC1〜4 の B 照合では、7 製品と 5 テスト、6 枠の定義・表示・XML の復元、起動と終了、受信後の 2 段の同期通知と Welcome の順序、最初の Telemetry 3 型の利用先と既存テストを確認した。
- AC5 は短期履歴を別の並びで下段に出す例を照合した。現行の固定引数・定義・辞書・購読解放の変更箇所を README に記載した。全体計画 §2〜§4 では、新しい表示が App から渡された読み取り経路を使って表示用の値を作り、旧 XML への枠の補完、通知の隔離、解放を R4 の入口で扱うことを確認した。README から全体計画へは公開文書の方針に沿って作業台の索引を経由する。
- AC6 の B 機械検査は `git diff --check`（implementation base からの全差分も確認）、`pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef b1a69bc42ad951b4ab057ea510b261486b9b90b9` が通過。文書監査はエラー 0、変更範囲外の既存警告 7 件。契約監査はエラー・警告とも 0 件。
- 凍結条件に影響する差異はなく、Phase A への差し戻しは不要。動作確認は対象なし。Windows の WPF、.NET テスト、Unity は未実行。発見 C と判定 C はこれから行う。Cloud では `workflow-task.ps1` の Windows ストアに接続できず（`store-root-unavailable`）、task 開始のストア記録と正式な判定用証拠の取得はローカル担当へ引き継ぐ。

### 外部実装レビュー第 3 巡への対応

レビュー対象は `20c13748995a35428cc1d3c7b64b6b5f78efbe73`。統合担当（OpenAI GPT-6、Codex）が、固定基準版と `develop` 上の #409 の差分を照合し、6 件を反映した。[レビュー所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/411#pullrequestreview-6577719679)

- AC4 に合わせ、Telemetry の既存検査、VM 経由の間接確認、長期保持列のあふれ・`Reset()`・接続前のリセット順の検査不足を README で確認できるようにした。
- 現況案内に、枠追加で既定配置に戻る理由と固定 6 枠のテストへの影響、CLI の比較と診断、ステータスバーのドック枠数の取得元を明記した。
- この巡では索引の進捗文と、全体計画のドック枠数の所有、#409 と R2 の照合先も書き換えた。凍結版が A に割り当てた文書への変更だったため、次項の修正で取り消した。

### 発見 C の AC6 指摘への修正

担当は Claude Opus 5.6（Claude Code）の新規セッション。引き継ぐ commit `600a24155b0bf33acc3be8caac2544f30fb8967c`、clean な作業ツリーの HEAD、PR #411 の状態欄、§0 の implementation base / head の一致を確かめて始めた。

- `docs/README.md` と全体計画を凍結版 `e421e4070c552ca9aa11ec0069dd8bae35f490dd` の内容へ戻した。凍結後の差分は `tools/DebugStudio/README.md` と本書だけになった。凍結範囲の変更は不要で、Phase A へは戻さない。
- 第 3 巡の指摘のうち README の 4 件（Telemetry の検査範囲、枠追加時の復元とテスト、CLI の比較・診断、ステータスバーのドック枠数）はそのまま残る。README はこの修正で変更していない。
- 索引の「現況の再照合とツール直下の案内作成が次の作業」は凍結時点の表現で、現在の進捗は索引の同じ段落が指す本書 §0 で確認する。先に直す必要が出た場合は Phase A で owner の承認を得る。直さない場合は Phase D で本書を閉じる時に、索引の段落も更新する。

**後続への入力。** 全体計画には書かず、ここに残す。Phase D で §0 の harvest 先に従い全体計画へ移す。

| 渡す先 | 確認した事実 | 着手時に行うこと |
|---|---|---|
| DS-R2 | [#409](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/409) は 2026-12-31 に `055f721b3f45a3c666253b344f6427ef220e05fe` で `develop` へマージ済み。DS-R0 の固定基準版には含まれない。`DebugStudio.Cli/Offline` に `AssetRetentionSnapshotReader`、`SceneRetentionReport` と `telemetry --scene-retention` を追加し、App と Client は変更していない | 全体計画 §5 のとおり、統合先のコマンドとテストを採り直す |
| DS-R2 | [保存ログの診断計画](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/055f721b3f45a3c666253b344f6427ef220e05fe/docs/handoff/DEBUGSTUDIO_TELEMETRY_ANALYSIS_PROGRAM.md) は CLI に診断を順に足す提案（Streaming の待ち、フレーム間隔、実行間の比較）を持つ。共通の判定基盤は、同じ診断を複数箇所で使うと分かるまで作らない方針 | 同じ `Cli/Offline` を変えるため、移設する対象と順序をこの計画と照合する |
| DS-R4 | ステータスバーのドック枠数は Session VM ではなく `Shell.Inventory.Count` から出る（`MainWindow.xaml`）。全体計画 §3 の 3 はステータス表示を Session 機能の提供と書いている | 枠数は Shell の一覧、接続・セッション情報は Session VM と、提供元を分けて設計する |

**機械検査。** 修正後の implementation head `88aebdb87b5304ff7627bd7d08136ca473ff7813` の完全な checkout（Windows）で実行した。

- `git diff --name-status b1a69bc42ad951b4ab057ea510b261486b9b90b9 <head>` は §3 の文書 4 件だけ。凍結版との差分は README と本書の 2 件だけ。`git diff --check` は通過。
- `pwsh tools/docs-audit.ps1` はエラー 0、警告 8 件。以前の 7 件から増えた 1 件は本書への「§7 / §8 が両方埋まっている」で、発見 C の記録が §7 に入ったために出る。判定 C が未実施なので、本書はまだ閉じない。
- `pwsh tools/contract-audit.ps1 -BaseRef b1a69bc42ad951b4ab057ea510b261486b9b90b9` はエラー・警告とも 0。
- README の相対リンク 93 件はすべて追跡済みの file を指す。
- 動作確認は対象なし。WPF、.NET テスト、Unity は未実行。

### 判定 C（1 回目）の F1 への修正

担当は Claude Opus 5.6（Claude Code）。前項の AC6 の修正と同じ session が続けて担当した。判定 C と発見 C には関わっていないが、引継ぎ票が求めた新しい session ではない。引き継ぐ commit `5f6ccb154b2e3d6bdea9bcf5da9ab8843bbb8548`、clean な作業ツリーの HEAD、PR #411 の状態欄、§0 の implementation base / head の一致を確かめて始めた。

変更したのは `tools/DebugStudio/README.md` の「Telemetry の保持と利用先」の 1 行と「検査の所在」だけ。索引と全体計画は凍結版のままで、凍結範囲の変更は不要だった。

- **F1。** 基準版の `TelemetryStore`、`TelemetryWindowViewModel`、テスト全体の検索で、指摘のとおり `Changed` の引数を確かめるテストが無いことを確認した。不足の列挙に加え、VM が `Changed` を合図にして `GetSnapshot` で読み直すことを表に書いた。
- **F1 の修正案より狭めた点。** `RecentHistory_最新順でTelemetryとServiceStatusを表示する` は、Telemetry 4 件と ServiceStatus 3 件を入れ終えてから assert する。`AppendTelemetry` が `Changed` を発行しなくても、最後の ServiceStatus の通知で VM が全件を読み直すので成り立つ。間接確認の範囲を「最後の ServiceStatus の追加」までとし、Telemetry の追加だけで通知が出ることも不足に加えた。静的な推論で、変更を入れた実行はしていない。
- **「検査の所在」の他の文。** 挙げた 9 件のテスト file を本体と照合した。無い検査を挙げた文はほかに無かったが、assert より広く読める 4 か所を狭めた。

| 記述 | テストが実際に確かめること |
|---|---|
| transport と所有物 | transport の型と、`_ownedLifetime` が破棄後に null になること。中身と解放の完了は見ない |
| 既定配置 | 6 ID が揃うことと、Document が LogViewer だけであること。グループごとの pane と順序は見ない |
| 順序付き解放 | `OrderedAsyncDisposable` に代役を渡した検査。App が組み立てる実際の順序は見ない |
| camera と Kind / Payload の複製 | 値が複製後に残ること。`TelemetryStoreCloneTests` は元との独立性を見ない |

**機械検査。** implementation head `29031b8a9ccff2a9297239a70f9e6c4bb17817a9` の完全な checkout（Windows）で実行した。

- `git diff --name-status b1a69bc42ad951b4ab057ea510b261486b9b90b9 <head>` は §3 の文書 4 件だけ。凍結版との差分は README と本書の 2 件だけ。`git diff --check` は通過。
- `pwsh tools/docs-audit.ps1` はエラー 0、警告 8 件（前回と同数）。`pwsh tools/contract-audit.ps1 -BaseRef b1a69bc42ad951b4ab057ea510b261486b9b90b9` はエラー・警告とも 0。
- README の相対リンク 93 件はすべて追跡済みの file を指す。
- WPF、.NET テスト、Unity は未実行。

## 7. Phase C（全回帰ゲートは流さない）

- 発見 C: OpenAI GPT-6（Codex）が Cloud で構造・契約を静的に照合。revision 4 `e421e4070c552ca9aa11ec0069dd8bae35f490dd` と、implementation base `b1a69bc42ad951b4ab057ea510b261486b9b90b9` から当時の implementation head `2568375637cea7ae9474f2f83c15956b9052e7fc` までの完全差分を使用。開始時のレビュー用 worktree はクリーンで、HEAD は PR #411 の head と状態欄の引継ぎ commit に一致した。
- 構造: 差分は文書 4 件、439 行追加。製品コード、テスト、プロジェクト参照、XAML、CI の差分はゼロ。現況案内・全体計画・引継ぎの責務分担は妥当。Phase B が編集した箇所の範囲に下記の阻害指摘がある。

| 条件 | 固定基準版との照合 |
|---|---|
| AC1 | solution の 7 製品・5 テスト、直接参照、Linux フィルターと Windows 対象、friend 指定と internal router の利用が README と整合。 |
| AC2 | 6 ID と固定の一覧順、XAML のテンプレートと 2 枠の埋込み表示、接続バー、XML の集合比較・復元・既定配置への復帰が整合。 |
| AC3 | 手動・自動待受、接続前のリセットと切断、Log / Telemetry の 2 段の同期通知から自動保存への到達と例外経路、Welcome の属性反映順、CLI の読取りと共有期限、2 種類の Close と解放順が整合。 |
| AC4 | Telemetry の 3 型の依存・共有インスタンス・利用先、属性 Store の境界、既存テストと未検査項目が整合。 |
| AC5 | 下段の別表示の例で、現行の固定配線と、登録・共有値の写し・既存配置の補完・通知隔離・解放を担う R4 の提案を追える。提案の参照方向は凍結版の全体計画 §2〜§4 と整合。 |
| AC6 | README の相対リンクは追跡済み。`git diff --name-status <base> <head>` で文書 4 件、`git diff --check <base> <head>` は通過。Cloud での `pwsh tools/docs-audit.ps1` はエラー 0、変更範囲外の既存警告 7 件。`pwsh tools/contract-audit.ps1 -BaseRef b1a69bc42ad951b4ab057ea510b261486b9b90b9` はエラー・警告 0。Phase B の編集範囲には違反がある。 |

**阻害指摘（AC6、凍結版 §3 の責務マップ・§4 の手順 3）**

凍結版は `docs/README.md` を A のみに割り当て、全体計画を A の成果物、ツール直下の現況案内を B の成果物としている。`e421e407` から `25683756` の差分では、`docs/README.md` の索引段落と `DEBUGSTUDIO_REFACTOR_PROGRAM.md` §3 の表示責任、§5 の #409 と DS-R2 の照合先が変更されている。§2 に例外承認の記録はない。外部レビュー第 4 巡は文書 4 件の集合を根拠に範囲内としたが、凍結版には工程ごとの編集範囲もある。[凍結版 §4](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/e421e4070c552ca9aa11ec0069dd8bae35f490dd/docs/handoff/DEBUGSTUDIO_REFACTOR_R0.md#4-凍結後の実施手順) · [凍結後の差分](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/compare/e421e4070c552ca9aa11ec0069dd8bae35f490dd...2568375637cea7ae9474f2f83c15956b9052e7fc) · [外部レビュー第 4 巡](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/411#pullrequestreview-6578112008)

Phase B は全体計画 §3・§5 の該当差分を凍結版へ戻し、ドック枠数の現況は README に、#409 と保存ログ診断計画の照合は DS-R2 向け入力として HANDOFF に残す。索引の該当段落も凍結版との差分を解消する。公開索引の進捗表現の更新を本スライスに残す必要がある場合は、Phase A へ戻し、owner の承認を新 revision に記録してから進める。製品実装の修正は対象外。

外部レビュー第 3 巡の 6 件は、Telemetry の検査範囲、索引の進捗文、枠追加時の復元と固定テスト、CLI の比較・診断、ステータスバーの枠数、#409 のマージと R2 の照合先をそれぞれ確認した。README の 4 件は基準版のソース・テストと一致。索引の修正と、ステータスバー・#409 の全体計画側の修正は上記の範囲違反に当たる。#409 の App / Client への差分はゼロで、固定基準版の CLI 説明は維持できる。[外部レビュー第 3 巡](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/411#pullrequestreview-6577719679)

- 検証担当への引渡し: 判定 C は修正後の発見 C が収束してから実施する。今回の Cloud 機械検査は静的レビューの確認であり、正式な判定用の evidence bundle と取得案内は未生成。判定・証拠取得と別セッションでの閲覧確認は §5 のローカル担当が行う。WPF、.NET テスト、Unity は未実行。
- 判定 C: 1 回目は NO-GO。下の「判定 C（1 回目）」に記録した。2 回目は GO。下の「判定 C（2 回目）」に記録した。

### 発見 C の再確認（AC6 の修正後）

- 担当: Claude Opus 5.6（Claude Code）。進行役が起動した、会話履歴を持たない新しい文脈の担当エージェント。修正担当の session とは別。修正担当と同じモデルなので、共通の盲点がありうる。
- 入力: 凍結版 revision 4 `e421e4070c552ca9aa11ec0069dd8bae35f490dd`、修正前 `2568375637cea7ae9474f2f83c15956b9052e7fc`、implementation head `88aebdb87b5304ff7627bd7d08136ca473ff7813`。引き継ぐ commit は `4dcb6dad8e78ea8bb0a3cfc489a4a49c92bcae05`。開始時の照合はすべて一致した。
- **結果: AC6 の阻害指摘は解消。新しい阻害指摘はなし。** Phase B と Phase A へは戻さない。

| 条件 | 修正差分の影響 |
|---|---|
| AC1〜4 | 影響なし。`tools/DebugStudio/README.md` は修正前と同じ blob で、`tools/DebugStudio` の基準版からの差分もこの 1 件だけ。1 回目の照合がそのまま当たる。project の直接参照・対象環境・friend 指定、Telemetry の検査範囲は基準版で照合し直し、README と一致した。 |
| AC5 | 影響なし。全体計画は凍結版の本文に戻った。追加例が使う登録、旧配置の補完、通知の隔離、解放の担当（§2〜§4）は、修正前と同じ文面。 |
| AC6 | 成立。`docs/README.md` と全体計画の blob は凍結版と一致。凍結後の差分は README と本書だけで、基準版からの差分は §3 の 4 文書だけ。README の相対リンク 93 件は追跡済みの file を指す。機械検査は下記。 |

本書の §1〜§5 で凍結版と違うのは、§2 の未決事項の 1 行だけ。A3 後の決定記録の置き場所を §6 と示す変更で、条件の意味と合否は変わらない。§7 の 1 回目の記録は、`88aebdb8` で「§0 の implementation head」が SHA の実値に替わっている。同じ commit を指すので、所見の内容は変わらない。

**外部レビュー第 3 巡の 6 件**

| 指摘 | 現在の置き場所と照合 |
|---|---|
| Telemetry の検査範囲 | README「検査の所在」。保持列のあふれ、`Reset()`、接続前のリセット順を直接確かめるテストは、基準版の検索で見つからなかった。 |
| 枠追加時の復元とテスト | README「ドックの 6 枠」。ID の欠落を拒否して既定配置に戻す処理と、件数 6・ID 一覧を固定したテストに一致。 |
| CLI の比較・診断 | README の構成表と「受信、CLI、自動保存」。基準版に `compare` と `telemetry --frame-capture` がある。 |
| ステータスバーの枠数 | README「ドックの 6 枠」と §6 の DS-R4 の行。`MainWindow.xaml` は `Shell.Inventory.Count` にバインドしている。 |
| #409 と R2 の照合先 | §6 の DS-R2 の 2 行。マージ commit は `055f721b3f45a3c666253b344f6427ef220e05fe` で `develop` に含まれ、固定基準版には含まれない。`AssetRetentionSnapshotReader`、`SceneRetentionReport`、`--scene-retention` はこのマージで加わり、App と Client の差分はゼロ。診断計画の後続 3 件と、共通の判定基盤を先に作らない方針も、同じ commit の本文と一致。 |
| 索引の進捗文 | 文面は凍結版に戻り、指摘された古い表現が残る。§6 が理由と更新の時期を記録している。下の後続の入力で扱う。 |

**後続の入力（現在の問いを阻害しない）**

- Phase D: 索引の「現況の再照合とツール直下の案内作成が次の作業」は、すでに終わった作業を指す。凍結版の文面なので AC6 の違反ではない。マージ前に本書を閉じる手順で更新する。更新せずにマージすると、`develop` の索引が古い案内になる。
- Phase D: §6 の「後続への入力」3 行は、本書を削除する前に全体計画へ移す。
- Phase D または DS-R2: README の CLI の説明は固定基準版に合わせてあり、`develop` にある `--scene-retention` を含まない。誤りではなく、CLI の利用案内へのリンクから辿れる。統合後に足すかを決める。

**機械検査。** `4dcb6dad8e78ea8bb0a3cfc489a4a49c92bcae05` の完全な checkout（Windows）で実行した。implementation head との差は本書だけ。

- `git diff --check b1a69bc42ad951b4ab057ea510b261486b9b90b9 <head>` は、implementation head と引き継ぐ commit の両方で通過。
- `pwsh tools/docs-audit.ps1` はエラー 0、警告 8。7 件は他の文書、1 件は本書の §7・§8 が埋まっているという案内。
- `pwsh tools/contract-audit.ps1 -BaseRef b1a69bc42ad951b4ab057ea510b261486b9b90b9` はエラー・警告とも 0。

**確認していないこと。** WPF、.NET テスト、Unity は未実行。README のうち修正差分に関わらない経路（起動と終了、同期通知、Welcome の順序など）は読み直しておらず、1 回目の照合に依拠する。正式な evidence bundle は未生成。

### 判定 C（1 回目）

- 担当: Claude Opus 5.6（Claude Code）。進行役が起動した、会話履歴を持たない新しい文脈の担当エージェント。実装・修正・発見 C とは別。
- 入力: 凍結版 revision 4 `e421e4070c552ca9aa11ec0069dd8bae35f490dd`、implementation base `b1a69bc42ad951b4ab057ea510b261486b9b90b9`、implementation head `88aebdb87b5304ff7627bd7d08136ca473ff7813`。引き継ぐ commit は `8bf1da735eb77a2d082f5f11a3cc11868a5e7073`。開始時の照合はすべて一致した。
- **結果: NO-GO。AC4 に阻害する不一致が 1 件（F1）。Phase B へ戻す。** 凍結条件の変更は不要で、Phase A へは戻さない。
- 方法: implementation head の完全な detached checkout で、README の全部の記述をソースと照合した。§6・§7 の記録と PR のレビューは証拠に使っていない。

| 条件 | 結果 |
|---|---|
| AC1 | 一致。反例なし |
| AC2 | 一致。反例なし |
| AC3 | 一致。反例なし。Log と Telemetry の両方で、構築順と例外時の到達点を追った |
| AC4 | **不一致（F1）**。3 型の依存と利用先、README が挙げた不足の検査 3 点は一致 |
| AC5 | 一致。反例なし。追加例を現行と提案の両方に当てた |
| AC6 | 一致。反例なし。機械検査は下記 |

**F1（阻害、AC4）: 渡す値の検査が無いのに、間接確認があると書いている**

- 条件: AC4 の「現在の検査と不足する検査を分ける」。
- 該当: `tools/DebugStudio/README.md` 78 行目の「`TelemetryStore.Changed` が更新済みの値を渡すことは VM の表示を通じた間接確認です」。
- 一次証拠
  - `TelemetryStore.Changed` は `Action<TelemetryStoreSnapshot>` で、値を引数で渡す（`TelemetryStore.cs:42`、発行は :59、:78、:98）。
  - 製品側の唯一の購読先 `TelemetryWindowViewModel.cs:217` の `OnTelemetryChanged(TelemetryStoreSnapshot _)` は引数を使わない。表示する値は :238 の `GetSnapshot()` で Store から読み直す。
  - `TelemetryStore.Changed` を直接購読するテストは無い（`tests` 全体の検索）。
- 反例: `Changed?.Invoke(snapshot)` を `Changed?.Invoke(default)` に変えても、`RecentHistory_最新順でTelemetryとServiceStatusを表示する` の assertion はすべて成り立つ。静的な推論で、この変更を入れた実行はしていない。
- 影響: R1 は「更新を反映した通知」の確認を引き受ける（§3「R1 に渡す最小単位」）。この行を読んだ設計者は、渡す値を検査済みと誤解し得る。
- 修正箇所
  - 78 行目: 間接確認の範囲を「追加後に `Changed` が発行され、VM が `GetSnapshot` で更新後の状態を読めること」までに改める。`Changed` が渡す値を直接確かめるテストが無いことを、不足の列挙に加える。
  - 68 行目（従）: `Changed` は更新の合図で、VM は値を `GetSnapshot` から読む、と分かる文にする。

**機械検査。** implementation head の完全な checkout（Windows）で実行した。

| 検査 | 終了コード | 結果 |
|---|---|---|
| `git diff --name-status <base> <head>` | 0 | §3 の文書 4 件だけ |
| `git diff --check <base> <head>` | 0 | 指摘なし |
| `git diff --name-status <凍結版> <head>` | 0 | README と本書の 2 件 |
| `pwsh tools/docs-audit.ps1` | 0 | エラー 0、警告 8（1 件は本書の §7・§8 の案内） |
| `pwsh tools/contract-audit.ps1 -BaseRef <base>` | 0 | エラー・警告とも 0 |
| README の相対リンク検査 | 0 | 93 件が追跡済みの file を指し、anchor も一致 |

- 証拠: ローカル固定済み（未昇格）、引渡し未完了。別 session での fetch と閲覧の確認は、差し戻しのため未実施。取得案内は既存の非公開引継ぎ先の `debugstudio-refactor-r0-judgement-c-1`。
- 確認していないこと: WPF、.NET テスト、Unity、CI の結果。テストは読んだだけで、実行していない。例外、同期待ち、Close の競合は実測していない。AC5 は机上の照合。
- 後続の入力（DS-R1、阻害しない）: 通知の検査は `TelemetryStore.Changed` を直接購読し、渡された値を確かめる。

### 発見 C の再確認（F1 の修正後）

- 担当: Claude Opus 5.6（Claude Code）。「発見 C の再確認（AC6 の修正後）」と同じ担当エージェントが、同じ文脈で続けて担当した。新しい session ではない。修正担当と判定 C の session とは別。どちらとも同じモデルなので、共通の盲点がありうる。
- 前回の見落とし: 前回の表は、Telemetry の検査範囲が README と一致したと書いた。F1 はその範囲にあった。今回は README「検査の所在」の全文を、テスト本体の assert まで読んで照合した。
- 入力: 凍結版 revision 4 `e421e4070c552ca9aa11ec0069dd8bae35f490dd`、修正前 `88aebdb87b5304ff7627bd7d08136ca473ff7813`、implementation head `29031b8a9ccff2a9297239a70f9e6c4bb17817a9`。引き継ぐ commit は `ac6db067a6d89dce70bd8c11e5effb106e4a6926`。開始時の照合はすべて一致した。`tools/DebugStudio` の基準版からの差分は README だけなので、コードとテストは基準版の内容である。
- **結果: F1 は解消。新しい阻害指摘はなし。**

**直した文の照合**

| README の記述 | コードとテスト本体 |
|---|---|
| VM は `Changed` を合図に使い、値は `GetSnapshot` で読み直す。引数は使わない | 一致。`OnTelemetryChanged(TelemetryStoreSnapshot _)` は `Refresh()` を呼ぶだけで、`Refresh()` が `GetSnapshot()` を読む。`Changed` の製品側の購読先はこの VM だけ |
| 間接的に分かるのは、最後の ServiceStatus の追加での発行と、その時点の読み直しまで | 一致。`RecentHistory_…` は 7 件を入れ終えてから assert する。`ServiceStatusCount` が 3 で先頭が `steady` なので、最後の追加の通知は必要。Telemetry 側の通知が無くても、全 assert が成り立つ |
| transport の型と、所有物への参照が破棄後に外れること | 一致。`IsType` で型を見て、`_ownedLifetime` が破棄前は非 null、破棄後は null であることを見る |
| 既定配置に 6 枠が揃い、LogViewer だけが Document になる | 一致。ID の集合と、Document / Anchorable の内訳を見る。pane と順序は見ない |
| `OrderedAsyncDisposable` 単体での、失敗後も続く順序付き解放 | 一致。4 個の代役の順序と例外の集約を見る。この型を使うテストはほかに無い |
| camera と Kind / Payload の値が、保持列の複製に残る | 一致。`GetTelemetrySnapshot()` の値を見る |

同じ節の残りの文（テストの対象環境、Linux 用フィルター、Windows CI、6 枠と VM の対応、欠落・未知 ID の拒否、待受の再開と停止、CLI 読取りの購読解除、writer 解放時の書き出し）も、定義とテスト本体に一致した。

**`tests` 全体の検索（両方向）**

- 無い検査を既存の側に数えた文: 見つからなかった。
- 有る検査を不足の側に数えた文: 見つからなかった。不足の 5 項目を 1 つずつ確かめた。
  - `Changed` が渡す値: 購読して値を見るテストは `LogStore`、`CapabilityStateStore`、`CommandStore` にあり、`TelemetryStore` には無い。
  - Telemetry の追加だけでの通知: VM を作った後に Telemetry を追加するテストは `RecentHistory_…` だけ。ほかは VM を作る前に追加する。
  - 長期保持列のあふれ: 容量を指定するテスト（4 と 8）は、どれも容量以下しか入れない。既定容量のテストも 256 件を超えない。
  - `TelemetryStore.Reset()`: 直接の呼出しも、効果を見る assert も無い。
  - 接続前のリセット順: `SessionService.ConnectAsync` を通すテストは 2 file にあるが、リセットの効果も順序も見ない。

**ほかの確認**

- `docs/README.md` と全体計画の blob は凍結版と一致。凍結後の差分は README と本書だけ。本書の §1〜§5 の凍結版との違いは、前回記録した §2 の 1 行だけ。
- 外部レビュー第 3 巡の README 4 件への対応は残っている。枠追加時の復元とテスト、CLI の比較・診断、ステータスバーの枠数の文は、この修正で変わっていない。Telemetry の検査範囲は、不足の列挙が 3 項目から 5 項目に増えた。
- AC1〜3 と AC5 に関わる文は、この修正で変わっていない。

**後続の入力（DS-R1、阻害しない）**

- README「検査の所在」の Telemetry の項は、`TelemetryStore` に関わる既存の検査をすべては挙げていない。次の検査は、既存の側にも不足の側にも出てこない。
  - `FrameTelemetryExportTests` と `AssetRetentionExportTests` は、追加した後に元の Payload を書き換えても、保持した値が変わらないことを見る。
  - `CorrelationExportMapperTests` は、相関用の field が複製に残ることを見る。
  - `TelemetryExportServiceTests` と `ElasticTelemetryPushServiceTests` は、保持列の値を出力と送信の経由で見る。
- 不足に数えた誤りではなく、凍結版 §3 が挙げる 2 件の既存テストは README から辿れるので、AC4 の違反とはしない。R1 で移すテストを選ぶ時は、README の 2 file に限らず `tests` 全体を検索する。

**機械検査。** `ac6db067a6d89dce70bd8c11e5effb106e4a6926` の完全な checkout（Windows）で実行した。implementation head との差は本書だけ。

- `git diff --check b1a69bc42ad951b4ab057ea510b261486b9b90b9 <head>` は、implementation head と引き継ぐ commit の両方で通過。
- `pwsh tools/docs-audit.ps1` はエラー 0、警告 8（前回と同じ内訳）。`pwsh tools/contract-audit.ps1 -BaseRef b1a69bc42ad951b4ab057ea510b261486b9b90b9` はエラー・警告とも 0。
- README の相対リンク 93 件は追跡済みの file を指す。

**確認していないこと。** WPF、.NET テスト、Unity は未実行で、テストは読んだだけ。README の「起動、接続、終了」と「受信、CLI、自動保存」は、この修正で変わっていないので読み直していない。

### 判定 C（2 回目）

- 担当: Claude Opus 5.6（Claude Code）。進行役が起動した、新しい文脈の担当エージェント。計画・実装・修正・発見 C・1 回目の判定のどれにも関わっていない。修正と発見 C の再確認の担当と同じモデルなので、共通の盲点がありうる。
- 入力: 凍結版 revision 4 `e421e4070c552ca9aa11ec0069dd8bae35f490dd`、implementation base `b1a69bc42ad951b4ab057ea510b261486b9b90b9`、implementation head `29031b8a9ccff2a9297239a70f9e6c4bb17817a9`。引き継ぐ commit は `18749fda099203120b0c178d11adad4a73044106`。開始時の照合はすべて一致した。
- **結果: GO。AC1〜6 がすべて成立し、反証は見つからなかった。** 凍結済み条件・常時契約への違反で現在の問いを阻害する欠陥は 0 件。
- 方法: implementation head の完全な detached checkout で、README 79 行の全部の記述を、参照先のコード、XAML、code-behind、テスト本体と照合した。§6・§7 の記録、1 回目の判定と証拠、PR のレビューは証拠に使っていない。§7 の過去の記録を読んだのは、照合の結果を証拠として固定した後である。

| 条件 | 結果 | 主な根拠 |
|---|---|---|
| AC1 | 成立 | 7 製品の直接参照、5 テストの対象環境、Linux 用フィルターの除外、friend 指定と internal の router の利用が、sln・slnf・csproj・AssemblyInfo と一致 |
| AC2 | 成立 | 6 ID が定義、VM との組、一覧、表示、既定配置、XML 復元の順に一致。埋込みの 2 枠と接続バーの記述も正しい。欠落 ID を補う処理は無く、README も既定配置に戻ると書いている |
| AC3 | 成立 | 手動と自動待受、2 段の同期通知と例外時の到達点、Welcome の順、CLI、リセットと切断の区別、Close の 2 経路、Session VM の最終解放が一致。`Changed` の全購読先を検索し、非同期化や例外の抑止、保存が先に購読する経路は見つからなかった |
| AC4 | 成立 | 3 型の製品側の利用先は、全件検索でも README の表のとおり。Telemetry の表示の検査は 7 件を入れ終えてから確認するので、README が書く間接確認の範囲は正しい。直接のテストが無いとする 5 項目は、テスト全体の検索でも該当するテストが無かった |
| AC5 | 成立（机上） | 追加例の現行の変更箇所は、構築、2 つの固定引数列、定義、辞書、解放で README と一致。提案側は全体計画 §2 が許す参照だけで足り、Shell の型判定も共有値の書換えも要らない。旧配置の補完、通知の隔離、解放は R4 が担う |
| AC6 | 成立 | 基準版からの差分は §3 の 4 文書だけ。凍結版からの差分は README と本書だけ。監査は両方ともエラー 0 |

**機械検査。** implementation head の完全な checkout（Windows）で実行した。作業ツリーは実行の前後ともクリーン。

| 検査 | 終了コード | 結果 |
|---|---|---|
| `git diff --name-status <base> <head>` | 0 | 索引の変更 1 件と文書の追加 3 件 |
| `git diff --check <base> <head>` | 0 | 指摘なし |
| `git diff --name-status <凍結版> <head>` | 0 | README の追加と本書の変更 |
| `pwsh tools/docs-audit.ps1` | 0 | エラー 0、警告 8（1 件は本書の §7・§8 の案内、7 件は他の文書） |
| `pwsh tools/contract-audit.ps1 -BaseRef <base>` | 0 | エラー・警告とも 0（検査 8 は対象外） |
| README の相対リンク検査 | 0 | 93 件が追跡済みの file を指し、anchor も一致 |
| §5 の `git ls-files`、`git grep` | 0、0 | csproj 12、sln 1、slnf 1。solution の所属は製品 7、テスト 5 |

**証拠。** evidence bundle（39 file）はローカル固定済み（未昇格）。取得案内は既存の非公開引継ぎ先の `debugstudio-refactor-r0-judgement-c-2`。

- 取得と閲覧の確認: 済み。担当は Claude Opus 5.6（Claude Code）。進行役が起動した、会話履歴を持たない新しい文脈の担当エージェントで、stage した判定担当とは別の文脈・別の process。アプリの制約で独立した session は起動できなかったため、この形で行った。取得案内の値だけを使って fetch し、終了コードは 0。manifest の 38 件は sha256 と size がすべて一致し、欠けと余分は無かった。照合の記録、終了コードの一覧、監査の生の出力、完全差分、head の README、凍結版の 2 文書を閲覧できた。
- 確認の範囲: §5 の「別セッション」を、stage した担当と文脈を共有しない別の担当による確認として満たしたと判断した。独立した session での確認ではない。

**確認していないこと。** .NET テスト、Unity、WPF は未実行で、テストは読んだだけ。ビルド、画面の実表示、例外の全組合せ、複数スレッドが重なる時の順序、CI の結果、外部 URL、リポジトリ外の利用者は見ていない。AC5 の提案が実行時に成立するかは R4 と R7 で確かめる。全体計画 §4 の終了時の競合は、関係するコードがあることだけを見た。

**後続の入力（阻害しない）**

- DS-R1: README「検査の所在」が挙げる 2 file のほかにも、`TelemetryStore` を直接使うテストがある。内訳は上の「発見 C の再確認（F1 の修正後）」の後続の入力と同じ。`TelemetryStore` を組み立てる結合テストも、移設の対象の洗い出しに含める。
- Phase D: 索引の「現況の再照合とツール直下の案内作成が次の作業」を更新する。
- 全体計画を閉じる時: README の冒頭は、索引の「DebugStudio の Viewer 分離」を手掛かりに全体計画へ導く。この文も一緒に直す。

## 8. Phase C'

独立レビュー / 証拠の監査はともに省略（risk: normal）。

## 9. Phase D

保存と取得、引渡し、判断、harvest、削除、task 終了はいずれも未実施。
