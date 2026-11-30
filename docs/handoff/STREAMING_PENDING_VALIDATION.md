# S-9a-2b: Streaming 件数測定器の pending 入力検証

## 0. メタデータ

- type: slice; status: C′ 完了; revision: 2（凍結済み）
- branch: codex/s9a2b-pending-validation; taskId: s9a2b-pending-validation
- implementation base: 4ab02489972df1e16820c3ccb73e671cca96096e; implementation head: d8f51a35c5d6c2760d90cd2c07e8722dde41d3d3
- A3 凍結: owner（2026-11-30）の Phase B 開始指示により revision 2 を承認。PR #230 外部再レビュー（comment 7278870910）は blocker なし。risk: normal; owner: repository owner; created: 2026-11-30; expires: 本スライス終了時
- harvest to: STREAMING_POLICY_BENCHMARK §4, §5.3, §5.5
- Phase A snapshot、発見 C 入力、判定 C / C′ blind 入力: 同一 PC の Storage にローカル固定済み（未昇格）。別 session で取得・必須内容の閲覧を確認。C / C′ 所見も別々にローカル固定し、別 session で取得・閲覧を確認済み（未昇格）。Phase D 担当への取得案内を用意。
- 引継ぎ票: 次は PR の外部レビュー、その結果を踏まえた owner の判断。引き継ぐ commit はこの記録 commit として別途伝える。implementation head と記録 commit を区別し、§7・§8 と保存済み証拠の取得案内を確認する。Phase D、merge、task 終了は未実施。

## 1. 目的と対象外

- 目的: S-9a-3 の実測前に、Streaming 件数測定器が模型で作れない P→Q の新規 pending を発行 Tick で入力不正に分類できるようにする。
- 利用者: Streaming の政策を測定し、観測列が有効かと件数を判断する開発者。
- 対象外: 汎用 trace validator、Runtime・Backend・Runner・Oracle の変更、候補 manifest に無い未知 ID の検出、配送期限や異なる ID 間の順序の検証、政策の改善、S-9a-3 の実測。
- 現況: program §4、§5.1、§5.3、§5.5 と PR #229 のコメント 7277096375・7277270219。既存 Validate は発行時に resident 不変・保留の包含・累計差を検査するが、新規 pending の成立可能性を見ない。
- UC: 開発者が既存 Runner に workload と観測窓を実行時に与えて測る（既存入力であり今回追加なし）。Backend が配送、Runner が P/Q、Metrics が自動分類する。手書き列はテスト開発者が開発時に宣言する。いずれも観測と検証のため必要。

## 2. 意思決定と受け入れ境界

