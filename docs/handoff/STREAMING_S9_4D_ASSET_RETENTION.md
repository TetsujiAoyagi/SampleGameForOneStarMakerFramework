# S-9-4d Asset の保持数を DebugStudio で読む

## 0. メタデータ

- type: `slice`
- status: `A`（revision 1、A3 統合案）
- branch: `codex/s9-4d-asset-retention`
- task: `s94d`
- implementation base commit: `4bfbe8e66b7722c5d5301355c0b716dfaf7fb375`
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `high`（共有の Telemetry wire と公開 payload 型の追加、欠測から 0 を判定する境界）
- owner: root
- created: 2026-12-23
- expires: 2027-01-31 または本スライス完了時
- harvest to: [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md)、[DebugStudio CLI](../../tools/DebugStudio/src/DebugStudio.Cli/README.md)、[S-9 program](STREAMING_S9_PROGRAM.md) §3.1 / §9
- Phase A snapshot: 未生成。凍結担当が固定し B / C / 監査担当へ取得案内を渡す。
- Phase B result snapshot / 判定 evidence / C′ blind bundle: 未生成。各工程の出口で必要な相手へ取得案内を渡す。
- 引継ぎ票: Phase A の外部計画レビューで Draft PR の計画と該当コードを確認し、A3 統合担当が所見を反映する。owner の凍結判断まで B は待機。

## 1. 目的と対象外

- 目的: Scene や明示的な所有者が資産を手放した後、まだ誰が何件保持し、Content Directory に何件の token と登録 session が残るかを、DebugStudio の保存記録から時系列で判断できるようにする。
- 利用者: OSM を使うゲームの開発者と、開発者に代わって DebugStudio の保存記録を読む診断担当。
- 対象外: native の物理常駐・Unity Object 数・memory bytes の測定、任意の時点の完全な操作履歴、残数からのリーク自動認定、保持資産のキー一覧、資産寿命や解放の修正、専用 UI・録画コマンド、Player 検証、参照フライト。既存の `osm.scenes` の管理集合と Scene の記録を併読する。
- 現況: [Program §4 の L3 と §9](STREAMING_S9_PROGRAM.md) の担当。依存の S-9-4b は PR #234 でマージ済み。S-9-4a #319 と S-9-4c #324 もマージ済み。後二者の新機能は依存に加えない。`IAssetDiagnostics.GetOwners` はキー指定、`GetOwnedAssets` は owner 指定で元キーを重複排除する。`AssetRegistry` 自身には取得ごとの `LoadedAsset.Owners` と registry entry がある。`ContentDirectorySession` には `_liveTokens`、`_pendingOperations`、後始末の再試行、`ContentDirectoryLayers` の登録台帳があり、App の `AssetManagement` には現在 attach されている port が 0 または 1 つある。`TelemetryLevel`、DebugSocket、DebugStudio 保存、CLI のセッション・名前検索は既存経路を使える。production の標準 initializer は resident cache を構築しない。
- UC ごとの入力

| 操作 | 誰がいつ選ぶもの | 機械が決めるもの | 目的との関係 |
|---|---|---|---|
| 観測する | 開発者が既存の DebugSocket 保存設定と Telemetry Level を選ぶ | 既定の Summary/Verbose で採取。対象 owner、session、保持数は既存台帳、採取間隔は既定値から決まる | 対象を事前宣言せず、解放後に残った owner を探せる |
| 保存記録から調べる | 診断担当が保存ファイルと session を選ぶ。個別検索では既存の名前・対象フィルタを使える | CLI の保存行に対象 owner、観測時点と集約件数が含まれる | 同一 Play の前後を比較し、再起動や古いファイルの値を混ぜない |

## 2. 意思決定と受け入れ境界

**問い**　通常の Runtime が持つ資産台帳と attached Content Directory の残りを、解放の前後に DebugStudio の記録から区別できるか。

### 進める最低条件

