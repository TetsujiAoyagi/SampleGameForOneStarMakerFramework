# S4-3c-5 cache の lock を狭める（HANDOFF、Phase A revision 1、凍結済み）

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C は GO、証拠の監査は PASS、全回帰ゲートは不成立（Unity の終了コード 2）を owner が受容（§7）。owner がマージを決めた。Phase D の保存・引渡し確認と harvest は済み（§9）。本書は次の commit で削除する）
- branch: `claude/s4-3c-5-cache-lock`
- implementation base commit: `86dd4cb0`（凍結の時の `develop` の head。branch はこれを取り込んでいる。A1 の code の読みと測定もこの code で行った。Phase B の範囲は「Phase B の commit が変える file」で、この base から HEAD までの差分に入る Phase A の文書（この HANDOFF、上位の計画の §6.1 の行）は範囲に数えない）
- implementation head commit: `63a18541`
- A3 凍結記録: owner（root）が 2026-12-10 に凍結を承認した（会話の指示。対象は revision 1、この記録を含む commit。外部計画レビュー 3 巡（PR #260 のコメント）の後）。承認は I3 の保証の変更を含む: 予算を下げる変更（`SetBudget`）は既に在る予約を取り消さず、その予約は書き終えるまで新しい予算を超えうる（今は `SetBudget` と install が同じ transaction で直列なので起きない状態。外部計画レビュー 3 巡目の注記）。
- risk: `high`（並行処理、lease の寿命と所有、cache の中の削除の規則、公開 API の追加）
- owner: root（依頼者）
- created: 2026-12-10
- expires: 2027-01-31（上位の計画 [CONTENT_CACHE_STRATEGY.md](CONTENT_CACHE_STRATEGY.md) と同じ。期限時は owner が更新・廃止を判断する）
- harvest to: `unity/Assets/Docs/Architecture/13-resource-system.md`「DIST transport と disk cache の境界」「壊れと片付け」「保持の根と利用の順」「まだ保証しないこと」、`docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md`（lock を握る区間の実測）、上位の計画 §6.1 の 4 行目と [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の §5.3・S4-4b-10 の行
- Phase A snapshot の取得案内・状態: 未生成（判定 C の照合 script を A3 で凍結しないので、機械向けの期待値 file は無い。§5）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の生の結果は 3 つの bundle に分かれる。(1) head `37bd6550` の取り直し（限定 run 1、patch の run 29）: 取得案内は repo の外の取得案内の置き場の `evidence-guides/s4-3c-5/s43c5-judge-evidence-2-guide.md`（判断担当（取り直し）が別 process の fetch で読み戻しを確かめた）。(2) head `491fbe6a` の前の run（再利用した patch の run 23 本と T3 `c-t3-1` を含む）: 同じ置き場の `s43c5-judge-evidence-guide.md`。実行指示書は同じ置き場の `s43c5-judge-prep-guide.md`（前）と `s43c5-judge-prep-2-guide.md`（取り直し。再利用の扱いの表 `reuse-table.md` を含む）。取り直し 2 の実行指示書（head `63a18541`。限定 run 1、patch の run 39、再利用の表）は同じ置き場の `s43c5-judge-prep-3-guide.md`（判断担当（準備。取り直し 2）が別 process の fetch で読み戻しを確かめた）。(3) 取り直し 2 の生の結果（head `63a18541`。限定 run 1、patch の run 39）: 取得案内は同じ置き場の `s43c5-judge-evidence-3-guide.md`（判断担当（取り直し 2）が別 process の fetch で読み戻しを確かめた）。取り直し 2 の再利用の 13 本は (1)（6 本）と (2)（7 本）、T3 は (2) のまま。どの bundle も判定の結論・所見を含まない
- C' blind bundle の取得案内・状態: 未生成（証拠の監査の packet は進行役が固定入力から作る。引継ぎ票）
- 引継ぎ票:
  - 全回帰ゲートの流し直しの結果（2026-12-11、`07652173`）: 不成立。前の run と同じ形（step の `failure` が Inconclusive と `Unity process が正常終了しませんでした: 2` の 2 行、test の failed 0、compile error 0、Inconclusive は描画の 25 件、見張りは止めていない）。原因は調べていない。§7 の全回帰ゲートの「進行役の決定」により、次は進行役が owner へ返す: §5 の凍結した実行条件を `-WithGraphics` に替えて流すか（凍結条件の変更なので owner の判断）。下の票は全回帰ゲートの実行担当に宛てた物で、owner が条件を決めた後に流す時は、その決定に合わせて進行役が書き直す。
  - 全回帰ゲートの結果（2026-12-11、`5460d32f`）: 不成立。step の `failure` が Inconclusive と `Unity process が正常終了しませんでした: 2` の 2 行（test の failed 0、compile error 0、見張りは止めていない）。原因は調べていない。次の担当は進行役で、取り直すか、B へ戻すか、owner へ返すかを決める（§7 の全回帰ゲート）。下の票は全回帰ゲートの実行担当に宛てたもので、取り直す時はそのまま使える。
  - 次の Phase・役割: Phase D の担当（harvest と HANDOFF の削除）。owner はマージを決めた（2026-12-11、会話の指示。§7 の全回帰ゲートの「owner の決定」）。マージそのものと、マージの後の task の終了・worktree の後始末は進行役が行う。HANDOFF は全節を読む。
  - 次の作業: osm-workflow の SKILL.md の「Phase D」「完了」と `review-evidence.md` の「Phase D の保存・引渡し確認」に従う。(1) §0 の各 snapshot・bundle（判定 C の evidence bundle 3 つ・実行指示書 3 つ・全回帰ゲートの記録 3 つ）の保存と取得案内を確かめる（同じ bundle の確認結果は再利用してよい）。(2) §0 の harvest to に、恒久的に残す知見だけを書く（13 章は Phase B で書いた契約の文面を、§7・§8 の後続の入力（既知の取消の例外、版の混じった process、別名の実機の未確認、T3 の写しの経路）と突き合わせて直す。`CONTENT_CACHE_DIRECTORY_BUILD_FACTS.md` に §1.1 の lock を握る区間の実測。上位の計画 `CONTENT_CACHE_STRATEGY.md` §6.1 の 4 行目と `PLAY_CONTENT_RESOLUTION_PROGRAM.md` の §5.3・S4-4b-10 の行。後続へ送る入力は所有する後続スライス・program に書く）。公開文書は観測として書き、既存の契約を緩める読みを残さない。(3) HANDOFF を削除する。(4) `docs-audit` と `contract-audit` を流す。(5) commit する。product の code と test は変えない。
  - 必要な権限: Artifact Storage の通常操作（fetch・status）。Unity は要らない。
  - 停止規則: harvest で凍結条件・契約の変更が要ると分かったら書かずに止める。owner の決定を変えない。task の end とマージはしない（進行役）。
  - 引き渡さないもの: なし。
  - 進行の条件（Phase B から全回帰ゲートまで共通）: 各担当は進行役が CLI の非対話の session で起こす。owner は応答できないので、確認を求めずに停止規則で決め、止まる時は理由を最終メッセージに書いて終える。他の担当を起こさない。担当は自分の worktree で commit までを行い、push と PR の状態ブロックの更新は進行役が行う。
  - 引き継ぐ commit: この票を含む commit（実値は起動の指示と PR の状態ブロックで渡す）。

## 1. 目的と対象外

- 目的: 同じ content の cache root を使う取得・観測・回収が、別の取得が取得元から読んでいる間も、待たされて失敗せずに進む。そのときも、検証していない bytes を使わないこと、使用中・根・書き込み中の物を消さないこと、予算を超えて書かないことを崩さない。
- 利用者: (a) 1 台の PC で複数の Editor・checkout から同じ cache root を使う開発者（取得の途中の Play・観測・別の取得で `Busy` に当たる人）。(b) host application を作る人（取得の結果を登録まで使う code を書く人）。(c) 観測の UI と明示の操作を作る S5 の担当（取得の途中に cache の状態を読む人）。
- 対象外: 並列の取得そのもの（1 つの供給の中で互いに独立な単位を同時に取る形）と、走っている先読みを要求で止める形（どちらも S4-4b-10）。検証を省く形（S4-3c-4 の D-4 で採らないと決まった）。合間の回収を background へ移すこと（§2.5 の分割の判断）。Player（S4-5）。古い版の OSM の process と同じ cache root を分け合う時（上位の program の U11 の (be)）。HTTP の取得元の実機（S4-3b-2）。
- 現況（`86dd4cb0` の code と、§1.1 の実測）:
  - cache root の transaction（`control/transaction.lock` を `FileShare.None` で開く OS の排他。`ContentCacheStore.AcquireTransaction`、`ContentCacheStore.cs:252`）は、待たずに `Busy` を返す。別の process にも効く。
  - `ContentInstaller.InstallCore`（`ContentInstaller.cs:43`）は 1 つの transaction の中で、manifest の読み、到着点の再利用の判定（全 hash）、容量の確保（片付けと木の走査と追い出し）、取得元からの全 file の読みと staging への書き込み、staging の全 hash、公開の rename、利用の記録の書き込みを行う。
  - 1 つの entry の取得（`ContentAcquisition`）は transaction を、到着点の前の `Inspect`、到着点の判定（`JudgeInstalled`、全 hash）、install、取得の後の `Inspect` の 4 回取る。単位の取得はこれを単位ごとに繰り返し、組の確認（`CheckDemandFits`）、索引の写しと単位の記録の写しの書き込み（それぞれ容量の確保を含む）、単位の状態と記録の読みで、さらに transaction を取る。
  - 登録の前の検証（`InstalledRevisionVerifier.Verify`、`InstalledRevisionUnits.Verify`）は transaction を取らず、revision の読みの lease（`ContentRevisionGate.AcquireRead`）の中で全 hash する。一方、`ContentCacheStore.ValidateInstalled`・`JudgeInstalled` と installer の再利用の枝は、同じ全 hash を transaction の中で行う。
  - 片付け（sweep）は `staging/` の下を印に依らず全て消す（`ContentCacheStore.Sweep.cs:97`。上位の計画 §6.2 の妥協。撤去の条件は「install の transaction を外す時に staging の生存の lock に置き換える」）。
  - lock の無い窓: 単位の組の取得（`ContentUnitAcquisition.AcquireLeasedAsync`、`ContentUnitAcquisition.cs:328`）は組の全ての単位を取り終えてから読みの lease を取る。先に取った単位は、後の単位の取得の間と、取り終えてから lease を取るまでの間、別の process の容量の確保から守られない（呼び手の保護の列は自分の process の確保にだけ効く）。head を追う取得では、取得が成功してから host が選択の根を書くまでの間、同じ窓がある（上位の program の「S4-3c-3 から移送した入力」の lock を狭める行の (1)）。
  - 13 章「cache root の path」は、lease の key が path の文字列なので 8.3 の短い名前などの別名で開いた process の間では保護が効かない、と書く。code の上では、`RevisionProcessLease`（`RevisionProcessLease.cs:54-58`）は path の key に加えて identity（revision 名と target）の key も取るので、revision の lease は別名でも衝突すると読める（A2 の指摘。§1.4 で同じ process の中では確かめた。§2.5 の A1-7）。
  - `Clear`・`Verify`（`ContentCacheStore.Maintenance.cs`）は transaction を操作の全体で持つ。

### 1.1 実測（2026-12-10、A1）

窓のある Editor（Unity 6000.6.9f1、`86dd4cb0` と同じ製品の code の main checkout）の eval から background thread で製品の公開 API を呼んだ。取得元は既定の cache root に在る SampleGame の `spring-full` の installed の revision 1 つ（`content` の下 253 file、6,671,509 bytes）を、そのまま手元の directory の取得元（`LocalContentArtifactSource`）として読んだ。cache root は C: の一時 directory で、run ごとに空から始めた。warm（同じ file を直前の run で読んだ）。5 run。

| 区間（どれも 1 つの transaction の中） | ms（5 run） |
|---|---|
| 空の cache への install の全体（`InstallAsync`。片付け・確保・取得元の読みと staging の書き込み・staging の全 hash・rename・利用の記録） | 851・668・664・663・685 |
| 参考: 同じ file を同じ形（81,920 bytes の buffer、async の読み書き）で別の directory へ写すだけ（取得元の読みと staging の書き込みに当たる） | 370・377・385・364・413 |
| 参考: 同じ volume の directory の rename | 1.6〜1.9 |
| `ValidateInstalled`（1 回の全 hash と receipt・manifest の検証。staging の全 hash とほぼ同じ量） | 243・234・276・226・236 |
| 既に在る revision への install（`AlreadyInstalled`。再利用の判定の全 hash） | 317・318・388・310・308 |
| entry 1 個の cache の `Inspect` | 13〜17 |
| entry 1 個の cache の `Evict(long.MaxValue)`（片付けと走査だけ） | 38〜42 |

- **待たされた側:** install を始めて 30 ms 後から、同じ cache root の別の store の `Inspect` を約 5 ms ごとに呼んだ。install が終わるまでの呼び出しは全て `Busy` だった（run ごとに 83〜102 回。`Busy` 以外の失敗は 0）。待つ口が無いので、install の全体（約 0.66〜0.85 秒）が待たされた側の失敗の幅になる。
- **読み:** 手元の directory の取得元でも、lock を握る時間の約 55〜60% が取得元の読みと staging の書き込み、約 35% が staging の全 hash で、公開の rename は 1% に届かない。HTTP の取得元では取得元の読みが通信の時間になり、lock を握る時間に上限が無い。容量の確保の片付けと走査は cache の file の数に比例する（S4-3c-4 の実測では 128 entry・32,768 file で `Evict(long.MaxValue)` が約 1.2 秒）。
- **測っていないもの:** cold（OS の file cache を空にする手段が無い。S4-3c-4 と同じ）、実の Play の押下の lock の区間（単位に分けた revision の取得元が手元に無い。Play 1 回の区間は §1.2 で code から数えた）、HTTP の取得元、別の PC。値は SampleGame の 1 つの revision の物で、方式の閾値にしない（上位の program §5.3）。

### 1.2 Play 1 回の transaction の区間（code を読んで数えた。実行して数えていない）

単位に分けた revision の Editor Play（SampleGame の host、cache に在り候補が見つかる時）: host の予算の照合（`ReadBudget`）1、選択の根の宣言（`DeclareSelection`）1、候補の選択（`Inspect`・単位の状態の読み）2〜3、起動の後の起動の根（`MarkLaunched`）1、合間の回収（`Evict`）1。要求の時点の取得が走る単位ごとに、到着点の前後の `Inspect` 2、到着点の判定 1、install 1、組の確認 1。全 hash を含む区間は到着点の判定と install（staging）で、それ以外は receipt と木の走査である。

### 1.3 UC ごとの利用者の入力

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの（誰がいつ） | 目的からの正当化 |
|---|---|---|---|
| 別の Editor・checkout が取得している間に Play を押す | なし（今と同じ） | lock を待つ上限（Framework の既定値。`86dd4cb0` の今は 0） | 目的は「待たされて失敗せずに進む」ことで、利用者の操作を足さない |
| 取得の途中に cache の状態を読む（S5 の UI、`Inspect`） | なし | 書き込み中の予約の一覧（Framework が予約から自動導出） | 目的は観測が取得の途中でも進むこと。予約は容量の持ち主の説明に要る |
| host が取得の結果を登録まで使う | なし（host の code は Framework の口を呼ぶだけ） | 取得が渡す読みの lease（Framework、取得の時） | 目的の「使用中の物を消さない」を、取得から登録までの間にも成り立たせる |
| head を追う取得（host） | なし | 取得の保持（Framework が取得の時に作り、host の code が根の宣言の後に返す） | 同上（取得から根を書くまでの窓を無くす） |

利用者の入力は増えない。host が書く code は、取得の口を保持つきの口に替えて、根の宣言の後に保持を返すだけである（§3）。

### 1.4 凍結の前の前提の確かめ（2026-12-10、外部計画レビュー 1 巡目の提案）

§4 の差し戻し条件のうち設計の根に当たる 2 つを、B の前に確かめた。test ではなく、使い捨ての小さな program と Editor の eval で、製品に何も残していない。

- **生存の file（A1-2）:** Unity 6000.6.9f1 に同梱の Mono（6.13.0）で、file を `FileMode.CreateNew`・`FileShare.None`・`FileOptions.DeleteOnClose` で開いたまま待つ process（持ち主）と、同じ file を `FileShare.None` で開こうとする別の process（判定する側）を Windows の上で動かした。持ち主が生きている間の 2 回の判定は、どちらも `IOException`（HResult の下位 16 bit が 32、共有違反）で、file は在った。持ち主を `Stop-Process -Force`（`TerminateProcess`。`finally` も破棄も通らない）で終わらせ、終了を確かめた後の判定は `FileNotFoundException` で、file は消えていた。**前提は成り立つ。** 記録の無い・生存の file だけの場合と、読みの拒否（access denied）の場合は試していない（AC5 と T3 の死の case が見る）。
- **path の別名（A1-7、AC12 の前半）:** 窓のある Editor（`86dd4cb0` と同じ製品の code）の eval で、一時 directory の長い名前の cache root に §1.1 の revision を install し、その content の path（長い名前）で revision の読みの lease（`ContentRevisionGate.AcquireRead`）を取った。同じ root を 8.3 の短い名前で開いた別の store の `Evict(0)` は `BudgetUnsatisfied` で終わり、entry は残った。lease を返した後の同じ `Evict(0)` は entry を `Deleted` で消した。**前提は同じ process の中で成り立つ。** process をまたぐ時は OS の lock の file の identity の key（`RevisionProcessLease.cs:54-58`）に依り、code を読んだだけで、この slice では確かめない（未確認のまま 13 章に書く。T3 は別名を使わない）。
- **副次の観測:** 最初の試行は eval が lease を返さずに例外で抜け、同じ Editor の中で、別の cache root の同じ revision 名の entry も、どの store からも追い出せなくなった（identity の key が cache root を含まないことの、安全側の過剰な保護。§2.4 の U11 の行）。Editor を開き直して消えた。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: 取得元からの読みと検証の全 hash の間 cache root の transaction を握らずに、予約と公開の安全（予算を超えて書かない、同じ revision を二重に公開しない、検証していない bytes を公開しない）と、install の途中の staging の生存を保てるか。保てた時、同じ cache root の観測・別の取得・回収が、その間に `Busy` にならずに進むか。

### 2.1 用語

- **transaction**: `control/transaction.lock` の排他（今の名前のまま）。この文書の「lock」はこれを指す。
- **短い区間**: transaction の中で行う、取得元にも content の全 hash にも触れない区間。admission（片付け、計測、予約、staging と予約の作成）、公開（rename、利用の記録、読みの lease の受け渡し）、観測、追い出しと隔離、写しの書き込み。
- **予約**: install が admission で確保した bytes の権利。同じ guid の 3 つの物で表す: 生存の file `staging/<guid>.lock`、予約の記録 `staging/<guid>.reservation.json`（種類（転送・修理）・contentSet・revision・digest・target・intent・予約の bytes・版）、staging の directory `staging/<guid>/`（A1-2）。
- **生存の file**: install の持ち主が `FileShare.None`・`DeleteOnClose` で開いたまま持つ空の file。持ち主が落ちれば OS が handle を閉じて file が消える（§1.4）。
- **生存の判定**: 生存の file を `FileShare.None` で開こうとした結果だけで決める。共有違反なら **生きている**、file が無い・開けたら **死んでいる**、それ以外の I/O の失敗なら **判定できない**。記録の中身は生存の判定に使わない。
- **予約の扱い**（生存 × 記録）:

| 生存 \ 記録 | 正常 | 欠落 | 読めない・壊れた |
|---|---|---|---|
| 生きている | 残す。予約の bytes を数える | 残す（`Undetermined`）。使用量は不明（新しい予約は `UsageUnknown`） | 同左 |
| 判定できない | 残す（`Undetermined`）。使用量は不明 | 同左 | 同左 |
| 死んでいる | 3 つとも消す（ごみ。消すまで staging の directory の物理の bytes を数える） | 同左 | 同左 |

生存の file の無い guid（記録だけ、または directory だけ）は死んでいる。
- **修理の所有**: 修理の予約（種類が修理、予約の bytes が 0、staging の directory を持たない）。同じ identity の取得を 1 つに決める所有だけを表し、容量を持たない（A1-9）。転送へ移る時は、同じ生存の file のまま、記録を転送の予約に置き換える。

### 2.2 進める最低条件

**不変条件**（起きてはいけないこと。主張、崩しうる既存の経路、探索した境界、未確認の箇所）

- **I1 検証していない bytes を公開しない・使わない。** installed に現れる entry は、staging で全 file の size・SHA-256・集合を検証した bytes で、検証の後に書き換えられていない（今の契約）。再利用・到着点・登録の前の検証は、その時点の bytes を全 hash する（今の回数のまま。検証を省かない）。
  - 崩しうる経路: 取得元の読みを lock の外に出すと、検証の後・rename の前に、別の process の片付けや `Clear` が staging を書き換え・削除しうる（今は lock が塞ぐ）。同じ revision の 2 つの install が同じ final へ rename しうる。合流した側（A1-4）が先の公開を見て全 hash を省きうる。再利用・到着点の判定の全 hash を lock の外に出すと、判定と使用の間に entry が隔離・取り直しされうる。staging の最後の書き込みが閉じる前に hash が始まりうる。
  - 探索した境界: `ContentInstaller.InstallCore` の全体、`ContentCacheStore` の `ValidateInstalledUnsafe`・`ClassifyInstalledUnsafe`・`QuarantineUnsafe`・`JudgeInstalled`、`ContentAcquisition` の到着点（`ObserveArrival`）と `ReapplyArrival` の枝、片付けの段 (1)〜(3)、`Clear`、`ContentStagingMove.Move`。
  - 未確認: 製品でない process（手の操作、監視の tool）が staging を書き換える場合（今も保証しない）。
- **I2 使用中・根・生きている予約の物を消さない。** 読み・登録・取得の lease を持つ entry、有効な根が守る entry、生きている予約の staging と予約の記録は、片付け・追い出し・隔離・`Clear`・`Verify` のどれでも、どの process からも消えない。予約の生存が判定できない時も消さない。
  - 崩しうる経路: 片付けの段 (1)（今は staging を全て消す）、`Clear`（staging を全て消す）、予約の記録と staging の対応を絶対 path の文字列で取る実装（8.3 の名前などの別名で開いた store が、生きている staging を「記録が指さない」と読む）、生きているが記録の読めない予約（共有の mode の組や監視の tool で一時的に読めない）を「記録の読めない staging」として消す経路、`ContentStagingMove` の再試行。
  - 探索した境界: `ContentCacheStore.Sweep.cs` の段 (1)〜(5)、`ContentCacheStore.Maintenance.cs`、`RevisionProcessLease`（path の key と identity の key の 2 つを取る）、`ContentRevisionGate`。
  - 未確認: 古い版の OSM の process（片付けが staging を全て消す。§1 の対象外）。
- **I3 予算を超えて書かない。** 新しい予約は、admission の時点の予算に対して、installed・tombstone・写し・死んだ予約の物理の bytes と、生きている予約の bytes と、新しい予約の bytes の和が予算を超えない時だけ作る。生きている予約は、その予約の bytes を超えて書かない。予約の bytes が分からない予約（§2.1 の表で使用量が不明の行）が在る間は、新しい予約を作らない（`UsageUnknown`）。予算を下げる変更（`SetBudget`）は、既に在る予約を取り消さない（その予約は admission の時点の予算で入った物で、書き終えるまで新しい予算を超えうる）。新しい予算は、その後の admission に、既に在る予約を数えて効く。会計は §2.5 の A1-2 の表。
  - 崩しうる経路: 容量の確保の後に lock を返し、予約を lock の外で作る順序（2 つの admission が同じ空きを見る）。2 つの install が lock の外で同時に書く時、互いの書き込み中の bytes を数えない admission。予約の管理の file（記録・生存の file・受領の印）の bytes の計上漏れ。予算を下げた後の admission が既に在る予約を数えない順序。生きている予約の staging の実の bytes と予約の二重計上。予約の bytes が読めない生きている予約を 0 と数えること。単位の組の確認（`CheckDemandFits`）と写しの書き込みの確保（`WriteRevisionIndex`・`WriteUnitRecords`）が予約を数えないこと。公開の前に予約を外すこと。
  - 探索した境界: `EnsureCapacityUnsafe`、`CheckDemandFits`、`MakeRoom`、`MeasureManagedUsage`、`ContentEvictionPolicy`、`ContentInstaller` の `CopyExact`。
- **I4 同じ identity を二重に公開しない・置き換えない。** 同じ contentSet・revision の install が 2 つ同時に走っても、final は 1 回だけ rename で現れ、どちらの install も他方の final・staging を消さず、上書きしない（同じ名前で digest の違う物は今どおり置き換えない）。
  - 崩しうる経路: lock の外の install が、admission の時には無かった final を公開の時に見つける順序。待っている側が、先の install の失敗を「在る」と読む順序。壊れた entry に 2 つの install が並んで修理を試みる順序（一方の隔離が他方の読みの lease で `DeferredBusy` になる、一方の読みの lease が他方の削除の lease で拒まれる）。
- **I5 取得が検証した entry を、呼び手が lease を返すまで消さない。** 単位の組の取得と、host が使う保持つきの取得（A1-5）について、取得が検証した entry（到着点の判定、再利用の判定、公開のどれで検証したかに依らない）は、取得が呼び手へ渡す読みの lease を呼び手が返すまで、どの process の確保・隔離・`Clear` でも消えない。取得が成功しなかった時（失敗、取消、例外）は、取得が取った lease を全て返す。
  - 崩しうる経路: 単位の組の取得で、先に取った単位と組の最後の lease の間（§1 の現況）。1 つ目の単位が到着点で既に在ると判定された経路（installer を通らない）。head を追う取得で、取得の成功と host の選択の根の宣言の間（宣言は main thread の完了の処理で行う）。公開の後の観測（`Finish` の `Inspect`）の取消で結果が `Canceled` になり、lease が捨てられる経路。
  - 未確認: 登録の後に製品の外で file が消える場合（今も保証しない）。
- **I6 落ちた・取り消された install の後に、cache が収束する。** install の持ち主が、admission の後のどの切れ目で落ちても（process の終了、取消、例外、予約の記録の書き込みの失敗）、次の片付けの後に、その staging と予約の記録はごみとして消え、使用量にも予約にも数えられない。生きている install の staging は消えない（I2）。

**成立条件**（起きなければならないこと）

- **S1 取得元の読みと全 hash の間、lock を握らない。** install の持ち主が取得元を読んでいる間（`transport.json` の読みを含む）、staging を全 hash している間、到着点・再利用・登録の前の検証が全 hash している間、隔離の判定をやり直している間、同じ cache root の transaction を、同じ process の別の store からも別の process からも取れる。
- **S2 観測と別の取得が待たされても失敗しない。** S1 の間に呼んだ `Inspect`・`ReadBudget`・別の revision の install・`Evict` は、`Busy` で失敗せずに終わる。lock は短い区間だけ握られ、取る側は上限（既定 10 秒）まで待つ。上限を超えた時だけ今どおり `Busy`。上限と短い区間の長さ（cache の file の数に比例する片付けと走査）は性能の保証ではなく、残る危険である（§5）。
- **S3 同じ cache root への同時の取得が両方終わる。** 別の revision の 2 つの install は、予算に入る限り両方 `Installed` になる。同じ revision の 2 つの install は、一方が `Installed`、他方が先の公開を待ち、公開された entry を自分で全 hash して `AlreadyInstalled` になる（先が失敗・取消・死亡した時は、他方が自分で取る）。取得元から読むのは 1 回である。
- **S4 取得の途中の観測が予約を示す。** S1 の間の `Inspect` は、生きている予約（contentSet・revision・bytes）を返し、生きている予約の staging をごみに数えない。予算が足りない時の容量の持ち主（`CapacityHolders`）に、生きている予約が入る。
- **S5 path の別名でも使用中の保護が効く（今の code の確かめ）。** 同じ cache root を別の名前（8.3 の短い名前、または `subst` の drive）で開いた store の間で、revision の lease と予約の生存が互いに効く。新しい機構は全て cache root の中の file と、名前（guid）だけの対応で作るので、別名に依らない。revision の lease は今の code が identity の key（revision 名と target）でも衝突させるので、別名でも効くと読める（code を読んだだけ）。この slice は lease の key を変えず、test で確かめる（§2.5 の A1-7）。
- **S6 `Clear`・`Verify` の間も他の操作が進む。** `Clear`・`Verify` は entry ごとに短い区間を取り、全 hash は lock の外（読みの lease の中）で行う。その間の `Inspect` と別の取得は `Busy` で失敗しない。

### 2.3 受け入れ条件

offline の test は一時 directory の EditMode の test（NTFS）で、時間を使わない（`Task.Delay`・`Thread.Sleep` を使わない）。取得元の読みの途中で止めるのは、決めた file の読みの最初の `ReadAsync` で signal を待つ取得元（`IContentArtifactSource` の test の実装。読みの回数を file ごとに数える）。lock の待ちと同じ identity の待ちは process の internal の静的な口（§2.5 の A1-3）で差し替え、test の TearDown で戻す。観測する側（止めた install の間に `Inspect` などを呼ぶ側）は待ちの上限を 0 にして、「lock の外で成功する」と「即座に `Busy`」を時間に依らずに分ける。待つ側を確かめる時は、待ちの口に入ったことを口の signal で観測してから、その task が終わっていないことを見る。「別の process」は、同じ cache root の別の `ContentCacheStore` と、test が OS の handle を直接持つ予約の生存の file・revision の lease で模す（S4-3c-2・S4-3c-3 と同じ）。T3 だけが実の 2 つの process を使う（§5）。

| AC | 検証する条件 | 中身 |
|---|---|---|
| AC1 | S1・S2 | install（A）を、(a) `transport.json` の読み、(b) content の file の読み、(c) staging の全 hash の途中（A1-10 の口）のそれぞれで止めた間に、上限 0 の別の store で `Inspect`・`ReadBudget`・`Evict(大きい予算)` を呼ぶと成功し、別の revision の install（B、止めない取得元）は `Installed`。A を進めると A も `Installed`。 |
| AC2 | S2（失敗経路） | lock の待ちの口（A1-3）を、test が進める偽の時計と signal にして: (a) test が transaction の file を排他で開いたまま、上限 0 の store の `Inspect` は即座に `Busy`。(b) 上限が非 0 の store の `Inspect` は、待ちの口に入ったことを観測した時点で終わっておらず、test が file を閉じると成功する。(c) 閉じずに偽の時計を上限まで進めると `Busy`。(d) 待ちの間に呼び手の取消を出すと `OperationCanceledException`（`Busy` にしない）。(e) lock の file の open が共有違反以外の I/O の失敗（test が `control` を読めなくする）なら、待たずに今どおり `LockUnavailable`。(f) 同じ identity の待ち（A1-4）の間に取消を出すと、待った側は `Canceled` で終わり、予約・staging を作っていない。(g) 製品の既定の上限が 10 秒であることを口の値で見る。 |
| AC3 | I3・S3・S4 | 予約の bytes は A1-2 の式（公開した後の entry の大きさ）で、test は自分が作った fixture の file の大きさと、test の中で直列化した受領の印・置き場の印の長さから計算する（製品の値を読まない。既存の test と同じ作り方）。今の契約の境界: 予算 = 使用量 + 入れる entry の公開後の大きさ ちょうどで `Installed`（余りを要求しない）。installed の entry に根を付けて守った cache で、予算 = installed の物理の bytes + A の予約 + B の予約 − 1 とする。A を content の file を 1 つ書き終えた後で止め、B の install を呼ぶと、B は何も追い出さずに `BudgetUnsatisfied` で失敗し、`CapacityHolders` に A の予約（`Reserved`、A の contentSet・revision・予約の bytes、`Speculative` が偽）が入る。予算を 1 増やすと B は `Installed` で、A を進めると A も `Installed`。A・B の staging の書き込みの途中の各切れ目で、cache の物理の bytes は予算を超えない。単位の組の変種: A を止めた間の要求の単位の組の取得（`CheckDemandFits`）も、A の予約を数えて同じ境界で分かれる。予算を下げる変種: A を止めた間に `SetBudget` で予算を A の予約 − 1 まで下げても A は進めると `Installed` になり、その間の B の admission は A の予約を数えて `BudgetUnsatisfied`。先読みの変種: A が先読みの取得なら、B の `CapacityHolders` の A の行は `Speculative` が真。。合流の credit の変種（A1-2）: A が単位 X を転送の途中で止めた間に、B が組 {X, Y} を要求する。予算 = installed + A の X の予約 + Y + 写し の時、B は組の確認を通って X で A に合流し、Y を取り、A を進めると B の組は `Acquired`。予算を 1 減らすと B は何も追い出さずに `BudgetUnsatisfied` で、`CapacityHolders` に A の予約が入る。A の X の digest を B の索引と違う物にすると credit は無い |
| AC4 | I4・I1・S3 | 同じ revision の 2 つの install（A を content の読みの途中で止め、B を後から呼ぶ）: B が同じ identity の待ちの口に入ったことを観測した時点で B は終わっていない。A を進めると A が `Installed`、B が `AlreadyInstalled` で、B の全 hash（A1-10 の口）が final に対して 1 回、取得元の content の読みは A の 1 回だけ。final は 1 つで、staging と予約の記録は 0。A の取得元が途中で失敗するよう変えると、A は失敗し、B は自分で取って `Installed`。A の生存の file の handle を test が閉じて A を「死んだ」状態にした時も、B は自分で取る。 |
| AC5 | I2・I3・I6（失敗経路） | 片付けの段 (1) と `Clear` を、§2.1 の生存 × 記録の表の 9 つの組（生存は test が生存の file を持つ・持たない・判定できない（test が生存の file の ACL を Deny にする）、記録は正常・欠落・壊れた）で: 生きている・判定できない組は 3 つの物が残り、結果に `DeferredBusy`・`Undetermined` で載る。生きていて記録が欠落・壊れた組と判定できない組の間は、新しい予約が `UsageUnknown` で失敗し、予約の要らない再利用と片付けの他の段は続く。死んでいる組は 3 つとも消え、使用量・予約に数えない。生存の file の無い staging、記録だけ・directory だけの guid、印の読めない staging は消える（今の「印に依らず全て消す」を残す）。予約の記録の file 名と staging の guid だけで対応を取り、別名（8.3 の短い名前）で開いた store の片付けも生きている staging を消さない。 |
| AC6 | I6・I5（失敗経路） | install の切れ目ごとに失敗を注入する: 予約の記録の書き込みの失敗（admission の失敗になる）、admission の後、取得元の読みの途中、全 hash の途中、全 hash の後・公開の前（A1-10 の口）、公開の段の読みの lease の取得の失敗（test が同じ revision 名の別の contentSet の entry に削除の lease を持つ）、rename の失敗、取消。どの切れ目でも、install の失敗の後の片付けで staging と予約の 3 つの物が 0 になり、使用量が install の前と同じになり、失敗の後に test が生存の file を排他で開けるか file が無い（handle が閉じている）。注入の口が呼ばれたことを各 case で assert する。公開の段の lease の失敗では、待ちの口（A1-1 (c)）に入り、test が削除の lease を返すと同じ staging で公開して `Installed`（取得元の読みは 1 回）、返さずに偽の時計を上限まで進めると staging を捨てて `Busy` で、lease 無しで公開しない（final が現れない）。rename の後の失敗（予約の記録の削除の失敗、利用の記録の書き込みの失敗）では、結果は `Installed` のまま、読みの lease を持って返り（leased の口）、残った記録は次の片付けで消える。 |
| AC7 | I1（失敗経路） | A の staging の全 hash の後・公開の前（A1-10 の口）で止めた間に、別の store の `Clear` と片付けを呼んでも、A の staging は消えず、A は `Installed` になり、登録の前の検証を通る。A を content の読みの途中で止めた時点で test が既に書かれた staging の file の 1 byte を書き換えてから進めると、A は `IntegrityMismatch` で失敗し、final は現れない。 |
| AC8 | S1・I1・I5 | lock の外の全 hash: (a) 既に在る revision への install（`AlreadyInstalled`）、(b) `ContentAcquisition.AcquireAsync` の到着点の判定（既に在る revision）、(c) `ValidateInstalled` のそれぞれを全 hash の途中で止め、上限 0 の別の store の `Inspect` が成功する。その間に別の store の `Evict(0)` と `Clear` を呼んでも、その entry は消えず `DeferredBusy`（読みの lease）。 |
| AC9 | I5（失敗経路を含む） | 単位の組の取得（`AcquireLeasedAsync`、2 単位）で、(a) 1 つ目を新しく取った後、(b) 1 つ目が既に在る（到着点で判定）時、それぞれ 2 つ目の取得元の manifest の事前の読み（`PreReadManifestAsync`）で止め、別の store の `Evict(0)` を呼ぶと、1 つ目は消えず `DeferredBusy`。結果の lease を返した後の `Evict(0)` では消える。2 つ目の取得が失敗・取消で終わった時、取得が返った後の別の store の `Evict(0)` は 1 つ目を消せる（lease が返っている）。1 つ目の公開の後に利用の記録の書き込みが失敗しても、1 つ目は lease を持って組に残る。今の code では (a)(b) の順序で 1 つ目が消えて `Incomplete` になる（反例の確認として B の前に 1 回流し、赤を記録する）。 |
| AC10 | I5・I2 | head を追う取得（1 つの entry と、単位の revision の 2 つの形）で、host（`ContentAcquireLauncher`）が保持つきの取得（A1-5）を使う: 取得が成功してから host が完了の処理で選択の根を宣言するまでの間（port の test で、完了の処理の前に止める）、別の store の `Evict(0)` は取得した entry を消さず `DeferredBusy`。host は `DeclareSelection` の呼び出しが返った後に、返った状態（`Written`・`RecordUnreadable`・失敗）に依らず保持を返す（port の test が 3 つの状態を返して、どれでも保持が返ることを見る）。根が書けなかった時の保証は今より強めない（保持を返した後の `Evict(0)` は entry を消せる）。取得が失敗した時、host は前の選択の根を外さず（前の base の entry は根で守られたまま）、保持は空である。 |
| AC11 | S4 | AC1 (b) の A の読みの途中の `Inspect` が、`Reservations` に A の contentSet・revision・予約の bytes を 1 件返し、A の staging を `GarbageBytes` に数えず、`UsedBytes` に予約の bytes を含め、`Entries` に A を出さない。A の後は `Reservations` が空。 |
| AC12 | S5・I2 | 同じ cache root を、長い名前と 8.3 の短い名前（`GetShortPathName` が長い名前と違う値を返す時だけ。返さない時は `subst` の drive）で開いた 2 つの store で: 一方が revision の読みの lease を持つ entry を、他方の `Evict(0)` が消さない。一方の生きている予約の staging を、他方の片付けが消さない。どちらの別名も作れない環境では証拠不足として扱い、合格にしない。今の code で前半が緑であることを B の前に 1 回確かめて記録する（赤なら新しい事実として Phase A へ戻す）。 |
| AC13 | S6・I2・I4 | `Verify` を 2 つ目の entry の全 hash の途中（A1-10 の口）で止め、上限 0 の別の store の `Inspect` と別の revision の install が成功する。`Clear` も entry の間（`MaintenanceEntryProcessed`。lock の外で呼ぶ）で止めて同じ。`Verify` の隔離と `Clear` の削除は、読みの lease を持つ entry を消さない（今の AC の期待のまま）。壊れた entry に 2 つの install（A・B）が並ぶ修理（A1-9）を、順序を固定して答え分ける: (i) A が修理の予約を作り、削除の lease の中の判定のやり直しの全 hash で止まった間に B が到着点を観測する: B の読みの lease は拒まれ、B が修理の予約を見て同じ identity の待ちの口に入ったことを観測してから A を進めると、A が `Installed`（`Repaired`）、B が `AlreadyInstalled`。(ii) B が到着点の判定の全 hash（読みの lease）で止まった間に A が修理の予約を作る: A の削除の lease は拒まれ、A が lease の待ちの口に入ったことを観測してから B を進めると、B は確定した破損を見て修理の予約に合流し、A が隔離して `Installed`、B が `AlreadyInstalled`。(iii) 登録の代わりに test が読みの lease を持ち続ける: A は lease の待ちの上限（偽の時計）で修理の予約を返して `Busy`、entry は消えず、無限に再試行しない（取得元の読みは 0 回）。。容量の変種（今の修理の契約）: 壊れた X だけが在り、根で守った他の entry の外に回収できる物が無く、予算が「X を消した後なら新しい X が入る」値の時、修理は他の entry を消さずに `Installed`（`Repaired`）になる。「X を消した後も入らない」値の時は、他の entry を消さずに `BudgetUnsatisfied` で、隔離した事が診断に残る。判定のやり直しが正常・不在・identity の衝突・判定できないを返す時の 4 つの分岐（A1-9）を、削除の lease の中の判定の結果を差し替える口で 1 つずつ確かめる |
| AC14 | I1〜I6（実機） | T3（§5）: 2 つの Unity の batch の process が同じ cache root を使い、process A が取得元の読みの途中で止まっている間に、process B の `Inspect`・別の revision の install・`Evict` が成功し、B の `Inspect` が A の予約を示し、A の staging を消さない。A を進めると A が `Installed`。両方の後の片付けで staging と予約の記録が 0。死の case: A が予約と staging を作って転送の途中で止まった間に、B が `Inspect` で A の予約を見て片付けを行い A の物が残ることを記録し、driver が A を `finally` を通さずに終わらせ（`Stop-Process -Force`）、終了を確かめた後に、B（または次の process）の片付けで A の 3 つの物が消え、同じ identity の install が `Installed` になり、残る予約が 0。 |
| AC15 | I3・I2（区間の 1 つ） | admission の中の 2 つの internal の口（容量の確保の後・予約の作成の前、生存の file の作成の後・staging の directory の作成の前）のそれぞれで止めた間に、上限 0 の別の store の `Inspect` は `Busy` を返す（2 つの点が同じ transaction の区間の中にある）。止めた点を進めると install は続く。。2 つの口が渡す区間の番号が同じであること（間で lock を返して取り直すと番号が変わる）も見る。`ContentCacheLock` に async の lambda（`Func<Task>` と async の `Action`）を渡すと、区間を始めずに `InvalidOperationException` になる |

時点の読み:

- AC1・AC3・AC4 の「止めた」は、取得元の test の実装が、決めた file の読みの最初の `ReadAsync` で signal を待っている状態（AC3 は content の file を 1 つ書き終えた後の次の file）。合格例: 上限 0 の観測が成功を返す、B が `Installed` を返す。不合格例: 上限 0 の観測が `Busy` を返す（A が lock を握っている）。
- AC4 の「B は A の公開を待つ」: 合格例は、B が同じ identity の待ちの口に入ったことを口の signal で観測した後、A を進める前に B の task が完了していないこと。不合格例: B が待ちの口に入らずに自分で取り始める（取得元の読みが 2 回）、B が `Busy` で失敗する、B が全 hash を省く（全 hash の口の回数が 0）。
- AC5 の「生きている」: test が生存の file を開いたままなら生きている。合格例: 片付けの結果に `DeferredBusy` が載り、staging が残る。不合格例: staging が消える、または生存の file を閉じた後も残り続ける。

### 2.4 ここでは答えない問いと所有する後続スライス

| 問い | 所有 |
|---|---|
| 1 つの供給の中で互いに独立な単位を同時に取ること、走っている先読みを要求で止めること（同じ identity の待ち（A1-4）は上限を置かないので、別の process の先読みが遅い取得元で止まっていると、要求は待ち続ける。止める形の入力。また、別の revision の先読みの予約が生きている間は、要求の取得が足りない分を先読みの予約だけで `BudgetUnsatisfied` になる。今は同じ場面が `Busy` で、先読みが終われば要求は投機の entry を追い出して入れた。失敗の率は変わらないが、失敗が一時的な物から恒久に見える物に変わる。`CapacityHolders` の `Speculative` で分けられるので、待つ・再試行する・先読みを止める policy の入力） | S4-4b-10（上位の program の行。この slice の後に始める） |
| 合間の回収（`Evict`）を background へ移すこと | S5（上位の program の S5 の行。lock が短く待ちが有界になれば、同期の `Evict` が他の Editor を止めることも飛ばされることも無くなる。移すかは Editor の応答性の観測から決める） |
| 根の記録を持ち主ごとの file にして lock を取らずに書くこと | 行を置かない。根の書き込みは短い区間の 1 つで、lock を待てるようになれば別の checkout の取得中でも書けるので、要らない（上位の program の「S4-3c-3 から移送した入力」の lock を狭める行の (2) を閉じる） |
| revision の lease の identity の key が contentSet と cache root を含まないので、別の root・別の contentSet の同じ名前の revision どうしも互いの削除を拒む（安全側の過剰な保護） | 上位の program の U11（新しい項。保護を弱める方向の変更なので、困る観測が出てから） |
| 古い版の OSM の process と同じ cache root を分け合う時（古い片付けが新しい install の staging を消しうる。消されても I1 は install の全 hash で守られ、install が失敗する） | 上位の program の U11 の (be) のまま |
| 実 project の規模・cold・HDD の上の lock の区間の長さ、HTTP の取得元での待ち | 上位の program の U11（S4-3c-4 と同じ） |
| 片付けの列挙と、製品でない process の作成・削除の間の競り | 上位の program の U11 のまま（製品の process の間は、予約と staging の作成を lock の中で行うので閉じる） |

### 2.5 担当が決めた設計（A1、A3 で A2 の指摘を反映）

理想の形: transaction は「cache の中の名前空間と容量の帳簿を一貫して変える」短い区間だけを守る。取得元の I/O と content の全 hash は、その対象を所有する lease（staging には予約の生存の file、installed の entry には revision の読みの lease）の中で lock の外に置く。lease を持つ物は誰も消さず、持ち主が落ちれば lease は OS が外し、片付けがごみとして回収する。今の code は、検証（登録の前）にはこの形を既に使っており、install と再利用・到着点の判定・隔離の判定・`Clear`・`Verify` だけが lock の全体に頼っている。この slice はその差を埋める。妥協は無い。

- **A1-1 install を段に分ける。** (0) lock の前: 取得元から `transport.json` を読み、manifest を検証し、予約の bytes を `checked` で計算する。(a) admission（1 つの短い区間）: 先に、同じ identity（contentSet・revision）の生きている予約（修理の所有を含む）を見る。digest と target が同じなら lock を返して A1-4 の待ち。違えば合流せず、次へ進む（final の確認で今どおり identity の衝突になる）。次に final が在れば lock を返して (b')。片付け、容量の確保（A1-2 の会計）、予約の作成（生存の file → 記録 → staging の directory の順）を、lock を返さずに続けて行う。容量の確保と予約の作成の間で lock を返さない（AC15）。(b) 転送（lock の外、生存の file を持ったまま）: 取得元の content の読みと staging の書き込み、全ての出力の stream を閉じた後に staging の全 hash。(c) 公開（短い区間）: final が無いことの確認（在れば自分の staging を消して (b')）、final の path の読みの lease を取る（A1-5）、rename、利用の記録、予約の記録を消して生存の file を閉じる、lock を返す。読みの lease が取れない時（`ContentRevisionGate.AcquireRead` が `DeletionInProgress`・`RevisionBusy`。identity の key が contentSet と cache root を含まないので、別の root・別の contentSet の同じ名前の削除と当たりうる）は、lock を返し、staging と予約を持ったまま、lock の外で A1-3 の上限まで取消を見て待ち、(c) をやり直す。上限を超えたら staging と予約を片付けて `Busy` で失敗する。読みの lease 無しで公開しない。rename の後の失敗（予約の記録の削除、利用の記録の書き込み）は、今の契約（公開した install を失敗にしない）のまま結果を `Installed` にし、読みの lease を持って返す（残った記録は生存の file が閉じた後の片付けが消す）。(b') 再利用: final の entry を lock の外で読みの lease の中で全 hash する（判定の 1 か所 `ClassifyInstalledUnsafe` を lock の外で呼べる形にする）。利用の記録は短い区間で書く。到着点の判定（`JudgeInstalled`）と `ValidateInstalled` も (b') と同じ形にする。**lock の区間の中に `await` を置かない**。型だけでは閉じない（`Func<T>` は `T` が `Task` でも受ける。`Action` は async の lambda も受ける）ので、`ContentCacheLock` が区間の delegate を実行の前に検査する: 戻り値の型が `Task` 系、または delegate の method に `AsyncStateMachineAttribute` が在れば、区間を始めずに `InvalidOperationException` を投げる。全ての区間は AC の run で通るので、誤った区間は最初の run で落ちる。あわせて Phase C の構造レビューの確認項目にする（main thread の呼び手が同期で待つので、区間の中の非同期の待ちは他の呼び手を上限まで止める）。**lease の待ちを transaction の中で行わない**（lease を持つ側が transaction を取り直すので、循環する）。
- **A1-2 予約と生存。** 予約は §2.1 の 3 つの物で表す。生存の file は `FileMode.CreateNew`・`FileShare.None`・`FileOptions.DeleteOnClose` で開いたまま持つ空の file（§1.4 で別の process と強制終了を確かめた）。予約の記録は書いて閉じ、以後は書かない（修理の所有を転送の予約に置き換える 1 回を除く。置き換えは lock の中で一時 file と rename で行い、生存の file は閉じない）。admission の lock の中で、生存の file → 記録 → staging の directory の順に作る。記録の書き込みに失敗したら admission の失敗（`IoFailure`）で、生存の file を閉じて返す（残りは死んだ予約としてごみになる）。生存の判定と予約の扱いは §2.1 の表のとおりで、対応は guid の名前だけで取り、絶対 path を比べない。**予約の bytes** = 公開した後の entry の大きさ = content の file の size の和 + `transport.json` の bytes + 受領の印 `receipt.json` と置き場の印 `staging-owner.json` の実の bytes（今の `ContentInstaller` の式のまま。余りを足さない）。**予約の記録と生存の file は使用量に数えない**（`control/` を計測しないのと同じ扱い。記録は数百 bytes、生存の file は 0 bytes で、予算の保証の対象から外すことを 13 章に書く。計測は生死に依らず `staging/` の直下の `<guid>.lock` と `<guid>.reservation.json` を歩かない）。加算は全て `checked` で、桁あふれは今どおり `BudgetUnsatisfied`。**会計:** 使用量 = 物理の bytes（生きている予約と、使用量が不明の予約の staging の directory を歩かない）+ 生きている予約の bytes の和。

| 時点 | 予約の bytes を数える | 物理の bytes を数える |
|---|---|---|
| admission（作成の直前） | 既に在る生きている予約 + 新しい予約 | installed・tombstone・写し・死んだ予約の staging の directory |
| 転送中 | その予約（staging の directory の分） | 歩かない（記録と生存の file はどの時点でも数えない） |
| rename の直後（同じ区間で記録を消し、生存の file を閉じる） | 数えない（予約は無い） | final（installed） |
| rename の後に記録の削除が失敗した | 数えない（生存の file が閉じたので死んだ予約） | final（残った記録は数えず、次の片付けが消す） |
| 失敗・取消の後片付け（生存の file を持ったまま staging と記録を消し、最後に閉じる） | 閉じるまで数える | 閉じた後に残った物があれば、死んだ予約として数える |

`Inspect` の `UsedBytes` はこの使用量で、`ReservedBytes` と `Reservations`（contentSet・revision・bytes・生存・`Speculative`）を足し、生きている予約の物を `GarbageBytes` に数えず、`Entries` に出さない。入るかの確認（S4-3c-3）、単位の組の確認（`CheckDemandFits`）、写しの書き込みの確保も同じ使用量を使う。**組の確認の合流の credit:** 組の確認は、まだ installed でない単位のうち、同じ contentSet・revision（単位の identity）・digest・target の生きている転送の予約（容量を確保済み）が在る単位の bytes を、組の要求に足さない（その bytes は使用量の予約に既に入っていて、単位の取得は A1-4 で合流する）。死んだ・判定できない予約、digest の違う予約、修理の所有（容量を持たない）には credit を与えない。合流した単位の先の取得が失敗・死んだ時は、その単位の実の install の admission が予算を確かめ直す（組の確認は下限の事前の確かめで、保証は admission が持つ）。`ContentCapacityHolderKind` に `Reserved` を末尾に足し、`ContentCapacityHolder` に公開の `Speculative`（予約の intent が先読みなら真。他の種類では偽）を足す。予約の記録の intent の用途はこの 1 つで、host が「先読みの予約のために入らない」と「本当の不足」を分ける入力にする（分けて待つか再試行するかの policy は S4-4b-10）。片付けの「書き手は全て lock の中」の前提（`Measure` の注記）は「lock の外の書き手は生きている予約の staging だけで、計測はそこを歩かない」に直す。
- **A1-3 lock を待つ。** transaction を取る口は、共有違反の間、上限（既定 10 秒）まで、呼び手の取消を見ながら取り直す。上限を超えたら今どおり `Busy`。上限は測定から決めた閾値ではない。短い区間は取得元と全 hash を含まないので、その長さは cache の file の数にだけ依り、普段は上限に届かない。上限が働くのは、止まった process や古い版の OSM の長い区間が lock を握り続ける時で、その時に呼び手（Editor の main thread を含む）を止め続けないための安全の値である。待ち方（上限、取り直しの間隔、時計）は process の internal の静的な口に置き（`MeasureObserved` と同じ形）、test は signal か 0 に差し替えて TearDown で戻す。製品の中で作られる store（`PlayEntryCandidates.Select` の中など）にも同じ口が効く。lock の取得・待ち・`Busy` への写しは新しい file `ContentCacheLock.cs` に置き、`ContentCacheStore.cs` から外す。
- **A1-4 同じ identity の待ち（合流）。** admission が同じ identity の生きている予約を見つけたら、lock を返し、その予約の生存の file が外れるのを呼び手の取消で待つ（上限は置かない。先の取得の取得元の読みは長くなりうるので、上限で切ると S3 が崩れる。止める形は S4-4b-10）。待ちは A1-3 と同じ口を使う。外れたら admission からやり直す（final が在れば (b') で自分で全 hash して `AlreadyInstalled`、無ければ自分で取る）。digest の違う同じ名前は合流せず、今どおり final の確認で identity の衝突になる。待つ側は、読みの lease（到着点の判定で持っていた物を含む）を全て返してから待つ（修理の削除の lease と循環しない）。待った後も digest の比較からやり直す。
- **A1-5 検証した entry の読みの lease を呼び手へ渡す。** install の公開の段（rename の前に final の path で取る）、(b') の再利用の判定、到着点の判定（`ObserveArrival` と `ReapplyArrival` の枝）は、検証した entry の読みの lease を取ったまま返す。lease は公開の型の欄に載せず、internal の包み（`ContentUnitLeasedAcquisition` と同じ形）で運ぶ: internal の `ContentInstaller.InstallLeasedAsync`、`ContentAcquisition.AcquireLeasedAsync`（1 つの entry）、`ContentUnitAcquisition.AcquireLeasedAsync`（単位ごとに受け取り、組の最後に取り直さない）。host が使う公開の口として、`ContentAcquisition.AcquireHeldAsync` と `ContentUnitAcquisition.AcquireHeldAsync` を足し、どちらも公開の型 `ContentHeld<T>`（`IDisposable`、`Result`）を返す。成功でない結果は lease を持たない。公開の後の観測（`Finish` の `Inspect`）は取消を見ない（成功した公開を `Canceled` にしない）。返却の責任は §3 の表に書く。
- **A1-6 host の保持。** SampleGame の host（`ContentAcquireLauncher` と `ContentUnitAcquireStep`）は、worker の取得を `AcquireHeldAsync` に替え、保持を `ContentAcquireWork` に載せて main thread の完了の処理へ運び、選択の根の宣言（今と同じ位置、main thread）の `DeclareSelection` の呼び出しが返った後に、返った状態（`Written`・`RecordUnreadable`・例外を含む失敗）に依らず保持を返す。根が書けなかった時の保証は今より強めない（今どおり警告で示し、保持を返した後の entry は根で守られない）。取得が成功しなかった時は保持が空で、選択の根は今どおり書き換えない（前の base の根は残る）。完了の処理を通らずに終わる経路（取消、例外、Editor の停止）でも保持を返す。持ち主の名前と根の宣言の位置は変えない。
- **A1-7 lease の key は変えない。** 今の `RevisionProcessLease` は path の key と identity（revision 名・target）の key の 2 つを取るので、revision の lease は path の別名でも衝突する（A2 の 2 件が code から指摘した。§1 の現況の「別名では保護が効かない」は、cache root の path の段落の今の 13 章の書き方を写した物で、code の上では成り立たないと読める）。新しい機構（transaction の待ち、予約、生存）は全て cache root の中の file と guid の名前で作るので、別名に依らない。AC12 で確かめ、13 章の「cache root の path」の段落を観測に合わせて書き直す。B の前の確かめで赤なら新しい事実として Phase A へ戻す。
- **A1-8 片付けの段 (1) を生存で分ける。** `staging/` の下は、guid ごとに §2.1 の表で扱う（表が正）。生存が「生きている」「判定できない」の guid の物は、記録の有無・状態に依らず残して `DeferredBusy`・`Undetermined` に載せる。生存が「死んでいる」と確定した guid の物（staging・記録・生存の file の残り）と、生存の file の無い guid の物は今どおり消す。印（`staging-owner.json`）の有無で分けない規則は残す。`Clear` も同じ規則。install の失敗の後片付けは、生存の file を持ったまま staging と記録を消し、最後に生存の file を閉じる。
- **A1-9 隔離の判定と `Clear`・`Verify` を entry ごとの区間にする。** **修理の所有と容量を分ける:** 到着点・再利用の判定が確定した破損を見た install は、読みの lease を返してから、短い区間で同じ identity の修理の所有（§2.1。予約の bytes は 0 で、容量の確保をしない）を作る。同じ identity の生きている予約・所有が既に在れば、作らずに A1-4 の待ちへ合流する。所有を持った install だけが削除の lease を取り、判定のやり直し（全 hash）を削除の lease の中・lock の外で行う。やり直しの判定で分ける: **確定した破損**なら、1 つの短い区間で tombstone への rename・利用の行の削除・tombstone の物理の削除を行い（今の `QuarantineUnsafe` と同じ区間の中身。区間の長さは 1 つの entry の削除の長さで、§5 の残る危険）、続けて同じ所有のまま (a) の容量の確保を実の使用量（物理の削除に失敗して残った bytes は差し引かない）で行い、入れば同じ生存の file のまま記録を転送の予約に置き換えて (b) 転送へ進む。入らなければ所有を返して今どおり `BudgetUnsatisfied`（隔離した事を診断に残す。今の契約）。**正常**なら隔離せず、所有を返して (b') の再利用（`AlreadyInstalled`）。**不在**（別の操作が消した）なら、同じ所有のまま (a) の容量の確保へ進む。**identity の衝突**なら隔離せず、所有を返して今どおり identity の衝突で失敗する。**判定できない**なら隔離せず、所有を返して今どおり失敗する。今の install の修理と同じく、容量の確保は隔離の後で、壊れた entry の bytes と取り直しの bytes を同時に数えない。**lease の競合の待ち:** 削除の lease が別の読みの lease（到着点を判定中の別の install、登録、読み）で拒まれた時と、読みの lease が別の削除の lease で拒まれた時は、transaction を持たずに、取消を見ながら A1-3 の上限まで待って取り直す。待った後に読みの lease が取れた側は到着点から観測し直し（修理の予約が在れば合流）、削除の lease が取れた側は判定をやり直す。上限を超えた修理は、修理の予約を返して今どおり `Busy` で失敗し、entry を消さない（登録などの長く続く無関係の lease の時。再試行は 1 回の install の中で繰り返さない）。`Verify` は entry ごとに読みの lease の中で lock の外で全 hash し、確定した破損の時だけ上の隔離の手順（修理の予約を作らず、削除の lease と区間）を行う。`Clear` は entry ごとに短い区間で消す。取消の見方（entry の間）と結果の型は変えない。
- **A1-10 test の観測の口。** `ContentDeliveryFiles.VerifyTreeObserved` を `Action<string>?`（hash する content の root）に変える。install の「全 hash の後・公開の前」の internal の口と、admission の中の 2 つの口（容量の確保の後・予約の作成の前、生存の file の作成の後・staging の directory の作成の前。AC15）と、隔離の区間の中の口（AC13 (i)）と、修理の削除の lease の中の判定の結果を test が差し替える口（AC13 の 4 つの分岐）を足す。`MaintenanceEntryProcessed` は lock の外で呼ぶ。lock の待ち・同じ identity の待ち・lease の競合の待ち・公開の lease の待ちの口は、A1-3 の口が signal を出し、偽の時計で上限を進められる。`ContentCacheLock` は、この process で transaction を取るたびに増える internal の区間の番号を持ち、admission の 2 つの口は取得の時の番号を渡す（AC15）。
- **A1-11 変えない物。** 全 hash の回数と位置（staging 1、再利用・到着点・登録の前。合流した側も自分で全 hash する）、片付けの段 (2)〜(5)、回収の順と根、`installed/` の形と immutable、公開の rename の 1 点、tombstone への rename、lease の key、結果の失敗の code の意味（`Busy` は「上限まで待っても取れない」に意味が狭まる）、公開の結果の型の欄。
- **A1-12 13 章の書き換え（Phase B が実装と一緒に）:** 「DIST transport と disk cache の境界」の transaction の段落（直列化する物と待ち、使用量に予約を足すこと、予約の記録と生存の file は予算の保証の対象外であること、予算を下げても既に在る予約は取り消さないこと）、「壊れと片付け」の段 (1)・使用量の「書き手は全て lock の中」・隔離・`Clear`・`Verify`・cache root の path、「保持の根と利用の順」の入るかの確認の使用量、「まだ保証しないこと」の lock の行。

### 2.6 スライス分割の判断

検討の契機: 独立した変更理由が混在する（install の段の分割と予約、lock の待ち、lease の受け渡し、host の保持、`Clear`・`Verify`）。

- **分けない物と理由:** A1-1・A1-2・A1-4・A1-8 は 1 つの不変条件の組（I2・I3・I4・I6）を同時に満たす設計で、片方だけでは安全でない（予約の帳簿の無い lock の外の install は I3 を破り、生存で分けない片付けは I2 を破る）。A1-5・A1-6 は lock を狭めた結果として広がる窓（別の process の確保が install の間にも走れるようになる）を塞ぐ物で、A1-1 だけを先に入れると I5 の窓が今より広い状態で `develop` に入る。A1-3 は S2 の成立に要り、lock が長いままでは待ちが Editor を止めるだけなので A1-1 と同じ時に入れる。A1-9 は、待ちに上限を入れた後に `Verify` が lock を操作の全体で握ると他の呼び手が上限で `Busy` になるので、同じ時に要る。
- **分ける物:** 合間の回収の background 化（host の時点の変更で、変わる理由が Editor の adapter の側）は S5 へ送る（§2.4）。並列の取得と先読みの停止は S4-4b-10 のまま。
- **上位の計画の割り当ての変更:** 上位の program の「S4-3c-3 から移送した入力」の lock を狭める行の (2) を「要らない」として閉じ、(3) を S5 へ移す。「S4-3c-2 から移送した入力」の lock を狭める行の (1) は、A1-7 の確かめで閉じる（赤なら戻す）。提供する機能・保証・優先順位を変えない移し替えなので担当が決め、Phase D の harvest で program の行を同じ変更で直す。

### 2.7 異常の検出と正常の識別（答え分け）

| 誤った実装 | 赤にする AC |
|---|---|
| 取得元の読みを lock の外に出したが、admission で予約を作らない（生きている install の bytes を数えない） | AC3 |
| 予約を数えるが、生きている予約の staging の実の bytes も数える（二重計上） | AC3（予算を 1 増やした側が `BudgetUnsatisfied`。止める点は content の file を 1 つ書いた後） |
| `CheckDemandFits` が予約を数えない | AC3（単位の組の変種） |
| `transport.json` を今どおり lock の中で取得元から読む | AC1 (a) |
| 片付けの段 (1) が今どおり staging を全て消す | AC5・AC7・AC1（A が失敗する） |
| 片付けが予約の記録の有無だけを見て、生存の file を見ない | AC5（死んだ予約が残る）・AC6 |
| 生きているが記録の読めない予約の staging を消す、またはその予約を 0 bytes と数えて新しい予約を作る | AC5 |
| 予約の記録と staging の対応を絶対 path の文字列で取る | AC5（8.3 の短い名前で開いた store の片付け） |
| install の失敗・取消の経路で生存の file を閉じない | AC6 |
| 予約の記録の書き込みの失敗を無視して続ける | AC6 |
| 公開の段で final の存在を確かめずに rename する | AC4 |
| 同じ identity の予約を見つけたら `Busy` を返す | AC4 |
| 同じ identity の予約を見ずに両方が取得元から読む | AC4（取得元の読みの回数） |
| 合流した側が先の公開を見て全 hash を省く | AC4（全 hash の口の回数） |
| 先の install の失敗・死を待った側が「在る」と読む | AC4（失敗と死の case） |
| lock を待たずに即 `Busy`（今の口のまま） | AC2 |
| 待ちの上限が無い（無限に待つ）、または既定の上限が 10 秒でない | AC2 |
| 再利用・到着点・`ValidateInstalled` の全 hash を lock の中に残す | AC8 (a)(b)(c) |
| 再利用・到着点の判定を読みの lease 無しで lock の外に出す | AC8（`Evict(0)`・`Clear` が消す） |
| `AcquireLeasedAsync` が今どおり組の最後に lease を取る | AC9 (a) |
| 到着点で既に在ると判定した単位に lease を渡さない | AC9 (b) |
| 取得が成功しなかった時に、先に取った単位の lease を返さない | AC9（失敗・取消の後の `Evict(0)`） |
| 公開の後の観測が取消を見て、成功した公開を `Canceled` にし lease を捨てる | AC9 の取消の小項目（取消の後に `Evict(0)` が消せる）と AC6 の取消 |
| host が保持つきの取得を使わない、または根の宣言の前に保持を返す | AC10 |
| host が取得の失敗で前の選択の根を外す | AC10（失敗の case） |
| lease の key・予約の生存が path の別名で効かない | AC12 |
| `Verify` が今どおり操作の全体で transaction を持つ | AC13 |
| 隔離の判定のやり直しを lock の中で行う、または修理の `DeferredBusy` を失敗にする | AC13（並んだ修理） |
| `Inspect` が生きている予約の staging を `GarbageBytes` に数える、予約を `UsedBytes` に足さない、書き込み中を `Entries` に出す | AC11 |
| staging の最後の出力の stream を閉じる前に全 hash を始める | AC7 の変種（全 hash の口の時点で、test の取得元が最後の出力の stream の破棄を観測していること）。B は test の取得元が書き込み側の stream の破棄を観測できる形にする |
| 検証の後・公開の前に staging を書き換えられても公開する | AC7（読みの途中の書き換え） |
| 公開の段で読みの lease が取れない時に、lease 無しで公開する | AC6（公開の lease の失敗の case で final が現れない） |
| 公開の段で読みの lease が取れない時に、待たずに staging を捨てる、または上限を超えても待ち続ける | AC6（lease を返すと同じ staging で公開し、取得元の読みが 1 回。上限で `Busy`） |
| rename の後の記録・利用の記録の失敗で、公開した install を失敗にする、または lease を捨てる | AC6・AC9 |
| 容量の確保の後に lock を返し、予約を lock の外で作る | AC15 |
| staging の directory を生存の file より先に作る | AC15（2 つ目の口の順序。口を通る前に directory が在れば test が赤にする） |
| 予約の bytes から受領の印・置き場の印を漏らす、または二重に数える | AC3（公開後の大きさから作る 1 byte の境界） |
| 予約の bytes に公開後の大きさを超える余りを足す（今は入る install が入らない） | AC3（予算 = 使用量 + 公開後の大きさ ちょうどで `Installed`） |
| 予算を下げた後の admission が既に在る予約を数えない、または予算を下げた時に既に在る予約を取り消す | AC3（予算を下げる変種） |
| `Reserved` の行が先読みを示さない | AC3（先読みの変種） |
| 生きていて記録の欠落・壊れた予約を消す、または 0 bytes と数える | AC5 |
| lock の待ちの取消を `Busy` にする、共有違反以外の失敗も待つ、同じ identity の待ちの取消で予約を残す | AC2 (c)〜(f) |
| host が `DeclareSelection` の失敗の時に保持を返さない、または保持を宣言の前に返す | AC10（3 つの状態） |
| 修理の所有者を決めず、並んだ修理の一方が `Busy` になる | AC13 (i)(ii) |
| 修理が lease の待ちを transaction の中で行う、または長く続く lease に無限に再試行する | AC13 (iii)（上限 0 の観測と、偽の時計の上限で `Busy`） |
| 隔離の rename・利用の行の削除・物理の削除を別の区間に分ける | AC13 (i)（隔離の区間の口で止めた間の上限 0 の `Inspect` が `Busy`。B が実装する口を A1-10 に足す） |
| 修理の所有に取り直しの bytes の予約を持たせ、壊れた entry の bytes と同時に数える | AC13（容量の変種で、他の entry を消すか `BudgetUnsatisfied` になる） |
| やり直しの判定が正常・不在・衝突・判定できないの時も隔離する、または所有を返さない | AC13（4 つの分岐） |
| 合流する側が読みの lease を持ったまま待つ | AC13 (ii)（A の削除の lease が取れ、A が進む） |
| 組の確認が合流できる単位の bytes を二重に要求する、または digest の違う・死んだ予約に credit を与える | AC3（合流の credit の変種） |
| admission の 2 つの口の間で lock を返して取り直す | AC15（区間の番号） |
| `ContentCacheLock` が async の区間を検査しない | AC15（async の lambda） |

**AC の test の完全名（Phase B が確定）。** 前置き `D` = `OneStarMaker.Tests.BuildContent.Distribution.ContentCacheConcurrencyTests.`、`S` = `SampleGame.Tests.Editor.Build.`。括弧は NUnit の引数（`[Values]`・`TestCase`）で、名前の変種は全てを列挙した。AC の 1 行に挙げた全ての小項目が XML に在って `Passed` であることを要る。

- AC1: `D`AC1_ObserversAndOtherInstallsProceedWhileAnInstallReadsOrHashes(TransportRead / ContentRead / StagingHash)
- AC2: `D`AC2a_ZeroLimit_IsBusyAtOnce、`D`AC2b_WaitsUntilTheHolderCloses、`D`AC2c_LimitReached_IsBusy、`D`AC2d_CancelWhileWaitingForTheLock_IsCanceledNotBusy、`D`AC2e_LockFileUnopenable_IsLockUnavailableWithoutWaiting、`D`AC2f_CancelWhileWaitingForTheSameIdentity_LeavesNoReservation、`D`AC2g_ProductDefaultLimit_IsTenSeconds
- AC3: `D`AC3_BudgetExactlyFits_IsInstalled、`D`AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder(False / True)（True が先読み）、`D`AC3_LoweredBudget_KeepsTheReservation_AndCountsItForTheNextAdmission、`D`AC3_UnitSetCheck_CountsTheReservation、`D`AC3_JoinCredit_BudgetFits_JoinsTheTransferAndAcquires、`D`AC3_JoinCredit_OneByteShort_FailsWithoutEvicting、`D`AC3_JoinCredit_OtherDigest_GetsNoCredit、`D`AC3_JoinCredit_OtherDigestReservation_JoinsTheCreditedTransfer_OtherFirstInGuidOrder、`D`AC3_JoinCredit_OtherDigestReservation_JoinsTheCreditedTransfer_OtherLastInGuidOrder（この 2 件は外部実装レビューの P2 の修正で足した）
- AC4: `D`AC4_SameRevision_SecondJoinsTheFirst(Publishes / SourceFails / Dies)、`D`AC4_FinalAppearsBeforeThePublication_IsNotReplaced（判定 C の差し戻しで足した）、`D`AC4_OtherDigestReservation_JoinsTheMatchingTransfer_OtherFirstInGuidOrder、`D`AC4_OtherDigestReservation_JoinsTheMatchingTransfer_OtherLastInGuidOrder（この 2 件は外部実装レビューの P2 の修正で足した）
- AC5: `D`AC5_StagingIsKeptOrRemovedByLiveness(生存 Live / Dead / Undetermined × 記録 Valid / Missing / Corrupt × 片付け Sweep / Clear の 18 件)、`D`AC5_LeftoversWithoutLivenessAreRemoved、`OneStarMaker.Tests.BuildContent.Distribution.ContentStagingReservationTests.`（Liveness_IsJudgedByTheLivenessFileOnly、Census_GroupsByGuidName_AndReadsTheRecord、LiveReservationWithoutReadableRecord_MakesUsageUnknown、Abandon_RemovesStagingAndRecordThenClosesTheLivenessFile）
- AC6: `D`AC6_FailureAtEachCut_LeavesNoReservation(AfterAdmission / RecordWrite / SourceRead / Hashing / AfterHash / Rename / Cancel)、`D`AC6_PublishLeaseRejected_WaitsAndPublishesTheSameStaging、`D`AC6_PublishLeaseRejectedUntilTheLimit_IsBusyAndNotPublished、`D`AC6_PublishLeaseWaitCanceled_IsCanceledAndLeavesNoReservation、`D`AC6_PublishLeaseWaitCanceledBeforeTheWait_IsCanceledAndLeavesNoReservation（この 2 件は C' の指摘 1 の修正で足した）、`D`AC6_CancelAfterThePublication_IsAcquiredAndKeepsTheLease（判定 C の差し戻しで足した）、`D`AC6_RecordDeletionFailsAfterRename_StaysInstalledWithTheLease、`D`AC6_UsageRecordFailsAfterRename_StaysInstalledWithTheLease
- AC7: `D`AC7_VerifiedStagingSurvivesClearAndSweep_AndPublishes、`D`AC7_StagingRewrittenBeforeTheHash_IsNotPublished
- AC8: `D`AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Reuse / Arrival / Validate)
- AC9: `D`AC9a_FirstUnitAcquiredNewly_IsLeasedWhileTheSecondPreReads、`D`AC9b_FirstUnitAlreadyInstalled_IsLeasedWhileTheSecondPreReads、`D`AC9_SecondUnitDoesNotSucceed_ReturnsEveryLease(Fails / Canceled)、`D`AC9_UsageRecordFailsAfterPublishing_TheUnitKeepsItsLease、`D`AC9_CancelAfterTheLastPublication_IsAcquiredAndKeepsEveryLease（判定 C の差し戻しで足した）
- AC10: `S`ContentAcquireLauncherTests.AC10_AcquiredEntryHeldUntilTheSelectionIsDeclared_(Written / RecordUnreadable / Throws)、`S`ContentAcquireLauncherTests.AC10_FailedAcquisition_HoldsNothingAndDoesNotRedeclare、`S`ContentUnitAcquireStepTests.AC10_UnitSetHeldUntilTheSelectionIsDeclared_(Written / RecordUnreadable / Throws)
- AC11: `D`AC11_InspectDuringTheTransfer_ShowsTheReservationButNotTheEntry
- AC12: `D`AC12_ReadLeaseThroughTheLongName_ProtectsAgainstEvictionThroughTheAlias、`D`AC12_LiveReservationThroughTheLongName_SurvivesTheSweepThroughTheAlias（別名の種類は test の出力に `8.3` か `subst` で出る。どちらも作れない環境は Inconclusive）
- AC13: `D`AC13_VerifyHashingTheSecondEntry_LetsOthersProceed、`D`AC13_ClearBetweenEntries_LetsOthersProceed、`D`AC13i_ArrivalDuringTheRepair_JoinsTheRepairOwner、`D`AC13ii_RepairWaitsForTheArrivalLease_ThenTheArrivalJoins、`D`AC13iii_LongLivedLease_RepairGivesUpAtTheLimit、`D`AC13_RepairCapacity_FitsAfterQuarantine_IsRepairedWithoutEvictingOthers、`D`AC13_RepairCapacity_DoesNotFit_IsBudgetUnsatisfiedAndNotesTheQuarantine、`D`AC13_RepairRejudgementBranches(Valid / Absent / IdentityCollision / Undetermined)、`D`AC13_RepairRejudgementHash_IsOutsideTheLock、`D`AC13_QuarantineRenameDeletionAndUsageRow_AreOneSection（この 2 件は判定 C の差し戻しで足した）
- AC15: `D`AC15_AdmissionHooksAreInsideOneSection、`D`AC15_AsyncDelegatesAreRejectedBeforeTheSection

## 3. 責務マップ

行数は `86dd4cb0` の値。予想増分は A1 の見込み。

| file | 責務（一文） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 行数と増分 |
|---|---|---|---|---|---|---|---|
| `Runtime/BuildContent/Distribution/ContentInstaller.cs` | 1 回の取得の admission・転送・公開の段の順序 | A1-1・A1-4・A1-5・A1-9 | 1 回の install（Manual） | store、予約、取得元 | 公開の型は変えない。internal の `InstallLeasedAsync` | 取得元の test 実装で段ごとに止める | 212 → 約 320 |
| `Runtime/BuildContent/Distribution/ContentStagingReservation.cs`（新規） | 予約の生存の file と記録の作成・生存の判定・読み・解放 | A1-2 | 予約は install の寿命、file は cache root | `ContentDeliveryFiles`、`ContentCacheDamage` の分類 | internal | 一時 directory で、test が生存の file の handle を直接持つ | 新規 約 160 |
| `Runtime/BuildContent/Distribution/ContentCacheLock.cs`（新規） | transaction の取得・待ち・`Busy` への写しと、待ちの口 | A1-3・A1-4 | 各操作の区間。待ちの口は process（static） | file の open だけ | internal | signal の待ちの口 | 新規 約 100（`ContentCacheStore.cs` から約 25 行移す） |
| `Runtime/BuildContent/Distribution/ContentCacheStore.cs` | store の公開の入口、観測、容量の確保 | A1-1（判定を lock の外へ）・A1-2（予約を数える、`CapacityHolders`、`Inspect` の欄） | cache root（App） | 上の 2 つ | `ContentCacheSnapshot.Reservations`・`ReservedBytes`、予約の公開の値型 `ContentCacheReservation` | 既存の fixture | 604 → 約 640（500 行の警報は既に超えている。lock を外へ出すので増分は小さい。容量と観測は同じ帳簿を読む 1 つの変更理由なので分けない） |
| `Runtime/BuildContent/Distribution/ContentCacheStore.Sweep.cs` | 片付けの段と計測、隔離 | A1-2（計測が生きている staging を歩かない）・A1-8・A1-9（隔離の判定を lock の外へ） | 同上 | 予約 | なし | 既存の sweep の test | 608 → 約 650（警報は既に超えている。段 (1) の置き換えと隔離の区間の分割で、責務は増えない） |
| `Runtime/BuildContent/Distribution/ContentCacheStore.Maintenance.cs` | `Clear`・`Verify` | A1-9・A1-10 | 同上 | 同上 | 型は変えない | 既存 + AC13 | 132 → 約 180 |
| `Runtime/BuildContent/Distribution/ContentCacheStore.Units.cs` | 単位の状態と写し | A1-2（写しの確保が予約を数える。`MakeRoom` を通るので code の変更は小さい） | 同上 | 同上 | なし | 既存 | 175 → 約 180 |
| `Runtime/BuildContent/Distribution/ContentEvictionPolicy.cs` | 回収の候補と容量の持ち主 | A1-2（`Holders` が予約を受ける） | 値 | なし | なし | 既存 | +10 |
| `Runtime/BuildContent/Distribution/ContentAcquisition.cs`・`ContentAcquisitionTypes.cs` | 1 つの entry の取得の調停 | A1-5（到着点の lease、internal の包み、公開の後の観測が取消を見ない）・A1-1（到着点の判定を lock の外へ） | 1 回の取得 | installer | `AcquireHeldAsync`（公開）、`ContentHeld<T>`（公開の新しい型） | 既存の取得の test | 395 → 約 450、215 → 約 250 |
| `Runtime/BuildContent/Distribution/ContentUnitAcquisition.cs` | 単位の組の取得 | A1-5 | 1 回の組の取得 | 取得 | `AcquireHeldAsync`（公開） | `ContentUnitLeasedAcquisitionTests` | 668 → 約 690（警報は既に超えている。取り直しを消し、受け取りと公開の口を足す。変更理由は増えない） |
| `Runtime/BuildContent/Distribution/ContentTransportManifest.cs` | install の結果の型 | A1-5（internal の包みの置き場。公開の欄は足さない） | 値 | なし | 変えない | 既存 | +10 |
| `Runtime/BuildContent/Distribution/ContentRetentionTypes.cs` | 容量の持ち主の種類 | A1-2（`Reserved` を末尾に、`Speculative`） | 値 | なし | enum の値と公開の bool を足す | 既存 | +8 |
| `Runtime/BuildContent/Distribution/ContentDeliveryFiles.cs` | 検証の木の hash | A1-10（観測の口の引数） | — | — | internal | 既存の口の利用者（test）も直す | +2 |
| `SampleGame/DependOnAll/Editor/Build/ContentAcquireLauncher.cs`・`ContentUnitAcquireStep.cs` | host の取得の手順 | A1-6 | Editor の操作（保持は worker → 完了の処理） | Framework の公開の口だけ（Game → Framework） | 変えない | 既存の port の test（`ContentAcquireLauncherTests`・`ContentUnitAcquireStepTests`） | 約 +40 |
| `unity/Assets/Docs/Architecture/13-resource-system.md` | 契約 | A1-12 | — | — | — | docs-audit | 段落の書き換え |
| test: `Tests/BuildContent/Distribution/ContentCacheConcurrencyTests.cs`（新規）と既存の test | AC1〜AC13 | — | — | — | — | — | 新規 約 700 |

新しい依存 edge・asmdef の参照は無い。Editor の code を Runtime に置かない。`record` を使わない。新しい file は `#nullable enable`。path の予算（150）に収まる（最長の新しい file の repo 相対 path は約 100 文字）。

**lease の返却の責任:**

| 経路 | 取る所 | 成功の時に返す者 | 失敗・取消・例外の時 |
|---|---|---|---|
| install の公開 | 公開の段（rename の前） | `InstallLeasedAsync` の呼び手 | 公開の前の失敗は lease を取っていない。lease が取れない時は取らずに待ち、上限で `Busy`。rename の失敗は installer が返してから投げる。rename の後の記録の失敗は結果を変えず、lease は呼び手へ |
| (b') 再利用、到着点の判定 | 判定の読みの lease をそのまま | `AcquireLeasedAsync`（1 つの entry）の呼び手 | 判定が正常でなければ判定の中で返す |
| 公開の `ContentInstaller.InstallAsync`・`ContentAcquisition.AcquireAsync`・`ContentUnitAcquisition.AcquireAsync` | 内部の leased の口 | 結果を返す前に自分で返す（今の寿命） | 同じ |
| 単位の組（`AcquireLeasedAsync`） | 単位ごとの取得 | `ContentUnitLeasedAcquisition` の持ち主（`ContentUnitSupply`、今のまま） | 組が成功でなければ、取った全ての lease を返してから返る |
| `AcquireHeldAsync`（公開） | 同上 | `ContentHeld<T>` を `Dispose` する呼び手（host） | 成功でなければ空の保持 |
| SampleGame の host | worker の `AcquireHeldAsync` | 完了の処理（main thread）が根の宣言の後に返す | 完了の処理を通らない経路（取消、例外、停止）は worker の `finally` か launcher の停止の処理で返す |

既存の test で期待が変わる物（B が書き換える）: `ContentDeliveryFailureMatrixTests.CacheTransaction_ConcurrentInspectorReturnsBusy`、`ContentCacheBudgetTests.ReadBudget_ThrowsBusyLikeInspect`、`ContentUnitSetAcquisitionTests` の transaction を排他で持つ case、`ContentAcquisitionTests` の lock を握ったまま取得を待つ case（305 行付近）、`PlayEntryCandidatesTests` の lock を握ったまま候補を選ぶ case（269・313 行付近）: どれも待ちの口の上限を 0 にして今の期待（`Busy`）を保つ。`ContentCacheSweepTests` の staging の case: 生きている予約の case を足し、記録の無い staging が消える期待は残す。`VerifyTreeObserved` の利用者: 引数を受ける形に直す。

## 4. 実装計画

- 変更対象: §3。
- 順序: (1) AC9 (a)(b) を今の code で流し、赤を記録する（反例の確認）。AC12 の前半と生存の file の前提は §1.4 で確かめた。test として書いた AC12 の前半が今の code で赤なら、止めて Phase A へ戻す。(2) `ContentCacheLock`（A1-3）と既存の test の待ちの口の差し替え。(3) 判定を lock の外へ（A1-1 の (b')、到着点、`ValidateInstalled`）と lease の受け渡し（A1-5）。(4) 予約と生存（A1-2）と片付けの段 (1)（A1-8）。(5) installer の段の分割（A1-1）と合流（A1-4）。(6) 隔離と `Clear`・`Verify`（A1-9）。(7) host の保持（A1-6）。(8) 観測の口（A1-10）は使う段で足す。(9) 13 章（A1-12）。
- Phase B から Phase A へ差し戻す条件: 生存の file の open の組（`FileShare.None` と `DeleteOnClose`）で、他の process から生存を判定できない（§1.4 で成り立つと確かめた。T3 の死の case で外れた時を含む）。予約の記録を書いて閉じた後に読めない組がある。`ContentHeld<T>` の形で host の保持を main thread へ運べない。AC12 の前半が今の code で赤。どれも責務・公開 API・寿命・前提の変更なので A の新しい revision にする。
- 対象外を維持する方法: 1 つの供給の中の取得は今どおり直列（`ContentUnitSupply` の worker の列は変えない）。先読みの停止の口を足さない。`Evict` の呼び手（host の合間の回収）の時点は変えない。lease の key を変えない。

## 5. テストとレビュー計画

- 単体テスト: §2.3 の AC1〜AC13・AC15 は `ContentCacheConcurrencyTests`（新規）と既存の test の file に置く。予約の生存の判定と記録の読み（生きている・死んでいる・判定できない、記録の正常・確定した破損・判定できない・別の版）は `ContentStagingReservation` の単体 test にする。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.BuildContent.Distribution`、`OneStarMaker.Tests.BuildContent.ContentUnitSupply`（名前は B が既存の namespace で確かめる）と、`SampleGame.Tests.Editor.Build.ContentAcquireLauncherTests`・`SampleGame.Tests.Editor.Build.ContentUnitAcquireStepTests`・`SampleGame.Tests.Editor.Build.PlayEntryCandidatesTests`・`SampleGame.Tests.Editor.Build.ContentRetentionHostTests`（C が根拠付きで変えてよい）。
- 判定必須テスト: AC1〜AC13・AC15 の test の限定 run（filter は B が test の完全名を確定した後、判定 C が AC の表から作る。表・XML に無い・`Passed` でない小項目は証拠不足）、下の誤った実装の patch の run、T3。
- 誤った実装の patch: §2.7 の表の各行を 1 つずつ patch にする（言明 = 表の左の列、受け入れ条件と名指しの test = 右の列の AC の test。B が test の完全名を確定し、B の出口で表に test の完全名を書き足す。patch の file は判定 C の担当が言明から書く）。行は減らさない（独立した誤りの識別力を落とさない）。
- patch の run の束ね方と費用: patch は 1 本ごとに当てて compile し、その patch の名指しの test を含む限定 filter で 1 run 流す（1 run に 2 本以上を同時に当てない。同時に当てると、どちらの誤りで赤になったかを分けられない）。限定 filter は AC ごとの test の class に絞り（全体の filter を patch ごとに流さない）、同じ class の patch は続けて流して Editor の起動の前後の準備を共有できる所は共有する。起動の回数は patch の数とほぼ同じで、それは受け入れる費用である。差し戻しの後の取り直しは `flow.md` の「限定 run と patch の run の再利用」の 4 点検の範囲だけにする。全回帰はマージの前のゲートで 1 回で、この slice の指摘を理由に広い回帰や HTTP・HDD の実機を足さない。
- 全回帰ゲートの適用除外: なし。
- 全回帰ゲートの実行条件: `-WithGraphics` は付けない。描画を要する test（`-nographics` の VFX）の Inconclusive は、`step.json` の `failure` が Inconclusive だけであることを確かめて XML の failed 0 と root の result で読む（S4-3c-4 と同じ）。
- 統合・Unity テスト: 上の EditMode。PlayMode は使わない。
- 操作・実行時・目視条件の検証経路（T3、AC14）:
  - 担当: 判定 C の実行担当（B は動作確認で 1 回軽く流す）。
  - 環境・初期状態: [実機の検証の scenario](../../tools/Harness/README.md#実機の検証の-scenario) の基盤で、検証の checkout を用意し、Editor を閉じた状態から 2 つの Unity の batch の process（A・B）を起こす。2 つの process は同じ仮想化されない shell（`pwsh`）から起こし、起こし方を記録する（revision の lease は `LocalApplicationData` の下に在り、Claude の Bash から起こした process は別の `LocalApplicationData` を見ることがある。予約の生存は cache root の中なので影響を受けない）。cache root は一時 directory 1 つ、取得元は SampleGame の `spring-full` の installed の revision 1 つを手元の directory の取得元として読む形（§1.1 と同じ）と、別の revision 名の合成の小さい content 1 つ。A の取得元は、決めた content の file の読みの前に run の directory の signal の file を待つ（driver が置く test 用の取得元。製品に残さない）。
  - 操作: A を起こして install を始め、A が「読みの前で待っている」の印を書いたら、B を起こして `Inspect`・合成の content の install・`Evict(大きい予算)` を順に行い、結果を record に書いて終わる。B が終わった後に driver が signal を置き、A が終わる。最後に短い process で片付けを 1 回行い、`Inspect` を記録する。
  - path の別名は T3 で見ない（§1.4。process をまたぐ別名は未確認として 13 章に書く）。
  - 観測と合否: B の 3 つの操作の結果（成功、`Busy` でない、B の install が `Installed`）、B の `Inspect` の `Reservations` に A の予約が 1 件、A の結果が `Installed`、最後の `Inspect` の `Reservations` が空・staging が 0。どれも record の値の検査で、画像は使わない。
  - 死の case（同じ checkout・同じ fixture・同じ driver の signal を使う。cache root は正常の case と別の空の一時 directory にして、同じ revision が既に installed で転送に入らない事を避ける）: A をもう 1 度、予約と staging を作って転送の途中で止め、A が「読みの前で待っている」の印を書いた事（転送に入った事）を signal で確かめる。B（短い process）が `Inspect` で A の予約（生存が「生きている」）を記録し、片付けを 1 回行って A の 3 つの物が残ることを記録して終わる。driver が A を `Stop-Process -Force` で終わらせ、process の終了を確かめる。次の短い process が片付けを 1 回行い、A の 3 つの物が消えたこと（`Inspect` の `Reservations` が空、staging の guid が無い）を記録し、同じ identity の install が `Installed` になることを記録する。生存の判定が「生きている」「死んでいる」以外（判定できない）になった時は、その値を記録し、死と読まない。前提が別の process で成り立たなければ（A を終わらせた後も生存が「生きている」、または A が生きている間に「死んでいる」）、判定 C は NO-GO ではなく新しい事実として Phase A へ戻す。
  - 対象版・保存証拠・受け渡し: GO 候補 head。record（JSON の行）、両方の process の log、`step.json` を evidence bundle に入れる。
- 未知の操作経路の疎通結果: 動作確認（2026-12-10、§6）で確かめた。同じ checkout の 2 つ目の Unity の batch は起動しない（終了コード 1）。B を同じ commit の patch を当てた project の写しから起こす形で成り立った。以下は凍結時の記述。未確認。初回確認は Phase C（B の動作確認で 1 回）。2 つの Unity の batch の process を同じ checkout で起こす形は、Unity の project の lock（`Temp/UnityLockfile`）で 2 つ目が起動できない可能性がある。不成立の時は、同じ revision の 2 つの検証の checkout（基盤が用意する）で A・B を別の checkout から起こす形へ移す（cache root は同じ一時 directory を渡す）。それも成り立たない時は AC14 を「未確認」で判定 C に渡し、owner に返す（AI が取れない証拠を暗黙の人間作業にしない）。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし（T3 は数分の batch。不可逆の操作は無い）。
- 残る危険（性能の保証ではない）: lock の待ちの上限 10 秒と、短い区間の長さ（片付けと走査は cache の file の数に比例する。S4-3c-4 の実測で 128 entry・32,768 file の `Evict(long.MaxValue)` が約 1.2 秒。隔離の区間は 1 つの entry の物理の削除の長さ）。main thread の呼び手は最大で上限まで待つ。HTTP の取得元と大きい cache の値は測っていない。
- 判定 C の照合 script の方式: なし（offline の AC は test の assert で閉じ、T3 は record の値の検査を判定 C が record を読んで行う）。
- 機械検査: `contract-audit`、`docs-audit`、`#nullable enable` の確認。
- A0/A1 主担当・モデル・ベンダー: Anthropic（A0〜A3 の主担当は 1 つの session）。
- 独立レビュー・証拠の監査の担当: Phase A〜C に関与していない session。別系列が使えれば独立レビューに充てる。
- 独立性の推奨を満たせない場合の記録: A2 の 3 件は主担当と同じモデルの別 subagent（独立性制約あり。共通の盲点がありうる）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 の入力版: 固定 base `5a41d64e`（clean な detached checkout）、A1 初稿の HANDOFF copy の sha256 `dc4a6e0aeba4b8a5a4aec4b9acef37c599ef3051ceb1701bce938ec1867e3a5a`。目的レビューは §1 の「目的」と「利用者」の原文だけ（sha256 `83b1e1a8b2f2b73247f54e47f39300ceb52f54d62395ddb88588f6b8283232c9`）。3 件とも Anthropic、主担当と同じモデルの別 subagent で、互いの指摘を見ていない。
  - R1 アーキテクチャゲート: 初稿と code。
  - R2 反証（不変条件を破る順序と、誤った実装が GO になる反例）: 初稿と code。計画の対象は実装済みと仮定する枠を prompt に固定した。
  - R3 目的レビュー → A0 だけからの代替構成: 目的の回答を file に書いた後に A0（上位の計画の票と指定の節、上位の program の lock を狭める行の項、13 章、code）を読み、初稿を開いていない。
- A3 の採否（主担当。目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは無い）:

| 指摘 | 採否 | 反映 |
|---|---|---|
| R1-F1・R2-#3: 到着点の判定（`JudgeInstalled`・`ReapplyArrival`）と `ValidateInstalled` が lock の外にも lease の受け渡しにも入っていない。lease を公開の型の internal の欄に載せると所有が曖昧 | 採用 | A1-1・A1-5 に名指しで入れた。lease は internal の包みで運び、公開の型の欄に載せない。返却の責任の表（§3）。AC8 (b)(c)、AC9 (b) |
| R1-F2・R2-#2: `TargetDecided` は単位の head の経路に届かず、worker の thread で main thread 専用の API を呼び、取得の失敗で前の根を外す | 採用（設計を替えた） | `TargetDecided` をやめ、host が保持つきの取得（`AcquireHeldAsync`）の保持を main thread の完了の処理まで運び、今の位置で根を宣言した後に返す（A1-6）。失敗では根を書き換えない。AC10 を 2 つの形と失敗の case に替えた |
| R1-F3: 待ちの上限を store ごとの口にすると、製品の中で作られる store に test が届かず、既存の test が 10 秒待つ | 採用 | 待ちの口を process の internal の静的な口にした（A1-3）。lock の区間の中に `await` を置かない規則を足した。§3 に test の file を足した |
| R1-F4: lock の外で書かれ消される staging を計測が lock の中から歩き、`UsageUnknown` が揺れる | 採用 | 計測は生きている予約の staging を歩かず、予約の bytes で数える（A1-2）。後片付けは生存の file を持ったまま消して最後に閉じる（A1-8）。生存の file は `DeleteOnClose` |
| R1-F5・R2-#1・R3 の発見: lease は identity の key でも衝突するので、path の別名の保護は今の code で効いていると読める。A1-7 の key の変更は前提が合わず、波及が大きい | 採用 | A1-7 を「key を変えず、AC12 で確かめる」に替えた。予約の対応は guid の名前だけで取り、絶対 path を比べない。junction は store の constructor が拒むので、8.3 か `subst` で組む。過剰な保護は U11 へ（§2.4） |
| R1-F6・R2-#7: 隔離の判定のやり直しの全 hash が lock の中に残り、並んだ修理で一方が `Busy` | 採用 | A1-9。判定のやり直しを削除の lease の中・lock の外へ、修理の `DeferredBusy` は 1 回だけ admission からやり直す。AC13 に並んだ修理の case |
| R1-F7・R2-#12: `transport.json` を lock の中で取得元から読む。§3 の file の漏れ | 採用 | A1-1 の (0)。AC1 (a)。§3 に `ContentEvictionPolicy.cs`・`ContentTransportManifest.cs`・`ContentCacheStore.Units.cs`・`ContentDeliveryFiles.cs`・`ContentUnitAcquireStep.cs`、公開の値型、enum の末尾 |
| R2-#4: 予約の記録を書き込みの access で持ったまま、読み手の share mode と合わず読めない。生きているが読めない予約を消し・0 と数える | 採用 | 生存の file と記録を分け、記録は書いて閉じる。生存は file 名だけで判定。生きているが読めない予約は消さず、使用量を不明にする（A1-2・A1-8）。AC5 |
| R2-#5: AC9 の今の code での赤は、unit 2 の content の読みで止めると lock のために `Busy` になり I5 の反例にならない | 採用 | 止める点を unit 2 の manifest の事前の読み（lock の外）にした |
| R2-#6: 公開の後の観測の取消で成功した公開が `Canceled` になり、lease が捨てられる。失敗した組の lease の返却を見る AC が無い | 採用 | A1-5（公開の後の観測は取消を見ない）、AC9 の失敗・取消の小項目、§2.7 の行 |
| R2-#8: AC4 は合流した側が全 hash を省いても通り、`IsCompleted` の偽は待ちに入ったことを示さない | 採用 | AC4 に全 hash の回数と待ちの口の観測を足した。合流した側も自分で全 hash する（A1-11） |
| R2-#9: AC3 は追い出せる entry があると正しい実装が追い出して入る。止める点が早いと二重計上が見えない | 採用 | installed に根を付ける、止める点を content の file を 1 つ書いた後に |
| R2-#10: 観測の口が区別できない・足りない | 採用 | A1-10 |
| R2-#11: 時点の語が時間でしか見えない | 採用 | 観測する側は上限 0、待つ側は口の signal を観測してから判定する（§2.3 の前置き） |
| R2-#13: 予約の記録の書き込みの失敗、公開の後の lease | 採用 | A1-2（admission の失敗）、AC6 の切れ目、A1-1 (c)（rename の前に final の path で lease） |
| R2-#14: `CheckDemandFits` が予約を足さない誤りを赤にする AC が無い | 採用 | AC3 の単位の組の変種、§2.7 の行 |
| R2-#15: 同じ identity の待ちに上限が無く、遅い先読みを要求が待ち続ける | 採用（明記） | A1-4 と §2.4 の S4-4b-10 の行に書いた。上限で切ると S3 が崩れるので、止める形は S4-4b-10 |
| R2-#16: 既定の上限を test が見ない | 採用 | AC2 |
| R2-#17: 「全 hash の後に書き込みが入る」の行は AC7 では作れない | 採用 | 行を「最後の出力の stream を閉じる前に全 hash を始める」に替え、AC7 の変種で見る |
| R2-#18: T3 の process を起こす shell で `LocalApplicationData` が違うと lease が出会わない | 採用 | §5 の T3 に起こし方を書いた |
| R3 代替構成: 生存を `staging/<guid>.lock` の `DeleteOnClose` で表し、予約を cache root の中に置く。作成を lock の中で行い TOCTOU を構造で閉じる | 採用 | A1-2 の形をこれに替えた（初稿は `control/reservations/`）。記録は R2-#4 の理由で別の file にした |
| R3 代替構成: `UsedBytes` に予約を含め、`Entries` に書き込み中を出さない | 採用 | A1-2、AC11 |
| R3 代替構成: `Verify`・`Clear` の entry ごとの区間を S5 へ外す | 不採用 | 待ちに上限を入れると、`Verify` が lock を全体で握る間の他の呼び手が上限で `Busy` になり、S2 が崩れる。lock の外の全 hash と同じ形で済むので、この slice に残す（A1-9） |
| R3 代替構成: 合間の回収の background 化を外す、根の記録を持ち主ごとの file にしない | 採用（初稿と同じ） | §2.4 |
| R3 目的レビュー: 利用者の入力（待ち時間・retry・unlock の操作）を作らない、書き込み中を使える物として見せない、死んだ process の物を自動で回収する、同じ identity は内部で合流する | 照合済み | 初稿と矛盾が無いことを確かめた。初稿に無い保証は無かった（`Entries` に出さないことは R3 代替構成の行で足した） |

- 影響する A2 観点の再レビューの要否: 設計の変更（A1-2 の置き場、A1-5・A1-6 の host の保持、A1-7）は、指摘した担当の観点（R1・R2）の範囲で、指摘の内容をそのまま反映した物なので、A2 の再レビューは置かず、外部計画レビューの 1 巡目で全体を読んでもらう。
- 主担当の点検（A3 の前）: 判定が GO・NO-GO の 2 値で「判定不能」が無い所は、AC12（別名が作れない環境は証拠不足）と T3（経路の不成立は未確認で owner に返す）に置いた。期待を製品自身の記録から作っている AC は無い（予約の bytes は test が manifest から計算する）。失敗の注入が効いたことは、AC6 で切れ目ごとに注入の口が呼ばれたことを assert させる（B への指示）。port の上の test だけで配線を見ない所は、AC10 を実の store の port で書き、T3 で実の process を使う。

#### 外部計画レビュー 1 巡目（PR #260 のコメント 2 件と追記、対象 `aca1156f`、2026-12-10）

1 件目（P1 3 件・P2 3 件）と、それとは独立に読んだ 2 件目（要修正 2 件・明確化 2 件）と、2 件目の追記（開発の費用）。どちらも設計の骨格（admission・転送・公開の分割、予約による容量の所有、lease の受け渡し、host の保持、1 つの slice）を支持し、指摘は契約の未決と検証の抜け。採否は主担当が A2 と同じ基準で決めた。目的・利用者の 2 欄は変えていない。

| 指摘 | 採否 | 反映 |
|---|---|---|
| 1-P1-1: A1-9 の「1 回だけ即やり直す」では、並んだ修理で読みの lease の競合と隔離の競合のどちらも `Busy` になりうる。transaction の中で lease の解放を待たないこと、長く続く無関係の lease と無限の再試行を区別すること | 採用 | A1-9 を書き直した。修理の所有者を同じ identity の修理の予約で 1 つに決め（合流は A1-4 の待ち）、lease の競合は transaction の外で上限まで待つ。上限で修理の予約を返して `Busy`。lease の待ちを transaction の中で行わない（A1-1）。AC13 を 3 つの順序（(i) 読みの lease の競合、(ii) 隔離の競合、(iii) 長く続く lease）で答え分ける形にした |
| 1-P1-2: 予約の bytes の算定（管理の file、二重計上、`checked`）と、admission の後に予算が下がった時の意味が閉じていない | 採用 | I3 を「admission の時点の予算」で書き直し、予算を下げても既に在る予約を取り消さず、新しい admission は既に在る予約を数えると決めた。予約の bytes を「content + `transport.json` + 管理の上限 `M`（65,536 bytes）」に固定し、生きている予約の 3 つの物を歩かない会計の表を A1-2 に置いた。AC3 は test が fixture から期待を作る形にし、予算を下げる変種を足した（3 巡目で `M` の上乗せを外した。下の 3 巡目の表） |
| 1-P1-3: 実の process の死を AC14 が見ていない | 採用 | T3 に死の case を足した（同じ driver・fixture。`Stop-Process -Force` の後の片付けと同じ identity の install、判定できない値を死と読まない、別の process で前提が外れたら Phase A へ戻す）。前提そのものは §1.4 で凍結の前に確かめた |
| 1-P2-1: §2.1・AC5 の生存の定義が A1-2 と食い違い、生存の file が在って記録の無い時が決まっていない | 採用 | §2.1 を生存の file だけで判定する形にし、生存 × 記録の表を置いた（生きていて記録の欠落・壊れた予約は残して使用量を不明にする）。AC5 を 9 つの組で答え分ける形にした |
| 1-P2-2: AC2 が非 0 の上限の満了・共有違反以外の失敗・取消・同じ identity の待ちの取消を答え分けない。rename の後の失敗で公開と lease が失われないこと。host の `DeclareSelection` の「後」の意味 | 採用 | AC2 を (a)〜(g) に分けた（偽の時計の待ちの口）。rename の後の失敗は今の契約のまま `Installed` で lease を持って返す（A1-1 (c)、AC6・AC9）。host は呼び出しが返った後に状態に依らず保持を返し、根が書けない時の保証は強めない（A1-6、AC10） |
| 1-P2-3: patch の run の費用と束ね方、10 秒と走査の長さを残る危険として書くこと | 採用 | §5 に patch の run の束ね方（1 run に 1 patch、AC ごとの class に絞った filter、取り直しは 4 点検の範囲）と残る危険を書いた。§2.7 の行は減らしていない |
| 2-要修正 1: 公開の段で読みの lease が取れない時の結果が決まっていない（identity の key の衝突で別の root・contentSet の削除と当たる） | 採用 | A1-1 (c): staging と予約を持ったまま lock の外で上限まで待って公開をやり直し、上限で staging を片付けて `Busy`。lease 無しで公開しない。AC6 に切れ目を足し、§2.7 に 2 行足した |
| 2-要修正 2: 容量の確保と予約の作成が 1 つの区間であること、生存の file が staging の directory より先であることを赤にする AC が無い。`await` の禁止を赤にする物が無い | 採用 | AC15（admission の中の 2 つの口で止めた間の上限 0 の `Inspect` が `Busy`）と §2.7 の 2 行を足した。`await` は `ContentCacheLock` が同期の delegate だけを受ける形にして構造で閉じた（A1-1。2 巡目の 2-P2-2 で取り下げ、実行時の検査と構造レビューに替えた） |
| 2-明確化 1: 先読みの予約が要求の容量を塞ぐ時、失敗の意味が恒久に見える物に変わる。予約の記録の intent を読む者がいない | 採用 | §2.4 の S4-4b-10 の行の入力に足した。`ContentCapacityHolder` に公開の `Speculative` を足し、intent の用途をこれに決めた（A1-2、AC3 の先読みの変種） |
| 2-明確化 2: 隔離の物理の削除と利用の行の削除の置き場 | 採用 | A1-9: rename・利用の行の削除・物理の削除を 1 つの区間で行うと書いた。区間の長さは §5 の残る危険 |
| 2-追記: 生存の file と path の別名の前提を、凍結の前に測る | 採用 | §1.4 に結果を書いた。どちらも成り立った（別名は同じ process の中。process をまたぐ時は、2 巡目の 2-P2-3 でこの slice の外の未確認に変えた） |

- 影響する観点の再レビュー: 変えた所は全て指摘の反映で、新しい責務・依存・公開の型は `ContentCapacityHolder.Speculative` だけ。外部計画レビューの 2 巡目が修正差分を読むので、A2 の再レビューは置かない。

#### 外部計画レビュー 2 巡目（PR #260 のコメント、対象 `2135a1ae`、2026-12-10）

1 巡目の採否の確かめと、修正差分だけを読んだ再レビュー（P1 2 件・P2 3 件）。P1 の 2 件は、不変条件（今の修理の契約、S3）を破る具体的な順序を示したので、2 巡目でも計画を止められる指摘として扱った。P2 は判定の漏れと記述の整合で、どれも最小の修正で閉じる。

| 指摘 | 採否 | 反映 |
|---|---|---|
| 2-P1-1: 修理の予約が取り直しの bytes を隔離の前に確保するので、満杯の cache の自己修理が今より悪くなる。やり直しの判定の分岐が決まっていない。合流と final の確認の順序、待つ側の読みの lease、digest の違い | 採用 | 修理の所有（bytes 0、容量を持たない）と転送の予約を分け、容量の確保を隔離の後に実の使用量で行う（今の install と同じ順）。やり直しの判定の 5 つの分岐を A1-9 に固定した。admission は final より先に同じ identity の予約・所有を見て、digest と target が同じ時だけ合流する。待つ側は読みの lease を全て返してから待つ（A1-1 (a)・A1-4）。AC13 に容量の 2 つの変種と 4 つの分岐を足した |
| 2-P1-2: 組の確認が、合流できる同じ単位の bytes を二重に要求し、合流に届く前に `BudgetUnsatisfied` になる | 採用 | 組の確認は、同じ identity・digest・target の生きている転送の予約が在る単位の bytes を足さない（合流の credit）。死んだ・判定できない・digest の違う予約と修理の所有には credit を与えない。保証は単位の admission が持つ（A1-2）。予約の記録に target を足した。AC3 に {X, Y} の境界の変種を足した |
| 2-P2-1: AC15 が判定必須から漏れている。2 つの口で `Busy` を見るだけでは、間で lock を取り直す誤りを見分けない | 採用 | §5 の単体テストと判定必須に AC15 を足した。`ContentCacheLock` の区間の番号を 2 つの口で照らす（A1-10、AC15） |
| 2-P2-2: `Func<T>` は async の delegate を型で排除しない | 採用 | 「構造で閉じる」を取り下げ、`ContentCacheLock` が実行の前に delegate を検査して投げる形と、Phase C の構造レビューの確認項目にした（A1-1）。AC15 に async の lambda の小項目、§2.7 に行を足した |
| 2-P2-3: T3 が別名の process をまたぐ読みの lease を見ない。死の case の root と転送に入った事の確認。A1-8 と §2.1 の表の食い違い。AC5 と §2.7 の 8.3・`subst` の食い違い | 採用 | 別名の process をまたぐ確かめはこの slice の外とし、未確認として 13 章に書く（§1.4、§5）。死の case は別の空の root で、転送に入った事を signal で確かめる。A1-8 を §2.1 の表を正とする書き方にした。§2.7 の行を 8.3 に揃えた |

- 影響する観点の再レビュー: 2 巡目の指摘の反映だけで、新しい公開の型は無い（予約の記録に種類と target、`ContentCacheLock` に区間の番号と delegate の検査を足した。どれも internal）。3 巡目が要るなら、2 巡目の指摘の解消と修正差分だけを読む。

#### 外部計画レビュー 3 巡目（PR #260 のコメント、対象 `d2593985`、2026-12-10）

2 件目の担当の再確認。前回の指摘の解消に異論は無く、止める指摘 1 件と記述の整合 2 件。

| 指摘 | 採否 | 反映 |
|---|---|---|
| 3-P1: 管理の上限 `M` の上乗せで、今は入る install が入らなくなる（今の予約は公開後の entry の大きさと同じ。既存の test も余りを 64 KiB 未満で組む） | 採用 | 予約の bytes を今の式（公開後の大きさ）に戻し、予約の記録と生存の file を使用量に数えない（予算の保証の対象外。13 章に書く）と決めた（A1-2）。AC3 に「予算 = 使用量 + 公開後の大きさ ちょうどで `Installed`」の境界を足し、§2.7 に余りを足す誤りの行を足した |
| 3-整合: 1 巡目の表の「構造で閉じた」と「T3 で見る」が 2 巡目の変更と食い違う | 採用 | 1 巡目の表の 2 行に注記を足した |
| 3-注記: I3 の「予算を下げても既に在る予約を取り消さない」は、今の直列化では起きない状態を許す保証の縮小で、凍結の承認がこれを含むことを見える形にする | 採用 | A3 の凍結記録（§0）と PR の本文に、凍結の承認がこの変更を含むことを書く。A1-12 で 13 章に書く |
## 6. Phase B 実装結果

- implementation head: この節を含む commit（実値は進行役が PR の状態ブロックに書く）。
- **反例の確認（§4 の (1)、2026-12-10）:** AC9 (a)(b) を今の code（`29100635` の製品の code）で流し、2 件とも Failed（「1 つ目の単位は組の取得の lease で守られる Expected True But was False」）。AC12 の前半（長い名前の読みの lease が 8.3 の短い名前で開いた store の追い出しから守る）は同じ run で Passed。差し戻しの条件には当たらない。
- **T1（起点 filter、最後の run）:** `OneStarMaker.Tests.BuildContent`・`SampleGame.Tests.Editor.Build.(ContentAcquireLauncherTests|ContentUnitAcquireStepTests|PlayEntryCandidatesTests|ContentRetentionHostTests|PlayEntryAcquisitionTransactionTests)`・`OneStarMaker.Tests.Editor.(Build.Units|ContentUnits)` で total 1361、passed 1345、failed 0、skipped 16（`OneStarMaker.Tests.Editor.ContentUnits.*Cases` の driver 専用の case。`S44B1_ROOT is not set`）。XML の root は `Skipped:Ignored`、compile error 0、stall なし（約 33 分）。AC12 の別名は 8.3 の短い名前で作れた。§5 の `ContentUnitSupply` の filter は、既存の namespace では `OneStarMaker.Tests.Editor.Build.Units` と `OneStarMaker.Tests.Editor.ContentUnits` だった。
- **途中の run で直した物（どれも test の側）:** (1) `Assert.ThrowsAsync` と `Throws` の async の lambda が main thread で同期に待ち、継続が戻れず Unity が CPU 0 で止まった（既存の `ContentCacheBudgetTests` の注記と同じ）。`await` で受ける helper（`Thrown<T>`）に替えた。(2) test の helper が `GetAwaiter().GetResult()` で install を待っていた。async にした。(3) `ManualWaiting.Pause`（同期の transaction の待ち）が `Advance` だけで解ける形で、main thread の同期の呼び出しが別の thread の短い区間と当たると止まりうる。tick か 20 ms の区切りで取り直す形にした（偽の時計は進めないので上限の判定は変わらない。signal の待ちの上限で、`Task.Delay`・`Thread.Sleep` ではない）。(4) `AC3_JoinCredit_OneByteShort` の予算を、実際の admission の量でなく組の確認の下限（単位の content の bytes）から 1 引く形にした。前の形は組の確認を通って合流の待ち（上限なし）に入り、test が hold を解かずに 180 秒の timeout になり、`u.common` の読みの lease（process の static の台帳）を持ったまま後の `ContentUnit*` の test を連鎖で落とした（製品の lease の漏れではないことを切り分けで確かめた）。
- **製品の code で計画から変えた物（判定 C で見てほしい）:**
  - **公開の段は取消を見ない。**（差し戻しの修正で、公開の lease の待ちの部分を改めた。下の「差し戻しの修正（C' の指摘 1）」）A1-1 は公開の lease の待ちを「取消を見て待つ」と書いたが、13 章の取消の契約（最後の file の取得元からの最後の読みの後の取消は見ず `Acquired`）と既存の test（`ContentOriginBlockingTests.BlockedAfterTheLastPoint_*`、`ContentOriginGuardTests.CancelAfterTheLastEndOfFileWasHandedToTheInstaller_IsAcquired`）が先にあり、A1-11 は結果の意味を変えないとする。公開の区間の lock の取得、公開の lease の待ち（上限があるので上限で `Busy`）、final が現れた時の再利用の判定に `CancellationToken.None` を渡した（`ContentInstaller.cs` の (c)）。
  - `ContentCacheStore.Execute` に取消を受ける overload を足した（lock の待ちの取消、AC2d）。`Clear`・`Verify` は共通の `Maintain`（一覧の区間 → entry ごと → 最後の片付けの区間）にまとめた。
  - test の観測の口は A1-10 のとおりに足した（`ContentInstallHooks`、`QuarantineSectionEntered`、`QuarantineLeaseAcquired`、`MaintenanceEntryProcessed` は lock の外）。
- **test の配置:** `ContentCacheConcurrencyTests` は partial で 2 つの file（`.cs` と `.Failures.cs`、AC5〜AC8・AC13 は後者）、待ちの口の差し替えは `ContentCacheWaitingFixture.cs`。既存の test で即 `Busy` を期待する物は `ContentCacheTestWaiting.NoWait()`（上限 0）で包んだ。`VerifyTreeObserved` の引数の変更に合わせて既存の 5 か所を直した。
- **13 章:** A1-12 の範囲（transaction の段落・予約・合流・公開の lease・使用量と予算・入るかの確認・片付けの段 (1)・使用量の書き手・隔離・修理・`Clear`・`Verify`・cache root の path・まだ保証しないことの lock の行）に加え、同じ事実の古い書き方が残って code と食い違う 3 か所を直した: 「取得元と取得」の「呼べる thread」（同時の 2 つの取得は `ArrivalFailure` → 合流・並行）と「転送の間の cache の lock」（install の全体で lock → 区間と lease、`AcquireHeldAsync`）、「保持で保証しないこと」の選択の根までの窓（host の保持で閉じた。宣言が書けなかった時は守らない）。
- **機械検査:** `contract-audit` errors 0・warnings 0、`docs-audit` errors 0（warnings 4 は既存の HANDOFF の harvest の催促）、新規・編集の `.cs` は全て `#nullable enable`。
- **証拠の場所（この PC の scratchpad、commit しない）:** 反例の run `run-b0-ac9-ac12`、最後の T1 `run-b6-t1`（`watch-summary.json`・`results.xml`）。止めた run（`run-b2-t1` の deadlock、`run-b4-t1` の timeout の連鎖の途中）と観測の run `run-b5-observe` は切り分けに使った。
- **残り:** 全 EditMode 回帰は流していない。
- **動作確認（2026-12-10、B の session と別の session、対象 implementation head `175ec058`）:** §5 の T3（AC14）を正常の case と死の case で 1 回ずつ流した。検証経路の期待との差は **無い**。未実施の条件は **なし**。合否は書かない（判定 C）。
  - 経路: 基盤の scenario `t3lock`（RunId `t3-r1`、検証用の checkout `osm-v/t3lock-A`、`pwsh` から起動）。driver と probe は製品に残さない: probe（`CacheLockT3Probe`、`SampleGame.DependOnAll.Editor.Verification`）は patch で当て、case の終わりに基盤が戻した（5 case とも `restore` の `gitStatusSame`・`headSame`・`indexClean` が真、隔離 0、driver の exit 0）。A の取得元は spring-full の installed の revision（253 file、6,671,509 bytes）の写しを読み、最初の content の file（`content/044a2c5c….cf`）の読みの前に印を書いて signal の file を待つ。
  - **疎通:** A が読みの前で待つ間に、同じ checkout で B の batch を起こすと、Unity は project の path を受けた直後に終了コード 1 で終わった（約 0.5 秒、log に lock の文言は無い。record は書かれない）。§5 の移し方の「2 つの検証の checkout」は、基盤が case ごとに 1 つの checkout を使い、case の helper の終了を case の終わりで待つので、別の checkout の process を同時に置けない。代わりに、patch を当てた同じ commit の `unity/` の写し（Library を含む、Temp・Logs を除く）を run の外部 root に置き、B と後の短い process をそこから起こした。A は検証用の checkout から起こした。cache root は両方に同じ一時 directory を渡した。
  - **正常の case:** B の `Inspect` は成功（45〜52 ms）、`Reservations` に A の予約が 1 件（spring-full の同じ revision、7,040,097 bytes、`isLive` 真）。B の合成の content（`t3-synthetic-0001`）の install は `Installed`（187 ms）。B の `Evict(10 GiB)` は成功（`Busy` でない）で、結果は A の staging の 1 件の `DeferredBusy`（`A live install owns this reservation`）。どれも A が待っている間（A の印から signal まで約 113 秒）。signal の後の A の結果は `Installed`、A の process は終了コード 0。最後の短い process の片付け（`Evict(long.MaxValue)`）は削除 0、`Inspect` の `Reservations` は空・`ReservedBytes` 0・entry 2、staging は空。
  - **死の case**（別の空の cache root）: A の印の後、B（短い process）の `Inspect` に A の予約 1 件（`isLive` 真）。片付けの前後とも staging に A の 3 つ（`<guid>.lock`・`<guid>.reservation.json`・`<guid>/`）が在り、片付けは `DeferredBusy`。driver が A を `Stop-Process -Force` で終わらせ、CIM で 1.2 秒後に居ないことを確かめた（基盤の記録は終了コード -1、`forced` 偽 = 基盤ではなく driver が止めた）。次の短い process の前の staging は `<guid>.reservation.json` と `<guid>/` で、生存の file は消えていた。片付けは同じ guid の 2 件を `Deleted`、その後の `Inspect` の `Reservations` は空・staging は空、同じ identity の install は `Installed`（766 ms）。生存の判定が「判定できない」になった観測は無い（前提は別の process で成り立った）。
  - 証拠（この PC、commit しない）: run の root `TestResults/scenario/t3lock/t3-r1`（`driver.jsonl`、`base/<case>/1/` の A・B・短い process の Unity の log、`evidence/<case>/1/` の record の JSON、`driver-src/` に driver と patch）。`step.json` は無い（`run-tests.ps1` を使わない batch の経路）。

- **差し戻しの修正（C' の指摘 1、2026-12-11、`175ec058` からの差分）:** 指摘を採った（凍結した A1-1 (c) の「取消を見て待ち」と AC6 の取消の切れ目に違反根拠がある）。
  - 直し方: 公開の lease が拒まれて実際に待つ間だけ、呼び手の取消を見る（`ContentInstaller.TransferAndPublish` の `PauseAsync(cancellationToken)`）。取消は既存の `OperationCanceledException` の枝で staging・予約の記録・生存の file を片付けて `Canceled`。待ちの前に来ていた取消（最後の読みの後・公開の lease の拒否の前）も、待ちに入る所で見る。公開の区間・待たずに取れた公開・final が現れた時の再利用の判定は今どおり取消を見ない。
  - 13 章の既存の契約との両立: 「最後の読みの後の取消は見ず `Acquired`」の既存の test（`ContentOriginBlockingTests.BlockedAfterTheLastPoint_*`、`ContentOriginGuardTests.CancelAfterTheLastEndOfFileWasHandedToTheInstaller_IsAcquired`）は公開の lease を拒む削除の lease を持たず、待ちに入らないので結果は変わらない（subagent の調査と下の T1 で確かめた）。凍結条件は変えていない（新しい事実の分類は不要）。13 章の「公開の lease」と「取消」に、待つ間だけ取消を見る例外を書いた。`ContentOriginGuard.cs` の「installer も EOF の後に token を見ない」の注記にも同じ例外を書いた（code は不変）。
  - 足した test: `D`AC6_PublishLeaseWaitCanceled_IsCanceledAndLeavesNoReservation（待ちに入ったことを口の signal で観測してから取消）、`D`AC6_PublishLeaseWaitCanceledBeforeTheWait_IsCanceledAndLeavesNoReservation（全 hash の後の口で取消）。どちらも取消の後に偽の時計を上限まで進めるので、取消を見ない実装は時間に依らず `Busy` で赤になる。片付けの sweep の前に staging が空（installer 自身が片付けた）、final が無い、`AssertConverged` を見る。§2.7 の AC6 の test の完全名にこの 2 件を足した。
  - 赤の確認: 待ちの 1 行だけを `CancellationToken.None` に戻した code で `ContentCacheConcurrencyTests\.AC6_PublishLease` を流し、total 4・passed 2（既存の 2 件）・failed 2（新しい 2 件。どちらも `The read lease of ra could not be taken for publication within the wait limit.` の `Busy`）。scratchpad の `run-b7-red`。
  - T1（修正の後）: `OneStarMaker\.Tests\.BuildContent\.Distribution` で total 835・passed 835・failed 0・skipped 0、step `passed`・exit 0、compile error 0、強制停止なし（自然終了、約 23 分）。scratchpad の `run-b8-t1`（`watch-summary.json`）。filter を Distribution に絞った理由: 変えた製品の code は installer の公開の段の待ちの 1 行（と注記）で、その経路の test（公開・取消・取得の guard・blocking）は全て Distribution の namespace に在り、SampleGame の host と `ContentUnits` の test には公開の lease を拒んで待ちに入る case が無い。
  - 機械検査: `contract-audit` errors 0・warnings 0。編集した `.cs` は `#nullable enable` のまま。全 EditMode 回帰は流していない（全回帰ゲートで 1 回）。

- **差し戻しの修正（判定 C の差し戻し、2026-12-11、`491fbe6a` からの差分）:** §2.7 の 4 行を赤にする AC の test を足した。製品の code の挙動は変えていない。足した口は test だけが使う 1 つで、製品の欠陥は見つからなかった。凍結条件は変えていない。新しい事実の分類も要らなかった。
  - 足した test と、それが赤にする §2.7 の行:
    - `D`AC4_FinalAppearsBeforeThePublication_IsNotReplaced → 「公開の段で final の存在を確かめずに rename する」。A を content の読みで止めた間に、同じ revision 名で digest の違う B が A に合流せず先に公開する。A を進めると、公開の段で final を見つけて identity の衝突（`InstallConflict`）で失敗する。final は B の receipt のまま検証を通り、A の staging と予約は残らない。
    - `D`AC6_CancelAfterThePublication_IsAcquiredAndKeepsTheLease と `D`AC9_CancelAfterTheLastPublication_IsAcquiredAndKeepsEveryLease → 「公開の後の観測が取消を見て、成功した公開を `Canceled` にし lease を捨てる」。公開の区間の中（rename の後、`RecordDeleting` の口）で呼び手が取り消す。1 つの entry は `AcquireHeldAsync`、単位の組は 2 つ目の単位の公開で取り消す。結果が `Acquired` で、lease を持って返ることを見る。その間の `Evict(0)` は `DeferredBusy`、返した後は `Deleted`。
    - `D`AC13_RepairRejudgementHash_IsOutsideTheLock → 「隔離の判定のやり直しを lock の中で行う」。削除の lease を取った後の final の全 hash（判定のやり直し）で止めた間に、上限 0 の `Inspect` が成功する。
    - `D`AC13_QuarantineRenameDeletionAndUsageRow_AreOneSection → 「隔離の rename・利用の行の削除・物理の削除を別の区間に分ける」。隔離の区間に入る口（`QuarantineSectionEntered`）と、出る前の口（新しく足した `QuarantineSectionLeaving`）を見る。2 つの口は同じ区間の番号で、間に process の区間（`ContentCacheLock.Sections`）が増えない。入った時は entry と利用の行（`control/usage.json`）が在り、出る前には entry・tombstone・利用の行のどれも無い。
  - 足した口: `ContentCacheStore.QuarantineSectionLeaving`（`ContentCacheStore.Sweep.cs`。`QuarantineHeldUnsafe` の中で、3 つの操作の後に区間の番号で呼ぶ。A1-10 の範囲の test の観測の口で、製品は設定しない）。
  - head での確認: 足した 5 件だけの限定 run は total 5・passed 5、step `passed`・exit 0、compile error 0、自然終了（scratchpad の `run-b9-new`）。
  - 赤の確認: 判定 C の準備が作った `P11`・`P23`・`P28`・`P46` を 1 本ずつ当てて流した。各 run の filter は、その patch に対して足した test だけ。4 本とも、足した test が全て Failed になった。
    - P11: `Expected: InstallConflict But was: IoFailure`。
    - P23: 2 件とも `Expected: Acquired But was: Canceled`。
    - P28: 上限 0 の `Inspect` が `Content cache lock is held by another operation beyond the wait limit`。
    - P46: 区間を出る前の口の回数が 0。
    - どの run も compile error 0、強制停止なし。patch を外した後の差分は当てる前と同じだった。外した code（head）で緑であることは `run-b9-new` で確かめた。scratchpad の `run-b10-red-P11`・`-P23`・`-P28`・`-P46`。
  - T1（修正の後）: `OneStarMaker\.Tests\.BuildContent\.Distribution` で流した。結果は total 840・passed 840・failed 0・skipped 0（前回の 835 に足した 5 件）。step `passed`・exit 0、compile error 0、強制停止なし（自然終了、約 23 分）。scratchpad の `run-b11-t1`。filter を Distribution に絞った理由: 製品の code の変更は test の口 1 つ（製品は設定しない）だけで、足した test も既存の口の利用者も全て Distribution の namespace に在る。
  - 機械検査: `contract-audit` errors 0・warnings 0。編集した `.cs` は `#nullable enable` のまま。全 EditMode 回帰は流していない。

- **差し戻しの修正（外部実装レビューの P2、2026-12-11、`37bd6550` からの差分）:** B 適応（§7 の決定のとおり）。凍結条件・契約・公開 API は変えていない。
  - 直し方: 合流の探索を `ContentStagingCensus.JoinableFor`（`ContentStagingReservation.cs`）の 1 つにした。同じ identity・digest・target で記録の読める生きている予約を、guid の順の最初の 1 件で止めずに全件から探す。install の admission（`ContentInstaller.Admit`）と組の確認の credit（`ContentCacheStore.JoinableTransfer`、`transferOnly: true`）が同じ探索を使うので、credit した予約は admission の合流先に必ず入る。修理の所有の調停（`ContentInstaller.RepairAsync` と `ContentCacheStore.JudgeLeasedAsync` の `LiveFor`）は変えていない。
  - B の判断（契約の内側の読み）: admission の合流先は「転送の予約」に限らず、digest と target の合う修理の所有も含める（今の挙動のまま）。理由: 修理は隔離の区間と、記録を転送の予約に置き換える区間が別で、その間は final が無く記録が修理のままである。転送の予約だけに絞ると、その間に来た同じ内容の install が自分の予約を作り、同じ内容を二重に転送する（S3 の「取得元から読むのは 1 回」が崩れる）。credit は容量を持つ転送の予約だけに与える（凍結した A1-2 のまま）。credit の対象は合流先の部分集合なので、「credit したのに合流しない」は起きない。
  - 13 章「同じ identity の合流」に、digest の違う予約が並んでも合う予約を全件から探すこと、組の確認の credit と同じ探索であることを書いた。
  - 足した test（どちらも digest の違う予約 A を、test が生存の file を持つ予約として guid の順の先頭か末尾に固定して置く。B は転送の途中で signal で止め、C は同じ identity の待ちの口の signal で観測する。guid の乱数に依らない）:
    - `D`AC4_OtherDigestReservation_JoinsTheMatchingTransfer_(OtherFirstInGuidOrder / OtherLastInGuidOrder): A（X・D1）→ B（X・D2）→ C（X・D2）。C は B に合流して予約を足さず（生きている予約は 2 件のまま）、`AlreadyInstalled` で、取得元の content を読まない。final は D2。
    - `D`AC3_JoinCredit_OtherDigestReservation_JoinsTheCreditedTransfer_(OtherFirstInGuidOrder / OtherLastInGuidOrder): 組の取得の形。予算 = installed + A の予約 + B の予約 + common + 索引の写し。組は B の credit で確認を通り、boot は B に合流して `AlreadyInstalled`、組は `Acquired`（`BudgetUnsatisfied` にならない）。
  - 赤の確認: 製品の 3 file を `37bd6550` に戻した code で 4 件を流し、total 4・passed 2・failed 2。赤は `OtherFirstInGuidOrder` の 2 件で、どちらも「同じ identity の待ちに届く前に終わった」（C が A だけを見て合流せず自分で取って終わった。組は待たずに終わった）。`OtherLastInGuidOrder` の 2 件は今の code でも緑（guid の順で B が先に見える）。compile error 0、強制停止なし。scratchpad の `run-p2-red`。
  - T1（修正の後）: `OneStarMaker\.Tests\.BuildContent\.Distribution` で total 844・passed 844・failed 0・skipped 0（前回の 840 に足した 4 件）。step `passed`・exit 0、compile error 0、強制停止なし（自然終了、約 23 分）。scratchpad の `run-p2-t1`。filter を Distribution に絞った理由: 変えた製品の code は admission の合流の探索と組の確認の credit の探索だけで、変わる挙動（同じ identity に digest の違う予約が並ぶ時の合流）を作る test は Distribution の namespace にしか無い。その外の install を通る test（`Editor/Build`・`Build/Units`・SampleGame の host と build の test）は、どれも同じ identity の install を同時に 2 つ走らせない（subagent の調査）。1 つの install の admission は、合う予約が無ければ前と同じ枝を通る。
  - 機械検査: `contract-audit` errors 0・warnings 0。編集した `.cs` は `#nullable enable` のまま。全 EditMode 回帰は流していない（新しい最終の head の全回帰ゲートで 1 回）。

## 7. Phase C

### 発見 C（構造・契約のレビュー、2026-12-11）

- 対象: implementation base `86dd4cb0`・head `175ec058` の完全 diff（製品 15 file、SampleGame の host 2 file、test、13 章、上位の計画 2 file）。引き継いだ commit `3b25c546`（head からの差分は HANDOFF だけ）。B・動作確認と別の新しい session で、独立レビューの所見は見ていない。テストは流していない（読むレビュー）。
- 機械検査: `contract-audit` を head で流し errors 0・warnings 0。新しい・編集した `.cs` の `#nullable enable`、`record` 不使用、Editor の code を Runtime に置かないこと、新しい asmdef の参照が無いことを確かめた。
- **阻害の指摘: なし。** I1〜I6・S1〜S6 を、§2.5 の A1-1〜A1-12 と code の対応で読み、不変条件を破る順序を作れなかった（予約の作成と公開は 1 つの区間、生存の file は区間の中で最初に作り最後に閉じる、片付けと `Clear` は guid の名前と生存だけで分ける、使用量は生きている staging を歩かず予約の bytes で数える、区間の中で lease を待たない（`TryAcquire` 系だけ）ので lease と transaction の順が逆の経路でも循環しない、rename の後の利用の記録は投げない）。§2.3 の AC の test の完全名は全て定義に在る（`TestName` の変種を含む）。
- **構造（アーキテクチャゲート）:** `ContentInstaller.cs` は 212 → 576 行（予想 約 320。500 行と 50% の警報を超える）。**分けない**と判断した: 増分は install の段（(0)(a)(b)(c)(b')）と修理の所有（A1-9）で、修理は install の (b') の枝として同じ `Plan`・同じ生存の file を転送の予約へ引き継ぐ 1 つの状態の遷移で、変更理由（1 回の install の段と予約の寿命）・寿命（1 回の install）・test（`ContentCacheConcurrencyTests`）が同じ。`ContentCacheStore.cs` 604 → 736・`.Sweep.cs` 608 → 723 は §3 の非分割の理由のまま（増分は予約の観測と隔離の区間の分割）。§3 との差: internal の包み `ContentInstallLeased` は `ContentTransportManifest.cs` でなく `ContentInstaller.cs` に置いた（使うのは installer と取得だけ。公開面は変わらない）、`ContentCacheStore.Units.cs` は変更なし（写しの確保が `MakeRoom` を通り、予約を数える使用量を共有する）。どちらも責務・依存を変えない。
- **確かめて違反でないとした物:** test の `ManualWaiting.Pause` の `Task.Wait(20 ms)` は signal の待ちの区切りで、偽の時計を進めず合否に時間が入らない（`Task.Delay`・`Thread.Sleep` の契約に当たらない）。公開の段が取消を見ない変更（§6）は 13 章の取消の契約と既存の test に合わせた物で、A1-11 の「結果の意味を変えない」に従う。
- **後続の入力（違反の根拠を持たない。現スライスを広げない）:**
  1. 失敗・取消の後片付け（`ContentStagingReservation.Abandon`）は lock の外で、記録を消してから生存の file を閉じるので、その間（記録の削除から close までの短い間）に別の process の admission・`Inspect` が「生きていて記録が欠落」と読み、新しい予約が `UsageUnknown` で失敗し、`Reservations` に bytes の無い行が一瞬出うる。失敗した install の後の一時的な失敗で、I3・I6 は保たれる。直すなら最後の記録の削除と close を短い区間に入れる。所有: S4-4b-10（同時の取得の失敗の扱い）。
  2. `JudgeLeasedAsync` は `Directory.Exists` の後に読みの lease を取るので、その間に別の process が entry を消すと、判定が「判定できない」になり、再利用は admission からやり直さずに `InstallConflict`、到着点は読めない cache の失敗になりうる（lock の外に出したことで生じた短い窓。安全側の失敗）。直すなら lease の後に在否を見直して不在を null にする。所有: S4-4b-10。
  3. 公開の段で final が現れた後の再利用・修理の経路（`TransferAndPublish` の `FinalExists` の枝）は `CancellationToken.None` で、そこで修理の所有の合流や削除の lease の競合の合流（`WaitForReleaseAsync`、上限なし）に入ると、呼び手の取消でも止まらない。final が現れるのは digest の違う同じ名前の取得か古い版の process の時だけで、さらに修理の合流が要る稀な経路。13 章「同じ identity の合流」の「呼び手の取消で待つ」はこの経路では成り立たない（Phase D の harvest で例外として書く）。止める形は S4-4b-10。
  4. 同じ枝から修理へ進む時は `plan.Renew` を通らず、捨てた予約と同じ guid で修理の所有を作る（installer の「やり直す時は新しい guid」の意図と違う）。捨てた staging の削除が失敗して残った時だけ、その残りが生きている予約の directory になり転送が失敗しうる。古い版の process が前提の経路なので §1 の対象外。修理の経路を触る時に `Renew` を通す。
- 独立レビューとの突き合わせ: 未実施（独立レビューの記録の後）。

### 発見 C（修正差分の確認、2026-12-11）

- 対象: `175ec058..491fbe6a` の HANDOFF を除く差分（`ContentInstaller.cs` 1 行と注記、`ContentOriginGuard.cs` の注記だけ、`ContentCacheConcurrencyTests.Failures.cs` の test 2 件、13 章 2 段落）。引き継いだ commit `491fbe6a`。前の発見 C・B と別の新しい session で、独立レビューの修正差分の確認の所見は見ていない。テストは流していない（読むレビュー）。
- 機械検査: `contract-audit` を `491fbe6a` で流し errors 0・warnings 0。
- **§8 の指摘 1: 閉じた。** 公開の lease が拒まれた時の待ちは `PauseAsync(cancellationToken)`（呼び手の token）になった。製品の待ち（`Task.Delay(interval, token)`）も test の偽の時計の待ちも、取消を `OperationCanceledException` で返し、待ちの前に来ていた取消も最初の `PauseAsync` で投げる。それは `TransferAndPublish` の `catch (OperationCanceledException) when (!published)` で `CleanupAfterFailure`（staging・記録を消してから生存の file を閉じる）を通り、`ContentAcquisition` の `when (token.IsCancellationRequested)` の枝で `Canceled` になる。lease を取らずに待つので、取消で捨てる lease は無い。A1-1 (c)「lock の外で A1-3 の上限まで取消を見て待ち」、AC6 の取消、I6 に合う。足した 2 件は、取消を見ない実装なら偽の時計の上限で `Busy` になり赤（B の赤の確認と符合する）、test の名前は §2.3 の AC6 の行と一致する。
- **阻害の指摘: なし。** 取消を見る点は、実際に待ちへ入る時（`waiter` が `Expired` でない時）だけに足された。待たずに公開できた時、公開の区間、final が現れた時の再利用は今どおり取消を見ないので、13 章の「最後の点の後の取消は `Acquired`」とその既存の test には届かない。Distribution 以外の test で削除の lease を持つ物（`Editor/Build/Units`・`ContentUnits`・SampleGame の build の test）は lease の有無を確かめて直ぐ返す probe で、公開の段の待ちの間に取り消す case は無いと読んだ（B の T1 の範囲の理由と同じ）。13 章の「公開の lease」「取消」の例外の書き方は code と一致する。
- 後続の入力: 新しい物は無い。§7 の発見 C の後続の入力の 3（final が現れた後の再利用・修理の経路の `CancellationToken.None`）は、この修正の範囲の外のまま残る。
- 判定 C への注記（patch の run の再利用の点検の材料。判断は判定 C）: `D` の製品の file は `ContentInstaller.cs`（公開の待ちの 1 行）と `ContentOriginGuard.cs`（注記だけ。code は同じ）、test の側は `ContentCacheConcurrencyTests.Failures.cs`（新しい test method の追加だけ。削除の行 0）。

### 判定 C の準備（2026-12-11）

- 担当・独立性: 判定 C の判断担当（準備）。B・動作確認・発見 C・独立レビューと別の新しい session（Anthropic、Claude Opus 5.5。発見 C・B と同じ系列で、共通の盲点がありうる）。入力は §0〜§8 と GO 候補 head `491fbe6a` の code・test。引き継いだ commit `454b7b36`（`491fbe6a` からの差分は HANDOFF だけ）と PR の状態ブロックを照合した。Unity の run はしていない。製品の code と test は変えていない。
- 実行指示書: repo の外に固定した（evidence stage・local、task `s4-3c-5`、66 file。別 process の fetch（status passed）で `MANIFEST.sha256` の 65 件の hash の一致を確かめた）。取得案内は repo の外の取得案内の置き場の `evidence-guides/s4-3c-5/s43c5-judge-prep-guide.md`。中身:
  - 限定 run: §2.3 の後の AC の test の完全名の一覧（展開して 90 件、`expected-names.txt`）を全て含む 1 本の filter（`limited-filter.txt`。`ContentCacheConcurrencyTests` の AC の接頭辞、`ContentStagingReservationTests`、SampleGame の 2 class の `AC10_`）。filter が 90 件の名前の全てに当たることを確かめた。
  - 誤った実装の patch: §2.7 の表の 52 行（表の行を数えた値）を 1 行 1 patch（`P01`〜`P52`、表の行の順）。各 patch は言明の誤りを 1 つだけ製品の code に入れ、`誤った実装 Pnn:` の注記を持つ。言明に「または」が在る行は、どちらを入れたかを注記に書いた。patch ごとの当てる file・名指しの test（§2.7 の右の列の AC の test）・限定 filter（その AC の test に絞る）は `patch-table.md` と `patch-runs.json`。52 本とも `491fbe6a` の tree（working tree と index）と `454b7b36` の worktree に `git apply --check` で当たる。当てる file は製品の Distribution の 10 file、`RevisionProcessLease.cs`、SampleGame の host の 2 file で、test は変えない。
  - patch の run: `run-patches.ps1` が 1 run に 1 本を当て、限定 filter で `watch-unity-run.ps1` を 1 回流し、外して tree が `491fbe6a` と同じ（`docs/handoff` を除く）ことを確かめる。偽の見張りで当てる・外す・filter の受け渡しを確かめた（3 本）。
  - T3（AC14）: 動作確認の driver と probe（同じ bytes、`491fbe6a` に当たる）を §5 の経路のまま使う。driver の変更は基盤の module を読む checkout を引数にしたことだけ（差分を同じ置き場に入れた）。B と後の短い process は、同じ checkout の 2 つ目の batch が起動しなければ Warm が作る `unity/` の写しから起こす（driver が選ぶ）。
- 判定必須のうち未実行: 全部（限定 run、patch の run 52、T3）。実行担当が流す。

### 判定 C の実行（2026-12-11）

- 担当・独立性: 判定 C の実行担当。B・動作確認・発見 C・独立レビュー・判定 C の準備と別の新しい session（Anthropic、Claude Opus 5.5）。引き継いだ commit `654c53e4`（`491fbe6a` からの差分は HANDOFF だけ）と PR の状態ブロックを照合した。実行指示書は取得案内で fetch（status passed）し、`MANIFEST.sha256` の全件の一致を確かめた。合否と GO / NO-GO は書かない（判断担当）。製品の code と test は変えていない。
- 対象 head: `491fbe6a`（worktree の HEAD `654c53e4`、`docs/handoff` を除く tree が同じ）。順は指示書のとおり限定 run → T3 → patch の run。Unity の run は重ねていない。
- 限定 run（1 run）: 見張りの終了コード 0、runner は自然終了（強制の停止なし）。
- T3（AC14、RunId `c-t3-1`、1 回の呼び出し）: driver の終了コード 0、5 case（Prep・Warm・Normal・Death・Cleanup）とも基盤の `base` は ok。同じ checkout の 2 つ目の batch は起動せず（Unity の「同じ project が開いている」）、driver は B と後の短い process を Warm の写しから起こした（指示書の想定の経路）。run の root は evidence の置き場へ写した。
- patch の run（52 本、各 1 回）: 見張りの終了コードは 52 本とも 0。`run-patches.ps1` は 3 回、patch を外した後の tracked の `M` で止まった（P04・P07・P16 の後）。3 回とも内容は `491fbe6a` と同じ（差分 0、blob の hash が一致）で index の stat だけが合わず、その file を HEAD から書き戻して（bytes は同じ）残りを `-Only` で続けた。止まった patch は流し直していない。P44 は XML の完成の後に見張りが既知の終了 stall の停止規則で Unity を止めた（`stall-note.json` は置き場に在る）。
- 既知の失敗の生の観測: compile error 0、Inconclusive 0、content build の `Directory.Move` の access denied は log に無い。
- 生の結果の所在: 取得案内の置き場の `evidence-guides/s4-3c-5/s43c5-judge-run-location.md`。実行の記録（コマンド、時刻、終了コード、止まった点と処置）はその directory の `executor-notes.md`。

### 判定 C の判断（2026-12-11）

- 担当・独立性: 判定 C の判断担当（判断）。B・動作確認・発見 C・独立レビュー・判定 C の準備・実行と別の新しい session（Anthropic、Claude Opus 5.5。準備・実行・発見 C・B と同じ系列で、共通の盲点がありうる）。引き継いだ commit `76837145`（`491fbe6a` からの差分は HANDOFF だけ）を HEAD と照合した。Unity の run はしていない。製品の code と test は変えていない。
- 入力の照合: 実行指示書は実行担当が fetch した写しの `MANIFEST.sha256` 65 件を自分で照合して一致。生の結果は実行担当の置き場を読み、evidence bundle に固定した（§0）。
- **結論: NO-GO（B へ戻す）。** 誤った実装の patch の run で、名指しの test が赤にならない patch が 4 本在る（`flow.md`「名指しの test が赤にならない patch が在る受け入れ条件は、守られていない」）。どれも製品の欠陥の観測ではなく、§2.7 の答え分けを AC の test が実現していない欠陥である。加えて 1 本は patch の側の誤りで、次の判定 C で patch を書き直して流す。
- **限定 run（1 run）: 条件を満たす。** step `passed`・exit 0、自然終了、compile error 0。XML の test-case は 90 件で、`expected-names.txt` の 90 件（§2.7 の後の一覧を展開した数と一致することを数え直した）と過不足なく一致し、全て `Passed`、root `Passed`。AC12 の 2 件は別名 `8.3` で作れている（出力）。
- **T3（AC14、RunId `c-t3-1`、head `491fbe6a`、B 以外の実行担当）: §5 の観測と合否を満たす。** 正常の case: A が読みの前で待つ間（印 18:20:49Z〜signal 18:22:37Z）に B が動き（18:22:33Z）、`Inspect` は `Ok` で `Reservations` に A の予約 1 件（spring-full の同じ revision、7,040,099 bytes、`isLive` 真）、合成の content の install は `Installed`、`Evict(10 GiB)` は `Ok` で A の staging は `DeferredBusy`（消えない）。A は `Installed`。最後の片付けの後の `Inspect` は `Reservations` 空・`ReservedBytes` 0、staging は空。死の case: B の `Inspect` に A の予約（生きている）、片付けの前後とも A の 3 つの物が残り `DeferredBusy`。driver が A を `Stop-Process -Force` で終わらせ CIM で終了を確かめた後、次の短い process の片付けで同じ guid が `Deleted`、`Reservations` 空・staging 空、同じ identity の install が `Installed`。生存の判定が「判定できない」になった観測は無い（§5 の前提は別の process で成り立った）。B を同じ checkout から起こせない時の写しからの起動は §5 の移し方（動作確認で成り立った形）のまま。
- **patch の run（52 本）:** 52 本とも当たり（`applied` 真）、compile error 0、XML 在り、1 本 1 回。名指しの test（`patch-table.md`。`*` の行は変種のどれか）が赤になったのは 47 本で、失敗の message はどれも言明の誤りを指す assert（例: P04 は上限 0 の `Inspect` が `Busy`、P14 は合流した側の全 hash が 0 回、P17 は既定の上限が 30 秒）で、timeout・compile・基盤の失敗で赤になった物は無い（P44・P49 の AC13ii は 180 秒の timeout で、言明の誤り（修理の所有者が無い、読みの lease を持ったまま待つ）で A が進まない帰結として読む。P44 は XML の完成の後の既知の終了 stall で止めた run で、`stopConfirmed`・`runnerExitedAfterStop` 真、XML で読む）。P04・P07・P16 の後の `M` は index の stat だけで内容は `491fbe6a` と同じ（実行の記録の hash の照合）で、次の patch の run の入力を変えていない。
- **阻害の指摘（AC の test の答え分けの欠落。違反根拠は §2.7 の該当行と `flow.md` の patch の規則。どの run も名指しの test を含む AC の filter の全 test が `Passed`）:**
  1. **P11（§2.7 の 11 行目「公開の段で final の存在を確かめずに rename する」→ AC4）:** AC4 の 3 件とも `Passed`。AC4 の順序では B は admission で A の予約に合流し、再開した admission で final を見て (b') へ行くので、公開の段の final の確認（A1-1 (c)）に届かない。I4 が崩しうる経路に挙げる「lock の外の install が、admission の時には無かった final を公開の時に見つける順序」を AC4 の test が作っていない。
  2. **P23（23 行目「公開の後の観測が取消を見て、成功した公開を `Canceled` にし lease を捨てる」→ AC9 の取消の小項目と AC6 の取消）:** AC6・AC9 の 18 件とも `Passed`。名指しの 2 件は公開の前に取り消す順序なので、公開の後に取消が来た時の `Finish` に届かない。I5 が挙げる「公開の後の観測（`Finish` の `Inspect`）の取消で結果が `Canceled` になり、lease が捨てられる経路」を作る test が無い。
  3. **P28（28 行目「隔離の判定のやり直しを lock の中で行う、または修理の `DeferredBusy` を失敗にする」→ AC13 の並んだ修理。patch は前者）:** AC13 の 11 件とも `Passed`。(i)(ii) は A をやり直しの全 hash で止めるが、その間に lock を取る観測（上限 0 の `Inspect` など）が無いので、lock を握ったままの全 hash を見分けない（S1 の「隔離の判定をやり直している間」）。
  4. **P46（46 行目「隔離の rename・利用の行の削除・物理の削除を別の区間に分ける」→ AC13 (i)）:** AC13 の 11 件とも `Passed`。patch は rename と物理の削除を 1 つ目の区間、利用の行の削除を 2 つ目の区間に分け、隔離の区間の口は 1 つ目の区間の中に在る。口で止めた間の上限 0 の `Inspect` が `Busy` になることは「口の点が区間の中に在る」ことしか示さず、3 つの操作が同じ区間に在ることを示さない。
- **patch の側の誤り（B へは戻さない）:** **P26**（26 行目「lease の key・予約の生存が path の別名で効かない」→ AC12）は `RevisionProcessLease` の identity の key だけを外した。AC12 は 1 つの process の中の 2 つの store なので、process の中の gate（`ContentRevisionGate.SameRevisionOrPath`、identity または path が同じなら衝突）が別名でも衝突させ、patch は言明の誤りを作れていない（AC12 の 2 件は `Passed`）。次の判定 C の準備で、言明を変えずに process の中の判定も path だけにする patch に書き直して流す（`TryNormalize` が 8.3 の名前を長い名前に展開して path でも衝突する場合は、言明が 1 つの process の中で成り立たないので、新しい事実の分類で扱う）。
- **B への差し戻しの分類: B 適応。** 4 件とも、§2.7 が凍結した「誤った実装 → 赤にする AC」を AC の test が実現していない欠陥で、直すのは AC の test（AC4・AC6 か AC9・AC13 の変種を足す。観測に要る internal の口は A1-10 の範囲で足す）。崩しうる経路はどれも §2.2 に既に挙げてあり、凍結条件・受け入れ境界・公開面を変えない。test を足す中で製品の欠陥が見つかれば、同じ規則で B が直す。AC の範囲の中で赤にできない行が在れば、新しい事実の分類で Phase A へ戻す。
- **後続の入力（違反根拠なし）:** P07 は「または」の後者（0 bytes と数える）を入れ、`Sweep` の 2 件だけが赤（`Clear` の変種は緑）。P06 は AC5 の死んだ予約の 2 件が赤で、名指しの AC6 の 7 件は緑。どちらも行としては赤で、判定を変えない。
- **判定必須のうち未実行: なし。** 未確認: なし。
- **次の判定 C の取り直しの見込み（決めるのは次の判断担当）:** 限定 run は取り直す（test の file が `D` に入る）。P11・P23・P28・P46 は足した test を名指して流し直し、P26 は書き直した patch を新規に流す。他の 47 本は `flow.md` の 4 点検と手順 4（足した test・口が製品の file に入るなら、その経路）で決める。T3 は、変更が test と internal の観測の口だけなら install・片付けの経路に届かないと説明できる見込み。説明できなければ取り直す。
- 生の結果の評価の詳細（patch ごとの名指しの test の結果と message）は repo の外の `osm-lock-evidence/c-judge-decision.md`（所見を含むので証拠の監査には渡さない）。

### 発見 C（判定 C の差し戻しの修正差分の確認、2026-12-11）

- 対象: `491fbe6a..37bd6550` の HANDOFF を除く差分（`ContentCacheStore.Sweep.cs` の test の口 1 つ、`ContentCacheConcurrencyTests.cs` と `.Failures.cs` の test 5 件の追加）。引き継いだ commit `37bd6550`（implementation head と同じ）。B・前の発見 C・判定 C と別の新しい session（Anthropic、Claude Opus 5.5。B・判定 C と同じ系列で、共通の盲点がありうる）で、独立レビューの所見は見ていない。テストは流していない（読むレビュー）。
- 機械検査: `contract-audit` を `37bd6550` で流し errors 0・warnings 0。編集した 3 file は `#nullable enable` のまま。足した test に `Task.Delay`・`Thread.Sleep` は無い（止める所は `SemaphoreSlim` の signal の待ち）。
- **阻害の指摘: なし。** 足した test が §2.7 の 4 行の誤りを答え分けるかを、製品の code の経路で読んだ:
  - 11 行目（公開の段で final を確かめずに rename）: `AC4_FinalAppearsBeforeThePublication_IsNotReplaced` の A は admission を済ませて content の読みで止まり、digest の違う B は A の予約に合流せず（A1-1 (a)）final を公開する。A の final は公開の段（`ContentInstaller.Publish` の `FinalExists`）でだけ見つかり、`ReuseAsync` の判定は digest の不一致で `IdentityCollision` → `InstallConflict`（intent が要求でも修理に進まない）。final を確かめない rename は既存の final へ移せず失敗するか、置き換えて receipt の digest が A になるので、どちらでも赤。
  - 23 行目（公開の後の観測が取消を見る）: `AC6_CancelAfterThePublication_IsAcquiredAndKeepsTheLease` と `AC9_CancelAfterTheLastPublication_IsAcquiredAndKeepsEveryLease` は、rename・利用の記録の後の `RecordDeleting` の口（`Publish` の区間の中）で取り消す。公開の後の `Finish` などが token を見る実装は `Canceled` になり、結果の状態、保持、`DeferredBusy` の assert で赤。単位の組は最後の単位の公開で取り消すので、組の最後の処理が token を見る誤りに届く。
  - 28 行目（隔離の判定のやり直しを lock の中）: `AC13_RepairRejudgementHash_IsOutsideTheLock` は `QuarantineLeaseAcquired`（`RepairAsync` で削除の lease を取った後）の後の final の全 hash だけで止め、上限 0 の `Inspect` を呼ぶ。lock の中で全 hash する実装は `Busy` で赤。
  - 46 行目（隔離の 3 つの操作を別の区間に分ける）: `AC13_QuarantineRenameDeletionAndUsageRow_AreOneSection` は入る口と出る口の区間の番号と `ContentCacheLock.Sections` を照らし、入る時に entry と利用の行が在り、出る前に entry・tombstone・利用の行が無いことを見る。どれかの操作を別の区間で前に行えば入る時の状態、後で行えば出る前の状態、間で行えば区間の数で赤になるので、口を区間の中のどこに置いた実装でも分けたことを見分ける。
- **口の追加は A1-10 の範囲:** `ContentCacheStore.QuarantineSectionLeaving` は `QuarantineSectionEntered` と同じ形の internal の test の観測の口で、製品は設定せず、`QuarantineHeldUnsafe` の成功の経路の中で `?.Invoke` するだけ（製品の挙動を変えない）。A1-10 の「隔離の区間の中の口（AC13 (i)）」と、判定 C の差し戻しの分類（観測に要る internal の口は A1-10 の範囲で足す）に合う。
- §2.3 の test の完全名の一覧に、足した 5 件の名前が実の名前と一致して在る。
- 後続の入力: 新しい物は無い。
- 判定 C への注記（取り直しの点検の材料。判断は判定 C）: `491fbe6a` から `37bd6550` の `D` は `ContentCacheStore.Sweep.cs`（製品の file。test の口の宣言と、隔離の区間の最後の 1 行の `?.Invoke` の追加だけ）、`ContentCacheConcurrencyTests.cs` と `.Failures.cs`（新しい test method の追加と `using UnityEngine;` だけ。削除の行 0。既存の method・SetUp・TearDown・helper の中の行は無い）。

### 判定 C の準備（取り直し、2026-12-11）

- 担当・独立性: 判定 C の判断担当（準備。取り直し）。B・動作確認・発見 C・独立レビュー・前の判定 C の準備・実行・判断と別の新しい session（Anthropic、Claude Opus 5.5。B・発見 C・前の判定 C と同じ系列で、共通の盲点がありうる）。引き継いだ commit `c6b8e934`（`37bd6550` からの差分は HANDOFF だけ）と PR の状態ブロックを照合した。test の Unity の run はしていない。製品の code と test は変えていない。
- 新しい head `37bd6550`。元の head（全 run を取った head）は `491fbe6a`。`D` = `git diff --name-only 491fbe6a 37bd6550 -- . ':!docs'` = `ContentCacheStore.Sweep.cs`（製品。test の観測の口 `QuarantineSectionLeaving` の宣言と、`QuarantineHeldUnsafe` の成功の経路の最後の `?.Invoke` の 7 行の追加だけ）、`ContentCacheConcurrencyTests.cs`・`.Failures.cs`（test。削除 0）。
- **限定 run: 取り直す**（`D` が空でない）。期待する名前は前の 90 件に足した 5 件を加えた 95 件。前の filter が 95 件の全てに当たることを確かめ、同じ filter を使う。
- **T3（AC14）: 再利用**（run `c-t3-1`、head `491fbe6a`）。入力・条件に届かない理由: `D` の製品の変更は、口が設定された時だけ呼ぶ internal の property（store ごと、既定 null）で、設定するのは足した test `AC13_QuarantineRenameDeletionAndUsageRow_AreOneSection` だけ（`grep` で確かめた）。T3 の probe・driver は設定せず、T3 の経路（install・`Inspect`・`Evict`・片付け）は隔離に入らないので、null の呼び出しにも届かない。driver・probe の patch・基盤（`tools/Harness/`）・`Packages/`・`ProjectSettings/` は `D` に無い。
- **patch の run: 取り直し 28 本 + 新規 1 本、再利用 23 本。** 4 点検と手順 4 の結果:
  - 点検 1（点1）: `Sweep.cs` を当てる P01・P02・P05・P06・P08・P41・P46。7 本とも同じ bytes が `37bd6550` に `git apply --check` で当たるので、同じ bytes のまま流す（当て直しは無い）。
  - 点検 2: 名指しの test を定義する 2 file が `D` に在る。差分は既存の method の間への新しい test method 5 件の追加と、`.Failures.cs` の先頭の `using UnityEngine;` だけで、削除 0、既存の method・SetUp・TearDown・field・helper の中の行は無い。`using` は既存の名前の解決を変えない（同じ名前の型が別の `using` からも入れば曖昧で compile error になり、黙って変わらない。B の T1 は compile error 0）。よって既存の名指しの test は変わっていない。どの patch も取り直しにならない。
  - 点検 3: 名指しの test の入力（基底、SetUp を持つ型、共有の helper・fixture、`ContentCacheWaitingFixture.cs`、test の asmdef、runner とその入力）は `D` に無い（test の 2 file の変更は点検 2 のとおり新しい method だけ）。
  - 点検 4（点4）: 前の判定 C の阻害の指摘 1〜4 は AC4・AC6・AC9・AC13 を違反根拠に挙げた。その行の patch 全部（P06・P09〜P15・P20〜P23・P27・P28・P32〜P34・P44〜P49）。
  - 足した物（足）: P11・P23・P28・P46 は名指しの test に足した test を加えた（P11 に `AC4_FinalAppearsBeforeThePublication_IsNotReplaced`、P23 に `AC6_CancelAfterThePublication_IsAcquiredAndKeepsTheLease`・`AC9_CancelAfterTheLastPublication_IsAcquiredAndKeepsEveryLease`、P28 に `AC13_RepairRejudgementHash_IsOutsideTheLock`、P46 に `AC13_QuarantineRenameDeletionAndUsageRow_AreOneSection`）。限定 filter は前のままで足した test に当たる。
  - 新規（新）: P26 は patch の側の誤り（前の判定 C の判断）なので、言明（lease の key が path の別名で効かない）を変えずに、`RevisionProcessLease` の key を path だけにすることに加えて、process の中の台帳の判定（`ContentRevisionGate.SameRevisionOrPath`）も path だけにする patch に書き直した。前の判断の条件（`TryNormalize` が 8.3 を展開すれば新しい事実）を確かめた: Unity 同梱の Mono で `Path.GetFullPath` は 8.3 の短い名前を展開しない（既定と `unityjit-win32` の corlib の両方。小さな program で確かめ、指示書の bundle に入れた）。よって言明は 1 つの process の中で成り立つ見込みで、新しい事実の分類は要らない。
  - 手順 4（再）: `D` に製品の file が在る。4 点検を満たした 23 本は、どれも限定 filter の test が口を設定しないので、誤りから assert までの経路で変更は null の呼び出し（何もしない）にしかならず、届かないと言える。再利用する。
- 扱いの表（理由の記号は上の項目。名指しの test は前の `patch-table.md` に足した test を加えた物。再利用の run は前の evidence bundle のまま参照する。同じ表を理由の全文つきで指示書の `reuse-table.md` に入れた）:

| patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| P01 | AC3 | `AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder(False)` | `37bd6550` | 取り直し | 点1 |
| P02 | AC3 | `AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder(False)` | `37bd6550` | 取り直し | 点1 |
| P03 | AC3 | `AC3_UnitSetCheck_CountsTheReservation` | `491fbe6a` | 再利用 | 再 |
| P04 | AC1 | `AC1_ObserversAndOtherInstallsProceedWhileAnInstallReadsOrHashes(TransportRead)` | `491fbe6a` | 再利用 | 再 |
| P05 | AC5・AC7・AC1 | `AC5_StagingIsKeptOrRemovedByLiveness(Live,*,*)`、`AC7_VerifiedStagingSurvivesClearAndSweep_AndPublishes`、`AC1_ObserversAndOtherInstallsProceedWhileAnInstallReadsOrHashes(*)` | `37bd6550` | 取り直し | 点1 |
| P06 | AC5・AC6 | `AC5_StagingIsKeptOrRemovedByLiveness(Dead,Valid,*)`、`AC6_FailureAtEachCut_LeavesNoReservation(*)` | `37bd6550` | 取り直し | 点1・点4 |
| P07 | AC5 | `AC5_StagingIsKeptOrRemovedByLiveness(Live,Missing,*)`、`AC5_StagingIsKeptOrRemovedByLiveness(Live,Corrupt,*)`、`ContentStagingReservationTests.LiveReservationWithoutReadableRecord_MakesUsageUnknown` | `491fbe6a` | 再利用 | 再 |
| P08 | AC5・AC12 | `AC12_LiveReservationThroughTheLongName_SurvivesTheSweepThroughTheAlias`、`AC5_StagingIsKeptOrRemovedByLiveness(*)` | `37bd6550` | 取り直し | 点1 |
| P09 | AC6 | `AC6_FailureAtEachCut_LeavesNoReservation(*)` | `37bd6550` | 取り直し | 点4 |
| P10 | AC6 | `AC6_FailureAtEachCut_LeavesNoReservation(RecordWrite)` | `37bd6550` | 取り直し | 点4 |
| P11 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(*)`、`AC4_FinalAppearsBeforeThePublication_IsNotReplaced` | `37bd6550` | 取り直し | 点4・足 |
| P12 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(*)` | `37bd6550` | 取り直し | 点4 |
| P13 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(Publishes)` | `37bd6550` | 取り直し | 点4 |
| P14 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(Publishes)` | `37bd6550` | 取り直し | 点4 |
| P15 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(SourceFails)`、`AC4_SameRevision_SecondJoinsTheFirst(Dies)` | `37bd6550` | 取り直し | 点4 |
| P16 | AC2 | `AC2b_WaitsUntilTheHolderCloses`、`AC2c_LimitReached_IsBusy`、`AC2d_CancelWhileWaitingForTheLock_IsCanceledNotBusy` | `491fbe6a` | 再利用 | 再 |
| P17 | AC2 | `AC2g_ProductDefaultLimit_IsTenSeconds` | `491fbe6a` | 再利用 | 再 |
| P18 | AC8 | `AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Reuse)`、`AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Arrival)`、`AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Validate)` | `491fbe6a` | 再利用 | 再 |
| P19 | AC8 | `AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Reuse)`、`AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Arrival)` | `491fbe6a` | 再利用 | 再 |
| P20 | AC9 | `AC9a_FirstUnitAcquiredNewly_IsLeasedWhileTheSecondPreReads` | `37bd6550` | 取り直し | 点4 |
| P21 | AC9 | `AC9b_FirstUnitAlreadyInstalled_IsLeasedWhileTheSecondPreReads` | `37bd6550` | 取り直し | 点4 |
| P22 | AC9 | `AC9_SecondUnitDoesNotSucceed_ReturnsEveryLease(Fails)`、`AC9_SecondUnitDoesNotSucceed_ReturnsEveryLease(Canceled)` | `37bd6550` | 取り直し | 点4 |
| P23 | AC9・AC6 | `AC9_SecondUnitDoesNotSucceed_ReturnsEveryLease(Canceled)`、`AC6_FailureAtEachCut_LeavesNoReservation(Cancel)`、`AC6_CancelAfterThePublication_IsAcquiredAndKeepsTheLease`、`AC9_CancelAfterTheLastPublication_IsAcquiredAndKeepsEveryLease` | `37bd6550` | 取り直し | 点4・足 |
| P24 | AC10 | `ContentAcquireLauncherTests.AC10_AcquiredEntryHeldUntilTheSelectionIsDeclared_(Written/RecordUnreadable/Throws)`、`ContentUnitAcquireStepTests.AC10_UnitSetHeldUntilTheSelectionIsDeclared_(Written/RecordUnreadable/Throws)` | `491fbe6a` | 再利用 | 再 |
| P25 | AC10 | `ContentAcquireLauncherTests.AC10_FailedAcquisition_HoldsNothingAndDoesNotRedeclare` | `491fbe6a` | 再利用 | 再 |
| P26 | AC12 | `AC12_ReadLeaseThroughTheLongName_ProtectsAgainstEvictionThroughTheAlias` | `37bd6550` | 新規 | 新 |
| P27 | AC13 | `AC13_VerifyHashingTheSecondEntry_LetsOthersProceed` | `37bd6550` | 取り直し | 点4 |
| P28 | AC13 | `AC13i_ArrivalDuringTheRepair_JoinsTheRepairOwner`、`AC13ii_RepairWaitsForTheArrivalLease_ThenTheArrivalJoins`、`AC13_RepairRejudgementHash_IsOutsideTheLock` | `37bd6550` | 取り直し | 点4・足 |
| P29 | AC11 | `AC11_InspectDuringTheTransfer_ShowsTheReservationButNotTheEntry` | `491fbe6a` | 再利用 | 再 |
| P30 | AC7 | `AC7_VerifiedStagingSurvivesClearAndSweep_AndPublishes` | `491fbe6a` | 再利用 | 再 |
| P31 | AC7 | `AC7_StagingRewrittenBeforeTheHash_IsNotPublished` | `491fbe6a` | 再利用 | 再 |
| P32 | AC6 | `AC6_PublishLeaseRejectedUntilTheLimit_IsBusyAndNotPublished`、`AC6_PublishLeaseRejected_WaitsAndPublishesTheSameStaging` | `37bd6550` | 取り直し | 点4 |
| P33 | AC6 | `AC6_PublishLeaseRejected_WaitsAndPublishesTheSameStaging` | `37bd6550` | 取り直し | 点4 |
| P34 | AC6・AC9 | `AC6_RecordDeletionFailsAfterRename_StaysInstalledWithTheLease` | `37bd6550` | 取り直し | 点4 |
| P35 | AC15 | `AC15_AdmissionHooksAreInsideOneSection` | `491fbe6a` | 再利用 | 再 |
| P36 | AC15 | `AC15_AdmissionHooksAreInsideOneSection` | `491fbe6a` | 再利用 | 再 |
| P37 | AC3 | `AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder(False)` | `491fbe6a` | 再利用 | 再 |
| P38 | AC3 | `AC3_BudgetExactlyFits_IsInstalled` | `491fbe6a` | 再利用 | 再 |
| P39 | AC3 | `AC3_LoweredBudget_KeepsTheReservation_AndCountsItForTheNextAdmission` | `491fbe6a` | 再利用 | 再 |
| P40 | AC3 | `AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder(True)` | `491fbe6a` | 再利用 | 再 |
| P41 | AC5 | `AC5_StagingIsKeptOrRemovedByLiveness(Live,Missing,*)`、`AC5_StagingIsKeptOrRemovedByLiveness(Live,Corrupt,*)` | `37bd6550` | 取り直し | 点1 |
| P42 | AC2 | `AC2d_CancelWhileWaitingForTheLock_IsCanceledNotBusy` | `491fbe6a` | 再利用 | 再 |
| P43 | AC10 | `ContentAcquireLauncherTests.AC10_AcquiredEntryHeldUntilTheSelectionIsDeclared_Throws`、`ContentUnitAcquireStepTests.AC10_UnitSetHeldUntilTheSelectionIsDeclared_Throws` | `491fbe6a` | 再利用 | 再 |
| P44 | AC13 | `AC13i_ArrivalDuringTheRepair_JoinsTheRepairOwner`、`AC13ii_RepairWaitsForTheArrivalLease_ThenTheArrivalJoins` | `37bd6550` | 取り直し | 点4 |
| P45 | AC13 | `AC13iii_LongLivedLease_RepairGivesUpAtTheLimit` | `37bd6550` | 取り直し | 点4 |
| P46 | AC13 | `AC13i_ArrivalDuringTheRepair_JoinsTheRepairOwner`、`AC13_QuarantineRenameDeletionAndUsageRow_AreOneSection` | `37bd6550` | 取り直し | 点1・点4・足 |
| P47 | AC13 | `AC13_RepairCapacity_FitsAfterQuarantine_IsRepairedWithoutEvictingOthers`、`AC13_RepairCapacity_DoesNotFit_IsBudgetUnsatisfiedAndNotesTheQuarantine` | `37bd6550` | 取り直し | 点4 |
| P48 | AC13 | `AC13_RepairRejudgementBranches(Valid)`、`AC13_RepairRejudgementBranches(IdentityCollision)`、`AC13_RepairRejudgementBranches(Undetermined)` | `37bd6550` | 取り直し | 点4 |
| P49 | AC13 | `AC13ii_RepairWaitsForTheArrivalLease_ThenTheArrivalJoins` | `37bd6550` | 取り直し | 点4 |
| P50 | AC3 | `AC3_JoinCredit_BudgetFits_JoinsTheTransferAndAcquires` | `491fbe6a` | 再利用 | 再 |
| P51 | AC15 | `AC15_AdmissionHooksAreInsideOneSection` | `491fbe6a` | 再利用 | 再 |
| P52 | AC15 | `AC15_AsyncDelegatesAreRejectedBeforeTheSection` | `491fbe6a` | 再利用 | 再 |

- 実行指示書（取り直し）: repo の外に固定した（evidence stage・local、task `s4-3c-5`、41 file。別 process の fetch（status passed）で `MANIFEST.sha256` の 40 件の hash の一致を確かめた）。取得案内は repo の外の取得案内の置き場の `evidence-guides/s4-3c-5/s43c5-judge-prep-2-guide.md`。中身は、限定 run の filter と期待する名前 95 件、取り直す 29 本の patch と `patch-runs.json`、`run-patches.ps1`（前の版から、対象の head と、tree の照合の前の `git update-index -q --refresh` だけを変えた。前の実行の 3 回の止まりの原因への対処）、`reuse-table.md`、P26 を作った script と前の P26。偽の見張りで P11・P26・P46 の当てる・外す・tree の照合を確かめた。
- 判定必須のうち未実行: 限定 run 1、patch の run 29。実行担当が流す。

### 判定 C の実行（取り直し、2026-12-11）

- 担当・独立性: 判定 C の実行担当（取り直し）。B・動作確認・発見 C・独立レビュー・前の判定 C の準備・実行・判断・判定 C の準備（取り直し）と別の新しい session（Anthropic、Claude Opus 5.5）。引き継いだ commit `b7605b2d`（`37bd6550` からの差分は HANDOFF だけ。`docs/handoff` を除く tree が同じことを確かめた）。実行指示書は取得案内で fetch（status passed）し、`MANIFEST.sha256` の 40 件の一致を確かめた。合否と GO / NO-GO は書かない（判断担当）。製品の code と test は変えていない。
- 対象 head: `37bd6550`。順は指示書のとおり限定 run → patch の run。Unity の run は重ねていない。T3 と再利用の 23 本は流していない（指示書 §3）。
- 限定 run（1 run）: 見張りの終了コード 0、runner は自然終了（強制の停止なし）。
- patch の run（29 本、各 1 回、1 回の呼び出し）: 見張りの終了コードは 29 本とも 0。`run-patches.ps1` は止まらず完走し、29 本とも当てて外した後の tree は `37bd6550` と同じ。P44 は XML の完成の後に見張りが既知の終了 stall の停止規則で Unity を止めた（`stall-note.json` は置き場に在る）。他の 28 本は自然終了。
- 既知の失敗の生の観測: compile error 0、Inconclusive 0、content build の `Directory.Move` の access denied は log に無い。
- 生の結果の所在: 取得案内の置き場の `evidence-guides/s4-3c-5/s43c5-judge-run-2-location.md`。実行の記録（コマンド、時刻、終了コード、止めた run）はその directory の `executor-notes.md`。

### 判定 C の判断（取り直し、2026-12-11）

- 担当・独立性: 判定 C の判断担当（判断。取り直し）。B・動作確認・発見 C・独立レビュー・前の判定 C の準備・実行・判断・判定 C の準備（取り直し）・実行（取り直し）と別の新しい session（Anthropic、Claude Opus 5.5。準備・実行・発見 C・B と同じ系列で、共通の盲点がありうる）。引き継いだ commit `5ecc4f95`（`37bd6550` からの差分は HANDOFF だけ）を HEAD と PR の状態ブロックに照合した。Unity の run はしていない。製品の code と test は変えていない。
- 入力の照合: 取り直しの実行指示書は実行担当が fetch した写しの `MANIFEST.sha256` 40 件を自分で照合して一致。patch 29 本の bytes の SHA-256 は `patch-runs.json` と実行の記録（`patch-runs.jsonl`）の両方と一致。生の結果は新しい evidence bundle に固定した（§0 の (1)）。
- **結論: GO。** 判定必須テスト（限定 run、patch の run 52 本、T3）が全て GO 候補 head `37bd6550` の証拠として揃い（再利用の 23 本と T3 は下の表の点検で head `491fbe6a` の run を使う）、§2.3・§2.7・§5 を満たす。
- **限定 run（1 run、head `37bd6550`）: 条件を満たす。** step `passed`・exit 0、自然終了、compile error 0。XML の test-case は 95 件で、`expected-names.txt` の 95 件（前の 90 件 + 判定 C の差し戻しで足した 5 件）と過不足なく一致し、全て `Passed`、root `Passed`。AC12 の 2 件は別名 `8.3` で作れている（出力）。
- **T3（AC14）: 再利用**（run `c-t3-1`、head `491fbe6a`。§7 の前の判定 C の判断で §5 の観測と合否を満たすと読んだ run）。準備（取り直し）の理由（`D` の製品の変更は既定 null の test の観測の口で、設定するのは足した test 1 件だけ。T3 の経路は隔離に入らない。driver・probe・基盤・`Packages/`・`ProjectSettings/` は `D` に無い）を、口の参照の検索と差分で自分でも確かめた。
- **patch の run（52 本）: 全ての patch で名指しの test が赤。** 取り直しの 29 本（head `37bd6550`）は全て当たり、外した後の tree は `37bd6550` と同じ、compile error 0、Inconclusive 0、1 本 1 回。失敗の message はどれも言明の誤りを指す assert（P44・P49 の AC13ii の 180 秒の timeout は、前の判断と同じく言明の誤りで A が進まない帰結として読む。P44 は AC13i も assert で赤。P44 は XML の完成の後の既知の終了 stall で止めた run で、`stopConfirmed`・`runnerExitedAfterStop` 真、XML で読む）。前の判定 C の阻害の指摘 4 件は閉じた: P11 は `AC4_FinalAppearsBeforeThePublication_IsNotReplaced`（`Expected: InstallConflict But was: IoFailure`）、P23 は `AC6_CancelAfterThePublication_IsAcquiredAndKeepsTheLease` と `AC9_CancelAfterTheLastPublication_IsAcquiredAndKeepsEveryLease`（`Expected: Acquired But was: Canceled`）、P28 は `AC13_RepairRejudgementHash_IsOutsideTheLock`（上限 0 の `Inspect` が lock を握られて失敗）、P46 は `AC13_QuarantineRenameDeletionAndUsageRow_AreOneSection`（出る口の回数 0）が赤。書き直した P26 は `AC12_ReadLeaseThroughTheLongName_ProtectsAgainstEvictionThroughTheAlias` が赤（8.3 の別名の store の `Evict` が、長い名前で取った読みの lease の entry を消した。`Directory.Exists` の assert）で、言明の誤りを 1 つの process の中で作れた（新しい事実の分類は要らない）。再利用の 23 本は、前の bundle の XML で名指しの test が赤であることを読み直した。
- **再利用の点検の確かめ（判断担当）:** `D` を取り直して準備（取り直し）の 3 file と同じ。再利用の 23 本が当てる file に `ContentCacheStore.Sweep.cs` は無い（点検 1）。test の 2 file の差分は新しい test method 5 件と `using UnityEngine;` だけで、既存の method・SetUp・helper の中の行は無い（点検 2・3。`using` の追加は既存の名前の解決を黙って変えない。限定 run で再利用の patch の名指しの test は head で全て `Passed`）。再利用の 23 本の AC（AC1・2・3・5・7・8・10・11・15）は前の阻害の指摘の AC4・6・9・13 に無い（点検 4）。手順 4 は準備（取り直し）の理由のとおり（口は既定 null で、限定 filter の test は再利用の patch の経路で設定しない）。扱いの表は準備（取り直し）の表のまま変えない。
- **阻害の指摘: なし。** 後続の入力（違反根拠なし）: 新しい物は無い（前の判断の P06・P07 の注記は同じ観測のまま。P06 は AC6 の 7 件が緑で AC5 の死んだ予約の 2 件が赤、P23 の AC9(Canceled)・AC6(Cancel) と P28・P46 の AC13i・ii は緑で、足した test が赤）。
- **判定必須のうち未実行: なし。** 未確認: なし。動作確認の `未実施`: なし。
- 生の結果の評価の詳細（patch ごとの名指しの test の結果と message）は repo の外の `osm-lock-evidence/c-judge-decision-2.md`（所見を含むので証拠の監査には渡さない）。


### 外部実装レビュー（Phase D の前、2026-12-11、対象 head `ae4f2c91` / implementation head `37bd6550`）

- 担当: owner が頼んだ外部の静的レビュー（PR #260 のコメント）。C・C' の代わりではない。
- **指摘 P2: 合流の探索と組の容量の credit が、digest の違う予約が並ぶ時に一致しない。** install の admission（`ContentInstaller.Admit`、`ContentInstaller.cs:214-217`）は `ContentStagingCensus.LiveFor`（`ContentStagingReservation.cs:110-111`。同じ identity の最初の 1 件を guid 順で返す）の 1 件の digest・target が合う時だけ合流する。組の確認の credit（`ContentCacheStore.JoinableTransfer`、`ContentCacheStore.cs:606-608`）は、identity・digest・target が全て合う生きている転送の予約を全件から探す。順序: A が X・D1 で転送を始めて止まる → B が X・D2 で始め、A と合流せず（A1-1 (a) の不一致の枝）転送の予約を作って止まる → guid 順で A が先に見える時、C が X・D2 を要求すると、組の確認は B の予約を credit するが、admission は A だけを見て B に合流せず 3 つ目の予約を作ろうとする。予算が A + B の分だけなら C は合流できるのに `BudgetUnsatisfied`、余裕があれば B と C が同じ内容を二重に転送する（S3 の「取得元から読むのは 1 回」、A1-2 の「credit した単位は合流する」の前提と食い違う）。最後の rename の排他は保たれ、二重公開・検証していない bytes の使用は起きない。
- 決定（owner、2026-12-11、会話の指示）: このスライスで直す。分類は B 適応（凍結した A1-1 (a) は「同じ identity の生きている予約を見て、digest と target が同じなら合流」と書き、複数在る時にどれを見るかを定めていない。admission の合流の探索を組の credit と同じ条件にするのは、契約・責務・公開 API を変えない）。修理の所有の調停（`ContentInstaller.cs:299`、`ContentCacheStore.cs:319` の `LiveFor`）は identity 全体で見る別の用途なので変えない。
- 他の所見（新しい阻害なし。後続・harvest の入力）: §6 の既知の取消の例外（final が在る時の再利用の合流は取消を見ない）、同じ identity の先読みの待ち、版の混じった process、別名の実機の未確認は harvest・後続へ残す。文脈の削減の試行は、最初の B の session の最大 context が基準とほぼ同じなので、文脈の問題が解けたとは結論しない。

### 発見 C（外部実装レビューの P2 の修正差分の確認、2026-12-11）

- 対象: `37bd6550..63a18541` の HANDOFF を除く差分（`ContentStagingReservation.cs` の `ContentStagingCensus.JoinableFor` の追加、`ContentInstaller.Admit` と `ContentCacheStore.JoinableTransfer` をそれへ置き換え、`ContentCacheConcurrencyTests.cs` の test 4 件と helper の引数 1 つ、13 章「同じ identity の合流」の段落）。引き継いだ commit `63a18541`（implementation head と同じ）。B・前の発見 C・判定 C と別の新しい session で、独立レビューの所見は見ていない。テストは流していない（読むレビュー）。
- 機械検査: `contract-audit` を `63a18541` で流し errors 0・warnings 0。
- **外部実装レビューの P2: 閉じた。** admission（`ContentInstaller.cs:215`）と組の確認の credit（`ContentCacheStore.cs:607`）が同じ `JoinableFor`（`Known`・contentSet・revision・digest・target の一致を guid の順で全件から探す）を、どちらも transaction の中で呼ぶ。credit は `transferOnly: true` で転送の予約だけ、admission は修理の所有も含むので、credit の対象は admission の合流先の部分集合である。credit の述語は前の `JoinableTransfer` の式と同じ（`IsTransfer` と 4 つの一致）で、組の確認の挙動は変わらない。admission の挙動が変わるのは、同じ identity の `Known` の予約が 2 件以上在って guid の順の最初が digest か target の違う物の時だけで、合う予約へ合流する（前は合流せず自分の予約を作った）。合う予約が無い時は前と同じ枝（final の確認 → 予約）を通る。
- **阻害の指摘: なし。** 合流が増える方向の変更だけなので、I1（合流した側は待った後に admission からやり直し、final を自分で全 hash する）・I3（予約を作らずに待つ）・I4（rename の排他と final の確認は変わらない）を崩す順序を作れなかった。合流先が digest の合う修理の所有の時は、所有の持ち主が転送へ移り公開するか所有を返すまで待ってからやり直すので、前に最初の 1 件として見えた時と同じ扱いになる（B の判断「admission は修理の所有にも合流する」は今の挙動のままで、A1-1 (a) の「修理の所有を含む」に合う）。修理の所有の調停（`RepairAsync`・`JudgeLeasedAsync` の `LiveFor`）は変わっていない（外部実装レビューの決定のとおり）。
- **足した test の答え分け:** 4 件とも、digest の違う予約を test が持つ生存の file の予約として guid `0…0`（先頭）か `f…f`（末尾）に置く。census は guid の `Ordinal` の順（`ContentStagingReservation.cs:247`）で、B の guid は乱数の小文字 16 進なので、先頭・末尾は乱数に依らず決まる。`OtherFirstInGuidOrder` は最初の 1 件だけを見る admission を赤にする（AC4 は C が待ちの口に入らず自分で取る、AC3 は boot が予約を足して `BudgetUnsatisfied`）。B の赤の確認（前の code で `OtherFirst` の 2 件が赤、`OtherLast` の 2 件が緑）と符合する。test の名前は §2.3 の AC3・AC4 の行と一致する。
- 後続の入力（違反根拠なし）: 13 章の新しい文「credit した単位は必ず合流する」は、credit した予約が admission の時にまだ生きている場合の話で、その前に先の取得が終わる・死ぬと合流せず、admission が予算を確かめ直す（A1-2）。13 章の「入るかの確認」の段落はこの確かめ直しを書いていない。Phase D の harvest で「credit した予約が admission の時に生きていれば必ず合流する」と読める形に直す。
- 判定 C への注記（patch の run の再利用の点検の材料。判断は判定 C）: `D`（`37bd6550..63a18541`、`docs` を除く）は `ContentCacheStore.cs`、`ContentInstaller.cs`、`ContentStagingReservation.cs`、`ContentCacheConcurrencyTests.cs` の 4 file。test の file の差分は新しい method 2 つ（4 case）の追加に加えて、既存の helper `FakeReservation` の引数の追加と本体の 1 行（`guid ??=`）の変更を含み（`--numstat` の削除 2）、点検 2 の読み方ではこの helper を使う test（`ContentCacheConcurrencyTests.cs` と `.Failures.cs`）が変わったと扱う。外部実装レビューの P2 の違反根拠は S3 と A1-2 で、点検 4 では AC3・AC4 の行に当たりうる。

### 判定 C の準備（取り直し 2、2026-12-11）

- 担当・独立性: 判定 C の判断担当（準備。取り直し 2）。B・動作確認・発見 C・独立レビュー・前の判定 C の各担当と別の新しい session（Anthropic、Claude Opus 5.5。B・発見 C・前の判定 C と同じ系列で、共通の盲点がありうる）。引き継いだ commit `562be7ba`（`63a18541` からの差分は HANDOFF だけ）と PR の状態ブロックを照合した。test の Unity の run はしていない。製品の code と test は変えていない。
- 新しい head `63a18541`。元の head は patch ごとにその run を取った head（限定 run と前の取り直しの 29 本は `37bd6550`、再利用した 23 本と T3 は `491fbe6a`）で、累積の差分で点検した。
  - `D`(`37bd6550`) = `ContentCacheStore.cs`・`ContentInstaller.cs`・`ContentStagingReservation.cs`（製品。admission の合流の探索と組の確認の credit を `ContentStagingCensus.JoinableFor` に揃えた）、`ContentCacheConcurrencyTests.cs`（test。新しい method 2 つ（4 case）と、既存の helper `FakeReservation` の引数の追加と本体の 1 行の変更。削除 2）、`unity/Assets/Docs/Architecture/13-resource-system.md`（文書。`':!docs'` は repo 直下の `docs/` だけを除くので入る。どの patch も当てず、どの test も読まない）。
  - `D`(`491fbe6a`) = 上に `ContentCacheStore.Sweep.cs`（製品。test の口 `QuarantineSectionLeaving`）と `ContentCacheConcurrencyTests.Failures.cs`（test。新しい method だけ）を足した物。
  - runner とその入力・`Packages/`・`ProjectSettings/` はどちらにも無い。
- **限定 run: 取り直す**（`D` が空でない）。期待する名前は前の 95 件に、外部実装レビューの P2 の修正で足した 4 件（`AC3_JoinCredit_OtherDigestReservation_JoinsTheCreditedTransfer_(OtherFirstInGuidOrder / OtherLastInGuidOrder)`、`AC4_OtherDigestReservation_JoinsTheMatchingTransfer_(OtherFirstInGuidOrder / OtherLastInGuidOrder)`）を加えた 99 件。前の filter が 99 件の全てに当たることを確かめ、同じ filter を使う。
- **T3（AC14）: 再利用**（run `c-t3-1`、head `491fbe6a`）。入力・条件に届かない理由: 製品の変更のうち admission の合流の探索の挙動が前と変わるのは、同じ contentSet・revision の記録の読める生きている予約（`Known` = 生存が生きている かつ 記録が正常）が同時に 2 件以上在り、guid の順の最初が digest か target の違う物の時だけ。組の確認の credit の述語は前の `JoinableTransfer` と同じ。T3 は単位の組を使わず、正常の case は A（spring-full）と B（別の revision の合成の content）の別の identity、死の case の同じ identity の install は A を終わらせて片付けた後（死んだ予約は `Known` でなく、前も今も合流の対象でない）で、同じ identity の生きている予約が 2 件並ぶ時点が無い。`QuarantineSectionLeaving` は前の判定 C（取り直し）のとおり T3 の経路に無い。driver・probe・基盤（`tools/Harness/`）・`Packages/`・`ProjectSettings/` は `D` に無い。
- **patch の run: 取り直し 35 本 + 当て直して取り直し 4 本、再利用 13 本。** 4 点検と手順 4 の結果:
  - 点検 1（点1）: 当てる file（`git apply --numstat`）が `D` に在る patch。`37bd6550` の 29 本では `ContentInstaller.cs` を当てる P09〜P15・P28・P32〜P34・P44〜P49（P44 は `ContentCacheStore.cs` も）。`491fbe6a` の 23 本では `ContentCacheStore.cs`・`ContentInstaller.cs`・`ContentStagingReservation.cs` を当てる P03・P04・P07・P18・P19・P29〜P31・P35〜P38・P50・P51。そのうち P12・P13・P35・P51 は同じ bytes が `63a18541` に当たらない（修正が書き換えた `Admit` の合流の探索の行を含む）ので、言明を変えずに新しい head の行へ当て直した。変えた hunk は合流の探索の行（`LiveFor` + digest・target の比較 → `JoinableFor`）だけで、言明に関わる行（P12 の合流の代わりの `Busy`、P13 の合流の削除、P35 の確保と予約の作成の間の区間の分け方、P51 の 2 つの口の間の区間の分け方）は元の patch と同じ。元の patch と書き直した patch の両方を指示書の bundle に入れた（`superseded/`、`generator/gen_rebased.py`）。他の点1 の patch は同じ bytes が当たる。前の P26 の `patch-runs.json` の `files` 欄は 2 file のうち 1 つだけを書いていたので、点検 1 は `--numstat` から取った（P26 の 2 file はどちらも `D` に無い）。
  - 点検 2（点2）: `ContentCacheConcurrencyTests.cs` の差分は既存の helper `FakeReservation` の中の行を含むので、`flow.md` の読み方でこの helper を使う既存の test（検索で `AC5_StagingIsKeptOrRemovedByLiveness`・`AC5_LeftoversWithoutLivenessAreRemoved`・`AC4_SameRevision_SecondJoinsTheFirst`。他の helper からの呼び出しは無い）が変わったと扱う（引数の既定値で挙動は前と同じだが、読み方は機械的に当てる）。それを名指す P05・P06・P07・P08・P41 と P11〜P15。`491fbe6a..37bd6550` の test の差分は前の判定 C（取り直し）の点検 2 のとおり既存の test を変えていない。
  - 点検 3: 名指しの test の入力（基底、SetUp を持つ型、`ContentCacheWaitingFixture.cs`、test の asmdef、runner とその入力）は `D` に無い。test の 2 file の変更は点検 2 で扱った。
  - 点検 4（点4）: 修正の元の外部実装レビューの P2 は、違反根拠に S3（取得元から読むのは 1 回）と A1-2 の合流の credit を挙げた。S3 を検証する AC3・AC4 と、合流の credit の変種を持つ AC3 を、指摘が違反根拠に挙げた受け入れ条件として扱い（取り直しへ足す側に読む）、その行の patch 全部（P01〜P03・P11〜P15・P37〜P40・P50）。
  - 足した物: 足した 4 件の test は §2.7 のどの行の名指しの test でもない（B は §2.7 の行に結んでおらず、P2 の誤り（同じ identity の最初の 1 件だけを見る admission）は §2.7 の 52 行に無い）。§2.7 に行を足すのは凍結条件の変更なので、patch は足さず、名指しの test も変えない。4 件は限定 run の 99 件に入り、AC3・AC4 の限定 filter（`\.(AC3_)`・`\.(AC4_)`）にも当たるので、AC3・AC4 の patch の run でも流れる。
  - 手順 4（再）: `D` に製品の file が在る。4 点検を満たした 13 本（P16・P17・P20〜P27・P42・P43・P52）の名指しの test は、AC2 の lock の待ち（b・c は install なし、d は lock の待ちの中で取り消す 1 つの install、g は定数）、AC15 の async の delegate（install なし）、AC9 の単位の組（別の identity の単位を 1 つの供給で直列に取る）、AC6 の 1 つの install の取消、AC12 の 1 つの install と読みの lease、AC13 の `Verify` と別の revision の install、SampleGame の AC10（1 回の取得）で、どれも `FakeReservation` を使わず、同じ identity の install・予約を同時に 2 つ持たない。よって誤りから assert までの経路で admission は前と同じ枝を通り（合う予約が無ければ `JoinableFor` は前の `LiveFor` + 比較と同じ null）、組の確認の credit は同じ述語で、変更は届かないと言える。`491fbe6a` の 7 本には `QuarantineSectionLeaving` の追加も在るが、前の判定 C（取り直し）の手順 4 のとおり届かない。再利用する。
- 扱いの表（理由の記号は上の項目。名指しの test は前の表のまま。再利用の run は元の evidence bundle（head `491fbe6a` は前の判定 C、head `37bd6550` は判定 C（取り直し））のまま参照する。同じ表を理由の全文つきで指示書の `reuse-table.md` に入れた）:

| patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| P01 | AC3 | `AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder(False)` | `63a18541` | 取り直し | 点4 |
| P02 | AC3 | `AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder(False)` | `63a18541` | 取り直し | 点4 |
| P03 | AC3 | `AC3_UnitSetCheck_CountsTheReservation` | `63a18541` | 取り直し | 点1・点4 |
| P04 | AC1 | `AC1_ObserversAndOtherInstallsProceedWhileAnInstallReadsOrHashes(TransportRead)` | `63a18541` | 取り直し | 点1 |
| P05 | AC5・AC7・AC1 | `AC5_StagingIsKeptOrRemovedByLiveness(Live,*,*)`、`AC7_VerifiedStagingSurvivesClearAndSweep_AndPublishes`、`AC1_ObserversAndOtherInstallsProceedWhileAnInstallReadsOrHashes(*)` | `63a18541` | 取り直し | 点2 |
| P06 | AC5・AC6 | `AC5_StagingIsKeptOrRemovedByLiveness(Dead,Valid,*)`、`AC6_FailureAtEachCut_LeavesNoReservation(*)` | `63a18541` | 取り直し | 点2 |
| P07 | AC5 | `AC5_StagingIsKeptOrRemovedByLiveness(Live,Missing,*)`、`AC5_StagingIsKeptOrRemovedByLiveness(Live,Corrupt,*)`、`ContentStagingReservationTests.LiveReservationWithoutReadableRecord_MakesUsageUnknown` | `63a18541` | 取り直し | 点1・点2 |
| P08 | AC5・AC12 | `AC12_LiveReservationThroughTheLongName_SurvivesTheSweepThroughTheAlias`、`AC5_StagingIsKeptOrRemovedByLiveness(*)` | `63a18541` | 取り直し | 点2 |
| P09 | AC6 | `AC6_FailureAtEachCut_LeavesNoReservation(*)` | `63a18541` | 取り直し | 点1 |
| P10 | AC6 | `AC6_FailureAtEachCut_LeavesNoReservation(RecordWrite)` | `63a18541` | 取り直し | 点1 |
| P11 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(*)`、`AC4_FinalAppearsBeforeThePublication_IsNotReplaced` | `63a18541` | 取り直し | 点1・点2・点4 |
| P12 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(*)` | `63a18541` | 当て直して取り直し | 点1（当て直し）・点2・点4 |
| P13 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(Publishes)` | `63a18541` | 当て直して取り直し | 点1（当て直し）・点2・点4 |
| P14 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(Publishes)` | `63a18541` | 取り直し | 点1・点2・点4 |
| P15 | AC4 | `AC4_SameRevision_SecondJoinsTheFirst(SourceFails)`、`AC4_SameRevision_SecondJoinsTheFirst(Dies)` | `63a18541` | 取り直し | 点1・点2・点4 |
| P16 | AC2 | `AC2b_WaitsUntilTheHolderCloses`、`AC2c_LimitReached_IsBusy`、`AC2d_CancelWhileWaitingForTheLock_IsCanceledNotBusy` | `491fbe6a` | 再利用 | 再 |
| P17 | AC2 | `AC2g_ProductDefaultLimit_IsTenSeconds` | `491fbe6a` | 再利用 | 再 |
| P18 | AC8 | `AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Reuse)`、`AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Arrival)`、`AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Validate)` | `63a18541` | 取り直し | 点1 |
| P19 | AC8 | `AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Reuse)`、`AC8_FullHashOfAnInstalledEntry_IsOutsideTheLockUnderTheReadLease(Arrival)` | `63a18541` | 取り直し | 点1 |
| P20 | AC9 | `AC9a_FirstUnitAcquiredNewly_IsLeasedWhileTheSecondPreReads` | `37bd6550` | 再利用 | 再 |
| P21 | AC9 | `AC9b_FirstUnitAlreadyInstalled_IsLeasedWhileTheSecondPreReads` | `37bd6550` | 再利用 | 再 |
| P22 | AC9 | `AC9_SecondUnitDoesNotSucceed_ReturnsEveryLease(Fails)`、`AC9_SecondUnitDoesNotSucceed_ReturnsEveryLease(Canceled)` | `37bd6550` | 再利用 | 再 |
| P23 | AC9・AC6 | `AC9_SecondUnitDoesNotSucceed_ReturnsEveryLease(Canceled)`、`AC6_FailureAtEachCut_LeavesNoReservation(Cancel)`、`AC6_CancelAfterThePublication_IsAcquiredAndKeepsTheLease`、`AC9_CancelAfterTheLastPublication_IsAcquiredAndKeepsEveryLease` | `37bd6550` | 再利用 | 再 |
| P24 | AC10 | `ContentAcquireLauncherTests.AC10_AcquiredEntryHeldUntilTheSelectionIsDeclared_(Written/RecordUnreadable/Throws)`、`ContentUnitAcquireStepTests.AC10_UnitSetHeldUntilTheSelectionIsDeclared_(Written/RecordUnreadable/Throws)` | `491fbe6a` | 再利用 | 再 |
| P25 | AC10 | `ContentAcquireLauncherTests.AC10_FailedAcquisition_HoldsNothingAndDoesNotRedeclare` | `491fbe6a` | 再利用 | 再 |
| P26 | AC12 | `AC12_ReadLeaseThroughTheLongName_ProtectsAgainstEvictionThroughTheAlias` | `37bd6550` | 再利用 | 再 |
| P27 | AC13 | `AC13_VerifyHashingTheSecondEntry_LetsOthersProceed` | `37bd6550` | 再利用 | 再 |
| P28 | AC13 | `AC13i_ArrivalDuringTheRepair_JoinsTheRepairOwner`、`AC13ii_RepairWaitsForTheArrivalLease_ThenTheArrivalJoins`、`AC13_RepairRejudgementHash_IsOutsideTheLock` | `63a18541` | 取り直し | 点1 |
| P29 | AC11 | `AC11_InspectDuringTheTransfer_ShowsTheReservationButNotTheEntry` | `63a18541` | 取り直し | 点1 |
| P30 | AC7 | `AC7_VerifiedStagingSurvivesClearAndSweep_AndPublishes` | `63a18541` | 取り直し | 点1 |
| P31 | AC7 | `AC7_StagingRewrittenBeforeTheHash_IsNotPublished` | `63a18541` | 取り直し | 点1 |
| P32 | AC6 | `AC6_PublishLeaseRejectedUntilTheLimit_IsBusyAndNotPublished`、`AC6_PublishLeaseRejected_WaitsAndPublishesTheSameStaging` | `63a18541` | 取り直し | 点1 |
| P33 | AC6 | `AC6_PublishLeaseRejected_WaitsAndPublishesTheSameStaging` | `63a18541` | 取り直し | 点1 |
| P34 | AC6・AC9 | `AC6_RecordDeletionFailsAfterRename_StaysInstalledWithTheLease` | `63a18541` | 取り直し | 点1 |
| P35 | AC15 | `AC15_AdmissionHooksAreInsideOneSection` | `63a18541` | 当て直して取り直し | 点1（当て直し） |
| P36 | AC15 | `AC15_AdmissionHooksAreInsideOneSection` | `63a18541` | 取り直し | 点1 |
| P37 | AC3 | `AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder(False)` | `63a18541` | 取り直し | 点1・点4 |
| P38 | AC3 | `AC3_BudgetExactlyFits_IsInstalled` | `63a18541` | 取り直し | 点1・点4 |
| P39 | AC3 | `AC3_LoweredBudget_KeepsTheReservation_AndCountsItForTheNextAdmission` | `63a18541` | 取り直し | 点4 |
| P40 | AC3 | `AC3_LiveReservationIsCounted_AndNamedAsCapacityHolder(True)` | `63a18541` | 取り直し | 点4 |
| P41 | AC5 | `AC5_StagingIsKeptOrRemovedByLiveness(Live,Missing,*)`、`AC5_StagingIsKeptOrRemovedByLiveness(Live,Corrupt,*)` | `63a18541` | 取り直し | 点2 |
| P42 | AC2 | `AC2d_CancelWhileWaitingForTheLock_IsCanceledNotBusy` | `491fbe6a` | 再利用 | 再 |
| P43 | AC10 | `ContentAcquireLauncherTests.AC10_AcquiredEntryHeldUntilTheSelectionIsDeclared_Throws`、`ContentUnitAcquireStepTests.AC10_UnitSetHeldUntilTheSelectionIsDeclared_Throws` | `491fbe6a` | 再利用 | 再 |
| P44 | AC13 | `AC13i_ArrivalDuringTheRepair_JoinsTheRepairOwner`、`AC13ii_RepairWaitsForTheArrivalLease_ThenTheArrivalJoins` | `63a18541` | 取り直し | 点1 |
| P45 | AC13 | `AC13iii_LongLivedLease_RepairGivesUpAtTheLimit` | `63a18541` | 取り直し | 点1 |
| P46 | AC13 | `AC13i_ArrivalDuringTheRepair_JoinsTheRepairOwner`、`AC13_QuarantineRenameDeletionAndUsageRow_AreOneSection` | `63a18541` | 取り直し | 点1 |
| P47 | AC13 | `AC13_RepairCapacity_FitsAfterQuarantine_IsRepairedWithoutEvictingOthers`、`AC13_RepairCapacity_DoesNotFit_IsBudgetUnsatisfiedAndNotesTheQuarantine` | `63a18541` | 取り直し | 点1 |
| P48 | AC13 | `AC13_RepairRejudgementBranches(Valid)`、`AC13_RepairRejudgementBranches(IdentityCollision)`、`AC13_RepairRejudgementBranches(Undetermined)` | `63a18541` | 取り直し | 点1 |
| P49 | AC13 | `AC13ii_RepairWaitsForTheArrivalLease_ThenTheArrivalJoins` | `63a18541` | 取り直し | 点1 |
| P50 | AC3 | `AC3_JoinCredit_BudgetFits_JoinsTheTransferAndAcquires` | `63a18541` | 取り直し | 点1・点4 |
| P51 | AC15 | `AC15_AdmissionHooksAreInsideOneSection` | `63a18541` | 当て直して取り直し | 点1（当て直し） |
| P52 | AC15 | `AC15_AsyncDelegatesAreRejectedBeforeTheSection` | `491fbe6a` | 再利用 | 再 |

- 実行指示書（取り直し 2）: repo の外に固定した（evidence stage・local、task `s4-3c-5`、52 file。別 process の fetch（status passed）で `MANIFEST.sha256` の 51 件の hash の一致を確かめた）。取得案内は repo の外の取得案内の置き場の `evidence-guides/s4-3c-5/s43c5-judge-prep-3-guide.md`。中身は、限定 run の filter と期待する名前 99 件、取り直す 39 本の patch と `patch-runs.json`、`run-patches.ps1`（前の版から対象の head だけを変えた）、`reuse-table.md`、当て直しの script と元の 4 本、表を作った script。39 本とも `63a18541` の tree に `git apply --check` で当たることと、偽の見張りで P12・P35・P51 の当てる・外す・tree の照合を確かめた。生の結果の置き場は `osm-lock-evidence/c-judge-run-3`（指示書の §0）。
- 判定必須のうち未実行: 限定 run 1、patch の run 39。実行担当が流す。

### 判定 C の実行（取り直し 2、2026-12-11）

- 担当・独立性: 判定 C の実行担当（取り直し 2）。B・動作確認・発見 C・独立レビュー・前の判定 C の各担当・判定 C の準備（取り直し 2）と別の新しい session（Anthropic、Claude Opus 5.5）。引き継いだ commit `acca93d5`（`63a18541` からの差分は HANDOFF だけ。`docs/handoff` を除く tree が同じことを確かめた）と PR の状態ブロックを照合した。実行指示書は取得案内で fetch（status passed）し、`MANIFEST.sha256` の 51 件の一致を確かめた。合否と GO / NO-GO は書かない（判断担当）。製品の code と test は変えていない。
- 対象 head: `63a18541`。順は指示書のとおり限定 run → patch の run。Unity の run は重ねていない。T3・再利用の 13 本・全 EditMode 回帰は流していない（指示書 §3）。
- 限定 run（1 run）: 見張りの終了コード 0、runner は自然終了（強制の停止なし）。
- patch の run（39 本、各 1 回、1 回の呼び出し）: 見張りの終了コードは 39 本とも 0。`run-patches.ps1` は止まらず完走し（終了コード 0）、39 本とも当てて外した後の tree は `63a18541` と同じ。P44 は XML の完成の後に見張りが既知の終了 stall の停止規則で Unity を止めた（`stopConfirmed`・`runnerExitedAfterStop` 真。`stall-note.json` は置き場に在る）。他の 38 本は自然終了。
- 既知の失敗の生の観測: compile error 0、Inconclusive 0、content build の `Directory.Move` の access denied は log に無い。
- 生の結果の所在: 取得案内の置き場の `evidence-guides/s4-3c-5/s43c5-judge-run-3-location.md`。実行の記録（コマンド、時刻、終了コード、止めた run）はその directory の `executor-notes.md`。

### 判定 C の判断（取り直し 2、2026-12-11）

- 担当・独立性: 判定 C の判断担当（判断。取り直し 2）。B・動作確認・発見 C・独立レビュー・前の判定 C の各担当・判定 C の準備（取り直し 2）・実行（取り直し 2）と別の新しい session（Anthropic、Claude Opus 5.5。準備・実行・発見 C・B と同じ系列で、共通の盲点がありうる）。引き継いだ commit `458d903c`（`63a18541` からの差分は HANDOFF だけ）を HEAD と PR の状態ブロックに照合した。Unity の run はしていない。製品の code と test は変えていない。
- 入力の照合: 取り直し 2 の実行指示書は実行担当が fetch した写しの `MANIFEST.sha256` 51 件を自分で照合して一致。patch 39 本の bytes の SHA-256 は指示書の patch・`patch-runs.json`・実行の記録（`patch-runs.jsonl`）の 3 つで一致。実行の worktree の HEAD `acca93d5` は `docs/handoff` を除く tree が `63a18541` と同じ（`git diff`）。生の結果は新しい evidence bundle に固定した（§0）。
- **結論: GO。** 判定必須テスト（限定 run、patch の run 52 本、T3）が全て GO 候補 head `63a18541` の証拠として揃い（再利用の 13 本と T3 は §7 の「判定 C の準備（取り直し 2）」の表の点検で元の head の run を使う）、§2.3・§2.7・§5 を満たす。
- **限定 run（1 run、head `63a18541`）: 条件を満たす。** step `passed`・exit 0、自然終了、compile error 0、step の filter は指示書の `limited-filter.txt` と同じ。XML の test-case は 99 件で、`expected-names.txt` の 99 件（前の 95 件 + 外部実装レビューの P2 の修正で足した 4 件）と過不足なく一致し、全て `Passed`、root `Passed`。AC12 の 2 件は別名 `8.3` で作れている（出力）。
- **T3（AC14）: 再利用**（run `c-t3-1`、head `491fbe6a`。§7 の前の判定 C の判断で §5 の観測と合否を満たすと読んだ run）。準備（取り直し 2）の理由を自分でも確かめた: admission の合流の探索の変更（`LiveFor` + digest・target の比較 → `JoinableFor`）は、同じ contentSet・revision の `Known` の予約が 1 件以下なら前と同じ結果（`LiveFor` も `Known` の最初の 1 件を返す。`ContentStagingReservation.cs:111-112`）で、T3 の正常の case は別の identity、死の case の同じ identity の install は A の死んだ予約（`Known` でない）の後なので、2 件が並ぶ時点が無い。組の確認の credit の述語は前と同じ。driver・probe・基盤・`Packages/`・`ProjectSettings/` は `D` に無い。
- **patch の run（52 本）: 全ての patch で名指しの test が赤。** 取り直しの 39 本（head `63a18541`、当て直しの 4 本を含む）は全て当たり、外した後の tree は `63a18541` と同じ、compile error 0、Inconclusive 0、step の filter は `patch-runs.json` の filter と同じ、名指しの test は全て XML に在り、1 本 1 回。失敗の message はどれも言明の誤りを指す assert（例: P11 `Expected: InstallConflict But was: IoFailure`、P12・P13 は合流の待ちの口に届く前に終わる、P35・P51 は 2 つの口の区間の番号が 1 でなく 2、P40 は `Speculative` が偽、P46 は出る口の回数 0）。P44・P45・P49 の AC13ii の 180 秒の timeout は、前の判断と同じく言明の誤り（修理の所有者が無い、lease の待ちを transaction の中で行う、読みの lease を持ったまま待つ）で A が進まない帰結として読む（P44 は AC13i、P45 は AC13iii が assert でも赤）。P44 は XML の完成の後の既知の終了 stall で止めた run で、`stopConfirmed`・`runnerExitedAfterStop` 真、XML で読む（自然終了の証拠にはしない）。再利用の 13 本は、元の bundle の XML で名指しの test が赤であることを読み直した（P23 は足した 2 件が赤）。
- **再利用と当て直しの点検の確かめ（判断担当）:** `D`(`37bd6550`)・`D`(`491fbe6a`) を取り直して準備（取り直し 2）の記録と同じ。再利用の 13 本が当てる file（`ContentCacheLock.cs`、host の 2 file、`ContentUnitAcquisition.cs`、`ContentAcquisition.cs`、`ContentRevisionGate.cs`・`RevisionProcessLease.cs`、`ContentCacheStore.Maintenance.cs`）はどれも `D` に無い（点検 1）。test の file の削除 2 行は helper `FakeReservation` の中だけで、それを使う test（AC5 の 2 つ、AC4_SameRevision、足した 4 件）は再利用の名指しの test に無い（点検 2・3）。再利用の AC（AC2・6・9・10・12・13・15）は外部実装レビューの P2 の違反根拠に当てた AC3・AC4 に無い（点検 4）。手順 4 は上の T3 と同じ理由（合う予約が 1 件以下なら admission は前と同じ枝）。当て直しの 4 本の元との差は合流の探索の行だけで、言明の行（P12 の `Busy`、P13 の合流の削除、P35・P51 の区間の分け方）は同じ。扱いの表は準備（取り直し 2）の表のまま変えない。
- **阻害の指摘: なし。** 後続の入力（違反根拠なし）: 新しい物は無い。外部実装レビューの P2 の誤り（最初の 1 件だけを見る admission）は §2.7 の 52 行に無く、足した 4 件の test は限定 run で `Passed`（正しい実装で緑）、B の赤の確認（§6）で前の code の `OtherFirst` の 2 件が赤。§2.7 に行を足さない準備の判断（凍結条件の変更になる）はそのまま。
- **判定必須のうち未実行: なし。** 未確認: なし。動作確認の `未実施`: なし。
- 生の結果の評価の詳細（patch ごとの名指しの test の結果と message）は repo の外の `osm-lock-evidence/c-judge-decision-3.md`（所見を含むので証拠の監査には渡さない）。

### 全回帰ゲート

- 状態: 不成立のまま owner が受容（2026-12-11）。`5460d32f`・`07652173` の 2 run とも test の failed 0・XML の root `Passed`・Inconclusive は描画の 25 件だけで、step の不成立の理由は Unity の process の終了コード 2（Harness README の既知の観測）
- owner の決定（2026-12-11、会話の指示）: 全回帰ゲートの不成立（Unity の終了コード 2）を受容し、`-WithGraphics` での取り直しはせずに Phase D へ進んでマージする。外部実装レビューの P2 が閉じている事も合わせて判断した。受容したのは run の終了コードの不成立だけで、test の failed は 0（受容した test の失敗は無い）。runner の成功契約と `flow.md` の全回帰ゲートの規則は変えない（このスライスの合否の例外として記録する）。結ぶ既知の課題: Harness README の「同じ結果の集合でも Unity の終了コードは 0 と 2 の両方を観測した（原因は未調査）」
- 前の通過: `7ec1a993` で通過、その後の修正（外部実装レビューの P2、`63a18541`）で取り直し。
- 進行役の決定（2026-12-11、`5460d32f` の不成立の後）: 不成立の理由は Unity の process の終了コード 2 だけで、test の failed 0・XML の root `Passed`・Inconclusive は描画の 25 件だけ（`7ec1a993` の通過と同じ集合）。Harness README の「同じ結果の集合でも Unity の終了コードは 0 と 2 の両方を観測した（原因は未調査）」の事象と一致し、B が直す製品の失敗ではない。合否の規則（通常の条件と例外）は変えず、この run を通過と読まない。同じ条件で 1 回だけ流し直し、新しい run を同じ規則で読む。流し直しも終了コード 2 等で不成立なら、原因を調べずに止め、`-WithGraphics` に替える（§5 の凍結した実行条件の変更）かを owner に返す。両方の run を記録に残す。
- 担当・独立性: 全回帰ゲートの実行担当。実装（B）の session ではない新しい session（Anthropic、Claude Opus 5.5）。引き継いだ commit `5460d32f` を worktree の HEAD と照合した。`63a18541` からの差分は HANDOFF だけ（`git diff --stat`）。製品の code と test は変えていない。
- 流した head: `5460d32f`（製品の tree は implementation head `63a18541` と同じ）。開始の時に Unity の process は無かった（CIM、見張りの `unityAtStart` も空）。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -OutputRoot <repo の外の空の directory>`（空 filter、`-WithGraphics` なし。runner は `tools/run-tests.ps1`。非仮想化の `pwsh`、sandbox の外）。invocation `7d425581-e653-4044-94c8-68e238a4d2d1`。
- step: `status=failed`・`exitCode=1`。`failure` は `Inconclusive のテストがあります` と `Unity process が正常終了しませんでした: 2` の 2 行。compile error 0。step の `filter` は空、`withGraphics` は false。`process.exitCode` は 2。
- XML: total 4043 / passed 3967 / failed 0 / skipped 51 / inconclusive 25、root の result `Passed`。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の描画を要する test。
- 終了: 見張りは Unity を止めていない（`forcedStop` 偽、`stall-note.json` 無し、`watchReason=runner-exited`、見張りの終了コード 0）。Unity は自分で終わり、終了コードは 2（XML の終わり 02:38:15Z、process の終わり 02:38:24Z）。終了 stall の例外には当たらない。
- 合否の読み: `flow.md` の「通常の条件と例外の関係」は、Inconclusive を許した計画でも step の `failure` が Inconclusive だけである事を求め、Unity の process の異常終了を Inconclusive と一緒に免除しない。既知の失敗の受容は test の failed にだけ当て、process の終了には当てない。よって不成立。Harness README の「同じ結果の集合でも Unity の終了コードは 0 と 2 の両方を観測した」と同じ形の結果だが、原因は調べていない（停止規則）。扱い（取り直すか、B へ戻すか、owner へ返すか）は進行役が決める。
- 受容した失敗: なし（test の failed 0）。log に access denied の行は無い。
- 所要時間: Unity の process 46 分 52 秒（XML の実行 46 分 10 秒）。
- 証拠: XML・log・`step.json`・見張りの summary・launcher・runner の出力・README を evidence stage で固定した（local、task `s4-3c-5`、8 file。別 process の fetch で status passed、XML と step の hash が元と一致）。取得案内は repo の外の取得案内の置き場の `evidence-guides/s4-3c-5/s43c5-gate-2-guide.md`。前の通過（`7ec1a993`）の取得案内は同じ置き場の `s43c5-gate-guide.md`。判定 C の bundle と C' の bundle には入れていない。
- 流し直しの run（2026-12-11、`07652173`）:
  - 担当・独立性: 全回帰ゲートの実行担当（流し直し）。実装（B）の session ではない新しい session（Anthropic、Claude Opus 5.5）。引き継いだ commit `07652173` を worktree の HEAD と照合した。`63a18541` からの差分は HANDOFF だけ（`git diff --stat`）。製品の code と test は変えていない。
  - 流した head: `07652173`（製品の tree は implementation head `63a18541` と同じ）。開始の時に Unity の process は無かった（CIM、見張りの `unityAtStart` も空）。
  - コマンド: 前の run と同じ（`pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -OutputRoot <repo の外の空の directory>`、空 filter、`-WithGraphics` なし、非仮想化の `pwsh`、sandbox の外）。invocation `beef4567-c038-4202-a200-fb3ed775276f`。
  - step: `status=failed`・`exitCode=1`。`failure` は `Inconclusive のテストがあります` と `Unity process が正常終了しませんでした: 2` の 2 行。compile error 0。step の `filter` は空、`withGraphics` は false。`process.exitCode` は 2。
  - XML: total 4043 / passed 3967 / failed 0 / skipped 51 / inconclusive 25、root の result `Passed`。Inconclusive の 25 件は全て `SampleGame.Tests.Rendering.Vfx` の描画を要する test（前の run と同じ件数）。
  - 終了: 見張りは Unity を止めていない（`forcedStop` 偽、`stall-note.json` 無し、`watchReason=runner-exited`、見張りの終了コード 0）。Unity は自分で終わり、終了コードは 2（XML の終わり 03:28:55Z、process の終わり 03:29:04Z）。終了 stall の例外には当たらない。
  - 合否の読み: 前の run と同じ理由で不成立（`flow.md` の「通常の条件と例外の関係」は Unity の process の異常終了を Inconclusive と一緒に免除しない）。原因は調べていない（停止規則）。進行役の決定の「流し直しも終了コード 2 等で不成立なら、原因を調べずに止め、`-WithGraphics` に替えるかを owner に返す」に当たる。
  - 受容した失敗: なし（test の failed 0）。log の access denied の行は 1 件で、`ContentStagingMoveTests` の AC2 が注入した失敗を観測して書く `Debug.Log`（`ContentStagingMoveTests.cs:102`、その test は `Passed`）。前の run の log にも同じ行が在る（前の run の「無い」はこの行を数えていない。前の記録は書き換えない）。
  - 所要時間: Unity の process 46 分 18 秒（XML の実行 45 分 45 秒）。
  - 証拠: XML・log・`step.json`・見張りの summary・launcher・runner の出力・README を evidence stage で固定した（local、task `s4-3c-5`、8 file。別 process の fetch で status passed、XML と step の hash が元と一致）。取得案内は repo の外の取得案内の置き場の `evidence-guides/s4-3c-5/s43c5-gate-3-guide.md`。判定 C の bundle と C' の bundle には入れていない。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 完了（4 巡。1 巡目の阻害の指摘 1 件は B の修正で閉じた。未解決の阻害の指摘なし）、証拠の監査 完了（2 巡。1 巡目 PASS（対象 `37bd6550`）、2 巡目 PASS（対象 `63a18541`、修正差分と取り直した証拠））