- 問い: 既存模型の要求で作れない新規 pending を発行 Tick で拒み、作れる列と政策上の悪い結果を保てるか。
- 不変条件: 正遅延下の合法な列と合法だが悪い政策結果は入力不正にしない。Backend の Add/Remove 受付と配送、Runner の配送→P→Tick→Q、および既存手書き fixture を探索対象とする。全可能列の網羅は主張しない。duplicate があれば反復全体の分類で優先し、先行入力不正後の件数は作らない。
- 成立条件: 観測に現れる ID は候補に含まれるという前提で、P→Q の新規 Add = Q.AddPending − P.AddPending は P.Loaded と交差しない。新規 Remove = Q.RemovePending − P.RemovePending は P.Loaded または Q.AddPending に属する。既存の包含検査と正遅延を前提に判定する。Metrics は候補 manifest を受け取らず、未知 ID の受理可能性は検査しない。このスライスは汎用 trace の完全性を主張しない。
- AC1: loaded への新規 Add、未ロードかつ Add pending のない ID への新規 Remove、loaded かつ Remove pending 中の再 Add をそれぞれ入力不正、発行 Tick で検出、当該 Tick を数えない。最後は次 Tick の Remove が Add より先に配送され、従来の配送検査を回避する列も負例にする。
- AC1 の識別例: Tick 0 の空 P から Q に Add A・Remove A、Adds=Removes=1 は Valid。同じ Q の Remove A だけを候補 B に差し替えた列は InvalidTick=0、Duplicate=false、Ticks.Count=0、WindowAdds=WindowRemoves=0、WindowComplete=false（窓は [0,0]）。ゼロは無効結果の診断値であり完成した窓の計測値ではない。ID ごとの検査と、不正 Tick 全体の集計打切りを同時に確かめる。
- AC1 の配送回避例: 正遅延を各 2 Tick として、Tick 0 Add A、Tick 1 待機、Tick 2 Add 配送後 Remove A、Tick 3 loaded・Remove pending のまま不正な Add A、Tick 4 Remove 配送、Tick 5 Add 配送。旧検査が末尾まで通る反例という静的な仮説を B/C が fixture の P/Q・配送と旧条件に照らして確認する。新検査は同じ fixture の Tick 3 prefix と全列の双方を Tick 3 で拒み、Ticks 0〜2 のみ残す。旧コードで Unity を再実行することは求めない。
- AC2: 同 Tick の未ロード ID への Add→Remove pending は合法。Remove が配送されて P が未ロード・保留なしになった後の同 Tick 再 Add は合法。P に既存 Add pending がある ID への新規 Remove も合法。Backend の正遅延と順序を根拠に明示 fixture で確認する。
- AC3: 新しい不正と同 Tick または後 Tick の duplicate は既存仕様どおり duplicate 優先、同 Tick は InvalidTick=その Tick、Error=duplicate。後 Tick の場合は InvalidTick=duplicate Tick、Error に先行不正 Tick を残し、先行不正より前の診断だけ残す。後続 duplicate の例は不正より前に非ゼロの合法 Add を含め、Tick・WindowAdds 等が先行不正の前までの値に限られることを確かめる。無効結果の WindowComplete は false で、途中値は診断用に限る。遠い ID を先に要求する合法列や未収束は Valid のまま政策結果として残す。
- AC4: 配送検査は維持。既存のロード済み Add 配送 fixture は新たに Tick 1 で拒まれ、Tick 0 までのみ計数する。手書き全 fixture を検査し意図・入力・期待を分類して調整する。配送検査の独立な到達可能性は別の不正配送 fixture（保留なし／順序逆等）で維持し、発行検査を迂回するために正例を偽装しない。
- AC5: 既存の実 Controller Runner fixture を同じ新 head の filter で走らせ、列と既存手表の期待を保持する。変更範囲と Backend の受付・配送、Runner の P/Q 順を静的照合する。
- GO: AC1〜5 と §5 の証拠が揃い、現在の問いに致命的反証がない。未達・証拠不足は NO-GO / 未判定。範囲・依存・契約が増える必要があれば A に差し戻す。
- 分割: 3 負例と正例はいずれも同じ P→Q 成立性の問いで独立変更理由がないため分割しない。S-9a-3 の workload、retain のみに属するヒステリシス帯の Metrics/Runner 確認、B4 の float/double 一致域、観測列の記憶量と終端窓の使い方は program §4・§5.4 の後続事項に残し、この検証の完了で解消とは扱わない。S-9a-4 の性能は後続に残す。
- A3 後の例外・決定記録: なし。未決事項: なし。

## 3. 責務マップ

- `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/StreamingBenchmarkMetrics.cs`（242 行、増分約 10〜25 行）: 観測列の整合性と件数を算出する test-only policy。変更理由は模型で成立しない発行の検出。作業用状態は Measure 呼び出し内で終了し、返却 Result は呼び出し元が所有する。snapshot は Runner または fixture が所有し Metrics は読み取る。AssetOwner は対象外。入力は Runner の snapshot/observation、出力は内部 Result、Backend 型への既存依存のみ。Unity I/O・永続化・公開 API なし。OneStarMaker.Tests の既存 namespace と asmdef に置き、Unity Editor の実行なしで純粋な集合規則として読める。既存単位テストは EditMode。責務と変更理由が同じため分割しない。
- `StreamingBenchmarkMetricsTests.cs`（304 行、増分約 80〜130 行）: 手書き観測列と期待による検証。テストごとのローカル状態、同一 test assembly の内部 API のみ。新規依存・公開 API なし。500 行警報を超える場合もテストの構造と変更理由を見て分割要否を C が判断する。

## 4. 実装計画

1. 既存 hand-written fixture 全件を入力成立性と期待で棚卸し、AC の列を追加。正遅延・順不同の復元不可を尊重する。
2. Metrics の既存 Validate の P→Q に差集合の検査を足し、duplicate の前走査・既存配送検査は維持する。既存 fixture の早期検出を更新し、配送に固有の異常も維持する。
3. 差分を静的に点検。変更が Metrics と同 test に限られない、模型の新しい前提・依存が必要、または正例が矛盾する場合は A に戻す。program の恒久記述は Phase D harvest で更新する。

