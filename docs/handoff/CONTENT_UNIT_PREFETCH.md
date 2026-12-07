# 要求の前に単位を cache へ取る先読み — S4-4b-6

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-6。HANDOFF 名は着手の時に決めると program にあり、本書で `CONTENT_UNIT_PREFETCH` に決めた）
- status: `Phase C`（2 巡目。Phase B 2 巡目の限定修正が済み（§6 の「2 巡目」）、次は修正差分のレビュー。差し戻しの理由は §7 の DR-2）
- branch: `claude/content-unit-prefetch`（`develop` の `92964fd6` から切った。PR の base は `develop`）
- implementation base commit: `92964fd6`（`develop`、2026-12-07。S4-4b-5 のマージの後）
- implementation head commit: この票を含む commit
- A3 凍結記録: 承認者 owner（root）、2026-12-07、対象 Phase A revision 1（A3 統合案に外部計画レビュー 1〜3 巡目の指摘を反映し、照合の試行の読み方を閉じた本文。§5.1）。根拠: 外部計画レビュー 3 巡目（`ce4decbe` の確認）が阻害なしで凍結を推奨し、owner が会話で「凍結しよ」と承認した。
- risk: `high`（program の行は `normal`。A1 が上げた。理由は §2.3 の D-8）
- owner: root（依頼者）
- created: 2026-12-07
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「単位に分けた revision の登録」の「単位の追加」（先読みと記録）、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7（起動の後の先読みの開始）、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（先読みのある Play の待ちの内訳）、program §5.3 と §8 の S4-4b-6 の行
- Phase A snapshot の取得案内・状態: 不要（A3 の時点に機械向けの期待値 file・合成 fixture の file・script は無い。判定 C の照合 script は「判定 C の offline 実行」で、A3 で凍結するのは §5 の合成の場合 C-1〜C-6 の条件と期待する答え（本文）だけ。判定 C はその本文から合成の record を作って script を一度通してから原記録へ当てる）
- Phase B result snapshot の取得案内・状態: 未生成（B は stage を使わず、実装は commit で固定した。T1 の生の結果は B の手元の `TestResults` にあり、判定の証拠にはしない。2 巡目も同じ）
- evidence bundle の取得案内・状態: 判定 C 1 巡目の実行の bundle と判断担当の照合 script はローカル固定済み（未昇格。owner の手元の取得案内の置き場、`content-unit-prefetch-judgement-c-run-1`・`content-unit-prefetch-judgement-c-scripts-1`）
- C' blind bundle の取得案内・状態: 独立レビュー 1 巡目の blind 入力はローカル固定済み（未昇格。owner の手元の取得案内の置き場、`content-unit-prefetch-independent-review-1`）。証拠の監査 1 巡目の blind packet と判定の bundle の blind 版、監査担当の照合 script はローカル固定済み（未昇格。同じ置き場、`content-unit-prefetch-evidence-audit-1`・`content-unit-prefetch-judgement-c-run-1-blind`・`content-unit-prefetch-evidence-audit-1-result`）
- 引継ぎ票:
  - **次の Phase・役割:** 修正差分のレビュー → 判定 C 2 巡目 → 証拠の監査 2 巡目。
    - Phase B 2 巡目（限定修正）は済んだ（§6 の「2 巡目」。実装と票を 1 つの commit で切った）。修正差分は 1 巡目の head `289d2c99`..この票を含む commit（`docs/handoff/` を除く）。
    - 1 巡目は証拠の監査まで完了した（§6〜§8）。
    - Phase D の外部レビュー（owner、2026-12-07）が I2 の反例 P1 を挙げたので、B へ戻した（§7 の DR-2）。
    - 進行役が担当を起こして回し、各 Phase の記録を本書と PR に残す。進行役の手順は 2 から、下の「2 巡目の範囲」で回す。
  - **2 巡目の範囲（DR-2。凍結条件は変えない）:**
    - **B の修正 (1) P1:**
      - 要求の組が終わった時（成功・失敗・停止のどれでも）、取得が `Acquired`・`AlreadyInstalled` まで進んだ単位を、先読みの記録（`_speculative`）から外す。
      - 取得に着いていない単位は外さない。
      - 取得・登録・lease の責務は変えない。
    - **B の修正 (2) test:** I2 を確かめる対照の test を 1 件（TestCase は先読みなし・ありの 2 つ）足す。中身は DR-2 の順序。
    - **B の修正 (3) F-3:** `failure=` の欄が改行を含んでも、log が 1 行のままにする（形は B が決め、§6 に書く）。
    - **B の修正 (4) N-3:** 停止の時機の remarks を 1 行足す。
    - **B の修正 (5) EA-5:** §6 の対応表の M-4・M-13 の行に、実際に殺す所の注記を足す。
    - **B の記録:** §6 に「2 巡目」の小節を足す（変更、AC・M との対応、T0・T1）。
    - **T1:** `ContentUnitPrefetchTests` と、AC-F3 の 3 class（`ContentUnitDemandTests`・`ContentUnitStartupInstallTests`・`ContentUnitOverlayStartupTests`）。
    - **動作確認・case E:** 取り直さない。修正は要求の組の失敗の後と log の失敗の行だけを変え、case E が観測する成功の経路は変わらない。判定 C・証拠の監査は 1 巡目の case E の証拠を使う。この判断に異議があれば、根拠とともに書く。
    - **修正差分のレビュー:** 指摘した外部レビューは起こせないので、新しい担当が修正差分（1 巡目の head..2 巡目の head）だけを読む。
    - **判定 C 2 巡目:**
      - (a) 2 巡目の head での全 EditMode 回帰 1 回。
      - (b) 捨てる worktree での基準 run と、M-24・M-25 の patch の run（1 件ずつの run で）。
      - (c) は無し。
      - 判断担当は、1 巡目の bundle の case E と M の 12 件を、2 巡目の head に対して有効か判断して使う。
    - **証拠の監査 2 巡目:** 修正差分、2 巡目の証拠、1 巡目の blind 版の bundle で行う。
    - **後続の入力:** EA-1〜EA-4・F-2・F-5 は、このスライスで直さない（§7 の DR-2）。
  - **引き継ぐ commit:** この票を含む commit（Phase B 2 巡目の実装と票の commit。SHA は PR #250 の状態ブロックの `引き継ぐ commit` 行と起動指示で渡す）。implementation base は `92964fd6`。implementation head は §0 の欄（この commit 自身。次の記録 commit は欄に SHA を書く）。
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
  - **I3 止めたらその Play の物を残さない。** 先読みの仕事が走っている・始まる前に Play を止める・session を閉じると、worker は終わり、取得の lease は返り、半端な install は公開されず、以後の先読みの仕事は始まらず、Play の後に全ての単位の削除の lease が取れ、停止の後に先読みの log は書かれない（次の Play の記録器に入らない）。
    - 崩しうる経路: 先読みの取得に供給の停止の token を渡さない。worker が停止の後に次の先読みの仕事を始める。先読みの仕事の lease の返却を成功の経路で忘れる。停止の前に渡した log の継続が停止の後・次の Play で走って書く。
    - 探索した境界: `ContentUnitSupply.Stop`（:140-172）、`RunAsync`（:205-229）、`RunBatchAsync` の lease の返却（:265-305）、session の停止の経路は呼び出しだけ。
    - このスライスで変えないこと: 停止の後の取消が installer に届くまでの transaction の file lock の窓は、今の要求の組と同じ規則のまま。Domain Reload 無効ですぐ次の Play に入ると、古い worker の install の lock が次の Play の取得を `Busy` にしうる（先読みは取得の時間が長いのでこの窓に当たりやすい。A2-ARCH-09）。測らず、S4-4d の入力にする（§2.8）。
  - **I4 既存の要求の組の振る舞いを変えない。** 要求どうしの合流・組の作り方（祖先だけの要求が先）・取消・lease の持ち主・巻き戻し・停止の規則（`ContentUnitSupply` :14-40 の文書）は今のまま。`Finish` は状態 → 待ち手 → `Done` の順で、投げない。
    - 崩しうる経路: `NextBatch` の選び方を先読みのために書き換える。記録の欄・log を足す時に `Finish` の順を変える、log の渡しが投げて待ち手が終わらない（A2-ARCH-06）。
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
| 構造（AC-O2、D-1〜D-10 の形、M-2・M-5・M-7・M-10・M-12 を殺す assert の所在） | 発見 C の構造レビューの記録が各項目を満たし、各 M について殺す assert の test の完全名と行が書かれている | 違反、または殺す assert が無い | 記録が無い | 判定 C が記録を求める |
| 機械検査 | `contract-audit`・`docs-audit` が通る | 違反 | 走っていない | 走らせる |