- 独立レビュー 1 巡目（2026-12-11、対象 implementation head `175ec058`）:
  - 担当・独立性: Codex CLI（gpt-5.6-luna、reasoning effort high、`--sandbox workspace-write`）。B・発見 C（どちらも Anthropic）と別系列。新しい session。入力は進行役が worktree の外に作った blind の packet だけ（凍結した revision 1 の HANDOFF（`b9340ba0`）、`3b25c546` の §6 と §2.7、HANDOFF を除く `86dd4cb0..175ec058` の完全 diff、head の関係する code・test・13 章・`AGENTS.md`、T1 の run の記録、規則）。発見 C の所見・PR・git の履歴は渡していない。test は実行していない。全文は PR のコメント。
  - **阻害の指摘 1: 公開の段の lease の待ちが取消を見ない。** 違反: 凍結した A1-1 (c)（読みの lease が取れない時は「lock の外で A1-3 の上限まで取消を見て待ち」）、AC6 の取消の切れ目、I6。証拠: `ContentInstaller.cs:429-461`（`Publish(..., CancellationToken.None)`、`PauseAsync(CancellationToken.None)`）、§6 の B の記録。順序: 新しい identity の install が転送と全 hash を終える → 同じ revision 名の削除の lease が公開の段の読みの lease を拒む → 呼び手が取り消す → 待ちは取消を見ず、lease が上限内に返れば公開して `Installed`、返らなければ `Busy`（`Canceled` で片付けない）。
  - 後続の入力（違反根拠なし）: 13 章の「最後の読みの後は取消を見ない」と A1-1 の関係の明文化、`ContentInstaller` の規模、T1 の XML の root が driver 専用の skip で `Passed` でないこと、同じ identity の合流での `transport.json` の重複の読みが S3 の「1 回」に入るか。
  - 突き合わせ（進行役、両方の記録の後）: 発見 C（§7）は同じ箇所を後続の入力の 3 として読んだ（修理の合流の取消）が、A1-1 (c) の lease の待ちの取消は違反として挙げていない。独立レビューの指摘は凍結条件の文言に照らして違反根拠を持つので、阻害として B へ戻す。
