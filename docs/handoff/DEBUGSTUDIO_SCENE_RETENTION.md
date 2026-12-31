# Scene 解放後の Asset 参照を DebugStudio CLI で調べる

[テレメトリ自動分析の計画](DEBUGSTUDIO_TELEMETRY_ANALYSIS_PROGRAM.md) の 1 件目。実装後の呼び出し案は次のとおり。

```sh
debugstudio-cli telemetry --input rolling-001.ndjson --input rolling-002.ndjson --session play-01 --scene-retention Title
```

| この記録で見えたこと | CLI が返す意味 |
|---|---|
| frame 120 で Title の AfterUnloading。120 にも保持数の標本がある | 同じ frame での前後は判定できない |
| 121 の Scene 明細に Title が無い。明細の数と取得回数の合計が Summary と一致 | 121 では 0 件 |
| 150 の明細が 1 行足りない | 150 は不明。欠けた行が Title だった可能性がある |
| 180 の完全な明細に Title の取得回数が 2 件。再入場の有無は不明 | 180 では同じ名前で 2 件。再調査する箇所を示す。旧個体への帰属は不明 |

## 0. 引継ぎ票

- type: slice
- status: A（revision 1、A3 統合案、外部計画レビュー前）
- branch: `codex/debugstudio-telemetry-analysis-plan` → `develop`。task は `debugstudio-scene-retention`。
- implementation base commit: b1a69bc42ad951b4ab057ea510b261486b9b90b9
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: normal。追加するのはオフラインの診断 1 つ。既存の形式、ライブラリの公開 API、通信、資産の所有や寿命は変更しない。
- owner: root（依頼者）。作成 2026-12-31。期限は 2027-03-31 または置換時。Phase D で確認した仕様・操作例と限界を [CLI の README](../../tools/DebugStudio/src/DebugStudio.Cli/README.md) に移す。
- Phase A snapshot、B result、判定 evidence、C′ blind bundle の取得案内は全て未生成。計画レビューに Git 外の補助資料は不要。実装以降の証拠の扱いは §5。
- 次は外部計画レビュー。§1〜5 と全体計画を確認し、指摘の反映後に owner が凍結を判断する。凍結前の実装、Unity 起動、実ログの取得は行わない。Cloud で固定入力を読めることが必要。版の相違や入力不足があれば止める。

## 1. 目的と対象外

