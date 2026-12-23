# S-9-4d Asset の保持数を DebugStudio で読む

## 0. メタデータ

- type: `slice`
- status: `C`（判定 C GO、C′ PASS、描画あり全回帰 PASS。Phase D の保全と引渡し）
- branch: `codex/s9-4d-asset-retention`
- task: `s94d`
- implementation base commit: `4bfbe8e66b7722c5d5301355c0b716dfaf7fb375`
- implementation head commit: `1ec28cc6e3d97563fa466f44fc7c61e884ccd064`
- A3 凍結記録: 2026-12-23 JST、owner の会話指示「2巡目のコメント確認して、blockerなければ凍結しよ。」により revision 2 を凍結。承認条件に照合したレビュー対象 head は `6bcdbe725a09e400595b295eadaab141c0821791`。外部計画レビュー 2 巡目の結論と読み方の明確化は §5.1。
- risk: `high`（共有の Telemetry wire と公開 payload 型の追加、欠測から 0 を判定する境界）
- owner: root
- created: 2026-12-23
- expires: 2027-01-31 または本スライス完了時
- harvest to: [Telemetry v3](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md)、[DebugStudio CLI](../../tools/DebugStudio/src/DebugStudio.Cli/README.md)、[S-9 program](STREAMING_S9_PROGRAM.md) §3.1 / §9
- Phase A snapshot: 同一 PC 用にローカル固定済み（未昇格）。Phase B は `phase-a-revision-2.json` の期待 hash で取得し、凍結 commit の HANDOFF と全 bytes を照合済み。動作確認と後続受取側の照合は未実施。取得案内は handoff-guides の task `s94d`。
- Phase B result snapshot: 初回実装 `8adfa5dea8afc675fc550cc0ad6a29ad4c5d5749` の記録は同じ案内先の `phase-b-result.json`。外部実装レビュー対応差分の検証範囲は §6。動作確認・Phase C 宛て、ローカル固定済み（未昇格）。Phase B の読戻しで選択した全ファイルを照合済み、受取側の照合待ち。判定 evidence と C′ blind bundle は未生成。
- 引継ぎ票: Phase D で判定・監査の 3 取得案内と全回帰の保存・取受け、削除前 HANDOFF を確認する。S-9 program に恒久知見を反映して閉じ、最終 PR head と develop、CI、外部所見を再照合した後にマージする。workflow task の完了配送を確かめ、対象の branch・worktree・E を後始末する。

## 1. 目的と対象外

- 目的: Scene や明示的な所有者が資産を手放した後、まだ誰が何件保持し、Content Directory に何件の token と登録 session が残るかを、DebugStudio の保存記録から時系列で判断できるようにする。
- 利用者: OSM を使うゲームの開発者と、開発者に代わって DebugStudio の保存記録を読む診断担当。
- 対象外: native の物理常駐・Unity Object 数・memory bytes の測定、任意の時点の完全な操作履歴、残数からのリーク自動認定、保持資産のキー一覧、資産寿命や解放の修正、専用 UI・録画コマンド、Player 検証、参照フライト。Scene 個体の境界には Verbose の保存記録を使う。`osm.scenes` は実機 fixture の事前・事後の確認に使う。
- 現況: [Program §4 の L3 と §9](STREAMING_S9_PROGRAM.md) の担当。依存の S-9-4b は PR #234 でマージ済み。S-9-4a #319 と S-9-4c #324 もマージ済み。後二者の新機能は依存に加えない。`IAssetDiagnostics.GetOwners` はキー指定、`GetOwnedAssets` は owner 指定で元キーを重複排除する。`AssetRegistry` 自身には取得ごとの `LoadedAsset.Owners` と registry entry がある。`ContentDirectorySession` には `_liveTokens`、`_pendingOperations`、後始末の再試行、`ContentDirectoryLayers` の登録台帳があり、App の `AssetManagement` には現在 attach されている port が 0 または 1 つある。`TelemetryLevel`、DebugSocket、DebugStudio 保存、CLI のセッション・名前検索は既存経路を使える。production の標準 initializer は resident cache を構築しない。
- UC ごとの入力

| 操作 | 誰がいつ選ぶもの | 機械が決めるもの | 目的との関係 |
|---|---|---|---|
| 観測する | 開発者が既存の DebugSocket 保存設定と Telemetry Level を選ぶ | 既定の Summary/Verbose で採取。対象 owner、session、保持数は既存台帳、採取間隔は既定値から決まる | 対象を事前宣言せず、解放後に残った owner を探せる。Scene 個体の終了と重ねる場合は Verbose を選ぶ |
| 保存記録から調べる | 診断担当が保存ファイルと session を選ぶ。個別検索では既存の名前・対象フィルタを使える | CLI の保存行に対象 owner、観測時点と集約件数が含まれる | 同一 Play の前後を比較し、再起動や古いファイルの値を混ぜない |

## 2. 意思決定と受け入れ境界

**問い**　通常の Runtime が持つ資産台帳と attached Content Directory の残りを、解放の前後に DebugStudio の記録から区別できるか。

### 進める最低条件

- **I1 所有の意味**　同じ資産の共有、最後の解放、Scene/Bind の一括解放、cache 退避で、owner の取得数と registry entry 数、directory token 数が混同されない。範囲は `Acquire`、`Release`、`ReleaseSceneOwned`、`ReleaseGameObjectOwned`、`ReleaseAllAssets`、`ReleaseOrStore`、`TryTake`。既存の違反した handle 再解放、OSM 外のロードは検査対象外。
- **I2 Directory の境界**　空の attached session、未 attach、後始末中、観測できない port が同じ成功の 0 に見えない。attach、明示 close の ResourcesInUse、native release/unregister 失敗、取消後の後始末、Play 停止の detach が主張を崩しうる。範囲は `AssetManagement.ContentDirectory`、session と layers の現在の ledger。起動前に失敗した未 attach 登録や detach 後の process-wide rollback 台帳はここから観測しない。
- **I3 観測の影響**　Off で採取、行/ID の構築、sink 呼び出しを行わず、採取の有無で所有・解放・登録の結果が変わらない。候補経路は tick 登録・解除、sink 例外、Play の再開、Unity main thread からの読み取り。OSM の既存 lifetime 操作と他の telemetry の費用は残る。
- **I4 欠測**　保存行の欠落、session の混入、観測間の一過性の変化は、完全な 0 または解放完了の証拠として扱われない。CLI の 0 件、レベル切替、接続前、rolling と queue drop が該当する。`LoadSceneScopedAssetAsync` が unload 後に完了して `AssetRegistry.Acquire` すると、解放後の一標本が 0 でも後続標本は正になる。`WaitWhileAppendingAsync` の待機は `BeginOperation` より前にあり、Directory の pending 0 だけではこの破れを除外できない。
- **E1**　保持時点、解放後の時点それぞれの owner と directory の保持数を明示した保存行を、既存 CLI で比較できる。AssetRegistry と Directory の両方に相互に独立した意味を持たせる。

### 受け入れ条件