- 独立レビュー 2 巡目（2026-12-11、修正差分 `175ec058..491fbe6a`）:
  - 担当・独立性: 1 巡目と同じ設定（Codex CLI、gpt-5.6-luna、effort high）の新しい session。入力は 1 巡目の packet に、1 巡目の所見の全文、B の決定記録 v1（§6 の「差し戻しの修正（C' の指摘 1）」の写し）、修正差分、`491fbe6a` の Distribution の code・test と 13 章を足した物。発見 C の所見は渡していない。test は実行していない。全文は PR のコメント。
  - 結果: 指摘 1 は閉じた（`ContentInstaller.cs:456-475` の待ちが取消を見て既存の片付けへ入る。足した 2 件の test は取消を見ない実装を偽の時計で `Busy` にして赤にする。待たない公開の取消は今どおり見ない）。新しい阻害の指摘なし。後続の入力: 証拠の監査で足した 2 件の test の固定 head の実行結果を見ること。
  - 突き合わせ（進行役）: 発見 C の修正差分の確認（§7）も阻害の指摘なし。両方に未解決の阻害の指摘が無いので、判定 C へ進む。GO 候補 head は `491fbe6a`。
- 独立レビュー 3 巡目（2026-12-11、修正差分 `491fbe6a..37bd6550`、判定 C の差し戻しの test の追加）:
  - 担当・独立性: 前の巡と同じ設定（Codex CLI、gpt-5.6-luna、effort high）の新しい session。入力は前の packet に、修正差分、§6 の「差し戻しの修正（判定 C の差し戻し）」の写し、`37bd6550` の §2.7 と Distribution の code・test を足した物。発見 C・判定 C の所見は渡していない。test は実行していない。全文は PR のコメント。
  - 結果: 新しい阻害の指摘なし。足した 5 件の test は §2.7 の名指しの 4 行の誤りを赤にし、正しい実装で緑と読める。足した口 `QuarantineSectionLeaving` は A1-10 の範囲で、製品の挙動を変えない。
  - 突き合わせ（進行役）: 発見 C の修正差分の確認（§7）も阻害の指摘なし。判定 C（取り直し）へ進む。GO 候補 head は `37bd6550`。
