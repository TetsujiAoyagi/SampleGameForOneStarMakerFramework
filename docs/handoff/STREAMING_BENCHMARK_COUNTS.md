# S-9a-3: Streaming の件数測定

## 0. メタデータ

- type: `slice`; status: `A`（A1 初稿、未凍結）
- branch: `codex/streaming-s9a3`
- implementation base commit: `7392331aa052af84393be4ce3cb7460883b72931`
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: normal（test-only、公開 API・asmdef・製品寿命の変更なし）
- owner: root; created: 2026-12-01; expires: 2026-12-31 または置換 revision
- harvest to: `docs/handoff/STREAMING_POLICY_BENCHMARK.md`、`docs/streaming/STREAMING_CURRENT_SPEC.md` §6、Architecture §21 §9
- Phase A snapshot / Phase B result / evidence / C' blind bundle: 未生成。取得案内は生成後に担当へ渡す。
- 引継ぎ票: 外部計画レビューへ。A2 の初稿レビュー後の改稿案であり、影響する観点の再レビューと人間の採否・A3 凍結は未完了。まだ B に引き継がない。

## 1. 目的と対象外

- 目的: 固定した 24 workload に対して現行 WorldStreamingController の件数を測り、B1〜B4 の適否と結果の適用範囲を再現可能な証拠で判断できるようにする。
- 利用者: ベンチマークを実行し結果を評価する OSM の開発者。
- 対象外: 実 backend や実ゲームの性能保証、時間・確保量（S-9a-4）、公開 telemetry（S-9a-5/6）、候補数だけを比較する追加 workload、製品 Controller の改変。
- 現況: S-9a-1/2/2b は develop に統合済み。program §4・§5 は模型、oracle、runner、未解決事項と予算案を定める。runner は Tick ごとに集合を複写し、Metrics は全観測列を受け取る。retain-only の帯と長い列の実用性は未検証。
- A0 の制約: Game → Framework、既存 asmdef と公開面を変えない。正の backend 遅延、候補と設定の固定、専有 backend、各 Tick の実行、duplicate なし、停止後の focus 固定。Unity テストは Phase C。予算は結果を見て変更しない。
- UC: 開発者は実行時に明示的な test filter を選ぶ（通常回帰に重い測定を混入させないため）。24 件の名前・配置・設定・軌跡・判定は開発時の固定 manifest から機械が決める。実行者は値や期待値を入力しない。

## 2. 意思決定と受け入れ境界

