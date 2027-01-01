# DS-R1 初回: Telemetry の保持を Core へ移す

## 0. 状態と引継ぎ

- type: slice
- status: A。revision 2、A3 統合案。外部計画レビュー・凍結前。
- branch: `codex/debugstudio-refactor-r1`
- implementation base commit: 226549ae65de2725e649cb9a1d0e3ca072f75506
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: high（App から新しい assembly への参照と共有型の配置を変える）
- owner: root（依頼者）
- created: 2027-01-01（JST）
- expires: 2027-03-31 または置換時に再評価
- harvest to: [全体計画](DEBUGSTUDIO_REFACTOR_PROGRAM.md) §4・§6 と [DebugStudio の現況案内](../../tools/DebugStudio/README.md)
- Phase A snapshot: 未生成。固定する計画本文は Git 上の承認版を用いる。別添の機械向け期待値・照合スクリプトは該当なし。
- Phase B result snapshot / evidence bundle / C' blind bundle: 未生成。判定・監査は対応済み Windows の担当に引き継ぎ、実行ログと TRX は既存 Artifact Storage のローカル固定と取得案内を用いる。
- Workflow task `ds-r1`: Cloud Linux の開始入口が `store-root-unavailable` を返した。対応済み Windows の担当が通常の開始を成立させてから Evidence を扱う。
- 引継ぎ票: 次は外部計画レビューと、担当による実行・取得経路の確認。owner の承認対象はその反映後の revision。凍結承認、担当、引継ぎ commit が揃った後に B へ渡す。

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
| AC1 参照と型の所在 | 3 型の定義が Core のみに存在し、Core のテストは Linux で実行できる。Linux filter に Core と Core.Tests が含まれ、Windows solution の既存構成にも両方を登録する。App ソースのリンクや WPF を含むテストが通過しても不合格 | S1、I3 |
| AC2 通知・容量・コピー | 履歴 2・保持 3、両種別を 4 件ずつ交互に追加。追加ごとに観測した `Changed` の値と返値が同じ内容で、最新・累計・保持数を見られる。最近は新しい順で 4,3、保持は古い順で 2,3,4。保持の個別・一括読み口で同じ値。受信 object や保持読み出しの envelope、複製される Payload の内容を変更しても再取得の値を汚さない。片方の追加で他方の件数が増える、Telemetry 単独の追加で通知が出ない、保持列が同じ上限・順序と誤認される場合は不合格 | I1 |
| AC3 Reset | 旧値を両種に投入し、Reset の返値と通知で両件数ゼロ・最新値 null・両履歴と両保持が空。取得後の再追加は件数 1 から始まる。片方だけ空、Reset の通知なし、旧値の再出現は不合格 | I1 |
| AC4 App の配線と接続試行 | 実際の App 配線の生成箇所を差分で確認し、上記 5 箇所への同一インスタンスを確かめる。Windows の App.Tests で実 `SessionService`・`SessionResetPolicy`・Router とテスト用 transport を使う。両種の旧値を仕込む。成功ケースは transport `ConnectAsync` の入口で旧値が消えたことを確認し、同じ呼出し内で識別可能な両種の新値を送って接続後に件数 1・保持に新値だけを観測する。失敗ケースは入口で同じ空状態を確認して既知の例外を返し、呼出側にその例外が届き、旧値が復活しないことを確認する。接続の完了後に初めて空にする、または別 Store をクリアする実装は不合格 | I2 |
| AC5 表示・出力・自動保存 | 既存の VM、手動出力、Elastic、NDJSON 検査を実行する。手動出力は保持中の両種、Elastic は現行の Telemetry のみ。Rolling NDJSON は Router から受信し、保持列や画面選択に依存せず flush する。基準版で通る保存・出力のテストが退行する場合、または自動保存を Store の保持から流す構造に変わる場合は不合格 | I2 |
| AC6 検査の継続 | 3 件の Store 専用検査を移動先へ 1 対 1 で対応させ、移動先の TRX で 3 件とも Passed を確認する。App の無 filter discovery でそれ以外の名前を維持する。Windows CI の既存の全 solution 実行と、非ゼロ終了時の救済に使う 325 件下限を維持し、期待 TRX 数を 5 から 6 にする。限定 run の TRX は限定対象の実行を証明し、全 solution の対象維持は定義と discovery で判定する | I3 |