- 独立レビュー 4 巡目（2026-12-11、修正差分 `37bd6550..63a18541`、外部実装レビューの P2 の修正）:
  - 担当・独立性: 前の巡と同じ設定（Codex CLI、gpt-5.6-luna、effort high）の新しい session。入力は前の packet に、修正差分、§6 の「差し戻しの修正（外部実装レビューの P2）」の写し、`63a18541` の Distribution の code・test と 13 章を足した物。発見 C・判定 C・外部実装レビューの所見の文は渡していない。test は実行していない。全文は PR のコメント。
  - 結果: 新しい阻害の指摘なし。`JoinableFor` が admission と credit（`transferOnly: true`）の探索を揃え、credit した転送の予約は必ず admission の合流先になる。合流先に digest と target の合う修理の所有を含める B の読みは A1-1 (a)・A1-2・A1-4・A1-9・S3・I3・I4 を崩さない。修理の所有の調停（`LiveFor`）は変わっていない。足した test は digest の違う予約を guid の順の先頭と末尾の両方に固定する。
  - 突き合わせ（進行役）: 発見 C の修正差分の確認（§7）も阻害の指摘なし。判定 C（取り直し）へ進む。GO 候補 head は `63a18541`。証拠の監査は `37bd6550` の後の修正差分と取り直した証拠を見る。
