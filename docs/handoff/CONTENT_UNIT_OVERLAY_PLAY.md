# SampleGame の単位の base に手元の編集と開いた Scene を重ねて遊ぶ — S4-4b-8

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-8。HANDOFF 名は着手の時に決めると program にあり、本書で `CONTENT_UNIT_OVERLAY_PLAY` に決めた）
- status: `D`（判定 C を完了（§7）。次は Phase D の owner のマージの判断。Phase A は revision 3 で凍結、implementation head `12a9f1fd`）
- branch: `claude/content-unit-overlay-play`（`develop` の `abad2229` から切った。PR の base は `develop`）
- implementation base commit: `abad2229`（`develop`、2026-12-08。S4-4b-6 の harvest と Harness の watcher のマージの後）
- implementation head commit: `12a9f1fd`
- A3 凍結記録: 承認者 owner（root）、2026-12-08、対象 Phase A revision 3（revision 2 の本文の AC-P2 (a)(c) と AC-U1 (b) の字面だけを直した本文。§5.1 の「revision 3」）。根拠: 動作確認の期待との差（§6）と発見 C の F-1（§7）について、進行役の「revision 3 で AC-P2 (c) の `bootstrap=` の行の期待の集合を `{common, OutGameScene, InGameScene}` に直し、起動の組 `{common, OutGameScene}` は入口の record の `bootstrapUnits` で (a) に読む項目として残す。同じ revision で AC-U1 (b) の字面を実の索引の順（深さ → 名前。B の test の期待）に揃える。判定の表・M・目的は変えない」という提案に owner が会話で「okです、、、」と答え、票がこれを同じ範囲の凍結の承認と定めた。revision 3 の変更はこの範囲に収まる（§5.1）。凍結版の commit はこの記録を含む commit（SHA は票の外で渡す）。revision 2 の凍結記録: 承認者 owner、2026-12-08、対象 Phase A revision 2（revision 1 の本文に、probe の asmdef `SampleGame.DependOnAll.Editor` へ `UniTask` の参照を 1 つ足して D-2 の形を保つ変更を入れた本文。§5.1 の「revision 2」）。根拠: Phase B の「A 再開」の停止の報告に owner が会話で「しゃーないすね、なんとなくすぐ終わりそうな気もするのでこのまま差し戻し頼む」と答え、票がこの指示を「probe の asmdef に参照を足して D-2 の形を保ち、AC-X1 と §3 の asmdef の行をそれに合わせて書き換える」範囲の凍結の承認と定めた。revision 2 の変更はこの範囲に収まる（目的・利用者・判定の表の答え分け・M の一覧・他の AC の意味を変えていない。§5.1）。凍結版の commit はこの記録を含む commit（SHA は票の外で渡す）。revision 1 の凍結記録: 承認者 owner、2026-12-08、根拠は外部計画レビュー 2 巡目の「阻害なし」と owner の「コメント来たので確認して、それ終わったら凍結しよ」
- risk: `normal`（program の行のまま。§2.3 の D-7 に理由）
- owner: root（依頼者）
- created: 2026-12-08
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位に分けた revision の供給元」（付随 asset の読みと複製の単位）・「単位の base に重ねる上書き」の確かめた範囲、[35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「単位に分けた revision の入口」の「重ねる経路」と「確かめた範囲」、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7（複製の単位を起動で揃える段）、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（SampleGame の単位の base に重ねる Play と、上書きだけが使う script の型）、program §8 の S4-4b-8 の行・§5.3 の結論・移送の項
- Phase A snapshot の取得案内・状態: 不要（A3 凍結 script・機械向けの期待値 file を置かない。offline の軸の答えは test の結果と §5 の誤った実装の patch の検査、実機の軸の答えは §5 の case の record で、期待は本文の規則から判定 C が導く）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。task `content-unit-overlay-play` に判定 C の実行担当の bundle（run-1）と判断担当の照合 script・出力の bundle（judge-1）の 2 つを `evidence stage` で置き、どちらも別 process の fetch で hash を確かめた。取得案内は main checkout の git 管理外の取得案内の置き場（進行役の起動指示で owner が指定した所）にある（引渡し先: Phase D の owner。file 名は進行役の最終メッセージで渡す）
- C' blind bundle の取得案内・状態: 不要（`risk: normal` で独立レビューと証拠の監査を省く。§5）
- 引継ぎ票:
  - **判定 C の出口（2026-12-08、進行役）:** 判定 C の実行担当と判断担当を別 session で起こし（どちらも Anthropic Claude Opus。独立性制約あり（同じ系列の別 session。共通の盲点がありうる））、判断担当の結果を §7 に写した。**次の Phase・役割:** Phase D（owner のマージの判断）。**引き継ぐ commit:** この票を含む commit（SHA は進行役の最終メッセージと PR #252 の状態ブロックで渡す）。implementation base `abad2229`、implementation head `12a9f1fd`。以下の票の項は経過の記録。
  - **Phase A revision 3 の出口（2026-12-08）:** 主担当は下の owner の指示の 2 つの字面（AC-P2 (a)(c)、AC-U1 (b)）だけを直して凍結した（§5.1 の「revision 3」）。§2.7 の判定の表・§5 の M の一覧と名指しの test・目的・検証経路は変えていない。§5・§2.7 には直した字面を引く所が無く、変えていない。**次の Phase・役割: 判定 C**（implementation head は `12a9f1fd` のまま。B の変更は要らない。実行担当と判断担当を別の session にする）。進行役は下の「進行役の手順」の 5 から続ける。**引き継ぐ commit:** この票を含む commit（Phase A revision 3 の凍結版。SHA は進行役が判定 C の担当の起動指示と PR #252 の状態ブロックの `引き継ぐ commit` 行で渡す）。判定 C の判断担当は AC-P2 (a)(c) と AC-U1 (b) を revision 3 の本文で読む。push はしていない。下の項目は経過の記録として残す。
  - **owner の revision 3 の指示（2026-12-08）:** 動作確認の期待との差（§6）と発見 C の F-1（§7）について、進行役が「revision 3 で AC-P2 (c) の `bootstrap=` の行の期待の集合を `{common, OutGameScene, InGameScene}` に直し、起動の組 `{common, OutGameScene}` は入口の record の `bootstrapUnits` で (a) に読む項目として残す。同じ revision で AC-U1 (b) の字面を実の索引の順（深さ → 名前。B の test の期待）に揃える。判定の表・M・目的は変えない」と提案し、owner が会話で「okです、、、」と答えた。**次の Phase・役割:** Phase A revision 3 の主担当（進行役が起こす）。上の 2 つの字面だけを直し（§2.5 の AC の本文と、それを引く §5・§2.7 の所）、§5.1 に revision 3 の記録を書き、§0 の A3 凍結記録を revision 3 にして、票を次担当の判定 C（implementation head `12a9f1fd` のまま。B の変更は要らない）に書き換えて凍結版を commit する（push はしない）。上の範囲を超える変更が要る時は凍結せず、案と理由を §5.1 に書いて commit し、止まる。凍結の後、進行役は「進行役の手順」の 5 から続ける。
  - **Phase B と動作確認の出口（revision 2、2026-12-08）:** B は §4 の (3)〜(6) と動作確認（E1〜E6 を 1 回。run `oc3`）を終え、implementation head を `12a9f1fd`（§0 の欄）に固定した。引き継ぐ commit はこの票を含む記録 commit（HANDOFF だけを変える。SHA は進行役が渡す）。**次の担当は発見 C**（§0〜§8 を読む。構造レビューは §2.7 の構造の軸と §5 の M の一覧）。動作確認の期待との差は 1 件（AC-P2 (c) の `bootstrap=` の行の名前。§6 の「動作確認」）。その行を出す製品の code は今回の差分の外（`ContentUnitStartup.FormatRegistered`。S4-4b-5 の物）にあり、凍結の字面を変えるのは凍結条件の読みなので、B では直さない。進行役は、この差を判定 C の読みに渡すか、Phase A の revision で字面を直すかを、発見 C の前に決める。push はしていない。B の動作確認の観測は判定の入力にしない（判定 C の実行担当が取り直す）。
  - **次の Phase・役割（revision 2 の凍結で書き換え）:** Phase B（§4 の (3) から。(1)(2) は `cc91a717` で実装済み）→ 動作確認 → 発見 C → 判定 C。`risk: normal` なので独立レビューと証拠の監査は省く（§5）。進行役は同じ起動のまま下の「進行役の手順」の 2 から続ける。Phase D（マージの判断）は owner が行う。
  - **引き継ぐ commit:** この票を含む commit（Phase A revision 2 の凍結版。SHA は進行役が担当の起動指示と PR #252 の状態ブロックの `引き継ぐ commit` 行で渡す）。implementation base `abad2229`。implementation head は §0 の欄（`未固定`）。
  - **Phase B の停止（2026-12-08、B の出口で書き換え）:** B は §4 の順の (1)(2)（D-1 と AC-U1）を実装して T0・T1 を流し、(3) probe の `RequestScene` で止まった。D-2 は probe が `SceneDirector.AddScene` を呼んで待たずに続きを付ける形だが、probe の asmdef（`SampleGame.DependOnAll.Editor`）は UniTask を参照せず、`AddScene` の呼び出しが CS0012 で compile できない（§6 に一次の観測）。asmdef の参照を足さず（AC-X1、AGENTS.md）、reflection を置かず（AC-X1）、§3 の外の file に責務を足さずに D-2 を満たす経路が無いので、[新しい事実の分類](../../.agents/skills/osm-workflow/references/phases-and-handoff.md#新しい事実の分類)の「A 再開」（計画外の依存。asmdef を含む）に当たる。(4) patch・(5) driver・動作確認は行っていない。
  - **進行役の停止（2026-12-08）:** 進行役は B の停止の commit の差分（§3 の file と本書だけ）を確かめ、probe の asmdef `SampleGame.DependOnAll.Editor` の `references` に `UniTask` が無いこと、`SceneDirector.AddScene` が `UniTask` を返すこと（`SceneDirector.Loading.cs` :38）を code で確かめた。revision 2 の凍結は owner の承認が要り、進行役の起動指示（owner は答えられない、判定 C の記録で止まる）の範囲の外なので、Phase A を起こさずにここで止まった。発見 C・判定 C は行っていない。
  - **owner の差し戻しの指示（2026-12-08）:** 進行役の停止の報告に owner が会話で「しゃーないすね、なんとなくすぐ終わりそうな気もするのでこのまま差し戻し頼む」と答えた。進行役は同じ起動のまま Phase A revision 2 の担当を CLI で起こし、凍結の後に下の手順の 2 から続ける。
  - **以下は進行役と担当の手順（revision 1 で凍結し、revision 2 でも変えない。B は §4 の (3) から実装する）:**
  - **読む範囲:** 進行役は §0・§2・§3・§4・§5 と、[SKILL.md](../../.agents/skills/osm-workflow/SKILL.md)、[flow.md](../../.agents/skills/osm-workflow/references/flow.md)、[phases-and-handoff.md](../../.agents/skills/osm-workflow/references/phases-and-handoff.md) の「引継ぎ票」「動作確認（Phase B の後）」「PR 状態ブロック」「実行担当と判断担当」、[review-evidence.md](../../.agents/skills/osm-workflow/references/review-evidence.md)、[Harness README](../../tools/Harness/README.md) の実機の検証の scenario と停止規則。各担当は SKILL.md の「作業ごとの読み先」の表のとおり。
  - **進行役の手順:**
    1. 開始の照合: 渡された SHA と HEAD が一致し、作業 tree が clean で、branch が `claude/content-unit-overlay-play`。PR #252 の状態ブロックの `引き継ぐ commit` が同じ SHA。§0 の A3 凍結記録・対象 revision・票の次担当 B を確かめる。他の `Unity.exe` が動いていないか CIM で確かめ、動いていれば記録して終わるまで待つ（人や他の session の Unity を止めない）。
    2. Phase B の担当を起こす。B は main checkout の同じ branch で §4 の順に実装し（revision 2 では (3) から。(1)(2) は `cc91a717` で実装済み）、T0・T1（§5 の起点 filter）を流し、§6 に実装の結果と「AC の小項目 → test の完全名（TestCase ごと）→ 名指しの M を殺す assert の行（落ちた所か、`[Timeout]` で落ちる型）」の対応表と、game の log の file の書式と時刻の読み方（§5 の「Error の数え方」）を書く。続けて §5 の検証経路の動作確認（E1〜E6）を 1 回流し、§6 の「動作確認」に対象 head・コマンド・生の観測・期待との差を書く（合否は書かない）。§4 の「Phase B から Phase A へ差し戻す条件」に当たる観測が出たら止まって §6 に書く。実装と票を commit する（票の書き方は phases-and-handoff.md「引継ぎ票」の (a) か (b)）。push はしない。
    3. B の process の終了を待ち、commit を確かめる（差分が §3 の file と HANDOFF だけ、implementation head の欄が規則どおり）。branch を push し、PR の本文の要約と状態ブロックを B と動作確認の完了に更新する（PR は Draft のままでよい）。
    4. 発見 C の担当を起こす（新しい session、B の会話を渡さない）。発見 C は §2.7 の構造の軸の項目と §5 の M の一覧（構造の M-7〜M-10 を含む。各 M を殺す assert が名指しの test にあるか）を含む構造レビューの記録と、阻害・非阻害の指摘を最終メッセージで返す。進行役が §7 に写して commit する。阻害の指摘があれば B を起こし直して修正させ（修正 1 巡につき 1 commit）、発見 C には修正差分だけを読ませる。B と発見 C の往復は phase-c.md の上限（4 巡）まで。
    5. 判定 C: 実行担当と判断担当を別の session にする。実行担当は implementation head で (a) 全 EditMode 回帰 1 回（`pwsh tools/run-tests.ps1`、空 filter）、(b) head から作った捨てる detached worktree で、共用の基準 run 1 回と M-1・M-2・M-4 の patch を 1 件ずつ当てた名指しの test の run（patch は凍結版 §5 の M の文から自分で書き、製品の code だけを変える）、(c) 実機の case E1〜E6 を driver で 1 回（§5 の検証経路。保存する証拠を全て退避する）。Unity の実行は直列にする。証拠は review-evidence.md に従って `evidence stage` で固定する（task `content-unit-overlay-play`。`content-unit-prefetch-r2` は使い回さない）。判断担当は実行担当の process が終わった後に起こし、bundle を取得して、凍結版の本文から照合 script を書き（§5 の「判定 C の照合 script の方式」）、§2.7 の表で軸ごとに成り立つ・成り立たない・分からないと戻り先を出す。AC-P3 (d) の前提（script の file の競合）と AC-O1 (d) の anchor を判断担当が自分で確かめる。判断担当は Unity を実行しない。進行役が §7 に写して commit・push し、状態ブロックを「判定 C 完了」にする（結論は状態ブロックに書かない）。
    6. NO-GO なら、§2.7 の戻り先が B の時だけ B に修正させ、修正差分の発見 C と、[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)で決めた範囲の判定 C をやり直す。「取り直す」の行は判定 C の実行担当を起こし直す。戻り先が Phase A の時と、§4 の差し戻しの条件に当たった時は、事実と一次証拠を §7 に書いて止まる（設計を足さない）。
    7. 止まる時と終わる時: §0 の票を次の担当（Phase D の owner、または止まった理由）へ書き換えて commit・push し、PR の状態ブロックを更新し、最終メッセージに経過・各担当の結果・未完了の事・flow.md の「効果の測定」の値を書く。
  - **担当の起こし方（owner の指定、2026-12-08）:** 担当は進行役が CLI で background に起こす（`claude -p --model opus --permission-mode auto --output-format stream-json --verbose -n <名前> "<指示>"`。launcher で `[Console]::OutputEncoding` と `$OutputEncoding` を UTF-8 にしてから呼ぶ。start_session のカードは使わない）。Claude の担当は Opus。**Fable と、Codex の astra・sol は使わない（owner、2026-12-08）。** Sonnet・cursor-agent・cursor[bot] も使わない。本スライスは独立レビューと証拠の監査を省くので、別系列の担当は置かない。担当への指示は「`docs/handoff/CONTENT_UNIT_OVERLAY_PLAY.md` の §0 の引継ぎ票に従って <Phase と役割> を行う。引き継ぐ commit は <SHA>。」と、役割に固有の入力（worktree・bundle の取得案内の所在）だけにする。担当の完了は result の行ではなく process の終了で待つ（result の後も process が生きている間は `--resume` しない）。発見 C・判定 C は B と同じ model の別 session で、「独立性制約あり（同じ系列の別 session。共通の盲点がありうる）」と記録する。
  - **担当に共通の非対話の前提:** owner は答えられない。担当は確認を求めず、停止規則で止まる。他の担当を起こさない。B 以外の担当は HANDOFF を編集せず、commit・push・PR へのコメントをしない（記録・push・状態ブロックの更新は進行役）。結果は最終メッセージに全部書く。Unity を伴う run は `Start-Process` で切り離し、10 分以内の前景の確かめを繰り返して待つ。run の終わりを待たずに turn を終えない。Unity の終了の stall は [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の停止規則で止め、止めた run も XML・結果 file が揃っていれば証拠にする。既知の受容（`-nographics` の VFX の `Inconclusive`、content build の staging の `Directory.Move` の access denied、終了の stall、`Main thread operation timed out` の 1 句）は差し戻しにしない。担当が自分で開いた Editor は、未保存の変更を確かめてから閉じる。
  - **必要な権限:** main checkout の読み書きと branch への通常の push（進行役だけ。force push と develop・main への push はしない）、Unity 6000.6.9f1 の batch 実行と窓のある Editor の起動、Artifact Storage の通常操作（fetch・stage・inspect。AGENTS.md の Artifact Storage の通常操作の必読文書を先に読む）。資格情報の操作が要る時は止まる。
  - **停止規則:** 凍結条件（§2）を変えない。設計判断が要る時・凍結済みの条件の意味が変わる読みが要る時は止まって §7 に書く。§3 に無い Scene・Prefab・SceneResource・map の asset を変えない（`Title`・`Result` の変更は検証用の patch の中だけ）。機械向けの期待値・照合 script の本体を git に入れない。
  - **引き渡さないもの:** 前の担当の会話。発見 C に B の会話、判定 C の判断担当に発見 C の会話を渡さない（記録された §6・§7 と bundle は読んでよい）。

### 実測の方法

- base `abad2229` の main checkout（clean）で code と文書を読んだ。行数は `wc -l`。Unity の build・test・窓のある Editor は使っていない。
- code の調査は同じ系列の subagent 2 件（読むだけ。手元の編集の経路と、開いた Scene の経路・script の型）に頼み、結論のうち設計に使う物（付随 asset の読みが供給を通らないこと、複製の load が単位を揃えないこと、snapshot の経路で先読みが始まらないこと、`ResultScene` の Stable で Session を出ること、付随 asset を持つ node）を主担当が code で確かめた。
- revision 3（2026-12-08）: 引き継いだ `ee9d80cb` の main checkout（clean）で、`ContentRevisionIndex.Read` :325-326（単位を深さ → 名前で並べる）、`ContentUnitStartup.FormatRegistered` :461-466 と initializer :865-869（`Install` が返った後に登録済みの全単位を出す）、B の test の期待（`ContentUnitStartupSnapshotUnitsTests` :21、:65-66）を読んだ。Unity は使っていない。
- revision 2（2026-12-08）: 引き継いだ `06bfa8f2` の main checkout（clean）で、§6 の「Phase A へ戻す事実」を code と asmdef で確かめた（`SceneDirector.Loading.cs` :38-47 の `AddScene` の型、`SampleGame.DependOnAll.Editor.asmdef` の `references`、SampleGame の他の asmdef の `UniTask` の参照、`unity/Assets/README.md` の依存図 :78-103、`tools/contract-audit.ps1` に asmdef の参照の検査が無いこと）。Unity は使っていない。
- 計画の入力: program §8 の S4-4b-8 の行、§5.3 の S4-4b-4・S4-4b-5・S4-4b-6 の結論、「S4-4b-4 から移送した入力」の S4-4b-8 の (1)〜(3)、「S4-4b-5 から移送した入力」の S4-4b-8 の項（「S4-4b-7 から移送した入力」の判定 C の運用の (1)）、「S4-4b-6 から移送した入力」の判定 C と証拠の運用の (1)〜(7)。
- 読んだ code（主な物）: `PlayEntryInterceptor`（:133-193、:267-340）、`PlayEntryTransaction.Proceed`（:341-419）、`PlayEntryDecision.DecideSnapshot`（:284-359）、`PurposeLaunchSettings`（:84-135）、`PlayEntryCandidates`（:142、:158-161）、`SampleGameContentBuild.OverlayPorts`（:141-215）、`ContentOverlayPlanner`（:115-145）、`ContentUnitBaseRecord`（:53-150）、`ContentUnitOverlayRequirement`（:192-207）、`ContentUnitAcquireStep`（:110-119）、`ContentUnitStartup.Install`（:304-399）、`AbstractApplicationInitializer`（:469-513、:646-660、:855-863、:926-975）、`RegisteredDirectoryRoute`（:141-199）、`ContentRequestLoader`（:65-154）、`SceneDirector.Loading`（:186-211、:451-452、:657-691）、`SceneBase`（:49-61、:176-198）、`AssetManagement.ContentDirectory`（:81、:128）、`ContentDirectorySession.ResolveForLoad`（:104-128）、`SeasonMajorEventScene.OnLoadedImpl`（:102-136）、`ResultScene`（:39-44）、`SampleGameUnitPlayProbe`、`tools/s44b5-samplegame-units.ps1`、`tools/s43a-local-origin.ps1`（:51、:476-487）。

## 1. 目的と対象外

- 目的: SampleGame の開発者が、単位に分けて出した SampleGame の revision を base にして、今の操作のまま Play ボタンで、手元の編集（経路 Built + local edits）と開いている Scene（経路 Built + open scenes）を重ねて遊べるようにする。重ねた Play でも、編集した物と開いた Scene は手元の版で出て、Play の途中で後から足した単位がそれを隠さず、上書きだけが使う script の型の物も正しく読め、Play の前に取るのは起動に要る単位と編集の正しさに要る単位だけにとどめる。
- 利用者: SampleGame を Editor で作る開発者（経路を選び、Scene を開いて、Play ボタンを押す人）。
- 対象外:
  - 同じ id で bytes の違う shader の描画（S4-4b-9）。
  - 先読み（S4-4b-6 の先読みは初回 Scene の後に始まり、snapshot の経路は初回 Scene を置かないので始まらない。§2.8）、待ちの短縮（S4-4b-10・S4-4b-11）。
  - HTTP の取得元（S4-3b-2）、Player（S4-5）、Domain Reload 有効の Play（S4-4d）、取得の途中の失敗と cache の片付け（S4-3c-2）。
  - 上書きの積み直しと 2 つ以上の上書き（S4-4b-4 の対象外のまま）。
  - 付随 asset の読みを要求の時点の単位の追加に繋ぐこと（content 入口の契約の変更。§2.3 の D-1 の退けた形 (b)）。
  - 宣言 `spring-full` 以外の宣言の実 build（S4-4b-5 と同じく layout だけ）。
- 現況（base `abad2229`）:

| 部品 | 今あるもの | 実データの Play ボタンで確かめていないこと・欠け |
|---|---|---|
| 入口の重ねる経路（`PlayEntryDecision`・`PlayEntryTransaction`・`PlayEntryInterceptor.RunOverlay`） | 単位の候補で Built + local edits と Built + open scenes を拒まず介入する。手順は未保存の asset の確認 → 複製 → `Refresh` → 上書きの段 → 1 回の ledger → 計画の公開 → `EnterPlaymode`（S4-4b-4） | 実際の Play ボタンで単位の候補に重ねたことが無い（S4-4b-4 は合成 fixture で入口の offline の test と、test が作った key の Play だけ） |
| 上書きの段（`SampleGameContentBuild.OverlayPorts` の単位の overload） | `Prepare` が実の SceneResourceMap を materialize し、計画の単位の overload が記録の和から R を導き `UnitOverlayBaseUnitsValue` を要約に写す | 実データの記録の和（`common` の定義の asset 446 件、2 単位に複製された `DemoCellLit.mat`）で通したことが無い |
| 起動（`ContentUnitStartup.Install`） | bootstrap の組の登録 → `onInstalled` → 起動の組の残りを供給で足す → 上書きの層、の順（:304-391） | 起動の組の残りを供給が実の取得元から取る経路を実データで通したことが無い |
| 開いた Scene の複製（snapshot の供給元） | route は snapshot → 上書き → 単位の順（`RegisteredDirectoryRoute` :141-163）。複製の load は `AlreadyLoadedScene` の経路で `PrepareAsync` を呼ばない（`ContentRequestLoader` :65-66、:141-154） | **複製の load は複製の単位を登録しない。** Scene の付随 asset の読み（`SceneBase.LoadAttachedAssetAsync` → `AssetManagement.LoadContentAssetAsync` → `ContentDirectorySession.GetObjectKey`）は loader と供給を通らず、その単位が未登録なら `EntryMissing`（`ContentDirectorySession` :104-128）。13 章はこの読みを「Scene を loader で準備したので単位は登録済み」という host の規約に置く（13 章 :658-661）が、複製はこの前提を破る |
| 先読み（`ContentUnitStartup.StartPrefetch`） | 初回 Scene の段の後だけで始まる（`AbstractApplicationInitializer` :503-513） | snapshot の経路（両方の重ねる経路）は初回 Scene を置かないので、先読みは始まらない（観測の事実。§2.8） |
| 上書きだけが使う script の型 | 上書きの層の後から足した単位の script をまとめた file は、上書きの file と native の id が同じで bytes が違いうる（実測の事実「同じ revision の単位を load の後に足す」、13 章 :190）。R は script の file を数えない（13 章 :272） | 上書きの層の上に単位を足した後に、上書きだけが使う型の物を読んだことが無い（13 章 :292、実測の事実 :410） |
| probe（`SampleGameUnitPlayProbe`） | log の記録器・入口の record・load の記録・installed の単位・Title の開始の操作 | 任意の Scene を要求する口が無い。probe の asmdef `SampleGame.DependOnAll.Editor` は `UniTask` を参照せず、`UniTask` を返す `SceneDirector.AddScene` を呼べない（revision 1 の Phase B の一次の観測。§6） |

- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの（誰がいつ） | 機械が決めるもの | 目的からの正当化 |
|---|---|---|---|
| UC1 手元の編集を重ねて Play（Built + local edits） | 経路と RunPurpose（今のまま。窓の操作、実行時）、開いておく Scene（今のまま）、未保存の asset の確認への答え（今のまま） | 単位の候補、記録の和、上書きの root、起動の組、置く key | 目的は「今の操作のまま」。新しい入力は 0 |
| UC2 開いた Scene を重ねて Play（Built + open scenes） | 経路と RunPurpose、開いておく Scene（今のまま） | 単位の候補、複製、**複製の単位（本スライスで起動が索引から導いて揃える）** | 複製の単位は索引が決めるので利用者に選ばせない |

自己点検: 目的は「今の操作のまま」。利用者の新しい入力は 0。複製の単位と起動の組は機械が導く。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **単位の base:** 単位に分けた revision の候補（35 章「単位に分けた revision の入口」）。SampleGame では `spring-full` の 4 単位（`common`・`OutGameScene`・`InGameScene`・`Season_Spring`）。
- **起動の組:** 上書きのある単位の Play で上書きより前に登録する単位（bootstrap の組 ∪ R ∪ 祖先。S4-4b-4 の D-5）。値は `content:unitOverlayBaseUnits`。
- **後から足す単位:** 起動の組の外で、Play の途中の要求で供給が足す単位。上書きの層より後に登録される。
- **複製:** 経路の snapshot が開いている Scene から作る Play の前の写し（35 章の行 8）。
- **複製の単位:** 複製の Scene の identity の entry を索引が置く単位（`ContentRevisionIndex.FindUnitOf`）。
- **付随 asset:** SceneResource の node が宣言する asset（`AttachedAssetDescription`、key は `<owner>:<name>`）。Scene は自分と祖先の node の付随 asset を名前で読む（`SceneBase.LoadAttachedAssetAsync`）。
- **上書きだけの型:** base の build に無く、上書きの build だけが使う script の class。

### 2.2 理想の形と根

- **理想:** 単位の base に重ねた Play は、単位に分けない base に重ねた Play と、どの読みにも同じ答えを返す。利用者は base が単位かを意識せず、Play の前の取得は起動と編集に要る単位だけで、後から足す単位は手元の版を隠さない。
- **根 1（code で確かめた欠け）:** 付随 asset の読みは「Scene の単位は loader の準備で登録済み」を前提に供給を通らないが、複製の load は準備を通らないので、複製の単位が未登録のまま付随 asset を読みうる。前提を崩したのは複製の経路の方なので、複製の経路が前提を満たし直すのが根に近い。
- **根 2（未知）:** 上書きの層の後から足した単位の script をまとめた file が、上書きだけの型の解決を奪うか。Unity の登録の後勝ちは root の要求で測ったが（S4-4b-0 の O-B）、script の file は R に数えておらず、測っていない。
- **根 3（未通過）:** 入口・上書きの段・起動の段の実データの経路を Play ボタンから通したことが無い。

### 2.3 設計の決定（担当が決めた物。理由つき）

- **D-1 単位の session で複製を要求する前に、複製の単位を供給で揃える。**
  - 起動（`AbstractApplicationInitializer`）は、snapshot の計画が複製を要求する時（`snapshotPlan.RequestsSnapshotScenes`）で、content directory の session が単位の session の時、**段 `intake-editor-snapshots`（複製の物理の load）の前に**段 `ensure-snapshot-units` を置き、その完了を await してから取り込みと要求へ進む（並行に起こさない）。段は、要求する複製（`snapshotPlan.Requested`）の identity ごとに索引の `FindUnitOf(Scene, identity, representation)` で単位を引き（表現は loader の単位の供給元と同じ規則で引く: 起動の設定の表現（`content:representation`）で引き、その表現の entry が無ければ Full で引く。正確な fallback は `RegisteredUnitsProvider` :79-106 と同じにし、Phase B が §6 に写す）、引けた単位のうち登録済みでない物を索引の順に重複なく供給の `EnsureRegisteredAsync` で揃える（祖先は供給が足す。cache にあれば取得元を開かない。取消は起動の token）。
  - **取り込みの前に置く理由（A2 の AG-1）:** 複製の unload は取り込みと要求の 2 段がそれぞれの catch で行い、起動の失敗の後始末は Unity の Scene を unload しない（:594-596、:630-635、:656-664）。複製を load する前に揃えれば、この段の失敗で片付ける複製が無く、後始末は今の経路のままで足りる。取り込みと要求の段の中身と順は変えない。
  - 単位を引く関数と揃える順は Runtime の `ContentUnitStartup` の internal static（`EnsureSnapshotUnitsAsync(session, identities, token)`。登録済みでなく揃えた単位の名前の列を索引の順に返す。既に登録済みの単位は含めない）に置き、initializer は呼ぶだけにする（offline の test が同じ関数を通す。S4-4b-4 の D-6 と同じ理由）。initializer は段の終わりに 1 行 `[AppInit] Editor play snapshot units: ensured=<揃えた単位の名前を , で連ねた値、無ければ -> skipped=<索引に無い identity の数>` を `Debug.Log` で出す（書式は `ContentUnitStartup` の internal の関数 1 つに置く）。複製の要求の log の行（`[AppInit] Editor play snapshot request:`）は `AddScene` の終わりの後に出て、要求の中の祖先の load でも供給の行は出るので、揃える段が複製の取り込み・要求より前に走ったことを観測できるのはこの行だけである（行は取り込みの log の行 `[AppInit] Editor play snapshot intake:` より前に出る）。
  - 索引に無い identity（base に無い新しい Scene の複製）は飛ばす（複製そのものは snapshot が答える。その node の付随 asset は base に無いので、今の契約どおり読みの時点で答えが決まる）。単位の session でない時（目的 build・directory の path）は何もしない（今の経路を変えない）。
  - `EnsureRegisteredAsync` の失敗は起動の失敗にする（今の起動の組の残りの失敗と同じ規則。単位だけの複製なしの Play へやり直さない）。段は複製を load する前なので、起動の失敗の後始末は今の経路のままで片付く物が残らない。Play の終了による取消（`OperationCanceledException`）は今の起動と同じく取消として扱う（:520-523）。単位の session なのに供給が付いていない（`Supply` が null）時は `InvalidOperationException` で起動の失敗にする（A2 の AG-2。`Install` は `onInstalled` の前に供給を付けるので、通常は起きない防御）。
  - **判定の所有（A2 の AG-4）:** 単位の session かを決めるのは initializer（段の有無と log のため。今の `StartPrefetch` の呼び方 :503-505 と同じ形）で、関数は単位の session でない時に何もしない防御を持つ。
  - 上書きのある単位の Play では、起動の組は `Install` の中で上書きより前に揃い、この段は上書きの層の後（`Install` の後）に走る。この段が足す単位は後から足す単位と同じ扱いで、上書きの root と native の id が重なれば今の追加の検査が `EntryAmbiguous` で拒む（S4-4b-4 の D-1・D-7。R の導出が正しければ起きない）。
  - **退けた形:** (a) 何もしない（SampleGame の今の木では、複製の祖先の `Season_Spring` の子 `Spring_Lighting` が loader で先に載って単位を揃える見込みで、付随 asset の読みが通りうる。しかし通るかは load の順に依り、規約の前提を満たす者が居ない）。(b) content 入口（`AssetManagement.LoadContentAssetAsync`）を、未登録の単位の `EntryMissing` で供給へ繋ぐ（付随 asset の全ての読みが要求の時点の取得を持つ。13 章の content 入口の契約と gate の順を全ての host で変え、本スライスの問いに要らない）。(c) 複製の load（`LoadAlreadyLoadedSceneAsync`）で単位の供給元の `PrepareAsync` を呼ぶ（snapshot の候補は単位の供給元の物でなく、loader が別の供給元の準備を呼ぶ形を作る）。(d) 起動の key で複製の単位を入口から渡す（入口は索引を引けるが、Runtime が既に索引と供給を持ち、key を足すと入口と起動の 2 か所で同じ導出をする）。
- **D-2 実機の case は SampleGame の Editor の型つきの probe と driver で行う（S4-4b-5 の D-5 の形のまま）。** probe に足すのは 2 つの method。(i) `RequestScene(identity, observedObject)`: `AppInitializer.CurrentSceneDirector` の public の `AddScene` を `CancellationToken.None` で呼び、待たずに続きを付け（A2 の AG-5）、送った事実と時刻を返す。要求ごとの記録を probe の static に保持する。記録は、送った時刻、要求の終わり（`Succeeded`・`Faulted`（例外の型と message）・`Canceled`、終わっていなければ `Pending`）、`SceneDirector.OnSceneEvent` で見たその identity の状態の遷移の列、`Loaded` の通知の時点で `GetContentLoadRecord(identity)` から取った候補（`ProviderId`・`SourceKind`・revision。record は `Loaded` の遷移より前に付く: `SceneDirector.Loading` :733 と :554。Scene が unload された後も記録に残る）、同じ時点で `observedObject`（空でなければ）の名前の GameObject を探した component の観測（見つかったか、`GetComponents<Component>()` の null の数（missing script の数）、null でない component の型の完全名の列。型は名前の文字列で比べ、D-3 の型を compile-time に参照しない。patch の無い checkout でも compile させるため）。購読は `AddScene` を呼ぶ前に付け、要求の記録が `Stable` か unload に達した時、要求が `Faulted`・`Canceled` で終わった時、記録器の停止で必ず外す（外部計画レビュー 2 巡目の非阻害）。(ii) `ReadRequest(identity)`: その記録を返す（無ければ `requested=false`）。要求の失敗は記録の `Faulted` と Error の log の両方に残る。記録は区間の後に読めるので、`ReadScene` の一過性の polling に依らない（外部計画レビュー rev1 の P1-2）。driver（`tools/s44b8-samplegame-overlay-play.ps1`、新規）は §9.1 の基盤の上に case の列・設定・操作の送り方・待ち・退避だけを持ち、reflection を置かない。
  - **probe の asmdef の参照（revision 2）:** `AddScene` は `UniTask` を返し、引数 `afterOnLoadedTask` が `Func<UniTask>?` なので、probe の asmdef `SampleGame.DependOnAll.Editor` の `references` に `UniTask` を 1 つ足す（ほかの参照は足さない）。依存の向きは Game → Framework と第三者の package のままで、`UniTask` は SampleGame の Runtime の asmdef（`Common`・`InGame`・`OutGame`・`DependOnAll`）と `SampleGame.Tests.Editor` が既に参照している。`unity/Assets/README.md` の依存図は SampleGame の asmdef の第三者の package の参照を載せず、`DependOnAll.Editor` の行も無いので、図は変えない。退けた形: (a) Scene の要求の口を SampleGame の Runtime に置く（検証のためだけの口を製品の game の assembly に足し、§3 の外の file に責務が増える）。(b) `AddScene` の呼び出しを driver の eval に移し、probe を要求の記録の口だけにする（eval の code は compile の検査を通らず、要求と記録の購読の順（購読を `AddScene` の前に付ける）を 1 か所で持てない）。(c) reflection で呼ぶ（AC-X1 が禁じる）。
- **D-3 手元の編集は固定 patch 1 つ（`UnitOverlayPlayEdits/overlay-script.patch`、新規）で当てる。** patch は (i) `SampleGame.Common` の asmdef（`unity/Assets/SampleGame/Common/`。`Title`（OutGame）と `Result`（InGame）の両方から使え、Editor の依存が無い。A2 の AG-6）の folder に、新しい `MonoBehaviour` の型（以下 `OverlayScriptMarker`。名前は Phase B が決め、§6 に写す）を足す: string の serialized field を 1 つ持ち、`Awake` で `[OverlayScriptMarker] scene=<Scene 名> marker=<field の値> type=<GetType().FullName>` を `Debug.Log` で 1 行出す（Editor・test・Verification の assembly に置かない。上書きの build が使う型にする。file の先頭に `#nullable enable`）。(ii) `Title.unity`（`OutGameScene` の単位）に、この component を持つ GameObject（名前 `OverlayMarker-Title`）を 1 つ足し、field を `title-overlay` にする。(iii) `Result.unity`（`InGameScene` の単位）に同じ形の GameObject（名前 `OverlayMarker-Result`）を足し、field を `result-overlay` にする。
  - **選んだ理由:** `Title` は OnDemand（`Title.asset` の `_loadType: 0`）で、snapshot の Play は初回 Scene を置かず `OutGameScene` も Title を要求しないので、Title は起動の後に probe の `RequestScene("Title")` で載せる（S4-3a・S4-3d の driver も Title を明示に要求した。A2 の CX-2）。後から足す単位が無い時点で上書きから載るので対照になる（`RequestScene("Title", "OverlayMarker-Title")`）。`Result` の単位 `InGameScene` は R に入り起動の組の残りとして供給が実の取得元から取る（起動の段の取得の経路を通す）。`Season_Spring` は R に入らず、季節に入る時に上書きの層の後から足される。`Result` は季節に入る流れで載らない（`ResultScene` は Session の終わりの Scene）ので、probe が季節に入った後に要求すれば、上書きの層の後に単位を足した後に上書きの root を初めて載せる順になる（根 2 を測る順）。marker を型の `Awake` が出すので、Scene が Stable のままか直ぐに抜けるか（`ResultScene.OnStabledImpl` は Session を出る）に依らず log の記録器が受ける。script が解決できなければ `Awake` は走らず、Unity は missing script の Warning を出す。marker の行と Warning は帰属が弱いので（Warning が GameObject の名前を持たない形もある）、component の解決は probe の要求の記録の component の観測（`Loaded` の時点の null の数と型の完全名）で直接に読む。
  - patch は `Scene`・`Prefab`・`SceneResource`・map の asset を git に変えない（patch は検証用の checkout に case の間だけ当たり、基盤が戻す）。置き場は既存の `SampleGame/Tests/Editor/Build/PlayerOverlayEdits/` の隣（`.meta` を付ける）。
- **D-4 開いた Scene の case は `Spring_Event_MultiCellProof.unity` を 1 つだけ開く。** その node は `Season_Spring` の単位にあり、付随 asset `Burst`（VFX）を持ち、`SeasonMajorEventScene.OnLoadedImpl` が付随 asset を名前で読む（失敗すると `Major event VFX source failed to load` を Error で残す。:117-127）。SampleGame で付随 asset を持つ node は、この Event・`Spring_Events_4_2`・`InGameSession` の 3 つで、`Season_Spring` の単位の Scene を開く利用者の操作として最も単純な物を選んだ。初回 Scene は置かれないので、起動は複製の要求から始まる（35 章の行 8）。
- **D-5 起動の組の大きさは、実の Play 1 回と、E1 の出力からの offline の数えで測る（合否に使わない値と、合否に使う値を分ける）。** 合否に使うのは D-3 の編集の Play の起動の組（§2.5 の AC-P2）。代表の編集ごとの起動の組の大きさ（program の行の問い）は、判定 C が E1 の出力の各単位の `transport.json`（`sourceClosure`）から、次の規則（S4-4b-4 の D-5 と今の計画の導出 `ContentUnitBaseRecord`・`ContentUnitOverlayRequirement`・`ContentOverlayPlanner` :228-240 を書き下した物。A2 の CX-6）で数え、証拠に残す（AC-M1。数の大小は合否にしない）: (1) 記録の和は全ての単位の `sourceFiles`・`sourceClosure`・`index` の和で、同じ path の `sourceFiles` の sha256 が違う・宣言の名前が違う・`index` の和が索引の root の和と違う・同じ GUID の path が違う、のどれかがあれば和は `Present` でなく、R は索引の全ての単位。(2) 編集は、記録の和の `sourceFiles` の path の今の sha256 が記録と違う物（`Changed`）と GUID の path が違う物（`Moved`）で、新しく足した file（`Added`）は G に入れない。(3) 上書きの root は閉包に編集した asset を持つ root から、開いた Scene として届ける root と作り直せない root を除いた物。(4) G = 上書きの root の GUID ∪ 編集した asset の GUID、R = 単位ごとの閉包（その単位の全ての root の閉包の asset の和）が G と交わる単位、起動の組 = `WithAncestors(bootstrap ∪ R)` を索引の順に並べた物。代表の編集は次の 5 つ: (a) `Title.unity`、(b) `Spring_Cell_0_4.unity`、(c) `Assets/SampleGame/InGame/InGameSession/Seasons/Materials/DemoCellLit.mat`、(d) SceneResource の定義の asset 1 つ（`Spring_Cell_0_4.asset`）、(e) D-3 の patch の組（`Title.unity` と `Result.unity`）。(a)〜(d) は開いた Scene を置かない形で数え、(e) は実の Play と同じく開いた Scene `OutGameScene` を届ける root として除いて数える。実の Play の (e) と offline の (e) が同じ答えになることを AC-M1 で照合する（数えの規則を実の計画と結ぶ）。
- **D-6 判定 C の運用の移送の項の扱い。** 「S4-4b-7 から移送した入力」の (1)（上書きの digest を測定の土台に置く時は Play ごとに計る）は、本スライスが Play をまたいで上書きの digest を比べないので当たらない（上書きの identity は Play ごとに登録の行から読む）。「S4-4b-6 から移送した入力」の (1)〜(7) は §5 の判定 C の手順に取り込む。
- **D-7 risk は `normal`。** Runtime の変更は起動の 1 段（既存の供給の `EnsureRegisteredAsync` を、既存の起動の組の残りと同じ規則で複製の単位に呼ぶ）で、状態・寿命・所有者・並行処理・公開 API・asmdef の依存を変えない。目的 build と directory の path の起動は通らない分岐で変わらない。SampleGame の変更は検証の probe の 2 method（要求と、要求の記録の読み）と、その probe の asmdef への `UniTask` の参照 1 つ（revision 2。D-2）と driver と patch。

### 2.4 このスライスの問いと、進める最低条件

- **このスライスが答える問い:** SampleGame の単位に分けた revision を base に、実際の Play ボタンで、経路 Built + local edits（Save・Refresh・上書きの段の `Prepare`・入口の ledger・製品の initializer の `onInstalled`・起動の組の残りの取得・上書きの層）と経路 Built + open scenes（複製の取り込みと複製の単位の揃え、Play の途中の単位の要求）を通し、後から足した単位が上書きと上書きだけの型を隠さないか。
- **不変条件:**
  - **I1 後から足した単位が手元の版を隠さない。** 上書きの登録中に上書きの root を載せると、Play の途中にどの単位を足した後でも上書きの版で、上書きだけの型の component は解決され、field は上書きの値。崩しうる経路: R の導出が実データで起動の組から編集の単位を落とす（記録の和の矛盾を `Present` と読む、`common` の定義の asset の規則 (vi) で閉包を誤る）、起動が上書きを起動の組の残りより先に足す、後から足した単位の script をまとめた file が上書きの file と同じ native の id で解決を奪う（根 2）。探索した境界: 入口の上書きの段・計画・起動・層・route。未確認: Unity が script の file の id をどの directory で解決するか（実測の事実の推測は「Scene の直接参照は Scene の directory の中」）。
  - **I2 付随 asset を未登録の単位から読まない。** 単位の session で複製を要求する時、複製の Scene と祖先の Scene の付随 asset の読みは `EntryMissing` にならない（複製の単位とその祖先が要求の前に登録されている）。崩しうる経路: 複製の load が準備を通らない（今の形）、揃える段を複製の要求の後に置く、索引の単位でなく node の folder や宣言から単位を推す、揃える段の失敗を握って複製を要求する。
  - **I3 黙って縮退しない。** 上書きの key のある Play は上書きの層が登録できなければ起動の失敗で、単位だけの Play に入らない。複製の単位を揃えられなければ起動の失敗で、複製を要求しない。崩しうる経路: `EnsureSnapshotUnitsAsync` の例外を Warning にする、入口が計画の例外を「編集なし」と読む（今の `Blocked` を崩す）。
  - **I4 今の経路を変えない。** 目的 build の候補の重ねる経路、単位の候補の経路 Built（S4-4b-5・S4-4b-6 の初回 Scene と先読み）、directory の path の起動は今と同じ答えを返す。崩しうる経路: 揃える段を単位の session でない時にも走らせる、先読みの開始の条件を変える、snapshot の計画の段の順を変える。
- **成立条件:**
  - **S1 手元の編集の Play が起動する:** D-3 の patch を当てた checkout で、経路 Built + local edits の Play ボタンを押すと、上書きの計画が `BuildRequired`・上書きの root 2 つで上書きを build し、入口が単位の key・上書きの 2 key・`content:unitOverlayBaseUnits` を 1 回の ledger で置き、起動が bootstrap の組を登録して `InGameScene` を供給で取って足してから上書きを登録し、`Title` が上書きから読まれ、対照の marker が出る。
  - **S2 後から足した単位が隠さない:** 同じ Play で季節に入ると `Season_Spring` が後から足され、その後に要求した `Result` が上書きから読まれ、上書きだけの型の marker が上書きの値で出る。
  - **S3 開いた Scene の Play が起動する:** 経路 Built + open scenes で `Spring_Event_MultiCellProof` を開いて Play ボタンを押すと、Play を押した時の取得が bootstrap の組を取り、起動が複製の単位（`Season_Spring` と祖先 `InGameScene`）を複製の要求の前に揃え、複製が snapshot から読まれて Stable になり、付随 asset の読みの失敗が無い。
  - **S4 測った:** 代表の編集ごとの起動の組（D-5）が証拠に在る。

### 2.5 受け入れ条件

軸は 4 つ: **U**（複製の単位の揃え。offline）、**P**（手元の編集の Play。実機）、**O**（開いた Scene の Play。実機）、**M**（測定。E1 の出力から offline）。offline の小項目は §5 の表で test の完全名を結ぶ。

- **AC-U1（I2、I3、S3。Runtime）** `ContentUnitStartup.EnsureSnapshotUnitsAsync` を、今の単位の test の合成の木（`UnitRegistrationFixture`。`common` → `Boot` → `Group` → `U1`、`Boot` → `U2`。`U1` の別の Scene と表現つきの Scene は fixture の `ExtraRoot` で足す。A2 の AG-7）と fake の native・取得元で bootstrap の組だけを登録した単位の session に対して呼ぶ。(a) identity の列が `U1` の Scene の時、呼んだ後に `U1`・`Group` が登録され（fake の native の登録の列に `Group`・`U1` がこの順）、`U2` は登録されず、返り値は `[U1]`。(b) `U1` の Scene と `U1` の別の Scene と `U2` の Scene と `Boot` の Scene を並べた時、揃える単位は索引の順（深さ → 名前。`Group` と `U2` が深さ 2、`U1` が深さ 3 なので `U2` が `U1` より先。`ContentRevisionIndex` :326）に `U2`・`U1` で、`Group` は `U1` の祖先として供給が足すので、登録の列は `U2`・`Group`・`U1`（`Boot` は既に登録済みで足さない）。返り値は索引の順で重複が無く、供給の組の記録は単位ごとに重複が無い。返り値は `[U2, U1]`（A2 の CX-7）。並びは `U1` の Scene・`U1` の別の Scene・`U2` の Scene・`Boot` の Scene の順にする（索引の順 `U2` → `U1` と並びの順 `U1` → `U2` を違えて、並びの順に揃える実装を殺す。その実装は登録の列が `Group`・`U1`・`U2`、返り値が `[U1, U2]` になって落ちる）。(c) 索引に無い identity だけの時、登録の列は変わらず、例外を投げない。(d) 取得元が `U1` の取得に失敗する時、例外を投げ（型は供給の今の失敗の型のまま）、`U1` は登録されない。(e) 単位の session でない session（目的 build の登録）では何もせず、例外を投げない。(f) Full の entry を持たず起動の表現の entry だけを持つ Scene（`ExtraRoot` で `U2` に置く）の identity では `U2` を揃える（A2 の AG-3）。(g) 単位の session で供給が付いていない時は `InvalidOperationException`（A2 の AG-2）。失敗例: 何もしない実装は (a) で、索引の単位でなく先頭の単位だけを揃える実装は (b) で、失敗を握る実装は (d) で、表現を渡さず Full だけで引く実装は (f) で落ちる。
- **AC-U2（I2、I4。Runtime の配線）** 構造レビュー（発見 C）で、`AbstractApplicationInitializer` の段 `ensure-snapshot-units` が `RequestsSnapshotScenes` の分岐の中で `IntakeEditorSnapshotsAsync` の前にあり、単位の session の時だけ `EnsureSnapshotUnitsAsync` を `snapshotPlan.Requested` の identity で呼び、**その完了を await してから取り込みと要求を始め（並行に起こさない。A2 の CX-3）**、例外を握らず、揃えた単位の 1 行を出すと読める。取り込みと要求の段の中身は差分に無い。実機の観測は AC-O1 (c)。
- **AC-P1（S1、S2 の前提）** 実機の case E1（§5）: S4-4b-5 と同じ `SampleGameUnitReleaseBatch.Run`（`spring-full`、run ごとの取得元の root）を **patch を当てない** checkout で 1 回呼び、終了コード 0・結果 file `Released`・索引の単位の名前の集合が `{common, OutGameScene, InGameScene, Season_Spring}`・head の `manifestSha256` が driver が `revision.json` の bytes から求めた SHA-256 と等しい。
- **AC-P2（S1、I1、I3）** 実機の case E2（手元の編集）: D-3 の patch を当てた同じ checkout で、§5 の共通の初期状態（経路 Built + local edits、RunPurpose `spring-full`、pin の file なし、この case の空の cache root、`OutGameScene.unity` だけを開く）から Play ボタンを押す。起動が済んだ後に、probe の `RequestScene("Title", "OverlayMarker-Title")` を 1 回送る（A2 の CX-2）。起動が済んだとは、入口の record が Play に入ったことを示し、記録器に `[AppInit] Editor play snapshot request: scene=OutGameScene stable=true` の行があり、`ReadScene("OutGameScene")` の `stable` が真であること（`[AppInit] Content resolution:` の行は SceneDirector を作る前に出て、その後に snapshot の計画・揃える段・取り込み・要求が続くので、起動の済みの印にしない。`AbstractApplicationInitializer` :438-489、:652-653。外部計画レビュー rev1 の P1-1）。上限までにこれが揃わないか、`[AppInit] AfterSceneLoad failed at stage` の行が出た時は `Title` を送らず、起動の不成立として record に残す（下の (c) 以下の否定として読む）。区間は `EnterPlaymode` を送った時から `Title` の記録が取れて Stable になった時まで（上の要求を含む）。
  - (a) 入口の record の rule が `LocalEditsRoute`、`contentForm` が `Units`、`acquisition` が Play を押した時の取得を記録し `revision` が E1 の revision、`bootstrapUnits` が `{common, OutGameScene}`（起動の組。(c) の `bootstrap=` の行は起動の組の残りを足した後の登録済みの単位を出すので、起動の組はここで読む）。
  - (b) record の上書きの `state` が `Built`、上書きの root の数が 2 で、上書きの出力（record の `contentPath`）の manifest の root の logical key の集合が `{Title, Result}`（A2 の CX-5。読む file は Phase B が §6 に写す）。`overlayBaseUnits` の単位の集合が `{common, OutGameScene, InGameScene}` で、値の先頭が `common`（祖先が子より先）。
  - (c) 区間の Editor.log の行の順: `[ContentUnits] supply batch=` の `kind=Request` の行（`units=InGameScene`、`state=Succeeded`）→ `from=units bootstrap=` の行（名前の集合 `{common, OutGameScene, InGameScene}`、identity が E1 の revision。この行は `Install` が返った後に、その時点で登録済みの全単位を出す。`ContentUnitStartup.FormatRegistered` :461-466、initializer :869。起動の組は (a) の `bootstrapUnits` で読む）→ `[AppInit] Content overlay registered:` の行（`baseRevision` が E1 の revision）→ `[AppInit] Content resolution:` の行（A2 の CX-1。供給の行は `Install` の中、登録の 2 行は `Install` が返った後に initializer が出す。:855-862、`ContentUnitStartup` :384-391）。続いて `[AppInit] Editor play snapshot units: ensured=- skipped=0` の行（`OutGameScene` は bootstrap の単位で、揃える物が無い）→ `[AppInit] Editor play snapshot request: scene=OutGameScene stable=true` の行。`[AppInit] Content resolution: wired=true` で始まる行に `overlayProvider=registered-content-overlay` がある（snapshot の経路では `[AppInit] Content resolution: snapshot provider=` の行も出る。照合は `wired=true` の行で行い、上の行の順も `wired=true` の行で読む。`AbstractApplicationInitializer` :946-955、:973）。record の `overlayCheck` が一致（matched）。
  - (d) `ReadRequest("Title")` の要求の終わりが `Succeeded`、`Loaded` の時点の候補の `ProviderId` が `registered-content-overlay`（`SourceKind` が `ContentOverlay`）で、`ReadScene("Title")` の候補も同じ。`OverlayMarker-Title` の component の観測が、見つかり・null の数が 0・型の完全名の列に D-3 の型の完全名がある。
  - (e) この区間の log の記録器に `[OverlayScriptMarker] scene=Title marker=title-overlay` の行がちょうど 1 行あり（区間は E2 に限る。E3 で `ResultScene` が Session を出て Title へ戻ると 2 回目の行が出うる。A2 の AG-5）、`type=` が D-3 の型の完全名。
  - (f) 区間の記録器の `Error`・`Exception`・`Assert` が 0（§5 の除外の 1 句を除く）、missing script の Warning（`The referenced script` を含む Warning）が 0。
  - 失敗例: 起動の組から `InGameScene` を落とす実装は (b)(c) で落ちる。上書きを供給の前に足す実装は、後から足す `InGameScene` が上書きの root と native の id で重なり追加の検査が `EntryAmbiguous` で拒むので、(c) の `state=Succeeded` と (d) で落ちる（登録の行の順では殺せない。A2 の CX-1）。上書きを登録しない実装は (d)(e) で落ちる。
- **AC-P3（S2、I1）** 実機の case E3（後から足す）: E2 の Play の中で、Title の開始の操作を 1 回送り（S4-4b-5 の D-6 のまま。受付の定義も同じ）、季節に入るのを待つ。その後に、`ReadScene("Result")` が `stable=false`・`hasRecord=false` で `ReadRequest("Result")` が `requested=false` であること（要求の前に `Result` が載っていない）を記録してから、probe の `RequestScene("Result", "OverlayMarker-Result")` を 1 回送る。上限は各 120 秒。
  - (a) 開始の操作の後、`[ContentUnits] supply batch=` の `kind=Request` の行で `units=` に `Season_Spring` を含む行が `state=Succeeded` であり、それが `RequestScene` を送るより前にある（前後は、driver が `RequestScene` を送る直前に読んだ記録器の件数で決める。A2 の CX-8）。`IsSceneStable("InGameSession")` と `IsSceneStable("Spring_Cell_0_4")` が真（S4-4b-5 の初期の Cell。§6 の値で読む）。`GetContentLoadRecord("Spring_Cell_0_4")` の候補の `ProviderId` が `registered-content-units`（手元で触っていない物は base の単位から読まれる。目的レビューの「上書き無しとの一致」）。
  - (b) `ReadRequest("Result")` の要求の終わりが `Succeeded`、遷移の列に `Loaded` と `Stable` があり、`Loaded` の時点の候補の `ProviderId` が `registered-content-overlay`（`SourceKind` が `ContentOverlay`）。`OverlayMarker-Result` の component の観測が、見つかり・null の数が 0・型の完全名の列に D-3 の型の完全名がある。`RequestScene` の後、log の記録器に `[OverlayScriptMarker] scene=Result marker=result-overlay` の行がちょうど 1 行あり、`type=` が D-3 の型の完全名。`ResultScene` は Stable で Session を出て unload され、unload の後は `GetContentLoadRecord` が null を返すので（`SceneDirector` :225-238）、候補は要求の記録で読む。driver が補助に読む `ReadScene("Result")` は record に残すだけで、判定に使わない。
  - (c) 開始の操作から (b) の観測までの区間の記録器の `Error`・`Exception`・`Assert` が 0（除外の 1 句を除く）、missing script の Warning が 0。Warning が在れば、本文が `OverlayMarker-Result` の名前を持つか（帰属できるか）を record に残す（missing script の Warning の読みは §2.7 の根 2 の行だけが行い、P の行は読まない）。
  - (d) 根 2 の前提（競合が今回の build で成り立つこと）: 判定 C が、E1 の `Season_Spring` の単位の build と E2 の上書きの build の layout（driver が区間に作られた `Library/BuildHistory/<build>/` を退避する。`ContentLayout.json` と `ScriptsOnlyCache.yaml`）と、`Season_Spring` の `transport.json`・上書きの出力の file から、次を全て確かめる。(i) 両方の build に script をまとめた file（layout の `SourceAssets` が script の項目である file）があり、file の id（`.cfid` の名前）が同じで、bytes の SHA-256 が違う。(ii) 上書きの build の script の集合（`ScriptsOnlyCache.yaml` の `usedScripts`、または layout の `SourceAssets`）に D-3 の型があり、`Season_Spring` の build の集合に無い。build と単位の対応は、layout の file の id の集合と単位の `transport.json` の file の名前の集合で結ぶ（結び方は Phase B が §6 に写す）。合成の fixture でこの組があった事実（実測の事実「同じ id で中身の違う file を持つ 2 つの directory の登録（上書き）」）は、今回の build の前提の証明にしない。
  - E4: `ExitPlaymode` を送ってから Play の状態が止まるまでの区間の記録器の `Error`・`Exception`・`Assert` が 0。
  - 失敗例: 後から足した単位の script の file が上書きだけの型の解決を奪う形（根 2）は、(d) の前提が成り立つ下で、(b) の候補が上書きなのに `OverlayMarker-Result` の null の数が 1 以上か、`OverlayMarker-Result` に帰属する missing script の Warning が出て落ちる。後から足した単位が上書きの root を隠して base の `Result` が読まれる形（I1 の製品の欠け）は、(b) の候補の provider が単位で落ちる。要求そのものが失敗する形は (b) の `Faulted` で落ちる。季節に入る前に `Result` を要求する driver は (a) の順で落ちる（後から足す順を測っていない）。形ごとの戻り先は §2.7 で分ける（A2 の CX-4、外部計画レビュー rev1 の P1-2）。
- **AC-O1（S3、I2）** 実機の case E5（開いた Scene）: patch を当てない checkout、別の空の cache root、経路 Built + open scenes、`Spring_Event_MultiCellProof.unity` だけを開いて Play ボタンを押す。区間は `EnterPlaymode` を送った時から (b) の観測まで（上限は取得を含めて 600 秒）。E5 は、揃える段が起動の中で `spring-full` の 4 単位を全て揃えてから複製を要求する case で、複製の要求の後に別の単位を Play の途中で要求する挙動は実証しない（その挙動は既存の供給の test と E3 が見る。外部計画レビュー rev1 の P2）。
  - (a) record の rule が `SnapshotRoute`、`contentForm` が `Units`、`acquisition` が Play を押した時の取得を記録し `revision` が E1 の revision、`bootstrapUnits` が `{common, OutGameScene}`。`EnterPlaymode` の前の cache root は空。
  - (b) `IsSceneStable("Spring_Event_MultiCellProof")` が真で、`GetContentLoadRecord("Spring_Event_MultiCellProof")` の候補の `SourceKind` が `EditorSnapshot`（`ProviderId` が `editor-play-snapshot`）。
  - (c) 区間の Editor.log に `[AppInit] Editor play snapshot units:` の行がちょうど 1 行あり、`ensured=` の名前の集合が `{Season_Spring}`。行の順は `[ContentUnits] supply batch=` の `kind=Request` の行で `units=` に `Season_Spring` を含む行（`state=Succeeded`）→ `[AppInit] Editor play snapshot units:` の行 → `[AppInit] Editor play snapshot intake:` の行 → `[AppInit] Editor play snapshot request:` の `Spring_Event_MultiCellProof` の行。
  - (d) 区間の game の log の file（下の「Error の数え方」）に `Create SeasonMajorEventScene Spring_Event_MultiCellProof` の行があり（file がこの区間を記録した印。無ければ「分からない」）、`Major event VFX source failed to load` と `Major event VFX source loaded nothing` の行が無く（この 2 行は ZLogger の `ZLogError` で出て、ZLogger の出力先は rolling file と stream だけなので、Editor.log と記録器には出ない。`SeasonMajorEventScene` :66、:125、:131、`AppLoggerFactory` :108-148。反証レビューの X-1）、記録器の `Error`・`Exception`・`Assert` が 0（除外の 1 句を除く）。付随 asset の読みの成功を直接に示す既存の log・公開の状態は無い（`SeasonMajorEventScene.OnLoadedImpl` :102-137 は読んだ物を private の辞書に入れ、失敗の 2 行だけを出す。`IVfxSystem` は生成の数を公開しない）。読みの各回は、成功・失敗の 2 行のどちらか・取消（取消なら (b) の Stable にならない）のどれかに終わるので、読みが少なくとも 1 回走ったことを判定 C が別に確かめる: 検証用の checkout の `Spring_Event_MultiCellProof.unity` の text に `MajorEventVfxAnchor` の component（script の GUID `a4cf705bbef13a34ba11c9d6752f4b74`）があり、その `_vfxAsset` が `Burst` である（base では 2 つ。無ければ (d) は空で通るので「分からない」。外部計画レビュー rev1 の P2）。Scene の file の anchor は読みの前提を示すだけで、runtime で anchor が解決された直接の証拠ではない。既存の型つきの観測で無理なく読めるなら補助に残してよい（外部計画レビュー 2 巡目の非阻害。合否の条件は変えない）。
  - (e) (b) の時点で installed の真偽が 4 単位とも真（`common`・`OutGameScene` は Play を押した時の取得、`InGameScene`・`Season_Spring` は起動の揃える段の取得。`EnterPlaymode` の前の空の cache から見て、Play を押した時に取らなかった単位を起動の中で取ったことを示す）。
  - E6: `ExitPlaymode` の区間の記録器の `Error`・`Exception`・`Assert` が 0。
  - 失敗例: 複製の単位を揃えない実装は、今の木の load の順では (d) を通りうる（要求の中の祖先の load が単位を足す）ので、(c) の揃える段の行の欠けで落ちる。揃える段を取り込みか要求の後に置く実装は、行の順が違い（要求の後なら `Season_Spring` が既に登録済みで `ensured=-`）、(c) で落ちる。揃える段を await せずに並行に起こす実装は (c) の行の順を通りうるので、構造レビュー（AC-U2）で殺す。
- **AC-M1（S4）** D-5 の代表の編集 (a)〜(e) ごとに、上書きの root の数・R・起動の組・起動の組の bytes（E1 の各単位の `transport.json` の file の合計）と全体の bytes に対する比が evidence bundle に在る（判定 C の script が E1 の出力から数える。数の大小は合否にしない）。(e) の起動の組は AC-P2 (b) の `overlayBaseUnits` の集合と等しく、(e) の上書きの root の数は 2（数えの規則を実の計画と結ぶ。等しくなければ「分からない」で、判定 C が数えの規則の読みを §7 に書く）。E2 の driver は Play の後に、E1 の記録の和の `sourceFiles` の path ごとに検証用の checkout の今の file の sha256 を求め、記録と違う path の一覧を証拠に残す（製品の型を参照しない。上書きの root の数が 2 でない時に、patch の外の file の検出を判定 C が名指せるようにする。A2 の CX-6）。
- **AC-X1（機械検査）** `contract-audit`・`docs-audit` が通り、新しい・編集した `.cs` の先頭に `#nullable enable`、`record` なし、Runtime の asmdef に `UnityEditor` なし、asmdef の参照の追加は `SampleGame.DependOnAll.Editor` の `references` への `UniTask` の 1 つだけ（revision 2。D-2。asmdef の他の欄と他の asmdef は変えない）、新しい file の path が `tools/path-budget.json` の予算に収まる。Phase B の commit が変える file は §3 の責務マップの file だけ。driver と probe に `GetField(`・`GetMethod(`・`GetProperty(`・`BindingFlags`・`Type.GetType(` が 0 件。patch の新しい型の file は `unity/Assets/SampleGame/Common/` の下で先頭に `#nullable enable` がある。`AbstractApplicationInitializer.cs` の差分は段 `ensure-snapshot-units` の呼び出しと 1 行の log だけで、取り込みと要求の段の中身は変わらない。

### 2.6 スライス分割の判断（A1 の終わり）

- 契機: 独立して失敗しうる未知が複数ある（実データの上書きの計画、起動の組の残りの取得、上書きだけの型、複製の付随 asset）。変更理由が 2 つある（Runtime の複製の単位の揃えと、検証の driver）。
- 判断: 分けない。理由: (1) 4 つの未知はどれも program の行の問い（2 つの重ねる経路を実データで通す）の部品で、行の問いがこの組を 1 つの行に置いた。(2) 実機の case は 1 つの run の中で直列に互いに独立に観測でき（E2・E3 と E5 は別の Editor・別の cache root）、§2.7 の表で未知ごとに答えを分けられる。(3) Runtime の変更は複製の経路の前提を満たし直す 1 段で、E5 の観測と同じ問いに属する（分けると E5 が欠けを持ったまま走る）。
- program の割り当ての変更: なし（先読みが snapshot の経路で始まらない事実は §2.8 で S4-4b-10 の入力に送る。行の割り当ては変えない）。

### 2.7 判定定義と停止規則

判定 C の答えは軸ごとに 3 つ: **成り立つ**、**成り立たない**（NO-GO）、**分からない**（証拠不足。NO-GO で、設計の答えにしない）。

| 軸 | 成り立つ | 成り立たない（戻り先） | 分からない（証拠不足） | 分からない時の出口 |
|---|---|---|---|---|
| U（offline） | AC-U1 の小項目ごとに §5 の表が test の完全名を結び、全 EditMode 回帰の XML でその test が `Passed`。§5 の M-1・M-2・M-4 の patch を当てると名指しの test が赤（XML で `Failed`）。AC-U2 は発見 C の構造レビューで読める | 小項目の test が `Failed`（B） | 小項目に test が無い・XML に無い・`Passed` でない。M の patch が compile できない・当たらない・名指しの test が XML に無い（赤と読まず、判定 C が patch を書き直して取り直す） | B に戻して test を足す（patch の不成立は判定 C） |
| P（実機） | E1〜E4 の record・Editor.log・記録器・game の log の file・保存した出力が AC-P1、AC-P2、AC-P3 の (a)、(c) の Error の数、AC-P3 (b) の要求の終わり・遷移・候補・`OverlayMarker-Result` が見つかること、E4 の全ての小項目を満たす | 小項目のどれかが観測で否定される（B）。起動が済まない時は record の理由で分ける: 上書きの計画が実データで `Invalid` か例外で入口が止まった → Phase A（§4 の差し戻しの条件。記録の和か R の規則の問題）。それ以外の起動の失敗（`AfterSceneLoad failed` の行、入口の他の停止）→ B。`Title` か `Result` の要求の候補の provider が単位（base の版）なら、上書きの root が隠れたか上書きが登録されない製品の欠け（I1・I3）で B。要求が `Faulted`（例: `EntryAmbiguous`）なら B（例外の型と message を §7 に写す）。候補が上書きなのに observed の GameObject が見つからない時は、上書きが手元の版を持たない欠けとして B。`Title` の要求が `Succeeded` で候補が上書き・`OverlayMarker-Title` が見つかるのに、null の数が 1 以上か D-3 の型が型の列に無いか marker が出ない時だけは、上書きだけの型が後から足すことに依らず読めない事実として Phase A へ戻す（反証レビューの X-2） | case が走っていない・record か区間が無い・観測が空・記録器が reload で消えた・game の log の file が無い。入口が未保存の asset の確認で `Blocked`（初期状態の問題。B 適応で初期状態を整えて取り直す）。開始の操作が受付に至らない（S4-4b-5 の D-6）。`RequestScene` が送れない。要求の記録が上限を越えても `Pending`。要求の前に `Result` が載っていた。上書きの root の数が 2 でない、または root の key が `{Title, Result}` でない（E2 の driver の sha256 の一覧で patch の外の file を名指せれば、初期状態を選び直す B 適応で取り直す。名指せず検出の規則の誤りなら B へ戻す） | 判定 C の実行担当が取り直す。受付・要求の不成立、保存の確認の停止、root の数の違いは B 適応 |
| 根 2（実機。後から足した単位の script の file が上書きだけの型を隠さない） | AC-P3 (d) の前提が全て確かめられ、AC-P3 (b) の component の観測（null 0・D-3 の型あり）と marker の行が満たされ、`OverlayMarker-Result` に帰属する missing script の Warning が無い | AC-P3 (d) の前提が確かめられ、`Title` の対照が成り立ち、`Result` の要求が `Succeeded` で `Loaded` の時点の候補が上書きで `OverlayMarker-Result` が見つかり、その null の数が 1 以上か、D-3 の型の完全名が型の列に無い（同じ local id に別の MonoScript が当たり別の型に解決される形を含む。反証レビューの X-3）か、`OverlayMarker-Result` に帰属する missing script の Warning がある → Phase A（後から足した単位が上書きだけの型を隠す。設計の答え: 起動の組の導出に script の型を入れる等を新しい revision で決める）。missing script の Warning は P の行でなくこの行だけが読む（反証レビューの X-4） | AC-P3 (d) の前提のどれかが確かめられない（layout・`transport.json` が無い、build と単位を結べない）か否定される（同じ id で bytes の違う script の file が無い、D-3 の型が `Season_Spring` の集合にもある）。P の行が別の戻り先で否定された（`Title` の対照の否定、要求の失敗、候補が単位、GameObject が見つからない等）時は、根 2 は「分からない」で P の戻り先に従う（反証レビューの X-6）。候補が上書きで component が解決された（null 0・型あり）のに marker の行が無いか値が違う（`Awake` の不発や値の違いは、それだけでは script の file の競合を意味しない）。帰属できない missing script の Warning だけがある | 前提が否定された時は、根 2 を測っていない事実を §7 に書いて Phase A へ戻し、競合を作る測り方を選び直す（設計の答えにしない）。前提の材料の欠けは判定 C が取り直す。P に従う時は P の出口。候補が上書きで component が解決されたのに marker が合わない時は、観測を §7 に写して Phase A へ戻し、原因の切り分けを決める（Phase B に修正を求めない。原因が分からないまま設計を変えない）。帰属できない Warning だけの時は、判定 C が Warning の本文を §7 に写して取り直す |
| O（実機） | E5・E6 の観測が AC-O1 の全ての小項目を満たす | 小項目のどれかが観測で否定される（B） | case が走っていない・観測が空・`Spring_Event_MultiCellProof` から始める game の流れが content と関係の無い例外で止まる（stack に `ContentDirectory`・`ContentUnits`・`EntryMissing` が無い。B 適応で開く Scene を D-4 の条件の中で選び直す） | 判定 C の実行担当が取り直す。開く Scene の選び直しは B 適応 |
| M | AC-M1 の値が在り、(e) が実の計画と一致 | — | 値が無い、(e) が一致しない | 判定 C が数え直す |
| 構造（D-1〜D-3 の形。揃える段の位置・単位の session だけ・例外を握らない、probe の追加が 2 method（要求と、要求の記録の読み）と asmdef の `UniTask` の参照 1 つ、driver が操作・待ち・退避だけ、patch の型が Runtime の asmdef） | 発見 C の構造レビューで責務マップと一致 | 一致しない（B） | 記録が無い | 発見 C を取る |
| 機械検査（AC-X1） | 通る | 違反（B） | 走っていない | 走らせる |

- **GO:** 全ての軸が「成り立つ」。**NO-GO:** どれかの軸が「成り立たない」か「分からない」。判定 C の結論には、軸ごとの答えと、NO-GO なら戻り先を書く。
- XML・結果 file が揃っていれば、その後の Unity の終了の stall は答えを変えない（[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)）。
- **停止規則:** 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

### 2.8 ここでは答えない問いと所有する後続

- snapshot の経路（Built + open scenes・Built + local edits）で先読みが始まらないこと（初回 Scene の段の後だけで始まる）: **S4-4b-10**（先読みの開始と停止の policy）の入力に送る。本スライスは事実として記録し、E3 の後から足す順の前提に使う。
- 付随 asset の読みを要求の時点の単位の追加に繋ぐこと（content 入口の契約）: 所有の行なし。program の U11 に足す（D-1 の退けた形 (b)。複製以外の経路で付随 asset を Scene の準備より先に読む host が出た時に決める）。
- 同じ id で bytes の違う shader の描画: **S4-4b-9**。
- 上書きだけの型が後から足すことで隠れた時の設計（起動の組の導出への script の型の追加など）: 本スライスの判定で否定された時に Phase A の新しい revision で決める（§2.7）。成り立てば問いは閉じる。
- Player の上書きの script の型: **S4-5**（今の owner の決定 2026-11-24 のまま）。根 2 が本スライスで成り立っても、Editor の Play では型が domain に compile 済みで、script の file の id に依らず解決されうるので、「Editor の Play での観測」として harvest し、Player に広げない（反証レビューの X-8）。

### 2.9 owner の裁定を待つ項目

なし（D-1〜D-7、risk、分割しないこと、移送の扱いは担当が決めた。owner には凍結の時に全体の承認だけを求める）。

### 2.10 本文へ転記した実装制約

- 依存は Game → Framework の一方向。asmdef の参照は D-2 の `SampleGame.DependOnAll.Editor` への `UniTask` の 1 つだけを足し、他は足さない（revision 2）。SampleGame の Editor から Runtime の internal を呼ばない（probe は public の `SceneDirector.AddScene` を `AppInitializer.CurrentSceneDirector` で呼ぶ）。D-1 の段は `AbstractApplicationInitializer` の段の順のうち取り込みの前に 1 段を足すだけで、他の段の順と中身を変えない。
- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable`。`record` を使わない。Runtime の asmdef に `UnityEditor` を置かない。
- 公開 API の log の抽象は `ILogger<T>`。D-1 の段の log は今の起動の経路と同じ `Debug.Log` の形（公開 API の面を変えない）。
- `SceneState` を変えない。Update の登録を変えない。
- test で `Task.Delay`・`Thread.Sleep` を使わない。
- Unity の偽 null: 破棄されうる `UnityEngine.Object` に `?.`・`??`・`is null` を使わない。
- path の予算: 新しい file の repo 相対 path が `tools/path-budget.json` の予算に収まること。上書きの出力の path（`artifacts/bs2b/spring-full-local-edits/…` の下）が Harness README の注意に収まるかは動作確認で確かめ、§6 に写す。
- Scene・Prefab・SceneResource・map の asset を git で変えない（D-3 の patch は検証用の checkout にだけ当たる）。
- Unity の test と build は Phase C（判定 C）が流す。Phase B は T1（§5 の起点 filter）を流してよい。実機の case は動作確認と判定 C。
- 参照 0 を削除理由にしない。
- 実機の case の driver と probe に reflection を置かない。

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs` | `EnsureSnapshotUnitsAsync`: 複製の identity から索引の単位を引き、索引の順に重複なく供給で揃える | 複製の単位の揃え（D-1） | 状態なし static。session と供給の寿命は今のまま | 今のまま（session の索引と `Supply`） | internal の 1 method | AC-U1 | 単位の起動の段の置き場（起動の組の残りを揃える `Install` と同じ型）。offline の test が initializer と同じ関数を通す | 411 → 約 450 |
| `unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs` | 段 `ensure-snapshot-units` で上の関数を呼ぶ | 同上 | 今のまま | 今のまま | なし | AC-U2（構造）・AC-O1（実機） | 起動の段の順を持つ場所 | 1542 → 約 1552 |
| `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentUnitStartupSnapshotUnitsTests.cs`（新規） | AC-U1 | test | test | `UnitRegistrationFixture`（`ExtraRoot` つき）と fake の native・取得元 | なし | offline | install の test の隣（346 行の file を膨らませない） | 0 → 約 200 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Verification/SampleGameUnitPlayProbe.cs` | `RequestScene(identity, observedObject)` と `ReadRequest(identity)` を足す（要求ごとの記録の保持） | E2・E3 の操作と、要求の終わり・候補・component の観測を区間の後に読む | static。記録は Play をまたいで残り、記録器の開始で空にする | `AppInitializer.CurrentSceneDirector`、`SceneDirector.AddScene`・`OnSceneEvent`・`GetContentLoadRecord` | public の 2 method | 動作確認と判定 C | 既存の probe | 293 → 約 380 |
| `unity/Assets/SampleGame/DependOnAll/Editor/SampleGame.DependOnAll.Editor.asmdef` | probe が `SceneDirector.AddScene`（`UniTask` を返す）を compile できるようにする（revision 2） | D-2 の probe の要求の口 | asmdef（寿命なし） | `references` に `UniTask` を 1 つ足す。他の欄は変えない | なし | compile（T1 の batch）と AC-X1 の差分の検査 | probe の assembly の参照はこの asmdef だけが持つ | 28 → 29 |
| `unity/Assets/SampleGame/Tests/Editor/Build/UnitOverlayPlayEdits/overlay-script.patch`（新規、`.meta` つき） | D-3 の固定の編集（`SampleGame/Common/` の新しい型の `.cs` と `.meta`、`Title.unity`・`Result.unity` の GameObject） | E2・E3 の編集 | 検証用の checkout に case の間だけ当たる | なし | なし | 実機 | 既存の patch の置き場の隣 | 新規 |
| `tools/s44b8-samplegame-overlay-play.ps1`（新規） | 実機の case E1〜E6 の列、設定、操作の送り方・待ち・退避 | 実機の検証 | run の間 | §9.1 の基盤（`Scenario.psm1`）、probe | なし | 基盤の offline test は今のまま | S4-4b-5・S4-4b-6 の driver と同じ置き場 | 0 → 約 420 |

- 文書（Phase D の harvest）: §0 の harvest to。Phase B は code と test と driver と patch だけを変え、文書は変えない（program の S4-4b-8 の行の HANDOFF 名は Phase A の commit で書く）。
- 500 行・50% の警報: `AbstractApplicationInitializer.cs` は今 1542 行で警報の対象だが、本スライスの増分は 10 行程度の段の呼び出しだけで、責務を足さない（段の中身は `ContentUnitStartup`）。分けない。driver は約 420 行の見込みで、6 case の列と待ち・退避が大半。分けない。

## 4. 実装計画

- 変更対象: §3 の file。
- 順序: (1) `EnsureSnapshotUnitsAsync` と AC-U1。(2) initializer の段。(3) probe の asmdef の `UniTask` の参照と、probe の `RequestScene`・`ReadRequest`。(4) patch（新しい型・`Title`・`Result`）。(5) driver（E1〜E6）。(6) T1（§5 の起点 filter）、T0（`contract-audit`・`docs-audit`）。(7) commit して PR へ push。(8) 動作確認（§5 の検証経路を 1 回）。
- Phase B から Phase A へ差し戻す条件: 複製の単位を揃えるのに session・供給の所有か寿命の変更、公開 API、asmdef の参照が要る。取り込みの前に揃える段を置けない（snapshot の計画の `Requested` が取り込みの前に決まっていない等）。動作確認で §2.7 の根 2 の Phase A へ戻す行か、P の `Title` の対照の否定に当たる観測が出た（判定 C を待たずに止まって §6 に書く。根 2 の行は AC-P3 (d) の前提を確かめてから当てはめる。前提を確かめられない時は観測だけを §6 に書いて続ける）。上書きの計画が実データで `Invalid`・例外になり、記録の和か R の規則の変更が要る。
- 対象外を維持する方法: 目的 build の上書き・Player の上書き・入口の判定と置く値・先読みの code に触れない（差分の file の一覧で確かめる）。

## 5. テストとレビュー計画

- 単体テスト: §3 の test の file。AC の小項目と test の対応（test の名前は Phase B が決め、§6 にこの表を完全名で写す。判定 C はその表で読む）:

  | AC の小項目 | test（予定の名前） | 名指しの M |
  |---|---|---|
  | AC-U1 (a)(b) | `ContentUnitStartupSnapshotUnitsTests.EnsuresTheUnitsOfTheCopiedScenesInIndexOrder`（TestCase 2 つ） | M-1、M-2、M-3 |
  | AC-U1 (c) | `ContentUnitStartupSnapshotUnitsTests.SkipsIdentitiesTheIndexDoesNotHave` | M-5 |
  | AC-U1 (d) | `ContentUnitStartupSnapshotUnitsTests.SupplyFailure_Throws` | M-4 |
  | AC-U1 (e) | `ContentUnitStartupSnapshotUnitsTests.DoesNothingWithoutAUnitSession` | M-6 |
  | AC-U1 (f) | `ContentUnitStartupSnapshotUnitsTests.UsesTheConfiguredRepresentation` | M-11 |
  | AC-U1 (g) | `ContentUnitStartupSnapshotUnitsTests.UnitSessionWithoutSupply_Throws` | — |

- 誤った実装の一覧: 全件を test の設計と発見 C の構造レビューのチェックリストにする。**判定 C が patch を書いて Unity に当てるのは M-1・M-2・M-4 の 3 件**（揃えない・索引の単位を誤る・失敗を握る、が I2・I3 の直接の反例）。patch は凍結版のこの文から書き、製品の code だけを変え、1 件ずつ元の tree から当てて名指しの test だけを `-Filter` で流す。
  - M-1 `EnsureSnapshotUnitsAsync` が何もしない。
  - M-2 索引の `FindUnitOf` でなく、複製の identity の先頭の 1 つの単位だけを揃える。
  - M-3 単位の重複を除かず、同じ単位に `EnsureRegisteredAsync` を 2 回呼ぶ（供給の組の記録が 2 つになる）。
  - M-4 `EnsureRegisteredAsync` の例外を握って Warning にする。
  - M-5 索引に無い identity で例外を投げる。
  - M-6 単位の session でない時に session の索引を読んで例外を投げる。
  - M-7（構造）initializer の段を `IntakeEditorSnapshotsAsync` か `RequestSnapshotScenesAsync` の後に置く。実機の AC-O1 (c) と構造レビューで殺す。
  - M-9（構造）段を await せず、取り込みか要求と並行に起こす。構造レビュー（AC-U2）で殺す（実機の行の順を通りうる。A2 の CX-3）。
  - M-10（構造）段の失敗で複製が lifecycle の外に load されたまま残る形（段を取り込みの後に置き、catch で複製を unload しない）。構造レビューで殺す（A2 の AG-1）。
  - M-11 表現を渡さず Full だけで `FindUnitOf` を引く。AC-U1 (f) で殺す。
  - M-8（構造）段を単位の session でない時にも呼ぶ。構造レビューと全回帰の既存の snapshot の test で殺す。
  - enum の順を動かす M は無い（本スライスは enum を足さない）。

- 差し戻し中の起点 `-Filter`（C が根拠付きで変更可）: `ContentUnitStartupSnapshotUnitsTests|ContentUnitStartupInstallTests|ContentUnitStartup|EditorPlaySnapshot|ContentUnitSupply|RegisteredDirectoryRoute|AbstractApplicationInitializer`（変えた型と、それを参照する既存の test）。T1 は Phase B の担当が流してよい。
- 判定必須テスト（GO 候補 head）: 全 EditMode 回帰（`pwsh tools/run-tests.ps1`、空 filter）1 回。合格は XML の failed 0 と root result `Passed`（`-nographics` の VFX の `Inconclusive` は既知。[flow.md](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容) の既知の失敗の受容に従う）。M-1・M-2・M-4 の patch の検査。実機の case E1〜E6 を 1 回。
- 全 EditMode 回帰の適用除外: なし。
- 統合・Unity テスト: 上の EditMode と、実機の case（E1 は batch の実 build、E2〜E6 は窓のある Editor）。
- 操作・実行時・目視条件の検証経路（実機の case。driver `tools/s44b8-samplegame-overlay-play.ps1` が §9.1 の基盤の上で順に行う。基盤の process・worktree・証拠の退避の規則は Harness README のまま）:
  - **共通の初期状態:** 判定の対象の head の検証用の checkout X を 1 つ。run の外部 root に取得元の root を 1 つ、case ごとの空の cache root（E5 用と E2 用の 2 つ）を作る。基盤の管理する file で、`UserSettings/OSMContentOrigin.json`（`originRoot` を run の取得元の root）、`UserSettings/OSMContentDelivery.json`（`cacheRoot` を case の cache root。予算 10 GiB）、`UserSettings/Search.settings`（`indexOnEditorStartup = false`。S4-4b-5 の事実）を書き、pin の file を置かない（在れば止まる）。選んだ base の記録は cache root の key で引くので、case ごとの新しい cache root では前の case の記録に当たらない。Play の入口の設定（経路・RunPurpose `spring-full`）は case ごとに eval で書く（S4-4b-5 の driver と同じ口）。Unity の実行は直列。
  - **E1（出す。patch なし）:** S4-4b-5 の driver の E1 と同じ（`Invoke-ScenarioBatch`、`-executeMethod SampleGame.DependOnAll.Editor.Build.SampleGameUnitReleaseBatch.Run -osmPurpose spring-full`、上限 120 分、`-KillOnTimeout`）。観測と退避も同じ（終了コード、`last-unit-result.json`、head・索引・各単位の `transport.json`・`units.json`）。
  - **E5・E6（開いた Scene。patch なし、E5 の cache root）:** 窓のある Editor を起動し ready を待つ。`Spring_Event_MultiCellProof.unity` だけを開く eval（`EditorSceneManager.OpenScene(path, Single)`。保存しない）を送る。経路を Built + open scenes にする eval を送る。cache root の file の一覧（空）を記録する。probe の `StartLogRecorder()` を送る。`EnterPlaymode` を送り、Editor.log の offset を記録する。probe の `ReadEntryRecord`・`ReadScene("Spring_Event_MultiCellProof")` を、記録が取れて Stable になるまで上限（600 秒）つきで読み直す。読めた時に probe の `ReadInstalledUnits`。E6 は `ExitPlaymode` を送り、Play の状態が止まるのを読む eval で確かめ、`StopLogRecorder()` で記録器を外して退避し、Editor を閉じる。
  - **E2〜E4（手元の編集。patch `overlay-script.patch`、E2 の cache root）:** 基盤が patch を当てた checkout で窓のある Editor を起動し ready を待つ（新しい型の compile を含む）。`OutGameScene.unity` だけを開く eval を送る。経路を Built + local edits にする eval を送る。未保存の asset の確認の答え（SessionState `OSM.PlayEntry.SaveAssetsResponse.v1`）を `cancel` にする eval を送る（patch は disk の編集で、Dirty の asset は無い見込み。確認が出たら Play は `Blocked` になり、観測で分かる。S4-3a の driver の tripwire と同じ）。cache root の一覧（空）を記録し、`StartLogRecorder()`、`EnterPlaymode` を送り offset を記録する。probe で record を上限（上書きの build と取得を含めて 900 秒）つきで読み直し、AC-P2 の起動の済みの条件（記録器の `[AppInit] Editor play snapshot request: scene=OutGameScene stable=true` の行と `ReadScene("OutGameScene")` の Stable）が揃ったら probe の `RequestScene("Title", "OverlayMarker-Title")` を 1 回送り（揃わないまま上限に達するか `AfterSceneLoad failed` の行が出たら送らず、起動の不成立を記録して E4 へ進む）、`ReadRequest("Title")` の要求が終わり `ReadScene("Title")` が Stable になるまで上限 120 秒で読み直す。E3 は S4-4b-5 の E3 と同じ手順で開始の操作を 1 回送り、`InGameSession`・`Spring_Cell_0_4` の Stable を上限 120 秒で待ち、記録器の件数と `ReadScene("Result")`・`ReadRequest("Result")`（未 load・未要求であること）を読んでから `RequestScene("Result", "OverlayMarker-Result")` を 1 回送り、`ReadRequest("Result")` の要求の終わりが `Pending` でなくなるまで上限 120 秒で読み直し（補助に `ReadScene("Result")` も読んで残す）、その後に記録器を読む。E4 は E6 と同じ。Editor を閉じた後、driver は E1 の記録の和の `sourceFiles` の path ごとに checkout の今の file の sha256 を求め、記録と違う path の一覧を証拠に残す（AC-M1）。
  - **Error の数え方:** probe の記録器の `LogType` が `Error`・`Exception`・`Assert` の記録を区間ごとに数え、加えて game の log の file（ZLogger の rolling file。検証用の checkout の `OneStarMakerLocal/Log/`。SampleGame の Error の多くは ZLogger を通り、記録器に入らない）の level が `Error`・`Critical` の entry を区間の時刻で数える。driver は Editor を閉じた後（flush の後）に、case の区間に書かれた file を退避する（file の書式と時刻の読み方は Phase B が §6 に写す）。file が無いか、区間の entry が 1 つも無い時は、その区間の Error 0 を「分からない」と読む。この「分からない」は製品の Error に読み替えず、file の到達範囲（書かれた時刻の範囲、flush）を確かめて §7 に書く（外部計画レビュー 2 巡目の非阻害）。除くのは `Failed to handle /api/exec request: Main thread operation timed out`（eval を移行中に送った時の既知の行）の 1 句だけ。missing script の Warning は `LogType.Warning` の記録の本文で数える。Editor.log の文字列の grep で Error を数えない。
  - **保存する証拠:** case ごとの record（送る eval の code・時刻・原応答、読む eval の応答）、Editor.log の区間と offset、記録器の中身、batch の log、`last-unit-result.json`、取得元の head・索引・各単位の `transport.json`・`units.json`、cache root の一覧、E2 の後の記録と違う path の一覧、D-5 の数えの出力、`ReadRequest` の応答、case ごとの game の log の file（`OneStarMakerLocal/Log/`）、E1・E2 の区間に作られた `Library/BuildHistory/` の build の directory（区間の前後の一覧の差で選ぶ。AC-P3 (d)）と上書きの出力の file。対象 head は検証用の checkout の HEAD。
  - **担当:** 動作確認は Phase B の session が出口で 1 回行ってよい（観測は判定の入力にしない）。判定 C の実行担当が判定の run を 1 回取る。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点:
  - Play ボタン・入口の record・load の記録・Title の開始の操作: 既知（S4-4b-5・S4-4b-6 の driver と probe）。
  - 経路 Built + local edits を driver から選び、patch を当てた checkout で `OutGameScene` を開いて Play し、Title を probe で要求する: 既知（S4-3a・S4-3d の driver。目的 build の候補で Title を明示に要求した）。単位の候補で通すのは未確認。初回確認は動作確認（担当: Phase B の session。確認地点: 動作確認の E2）。
  - 経路 Built + open scenes で季節の単位の Scene を開いて始める: 未確認（game の流れが Event の Scene から始まって content と関係の無い例外を出さないか）。初回確認は動作確認の E5。不成立時: §2.7 の O の「分からない」の行のとおり、D-4 の条件（`Season_Spring` の単位で付随 asset を読む Scene）の中で開く Scene を選び直す（B 適応。§6 に記録）。
  - probe の `RequestScene("Result", "OverlayMarker-Result")` を季節の中で送る: 未確認（`ResultScene` の Stable で Session を出る流れが Error を出さないか）。初回確認は動作確認の E3。不成立時: `InGameScene` の単位の root の Scene で季節に入る流れで載らない物を選び直すか、marker の観測を変えずに要求の手段を選び直す（B 適応）。
  - 上書きの build の所要（`Title`・`Result` の 2 root）: 未測定。E2 の上限 900 秒は S4-4b-5 の単位の build の所要（1 単位 18〜24 秒）から余裕を取った値。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: 実機の case E1〜E6（実 build と窓のある Editor 2 回）。取得の手順は上の検証経路。期待の導出: AC-P1〜P3・AC-O1 の値は E1 の結果 file と、case が取得元の root の file から自分で求めた値と、本文の literal（単位の集合、marker の字面、provider の id）から導き、製品の method で算出しない。AC-M1 の数えは E1 の `transport.json` から D-5 の規則で判定 C が数える。
- 判定 C の照合 script の方式: 判定 C の offline 実行（判定 C が凍結版の本文から、case の record と Editor.log と出力を AC と突き合わせる script を書く）。照合の試行は対象外（合成 fixture の期待を凍結しない）。
- 判定 C の手順に取り込む運用（「S4-4b-6 から移送した入力」の判定 C と証拠の運用）: (1) M の run の差分は UTF-8 で保存する。(2) 全回帰と M の各 run に対象 head の機械の記録（`head.txt`）を入れる。(3) 名指しの test の表の「殺す assert の行」は、落ちた所を書くか `[Timeout]` で落ちる型と書く。(4) AC の「取得は始まらない」系の読みは、単位ごとの状態で見る（本スライスでは AC-O1 (e) の installed の真偽）。(5) 票は凍結版の取り直しの範囲を写して書く。(6) 全回帰の XML が failed 0・root `Passed` でも `step.json` が既知の Inconclusive で `failed` になる時は既知の受容と書き、通常の完全成功と書かない。(7) Evidence の task は `content-unit-overlay-play` で、catalog が上限に近づいたら新しい taskId で保存し直す（[Artifact Storage program](BUILD_SYSTEM_ARTIFACT_STORAGE_PROGRAM.md) の「Evidence task catalogの上限」）。加えて、M の検査を判定 C の実行担当の worktree で流した時は元の head との差が HANDOFF だけである `git diff --stat` を evidence に入れ、発見 C の構造レビューの記録と機械検査の生の出力を evidence に入れる（S4-4b-5 の運用のまま）。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`#nullable enable` と `record` の grep、差分の file の一覧と §3 の照合、driver と probe の reflection の grep、`*.asmdef` の差分が `SampleGame.DependOnAll.Editor.asmdef` の `references` の `UniTask` の 1 行だけであること（revision 2）。
- A0/A1 主担当・モデル・ベンダー: Anthropic Claude（進行役の session）。code の調査は同じ系列の subagent 2 件（読むだけ）を使い、設計に使う結論を主担当が code で確かめた。
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は同じ系列の別 session（§5.1 に記録する）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-08。3 件とも Anthropic Claude Opus の別 session（subagent）。起草と同じ系列で、共通の盲点がありうる。互いの指摘を渡していない）:
  - **目的レビュー:** 入力は §1 の目的と利用者の原文だけ（sha256 `f07be52df21cd979cf89a7d1f418a598b8a8c60fac98cc7090e28b37821dfdb3`）。問いは固定の 2 つ。tool は使っていない。
  - **アーキテクチャゲート:** 入力は固定 base `abad2229` の clean な detached checkout と、A1 の本書の固定 copy（sha256 `3eb5fbac65be2a76af7b2f836028367f91f36020e575cfc53325d8a51850f222`）。architecture-gates.md の項目。阻害 1・非阻害 6。
  - **反例と判定 C の答え分け:** 入力は同じ base と copy。計画の対象は実装済みと仮定する枠を prompt に書いた。阻害 3・非阻害 5。
- A3 統合担当・モデル: 進行役（Anthropic Claude Opus、A1 と同じ session）。
- A3 の採否:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | 目的-1 | 起動の操作が今と同じ | 採用（初稿のまま） | UC の表（新しい入力 0） |
  | 目的-2 | 編集した物は手元の版で出る | 採用（初稿のまま） | AC-P2 (d)(e)・AC-P3 (b) |
  | 目的-3 | 開いている Scene は保存していない変更も含めて手元の版 | 一部採用 | 複製が snapshot から読まれることは AC-O1 (b)。保存していない変更を複製に含めることは S0-d の今の契約で単位の候補に依らないので、本スライスの AC にしない |
  | 目的-4 | 後から足した単位が上書きを隠さない、順序に依らない | 採用 | AC-P3（後から足した後に初めて載せる順を作る）。「どの順でも」は S4-4b-4 の契約（R の単位を先に登録）で、実データでは 1 つの順を測る |
  | 目的-5 | 上書きだけの型が欠けず・Missing にならず・値で出る | 採用（初稿のまま） | D-3・AC-P2 (e)(f)・AC-P3 (b)(c) |
  | 目的-6 | Play 前に取る単位が最小で、記録から数えられる | 採用 | AC-P2 (b)(c)・AC-O1 (a)(e)・AC-M1 |
  | 目的-7 | 触っていない asset は base と同じ内容 | 採用 | AC-P3 (a) に `Spring_Cell_0_4` の候補が単位の供給元であることを足した |
  | 目的-8 | 失敗は黙らない | 採用（初稿のまま） | I3、D-1 の失敗の規則、AC-U1 (d)(g) |
  | 目的（作らない物） | 追加の入力・専用の経路・全量の取得・書き戻し・合成・型の移行・Player・常駐 UI | 採用（初稿のどれも作らない） | §1 の対象外、D-1（入口の key を足さない） |
  | AG-1（阻害） | 揃える段の失敗で複製が unload されず残る | 採用 | D-1 の段を取り込みの前へ移した（案 (ii)）。AC-O1 (c) の行の順、AC-U2、AC-X1、§4 の差し戻しの条件、M-10 |
  | AG-2 | 単位の session で `Supply` が null の扱い | 採用 | D-1、AC-U1 (g) |
  | AG-3 | `FindUnitOf` に表現を渡していない | 採用 | D-1（loader の単位の供給元と同じ規則で引く）、AC-U1 (f)、M-11 |
  | AG-4 | 単位の session の判定が 2 か所 | 採用 | D-1 の判定の所有の項 |
  | AG-5 | `RequestScene` の待ちと token、Title の 2 回目の marker | 採用 | D-2（`Forget`・`None`）、AC-P2 (e) の区間 |
  | AG-6 | 新しい型の asmdef が未定 | 採用 | D-3（`SampleGame.Common`）、AC-X1 |
  | AG-7 | fixture の指定が実態とずれる | 採用 | AC-U1、§3（`UnitRegistrationFixture` と `ExtraRoot`） |
  | CX-1（阻害） | AC-P2 (c) の行の順が実際と逆 | 採用 | AC-P2 (c) の順と失敗例 |
  | CX-2（阻害） | E2 で Title が載らない | 採用 | D-3 の理由、AC-P2 の区間、検証経路の E2（`RequestScene("Title")`） |
  | CX-3（阻害） | 揃える段を並行に起こす実装が GO になる | 採用 | D-1（await してから取り込みへ）、AC-U2、M-9 |
  | CX-4 | 根 2 の否定と上書きの root の隠れが区別できない | 採用 | AC-P3 (b) の provider の読み直しと失敗例、§2.7 の P の戻り先の分け方 |
  | CX-5 | root の数だけでは上書きの root が決まらない | 採用 | AC-P2 (b)（manifest の root の key） |
  | CX-6 | D-5 の数えの規則が実の導出を書き切っていない、root の数の違いの原因を名指せない | 採用 | D-5 の規則 (1)〜(4)、AC-M1 と検証経路の E2 の sha256 の一覧、§2.7 |
  | CX-7 | AC-U1 (b) の返り値が未定 | 採用 | D-1（登録済みを含めない）、AC-U1 (b) |
  | CX-8 | AC-P3 (a) の前後の基準 | 採用 | AC-P3 (a)、検証経路の E3（記録器の件数） |

- 影響する A2 観点の再レビューの要否: 要らない。阻害の 4 件は指摘した観点の案どおりの修正（段の位置、行の順、Title の要求、await の明記）で、他の観点の前提（目的、責務の配置、asmdef、所有者・寿命）を変えていない。目的・利用者の欄は変えていない（目的レビューのやり直しは不要）。外部計画レビュー（Draft PR）で全体を読む。
- 外部計画レビュー rev1（2026-12-08、PR #252 のコメント。対象 `ea75c9a1`、base `abad2229`。Unity は実行していない静的レビュー）: 判定は「凍結前に検証計画の局所修正を推奨（P1 2 件、P2 1 件）」。D-1 の製品設計と分割の判断、risk、回帰と実機の回数は支持された。A3 の採否:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | P1-1 | E2 の Title の要求が起動の済みを待たない（`Content resolution:` の行は SceneDirector を作る前に出る） | 採用（code で確かめた: :438-489、`RequestSnapshotScenesAsync` :646-654） | AC-P2 の起動の済みの条件と不成立の扱い、AC-P2 (c) の行、検証経路の E2 |
  | P1-2 | 根 2 の試験の成立条件と失敗の帰属が足りない（競合の存在、unload の後の候補、Awake の不発の読み） | 採用（unload の後に `GetContentLoadRecord` が null を返すこと、record が `Loaded` の前に付くことを code で確かめた） | D-2（要求の記録と `ReadRequest`、component の観測）、D-3（GameObject の名前）、AC-P2 (d)、AC-P3 の前置き・(b)・(c)・(d)・失敗例、§2.7 の P の行と根 2 の行、§3、§4 の止まる条件、検証経路の E3 と保存する証拠 |
  | P2 | E5 の付随 asset の成功を正に観測したい。E5 の範囲を広げて書かない | 採用（既存の成功の log・公開の状態が無いことを code で確かめ、読みが走ったことを Scene の file の anchor で確かめる形にした） | AC-O1 の前置き・(d)・(e) |

- 判定 C の答え分けの反証レビュー（2026-12-08、外部計画レビュー rev1 の反映の後。owner の依頼で、未関与の Anthropic Claude Opus の subagent 1 件。入力は working tree の本書と base の code、枠は「計画の対象は実装済みと仮定」）。阻害 5・非阻害 3。全件採用:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | X-1（阻害） | VFX の失敗の行と SampleGame の多くの Error は ZLogger で出て記録器・Editor.log に出ず、(d) と Error 0 が空で通る | 採用（`AppLoggerFactory` :108-148 で確かめた） | AC-O1 (d)、検証経路の「Error の数え方」と保存する証拠（game の log の file） |
  | X-2（阻害） | 上書きが登録されない・要求の失敗が、AC-P2 の失敗例では B、P の行では Title の対照の否定で Phase A に重なる | 採用 | §2.7 の P の行（Phase A は「`Succeeded`・候補が上書き・GameObject あり」で型が解決されない時だけ） |
  | X-3（阻害） | 別の MonoScript に解決される形（null 0・型なし）が根 2 に当たらない | 採用 | §2.7 の根 2 の行 |
  | X-4（阻害） | 帰属する Warning が P の行と根 2 の行の両方に当たる | 採用 | AC-P3 (c)、§2.7 の P の行と根 2 の行 |
  | X-5（阻害） | 起動が済まない原因（計画の `Invalid`・保存の確認の停止・他）が全て B に写り、§4 と食い違う | 採用 | §2.7 の P の行 |
  | X-6 | P が別の戻り先で否定された時に根 2 がどの列にも当たらない | 採用 | §2.7 の根 2 の行 |
  | X-7 | `Content resolution:` の行が 2 本出る | 採用 | AC-P2 (c) |
  | X-8 | 根 2 の成立を Player に一般化しない | 採用 | §2.8 |

- 外部計画レビュー rev1 の反映の再レビューの要否: 要らない。指摘の範囲の検証計画の局所修正で、D-1 と Runtime の差分・目的・責務の配置は変えていない。probe の method が 1 から 2 に増えた（検証の範囲。§3）。

- 外部計画レビュー 2 巡目（2026-12-08、PR #252 のコメント。対象 `09b462c5`、base `abad2229`。Unity は実行していない静的レビュー）: 判定は「阻害なし。A3 凍結・Phase B 着手を推奨」。P1-1・P1-2・P2 は解消、X-1 は重要な修正と評価された。非阻害の実装時の留意 3 件を全件採用した（どれも合否の条件を変えない）:

  | 指摘 | 内容 | 採否 | 反映 |
  |---|---|---|---|
  | R2-1 | E5 の Scene の file の anchor は runtime の anchor の解決の直接の証拠ではない。既存の型つきの観測で無理なく読めるなら補助に使う程度 | 採用 | AC-O1 (d) |
  | R2-2 | D-2 の購読は `AddScene` の前に付け、要求の失敗・取消・停止で確実に外す | 採用 | D-2 |
  | R2-3 | ZLogger の区間に entry が無い時の「分からない」を製品の Error に読み替えず、証拠の到達範囲を確かめる | 採用 | §5 の「Error の数え方」 |

- 2 巡目の反映の再レビューの要否: 要らない。実装時の留意を本文に写しただけで、受け入れ条件・判定の表・D-1 は変えていない。

- **revision 2（2026-12-08。主担当は進行役が CLI で起こした Anthropic Claude Opus の session。revision 1 の A1〜A3 と B の session とは別）:**
  - 入力: §6 の「Phase A へ戻す事実」と B の推奨、§0 の owner の差し戻しの指示と凍結の承認の範囲。
  - 決定: probe の asmdef `SampleGame.DependOnAll.Editor` の `references` に `UniTask` を 1 つ足し、D-2 の probe の形（public の `AddScene` を呼ぶ 2 method、reflection なし）を保つ。B の推奨をそのまま採った。理由と退けた形は D-2 の「probe の asmdef の参照」の項。理想の形（probe が製品の公開の口をそのまま型つきで呼ぶ）からの距離は 0 で、撤去の条件の要る妥協ではない（`UniTask` は Framework の公開の非同期の型で、`AddScene` を呼ぶ者は誰でも参照する）。
  - 書き換えた所: §0（status、A3 凍結記録、票）、§1 の現況の probe の行、D-2（asmdef の参照の項）、D-7、§2.7 の構造の行、AC-X1、§2.10、§3（asmdef の行）、§4 の順序の (3)、§5 の機械検査。
  - 変えていない物: §1 の目的・利用者・対象外、D-1・D-3〜D-6、I1〜I4・S1〜S4、AC-U1〜AC-M1 の小項目、§2.7 の判定の表の答え分けと戻り先、§5 の M の一覧と名指しの test、検証経路、§4 の差し戻しの条件。AC-X1 と構造の行は「足す asmdef の参照を `UniTask` の 1 つに限る」検査に変えただけで、他の検査の意味は同じ。よって票の凍結の承認の範囲に収まる。
  - 影響する A2 観点の再レビューの要否: 要らない。変わるのはアーキテクチャゲートの依存の観点（architecture-gates.md の 3・6）だけで、主担当が自分で確かめた: 依存の向きは Game → Framework と第三者の package のまま、新しい edge は SampleGame の Editor の asmdef から、Framework の Runtime と SampleGame の Runtime の asmdef が既に参照している package への 1 本で、公開 API・状態・所有者・寿命・folder を変えない。目的レビュー（目的・利用者を変えていない）と反例と判定 C の答え分け（判定の表と M を変えていない）は前提が変わらない。
  - 外部計画レビュー: 置かない。flow.md の「計画の外部レビュー」で 2 巡目以降が止められるのは常時契約への違反か不変条件を破る順序だけで、この差分は AGENTS.md の「asmdef 参照の追加は設計判断」を Phase A の revision と owner の承認で満たし、不変条件に触れない。B の一次の観測（`UniTask.dll` の参照だけで CS0012 が消える）が形の成立を示す。
  - A2 の独立レビュー・照合の試行: なし（上の理由。合成 fixture の期待を凍結しないので照合の試行は対象外のまま）。

- **revision 3（2026-12-08。主担当は進行役が CLI で起こした Anthropic Claude Opus の session。revision 1・2 の A と B・発見 C の session とは別）:**
  - 入力: §6 の「動作確認」の期待との差、§7 の発見 C の F-1 と「AC-U1 (b) の B の読み」、§0 の owner の revision 3 の指示。
  - 決定と書き換えた所:
    - AC-P2 (c): `from=units bootstrap=` の行の名前の集合を `{common, OutGameScene}` から `{common, OutGameScene, InGameScene}` に直し、この行が `Install` の返った後に登録済みの全単位を出すこと（`ContentUnitStartup.FormatRegistered` :461-466、initializer :869）を添えた。凍結の字面は製品の行の意味を起動の組と誤って読んでいた。
    - AC-P2 (a): 起動の組 `{common, OutGameScene}` を入口の record の `bootstrapUnits` で読む項目として足した（(c) から外した起動の組の検査を残す。E5 の AC-O1 (a) と同じ欄。入口の record は経路によらず選んだ単位の候補の `BootstrapUnits` をこの欄に書く。`PlayEntryRecord` :163、:522）。
    - AC-U1 (b): 字面を実の索引の順に揃えた。索引は単位を深さ → 名前で並べる（`ContentRevisionIndex` :326）ので、AC の木（`Boot` → `Group` → `U1`、`Boot` → `U2`）の索引の順は `common, Boot, Group, U2, U1` である。並びを `U1` の Scene・`U1` の別の Scene・`U2` の Scene・`Boot` の Scene にし、登録の列を `U2`・`Group`・`U1`（`Group` は `U1` の祖先として供給が足す）、返り値を `[U2, U1]` にした。これは B の test の期待（:66、`u2 register,group register,u1 register`、`u2,u1`、供給の組 `u2` と `group,u1`）と同じで、規則「索引の順」と目的「並びの順に揃える実装を殺す」を保つ。並びの順に揃える実装の落ち方（登録の列 `Group`・`U1`・`U2`、返り値 `[U1, U2]`）を (b) に書いた。
  - 変えていない物: §1 の目的・利用者・対象外、D-1〜D-7、I1〜I4・S1〜S4、AC-P2 (b)(d)(e)(f) と他の AC の小項目、AC-U1 の他の小項目と失敗例、§2.7 の判定の表の答え分けと戻り先、§5 の M の一覧と名指しの test、検証経路、§4 の差し戻しの条件、§3。§5・§2.7 は 2 つの字面を引いていない（AC の名前と軸で引く）ので変えていない。合否の意味は、(c) は製品の行の実の意味に、(b) は既に凍結した規則「索引の順」に字面を合わせただけで、検査の強さは (c) から外した起動の組を (a) で読むので減らない。よって票の凍結の承認の範囲に収まる。
  - 影響する A2 観点の再レビューの要否: 要らない。責務・依存・所有者・寿命・folder・公開 API に触れず、目的・利用者も変えていない。
  - 外部計画レビュー・A2 の独立レビュー・照合の試行: なし（字面の 2 か所の修正で、常時契約と不変条件に触れない。合成 fixture の期待を凍結しないので照合の試行は対象外のまま）。
  - implementation head への影響: なし。B の test は既に (b) の新しい字面どおりで、AC-P2 は実機の観測の期待だけを変える。B の変更は要らない。

## 6. Phase B 実装結果

- 開始の照合（2026-12-08）: 渡された SHA `79fd803c` と HEAD が一致、作業 tree は clean、branch `claude/content-unit-overlay-play`。PR #252 の状態ブロックの `引き継ぐ commit` も `79fd803c`。§0 に A3 凍結記録（revision 1）と票の次担当 B がある。implementation head 欄は `未固定`。他の `Unity.exe` は無かった（CIM）。
- 実装（§4 の (1)(2)。差分は §3 の file だけ）:
  - `ContentUnitStartup.EnsureSnapshotUnitsAsync(session, identities, representation, token)`: 単位の session でなければ空を返す。供給が無ければ `InvalidOperationException`。identity ごとに `ContentRevisionIndex.FindUnitOf(Scene, identity, representation)` で単位を引き（表現の fallback は索引の答えのまま: その表現の entry が無ければ Full。loader の単位の供給元 `RegisteredUnitsProvider` :83 と同じ呼び方）、登録済みでない物を索引の順（`ContentRevisionIndex.Units`）に重複なく `EnsureRegisteredAsync` で待つ。返り値はその名前の列（祖先と登録済みを含まない）。例外は握らない。
  - `ContentUnitStartup.FormatSnapshotUnits(session, identities, representation, ensured)`: `[AppInit] Editor play snapshot units: ensured=<, で連ねた名前、無ければ -> skipped=<索引に無い identity の数>`。skipped の数え方は上と同じ引き方。
  - `AbstractApplicationInitializer`: `RequestsSnapshotScenes` の分岐の中、`intake-editor-snapshots` の前に、`_contentDirectorySession?.VerifiedUnits != null` の時だけ段 `ensure-snapshot-units` を置き、`snapshotPlan.Requested` の identity と `sceneVariant`（SceneDirector の要求と同じ表現。`_contentDirectoryConfiguration.Representation`）で上の関数を await してから、1 行を `Debug.Log` で出す。取り込みと要求の段の中身は変えていない。
  - `ContentUnitStartupSnapshotUnitsTests`（新規）: 下の表。
- HANDOFF との差（B 適応。条件の合否は変えない）:
  - **関数の引数に表現を足した。** D-1 は「起動の設定の表現で引く」と定め、§3 の名前は `EnsureSnapshotUnitsAsync(session, identities, token)` だった。session は起動の設定の表現を持たないので、initializer が `sceneVariant` を渡す。
  - **AC-U1 (b) の字面の順と返り値は、test の木の実の索引の順で読んだ。** D-1 と AC-U1 (b) の規則は「索引の順」だが、(b) の字面（登録の列 `Group`・`U1`・`U2`、返り値 `[U1, U2]`、並び `U2`・`U1`・`U1` の別・`Boot`）は木の file の順（common, boot, group, u1, u2）を索引の順と見ていた。索引は単位を深さ → 名前の順に並べる（`ContentRevisionIndex.Read` :326。`UnitRegistrationFixture` の `TreeWithPair` の doc comment の順もこの規則）ので、test の木の索引の順は common, boot, group, u2, u1 である。字面の並びでは索引の順（u2 → u1）と並びの順が同じになり、(b) の目的（並びの順に揃える実装を殺す）が成り立たない。そこで (b) の並びを `SceneU1`・`SceneU1b`・`SceneU2`・`Boot` にし（並びは u1 → u2、索引は u2 → u1）、期待を登録の列 `u2`・`group`・`u1`、返り値 `[u2, u1]`、供給の組 `u2` と `group,u1` にした。並びの順に揃える実装は登録の列が `group`・`u1`・`u2`、返り値が `[u1, u2]` になって落ちる。§2 は変えていない（判定 C はこの読みを凍結版の規則「索引の順」と照らして確かめる）。
  - **AC-U1 の fixture の単位の名前は小文字**（`common`・`boot`・`group`・`u1`・`u2`。Scene の key は `Boot`・`SceneU1`・`SceneU2`）。`ExtraRoot` で `u1` に `SceneU1b`（Full）、`u2` に `SceneU2Low`（`Low` だけ）を足した。
- AC の小項目 → test の完全名 → 名指しの M を殺す assert（T1 の XML で全て `Passed`）:

  | AC | test の完全名（`OneStarMaker.Tests.Editor.Build.Units.ContentUnitStartupSnapshotUnitsTests.`） | 名指しの M を殺す assert |
  |---|---|---|
  | (a) | `EnsuresTheUnitsOfTheCopiedScenesInIndexOrder("SceneU1","group register,u1 register","u1","group,u1")` | M-1: 1 つ目の assert（登録の列が空で落ちる）。M-2: 先頭の identity の単位だけを揃える形はこの case では通る（identity が 1 つ）ので下の (b) で殺す |
  | (b) | `EnsuresTheUnitsOfTheCopiedScenesInIndexOrder("SceneU1,SceneU1b,SceneU2,Boot","u2 register,group register,u1 register","u2,u1","u2\|group,u1")` | M-1: 登録の列の assert。M-2（先頭の 1 つの単位だけ）: 登録の列が `group`・`u1` だけで落ちる。M-3（重複を除かない）: 返り値の assert（`[u1, u1, u2]` 等）と「同じ単位を 2 回取らない」の assert。ただし重複を除かずに呼ぶ前ごとに登録済みを確かめ直す形は、2 回目が `EnsureRegisteredAsync` の登録済みの即時の return で何もしないので挙動が同じで、殺せない（欠けとしての害も無い） |
  | (c) | `SkipsIdentitiesTheIndexDoesNotHave` | M-5: 呼び出しが投げて test が落ちる（例外の assert でなく test の失敗） |
  | (d) | `SupplyFailure_Throws` | M-4: `CatchAsync<ContentUnitSupplyException>` の「the call succeeded」の `Assert.Fail` |
  | (e) | `DoesNothingWithoutAUnitSession` | M-6: 呼び出しが投げて test が落ちる |
  | (f) | `UsesTheConfiguredRepresentation` | M-11: 登録の列の assert（Full で引くと `SceneU2Low` を飛ばし、登録の列が空） |
  | (g) | `UnitSessionWithoutSupply_Throws` | — |

  - M-7・M-8・M-9・M-10 は構造（発見 C）。M-8 は全回帰の既存の snapshot の test も見る。
- T0: `pwsh tools/contract-audit.ps1` は `errors=0 warnings=0`（checks 1〜9）。`pwsh tools/docs-audit.ps1` は規則 1・2 の違反なし、Warning 2 件は既存の `DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md`（本スライスの file でない）。新しい・編集した `.cs` 3 本の先頭に `#nullable enable`、`record` なし。asmdef の変更なし。
- T1（§5 の起点 filter をそのまま。`tools/Harness/watch-unity-run.ps1` 越しに `run-tests.ps1` を 1 回、main checkout、2026-12-08 08:55〜08:58 UTC）: XML は total 112・passed 112・failed 0・inconclusive 0、compile error 0、step `passed`・exit 0。新しい test 7 件（上の表の TestCase ごと）は全て `Passed`。XML の完成の後に既知の Unity の終了 stall が起き、watcher が 120 秒の猶予の後に `Terminate` で止めた（`forcedStop=true`、`stall-note.json` あり）。B の確かめとしてだけ記録し、判定の入力にしない。原出力は session の scratchpad に置き、Evidence に保存していない。
- **Phase A へ戻す事実（§4 の (3) で止まった）:**
  - D-2 は probe の `RequestScene` が `AppInitializer.CurrentSceneDirector` の public の `AddScene` を呼び、待たずに続きを付け（`Forget`）、要求の終わり（`Succeeded`・`Faulted`・`Canceled`）を記録する形である。`AddScene` は戻り値が `UniTask`、引数 `afterOnLoadedTask` が `Func<UniTask>?` で、probe の asmdef `SampleGame.DependOnAll.Editor` の `references` に `UniTask` が無い（`R3.dll` は自動参照の precompiled で使える）。
  - 一次の観測: base の `Library/ScriptAssemblies` の `OneStarMaker.Runtime.dll`・`OneStarMaker.Foundation.dll` を参照する scratch の C# project で `d.AddScene("Title", null, CancellationToken.None);` を compile すると `error CS0012: 型 'UniTask' は、参照されていないアセンブリに定義されています`。同じ project に `UniTask.dll` の参照だけを足すと成功（警告 0・エラー 0）。
  - D-2 を変えずに満たす経路を探した: `SceneDirector` と `SceneDirectorStreamingBackend` の Scene を足す公開の口は全て UniTask を返す。SampleGame の Runtime に UniTask を使わない Scene の要求の口は無い（`AddScene` の呼び手は製品と game の流れだけ）。前の driver（`tools/s43a-local-origin.ps1` :79-95）は reflection で `AddScene` を呼んでおり、本スライスは driver と probe の reflection を禁じた（AC-X1）。
  - 分類: 「A 再開」（凍結済み条件を満たすのに計画外の依存（asmdef を含む）の変更が要る）。asmdef の参照の追加は AGENTS.md で設計判断であり、AC-X1 も「asmdef の参照の追加なし」と定める。B の側で選べる形（probe の asmdef に `UniTask` を足す、Scene の要求の口を §3 の外の SampleGame の Runtime に置く、`AddScene` を driver の eval に移して probe を要求の記録の口だけにする）はどれも §3 の責務マップか AC-X1・§2.7 の構造の軸（probe の追加は 2 method）を変えるので、B では選ばない。
  - B の推奨（Phase A の判断の材料。決定ではない）: probe の asmdef `SampleGame.DependOnAll.Editor` の `references` に `UniTask` を 1 つ足す形が最も小さい。依存の向き（Game → Framework、SampleGame の Editor → 第三者の package）は変わらず、D-2 の probe の形（2 method、reflection なし）と §2.7 の判定の表を変えずに済む。AC-X1 の「asmdef の参照の追加なし」と §3 の asmdef の行を revision 2 で書き換えることになる。
- 未実行: §4 の (3) probe の 2 method、(4) patch `overlay-script.patch`、(5) driver `tools/s44b8-samplegame-overlay-play.ps1`、(8) 動作確認（E1〜E6）。D-1 の段の実機の観測（AC-O1 (c)）も無い。Editor の窓のある compile の確認は行っていない（T1 の batch の compile が通った）。
- implementation head commit（revision 1 の B の時点）: `未固定`（この commit は D-1 と AC-U1 だけの途中の実装。revision 2 の B が出口で `12a9f1fd` に固定した。§0 の欄が正）
- Phase B 担当・モデル・ベンダー: Anthropic Claude Opus（進行役が CLI で起こした B の session。Phase A の session とは別）

#### revision 2 の Phase B（§4 の (3) から、2026-12-08）

- 開始の照合: 渡された SHA `d30be57e` と HEAD が一致、作業 tree は clean、branch `claude/content-unit-overlay-play`。PR #252 の状態ブロックの `引き継ぐ commit` も `d30be57e`。§0 に A3 凍結記録（revision 2）と票の次担当 B がある。implementation head 欄は `未固定`。他の `Unity.exe` は無かった（CIM）。
- implementation head: `12a9f1fd`（実装の commit は `e1beb04b`・`0c130ede`・`12a9f1fd` の 3 つ。後の 2 つは動作確認で見つけた driver の欠陥の修正）。差分の file は §3 の行のうち (3)〜(5) の物（asmdef、probe、patch と `.meta`・folder の `.meta`、driver）だけ。
- 実装（§4 の (3)〜(5)）:
  - **asmdef:** `SampleGame.DependOnAll.Editor.asmdef` の `references` の末尾に `UniTask` を 1 つ足した（他の欄は変えていない）。この 1 行は B の session の編集が権限の分類器に止められたので、進行役が作業 tree に足し、B が B の commit に含めた。
  - **probe の 2 method:** `RequestScene(identity, observedObject)` は `AppInitializer.CurrentSceneDirector` の `AddScene(identity, null, CancellationToken.None)` を `UniTaskVoid` の続きで `Forget` し、送った事実と時刻を返す。同じ記録の中で同じ identity を 2 回要求すると error を返す。購読（`OnSceneEvent`）は `AddScene` の前に付け、その identity の `Stable`・`Removed`・`CancelCleanedUp` の event、要求の `Faulted`・`Canceled`、記録器の開始・停止で外す。`StateChanged:Loaded` の時点で `GetContentLoadRecord` の候補と、読み込み済みの全 Scene から `observedObject` の名前の GameObject を探した component の観測（`found`・`sceneName`・null の数・null でない型の完全名）を取る。要求の終わりは `Succeeded`・`Faulted`・`Canceled`（無ければ `Pending`）で、`Faulted` は `[SampleGameUnitPlayProbe] RequestScene failed:` の Error の log も出す。`ReadRequest(identity)` はその記録（遷移の列は `<event の種類>:<状態>@<UTC>`）を返し、無ければ `requested=false`。記録は記録器の開始で空にし、停止では購読だけを外して残す。reflection なし。
  - **patch（D-3）:** 新しい型は `SampleGame.Common.OverlayScriptMarker`（`unity/Assets/SampleGame/Common/Scripts/OverlayScriptMarker.cs`、`#nullable enable`、string の serialized field `_marker`、`Awake` で `[OverlayScriptMarker] scene=<Scene 名> marker=<値> type=<完全名>`）。`Title.unity` に `OverlayMarker-Title`（`title-overlay`）、`Result.unity` に `OverlayMarker-Result`（`result-overlay`）。Scene の差分は YAML を手で書かず、main checkout の窓のある Editor で型を compile し、GameObject を置いて保存した diff から作り、その後 main checkout を戻した（Editor は自分で開いて閉じた）。
  - **driver:** `tools/s44b8-samplegame-overlay-play.ps1`。case は Prepare → E1 → E5E6 → E2E4 → Cleanup（E5・E6 を patch の無い X で先に行い、patch を当てる E2〜E4 を後にした）。cache root は case ごとに `cache-e1`・`cache-e5`・`cache-e2`。E2 の起動の済みの印は Editor.log の `[AppInit] Editor play snapshot request: scene=OutGameScene stable=true`（または `AfterSceneLoad failed at stage`）を eval を送らずに待ち、`ReadScene("OutGameScene")` の Stable で確かめる。入口が `EnteredPlay` でなければ待たない。区間ごとに Editor.log・記録器・入口の record を退避し、Editor を閉じた後に game の log の file（case の開始の後に書かれた物）と区間に作られた `Library/BuildHistory/` の directory の全 file（証拠の名前は `<case>-bh<番号>-<file 名>`。番号と directory の対応は case の記録の `buildHistory`）を退避する。E2E4 は Editor を閉じた後に、E1 の記録の和の `sourceFiles` と今の file の sha256 の違い（`source-file-changes.json`）と、上書きの出力の一覧（sha256 つき）と `.json` の file（`overlay-output-<番号>.json`）を退避する。
- HANDOFF との差（B 適応。条件の合否は変えない）:
  - **patch の LF の写し。** この PC は `core.autocrlf=true` で、新しい patch の置き場には `.gitattributes` の `eol=lf` の行が無い（既存の patch の置き場には行がある）ので、検証用の checkout では patch が CRLF で取り出され、LF の `Title.unity`・`Result.unity` に当たらない。`.gitattributes` は §3 に無いので変えず、driver の Prepare の case が patch を LF にした写しを ignore される管理する file（`unity/UserSettings/OSMS44b8OverlayScript.patch`）に置き、E2E4 の case がそれを基盤の `-Patches` で当てる（`tools/s43d-base-selection.ps1` と同じ形）。写しの sha256 は Prepare の記録にある。
  - **行数。** probe は 293 → 539 行（予想 約 380）、driver は 516 行（予想 約 420）。どちらも 500 行の警報を越える。probe の増分は要求の記録の型（JSON の型 3 つと購読の型 1 つ）で、責務は D-2 の 2 method のまま。driver は 6 case の操作・待ち・退避で、§3 の「分けない」の判断を変えない。
  - **経路の値の書き方:** `PlayEntryRoute` の値 `BuiltWithLocalEdits`・`BuiltWithOpenScenes` を `EditorUserSettings` の `OSM.PlayEntry.Route` に書く（tools/s44b5 と同じ口。reflection なし）。
- AC-P2 (b) の「読む file」: 入口の record の `policy.overlay.contentPath` の directory の manifest（`.json`。今回は 1 つ）。その `LoadableScenes` の `Path` が上書きの root の Scene の path（logical key は Scene の file 名と同じ）。driver は `overlay-output-0.json` と `overlay-output-json-index.json`（元の path）に退避する。
- AC-P3 (d) の build と単位の結び方: 単位の `transport.json` の `files[].path`（`<cfid>.cf` 等）と、`ContentLayout.json` の file の id の集合で結ぶ。E1 の 4 つの build は `e1-bh0`〜`e1-bh3`、上書きの build は `e2e4-bh0`。
- game の log の file の書式と時刻の読み方（§5 の「Error の数え方」）: 置き場は検証用の checkout の `unity/OneStarMakerLocal/Log/`、名前は `<local の日付 yyyy-MM-dd>_<連番 000>.log`（他に `logging-errors_<日付>_<連番>.txt`）。1 行 1 entry の JSON（ZLogger の `SystemTextJsonZLoggerFormatter`）で、`Timestamp` は UTC（`+00:00` の ISO 8601、`UseUtcTimestamp = true`）、level は `LogLevel`（`Trace`・`Debug`・`Information`・`Warning`・`Error`・`Critical`）、本文は `Message`。file は日付と大きさで切り替わり、同じ日の前の case の entry も同じ file に入るので、区間の entry は `Timestamp` を区間の開始・終わりの UTC（driver の記録の `sentUtc`・`observedUtc` 等）と比べて選ぶ。driver は case の開始の後に書かれた file を `<case>-gamelog-<file 名>` で退避する。
- T0（driver の修正の前と、`12a9f1fd` の tree にこの記録を足した後の 2 回。結果は同じ）: `contract-audit` は `errors=0 warnings=0`（checks 1〜9）、`docs-audit` は既存の Warning 2 件だけ（`DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md`）。driver の構文検査（PowerShell の parser）は 0 件、driver と probe の `GetField(`・`GetMethod(`・`GetProperty(`・`BindingFlags`・`Type.GetType(` は 0 件。新しい・編集した `.cs`（probe、patch の中の型）の先頭に `#nullable enable`、`record` なし。新しい file の repo 相対 path の最長は 89 文字（予算 150）。
- T1（§5 の起点 filter のまま。`watch-unity-run.ps1` 越しに 1 回、main checkout、`e1beb04b` と同じ tree（asmdef の行と probe を含む作業 tree）、2026-12-08 10:48〜10:50 UTC）: total 112・passed 112・failed 0・inconclusive 0、compile error 0、step `passed`・exit 0、`forcedStop=false`（自然終了）。これが probe の asmdef の参照つきの batch の compile の確認を兼ねる。後の 2 commit は driver（`.ps1`）だけを変え、EditMode の test の入力に届かない。B の確かめとしてだけ記録し、判定の入力にしない。原出力は session の scratchpad に置き、Evidence に保存していない。

### 動作確認

- 対象 head: `12a9f1fd`（検証用の checkout `D:\repositories\unity\osm-v\s44b8-X`、detached）。実行担当: Phase B の session（判定の入力にしない）。コマンド: `pwsh -NoProfile -File tools/s44b8-samplegame-overlay-play.ps1 -RunId oc3 -Head 12a9f1fd`。driver の exit 0、5 case とも `case-end` の `base=ok`、各 case の後の復元は `gitStatusSame=true`。原記録は main checkout の `TestResults/scenario/s44b8/oc3/`（Evidence に保存していない）。
- 前の 2 回の run（driver の欠陥で止まった。どちらも Cleanup で管理する file を戻した）: `oc1`（`e1beb04b`）は E1 の build は `Released` で終わったが、BuildHistory の file を退避する証拠の名前が基盤の上限 64 文字を越えて E1 の body が失敗し、後の case は走らなかった → `0c130ede` で番号の名前にした。`oc2`（`0c130ede`）は E5E6 の開いた Scene の一覧を読む eval の C# の空の文字列の literal が送る経路で引用符 1 つに潰れて compile できず、読む eval の期限で止まった → `12a9f1fd` で `string.Empty` にした（driver に注意の comment を残した）。製品の観測の前の基盤の操作の失敗で、製品の挙動の差ではない。
- E1: batch の終了コード 0（`last-unit-result.json` は `state=Released`、revision `20261208T111048052Z-44e301fa866d43139e490d32d7d244e5`）。索引の単位は `InGameScene`・`OutGameScene`・`Season_Spring`・`common`。head の `manifestSha256` `0dd4be1f…` は `revision.json` の bytes の SHA-256 と同じ。**batch は結果 file（20:12:12 JST）と log の終わり（20:12:15）の後に既知の終了の stall で残った**（thread 1、30 秒で CPU が増えた）。Harness README の停止規則で、PID 2328 が run の `batch-start` の pid・checkout の project・run の開始の後の作成であることを確かめて CIM の `Terminate` で止めた（戻り値 0、消滅を確認）。note は `TestResults/scenario/s44b8/oc3/notes/e1-stall-note.json`。基盤の `process-exit` は `exitCode 0`・`forced=false` と書く（README の既知の記録の仕方）。
- E5（`Spring_Event_MultiCellProof` だけを開いて経路 Built + open scenes）: 入口の行は `rule=SnapshotRoute`・`state=EnteredPlay`。record は `contentForm=Units`、`bootstrapUnits=[common, OutGameScene]`、取得は `trigger=PlayEntry`・`Acquired`・E1 の revision。Play の前の cache root は空。Editor.log の区間の行の順: `[ContentUnits] supply batch=1 kind=Request units=InGameScene,Season_Spring state=Succeeded` → `[AppInit] Editor play snapshot units: ensured=Season_Spring skipped=0`（1 行）→ `[AppInit] Editor play snapshot intake: scene=Spring_Event_MultiCellProof …` → `[AppInit] Editor play snapshot request: scene=Spring_Event_MultiCellProof stable=true`。`ReadScene` は `stable=true`・`providerId=editor-play-snapshot`・`sourceKind=EditorSnapshot`。installed は 4 単位とも真。記録器の区間の Error・Exception・Assert は 0。game の log の file（`e5e6-gamelog-2026-12-08_000.log`、11:22:09〜11:22:37 UTC）に `Create SeasonMajorEventScene Spring_Event_MultiCellProof` が 1 行、`Major event VFX source` の行は 0、`Error`・`Critical` は 0。`Spring_Event_MultiCellProof.unity` の text に script GUID `a4cf705bbef13a34ba11c9d6752f4b74` が 2 つ、`_vfxAsset: Burst` が 2 つ。E6: `ExitPlaymode` の後に Play が止まり（期限内）、記録器の区間の Error・Exception・Assert は 0。
- E2（patch を当て、`OutGameScene` だけを開いて経路 Built + local edits）: 入口の行は `rule=LocalEditsRoute`・`state=EnteredPlay`・`keys=13`。record は `contentForm=Units`、取得は `PlayEntry`・`Acquired`・E1 の revision、上書きは `state=Built`・`overlayRoots=2`、`overlayBaseUnits=common,InGameScene,OutGameScene`、`overlayCheck=matched`。上書きの manifest の `LoadableScenes` は `Assets/SampleGame/OutGame/Title/Title.unity` と `Assets/SampleGame/InGame/InGameSession/Result/Result.unity`。Editor.log の区間の行の順: `[ContentUnits] supply batch=1 kind=Request units=InGameScene state=Succeeded` → `[AppInit] Content directory registered: identity=<E1 の revision> from=units bootstrap=common,OutGameScene,InGameScene` → `[AppInit] Content overlay registered: … baseRevision=<E1 の revision>` → `[AppInit] Content resolution: wired=true … overlayProvider=registered-content-overlay` → `[AppInit] Content resolution: snapshot provider=editor-play-snapshot …` → `[AppInit] Editor play snapshot units: ensured=- skipped=0` → `… intake: scene=OutGameScene …` → `… request: scene=OutGameScene stable=true`。`RequestScene("Title", "OverlayMarker-Title")` の記録: `Succeeded`、遷移は PreLoading〜Stable、Loaded の時点の候補は `registered-content-overlay`・`ContentOverlay`、`OverlayMarker-Title` は見つかり null 0、型は `UnityEngine.Transform`・`SampleGame.Common.OverlayScriptMarker`。`ReadScene("Title")` も同じ候補で Stable。記録器の区間に `[OverlayScriptMarker] scene=Title marker=title-overlay type=SampleGame.Common.OverlayScriptMarker` が 1 行、Error・Exception・Assert は 0、missing script の Warning は 0。
- E3: 開始の操作を 1 回送り（`sent=true`）、`InGameSession`・`Spring_Cell_0_4` が Stable。`Spring_Cell_0_4` の候補は `registered-content-units`（`…u.Season_Spring`）。記録器の区間の index 32 が `[ContentUnits] supply batch=2 kind=Request units=Season_Spring state=Succeeded`、`RequestScene("Result", …)` を送る直前の記録器の件数は 33。送る前の `ReadScene("Result")` は `stable=false`・`hasRecord=false`、`ReadRequest("Result")` は `requested=false`。`Result` の要求の記録: `Succeeded`、遷移に Loaded と Stable、Loaded の時点の候補は `registered-content-overlay`・`ContentOverlay`、`OverlayMarker-Result` は見つかり null 0、型に `SampleGame.Common.OverlayScriptMarker`。記録器の区間に `[OverlayScriptMarker] scene=Result marker=result-overlay type=SampleGame.Common.OverlayScriptMarker` が 1 行（続いて `Result` が Session を出た後の `scene=Title marker=title-overlay` が 1 行）。Error・Exception・Assert は 0、missing script の Warning は 0。補助の `ReadScene("Result")` は要求の後に `stable=false`・`hasRecord=false`（unload の後）。E4: `ExitPlaymode` の後に Play が止まり（期限内）、記録器の区間の Error・Exception・Assert は 0。
- E2〜E4 の game の log の file: `_000.log`（11:22:09〜11:25:40 UTC。E5 の entry を含む）と `_001.log`（11:25:40〜11:25:44 UTC）の `Error`・`Critical` は 0。最後の entry は 11:25:44 UTC で、E4 の `ExitPlaymode`（11:25:45 UTC に送った）の後の entry は無い。
- E2 の後の記録と違う path（`source-file-changes.json`）: 記録の和の 1216 path のうち `Assets/SampleGame/InGame/InGameSession/Result/Result.unity` と `Assets/SampleGame/OutGame/Title/Title.unity` の 2 つ（新しい型の `.cs`・`.meta` は記録に無い path）。
- 上書きの出力の path の最長は 149 文字（`D:\repositories\unity\osm-v\s44b8-X\artifacts\bs2b\content\<identity>\<名前>.json`）。
- **期待との差: 1 件。** AC-P2 (c) は `from=units bootstrap=` の行の名前の集合を `{common, OutGameScene}` とするが、観測は `common,OutGameScene,InGameScene`。この行は `ContentUnitStartup.FormatRegistered`（:460-466、S4-4b-5 の `37156f0f`）が `Install` が返った後（起動の組の残りを足した後）に `session.VerifiedUnits.UnitNames`（その時点で登録済みの全単位）を出す形で、今回の差分はこの行に触れていない。`bootstrap` の組そのものは record の `bootstrapUnits=[common, OutGameScene]` に出ている。B の実装で直せる差ではない（製品の log の行は §3 の外で、字面を変えるのは凍結条件の読み）ので、B へは戻さず、§0 の票で進行役に扱いを渡した。他の観測は検証経路の期待との差が無い。
- 未実施: なし。

## 7. Phase C

### 発見 C（1 巡目、2026-12-08）

- 担当: 進行役が CLI で起こした Anthropic Claude Opus の session（B と別 session。独立性制約あり（同じ系列の別 session。共通の盲点がありうる））。対象 implementation head `12a9f1fd`、引き継いだ commit `12745a11`。
- 進行役の扱い: B に戻す阻害の指摘は 0 件。F-1（AC-P2 (c) の字面の欠陥、戻り先 Phase A）は Phase B の動作確認の期待との差（§6）と同じ事実で、判定 C の前に owner の判断を待つ。下は担当の最終メッセージの写し（見出しの段だけ変えた）。

#### 発見 C（構造レビュー）の結果: S4-4b-8 `CONTENT_UNIT_OVERLAY_PLAY`

**結論:** B に戻す阻害の指摘は 0 件です。ただし凍結した本文そのものに 1 件の誤りがあり、このまま判定 C に進むと P の軸が答えを出せません。判定 C の前に処理が要ります（F-1）。GO の判定はしていません。

#### 開始の照合と入力
- HEAD は `12745a11` で、渡された SHA と一致しました。branch は `claude/content-unit-overlay-play`、作業 tree は clean です。§0 の implementation head 欄 `12a9f1fd` も渡された値と一致しました。
- レビューした差分は `abad2229..12a9f1fd` です。実装の commit は `cc91a717`、`e1beb04b`、`0c130ede`、`12a9f1fd` の 4 つ。PR timeline は読んでいません（この役割の入力ではないため）。
- 読んだ物:
  - HANDOFF の §0〜§8
  - `SKILL.md`、`flow.md`、`phase-c.md`
  - 変更した全ての file
  - 根拠を確かめるための code: `ContentRevisionIndex` :232 と :325-326、`RegisteredUnitsProvider` :83、`ContentUnitSupply` :149、`SceneDirector.Loading` :452 と :701、`AbstractApplicationInitializer` :420-560 と :866-872、`ContentUnitStartup.FormatRegistered` :461-466、`UnitRegistrationFixture` :34-36、`.gitattributes` :170-174
- 独立性: B と同じ系列（Claude Opus）の別 session です。共通の盲点がありえます。B の会話は受け取っていません。
- 機械検査: `pwsh tools/contract-audit.ps1` は `errors=0 warnings=0`（checks 1〜9）。
  - 差分の asmdef は `SampleGame.DependOnAll.Editor.asmdef` だけで、変更は `references` に `UniTask` を 1 つ足しただけでした。
  - driver と probe の差分に `GetField(`、`GetMethod(`、`GetProperty(`、`BindingFlags`、`Type.GetType(` は 0 件。
  - 変更した `.cs` 4 本（patch の中の型も含む）は先頭に `#nullable enable` があり、`record` はありません。
  - 差分の file は §3 の file、HANDOFF、program の S4-4b-8 の行（Phase A の commit `ea75c9a1` で変えた物）だけです。

#### 構造の軸（§2.7）と AC-U2
| 項目 | 結果 |
|---|---|
| 段の位置（M-7） | `ensure-snapshot-units`（:483-489）は `RequestsSnapshotScenes` の分岐の中で、`intake-editor-snapshots`（:493）と `request-snapshot-scenes`（:498）より前にある |
| 単位の session の時だけ（M-8） | `_contentDirectorySession?.VerifiedUnits != null` の時だけ呼ぶ。関数の側にも、単位の session でなければ空を返す防御がある（AG-4 のとおり） |
| await してから進む（M-9） | :487 で `await` し、続く取り込みは直列。並行には起こさない |
| 例外を握らない・片付けが残らない（M-10） | try/catch を足していない。失敗すると既存の catch（:543 の `AfterSceneLoad failed` と後始末）へ行く。複製を load する前なので、lifecycle の外に残る複製は無い。取消は既存の :538 で扱われる |
| 取り込みと要求の段の中身 | 変わっていない。initializer の差分は段 1 つと log 1 行（と理由の comment 2 行）だけ |
| 表現の引き方 | 起動の表現 `sceneVariant`（`SceneDirector` の `_sceneVariant` と同じ値）を `FindUnitOf(Scene, id, repr)` に渡している。索引の fallback（その表現が無ければ Full）は loader（`RegisteredUnitsProvider` :83）と同じ呼び方 |
| 揃える順 | `Index.Units`（深さ → 名前の順）で並べる。登録済みの単位は除き、祖先は供給が足す |
| probe（D-2） | public の追加は `RequestScene` と `ReadRequest` の 2 つ。`StartLogRecorder` と `StopLogRecorder` には、要求の記録の消去と購読の解除を足した（§3 の寿命の定めのとおり）。購読は `AddScene` の前に付け、Stable・Removed・CancelCleanedUp・Faulted・Canceled・記録器の開始と停止で外す。偽 null の使い方は正しい（`== null` を使い、`?.` は Unity Object でない型だけ）。reflection は無い |
| asmdef | `UniTask` を 1 つ足しただけ。依存は Game → 第三者の package の向き |
| driver | case の列、設定、操作の送り方、待ち、退避だけを持つ。合否は判定しない（冒頭の comment と code の両方で確かめた） |
| patch（D-3） | 型は `SampleGame.Common.OverlayScriptMarker` で、Runtime の asmdef `SampleGame.Common` の下に置いている。`#nullable enable` あり。Scene 2 つの GameObject の名前と field の値は D-3 のとおり |

→ 構造の軸は責務マップと一致しています。AC-U2 は構造レビューで成り立つと読めます。

#### M の一覧の照合
- **M-1、M-2、M-3、M-4、M-5、M-6、M-11:** §6 の表のとおり、名指しの test に M を殺す assert があることを test の file で確かめました。
  - M-1: (a) の登録の列の assert が殺す。
  - M-2: (b) の登録の列の assert が殺す（先頭の identity の単位だけだと `group,u1` だけになる）。
  - M-3: (b) の返り値の assert と、「同じ単位を 2 回取らない」の assert が殺す。
  - M-4: `CatchAsync` の「the call succeeded」が殺す。
  - M-5 と M-6: 呼び出しが投げると test が落ちる。
  - M-11: (f) の、Full では索引に無いことを示す前提の assert と、登録の列の assert が殺す。
- **M-7〜M-10:** 上の表のとおり、構造で殺せます。M-8 は全回帰の既存の snapshot の test でも見ます（判定 C）。
- **AC-U1 (b) の B の読み:** 索引は深さ → 名前の順に並ぶ（`ContentRevisionIndex` :326）。test の木では `group` と `u2` が深さ 2、`u1` が深さ 3 なので（fixture :34-36）、索引の順は `common, boot, group, u2, u1` です。凍結した字面（`Group, U1, U2`、返り値 `[U1, U2]`）は木の書き順を索引の順と誤って読んでいました。B の読み（登録の列 `u2, group, u1`、返り値 `[u2, u1]`、並びは u1 を先にする）は、凍結した規則「索引の順」と目的「並びの順に揃える実装を殺す」を保っています。合否の意味は変えないと判断します。

#### 指摘

**F-1（凍結条件の欠陥。戻り先は Phase A。B に戻すものではない）**
- **事実:** AC-P2 (c) は `from=units bootstrap=` の行の名前の集合を `{common, OutGameScene}` としています。しかしこの行を作る `ContentUnitStartup.FormatRegistered`（:461-466）は `session.VerifiedUnits.UnitNames`、つまりその時点で登録済みの全単位を出します。initializer がこれを出すのは `Install` が返った後（:869）で、その時には起動の組の残り（`InGameScene`）も登録済みです。上書きのある Play では、正しい値は `{common, OutGameScene, InGameScene}`（AC-P2 (b) の `overlayBaseUnits` と同じ集合）になります。動作確認の観測もこの値でした。
- **影響:** 判定 C がこのまま照合すると、P の軸は「成り立たない（B）」になります。しかしこの行は §3 の外で、S4-4b-5 の製品の log です。B は直せないので、判定 C と B の間が空回りします。
- **推奨:** 判定 C の前に Phase A revision 3 で字面を直し、owner の凍結を得てください。
  - 判定 C の読みで済ませる案は採りません。小項目の合否を変える読みは担当が決められる範囲の外だからです。
  - 直し方: (c) の集合を `{common, OutGameScene, InGameScene}` にする。bootstrap の組 `{common, OutGameScene}` は record の `bootstrapUnits` で読む項目を (a) に足して残す。
  - 同じ revision で AC-U1 (b) の字面も実の索引の順に直すことを勧めます。今は本文と test の期待が食い違ったままになっているためです。

**非阻害（後続の入力）**
- N-1: 新しい patch の置き場 `UnitOverlayPlayEdits/*.patch` には、`.gitattributes` の `text eol=lf` の行がありません。driver が Prepare で LF の写しを作って回避しています（B 適応。§3 の外なので触っていない）。後続のスライスで `.gitattributes` に 1 行足せば、写しは不要になります。
- N-2: 製品の log の `bootstrap=` という名前は、上書きのある Play では bootstrap の組でなく「`Install` の後に登録済みの単位」を出しています。F-1 の原因です。名前か中身を直すかを、harvest の時に 13 章か 04 章 §4.7 の記述として決める入力に送ります。今のスライスでは変えません。
- N-3: probe は 539 行、driver は 516 行で、500 行の警報を越えています。B が §6 で理由を書いており、責務は D-2 のとおりです。分けるのは、probe に要求の種類が増えた時の判断に回します。
- N-4: driver の E3 は、季節の Scene の Stable を待って期限が切れても `RequestScene("Result")` を送ります。その場合は AC-P3 (a) の順で NO-GO になり、証拠に残るので判定はできます。測り方としては、送らずに止まる方が根 2 の「分からない」と切り分けやすいです。判定 C の結論は変えません。
- N-5: probe の `ObserveObject` は、読み込み済みの全 Scene から名前で探します。記録の `sceneName` で、要求した Scene の物かを判定 C が確かめられます。

#### 未確認（このレビューの範囲外）
- Unity の実行（T1・T2・T3）と、M-1・M-2・M-4 の patch を当てた run。どちらも判定 C で行います。
- `docs-audit`（Phase C の手順では求められていない）。

**B に戻す阻害の指摘: 0 件。凍結条件の欠陥: 1 件（F-1、戻り先は Phase A）。**

HANDOFF の編集、commit、push、PR へのコメントはしていません。

### 判定 C（1 回目、2026-12-08）

- 対象: implementation head `12a9f1fd`、Phase A revision 3（`9233d270`）。実行担当と判断担当は進行役が CLI で起こした別の session（Anthropic Claude Opus。独立性制約あり（同じ系列の別 session。共通の盲点がありうる））。判断担当は Unity を実行していない。
- 実行担当: (a) 全 EditMode 回帰 1 回、(b) 基準 run と M-1・M-2・M-4 の patch の run（捨てる detached worktree。終わった後に外した）、(c) 実機の E1〜E6（driver の run 1 回）。Unity の実行は 7 回で全て直列、取り直し 0 回。E1 の batch の終了の stall は停止規則で止め、note を証拠に残した。証拠は §0 の evidence bundle の欄。
- 下は判断担当の最終メッセージの写し（見出しの段だけ変え、ローカルの path の行を除いた）。


**結論: GO。** §2.7 の軸（U・P・根 2・O・M・構造・機械検査）はすべて「成り立つ」で、戻り先はありません。Unity は実行していません。HANDOFF の編集・commit・push・PR へのコメントもしていません。main checkout の作業 tree は clean のままです。

#### 開始の照合と入力
- **照合:**
  - HEAD は `9233d270`（渡された SHA と一致）。branch は `claude/content-unit-overlay-play`、作業 tree は clean です。
  - implementation head `12a9f1fd` は HEAD の祖先で、HEAD との差は HANDOFF だけでした。
  - PR #252 の状態ブロックの `引き継ぐ commit` は `9233d270`、base / head は `abad2229` / `12a9f1fd` で、§0 と一致しました。
  - PR timeline には、外部計画レビュー rev.2（10:38Z）の後に新しいコメントはありません。
- **読んだ物:**
  - HANDOFF の §0〜§8（revision 3 の本文）
  - `SKILL.md`、`flow.md`、`phase-c.md`、`review-evidence.md`、`phases-and-handoff.md` の指定の節
  - Artifacts README の事前承認、Harness README の停止規則
- **bundle 1（実行担当）:** 取得案内 `content-unit-overlay-play-judgement-c-run-1.txt` のとおり、この session で fetch しました（status passed）。`files-index.tsv` の 326 file は、size と sha256 がすべて一致しました。
- **照合 script:** 凍結版 §5 の「判定 C の offline 実行」に従い、revision 3 の本文から書いて原記録の複製に当てました。合成 fixture の期待は凍結されていない（§5「照合の試行は対象外」）ので、事前の fixture の実行はしていません。
- **独立性:** 判断担当は Anthropic Claude Opus の新しい session です。実行担当・B・発見 C とは別の session ですが、同じ系列なので共通の盲点がありえます。

#### 軸ごとの答え

| 軸 | 答え | 根拠（一次の観測） |
|---|---|---|
| U | 成り立つ | 下の「U 軸」 |
| P | 成り立つ | 下の「P 軸」 |
| 根 2 | 成り立つ | 下の「根 2」 |
| O | 成り立つ | 下の「O 軸」 |
| M | 成り立つ | 下の「M 軸」 |
| 構造 | 成り立つ | 発見 C の構造レビュー（§7）が責務マップと一致し、AC-U2 も読めると記録している |
| 機械検査 | 成り立つ | 下の「機械検査」 |

##### U 軸
**(a) 全 EditMode 回帰（main checkout、空 filter）**
- XML の root は `Passed`。total 3607・passed 3531・failed 0・inconclusive 25・skipped 51、compile error 0 です。
- §6 の表の 7 つの完全名（AC-U1 (a)〜(g)）は XML に 1 件ずつあり、すべて `Passed` でした。
- 名前に Snapshot を含む既存の test 126 件も、`Passed` でない物は 0 件です（M-8 の回帰の側）。
- **既知の受容（通常の完全成功とは書かない）:** step は `status=failed`・exit 1 で、理由は Inconclusive と Unity の終了コード 2 です。
  - Inconclusive の 25 件は全部 `SampleGame.Tests.Rendering.Vfx` で、message は 1 種類（「VFX Graph を有効にできない: No graphics device (GraphicsDeviceType.Null)」）だけでした。
  - これは凍結版が既知とした `-nographics` の VFX と同じ signature です。他に `Passed`・`Inconclusive`・`Skipped` 以外の結果はありません。
  - Unity は自分で終わりました（`forcedStop=false`）。

**(b) 基準 run と M の patch**
- 3 つの patch はどれも製品の code `ContentUnitStartup.cs` 1 file だけを変えています。凍結版の M の文どおりの中身で、compile error 0、head.txt は `12a9f1fd`、戻した後の status は clean です。
- 基準 run は 7/7 `Passed` でした。

| M | 結果 | 落ちた所 |
|---|---|---|
| M-1 | 2/2 `Failed` | どちらも「native の登録の列」の assert（actual が空） |
| M-2 | (b) の case が `Failed`、(a) の case は `Passed` | (b) の登録の列の assert（index 0 が `group register`、期待は `u2 register`）。(a) で通るのは §6 の表の予告どおり |
| M-4 | `SupplyFailure_Throws` が `Failed` | 「Expected ContentUnitSupplyException but the call succeeded.」 |

##### P 軸（E1〜E4。検証用の checkout はすべての case の前後で `12a9f1fd`）
**AC-P1（E1）:**
- 結果 file は `Released`・`exitCode=0`、revision は `20261208T123457526Z-b0ad0b63…` です。
- 単位は `{common, OutGameScene, InGameScene, Season_Spring}` です。
- head の `manifestSha256` `c9f052af…` は、判断担当が `revision.json` の bytes から求めた SHA-256 と一致しました。
- batch の Unity は、結果 file と log の後に既知の終了の stall に入り、実行担当が停止規則で `Terminate` しました（note あり）。

**AC-P2（E2）:**
- **(a)** rule は `LocalEditsRoute`、`contentForm=Units`、取得は `PlayEntry`・`Acquired`・E1 の revision、`bootstrapUnits=[common, OutGameScene]` です。
- **(b)** 上書きは `Built`・root 2 つです。manifest の `LoadableScenes` の key は `{Title, Result}` で、`overlayBaseUnits=common,InGameScene,OutGameScene`（先頭が `common`）です。
- **(c)** Editor.log の行は次の順に 1 行ずつありました（行番号 607 → 628 → 656 → 1046 → 1146 → 1217）。`overlayCheck` は `matched` です。
  1. `supply batch=1 kind=Request units=InGameScene state=Succeeded`
  2. `from=units bootstrap=common,OutGameScene,InGameScene`（identity は E1 の revision）
  3. `Content overlay registered`（`baseRevision` は E1 の revision）
  4. `wired=true … overlayProvider=registered-content-overlay`
  5. `ensured=- skipped=0`
  6. `request: scene=OutGameScene stable=true`
- **起動の済み:** 上の 6 の行と `ReadScene("OutGameScene")` の Stable が揃った後に、Title を要求していました。
- **(d)** `ReadRequest("Title")` は `Succeeded` です。Loaded の時点の候補は `registered-content-overlay`・`ContentOverlay` で、`ReadScene("Title")` の候補も同じです。`OverlayMarker-Title` は見つかり、null は 0、型の列に `SampleGame.Common.OverlayScriptMarker` があります。
- **(e)** 記録器に `[OverlayScriptMarker] scene=Title marker=title-overlay type=SampleGame.Common.OverlayScriptMarker` がちょうど 1 行あります。D-3 の型の完全名は、bundle の patch（repo の patch の LF の写しと一致）から判断担当が導きました。
- **(f)** 記録器の Error・Exception・Assert は 0、missing script の Warning は 0 です。game の log の区間の entry は 81 件あり、Error・Critical は 0 でした。

**AC-P3（E3）:**
- **(a)**
  - 記録器の index 32 に `supply batch=2 kind=Request units=Season_Spring state=Succeeded` があり、`Result` を送る直前の件数 33 より前です。
  - `InGameSession`・`Spring_Cell_0_4` は Stable で、`Spring_Cell_0_4` の候補は `registered-content-units`（`…u.Season_Spring`）です。
  - 要求の前の `ReadScene("Result")` は `stable=false`・`hasRecord=false`、`ReadRequest("Result")` は `requested=false` でした。
- **(b)**
  - `Succeeded` で、遷移に Loaded と Stable があります。候補は `registered-content-overlay`・`ContentOverlay` です。
  - `OverlayMarker-Result` は見つかり（`sceneName=Result`）、null は 0、型の列に D-3 の型があります。
  - 要求の後の記録器に `[OverlayScriptMarker] scene=Result marker=result-overlay type=…OverlayScriptMarker` がちょうど 1 行あります。その後の `scene=Title` の行は、Session を出た後の 2 回目で、AG-5 の予告どおりです。
- **(c)** 記録器の Error・Exception・Assert は 0、missing script の Warning は 0 です。game の log の区間の entry は 362 件あり、Error・Critical は 0 でした。
- **E4:** Play は期限内に止まり、記録器の Error・Exception・Assert は 0 です。

##### 根 2（AC-P3 (d) の前提は判断担当が自分で確かめた）
- **E1 の build と単位の対応:** E1 の 4 build を、layout の `BinaryArtifacts` の `ContentHash` の集合と、単位の `transport.json` の file の名前で結びました。`e1-bh0`=common、`bh1`=InGameScene、`bh2`=OutGameScene、`bh3`=Season_Spring で、各 build の全ての artifact が 1 つの単位の file に含まれます。
- **(i) 同じ id で bytes が違う script の file:**
  - `bh3`（Season_Spring）と上書きの build `e2e4-bh0` は、どちらも script をまとめた file を持ちます（`SourceAssets` が全て `.cs`）。file の id はどちらも `a2a42d71dddef12e8889849faf59bdd7.cfid` です。
  - cfid → `.cf` は manifest の artifact の参照の順で引きました。上書きの側は上書きの manifest JSON の `ContentHash` とも一致します。
  - bytes の SHA-256 は Season_Spring が `b1c777e8…`、上書きが `b04c7a55…` で、違います。
- **(ii) 型の集合:** 上書きの `ScriptsOnlyCache.yaml` の `usedScripts` と layout には `SampleGame.Common.OverlayScriptMarker`（`OverlayScriptMarker.cs`）があり、Season_Spring の側にはありません。
- **結論:** 前提は成り立ちます。そのうえで (b) の観測（null 0・型あり・marker の行あり）が満たされ、`OverlayMarker-Result` に帰属する missing script の Warning も 0 です。つまり、後から足した `Season_Spring` の script の file は、上書きだけの型を隠しませんでした（Editor の Play での観測。§2.8 のとおり Player には広げません）。

##### O 軸（E5・E6）
- **(a)** rule は `SnapshotRoute`、`contentForm=Units`、取得は `PlayEntry`・`Acquired`・E1 の revision、`bootstrapUnits=[common, OutGameScene]` です。Play の前の cache root は空で、pin はありません。
- **(b)** Stable で、`sourceKind=EditorSnapshot`・`providerId=editor-play-snapshot` です。
- **(c)** `snapshot units:` の行はちょうど 1 行で、`ensured={Season_Spring}`・`skipped=0` です。行の順は次のとおりです（行番号 624 → 645 → 679 → 699）。
  1. `supply batch=1 kind=Request units=InGameScene,Season_Spring state=Succeeded`
  2. `units:` の行
  3. `intake:` の行
  4. `request: scene=Spring_Event_MultiCellProof stable=true`
- **(d)**
  - 区間の game の log（235 entry）に `Create SeasonMajorEventScene Spring_Event_MultiCellProof` が 1 行あり、VFX の失敗の 2 種の行は 0、Error・Critical は 0 です。記録器の Error 系も 0 です。
  - **anchor は判断担当が自分で確かめました:** `git show 12a9f1fd:` の `Spring_Event_MultiCellProof.unity` に、script GUID `a4cf705bbef13a34ba11c9d6752f4b74` の component が 2 つあり、2 つとも `_vfxAsset: Burst` です。E5 の checkout は patch なしの `12a9f1fd` です。
- **(e)** 4 単位とも `installed=true` です（revision は E1 の物）。
- **E6:** Play は期限内に止まり、記録器の Error 系は 0 です。

##### M 軸（AC-M1。D-5 の規則で E1 の `transport.json` から数えた）
- 記録の和は `Present` です。`sourceFiles` 1216 path に sha256 の矛盾は無く、宣言は `spring-full` の 1 つ、`index` の和は索引の root の和と等しく、GUID の path の矛盾もありません。
- 索引の順は `common, InGameScene, OutGameScene, Season_Spring` で、全体は 9,093,622 bytes です。

| 編集 | 上書きの root | R | 起動の組 | bytes（比） |
|---|---|---|---|---|
| (a) `Title.unity` | 1（Title） | OutGameScene | common, OutGameScene | 2,455,323（0.27） |
| (b) `Spring_Cell_0_4.unity` | 1 | Season_Spring | 4 単位すべて | 9,093,622（1.0） |
| (c) `DemoCellLit.mat` | 112 | InGameScene, Season_Spring | 4 単位すべて | 9,093,622（1.0） |
| (d) `Spring_Cell_0_4.asset` | 1（`samplegame:bootstrap:scene-resource-map`） | common | common, OutGameScene | 2,455,323（0.27） |
| (e) patch の組（`OutGameScene` を除く） | 2（Title, Result） | InGameScene, OutGameScene | common, InGameScene, OutGameScene | 3,700,512（0.4069） |

- (e) は実の Play の `overlayBaseUnits`（集合と順）と root の数 2 に一致します。
- E2 の後の記録と違う path（`source-file-changes.json`）は `Result.unity`・`Title.unity` の 2 つだけでした。

##### 機械検査（AC-X1）
- `contract-audit` は exit 0 で違反なしです。`docs-audit` は exit 0 で、警告 2 件は既存の `DEBUG_COMMAND_VISION.md`・`PLAY_CONTENT_RESOLUTION_PROGRAM.md` です。
- asmdef の差分は `SampleGame.DependOnAll.Editor.asmdef` の `references` の `UniTask` の 1 行だけです。
- 変更した `.cs` 4 本と patch の中の型は、先頭が `#nullable enable` です。
- `record` の宣言は 0 です（判断担当も probe を grep で確かめた）。
- Runtime の差分に `UnityEditor` は 0 件です。driver と probe の reflection の grep は 0 件です。
- 新しい file の path は最長 95 文字で、予算は 150 です。
- `AbstractApplicationInitializer.cs` の差分は、段 `ensure-snapshot-units` の呼び出しと log 1 行（と comment 2 行）だけでした（判断担当も `git diff` で確かめた）。
- 差分の file は、§3 の file、HANDOFF、program の S4-4b-8 の行（Phase A の commit）だけです。

#### 決定記録（どの条件の合否も変えない読み方の確定）
1. **AC-P1 の「終了コード 0」は、結果 file の `exitCode=0` と、batch がその値で `EditorApplication.Exit(code)` を呼ぶ code（`SampleGameUnitReleaseBatch.Run`）で読みました。**
   - process は結果 file と log の終わり（shutdown の経路の `Cleanup mono` まで）の後の既知の stall で、外から `Terminate` で止められています。
   - 凍結版 §2.7 の「XML・結果 file が揃っていれば、その後の終了 stall は答えを変えない」と、§0 の担当の前提に従いました。
   - Harness README の「強制終了した取得は成功証拠にしない」は、終了の完了が証明されない取得についての文です。ここでは結果 file が stall の前に完成しているので、答えを変えません。
2. **AC-P3 (d) の build と単位の結び方:** §6 は「`transport.json` の `files[].path`（`<cfid>.cf` 等）」と書いていますが、実際の file の名前は cfid ではなく `ContentHash` でした。`ContentHash` で結ぶと、4 build とも 1 つの単位に一意に決まります。結び方の字面の差で、前提の答えは変わりません。
3. **game の log の到達範囲（§5 の「分からない」の扱い）:**
   - E4・E6 の区間には entry が 0 件です。これは logger が Play の停止の始まりに閉じるためです（`Application.quitting` → `ReleaseAll` → `FrameworkServiceSet.Dispose` が `LoggerFactory` を Dispose する。`AbstractApplicationInitializer.cs` :1113-1148、`FrameworkServiceSet.cs` :94）。最後の entry は E2E4 が 12:49:12.642Z（停止の送信の直前）、E5E6 が 12:46:03.774Z です。
   - E4・E6 の AC は記録器だけで判定する定めなので、合否には使っていません。製品の Error にも読み替えていません。
   - game の log の file は検証用の checkout に残るので、`_001.log` には前の run（oc3、11:25Z 台）の entry も入っています。区間の選択は `Timestamp` で行いました。
   - E2・E3・E5 の区間には entry があり（81・362・235 件）、到達範囲の内側です。

#### 非阻害の指摘（後続の入力。現スライスを拡張しない）
- **N-a:** 実機の検証の基盤は、外から `Terminate` した batch を `forced=false`・exit 0 と記録します（E1。README の既知の記録の仕方、program §10 の U11）。判定の読みは note に依っています。
- **N-b:** 検証用の checkout の game の log が run をまたいで残ります。driver が case の開始の前の file を退避の対象から除くか、区間で切り出せば、照合が単純になります。
- **N-c:** §6 の「`<cfid>.cf`」の字面（決定記録 2）は、harvest の時に `ContentHash` の名前に直す入力です。

#### 証拠（判断担当が固定した物）
- 照合 script `judge_c.py` と出力（`judge-result.json`、AC-M1 の数え `acm1-counts.json`）を、task `content-unit-overlay-play` に `evidence stage` で固定しました（bundle 2、locality `local`）。
- 別 process の fetch は status passed で、4 file の hash が原 file と一致しました。
- 取得案内は git 管理外の取得案内の置き場の `content-unit-overlay-play-judgement-c-judge-1.txt` です（reference と packageSha256 の実値はここだけにあり、HANDOFF には転記しません）。

#### 進行役へ
- §7 に写す結論は GO（全軸「成り立つ」、未決事項なし）です。
- 判定必須のうち未実行の物はありません（全回帰 1 回、M-1・M-2・M-4、E1〜E6 をすべて照合した）。
- 独立レビューと証拠の監査は、`risk: normal` で省略です。

## 8. Phase C'

未着手

## 9. Phase D

未着手