- **GO:** 全ての軸が「成り立つ」。**NO-GO:** どれかの軸が「成り立たない」か「分からない」。
- 否定の結果の行き先: driver の全ての待ちは timedOut を記録して次の段へ進む（既存の `Wait-Probe` の型）。先読みの行が無い・`Failed`、季節に入る組の `deliveredBytes` が 0 でない、は「成り立たない」で、「分からない」に逃がさない。
- XML が完成していれば、その後の Unity の終了の stall は答えを変えない（[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)）。
- **停止規則:** 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: §7 の DR-1（A3 の後、進行役。単位の順は S1・D-1 の索引の順で読む）

### 2.8 ここでは答えない問いと所有する後続

- 単位の並列の取得、上書きのある起動の残りの base の単位の待ち（program :436）、走っている先読みの仕事を要求で止める形: **S4-4b-10**（§2.6）。
- 追加の待ちの短縮、先読みでの登録: **S4-4b-11**（§2.6）。
- 先読みの対象を絞る形（host の指定、要求に近い順、予算の優先）: 所有の行なし。D-1 の見直しの条件が起きた時に行を作る（program §10 の U11 に足す）。
- 停止の後の取消が installer に届くまでの file lock の窓と、すぐ次の Play の取得の `Busy`（I3 の「変えないこと」）: **S4-4d**（Content の reset と登録の寿命の行）の入力に足す。
- HTTP の取得元での先読みと実測: **S4-3b-2**。
- Player での単位の起動と先読み: **S4-5**。
- 先読みで埋まる cache の保持と掃除、先読みが他の revision を追い出すこと: **S4-3c-2**。