- 証拠の監査（2026-12-11、対象 implementation head `37bd6550`）:
  - 担当・独立性: Codex CLI（gpt-5.6-luna、reasoning effort high、`--sandbox workspace-write`）の新しい session。B・判定 C（どちらも Anthropic）に関与していない別系列。独立レビューと同じ系列。入力は進行役が worktree の外に作った blind の packet だけ: 凍結した revision 1 の HANDOFF（`b9340ba0`）、`37bd6550` の §6 と §2.7、HANDOFF を除く `86dd4cb0..37bd6550` の完全 diff と関係する code、B の T0・T1 の run の記録 4 つ、C' 用決定記録 v1、判定 C の evidence bundle 2 つと実行指示書 2 つ（進行役が別 process の fetch で取り、`status passed` を確かめた。bundle の file は加工せず、zip は別の directory に展開した写しを渡した）、§7 の「判定 C の準備（取り直し）」の再利用の表と `D`（事実の記録）。判定 C の判断の節・評価の詳細（`c-judge-decision*.md`）・PR は渡していない。test は再実行していない。全文は PR のコメント。
  - 結果: **PASS。阻害の指摘なし。** 限定 run（`37bd6550`）は 95/95 `Passed`、step `passed`・exit 0、自然終了。§2.7 の 52 行は減っておらず（取り直し 29・再利用 23）、取り直しの 29 本は当てて外した後の tree が `37bd6550` と同じ、compile error・Inconclusive 0、名指しの test の赤の message が言明の誤りを指す。再利用の 23 本は `D` と表の理由が経路に届かない事を示す。T3 の正常・死の case の record は §5 の観測どおりで、2 つ目の process を `unity/` の写しから起こした経路は観測値を変えていない。P44 は XML の完成の後の既知の終了 stall で止めた run で、名指しの test の赤は止める前の XML に在る（自然終了の証拠としては扱わない）。
  - 後続の入力: P44 は自然終了を示さない事。T3 は同じ checkout の 2 process ではなく写しの経路である事。
