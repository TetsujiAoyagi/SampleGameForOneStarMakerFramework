# Unity の test run の PC 全体の順番待ち

## 0. メタデータ

- type: `slice`
- status: `C`
- branch: `claude/unity-run-queue`
- implementation base commit: `a64b9fe05be647f87613865371ec56d899b13a60`（`origin/develop`、2026-12-20）
- implementation head commit: `601ad93cdd4bf5aa7939f7a88d14a6724fba98e7`
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠。凍結前は `未凍結`）: owner（TetsujiAoyagi）、2026-12-20、Phase A revision 1（外部計画レビュー 1 巡目・2 巡目を反映したこの commit の本文）。根拠: 2 巡目の後に凍結すると owner が会話で指示した。同じ指示で owner は、Phase B から Phase D、マージ、後始末までを進行役に任せた（下の「owner が任せた範囲」）。
- risk: `high`（並行処理。PC の全 Unity test run の起動の順を変える）
- owner: root
- created: 2026-12-20
- expires: 2027-01-31
- harvest to: `tools/Harness/README.md`（順番待ちの節、見張りの節、停止規則の節の関係する文）
- Phase A snapshot の取得案内・状態（必要な場合）: 不要（同一 PC の A2 は固定 base の clean detached checkout と HANDOFF の固定 copy で渡す。Git 外の補助 file は無い）
- Phase B result snapshot の取得案内・状態: 不要（実装は implementation head の commit で固定する。Git 外の補助 file は無い）
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格。task `unity-run-queue` の `evidence stage`、対象 base / head は上の欄）。取得案内は repo の外の `evidence-guides/unity-run-queue/unity-run-queue-judge-evidence-guide.md`（送信担当の別 process の fetch で全 file の hash の一致を確かめた。受け手の確認は未実施）
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格。同じ task の `evidence stage`）。取得案内は repo の外の `evidence-guides/unity-run-queue/unity-run-queue-cprime-blind-guide.md`（所見を含まない。送信担当の別 process の fetch で全 file の hash の一致を確かめた。受け手の確認は未実施）
- 引継ぎ票: 次は Phase D とマージ（進行役。下の「owner が任せた範囲」）。全回帰ゲートは通過した（§7。2026-12-20、`d48663a8` の checkout、既知の終了 stall の例外で XML の完成の後に見張りが自分の run の Unity を止めた。failed 0、Inconclusive 0）。判定 C は GO（§7）、証拠の監査は PASS（§8）、外部実装レビューは 2 巡目で阻害なし（§7）、判定 C と証拠の監査の所見の突き合わせは済んだ（§8）。対象: 最終の head は implementation head `601ad93cdd4bf5aa7939f7a88d14a6724fba98e7`（その後の commit は HANDOFF だけ）。通過した head からマージする head までの差分は `flow.md` の「通過の後に head が変わった時」で読む（文書と HANDOFF だけなら流し直さない）。全回帰ゲートの証拠の取得案内は repo の外の `evidence-guides/unity-run-queue/unity-run-queue-full-gate-evidence-guide.md`。push と PR の状態ブロックは進行役が行う。
- owner が任せた範囲（2026-12-20、owner の会話での指示）: 進行役は Phase B から Phase D、マージ、後始末までを owner の確認なしに進めてよい。マージは、判定 C の GO、証拠の監査の PASS、全回帰ゲートの通過、未解決の阻害の指摘が無い事、PR の状態ブロックと本文の要約が最終の head と一致する事のすべてを満たした時だけ行う（squash しない通常の merge commit。base は develop）。どれかを満たさない、owner の価値判断が要る事項（`SKILL.md` の「人間に返す判断」）が出た、凍結条件の意味・合否を変える必要が出た、の時はマージせずに止まり、PR に状況を書いて owner の帰りを待つ。task の `end` は owner の指示の UTC が要るので、進行役は実行せず、マージの後に owner へ渡すコマンドを PR に書く。

## 1. 目的と対象外