- 目的: Scene の解放後に、同じ Scene 名で Asset の参照が観測された時点と件数を、保存済みの DebugStudio ログから自動で示す。0 件を確かめられた時点と観測不足を分け、再入場後の参照を前の個体のリークと誤認させない。
- 利用者: Unity を起動せず、手元または Cloud で保存ログを調べるゲーム開発者と、その調査を代行するエージェント。
- 対象外は新規採取、Unity 側のコードと schema、WPF、ライブ接続、Bind ごとの分析、個々の Asset 名、実メモリ量、リーク判定、解放操作。`traceId` は標本の照合だけに使う。
- 現況は [契約 §28](../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md#asset-の保持数) と [CLI の調査手順](../../tools/DebugStudio/src/DebugStudio.Cli/README.md#asset-retention-after-a-scene-unload) を照合した。保持数は LateUpdate の標本で、毎 frame の値は無い。Verbose の `AfterUnloading` は同期片付けの終了。`Release()` で最終相が無いこともある。`SceneUnload/Completed` は API の正常復帰だけを示す。

### 利用者が行う操作

| 操作 | 実行時に利用者が選ぶものと理由 | 機械が決めるもの |
|---|---|---|
| 1 回の Play で対象の Scene を調べる | `--input` にその記録を構成する全てのログファイルを列挙する。別の実行を混ぜないため `--session` を 1 回、調査したい名前を `--scene-retention` に 1 回渡す | 既存の入力検査、重複排除、終了行と標本の検出、時点別件数、不明理由、参照元行。個体番号、trace、時間幅、閾値の指定は不要 |

初回は 1 つの Scene を指定して調べる。多数のセルが退場する記録で、名前と標本を掛け合わせた 0 件の一覧を避けるためである。終了の選択は自動で、同じ名前の各回を見落とさない。開発時の追加宣言はない。入力は停止済みの正規化 NDJSON v3。選別済みの抜粋は対象外。ファイルの渡し忘れを一般には検知できないので、常に渡された範囲だけの結果と明記する。

## 2. 意思決定と受け入れ境界

**問い**　終了の記録と Asset 台帳の標本だけを使い、同名の参照が確認できた時点を、誤って 0 件や旧個体の残留と読めない形で提示できるか。

### 最低条件

| 条件 | 主張 | 主張を崩しうる経路と調べた範囲 |
|---|---|---|
| I1 不変 | 異なる session の混入、明細の先行絞り込み、重複で件数を変えない。壊れた入力から部分結果を出さない | `TelemetryQueryCommand` の通常抽出は未終端行を読み飛ばし、target で絞ると target の無い Summary を失う。`TelemetryNdjsonReader` は producerSequence 欠落行を残す |
| I2 不変 | 欠測や不整合を 0 にしない。別の台帳の値を足さない | `AssetRetentionTelemetry.Publish` は Summary の後で明細を別送する。`RetainedOwnerGroup.Builder` は 65 番目の owner でその区分の明細を省く。export の数値は省略可能 |
| I3 不変 | 同一 frame を終了後とせず、旧個体の保持、解放成功、連続した 0 を推定しない | `SceneTelemetry.BuildPhase` は相の終了を送る。次の PreLoading は開始時刻を示さない。Director の ID は全ての相には付かず、同じ名前で再入場できる |
| S1 成立 | 終了後の全標本を最後まで検査し、確かめた正の数と 0、不明理由、観測の途切れを元の行に戻れる形で返す | §2 の規則と §5 の合成例で確認する |
| S2 成立 | Linux 上の .NET 8 でファイルのみから診断でき、既存の抽出、frame 診断、比較を維持する | 現行の export 型、CLI の分岐、テストプロジェクトと Linux 用 solution filter まで確認した |

確認先は [発行処理](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/AssetRetentionTelemetry.cs)、[明細の上限](../../unity/Assets/OneStarMaker/Scripts/Runtime/AssetManagement/Internal/AssetRetentionSnapshot.cs)、[終了相の送出](../../unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Diagnostics/SceneTelemetry.cs)、[export](../../tools/DebugStudio/src/DebugStudio.App/Core/Services/TelemetryRecordExportMapper.cs)、[入力検査](../../tools/DebugStudio/src/DebugStudio.Cli/Offline/TelemetryNdjsonReader.cs)。実ログでの出現頻度と再入場の操作記録は未確認で、受け入れの前提にしない。

### 判定規則

1. **入力**　ファイルは 1 件以上。既存の `CompareArguments.IsLocalInput` と空値検査に従う。session と Scene 名は空白だけを拒否し、大小文字や前後の空白を変えず ordinal で一致させる。新モードは同じ値の繰り返しも含めて単一指定を守る。通常の `--name`、`--stage`、`--target`、`--frame-capture` と併用しない。通常モードの繰り返し規則は変えない。
2. **読取（標本の検査に優先）**　共有 reader に対象 session と `skipPartial: false` を渡す。改行無しの正常な最終行も読む。全入力を検査してから出力する。同じ session と producerSequence の型付き内容の一致は 1 行とし、競合は既存どおり入力エラー。ファイルの並びや物理行の並びを時系列に使わない。serviceStatus と他 session は集計しない。割当不能行、重複などの件数は既存の Counts から示す。envelope 違反や 0 以下の producerSequence は他 session でも選別前にエラー。選択 session の不正な elapsedMs、同一連番での競合も 2。連番が無い行は reader を通るので、終了・標本の判定で不明として扱う。以下の「不明」は読取成功後に限る。
3. **終了**　対象名の `ScenePhase` で kind が `span`、shape が `Lifecycle`、stage が `AfterUnloading`、`isSuccess=true`、正の producerSequence と instanceSequence、非負の unityFrameAtEnd が揃った各行を終了の目印にする。producerSequence で区別し、同名・同じ個体番号の行を勝手に 1 つにしない。不足行は理由を残して除く。終了の frame と標本の採取 frame を比較し、厳密に小さい終了がある標本だけを 1 回載せる。終了と同じ frame は先の終了があっても件数判定から外し、同時点であることを残す。終了が複数なら全て提示し、標本に旧個体の ID を割り当てない。次の PreLoading、UTC、経過時間、要求の trace では打ち切らない。
4. **標本**　同じ session 内で `AssetRetention` だけを符号付き Int64 の traceId ごとにまとめる。0 や負の値と欠落は別。各行は `sample`、shape は `AssetRetention`、`isSuccess=true`、正の producerSequence、採取 frame は非負で unityFrameAtStart と unityFrameAtEnd が一致し、全行同一とする。Summary はちょうど 1 行、`refCountMismatches` は明示の 0。欠落・重複・不整合、不明な stage（Summary、Scene、Bind 以外）はその標本を不明とする。trace が無い行はどの標本にも混ぜない。trace 欠落または採取 frame を一意に置けない場合は診断だけに位置と理由を残す。時点を置けた不完全な標本は時系列にも不明として残す。
5. **件数**　Summary で Scene の省略理由が無く、`sceneOwnerRows` が 0〜64、`sceneOwnerRefs` が非負であること。全 Scene 明細の target が空でなく一意、`ownerRefs` が正、明細の行数と target の種類数がともに宣言どおり、64 bit で計算した和が合計どおりの時だけ、対象名の **取得回数** を採る。明細の無い対象名はこの時だけ 0。確認不能なら件数は null。対象名の明細が残っていれば参考行として示し、確定件数には数えない。Bind の明細は Scene の検算に含めず、Bind の上限超過だけなら Scene の判定は変えない。
6. **欠測**　一意な Summary と producerSequence を確認できた全標本を、終了より前も含めて producerSequence 順にたどる。`snapshotSequence` は 1 から増える。先頭の欠け、飛び・逆転・重複、番号や再開フラグの欠落と `observationRestarted=true` を記録する。初回の 1 での true は通常の開始。発行間の空白を補間しない。ログとテレメトリが共有する producerSequence の飛びは欠測の証明にならない。これらは時点ごとの件数とは別の診断である。

### 出力と終了条件

標準出力は camelCase の JSON 1 件。`reportVersion` は 1。`sessionId`、`targetIdentity`、`scope=identityAtSample`、`status`、`boundaries`、`samples`、`diagnostics`、`counts` を持つ。各終了には frame、producerSequence、instanceSequence を記載する。終了は frame と producerSequence 順、標本は frame と traceId 順（数値で比較）。各標本は frame、traceId、snapshotSequence、`positive / zero / unknown` のいずれか、`ownerRefs` と不明理由を返す。境界・標本と不明理由には該当の入力番号（指定順、1 始まり）と物理行番号を返す。標本は Summary と検算に使った Scene 明細をたどれること。元の行や絶対パスを JSON に複写しない。同じパスを繰り返した場合は、最初に一致する入力番号を使う。記録自体が無ければ位置も作らない。`CaptureOptions` の null 省略は使わず、新しい診断の出力型だけで `ownerRefs: null` を明示する。64 bit の識別子と連番は 10 進文字列にする。

- 終了を置けない、または終了後に 1 件も確定できない時は `unknown`。理由は `noBoundary`、`noLaterSample`、`noUsableSample` の順で区別する。終了が 120 と 180、標本が 180 だけなら `noLaterSample`。さらに 181 に明細不足の標本があれば `noUsableSample`。1 件以上確定できれば `observed` とし、不明の標本や欠番、再開を併記する。全ての件数は `scope=identityAtSample` の範囲で、旧個体への帰属は常に `attribution=unknown` とする。どの状態もセッション全体の無欠落を保証しない。
- 解析できれば不明を含め exit 0。ファイルを開けない時は 1、引数不正・壊れた JSON・型不正・重複競合は 2。1 と 2 では stderr に原因を出し stdout は空にする。読めた記録の観測不足は入力エラーと区別する。
- **分割判断**　終了の抽出と台帳の検算は両方が揃って初めて 1 つの問いに答えられるので一緒に検証する。Streaming、フレーム間隔、実行間比較は全体計画の 2〜4 に分ける。個体に帰属させるための追加観測は全体計画 §2 の範囲外として別途判断する。
- **GO** は §5 の全 AC を同じ実装版で満たし、I1〜I3、S1〜S2 に反証が無い時。満たしたらそこで止める。違反または必須証拠不足は NO-GO。未決の価値判断は計画の採否のみ。A3 後の例外承認・決定記録はなし。以後の決定は担当・版・適用時点・理由をここから参照する。

## 3. 責務マップ

基点は [CLI](../../tools/DebugStudio/src/DebugStudio.Cli/) と [CLI テスト](../../tools/DebugStudio/tests/DebugStudio.Cli.Tests/)。行数は固定 base と増分の目安。新しい製品型は `DebugStudio.Cli.Offline` の internal。テストは `DebugStudio.Cli.Tests` の public な xUnit クラス。公開面は引数と JSON に限る。状態はコマンド 1 回で破棄し、Runtime の所有者や永続状態を増やさない。

| ファイル | 現行 → 増分 | 責務、依存、確認 |
|---|---|---|
| `Offline/TelemetryQueryArguments.cs` | 51 → +20 | 診断モードと排他、指定回数を解析する。既存の HashSet が重複指定を潰す前に回数を保持。引数テスト |
| `Offline/TelemetryQueryCommand.cs` | 51 → +15 | 読取モード選択と出力。既存 reader にファイルの開閉を任せ、診断モードの時だけ結果をシリアライズ。CLI テスト |
| `CliArgumentParser.cs` | 217 → +1 | 全体 help の案内。個別 help は上の Synopsis と合わせる |
| `Offline/AssetRetentionSnapshotReader.cs` | 新規 +140 | 型付き行を trace で集め、Scene 区分の整合と時点の値を返す。終了の意味を知らない純粋な検算。単体テスト |
| `Offline/SceneRetentionReport.cs` | 新規 +150 | 終了、標本の順序・欠測と出力モデルを管理。`TelemetryInput` と検算結果を受け、I/O を行わない。境界テスト |
| `AssetRetentionSnapshotTests.cs`、`SceneRetentionReportTests.cs`、`SceneRetentionCommandTests.cs` | 新規 各 +100〜180 | 順に標本、時間関係、公開動作を分離。ファイルを所有するのはコマンドテストだけで、テストごとに一時領域を破棄 |
| `README.md` | 215 → +35 | 入力一式、出力例、再入場の限界と従来の手順の関係を記載 |

新規ファイルは判定の変更理由で分ける。既存の `TelemetryNdjsonReader`（282 行）、`FrameCaptureReader`（126 行）、比較処理、Export 型を変えない。reader が全入力を保持する現状は同じ。全行の複製、終了数×標本数の出力、新規パッケージ、プロジェクト参照追加を避ける。既存ファイルの 50% 増、500 行、3 責務に達する見込みに変われば分割理由を再検討する。

## 4. 実装計画

1. Cloud で凍結版と対象 head を照合。`DebugStudio.Cli.Tests` の依存を復元し、既存の読み取りテストも下記の実装側の実行に含める。Linux の CLI プロジェクト単位で進める。WPF の起動は不要。
2. 既存の export 型と独立に書いた期待を使い、§5 の正常・異常を対にしたテストを先に置く。手で正規化した最小の行も含め、生成と読み取りの同じ誤りを見逃さない。標本の検算、終了との照合、最後に引数・JSON の順で通す。
3. 既存モードを確認し、CLI の案内を更新する。共有 reader の挙動、送信側、schema、外部依存や判定範囲を変えないと成立しない場合は A に戻す。個人の記録を追加で要求しない。

## 5. テストとレビュー計画

表のテスト名には `DebugStudio.Cli.Tests.` を前置する。新設テストは恒久的な xUnit テストで、実装側の集計関数から期待値を作らない。

| AC | 条件 | テストと観測する差 |
|---|---|---|
| 1 | I1、S2 | `SceneRetentionCommandTests.ValidatesModeAndInput`。session 未指定・同値重複、対象重複、各禁止オプション、開けない入力。完全な末尾は改行無しでも読め、正常行の後の壊れた末尾、別 session の producerSequence=0、選択行の競合は stdout 空で 2 |
| 2 | I1、S1 | `SceneRetentionCommandTests.MergesRollingFiles`。別 session の同じ trace、正負および 0 の trace、複数ファイルを逆順、型付き同一行の再掲。並び替えで変わるのは根拠の位置だけ。正の producerSequence がある選択済み Summary 1 行を再掲すると、検算には 1 行だけが渡り、 `nonblankRows` と `exactDuplicateRows` が各 1 増え、時点・件数・判定は同一。64 bit ID を丸めない |
| 3 | I2、S1 | `AssetRetentionSnapshotTests.CountsOnlyVerifiedSceneOwners`。同じ保持者の 2 回取得、対象なし、空の区分、同名 Bind、Bind 側だけ省略、64 件の全明細。正の数と確認済み 0 を照合 |
| 4 | I2 | `AssetRetentionSnapshotTests.IncompleteIsNotZero`。Summary 不在・重複、frame 不一致、明細不足、重複 target、合計不一致、欠落値、負数、Scene 上限超過、refCountMismatches、trace・producerSequence 不在を個別に作り、0 と誤認しない。別連番の二重 Summary や連番欠落は不明。exit 0 は AC7 で確認 |
| 5 | I3、S1 | `SceneRetentionReportTests.UsesOnlyStrictlyLaterFrames`。Completed だけ、個体番号なし、終了前・同じ frame・直後、複数の終了、再入場、次の PreLoading なしを比較。120 と 180 の終了に対する 180 と 181 の判定は §2 の例に合わせる。冒頭の例で 0 → 不明 → 2 を残し、個体の特定をしない |
| 6 | I2、I3、S1 | `SceneRetentionReportTests.ReportsObservationGaps`。先頭欠け、欠番、再開、逆転、番号欠落、producerSequence の飛びだけ、時点不明、観測なしの区別。後続の有効標本は捨てない |
| 7 | I1〜I3、S1、S2 | `SceneRetentionCommandTests.ReportsEvidenceThroughCli`。入口から冒頭の例、終了なし、二重 Summary、連番欠落を通し、JSON の状態、null と 0、根拠の行、旧個体への帰属が不明であること、exit と stderr を照合。下記の既存 3 クラスも通す |

### 実行方法

- 出所は全 AC で **手元の実行が必須**。ここでの手元は判定担当の Cloud 作業環境。既存の [DebugStudio CI](../../.github/workflows/debugstudio.yml) は成功時の個別 TRX を公開しない。Windows の集計結果を Linux の個別結果に代用しない。`offline-test-matrix.json` の 6 本にも含まれない。
- リポジトリ直下、復元可能な .NET 8 SDK の下で実行する。差し戻し中は下の filter の先頭 3 クラスを起点にする。判定担当はレビュー済みの固定 head で次の 6 クラスを 1 回実行する。

```sh
dotnet test tools/DebugStudio/tests/DebugStudio.Cli.Tests/DebugStudio.Cli.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~AssetRetentionSnapshotTests|FullyQualifiedName~SceneRetentionReportTests|FullyQualifiedName~SceneRetentionCommandTests|FullyQualifiedName~TelemetryNdjsonReaderTests|FullyQualifiedName~FrameCaptureReaderTests|FullyQualifiedName~OfflineCompareTests' \
  --logger 'trx;LogFileName=scene-retention.trx' --results-directory "$RESULTS"
```

- `RESULTS` は各実行で新しく作った Git 管理外の空ディレクトリ。実行前に対象版、SDK、復元、受け渡し先を確認。実装担当と判定担当は別セッション。判定は実行の重複と実費を確認してから始める。1 巡は復元込み 10 分を仮の上限とし、実装側と判定側で各 1 回、計 20 分を見込む。実測と累計による工程の費用規則を優先する。
- 必須 7 メソッドの各ケースと既存 3 クラスが TRX にあり、未実行・失敗なし、終了 0。既存の `TelemetryNdjsonReaderTests.Query_reads_open_file_filters_and_skips_partial_line`、`FrameCaptureReaderTests.RejectsIncompleteOrMixedCapture`、`OfflineCompareTests.SceneMetrics_exclude_joined_only_and_keep_bottleneck_count` は回帰確認の代表。版、コマンド、標準出力・エラー、終了値と TRX を Git 外で保存する。
- 新規の実機経路、目視、Unity、全回帰ゲート、誤実装 patch、高コスト証拠、判定用の別照合 script はなし。動作は CLI の offline テストで閉じる。機械検査は `git diff --check`、`pwsh tools/docs-audit.ps1` と `pwsh tools/contract-audit.ps1 -BaseRef <固定 base>`。
- Cloud の前提確認は凍結前に、対象版の完全な checkout で行う。`DebugStudio.Linux.slnf` が CLI とそのテストを含み、CLI と参照先 Client、Contracts、Export はいずれも net8.0。計画作成環境には `dotnet` と `pwsh` が無く、SDK の起動・パッケージ復元・Windows の task 台帳は未確認。実装予定の Cloud で `dotnet --list-sdks` と `dotnet restore tools/DebugStudio/tests/DebugStudio.Cli.Tests/DebugStudio.Cli.Tests.csproj`、Git 外の空ディレクトリへの書込みと別セッションからの読取りを確認する。不成立なら Cloud 側の環境を整えてから凍結を判断する。
- 証拠の取得と保全は対応環境の担当。固定差分、計画、実装結果、原記録を受け渡せない時は Cloud の確認を補助に留め、正式な判定完了にしない。独立レビューと証拠の監査は normal として省略する案。採る時は所見を除いた別の入力を用意する。
- 構造の確認では既存 reader と診断の境界、時系列と台帳の分離、命令ごとの状態破棄、プロジェクト依存の不変を確認する。

### 5.1 A2 の独立レビューと A3 の採否

2026-12-31。A0・A1 と統合は OpenAI Codex（GPT-6）。目的とアーキテクチャは同系列の別セッションで独立に読み、互いの所見は渡していない。同系列に共通する見落としはあり得る。以下は計画のレビューで、実装や証拠の監査は未実施。

- **目的レビュー**　§1 の目的と利用者の原文だけを渡した（SHA-256 `b76925fe7bf74a38b90efbeff1ea56a5d4df05e89149eec744b34049ec4e9f2d`）。終了ごとの時点、根拠位置、不明と 0 の分離を採用。再入場の開始は現行の相の終了記録から決められないので、旧個体への帰属不明を出力に明記した。Scene 名の入力も省く案は初回では見送る。大量のセルを含む記録から 1 つの調査対象を選ぶために使い、終了回や閾値の入力は求めない。
- **構造レビュー**　§0 の固定 base を clean detached で照合。初稿の SHA-256 は `399b3adcf6ba94dd5141b8070615d3562a89a5ac38e8b8f3097abe90a5b7b0d5`、全体計画は `c0ea72705a954bb4590e195089a15dc1f65da117bd1c7d2dbf4ff2dbcdc03fe4`。責務分離を維持。読取エラーの優先、再掲時の入力件数、二重 Summary と重複排除の差、同一 frame の優先、欠測の走査範囲、明示 null、入力番号、製品とテストの可視性、Cloud での事前確認を採用し §2〜5 に反映した。修正差分の再確認で阻害の指摘は解消。補足を反映し、同じ連番の再掲は共有 reader を通す AC2、異なる連番の二重 Summary は検算側の AC4 で扱う。
- **外部計画レビュー**　未実施。凍結前に、同名再入場を含むログでの誤読、欠測と入力エラーの優先、Cloud での証拠保全が成立するかを確認する。

## 6. Phase B 実装結果

未着手

## 7. Phase C

- 判定必須: 未実施
- 全回帰ゲート: 流さない

## 8. Phase C′

- 独立レビュー: 未実施
- 証拠の監査: 未実施

## 9. Phase D

未着手