## 5. テストとレビュー計画

- 差し戻し起点 filter: `OneStarMaker.Tests.Streaming.Benchmark.StreamingBenchmarkMetricsTests`。GO 候補 head の必須: `pwsh tools/run-tests.ps1 -Platform EditMode -Filter 'OneStarMaker.Tests.Streaming.Benchmark'` で追加正負例と既存 Backend / Runner / Metrics 全件。GO 候補 SHA と run を記録し、`UNITY_TEST_RESULT` marker で特定した同じ実行の step.json・結果 XML・Unity log・runner 出力を保存する。marker または step が無い場合は証拠不成立。Backend / Runner / Metrics の各 test class と追加 case の名前・parameterized case を source と XML で照合し、対象全件 Passed を確認する。欠落、0 件、Skipped、Inconclusive、失敗や未実行は合格にしない。通常 GO は step.status=passed、step.exitCode=0、runner exit 0 も要する。XML が全 Passed でも step 等が失敗なら原因を確認し、例外受入は owner の別裁定とする。
- 基準証拠: S-9a-2 の起点と全回帰で Runner 7 / Metrics 24 Passed、実 Controller 小疎通と手表一致。全回帰は Failed 0 だが step failed、Unity 終了コード 2、runner 終了コード 1、Inconclusive 25 / Skipped 35、実行者は B と同モデル。C′ は部分閲覧・未判定で owner が範囲を明示して記録したもので GO ではない（program §5.5）。これらは旧 head の証拠で新 head の合格証拠ではない。
- 全 EditMode と別途の実 Controller 小疎通を原則除外: 差分が test-only Metrics とその tests に限られ Runtime / Runner / Backend は不変であることを完全 diff で確認する場合に限る。代替は新 head の Benchmark filter（実 Controller の既存 Runner fixture を含む）、手書き列の棚卸し、Backend と Runner の静的照合。影響範囲が広がれば除外を再検討し A へ戻す。旧 evidence は変更前の基準に限る。
- 検証経路: Phase C の実行担当が Unity 6000.6.9f1 と Harness の停止規則に従い GO 候補 commit で filter を実行。判定担当は XML の対象と raw log、diff、テスト期待を独立確認。実行前に Editor 利用状況を確認し他作業を妨げない。B 後の動作確認に該当する offline test 外の操作・目視条件はなく対象なし。実 Controller fixture は Phase C の EditMode で確認する。未知経路なし。人間の目視条件なし。高コスト証拠なし。判定 C の照合 script なし（XML と個別期待を直接確認）。
- 機械検査: `pwsh tools/contract-audit.ps1`（Phase C 必須）、`pwsh tools/docs-audit.ps1`、`git diff --check`、完全 diff / name-status で scope と assembly の不変を確認。
- 判定 C: B と異なるモデル系列の判断担当。必要なら別の実行担当がコマンドを実行し raw evidence を渡す。C′: A/B/C の判断に未関与の別モデル系列を予約し、blind bundle に完全 diff、凍結条件、raw test evidence と Backend source（受付・配送の文脈を含む全 file）、Runner / Metrics の必要 source を収録。C の結論や所見を渡さない。実行担当と判断担当の両モデルと独立性を記録し、確保できなければ独立 GO と称さず owner に返す。
- A0/A1: Codex / OpenAI。C′ 候補: Claude Opus / Anthropic（未起動、予約）。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー: GPT-6.1 Terra / OpenAI、新規 session、目的と利用者の原文のみ、入力 SHA-256 `aa93f0239653ed9d07f431c95fc6951563eae985a931587f1bda09e5e2e2b7d2`。新規 pending の自動識別、無効列と有効件数の区別、補正による件数捏造や手入力・政策変更・汎用検証の排除を求めた。採用案: AC1〜3 と対象外に含まれる。追加機構なし。
- 設計・architecture gate: GPT-6.2 Sol / OpenAI、新規 session。base `4ab02489972df1e16820c3ccb73e671cca96096e` clean detached、固定 copy SHA-256 `9911be42e835339c18622af0c8f501d1d8adccc9ee8e062d98691b679a7d5812` を担当が照合。Backend / Runner の条件と配置は妥当。指摘は (1) B 後動作確認と C の Unity test の混同、(2) duplicate 後優先の InvalidTick / Error 不明確、(3) Result と snapshot の所有者記述不足。採用案: §2、§3、§5 に明記。目的・利用者は変更しない。配送検査は既存の逆順 fixture を保持。
- 外部計画レビュー: Grok 4.7 High / xAI、PR #230 の統合案 commit `7357d2e358bb20d1f8549fa0026fdec015c5e4b4` と base の Backend、Metrics、Runner、tests を静的確認。P→Q 集合条件は正遅延模型と一致、要求負例を発行 Tick で拒み、合法列を維持。Metrics と tests 限定時の Benchmark filter と全回帰除外は妥当、旧証拠の限界も正しく区別。阻害 finding なし。HANDOFF 全文を読む入力なので A2 所見の閲覧を排除していない。追加観察: §5.5 の終了コードは参照先にあるが本文では省略。採用案: §5 に step と終了コードを追記。旧証拠の説明の補足で AC や設計は変更せず、A2 再レビュー不要と提案。
- 参考照合: GPT-6.1 Sol / OpenAI は入力抽出の誤りで §5.1 を閲覧したため独立レビューには数えない。集合条件・filter・対象範囲の結論は上記と一致。
- PR #230 comment 7278645886（head `a309c5f5`）: owner の依頼を受けた ChatGPT / OpenAI による外部静的レビュー、A2 所見を含む HANDOFF を閲覧済みで blind ではない。阻害なし。ID 混在の正負例、Remove 先配送で旧検査を回避する prefix と全列、先行非ゼロ計数と後続 duplicate の例を採用案として AC1〜3 に具体化。未知 ID の非対象、後続 S-9a-3 の帯・数値一致域・記憶量も明記。既存の問いの検出力と範囲を明確化する変更で、責務・公開 API・実行方針を変えない。影響する設計・検証観点は次の外部レビューで再確認し、A2 全面再実施は不要と提案。
- Phase C 事前点検: GPT-6.2 / OpenAI、既存文脈・A2 所見を閲覧済みで独立性制約あり。判定時の `contract-audit` を §5 に補い、XML の名前・parameterized case・全件 Passed・同一 SHA の raw log と step の確認を明確化。これらは既存の判定必須 filter の実行証拠を確認する手順である。
- 外部計画再レビュー: Grok 4.7 Low / xAI、revision 2 の `0b73beada9f494c9bc6d6af0505a595918e5d521` に対する静的確認。ID 混在と Remove 先配送、duplicate 後優先、無効時の窓、Phase C の集合・証拠確認に阻害 finding なし、追加修正の提案なし。Unity 未実施。担当は git を実行できず SHA を自ら照合していないため、主担当がレビュー後に対象 HANDOFF / Metrics / Backend の作業 tree と同 commit が一致し、HEAD が同 commit で clean だったことを確認した。§5.1 を見ないよう依頼し本人も判断に使っていないと申告したが、tool の read 範囲は §5.1 を含んでいたため先行所見閲覧の独立性制約あり。採否案: 阻害指摘なし、本文変更不要。
- 外部再レビュー comment 7278870910: ChatGPT / OpenAI、head `e2d18968`。revision 2 を凍結可能と判定、blocker なし。Harness の正常終了条件と前回レビュー担当の表記を補足する 2 件を採用。いずれも既存契約と記録の明確化で AC・責務は変わらず、影響する A2 観点の再レビュー不要と判断。
- A3 統合: Codex / OpenAI。上記採否案を owner の Phase B 開始指示により採用し revision 2 を凍結。

