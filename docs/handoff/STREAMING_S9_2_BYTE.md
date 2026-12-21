# S-9-2-byte — Streaming の同期 Tick で managed allocation を測る

## 0. 状態

- type: slice
- status: 判定 C、C′ 証拠監査、描画あり全回帰を完了。Phase D の保存と S-9-4a への引渡し確認中。
- task: `s-9-2-byte`（開始済み）。branch: `codex/s9-2-byte`
- implementation base commit: `58012ddfcb20b20e0e19329dd4737c9519cf8f35`
- implementation head commit: `67fa584bc9949d3c5f95ef149e568261943f084f`
- risk: normal。Editor 専用の計測テストと共有テスト helper の変更。製品 API・依存・寿命の変更はない。
- owner: 依頼者。created: 2026-12-20。期限: 2027-01-31 または S-9-4a への引渡し。
- harvest to: [Streaming の現況 §6](../streaming/STREAMING_CURRENT_SPEC.md)、[S-9 program §9](STREAMING_S9_PROGRAM.md)。
- A3 凍結記録（revision 1）: 2026-12-21、owner が本セッションで外部レビュー blocker なしと伝え、凍結を承認した。外部計画レビュー再確認の対象は `7187776365b0e023931bd332157ba9b619652a10`。凍結対象はこの head の revision 1 の受け入れ条件、責務配置、検証経路。計画レビューの詳細は §5.1。
- 引継ぎ票: Phase D。固定済みの原記録、最終所見、削除前のこの HANDOFF と S-9-4a への案内を取得・照合する。保存確認後に恒久知見を harvest し、HANDOFF を削除する。最終 PR head のマージと task 完了・後始末は owner 承認後。
- Phase A snapshot → B・C。ローカル固定済み（未昇格）。案内は同一 PC の `handoff-guides/s-9-2-byte/phase-a-revision1.md`。B の別 session が期待 package hash で fetch し、収録 HANDOFF を凍結 commit の blob と照合済み。
- B result → レビュー・C。ローカル固定済み（未昇格）。現行の案内は同一 PC の `handoff-guides/s-9-2-byte/phase-b-review1-result.md`。発見 C が両 bundle を期待 hash 付きで取得し、凍結 blob、全 12 entry、差分、通常 T1 の原記録まで照合済み。
- 判定 bundle と C′ 用固定入力はローカル固定・受取確認済み。案内は同一 PC の handoff-guides/s-9-2-byte/phase-c-local/judgment-raw-guide-67fa584b.json と b-return-guide-67fa584b.json。A3 後の例外承認・決定記録なし。

## 1. 目的と対象

- 目的: Streaming の同期 Tick が確保する managed byte を、信頼できる測定経路があれば再現できる形で示し、測れない場合も次の観測設計が使えるよう範囲と理由を残す。
- 利用者: OSM の Streaming とテレメトリを設計・検証する開発者。S-9-4a で政策の観測を設計する担当。
- 対象外: Streaming 政策・製品の計装、SceneDirector・Scene Kernel、Player・DebugStudio、native allocation、別 thread、時間・照会数の再測定、確保を削る実装、0 byte の合否化。
- このスライスの問い: 同じ Unity Editor Mono / EditMode test thread 上で、S-9-2 の同期政策 Tick の managed allocation を byte 単位で取り出せるか。

| UC | 利用者が決める入力と理由 | 機械が決めるもの |
|---|---|---|
| 再取得 | 検証担当が固定 head と専用 filter、原記録の出力先を選ぶ。再現対象と証拠の帰属を特定するため。 | 実行時は counter → Profiler raw の順で適格性を判定。条件、反復、窓、単位は計画で固定。 |
| 結果の利用 | S-9-4a 担当が取得案内から該当 head の結果を読む。値と適用限界の出典を確かめるため。 | フィールドに取得状態・経路・単位・欠測理由を記録。Runtime・ゲーム側の設定入力はなし。 |

## 2. A0 と進める最低条件