- 後続へ送る問い: 残りの Store・モデル・検索の閉包と通信の契約・振分けの移設は DS-R1 の後続。R4 は表示向け通知・終了とドック。保存ログ解析の利用先と移設は独立した DS-R2。
- A1 の分割判断: DS-R1 全体のうち保持の 3 型を 1 スライスにする。交通整理や UI の寿命を変えずに移設を判定できる。3 型は同じ依存・同じ契約なので同時に移す。検査と solution・CI 配線は移設の成立を観測するため同じ差分に含める。
- 判定: AC1〜AC6 が同じ GO 候補 head の証拠で成立すれば GO。反例があれば NO-GO。必要な Linux / Windows 実行または証拠の取得が未成立なら判定 C を未完了として止める。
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
| `DebugStudio.sln` / `DebugStudio.Linux.slnf` / `.github/workflows/debugstudio.yml` | Windows の全 solution、Linux での WPF 非依存の入口、CI 下限。既存 job と Windows の対象を保持 | 205 / 17 / 145 行に約 +24 / +2 / ±3 行 |
| `README.md` | 現況案内。移動する型・テストへのリンク、プロジェクト構成・検査の所在を製品差分と合わせる | 79 行に約 +2 行 |

## 4. 実装順

1. 現行 Store とテストの参照を `rg` で再取得し、3 型を `Core/Stores` へ移す。App とテストは namespace の import を更新し、移動元の定義を消す。状態更新のコードは本体差分で照合する。
2. Store 専用の既存検査を移し、Core の通知・保持・コピー・Reset、App の接続試行前リセットの不足分をテストで補う。表示・Export・Elastic・NDJSON の既存テストは App に置く。テスト名の移動対応を実装結果に記録する。
3. Windows solution と Linux filter、Windows CI の期待本数を更新する。`DebugStudio.App.Tests` が必要とする Store は App からの推移参照で解決する。Core 側または既存ライブラリから App への新規 edge が必要になったら停止する。
4. 現況案内の移動先リンク、参照とプロジェクト数、追加した検査の所在を同じ実装差分に入れる。Windows / Linux の限定コマンドと機械検査で確かめ、型の利用箇所 (`rg`)、`.sln` / `.slnf` / `.csproj` / workflow 差分で範囲を照合する。Phase D では全体計画へ結果と残りの入力を残す。

## 5. テストとレビュー計画

### 検査と証拠

- 起点 filter: Core.Tests は Store の 2 クラス全件。App.Tests は下表のテストクラス。差し戻し時は変更した member の既存テスト参照を足す。
- 判定では各 AC の結果をテスト名で照合する。既存のクラス指定はそのクラスの全テストを意味する。固定 base と候補 head の App.Tests と、候補 head の Core.Tests に同じ SDK で `dotnet test <project> -c Release --list-tests` を実行する。App の名前集合の差を、3 件の移動と 2 件の追加に照合する。候補 head の一覧から限定 filter の対象を取り、TRX の実行名と比較する。xUnit の theory が展開した行は元の完全名と引数で識別する。`--list-tests` の成功だけや件数だけは合格を示さない。