## 6. Phase B 実装結果

- Codex / OpenAI。Metrics の P→Q の新規 pending を ID ごとに検証し、loaded への Add と loaded / Add pending のいずれもない Remove を集計前に拒否する。duplicate の前走査と配送検査は維持。
- 手書き fixture を静的に棚卸し。既存の loaded Add 配送例は発行時に拒否する期待へ更新。保留なし配送・逆順配送は独立した配送異常として残す。遠い候補、未収束、既存 Add 保留への Remove、配送後の再 Add は合法のまま。ID 混在、同 Tick Add→Remove、Remove 先配送で旧検査を回避する例、同 Tick / 後続 duplicate の例を追加。
- 配送回避例は正遅延 2 で Tick 0 Add、Tick 2 Add 配送と Remove、Tick 3 不正 Add、Tick 4 Remove 配送、Tick 5 Add 配送。旧検査の各 pending・loaded・累計差と配送順に静的に矛盾がないことを確認。Backend の受付と配送順、Runner の配送→P→Tick→Q を静的照合。
- `pwsh tools/contract-audit.ps1` 成功（errors 0）、`pwsh tools/docs-audit.ps1` 成功（errors 0、既存 HANDOFF 等の警告 3）、`git diff --check` 成功。変更対象は Metrics とその test、および本引継ぎ票。asmdef・Runtime・Backend・Runner・Oracle は変更なし。
- Unity Editor コンパイル・Unity test は未実行。Benchmark filter、結果 XML・step・log の照合と判定は Phase C に渡す。B 後の動作確認は §5 のとおり対象なし。新しい設計判断なし。


