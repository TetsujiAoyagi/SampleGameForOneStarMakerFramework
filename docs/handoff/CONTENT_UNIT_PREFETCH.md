# 要求の前に単位を cache へ取る先読み — S4-4b-6

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-6。HANDOFF 名は着手の時に決めると program にあり、本書で `CONTENT_UNIT_PREFETCH` に決めた）
- status: `D`（判定 C 3 巡目 GO・証拠の監査 3 巡目 阻害なし・最終の外部レビュー 阻害なし。Phase D の保存・引渡し確認と harvest は §9 に済んだ。owner が阻害の無い時の Phase D を指示した）
- branch: `claude/content-unit-prefetch`（`develop` の `92964fd6` から切った。PR の base は `develop`）
- implementation base commit: `92964fd6`（`develop`、2026-12-07。S4-4b-5 のマージの後）
- implementation head commit: `5da6ded9e6b704bdc6e70805b8aad8649aeec1a5`（B 3 巡目の実装と票の commit。その後の commit は HANDOFF の記録だけ）
- A3 凍結記録: 承認者 owner（root）、2026-12-07、対象 Phase A revision 1（A3 統合案に外部計画レビュー 1〜3 巡目の指摘を反映し、照合の試行の読み方を閉じた本文。§5.1）。根拠: 外部計画レビュー 3 巡目（`ce4decbe` の確認）が阻害なしで凍結を推奨し、owner が会話で「凍結しよ」と承認した。
- A3 凍結記録（revision 2）: 承認者 owner（root）、2026-12-08、対象 Phase A revision 2（commit `cd2ee67d` の本文。A3 統合案 `7b331dc0` に外部計画レビュー（revision 2 の 1 巡目）と owner の Q1・Q2・I2 の保証の範囲の決定を反映した本文。§2.9・§5.1）。根拠: owner が進行役の起動指示で「Phase A revision 2（commit cd2ee67d の本文）を凍結する」と承認した。凍結の記録はこの欄の追記だけで、本文は `cd2ee67d` から変えていない。
- risk: `high`（program の行は `normal`。A1 が上げた。理由は §2.3 の D-8）
- owner: root（依頼者）
- created: 2026-12-07
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位に分けた revision の登録」の「単位の追加」（先読みと記録）、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7（起動の後の先読みの開始）、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（先読みのある Play の待ちの内訳）、program §5.3 と §8 の S4-4b-6 の行
- Phase A snapshot の取得案内・状態: 不要（A3 の時点に機械向けの期待値 file・合成 fixture の file・script は無い。判定 C の照合 script は「判定 C の offline 実行」で、A3 で凍結するのは §5 の合成の場合 C-1〜C-6 の条件と期待する答え（本文）だけ。判定 C はその本文から合成の record を作って script を一度通してから原記録へ当てる）
- Phase B result snapshot の取得案内・状態: 未生成（B は stage を使わず、実装は commit で固定した。T1 の生の結果は B の手元の `TestResults` にあり、判定の証拠にはしない。2 巡目・3 巡目も同じ）
- evidence bundle の取得案内・状態: 判定 C 1 巡目の実行の bundle と判断担当の照合 script はローカル固定済み（未昇格。owner の手元の取得案内の置き場、`content-unit-prefetch-judgement-c-run-1`・`content-unit-prefetch-judgement-c-scripts-1`）。判定 C 2 巡目の実行の bundle と判断担当の照合 script もローカル固定済み（未昇格。同じ置き場、`content-unit-prefetch-judgement-c-run-2`・`content-unit-prefetch-judgement-c-scripts-2`。scripts-2 は task `content-unit-prefetch` の catalog の上限のため task `content-unit-prefetch-r2` に置いた。§7 の判定 C 2 巡目）。判定 C 3 巡目の実行の bundle と判断担当の照合 script もローカル固定済み（未昇格。同じ置き場、`content-unit-prefetch-judgement-c-run-3`・`content-unit-prefetch-judgement-c-scripts-3`。task `content-unit-prefetch-r2`）
- C' blind bundle の取得案内・状態: 独立レビュー 1 巡目の blind 入力はローカル固定済み（未昇格。owner の手元の取得案内の置き場、`content-unit-prefetch-independent-review-1`）。証拠の監査 1 巡目の blind packet と判定の bundle の blind 版、監査担当の照合 script はローカル固定済み（未昇格。同じ置き場、`content-unit-prefetch-evidence-audit-1`・`content-unit-prefetch-judgement-c-run-1-blind`・`content-unit-prefetch-evidence-audit-1-result`）。証拠の監査 2 巡目の blind packet、判定の bundle の stage し直し 2 件、監査担当の照合 script もローカル固定済み（未昇格。同じ置き場、`content-unit-prefetch-evidence-audit-2`・`content-unit-prefetch-judgement-c-run-2-r2`・`content-unit-prefetch-judgement-c-run-1-blind-r2`・`content-unit-prefetch-evidence-audit-2-result`。task `content-unit-prefetch-r2`）
- 引継ぎ票:
  - **Phase D（2026-12-08）:** 証拠の監査 3 巡目（§8）は阻害なし。owner が会話で阻害の無い時の Phase D を指示した。保存・引渡し確認と harvest は §9 に済んだ。本書の削除・push・PR の操作・マージ・task の終了は進行役が行う。以前の経過: 証拠の監査 3 巡目（進行役が起こす。EA2-1 の解消と判定 C 3 巡目の run を見る）。判定 C 3 巡目（§7、GO）は 2026-12-08 に終えた。証拠の監査 2 巡目（§8、EA2-1 で NO-GO、戻り先は判定 C）は 2026-12-08 に終えた。B 3 巡目（§6 の「3 巡目」）、修正差分のレビュー 3 巡目（§7、阻害なし）、判定 C 2 巡目（§7、GO、DR-3 への異議なし）は 2026-12-08 に終えた。AC-F7 (v) の手順・`u4` の大きさ・M-33 の patch の読み方は §7 の DR-3。task `content-unit-prefetch` の catalog は上限に達しているので、2 巡目の新しい stage は task `content-unit-prefetch-r2` に置く（Phase D の task の終了は両方の task で記録する）。
    - Phase A revision 2 は A1・A2（2 観点）・A3 と、外部計画レビュー 1 巡目の統合まで完了した（§5.1）。Q1・Q2 は owner が決めた（§2.9）。
    - 凍結の前に残る問いは無い。
  - **凍結の手順（進行役）:**
    1. owner の凍結の承認を、§0 の A3 凍結記録の欄に revision 2 として書く（承認者・日付・対象・根拠）。
    2. 凍結版を commit・push し、その SHA を PR の状態ブロックと B の起動指示で渡す。
  - **B 3 巡目の範囲:** §2〜§5 の revision 2 のとおり。
    - D-10 の revision 2 は B''（この session の論理の取得順）。
    - 受け入れ条件は AC-F7・AC-F8。T1 は §5 の起点 filter。
    - 2 巡目（`ff04ee25`）の P1 の修正・F-3・N-3・EA-5 は残す。
  - **2 巡目以降の工程:**
    - 動作確認・case E は取り直さない（§5。1 巡目の case E の証拠を、前提と対象 head の違いを記録して使う）。
    - 修正差分のレビューは、新しい担当が `ff04ee25..<B 3 巡目の head>` を読む。
    - 判定 C 2 巡目:
      - 実行担当は最終 head で、(a) 全 EditMode 回帰 1 回と、(b) 捨てる worktree での基準 run、§5 の判定 C の列の M（M-24・M-25 と revision 2 の M）の 1 件ずつの run を流す。
      - 判断担当は、1 巡目の case E の証拠を、最終 head に対して有効か判断して使う。M の 12 件は §5 のとおり最終 head で取り直す（この行は当初「1 巡目の M の 12 件を使う」と書いて §5 より狭かった。§8 の EA2-1）。
    - 証拠の監査 2 巡目は、修正差分、2 巡目の証拠、1 巡目の blind 版の bundle で行う。
  - **Unity の待ち方（owner の指示、2026-12-08）:** 担当が Unity の終わりを確認の繰り返しで待つと、確認のたびに会話の全文を送り直してトークンを使う。
    - 進行役は、Unity の run を見張る script を用意して担当に使わせる。
      - script は結果の XML の root が閉じた事を完成の合図にする。
      - 完成の後も Unity が残っていたら、Harness README の停止規則（所有の確認と CPU の増え方）で止めて note を残し、終了する。
    - 担当は、その script を background で動かし、終了の通知で再開する。Harness 本体は変えない。
  - **引き継ぐ commit:** この票を含む commit（B 3 巡目の実装と票の commit。SHA は進行役が起動指示と PR #250 の状態ブロックの `引き継ぐ commit` 行で渡す）。implementation base は `92964fd6`、implementation head は §0 の欄（この票を含む commit）。修正差分のレビューの対象は `ff04ee25..` implementation head。
  - **読む範囲:** 進行役は §0・§2・§3・§4・§5 と、[SKILL.md](../../.agents/skills/osm-workflow/SKILL.md)、[flow.md](../../.agents/skills/osm-workflow/references/flow.md)、[phases-and-handoff.md](../../.agents/skills/osm-workflow/references/phases-and-handoff.md) の「引継ぎ票」「動作確認（Phase B の後）」「PR 状態ブロック」「実行担当と判断担当」、[phase-c-prime.md](../../.agents/skills/osm-workflow/references/phase-c-prime.md)、[review-evidence.md](../../.agents/skills/osm-workflow/references/review-evidence.md)、[Harness README](../../tools/Harness/README.md) の「実機の検証の scenario」と停止規則。各担当は SKILL.md の「作業ごとの読み先」の表のとおり。
  - **進行役の手順:**
    1. 開始の照合: 渡された SHA と HEAD が一致し、作業 tree が clean で、branch が `claude/content-unit-prefetch`。PR #250 の状態ブロックの `引き継ぐ commit` が同じ SHA。§0 の A3 凍結記録・対象 revision・票の次担当 B を確かめる。他の `Unity.exe` が動いていないか CIM で確かめ、動いていれば記録して終わるまで待つ（人や他の session の Unity を止めない）。
    2. Phase B の担当を起こす。B は main checkout の同じ branch で §4 の順に実装し、T0・T1（§5 の起点 filter）を流し、§6 に実装の結果と「AC の小項目 → test の完全名（TestCase ごと）→ 名指しの M を殺す assert の行」の対応表を書き、実装と票を commit する（票の書き方は phases-and-handoff.md「引継ぎ票」の (a) か (b)）。push はしない。
    3. 動作確認: B の commit の後、B 以外の新しい担当に §5 の検証経路の case E を driver で 1 回流させ、§6 の「動作確認」に対象 head・コマンド・生の観測・期待との差を書かせて commit させる（合否は書かない）。期待と違う観測があれば B に戻す（この往復は B と発見 C の巡に数える。最初の動作確認は数えない）。
    4. commit を確かめる（差分が §3 の file と HANDOFF だけ、implementation head の欄が規則どおり）。branch を push し、PR の本文の要約と状態ブロックを B と動作確認の完了に更新する（PR は Draft のままでよい）。
    5. 読むレビュー（同じ head、互いの所見を渡さない）: (a) 発見 C の担当は §2.7 の構造の軸の項目と §5 の M の一覧（各 M を殺す assert が名指しの test にあるか、殺せない誤りの構造の照合）を含む構造レビューの記録と、阻害・非阻害の指摘を最終メッセージで返す。(b) 独立レビュー（C' の前半）の担当は、[phase-c-prime.md](../../.agents/skills/osm-workflow/references/phase-c-prime.md) と [review-evidence.md](../../.agents/skills/osm-workflow/references/review-evidence.md) の blind の入力（所見を含まない bundle。進行役が作る）だけで code を読む。進行役は両方の記録を §7・§8 に写して commit する。阻害の指摘があれば B を起こし直して修正させ（修正 1 巡につき 1 commit）、指摘した担当には修正差分だけを読ませる。B と発見 C の往復は phase-c.md の上限（4 巡）まで。
    6. 判定 C: 実行担当と判断担当を別の session にする。実行担当は implementation head で (a) 全 EditMode 回帰 1 回（`pwsh tools/run-tests.ps1`、空 filter）、(b) head から作った捨てる detached worktree で、共用の基準 run 1 回と §5 の M の patch（判定 C の列の M）を 1 件ずつ当てた名指しの test の run（patch は凍結版 §5 の M の文から自分で書き、製品の code だけを変える）、(c) 実機の case E を 1 回。Unity の実行は直列にする。証拠は review-evidence.md に従って `evidence stage` で固定する（task `content-unit-prefetch`）。判断担当は実行担当の process が終わった後に起こし、bundle を取得して §2.7 の表で軸ごとに答え、照合 script（§5。C-1〜C-6 で一度通してから原記録へ）で AC-E1 を読む。判断担当は Unity を実行しない。進行役が §7 に写して commit・push し、状態ブロックを「判定 C 完了」にする（結論は状態ブロックに書かない）。
    7. 証拠の監査（C' の後半）: 判定 C に関わっていない新しい担当が、判定の bundle から作った blind bundle だけで、証拠が凍結条件を満たすかを確かめる（phase-c-prime.md）。進行役が §8 に写す。
    8. NO-GO・阻害なら、戻り先（§2.7）が B の時だけ B に修正させ、修正差分のレビューと、[取り直し](../../.agents/skills/osm-workflow/references/flow.md#取り直しと既知の失敗の受容)で決めた範囲の判定 C と証拠の監査をやり直す。戻り先が Phase A の時と、§4 の「Phase B から Phase A へ差し戻す条件」に当たった時は、事実と一次証拠を §7 に書いて止まる（設計を足さない）。
    9. 止まる時と終わる時: §0 の票を次の担当（Phase D の owner、または止まった理由）へ書き換えて commit・push し、PR の状態ブロックを更新し、最終メッセージに経過・各担当の結果・未完了の事・flow.md の「効果の測定」の値を書く。
  - **担当の起こし方（owner の指定、2026-12-07）:** 担当は進行役が CLI で background に起こす（`claude -p --model opus --permission-mode auto --output-format stream-json --verbose -n <名前> "<指示>"`。launcher で `[Console]::OutputEncoding` と `$OutputEncoding` を UTF-8 にしてから呼ぶ）。Claude の担当は Opus（Fable・Sonnet は使わない）。**Codex はクレジットの上限で使わない（owner、2026-12-07）。** cursor-agent・cursor[bot] も使わない。担当への指示は「`docs/handoff/CONTENT_UNIT_PREFETCH.md` の §0 の引継ぎ票に従って <Phase と役割> を行う。引き継ぐ commit は <SHA>。」と、役割に固有の入力（worktree・bundle の取得案内の所在）だけにする。担当の完了は result の行ではなく process の終了で待つ。別の系列が使えないので、発見 C・判定 C・独立レビュー・証拠の監査は B と同じ model の別 session で、「独立性制約あり（同じ系列の別 session。共通の盲点がありうる）」と記録する。
  - **担当に共通の非対話の前提:** owner は答えられない。担当は確認を求めず、停止規則で止まる。他の担当を起こさない。B（と動作確認の担当）以外の担当は HANDOFF を編集せず、commit・push・PR へのコメントをしない（記録・push・状態ブロックの更新は進行役）。結果は最終メッセージに全部書く。Unity を伴う run は `Start-Process` で切り離し、10 分以内の前景の確かめを繰り返して待つ。run の終わりを待たずに turn を終えない。Unity の終了の stall は [Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則) の停止規則で止め、止めた run も XML・結果 file が揃っていれば証拠にする。既知の受容（`-nographics` の VFX の `Inconclusive`、content build の staging の `Directory.Move` の access denied、終了の stall）は差し戻しにしない。担当が自分で開いた Editor は、未保存の変更を確かめてから閉じる。
  - **必要な権限:** main checkout の読み書きと branch への通常の push（進行役だけ。force push と develop・main への push はしない）、Unity 6000.6.9f1 の batch 実行と窓のある Editor の起動、Artifact Storage の通常操作（fetch・stage・inspect）。資格情報の操作が要る時は止まる。
  - **停止規則:** 凍結条件（§2）を変えない。設計判断が要る時・凍結済みの条件の意味が変わる読みが要る時は止まって §7 に書く。Scene・Prefab・SceneResource・map の asset を変えない。機械向けの期待値・照合 script の本体を git に入れない。
  - **引き渡さないもの:** 前の担当の会話。発見 C に B の会話、独立レビューに発見 C の所見、判定 C の判断担当に発見 C・独立レビューの会話、証拠の監査に判定 C の結論と所見を渡さない（blind の入力は phase-c-prime.md と review-evidence.md のとおり）。

  - **後始末の残り:** case E の checkout `osm-v/s44b6-X`、実行担当の原 source `D:\ovr\jcb6`、case E の run root（`TestResults/scenario/s44b6/`、`D:\ovr\s44b6\`）。

### 実測の方法

- base `92964fd6` の main checkout（clean）で code と文書を読んだ。行数は `wc -l`。Unity の build・test は使っていない。
- 計画の入力: program §8 の S4-4b-6 の行（:354）、§4.2 の待ち時間の表（:151-166）、「S4-3c から移送した入力」の S4-4b の項（:404）、「S4-4b-2 から移送した入力」の S4-4b-3 の (2)（:419）、「S4-4b-3 から移送した入力」の S4-4b-6 の項（:432）、「S4-4b-4 から移送した入力」の S4-4b-6 の項（:436）、「S4-4b-5 から移送した入力」の S4-4b-6 の項（:448）と S4-4b-5 の (3)（:421）。実測の事実「要求の時点で単位を取得して足す」「SampleGame を単位に分けて出し、Play ボタンで遊ぶ」。
- 読んだ code（主な物）: `ContentUnitSupply`（:14-40 の合流・取消・lease の規則、:104-134 `EnsureRegisteredAsync`、:205-254 worker と `NextBatch`、:257-330 `RunBatchAsync`、:333-365 `RunSectionAsync`、:367-378 `Finish`、:471-488 組の記録）、`ContentDirectorySession`（:224-231 `AttachUnitSupply`、:233-264 追加の待ち、:269-305 `AppendUnitsInSection`（巻き戻しの失敗で :297-301 が供給を止める）、:323-329 上書きを足す条件、:360-455 待ちの間の load の保留）、`ContentUnitStartup.Install`（:340-395。上書きのある起動は残りの base の単位を :383-384 で 1 つずつ `EnsureRegisteredAsync` で待ち、:385 で上書きを足す）、`ContentUnitAcquisition.AcquireLeasedAsync`（:314-350）と単位ごとの取得（:358-383。installed の単位は `AlreadyInstalled`）、`ContentInstaller`（:43 の transaction の file lock、:61-71 installed の単位も content を検証し直す）、`InstalledRevisionUnits.VerifyAppendInsideLease`（:84-94。登録済みの単位を拒み、祖先の欠けを「登録済み ∪ 足す単位」で見る）、`InstalledRevisionVerifier.VerifyInsideLease`（:53。単位 1 つの検証）、`AbstractApplicationInitializer`（:363-519 の起動の段、:503-519 の初回 Scene の switch（`FirstScene.Length != 0` の時だけ）、:528-536 起動の失敗の後始末、:550-559 `LoadEditorFirstSceneAsync`（:557 が初回 Scene の log）、:840-860 単位の分岐）、`RegisteredUnitsProvider`（:138-144）、test の組み立て `UnitRegistrationFixture`（:20-35 の木、:64-77 既定は全ての単位を cache に取る）と `UnitDemandHarness`（fake の native、`GatedOrigin` は open を 1 つずつ止めるだけで失敗させられない :177-213）、実機の probe `SampleGameUnitPlayProbe`（log の記録器は static で main thread の `Application.logMessageReceived` だけを読む :30-34、`ReadInstalledUnits` は cache の lock を取る）と driver `tools/s44b5-samplegame-units.ps1`（待ちは timedOut を記録して先へ進む型、E1 は `unit-<name>-transport.json` と cache の listing を保存する :139-141）。
- A2 の 3 件が上の事実の一部を確かめ、初稿の誤り（`GatedOrigin` で失敗させられる、呼び出しの位置の書き方、installed の確認だけで済む）を見つけた（§5.1）。

## 1. 目的と対象外

- 目的: 単位に分けた revision で始めた Play で、起動に要らなかった単位を、遊ぶ人がその単位の content を要求する前に手元の cache へ取っておき、要求の時点の待ちから取得を除く。要求の時点に残る待ちを、内訳ごとに製品の記録で観測できるようにする。
- 利用者: (a) 単位に分けた revision で Play する開発者・遊ぶだけの人。Play ボタンを押して遊び、季節に入るなどの要求で止まる時間を短くしたい。操作は今と同じで、足す入力は無い。(b) 待ちを調べる Framework・host の開発者。要求の待ちのどこ（取得・検証・追加の待ち・登録）に時間を使ったかを log で読む。
- 対象外: 単位の並列の取得と、上書きのある起動の起動の段で残りの base の単位を待つ時間（program :436。先読みは起動の後に始まるので縮めない）（D-6）、追加の待ちの短縮（発行中の native の load と登録を重ねる。D-7）、先読みでの登録（D-2）、走っている先読みの仕事を要求で止めること（D-3）、host が先読みの対象を指定する口と先読みを止める設定（D-1）、Player での単位の起動（S4-5）、HTTP の取得元での実測（S4-3b-2）、cache の保持と修理（S4-3c-2）。
- 現況: 単位の session の供給（`ContentUnitSupply`）は、要求された単位と未登録の祖先を 1 本の worker で 1 組ずつ直列に取得し、lease の中で検証し、main thread の追加の区間で session に足す。要求が無い単位は取らない。SampleGame の `spring-full` では、Play を押した時に bootstrap の組 `{common, OutGameScene}`（全 bytes の 0.2803）だけを取り、Title の開始の後に季節に入る要求の時点で `InGameScene`（1,076,212 bytes）と `Season_Spring`（5,228,422 bytes）を取得・検証・追加する（季節の Scene の Stable まで動作確認の run で約 4 秒、内訳は測っていない）。組の記録は番号・単位・状態・区間に入った回数・native の登録の回数・失敗の文だけで、所要と取った bytes を持たず、log にも出ない。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れる物 | 機械が決める物（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| U-1 単位の revision で Play する | なし（今と同じ。Play ボタン） | 先読みする単位 = session の索引の単位のうち、仕事を始める時点で未登録で、まだ試していない物（自動導出、仕事ごと）。順 = 索引の単位の順（自動導出）。先読みを始める時点 = Editor の初回 Scene の load の後（既定値、Framework の起動） | 目的は「要求の前に取っておく」で、対象と時点を利用者に選ばせる理由が無い。revision に入れる単位は開発時の宣言（既存の入力）で既に決まっている |
| U-2 待ちを調べる | なし（log を読む） | 組・仕事ごとの記録の欄と log の 1 行（Framework が終わりに書く） | 目的の「内訳を製品の記録で観測できる」の口そのもの |

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **要求の組:** 今の供給の組。要求された単位と未登録の祖先を取得・検証・追加する。
- **先読みの仕事:** このスライスで足す物。1 つの単位を取得して cache に install し、その単位を lease の中で単位 1 つとして検証し、lease を返して終わる。session に足さない（受け渡し・区間・追加の待ちに入らない）。
- **先読み:** 起動の後に、先読みの仕事を 1 つずつ流すこと。
- **登録した単位 / installed の単位:** session に登録した単位 / cache の receipt の digest が索引と一致する単位。
- **取った bytes（deliveredBytes）:** 組・仕事の取得で単位ごとの取得の状態が `Acquired`（新しく install した）だった単位の、索引の単位の content の bytes（`transport.json` が並べる file の大きさの和。`transport.json` 自身は数えない）の和。`AlreadyInstalled` の単位は 0。取得元の進捗の値は使わない（取得元ごとに 0 から数え直すので）。新しく install できた content の論理の bytes で、取得元との実際の転送量（失敗した取得や取り直しの分を含む）ではない（後続の並列・HTTP の評価で転送量と混同しない）。

### 2.2 理想の形と根

- **理想:** 遊ぶ人が次に要求する content は、要求の時点で既に手元にあり、要求の待ちは「session に足す」と「読む」だけになる。何をいつ取るかは、宣言（何を revision に入れたか）と遊び方から機械で決まり、利用者は指定しない。待ちが残る時は、どの段に時間を使ったかが製品の記録から読める。取得元が遠い（HTTP）時や単位が多い時は、独立した単位を並列に取り、足す区間も遊びを止めない。
- **根 1:** 供給は要求の時点にしか取得しない。要求の前に取る仕事の種類が無い。
- **根 2:** 組の記録に所要と取った bytes が無く、log にも出ないので、要求の待ちの内訳を読めない（S4-4b-5 は「要求の待ちの内訳は測っていない」と残した）。
- **根 3（このスライスでは扱わない）:** 取得は直列で、足す区間は発行中の native の load の終わりを待ち、その間の新しい load を止める（D-6・D-7）。
- **理想との距離:** 本スライスは根 1・根 2 を塞ぐ。先読みの対象は「残り全て」で、遊び方に応じて絞る形（host の指定、近い順）は持たない（D-1）。根 3 は後続へ送る（D-6・D-7。受け取りの条件は §2.6・§2.8）。

### 2.3 設計の決定（担当が決めた物。理由つき）

- **D-1 先読みの対象は、仕事を始める時点で未登録の単位を索引の順に 1 つずつ。** 供給は先読みの仕事を始める時に `_sync` の中で、索引の単位の順（`index.Units` の順。今の `NextBatch` が組の単位を並べる順と同じ）で最初の「登録していない、この Play でまだ先読みを試していない」単位を選ぶ。選ぶ物が無ければ先読みは終わる。`StartPrefetch` は開始の合図だけで、対象の列を渡さない。
  - 理由: (1) program §4.2 の表が S4-4b に割り当てた予防は「Play を始めてから残りを取る、要求の時点の先読み」で、対象は残りである。(2) revision に入れる単位は開発者が宣言で既に選んでいる（`spring-full` なら 4 単位）。対象を絞る入力（host の指定）は、目的から正当化できる利用者の入力ではない（UC の表）。(3) 1 つの仕事を 1 単位にすると、要求が来た時に待たされるのは走っている 1 単位の取得まで（D-3）。祖先は索引の順で先に流れるので、仕事に祖先を含めない。(4) 対象を仕事を始める時に選ぶので、先読みの途中で要求が登録した単位は飛ばされ（記録を作らない）、「未登録」の判定が供給の 1 か所に揃う（A2-ARCH-02）。
  - 撤去・見直しの条件: 1 つの revision に、1 回の Play で要求されない単位が多数入る宣言（季節が複数の `all-full` を単位で出す等）を製品の既定にする時、または disk の予算で先読みが失敗する形が出た時に、対象を絞る形（host の指定、要求に近い順、予算の優先）を所有の行で決める（§2.8）。数値の閾値は置かない。
  - 先読みを止める設定は作らない（目的に止める理由が無く、作ると利用者の入力が増える）。比較の基準の run 用の内部の切り替えも作らない（基準は S4-4b-5 の実測と、offline の先読みの無い対照）。
- **D-2 先読みは登録しない。登録は今どおり要求の時点。**
  - 理由: (1) 追加の区間は発行中の native の load の終わりを待ち、待ちの間の新しい load・instantiate を止める（`ContentDirectorySession` :233-243）。先読みが登録すると、遊ぶ人が要求していない時点で遊びの load を止める。(2) 後から足した単位の後の要求が返す実体は登録の時点で変わる（実測の事実「同じ revision の単位を load の後に足す」）。登録の時点を要求の時点のまま保てば、13 章の「単位の追加」の保証と既存の test の前提が変わらない。(3) 区間の失敗は供給を止めうる（:297-301）ので、要求していない時点に区間を走らせない。(4) program の行の候補「`EnsureRegisteredAsync` を要求の無い単位に呼ぶ」は登録まで行うので採らない。
  - 結果: 先読みの後に残る要求の時点の待ちは、列の待ち・取得（installer は installed の単位も content を検証し直すので 0 にならない。`ContentInstaller` :61-71）・lease の中の検証・main thread への受け渡し・追加の待ち・区間（native の登録と root の照合）・load になる。これを D-5 の記録で観測する。取得と lease の中の検証の所要は先読みの後も 0 にならない。
- **D-3 要求を先にし、走っている先読みの仕事は止めない。** worker は、待ちの列に要求があれば要求の組を作り、要求が無い時だけ次の先読みの仕事を始める。要求の組の作り方（`NextBatch`）は変えない（先読みは列に入れない）。走っている先読みの仕事は止めない（止めて捨てると取り直しになり、止める規則の分だけ lease の状態が増える）。要求が待たされるのは、走っている先読みの仕事 1 つの終わりまで。要求の単位が走っている先読みの仕事の単位でも合流しない（先読みは登録しないので、要求は次の組で installed を確かめて足す）。要求の組の失敗は先読みに作用しない（先読みは続く）。走っている仕事を止める形は S4-4b-10 の入力にする（取得元が遠いと 1 単位の待ちが長くなるため）。
- **D-4 先読みの失敗は要求と session を失敗させない。** 先読みの仕事が失敗したら（取得の失敗・単位の検証の失敗・予算）、その仕事の記録を `Failed` にして Warning の log を 1 行出し、以後の先読みの仕事を始めない（取得元が落ちている時に同じ失敗を繰り返さない）。session・供給は止めず、要求の組は今どおり自分で取得する。供給の停止（Play の停止・close・巻き戻しの失敗）は、走っている先読みの仕事を今の要求の組と同じ供給の停止の token で取り消し、以後の仕事を始めない。半端な install を公開しないのは installer の規則のまま。
- **D-5 組と先読みの仕事の記録に、種別・取った bytes・段の時刻を足し、終わりに log を 1 行出す。**
  - 記録を作る時点: 組・仕事を始める時（worker が `_sync` の中で選んだ時）。番号は始めた順（今と同じ数え方を先読みの仕事と共有する）。
  - 記録の欄（`ContentUnitSupplyBatchRecord` に足す。internal）: 種別（`Request` / `Prefetch`）、取った bytes（§2.1）、`AlreadyInstalled` だった単位の数、段の所要（ms）。段は連続する時刻の差で、`queueMs`（要求の組だけ: 組の待ち手のうち最も早い要求を受けた時 → 組を始めた時）、`acquireMs`（始めた時 → 取得の終わり）、`verifyMs`（→ lease の中の検証の終わり）、`handoffMs`（要求の組だけ: → main thread の継続が `BeginAppendWait` を呼んだ時）、`appendWaitMs`（→ 区間に入った時）、`sectionMs`（→ 区間の終わり）、`totalMs`（要求の組は最も早い要求を受けた時、先読みの仕事は始めた時 → 終わり）。入らなかった段は値を持たない。失敗で終わった組・仕事は、失敗した時に入っていた段の所要を終わり（`Finish`）までとして記録し、その後の段は値を持たない。届いた段の和は `totalMs` に等しい（同じ単調時計で測る。時計は供給の constructor に internal の引数で注入でき、既定は `Stopwatch`）。
  - 追加の待ちの観測: `ContentDirectorySession` に、`BeginAppendWait` が待ちに入った回数の internal の読み口を足す（先読みの仕事が待ちに入らないことを test で直接数える。A2 の J-04）。
  - log: 組・仕事が `Succeeded` か `Failed` で終わった時に 1 行（`Stopped`・`Abandoned` は書かない）。形は `[ContentUnits] supply batch=<番号> kind=<Request|Prefetch> units=<名前,…> state=<状態> deliveredBytes=<n> alreadyInstalled=<n> queueMs=<n> acquireMs=<n> verifyMs=<n> handoffMs=<n> appendWaitMs=<n> sectionMs=<n> totalMs=<n> registerCalls=<n>`（入らなかった段は `-`）。`Failed` は Warning で末尾に `failure=<文>`、`Succeeded` は Log。
  - 書く thread と時機: 常に main thread。main thread で終わる組（区間の結果で終わる要求の組）は `Finish` の中でその場で書く（区間の巻き戻しの失敗で供給が止まった後でも書く。その Play の中の結果なので）。worker で終わる組・仕事は `postToMain` で渡し、継続は走る時に `_sync` の中で供給の停止を確かめ直し、止まっていれば書かない（停止の前に渡した継続が停止の後・次の Play で走っても書かない）。渡しは `Finish` の最後（状態 → 待ち手 → `Done` の後）に置き、渡す口の例外は飲み込む（`Finish` は投げない。待ち手と `Done` を必ず終える）。
  - 理由: 目的の「内訳を製品の記録で観測できる」。S4-4b-5 が S4-4b-6 へ送った (3)（区間の所要を実データで測る）を、この記録で答える。log は観測の土台で、解釈は利用者が行う（判定の照合はこの行を数える）。log の書き込みを注入する層は作らない（書き手は 1 つで、test は main thread の `Application.logMessageReceived` で受けられる）。
- **D-6 単位の並列の取得は本スライスで作らない。** 理由: 先読みが済んだ単位の要求では取得が待ちから外れるので、並列の取得が縮める待ちは「先読みが済む前に、互いに独立な未取得の単位を同時に要求した」時と、上書きのある起動で残りの base の単位を待つ時（program :436）だけになる。その大きさは取得元の遅れ（HTTP）と単位の数で決まり、手元の directory の SampleGame の数値で方式を決めない。所有の後続へ送る（§2.6）。本スライスの記録（D-5）の取得と列の待ちの所要がその入力になる。
- **D-7 追加の待ちの短縮（発行中の native の load と登録を重ねる）は本スライスで作らない。** 理由: 今の供給は「load の途中の登録」を重ねない形で塞いだ（13 章「まだ保証しないこと」、S4-4b-2 は重ねた時の native の振る舞いを測っていない）。短縮はこの排他の契約を変えるので、native の振る舞いを測るスパイクを先に要する。本スライスの記録の追加の待ちと区間の所要が、その要否の入力になる（§2.6）。
- **D-8 risk を `high` に上げる。** 理由: 供給の worker の仕事の選び方（並行処理）と、停止の経路での取得の lease の持ち主（寿命）を変える。program の行は `normal` だが、S4-3c が同じ理由で `high` にした前例に揃える。program の行の risk の欄を同じ変更で直す。
- **D-9 先読みを始める所は Framework の起動の終わり、置き場は `ContentUnitStartup`。** `ContentUnitStartup` に `StartPrefetch(ContentDirectorySession)`（internal）を足す。session に供給が付いていれば供給の先読みの開始の口を呼ぶ。供給が無い・止まっている・既に始めた時は何もしない。**投げない**（起動の try の中で呼ぶので、投げると起動の失敗の後始末に入る。A2-ARCH-07）。`AbstractApplicationInitializer` は、初回 Scene の switch（:503-519。`FirstScene.Length != 0` の時だけ入る）の Editor の case で、`LoadEditorFirstSceneAsync` が成功した後に、session が単位の列の時だけ 1 回呼ぶ。`FirstScene` が空なら先読みしない。先読みの仕事の選択と実行は `ContentUnitSupply` が持つ。
  - 理由: (1) 初回 Scene の load の後なら、先読みの取得の I/O が起動の段（UICommon・SceneResourceMap・Title）と競わない。(2) 単位の session と供給の寿命の持ち主は起動の配線と session で、host は session を持たないので、host に口を出さない（公開 API を足さない）。(3) Player は単位の key を拒むので（04 章 §4.7）、呼ぶ所は Editor の経路だけ。
  - 上書きのある起動（`Install` の :381-389）は、起動の中で残りの base の単位を要求として登録し終え、`AppendOverlayInSection` を同期に呼んでから戻るので、先読みは上書きの後に始まり、対象は残った単位だけになる（A2-ARCH が順を確かめた）。
- **D-10 先読みの仕事の検証、先読みは installed の content を消さない、要求は先読みした単位を先に回収する。**
  - lease の中の検証は、単位 1 つの `InstalledRevisionVerifier.VerifyInsideLease`（索引の digest と単位の identity で、祖先と登録を見ない）。要求の組の `VerifyAppendInsideLease` は使わない（1 単位の仕事では祖先が欠けて必ず失敗し、登録済みの単位を拒むため。A2-ARCH-03）。
  - **先読みの取得は、cache の installed の content をどの revision の物も消さない。** 取得の中の容量の確保（installer の content の予約 `EnsureCapacityUnsafe`、索引の写し `WriteRevisionIndex`、単位の記録の写し `WriteUnitRecords`）は、どれも `ContentCacheStore.MakeRoom` を通り、今は pin と保護の列に無い revision を実際に消す（:196-246。消した後に install が失敗しても戻らない）。先読みの取得ではこの 3 つの確保を「追い出さない」形で行う: 追い出さずに予算に収まらなければ、何も消さずに `BudgetUnsatisfied` を投げる（staging と tombstone の掃除は今どおり走る。どちらも installed の content ではない）。先読みの仕事は `Failed` になり、D-4 で以後の先読みを始めない。
  - 理由: 外部計画レビュー 1 巡目の P1-1。先読みが追い出せると、同じ revision の未登録の installed の単位（前の Play で取った物）を消し、その単位の取得元が使えない時に、先読みが無ければ `AlreadyInstalled` で成功した要求を失敗させる（I2 の違反）。先読みは要求されていない取得なので、cache の中身を減らす権利を持たせない。保護の列に同じ revision の全ての単位を足す形は、他の revision の content を要求なしに消す副作用を残すので採らない。
  - 実装の形: `MakeRoom` に「追い出さない」の引数を足し、3 つの確保の口と、取得の要求（`ContentAcquisitionRequest`・`ContentInstallRequest`）に internal の欄で運ぶ。公開の型の public の面（constructor・property）は変えない。既定は今の振る舞い（追い出す）で、要求の組・Play を押した時の取得・他の呼び手は変わらない。供給の先読みの仕事だけが「追い出さない」を渡す。
  - **要求の組の容量の確保は、この Play の先読みが新しく install した未登録の単位を、他の cache より先に回収する。** 追い出しの順（`ContentEvictionPolicy.Select`）は install の時刻の古い順だけなので、先読みが成功して空きを使うと、後の要求の確保が前からあった installed の単位（先読みの無い時なら残った物）を先に消しうる（外部計画レビュー 2 巡目の P1）。供給は、この Play で先読みの仕事が `Acquired` で入れた単位（`AlreadyInstalled` だった単位は含めない）の identity を記録し、要求の組の取得に「先に回収する列」として渡す。`MakeRoom` は、pin・要求の対象・保護の列（登録した単位 ∪ 組の単位）を守った上で、先に回収する列の単位を今の規則の候補より先に消し、それでも足りない時だけ今の規則の候補へ進む。回収した単位は先読みの記録から外す（次の要求はそれを取り直す）。
  - 理由: 先読みが新しく入れた物を全て回収すれば、cache の中身は先読みが無かった時に戻る（先読みは何も消さないので、先読みが増やしたのは新しく入れた単位と、その索引・単位の記録の写しだけ）。だから要求の確保が消す既存の cache は、先読みが無い時に消す物を越えない。一般の cache で、投機的に先に取った物を低い優先で入れ、実際に使われるまでは先に捨てる形と同じ考え方で、ここではこの Play の中だけの記録（永続の印を cache に書かない）に留める。Play をまたいだ扱い（前の Play の先読みで残った単位）は、ただの installed の単位で、保持の方針は S4-3c-2。
  - 実装の形: 「追い出さない」と同じ経路（取得の要求 → install の要求 → `EnsureCapacityUnsafe` → `MakeRoom`）で、internal の「先に回収する列」を運ぶ。既定は空で、今の振る舞いと同じ。
  - 具体化（外部計画レビュー 3 巡目の Phase B への注意。条件の意味は変えない）: (1) 先に回収する列に入れる根拠は、仕事全体の `Succeeded` ではなく単位の取得の結果が `Acquired` だったこと（install の後に lease の中の検証が失敗して仕事が `Failed` でも、新しく installed になった単位は列に入れる）。`AlreadyInstalled` は入れない。回収した単位・その後に登録した単位は列から外す。(2) `AcquireLeasedAsync`（:308-350）は索引の写しを置かない。「追い出さない」と「先に回収する列」は、供給の先読みの仕事と要求の組が実際に通る確保の口だけに通し、`WriteRevisionIndex`・`WriteUnitRecords` は実際の呼び出しの経路が無ければ変えない。先読みのために新しく写しを書かない。(3) AC-F6 の test は、予算（metadata を含む）について「先読みなしでは `u3` が回収なしに収まる」「先読みありでは `u3` に `group` の回収が要る」の両側の前提を assert してから本題を確かめる。
  - 先読みの保護の列は要求の組と同じ規則（登録した単位 ∪ 仕事の単位）。要求の組の保護の列は今のまま（先読みした単位を保護に足さない。足すと、先読みが cache を埋めた時に要求の取得が空きを作れず I2 を破る。A2-ARCH-11）。
  - **revision 2: 要求が先読みの単位を使った時の回収の順（§7 の R2-1、owner の決定 2026-12-08。外部計画レビュー revision 2 の 1 巡目と owner の決定（§2.9）で確定）。**
    - 根拠（`ff04ee25` の code）: 要求の取得が先読みの単位を `AlreadyInstalled` で使うと、供給はその単位を先読みの記録（`_speculative`）から外す（`ContentUnitSupply.cs` :423-424）。その単位の receipt の `installedUtc` は先読みの時のまま残る。`AlreadyInstalled` は到着点の段の早期 return（`ContentAcquisition.cs` :162-164 → `ObserveArrival` :267-296）、installer の再利用（`ContentInstaller.cs` :63-72）、install の失敗の後の到着の読み直し（`ContentAcquisition.cs` :227-235）で返り、どれも receipt を書かない（`installedUtc` を書くのは新しい install の :80 だけ）。追い出しの順は `installedUtc` の古い順（`ContentEvictionPolicy.Select` :18、`ContentCacheStore.MakeRoom` :231-236）。先読みが無ければ、その単位は要求が新しく install し、その時の時刻を持つ。だから要求が触った先読みの単位どうし、またはそれと要求が新しく入れた単位の回収の順が、先読みが無い時と逆になりうる（R2-1 の順序）。
    - **決定（論理の取得順。owner の決定 2026-12-08 の Q2）:** 供給は、この session で要求が初めて取った単位に、単位ごとの論理の取得順（供給の中の通し番号。時計は使わない）を付けて memory に持つ。要求の組の容量の確保は、次の順で候補を並べる。
      1. 投機中の entry（先読みの記録の単位）: 今どおり最優先で回収する（「先に回収する列」。順は今のまま）。
      2. session の前からある entry（論理の取得順を持たない entry）: 今の policy の順（`installedUtc` → `ContentSet` → `Revision`）。
      3. この session で要求が初めて取った entry: 論理の取得順の小さい順。
      - 論理の取得順を付けるのは、要求の組の取得の結果で状態が `Acquired`（普通の新しい取得。回収の後の取り直しを含む）の単位と、`AlreadyInstalled` でその時に先読みの記録にあった単位（昇格）。供給は取得の結果の単位の並び（`result.Units`、単位を取得した順）の順に番号を付ける。だから組の中の順も取得の順になり、組が後の単位で失敗しても、取得に着いた単位には番号が付く。
      - 既存の entry の再利用（先読みの記録に無い単位の `AlreadyInstalled`。前からあった単位、先読みの仕事で `AlreadyInstalled` だった単位、既に番号を持つ単位）では、昇格も番号の更新もしない（M-28・M-32）。
      - `Acquired` で取り直した単位には新しい番号を付ける（前の番号を残さない。M-33）。取得の後の cache で installed でない単位の番号は、先読みの記録と同じ所（:427）で捨てる（候補に出ないので答えは変えない掃除）。
      - 取得に着いて失敗した単位（到着点の検証の失敗など）と、取得に着いていない単位は、番号を持たず先読みの記録に残る（今の :423-424 の状態の条件のまま。R2-2、M-31）。
      - 番号の鍵は `MakeRoom` の他の列と同じ `ContentSet` + 改行 + `Revision`（`EnsureCapacityUnsafe` が単位の identity に要求の contentSet を付ける）。
      - receipt・pin・cache の file は書かない。物理の install の時刻はそのまま。論理の取得順は要求の組の取得の要求に載せる物で、store・static には持たない。先読みの仕事（`evict: false`）の確保は何も消さないので渡さない。
    - **意図した変更（owner の決定 2026-12-08。I4 にも書く）:** この順は、先読みの有無に関わらず供給の要求の組の確保に効く。今の policy は session で要求が入れた entry も `installedUtc` で並べるので、壁時計が逆行・同値の時に答えが違う（今は時計の読みと名前で決まり、revision 2 は取得の順で決まる）。時計が単調に進み、session の entry が前からある entry より新しい通常の時は、同じ答え。非供給の経路（Play を押した時の取得、明示の `ContentCacheStore.Evict`、別の session）は変えない（既定は論理の取得順なし）。
    - 実装の形: 論理の取得順（鍵の順の列）は「先に回収する列」と同じ経路（`AcquireLeasedAsync` の internal の引数 → 取得の要求 → install の要求 → `EnsureCapacityUnsafe` → `MakeRoom`）で internal の欄として運ぶ。`ContentEvictionPolicy.Select` に省略可能な引数（順の付いた鍵の列）を足す。列に無い entry を今の規則で並べた後に、列の entry を列の順で並べる。既定は空で今の答えと同じ。順の規則は policy の 1 か所に残し、:11-12 の注記を直す。installer・`ContentUnitAcquisition` の単位ごとの取得・時計は変えない。公開の型の public の面は変えない。
    - **方式の比較**（owner が挙げた方式と、外部計画レビューの案を含む）:
      - A `installedUtc` の書き換え: 不採用。(1) `AlreadyInstalled` を返す 3 つの経路のうち 2 つは installer の transaction の外で、書き直しの transaction を取得の側へ足すことになる。(2) 公開した revision を上書きしない installer の規則（`ContentInstaller.cs` :65）に反し、検証の対象の receipt を他の reader の lease の下で書き換える。(3) 物理の時刻と回収の順の論理を 1 つの欄に混ぜ、session の外へ永続する。
      - B' 昇格した単位だけ壁時計の読みで順の時刻を補正する（A3 統合案）: 不採用。外部計画レビューの 3 の指摘のとおり、時刻が第一の鍵なので、同値は通し番号で分けられても、壁時計の逆行が取得の間に入る位置が先読みの有無で違うと順が逆になる。対応する時計の読みを揃えた比べ方でしか保証できず、補正用の時計を installer まで運ぶ改修も要る。
      - B'' 論理の取得順（採用。外部計画レビューの最小案、owner の決定）: 時計に依らないので、先読みの有無で取得の順が同じなら、session の entry の順も同じになる。installer と単位ごとの取得を変えない。代わりに、逆行・同値の時に今の policy と答えが違う（意図した変更）。
      - E 昇格した単位だけを末尾に置く: 不採用。要求が普通に新しく取った単位は時刻で前からある entry と混ざるので、昇格の後に取った単位より昇格した単位が後になり、I2 を破る。B'' は普通の新しい取得にも番号を付けるので、この問題が無い。
      - F 組の取得が返った後に、組に 1 つの番号を付ける: 不採用。組の中の単位が同じ番号になり、名前の順で決まる。B'' は単位ごとに取得の順で付ける。
      - G 昇格した単位を保護の列に足す: 不採用（A2-ARCH-11 と同じ。要求が空きを作れず I2 を破る）。
      - H 昇格した単位を先に回収する列に残す: 不採用（DR-2 の P1 そのもの）。
      - J 要求の時点に取得元へ問い合わせて、先読みが無い run の成否を確かめる: 不採用（owner の決定 2026-12-08）。転送と検証を伴い、先読みの目的を消す。
    - **考慮点ごとの I2**（比べる 2 つの run の定めは §2.4 の I2 の「比べる 2 つの run」）:
      - 普通の要求の新しい取得との順: 普通の新しい取得と昇格は、どちらも単位ごとに取得の順で番号を持つ。先読みの無い run では、昇格した単位はその要求で新しく取った単位になり、同じ位置の番号を持つ。順は同じ。成り立つ。
      - 組の途中の失敗: 番号は取得の結果の単位ごとに付くので、失敗の前に取得に着いた単位は番号を持つ（先読みの無い run でも、その単位は install されている）。取得に着いていない単位は番号を持たず、先読みの記録に残る（先読みの無い run には在らず、先に回収するのが正しい）。この順の性質は成り立つ（§2.4 の I2 の保-5）。組の途中の失敗とその前の容量の確保の副作用が、先読みの有無で違う結果を残す事は保証しない（I2 の非-1〜非-4。owner の決定 2026-12-08）。
      - 既存の cache の再利用: 前からあった単位は番号を持たず、両方の run で同じ `installedUtc` で、session の entry より前に並ぶ。要求の `AlreadyInstalled` でも番号を付けない。成り立つ。
      - 時計の同値・逆行: session の entry の順は時計を読まない。前からある entry の時刻は両方の run で同じ。成り立つ（今の policy との違いは、上の「意図した変更」）。
      - `AlreadyInstalled` の早期 return が installer を通らない事: 番号は供給が取得の結果の単位ごとの状態から付けるので、3 つの経路のどれでも同じ。成り立つ。
      - 取得元の成否が先読みの後に変わる事: 先読みの cache hit で省いた取得元からの取得は、§2.4 の比べ方の定め（owner の決定 2026-12-08 の Q1）で、同じ要求の時点に正常に取れたと仮定する。その下で成り立つ。予算・受け入れ・検証・登録の成功は仮定しない。回収された単位の取り直しの失敗と、先読みの副作用で既存の cache を失わない事は、仮定せずに保証する（AC-F5・AC-F6・DR-2 の対照・AC-F7）。
      - cache の file を外から変える事: 比べ方の外（Q1）。取得に着いて失敗した単位が先読みの記録に残る仕組みは AC-F8 が確かめる。

### 2.4 このスライスの問いと、進める最低条件

- **このスライスが答える問い:** 単位に分けた revision の Play で、起動の後に未登録の単位を要求の前に cache へ取る先読みを、登録の時点と既存の供給の保証を変えずに入れ、SampleGame の実際の Play ボタンの流れで季節に入る要求の時点の取得（新しく取る bytes）を無くし、残る待ちの内訳を製品の記録で読めるか。
- **不変条件:**
  - **I1 先読みは登録した単位の集合も登録の時点も変えない。** session の登録した単位は要求の組の区間でだけ増え、先読みの仕事は区間に入らず、追加の待ちに入らず（遊びの load を止めず）、native の登録を呼ばない。
    - 崩しうる経路: 先読みを `EnsureRegisteredAsync` で実装する（program の候補）。先読みの仕事を要求の組の型で作り受け渡し（`Handoff`）と区間へ流す。`NextBatch` が先読みの単位を要求の組に混ぜる。先読みの仕事が `BeginAppendWait` を呼ぶ。`StartPrefetch` が session に単位を足す口を呼ぶ。
    - 探索した境界: `ContentUnitSupply` 全体、`ContentDirectorySession` の追加の口（:224-329）、`RegisteredUnitsProvider` の要求の口（:138-144）、`ContentUnitStartup.Install`。上書きの層の足し方との順は A2 が確かめた（D-9）。
  - **I2 先読みは要求を悪くしない。** 先読みが無い時に成功する要求は、先読みがあっても成功し同じ答え（単位・root の key・表現・値）を返す。先読みの失敗で要求・session・起動は失敗しない。要求の組は、まだ始まっていない先読みの仕事より先に始まる。
    - 崩しうる経路: 先読みの失敗で供給を止める（`Stop` や `_faulted`）。先読みの仕事を要求と同じ FIFO の列に並べる。先読みの失敗の例外を要求の待ち手へ渡す。先読みが cache に半端な install を残し要求の取得が `AlreadyInstalled` と読む。先読みの lease が要求の取得の削除・置き換えを拒む。要求の組の保護の列に先読みした単位を足し、要求の取得が予算の空きを作れない（D-10）。先読みの取得が予算の確保で同じ revision の未登録の installed の単位を消し、その単位の取得元が使えない時に要求が失敗する（外部計画レビューの P1-1。D-10 の「追い出さない」で塞ぐ）。`StartPrefetch` が投げて起動を失敗させる（D-9）。
    - 探索した境界: `ContentUnitSupply` の worker と `Stop`、`ContentUnitAcquisition.AcquireLeasedAsync` の保護する revision の列（:314-350）と索引の写し（:254-268）、`ContentInstaller` の transaction の lock（:43）と容量の確保（:92-93）、`ContentCacheStore.MakeRoom`（:196-246）と単位の写しの確保（`.Units.cs` :31-41、:96-115）、`AbstractApplicationInitializer` の起動の try（:503-536）。未確認: `ContentCacheStore` の lease の内部は呼び出しだけ読んだ。
    - 崩しうる経路（2 巡目の P1）: 先読みが空きを使い、後の要求の確保が install の時刻の古い順で前からあった未登録の単位を消し、その単位の取得元が使えない時にその単位の要求が失敗する。D-10 の「先に回収する列」で塞ぐ。
    - 成り立つ範囲: I2 は、この session の 1 本の worker が順に行う要求について言う（先読みが無い同じ順の要求と比べる）。先読みは installed の content を消さず（D-10）、要求の確保は先読みが新しく入れた単位を先に回収する。同じ cache root を別の session・process が同時に取得する時の成否（transaction の lock の `Busy`。`ContentCacheStore.AcquireTransaction`）は今どおり保証しない（今回の実装の対象ではない）。
    - **成り立つ範囲の明示（revision 2、owner の決定 2026-12-08。意図した変更）:** I2 は、下の「保証する事」に限る。「保証しない事」は、取得の途中の失敗と容量の確保の副作用の型で、後続の cache 管理の課題（S4-3c-2、§2.8）へ送る。比べ方は上の「比べる 2 つの run」（Q1 の仮定を含む）。
      - **保証する事**（今の AC・test と実装が確かめている物）:
        - 保-1 先読みの失敗・停止で、要求・session・起動は失敗しない。要求の組は、まだ始まっていない先読みの仕事より先に始まる（AC-P3・AC-P4・AC-F1・AC-F2・AC-F4）。
        - 保-2 先読みが済んだ単位の要求は、取得元から取らずに（`AlreadyInstalled`）成功し、先読みが無い時と同じ答えを返す（AC-P2）。
        - 保-3 先読みの取得は、cache の installed の content をどの revision の物も 1 つも消さない。予算に収まらなければ、何も消さずに先読みが失敗する（AC-F5）。
        - 保-4 要求の組の容量の確保は、投機中の entry（先読みが新しく入れ、まだ要求の取得に着いていない単位）を、回収できる物から順に、他の entry より先に回収する（AC-F6）。
        - 保-5 要求の取得に着いた単位（`Acquired`・昇格）は、組の成否に関わらず投機中から外れ、論理の取得順に入る。取得に着いていない単位、着いて失敗した単位は、投機中に残る。前からある entry は昇格させず、順も変えない。再利用では順を更新せず、取り直しでは付け直す（DR-2 の対照の test `AUnitAFailedRequestAcquired_IsNotReclaimedAsPrefetched`、AC-F7 (i)〜(v)、AC-F8）。
        - 保-6 保-3〜保-5 の結果として、ある run のそれまでの要求の確保が全て「確保の時に投機中の entry を全て回収できる（その組の保護の列に無く、削除の lease が取れる）」を満たす時、次の要求の確保が回収する投機中でない entry とその順、その要求の成否は、先読みが無い run と同じ。AC-F6・AC-F7・DR-2 の対照は、どれもこの条件を満たす順序（空きの要る要求の組に投機中の単位が無く、lease を持つ者が居ない）で確かめる。D-10 の revision 1 の理由の文「要求の確保が消す既存の cache は、先読みが無い時に消す物を越えない」も、この条件の下の主張と読む。
      - **保証しない事**（取得の途中の失敗と容量の確保の副作用の型。後続 S4-3c-2 の入力）:
        - 非-1 要求の組が投機中の単位を含む時、その単位は組の保護の列に入って回収できない。そのため、組の前の単位の確保が、先読みが無ければ要らなかった既存の entry を回収しうる。その後にその単位の取得が失敗すると、回収は無駄になる（外部レビューワーの例。`ContentUnitSupply.cs` :404 の保護の列、:410 の先に回収する列から組の単位を除く所）。
        - 非-2 投機中の entry の削除の lease が取れない時（他の reader が使っている等）、確保はそれを飛ばして既存の entry を回収しうる（`ContentCacheStore.cs` :240-245）。
        - 非-3 非-1・非-2 が起きた後の cache の中身と後の要求の成否は、先読みが無い run と違いうる。
        - 非-4 組が途中で失敗した時の cache の片付け（その組が入れた単位、その組の確保が消した entry を戻す・回収する規則）。今の規則（取得に着いた単位は残る）のままで、設計しない。
        - 既に範囲の外の物（変えない）: 同じ cache root への別の session・process の同時の操作、外からの cache の改変、Q1 の仮定の外の取得元の成否の変化。
      - 境界の読み方: 保-4・保-5 は、非-1〜非-3 の順序の中でも成り立つ性質（回収の順と、投機中かどうかの印）である。保証しないのは、その性質の下でも確保の量と取得の成否が先読みの有無で変わる結果だけ。非-1〜非-4 に当たる順序で test が赤になっても、I2 の違反として扱わない。保-1〜保-6 の AC が赤なら違反。
    - 崩しうる経路（revision 2、§7 の R2-1）: 要求が先読みの単位を `AlreadyInstalled` で使って先読みの記録から外した後、その単位の回収の順が先読みの時の `installedUtc` のまま残り、要求が触った単位どうし（または要求が新しく入れた単位との）回収の順が先読みが無い時と逆になる。その単位の取得元が使えない時に後の要求が失敗する。D-10 の revision 2 の論理の取得順で塞ぐ。普通の新しい取得に番号を付けない、前からあった単位にも番号を付ける、後の `AlreadyInstalled` で番号を更新する、取り直しに前の番号を残す、取得に着いていない単位まで先読みの記録から外す、も同じ所を崩す（M-27・M-28・M-32・M-33・M-31）。
    - 比べる 2 つの run（revision 2。owner の決定 2026-12-08 の Q1）: 「先読みが無い同じ順の要求」は、要求の順と各取得元の成否が同じ run とする。ただし、先読みありの run で先読みの cache hit によって省いた取得元からの取得は、先読みが無い run では、同じ要求の時点に取得元から正常に取得できたと仮定する。仮定するのはその取得元からの取得だけで、予算・受け入れ（admission）・検証・登録の成功は仮定しない。
      - この仮定は、後で取得元を失う場合を一律に除く物ではない。実際に回収された単位の取り直しの失敗と、先読みの副作用で既存の（offline で使える）cache を失わない事は、仮定せずに保証する（AC-F5・AC-F6・DR-2 の対照・AC-F7）。比べ方の前提から外れる事は、実際の利用で cache hit を失敗させてよい事を意味しない。
      - 外からの cache の改変（cache の file を供給の外で変える・壊す）は比べ方の外。取得に着いて失敗した単位を先読みの記録に残す仕組みは AC-F8 が確かめる。
      - session の entry の回収の順は時計を読まない（D-10 の revision 2）ので、時計の読みを揃える定めは要らない（A3 統合案の定めは外した）。session の前からある entry の時刻は、両方の run で同じ。
  - **I3 止めたらその Play の物を残さない。** 先読みの仕事が走っている・始まる前に Play を止める・session を閉じると、worker は終わり、取得の lease は返り、半端な install は公開されず、以後の先読みの仕事は始まらず、Play の後に全ての単位の削除の lease が取れ、停止の後に先読みの log は書かれない（次の Play の記録器に入らない）。
    - 崩しうる経路: 先読みの取得に供給の停止の token を渡さない。worker が停止の後に次の先読みの仕事を始める。先読みの仕事の lease の返却を成功の経路で忘れる。停止の前に渡した log の継続が停止の後・次の Play で走って書く。
    - 探索した境界: `ContentUnitSupply.Stop`（:140-172）、`RunAsync`（:205-229）、`RunBatchAsync` の lease の返却（:265-305）、session の停止の経路は呼び出しだけ。
    - このスライスで変えないこと: 停止の後の取消が installer に届くまでの transaction の file lock の窓は、今の要求の組と同じ規則のまま。Domain Reload 無効ですぐ次の Play に入ると、古い worker の install の lock が次の Play の取得を `Busy` にしうる（先読みは取得の時間が長いのでこの窓に当たりやすい。A2-ARCH-09）。測らず、S4-4d の入力にする（§2.8）。
  - **I4 既存の要求の組の振る舞いを変えない。** 要求どうしの合流・組の作り方（祖先だけの要求が先）・取消・lease の持ち主・巻き戻し・停止の規則（`ContentUnitSupply` :14-40 の文書）は今のまま。`Finish` は状態 → 待ち手 → `Done` の順で、投げない。
    - 崩しうる経路: `NextBatch` の選び方を先読みのために書き換える。記録の欄・log を足す時に `Finish` の順を変える、log の渡しが投げて待ち手が終わらない（A2-ARCH-06）。
    - 意図した変更（revision 2、owner の決定 2026-12-08）: 供給の要求の組の容量の確保の候補の順は、D-10 の revision 2 の順（投機中の entry → session の前からある entry を今の policy の順 → この session で要求が初めて取った entry を論理の取得順）に変わる。先読みの有無に関わらず効く。壁時計が逆行・同値の時は、今の policy（`installedUtc` → 名前）と答えが違う。時計が単調に進む通常の時は同じ答え。合流・組の作り方・取消・lease の持ち主・巻き戻し・停止・`Finish` の規則は変えない。非供給の経路（Play を押した時の取得、明示の `ContentCacheStore.Evict`、別の session）は変えない。
- **成立条件:**
  - **S1 起動の後に先読みが流れる。** 単位の session の起動の後に先読みを始めると、未登録の各単位について先読みの仕事が索引の順に 1 つずつ走り、全て `Succeeded` で、各仕事の取った bytes がその単位の content の bytes に等しく、その単位が installed になり、登録した単位は増えない。
  - **S2 先読みの済んだ単位の要求から取得が消える。** 先読みが済んだ後の要求の組は、取った bytes が 0、`AlreadyInstalled` だった単位の数が組の単位の数に等しく、成功する。先読みの無い同じ要求の組は取った bytes が組の単位の content の bytes の和になる（対照）。
  - **S3 実際の Play ボタンで季節に入る要求から取得が消える。** SampleGame の `spring-full` で、空の cache から Play ボタンを押し、初回 Scene（Title）の log の後に先読みの仕事 2 つ（`InGameScene`、`Season_Spring`）が `Succeeded` の log を出し、その時点まで要求の組の log が無く、開始の操作の後に季節の Scene が Stable になり、季節に入る要求の組の log の取った bytes が 0 で、Error・Exception が無い。
  - **S4 内訳が記録に在る。** `Succeeded`・`Failed` で終わった全ての要求の組と先読みの仕事が終わりに D-5 の形の log を 1 行出し、S3 の季節に入る要求の組の行に列の待ち・取得・検証・受け渡し・追加の待ち・区間・全体の所要の値がある（値の大きさは判定しない）。

### 2.5 受け入れ条件

軸は 4 つ: **P**（先読みと優先。offline）、**F**（失敗と停止。offline）、**O**（記録と log。offline）、**E**（実際の Play ボタン。実機）。offline の小項目は §5 の表で test の完全名を結ぶ。期待は fixture の固定の値（`UnitRegistrationFixture` の木と payload）と本文の規則から test が書き、製品の method で算出しない。

**offline の共通の前提:** P・F・O の test は fixture を bootstrap の組だけを cache に取る形（`UnitRegistrationFixture.CreateAsync(acquire: {"boot"})`）で作り、`StartPrefetch` の前に `group`・`u1`・`u2` が installed でないことを assert する（前提の対照。A2 の J-01・ARCH-01）。新しい test は `[Timeout]` を持つ。期待する単位の順は test が fixture の索引の file（`revision.json`）の単位の並びから読む。

- **AC-P1（S1、I1）:** bootstrap の組だけを登録した session で `StartPrefetch` を呼び、worker の終わりを待つと、(a) 記録はちょうど 3 つ（`group`・`u1`・`u2` の各 1 つ、索引の順、種別 `Prefetch`、全て `Succeeded`）で、他の記録が無い、(b) 各記録の取った bytes がその単位の content の bytes（fixture の固定値から test が数える）に等しく 0 でなく、`AlreadyInstalled` が 0、(c) 区間に入った回数と native の登録の回数が 0 で、native の log に `register` の行が増えない、(d) 全ての仕事の後に cache で 3 単位が installed、(e) session の登録した単位は bootstrap の組のまま、(f) session の追加の待ちに入った回数が 0、(g) boot の native の load を発行中のまま止めておいても、3 つの仕事が全て `Succeeded` で終わる、(h) 全ての仕事の後に `group`・`u1`・`u2` の削除の lease が取れる（成功の経路で lease を返した）、(i) 取得元の包みの open の記録に、3 単位の content の file がそれぞれ 1 回ある。
  - 不合格の例: 記録が単位の組（祖先込み）で 1 つ、記録が 4 つ以上、取った bytes が 0、区間に入った回数が 1、先読みの後に session の単位が増えた、追加の待ちの回数が 1、load を止めたまま仕事が終わらない、削除の lease が拒まれる。
- **AC-P2（S2、I2）:** AC-P1 の後に、`SceneU1`・`TexU1`・`SceneU2`・`TexU2` を要求すると成功し、(a) その要求の組の記録の取った bytes が 0、`AlreadyInstalled` の数が組の単位の数に等しい、(b) 答え（単位の名前・root の entry の key と表現・値）が既存の `AddedUnits_AnswerLikeTheFullRegistration_InEitherOrder` と同じ期待の値、(c) 対照: 先読みを始めない同じ構成で `SceneU1` を要求した組の取った bytes は `group`・`u1` の content の bytes の和。
- **AC-P3（I2、D-1、D-3）:** 包みで 1 つ目の先読みの仕事（`group`）の open を止めた間に `SceneU1` を要求し、包みを放すと、(a) 次に始まる組・仕事はその要求の組（記録の番号が 2 で種別 `Request`、単位 `u1`。`group` は先読みが取り終えて未登録なので組に入る）、(b) 要求が成功する、(c) その後に残りの先読みの仕事が走り、要求が登録した単位（`group`・`u1`）の記録は先読みに無く、`u2` の先読みの仕事が `Succeeded`、(d) `Failed` の記録と Warning の log が 0、(e) 要求の完了は `u2` の先読みの仕事の終わりより前（`u2` の先読みの仕事の open を包みで止めたまま要求が成功する）。
  - 不合格の例: 要求の組の記録が残りの先読みの仕事の後、要求の後に先読みが止まる、登録済みの `u1` の先読みが `Failed`、要求の完了が全ての先読みの後。
- **AC-P4（I1、I2、D-3）:** 包みで `u2` の先読みの仕事の open を止めた間に `SceneU2` を要求すると、要求は包みを放すまで終わらず、放した後に `u2` の先読みの仕事が `Succeeded`（区間に入った回数 0）、次の要求の組が取った bytes 0 で `u2` を足し、要求が成功する。
- **AC-F1（I2、D-4）:** (i) 取得の失敗: 1 つ目の先読みの単位（`group`）の取得元の content を `Directory.Move` で外して先読みを始めると、(a) その仕事の記録が `Failed`、(b) 以後の先読みの仕事の記録が無い（記録はちょうど 1 つ）、(c) 供給は止まらない（`IsStopped` が false）、(d) content を戻した後に `SceneU1`・`SceneU2` を要求すると成功する、(e) Warning の log がちょうど 1 行で `kind=Prefetch state=Failed`。(ii) 検証の失敗: `AfterAcquiredForTest` で `group` の cache の file を壊すと (a)〜(c)(e) が同じで、(d) は壊した file を戻してから要求すると成功する。
  - 不合格の例: 供給が止まり以後の要求が停止の例外、要求の待ち手が先読みの失敗の例外を受ける、2 つ目の先読みの仕事が走る。
- **AC-F2（I3）:** 停止は Play の停止の経路と明示 close の経路の 2 つずつで試す。どの場合も、token で止めるべき open は包みで止めたまま放さずに供給を止め、worker の終わり（`WhenWorkerDoneAsync` が終わる）を観測した後に、test の後始末で包みを放す。
  - (i) 1 つ目の先読みの仕事（`group`）が取得の途中（open を包みで止めた）: その仕事の記録が `Stopped`、記録はちょうど 1 つ（以後の仕事が始まらない）。
  - (ii) 1 つ目の仕事が `Succeeded` で終わり、2 つ目の仕事の open を包みで止めた: 1 つ目の記録は `Succeeded` のまま、2 つ目の記録が `Stopped`、記録はちょうど 2 つ。
  - (iii) 最後の仕事（`u2`。前の 2 つは先に済ませる）が `Succeeded` で終わり、log の継続を保存する渡し口がその継続をまだ走らせていない: 停止の後も記録は `Succeeded` のまま（停止が確定した状態を書き換えない）、記録はちょうど 3 つ、停止の後に保存した継続を走らせても log が 0 行（既存の `StopAfterTheHandoffToTheMainThread_ReturnsTheLeaseAtOnce_AndTheOldContinuationDoesNothing` と同じ手法）。
  - どの場合も、停止の後に新しい記録が作られず、cache に半端な install（staging に残った content の公開）が無く、全ての単位の削除の lease が取れる。
  - 不合格の例: 先に包みを放してから worker を待つ（token で止めたことを試していない）、(ii)(iii) で `Succeeded` の記録が `Stopped` に書き換わる、停止の後に 3 つ目の記録ができる、保存した継続が log を書く。
- **AC-F3（I4）:** 既存の `ContentUnitDemandTests`・`ContentUnitStartupInstallTests`・`ContentUnitOverlayStartupTests` の全ての test が通る（先読みを始めない構成で今の振る舞い）。加えて、`Install` の後に `StartPrefetch` を呼ばずに worker の終わりを待つと記録が 0。
- **AC-F4（I2、D-9）:** `StartPrefetch` を (a) 供給の無い session（単位でない session）、(b) 供給を止めた後、(c) 2 回続けて呼ぶと、例外が無く、(a)(b) は記録 0・worker が走らず、(c) は先読みの仕事の記録が AC-P1 (a) と同じ 3 つ（2 回目は何もしない）。
- **AC-F5（I2、D-10）:** 予算つきの対照（外部計画レビューの P1-1）。fixture を `{boot, u2}`（祖先の `common` を含む）を cache に取る形で作り、取得元の `u2` の content を `Directory.Move` で外して `u2` の取得元を使えなくする。供給の予算は、今の cache の使用量に、`group` を入れるには足りない余りを足した値にする（test が fixture の cache の file の大きさから数える。祖先を含む）。(a) 対照（先読みなし）: `SceneU2` の要求が成功する（`u2` は `AlreadyInstalled`）。(b) 先読みあり: `StartPrefetch` の後、`group` の先読みの仕事が `Failed`（予算）、以後の先読みの仕事の記録が無い、`u2` の receipt と content が残り installed のまま、cache の削除の結果が 0 件（何も消していない）、その後の `SceneU2` の要求が成功する。(c) 先読みの仕事の取得を予算以外の理由で失敗させても（`group` の取得元を外す）、`u2` が残る。
  - 不合格の例: `u2` が cache から消える、`SceneU2` の要求が取得の失敗で終わる、先読みが他の単位を消して `group` を入れる。
- **AC-F6（I2、D-10。先読みが成功して空きを使った後の対照。外部計画レビュー 2 巡目の P1）:** fixture に、`boot` の直下の独立した単位 `u3` を足す形（既定の木は変えず、test が求めた時だけ足す）を使う。`{boot, u2}` を cache に取り（`u2` が前からあった単位 B）、取得元の `u2` の content を外す。予算は、先読みが無い時に `u3` を足しても収まり、先読みが `group` を入れた後では `u1` が収まらない値にする（test が cache の file の大きさから数える）。(a) 対照（先読みなし）: `SceneU3` の要求が成功し、`u2` は installed のまま、その後の `SceneU2` の要求が成功する。(b) 先読みあり: `group` の先読みの仕事が `Succeeded`、`u1` の先読みの仕事が `Failed`（予算、何も消さない）、その後の `SceneU3` の要求が成功し、その確保が消したのは `group` だけで、`u2` は installed のまま、その後の `SceneU2` の要求が成功する。AC-F5 はそのまま残す。
  - 不合格の例: `SceneU3` の要求の確保が `u2` を消す、`SceneU2` の要求が取得の失敗で終わる、`AlreadyInstalled` だった単位を先に回収する。
- **AC-F7（revision 2。I2、D-10 の revision 2 の論理の取得順。R2-1 の順序の対照）:** fixture に、test が求めた時だけ `pair`（`boot` の直下、root `PairData`）・`u4`（`pair` の子、root `SceneU4`）・`u5`（`u1` の子、root `SceneU5`）を `u3` と一緒に足した木を使う（既定の木と `u3` だけの木は変えない）。索引の順は DR-1 の規則で `common, boot, group, pair, u2, u3, u1, u4, u5`（test が数える）。この木の `u4` の payload は、AC-F8 の予算が組めるよう、`group`・`u1`・`u2` のどれよりも大きく、そのうち小さい 2 つの和より小さくする（A3 で採った A2-R2-2-02。test の木だけ）。
  - (i)〜(v) は、先読みなし（対照）と先読みありを、同じ構成・同じ要求の順で流す（session の entry の順は時計に依らないので、時計は注入しない）。要求の確保が消した単位は、installed の listing の前後で数える。期待は、両方の run で消した単位が同じで、場合ごとに下に書いた単位であること。
  - 予算は、各場合の空きの要る要求が、その時の候補のどれか 1 つを消せば収まり、何も消さなければ収まらない値にする（test が cache の file の大きさから数え、両側の前提を assert する）。
  - (i) R2-1 の順序（M-26・M-29）:
    - 構成: cache は `{boot}`。取得元の `u2`・`u1`・`u4` の content を外す。
    - 先読みありの前提: `group`・`pair` の仕事がこの順に `Succeeded`（新しく install）、`u2` の仕事が `Failed` で、以後の仕事が無い。
    - 要求の順: `SceneU4`（組 `{pair, u4}`）が `u4` で失敗 → `SceneU1`（組 `{group, u1}`）が `u1` で失敗 → `SceneU3` が成功（空きが要る）。
    - 期待: (a) `SceneU3` の確保が消したのは `pair` だけで、`group` は installed のまま。(b) その後に取得元の `group` の content を外して `GroupData` を要求すると成功し、その組の `group` は `AlreadyInstalled`。(c) 対照も (a)(b) と同じ。(d) 先読みありで、`group`・`pair` の receipt の `installedUtc` は、先読みの仕事の後に読んだ値から変わっていない（順は file に書かない）。
  - (ii) 組の中の順（M-27）:
    - 構成: cache は `{boot}`。取得元の `pair`・`u5` の content を外す。
    - 先読みありの前提: `group` の仕事が `Succeeded`、`pair` の仕事が `Failed` で、以後の仕事が無い。
    - 要求の順: `SceneU5`（組 `{group, u1, u5}`。`group` は先読みありで `AlreadyInstalled`、`u1` は新しく install、`u5` で失敗）→ `SceneU3` が成功（空きが要る）。
    - 期待: (a) 確保が消したのは `group` だけで、`u1` は installed のまま。(b) 対照も同じ。
  - (iii) 前からあった単位（M-28）:
    - 構成: cache は `{boot, pair}`（`pair` が前からあった単位。receipt の時刻は fixture を作った時の実際の時計）。取得元の `u2`・`u1`・`u4` の content を外す。
    - 先読みありの前提: `group` が新しく install で `Succeeded`、`pair` が `AlreadyInstalled` で `Succeeded`、`u2` が `Failed` で、以後の仕事が無い。
    - 要求の順: `SceneU1`（組 `{group, u1}`）が失敗 → `SceneU4`（組 `{pair, u4}`）が失敗 → `SceneU3` が成功（空きが要る）。
    - 期待: (a) 確保が消したのは `pair` だけ。(b) その後に取得元の `group` を外して `GroupData` を要求すると成功。(c) 対照も同じ。
  - (iv) 既存の entry の再利用で順を更新しない（M-32）:
    - 構成: cache は `{boot}`。取得元の `pair`・`u1`・`u4` の content を外す。
    - 先読みありの前提: `group` の仕事が `Succeeded`、`pair` の仕事が `Failed` で、以後の仕事が無い。
    - 要求の順: `SceneU1`（組 `{group, u1}`）が失敗 → 取得元の `pair` を戻し、`SceneU4`（組 `{pair, u4}`。`pair` は新しく install）が失敗 → もう一度 `SceneU1` が失敗（`group` は `AlreadyInstalled`）→ `SceneU3` が成功（空きが要る）。
    - 期待: (a) 確保が消したのは `group` だけで、`pair` は installed のまま。(b) その後に取得元の `pair` を外して `PairData` を要求すると成功。(c) 対照も同じ。
  - (v) 回収の後の取り直し（M-33）:
    - 構成: cache は `{boot}`。取得元の `pair`・`u1`・`u4` の content を外す。
    - 先読みありの前提: (iv) と同じ。
    - 要求の順: `SceneU1`（組 `{group, u1}`）が失敗 → `SceneU3` が成功（空きが要る。候補は `group` だけ）→ 取得元の `pair` を戻し、`SceneU4`（`pair` は新しく install）が失敗 → `SceneU1`（`group` は取得元から新しく install）が失敗 → `SceneU2` が成功（空きが要る）。
    - 期待: (a) `SceneU3` の確保が消したのは `group`、`SceneU2` の確保が消したのは `pair` だけで、`group` は installed のまま。(b) その後に取得元の `group` を外して `GroupData` を要求すると成功。(c) 対照も同じ。
  - 不合格の例: (i) で `group` が消え、`GroupData` の要求が取得の失敗で終わる（順を直さない）。(ii) で `u1` が消える（普通の新しい取得に論理の取得順を付けない）。(iii) で `group` が消える（前からあった単位にも順を付ける、または session の entry を前からある entry より前に置く）。(iv) で `pair` が消える（後の `AlreadyInstalled` で順を更新する）。(v) で `group` が消える（取り直しに前の順を残す）。(i)(d) で receipt が書き換わる。対照と先読みありで消した単位が違う。
- **AC-F8（revision 2。D-10。§7 の R2-2「取得に着いていない単位は先読みの記録から外さない」の仕組みの test）:** AC-F7 の木を使う。この AC は I2 の対照ではなく、D-10 の revision 2 の「取得に着いていない単位、取得に着いて失敗した単位は先読みの記録に残る」の仕組みの test で、対照の run を持たない（cache の file を壊すので、先読みが無い run とは比べられない。A3 で採った A2-R2-2-05）。
  - 構成: cache は `{boot, u2}`（`u2` が前からあった単位）。取得元の `u4`・`u5` の content を外す。
  - 前提: 先読みは `group`・`pair`・`u3`・`u1` が新しく install で `Succeeded`、`u2` が `AlreadyInstalled` で `Succeeded`、`u4` が `Failed` で、以後の仕事が無い。
  - 要求の順:
    1. `PairData`・`SceneU3` を要求して成功（どちらも `AlreadyInstalled`。登録して保護の列に入る）。
    2. `group` の cache の content の file を壊し、`SceneU1` を要求する。組 `{group, u1}` は `group` の到着点の検証の失敗で失敗し、`u1` の取得は始まらない（取得の結果の単位ごとの状態で assert する）。
    3. 取得元の `u4` の content を戻し、`SceneU4` を要求して成功（空きが要る）。予算は、候補（`group`・`u1`・`u2`）のどの 2 つを消しても収まり、どの 1 つでも収まらない値にする。test は cache の file の大きさから数え、両側の前提（先読みが全て入る、最も大きい 1 つを消しても収まらない、最も小さい 2 つを消せば収まる）を assert する。
  - 期待: (a) 3 の確保が消したのは `group`・`u1` で、`u2` は installed のまま。(b) その後に取得元の `u2` の content を外して `SceneU2` を要求すると成功する。
  - 不合格の例: `u2` が消える（組の単位を全て先読みの記録から外す、取得に着いていない `u1` だけを外す、取得に着いて失敗した `group` を外す）、`SceneU2` の要求が取得の失敗で終わる。
- **AC-O1（S4、D-5）:** (a) 時計を注入し、段ごとに進めた量（取得元の包みと保留点で段の中に止めて時計を進める）と記録の段の所要が一致し、届いた段の和が `totalMs` に等しい（要求の組と先読みの仕事の各 1 つ）、(b) 先読みの仕事に `queueMs`・`handoffMs`・`appendWaitMs`・`sectionMs` が無く、要求の組には全てが在る、(c) 終わりの log が main thread で 1 行（test の供給は `postToMain` を null にし既定の main thread の context を使う。`Application.logMessageReceived` で受けた時の thread が main thread）、D-5 の形で欄が記録と一致、`Failed` は Warning、(d) 区間の巻き戻しの失敗（既存の `RollbackFailure_StopsTheSession_…` の手順）で終わった要求の組の Warning の log が 1 行在る、(e) log の渡し口が投げても、組の待ち手と `Done` が終わる、(f) 取得で失敗した先読みの仕事の記録は `acquireMs` を持ち、`verifyMs` 以後を持たず、`acquireMs` が `totalMs` に等しい。
- **AC-O2（D-9）:** 構造レビュー。`StartPrefetch` の呼び手は `AbstractApplicationInitializer` の初回 Scene の switch の Editor の case の `LoadEditorFirstSceneAsync` の後の 1 か所だけ。供給の先読みの開始の口の呼び手は `StartPrefetch` だけ。Player の経路・単位でない分岐・起動の失敗の経路・`Install` の中からは呼ばれない。両方の呼び出しの検索の出力を証拠に入れる。
- **AC-E1（S3、S4、I1）:** §5 の実機の case E で、log の記録器の区間を index で区切って読む。(a) 記録器の `[AppInit] Editor content directory first scene: scene=Title` の行（`AbstractApplicationInitializer` :557）より後に、`kind=Prefetch state=Succeeded` の行が `InGameScene`・`Season_Spring` の順にちょうど 1 行ずつ、`kind=Prefetch` の他の行が無い、(b) 2 行の `deliveredBytes` が、E1 の証拠 `unit-InGameScene-transport.json`・`unit-Season_Spring-transport.json` の `files[].size` の和にそれぞれ等しい、(c) 開始の操作を送る前の記録器の区間に `kind=Request` の行が 0（区間は記録器の始め → 開始の操作を送る直前の index）、(d) 開始の操作の後に `InGameSession` と初期の Cell が Stable、(e) E4 の停止の直前に読んだ区間で、開始の操作の後の `kind=Request` の行が 1 行以上あり、全て `state=Succeeded`・`deliveredBytes=0` で、単位に `InGameScene`・`Season_Spring` を含み、`queueMs`・`acquireMs`・`verifyMs`・`handoffMs`・`appendWaitMs`・`sectionMs`・`totalMs` が `-` でない、(f) E2〜E4 の区間の記録器の Error・Exception・Assert が 0、(g) 季節の候補の identity が `<revision>.u.Season_Spring`（S4-4b-5 の AC と同じ読み方）、(h) E2 の前の cache の listing が空。
  - 読み方（照合の試行で閉じた。条件の意味は変えない）: (a) の「`kind=Prefetch` の他の行が無い」は記録器の全体（初回 Scene の行より前を含む）で数え、`Failed` の行も他の行に数える。先読みの行の単位は `units` がその名前ちょうど 1 つの行（先読みの仕事は 1 単位）。初回 Scene の行が無ければ (a) は成り立たない。初回 Scene の行が複数あれば最初の 1 行を境にする。(e) の「単位に `InGameScene`・`Season_Spring` を含み」は開始の操作の後の `kind=Request` の行の単位の和集合で読み（季節に入る要求は 2 つの組に分かれうる）、`deliveredBytes=0` と段の欄は開始の操作の後の全ての `kind=Request` の行に課す。区間の境の index はその index を含む。
  - 不合格の例: 先読みの行が無い・`Failed`・初回 Scene の行より前、`deliveredBytes` が transport.json の和と違う、開始の前に要求の組の行がある、季節に入る組の `deliveredBytes` が 0 でない、段の欄が `-`。
  - 判定しない観測（Phase D で測定の条件と一緒に報告する）: 初回 Scene の log から 2 つ目の先読みの log までの経過と、開始の操作から季節の Scene の Stable までの経過（記録器の時刻から）。この case は先読みが済むまで待ってから操作するので、先読みが済んだ後の要求から取得が消えることを示し、普段の Play で何秒縮むか・直後に操作した時に遅くならないかは示さない（D-3 の 1 単位の待ちは AC-P3・P4 が順で確かめる）。

### 2.6 スライス分割の判断（A1 の終わり）

- 契機: (1) 行の問いに独立した変更理由が 3 つ混在する（先読みの policy と入口、並列の取得、追加の待ちの短縮）。(2) 高リスクで独立して失敗しうる未知が複数ある（並列の取得は lease と installer の並行、短縮は native の load と登録の重なり）。
- 判断: 分割する。本スライスは先読み（根 1）と記録（根 2）だけにし、並列の取得と追加の待ちの短縮を後続の行へ送る（D-6・D-7）。program の行は、提供する機能（要求の前に取る）と保証を変えず、並列と短縮を後続の行に移す。program の §8 の行と移送の入力を同じ変更で直す（A3 の凍結の時に「推奨案でまとめて承認」）。
  - **S4-4b-10（新しい行）:** 単位の並列の取得（独立な単位の取得、上書きのある起動の残りの base の単位（program :436）、走っている先読みの仕事を要求で止める形）。開始の条件: S4-3b-2（HTTP の取得元）の後、または単位の数の多い宣言を製品の既定にする時。入力は本スライスの記録の列の待ちと取得の所要。
  - **S4-4b-11（新しい行）:** 追加の待ちの短縮（発行中の native の load と登録を重ねる）と、先読みでの登録。開始の条件: native の振る舞いを測るスパイクを先に置く。入力は本スライスの記録の追加の待ちと区間の所要。
- 先読みと記録は分けない: 記録が無いと先読みの効果（S2・S3 の「取得が消えた」）を観測できない。

### 2.7 判定定義と停止規則

判定 C の答えは軸ごとに 3 つ: **成り立つ**、**成り立たない**（NO-GO。戻り先は B）、**分からない**（証拠不足。NO-GO で、設計の答えにしない）。

| 軸 | 成り立つ | 成り立たない | 分からない（証拠不足） | 分からない時の出口 |
|---|---|---|---|---|
| P・F・O（offline） | AC の小項目ごとに §5 の表が test の完全名を結び、全 EditMode 回帰の XML でその test が `Passed`。§5 の patch の検査で、M を当てると名指しの test が `Failed`（`[Timeout]` による失敗を含む） | 名指しの test が `Failed`、または M の patch で名指しの test が `Passed` のまま | 表に無い小項目、XML に無い test、`Skipped`・`Inconclusive`・`Ignored` の test、M の検査を流していない | 判定 C が流す。test が無ければ B へ戻す。M の patch が compile しない時は、判定 C が M の意味を保って直して流し、直した差分を証拠に入れる |
| E（実機） | case E の record・Editor.log・記録器の出力が AC-E1 の全ての小項目を満たす | 小項目のどれかが観測で否定される。待ちの上限で timedOut を記録して先へ進んだ結果、小項目が満たされない時も含む | 基盤の失敗（Editor が起きない、probe が呼べない、driver の基盤の操作の失敗）で record が無い | 判定 C が case を流し直す。同じ head で 2 回基盤の失敗で完走せず、同じ環境で base `92964fd6` の `tools/s44b5-samplegame-units.ps1` の E2E4（対照）が完走したら「成り立たない」 |
| 構造（AC-O2、D-1〜D-10 の形（revision 2 の D-10 の論理の取得順を含む）、M-2・M-5・M-7・M-10・M-12 と revision 2 の M-29 を殺す assert の所在。revision 2 の照合の項目: 論理の取得順を store・static に持たず要求の組の取得の要求にだけ載せる（明示の `Evict`・起動の前の取得・先読みの仕事に効かない）、番号を取得の結果の単位ごとに取得の順で付ける（組に 1 つの番号を付けない）、時計を順に使わない） | 発見 C の構造レビューの記録が各項目を満たし、各 M について殺す assert の test の完全名と行が書かれている | 違反、または殺す assert が無い | 記録が無い | 判定 C が記録を求める |
| 機械検査 | `contract-audit`・`docs-audit` が通る | 違反 | 走っていない | 走らせる |

- **GO:** 全ての軸が「成り立つ」。**NO-GO:** どれかの軸が「成り立たない」か「分からない」。
- 否定の結果の行き先: driver の全ての待ちは timedOut を記録して次の段へ進む（既存の `Wait-Probe` の型）。先読みの行が無い・`Failed`、季節に入る組の `deliveredBytes` が 0 でない、は「成り立たない」で、「分からない」に逃がさない。
- XML が完成していれば、その後の Unity の終了の stall は答えを変えない（[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)）。
- **停止規則:** 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: §7 の DR-1（A3 の後、進行役。単位の順は S1・D-1 の索引の順で読む）、DR-2（B への差し戻し、M-24・M-25）、DR-3（revision 2 の後、進行役。AC-F7 (v) の手順と `u4` の大きさの読み方、M-33 の patch）

### 2.8 ここでは答えない問いと所有する後続

- 単位の並列の取得、上書きのある起動の残りの base の単位の待ち（program :436）、走っている先読みの仕事を要求で止める形: **S4-4b-10**（§2.6）。
- 追加の待ちの短縮、先読みでの登録: **S4-4b-11**（§2.6）。
- 先読みの対象を絞る形（host の指定、要求に近い順、予算の優先）: 所有の行なし。D-1 の見直しの条件が起きた時に行を作る（program §10 の U11 に足す）。
- 停止の後の取消が installer に届くまでの file lock の窓と、すぐ次の Play の取得の `Busy`（I3 の「変えないこと」）: **S4-4d**（Content の reset と登録の寿命の行）の入力に足す。
- HTTP の取得元での先読みと実測: **S4-3b-2**。
- Player での単位の起動と先読み: **S4-5**。
- 先読みで埋まる cache の保持と掃除、先読みが他の revision を追い出すこと: **S4-3c-2**。
- 要求の組の取得の途中の失敗と容量の確保の副作用（§2.4 の I2 の非-1〜非-4。組が保護する投機中の単位、削除の lease が取れない投機中の entry、失敗した組の cache の片付け）: **S4-3c-2**（revision 2、owner の決定 2026-12-08）。program §8 へ移送する文は §5.1 にある。

### 2.9 owner の裁定を待つ項目

revision 1: なし（D-1〜D-10、risk、分割と program の移し替えは担当が決めた。owner には凍結の時に全体の承認だけを求める）。

revision 2: A3 統合案（`7b331dc0`）が返した 2 つの問いに、owner が外部計画レビュー（revision 2 の 1 巡目）を受けて答えた。未決は無い。

- **Q1 取得元の成否の結び付け（A2-R2-1-01）→ owner の決定（2026-12-08）:** 外部計画レビューの限定した文で決める。
  - 先読みの cache hit で省いた取得元からの取得だけを、同じ要求の時点に正常に取れたと仮定する。予算・受け入れ・検証・登録の成功は仮定しない。
  - 回収された単位の取り直しの失敗と、先読みの副作用で既存の cache を失う事の保証（AC-F5・AC-F6・DR-2・R2-1）は残す。
  - 外からの cache の改変は比べ方の外。AC-F8 の仕組みの test は残す。
  - 案 J（要求の時点に取得元へ問い合わせる）は採らない。
  - 反映: §2.4 の I2 の「比べる 2 つの run」、D-10 の考慮点。
- **Q2 時計の同値・逆行（A2-R2-1-02）→ owner の決定（2026-12-08）:** 外部計画レビューの最小案（論理の取得順）を採る。
  - この session で要求が初めて取った単位（普通の `Acquired` と、先読みからの `AlreadyInstalled` の昇格の両方）は、壁時計でなく単位ごとの論理の取得順で並べる。
  - session の前からある entry は従来の `installedUtc` と固定の tie-break で並べ、通常はその後にこの session の論理の取得順を並べる。投機中の entry は今どおり最優先の回収。既存の entry の再利用では昇格も順の更新もしない。
  - 逆行・同値の時に今の policy と答えが違う事は、意図した変更として I4・D-10 に書く。非供給の経路・明示の `Evict`・別の session は変えない。
  - owner の指示: 凝った実装は要らず、最小の形にする。時計を installer へ運ぶ改修や、不要になった時計の test・M は機械的に残さず整理する。通常の取得と昇格を混ぜた同じ組・途中の失敗・取り直しの対照は残す。
  - 反映: D-10 の revision 2（方式 B''）、I4 の意図した変更、§2.10、§3、§4、AC-F7、§5 の M。
- **I2 の保証の範囲 → owner の決定（2026-12-08、統合案 `bb403439` への外部レビューワーの追加の意見を受けて）:**
  - (1) 論理の取得順の実装案（owner の文の「B'」。本文の方式 B''）は維持する。
  - (2) 取得の途中の失敗と容量の確保の副作用については、I2 の保証の範囲を明示し、後続の cache 管理の課題として扱う。
  - (3) これ以上、一般的な cache 管理の理想を今回のスライスに持ち込まない。
  - 意見の要旨: 反例が何度も出た原因は I2 の保証の強さにある。今の実装は要求の組の全ての単位を回収から保護するので、組の後半の先読み済みの単位を保護したまま前半の未取得の単位のために既存の cache を回収し、その取得が失敗する経路が残る。反例を 1 つずつ潰すと、取得の途中の保護規則や失敗時の cache の回収まで設計対象になる。
  - 反映: §2.4 の I2 の「成り立つ範囲の明示」（保-1〜保-6、非-1〜非-4）、D-10 の考慮点の「組の途中の失敗」の行、§2.8 の後続、§5.1。

### 2.10 本文へ転記した実装制約

- 依存は Game → Framework の一方向。asmdef の参照を足さない（本スライスの変更は `OneStarMaker.Runtime` の中と、その test、SampleGame の Editor の probe・driver に閉じる）。
- 新規・編集する `.cs` の先頭に `#nullable enable`。`record` を使わない。破棄されうる `UnityEngine.Object` に `?.`・`??`・`is null`・`ReferenceEquals` を使わない。
- `ZLogger*` を公開面に出さない（本スライスの log は既存の `Debug.Log` の形に揃える）。
- テストで `Task.Delay`・`Thread.Sleep` を使わない。止める・進めるは取得元の包みと保留点の signal、時計の注入で行う。
- 公開 API を足さない（`StartPrefetch`、先読みの開始の口、記録の欄、時計の引数、追加の待ちの回数の読み口は internal）。
- revision 2: 論理の取得順は供給の memory と取得の要求の internal の欄だけで運び、receipt・pin・cache の file に書かず、store・static に持たない（D-10 の revision 2）。取得の要求・install の要求の欄と、`ContentEvictionPolicy.Select` の順の付いた鍵の列の引数は internal で、既定は空（今の答え）。installer・時計は変えない。
- path は `tools/path-budget.json` の予算に従う。

## 3. 責務マップ

| file | 責務と変更 | 所有者・寿命 | 依存・公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|
| `OneStarMaker/Scripts/Runtime/BuildContent/ContentUnitSupply.cs` | 先読みの開始の口（1 回だけ効く）、worker の仕事の選び方（要求があれば要求の組、無ければ次の先読みの単位を `_sync` の中で選ぶ）、先読みの仕事の実行（取得 → 単位 1 つの検証 → lease の返却）、失敗で以後を始めない、停止で始めない。段の時刻の計測（注入した時計）、記録の欄、終わりの log（D-5 の時機と thread） | session（供給は session に 1 回付く。今と同じ） | 既存の取得・検証の口だけ。internal | `UnitDemandHarness` の offline test | 499 → 約 640。500 行を超える。分割の判断: 先読みの仕事は worker・停止・lease の状態（`_sync` の中の同じ状態）を共有し、先読みの lease は常に worker が持つので既存の (a) の規則だけで足りる。別の型に出すと lease の持ち主の規則が 2 か所に分かれる（I3 の経路が増える）ので分けない。記録の型と log の書式は別 file へ出す（状態を持たない） |
| `OneStarMaker/Scripts/Runtime/BuildContent/ContentUnitSupplyRecords.cs`（新規） | `ContentUnitSupplyBatchRecord`（欄を足す）・`ContentUnitSupplyBatchKind`・状態の enum・log の 1 行の書式 | 型だけ | internal | AC-O1 | 0 → 約 110 |
| `OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs` | 追加の待ちに入った回数の internal の読み口 | session | internal | AC-P1 (f) | 720 → 約 725（既存の超過。読み口 1 つで分割しない） |
| `OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentCacheStore.cs`・`ContentCacheStore.Units.cs` | `MakeRoom` に「追い出さない」と「先に回収する列」の引数（既定は今の振る舞い）。`EnsureCapacityUnsafe`・`WriteRevisionIndex`・`WriteUnitRecords` がそれを受けて渡す。`ContentEvictionPolicy` は変えない（先に回収する列は policy の候補の前に置く。revision 2 で順の時刻の省略可能な引数を足す。表の末尾の行） | cache の transaction | internal の引数だけ | AC-F5、既存の cache の test | 454 → 約 462、173 → 約 178 |
| `OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentAcquisitionTypes.cs`・`ContentTransportManifest.cs`（`ContentInstallRequest`）・`ContentAcquisition.cs`・`ContentInstaller.cs`・`ContentUnitAcquisition.cs` | 取得の要求と install の要求に internal の「追い出さない」の欄（既定は false）と「先に回収する列」（既定は空）を置き、取得 → install → 容量の確保へ運ぶ。`AcquireLeasedAsync` に internal の引数を足し、索引の写しと単位の記録の写しにも渡す | 取得 | public の面は変えない（internal の欄・引数だけ） | AC-F5、既存の取得の test | 189 → 約 193、ContentTransportManifest は数行、371 → 約 373、186 → 約 187、628 → 約 640（既存の超過。引数の運びだけで分割しない） |
| `OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs` | `StartPrefetch(ContentDirectorySession)`: 供給があれば先読みの開始の口を呼ぶ。投げない | 起動の配線 | internal | AC-F4、AC-O2 | 400 → 約 415 |
| `OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs` | 初回 Scene の switch の Editor の case の `LoadEditorFirstSceneAsync` の後に、単位の session の時だけ `StartPrefetch` を 1 回 | 起動 | 変えない | AC-O2（構造）、AC-E1 | 1538 → 約 1542（既存の超過。呼び出しだけで分割しない） |
| `OneStarMaker/Tests/Editor/Build/Units/ContentUnitPrefetchTests.cs`（新規） | AC-P1〜P4・F1・F2・F4・O1 | test | `UnitDemandHarness` | — | 0 → 約 550 |
| `OneStarMaker/Tests/Editor/Build/Units/UnitDemandHarness.cs` | bootstrap の組だけの fixture で組む形、取得元の包みを単位ごとに独立に止めて放せる形（今は 1 つずつ）、時計の注入、log の main thread の受信 | test | — | — | 234 → 約 300 |
| `OneStarMaker/Tests/Editor/Build/Units/UnitRegistrationFixture.cs` | `acquire` の引数で bootstrap の組だけを取れる（今のまま）。AC-F6 のために、test が求めた時だけ `boot` の直下に独立した単位 `u3` を足す形（既定の木は変えない）。単位の content の bytes の固定値を test が数える口が無ければ足す | test | — | — | 180 → 約 210 |
| `OneStarMaker/Scripts/Runtime/BuildContent/ContentUnitSupply.cs`（revision 2） | この session で要求が初めて取った単位の論理の取得順（鍵 `ContentSet`+改行+`Revision` → 通し番号）を `_sync` の中で持つ。要求の組の取得の後に、取得の結果の単位の並びの順で、`Acquired` の単位と、`AlreadyInstalled` でその時に先読みの記録にあった単位へ次の番号を付ける（後者は先読みの記録から外す）。既存の entry の再利用では付けず更新しない。取得の後に installed でない単位の番号を捨てる。要求の組の取得へ順の列を渡す | session | internal | AC-F7・F8 | 690 → 約 710（非分割の判断は上の行のまま。順は先読みの記録と同じ `_sync` の状態で、別の型へ出すと記録の出入りが 2 か所に分かれる） |
| `OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentEvictionPolicy.cs`（revision 2） | `Select` に省略可能な引数（順の付いた鍵の列）を足し、列に無い entry を今の規則（`InstalledUtc` → `ContentSet` → `Revision`）で並べた後に、列の entry を列の順で並べる。既定は空で今の答え。順の規則はここの 1 か所に残す。:11-12 の注記を直す | 型だけ | internal | AC-F7、既存の cache の test | 23 → 約 30 |
| `OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentCacheStore.cs`（revision 2） | `EnsureCapacityUnsafe`・`MakeRoom` が順の列を受けて policy へ渡す（先に回収する列・pin・保護の扱いは変えない） | cache の transaction | internal の引数だけ | AC-F7 | 471 → 約 475 |
| `ContentAcquisitionTypes.cs`・`ContentTransportManifest.cs`・`ContentAcquisition.cs`・`ContentInstaller.cs`（同じ directory、revision 2） | 取得の要求と install の要求に internal の順の列の欄（既定は空）を置き、確保へ運ぶ（「先に回収する列」と同じ経路）。installer の時計と `installedUtc` は変えない | 取得 | public の面は変えない | AC-F7 | 各数行 |
| `OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentUnitAcquisition.cs`（revision 2） | `AcquireLeasedAsync` に順の列の internal の引数を足し、単位ごとの取得の要求へ渡すだけ（単位ごとの取得の結果の型は変えない） | 取得 | public の面は変えない | AC-F7 | 635 → 約 638（既存の超過。引数の運びだけで分割しない） |
| `OneStarMaker/Tests/Editor/Build/Units/ContentUnitPrefetchReclaimOrderTests.cs`（新規、revision 2） | AC-F7・AC-F8。`ContentUnitPrefetchTests.cs` が 769 行あり、変更理由（回収の順）が別なので別 file にする | test | `UnitDemandHarness` | — | 0 → 約 400 |
| `OneStarMaker/Tests/Editor/Build/Units/UnitRegistrationFixture.cs`・`UnitDemandHarness.cs`（revision 2） | fixture: test が求めた時だけ `pair`・`u4`・`u5` を `u3` と一緒に足した木（既定の木と `u3` だけの木は変えない）。その木の `u4` の payload を AC-F8 の予算のために大きくする。harness: installed の listing の前後で消した単位を数える口（無ければ足す） | test | — | — | 197 → 約 215、359 → 約 375 |
| `SampleGame/DependOnAll/Editor/Verification/SampleGameUnitPlayProbe.cs` | 変えない見込み（記録器が log を読む。足りなければ読みの口を足すだけ、製品の動きは変えない） | — | — | — | 293 → 293〜310 |
| driver（`tools/s44b5-samplegame-units.ps1` を引数で広げるか、写した `tools/s44b6-samplegame-prefetch.ps1`） | case E（E1 は S4-4b-5 と同じ。E2E4: Title の後に先読みの log を待ち（timedOut を記録して進む）、installed は先読みの log の後に読み、開始の操作の直前の記録器の index を保存し、季節の Stable の後・E4 の停止の直前に記録器を読む）。S4-4b-5 の E2 の期待（Title の時点で installed は bootstrap だけ）は使わない。どちらの file にするかは B が決める（判定の答えを変えない実装の詳細。base の s44b5 の E2E4 を対照として流せる状態を保つ） | 検証 | 実機の検証の基盤 | AC-E1 | 334 → 約 390 |
| 文書（Phase D） | 13 章・04 章・実測の事実・program | — | — | docs-audit | — |

## 4. 実装計画

- 変更対象: §3 の表。
- 順序: (1) 記録の型を別 file へ出す（振る舞いは変えない。AC-F3 で確かめる）→ (2) 時計と段の時刻、記録の欄と log（D-5）→ (2b) 取得の「追い出さない」の欄と `MakeRoom` の引数（D-10。既定の振る舞いは変えない）→ (3) worker の仕事の選び方と先読みの仕事（D-1・D-3・D-4・D-10）→ (4) `StartPrefetch` と initializer の呼び出し（D-9）→ (5) offline の test と harness → (6) 実機の case E の driver。
- 順序（revision 2。B 3 巡目、implementation head `ff04ee25` から）: (7a) 順の列の欄の運び（取得の要求 → install の要求 → `MakeRoom`）と `ContentEvictionPolicy.Select` の引数（既定の答えは変えない。既存の Distribution の test で確かめる）→ (7b) 供給の論理の取得順の管理（D-10 の revision 2）→ (7c) fixture・harness と AC-F7・AC-F8 の test。case E の driver と probe は変えない。
- Phase B から Phase A へ差し戻す条件: 先読みを登録なしで実装できない（単位 1 つの検証が lease の中で成り立たない等）、先読みの仕事と要求の組が同じ単位の取得で競る時に installer の規則で片方が失敗する、先読みを始める点が初回 Scene の load の後に取れない、段の時刻を連続の差で取れない（和が `totalMs` に一致しない構造）。revision 2: 取得の結果から単位ごとの取得の順と状態を読めない、論理の取得順で AC-F7 の対照と先読みありの答えが一致しない構造が見つかった、順のために receipt・cache の file へ書く必要が出た。
- 対象外を維持する方法: 先読みの仕事は 1 本の worker の中で流す（並列にしない）。区間・追加の待ち・受け渡しの口を先読みの経路から呼ばない（I1 の構造レビュー）。走っている先読みの仕事を要求で止める口を作らない。

## 5. テストとレビュー計画

- 単体テスト: §3 の新しい test file。期待は fixture の固定値と本文の規則から書く。
- **AC の小項目 → test の完全名の表:** B が §6 に書く（各小項目に test の完全名（TestCase ごと）を 1 つ以上）。表・XML に無い・`Passed` でない小項目は「分からない」。
- **誤った実装の候補（M）と、それを殺す AC:**
  - M-1 先読みを `EnsureRegisteredAsync` で実装する（登録する）→ AC-P1 (c)(e)
  - M-2 先読みの仕事を祖先込みの組にする → AC-P1 (a)
  - M-3 先読みの仕事と要求を FIFO の同じ列に並べる → AC-P3 (a)
  - M-4 先読みの失敗で供給を止める → AC-F1 (c)(d)
  - M-5 先読みの失敗の後も以後の仕事を続ける → AC-F1 (b)
  - M-6 停止の後に次の先読みの仕事を始める → AC-F2 (ii)
  - M-7 先読みの仕事が追加の待ちに入る → AC-P1 (f)(g)
  - M-8 log を worker の thread で書く → AC-O1 (c)
  - M-9 要求が走っている先読みの仕事に合流して登録されずに終わる → AC-P4
  - M-10 取った bytes を組の全単位の bytes で数える（`AlreadyInstalled` を 0 にしない）、または固定 0 にする → AC-P1 (b)、AC-P2 (a)(c)、AC-E1 (b)
  - M-11 log の渡しを待ち手の前に置き、渡し口の例外で待ち手が終わらない → AC-O1 (e)
  - M-12 要求の組の保護の列に先読みした単位を足す → 構造レビュー（D-10 の文言との照合）
  - M-13 対象を `StartPrefetch` の時点で固定し、要求が登録した単位の先読みが `Failed` になる → AC-P3 (c)(d)
  - M-14 先読みの仕事の検証に `VerifyAppendInsideLease` を使う → AC-P1 (a)
  - M-15 停止の前に渡した log の継続が停止の後に書く → AC-F2 (iii)
  - M-16 `StartPrefetch` が止まった供給で投げる → AC-F4 (b)
  - M-17 段の所要を固定値にする・入れ替える → AC-O1 (a)
  - M-18 要求の後に残りの先読みを捨てる → AC-P3 (c)
  - M-19 先読みの成功の経路で lease を返さない → AC-P1 (h)
  - M-20 先読みの取得が「追い出さない」を運ばない（または `MakeRoom` が引数を無視する）→ AC-F5 (b)
  - M-21 停止が `Succeeded` の記録を `Stopped` に書き換える → AC-F2 (ii)(iii)
  - M-22 要求の組が「先に回収する列」を渡さない（または `MakeRoom` が今の規則の候補を先に消す）→ AC-F6 (b)
  - M-23 先に回収する列に `AlreadyInstalled` だった単位を入れる → AC-F6 の不合格の例（構造レビューで D-10 の文言と照合）
  - M-24・M-25 は §7 の DR-2 で足した（意味と殺す test は DR-2 と §6 の 2 巡目の表のまま）。
  - M-26（revision 2）要求が先読みの単位を `AlreadyInstalled` で使っても回収の順を直さない（`ff04ee25` の形。昇格した単位が先読みの時の `installedUtc` で並ぶ）→ AC-F7 (i)
  - M-27（revision 2）普通の新しい取得（`Acquired`）に論理の取得順を付けず、昇格だけに付ける → AC-F7 (ii)
  - M-28（revision 2）先読みの記録に無い単位の `AlreadyInstalled`（前からあった単位）にも論理の取得順を付ける、または session の entry を前からある entry より前に置く → AC-F7 (iii)
  - M-29（revision 2）順を receipt の `installedUtc` の書き換えで直す（file に書く）→ AC-F7 (i)(d)（構造レビューで D-10 の revision 2 と照合）
  - M-31（revision 2、§7 の R2-2）要求の組の取得の後に、取得に着いていない単位も先読みの記録から外す（組の単位を全て外す）→ AC-F8
  - M-32（revision 2）既に論理の取得順を持つ単位を、後の要求の `AlreadyInstalled` で付け直す（順を更新する）→ AC-F7 (iv)
  - M-33（revision 2）回収の後に `Acquired` で取り直した単位に、前の論理の取得順を残す → AC-F7 (v)
  - 殺せないと分かっている誤り（revision 2）: 組の単位に 1 つの番号を付ける誤り（同じ番号の間は名前の順になる）は、fixture の組では親の名前が子より ordinal で前（`group`<`u1`<`u5`、`pair`<`u4`）なので、取得の順と名前の順が同じになり test では殺せない。構造レビューが番号の付け方を D-10 の文言と照合する。順を store・static に持つ誤りも構造レビュー（§2.7 の構造の行）。
  - 殺せないと分かっている誤り: 先読みの順を単位の名前の順にする誤りは、fixture と SampleGame の索引の順が名前の順と同じなので test では殺せない。構造レビューが順の選び方の code を D-1 の文言と照合する。
  - 判定 C は M-1・M-3・M-4・M-6・M-7・M-8・M-9・M-13・M-15・M-18・M-20・M-22、DR-2 の M-24・M-25、revision 2 の M-26・M-27・M-28・M-31・M-32・M-33 の patch を当てて名指しの test が赤（`Failed`、`[Timeout]` を含む）になるかを、implementation head から作った捨てる worktree で流す。他の M は発見 C の構造レビューで、殺す assert が名指しの test にあるかを確かめる。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Build.Units` と `OneStarMaker.Tests.BuildContent.Distribution`（容量の確保と取得・install の限定回帰。D-10 で cache の確保を変えるため）（C が根拠付きで変更可）
  - revision 2 の起点 `-Filter`: 上の 2 つに `SampleGame.Tests.Editor.Build.ContentUnitAcquireStepTests`（`ContentUnitAcquisitionUnitResult` を組み立てる test で、revision 2 はその型に internal の欄を足す）と `SampleGame.Tests.Editor.Build.PlayEntryUnitTransactionTests`（`new ContentUnitSupply(` で供給を作り要求の組を流す test で、revision 2 は供給の constructor と要求の組の取得の要求を変える。A2-R2-2-06）を足す。どちらも検索で見つけた参照。`ContentEvictionPolicy`・`MakeRoom` の既定の経路の回帰は `OneStarMaker.Tests.BuildContent.Distribution` が持つ。明示の `Evict` を使う `OneStarMaker.Tests.Editor.Build.BuildContentDirectoryIntegrationTests` は既定の経路だけなので、判定 C の全回帰で見る。
- 判定必須テスト: 最終の全 EditMode 回帰 1 回、M の検査、case E 1 回。
  - revision 2 の head でも、全 EditMode 回帰と M の検査（上の列の全て）は取り直す。case E は取り直さない（DR-2 と同じ扱い）。理由: revision 2 は、要求の組の確保が追い出す時の候補の順だけを変え、追い出しが要らない確保の答えは変えない。case E は空の cache から 4 単位の全 bytes（10 MB 未満。§1 の現況の比と §6 の E1 の transport.json の和から）を、driver が置く配信の設定の予算 10 GiB（`tools/s44b6-samplegame-prefetch.ps1` :108）の下で取るので、追い出しに入らない。case E が観測する行と値は変わらない。 外部計画レビュー（revision 2 の 1 巡目）も、予算に余裕があり追い出しの順を観測する case ではないとして再利用を妥当とした。判定 C は、再利用する証拠の対象 head（`289d2c99`）と revision 2 の最終 head が違う事と、上の前提（空の cache、予算 10 GiB、追い出しなし）を判定の記録に書く。限定回帰（revision 2 の起点 filter）を先に流し、全回帰は最終 head で 1 回。
- 全 EditMode 回帰の適用除外: なし
- 統合・Unity テスト: 上記。
- 操作・実行時・目視条件の検証経路（AC-E1）:
  - 担当: 動作確認は B の後の実行担当（B 以外）、判定は判定 C の実行担当。
  - 環境・初期状態: S4-4b-5 の case と同じ（Windows の窓のある Editor 1 つと batch の Unity 1 つ、実機の検証の基盤の検証用 checkout、Domain Reload 無効、取得元は手元の directory、空の cache root、`UserSettings/Search.settings` の `indexOnEditorStartup = false`）。
  - 操作: E1 `spring-full` を出す（S4-4b-5 の E1 と同じ。`unit-<name>-transport.json` と cache の listing を保存）→ E2 記録器を始め、Play ボタン（`EnterPlaymode`）→ Title の Stable を待つ → 記録器に `kind=Prefetch` の行が 2 行か `state=Failed` の行が出るまで待つ（上限 180 秒、timedOut を記録して進む）→ `ReadInstalledUnits` → 記録器の index を保存 → E3 `SendTitleStart` → 季節の Scene の Stable を待つ → 記録器の区間を保存 → E4 Play を止める。初回 Scene の log・2 つ目の先読みの log・開始の操作・季節の Stable の記録器の時刻を record に残す（判定しない観測）。
  - 観測と合否: AC-E1 の小項目。構造・値の検査だけで、画像の判断は無い。
  - 保存する証拠: driver の record（各段の probe の JSON、記録器の全区間と区間の境の index、Editor.log の区間、E1 の transport.json と cache の listing）、対象の head。C / C' へは evidence bundle で渡す。
- 未知の操作経路の疎通: なし（S4-4b-5 の driver と probe で E1〜E4 が通っている。足すのは log の待ちと照合だけ）。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 判定 C の照合 script の方式: 判定 C の offline 実行（判定 C が record と記録器の出力から AC-E1 を照合する script を凍結版から書き、原記録へ当てる前に、下の合成の場合で一度通す）。合成の場合（A3 で凍結する条件と期待する答え。機械向けの file は判定 C がこの本文から作る）:
  - C-1 AC-E1 の全ての小項目を満たす記録 → 成り立つ
  - C-2 先読みの行が `Season_Spring` だけ（`InGameScene` が無い）→ 成り立たない
  - C-3 先読みの 2 行が初回 Scene の行より前 → 成り立たない
  - C-4 開始の操作の前の区間に `kind=Request` の行が 1 行 → 成り立たない
  - C-5 季節に入る要求の組の行の `deliveredBytes` が 1,076,212 → 成り立たない
  - C-6 先読みの待ちが timedOut で、先読みの行が 0 行、他は C-1 と同じ → 成り立たない
  - 照合の試行: 凍結の直前（外部計画レビューの反映の後）に、起草・統合をしていない新しい担当が、本書の固定 copy の §2.5 の AC-E1・§2.7 の E の行・この段落と C-1〜C-6 の条件だけから script を書いて当て、場合ごとの実出力と読み方を選んだ所を返す。主担当が上の期待と突き合わせて一致・不一致を A3 の採否に記録する（[phase-a.md](../../.agents/skills/osm-workflow/references/phase-a.md)）。試行の script と record は捨てる。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.5（Anthropic）。
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: Phase A〜C に関与していない担当。使える別系列（Codex）があれば充て、無ければ Anthropic の新しい session で `独立性制約あり`。Phase A の A2 は 3 件とも Anthropic の担当なので、C' に Codex を充てられれば系列の独立になる。
- 独立性の推奨（別系列）を満たせない場合の記録: その時に記録する。

### 5.1 A2 の独立レビューと A3 の採否

- **A2 の担当と入力版:** 3 件とも Claude Opus 5.5（Anthropic）の新しい subagent で、互いの指摘と A1 の会話を渡していない。同じモデルの別 session なので共通の盲点がありうる。入力版は固定 base `92964fd6` の clean な detached checkout と HANDOFF の固定 copy（sha256 `4dacc6a72eb542aa1895b51ae7d757a57f659096bcdb8bdb09d61ac805c16f3e`）。
  - A2-1 アーキテクチャゲートと不変条件の反証（15 件: blocker 候補 1、major 6、minor 8）。
  - A2-2 判定 C の答え分け（誤った実装が GO になる反例、否定の結果が「分からない」へ落ちる道）（21 件: blocker 候補 3、major 8、minor 10）。
  - A2-3 目的レビュー（§1 の目的と利用者の原文だけ、sha256 `51d0672aab9218d93776bf4ed51573ed3ebf5d174a2b8738f23621b74699e587`）と、記録の後に同じ担当が A0（§0 の実測の方法と §1 の対象外・現況）と code だけから出した代替構成。やり直し用の未関与の担当は残してある。
- **A3 統合担当:** A1 の主担当（Claude Opus 5.5）。
- **採否（採用）:**
  - fixture が全単位を cache に取るので何も取得しない実装が通る（A2-1 の 01、A2-2 の J-01）→ offline の共通の前提（bootstrap の組だけ）と前提の対照、AC-P1 (b)(i)、AC-P2 (c)。
  - 取った bytes を固定値にした実装が通る（J-02）・出どころが無い（J-18）→ §2.1 の定義、AC-P1 (b)、AC-E1 (b)(h)。
  - 実機の「分からない」に出口が無い（J-05）→ §2.7 の E の行と否定の結果の行き先。
  - 段の所要を固定値・入れ替えにした実装（J-03）→ 時計の注入、AC-O1 (a)。目的レビューの「列の待ちと全体を内訳に入れ、和が全体に一致」も同じ所で採用（`queueMs`・`handoffMs`・`totalMs`）。
  - AC-P1(e) が M-7 を殺さない（J-04）→ 追加の待ちの回数の読み口、AC-P1 (f)(g)。
  - Failed と「分からない」の重なり、hang（J-06）→ §2.7 の P・F・O の行、`[Timeout]`、compile しない M の扱い。
  - 「Title が Stable になった後」は観測できない（J-07）→ AC-E1 (a) を初回 Scene の log の index で読む。
  - 始める所の誤り（J-08）→ AC-O2 に先読みの開始の口の呼び手、AC-F3 の記録 0、AC-F4 (c)。
  - 要求の後に先読みを捨てる誤り、包みの制約（J-09、A2-1 の 12）→ AC-P3 (c)(e)、harness の拡張。
  - 成功の経路の lease の漏れ（J-10）→ AC-P1 (h)。
  - 記録を作る時点（J-12、A2-1 の 13）→ D-5。
  - 「全てが 1 行」と停止の矛盾、巻き戻しの失敗が log に残らない（J-13、A2-1 の 05）→ D-5 の書く時機（main thread で終わる組はその場で書く、`Stopped`・`Abandoned` は書かない）、S4、AC-O1 (d)。
  - 区間と出どころ（J-14）、検証の失敗の (d)（J-17）、余分の禁止（J-19）、要求の失敗と先読み（J-20）、構造の行の M の assert の所在（J-21）、`postToMain` の既定（J-22）→ AC-E1 (c)、AC-F1 (ii)、「ちょうど」の数、D-3、§2.7 の構造の行、AC-O1 (c)。
  - 照合 script の合成 fixture の規則と矛盾（J-16）→ §0 と §5 の合成の場合 C-1〜C-6 を本文で凍結し、凍結の前に照合の試行を行う。Phase A snapshot は、A3 の時点に機械向けの file が無いので不要のまま。
  - 対象を `StartPrefetch` の時点で固定すると途中で登録された単位の先読みが失敗する（A2-1 の 02）→ D-1（仕事を始める時に選ぶ）、AC-P3 (c)(d)、M-13。
  - 先読みの検証の口が決まっていない（A2-1 の 03）→ D-10、M-14。
  - 停止の後に log が書かれる競合（A2-1 の 04）→ D-5 の継続の確かめ直し、AC-F2 (iii)、M-15。
  - log の渡しと `Finish` の順（A2-1 の 06）→ D-5、I4、AC-O1 (e)、M-11。
  - `StartPrefetch` の例外が起動の失敗になる（A2-1 の 07）→ D-9（投げない）、AC-F4、M-16。
  - 呼び出しの位置の書き方（A2-1 の 08）→ D-9、AC-O2。
  - AC-F2 の読み違いと lock の窓（A2-1 の 09）→ AC-F2 の合格・不合格の例。lock の窓は I3 の「変えないこと」と S4-4d への移送。
  - 実機の読む時機（A2-1 の 10）→ §3 の driver の行、§5 の検証経路、AC-E1 (e)。
  - 予算の保護の列（A2-1 の 11、A2-3 の容量の異議）→ D-10、M-12。
  - installed の単位も検証し直す（A2-1 の 15）→ D-2 の結果の文。
  - 起動の段の待ち（program :436）は先読みで縮まない（A2-3 の異議）→ §1 の対象外に明記。
  - program の候補を採らない理由を書く（A2-3）→ D-2 の (4)。
- **採否（不採用・保留）:**
  - 名前の順の誤りを殺す fixture を足す（J-11）: 不採用。fixture の木を変えると既存の test の期待に届くので、殺せない誤りとして §5 に明記し構造レビューで照合する。
  - log の書き込みを注入する層（A2-1 の 14）: 不採用。書き手は 1 つで、test は main thread の受信で観測できる（D-5 の理由）。
  - 実機で `acquireMs > 0` を見る（J-03 の実機の案）: 不採用。実データの値の大きさを判定に使わない。段の値が在ること（`-` でないこと）と、offline の時計の注入で足りる。
  - 走っている先読みの仕事を要求で止める・合流した先読みの失敗で取り直す（A2-3 の案 1）: 不採用。止めない形でも要求の待ちは 1 単位の取得までで、止める規則は lease の状態を増やす（D-3）。S4-4b-10 の入力。
  - 要求ごとの log の行と先読みの状態の欄（`prefetch=done|joined|preempted|none`。A2-3）: 不採用。組の行の `alreadyInstalled` と `deliveredBytes` で先読みが済んでいたかが読め、合流は作らない（D-3）。
  - 比較の基準の run 用の内部の切り替え（A2-3）: 不採用。基準は S4-4b-5 の実測と offline の対照（AC-P2 (c)）で、値の大きさを判定しない。
  - 先読みでの登録（A2-3 の案 2）: 不採用（D-2）。S4-4b-11 の入力。
- **目的・利用者の文言:** A2・A3 で変えていない（目的レビューのやり直しは要らない）。目的レビューの回答（保証すべき事 9 項・作らない物）は、上の採用（列の待ち・全体・和、要求を先、失敗と停止）と D-1〜D-10 で満たした。作らない物の一覧は初稿と同じ向きだった。
- **影響する A2 観点の再レビューの要否:** 要らないと判断した。理由: 変更は A2 の指摘をそのまま入れた物で、新しい責務・依存・公開面を足していない（足したのは internal の時計の引数と追加の待ちの回数の読み口で、どちらも test の観測の口）。外部計画レビューが修正差分を読む。
- **外部計画レビュー 1 巡目（PR #250 のコメント、対象 `dd521a1b`）と採否:** 判定は「凍結は保留。P1 2 件を解消後、基本方針は維持」。D-2・D-3（要求を先にする単一の worker）・D-6・D-7・risk `high` は支持された。
  - P1-1（D-10 の追い出しが I2 を破る）: 採用。反例を code で確かめた（`ContentInstaller` :92-93 が content を写す前に `EnsureCapacityUnsafe` を呼び、`MakeRoom` :196-246 が保護の無い revision を消す。索引の写しと単位の記録の写しも `MakeRoom` を通る）。推奨どおり、先読みの取得は installed の content を消さず、予算に収まらなければ消さずに先読みを止める形にした（D-10）。同じ revision の全ての単位を保護する限定の解は、他の revision を要求なしに消す副作用が残るので採らなかった。I2 の失敗経路と成り立つ範囲、AC-F5（推奨された予算つきの対照）、M-20、§3 の cache と取得の file、起点 filter の cache の限定回帰を足した。全回帰は最終 head で 1 回のまま。
  - P1-2（AC-F2 (iii) が D-5・I4 と両立しない）: 採用。AC-F2 を (i)(ii)(iii) で分け、確定した `Succeeded` を停止が書き換えないこと、次の仕事の有無（記録の数）、包みを放さずに worker の終わりを観測してから後始末で放す順に揃えた。M-21 を足した。
  - P2-1（実機の結果の意味）: 採用。AC-E1 に判定しない観測（経過）と、この case が示す事・示さない事を書いた。性能の閾値と新しい実機の case は足さない。
  - P2-2（deliveredBytes の意味、失敗の時の段の計上）: 採用。§2.1 と D-5、AC-O1 (f)。
  - P2-3（program の行の `EnsureRegisteredAsync` の候補の文）: 採用。program の行を cache だけの先読みに合わせて直した。
  - 影響する A2 観点の再レビューの要否: 要らないと判断した。D-10 の変更は cache の確保に internal の引数を足す物で、依存・所有者・寿命・公開面を変えず、外部計画レビュー 2 巡目が修正差分を読む。
- **外部計画レビュー 2 巡目（PR #250 のコメント、対象 `77cc2fd2`）と採否:** 1 巡目の P1-1・P1-2 と P2 3 件は解消と判定された。修正差分から I2 の反例が 1 件。
  - P1（先読みが空きを使うと、後の要求の確保が前からあった単位を先に消す）: 採用。`ContentEvictionPolicy.Select`（install の時刻の古い順 → contentSet → revision）に先読みの物を先に捨てる規則が無いことを確かめた。推奨の 1 つ目（この Play で新しく入れた投機の単位を、既存の保護を守った上で既存の cache より先に回収する。`AlreadyInstalled` は投機に数えない）を採った（D-10）。2 つ目（I2 を限定し owner が受容する）は、保証を弱めるので採らない。AC-F6（推奨された対照）、M-22・M-23、fixture の `u3`、§3 の行を直した。AC-F5 は残した。
  - I2 の成り立つ範囲の文（他の session の同時の取得）: 採用。1 本の worker の中の保証と、同じ cache root への他の session の同時の操作（`Busy`）を保証しない境界を分けて書いた。
  - 影響する A2 観点の再レビューの要否: 要らないと判断した。変更は D-10 の確保に internal の列を 1 つ足す物で、依存・所有者・寿命・公開面を変えない。外部計画レビューの次の巡が修正差分を読む。
- **外部計画レビュー 3 巡目（対象 `ce4decbe`）:** 阻害なし。照合の試行 → owner の凍結 → Phase B を推奨。Phase B への注意 3 点（投機の根拠は単位の `Acquired`、確保の引数は実際の経路だけ、AC-F6 の予算の両側の前提）は D-10 の具体化として本文に書いた（条件の意味は変えない）。
- **照合の試行（2026-12-07、凍結の直前）:** 起草・統合をしていない新しい担当（Claude Opus 5.5 の subagent。同じ model なので `独立性制約あり`。C' 用の担当ではない）に、本書の固定 copy（sha256 `882bd1328ef89681b8cf799da8a06ba42a6376a58ab31e3650f5cc04a1f3edc2`）から D-5 の log の形・AC-E1・§2.7 の E の行・§5 の照合の方式と C-1〜C-6 だけを抜いた入力を渡した。渡した本文に期待する答えが含まれるので盲検ではない。担当は Python の script と合成の record を自分で作って当てた。結果: 一致 6・不一致 0・未実施 0（C-1 成り立つ、C-2〜C-6 成り立たない。主担当が上の期待と突き合わせた）。読み方を選んだ所は 15 件で、合成の場合の答えを変える物は無かった。実データで答えが分かれうる 4 件（(a) の範囲と単位の一致、初回 Scene の行が無い時、(e) の単位の和集合と全ての行への課し方）は、本文の AC-E1 の「読み方」で、試行の担当の読みのとおりに閉じた（期待の文言 C-1〜C-6 は変えていない。直した後の整合を主担当が確かめた）。件数は試行した版の結果で、凍結版の検証ではない。試行の script と record は捨てた（git にも snapshot にも入れない）。

- **Phase A revision 2 の A1（2026-12-08、改訂案。§0 の票、§7 の R2-1・R2-2 と owner の決定）:**
  - 担当: Claude Opus 5.5（Anthropic）の新しい session（revision 2 の A1 主担当）。main checkout の HEAD `485774ae`（引き継いだ commit）で読んだ。`ff04ee25..485774ae` の差分は本書だけなので、code は implementation head `ff04ee25` の物。Unity は実行していない。commit していない。
  - 確かめた code の事実（`ff04ee25`）:
    - 供給は要求の取得で `Acquired`・`AlreadyInstalled` だった単位を先読みの記録から外す（`ContentUnitSupply.cs` :423-424）。取得に着いていない単位は外さない。
    - `AlreadyInstalled` を返す経路は 3 つ: 到着点の早期 return（`ContentAcquisition.cs` :162-164）、installer の再利用（`ContentInstaller.cs` :63-72）、install の失敗の後の到着の読み直し（`ContentAcquisition.cs` :227-235）。どれも receipt を書かない。`installedUtc` を書くのは新しい install（`ContentInstaller.cs` :80）だけ。
    - 追い出しの順: 先に回収する列（install の時刻の順）→ `ContentEvictionPolicy.Select`（`InstalledUtc` → `ContentSet` → `Revision`）。`ContentCacheStore.MakeRoom` :230-236。
    - 単位ごとの取得は `ContentUnitAcquisition.AcquireUnitsAsync`（:364-397）が順に呼び、途中の失敗で残りを始めない。
    - installed の判定（`ReadUnitStates`、`ContentCacheStore.Units.cs` :57-69）は receipt だけを見る。content の破損は到着点の検証（`ObserveArrival` の `ValidateInstalled`）で見つかる（AC-F8 の構成が依る）。
  - 選んだ方式: B'（昇格した単位の回収の順の時刻を session の memory で補正）。比べた方式（A `installedUtc` の書き換え、E 論理の末尾、F 組の後にまとめて補正、G 保護、H 先に回収する列に残す）と、考慮点ごとの I2 は D-10 の revision 2 の段。A と B' は I2 の成否が同じで、A は取得の 3 つの経路に receipt の書き直しの transaction を足し、公開した revision の file を書き換え、session の外へ永続する。そのため B' を最小とした。
  - 改訂した所: §2.3 の D-10（revision 2 の段）、§2.4 の I2（revision 2 の崩しうる経路と、比べる 2 つの run）、§2.5 の AC-F7・AC-F8、§2.7 の構造の行と決定記録の行、§2.10、§3（revision 2 の行と、`ContentCacheStore` の行の `ContentEvictionPolicy` の注記）、§4（revision 2 の順序と差し戻しの条件）、§5（M-24・M-25 の参照、M-26〜M-31、判定 C の M の列、revision 2 の起点 filter、判定必須テストの注記）。
  - 変えていない凍結条件: D-1〜D-9、D-10 の revision 1 の文、I1・I3・I4、S1〜S4、AC-P1〜P4・AC-F1〜F6・AC-O1・O2・AC-E1、C-1〜C-6、§2.6・§2.8・§2.9。変えないと成り立たない所は見つからなかった。
  - I2 の「比べる 2 つの run」の文: I2 の保証の範囲は狭めていないと判断した。今の追い出しの順は時計の読みの関数なので、読みを揃えない比べ方では、先読みが無い run どうしでも答えが定まらない。そのため、比べ方を定めた文として書いた。owner の決定の「時計の同値・逆行」は、この比べ方の下で成り立つ（D-10 の考慮点）。A2-R2-1 は、この文が I2 を実質的に狭めていないかを反証の対象にすること。
  - 目的・利用者の文言: 変えていない（目的レビューのやり直しは要らない）。
  - A2 へ渡す時の注意（観点は §0 の票のまま）: 入力版は base `485774ae` の clean な detached checkout と、この改訂案の固定 copy（sha256 は渡す時に記録する）。A2-R2-1 には D-10 の revision 2 の段と I2 を、A2-R2-2 には AC-F7・AC-F8 と §5 の M-26〜M-31 を、計画の文と `ff04ee25` の code で反証させる。
  - 未解決の点（A2・A3 で閉じる）:
    - 補正の時刻を読む位置（単位の取得の戻りの直後）は、先読みが無い run の installer の読み（install の始め、:80）と同じ点ではない。比べる 2 つの run の定めで「対応する点」として揃えた。A2 が、この定めで答えが変わる順序を示せれば、読む位置か定めを直す。
    - 先読みの後・要求の前に、先読みの単位の cache の file が外から壊れる場合: 要求は到着点の失敗で終わり、先読みが無ければ取得元から取れた。外の操作による cache の変化は、I2 の範囲（この session の worker の要求）の外と読む。ただし本文にはまだ明記していない。明記すると範囲の文を足すことになるので、A3 で採否を決める。
    - AC-F7・AC-F8 の予算（1 つ・2 つの回収で収まる値）を、fixture の単位の大きさで両側の前提とも満たせるか。B が前提の assert で確かめる。満たせない時は、fixture の payload の大きさを test の木だけで変える（既定の木は変えない）。

- **Phase A revision 2 の A2（2026-12-08）:** 観点ごとに 1 つ、計 2 件。どちらも Claude Opus 5.5 の新しい session（A1 と同じ系列、`独立性制約あり`）で、互いの所見と A1 の会話は渡していない。枠は「計画の対象は実装済みと仮定せず、計画の文と今の code で反証する」。入力版は進行役が固定した（base `485774ae` の checkout と A1 の改訂案）。
  - A2-R2-1（I2 の反例と、既存の責務・常時契約への違反）: 4 件（blocker 1、major 1、minor 2）。常時契約の違反は無し。計画の code の行は全て合っていると確かめた。
  - A2-R2-2（受け入れ条件と M の判定 C の答え分け）: 6 件（blocker 1、major 2、minor 3）。
- **A3 統合担当:** revision 2 の A1 主担当（再開。Claude Opus 5.5）。
- **採否:**
  - A2-R2-1-01（blocker。先読みの後に取得元が落ちると B' でも I2 が破れる）: 事実は採用。反例の順序を code で確かめた（pin の取得は取得元を照会せず、到着点の `AlreadyInstalled` で返る `ContentAcquisition.cs` :111-116・:162-164）。直し方（結び付けの文）は、担当では決めず §2.9 の Q1 にした。理由は、I2 の比べ方の範囲を変える文だから。狭めずに済む案として J（要求の時点に取得元へ問い合わせる）を比べたが、先読みの目的を消し、取得の責務も変えるので採らなかった（D-10 の方式の比較）。D-10 の考慮点に「取得元の成否が先読みの後に変わる事」の行を足した。A1 の未解決 2（cache の file が外から壊れる）も、同じ Q1 に入れた。
  - A2-R2-1-02（major。補正の読みが installer より遅く同値が増え、定義がそれを隠す）:
    - (a) 読む位置を単位の取得の直前にする: 採用（D-10）。
    - (b) 残る同値を比べ方に含める・(c) 通し番号で分ける: 担当では決めず §2.9 の Q2 にした。(b) は担当の判断で実質的に狭める。(c) は狭めないが、凍結条件（D-10 revision 1 の「既定は今の振る舞い」、I4）に触る。担当の推奨は (c)。
    - 子の名前が親より前の組で同値を作る case: 注入した時計の下では、(b) なら対照も同じ同値になり答えが分かれないので、今は足さない。Q2 で (c) を選ぶ時に足す（§2.9 に書いた）。
    - 殺す M（読む位置を取得の後に置く）: 注入した時計の下では殺せないので、構造レビューで照合する（§5 の殺せない誤り）。
  - A2-R2-1-03（minor。古い補正が入れ替わった単位に残る）:
    - 鍵を `ContentSet` + 改行 + `Revision` に揃える: 採用（D-10）。
    - receipt の時刻を一緒に持ち、一致する時だけ使う: 不採用。古い補正が当たるには、自分の供給の外の操作（別の session・process の再 install）が要る。I2 の範囲（この session の worker）の外で、範囲の中では、installed でなくなった時の除去か `Acquired` の除去が必ず先に効く。そのために receipt の時刻を取得の結果へ運ぶ欄を足すのは、要る分を超える。
  - A2-R2-1-04（minor。policy の注記と 2 つの時計）: 採用（§3 の policy と供給の行、§2.7 の構造の行の照合の項目）。
  - A2-R2-2-01（blocker。AC-F7 が installer の実時計の刻みに依り、判定 C の答えが両方向に誤る）: 採用。
    - 壁の時計を 1 つにし、補正と installer の両方へ internal の欄で運ぶ（既定は `DateTime.UtcNow`。installer の読む位置と責務は変えない）。
    - test は読むたびに 1 秒進む値を注入し、先読みなし・ありの両方の run で同じ規則の時計を使う。
    - これで (iv) にも対照の run が付いた（D-10、§2.10、§3、AC-F7）。
    - 指示の「製品の責務を変えずに判定 C が答え分けられる形」に当たると判断した。変えるのは時計の出どころの注入だけで、`installedUtc` を書く者・時点・意味は変えない。
  - A2-R2-2-02（major。AC-F8 の予算が組めない）: 採用。AC-F7・F8 の木だけで `u4` の payload を大きくし、両側の前提の assert を本文に書いた。A1 の未解決 3 はこれで閉じた。
  - A2-R2-2-03（major。「1 回だけ決める」「捨てる」の M と AC が無い）: 採用（M-32・M-33、AC-F7 (v)・(vi)）。M-33 について、この session の操作だけでは 2 つの除去の片方だけを外しても答えが変わらない事を D-10 と M の文に書いた。
  - A2-R2-2-04（minor。M-30 が 3 つの誤りを 1 つにまとめている）: 採用。M-30a・M-30b1・M-30b2・M-30c に分け、b2 を殺す AC-F7 (iv)(γ)（2 つの昇格の間の逆行）を足した。
  - A2-R2-2-05（minor。AC-F8 が外から壊す構成で対照を持たない）: 採用（1 つ目の案）。AC-F8 を R2-2 の仕組みの test と明記した。「取得に着いて失敗した単位も外さない」を D-10 に書き、AC-F8 の不合格の例に足した。2 つ目の案（外から壊さない構成）は試したが採らなかった。この fixture の木では、`group` を回収させる要求と、`u1` を未着にした後に空きの要る要求の 2 つが要るが、索引の順と先読みの止まり方から、未取得の独立した単位を 2 つ残せないため。
  - A2-R2-2-06（minor。起点 filter の漏れ）: 採用（`PlayEntryUnitTransactionTests` を足した）。付記の「補正を store・static に持ち、明示の `Evict`・`Install` に効かせる誤り」は、§2.7 の構造の行の照合の項目に入れた。
- **I2 の比べ方の判断（owner の決定「I2 は狭めない」に照らして。外部計画レビューに見せる問い）:**
  - A1 の「比べる 2 つの run」（時計の読みを揃える）: 狭めないと判断した。今の追い出しの順は時計の読みの関数なので、読みを揃えなければ、先読みの無い run どうしでも答えが定まらない。
  - ただし A2-R2-1-02 の指摘のとおり、実際の時計では、先読みありの run だけに生じる同値をこの定義が吸収する。その部分は実質的に狭めると判断を改め、§2.9 の Q2 にした。読む位置を直前にしたので非対称は縮むが、無くならない。
  - A2-R2-1-01 の結び付けの文（§2.9 の Q1 (1)）: 文言の上で狭めると判断した。今の I2 の文（先読みが無い時に成功する要求は先読みがあっても成功する）は、取得元の成否が時刻で変わる run を除いていないため。ただし revision 1 の凍結の設計も、その run では I2 を満たしていなかった。狭めずに済む案（J）は先読みの目的を消す。そのため推奨は (1) で、決定は owner に返す。
  - 本文の I2 の「比べる 2 つの run」は A1 の文のまま（読む位置だけ直した）で、Q1・Q2 の未決を名指しした。凍結の前に owner の答えで閉じる。
- **影響する A2 観点の再レビューの要否:** 要らないと判断した。
  - 変更は A2 の指摘をそのまま入れた物か、owner へ返した物で、新しい責務・依存・公開面は足していない。足したのは internal の時計の欄と、test の木の payload。
  - Q2 で (c) を選ぶなら、policy の順の鍵が変わるので、その差分は外部計画レビューが読む。
- **目的・利用者の文言:** 変えていない。
- **凍結した他の条件:** 変えていない（D-1〜D-9、D-10 の revision 1 の文、I1・I3・I4、S1〜S4、AC-P・AC-F1〜F6・AC-O・AC-E1、C-1〜C-6）。Q2 (c) は I4 と D-10 revision 1 に触るので、owner に返した。
- **残る未解決:**
  - §2.9 の Q1・Q2（owner の答えを待つ）。
  - Unity の Mono の `DateTime.UtcNow` の刻みは測っていない。Q2 の判断の材料で、測るなら判定 C の前に B が 1 行の観測で取れる。凍結の条件にはしない。
  - AC-F7 の各場合の予算（1 つの回収で収まる、何も消さなければ収まらない）は、B が前提の assert で確かめる。(vi) は空きの要る要求が 2 つあり、どちらも 1 つの回収で収まる必要がある。

- **外部計画レビュー revision 2 の 1 巡目（PR #250 のコメント、対象 `7b331dc0`）と owner の決定（2026-12-08）:**
  - 判定: B' の session の中の補正を支持。Q1 は (1) の趣旨、Q2 は (c) の趣旨を推奨し、Q1 の例外の範囲と Q2 の保証の書き方・順の鍵を確定してから凍結するよう求めた。
  - owner はこれを受けて Q1・Q2 を決めた（§2.9）。統合の担当は revision 2 の A1・A3 の主担当（再開。Claude Opus 5.5）。
  - **採否:**
    - 1（B' は妥当。`AlreadyInstalled` の 3 経路を個別に変えず、単位ごとの取得の結果から扱う）: 採用。
      - 「session の中で、要求による初めての取得を回収の順に映す」骨組みは残した。
      - 順の表し方は 3 の owner の決定で論理の取得順（B''）に替えた。
      - AC-F7・F8 の組み立て（組の途中の失敗、未着、既存の cache、取り直し、2 度目の `AlreadyInstalled`、receipt を書かない）は残した。
    - 2（Q1: J を採らない。比べ方の条件を、先読みの cache hit で省いた取得元からの取得に限る。予算・admission・検証・登録は仮定しない。回収された単位の取り直しの失敗と既存の cache を失わない保証は残す。外からの改変は比べ方の外で、AC-F8 は残す）: 採用（owner の決定）。
      - §2.4 の I2 の「比べる 2 つの run」を、A3 統合案の広い文（「取得は成功したとみなす」）でなく、この限定した文にした。
      - D-10 の考慮点の取得元の行と外からの改変の行を直した。
      - J は方式の比較に不採用として残した。
    - 3（Q2: (c) の通し番号は同値しか解かず、壁時計の逆行が取得の間に入る位置で順が逆になる。最小案として論理の取得順を比べる）: 採用（owner の決定は最小案）。
      - D-10 の revision 2 を B''（この session で要求が初めて取った単位を単位ごとの論理の取得順で並べる）に書き替えた。B' は方式の比較に不採用の理由（逆行と、時計を installer へ運ぶ改修）とともに残した。
      - 今の policy と答えが違う事は、意図した変更として D-10 と I4 に書いた。
      - (c) をそのまま選ぶ場合の条件として外部レビューが挙げた事は、B'' でも全て満たす。通し番号を普通の新しい取得にも単位ごとに持たせ、既存の cache hit では更新せず、取り直しで付け直し、installed でなくなった単位からは外す。
    - 4（AC-F7・F8 と M を採る順の鍵に合わせて整理し、無意味になる時計の test を残さない。混ぜた組・途中の失敗・取り直しの対照は残す。case E の証拠の再利用は妥当で、前提と head の違いを記録する。全回帰は最終 head で 1 回、限定回帰を先に）: 採用（owner の指示「最小の形」）。
      - 外した物:
        - 時計の注入（A3 で採った A2-R2-2-01 の、壁の時計を installer まで運ぶ改修と test の時計）。
        - AC-F7 (iv)（同値・逆行）。
        - M-30a・M-30b1・M-30b2・M-30c。
        - `ContentUnitAcquisition` の単位ごとの時刻の欄。
        - 外した理由: session の entry の順が時計を読まないので、時計で答えが分かれる実装の差が無い。逆行・同値の時の今の policy との違いは意図した変更で、(i)（昇格どうし）と (iii)（前からある entry と session の entry の並び）が順の契約を確かめる。
      - 残した物:
        - (ii)（普通の取得と昇格を混ぜた同じ組）、(i)・(ii)・(iii)（途中の失敗）、(v)（取り直し）、(iv)（再利用で順を更新しない）。
        - 番号は (iv)・(v) と付け直した。
      - M は意味を論理の取得順に合わせて書き直した。
        - M-27: 普通の新しい取得に順を付けない。
        - M-32: 再利用で順を更新する。
        - M-33: 取り直しに前の順を残す。
        - 判定 C の列は M-26・M-27・M-28・M-31・M-32・M-33。
      - 組に 1 つの番号を付ける誤りは、この fixture の名前の順では殺せないので、構造レビューで照合する。
      - case E の前提と head の違いを §5 の判定必須の注記に足した。
    - 5（永続の cache policy・LRU・取得の並列・Play をまたぐ保持へ広げない）: 採用。本文は広げていない。
  - **A2 の指摘を B'' で見直した結果:**
    - A2-R2-1-01: Q1 の決定の比べ方の下で成り立つ。
    - A2-R2-1-02: session の entry の順が時計を読まないので、問題が無くなった。
    - A2-R2-1-03: 鍵の形の採用はそのまま。他の session による再 install で古い番号が残るのは範囲の外のまま。
    - A2-R2-1-04: policy の注記を直す事はそのまま。2 つの時計の取り違えは、補正に時計を使わないので無くなった。
    - A2-R2-2-01: AC が時計の刻みに依らなくなった。前からある entry と session の entry の並びは時刻でなく番号の有無で決まる。
    - A2-R2-2-02・03・05・06: そのまま。03 の M-32・M-33 は意味を書き直した。
    - A2-R2-2-04: M-30 系は外した。
    - AC-F7 の各場合の期待は、論理の取得順で先読みあり・なしの両方を数え直し、どれも同じ単位になる事を確かめた。
  - **影響する A2 観点の再レビューの要否:** 要らないと判断した。
    - B'' は外部計画レビューが出し、owner が選んだ形で、A3 統合案より部品が少ない。時計の欄・installer の改修・単位ごとの時刻を外し、足したのは policy の順の列の省略可能な引数だけ。新しい責務・依存・公開面は無い。
    - A2-R2-1 の観点の反例（01・02・03）と、A2-R2-2 の観点の答え分けの指摘（01〜06）は、上のとおり担当が B'' で見直した。
    - I4 の意図した変更は owner の決定。
    - 凍結の前の外部計画レビューの次の巡が修正差分を読む。
  - **凍結した他の条件:** 変えていない（D-1〜D-9、D-10 の revision 1 の文、I1・I3、I4 の既存の文、S1〜S4、AC-P・AC-F1〜F6・AC-O・AC-E1、C-1〜C-6）。I4 には owner の決定による意図した変更を足した。
  - **凍結の前に残る問い:** なし（§2.9 の Q1・Q2 は owner が答えた）。
  - **後続・B で確かめる事:** AC-F7 の各場合と AC-F8 の予算の両側の前提は、B が assert で確かめる。(v) は空きの要る要求が 2 つあり、どちらも 1 つの回収で収まる必要がある。

- **I2 の保証の範囲の明示（2026-12-08、統合案 `bb403439` への外部レビューワーの追加の意見と owner の決定。§2.9）:**
  - 担当: revision 2 の A1・A3 の主担当（再開。Claude Opus 5.5）。
  - 意見の例は code で確かめた。要求の組の保護の列は「登録した単位 ∪ 組の単位」（`ContentUnitSupply.cs` :404）で、先に回収する列は組の単位を除く（:410）。そのため、組の後半にある投機中の単位は、組の前半の単位の確保で回収されない。削除の lease が取れない候補は飛ばされる（`ContentCacheStore.cs` :240-245）。
  - 反映（意図した変更。owner の決定による）:
    - §2.4 の I2 に「成り立つ範囲の明示」を足し、保証する事（保-1〜保-6）と保証しない事（非-1〜非-4）に分けた。
    - D-10 の考慮点の「組の途中の失敗」の行を、順の性質だけ成り立つ形に直した。
    - §2.8 に後続（S4-3c-2）を足した。
  - 境界の文: 保-4・保-5（回収の順と投機中の印）は、非の順序の中でも成り立つ性質として保証に残す。結果の一致（保-6）は、それまでの確保が全て「投機中の entry を全て回収できる」時に限る。
  - 削った AC・M・test: なし。今の AC-F5〜F8・DR-2 の対照の test と、それらに結んだ M（M-20・M-22・M-23・M-24・M-26〜M-29・M-31〜M-33）は、どれも保-3〜保-5 を確かめる。空きの要る要求の組に投機中の単位が無く、lease を持つ者が居ない順序なので、非-1〜非-4 に当たる物を確かめる AC・M・test は元から無い（数え直した）。判定 C 1 巡目の残存リスク「回収の列の削除が lease で拒まれた時の量は test していない」は、非-2 として保証の外になった。
  - program §8 へ移送する文（Phase D、または program を次に直す変更で、S4-3c-2 の行の移送の入力に足す）:
    > **S4-4b-6 から移送した入力（2026-12-08、owner の決定。S4-4b-6 の凍結条件の合否を変えない）:** **S4-3c-2（開始の条件は S4-3c-2 の行のまま）:** 単位の供給の要求の組の、取得の途中の失敗と容量の確保の副作用。(1) 組が投機中の（先読みが入れて要求が取っていない）単位を含むと、その単位は組の保護の列に入って回収できず、組の前の単位の確保が、先読みが無ければ要らなかった既存の entry を回収しうる（その後の取得の失敗で回収が無駄になる）。(2) 投機中の entry の削除の lease が取れない時、確保が代わりに既存の entry を回収しうる。(3) その後の cache の中身と要求の成否が、先読みが無い時と違いうる。(4) 組が途中で失敗した時の cache の片付け（入れた単位と、確保で消した entry の扱い）は決めていない。S4-4b-6 の I2 は、確保の時に投機中の entry を全て回収できる場合だけを保証する（S4-4b-6 の HANDOFF §2.4 の I2 の「成り立つ範囲の明示」）。入力は、その範囲の文と、供給の組・先読みの仕事の記録の log（取った bytes、段の所要）。
  - **影響する A2 観点の再レビューの要否:** 要らないと判断した。
    - 変更は保証の範囲を明示する文だけで、設計・責務・依存・公開面・AC の手順と期待を変えていない。AC・M・test は削っても足してもいない。
    - A2-R2-1 の観点（I2 の反例）に対しては、範囲を狭める向きの変更で、新しい反例の入口を作らない。保証する側の文（保-1〜保-6）は、既存の AC・test の確かめる物と 1 対 1 に結んだ。
    - A2-R2-2 の観点（答え分け）に対しては、判定 C の列と AC の答えが変わらない。非の順序で test が赤になっても違反にしない読み方を本文に書いたが、今の AC はどれも非の順序ではない。
    - 範囲の明示は owner の決定で、凍結の前の外部計画レビューの次の巡が読む。
  - **凍結した他の条件:** 変えていない。I2 の主張の文（「先読みが無い時に成功する要求は…」）は残し、成り立つ範囲を owner の決定で明示した。
  - **凍結の前に残る問い:** なし。

## 6. Phase B 実装結果

- 担当: Claude Opus 5.5（Anthropic）、新しい session。implementation base `92964fd6`、引き継いだ commit `f14d8e0d`（A3 凍結版 revision 1）。implementation head はこの票を含む commit（§0）。
- 開始の照合: 渡された SHA と HEAD が一致、作業 tree は clean、branch `claude/content-unit-prefetch`、PR #250 の状態ブロックの `引き継ぐ commit` が `f14d8e0d`、§0 の A3 凍結記録・revision 1・票の次担当 B を確かめた。他の `Unity.exe` は無かった（CIM）。

### 実装（§4 の順）

- (1) 記録の型を `ContentUnitSupplyRecords.cs`（新規、135 行）へ出した: 状態の enum、種別 `ContentUnitSupplyBatchKind { Request, Prefetch }`、段 `ContentUnitSupplyStage`、記録に種別・`DeliveredBytes`・`AlreadyInstalled`・段の所要（`QueueMs`〜`SectionMs`、`TotalMs`）と D-5 の log の 1 行の書式（`FormatLog`）。段は「今の段を閉じて次の段を始める」連続の差で持つので、届いた段の和は `TotalMs` に等しい。
- (2) `ContentUnitSupply`（499 → 683 行。§3 の非分割の判断のまま）: constructor に internal の時計の引数（既定は `Stopwatch`）。要求に受けた時刻を持たせ、組を始める時に列の待ちを起点から測る。段の時刻は `_sync` の中で入れる（取得の後 → 検証、検証の後 → 受け渡し、main thread の継続が `BeginAppendWait` を呼ぶ前 → 追加の待ち、区間を持った時 → 区間）。`Finish` は状態 → 待ち手 → `Done` → log の順で、`Succeeded`・`Failed` だけを書く。区間の結果で終わる組は main thread でその場で書き、他は `postToMain` で渡し、継続は走る時に `_sync` の中で停止を確かめ直す。渡す口・log の受け手の例外は飲み込む。
- (2b) 取得の「追い出さない」と「先に回収する列」: `ContentAcquisitionRequest`・`ContentInstallRequest` に internal の `Evict`（既定 true）と `ReclaimFirstRevisions`（既定 空）、`ContentAcquisition` が install の要求へ写し、`ContentInstaller` が `EnsureCapacityUnsafe` へ、`MakeRoom` が受ける。`MakeRoom` は `evict=false` なら候補を空にし（staging と tombstone の掃除は今どおり）、`reclaimFirst` の key（pin・対象・保護を除く）を install の時刻の順で今の規則の候補より先に置く。`AcquireLeasedAsync` に internal の引数 2 つ。public の面は変えていない。`WriteRevisionIndex`・`WriteUnitRecords` は、供給の経路（`AcquireLeasedAsync`）が呼ばないので変えていない（D-10 の具体化 (2)。§3 の表はこの 2 つを並べるが、具体化の文に従った）。
- (3) worker の仕事の選び方: `NextBatch(...) ?? NextPrefetch()`（要求が先、`NextBatch` は変えていない）。`NextPrefetch` は `_sync` の中で、`index.Units` の順で未登録・未試行の最初の単位を 1 つ選び、記録を作る。先読みの仕事（`RunPrefetchAsync`）は `AcquireLeasedAsync(evict: false)` → 取得の状態が `Acquired` の単位を「先読みが新しく入れた単位」に記録（`AlreadyInstalled` は入れない。検証の失敗でも入れる）→ `InstalledRevisionVerifier.VerifyInsideLease`（単位 1 つ）→ lease を返す。失敗・停止で `_prefetchHalted`。要求の組は、先読みが新しく入れた未登録の単位（組の単位を除く）を `reclaimFirst` に渡し、取得の後の cache の状態で回収された単位を記録から外す。要求は先読みの仕事に合流しない（`EnsureRegisteredAsync` の合流の条件に `Kind == Request` を足した。T1 の 1 回目で、合流して登録なしに終わる誤り（M-9 と同じ形）を AC-P4 の test が見つけた）。
- `ContentDirectorySession`: `BeginAppendWait` が待ちに入った回数 `AppendWaitEntries`（internal）。
- (4) `ContentUnitStartup.StartPrefetch(ContentDirectorySession?)`（投げない。供給の口の例外は Warning 1 行）。`AbstractApplicationInitializer` の初回 Scene の switch の Editor の case で、`LoadEditorFirstSceneAsync` の後に、`_contentDirectorySession?.VerifiedUnits != null` の時だけ呼ぶ。
- (5) offline の test: `ContentUnitPrefetchTests.cs`（新規、24 case、全て `[Timeout(60000)]`）。harness に、単位ごとに独立に止めて放せる取得元の gate（`GatedOrigin.Gate`）、時計の注入（`ManualClock`）、boot 以外の native の登録の hook（`HookedNative`）、どの thread で書かれた log も受けて main thread かを残す `SupplyLogCapture`（`Application.logMessageReceivedThreaded`。main thread だけで呼ばれる `logMessageReceived` より強く、worker で書く誤りを thread で見る）を足した。fixture に `u3`（`withU3` の時だけ）と `PayloadBytes`。既定の木は変えていない。
- (6) 実機の driver: `tools/s44b6-samplegame-prefetch.ps1`（新規。s44b5 の driver を写し、scenario 名を `s44b6` にした。s44b5 は base の対照として変えずに残した）。E2 で Title の Stable の後に、記録器に `kind=Prefetch` の行が 2 行か `state=Failed` の行が出るまで待つ（180 秒、timedOut を記録して進む。証拠 `e2-prefetch-log-recorder.json`）、その後に `ReadInstalledUnits`、E3 の開始の操作の直前の記録器の件数と probe の時刻（`e3.recorderStart`・`recorderTimeBeforeSend`）、E4 の停止の直前の記録器の全区間（`e4-before-stop-log-recorder.json`）、初回 Scene の行と先読みの行の index・時刻（`e2.timing`）を残す。probe（`SampleGameUnitPlayProbe`）は変えていない（記録器が main thread の log を種類・時刻つきで持つので足りた）。driver は PowerShell の parser で構文だけを確かめ、Unity では走らせていない（動作確認の担当が走らせる）。

### 新しい事実と分類

1. **offline の fixture の索引の順は名前の順でも file の並びでもない（B 適応）。** `ContentRevisionIndex.Units` は「単位の木の親 → 子、同じ深さは名前の ordinal 順」（`ContentRevisionIndex.cs` :162、:326）なので、fixture の索引の順は `common, boot, group, u2, u1`（`u3` を足すと `group, u2, u3, u1`）。本文は「fixture と SampleGame の索引の順が名前の順と同じ」（§5 の殺せない誤り）と見て、括弧書きで単位を名指ししていた。D-1 は「`index.Units` の順。今の `NextBatch` が組の単位を並べる順と同じ」で、理由 (3)（祖先が先に流れる）もこの順に依る。B は D-1 のとおりに実装し（設計・契約・責務を変えないので B 適応）、test は D-1 の順で次のように読んだ。判定 C と証拠の監査はこの読みを確かめること（合否が変わりうる読みなので、owner か Phase A が違う読みを選ぶならその指示に従う）。
   - AC-P1 (a)「索引の順」: test は `revision.json` の単位と親から、上の規則で順を自分で数える（製品の型で算出しない）。期待は `group, u2, u1`。fixture では名前の順（`group, u1, u2`）と違うので、§5 の「名前の順で選ぶ誤りは test で殺せない」は offline では殺せるようになった（`:41`、`:52`）。
   - AC-F2 (ii)「2 つ目の仕事」は `u2`、(iii)「最後の仕事（u2。…）」は最後の仕事 `u1`（括弧の名前ではなく「最後の仕事」で読んだ）。
   - AC-F6 (b)「u1 の先読みの仕事が Failed」: 索引の順では `group` の次は前からあった `u2`（`AlreadyInstalled` で `Succeeded`、0 bytes）で、次に bytes を足すのは `u3`（`u1` と同じ大きさ）。test は「`group` が `Succeeded`、`u2` が `AlreadyInstalled` で `Succeeded`、`u3` が予算で `Failed`、以後を始めない」を確かめ、予算の前提は `u1`・`u3` の両方で assert した。その後の `SceneU3` の要求の確保が `group` だけを消し、`u2` が残り、`SceneU2` が成功することは本文のとおり。この順では `u2` が `AlreadyInstalled` で先読みされるので、M-23（`AlreadyInstalled` の単位を先に回収する列に入れる）も同じ test の `:461` が殺す（install の時刻が古い `u2` が先に消える）。
   - AC-E1 の SampleGame の順（`InGameScene` → `Season_Spring`）は動作確認の実データで確かめる（この B では読んでいない）。
2. **AC-P3 の「SceneU1 を要求」は供給の `EnsureRegisteredAsync("u1")` で出した（B 適応）。** loader の準備の口は待ちの列に入る時点を test から観測できないので、列に入るのが呼び出しの中で同期な供給の口を使った（同じ単位の要求で、条件の意味は変わらない）。AC-P2・AC-F1・AC-F5・AC-F6 の要求は loader で出した。
3. **AC-F3 の「Install の後に StartPrefetch を呼ばずに」は製品の `ContentUnitStartup.Install` で組んだ。**
4. 新しい不確実性で後続へ送る物: なし。

### T0・T1

- `pwsh tools/contract-audit.ps1`: errors 0、warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1`: 違反なし（警告 2 件は他の HANDOFF の既存の物）。
- T1（`pwsh tools/run-tests.ps1 -Filter 'OneStarMaker\.Tests\.Editor\.Build\.Units\.|OneStarMaker\.Tests\.BuildContent\.Distribution\.|OneStarMaker\.Tests\.Editor\.Build\.ContentDirectorySessionTests\.|SampleGame\.Tests\.Editor\.Build\.ContentUnitAcquireStepTests\.|SampleGame\.Tests\.Editor\.Build\.ContentInstallTestOperationTests\.'`）。§5 の起点 filter に、変えた型を参照する既存の test（session・単位の取得・install）を検索で足した。
  - 1 回目: test の file の `using` の欠けで compile error（Unity は test を走らせずに終わった）。
  - 2 回目: 704 件中 47 件 Failed。根は 2 つ: 製品の合流の誤り（上の (3)）と、test が索引の順を `group, u1, u2` と書いていたこと（上の 1）。1 件が `[Timeout]` で止まり、後始末が走らずに登録が残って、後の test が「A content directory is already registered」で連鎖して落ちた。
  - 3 回目（修正の後、最終の tree）: step `status=passed`・`exitCode=0`、XML root `Passed`、total 704・passed 704・failed 0・inconclusive 0・skipped 0、所要 1265 秒。Unity は自分で終わった（終了の stall なし）。
- 未実行（判定 C の範囲）: 全 EditMode 回帰、§5 の M の patch の検査、実機の case E。動作確認も未実施（次の担当）。

### AC の小項目 → test → 名指しの M を殺す assert

test の完全名の接頭辞 `N` = `OneStarMaker.Tests.Editor.Build.Units.ContentUnitPrefetchTests.`。行は `unity/Assets/OneStarMaker/Tests/Editor/Build/Units/ContentUnitPrefetchTests.cs` の行。

| AC の小項目 | test の完全名（TestCase ごと） | 名指しの M と殺す assert の行 |
|---|---|---|
| AC-P1 (a)〜(i) | `N.Prefetch_AcquiresEachUnregisteredUnitInIndexOrder_WithoutRegisteringOrWaitingForLoads` | M-1 :59・:61・:63、M-2 :52、M-7 :64・:54（と `[Timeout]`）、M-10 :57、M-14 :54、M-19 :65。名前の順で選ぶ誤り :41・:52 |
| AC-P2 (a)(b) | `N.AfterPrefetch_RequestsDeliverNoBytes_AndAnswerLikeTheFullRegistration` | M-10 :98・:99 |
| AC-P2 (c) | `N.WithoutPrefetch_TheSameRequestDeliversTheBytesOfTheMissingUnits` | M-10 :121 |
| AC-P3 (a)〜(e) | `N.ARequestDuringTheFirstPrefetch_RunsNext_AndTheRemainingPrefetchSkipsTheRegisteredUnits` | M-3 :147・:148、M-13 :161・:162、M-18 :161（と `[Timeout]`） |
| AC-P4 | `N.ARequestForTheRunningPrefetchUnit_WaitsForIt_AndAddsItInTheNextBatchWithoutBytes` | M-9 :182 |
| AC-F1 (i) | `N.PrefetchFailure_StopsFurtherPrefetch_ButNotTheSupplyOrTheRequests("acquire")` | M-4 :229・:247、M-5 :228 |
| AC-F1 (ii) | `N.PrefetchFailure_StopsFurtherPrefetch_ButNotTheSupplyOrTheRequests("verify")` | M-4 :229・:247、M-5 :228 |
| AC-F2 (i) | `N.Stop_CancelsTheRunningPrefetch_StartsNoMore_AndWritesNoLateLog(1,False)`、`(1,True)` | :286、:289〜:290（半端な install なし）、:292 |
| AC-F2 (ii) | `N.Stop_CancelsTheRunningPrefetch_StartsNoMore_AndWritesNoLateLog(2,False)`、`(2,True)` | M-6 :286、M-21 :286 |
| AC-F2 (iii) | `N.Stop_CancelsTheRunningPrefetch_StartsNoMore_AndWritesNoLateLog(3,False)`、`(3,True)` | M-21 :286、M-15 :297 |
| AC-F3 | 既存の `OneStarMaker.Tests.Editor.Build.Units.ContentUnitDemandTests.*`・`ContentUnitStartupInstallTests.*`・`ContentUnitOverlayStartupTests.*`（T1 で全て Passed）、`N.Install_WithoutStartPrefetch_RecordsNothing` | — |
| AC-F4 (a)(b)(c) | `N.StartPrefetch_DoesNothingWithoutASupply_AfterTheStop_OrTheSecondTime` | M-16 :355・:356 |
| AC-F5 (a) | `N.PrefetchUnderABudget_RemovesNoInstalledContent("control")` | — |
| AC-F5 (b) | `N.PrefetchUnderABudget_RemovesNoInstalledContent("budget")` | M-20 :409・:410・:417 |
| AC-F5 (c) | `N.PrefetchUnderABudget_RemovesNoInstalledContent("origin")` | :409・:410 |
| AC-F6 (a) | `N.RequestCapacity_ReclaimsTheUnitsThePrefetchInstalled_BeforeOlderCache(False)` | — |
| AC-F6 (b) | `N.RequestCapacity_ReclaimsTheUnitsThePrefetchInstalled_BeforeOlderCache(True)` | M-22 :461、M-23 :453・:461 |
| AC-O1 (a)(b) | `N.StageDurations_FollowTheClock_AndAddUpToTheTotal` | M-17 :514・:519・:520 |
| AC-O1 (c)(f) | `N.EndLogs_AreWrittenOnTheMainThread_InTheRecordedForm` | M-8 :547 |
| AC-O1 (d) | `N.RollbackFailure_StillWritesTheFailedRequestLine` | :576・:577 |
| AC-O1 (e) | `N.ALogDispatchThatThrows_StillEndsTheWaitersAndTheWorker` | M-11 :590（と `[Timeout]`） |
| AC-O2 | 構造レビュー（下の検索の出力） | — |
| AC-E1 | 実機の case E（driver `tools/s44b6-samplegame-prefetch.ps1`） | — |

- M-12（要求の組の保護の列に先読みした単位を足す）は構造レビュー: `ContentUnitSupply.RunBatchAsync` の `protectedRevisions` は今のまま（登録した単位 ∪ 組の単位）で、先読みした単位は `reclaimFirst` にだけ入る。
- AC-O2 の検索（`grep -rn "StartPrefetch(" --include=*.cs unity/Assets | grep -v "/Tests/"`、この head）:

```text
unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs:513:                                ContentUnitStartup.StartPrefetch(_contentDirectorySession);
unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs:397:        internal static void StartPrefetch(ContentDirectorySession? session)
unity/Assets/OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs:399:            try { session?.Supply?.StartPrefetch(); }
unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentUnitSupply.cs:171:        internal bool StartPrefetch()
```

### 動作確認

- 担当: Claude Opus 5.5（Anthropic）、B 以外の新しい session（実行担当）。合否は書かない。開始の照合: 渡された SHA `289d2c99` と HEAD が一致、作業 tree は clean、branch `claude/content-unit-prefetch`。他の `Unity.exe` は無かった（CIM）。
- 対象 head: `289d2c994dbf93386aa6bc2492e724fa343a29fd`（implementation head）。コマンド: `pwsh -NoProfile -File tools/s44b6-samplegame-prefetch.ps1 -RunId r20261207-oc1 -Head 289d2c994dbf93386aa6bc2492e724fa343a29fd`（`Start-Process` で切り離し）。checkout X は基盤の既定（`osm-v\s44b6-X`、新規に作成）。driver の終了 0、3 case とも `base=ok`・`gitStatusSame=true`、Cleanup が管理する 3 file を戻した。
- 証拠の場所（実行担当の手元。上げていない）: main checkout の `TestResults/scenario/s44b6/r20261207-oc1/`（`driver.jsonl`、`base/`、`evidence/E1/1/`・`evidence/E2E4/1/`、`notes/e1-batch-exit-stall-stop.md`）。外部 root `D:\ovr\s44b6\r20261207-oc1\`（origin・cache）。
- **E1:** revision `20261207T135850218Z-c2d3aaa36a8d4ac7b7060f2281197eaa`（`indexSha256=caff19d9…`、`state=Released`、`exitCode 0`。単位は `common`・`OutGameScene`・`InGameScene`・`Season_Spring`）。batch の Unity は revision を書いた後（log の最後の書き込み 14:03Z）に終了の stall に入った（thread 1、CPU 時間が増え続けた）。Harness README の停止規則のとおり、command line が checkout X を指す・作成が run の開始より後・PID が `batch-start` の pid であることを確かめ、14:20Z に CIM の `Terminate` で止めた。基盤の record は `process-exit` を `exitCode 0`・`forced=false` と書くが、強制終了である（note に止めた時刻・PID・確かめた値）。既知の受容（§0）。
- **E2E4 の生の観測**（記録器の index は E4 の停止の直前の全区間 `e4-before-stop-log-recorder.json`、count 24）:
  - E2 の前の cache の listing: `files: []`。
  - index 18 `[AppInit] Editor content directory first scene: scene=Title identity=… stable=True`（14:21:47.041Z）。
  - index 19 `kind=Prefetch units=InGameScene state=Succeeded deliveredBytes=1245188 alreadyInstalled=0 queueMs=- acquireMs=398 verifyMs=119 handoffMs=- appendWaitMs=- sectionMs=- totalMs=517 registerCalls=0`（14:21:47.571Z）。
  - index 21 `kind=Prefetch units=Season_Spring state=Succeeded deliveredBytes=5393110 alreadyInstalled=0 … acquireMs=1779 verifyMs=619 … totalMs=2398 registerCalls=0`（14:21:49.963Z）。記録器の全体で `kind=Prefetch` の行はこの 2 行だけ。
  - E1 の `unit-InGameScene-transport.json` の `files[].size` の和 1,245,188（15 file）、`unit-Season_Spring-transport.json` は 5,393,110（171 file）。
  - 先読みの待ち: `timedOut=false`（14:22:08.598Z に観測）。`ReadInstalledUnits`: 4 単位とも installed（`presence=Whole`）。
  - 開始の操作の直前の記録器の件数 22（index 0〜21）。この区間の `kind=Request` の行は 0。開始の操作は 14:22:14.475Z に送った。
  - 開始の操作の後: index 22 `kind=Request units=InGameScene state=Succeeded deliveredBytes=0 alreadyInstalled=1 queueMs=2 acquireMs=359 verifyMs=126 handoffMs=10 appendWaitMs=0 sectionMs=10 totalMs=507 registerCalls=1`、index 23 `kind=Request units=Season_Spring state=Succeeded deliveredBytes=0 alreadyInstalled=1 queueMs=0 acquireMs=1334 verifyMs=656 handoffMs=2 appendWaitMs=0 sectionMs=7 totalMs=1999 registerCalls=1`。
  - `InGameSession` が Stable（probe 14:22:18.145Z）、`Spring_Cell_0_4` が Stable で record あり、revision `…c2d3aaa36a8d4ac7b7060f2281197eaa.u.Season_Spring`（probe 14:22:18.965Z）。`Spring_Lighting`・`PlayerScene` も record あり。
  - 記録器の errors・exceptions・asserts: E4 の停止の直前の全区間で 0/0/0、停止の後の全体（count 25、index 24 は `Application quitting.`）でも 0/0/0。Warning は index 20 の DebugSocket の接続の失敗（DebugStudio を起動していない）の 1 行。
  - E4: `ExitPlaymode` の後に Play が止まり、窓のある Editor は自然終了（`signaled=true`・`exitCode 0`・`forced=false`）。
- **判定しない観測:** 初回 Scene の log → 2 つ目の先読みの log は 2.92 秒（記録器の時刻）。開始の操作 → `Spring_Cell_0_4` の Stable は probe の観測で 4.49 秒以内（probe の読みの時刻なので上限。季節に入る 2 つ目の要求の組の log は開始の操作の 3.09 秒後）。
- 検証経路（§5）の期待との差: なし。B へ戻していない。未実施: なし。

### 2 巡目（限定修正。§7 の DR-2）

- 担当: Claude Opus 5.5（Anthropic）、新しい session。引き継いだ commit `28e7633f`（差し戻しの記録 commit）。開始の照合: 渡された SHA と HEAD が一致、作業 tree は clean、branch `claude/content-unit-prefetch`、implementation head 欄 `289d2c99` は HEAD の祖先で、そこから HEAD までの差分は本書だけ、PR #250 の状態ブロックの `引き継ぐ commit` が同じ SHA、§0 の A3 凍結記録・revision 1・票の次担当 B を確かめた。他の `Unity.exe` は無かった（CIM）。
- 変更（範囲は §0 の「2 巡目の範囲」だけ。凍結条件・設計・責務は変えていない）:
  - (1) P1: `ContentUnitSupply.RunBatchAsync`（:416-428）で、要求の組の取得が返った直後に、単位ごとの取得の状態が `Acquired`・`AlreadyInstalled` だった単位を先読みの記録（`_speculative`）から外す（:423-424。コメントは :419-422）。組の成功・失敗・停止を問わない（取得の失敗・停止でも、結果は始めた単位の状態を持つ。`ContentUnitAcquisition` の `AcquireUnitsAsync`）。取得に着いていない単位（失敗・取消の単位と、始めなかった残りの単位）は外さない。外す時機は「組の終わり」でなく取得の直後にした: worker は 1 本で、組が終わるまで次の組・先読みの仕事は始まらず、`_speculative` を読む・足すのはその両方だけなので、組の終わりに外すのと同じ。取得の後の検証・区間の失敗で終わる組も、取得の時点で全ての単位が `Acquired`・`AlreadyInstalled` なので外れる。取得・登録・lease の口は変えていない。
  - (2) test: `ContentUnitPrefetchTests.AUnitAFailedRequestAcquired_IsNotReclaimedAsPrefetched`（TestCase `False`・`True`）。DR-2 の順序（`group` の先読み → `u1` の要求（組 `group`・`u1`）が `u1` の取得元の失敗で失敗 → 独立の `u3` の要求で空きが要る → 取得元の無い `group` の要求）を、先読みなし・ありの同じ構成で流す。fixture は AC-F6 と同じ `{boot, u2}` を取った `u3` つきの木で、予算は test が cache の file の大きさから「`group` を入れた後に `u3` が 1 byte 収まらない」値にし、両側の前提（`group` は回収なしに入る、`group` の後の `u3` には回収が要る、`u2` の回収で `u3` が収まる）を assert してから本題を確かめる。先読みありでは、先読みの記録（`group` が `Succeeded`、`u2` が `AlreadyInstalled` で `Succeeded`、`u3` が予算で `Failed`）を確かめる。どちらの TestCase も、`u1` の要求の組が `Failed` で `group` が installed・未登録のまま、`u3` の要求の後に `group` が残り前からあった `u2` が回収され、取得元を外した `group` の要求が `AlreadyInstalled` で成功する。
  - (3) F-3: `ContentUnitSupplyBatchRecord.FormatLog`（`ContentUnitSupplyRecords.cs` :130）が `failure=` の文の CR・LF を 2 文字の `\r`・`\n` で書く。他の文字は変えない。記録の `Failure` は元の文のまま。test の `ExpectedLine`（:742-743）も同じ規則で組む。test `AFailureTextWithLineBreaks_IsLoggedOnOneLine`（先読みの仕事の検証の前に改行を含む例外を投げ、`Failed` の log が改行を含まず `failure=first\nsecond\r\nthird`（字面）で終わり、記録の文は元のまま）。
  - (4) N-3: `ContentUnitSupply` の class の remarks の先読みの段落に、停止が先読みの仕事の取得の後・検証の前に入った時の振る舞いを 1 行足した（あわせて (1) の規則を 1 文）。
  - (5) EA-5: §6 の 1 巡目の表の M-4・M-13 の行に注記を足した（下の表の注記。1 巡目の表の行番号は 2 巡目の変更で動いていない。新しい test は既存の test の後、組み立ての前に置いた）。
- 1 巡目の表の注記（EA-5）:
  - M-4（AC-F1 (i)(ii)）: 誤りの実装では供給が止まり、渡した log の継続が停止を見て書かないので、`:223` の `await logs.WaitForAsync(1)` が終わらず `[Timeout]` で落ちる。表の `:229`・`:247` の assert には届かない。
  - M-13（AC-P3）: 誤りの実装では、要求が登録した `u1` の先読みが `Failed` でなく `AlreadyInstalled` の余分な `Succeeded` の記録になり、`:157-161` の (c) の記録の列の assert が殺す。表の `:162` の (d) には届かない。
- AC・M との対応（2 巡目で足した物。test の完全名の接頭辞 `N` は 1 巡目と同じ）:

| 対象 | test の完全名（TestCase ごと） | 名指しの M と殺す assert の行 |
|---|---|---|
| I2（DR-2 の対照。AC-F6 と同じ型の先読みなしの対照） | `N.AUnitAFailedRequestAcquired_IsNotReclaimedAsPrefetched(False)` | —（対照。先読みなしで同じ順序の答えを固定する） |
| I2（DR-2 の P1） | `N.AUnitAFailedRequestAcquired_IsNotReclaimedAsPrefetched(True)` | M-24 :648（`u3` の要求の確保が `group` を先に回収し、`group` が installed でない）、続く :649・:655 |
| D-5 の log の 1 行（F-3） | `N.AFailureTextWithLineBreaks_IsLoggedOnOneLine` | M-25 :682 |

- T0: `pwsh tools/contract-audit.ps1` errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` errors 0（warnings 3 件は検査 3 の「§7・§8 が両方埋まっている」の通知で、本書は 1 巡目の記録による。他の 2 件は他の HANDOFF の既存の物）。
- T1（§0 の「2 巡目の範囲」の T1。`pwsh tools/run-tests.ps1 -Filter 'OneStarMaker\.Tests\.Editor\.Build\.Units\.(ContentUnitPrefetchTests|ContentUnitDemandTests|ContentUnitStartupInstallTests|ContentUnitOverlayStartupTests)\.'`、main checkout の作業 tree（この commit の内容と同じ）、1 回）: step `status=passed`・`exitCode=0`、XML root `Passed`、total 84・passed 84・failed 0・inconclusive 0・skipped 0（`ContentUnitPrefetchTests` 27（1 巡目の 24 と新しい 3）、`ContentUnitDemandTests` 33、`ContentUnitStartupInstallTests` 12、`ContentUnitOverlayStartupTests` 12）、所要 283 秒。Unity は自分で終わった（終了の stall なし）。compile error なし。
- 未実行（判定 C 2 巡目の範囲）: 全 EditMode 回帰、M-24・M-25 の patch の run。動作確認・case E は取り直さない（§0 の「2 巡目の範囲」。この B は異議なし: 変更は要求の組の取得の後の先読みの記録の扱いと `Failed` の log の文字だけで、case E が観測する成功の経路（先読みの成功、`deliveredBytes=0` の要求の組の成功、log の欄）の値と行を変えない）。
- 新しい事実: なし。後続へ送る物: なし。

### 3 巡目（Phase A revision 2。D-10 の論理の取得順）

- 担当: Claude Opus 5.5（Anthropic）、新しい session。引き継いだ commit `71e48ee4`（revision 2 の凍結の記録）。開始の照合: 渡された SHA と HEAD が一致、作業 tree は clean、branch `claude/content-unit-prefetch`、implementation head 欄 `ff04ee25` は HEAD の祖先で、そこから HEAD までの差分は本書だけ、PR #250 の状態ブロックの `引き継ぐ commit` が同じ SHA で implementation base / head が §0 と一致、§0 の A3 凍結記録（revision 2）・票の次担当 B を確かめた。他の `Unity.exe` は無かった（CIM）。
- 変更（§4 の revision 2 の順。2 巡目の P1 の修正・F-3・N-3・EA-5 は残した）:
  - (7a) 順の列の運び: `ContentAcquisitionRequest`・`ContentInstallRequest` に internal の `AcquireOrderRevisions`（既定 空）。`ContentAcquisition` が install の要求へ写し、`ContentInstaller` が `EnsureCapacityUnsafe` へ、`MakeRoom` が `ContentEvictionPolicy.Select` へ渡す。`AcquireLeasedAsync`・`AcquireUnitsAsync` に internal の引数 `acquireOrder`。`Select` は省略可能な引数（鍵 `ContentSet`+改行+`Revision` の列）で、列に無い entry を今の規則（`InstalledUtc` → `ContentSet` → `Revision`）で並べた後に、列の entry を列の順で並べる（既定は空で今の答え）。:11-12 の注記を直した。先に回収する列・pin・保護の扱い、installer の時計と `installedUtc` は変えていない。public の面は変えていない。
  - (7b) `ContentUnitSupply`（690 → 711 行）: `_acquireOrder`（単位の名前 → 通し番号）と `_nextAcquireOrder` を `_sync` の中で持つ。要求の組の取得の後、`result.Units` の順に、状態が `Acquired` の単位と、`AlreadyInstalled` でその時に `_speculative` にあった単位へ次の番号を付ける（上書き。取り直しは新しい番号）。昇格の判定は 2 巡目の「先読みの記録から外す」の前に置いた。既存の entry の再利用（`_speculative` に無い `AlreadyInstalled`）は付けず更新しない。取得の後の cache で installed でない単位の番号を、先読みの記録と同じ所で捨てる。要求の組の取得の前に、番号の順の identity の列を `acquireOrder` で渡す。先読みの仕事（`evict: false`）には渡さない。cache・receipt・store・static には持たない。class の remarks の先読みの段落に 1 文足した。
  - (7c) fixture: `TreeWithPair`（`u3` の木に `pair`（`boot` の子、root `PairData`）・`u4`（`pair` の子、`SceneU4`）・`u5`（`u1` の子、`SceneU5`））と `withPair` の引数。既定の木と `u3` の木は変えていない。harness の `WithAsync` に `withPair`。test `ContentUnitPrefetchReclaimOrderTests.cs`（新規、363 行、全て `[Timeout(60000)]`。消した単位は製品の cache の検査で読んだ installed の前後の差で数える）。
  - `ContentUnitAcquisitionUnitResult` には欄を足していない（§5 の起点 filter の注は「足す」と見込んでいたが、番号は供給が `result.Units` の状態から付けるので要らなかった。filter はそのまま流した）。case E の driver と probe は変えていない。
- 新しい事実と分類（判定 C・証拠の監査はこの読みを確かめること。違う読みを選ぶなら Phase A へ）:
  1. **AC-F7 (v) の手順は、固定の予算では組めない（B 適応で手順を替えた）。** (v) は `SceneU3` の成功（空きが要り `group` を回収）→ `pair` を新しく install → `group` を取り直し → `SceneU2` が `pair` を回収、と書く。`SceneU3` に空きが要るので `S0 + group + u3 > 予算`（`S0` は common・boot）。`SceneU3` の成功で `u3` は登録され、以後ずっと保護の列に入る。その後に `pair` と `group` が両方 installed になるには `S0 + u3 + pair + group <= 予算` が要り、`pair > 0` なので前の式と両立しない（`group` の取り直しの確保が `pair` を回収してしまう）。供給の予算は constructor で固定。そこで同じ性質（回収の後に取り直した単位は前の順を残さず新しい順を持ち、最後の確保は間に取った単位を先に回収する）と同じ予算の規則（空きの要る要求は、何も消さなければ収まらず、候補のどれか 1 つを消せば収まる）を保つ手順にした: cache は `{boot, pair}`（`pair` が前からある entry）、取得元の `u2`・`u1` を外す。先読みありの前提は `group` が `Succeeded`、`pair` が `AlreadyInstalled` で `Succeeded`、`u2` が `Failed`。`SceneU1`（組 `{group, u1}`）が失敗（`group` 順 1）→ `SceneU4`（組 `{pair, u4}`）を登録の前の検証で落とし（test の hook `AfterAcquiredForTest`。`u4` は新しく install して順 2、未登録のまま）、その確保が `group` を回収 → `SceneU1` が失敗（`group` を取得元から取り直し、その確保は前からある `pair` を回収）→ `SceneU3` が成功（空きが要る。候補は `u4` と `group`）。期待は `SceneU3` の確保が消したのは `u4` だけで、`group` は installed のまま、取得元を外した `group` の要求が成功し、対照も同じ。予算の各段の両側は test が assert する。
  2. **M-33 は 2 か所を外して初めて誤りになる。** 回収された単位の番号は、その確保をした要求の組の取得の後に「installed でない単位の番号を捨てる」（D-10 の revision 2 の掃除）で消えるので、`Acquired` で番号を上書きしない（`TryAdd` 等）だけの patch は答えを変えない（取り直しの時に残っている番号が無い）。判定 C の M-33 の patch は、上書きをやめることと、その掃除を外すことの両方を当てる（それで (v) の :204 が殺す）。掃除は本文どおり残した。
  3. **u4 の payload の大小は installed の directory の大きさで組んだ（B 適応）。** A3 は「`u4` の payload を `group`・`u1`・`u2` のどれよりも大きく、そのうち小さい 2 つの和より小さく」と書いたが、AC-F8 の予算が比べるのは単位の directory の大きさ（payload に単位ごとの metadata（transport.json・receipt・staging の所有の印）が足される）で、payload の差（数 bytes）では「どの 1 つを消しても収まらない」が成り立たない。`u4` の payload を 511 bytes にし、directory の大きさで「どの 1 つでも収まらず、どの 2 つでも収まる」を test が要求の時点の cache の大きさから assert する（AC-F8 の両側の前提のとおり）。
  4. AC-F7・AC-F8 の要求は供給の `EnsureRegisteredAsync(<単位>)` で出した（1 巡目の B 適応 2 と同じ。`SceneU4` は `u4` 等）。
  5. 後続へ送る物: なし。
- T0: `pwsh tools/contract-audit.ps1` errors 0・warnings 0（検査 1〜9）。`pwsh tools/docs-audit.ps1` errors 0（warnings 3 件は 2 巡目と同じ物）。
- T1（§5 の revision 2 の起点 filter に、1 巡目に足した `SampleGame.Tests.Editor.Build.ContentInstallTestOperationTests` を加えた `-Filter 'OneStarMaker\.Tests\.Editor\.Build\.Units\.|OneStarMaker\.Tests\.BuildContent\.Distribution\.|SampleGame\.Tests\.Editor\.Build\.ContentUnitAcquireStepTests\.|SampleGame\.Tests\.Editor\.Build\.PlayEntryUnitTransactionTests\.|SampleGame\.Tests\.Editor\.Build\.ContentInstallTestOperationTests\.'`、main checkout の作業 tree（この commit の内容と同じ）、進行役の見張りの script で 1 回）: step `status=passed`・`exitCode=0`、XML の完成の後に Unity は自分で終わった（終了の stall なし、強制の停止なし）。total 710・passed 710・failed 0・inconclusive 0・skipped 0、所要 1327 秒。compile error 0。内訳（`Passed`）: `ContentUnitPrefetchReclaimOrderTests` 11、`ContentUnitPrefetchTests` 27、`ContentUnitDemandTests` 33、`PlayEntryUnitTransactionTests` 13、`ContentUnitAcquireStepTests` 18、`OneStarMaker.Tests.BuildContent.Distribution` 458。`ContentInstallTestOperationTests` はこの filter の名前で 0 件だった（完全名の名前空間が filter と違う。§5 の起点 filter の外なので追っていない）。
- 未実行（判定 C 2 巡目の範囲）: 全 EditMode 回帰、§5 の判定 C の列の M の patch の run。動作確認・case E は取り直さない（§5。この B は異議なし: revision 2 は要求の組の確保が追い出す時の候補の順だけを変え、case E は追い出しに入らない）。
- AC・M との対応（3 巡目で足した物）。test の完全名の接頭辞 `R` = `OneStarMaker.Tests.Editor.Build.Units.ContentUnitPrefetchReclaimOrderTests.`。行は `ContentUnitPrefetchReclaimOrderTests.cs` の行。

| AC の小項目 | test の完全名（TestCase ごと） | 名指しの M と殺す assert の行 |
|---|---|---|
| AC-F7 (i) (a)〜(d) | `R.PromotedUnits_AreReclaimedInTheRequestOrder_NotThePrefetchInstallOrder(False)`（対照）、`(True)` | M-26 :63（`True`）。M-29 :61・:67（`True`） |
| AC-F7 (ii) (a)(b) | `R.OrdinaryAcquisitionsInTheBatch_AreOrderedAfterThePromotedUnit(False)`（対照）、`(True)` | M-27 :93（`True`） |
| AC-F7 (iii) (a)〜(c) | `R.PreexistingUnits_AreNotPromoted_AndGoBeforeTheSessionEntries(False)`、`(True)` | M-28 :125（両方） |
| AC-F7 (iv) (a)〜(c) | `R.ALaterReuse_DoesNotRenewTheOrder(False)`、`(True)` | M-32 :156（両方） |
| AC-F7 (v)（上の 1 の手順） | `R.AUnitAcquiredAgainAfterItsReclaim_TakesANewOrder(False)`、`(True)` | M-33 :204（両方。patch は上の 2） |
| AC-F8 (a)(b) | `R.UnitsTheRequestDidNotReach_StayPrefetched_AndAreReclaimedFirst` | M-31 :255 |

- 構造で照合する revision 2 の項目（§2.7 の構造の行）: 論理の取得順は `ContentUnitSupply` の `_acquireOrder`（instance の field）と、要求の組の取得の要求の `AcquireOrderRevisions` にだけ載る（明示の `Evict` は `MakeRoom(0, budget, null)` で列を渡さず、Play を押した時の取得・先読みの仕事は既定の空）。番号は `result.Units` の単位ごとに取得の順で付ける（組に 1 つの番号を付けない）。時計は順に使わない。

## 7. Phase C

### 発見 C 1 巡目（対象 head `289d2c99`、引き継いだ commit `ff6302a1`、2026-12-07）

- 担当: Claude Opus 5.5 の新しい session（B・動作確認・A2 と同じ系列。`独立性制約あり`。共通の盲点がありうる）。B の会話は渡していない。Unity は実行していない。
- 結果: 阻害の指摘なし。後続の入力なし。
- 構造レビュー（§2.7 の構造の行）: §3 の責務マップと実物を照合した。`ContentUnitSupply.cs` 683 行（予想約 640）・`UnitDemandHarness.cs` 359 行（予想約 300）・`ContentUnitPrefetchTests.cs` 683 行（予想約 550）は、変更理由が 1 つで非分割を妥当とした。`WriteRevisionIndex`・`WriteUnitRecords` を変えていないのは D-10 の具体化 (2) のとおり（呼び手が `AcquireLeasedAsync` の経路に無いことを確かめた）。D-1〜D-10 の形を code で確かめた。AC-O2 の 2 つの検索を head で流し直し、§6 の出力と同じ（`StartPrefetch` の呼び手は `AbstractApplicationInitializer.cs` :513 と `ContentUnitStartup.cs` :399 の各 1 か所）。M-12 は成り立つ（要求の組の `protectedRevisions` は今のまま、先読みした単位は `reclaimFirst` にだけ入る）。
- 構造で確かめる M を殺す assert（`ContentUnitPrefetchTests.cs` の行）: M-2 :52、M-5 :225・:228、M-7 :54・:64、M-10 :57・:98・:121、M-11 :589〜590（`[Timeout]`）、M-12 構造、M-14 :54、M-16 :356、M-17 :514・:519〜520、M-19 :65、M-21 :286、M-23 :461、名前の順で選ぶ誤り :41・:52。
- 機械検査: `contract-audit` errors 0・warnings 0、`docs-audit` errors 0（warnings 2 件は他の HANDOFF の既存の物）。
- 非阻害: N-1 索引の順の読み方を判定 C の前に決定記録に残す（下の DR-1）。N-2 AC の観測の取り方の差（AC-O1 (c) は `logMessageReceivedThreaded` で書いた thread を見る、AC-F5 (b) の「削除 0 件」は installed の listing の前後の一致で見る、AC-P2 (b) は全ての単位を最初から登録した session と答えを比べる。意味は変わらない）。N-3 観測（停止が先読みの取得の後・検証の前に入ると、その仕事は停止の後に `Succeeded` で終わる。log・新しい記録は無く lease は返るので I3・AC-F2 に違反しない。class の remarks に 1 行あると親切）。

### 決定記録 DR-1（版 1、2026-12-07、進行役。適用 head `289d2c99`）: AC の括弧書きの単位名と索引の順

- 指摘: Phase B の §6「新しい事実と分類」の 1、発見 C 1 巡目の N-1、独立レビュー 1 巡目の F-1（major、阻害ではない、判定 C の前に読み方の確定を求めた）。3 つは互いの所見を見ずに同じ事実を挙げた。
- 事実: 製品の索引の順（`index.Units`）は「深さ → 名前の ordinal 順」（`ContentRevisionIndex.cs` :162・:326）。fixture の索引の順は `group, u2, u1`、`u3` を足すと `group, u2, u3, u1`。凍結文は「file の順 = 名前の順 = 索引の順」を前提に、§2.5 の共通の前提（「期待する単位の順は test が fixture の索引の file（`revision.json`）の単位の並びから読む」）、AC-F2 (iii)・AC-F6 (b) の括弧書き、§5 の殺せない誤りを書いた。この前提は fixture で成り立たない（SampleGame の `spring-full` の `InGameScene`・`Season_Spring` は名前の順と索引の順が同じで、AC-E1 には効かない）。
- 決定: 単位の順は S1・D-1 の「索引の順」（`index.Units` の順）で読み、括弧書きの単位名は、その規則から導いた例示として読む。
  - §2.5 の共通の前提の「`revision.json` の単位の並びから読む」は「`revision.json` の単位から、索引の順の規則（深さ → 名前の ordinal 順）で test が数える」。期待を製品の method で算出しない規則は変えない。
  - AC-F2 (iii) の「最後の仕事（`u2`。前の 2 つは先に済ませる）」は「索引の順で最後の先読みの仕事（fixture では `u1`）。前の 2 つ（`group`・`u2`）は先に済ませる」。
  - AC-F6 (b) の「`u1` の先読みの仕事が `Failed`（予算、何も消さない）」は「`group` の後に bytes を足す次の先読みの仕事（fixture では `u3`。`u2` は `AlreadyInstalled` で bytes を足さず `Succeeded`）が `Failed`（予算、何も消さない）、以後の先読みの仕事が無い」。予算の前提は D-10 の具体化 (3) の両側（先読みなしでは `u3` が回収なしに収まる、先読みありでは `u3` に `group` の回収が要る）で変えない。
  - §5 の「名前の順の誤りは test では殺せない」は、offline の fixture では成り立たない（索引の順が名前の順と違い、AC-P1 (a) の順の assert が殺す）。実機の case E では殺せないので、構造レビューでの照合は残す。
- 理由: 文言どおりの読み（`u1` が予算で失敗する、file の並びの順で仕事が走る）は、D-1（凍結）に従う実装では起きない。文言どおりに満たす実装は D-1 と S1 に違反する。受け入れ条件は最低条件 S1 の詳細で、S1 と D-1 は「索引の順」で一致しているので、どの実装の合否も、凍結文の全体（S1・D-1 と AC）に照らした合否から変わらない。確かめる性質（先読みが空きを使い、次に bytes を足す先読みが何も消さずに予算で失敗し、要求の確保は先読みが新しく入れた単位だけを回収して前からあった `u2` を残す）は変えない。
- 異議の出口: 判定 C・証拠の監査は、この読みが凍結条件の意味・合否を変えていることを示せれば異議を出せる。その時は進行役が止まり、Phase A の revision として owner に返す。

### 判定 C 1 巡目（対象 head `289d2c99`、引き継いだ commit `ff45c857`、2026-12-07〜08）

- 担当: 実行担当と判断担当を別の session にした。どちらも Claude Opus 5.5 の新しい session（B・動作確認・発見 C・独立レビューと同じ系列。`独立性制約あり`。共通の盲点がありうる）。判断担当には発見 C・独立レビューの会話を渡していない。判断担当は Unity を実行していない。
- 結論: **GO**。全ての軸（P・F・O・E・構造・機械検査）が「成り立つ」。戻し先なし。DR-1 への異議なし。
- 証拠: 実行担当の bundle（294 file、ローカル固定済み（未昇格）。取得案内 `content-unit-prefetch-judgement-c-run-1`）と、判断担当の照合 script・合成の record・結果の全文（ローカル固定済み（未昇格）。取得案内 `content-unit-prefetch-judgement-c-scripts-1`）。判断担当は fetch の packageSha256 と 294 file の hash を照合し、不一致 0。
- (a) 全 EditMode 回帰 1 回（main checkout の `ff45c857`。head との差は HANDOFF だけで有効）: total 3586・passed 3510・failed 0・inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx` の既知の受容）・skipped 51（名指しの test は 0）。`ContentUnitPrefetchTests` 24 case と AC-F3 の 3 class（Demand 33・StartupInstall 12・OverlayStartup 12）は全て `Passed`。XML の完成の後に終了の stall。停止規則で止めた。
- (b) M の patch（捨てる detached worktree、`289d2c99`）: 共用の基準 run は 24/24 `Passed`。判定 C の列の 12 件（M-1・3・4・6・7・8・9・13・15・18・20・22）は、どれも `ContentUnitSupply.cs` だけを変えて compile error 0。名指しの test は全て `Failed` だった。
  - class 全体の run では、M-1 と M-4 の verify に前の test の後始末の欠けによる連鎖（already registered）が混ざった。そのため 1 件ずつの run（XML の total 1）を足して確かめ、そちらでも全て `Failed`。
  - `[Timeout]` で落ちたもの: M-1・3・4・7・18。assert で落ちたもの: M-6・8・9・13・15・22。
  - M-20 は `:404` の `Records.Single()` の例外で落ちた。log は、追い出せる先読みが `u2` を消して `group` を入れ、`u2` の先読みが `Failed` になった事を示す。AC-F5 (b) の数の確かめそのものなので、殺したと読む。
  - M-6 の形: 製品は停止の後の先読みを 2 つの仕組みで防いでいる（worker の `_stopped` の確かめと、`Stopped` でも立つ `_prefetchHalted`）。そこで両方を停止の分岐の中だけで外した。判断担当は、M-6 の文どおりの誤りを作る最小の形で、M-5 を混ぜていないと判断した。
  - M-13 の注記: 文は「要求が登録した単位の先読みが `Failed`」と予想したが、実際は `u1` の先読みが余分な `Succeeded`（AlreadyInstalled）になった。AC-P3 (c) が状態に関係なく殺すので、判定は変わらない。
- (c) 実機の case E 1 回（`r20261207-jc1`）: 3 case とも base ok。E1 の batch は revision を出した後に終了の stall に入り、停止規則で止めた。照合 script（git の外）は C-1〜C-6 の 6/6 で凍結の期待と一致した後、原記録で AC-E1 (a)〜(h) を全て満たした。
  - (a) 初回 Scene [18] の後に、[19] `InGameScene`・[21] `Season_Spring` の先読み。
  - (b) bytes が transport.json と一致。
  - (c) 開始の前の Request 0。
  - (d) 2 Scene が Stable。
  - (e) 要求の行 [22]・[23] が `deliveredBytes=0` で、段の欄は全て値あり。
  - (f) 0/0/0。
  - (g) identity が一致。
  - (h) E2 の前の cache は空。
- 構造: AC-O2 の検索を head で流し直した（`StartPrefetch(` の呼び手は :513、供給の口の呼び手は :399 で各 1 か所）。D-1 は `ContentUnitSupply.cs` :292-306、D-3 は :274、D-10 は :349・:403・:409・:413。発見 C の記録の殺す assert の行を head で確かめた。
- 機械検査: `contract-audit` errors 0・warnings 0、`docs-audit` errors 0（warnings 2 件は他の HANDOFF の既存の物）。
- DR-1: 異議なし。文言どおりの順を満たす実装は S1・D-1 に違反するので、GO になる実装の集合は変わらない。AC-E1 は SampleGame の順がどちらの読みでも同じなので影響しない。
- 判定しない観測（Phase D で報告）:
  - 初回 Scene → 2 つ目の先読みは約 2.86 秒。
  - 開始の操作 → 季節に入る要求の組の log は約 2.94 秒。
  - `Spring_Cell_0_4` の Stable は約 4.54 秒以内。
  - この case は先読みが済んでから操作するので、普段の Play で何秒縮むか、直後に操作した時に遅くならないかは示さない。
- 残存リスク（担当の記録）:
  - M の検査は、patch の 1 つの形が名指しの test で落ちることを示すだけ。M-20 の「`MakeRoom` が引数を無視する」形は流していない。
  - 回収の列の削除が lease で拒まれた時の量は test していない。
  - 各 run の `applied.diff` の日本語の comment が化けて保存された。code の行が在ることは判断担当が確かめた。

### 決定記録 DR-2（版 1、2026-12-08、進行役。適用 head `289d2c99`）: Phase D 外部レビューの P1 と B への差し戻し

- 指摘: Phase D の外部レビュー（owner、PR #250 のコメント、2026-12-07）の P1。要求で実際に取得済みになった単位が、組の失敗の後も先読みの物として優先回収される。発見 C・独立レビュー・判定 C・証拠の監査はどれも捕えていない（全て同じ系列の別 session）。
- 事実（`289d2c99`）:
  - `ContentUnitSupply.cs` が先読みの記録から単位を外すのは、:408（登録済み）と :420（もう installed でない）だけ。
  - `ContentUnitAcquisition.AcquireUnitsAsync` は、組の途中の単位が失敗すると残りを始めずに返し、先に取った単位は cache に残る。
  - 反例の順序は次のとおり。
    1. `group` を先読みする。
    2. `u1` を要求する（組は `group`・`u1`）。`u1` が取得元の失敗で失敗し、組が失敗する。
    3. `group` は installed・未登録のまま、先読みの記録に残る。
    4. 独立の `u3` を要求して空きが要ると、先読みなしでは古い `u2` が、先読みありでは `group` が回収される。
    5. 取得元の無い `group` を要求すると、先読みなしでは成功し、先読みありでは失敗しうる。
  - これは I2（同じ worker の中の要求の成否は先読みが無い時と同じ）の反例で、凍結条件への違反である。
- 決定:
  - 戻し先は B（限定修正）。D-10 の「この Play で先読みが新しく入れた単位を先に回収する」の境界を「要求の取得が進んだ単位は先読みの物でない」に合わせる修正で、設計・契約・凍結条件を変えない。I2 を「成功した組だけ」に狭める道（owner の契約判断）は取らない。
  - 修正と test の範囲は §0 の「2 巡目の範囲」。
  - 判定 C の列に次の M を足す（M-1〜M-23 の意味は変えない）。
    - M-24「要求の組の終わりに、取得が進んだ単位を先読みの記録から外さない（組の失敗の時）」。対照の test の先読みありの TestCase が殺す。
    - M-25「`failure=` の欄に改行をそのまま書く」。F-3 の test が殺す。
  - 外部レビューの非阻害の指摘のうち、F-3 と N-3 の remarks、EA-5 の注記はこの巡で入れる。
  - 終了 stall、証拠の head の識別（EA-2）、文字化け（EA-1）、driver の欄名と時刻の精度（EA-3・EA-4）、Busy（F-5）、回収の拒否の policy は、後続の入力に送る。
    - EA-3・EA-4 は最適化のスライスで、測定の case と driver をまとめて決め直す時の入力にする。
  - case E は取り直さない（理由は §0）。
- 異議の出口: 判定 C・証拠の監査は、この決定が凍結条件の意味・合否を変えていることを示せれば異議を出せる。その時は進行役が止まり、Phase A の revision として owner に返す。

### 修正差分のレビュー 2 巡目（対象 `289d2c99..ff04ee25`、2026-12-08）と停止

- 担当: Claude Opus 5.5 の新しい session（B と同じ系列。`独立性制約あり`）。Unity は実行していない。
- 結果: DR-2 の順序の P1 は閉じた。
  - `ContentUnitSupply.cs` :423-424 が、要求の取得で `Acquired`・`AlreadyInstalled` だった単位を先読みの記録から外す。取得に着いていない単位は外さない。
  - 停止・`Canceled`・`Incomplete` の組、:427 との順序、I1・I3・I4、N-3、F-3 の形に問題は無い。
  - 新しい test は DR-2 の順序を先読みなし・ありで再現している。M-24 は :648 が、M-25 は :682 が殺す（:648 で落ちるので :649・:655 には届かない）。
- **R2-1（阻害、I2 の違反。修正の前からあり、DR-2 の限定修正の範囲で塞げない）:**
  - 内容: 先読みの記録から外しても、その単位の install の時刻は先読みの時のまま残る。
    - 要求の取得が `AlreadyInstalled` の時、installer は receipt を書き直さない（`ContentInstaller.cs` :63-71。`installedUtc` を書くのは :79 の新しい install だけ）。
    - 追い出しの順は `installedUtc` の古い順（`ContentEvictionPolicy.Select`、`ContentCacheStore.MakeRoom`）。
    - そのため、要求が一度触った単位どうしの回収の順が、先読みなしと逆になりうる。
  - 進行役が code で確かめた順序（取得元の失敗だけで起こせる。木は `boot→A→A2`、`boot→B→B2`、`boot→C`）:
    1. 先読みが `A`（時刻 T1）、`B`（T2）を取る。`A2` の先読みが取得元の失敗で `Failed` になり、以後の先読みは止まる。
    2. `B2` を要求する。組 `{B, B2}` で `B` は `AlreadyInstalled`、`B2` は失敗する。
    3. `A2` を要求する。組 `{A, A2}` で `A` は `AlreadyInstalled`、`A2` は失敗する。先読みなしなら、`B` は T3、`A` は T4 に install される。
    4. 空きが要る `C` を要求する。先読みなしは `B` を、先読みありは `A` を回収する。
    5. 取得元の無い `A` を要求する。先読みなしは成功し、先読みありは失敗する。
  - 塞ぐ道は、installer の時刻・`MakeRoom` の順・I2 の範囲のどれかを変えることで、どれも取得・cache の責務か凍結条件に触る。§0 の手順 8 と DR-2 の異議の出口により、進行役は止まり、owner に返した。
- R2-2（非阻害、test の不足）: 「取得に着いていない単位は外さない」を殺す assert が無い（`batch.Units` を全部外す誤った実装が通る）。直す時に M を名指しして test を足す。
- R2-3（nit、後続）: F-3 の形は `\` を escape しないので、元の文の `\n` と書き換えた改行が log の上で区別できない。U+0085・U+2028 も書き換えない。記録の `Failure` は元の文のまま。
- 判定 C 2 巡目・証拠の監査 2 巡目は起こしていない（直し方で head が変わるため）。

### owner の判断が要る事（進行役の推奨つき）

- **推奨 (1) I2 を保ったまま、取得の側で時刻を合わせる（Phase A revision 2）:**
  - 要求の取得が、この Play の先読みが新しく入れた単位を `AlreadyInstalled` で使った時、その receipt の `installedUtc` を要求の時刻に更新する。先読みなしなら、その要求が install した時刻になる。
  - D-10 に 1 行足し、`ContentAcquisitionRequest` に internal の印を 1 つ、installer に transaction の中の receipt の書き直しを足す。
  - test は R2-1 の順序の対照と R2-2 の test。M は「時刻を書き直さない」「先読みでない単位も書き直す」。
  - 先読みでない単位の時刻は変えないので、今の追い出しの policy の答えは、先読みが無い時と同じに保てる。
  - 費用の目安: A の差分の凍結 → B（約 1 時間）→ 修正差分のレビュー → 判定 C（全回帰と M の run）→ 証拠の監査。
- (2) I2 を狭める（owner の契約判断）:
  - 「要求が触った単位どうしの回収の順は、実際の install の時刻で決まり、先読みなしと違いうる（その単位の取得元が使えない時だけ成否が変わる）」を I2 の成り立つ範囲に書く。
  - 今の head `ff04ee25` に R2-2 の test を足して、判定 C と証拠の監査へ進める。
  - 外部計画レビュー 2 巡目と Phase D の外部レビューは、I2 を狭めるなら owner の判断にするよう求めている。計画は 2 度、狭める道を採らなかった。

### owner の決定（2026-12-08、外部レビューと相談した結果。R2-1 への答え）

- (1) を採る。I2 は狭めず、Phase A revision 2 として進める。
- `installedUtc` を書き換える実装は再検討する。物理的な install の時刻と、回収の優先の順を決める論理的な時刻・順は別の情報である。
- I2 の保証の範囲がこの session の中なので、既存の `_speculative` の管理を使う方式も比較して検討する。要求によって普通の cache に昇格した単位の回収の順を、session の中で補正する方式である。
- 考慮する事:
  - 普通の要求による新しい取得との順
  - 組の途中の失敗
  - 既存の cache の再利用
  - 時計の同値・逆行
  - `ContentAcquisition` の `AlreadyInstalled` の早期 return の経路は installer を通らない事
- 永続化や cache の管理全体の再設計は求めない。既存の責務を保ち、I2 を成り立たせる最小の実装を選ぶ。
- R2-1・R2-2 の検証は行う。
- Phase A の統合案（A3）ができたら、外部計画レビューを受けてから凍結する。

### 修正差分のレビュー 3 巡目（対象 `ff04ee25..5da6ded9`、2026-12-08）

- 担当: Claude Opus 5.5 の新しい session（B と同じ系列。`独立性制約あり`。共通の盲点がありうる）。B の会話・前のレビューの会話は渡していない。Unity は実行していない。
- 結果: 阻害の指摘なし。R2-1・R2-2 は閉じた。Phase A へ戻す物なし。
- 構造（§2.7 の構造の行、revision 2 の照合の項目）:
  - 論理の取得順は `ContentUnitSupply` の instance の field（:78-79）だけに持ち、取得の要求 → install の要求 → `EnsureCapacityUnsafe` → `MakeRoom` → `ContentEvictionPolicy.Select` へ internal の欄・引数で運ぶ。`ContentEvictionPolicy` は field を持たない。receipt・pin・cache の file への書き込みは無い。
  - 番号は `result.Units` の単位ごとに付ける（:430-435）。組に 1 つの番号を付けない。時計は順を持たない entry の並べ方だけに使う。
  - 明示の `Evict`（`ContentCacheStore.cs` :187）、Play を押した時の取得（`ContentUnitAcquisition.cs` :256、`ContentCacheStore.Units.cs` :40・:115）、先読みの仕事（:355-357）は順の列を渡さない。
  - 候補の順は、先に回収する列 → 順を持たない entry（今の規則）→ 順を持つ entry（列の順）。昇格の判定は先読みの記録から外す処理（:441-442）の前、installed でない単位の番号は :447 で捨てる。
- M を殺す assert（`ContentUnitPrefetchReclaimOrderTests.cs`。patch の振る舞いを test の手順に沿って code の上で辿った）: M-26 :63（(i) `True`）、M-27 :93（(ii) `True`。対照は M-27 でも通る）、M-28 :125（(iii) 両方）、M-32 :156（(iv) 両方）、M-33 :204（(v) 両方。:434 の上書きと :447 の掃除の両方を外す patch）、M-31 :255（AC-F8。全部外す・`u1` だけ外す・`group` を外すのどの形も殺す）、M-29 :61・:67 と構造（`installedUtc` を書く code が差分に無い）。組に 1 つの番号を付ける誤りと、順を store・static に持つ誤りは構造で照合し、無い。
- §6 の 3 巡目の B 適応 1〜3: どれも凍結した AC の確かめる性質と合否を変えない（下の DR-3）。
- 非阻害: N-1 §2.5 の AC-F7 (v) の手順と `u4` の payload の文が test と食い違ったまま（→ DR-3 で読み方を確定した）。N-2 判定 C の M-33 の patch は 2 か所を当て、理由を証拠に書く。N-3 観測: `_acquireOrder` の掃除は `result.Cache != null` の時だけ走るが、installed でない entry は候補に出ず、取り直し・入れ直しで番号は上書きされるので答えは変わらない。N-4 M-27 は (ii) の `True` だけが殺す（§6 の表のとおり）。

### 決定記録 DR-3（版 1、2026-12-08、進行役。適用 head `5da6ded9`）: AC-F7 (v) の手順と `u4` の大きさの読み方

- 指摘: B 3 巡目の §6「新しい事実と分類」の 1・3、修正差分のレビュー 3 巡目の N-1。
- 事実:
  - AC-F7 (v) の凍結した手順（`SceneU3` の成功 → `pair` を新しく install → `group` を取り直し → `SceneU2` が `pair` を回収）は、どの実装でも組めない。`SceneU3` に空きが要るので `S0 + group + u3 > 予算`、`SceneU3` の成功で `u3` は登録されて以後保護されるので、`group` の取り直しの確保は `pair` を回収するしかない（B とレビューが互いの会話なしに同じ式を確かめた）。
  - §2.5 の `u4` の payload の大小の条件（「`group`・`u1`・`u2` のどれよりも大きく、小さい 2 つの和より小さい」）は、AC-F8 の予算を組むための手段として書かれた。予算が比べるのは単位の directory の大きさ（payload に単位ごとの metadata が足される）で、payload の数 bytes の差では AC-F8 の両側の前提（どの 1 つを消しても収まらず、どの 2 つを消せば収まる）が成り立たない。
- 決定:
  - AC-F7 (v) は、§6 の 3 巡目の 1 に書いた手順（cache は `{boot, pair}`、`SceneU1` の失敗 → `SceneU4` を登録の前で落とす → `SceneU1` の失敗（`group` を取り直す）→ `SceneU3` の成功、期待は `u4` だけが消え、`group` が installed のまま、取得元を外した `group` の要求が成功し、対照も同じ）で読む。確かめる性質（回収の後に取り直した単位は前の順を残さず新しい順を持ち、最後の確保は間に取った単位を先に回収する）と予算の規則（空きの要る要求は、何も消さなければ収まらず、候補の 1 つを消せば収まる）は変えない。
  - `u4` の大きさは、AC-F8 の両側の前提を installed の directory の大きさで満たす事で読む（test が要求の時点の cache の大きさから assert する。`u4` の payload は 511 bytes）。payload の数値の条件は手段の例示として読む。
  - 判定 C の M-33 の patch は、`Acquired` で番号を上書きしない事と、installed でない単位の番号を捨てる掃除を外す事の両方を当てる（片方だけでは振る舞いが変わらない。M-33 の文「前の順を残す」はこの 2 つで初めて起こる）。
- 理由: 文言どおりの (v) は全ての実装を前提で落とすので、合否を分けない。差し替えた手順で D-10 の revision 2 に従う実装は通り、M-33 は落ちる。差し替えた手順が追加で求める事（検証で落とした `u4` も `Acquired` で順を持つ、前からある `pair` は順を持つ `u4` より先に消える）は D-10 の revision 2 が既に定める性質だけなので、GO になる実装の集合は凍結文の全体（I2・D-10・AC-F7）に照らした集合から変わらない。
- 異議の出口: 判定 C・証拠の監査は、この読みが凍結条件の意味・合否を変えていることを示せれば異議を出せる。その時は進行役が止まり、Phase A の revision として owner に返す。

### 判定 C 2 巡目（対象 head `5da6ded9`、引き継いだ commit `9b55106e`、2026-12-08）

- 担当: 実行担当と判断担当を別の session にした。判断担当は Claude Opus 5.5 の新しい session（B・動作確認・発見 C・独立レビュー・修正差分のレビュー・1 巡目の判定と同じ系列。`独立性制約あり`。共通の盲点がありうる）。発見 C・独立レビュー・修正差分のレビューの会話は渡されていない。判断担当は Unity を実行していない。
- 開始の照合: HEAD `9b55106e`（渡された SHA と一致）、作業 tree は clean、branch `claude/content-unit-prefetch`。`9b55106e` と implementation head `5da6ded9` の差は HANDOFF だけ（bundle 2 の `x-machine/diff-stat-implhead-to-handover.txt`）。
- 結論: **GO**。全ての軸（P・F・O・E・構造・機械検査）が「成り立つ」。戻し先なし。DR-3 への異議なし（DR-1・DR-2 への異議もなし）。
- 証拠:
  - 2 巡目の実行担当の bundle 2（112 file、ローカル固定済み（未昇格）。取得案内 `content-unit-prefetch-judgement-c-run-2`）。判断担当は fetch（status passed）し、`files-index.tsv` の 110 file の hash と大きさを照合して不一致 0、余分な file 0。
  - 1 巡目の実行担当の bundle 1（取得案内 `content-unit-prefetch-judgement-c-run-1`）。fetch（status passed）、294 file の照合で不一致 0。
  - 1 巡目の判断担当の照合 script（取得案内 `content-unit-prefetch-judgement-c-scripts-1`）。fetch は 2 回とも `status=failed`・`reasonCode=unconfirmed` を返した。取得 operation に落ちた ZIP の sha256 は取得案内の期待 packageSha256 と一致し、展開された `ace1.py`・`synth.py` を使った。
  - 判断担当の照合 script・合成の record・結果の全文: ローカル固定済み（未昇格。取得案内 `content-unit-prefetch-judgement-c-scripts-2`）。判断担当の `evidence stage` は task `content-unit-prefetch` で 2 回 `unconfirmed` だった（`catalog.json` が 1,048,483 bytes で 1 MiB の上限まで残り 93 bytes。Artifacts README「理由を返さない失敗の原因」の catalog の上限の行）。進行役が [Artifact Storage program](BUILD_SYSTEM_ARTIFACT_STORAGE_PROGRAM.md) の「Evidence task catalogの上限」の運用（新しい taskId で保存し直す）に従い、新しい task `content-unit-prefetch-r2` を立てて同じ 5 file（hash を照合して一致）を stage し、別 process の fetch で読戻し passed。scripts-1 の fetch の `unconfirmed` も同じ原因と読む（取得した ZIP の sha256 は期待値と一致）。
- (a) 全 EditMode 回帰 1 回（2 巡目。main checkout の `9b55106e`。head との差は HANDOFF だけなので有効）:
  - XML root `Passed`、total 3600・passed 3524・failed 0・inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx`）・skipped 51。unity.log の `error CS` は 0。
  - skipped 51 件は `PlayerKindEndToEndTests` 13・`OverlayFromLocalEditsR8Tests` 2・`ContentUnits.*Cases` 16・`PlayerOverlayEndToEndTests` 20 で、名指しの test は含まない（1 巡目と同じ 51 件）。
  - §6 の 3 つの表の名指しの test は 23 method・38 case が全て、期待した TestCase の数で `Passed`（`ContentUnitPrefetchTests` 27、`ContentUnitPrefetchReclaimOrderTests` 11）。
  - AC-F3 の 3 class（Demand 33・StartupInstall 12・OverlayStartup 12）、§5 の revision 2 の起点の `PlayEntryUnitTransactionTests` 13・`ContentUnitAcquireStepTests` 18、`OneStarMaker.Tests.BuildContent.Distribution` 458、明示の `Evict` を使う `BuildContentDirectoryIntegrationTests` 1 も全て `Passed`。
  - step は `status=failed`・`exitCode=1`。失敗の文は「Inconclusive のテストがあります」だけ（`-nographics` の VFX。既知の受容）。XML の完成の後に Unity が終了の stall に入り、見張りの script が停止規則で CIM Terminate した（強制終了。`stall-note.json`）。XML が完成しているので答えは変わらない（§2.7）。
- (b) M の patch（2 巡目。捨てる detached worktree、`5da6ded9`）:
  - 共用の基準 run: step passed、XML `Passed` 14/14、compile error 0。
  - 8 件はどれも製品の code だけを変え（M-25 は `ContentUnitSupplyRecords.cs`、他は `ContentUnitSupply.cs`）、`applied.diff` は保存した patch と bytes が同じで、compile error 0。どの run の Unity も自分で終わった。判断担当は各 patch を M の文と照らし、文の誤りを作る形と読んだ。
  - 名指しの test は全て `Failed`。対照の TestCase は `Passed`:
    - M-24: `N.AUnitAFailedRequestAcquired_IsNotReclaimedAsPrefetched(True)` が `Failed`（:710 ← :648）。`(False)` は `Passed`。
    - M-25: `N.AFailureTextWithLineBreaks_IsLoggedOnOneLine` が `Failed`（:682）。
    - M-26: `R.PromotedUnits_AreReclaimedInTheRequestOrder_NotThePrefetchInstallOrder(True)` が `Failed`（:63。期待 `pair`、実際は `group`）。`(False)` は `Passed`。
    - M-27: `R.OrdinaryAcquisitionsInTheBatch_AreOrderedAfterThePromotedUnit(True)` が `Failed`（:93。期待 `group`、実際は `u1`）。`(False)` は `Passed`。
    - M-28: `R.PreexistingUnits_AreNotPromoted_AndGoBeforeTheSessionEntries(False)`・`(True)` が `Failed`（:125）。
    - M-31: `R.UnitsTheRequestDidNotReach_StayPrefetched_AndAreReclaimedFirst` が `Failed`（:255。期待 `group`・`u1`、実際は `group`・`u2`）。
    - M-32: `R.ALaterReuse_DoesNotRenewTheOrder(False)`・`(True)` が `Failed`（:156）。
    - M-33: `R.AUnitAcquiredAgainAfterItsReclaim_TakesANewOrder(False)`・`(True)` が `Failed`（:204。期待 `u4`、実際は `group`）。DR-3 のとおり 2 か所を当てた。
- 1 巡目の M 12 件（M-1・3・4・6・7・8・9・13・15・18・20・22）を最終 head へ再利用した。根拠:
  - 1 巡目の 1 件ずつの run（15 run）を読み直し、どれも XML total 1・名指しの test が `Failed`・compile error 0（基準 run は 24/24 `Passed`）。
  - `289d2c99..5da6ded9` の製品の差分は次の 5 つで、どれも要求の組の取得の後か、追い出しの候補の順か、`Failed` の行の文字だけに効く。
    1. `ContentUnitSupply.RunBatchAsync` の取得の後で、先読みの記録から外す処理と論理の取得順の付与・掃除。
    2. 要求の組の取得の要求へ順の列を運ぶ処理（取得の要求 → install の要求 → `EnsureCapacityUnsafe` → `MakeRoom`）。
    3. `ContentEvictionPolicy.Select` の順の列の引数（既定は空で今の答え）。
    4. `FormatLog` の `failure=` の CR・LF の書き換え。
    5. class の remarks。
  - 先読みの仕事の選び方、worker・停止・lease、段の時刻、log の渡し、`StartPrefetch`・initializer は変わっていない（`ContentUnitSupply.cs` の hunk は :46・:69・:402 の 3 つだけ）。
  - test の側: `ContentUnitPrefetchTests.cs` の差分は :598 より後の追加と `ExpectedLine` の改行の書き換えだけで、1 巡目の 24 case の行と殺す assert の行は変わらない。fixture の `TreeFor`・`PayloadText` の変更は `withPair` の木（`u4`）にだけ効き、harness の `withPair` は既定 false なので、1 巡目の test の組み立ては同じ。
  - 1 巡目の 12 の patch を `5da6ded9` に一時 index で当てると、11 件はそのまま当たる。M-22 は呼び出しの行（`acquireOrder:` の引数が増えた）で当たらないが、意味は最終 head でも同じ:
    - AC-F6 (b) の test（:427-465）では `SceneU3` が最初の要求の組で、その時の論理の取得順は空、先読みの記録は `{group}` で、1 巡目の head と同じ。
    - 先に回収する列を空にすると、候補は今の規則（`installedUtc` の古い順）になり、前からあった `u2` が先に消えて :461 の assert が落ちる。
  - 最終 head の全回帰で 27 case が全て `Passed`（M を当てない基準）。
  - 再利用で残る差: 1 巡目の M の run は `289d2c99` の code に当てた物で、最終 head では流していない（M-22 は code の経路で読んだ）。
- (c) 実機の case E: 取り直していない（§0・§5）。1 巡目の `r20261207-jc1`（対象 head `289d2c99`。driver の `base/*/before.head.txt` が `289d2c99`）を最終 head `5da6ded9` の証拠に使った。
  - 有効と読む根拠: `289d2c99..5da6ded9` に `tools/`・`unity/Assets/SampleGame/`・`Scripts/Runtime/Bootstrap/` の変更は無い（driver `tools/s44b6-samplegame-prefetch.ps1` の sha256 は両方で同じ）。製品の差分は上の 5 つで、case E が観測する経路で効くのは要求の組の取得の後の記録の処理だけ。その処理は追い出しの答えにしか影響せず、`Succeeded` の行の欄と値を変えない。その処理は最終 head の全回帰の要求の組の test（Demand・PlayEntryUnitTransaction 等）で例外なく通っている。
  - case E の前提が変わらない事: 空の cache（記録の AC-E1 (h)、E2 の前の listing の file 0）。予算 10 GiB（`5da6ded9` の driver :108 `budget=10737418240`）。追い出しは起きない（E1 の 4 単位の transport.json の size の和は 9,093,620 bytes で、予算より十分小さい。`MakeRoom` は必要量が予算以下なら候補を作らない）。
  - 照合 script: 1 巡目の `ace1.py`・`synth.py` を再利用した（sha256 は scripts-1 の物と同じ）。`synth.py` で作り直した C-1〜C-6 は scripts-1 の合成の record と同じ bytes。C-1〜C-6 に当てると 6/6 で凍結の期待と一致した（C-1 成り立つ、C-2 は (a)(b)、C-3 は (a)、C-4 は (c)、C-5 は (e)、C-6 は (a)(b) で成り立たない）。その後に原記録へ当てた。
  - 原記録で AC-E1 (a)〜(h) を全て満たした:
    - (a) 初回 Scene [18] の後に、[19] `InGameScene`・[21] `Season_Spring` の `Prefetch Succeeded`。他の先読みの行は無い。
    - (b) `deliveredBytes` 1,245,188・5,393,110 が transport.json の和と一致。
    - (c) 境 0..21 に `Request` 0。
    - (d) `InGameSession`・`Spring_Cell_0_4` が Stable。
    - (e) [22]・[23] が `Succeeded`・`deliveredBytes=0`、単位の和集合は `InGameScene`・`Season_Spring`、段の欄は全て値あり。
    - (f) 0/0/0。
    - (g) identity が `20261207T160632933Z-3a06a45c….u.Season_Spring`。
    - (h) cache の listing は空。
    - 先読みの待ちは `timedOut=false`。
- 構造（§2.7 の構造の行）:
  - 発見 C 1 巡目（`289d2c99`）は、AC-O2、D-1〜D-10（revision 1）の形、M-2 :52・M-5 :225・:228・M-7 :54・:64・M-10 :57・:98・:121・M-12（構造）を記録した。最終 head までの差分は、これらの code と test の行に届かない（上の hunk の範囲）。
  - 修正差分のレビュー 2 巡目は、DR-2 の修正（:423-424 の当時の行）と M-24 :648・M-25 :682 を記録した。3 巡目（`ff04ee25..5da6ded9`）は、revision 2 の照合の項目と M-26・27・28・29・31・32・33 の殺す assert を記録した。この 3 つの記録で §2.7 の構造の行の各項目が揃う。
  - 判断担当が head で流し直した物:
    - AC-O2 の検索: `StartPrefetch(` の呼び手は `AbstractApplicationInitializer.cs` :513、供給の口の呼び手は `ContentUnitStartup.cs` :399 の各 1 か所。供給の口の定義は remarks の追加で :171 → :179 に動いた。
    - 論理の取得順は `ContentUnitSupply` の instance の field（:78-79）だけに持ち、渡すのは要求の組の取得（:419・:423）だけ。先読みの仕事は `evict: false`・順の列なし。明示の `Evict`（`ContentCacheStore.cs` :187）と単位の写しの確保（`ContentCacheStore.Units.cs` :40・:115）は列を渡さない。
    - 番号は `result.Units` の単位ごとに付ける（:430-435）。組に 1 つの番号を付ける形は無い。
    - `installedUtc` を書くのは新しい install（`ContentInstaller.cs` :80）だけ（M-29 の構造）。
    - `ContentEvictionPolicy` は field を持たない。順を持つ entry は `Rank` が先の鍵なので、時計を読まない（時計は順を持たない entry だけを並べる）。
- 機械検査（`5da6ded9` の worktree）: `contract-audit` exit 0（errors 0・warnings 0、検査 1〜9）。`docs-audit` exit 0（errors 0、warnings 3 件は検査 3 の「§7・§8 が両方埋まっている」の通知。本書と他の 2 つの HANDOFF）。
- 軸ごとの答え（§2.7）:

| 軸 | 答え | 根拠 |
|---|---|---|
| P・F・O（offline） | 成り立つ | §6 の表の全ての小項目に test の完全名がある。最終 head の全回帰でその 38 case が全て `Passed`。判定 C の列の M 20 件は全て名指しの test が `Failed`（M-24〜M-33 の 8 件は最終 head で流した。M-1〜M-22 の 12 件は 1 巡目の run を上の根拠で再利用） |
| E（実機） | 成り立つ | 1 巡目の case E の記録が AC-E1 (a)〜(h) を全て満たす（照合 script は C-1〜C-6 で 6/6 の後に原記録へ）。最終 head への再利用の根拠と前提（空の cache、予算 10 GiB、追い出しなし）は上 |
| 構造 | 成り立つ | 発見 C 1 巡目と修正差分のレビュー 2・3 巡目の記録が各項目を満たし、各 M の殺す assert の完全名と行がある。判断担当が head で主な項目を流し直し、記録と一致 |
| 機械検査 | 成り立つ | `contract-audit`・`docs-audit` とも exit 0・errors 0 |

- DR-3 への異議: なし。理由:
  - (1) 凍結した (v) の手順は、`SceneU3` の成功で `u3` が登録されて保護に入った後に、`group` の取り直しの確保が `pair` を消すしかない。そのため最後の `SceneU2` が `pair` を消す期待はどの実装でも満たせない（判断担当も式を辿って確かめた）。合否を分けない。
  - (2) 差し替えた手順が実装に求める事は、どれも D-10 の revision 2 が既に定める性質である。検証で落とした `u4` は `Acquired` なので順を持つ。前からある `pair` は順を持たず、session の entry より先に回収される。取り直した `group` は新しい番号を持つ。test は予算の両側の前提を各段で assert している（:174-186）。
  - (3) `u4` の payload の数値の条件は、test の組み立ての手段の文である。実際の payload は 511 bytes で、文言の「小さい 2 つの和より小さい」を満たさない。それでも AC-F8 の両側の前提（directory の大きさで、どの 1 つを消しても収まらず、どの 2 つを消せば収まる）は test が assert しており（:252-253）、製品の実装の合否を変えない。
  - (4) M-33 の 2 か所の patch: 掃除（:447）が回収した単位の番号を消すので、「上書きしない」だけでは取り直しの時に残る番号が無く、振る舞いが変わらない。2 か所で初めて文の誤りになる。
  - 以上から、GO になる実装の集合は凍結文の全体に照らした集合から変わらない。
- 取り直しの範囲（flow.md の「取り直し」）: 最終 head で (a) 全回帰と (b) 8 件の M を取り直した。1 巡目の case E と M 12 件は上の根拠で再利用した。この範囲は §0・§5 の指定のとおり。
- 判定しない観測（Phase D で報告。1 巡目の記録の値で、対象 head は `289d2c99`）: 初回 Scene → 2 つ目の先読みは約 2.86 秒、開始の操作 → 季節に入る要求の組の log は約 2.94 秒、`Spring_Cell_0_4` の Stable は約 4.54 秒以内。この case は先読みが済んでから操作するので、普段の Play で何秒縮むかと、直後に操作した時に遅くならないかは示さない。
- 残存リスク（担当の記録）:
  - M の検査は、patch の 1 つの形が名指しの test で落ちる事を示すだけ。M-28 は文の前半の形（前からあった単位にも順を付ける）だけを流した。後半の形（session の entry を前からある entry より前に置く）は流していない（(iii) の :125 で落ちると code の上で読んだ）。M-20 の「`MakeRoom` が引数を無視する」形も流していない（1 巡目と同じ）。
  - M-1〜M-22 の 12 件と case E は `289d2c99` の run の再利用。M-22 は patch が最終 head に当たらず、code の経路で有効と読んだ。
  - scripts-1 の fetch が `unconfirmed` を返した（ZIP の hash は期待と一致）。
  - 回収の列の削除が lease で拒まれた時の量は test していない（I2 の非-2。保証の外）。


### 判定 C 3 巡目（対象 head `5da6ded9`、引き継いだ commit `563da7f7`、2026-12-08）

- 担当: 実行担当と判断担当を別の session にした。判断担当は Claude Opus 5.5 の新しい session（B・動作確認・発見 C・独立レビュー・修正差分のレビュー・1〜2 巡目の判定・証拠の監査と同じ系列。`独立性制約あり`。共通の盲点がありうる）。発見 C・独立レビュー・修正差分のレビュー・証拠の監査の会話は渡されていない。判断担当は Unity を実行していない。範囲は §8 の証拠の監査 2 巡目の「進行役の決定」（EA2-1）。
- 開始の照合: HEAD `563da7f7`（渡された SHA と一致）、作業 tree は clean、branch `claude/content-unit-prefetch`。`5da6ded9` は HEAD の祖先で、差は HANDOFF だけ。PR #250 の状態ブロックの `引き継ぐ commit` は `563da7f7`、implementation base / head は `92964fd6` / `5da6ded9`。
  - 記録の不備（非阻害）: §0 の implementation head 欄は `5da6ded9` の後の記録 commit（`9b55106e`・`a389d133`・`563da7f7`）でも句「この票を含む commit」のまま。phases-and-handoff.md「引継ぎ票」の規則では、HANDOFF だけの commit で欄が句なら停止に当たる。判断担当は、起動指示と状態ブロックが implementation head `5da6ded9` を実値で渡し、祖先と差分の照合が通るので、implementation head は特定できると読んで進めた。進行役は次の記録 commit で欄を `5da6ded9e6b704bdc6e70805b8aad8649aeec1a5` にする。
- 結論: **GO**。全ての軸（P・F・O・E・構造・機械検査）が「成り立つ」。戻り先なし。EA2-1（最終 head の M の 12 件の欠落）は解消した。DR-3 への異議なし（DR-1・DR-2 への異議もなし）。
- 証拠:
  - 3 巡目の実行担当の bundle 3（177 file、ローカル固定済み（未昇格）。取得案内 `content-unit-prefetch-judgement-c-run-3`、task `content-unit-prefetch-r2`）。判断担当は fetch（status passed）し、`files-index.tsv`（行末の CR を除いて読んだ）の 175 file の hash と bytes を照合して不一致 0、欠け 0、余分な file 0。
  - 2 巡目の判断担当の照合 script と結果（取得案内 `content-unit-prefetch-judgement-c-scripts-2`）。fetch（status passed）。1 巡目の 15 run の結果（`round1-isolated.txt`）を突き合わせに使った。
  - 判断担当の照合 script・出力・この結果の全文: ローカル固定済み（未昇格。取得案内 `content-unit-prefetch-judgement-c-scripts-3`、task `content-unit-prefetch-r2`）。 進行役が別 process の fetch で読戻し passed（2026-12-08）。
- (b) M の 12 件（3 巡目。捨てる detached worktree `5da6ded9`）:
  - どの run も `head.txt` が `5da6ded9e6b704bdc6e70805b8aad8649aeec1a5`、unity.log の `error CS` 0、`stall-note.json` なし、XML 1 つ。M の run の `applied.diff` は保存した patch と bytes が同じで、変える file は製品の `ContentUnitSupply.cs` だけ。
  - 判断担当が一時 index（`5da6ded9` を read-tree）で `git apply --cached --check` を流し、12 の patch は全て当たり、1 巡目の M-22 の patch は当たらない事を確かめた。
  - 共用の基準 run（patch なし）: step passed・exit 0、XML `Passed` 12/12（15 run の名指しの TestCase の和）。
  - 名指しの test は §6 の表の行から選ばれ、15 run の全てで XML total 1・`Failed`（root `Failed(Child)`、step failed・exit 1）:
    - M-1: `N.Prefetch_AcquiresEachUnregisteredUnitInIndexOrder_WithoutRegisteringOrWaitingForLoads` が `[Timeout]`（60000 ms）で `Failed`。
    - M-3: `N.ARequestDuringTheFirstPrefetch_RunsNext_AndTheRemainingPrefetchSkipsTheRegisteredUnits` が `[Timeout]` で `Failed`。
    - M-4: `N.PrefetchFailure_StopsFurtherPrefetch_ButNotTheSupplyOrTheRequests("acquire")`・`("verify")` が両方 `[Timeout]` で `Failed`。
    - M-6: `N.Stop_CancelsTheRunningPrefetch_StartsNoMore_AndWritesNoLateLog(2,False)`・`(2,True)` が `Failed`（:286「停止の後に新しい記録が無く、成功の記録は書き換わらない」）。
    - M-7: `N.Prefetch_AcquiresEachUnregisteredUnitInIndexOrder_WithoutRegisteringOrWaitingForLoads` が `[Timeout]` で `Failed`。
    - M-8: `N.EndLogs_AreWrittenOnTheMainThread_InTheRecordedForm` が `Failed`（:547「(c) main thread で書く」、`< False, False, True >`）。
    - M-9: `N.ARequestForTheRunningPrefetchUnit_WaitsForIt_AndAddsItInTheNextBatchWithoutBytes` が `Failed`（:182「合流して登録なしに終わらない」）。
    - M-13: `N.ARequestDuringTheFirstPrefetch_RunsNext_AndTheRemainingPrefetchSkipsTheRegisteredUnits` が `Failed`（:158〜:161 の 1 つの assert の文「(c) 要求が登録した単位の先読みは無く、残りの u2 が走る」）。
    - M-15: `N.Stop_CancelsTheRunningPrefetch_StartsNoMore_AndWritesNoLateLog(3,False)`・`(3,True)` が `Failed`（:297「停止の前に渡した継続は停止の後に書かない」、期待 0・実際 3）。
    - M-18: `N.ARequestDuringTheFirstPrefetch_RunsNext_AndTheRemainingPrefetchSkipsTheRegisteredUnits` が `[Timeout]` で `Failed`。
    - M-20: `N.PrefetchUnderABudget_RemovesNoInstalledContent("budget")` が `Failed`（label `Error`。:404 の `Records.Single()` が `InvalidOperationException: Sequence contains more than one element`。追い出しを許した先読みが `group` の取得に成功して次の仕事へ進み、記録が 1 つでなくなった）。
    - M-22: `N.RequestCapacity_ReclaimsTheUnitsThePrefetchInstalled_BeforeOlderCache(True)` が `Failed`（:461「u2 は installed のまま」、helper :710）。
  - 判断担当は 12 の patch を M の文と照らし、どれも文の誤りを作る形と読んだ。11 件は index 行と `@@` 行を除いて 1 巡目の patch と同じ本文（実行担当の `round1-vs-round3-body-compare.txt`）で、1 巡目と同じ名指しの test が `Failed` だった（2 巡目の判断担当の `round1-isolated.txt`）。
- M-22 の直し（§2.7 の出口。bundle 3 の `b-mpatch/m22-fix/`）が M の意味を保つ事:
  - 直した差分は、revision 2 が同じ呼び出しに足した `acquireOrder:` の引数を残し、`reclaimFirst:` だけを `Array.Empty<string>()` にする。M-22 の文「要求の組が『先に回収する列』を渡さない」は、この 1 つの引数だけを指す。`acquireOrder` も空にすると M-22 にない別の誤り（論理の取得順を渡さない）が混ざるので、残す形が文に忠実。
  - 最終 head の `RunBatchAsync`（:407-450）では、`_acquireOrder` に番号を付けるのは要求の組の取得の後だけ（:430-435）。AC-F6 (b) の test（:425-465）では `SceneU3` がこの Play の最初の要求の組なので、渡す論理の取得順に回収の候補は無く、1 巡目の head と同じく、先に回収する列を空にすると候補は今の規則（`installedUtc` の古い順）になる。前からあった `u2` が先読みの入れた `group` より先に消え、:461 が落ちる。実際の失敗の位置と文もこれと一致する。
- 再利用した証拠（2 巡目、同じ implementation head `5da6ded9`）: 全 EditMode 回帰 1 回、M-24〜M-33 の 8 件、case E（1 巡目の `r20261207-jc1` を最終 head に使う根拠は §7 の判定 C 2 巡目）、構造の記録。`5da6ded9..563da7f7` は HANDOFF だけなので（flow.md「`docs/` と HANDOFF だけの変更は何も取り直さない」）、2 巡目の答えをそのまま使う。判断担当はこれらを読み直していない（§7 の判定 C 2 巡目と、証拠の監査 2 巡目が E の軸・機械検査・revision 2 の AC・M の 8 件を満たすとした記録に依る）。
- 機械検査（判断担当が HEAD `563da7f7` の main checkout で流し直した）: `contract-audit` exit 0（errors 0・warnings 0、検査 1〜9）。`docs-audit` exit 0（errors 0、warnings 3 件は検査 3 の「§7・§8 が両方埋まっている」の通知。本書と他の 2 つの HANDOFF）。
- 軸ごとの答え（§2.7）:

| 軸 | 答え | 根拠 |
|---|---|---|
| P・F・O（offline） | 成り立つ | §6 の表の全ての小項目に test の完全名がある。最終 head の全回帰（2 巡目）でその 38 case が全て `Passed`。判定 C の列の M 20 件は全て最終 head `5da6ded9` の run で名指しの test が `Failed`（M-24〜M-33 の 8 件は 2 巡目、M-1・3・4・6・7・8・9・13・15・18・20・22 の 12 件は 3 巡目。`[Timeout]` による失敗は M-1・M-3・M-4・M-7・M-18）。M-22 は意味を保って直した差分を証拠に入れた |
| E（実機） | 成り立つ | 2 巡目の答えのまま（1 巡目の case E の記録が AC-E1 (a)〜(h) を満たし、照合 script は C-1〜C-6 で 6/6 の後に原記録へ。最終 head への再利用の根拠と前提（空の cache、予算 10 GiB、追い出しなし）は §7 の判定 C 2 巡目）。implementation head は変わっていない |
| 構造 | 成り立つ | 2 巡目の答えのまま（発見 C 1 巡目と修正差分のレビュー 2・3 巡目の記録が各項目を満たし、各 M の殺す assert の完全名と行がある）。implementation head は変わっていない |
| 機械検査 | 成り立つ | `contract-audit`・`docs-audit` とも exit 0・errors 0（HEAD `563da7f7`） |

- DR-3 への異議: なし。3 巡目の証拠（M の 12 件）は AC-F7 (v) に届かず、2 巡目の判断担当が書いた理由を変える事実は無い。
- 取り直しの範囲（flow.md の「取り直し」）: 最終 head で M の 12 件と基準 run を取り直した（§5 の「M の検査（上の列の全て）は取り直す」と、§8 の進行役の決定のとおり）。全回帰・M の 8 件・case E は 2 巡目の証拠で、§5 の取り直しは最終 head で揃った。
- 判定しない観測（後続の入力。§6 の表の「殺す assert の行」との違い。§2.7 の合否は名指しの test の `Failed` で決まり、答えは変わらない）:
  - M-1 は :59・:61・:63、M-3 は :147・:148 と書かれているが、どちらも `[Timeout]` で落ちた。
  - M-20 は :409・:410・:417 と書かれているが、その前の :404 の `Single()` が例外で落ちた（M の誤りが記録の数に出た）。
  - M-13 は :161・:162 と書かれているが、:158 から始まる 1 つの assert の文で落ちた（1 巡目の EA-5 の注記と同じ形）。
- 残存リスク（担当の記録）:
  - M の検査は、patch の 1 つの形が名指しの test で落ちる事を示すだけ。M-20 の「`MakeRoom` が引数を無視する」形と、M-22 の「`MakeRoom` が今の規則の候補を先に消す」形は流していない。M-28 の後半の形も流していない（2 巡目と同じ）。
  - M-22 の直した patch は、AC-F6 (b) の test の時点で論理の取得順に回収の候補が無いので、1 巡目の patch と同じ候補の並びを作る。論理の取得順が候補を持つ場面の M-22 は、この test では観測しない。
  - E・構造・全回帰・M の 8 件は 2 巡目の答えの再利用で、判断担当は原記録を読み直していない。
  - §0 の implementation head 欄の句（上の開始の照合）。

## 8. Phase C'

- 独立レビュー: 完了（1 巡目）。証拠の監査: 完了（1 巡目）。

### 独立レビュー 1 巡目（対象 head `289d2c99`、2026-12-07）

- 担当: Claude Opus 5.5 の新しい session（B と同じ系列。`独立性制約あり`。共通の盲点がありうる）。入力は blind bundle だけ（凍結した計画、§6、base..head の完全 diff（`docs/handoff/` を除く）、head の機械検査の出力、B の T1 の最後の run、規則の写し。取得案内は owner の手元の置き場の `content-unit-prefetch-independent-review-1`）と、head の detached worktree。PR・可変な HANDOFF・発見 C の所見は渡していない。発見 C と同じ時期に、互いの所見を渡さずに行った。
- 結果: 阻害の指摘なし。
  - F-1（major、読み方の確定が要る）: AC の括弧書きの単位名と索引の順の食い違い → §7 の DR-1 で確定した。
  - F-2（minor、後続の入力）: B の T1 の `step.json` に head・tree の識別が無く、run の終わりが head の commit より前（cwd は main checkout）。判定 C の全回帰が head で走るので合否に効かない。
  - F-3（minor、後続の入力）: `ContentUnitSupplyRecords.cs` :128 が `failure=` の後に例外の文を加工せずに付ける。改行を含む失敗文だと 1 行の形が崩れる（`Failed` の行だけ。改行を含む理由を作る所は見つかっていない）。
  - F-4（minor、後続の入力）: AC-P3 の要求を loader でなく `EnsureRegisteredAsync("u1")` で出している（§6 の B 適応 2）。loader は同じ口を呼び、AC-P2・F1・F5・F6 が loader の経路で通る。
  - F-5（後続の入力、S4-4d・S4-3c-2）: 先読みの失敗は一時的な transaction の `Busy` でもその Play の残りの先読みを止める（D-4 の設計どおり。case E では当たりにくく、当たれば「成り立たない」の向きに出る）。
- 残存リスク（担当の記録）: 実機の単位の順と Title の時点の要求 0 は判定 C の case E が観測する。`MakeRoom` で回収の列の単位の削除が lease で拒まれた時の量は推論だけで test していない。先読みの I/O の遊びへの負荷は AC の外。
- 発見 C と独立レビューの突き合わせ（両方を記録した後）: 阻害の指摘はどちらも 0。索引の順の食い違いを独立に同じく挙げた（DR-1）。独立レビューの F-2〜F-5 は発見 C に無く、発見 C の N-2・N-3 は独立レビューに無い。どれも阻害ではない。

### 証拠の監査 1 巡目（対象 head `289d2c99`、2026-12-08）

- 担当: Claude Opus 5.5 の新しい session（実装・判定・独立レビューと同じ系列。`独立性制約あり`。共通の盲点がありうる）。実装にも判定にも関わっていない。PR・可変な HANDOFF・発見 C と判定 C の所見と結論は渡していない。Unity は実行していない。
- 入力:
  - blind packet（凍結した計画、§6、完全 diff（`docs/handoff/` を除く）、T0・T1、C' 用決定記録 版 1（F-1 への決定だけ）、規則の写し。取得案内 `content-unit-prefetch-evidence-audit-1`）。
  - 判定 C の実行の bundle から HANDOFF の写しだけを除いた blind 版（取得案内 `content-unit-prefetch-judgement-c-run-1-blind`。除いた写しが §7・§8 の所見を含むので、実行担当に作り直させた。他の file は同じ bytes）。
  - head の detached worktree。
  - 監査担当の照合 script と結果の全文は、ローカル固定済み（未昇格。`content-unit-prefetch-evidence-audit-1-result`）。
- 結果: 阻害の指摘なし。証拠は凍結条件を満たす。
  - 成り立つ: P・F・O、E、機械検査、M の検査 12 件。
  - 構造の軸は blind 入力の外（発見 C の記録で判定 C が答える物）なので、答えていない。
  - 自分の照合 script を C-1〜C-6 で期待どおりに通した後、原記録で AC-E1 (a)〜(h) を満たした。
  - packet と bundle は fetch の sha256 と 293 file の hash で照合し、不一致 0。
  - C' 用決定記録（F-1）への異議なし。
- 指摘（全て minor、後続の入力）:
  - EA-1: M の run の `applied.diff` が cp932 で読まれて化けた（当てた patch の bytes は `git apply` のとおりで、答えは変わらない）。
  - EA-2: (a) の全回帰の `step.json` に対象 head の機械の記録が無い。
  - EA-3: driver の `e3.recorderStart` は件数なのに、名前が境の index に見える。
  - EA-4: driver の `e2.timing` 等の時刻が地域の書式で秒の精度に落ちる。
  - EA-5: §6 の表の「M-4 を殺す assert :229・:247」には実際は届かず、log の待ちの `[Timeout]` で落ちる。M-13 は `Failed` でなく余分な `Succeeded` の記録を (c) が殺す。
- 残存リスク（担当の記録）:
  - 失敗の経路の証拠は offline の test だけ。
  - E1 の batch の終了 stall を driver.jsonl は `forced=false` と書く（note で補う）。
  - 直後に操作した時の待ちは示さない。
- 判定しない観測:
  - 初回 Scene → 2 つ目の先読み: 2.856 秒。
  - 開始の操作 → `Spring_Cell_0_4` の Stable の probe: 4.54 秒以内。
  - 季節に入る要求の組の所要は 568 ms と 2018 ms。`acquireMs` は 421・1361、`verifyMs` は 128・645 で、D-2 の予測どおり 0 でない。

### 証拠の監査 2 巡目（対象 head `5da6ded9`、2026-12-08）

- 担当: Claude Opus 5.5 の新しい session（実装・判定・独立レビューと同じ系列。`独立性制約あり`。共通の盲点がありうる）。実装にも判定にも関わっていない。PR・HANDOFF・発見 C と判定 C の所見と結論は渡していない。Unity は実行していない。
- 入力:
  - blind packet（凍結した計画 revision 2 の §0〜§5、§6 の 1〜3 巡目、完全 diff と修正差分 `289d2c99..5da6ded9`（`docs/handoff/` を除く）、T0・T1、C' 用決定記録 版 1（F-1）・版 2（EA-1〜EA-5）、規則の写し。取得案内 `content-unit-prefetch-evidence-audit-2`）。
  - 判定 C 2 巡目の実行の bundle と、1 巡目の実行の bundle の blind 版。どちらも task `content-unit-prefetch` の catalog の上限で fetch できなくなったので、進行役が元の source（hash を照合して一致）から task `content-unit-prefetch-r2` に stage し直した（取得案内 `content-unit-prefetch-judgement-c-run-2-r2`・`content-unit-prefetch-judgement-c-run-1-blind-r2`）。
  - head の detached worktree。
  - 監査担当の照合 script と結果の全文は、ローカル固定済み（未昇格。`content-unit-prefetch-evidence-audit-2-result`、task `content-unit-prefetch-r2`）。
- 結果: **阻害の指摘 1 件（EA2-1）。** E の軸・機械検査・revision 2 の AC・最終 head で流した M の 8 件は凍結条件を満たす。P・F・O の軸は EA2-1 で「分からない」（NO-GO）。戻り先は判定 C（B へは戻さない）。構造の軸は blind 入力の外なので答えていない。
  - 前巡の指摘の扱い: F-1 は 3 巡目の test も索引の順で読む。EA-1 は 2 巡目の patch・applied.diff が妥当な UTF-8 で一致。EA-2 は 2 巡目も同じ状態（答えに効かない）。EA-3・EA-4 は修正差分が `tools`・SampleGame・Bootstrap を変えない。EA-5 の注記は直っている。決定記録への異議なし。
  - case E の再利用: 修正差分は driver・probe・SampleGame・起動の配線を変えず、製品の変更（要求の組の後の記録と論理の取得順、`Select` の順、`failure=` の改行）は case E の観測に届かない。空の cache・予算 10 GiB・取る bytes 約 6.6 MB で追い出しに入らない。自分の照合 script を C-1〜C-6 で期待どおりに通した後、原記録 `r20261207-jc1` で AC-E1 (a)〜(h) を満たした。
  - AC-F7 (v): 凍結本文の手順は固定の予算では両立しない事を不等式で確かめ、替えた手順が同じ性質と予算の規則を保つと読んだ（DR-3 は入力に無かった）。
- 指摘:
  - EA2-1（blocker、必須証拠の欠落）: 凍結版 §5 は「revision 2 の head でも、全 EditMode 回帰と M の検査（上の列の全て）は取り直す」と定め、§2.7 は「M の検査を流していない」を「分からない」とする。1 巡目の M の 12 件（M-1・3・4・6・7・8・9・13・15・18・20・22）は最終 head で流していない。M-22 の patch は最終 head に当たらない。
  - EA2-2（minor、記録）: AC-F7 (v) の手順の替えの読み方を確定する決定記録が C' の入力に無い。
  - EA2-3（minor、後続の入力）: AC-F8 の「`u1` の取得は始まらない」を test は組の記録の合計（`0:0`）で確かめ、単位ごとの状態では見ていない。始まって失敗しても投機中に残るので答えは同じ。
- 残存リスク（担当の記録）: I2 の非-1〜非-4 は保証の外。M-33 の 1 か所の形は比べ方の範囲で等価な変異。case E の再利用は論証に依る。全回帰と case E の log の本文は読んでいない。
- 進行役の決定（2026-12-08）:
  - EA2-1 を採る。凍結条件は §5 の取り直しの文で、§0 の票（判定 C 2 巡目の判断担当が 1 巡目の M の 12 件を有効か判断して使う）と、それに従った進行役の起動指示は §5 より狭かった。票の誤りなので、凍結条件は変えない。
  - 戻り先は判定 C。判定 C 3 巡目として、実行担当が最終 head の捨てる worktree で基準 run と M の 12 件を流し（M-22 は意味を保って最終 head に当たる形に直し、直した差分を証拠に入れる。§2.7 の出口）、判断担当が P・F・O の軸を答え直す。全回帰・M の 8 件・case E は 2 巡目の証拠を使う（§5 の取り直しは最終 head で満たされている）。その後、証拠の監査 3 巡目が EA2-1 の解消と新しい run を見る。
  - EA2-2: §7 の DR-3 が AC-F7 (v) の読み方の決定記録で、C' 用決定記録 版 3 に入れて 3 巡目に渡す。EA2-3: 後続の入力。

### 証拠の監査 3 巡目（対象 head `5da6ded9`、2026-12-08）

- 担当: Claude Opus 5.5 の新しい session（実装・判定・独立レビュー・1〜2 巡目の監査と同じ系列。`独立性制約あり`。共通の盲点がありうる）。PR・HANDOFF・発見 C と判定 C の所見と結論は渡していない。Unity は実行していない。
- 入力: 2 巡目の blind packet に C' 用決定記録 版 3（EA2-1〜EA2-3。EA2-2 への答えとして DR-3 の本文）と 3 巡目の指示を足した packet（取得案内 `content-unit-prefetch-evidence-audit-3`）、判定 C 3 巡目・2 巡目の実行の bundle、1 巡目の実行の bundle の blind 版（`content-unit-prefetch-judgement-c-run-3`・`-run-2-r2`・`-run-1-blind-r2`）、head の detached worktree。4 つとも fetch は passed、`files-index.tsv` の全件（175・110・293 file）を照合して不一致 0。照合 script は作っていない（読み取りだけ）ので、結果の bundle は無い。
- 結果: **阻害の指摘なし。証拠は凍結条件を満たす。** 戻り先なし。
  - EA2-1: 解消。12 件は最終 head `5da6ded9` で取り直され（各 run の `head.txt`）、基準 run は 12/12 `Passed`、M の 15 run は全て total 1・failed 1、compile error 0、強制の停止なし。M-22 の直しは `reclaimFirst` だけを空にし `acquireOrder` を残す形で、M の文の意味を保つ（対象の test では最初の要求の時に順の列が空）。他の 11 件は 1 巡目の patch と本文が同じ。
  - EA2-2: DR-3 に異議なし。凍結した (v) の手順はどの実装でも組めない事を式で確かめ、差し替えた手順が M-33 を区別し、求める事が D-10 の revision 2（保-5、(iii)）の範囲で、GO になる実装の集合を変えないと読んだ。M-33 の 2 か所は M の意味を作るのに要る。
  - EA2-3: 後続に送る決定に異議なし。
  - 軸: P・F・O は成り立つ（全回帰 failed 0、名指しの 38 件 `Passed`、M の 20 件は全て最終 head で名指しの test が `Failed`）。E と機械検査は 2 巡目の答えのまま成り立つ（新しい疑義なし）。構造は C' の範囲外。
- 指摘:
  - EA3-1（minor、後続の入力）: §6 の表の「殺す assert の行」が、M-1・M-3（実際は `[Timeout]`）と M-20（実際は :404 の `Single()` の例外で label は Error）で実際の落ち方と合わない（1 巡目から同じ。EA-5 と同じ種類の表の記述のずれ。答えは変わらない）。
- 残存リスク（担当の記録）: case E は head `289d2c99` の証拠で、追い出しに入らない前提は凍結文と code の読みで確かめただけ。`[Timeout]` で落ちる型の M は待ちが終わらない事で殺される。M-20・M-22 の「または」の側の形は当てていない。全回帰の step は Inconclusive で `failed`。

## 9. Phase D

### 外部レビューの経過（PR #250 のコメント。owner が回した）

- Phase D 外部レビュー（implementation `289d2c99`）: 大筋はマージ可能。P1 を 1 件（要求で取得済みになった単位が、組の失敗の後も先読みの物として優先回収される。I2 の反例）。採って B の 2 巡目で直した（§7 の DR-2）。
- 外部計画レビュー（revision 2、`7b331dc0`）: B' のセッション内補正を支持し、Q1（比べ方の仮定の範囲）と Q2（論理の取得順の最小案）を推奨した。owner が決めて revision 2 を凍結した（§2.9・§5.1）。
- 外部レビュー（revision 2 implementation `5da6ded9`、判定 C の記録 `a389d133`）: 新たな阻害なし。R2-1 は解消、`Rank` と tie-break、I2 の保-1〜保-6 / 非-1〜非-4 の整理、DR-3 を支持した。M の 12 件と case E の再利用は基本的に支持し、M-22 は再実行した証拠と区別して監査で判断するよう求めた（判定 C 3 巡目で最終 head で流した。§7・§8）。Phase D で記録する 3 点: (1) S4-3c-2 への移送を program の本文に反映し、恒久の文書に I2 の限定した保証と保証の外を残す、(2) 最終 head で実行した証拠と再利用した証拠を区別する、(3) 全回帰の step の `failed`・exit 1 を通常の完全成功と混同しない、catalog の上限は Artifact Storage の運用課題として扱う。どれも下の harvest に入れた。
- 外部レビューは静的に code と記録を読んだ物で、Unity の再実行と bundle の直接の監査はしておらず、証拠の監査の代わりではない（レビュー自身がそう書いた）。

### C と C' の突き合わせ

- 判定 C（1〜3 巡目）は最後に全ての軸が GO、証拠の監査（1〜3 巡目）は最後に阻害なし。突き合わせて食い違う答えは無い。
- 証拠の監査 2 巡目の EA2-1（最終 head の M の 12 件の欠落）は、判定 C 2 巡目が §0 の票（1 巡目の 12 件を使う）に従った結果で、凍結版 §5 の取り直しの文に反した。判定 C 3 巡目で最終 head で流して閉じた（§8）。票の誤りは進行役のもので、凍結条件は変えていない。
- 最終 head で実行した証拠: 全 EditMode 回帰、M の 20 件、機械検査。再利用した証拠: 実機の case E（head `289d2c99`。§5 が取り直さないと定め、判定 C と証拠の監査が観測に届かない差と読んだ）。
- 全回帰は XML の failed 0・root `Passed` で、`step.json` は既知の Inconclusive（VFX 25 件）で `failed`・exit 1。既知の受容による GO で、通常の完全成功ではない。

### Evidence の保存・引渡し確認（2026-12-08）

- task `content-unit-prefetch-r2`（ローカル固定、未昇格）: 判定 C 3 巡目の実行の bundle（証拠の監査 3 巡目が別 session で fetch、175 file の hash を照合）、判定 C 2 巡目の実行の bundle の stage し直し（証拠の監査 2・3 巡目が fetch、110 file）、判定 C 1 巡目の実行の bundle の blind 版の stage し直し（同じく、293 file）、判定 C 2・3 巡目の判断担当の照合 script（進行役が別 process の fetch で `passed`）、証拠の監査 2・3 巡目の blind packet（監査担当が fetch）、証拠の監査 2 巡目の照合 script と結果（監査担当が別 process の fetch で `passed`）。状態: **確認済み**。
- task `content-unit-prefetch`（ローカル固定、未昇格）: 判定 C 1 巡目の実行の bundle・照合 script、独立レビュー 1 巡目の blind 入力、証拠の監査 1 巡目の packet・判定の bundle の blind 版・照合 script、判定 C 2 巡目の実行の bundle。1 巡目の時点でどれも別 session の fetch と hash の照合を確かめた（§7・§8）。**今は fetch が `unconfirmed` で通らない。** task の catalog が 1 MiB の上限に達したため（2026-12-08、進行役が証拠の監査 1 巡目の packet の fetch で確かめた）。判定に使う中身は、元の source から task `content-unit-prefetch-r2` に stage し直した 2 つ（判定 C 1 巡目の blind 版、2 巡目の bundle）で取れる。1 巡目の HANDOFF の写しを含む元の bundle・1 巡目の照合 script・独立レビュー 1 巡目・証拠の監査 1 巡目の入力は、元の source（進行役の手元）が残る間だけ読める。状態: **引渡し未完了**（Storage の上限による。[Artifact Storage program](BUILD_SYSTEM_ARTIFACT_STORAGE_PROGRAM.md) の「Evidence task catalogの上限」）。
- 取得案内は owner の手元の取得案内の置き場（git 管理外）にある。
- 未保存分: B の T1 と動作確認の run（main checkout の ignore される `TestResults/` と外部 root）は判定の入力にしていないので保存しない（B 3 巡目の T1 は証拠の監査 2・3 巡目の blind packet に写した）。発見 C・修正差分のレビュー・外部レビューの全文は git 履歴と PR #250 のコメント。
- 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い。保持は Storage の条件（task の終了 + 30 日）。
- Evidence の日次清掃 job: `evidence schedule status` は `passed`。job の最後の run（2026-12-07T18:03Z）は `partial`・blocked 18（この task の上限と他の task を含む。中身は分けて見ていない）。

### harvest（2026-12-08）

- 13 章「単位に分けた revision の登録」の「単位の追加」: 供給の項に「先読み」（始める所、対象と順、検証と失敗、cache を消さない、要求の確保の回収の順と論理の取得順、先読みが要求を悪くしない範囲（保-1〜保-6）、保証しないこと（非-1〜非-4 と同時の別 session・停止の後の file lock の窓））を足し、「観測と検証用の口」に記録の欄・段の所要・log の 1 行の形を足した。「登録した directory の供給元」の「先読みは無い」を直した。
- 04 章 §4.7「単位に分けた revision の起動の設定」: 起動の後の先読みの開始（初回 Scene の後に `StartPrefetch` を 1 回、投げない、上書きのある起動では残りの単位だけ）を足した。
- `CONTENT_DIRECTORY_BUILD_FACTS.md`: 節「起動の後に単位を先読みする（Editor、6000.6.9f1）」と冒頭の範囲の 1 文。再利用した head と最終 head の差、先読みが済んでから操作した case である事、短縮の率を言わない事を書いた。
- program: §8 の S4-4b-6 の行を完了に、「S4-4b-3 から移送した入力」「S4-4b-4 から移送した入力」「S4-4b-5 から移送した入力」の S4-4b-6 の項を閉じ、§5.3 に「起動の後の単位の先読みの実証」、「S4-4b-6 から移送した入力」（S4-3c-2 の (1)〜(5)、S4-4b-10・S4-4b-11・S4-4d・S4-3b-2・S4-5、判定 C と証拠の運用の (1)〜(7)）、§9.1 の利用者表の S4-4b-6 の行、U11 の (bb) を足した。
- driver `tools/s44b6-samplegame-prefetch.ps1` の HANDOFF の参照は、削除の commit で harvest の commit の HANDOFF を指す形に直す（S4-4b-5 の driver と同じ）。
- 対応不要で閉じた物: N-1〜N-4（修正差分のレビュー 3 巡目。§7 で閉じたか、DR-3 に入れた）、EA2-2（DR-3）。

### マージの判断

- owner（2026-12-08、会話）:「blockerなければphaseDやっといて」。証拠の監査 3 巡目は阻害なし、最終の外部レビューも阻害なし。本書の削除・push・PR の操作・マージ・task の終了・依頼範囲の後始末は進行役が行う。