- **I1 所有の意味**　同じ資産の共有、最後の解放、Scene/Bind の一括解放、cache 退避で、owner の取得数と registry entry 数、directory token 数が混同されない。範囲は `Acquire`、`Release`、`ReleaseSceneOwned`、`ReleaseGameObjectOwned`、`ReleaseAllAssets`、`ReleaseOrStore`、`TryTake`。既存の違反した handle 再解放、OSM 外のロードは検査対象外。
- **I2 Directory の境界**　空の attached session、未 attach、後始末中、観測できない port が同じ成功の 0 に見えない。attach、明示 close の ResourcesInUse、native release/unregister 失敗、取消後の後始末、Play 停止の detach が主張を崩しうる。範囲は `AssetManagement.ContentDirectory`、session と layers の現在の ledger。起動前に失敗した未 attach 登録や detach 後の process-wide rollback 台帳はここから観測しない。
- **I3 観測の影響**　Off で採取、行/ID の構築、sink 呼び出しを行わず、採取の有無で所有・解放・登録の結果が変わらない。候補経路は tick 登録・解除、sink 例外、Play の再開、Unity main thread からの読み取り。OSM の既存 lifetime 操作と他の telemetry の費用は残る。
- **I4 欠測**　保存行の欠落、session の混入、観測間の一過性の変化は、完全な 0 または解放完了の証拠として扱われない。CLI の 0 件、レベル切替、接続前、rolling と queue drop が該当する。
- **E1**　保持時点、解放後の時点それぞれの owner と directory の保持数を明示した保存行を、既存 CLI で比較できる。AssetRegistry と Directory の両方に相互に独立した意味を持たせる。

### 受け入れ条件

| 条件 | 観測するもの |
|---|---|
| AC1（I1） | `registryEntries` は registry のアセット/instantiate entry の件数（Scene 本体は別）。`ownerRefs` は `LoadedAsset.Owners` の出現回数。同一 owner の同一資産の二重 Acquire は 2、別 owner と共有する同一 entry は 1。App/Manual/Scene(identity)/Bind(entityId) ごとに数え、所有区分別の合計を保持する。App と共有する Scene の解放で Scene は 0、App は残る。最後の owner がなくなり cache に退避した時は registry 0、cache entry は 1。cache 無構成時と構成済み空は別状態。Bind は GameObject を値に持たず ID を文字列化する。各 entry の Owners 数と RefCount の不一致を記録し、その採取を残留なしの判定に使わない。異なる entry 間の差分を相殺しない。 |
| AC2（I2） | 現在の port なしは `NotAttached` と attached session 0。付いているが観測用の値が取れなければ `Unavailable` と session/token 等を省略。未解除 layer 数は `Registered && !Unregistered`。観測可能な session の登録 session 数は未解除 layer が一つ以上なら 1、それ以外は 0。attach と予約返却処理の正常完了確認（`reservationReturnConfirmed`）を別欄にする。全 layer 解除後に返却が例外で終わった場合は登録 session 0、返却正常完了未確認と記録する。この値から gate の登録または OS lease の実残存は推定しない。live token は session が引き渡した token の残りであり asset/instance/scene/cache を横断する。取消が先なら pending と失敗 cleanup を別欄で数え、live 0 のみで静穏と判断しない。解除が失敗してまだ attach されていれば、未解除 layer 数・予約返却確認・閉鎖失敗・後始末の数をそれぞれ読める。`Observed` の中で閉鎖済み（返却処理の正常完了確認あり）・停止中・障害・受付中を区別する。表示状態は `Closed` → `CloseFailed` → `Faulted` → `Stopping` → `Accepting` の優先順。閉鎖済み以外も未解除登録と返却正常完了の確認値を併記し、pending の 0 は供給 worker の停止完了を意味しない。明示 close 成功後の detach を別の時点で読める。 |
| AC3（I3） | main thread の App 常駐の UpdateSystem 要素が、最初の登録活性化以降、単調な非スケール時間で 1 秒以上間隔を空け（最大 1 回/フレーム、停止からの埋め合わせなし）、LateUpdate で読む。観測のために寿命の経路に変更や通知を足さない。Off では Level を見る分岐まで。レベル復帰時に新しい時点を読む。dispose は同期で tick を無効にしてから登録解除する。sink の障害は観測の欠測になり、資産操作を誘発しない。App の lifetime は通常の UpdateSystem gate で初回だけ活性化を待ち、以降は Scene の退場や Gameplay pause で sampler を停止しない。起動で強制的な全登録 activate を行わない。 |
| AC4（I4/E1） | `AssetRetention` Sample を現行 v3 envelope と新規用途別 shape で保存。各採取の `sessionId` + `traceId` と frame を共通にし、各行は異なる producer sequence。Summary 1 行に App/Manual/Scene/Bind の取得数合計を載せる。Scene と Bind は各区分について個別 owner が 64 以下なら正の取得数の行を出し、上限超過ならその区分の個別行を省いて Summary に欠測理由を載せる。1 採取は最大 129 行（既定 socket queue 1024、配達の保証は別）。完全性の読み方は下記。snapshot 間の一過性の変化、Play 停止後、process 全体の native 予約は記録の範囲外。 |
| AC5（E1） | Installed Built Play で、App が保持する Directory の bootstrap map を同じ key/表現で `AssetOwner.Scene("Title")` として 1 回取得し、保持中の採取を保存した後に、既存の SceneDirector 入口からその Title を unload する。追加取得の前後で Title の取得数が +1、App 件数・registry entry 数・Directory token 数は同じ。該当個体の unload 成功後の完全な採取で Title は 0、App の既存保持と Directory session は残る。Scene 本体も解放されるので、問うのは unload 後の token の絶対差ではなく、App の map を含む live token が残ること。Manual/Bind、Directory close/失敗の厳密な系列は AC1/AC2 の限定テストで確認する。 |