| 条件 | 観測するもの |
|---|---|
| AC1（I1） | `registryEntries` は registry のアセット/instantiate entry の件数（Scene 本体は別）。`ownerRefs` は `LoadedAsset.Owners` の出現回数。同一 owner の同一資産の二重 Acquire は 2、別 owner と共有する同一 entry は 1。App/Manual/Scene(identity)/Bind(entityId) ごとに数え、所有区分別の合計を保持する。App と共有する Scene の解放で Scene は 0、App は残る。最後の owner がなくなり cache に退避した時は registry 0、cache entry は 1。cache 無構成時と構成済み空は別状態。Bind は GameObject を値に持たず ID を文字列化する。各 entry の Owners 数と RefCount の不一致を記録し、その採取を残留なしの判定に使わない。異なる entry 間の差分を相殺しない。 |
| AC2（I2） | 現在の port なしは `NotAttached` と attached session 0。付いているが観測用の値が取れなければ `Unavailable` と session/token 等を省略。未解除 layer 数は `Registered && !Unregistered`。観測可能な session の登録 session 数は未解除 layer が一つ以上なら 1、それ以外は 0。attach と予約返却処理の正常完了確認（`reservationReturnConfirmed`）を別欄にする。全 layer 解除後に返却が例外で終わった場合は登録 session 0、返却正常完了未確認と記録する。この値から gate の登録または OS lease の実残存は推定しない。live token は session が引き渡した token の残りであり asset/instance/scene/cache を横断する。取消が先なら pending と失敗 cleanup を別欄で数え、live 0 のみで静穏と判断しない。解除が失敗してまだ attach されていれば、未解除 layer 数・予約返却確認・閉鎖失敗・後始末の数をそれぞれ読める。`Observed` の中で閉鎖済み（返却処理の正常完了確認あり）・停止中・障害・受付中を区別する。表示状態は `Closed` → `CloseFailed` → `Faulted` → `Stopping` → `Accepting` の優先順。閉鎖済み以外も未解除登録と返却正常完了の確認値を併記し、pending の 0 は供給 worker の停止完了を意味しない。明示 close が成功すると同じ同期区間で detach する。標本は以前の attached 状態から直接 `NotAttached` へ移り得る。`Closed` は観測時点でも attach されていた場合だけ取り得る。`NotAttached` 単独から、初めから未 attach、明示 close、Play 停止のどれだったかは判定できない。渡した token の native Release が失敗すると live token と失敗 cleanup の両方に同じ対象が残り得る。欄はそれぞれの台帳の数で、合算しない。 |
| AC3（I3） | main thread の App 常駐の UpdateSystem 要素が、最初の登録活性化以降、単調な非スケール時間で 1 秒以上間隔を空け、LateUpdate で最大 1 回/フレーム採取する。初回、Off からの復帰、保存上の値が変わった最初の採取、前回発行から 10 秒以上経った最初の採取だけで全行を発行する。停止からの埋め合わせは行わない。変化比較は直前に発行した値と行順に依らない owner 件数で行い、frame・時刻・ID と上限で省略した明細は比較対象外。二つの採取の間で起きて元に戻った変化は記録に現れない。出力を抑えている間も最大 1 Hz の台帳走査は残る。観測のために寿命の経路に変更や通知を足さない。Off は Level を確認して発行再開の印だけを更新する。時計、採取、比較、相関 ID と sink には到達しない。レベル復帰時は再開の印を次の許可された採取まで保持し、その標本を内容にかかわらず発行する。短時間に Off/有効を切り替えても 1 秒の採取間隔を守る。dispose は同期で tick を無効にしてから登録解除する。sink の障害は観測の欠測になり、資産操作を誘発しない。App の lifetime は通常の UpdateSystem gate で初回だけ活性化を待ち、以降は Scene の退場や Gameplay pause で sampler を停止しない。起動で強制的な全登録 activate を行わない。 |
| AC4（I4/E1） | `AssetRetention` Sample を現行 v3 envelope と新規用途別 shape で保存。発行した採取の `sessionId` + `traceId` と frame を共通にし、各行は異なる producer sequence。Summary は同じ App/session 内で発行ごとに 1 増える `snapshotSequence`（初回 1）と、初回または Off を観測してからの再開を示す `observationRestarted`、App/Manual/Scene/Bind の取得数合計を持つ。連番は発行の試行前に採番し、出力を省く採取では増やさない。Scene と Bind は各区分について個別 owner が 64 以下なら正の取得数の行を出し、上限超過ならその区分の個別行を省いて Summary に欠測理由を載せる。1 発行は最大 129 行。変化が続く場合は最大 1 Hz の発行が続き、保持枠と rolling の上限による喪失は起こり得る。完全性の読み方は下記。snapshot 間の一過性の変化、Play 停止後、process 全体の native 予約は記録の範囲外。 |
| AC5（E1） | Installed Built Play で、App が保持する Directory の bootstrap map を同じ key/表現で `AssetOwner.Scene("Title")` として 1 回取得し、保持中の採取を保存した後に、既存の SceneDirector 入口からその Title を unload する。追加取得の前後で Title の取得数が +1、App 件数・registry entry 数・Directory token 数は同じ。Verbose の保存行から該当個体の `ScenePhase/AfterUnloading` を結べることと、unload 成功後の完全な採取でその時点の Title は 0、App の既存保持と Directory session が残ることを確認する。Scene 本体も解放されるので、問うのは unload 後の token の絶対差ではなく、App の map を含む live token が残ること。Manual/Bind、Directory close/失敗の厳密な系列は AC1/AC2 の限定テストで確認する。 |

### 保存行の読み方