- 問い: 定義した 24 条件の各反復で B1〜B4 は成立するか。非成立、前提不一致、未収束、測定不能を区別できるか。
- 不変条件 I1: 測定は Controller の計算、要求、模型の状態を変更しない。経路: runner の Capture と backend の Peek、oracle と Controller の距離計算。探索した境界: 各 Tick の配送→P→Tick→Q。観測自体が IsLoaded を増やさないことを既存 runner test と追加の test で確認。測定時の GC・メモリ影響は時間測定へ一般化しない。
- 不変条件 I2: 不正・重複・未収束・窓未完了・数値不一致を成功と記録しない。経路: Metrics.Validate と duplicate 優先、Measure の Convergence / WindowComplete、float の平方根と double の二乗距離。未確認: 全 workload の数値同値と長い列での実行可能性。
- 成立条件: 24 固定条件のそれぞれについて、再現に要る manifest、P/Q 由来の件数、B1〜B4 と適用可否、観測終了理由を記録し、独立な検査で判定できる。要件未達や証拠欠損は GO にしない。
- AC1: 2 候補数 × 2 focus 数 × 3 動き × 2 密度を各 1 件生成、重複・欠落なし。候補は DenseGrid 40×25 / 100×100、間隔 100、focus 始点は program §5.2。focus の式と停止 Tick は A2 でレビューするため下記案を明示する。
- AC2: Tick k≥0、位置の x 変位を still=0、linear=50×min(k,40)、teleport=2500×(floor(min(k,40)/2) mod 2) とし、全 focus に同じ変位を加える。停止 Tick s は still=0、linear=40、teleport=40。teleport は k=2,4,…,40 に 20 回跳び、20 回目は始点、以後固定。各式の境界 k=0,1,2,39,40,41 を test する。
- AC3（改稿案）: Tick 0 から s 以降の最初の収束 c を探索し、c が s+5000 以下なら [c+1,c+50] を含む観測で結果を算出。c が無ければ s+5000 を含めて終了し未収束・窓未完成を記録する。先行入力不正で c が確定不能なら診断用に s+5000 まで duplicate を検査し、実行不能なら欠測。Metrics の相対値 Convergence に s を足した c は P と同じ Tick の Q の要求なしで確定する。program の「5,000 Tick」の起点を s にする提案であり未凍結。
- AC4: B1 は各 Tick の照会≤候補数、B2 は Q の Add 保留≤2。B3 は duplicate・距離違反と、完成窓における retain 外 resident、全 Add/Remove 保留、全 Add/Remove 要求がそれぞれ 0。負例は 1 件超過、duplicate、距離違反、窓未完成の各 test で FAIL または未判定を確かめる。
- AC5: B4 は D+ceil(need/2)×3、D=3、need は s の P の desired の未ロードまたは Remove 保留の和集合。c−s を比較する。数値領域は各候補・各異なる focus 配列について、複数 focus の最小値をとった Controller の float 距離・半径分類・距離順と独立 oracle の double 二乗距離を比較し、集合と大小・同距離の関係が一致する場合のみ B4 を適用する。等距離と丸めで異なる順は区別し、不一致はその証拠と共に B4 適用不可として残す。B3 の距離違反と retain 外 resident も oracle に依存するので、不一致の場合の扱いは未決。政策上の FAIL と混ぜない。
- AC6: retain-only の id を含む固定列で stale、収束の resident ⊆ retain、窓の retain 外を検証し、desired を誤用した負例を区別する。既存 metrics と runner の検査を追加する。
- AC7（改稿案）: workload ごとに小さな JSON 要約 1 行と逐次書込みの raw JSONL を分ける。raw は候補辞書・固定 manifest、観測した初期 P、各 Tick の P/Q 累計 Calls/Adds/Removes/duplicate 3 種、順序付き配送、観測した前 Q→P と P→Q の Loaded/Add 保留/Remove 保留の集合差分、終端・窓と footer を持つ。配送・発行から P/Q を生成して書かず、独立照合が配送と観測差分を別々に突き合わせる。Tick ごとの desired / retain / resident の数、移動区間、結果と欠測を残す。候補・focus は manifest から再導出する。case/run/head/revision、Unity の版と UniTask lock hash は evidence 側で raw・XML・step と結び、途切れ・footer 欠落を完成にしない。実際の P/Q 観測自体が誤る故障は差分照合だけでは検知できず、小さな独立期待列と既存 runner test で補う。
- 後続: B5/B6 と測定 overhead は S-9a-4、読み口は S-9a-5、Telemetry は S-9a-6、実環境は S-9b、件数の利用は S-9c。
- 分割の検討: 数値一致、長い列と出力経路は独立に失敗しうる。A2 は有界集計への Metrics の変更と raw 証拠という新しい基盤を指摘した。下の改稿案を基に、測定基盤を先行分割するか本スライスに含めるか、追加レビューで決める。約 500 行という元の見積りを維持できる根拠はない。時間と確保は別スライスのまま。
- GO: 上記の実装・必要な tests・証拠が揃い、各 workload の B1〜B4 が適用可能かつ予算内。NO-GO: 有効な証拠が予算超過を示す。欠測、未収束、適用不可や検証経路不成立は未判定として残し、GO にしない。未収束自体は B4 の条件が成立するなら B4 不達としても記録する。
- 停止規則: 最低条件未達で完了しない。A3 後に条件変更が必要なら revision を再開。例外承認・決定記録: なし。
- 未決: 上の式、5000 の起点、記録サイズ、数値順序の検査の実用性、JSON の保存経路と独立照合の方式は A2/A3 の裁定前。

## 3. 責務マップ

- `Tests/Streaming/Benchmark` の新規 workload/軌跡と数値適用域: manifest と位置の純関数・比較、test assembly internal、1 反復の入力。Runtime / Editor 依存追加なし、Unity の値型のみ。0→約 150〜220 行。別の変更理由である判定・保存とは分離。
- 同じ場所の新規測定入口と writer: NUnit の Explicit 入口が runner と 1 反復の状態を所有し、writer は原観測を逐次保存する。判定は分離。合わせて 0→約 150〜240 行。raw の寿命は run の証拠として保持し、共有 root への任意 path 指定を増やさない。
- 同じ場所の新規 workload tests: 組合せ・境界・判定と数値適用域の負例。0→約 150 行。公開 API なし。必要なら比較器を独立クラスへ分割。
- 既存 `StreamingBenchmarkMetricsTests.cs`（371 行）と `StreamingBenchmarkRunnerTests.cs`（310 行）: retain-only の回帰例を各約 40 行追加。既存の測定意味と runner の結合をそれぞれ検査し、独立した変更理由を持たないため現状は分割しない。500 行等の警報が発火する場合は再判断する。
- `StreamingBenchmarkMetrics`: 改稿案は既存 `Measure`・`Result` の振る舞いを保ち、内部を 1 Tick `Observe` / `Complete` に抽出する。既存 wrapper は固定窓と Tick 結果を保持、測定側は収束後の動的窓を設定し Tick 結果を逐次 writer に渡す。前 Q、現在の観測、各 ID の区間状態だけを保持する。先行入力不正で集計を凍結しても残りの観測の duplicate は検出し、後発 duplicate 優先を維持する。既存約 242 行の移動に加え約 70〜130 行増を想定。既存 test と手表の有効・無効列で両入口の結果の一致を検証する。責務の境界と所要の独立レビューは未完了。
- `StreamingBenchmarkRunner` / oracle と製品 asmdef・Runtime は変更しない案。実記憶量、失敗時を含む上限、保存経路の成立は未実測。

## 4. 実装計画