### 保存行の読み方

1. `--session` と `--name AssetRetention` で今回の全 rolling file を読む。正確な同一行の再読は CLI の既存 producer identity で畳まれる。CLI の終了 0、`--target` で選んだ一部の行、空の結果のいずれからも完全性は決めない。
2. 同じ `sessionId` と `traceId` でまとめ、`AssetRetention` の新しい Shape と Sample のみを対象にする。有効な Summary がちょうど 1 個で、必要フィールドと採取 frame が揃い、registry の不整合が無いことを確認する。枠全体の Summary が欠ければ、その時点を不明として扱う。
3. ある owner の不在を 0 と読むには、その区分が明示的に完全で、予定の一意なキー数、実際の行数、取得数の和が Summary と一致することが必要。Scene/Bind のキーは stage と target の組で、同じ採取の別 producer sequence に同じ owner が出たら（値が同じでも）不成立。その区分の余分な行、欠落、別 frame、件数不正、欠測を無視して 0 としない。上限超過時も Summary の区分別合計は読めるが、その区分の個別 owner は不明。
4. Scene の解放を読む場合は同じ session の該当個体の `SceneUnload/Completed` と管理集合を使い、解放完了フレームより後、同じ identity が再入する前の完全な採取を選ぶ。Scene registry の owner キーは identity 単位。世代の境界を既存の Scene 記録で確かめられなければ個体単位の結論を保留する。Manual/Bind の変化は二つの採取間に幅を持つ。

- 分割の判断: owner と Directory は別々の台帳で読む。同じ問いの時点を答える一連の発行・保存が成立条件であり、縦に分割すると残りの所在を判別できないので 1 スライスにする。
- 後続: S-9-5 は対象 Scene と参照フライトを通した読み方、S-9-6 は Player、S-9-7 は改善の判断。より短い残留、物理常駐、OSM の外側の保持は S-9 program §10 の再評価に送る。
- 判定: AC1〜AC5 の結果・証拠が揃い、現在の問いに致命的な反証がなければ GO。失敗や欠測を含んで揃わなければ NO-GO。GO で追加測定を打ち切る。
- A3 後の例外承認 / 決定記録 / 人間の価値判断が要る未決事項: なし。

## 3. 責務マップ