1. `--session` と `--name AssetRetention` で今回の全 rolling file を読む。正確な同一行の再読は CLI の既存 producer identity で畳まれる。CLI の終了 0、`--target` で選んだ一部の行、空の結果のいずれからも完全性は決めない。
2. 同じ `sessionId` と `traceId` でまとめ、`AssetRetention` の新しい Shape と Sample のみを対象にする。有効な Summary がちょうど 1 個で、必要フィールドと採取 frame が揃い、registry の不整合が無いことを確認する。枠全体の Summary が欠ければ、その時点を不明として扱う。
3. ある owner の不在を 0 と読むには、その区分が明示的に完全で、予定の一意なキー数、実際の行数、取得数の和が Summary と一致することが必要。Scene/Bind のキーは stage と target の組で、同じ採取の別 producer sequence に同じ owner が出たら（値が同じでも）不成立。その区分の余分な行、欠落、別 frame、件数不正、欠測を無視して 0 としない。上限超過時も Summary の区分別合計は読めるが、その区分の個別 owner は不明。
4. Scene 個体の境界を読む場合は Verbose を使う。単一 Director と確かめた記録で、対応する session・Scene identity・`instanceSequence` の保存済み `ScenePhase/AfterUnloading` を終了境界とし、その行の end frame より後の完全な標本を読む。直接の unload では `SceneUnload/Completed` も同じ個体に照合するが、要求が正常に返った事だけを示す。`AfterUnloading` 行には `directorObservationId` が無く、`instanceSequence` は Director ごとの連番。複数 Director の可能性を排除できない場合、Summary だけの場合、終了行が欠けた場合、次の個体の開始前と確認できない場合は、Scene identity の観測時点の件数までを報告する。Manual/Bind の変化は二つの採取間の変化として報告する。次の個体の `PreLoading` は相が**終わった時**に記録されるため、その frame を再入の開始には使わない。`@timestamp - elapsedMs` は UTC の終了時刻と単調時計の所要時間から得る近似で、候補を探す手掛かりに限る。これだけで再入前とは確定しない。採取が再入前だと別の観測で確認できない場合や、記録終了までに次の `PreLoading` 行が現れない場合も、正の値を旧個体の残留に帰属させず、Scene identity の時点別件数として報告する。AC5 は再入を発行しない制御した区間を操作記録で確かめる。Phase B の CLI README と Telemetry 契約の説明もこの読み方を使う。
5. 1 標本の 0 はその frame の台帳の値。終了後から、再入直前または記録の終端までの観測範囲にある**全ての完全な標本**を読む。1 つでも正なら観測された残留とし、0 → 1 を解放成功の根拠にしない。全て 0 なら「確認できた標本では 0」と読む。標本が無い、`snapshotSequence` の飛び、明細の欠損、Off 復帰、前後境界の欠落があれば、その区間を連続した 0 と扱わない。先頭・末尾の標本ごとの欠落や標本間の一過性の値は分からない。Addressables の未完了数、Directory の追加待ちや AM の gate 待ちはこの観測範囲外。既存の `_inFlight` は key 単位であり、この用途で要求総数や owner 別の終端を表さない。Directory の pending 0 から未完了の取得なしとは推定しない。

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
| `Runtime/AssetManagement/AssetRetentionTelemetry.cs`（新規）、`Runtime/AssetManagement/AssetRetentionSampler.cs`（新規） | 前者は snapshot を v3 Sample に写す薄い adapter。後者は App 寿命の Tick/頻度と停止だけを担当。どちらも Registry や native を操作しない。分類/集計は adapter に持たせない。 | 0 +110、0 +125。静的な record 変換と時刻を注入するテスト、既存 UpdateSystem 経路。 |
| `Runtime/Bootstrap/AbstractApplicationInitializer.cs`、`Runtime/Bootstrap/FrameworkServiceSet.cs` | diagnostics の App 要素を一度登録し teardown で asset と coordinator より前に止める。標準の `UpdateSystemRuntime.RegisterElement` を使い、SceneDirector の bind と最初の Scene の間に 1 回登録する。専用の内部 layer ID（`OneStarMaker.AssetRetention`、順序 70）は Gameplay pause と共有せず、既存レイヤーの仕様や順は維持する。最初の安定 frame の通常 gate に従う。登録失敗では診断を使えないことをログに残し、app 起動を止めない。停止時は所有 coordinator の registration を、先に sampler を無効化した後で外す。 | 1555 +8、98 +7。initializer は配線追加だけ、fixture で登録と無効化の境界を確認。 |
| `Foundation/Telemetry/TelemetryEnums.cs`、`Foundation/Telemetry/TelemetryPayload.cs`、`Foundation/Telemetry/AssetRetentionFields.cs`（新規）、`Foundation/Telemetry/JsonFileTelemetrySink.cs` | StartType と Shape に末尾追加し、`TelemetryKindRules` で AssetRetention の既定を Sample にする。用途のフィールド群を Value に保持する。既存 enum 値、common envelope、既存公開メソッドの署名を維持する。Foundation と Runtime の境界に必要な DTO と factory は FrameInterval と同じ公開面に限定し、台帳・取得 API は内部に置く。Shape ごとの nullable を維持し、logger の構造化出力も同じ意味。 | 既存 enum +2、412 +28、0 +55、203 +35。payload copy と nullable を roundtrip で確認。 |
| `protocol/debugsocket/envelopes/debug_telemetry_payload_v1.yaml`、生成物の Unity `Foundation/DebugSocket/DebugTelemetryPayloadV1.cs` と `tools/DebugStudio/src/DebugStudio.Contracts/Protocol/DebugTelemetryPayloadV1.cs` | wire の正本は YAML。既存 ID と型を維持し末尾に optional key を加え、`tools/protocol-codegen` で両 DTO を再生成する。生成物の手編集禁止。 | YAML に optional 欄分の行を追加。生成物 174 / 173 行の増分は generator が決める。codegen check と双方の golden test。 |
| `protocol/debugsocket/fixtures/proto00/` の `debug_telemetry_payload_streaming_stats_v1.hex`、`debug_telemetry_envelope_streaming_stats_v1.hex`、`framed_telemetry_envelope_streaming_stats_v1.hex` | 現行 serializer が出す配列長・末尾 nil と frame 長の変化を照合する 3 fixture を更新する。既存のデータ欄は保持する。旧 TimingMemory golden は維持し、旧配列を decode した新欄は null を確認。 | 各 1 行置換。両側の `ProtocolGoldenCrossContractTests` が所有する。 |
| `Foundation/DebugSocket/DebugTelemetryPayloadV1.Mapping.cs`、`tools/DebugStudio/src/DebugStudio.App/Core/Stores/TelemetryStore.cs`、同 App `Core/Services/TelemetryRecordExportMapper.cs`、`tools/DebugStudio/src/DebugStudio.Export/Models/TelemetryExportPayload.cs`、同 Export `Elastic/ElasticTelemetryIndexTemplateDefinition.cs` | Unity 側の用途変換と DebugStudio の copy/export、Elastic の mapping に optional 欄を通す。CLI は従来どおり保存行を抽出する。Elastic は項目の型と export までを対象にし、接続や本番 ingest は検証範囲外。 | 131 / 323 / 222 / 106 / 213 行に各 +15〜43。既存 FrameInterval と同じ責務に追加。Unity roundtrip、App/CLI、Elastic 型検査。 |
| `unity/Assets/OneStarMaker/Tests/AssetManagement/AssetRetentionTests.cs`、`unity/Assets/OneStarMaker/Tests/Editor/Build/ContentDirectorySessionTests.Retention.cs`、`tools/DebugStudio/tests/DebugStudio.App.Tests/AssetRetentionExportTests.cs`（新規）、`tools/DebugStudio/tests/DebugStudio.Cli.Tests/TelemetryNdjsonReaderTests.cs` | 恒久 fixture。native fake の手元の観測、同じ件数への roundtrip と null/0、CLI の保存行検索と typed payload の重複。 | 0 +240、0 +180、0 +100、373 +65。既存 test assembly 内。 |
| `unity/Assets/OneStarMaker/Tests/Foundation/TelemetryEnvelopeRoundtripTests.cs`、同 `AppLoggerFactoryJsonTests.cs` と `ProtocolGoldenCrossContractTests.cs`、`tools/DebugStudio/tests/DebugStudio.Contracts.Tests/ProtocolGoldenCrossContractTests.cs`、同 tests の `DebugStudio.Export.Tests/Elastic/ElasticArtifactWriterTests.cs` | Unity の用途変換から MessagePack と file sink に至る 0 / null、旧 golden decode、Elastic mapping の出力型を検証する。 | 既存 fixture に各 +5〜55。両 decoder の互換性と sink の値分岐を確認。 |
| `tools/Harness/s94d-asset-retention.ps1`（新規）、`tools/Harness/s94a-streaming-stats.ps1` | wrapper が `-AssetRetention` と `-SmokeOnly` を渡す。481 行の共通 driver に新しい mode と Title の操作・観測を担う独立した関数を追加する。listener・rolling・CLI・Scenario の既存関数を同じ driver から使う。既存 2 mode の read・quit・復元を維持し、AssetRetention mode は InGame へ進まない。SmokeOnly は Title の変更操作だけを省き、共通の終了・flush・rolling tail 取得・CLI を通す。操作が失敗した場合も、取得できる原記録を保存してから失敗を伝える。 | wrapper 0 +13、共通 driver 481 +100〜150。500 行を超えるが、既存の process/配線を二重化せず、今回の UI 操作と相互排他の mode に閉じる。 |
| `tools/Harness/tests/S94aListeners.Tests.ps1`、`tools/Harness/tests/S94cFrameTelemetry.Tests.ps1` | 既存関数の定義位置と署名を維持するので AST 抽出テストは変更不要。新 mode の経路は専用 checkout の dry run と実機 case で検査する。 | 既存 +0。両 offline test は実行する。 |
| Telemetry v3 / CLI README | 行の意味・欠測・Scene 個体の条件、Directory の状態の読み方、保存枠を説明する。 | 既存 docs に各 +20〜45。 |