- 判定 C と証拠の監査の突き合わせ（進行役、2026-12-11、両方の記録の後）: 結論は一致する（GO / PASS）。限定 run 95 件、patch 52 本（取り直し 29・再利用 23）、T3 の再利用、P44 の扱い（判定 C は timeout と止めた run を言明の誤りの帰結と読み、監査は止める前の XML の赤で成立と読んだ。どちらも自然終了の証拠にしていない）で食い違いは無い。T3 の写しの経路は、判定 C の判断担当が基盤の拡張を要する新しい事実と読まず、監査も観測値を変えないと読んだので、受け入れ条件の観測は変わらない（13 章・後続の入力に残す）。全回帰ゲートへ進む。
- 証拠の監査 2 巡目（2026-12-11、対象 implementation head `63a18541`）:
  - 担当・独立性: 1 巡目と同じ設定（Codex CLI、gpt-5.6-luna、effort high）の新しい session。入力は 1 巡目の packet に、修正差分 `37bd6550..63a18541`、`63a18541` の §6・§2.7・関係する code と 13 章、判定 C（取り直し 2）の evidence bundle と実行指示書（進行役が別 process の fetch で取り、`status passed`）、§7 の「判定 C の準備（取り直し 2）」の再利用の表と `D`、1 巡目の監査の全文を足した物。判定 C の判断の節・評価の詳細・外部実装レビューの所見の文・PR は渡していない。全文は PR のコメント。
  - 結果: **PASS。阻害の指摘なし。** 限定 run（`63a18541`）は期待する 99 件と XML の 99 件が一致して全て `Passed`、step `passed`・exit 0、自然終了。取り直しの 39 本は当てて外した後の tree が `63a18541` と同じで、名指しの test の赤が言明に対応する。足した 4 件の test は正しい実装で `Passed`、P02・P50 の誤りで赤。§2.7 の 52 行は減っていない。再利用の 13 本と T3 は、修正が届く経路（同じ identity の生きている予約が複数並び、guid の順の先頭が合わない時）に到達しない。P44 は止める前の XML の赤の証拠で、自然終了の証拠にしない。