Unity のパスは `unity/Assets/OneStarMaker/Scripts/` から。新規 Unity ファイルは既存 asmdef 内に置き、対応する .meta を含める。行数は概算。既存の large file は増分の所属する責務を表に記す。

| ファイル | 役割・変更理由・所有権 | 現在 → 増分の見込み / 検証 |
|---|---|---|
| `Runtime/AssetManagement/Internal/AssetRegistry.cs`、`Runtime/AssetManagement/AssetManagement.Retention.cs`（新規）、`Runtime/AssetManagement/Internal/AssetRetentionSnapshot.cs`（新規） | Registry に owner の走査と値の集計。Kind/ID へ投影し、BoundObject を含む AssetOwner 自体を集計キーにしない。AssetManagement の partial が同一 stack で cache と Directory の値を付けて immutable snapshot を返す。App/Manual/Scene/Bind の所有元は既存台帳。backend を呼ばず公開 C# API は増やさない。 | 225 +40、0 +45、0 +65。既存 asset/owner fixture と実装作法の同じ境界に置く。 |
| `Runtime/AssetManagement/Cache/IAssetResidentCache.cs`、`Runtime/AssetManagement/Cache/AssetResidentCache.cs` | cache が持つ entry count の内部読み取り。未実装 port は不明を返す。対象を退避したままの owner 数と区別する。 | 29 +4、282 +3。cache 実体を使う AC1。 |
| `Runtime/AssetManagement/Internal/IContentDirectoryBackend.cs`、`Runtime/BuildContent/ContentDirectorySession.cs`、`Runtime/BuildContent/ContentDirectoryLayers.cs` | port に任意の内部 snapshot を足す。Session は既存 token/pending/cleanup count と状態だけ、layers は既存 lock 下で未解除の登録数と予約返却状態だけを値で返す。登録ポリシー、lease、アクティブ session は従来の所有者に残る。 | 39 +12、775 +15、703 +17。大きい既存 2 型の変更は持っている状態の読み口だけ。別の登録/解放サービスに分割しない。Fake native の失敗と実 built の取得で検証。 |
| `Runtime/AssetManagement/AssetRetentionTelemetry.cs`（新規）、`Runtime/AssetManagement/AssetRetentionSampler.cs`（新規） | 前者は snapshot を v3 Sample に写す薄い adapter。後者は App 寿命の Tick/頻度と停止だけを担当。どちらも Registry や native を操作しない。分類/集計は adapter に持たせない。 | 0 +95、0 +90。静的な record 変換と時刻を注入するテスト、既存 UpdateSystem 経路。 |
| `Runtime/Bootstrap/AbstractApplicationInitializer.cs`、`Runtime/Bootstrap/FrameworkServiceSet.cs` | diagnostics の App 要素を一度登録し teardown で asset と coordinator より前に止める。標準の `UpdateSystemRuntime.RegisterElement` を使い、SceneDirector の bind と最初の Scene の間に 1 回登録する。専用の内部 layer ID（`OneStarMaker.AssetRetention`、順序 70）は Gameplay pause と共有せず、既存レイヤーの仕様や順は維持する。最初の安定 frame の通常 gate に従う。登録失敗では診断を使えないことをログに残し、app 起動を止めない。停止時は所有 coordinator の registration を、先に sampler を無効化した後で外す。 | 1555 +8、98 +7。initializer は配線追加だけ、fixture で登録と無効化の境界を確認。 |
| `Foundation/Telemetry/TelemetryEnums.cs`、`Foundation/Telemetry/TelemetryPayload.cs`、`Foundation/Telemetry/AssetRetentionFields.cs`（新規）、`Foundation/Telemetry/JsonFileTelemetrySink.cs` | StartType と Shape に末尾追加し、`TelemetryKindRules` で AssetRetention の既定を Sample にする。用途のフィールド群を Value に保持する。既存 enum 値、common envelope、既存公開メソッドの署名を維持する。Foundation と Runtime の境界に必要な DTO と factory は FrameInterval と同じ公開面に限定し、台帳・取得 API は内部に置く。Shape ごとの nullable を維持し、logger の構造化出力も同じ意味。 | 既存 enum +2、412 +28、0 +55、203 +35。payload copy と nullable を roundtrip で確認。 |
| `Foundation/DebugSocket/DebugTelemetryPayloadV1.cs`、同 `.Mapping.cs`、`tools/DebugStudio/src/DebugStudio.Contracts/Protocol/DebugTelemetryPayloadV1.cs`、`tools/DebugStudio/src/DebugStudio.App/Core/Stores/TelemetryStore.cs`、同 App `Core/Services/TelemetryRecordExportMapper.cs`、`tools/DebugStudio/src/DebugStudio.Export/Models/TelemetryExportPayload.cs` | 現行 v1 DTO の optional property と copy/export を通す。Unity から型の依存を追加しない。DebugStudio CLI 自体は payload raw 行を通す。 | 174 / 131 / 173 / 323 / 222 / 106 に各 +15〜36。既存 FrameInterval の通し方と同じ責務で追加、巨大な既存 mapper/store から別責務を切り出す変更は伴わない。.NET roundtrip/export/query。 |
| `unity/Assets/OneStarMaker/Tests/AssetManagement/AssetRetentionTests.cs`、`unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.Retention.cs`、`tools/DebugStudio/tests/DebugStudio.App.Tests/AssetRetentionExportTests.cs`（新規）、`tools/DebugStudio/tests/DebugStudio.Cli.Tests/TelemetryNdjsonReaderTests.cs` | 恒久 fixture。native fake の手元の観測、同じ件数への roundtrip と null/0、CLI の保存行検索と typed payload の重複。 | 0 +240、0 +180、0 +100、373 +65。既存 test assembly 内。 |
| `tools/Harness/s94d-asset-retention.ps1`（新規）、Telemetry v3 / CLI README | Scenario モジュールで実経路だけを検証する driver と、行の意味・欠測の読み方。 | 0 +150〜260、既存 docs に各 +20〜40。S-9-4a/c の必要な入口を使い、既存 driver のケースをコピーした専用基盤は作らない。 |

