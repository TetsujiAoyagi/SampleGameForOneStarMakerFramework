# Unity テスト観測の Explicit 親と Inconclusive の整合

## 0. メタデータ

- type: slice。status: Phase B 中断、Phase A に差し戻し。
- branch: `codex/observation-explicit-results`。implementation base: `163181e0dae0e64b5522ed23fff5d68e21098c6c`。implementation head: `49ac207f60e0858decb5169fac1d5f08617102ec`（未完成 WIP、run 入力とは未照合）。
- risk: high（共通の観測ゲートの完全性を変更するため）。owner: 依頼者。created: 2026-12-06。expires: 完了または revision 置換。
- harvest to: `tools/Harness/README.md` の Unity 内観測契約と、必要な Editor テスト内の説明。
- A3 凍結: owner が 2026-12-06 に「凍結してよいです、進めて」と承認。対象は PR #247 の `6e31dfdc9d6ecea89906cd706d61913082940e83` に示した revision 1 の計画。Phase A snapshot は同一 PC の `handoff-guides/unity-observation-explicit-results/phase-a-revision1.md` を参照。B result / 判定 evidence / C′ blind は未生成。
- 引継ぎ票: 次は Phase A。引継ぎ commit は本 HANDOFF commit、implementation head は上記 WIP。`handoff-guides/unity-observation-explicit-results/phase-b-exploration.md` の取得案内から別 fetch し raw を確認する。初回 run の fixture では §5 の結果 tree 非出現が成立しなかったため、B は推測で fixture を変えず中断した。run 中に source を変更したため compiled input と WIP commit は一致を証明できず、固定 source の再実行結果を推測しない。XML と terminal の label 差も実測された。検証経路と設計境界を A で扱う。正式 T1、発見 C、判定 C、独立レビュー、merge は未実施。

## 1. 目的と対象外

- 目的: Unity のテスト観測で、実際に揃っている callback・結果と欠落・矛盾を区別し、Explicit 親の非実行 leaf と Inconclusive leaf を含む run の記録を正しく検査できるようにする。
- 利用者: Unity テストと生の観測証拠を使って検証する開発者・判定担当。
- 対象外: テスト結果の合否基準の緩和、Inconclusive の Passed 化、runner の非ゼロ exit を成功に変えること、VFX の graphics 検証、任意の欠落 callback の補完、過去の observation や XML の書換え、Streaming 政策の実装・測定値変更。
- 現況: S-9-2 の Unity 6000.6.9f1 / `-nographics` 全 EditMode で XML root Passed、3,421 result leaf、うち 25 Inconclusive / 47 Explicit Skipped / 0 Failed。観測 selected 3,427、results 3,421。差の 6 ID は parameterized Explicit 親の leaf で、各 ID は started と `Skipped / Explicit(Parent)` finished を持つが結果 tree に存在しない。XML leaf と観測 results の ID・名前・結果・label は 3,421 件全件一致した。`TestObservationState` は選択と結果の配列同一・Passed root と Inconclusive の併存禁止を要求し、この run を invalid にした。Unity の callback 実装内部の原因は未確定。この事実は test の合格、過去 evidence の complete 化、または他の欠落の許容を意味しない。
- 利用者入力: 既存どおり開発者が filter・graphics 条件・`-ObserveUnity` を起動時に選ぶ。観測状態の導出は callback と root result・XML から自動化し、新しい設定や人の入力を増やさない。

## 2. 意思決定と受け入れ境界