### 2.9 owner の裁定を待つ項目

なし（D-1〜D-10、risk、分割と program の移し替えは担当が決めた。owner には凍結の時に全体の承認だけを求める）。

### 2.10 本文へ転記した実装制約

- 依存は Game → Framework の一方向。asmdef の参照を足さない（本スライスの変更は `OneStarMaker.Runtime` の中と、その test、SampleGame の Editor の probe・driver に閉じる）。
- 新規・編集する `.cs` の先頭に `#nullable enable`。`record` を使わない。破棄されうる `UnityEngine.Object` に `?.`・`??`・`is null`・`ReferenceEquals` を使わない。
- `ZLogger*` を公開面に出さない（本スライスの log は既存の `Debug.Log` の形に揃える）。
- テストで `Task.Delay`・`Thread.Sleep` を使わない。止める・進めるは取得元の包みと保留点の signal、時計の注入で行う。
- 公開 API を足さない（`StartPrefetch`、先読みの開始の口、記録の欄、時計の引数、追加の待ちの回数の読み口は internal）。
- path は `tools/path-budget.json` の予算に従う。

## 3. 責務マップ

| file | 責務と変更 | 所有者・寿命 | 依存・公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|
| `OneStarMaker/Scripts/Runtime/BuildContent/ContentUnitSupply.cs` | 先読みの開始の口（1 回だけ効く）、worker の仕事の選び方（要求があれば要求の組、無ければ次の先読みの単位を `_sync` の中で選ぶ）、先読みの仕事の実行（取得 → 単位 1 つの検証 → lease の返却）、失敗で以後を始めない、停止で始めない。段の時刻の計測（注入した時計）、記録の欄、終わりの log（D-5 の時機と thread） | session（供給は session に 1 回付く。今と同じ） | 既存の取得・検証の口だけ。internal | `UnitDemandHarness` の offline test | 499 → 約 640。500 行を超える。分割の判断: 先読みの仕事は worker・停止・lease の状態（`_sync` の中の同じ状態）を共有し、先読みの lease は常に worker が持つので既存の (a) の規則だけで足りる。別の型に出すと lease の持ち主の規則が 2 か所に分かれる（I3 の経路が増える）ので分けない。記録の型と log の書式は別 file へ出す（状態を持たない） |
| `OneStarMaker/Scripts/Runtime/BuildContent/ContentUnitSupplyRecords.cs`（新規） | `ContentUnitSupplyBatchRecord`（欄を足す）・`ContentUnitSupplyBatchKind`・状態の enum・log の 1 行の書式 | 型だけ | internal | AC-O1 | 0 → 約 110 |
| `OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectorySession.cs` | 追加の待ちに入った回数の internal の読み口 | session | internal | AC-P1 (f) | 720 → 約 725（既存の超過。読み口 1 つで分割しない） |
| `OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentCacheStore.cs`・`ContentCacheStore.Units.cs` | `MakeRoom` に「追い出さない」と「先に回収する列」の引数（既定は今の振る舞い）。`EnsureCapacityUnsafe`・`WriteRevisionIndex`・`WriteUnitRecords` がそれを受けて渡す。`ContentEvictionPolicy` は変えない（先に回収する列は policy の候補の前に置く） | cache の transaction | internal の引数だけ | AC-F5、既存の cache の test | 454 → 約 462、173 → 約 178 |
| `OneStarMaker/Scripts/Runtime/BuildContent/Distribution/ContentAcquisitionTypes.cs`・`ContentTransportManifest.cs`（`ContentInstallRequest`）・`ContentAcquisition.cs`・`ContentInstaller.cs`・`ContentUnitAcquisition.cs` | 取得の要求と install の要求に internal の「追い出さない」の欄（既定は false）と「先に回収する列」（既定は空）を置き、取得 → install → 容量の確保へ運ぶ。`AcquireLeasedAsync` に internal の引数を足し、索引の写しと単位の記録の写しにも渡す | 取得 | public の面は変えない（internal の欄・引数だけ） | AC-F5、既存の取得の test | 189 → 約 193、ContentTransportManifest は数行、371 → 約 373、186 → 約 187、628 → 約 640（既存の超過。引数の運びだけで分割しない） |
| `OneStarMaker/Scripts/Runtime/Bootstrap/ContentUnitStartup.cs` | `StartPrefetch(ContentDirectorySession)`: 供給があれば先読みの開始の口を呼ぶ。投げない | 起動の配線 | internal | AC-F4、AC-O2 | 400 → 約 415 |
| `OneStarMaker/Scripts/Runtime/Bootstrap/AbstractApplicationInitializer.cs` | 初回 Scene の switch の Editor の case の `LoadEditorFirstSceneAsync` の後に、単位の session の時だけ `StartPrefetch` を 1 回 | 起動 | 変えない | AC-O2（構造）、AC-E1 | 1538 → 約 1542（既存の超過。呼び出しだけで分割しない） |
| `OneStarMaker/Tests/Editor/Build/Units/ContentUnitPrefetchTests.cs`（新規） | AC-P1〜P4・F1・F2・F4・O1 | test | `UnitDemandHarness` | — | 0 → 約 550 |
| `OneStarMaker/Tests/Editor/Build/Units/UnitDemandHarness.cs` | bootstrap の組だけの fixture で組む形、取得元の包みを単位ごとに独立に止めて放せる形（今は 1 つずつ）、時計の注入、log の main thread の受信 | test | — | — | 234 → 約 300 |
| `OneStarMaker/Tests/Editor/Build/Units/UnitRegistrationFixture.cs` | `acquire` の引数で bootstrap の組だけを取れる（今のまま）。AC-F6 のために、test が求めた時だけ `boot` の直下に独立した単位 `u3` を足す形（既定の木は変えない）。単位の content の bytes の固定値を test が数える口が無ければ足す | test | — | — | 180 → 約 210 |
| `SampleGame/DependOnAll/Editor/Verification/SampleGameUnitPlayProbe.cs` | 変えない見込み（記録器が log を読む。足りなければ読みの口を足すだけ、製品の動きは変えない） | — | — | — | 293 → 293〜310 |
| driver（`tools/s44b5-samplegame-units.ps1` を引数で広げるか、写した `tools/s44b6-samplegame-prefetch.ps1`） | case E（E1 は S4-4b-5 と同じ。E2E4: Title の後に先読みの log を待ち（timedOut を記録して進む）、installed は先読みの log の後に読み、開始の操作の直前の記録器の index を保存し、季節の Stable の後・E4 の停止の直前に記録器を読む）。S4-4b-5 の E2 の期待（Title の時点で installed は bootstrap だけ）は使わない。どちらの file にするかは B が決める（判定の答えを変えない実装の詳細。base の s44b5 の E2E4 を対照として流せる状態を保つ） | 検証 | 実機の検証の基盤 | AC-E1 | 334 → 約 390 |
| 文書（Phase D） | 13 章・04 章・実測の事実・program | — | — | docs-audit | — |