## 4. 実装計画

1. 所有者、registry、cache、attached Directory の immutable 値を作る。列挙は Unity main thread の非 await 区間で一回。Session の値は既存の同期/Volatile 読み範囲内で読み、layers では未解除数と返却処理の正常完了確認を既存の同じ lock 区間から得る。native 割り込みや backend callback は対象外。registry の owner 探索に `GetOwnedAssets` を全 owner 分繰り返さない。
2. Level ゲートと App 寿命の sampler を配線。capability が無い port ではそのブロックを欠測とする。Summary と owner 行の意味が混ざらない optional payload mapping を足す。Summary は registry entry、区分別取得数/個別行数または欠測理由/RefCount 整合、cache 状態/件数、発行した標本の連番と再開、directory 状態/session 数/token 数/未解除 layer 数/pending 操作/失敗 cleanup を持つ。owner 行は stage に Scene または Bind、target に Scene identity または Bind ID、所有取得数を持つ。64 を超えた区分の辞書を拡張しない。区分の合計と整合の検査は全 entry で続ける。スナップショットに GameObject、backend、session、asset key を保持しない。sample trace は既存 ID 生成口から取得する。
3. YAML を更新して両 DTO を再生成し、既存型の未設定が null のまま届くことを golden と roundtrip で確認する。DebugStudio の保存・Elastic mapping を揃え、既存 CLI で `AssetRetention` と `ScenePhase` を検索する。runtime 側の診断 command や UI は対象外。
4. 共通 Built Play driver に AssetRetention mode を配線し、既存 mode の offline test、今回の dry run、別担当の実機で確認する。
5. B から A に返す条件: 新しい寿命、ロック、§3 を超える公開 API または asmdef 参照、登録所有者または Scene/Asset の release フローに変更が要る場合。観測だけで既存台帳の意味を満たせない場合も返す。Unity C# は `#nullable enable`、Unity Object の破棄判定は overloaded null 比較、同期区間の read を main thread に限定、Game/Editor の依存追加なし。

## 5. テストとレビュー計画

- 差し戻しの起点 filter: `OneStarMaker.Tests.AssetManagement.AssetRetentionTests|OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests`。既存の owner/cache と affected mapper テストを差分の参照から加える。
- 判定必須 Unity 限定 run は `pwsh tools/run-tests.ps1 -WithGraphics -Filter <下記 11 leaf の完全名を正規表現でリテラルにして末尾にアンカーを付け、| で連結したもの>`。XML で名指しの leaf と Passed を確認する。合成 frame の時刻は注入、待機は既存の gated UniTask。

| 条件 | テストの完全名・機械証拠 |
|---|---|
| AC1 | `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.SnapshotCountsSharedAndReleasedOwners`（App/Manual/Scene/Bind、重複、解放、cache、Owner と RefCount の不一致、区分ごとの 64/65 境界） |
| AC2 | `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.RetentionSnapshotDistinguishesUnavailableLiveAndClosed`、`OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.RetentionSnapshotPreservesFailedAndCanceledCleanup`（AM 越しに未添付・観測不可・attach、受付停止と worker 待ち、unregister 失敗、retry、detach、Play 停止を読む。fake native の call 列と、取消 → pending → cleanup 失敗 → retry、全 layer 解除後の返却例外は純粋値の分類 fixture に分け、登録 session 0、CloseFailed、返却正常完了未確認を検査。予約の故障を注入する新しい寿命 seam は加えない） |
| AC3 | `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.SamplerSkipsOffAndStopsOnDispose`（Level/時計、1 Hz 上限、初回・変化・10 秒の再発行、行順だけの変化を抑制、1 秒未満の Off 復帰でも間隔を維持、標本連番と dispose）と `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.RegisteredSamplerStartsWithStableActivationAndStopsBeforeAppRelease`（実 coordinator 登録、初回 gate、pause、dispose、同じ backend trace） |
| AC4 Unity 変換 | `OneStarMaker.Tests.Foundation.TelemetryEnvelopeRoundtripTests.AssetRetentionOptionalFieldsRoundtrip`、`OneStarMaker.Tests.Foundation.AppLoggerFactoryJsonTests.AssetRetentionFixedColumnsPreserveNullAndZero`。同じ用途で `Observed` の token/pending/cleanup の実測 0 と `Unavailable` の欠測を作り、`FromPayload` を通る MessagePack の復号と file sink の原 JSON を別々に読む。Summary と owner 明細で未使用欄も検査。 |
| AC4 Unity golden | `OneStarMaker.Tests.Foundation.ProtocolGoldenCrossContractTests.DebugTelemetryPayloadV1_Serialize_MatchesGoldenBytes`、`OneStarMaker.Tests.Foundation.ProtocolGoldenCrossContractTests.DebugTelemetryEnvelopeV1_Serialize_MatchesGoldenBytes`、`OneStarMaker.Tests.Foundation.ProtocolGoldenCrossContractTests.DebugSocketEnvelopeV1_FramedTelemetry_MatchesGoldenBytes`、`OneStarMaker.Tests.Foundation.ProtocolGoldenCrossContractTests.DebugTelemetryEnvelopeV1_Deserialize_GoldenBytes_PreservesNestedPayload`。既存 3 本を現行の bytes に合わせ、旧 fixture の decode に新欄 null の検査を追加する。 |
| AC4 .NET / 判定 | Contracts の対応する golden 4 件、`AssetRetentionExportTests`、`TelemetryNdjsonReaderTests` の保持数 fixture、`ElasticArtifactWriterTests` の mapping。null/0、各新規 property、既存 Shape、セッション、同一 producer identity の同値重複と新欄だけが違う競合、欠落時の元行を確かめる。CLI は完全性を判定しない。AC5 では手で標本列を確認し、「0 → 1 は観測された残留」「後続不在は初回 0 の時点だけ」「連番の飛び・再開は区間の欠測」と読む。 |
| AC5 | Windows Editor の Built Play 1 回。Scenario の生観測と DebugStudio 保存 NDJSON/CLI の stdout。 |

