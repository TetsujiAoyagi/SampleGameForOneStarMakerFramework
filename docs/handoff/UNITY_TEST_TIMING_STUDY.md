# Unity テストの所要時間を分けて測り、診断検証の重複を評価する

## 0. メタデータ

- type: `research`（検証の層 program の R1 から独立して着手する調査スライス）
- status: `A`（revision 1、A2 反映、外部計画レビュー待ち）
- branch: `codex/unity-test-timing-study`
- implementation base commit: `b5633d9a829b15ed7bd2b06fc02905df68cc620e`（調査基準。#346 の履歴は参照入力）
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `normal`（保存済み記録の調査と隔離した pilot。正式証拠の扱いを変える後続は別に評価）
- owner: root
- created: 2026-12-24
- expires: 2027-02-28 または後続スライスへの引き渡し
- harvest to: [検証の層 program](VERIFICATION_LAYERS_PROGRAM.md) の R1 の判断材料。恒久的な計測手順が採用された場合の掲載先は [Harness README](../../tools/Harness/README.md)
- Phase A snapshot / Phase B result snapshot / evidence bundle / C' blind bundle: 未生成
- 引継ぎ票: 次は外部計画レビュー。レビュー後に owner が調査範囲と追加起動の上限を凍結する。保存済み証拠を読む場合は既存の取得案内を使い、本番を進行中の checkout から切り離す。試作の着手は凍結後。

## 1. 目的と対象外

- 目的: 既存の Unity 記録からテスト外時間を見積もり、受け入れ条件の証拠を維持したまま減らせる処理を見つける。
- 利用者: OneStarMaker の Unity 検証を設計・実行する開発者とエージェント、および検証条件を凍結する owner。
- 対象: GitHub・CI と保存済み原記録の突き合わせ、時間の内訳、#346 を対照とした compile-only 経路の成立と費用の評価。原記録の入手と区間の判定は調査担当が行う。
- 対象外: #346 の凍結 revision 1 と進行への介入、既存の工程規則・runner・watcher の変更、正式証拠への採用、調査目的の全回帰。timeout・watcher の待ち方・常駐 Editor は別の問い。

| 操作 | 利用者が選ぶ入力 | 固定・自動導出 |
|---|---|---|
| 保存済み run を照合する | 調査担当が対象 run の既存証拠を選ぶ。#346 の 3 case と watcher 付き限定 run を基準にする | GitHub の実装 SHA、invocation、patch、Unity 版、条件から対応付け、別 invocation の原記録を拒否 |
| 実行経路を試す | owner が A3 で実験範囲・起動上限を凍結 | 対象 SHA、fixture、期待診断、順序は凍結版から決まる。担当が専用 checkout と run ID を選ぶ |

### 現況

