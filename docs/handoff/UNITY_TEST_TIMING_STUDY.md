# Unity テストの所要時間を分けて測り、診断検証の重複を評価する

## 0. メタデータ

- type: `research`（検証の層 program の R1 から独立して着手する調査スライス）
- status: 凍結 revision 2 の調査終了（`CONDITIONAL ACCEPT`、原記録との照合未完了、HANDOFF 保持で owner がマージ承認）
- branch: `codex/unity-test-timing-study`
- implementation base commit: `b5633d9a829b15ed7bd2b06fc02905df68cc620e`（#347 の分岐点と A2 の固定 base）
- 現況の確認基準: `develop` の `4924457f7c8b6cf429430d6abbddf5f022aa6326`（#346 マージ）。#346 の観測対象は実装 head `99ed1556`
- implementation head commit: 未固定
- A3 凍結記録: 2026-12-25（JST）、owner が「コメント来たので確認して、問題無ければ凍結しよ」と指示。対象は revision 2、レビュー対象 `7297fd25482e3a4479ad249845f1c5d0fa77b3b9`。第 2 巡で前巡の指摘が解消し新規阻害なしと確認した。凍結 commit に §5.1 の非阻害 2 件の明文化を含む。
- risk: `normal`（保存済み記録の調査。compile-only pilot と正式証拠の扱いは後続で評価）
- owner: root
- created: 2026-12-24
- expires: 2027-02-28 または後続スライスへの引き渡し
- harvest to: [検証の層 program](VERIFICATION_LAYERS_PROGRAM.md) の R1 の判断材料。恒久的な計測手順が採用された場合の掲載先は [Harness README](../../tools/Harness/README.md)
- Phase A 固定入力: A3 凍結 commit `8d3cc3a096eab0c3d808424e880cbb7680b03a7a` の HANDOFF。§1〜§5 の凍結条件で実行した結果を §6 に記録した。
- 引継ぎ票: この調査の次担当はなし。§2 の結果は AC1 不成立、短縮上限不明、compiler action は観測不足。R1 で続ける場合は §6 の終了条件を参照し、原記録を利用できる環境で §4 の照合を引き継ぐ。Unity の追加起動は 0 回、AC4 は未判定。実装差分のない調査記録のため implementation head は未固定。

## 1. 目的と対象外

- 目的: 既存の Unity 記録からテスト外時間を見積もり、受け入れ条件の証拠を維持したまま減らせる処理を見つける。
- 利用者: OneStarMaker の Unity 検証を設計・実行する開発者とエージェント、および検証条件を凍結する owner。
- 対象: GitHub・CI と保存済み原記録の突き合わせ、時間の内訳、#346 を対照とした compile-only の短縮余地と証拠取得の成立性の事前評価。原記録の入手と区間の判定は調査担当が行う。
- 対象外: #346 の凍結済み条件・採用済み判定の変更、Unity の追加起動、既存の工程規則・runner・watcher の変更、正式証拠への採用。timeout・watcher の待ち方・常駐 Editor は別の問い。

| 操作 | 利用者が選ぶ入力 | 固定・自動導出 |
|---|---|---|
| 保存済み run を照合する | 調査担当が対象 run の既存証拠を選ぶ。#346 の 3 case と watcher 付き限定 run を基準にする | GitHub の実装 SHA、invocation、patch、Unity 版、条件から対応付け、別 invocation の原記録を拒否 |
| 調査の範囲を凍結する | 外部計画レビュー収束後に owner が調査範囲を決める | 今回の調査は保存済み記録の確認に限定。後続への申し送りは §2 の判定表から決まる |

### 現況