| AC | 判定必須の実行・確認 |
|---|---|
| AC1・AC6 | `dotnet build DebugStudio.Linux.slnf -c Release`。参照グラフ・TFM・ソースの定義と配線を Git の完全 diff から照合。Windows solution の `ActiveCfg` と `Build.0`、Linux filter、CI の期待本数と下限、移動対応、App の名前集合を照合。名前の差は移動した 3 件と計画上の追加分だけ |
| AC2・AC3 | `DebugStudio.Core.Tests.Stores.TelemetryStoreTests.ChangedReportsEveryAppendAndSeparateHistoryAndRetention`、`DebugStudio.Core.Tests.Stores.TelemetryStoreTests.RetainedReadsDoNotShareMutableEnvelopeOrPayload`、`DebugStudio.Core.Tests.Stores.TelemetryStoreTests.ResetClearsBothKindsAndNotifies`。`DebugStudio.Core.Tests.Stores.TelemetryStoreCloneTests` のカメラ・Kind/Payload・相関の既存 3 検査。移動した 3 型は namespace・コメントを除いて実行コードを基準版と比較し、通知がロックの外、保持 2 列の複製が同じロックの中にあることを読む |
| AC4 | `DebugStudio.App.Tests.TelemetrySessionIntegrationTests.ConnectResetsBeforeTransportCanDeliverNewData`、`FailedConnectLeavesBothKindsReset`。実 App 配線の差分照合も必須 |
| AC5 | `DebugStudio.App.Tests.Features.Telemetry.TelemetryWindowViewModelTests`、`DebugStudio.App.Tests.Services.TelemetryExportServiceTests`、`DebugStudio.App.Tests.Services.ElasticTelemetryPushServiceTests`、`DebugStudio.App.Tests.TelemetryPersistenceServiceTests`、`DebugStudio.App.Tests.FrameTelemetryExportTests`、`DebugStudio.App.Tests.AssetRetentionExportTests`、`DebugStudio.App.Tests.CorrelationExportMapperTests`。App の製品差分は import と参照配線だけであること、Router が受信 envelope を発行し保存がそのイベントを購読することを基準版と照合する。基準版で Store を組み立てる結合テストの追加実行は変更参照に沿って絞る |

- 実行手順: 別セッションの判定 C 担当が、固定した clean checkout、.NET SDK 8、Release で `tools/DebugStudio` を起点に実行する。`$resultsDir` は実行ごとに用意する空ディレクトリの絶対パス。App は Windows Desktop Runtime 8 のある Windows で実行する。ネットワーク・資格情報を使う実サービスへの接続は不要。App.Tests のフェイクと一時ディレクトリを使う。

```powershell
dotnet test tests/DebugStudio.Core.Tests/DebugStudio.Core.Tests.csproj -c Release --filter 'FullyQualifiedName~DebugStudio.Core.Tests.Stores.' --logger 'trx;LogFileName=core.trx' --results-directory $resultsDir
```

```powershell
$classes = @(
    'DebugStudio.App.Tests.TelemetrySessionIntegrationTests',
    'DebugStudio.App.Tests.Features.Telemetry.TelemetryWindowViewModelTests',
    'DebugStudio.App.Tests.Services.TelemetryExportServiceTests',
    'DebugStudio.App.Tests.Services.ElasticTelemetryPushServiceTests',
    'DebugStudio.App.Tests.TelemetryPersistenceServiceTests',
    'DebugStudio.App.Tests.FrameTelemetryExportTests',
    'DebugStudio.App.Tests.AssetRetentionExportTests',
    'DebugStudio.App.Tests.CorrelationExportMapperTests'
)
$filter = ($classes -replace '^', 'FullyQualifiedName~') -join '|'
dotnet test tests/DebugStudio.App.Tests/DebugStudio.App.Tests.csproj -c Release --filter $filter --blame-hang-timeout 120s --blame-hang-dump-type none --logger 'trx;LogFileName=app.trx' --results-directory $resultsDir
```