## 4. 実装計画

1. 所有者、registry、cache、attached Directory の immutable 値を作る。列挙は Unity main thread の非 await 区間で一回。Session の値は既存の同期/Volatile 読み範囲内で読み、layers では未解除数と返却処理の正常完了確認を既存の同じ lock 区間から得る。native 割り込みや backend callback は対象外。registry の owner 探索に `GetOwnedAssets` を全 owner 分繰り返さない。
2. Level ゲートと App 寿命の sampler を配線。capability が無い port ではそのブロックを欠測とする。Summary と owner 行の意味が混ざらない optional payload mapping を足す。Summary は registry entry、区分別取得数/個別行数または欠測理由/RefCount 整合、cache 状態/件数、directory 状態/session 数/token 数/未解除 layer 数/pending 操作/失敗 cleanup を持つ。owner 行は stage に Scene または Bind、target に Scene identity または Bind ID、所有取得数を持つ。64 を超えた区分の辞書を拡張しない。区分の合計と整合の検査は全 entry で続ける。スナップショットに GameObject、backend、session、asset key を保持しない。sample trace は既存 ID 生成口から取得する。
3. 既存保存モデルと CLI で `AssetRetention` を検索する。runtime 側の診断 command や UI は対象外。
4. B から A に返す条件: 新しい寿命、ロック、§3 を超える公開 API または asmdef 参照、登録所有者または Scene/Asset の release フローに変更が要る場合。観測だけで既存台帳の意味を満たせない場合も返す。Unity C# は `#nullable enable`、Unity Object の破棄判定は overloaded null 比較、同期区間の read を main thread に限定、Game/Editor の依存追加なし。

## 5. テストとレビュー計画