- 判定 C（取り直し 2）と証拠の監査 2 巡目の突き合わせ（進行役、2026-12-11、両方の記録の後）: 結論は一致する（GO / PASS）。限定 run 99 件、patch 52 本（取り直し 39・再利用 13）、T3 の再利用、P44 の扱い（どちらも自然終了の証拠にしていない）で食い違いは無い。全回帰ゲートへ進む。

## 9. Phase D

リポジトリルートの `.agents/skills/osm-workflow/references/review-evidence.md` の「Phase D の保存・引渡し確認」に従う。以下は公開可能な要約だけを記録し、内部台帳や機微な path をこの tracked 文書へ転記しない。実際の取得案内は次の担当が利用できる既存の引渡し先に残す。

- 担当: Anthropic の Claude Opus 5.5。進行役が起こした新しい session（subagent は使っていない）。開始時に、渡された引き継ぐ commit `7e83fcf5` と HEAD の一致、作業ツリーが clean、implementation head 欄の `63a18541` が HEAD の祖先で `63a18541..7e83fcf5` が本書だけである事、PR #260 の状態ブロックの `引き継ぐ commit`・implementation base / head が一致する事を確かめた。HANDOFF は全節を読んだ。
- C / C' の突き合わせ: 済み（§8 の 2 つの突き合わせ、進行役）。判定 C（取り直し 2）の GO と証拠の監査 2 巡目の PASS は一致し、食い違いは無い。
- 外部実装レビュー: §7。P2 は B が直し、発見 C・独立レビュー 4 巡目・判定 C（取り直し 2）・証拠の監査 2 巡目で閉じた。他の所見（既知の取消の例外、同じ identity の先読みの待ち、版の混じった process、別名の実機の未確認）は下の harvest で 13 章と program へ移した。
- 全回帰ゲート: 不成立（`5460d32f`・`07652173`、Unity の終了コード 2、test の failed 0）を owner が受容（§7）。この Phase D の差分は本書と文書（`docs/`、`unity/Assets/Docs/`）だけで、全 EditMode の実行の入力に届かない（flow.md「通過の後に head が変わった時」の読みと同じ）。次の削除の commit は本書を削除するだけである。ゲートは流し直さない。
- マージ判断: owner がマージを決めた（2026-12-11、会話の指示。§7 の全回帰ゲートの「owner の決定」）。マージと task の終了は進行役が行う。
- 必要な Evidence の保存・取得・必須内容の閲覧確認: 確認済み（2026-12-11、Phase D の担当）。どれも task `s4-3c-5`、ローカル固定（未昇格）。`evidence inspect` で 11 artifact が全て `staged`・`locality` `local` で、各取得案内の期待 packageSha256 と一致する事を確かめた。Unity の再テストはしていない。
  - 再利用した確認（同じ bundle の確認結果。flow の Phase D の規則）: 判定 C の evidence bundle 3 つ、実行指示書 3 つ、全回帰ゲートの記録 3 つ（`7ec1a993`・`5460d32f`・`07652173`）。どれも作成した担当以外の process の fetch で status passed と必須の file の hash の一致が取得案内に記録済み。
  - この Phase D で固定した物（未保存だった）: (1) 判定 C の判断の評価の詳細 3 つ（所見を含む。C' の入力にしない）を 1 つの bundle（4 file）にし、別 process の fetch で 4 file が原 source と同じ hash である事を確かめた。(2) Phase B と差し戻しの修正の Unity の run 17 個（反例・T1・赤の確認・切り分け）と、動作確認の T3 の run の root（`t3-r1`）を 1 つの bundle（198 file、bytes と SHA-256 の一覧つき）にし、別 process の fetch で一覧の 196 件の hash の全件一致と、最後の T1 の XML（total 844、failed 0、`Passed`）を確かめた。動作確認の run の原 source はこの slice の worktree の git 管理外の `TestResults/` に在ったので、worktree の削除の前に固定した。
  - 最終のレビュー所見: 発見 C 4 回、独立レビュー 4 巡、判定 C 3 回（NO-GO と GO 2 回）、証拠の監査 2 巡、外部実装レビュー、突き合わせの全文は、git 履歴（本書の §6〜§8）と PR #260 のコメント。C' の packet は進行役が固定入力（git の commit と上の bundle）から作った物で、blind の入力と所見は別の bundle のまま。
  - 昇格しない理由: 読み手は同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手も owner の昇格の指示も無い。保持は Storage の条件（task の終了 + 30 日）。
  - Evidence の日次清掃 job: 非仮想化の pwsh で `evidence schedule status` を流し、`failed`・`scheduler-identity-mismatch` だった。この確認では直さない（下の未完了事項）。task の状態は `active/end-not-recorded`（version 1、配送待ち 0）。