- 実行経路: App.Tests は Windows、Linux filter の build と Core.Tests は Linux で実行する。固定 base の Windows CI で既存 solution test の実行を確認した。正式な証拠については、対応済み Windows PC で Linux 実行環境（利用可能なら WSL の Linux 側の clean checkout）から通常の Windows ユーザーが読める出力先へ TRX とログを渡し、Windows の Artifact Storage で stage して、別セッションで fetch・閲覧する経路を候補とする。Stage/fetch は仮想化されていない対応済み Windows process で行う。凍結前に Windows 担当と Linux の `dotnet --info`・出力の受け渡し・同一 PC の stage/fetch の可否を確認する。この経路の疎通は未確認。担当または経路が確保できなければ凍結を保留する。新規テスト自体は B 後に初めて実行可能。
- offline .NET の証拠: 判定担当の手元の実行が必須。既存 Windows CI は成功時の必須 TRX を保存しないため、正式な限定結果の代用にはしない。Linux build は Core 側の証拠とし、Windows の App 結合を別に実行する。Git の対象 SHA、OS・SDK、コマンド・filter、テスト一覧、TRX、生ログを判定 bundle に記録し、監査用の案内では所見を除く。
- 実行費用: Linux filter の build、テスト一覧、Core 限定、Windows 限定を各 1 回（App の一覧は base と候補の 2 版）。計画上限は build 10 分、一覧の両環境合計 15 分、Core 限定 5 分、Windows 限定 10 分。初回総見込み 40 分。実測で上限が上がる場合は実行前に工程の規則を適用する。実機・目視条件、人間の観察、高コスト証拠、判定 C の照合スクリプト、誤った実装の patch はなし。全回帰ゲートは流さない。Unity テストは対象外。
- 機械検査: `git diff --check`、`pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef 226549ae65de2725e649cb9a1d0e3ca072f75506`。Core のテスト用 package の版は既存 .NET テストに合わせる。
- A0 / A1 主担当: Codex、GPT-6、OpenAI。後工程の独立レビューと証拠監査を省略しない。A の執筆・レビューに参加していない別セッションを使う。利用可能なら別系列を充てる。

### 5.1 A2 の独立レビューと A3 の採否

| A2 の観点 | 担当・入力 | A3 の採否と理由 |
|---|---|---|
| 目的 | 独立した Codex セッション（OpenAI GPT-6）。§1 の目的・利用者の原文のみ、SHA-256 `3e5ff63ad939c4ed0e4d9f96fa3c0685af548681ede1b62b021d3dfeffd5228c` | 採用。順序・容量・リセットと従来の利用手順を AC2〜AC5 で確認する。別の履歴、手動同期、リプレイは範囲外。セッションの混在防止は接続試行で保持がリセットされる範囲。自動保存済みの過去データは保持し、保存は受信イベントを使う |
| アーキテクチャゲート | 独立した Codex セッション（OpenAI GPT-6）。固定 base `226549ae65de2725e649cb9a1d0e3ca072f75506`、A1 copy SHA-256 `16db9733f3446b80c8a537be86784ce7f0c610efd6ec8926ec12583ecd14c56d` | 採用。リンク切れと現況のずれを B の同一差分で解消する。検査の発見・限定実行・CI の下限を AC6 で明確化し、ロックと生イベント経路は静的照合を加える。再コンパイルの対象と Linux/Windows の証拠経路を明記する |
| 代替構成 | 独立した Codex セッション（OpenAI GPT-6）。A0 のみ、固定 base `226549ae65de2725e649cb9a1d0e3ca072f75506` | App の Store ファサードは不採用。3 型は Contracts に依存するだけで一体移動でき、状態と通知の間に委譲を足すと購読・寿命の検査が増える。接続試行の入口で旧値を判定する案は採用し、接続後の空状態だけで判断しない |

- A3 統合担当: Codex、GPT-6、OpenAI。各セッションは他の所見と起草会話を受け取っていない。同じモデル系列のため共通の盲点があり得る。目的と利用者の文言は維持。
- アーキテクチャの限定再確認: 同じ固定 base と、他の所見を省いた統合案 copy（SHA-256 `b2d894a2243982aacd3754a2d9d036a958b6197da995ca9de11155b11dbd5109`）で 5 件を再確認。Draft PR 公開を止める指摘はなし。凍結前の実行・取得経路の確認は残る。再確認で指摘された停止条件の記載を Linux / Windows 両方に揃えた。
- 外部計画レビュー: Draft PR で受け付ける。レビュー結果と owner の凍結判断は未記録。

## 6. Phase B と動作確認

未着手

## 7. Phase C

未着手

## 8. Phase C' と Phase D

未着手