- 差し戻しの起点 filter: `OneStarMaker.Tests.AssetManagement.AssetRetentionTests|OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests`。既存の owner/cache と affected mapper テストを差分の参照から加える。
- 判定必須 Unity 限定 run は `pwsh tools/run-tests.ps1 -WithGraphics -Filter <下記 5 leaf の完全名を正規表現でリテラルにして末尾にアンカーを付け、| で連結したもの>`。XML で名指しの leaf と Passed を確認する。合成 frame の時刻は注入、待機は既存の gated UniTask。

| 条件 | テストの完全名・機械証拠 |
|---|---|
| AC1 | `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.SnapshotCountsSharedAndReleasedOwners`（App/Manual/Scene/Bind、重複、解放、cache、Owner と RefCount の不一致、区分ごとの 64/65 境界） |
| AC2 | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.RetentionSnapshotDistinguishesUnavailableLiveAndClosed`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.RetentionSnapshotPreservesFailedAndCanceledCleanup`（AM 越しに未添付・観測不可・attach、受付停止と worker 待ち、unregister 失敗、retry、detach、Play 停止を読む。fake native の call 列と、取消 → pending → cleanup 失敗 → retry、全 layer 解除後の返却例外は純粋値の分類 fixture に分け、登録 session 0、CloseFailed、返却正常完了未確認を検査。予約の故障を注入する新しい寿命 seam は加えない） |
| AC3 | `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.SamplerSkipsOffAndStopsOnDispose`（Level/時計、間隔、再開と dispose）と `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.RegisteredSamplerStartsWithStableActivationAndStopsBeforeAppRelease`（実 coordinator 登録、初回 gate、pause、dispose、同じ backend trace） |
| AC4 | .NET `AssetRetentionExportTests` と `TelemetryNdjsonReaderTests` の保持数用 fixture。null/0 と新規 Shape の全 property、既存 Shape、セッション選択、同一 producer identity の同値重複と新規フィールドだけが違う競合、欠落ケースで CLI が返す元の行を検査する。完全性の判断は CLI テストに仮定せず、AC5 の判定担当が上記の読み方で行う。 |
| AC5 | Windows Editor の Built Play 1 回。Scenario の生観測と DebugStudio 保存 NDJSON/CLI の stdout。 |

- 判定 C の誤った実装の patch は下記の 3 件。patch ごとに表の leaf だけを選ぶ（正規表現で完全名の末尾まで一致、描画あり）。patch と実 XML は evidence bundle に置く。