- 取得案内の引渡し確認（削除予定 worktree だけに残さない）: 確認済み。取得案内 11 個（判定 C の bundle 3・実行指示書 3・全回帰ゲート 3・この Phase D の 2）と判定 C の生の結果の置き場の案内 3 個が、repo の外の取得案内の置き場（この slice の worktree の外で、worktree の削除で消えない）に在る。どれも reference・期待 packageSha256・base / head・用途・task・保持条件・locality `local`・取得の手順・読み戻しの結果を持つ。reference と hash の実値は案内だけに在り、本書と PR には書いていない。
- harvest: 済み（2026-12-11、この commit）。13 章の契約は Phase B が実装と一緒に書いたので、§7・§8 の後続の入力と突き合わせて直した所と、測った設定・保証しない事だけを足した。契約を緩める読みは足していない。
  - 13 章「DIST transport と disk cache の境界」: 「同じ identity の合流」の credit の文を「credit した予約が受け入れの時にまだ生きていれば必ず合流する」に直し（発見 C の P2 の確認の後続の入力）、受け入れの後に final が現れた時の再利用・修理は取消を見ない例外を足した（発見 C の後続の入力 3、外部実装レビュー）。「測った設定（cache の lock、S4-3c-5）」を足した（offline の test の作り方、誤った実装 52 件、T3 の 2 つの process と写しの経路、測っていないもの）。「入るかの確認」に、組の確認は下限の事前の確かめで、先の取得が終わる・死ぬと受け入れが予算を確かめ直す事を足した。「壊れと片付け」の S4-3c-2 の測った設定の「8.3 の名前で開いた cache root」に同じ process の確かめを除く旨を足した。「まだ保証しないこと」の取得元の行の「Framework の調停は同時の取得を合流しない」を、installer の受け入れの合流と `transport.json` の読みが取得ごとである事に合わせて直し、lock の行に後片付けの間の一時の `UsageUnknown`・判定の在否と lease の間の窓・受け入れの後に final が現れた時の取消の例外・古い版の process・実の process の確かめの範囲（別名の process の間は未確認）を足した。
  - `CONTENT_DIRECTORY_BUILD_FACTS.md`: 節「cache の lock を握る区間と 2 つの process」（§1.1 の lock を握る区間の実測、待たされた側の `Busy`、§1.4 の生存の file の前提と Mono の `Path.GetFullPath`、判定 C の T3 の値と動作確認の所要、同じ checkout の 2 つ目の process が起動しない事、測っていないもの）。S4-3c-4 の節の「lock を握る区間の内訳」に新しい節への 1 句。
  - CONTENT_CACHE_STRATEGY: §0 の status に完了、§4 の lock の範囲の行を完了、§6.1 の 4 行目を完了にして結論・契約・実測・後続への pointer に替え（本書への link を外した）、§6.2 の妥協に置き換えた事。§6.1 の 4 行が全て済んだので、引継ぎ票をこの文書の終了（harvest と削除）の担当に書き換えた（残る 1 行は上位の program の S5 の行）。
  - program: §5.3 に「cache の lock を狭める」、§8 の S4-4b-10 の行に S4-3c-5 の完了と入力の所在、「S4-3c-2 から移送した入力」の lock を狭める行と S5 の (2)、「S4-3c-3 から移送した入力」の lock を狭める行に S4-3c-5 が閉じた事（(2) は要らない、(3) は S5 へ。§2.6 の割り当ての変更）、「S4-3c-5 から移送した入力」（S4-4b-10 の 5 項、S5 の 2 項、全回帰ゲートの終了コード 2 と owner の受容、未確認のまま残した事項）、U11 に (bl)〜(bo) と (be) への追記。
  - `docs/README.md`: 「S4-3c-5（完了）」の段落と、戦略の段落の完了の 1 句。
  - 移さなかった物: §2.7 の表・§5.1 の採否・§7 の再利用の表は判定と経緯の記録で、git 履歴と bundle に在る。slice 用の一時の道具（判定 C の patch・連続 run の script、T3 の driver と probe）は repo に足しておらず、bundle に収録済み。
- 削除確認: 本書は次の commit で削除する（harvest の後）。tracked の文書から本書への link は `docs/handoff/CONTENT_CACHE_STRATEGY.md` の §6.1 の 1 か所だけで、この commit で外した（grep で残りが無い事を確かめた）。他の文書は本書を名前でだけ指す（`docs/README.md` と program §5.3）。
- 通常の task 終了・後始末の状態と未完了事項: Phase D の担当は push・PR の更新・マージ・`workflow-task.ps1 end`・後始末をしていない（進行役が行う）。未完了事項（実装・マージの状態と分けて書く）:
  - 進行役: push、PR #260 の状態ブロック（`引き継ぐ commit` を削除の commit に、Evidence の取得案内の数）と本文の要約（Phase A の計画の記述から実装・C・C' の結果へ。本文の「誤った実装 51 行」は §2.7 の 52 行）と効果の測定の値の更新（判定 C（取り直し 2）と全回帰ゲート 2 回を含む）、マージ、task `s4-3c-5` の通常の終了、依頼範囲の作業領域（この worktree の `TestResults/`、repo の外の `osm-lock-evidence`、各 session の scratchpad の run。どれも bundle に収録済み）の後始末。
  - owner: Evidence の日次清掃 job の `scheduler-identity-mismatch` の処置（Artifacts README「自動清掃」の切替手順）。処置するまで、日次清掃が期待どおり走っている事は確かめられていない。
  - Evidence: bundle は全てローカル固定・未昇格。保持は task の終了 + 30 日。