- 問い: 上記二つの Unity から観測された表現を、完全性を偽装せずに両方の検査器で扱えるか。
- 不変条件: (I1) selected 外の結果・イベント、重複 ID / attempt、逆順・実行 leaf または S1 除外 leaf に必要な callback の欠落・片側欠測、異なる結果・label、XML と terminal の leaf result の食違いを complete にしない。results に載った既存 Skipped は結果 tree / XML に Skipped と現れ、callback が 0/0 または正常な 1/1 の場合を従来どおり許し、片側だけ・重複・逆順は拒否する。0/0 の場合に Unity 自体の誤報や2 callback が同時に落ちて結果だけ Skipped になった事象を検出する根拠はなく、既存契約の限界として保持する。(I2) `Passed` root と Failed leaf のような実際の矛盾、未代表の root failure、不明 result は従来どおり拒否する。(I3) Inconclusive / Skipped は元の値と label を保持し、runner の XML 判定・exit と owner の受容境界を変えない。(I4) 旧 raw を書き換えず、`schemaVersion=1` の閉じた record の field を増やさない。
- 成立条件: (S1) selected に存在し results に存在しない leaf を許すのは、当該 ID に重複のない started / finished の対があり finished が正確に `Skipped` と `Explicit(Parent)` の時だけ。この判定は exact case-sensitive の event 値に基づき、保存された runState は親の属性とは推測しない（今回6件は Runnable）。callback のラベルは Unity から得た非実行の証拠であって、Unity 自体の誤報を独立に反証するものではない。例外を判定する前に、除外候補も含む全 selected の ID 一意・name / fullname / uniqueName / assemblyName / runState の従来検査と、全 event の型・identity・単調順序・started の空 result/label を検証する。started→finished の順序と重複なしを先に検証し、対象を除いた残りの selected と results の順序・ID・名前を照合する。XML は results の順序・ID・名前・結果・label と照合し、欠落 leaf を XML に捏造しない。(S2) root `Passed` と `Inconclusive` leaf は Unity の観測済み表現として観測完全性の矛盾とはしないが、root `Passed` / Failed leaf は拒否する。runner は観測 complete でも Inconclusive や Unity exit 2 を従来どおり失敗として残す。(S3) Editor 側と PowerShell 側が同じ leaf / event 条件を適用し、既存 callback、reload、seal、hash と assembly 検査を維持する。Editor は callback root と terminal leaf の関係を判定し、PowerShell は XML root と XML leaf の関係を別途判定する。v1 には callback root が保存されず callback root と XML root の同一性は証明できない。両者が異なるにもかかわらずそれぞれの leaf と整合した場合、同一性の矛盾を検出できない。runner は新規 invocation の GUID directory の XML と PID・project・invocation が一致した observation を同一 run の入力として渡すが、XML 自体に invocation ID は無く、この結合は runner と出力先の所有に依存する。PowerShell は terminal が complete でない場合の既存の早期返却を維持する。
- 負例: 除外 leaf の uniqueName / assemblyName / runState の欠落、`Explicit(Parent)` の大文字小文字違い、started の非空 result / label、started / finished の片側不在・重複 attempt・逆順、選択外、results に混在した不正順序、不明 result、Passed / Failed、XML 追加・欠落・ID/label 不一致、root failure に対応 leaf がない場合は合格しない。正例は 0・1・複数の明示親 Skipped、通常 Explicit leaf（results にあり callback 0/0 と 1/1）、通常 Passed run、Passed root + Inconclusive leaf を区別する。XML の root 要素が `test-run` 以外、root の未知・Passed / Failed・leaf に未代表の Failed、XML の追加・欠落・順序不一致は PowerShell 側の負例とする。
- 分割判断: Streaming 計測と共通 observer の変更理由・影響範囲が異なるため別 slice とする。観測の整合だけをここで直し、PR #239 側の formal 集計照合と全件 evidence の再利用 / 再取得の判断は S-9-2 に戻す。修正の統合後に observer の変更が各 evidence の入力・実行条件に届くかを評価し、届く証拠は取り直す。旧 normal / formal と旧 invalid は元の取得 head と結果を保持し、無条件の全再実行も旧 invalid の complete への再ラベルもしない。
- GO: 全不変・成立条件の証拠が揃う。NO-GO: 欠測、未代表の矛盾、必要 run または証拠が不成立。現時点では未検証。A3 後の例外承認: なし。人間の価値判断を要する未決事項: なし。