1. 組合せ・位置・境界の純関数と test。2. retain-only の固定列を追加。3. 数値一致と予算判定の負例。4. Explicit 測定と記録。5. 規定の検証へ渡す。
- 差し戻し: メモリ/時間で 24 件を観測できない、計画外の API・依存や runner の契約変更が必要、保存出力が得られない、B4 の条件を観測前に確定できない場合。

## 5. テストとレビュー計画

- 単体: 24 名称の一意性、各座標と停止境界、retain-only、予算の境界と負例、数値一致と不一致、未収束・窓未完成。
- 差し戻し起点 filter: `OneStarMaker.Tests.Streaming.Benchmark`。判定必須: この filter、24 workload の Explicit filter、最終全 EditMode。全回帰除外なし。
- 検証経路案: 判定 C 担当が指定 Unity version の checkout で既存 Editor の占有を確認し、標準 `pwsh tools/run-tests.ps1 -Filter <確定した測定 test の完全名>` を実行。case 固有の JSONL を run-tests が渡す testResults の親の run 専用 directory に `CreateNew` で作る案。XML の case 集合・件数、step/自然終了、JSON 要約 24 行と raw の header/footer・hash を確認し、対象 head と raw を evidence bundle に収録して C/C' へ渡す。test からの testResults path 発見、Explicit filter と Progress の保存、容量と長時間動作は未確認、初回確認は Phase C。小規模 case で先に経路を確認し、不成立なら基盤を整えるか問いを分離し A に戻す。完全 filter 名、監視・停止上限と証拠の受渡しは未確定。
- 高コスト証拠: なし（長時間・資源消費の程度は未知で、A2 で再評価）。人間の目視判定: なし。
- 判定 C の照合 script: **判定 C の offline 実行案**。24 件の原記録から B1〜B4 を独立に照合する。合成例と期待値、原記録の形式、隔離実行環境は未確定。採用し合成期待値を凍結する場合、外部計画レビュー反映後・凍結直前に独立 session の照合の試行が必須。Docker daemon は利用できない。WSL Ubuntu の `bwrap --unshare-all` による短い probe は起動し、ユーザー領域が見えず network interface は loopback のみだった。これは実行環境の成立の一部に限り、環境変数の消去・host socket や資格情報への非到達・入力 mount と偽 transport の扱いを含む完全な隔離は未確認。確認なしに試行 script を実行しない。
- 機械検査: docs-audit、関連 test の XML 集合と runner 終了、証拠の対象 head を照合。
- A0/A1 主担当: Codex / OpenAI。C' 予約: 未定。A2 の担当・独立性は実施後に記録。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー: GPT-6.1 Terra / OpenAI、新規 subagent。目的と利用者の原文のみ、入力 SHA-256 `e0de8dd1e6d39c811b0c0444bc82c92d15559c525fb8e4186ae54c8ec70c331a`。24 件の同一性、対象版、欠落・重複と未測定の区別、基準との対応、再現手順・範囲を求め、手入力・不要な汎用設定機構・Controller 変更を避けるべきとした。初稿の目的と整合。過剰な UI は不要。
- アーキテクチャゲート: GPT-6.2 Sol / OpenAI、新規 subagent、base `7392331aa052af84393be4ce3cb7460883b72931` の clean detached checkout、copy SHA-256 `3277d7025cf7946bc404f1fb7f320ceec5a848fc7e1e10f83fccba3f775ce53a` を本人が照合。起草・他所見未閲覧、同じ OpenAI 系のため系列上の独立性に制約あり。指摘: (1) 10,000×5,000 の距離辞書だけで約 5,000 万要素、収束・窓の実行方式と上限が未設計、(2) 集合の件数だけでは第三者が B3/B4 を再計算できず、巨大な 1 行の経路も未確認、(3) 複数 focus の最小距離・同距離と B3 の適用域・判定優先が未確定、(4) 実行・判定・保存の責務の分離が不足。Unity 実行なし。float32 を模した補助計算では 4 組 × 42 位置に差を見なかったが Unity での一致の証拠ではない。
- 主担当の暫定対応: (3) の窓の修飾範囲と focus 配列を本文に明記。残る適用域・優先順は未解決。(1)(2)(4) は同じ問いを完遂するには構造の再設計または基盤の先行分割が必要であり、改稿して影響する観点の再レビューが必要。レビュー済み copy と現在の本文は同一でない。
- A2 担当の追加設計案: 既存 Metrics の API を互換のまま逐次集計を共有し、実測した P/Q の集合差分と配送を別々に記録する。上の改稿案へ反映。writer はケース固有の run directory、終了 footer を使い、欠測を補完しない。見積りは純増約 500〜810 行。採否と分割の裁定、変更版への独立再レビューは未実施。
- A3: 未実施。外部計画レビュー、人間による外部指摘の採否、照合の試行、凍結は行っていない。

## 6. Phase B 実装結果

未着手。

### 動作確認

未着手。

## 7. Phase C

未着手。

## 8. Phase C'

未着手。

## 9. Phase D

未着手。