## 4. 実装計画

- 変更対象: §3 の表。
- 順序: (1) 記録の型を別 file へ出す（振る舞いは変えない。AC-F3 で確かめる）→ (2) 時計と段の時刻、記録の欄と log（D-5）→ (2b) 取得の「追い出さない」の欄と `MakeRoom` の引数（D-10。既定の振る舞いは変えない）→ (3) worker の仕事の選び方と先読みの仕事（D-1・D-3・D-4・D-10）→ (4) `StartPrefetch` と initializer の呼び出し（D-9）→ (5) offline の test と harness → (6) 実機の case E の driver。
- Phase B から Phase A へ差し戻す条件: 先読みを登録なしで実装できない（単位 1 つの検証が lease の中で成り立たない等）、先読みの仕事と要求の組が同じ単位の取得で競る時に installer の規則で片方が失敗する、先読みを始める点が初回 Scene の load の後に取れない、段の時刻を連続の差で取れない（和が `totalMs` に一致しない構造）。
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
  - 殺せないと分かっている誤り: 先読みの順を単位の名前の順にする誤りは、fixture と SampleGame の索引の順が名前の順と同じなので test では殺せない。構造レビューが順の選び方の code を D-1 の文言と照合する。
  - 判定 C は M-1・M-3・M-4・M-6・M-7・M-8・M-9・M-13・M-15・M-18・M-20・M-22 の patch を当てて名指しの test が赤（`Failed`、`[Timeout]` を含む）になるかを、implementation head から作った捨てる worktree で流す。他の M は発見 C の構造レビューで、殺す assert が名指しの test にあるかを確かめる。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Build.Units` と `OneStarMaker.Tests.BuildContent.Distribution`（容量の確保と取得・install の限定回帰。D-10 で cache の確保を変えるため）（C が根拠付きで変更可）
- 判定必須テスト: 最終の全 EditMode 回帰 1 回、M の検査、case E 1 回。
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

## 9. Phase D

未着手