| patch の言明 | 破る条件／赤になる完全名 |
|---|---|
| 同一 owner と同一 key の複数 Acquire を 1 と数える | AC1 ／ `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.SnapshotCountsSharedAndReleasedOwners` |
| live token が 0 の時に、取消後の失敗 cleanup も 0 と報告する | AC2 ／ `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.RetentionSnapshotPreservesFailedAndCanceledCleanup` |
| Off の判定より前に本物の snapshot 取得を呼ぶ | AC3 ／ `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.SamplerSkipsOffAndStopsOnDispose` |
- 全回帰ゲートの適用除外: なし。読みの工程が完了した最終 head で空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を 1 回、Inconclusive 0。判定 C の限定 run と分ける。既知の Null-device の 25 件は描画なし実行時の Inconclusive として扱い、描画条件の代わりにしない。
- T0: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef origin/develop`、DebugStudio App/CLI の該当 .NET test。Phase A は docs-audit と差分の確認。

### 操作・実行時の検証経路

B 後の動作確認担当は Phase B の head で下記コマンドに `-SmokeOnly` を追加し、既存 Built route、Title 到達、`AssetRetention` の保存までを軽く確認する。driver の本番 case にこの止め位置を設ける。別 session の判定 C 実行担当は `pwsh tools/Harness/s94d-asset-retention.ps1 -Commit <対象SHA> -RunId <固有ID>` の `built-play` case で生証拠を取る。driver は [Scenario](../../tools/Harness/README.md#実機の検証の-scenario) を使う。Editor 版は ProjectVersion、UI あり。S-9-4a/c で成立した installed Built の fixture と route selector を利用する。観測 Level は Summary。DebugStudio App `--listen` の loopback 受信と保存を開始し、起動した host が既存の 5011/5012 listener を持つこと、前回 run の rolling data を混ぜないことを確かめる。使用中の Editor または既存 host のポートがあれば、それらには触らない。

- preflight は Play entry record が Built、run purpose が `spring-planner-whitebox`、既存の `StandaloneWindows64-Player` installed revision を正規 Built selector が検証して選んだこと、overlay が登録されていないこと、`osm.scenes` で Title が Stable かつ個体が取れること、Runtime session と Level/送信が実際に有効なことを保存する。同じ記録に revision、whole/units、選択 digest を採れる範囲で残す。前後比較は単一 Play 内なので whole/units のどちらも可。build target や採用 revision、利用する plan/digest の種類が判定できる記録を保存する。実際に取得できない欄には理由を書く。候補なし・不足ならこの経路は不成立とし、別の成果物を暗黙に Build して置き換えない。
- 検証専用の Editor eval で `SampleGame.DependOnAll.AppInitializer.s_instance` と base の protected `AssetManagement` / `SceneDirector` を読む。通常の bootstrap が App で取得済みの `DirectoryBootstrapKeys.SceneResourceMap` / `DirectoryBootstrapKeys.Representation` を公開の `LoadContentAssetAsync<SceneResourceMap>(..., AssetOwner.Scene("Title"))` で 1 回だけ追加取得する。取得完了/例外と frame を操作 ID 付きの signal で記録する。書き込み eval は一回だけ送信し、応答が遅れた場合も read/wait で同じ ID の状態を読み、操作を再送しない。取得開始 frame より前に baseline、取得完了 frame より後かつ unload 開始 frame より前に保持中の完全な標本をそれぞれ確認する。操作 marker と同じ frame は比較に使わない。
- 同じ Title 個体がまだ Stable であることを再照合してから、`SceneDirector.UnloadScene("Title")` を一度だけ呼ぶ。完了/例外と frame を記録し、`SceneUnload/Completed` の対象と instanceSequence、`osm.scenes` で旧個体が居ないこと、unload 完了 frame より後かつ同じ identity の再入前の完全な標本を取る。Scene scope が返す handle を手動 Release しない。失敗時は Scenario が所有する Play を通常終了して既存の teardown に任せる。経路の途中で対象が変わる、期限切れ、または操作が終端しない場合は証拠不成立。
- DebugStudio の flush と終了を確認後、今回の offset 以降の全 rolling file を保全し、`debugstudio-cli telemetry --input <file> [--input <file> ...] --session <今回のsessionId> --name AssetRetention --name SceneUnload` の stdout と stderr を保存する。観測の待ち合わせは session、frame と信号による。観測用の driver は時点と生の結果を取り、件数の合否は判定 C が直接照合する。実行担当は対象 head、Play identity/revision/level、Unity/DebugStudio ログと driver.jsonl、操作結果と frame、offset、原 NDJSON と CLI 出力を同じ evidence bundle に保存し、C が取得できる案内を渡す。

- 未知経路: 今回の protected accessor、Map の追加 Acquire、Title の明示 unload、完了 frame の取得は未確認。Unity を要するので判定 C 実行担当が最初に確認する。基盤側は直近の Built Play 事例を利用する。A3 統合時に既存 driver の dry run は専用 checkout が無い事前検査で停止した。B は新しい case の動作確認の前に専用 checkout の用意と dry run を行う。検証 fixture の不成立は実装の欠陥と分け、既存 harness の許容範囲で修正する。成立条件が変わる場合は A へ返す。
- 高コスト証拠: なし。既存 installed Built を再利用した一回の短い Play で、新規 Build は前提にしない。期待値は操作列と native fixture の結果で導く。
- 人間が判断する見た目 / 判定 C 用の offline 照合 script: なし。
- A0/A1: Codex（OpenAI）。発見 C、独立実装レビュー、別 session の判定 C、証拠の監査、全回帰ゲートを実施。独立側には設計・実装・一次所見に関与していない担当を確保し、当該工程の担当と系列を記録する。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー: Codex（OpenAI、別 session）、§1 の目的と利用者の原文のみ。入力 SHA-256 `8be33539053cc9e6b015081077739f14cc19786f76bf3f3353481ab387522d99`。保証すべき点は、解放後を読む境界、同名の扱い、保持数の単位、欠測と 0 の区別。専用の宣言・手動マーカー・リーク自動判定は不要との所見。
- アーキテクチャゲート: Codex（OpenAI GPT-6 系、別 session）。固定 base `4bfbe8e66b7722c5d5301355c0b716dfaf7fb375`、A1 copy SHA-256 `d5b6052ace2fc2b851d3b8d2dd58ad9bcb7118f6033848bf6e97d5fc98aa0373`。checkout の HEAD と clean 状態、copy の hash を照合。台帳の責務配置、App の sampler、保存 adapter の分離を支持。Directory の状態、活性化、CLI 検索と完全性判定、実機 fixture の経路に阻害指摘。
- A0 代替構成: Codex（OpenAI GPT-6 系、別 session）。A0 の目的・利用者・現況・境界だけを入力に、同期採取と 1 NDJSON 行、登録 layer と予約の区別、同じ native 資産を Scene/Manual で共有する実機 fixture を提案。A2 の所見は相互に渡していない。同系列のため共通の盲点はあり得る。

**A3 統合担当 Codex（OpenAI）の採否**

| 観点 | 採否と反映 |
|---|---|
| 目的 | 採用。既存の unload 終端と管理集合で Scene の解放後を特定し、同名 Scene の再入と欠測の読み方を §2 に追加。全操作の記録と新しいマーカーは採用しない。Manual/Bind は採取区間内の変化として読む。 |
| Directory と owner の境界 | 採用。AC1/AC2 に同じキーの重複、各 entry の整合、token/未解除 layer/予約返却確認の区別、停止・失敗・再試行を記載。限定再レビューの指摘を採用し、`ReservationLease.Dispose` が release 中の例外より前に gate の登録を外す場合を踏まえ、正常完了未確認を予約保持に読み替えない。実 AM fixture は unregister 失敗と retry、全 layer 解除後の返却例外は値の分類で検査。 |
| App sampler の配線 | 採用。既存の通常 activation へ登録し、起動初期に強制 activate する案は、他 layer まで活性化するので不採用。登録を bind 直後に行い、初回観測の範囲と同期無効化の検証を §3/§5 に記載。 |
| CLI と wire | 採用。通常の CLI は検索を担当し、具体的な欠測・完全性の判断は指定行の照合に置く。既存 v3 の optional field の追加で互換性を維持。代替の 1 行に owner 配列を持たせる案は既存の target 検索で個別行を扱えず大きい payload を作るため不採用。Scene/Bind 別の上限を置いて区分合計は残す。 |
| 実機の共有 owner | 採用。提案の共有 Acquire は、実 App が保持する map と Title の Scene owner の組で実施する。Manual/Bind と全 Directory close まで同じ Play で駆動する案は、限定 fixture で確認できるため不採用。Built 選択条件、marker の順、mutation eval の再送禁止と該当 Scene 個体の照合を記載。 |
| レビュー・判定の深さ | 共有 payload の追加と欠測の境界から high に更新。独立レビューと証拠監査、誤りを検出する限定 patch 3 件を追加。 |

アーキテクチャの限定再レビュー（修正版 copy SHA-256 `a85970e41fb1c305a8cb7e74dfcf59d384de5a463a7a2ca2adf62ec87eee8843`）で AC3、AC4、AC5 の初回指摘の解消を確認し、AC2 の予約返却確認の修正を追加した。外部計画レビューは Draft PR で実施する。目的と利用者の原文は A2 と同一。

## 6. Phase B 実装結果

未着手。動作確認も未実施。

## 7. Phase C

- 発見 C / 判定 C / 全回帰ゲート: 未実施

## 8. Phase C′

- 独立実装レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

未着手。