- [PR #234](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/234) の S-9-4b と [PR #239](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/239) の S-9-2 はマージ済み。後者は時間・照会数・guard・trace を完了し、byte をここへ引き渡した。再開は program §9 の owner 採用順で S-9-2-byte → S-9-4a。値の成立は 4a の開始条件にしない。別の再編提言は owner 採否前で、#239 未完を前提にした箇所は現状と異なる。提言の採否・program 全体の順序変更は別の判断。
- SS-3・4・4a は #306・#308・#312 でマージ済み。公開中の PR の変更ファイルを確認した。Scene 側の #309 は寿命スパイク、#310 は寿命設計、#315 は研究、#316 は孤立した Kernel と .NET 検査。後続 K1b は現行 Director との照合、K2 は製品へ配線する。旧 SS-5 の計画も対象は Director の分割と寿命。ここで使う `StreamingBenchmarkBackend` は `ISceneStreamingBackend` の模型で、Director を作らない。K の作業ツリーからの取り込みは不要。K2 配線後に同じ条件で政策側を再測定できる。Kernel の割当・寿命の評価には実 backend を対象にした別の検証が要る。着手時・判定 head 固定時に変更ファイルと `StreamingBenchmarkRunner`、`ISceneStreamingBackend`、`WorldStreamingController` の差分を再照合する。Unity のバッチ実行は `run-tests.ps1` の PC 共通の待ち順を使う。
- 過去 spike の記録は `git show ebed7696:docs/handoff/STREAMING_S9_2_POLICY_BASELINE.md` の §7。standalone Mono では `byte[4096]` が 4,112 byte、Unity Editor の同じ thread では counter の差が 0、`ProfilerRecorder` の `GC.Alloc` は 1 event で unit は `TimeNanoseconds`。Editor の下位原因は未確定。次の候補は raw sample の `GC.Alloc` metadata index 0。公式 API に取得例がある。対象の batch EditMode で frame の確定と欠落の検知ができるかは C の最初の対照で確認する。[Unity RawFrameDataView](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/profiling/rawframedataview) · [Unity 6000.6 の Profiler API](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.6/Modules/ProfilerEditor/Public/ProfilerAPI.bindings.cs)
- 分割判断: 対照と正式測定は同じ経路を共有し、対照が通った時だけ測定できる。値の成立と欠測をこの 1 スライスで閉じる。発行費の詳細な内訳や指標の製品化はここに混ぜず、S-9-4a または S-9-7 の問いとして残す。owner の個別裁定が必要な未決事項はなし。

| 条件 | 観測可能な主張 | 既存コードで崩れうる経路と探索範囲 |
|---|---|---|
| I1 | 既知割当・有効な空窓・未観測を区別し、欠番・不明単位・無効な値を 0 にしない。 | 旧 counter は割当を拾わず 0 を返す。既存 `GC.Alloc` recorder は event の時刻。raw 候補では Editor の frame・thread の取り違え、frame の破棄、イベント metadata の欠落がある。旧 HANDOFF と API を静的確認。batch の raw 収集は未確認。 |
| I2 | 同期 `WorldStreamingController.Tick(IReadOnlyList<Vector3>)` 内の政策側 managed byte を取り、模型 backend の発行受付と Tick 外の確保を除く。 | Runner.Tick には `AdvanceTick`、Oracle、P/Q の集合コピー、計時用の delegate がある。Controller の `IssueAdd/Remove` はその場で backend に入る。境界は runner・controller・fake backend の呼び出し順まで静的確認。Profiler/Mono 自身の managed 確保は対照で確認する。 |
| I3 | 計測を opt-in にし、既存 Streaming の時間・照会数・trace・guard と、製品の policy/lifetime を保つ。 | 共有 Runner、条件生成、メトリクスを通る S92 のテストには observer 導入が波及しうる。Profiler の状態は Editor process 全体に作用する。対象 assembly と呼び出し先を確認。 |
| E1 | 下記の対照を最大 2 経路に適用し、使える経路か、成立しない理由を記録する。 | AC1・AC2 |
| E2 | 成立経路は 30 反復・4,800 Tick を漏れなく記録する。両経路が対照で不成立なら、範囲と生証拠を添えて未成立を渡す。 | AC3・AC4 |

### 2.1 判定と停止

- **測定成立**は AC1〜AC4 の測定側が揃った時。全反復を 1 経路で取る。測った 0 はその窓の測定値。
- **経路の不成立**は適格性確認の段で、正例を同じ test thread 上で予定どおり実行したと観測機構とは独立の記録で確認でき、その機構が判定に必要な原値を返さなかった場合に限る。例は既知割当に対する counter 差 0、raw の対象 frame・byte metadata の未取得。実行手順または取得処理の欠陥で同じ症状が出た可能性を切り分け、観測機構に原因を帰属できる証拠を残す。この条件に限り counter から raw に切り替える。両経路とも不成立を確認し、§5 の通常 T1 と専用実行の条件を満たした場合は、全値を欠測とし、理由と対照の生証拠を S-9-4a に渡す。
- **判定未完了**は compile・runner・fixture の異常、正例の実行を独立に確認できない場合、AC2 の合成負例の誤受理、有効な原値と窓の帰属・控除・集計の矛盾、原因の帰属ができない対照の不一致、または適格性確認を通過した経路での欠番や破損。該当箇所を差し戻し、別経路への切替や両経路未成立としての引渡しは行わない。複数の症状が併存する時も、この分岐を優先する。
- 各経路の陽性・陰性対照は 1 回のまとまりで判定する。counter が適格なら raw の実機取得を省く。raw の frame 待ちは 120 Editor update 以内。専用テストの watchdog 10 分はテスト実行時間に適用し、import と PC 共通の順番待ちを含まない。対照を通った経路同士の値は合算せず、第 3 経路・追加 workload・Mono 内部の調査へ広げない。

## 3. 受け入れ条件

| ID | 条件・生の観測 | 確認方法 |
|---|---|---|
| AC1 (I1, E1) | JIT・marker・dispatch の暖機後、同一 thread で確保する `byte[4096]` と `byte[8192]` を観測する。各 1 回と、4,096 byte 配列を 2 回確保する対照を使う。payload 以上、同一 schema の大小差 4,096、2 回は同サイズ 1 回の 2 倍を満たす。空窓は 0。参照を窓外まで生かし、確保前後のログや assert は窓外。Profiler の場合は正例それぞれの `GC.Alloc` metadata を保持する。 | `S92ByteExperiment`。空の窓と未取得の窓を区別する。 |
| AC2 (I1, I2, E1) | Tick 外の既知割当を維持する。対照は正式測定と同じ Tick 窓の開閉処理と受付 wrapper を使う。同じ thread で、wrapper が呼ぶ受付スタブ内に `byte[4096]`、**wrapper から戻った直後、Tick 窓を閉じる前**に `byte[8192]` を確保する。AC1 で同じ経路が別々に観測した各 1 配列の確保量を A・B とし、正式測定と同じ集計処理で Tick 総量 = A+B、受付 = A、政策 = B を検査する。Tick 外の割当は三つの値に含めない。計測 OFF、窓が一意に定まらない入力、P/Q に受付があるのに対応する窓だけを一つ欠かした入力を拒否する。型・単位・所属の欠落、負差、二重・欠番、壊れた区間や overflow は有効値にしない。 | `S92ByteExperiment` の入れ子対照と、通常 T1 の `S92ByteRecordTests` による合成負例。 |
| AC3 (I2, E2) | `scale54`, `scale1000`, `scale10000`, `focus2`, `dense`, `move` の各 5 反復。実験用の非記録暖機 1 反復後、毎回新規 runner で 0〜159 を回す。条件・半径・Focus・2/3 Tick の遅延・発行上限 4 を S-9-2 と共有。全条件で UniTask Tracker を off と確認し、反復ごとの GC collection count の前後と暖機条件を窓外で記録する。各 run の実際の収束 c を既存 P/Q・Metrics から求め、静穏窓 c+1〜c+50 が完全であることを確認する。移動は 0〜15、停止座標の初回は 16。初回 Tick 0 を識別できる。 | `S92ByteExperiment`。run 開始・終了、condition/repetition/tick、window label、source head、Editor/Mono、lockfile hash、backend と設定、経路・thread、Tick 総 byte・除いた発行受付 byte・政策 byte を保存。 |
| AC4 (I1, I3, E2) | 実験の return status と計測結果を区別する。記録の集計には採取済み 0、計測経路未成立、未実施を別の状態で残す。未成立では各対照の実観測・理由・試行数を出す。成立時は per-Tick 値の全列と反復ごとの区間の件数・中央値・最大を報告する。実験は Explicit。profiler の global 状態と handle は全出口で解放・復元する。 | `S92ByteRecordTests` と通常 Streaming。別 session の判定担当が原記録から §5 の照合を行う。 |

## 4. 変更範囲と責務

| 変更候補（全て `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/`） | 現在 / 増分見込 | 責務・所有・寿命 |
|---|---|---|
| `StreamingBenchmarkRunner.cs` | 94 / +25〜40 | byte 実験用に同期 Controller 呼び出しだけを選んで囲める test-only の口を足す。observer を指定しない既存経路は従来の `Measure(Action)`、P/Q・Oracle・配送を保つ。既存 constructor の `decorate` 引数を再利用。Runner は byte 計測の実装型を参照しない。 |
| `StreamingPolicyMeasurementTests.cs` と新規 `StreamingPolicyMeasurementFixture.cs` | 333 / −20〜35、0 / +45〜65 | 候補・Focus・設定・移動ラベルの定義だけを共通化。既存時間計測の出力・test 名・受入は維持。Fixture は状態を持たない。 |
| 新規 `StreamingPolicyByteTests.cs` | 0 / +180〜250 | Explicit 実験、対照の分岐、既存 fixture/runner の反復、記録。各反復が runner を所有。 |
| 新規 `StreamingPolicyByteProbe.cs`、`StreamingPolicyByteProfile.cs` | 0 / 各 +100〜180 | current-thread counter の読取と、Editor Profiler の capture/読み取りを分ける。Profiler は専用テストの process に限る。1 回の capture を最大 1 反復に区切り、次の反復前に保存・読み取り・解放を終える。 |
| 新規 `StreamingPolicyByteBackend.cs` | 0 / +45〜75 | byte 実験専用の `ISceneStreamingBackend` decorator。反復の runner が decorator と模型を持つ。wrapper は発行受付の同期呼び出しを囲み、元の `UniTask` を返す。 |
| 新規 `StreamingPolicyByteRecords.cs` | 0 / +70〜120 | capture に依存しない純粋な窓・キー・件数・値の検査。counter と raw の両方が検査を呼ぶ。 |
| 新規 `StreamingPolicyByteRecordTests.cs` | 0 / +70〜120 | 欠測、二重キー、欠番、境界、checked 演算など、Unity capture に依存しない検査。 |

新規 file は責務を分けた状態で始め、500 行・3 責務・50% 増のトリガーを実差分で再確認する。using と .meta は既存 Editor 専用 `OneStarMaker.Tests` asmdef の範囲。Runtime、Scene、Prefab、SampleGame、asmdef、Harness、既存 request recorder を変更しない。新規・編集 C# は `#nullable enable`、Unity 側の `record`、`Task.Delay`、`Thread.Sleep` を使わない。UnityEngine.Object を扱う場合は Unity の null 比較。repo 相対 path は 150 以下。

- **窓:** Focus 生成・Backend AdvanceTick（継続の配送含む）・Oracle・P snapshot の後、Tick の直接呼び出しだけを囲む。`Q`、集計、ログ、capture の読取は窓外。既存の `decorate` 引数へ byte 専用 wrapper を渡す。`IsLoaded` は素通し。元の `RequestAdd/Remove` を内側の別窓で同期呼び出しし、元の `UniTask` をそのまま返す。窓は `finally` で閉じ、結果は前割当の記録バッファを使う。wrapper 自身の窓内 managed overhead は同じ形の空対照で 0 を確認する。`IsLoaded` の同期照会と Controller の発行判断・in-flight 更新・完了継続の同期登録は政策窓に残す。後の `AdvanceTick` が配送して続く完了処理は窓外。各 Tick で P/Q の `Adds`・`Removes` の差を種類別の受付窓件数と突合し、受付 marker の欠落や重複を拒否する。checked で総量から重ならない受付窓の和を引く。Tick scope に計時 delegate の生成や assertion を入れない。対照の配列参照は事前に確保した領域に保持し、窓を閉じてから配列の本数・長さ・実行した thread と位置を照合して記録する。counter の値や Profiler marker の成否と独立に、予定した割当が実行されたことを確かめる。
- **経路 1:** `GC.GetAllocatedBytesForCurrentThread` の開始・終了差。counter API の読取、thread の照合、受付ごとの値の格納・加算に managed allocation が無いことを空対照で確認。同じ thread を維持し、反復の前後で対照を確認する。
- **経路 2:** Editor Profiler CPU raw capture。`ProfilerMarker` の Tick と受付の scope を暖機・事前生成する。専用 batch の `ProfilerDriver.profileEditor` と `enabled` を退避して Editor の CPU sample を収集する。実験が自分の capture を所有できない時は既存 capture に触れず実行基盤不成立とする。範囲の確実な分離に必要なら専用 batch に限り capture 履歴を開始前に空にする。単独の capture 内で、試験スレッドに出した一意の開始と終了の marker を同じ raw threadId 上に識別し、反復・Tick を同定する。raw tree 内の `GC.Alloc` 子孫の metadata index 0（bytes）を集計する。重なる受付窓は拒否。thread を index 0 に決め打ちしない。frame index・native thread identity・marker index・集計に使った metadata を原記録に含める。`GetMarkerMetadataInfo` で metadata の型と単位を照合し、`GetSampleMetadataCount` で各 sample の値の存在を確かめる。開始終了と一連の 160 窓が揃い、同 capture 内の前後の既知割当と空対照が通り、buffer drop/overwrite/metadata 欠落の徴候が無い時だけ、event の無い Tick を 0 とする。Profiler の記録・読取に必要な frame 更新は UnityTest で待ち、Tick の中では yield しない。既存の Editor を操作せず isolated batch process の状態を復元する。Deep Profile と allocation callstack は使わない。`ProfilerDriver.SaveProfile` の成否を確認して capture を保存する。後続への比較には engine 組み込みの metadata を使い、raw ファイル独自の解析器を作らない。
- 比較は同一 backend・窓・経路に限定。capture の介入と別 host の影響を報告する。byte の結果から時間、native、Player の性質は判定しない。実経路の観測名・表示は S-9-4a、Player は S-9-6、性能最適化と 0 byte guard の判断は S-9-7。
- 実装順は共有 fixture と窓の純粋な検査 → runner の計測口と受付 wrapper → 2 経路の対照・収集 → 反復と記録。Phase B は計画を成立させる最小の test code を書き、正式な計測値を取る Phase C と分ける。ここにない依存・共有状態・製品 API が必要になれば Phase A へ戻す。

## 5. 検証と保存

- A の調査は静的照合。対象 Unity `6000.6.9f1` はローカルに存在する。batch の Editor profiler raw の frame 確定・取出し・保存は未確認。凍結後、C の専用 filter で対照の capture・XML・runner step を最初に確認する。適格性確認で原値が欠けた時は、独立した正例実行の記録と照合して §2.1 の分岐を適用する。
- T0 は docs-audit・contract-audit。T1 起点は `pwsh tools/run-tests.ps1 -Filter '^(?!.*\.(?:S92_AC5_6_Measurement|S92ByteExperiment))OneStarMaker\.Tests\.Streaming\.' -WithGraphics`。Harness README の実測どおり filter が当たると Explicit も実行されるので、既存の時間測定と新規 byte 実験を除外する。T1 は通常 Streaming（既存 guard と runner/fixture と新規 record 用 leaf）。変更型を参照する周辺 test があれば検索で足す。正式な高コスト測定は B で実行しない。B 出口の追加の動作確認は対象なし（EditMode の対照と正式 run に手順が閉じる）。
- 判定 C は専用 `pwsh tools/run-tests.ps1 -Filter '^OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingPolicyByteTests\.S92ByteExperiment$' -WithGraphics -OutputRoot <専用出力先>` を GO 候補 head で原則 1 回。今回の step が passed / exit 0、Unity が自然終了し、同一 invocation の XML に専用 leaf 1 件だけが Passed であることを照合する。leaf の Passed は実験結果の完全性を表し、byte の取得可否は §2.1 の機械可読な状態から判定する。通常 T1 の再利用は flow の条件を適用する。同じ判定に使う T1 の XML で `S92ByteRecordTests` の必須 leaf がすべて存在して Passed であることと、Explicit の実行が無いことを確認する。専用 leaf の Passed では、通常 T1 の失敗や証拠不足を解消できない。誤実装への検証は AC2 の欠番・metadata 欠落・外側/受付の合成負例で行い、別 Unity patch run は設定しない。
- 判定担当は実験実装の集計を再利用せず、生記録から直接照合する。自作の照合 script は予定しない。
  - 測定成立候補では、6 条件の固定表から 30 開始/終了と各 160 Tick、窓の連続・50 静穏 Tick、採用経路の一貫性を照合する。小・大・倍数の対照と受付の入れ子対照（A+B、A、B）、各条件の初回・移動の境界・静穏 1 Tick を原値から算出し、区間の件数と代表集計行を照合する。正式 raw profile と全列は高コスト証拠として、C の最終ラウンドで取る。
  - 両経路未成立の候補では、各経路で正例を実行した独立記録、必要な原値が得られなかった証拠と理由、通常 T1 と専用実行の成立、引渡しに正式測定の数値を含まないことを照合する。§2.1 の判定未完了に当たる異常があれば未成立として引き渡さない。
- 同一 PC の Artifact Storage に stage。専用 test は Unity の `-testResults` から今回の GUID 付き出力ディレクトリを解決し、そこに raw capture と記録を置く。専用 filter/Unity log/XML/step と controls・すべての状態・採用時の raw と全列を、head と manifest で束ねる。次担当には Git 外の取得案内を渡す。取得担当が別 session で fetch と全 entry の hash・閲覧を確認する。妥当な欠測でも生の対照を保存する。
- 最終 head の全回帰ゲートは `pwsh tools/run-tests.ps1 -WithGraphics` で実施、Inconclusive 0 を条件とする。既知の描画なし Null VFX 25 件は owner 受容済みの Inconclusive。今回の描画ありの検証を置き換えない。終了 stall は Harness の既知規則に従う。

### 5.1 A2 の独立レビューと A3 の採否

A0・A1・A3 は主担当（Codex / GPT-6 / OpenAI）。A2 は起草に関与していない別々の Codex session（GPT-6 / OpenAI）。互いの所見は非共有。同じモデル系列なので共通の見落としはありうる。

| 観点・固定入力 | 所見 | A3 の採否 |
|---|---|---|
| 目的。§1 の目的・利用者の原文のみ、SHA-256 `5c17a46e2e7f7d52e5e5a00d071567f7228c0d4db2ec56e5ca20da8b65f832a2` | 同期の境界、同じ条件で再現する情報、計測器の確保と既知割当の対照、0・測定不能・未実施の区別。手入力・常時計測・推定・byte 上限の導入は不要。 | 採用。同期 Tick 総量と控除後の政策 byte を両方記録し、runner が機械で取れる実行条件と欠測状態を残す。常時機構と時間・byte の予算判定は対象外。目的・利用者の文言は維持。 |
| アーキテクチャゲート。固定 base は §0。A1 copy SHA-256 `ee6ec8d3fcde8994e9a5c8247fd3110bb7bce61576cee26c7164a476f92aae1`。checkout の HEAD・clean と copy の SHA を確認。 | 広い T1 filter は旧時間計測と新 byte 実験の Explicit leaf を選び得る。 | 採用。通常から両者を除き、判定 C の実験を完全名で選ぶ。一致する XML と step を要求。 |
| 同上 | 受付 marker だけの欠落は前後対照と Tick 連番を通り、模型の byte が政策側へ混ざる。 | 採用。P/Q が数えた Add/Remove と窓の件数を種類別に照合し、受付欠番の負例を加える。 |
| 同上 | Recorder を受付 wrapper に流用すると List の確保が入る。取得と窓・記録の検査の責務が曖昧。 | 採用。再利用は Runner の decorator 注入口まで。byte wrapper と capture 非依存の検査を別責務として明記。 |
| 同上 | UniTask Tracker の OFF、継続の帰属、raw と invocation 専用出力先の対応を明記する。 | 採用。既存条件を引き継ぎ、同期で起きる登録と後の配送を区別した。原記録は `-testResults` に結ぶ。 |

アーキテクチャ担当が統合差分を再確認し、3 件の阻害の解消を確認した。再確認で見つかった旧稿末尾の重複は削除し、§0〜§9 が一度ずつ現れることを確認した。

**外部計画レビュー 1 巡目（revision 0、`1f9dc8c8`）** [レビュー原文](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/317#issuecomment-7889134699)

| 所見 | revision 1 での採否 |
|---|---|
| 受付窓が Tick 終端まで延びても、控除後 0 の対照では見逃す。 | 採用。AC1 の単独実測 A・B を使い、受付終端から Tick 終端の間に政策側の割当 B を置いた入れ子対照を AC2 に追加。Controller が受付後に継続を登録する位置を検証する。 |
| 観測機構が原値を取得できないことと、取得後の集計や合成負例の不良を区別する。 | 採用。経路未成立の条件、切替を許す条件、判定未完了が優先する場合を §2.1 と §5 に明記。通常 T1 の必須 leaf の結果も独立に要求する。 |
| Scene Kernel と並行可。得られる値の適用範囲を明記する。 | 採用。K2 後に得られるのは同じ模型条件での政策側の再測定。Kernel 側の検証には実 backend が要る旨を §2 に記載。 |

AC2 の観測と判定分岐が変わるため、A2 アーキテクチャ担当が差分を再レビューした。対照が正式測定と同じ窓の開閉処理・受付 wrapper を通ることと、測定成立・両経路未成立で判定 C の照合対象が異なることを追記した。目的・利用者の文言は同一で、目的レビューの再実施は不要。[外部計画レビュー再確認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/317#issuecomment-7889296026) は revision 1 の `71877763` を読み、前回の 2 件の解消を確認し、阻害なし。受け入れ条件と計画本文の変更は不要。owner の凍結判断は §0。batch の raw frame・metadata の取得は判定 C で初めて確認する。

## 6. Phase B・動作確認

- 担当は Codex / GPT-6 / OpenAI。凍結 snapshot、専用 worktree、PR #317 の開始 head と票を照合した。並行 PR 一覧と Streaming の参照を調べ、凍結した T1 filter で既存呼び出し元を全て含むことを確認した。
- AC2 の正例と正式測定は同じ Tick 開閉、受付 wrapper、窓集計を通る。対照では受付スタブ内の 4,096 byte と受付から戻った直後の 8,192 byte を別位置に記録し、AC1 の実測 A・B から A+B、A、B を照合する。観測が欠けても、有効な原値・窓・実行に矛盾があれば判定未完了となる。収束と静穏窓を照合できるよう P/Q と Oracle の記録も出力する。
- 実装差分は Streaming の計測テスト配下。共有の workload 定義、Runner の任意 observer、受付 wrapper、counter、Profiler capture と raw 読取、純粋な窓検査を配置した。対照、反復、記録出力を専用型に分け、既存タイミング経路の時間計測と配送・P/Q を維持した。変更した Runner は 35% 増以内で、各実装ファイルは 500 行未満。製品 API・依存・所有者の変更なし。
- T0 は docs-audit がエラー 0、既存の作業台警告 6。contract-audit がエラー・警告 0。差分の空白検査も通過。
- 通常 T1 は §5 の凍結 filter と `-WithGraphics` を使用した。Unity 6000.6.9f1 / Direct3D 11、invocation `821e2079-1696-4ad3-be86-561b0b65a22a`。XML root は Passed、293 Passed（必須の `S92ByteRecordTests` 20 leaf を含む）、Failed 0、Inconclusive 0。旧時間測定と新 byte 実験の Explicit 8 leaf は全て Skipped。step は passed / 0、Unity は自然終了 / 0。Unity process は約 73 秒、XML のテスト時間は約 14 秒。レビュー対応中の中間 run は構文エラーで XML 未生成。修正した固定実装 head で取り直した。
- 動作確認は §5 に従い対象なし。専用実験（counter・Profiler の実機対照、正式 byte 計測、raw の取得・保存の実測）、判定 C、全 EditMode 回帰は未実施。byte の値と経路の成立可否は未判定。

### 外部実装レビュー対応

外部レビューは引継ぎ head `776cd48d` と実装 head `9a2f3995` を静的に確認し、阻害指摘なし。6 点を下記のとおり反映して現行の実装 head を固定した。発見 C による確認は未実施。[レビュー原文](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/317#pullrequestreview-6432692526)

| 指摘 | 対応 |
|---|---|
| 計測 OFF | counter の完了した読取と raw の開始・終了で確認した取得状態を、窓集計への入力にする。計測 OFF の合成テストは未取得の probe を使う。 |
| 暖機 | 既存時間計測と同じく各条件を測定前に 1 反復暖機する。選択した経路の observer と受付 wrapper を通し、raw の capture は開始しない。正式反復は従来どおり各条件 5 回。 |
| 履歴上書き | 初回に観測した有効な first frame を固定し、待機と保存時に比較する。待機ごとの first/last を記録する。履歴が空の状態から始まる合成負例を追加した。 |
| 実行 watchdog | 10 分の NUnit 上限の内側で 10 秒早く協調チェックを失敗させ、保存・復元を行う余裕を確保する。 |
| 集計件数 | 報告を完了した反復と、その報告が出した Tick を数える。 |
| 責務の対応 | 下表に記録した。適格性と合成窓の判定は `StreamingPolicyByteRecords` に移した。 |

| 型 | 責務 |
|---|---|
| `StreamingPolicyByteControls` | 同じ Tick 開閉と wrapper を使って対照を実行し、配列の本数・長さ・thread・位置を独立に記録する。 |
| `StreamingPolicyByteRun` | 反復ごとの Runner、P/Q、収束・静穏窓の検査と per-Tick・分布の出力を持つ。 |
| `StreamingPolicyByteOutput` | 今回の invocation の出力先、実行条件、窓の記録形式を扱う。 |
| `StreamingPolicyByteRawFrame` | `StreamingPolicyByteProfile` が特定した frame の view を開き、所属・marker・metadata を読んで解放する。 |

### 発見 C 差し戻し対応

- Phase B 差し戻し担当は Codex / GPT-6 の別 session。raw 対照で metadata が部分欠測しても、取得済みのイベントの位置・値・受付への帰属を照合する。欠測した正式値の補完は行わない。変更は RawFrame、Records、合成テストの3ファイル。全て capture 非依存で再現できる検査は Records に保ち、raw view の走査は RawFrame に置く。
- 固定実装 head で contract-audit はエラー・警告 0。docs-audit はエラー 0、既存警告 6。§5 の描画あり通常 T1 は invocation 921bcfaf-e16e-4a0d-ae66-7b30456467ec。Unity 6000.6.9f1 / Direct3D 11、XML Passed 294（元の必須 20 leaf と追加合成テストの計 21 record leaf を含む）、Skipped 8（Explicit）、Failed 0、Inconclusive 0。step passed / 0、Unity 自然終了 / 0。
- 固定した B 差し戻し結果はローカル固定済み（未昇格）。取得案内は同一 PC の handoff-guides/s-9-2-byte/phase-c-local/b-return-guide-67fa584b.json。次の受取担当は C′ と判定 C。

## 7. Phase C・全回帰ゲート

- 発見 C は Codex の gpt-6.3-astra による別 session。外部実装レビューの対応 6 件を確認した。raw の部分欠測により取得済みの矛盾が隠れる経路を B に返し、67fa584b の修正で解消を確認した。未解決の阻害なし。
- 判定 C は実装と分離した gpt-6.3-astra の新規 session。同じ実装 head の描画あり T1 を再利用した。293 件の旧 B 結果から必須 20 leaf を確定し、修正後の 294 Passed に必須 20 と追加 1 が揃うことを XML と step で確認した。
- 専用実験は §5 の完全名 filter、描画あり、実装 67fa584b で 1 回。invocation 1a72c0ef-4178-4dc3-b199-b3378238a827。step passed / 0、Unity 自然終了 / 0、XML の専用 leaf 1 件 Passed。対照の割当を各経路で同一 thread 上に独立して確認した。counter は全対照の開始値・終了値が 0。Profiler は 120 update と保存時まで frame index が -1 / -1。正式な managed byte は全値欠測。GO は凍結 §2.1 の両経路不成立の分岐。6 条件の正式採取は未実施。
- 全回帰ゲートは通過（67fa584bc9949d3c5f95ef149e568261943f084f）。空 filter、描画あり、invocation d849a757-22f5-4bd3-b3ba-d3d46c606dd0、XML root Passed、4,535 Passed、58 Skipped、Failed 0、Inconclusive 0。XML 完成後に既知の終了 stall の停止規則で当該 Unity を停止。watch exit 0、stopConfirmed と runnerExitedAfterStop が真、step passed / 0。stall-note と見張りの原記録を同じ保存物に含む。全回帰専用の例外を適用した。
- develop に並行で入った #316（5c35a1a7）は未配線の Scene Kernel と専用 offline tests。対象差分に共通 file がなく、Kernel フォルダ外での参照、Streaming tests、Packages、ProjectSettings、Harness の変更なし。判定・全回帰の実装 SHA は維持する。

## 8. Phase C′

- 独立レビューは Claude Sonnet 5.5 の新規 blind session。初回と 67fa584b の修正差分の双方に未解決の阻害なし。
- 証拠の監査は別の Claude Sonnet 5.5 の新規 blind session。通常 T1 と専用実験の package を独立の期待 hash 付きで取得し、原記録を監査。PASS。判定 C と照合し、全値欠測と正式測定の未実施で一致。raw の frame 進行を独立に示す記録は無く、結論はこの実行の手順・環境に限る。
- 両 C′ 担当は PR 議論、発見 C と判定 C の所見を入力にしていない。判定担当とは別系列。

## 9. Phase D

- 原証拠は同一 PC の Artifact Storage にローカル固定。判定の原記録は C′ が受取照合済み。全回帰は同じ task に固定済み。全回帰と削除前 HANDOFF・最終所見は Phase D 受取側で照合する。
- S-9-4a には handoff-guides/s-9-4a/s-9-2-byte.md から原記録を渡す。時間・照会数・構造・trace は PR #239 を引き継ぐ。
- Evidence 清掃 job の登録は passed。直近 job は partial。task は active。保存確認の後に harvest と HANDOFF 削除を行い、owner の最終 SHA の承認を待つ。
