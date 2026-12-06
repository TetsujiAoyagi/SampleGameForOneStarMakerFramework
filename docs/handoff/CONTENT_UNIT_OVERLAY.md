# 単位に分けた base に手元の編集の上書きを重ねる — S4-4b-4

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4b-4。分け方の判断は §2.5）
- status: `D`（判定 C GO（§7）、独立レビュー 完了・証拠の監査 PASS（§8）。Phase D の保存・引渡し確認と harvest は §9 に済んだ。次は進行役の取り込み・push と owner のマージ判断。Phase A は revision 5 で凍結）
- branch: `claude/content-unit-overlay`（`develop` の `0ab96e51` から切った。PR の base は `develop`）
- implementation base commit: `163181e0`（`develop`、2026-12-06。Phase B の開始で branch に merge した。`0ab96e51` からの差は telemetry の file だけで、§3 の file に触れない）
- implementation head commit: `adb83054`（判定 C の JC-1・JC-2 の修正。test と実機の case の code だけで、製品の code は `3c401c0b` と同じ。その前は `3c401c0b`（case の出力先の修正）、`07c4f6fa`）
- A3 凍結記録: 承認者 owner（root）、2026-12-06、対象 Phase A revision 5（§5 の表の索引の並びと R-B・R-E の key の値の字面を、凍結した定義（D-5・D-6・D-10 の「登録の順」）どおりに直しただけ。§5.1「Phase A revision 5」）。根拠: 発見 C の阻害の指摘（§7）。owner が会話で「rev.5 で凍結」を選んだ。この記録を含む commit が凍結版
- 前の凍結: Phase A revision 4（凍結版 commit `5df12c8f`。承認者 owner（root）、2026-12-06、対象 Phase A revision 4（A3 統合案 `20f839f5` の本文）。根拠: 影響する観点の再レビュー 2 件が阻害 0 件、非阻害 8 件を採用（§5.1「Phase A revision 4」）。owner がチャットで「いや後続でいいよ、今の案で凍結しよ」と指示した（「後続」は Play 1 回分の config の層。§2.8）。外部計画レビューの 2 巡目の形で rev.4 の差分を読むことはしない）。その前は revision 3（owner、2026-12-06、commit `03739b3e`。Phase B が §6 の衝突で中断し、revision 4 で置き換えた）
- risk: `high`（program の行のまま。公開の口（`ContentUnitAcquisition`・`ContentOverlayPlanner`）に member を足し、起動の設定の契約（key の排他と新しい key）を変え、session の層・影・解除の順と、gate の延長に上書きの層を足す）
- owner: root（依頼者）
- created: 2026-12-06
- expires: 2027-01-31、または Phase D で harvest・削除した時点
- harvest to: [13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」「単位に分けた revision の登録」「単位の追加」「単位の索引と取得」、[18 章](../../unity/Assets/Docs/Architecture/18-asset-description.md)「上書きの build と逆引き」と §4「単位に分けた build」（:195 の「Editor の Play の入口と SampleGame は単位を使わない」は S4-4b-3 の後から古い）、[35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「単位に分けた revision の入口」の「重ねる経路」、[04 章](../../unity/Assets/Docs/Architecture/04-app-startup.md) §4.7（上書きの起動の設定と単位の起動の設定の排他）、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §5.3・§8 の S4-4b-4 と後続の行、[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（単位の base に上書きを重ねた Play の実測）
- Phase A snapshot の取得案内・状態: 不要（A3 で確定。A3 凍結 script・機械向けの期待値 file を置かない。合成の場合と期待の答え、誤った実装の patch の M-1〜M-25 は本文 §5 にあり、判定 C の照合 script と patch は判定 C が凍結版の本文から書く）
- Phase B result snapshot の取得案内・状態: 不要（Phase B の結果は本書 §6 にあり、C' の blind 入力には `4465ca2a` の本書の §6 を入れた）
- evidence bundle の取得案内・状態: 確認済み（ローカル固定、未昇格。task `content-unit-overlay`）。判定 C の実行担当の bundle 4 つ（run-a・run-b・run-2・run-3）、判断担当の bundle 3 つ（judge・judge-2・judge-3）、レビューの出力の bundle 1 つ（Phase D で固定。§9）。取得案内は main checkout の git 管理外の取得案内の置き場（§9 のとおり 2 か所に分かれている）
- C' blind bundle の取得案内・状態: 確認済み（ローカル固定、未昇格）。証拠の監査の 1 巡目と 2 巡目の blind bundle（blind-1・blind-2）。取得案内は同じ置き場
- 引継ぎ票:
  - Phase D（2026-12-06）: 保存・引渡し確認と harvest は §9 に済んだ。次は進行役が `claude/content-unit-overlay-phase-d` の commit を取り込んで push し、owner がマージを判断する。本書は harvest の後に削除する（同じ branch の次の commit）。
  - 以下は Phase D の担当への票（記録として残す）。次の Phase・役割: Phase D（[SKILL.md](../../.agents/skills/osm-workflow/SKILL.md) の「Phase D: 保存・引渡しと後始末」と [review-evidence.md](../../.agents/skills/osm-workflow/references/review-evidence.md#phase-d-の保存引渡し確認)）。Anthropic Opus の新しい session。(1) 保存・引渡し確認: §0〜§8 の取得案内（判定 C の run-a・run-b・run-2・run-3・judge・judge-2・judge-3、C' の blind-1・blind-2）を別 session で fetch して閲覧できることを確かめ、`evidence schedule status` の確認をする。(2) harvest: §0 の harvest to の各文書へ恒久の知見だけを写し（既存の契約を緩める読みを残さない。DC-F2: 13・18・35・04 章に残る「単位の base に上書きを重ねない」趣旨の記述を直す）、§7・§8 と judge・C' の後続の入力を program の「S4-4b-4 から移送した入力」へ移す。(3) HANDOFF の削除。worktree の新しい local branch（`claude/content-unit-overlay` の先端から）に commit し、push しない（進行役が取り込んで push する）。マージはしない（owner の判断）。
  - 以下の J-3・J-2・J-A・J-B・判断担当の作業の文は判定 C の記録として残す。
  - 次の作業（実行担当 J-3）: 引き継ぐ commit の worktree（製品・test・case の tree は implementation head `adb83054` と同じ。照合する）で、(a) 開始の前に、この PC で他の Unity（`Unity.exe`）が動いていないことを CIM で確かめて記録し、動いていれば終わるまで待つ（人の Unity・他の session の Unity を止めない）。(b) 全 EditMode 回帰（`pwsh tools/run-tests.ps1`、空 filter）を 1 回。走っている間も他の Unity の起動の有無を数分ごとに記録する。(c) `pwsh tools/contract-audit.ps1` と `pwsh tools/docs-audit.ps1` を流し、生の出力（stdout と exit code）を file に残す。生の証拠（XML、Unity の log、step.json、停止の note、他の Unity の有無の記録、機械検査の出力、引き継ぐ commit と `adb83054` の `git diff --stat`）を 1 つの evidence bundle にしてローカル固定し、取得案内を取得案内の置き場（`content-unit-overlay-judgment-c-run-3.txt`）に置く。所在 task は `content-unit-overlay`。下の「実行担当に共通」に従う。
  - 次の作業（実行担当 J-2）: 引き継ぐ commit の worktree で、(a) 実機の case の driver を全 case（Build・E1〜E4）で 1 回（`-Head <引き継ぐ commit>`）、(b) M-5・M-24・M-25 の名指しの class（`ContentUnitOverlaySessionTests`・`ContentUnitOverlayStartupTests`・`PlayEntryUnitTransactionTests`）の無変更の基準 run と、1 巡目の J-B の bundle の M-5・M-24・M-25 の patch（取得案内 `content-unit-overlay-judgment-c-run-b.txt` から fetch。当たらなければ凍結版の M の文から書き直し、そう書く）を 1 件ずつ当てた run。生の証拠を 1 つの evidence bundle にしてローカル固定し、取得案内を同じ置き場（`content-unit-overlay-judgment-c-run-2.txt`）に置く。所在 task は `content-unit-overlay`。下の「実行担当に共通」に従う。
  - 以下の J-A・J-B・判断担当の作業の文は 1 巡目の記録として残す。
  - 次の作業（実行担当 J-A）: 引き継ぐ commit の worktree（§0 の照合の後。製品の tree は implementation head `3c401c0b` と同じ）で、(a) 全 EditMode 回帰（`pwsh tools/run-tests.ps1`、空 filter）を 1 回。(b) 実機の case の driver `pwsh -NoProfile -Command "& ./tools/s44b4-content-unit-overlay.ps1 -RunId <id> -Head <引き継ぐ commit>"`（全 case: Build・E1〜E4）を 1 回。Unity は 1 つずつ流す。生の証拠（XML、Unity の log、driver の jsonl と Build・E の record、停止の note、引き継ぐ commit と `3c401c0b` の `git diff --stat`）を 1 つの evidence bundle にして Artifact Storage でローカル固定し、取得案内を main checkout の git 管理外の取得案内の置き場（既存の取得案内と同じ所、名前は `content-unit-overlay-judgment-c-run-a.txt`）に置く（reference と packageSha256 の実値は tracked の文書に書かない）。
  - 次の作業（実行担当 J-B）: 引き継ぐ commit の別の worktree で、§5 の M-1〜M-25 の誤った実装の patch の検査。patch は凍結版 §5 の各 M の文から自分で書き、製品の code だけを変え、1 件ずつ元の tree から独立に当てて、名指しの test（§6 の AC と test の対応で class を引く）だけを `-Filter` で流し、戻したことを `git status` と diff で確かめる。無変更の tree で同じ filter を 1 回流す（Passed の基準）。各 M の patch・diff・XML・Unity の log、引き継ぐ commit と `3c401c0b` の `git diff --stat` を 1 つの evidence bundle にしてローカル固定し、取得案内を同じ置き場（`content-unit-overlay-judgment-c-run-b.txt`）に置く。E の欄で検出する M（M-2 の E1・E3 など）は、offline の名指しの test の赤で検出できれば実機の case を流さない（流さなかった欄を書く）。
  - 実行担当に共通: 判定（GO / NO-GO / 証拠不足）はしない。最終メッセージに、実行した物・結果の要約（件数、exit、stall と停止）・取得案内の file 名・未実行の物を出す。既知の終了の stall は Harness README の停止規則で止め、note を証拠に入れる（止めた run も XML と record が揃っていれば証拠として扱う）。
  - 次の作業（判断担当）: J-A・J-B の process が終わった後に起こす。両方の evidence bundle を取得案内から fetch して検証し、§2.7 と §5 の照合の方式で軸ごとに GO / NO-GO / 証拠不足を出す。(1) 照合 script を自分で書き、record の複製に offline で実行する（§5 の表の期待と E1〜E4 の期待、§2.7 の表。製品の code で期待を作らない）。合成の場合（P-A〜P-G・R-A〜R-F の期待を崩した入力）でも script が正しく否定するかを確かめる。(2) offline の軸は §6 の AC と test の対応で XML の test 名・結果を読む。(3) M-1〜M-25 は、各 patch が凍結版の M の文どおりの誤りで、無変更の tree で Passed・patch で assert の失敗の理由で Failed の時だけ検出の成功とする（検出の根拠は振る舞いの test に置く）。(4) 構造レビュー（§3 の責務マップと diff）と機械検査（`contract-audit`・`docs-audit`）を自分で流し、出力を残す。全回帰の失敗は flow.md の既知の失敗の受容の条件で読む。最終メッセージに、軸ごとの判定と根拠、総合、照合 script の本文と出力の要約、未解決の指摘を出す。照合 script・出力は evidence bundle にしてローカル固定し、取得案内を同じ置き場（`content-unit-overlay-judgment-c-judge.txt`）に置く。
  - 読む範囲: 実行担当は §0・§5・§6（SKILL.md の表の Phase C の行の HANDOFF の節のうち実行に要る所）。判断担当は §0〜§8。
  - 必要な権限: 担当ごとの worktree の読み書き（commit はしない）、Unity 6000.6.9f1 の batch 実行（sandbox 外の承認済みの経路。[Harness README](../../tools/Harness/README.md) の停止規則を先に読む）、Artifact Storage の evidence stage・fetch（AGENTS.md の Artifact Storage の通常操作の必読文書を先に読む）。資格情報は要らない。
  - 停止規則: 指摘が §4 の「Phase B から Phase A へ差し戻す条件」に当たれば、条件と一次証拠を最終メッセージに書いて止まる（進行役が §7 に書いて owner に返す）。設計判断を足さない。取り直しは flow.md に従う。
  - 担当の起こし方（owner の指定、2026-12-06）: 残りの工程（動作確認・発見 C・独立レビュー・判定 C・証拠の監査）は進行役（差し戻しの B の session）が CLI を background で起動する（`claude -p` / `codex exec`。start_session のカードは使わない）。Claude の担当は Opus（Fable・Sonnet は使わない）。Codex は `-m gpt-5.6-luna` と effort medium だけ（Astra・Sol は使わない）。**Codex は 2026-12-06 の独立レビューの後に利用の上限に達し、以後使えない（owner）。** 証拠の監査（C'）は §5 の代わりのとおり、Phase A〜C に関与していない Anthropic Opus の新しい session で `独立性制約あり` とする。cursor-agent と cursor[bot] は使わない。担当の完了は result の行ではなく process の終了で待つ。
  - 非対話の前提: owner は答えられない。担当は確認を求めず、停止規則で止まる。他の担当を起こさない。HANDOFF を編集せず、commit・push・PR へのコメントをしない（HANDOFF への記録、push と PR #246 の状態ブロックの更新は進行役が行う）。結果は最終メッセージに全部書く。Bash の 1 回の呼び出しは 10 分までなので、Unity を伴う run は `Start-Process` で切り離し、10 分以内の前景の確かめ（results.xml の完成、record の行、process の生存）を繰り返して待つ。turn を終えると担当の session は終わるので、run の終わりを待たずに turn を終えない。
  - 引き渡さないもの: B・動作確認・レビューの工程の担当の会話。
### 実測の方法

- base `0ab96e51` の main checkout（clean）で code と文書を読んだ。行数は `wc -l`。Unity は起動していない。
- 計画の入力: program §5.3（「上書きの方式を選ぶ理由と見直しの条件」「同じ revision の単位を load の後に足す実測」の O-B・R、S4-4b-1〜S4-4b-3 の実証）、§8 の S4-4b-4・S4-4b-5・S4-4b-6・S4-5・S4-3b-2・S4-4d の行、「S4-4b-1 から移送した入力」の S4-4b-2 の (4)、「S4-4b-2 から移送した入力」の S4-4b-4 の項、「S4-4b-3 から移送した入力」の S4-4b-4 の項。13 章「base と上書きの登録契約」「単位に分けた revision の登録」「単位の追加」「単位の索引と取得」、18 章「上書きの build と逆引き」「配信用 transport の公開境界」、35 章「宣言からの Play 経路」の経路 Built + local edits と「単位に分けた revision の入口」、04 章 §4.7、実測の事実の「同じ revision の単位を load の後に足す」。
- 合成 fixture の参照は `unity/Assets/OneStarMaker/Tests/Editor/ContentUnits/Fixture/` の YAML の guid を読んだ: `SceneU1`（単位 `U1`）と `SceneU2`（単位 `U2`）はどちらも `TexCommon`（`Boot` の folder）を直接参照し、`TexU1`・`TexU2` は他から参照されない。
- rev.2 で読んだ物（外部計画レビュー 1 巡目の反映）: `ContentUnitStartup.Decide`（:109-125。単位の 6 key が 1 つも無ければ `None`、排他の key は上書きの 3 key を含む）と `ContentOverlayStartup.Decide`（:87-115。path と identity の組と非空を要する）、initializer の単位の起動（`InstallConfiguredContentDirectoryAsync` :840-853。`Install` の後に field へ持ち、登録の行を出す）と配線の行（`FormatWired` :956-960。単位の route は `UnitsProvider` を読む）、単位の session の native の作り方（`ContentDirectorySession` の `_backendFor`、:36・:49。目的 build の上書きは `RegisterVerifiedWithOverlay` が backend を内で作る :164-165）、native の口（`IContentNativeDirectory`。load は層ごとの native に entry を渡す）、S4-4b-3 の実機の case（`ContentUnitEntryCases`。key は test が作り `DecideFromValues` と `Install` を直接呼ぶ。native の包み `RecordingNative` は登録と解除だけを記録し、load を記録しない）、SampleGame の上書きの段（`SampleGameContentBuild.OverlayPorts` :129-190。`Prepare` が SampleGame の `SceneResourceMap` を読む）、上書きの key の公開し直し（`ContentOverlayPlayConfig`）。

## 1. 目的と対象外（A0）

- 目的: 単位に分けて publish した revision を base にした時も、Play の入口の経路 Built + local edits と Built + open scenes で、手元の編集を今と同じ規則で同じ Play に載せられるようにする。上書きを重ねた Play で後から足した単位が編集の版を隠さず、編集の載り方（どの root が上書きの版で出るか、作り直せない root の分類、記録した base 以外に重ねない照合）は単位に分けない base に重ねた時と同じで、Play の前に取るのは bootstrap の組と上書きの正しさに要る単位だけにとどめる。利用者は base が単位に分かれているかを意識して操作を変えない。
- 利用者: SampleGame の開発者（担当外の source を手元に持たない部分 checkout を含む。Editor で経路を選んで Play ボタンを押す人）。
- 対象外:
  - Player（遊べる Player の上書きの起動 `PlayerOverlayLaunch` と、Player で単位の revision を起動すること。S4-5）。Player の起動は今のまま単位の key を拒む。
  - SampleGame を単位に分けて build すること（S4-4b-5）、単位の build・publish・head の製品の入口（S4-4b-7）。本スライスの単位の revision は合成 fixture だけで作る。
  - HTTP の取得元から単位と単位の記録を取る経路の実測（S4-3b-2）。経路は同じ相対 path の読みで、本スライスは手元の directory の取得元だけを測る。
  - 先読みの policy、別の単位の並列の取得（S4-4b-6）。
  - Domain Reload 有効の Play と Play の中の reload での層の寿命（S4-4d）。
  - 上書きの積み直し（identity の違う上書きを単位の後に登録し直す形。S4-4b-0 の R）と、2 つ以上の上書き。
  - cache の保持と修理、索引の写しの掃除の既知の欠け（S4-3c-2）。
- 現況（base `0ab96e51`）:

| 部品 | 今あるもの | 単位の base に上書きを重ねる時に足りないもの |
|---|---|---|
| 入口の判定（`PlayEntryDecision.Decide`、497 行） | 単位の候補で経路 Built + open scenes・Built + local edits を rule `UnitRevisionCannotCarryScenes` で拒む（:283-286） | 拒否を外す先が無い |
| 上書きの段（`PlayEntryInterceptor.RunOverlay`、`SampleGameContentBuild.OverlayPorts`、`PlayEntryOverlay.Run`） | 目的 build の `ContentInstallResult` を base として port に閉じ込める。単位の候補は `Install == null` で例外になる（Interceptor :167-175） | 単位の base を渡す形が無い |
| 上書きの計画（`ContentOverlayPlanner.Plan`、225 行） | base の `transport.json` を 1 つ読み、`sourceFiles`・`sourceClosure`・`index` と base の identity（contentSet・revision・target・manifest の digest・宣言の名前）を得る | 単位の記録は単位ごとの `transport.json` に散り、各単位の閉包に絞られている（`ContentTransportPublisher.StageDirectory`）。1 つの単位だけを読むと、他の単位の root は記録に無いので編集が無くても `NotInBase` として上書きに入る（:151） |
| 単位の記録の在処 | installed の単位の `transport.json` だけ。索引 `revision.json` は単位ごとの root の key と manifest の digest と複製の GUID を持ち、`sourceFiles`・`sourceClosure` は持たない | bootstrap の組の外の単位の記録が手元に無い |
| 起動の判定（`ContentOverlayStartup.Decide` → `ContentUnitStartup.Decide`、`AbstractApplicationInitializer` :1256-1343） | 上書きの判定は installed の pair が無ければ拒む。単位の判定は上書きの 3 key との同時を排他の key で拒む（`ContentUnitStartup` :101-105, :123-125） | 単位の起動と上書きを同時に受ける形が無い |
| 単位の登録（`ContentDirectorySession.RegisterVerifiedUnits`、`ContentDirectoryLayers.RegisterUnits`・`AppendUnits`、574 行） | 単位の層だけを受ける。上書きの引数は拒む（Session :200-202）。追加は層の列の末尾（:326）。native の id の重なりは単位の間だけ見る | 上書きの層、上書きの影、単位の後から足す層と上書きの関係 |
| 上書きの登録（`RegisterVerifiedWithOverlay`、`ContentDirectoryLayers.Register`） | base 1 つ（`VerifiedInstalledRevision`）と上書き 1 つ。照合は 5 欄（`BuildContentOverlayBase.FindMismatch`）、影は base の entry だけ（`ComputeShadow`、:352-358）。`.u.` の identity を拒む（:99-103） | 単位の revision の identity との照合（manifest の digest の代わりに索引の digest） |
| 解決（`ContentDirectoryLayers.Resolve`、:373-414。`RegisteredDirectoryRoute`・`RegisteredUnitsProvider`） | 単位の session は索引の `FindUnitOf` で単位の層を選び、上書きを見ない。route は単位の session で単位の供給元だけを作る | 上書き → 単位の順の解決、上書きの候補の identity と由来 |
| gate（`ContentRevisionGate`） | 単位の登録だけ `Extend` できる。base と上書きの登録は延長できない | 単位の登録に上書きの層を足す |

- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ | 目的からの正当化 |
|---|---|---|---|---|
| U1: Play ボタン（Built + local edits、単位の base） | RunPurpose と経路（今のまま）、未保存の asset の確認への答え（今のまま） | 単位の候補、単位の記録の和、計画、上書きの要る単位の集合、起動の key | 利用者: 実行時の操作。機械: 自動導出 | 今の操作のまま単位の base に編集を載せる。要る単位の集合を利用者に選ばせない |
| U2: Play ボタン（Built + open scenes、単位の base） | RunPurpose と経路（今のまま） | 単位の候補、複製、起動の key | 同上 | 同上 |
| U3: 取得の操作・依頼・Play を押した時の取得 | 今のまま | 単位の記録の写しを置くこと | 機械: 自動導出 | 計画に要る記録を、利用者の操作を足さずに揃える |

自己点検: 目的は「操作を変えない」。利用者の新しい入力は 0。上書きの要る単位の集合は計画が導き、利用者は書かない。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **単位の base:** 単位の候補（35 章「単位に分けた revision の入口」の「候補」）として選んだ単位の revision。同一性は索引の digest。
- **単位の記録:** 単位の `transport.json` の `sourceFiles`・`sourceClosure`・`index`。各単位の閉包に絞られている（18 章「配信用 transport の公開境界」）。
- **記録の和:** 索引の全ての単位の記録を 1 つの base の記録として合わせた物（D-3）。
- **記録の写し:** 単位の `transport.json` の bytes を cache に置いた物。`<cache root>/indexes/<contentSet>/<revision>.units/<unit>.json`（D-2）。
- **上書きの要る単位:** 上書きを登録する前に登録しておかないと、後から足した時に上書きの版を隠しうる単位（D-5）。
- **起動の組:** bootstrap の組 ∪ 上書きの要る単位 ∪ その祖先。上書きのある単位の Play で、上書きの層より前に登録する単位。
- **後から足す単位:** 起動の組の外で、Play の途中の要求で供給が足す単位。上書きの層より後に登録される。

### 2.2 理想の形と根（計画の測り方）

- **理想:** 単位の base に重ねた Play は、同じ source の状態から作った目的 build に重ねた Play と、どの要求にも同じ版を返す。取得は単位の利点を保ち、上書きの正しさに要る単位だけを Play の前に揃える。
- **根:** Unity は同じ id の物を後から登録した directory から読み（実測の事実「同じ id で中身の違う file を持つ 2 つの directory の登録」）、登録の順を指定する口が無い。単位を後から足すと、その単位が上書きと同じ id の物を持つ時だけ上書きの版を隠す（S4-4b-0 の O-B）。もう 1 つの根は、上書きの計画が base の全ての root の記録を要するのに、単位の publish がそれを単位ごとに絞って散らしたこと。
- **距離:** 隠すのは「同じ id の物を持つ単位」だけなので、その単位を上書きより先に登録し、それ以外の単位だけを後から足せば、理想と同じ答えになる見込み。同じ id を持たない単位を後から足しても先の層の物が変わらないことは、S4-4b-0 の D1（key で引く祖先の物は子の単位を足しても 1 つの実体のまま）と S4-4b-2（追加の前に載せた物は変わらない）で間接に示されたが、上書きの層の上に足した形は測っていない。判定 C の E1 がこれを直接測る（§2.7 の答えの写し方）。
- **退けた形:** (i) 上書きのある Play は全ての単位を起動の時に登録する: 理想の答えは出るが、単位の利点（Play の前の取得を減らす）を上書きの Play でだけ捨てる。E1 が不成立の時の後退先として残す（§2.7）。(ii) 上書きを単位の追加のたびに積み直す（S4-4b-0 の R）: 同じ build 名の写しは拒まれ、identity の違う上書きは測っていない。撤去の条件は program の行のとおり（identity の違う積み直しを測って成り立った時か、Unity が登録の順を指定する口を持った時）。(iii) 上書きのある session で単位の追加を禁じる: base だけにある単位の Scene が `EntryMissing` になり、Play が成り立たない。

### 2.3 設計の決定（担当が決めた物。理由つき）

- **D-1 上書きのある session でも単位の追加を許す。ただし起動の組の外の単位だけ。** program の行が A1 に委ねた問いの答え。上書きの要る単位は起動の時に上書きより先に登録し、追加は起動の組の外の単位だけが通る。理由: §2.2。後から足す単位が上書きの root の entry と同じ native の id の root を持つ時は、追加の検査が組を巻き戻して失敗する（D-7。D-5 の導出が正しければ起きない、防御の検査）。この検査を通った単位の層には影が生じない（影と検査は同じ root の entry の同じ id の比べ方 `SameNativeId` を使う）。
- **D-2 単位の記録の写しを、取得の操作が組の取得の後に置く。** 公開の `ContentUnitAcquisition` に `StoreUnitRecordsAsync(sources, store, index, token)` を足し、索引の全ての単位の `<単位の identity>/transport.json` の bytes を取得元の列から読み、索引の `manifestSha256` で照合して `indexes/<contentSet>/<revision>.units/<unit>.json` に置く。置き場の規則は索引の写し（`WriteRevisionIndex`）と同じ: cache の transaction の中で一時 file と rename、同じ bytes なら書き直さない、install と同じ規則で予約して使用量に数え、予約は呼び手が渡した組（bootstrap の組と登録済みの単位）を追い出しから守る、その revision の最後の単位を追い出す同じ transaction で索引の写しと一緒に消す（`RemoveRevisionIndexIfLastUnitUnsafe` を広げる）。content の file は開かない。読む口は internal の `ReadUnitRecords(store, index)`（呼ぶのは Framework の計画だけで、Runtime は `OneStarMaker.Build.Content` に internal を公開している）で、単位ごとに写しか installed の `transport.json` を索引の digest で照合し直し、どちらも無い・合わない単位を「記録なし」で返す（写しを根拠にしない）。呼ぶのは Editor の取得の操作の単位の段（`ContentUnitAcquireStep`。きっかけによらずここを通る）で、組の取得が `Acquired` の後に 1 回呼ぶ（失敗は取得の結果を変えず Warning と取得の attempt に残す）。`AcquireAsync` の意味（選んでいない単位の file を開かない）は変えない。**保証と費用を分けて書く:** 保証するのは「選んでいない単位の content（`content/` の下）を取らない」で、費用として全ての単位の `transport.json`（metadata）を取る（S4-4b-6 の性能の検証は先取りしない）。写しの失敗と取消は組の取得の結果（`Acquired`・`Cancelled` 等）を変えず、取得の操作をやり直せば写しを置き直せる（同じ bytes は書き直さない）。理由: 計画は全ての root の記録を要するが、bootstrap の組の外の単位の content は取りたくない。記録は単位の manifest にあり、索引が digest で結んでいるので、新しい publish の形を足さずに検証できる。索引に閉包を写す案は、索引の版を上げて全単位の閉包を 1 file に戻し、4 MiB の上限の問題を索引に持ち込むので退けた。
- **D-3 記録の和を 1 つの base の記録として計画に渡す。** Framework の Editor に internal の `ContentUnitBaseRecord`（新しい file）を置き、索引と単位ごとの記録から 1 つの base の記録を作る: `sourceFiles` の和、`index` の和、`sourceClosure` は root と asset の和を取ってから group を振り直す（group の番号は単位ごとに振られ、同じ asset が単位ごとに別の group に入るのが正しい記録の形なので、group は比べない。`ContentSourceClosureRecord.Create` と `ContentTransportPublisher.StageDirectory` の絞り方）。作った記録は今の `ContentSourceClosureRecord.Read` の検査（root の GUID の一意、asset の path が `sourceFiles` にある、root の集合が `index` と等しい）にそのまま通す。和の矛盾は `Invalid`: 同じ path（大文字小文字を無視）の `sourceFiles` が単位の間で違う sha256、同じ GUID の asset が違う path、`index` の和が索引の root の和と違う、宣言の名前が単位の間で違う。どれかの単位の閉包の記録が版 0（`sourceFiles` はある）なら和は `Missing`、未対応の版なら `Unsupported`（今の目的 build の規則 `RecordMissing`・`RecordUnsupported`・`RecordInvalid` がそのまま当たる）。**単位の記録そのもの（`transport.json`）が無い・照合に合わない単位があれば、計画は例外で止まる**（`sourceFiles` も欠けるので、目的 build の版 0 と同じ分類にならない。入口は `Blocked` で、理由に単位の名前と「取得の操作をやり直す」を書く。S4-4b-4 より前に取った cache はこの形になる）。base の identity は（contentSet、revision、target、索引の digest、宣言の名前）。公開の `ContentOverlayPlanner.Plan` に単位の base を受ける overload（`ContentUnitOverlayBase`: cache root・contentSet・target・revision・索引の digest）を足し、今の目的 build の overload と同じ internal の芯（manifest を読んだ後の段）を通す。目的 build の overload は今の読みの検査（`ReadBase` の digest と contentSet・revision・target の照合）を芯の外で保つ。理由: 計画の分類・逆引き・再利用の key を単位のために別に書かない（同じ規則が同じ答えを出すことを判定の比較の正本にする。§2.5 の AC-P1）。
- **D-4 上書きの記録は単位の revision の identity で書き、照合する。** 上書きの build は `BuildContentRoot.OverlayBase` の 5 欄に（contentSet、revision（`.u.` の無い名前）、target、索引の digest、宣言の名前）を書く。`BaseManifestSha256` の欄の意味は「base の revision の入口の file の SHA-256」と読む（S4-4b-3 の D-4 で pin・head・記録の digest を揃えた読みと同じ。目的 build なら `transport.json`、単位の revision なら `revision.json`）。欄も型も足さない。登録は単位の session の `VerifiedUnits`（contentSet・revision・target・索引の digest）と単位の root の宣言の名前（全単位で同じ）を、今の値を個別に受ける `BuildContentOverlayBase.FindMismatch` の overload（:88）で 5 欄とも ordinal で比べる。目的 build の記録を持つ上書きを単位の base に重ねる、逆に単位の記録を持つ上書きを目的 build に重ねる時は、digest の欄で `OverlayBaseMismatch` になる（2 つの file の digest は等しくなりえない）。理由: 公開の型を変えずに「記録した base 以外に重ねない」を保つ。
- **D-5 上書きの要る単位の導出。** 計画が `BuildRequired` の時、記録の和から次の集合を作る: 上書きに入れる root の asset の GUID と、編集の検出（`ContentOverlayEditDetection`）が `Changed`・`Moved` とした asset の GUID の和を G とし、単位ごとの記録の閉包（その単位の全ての root の閉包の asset の和。単位の directory に写る物はこの和に入る）が G と交わる単位の集合を R とする。起動の組 = WithAncestors(bootstrap ∪ R)。記録の和が `Present` でない時（D-3 の `Missing`・`Unsupported`・`Invalid`）は R を索引の全ての単位にする（要るか示せない時は少なくしない）。導出は記録の和と別の internal static `ContentUnitOverlayRequirement`（新しい file）に置く（記録の和は publish の形式に従い、R は Unity の登録の事実（E1 の答え）に従って変わる。E1 が否定された時の後退先も R だけを変える）。計画の結果（`ContentOverlayPlan`）に単位の base の時だけ `RequiredBaseUnits`（起動の組そのもの。bootstrap の組を含み、登録の順）を持たせる。理由: 後から足した単位が上書きの版を隠すのは、その単位の directory に上書きと同じ id の物がある時だけで、単位の directory の中身は閉包の和で決まる（18 章 §4。開発の複製は直接参照する単位の全てに写る。閉包は推移的なので、編集した asset に依存する物を持つ単位は編集した asset の写しも持つ）。上書きの root と同じ id の物（root の asset の写し）と、編集した asset の写し（作り直せない root の単位に写っていても）を持つ単位が R に入るので、R の外の単位を後から足しても、上書きの root と編集した asset の版は変わらない。R の外の単位が持つ編集していない共有の asset の写しは、後から足すと id で引く経路がその単位の写しになりうるが、値は base と同じで、実体の同一性は今の契約でも保証しない（13 章「単位に分けた revision の登録」の「保証しないこと」）。script をまとめた file は単位の間で native の id が衝突し bytes が違う（S4-4b-0 の D1）が、閉包の asset ではないので G・R に数えない。単位を後から足しても script を持つ物の class と値が正しかったのは S4-4b-0 と S4-4b-2 の実測の範囲で、上書きの層の上に足した形は E1 の `GroupData` の欄が測る。上書きだけが使う script の型（base に無い型）は測らない（§2.8）。
- **D-6 起動は bootstrap の組を登録し、供給で起動の組の残りを足してから上書きを足す。** 起動の key に `content:unitOverlayBaseUnits`（起動の組そのもの、つまり計画の `RequiredBaseUnits` の単位の名前を登録の順に `,` で連ねた値。bootstrap の組を含むので空にならない）を足す。**値を空にしない理由（rev.4）:** Play の入口が Play へ値を渡す口は process の環境変数だけで、空文字を置くと変数が消える（§6 の事実。`PurposeLaunchSettings.cs:103` の観測と同じ）。rev.3 の「起動の組から bootstrap の組を除き、明示の空文字は残りなし」は、起動の組が bootstrap の組だけの計画（R-D）で key の欠けになり、起動が失敗した。退けた形: (i) 「残りなし」を表す印の値（`-` 等）は単位の名前の空間に意味のある値を足し、印と名前の両方の読みが要る。(ii) 欠けを空と読むのは B-1 の fail closed を崩す。(iii) 環境変数の外の口（file）で渡すのは入口の受け渡しの形を変える。起動の組そのものを渡せば値は自己記述的で、`Install` が値と候補の bootstrap の組の食い違いも検出できる。**単位の上書きの key は 3 つの組で、欠けを空と読まない（fail closed）。** key の組み合わせの判定は `ContentUnitStartup.Decide` に集め、新しい key の存在も「単位の設定がある」の判定に入れる（今の `present` の集合に足す。新しい key だけの config が `None` に落ちて目的 build の判定へ流れないため）。判定の表（上から順に当てる。拒否は `Decide` の `Rejected` か `Install` の拒否で、どれも起動の失敗）:

  | 単位の 6 key（どれか 1 つでもあれば「在る」。今の `present`） | `editor:contentOverlayPath`・`editor:contentOverlayIdentity` | `content:unitOverlayBaseUnits` | 答え |
  |---|---|---|---|
  | 無い | どちらも無い | 無い | `None`（今のまま。上書きの判定・目的 build の起動へ進む） |
  | 無い | 任意 | 在る | `Rejected`（新しい key は単位の起動の key） |
  | 在る | どちらも無い | 無い | 単位の Play（今のまま） |
  | 在る | どちらも無い | 在る | `Rejected`（上書きの無い単位の Play に上書きの要る単位の key） |
  | 在る | 片方だけ | 任意 | `Rejected` |
  | 在る | 両方 | 無い | `Rejected`（**欠けを空集合と読まない**。D-7 の防御は root の id しか比べず、依存の asset の衝突を回復できない） |
  | 在る | 両方。どちらかが空・空白 | 在る | `Rejected` |
  | 在る | 両方。非空 | 在る。値が空文字、空の要素（`a,,b`）・重複・単位の名前の形でない要素がある | `Rejected`（`Decide`） |
  | 在る | 両方。非空 | 在る。形は正しいが、索引に無い単位がある、または bootstrap の組の単位を全ては含まない | 起動の失敗（索引を読む `Install` が native の登録の前に `InvalidConfiguration` で拒む。何も登録しない） |
  | 在る | 両方。非空 | 在る。bootstrap の組を全て含み、全ての単位が索引にある列 | 単位の上書きの Play |

  形の検査は純関数の `Decide`、索引の要る検査（所属と bootstrap の組の包含）は索引を読む `Install` が持つ（外部計画レビュー 2 巡目の B2-3。rev.4 で本文に写した）。どちらの拒否も起動の失敗で、答えは表の行で決まる。値の中の bootstrap の組の単位の位置は検査しない（bootstrap の組は (1) で先に登録され、(2) は値から bootstrap の組を除いた単位を値の順に足す）。

  `editor:contentOverlayDigest`・installed の pair・`directoryPath` は今のまま単位の key と排他（上書きの 2 key を排他の列から外すだけ）。initializer は単位の判定が `None` でない時は `ContentOverlayStartup.Decide` を呼ばない（上書きの判定の installed の pair と path・identity の非空の要求は目的 build の上書きのために今のまま残す）。起動の段は `ContentUnitStartup.Install` の中で順に進める: (1) bootstrap の組を `RegisterVerifiedUnits` で登録し、`InstallContentDirectory` と `AttachUnitSupply` をして、**呼び手から受けた `onInstalled(session)` を呼ぶ**（initializer は `_contentDirectorySession` に持つ lambda を渡す。以後の Play 停止・起動の失敗の後始末が今の経路でこの session を解除する）。(2) 設定に上書きがあれば、新しい key の値から bootstrap の組を除いた各単位に、値の順に供給の `EnsureRegisteredAsync` を呼んで待ち（祖先は供給が足す。取得は今の供給と同じく cache にあれば取得元を開かない。取消は initializer の `_cts.Token`）、その後 `AppendOverlayInSection`（D-7）を呼ぶ。順と session を持つ時点を `Install` の中に置くのは、offline の test と判定 C の実機の case が initializer と同じ関数を通すため（initializer に順を書くと、実機の case が通らない経路になる。rev.2 の C-6）。initializer は上書きつきの登録の行（`ContentOverlayPlayConfig.RegisteredLogMarker`。`baseRevision` は revision）を出し、配線の行（`FormatWired`）は単位の route に上書きの供給元があればその id も書く（今の `route.Provider` は単位の route で投げる。S4-4b-3 の同じ形の欠陥を繰り返さない）。(2) のどれかが失敗したら起動の失敗で、今の起動の失敗の後始末（session の close。close の解除が失敗したら Play 停止の解除と巻き戻しの保留に渡す）を通り、単位だけの Play へやり直さない（今の上書きの規則と同じ）。`onInstalled` を受けた呼び手が session を所有するので、(2) の失敗の後始末は呼び手（initializer の今の起動の失敗の経路）が行い、`Install` は閉じない。上書きの設定がある時は `onInstalled` を必須にし、無ければ native の登録の前に `InvalidConfiguration` で拒む（後始末の所有者を 1 つにし、`Install` が閉じる経路の close の失敗を扱う口を作らない。A3 の採否 D4-5）。上書きの無い単位の Play は今のまま `onInstalled` を任意にする。どの段も最初の Scene と asset の load の前に終わる。理由: 起動の組の install を Editor の入口に持たせると、取得の待ち（`PlayEntryTransaction` の `Acquiring`）を計画の後にもう 1 つ足すことになる。供給は既に起動が付けており、取得・検証・lease・追加の all-or-nothing と停止を持つ。Runtime が network から起動しない契約（13 章「DIST transport」）は、取得元の列が起動の key で渡され、Play の途中の取得と同じ口を通るので変わらない（S4-4b-2 で Play の途中の取得として受け入れた形を、起動の段の待ちに使うだけ）。session を (1) の直後に持つのは、(2) の待ちの間の Play 停止で供給と登録を今の停止の経路が止めて解除するため（A2 の Runtime の反証の指摘。持たないと停止しても登録と gate が残り、次の Play が `RevisionBusy` になる）。起動の時に R を計算し直す・key に署名を足すことはしない（Runtime に Editor の記録の読みを持ち込む。外部計画レビュー 1 巡目も求めていない）。

- **D-7 上書きの層は単位の session の区間で足す。** `ContentDirectorySession` に internal の `AppendOverlayInSection(overlayPath, overlayIdentity)` を置く。上書きを単位の session に足す口はこれだけで、`RegisterVerifiedUnits` の上書きの引数の拒否（Session :200-202）は残す。通る条件: 単位の session、上書きの層がまだ無い、受付が止まっていない、発行中の native の処理と生きている token が 0（最初の load の前であることを前提の検査にする）、上書きの identity が単位の形（`.u.`）でない。外れれば `InvalidConfiguration`。上書きの native は単位の session の native の作り方（`_backendFor`）に上書きの identity を渡して作る（目的 build の上書きのように内で `UnityContentDirectoryBackend` を作らない。判定 C の実機の case の native の包みが上書きの層の登録と load を記録できるようにする。rev.2 の C-7）。区間（main thread、`await` を挟まない）で、gate の `Extend`（単位の登録なので層の種類を問わず延長できる）→ native の登録 → 上書きの root の記録の照合（D-4。記録なし `OverlayBaseMissing`、不一致 `OverlayBaseMismatch`）→ 影の計算 → 層の列と影の copy-on-write の差し替え → 上書きの root の entry の native の id を単位の id の集合（`_nativeIds`）に足す → 延長の `Commit`。失敗は単位の追加と同じ all-or-nothing（上書きの層を解除して延長を `Dispose`。巻き戻しの解除が失敗したら `Commit` して止めた状態）。影は新しい型を作らず、今の `ComputeShadow` を「上書きでない、公開済みの全ての層の entry のうち、上書きの root の entry と同じ native の id の物」に広げ、`_shadowed` を copy-on-write にする（目的 build の上書きでは公開済みの上書きでない層は base 1 つなので、答えは今と同じ）。上書きの後の単位の追加（`AppendUnits`）は、上書きの root の id が `_nativeIds` に入っているので、今の重なりの検査（:294）がそのまま足す単位の root と上書きの root の重なりを拒む（`EntryAmbiguous`。D-1）。通った単位の層に影は生じないので、追加で影を計算し直さない。理由: 単位の session の層は「登録の口の引数だけで決まる」のが今の契約の例外（単位の追加）で、上書きを同じ例外の区間で足すと、gate・lease・解除の台帳・巻き戻しを新しく書かずに済む。最初の load の前に足すので、13 章の「時点」（上書きの登録は最初の load の前）は変わらない。影の規則を base と上書きの組と単位と上書きの組で 1 か所に保つ（A2 のアーキテクチャゲートの指摘）。
- **D-8 解決は上書き → 単位の順、route は上書きの供給元を単位の供給元の前に置く。** 単位の session に上書きがある時、`Resolve` は (logical key, kind, 実効の表現) で、上書きの要求の表現 → key の単位の層の要求の表現（影なら飛ばす）→ 要求の表現が `Full` でなければ上書きの `Full` → 単位の層の `Full`（影なら飛ばす）の順に引く（今の base と上書きの規則で、base を「索引が決める key の単位の層」に置き換えた物）。上書きにだけある root（`NotInBase` の新しい root）は索引に無いので、`FindUnitOf` の前に上書きを引く。**未登録の単位と表現:** 上書きに要求の表現そのものがあれば、key の単位が未登録でも上書きで答える（供給を呼ばない）。上書きに要求の表現が無く、索引がその key の単位に要求の表現（`Full` でない）があると示し、その単位が未登録なら、上書きの `Full` へ落ちる前に未登録の単位の結果を返す（供給が足してから引き直す）。索引がその表現を示さなければ上書きの `Full` → 単位の `Full` へ進む。これで答えは登録した単位の集合に依らない（今の単位の session の不変、Layers :378）。route（`RegisteredDirectoryRoute.TryCreateCore`）は、単位の session に上書きの層があれば、今の目的 build の上書きと同じ形で上書きの供給元（`RegisteredDirectoryProvider(session, overlay: true, …)`。`SourceKind` は `ContentOverlay`）を単位の供給元の前に置き（先頭の snapshot の供給元はその前のまま）、単位の供給元は解決が上書きの層を選んだ要求に `NotFound` を返す（`RegisteredDirectoryProvider` の `Layer.IsOverlay != _overlay` と同じ）。resolver は候補の `SourceKind` が供給元の `SourceKind` と同じことを求める（`ContentResolver.cs:157`）ので、1 つの供給元から 2 種の候補を返さない（A2 の 3 担当の阻害の指摘）。上書きの候補の identity・由来・互換の事実は今の目的 build の上書きと同じ欄（上書きの contentSet・identity・target、digest は空、`RecordedBaseMatch`、`OverlayBase*` の 4 つの事実。`RegisteredDirectoryProvider.cs:87-97`）で、base の値は索引の contentSet と revision（`.u.` なし）にする。上書きの供給元は今 session の `VerifiedRevision` から base の値を読むので、単位の session では `VerifiedUnits` から読む分岐を足す。`ContentDirectorySession.ResolveForLoad` の影の拒否（影の entry の別の表現を選ぶ時の `EntryMissing`）は単位の層にも同じに当たる。
- **D-9 解除の順は層の台帳の逆順のまま。** 台帳は登録の順（起動の組の単位 → 上書き → 後から足した単位）なので、終わりは後から足した単位 → 上書き → 起動の組の単位（子 → 親）の順に解除する。順を変える口は足さない。
- **D-10 入口は拒否を外し、上書きの段に単位の base を渡す。** `PlayEntryDecision` は単位の候補で経路 Built + open scenes・Built + local edits を拒まない（rule の値 `UnitRevisionCannotCarryScenes` は enum に残し、出さない。record に残った古い値を読めるようにする。enum の順は動かさない）。上書きの段は単位の候補なら `SampleGameContentBuild.OverlayPorts` の単位の overload で `ContentUnitOverlayBase` を作り、計画が `BuildRequired` の時だけ上書きの 2 key と D-6 の key を足す。D-6 の key の名前と値は Framework の Editor の公開の 1 か所 `ContentOverlayPlayConfig` に置く（`UnitOverlayBaseUnitsKey`。Runtime の正本の公開し直し）、値は計画が持つ: `ContentOverlayPlan` の public の読み取り専用の欄 `UnitOverlayBaseUnitsValue`（`RequiredBaseUnits` を登録の順にそのまま `,` で連ねた値。`RequiredBaseUnits` が無い計画では null）。SampleGame の上書きの段の単位の overload の Plan の port は、この欄を要約（`PlayEntryOverlayPlanSummary` の新しい欄）にそのまま写し、値を作らない。入口は要約の値が null でない `BuildRequired` の時に key を置く。**置き場の理由（rev.4。A3 の採否 D4-6）:** rev.3 の `UnitOverlayBaseUnitsValue(ContentOverlayPlan)` は `OneStarMaker.Editor` の `ContentOverlayPlayConfig` にあり、その asmdef は `OneStarMaker.Build.Content` を参照しない（asmdef の参照は足さない）。B は生の list を 2 つ受ける関数に変えたが、それでは呼び手がどの list を渡すかを決め、bootstrap の組を渡す誤りを AC も M も捕まえない。値の規則を計画の型の隣（`RequiredBaseUnits` と同じ型）に置けば、入口と実機の case は計画の欄を読むだけになり、受け渡しは要約への 1 つの写しだけになる（今の `OverlayRootKeys` の写しと同じ形。`Prepare` を通らないので判定 C の実機の case は通さず、実際の Play ボタンの実証は S4-4b-5 に残す。§5「判定 C が証明する範囲」）。SampleGame の入口と判定 C の実機の case が同じ計画の欄で key を作り、test が値を写し直さない（受け渡しの誤りと製品の誤りを区別できなくなる。rev.2 の C-5）。`NotRequired`・`UnbuildableOnly` は今のまま上書きの key を足さず、単位の Play（S4-4b-3 の置く値）に複製を載せる。経路 Built + open scenes は上書きの段を持たないので、単位の置く値に複製の key を足すだけ（Runtime の route は単位の session に snapshot の供給元を先頭に置く形を既に持つ。`RegisteredDirectoryRoute.TryCreateCore`）。新しい key は上書きの key と同じく `LocalEditsPlayConfigKeys`（`PurposeLaunchSettings.cs:134-135`）に入れ、利用者が明示した値との競合の検査に掛ける。record は単位の Play の欄（`contentForm`・`indexSha256`・`candidateSource`・`bootstrapUnits`）に `overlayBaseUnits`（D-6 の key の値）を足す。上書きの突き合わせ（計画した identity と登録の行の identity）は今のまま。
- **D-11 遊べる Player の上書きは変えない。** `PlayerOverlayLaunch` は目的 build の install（Player 自身の build）だけを base にし、単位の base を受けない。`SampleGameContentBuild.OverlayPorts` の目的 build の overload と Planner の目的 build の overload の振る舞いを変えない。

### 2.4 このスライスの問いと、進める最低条件

- **このスライスが答える問い:** 単位に分けた base に手元の上書きを重ねた Editor の Play で、上書きの要る単位を起動の時に上書きより先に揃え、それ以外の単位を Play の途中で後から足す形（D-1・D-5・D-6）が、同じ source の状態の目的 build に重ねた時と同じ版と分類を返し、後から足した単位が上書きの版を隠さないか。
- **不変条件:**
  - **I1 上書きの版を隠さない。** 上書きの登録中、上書きの root の key と、上書きに入れた root（作り直した root）が編集した asset を参照する経路は、Play の途中にどの単位を足しても上書きの版を返す。**例外（今の契約）:** 作り直せない root（`SourceAbsent` 等。13 章「作り直せない root」）は base の版のまま読まれ、その root が直接参照する編集した asset も base の版になる（E3 の `SceneU2`）。これは計画が分類して入口が示す既定の base の参照で、意図しない縮退ではない。I1 が禁じるのは、計画が上書きに入れた root と編集した asset を key で引く経路が、単位の追加・登録の順・解決の順のために base の版になること。崩しうる経路: (a) 起動が上書きを起動の組の残りより先に足す（D-6 の順の誤り）、(b) R の導出が上書きの root の持ち主の単位だけを数え、作り直せない root の単位に写った編集した asset を落とす（E3 の形）、(c) R の導出が記録の和の欠けを「要る単位なし」と読む、(d) 追加の検査が上書きの root の id と比べない、(e) 解決が上書きより先に単位の層を引く（D-8 の順の誤り）、(f) 上書きに要求の表現が無い key で、未登録の単位を待たずに上書きの `Full` へ落ちる（答えが登録した単位の集合に依る。D-8）、(g) 単位の追加の差し替え（`AppendUnits` の copy-on-write）が上書きの層や影を落とす。探索した境界: Runtime の層・session・供給・route と Editor の計画・入口。未確認: Unity が依存の物（root でない物）の id をどの directory で解決するか（Scene の直接参照は Scene の directory の中、`Loadable` の root は後勝ち、prefab の依存は測っていない）。D-5 は編集した asset を持つ単位を全て R に入れるので、この未確認は R の外の編集していない共有の asset の実体にだけ効く（値は同じ）。
  - **I2 記録した base 以外に重ねない。** 上書きの root の記録が単位の revision の（contentSet、revision、target、索引の digest、宣言の名前）と 5 欄とも一致する時だけ登録する。崩しうる経路: 単位の manifest の digest や `.u.` の identity と比べる、宣言の名前を 1 つの単位からしか見ない、目的 build の記録の上書きを単位の base に通す、上書きの段が単位の base の identity を目的 build の形で書く。
  - **I3 影の entry を単位の層から読まない。** 上書きの root の entry と native の id が同じ単位の entry は、loader と content 入口で読まない（record と pin を嘘にしない）。後から足す単位の層は、追加の検査（D-7）が同じ比べ方で重なりを拒むので影を持たない。崩しうる経路: 影を最初の層（`common`）だけで計算する（今の `ComputeShadow` は `Base` だけを見る）、`ResolveForLoad` の影の拒否が単位の層を見ない、上書きの root の id を `_nativeIds` に足さず追加の検査が上書きと比べない。
  - **I4 黙って縮退しない。** 上書きの key がある Play は、上書きの層を登録できなければ起動の失敗で、単位だけの Play に入らない。記録の和が `Present` でない時、R を少なくしない。入口は計画・記録の読みの例外で、上書きの無い単位の Play の値で Play に入らない（今の `Blocked`）。崩しうる経路: 起動が上書きの段の失敗を握る、供給の失敗を Warning にして進む、入口が記録の写しの欠けを「記録が版 0」や「編集なし」と読む（D-3 は計画の例外にする）。
  - **I5 解除の順と寿命。** 終わりの解除は台帳の逆順（後から足した単位 → 上書き → 起動の組の単位の子 → 親）で、上書きの解除が失敗したら起動の組の単位を解除しない。巻き戻し（上書きの追加の失敗、上書きの後の単位の追加の失敗）は自分の区間で登録した層だけを逆順に外し、登録済みの層と session はそのまま（区間の失敗の後の起動は失敗で終わる）。崩しうる経路: 上書きを `_ledger` の末尾でなく別の所に置く、上書きの追加の延長を `Dispose` せずに lease を残す、起動の段の待ち（D-6 の (2)）の前に `onInstalled` を呼ばず、Play 停止が登録と gate を残す、起動の失敗の close の解除の失敗を保留に渡さない。
  - **I6 今の経路を変えない。** 目的 build に重ねる上書き（Editor の Play と遊べる Player）、上書きの無い単位の Play（S4-4b-3）、単位の取得の `AcquireAsync` の意味は今と同じ答えを返す。崩しうる経路: Planner の芯の切り出しで目的 build の読みの検査（`ReadBase` の contentSet・revision・target の照合）を落とす、`ContentOverlayStartup.Decide` の installed の pair の要求を緩める、`ContentUnitStartup` の排他から digest の key まで外す。
- **成立条件:**
  - **S1 計画の同値:** 同じ source の状態から目的 build と単位の revision を作り、同じ手元の編集で計画すると、上書きに入れる root の集合、作り直せない root の集合と理由、計画の状態が同じになる。
  - **S2 起動の組:** 起動の組は D-5 の規則どおりで、上書きの層より前に登録される。bootstrap の組の外の単位が起動の組にあれば、起動の段で供給が取得して足す。
  - **S3 Play の答え:** 上書きの版が上書きの root の key（と編集した asset を直接参照する上書きの Scene）から出て、起動の組の外の単位を後から足す前と後で同じ版のまま。後から足した単位の Scene と asset、base だけの root、上書きにだけある root が正しい版と値で読める。
  - **S4 記録の写し:** 取得の操作が全ての単位の記録の写しを置き、計画はそれを索引の digest で照合して使う。閉包の記録が版 0 の単位があれば記録の和は `Missing` で、R は全ての単位になる。記録そのもの（`transport.json`）が無い単位があれば、入口は `Blocked` で取得のやり直しを案内する。
  - **S5 経路 Built + open scenes:** 単位の base で、開いている Scene の複製が届き、他の単位は要求の時点で足される。
  - **S6 終わり:** close の後の native の一覧は 0 件で、同じ process の次の Play（上書きあり）が成り立つ。

### 2.5 受け入れ条件

軸は 4 つ: **D**（配信: 記録の写し）、**P**（計画: 記録の和・R・上書きの記録）、**R**（Runtime: 起動・登録・影・解決・追加・解除）、**E**（入口: 判定・置く値・record）。各 AC の検証は offline の test（EditMode、fake の native と取得元）か、判定 C の実機の case（§5 の E1〜E4）で、AC の小項目ごとに test の完全名か case の欄を判定 C の表で結ぶ。

- **AC-D1（S4、I6）** `StoreUnitRecordsAsync` は索引の全ての単位の `transport.json` を置き、各写しの SHA-256 は索引の `manifestSha256` と等しい。content の file を開かない（取得元の fake が開いた相対 path の一覧に `content/` が無い）。digest の合わない bytes は置かず、その単位は結果に失敗として残り、他の単位の写しは置く。同じ bytes が既に在れば書き直さない（mtime が変わらない）。予約は使用量に数え、予算が足りない時に呼び手が渡した組の単位を追い出さない（`BudgetUnsatisfied` で写しを置かずに終わる）。失敗例: 索引の digest でなく受信した bytes の hash で照合する実装は、改ざんした bytes を置くので落ちる。
- **AC-D2（S4）** `ReadUnitRecords` は写しか installed の `transport.json` を索引の digest で照合し直し、合わない・無い単位を「記録なし」で返す（写しを書き換えた fixture で「記録なし」）。その revision の最後の単位を追い出す transaction で写しの directory も消え、使用量から引かれる。
- **AC-D3（I6）** `AcquireAsync`・`AcquireLeasedAsync` の結果・開く path・写しは今と同じ（既存の test が今のまま通る。新しい口を呼ぶのは Editor の単位の段だけ）。
- **AC-P1（S1）** 合成の場合 P-A〜P-G（§5「照合の方式」）で、同じ `OverlayPlanWorld` の source の状態から作った目的 build の manifest と、それを単位に分けた記録（test が publisher の絞り方 `StageDirectory` と同じ規則で作る。group は単位ごとに振る）を計画に渡すと、上書きの root の集合（`NotInBase` の印を含む）・作り直せない root と理由・状態が等しく、どちらも §5 の表の期待と等しい。期待は計画の method で算出しない。失敗例: 1 つの単位の記録だけを読む実装は他の単位の root を `NotInBase` で上書きに入れ、group を比べる実装は正しい記録を `Invalid` にして、どちらも落ちる。
- **AC-P2（I4、S4）** (a) 1 つの単位の閉包の記録が版 0・未対応・壊れている時、計画は同じ状態の目的 build と同じ分類（`RecordMissing`・`RecordUnsupported`・`RecordInvalid`）を返し、`RequiredBaseUnits` は索引の全ての単位（登録の順）になる（P-F・R-E）。(b) 単位の間で同じ path の `sourceFiles` の sha256 が違う、同じ GUID の asset の path が違う、宣言の名前が違う記録は `Invalid`。同じ GUID の asset が単位ごとに別の group に入るだけの記録は `Invalid` にしない。(c) 単位の記録そのもの（`transport.json`）が「記録なし」の単位があれば、計画は例外で止まり、理由に単位の名前を含む（分類を返さない）。
- **AC-P3（S2、I1）** `RequiredBaseUnits` と `UnitOverlayBaseUnitsValue` は合成の場合 R-A〜R-F（§5）の期待（起動の組と key の値）と等しい。少なくとも、(R-B) 編集した asset が上書きの root の持ち主でない単位にだけ写っている時（その単位の root は作り直せない）、その単位が入る。(R-F) 編集の無い asset を手元で新しく root に選び（`NotInBase`）、その asset が既存の単位の閉包に入っている時、その単位が入る。(R-C) 編集の無い計画（`NotRequired`）と `UnbuildableOnly` では `RequiredBaseUnits` を出さない（上書きを作らない）。失敗例: 上書きの root の持ち主だけを数える実装は R-B で、G を `Changed`・`Moved` だけから作る実装は R-F で落ちる。
- **AC-P4（I2）** 単位の base で build した上書きの root の記録は、（contentSet、revision、target、索引の digest、宣言の名前）を持つ（`BaseRevision` に `.u.` を含まない）。再利用の key は単位の base の identity から作られ、索引の digest が違えば再利用しない。目的 build の上書きの記録・再利用の key・Player の上書きは今と同じ bytes（既存の test）。
- **AC-R1（I2）** 単位の session の `AppendOverlayInSection` は、記録の 5 欄が `VerifiedUnits` と宣言の名前に一致する時だけ層を公開する。1 欄ずつ変えた 5 件と、目的 build の記録（manifest の digest）を持つ上書き、記録の無い上書きは、それぞれ `OverlayBaseMismatch`（違う欄の名前を理由に含む）・`OverlayBaseMismatch`・`OverlayBaseMissing` で失敗し、native の登録は巻き戻され（fake の native の登録の一覧が元に戻る）、延長は返され、session は単位の session として使える。単位でない session・2 回目・止めた session・発行中の処理か生きている token がある session・`.u.` の identity の上書きは `InvalidConfiguration`。登録中は上書きの path と単位の path の削除の許可（`TryAcquireDelete`）が拒まれる。
- **AC-R2（I3）** 上書きの root と同じ native の id の entry を `common` でない起動の組の単位（例: `U1`）に置いた時、loader と content 入口はその entry を読まず、影の entry の別の表現を選ぶ要求は `EntryMissing`。`common` の entry の影も今と同じに掛かる。目的 build の上書きの影は今と同じ（既存の test）。
- **AC-R3（I1、D-1）** 上書きの後の単位の追加で、足す単位の root の entry の native の id が上書きの root の entry と重なる組は、組の全ての単位を巻き戻して `EntryAmbiguous` で失敗し、上書きの層と登録済みの単位はそのまま使える。重ならない組は通り、通った後も上書きの層・影・上書きの root の id の集合は前と同じ（差し替えで落ちない）。
- **AC-R4（I1、S3）** 単位の session に上書きがある時の解決は D-8 の順: (a) 上書きにある key の要求の表現は上書きから（key の単位が未登録でも供給を呼ばない）、(b) 上書きに無い key は key の単位の層から、(c) 上書きにだけある root は上書きから、(d) 上書きに要求の表現が無く単位の層にある key はその層から（`Full` へ落とさない）、(e) 上書きに `Full` だけがあり、索引が key の単位に要求の表現を示し、その単位が未登録の時は、未登録の単位の結果（供給が足す）で、足した後の答えは (d) と同じ（登録の前後で答えが変わらない）、(f) 索引が要求の表現を示さない時は上書きの `Full`。候補は上書きなら上書きの供給元（`ContentOverlay`）から上書きの identity・`RecordedBaseMatch`・`OverlayBase*` の 4 事実（base の値は索引の contentSet と revision）で、resolver に `ProviderMismatch` で捨てられない。単位の層なら単位の供給元から今の単位の値で、単位の供給元は上書きを選んだ要求に `NotFound`。失敗例: 単位の層を先に引く実装は (a) で、上書きの候補を単位の供給元から返す実装は `ProviderMismatch` で落ちる。
- **AC-R5（S2、I4）** 起動: (a) 単位の 6 key と上書きの 2 key と `content:unitOverlayBaseUnits` を受け、bootstrap の組の登録 → `onInstalled` の呼び出し → 供給で新しい key の値のうち bootstrap の組の外の単位を足す → 上書きの層、の順に進む（fake の native の登録の列と `onInstalled` の呼び出しを同じ通し番号の列に記録して確かめる。`onInstalled` は最初の `EnsureRegisteredAsync` より前）。(b) D-6 の判定の表の全ての行を 1 件ずつ、`Decide` の行は `Decide` に、`Install` の行（索引に無い単位、bootstrap の組の欠け）は fake の native の `Install` に通し、表の答えと等しい（test の名前に行を書く。`Install` の行は fake の native の登録の一覧が空のままで、`onInstalled` を呼ばない）。少なくとも、正しい設定から新しい key だけを欠いた config が `Rejected` で、同じ設定で新しい key を bootstrap の組だけの値（`common,Boot`。R-D の形）にした config が単位の上書きの Play になり、登録の列に bootstrap の組の外の単位が無く、取得元を開かずに上書きの層を足す対照を持つ。上書きの設定がある config で `onInstalled` を渡さない `Install` は、native の登録の前に `InvalidConfiguration` で拒む。新しい key を空文字にした config は `Rejected`。新しい key だけ（単位の 6 key も上書きの key も無い）の config が `None` でなく `Rejected` になる。(c) `editor:contentOverlayDigest` と単位の key の同時は今のまま `Rejected`。(d) 上書きのある単位の route の配線の行（`FormatWired`）が投げず、上書きの供給元と単位の供給元の id を書く。供給の取得の失敗と上書きの層の失敗は起動の失敗で、session は close され、上書きの無い単位の Play の登録の行と上書きつきの登録の行は出ない。単位の key と上書きの key の無い起動、上書きの key と installed の pair の起動は今と同じ（既存の test）。
- **AC-R6（I5、S6）** 終わり: (a) 起動の組の単位・上書き・後から足した単位を登録した session の明示 close と Play 停止で、fake の native の解除の列が台帳の逆順（後から足した単位 → 上書き → 起動の組の子 → 親）。(b) 上書きの解除を失敗させると起動の組の単位を解除せず、今の巻き戻しの保留に渡る（`HasPendingRollback` が真で、次の登録が再試行の後に通る）。(c) 上書きの追加の巻き戻しの解除の失敗は止めた状態（13 章「単位の追加」の (iv) と同じ）。(d) 起動の段の待ち（D-6 の (2)）を `onInstalled` の後に供給の保留点 `InstallHoldForTest` で止めて Play を止めると、native の一覧は 0 件、上書きは登録されず、gate の登録は返る。(e) 起動の段の上書きの層の失敗で close の解除が失敗した時、巻き戻しの保留に渡り、同じ process の次の登録が再試行の後に通る。
- **AC-E1（D-10、I6）** 単位の候補で経路 Built + local edits・Built + open scenes の判定は拒まず介入する。目的 build の候補の判定の行と置く値、単位の候補の経路 Built の判定と置く値は今と同じ（既存の test の期待のまま）。enum `PlayEntryRule` の値と順は変わらない。
- **AC-E2（D-10）** 単位の候補の経路 Built + local edits で、計画が `BuildRequired` の Play は上書きの 2 key と `content:unitOverlayBaseUnits`（計画の `UnitOverlayBaseUnitsValue` の値。その欄は offline の計画の test（AC-P3）で R-A・R-B・R-D・R-E・R-F の計画から §5 の表の値と等しく、R-C では null）を、単位の置く値と 1 回の ledger で置く。入口の test は、要約の値が `common,Boot`（R-D の形。bootstrap の組だけ）の `BuildRequired` の Play で、key が在り値が `common,Boot` と等しいことを確かめる。置く値の全ての key の値は空でない（環境変数は空文字を運べない。§6 の事実）。`NotRequired`・`UnbuildableOnly` は上書きの key と新しい key を置かない。計画・記録の読みの例外（AC-P2 の (c) を含む）は `Blocked` で、どの key も置かない。利用者が新しい key を明示した Play は今の上書きの key と同じく競合の検査に掛かる。record は `overlayBaseUnits` を持つ（目的 build と上書きの無い Play では空）。
- **AC-E3（S4）** 取得の操作の単位の段は、組の取得が `Acquired` の後に記録の写しを置く。写しの失敗と取消は取得の状態を変えず、Warning と取得の attempt に残る。組の取得が失敗した時は写しを置かない。写しの欠けた cache で取得の操作をやり直すと写しが置かれ、次の計画が通る（AC-P2 の (c) の `Blocked` からの回復）。
- **AC-E4（S5）** 単位の候補の経路 Built + open scenes は、単位の置く値に複製（snapshot）の key を足して置く（`PurposeLaunchSettings` の置く値の検査）。その起動の session の route（`RegisteredDirectoryRoute.TryCreate`）は snapshot の供給元を先頭に置き、開いている Scene の key は snapshot から読み（供給を呼ばない）、他の key は単位の供給元から読む（未登録なら供給が足す）。
- **AC-X1（S1〜S3、S6。実機）** §5 の E1〜E4 の case の表の全ての欄が期待と一致する（判定 C が取る）。
- **AC-X2（機械検査）** `contract-audit`・`docs-audit` が通り、新しい・編集した `.cs` の先頭に `#nullable enable`、`record` なし、Runtime の asmdef に `UnityEditor` なし、asmdef の参照の追加なし。

### 2.6 スライス分割の判断（A1 の終わり）

- 契機: 独立した変更理由が混在する（配信の記録の写し、Editor の計画、Runtime の層、入口）。高リスクで独立に失敗しうる未知がある（E1 の「同じ id を持たない単位を上書きの上に足しても上書きの版は変わらない」）。
- 判断: 分けない。理由: (1) 4 つの軸はどれも「単位の base に重ねた Play が成り立つか」の 1 つの問いの部品で、どれか 1 つだけを先に入れても利用者に見える振る舞いが無い（記録の写しだけ、Runtime の口だけでは誰も呼ばない）。(2) E1 の未知は Runtime の口の上で測るのが最短で、製品の口を通さない spike を先に置くと、S4-4b-0 と同じ native の実測をもう 1 回書くことになる。§2.7 の答えの写し方で、E1 の否定は後退先（全単位を起動の時に登録）が回復するかまで同じ case で測り、Unity の事実・原因未確定・実装の欠陥のどれかとして閉じる。(3) S4-4b-3 は 3 つの軸を 1 つのスライスで扱い、軸ごとの AC の表で判定 C が答え分けられた（program の S4-4b-3 の行）。
- program の割り当ての変更: なし。

### 2.7 判定定義と停止規則

判定 C の答えは軸ごとに 3 つ: **成り立つ**、**成り立たない**（NO-GO。戻り先つき）、**分からない**（証拠不足。NO-GO で、設計の答えにしない）。**分からないは「製品の観測まで届かなかった」時だけ**に限る。判定 C は case ごとに、分からないの条件を先に当て、当たらない時に成り立つ・成り立たないの表を当てる。製品の操作が始まった後の失敗・例外・停止・Unity の異常終了・どの版でもない値は、同じ case の対照が成り立っている限り「成り立たない」に入れる（測りたい否定を未判定へ逃がさない）。逆に、対照が崩れた case の主の欄からは、成り立つとも成り立たないとも答えない。

| 軸 | 成り立つ | 成り立たない | 分からない（証拠不足） | 分からない時の出口 |
|---|---|---|---|---|
| D・P・R・E（offline） | AC の小項目ごとに判定 C の表が test の完全名を結び、全 EditMode 回帰の XML でその test が `Passed`。小項目に名指しした M の patch を当てると名指しの test が赤 | 小項目の test が `Failed`（§5 の既知の受容の signature に当たらない失敗は全て含む）。戻り先は B | 小項目に test が無い・XML に無い・`Passed` でない（`Inconclusive`・`Skipped`・`Ignored`）。名指しの M の patch で名指しの test が赤にならない（その test は誤った実装を区別できない） | B に戻して test を足すか強める |
| X（実機 E1〜E4） | case の record の全ての欄が §5 の期待と一致 | 対照の欄が期待どおりの case で、主の欄が期待と違う、製品の要求の開始の行の後に結果の行が無い、値がどの版でもない。戻り先は下の E1 の表と、E2〜E4 は実装の欠陥（B） | record が無い、または製品の要求の開始の行が 1 つも無い。製品の操作の前（fixture の build・publish・取得・patch の適用）で止まった。測定の土台の条件が崩れた（E1 では 3 つの Play の上書きの identity と digest が等しくない）。対照 (a) の値が期待と違うのは土台の崩れではなく、E1 の表の最後の行（成り立たない）で読む。E1 の (b) の読みが native へ行っていない（cache・台帳から返った） | B（driver と case は B の成果物）に戻して直す。対照が崩れた理由が製品の振る舞いと示されたら「成り立たない」へ移す |
| 機械検査（AC-X2） | 通る | 違反 | 走っていない・出力が無い | 走らせる |

- record（case の JSON）と XML が完成していれば、その後の Unity の終了の stall は答えを変えない（[Harness README](../../tools/Harness/README.md#unity終了時の既知native-stallと調査の停止規則)。止めた run も証拠に入れる）。
- **GO:** 全ての軸が「成り立つ」。**NO-GO:** どれかの軸が「成り立たない」か「分からない」。判定 C の結論には、軸ごとの答えと、NO-GO なら理由の種類（成り立たない・証拠不足）を書く。
- **E1 の答えの写し方（D-1 の問い。実装の欠陥と Unity の事実と原因未確定を分ける）:** E1 は同じ case・同じ上書き（Play ごとに上書きの identity と directory の digest を record に書き、3 つで等しいことを対照の条件にする）・同じ要求で 3 つの Play を取る（§5）: **(a)** `U2` を足さずに上書きの root を最初に load する（対照）、**(b)** `U2` を足した後に上書きの root を最初に load する（主）、**(c)** `content:unitOverlayBaseUnits` に `U2` を含め、全ての単位を上書きより先に登録して最初に load する（後退先 (i) の診断。毎回取る。製品の起動の口に key の値を変えて渡すだけで新しい口を足さない）。各 Play で native の記録（登録の順の native の名前、上書きの層の登録の成否とその root の key、要求ごとに load を受けた native の名前と entry の key・kind・表現）を取る。`TexU1` と `GroupData` の欄ごとに:

  | (a) | (b) の値 | (b) の native の記録と offline | (c) | 答え | 戻り先 |
  |---|---|---|---|---|---|
  | 上書きの版 | 上書きの版 | load は上書きの native が受け、登録の順が（起動の組 → 上書き → `U2`） | 上書きの版 | 成り立つ | — |
  | 上書きの版 | 上書きの版 | 同上 | 上書きの版でない・例外・結果の行が無い | D-1 の主の問いは肯定。ただし必須の後退先の診断と S6（同じ process の次の Play）が成り立たないので、軸 X は成り立たない | NO-GO。B で調べる（原因を断定する証拠が無ければ原因未確定のまま） |
  | 上書きの版 | 上書きの版 | load を単位の native が受けた、または登録の順が違う | 任意 | 成り立たない。値が合っても契約（D-6 の順・D-8 の解決）に反する実装の欠陥で、値だけで GO にしない | B |
  | 上書きの版 | base の版 | load は上書きの native が受け、登録の順が（起動の組 → 上書き → `U2`）、上書きの登録は成功してその root に key がある。同じ head で AC-R3・AC-R4 が成り立つ | 上書きの版 | 成り立たない。Unity の事実「同じ id の root を持たない単位を上書きの上に足すと、上書きの root が隠れる」で、後退先が回復することも同じ case で示された | NO-GO。program に事実と後退先（§2.2 の (i)。R を全単位にする `ContentUnitOverlayRequirement` の変更）を書き、Phase A の新しい revision（担当が勝手に後退先を実装しない） |
  | 上書きの版 | base の版 | 同上 | 上書きの版でない | 成り立たない、原因未確定（後退先でも回復しない） | NO-GO。Phase A の新しい revision で原因を調べる所から。program に Unity の制約として確定して書かない |
  | 上書きの版 | base の版 | load を単位の native が受けた、登録の順が違う、上書きの登録が失敗、AC-R3・AC-R4 のどちらかが成り立たない | 任意 | 成り立たない。実装の欠陥（解決・route・起動の順） | B |
  | 上書きの版 | どの版でもない・例外・結果の行が無い | 任意 | 任意 | 成り立たない、原因未確定 | B（切り分けて、Unity の事実なら上の 2 行目の条件を満たす証拠を揃えて Phase A へ） |
  | 上書きの版でない | 任意 | 任意 | 任意 | 成り立たない。後から足す単位の無い Play で上書きが出ないので、D-1 の問いでなく単位の base に重ねる形の実装の欠陥 | B（B が Unity の事実と示したら Phase A） |

  | 上の行のどれにも当たらない観測済みの期待との不一致 | | | | 成り立たない、原因未確定（既定の出口） | B |

  **2 つの問いを混ぜない:** 判定 C の答え（成り立つ・成り立たない・分からない）は「機能が成り立つか」で、表の「Unity の事実・実装の欠陥・原因未確定」は「なぜ成り立たないか」の分類である。原因の分類に証拠が足りない時は原因未確定と書き、答え（成り立たない）を分からないへ下げない。
  版の見分け: `TexU1` は幅と画素の SHA-256（patch が両方を変える。S4-4b-1 の記録の形）、`GroupData` は class（`== null` でなく期待の型）と値の欄。base の版でも上書きの版でもない値は「どの版でもない」。E1 が期待どおりなら、この問いは「成り立つ」で閉じる。
- **E2〜E4 と S6:** 後から足す単位を測る問いを持たない（E2・E3 は起動の組が全単位、E4 は上書きなし）ので、欄の不一致は実装の欠陥（B）。E3 の `SceneU2` の直接参照が base の版なのは期待（I1 の例外）で、上書きの版なら作り直せない root の契約を破る実装の欠陥。
- **停止規則:** 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

### 2.8 ここでは答えない問いと所有する後続

- 遊べる Player で単位の base に上書きを重ねる: S4-5（Player が単位の revision を起動する行）。
- 実際の Play ボタンで、単位の base に経路 Built + local edits（Save・Refresh・SampleGame の `Prepare`・入口の ledger・initializer を通る）と経路 Built + open scenes（複製の取り込みと未取得の単位の要求を 1 回の Play で）を通す実証: S4-4b-5（SampleGame が単位で遊べるようになる行。§5「判定 C が証明する範囲と、残す実証」）。
- SampleGame の単位の宣言と実データでの R の大きさ（`Seasons/Materials/` のような広く共有された asset の編集で R がほぼ全ての単位になるか）: S4-4b-5。R が大きい時の待ちは S4-4b-6。
- HTTP の取得元からの単位の記録の写し: S4-3b-2。
- 記録の写しの掃除の失敗の経路（索引の写しの既知の欠けと同じ形）: S4-3c-2。
- 上書きの積み直しと 2 つ以上の上書き: 行なし（program の行の撤去の条件のとおり、測るまで扱わない）。
- Domain Reload 有効の Play と、起動の段の供給の取得の途中の reload: S4-4d。
- Editor の Play 1 回分の config の層（今の入口が Play へ値を渡せる口は process の環境変数だけで、空文字を運べない。rev.4 は値を空にしない形で避けた）: 後続（行なし）。owner の言葉（2026-12-06）:「後続の案としては専用の設定ファイルかScriptableObjectかつくるかな」。
- 上書きだけが使う script の型（base に無い型）を、上書きの層の上に単位を後から足した後に読むこと（script をまとめた file の native の id が単位の間で衝突する。D-5）: S4-4b-5（SampleGame の実データで script の差が出る行）。今の遊べる Player の上書きでも script の差は止めも知らせもしない（owner の決定、2026-11-24）。

### 2.9 owner の裁定を待つ項目

なし（目的・利用者は program の行と S4-4b-3 の目的の延長で、受け入れ境界・予算・優先順位を変える判断は無い。D-1〜D-11 は担当の決定）。

### 2.10 本文へ転記した実装制約

- 依存は Game → Framework の一方向。asmdef の参照を足さない。
- Unity側の C# で `record` を使わない。新規・編集する `.cs` は先頭に `#nullable enable`。
- 破棄されうる `UnityEngine.Object` に `?.`・`??`・`is null`・`ReferenceEquals` を使わず、`== null`・`!= null`。
- テストで `Task.Delay`・`Thread.Sleep` を使わない（供給の取得の待ちは signal か test の保留点 `InstallHoldForTest`）。
- Editor のコードを Runtime の asmdef に置かない。
- `SceneState` に触らない。
- 公開 API のログ抽象は `ILogger<T>`。
- repo 相対の path は 150 字以内（`tools/path-budget.json`）。

## 3. 責務マップ

行数は base の `wc -l`。予想増分は Phase B の目安。

| file | 責務（変更理由） | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 行数 → 予想 |
|---|---|---|---|---|---|---|
| `Runtime/BuildContent/Distribution/ContentUnitAcquisition.cs` | 単位の取得の公開の口に、記録の写しを置く・読む口を足す | static、呼び出しの間 | `ContentCacheStore`、`IContentArtifactSource` | `StoreUnitRecordsAsync`・`ReadUnitRecords` と結果の型（public） | offline（fake の取得元と temp の cache） | 475 → 560 |
| `Runtime/BuildContent/Distribution/ContentCacheStore.Units.cs` | 写しの置き場の transaction（予約・rename・追い出しと一緒に消す） | cache root、transaction の間 | 今の cache の transaction | internal | offline | 86 → 150 |
| `Runtime/BuildContent/ContentDirectoryLayers.cs` | 単位の登録の解決に上書きを先に引く分岐と未登録の単位の表現の判定、上書きの層の追加、`ComputeShadow` を公開済みの上書きでない全ての層に広げる（`_shadowed` を copy-on-write）、上書きの root の id を `_nativeIds` に足す、登録の順の internal の読み口（台帳の snapshot。test と実機の case の観測用） | session と同じ | `ContentDirectoryIndex`、`BuildContentEntry` | internal | offline（fake の native） | 574 → 660（警報。下に判断） |
| `Runtime/BuildContent/ContentDirectorySession.cs` | `AppendOverlayInSection`（上書きの native は `_backendFor` で作る） | 同上 | 同上 | internal | offline | 680 → 730（警報。下に判断） |
| `Runtime/BuildContent/BuildContentOverlayBase.cs` | 単位の revision の identity との照合の overload | 値 | `VerifiedRevisionUnits` | internal の overload | offline | 106 → 130 |
| `Runtime/Bootstrap/ContentUnitStartup.cs` | 単位と上書きの key の組み合わせの判定（1 か所。D-6 の表の形の行）、`Install` の索引の要る検査（D-6 の表の `Install` の行）と `onInstalled` と上書きの段（起動の組の残りを供給で足して上書きの層を足す）、新しい key の名前の正本 | 起動の間 | session、供給 | internal | offline（今の起動の test の形）と実機の case | 260 → 350 |
| `Runtime/Bootstrap/AbstractApplicationInitializer.cs` | 単位の判定が `None` でない時は上書きの判定を呼ばない、`Install` に `onInstalled`（field に持つ lambda）と `_cts.Token` を渡す、上書きつきの登録の行、`FormatWired` が上書きの供給元を書く | 起動の間 | 上記 | なし | `FormatWired` は offline（AC-R5 の (d)）。他の数行は判定 C で通らない（§5） | 1529 → 1545（既存の警報。配線だけで判断を足さない） |
| `Editor/ContentOverlay/ContentOverlayPlayConfig.cs` | `UnitOverlayBaseUnitsKey` の公開し直し（値は計画が持つ。D-10） | static | Runtime の `ContentUnitStartup`（key の正本） | public | offline（AC-E2） | 48 → 70 |
| `Runtime/ContentResolution/Directory/RegisteredUnitsProvider.cs` | 解決が上書きの層を選んだ要求に `NotFound` | route と同じ | session | internal | offline | 193 → 205 |
| `Runtime/ContentResolution/Directory/RegisteredDirectoryRoute.cs` | 単位の session に上書きの層があれば上書きの供給元を単位の供給元の前に置く | route の生成の間 | session | internal | offline | 192 → 205 |
| `Runtime/ContentResolution/Directory/RegisteredDirectoryProvider.cs` | 上書きの供給元が単位の session では base の値を `VerifiedUnits` から読む | route と同じ | session | internal | offline | 190 → 210 |
| `Editor/Build/Content/ContentUnitBaseRecord.cs`（新） | 索引と単位の記録から 1 つの base の記録を作る（和と group の振り直しと矛盾の検査） | 値 | `ContentRevisionIndex`、`ContentSourceClosureRecord` | internal | offline（bytes だけ） | 0 → 170 |
| `Editor/Build/Content/ContentUnitOverlayRequirement.cs`（新） | 記録の和と計画の結果から起動の組（R と祖先）を導く | static | 記録の和、`ContentRevisionIndex` | internal | offline | 0 → 70 |
| `Editor/Build/Content/ContentOverlayPlanner.cs` | 単位の base の overload、manifest を読んだ後の芯の切り出し | static | 上記 | `Plan(ContentUnitOverlayBase, ...)` と `ContentUnitOverlayBase`（public） | offline（`OverlayPlanWorld`） | 225 → 290 |
| `Editor/Build/Content/ContentOverlayPlan.cs` | `RequiredBaseUnits` と、その値を連ねた `UnitOverlayBaseUnitsValue`（D-10） | 値 | なし | public の読み取り専用の欄 | offline | 277 → 300 |
| `SampleGame/.../PlayEntryDecision.cs` | 拒否の行を外す | — | — | internal | offline | 497 → 490 |
| `SampleGame/.../SampleGameContentBuild.cs`、`PlayEntryOverlay.cs`、`PlayEntryInterceptor.cs` | 単位の base の port（Plan の port は計画の `UnitOverlayBaseUnitsValue` を要約へ写すだけ）、新しい key | 入口の tick | Planner | internal | offline（今の上書きの段の test の形） | 244/236/361 → +60 合計 |
| `SampleGame/.../ContentUnitAcquireStep.cs` | 組の取得の後に記録の写しを置く | 取得の操作の間 | `ContentUnitAcquisition` | internal | offline（`UnitRevisionWorld`） | 135 → 165 |
| `SampleGame/.../PlayEntryRecord.cs` | `overlayBaseUnits` の欄 | record | — | internal | offline | 535 → 545 |

- **行数の警報の判断:** `ContentDirectoryLayers.cs`（574）と `ContentDirectorySession.cs`（680）は既に 500 行を超えている。影の規則は今の `ComputeShadow` を広げて 1 か所に保ち（A2 のアーキテクチャゲートの指摘。単位のためだけの型を作ると、base と上書きの組と単位と上書きの組で影の規則が 2 か所に分かれる）、2 つの file には分岐と区間の手順だけを足す（各 +50〜90）。層の列の解決・影・台帳・区間は同じ変更理由・寿命・テスト方法なので分けない（非分割が妥当）。記録の和と R の導出は変わる理由が違う（publish の形式と Unity の登録の事実）ので別の file にする。`AbstractApplicationInitializer.cs` は既存の警報で、配線と登録の行を足すだけ。
- **置き場:** 記録の写しは Runtime の Distribution（取得と cache の責務で、Editor の型に依らない）。記録の和と R は Framework の Editor（計画の入力で、`ContentSourceClosureRecord` と同じ層）。上書きの層と影は Runtime の BuildContent の層の列（session と同じ寿命）。起動の key の組み合わせの判定は `ContentUnitStartup.Decide` の 1 か所（`ContentOverlayStartup` は変えない）。SampleGame は入口の配線だけ。

## 4. 実装計画

- 順序: (1) Runtime の記録の写しの口（D-2）と test → (2) Editor の記録の和と R と Planner の overload（D-3・D-5・D-4 の書く側）と test → (3) Runtime の上書きの層・影・`AppendOverlayInSection`・解決と route・追加の検査・照合（D-4 の読む側・D-7〜D-9）と test → (4) 起動（D-6）と test → (5) 入口（D-10）と test → (6) 実機の case と driver（§5）→ 動作確認。
- Phase B の開始で `develop` に base を取り直す。base が進んで触る file が変わっていれば、§3 の行数と経路を照合してから始める。
- Phase B から Phase A へ差し戻す条件: §3 に無い公開の型・member・状態・依存・asmdef の参照が要る。D-5 の R が閉包の和から決まらない（単位の directory に閉包の外の物が写る事実が出る）。供給の `EnsureRegisteredAsync` を起動の段で待てない（main thread の継続が起動の段の待ちと競合する等）。
- 対象外を維持する方法: `PlayerOverlayLaunch` と Planner の目的 build の overload の既存の test を変えずに通す。Player の起動の単位の key の拒否の test を変えない。

## 5. テストとレビュー計画

- **単体テスト（offline）:** D は fake の取得元と temp の cache（`UnitOriginFixture` の形）。P は `OverlayPlanWorld` を単位に分けた記録へ広げる（publisher の絞り方と同じ規則で、test 側が目的 build の manifest から単位の記録を作る。期待は §5 の表の値で、計画の method で算出しない）。R は fake の native（`UnitRegistrationFixture`・`OverlayRegistrationFixture` の形）。層を足す口の member の検査（`ContentOverlaySessionTests`・`ContentUnitSessionTests` の既存の test）に D-7 が足す `AppendOverlayInSection`・`AppendOverlay` を足す（rev.4 で本文に写した B 適応）。E は今の入口の test の形（`UnitRevisionWorld`）。
- **差し戻し中の起点 `-Filter`:** `OneStarMaker.Tests.Editor.Build.Units|OneStarMaker.Tests.BuildContent.Distribution|ContentOverlayPlanner|ContentOverlaySession|OverlayRootRecord|ContentSourceClosureRecord|PlayEntryUnit|PlayEntryLocalEdits|PlayEntryOverlay|ContentUnitAcquireStep`（Phase B が新しい test の class 名を足す。C が根拠付きで変更可）。
- **判定必須テスト（GO 候補 head）:** 全 EditMode 回帰（T2、1 回）と、§5 の実機の case E1〜E4（T3、1 回）、誤った実装の patch の検査（M-1〜M-25）。
- **全 EditMode 回帰の適用除外:** なし。既知の受容: content build の staging の `Directory.Move`（`<failure><message>` に `Directory.Move`・`Access to the path`・`is denied` を含む失敗）、`-nographics` の VFX の Inconclusive、XML の後の Unity 終了 stall（`tools/Harness/README.md`）。
- **実機の case（T3。§9.1 の基盤の上。driver は `tools/s44b4-content-unit-overlay.ps1`、class は新しい `ContentUnitOverlayCases`。Domain Reload 無効、`-nographics`、同じ `Library`、手元の directory の取得元）:** 合成 fixture（`common` → `Boot` → `Group` → `U1`、`Boot` → `U2`。`SceneU1`・`SceneU2` は `TexCommon` を直接参照）を、同じ source の状態から目的 build と単位の revision の両方に build・publish し、bootstrap の組だけを取得して記録の写しを置く。手元の編集は固定 patch で当てる（今の `source-cutoff.patch` の形）。計画は製品の `ContentOverlayPlanner.Plan` の単位の overload と目的 build の overload、上書きは製品の `BuildContentCoordinator` で build する。起動は製品の `ContentUnitStartup.DecideFromValues` と `Install`（D-6 の (1)(2) を含む）を通し、単位の 6 key は Build の record の値から（S4-4b-3 と同じ）、上書きの 2 key は上書きの build の結果から、`content:unitOverlayBaseUnits` は計画の `UnitOverlayBaseUnitsValue` を読む（test が値を写し直さない。E1 の (c) だけは計画が出さない値なので、計画の値の末尾に `,U2` を足して作る）。native の包み（`RecordingNative` の形）は登録・解除に加えて `LoadObjectAsync`・`LoadSceneAsync` を受けた native の名前（単位か上書きの identity）と entry の key・kind・表現を通し番号の列に記録する（今の包みは load を記録しない）。
  - **E1（`TexU1` と `GroupData` の値を編集）:** 期待: 計画は `BuildRequired`、上書きの root は `TexU1`・`GroupData`（fixture の YAML で、`GroupData` と `ProbeState` が参照するのは同じ script の guid だけで、互いを参照しない。他の root は `TexU1`・`GroupData` を参照しない）。目的 build の計画と同じ分類、`RequiredBaseUnits` = `{common, Boot, Group, U1}`、key の値は `common,Boot,Group,U1`。同じ process で同じ上書きを使い、次の 3 つの Play を取る（§2.7 の表。各 Play の上書きの identity と directory の digest は等しい）:
    - **(a) 対照:** 起動の段で供給が `Group`・`U1` を足し、上書きを足す（起動の後の供給の組の記録の数は 0 から数え直す）。単位を足さずに `TexU1` と `GroupData` を key から最初に load する: どちらも上書きの版で、load は上書きの native が受ける。
    - **(b) 主:** (a) と同じ起動の後、**上書きの root を最初に load する前に** `SceneU2` を要求して `U2` を後から足す（起動の後の供給の組の記録が 1 件で、その組は `U2`）。その後に初めて `TexU1` と `GroupData` を key から load する: どちらも上書きの版（patch の値）で、`GroupData` は class が正しく（`== null` でなく、型が期待の型）、load は上書きの native が受け、記録に解決が選んだ層（上書き）と供給元（`ContentOverlay`）を残す。登録の順は（`common`・`Boot`・`Group`・`U1` → 上書き → `U2`）。`TexU2` と `SceneU2` の値は base の値。
    - **(c) 後退先の診断:** key の値を `common,Boot,Group,U1,U2` にして起動する（起動の段で `U2` も足し、上書きを最後に足す）。`TexU1` と `GroupData` を key から最初に load する: どちらも上書きの版。Play の途中の追加は 0 件。
  - **E2（`TexCommon` を編集）:** 期待: 上書きの root は `TexCommon`・`SceneU1`・`SceneU2`、`RequiredBaseUnits` = 全単位。Play の途中の追加は 0 件。`TexCommon` を key から読むと上書きの版、`SceneU1`・`SceneU2` の直接参照の色も上書きの版。
  - **E3（`TexCommon` を編集し、`U2` の folder の source を cutoff）:** 期待: 上書きの root は `TexCommon`・`SceneU1`、作り直せない root は `SceneU2`（`SourceAbsent`）、`RequiredBaseUnits` = 全単位（`U2` は閉包に `TexCommon` を持つので入る）。目的 build の計画と同じ分類。Play で `SceneU2` を load した後も `TexCommon` を key から読むと上書きの版。`SceneU2` の直接参照は base の版（13 章「作り直せない root」）。
  - **E4（編集なしで計画が `NotRequired`）:** 期待: 上書きの key を置かず、単位の Play で `SceneU1` を要求すると `Group`・`U1` が足される（S4-4b-3 と同じ）。経路 Built + open scenes の route は AC-E4 の offline の test が持つ（実機の case にしない）。
  - 各 case の終わりに close の後の native の一覧 0 件。E1 の (a)〜(c) は同じ process の続く Play で、(b) の後の (c) が成り立つことが S6（同じ process の次の Play（上書きあり））を兼ねる。
  - 記録の欄（case ごとの JSON。Play ごとに分ける）: 計画の状態・上書きの root（`NotInBase` の印を含む）・作り直せない root と理由（単位と目的 build の両方）、`RequiredBaseUnits` と起動の key の全ての値、上書きの identity と directory の digest、登録の順（D-7 の台帳の snapshot の読み口と native の包みの登録の列の両方）、上書きの層の登録の成否とその root の key、要求ごとに開始と結果の行（通し番号つき。例外は型と文言）・load を受けた native の名前と entry・「その要求が native へ行ったか（cache・台帳から返ったか）」・解決が選んだ層と供給元・値（版の見分けの欄）・実体の同一性、起動の後の供給の組の記録、close の後の一覧の件数。
- **record の書き方（異常終了でも否定を残す）:** case の record は、通し番号つきの行を 1 行ずつ追記して flush する形（JSON Lines）で書き、Play の開始、各要求の開始と結果、各 Play の終わりをその時点で file に残す。終わりにまとめて書く形にしない（(a) の結果を残した後に (b) の要求の開始の直後で Unity が異常終了すると、まとめて書く形では開始の行ごと失われ、成り立たないが「record が無い」（分からない）へ消える）。判定 C は、開始の行があり結果の行が無い要求を「結果の行が無い」と読む（§2.7）。
- **判定 C が証明する範囲と、残す実証:** 実機の case は製品の計画・上書きの build・起動の関数（`Install` の (1)(2)）・session・route・供給・native を通す。通らないのは、Save と Refresh、SampleGame の上書きの段の `Prepare`（SampleGame の `SceneResourceMap` を読むので合成 fixture を選べない）、入口の ledger と `PurposeLaunchSettings` の置く値から config を読む initializer の数行（`onInstalled` の lambda と 2 つの log の行）、実際の Play ボタン。これらは offline の test が持つ: 入口の判定・置く値・1 回の ledger・record（AC-E1・AC-E2。今の入口の test の形）、key の値の関数（AC-E2）、key の判定の表（AC-R5 の (b)）、配線の行（AC-R5 の (d)）。入口と起動は key の名前と値の関数を Framework の 1 か所で共有するので、間の受け渡しは offline の両側の test で閉じる。実際の Play ボタンで単位の base に上書きを重ねた Play を通す実証は、SampleGame が単位で遊べるようになる S4-4b-5 に送る（§2.8）。Built + open scenes の実機の Play も同じ理由で S4-4b-5 に送り、本スライスは AC-E4 の offline の置く値と route の test で閉じる（複製の供給元は initializer の `WireContentResolution` が Editor の時だけ作り（:916-926）、実機の case は initializer を通らない）。
- **誤った実装の patch の検査（判定 C。凍結版から判定 C が書く。期待: 各 patch で名指しの test か E の欄が赤）:** M-1 R を上書きの root の持ち主の単位だけにする（E3・AC-P3 の R-B が赤）。M-2 起動が上書きを先に足し、起動の組の残りを後で足す（E1・E3・AC-R5 が赤）。M-3 解決で単位の層を先に引く（AC-R4 の (a)・E2 が赤）。M-4 影を `common` の層だけで計算する（AC-R2 が赤）。M-5 上書きの root の id を `_nativeIds` に足さない（AC-R3 が赤）。M-6 照合の digest を bootstrap の単位の manifest の digest にする（AC-R1・AC-P4 が赤）。M-7 記録の和で 1 つの単位の記録だけを読む（AC-P1 が赤）。M-8 記録の和が `Missing` の時 R を空にする（AC-P2 の (a)・R-E が赤）。M-9 上書きを台帳の先頭に入れる（AC-R6 の (a) が赤）。M-10 起動が上書きの層の失敗を握って単位だけの Play に入る（AC-R5 が赤）。M-11 `StoreUnitRecordsAsync` が受信した bytes の自前の hash で照合する（AC-D1 が赤）。M-12 入口が `NotRequired` でも上書きの key を置く（AC-E2 が赤）。M-13 記録の和で group を比べて矛盾にする（AC-P1・AC-P2 の (b) が赤）。M-14 上書きに `Full` だけがある key で未登録の単位を待たずに上書きの `Full` を返す（AC-R4 の (e) が赤）。M-15 `Install` が `onInstalled` を起動の段の待ちの後にだけ呼ぶ（AC-R6 の (d) が赤）。M-16 G を `Changed`・`Moved` だけから作る（AC-P3 の R-F が赤）。M-17 記録そのものが無い単位を版 0 と読む（AC-P2 の (c) が赤）。M-18 上書きの 2 key があり新しい key が無い config を bootstrap の組だけと読む（AC-R5 の (b) の欠けの行が赤）。M-19 新しい key の存在を `present` に入れず、新しい key だけの config を `None` にする（AC-R5 の (b) が赤）。M-20 `FormatWired` が上書きのある単位の route で `route.Provider` を読む（AC-R5 の (d) が赤）。M-21 上書きの native を `_backendFor` でなく `UnityContentDirectoryBackend` で作る（AC-R1 の fake の native の登録の一覧が赤）。M-22 計画の `UnitOverlayBaseUnitsValue` が `RequiredBaseUnits` から bootstrap の組を除いて連ねる（rev.3 の形。AC-P3 の R-A〜R-F の key の値が赤）。M-23 `Install` が値の bootstrap の組の包含を確かめない（AC-R5 の (b) の `Install` の行が赤）。M-24 `Install` が値の単位の索引への所属を確かめない（AC-R5 の (b) の `Install` の行が赤。登録の一覧が空でない）。M-25 入口が要約の値が bootstrap の組だけの時に key を置かない（AC-E2 の `common,Boot` の Play が赤）。M の検出の根拠は振る舞いの test の失敗に置き、順序の assert に置かない（program「S4-4b-3 から移送した入力」の (2)）。M を判定 C の実行担当の worktree（HANDOFF だけが違う commit）で流した時は、元の head との差が HANDOFF だけである `git diff --stat` を evidence に入れる（同 (1)）。構造レビューと機械検査の生の出力を evidence bundle に入れる（同 (3)）。
- **照合の方式:** 判定 C の offline 実行（判定 C が凍結版の本文から照合 script を書く）。合成の場合の期待（A3 で凍結）:

| 場合 | 条件（記録の和の root: `common` の `ProbeState`、`Boot` の `Boot`・`TexCommon`、`Group` の `GroupData`、`U1` の `SceneU1`・`TexU1`、`U2` の `SceneU2`・`TexU2`。閉包は fixture の参照どおり（`SceneU1`・`SceneU2` → `TexCommon`、`GroupData`・`ProbeState` → 同じ script、`Boot` は `TexCommon` を参照しない）で、他の単位の root の asset も越えて続く。索引の単位の並び（登録の順）は `common`・`Boot`・`Group`・`U2`・`U1`（深さ → 名前の ordinal。rev.5 で直した）。bootstrap の組は `{common, Boot}`（`Boot` と祖先）） | 期待 |
|---|---|---|
| P-A | 編集なし | `NotRequired`、上書き root なし、作り直せない root なし |
| P-B | `TexU1` を変更 | `BuildRequired`、上書き `{TexU1}`、作り直せない なし |
| P-C | `TexCommon` を変更 | `BuildRequired`、上書き `{TexCommon, SceneU1, SceneU2}` |
| P-D | `TexCommon` を変更、`U2` の source なし | `BuildRequired`、上書き `{TexCommon, SceneU1}`、作り直せない `{SceneU2: SourceAbsent}` |
| P-E | 手元に新しい root `TexNew` を `Group` の folder に足す（宣言の選択に入る） | `BuildRequired`、上書き `{TexNew}`（`NotInBase` の印つきで、拒まれずに上書きに入る。今の目的 build の規則と同じ） |
| P-F | `U2` の閉包の記録が版 0（`sourceFiles` はある）、`TexU1` を変更 | 同じ状態の目的 build（閉包の記録だけ版 0）と同じ分類（`RecordMissing` の規則）。上書きに `TexU1` が入る |
| P-G | offline の `OverlayPlanWorld` だけの場合: base で `U1` の root の依存（root でない asset）だった `X` を、手元の選択で新しく root に選ぶ。編集なし | `BuildRequired`、上書き `{X}`（`NotInBase`。`X` を参照する root は編集が無いので作り直さない） |
| R-A | P-B | `{common, Boot, Group, U1}`、key の値 `common,Boot,Group,U1` |
| R-B | P-D | 全単位 `{common, Boot, Group, U1, U2}`（`U2` は `TexCommon` の写しを持つ）、key の値 `common,Boot,Group,U2,U1` |
| R-C | P-A | 出さない |
| R-D | P-E | `{common, Boot}`（`TexNew` はどの単位の閉包にも無いので R は空で、起動の組は bootstrap の組だけ。folder の持ち主の単位 `Group` は入らない）。key の値は `common,Boot`（空でない） |
| R-E | P-F | 全単位、key の値 `common,Boot,Group,U2,U1` |
| R-F | P-G | `{common, Boot, Group, U1}`（`X` は `U1` の閉包に在る）、key の値 `common,Boot,Group,U1` |

  起動の組は `RequiredBaseUnits` に bootstrap の組を足した値ではなく、`RequiredBaseUnits` 自身が WithAncestors(bootstrap ∪ R) である（D-5）。`content:unitOverlayBaseUnits` は `RequiredBaseUnits` を登録の順にそのまま連ねた値（D-6。rev.4）。
- **判定 C の照合 script:** 判定 C の offline 実行。機械向けの期待値 file を git にも Phase A snapshot にも置かない（上の表が人間の読む正本）。
- **照合の試行:** 実施済み（§5.1 の末尾）。
- **機械検査:** `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、offline の .NET テスト（CI）。
- **操作・実行時・目視の検証経路:** 上の実機の case の driver を判定 C の実行担当が流す（画像の判断なし。値と同一性の比較だけ）。動作確認は Phase B の head で E1 を 1 回（B 以外の実行担当）。
- **未知の操作経路:** 起動の段で供給の取得を待つこと（D-6）は今の起動に無い。未確認。初回確認は Phase B の offline の起動の test と動作確認の E1。不成立なら §4 の差し戻しの条件。
- **人間の判断が必要な条件:** なし。
- **高コスト証拠:** なし（実機の case は数分の batch）。
- **A0/A1 主担当・モデル・ベンダー:** Claude（Anthropic）、本 session。
- **独立レビュー・証拠の監査の担当:** Phase A〜C に関与していない系列を優先する（Codex が使えればそれ、無ければ未関与の Claude の新しい session で `独立性制約あり`）。Phase B の開始時に選ぶ。
- **独立性の推奨を満たせない場合の記録:** 同じ系列なら共通の盲点がありうることを 1 行で書く。

### 5.1 A2 の独立レビューと A3 の採否

- **A2 の入力版:** 固定 base `0ab96e51`（clean な detached checkout）と、checkout の外の本書の固定 copy（A1 初稿、sha256 `8d0215c40eb67b3bfaff21a04fd9175f930e2a460d6627337123f59a35fc6476`）。目的レビューは §1 の目的と利用者の原文だけ（sha256 `423db4b2df128ded6ce8cdb17193cc7b104ca5b8163d22af575ffa5db58c42d2`）。各担当は読む前に HEAD・clean・hash を照合した（全員一致と報告）。
- **担当（全て Claude Opus 5.5 の別の subagent。起草と同じ model の別 session なので `独立性制約あり`。共通の盲点がありうる）:** (1) 目的レビュー（ファイルを読まない）、(2) アーキテクチャゲート、(3) A0（§1）だけから代替構成を出す担当（§0 と §2 以降を読まない）、(4) Runtime の軸の反証、(5) 配信・計画・入口の軸の反証。(4)(5) の prompt は「計画の変更は実装済みと仮定し、契約内の順序で不変条件を破れるか・誤った実装が GO になるか」に枠を固定した。互いの所見は渡していない。
- **(1) 目的レビュー:** 保証すべき物（同じ経路で同じ結果、後から足した単位が隠さない、分類の一致、記録した base 以外に重ねない、Play の前の取得は最小、部分 checkout でも同じ、差を観測できる）は初稿の I1〜I6・S1〜S6 に全てある（「観測できる」は AC-P1 の目的 build との比較と E の記録の欄）。作らない物（単位用の経路・入力・規則・一括取得・自動修復・source を求める仕組み・publish の形式の変更）は初稿も作らない。「全単位の一括取得を作らない」は、記録の和が `Present` でない時に R を全単位にする D-5 と関わるが、これは要るか示せない時に正しさを保つ後退で、取得の機構を足すのではない（供給の既存の口で足す）ので変えない。初稿に無い保証も、初稿が作る要らない物も無かった。
- **(3) 代替構成:** 推した案 B（衝突する単位を起動の時に、残りを後から）は初稿と同じ形で、記録を全単位の `transport.json` だけ取って索引の digest で検証する点も D-2 と同じ。採用した物: script をまとめた file の衝突（単位の間で同じ id・違う bytes）を R に数えるかの未知 → R に数えない理由を D-5 に書き、E1 に `GroupData`（script を持つ物）の欄を足して上書きの上に単位を足した後の class と値を測る。上書きだけが使う型は §2.8 へ送る。不採用: 案 B の「上書きの file の名前と native の file id の突き合わせ」（R は GUID の閉包から導くので file の名前を使わない）、「起動が同じ関数で R をやり直す」（Runtime に Editor の記録の読みを持ち込む。起動は入口が置いた集合を供給で足し、上書きの登録の照合が base を守る。R の誤りは追加の検査（D-7）が root の重なりで検出する）。案 C（追加を禁止）は §2.2 の (iii) と同じ理由で退けた。
- **採否（指摘ごと）:**

| # | 担当 | 指摘 | 採否と反映 |
|---|---|---|---|
| A-1 | (2)(4)(5) | **阻害:** D-8 の「route は単位の供給元 1 つ」は resolver の「候補の `SourceKind` = 供給元の `SourceKind`」（`ContentResolver.cs:157`）で上書きの候補が全て捨てられる。互換の規則の `OverlayBase*` の 4 事実にも触れていない | 採用。D-8 を、上書きの供給元を単位の供給元の前に置く形（目的 build の上書きと同じ）に直し、事実の欄と base の値を書いた。§3 に route と directory の供給元を足した。AC-R4 に `ProviderMismatch` の失敗例 |
| A-2 | (5) | **阻害:** D-3 の「同じ GUID の asset が違う group」を矛盾にすると、group は単位ごとに振られるので正しい記録が必ず `Invalid` になる | 採用。D-3 を「和を取って group を振り直し、`Read` の検査に通す。比べるのは GUID と path」に直した。AC-P2 の (b)、M-13 |
| A-3 | (2)(4)(5) | 後から足す単位の影は追加の検査で構成上いつも空。AC-R2 の後半は空振りで、kind をまたぐ例は正しい実装でも成り立たない | 採用。D-1・D-7・I3 に「追加を通った層に影は生じない」と書き、AC-R2 の後半を消した。上書きの root の id を `_nativeIds` に足して今の検査を防御に使う（M-5 を差し替え） |
| A-4 | (2) | 新しい型 `ContentUnitOverlayState` は影の規則を 2 か所に分ける | 採用（案 a）。型を作らず `ComputeShadow` を公開済みの上書きでない全ての層に広げ、`_shadowed` を copy-on-write にする。§3 から型を消した |
| A-5 | (2) | key の組み合わせの規則が `ContentOverlayStartup` と `ContentUnitStartup` と initializer に散る | 採用。D-6 で判定を `ContentUnitStartup.Decide` に集め、initializer は単位の key がある時に上書きの判定を呼ばない。`ContentOverlayStartup` は変えない |
| A-6 | (2) | 上書きの入口が `RegisterVerifiedUnits` の引数と `AppendOverlayInSection` の 2 つになる | 採用。D-7 で拒否を残し、口は `AppendOverlayInSection` だけ |
| A-7 | (2) | `ReadUnitRecords` は internal にできる、`FindMismatch` の新しい overload は要らない、D-2 の「同じ transaction」は記述が矛盾 | 採用。D-2・D-4 を直した |
| A-8 | (2) | R の導出を記録の和から分ける | 採用。`ContentUnitOverlayRequirement`（新しい file）。E1 の否定の後退先も R だけを変える |
| A-9 | (2) | 登録の行は initializer で出す | 採用（D-6） |
| A-10 | (4) | 起動の段の待ちの間に誰も session を持たず、Play 停止で登録と gate が残る。起動の失敗の close の解除の失敗が保留に渡らない | 採用。D-6 で起動を 2 段に分け、(1) の直後に initializer が session を持ち、(2) を `_cts.Token` で待つ。AC-R6 の (d)(e)、M-15、I5 の経路 |
| A-11 | (4)(5) | E1 は 2 回目の読みが cache から返るので「隠れた」を観測できない。否定の写し方が実装の欠陥と区別できない。供給の組の記録の数は起動の段の分も数える | 採用。E1 を「上書きの root の最初の load を `U2` を足した後に置く」「native へ行ったか・選んだ層と供給元を記録」に直し、組の記録は起動の後から数える。§2.7 の否定の条件に (1) 選んだ層が上書き、(2) AC-R3・AC-R4 の合格を足した |
| A-12 | (4) | 上書きに `Full` だけがある key で未登録の単位の要求の表現を待たずに `Full` を返すと、答えが登録した単位の集合に依る | 採用。D-8 に索引の表現で判定する規則、AC-R4 の (e)(f)、M-14 |
| A-13 | (4) | 登録の順を読む口が無い | 採用。§3 の Layers の行に台帳の snapshot の internal の読み口 |
| A-14 | (4) | 最初の load の前を検査に、`.u.` の上書きを拒む、削除の許可の拒否を AC に | 採用。D-7・AC-R1 |
| A-15 | (5) | 記録そのものが無い単位は `sourceFiles` も欠け、版 0 と同じ分類にならない。古い cache で余分な上書きができる | 採用。D-3 で計画の例外にして入口は `Blocked`（取得のやり直しを案内）。版 0 だけを `Missing`。P-F を「`U2` の閉包の記録が版 0、`TexU1` を変更」に直した。AC-P2 の (c)、M-17 |
| A-16 | (5) | S5（Built + open scenes）に検証が無い | 採用。AC-E4（offline の置く値と route の test） |
| A-17 | (5) | G の「上書きの root の GUID」の項を答え分ける場合が無い | 採用。P-G・R-F（offline）、M-16 |
| A-18 | (5) | 新しい key を `LocalEditsPlayConfigKeys` に、写しの予約は取得の組を守る | 採用（D-10・D-2・AC-D1） |

- **影響する A2 観点の再レビュー:** 外部計画レビュー（Draft PR）の 1 巡目が全体を読むので、A2 の観点を A3 の統合案でもう一度回さない。阻害の 2 件（A-1・A-2）は指摘した担当の直し方どおりで、他の担当の観点を変える内容ではない。
- **A3 統合担当・モデル:** 本 session（Claude Opus 5.5）。
- **照合の試行:** 実施済み。結果はこの節の末尾。

#### 外部計画レビュー 1 巡目（PR #246 のコメント、2026-12-06、rev.1 `6d1c03c5`）と rev.2 の採否

結論は「主方針と非分割を支持。凍結の前に起動の契約と判定 C の境界を補強」。

| # | 重さ | 指摘 | 採否と反映 |
|---|---|---|---|
| B-1 | P1 | D-6 の key の完全性が片向き。新しい key の欠けを空集合と読むと、bootstrap → 上書き → `U1`・`Group` の後の追加になり、D-7 の root の id の防御では依存の asset の衝突を回復できない。新しい key だけの config、片方の key、空の path・identity が未確定 | 採用。D-6 に判定の表（3 key の組、明示の空文字だけを空と読む、欠け・片方・空・新しい key だけは `Rejected`、新しい key の存在を `present` に入れる）。AC-R5 の (b) に表の全ての行と、欠けと明示の空の対照。M-18・M-19。起動の時の R の再計算と署名は足さない |
| B-2 | P1 | §2.7 の E1 の否定の条件（解決が上書きを選んだ・AC-R3/R4 の合格）は、native に渡した要求・実際の登録の順・正しい上書きの bytes を保証せず、Unity の制約と実装の欠陥の両方が残る。同じ上書き・同じ要求で (a) 足さない (b) 後から足す (c) 先に登録する、を比べ、原因が識別できなければ原因未確定にする | 採用。E1 を同じ case の 3 つの Play（(a) 対照、(b) 主、(c) 後退先の診断。(c) は失敗の時だけでなく毎回取る。key の値を変えるだけで新しい口は無い）にし、native の包みが load を受けた native と entry を記録する（D-7 で上書きの native を `_backendFor` で作る。M-21）。§2.7 に E1 の答えの表（成り立つ・Unity の事実・原因未確定・実装の欠陥と戻り先）。原因未確定は program に Unity の制約として書かない |
| B-3 | P1 | I1 の「編集した asset を参照する経路は上書きの版」が E3 の「作り直せない `SceneU2` の直接参照は base」と字面で衝突する | 採用。I1 に作り直せない root の例外（今の契約）と、I1 が禁じる物を書いた。§2.7 の E2〜E4 の項に E3 の期待の読みを書いた |
| B-4 | P2 | E1〜E4 が設定を直接作って起動するなら、入口の Save/Refresh → 計画 → 上書きの build → 置く値 → ledger → 起動 → record の接続を offline の個別の test だけで代わりにしない。通せないなら範囲と残す実証を明記 | 一部採用。合成 fixture は SampleGame の `Prepare` で選べないので、実際の入口は通せない。§5 に「判定 C が証明する範囲と、残す実証」を書き、実際の Play ボタンの実証を S4-4b-5 へ送った（§2.8）。受け渡しの隙を狭めるため、key の値の関数を `ContentOverlayPlayConfig` の 1 か所に置いて入口と実機の case が同じ関数で key を作り（D-10、AC-E2）、起動の順と session を持つ時点を `Install` の中へ移して実機の case が initializer と同じ関数を通るようにした（D-6）。新しい大きな harness は作らない |
| B-5 | 非阻害 | D-2 の保証（選んでいない content を取らない）と費用（全単位の metadata を取る）を分けて書く。写しの失敗・取消が通常の取得の意味を壊さないこと、やり直しで回復すること | 採用。D-2 に保証と費用を分けて書き、AC-E3 に取消とやり直しの回復を足した |

#### owner の依頼による、判定 C の答え分け（成り立つ・成り立たない・分からない）の見直し（rev.2）

owner の依頼（2026-12-06）:「S4 系は判定 C で成功・失敗・分からないをきちんと判定できるように」。軸ごとに「誤った実装が GO になる道」と「否定が分からない・成り立つへ落ちる道」を探した。

| # | 見つけた道 | 反映 |
|---|---|---|
| C-1 | rev.1 の §2.7 は GO と NO-GO の 2 値で、「分からない」の条件と出口が無かった。記録の欠け・測定の土台の崩れが NO-GO（成り立たない）と同じに読まれ、設計の答え（後退先）へ誤って写りうる | §2.7 に軸ごとの 3 値の表と、分からない時の出口（B へ）を置いた |
| C-2 | E1 の主の読みが例外・停止・結果の行なしで終わると、「base の版」でも「上書きの版」でもなく、どの行にも当たらない（出口の無い未判定） | 要求ごとの開始と結果の行を record に書き、結果の行の無い・どの版でもない値は、対照が成り立つ限り「成り立たない、原因未確定」に入れた |
| C-3 | 対照 (a) が上書きの版を返さない時の読みが無かった（後から足す単位の無い Play で上書きが出ないのは D-1 の問いではない） | §2.7 の E1 の表の最終行（実装の欠陥） |
| C-4 | offline の小項目に test が無い・`Passed` でない・M の patch で赤にならない時の扱いが無い | §2.7 の表の D・P・R・E の行（分からない → B） |
| C-5 | 実機の case の `content:unitOverlayBaseUnits` を test が計画の値から写し直すと、受け渡しの誤りと製品の誤りが区別できない | D-10 の公開の関数で入口と case が key を作る |
| C-6 | 起動の順（session を持つ → 供給 → 上書き）を initializer に書くと、実機の case が initializer を通らないので、AC-R5 の順は offline の模擬だけになる | D-6 で順と `onInstalled` を `Install` の中に置いた |
| C-7 | 目的 build の上書きは native を内で作るので、同じ作り方だと実機の case が上書きの層の load を観測できず、E1 の (b) が「分からない」にしかならない | D-7 で上書きの native を `_backendFor` で作る。native の包みが load を記録する（§5）。M-21 |
| C-8 | E2・E3 で不一致が出た時、E1 の Unity の事実の読みへ流れうる | §2.7 の E2〜E4 の項（後から足す単位を測らないので実装の欠陥） |
| C-9 | 上書きのある単位の route で `FormatWired` が `route.Provider` を読むと起動が落ちる（S4-4b-3 の計画レビューが見つけた形と同じ）。offline の test が無いと、判定 C の実機の case は initializer を通らないので見逃す | D-6 と AC-R5 の (d)、M-20 |
| C-10 | E1 の後退先の診断 (c) を「失敗の時だけ」にすると、判定 C が結果を見てから追加の Play を決める分岐になり、(b) が失敗した run で (c) が無ければ答えが「原因未確定」にしか届かない | (c) を毎回取る（同じ process の続く Play。S6 を兼ねる） |


#### 外部計画レビュー 2 巡目（PR #246 のコメント、2026-12-06、rev.2 `5b46e8ce`）と rev.3 の採否

結論は「B-1・B-5 は解消、B-2・B-3 は解消の方向、B-4 は受容。判定の表の小さな補完と照合の試行を経て凍結・Phase B へ」。blocker なし。

| # | 指摘 | 採否と反映 |
|---|---|---|
| B2-1 | E1 の表に「(a) 正常・(b) 上書きの版で native も正しい・(c) だけ失敗」の行が無い。(b) が上書きの版でも native の受け口・登録の順が違えば値だけで GO にしない。表の末尾に既定の出口を置く | 採用。§2.7 の E1 の表に 2 行と既定の出口（成り立たない、原因未確定、B）を足し、「機能が成り立つか」と「なぜ成り立たないか」を混ぜない一文を置いた |
| B2-2 | case の JSON を終わりにまとめて書くと、(b) の要求の開始の直後の異常終了で開始の行も失われ、「record が無い」（分からない）へ消える | 採用。§5 に record を JSON Lines で 1 行ずつ追記して flush する書き方を置き、§2.7 の分からないの条件を「開始の行が 1 つも無い」に絞った。照合の試行の E1-S7 で、成り立たない（原因未確定）に写ることを確かめた |
| B2-3 | 索引への所属など索引の要る検査は、純関数の `Decide` と索引を読む `Install` の責務を混ぜず、native の登録の前に拒む | 実装の注意として受ける（設計の変更なし。D-6 の表の答えは同じで、どちらの関数で拒むかは B が既存の責務に合わせて決める） |
| B2-4 | 実際の Play ボタンの両経路は S4-4b-5 の受け入れ条件へ確実に引き継ぐ（Phase D で program に harvest）。この slice の GO を実 Play ボタンの実証済みに広げない | 採用。§2.8 にあり、Phase D の harvest で program の S4-4b-5 の行へ移す |

#### 照合の試行（2026-12-06、rev.3 の凍結の直前）

- **入力:** HANDOFF の固定 copy の抜粋（§2.1〜§2.7 と §5 の実機の case〜照合の方式。rev.2 に B2-1・B2-2 を反映した版、sha256 `8d16ec7c060ef08936cb8acc47e6035721fca9cb5c47508874c69f4b686905fa`）と、合成の場合の条件だけの一覧（sha256 `33c302d233a87a3e231c1076b5d8852f72ceba92638a0dac1cda69a9d5203a9a`）。場合は P-A〜P-G、R-A〜R-F と key の値、D-6 の判定の K-1〜K-7、offline の行の O-1〜O-4、E1 の観測の E1-S1〜E1-S13（B2-1・B2-2 の観測と、§2.7 の各行を含む）。主担当は試行の前に期待を固定した。
- **担当:** 起草・統合をしていない Claude Opus 5.5 の subagent（`独立性制約あり`）。抜粋は §5 の表の期待を含むので**盲検でない**。担当は表を写さず規則から導いたと報告した。外部への通信は無い環境で、script と合成の record は scratchpad に置いた（git にも snapshot にも入れない）。
- **結果（試行した版の結果で、凍結版の検証ではない）:** 37 件（P 7・R 6・K 7・O 4・E1 13）の全てが主担当の期待と一致、不一致 0、未実施 0。
- **読み方の分かれ（答えを変えうる物）と採否:** (1) 索引の単位の並び → §5 の表の条件に登録の順を書いた。(2) bootstrap の組 → `{common, Boot}` を書いた。(3) `Boot` が `TexCommon` を参照するか → fixture を確かめ、参照しないと書いた。(4) 単位の閉包が他の単位の root を越えるか → 越えると書いた（D-5 の「推移的」のとおり）。(5) P-E の `NotInBase` の印 → 印つきで上書きに入ると直した（P-G と同じ）。(6) P-G で `X` を参照する root を作り直すか → 作り直さないと書いた。(7) D-6 の「単位の 6 key が在る」→ どれか 1 つでも（今の `present`）と書いた。(8) offline の成り立たない時の戻り先 → B と書いた。(9) E1-S9 で対照 (a) の値の不一致を「対照の欄が違う＝分からない」と読むか → 土台の崩れは identity と digest で、(a) の値の不一致は E1 の表の最後の行（成り立たない）と書いた。(10) 分からないと表の行の当てる順 → 分からないを先に当てると書いた（E1-S10・S11 が成り立つへ落ちない）。答えを変えない読み（P-F の分類の中身、既知の受容の signature の一覧が抜粋の外、`GroupData` の欄が場合に無い等）は本文を変えていない。直した所の期待の文言は表の値と同じで、凍結版の本文と整合する（P-E は印の書き方だけを P-G に揃えた）。
- **影響する A2 観点の再レビュー:** 要らない。rev.2・rev.3 の変更は起動の key の判定、判定の表、観測の口と record の書き方で、A2 の阻害の観点（route の供給元、記録の和の group）を変えていない。外部計画レビューの 2 巡目が rev.1 から rev.2 の差分を全体として確かめた。

#### Phase A revision 4（2026-12-06、Phase B の中断からの再開）

- **契機:** §6 の新しい事実（A 再開）。Play の入口が Play へ値を渡す口は process の環境変数だけで、空文字を置くと変数が消える。rev.3 の `content:unitOverlayBaseUnits` の「明示の空文字は残りなし」は、起動の組が bootstrap の組だけの計画（R-D）で起動の失敗になった。事実は code の既存の観測（`PurposeLaunchSettings.cs:103`）とも一致する。
- **A1 の修正:** key の値を起動の組そのもの（`RequiredBaseUnits`。bootstrap の組を含むので空にならない）にした（D-6）。`Decide` は空文字・空の要素・重複・名前の形を拒み、`Install` は索引への所属と bootstrap の組の包含を native の登録の前に確かめ、値から bootstrap の組を除いた単位を値の順に足す（D-6 の表、B2-3 を本文に写した）。§6 の B 適応のうち、`Install` の後始末の所有（D-6）、member の検査の test（§5 の単体テスト）、`FindMismatch` の overload（D-4 に既にあり）を本文に写した。値の関数の signature の B 適応は、下の D4-6 で置き換えた。R-A〜R-F・E1 の key の値、AC-R5 の (b) の対照、AC-E2、M-18・M-22・M-23 を直した。
- **影響する観点の再レビュー:** A1 の修正版の固定 copy（sha256 `189efeffff9956eff51b2e1b40d770aa4e401360345a8e12a8cb0420b2f83e86`）と rev.3 からの diff（sha256 `5e4ec87f4dc422702c2357884edbf50c59d003c2e28a4d5a2cb4a3b85dbcd0bc`）を渡し、code は `git show` で base `163181e0` と WIP `10caeb5a`（形が実装できるかの確認だけ）から読ませた。担当は 2 つ（どちらも起草と同じ Claude Opus 5.5 の別の subagent。`独立性制約あり`。共通の盲点がありうる）: (i) Runtime の起動の契約の反証（D-6・AC-R5・AC-R6）、(ii) 入口の軸の反証とアーキテクチャゲート（D-10・AC-E2・§3）。どちらも枠を「計画は実装済みと仮定」に固定し、互いの所見を渡していない。2 人とも hash の一致を報告した。阻害は 0 件、非阻害は 8 件。
- **採否:**

| # | 担当 | 指摘 | 採否と反映 |
|---|---|---|---|
| D4-1 | (i) | `Install` が索引への所属を確かめない誤りに名指しの M が無い | 採用。M-24 |
| D4-2 | (i) | M-18 の patch で赤になるのは欠けの行だけで、bootstrap の組だけの対照は緑のまま | 採用。M-18 の文を欠けの行に絞った |
| D4-3 | (i) | AC-R5 (b) の「供給を 1 回も呼ばずに」は仕組みを assert していて、冪等に呼ぶ正しい実装が赤になる | 採用。登録の列と取得元を開かないことの振る舞いで書いた |
| D4-4 | (i) | E1 (c) の値は計画の値でなく、作り方が書かれていない | 採用。§5 に「計画の値の末尾に `,U2` を足す」 |
| D4-5 | (i) | `onInstalled` を渡さない経路の close の失敗に AC が無い（元の例外が置き換わりうる） | 採用（統合の案）。上書きの設定がある時は `onInstalled` を必須にし、無ければ登録の前に `InvalidConfiguration`（D-6、AC-R5 の (b)）。後始末の所有者を 1 つにし、扱う口そのものを作らない |
| D4-6 | (ii) | 値の関数が生の list を 2 つ受けると、どの list を渡すかを呼び手が決め、bootstrap の組を渡す誤り（R-B で `U2` が `TexCommon` の版を隠し I1 が崩れる）を AC も M も捕まえない。値を作る役目を計画の側（Build.Content）に置く別案がある（新しい asmdef の参照は要らない） | 採用（別案）。値は `ContentOverlayPlan.UnitOverlayBaseUnitsValue` が持ち、port は要約に写すだけ、入口と実機の case は計画の欄を読む（D-10、§3、AC-P3、AC-E2、M-22）。残る受け渡しは要約への 1 つの写し（今の `OverlayRootKeys` と同じ形）で、`Prepare` を通らないので判定 C の実機の case は通さない。実際の Play ボタンの実証は S4-4b-5 に残す（§2.8、B-4 の受容と同じ） |
| D4-7 | (ii) | AC-E2 は置いた値が空でないことしか書かず、bootstrap の組だけの時に key を置かない入口を通す | 採用。AC-E2 に「key が在り値が `common,Boot`」、M-25 |
| D4-8 | (ii) | §3 の `ContentOverlayPlayConfig` の行の「依存 なし」が不正確 | 採用。D4-6 と合わせて行を直した |

- **停止規則との照合:** 票が変えてよいとした範囲（D-6・D-10・§5 の key の値・AC-R5 (b)・AC-E2・B 適応）の外で変えたのは、AC-P3（計画の欄の期待を足した）、§3 の 3 行、M-18・M-22〜M-25、§5 の E1 の値の作り方。どれも D4-1〜D4-8 の帰結で、他の決定（D-1〜D-5・D-7〜D-9・D-11、§2.7 の判定の表、不変条件と成立条件）は変えていない。目的・利用者の欄は変えていないので、目的レビューのやり直しは要らない。
- **照合の試行:** やり直さない。理由: rev.4 で期待が変わったのは key の値と D-6 の表の値の形の行だけで、key の値は rev.3 の試行で一致した `RequiredBaseUnits`（R-A〜R-F）を順にそのまま連ねた物、表の行は (i) が全ての行を反証の対象にした。試行の規則は直した後のやり直しを求めない。記録した 37 件は rev.3 の試行した版の結果で、rev.4 の検証ではない。
- **外部計画レビュー:** owner が受けずに凍結すると決めた（§0 の A3 凍結記録）。
- **A3 統合担当・モデル:** Claude Opus 5.5（rev.4 の session。rev.1〜rev.3 と Phase B の session とは別）。

#### Phase A revision 5（2026-12-06、発見 C の阻害の指摘から）

- **変えた物:** §5 の表の条件の列の「索引の単位の並び（登録の順）」を `common`・`Boot`・`Group`・`U2`・`U1` に、R-B・R-E の key の値を `common,Boot,Group,U2,U1` にした。他の文・AC・D-x・M は変えていない。
- **理由:** rev.4 の表の字面は、照合の試行の読み方の分かれ (1) で足した前提「並びは `common`・`Boot`・`Group`・`U1`・`U2`」から作った。製品の索引の登録の順は「単位の木の深さ → 名前の ordinal」（`ContentRevisionIndex.cs:162`・:326、13 章）で、合成の木では `U2` が `U1` の前に来る。D-5（`RequiredBaseUnits` は登録の順）・D-6・D-10（その値を登録の順にそのまま連ねる）の定義からは新しい字面になる。Phase B は §6 で定義の側を読みとして記録したが、字面で照合すると正しい実装が R-B・R-E で成り立たないので、合否の変わる読みとして発見 C が阻害にした（phases-and-handoff.md の決定記録の規則）。集合・保証・E1〜E4・M は変わらない。
- **再レビュー:** 発見 C（指摘した担当）が修正差分を確かめる。実装と offline の test（`ContentUnitOverlayPlannerTests` の期待）は既に新しい字面なので変えない。
- **A3:** owner が 2026-12-06 に会話で承認した（§0）。

## 6. Phase B 実装結果

- 状態: 実装完了（2026-12-06。B の出口）。担当: Claude Opus 5.5（rev.4 の凍結の後の Phase B の session。中断した前の Phase B の session とは別）。
- base の取り直し: 中断の時の merge（`163181e0`）のまま。凍結版 `5df12c8f` の上に WIP `10caeb5a` を取り込んで続けた（WIP の branch は local のまま）。
- **rev.4 への合わせ込み:** 値の関数を消し、`ContentOverlayPlan.UnitOverlayBaseUnitsValue`（`RequiredBaseUnits` をそのまま連ねる。無ければ null）にした。`Decide` は空文字を拒む。`Install` は上書きの設定があれば `onInstalled` を必須にし（無ければ native の登録の前に `InvalidConfiguration`）、索引への所属と bootstrap の組の包含を native の登録の前に確かめ、値から bootstrap の組を除いた単位を値の順に足す。`Install` は (2) の失敗で閉じない（所有者が閉じる）。
- **§4 の残り:** D-10（`PlayEntryDecision` の拒否の行を外す。rule の値は enum に残す。上書きの段の単位の port、要約と結果の `UnitOverlayBaseUnits`、上書きの key と組で新しい key を置く、`LocalEditsPlayConfigKeys`、record の `overlayBaseUnits`）、実機の case（`ContentUnitOverlayCases` の Build・E1〜E4）と driver（`tools/s44b4-content-unit-overlay.ps1`）、固定 patch 3 つ（`overlay-edit-texu1-groupdata.patch`・`overlay-edit-texcommon.patch`・`overlay-cutoff-u2.patch`。E3 は後の 2 つを重ねる）。
- **新しい事実（分類と処置）:**
  - **B 適応: 合成 fixture の `TexCommon` は root でなかった。** S4-4b-1〜S4-4b-3 の map（`ContentUnitFixture.CreateMap`）は `TexCommon` をどの node の付随 asset にもせず、`SceneU1`・`SceneU2` の material が参照するだけだった。§5 の表は記録の和の root に「`Boot` の `Boot`・`TexCommon`」を数え、E2・E3 は `TexCommon` を key から読む。新しい case だけが使う形として `CreateMap(created, texCommonIsBootRoot: true)` を足し、`TexCommon` を `Boot` の付随 asset（key `Boot:TexCommon`）にした。既存の case の map は変えていない。期待（§5 の表と E1〜E4）は変えていない。
  - **B 適応（判定 C と owner に名指しで知らせる）: 索引の単位の並びは「単位の木の深さ → 名前の ordinal」。** 製品の索引（`ContentRevisionIndex.cs:162`・:326。13 章の登録の順）は同じ深さの単位を名前の順に並べるので、合成の木（`common` → `Boot` → {`Group` → `U1`, `U2`}）の登録の順は `common`・`Boot`・`Group`・`U2`・`U1` になる。§5 の表の条件の「索引の単位の並び（登録の順）は `common`・`Boot`・`Group`・`U1`・`U2`」はこの事実と食い違い（照合の試行の読み方の分かれ (1) で足した前提）、全単位を要る R-B・R-E の key の値の字面 `common,Boot,Group,U1,U2` は、凍結した定義（D-5 の「`RequiredBaseUnits` は登録の順」、D-6・D-10 の「`RequiredBaseUnits` を登録の順にそのまま連ねた値」）からは `common,Boot,Group,U2,U1` になる。定義が正で、表の字面はその前提の書き損じとして読む（集合は同じで、起動の (2) は値の順に足し祖先は供給が足すので、答えも保証も変わらない）。offline の test は定義に従う値を期待にした。E1 の (c) の値（計画の値の末尾に `,U2`）と E2・E3 の「全単位」（集合）は影響を受けない。判定 C は R-B・R-E の key の値をこの読みで照合する。この読みに異議があれば Phase A の revision で表の字面を直す。
  - **B 適応: 固定 patch の作り方。** 実 Editor の `eval` で fixture の asset を編集して `git diff --binary` で patch にし、その場で戻した（TexU1: 8×4・別の画素、GroupData: `group-data-v2`・222、TexCommon: 16×4・別の画素。値は `ContentUnitOverlayCases.EditedTextures` と定数が正）。U2 の遮断は index から消した差分で作った。
  - **B 適応: record の形。** case の record は 1 行 1 JSON の追記（`rec/<case>.jsonl`。欄は `seq`・`utc`・`caseName`・`play`・`kind`・`label`・`values`（`name=value` の列））。要求ごとに `request-start` と `request-end`（`providerId`・`sourceKind`・`candidateIdentity`・値・`wentToNative`）、native の包みは `register`・`unregister`・`load-object`・`load-scene`（native の名前と entry の key・kind・表現）、起動の段の `onInstalled`・`installed`（台帳の snapshot・上書きの層の成否と root の key）・`batches`（起動の後と要求の後）、`closed`（`liveNatives`）。Build は `rec/build.json`。
  - **B 適応: 新しい key は明示設定の key（`ExplicitSettingKeys`）に入れない。** D-10 のとおり競合の検査（`LocalEditsPlayConfigKeys`）にだけ足した。利用者が新しい key だけを置いた Play は、起動が判定の表の行で拒む（fail closed）。
  - **T1 の実行の場所:** main checkout の Editor はこの session が開いた物ではないので閉じず、実装 commit の別の detached worktree で `run-tests.ps1` を流した。
- **検証（Phase B の T0・T1）:**
  - T1: 起点 filter に、変えた型を参照する class を足した（`ContentUnitStartup`・`RegisteredDirectory`・`ContentOverlayPlayConfig`・`PurposeLaunchSettings`・`ContentUnitSupply`・`PlayEntryDecision`）。1 回目（`ede77ab3`）は 955 件中 22 件が落ちた（索引の単位の並びの読み違い 18 件、巻き戻しの保留の経路の test 1 件、入口の test の古い入力 3 件。どれも test の誤り）。直して、落ちた class と新しい test を流し直した 2 回目（`bd4d7ca6`）は 224 件中 2 件（test の添字と呼び出しの列）。3 回目（`07c4f6fa`、起点 filter の全体）は 962 件全て Passed、Unity は exit 0 で自然終了（2026-12-06、約 22 分）。
  - T0: `contract-audit` は違反 0 件。`docs-audit` は違反 0 件（警告は既存の種類だけ）。Editor のコンパイルは通った。
- **AC と test の対応（判定 C が表を作る時の手がかり。完全名の正本は XML）:**
  - AC-D1・AC-D2: `ContentUnitRecordCopyTests`（`OneStarMaker.Tests.BuildContent.Distribution`）。AC-D3: 既存の取得の test。
  - AC-P1〜AC-P4: `ContentUnitOverlayPlannerTests`（P-A〜P-G・R-A〜R-F は test の名前の頭）。
  - AC-R1〜AC-R4・AC-R6 (a)〜(c): `ContentUnitOverlaySessionTests`。AC-R5・AC-R6 (d)(e): `ContentUnitOverlayStartupTests`（`Install` の行と `onInstalled`）と `ContentUnitStartupDecideTests`（判定の表の `Row1`〜`Row10`）。
  - AC-E1: `PlayEntryUnitCandidatesTests.UnitCandidateOnAnOverlayRoute_IsNotRejected_AndIntervenesWithTheUnitValues` と既存の入口の test。AC-E2: `PlayEntryUnitTransactionTests`（`LocalEditsRouteWithAUnitCandidate_*`）と `PlayEntryLocalEditsDecisionTests.LocalEditsConflictKeys_*`。AC-E3: `ContentUnitAcquireStepTests`（`Acquired_SavesTheRecordOfEveryUnit_*`・`RecordsNotSaved_*`・`SetNotAcquired_SavesNoRecord`・`AcquiringAgainAfterMissingRecords_SavesThem`）。AC-E4: `PlayEntryUnitTransactionTests.OpenScenesRouteWithAUnitCandidate_*` と `ContentUnitOverlaySessionTests.UnitRouteWithASnapshotProvider_*`。
  - AC-X1: `ContentUnitOverlayCases`（driver）。
- **未実施:** 全 EditMode 回帰（T2）と実機の case（T3）は判定 C。動作確認（E1 を 1 回、B 以外の実行担当）は次の担当。`docs-audit` は B の出口で流した（下の「検証」）。
- **作業の保存:** branch `claude/content-unit-overlay`（PR #246）。WIP の branch `claude/content-unit-overlay-b-wip` は取り込んだので要らない（消すのは Phase D の後始末）。

### 動作確認

- 対象 head: `07c4f6fa`（implementation head）。checkout は引き継ぐ commit `78b5b1a5`（`07c4f6fa` との差は HANDOFF だけ）。2026-12-06。
- 条件ごとの実行担当・環境・実行したコマンド: E1 の (a)〜(c) の製品の観測への到達。実行担当は Phase B と別の session（B の会話を持たない）。同じ PC、基盤が用意した checkout X（Unity 6000.6.9f1）。コマンドは `pwsh -NoProfile -Command "& ./tools/s44b4-content-unit-overlay.ps1 -Only Build,E1 -RunId opcheck-78b5b1a5"`（先に `pwsh -File` で `-Only Build,E1` を渡した 1 回は、値が 1 つの文字列になり、基盤が `-Only` に case の列に無い名前があると返して exit 1。Unity は起動していない）。
- 生の観測（合否は書かない）と保存先・状態:
  - driver は exit 0。Build（03:42:53〜03:47:34 UTC）と E1（03:47:35〜03:48:13 UTC）の Unity は、どちらも `terminationConfirmed` 真、終了コードあり、restore で git status・HEAD が同じ、index が clean。results.xml は両方とも `result="Passed"`・`asserts="0"`（Build 0.13 秒、E1 0.07 秒）。
  - `rec/build.json`: `succeeded=false`、`revision`・`indexSha256`・`wholeRevision` は空、`units` と `bootstrapUnits` は空配列。`problems` は 1 件: `build case failed: System.ArgumentException: Output root must be inside artifacts/bs2b or TestResults/bs3-fixture.`（`BuildContentCoordinator.Build` の `BuildContentCoordinator.cs:54`。`ContentUnitOverlayCases.Build` の `ContentUnitOverlayCases.cs:90` が呼ぶ）。case の外部 root（`S44B4_ROOT`）は `D:\ovr\s44b4\<run id>\units`。
  - `rec/E1.jsonl`: 3 行だけ。`case-start`、`build-record`（`succeeded=False`、revision などは空）、`case-end`（`completed=True`）。`plan`・`overlay-build`・`decision`・`native`・`request-start`・`request-end` の行は無く、(a)〜(c) の Play の行も無い。
  - 保存先: 主の worktree の `TestResults/scenario/s44b4/opcheck-78b5b1a5/`（`driver.jsonl`、`evidence/Build/1/build.json`、`evidence/E1/1/E1.jsonl`、`base/<case>/1/runner-1/` の unity.log・results.xml・step.json）。状態: ローカル（未保存・未昇格）。
- 検証経路の期待と違う観測と、B への差し戻し: 期待（引継ぎ票: E1 の (a)〜(c) に計画・上書きの build・起動・要求の開始と結果の行がある）と違う。E1 は製品の観測まで届かない。driver と case の欠陥として B へ差し戻した。原因の調査と再実行はしていない。
- `未実施` の条件と理由・担当: なし（E1 を 1 回流した。届かなかったことが観測）。

### 差し戻しの修正（2026-12-06）

- 担当: Claude Opus 5.5（差し戻しの Phase B の session。前の Phase B と動作確認の会話を持たない）。
- **原因:** `ContentUnitOverlayCases.Artifacts(name)` が build の出力先を `TestResults/<name>`（`bs4-units`・`bs4-whole`・`bs4-overlay`）にしていた。`BuildContentCoordinator.Build` は出力先を `artifacts/bs2b` か `TestResults/bs3-fixture` の下に限るので、Build の case の最初の build が例外になった。S4-4b-3 の case（`ContentUnitCases`）は `TestResults/bs3-fixture` を使っている。外部 root（`S44B4_ROOT`）は取得元・公開・cache・record の置き場で、build の出力先ではない（1 回目の観測の「外部 root」はこの区別の前の読み）。
- **分類:** B 適応（case の欠陥。製品・凍結した期待・driver は変えない）。
- **修正（`3c401c0b`）:** 出力先を `TestResults/bs3-fixture/<name>` にした（子の folder は単位・目的 build・上書きで work を共有しないよう分けたまま）。触ったのは case の 1 行とそのコメントだけ。
- **確かめた事（T0・T1）:** `contract-audit` は違反 0 件。T1 は、変えた helper を使うのが `[Explicit]` の実機の case だけなので、起点 filter の EditMode ではなく driver を `-Only Build,E1 -RunId bdev-3c401c0b` で 1 回流した（B の開発の確認で、動作確認の代わりにしない）。Build は `results.xml` Passed、`rec/build.json` は `succeeded=True`・問題 0 件・`bootstrapUnits` は `common`・`Boot`。E1 は `results.xml` Passed、`rec/E1.jsonl` は 130 行で、`plan`・`overlay-build`（成功）・(a)〜(c) の `decision`・`installed`・`native`・`request-start`・`request-end` の行がある。合否は読んでいない（判定 C）。
- **終了の stall:** Build と E1 の Unity は、どちらも test と log の完成の後に既知の終了の stall（thread 1 本で CPU 時間が増える）に入った。Harness README の確かめ方（command line・作成の時刻・親の `run-tests.ps1`）を満たしたので CIM の `Terminate` で止め、note を `base/<case>/1/forced-stop-note.txt` に置いた。強制終了した取得なので成功の証拠にしない。原因の調査はしていない（停止規則）。
- 保存先: 主の worktree の `TestResults/scenario/s44b4/bdev-3c401c0b/` と外部 root `D:\ovr\s44b4\bdev-3c401c0b\`。状態: ローカル（未保存・未昇格）。

### 動作確認（2 回目）

- 対象 head: `3c401c0b`（implementation head）。checkout は引き継ぐ commit `21ad2203`（`3c401c0b` との差は HANDOFF だけ。`git diff --stat` で確認）。2026-12-06。
- 実行担当・環境・コマンド: Phase B とも 1 回目の動作確認とも別の session（Anthropic Opus、`claude -p`）。同じ PC、基盤が用意した checkout X（Unity 6000.6.9f1）。`pwsh -NoProfile -Command "& ./tools/s44b4-content-unit-overlay.ps1 -Only Build,E1 -RunId opcheck2-21ad2203"` を `Start-Process` で切り離して起動（06:26:29〜06:38:07 UTC 頃）。
- 生の観測（合否は書かない）:
  - driver は `[s44b4] done` で終わった（終了コードは `Start-Process` のため取れていない）。`driver.jsonl` の `case-end` は Build・E1 とも `base=ok`・`failure=[]`、`terminationConfirmed` 真・`unityExitCodePresent` 真、restore の `gitStatusSame`・`headSame`・`indexClean` は全て真。
  - results.xml: Build は `Passed`・total 1・asserts 0（約 125 秒）、E1 は `Passed`・total 1・asserts 0（約 41 秒）。
  - 終了の stall: Build と E1 の Unity は、どちらも results.xml と log の完成の後に既知の stall（thread 1 本、CPU 時間が増える）に入った。Harness README の確かめ方を満たして CIM の `Terminate` で止め、note を `base/<case>/1/forced-stop-note.txt` に置いた。
  - `rec/build.json`: `succeeded=True`・`problems=[]`・`bootstrapUnits=[common, Boot]`・`units` 5 件、revision・`indexSha256`・`wholeRevision` に値がある。
  - `rec/E1.jsonl`: 130 行、最後は `case-end completed=True`。共通の段は `acquire`（Acquired、installed=Boot,common）、`unit-records`（common・Boot・Group・U2・U1 を Stored）、`plan` の単位の行（`requiredBaseUnits` と `unitOverlayBaseUnitsValue` はどちらも `common,Boot,Group,U1`、上書きの root は `Group:GroupData`・`U1:TexU1`）、`plan` の目的 build の行（どちらも null）、`overlay-build`（succeeded=True）。(a)〜(c) のどれにも `play-start`・`keys`・`decision`（kind=Units）・`onInstalled`・`installed`・`wired`・`native`・`request-start`・`request-end`・`batches`・`closed`・`play-end` の行がある。`installed` の bootstrap は (a)・(b) が `common,Boot,Group,U1`、(c) が `common,Boot,Group,U1,U2`。要求の結果は、TexU1（8x4、3 つの Play で同じ hash）と GroupData（`group-data-v2|222`）が (a)〜(c) とも `registered-content-overlay`、(b) の SceneU2 と TexU2（4x8）が `registered-content-units`（candidate は `...u.U2`）。`closed` は全て `sessionClosed=True`・`liveNatives=0`・`pendingRollback=False`。
  - 保存先: 動作確認の worktree の `TestResults/scenario/s44b4/opcheck2-21ad2203/` と外部 root `D:\ovr\s44b4\opcheck2-21ad2203\`。状態: ローカル（未保存・未昇格）。
- 検証経路の期待との差: なし。`未実施` の条件: なし。次はレビューの工程（発見 C と独立レビュー）。

### 差し戻しの修正（判定 C の JC-1・JC-2、2026-12-06）

- 担当: 差し戻しの Phase B の session（上の「差し戻しの修正」と同じ session。判定 C の会話は持たず、§7 の記録と判断担当の最終メッセージだけを読んだ）。
- **JC-1（E2 の close の失敗）の原因:** case の欠陥（分類: B 適応。製品・凍結した期待・driver は変えない）。`SceneU1` の probe（`UnitProbe`）は Start（`async void`）で `Lookup` から `Boot:ProbeState` と `Group:GroupData` を引く。E2 は `SceneU1` の後に `SceneU2` を load するので、その load の数フレームの間に `SceneU1` の probe が走り出し（E2 の record の seq 63 の `common` の `Boot:ProbeState` の load）、case は要求の直後に release と close へ進んだ。引いた handle が release の後に足され、製品の close が live token を正しく拒んだ。E4 も `SceneU1` を load するが、load の直後に Play が終わり probe の Start の前に `Lookup` が外れるので起きない。
- **JC-1 の修正（`adb83054`）:** `ContentUnitOverlayCases` が load した Scene の probe を集め、後始末の前に全ての probe の `Resolved` を最大 600 フレーム（`UniTask.Yield`）待ち、待ったフレーム数と各 probe の状態を `probes` の行で record に残す（S4-4b-3 の case と同じ待ち方。`Task.Delay` は使わない）。
- **JC-2 の修正（`adb83054`）:** M-5・M-24・M-25 の名指しの test の検出を assert の形にした。`ContentUnitOverlaySessionTests`・`ContentUnitOverlayStartupTests` の `((ContentDirectoryException)x).Code` を、型を assert してから code を返す `CodeOf` にした（型が違う・失敗が無い時も assert の失敗で赤）。`PlayEntryUnitTransactionTests.LocalEditsRouteWithAUnitCandidate_PlacesTheOverlayKeysAndTheBaseUnitsKey_…` の `values[BaseUnitsName]` を `TryGetValue` の assert にした。期待の値は変えていない。
- **確かめた事（T1）:** 触った 3 class（`ContentUnitOverlaySessionTests|ContentUnitOverlayStartupTests|PlayEntryUnitTransactionTests`）は 46 件全て Passed・exit 0・自然終了（他の Unity は動いていない状態で流した）。driver の `-Only Build,E2 -RunId bdev2-adb83054`（B の開発の確認）: E2 は `probes` の行が `frames=2`・`u1`・`u2` とも `resolved=True`、close の後は native 6 つを全て解除し `sessionClosed=True`・`liveNatives=0`。要求の結果（`TexCommon`・`SceneU1`・`SceneU2` が上書きの版）は前の run と同じ。Build と E2 の Unity は XML の後の終了の stall を Harness README の手順で止めた（note あり）。restore は 2 case とも `gitStatusSame` 真。M-5・M-24・M-25 の patch での再検査は判定 C（取り直しの範囲）。
- 保存先: 主の worktree の `TestResults/scenario/s44b4/bdev2-adb83054/` と外部 root。状態: ローカル（未保存・未昇格）。

### 中断の記録（rev.3 の Phase B、2026-12-06）

- **新しい事実（分類: A 再開）:** Play の入口が Play へ値を渡す口は process の環境変数だけで（`ContentDeliveryPlayBridge` が `Environment.SetEnvironmentVariable` で置く）、空文字を置くと変数が消える。実測: Unity 6000.6.9f1 の Editor（Mono 6.13）で、変数に `x` を置いた後に空文字を置くと `GetEnvironmentVariable` は null を返し、`GetEnvironmentVariables` にも無い（`PurposeLaunchSettings.SnapshotPlay` のコメントの観測と同じ）。rev.3 の D-6 は明示の空文字を「残りなし」と読んだので、起動の組が bootstrap の組だけの計画（R-D）で起動の失敗になった。rev.4 で値を起動の組そのものにして解消した（§5.1「Phase A revision 4」）。
- B 適応として rev.4 の本文へ写した物: `Install` の索引の要る検査（B2-3）、`onInstalled` を受けた呼び手が session を所有すること（rev.4 で必須に変えた）、層を足す口の member の検査、`FindMismatch` の既存の overload の利用。値の関数の signature の B 適応は rev.4 の D4-6 で置き換えた。

## 7. Phase C

### 発見 C（レビューの工程、1 巡目）

- 対象: implementation head `3c401c0b`（引き継ぐ commit `4465ca2a`。照合は一致）。担当は Anthropic（Claude Opus 5.5、`claude -p`）の新しい session（B と同じ model。`独立性制約あり`、共通の盲点がありうる）。独立レビューの所見を見ていない。
- 実行した事: `163181e0..3c401c0b` の完全 diff（51 file、`docs/handoff` を除く）と head の tree を読んだ。`contract-audit` は exit 0・違反 0 件。Unity は流していない（再現が要る欠陥が無かった）。
- 構造: §3 の置き場・依存どおり（asmdef の変更なし、新規・編集した `.cs` は全て `#nullable enable`、`record`・偽 null の誤用・`Task.Delay`・`Thread.Sleep` なし）。公開面は §3 にある物だけで、§4 の Phase A へ差し戻す条件に当たらない。§3 の表との差（阻害でない）: `ContentAcquireLauncher.cs` が表に無い（写しの port と Warning・attempt の追記だけで AC-E3 の配線）、`BuildContentOverlayBase.cs` は変えずに既存の overload を使う（D-4 のとおり）、行数は見込みを少し超えた（Layers 703（見込み 660）、Startup 376（350）、Acquisition 611（560））が「分けない」判断の理由は崩れていない。D-1〜D-11 は code で照合して合っていた。
- **阻害の指摘 DC-1:** AC-P3 の R-B・R-E の key の値が、凍結した字面 `common,Boot,Group,U1,U2` と食い違う。製品の索引は深さ → 名前の ordinal で並べ（`ContentRevisionIndex.cs:162`・:326）、offline の test は `common,Boot,Group,U2,U1` を期待にする（`ContentUnitOverlayPlannerTests.cs:209`・:241）。字面で照合すると定義どおりの実装が成り立たないになり、読みで合否が反転するので、決定記録で閉じられない。修正先は Phase A の表の字面（実装は直さない）。→ owner の承認で Phase A revision 5 として直した（§5.1）。発見 C が解消を確かめた（下の突き合わせ）。
- 後続の入力:
  - DC-F1: E1 の record の Play ごとの `overlayDigest` は Prepare で 1 回計った値の写しで、§2.7 の「分からない」の条件（3 つの Play で digest が違う）は構造上出ない。上書きの identity は Play ごとに session の層から実測している。上書きは case の中で 1 回だけ作るので前提は作り方で保たれる。判定 C は digest の一致をそう読む。
  - DC-F2: 13・18・35・04 章に「単位の base に上書きを重ねない」趣旨の記述が残る（Phase D の harvest で直す。§0 の harvest 先）。
  - 確かめて問題の無かった事: R の導出は閉包の asset だけを見るが、閉包の記録の読みが root 自身の GUID を必須にする（`ContentSourceClosureRecord.cs:167`）ので root の持ち主の単位は落ちない。写しの保存の IO 失敗は `ContentDeliveryException` に包まれ、取得の結果を変えない。

### 独立レビューとの突き合わせ（両方の記録の後）

- 発見 C と独立レビュー（§8）で重なる指摘は無い。独立レビューは阻害 0 件。DC-1 は Phase A revision 5（凍結版 `ed7adc29`）で直し、発見 C（同じ session の再開。DC-1 と決定だけを渡した）が修正差分を確かめて解消とした（R-A・R-D・R-F、AC、D-x、M、E1〜E4 は変わっていない。R-B の集合の表記は順序を持たない）。
- 未解決の阻害の指摘: なし。判定 C へ進む。

### 判定 C

- 対象: implementation head `3c401c0b`（引き継ぐ commit `387cee11`。実行担当 2 つとも照合は一致し、`git diff --stat 3c401c0b 387cee11` の差は HANDOFF だけ）。
- **実行担当**（Anthropic Opus の別々の新しい session 2 つ。B と同じ model。`独立性制約あり`。判定はしていない）:
  - J-A（全 EditMode 回帰と実機の case）: 全回帰は 3508 件、Passed 3431・**Failed 1**・Inconclusive 25・Skipped 51、step は failed・exit 1、Unity は自然終了（終了コード 2、stall なし）。失敗は `OneStarMaker.Tests.Editor.Build.Units.ContentUnitStartupInstallTests.FailureAfterInstall_ClosesTheAssetManagementDirectory("attach fails")`（`attach fails: gate の予約が残らない  Expected: True  But was: False`、`ContentUnitStartupInstallTests.cs:258`、`UnitRegistrationFixture.WithAsync` の `UnitRegistrationFixture.cs:140-141` から。fixture はこのスライスで変えた（+30 −7）、test の file は変えていない）。原因の調査と単独の再実行はしていない。Inconclusive 25 は全て `SampleGame.Tests.Rendering.Vfx` の `-nographics`。driver（run id `jca-387cee11`）は Build・E1〜E4 とも `base=ok`・`failure=[]`・XML Passed 1/1・restore clean。Build・E1・E2 は XML の後の終了の stall を Harness README の手順で止めた（note あり）、E3・E4 は自然終了。`build.json` は `succeeded=True`・問題なし・`bootstrapUnits=[common, Boot]`。E1〜E4 の record は 130・70・70・50 行で、どれも最後は `case-end completed=True`。driver の process の終了コードは取れていない（stdout は `[s44b4] done` で終わる）。外部 root の中身は bundle に無い（印の file だけ。record は bundle にある）。evidence bundle は 39 file、ローカル固定、作成した session で読み戻し済み。
  - J-B（M-1〜M-25）: 無変更の tree の基準 run（7 class の和の filter）は 167 件全て Passed・exit 0・自然終了。patch は凍結版 §5 の M の文から書き、製品の code だけを変え、1 件ずつ当てて §6 の対応表の class だけを流し、`git apply -R` の後の `git status`・diff は 25 件とも空。25 件とも名指しの test に Failed が 1 件以上（`error CS` 0、exit 1、stall なし）。M-5（`NullReferenceException`）と M-25（`KeyNotFoundException`）は失敗が例外の形だけ。M-10・M-15・M-21・M-23・M-24 は assert の失敗に例外の形が混じる（M-23・M-24 の一部は先の失敗の登録が process に残った連鎖に見える）。M の文の外の判断（M-25 の「bootstrap の組だけ」を要素 2 つ以下で表す、M-18 は `Decide` と `Install` の 2 か所、M-6 は計画の base の identity と session の照合の 2 か所）は bundle の README にある。E の実機の case は流していない（どの M も offline の名指しの test が赤）。evidence bundle はローカル固定、別 process で読み戻し済み。
- **判断担当**（Anthropic Opus の新しい session。B と同じ model。`独立性制約あり`。引き継ぐ commit `bd81a82d`、照合は一致）: **総合 NO-GO（戻り先は Phase B）。** §4 の Phase A へ差し戻す条件に当たる指摘なし。J-A・J-B の bundle は取得案内から fetch でき、package と全 file の hash が一致した。
  - 軸ごと: D 成り立つ（AC-D の test は全回帰で Passed、M-11 は assert で赤）。P 成り立つ（AC-P の test は Passed、M-1・6・7・8・13・16・17・22 は assert で赤）。R 証拠不足（M-5（AC-R3）と M-24（AC-R5 (b) の `Install` の行）の名指しの test の赤が例外だけ）。E 証拠不足（M-25（AC-E2 の `common,Boot`）が `KeyNotFoundException` だけ）。X（実機）成り立たない（Build・E1・E3・E4 は全ての欄が期待と一致。E2 は close が live token で失敗し `sessionClosed=False`・`liveNatives=6`・native の解除 0 件で、§5 の「各 case の終わりに close の後の native の一覧 0 件」に反する。§2.7 により戻り先は B）。機械検査 成り立つ（`contract-audit` 違反 0、`docs-audit` errors 0）。E1（D-1 の問い）は `TexU1`・`GroupData` とも §2.7 の E1 の表の 1 行目（後から足した `U2` は上書きの版を隠さない）。M の patch は 25 件とも凍結版の M の文どおり。
  - 全回帰の失敗 1 件（`ContentUnitStartupInstallTests…("attach fails")`）: J-A と J-B の Unity が同時に走ったことによる汚染と判断し、成り立たないに数えない。`RevisionProcessLease` は同じ Windows user の全 process で共有する file lock（key は identity の hash）で、`UnitRegistrationFixture` の revision は定数。同じ時刻（07:27:53〜56Z）に J-B の M-04 の run が同じ fixture の test を走らせていた。他の Unity が無い状態で `Build.Units` の namespace（149 件）を流し直し、全て Passed・exit 0・自然終了。この test が通る `Install` の経路の差分は変数の宣言の移動だけ。
  - 照合 script（`verify_x.py`。凍結版 §5 の表と fixture・固定 patch の bytes だけから期待を作る）: 合成の否定 27 件は全て期待どおり。script・出力・判断はローカル固定し、取得案内（`content-unit-overlay-judgment-c-judge.txt`）を置いた。bundle の `judgement.md` は判定 C の所見なので C' の blind 入力に入れない。
  - 未解決の指摘（B へ）: **JC-1（阻害）** E2 の close の失敗。**JC-2（証拠不足）** M-5・M-24・M-25 の名指しの test が assert の前の cast や indexer で例外になる。検出を assert の形に強める。
  - 後続の入力: 同じ PC で Unity の test の process を同時に 2 つ走らせると、定数の revision を使う fixture どうしが lock で干渉する。判定 C の実行担当を並行に起こす時は Unity の実行を直列にする（進行役の誤り。program §10 の U11 か workflow の改善の候補）。
  - 取り直しの範囲（判断担当の記述）: E2 の修正の後は E1〜E4 の driver を流し直す。修正が製品の code に及ぶ時は全 EditMode 回帰も 1 回（他の Unity と同時に走らせない）。JC-2 の後は M-5・M-24・M-25 の名指しの class と無変更の基準を流し直す。他の 22 件の M と D・P 軸の結果は再利用できる。
- **2 巡目（取り直しの範囲だけ。implementation head `adb83054`、引き継ぐ commit `d8b1b009`）:**
  - 実行担当 J-2（Anthropic Opus の新しい session。Unity は直列）: driver（run id `jc2-d8b1b009`、全 case）は Build・E1〜E4 とも XML Passed 1/1・`base=ok`・`failure=[]`・restore clean。record は 133・76・71・53 行で全て `case-end completed=True`、全ての Play で `sessionClosed=True`・`liveNatives=0`（E2 を含む）、E2 の `probes` は `frames=2`・`u1`・`u2` とも `resolved=True`。Build・E1・E2・E3 は XML の後の終了の stall を手順で止めた（note あり）、E4 は自然終了。driver の終了コードは取れていない。M-5・M-24・M-25 は 1 巡目の J-B の patch（hash 照合済み、書き直していない）を当て、無変更の基準（3 class、46 件）は全て Passed、3 件とも名指しの test が赤（M-5: `Expected: instance of <ContentDirectoryException> But was: null`、M-24: u9 の行が `Expected: instance of ContentDirectoryException But was: System.ArgumentException` と、前の case の登録の連鎖に見える 5 件、M-25: `bootstrap の組だけの値でも key を置く Expected: True But was: False`）。`error CS` 0、戻した後の status・diff は空。evidence bundle はローカル固定・別 process で読み戻し済み（取得案内 `content-unit-overlay-judgment-c-run-2.txt`）。
  - 判断担当（1 巡目の session の再開。JC-1・JC-2 への修正差分と J-2 の証拠だけを渡した）: **総合 GO。** D・P・R・E・X（実機）・機械検査が全て成り立つ。JC-1・JC-2 は解消。照合 script は 1 巡目の物を変えずに J-2 の record に流し、全ての欄が期待と一致（合成の否定 27 件も期待どおり）。M-24 の根拠は u9 の行の assert で、連鎖の 5 件は根拠にしていない。全回帰・D・P 軸・M の 22 件は 1 巡目の結果を再利用（変わったのは test 3 class の assert と、全回帰では Skipped になる実機の case だけで、fixture・SetUp・runner は同じ。変わった 3 class は J-2 の基準 run で Passed）。`contract-audit`・`docs-audit` は `d8b1b009` で errors 0。判断の bundle はローカル固定（取得案内 `content-unit-overlay-judgment-c-judge-2.txt`。`judgement2.md` は C' の blind 入力に入れない）。
  - 未解決の阻害の指摘: なし。非阻害: `MismatchedRecord_…` の test に同じ assert の行が 2 行重なる（振る舞いは変わらない）。後続の入力: F-1（Unity の test の process の同時実行は定数の revision の fixture が user 共通の lock で干渉する。実行担当は直列に流す）、F-2（driver の process の終了コードが 2 巡とも取れていない。判定には使っていない）。
- **証拠の追加（証拠の監査 1 巡目の CP-1・CP-2 から。implementation head `adb83054`、引き継ぐ commit `0af502b0`）:**
  - 実行担当 J-3（Anthropic Opus の新しい session）: 開始の前と実行中（約 3 分ごと、17 回）に CIM で Unity の process を記録し、この run の Unity と子の import worker だけだった。全 EditMode 回帰は 3508 件、Passed 3432・**Failed 0**・Inconclusive 25（全て `SampleGame.Tests.Rendering.Vfx` の `-nographics`）・Skipped 51、step は Inconclusive を理由に failed・exit 1、`error CS` 0。XML の後の終了の stall を手順で止めた（note あり）。`contract-audit` exit 0・errors 0・warnings 0、`docs-audit` exit 0・errors 0（警告 3 件は検査 3 の harvest の頃合い）。生の出力を含む bundle はローカル固定・別 process で読み戻し済み（取得案内 `content-unit-overlay-judgment-c-run-3.txt`）。J-3 の後に PC が再起動したが、J-3 は再起動の前に bundle と取得案内まで終えていた。
  - 判断担当（同じ session の再開。証拠の監査の 2 件の欠けを決定記録として渡した）: **総合 GO。** 全回帰の軸は J-A を J-3 で置き換えた（最終 head の証拠そのものなので再利用の説明は要らない。J-A と 1 巡目の流し直しは経緯として残す）。J-A と結果が違うのは 1 巡目に落ちた `…("attach fails")` が Passed になった 1 件だけで、同時実行の汚染の読みと整合する。Failed 0 なので既知の失敗の受容は使わない。機械検査の軸は J-3 の生の出力。最終の軸: D・P・R・E・全回帰・X（実機 E1〜E4、J-2）・機械検査が全て成り立つ。未解決の阻害の指摘なし。判断の bundle はローカル固定（取得案内 `content-unit-overlay-judgment-c-judge-3.txt`。`judgement3.md` は C' の blind 入力に入れない）。

## 8. Phase C'

- 状態: 独立レビュー 完了（1 巡目）、証拠の監査 完了（2 巡目、PASS）

### 証拠の監査（1 巡目）

- 担当: Anthropic（Claude Code CLI、Opus）の新しい session。§5 が優先する OpenAI（Codex CLI、`gpt-5.6-luna`）は独立レビューの後に利用の上限に達し使えない（owner、2026-12-06）ので、§5 の代わりの担当にした。Phase A〜C の会話を持たないが、Phase A・B・発見 C・判定 C と同じ系列なので `独立性制約あり`（共通の盲点がありうる）。
- 入力: C' blind bundle 1 巡目（取得案内 `content-unit-overlay-c-prime-blind-1.txt`。指示書、凍結した Phase A revision 5 の §0〜§5、`4465ca2a` の本書の §6、`163181e0..adb83054` の完全 diff（`docs/handoff/` を除く）、規則の写し、判定 C の実行担当 J-A・J-B・J-2 の bundle（加工なし））と、`adb83054` の tree。§7・§8 の所見、判定 C の判断担当の照合 script・出力・判定、HANDOFF、PR は渡していない。Unity は実行しない。
- 1 巡目の 1 回目の起動はネットの断（`ENOTFOUND`）で API に届かずに終わった（packet に何も残していないことを確かめた）。新しい session で起動し直した。
- **結果: FAIL（阻害の指摘 2 件。どちらも証拠の欠けで、製品の誤りを示す観測は無い）。**
  - **CP-1:** 全 EditMode 回帰の Failed 1 件（`ContentUnitStartupInstallTests.FailureAfterInstall_ClosesTheAssetManagementDirectory("attach fails")`）が §5 の既知の受容の signature に当たらず、flow.md の既知の失敗の受容の (2)（signature の照合）・(3)（単独・直列の流し直し）・(4)（既知の課題への接続）の証拠が bundle に無い。並行の干渉（J-A のこの test と J-B の M-04 の run が同じ `UnitRegistrationFixture`（contentSet・revision が固定）を同じ時刻に使い、process をまたぐ lock の file がぶつかりうる）は強く推定するが確定していない。解消の案: 同時に動く Unity が無い状態で、`adb83054` の製品の tree で直列に流し直す（少なくとも `Build.Units`、全回帰でも可）。
  - **CP-2:** 機械検査（`contract-audit`・`docs-audit`）の生の出力が、どの bundle にも無い（§5 の M の段落の (3)、§2.7 の機械検査の行）。
- 確かめた事: 3 つの bundle の索引の sha256 と bytes を zip の entry も含めて全件照合し不一致 0。製品の tree はどの run でも head と同じで、2 巡目の取り直しと 1 巡目の再利用は flow.md で説明できる。実機の case は独立に書いた照合 script（期待は fixture の YAML と固定 patch の bytes から計算）で J-2 の E1〜E4 の全ての欄が期待と一致し、E1 は §2.7 の表の 1 行目。M-1〜M-25 は 25 件とも凍結版の M の文どおりの誤りで、名指しの test は全て assert の失敗で赤（2 巡目の M-5・M-24・M-25 を含む）、基準は J-B 167 件・J-2 46 件全て Passed。全回帰の Inconclusive 25 は `-nographics` の VFX、Skipped は `[Explicit]` の class と Ignore 2 件。
- 後続の入力: `UnitRegistrationFixture` の identity が固定で lock が machine 全体で共有される（実行の手順で並行を禁じるか、fixture の revision を run ごとに変える）。E1 の上書きの digest は Play ごとの実測でない（DC-F1 と同じ）。(b) の台帳の snapshot は起動の直後だけ。失敗した `Install` の登録が process に残り後続の test が連鎖して落ちる（M の赤の読みを曇らせる）。driver の終了コードが取れていない。
- 見られなかった範囲: AC の小項目と test の完全名の対応表、機械検査の出力、外部 root の中身、offline の .NET テスト、`ContentUnitStartupInstallTests` が head で単独なら通るかの証拠。
- **進行役の処置:** CP-1・CP-2 は観測の欠落（CP-1）と収録の不備（CP-2）。最終の head `adb83054` では全回帰を取っていないので、実行担当 J-3 が他の Unity の無い状態で全 EditMode 回帰を直列に 1 回流し、`contract-audit`・`docs-audit` の生の出力と合わせて bundle にする。その後、判定 C の判断担当が判定を更新し、証拠の監査 2 巡目（同じ担当の再開。自分の指摘への決定記録と新しい bundle だけを渡す）を行う。

### 証拠の監査（2 巡目）

- 担当: 1 巡目と同じ session の再開（Anthropic Opus、`独立性制約あり`）。入力: C' blind bundle 2 巡目（取得案内 `content-unit-overlay-c-prime-blind-2.txt`。CP-1・CP-2 への決定記録と J-3 の bundle（加工なし））。判定 C の判断担当の所見・判定は渡していない。範囲は CP-1・CP-2 の解消と J-3 の bundle だけ。
- **結果: PASS（阻害の指摘 0 件）。** CP-1: J-3 の bundle の 15 件の sha256・bytes が一致、対象の tree は `adb83054` と同じ、全回帰は Failed 0（J-A と test の名前の集合が完全に一致し、結果が変わったのは `…("attach fails")` の Failed → Passed の 1 件だけ、AC の class は全て Passed）、開始の前と実行中に他の Unity は無かった（1 巡目に干渉の疑われた `Build.Units` の時間帯の前後の標本にも無い）、停止は Harness README の手順どおりで §2.7 により証拠に入る。§2.7 の offline の軸の条件を受容に頼らずに満たす。CP-2: `contract-audit`・`docs-audit` の生の出力で errors 0、asmdef の変更 0・`#nullable enable`・`record` なしを full.diff で補助的に確かめた。
- 後続の入力: Unity の有無の記録は約 3 分ごとの標本で、短い process は見えない（並行の無さの示し方として粗い。手順で並行を禁じるか、fixture の revision を run ごとに変える案と合わせる）。runner の pwsh の終了コードは直接取れていない。
- 見られなかった範囲: 決定記録の範囲の外（他の finding、実機の case と M の再読、全 diff）、生の command line、Unity の実行。

### 独立レビュー（検証の前）

- 担当: OpenAI（Codex CLI、`gpt-5.6-luna`、effort medium）の新しい session。B・発見 C（どちらも Anthropic）と別の系列。プローブは通り、本番の log に上限の行は無かった。
- 入力（blind）: 凍結した Phase A（commit `5df12c8f` の本書、revision 4）、`4465ca2a` の本書の §6 だけ、`163181e0..3c401c0b` の完全 diff（`docs/handoff/` を除く）、`3c401c0b` の tree（`docs/handoff/` は program だけ、`unity/Assets/Packages` を除く）、規則の写し（AGENTS.md、phase-c-prime.md、flow.md、phases-and-handoff.md、review-evidence.md）。発見 C の所見、§7、PR は渡していない。静的なレビューで、テストは流していない。
- 1 巡目: 阻害の指摘 0 件。
- 後続の入力: IR-F1: T2・T3 は判定 C で確かめる。IR-F2: 動作確認の Unity は終了の時に止めたので、record は成功の判定の根拠に使わない（判定 C の証拠で読む）。IR-F3: 実際の Play の button の経路（Save・Refresh・ledger・initializer・config の適用）の接続は、凍結どおり後続の S4-4b-5 の対象。
- 残存リスク（担当の記述）: 実機での Unity の native の登録の順・解決の結果・終了の後の後始末は静的には確定しない。
- 見られなかった範囲: テスト・Unity の実行・PR・他の版の HANDOFF・他のレビューの所見。

## 9. Phase D

### Evidence の保存・引渡し確認（2026-12-06）

- 担当: Phase A〜C' に関与していない Anthropic Opus の新しい session（進行役が起こした。非対話）。引き継いだ commit `a492dd79`（local branch `claude/content-unit-overlay-phase-d`、`claude/content-unit-overlay` の先端と同じ）。implementation head `adb83054` は HEAD の祖先で、差は本書だけ。
- 判定の入力と C' の入力: 取得案内 9 つ（判定 C の run-a・run-b・run-2・run-3・judge・judge-2・judge-3、C' の blind-1・blind-2）の reference と期待 packageSha256 で、非仮想化の pwsh から別 process の `fetch` を 1 つずつ実行し、9 つとも `passed`（file の数は 39・7・32・16・16・6・9・88・17）、各 bundle の README を読めた。状態: **確認済み**（ローカル固定、未昇格）。
- レビューの出力: 発見 C（1 巡目と DC-1 の確認）、独立レビュー（指示書・起動 script・最終メッセージ・Codex の log）、証拠の監査（1 巡目の指示書・1 回目の断・1 巡目の結果・2 巡目への決定記録・2 巡目の結果）の 12 file は進行役の作業 file にしか無かったので、加工せずに同じ task に `evidence stage` で固定し、別 process の `fetch` で `passed`・12 file、2 巡目の結果を読めた。取得案内は `content-unit-overlay-review-outputs.txt`。状態: **確認済み**（ローカル固定、未昇格）。判定 C の所見（judgement*.md）は判断担当の bundle にあり、この bundle に入れていない。
- 取得案内の置き場: main checkout の git 管理外の 2 か所に分かれている（`artifacts/handoff-guides/` の下の 2 つの folder と `docs/agents/evidence-guides/`）。judge は前者だけ、run-a・run-b・run-2 は両方（内容は同じ）、他は後者だけにある。今回の取得はどちらからでも成り立った。置き場を 1 つにするかは workflow の改善の候補（PR に書く）。
- 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い（review-evidence「保存先とリモートへの配布」の既定）。保持は Storage の条件（task の終了 + 30 日）。task `content-unit-overlay` は `active/end-not-recorded`（version 1）で、終了はマージの判断の後に owner の決定で記録する。
- 未保存分: 無い。所見と決定は本書（git 履歴）にあり、結論と後続は harvest 先と program に移した。B の動作確認と T1 の run（主・動作確認の worktree の `TestResults/scenario/s44b4/` と外部 root）は判定の入力にしていないので保存しない。
- Evidence の日次清掃 job: `pwsh tools/artifacts.ps1 evidence schedule status` が `passed`（登録あり、次回 2026-12-07 03:00）。job 自身の前回の結果は `partial`（blocked 16、OS の lastResult 2）で、この確認の基準の外なので直していない。

### 判定 C と C' の突き合わせ

- 判定 C（§7、最終 head `adb83054`）は総合 GO（D・P・R・E・全回帰・X（実機 E1〜E4）・機械検査）、証拠の監査（§8、2 巡目）は PASS・阻害なし、独立レビュー（§8、別の系列の Codex）は阻害なし。全回帰の値（J-3: 3508 件、failed 0、Inconclusive 25 は `-nographics` の VFX、skipped 51）、実機の case の照合（判定 C の照合 script と証拠の監査の独立の照合 script が、J-2 の E1〜E4 の全ての欄を期待と一致と読み、E1 は §2.7 の表の 1 行目）、M-1〜M-25 の検出（両方とも 25 件が凍結版の M の文どおりで、名指しの test が assert の失敗で赤）は食い違わない。
- 1 巡目の全回帰の失敗 1 件は、判定 C が並行の Unity の汚染と読み、証拠の監査は受容の証拠の欠け（CP-1）とした。最終 head の直列の全回帰（J-3）で failed 0 になり、両方の記録が一致した。機械検査の生の出力の欠け（CP-2）も J-3 で埋まった。
- 独立性: Phase A〜C' と Phase D の担当は、独立レビュー（OpenAI の Codex）を除き全て Anthropic Opus の別々の session（`独立性制約あり`。共通の盲点がありうる）。

### 決定記録と harvest

- harvest（[ドキュメント方針](../README.md) に従い、恒久の知見だけを観測と契約として書いた。凍結した契約を緩める読みは足していない）:
  - 13 章: 「単位の base に重ねる上書き」を新設（起動の組、口と条件、区間と照合、影、追加との関係、解決、route、解除、測った設定）。「単位の索引と取得」に「単位の記録の写し」と写しの掃除の既知の欠けを足し、budget の対象に写しを足した。「base と上書きの登録契約」の個数・時点・照合・範囲、「単位に分けた revision の登録」の identity と役割、「単位の追加」の上書きとの関係、供給元の数と route の `OverlayProvider`、「まだ保証しないこと」の供給元の行の「単位の session に上書きを重ねない」趣旨を直した（DC-F2）。
  - 18 章: §4「単位に分けた build」の「Editor の Play の入口と起動の設定は単位を使わない」を直し（DC-F2）、「上書きの build と逆引き」に「単位に分けた base」（計画の単位の overload、記録の和、base の identity、起動の組）を足した。
  - 35 章: 「重ねる経路」を拒否から介入（Built + open scenes と Built + local edits の置く値・key・`Blocked`）に書き換え、経路 8・9 の文、取得の操作の単位の段の記録の写し、record の `overlayBaseUnits`、確かめた範囲を直した（DC-F2）。
  - 04 章 §4.7: 単位の起動の排他から上書きの 2 key を外し（digest は残す）、「単位の base に重ねる上書きの起動の設定」（判定の表、`Install` の (1)(2)、`onInstalled`、log の行、key の正本）を足した（DC-F2）。
  - 実測の事実: 「単位の base に上書きを重ねる（Editor、6000.6.9f1）」（J-2 の record の値）と、「測り直し」に `ContentUnitOverlayCases` と driver の起動、Unity の test の process を同時に 2 つ走らせない観測を足した。
  - program: §5.3 に結論、§8 の S4-4b-4 を完了に、S4-4b-5 の行の入力、「S4-4b-4 から移送した入力」（S4-4b-5・S4-4b-6・S4-3b-2・S4-3c-2・S4-4d・S4-5 と次の判定 C の行。§2.8、§7 の DC-F1・F-1、§8 の IR-F3 と証拠の監査の後続の入力）、U11 の (aq)〜(au)（F-1・F-2、Play 1 回分の config の層、積み直し、重なった assert の行）。
  - docs/README.md に S4-4b-4 の段落、driver と offline の test のコメントが本書を指す所は harvest 先と本書の commit を指すように直した（コメントだけ。製品の振る舞い・テスト・asmdef は変えていない）。
- 機械検査: `docs-audit` errors 0（警告 3 は検査 3 の harvest の頃合い。本書の削除で 1 件減る）、`contract-audit` errors 0。
- 後始末の残り（マージの後）: WIP の local branch `claude/content-unit-overlay-b-wip`（`10caeb5a`）は §6 のとおり取り込み済みだが `claude/content-unit-overlay` の祖先ではないので、`git branch -d` では消えない。判定 C・動作確認の worktree（`osm-s44b4-dc`・`-op`・`-ja`・`-jb`・`-j2`・`-jd`、どれも clean・detached）と検証用の checkout X は進行役の後始末。
- 人間に返す事項: マージの判断だけ（未決事項 なし）。

### 外部実装レビュー（owner の依頼、2026-12-06）

- 対象: Phase A revision 5、implementation head `adb83054`（PR head `a492dd79`。HANDOFF が残った head で受けた）。PR #246 のコメント（2026-12-06T14:47Z）。静的な確認で、ローカル固定の evidence bundle の取得と Unity の実行はしていない（C・C' の証拠の独立の再監査ではない）。
- 結論（レビューの記述）: 主設計を支持。Phase C の GO を覆す主要な欠陥は見つからない。Phase D の harvest と、下の指摘 1 の局所の整理を経てマージを推奨。A0/A1 への差し戻し・追加の分割・実機 E1〜E4 の全面の再実行は求めない。
- **指摘 1（P2）:** `ContentCacheStore.WriteUnitRecords` は 1 つの予約の後に file ごとに置き換えるので、途中の IO の失敗で先の写しが残るが、`ContentUnitRecordsState.Failed` は「どの写しも置いていない」と書く。`StoreUnitRecordsAsync` の取消の検査は source を読む前だけ。部分の保存は digest の照合で整合を壊さず再取得で回復するので、複数 file の巻き戻しは過剰。契約と結果の文面を合わせ、書き込みの直前を最後の取消の点にする。**採否: 後続（owner が「後続が妥当」と決めた）。** program の「S4-4b-4 から移送した入力」の S4-3c-2 の項へ送った。13 章の harvest は、Phase D の担当が実装の文面どおり「IO の失敗でも置かない」と写していたので、観測どおり（IO の失敗では検証済みの写しが残りうる、最後の取消の点）に直し、「まだ保証しないこと」に足した。
- **指摘 2（Phase D）:** 実証済みと後続への入力を分ける（13・18・35 章の契約、program §8 の S4-4b-4 の表示、S4-4b-5 の受け入れ条件として実際の Play ボタンの 2 経路と S4-4b-4 の完了を前提に、検証基盤の後続の入力）。**採否: 採用（Phase D の harvest で扱った）。** 進行役が harvest を照合した: 13 章に digest の意味（単位の base では索引の SHA-256）・起動の組と順・metadata の費用（全単位の `transport.json` を読む）・後から足す単位の制約、18・35 章の介入と record、program §8 の S4-4b-4 を完了、「S4-4b-4 から移送した入力」の S4-4b-5 の (1) に実際の Play ボタンの 2 経路、次の判定 C の行に検証基盤の入力（digest の Play ごとの実測、並行の Unity の干渉、`Install` の失敗の連鎖、台帳の snapshot、driver の終了コード）があった。足りなかった S4-4b-5 の行の開始の条件に、S4-4b-4 の Phase D を足した。
- 回帰: 文書と program だけの変更なので取り直しは無い（flow.md の「`docs/` と HANDOFF だけの変更は何も取り直さない」）。