## 7. Phase C

- 発見 C: Grok 4.7 High / xAI、新規 session。固定 diff と凍結条件、Metrics・手書き fixture・Backend / Runner を静的確認し阻害指摘なし。旧配送検査の回避例は Tick 5 まで旧条件を通り、新検査が Tick 3 で拒否すると確認。GO 判定は行っていない。非阻害の後続入力: loaded Add の既存 test 名・コメントには配送時の旧説明が残るが、期待は AC4 の発行時拒否に一致する。§5.1 も表示されたが判断に使わなかったと申告。
- 判定 C: Grok 4.7 High / xAI、新規 session、実装担当 Codex / OpenAI と異なる系列。GO、阻害指摘なし。固定入力の完全 diff と fixture、Backend の受付・配送、Runner の順序、対象 XML・step・log を確認。Backend 28、Metrics 28、Runner 7 の計 63 case（parameterized case を含む）は全 Passed、Skipped / Inconclusive / Failed 0。実 Controller fixture の既存手表を含む。全 EditMode 除外は差分が test-only Metrics とその tests に限るため成立。Unity 6000.6.9f1、実行担当 Codex / OpenAI、filter は §5 の Benchmark。marker に対応する run の step.status=passed、step.exitCode=0、runner exit 0、保持 handle の待機による自然終了。XML と Unity log に対する Harness の集約 hash も一致。
- 初回は package 解決中にログ更新が数分止まり XML なし。実行担当が当該 checkout・親子関係を確認した Unity のみ強制停止し、step failed / runner exit 1。強制停止で process exit 0 が記録されても合格扱いしない。cache が生成された状態で 1 回再試行し、上記の自然終了 run を取得。初回と再試行の raw evidence を同梱した。停止原因は未確定。
- `contract-audit` errors 0、`docs-audit` errors 0・警告 3、`git diff --check` 成功。発見入力・判定入力と C 所見はローカル固定済み（未昇格）。判定入力は別 session で取得し XML、step、log、全 Benchmark source を閲覧確認。所見の取得案内は Phase D 担当へ別途渡す。

## 8. Phase C′

- Claude Opus 5.5 / Anthropic、新規 session。A/B/C の判断に未関与、C の結論・所見を含まない固定 bundle を使用。GO、阻害指摘なし。完全 diff、凍結条件、Backend / Runner / Metrics と tests、同じ run の raw XML・step・log を監査し、63 case を source と照合。初回強制停止は成功に数えていない。初回起動は bundle 外の読取が拒否され未判定、bundle を作業範囲に指定した別の新規 session で監査した。凍結 snapshot の §5.1 も表示されたが C の所見ではなく、判断に使わなかったと申告。
- 後続入力: run と head の結び付きは bundle 作成側の記録に依存し、step / XML に Git SHA はない。実行直前の HEAD と clean 状態は実行担当が確認したが、その出力は run 自体には収録していない。将来は run と一緒に記録するとよい。duplicate / ID 混在 fixture の Error に関する追加 assertion、到達不能になった旧配送分岐、強制終了時の process exit 0、および docs-audit 警告は凍結条件の阻害ではない。Controller 本体 source と全可能列は監査範囲外。
- blind 入力は判定 C と同一 head・raw evidence から作成し、別 session で取得・閲覧を確認。C′ 所見は別 bundle にローカル固定済み（未昇格）、Phase D 担当への取得案内を用意。

## 9. Phase D

未着手。