- 判定 C の誤った実装の patch は下記の 4 件。patch ごとに表の leaf だけを選ぶ（正規表現で完全名の末尾まで一致、描画あり）。patch と実 XML は evidence bundle に置く。

| patch の言明 | 破る条件／赤になる完全名 |
|---|---|
| 同一 owner と同一 key の複数 Acquire を 1 と数える | AC1 ／ `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.SnapshotCountsSharedAndReleasedOwners` |
| live token が 0 の時に、取消後の失敗 cleanup も 0 と報告する | AC2 ／ `OneStarMaker.Tests.Editor.Build.ContentDirectorySessionTests.RetentionSnapshotPreservesFailedAndCanceledCleanup` |
| Off の判定より前に本物の snapshot 取得を呼ぶ | AC3 ／ `OneStarMaker.Tests.AssetManagement.AssetRetentionTests.SamplerSkipsOffAndStopsOnDispose` |
| Unity wire 変換で、観測可能な token の実測 0 を null へ置き換える | AC4 ／ `OneStarMaker.Tests.Foundation.TelemetryEnvelopeRoundtripTests.AssetRetentionOptionalFieldsRoundtrip` |


- 全回帰ゲートの適用除外: なし。読みの工程が完了した最終 head で空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を 1 回、Inconclusive 0。判定 C の限定 run と分ける。既知の Null-device の 25 件は描画なし実行時の Inconclusive として扱い、描画条件の代わりにしない。
- T0: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1 -BaseRef origin/develop`、`pwsh tools/protocol-codegen/generate.ps1 --check`、DebugStudio Contracts/App/CLI/Export の該当 .NET test、`pwsh tools/Harness/tests/S94aListeners.Tests.ps1`、`pwsh tools/Harness/tests/S94cFrameTelemetry.Tests.ps1`。Phase A は docs/contract audit と差分の確認。

### 操作・実行時の検証経路

B 後の動作確認担当は Phase B の head で下記コマンドに `-SmokeOnly` を追加し、既存 Built route、Title 到達、`AssetRetention` の保存までを軽く確認する。driver の本番 case にこの止め位置を設ける。別 session の判定 C 実行担当は `pwsh tools/Harness/s94d-asset-retention.ps1 -Commit <対象SHA> -RunId <固有ID>` の `built-play` case で生証拠を取る。driver は [Scenario](../../tools/Harness/README.md#実機の検証の-scenario) を使う。Editor 版は ProjectVersion、UI あり。S-9-4a/c で成立した installed Built の fixture と route selector を利用する。観測 Level は Verbose。`SAMPLEGAME_TELEMETRY__LEVEL=Verbose` と `SAMPLEGAME_DEBUGSOCKET__SENDTELEMETRY=true` を既存 driver が自分の Editor 起動時に設定し、Play で有効値を記録する。DebugStudio App `--listen` の loopback 受信と保存を開始し、起動した host が既存の 5011/5012 listener を持つこと、前回 run の rolling data を混ぜないことを確かめる。使用中の Editor または既存 host のポートがあれば、それらには触らない。

- preflight は Play entry record が Built、run purpose が `spring-planner-whitebox`、既存の `StandaloneWindows64-Player` installed revision を正規 Built selector が検証して選んだこと、overlay が登録されていないこと、標準 bootstrap が持つ単一 Director の `osm.scenes` で Title が Stable かつ個体が取れること、Runtime session と Level/送信が実際に有効なことを保存する。同じ記録に revision、whole/units、選択 digest を採れる範囲で残す。前後比較は単一 Play 内なので whole/units のどちらも可。build target や採用 revision、利用する plan/digest の種類が判定できる記録を保存する。実際に取得できない欄には理由を書く。候補なし・不足ならこの経路は不成立とし、別の成果物を暗黙に Build して置き換えない。
- 検証専用の Editor eval で `SampleGame.DependOnAll.AppInitializer.s_instance` と base の protected `AssetManagement` / `SceneDirector` を読む。通常の bootstrap が App で取得済みの `DirectoryBootstrapKeys.SceneResourceMap` / `DirectoryBootstrapKeys.Representation` を公開の `LoadContentAssetAsync<SceneResourceMap>(..., AssetOwner.Scene("Title"))` で 1 回だけ追加取得する。取得完了/例外と frame を操作 ID 付きの signal で記録する。書き込み eval は一回だけ送信し、応答が遅れた場合も read/wait で同じ ID の状態を読み、操作を再送しない。初回 `osm.scenes` の Title Stable 確認 frame より後、取得開始 frame より前に baseline、取得完了 frame より後かつ unload 開始 frame より前に保持中の完全な標本をそれぞれ確認する。操作 marker と同じ frame は比較に使わない。
- 同じ Title 個体がまだ Stable であることを再照合してから、`SceneDirector.UnloadScene("Title")` を一度だけ呼ぶ。完了/例外と frame を記録し、`SceneUnload/Completed` と `ScenePhase/AfterUnloading` の target/instanceSequence/end frame、および unload 完了より後かつ同じ identity の再入前の完全な標本を保存する。`osm.scenes` で旧個体が居ないことは fixture の事後確認。保存行から終了境界を選ぶ判定には使わない。保存済みなら `ScenePhase/Initializing` の Stable marker も前の境界として参照できる。起動時の送信接続は非同期なので、最初の Stable marker の保存は必須にしない。Scene scope が返す handle を手動 Release しない。失敗時は Scenario が所有する Play を通常終了して既存の teardown に任せる。経路の途中で対象が変わる、期限切れ、または操作が終端しない場合は証拠不成立。
- DebugStudio の flush と終了を確認後、今回の offset 以降の全 rolling file を保全し、`debugstudio-cli telemetry --input <file> [--input <file> ...] --session <今回のsessionId> --name AssetRetention --name SceneUnload --name ScenePhase` の stdout と stderr を保存する。観測の待ち合わせは session、frame と信号による。driver は時点と生の結果を取る。判定 C は保存行を chronology の入力とし、操作 marker は検証操作をした区間と fixture の同定のみに使う。最初の unload 後の 0 で記録を打ち切らず、同じ Title が再入しないまま、少なくともさらに 1 発行（同じ値なら 10 秒の再発行）を保存して区間内を照合する。判定は記録した範囲の標本に限定。driver の dry run が確かめるのは checkout と起動前の組立まで。操作と保存は実機の証拠で確かめる。実行担当は対象 head、Play identity/revision/level、Unity/DebugStudio ログと driver.jsonl、操作結果と frame、offset、原 NDJSON と CLI 出力を同じ evidence bundle に保存し、C が取得できる案内を渡す。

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


### 外部計画レビュー 1 巡目

[所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/328#pullrequestreview-6480621497) の対象は revision 1、head `d8379be23a46e53f922f62d3f3d2823af8205af9`。A3 統合担当 Codex（OpenAI）が revision 2 に反映。目的と利用者の原文は同一。

| 指摘 | 採否と反映 |
|---|---|
| AC4 生成経路 | 採用。YAML 正本、生成物、3 つの現行 golden、既存の旧 golden の decode、Elastic の mapping と検証を §3–5 に含めた。 |
| I4 unload 後の遅延取得 | 採用。後続の標本も読み、全て 0 でも観測時点を越えて保証しない。発行単位の欠測を識別する連番を Summary に足した。未完了要求数の追加は不採用。現在の台帳からは Addressables の呼出側や Directory の追加・gate 待ちを揃えて追えない。 |
| AC5 Summary の世代照合 | 採用。AC5 を Verbose とし、保存済み `ScenePhase/AfterUnloading` の個体連番を観測の境界に使う。Summary は Scene identity の時点別件数まで。 |
| AC4 Unity の null / 0 | 採用。MessagePack と JSON sink の必須 leaf、実測 0 を欠測にする誤りの patch を追加。 |
| AC3/AC4 保存量 | 採用。初回・復帰・報告内容が変わった時・10 秒に 1 回の再発行へ制限。DebugStudio の retained 256 と 10 MiB × 10 世代は他の記録と共有し、短い間隔で report が変化すれば引き続き押し出し得る。静穏時の連続発行を抑え、失われた行を補完しない。 |
| AC5 driver の共有 | 採用。既存 `s94a-streaming-stats.ps1` の mode を追加し、同じ listener・rolling・CLI 関数を通す。FrameIntervals との同時利用を拒否し、既存 AST 抽出の定義と署名を維持。 |
| AC2 close 直後の採取 | 採用。元々 attach されていた session が `NotAttached` へ移る観測と、`Closed` が採れる条件を分けた。Release 失敗時に live と cleanup が重複する旨を記載。 |
| Scene handle 手動 Release の後に scope が再解放し得る経路 | 別スライスの調査候補として [S-9 program §12](STREAMING_S9_PROGRAM.md#12-未検証と制約) に記録。静的確認であり、S-9-4d の観測でこの欠陥を検出できるとは扱わない。 |

発行契約・保存境界・検証経路が変わったため、A2 のアーキテクチャ観点は限定再レビューを実施。固定 base は同じで、revision 2 の事前 copy SHA-256 は `f19b2b3f7242e819c51a57c692ffdb13c44415bd3f0317df71567a29bd1f1eba`。1 秒未満の Off 復帰でも採取間隔を維持し、単一 Director の照合範囲と、driver の失敗時の証拠保全を明記した。YAML・golden の入口と Unity 必須 leaf を照合した。目的・利用者の原文と問いの範囲は維持したため、目的・A0 代替構成は再レビューの対象外。

### 外部計画レビュー 2 巡目と凍結判断

[所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/328#pullrequestreview-6481127353) の対象は revision 2、head `6bcdbe725a09e400595b295eadaab141c0821791`。1 巡目の 7 件の解消を確認し、新しい阻害指摘はなし。[再入境界の指摘](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/328#discussion_r5033956015) は、個体 2 が先に資産を取得し、`PreLoading` の終了行を出す前に採取すると、行の frame を境界にした場合に個体 1 へ誤帰属する。§2 の読み方 4 に反映した。

`SceneTelemetry.BuildPhase` は `DateTime.UtcNow` から `Stopwatch` の所要時間を引いて開始時刻を組み立て、DebugStudio は終了時刻をミリ秒で保存する。時計補正と量子化を区別できないため、提案の UTC 算出は近似にとどめ、個体の境界を確定する基準には採用しない。再入を排除できない場合に identity の件数で報告する規則を具体化した。AC5 の操作列、合否、責務配置、目的・利用者の原文を維持するため、A2 の再実施は不要。

## 6. Phase B 実装結果

担当は Codex（OpenAI）。revision 2 の §1–§5 を実装した。Registry の owner ごとの取得回数と entry ごとの RefCount 不整合、resident cache、attached Directory の既存台帳を読み取る。専用の App 常駐 sampler は通常の UpdateSystem 活性化を待ち、Off では採取せず、発行試行の連番と明細の欠測を保存する。資産と Scene の寿命、解放経路、asmdef 参照の変更は不要だった。

YAML に 24 optional key を末尾追加し、両 DTO と現行 golden 3 本を更新した。旧配列の decode、Unity の wire・固定列 JSON、DebugStudio の Store・NDJSON・CLI、Elastic mapping に fixture を加えた。CLI は既存の検索と producer identity の照合を使用する。

Built Play は既存の共通 driver に追加した。正式 case では起動前から標準 Built selector の installed 候補を照合し、取得・unload は operation ID 付きで一度ずつ送る。タイムアウト時は同じ操作の信号を読む。採取と操作の frame を分け、unload 後に追加発行を待ち、保存結果を CLI で抽出する。SmokeOnly は Title の追加取得と unload を省き、共通の終了と保存確認を通る。候補・操作・frame の待ち合わせと失敗時の保存を既存 driver に同居させたため、増分は §3 の見積もりを上回った。

| 検証 | 結果 |
|---|---|
| `pwsh tools/docs-audit.ps1` | エラー 0、既存 HANDOFF の警告 6 |
| `pwsh tools/contract-audit.ps1 -BaseRef origin/develop` | エラー 0、警告 0 |
| `pwsh tools/protocol-codegen/generate.ps1 --check` | YAML と生成物 56 ファイルが一致 |
| DebugStudio Release `dotnet test` | Contracts 38、App 266、CLI 122、Export 133 が Passed。Failed と Skip は各 0 |
| Harness offline | `S94aListeners.Tests.ps1` と `S94cFrameTelemetry.Tests.ps1` が通過。新 mode の PowerShell 構文と合成保存行での標本選択を確認 |
| GUI Unity Editor 6000.6.9f1 | fixture のコンパイルエラーを修正後に再起動。最終ソースの script build と domain reload を確認 |
| 専用 checkout E の Scenario dry run | `s94d-b-dry-8adfa5de` の `built-play` で checkout と対象 head を照合。case base `ok`、body 未実行、HEAD・index・作業ツリーの復元確認済み |

動作確認は未実施。実機の installed 候補選択と protected accessor を用いる Title 操作、保存行の時系列は未確認。Unity バッチテスト、正式 Built Play、反例 patch、全回帰ゲートも未実施。Null-device の既知 VFX 25 件は描画なし run で出た場合に Inconclusive として扱う。描画ありの限定 run と全回帰の条件は §5 のとおり。

### 外部実装レビュー対応

[外部実装レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/328#pullrequestreview-6482225217) は引継ぎ commit `6a66ccb0c697df3d083f402226b2e6cedb9a80dd` を対象としており、阻害指摘は 0 件。Bind の集計で既存の `AssetOwner.Id` を再利用し、`GetSnapshot` の継承コメントを戻した。起動設計書に sampler の登録と破棄の順序を反映した。

固定列 JSON の行サイズ増加は次の Shape 追加時の検討事項。レビューの値は概算。従来の Scene の解放契約と観測の採取頻度を維持した。

修正差分で contract-audit（エラー・警告 0）、docs-audit（エラー 0、既存警告 6）、差分検査を確認した。Unity 6000.6.9f1 GUI Editor は修正後の C# script compilation が成功し、OneStarMaker.Runtime.dll が更新された。起動時に Burst compiler server の待ちエラーが出ており、Burst と Built Play の動作は次の動作確認に引き継ぐ。

### 動作確認の記録

- 動作確認担当は Claude CLI `claude-opus-5-6`（session `5d8e0729-247b-41e5-915d-e58548490085`）。先行の Codex CLI `gpt-6.1-terra` は Windows の実行環境を初期化できず、検証を起動していない。Phase A snapshot の凍結版との byte 照合と初回 Phase B result の取得は進行役が確認済み。
- `s94d-smk-ca96d683-1631` は Unity の AssetDatabase startup で UDS のネイティブクラッシュ。Editor の保持 handle は signal、終了コード `-1073741819`、強制終了なし。driver は exit 1 で、DebugStudio の正常終了と E の復元を確認した。原記録は `operation-smoke-uds-1631.json` でローカル固定・読戻し済み。
- `s94d-smk-ca96d683-uds2` は Unity 6000.6.9f1 / Direct3D11 / Verbose。検証済みの Installed Built（Whole）で Title 個体 1 が frame 485 と 612 に Stable、同一 Runtime session の AssetRetention Summary 3 行（連番 1–3）を保存した。driver・Editor・DebugStudio・CLI は exit 0、E の復元を確認した。過去の Burst compiler server 待ちエラーと UDS crash はこの run のログで観測されなかった。
- 同じ run の Play entry は `StartupFailed`（例外 1、エラー 0）。raw stack の例外は `UnityEditor.Search.SearchInit.IndexationOnStartup` からの `ArgumentOutOfRangeException`。この差を Phase B に戻す。終了時の Pipeline timeout と `ObjectDisposedException` も原ログに保存した。取得案内 `operation-smoke-startupfailed.json` の 27 ファイルをローカル固定・読戻し済み。
- 次の限定再取得で調べるのは、初回 import を完了した E で同じ条件を繰り返した時に、Search の例外と `StartupFailed` が再現するか。再現しなければ今回の起動記録の差が再現しなかったと記録し、原因確定とは扱わない。

- `s94d-smk-ca96d683-warm3` で同じ Installed Built（Whole）、`EnteredPlay`、起動エラー・例外 0 を確認した。Title 個体 1 は frame 179 と 211 で Stable。同一 Runtime session に AssetRetention Summary 3 行（連番 1–3）があり、driver、Editor、DebugStudio、CLI は exit 0 で終了。E の復元と残存 Unity worker の不在を照合した。UDS crash、Search の例外、Burst の待ちエラーは観測されなかった。終了時の Pipeline 例外と import worker の終了遅れの警告は原記録に残した。動作確認の未実施項目はなし。`operation-smoke-complete.json` の 27 ファイルはローカル固定・読戻し済み。

### 発見 C と独立レビューの初回修正

- 修正担当は新規 Claude CLI `claude-opus-5-6`（session `2022738e-4f74-4c16-965d-10ef889d41b8`）。凍結条件は維持した。公開文書は一般の保存記録における旧個体の帰属限界を明記した。正式 driver は比較に使う Summary の必要欄と Scene・Bind の完全な明細を確かめてから操作を進める。AC3 の既存 leaf は、取得回数を維持したまま採取順が変わったことを assert した上で発行抑制を確かめる。
- `contract-audit` はエラー・警告 0、`docs-audit` はエラー 0、進行中 HANDOFF の警告 7。既存の S94a/S94c offline test に加え、保存済み Summary と合成行で必須欄欠落、測定された 0、Bind の欠落・重複・別 frame、omission、Directory の状態ごとの必要欄、Scene 合計不一致を照合した。修正後の Unity の動作確認と限定 leaf は未実施。

- 修正後の動作確認は `s94d-smk-5da3ea0b-r1`。新規 Claude CLI `claude-opus-5-6`（session `03f0026c-d6fd-46c8-946b-9d029ddf8a1c`）。Installed Built の `EnteredPlay`、起動エラー・例外 0、Direct3D11 / Verbose、Title 個体 1 の Stable、今回 session の Summary 3 行を確認した。Editor・DebugStudio・CLI は signal を確認し exit 0。E の復元と使用中プロセスの不在を照合した。Pipeline と import worker の終了時記録は原ログに保持した。取得案内 `operation-smoke-5da3ea0b.json` はローカル固定・読戻し済み。

### Directory fixture の差し戻し対応

- 修正担当は Claude CLI `claude-opus-5-6`（session `2022738e-4f74-4c16-965d-10ef889d41b8`）。失敗 XML の先読み 3 件は、すべて `alreadyInstalled=1` かつ `deliveredBytes=0`。既定の取得範囲では origin open が起きず、`gate.Blocked` を待ち続けた。
- `RetentionSnapshotDistinguishesUnavailableLiveAndClosed` は既存 fixture を `boot` だけの取得で開始し、group の gate 到達と worker 終了を競合待ちにする。監査対象の assert、timeout、テスト名と集合、Runtime と driver は同じ。契約検査はエラー・警告 0。描画あり 11 leaf と AC2 反例の取り直しは未実施。

## 7. Phase C

- 発見 C / 判定 C / 全回帰ゲート: 収束済み / GO / PASS

- 発見 C は Claude CLI `claude-opus-5-6`（session `6617c3c3-d765-4950-b8ef-f3f689224bb9`）。固定実装 `ca96d683` に AC3 の証拠不足 1 件。既存 leaf の解放・再取得で列挙順が変わったことを assert しておらず、順序依存へ退行しても検出できない可能性がある。同じ leaf に順序が変わったことを確かめる検査を入れる。判定 C と全回帰は未実施。

- 発見 C の再確認は同じ担当。実装 `5da3ea0b` の AC3 leaf が実際の順序反転と回数の一致を発行抑制より先に assert することを確認した。旧指摘 1 件は解消、修正差分の新規阻害 0。Unity の実行は判定 C に残る。

- 固定 `5da3ea0b` の描画あり限定 run `s94d-c-5da3ea0b-leafs` は、所定の 11 leaf のうち 9 Passed、2 Failed、Inconclusive 0。実行担当は Claude CLI `claude-opus-5-6`（session `5b73cc4c-942f-4ade-aa06-8bf94acb56be`）。`RetentionSnapshotDistinguishesUnavailableLiveAndClosed` が 60 秒でタイムアウトし、続く `RetentionSnapshotPreservesFailedAndCanceledCleanup` はプロセスに残った Directory 登録で失敗した。既存 fixture の既定取得は u1/u2 と依存先を事前取得するため、group の origin open に設定した gate に先読みが届かない。前者の fixture を Phase B へ返す。正式 Built Play は未実施。

- 修正後 `1ec28cc6` の 1 ファイル差分は発見 C（Claude CLI `claude-opus-5-6`、session `6617c3c3-d765-4950-b8ef-f3f689224bb9`）と独立レビュー（Codex CLI `gpt-6.1-terra`、session `01a2a3e2-a093-7cc3-9bf0-47493e63d4fa`）で再確認し、新たな阻害 0。凍結された停止・detach の assert は残る。修正後の動的結果はこれから採取する。
- 旧 head の反例 4 件は指定 leaf の期待 assert で各 1 Failed、Inconclusive 0、描画あり、Unity 終了 2。patch・生結果・復旧記録の取得案内は `judgment-original-negative-runs.json`。公開前の読戻し照合済み。再利用の可否は判定担当が確認する。

- 判定 C 実行担当の再取得は Claude CLI claude-opus-5-6（session 5b73cc4c-942f-4ade-aa06-8bf94acb56be）。固定 1ec28cc6、描画あり限定 s94d-c-1ec28cc6-leafs は 11 Passed、Failed / Inconclusive / Skipped 0、正式 step passed / 0。AC2 反例は期待 (0,0,1) と実際 (0,0,0) の差で指定 leaf だけ 1 Failed、Inconclusive 0。各 invocation は自然終了、反例の Unity 終了は 2。復元後の SHA と clean を確認した。
- s94d-c-1ec28cc6-play は描画ありの正式 Installed Built Play 1 回。EnteredPlay、Direct3D11 / Verbose、起動エラー・例外 0。Title 個体 1 の Acquire は frame 746、unload は 814–818。CLI の出力と今回の全 rolling NDJSON、標本と終了 marker は judgment-final-1ec28cc6.json。Editor・DebugStudio・CLI は signal と exit 0、Editor の終了時警告は原ログに保全した。証拠の解釈と判定は別担当が行う。
- ローカル Evidence tag evidence/s94d/1 は旧 5da3ea0b、evidence/s94d/2 は新 1ec28cc6。fixture の再レビュー所見は phase-c-fixture-recheck-findings.json に独立保存した。判断・監査担当の取得はこれから照合する。

### 判定 C の判断

- **GO**。別の Claude CLI claude-opus-5-6（session fd813f7f-f44c-49cc-9742-1ff868c5b752）が 155 ファイルと旧反例 46 ファイルを期待 hash で取得し、全 entry と指定 XML、runner、操作、生の保存行を照合。限定 11 Passed、反例は意図した assert の赤 4 件、正式 Installed Built Play は 1 回。
- Title 個体 1。取得前 frame 633 の Scene 取得数 0、Acquire frame 746 の後の 747 は 1。App は 2、entry 2、live token 4 で一致。個体の終了 frame 818 は SceneUnload/Completed と ScenePhase/AfterUnloading が一致した。完全な終了後標本 frame 832、1113 は両方 0、App 2、Directory 登録 session 1。後続の正値、Title 再入、標本の途中欠測は確認されなかった。起動前半の producerSequence 1–8 は未保存で、観測を 0 に読み替えない。CLI 出力は該当の原記録 22 行に対応した。
- 反例の取り直し範囲。D は ContentDirectorySessionTests.Retention.cs の 1 ファイル。AC1 / AC3 / AC4 は元 head 5da3ea0b。変更は patch の対象、指定 leaf、leaf の入力に含まれず、元の阻害根拠は AC2 のみ。AC2 は元の failure を受け 1ec28cc6 で取り直した。旧 3 反例の適用時差分は追加取得案内に原本を保全した。
- 初回 .NET のコードには最終実装まで差分がなく、DebugStudio 配下は CLI README の追記だけ。最後の標本以降の値は未観測。Editor の終了時警告は記録に保持し、自然終了を signal と exit 0 で照合した。

### 全回帰ゲート

- **PASS**。対象 head ff6eaafd1ba06cabd73df7c3330d86d72b662d61。検証実行担当は Claude CLI claude-opus-5-6（session 5b73cc4c-942f-4ade-aa06-8bf94acb56be）。E で pwsh tools/run-tests.ps1 -WithGraphics を空 filter で 1 回。Unity 6000.6.9f1 / Direct3D11、argv に -testFilter と -nographics なし。
- run 5d4d8296-aac6-48c4-a984-b2e480f720e3 の正式 step は passed / exit 0、compile error 0。XML root Passed、total 5852 / passed 5794 / failed 0 / inconclusive 0 / skipped 58（Explicit）。runner、Unity は自然終了して exit 0。watcher は runner-exited / 0、強制停止と stall 例外なし。UTC 18:20:52–19:16:56 の約 56 分。原本の取得案内は full-regression-1ec28cc6.json。
- C′ の再利用点検の追記も PASS。AC1・AC3・AC4 は元の SHA からの 4 条件を満たし、AC2 は根拠となった阻害に当たるため新 head の再実行を採用することで両担当が一致した。

## 8. Phase C′

- 独立実装レビュー: 修正差分を含め収束済み
- 証拠の監査: PASS

- 検証前の独立レビューは Codex CLI `gpt-6.1-terra`（session `01a2a3e2-a093-7cc3-9bf0-47493e63d4fa`）。凍結入力、49 ファイルの完全な実装差分、検証記録だけで実施。固定実装 `ca96d683` に阻害 2 件。公開文書で、次の `PreLoading` が記録終端まで無い場合に identity の時点別件数へ留める条件を明記する。正式 driver は AC5 の操作前に Summary の必要項目と Scene・Bind 明細の完全性を確保する。証拠の監査は未実施。

- 独立レビューの再確認は同じ独立担当に修正差分と検証記録だけを渡した。実装 `5da3ea0b` の公開文書と正式 driver の旧指摘 2 件は解消、修正差分の新規阻害 0。正式 Play と証拠の監査は未実施。

### 生証拠の独立監査

- **PASS**。実装・判定・実行に関与していない新規 Claude CLI claude-opus-5-6（session e240c0bb-d46d-4b59-858f-5063c383f62a）。判定所見、PR、可変 HANDOFF を除いた凍結入力と独立期待値で監査。judgment-final-1ec28cc6.json、judgment-original-negative-runs.json、judgment-original-patch-provenance.json から 155 / 46 / 13 ファイルを期待 hash と全目録で取得し、必須内容を閲覧した。
- 判断担当と照合し、限定 11、反例 4、Title の個体と終了 frame 818、終了後 frame 832 / 1113 の 0、途中に標本が無い区間、起動時の未保存、対象行 22 件と CLI の対応、自然終了が一致した。一過性の変化と最後の標本の後は観測外。外部実装レビューは 6a66ccb0 の阻害 0、軽微 3 件の修正を照合済みで、新しい指摘は届いていない。
- 初回 .NET の製品・test・protocol・golden に変更がないことは両担当が確認した。別途固定実装の現行 HANDOFF head b53dd199 で S94a/S94c の offline 2 suite が成功し、contract audit はエラー・警告 0、docs audit はエラー 0（既存と進行中 HANDOFF の警告 7）だった。

## 9. Phase D

- 判定・監査の 3 bundle は、取得側の外 hash・全目録・必須内容の照合済み。全回帰の原本とこの HANDOFF の削除前記録は別の取得案内で保全する。
- 日次清掃の登録は、登録されている Microsoft Store PowerShell の status=passed。直近実行は Windows Task Scheduler 上で Terminated。s94d の保留は状態記録に無い。保全・取得の確認には各 bundle の receipt を使う。
- 回帰の対象 SHA の GitHub チェックは 17 件成功。develop は 4bfbe8e66b7722c5d5301355c0b716dfaf7fb375。最終 harvest の差分とチェックはマージ直前に確認する。