- 目的: 同じ PC で複数の session（Claude・Codex、別々の worktree や checkout）が Unity の test run を起動しても、run が PC 全体で自動的に順番待ちになり、同時に動く本数が上限（既定 1）を超えず、重なりで壊れた結果や OS の資源の枯渇を起こさない。担当は起動の前に他の run を数えたり待ったりしない。待っている run は、誰のどの run を、いつから待っているかを見せる。
- 利用者: 同じ PC で `tools/run-tests.ps1` を直接、または `tools/Harness/watch-unity-run.ps1` や実機の検証の基盤（`Invoke-ScenarioTests`）を通して起動する AI の担当（Claude・Codex の session）と owner。
- 対象外: クラウドの実行環境、Unity の license、別の PC との調整、別の Windows ユーザーの run との調整（置き場が UserProfile の下なので、ユーザーごとに札・lock・設定が分かれる。対象は同じ Windows ユーザーの Claude・Codex の session と複数の checkout）、実機の検証の基盤が直接起動する Unity（`Invoke-ScenarioBatch` の batch、`Start-ScenarioEditor` の窓のある Editor）に lock を持たせること、手で開いた窓のある Editor を待つ・止めること、`tools/unity-editor.cmd` の操作、メモリの空き具合で本数を変える仕組み、待ちの一覧を出す専用の CLI。
- 現況（2026-12-20 に観測した事実）:
  - 同じ PC で複数の session が `tools/run-tests.ps1` や `tools/Harness/watch-unity-run.ps1` で Unity の batch を流している。runner には PC 全体の排他が無い。runner にある排他は project lock（`<project>/Temp/UnityLockfile`）の確認だけで（`tools/Harness/UnityProcess.psm1` の `Clear-UnityStaleProjectLock`）、同じ checkout の 2 本目を拒むだけで、別の checkout の run は止めない。
  - 今の調整は、各担当が起動の前に `Unity.exe` を CIM で数え、居れば待つ運用で、tracked の文書には書かれていない。2 つの session が同時に数えると両方 0 に見えて、すり抜ける。実例: PR #311 の判定 C の patch の run と、PR #308 の全回帰ゲートが、どちらも 11:56:08 に起動し、77 秒重なった。
  - 重なると壊れる実例: 全回帰ゲートを別の run と並べた時、`%LOCALAPPDATA%\OneStarMaker\RevisionLocks` を共有する Distribution の cache の test が 9 件落ちた（単独では 130/130）。`RevisionLocks` は製品の `RevisionProcessLease`（`unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/RevisionProcessLease.cs`）が同じ Windows user の process の間で使う lock の置き場である。窓のある Editor と batch が重なり、OS の commit charge が尽きた事もある。
  - 2026-12-20 に CIM で読んだ、走っている全回帰ゲートの `Unity.exe` は 2 つだった。runner が起動した `-batchmode -projectPath … -runTests … -testResults <path>` の process と、その子の asset import worker（`"-batchMode" "-noUpm" "-name" "AssetImportWorkerHW0" … "-parentPid" "<親の PID>"`、親は前者の `Unity.exe`）。import worker は batch の flag を持つので、`-batchmode` だけで数えると 1 本の run を 2 本と数え、窓のある Editor の import worker を batch の run と数える。
  - 2026-12-20 の小さな確認: `%USERPROFILE%` の直下の file を `FileShare.None` で開いたまま、名前付き mutex（`Local\` と `Global\`）を持った process を Claude の Bash（LocalAppData が仮想化される shell）の子の pwsh で起こし、Claude の PowerShell の process から開いた。file は共有違反（HResult の下位 16 bit が 32）で開けず、mutex は 2 つとも `createdNew=False` だった。この 2 種類の host の間では、どちらの仕組みも共有された。Codex の host からの確認はしていない。
  - store root（UserProfile Known Folder 直下の `OneStarMaker`）は AppData の外にあり、packaged app の書込み仮想化の対象にならない。Claude と Codex の process がこの root の同じ file を使う事は `tools/Artifacts/README.md` の「実行するprocessの条件」に記録がある。
  - 終了 stall: 全 EditMode の run の Unity が、XML の完成の後に終了だけ進まない事がある（`tools/Harness/README.md` の停止規則）。`watch-unity-run.ps1` は XML の完成から 120 秒（`-GraceSeconds`）を過ぎて runner が生きていれば、自分の run の Unity だけを確かめて止める。`run-tests.ps1` を直接起動した run は誰も止めない。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ決めるか | 目的からの正当化 |
|---|---|---|---|---|
| UC1 run を起動する | 今と同じ引数（`-Filter` 等）。新しい入力は無い | 並ぶ順、取る slot、待つ相手、待ちの上限（240 分の定数）、待ちの表示、記録 | 担当が実行時に起動する。上限は module の定数 | 「担当は数えたり待ったりしない」ので、待つかどうかも、どこまで待つかも機械が決める。上限は、無人の担当が止まった相手を際限なく待たないために要る（A3 で引数を外した。§5.1） |
| UC2 待ちを見る | なし | 標準出力の行と、invocation の directory の `run-slot.json` | 機械が待っている間に出す | 「誰のどの run を、いつから待っているかを見せる」 |
| UC3 本数の上限を変える | PC 全体の設定 file の `maxRuns`（1 か 2） | file が無ければ 1 | owner が PC の設定として書く（開発時の宣言でも実行時の引数でもない） | 「上限（既定 1）」。owner は 2 本までなら平気かもしれないと言っているので、上げる口を置く。PC の資源の上限なので、checkout ごとの値にしない |

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: `tools/run-tests.ps1` に PC 全体の slot（OS の file lock）と、lock を持たない Unity を数える規則を入れれば、lock を知る run が上限を超えて重ならず、lock を持ったままの異常終了で取り残されず、待ちが見えるか。
- 進める最低条件:
  - 不変条件:
    - **I1 上限を超えない。** lock を知る run が起動した Unity（runner が起動した `Unity.exe`。import worker は数えない）と、lock を持たない batch の Unity（I2）を合わせた同時の本数は、lock を知る run が起動する時点で上限を超えない。ただし、results.xml が完成してから 120 秒を過ぎ、終了だけを待っている Unity は数えない（下の「XML の完成の後の扱い」）。lock を知らない runner が後から起動して超える場合は I2 の範囲の外である。
      - 崩しうる経路: 2 つの runner が同時に空きを見る（今の CIM の数えと同じすり抜け）。slot を取ってから Unity を起動するまでの間。runner の pwsh だけが死に、子の Unity が残る（TaskStop、kill。Windows は子を道連れにしない）。slot の handle が Unity と孫の process へ継承され、runner の死後も lock が残る、または Unity の死後も残る。上限の値を run ごとに違って読む（branch ごとの定数）。runner の例外の経路（project lock の拒否、Unity の起動の失敗、step の保存の失敗）で slot を返さない、または返す前に別の run が起動する。
      - 探索した境界: `tools/run-tests.ps1` の全体、`tools/Harness/UnityProcess.psm1`、`tools/Harness/watch-unity-run.ps1`、`tools/Harness/ScenarioUnity.psm1` の `Invoke-ScenarioTestRunner` と `Start-ScenarioBatchProcess`、`tools/Harness/Scenario.psm1` の既定の起動。`Start-UnityProcess` を呼ぶのは runner と基盤だけ（`tools` の `*.ps1`・`*.psm1` の検索）。
      - 未確認: Codex の host の process が同じ file lock を見るか（store root の共有の記録からの推論。判定 C の実機の R4 は Claude の 2 種類の host で確かめ、Codex は確かめられる時だけ）。Claude Code の TaskStop が Windows で子孫を止めるか（止めても止めなくても I1 が成り立つ設計にする）。
    - **I2 lock を持たない Unity と重ならない（lock を知る側から）。** lock を知る run は、lock を持たない batch の Unity（古い revision の runner の run、基盤の batch、取り残された Unity）が上限の本数だけ動いている間は Unity を起動しない（I1 と同じく、XML の完成から 120 秒を過ぎた Unity は数えない）。逆向き（lock を知らない runner が、lock を知る run の Unity を待つ事）は保証しない。
      - 崩しうる経路: import worker や窓のある Editor を batch と読み違える（待ちすぎ）、batch の flag の大小文字（`-batchmode` と `-batchMode`）、command line を読めない process、`-testResults` の path の引用符と空白、XML が完成した後も書き換わる場合。
      - 探索した境界: 2026-12-20 の CIM の観測（§1 現況）と `Start-ScenarioBatchProcess` の argv（`-batchmode -nographics -quit -projectPath … -executeMethod …`）。
      - 未確認: Unity が import worker 以外に `Unity.exe` の名前の子 process を作る場合（観測は import worker だけ）。
      - 保証の外（known limits）: command line を読めない `Unity.exe`（管理者権限など別の権限の process）は数えない。前の run の完成した XML の path を `-testResults` に渡して起動した batch は、XML の最終書込みの時刻が process の作成の時刻より後になるまで「完成」と読まない（A2 の反証 4 を採用）。
    - **I3 取り残されない。** slot を持つ process が終わったら（正常終了、例外、`Stop-Process`・TaskStop・CIM の Terminate による kill、終了 stall の後の停止）、その slot と待ちの札は他の run から取れる状態に戻る。死んだ持ち主の記録を、待つ相手として扱わない。
      - 崩しうる経路: 持ち主の死を PID だけで判断する（PID の再利用）、記録の file を消してから取り直すまでの競合、slot の handle が子へ継承される、runner の後処理（step の保存）が終わらず slot を持ち続ける。
    - **I4 runner の成功契約を変えない。** Unity を起動した run の `step.json` の key の集合・`status`・`exitCode` の決め方は今と同じである。待ちの上限を過ぎた run、slot の置き場を使えない run、設定 file が不正な run は Unity を起動せず、`name=run-slot`・`kind=preflight`・`status=failed`・`exitCode=1` の step（path 予算の preflight の step と同じ形）を残して exit 1 で終わる。待ちが `passed` の step を作る事は無い。
      - 崩しうる経路: 待ちの記録を `step.json` に足して schema を変える、preflight の step を `unity-tests` と読む呼び手（`Invoke-ScenarioTestRunner` は `kind=preflight` の step を Unity を起動しなかった step と読む）、待ちの失敗を orchestration の失敗として `unity-tests` の failed step に混ぜる。
    - **I5 他の run と人の Editor を止めない。** 順番待ちの仕組みは、どの process も止めず（`Stop-Process`、CIM の Terminate、`Kill` を呼ばない）、project lock の file と、待ちの札以外の file を消さない。窓のある Editor（command line に `-batchmode` が無い `Unity.exe`）とその import worker は待つ相手に数えない。
    - **I6 path 予算の検査から外れない。** runner が invocation の directory に書く新しい file（`run-slot.json` と、その一時 file を使うならその一時 file）は、起動前の path 予算の検査の出力 path に入る。
  - 成立条件:
    - **E1 並んだ順に起動する。** 上限 1 で 3 本が並んだら、先に札を取った run から順に slot を取る。
    - **E2 待ちが見える。** 待っている run は、標準出力に `UNITY_RUN_SLOT ` で始まる 1 行の JSON を、待ちに入った時、待つ相手が変わった時、5 分ごと、slot を取った時、slot を返した時、上限で諦めた時に出す。待つ相手は、slot の持ち主なら checkout の root・filter・platform・`withGraphics`・runner の PID と作成時刻・slot を取った時刻・Unity の PID（起動していれば）・runner の祖先の process の名前と PID（4 段まで）、lock を持たない Unity なら PID・作成時刻・`-projectPath`・`-runTests` / `-executeMethod` の別・`-testResults` の path。どの行にも自分の待ち始めの時刻と経過の秒数、自分より前の生きている札の数（slot を持って許可を待つ札を含む。許可を得て消えた札は含まない）がある。見えた窓のある Editor の PID・`-projectPath` も出す（数えないが隠さない）。同じ内容を invocation の directory の `run-slot.json` に状態の変わるごとに書く。
    - **E3 待ちの上限。** 札を取ってから起動の許可（`launchPermittedAt`）までの合計が 240 分（module の定数。引数にしない）を過ぎたら、Unity を起動せず I4 の `run-slot` の step で終わる。slot を取った後の D-7 の待ちもこの合計に入る（A2 の反証 1 を採用）。`failure` に、最後に待っていた相手を 1 行で書く。process の照会（CIM）が失敗した間は起動を許さず待ち続け、上限で同じ step になる（失敗を「Unity が居ない」と読まない）。
    - **E4 本数の上限を PC 全体で変えられる。** slot の置き場の `config.json` が無ければ上限は 1。`{"schemaVersion":1,"maxRuns":2}` なら 2。それ以外（形の不正、範囲の外、読めない）は I4 の `run-slot` の step（`failure` に `run-slot-config-invalid`）で終わり、既定へ戻さない。待ちの poll のたびと、起動を許す直前に読み直す（上限を下げた後に古い値で起動しない）。上限を下げた時の譲り方は D-7（許可済みを先に数え、未許可同士は札の順。後の側は slot を持ったまま元の札の順位と待ちの上限の起点を保って待つ）。
    - **E5 XML の完成の後に slot を返す。** runner は、自分の results.xml の root（`</test-run>`）が閉じた事を poll で最初に見た時刻から 120 秒を過ぎても Unity が終わらなければ、Unity の終了を待ち続けたまま slot を返す。XML の完成の前と、完成から 120 秒未満の間は slot を持つ。Unity の終了の待ち方（期限なし、保持した handle の signal と終了コード）と step の決め方は変えない。返す時は lock の handle を閉じる事を先にし、`run-slot.json` の書込みはその後に行う。記録の書込みの失敗は stderr に 1 行出すだけで、Unity の待ちと step には伝えない（A2 の反証 3 を採用）。
    - **E6 見張りの上限は起動の許可から数える。** `watch-unity-run.ps1` の `-MaxMinutes` は、runner が起動の許可を得た時刻（`run-slot.json` の `launchPermittedAt`）から数える。その記録が無い間は、見張りの開始から 240 分（E3 の定数）と `-MaxMinutes` の和で打ち切る（何も止めない、exit 4）。見張りが runner へ渡す引数は変えない（古い checkout の runner を `-RepoRoot` で起動しても未知の引数で壊れない）。summary に `slot`（`outcome`・`waitedSeconds`・`acquiredAt`・`launchPermittedAt`・`releasedAt`・`releaseReason`・`slotIndex`・`maxRuns`・`editorsSeen` の件数）を足す。見張りの停止の判断（自分の XML の完成と `-GraceSeconds`）は変えない。
    - **E7 時間の記録。** step の `durationMs` は今と同じく invocation 全体の経過で、待ちの時間を含む。`timing.processDurationMs` は今と同じく Unity の process の待ちだけ。待ちの時間は `run-slot.json` の `waitedSeconds` に書く。
- XML の完成の後の扱い: I1・I2 の数えから外し、E5 で slot を返す点は、どちらも「results.xml の root が閉じてから 120 秒」で揃える（`watch-unity-run.ps1` の `-GraceSeconds` の既定と同じ値）。lock を持たない Unity の XML は、その command line の `-testResults` の file で読み、root が閉じていて最終書込みの時刻が process の作成の時刻より後の時だけ完成と読み、最終書込みの時刻から 120 秒を数える。完成と 120 秒の判定は `UnityRunSlotPolicy.psm1` の 1 つの関数で行い、runner の E5 も同じ関数を使う（A2 のアーキテクチャ 3 を採用）。`watch-unity-run.ps1` の停止の判断は同じ値（120 秒）を自分の引数として持ったまま変えない（停止規則の code を触らないため。値を変える時は両方を揃える事を README に書く）。`-testResults` を持たない batch（`-executeMethod`）は終わるまで数える。終了 stall の Unity は CPU と memory を持ったまま残るので、外した後に次の run と重なる。これは、止める担当の居ない直接の run が PC 全体の run を止め続ける事より軽いと判断した（§2 の決定 D-4）。
- 受け入れ条件: 下の表。test はどれも offline（実 Unity を起動しない）で、`tools/Harness/tests/UnityRunSlot.Tests.ps1`（新規）と既存の `UnityTestRunner.Tests.ps1`・`WatchUnityRun.Tests.ps1` に置く。test の名前は `Run '<名前>'` の第 1 引数で、ここに書いた名前で作る。実 process を使う test は、子の pwsh を起こし、待ちは ready の file か process の終了の signal で行い、`Start-Sleep`・`Thread.Sleep`・`Task.Delay` を使わない（時間は module の時計の seam で進める）。

| AC | 検証する条件 | 観測 | test（file: 名前） |
|---|---|---|---|
| AC1 | I1、E1 | 上限 1 で、子の pwsh 2 つが同じ slot の置き場で slot を取りに行く。片方が持つ間、もう片方は取れない（その時点の記録で持ち主は 1 つ）。持つ側が返した後に、もう片方が取る | UnityRunSlot: `slot-is-exclusive-across-processes` |
| AC2 | I3（失敗経路） | slot を持った子の pwsh を `Kill` で止めると、次の取得がすぐ成り立ち、死んだ持ち主の記録は待つ相手として出ない。札を持った子を kill した後も同じ（死んだ札は次の待ち手が消し、順番を塞がない） | UnityRunSlot: `killed-holder-frees-slot`、`killed-waiter-ticket-is-skipped` |
| AC3 | I3（失敗経路） | slot を持った子の pwsh が長生きする孫の process を起こしてから kill されると、孫が生きていても slot は取れる（handle が継承されない） | UnityRunSlot: `slot-handle-is-not-inherited` |
| AC4 | I2、I1（失敗経路） | slot は空いているが、process の照会の seam が lock を持たない batch の Unity を返す間、取得は slot を持ったまま待ち、起動の許可を返さない。その Unity が消えると許可を返す。上限 1 で、持ち主の居ない取り残しの Unity（runner が死んだ run の Unity）も同じに待つ。slot を持った待ちのまま、札からの合計が 240 分を時計で過ぎると、起動を許さず上限の失敗で返る | UnityRunSlot: `waits-for-lockless-batch-unity`、`waits-for-orphaned-unity`、`wait-limit-covers-post-acquire-wait` |
| AC5 | I2、I5 | 分類の表の固定の入力: 窓のある Editor（`-batchmode` 無し）は数えない。§1 で観測した import worker の command line は数えない。`-batchMode`（大文字）の `-runTests` は数える。`-executeMethod` の batch は数える。`-testResults` の XML が完成して最終書込みから 120 秒以上なら数えない、120 秒未満なら数える、完成していなければ数える。完成していても最終書込みの時刻が process の作成の時刻より前（前の run の XML の再利用）なら数える。親が生きている slot の持ち主の runner なら lock を持たない Unity に数えない。command line を読めない process は数えない。引用符と空白を含む `-testResults` の path を読む | UnityRunSlot: `classifies-unity-processes` |
| AC6 | I4（失敗経路）、E3 | runner に偽の slot（上限で諦める）を渡すと、process の起動の seam は呼ばれず、`name=run-slot`・`kind=preflight`・`status=failed`・`exitCode=1` の step が残り、`unity-tests` の step は無く、戻り値は 1。`failure` に最後の相手がある。runner に `-SlotWaitMinutes` 等の新しい引数が無い | UnityTestRunner: `slot-timeout-writes-preflight-step` |
| AC7 | I4、I1（失敗経路） | runner に偽の slot（すぐ取れる）を渡すと、step の key の集合と各値の決め方は slot の無い今の runner と同じ（既存の fixture の期待のまま）。slot は、偽の process の handle が signal になった後（または AC8 の返却の時）に返り、起動の前と、process が生きていて XML が未完成の間は持っている。起動の seam が例外を投げた時、project lock の拒否の時、step の保存に失敗した時も返す | UnityTestRunner: `slot-is-released-after-unity-on-every-path`（既存の runner の test は偽の slot と新しい起動の seam を渡す形にして、期待を変えない） |
| AC8 | E5 | 偽の process が終わらないまま results.xml が完成すると、完成を見てから時計で 119 秒の時点では slot を持ち、120 秒を過ぎると返し、process の終了を待ち続ける。完成の前は時計をいくら進めても返さない。終了した後の step は今と同じ決め方。返却の時に `run-slot.json` の書込みの seam が例外を投げても、slot は返り、待ちは続き、step は同じ | UnityTestRunner: `slot-is-released-after-xml-grace`、`slot-record-write-failure-is-not-fatal` |
| AC9 | E1 | 上限 1 で 3 つの待ち手が札を取った順に slot を取る（時計の seam と実の file） | UnityRunSlot: `waiters-acquire-in-ticket-order` |
| AC10 | E2 | 待ちの間の行: 待ちに入った時、相手が変わった時、時計で 5 分進めた時、取った時、返した時、諦めた時に `UNITY_RUN_SLOT ` の行が出て、E2 の欄を持つ。`run-slot.json` に同じ状態が残る | UnityRunSlot: `reports-wait-state` |
| AC11 | E4（失敗経路を含む） | `config.json` が無ければ上限 1。`maxRuns` 2 なら 2 つの持ち主が同時に持て、3 つ目は待つ。`maxRuns` 2 で lock を持たない Unity L が 1 本居て、2 つの持ち主 A（札が古い）と B が居る時、A だけが許可を得て、B は L が消えるか A が slot を返すまで許可を得ない。待ちの間に `maxRuns` を 1 へ書き換えると、まだ許可を得ていない持ち主は古い値で許可を得ない。上限 2 で L が居て A（札が古い）と B が slot を持って許可を待つ間に `maxRuns` を 1 へ書き換え、L を消すと、時計を待ちの上限まで進めずに A だけが許可を得て B は得ない。A の slot を返すと B が許可を得る（相互の待ちと同時の許可の両方を検出する）。不正な `config.json`（schema の違い、0、3、文字列、壊れた JSON）は `run-slot-config-invalid` で失敗し、起動を許さない | UnityRunSlot: `max-runs-config` |
| AC12 | I5 | 順番待ちの module（`UnityRunSlot.psm1` と `UnityRunSlotPolicy.psm1`）の構文木に、process を止める呼び出し（`Stop-Process`、`Invoke-CimMethod`、`.Kill(`、`Terminate`）が無い。消す呼び出しは自分の札と死んだ札（`queue/` の下の file）だけに向く | UnityRunSlot: `slot-module-never-stops-processes` |
| AC13 | I6 | runner の path 予算の出力 path に `run-slot.json`（と一時 file を使うならその path）が入る。長い `-OutputRoot` で `run-slot.json` だけが予算を超える時に `path-budget` の step で止まる | UnityTestRunner: `path-budget-includes-run-slot-record` |
| AC14 | E6 | 見張りの打ち切りの時刻の計算: `launchPermittedAt` の記録が在ればその時刻 + `-MaxMinutes`、slot を取っただけ（`acquiredAt` だけ）や記録が無ければ開始 + 240 分 + `-MaxMinutes`。fake の runner が `run-slot.json` に待ちの状態を書いている間は打ち切らず、summary に `slot` が載る。見張りが runner へ渡す引数の列は今と同じ | WatchUnityRun: `max-minutes-counts-from-launch-permission`、`summary-includes-slot` |
| AC15 | I3、I1（失敗経路） | slot の置き場の祖先に reparse point がある、置き場を作れない、lock の file を開く時に共有違反以外の失敗が出る時は、`run-slot-unavailable` で失敗し、起動を許さない（slot 無しで走らない）。process の照会の seam が例外を投げる間は起動を許さず、待ちの上限で失敗する | UnityRunSlot: `slot-root-fails-closed`、`process-query-failure-does-not-permit-launch` |

- 実機の証拠（判定 C の T3。§5 の検証経路で取る）: R1（2 つの checkout から同時に起動した 2 本が重ならない）、R2（runner を kill した run の取り残しの Unity を次の run が待つ）、R3（古い revision の runner の Unity を新しい run が待つ）、R4（仮想化された host から起動した run と、そうでない host の run が同じ slot で順になる）。
- ここでは答えない問いと所有する後続スライス:
  - 実機の検証の基盤が直接起動する Unity（batch・窓のある Editor）に slot を持たせるか。所有: なし（`tools/Harness/README.md` の順番待ちの節の known limits に書き、必要になった時に owner が切る）。理由: 基盤の case は窓のある Editor を開いたまま同じ case で `Invoke-ScenarioTests` を呼ぶ事があり、Editor が slot を持つと上限 1 で自分を待って止まる。持たせるには入れ子の slot（親が持つ slot を子の run が使う）が要り、その設計はこのスライスの問いではない。今のスライスでは、基盤の batch は lock を持たない batch として数えられ、窓のある Editor は数えられない。
  - 手で開いた Editor を数えるか。所有: なし（同じ known limits）。理由は決定 D-3。
  - メモリの空き（commit charge）を見て起動を遅らせるか。所有: なし（同じ known limits）。
  - 待ちの一覧を出す専用の CLI。所有: なし。待っている run の出力と `run-slot.json`、slot の置き場の file で足りるかを使ってから決める。
  - lock を知らない runner が、lock を知る run を待つこと（古い branch の側の対処）。所有: なし。古い branch は develop を取り込めば lock を知る。取り込むまでは、その branch の担当は今の運用（起動の前に CIM で数える）を続ける。
- スライス分割の判断: 検討の契機は「独立した変更理由の混在」だけ。runner の slot、XML の完成の後の返却、見張りの上限の数え直しは、どれも「run が順番待ちになる」という 1 つの変更理由から出る（見張りの上限を直さないと、待ちが見張りの上限を食って exit 4 になり、切り離した runner が後で無人で走る）。分割しない。
- 判定定義: GO は、受け入れ条件の表の test が限定 run で全部 `PASS`、§5 の誤った実装の patch が全部、名指しの test を赤にする、実機の R1〜R4 が §5 の期待を満たす（R4 の Codex の部分は任意）、のすべて。どれかが欠ければ NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 決定（A1 の主担当。人間の価値判断ではない技術判断）:
  - **D-1 仕組みは file lock。名前付き mutex は使わない。** 2026-12-20 の確認では、Claude の 2 種類の host の間でどちらも共有された。file を選ぶ理由: (1) 待ちの表示に持ち主の記録が要り、file ならその lock の file 自身に記録を書いて他の process が読める（mutex は記録を運べず、別の file が要る）。(2) Claude と Codex の process の共有は、AppData の外の file については store root の記録があり、名前付き object の名前空間（AppContainer で分かれうる）については記録が無い。(3) どちらも持ち主の process の死で OS が返す（file は handle の close、mutex は abandoned）ので、取り残しの点では差が無い。product の `RevisionProcessLease` と Artifacts の `cleanup.lock` も同じ file の共有の mode による lock で、repo の前例と揃う。
  - **D-2 置き場は `<UserProfile Known Folder>\OneStarMaker\UnityRunSlots\v1`。** store root と同じ親で、AppData の外なので仮想化で分かれない。store root の resolver（`Get-OsmStoreRoot`）は使わない: resolver は移行済みの印と旧 root の残りを要求し、印が無い PC（印を書く関数は repo に無い）や仮想化された host では store の操作のための理由で失敗するが、順番待ちにはそれらの条件が要らない。UserProfile の path は `[Environment]::GetFolderPath('UserProfile')` で得る（resolver の `Get-OsmStoreBase` と同じ導き方）。置き場と祖先に reparse point があれば失敗する（AC15）。`UnityRunSlots` は store の所有の role（`Artifacts`・`Workflow`・`Harness`）ではなく、resolver の旧 root の残りの検査にも入れない。置き場の中は `slot-<k>.lock`（k は 1 から上限まで）、`queue/<UTC の ticks 19 桁>-<GUID 32 桁>.json`（待ちの札）、`config.json`（任意）。
  - **D-3 手で開いた Editor は数えない（待たない、止めない）。** 人の Editor は何時間も開いたままになり、数えると全ての run が上限の時間まで待って失敗する。runner は人の窓のある Editor と、基盤が開いた窓のある Editor を command line で区別できないので、窓のある Editor は全部数えない。見えた窓のある Editor は `run-slot.json` の `editorsSeen` に残し、表示する。commit charge が尽きた事例（窓のある Editor と batch の重なり）はこれでは防がない。残る危険として known limits に書く。
  - **D-4 XML の完成から 120 秒を過ぎた Unity は数えず、runner は slot を返す（E5）。** 直接起動した run の終了 stall では止める担当が居ないので、返さなければ PC の全 run が上限の時間まで止まり続ける。終了 stall の Unity は止めないまま残り、次の run と重なりうる（CPU と memory を持つ）。`watch-unity-run.ps1` を使う run では、見張りが同じ 120 秒の後に自分の Unity を止めるので、重なりは短い。
  - **D-5 runner が持つのは slot の handle だけで、Unity に継承させない。持ち主が死んだ後に残る Unity は、process を数える規則（I2）で待つ。** Unity へ handle を継承させれば Unity が生きている間 slot が残るが、Unity が起こす長生きの子 process（import worker や license の client 等）へも継承されて、Unity の死後も slot が残りうる。数える規則は古い revision の runner の Unity にも効くので、取り残しと古い runner の両方を 1 つの規則で扱える。.NET の `FileStream` の handle は既定で継承されない（`FileShare.Inheritable` を使わない）。
  - **D-6 順番は札で決める（FIFO）。** 札は `queue/` の下に作る file で、作った process が書込みの access と `FileShare.Read` で開いたまま持つ。他の process は、生死の確認では読取りの access と `FileShare.Read`（書く者を拒む mode）で開き、開けなければ生きている札、開ければ死んだ札（閉じてから消してよい）と読む。表示のための読みは `FileShare.ReadWrite` で開く。生死の確認に `FileShare.ReadWrite` を使うと、生きている札が開けて死んだ札と読まれるので使わない（slot の lock の file も同じ）。札の作成は `FileMode.CreateNew` で、作成と保持が 1 つの呼び出しなので、持ち主の居ない新しい札は無い。待ち手は、自分より古い生きている札のうち slot をまだ持っていない札の数が空いている slot（番号が上限以下で持ち主の居ない物）の数より小さい時だけ slot を取りに行く。slot を取っても札は消さず、起動の許可を得た時に消す（札の順位を D-7 の順に使うため。外部計画レビュー 1 巡目の P1 を採用）。slot の記録に自分の札の名前を書くので、他の待ち手は slot を持つ札を区別できる。番号が上限を超える slot（上限を下げた後に残る物）は新しく取らない。
  - **D-7 slot を取った後、起動の前に数える。** slot を持った run は、「起動の許可を得た他の生きている slot の持ち主の数」と「許可を得ていない他の生きている slot の持ち主のうち、札が自分より古い物の数」と「lock を持たない batch の Unity の数」の和が上限より小さくなるまで、slot を持ったまま待つ（許可を得た持ち主は E5 で slot を返すまで数える）。札が自分より新しい未許可の持ち主は数えないので、未許可の持ち主同士が互いを待ち合う事は無く、許可は札の順に 1 つずつ下りる。lock を持たない batch の Unity とは、数える対象の `Unity.exe`（I2 の分類）のうち、親の PID と作成時刻が生きている slot の持ち主の runner と一致しない物である（持ち主の Unity を 2 度数えない）。上限 1 では slot が 1 つなので数えは直列になる。上限 2 で lock を持たない Unity L が 1 本ある時、札の古い A は「許可済み 0 + 古い未許可 0 + L 1 = 1 < 2」で許可を得、B は「許可済み A 1 + L 1 = 2」で待つ（A2 の反証 5）。待ちの間に上限を 2 から 1 へ下げ、その後 L が終わると、A は「0 + 0 + 0 < 1」で許可を得、B は A の許可が数えられて待ち、A が slot を返した後に許可を得る（外部計画レビュー 1 巡目の P1）。上限を下げても、すでに許可を得て起動した run は止めない（I5）ので、下げた直後は許可済みの本数が新しい上限を一時的に超えうる。新しい許可は、許可済みの本数が新しい上限を下回るまで下りない。許可を得た時刻を `launchPermittedAt` として slot の記録に書き、札を消してから project lock の確認と起動へ進む。
  - **D-8 待ちの記録は `step.json` に入れず、invocation の directory の `run-slot.json` に置く。** step の schema（v1・v2）と、step を読む Harness・基盤を変えないため（I4）。
  - **D-9 slot の置き場を使えない時は走らない（fail closed）。** 黙って slot 無しで走ると、重なりで壊れる元の状態へ戻ったことが記録に残らない。失敗は `run-slot` の preflight の step で明示する。
  - **D-10 `-ObserveUnity` の run も、基盤の `Invoke-ScenarioTests` の run も、`run-tests.ps1` を通る run は全部並ぶ。** 区別する理由が無い。基盤の run は今も期限なしで runner の終了を待つので（`Invoke-ScenarioTestRunner`）、待ちの間も基盤の確認の順は変わらない。
  - **D-11 実機の証拠に実機の検証の基盤を使わない。** 基盤の case は順に 1 つずつ走り、補助の process は checkout に触れる子を残さない物に限るので、2 本の run を同時に起こす検証を表せない。R1〜R4 は、すでに process の終了を確かめる `watch-unity-run.ps1` と `run-tests.ps1` を担当が並べて起こし、checkout には何も書かない（用意の `git worktree add --detach` だけ）。
- 本文へ転記した実装制約:
  - `AGENTS.md`: Editor コードを Runtime に置かない（今回は tools だけ）。テストで `Task.Delay` / `Thread.Sleep` を使わない（module の待ちは時計の seam を通し、test は時計を進める。実 process の待ちは ready の file か process の signal）。path は `tools/path-budget.json` の予算に従う（新しい file の repo 相対 path は 150 文字以内。`tools/Harness/UnityRunSlotPolicy.psm1` は 37 文字）。参照 0 を削除理由にしない。ツールの往復を減らす。
  - `tools/Harness/README.md`「Unity test runner の機械結果」: 成功判定は step の `status=passed` と `exitCode=0`。marker は step を 1 回保存した後の取得先の通知。step の無い run は未完了。path 予算の preflight の step は `name=path-budget`・`kind=preflight`・`status=failed` で、Harness は採用しない。
  - 同 README「Unity終了時の既知native stallと調査の停止規則」: 止めてよいのは自分の run が起動したと確かめた Unity だけ。生存確認と停止は CIM。人間所有の process を止めない。終了ログや終了コード 0 だけで終了と判断しない（保持した handle の signal と終了コード）。順番待ちはこの規則を変えず、process を止めない（I5）。
  - 同 README「Unity の run を見張る」: 見張りの終了コードの意味（0〜6）と停止の手順は変えない。変えるのは `-MaxMinutes` の数え始め（E6）と summary の欄の追加だけ。
  - `UnityProcess.psm1` の `Start-UnityProcess` は `UseShellExecute=false` で起動する（.NET はこの時 handle の継承を許して CreateProcess を呼ぶ）。継承されるのは継承可能な handle だけなので、slot の handle は継承可能にしない（D-5、AC3）。
  - PowerShell の module は `Set-StrictMode -Version Latest` と `$ErrorActionPreference = 'Stop'`（既存の Harness の module と同じ）。
- 未決事項: なし（下の決定は全部、目的・常時契約・技術的事実から決めた。owner が既定の上限 1、窓のある Editor を数えない事（D-3）、終了 stall の Unity と重なりうる事（D-4）に異議があれば、凍結の前に指してほしい）。

## 3. 責務マップ

| file | 責務 | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 | 行数（現在 → 予想） |
|---|---|---|---|---|---|---|---|---|
| `tools/Harness/UnityRunSlotPolicy.psm1`（新規） | 順番待ちの判断: Unity の process の分類（数える / 窓のある Editor / import worker / 持ち主の Unity / XML の完成の後 / 読めない）、XML の完成と 120 秒の判定（runner の E5 も使う）、待ち手の順位と取りに行けるか、起動してよいか（D-7）、待ちの上限、待ちの行の内容、`run-slot.json` の text から欄を読む関数（見張りが使う）、見張りの打ち切りの時刻 | 数え方・順番・表示・記録の形の規則が変わる時 | 状態を持たない | `WatchUnityRun.psm1` の `Split-WindowsCommandLine`（既存の export。command line の分割を二重に作らない）。入力は記録の配列と時刻 | 関数（module の export） | 全部 offline の純粋な関数（固定の入力） | Policy と I/O を分ける（アーキテクチャゲートの 2）。runner と見張りの両方が使うので、どちらの script にも属さない Harness の module | 0 → 約 150 |
| `tools/Harness/UnityRunSlot.psm1`（新規） | 順番待ちの I/O: 置き場の解決と検査、`config.json` の読み、札の作成・保持・死んだ札の掃除、slot の取得・記録の書込み・返却、CIM の照会、待ちの loop（時計の seam）、`UNITY_RUN_SLOT` の行と `run-slot.json` の書込み | 置き場・file の形・OS の呼び方が変わる時 | slot の handle と札の handle は返した object が持ち、寿命は呼び手（runner）が返すまで。process の死で OS が返す | `UnityRunSlotPolicy.psm1` | `Enter-UnityRunSlot`（待って取る。上限・失敗は理由の code で返す）、`Exit-UnityRunSlot`、`Update-UnityRunSlot`（Unity の PID の記録）。offline の差し替え口（置き場、時計、process の照会） | 実 file と子の pwsh（AC1〜AC3、AC9、AC11、AC15）、偽の照会と時計（AC4、AC10） | `UnityProcess.psm1` と同じく runner と見張りに属さない Harness の基盤。製品の型を参照しない | 0 → 約 240 |
| `tools/run-tests.ps1` | 既存（Unity の test の起動と step）。足すのは、path 予算の preflight の後の slot の取得、`run-slot` の preflight の step、Unity の待ちの間の XML の完成の確認と slot の早い返却、全経路の返却、出力 path への `run-slot.json` の追加。process の seam の形を変える（下） | 順番待ちとの接続 | slot の寿命は 1 回の invocation | `UnityRunSlot.psm1`、`UnityRunSlotPolicy.psm1` を足す | 公開の CLI の引数は変えない。offline test 専用の差し替え口を変える: 今の `-ProcessInvoker`（起動と期限なしの待ちを 1 回で行い、結果の object を返す）を、起動の seam（`UnityProcess.psm1` の handle の形の object を返す。今の `Start-UnityProcess` が既定）と時計の seam に置き換え、runner が handle の `WaitForExit(<poll の ms>)` を繰り返して、間に自分の XML の完成を Policy で判定する。Unity の終了の確認は今と同じく handle の signal と `GetExitCode`。slot の差し替え口を足す | `UnityTestRunner.Tests.ps1` の偽の slot・偽の handle・偽の時計 | 既存の file。preflight の形は path 予算と同じに揃える | 289 → 約 350（+21%） |
| `tools/Harness/watch-unity-run.ps1` | 既存（見張り）。足すのは、打ち切りの時刻を `run-slot.json` の `launchPermittedAt` から決める事と、summary の `slot` | 順番待ちとの接続 | 変えない | `UnityRunSlotPolicy.psm1`（記録の読みと打ち切りの時刻の関数）を足す | 引数と runner へ渡す引数は変えない。summary の欄を足す | `WatchUnityRun.Tests.ps1` の fake の runner | 既存の file。停止の判断の code は変えない | 282 → 約 300 |
| `tools/Harness/tests/UnityRunSlot.Tests.ps1`（新規） | 順番待ちの offline test | 上 2 module の振る舞いが変わる時 | test の一時 directory | 上 2 module | なし | 実 file と子の pwsh、偽の照会・時計 | 既存の Harness の test と同じ置き場と形（`Run` の関数、registered / selected / executed） | 0 → 約 420 |
| `tools/Harness/tests/UnityTestRunner.Tests.ps1` | 既存の test に偽の slot を渡す形と、AC6〜AC8・AC13 の test | 同上 | 同上 | 同上 | なし | 偽の slot と process | 既存 | 418 → 約 500 |
| `tools/Harness/tests/WatchUnityRun.Tests.ps1` | AC14 の test | 同上 | 同上 | 同上 | なし | fake の runner | 既存 | 267 → 約 310 |
| `.github/workflows/offline-checks.yml` | 新しい test の file の step を 1 つ足す | CI の範囲 | なし | なし | なし | CI | 既存の Harness の test の並び | +2 行 |
| `tools/Harness/README.md` | 新しい節「Unity の run の順番待ち（PC 全体）」（仕組み、置き場、待ちの表示と記録、上限と `run-slot` の step、本数の設定、数える Unity と数えない Unity、取り残しと古い revision、known limits）と、見張りの節の `-MaxMinutes` の数え始め・summary の `slot`、「同じ checkout で別の run を重ねない」の文の書き換え、起動の前に `Unity.exe` を数える運用が lock を知る branch では要らない事（古い branch では続ける事）、`durationMs` が待ちを含む事（E7）、保証は同じ Windows ユーザーの process の間だけである事、完成の後の 120 秒を runner と見張りで揃える事 | 文書 | なし | なし | なし | `docs-audit` | 既存の Harness の正本 | 283 → 約 330 |

- 行数の警報: 500 行を超える file は無い（`UnityTestRunner.Tests.ps1` が約 500 で境。test の file で、同じ runner の振る舞いを同じ fixture で確かめるので分けない）。`run-tests.ps1` の増加は 50% 未満。3 責務の警報: `UnityRunSlot.psm1` は置き場・札・slot・待ちの loop を持つが、変更理由（file と OS の呼び方）と test の方法（実 file と子の process）が同じなので 1 つに置く。判断の規則は Policy へ出したので、I/O の module に判断は残らない。
- 依存の方向: `run-tests.ps1` → `UnityRunSlot.psm1` → `UnityRunSlotPolicy.psm1` → `WatchUnityRun.psm1`（`Split-WindowsCommandLine` だけを使う。停止の関数は呼ばない。AC12）、`run-tests.ps1` → `UnityRunSlotPolicy.psm1`（E5 の判定）、`watch-unity-run.ps1` → `UnityRunSlotPolicy.psm1`。`run-slot.json` の形は、書くのが `UnityRunSlot.psm1`、読む関数が `UnityRunSlotPolicy.psm1` で、形の正本は Policy の読みの関数とその test に置く。Workflow の module（store root の resolver）には依存しない（D-2）。Unity の asmdef・製品の code は触らない。

## 4. 実装計画

- 変更対象: §3 の表の file だけ。
- 順序:
  1. `UnityRunSlotPolicy.psm1` と、その AC5・AC9 の判断の部分・AC14 の打ち切りの時刻の test。
  2. `UnityRunSlot.psm1` と AC1〜AC4、AC10〜AC12、AC15 の test。子の pwsh を使う test の補助は test の file の中に置く。
  3. `run-tests.ps1` の接続と AC6〜AC8、AC13。既存の runner の test の fake（`-ProcessInvoker` に渡す結果の object）を、新しい起動の seam が返す偽の handle（signal・終了コード・起動の失敗・待ちの失敗を返せる物）と偽の slot・時計へ写し、期待は変えない。写した後の既存の test の名前と期待の値が、写す前と同じである事を diff で示す。
  4. `watch-unity-run.ps1` の接続と AC14。
  5. CI の step と README。`pwsh tools/contract-audit.ps1`・`pwsh tools/docs-audit.ps1` と全 Harness の offline test（`Harness.Tests.ps1`、`UnityGate.Tests.ps1`、`UnityObservation.Tests.ps1`、`UnityTestRunner.Tests.ps1`、`Scenario.Tests.ps1`、`ScenarioDriver.Tests.ps1`、`ScenarioUnity.Tests.ps1`、`WatchUnityRun.Tests.ps1`、`UnityRunSlot.Tests.ps1`）。
  6. 動作確認（§5）。
- Phase B から Phase A へ差し戻す条件: `step.json` の schema や Harness・基盤が step を読む規則を変えないと I4 を満たせない時。process を止めないと I1 を満たせない時。Workflow の module や製品の code への依存が要る時。§3 に無い file に判断を置く必要が出た時。Unity が import worker 以外の `Unity.exe` の子 process を作ると分かり、分類（AC5）の規則を足す必要が出た時（規則の追加は数え方の契約の変更なので A に戻す）。
- 対象外を維持する方法: `Scenario*.psm1`・`UnityProcess.psm1`・`unity/` を変えない（diff の stat で確かめる）。順番待ちの module に process を止める呼び出しを置かない（AC12）。

## 5. テストとレビュー計画

- 単体テスト: §2 の受け入れ条件の表。判断の規則は `UnityRunSlotPolicy.psm1` の純粋な関数として固定の入力で確かめる。OS の file lock の振る舞いは実 file と子の pwsh で確かめる。
- 差し戻し中の起点 `-Filter`: Unity の EditMode の filter は使わない（このスライスは Unity の code を変えない）。起点は offline の `UnityRunSlot.Tests.ps1`・`UnityTestRunner.Tests.ps1`・`WatchUnityRun.Tests.ps1`・`ScenarioUnity.Tests.ps1`（runner の step の読み）と `contract-audit`・`docs-audit`。C は根拠を付けて変えてよい。
- 判定必須テスト（GO 候補 head）:
  - 受け入れ条件の表の test の限定 run: `pwsh -NoProfile -File tools/Harness/tests/UnityRunSlot.Tests.ps1`、`pwsh -NoProfile -File tools/Harness/tests/UnityTestRunner.Tests.ps1`、`pwsh -NoProfile -File tools/Harness/tests/WatchUnityRun.Tests.ps1`（offline。各 file の出力の `PASS <名前>` と、registered / selected / executed の数、failed 0 を見る。表の名前が全部 `PASS` で在ること）。
  - 誤った実装の patch の run（下）。
  - 実機の R1〜R4（下の検証経路）。
- 誤った実装の patch（patch の file は判定 C の担当が言明から書き、当てた head で名指しの test を含む上の限定 run の file を流す。名指しの test が赤（`FAIL <名前>`）にならなければ、その受け入れ条件は守られていない）:

| patch | 言明（製品に入れる 1 つの誤り） | 受け入れ条件 | 名指しの test |
|---|---|---|---|
| P1 | 起動してよいかの判断が、lock を持たない batch の Unity を数えない（slot の持ち主の Unity だけを数える） | AC4 | `waits-for-lockless-batch-unity`、`waits-for-orphaned-unity` |
| P2 | 分類が、command line の `-batchmode` の有無だけで数え、import worker を除かない | AC5 | `classifies-unity-processes` |
| P3 | 分類が、`-batchmode` を大小文字を区別して探す | AC5 | `classifies-unity-processes` |
| P4 | runner が slot を取った直後（Unity を起動する前）に返す | AC7 | `slot-is-released-after-unity-on-every-path` |
| P14 | runner が Unity の起動の seam が返った直後（Unity が生きていて XML が未完成の間）に返す | AC7、AC8 | `slot-is-released-after-unity-on-every-path`、`slot-is-released-after-xml-grace` |
| P15 | slot を取った後の D-7 の待ちに上限を当てない | AC4 | `wait-limit-covers-post-acquire-wait` |
| P16 | 起動してよいかの判断で、許可を得ていない他の持ち主を、札の古さを見ずに全部数える（上限を下げた後に互いを待ち合う） | AC11 | `max-runs-config` |
| P18 | 起動してよいかの判断で、許可を得ていない他の持ち主を全く数えない（上限を下げた後に 2 本が同時に許可を得る） | AC11 | `max-runs-config` |
| P17 | 分類が、`-testResults` の XML の最終書込みの時刻を process の作成の時刻と比べない | AC5 | `classifies-unity-processes` |
| P5 | runner が process の起動の seam の例外の経路で slot を返さない | AC7 | `slot-is-released-after-unity-on-every-path` |
| P6 | runner が XML の完成の後に slot を返さない（Unity の終了まで持つ） | AC8 | `slot-is-released-after-xml-grace` |
| P7 | 待ちの上限で諦めた時に、`run-slot` の step を残した後で Unity を起動する | AC6 | `slot-timeout-writes-preflight-step` |
| P8 | 待ち手が札の順位を見ずに slot を取りに行く | AC9 | `waiters-acquire-in-ticket-order` |
| P9 | `config.json` を読まず、上限を常に 1 にする | AC11 | `max-runs-config` |
| P10 | 死んだ札（読取りで開ける札）を生きている札と数える | AC2 | `killed-waiter-ticket-is-skipped` |
| P11 | slot の lock の file を `FileShare.Inheritable` を付けて開く | AC3 | `slot-handle-is-not-inherited` |
| P12 | slot の置き場を使えない時に、slot 無しで起動を許す | AC15 | `slot-root-fails-closed` |
| P13 | 見張りの打ち切りを、起動の許可の時刻ではなく見張りの開始から `-MaxMinutes` で数える | AC14 | `max-minutes-counts-from-launch-permission` |

- 全回帰ゲートの適用除外: なし。このスライスは runner（全 EditMode の実行の入力）を変える。最終の head で `pwsh tools/run-tests.ps1 -WithGraphics`（空 filter）を 1 回流す（`watch-unity-run.ps1` で見張ってよい）。この run は slot を通る最初の全件の run でもあるが、全回帰ゲートの合否だけを見る（`flow.md` の全回帰ゲート）。
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す。
- 統合・Unity テスト: 動作確認で 1 回、実の Unity の短い run を slot を通して流す（下）。判定 C の R1〜R4。
- 操作・実行時・目視条件の検証経路:
  - **共通の準備（判定 C の実行担当）:** 対象の head の clean な checkout を 2 つ用意する（X、Y。`git worktree add --detach <path> <head>`。path は予算内に置く）。R3 には base（`a64b9fe0`）の checkout Z も用意する。各 checkout は、初回の import を済ませるために、先に 1 本ずつ短い run を流しておく（並べない。新しい worktree の初回の import を重ねると texture の圧縮で落ちた記録が `tools/Harness/README.md` にある）。短い filter は、全件の XML から `total` が 1〜20 で 1 分以内に終わる class を 1 つ選び、4 つの R で同じ物を使う（`-Filter '<class の完全名>'`）。起動の前に CIM で、batch の `Unity.exe` が 0 で、slot の置き場に持ち主が居ない事を記録する（他の session の run があれば終わるまで待つ）。証拠は R ごとに、各 run の `-OutputRoot` の全体（`watch-summary.json`、runner の stdout・stderr、invocation の directory の `step.json`・`results.xml`・`unity.log`・`run-slot.json`）と、下の CIM の標本。
  - **CIM の標本:** R の間、1 秒ごとに `Get-CimInstance Win32_Process -Filter "Name='Unity.exe'"` の PID・親・作成時刻・command line を JSON lines に記録する script を補助として走らせる（読むだけ。判定 C の担当が書く）。
  - **R1（I1・E1・E2）:** X と Y で `watch-unity-run.ps1 -Filter <短い filter> -OutputRoot <新しい directory>` を、別々の process から 1 秒以内に続けて起動する。期待: 2 本とも `watchExit=0`・`stepStatus=passed`。CIM の標本で、2 つの run の runner の子の batch の `Unity.exe`（import worker を除く）が同時に存在した標本が 0。後に起動した側の runner の stdout に `UNITY_RUN_SLOT` の待ちの行があり、待つ相手が先の run（checkout の root が先の checkout、filter、runner の PID）。後の側の `run-slot.json` の `launchPermittedAt` が先の側の Unity の終了（CIM の最後の標本）より後。
  - **R2（I3・I2）:** X で `run-tests.ps1 -Filter <短い filter> -OutputRoot <新しい directory>` を起動し、CIM で runner の子の Unity が現れたら、その runner の pwsh（自分が起動した process。CIM で command line と親を確かめる）を `Invoke-CimMethod -MethodName Terminate` で止める。続けて Y で `watch-unity-run.ps1` を起動する。期待: Y の run の Unity は、X の取り残しの Unity が CIM から消えた後（または X の XML が完成して 120 秒を過ぎた後）に現れる。Y の stdout の待ちの相手に X の Unity（PID、`-projectPath` が X）が lock を持たない Unity として出る。X の取り残しの Unity は誰も止めない（自然に終わるのを待つ。終了 stall なら停止規則に従って判定 C の担当が自分の run の Unity として止めてよい）。
  - **R3（I2）:** Z（base の runner、slot を知らない）で `run-tests.ps1 -Filter <短い filter>` を起動し、Unity が現れたら X で `watch-unity-run.ps1` を起動する。期待: X の Unity は Z の Unity が消えた後に現れ、X の待ちの相手に Z の Unity が出る。逆向き（Z が X を待つ）は確かめない。
  - **R4（I1、host の違い）:** X の run を Claude の PowerShell の process から、Y の run を Claude の Bash（LocalAppData が仮想化される shell）の子の pwsh から、1 秒以内に続けて起動する。期待は R1 と同じ。Codex の host を使える時は、Y を Codex の session から起動した回を足す（任意。使えなければ `未実施（Codex の host を使えない）` と記録し、GO を妨げない）。
  - **判定 C への受け渡し:** 証拠は判定 C の evidence bundle に入れ、C' は同じ bundle を読む（`review-evidence.md` の保存先とリモートへの配布）。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点: Claude の 2 種類の host の間の file lock と mutex の共有は、2026-12-20 に疎通した（§1 現況）。Codex の host からは未確認。確かめられる時に R4 で足す。それ以外の経路（`watch-unity-run.ps1`、CIM の照会・Terminate、`git worktree add --detach`）は既存の運用で通っている。
- 動作確認（Phase B の後。実行担当は B の session でよい。判定の入力にはしない）: 実装の head の checkout で `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter <R の短い filter と同じ形の filter> -OutputRoot <新しい directory>` を 1 回流し、`watchExit=0`、`stepStatus=passed`、invocation の directory に `run-slot.json`（`outcome=acquired`、`releaseReason`）、runner の stdout に `UNITY_RUN_SLOT` の取得と返却の行がある事を観測する。他の session の run が居れば、待ちの行が出る事も観測する（居なければ観測しない）。
- 人間の判断が必要な条件と合意した担当・証拠の受け入れ方: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし（判定 C は限定 run の出力、patch の run の出力、R1〜R4 の原記録を読んで照合する）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、CI の offline-checks。
- A0/A1 主担当・モデル・ベンダー: AI の担当（Claude Opus 5.5、Anthropic）。
- 独立レビュー・証拠の監査の担当・モデル・ベンダー: 未定。Phase A〜C に関与していない session とし、使える別系列があれば充てる（`flow.md` の独立性）。
- 独立性の推奨（別系列）を満たせない場合の記録: 該当時に書く。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-20。どれも主担当と同じモデル系列の別 session（subagent）で、起草の会話を持たない。互いの指摘を渡していない。同じ系列なので共通の盲点がありうる）:
  - 入力版: 固定 base `a64b9fe05be647f87613865371ec56d899b13a60` の clean detached checkout（各担当が HEAD と clean を照合して一致）と、checkout の外の HANDOFF の固定 copy（revision 1、sha256 `2a803b22a63ebf0f7a7b79913c5ac88288fdf8ba0ba9ff5b27d9fc1fec4d135f`）。
  - R-A アーキテクチャゲート（Claude Opus 5.5、Anthropic）: 重要 3・軽微 2。
  - R-B 不変条件の反証と並行処理（同上）: 重要 5・軽微 5。I1・I3・I5・I6 は破る順序を挙げられず、I2・I4 は挙げた。
  - R-C 目的レビュー（同上）: 渡したのは §1 の目的・利用者の原文だけ（sha256 `f3089520c5660a6a3b767c276520085bf7c34365c8b3f58d15a94ae91ca9ea65`）。回答を記録した後、同じ担当に A0 の packet（§1 の目的〜現況、owner の要求の問いの列、本文へ転記した実装制約。sha256 `de96f7b570c9c0babb2dd364a71f7df2821d7e05265589437b5a6756d32592fe`）を渡して代替構成を出させた（R-C2）。**盲検の制約:** 転記した実装制約の中に初稿の決定の番号と要点（D-5 の handle を継承させない事、AC3、I4・I5）が混じっていたので、R-C2 は初稿から完全には独立していない。目的のやり直し用の未関与の担当は残してある（A3 で目的・利用者の欄は変えていない）。
- A3 統合担当・モデル: 主担当（Claude Opus 5.5、Anthropic）。採否:
  - **採用（本文を直した）:**
    - R-A1 process の seam の形が E5 と両立しない → §3 の `run-tests.ps1` の行に、起動の seam（handle を返す）と時計の seam、runner の poll の待ちを明記。AC7 の文を「signal の後か E5 の時に返す。生きていて XML が未完成の間は持つ」に直した。§4 の順序 3 に既存の fake の写し方を書いた。
    - R-A2・R-B8 新しい見張りが古い runner へ未知の引数を渡す → `-SlotWaitMinutes` の引数そのものを外し（R-C の「担当が渡す引数を作らない」とも合う）、待ちの上限を 240 分の定数にした。見張りが runner へ渡す引数の列は変えない（E6、AC14）。
    - R-A3 完成と 120 秒の規則が分かれる → 判定を Policy の 1 つの関数にし、runner も使う。見張りの停止の判断は停止規則の code を触らないために変えず、値を揃える事を README に書く（不採用の部分の理由: 停止規則の code の変更はこのスライスの問いではない）。
    - R-A4 command line の分割の二重化 → Policy は `WatchUnityRun.psm1` の既存の export `Split-WindowsCommandLine` を使う。
    - R-A5 `run-slot.json` の形の所有者が 2 つ → 読む関数を Policy に置き、形の正本をそこにした。
    - R-B1 slot を持った後の待ちに上限が掛からず、見張りが早く打ち切る → E3 を札から起動の許可までの合計にし、`launchPermittedAt` を分けて E6 をそこから数える。AC4 と P15 を足した。
    - R-B2 起動の直後に返す誤りが AC で GO になる → AC7・AC8 に「生きていて未完成の間・119 秒の時点では持つ」を足し、P14 を足した。
    - R-B3 返却の時の記録の書込みの失敗が待ちと step を壊す → handle を先に閉じ、記録の失敗は stderr だけにする（E5）。AC8 に名指しの test を足した。
    - R-B4 前の run の XML を再利用した batch を「完成」と読む → 最終書込みが process の作成より後の時だけ完成と読む（AC5、P17）。
    - R-B5 上限 2 で lock を持たない Unity と合わせて 3 本になる → D-7 の数えを「他の生きている slot の持ち主（起動の前でも 1）＋ lock を持たない Unity」にした。起動を直列にする別の lock は要らない（AC11、P16）。
    - R-B6 command line を読めない Unity → 数えない事を known limits として I2 に明記した（数えると、別の権限で開いた人の Editor の import worker 等で全 run が上限まで止まりうるため）。
    - R-B7 待ちの間に上限を下げる → poll のたびと許可の直前に読み直す（E4、AC11）。
    - R-B9 `durationMs` が待ちを含む → 含む（意味は「invocation 全体」のまま）と E7 に書いた。
    - R-B10 CIM の照会の失敗が fail open になりうる → 照会の失敗の間は起動を許さず、上限で失敗する（E3、AC15）。
    - R-B の D-6 の読み違い → 生死の確認と表示の読みの共有の mode を D-6 に明記した。
    - R-C1「作らない: 担当が渡す引数」→ 上の R-A2 と同じ。「待ちを stall の判定に数えない」→ E6。「人の Editor が居る時も黙らない」→ E2 に表示、E6 の summary に件数。「起動前の CIM の数えを求める文書を残さない」→ README の書き換えに入れた（tracked の文書には今その記述は無い）。
  - **不採用:**
    - R-C1「枠を持つ期間を Unity の生存期間と一致させる」の文字どおりの形: D-4・E5 で、XML の完成から 120 秒の後に返す。直接起動した run の終了 stall が PC の全 run を止め続けるのを避けるため（D-4）。生存中の Unity は I2 の数えで扱い、取り残しは数える規則で待つので、保証の中身（取り残しで重ならない）は保つ。
    - R-C2「待ちの上限を設けない」: 止まった相手を無人の担当が際限なく待ち、見張りの上限も定まらなくなるので、240 分の定数を残す。
    - R-C2「`-executeMethod` の batch を数えない（基盤の自己 deadlock を避ける）」: 基盤の `Invoke-ScenarioBatch` は batch の終了を待ってから戻る（`Scenario.psm1` の `Wait-ScenarioLedgerEntry`）ので、同じ case の中で batch と `Invoke-ScenarioTests` は重ならず、自分を待つ deadlock は起きない。別の session の publish と重なるのを防ぐために数える。
    - R-C2「step.json に `queue` の欄を足す」: D-8（step の schema と読み手を変えない）。
    - R-C2「数え直して超えたら slot を返して並び直す」: 並び直すと順番（E1）が崩れるので、slot を持ったまま待つ（D-7）。
  - **外部計画レビュー 1 巡目（owner、2026-12-20、読んだ commit `3d49d489`、PR #313 のコメント）:**
    - P1 上限を 2 から 1 に下げると未許可の 2 つの持ち主が互いを待ち続ける → 採用。D-6 で札を許可まで保持し、D-7 の数えを「許可済み + 札が古い未許可 + lock を持たない Unity」に変えた。上限を超える番号の slot は新しく取らない。E4 に譲り方を書き、AC11 に owner の示した順序（時計を上限まで進めずに先頭だけが許可され、先頭が返した後に後の側が許可される）を足し、P16 を直して P18 を足した。後の側は slot を返さずに待つ（返すと順位と待ちの起点を持ち直す仕組みが要るが、札を保持すれば両方が保たれる）。
    - D-2 の保証範囲（UserProfile の下なので別の Windows ユーザーとは分かれる）→ 採用。§1 の対象外に書き、README の節にも書く（§3 の README の行）。
    - 影響する A2 観点の再レビューの要否: 要らないと判断した。直した所は D-6・D-7 の数えの規則と、それを確かめる AC11・patch だけで、責務の配置と依存は変えていない。修正差分は外部計画レビューの 2 巡目が読む。
  - **外部計画レビュー 2 巡目（2026-12-20。起草の会話を持たない主担当と同じモデル系列の別 session。入力は 1 巡目の指摘・修正差分 `3d49d489..06da811d`・`06da811d` の HANDOFF 全文で、sha256 を照合済み）:** P1 解消、D-2 解消、新しい阻害の指摘なし。上限 1・2、上限の上げ下げ、持ち主の kill、記録の書込みの遅れで、上限の超過・相互の待ち・飢餓を起こす順序は挙げられなかった。軽微 2 件はどちらも採用した: (1) AC11 の前半に D-7 の旧文（上限 2 で L が居る時に両方が待つ）が残り、正しい実装が落ちる → 「A だけが許可を得る」に直した。(2) E2 の「自分より前の生きている札の数」の意味が、札を許可まで保持した事で変わった → slot を持って許可を待つ札を含むと定義した。完了の条件（前巡の阻害が閉じ、修正差分に新しい阻害が無い）を満たしたので、3 巡目は置かない。
  - **保留:** なし。
  - **影響する A2 観点の再レビューの要否:** 要らないと判断した。直した所はどれも指摘した担当が示した直し方の範囲で、目的・利用者の欄は変えていない。統合案の全体は Draft PR の外部計画レビューの 1 巡目が読む。
  - **照合の試行:** 対象外（判定 C の照合 script は `なし`。合成 fixture の期待を凍結しない）。

## 6. Phase B 実装結果

- 実装: commit `05f6bf57`（順番待ちの本体）と `eea75e79`（動作確認で見つけた import worker の分類の誤りの修正。下の「HANDOFF との差」の 3）。§3 の file と、下の 1 の test の file を変えた。`Scenario*.psm1`・`UnityProcess.psm1`・`unity/` は変えていない（`git diff --stat a64b9fe0 eea75e79`）。
  - `tools/Harness/UnityRunSlotPolicy.psm1`（新規、226 行）: 分類、XML の完成と 120 秒（`Test-UnityRunPastXmlGrace`。runner の E5 も使う）、札の順、起動の許可（D-7）、待ちの上限、設定の読み、待ちの行の内容、`run-slot.json` の読み（形の正本）、見張りの打ち切りの時刻と summary の `slot`。
  - `tools/Harness/UnityRunSlot.psm1`（新規、424 行）: 置き場の解決と reparse point の検査、札、slot、死んだ札の掃除、CIM の照会、待ちの loop（時計の seam）、行と記録の書込み。公開は `Enter-UnityRunSlot`・`Exit-UnityRunSlot`・`Update-UnityRunSlot`。test は module の中の `New-UnityRunSlotWaiter`・`Step-UnityRunSlotWaiter` を module の scope で呼び、複数の待ち手を 1 poll ずつ進める。
  - `tools/run-tests.ps1`（289 → 385 行）: path 予算の後の `Invoke-RunSlotPreflight`（`run-slot` の preflight の step）、`Invoke-UnityTestProcess` の起動の seam（`-Starter`）と poll の callback（`-OnStarted`・`-OnPoll`）、自分の XML の完成の後の返却（`Invoke-RunnerSlotPoll`）、全経路の返却（Unity の終了の確認の直後に 1 回、`finally` で残りを返す）、path 予算の出力 path への `run-slot.json` と `run-slot.json.tmp`。offline test 専用の差し替え口は `-ProcessInvoker` を `-ProcessStarter`・`-Now`・`-RunSlot`・`-PollMilliseconds` に置き換えた。公開の CLI の引数は変えていない。
  - `tools/Harness/watch-unity-run.ps1`（282 → 294 行）: 打ち切りの時刻を `Get-UnityWatchDeadline`（`run-slot.json` の `launchPermittedAt`）で決め、summary に `slot` を足した。停止の判断と runner へ渡す引数は変えていない。
  - test: `UnityRunSlot.Tests.ps1`（新規、537 行）、`UnityTestRunner.Tests.ps1`（418 → 643 行）、`WatchUnityRun.Tests.ps1`（267 → 316 行）。CI の `offline-checks.yml` に 1 step、`tools/Harness/README.md` に「Unity の run の順番待ち（PC 全体）」の節と見張りの節・path 予算・`durationMs` の文。
- HANDOFF との差（どれも B 適応。凍結した条件の意味・合否、契約、責務配置は変えていない）:
  1. **§3 に無い test の file を 1 つ変えた。** `tools/Harness/tests/UnityObservation.Tests.ps1` が runner の `-ProcessInvoker` を 4 か所で使っていた。§3 の seam の置き換えで動かなくなり、偽の slot を渡さなければ実の置き場と CIM に触れるので、§4 の 3 と同じ形（偽の handle と偽の slot）へ写した。test の名前と期待の値は変えていない。`tools/Harness/tests/ScenarioUnity.Tests.ps1` は runner の `Invoke-UnityTestProcess` を構文木と直接の呼び出しで確かめているので、この関数を残して起動の seam と poll を引数に足し、runner の待ちをその中に置いた（`ScenarioUnity.Tests.ps1` は変えずに 31 件通る）。
  2. **既存の test の 1 件で、最長の出力 file の名前を変えた。** `path budget: output path 259 starts and 260 refuses` は「観測なしで最長は `results.xml`」で長さを計っていた。I6 で `run-slot.json.tmp`（17 文字）が最長になるので、その名前で計るようにした（test の名前と「259 で起動し 260 で拒む」の期待は変えていない）。他の既存の runner の test は、呼び出しの seam だけを写した（`git diff a64b9fe0 05f6bf57 -- tools/Harness/tests/UnityTestRunner.Tests.ps1` の削除の行は seam の 10 か所と `Invoke-Counted` の 1 か所と上の 1 件だけ）。
  3. **import worker の見分け方。** §1 の現況の import worker の command line は途中を `…` で略していたが、実の command line は `-name` を 2 回持つ（`-name AssetImportWorkerHW0 … -nographics -name AssetImport`。2026-12-20 の動作確認で、別の run の `Logs/AssetImportWorkerHW0-prev.log` の COMMAND LINE ARGUMENTS で読んだ）。`05f6bf57` は `-name` が 2 回あると値を決めない読み方をしていたので import worker を数えた（窓のある Editor の import worker も数え、D-3 に反して人の Editor が開いている間 run が待つ欠陥）。`eea75e79` で「どれかの `-name` の値が `AssetImportWorker` で始まれば import worker」にし、AC5 の固定入力を実の引数の全体にした。「import worker は数えない」の規則は変えていない（新しい種類の子 process の規則の追加ではないので、§4 の差し戻しの条件には当たらない）。直した test は `05f6bf57` の分類で赤、`eea75e79` で緑。
  4. **待ちの行の event。** E2 の 6 つの時（`waiting`・`target-changed`・`still-waiting`・`slot-acquired`・`released`・理由の code の `run-slot-timeout` 等）に加え、記録の状態が変わる `launch-permitted`（起動の許可）と `unity-started`（Unity の PID の記録）でも行を出す。E2 の行は減らしていない。
  - 実装の詳細で決めた事: XML の完成の後の 120 秒は「120 秒以上」で数えない・返す（AC5 の文に合わせた。AC8 の「120 秒を過ぎると返す」は 119 秒で持ち 121 秒で返す事で確かめた）。slot の記録を読めない生きている持ち主は、許可済みと同じに数える（待つ側へ倒す。記録の書込みの途中の読みで起きうる一時的な状態）。返却の理由は `unity-exited`・`xml-grace`・`not-launched`（起動の失敗、project lock の拒否を含む）・`unity-wait-failed`・`runner-finished`（`finally` の残り）。slot を持たずに待つ間も、表示のために process を照会する。
  - 行数の警報: `UnityRunSlot.Tests.ps1`（537 行）と `UnityTestRunner.Tests.ps1`（643 行）が 500 行を超え、`UnityRunSlot.psm1` は予想の約 240 行に対して 424 行。どれも分けていない。test の 2 file は §3 の判断（同じ対象を同じ fixture で確かめる）のまま、module は §3 の 3 責務の判断（変更理由と test の方法が同じ）のまま。分けると §3 に無い file が要る。
- 機械検査と offline の test（`05f6bf57` の作業ツリーで全部、`eea75e79` で下の 3 suite を流し直した）: `Harness.Tests.ps1` 38 件・`UnityGate.Tests.ps1` 21 件・`UnityObservation.Tests.ps1` 16 件・`UnityTestRunner.Tests.ps1` 36 件・`Scenario.Tests.ps1` 25 件・`ScenarioDriver.Tests.ps1` 22 件・`ScenarioUnity.Tests.ps1` 31 件・`WatchUnityRun.Tests.ps1` 15 件・`UnityRunSlot.Tests.ps1` 14 件、どれも exit 0・failed 0。`contract-audit`（errors 0）・`contract-audit.tests.ps1`（29 passed）・`docs-audit`（違反 0、警告は既存の検査 3 だけ）。`eea75e79` では `UnityTestRunner`・`WatchUnityRun`・`UnityRunSlot` を流し直し、3 つとも failed 0。受け入れ条件の表の test の名前は全部、各 file の `PASS <名前>` に在る。
- 参考（判定の入力ではない。B の自己点検）: §5 の誤った実装の patch の言明 18 件を手元で 1 件ずつ当て、名指しの test を流した。`05f6bf57` で 18 件とも名指しの test が赤（P14 は 2 件とも）、`eea75e79` で分類を名指す P2・P3・P17 を当て直して赤。当てた file は毎回元の bytes に戻した（patch の file は残していない。判定 C は言明から自分で書く）。
- 未実行: Editor のコンパイル確認（Unity の code を変えていないので対象なし）。Codex の host からの file lock の共有（§5 の R4 の任意の部分）。
- implementation head commit: §0 の欄のとおり。
- Phase B 担当・モデル・ベンダー: AI の担当（Claude Opus 5.5、Anthropic）。動作確認も同じ session。

### 差し戻し 1 巡目の修正（implementation head `601ad93c`）

- 対象: §7 の発見 C の指摘 1（I1。外部実装レビューの P1 と同じ欠陥）と、外部実装レビューの P2（E3）。§8 の独立レビューの 2 件は進行役の決定で阻害ではない（指摘 1 の README の known limits は下で足した。指摘 2 は下の判断の直列化の中で `config.json` を読み直す形になった）。
- 実装: commit `601ad93c`。変えた file は `tools/Harness/UnityRunSlot.psm1`（424 → 464 行）、`tools/Harness/tests/UnityRunSlot.Tests.ps1`（537 → 590 行）、`tools/Harness/README.md`（順番待ちの節の 3 か所）だけ（`git diff --stat eea75e79 601ad93c`）。`UnityRunSlotPolicy.psm1`・runner・見張りは変えていない。
  - **I1:** slot を持つ待ち手は、起動の許可の判断（D-7）を、置き場の `permit.lock` を `FileShare.None` で開いている間に行う（`Step-UnityRunSlotPermit`）。lock の中の順は、持ち主の一覧の読み → process の照会（その一覧で分類する）→ `config.json` の読み直し → 期限の確認 → 数え → 許可なら slot の記録へ `launchPermittedAt` を書く → lock を閉じる。次に判断する待ち手は、lock を開けた時に前の許可を必ず許可済みとして読む。lock を他の待ち手が持つ時は、その poll では判断せずに待つ（`busy`。表示は前の poll の照会の値と今の持ち主の一覧）。slot を取りに行くかは今までどおり札と持ち主の一覧だけで決め、slot の取得を照会の前に移したので、照会は poll ごとに 1 回（slot を持てば lock の中、持たなければ表示のために lock の外）。
  - **E3:** 期限の確認を許可の判断より前に置き、照会の後に時計を読み直した時刻で行う。lock の外の待ち（slot を持たない、lock が `busy`）の期限の確認も、照会の後の時刻で行う。
- 足した test（どちらも `UnityRunSlot.Tests.ps1`。`eea75e79` の module に当てると赤、`601ad93c` で緑。scratchpad に `git archive eea75e79 tools/Harness` を展開し、新しい test の file だけを置いて `-Filter` で流した）:
  - `concurrent-permits-respect-max-runs`: §7 の指摘 1 の順序（`maxRuns` 2、lock を持たない Unity L 1 本、slot は 2 つとも空き、札の古い C と新しい B。C の poll の照会の seam の中で B の poll を 1 回進める）。許可を得た run と L の和が 2 を超えない事、1 つだけが許可を得る事、もう 1 つは次の poll も待ち、L が消えると許可を得る事を確かめる。`eea75e79` では「C permitted, B permitted: 2 runs permitted beside L」で赤。
  - `expired-poll-does-not-permit`: P2 の確認。(a) slot を持って L を待つ間に時計を 240 分進め、その poll で L が消える。(b) 時計を 239 分 59 秒進め、その poll の照会の間に 2 秒進めて L が消える。どちらも `run-slot-timeout`、`launch-permitted` の行が無い、slot と札が返っている事を確かめる。`eea75e79` では (a)・(b) とも `outcome permitted` で赤（(b) は (a) を除いた copy で単独に流した）。
- HANDOFF との差（どれも B 適応。凍結した条件の意味・合否、D-7 の数え方（誰を数えるか）、AC11 の期待、契約、責務配置は変えていない）:
  1. **置き場に `permit.lock` を足した。** D-2 の置き場の中の file の一覧（`slot-<k>.lock`・`queue/`・`config.json`）に無い file である。判断を直列にする手段として発見 C の指摘 1 の修正先の文が許した物で、README の置き場の文に書いた。中身は空で、消さない（AC12 の「消すのは札だけ」は変わらない）。持ち主の process が死ねば OS が閉じるので、取り残しは無い。handle は継承可能にしない。
  2. **`config.json` の読み直しの位置。** 「起動を許す直前」の読み直し（E4）を、lock の中の照会の後に 1 回にした（前は lock の無い判断の前後で 2 回数えていた）。poll の初めの読みも残した（E4 の「poll のたび」）。§8 の独立レビューの指摘 2 の窓（読んだ後、許可までに上限を下げられる）は、判断が lock の中に入った事で他の待ち手との食い違いは無くなったが、人の手の変更との有限の窓は残る（進行役の決定のとおり、凍結した E4 の範囲）。
  3. **README の known limits に、時計が戻った時と同じ tick の札の順を足した。** §8 の独立レビューの指摘 1 への進行役の決定（B の差し戻しで足す）。
- §7 の「記録のみ」の確かめ: 直列化は誰を数えるかを変えないので、README の「許可は札の順に 1 つずつ下りる」は今までと同じく上限を下げた後の持ち主同士の文で、範囲は変わらない。札の新しい B が古い C より先に slot を取って許可を得る事がある点（D-6 と D-7 のとおり）も変わらない（`concurrent-permits-respect-max-runs` の順序では、C が先に slot を取るので C が許可を得る）。
- 行数: `UnityRunSlot.psm1` は 464 行（500 未満）。`UnityRunSlot.Tests.ps1` は 590 行で 500 行を超えたままで、§6 の判断（同じ対象を同じ fixture で確かめる）のまま分けていない。
- 機械検査と offline の test（`601ad93c` の作業ツリー）: `UnityRunSlot.Tests.ps1` 16 件・`UnityTestRunner.Tests.ps1` 36 件・`WatchUnityRun.Tests.ps1` 15 件・`ScenarioUnity.Tests.ps1` 31 件・`UnityObservation.Tests.ps1` 16 件、どれも exit 0・failed 0。`contract-audit` exit 0（違反なし）、`docs-audit` exit 0（検査 1・2 違反なし、警告 7 件は既存の検査 3）。
- 未実行: 動作確認（修正は順番待ちの module の中の判断の順序で、§0 の票のとおり差し戻しでは Unity を流さない。実の 2 本の同時起動は判定 C の R1・R4 が受け持つ）。§5 の誤った実装の patch の当て直し（判断の規則の関数と数えの式は変えていないので、言明の当たる所は同じ。判定 C が言明から書く）。
- Phase B 担当・モデル・ベンダー: AI の担当（Claude Opus 5.5、Anthropic）。1 巡目の B・発見 C と同じモデルの別 session（前の工程の会話を持たない）。

### 動作確認

- 対象 head: `eea75e79`（2 回目）。1 回目は `05f6bf57` で取り、上の「HANDOFF との差」の 3 を見つけて B の中で直した。
- 条件ごとの実行担当・環境・実行したコマンド: B の session、この worktree（clean）、Claude の PowerShell の process。起動の前に CIM で batch の `Unity.exe` が 0 である事を確かめた（1 回目の前は別の session の run が 04:25Z に終わるまで待った）。`pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter 'OneStarMaker.Tests.Editor.TestObservation.ObservationStateTests' -OutputRoot <scratchpad の新しい directory>`（11 件の class）。
- 生の観測（合否は書かない）:
  - 2 回目（`eea75e79`、04:50:18Z〜04:51:04Z）: `watchExit=0`、`stepStatus=passed`、`stepExitCode=0`、counts total 11・passed 11、`forcedStop=false`、`unityAtStart` 0 件。runner の stdout の `UNITY_RUN_SLOT` は `slot-acquired`・`launch-permitted`・`unity-started`・`released`（`releaseReason=unity-exited`）の 4 行。invocation の directory に `run-slot.json`（`event=released`、`outcome=acquired`、`releaseReason=unity-exited`、`slotIndex=1`、`maxRuns=1`、`waitedSeconds=0.031`）。summary の `slot` も同じ値。runner の stderr は空。終わった後、置き場の `queue/` は空、Unity は 0。他の session の run は居なかったので、待ちの行は無い。
  - 1 回目（`05f6bf57`、04:45:27Z〜04:48:13Z）: 起動の前の CIM では 0 だったが、見張りの開始の時には別の session の batch の Unity（PID 35972、`-runTests`、s43c の worktree、04:45:22Z 作成）が居た。runner は `slot-acquired` の直後に `waiting`（`waitingFor.locklessUnity` に PID 35972、`runTests`、その `-projectPath` と `-testResults`）、04:45:46Z に `target-changed`（PID 35972 に加えて、その子の import worker PID 36648 を数えた）を出し、04:46:09Z に `launch-permitted`（`waitedSeconds=38.201`）。別の run の Unity が終わった後に自分の Unity を起動した。step は passed・11 件、`releaseReason=unity-exited`。import worker を数えた事が上の「HANDOFF との差」の 3。
  - 保存先・状態: 2 回の `-OutputRoot` の全体（`watch-summary.json`、runner の stdout・stderr、`launcher.json`、invocation の directory）は B の session の scratchpad にだけ在り、Evidence には保存していない（動作確認は判定の入力にしない）。
- 検証経路の期待と違う観測と、B への差し戻し: 期待（`watchExit=0`、`stepStatus=passed`、`run-slot.json` の `outcome=acquired` と `releaseReason`、取得と返却の行）と違う観測は 2 回とも無い。1 回目の import worker の数えは期待の外の欠陥で、B の中で `eea75e79` に直した（最初の動作確認なので差し戻しの巡には数えない）。
- `未実施` の条件と理由・担当: なし

## 7. Phase C

### 発見 C（1 巡目、対象 head `eea75e79`）

- 種別: 発見 C（GO 判定はしない）。入力: implementation base `a64b9fe0` から head `eea75e79` の完全 diff（11 file、+1907 −37）、HANDOFF §0〜§8（引き継ぐ commit `91b6dce5`）。evidence bundle は使っていない（未生成。発見 C は固定した commit の diff と機械検査で始めてよい）。開始の照合: HEAD = 渡された SHA、作業ツリー clean、`eea75e79` は HEAD の祖先で `eea75e79..HEAD` の差分は HANDOFF だけ、PR #313 の状態ブロックの `引き継ぐ commit` と implementation base / head は §0 と一致。
- 担当・モデル: AI の担当（Claude Opus 5.5、Anthropic）。Phase A の主担当・Phase B と同じモデルの別 session（前の工程の会話を持たない）。同じ系列なので共通の盲点がありうる。
- 構造適合: §3 の責務マップと一致する。判断の規則は全部 `UnityRunSlotPolicy.psm1` の純粋な関数にあり、I/O の module に数え方の規則は無い。依存は §3 の向きのとおり（runner → I/O → Policy → `WatchUnityRun.psm1` の `Split-WindowsCommandLine` だけ、runner と見張り → Policy）。Workflow の module・製品の code・`Scenario*.psm1`・`UnityProcess.psm1`・`unity/` は変えていない。行数の超過（`UnityRunSlot.psm1` 424 行、test の 2 file が 500 行超）は §6 の説明（3 責務の判断と test の fixture の共有）で足りると判断した。`step.json` の形（`run-slot` の step の key の集合は `path-budget` の step と同じ）、公開の CLI の引数、見張りの停止の判断は変わっていない。順番待ちの module に process を止める呼び出しは無い（AC12）。
- 誤った実装の patch の言明（18 件）: 全部、名指しの test が限定 run の file に入り、誤りを入れる所に届き、assert で観測する経路を `eea75e79` の code で読めた。赤にならない理由を示せた言明は無い。判定 C の patch の run に全部残す。
- 現在の問いを阻害する指摘:
  1. **[I1 違反] D-7 の起動の許可の判断が、slot を取る前に読んだ持ち主の一覧で数える。** `UnityRunSlot.psm1` の `Step-UnityRunSlotWaiter` は poll の初めに持ち主の一覧（`Get-UnityRunSlotHolders`）を読み、process の照会（CIM）の後に slot を取り、同じ poll で、その前に読んだ一覧のまま D-7 を数えて許可する（`Step-UnityRunSlotWaiter` の 296・301・327〜337 行。許可の直前に読み直すのは `config.json` だけ）。順序: `maxRuns` 2、lock を持たない batch の Unity L が 1 本、slot は 2 つとも空き、札の古い C と新しい B が待つ。(1) C の poll が持ち主の一覧を読む（空）。(2) C の CIM の照会の間に、B の poll が slot 1 を取り、「許可済み 0 + 古い未許可 0 + L 1 = 1 < 2」で許可を得る（C は slot を持たないので数えられない。これ自体は D-7 のとおり）。(3) C は slot 1 の共有違反で slot 2 を取り、(1) の空の一覧で「0 + 0 + 1 < 2」と数えて許可を得る。B と C の Unity と L の 3 本が上限 2 で同時に動く（I1「lock を知る run が起動する時点で上限を超えない」の違反）。窓は 1 回の CIM の照会の時間（数百 ms）で、2 本の run を同じ秒に起動した時（§1 の実例と R1 の形）に開く。上限を 2 から 1 に下げた後に番号の大きい slot を持つ未許可の持ち主が居る時も、同じ古い一覧で 2 つが許可を得る。一次証拠: offline の再現の script（発見 C の session の scratchpad の `d7-race-repro.ps1`。実の module を import し、C の照会の seam の中で B の `Step-UnityRunSlotWaiter` を 1 回進める）が `eea75e79` で「B: permitted slot 1、C: permitted slot 2、C が数えた lock を持たない Unity 1、maxRuns 2」を出した。既存の test が拾わない理由: AC11 の `max-runs-config` は待ち手を 1 poll ずつ順に進めるので、1 つの poll の中の読みと許可の間に他の待ち手が許可を得る順序を通らない。
     - 修正先: B 適応（新しい事実の分類）。直すのは D-7 の数えと許可を、他の待ち手の取得・許可と食い違わない読みの上で行う実装で、I1・D-7 の数え方（誰を数えるか）・AC11 の期待・責務の配置は変えない。判断の窓を閉じる仕組み（例: 自分の slot と記録を書いた後に持ち主を読み直すだけでは、他の待ち手の読みと許可の書込みの間の窓が残るので、許可の判断を置き場の中で直列にする等）は B が選び、置き場に file を足すなら §6 の「HANDOFF との差」と README の置き場の文に書く。D-7 の数え方そのもの（例: slot を持たない古い札を数える）を変える必要が出たら A 再開に当たるので、B は直さずに止まる。修正には、上の順序（1 つの poll の読みと許可の間に他の待ち手が許可を得る）を照会の seam で再現して `eea75e79` で赤、修正後に緑になる test を `UnityRunSlot.Tests.ps1` に足す（受け入れ条件の追加ではなく、I1 の修正の確認。名前は B が決めて §6 に書く）。
- 後続スライスの入力（違反根拠なし。現スライスを拡張しない）: なし。
- 記録のみ（阻害ではない）: `maxRuns` 2 では、札の古い C が次の poll で slot を取る前に、札の新しい B が slot を取って許可を得る事がある（D-6 は古い札が slot を持たない時も「空いている slot の数より小さい」なら新しい札に取らせ、D-7 は slot を持たない札を数えない）。E1 は上限 1 の条件で、AC11 の「A だけが許可を得る」は両方が持ち主の時なので、凍結した条件には違反しない。README の順番待ちの節の「許可は札の順に 1 つずつ下りる」は、上限を下げた後の持ち主同士の文として読む。上の阻害の修正で D-7 の読みを直す時に、この文の範囲が変わらない事を B が確かめる。
- 実行した機械検査と test（`eea75e79` と同じ tool の tree の HEAD `91b6dce5` で、Unity は起動していない）: `pwsh -NoProfile -File tools/contract-audit.ps1` exit 0（違反なし）、`pwsh -NoProfile -File tools/docs-audit.ps1` exit 0（検査 1・2 違反なし、警告 7 件は既存の検査 3）、`UnityRunSlot.Tests.ps1` 14 件・`UnityTestRunner.Tests.ps1` 36 件・`WatchUnityRun.Tests.ps1` 15 件・`ScenarioUnity.Tests.ps1` 31 件・`UnityObservation.Tests.ps1` 16 件、どれも exit 0・failed 0。
- 未確認: 実機の R1〜R4（判定 C）。上の阻害の順序を実の Unity と CIM で起こす確認はしていない（offline の再現で、実の module の判断の経路を通した）。
- B と発見 C の差し戻しの巡: これで 1 巡目の差し戻し（上限 4 巡）。修正の後の発見 C は修正差分だけを読む。

### 発見 C（2 巡目、修正差分、対象 head `601ad93c`）

- 種別: 発見 C（GO 判定はしない）。入力: 修正差分 `git diff eea75e79 601ad93c -- tools/`（`UnityRunSlot.psm1`・`UnityRunSlot.Tests.ps1`・`README.md` の 3 file）、HANDOFF §0〜§8（引き継ぐ commit `3aa5f36d`）。開始の照合: HEAD = 渡された SHA、作業ツリー clean、`601ad93c` は HEAD の祖先で `601ad93c..HEAD` の差分は HANDOFF だけ。
- 担当・モデル: AI の担当（Claude Opus 5.5、Anthropic）。1 巡目の発見 C・Phase B と同じモデルの別 session（前の工程の会話を持たない）。同じ系列なので共通の盲点がありうる。
- 前の巡の指摘の解消:
  - 発見 C 1 巡目の指摘 1・外部実装レビューの P1（I1）: 閉じた。slot を持つ待ち手の D-7 の判断は全部 `Step-UnityRunSlotPermit` の中で、`permit.lock`（`FileShare.None`、`OpenOrCreate` で作成と保持が 1 つの呼び出し、継承不可）を持つ間に、持ち主の一覧をその場で読み、許可なら `launchPermittedAt` を slot の file へ書いて flush してから lock を閉じる。許可は必ずこの lock の中でだけ下り、前に許可を得た持ち主は次の判断の読みで許可済みとして見える（記録を読めない持ち主は許可済みと数える）。判断の時に見えない持ち主は未許可で、自分が lock を取った時に前の許可を数えるので、上の I1 の順序（読みと許可の間に他が許可を得る）は閉じる。slot の取得は lock の外のままだが、取得は D-6 の判断で、起動の許可ではない。D-7 の数え方（誰を数えるか）と `Test-UnityRunLaunchPermitted` は変わっていない。
  - 外部実装レビューの P2（E3）: 閉じた。lock の中では照会の後に時計を読み直して期限を許可の判断より前に確かめ、lock の外（slot を持たない、`busy`）でも照会の後の時刻で確かめる。
  - 足した 2 件の test が `eea75e79` の module で赤である事を自分で確かめた（scratchpad に `git archive eea75e79 tools/Harness` を展開し、`601ad93c` の test の file だけを置いて `-Filter`）: `concurrent-permits-respect-max-runs` は「C permitted, B permitted: 2 runs permitted beside L under maxRuns 2」、`expired-poll-does-not-permit` は「target gone on the poll past the limit: outcome permitted」で赤。`601ad93c` では緑。
- 修正差分の新しい阻害: なし。確かめた点: `Step-UnityRunSlotPermit` の戻り値は 1 つの文字列だけ（中の呼び出しは pipeline へ出さない）。lock の中の例外は `finally` で lock を閉じ、呼び手が `run-slot-unavailable` にして slot と札を閉じる（I3・D-9）。許可の記録の書込みの途中で失敗しても slot を閉じて起動しない。`permit.lock` は `slot-*.lock` の列挙に入らず、消されない（AC12 の「消すのは札だけ」は変わらない）。`config.json` の読み直しは lock の中の照会の後で、poll の初めの読みも残る（E4）。`busy` の間は許可せず、期限は確かめる（E3）。README の追記は code と一致し、「許可は札の順に 1 つずつ下りる」の範囲は §6 の確かめのとおり変わらない。§6 の「HANDOFF との差」1〜3 は B 適応の範囲（凍結した条件の意味・合否、D-7 の数え方、契約、責務配置を変えない）と判断した。
- 記録のみ（阻害ではない）:
  - `concurrent-permits-respect-max-runs` は、他の待ち手を判断の lock の中（照会の seam）で進めるので、「lock は使うが、持ち主の一覧を lock の外の poll の初めの読みのまま数える」誤りを拾わない。この誤りを `601ad93c` の module の写しに入れると 16 件とも緑だった（scratchpad の写しで確かめた）。その誤りは札の新しい R が poll の初めに一覧（空）を読んで slot を取り、lock を取る前に札の古い O が slot を取って許可を得る順序で上限を超える（拾うには `slot-acquired` の記録の書込みの seam で O を進める）。`601ad93c` の code は lock の中で読むのでこの順序は起きず、test は受け入れ条件の test ではない（§6 の修正の確認）ので、凍結した条件の違反ではない。
  - 判断の lock は process の照会（CIM。`Get-CimInstance` に期限は無い）の間も持つので、1 つの待ち手の照会が戻らないと、他の slot を持つ待ち手は `busy` のまま許可を得ず、待ちの上限で `run-slot-timeout` になる。起動を許す側へは倒れない（I1・E3 は守られる）。照会が戻らない待ち手自身が止まるのは修正の前と同じ。
- 後続スライスの入力（違反根拠なし。現スライスを拡張しない）: なし。
- 実行した機械検査と test（`601ad93c` と同じ tool の tree の HEAD `3aa5f36d`、Unity は起動していない）: `pwsh -NoProfile -File tools/contract-audit.ps1` exit 0、`pwsh -NoProfile -File tools/docs-audit.ps1` exit 0（検査 1・2 違反なし、警告 7 件は既存の検査 3）、`UnityRunSlot.Tests.ps1` 16 件・`UnityTestRunner.Tests.ps1` 36 件・`WatchUnityRun.Tests.ps1` 15 件・`ScenarioUnity.Tests.ps1` 31 件・`UnityObservation.Tests.ps1` 16 件、どれも exit 0・failed 0。
- 未確認: 実機の R1〜R4（判定 C）。
- B と発見 C の差し戻しの巡: 1 巡目の差し戻しは、発見 C の側で収束した（上限 4 巡）。

### 外部実装レビュー（1 巡目、読んだ head `eea75e79`）

- 依頼: 2026-12-20 04:54Z に PR #313 のコメントに依頼文を置いた（head `eea75e79`）。所見: 2026-12-20 05:02Z の PR #313 のコメント（owner の account）。回答の先頭の SHA は `eea75e79eb12fb08081892cca227f8636bca4979`（本文には「PR head 91b6dce5」ともあり、`eea75e79..91b6dce5` は HANDOFF だけなので同じ実装を読んだ）。静的レビュー。
- 前の巡の解消: 外部計画レビュー 1 巡目の P1（上限 2→1 の相互待ち）は、未許可の持ち主を札の順で数える変更と AC11 で解消と確認された。
- **P1 [阻害、I1・AC11]** 取得前の観測で起動を許可できる（`UnityRunSlot.psm1` 296〜303・314〜343 行）。上限 2、L 1 本で、A と B が照会の中で同期して両方が持ち主 0 を見ると、両方が許可を得て 3 本になる。発見 C の指摘 1 と同じ欠陥（進行役が code で確かめた）。B へ戻す。
- **P2 [阻害、E3・AC4]** 期限を過ぎた poll で待つ相手が消えると、期限の判定（348 行）より許可（343 行の return）が先に出る。照会の間に期限をまたぐ時も poll の初めの時刻を使う。進行役が code で確かめた（期限の判定は許可の判断の後にある）。B へ戻す。求められた確認: 期限を過ぎると同時に待つ相手が消える時計の seam の case で、timeout、許可の event なし、slot と札の返却。

### 外部実装レビュー（2 巡目、読んだ head `601ad93c`）

- 所見: 2026-12-20 05:24Z の PR #313 のコメント（owner の account）。回答の先頭の SHA は `601ad93cdd4bf5aa7939f7a88d14a6724fba98e7`。読んだ範囲は修正差分 `eea75e79..601ad93c`（`3aa5f36d` までの追加は HANDOFF だけと確認されている）。静的レビュー。
- 1 巡目の P1（I1・AC11）・P2（E3・AC4）は解消。修正差分に新しい阻害の指摘は無い。

### 判定 C（対象 head `601ad93c`）

- 判定: **GO**。§2 の判定定義（受け入れ条件の表の test が限定 run で全部 `PASS`、§5 の誤った実装の patch が全部、名指しの test を赤にする、実機の R1〜R4 が §5 の期待を満たす。R4 の Codex の部分は任意）を全部満たした。
- 開始の照合: HEAD = 渡された SHA `c435b8b4`、作業ツリー clean、`601ad93c` は HEAD の祖先で `601ad93c..HEAD` の差分は HANDOFF だけ、PR #313 の状態ブロックの `引き継ぐ commit` と implementation base / head は §0 と一致。PR の新着は外部実装レビュー 2 巡目（§7 に記録済み）まで。
- 担当・モデル: AI の担当（Claude Opus 5.5、Anthropic）。実行担当と判断担当は同じ session。Phase B・発見 C と同じモデルの別 session（前の工程の会話を持たない）で、同じ系列なので共通の盲点がありうる。
- checkout: head の clean な detached worktree を 3 つ（X・Y は R 用、P は限定 run と patch の run 用）、base の Z を 1 つ（どれも `git worktree add --detach`、root は path 予算の内）。R の後も 4 つとも clean。
- 受け入れ条件の表の test の限定 run（P、2026-12-20 05:27〜05:28Z）: `UnityRunSlot.Tests.ps1` 16 executed・0 failed、`UnityTestRunner.Tests.ps1` 36・0、`WatchUnityRun.Tests.ps1` 15・0、3 つとも exit 0。表の 21 件と差し戻しで足した `concurrent-permits-respect-max-runs`・`expired-poll-does-not-permit` の 23 件が、どれも `PASS <名前>` で 1 回ずつ在る。機械検査（P）: `contract-audit` exit 0（違反なし）、`docs-audit` exit 0（検査 1・2 違反なし、警告 7 件は既存の検査 3）。
- 誤った実装の patch の run（P、05:30〜05:35Z）: §5 の言明から patch の file を 18 本書き（製品の file の置き換え。P5 は起動の seam の例外の経路の返却 2 か所と `finally` の返却、P12 は置き場を使えない 2 つの返り値、P15 は lock の中と外の期限の確かめ。どれも 1 つの誤りを成す最小の箇所）、patch ごとに head へ当てて名指しの test の file 全体を流し、戻して clean を確かめた。名指しの test は全部 `FAIL`（P14 は 2 件とも）。

| patch | 受け入れ条件 | 名指しの test | 結果 | file の失敗数 |
|---|---|---|---|---|
| P1 | AC4 | `waits-for-lockless-batch-unity`、`waits-for-orphaned-unity` | 2 件とも FAIL | 7 |
| P2・P3・P17 | AC5 | `classifies-unity-processes` | FAIL | 各 1 |
| P4 | AC7 | `slot-is-released-after-unity-on-every-path` | FAIL | 3 |
| P14 | AC7、AC8 | `slot-is-released-after-unity-on-every-path`、`slot-is-released-after-xml-grace` | 2 件とも FAIL | 3 |
| P15 | AC4 | `wait-limit-covers-post-acquire-wait` | FAIL（test の poll の上限 50 回で止まる） | 集計の行なし（下） |
| P16・P18 | AC11 | `max-runs-config` | FAIL（P16「A (older ticket) was not permitted after the limit was lowered」、P18「B (newer ticket) was permitted before A」） | 集計の行なし（下） |
| P5 | AC7 | `slot-is-released-after-unity-on-every-path` | FAIL | 1 |
| P6 | AC8 | `slot-is-released-after-xml-grace` | FAIL | 2 |
| P7 | AC6 | `slot-timeout-writes-preflight-step` | FAIL | 1 |
| P8 | AC9 | `waiters-acquire-in-ticket-order` | FAIL | 2 |
| P9 | AC11 | `max-runs-config` | FAIL | 2 |
| P10 | AC2 | `killed-waiter-ticket-is-skipped` | FAIL | 1 |
| P11 | AC3 | `slot-handle-is-not-inherited` | FAIL | 1 |
| P12 | AC15 | `slot-root-fails-closed` | FAIL | 1 |
| P13 | AC14 | `max-minutes-counts-from-launch-permission` | FAIL | 1 |

  - P15・P16・P18 の run は file の最後の一時 directory の削除が、失敗した test が開いたまま残した札の file で例外になり、`executed, failed` の集計の行が出ずに exit 1 で終わった。名指しの test の `FAIL <名前> :` の行と assert の message は出ており、赤の読みは変わらない。どの run の後にも test の子の pwsh は残っていない。
- 実機（T3。§5 の検証経路）: 短い filter は `OneStarMaker.Tests.Editor.TestObservation.ObservationStateTests`（2026-12-16 の全回帰ゲートの XML で total 11、duration 0.013 s）。共通の準備は別の session の全回帰ゲート（batch の Unity 1 本、05:48Z 前に終了）が終わるのを待ってから、X・Y・Z の順に 1 本ずつ流した（3 本とも `watchExit=0`・`stepStatus=passed`・11/11）。各 R の起動の前に CIM で batch の `Unity.exe` 0、slot の持ち主 0、札 0 を記録した。CIM の標本は R ごとに 1 秒ごと（失敗の標本 0）。
  - **R1**（06:06:46Z）: X と Y の見張りを 25 ms の間で別々の process から起こした。2 本とも `watchExit=0`・`stepStatus=passed`・11/11・`forcedStop=false`。2 つの checkout の batch の Unity が同時に在った標本は 74 件中 0。Y の runner が先に札を取り（札の名前の ticks が 21 µs 古い）、X が `waiting`・`target-changed` の行で Y（checkout の root `rqY`、filter、runner の PID 21200）を待ち、X の `launchPermittedAt` 06:07:25.777 は Y の Unity の最後の標本 06:07:25.144 より後。runner の process の作成は X が 19 ms 先だったので、「後に起動した側」を runner の起動で読むと待った側と食い違う。両方の読みが重なる順で取るため、同じ手順を 2 つの起動の間を 500 ms あけて流した（**R1b**、06:11:17Z、1 秒以内）: 見張り・runner・札のどれも X が先、Y が X（`rqX`、filter、runner の PID 18692）を待ち、Y の `launchPermittedAt` 06:11:57.732 は X の Unity の最後の標本 06:11:56.720 より後、同時の標本 88 件中 0、2 本とも passed・11/11。判定は R1 と R1b の両方で期待を満たす（どちらの読みでも合否は変わらない）。
  - **R2**（06:08:09Z）: X で `run-tests.ps1` を直接起こし、子の Unity（PID 38248）が現れた所で、自分が起こした runner の pwsh（PID 23172。CIM で command line が X の `run-tests.ps1`、親が driver、Unity の親がこの PID である事を確かめた）を CIM の `Terminate` で止めた（戻り値 0）。続けて Y で見張りを起こした。Y は `waiting` の行で X の Unity（PID 38248、`-projectPath` が X、`runTests`）を lock を持たない Unity として待ち、`launchPermittedAt` 06:08:46.298 は X の取り残しの Unity の最後の標本 06:08:45.128 より後。X の取り残しの Unity は誰も止めず、自然に終わった。Y は passed・11/11、同時の標本 78 件中 0。
  - **R3**（06:09:36Z）: Z（base の runner）の Unity（PID 10204）が現れた後に X で見張りを起こした。X は Z の Unity（`-projectPath` が Z、`runTests`）を待ち、`launchPermittedAt` 06:10:14.828 は Z の Unity の最後の標本 06:10:12.603 より後。X・Z とも passed・11/11、同時の標本 76 件中 0。Z の runner は `UNITY_RUN_SLOT` を出さない（slot を知らない）。
  - **R4**（06:13:59Z）: X を Claude の PowerShell の process（祖先 `pwsh` ← `cmd` ← `claude.exe`）から、Y を Claude の Bash の子の pwsh（祖先 `pwsh` ← `bash` ×3 ← `claude.exe`）から、同じ時刻の合図で 502 ms の間で起こした。Y が X（`rqX`、filter、runner の PID 38620）を待ち、Y の `launchPermittedAt` 06:14:40.731 は X の Unity の最後の標本 06:14:38.865 より後、同時の標本 160 件中 0、2 本とも passed・11/11。Codex の host の回: 未実施（任意の部分。この判定では Codex の session から Unity の batch を起こさなかった）。
  - R の後: batch の Unity 0、slot は空き、札 0。runner・見張りの stderr は全部空。
- 記録のみ（阻害ではない）: R1 の 25 ms の間では、見張りを起こした順・runner の process の作成の順と、札を取った順が食い違った（札は runner が起動して path 予算の検査を終えた後に作るので、数十 ms の差では順が入れ替わりうる）。E1 は札の順で定めているので、凍結した条件の違反ではない。
- 未確認: Codex の host からの file lock の共有（R4 の任意の部分）。
- evidence bundle と C' の blind bundle: §0 の欄のとおり（どちらも `evidence stage`、送信担当の別 process の fetch で全 file の hash の一致を確かめた）。

### 全回帰ゲート

- 状態: **通過**（既知の終了 stall の例外。`flow.md` の全回帰ゲート）。2026-12-20、検証の側の実行担当（実装の session ではない新しい session）。
- 流した head: `d48663a8b16ee91bb7c1d7c98f2d9bc993be0c0e` の clean な checkout（`git status --porcelain --untracked-files=all` は空）。implementation head `601ad93cdd4bf5aa7939f7a88d14a6724fba98e7` からの差分は `docs/handoff/UNITY_RUN_QUEUE.md` の 1 file だけなので、製品と runner は最終の head と同じ。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <新しい directory>`（空 filter。見張りが `pwsh tools/run-tests.ps1 -WithGraphics` を起動。step の `filter` は空、`withGraphics=true`、`platform=EditMode`、Unity 6000.6.9f1）。
- 起動の前の記録（06:29:44Z）: batch の `Unity.exe` 0（窓のある Editor も 0）、slot の置き場の `queue/` は空、`slot-1.lock` と `permit.lock` は `FileShare.Read` で開けた（持ち主 0）。runner は待たずに slot 1 を取った（`run-slot.json`: `outcome=acquired`、`waitedSeconds=0.288`、`maxRuns=1`、`editorsSeen` 0、`releaseReason=xml-grace`）。
- step: `status=passed`、`exitCode=0`、`failure` 空、compile error 0。XML: total 4509 / passed 4452 / failed 0 / skipped 57 / inconclusive 0、root の result `Passed`。skipped 57 は理由が空の 55 件（`[Explicit]` の benchmark と ContentUnits の case 等）と、R8 の手動の 2 件。
- 終わり方: XML の完成（`results.xml` の最終書込み 07:25:10Z、見張りが完成を見たのは 07:25:23Z）の後、`unity.log` は `Exiting with code 0 (Ok)` を出したが Unity（PID 40728）が終わらず、既知の終了 stall と同じ症状（thread 1、30 秒で CPU 時間が 29.5 秒増えた）だった。見張りが 120 秒の後に自分の run の Unity と確かめて（親が runner の pwsh 27872、`-projectPath`・`-testResults` が一致、作成が run の開始の後）`Terminate` で止めた（07:27:54Z、戻り値 0、居なくなった事を確認）。止めた後に runner が終わって step が在る。見張り: `watchExit=0`、`watchReason=runner-exited-after-forced-stop`、`forcedStop`・`stopConfirmed`・`runnerExitedAfterStop` が真。`stall-note.json` と見張りの summary は同じ証拠に入れた。終了 stall の例外の条件（症状の一致、XML の完成の後の停止、自分の run の Unity だけ、止めた後の step、summary の 2 つの真、note と summary の同梱）を全部満たすので、自然終了の run と同じに読む。stall の原因は調べていない（停止規則）。
- 受容した失敗と結んだ既知の課題: なし（failed 0）。
- 所要時間: 見張りの全体 58.1 分（06:29:50Z〜07:27:57Z）、step の `durationMs` 3,483,732（順番待ち 0.3 秒を含む）、XML の duration 3,246.9 秒（06:30:57Z〜07:25:04Z）。
- 証拠: `-OutputRoot` の全体（`watch-summary.json`、`launcher.json`、runner の stdout・stderr、見張りの呼び出しの出力、起動の前の記録、invocation の directory の `step.json`・`results.xml`・`unity.log`・`run-slot.json`・`stall-note.json`）を task `unity-run-queue` の `evidence stage` でローカル固定した（未昇格）。取得案内は repo の外の `evidence-guides/unity-run-queue/unity-run-queue-full-gate-evidence-guide.md`（送信担当の別 process の fetch で `status=passed`、12 file の hash が元と一致。受け手の確認は未実施）。判定 C の evidence bundle と C' の blind bundle には入れていない。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 完了（2 巡目で未解決の阻害なし。下）、証拠の監査 完了（PASS。下）

### 独立レビュー（1 巡目、読んだ head `eea75e79`）

- 担当・モデル: Codex CLI（`gpt-5.6-luna`、effort medium、OpenAI）。Phase A〜C の担当（Anthropic）と別系列。新しい session、read-only の sandbox、静的レビュー（test は実行していない）。
- blind の入力（進行役が固定の commit から作り、加工していない）: 凍結した計画（`29fbe3a9` の HANDOFF）、Phase B の実装結果（`91b6dce5` の HANDOFF の §6 だけ）、完全 diff（`a64b9fe0..eea75e79`、HANDOFF を除く）、head の `tools/`・`.github/`・`AGENTS.md`・`.agents/skills/osm-workflow/` の `git archive`。発見 C と外部実装レビューの所見、PR は渡していない。
- 指摘 1（担当の分類は阻害。E1・D-6・I1）: 札の順を UTC の ticks と GUID の文字列で決めるので、同じ tick では GUID の順になり、時計が戻ると後の札が先に並ぶ。**進行役の決定: 阻害ではない。** 札の名前の形は凍結した D-6（`queue/<UTC の ticks 19 桁>-<GUID 32 桁>.json`）そのもので、実装は計画どおりである。順が崩れても数える本数は変わらず、I1 は破られない。同じ tick（100 ns）の 2 つの札には観測できる先後が無い。時計が戻った時に FIFO（E1）が崩れる事は、README の順番待ちの節の known limits に書く（B の差し戻しで足す。足さなければ Phase D で harvest の時に足す）。
- 指摘 2（担当の分類は阻害。I1・E4）: `config.json` を許可の直前に読み直した後、許可を返すまでに上限を下げられる窓がある。**進行役の決定: 阻害ではない。** E4 が凍結したのは「poll のたびと、起動を許す直前に読み直す」で、実装はそのとおりである。人の手の設定の変更と読みの間の有限の窓は、どの読み方でも残る（D-7 も、下げる前に許可を得た run は止めず、一時的に新しい上限を超えうると書く）。B が許可の判断を直列にするなら、読み直しをその中に置く事を票で勧めた。
- 後続の入力として担当が挙げた物: 実の kill・PID の再利用・handle の継承は実行していない（判定 C の R1〜R4 と AC2・AC3 が受け持つ）。Codex の host との file lock の共有は未確認（R4 の任意の部分）。
- 突き合わせ（発見 C と外部実装レビューの所見を記録した後）: 発見 C の指摘 1 と外部実装レビューの P1 は同じ欠陥で、独立レビューは挙げていない。外部実装レビューの P2 は他の 2 つが挙げていない。独立レビューの 2 件は他の 2 つが挙げていない。

### 独立レビュー（2 巡目、読んだ head `601ad93c`）

- 担当・モデル: Codex CLI（`gpt-5.6-luna`、effort medium、OpenAI）。新しい session、read-only の sandbox、静的レビュー。入力: 1 巡目の自分の答えと、その 2 件への進行役の決定（上の 2 行だけ）、修正差分（`eea75e79..601ad93c`、HANDOFF を除く）、凍結した計画（`29fbe3a9` の HANDOFF）、head の `tools/`・`.github/`・`AGENTS.md`・`.agents/skills/osm-workflow/`。**blind の制約:** 修正差分の test の comment が、直した理由の出所（発見 C 1 巡目の指摘 1、外部実装レビュー 1 巡目の P1・P2）と欠陥の中身を書いている。code そのものなので加工せずに渡した。2 巡目は修正の出所を知って読んだ。
- 1 巡目の決定: 2 件とも同意。
- 新しい指摘 1（担当の分類は阻害。E1・D-6・D-7・I1）: A が `permit.lock` を持って判断している間に、札の古い B が lock の外で slot を取ると、A の読みに B が入らず、A が先に許可を得る（手順 1 は「上限 1 で A が slot を持ち、B は持たない」、照会の間に上限を 2 へ上げる）。**進行役の決定: 阻害ではない。** 上限 1 で slot を持たない古い札が生きている間、新しい札は slot を取りに行かない（`Test-UnityRunSlotMayAcquire` の「古い未取得の札の数 < 空き」が 1 < 1 で偽）。手順 1 が成り立つのは、時計が戻って後の札が古い名前を持つ時だけで、1 巡目の指摘 1 の決定で known limit とした事象である。上限 2 で新しい札が先に許可を得る順は、発見 C 2 巡目・1 巡目の記録のとおり凍結条件の範囲内である（E1 は上限 1 の条件、AC11 の「A だけが許可を得る」は両方が持ち主の時）。どちらの順でも I1 の本数は超えない。2 巡目以降の指摘として、常時契約への違反にも、不変条件を破る順序にも当たらない（`flow.md` の計画の外部レビューと同じ基準）。
- 見られなかった範囲（担当の記録）: 実の kill・PID の再利用・handle の継承・host 間の file lock は確かめていない（判定 C の R1〜R4）。
- 突き合わせ: 発見 C 2 巡目の「記録のみ」の 2 件（足した test が lock の外の読みを拾わない事、照会の間 lock を持つ事）は独立レビューが挙げていない。独立レビュー 2 巡目の指摘は、発見 C が 1 巡目の「記録のみ」に書いた上限 2 の順と同じ範囲の事象である。

### 証拠の監査（1 巡目、読んだ head `601ad93c`）

- 結論: **PASS**。阻害の指摘なし。
- 担当・モデル: Codex CLI（`gpt-5.6-luna`、effort medium、OpenAI）。実装（Anthropic）にも判定にも関わっていない新しい session、read-only の sandbox。同じ test の再実行はしていない。
- 入力: C' の blind bundle（task `unity-run-queue` の `evidence stage`、§0 の取得案内）を進行役が fetch し（`status=passed`）、`INDEX.sha256.txt` の 285 件の hash の一致を確かめて、加工せずに渡した。所見の混入は grep で無い事を確かめた。HANDOFF・PR・他のレビューの所見は渡していない。
- 確かめた事（担当の記録）: 限定 run の 3 file は exit 0・failed 0、名指しの 23 件が `PASS`。patch P1〜P18 は凍結した言明どおりの 1 つの誤りで test を変えておらず、head `601ad93c` に当たり、名指しの test が `FAIL`、当てた後は clean。R1・R1b・R3・R4 で import worker を除く batch の Unity の同時の標本 0、後の側の `launchPermittedAt` が先の Unity の最後の標本の後。R2 は自分の runner を kill した X の取り残しの Unity を Y が lock を持たない相手として待ち、重なりなし。R3 は base の runner の Unity を待った。checkout の head と clean、R の前後の Unity 0・slot の空き・札 0。
- 後続の入力: Codex の host からの R4 の回は未実施（凍結条件で任意）。軽微: R2 の kill した X には最後の `step.json` が無い（kill の経路の自然な途中終了で、回収と待ちの成立を妨げない）。
- 見られなかった範囲: 全回帰ゲート、同じ test の再実行（対象外）。

### 判定 C と証拠の監査の所見の突き合わせ（進行役、2026-12-20）

- 両方とも阻害なし。食い違いなし。判定 C の「記録のみ」（R1 の 25 ms の間で起動の順と札の順が入れ替わった。E1 は札の順で定める）に対し、証拠の監査は R1・R1b とも期待を満たすと読み、指摘していない。判定 C の P15・P16・P18 の集計の行の欠落は、証拠の監査が名指しの test の `FAIL` で読み、指摘していない。証拠の監査の軽微（R2 の X の `step.json` の欠落）は判定 C も kill の経路として記録している。
- 独立性: 独立レビュー・証拠の監査は別系列（OpenAI）。発見 C・判定 C・B は Anthropic の同じモデルの別 session（共通の盲点がありうる）。

## 9. Phase D

- 担当: 進行役（owner が任せた範囲、§0）。2026-12-20。
- マージの条件: 判定 C の GO（§7）、証拠の監査の PASS（§8）、全回帰ゲートの通過（§7、`d48663a8` で流した。製品と runner は implementation head `601ad93c` と同じ）、未解決の阻害の指摘なし（発見 C・独立レビュー・外部実装レビューの指摘は §7・§8 で解消か決定記録で閉じた）、を満たす。PR の状態ブロックと本文の要約は、マージの直前に最終の head と突き合わせる。
- 全回帰ゲートの後の差分: `git diff --name-only d48663a8 <マージする head>` は本書と `tools/Harness/README.md` だけ（どちらも文書で全 EditMode の実行の入力に届かない。`flow.md` の「通過の後に head が変わった時」）。流し直さない。
- 保存・引渡しの確認（受け手の別 session、進行役の session の fetch）: 判定 C の evidence bundle は `fetch` が `status=passed`、`INDEX.sha256.txt` の 227 件が全部一致。全回帰ゲートの証拠は `fetch` が `status=passed`、取得案内の 12 file が在り、`step.json`（`status=passed`・`exitCode=0`・filter 空）、`results.xml`（total 4509・failed 0・root `Passed`）、`watch-summary.json`（`stopConfirmed`・`runnerExitedAfterStop` が真）を読めた。C' の blind bundle は証拠の監査の packet を作る時に進行役が `fetch` し、285 件が全部一致した（§8）。3 つとも `locality: local`（昇格は不要。読み手は同じ PC）。未保存の採用証拠なし。
- Evidence の日次清掃 job: 非仮想化の pwsh で `evidence schedule status` が `status=passed`。
- harvest: `tools/Harness/README.md` の順番待ちの節の「保証の範囲」に、判定 C と全回帰ゲートの実機の観測（同時の標本 0、取り残しと古い runner の Unity を待つ、終了 stall での `xml-grace` の返却）と、札の順と起動の順の入れ替わり（判定 C の記録のみ）を足した。仕組み・上限・known limits（時計の戻りで FIFO が崩れる事を含む）・後続の問い（§2）は Phase B の README に既に在る。本書はマージの前に削除する。
- task の `end`: owner の指示の UTC が要るので進行役は行わない。PR にコマンドを書く。