## 3. 責務マップ

| 所有箇所 | 現在の責務と変更理由 | 寿命・依存・公開境界 | 検証 |
|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Editor/TestObservation/TestObservationState.cs` | callback、選択、root と seal の観測完全性を検査する。二つの実測表現を判定する | Editor の test invocation と domain reload を跨ぐ state。公開 Runtime API・asmdef 変更なし | `ObservationStateTests` の正負例 |
| `tools/Harness/UnityObservationResult.psm1` | 保存された v1 observation / XML / progress / log を独立に検証する。Editor 側と許容範囲を揃える | runner invocation、PowerShell、既存 schema のみ | `UnityObservation.Tests.ps1` の正負例 |
| `unity/Assets/OneStarMaker/Tests/Editor/TestObservation/ObservationStateTests.cs`、`tools/Harness/tests/UnityObservation.Tests.ps1` | 各層の受理・拒否と実測 fixture の単位検証 | 既存 test asmdef / Pester、公開 API なし | 一致・不一致と negative control |
| `tools/Harness/Adapters/UnityChecks.psm1`、`tools/Harness/UnityGatePolicy.psm1` | 保存済み payload を同じ consumer で再検査し、別途 H1 gate の全 Passed・Skipped 0・selected と case の同数等を強制する | 検証 run 単位、PowerShell。既存 H1 gate の合否は変えない | `UnityGate.Tests.ps1` で既存の拒否と payload 再検査を回帰確認 |
| 既存 Editor テスト fixture / runner | 実 Unity callback と観測記録が両層を通ることを検証 | 既存テスト assembly と `tools/run-tests.ps1`、必要なら既存 fixture を拡張 | 指定 filter の raw XML・observation・step |

基点の行数は順に State 247、PowerShell consumer 240、Editor / PowerShell tests 204 / 233。概算増分は各 30〜70、30〜80、80〜150、80〜150 行。いずれも単独責務のままなら既存ファイルに置き、500行・1ファイル50%増等の警報が発火した時は変更理由とテスト境界で分割要否をレビューする。Editor と PowerShell は実行環境が異なるので無理に共通 helper を作らない。新しい依存辺を作らない。

## 4. 実装計画

1. 観測済み raw と既存の XML・event 検証を基準に、両検査器で同一の狭い一致規則を実装する。ID・順序を保ち、上記の exact callback pair 以外は従来どおり拒否する。
2. root と leaf の関係を観測の完全性として検査し、テスト成功・runner exit の判定とは分離する。`UnityTestResult.psm1` と `run-tests.ps1` の合否規則は変更しない。
3. 正負の unit fixture と実 Unity の callback 経路を追加する。scope / schema / public API / extra status が必要なら A に戻す。

## 5. テストとレビュー計画

- T0: contract-audit、docs-audit、`tools/Harness/tests/UnityObservation.Tests.ps1`、`tools/Harness/tests/UnityGate.Tests.ps1`、`tools/Harness/tests/UnityTestRunner.Tests.ps1` を含む関連 PowerShell offline tests。新規・編集 Unity C# の先頭 `#nullable enable`、Unity 側の `record` 禁止、`tools/path-budget.json` を守る。PR base は `develop`。既存 state テスト・runner 検査の negative control を落とさない。
- T1 起点 filter: 既存 `^OneStarMaker\.Tests\.Editor\.TestObservation\.ObservationStateTests$`、および新設 `ObservationExplicitParentFixture` の完全名で Explicit 親を観測する run と、その明示 Inconclusive leaf の完全名を指定する run。各 run の正規表現はそれぞれ `^OneStarMaker\.Tests\.Editor\.TestObservation\.ObservationExplicitParentFixture$` と `^OneStarMaker\.Tests\.Editor\.TestObservation\.ObservationExplicitParentFixture\.IntentionallyInconclusive$`。前者の期待は通常 sentinel の Passed、親の parameterized leaf 各々の selected と started→finished `Skipped / Explicit(Parent)`、該当 leaf の結果 tree 非出現；後者は指定 Inconclusive leaf が選択・実行され、selected / event / result と XML の値が一致すること。各 run の observation は complete / sealed、該当する leaf の存在・ID・数・結果を raw で検証する。後者の test policy / step は Inconclusive のため failed であり、実 exit をそのまま記録する。2事象を別 run で検証してよく、同一 run が自然に成立するならその証拠も使える。両検査器の unit/offline fixture に2事象の同時入力を与え、別々の正例と組合せ・負例で干渉がないことを示す。S1 の実 Unity 再現が得られなければ成功とせず A に戻す。fixture / filter のこの挙動は未確認。実行は Editor 非占有と標準 runner を用い、生 XML・step・observation・stdout・Unity log と保持 handle による終了確認を保存する。
- T2: 読むレビュー完了後、GO 候補固定 head で空 filter の全 EditMode を1回実行。既知 `GraphicsDeviceType.Null` による VFX 25 件は Inconclusive として owner 指示どおり記録し、基準 evidence と test 名・reason・Unity 版・graphics 条件を照合する。実測された25件以外の Inconclusive、予期しない Skipped・欠落・追加・failure は別途評価し、今回の受容へ混ぜない。新しい Inconclusive fixture は Explicit として空 filter で実行しない。判定担当は実行前に固定した基点 `163181e0` のテスト宣言・実行条件を示す別 run の基準 XML と新 fixture の宣言差分から期待 leaf / 非実行 leaf 集合を独立に導く。基準 XML の網羅性は固定したテスト宣言・fixture 差分と照合し、実行前に固定できない・導出不能・欠落があれば GO にしない。今回の判定 run の selected・events・results・XML やそれらの差分から期待集合を導かない。実行後にそれらの結果を期待集合と照合し、S1 の除外集合とも一致させる。今回の別 branch の 6 ID を共通 observer の一般上限や #247 の期待値にはしない。候補基準は S-9-2 の固定 checkout `b0ada411` で Unity 6000.6.9f1 / `-nographics` により取得した全件 raw（取得案内 `handoff-guides/s-9-2/judgment-ab3-all.md`、別 fetch と全 entry 検証・閲覧済み）。これは #239 の Streaming test 追加を含み、観測 invalid でも XML の内容を保持した参考基準である。#247 の固定 base と当該 checkout の Unity 差分は Streaming test 9 file であり、この差分と #247 の fixture 差分を source で照合してテストの追加・変更を補正する。件数・ID を流用せず fullname 等を多重集合として対応付け、導出不能なら基準成立とはしない。全件を基準取得のためだけに新規実行しない。実際の observer の complete / sealed・XML の整合・process handle と exit を保全し、exit 2 や runner failed を exit 0 に書き換えない。必要な graphics / VFX 検証をこの受容から推測しない。
- 操作経路: 同一 PC の Unity 6000.6.9f1 を使用し、限定 fixture と全件を標準 runner で実施。現状の raw bundle の fetch と検証成功は保存経路の疎通であり、未実装の挙動の成功ではない。C / C′ は Stage / fetch で固定 raw を取得する。
- 高コスト証拠: なし。判定 C の独自照合 script: なし（既存 test と raw の対照を読む）。A2: 同一固定 input を architecture gate と別の担当が読み、目的レビューには §1 の目的・利用者だけを渡す。C′ は未関与 session を予約する。
- 未確認: 新設 fixture と各 filter で Unity の result tree と Explicit(Parent) イベント、および別 run の Inconclusive が記載の条件で再現できるか。A1 は保存済み run の実測のみを確認し、未実装 fixture は Unity test / Build なしで成功を主張しない。実経路の初回は A3 の明示する B 限定 T1 で行い、不成立なら A に戻す。限定 fixture と本番形の run で確認し、上記の狭い条件で必要な情報を得られない場合は B で推測実装せず A へ返す。
- S2 の実 Unity 上の成立: T1 の Inconclusive 単独 run の root が `Inconclusive` の場合、その run は `Passed` root / Inconclusive leaf の実証ではない。T1 でこの組合せが自然に現れなければ、既定の T2 全 EditMode の VFX run で XML root の実値・Inconclusive leaf と observer の状態を確認する。callback root の値は v1 に保存されないため XML root との同一性は主張しない。T2 でも当該組合せを確認できない場合、unit/offline の正例だけで S2 の実 Unity 成立とはしない。T2 用の基準集合の補正・網羅性確認は全件 run の前に開始し、導出できないまま実行して成功としない。追加の全件 run は要求しない。

