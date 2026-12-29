# VR-L: Unity の試行の開始と終端を runner が残す

## 0. メタデータ

- type: `slice`（[検証の再利用プログラム](VERIFICATION_REUSE_PROGRAM.md) の条件付き VR-L。§4・§9.1・§9.2）
- status: `C`（発見 C・独立レビュー・判定 C・証拠の監査は済み。全回帰ゲートは不成立（owner 受容）。Phase D）
- branch: `claude/vr-l-run-ledger` → `develop`。task: `vr-l-run-ledger`
- implementation base commit: 823dcc0a36f94ddad55a4e5385c880db33c10998
- implementation head commit: 42474e7d0d9485d89a83a2f1edd18ab60a274256
- A3 凍結記録: **凍結済み**。承認者は owner（依頼者）、2026-12-29、対象は revision 4（レビュー済みの版は `9a1afd4ea878ed230c254c7838690451253bcc8a`）。根拠: [外部計画の再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/374#issuecomment-8166953739) が前回の 2 件の解消と阻害指摘なしを確認し、owner が「コメントを確認し、必要なら対応した後に凍結」と指示した。追加の対応は無かった。凍結の commit は、この記録・票・状態の表記だけを変え、§1〜§5 の設計・条件を変えていない（A3 統合案は revision 3。revision 1・2 は A2 の入力版で、commit していない）
- risk: `high`（PC 上の全 Unity test run が通る runner の変更で、記録の誤りは誤った採用の元になる）
- owner: root（依頼者）
- created: 2026-12-29
- expires: 2027-03-31 または置換 revision
- harvest to: `tools/Harness/README.md`、プログラム §4・§9
- Phase A snapshot の取得案内・状態: 別の配布はしない。凍結の commit のこの文書と、上の base がその代わりになる（Git 外の補助入力なし）
- Phase B result snapshot: 別の包みは作らない（判定 C の包みに、implementation head の版の §6 が入っている）
- evidence bundle / C' blind bundle: ローカル固定済み（未昇格）。判定 C と証拠の監査で同じ包みを使う。取得案内は、主 checkout の Git 管理外の置き場の `vr-l-run-ledger-judgement-c-1.md`。証拠の監査の担当が別の session で取得し、閲覧できた（確認済み）
- 引継ぎ票:
  - 次の担当: 進行役。次の作業: 全回帰ゲートの不成立（§7）の扱いを決める。落ちた test は 1 件で、試行の記録の 3 file は揃っているので、記録の側に B へ戻す事は無い。読む範囲は §0、§7 の「全回帰ゲート」、`flow.md` の「全回帰ゲート」の「落ちた時」と「既知の失敗の受容」。
  - 決める事: 落ちた test の原因の調査と修正を B のどの session に頼むかと、その後の流し直しの形（落ちた class だけか、全件か）。票の上限（1 起動）は使い切ったので、次の run は新しい一巡として目的と上限を決める。
  - 開始の照合: 引き継ぐ commit は、この記録の commit（SHA は起動の指示か PR の状態ブロック）。implementation head から HEAD までの差分が、この文書だけである事。
  - 停止規則: §2.8 の停止規則と、§4 の「Phase A へ差し戻す条件」。
  - 引き渡さないもの: 落ちた test の原因の確定（下の §7 は code の読みからの推測まで）。

着手の根拠: プログラムは VR-L を「手動の往復や未報告の試行が問題になった時」とし、判定 C に達する 3 スライスの集計の後に決めるとしていた。owner が 2026-12-29 に着手（Phase A の A3 統合まで）を指示した。集計を待たない。

## 1. 目的と対象外

- 目的: `run-tests.ps1` で Unity の test を起動するたびに、結果が残らなかった場合も含めて、起動があった事、対象の code、終了と結果を確認できたかどうか（できなければ未確認）を残し、同じ PC のどの worktree からでも後で確かめられるようにする。成功した run だけを見て検証済みと判断する誤りに、利用者が気付ける材料にする。合否や検証の十分さは判定しない。
- 利用者: 検証の結果を引き継いで判断する人と AI（判定・監査・進行の担当）。
- 目的の改訂の記録: 元の文言は「Unity の test の起動 1 回ごとに、結果が残らなかった場合も含めて、起動があった事と、終わり方が確かめられているかどうかを、同じ PC のどの worktree からでも後で確かめられるようにする。成功した run だけを見て検証済みと判断する事を防ぐための土台にする。」。A2 の目的レビューの指摘（§5.1 の H1）を受け、owner が 2026-12-29 に変更を承認した。約束の範囲を狭めただけで、設計と受け入れ条件は変えていない。
- 対象外: 記録を読んで採否を決める道具（VR-1）、予算の予約と消費（VR-2）、`run-tests.ps1` を通らない Unity（基盤の `-executeMethod` の batch、窓のある Editor、Player、手動の起動）、旧ログへの後付けの採番、同じ検証の省略そのもの。起動の回数はこのスライスでは減らない。
- UC ごとの利用者の入力:

| UC | 入力 | 誰がいつ決めるか | 正当化 |
|---|---|---|---|
| UC1 Unity の test を流す | 追加の入力なし | 自動導出（番号・head・差分・条件） | `run-tests.ps1` を通る今の全入口が、そのまま記録される。書き忘れが起きない |
| UC2 一巡の検証をまとめて流す | 環境変数 `OSM_UNITY_ROUND`（任意） | 進行役が一巡の始めに 1 つ決め、起動の時に渡す | 起動ごとの往復を増やさずに、同じ一巡の試行を後で束ねる |
| UC3 後から試行を確かめる | なし（directory の一覧と JSON を読む） | — | 専用の道具が無くても、終端の無い試行が file 名で見える |

### 1.1 現況（base の code と、この PC の記録）

- 1 回の起動の記録は、出力先の directory（既定は worktree の `TestResults/<GUID>/`）の `run-slot.json` と `step.json` だけで、worktree と一緒に消える。PC 全体の置き場 `UnityRunSlots/v1` の `slot-k.lock` は次の持ち主が上書きし、札は許可の後に消える。
- 2026-12-29 にこの PC の全 worktree を数えると、出力の directory は 777、`step.json` が無い物は 21 だった。うち 1 件は、許可と Unity の PID を記録した後に runner ごと消えていた（`run-slot.json` は `launch-permitted` のまま、`unity.log` は 9.6 KB で途切れる）。集計や報告に現れない試行は実在する。残る 20 件は許可の記録が無く、順番待ちの導入前の runner の物を含むので、起動の有無は分からない。
- `run-slot.json` の書込みの失敗は標準エラーだけで、起動を止めない。証明には使えない。
- 元の commit、作業ツリーの差分、一巡の区別は、どの記録にも無い。誤った実装の patch を当てた run と当てない run は、`step.json` から区別できない。
- `xml-grace` では Unity の終了の前に slot を返すので、slot の返却は試行の終端ではない。

## 2. 意思決定と受け入れ境界

### 2.1 このスライスが答える問い

`run-tests.ps1` を通る Unity の起動について、「記録の無い起動」と「終わりを確かめていないのに終わったように見える記録」を、runner の側だけで無くせるか。

### 2.2 不変条件（起きてはいけない事）

| ID | 不変条件 | 崩しうる経路（base の code） |
|---|---|---|
| N1 | 開始の記録が disk に無いまま Unity を起動しない | 許可から `Invoke-UnityTestProcess` まで、記録の失敗を見る所が無い。`Write-UnityRunSlotReport` は失敗を飲む |
| N2 | 2 つの試行が同じ番号を持たない。書いた記録を書き換えない・消さない | 上限 2 では 2 つの runner が同時に番号を決める。件数から番号を作ると、欠番の後に重なる |
| N3 | Unity の終了を確かめていない試行、結果の保存の前に runner が消えた試行、途中で切れた記録が、終わった試行に見えない | `Exit-RunnerSlot 'xml-grace'` は Unity の生存中に呼ばれる。待ちに失敗しても値が返る（`ExitCode=$null`）。`Save-UnityTestStep` は失敗しうる。Ctrl+C では catch が走らず finally だけが走る |
| N4 | 起動した試行を、起動しなかったと書かない | `Invoke-UnityTestProcess` の finally の `Close-UnityProcess` が投げると結果の値が失われ、`$process` は初期値（`StartedAt=$null`）のまま残る |
| N5 | 実際と違う head・差分の状態を、確かめた物として書かない | 順番待ちは最大 240 分で、待つ間に作業ツリーが変わる。index が壊れると `rev-parse HEAD` は成功し、`diff` だけが空の出力で失敗する。`rev-parse` と `diff HEAD` の間の commit で、2 つが別の commit を指す。Git は上位の directory の `.git` も探すので、`checkoutRoot` に `.git` が無いと、親の repo の HEAD と差分なしが全部成功で返る（起動前の path 予算の検査は最上位の一致を見るが、順番待ちの前だけである） |
| N6 | 記録の追加が、test の合否・終了コード・slot の許可と返却・待ちの上限・FIFO を変えない。記録のために run が無期限に止まらない | 終端の書込みの例外が `Invoke-UnityTestRun` の catch に入ると、保存済みの step があるのに failed になる。Git が止まると slot を持ったまま止まる |

探した境界: `run-tests.ps1` の全 return・catch・finally、`UnityRunSlot.psm1` の許可と失敗、`UnityProcess.psm1` の起動、見張りの停止、基盤の `Invoke-ScenarioTestRunner`、`UnityChecks.psm1` の step と argv の照合。確かめていない境界: 電源断での directory entry の永続性、実の console の Ctrl+C、disk の満杯、LFS の filter の失敗、`Start-UnityProcess` が process の起動の後・handle を返す前に失敗する場合（code の読みでは現実的な経路が無い）。

### 2.3 成立条件（起きなければならない事）

- G1: `run-tests.ps1` が Unity を起動するたびに、番号の付いた開始・実起動・終端の記録が、worktree の外の 1 か所に残る。
- G2: 終端の無い試行が、file の一覧だけで見分けられる。
- G3: 開始の記録から、元の head、追跡 file の差分の有無と digest、条件（argv の全部）、出力先、runner の process、（渡されていれば）一巡の ID が分かる。
- G4: 今の全入口（直接、見張り、全回帰、基盤の test）が、引数を変えずに記録される。

### 2.4 記録の契約

**置き場。** `<UserProfile>\OneStarMaker\UnityRunAttempts\v1\`。順番待ちの置き場と同じ親で、AppData の外なので host の書込み仮想化で分かれない。

**書き手。** `Invoke-UnityTestRun` だけ。順番待ちの module は変えない。

**file。** `<8 桁の番号>.start.json`、`.launched.json`、`.end.json`。どれも `CreateNew` で 1 度だけ書き、`Flush($true)` の後に閉じる。上書き・追記・改名・削除をしない。UTF-8（BOM なし）の JSON 1 個。共通の欄は `schemaVersion`=1、`recordKind`=`unity-run-attempt`、`event`、`attempt`（番号）、`invocationId`、`at`。

| file | 書く時 | 固有の欄 |
|---|---|---|
| start | 起動の許可（slot）を持つ間。版と `Unity.exe` の確認 → `source` の採取 → project lock の確認 → argv の組立ての後、`Invoke-UnityTestProcess` を呼ぶ直前 | `round`、`outputDirectory`、`checkoutRoot`、`filter`、`platform`、`withGraphics`、`executable`、`argv`、`runner`（`pid`・`createdAt`）、`source` |
| launched | 起動の呼び出しが返った直後（今の `OnStarted`） | `unityPid`、`startedAt` |
| end | step の保存を試みた後、`UNITY_TEST_RESULT` の行の前 | `outcome`、`failure`、`process`（`id`・`startedAt`・`endedAt`・`durationMs`・`exitCode`）、`step`（`saved`・`path`・`sha256`・`status`・`exitCode`） |

- **番号:** 置き場の全 file 名（3 種の全部）の番号の最大 + 1。無ければ 1。start の `CreateNew` が「既に在る」で失敗したら、最大を採り直して繰り返す（50 回まで）。lock は使わない。
- **`source`:** `status`（`observed` / `unavailable`）、`head`、`trackedDiffSha256`（差分が無ければ `null`）、`untrackedCount`、`failure`。採るのは許可の後、project lock の確認の前（確認と起動の間に Git の時間を挟まない）。作業 directory は `checkoutRoot`。
  1. `rev-parse --show-prefix HEAD` で、prefix の行が空である事を確かめて SHA を得る。空でなければ、`checkoutRoot` は上位の repo の中の directory で、その HEAD は別の版なので、全体を `unavailable` とする（通常の checkout と linked worktree は空になる）。
  2. `diff <得た SHA> --binary -U3 --no-color --no-ext-diff --no-textconv --no-renames` の標準出力の **byte 列** の SHA-256。
  3. `ls-files --others --exclude-standard -z` の件数。
  - どれも `git --no-optional-locks` で流し、子の環境から `GIT_` で始まる変数を除く。標準出力は、終了を待つ前から読み続ける。
  - 1 つでも終了コードが 0 でないか、prefix が空でないか、合計 30 秒を超えたら、全体を `unavailable` とし、`failure` に理由を書いて他の欄を `null` にする。超えた時は、自分が起こした Git の process とその子孫だけを止める（PATH の `git` は本体を子として起こす wrapper の事があり、親だけを止めると本体が標準出力を持ったまま残る）。止めた後の読み終わりも期限なしで待たない。`unavailable` でも起動は続ける。
- **`outcome`:**
  - `not-launched`: 起動の呼び出しそのものが失敗した時だけ。
  - `exited`: 終了コードを得た。
  - `exit-unconfirmed`: それ以外の全部。起動の呼び出しが返った後に値が失われた場合を含む。
- **`step.saved`:** step を保存できた時だけ `true`。`path` は保存した file、`sha256` はその byte 列、`status` と `exitCode` は step の値。`false` なら他は `null`。
- end を finally から書かない。Ctrl+C・kill では end が無いまま残る。

**読み方。**

- **終わった試行**は、3 欄の揃いではなく次の全部で決める: start と end が JSON として読め、`attempt` と `invocationId` が一致し、`outcome` が `exited` か `not-launched`。それ以外は未解決。一覧で分かるのは end の無い試行だけで、end が在っても中身を見る。
- 未解決のうち、`runner` の PID と作成時刻が生きている process と一致する物は進行中である。
- launched が無い事は、起動しなかった事を示さない（書込みの失敗がありうる）。
- 未解決の試行は、`filter` が当たりうる test の全部について未解決と読む。
- 見張りや人が Unity を止めた run は `exited` になる。中断かどうかは終了コードと step の `status` で読む。
- `step.saved=false` は、終わっていても成功の根拠に使わない。
- 番号の欠けは、記録が外から消された事を示す。
- **記録が無い事は、起動が無かった事を示さない**（§2.8）。

**失敗の扱い。**

| 失敗 | 扱い |
|---|---|
| 置き場を作れない、番号を決められない、start を書けない | Unity を起動しない。slot は今の `not-launched` で返る。今の起動前の失敗と同じ `unity-tests` の failed step を残し、`failure` に `run-ledger-unavailable` と理由を書く。書きかけの start が残ったら、そのままにする（未解決と読まれる） |
| launched・end を書けない。step の保存の後に、`sha256` のための読み直しだけが失敗した | 標準エラーに 1 行。後者では end を書かず、`step.saved=false` とも書かない（保存は成功している）。Unity の待ち、合否、終了コード、marker を変えない。end が無ければ試行は未解決で残る |
| `OSM_UNITY_ROUND` の形が不正 | 札を取る前に止め、`run-slot` の failed step を残す。`failure` の 1 行目は `run-ledger-round-invalid` |
| 記録の口が provider に無い（偽物の作り忘れ） | 起動しない。本物の置き場へ落とさない |

**一巡の ID。** `OSM_UNITY_ROUND` が無いか空なら `round` は `null` で、起動は続く。形は `\A[A-Za-z0-9][A-Za-z0-9._-]{0,63}\z`。一巡の目的・許した対象・上限は、進行役がそのスライスの HANDOFF か取得案内に書く。runner は照合も承認もしない。

**保持。** 消す仕組みを作らない。1 試行は 3 file・数 KB で、777 run は約 3 か月分だった。20,000 file の一覧は、この PC で約 0.3 秒だった。`v1` を上げる時は番号を引き継ぐ。

### 2.5 受け入れ条件

test はどれも offline（実の Unity なし、置き場は一時 directory）。`L` = `tools/Harness/tests/UnityRunLedger.Tests.ps1`（新規）、`R` = `tools/Harness/tests/UnityTestRunner.Tests.ps1`。

| AC | 条件 | 不合格の例 | test |
|---|---|---|---|
| AC1（N1・G1） | Starter が呼ばれた時点で、その試行の start が読める JSON として在る。(a) 置き場を作れない、(b) `00000001.start.json` という directory が在って file を書けない、のどちらでも Starter が 1 度も呼ばれず、slot が返り、`run-ledger-unavailable` の failed step が残る。記録の口の無い provider でも起動しない | 起動の後に start を書く。(a) だけを見て (b) を飲む | R `ledger-start-precedes-launch`、R `ledger-start-failure-refuses-launch` |
| AC2（N2） | 4 つの並行の書き手が 25 件ずつ start を作り、100 件の番号に重複が無い。`00000001.start.json` と `00000005.end.json` だけがある置き場の次は 6。既存の file の byte 列が変わらない。同じ試行に end を 2 回書くと 2 回目は失敗し、1 回目の中身が残る | 件数 + 1、start だけを見た最大、衝突を失敗にする | L `ledger-numbers-are-unique-and-monotonic`、L `ledger-records-are-write-once` |
| AC3（N3・G2） | `xml-grace` で slot を返した時点で、launched が在って `unityPid` が handle の Id と一致し、end は無い。end は step の保存の後に在る。起動の後に殺した子の runner の試行は start と launched だけで残り、次の試行は次の番号を取る | slot の返却で end を書く。launched を終端の時にまとめて書く | R `ledger-end-follows-exit-not-slot-release`、L `ledger-killed-runner-stays-unresolved` |
| AC4（N3・N4） | 待ちの失敗と、終了コードを得た後の Close の例外は `exit-unconfirmed`。step の保存の失敗は `step.saved=false`。正常終了は `exited` と実の終了コードで、`step.sha256` が step の file と一致。待ちの途中で pipeline を止めると end が無い | `StartedAt` の有無だけで決める。end を finally で書く | R `ledger-end-records-outcome`、R `ledger-stopped-runner-writes-no-end` |
| AC5（N4） | 起動の呼び出しの失敗は `not-launched` で、launched が無い。project lock の保持と `Unity.exe` の欠落では、start が作られず、今と同じ failed step が残る | end を書かない。`exit-unconfirmed` と書く | R `ledger-start-call-failure-is-not-launched`、R `ledger-preflight-failure-is-not-an-attempt` |
| AC6（N5・G3） | 一時の Git repo で: clean は `null`。stage 済みの変更で値が付き、戻すと `null`。非 UTF-8 の 1 byte だけ違う 2 つの変更は別の値。100 KB を超す差分も `observed`。未追跡 file で件数が付く。偽の `Enter` の中で commit と変更をすると、その後の値になる。`diff` に渡る版は `rev-parse` が返した SHA | 札の時点の値。stage 済みを見落とす。文字列に戻して hash する | L `ledger-source-describes-tracked-changes`、R `ledger-source-is-taken-after-permit` |
| AC7（N5・N6） | Git でない directory、親の repo が ignore する `.git` の無い下位の directory（3 つの Git の呼び出しは全部成功する）、`rev-parse` は成功し `diff` が失敗する repo（index の破損）、終わらない偽の Git（子を起こし、その子が標準出力を持ったまま終わらない物。期限は test が短く渡す）は、どれも `unavailable`・`head=null`。偽の Git の process は親子とも残らず、起動は続く。親に別 repo の `GIT_DIR` が在っても、`checkoutRoot` の head になる。linked worktree は `observed` | 終了コードだけを見る。親の repo の head を書く。期限が無い。親だけを止めて、出力の終わりを待ち続ける | L `ledger-source-failure-is-not-clean`、L `ledger-source-has-a-time-limit` |
| AC8（N6） | launched の書込みの失敗、end の書込みの失敗、step の保存の後の読み直しだけの失敗（test は、終端の口に渡る直前に step を排他で開く）のどれでも、`ExitCode`・`Status`・step の中身（`invocationId`・出力先の path・時刻・所要を除く）・marker・slot の返却の理由が、失敗しない時と同じ。後の 2 つでは end が無い。既存の test 7 本（§5）が全部通る。`UnityRunSlot.psm1` と `UnityRunSlotPolicy.psm1` の差分が 0 | 終端の例外で failed になる。読み直しの失敗を保存の失敗と書く | R `ledger-late-write-failure-is-not-fatal`、差分の点検 |
| AC9（G4） | `OSM_UNITY_ROUND` を親で設定し、子の pwsh を起こした時、start の `round` がその値。無ければ `null`。不正（末尾の改行を含む）なら `Enter` が呼ばれず、`failure` の 1 行目が `run-ledger-round-invalid` の `run-slot` の failed step と marker が残る | 不正な値を記録して起動する。step を残さずに終わる | L `ledger-round-comes-from-environment`、R `ledger-invalid-round-stops-before-queue` |
| AC10（G1・G3） | 既定の provider（`Enter` と置き場だけを一時の物に向ける）で `Invoke-UnityTestRun` を通すと、同じ番号の 3 file が揃い、start の `round`・`argv`・`filter`・`platform`・`withGraphics`・`checkoutRoot`・`outputDirectory`・`runner` が渡した値と一致し、end の `step.path` が実の step である。既定の置き場の path と既定の期限（30 秒）が §2.4 と一致する（値を見るだけで、書き込まない） | 偽の provider だけに終端の口が在る。欄が `null`。既定の置き場が worktree の中 | R `ledger-default-provider-writes-three-records`、L `ledger-defaults-match-contract` |

AC1〜AC10 が全部成立すれば GO。1 つでも不成立なら NO-GO。新しい test は `OSM_UNITY_ROUND` を自分で設定・復元し、本物の置き場に触れない。

### 2.6 担当が決めた事と理由

| # | 決定 | 理由 |
|---|---|---|
| D1 | 開始の記録は、runner が slot を持ったまま、Unity の起動の直前に書く。`permit.lock` の中では書かない（プログラム §4 の「既存の許可区間」は、許可を得て slot を持つ間と読む） | lock の中で Git を流すと、期限の確認の後に最大 30 秒が入り、240 分の上限と照会の新しさの契約が破れる。直前に置けば、記録と実際の作業ツリーのずれも最小になる |
| D2 | 番号は `CreateNew` の衝突と採り直しで一意にする | 新しい lock が要らない。4 本の並行の書込み 400 件で、重複と欠番が 0 だった（この PC で実測）。GUID だけの案は簡単だが、途中の記録が消えた事に気付けず、プログラム §4 の「単調な試行番号」「欠番」を満たさない |
| D3 | 1 本の JSONL でなく、試行と event ごとの file | 途中で切れた書込みがその試行だけに閉じ、未解決が一覧で見える |
| D4 | 一巡の ID は引数でなく環境変数。検査は記録の module、読む所は `Enter` の前 | 引数だと、見張り・全回帰・基盤の転送と、`UnityChecks.psm1` の argv の厳密な照合を変える。どの入口も子に環境を継ぐ。前の値の残りで束ね違える危険はあるが、`round` は束ねる手がかりで、採用の根拠は head・差分・argv の側にある |
| D5 | 対象の test ID ごとの開始は書かず、1 起動に 1 つの開始と `filter` を書く（プログラム §4 の「対象ごとに開始を残し」からの変更） | runner は Unity が動くまで、filter に当たる ID を知らない。推測して書くと N5 に反する。未解決の試行の読み方（当たりうる全部）を §2.4 に決めた |
| D6 | 版・`Unity.exe`・project lock の失敗は試行に数えない | Unity を起動していない。理由つきの failed step は今どおり残る。プログラム §4 の「許可後の project lock 失敗による未起動とは分けて検査する」は、failed step の `process.startedAt=null` で見分ける。記録も step も無ければ、起動の有無は不明と読む |
| D7 | Git の状態を採れなくても起動する。start を書けなければ起動しない | 前者は記録が「分からない」と言えるので、読み手が採用しないで済む。後者は起動の事実そのものが失われる |
| D8 | 未追跡 file は件数だけ | 中身の hash は大きな file で slot を長く持つ。0 でない試行は、読み手が候補までに留める |
| D9 | `step.json`・`run-slot.json` の形と、順番待ちの module を変えない | 閉じた key で照合する読み手がある。`invocationId` と `outputDirectory` で両方向に引ける |
| D10 | 権限は置き場の継承のまま。秘密は書かない | 中身は path・argv・commit で、今の step と同じ種類である |
| D11 | 読み手を作らない | プログラム §9.2 が書き手と読み手を分けている |

プログラム §4 の表の残りの語: 「中断」は終了コードと step の `status` で読む。「必要な復元情報」は patch の採取と一体なので VR-1 が持つ。

### 2.7 スライス分割の判断

検討した契機は、読み手、一巡の宣言、`-executeMethod` の batch の記録の 3 つ。どれも含めない。読み手は VR-1 の照合の形が決まらないと決められない。宣言は、その記録を使う計画が文章で持つ（予算だけは VR-2）。batch は起動の経路が別で、終端の意味（build の成果物）も違う。書き手をさらに分ける（開始だけ先に入れる）と、全部の試行が未解決に見える期間ができるので分けない。

### 2.8 答えない問いと known limits

| 問い・限界 | 所有 |
|---|---|
| 記録の無い起動の検出。この変更の無い branch の runner は、同じ順番待ちを使っても記録を残さない。手動・batch・Editor の起動も同じ | VR-1（経路外の可能性を排除できなければ保留） |
| 末尾の記録が外から消された時の検出（途中の欠番は見える） | VR-1（一巡の引渡しで末尾の番号を固定する） |
| 起動の後の作業ツリーの変更、patch の中身と言明の対応 | VR-1（§4 の patch の採取） |
| `source` に見えない変更: ignore 対象の file（`unity/Packages/` の埋め込み package、`unity/Assets/OsmPlaySnapshot/` を含む）、`assume-unchanged`・`skip-worktree` の file、改行だけの違い | VR-1（採用の時に実体を照合する） |
| 別の Windows ユーザー・別の PC の試行 | 対象外（順番待ちの保証の範囲と同じ） |
| 予算の予約・消費 | VR-2（同じ `invocationId` を参照する。予約は許可の時で、番号より先に決まる） |

- 停止規則: 進める最低条件を満たし、致命的な反証が無ければ GO で終える。最低条件が未達のまま終えない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: 自分が起こした Git とその子孫のほかは process を止めない。handle を継承させない。test で `Task.Delay` / `Thread.Sleep` を使わない。path 予算の対象は repo と出力先で、置き場の path は Unity が開かないので対象外。
- 未決事項: なし

## 3. 責務マップ

| file | 責務と変更の理由 | 今の行数 → 増分 |
|---|---|---|
| `tools/Harness/UnityRunLedger.psm1`（新規） | 記録の形、番号、`CreateNew` の書込み、Git の状態の採取、一巡の ID の検査。順番待ちと test の合否を知らない | 0 → 約 180 |
| `tools/run-tests.ps1` | いつ書くか、終端の事実（outcome・process・step）。provider に記録の口を足す。起動の呼び出しが**失敗した**印を `Invoke-UnityTestProcess` の結果に足す（印が無ければ `exit-unconfirmed`。結果ごと失われた時も安全側になる） | 385 → +約 50 |
| `tools/Harness/tests/UnityRunLedger.Tests.ps1`（新規） | module の test（番号・1 度だけの書込み・Git・子の process） | 0 → 約 220 |
| `tools/Harness/tests/UnityTestRunner.Tests.ps1`、`UnityObservation.Tests.ps1` | runner の側の test。偽の provider に記録の口を足す | 643 → +約 170、数行 |
| `.github/workflows/offline-checks.yml` | 新しい test の step を 1 つ足す | +2 |
| `tools/offline-test-matrix.json` | Harness の入力の `reviewedDigest` を更新する | 1 行 |
| `tools/Harness/README.md` | 置き場・形・読み方・known limits を、順番待ちの節の後に足す | +約 20 |

依存は `run-tests.ps1` → `UnityRunLedger.psm1` の一方向で、`UnityRunSlot.psm1` とは互いに知らない。`run-tests.ps1` は 435 行前後で警報に届かない。`UnityTestRunner.Tests.ps1` は 500 行を既に超えており、同じ偽の runner の部品を使う同じ対象の test なので分割しない。asmdef・Unity 側の code の変更は無い。

## 4. 実装計画

1. `UnityRunLedger.psm1` と `UnityRunLedger.Tests.ps1`。Git は `ProcessStartInfo` で起こし、標準出力の byte 列を読みながら hash する（PowerShell の文字列に戻さない）。実行 file と期限は test が差し替えられるようにする。
2. `run-tests.ps1`: provider（`New-UnityRunSlotProvider`）に記録の口を足す → `Enter` の前に一巡の ID を検査 → 許可の後に Git の状態 → project lock の確認 → 起動の直前に開始 → `OnStarted` で実起動 → step の保存の後と、保存の失敗の catch で終端。
3. 偽の provider、README、workflow の step、digest の順に直す。digest は対象を commit した HEAD で `pwsh -NoProfile -File tools/offline-test-scope.ps1 -PrintHarnessDigest` を流して得る。

- Phase A へ差し戻す条件: 順番待ちの module の変更が要る、`step.json` か `run-slot.json` の形の変更が要る、入口の引数の変更が要る、記録の欄か outcome の意味を変える。
- 対象外を維持する方法: 読み手・集計・削除の command を足さない。`Scenario*.psm1`、`watch-unity-run.ps1`、`UnityChecks.psm1` を変更しない。

## 5. テストとレビュー計画

- 単体テスト・判定必須テスト: §2.5 の表。`pwsh -NoProfile -File tools/Harness/tests/<名前>.Tests.ps1` を、新しい `UnityRunLedger` と、既存の 7 本（`UnityTestRunner`・`UnityObservation`・`UnityRunSlot`・`WatchUnityRun`・`ScenarioUnity`・`UnityGate`・`RegressionGateTiming`）。
- 差し戻し中の起点: `UnityRunLedger` と `UnityTestRunner` の 2 本。
- offline .NET の証拠の出所: `なし`（.NET の検査を持つ受け入れ条件が無い。上の 8 本は PowerShell の test で、判定の担当が Windows の手元で流す）。
- 15 分以上の実行: 全回帰ゲート 1 回（実績は約 40 分）。他は `なし`。
- 誤った実装の patch（file は判定 C の担当が言明から書く。どれも Unity を起動しない）:

| patch | 言明 | AC | 赤になる test |
|---|---|---|---|
| P1 | 開始の記録を Unity の起動の後に書く | AC1 | `ledger-start-precedes-launch` |
| P2 | start の file の書込みの失敗を標準エラーに出して起動を続ける（置き場を作れない失敗では止まる） | AC1 | `ledger-start-failure-refuses-launch` |
| P3 | 番号を start の file の件数 + 1 で決める | AC2 | `ledger-numbers-are-unique-and-monotonic` |
| P4 | launched を、終端を書く時にまとめて書く | AC3 | `ledger-end-follows-exit-not-slot-release` |
| P5 | slot を返す時に end を書く | AC3 | `ledger-end-follows-exit-not-slot-release` |
| P6 | outcome を `StartedAt` の有無と終了コードだけで決める（Close の例外で `not-launched` になる） | AC4 | `ledger-end-records-outcome` |
| P7 | 札を取る前に Git の状態を採る | AC6 | `ledger-source-is-taken-after-permit` |
| P8 | `rev-parse` の終了コードだけを見て、`diff` の失敗を差分なしと書く | AC7 | `ledger-source-failure-is-not-clean` |
| P9 | end の書込みの例外を、どの層でも捕まえない | AC8 | `ledger-late-write-failure-is-not-fatal` |

- 全回帰ゲートの適用除外: なし（適用する）。Unity 側の code は変わらないが、全 run が通る runner の変更で、起動の直前に新しい失敗の経路が入る。プログラム §9.2 の「実際の Unity を新規に流す前提では進めない」は VR-L の証明についての制約で、AC1〜AC10 は実の Unity に依らない。
- 全回帰ゲートの実行条件: 標準の入口 `run-regression-gate.ps1 -OutputRoot <空の出力先>` で 1 回（中で見張りと `-WithGraphics` を使う）。
- 統合・Unity テスト: 専用の起動はしない。本物の既定の置き場を通るのは全回帰の run だけなので、その run の 3 つの記録を確かめ、揃わなければゲートの合否と別に B へ戻す。
- 操作・実行時・目視条件の検証経路: 該当条件なし。
- 未知の操作経路の疎通結果: なし（この PC で、Git の 3 つの呼び出しは合計約 0.25 秒、20,000 file の列挙は約 0.3 秒、書込みは約 10 ms）。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし（合否は test の結果で決まる）
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`
- A0/A1 主担当・モデル・ベンダー: Opus 5.6・Anthropic
- 独立レビュー・証拠の監査の担当: 計画・実装・発見 C に関わらない新しい session（未定）
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は同じ系列の新しい session で行った。共通の盲点がありうる。

### 5.1 A2 の独立レビューと A3 の採否

入力は base 823dcc0a の clean な detached checkout と、この文書の固定 copy。担当はどれも起草に関わっていない新しい session（Opus 5.6・Anthropic）。A3 の統合は主担当。

| 巡 | 観点 | 入力の sha256 | 結果 |
|---|---|---|---|
| 1 | 目的（目的・利用者の原文だけ） | 6c87c895e6a1abd5ef51ddaa1716e217854746ffc345b3b23d4d10387c51c8ac | 最低限の観測は G1〜G3 と一致。文言の指摘 1 件（H1） |
| 1 | A0 だけからの代替構成（目的の担当が、回答の後に） | ec1bad816dd8846aa9df3d3f1e992d13504f533a36de1daf219bcddde514bead | 起動の直前に runner だけが書く構成 |
| 1 | アーキテクチャゲート | 724aa931b80192f05a2567876f46a786db745f777d47b4b4d6b1f3222fbddb4b | 阻害 1、直すと良い 7 |
| 1 | 反例と判定の答え分け | 同上 | 阻害 6、直すと良い 7 |
| 2 | アーキテクチャゲート（revision 2） | 331d5b26ad07ef8921fc3762a85771ee1c7418757158ae51115f0c2344c3e0d5 | 阻害なし。文言 3 |
| 2 | 反例と判定の答え分け（revision 2） | 同上 | 阻害 1、直すと良い 5。番号の採り方を破る順序は見つからなかった |
| やり直し | 目的（改訂後の目的・利用者の原文だけ。初稿も A0 も読んでいない新しい担当） | b24c6b1d1ba6cb3a588fbfb78f954e336acfb51c8c46eacb357dcd6d79c07406 | 最低限の観測は G1〜G3 と §2.4 で満たす。文言の指摘 4 件（H2） |

**採否（1 巡目）。** 初稿（revision 1）は、開始の記録を順番待ちの module の `permit.lock` の中で書く設計だった。

| 指摘 | 採否 | 反映 |
|---|---|---|
| lock の中の Git で待ちの上限の契約が破れる（アーキテクチャ・反例の両方） | 採用。さらに代替構成に寄せ、起動の直前に runner が書く形へ改めた | D1、§2.4、AC8 |
| 連番を捨てて GUID だけにする（代替構成） | 不採用。欠番が見えなくなり、プログラム §4 を満たさない | D2 |
| 値が失われた起動を `not-launched` と書く、finally で end を書く | 採用 | N4、outcome、AC4、P6 |
| `diff` だけの失敗、head と差分の食い違い、採取の時点、期限と大きな差分、`GIT_*` の環境 | 採用 | N5、`source`、AC6、AC7、P7、P8 |
| launched と欄の中身を見る AC が無い | 採用 | AC3、AC10、P4 |
| 「終わった」の読み方、XML の無い試行の対象、進行中との区別 | 採用 | §2.4 の読み方 |
| 宣言を VR-2 が持つように読める、「中断」「復元情報」の行き先 | 採用 | §2.6 の末尾、§2.7 |
| slot を使う他の driver がある、という理由は事実でない | 採用（理由ごと削除） | D1 |
| test を別 file にしない理由が成り立たない（digest の更新で既に全検査が選ばれる） | 採用。code で確かめた | §3 |
| 未追跡 file の名前の digest と `releaseReason` は使われない | 採用（削除） | §2.4 |
| 全回帰は標準の入口で流し、記録が揃うかを見る | 採用 | §5 |
| 差分の本文を保存する、終了の後にもう一度採る（代替構成） | 不採用。前者は patch の採取（VR-1）と重なる。後者は Unity 自身の書換えで差が出るので、答えを変えない | §2.8 |

**採否（2 巡目）。** 9 件とも採用した。

| 指摘 | 反映 |
|---|---|
| 期限で Git の親だけを止めると、本体が残って runner が止まり続ける（阻害。この PC の `git` で実測） | `source` の期限の扱い、AC7 |
| 比べる 2 つの run は GUID が違うので、AC8 が必ず不成立になる | AC8 |
| 一巡の ID の渡し忘れ、不正な ID で step を残さない実装、既定値の誤りが通る | AC9、AC10 |
| Git の時間で、project lock の確認と起動の間が開く | 順序を改めた（§2.4、§4） |
| D6 の理由、VR-2 が参照する ID、起動の失敗の印の向き | D6、§2.8、§3 |

3 巡目は行わない。2 巡目の直しは、指摘した担当が示した案をそのまま入れた物で、書き手・番号・outcome の設計を変えていない。外部計画レビューが、直した後の版を見る。

**採否（外部計画レビュー、revision 3 = `5f043523`）。** [所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/374#issuecomment-8166840410) は阻害 1・非阻害 1 で、両方を採用した。

| 指摘 | 採否 | 反映 |
|---|---|---|
| 上位の repo の HEAD を、対象の版として `observed` と書ける（阻害、N5・AC7） | 採用。一時の repo で再現した。通常の経路では起動前の path 予算の検査が先に止めるが、順番待ちの間に `.git` が消えた時は止まらず、採取の契約を別の検査に頼らせない。`--show-prefix` は path の表記の違いに左右されない | N5、`source`、AC7 |
| step の保存の後に hash だけ取れない場合の扱い（非阻害、AC8） | 採用。end を残さず、marker と終了コードを変えない | §2.4 の失敗の扱い、AC8 |

H2 は「現行のままで支障ない」との所見だった。A2 の再レビューはしない。どちらも読めない・分からない側へ倒す条件を 1 つ足しただけで、書き手・番号・outcome・順序を変えていない。[再レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/374#issuecomment-8166953739)（revision 4 = `9a1afd4e`）は、2 件の解消と、追加の阻害指摘が無い事を確認した。

**H1（owner の裁定）。** 目的の文言は「1 回ごとに」が全経路の約束に、「防ぐ」が過大な約束に読める、という指摘。owner が 2026-12-29 に、主担当の推奨した文言への変更を承認した（§1）。

**H2（owner の裁定。現行のまま）。** 主担当は現行のままを推奨し、owner が 2026-12-29 の凍結で、文言を変えずに承認した。改訂後の文言への指摘 4 件は、どれも本文の契約で既に決まっている。目的の欄にもう一度書くと、同じ事実が 2 か所になる。

| 指摘 | 決めてある所 |
|---|---|
| 確認できた結果（成否）も残すのかが読めない | end の `step.status`・`step.exitCode`（§2.4） |
| 終了と結果は別の事実 | end の `outcome`・`process` と `step` は別の欄（§2.4） |
| 対象の code が commit だけと読める | `source` の差分の digest と未追跡の件数（§2.4） |
| script を通らない起動や、記録の失敗は残らない | 記録の無い事の読み方（§2.4）と §2.8。start を書けなければ起動しない（N1） |

「起動前の検査で止まった場合を含むか」は D6（含まない）、「後での期間」は §2.4 の保持（消さない）で決めてある。

## 6. Phase B 実装結果

- 実装: §4 の順に行った。`UnityRunLedger.psm1`（記録の形・番号・書込み・元の版の採取・一巡の ID の検査）、`run-tests.ps1`（書く時点と終わり方の判断）、§2.5 の test（L 8 本、R 11 本）、既存の test の偽の provider、README の節、workflow の step、`reviewedDigest`。
- 確認（offline だけ。どれも終了コード 0・失敗 0）: `UnityRunLedger` 8 件、`UnityTestRunner` 47 件（既存 36 件を含む）、`UnityObservation` 16、`UnityRunSlot` 16、`WatchUnityRun` 22、`ScenarioUnity` 31、`UnityGate` 21、`RegressionGateTiming` 9。既存の 7 本は変更前にも流し、全部通っていた。`contract-audit` errors 0、`docs-audit` errors 0（warnings 7 は既存）、`offline-test-scope.tests.ps1` 451 件。後の 6 本は commit の直前の作業ツリーで流し、その後の変更は `reviewedDigest` の 1 行だけ。
- 差分 0 の確認: `UnityRunSlot.psm1`、`UnityRunSlotPolicy.psm1`、`UnityChecks.psm1`、`Scenario*.psm1`、`watch-unity-run.ps1`。`step.json`・`run-slot.json` の形と入口の引数も変えていない。test の後に、本物の置き場は作られていなかった。
- HANDOFF との差: 契約・条件・outcome の意味に差は無い。行数だけが §3 の見積りを超えた。`run-tests.ps1` は +71（456 行。記録の失敗の扱いを 4 つの小さい関数に分けた）、`UnityRunLedger.Tests.ps1` は 416 行、`UnityTestRunner.Tests.ps1` は +311 行（見積りは +約 50、約 220、+約 170）。
- 範囲外で見つけた事（直していない。[issue 375](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/375)）: `UnityTestRunner.Tests.ps1` と `UnityObservation.Tests.ps1` の `-Filter` は効かず、常に全件が流れる（`run-tests.ps1` を読み込む時に、同名の引数の既定値で空に戻る）。新しい `UnityRunLedger.Tests.ps1` は、読み込みの前に値を写して避けた。
- 外部実装レビュー: [所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/374#issuecomment-8167816873)（読んだ head は `a84cf14147723715b1f306f99d39fe91e4bcf7b9`）は阻害なし、軽微 1 件。採用した。Git の読み取りと終了が済んだ後に期限を過ぎると、残り 0 の待ちが成功を返し、`observed` になりえた（§2.4 の「合計 30 秒を超えたら」とのずれ）。返す直前に経過時間を確かめ、`ledger-source-has-a-time-limit` に、済んだ後に過ぎた場合を足した（直す前の code で赤、直した後で緑）。修正の後に `UnityRunLedger` 8 件と `UnityTestRunner` 47 件を流し、失敗 0。他の 6 本は流し直していない。
- 未実行: Unity の test・Build、本物の既定の置き場への書込み、実の console の Ctrl+C、誤った実装の patch（P1〜P9）。
- implementation head commit: 42474e7d0d9485d89a83a2f1edd18ab60a274256
- Phase B 担当・モデル・ベンダー: Opus 5.6・Anthropic

### 動作確認

対象なし（操作・実行時・目視の条件が無い）。

## 7. Phase C

### 発見 C

- 種別: 発見。GO / NO-GO の判定はしていない。対象は implementation base から implementation head（`42474e7d0d9485d89a83a2f1edd18ab60a274256`）までの差分。開始の照合は一致した（引き継ぐ commit は `05d77482424aa1d94ca189346ff90623a0249a9c`、作業ツリーは clean、implementation head からの差分はこの文書だけ）。
- 使用した evidence bundle: 未生成。固定した commit の差分と、下の機械検査・offline の test を入力にした。
- 現在の問いを阻害する findings: **0 件**。
- 構造適合: 適合。
  - 記録の形・番号・書込み・採取・ID の検査は module、書く時点と終わり方の判断は `run-tests.ps1` に在り、§3 のとおり。依存は一方向で、`UnityRunSlot.psm1` とは互いに知らない。
  - `UnityRunSlot.psm1`・`UnityRunSlotPolicy.psm1`・`UnityChecks.psm1`・`Scenario*.psm1`・`watch-unity-run.ps1` の差分は 0。入口の引数、`step.json`・`run-slot.json` の形も変わっていない。
  - 行数は見積りを超えたが、`run-tests.ps1` は 456 行で 500 行に届かず、増えた分は記録の失敗を合否から切り離す小さい関数である。`UnityTestRunner.Tests.ps1` は 954 行で、分割しない理由は §3 のまま成り立つ（偽の runner の部品を共有する）。
- 不変条件を code で追った結果（どれも破る順序は見つからなかった）:
  - N1: 開始の記録は `Invoke-UnityTestProcess` の直前で、失敗は投げて起動に進まない。口の欠けた provider も起動の前に止まる。
  - N2: 最大は 3 種の file 名から採り、一意は `CreateNew` だけで守る。採り直すのは「既に在る」の時だけで、他の失敗は投げる。
  - N3・N4: 終端は finally から呼ばれない。`not-launched` は起動の呼び出しの例外だけに付き、Close の例外で結果ごと失われた時は `exit-unconfirmed` になる。
  - N5: 採取は許可の後で、差分は得た SHA と比べる。3 つの呼び出しのどれかの失敗・prefix・期限の超過で全体が `unavailable` になる。
  - N6: 起動の後の記録の例外は、書く所で止まる。step の保存の後に外側の catch へ入っても、保存の失敗とは書かない。Git の待ちと、止めた後の待ちには上限が在る。
- 誤った実装の patch の言明の読み（赤にならない理由を示せた言明は無い。名指しの test はどれも §5 の 2 本の file に在り、file ごと流すので必ず選ばれる。確かめたのは code の読みだけで、patch は作っていない）:

| patch | 赤になる経路 | patch を書く時の注意 |
|---|---|---|
| P1 | 偽の Starter の中で見る file 名が空になり、`records at launch` で落ちる | なし |
| P2 | `file` の場合に Starter が呼ばれ、`Unity was started` で落ちる。その前の `root` の場合は、言明のとおり止まるので通る | 置き場を作れない失敗は止めたままにする |
| P3 | start が 1 件・最大が 5 の置き場で番号が 2 になり、`number after a gap` で落ちる。並行の部は、衝突の採り直しが残れば通りうる | なし |
| P4 | slot を返した時点の一覧に launched が無く、`at release` で落ちる | なし |
| P5 | end を返却の前に書けば `at release` の一覧で落ちる。返却の後に書けば一覧は通るが、その時点では終了コードが無いので、残る end の `outcome` が `exited` にならず落ちる | 終了コードを作って `exited` と書かない（言明に無い誤りが混ざる） |
| P6 | `close` の場合に `StartedAt` が初期値の `null` のままなので `not-launched` になり、落ちる | なし |
| P7 | 偽の `Enter` の中の commit より前の head になり、`source` の比較で落ちる | なし |
| P8 | 破損した index で `observed` になり落ちる。`ls-files` の失敗を見る形で書いても、`diff` だけが失敗する偽の Git の場合で落ちる | なし |
| P9 | `end` の場合に、外側の catch が受ければ `StepPath` が失われて落ち、そこでも受けなければ例外が test まで届いて落ちる | step の保存の失敗を受ける外側の catch も「どの層でも」に含む |

- 後続スライスへ移送する findings（どれも凍結済み条件・常時契約への違反ではない。この slice で直さない）:

| # | severity / category | 内容 | 送り先 |
|---|---|---|---|
| F1 | 低 / obvious | `docs/README.md` が「実装は未着手」、`VERIFICATION_REUSE_PROGRAM.md` §0 が「次は VR-L の Phase B」のままで、実装済みの現況とずれている | Phase D の harvest（§0 の harvest 先を更新する時に直す） |
| F2 | 低 / semantic | D6 は、project lock による未起動を failed step の `process.startedAt=null` で見分けるとしているが、Close の例外で結果が失われた起動の step も同じ `null` になる（base からの挙動）。step だけでは分けられず、同じ `invocationId` の start の有無を見る必要が在る。記録の側は `exit-unconfirmed` と正しく書く | VR-1（読み手の照合の規則） |
| F3 | 低 / semantic | `ledger-source-has-a-time-limit` は、子の pwsh が 6 秒の期限の内に起動して PID を書く事を前提にする。遅い runner では、実装が正しくても落ちうる（隠れる方向ではない）。手元では余裕が在った | CI で落ちた時に、期限を見直す |

- 実行したテストコマンド（`pwsh -NoProfile -File tools/Harness/tests/<名前>.Tests.ps1`、Filter なし。対象は §5 の 8 本。外部レビューの後の修正が最後の head なので、B が流し直していない 6 本も含めた）と結果: `UnityRunLedger` 8、`UnityTestRunner` 47、`UnityObservation` 16、`UnityRunSlot` 16、`WatchUnityRun` 22、`ScenarioUnity` 31、`UnityGate` 21、`RegressionGateTiming` 9。どれも終了コード 0・失敗 0。後の 6 本は同時に流した。判定の証拠には使わない。
- 機械検査: `contract-audit` errors 0・warnings 0、`docs-audit` は違反なし・警告 7（B の記録と同じ件数）。`offline-test-scope.ps1 -PrintHarnessDigest` の値は `reviewedDigest` と一致した。
- その他の観測: この checkout で既定の採取を 1 回流すと `observed`・456 ms だった。test の後に、本物の置き場 `UnityRunAttempts` は作られていない。
- 判定必須のうち未実行: P1〜P9 の patch の run（判定 C が行う）。§5 の 8 本も、判定の証拠としては判定 C が流す。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし（Unity は起動していない）。
- 未確認事項: 実の console の Ctrl+C、電源断、disk の満杯、LFS の filter の失敗（§2.2 と同じ）。この head の CI の Offline checks は、見た時点で実行中だった。
- 担当・モデル: 実装に関わっていない新しい session、Opus 5.6・Anthropic（実装と同じ系列なので、共通の盲点がありうる）。独立レビューの所見は見ていない。

### 判定 C

- 種別: 判定。**GO**（AC1〜AC10 が全部成立。P1〜P9 は全部、名指しの test が赤）。対象は implementation base から implementation head（`42474e7d0d9485d89a83a2f1edd18ab60a274256`）まで。開始の照合は一致した（引き継ぐ commit は `2a7935daa668af3d7a5e2d0588099d99ba3df2a6`、作業ツリーは clean、implementation head からの差分はこの文書だけ）。
- 使用した evidence bundle: §0 の取得案内の包み（90 file）。implementation head の軽量 tag は `evidence/vr-l-run-ledger/1`。
- patch を当てない run（head の detached worktree。`pwsh -NoProfile -File tools/Harness/tests/<名前>.Tests.ps1`、Filter なし。どれも終了コード 0・失敗 0）: `UnityRunLedger` 8、`UnityTestRunner` 47、`UnityObservation` 16、`UnityRunSlot` 16、`WatchUnityRun` 22、`ScenarioUnity` 31、`UnityGate` 21、`RegressionGateTiming` 9。

| AC | 結果 | 根拠（名指しの test は全部 PASS） |
|---|---|---|
| AC1 | 成立 | `ledger-start-precedes-launch`、`ledger-start-failure-refuses-launch`。P1・P2 が赤 |
| AC2 | 成立 | `ledger-numbers-are-unique-and-monotonic`、`ledger-records-are-write-once`。P3 が赤 |
| AC3 | 成立 | `ledger-end-follows-exit-not-slot-release`、`ledger-killed-runner-stays-unresolved`。P4・P5 が赤 |
| AC4 | 成立 | `ledger-end-records-outcome`、`ledger-stopped-runner-writes-no-end`。P6 が赤 |
| AC5 | 成立 | `ledger-start-call-failure-is-not-launched`、`ledger-preflight-failure-is-not-an-attempt` |
| AC6 | 成立 | `ledger-source-describes-tracked-changes`、`ledger-source-is-taken-after-permit`。P7 が赤 |
| AC7 | 成立 | `ledger-source-failure-is-not-clean`、`ledger-source-has-a-time-limit`。P8 が赤 |
| AC8 | 成立 | `ledger-late-write-failure-is-not-fatal`、既存の 7 本。`UnityRunSlot.psm1`・`UnityRunSlotPolicy.psm1` は base と head の blob が同じ。P9 が赤 |
| AC9 | 成立 | `ledger-round-comes-from-environment`、`ledger-invalid-round-stops-before-queue` |
| AC10 | 成立 | `ledger-default-provider-writes-three-records`、`ledger-defaults-match-contract` |

- patch の run（§5 の言明から判定 C が書いた。どれも終了コード 1。当てた後の差分と、戻した後の clean を確かめた）:

| patch | 名指しの test が落ちた所 | 同じ run で他に赤になった test |
|---|---|---|
| P1 | 起動の時点の記録が空 | `ledger-start-failure-refuses-launch`、`ledger-start-call-failure-is-not-launched`（開始が起動の後に移った結果） |
| P2 | `file` の場合に Unity が起動された（`root` の場合は止まった） | なし |
| P3 | `number after a gap` | なし |
| P4 | slot を返した時点に launched が無い | `ledger-stopped-runner-writes-no-end`（同じ理由） |
| P5 | slot を返した時点に end が在る | `ledger-end-records-outcome`、`ledger-stopped-runner-writes-no-end`、`ledger-start-call-failure-is-not-launched`、`ledger-default-provider-writes-three-records`（end が step の保存より前になった結果） |
| P6 | `close` の場合が `not-launched` | なし |
| P7 | `source` が、待つ間の commit より前の head | なし |
| P8 | 破損した index で `observed`・差分なし | なし |
| P9 | `end` の場合に、書込みの例外が test まで届いた | なし |

- 流し方の、引継ぎ票との差: 票は test と patch の run を 1 本ずつとしていた。所要を縮めるため、重なると偽の赤になりうる `UnityRunLedger`（head、P3、P8）だけを単独で流し、残りは同時に流した。patch は 1 本ごとに別の checkout（head の sparse な clone）に当てた。凍結した条件（§2.5・§5）は流し方を決めていない。head の側は全部通り、patch の側の赤は、どれも patch の誤りで説明できる。
- 機械検査（head）: `contract-audit` 違反なし、`docs-audit` 違反なし・警告 7。
- 構造適合: 発見 C の結果から変わる事は無い。判定では、runner・記録の module・名指しの test を読み、test が §2.5 の条件の観測になっている事を確かめた。
- 現在の問いを阻害する findings: **0 件**。後続スライスへ送る新しい findings: なし。
- 判定必須のうち未実行: なし。Unity は起動していない。本物の置き場 `UnityRunAttempts` は、run の前にも後にも無い。
- 未確認事項: §2.2 と同じ（実の console の Ctrl+C、電源断、disk の満杯、LFS の filter の失敗）。本物の既定の置き場への書込みは、全回帰ゲートの run で見る。
- 担当・モデル: 計画・実装・発見 C・独立レビューに関わっていない新しい session、Opus 5.6・Anthropic（実装と同じ系列なので、共通の盲点がありうる）。

### 全回帰ゲート

- 状態: **不成立（owner 受容、`3f9b81258be1b3a6a8cf35a0d98ebc9557d9b818`）**。落ちた 1 件は、run の後に `develop` へ入った [PR #368](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/368) が原因を調べて直した失敗と同じだった。流し直していない。
- **owner の受容（2026-12-29）:** 進行役が PR #368 との照合を始めた所で、owner が「同じだったら受容で」と指示した。照合の結果は次のとおりで、同じと判断した。
  - PR #368 の全回帰（`8be49d9c9411330816fe46ca1400e5dddd1a5754`）で落ちた 4 件は、全部 `ContentSceneLoadWidthTests` の `MeasuredSceneLoadGateTests.Ends`（600 回の yield で打ち切る待ち）だった。今回と class・待ちの helper が同じである。
  - 修正の `70c315cf9d65ca873b6649ea5be2b43a501e13c4` は 4 つの test の待ちを直し、`AdoptionAndCloseDuringTwoLoads_BothEnd` は `(False)` の経路だけを変えている（`(True)` は合格していた）。今回落ちた所（預かりが拒まれるのを待つ `Rejects` の呼び出し）の直前に、完了を待つ処理を足している。修正の後、この class の 19 件は全部通った。
  - この PR の base（`823dcc0a36f94ddad55a4e5385c880db33c10998`）でも、同じ class の 3 件が同じ message と stack で落ちる事を PR #368 が確かめている。この PR は `unity/` を変えていない。
  - 限界: PR #368 の落ちた 4 件の名前は、修正の差分と記録の文から読んだ。元の XML は、この PC の手の届く所に見つからず、開いていない。
  - 下の「受容できない理由」と「推測」は、照合の前の実行担当の記録である。製品の待ちが終わらない可能性は、PR #368 の調査（製品の経路を変えずに test の待ちだけで直った）で小さくなった。
- 開始の照合: 一致した（HEAD は引き継ぐ commit と同じ、作業ツリーは clean、implementation head からの差分はこの文書だけ）。起動の前に、batch の `Unity.exe`・他の `run-tests.ps1`・重い検査は無く、`UnityRunAttempts` も無かった。run の間、HEAD と作業ツリーは変わっていない。
- コマンド: `OSM_UNITY_ROUND=vr-l-gate-1` を設定した pwsh で `pwsh -NoProfile -File tools/Harness/run-regression-gate.ps1 -OutputRoot <checkout の外の空の directory>` を 1 回。
- 結果:

| 見た物 | 値 |
|---|---|
| `REGRESSION_WATCH_EXIT` | 0（`runner-exited`） |
| step | `status=failed`、`exitCode=1`、空 filter、`withGraphics=true`、compile error 0 |
| step の `failure` | 「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」の 3 行だけ |
| XML | total 5535 / passed 5466 / failed 1 / skipped 68 / inconclusive 0。root の result は `Failed` |
| 終了の仕方 | 自然終了（`forcedStop=false`、slot の返却は `unity-exited`）。終了コード 2 で、`unity.log` に `Exiting with code 2 (Failed). One or more tests failed.` が在り、crash の記録は無い。終了 stall は起きていない |
| 所要 | 見張り 2,564 秒（約 43 分）、Unity 2,559 秒、XML 2,327 秒、順番待ち 0.3 秒 |
| 計時 | attempt ID `e88c2084-d747-4c7b-bd67-457cdc9d3fee`。保存は成功（`measured`） |

- 落ちた test: `OneStarMaker.Tests.AssetManagement.ContentSceneLoadWidthTests.AdoptionAndCloseDuringTwoLoads_BothEnd(False)`。message は「待ちが終わらない」（Expected True / But was False）、位置は `MeasuredSceneLoadGateTests.cs:183`（`Ends`）← `ContentSceneLoadWidthTests.cs:327`（`Rejects`）← 同 214 行。0.094 秒で落ちた。同じ class の他の 18 件は、`(True)` を含めて通った。
- 受容できない理由（`flow.md` の「既知の失敗の受容」）:
  - 1 は満たす: このスライスの受け入れ条件・常時契約の不成立ではない。
  - 2 は満たさない: 前の run に同じ signature の失敗が無い。前のゲート（`0d2b78db`、この test を含む 5535 件）は failed 0 だった。
  - 4 は満たさない: 結べる既知の課題が、文書にも Issue・PR の検索にも見つからなかった。
- 分かっている事: `unity/` の差分は、前のゲートの `0d2b78db` からも、このスライスの base からも 0 件。同じ code で通った run と落ちた run が在るので、この test の結果は毎回同じではない。
- 推測（確かめていない）: `Ends` は最大 600 回の yield で待つ。同じ file の `HeldWait` の説明は、継続が届く時は thread の都合で変わり、決めた回数の yield では見終えてしまうと書いている。同じ理由で、預かりが拒まれるより先に 600 回を使い切った可能性が在る。製品の側の待ちが本当に終わらない場合も、同じ message になるので、まだ除外できない。
- 流し直しの形への注意: `Ends` は `MeasuredSceneLoadGateTests` と共有の helper なので、ここを直すと `flow.md` の「落ちた class だけを流し直す」の条件に当たらず、全件になる。原因を説明できないまま単独で通っただけの時も、全件になる。
- 試行の記録（本物の置き場の試行 1 番）: **3 file が揃い、§2.4 のとおりに読めた**。ゲートの不成立とは別の結果で、記録の側に B へ戻す事は無い。

| 照合 | 結果 |
|---|---|
| file | `00000001` の start・launched・end だけ。共通の欄と `invocationId`（run の directory 名）が 3 つで一致 |
| `source` | `observed`、`head` は流した head、`trackedDiffSha256=null`、`untrackedCount=0` |
| `round` | `vr-l-gate-1` |
| `argv` と条件 | `argv` 10 個が step と実際の path に一致。`filter` は空、`EditMode`、`withGraphics=true`、`checkoutRoot`・`outputDirectory` も一致 |
| process | `runner.pid` は見張りの記録と一致。`unityPid` と `startedAt` は launched と end で一致し、起動の後に CIM で見た Unity（親は runner）とも一致 |
| `outcome` | `exited`、終了コード 2（step の値と同じ） |
| `step` | `saved=true`、`path` は今回の `step.json`、`sha256` は file の実の値と一致、`status=failed`・`exitCode=1` も一致 |
| 書いた時 | start と launched は Unity の実行中に既に在り、end は無かった。end は slot の返却の 1.3 秒後 |

- 証拠: 原本と 3 file の写しの 20 file を `evidence stage` で保存し、取得して全件の一致を確かめた。取得した copy からの計時の再集計も通った。取得案内は `<UserProfile>/OneStarMaker/handoff-guides/regression-timing/e88c2084-d747-4c7b-bd67-457cdc9d3fee.md`（local、未昇格。別の session からの取得は未確認）。
- 担当・モデル: 実装に関わっていない新しい session、Opus 5.6・Anthropic。

## 8. Phase C'

- 独立レビュー: **完了（1 巡目、阻害 0 件）**。対象は発見 C と同じ base / head。入力は、所見を除いた固定の包み（凍結した計画、外部実装レビューの前の §6、完全な差分、T0・T1 の結果、head の source）だけで、PR・Git の履歴・§7 は読んでいない。
  - 確かめた事: N1〜N6・G1〜G4 を code と probe で追い、破る順序は見つからなかった。§5 の 8 本は全部失敗 0。P1〜P9 を言明から自分で書いて流し、9 件とも名指しの test が赤になった（判定 C の run の代わりにはしない）。
  - 後続へ送る物（どれも凍結条件・常時契約への違反ではない。この slice で直さない）:

| # | 内容 | 送り先 |
|---|---|---|
| R1 | `core.longpaths` の無い repo で、260 文字を超える未追跡 file は、`ls-files` が標準エラーに出して終了コード 0 で返り、`untrackedCount=0` の `observed` になる（再現済み） | プログラムの「VR-L から後続へ送る物」（Phase D の harvest）。README の既知の限界には、次に Harness を直す時に足す。扱いは VR-1 |
| R2 | 同じ変更でも、利用者の diff の設定や省略の長さで `trackedDiffSha256` が変わりうる（再現済み）。違う変更が同じ値になる方向ではない | 同上（digest の不一致を、中身の違いと読まない） |
| R3 | `ledger-source-has-a-time-limit` は、残った process を固定の印で探すので、同じ PC で重なると偽の赤になりうる。期限の無い実装では、赤にならず止まり続ける | test の改善（発見 C の F3 と一緒に扱う） |
| R4 | 元の版の採取 → project lock の確認、の順序を守る test が無い（逆にしても全部通る）。今の実装の順序は正しい | test の改善 |
| R5 | Git の途中の process だけが先に終わると、期限の後に孫が残りうる（code の読みだけ） | VR-1 の入力 |

  - 状態の文書が古い事（発見 C の F1 と同じ）と、`UnityTestRunner.Tests.ps1` の増え方も挙がった。前者は Phase D で直す。
  - 見られなかった範囲: Unity の test・Build、本物の置き場への書込み、実の console の Ctrl+C、電源断、disk の満杯、機械検査（Git の履歴が入力に無い）。
  - 担当・モデル: 計画・実装・発見 C に関わっていない新しい session、Opus 5.6・Anthropic。計画・実装と同じ系列なので、共通の盲点がありうる。
- 発見 C と独立レビューの突き合わせ: 食い違いは無い。両方が挙げたのは状態の文書の古さと、期限の test が環境に左右される事の 2 点で、どちらも阻害ではない。
- 証拠の監査: **PASS（1 巡目、阻害 0 件）**。対象は判定 C と同じ base / head と包み。監査の担当が取得案内だけで包みを取得した（検証付きの fetch が `passed`）。
  - 確かめた事: 19 run の head・file・終了コード・件数が凍結条件と合う。名指しの test 19 本が全部 `PASS`。P1〜P9 は言明の誤りだけを入れ、赤はその誤りによる。別に誤りの変種 18 本を head の写しで流し、17 本が対応する test で赤になった。
  - 後続へ送る物（凍結条件への違反ではない）: 既定の provider の test は既定値と同じ `EditMode` を渡すので、`platform` を固定で書く実装を見分けない（今の code は正しい。test の改善へ）。判定の `run.json` に pwsh・Git・OS の版が無い。
  - 見られなかった範囲: 包みの計画が凍結の commit と同じか（下の突き合わせで確かめた）、`reviewedDigest` と CI。
  - 担当・モデル: 計画・実装・レビュー・判定に関わっていない新しい session、Opus 5.6・Anthropic。同じ系列なので、共通の盲点がありうる。blind は充足。
- 判定 C と証拠の監査の突き合わせ（進行役）: 食い違いは無い。AC1〜AC10 の成立と P1〜P9 の赤は一致し、どちらも阻害 0 件。包みの計画の §1〜§5 は凍結の commit `08907100a681e958747e5f7a9a0b898fc09bbfb5` と同じである事を git で確かめた。`reviewedDigest` は発見 C が head で一致を確かめている。検証の後に code は変わっていない。未解決の阻害の指摘は無い。
- README を今は直さない理由: `tools/Harness/` は README も runner の入力と選別の digest に入り、直すと判定 C の限定 run と patch の全部が取り直しになる。節そのもの（置き場・形・読み方・既知の限界）は実装の commit で入っている。

## 9. Phase D

未着手。
