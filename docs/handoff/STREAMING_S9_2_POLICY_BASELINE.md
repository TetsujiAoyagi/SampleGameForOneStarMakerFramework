# Streaming 政策の基準値と構造の guard（S-9-2）

## 0. メタデータ

- type: slice。status: A3 後の例外承認（2026-12-13）により、全 EditMode 回帰は判定 C から外し、最終の head の全回帰ゲートへ移した。develop を取り込んだ head で判定 C をやり直し、2026-12-13 に GO（§7「例外承認の後の判定 C」）。C′ は PASS。全回帰ゲートは 2026-12-13 に通過（`8a2e079c`、§7「全回帰ゲート」）。次は Phase D（owner のマージ判断）。2026-12-06 の判定 C の NO-GO と、全 EditMode の observation invalid は履歴として保持する。revision 3 の byte allocation 経路の未成立と原因探究スパイク、revision 4 の A2・外部レビューの採否も履歴に残す。
- branch: `codex/streaming-s9-2`。implementation base commit: `7e674e6e9f209d0e224cce6855aa5c37b58d5ff7`。implementation head commit: `8a2e079c9dd3ddb6760db894ba44687090c31c62`。判定 C と C′ の対象の head は `4848c5345e10d3b434486165c0d5d91cc0e9e1cd`（下の決定記録）。2026-12-06 の判定の implementation base / head は `163181e0dae0e64b5522ed23fff5d68e21098c6c` / `ab3bd8c7ade321309b5ffa0b4c40ea48c34de695`、その前の旧判定は `a34d482c836cc25decba2f26ab9d6985b4293a75` / `30c75825932fd12b9f91995a8cd5286aa6a0b1c0` のまま保持する。
- A3 後の例外承認（2026-12-13）: owner が「#239 を新規則で閉じる」と指示した。[flow.md](../../.agents/skills/osm-workflow/references/flow.md) の 2026-12-09 の規則（全回帰を判定 C から外し、最終の head の全回帰ゲートで 1 回流す）へ、この slice を移す。置き換えるのは次の凍結条件の部分だけで、受入範囲（I1〜I3、S1、S3、受入 1〜4・7、時間・照会数・構造・trace の S2、byte の除外）は変えない。
  - §10.4 の適用表の GO 文と §10.6 の「C の判定必須」から、全 EditMode の回帰を外す。全 EditMode は判定 C の証拠にも C' の入力にもせず、C' の PASS の後に最終の head で全回帰ゲートとして 1 回流す。コマンドは空 filter の `pwsh tools/run-tests.ps1 -WithGraphics`。合否は flow.md の「全回帰ゲート」に従い、step の `status=passed`・`exitCode=0`、XML の failed 0、Unity の自然終了（既知の終了 stall の例外を含む）で読む。`-ObserveUnity` の観測は合否の条件にしない。
  - `-WithGraphics` で Inconclusive 0 を取る条件にするので、2026-12-05 の VFX 25 件の受容と §10.6・§10.7 の VFX の停止規則は全回帰ゲートに当てない（受容は 2026-12-06 の run の履歴として残す）。ゲートで Inconclusive が出たら不成立として扱う。
  - この移行で [PR #247](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/247) は本 slice の依存ではなくなった。2026-12-06 の全件 observation の invalid は、判定 C の NO-GO の根拠から外れる。旧 observation を complete に書き換えはしない。
- 決定記録（2026-12-13、develop の取り込みと証拠の再利用）: `develop` `7e674e6e` を競合なく取り込み、`4848c534` を作った。取り込んだ理由: 旧 base `163181e0` は 321 commit 遅れている。このままマージすると、flow.md の「統合した結果が検証した入力と実質的に違う」に当たり、マージ後の `develop` で全回帰がもう 1 回要る。取り込んでから全回帰ゲートを 1 回流す方が回数が少ない。スライスの差分（HANDOFF を除く）は `163181e0..ab3bd8c7` と `7e674e6e..4848c534` で `git patch-id --stable` が一致したので、発見 C などの読むレビューはやり直さない。flow.md の取り直しの規則に従い、`D`（`b0ada411..4848c534` の docs 以外）は空ではないので、判定 C の限定 run（凍結した通常 Streaming filter と、正式測定 filter `S92_AC5_6_Measurement(?!Smoke)`）を新しい head でそれぞれ 1 run 取り直す。この slice は誤った実装の patch を使わない。2026-12-06 の通常・formal の run は旧 head の参考記録で、新しい head の判定 C の証拠には使わない。取り込み後の T0: contract-audit は違反なし、docs-audit はエラー 0（警告 5 件は develop に既にある別 HANDOFF の物）、`git diff --check` は成功。owner の 2026-12-05 の指示（develop の取り込みを理由に既存作業をやり直さない）に従い、B と読むレビューはやり直さない。取り直すのは、最終の head に要る判定 C の限定 run だけである。
- 引継ぎ票（全回帰ゲート通過の後）: 次は Phase D。owner がマージを判断する。merge の前の確認は SKILL.md の「完了」と Phase D の節（保存・引渡し確認、状態ブロックと本文の要約が最終 head と一致すること）。全回帰ゲートは implementation head `8a2e079c` で通過した。この票の commit と `8a2e079c` の差分は HANDOFF だけで、flow.md の「通過の後に head が変わった時」により流し直さない。ゲートの原記録は同一 PC の `handoff-guides/s-9-2/gate-20261213.md` から fetch する（stage 済み。送信側の別 process の fetch で全 15 entry を照合済み）。未決事項: なし。
- 旧引継ぎ票（C′ PASS の後、履歴）: 次は全回帰ゲート。担当は検証の側の実行担当で、実装の session ではない。読む範囲は §0 の例外承認と §7「全回帰ゲート」。implementation head 欄の commit を detached で checkout し、Editor が project を占有していないことと Harness README の停止規則を確かめる。そのうえで、空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を 1 回流す。合否と記録の項目は flow.md の「全回帰ゲート」に従い、§7 の全回帰ゲートの欄に書く。XML・log・`step.json`（止めた場合は見張りの summary と `stall-note.json` も）を Evidence として stage し、別 process の fetch で照合する。判定 C と C′ の bundle には入れない。merge はしない。
- owner 決定（2026-12-13）: slice の commit `f2310cab` が AGENTS.md に足した「既知の VFX Inconclusive」の行は、このマージから外す。`8a2e079c` で行を消した。AGENTS.md は develop と同じ内容に戻っている。
- 決定記録（2026-12-13、`4848c534..8a2e079c` の証拠の再利用）: 差分は AGENTS.md の 1 行の削除だけ。AGENTS.md は文書で、Unity・runner・test のどれも読まない。flow.md の全回帰ゲートの節も「その他の `.md`」を全 EditMode の入力に届かない file としている。そこで、判定 C の限定 run 2 本と C′ の監査は `4848c534` の物をそのまま使い、取り直さない。flow.md の `D` の pathspec（`:!docs`）は字面では AGENTS.md を残すが、その規則が除こうとしているのは文書だけの変更（「docs/ と HANDOFF だけの変更」）であり、この読みは条件の合否を変えない。全回帰ゲートは `8a2e079c` で流す。
- 旧引継ぎ票（例外承認の後の判定 C GO、履歴）: 次は C′ の証拠の監査（§10.6 で凍結した blind 監査）。risk は normal だが §10.6 が C′ を凍結しているので省かない。独立レビュー（C′ の前半）は、発見 C の読むレビューを patch-id 一致で再利用した決定（上の決定記録）のとおりやり直さない。実装にも判定にも関わっていない session が行う。読む範囲は C′ の既定（所定の blind 入力だけ）。PR・HANDOFF の判定の記録・判定 C の照合 script と出力（下の bundle の `check/`）は渡さない。
  - 入力: 凍結した Phase A revision 4 の snapshot（取得案内は同一 PC の `handoff-guides/s-9-2/phase-a-revision4.md`）、implementation base / head の完全 diff（HANDOFF を除く）、判定 C の生の run（取得案内は同一 PC の `handoff-guides/s-9-2/judgment-c-20261213.md`。ローカル固定済み、送信側の別 fetch・期待 hash・全 25 entry の照合済み、受取側の確認は未実施）。C′ 用の所見を含まない blind 取得案内は未作成で、C′ の開始前に、上の bundle の生の run の file（`normal/`、`formal/`、runner の stdout/stderr、開始記録、filter、run record）だけから作る。
  - その後: 判定 C と証拠の監査の所見の突き合わせ → 全回帰ゲート（§0 の例外承認のコマンド、`-WithGraphics`、最終の head で 1 回）→ Phase D。必要な権限は同一 PC の Artifact Storage の読取と、ゲートでは非仮想化の Unity 6000.6.9f1 の sandbox 外の実行。merge はしない。
- 旧引継ぎ票（例外承認と develop 取り込みの後、履歴）: 次は判定 C。判断担当と実行担当は、実装にも過去の判定にも関わっていない新しい session で行う。読む範囲は SKILL.md の既定（Phase C の §0〜§8）と、§10.4〜§10.7。§10 の受入範囲は上の例外承認で全 EditMode を外した形で読む。
  - 実行: 新しい head で、§5・§10.6 の凍結コマンドに `-ObserveUnity` を付けて、通常 Streaming filter と正式測定 filter をそれぞれ 1 run 取る。run の前に Editor が project を占有していないことと、Harness README の停止規則を確かめる。全 EditMode はこの段階では流さない。
  - 判断: §10.6 の「C の独立照合」を完了させる。通常 leaf は旧 XML の 252 leaf と source の差分から期待集合を独立に導き、新しい XML と完全一致で照合する。正式測定は計時 4,800 Tick・trace 960 Tick の期待 record 集合、開始・完了の数、leaf 集合を固定条件から導いて照合する。2026-12-06 の判定で未完のまま残った項目（通常 leaf の完全集合、全分位値の独立再計算）を含む。
  - その後は flow.md の順序に従う: C'（証拠の監査。§10.6 で凍結した blind 監査）→ 全回帰ゲート（上の例外承認のコマンド）→ Phase D。
  - 証拠: 旧判定の取得案内は同一 PC の `handoff-guides/s-9-2/`。新しい run の raw は stage → 別の fetch → 期待 hash と全 entry の照合を経て取得案内を書く。必要な権限は、非仮想化の Unity 6000.6.9f1 の実行と、同一 PC の Artifact Storage。merge はしない。
- 旧引継ぎ票（統合後 判定 C NO-GO、履歴）: 次は A1 で全 EditMode の observation invalid の原因と、凍結条件を維持する再検証経路を調べる。判定取得時 checkout は `b0ada411ec8327448229ade714b8b7b13cb7d2d0`、implementation head は上記、両者の差分は HANDOFF のみ。取得 head は local tag `evidence/s-9-2/3` で保持。通常・formal・全件の原記録と手照合の取得案内は同一 PC の `handoff-guides/s-9-2/judgment-ab3-partial.md`、`judgment-ab3-manual.md`、`judgment-ab3-all.md`。いずれも local stage と送信側の別 fetch・期待 hash・全 entry 検証済み、次担当の受取確認は未実施。全件 observation が invalid のため NO-GO、C' は未実施、merge しない。同じ head の全件を無変更で反復しない。
- A1 調査後の経路: 全件 XML の 3,421 leaf と observation の results 3,421 件は ID・名前・結果・label が一致。selected との差の6件はいずれも `Skipped / Explicit(Parent)` の finished event を持つ。共通 observer と保存済み record の検査器の対応は、受入範囲と変更理由が異なるため [PR #247](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/247) の別 slice に分離した。同 PR は計画未凍結で実装・検証未実施。S-9-2 の旧 observation を complete に変換せず、同 PR の結果を受けて本 slice の証拠再利用・再取得範囲と残る独立照合を判断する。3つの判定 bundle は次担当が別 fetch・hash・全 entry を照合し、all の XML・observation・note、partial の formal 記録、manual の目視記録を閲覧した。
- 再開調査（2026-12-06）: PR #244 を含む `develop` `163181e0dae0e64b5522ed23fff5d68e21098c6c` を `ae3fdf2d64691560621bcc89d28a2125da36a632` に競合なく統合した。#244 は旧 failure の test を固定時計を使う正値・ゼロ対照へ変更したが、旧 run の elapsed は欠測のままで、旧 failure の根因を確定したものではない。旧証拠の head と NO-GO は変更しない。統合後の Streaming 差分はないが Content その他の変更も入るので旧全件結果を統合後の検証としない。
- 再開調査時の次担当（履歴）: 統合 head の差分と既存レビューの再利用範囲を評価し、検証前の独立レビューを揃えた後、別 session で判定を行う。結果と次の作業は上記の統合後引継ぎ票と §7 を正とする。
- 再開時の受取確認: 旧判定と elapsed 限定診断2件の bundle を別 fetch し、期待 hash 検証は全件 complete。旧判定と logged 診断の記録を確認した。検証前の独立レビューは盲検 packet と取得案内を未用意のため未着手。統合 commit をレビュー対象にするときは checkout HEAD と固定入力を揃え、凍結 snapshot、所見を含まない B 結果、完全 diff、T0/T1 を用意してから再依頼する。
- owner 指示（2026-12-05）: develop の取り込み自体を理由に既存作業をやり直さない。`ab395dd6480bf239db6fd23f3ee712d542885cd4` を `62ad6e16b21b60c0dafbe6b4bd3c5bd22d05caa7` で取り込んだ。旧 evidence の取得 head は変更せず、取り込んだ Content 系実装・テストを旧 run が検証したとは主張しない。`AGENTS.md` の owner 決定追記とこの merge は引継ぎ照合上の例外として扱う。元の failure と observation 欠測の受容ではない。
- 引継ぎ票（原因調査継続）: 次は A1 の原因調査と凍結範囲内の対応判断。元の判定 bundle、単独・fixture 再実行、診断の取得案内は同一 PC の `handoff-guides/s-9-2/` にある。今回の限定診断は `elapsed-diagnostic-resume.md` と `elapsed-diagnostic-logged.md` から別 fetch・期待 hash と全 entry 照合して必要原記録を読む。いずれも判定 evidence ではない。正式測定・通常 Streaming 必要集合・全 EditMode の未成立と C' 未実施は変わらない。merge しない。
- owner: 依頼者。risk: normal（test-only、Runtime の契約・依存・寿命・公開 API を変えない）。created: 2026-12-04。expires: 完了または revision 置換。
- harvest to: `docs/streaming/STREAMING_CURRENT_SPEC.md` §6、`docs/handoff/STREAMING_S9_PROGRAM.md` §3・§9、および S-9-4a の A1。
- A3 凍結記録（revision 4）: owner が 2026-12-05 に「では凍結して」と承認。凍結対象は §10 の revision 4 で、受入範囲は変えない。外部計画レビュー（PR #239 issuecomment-7430210513、対象 head `a268a6bc`）は凍結を支持し計画 blocker なしと記録。非 blocker の B/C 引継ぎは §10.12。判定 C の照合 script は無い（§5）ため、凍結前の照合の試行は不要。凍結版の Phase A snapshot は、この票を含む凍結 commit から作成し、取得案内 `handoff-guides/s-9-2/phase-a-revision4.md` に記録する。
- owner 決定（2026-12-05）: 全 EditMode の `GraphicsDeviceType.Null` による VFX 25 件の Inconclusive を、この slice で受け入れる。25 件を Passed や実測済みに変換しない。同じ既知の事象について再度 owner 判断を求めない。残る failure・欠測・未成立の検証は引き続き対応する。
- 引継ぎ票（revision 4 判定 C NO-GO）: implementation base/head は不変。判定原記録は同一 PC の `handoff-guides/s-9-2/judgment-c-revision4.md` から fetch・期待 hash と全 entry 照合・必要記録を閲覧する。25 VFX inconclusive は上記 owner 決定で受容済み。全 EditMode の別の failure 1件と formal / 全 EditMode の observation 欠測、独立照合の未成立は別途解消が必要。判定 C は NO-GO、C' は未実施、merge しない。
- 引継ぎ票（revision 4 発見 C 出口）: 実装 base/head は下記のまま。発見 C の原記録は同一 PC の `handoff-guides/s-9-2/discovery-c-revision4.md` から fetch・期待 hash と全 entry 照合・閲覧する。次の担当は判定 C。正式測定、独立照合、全 EditMode、C' は未実施。凍結条件と §10.7 の停止規則に従う。byte は S-9-2-byte へ延期。
- 引継ぎ票（revision 4 Phase B 出口）: 次の担当は発見 C。凍結 Phase A snapshot と B 限定確認の原記録は同一 PC の `handoff-guides/s-9-2/phase-a-revision4.md` と `handoff-guides/s-9-2/revision4-phase-b.md` から fetch・期待 hash 照合・必要 entry の閲覧を行う。B 側の fetch・閲覧は完了、次担当の受取確認は未実施。Phase B 結果は §6 の revision 4 記録。必要権限は同一 PC の Artifact Storage 読取。判定 C・C'・全 EditMode・merge は未実施で、発見 C は固定差分と凍結条件をレビューする。byte は S-9-2-byte に送り、未測定を 0 や成功にしない。停止規則は §10.7。
- 旧引継ぎ票（revision 4 凍結後、Phase B 開始時の履歴）: 次の作業は revision 4 の実装（§10.4〜§10.6 の変更と代表疎通）。読む範囲は [SKILL.md](../../.agents/skills/osm-workflow/SKILL.md) の作業ごとの読み先の Phase B の行（§0〜§5、差し戻しでは §6〜§8 も）。凍結した implementation base は `a34d482c`。implementation head 欄 `cde8872c` は B 開始時点の旧 head であり、B は実装 commit を切ったらその SHA で欄を更新する（B は実装と票を別 commit にする）。入力 snapshot は上記の Phase A snapshot（locality `local`、同一 PC の fetch と期待 packageSha256 の照合で確認）。必要な権限は非仮想化の Unity 6000.6.9f1 の実行。停止規則は §10.7。C・C'・全 EditMode の最終回帰・merge は B の範囲外で、判定必須の実行は C 担当が固定 head で行う。revision 4 の受入を縮小・拡大する判断は人間の決定とし、B から Phase A へ戻す。
- 旧引継ぎ票（revision 3 の判定 C 結果、履歴）: 判定 C は `cde8872c98c958ef175aceee11e875117a091665` に対して完了し、NO-GO。通常 Streaming filter は 252 leaf 全て Passed し、前回失敗した `S92_AC7_RepresentativeTraces` も Passed。正式測定 filter は 6 leaf を選択したが、全 leaf が formal repetition 前に allocation measurement unavailable で Failed、測定値は 0 件。凍結条件 §2/S2、§5.5〜§5.7 の「測定不能は S2 未成立」「欠測は未成立」に該当するため、GO にはしない。空 filter の全 EditMode 回帰、C'、merge は未実施で、C' は開始しない。次の再開では、実装欠陥と断定せず allocation measurement 経路の成立を確認し、同じ受入境界で正式測定と全件回帰を再実行する。C 判定 evidence の取得案内は同一 PC の `handoff-guides/s-9-2` にある。
- A3 凍結記録（revision 3 以前、履歴）: owner が 2026-12-04 に計画確認後の凍結と B 開始を承認。revision 2 は B 限定の早期疎通経路を追加、revision 3 はその実行で判明した通常 filter を変更する。受入境界は変えない。revision 3 Phase A snapshot と B 早期疎通の原記録、B の限定検証記録はローカル固定済み、受取未確認。取得案内は同一 PC の `handoff-guides/s-9-2` にあり、旧通常 XML を含む早期疎通と B 限定検証の双方を次担当に渡す。Phase B result（B4 通常 filter run）の XML・step・Unity log・observation・runner stdout/stderr は Artifact Storage にローカル固定し、B 担当が fetch と期待 hash 照合を確認した。発見 C 担当も fetch・期待 hash 照合・閲覧を確認済み。判定 C evidence は同じ取得案内から fetch・期待 hash 照合・必要な XML、step、log、observation、独立チェック記録の閲覧まで完了した。C' blind bundle は未生成（NO-GO のため停止）。
- allocation 原因探究スパイクの次担当票: `handoff-guides/s-9-2/allocation-spike-record.md`。このスパイクは判定 C の NO-GO を変更せず、正式測定・全 EditMode 回帰・C'・merge を実行しない。原結果の取得案内、期待 hash、fetch 検証結果はこの案内に分離して記録した。
- 途中修正の由来: 前 B session（Codex / OpenAI、モデル詳細は未確認）が `StreamingPolicyGuardTests.cs` に 14 行を追加後、利用上限で中断した。同 session の実行記録に適用差分と作業ツリーの blob `7b9f19c232e97c5c4921fec60183f0cbc06c3fe5` が一致し、該当 session の稼働 process は確認されなかった。元の引継ぎ commit は `6c290e673566a6f2633aeb59fa8fccd39f7d6196`、元の implementation head は `50acf5e51f3dd759340766094d641fea38728472`。この途中修正は未判定であり、発見 C・判定 C の証拠ではない。

- 引継ぎ票（Tick 境界修正）: 次担当は指摘担当による修正差分レビュー。実装 head は上記、引継ぎ commit はこの票の commit。凍結条件に合わせ move の記録と分布を Tick 0〜15 / 16〜c に揃えた。T0 と凍結通常 filter の限定 T1 は完了、原記録は同一 PC の取得案内 `handoff-guides/s-9-2/tick-boundary-phase-b.md` から取得する。ローカル固定・送信側 fetch 確認済み、受取側確認は未実施。判定 C・正式測定・全 EditMode・証拠監査・merge は未実施。PR 更新と push は依頼により待機。

- 引継ぎ票（代表列の窓記録修正）: 次担当は指摘担当による修正差分レビュー。実装 head は上記、引継ぎ commit はこの票の commit。代表3列の既存 Tick 0〜7 窓の範囲・完了・5 集計値を記録し、入力と配送予定に基づく手計算値と照合した。T0 と凍結通常 filter の限定 T1 は完了。原記録は同一 PC の取得案内 `handoff-guides/s-9-2/representative-window-phase-b.md` から取得する。ローカル固定・送信側 fetch 確認済み、受取側確認は未実施。判定 C・正式測定・全 EditMode・証拠監査・merge は未実施。PR 更新と push は依頼により待機。

## 1. 目的と対象外

- 目的: 既存の Streaming 政策の費用が候補数・Focus 数・desired 数にどう依存するかの基準値を取り、長い列を含む構造の性質を検証し、後続の政策テレメトリの検算に使える根拠を作る。
- 利用者: OSM の開発者と後続 S-9-4a の担当者。
- 対象外: Runtime の政策・API・asmdef・テレメトリ変更、最適化、実 SceneDirector・I/O・Player 性能、ゲーム予算判定、全組合せの網羅、汎用ベンチマーク基盤。測定外の配送処理を Tick の総 CPU 時間と呼ばない。
- 現況: backend・独立 oracle・件数 runner と Metrics は PR #218 / #229 / #230 で用意済み。runner は配送→oracle→P→同期 Tick→Q を取り全観測を保持する。Controller は候補を全走査して float 距離と IsLoaded を読み、desired を距離と identity で整列し、retain 外への Remove と空き枠への Add を出す。oracle は独立した double 二乗距離を使う。時間・確保は未測定。program §11 の六つの反例は今回扱う。

| UC | 利用者がいつ選ぶ入力と理由 | 機械が決めるもの |
|---|---|---|
| 基準取得 | 開発時に固定 fixture と測定環境を宣言する。変数の影響を比較するため | 候補と Focus、観測期間、件数、分布と環境情報を fixture から導出して記録 |
| 回帰確認 | 開発者が標準 suite または明示的な測定 filter を選ぶ。通常の素早い検査と測定を分けるため | 実行された case・結果・XML と測定記録を出す |
| 後続検算 | S-9-4a 担当が保存済み fixture と記録を選ぶ。対応する政策入力を再現するため | 同じ条件の観測値と独立 oracle から期待値を求める。未測定は 0 にしない |

## 2. 意思決定と受け入れ境界

問い: 候補数・Focus 数・desired 数に対する同期 Tick と模型 backend の費用曲線、及び保留・移動・境界を含む政策の構造的性質は何か。S-9-4a が政策の件数を検算できるか。

最低条件 — 不変条件:

- I1: 正遅延の模型で各 Tick の Add 保留は MaxInFlight 以下、duplicate は 0、`IsLoaded` 照会数は候補数以下、Add は空き枠を競合する未ロード desired の距離順（同距離は ordinal identity 順）で出す。違反を fixture の除外で隠さない。既存経路: `IssueAddsForDesired`、`IssueAdd` の非同期完了、backend の pending と重複 counters、全候補の `IsLoaded`。即時完了 backend の性質を正遅延の上限に一般化しない。照会数の上限は現行方式の回帰 guard であり、将来の索引化を禁じる契約ではない。
- I2: 停止後の B4 条件成立域では期限内に収束し、収束後の窓で retain 外 resident と保留が残らない。短い往復・複数 Focus・遠方 resident を含む。既存経路: `IssueRemovesOutsideRetain`、Add/Remove の in-flight と配送、Metrics の P/Q と window。配送後も残る状態を確認する。
- I3: 計測と検算で政策の入力を変えず、記録 decorator は要求を変更せず転送し、未完成 run や未計測を成功・0 と扱わない。既存経路: runner の snapshot、backend の `AdvanceTick`、要求のカウンタ、oracle と Metrics。計測経路は runner と異なるため同じ fixture で発行集合・配送と最終集合を比較する。非記録 run の要求順は観測不能であり同値を主張しない。

最低条件 — 成立条件:

- S1: 独立 oracle と手計算可能な反例で件数の定義を確かめ、短い列で少なくとも program §11 の 6 反例を既定 suite に追加する。長い列は短い複数区間の繰返しを含め、全区間を判定する。長さは fixture ごとに固定し、10,000 候補 × 5,000 Tick の raw 全保持は要求しない。
- S2: Editor Mono の同期 `controller.Tick`（模型 backend の呼出しを含む）の時間・実行 thread の確保と IsLoaded 照会数の条件付き基準を、初回、移動中、停止後の収束中、収束後 50 Tick に分けて残し、要求あり Tick と静かな Tick も別に集計する。候補 54 / 1,000 / 10,000 で局所条件を揃え、Focus と desired はそれぞれ比較を別にする。Tick 時間と候補数で正規化した ns/候補を区別し、後者は候補単体の独立費用とは呼ばない。Unity 版、package lock hash、機械、backend、設定、入力、warm-up、反復、区間の標本数と分布、要求数を記録する。時間や 0 byte は合否の閾値にしない。
- S3: S-9-4a が照合できるよう、入力・tick 番号・P/Q の意味・独立 oracle の desired / retain と resident / pending / 発行の数、backlog、発行待ち、初回ロード待ち、stale completion、cancel 後残留を既存 Metrics の定義どおり保存する。時間の測定区間に oracle・snapshot・記録処理を含めない。

S3 の検算用には短い代表列として、(a) 枠が満杯で A が desired に残り続け、後に発行・配送される、(b) 既ロード A が desired 外・retain 内に留まる、(c) retain 外へ移動後に Add が配送され、その後 retain に再入して Remove される、の 3 列を作る。各 Tick の入力、oracle の desired / retain の ID、P/Q の loaded・pending Add / Remove の ID、要求と配送の kind・ID・順序、待ちの区間・stale と再入・窓の値を記録し、手計算による期待と照合する。継続中・未完了と確定 0 を別に表す。同じ件数でも待つ ID を入れ替えた列では待ちの期待値が変わることを確認する。例 (c) は A の中心 0、半径 1 / 2、MaxInFlight 1、Add 遅延 2・Remove 遅延 4、Focus を Tick 0 に 0、Tick 1〜2 に 100、Tick 3 以後に 0 とする。Tick 0 に Add、1 に Remove、2 に retain 外で Add 配送、3 に retain 再入、5 に Remove 配送を期待し、stale 1・再入 1・未ロードまで 3 Tick と独立に照合する。全 workload の raw 全件を永続化する仕組みは作らない。

受け入れ条件:

1. I1: P/Q と配送を検算し、全 Tick で `Q.Calls − P.Calls ≤ 候補数`、Add 保留上限・duplicate・距離順を検査する。照会数は snapshot の Peek によって増やさない。正遅延・正常模型では、P の eligible = oracle desired − P.loaded − P.pendingAdd − P.pendingRemove を距離・ordinal で並べ、先頭 `min(eligible数, MaxInFlight − P.pendingAdd数)` 件を期待する。trace run は各 Tick を `BeginTick` / `EndTick` 相当で区切った `Observation` の要求列から、同 Tick の Add identity 列と完全一致し priority が 0 から連番であることを検査する。単なる列の整列判定や未発行の近距離との比較では代用しない。空き 1 で同距離 A/B の B だけを発行、空き 2 で近い A を飛ばし B/C を発行、空きがあるのに全件未発行、逆順、priority 不正、二重照会、duplicate は各負例として検出し、正常 prefix・枠満杯の空列・eligible 空の空列は成功とする。境界内外と同距離を個別に試す。
2. I2: retain-only の帯では desired 外でも retain 内の resident を残し、retain 外で配送された Add を stale completion と数える既存定義に従う。既にロード済みの resident が retain の外に出る事は別の `retain 外 resident` として窓で数え、stale completion と混同しない。収束は停止以降、P で desired ⊆ resident ⊆ retain かつ Add / Remove 保留が 0 で、同じ Tick の発行が 0 の最初の Tick。収束後 50 Tick の窓を明示し、窓不足は未成立。B4 `D + ceil(need/M) * A`（D=max(A,R)）の成立前提は benchmark 定義 §5.4 を適用、停止時 need は desired の未ロードまたは Remove 保留。前提が満たせない fixture は B4 の合格に数えず別に報告する。
3. I2: Add 遅延より短い往復、別 Focus の始点と重なる teleport、desired が枠の数十倍の排出全区間、候補が多い時の遠方 resident の回収、境界・同距離をそれぞれ検査。遠方 resident は初期状態で注入せず、同じ runner で先に Add を配送してから移動させて回収を確かめる。短い人工列の期待は実装を呼ばず fixture の座標・配送予定から導く。長い列は tail まで検査し、途中の停止区間で残留し最後だけ回復した負例も落ちること。
4. I1/I2: oracle の double と Controller の float の比較域は、測定前に入力座標と距離・半径・競合する距離の差から独立に判定し、float 丸めを考慮した一致の根拠を残す。単なる同じ式の再実装や任意の許容差だけを一致の証明としない。実 Controller の発行集合も独立 oracle と照合し、根拠がない境界は曖昧と分類し B4 の合格に数えない。境界専用反例は実際の float の期待と double の差を別に記録する。
5. I3/S2: 時間と確保を取る run は、時計・確保の読みと Tick の間に観測・ログ・集合複製を置かず、前後の同一 thread の差分を取る。配送とその継続は外。warm-up 後に新規 fixture を反復し、冷開始と定常を分ける。計測器の空区間を併記し、測定限界に近い結果を記す。模型受付の確保を含む。測定不能な値は理由付き未測定で S2 未成立。
6. S2: 少なくとも候補数 3 水準、Focus 数 1 対複数、desired 数の疎密、移動・停止を比較。候補数比較では近傍配置・経路・desired / retain を一致させ、遠方候補のみを足す。比較が成立しない反復は値ごと報告し比較から除く理由を記す。中央値・p95・p99・最大、標本・反復数、要求数を区間別に示し、小標本は明示。繰返しのばらつき以下の差を傾向として断言しない。
7. I3/S3: 同一入力で記録有無の request identity・kind の集合と配送列・配送後集合が一致し、別の記録反復で取得した順序が独立の期待に一致する。oracle の手計算例で desired / retain と P/Q を照合し、後続に観測時点と対応を残す。漏れた記録・不正入力は失敗で、0 として埋めない。

測定 fixture の初期仕様: identity はゼロ埋め 5 桁の連番、体積中心は先頭 54 件を `(4*(i-27),0,0)`、以降は `(10000+4*(i-54),0,0)`、i は 0 始まり。残りの volume サイズは全件同一。候補 54 / 1,000 / 10,000 の比較では同一の先頭 54 件と経路を使い、遠方の追加候補は全 Tick の全 Focus の retain 外と確認する。基準は Focus `(0,0,0)`、load / unload 半径 12.5 / 20.5、MaxInFlight 4、Add / Remove 遅延 2 / 3 Tick。Focus 数の対照は同じ位置の第 2 Focus を追加し desired / retain 不変を確認、別位置の複数 Focus は構造 fixture で扱う。desired の対照は半径 40.5 / 48.5 とする。移動対照は Focus が Tick 0〜16 で x=0〜16 を取り、Tick 0 は初期位置、Tick 1〜16 は1ずつ移動、Tick 16を停止位置 x=16 での最初の固定入力 `s=16` とする。Tick 17 以降も x=16。各条件は別の warm-up 反復の後に新しい backend / Controller で5反復し、各反復1 run の Tick 0〜159 を実行する。収束 Tick `c` と窓 `[c+1,c+50]` は同じ run 内で確認し、`c <= 109` を満たさなければ未成立。冷開始は JIT warm-up 後の新 fixture の Tick 0、process 初回 JIT は対象外。時間比較は run と区間ごとの値・ばらつきを残す。境界と同距離の特別 fixture はこの曲線の比較と切り離す。

測定結果は `TestContext.Out` の機械可読な1行1recordとして出し、XML output と raw log を同じ evidence に保存する。条件開始・完了と期待件数を出し、完了欠落・件数不一致は未成立。条件 ID・run ID・反復・Tick・区間・対象版・経過時間・要求数・照会数、条件 manifest と区間集計を区別する。byte field は marker 以外出さない。各 run の開始/完了、Tick 0〜159 の一意性、必須集計、XML leaf を独立に照合する。停止後の収束 Tick `c` と窓 `[c+1,c+50]` は同じ run の全160 Tickから求め、計時区間外で Metrics を計算する。計時 run は decorator なしとし、Tick の前後で読む `IsLoadedCallCount` 差分、配送、状態は計時区間外で保持する。要求列の identity/kind/priority は decorator を用いる別 trace run の Tick-scoped record で検査する。trace run と計時 run の per-Tick 照会・要求数・配送・P/Q 状態が一致しなければその条件の比較は未成立とする。初回ロード・移動・停止後収束・収束後50 Tickは重複しないよう、静止 fixture は Tick 0〜c を初回ロード、移動 fixture は Tick 0〜15を移動、Tick 16〜cを停止後収束、いずれも c+1〜c+50を静穏とする。区間の状態は `not-applicable`（設計上存在しない）、`measured`、`missing`（本来必要な記録の欠落）を区別する。`not-applicable` は0標本で分位数なし、`missing` は未成立とする。分位数は nearest-rank、標本数と p99 が最大と一致する小標本を明記する。全 Tick・要求あり Tick・静かな Tick（要求も直前配送も0）の時間分布も別に出す。

長い構造列は単一 runner で少なくとも 500 Tick、1,000 候補以下とする。fixture は停止 Tick s、次の移動の開始 Tick n を各回に宣言する。各回について初期 Tick 0 から n−1 までの prefix を Metrics に渡し、返る収束経過 Tick に s を足して絶対 Tick c を得て、同じ prefix を `[c+1,c+50]` で再度測る。各 B4 対象区間は s から少なくとも上界の末まで Focus が固定され、その間の条件から導いた上界を検査する。上界が経過する前に移動する区間は別分類し、B4 成功にも失敗にも数えない。B4 対象区間では c が無い、c−s が上界超過、窓の末が n−1 を超える、または窓の残留・保留・要求が非 0 なら、その停止の検査は失敗。全 Tick の I1 はその区分によらず検査する。途中の窓だけ残留し最終窓は正常な負例で途中の失敗を検出する。

runner は全候補距離辞書を毎 Tick 保持するため、件数検証の 1 反復は候補数×Tick 数を最大 2,000,000 とする。測定反復は全条件を Tick 0〜159 の 160 Tick に固定する。10,000 候補も別の連続 runner で同じ 160 Tick（1,600,000 候補・Tick）を収集し、測定反復と全区間の発行集合・配送列・P/Q 状態を照合する。比較の snapshot と記録は同期 Tick の計時・確保区間外で行い、測定環境への影響を manifest に明記する。160 Tick に必要な収束と窓が収まらない、あるいはこの保持量で実行できない場合は未成立とし A に返す。保持量の実機上の成立は未確認であり、B の限定疎通で先に確かめ、Phase C の固定 head で正式に確認する。区間を分けた別 run を連続列と偽らない。

収束の成立域の確認は測定結果とは別反復で行う。B4 は少なくとも基準・移動・desired 過多の各 fixture で適用可能で、各結果が上界以内であることを必須とする。成立域の不一致を事後に適用除外として隠さない。測定 fixture が独立 oracle と一致しない場合は fixture の前提不成立として S2 未成立とし、A に戻す。

計測は確保読取→時刻読取→Tick→時刻読取→確保読取の順で行う。`GC.GetAllocatedBytesForCurrentThread` の既存 Editor test の使用実績はあるが、今回の thread・分解能・pool warm-up と出力経路は未検証。GC collection count の前後差は測定区間外で読み、発生 Tick を除外しない。空区間と同程度の値は分解不能とし、時間の特性値として報告するが差を主張しない。各反復の中央値の最小〜最大をばらつきとして示し、比較対象の範囲が重なる場合は方向を断言しない。欠測、全必須反復が揃わない、必要な区間が空、比較用の条件が一致しない場合は S2 未成立。静止 fixture の移動区間のように存在しない区間は対象外である。

測定ケースの正本は `scale54`・`scale1000`・`scale10000`・`focus2`・`dense`・`move` の 6 条件、各 5 反復、各 160 Tick（計 4,800 Tick）。最初の 3 条件は基準設定の候補数だけが異なり、他の 3 条件は `scale54` に対し Focus 数・半径・移動をそれぞれ一つだけ変える。測定前の独立な座標検算では静止基準の desired 7 / retain 11、dense は desired 21 / retain 25、同位置 Focus の追加では集合不変であることを確認する。これは fixture の確認であり Controller の実測・収束の証拠ではない。

### Phase C が正例と負例を区別する条件

| 観点 | 正例が満たす期待 | 不正を作った場合に失敗する条件 |
|---|---|---|
| guard | 上の eligible prefix・優先度・照会上限を満たす列、枠満杯の空列 | 近い候補や同距離の先頭の省略、空き枠での未発行、逆順、priority 不正、候補数+1 照会、duplicate をそれぞれ検出 |
| 収束と窓 | 指定停止ごとの c が上界以内、完全な 50 Tick 窓の全値が 0 | 終端 1 Tick 欠落、上界+1 の収束、途中の窓だけ残留・保留・要求が非 0 の各列を検出 |
| 数値と Metrics | 固定 fixture の算術に根拠があり、短い代表列で独立期待に一致 | 境界の不一致・曖昧さを成功にしない。desired を retain の代わりに使う誤り、待つ ID の入替、stale 再入の欠落を検出 |
| 集計と記録 | `[1,2,3,4,5]` の nearest-rank 中央値 3・p95 5・p99 5、毎 Tick 2 byte の 5 Hz 換算 10 byte/s。6 条件×5 反復×160 Tick の一意な記録 | 区間・分位数・単位の誤り、重複 Tick、欠番、終了 record 欠落、予定外の条件、NaN・負の時間や負の確保を検出。0 標本を 0 分位数にしない |
| 実行と証拠 | 固定 head の必須 case が実際に実行され、正常終了し、生 XML と記録が揃う | 0 件、Skipped / Inconclusive、必要 case の欠落、記録と test の対象・条件の不一致、異常終了・強制停止は GO にしない |

負例は、不正入力・異常な記録を合否判定の単位へ与え「拒否・不成立になった」ことを assert する正常な test である。意図的に失敗する Unity test を含めて suite を失敗させるのではない。正例も同じ判定経路で受理する。判定 C は test の Passed だけを根拠にせず、固定条件と上表を元に XML の case 名・実行結果、記録の条件・反復・Tick の集合と完了数、代表列の期待値を照合する。失敗・欠測をゼロ埋めしない。測定値自体が大きいことや正常な stale completion を違反として扱わない。

後続: 実観測モデルの値と wire/DebugStudio は S-9-4a、SceneDirector 層は契機成立時の S-9-3、Player とゲーム評価は S-9-5/6 と W-8、改善判断は S-9-7。測定領域外・重い payload には一般化しない。

分割判断: 件数の正しさと時間の測定は異なる責務だが同じ固定 fixture と模型が後続検算に必要で、先に独立 fixture を検証してから測定を実行できる。ファイルと test を分けた 1 スライスにする。実装の見積りが大きくなり目的を保ったまま独立して完了できる分割が必要なら A へ戻す。

GO: I1〜I3 と S1〜S3 の全証拠が揃い AC1〜7 に違反なし。NO-GO: 違反、必須測定・window・検証の欠落、結果の信頼性不成立。原因不明は成功にしない。凍結済み条件、責務、公開面や依存の変更が必要なら Phase A を再開する。例外承認・決定記録: なし。人間の価値判断を要する未決事項: なし。

制約: Unity 側 C# は `#nullable enable`、record 禁止、asmdef 追加なし、時間待ちに Task.Delay / Thread.Sleep 禁止。Runtime の hook は追加しない。`AdvanceTick` に配送と継続が入る。Unitask Tracker off、lock hash を記録。0 byte は目標であり成立条件ではない。測定値を backend 差分で引き算して Controller 単独の p99 と呼ばない。

## 3. 責務マップ

すべて `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/`、既存 test asmdef・namespace・internal。入力は fixture と Runtime の既存公開面、出力は test 結果と記録。所有者は各 test の一反復、終了時に破棄。Unity Object や AssetOwner の所有なし。

| 対象 | 現在の非空行 / 増分見込み | 責務と変更理由・test 境界 |
|---|---|---|
| 新規 fixture / guard test | 0 / 約 300–450 | 固定配置・移動と 6 反例、独立期待と負例。実 Controller + 模型の test、Editor I/O を持たない |
| 新規 measurement test | 0 / 約 250–400 | 計測 orchestration・区間集計・記録。測定区間は Tick のみ、集計の純粋な test を分離。永続化は test 結果の出力のみ |
| 新規 test-only backend decorator | 0 / 約 100–150 | 模型への要求 identity・kind・priority を別反復で順序どおり記録し、そのまま転送。所有者は test の一反復、寿命は backend と同じ。転送値と完了 task を変えず、同一入力の非装着反復と発行集合・配送・最終状態を比較する。順序の逆転と同距離 tie の負例で記録・判定を検証。計時反復には装着しない |
| MetricsTests / RunnerTests | 348 / +60、302 / +60 | retain-only と window の手書き列、runner と独立期待の対照。既存と同じ変更理由で共置 |
| Runner | 73 / 約 +20–40 | 現在は内部で模型を構築して直接 Controller に渡すため、test-only の差替口を追加する。runner が元の模型を引き続き所有し P/Q・配送を読み、Controller には必要時だけ同じ模型へ転送する decorator を渡す。既定の constructor と既存 test の動作は変えず、記録あり／なしの同入力比較で検証。公開 Runtime API は変えない |
| Metrics / Oracle / backend | 241 / +0、48 / +0、352 / +0 | 既存の独立計数・集合計算・模型。欠陥や新たな責務が必要なら B は A に戻す |

測定と構造判定は独立に変わるため分離。500 行・3 責務・50% 増の警報は実装時に実測して再評価し、行数だけを目的に分割しない。UnityEngine の Vector3 があるため純 .NET 独立実行は主張しない。

## 4. 実装計画

1. 独立 oracle と手書きの反例、負例で件数を検証。2. 要求順 decorator を既存 backend の外側に置き、6 構造 fixture と短い区間からなる長い列を追加。3. 測定専用の実行と集計を分け、同入力の記録有無で発行集合・配送・最終状態を比べる。無記録 run では順序を観測できないため順序の一致は主張せず、順序は独立した記録反復と仕様の期待で判定する。4. 結果と manifest を保存する。

測定ルートで backend の受付に伴う確保、時計解像度、cold/warm と配送区間を区別する。Runtime の変更、assembly 依存追加、モデルの新しい能力、受入境界変更が必要なら A に戻す。1 万候補の 160 Tick 件数 run と窓が成立しなければ A に戻す。別 run の断片をつないで連続 run の証拠とはしない。

## 5. テストとレビュー計画

- 単体: oracle の retain 境界、P/Q の独立期待、集計器の固定配列、欠測と負例。実 Controller の要求と収束を test-only backend で検査。
- 必須 case の固定名: 既定 suite に `S92_AC1_OrderAndPending`、`S92_AC2_RetainAndConvergence`、`S92_AC3_ShortRoundTrip`、`S92_AC3_OverlappingFocus`、`S92_AC3_SaturatedDrain`、`S92_AC3_FarResident`、`S92_AC3_BoundaryAndTie`、`S92_AC3_LongSequence`、`S92_AC4_NumericDomain`、`S92_AC7_Observation` と、それぞれの該当負例、`S92_Aggregation` を置く。明示測定は `S92_AC5_6_Measurement`。test case parameter 展開の実際の XML leaf 名と件数は B で記録し C が上記の全名の存在と各条件の実行を照合する。0 件・欠番を合格としない。
- 差し戻し中の起点 filter: `S92_`（発見 C が目的に応じて変更可）。判定必須: 通常 Streaming の filter は `^(?:OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingBenchmarkBackendTests|OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingBenchmarkMetricsTests|OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingBenchmarkRunnerTests|OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingPolicyGuardTests|OneStarMaker\.Tests\.Streaming\.CameraFocusProviderTests|OneStarMaker\.Tests\.Streaming\.CameraStreamingFocusAdapterTests|OneStarMaker\.Tests\.Streaming\.SceneVolumeQueryTests|OneStarMaker\.Tests\.Streaming\.StreamingCandidateSetTests|OneStarMaker\.Tests\.Streaming\.StreamingIntegrationTests|OneStarMaker\.Tests\.Streaming\.WorldStreamingControllerMultiFocusTests|OneStarMaker\.Tests\.Streaming\.WorldStreamingControllerTests|OneStarMaker\.Tests\.Streaming\.CellCompanionPolicyTests|OneStarMaker\.Tests\.Streaming\.IssuedSceneOperationRegistryTests|OneStarMaker\.Tests\.Streaming\.MajorEventDriverTests|OneStarMaker\.Tests\.Streaming\.PlayerWorldReadySequenceTests|OneStarMaker\.Tests\.Streaming\.SceneTerminalTrackerTests|OneStarMaker\.Tests\.Streaming\.SeasonCandidateSelectionTests|OneStarMaker\.Tests\.Streaming\.SessionCellCompanionLoadDriverTests|OneStarMaker\.Tests\.Streaming\.SessionSeasonControllerTests|OneStarMaker\.Tests\.Streaming\.SessionWorldStreamingDriverTests|OneStarMaker\.Tests\.Streaming\.WorldCellCatalogTests|OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingPolicyMeasurementTests\.S92_Aggregation)$` を使い、明示測定 fixture は `S92_AC5_6_Measurement(?!Smoke)` の別 filter で実行する。namespace 全体の filter は `[Explicit]` にも一致すると測定が走りうるため使わない。XML から通常 run に測定の Explicit leaf が含まれず、別 run に測定 fixture の全条件が含まれることを確認する。必要 case の名前・件数・Passed を照合し、必要 case の 0 件・Skipped・Inconclusive を成功としない。step、XML、Unity log、stdout、対象 SHA、測定記録を同じ run に保全。判定候補 head で実施する。
- 全 EditMode の適用除外案: test-only で Runtime に変更がなく、Streaming 既存 test と新規 guard・測定を全て実行するため。周辺 asmdef・fixture cleanup を差分と同 process の後続 test で確認する。変更範囲が広がれば再検討。無関係 VFX 25 inconclusive の過去の受容を今回の合格根拠に流用しない。
- 検証経路: Phase C の実行担当が対象 checkout の Editor 非占有を確認し、`tools/Harness/README.md` の native stall 停止規則を読んで標準 runner を使う。各 fixture から保存された入力・各区間の記録と XML を C/C' に渡し、判定担当が AC と対応付ける。自然終了と process exit を確認し、強制停止を合格に使わない。
- 未知経路: 通常 filter の fixture 完全名 OR が Unity の testFilter で意図どおり選別できるか、`[Explicit]` を完全名 filter で実行し必要 case・記録を取得できるか、確保 API の分解能、measurement output と 160 Tick の独立 runner を取得できるかは未確認。初回は §5 の B 限定疎通で確認し、Phase C の実行担当が固定 head で正式に全条件を取得する。XML に通常 filter から測定が除外されない・必要 case が欠ける場合、別の成立する filter で再実行し、選択集合を検証する。要求範囲や判定が変わる場合は A に戻す。既存 Harness は Explicit の部分一致例を確認済みだが本 fixture は未検証。
- 高コスト証拠: なし（Player・人間操作・外部サービスなし）。判定 C の照合 script: なし。判定は XML と記録を受入条件・固定 fixture から独立に照合し、test 自体が出した成功文字列だけに依拠しない。
- 機械検査: docs-audit、contract-audit、git diff --check。人間による目視条件なし。
- A0/A1 主担当: Codex / GPT-6 / OpenAI。C' は A/B/C に不参加の別担当を予約し、独立性を選定時に記録する。

### Phase B 早期疎通の限定経路（revision 2 A3）

B で `tools/run-tests.ps1 -ObserveUnity -OutputRoot <専用の新規出力先> -Filter <filter>` を用い EditMode を実行する。project の Editor 非占有と native stall 停止規則を事前確認し、通常の生 step・XML・Unity log を保存し、呼出側で stdout を同じ出力先に保存する。process handle の signal と実 exit 0 を確認する。対象はこの節に列挙した 3 つの filter のみ。初回疎通であり、C の正式証拠に転用しない。

1. 通常 filter `^(?:OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingBenchmarkBackendTests|OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingBenchmarkMetricsTests|OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingBenchmarkRunnerTests|OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingPolicyGuardTests|OneStarMaker\.Tests\.Streaming\.CameraFocusProviderTests|OneStarMaker\.Tests\.Streaming\.CameraStreamingFocusAdapterTests|OneStarMaker\.Tests\.Streaming\.SceneVolumeQueryTests|OneStarMaker\.Tests\.Streaming\.StreamingCandidateSetTests|OneStarMaker\.Tests\.Streaming\.StreamingIntegrationTests|OneStarMaker\.Tests\.Streaming\.WorldStreamingControllerMultiFocusTests|OneStarMaker\.Tests\.Streaming\.WorldStreamingControllerTests|OneStarMaker\.Tests\.Streaming\.CellCompanionPolicyTests|OneStarMaker\.Tests\.Streaming\.IssuedSceneOperationRegistryTests|OneStarMaker\.Tests\.Streaming\.MajorEventDriverTests|OneStarMaker\.Tests\.Streaming\.PlayerWorldReadySequenceTests|OneStarMaker\.Tests\.Streaming\.SceneTerminalTrackerTests|OneStarMaker\.Tests\.Streaming\.SeasonCandidateSelectionTests|OneStarMaker\.Tests\.Streaming\.SessionCellCompanionLoadDriverTests|OneStarMaker\.Tests\.Streaming\.SessionSeasonControllerTests|OneStarMaker\.Tests\.Streaming\.SessionWorldStreamingDriverTests|OneStarMaker\.Tests\.Streaming\.WorldCellCatalogTests|OneStarMaker\.Tests\.Streaming\.Benchmark\.StreamingPolicyMeasurementTests\.S92_Aggregation)$` は既存 Streaming test と B が追加する通常 test を選ぶ。測定の Explicit leaf を除き、既存 runner の少なくとも 1 leaf と実装済みの S92 通常 leaf を含むかを調べる限定確認とし、期待した leaf の欠落・Skipped・Inconclusive・失敗・異常終了は疎通失敗。全通常 case の網羅はこの時点では未確認とする。
2. 明示 filter `S92_AC5_6_MeasurementSmoke$` は専用の非 parameterized Explicit test 1 件だけを選ぶ。早期疎通用として `scale10000` 1 反復・連続 160 Tick を対象とし、その XML leaf と TestContext.Out の開始・160 個の一意な Tick 0〜159・完了を生出力で検査する。同 fixture で 10,000 候補の別 runner が 160 観測を保持し、oracle、P/Q と配送・発行を照合し窓を検査する。専用 test は正式測定と同じ計時・記録・TestContext.Out の実装を使う。正式 6 条件×5 反復とは区別し、通常 filter と C の正式測定 filter の双方から除外する。
3. 正式測定 fixture は parameter ごとに固定 leaf 名を与え、`S92_AC5_6_Measurement_scale54$` で正式 scale54 の 1 leaf・5 反復を実行して XML と記録を検査する。この限定 filter で正式 leaf の選択と出力を確認し、C の全条件 filter の Unity 上の選択集合は未確認のまま C で検査する。
4. 測定記録の照合は固定期待を独立に生成し、生 XML と出力の照合器を実出力と合成された正負例に使い、正常 record を受理し、欠番・重複・完了欠落・予定外 Tick を拒否することを確かめる。出力経路と test 選択の判定は XML と raw output を独立に読み、自己申告だけを根拠にしない。欠測・資源不足・窓不成立は成功にせず A に戻す。標準 runner から得られない出力の代替や対象拡張は実行せず A に戻す。

### revision 3: 通常 filter の経路見直し

revision 2 の B 限定 run では通常 filter で Unity が測定 fixture の 7 Explicit leaf を Skipped で XML に含め、observation と XML の label が不一致で step failed。252 Passed は通過した leaf の事実であり run の合格ではない。上記の通常 filter は実測 XML の通常 fixture 21 件の完全名と測定 fixture 内の通常 `S92_Aggregation` だけの完全 leaf 名を OR 結合し、fixture 親と leaf を明示する。上記 regex は B 疎通と C の通常 filter として固定する。期待は必須通常 case 全件 Passed、測定 Explicit 0 leaf、Skipped/Inconclusive 0、XML と observation 一致・process 自然終了。実際にこの選択が成立するか未確認。独立の期待集合は旧 run の 252 Passed leaf の原 XML を基点にし、対象 head までの追加・変更・削除 test を source と照合して構築する。新 run の XML の通常 leaf と期待を完全一致で照合し、未分類・漏れ・追加・0 件を合格にしない。C の最終 head でもこの照合を更新し、filter が省いた fixture を新 run XML だけで検出したとは主張しない。Unity の filter が fixture 親を展開しない、あるいは aggregation 選択時に兄弟の Explicit が入る場合は未成立として A に戻す。実装後に新しい通常 fixture が必要ならこの固定一覧の改訂に A に戻す。正式測定 filter は別 run のまま。受入条件や C の証拠要求は変更しない。

### 5.1 A2 の独立レビューと A3 の採否

- 目的レビュー: Codex / GPT 系 / OpenAI（具体モデル名不明）。目的と利用者の原文だけを渡し、ファイルを読まずに評価。入力 SHA-256 `9c647002b287ed4d1094e8c041aa5122d4908a92258feaf53368ef7635adb4be`。軸の独立比較、入力・環境・ばらつき、長い列の実際の検査、独立な検算、利用者の手入力を増やさない事を採用し §1・§2・§5 に反映。交互作用の全面網羅と raw 永続基盤は費用に比べ当面の問いを超えるため採らず、説明不能な差が出れば program §11 の契機で再検討。
- アーキテクチャゲート: Codex / GPT 系 / OpenAI（具体モデル名不明）。clean base `a34d482c836cc25decba2f26ab9d6985b4293a75`、A1 copy SHA-256 `fca9c00732ff952bd7137e043e8a87269ba4c76f162c829debd7d789f7eecd0a` を照合。既存 runner は要求の順序を保存しない指摘を採用し、test-only decorator の責務と記録反復を追加。stale / 収束が既存 Metrics の定義と食い違う指摘を採用し、§2 を既存定義に整合。非記録 run の順序一致は検証不能なので主張しない。
- 測定と合否レビュー: Claude Opus 5.5 / Anthropic。同じ base と同じ A1 copy を閲覧し、他レビュー未閲覧。最初の試行は固定 copy への権限不足で未実施、読取対象の directory を明示した 2 回目でレビュー。B1〜B3 は上記と同じ理由で採用。M1 は runner の入力先頭条件と memory の指摘を採用し、連続列を小さい候補数、10,000 候補は時間経路と短い件数 run に分ける。M2 は float 領域の独立根拠と曖昧分類を採用するが、任意の 1e-5 だけでは保証できないため固定閾値案は不採用。M3/M4 は区間と確保分類、二段階の窓を採用。M5/M6 は失敗・未測定と統計、GC・warm-up の定義を採用するが、空区間費用の任意閾値を GO 条件にせず分解能の限界として示す。M7 は同位置 Focus で他条件を固定。M8 は必須名・記録完了と件数を明記。m1/m2/m4 は採用、m3 は集合の検査に加え順序を直接守る test-only decorator を採用。m5 は担当とモデルの記録が workflow の HANDOFF 必須項目であり、program の担当割当を追加するものではないため不採用。
- 外部レビュー（PR #239、revision 0 / `916d68b`）: P1〜P3 と N1 を採用。照会上限、eligible prefix の完全一致と負例、停止ごとの prefix と窓、ID を含む 3 つの代表列を §2 に追加。遠方 resident は同一 runner でロードしてから移動。長い列を分割 run にする案は採らない。
- Phase C 経路の追加点検（revision 0、Codex / GPT 系 / OpenAI、独立担当。具体モデル名不明）: 数だけでは ID ごとの待ちと stale を再計算できない点を採用し、短い代表列は ID・要求・配送を保存する。全 workload の raw 保存は program §11 の不採用判断を維持する。1 万候補の先頭 100 Tick 以後は独立 oracle の確認経路が明記されない点を受け、測定と独立 run とも 160 Tick に変更。1,600,000 候補・Tick の保持が実環境で成立するかは未検証。主担当の追加確認で、runner は decorator を注入できないこと、広い namespace filter が Explicit 測定も選択しうることを確認し、test-only の差替口と filter の選別検証を計画した。期待 fixture の座標は独立な小計算で 54 / 1,000 / 10,000 候補とも基準 desired 7 / retain 11、dense 21 / 25 と一致。Unity と Controller の実行は行っていない。
- revision 1 の再点検（同じ独立担当、作業中 copy）: 通常 filter の backslash が二重で必要 case に一致しない指摘を採用し、一重に修正。通常 case に一致し測定 case を除外することを .NET 正規表現で確認。Unity の testFilter と 160 Tick の資源成立は未確認。
- revision 2 の追加経路レビュー: 同一系列の別担当 / Codex / OpenAI。clean base `f3ab49ed270cf2a2d69b9f83d985e9a4abaf8b48` と固定 copy SHA-256 `005d51b2840132d4c81a2607c65c8347bd07026a408233774028fe77f27b248d` を照合。正式測定との共有経路・正式 leaf の疎通・B/C 記述の整合・通常 filter の確認範囲を採用。修正 copy SHA-256 `6bdf594ea5d034a473739f94357b62900d0bfb164fbf55e315fb8a39b563bdc2` の再点検で追加 blocker なし。同一系列の独立性制約あり。目的・利用者・受入境界は不変のため目的レビューと元の architecture gate は再実施しない。正式全条件 filter の Unity 実行と選択集合は未確認で C に残る。
- revision 3 の差分レビュー: 同一系列の別担当 / Codex / OpenAI。clean base `d34c29218b5de9e2c3278193b3494ab88d9ce97c` と固定 copy SHA-256 `11955379e2ddddff03ebd3a9799209ca36ba4abf39b965e8d8979b1bfea26c2b` を照合。通常 fixture の漏れを新 XML のみでは検出できない指摘と aggregation leaf を除外対象に混ぜない指摘を採用。修正 copy SHA-256 `1651103aaa880f1c1e18f404cee049651c354c4ceadd54754fbbe41bacf61580` を再点検し blocker なし。同一系列の独立性制約あり。目的・利用者・受入境界は不変であり目的レビュー・architecture gate は再実施しない。Unity 上の選択は未確認。
- A3 統合: Codex / OpenAI。PR #239 の owner 外部再レビューは revision 1 を支持。owner の今回の指示に従い限定疎通経路を追加し、上記の固定版再レビューを反映して revision 2 を凍結した。revision 3 の経路変更は受入境界を変えず、owner の今回の凍結・B 開始の承認と上記差分レビューに基づき凍結する。Phase A のレビューは実装・測定の証拠ではない。

## 6. Phase B 実装結果

- 代表列の窓記録差し戻し修正: Tick 0〜7、complete の集計 (outside, pendingAdd, pendingRemove, adds, removes) は slot-wait (0,4,0,2,0)、retain-only (0,2,0,1,0)、stale-reentry (1,4,4,2,1)。各値は fixture の入力・配送と要求から手計算し照合。contract audit 0 errors、docs audit 0 errors（既存警告 2）、offline .NET 118 Passed、diff check 成功。凍結通常 filter 252 Passed、failed / inconclusive / skipped 0、測定 Explicit なし。Unity および runner 自然終了・exit 0。正式測定・全回帰・判定 C は行っていない。

- Tick 境界の差し戻し修正: move の分布と Tick 記録を共通判定で 0〜15 moving、16〜c converging とし、c=16 の収束 1 標本と c=30 の区間・50 Tick 窓を検査。contract audit 0 errors、docs audit 0 errors（既存警告 2）、offline .NET 5 suite 成功、diff check 成功。凍結通常 filter は 252 Passed、failed / inconclusive / skipped 0、測定 Explicit なし。Unity および runner 自然終了・exit 0。先行する単一 leaf run も 1 Passed だが凍結 T1 と数えない。正式測定・全回帰・判定 C は行っていない。

### revision 4 Phase B（2026-12-05）

- 実装: test-only Runner の同期 Controller Tick に Stopwatch の区間を設け、計時 run の P/Q・配送と Metrics を用いて各 run の収束・窓を判定。各条件5回の計時 run と反復1に対応する1回の trace run を分け、要求 prefix・priority と P/Q・配送・照会を照合する。byte 計測 API・値・分布を除き `byteAllocation=deferred-to-S-9-2-byte` を出力する。時間・照会の不正・欠測と byte 数値欄の負例、時計の正の対照を既存 aggregation leaf に置いた。Runtime・asmdef・recorder の変更なし。
- 限定確認: 10,000 候補 smoke は1 leaf Passed、時間 run と trace 各160 Tick の開始・一意 Tick・完了、同一 run の収束後窓を確認。正式 fixture の scale54 は1 leaf Passed、時間5×160 Tick と trace 160 Tick の開始・一意 Tick・完了を確認。通常 Streaming filter は252/252 Passed、旧 B4 の leaf 名集合と一致、skip/inconclusive 0。いずれも observation complete、Unity と runner は自然終了・exit 0。これは B の限定確認であり、正式6条件測定を代替しない。contract-audit は errors 0 / warnings 0。
- 原記録はローカル固定（未昇格）。B が別 fetch で期待 hash と全 entry を照合し、結果の要約と audit を閲覧した。取得案内は同一 PC の `handoff-guides/s-9-2/revision4-phase-b.md`。次担当の fetch と閲覧は未確認。凍結 Phase A snapshot は同じ場所の `phase-a-revision4.md`。
- 未実施: 発見 C、判定 C の正式6条件×5反復・独立照合・全 EditMode、C'、merge。byte 計測は後続 S-9-2-byte。動作確認: 対象なし（test-only）。


- 実装担当: Codex / OpenAI。test-only recorder と runner の差替口、発行 prefix と priority・duplicate・照会上限、反例・長列の各停止窓、測定および機械可読出力を追加。代表 3 列は各 Tick の手期待、記録した要求・配送と ID ごとの区間を残す。float と double の境界差は曖昧として B4 の成功に含めない。
- B 限定疎通: 旧通常 run は 252 Passed だが Explicit 7 Skipped と observation label 不一致で失敗。revision 3 の固定 filter は 252 Passed、skip / inconclusive 0、測定 leaf 0、旧 XML の Passed 252 leaf と完全一致。実装途中の通常 run も同集合 252 Passed、observation complete、Unity / runner とも自然終了 0。最後の実装変更は測定記録の対象版追加のみで通常 test の source と選択集合は不変。旧 run 以降に新しい通常 leaf は追加していない。
- scale54 は固定 filter で最終実装 tree の 1 leaf Passed、5 反復 × 160 Tick の開始・一意 Tick・完了を XML で確認。照合器は正常例を受理し、欠番・重複・完了欠落・予定外 Tick の合成例を拒否した。Unity / runner とも自然終了 0。実行と検証の原記録はローカル固定済み、受取未確認。
- 10,000 候補 × 連続 160 Tick の smoke は実装途中の版で自然終了・原出力を確認済み。現在の実装 head に対する再実行ではなく、C の 6 条件 × 5 反復の正式測定・受入判定には使わない。最終 head の正式測定、C/C'、条件間比較の判定は未実施。
- `contract-audit.ps1` 成功、`docs-audit.ps1` エラー 0（既存警告 2 件）、`git diff --check` 成功。動作確認: 対象なし（操作・目視の条件はなく、実行時条件は C の Unity テストで確認する）。

- B の通常 S92 は旧 XML で 13 leaf、Explicit は 7 leaf（smoke を含む）。Metrics の窓条件は既存の集計責務に置き、RunnerTests の拡張予定は guard 側に置いた。実際の最終集合は判定 C が旧 XML と source の差分から独立に確認する。

- B 差し戻し4巡目（Codex / GPT-6）: 同一 PC の `normal-judgment-failed.md` 取得案内から通常 run の Evidence を fetch し、Artifact Storage の期待 package hash 検証を通して XML・step・Unity log・stdout を閲覧した。XML は 252 leaf 中 251 Passed / 1 Failed。`S92_AC7_RepresentativeTraces` の `slot-wait` が `A@0=2` を出さず、`A@3=0` だけを出した。凍結 S3 は A の Tick 0 発行から Tick 2 配送までの待ちも記録し、Tick 3 の再入を 0 と記録するため、保全修正はこの期待に合う。修正は desired を離れた発行済み Add の開始 Tick を配送まで保持し、その配送で旧 interval の待ちを記録する。
- B4 実行（Codex / OpenAI、2026-12-05）: owner の B authorized prompt に従い、ローカル Unity 6000.6.9f1 で凍結済みの通常 Streaming filter を `-ObserveUnity` と `tools/run-tests.ps1` から一度実行した。XML は 252 / 252 Passed、Skipped 0、Inconclusive 0。前回失敗した `S92_AC7_RepresentativeTraces` は Passed。前回失敗 run と今回 run の XML leaf 名集合はともに 252 件で差分なし。Unity PID は対象 project と runner の子であることを確認し、runner が保持する process handle は signal、Unity の終了コードと runner の終了コードはともに 0、強制停止なし。観測は complete、EditorSettings は変更なし。XML・step・Unity log・observation・runner stdout/stderr を Artifact Storage に stage し、別操作の fetch で期待 package hash と全 entry の検証を確認した。取得案内は同一 PC の `handoff-guides/s-9-2` に記録した。
- B4 の `contract-audit.ps1` は 918 Unity C# files、errors 0 / warnings 0。`docs-audit.ps1` は errors 0、既存 warning 2 件、`git diff --check` 成功。B の対象は通常 filter の修正確認であり、正式 6 条件測定・判定 C 必須全体・C' は未実施。動作確認: 対象なし。B は完了し、発見 C 再レビューへ渡す。受入境界は変えていない。

## 7. Phase C

- 原因調査（2026-12-05、Codex / OpenAI）: 指定された revision 4 の Phase A、B、発見 C、判定 C、単独・fixture 再実行、診断 setup failure の bundle を受取側で別 fetch し、期待 package hash と全 entry を検証、必要原記録を確認した。2 回目 setup failure の取得案内 reference は key の欠字で fetch が `unconfirmed` となったため、同じ artifactId と案内の期待 hash に一致する catalog reference で再取得し、案内を訂正した。元の全件 XML は `body failure` の stack を記録するが elapsed / alert は記録していない。
- develop 取り込み後、同じ test を一時計装して限定診断した。最初は 1/1 Passed・observation complete だが `TestContext.Progress` 出力が保存されず elapsed / alert は欠測。出力方式を変えた次の限定 run では SceneLoad alert 22.1 ms（閾値 0 ms）、1/1 Passed、observation complete、Unity と runner exit 0。保持 handle の WaitForExit に基づく runner 観測上の自然終了であり、外部停止は実施・観測していない。これらは別 run の観測で、元 failure の原因を証明せず上書きしない。source は元 SHA-256 に byte 単位で復元、Runtime / asmdef の変更なし。両記録は stage・別 fetch・全 entry 照合済み、取得案内は上記引継ぎ票。最初の事前 build は develop 後に生成 csproj が古いため停止、Unity は未起動。生成 csproj の一時調整と restore を経た build は成功し、調整は復元済み。
- 現在の問い: 閾値 0 に対し `elapsedMs > threshold` が false となる経路は存在するが元 run の elapsed は欠測で、共有状態など他の可能性を排除できない。単独成功・今回の 22.1 ms を元 failure の解消としない。formal / 全 EditMode の observation 欠測、formal 独立照合 receipt 不足、判定 C の通常 Streaming 必要集合は未解消。fixed-head の全 EditMode は既に failure を含む 1 回が存在し、無変更の全件反復は行わない。受入条件または 1 回の凍結条件の変更を要する場合は選択肢と影響を示して owner に返す。

### revision 4 判定 C 停止（2026-12-05）

- 別 session（起動指定 GPT-5.6 Luna / OpenAI）で formal と全 EditMode を実行。formal XML は6 leaf Passed、担当の集計は time 30 run / 4,800 tick、trace 6 run / 960 tick、各 start/end あり。Unity exit 0。ただし `-ObserveUnity` 未指定で observation 欠測。record の独立照合は必要な隔離環境と合成 fixture を満たした証拠を確認できず、正式成立とはしない。runner 標準出力と照合原記録も固定 bundle に含まれていない。
- 全 EditMode XML は total 3,152、Passed 3,084、Failed 1、Inconclusive 25、Skipped 42（全42は Explicit）。Unity exit 2。25 件は VFX、理由は `GraphicsDeviceType.Null`。owner はこの 25 件を受容済みだが、他の未成立条件があるため GO にしない。別途 `SceneDirectorTelemetryTests.BodyFailure_IsReplacedByExistingSpanAlertFailure` が `InvalidOperationException: body failure` で失敗し原因未確定。全 EditMode も `-ObserveUnity` 未指定で observation 欠測。終了ログだけを自然終了の根拠にしない。
- raw XML / Unity log / step の6 entry を stage、別 fetch、期待 package hash と全 entry を照合し必要結果を閲覧。取得案内は同一 PC の `handoff-guides/s-9-2/judgment-c-revision4.md`。発見 C に戻す必要、欠測を補う実行の条件、独立照合環境、runner 出力と保持 handle の終了証拠は未解決。byte は S-9-2-byte に延期したまま。判定 C 完了、C'、merge は未実施。

### revision 4 判定と A1 への差し戻し（2026-12-05）

- 凍結 §10.7 に従い、全 EditMode の failure 1 件を理由に判定 C は NO-GO。VFX 25 件の受容は他の failure を受容するものではない。単独および fixture の成功は元の failure の原因を証明せず、上書きしない。formal と全 EditMode の observation 欠測、独立照合 receipt の不足は failure と別に残す。
- 可能な原因: 既存 SceneDirector テストは SceneLoad の閾値を 0 にし、`DateTime.UtcNow` による elapsed が閾値を厳密に超える時に alert を期待する。同一 clock tick の場合は alert が出ず元の body exception が残る経路を静的に確認した。元の raw に elapsed や alert 発火の記録はなく、この事象が今回の原因とは未確定。固定 scope は Runtime API・実装変更を除外しており、時間の注入 seam の新設はその範囲外。A1 はこの failure の根因調査と範囲内の修正可能性、必要な証拠を扱う。
- 終了根拠の訂正: `run-tests.ps1` は `Wait-UnityProcess` の値を step に書き、同 helper は保持 handle の `WaitForExit` が true の時だけ exit code を読む。formal の 0、全件の 2 は保持 handle signal 後の exit 取得を示す。外部強制停止は今回観測・実行していない。下記の「保持 handle signal の独立記録なし」は明示的な別フィールドがないという意味であり、runner の source と step を合わせた終了証拠を否定しない。最新の証拠は同じ `judgment-c-revision4-updated-acquisition-guide.md` から別 fetch・全8 entry 照合と閲覧済み。
- 次の担当: A1 は元 failure を fixture 単独成功で消さず、対応または scope を変える必要を判別する。原因・欠測を解決した後にのみ、凍結条件に必要な formal / 通常 Streaming / 全 EditMode を適切な observation と生証拠で判定し、同一 head の blind C' へ渡す。merge は行わない。

### revision 4 判定停止後の限定調査（2026-12-05）

- 全 EditMode で失敗した SceneDirector テストは、同一 implementation head で単独 1/1、同じ fixture 20/20 が Passed（いずれも `-ObserveUnity` の observation complete）。元の全件 failure は取り消さず、根因は未確定。単独実行の原記録は同一 PC の `handoff-guides/s-9-2/failure-analysis-bodyfailure-revision4.md`、fixture の原記録は `handoff-guides/s-9-2/failure-analysis-bodyfailure-fixture-revision4.md` から取得でき、それぞれ別 fetch・期待 hash・全 entry 照合と必要 entry の閲覧済み。前者の runner stdout は欠測、両者とも保持 handle signal の独立記録はない。
- formal record は別担当が既製 PowerShell を使い、計時 4,800 tick / trace 960 tick、各 run の開始・完了、重複と byte marker、両 run の per-Tick counters を集計した。実際の command/stdout が保存されていないため再現可能な照合 receipt としては未成立。更新 bundle の取得案内は同一 PC の `handoff-guides/s-9-2/judgment-c-revision4-updated-acquisition-guide.md`、別 fetch・期待 hash・全8 entry 照合と閲覧済み。
- formal 全 workload の P/Q identity 等は raw にないが、凍結 §2/S3・§10.4・§10.6 を再確認し、全 workload の ID 全件出力は要求せず、各 run の内部一致 assertion と、独立に照合する記録集合を区別する。代表3列の ID 記録は必要。これは observation 欠測や全 EditMode failure の解消を意味しない。

### revision 4 発見 C（2026-12-05）

- 別 session（起動指定 GPT-5.6 Luna / OpenAI、担当の自己表示は GPT-5）で固定 base/head の全差分と凍結条件を確認。最初の P/Q 差分に関する指摘は別 snapshot であることを再確認して撤回。現在の問いを阻害する指摘なし。GO 判定ではない。contract-audit は errors 0 / warnings 0。
- Phase A / B の固定証拠を担当と取りまとめ担当がそれぞれ fetch し、期待 package hash・全 entry を照合して必要原記録を閲覧。発見 C 記録も stage、別 fetch・期待 hash・全 entry 照合と閲覧済み。取得案内は同一 PC の `handoff-guides/s-9-2/discovery-c-revision4.md`。
- revision 4 実装 session の記録は GPT-6.1 Terra / OpenAI。発見 C のモデル指定とは異なるが同じ提供元であり、担当自身のモデル表示の精度は未確認。判定 C と C' は未実施。


- 発見 C（Claude Opus 5.5 / Anthropic、base `a34d482c`、対象 `4183a06b`）は構造・契約・失敗経路をレビューし、確保計測の陽性対照、短い往復、遠方 resident、収束と窓の負例、集計と記録、代表列の手計算に関する 6 件を阻害指摘として B に返した。Unity は未実施。判定 GO ではない。
- 入力 bundle、revision 3、早期疎通、B 限定検証と最終 scale54 は発見 C 担当が同一 PC で fetch・hash 照合・必要内容の閲覧を確認した。発見 C 所見はローカル固定済み、次担当の fetch と閲覧は未確認。
- B 適応（Codex / GPT-6 Luna / OpenAI）で test-only の既存 4 file を変更。確保計測の陽性対照と未測定の失敗、fixture・負例・代表列と集計を補強した。contract-audit は errors 0、diff check 成功。Unity コンパイル・実行は未確認。修正採否は発見 C 再レビュー待ち。

- 発見 C 再レビュー（Claude Opus 5.5 / Anthropic、対象 `b5d3a0ae`）は前巡 6 件をコード上解消としたが、測定 test の余分な括弧による構文エラーを阻害指摘として返した。Unity 実行時の成否は未確認。再レビュー入力と前巡所見は担当が fetch・hash 照合・閲覧を確認。再レビュー所見も B 担当の fetch・hash 照合・閲覧を確認した。
- B 適応 2 巡（Codex / GPT-6 Luna / OpenAI）は括弧 1 個を削除。Roslyn 構文解析 0 エラー、contract-audit errors 0、diff check 成功。Unity の参照解決・コンパイルは未確認。発見 C 再レビュー待ち。
- 決定: 測定記録の欠番・重複・終了欠落・予定外の条件は、判定 C が固定条件から独立に導く期待集合と生 XML / record の照合で検査する。B の実装内に別 parser を追加しない。区間分類と分布選択の式は別々であり、前巡の共有したという B 説明を訂正する。

- 発見 C 再レビュー 2 巡（Claude Opus 5.5 / Anthropic、対象 `8ae404a2`）は括弧の問題を解消としたが、追加した helper 2 箇所に long から int への変換エラーを発見した。固定入力と前巡所見の fetch・hash 照合・閲覧を担当が確認。所見は B 担当も fetch・hash 照合・閲覧を確認した。
- B 適応 3 巡（Codex / GPT-6 Luna / OpenAI）は helper の引数型を long に修正した。生成済み Unity project の `dotnet build --no-restore` は 0 warnings / 0 errors、contract-audit と diff check 成功。Unity Editor 自身の compile・テスト・測定は未実施。発見 C 再レビュー待ち。

- 発見 C 再レビュー 3 巡（Claude Opus 5.5 / Anthropic、対象 `8a57789d`）は型エラーを解消、新規 blocker なしと報告。全 test assembly の静的再ビルドは errors 0、既存ファイルへの analyzer warnings 24。Unity 自体は未実行。所見はローカル固定し、別 session が fetch・hash 照合・閲覧を確認。
- 引継ぎ条件の未成立: 差し戻し後の各再レビュー開始時、PR 状態ブロックは旧 handoff SHA のままで、担当自身も PR を照合しなかった。取得済みレビューは参考記録として保持し、状態ブロック更新・SHA 照合後に発見 C を再確認する。実装 head は不変。
- 判定 C の通常 Streaming と正式 6 条件測定、record の独立照合、Unity / runner 自然終了、C' は未実施。実行時は fresh escalated auto-approval を新たに申請し、承認成立を確認するまで Unity 実行を開始しない。

- 引継ぎ条件を揃えた発見 C 再確認（Claude Opus 5.5 / Anthropic、対象 `8a57789d`）は PR 状態・HEAD・§0 と固定差分を照合し、阻害欠陥・後続入力なし。静的レビューであり GO 判定ではない。入力 2 件の fetch・hash 照合・閲覧を担当が確認。最終所見もローカル固定し、別 session が fetch・hash 照合・閲覧を確認。
- 履歴整理（2026-12-05）: 旧 implementation head `8a57789dd4c18e05f6c3601e48de9d272089ca6f` を `50acf5e51f3dd759340766094d641fea38728472` に置換した。非HANDOFF file tree は両 head とも 8,159 files、manifest SHA-256 `7462bf6e372a4177d2ee145a8ea78700ddc3e36f80ae2f34a09db244a0b7f1b9` で一致する。revision 2 の凍結 HANDOFF blob `9ccf1735b815662053c1f65194ab13e0eab7feee` は再構成 commit `a76eef11d02a05eb5c374b70e64812d996bd0f78` に、revision 3 の凍結 HANDOFF blob `a7c9fc48b4f5a250138909ee6525f00c5cee0554` は WIP `d96e1e06` を含まない再構成 commit `f73f93e0e4c3d3bf3a510a83899827d8c6fb4016` に保存した。単一の実装 commit は上記新 implementation head。整理前の元 commit 列は `refs/backup/s-9-2-pre-history-cleanup-20261205` から到達可能。発見 C の全レビュー記録、対応する取得・hash照合・閲覧記録と既存 evidence 案内は保持し、判定 C / C' の証拠とは扱わない。履歴整理後の固定 head に対するレビュー・検証規則を再確認する。

- 判定 C 実行担当（Codex / GPT-6.1 Terra / OpenAI）は承認済み sandbox 外経路の通常 Streaming filter を実行。対象 HEAD `170a09b0`、implementation head `50acf5e5`。XML は 251 Passed / 1 Failed、失敗は `S92_AC7_RepresentativeTraces` の ID 別待ち期待。runner は保持 handle signal・exit 1、Unity は runner の保持 handle 待機後に exit 2。run 全体は不合格であり、正式測定と C' は未実施。生記録はローカル固定済み、B 差し戻し4巡目の担当が fetch・hash 照合・閲覧を確認。B での修正検証は未実施。
- 実行経路: 最初の sandbox 内読取は provisioning service 不在で失敗したが、別 CLI の `--approve-for-me` で通常の自動承認による sandbox 外実行が成立した。別 project の Unity が終了処理中に通常テストを実施した。性能測定は他 Unity の影響が無い条件で別に行う。
- 発見 C 再レビュー4巡（Codex / GPT-5 / OpenAI、対象 implementation head `cde8872c98c958ef175aceee11e875117a091665`、引継ぎ HEAD `3895ab2ede327d58e25063f91bb3aa3306344e01`）は、HEAD・reflog・PR #239（base `develop`、Draft、remote head `f3ab49ed`）と固定差分を照合した。実装差分は test-only の10 fileで、Phase A の責務・依存・配置と整合し、`contract-audit.ps1` は errors 0 / warnings 0、`git diff --check` も成功。凍結条件・常時契約への阻害指摘はなし。判定 C の GO は行わず、C' も開始していない。
- 同レビューで `b4-normal-run.md` の案内から B4 Artifact bundle を fetch し、期待 package hash と全 entry の検証を確認した。XML は 252 / 252 Passed、Failed / Skipped / Inconclusive は各 0、observation は 252 selected / 252 results、complete・sealed、XML と observation の leaf 集合差分は 0。step は passed / exit 0、runner stdout / stderr に異常なし、自然終了の記録と一致した。通常 filter の再実行・正式6条件測定・判定 C 必須全体・C' は未実施であり、次の担当へ引き継ぐ。
- 判定 C（Codex / GPT-5 / OpenAI、2026-12-05、implementation base `a34d482c836cc25decba2f26ab9d6985b4293a75`、implementation head `cde8872c98c958ef175aceee11e875117a091665`、引継ぎ HEAD `aa9ae8cb597485c23047bfa7a12cef33e2113509`）は、同一 PC の `handoff-guides/s-9-2/judgment-c-final.md` の案内から判定 bundle を fetch し、期待 hash と全 entry の検証を通過した後、raw XML・step・Unity log・observation・独立チェック記録を実際に閲覧した。target SHA は implementation base/head、handoff head、observed HEAD と一致した。
- 通常 filter は 252/252 Passed、Failed / Skipped / Inconclusive は各 0、step は passed / exit 0、observation は complete、Unity / runner は自然終了し強制停止なし。これは通常 suite の結果である。
- 正式測定 filter `S92_AC5_6_Measurement(?!Smoke)` は `scale54`、`scale1000`、`scale10000`、`focus2`、`dense`、`move` の 6 leaf を選択したが、6/6 Failed。失敗理由は全件同一の `S2 allocation measurement unavailable: current-thread-allocation-counter-did-not-observe-known-allocation; allocation values were not recorded as zero.` で、formal 5-repetition の測定値は生成されなかった。XML は 6 total / 0 passed / 6 failed、step は failed / exit 1、Unity exit 2、observation は invalid。`S92META|allocation|<condition>|unmeasured` は各条件に存在し、未測定を 0 に埋めていない。
- 結論は **NO-GO**。S2 の必須測定・条件比較・区間別分布が未成立であり、凍結条件 §2/S2、§5.5〜§5.7、§7 の「必須測定・検証の欠落は NO-GO」に違反する証拠不足である。これは実装の原因を断定する記録ではない。正式測定の blocker が確定したため、空 filter の全 EditMode 回帰、record の最終独立照合、C'、PR への実装 push、merge は実施しない。判定後の追加 Unity 実行も行っていない。
- 再開条件は、allocation measurement 経路が既知の割当を観測できることを確認したうえで、同じ implementation head（変更した場合は新 head で evidence を作り直す）に対する 6 条件×5 反復の正式測定、空 filter 全 EditMode 回帰、必要な記録照合を再実行すること。未成立原因を実装欠陥と断定せず、受入境界は変更しない。未決事項はなし。
- allocation 原因探究スパイク（Codex / GPT-5 / OpenAI、2026-12-05、開始 HEAD `ad491d5fe2660b0fb9ef8e581d496c3bca63ae56`、implementation head `cde8872c98c958ef175aceee11e875117a091665`）は、同梱 Mono の standalone probe と、実際の Unity Editor Mono の同一 test thread に対する既知 `byte[4096]` の比較を実施した。standalone は Mono 6.13.0、compile exit 0、`positiveDeltaBytes=4112`、run exit 0 で、API 実体なしの仮説は支持されなかった。Editor probe は同じ観測窓で `GC.GetAllocatedBytesForCurrentThread` が `counterDeltaBytes=0`、`ProfilerRecorder(Internal, GC.Alloc, CollectOnlyOnCurrentThread)` が `profilerEvents=1`（unit `TimeNanoseconds`）となった。既存の独立 control は profiler 陽性 `positiveEvents=1`、stable/neutral target `targetEvents=0`、XML 1/1 Passed、step/Unity exit 0、observation complete だった。Unity probe 自体は byte counter assertion のため XML 1/1 Failed、Unity exit 2、強制停止なしで自然終了した。従って直接の原因確度は「この Editor Mono の current-thread byte counter 経路が既知割当を観測しない」が高いが、Unity/Mono 内部の下位原因までは確定していない。
- スパイクの限界と判断: ProfilerRecorder は同一 thread の allocation event の存在を検出できるが、今回の sample unit は `TimeNanoseconds` であり、凍結 S2 が要求する Tick 単位の managed byte 値・区間分布を代替しない。従って他経路で同期 Tick の byte allocation を測れる成立証拠は得られず、正式測定の成功・0 byte・S2 成立とは扱わない。既存 implementation のバグと断定して B 適応へ進む根拠はなく、ProfilerRecorder への置換や受入意味の変更を行うなら Phase A revision が必要である。未解決は Editor Mono の API 下位挙動と、凍結意味を変えずに同一 Tick の byte 値を得る経路の有無。受入境界は変更しない。

### 統合後の判定 C（2026-12-06）

- 判定担当: Codex / OpenAI（モデル詳細は実行環境で確認できず）。開始時 checkout `b0ada411ec8327448229ade714b8b7b13cb7d2d0`、implementation base / head は §0。Unity 6000.6.9f1、`-ObserveUnity`、`-nographics`。3 run とも強制終了なし。Unity は runner の保持 handle 待機後に終了を確認した。
- 通常 Streaming の凍結 filter: XML 252 / 252 Passed、failure・skip・inconclusive 0、observation complete、Unity / runner exit 0。主要な S92 必須 leaf と代表列は XML で確認したが、旧 XML と差分 source から導く通常 leaf 完全集合との独立照合は未完。代表3列は P/Q・発行・配送と各 Tick を手で読み、0〜7 の窓の outside / pending Add / pending Remove / Add / Remove を slot-wait `0/4/0/2/0`、retain-only `0/2/0/1/0`、stale-reentry `1/4/4/2/1` と照合。stale の発行・配送・再入の列と stale=1・再入=1・3 Tick は凍結例と一致した。
- formal `S92_AC5_6_Measurement(?!Smoke)`: XML 6 / 6 Passed、observation complete、Unity / runner exit 0。生 record の start/end は6条件×時間5反復と trace 1 本ずつ、時間 4,800 行・trace 960 行。各 run の Tick を検索・整列表示して 0〜159 を目視、分布 210 行に missing はなく各 run の全160・窓50と区間分類を表示確認した。全分位値の独立再計算、全 record の値・比較の照合は未完。計測中に別 worktree の Unity が1 thread で CPU を使用しており、無負荷環境との比較には制約がある。byte は deferred であり 0 や測定済みとしない。
- 全 EditMode は空 filter で1回実行。XML は 3,421 total / 3,349 Passed / 0 Failed / 25 Inconclusive / 47 Skipped（Explicit）。25 件は全て `GraphicsDeviceType.Null` の VFX で owner 受容済みだが Passed と数えない。Unity は exit 2、runner は exit 1。observation は sealed だが **invalid**: selected 3,427 に対し root results 3,421。差の6件は正式測定 Explicit leaf で、started/finished event は `Skipped / Explicit(Parent)` だが root results に無い。加えて XML root `Passed` と25 Inconclusive leaf の組合せを観測 state が矛盾と判定した。6件の root results 欠落を生記録で確認したが、その下位原因は未確定。既知 VFX 受容とは別に全件 observation の成立条件を満たさない。
- **NO-GO**: §10.6〜§10.7 の全 EditMode・独立照合の必須条件が未成立。正式測定の leaf Passed や XML の Failed 0 を observation complete に変換しない。C'・merge は未実施。次は A1 で観測差分と対応を調べ、固定条件の意味を変えずに必要な再検証範囲を決める。旧 head の結果・NO-GO は書き換えない。
- Evidence は §0 の3案内により local stage 済み、送信側の別 fetch・期待 hash・全 entry 検証と必要原記録の閲覧を確認。受取側の独立取得は未完。全件中に EditorSettings は runner が元 hash へ復元し、現 file も一致。開始前・終了後の working tree は clean、生成物は終了後に不在で、中間の生成・消去の主体は未確定。担当による手動削除・復元はしていない。

### 例外承認の後の判定 C（2026-12-13）

- 判定担当と実行担当: 同じ新しい session（Claude Opus 5.5 / Anthropic）。実装・発見 C・過去の判定には関わっていない。run の checkout は引き継いだ commit `ae8a9c27`（detached、clean）で、implementation head `4848c534` との差分は HANDOFF だけ。開始時に PR 状態ブロック・§0 の欄・HEAD を照合し、PR の timeline に 12-05 より後の新着は無かった。Unity 6000.6.9f1、`-ObserveUnity`、sandbox 外。Library の無い worktree なので、通常 run が import を含む。両 run の開始時に他の Unity process は無かった（CIM）。T0: contract-audit は errors 0 / warnings 0。
- 取り直しの記録（flow.md の「限定 run と patch の run の再利用」）: 元の head `ab3bd8c7`（run の checkout は `b0ada411`）から新しい head `4848c534` までの `D`（docs 以外）は空でないので、限定 run 2 本を新しい head で取り直した。この slice は誤った実装の patch を凍結していないので、patch の表は無い。2026-12-06 の run は新しい head の証拠に使っていない。
- 通常 Streaming filter（§5 の凍結 filter）: step は passed / exit 0、Unity と runner は自然終了（保持 handle の終了コード 0、強制停止なし）、observation は complete、compile error 0。XML は 252 / 252 Passed、Failed・Skipped・Inconclusive 0、測定の Explicit leaf 0。
  - 通常 leaf の完全集合の独立照合（2026-12-06 の未完の項目）: 期待集合は、旧 XML（2026-12-06 の通常 run、252 leaf）を基点に、`ab3bd8c7..4848c534` の source の差分を当てて作った。filter が選ぶ 21 fixture と `S92_Aggregation` を定義する namespace の 29 file は差分 0、parameter の元（`TestCaseSource`・`[Values]` の enum）も同じ file の中にあり差分 0。よって期待集合は旧 252 leaf と同じで、新しい XML の leaf 名と完全一致した（漏れ 0、余分 0、未分類 0）。加えて、各 fixture の source で宣言した Explicit でない test method と XML の method 名が全 fixture で一致し、測定 fixture からは `S92_Aggregation` だけが選ばれた。§5 の必須 case 名 11 種は全部 XML に在って Passed。
  - 代表 3 列（`S92_AC7_RepresentativeTraces` の出力）: Tick 0〜7 の窓の outside / pending Add / pending Remove / Add / Remove は slot-wait `0/4/0/2/0`、retain-only `0/2/0/1/0`、stale-reentry `1/4/4/2/1`。例 (c) は Tick 0 に Add、1 に Remove、2 に retain 外で Add 配送、3 に再入、5 に Remove 配送で、stale 1・再入 1・未ロードまで 3 Tick。ID を入れ替えた slot-wait では待つ ID が入れ替わった。いずれも §2 と §6 の手計算の期待と一致。時間計測器の正の対照と byte 数値欄の合成 record の拒否は `S92_Aggregation` の本体で、Passed。
- 正式測定 filter `S92_AC5_6_Measurement(?!Smoke)`: step は passed / exit 0、自然終了、observation は complete。XML は 6 leaf（6 条件）全部 Passed で、smoke の leaf は選ばれていない。
  - formal record の独立照合（2026-12-06 の未完の項目を含む）: 固定条件から期待を導いて照合し、全部一致した。manifest は条件ごとに 1 件で、候補数・5 反復・160 Tick・Unity 版・`packages-lock.json` の SHA-256・revision（run の checkout）・遅延 2/3・MaxInFlight 4・byte marker が期待どおり。開始・完了 record は時間 30 run と trace 6 run の 36 組が各 1 件。Tick record は時間 4,800 件、trace 960 件で、各 run の Tick 0〜159 が一意で欠番なし。byte 数値欄は無く、全 Tick record に marker がある。各条件の trace と反復 1 の時間 run は、全 160 Tick の照会数・Add・Remove・配送数が一致し、`comparison-excluded` の record は 0。
  - 固定 fixture から独立に作った政策の模型（距離順・同距離は ID 順の Add、MaxInFlight 4、retain 外の Remove、遅延 2/3）は、座標の検算（基準 desired 7 / retain 11、dense 21 / 25）と、6 条件の全 30 run の全 Tick の Add・Remove・配送数に一致した。収束 Tick `c` は 4・4・4・4・12・18（scale54・scale1000・scale10000・focus2・dense・move）で全 run で同じ。`c ≤ 109`、各 run の区間の分類（静止は 0〜c が初回、move は 0〜15 が移動・16〜c が停止後の収束、c+1〜c+50 が窓）、窓の 50 Tick で要求と配送が 0、scale1000・scale10000・focus2 の要求の列が scale54 と同じ事を確かめた。照会数は全 Tick で候補数（受入 1 の上限と等しい）。
  - 分布の独立な再計算（2026-12-06 の未完の項目）: 30 run の 7 区分、計 210 の分布の標本数・nearest-rank の中央値・p95・p99・最大と状態（`measured` / `not-applicable`、`missing` は 0）、派生値（ns/候補、小標本の印）、空区間と分解能の行、反復の中央値の範囲と区間ごとの中央値の範囲を Tick record から計算し直し、全部一致した。
  - 照合 script の負例: 欠番・重複・完了の欠落・trace の欠番・予定外の Tick 160・byte 数値欄・分位値の改変・trace と時間の不一致・revision の不一致・窓の配送・負の時間・`comparison-excluded` の 12 種の改変を formal の照合が全部拒否し、通常の照合も leaf の欠落・非 Passed・Explicit leaf の混入の 3 種を拒否した。改変しない元の XML は両方とも通った。
  - 時間の値は参考値で合否の閾値ではない（§2 S2）。反復の中央値の範囲は scale54 34,100〜34,500 ns、scale1000 406,300〜410,100 ns、scale10000 3,786,800〜3,841,600 ns、focus2 37,000〜37,500 ns、dense 50,200〜51,200 ns、move 34,700〜35,500 ns。byte は deferred のままで、0 や測定済みとしない。
- 照合の方式: §5 の「判定 C の照合 script: なし」は凍結済みの script が無いという意味で、判定 C が自分で書いた offline の script（python、手元の複製だけを読む。資格情報・通信なし）で照合した。script とその出力、負例の結果は判定の bundle の `check/` に入れた。
- **GO**: I1〜I3・S1・S3・受入 1〜4・7 と、revision 4 の時間・照会数・構造・trace の S2 について、凍結した判定必須（通常 Streaming filter、正式測定 filter、独立照合）が新しい head で全部成立した。全 EditMode は §0 の例外承認により判定 C の条件ではなく、まだ流していない。全回帰ゲート・C′・merge は未実施。
- Evidence: 生の run と照合の script・出力を同一 PC の Artifact Storage に stage した（25 entry、ローカル固定）。送信側の別 process の fetch で期待 packageSha256 と全 entry の SHA-256 の一致を確かめた。受取側の確認は未実施。取得案内は同一 PC の `handoff-guides/s-9-2/judgment-c-20261213.md`。旧通常 XML（期待集合の基点）は `judgment-ab3-partial.md` の bundle から期待 hash で取得した。
- 新しい事実（後続の入力）: 同一 PC の `handoff-guides/s-9-2/` の旧い取得案内の fetch のコマンドは `evidence` を欠き、そのままでは build の fetch に回って `unconfirmed` になる。正しくは `tools/artifacts.ps1 evidence fetch`。新しい案内には正しいコマンドを書いた。

### 全回帰ゲート

- 状態: **通過（`8a2e079c9dd3ddb6760db894ba44687090c31c62`）**、2026-12-13。流したのは検証の側の実行担当で、実装の session ではない。コマンドは空 filter の `pwsh tools/run-tests.ps1 -WithGraphics`（`tools/Harness/watch-unity-run.ps1 -WithGraphics` 経由、worktree を `8a2e079c` の detached HEAD にして実行）。原記録（2 回分の XML・log・`step.json`・見張りの summary）は同一 PC の `handoff-guides/s-9-2/gate-20261213.md` から fetch する。判定 C と C′ の bundle には入れていない。
- 通過の run（2 回目、invocation `6d7c82b4`）: step `status=passed`・`exitCode=0`・`failure` なし、`filter` 空、`withGraphics` 真。XML は total 4092 / passed 4035 / failed 0 / skipped 57 / inconclusive 0、root `Passed`。Unity は自然終了（process の終了コード 0、見張りの `forcedStop` 偽、stall なし）。所要 約 48 分（01:05:35Z〜01:53:07Z、XML 46 分）。受容した失敗はない。
- 不成立の run（1 回目、invocation `9da13e2c`）: step `status=failed`・`exitCode=1`。XML は total 4092 / passed 4020 / failed 15 / skipped 57 / inconclusive 0、root `Failed(Child)`。Unity は自然終了で終了コード 2。所要 約 60 分（23:49:56Z〜00:49:44Z、新しい worktree の import を含む）。失敗 15 件は全て `OneStarMaker.Tests.Editor.Build.Units` の `ContentUnitPrefetchTests`（2）・`ContentUnitSessionTests`（7）・`ContentUnitStartupInstallTests`（6）で、assert は「削除の lease が取れる」「gate の予約が残らない」と、`DeletionInProgress`（`InvalidRoot` の期待）だった。
- 流し直した根拠（観察）: 1 回目の間、別 session の全 EditMode の run が main checkout で並行していた（Unity PID 39412、00:14:09Z 起動、その XML は 00:14:51Z〜01:05:05Z）。1 回目の失敗した fixture は 00:27:22Z〜00:30:17Z に走り、この窓に入る。並行の run の側も同じ時間帯に lease 系の 9 件（`BuildContent.Distribution` の `ContentCacheConcurrencyTests` など）が失敗していた。共有している状態の候補は、`RevisionProcessLease` が使う machine 共通の lock file（`%LOCALAPPDATA%\OneStarMaker\RevisionLocks\v1`）で、`UnitRegistrationFixture` の identity は固定なので、別 process の同じ test が同じ lock を取り合いうる。S-9-2 の差分（`7e674e6e..8a2e079c`）は BuildContent と Build.Units に触れていない。flow.md の既知の失敗の受容の 3（共有状態・並行処理の疑いが残れば流し直す）に当たると読み、他の Unity が 1 つも動いていない事を確かめてから（01:05:34Z）、同じ head で 1 回だけ流し直した。2 回目の間に他の Unity の run は無かった（次の別 run の開始は 01:53:15Z、2 回目の Unity の終了は 01:52:58Z）。原因の確定はしていない。2 回目も落ちたら 3 回目は流さず、base の signature との照合か B への差し戻しを判断する方針だった。
- 後続の入力（阻害ではない）: lease 系の test は、同じ PC で並行に走る全 EditMode の run と machine 共通の lock を共有し、互いに落としうる。test の共有状態を run ごとに隔離するか、全 EditMode を同じ PC で並行に流さない運用にするかは、別の課題として扱う。

## 8. Phase C'

- 証拠の監査（最終、2026-12-13）: **PASS**。現在の問いを阻害する欠陥はなし。対象は implementation base `7e674e6e` / head `4848c534`。担当は新しい session（Claude Opus 5.5 / Anthropic）で、実装・判定 C には関わっていない。判定 C と同じ系列なので、共通の盲点がありうる。
  - blind 入力: 取得案内は同一 PC の `handoff-guides/s-9-2/blind-audit-20261213.md`。中身は、凍結計画の抜粋、例外承認の抜粋、完全 diff、T0、Phase B の限定 run、判定時の raw run と照合 script（script の出力と判定の結論は除外）。進行役が stage し、別 process の fetch で期待 hash と全 43 entry の一致を確かめた。C′ も受取側として自分で fetch し、package・manifest・全 entry の hash の一致を確かめた。
  - 監査の内容: 自分で書いた政策の模型で全 36 run の全 Tick と分布 210 行を照合し、不一致は 0。head の source から Streaming fixture 22 個と filter・XML を照合し、判定 C の script を offline で再実行した。失敗経路の負例が拒否を assert していることも code で確かめた。所見の取得案内は同一 PC の `handoff-guides/s-9-2/cprime-20261213-findings.md`（stage 済み。別 process の fetch で照合済み）。
  - 後続の入力（阻害ではない）: 冷開始 Tick 0 の集計行が無い。計時 run の中の GC が scale10000 の p99・最大に入る。Remove 保留中の再入 ID の初回ロード待ちが 0 と数えられる。判定 C の照合 script の模型は、Add 保留中の retain 外への Remove を入れていない（この 6 条件では結果に影響しない）。manifest の lock hash は working tree の CRLF の bytes の hash である。長い checkout path で package asset の import が失敗した（判定に影響しない）。前の 3 つは S-9-4a、後の 3 つは照合・Harness の path 予算の入力。
  - 進行役の入力の誤り: blind 入力の `input.md` は、Phase B の probe を「same test sources」と書いたが、`30c75825..4848c534` では Guard と Measurement の test が変わっている。Phase B は判定の証拠ではないので、合否に影響しない。
  - 監査の範囲外の指摘: slice の commit `f2310cab`（2026-12-05）が AGENTS.md に「既知の VFX Inconclusive」の常時契約を足している。凍結の責務マップの外にある。develop へ入れるかを owner が決める（§0 の未決）。
- 判定 C と証拠の監査の突き合わせ（進行役、2026-12-13）: 両者は件数（通常 252 / 252、正式 6 leaf、計時 4,800・trace 960 Tick）、収束 Tick（4・4・4・4・12・18）、分布 210 行、照合 script の負例 15 種で一致する。矛盾する所見はない。判定 C の script の模型の省略（上の後続の入力 4）は、C′ の独立な模型が同じ結果を出したので、この 6 条件の判定を変えない。全回帰ゲートへ進める。
- 独立レビュー（検証の前）は、2026-12-06 の実装修正差分の再レビューの記録のまま。


## 9. Phase D

未着手。Evidence 保存・取得・引渡し、harvest、task 終了と後始末を記録する。

## 10. Phase A revision 4（A3 凍結済み、2026-12-05）

### 10.1 A0 入力と現状

- 開始 HEAD: `ebed769687673ca3c785760e1fc641f9f777835d`。implementation base/head は §0 の `a34d482c836cc25decba2f26ab9d6985b4293a75` / `cde8872c98c958ef175aceee11e875117a091665`。PR #239 は `develop` base、Draft、remote HEAD は開始 HEAD と一致。task `s-9-2` は `active/end-not-recorded`, version 3。revision 3 の Phase C 判定は NO-GO、byte spike は完了、C' は未実施。これらの照合結果を A1 入力とする。
- 目的、利用者、S-9 program の 5 種類の出口、時間・照会数・構造・trace の条件、Runtime/API/asmdef 対象外は変更しない。revision 3 の条件と根拠は §2〜§5、NO-GO と spike の限界は §7 に残す。
- owner 方針（2026-12-05）: byte allocation の検証をこの PR の受入から除き、直後の後続 slice で扱う。今回、byte 以外の受入可否まで進む。これは byte 未測定を 0 byte または成功とみなす許可ではない。時間・照会数・構造・trace の既存条件は保つ。これは A1 の方向性の入力であり、revision 4 の A3 凍結承認ではない。
- 現状の失敗: 正式測定は6条件を選ぶが、known-allocation byte positive control が Editor Mono test thread で 0 を返し、formal repetition に入る前に全 leaf が失敗した。spike は同じ窓で ProfilerRecorder の event を検出したが unit は `TimeNanoseconds` であり、byte の代替にならない。時間・照会数の正式反復記録は生成されていない。
- 対象外: 現 PR の runtime measurement API 変更、ProfilerRecorder への byte 意味の読み替え、最適化、S-9-4a の実装、正式 byte 計測の再試行。後続 byte slice は本案で順序と出口を宣言するが、そこでの技術選択は別 HANDOFF の A1〜A3 で決める。
- A2 後の未決: 採否は §10.9 に統合済み。全 EditMode に既知の25 VFX inconclusiveが実際に現れた場合の扱いは、raw結果を見てからowner判断を得る。現在は結果なし。人間の凍結承認は外部計画レビュー後に A3 で求める。

### 10.2 目的と利用者

§1 の目的・利用者の原文を維持する。A1 では変更しない。前 revision の目的レビューを再利用し、目的の文言を変えないため目的レビューの再実施は不要とする。

### 10.3 利用者操作（UC）と判定の分担

| UC | 利用者が選ぶ・入れるもの | 機械が導出・記録するもの | 誰がいつ決めるか |
|---|---|---|---|
| 通常回帰 | 開発者が通常 Streaming filter、または最終判定では全 EditMode を起動する | 実行 case 名、結果、件数、自然終了、XML と observation の一致 | 開発時の検証担当が起動時に選択。必須集合と合否は凍結条件で固定 |
| 基準取得 | 開発者は固定済み6条件の正式測定 filter を選ぶ。条件・入力を手入力しない | 各条件5反復、160 Tick、同期 Tick 時間・照会数と区間分布、要求数、実行環境、欠測理由 | filter と回数は開発時に固定。測定値と欠測は実行時に機械が出す |
| 後続検算 | S-9-4a 担当は保存済み S-9-2 記録と明示された限界を受け取る | 記録から使える時間・照会数・構造・trace の結果と byte 未解決の境界 | S-9-2 の A3 が渡す範囲を凍結。S-9-4a 担当は既存記録を選ぶだけ |

### 10.4 revision 4 で提案する最低条件

**revision 4 の優先範囲（適用表）:** 次の表は §2〜§7 の本文より優先する。§2 の S2 と受入条件5・6 の確保・byte 関連の記述、§5 の byte 記録・`allocation` leaf・陽性対照、§2 の GO 文と §7 の再開条件のうち byte 測定の成立に関する部分は、revision 4 の合否に使わない。revision 3 の履歴として残す。

| 対象 | revision 4 での扱い |
|---|---|
| §2 S2・受入条件5・6 の確保記述 | 削除。S2 は同期 Tick 時間と `IsLoaded` 照会数の二面に置換（下の成立条件） |
| §2 GO 文・§7 の再開条件 | GO は I1〜I3・S1・S3・受入 1〜4・7 と revision 4 の時間・照会数・構造・trace の全成立、および §10.6 の全 EditMode 条件。byte は GO 根拠に含めない |
| §5 の byte 記録・`allocation` leaf・陽性対照 | 削除。出力は marker `byteAllocation=deferred-to-S-9-2-byte` のみ |
| §7 の NO-GO と spike 記録 | 履歴。revision 4 の合否に使わない |

I1〜I3、S1、S3、既存の反例・代表3列・集計の記述は維持する。revision 4 で要求する測定単位は同期 Tick 時間と `IsLoaded` 照会数だけである。byte の正例、数値、byte/Tick、byte/秒、Profiler event は本 slice の必須 record・leaf・GO 根拠に含めない。

**不変条件**

- I1〜I3 は §2 の既存文言をそのまま維持する。Add 上限・照会数・順序、収束と窓、計測が政策を変えないことを縮小しない。
- byte はこの slice の受入対象外として明示する。各条件の記録に `byteAllocation=deferred-to-S-9-2-byte` を出す。数値欄を 0 で埋めず、未測定を成功と表示せず、Profiler event 数・時間単位で代替しない。
- 正式6条件の leaf は、各条件の時間と照会数の5反復が完了し、160 Tick/反復・必要な時間区間と窓・構造照合・run 完了照合が揃い、byte marker が指定値である時だけ Passed とする。byte の測定・assertion を leaf の pass 条件に入れない。byte marker 以外の byte 数値欄がある record は不正とする。1条件のいずれかの必須面が未成立なら当該 leaf は Passed にしない。

**成立条件**

- S1 と S3、および §2 の受入条件1〜4、7を維持する。6つの構造反例、独立 oracle、recorded request decorator、代表3列と ID 別の要求・配送・待ち記録を維持する。
- §2/S2 と §5 の byte 値・byte 分布の必須項目はこの slice から外し、revision 4 の S2 を時間・照会数の二つの受入面に置き換える。時間: 同期 `controller.Tick` の時間（Stopwatch は `controller.Tick` の呼出しの前後だけを挟み、oracle・P/Q の snapshot・配送・記録は区間外）を6条件×5反復・各160 Tickで取得し、warm-up 後の新規 fixture、既存区間分類、空区間の分類、中央値/p95/p99/最大、標本数、要求あり/静かな Tick の集計を保つ。絶対時間の合否閾値は設けない。時間計測器の正の対照は、既知の同期 CPU 処理を測定関数に通し正の経過値を得る test-only 確認とし、正式値や性能比較には混ぜない。照会数: 同じ固定入力で各 Tick の `IsLoaded` 照会数を `StreamingBenchmarkBackend.IsLoadedCallCount` の Tick 前後差から取る。累計値の読取りは stopwatch 区間外とし、snapshot の `Peek` は照会数に含めない。候補数以下と受け入れ条件1の照合を行う。
- 各条件は `scale54`、`scale1000`、`scale10000`、`focus2`、`dense`、`move`。各条件は5反復の時間 run（decorator なし、160 Tick、計30件）を持つ。trace run（decorator あり、160 Tick）は条件ごとに1本だけで、反復1の時間 run と組にする（計6件。反復ごとに二重化しない）。正式な4,800 Tickの時間サンプルは時間 run だけから取り、trace run の値を時間分布へ加えない。両方とも160 Tick全ての開始・終了を記録する。収束 Tick `c` と `[c+1,c+50]` の窓は各時間 run の全160 Tick から同一 run 内の非計時 Metrics で求め、trace run で補わない。trace run と反復1の時間 run の per-Tick の照会数・要求数・配送・P/Q 状態が一致しなければ当該条件は未成立。要求列は `StreamingRequestRecorder.Requests` の件数を `runner.Tick` の前後で読んで Tick ごとに切り出す（recorder の API は変えない）。窓を160 Tick内に含む条件は絶対 Tick `c <= 109` を満たすこと。時間 run 30件・trace run 6件・各160 Tick・正式 leaf 6件が全て揃わない場合、各区間を `not-applicable` / `measured` / `missing` のいずれかで明示する。`not-applicable` は fixture 上その区間が存在しない場合だけで標本数0・分位数なし、`missing` は実行または record が失われた場合で未成立とする。欠測や比較条件不一致を成功・0に変換しない。期待件数・開始/完了 record・XML leaf と標本数を独立に照合できる出力にする。
- 計時と照会数は別々に失敗・欠測を表す。時計が不正/逆行、Tick 失敗、照会記録漏れ、欠番/重複、条件数・反復数不一致、記録完了欠落、NaN/負値、XMLとrecord不一致はその条件の該当判定を未成立とし、値を補間しない。片方の成功を他方の成功にしない。
- **負例:** byte の observer・注入口は作らない。正式 run は byte API を呼ばず、byte 値・分布・raw record の経路を持たない。byte 数値欄を含む合成 record を record validator に与えて拒否されること、`byteAllocation=deferred-to-S-9-2-byte` 以外の byte 欄がない record を受理することを、既存 `S92_Aggregation` の本体で検査する（新しい leaf は増やさない）。時間/照会の欠測・不正 record は独立に拒否する。

### 10.5 責務配置と規模

| 責務 | 配置 | 主な範囲・責任 |
|---|---|---|
| 条件実行・時間測定 | 実装 head `cde8872c` にある `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/StreamingPolicyMeasurementTests.cs` | byte を扱わず、固定 fixture と区間の時間・照会数を出す。Tick 外の snapshot・oracle・出力は時間区間外 |
| Tick-scoped trace | 実装 head `cde8872c` にある `unity/Assets/OneStarMaker/Tests/Streaming/Benchmark/StreamingRequestRecorder.cs`（変更しない）と `StreamingBenchmarkRunner.cs`（`Observation` に `controller.Tick` の経過 ticks を加えるだけ） | recorder と runner の既存の差替口は変えない。Tick 境界は test の loop が `runner.Tick` の前後で recorder の件数を読んで切る。記録 decorator は trace run のみに接続し、計時 run には装着しない |
| 照会数・構造 | `StreamingBenchmarkBackend`、Runner、Metrics | 計時 run の backend 累計 `IsLoadedCallCount` の Tick 前後差を、計時区間外で取得。snapshot の `Peek` は照会数に含めず、期待 prefix・上限を検査 |
| 負例・集計 | 既存 Measurement/Metrics tests | byte deferred の明示、時間/照会欠測の拒否、record 集計の不正入力を検査 |
| 公開契約 | Runtime/Framework/API/asmdef の変更なし | 既存の test-only 境界内。必要な追加 file は A2 で責務・置き場所を確認 |

固定 A2 base `a34d482c` にこの2 file は存在しないが、実装 head `cde8872c` には両方存在し、本案はその実装物を編集対象として扱う。基準 SHA と編集対象 head を混同しない。実装規模は test-only の局所変更: `StreamingPolicyMeasurementTests.cs`（byte 経路の削除と時間・照会の記録）、`StreamingBenchmarkRunner.cs`（`Observation` に経過 ticks を追加）、必要なら既存の Metrics / Tests の1〜2 file。`StreamingRequestRecorder.cs` は変更しない。runtime file 0、依存/asmdef 0、新しい計測基盤 0、observer・注入口 0。サイズを縮小する理由に参照数0を使わない。

### 10.6 テスト・証拠計画

- B の起点 filter: 現行の revision 3 の通常 Streaming filter と固定された必要 case を用いる。6条件測定だけを変更した時も、対象変更に応じた局所確認を行う。
- B の早期確認: 現行 implementation head で10,000候補×160 Tickの smoke を実行し、runner の保持と同一 run の収束後50 Tick窓が成立するか確認する。以前の別 head の smoke は代用しない。byte 数値欄を含む合成 record の拒否、時間/照会数の不正・欠測負例、既知の同期 CPU 処理による時間計測器の正の対照、時間・照会数を出す正式 fixture の限定実行も行う。異常系を通常の成功 filter に混ぜない。smoke は6×5の正式測定に代えない。
- C の判定必須: 通常 Streaming guard の必要集合、正式6条件×5反復、時間計測器の正の対照と byte 数値欄の合成 record 拒否、独立 record/XML 照合、全 EditMode filter の回帰（C で固定 head に対し1回だけ実行。B は代表条件の実疎通まで。適用除外は設けない）、Unity/runner 自然終了を実施する。全 EditMode は namespace だけで代用せず、raw XML の全 executed name と skip/inconclusive/fail を読む。inconclusive・skip・fail は pass に数えない。既知の25 VFX inconclusive が実際に現れた場合は、結果が出る前に過去の別 slice の owner 受容を適用せず、当該 raw XML・範囲・原因を提示して owner がこの slice の GO 可否を明示するまで NO-GO/未判定として停止する。結果がない段階では受容・拒否のいずれも推測しない。
- C の独立照合: 判定担当が6条件×5反復×160 Tickの期待 record 集合・開始完了数・leaf 集合を固定条件から独立に導き、XML、生 TestContext.Out、step、runner/Unity exit、observation を照合する。計時 4,800 Tick（時間 run 30件）に加え、別枠の trace 960 Tick（trace run 6件、各条件の反復1の時間 run と per-Tick 対応）と、両 run 群の完了（開始・終了 record 数と leaf 集合）も独立に照合する。計時分布へ trace を混ぜない（§10.12 の非blocker申し送り）。
- C の全 EditMode 判定で、意図的な Explicit 非選択（既定 filter が Explicit を選ばないこと）と、必要 test の欠落・inconclusive は別の結果として記録する。Explicit の不選択を欠落や成功として数えない。6条件の正式 leaf は時間・照会数・構造・trace と全 run 完了が揃った場合だけ Passed になる。byte deferred 行は要求された marker と byte 数値欄の不存在を確認する。synthetic 正負例は通常成功 run と分けて検査する。
- C': 判定 C と同一 commit の完全 diff、必要な試験 bundle、生 XML/raw records と機械照合を、C 所見・NO-GO 誘導を含めない blind bundle から監査する。C'/最終保存 bundle は同じ commit から作成する。C' には過去の発見 C 所見・判定 C 結論を渡さず、履歴上の証拠は検証対象に必要な場合の範囲を A3 で固定する。
- 既存証拠の適用範囲: B4 `b4-normal-run.md` の 252/252 は旧実装 head の通常 Streaming suite の限定証拠、判定 C `judgment-c-final.md` は通常252/252と6条件の byte 陽性対照失敗の根拠、`allocation-spike-record.md` は API/thread の診断に限る。いずれも revision4 head の時間・照会数正式測定や全 EditMode を証明しない。新 head の判定用 bundle と raw result は C で新規取得し、Artifact Storage stage→別 fetch→期待 hash と全 entry の照合→必要 entry閲覧を確認して C' と次担当へ渡す。参照/hash の実値は取得案内だけに置く。

### 10.7 責務・分割・停止規則

- 分割判断: byte の有効な観測 API と成立経路を探る仕事は、現在の6条件の時間・照会・構造・trace の判定と独立して失敗しうるうえ、手段次第で受入意味と費用が変わる。よって `S-9-2-byte` に分け、現 PR の B/C/C' に混ぜない。
- S-9-2-byte の順序と境界は `STREAMING_S9_PROGRAM.md` §9 の A1 未凍結追記を参照。現在の S-9-2 PR の非byte受入後に直ちに着手し、S-9-4a より前に結果または明示的な未成立理由を渡す。S-9-4a に byte=0/成功という仮定を渡さない。
- 停止規則: allocation 経路の追加調査・Profiler の単位変更・runtime計装・測定対象変更を現 PR に持ち込まない。時間または照会数の必須反復・構造・trace・全 EditMode・独立照合に失敗があれば NO-GO とし、原因と欠測を分離して A1 に戻す。A3後の凍結意味・受入変更は revision 5 と owner 判断へ戻す。四巡上限は変更しない。
- 未決事項: 25 VFX inconclusive が実際に出た場合の owner 判断は、その生結果を見てから行い、現時点では先取りしない。技術的事項を人間へ返さない。A3 凍結承認は別途 owner の明示決定である。

### 10.8 A2 入力と固定

- 影響再レビューの base: `a34d482c836cc25decba2f26ab9d6985b4293a75` の clean detached checkout。加えて implementation head `cde8872c98c958ef175aceee11e875117a091665` の固定 tree と、base→head の固定 diff を同じ入力に含める（外部レビューの指摘1）。tree SHA・diff の SHA-256 は取得案内 `handoff-guides/s-9-2/revision4-a2-latest-packet.md` に記録する。現 branch の可変 working tree は入力にしない。
- A2 用 HANDOFF copy: §0・§10 を含む、この commit 時点のこの文書の固定 copy。SHA-256 と固定先は同じ案内 `revision4-a2-latest-packet.md` に記録する（以後の編集は新しい copy とする）。
- A1 で改訂する S-9 program §9 のスライス順・責務・限界は base には含まれないため、同時点の program 固定 copy も補助入力に含める。同じ案内にその固定先と SHA-256 を記録し、可変 source tree は入力にしない。
- A2 観点: (1) architecture gate は runner/measurement test/metrics の責務、依存、テスト可能性、既存 filter/record の副作用、byte slice 分離と program 順序を見る。(2) measurement/acceptance review は6×5×160の計時・照会出力、欠測と負例、全 EditMode/C/C' と証拠再利用の境界を見る。2担当には同じ base と同じ HANDOFF hash を渡し、互いの結果を見せない。目的レビューは目的/利用者の原文を変えていないため前 revision のレビューを再利用する。
- 目的・利用者の改訂、C' 予約担当の使用、A3凍結、B/C/C' の実行はこの A1 packet に含めない。

### 10.9 A2 指摘の統合（A3 凍結時の採否、履歴）

A2 初回: architecture gate は GPT-5.6-Luna、measurement/acceptance review は Claude Haiku 5.5。両者に固定 base `a34d482c836cc25decba2f26ab9d6985b4293a75` と同じ HANDOFF copy（SHA-256 `261a198971e93803a51a94d1d61d6728554c36e9f2aef788c2f8124a1851d2e9`）、同じ program copy（SHA-256 `fd0311454aa679c18a8b993553e0376fc3a16eb8c07d6b18c876104773a5b1b7`）を渡し、開始前の clean base・copy hash 照合を確認した。A2 は高コストモデルを追加していない。以下の初回所見を互いに共有せず統合した。

| 指摘 | 採否 | 統合内容・理由 |
|---|---|---|
| Architecture P1: request recorder に Tick 境界がなく、同 Tick の発行列を復元できない | 採用 | `BeginTick` / `EndTick` 相当を明示し、Runner `Observation` に Tick ごとの request identity/kind/priority を持たせる。記録 decorator は trace 専用 run のみで使い、時間計測 run から外す。 |
| Architecture P2: measurement/recorder file を base にある既存物と誤認する | 採用（記述を精密化） | 固定 A2 base `a34d482c` には両 file が無く、implementation head `cde8872c` には存在することを tree で確認した。改訂計画は implementation head にある file の責務変更を指し、base に存在すると主張しない。 |
| Measurement 1: §2/S2 と §10.4 の byte 合否が矛盾 | 採用 | revision 4 が置き換える旧 section/条件を明記し、今回の測定対象を時間・照会数に一本化。byte 数値・Profiler 代替を必須 record と leaf から除外する。 |
| Measurement 2: formal 6 leaf の Passed 条件が曖昧 | 採用 | 各 leaf に時間・照会の5反復、160 Tick、区間/窓、構造、run 完了と独立照合が揃う条件を列挙し、byte assertion を pass 条件から外した。 |
| Measurement 3: run と収束窓が別反復にも同一反復にも読める | 採用 | 各反復の時間計測 run は160 Tickで、対応する trace run と組にする。`c` と後続50 Tickは各 run 内で求め、別 run を継ぎ足さない。`c <= 109` を明記。 |
| Measurement 4: 設計上無い区間と欠測区間が混同 | 採用 | `not-applicable` / `measured` / `missing` を区別し、`missing` は必須区間の未成立とした。 |
| Measurement 5: 計時 run の IsLoaded 照会数の取得元がない | 採用 | backend の `IsLoadedCallCount` の tick 前後差を時間計測の外で読むと固定した。 |
| Measurement 6: Measurement 4 の区間分類と重複 | 不採用（重複） | 独立した追加条件ではなく Measurement 4 と同じ曖昧さを指すため、4へ統合した。 |
| Measurement 7: VFX inconclusive を人間がどう扱うか | 条件付きで採用 | 過去 PR の owner 受容を流用しない。inconclusive が実際に出た時だけ raw result を見て owner の明示判断を得るまで停止する。結果が無い段階で受容/拒否は推測しない。 |
| Measurement 8: file の既存/新規と base の範囲が曖昧 | 採用 | Architecture P2 と統合。 implementation head と A2 base の存在差を責務表に記録した。 |
| Measurement 9: move の停止 Tick が曖昧 | 採用 | Focus は Tick 0〜16 で x=0〜16、最初の固定位置 tick `s=16` と明記した。 |
| Measurement 10: byte unavailable の注入点と時間計測器の正の対照がない | 採用後に一部置換 | 初回統合時の synthetic unavailable 注入 seam は §10.10 item 3 で取り消し、byte 数値欄を拒否する record の検査に置換する。時間計測の正の対照は維持し、正式測定値に混ぜない。 |

この初回統合は測定結果や VFX suite の結果を仮定しない。後の変更・採否は §10.10 を正とする。具体的には Architecture P1 の recorder / Observation 変更は §10.10 item 5 に、Measurement 3 の各反復に対応する trace run は item 4 に置換される。人間の A3 凍結承認と B 開始承認は未取得であり、ここでは記録しない。

### 10.10 外部計画レビュー（PR #239 issuecomment-7428570401）の採否

外部レビューは revision 4 A1 draft（head `894191f1`）を対象にした静的レビューで、A3 の owner 承認・Phase C/C' の GO を代行しない。以下は統合版（この commit）に対する採否と根拠である。現 head の code は `git show cde8872c:...` と grep で照合した。

| 指摘 | 採否 | 統合内容・根拠 |
|---|---|---|
| 1. 固定入力に implementation head `cde8872c` の tree/diff を含める | 採用 | §10.8。base は差分の起点として残す。 |
| 2. byte 依存が陽性対照だけでなく全経路に及ぶ | 採用 | 現 head の `StreamingPolicyMeasurementTests.cs` は、冒頭の陽性対照（L93〜96 付近）、`unavailable` 判定（L176〜182）、空区間（L254〜257）、各 Tick（L272〜276）、分布と raw record に byte API・値を使う。revision 4 の実装ではこれらを全て削除し、marker だけを出す。陽性対照だけを外す案は採らない。 |
| 3. unused observer 注入基盤を要求していないか | 採用（計画から削除） | synthetic `unavailable` の test-only seam を削除。現 head に observer は無い。byte の有無は record validator の拒否で検査する（§10.4 負例）。 |
| 4. 二重 full workload | 一部採用 | trace run を反復ごとから条件ごと1本（反復1の時間 run と組）に縮小。時間 run の5反復は維持する。時間と照会の受入は時間 run だけで完結し、trace は要求列と P/Q 一致の検査に限る。 |
| 5. 不要な request recorder 再設計 | 採用（BeginTick/EndTick は作らない） | `StreamingRequestRecorder` は変更しない。要求は `controller.Tick` の呼出しでしか発生しないため、test の loop が `runner.Tick` の前後で件数を読めば Tick 境界になる。runner は時間の区間のため `Observation` に経過 ticks を加える（test-only）。 |
| 6. revision 4 の優先範囲と残存する旧条件 | 採用 | §10.4 の適用表。GO 文・再開条件・§5 の byte 記述を明示的に置換する。 |
| 7. leaf・filter と検証対象の整合 | 採用 | 負例・正の対照・record 拒否は既存 `S92_Aggregation` の本体に置き、通常 filter の期待集合を変えない。正式 leaf 名 `S92_AC5_6_Measurement` も変えない。 |
| 8. 全 EditMode の適用除外と 25 VFX inconclusive の境界 | 採用（決定） | B は代表条件の実疎通まで。C で固定 head に対し全 EditMode を1回実行し、適用除外は設けない。理由: test-only でも Streaming の benchmark は既存の test assembly と同じ run で検証する共通経路であり、個別の除外は判定 C の証拠範囲を owner 承認なしに狭める。25 VFX inconclusive は結果が出る前に受容も拒否も決めず、raw XML を提示して owner 判断まで GO を保留する（§10.6 の規則を維持）。 |
| 9. S-9-2-byte の直後着手と S-9-4a の非阻止 | 採用 | program §9 に bounded 試行（最大2経路、各々既知割当の正例確認まで）と、不成立でも S-9-4a を止めない規則を追記。 |

判断の残り: byte 値を今回の S2 の受入から除き、直後の S-9-2-byte へ送る。I1〜I3・S1・S3 と S2 の時間・照会・構造・trace の条件は維持する。owner の A3 凍結承認は 2026-12-05 に取得（§0）。

### 10.11 影響 A2 再レビューの統合（凍結時点の記録）

- 対象は計画 commit `a26a276a060baa3656fa3ce6f4c7f35d4b7bd76e`、実装 base `a34d482c836cc25decba2f26ab9d6985b4293a75`、head `cde8872c98c958ef175aceee11e875117a091665`。両担当は固定 HANDOFF、program、実装差分の hash と base/head tree を照合した。構造担当は GPT-5.6-Luna、測定担当は GPT-6-Luna の別 CLI session。測定担当と A1 は同じモデルであり独立性の制約がある。初回 A2 は GPT-5.6-Luna と Claude Haiku 5.5 の異なるモデルで実施した。
- 測定 P2: §10.9 の synthetic unavailable seam の採用記録と §10.10 item 3 の取消が矛盾して読める指摘を採用。§10.9 に後の置換を明記し、未使用 observer・注入口は作らない。
- 構造 1・2: 固定実装 head に byte 除去や trace 1 本/条件の変更がまだない指摘は、revision 4 の計画と実装済み事実を混同しているため、A3 の blocker としては不採用。これらは §10.4〜10.6 に定めた Phase B の必須変更であり、既存 head が満たすとは扱わない。B 完了後に実装と証拠を確認する。
- 構造 3: `Observation` に経過 ticks が未実装という事実は確認したが、追加は §10.5 に記載済みの B の計画であり、現 head が未実装という理由だけでは blocker としない。`controller.Tick` のみを Stopwatch で挟む実装位置は Runner 内とし、配送・oracle・P/Q snapshot は計時外とする。
- 上記は静的な計画レビューであり、実装・Unity 実行・判定 C / C' の証拠ではない。

### 10.12 凍結時の外部計画レビューの採否と凍結記録

- 対象: PR #239 の外部計画レビュー（issuecomment-7430210513、revision 4 A3 統合案 head `a268a6bc6ac3375081ae90e6a59f7c072c1cf1c1`）。レビューは凍結を支持し、追加の計画 blocker は無いと結論した。レビューは静的な計画確認であり、B/C/C' の GO、Unity 実行、固定 SHA の個別 tree 照合の代行ではない（レビューは GitHub API 404 のため固定 SHA の個別 tree を独自に再照合できなかったと明記）。
- 採用した点: byte の受入を後続 S-9-2-byte へ分離し、旧 NO-GO と欠測を履歴に残すこと。陽性対照だけでなく warm-up・空区間・各 Tick・分布・raw record から byte 依存を除くこと。不要な observer 注入口を作らないこと。時間 run 30件（4,800 Tick）と trace run 6件（960 Tick）の分離。各時間 run 自身の収束と50 Tick窓。既存 oracle/guard を保持し、新しい runtime API・計測基盤を足さないこと。
- 非blockerの B/C 引継ぎ（受入範囲は変えない）:
  1. 計時 4,800 Tick に加え、trace 960 Tick（6条件×160、反復1と対応）と、両 run 群の完了を独立照合する。既存の検証コードで足りれば再設計は不要（§10.6）。
  2. 10,000候補の160 Tick 保持、Unity の filter と `TestContext.Out` の出力経路が、このスライスで最も大きい実行可能性リスク。B で現 head の10,000候補 smoke を先に行い、成功しても C の合格にはしない（§10.6）。
  3. 全 EditMode の判定では、意図的な Explicit 非選択と必要 test の欠落・inconclusive を区別する（§10.6）。25 VFX inconclusive は実際に出た場合の raw 結果を見て owner が判断する。
  4. 計画の文書をさらに精緻化しても、実測の成立（保持・XML 一致）という残存リスクは解消しない。局所的な実装・テストの修正は受入境界を変えない限り B 内で完結させる。
- 凍結判断: owner が 2026-12-05 に「では凍結して」と承認。凍結対象は本 §10 の revision 4 で、受入境界（I1〜I3、S1、S3、受入 1〜4・7、時間・照会数・構造・trace の S2 条件、全 EditMode 回帰、byte の除外）は変更しない。凍結後の設計判断の変更は Phase A の新しい revision として扱う。
- 判定 C の照合 script は無く（§5、判定は XML と記録の独立照合）、凍結前の照合の試行は不要。機械向けの期待値・合成 fixture・script は本 slice に無い。
- 凍結版の Phase A snapshot: 凍結 commit の HANDOFF と S-9 program（`docs/handoff/STREAMING_S9_PROGRAM.md`）を収録し、取得案内 `handoff-guides/s-9-2/phase-a-revision4.md` に reference・期待 packageSha256・対象 base/head・所在 task を記録する。実値は tracked HANDOFF に書かない。