### 5.1 A2 の独立レビューと A3 の採否

- A2 初回 architecture: 別 session / OpenAI、base `163181e0dae0e64b5522ed23fff5d68e21098c6c`、固定 copy SHA-256 `cd9a02d7918a88c4622dbde9c36949a080c6a3c68dc60697a61d8da6e2f245f5`。既存 Skipped 0/0 と I1 の矛盾、v1 に callback root が保存されず XML root との同一性を検査できない指摘を採用し本文を修正。初回差分レビューで I1 旧文が残った点を指摘され、Skipped 0/0 と XML leaf を明示して再修正。固定 copy SHA-256 `f68533265ef10903926cd31b1bde35ac830743da0ab94541a8bd391964dc7655` で同担当が2点の解消を確認。Unity fixture は未実施。
- 目的レビュー: 別 session / OpenAI、目的・利用者原文の SHA-256 `bbf0c28d130ffb966ba14da63b1083276b8d22de70b0c783fb272fc889759642`。欠落を推測補完せず、生記録で Explicit / Inconclusive を区別する必要を採用。A0 だけからの代替も同じ狭い event / XML 照合を提案。実測全件 record の再観測はこの計画の T2 で判定し、古い invalid を complete に書換えない。
- 外部計画レビュー初回: 別系列 Claude Haiku / Anthropic、対象 PR #247 の固定計画 `d25ed9766762b9519dc829e37b86bcfee0f88c56` の本文のみ。fixture を含む免除 leaf 集合の独立照合、同一 run での2事象、意図的 Inconclusive の全件非混入、v1 の root 同一性と XML 紐付けの限界を採用し本文へ追記。共通 observer に今回の6 ID・件数を固定する提案は不採用（他の正当な Explicit 親を排除するため）。既存 Skipped 0/0 を label で狭める提案は既存契約の変更になるため採らず、結果 tree / XML と既存の証拠限界を明記した。外部レビューはコード・raw・Unity を読んでいない静的評価。
- 外部差分レビュー: Claude Haiku は `3fa72202` の差分を読み、先行 blocker 1〜5 は解消または限界を明記と判断。新たに判定 run 自身の XML から期待集合を導くと欠落を見逃す具体例を指摘し、基点の宣言・別 run の基準 XML・fixture 宣言から事前導出し、当該 run の全 record を期待の導出から除くと明確化した。AGENTS.md の nullable / record / path / PR base 契約は本文にも明示した。外部レビューはコード・raw・Unity 未検証。
- A2 差分再確認: architecture 担当が固定 copy SHA-256 `cc8df3f78ffdfc03cdda6e6f9544741980de079b7060dd572d65be6c536a4dfc` と `d0470fac3185ecdd954ef297aabecae3f0af65530354197926fe4a0a787d5b4d` を base `163181e0` で読み、外部指摘による変更に blocker なしと判断。基準 XML の網羅性・宣言からの導出は未検証のため、判定前の照合と、導出不能は GO にしない条件を追記。Unity は未実行。
- owner 提供の PR #247 外部レビュー（issuecomment-7459142378、head `d61e4498`）を確認。別々の Unity run と両検査器の組合せ fixture、#247 / #239 の基準分離と VFX signature 照合、除外前の全 selected / event 検査と XML root の確認を採用。上記候補基準は取得・raw を確認したが、宣言との差分補正の網羅性は未検証であり、判定前に成立しなければ GO にしない。保存済み payload の consumer は `UnityChecks.psm1` が `UnityObservationResult.psm1` を呼び、`UnityGatePolicy.psm1` が別途 selected / case の同数と全 Passed を要求することを確認。H1 gate の基準は変えず関連 offline test を T0 に含める。#239 の6 ID・件数を #247 の期待値にしない。
- この差分の影響 A2: architecture 担当が fixed base `163181e0` と copy SHA-256 `17daa62fc7a417cab84c99b4b79f32d678200bbb6ddaef59c09b3ab1616c4e99` を照合し、T1 分離、T2 基準、selected 検査、Harness consumer に blocker なし。Streaming 9 file 差分と gate 制約を基点で確認した。baseline の網羅性・parameterized leaf 導出・実 Unity fixture は未検証。
- owner 提供の外部差分レビュー（issuecomment-7459298742、head `a1163994`）は前回3指摘を解消、新 blocker なしと判断。S2 の実 Unity 上の root / leaf 組合せと T2 前の基準導出を、追加の検証や保証を増やさない確認事項として §5 に明記した。既存条件・責務・filter を変えないため影響 A2 の再実施は不要と判断。レビュー担当はローカル raw・fixture を直接確認していない。
- 凍結判断: owner が 2026-12-06 に revision 1 を承認。凍結前計画は `6e31dfdc9d6ecea89906cd706d61913082940e83`。限定 T1 の経路と対象は §5。基準集合の網羅性と新 fixture の実 Unity 再現は未検証のまま、失敗・欠測を成功としない。B 着手時に上記 snapshot を受取側で別取得する。

