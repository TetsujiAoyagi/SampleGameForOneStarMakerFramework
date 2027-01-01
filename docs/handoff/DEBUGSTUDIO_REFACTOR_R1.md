# DS-R1 初回: Telemetry の保持を Core へ移す

## 0. 状態と引継ぎ

- type: slice
- status: 判定 C は GO、証拠の監査は PASS。Phase D。
- branch: `codex/debugstudio-refactor-r1`
- implementation base commit: 226549ae65de2725e649cb9a1d0e3ca072f75506
- implementation head commit: 7daea675c44e947a623524846cd248a0aad1550f
- A3 凍結記録: 2027-01-01（JST）、owner（依頼者）が第 2 巡のコメント対応後の凍結を指示した（会話の「そのあと凍結しよ」）。対象は revision 4。レビュー済み revision 3 の AC1〜AC6 を維持し、§5.3 の扱いを反映した。
- risk: high（App から新しい assembly への参照と共有型の配置を変える）
- owner: root（依頼者）
- created: 2027-01-01（JST）
- expires: 2027-03-31 または置換時に再評価
- harvest to: [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §4・§6 と [DebugStudio の現況案内](../../tools/DebugStudio/README.md)
- Phase A の固定入力: PR #416 の状態欄に記載する凍結 commit の本書。C / C' にもその版を渡す。別配布の補助 snapshot、機械向け期待値、照合スクリプトは対象なし。
- 判定 C の evidence bundle: ローカル固定済み（未昇格）、引渡し確認済み。証拠の監査の担当が別セッションで fetch し、hash の照合と閲覧を確かめた。取得案内は既存の非公開引継ぎ先にある。実装の固定入力は上記 commit と Git 差分。
- Workflow task `ds-r1` は対応済み Windows で通常の開始が成立した（active、version 1、配送待ち 0）。Cloud Linux での開始は `store-root-unavailable` で不成立だった。
- 引継ぎ票。次は Phase D（進行役）。恒久情報を全体計画と索引へ移し、本書を削除し、最終 head の CI の緑を確かめてマージする。owner は起動時の指示で、判定 C の GO、監査の PASS、阻害指摘の解消、最終 head の必須 CI、証拠の保存・引渡しがそろうことを条件に、PR #416 の `develop` へのマージと通常の後始末を承認済み。

## 1. 目的と対象外

- 目的: DebugStudio で受け取った Telemetry と ServiceStatus の履歴・保持を、WPF に依存せず検査・再利用できるようにし、利用者が従来どおり表示・出力・自動保存で同じセッションのデータを使えるようにする。
- 利用者: DebugStudio でライブデータを確認・保存する開発者と、共有データを利用する機能を保守する開発者。
- 対象外: 他の Store・モデル・検索、通信の契約・振分けの移設、通知の Dispatcher 隔離、終了競合の解消、CLI・Unity・保存形式の変更、新しい Viewer。
- 現況: [DS-R0](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/411) が base に入り、R1 は未実装。[全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §4・§6 と [現況案内](../../tools/DebugStudio/README.md) を固定 base のコードと照合した。移動対象 3 型の製品依存は Contracts.Protocol のみ。Windows CI と Linux 用 solution filter がある。Windows CI は [固定 base の run](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53050713156) で既存 solution の test step が成功した。成功時の TRX は公開されていない。

| UC | 利用者の入力・誰がいつ決めるか | 機械が決めるもの |
|---|---|---|
| 接続して受信・表示・自動保存する | 開発者が実行時に既存の接続先や自動待受の起動方法を選ぶ。接続相手を指定するための既存入力 | App が接続試行前に保持状態を初期化し、受信を表示と自動保存へ渡す。容量と保存先の既定値も既存のまま |
| 保持中の記録を明示出力する | 開発者が実行時に既存の出力先・形式を選ぶ。出力の用途と行き先を決めるための既存入力 | 同じ Store の保持範囲から既存の出力サービスが組み立てる |
| 共有データを使うコードを書く | 開発者が開発時に利用側のプロジェクトで Core を参照し、必要な読み口を選ぶ。利用するデータと依存を宣言するため | App が既存の配線でインスタンスを生成して渡す。画面ごとの初期化やセッションの追加指定は要らない |

## 2. 意思決定と受け入れ境界

**問い:** TelemetryStore と同時に使う 2 型を 1 つの .NET assembly へ移すだけで、App の受信から表示・出力・保存までの契約を保ったまま、WPF の外で保持を検査できるか。

**不変条件**

- **I1 保持・通知:** 件数、最新値、種別別の有限履歴・保持、通知値、コピー境界、Reset の結果が移設で変わらない。経路は `TelemetryStore.AppendTelemetry` / `AppendServiceStatus` → `_gate` 内の更新と snapshot → ロックを出た後の `Changed`、および個別と一括の保持取得。最近の表示用 snapshot の envelope は既存の共有参照で、保持出力の clone と同じ保証を置かない。基準版に無い通知順序の並行保証は設定しない。
- **I2 配線と接続境界:** `AppCompositionRoot.CreateShellComposition` が 1 個作り、`SessionMessageRouter`・`SessionResetPolicy`・`TelemetryWindowViewModel`・`TelemetryExportService`・`ElasticTelemetryPushService` へ渡す。`SessionService.ConnectAsync` → `ResetForConnect` → transport の接続試行の順。接続が失敗しても試行前のリセットが有効で、次の受信は同じインスタンスを使う。自動保存は `TelemetryPersistenceService` が Router の生 Telemetry を購読する。保存済みファイルは Reset の対象外。対象は既存の接続試行入口と出力経路で、表示の例外・UI 待ち、実接続の終了競合は未確認で R4 が扱う。
- **I3 既存検査と変更境界:** App に残るテストが引き続き発見でき、移した Store の検査は Core 側で実行できる。欠落しうる経路は App の SDK glob・namespace、Windows solution の設定、Linux filter の明示一覧、Windows CI の TRX 本数・成功件数下限。代替実装、App から Core へのコードのリンク、friend の拡大、別の公開口は作らない。

**成立条件**

- **S1:** `DebugStudio.Core` と `DebugStudio.Core.Tests` を `net8.0` でビルド・検査できる。Core の唯一の製品 `ProjectReference` は Contracts。App が Core を参照し、Core の推移閉包にも App、WindowsDesktop、他の製品アセンブリを含まない。

| 条件 | 合格と反例 | 対応 |
|---|---|---|
| AC1 参照と型の所在 | 3 型の定義が Core のみに存在し、`net8.0` の Core.Tests が Windows 上の .NET 8 で WPF なしに実行できる。参照グラフと `deps.json` で製品 assembly が Core と Contracts のみ、`runtimeconfig.json` で共有フレームワークが `Microsoft.NETCore.App` のみと確認する。Core と Core.Tests は Windows solution と `DebugStudio.Linux.slnf` の双方に登録し、filter から参照するパスは Git の大文字小文字まで一致させる。App ソースのリンクや WindowsDesktop への依存があれば不合格 | S1、I3 |
| AC2 通知・容量・コピー | 履歴 2・保持 3、両種別を 4 件ずつ交互に追加。追加ごとに観測した `Changed` の値と返値が同じ内容で、最新・累計・保持数を見られる。最近は新しい順で 4,3、保持は古い順で 2,3,4。保持の個別・一括読み口で同じ値。受信 object や保持読み出しの envelope、複製される Payload の内容を変更しても再取得の値を汚さない。片方の追加で他方の件数が増える、Telemetry 単独の追加で通知が出ない、保持列が同じ上限・順序と誤認される場合は不合格 | I1 |
| AC3 Reset | 旧値を両種に投入し、Reset の返値と通知で両件数ゼロ・最新値 null・両履歴と両保持が空。取得後の再追加は件数 1 から始まる。片方だけ空、Reset の通知なし、旧値の再出現は不合格 | I1 |
| AC4 App の配線と接続試行 | 実際の App 配線の生成箇所を差分で確認し、上記 5 箇所への同一インスタンスを確かめる。Windows の App.Tests で実 `SessionService`・`SessionResetPolicy`・Router とテスト用 transport を使う。両種の旧値を仕込む。成功ケースは transport `ConnectAsync` の入口で旧値が消えたことを確認し、同じ呼出し内で識別可能な両種の新値を送って接続後に各件数 1・保持に各新値だけを観測する。失敗ケースは入口で同じ空状態を確認して既知の例外を返す。呼出側に例外が届いた時点でも空であることを確かめ、その後に同じテスト用 transport の受信イベントを両種 1 件ずつ発行する。同じ Store で各件数 1、保持には各新値だけが残ることを確認する。接続の完了後に初めて空にする、別 Store をクリアする、失敗後の受信が失われる実装は不合格 | I2 |
| AC5 表示・出力・自動保存 | 既存の VM、手動出力、Elastic、NDJSON 検査を実行する。手動出力は保持中の両種、Elastic は現行の Telemetry のみ。Rolling NDJSON は Router から受信し、保持列や画面選択に依存せず flush する。基準版で通る保存・出力のテストが退行する場合、または自動保存を Store の保持から流す構造に変わる場合は不合格 | I2 |
| AC6 検査の継続 | 基準版 App.Tests の discovery に対して、候補 head の App.Tests 全件の TRX は移動する 3 件を除く全ケースと追加 2 件を含む。Core.Tests 全件の TRX では移した 3 件と追加 3 件が Passed。Windows CI は全 solution を実行し、非ゼロ終了時の救済条件を期待 TRX 6 本と移設後の全件成功数に更新する。基準版 CI のログで確認した 626 件から、移動だけでは増減せず、追加 5 件なら下限は 631 件。B で設定値を実装後の全件実績と照合する。未実行や失敗を埋めるための下限の引下げは不合格 | I3 |

- 後続へ送る問い: 残りの Store・モデル・検索の閉包と通信の契約・振分けの移設は DS-R1 の後続。R4 は表示向け通知・終了とドック。保存ログ解析の利用先と移設は独立した DS-R2。
- A1 の分割判断: DS-R1 全体のうち保持の 3 型を 1 スライスにする。交通整理や UI の寿命を変えずに移設を判定できる。3 型は同じ依存・同じ契約なので同時に移す。検査と solution・CI 配線は移設の成立を観測するため同じ差分に含める。
- 判定: AC1〜AC6 が同じ GO 候補 head の証拠で成立すれば GO。反例があれば NO-GO。必要な Windows 実行または証拠の取得が未成立なら判定 C を未完了として止める。
- 停止規則: Core から App などへの逆参照、他の製品型の移動、公開面の追加、挙動の変更が要ると判明したら Phase A に戻す。既存のテストが失敗した場合は基準版との差を調べ、失敗を隠すための期待値変更はしない。
- 実装制約: Core は `net8.0`、`UseWPF`・Windows-only TFM/SDK・App への参照を持たない。Store の型は assembly と namespace が変わる。利用側は同じ版のソースを再コンパイルし、公開メンバーの形、容量既定値（20 / 256）、更新・ロック・clone、イベントの発行位置を維持する。依存する外部バイナリを互換対象にする根拠は固定 base の参照・XAML から見つかっていない。App の自動待受、Router、ResetPolicy、表示、保持出力、NDJSON の制御フロー・設定・形式は既存のまま。Unity と asmdef は変更対象外。テストの同期待ちはシグナルを使い、`Task.Delay` / `Thread.Sleep` は使わない。path 予算は contract-audit で確認する。
- A3 後の例外承認 / 決定記録 / 未決事項: なし。

## 3. 責務マップ

以下のパスは `tools/DebugStudio/` 起点。行数は固定 base の実測と概算。

| 場所 | 責務・配置・依存 | 現在 → 予想 |
|---|---|---|
| `src/DebugStudio.Core/Stores/TelemetryStore.cs` | 受信値・有限履歴・保持の所有。App が構成ごとに 1 個生成し、同じインスタンスを接続試行ごとに Reset。購読を解くのは既存の購読者。`DebugStudio.Core.Stores` へ移す。ロック・専用 clone は同じ所有データのため一体で移し、公開型とメンバーを追加しない | App の 356 行を移動、増分 0 前後 |
| `src/DebugStudio.Core/Stores/TelemetryStoreSnapshot.cs` / `TelemetryRetainedSnapshot.cs` | 通知と保持出力に渡す値。前者は既存の軽量表示用、後者は同一ロックで複製した 2 列。Store と同じ境界に置く | 25 / 14 行を移動、増分 0 前後 |
| `src/DebugStudio.Core/DebugStudio.Core.csproj` / `src/DebugStudio.App/DebugStudio.App.csproj` | 参照方向を Core → Contracts と App → Core に設定。SDK 既定のソース収集を使う | 新規約 12 行 / 既存に +1 行程度 |
| `App` 側の使用箇所 | `AppCompositionRoot` (301)、`SessionMessageRouter` (123)、`SessionResetPolicy` (55)、`TelemetryWindowViewModel` (487)、`TelemetryExportService` (126)、`ElasticTelemetryPushService` (212) は Core の namespace を使うため import のみ更新。`TelemetrySessionAttributesStore` は既存の責務と配置を維持 | 各 0〜1 行増。残る複合責務を分ける理由はこの移設から独立 |
| `tests/DebugStudio.Core.Tests/DebugStudio.Core.Tests.csproj` と `Stores/` の Store テスト | Core のみを直接参照する新規テストプロジェクト。既存のカメラ・Kind/Payload・相関 clone の 3 検査を Core の `TelemetryStoreCloneTests` へ。保持・通知・コピー・Reset の検査は `TelemetryStoreTests` | 既存 clone 60 行と相関の 1 メソッドを移動。新規プロジェクト約 25 行、新規テスト約 140 行 |
| `tests/DebugStudio.App.Tests` | Store を使うテストの import 更新。`TelemetrySessionIntegrationTests` で接続境界を Windows 上で確認する。テスト transport は既存 `ISessionTransport` に沿う。製品側にテスト専用の注入口を増やさない | 既存の変更は import と相関 clone 1 件の移動。新規テスト約 150 行 |
| `DebugStudio.sln` / `DebugStudio.Linux.slnf` / `.github/workflows/debugstudio.yml` | Windows の全 solution と Linux 用 filter に新規 2 project を登録する。既存 Windows job の `EXPECTED_TEST_PROJECTS` と `MIN_EXPECTED_TESTS` を AC6 の値へ更新し、下限の根拠をコメントに残す | 205 / 17 / 145 行に約 +24 / +2 / ±3 行 |
| `README.md` | 現況案内。移動する型・テストへのリンク、プロジェクト構成・検査の所在を製品差分と合わせる | 79 行に約 +2 行 |

## 4. 実装順

1. 現行 Store とテストの参照を `rg` で再取得し、3 型を `Core/Stores` へ移す。App とテストは namespace の import を更新し、移動元の定義を消す。状態更新のコードは本体差分で照合する。
2. Store 専用の既存検査を移し、Core の通知・保持・コピー・Reset、App の接続試行前リセットの不足分をテストで補う。表示・Export・Elastic・NDJSON の既存テストは App に置く。テスト名の移動対応を実装結果に記録する。
3. Windows solution と Linux filter を更新し、Windows CI の期待 TRX 本数と成功件数下限を同じ差分で更新する。B の実装を push した後、同じ実装（PR の仮マージでは DebugStudio のテスト入力が一致する tree）で、6 プロジェクトすべての成功件数が読める通常の Windows CI ログを使って設定値を照合する。ログが取得できないか、救済経路の合計しか読めない場合は、実装担当の Windows で同じ実装の `dotnet test DebugStudio.sln -c Release` を 1 回実行して各プロジェクトの件数を確認する。件数が計画の見込みと異なれば、調査して意図した追加ケースを説明できる場合だけ設定値を合わせる。`DebugStudio.App.Tests` が必要とする Store は App からの推移参照で解決する。Core 側または既存ライブラリから App への新規 edge が必要になったら停止する。
4. 現況案内の移動先リンク、参照とプロジェクト数、追加した検査の所在を同じ実装差分に入れる。Windows のコマンドと機械検査で確かめ、型の利用箇所 (`rg`)、`.sln` / `.slnf` / `.csproj` / workflow 差分で範囲を照合する。Phase D では全体計画へ結果と残りの入力を残す。

## 5. テストとレビュー計画

### 検査と証拠

- 起点 filter: Core.Tests と App.Tests から、差し戻しで触れた条件に対応する下表のテストを選び、変更したメンバーを使う既存テストを足す。判定 C は両プロジェクトを filter なしで各 1 回実行する。App の既存結合テストを含め、統合と移動前後のケース名を同じ TRX で照合する。
- 基準版の App.Tests を `--list-tests` で列挙し、移動する 3 件を除いて候補 head の App.Tests の実行名と比べる。App.Tests に追加 2 件、Core.Tests に移動 3 件と追加 3 件があり、どちらの TRX も全ケースの Passed を確認する。xUnit theory は完全名と引数で対応させ、列挙時に展開前の名前しか得られない場合は同じ基準版のテスト定義の入力行を照合に使う。下表のクラス名は受け入れ条件と観測結果を対応付けるために使う。

| AC | 判定必須の実行・確認 |
|---|---|
| AC1・AC6 | Windows で `DebugStudio.Linux.slnf` をビルド。参照グラフ・TFM・ソースの定義と配線を Git の完全 diff から照合し、Core.Tests の Release 出力の `DebugStudio.Core.Tests.runtimeconfig.json` と `DebugStudio.Core.Tests.deps.json` を確認する。Windows solution の `ActiveCfg` と `Build.0`、Linux filter、`.slnf` の project パスと参照先の `.csproj` の `ProjectReference` を、相対パスの起点と区切りを解決して `git ls-files` と大小文字を区別して照合する。基準版の discovery と候補 head の各 TRX でテストの名前と移動対応を確かめる。workflow の設定値が基準版 CI の 626 件に意図した追加ケース数を足した値と期待 TRX 6 本に合うことを照合する |
| AC2・AC3 | `DebugStudio.Core.Tests.Stores.TelemetryStoreTests.ChangedReportsEveryAppendAndSeparateHistoryAndRetention`、`DebugStudio.Core.Tests.Stores.TelemetryStoreTests.RetainedReadsDoNotShareMutableEnvelopeOrPayload`、`DebugStudio.Core.Tests.Stores.TelemetryStoreTests.ResetClearsBothKindsAndNotifies`。`DebugStudio.Core.Tests.Stores.TelemetryStoreCloneTests` のカメラ・Kind/Payload・相関の既存 3 検査。移動した 3 型は namespace・コメントを除いて実行コードを基準版と比較し、通知がロックの外、保持 2 列の複製が同じロックの中にあることを読む |
| AC4 | `DebugStudio.App.Tests.TelemetrySessionIntegrationTests.ConnectResetsBeforeTransportCanDeliverNewData`、`FailedConnectLeavesBothKindsReset`。実 App 配線の差分照合も必須 |
| AC5 | `DebugStudio.App.Tests.Features.Telemetry.TelemetryWindowViewModelTests`、`DebugStudio.App.Tests.Services.TelemetryExportServiceTests`、`DebugStudio.App.Tests.Services.ElasticTelemetryPushServiceTests`、`DebugStudio.App.Tests.TelemetryPersistenceServiceTests`、`DebugStudio.App.Tests.FrameTelemetryExportTests`、`DebugStudio.App.Tests.AssetRetentionExportTests`、`DebugStudio.App.Tests.CorrelationExportMapperTests`。`ServerInversionVerticalSliceTests` 等の Store を組み立てる結合テストも App.Tests 全件に含む。App の製品差分は import と参照配線だけであること、Router が受信 envelope を発行し保存がそのイベントを購読することを基準版と照合する |

- 実行手順: 別セッションの判定 C 担当が対応済み Windows 1 台で実行する。固定 base と候補 head の clean checkout の `tools/DebugStudio` を起点とし、`dotnet --version` と `dotnet --list-runtimes` を保存する。両版で同じ SDK を使い、ターゲットと実行は .NET 8（Core.Tests は `net8.0`、App.Tests は `net8.0-windows` と Windows Desktop Runtime 8）。`$resultsDir` は候補 head の実行専用に用意する空ディレクトリの絶対パス。App.Tests はフェイクと一時ディレクトリを使う。各コマンドの終了コードを記録し、非ゼロ終了時は止めて結果を判定する。

基準版で実行する。

```powershell
dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --list-tests
```

候補 head で順に実行する。

```powershell
dotnet build DebugStudio.Linux.slnf -c Release
dotnet test tests/DebugStudio.Core.Tests/DebugStudio.Core.Tests.csproj -c Release --logger 'trx;LogFileName=core.trx' --results-directory $resultsDir
dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --blame-hang-timeout 120s --blame-hang-dump-type none --logger 'trx;LogFileName=app.trx' --results-directory $resultsDir
```

- App.Tests の終了時ハング: 同じ実行の TRX が重複なく期待する全ケースを収録し、全件 `Passed` で、生ログから非ゼロ終了の原因が既知の testhost の全件完了後の終了ハングだけだと確認できる場合は、終了コード・TRX・生ログを保全し、その実行が示す AC の条件を成立と扱う。ケース結果の欠落や終了原因の不明は判定未完了。ケース自体が受け入れ条件に違反して失敗した場合は NO-GO。 [Windows CI の終了ハングの扱い](../../.github/workflows/debugstudio.yml)
- 実行経路: Windows CI で基準版の solution test が完走した。外部レビューの Windows 試作では 3 型の移設後に全 solution と Linux 用 filter をビルドでき、Core.Tests / App.Tests を実行できた。第 2 巡で基準版の discovery と試作の App.Tests TRX の名前照合も確認した。試作は経路の確認として使い、正式な証拠は候補 head で取る。Linux 上での動作はこのスライスの判定範囲外。
- Windows の証拠経路: 対応済み Windows のローカル担当を判定 C の実行役とし、同一 PC・同一ユーザーの、判定と実装に関与していない別セッションを C' の監査役とする。両役とも既存の非公開引継ぎ先を使う。同一 PC の Artifact Storage で別担当が取得・閲覧できることは DS-R0 の判定 C と、直近の X6a の別セッションによる監査で確認されている。今回もその既存経路を使い、DS-R1 の正式な evidence は C/C' の受け渡し時に stage / fetch・閲覧を確認する。DS-R1 の task 開始と evidence の生成・取得はまだ行っていない。経路や担当が確保できない場合は証拠の受け渡しを未完了とし、判定・監査の完了扱いにしない。 [DS-R0 の判定・引継ぎ記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/94df33a0011b69a58374a6694f3a518fafd569c9/docs/handoff/DEBUGSTUDIO_REFACTOR_R0.md#7-phase-c) [X6a の引継ぎ記録](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/69ed399f857bc8af704f95068fd10f283eb754b2/docs/handoff/BUILDSYSTEM_STANDALONE_ENTRY.md)
- offline .NET の証拠: AC1〜AC6 の実行証拠は判定担当の Windows の手元が必須。CI の全 solution のログは B が設定値の根拠を確認するために使う。判定の対象 Git SHA、OS・SDK・ランタイム一覧、コマンド、基準版のテスト一覧、Core.Tests の `runtimeconfig.json` / `deps.json`、TRX、生ログを判定 bundle に記録する。対応済み Windows で stage し、別セッションで fetch・閲覧する。監査用の案内では所見を除く。
- 実行費用: 判定 C は Windows で filter の build、基準版 App.Tests の一覧、候補 head の Core.Tests と App.Tests の全件を各 1 回。計画上限は順に 10 分、10 分、5 分、10 分で、初回総見込み 35 分。§4 の条件で B が手元の全 solution を実行する場合は追加で 1 回・上限 20 分を見込み、合計の上限は 55 分。実測で上限が上がる場合は実行前に工程の規則を適用する。実機・目視条件、人間の観察、高コスト証拠、判定 C の照合スクリプト、誤った実装の patch はなし。全回帰ゲートは流さない。Unity テストは対象外。
- 機械検査: `git diff --check`、`pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef 226549ae65de2725e649cb9a1d0e3ca072f75506`。Core のテスト用 package の版は既存 .NET テストに合わせる。
- A0 / A1 主担当: Codex、GPT-6、OpenAI。後工程の独立レビューと証拠監査を省略しない。A の執筆・レビューに参加していない別セッションを使う。利用可能なら別系列を充てる。

### 5.1 A2 の独立レビューと A3 の採否

| A2 の観点 | 担当・入力 | A3 の採否と理由 |
|---|---|---|
| 目的 | 独立した Codex セッション（OpenAI GPT-6）。§1 の目的・利用者の原文のみ、SHA-256 `3e5ff63ad939c4ed0e4d9f96fa3c0685af548681ede1b62b021d3dfeffd5228c` | 採用。順序・容量・リセットと従来の利用手順を AC2〜AC5 で確認する。別の履歴、手動同期、リプレイは範囲外。セッションの混在防止は接続試行で保持がリセットされる範囲。自動保存済みの過去データは保持し、保存は受信イベントを使う |
| アーキテクチャゲート | 独立した Codex セッション（OpenAI GPT-6）。固定 base `226549ae65de2725e649cb9a1d0e3ca072f75506`、A1 copy SHA-256 `16db9733f3446b80c8a537be86784ce7f0c610efd6ec8926ec12583ecd14c56d` | 採用。リンク切れと現況のずれを B の同一差分で解消する。検査の発見・限定実行・CI の下限を AC6 で明確化し、ロックと生イベント経路は静的照合を加える。再コンパイルの対象と Linux/Windows の証拠経路を明記する |
| 代替構成 | 独立した Codex セッション（OpenAI GPT-6）。A0 のみ、固定 base `226549ae65de2725e649cb9a1d0e3ca072f75506` | App の Store ファサードは不採用。3 型は Contracts に依存するだけで一体移動でき、状態と通知の間に委譲を足すと購読・寿命の検査が増える。接続試行の入口で旧値を判定する案は採用し、接続後の空状態だけで判断しない |

- A3 統合担当: Codex、GPT-6、OpenAI。各セッションは他の所見と起草会話を受け取っていない。同じモデル系列のため共通の盲点があり得る。目的と利用者の文言は維持。
- revision 2 のアーキテクチャ限定再確認: 同じ固定 base と、他の所見を省いた統合案 copy（SHA-256 `b2d894a2243982aacd3754a2d9d036a958b6197da995ca9de11155b11dbd5109`）で 5 件を再確認。Draft PR 公開を止める指摘はなし。実行・取得経路は §5.2 で改訂した。
### 5.2 外部計画レビュー第 1 巡と採否

レビュー対象は revision 2 の `de4f41efaa249a9a6d49ca9d2eb74c6bba7d8cc3`。第 1 巡の指摘 5 件を revision 3 に反映した。 [外部計画レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/416#pullrequestreview-6580053761)

| 指摘 | 採否と理由 |
|---|---|
| 325 件の救済下限 | 採用。レビューが確認した基準版 CI は App 267、Cli 176、Export 134、Contracts 39、Server 10 の計 626 件で、App の全件が欠けても残りは 359 件。325 件では TRX 本数が揃う途中停止を拒否できない。移設後の期待 6 本と全件数（計画どおりなら 631 件）を AC6・§3・§4・§5 に反映し、実装後の CI 実績で照合する |
| Linux 実行と証拠の受け渡し | 採用。全体計画の出口は WPF 非依存の Core と Windows の App 結合。参照グラフ・生成 JSON・パス・Windows 上の実行で観測できるため、WSL の準備と OS 間の転送を必須経路から外す。Linux 用 filter の整合は AC1 に残す |
| App.Tests の実行範囲 | 採用。レビューの試作では全件がビルド後に約 5 秒で完走した。判定では全件を実行し、代表クラスは AC への対応付けに使う。名前の照合は基準版の一覧と候補の TRX で行う |
| SDK とランタイム | 採用。DebugStudio のコマンド起点には SDK を固定する `global.json` が無い。基準版と候補で実際に選ばれた同じ SDK を使い、版を記録する。ターゲットと実行ランタイムは .NET 8 系を使う |
| 失敗後の受信 | 採用。テスト用 transport が接続例外を返した後に両種の受信イベントを発行し、同じ Store に新値だけが蓄積するところまで AC4 で確認する |

- 基準版の Windows CI のジョブログで、5 プロジェクトの合計 626 件、失敗・skip 0 件を確認した。 [基準版 Windows CI のテスト job](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53050713156/job/164272139438)
- 目的・利用者・3 型の配置と代替構成の比較は同じ。AC1・AC4・AC6 と実行経路は、アーキテクチャ担当の Codex（OpenAI GPT-6）が同じ固定 base と他所見を省いた revision 3 copy（SHA-256 `3eade13b4e01040bdbd36fb0a73dba99d433ac502ac14cf2fdb8a5d9a006fb13`）で限定再確認した。CI の件数と判定証拠の区別への指摘を §4・§5 に反映し、再確認 copy（SHA-256 `8164fc96762733dd7464802b40058212d2827621aa0833edba1d97e6ee216382`）で解消を確認した。Windows 担当と stage / fetch の可否確認は凍結前に残る。

### 5.3 外部計画レビュー第 2 巡と採否

- レビュー対象は revision 3 の `62ff38a666a4aea713e8f2ff735c1c72b297314c`。第 1 巡の 5 件はすべて解消。修正差分に新しい阻害指摘はなく、外部計画レビューの終了条件が成立した。 [第 2 巡レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/416#pullrequestreview-6580101566)
- 終了時ハングの補足は採用。全ケースの照合を維持し、既知の終了時ハングだけが確認された場合の証拠の読み方を §5 に明記した。テスト中の失敗や不完全な TRX には適用しない。 [レビュー補足](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/416#discussion_r5113783403)
- Windows の実行・保存経路は、レビューの試作と DS-R0 / X6a の実績に基づき、対応済み Windows の既存経路を §5 に指定した。`develop` の `a44d0149cac56570de47b16a6d55c7b92774060f` までの変更は Unity のビルド独立化で、DebugStudio の製品・テスト・CI と Workflow / Artifacts の入力に差分がないため、レビュー済みの実装 base を使う。
- アーキテクチャ担当の Codex（OpenAI GPT-6）が、同じ固定 base と他所見を除いた revision 4 copy（SHA-256 `b124e77f436a7ec792cb1d8bda103b8a1609123170f73f16e6a16ecd76b9659c`）で、終了時ハングの証拠条件と Windows の取得経路を限定再確認した。凍結を止める指摘はなかった。目的・利用者・AC1〜AC6 の本文に差分がないため、目的レビューと代替構成レビューの再実施は不要とした。

## 6. Phase B と動作確認

Phase B は Cloud Linux の Codex（OpenAI GPT-6）が担当した。開始時に PR #416 の状態欄、対象ブランチの clean HEAD `1d3147c343b5d4b22e4144975fc1ef6a3570f80a`、§0 の revision 4 の凍結記録を照合した。

- Store とスナップショット 2 型は namespace だけを変えて `DebugStudio.Core.Stores` へ移した。差分で `AppCompositionRoot` が生成する 1 個の Store が Router、ResetPolicy、Telemetry VM、手動出力、Elastic に渡ることと、自動保存が Router の生 Telemetry イベントを購読する経路を確認した。
- `DebugStudio.App.Tests.Stores.TelemetryStoreCloneTests` のカメラと Kind/Payload の 2 件を、同じメソッド名で `DebugStudio.Core.Tests.Stores.TelemetryStoreCloneTests` に移した。`DebugStudio.App.Tests.CorrelationExportMapperTests.TelemetryStore_Clone_相関fieldを落とさない` も同じ Core のクラスへ移した。Core に通知・保持、コピー、Reset の 3 件、App に接続成功・失敗の 2 件を追加した。
- Linux の .NET SDK 8.0.428 / .NET 8.0.34 で `dotnet build DebugStudio.Linux.slnf -c Release --no-restore` と Release の Core.Tests が成功。TRX は 6 件 Passed、失敗・skip 0 件。生成 JSON を読み、Core.Tests の製品参照は Core と Contracts、共有フレームワークは `Microsoft.NETCore.App` のみと確認した。solution と filter の project パス、参照先の大小文字、Core / Core.Tests の `ActiveCfg` と `Build.0` を照合した。
- `git diff --check`、`pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef 226549ae65de2725e649cb9a1d0e3ca072f75506` は成功。文書検査は既存の警告 7 件、契約検査は警告 0 件。
- Windows CI の固定基準版は 5 プロジェクト、626 件成功をログで再確認した。 [基準版の test job](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53050713156/job/164272139438)
- Windows CI は全 solution の `Restore and test` が通常終了。App.Tests 266、Core.Tests 6、Cli.Tests 176、Export.Tests 134、Contracts.Tests 39、Server.Tests 10 の計 631 件が成功し、失敗・skip は 0 件。ログの checkout は `7e932f4679832042347fce124169a3803330e087` で、実装 head と DebugStudio・プロトコル・workflow のテスト入力が一致した。期待 TRX 6 本と救済下限 631 件は §4 の計画値を維持する。この件数確認のための Windows 手元での全 solution 再実行は不要。 [候補版の test job](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53067242779/job/164326123864)
- PR へ push した後、`debugstudio.yml` の設定値の説明コメント 2 行を直し、implementation head を `d0a1f74c0608a5237a1d27e18af2bd056b24873d` から §0 の commit へ進めた。テストを増減したら設定値を CI の全件成功数に合わせる、と書いた。AC6 と §3 の「下限の根拠をコメントに残す」の範囲の B 適応。設定値（6 本・631 件）、コマンド、製品とテストのコードは変えていない。担当は Claude Opus 5.6（Claude Code、進行役の session）。上の CI の記録は変更前の head のもの。
- 動作確認は対象なし。正式な AC1〜AC6 の Windows 検査、別セッションでの証拠取得確認は §5 の後工程で実施する。

## 7. Phase C

- 外部実装レビュー: 完了。所見の先頭の SHA は `750eaa3ab6f71253e512a26e2c17e80e1f2f0983`（実装 head `d0a1f74c0608a5237a1d27e18af2bd056b24873d`）。阻害指摘なし、提案 1 件。CI の下限の更新条件を「増減したら全件数に合わせる」へ改める提案は採用した（§6）。旧コメントの「追加した分には追随不要」に従うと、テストを足すたびに途中停止の検出が弱まるため。PR タイトルを実装に合わせる指摘も採用した。 [外部実装レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/416#discussion_r5114025547)
- 発見 C: 完了。現在の問いを阻害する指摘なし。GO 判定はしていない。
  - 対象: implementation base `226549ae65de2725e649cb9a1d0e3ca072f75506` から implementation head `7daea675c44e947a623524846cd248a0aad1550f` までの Git 差分。開始時に、引き継ぐ commit `27bffc63ddd139832c530e6bc9fce4b3b5b8937a` と clean HEAD、PR の状態ブロック、implementation head から HEAD までの差分が本書だけであること、§1〜§5 が凍結 commit から変わっていないことを照合した。evidence bundle は未生成で、Git 差分を入力にした。
  - 構造適合: §3 の責務マップと一致。計画外の型・公開メンバー・参照・friend・ソースのリンクはない。移した 3 file の差分は namespace の 1 行ずつ。App の製品差分は import 6 行と Core への `ProjectReference` 1 行だけ。Core の参照は Contracts だけで、Contracts に参照はない。500 行・3 責務・50% 増の警報に当たる製品 file はない。
  - AC1: 3 型の定義は Core にだけある。solution の 14 project と filter の 12 project は、`git ls-tree` の path と大小文字まで一致し、全 `ProjectReference` の参照先がある。全 project に `ActiveCfg` と `Build.0` が 6 構成ずつある。
  - AC2・AC3: `Changed` の発行は 3 箇所ともロックの外、保持 2 列の複製は同じロックの中。複製は envelope 29、Payload 86、ServiceStatus 3 の全プロパティを写し、Payload に可変の参照型のプロパティはない。Core の 3 検査は、AC が挙げる反例で失敗する assert を持つ。
  - AC4: `AppCompositionRoot` が 1 個の Store を 5 箇所へ渡す。`SessionService.ConnectAsync` は `ResetForConnect` の後に transport の接続を呼ぶ。App の 2 検査は transport の入口で空を確かめるので、接続後のリセットと別 Store のクリアで失敗する。失敗の検査は、例外の後の受信が同じ Store に残ることも見る。
  - AC5: 出力・Elastic・自動保存の制御フローに差分はない。自動保存は Router の `TelemetryReceived` を購読し、Store を参照しない。
  - AC6: テストのメソッド名は基準版から消えたものがなく、増えたのは計画の 5 件だけ。引き継ぐ commit の Windows CI は通常終了し、App 266、Core 6、Cli 176、Export 134、Contracts 39、Server 10 の計 631 件が成功、失敗・skip 0 件。workflow の設定値（6 本・631 件）と合う。 [引き継ぐ commit の Windows CI](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/53070449636)
  - 後続スライスへ移送する指摘: なし。
  - 実行した検査: `git diff --check`、`pwsh tools/docs-audit.ps1`（エラー 0、既存の警告 7）、`pwsh tools/contract-audit.ps1 -BaseRef 226549ae65de2725e649cb9a1d0e3ca072f75506`（エラー 0、警告 0）。ビルドとテストは手元で実行していない。
  - 未確認: §5 の判定必須の実行と、`deps.json`・`runtimeconfig.json`・TRX の内容（判定 C）。CI の救済経路は、CI が通常終了したため新しい設定値では動いておらず、TRX が 6 本できることは project 数からの読み。開始時点で PR の `harness-tests` と CodeQL の C# 解析は実行中だった。
  - 担当・モデル: Claude Opus 5.6（Claude Code）。実装・独立レビューと別の session。implementation head の最後の変更（workflow のコメント 2 行）を書いた進行役と同じモデルなので、共通の盲点があり得る。
- 判定 C: 完了。**GO**。AC1〜AC6 が同じ head の証拠で成立し、阻害する指摘はない。
  - 対象: 発見 C と同じ implementation base / head。開始時に、引き継ぐ commit `3bc8e37bf75333656fc5d9fe876a706cc08ffa9f` と clean HEAD、PR の状態ブロック、implementation head から HEAD までの差分が本書だけであること、§1〜§5 が凍結 commit から変わっていないことを照合した。
  - 環境: Windows 11 Home 10.0.26300、両版とも .NET SDK 8.0.302。base と head の clean な detached checkout を新しく作った。
  - 実行: §5 の 4 コマンドを各 1 回。再実行なし、終了時のハングなし。

    | コマンド | 終了コード | 所要 | 結果 |
    |---|---|---|---|
    | 基準版 App.Tests の `--list-tests` | 0 | 13.7 秒 | 267 件 |
    | 候補版 `DebugStudio.Linux.slnf` の build | 0 | 10.0 秒 | エラー 0、警告 2（差分の外の Contracts.Tests の MsgPack015） |
    | 候補版 Core.Tests の全件 | 0 | 4.2 秒 | TRX 6 件、全て Passed |
    | 候補版 App.Tests の全件 | 0 | 9.7 秒 | TRX 266 件、全て Passed |

  - AC1 成立: 3 型の定義は Core だけにある。Core の参照閉包は Contracts だけ。Core.Tests の `deps.json` の製品 assembly は Core と Contracts だけ、`runtimeconfig.json` の共有フレームワークは `Microsoft.NETCore.App` だけ。solution の 14 project、filter の 12 project、全 `ProjectReference` の path は `git ls-files` と大小文字まで一致し、`ActiveCfg` と `Build.0` の欠けはない。ソースのリンクはない。
  - AC2・AC3 成立: 名指しの 3 検査と移した 3 検査が Passed。移した 3 型は namespace の 1 行を除いて両版で同一。`Changed` の発行は 3 箇所ともロックの外、保持 2 列の複製は同じロックの中。
  - AC4 成立: 名指しの 2 検査が Passed。`AppCompositionRoot` は 1 個の Store を 5 箇所へ渡し、`SessionService.ConnectAsync` は `ResetForConnect` の後に transport の接続を呼ぶ。
  - AC5 成立: §5 が挙げた 8 class の 39 件が全て Passed。App の製品差分は import 6 行と Core への参照 1 行だけ。自動保存は Router の `TelemetryReceived` を購読し、Store を参照しない。
  - AC6 成立: 基準版の一覧と候補版の App.Tests の差は、移した 3 件の減と追加 2 件の増だけ。Core.Tests は移した 3 件と追加 3 件。重複した名前はない。App.Tests の既存テストの変更は import と、移した 1 件の削除だけ。基準版の Windows CI のログは 5 プロジェクトで 626 件成功し、追加 5 件を足した 631 件と、solution のテスト 6 プロジェクトが workflow の設定値に合う。
  - 機械検査: head の checkout で `git diff --check`、`pwsh tools/docs-audit.ps1`（既存の警告 7）、`pwsh tools/contract-audit.ps1 -BaseRef 226549ae65de2725e649cb9a1d0e3ca072f75506`（エラー 0、警告 0）が終了コード 0。
  - 後続スライスへ移送する指摘: なし。
  - 見ていない範囲: 全 solution の手元での実行（Cli・Export・Contracts・Server の件数は CI のログ）、実際の WPF の画面と実接続、Linux での実行、CI の救済経路の動作、実行時に選ばれた .NET 8 のパッチ版。
  - 担当・モデル: Claude Opus 5.6（Claude Code）の新しい session。実装とレビューに関与していない。発見 C・独立レビュー・workflow のコメント 2 行を書いた進行役と同じモデルなので、共通の盲点があり得る。
- 全回帰ゲート: 流さない

## 8. Phase C' と Phase D

- 独立レビュー: 完了。現在の問いを阻害する指摘なし。
  - 対象: 発見 C と同じ implementation base / head。入力は凍結 revision 4、所見を含まない §6、`docs/handoff/` を除く完全 diff と両版の DebugStudio のソース、機械検査の結果。発見 C と外部実装レビューの所見は渡していない。入力の全 file の hash は前後で一致した。
  - 結果: AC1〜AC6 と I1〜I3 を差分で照合し、違反なし。移した 3 型の差分は namespace だけ、App の製品差分は import と参照だけ。発見 C の結果と矛盾しない。
  - 後続スライスへ移送する指摘 3 件（DS-R1 の後続 2 件、R4 が 1 件）: 保持容量 256 が `TelemetryStore` の既定値、`ElasticTelemetryPushService.RetainedTelemetryCapacityHint`、`TelemetrySessionAttributesStore.MaxSessions` に別々に書かれ、移設で assembly をまたぐ対応になった。残りの Store を移すまで `DebugStudio.Core.Stores` と `DebugStudio.App.Core.Stores` の両方の import が要る。`Changed` の購読先の例外が Router の受信イベントを止め、自動保存へ届かない経路は基準版から残る（R4）。
  - 見られなかった範囲: ビルド、テスト、TRX、生成 JSON、CI のログ、DebugStudio と `debugstudio.yml` の外の file。
  - 担当・モデル: Claude Opus 5.6（Claude Code）の新しい session。計画と主な実装の OpenAI GPT-6 とは別系列。発見 C、workflow のコメント 2 行を書いた進行役とは同じモデルで、共通の盲点があり得る。
- 証拠の監査: 完了。**PASS**。阻害指摘なし。
  - 取得: 判定 C と同じ bundle を別セッションで fetch し、package と manifest の 46 file の hash・size が全て一致、必須の内容を開けた。
  - 結果: AC1〜AC6、I1〜I3、S1 を生の証拠で確かめ、抽出結果の件数・名前・参照・型の比較を原本から計算し直して食い違いなし。実行の対象は implementation head の checkout の DLL で、SDK は両版とも 8.0.302。終了時ハングの例外は使っていない。
  - 後続スライスへ移送する指摘 2 件（DS-R1 の後続）: 一括の保持読み出しを書き換えた後に個別の読み口で読み直す検査はない。実際の App 配線で Store が同一である事はコードの照合だけで、自動テストはない。
  - 残存リスク: 最終 head の CI は監査の対象外で、マージの前に確かめる。実行時に選ばれた .NET 8 のパッチ版は記録に現れない。Cli・Export・Contracts・Server のテストの結果は CI のもの。
  - 担当・モデル: Claude Opus 5.6（Claude Code）の新しい session。実装・レビュー・判定に関与せず、判定の結果を受け取っていない。判定の担当と同じモデルなので、共通の盲点があり得る。
- 突き合わせ（進行役）: 判定 C の GO と監査の PASS に矛盾はない。AC5 の件数の違い（判定 39 件、監査 38 件）は、結合テストの 1 class を数えたかどうかで、どちらも App.Tests の全 266 件の Passed に含まれる。未解決の阻害指摘はない。検証の後に implementation head は変わっていない。
- Phase D: 進行中