| PR | 状態と観測 |
|---|---|
| [#269](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/269) | マージ済み。R1 は Unity の固定費を対象とする。V4 採用までは Unity が正式証拠。#260 は 142 起動・約 483 分。判定 C の patch 39 本・3,611 秒の内訳は起動と compile 1,376、timeout 待ち 1,260、終了 439、監視間隔など 428、テスト本体約 108 秒。 |
| [#279](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/279) | 計画のみで取り下げ、未マージ。既存記録の時間集計と watcher の poll 待ち短縮を提案。約 7.5 秒／回は推定。記録の分類・欠測の扱いを今回の計測に使う。 |
| [#251](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/251) | マージ済み。既存 runner の完了を一度待ち、XML と process の終了・停止の記録を得る。最終改訂の検証は offline 13 件、Unity 11/11 Passed。 |
| [#277](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/277) | マージ済み。新規凍結の全回帰は `-WithGraphics`、Inconclusive 0。描画なしで自然終了した既存 3 回はいずれも Inconclusive と Unity exit 2 が併記された。後続 #302 の描画あり全件は Inconclusive 0 で、描画ありのテストが回帰を 1 件検出。 |
| [#303](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/303) | マージ済み。初回全件の成立と修正範囲を条件に class の再実行を許す。#302 は全件 4,436 件・約 52 分、対象 class 6/6・約 1.3 分。[#302 の原記録の要約](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/2809c629/docs/handoff/SCENE_SYSTEM_SS2_TREE_CLOSURE.md#全回帰ゲート) |

[#346](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/346) は Phase D 完了。2026-12-24 14:59 UTC に `develop` にマージされた（`4924457f`）。判定 C は GO、独立証拠監査は PASS。通常・陽性・修正後の VFX は各 1 件 Passed、Unity と runner は自然終了。描画ありの全 EditMode は `a5cd74c2` で 1 回、6,021 件（Passed 5,957、Skipped 64、Failed 0、Inconclusive 0）、約 53 分、自然終了。判定 C の 3 起動と全回帰 1 起動の runner 合計は約 65 分 49 秒。Phase D で専用 worktree 4 件を削除し、HANDOFF の削除と [analyzer README への反映](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/4924457f7c8b6cf429430d6abbddf5f022aa6326/tools/UnityNullAnalyzer/README.md#unity-での確認) を完了した。#346 の Phase D 報告では原証拠はローカル固定され、当時の受領側が期待 hash と閲覧を確認した。この調査担当の取得可否と別 PC への配布状態は未確認。計画の正本は [凍結版 HANDOFF](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/576075187231bbbb858c67066dee198cf6978ff8/docs/handoff/UNITY_FAKE_NULL.md)。診断位置は [修正後 HANDOFF §6](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/a5cd74c26eca199e80fa99f93caaf53c58527633/docs/handoff/UNITY_FAKE_NULL.md#6-phase-b-実装結果)、実行対象は [実装 head 99ed1556 の driver](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/99ed1556903ce880735633b5b470428b5bf80f5c/tools/UnityNullAnalyzer/verify-unity.ps1)。[CI の analyzer job](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/51590624887/job/159454796659) は 25 + 17 + 1 + 21 = 64 件、失敗 0。配布 DLL は固定 SDK による再ビルドと照合し、欠損、LFS ポインター、改変を拒否する。

### #346 の起動と証拠

3 case は同じ Unity 6000.6.9f1、同じ checkout に対して描画ありの VFX テストを実行する。所要は依頼時に提示された概数。合計約 784 秒、通常版が約 86%。各区間の原値は保存済み記録との照合待ち。

| case | runner 所要 | 固有の確認 |
|---|---:|---|
| 通常版 | 約 671 秒 | `Library` がない checkout の初回 import。LFS 実体の hash、RoslynAnalyzer importer、Bee の analyzer 入力と通常参照、既存警告の分類、ロード・分析エラー、通常版の VFX 挙動。 |
| 陽性 | 約 61 秒 | OSM Runtime と SampleGame Common の実コンパイルで、固定した 4 ID が各 1 件ずつ、計 8 件。物理 path・行・列・ID・severity を照合し、陰性行は 0。patch 下でも test が発見・ロードされ、VFX が通ることを確認。 |
| 修正後 | 約 52 秒 | 両 assembly の修正した箇所に診断 0 件。別行に残した `OSMFN001` が各 1 件、計 2 件で再コンパイルと稼働を確認。patch 下でも test が発見・ロードされ、VFX が通ることを確認。 |

全 3 case が同じ `OneStarMaker.Tests.Rendering.Vfx.VfxSystemAdoptTests.Adopt_RegistersOnly_ThenStartsAtFirstReflectionPoint` を対象にする。陽性と修正後は専用の未呼出クラスを 2 ファイルに加える。VFX を通常版の 1 回に集約すると、patch 下の Editor/test assembly の発見・ロードと VFX まで成功した観測が失われる。将来の適用は、fixture が描画、寿命、テスト入力、共有状態に届かず、patch 下の VFX 実行を要求しない受け入れ条件に限る。実行時入力や compile define、asmdef、共有状態に届く patch は従来のテスト付き経路で評価する。#346 の正式な受け入れ条件は 3 case の VFX 成功を含む。

## 2. 意思決定と受け入れ境界

問いは「既存記録で時間の内訳を説明でき、通常版 VFX 1 回と陽性・修正後の実 Unity コンパイルを試す価値と、同じ診断・復元を確かめる観測経路があるか」。今回の結論は保存済み記録の範囲で出す。通常版の VFX は元の判定 C の証拠を参照する。

### 不変条件

- **出所と完了が確かめられること。** #346 の実行処理には、同じ `Library` に古い Bee 応答ファイルが残る経路と、基盤の終了コードだけが 0 になる経路がある。head、fixture の bytes、DLL の hash、invocation、同じ起動でのコンパイル完了、専用出力の完了記録、自然終了を突き合わせる。Scenario の `forced=false` と exit 0 に加え、実行担当が保持する停止記録を確認する。外部停止の可能性が残る run は不成立。
- **受け入れ条件の保証と復元。** analyzer としての実稼働、通常参照への混入防止、陽性 8 件、修正後の稼働確認 2 件、修正箇所と陰性行の診断 0 を維持する。patch の適用と復元、HEAD と clean の照合を既存 Scenario に委ねる。終了不明や lock 保持の checkout は隔離し、採用不可とする。
- **影響範囲。** #346 は凍結済みの 3 case で正式判定を完了した。この調査結果の用途は後続 A1 の入力。今回の Unity 追加起動の上限は 0 回。

### 今回の判定条件

- **AC1 保存済み記録。** #346 の各 case の run ID／attempt、実装 head、patch、invocation と原証拠を照合する。計測表には合計、確かめられた区間、時刻の根拠、未分類を残す。取り違え、欠測の 0 秒扱い、二重計上を拒否する。既存 watcher 付き限定 run は終了観測の読み方だけの参考とする。
- **pilot の事前評価。** 既存記録で短縮上限と compiler action の照合可能性を確認する。候補の AC2（当該コンパイルと診断）、AC3（終了・復元）、AC4（同条件の費用）は後続 pilot の条件。今回の AC4 は未判定。

以下は独立した 3 項目。該当する答えを各項目で 1 つずつ返す。AC1 が不成立でも、照合できた原記録だけで答えられる項目は答え、前提を欠く項目を未判定とする。

| 項目 | 答えと引き渡し |
|---|---|
| AC1 記録の照合 | **成立**。3 case の同一性を確認でき、区間と未分類の根拠を示せる。**不成立**。取得不可、必須 file 欠落、または invocation 不一致。読めた範囲と不足理由を記録する。 |
| §4 手順 4(a) 短縮上限 | **目安未満**。上限の比較で短縮余地が乏しいと示せたため、pilot を見送る。**候補あり**。上限が特定でき、目安未満と確定しない。実際の短縮は未判定。**上限不明**。不足する入力または時刻境界を記録する。 |
| §4 手順 4(b) compiler action の照合 | **照合可能**。既存ログで両 assembly の action・応答ファイル・診断を今回の起動に結べる。**観測不足**。結べない箇所と今後必要な記録を明示する。 |

現行の描画条件差と通常版相当の warm 対照が未確保であることは、結果にかかわらず付記する。後続へは各項目の結果と根拠を渡し、この revision の経路評価は `CONDITIONAL ACCEPT`、追加起動 0 回、AC4 未判定と記録する。

今回の調査は原記録と結果の照合を 1 回で閉じる。compile-only 経路の `GO`／`NO-GO` は、後続 pilot の実観測がある場合に限る。

**分割判断**。保存済み記録の調査を今回のスライスとし、追加起動と正式証拠への採用は後続へ送る。#346 の描画あり対照に対して候補の batch は `-nographics` 固定で、元の専用 worktree は削除済み。独立して解決すべき比較条件がある。恒久実装、#279 の watcher 改善、timeout、常駐 Editor もそれぞれ別の問いとして検証の層 program の R1 の後続に残す。

A3 後の例外承認と決定記録は現時点でなし。owner の判断は外部計画レビュー後の調査範囲の凍結と、後続で正式証拠に採用する場合の受け入れ境界に限る。

## 3. 責務マップ

| 配置 | 責務・所有・入力 | 増分 |
|---|---|---|
| この HANDOFF | 計測・調査条件と結果の読み方。調査スライスが所有し、期限または後続への引き渡しで整理 | 新規 1 文書 |
| `tools/Harness/Scenario.psm1` と既存 watcher | Scenario が checkout・lease・patch・復元と process の寿命を所有。watcher は runner 経路の XML 完成・終了・停止を観測 | 0 |
| 保存済み証拠の読み取りと区間表 | 原記録を調査担当が読み、区間と根拠を記録。計測結果の観測・判定は原証拠と分けて保持する | tracked 実装 0 |

## 4. 実施計画

1. **追加起動 0 で原記録を照合する。** [#346 の Phase D 引継ぎ](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/346) が案内する task `unity-fake-null` の、判定 C の既存ローカル取得案内を使う。対象は同じ run の通常・陽性・修正後 3 case。案内・本体を使える環境で、[証拠受け渡し規則](../../.agents/skills/osm-workflow/references/review-evidence.md#保存先とリモートへの配布) に従い、既存案内の reference と独立した期待 package hash、実装 SHA、必須 file を照合する。取得先の実値は既存の案内を正本とする。別 PC で案内・権限・終了済み task の利用条件・必須 file が揃わなければ §2 の取得不可の行を適用する。開発者の手転記や新規起動による補完は不要。既存 watcher 付き限定 run 1 本が読めれば終了観測の参考に使う。
2. **区間と合計を記録する。** `unity.log` の境界から初回 import、初回 compile と warm 再コンパイル、`results.xml` の root の時刻・duration からテスト本体、XML の run 終了から Unity 終了確認までの時間を観測する。leaf の duration は補助。domain reload、XML 書込、起動準備などの独立した境界が読める場合は併記する。重なる時間は内包として扱い、欠落・時刻矛盾は未分類とする。`step.durationMs` と提示値 671／61／52 秒は照合して出所を記録する。この欄は順番待ちを含み、case 後段の Bee 採取と復元は範囲外。`run-slot.json` の待ちと `driver.jsonl` の `case-start`〜`case-end` を別欄にし、計測範囲が異なる秒数を直接引き算しない。
3. **終了時刻を読み分ける。** `step.process.endedAt` は runner の終了確認時刻として整数の `process.exitCode` と併読し、例外によるタイムスタンプを終了確認に使わない。`watch-summary.xmlCompletedAt` は閉じタグを初めて確認した poll の開始時刻。書込完了の厳密な上限や差分の根拠から外す。`watch-summary.endedAt` と `step.process.endedAt` の差は、独立した時刻根拠がない限り「Unity 終了確認から監視集計まで」。runner 後処理、launcher 終了、poll、集計が含まれ、#279 の短縮秒数は未分類とする。
4. **追加起動前の二つの問いを記録で閉じる。** (a) 後半 2 case の XML root duration と、境界が読めるテスト固有の前後処理から、削れる時間の上限を出す。残差が削減範囲か不明なら上限側に含めるか、上限を特定できないと記録する。共通の再コンパイル、終了、採取・復元と PC の順番待ちは削減額から外す。同じ費用境界・順番待ちを除いた warm 対照の 10% を目安にする（提示 runner 値からの参考は約 11.3 秒）。原記録の時計・duration の確認できる分解能と、照合した境界の取り得る最早・最遅から上下界を作る。丸め方向が不明なら確認できた分解能 1 単位を両側に見込み、同一時計に結べないなどで有限の上下界を置けなければ上限不明。短縮上限の上側が対照時間の下側の 10% を下回る場合に限り「目安未満」。61 秒と 52 秒は入力が異なる case の観測なので、repeat のばらつきの推定には使わない。候補側の指紋作成・照合の費用も後続の比較に含める。(b) 既存の陽性・修正後 `unity.log` で、対象 assembly の今回の compiler action と診断を結べるか確認する。元 driver が後から名前で採取した Bee 応答ファイルの存在だけでは結び付けにならない。Bee 側の action 記録が必要なら、次回コンパイル前に固定すべき観測と原記録名を記す。結べない場合は基盤整備の問いを残して終了する。

### 後続に渡す最小 pilot 案

現行候補の `Invoke-ScenarioBatch` は `-nographics -quit` で、#346 の `-WithGraphics` と描画条件が異なる。元の専用 worktree は Phase D で削除済み。この revision の追加起動は **0 回**。次の手順は後続で改めて凍結する設計入力とする。

- **費用と開始条件。** 描画、Unity 版、PC、platform、設定、費用境界、warm 遷移を対応させる。陽性直前は通常版相当、修正後直前は陽性。同じ HEAD と clean でも ignore 対象の `Library` には直前のコンパイルが残る。出所と最終利用 case を確認できる専用 checkout に限定し、条件合わせだけの追加起動や `Library` の複製は予算外。費用比較の前提が揃わず、AC2・3 の疎通だけを別に承認する場合は、成功時も `CONDITIONAL ACCEPT`。描画条件が異なる所要差は経路全体の参考値として扱う。
- **最小の取得と AC2。** 後続 pilot は通常版 VFX の採取済み結果を参照し、実装 head `99ed1556903ce880735633b5b470428b5bf80f5c` の陽性・修正後を各 1 回まで。対象 SHA は Scenario の `-Commit` に渡す。候補の [PlayerInputFingerprintProbe.Write](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/99ed1556903ce880735633b5b470428b5bf80f5c/unity/Assets/SampleGame/DependOnAll/Editor/Verification/PlayerInputFingerprintProbe.cs) が `-osmFingerprintOut` に書く試行専用出力は Editor メソッド到達を示す。今回のコンパイルは `batch-1.log` と Bee の action 記録で、両 assembly の実行・成功、当該応答ファイル、fixture／配布 DLL の bytes、診断を結ぶ。analyzer としての稼働、通常参照への混入 0、陽性 8 件・陰性 0、修正箇所 0・稼働確認 2 件を照合する。試行記録に driver・照合 script・固定した期待値の SHA-256 と読み込んだ Harness の commit を残す。case 全体、batch、観測・復元の計時境界を既存記録に合わせる。
- **AC3 と停止。** patch は対象 checkout の相対 path から読み、Scenario が適用と復元を所有する。各 case の `Invoke-ScenarioBatch` に `-TimeoutMs 300000` を渡す。最初の `Status=unconfirmed` を保存して `throw` し、その時点で試行を不成立とし後続を止める。期限後に終了確認できた場合の復元可否と隔離は Scenario に委ねる。保持 handle、実終了コード、同一試行の終了ログと停止記録を照合し、外部停止・経緯不明の停止は合格から外す。`-KillOnTimeout` を付けず、`-After` で陽性の診断・自然終了・復元が揃った時だけ修正後へ進む。batch は共通実行枠を取らず `-testResults` もないため、別 checkout の Unity 実行と重ならない枠を確保する。隔離後も生存している場合は対象 checkout、PID、開始時刻を実行担当に即時引き継ぐ。通常 runner の順番待ちが続く場合も同じ run の所有を確認し、調査のための再起動はしない。
- **後続での判定。** 自然終了を確認した run が診断・通常参照・復元などの期待に反すれば `NO-GO`。時刻切れ、既知 stall、終了・観測の不成立は試行としては不合格で、経路の結論は `CONDITIONAL ACCEPT`（未観測）とする。同条件で保証と復元が成立し、追加の指紋作成・採取・照合まで含めて後半 2 case の短縮時間の下側が warm 対照時間の上側の 10% 以上なら `GO`（次の設計へ提示）。費用が未判定または未達の場合は `CONDITIONAL ACCEPT`。

| 候補 | 採否の方向 |
|---|---|
| 保存済み記録で比較する | 今回の調査。追加起動 0。 |
| VFX 1 回 + compile-only 2 回 | 条件が揃った後続の最小 pilot 案。通常版 1 回分を含めて 3 起動の構成。 |
| Editor 常駐・patch 切り替え | 後続候補。起動費を削れる可能性と引き換えに、reload をまたぐ診断の識別と Editor 生存時の復元を立証する必要がある。 |
| #279 の待機短縮 | 後続候補。Unity の終了と watcher の終了検知それぞれの費用を測った後に扱う。 |

## 5. テストとレビュー計画

- **判定の入力**。今回の AC1 は同一 invocation の原記録と区間表。費用と観測経路の事前評価を §4 手順 4 に従って記録する。対象 VFX の完全名は §1。期待診断は #346 の固定版から導出する。
- **照合の方式**。保存済み原記録をオフラインで独立照合する。試作実装と誤実装 patch は今回の範囲外。陽性・修正後は #346 の固定入力を比較に利用する。後続で照合を試作する場合は、欠測、別 invocation、古い Bee 入力、診断の不足／余分、復元不一致を不成立と読むことを offline で先に確認する。
- **検証経路**。compile-only の経路は未確認。今回の最初の確認は保存済みログに照合条件を当てて行う。後続で候補を試す場合の起動上限・停止・証拠は §4 の pilot 案。既知の native stall には Harness の停止規則を適用する。
- **ローカル証拠名**。`driver.jsonl`、`before.*`、`restore-before.*`、`after.*`、`runner-1.out.txt`、`step.json`、`results.xml`、`unity.log`、`run-slot.json`、`analyzer.sha256.txt`、`OneStarMaker.Runtime.rsp`、`SampleGame.Common.rsp`、`launcher.json`、`watch-summary.json`、該当時の `stall-note.json`。後続 pilot では `batch-1.log`、当該 Bee compiler action の原記録（必要な file 名は既存記録の照合で特定）、attempt 専用の指紋出力・終了記録、driver・照合 script・期待値の hash と Harness commit を加える。生の証拠は既存の保管・取得案内で受け渡す。
- **全回帰ゲート**。今回は research のため適用除外。実装スライスでは製品・framework、analyzer DLL／importer、asmdef、Packages、ProjectSettings、asset・Scene、共有 fixture、runner とその入力に届く変更を最終 head の全 EditMode に進める。現行の [flow.md](../../.agents/skills/osm-workflow/references/flow.md) に従い、監査等の完了後に空 filter・`-WithGraphics` で 1 回。初回は全件、失敗後の限定再実行は #303 の全条件が成立した場合に使う。計測ツール化で runner 入力に届かない場合の適用除外・代替証拠は当該スライスの A3 で扱う。
- **機械検査**。`pwsh tools/docs-audit.ps1`。計画 PR は文書の検査のみ。調査の後に原記録と結果の照合を 1 回行う。
- A0/A1 主担当: OpenAI Codex（GPT-6）

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー（OpenAI GPT-6、別 session。§1 の目的・利用者の原文 SHA-256 `D0ECC596570859700E2DA81500B54205CA354B3471F3E868EB0CFBCD6256EB7B`）。原記録への追跡、欠測と費用の記録、受け入れ条件との対応を採用。ログの転記、時間の手入力、新しい計測基盤を利用者に求めない。目的・利用者の文言は同じ。
- アーキテクチャレビュー（OpenAI GPT-6、別 session。base `b5633d9a829b15ed7bd2b06fc02905df68cc620e`、固定版 SHA-256 `654835F6725641424F3A42D33D40F16F3E4D6337231E8C53C20E0C60D28A7693`）。(1) 実行対象と compiler action の識別、(2) 終了と外部停止の照合、(3) warm 状態と patch の供給・復元、(4) 費用の境界と対照条件の指摘を採用し、§2・§4・§5 に反映した。描画条件差が解消されるまで AC4 による採用判断は保留する。既存 batch 入口の fixture 向け初回疎通は未確認。
- 統合は OpenAI Codex（GPT-6）。レビュー間の所見は共有していない。同系列の共通の盲点があり得る。revision 1 を外部計画レビューへ提出した。
- 外部計画レビュー第 1 巡（対象 `01e45732d32abbaf2bd8dd7ad2370c3f6609d267`）の [所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/347#issuecomment-8036776901)、[補足](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/347#pullrequestreview-6497808499)、[別担当の所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/347#issuecomment-8048663978) を採用。#346 の完了・証拠取得の範囲を更新し、比較不能な今回の pilot は起動 0 回、AC4 未判定とした。§2 と §4 に結果別の判定、先行する offline 照合、計時境界、warm 遷移、5 分超過と復元、試作同一性を反映した。目的・利用者は同一。今スライスの変更は既存記録の調査への範囲縮小であり、A2 の再レビューは省く。後続が起動や正式証拠の要件を採用する場合は、後続 A2 で観測経路と停止条件を審査する。
- [外部計画レビュー第 2 巡](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/347#issuecomment-8048850343)（対象 `7297fd25482e3a4479ad249845f1c5d0fa77b3b9`）。前巡の指摘は解消、新規阻害なし。非阻害 2 件を採用し、§2 で AC1 と手順 4(a)(b) を独立した答えにし、§4 で時刻境界の上下界と見送り条件を調査前に固定した。目的・利用者、既存証拠への限定、追加起動 0 回、AC4 未判定は当該レビューの範囲どおり。A2 の再レビューは、計時の読みと報告形式だけの明文化のため省く。

## 6. Phase B 相当の調査結果

担当は OpenAI Codex（GPT-6）。Unity の追加起動 0 回。経路評価は **CONDITIONAL ACCEPT**、AC4 は未判定。#346 の対照は描画あり、compile-only の候補は `-nographics`。通常版相当の warm 対照は未確保。pilot と全回帰は未実施。

### 開始条件と取得範囲

- 専用 clean worktree のブランチは `codex/unity-test-timing-study`。依頼 SHA、HEAD、リモートのブランチと PR head、Draft PR #347 の状態ブロックにある引き継ぎ SHA と Phase A の凍結 SHA が一致した。PR は open、base は `develop`。implementation base `b5633d9a829b15ed7bd2b06fc02905df68cc620e` と head の未固定、§0 の owner による A3 凍結記録、revision 2、次担当も照合した。A3 commit の親は第 2 巡のレビュー対象 `7297fd25482e3a4479ad249845f1c5d0fa77b3b9`。
- #346 の Phase D は判定 C の原証拠をローカル固定し、当時の受領側が期待 hash と閲覧を確認したと記録している。実装 head `99ed1556903ce880735633b5b470428b5bf80f5c` のソースと [固定 driver](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/99ed1556903ce880735633b5b470428b5bf80f5c/tools/UnityNullAnalyzer/verify-unity.ps1) で、同じ checkout を使う `normal`、`positive`、`fixed`、後半の patch 指定、描画ありの VFX filter を確認した。各 1 件 Passed、陽性 8 件・修正後 2 件、自然終了は [#346 の報告](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/346) に基づく。
- この環境の既存ローカル引継ぎから該当の取得案内を確認できず、所定の `pwsh tools/workflow-task.ps1 status -Task unity-fake-null` は `store-not-migrated`（exit 1）。store root の移行済みの印と Workflow・Artifacts の領域が見えなかった。#346 が記録した completed（version 2）は当時の状態。現在の状態照会、終了済み task の再開、案内を用いた fetch は成立していない。独立した期待 package hash、package / manifest / 各 file の hash、実行時の DLL・patch の bytes、run ID・attempt・invocation の照合は未実施。

### 1. AC1 の照合と時間内訳

**不成立（原記録取得不可）。** 下表の合計は §1 の提示概数。各 case の `step.durationMs` との照合が残る。同じ run の `driver.jsonl` と `before.*` / `restore-before.*` / `after.*`、`runner-1.out.txt` の step マーカー、対応する `step.json`・`results.xml`・`unity.log`・`run-slot.json`、外部停止の有無を確認する実行記録が未取得。

| case | runner 合計（提示値） | 初回 import / 初回 compile | warm 再コンパイル | テスト本体 | 終了待ち | 順番待ち | runner 後処理 | 未分類 |
|---|---:|---|---|---|---|---|---|---|
| 通常 | 約 671 秒 | 境界未取得 | 未観測 | 未分類 | 未分類 | 未分類 | 未分類 | 計時区間全体 |
| 陽性 | 約 61 秒 | 未観測 | 境界未取得 | 未分類 | 未分類 | 未分類 | 未分類 | 計時区間全体 |
| 修正後 | 約 52 秒 | 未観測 | 境界未取得 | 未分類 | 未分類 | 未分類 | 未分類 | 計時区間全体 |

- 初回 import と各 compile は `unity.log` の開始・終了、テスト本体は XML の root 時刻と duration で確認する。終了待ちは XML の run 終了から `step.process.endedAt` までを、整数の `step.process.exitCode` と停止記録を確認してから計上する。XML 書込や domain reload の境界が独立して読める場合は内包関係も記録する。
- 順番待ちは同一 invocation の `run-slot.json` の `waitedSeconds`。runner 後処理は独立した境界が必要。runner 合計は順番待ちを含み、`driver.jsonl` の case 全体には Bee 採取と復元も含まれる。差分を後処理に帰属させる根拠は得られなかった。参考用の watcher 付き限定 run は未照合。監視集計までの差が読める場合も、§4 手順 3 に従って扱う。

### 2. 陽性・修正後の短縮上限

**上限不明。** 両 case の XML root duration、テスト固有の前後処理、共通処理と未分類残差の境界、順番待ちを外した warm 対照の時刻が未取得。時計の対応と分解能も確認できず、短縮上限の上側と warm 対照の下側を有限の値で比較できない。約 11.3 秒は提示 runner 概数からの参考値。

原記録を得たら、丸め方向が不明な境界を分解能 1 単位ずつ両側に広げ、重複しない区間を計上する。削減対象が不明な残差は上限側に含め、共通の再コンパイル・終了・採取・復元・順番待ちは削減額から外す。短縮上限の上側が同じ費用境界の warm 対照の下側の 10% を下回る場合だけ「目安未満」とする。

### 3. compiler action・応答ファイル・診断

**観測不足。** 対象は陽性・修正後の `OneStarMaker.Runtime` と `SampleGame.Common`。固定 driver はテストの runner が戻った後、`Library/Bee/artifacts` 以下から assembly 名で一致する `.rsp` を再帰的に採取する。そこから確認できるのは採取方法まで。今回の action がその bytes を入力にしたか、当該 action がログの診断を出したかは、原記録を読めず照合できなかった。

必要なのは、各 invocation の `unity.log` にある対象 assembly のコンパイルと診断、および同じ実行を示す Bee の compiler action 記録。照合には action の識別子と実行・完了結果、対象 assembly、実際に参照された応答ファイルの path と bytes / hash、当該 action の診断出力（物理 path・行・列・ID・severity）、同じ起動を特定する process または invocation の対応が要る。既存 bundle での Bee action 原記録のファイル名と有無は未確認。

### 原記録との照合へ

取得を再開できる場合は §4 の既存取得案内と終了済み task の利用条件を確認する。取得後は独立した期待 package hash と manifest を検証し、同じ run 内の 3 case を attempt・invocation・実装 SHA・patch・DLL・終了記録で結んでから、上の 3 項目を個別に照合する。案内および原証拠の受領確認は未完了。製品・Harness・工程文書の変更は 0 件。

### 原記録との照合結果（別 session、2026-12-25 JST）

OpenAI Codex（GPT-6）が §0〜§5 を実行条件、上記 §6 を照合対象として確認した。**原記録との照合は未完了。** Unity の追加起動は 0 回。経路評価は `CONDITIONAL ACCEPT`、AC4 は未判定。#346 の対照は描画あり、候補は `-nographics`、通常版相当の warm 対照は未確保。

- 開始時の専用 worktree は clean。ブランチ `codex/unity-test-timing-study` の HEAD、ローカルの origin 追跡 ref、#347 の head と状態ブロックの引き継ぎ SHA は、依頼の `0675370fb4dd27fb6d55450427cbf662acc27c87` に一致した。#347 は open の Draft、base は `develop`。状態ブロックと §0 で implementation base `b5633d9a829b15ed7bd2b06fc02905df68cc620e`、head 未固定、次担当を確認した。A3 凍結版 `8d3cc3a096eab0c3d808424e880cbb7680b03a7a` は引き継ぎ commit の親で、owner による revision 2 の凍結記録と第 2 巡レビュー対象の親 `7297fd25482e3a4479ad249845f1c5d0fa77b3b9` が一致した。[Draft PR #347](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/347)
- [#346 の Phase D 報告](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/346#phase-d) から、判定 C bundle のローカル固定、当時の受領側による期待 hash と閲覧の確認、task の当時の `completed`（version 2、配送待ち 0）を確認した。この worktree と主 checkout の手元の運用メモ領域では取得案内を確認できなかった。サンドボックス外で実行した `pwsh tools/workflow-task.ps1 status -Task unity-fake-null` も、移行済みの印を確認する段階で `store-not-migrated`（exit 1）。その process から印・`Workflow`・`Artifacts` は見えず、現時点の task 状態、payload の残存、別環境への配布可否は未確認。
- 終了済み task の利用には、現在の `status` で取得した version と信頼済み再開 Decision による `resume` の完了が必要。その後、判定 C 用の取得案内の reference と独立した期待 package hash を指定して fetch し、package、manifest の task・base・head、各 entry の hash と必須 file を確認する。取得後の利用には有限期限の `use` が必要。今回は状態照会と案内確認の段階で止まり、resume・fetch・package 検証は未実施。[Workflow task の終了・再開](../../tools/Workflow/README.md) [Evidence の終了・再開・利用中と清掃](../../tools/Artifacts/README.md#終了再開利用中と清掃)

| 項目 | 判定と §6 との一致 | 訂正・補足 | 原記録で未確認のもの |
|---|---|---|---|
| AC1 / 3 case の計時 | **不成立（原記録取得不可）**。通常 約 671 秒、陽性 約 61 秒、修正後 約 52 秒は §1 の提示概数。実測の合計と内訳を照合できず、3 case とも計時区間全体を未分類とする。 | `step.durationMs` は runner の出力先作成前から、順番待ち・Unity 実行・終了後の XML/ログ読取と判定を経て、step 保存前まで。Bee 採取と patch 復元は driver 側の範囲。固定 driver の DLL hash 採取は通常 case の起動前だけ。後半の DLL 同一性には、その実行に対応する証拠が別途要る。 | manifest と `driver.jsonl` の run ID・attempt、`before.*` / `restore-before.*` / `after.*` の実装 SHA・patch 適用と復元、`runner-1.out.txt` の step マーカーと `step.json`・`run-slot.json` の invocation、DLL の実行時記録、runner と Unity の終了・外部停止の記録。 |
| 後半 2 case の短縮上限 | **上限不明**。§4 手順 4(a) の 10% 比較に使える上下界が得られない。約 11.3 秒は提示概数からの参考値。 | 訂正なし。順番待ち、共通の再コンパイル・終了・採取・復元は削減額から外し、削減対象か不明な残差は上限側に含める。 | 陽性・修正後の XML root duration、テスト固有の前後処理、共通区間と残差の境界、同じ費用境界で待ちを外した warm 対照。時計の対応と分解能が不明で、丸め方向不明の境界を両側 1 単位拡張する計算も適用できない。 |
| 両 assembly の action・応答ファイル・診断 | **観測不足**。`OneStarMaker.Runtime` と `SampleGame.Common` は陽性・修正後とも結び付け未確認。#346 の報告は陽性 8 件、修正後 2 件、陰性 0 と両 assembly の analyzer 入力を記録している。 | 固定 driver が保存するのは runner 復帰後にファイル名で選んだ `.rsp`。その採取処理に Bee の action 記録の保存はない。bundle 全体での別途収録の有無は未確認。 | 同一 invocation の `unity.log` と Bee の compiler action 原記録。両 assembly それぞれの action ID、実行・完了と結果、実際に参照した `.rsp` の path と bytes / hash、診断の物理 path・行・列・ID・severity、起動時刻と process または invocation の対応が必要。Bee 側の原記録名は未特定。 |

固定 driver と patch を実装 head `99ed1556903ce880735633b5b470428b5bf80f5c` で読み、同じ checkout を使う通常（patch なし）、陽性（`positive.patch`）、修正後（`fixed.patch`）の順序、両 patch の対象が各 assembly の `AssemblyInfo.cs` であること、描画ありの VFX filter を確認した。配布 DLL の Git blob は LFS ポインター。各 1 件 Passed と両 process の自然終了は #346 の報告に基づく。実行時の patch・DLL を固定入力と突き合わせる確認は残る。[固定 driver](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/blob/99ed1556903ce880735633b5b470428b5bf80f5c/tools/UnityNullAnalyzer/verify-unity.ps1) [#346 の検証報告](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/346#検証)

3 case とも、初回 import・初回 compile・warm 再コンパイルは `unity.log` の境界、テスト本体は `results.xml` の root 時刻と duration、終了待ちは XML の run 終了から整数の `step.process.exitCode` を伴う `step.process.endedAt` までが必要。順番待ちは同一 invocation の `run-slot.json` の `waitedSeconds`、runner 後処理は独立した時刻境界が必要。これらの原時刻は取得できなかった。watcher 付き限定 run も未取得。原記録を利用できる環境の担当が、既存案内の検証済み copy でこの照合を再開する。

#### 同じ PC の保存済み参考証拠

同じ Windows ユーザーで、実ストアの候補と旧 root、既知の作業領域、前回作業の関連記録を再確認した。現 root に移行済みの印、`Workflow`、`Artifacts` が存在せず、対象 SHA・VFX テスト名・task 名に合う原ログも確認できなかった。前回作業の時間帯以降の候補 ZIP 16 件に、対象 analyzer の hash 記録、両 assembly の応答ファイル、Scenario driver 記録はなかった。#346 の案内、package、manifest の取得可否と §6 の 3 判定は上記のとおり。

§4 手順 3 の参考には、同じ PC に残っていた [#344](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/344) の判定 C baseline（2026-12-24、Unity 6000.6.9f1、描画ありの限定 EditMode、67 件 Passed、Failed 0）を確認した。runner の stdout マーカー、step の invocation directory、watcher の run directory、launcher と watcher の runner PID が一致。step の XML・ログ合成 hash と実ファイル、watcher の slot 要約と `run-slot.json` が一致。Unity・runner・launcher・watcher は exit 0、`forcedStop=false`、slot の開放理由は `unity-exited`。

| 区間 | 観測値と時刻の根拠 |
|---|---|
| runner 合計・順番待ち | `step.durationMs` 79.737 秒、うち `run-slot.json.waitedSeconds` 0.189 秒 |
| テスト本体・終了待ち | XML root duration 2.357 秒。XML root 終了 13:50:17 UTC から `step.process.endedAt` 13:50:29.5746 UTC まで表示値の差で約 12.6 秒。XML 終了時刻の表示分解能は 1 秒。 |
| Unity 終了確認から監視集計まで | 13:50:29.5746 UTC から `watch-summary.endedAt` 13:50:38.5344 UTC まで約 9.0 秒。監視集計までの差に含まれる個別処理の時間は未分類。 |

`watch-summary.xmlCompletedAt` は 13:50:23.4720 UTC。閉じタグを確認した poll の時刻として読み、XML の書込完了時刻や runner 後処理の計時には使わない。対象 head・テスト・patch が #346 の 3 case と異なるため、この観測の用途は終了観測の読み方の確認に限る。

#### 調査の終了条件

§2 の取得不可分岐で 3 項目の答えが出た。R1 に渡す判断材料は、compile-only の短縮上限を算出できず、両 assembly の compiler action と診断の対応を確かめる記録も不足していること。後続で評価する場合は、描画条件を合わせた warm 対照と同一 invocation の action 記録が必要。#344 の実測は終了観測の参考に限る。

owner は 2026-12-25 JST に、原記録の受領、Evidence の保存・引渡しが未確認の状態で HANDOFF を保持し、調査結果を `develop` にマージする例外を承認した。#346 と今回の task の状態照会は `store-not-migrated` で止まる。Workflow 上の終了記録と Phase D の Evidence 保存・引渡しは未完了として記録する。調査結果と再開条件はこの HANDOFF に保持する。