## 6. Phase B 実装結果

- WIP `49ac207f60e0858decb5169fac1d5f08617102ec` に Editor state・PowerShell consumer・正負例と fixture を保全した。未完成であり、受入れ可能な実装とは判定しない。
- 初回探索: Unity 6000.6.9f1、EditMode、nographics、指定 fixture filter。selected 4 / results 4。parameterized 2 leaf は started → finished `Skipped / Explicit(Parent)` だが results に存在し、XML は同 leaf を `Skipped / Explicit` とした。terminal は complete / sealed、consumer は XML と terminal の label 不一致で invalid、step failed。Unity 実 exit 0、runner exit 1、保持 handle の signal を確認し自然終了。想定された result tree 非出現は再現せず A に戻す。
- 初回 Unity 起動後にソースを編集したため、compiled 入力は WIP commit と一致を証明できない。実行は探索扱いで正式 T1 ではない。意図的 Inconclusive 単独 run・状態 unit T1・全件回帰は未実行。S2 実 Unity の成立も未確認。
- T0: PowerShell offline 観測 20 / gate 21 / runner 31 は成功（各々の実行時点での source）。contract-audit 成功、docs-audit 成功（警告 3）。WIP 最終版の audit は未再実行。
- 探索 raw は local stage 済み、送信側 fetch と全 7 entry hash 一致を確認。取得案内は `handoff-guides/unity-observation-explicit-results/phase-b-exploration.md`。受信側の別 fetch は未実施。A snapshot と #239 raw は B 側で別 fetch・全 entry 検証、必要 raw を閲覧済み。
- 担当: Codex / OpenAI。

## 7. Phase C

- 未実施。

## 8. Phase C′

- 独立レビュー / 証拠の監査: 未実施 / 未実施。

## 9. Phase D

- 未実施。