| PR | 状態と観測 |
|---|---|
| [#269](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/269) | マージ済み。R1 は Unity の固定費を対象とする。V4 採用までは Unity が正式証拠。#260 は 142 起動・約 483 分。判定 C の patch 39 本・3,611 秒の内訳は起動と compile 1,376、timeout 待ち 1,260、終了 439、監視間隔など 428、テスト本体約 108 秒。 |
| [#279](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/279) | 計画のみで取り下げ、未マージ。既存記録の時間集計と watcher の poll 待ち短縮を提案。約 7.5 秒／回は推定。記録の分類・欠測の扱いを今回の計測に使う。 |
| [#251](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/251) | マージ済み。既存 runner の完了を一度待ち、XML と process の終了・停止の記録を得る。最終改訂の検証は offline 13 件、Unity 11/11 Passed。 |
| [#277](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/277) | マージ済み。新規凍結の全回帰は `-WithGraphics`、Inconclusive 0。描画なしで自然終了した既存 3 回はいずれも Inconclusive と Unity exit 2 が併記された。後続 #302 の描画あり全件は Inconclusive 0 で、描画ありのテストが回帰を 1 件検出。 |
| [#303](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/303) | マージ済み。初回全件の成立と修正範囲を条件に class の再実行を許す。#302 は全件 4,436 件・約 52 分、対象 class 6/6・約 1.3 分。[#302 の原記録の要約](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/2809c629/docs/handoff/SCENE_SYSTEM_SS2_TREE_CLOSURE.md#全回帰ゲート) |

[#346](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/346) は Draft。取得時の PR 本文は判定 C・証拠監査完了、全回帰ゲート実行中と報告する。計画の正本は [凍結版 HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/576075187231bbbb858c67066dee198cf6978ff8/docs/handoff/UNITY_FAKE_NULL.md)。診断位置は [修正後 HANDOFF §6](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/a5cd74c26eca199e80fa99f93caaf53c58527633/docs/handoff/UNITY_FAKE_NULL.md#6-phase-b-実装結果)、実行対象は [実装 head 99ed1556 の driver](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/99ed1556903ce880735633b5b470428b5bf80f5c/tools/UnityNullAnalyzer/verify-unity.ps1)。[CI の analyzer job](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/51590624887/job/159454796659) は 25 + 17 + 1 + 21 = 64 件、失敗 0。配布 DLL は固定 SDK による再ビルドと照合し、欠損、LFS ポインター、改変を拒否する。

### #346 の起動と証拠

3 case は同じ Unity 6000.6.9f1、同じ checkout に対して描画ありの VFX テストを実行する。所要は依頼時に提示された概数。合計約 784 秒、通常版が約 86%。各区間の原値は保存済み記録との照合待ち。

| case | runner 所要 | 固有の確認 |
|---|---:|---|
| 通常版 | 約 671 秒 | `Library` がない checkout の初回 import。LFS 実体の hash、RoslynAnalyzer importer、Bee の analyzer 入力と通常参照、既存警告の分類、ロード・分析エラー、通常版の VFX 挙動。 |
| 陽性 | 約 61 秒 | OSM Runtime と SampleGame Common の実コンパイルで、固定した 4 ID が各 1 件ずつ、計 8 件。物理 path・行・列・ID・severity を照合し、陰性行は 0。patch 下でも test が発見・ロードされ、VFX が通ることを確認。 |
| 修正後 | 約 52 秒 | 両 assembly の修正した箇所に診断 0 件。別行に残した `OSMFN001` が各 1 件、計 2 件で再コンパイルと稼働を確認。patch 下でも test が発見・ロードされ、VFX が通ることを確認。 |

全 3 case が同じ `OneStarMaker.Tests.Rendering.Vfx.VfxSystemAdoptTests.Adopt_RegistersOnly_ThenStartsAtFirstReflectionPoint` を対象にする。陽性と修正後は専用の未呼出クラスを 2 ファイルに加える。VFX を通常版の 1 回に集約すると、patch 下の Editor/test assembly の発見・ロードと VFX まで成功した観測が失われる。将来の適用は、fixture が描画、寿命、テスト入力、共有状態に届かず、patch 下の VFX 実行を要求しない受け入れ条件に限る。実行時入力や compile define、asmdef、共有状態に届く patch は従来のテスト付き経路で評価する。#346 の正式な受け入れ条件は 3 case の VFX 成功を含む。

## 2. 意思決定と受け入れ境界

問いは「既存記録で時間の内訳を説明でき、通常版 VFX 1 回と陽性・修正後の実 Unity コンパイルで、診断の保証と復元を維持できるか」。通常版に紐付く証拠は実験対照として元の記録を参照する。

### 不変条件

- **出所と完了が確かめられること。** #346 の実行処理には、同じ `Library` に古い Bee 応答ファイルが残る経路と、基盤の終了コードだけが 0 になる経路がある。head、fixture の bytes、DLL の hash、invocation、同じ起動でのコンパイル完了、専用出力の完了記録、自然終了を突き合わせる。Scenario の `forced=false` と exit 0 に加え、実行担当が保持する停止記録を確認する。外部停止の可能性が残る run は不成立。
- **受け入れ条件の保証と復元。** analyzer としての実稼働、通常参照への混入防止、陽性 8 件、修正後の稼働確認 2 件、修正箇所と陰性行の診断 0 を維持する。patch の適用と復元、HEAD と clean の照合を既存 Scenario に委ねる。終了不明や lock 保持の checkout は隔離し、採用不可とする。
- **影響範囲。** 現行の凍結条件を正式 run に適用する。調査結果は将来の A1 の入力とし、無断で正式証拠に昇格させない。調査用の全 EditMode は 0 回。

### 成立条件

| 条件 | 合否 |
|---|---|
| AC1 時間の照合 | 各 run の合計、既知の区間、時刻の根拠、未分類を残す。XML 欠落や現行 invocation の不一致を 0 秒扱いした集計、二重計上は不合格。4 区間のどれが不足するかと次の観測点も記録する。 |
| AC2 コンパイル経路 | pilot の 2 case で、実際の対象 Unity compiler が対象 2 assembly を新規コンパイルしたことと、期待する診断集合が完全一致することを確認する。通常版 VFX の証拠も照合する。欠測、余分な対象診断、load／compile／analyzer エラー、通常参照混入、前回の成果物の混入、強制停止は不成立。 |
| AC3 復元 | 両 patch について、適用 bytes と終了前後の状態を照合し、終了確認後の HEAD・index・worktree が適用前に戻り、隔離の有無を判断できる。 |
| AC4 費用 | warm の対照条件が揃った場合に後半 2 case の総所要、採取・照合・復元の費用、計測の不確かさを比較する。採用検討の目安は同条件で 10% 以上、かつ不確かさを超える短縮。提示値では約 11 秒。単一ペアの観測として扱う。 |

**判定**。2 case の pilot が成立して AC1〜4 を満たせば `GO`（後続の設計へ提示）。保証・復元の失敗は `NO-GO`。短縮余地が乏しい、対照不足、比較条件差または費用未達が残る場合は `CONDITIONAL ACCEPT`（観測と、得られた場合は成立した経路の事実を後続へ渡す）。未分類または実測値を記録し、追加起動で埋めない。

**分割判断**。計測と最大 2 case の試行は、費用と保証を比較する一つの調査とする。恒久実装、#279 の watcher 改善、timeout、正式な受け入れ条件の変更は独立した変更理由があるため別スライスに送る。R1 の後続で保有し、検証の層の V4 の順序は program の既存方針に従う。

A3 後の例外承認と決定記録は現時点でなし。owner の判断は外部計画レビュー後の凍結と、後続で正式証拠に採用する場合の受け入れ境界に限る。

## 3. 責務マップ

| 配置 | 責務・所有・入力 | 増分 |
|---|---|---|
| この HANDOFF | 計測・調査条件と結果の読み方。調査スライスが所有し、期限または後続への引き渡しで整理 | 新規 1 文書 |
| `tools/Harness/Scenario.psm1` と既存 watcher | Scenario が checkout・lease・patch・復元と process の寿命を所有。watcher は runner 経路の XML 完成・終了・停止を観測 | 0 |
| 隔離した調査入力 | 必要な場合に限り、実行 case と照合用の小さな試作を調査担当が所有。製品 API・asmdef・既存 runner の入力への依存追加はなし。compile-only は Scenario の batch 経路を候補とする | tracked 実装 0。凍結時に必要性と試作の上限を決める |

## 4. 実施計画

1. **追加起動 0。** #346 の 3 case と既存 watcher 付き限定 run 1 本の記録を読み取る。普通のテストを今後起動する場合は既存 watcher の完了通知を使う。#346 の既存証拠は Scenario から取得する。
2. **区間を記録する。** `step.json` の process 開始・終了および単調時計、`unity.log` の初回 import と compile 開始・完了、`results.xml` の root 時刻・duration、scenario の開始・終了を同一 invocation で照合。初回 import、warm 再コンパイル、テスト本体、テスト終了から Unity の実終了までを記録する。cold run 内の compile、起動・順番待ち、domain reload、XML 書込、runner 後処理、監視の検知遅れも境界が読める分を記録する。XML の root は run 全体、leaf の duration は補助とする。watcher の XML 発見時刻は poll 時点で、完了時刻の上側の観測。重なる区間は内包として示し、和で二重計上しない。欠落・時刻矛盾は未分類として合計と区別する。
3. **必要性と比較条件が成立すれば最大 2 起動。** Windows、Unity 6000.6.9f1、対象 SHA `99ed1556903ce880735633b5b470428b5bf80f5c`、同じ DLL と patch、同じ platform と設定を固定する。Scenario の `-Commit` にこの SHA を渡す。取得元と最終利用 case が確認でき、#346 の進行から解放された専用 clean detached checkout だけを候補とする。既存 `Library` は同じ project、Unity、設定、対象 SHA に由来することを確認する。case の直前に前回の入力と対象の Bee 出力を記録する。対象 SHA に tracked の `tools/UnityNullAnalyzer/positive.patch` と `fixed.patch` を checkout 相対で読み、bytes を記録する。`-After` で陽性の診断・自然終了・復元を照合し、どれか不成立ならエラーを返して修正後を開始しない。先に `Library` 内の陽性出力を採取し、修正後の case にはその出所を引き継ぐ。通常版の cold run と VFX は既存記録を対照にする。warm 状態を新規起動や他 checkout の `Library` の複製なしで用意できなければ観測で終了する。
4. **候補経路と比較。** `Invoke-ScenarioBatch` から対象 SHA に存在する [PlayerInputFingerprintProbe.Write](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/99ed1556903ce880735633b5b470428b5bf80f5c/unity/Assets/SampleGame/DependOnAll/Editor/Verification/PlayerInputFingerprintProbe.cs) を呼び、`-osmFingerprintOut` に attempt 専用の新規出力先を渡す。これは Editor メソッド到達の証拠。両対象 assembly の実コンパイルは、新規 `batch-1.log` で対象のコンパイル、期待診断、対応する当該 Bee 入力を確認し、case 間に原記録を固定する。各 assembly の新規 compiler action、同 action に渡った応答ファイル、fixture と analyzer の hash、同 action の診断を結び付ける。応答ファイルの存在・更新だけ、集約ビルドの成功だけの場合は不成立。すべて揃った後に process 台帳の終了確認と復元を照合する。既存メソッドが読む指紋の作成費用も計時に含め、指紋を再コンパイルの証拠に流用しない。case 全体と batch 呼び出しの単調時計を採取し、可能な区間は process 開始・終了（`batch-start` と `process-exit`）でも示す。対照側に同じ区間の時刻がなければ比較は参考値にする。batch の既定は `-nographics -quit`。描画あり runner との比較は経路全体の参考値として AC4 と区別する。毎回の warm case は 5 分を試行の観測上限とし、外部停止も `-KillOnTimeout` も使わず、上限後の未終了は Scenario の隔離に渡す。

| 候補 | 採否の方向 |
|---|---|
| 保存済み記録だけで比較する | 先行。追加起動 0。計測で問いが閉じれば終了。 |
| VFX 1 回 + compile-only 2 回 | pilot 候補。3 起動とプロセスの分離を保ち、後半 2 回のテスト実行の費用を減らせるか測る。 |
| Editor 常駐・patch 切り替え | 後続。起動費を削れる可能性があるが、reload をまたぐコンパイルと診断の識別、Editor 生存時の復元が別の課題になる。 |
| #279 の待機短縮 | 後続。Unity の終了と watcher の終了検知それぞれの費用を測った後に扱う。 |

## 5. テストとレビュー計画

- **判定の入力**。AC1 は原記録と区間表、AC2 は target assembly の当該 compile、Bee 入力、importer 設定、DLL hash、診断の完全一致と通常版 VFX XML、AC3 は Scenario の before／after、AC4 は同条件の総所要と欠測欄。対象 VFX の完全名は §1。実行前に #346 の固定表示から期待を導出し、ログに合わせて変更しない。
- **照合の方式**。保存済み原記録をオフラインで独立照合する。試作を使う場合は欠測、別 invocation、stale な Bee 入力、診断の不足／余分、復元不一致を不成立と読めることを先に確認する。誤実装 patch はなし。陽性・修正後は #346 の固定入力を比較に利用。
- **検証経路**。既存 Scenario batch の実績を基盤とするが、#346 のコンパイル確証をテストなしで取得する経路は未確認。最初の確認は凍結後の調査担当が試行 1 本目で行う。対象と時刻を識別できなければ一旦終了し、基盤整備が必要か記録する。調査試行は 2 本を上限とし、native stall は Harness の停止規則を適用する。
- **ローカル証拠名**。`driver.jsonl`、`before.*`、`restore-before.*`、`after.*`、`runner-1.out.txt`、`step.json`、`results.xml`、`unity.log`、`run-slot.json`、`analyzer.sha256.txt`、`OneStarMaker.Runtime.rsp`、`SampleGame.Common.rsp`、`launcher.json`、`watch-summary.json`、該当時の `stall-note.json`。pilot を行った場合は `batch-1.log` と attempt 専用の指紋出力・終了記録も対象。生の証拠は既存の保管・取得案内で受け渡す。
- **全回帰ゲート**。今回は research のため適用除外。実装スライスでは製品・framework、analyzer DLL／importer、asmdef、Packages、ProjectSettings、asset・Scene、共有 fixture、runner とその入力に届く変更を最終 head の全 EditMode に進める。現行の [flow.md](../../.agents/skills/osm-workflow/references/flow.md) に従い、監査等の完了後に空 filter・`-WithGraphics` で 1 回。初回は全件、失敗後の限定再実行は #303 の全条件が成立した場合に使う。計測ツール化で runner 入力に届かない場合の適用除外・代替証拠は当該スライスの A3 で扱う。
- **機械検査**。`pwsh tools/docs-audit.ps1`。計画 PR は文書の検査のみ。調査の後に原記録と結果の照合を 1 回行う。
- A0/A1 主担当: OpenAI Codex（GPT-6）

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー（OpenAI GPT-6、別 session。§1 の目的・利用者の原文 SHA-256 `D0ECC596570859700E2DA81500B54205CA354B3471F3E868EB0CFBCD6256EB7B`）。原記録への追跡、欠測と費用の記録、受け入れ条件との対応を採用。ログの転記、時間の手入力、新しい計測基盤を利用者に求めない。目的・利用者の文言は同じ。
- アーキテクチャレビュー（OpenAI GPT-6、別 session。base `b5633d9a829b15ed7bd2b06fc02905df68cc620e`、固定版 SHA-256 `654835F6725641424F3A42D33D40F16F3E4D6337231E8C53C20E0C60D28A7693`）。(1) 実行対象と compiler action の識別、(2) 終了と外部停止の照合、(3) warm 状態と patch の供給・復元、(4) 費用の境界と対照条件の指摘を採用し、§2・§4・§5 に反映した。描画条件差が解消されるまで AC4 による採用判断は保留する。既存 batch 入口の fixture 向け初回疎通は未確認。
- 統合は OpenAI Codex（GPT-6）。レビュー間の所見は共有していない。同系列の共通の盲点があり得る。外部計画レビューはこの統合版から始める。
