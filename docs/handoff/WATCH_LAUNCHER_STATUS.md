# 見張りが runner の終了を確かめて伝えるまで（#340）

## 0. メタデータ

- type: `slice`
- status: B 修正完了（revision 1）
- branch: `claude/watch-launcher-status`（PR base は `develop`）
- implementation base commit: 5249e79ec44a696f792715bf833c4345dd6f2bb2
- implementation head commit: 888dabed82fff76ec4cf41546dc1b6ac710a7f62
- A3 凍結記録: 2026-12-25、owner の各計画の Phase A・B 実施指示により revision 1（計画 ab7f2028fd3ee2b21ec020f8f1c0ae260e3953f6）を凍結。§5 の限定経路・対象集合を含む。 §5 の全回帰の代替検査を含む。
- risk: `high`。別 process の読み書き、起動済みの runner を待つ責任、各 run の証拠に使う終了判定に触れる。
- owner: root
- created: 2026-12-25
- expires: 2027-02-28 またはこのスライスの Phase D
- harvest to: `tools/Harness/README.md`「Unity の run を見張る」。経緯と検証の要約は PR に残す。
- Phase A snapshot の取得案内・状態: A3 担当から B・C・C' へ。凍結 commit と原本を保持、Storage 未保存・引渡し未完了。
- Phase B result snapshot の取得案内・状態: B から進行役へ原本を引き継ぐ。C・C' への取得案内は進行役が担当。Storage 未保存・引渡し未完了。
- evidence bundle の取得案内・状態: 旧 head の原記録はローカル担当が保持（PR #351 の記録）。正式保存・引渡しは未完了。修正後の取得範囲は §7 を参照。
- C' blind bundle の取得案内・状態: 旧 head の監査記録は §8 を参照。修正後の入力は進行役から所見を含めずに渡す。正式保存・引渡しは未完了。
- Workflow の開始は store-not-migrated。環境復旧後に同一 task の開始と証拠保存・引渡しを確認する。
- 引継ぎ票: 外部実装レビューは修正後の実装を確認済み（§7）。今回の commit は HANDOFF の記録更新。修正後の判定と証拠の保存・引渡しの状態は §7〜§9 を参照。

## 1. 目的と対象外

- 目的: Unity の run を見張る道具で、起動できた runner の終了を一時的なファイル競合で取りこぼさず、終了を確かめられない時はその事実と調べる手掛かりを残す。見張りの結果を頼りに、まだ動いているかもしれない run を完了扱いせずに済むようにする。
- 利用者: Windows でこの見張りを通してテストを実行し、結果を読む開発者、エージェント、CI。

### 1.1 A0 の入力

[Issue #340](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/issues/340) は Offline checks 737 回中 6 回、同じ自然終了テストで `launcher running/1/` になったと報告している。CI の例外は残っていない。6 回とも同じ原因だったとは断定できない。

- 現況は `tools/Harness/watch-unity-run.ps1` の 79–84、121–160、176–177、218–223、233–263 行で確認した。launcher は runner を起動し、`launcher.json` を `running` から `exited` へ更新する。見張りは PID を固定するまで繰り返し読み、launcher 終了後に再び読む。最後の保存が例外で中断しても、古い `running` と読める `step.json` の組が見張りの完了として通る。最初の保存の失敗は起動の失敗と同じ catch に入り、runner が生きたまま launcher が 90 で終わり得る。
- 先行調査では計測を足したコピーで 480 回中 1 回、初回の読みの間に `exited` の Move が `0x80070005` で失敗した。先行調査時点の `b5633d9a` から今回の base まで `tools/Harness/` に差分はない。
- 今回の追試は Windows 10.0.26300、pwsh 7.7.1、.NET 11.0.1。保存先を本体と同じ `FileShare.ReadWrite | FileShare.Delete` で開いたまま上書き Move すると `UnauthorizedAccessException`（`0x80070005`）、移動元を Delete 共有なしで開くと `IOException`（`0x80070020`）。どちらも旧内容と tmp が残り、閉じて同じ tmp で再試行すると成功した。
- さらに未変更の見張りで、偽 runner の終了をイベントで保留し、親テストが `running` を開いたまま終了を許した。runner は失敗の step を残し 7 で終了。tmp は `exited`・7、公開先は `running`、要約は `launcherExitCode=1`、`runnerExitCode=null`、`watchExit=0`、`watchReason=runner-exited`。Unity の起動は 0 回。初回の保存先は通常まだ無く、最初の保存の失敗までこの競合で説明はできない。
- 問いは、保存と読みが重なっても、見張りの結果から runner の終了を信頼して判断できるか。最低限、短い競合の後に終了を記録でき、保存失敗で起動済みの runner を放置せず、終了の裏付けが無い場合を見分けられ、失敗の段階と原因を調べられること。
- 制約は、見張りの完了と test の合否を分け、確認できない process を止めず、既存の停止手順、runner 引数、呼び手の pipe の EOF を保つこと。対象外は Unity 本体、runner・slot の変更、native stall の調査、監視間隔の短縮。短縮は [#349](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/349) の K5 が持つ。slot 記録の競合は後続候補「Harness の slot 記録の公開」へ送る。人間に返す未決事項はなし。

### 1.2 UC ごとの入力

| 操作 | 利用者が実行時に決めるものと理由 | 機械が決めるもの |
|---|---|---|
| 見張りを起動する | 今回の結果を区別する空の `-OutputRoot`。対象を絞る場合だけ既存の filter、環境や時間の指定 | 既定の checkout、runner、監視間隔を使用。保存と再試行は自動 |
| 終了後、または呼び手が先に戻った時に状況を確かめる | 対象 run の出力先を選ぶ。結果の取り違えを防ぐため | 状態と診断の場所、判定と理由は同じ出力先から決める。新しい引数や手動の再保存は不要 |

## 2. 意思決定と受け入れ境界

### 進める最低条件

| 不変条件 | 主張を崩し得る経路と調べた範囲 |
|---|---|
| I1 起動済み runner を保存失敗で起動失敗にせず、launcher が先に待つ責任を捨てない | 起動直後の保存、終了の保存、失敗を記録する処理自体の例外。現行の起動から `WaitForExit`、exit までを確認 |
| I2 終了未確認を見張りの完了にせず、launcher や step の値から runner の終了コードを補わない | 通常の集計と強制停止後の集計の両方。後者は launcher の待ちの成否だけで `runnerExitedAfterStop` を書いている。README の証拠規則と照合した |
| I3 途中の JSON を公開せず、保存の無限再試行や診断による結果の上書きをしない | `Save-Status` の 3 呼び出し、`Read-Shared` と PID 固定前の競合、隠し窓の例外、launcher の redirect による pipe の継承を確認 |
| I4 保存失敗を理由に停止対象を広げず、以前の異常を隠さない | `Resolve-Runner`、親と作成時刻の照合、停止 module、期限、停止後の待ち、既存 offline test を確認。PID が取れない間は停止手順に入れない |

未確認は CI で実際に開いていた process、第三者によるファイル改変、ストレージ自体が応答しない時間。任意の権限障害からの回復や外部から強制終了された launcher の復旧は保証しない。

- 成立条件 S1。短い競合が解ければ、同じ書き込みが完了し、最終状態と実際の終了コードを読める。
- 成立条件 S2。回復しない保存失敗には名前のある結果と、診断先が使える限り失敗した状態・例外の記録が残る。
- 成立条件 S3。通常の完了、実際の起動失敗、停止、step の異常は引き続き区別できる。

### 受け入れ条件

| ID | 条件 | 観測する結果 |
|---|---|---|
| AC1 | I3・S1 | 読み手が初回 Move を妨げ、最初の待ちで閉じれば 2 回目で成功。待ちの時点では旧 JSON と完成した tmp、成功後は新 JSON のみ。競合なしなら Move 1 回、待ち 0 回 |
| AC2 | I3・S2 | §4 の 3 コードの持続時は最大 20 試行・19 待ち。その他の Move 失敗、tmp 書き込み失敗は追加試行なし。元の原因が分かる |
| AC3 | I1・I4・S1・S2 | `running` 保存を失敗させても合図待ちの runner と launcher はともに生存し、`launch-failed` を出さない。競合解消後に runner が 7 で終われば `exited`・7 と launcher の 7 が残る。両保存や診断まで失敗しても runner を待って 7 を返す |
| AC4 | I1・I2・I3・S2 | §1.1 の競合を最後まで維持。launcher は 7、状態は `running`、runner のコードは null、step は failed・7 のまま。見張りは 2・`launcher-exit-unrecorded`。診断 1 件が `exited` の Move と `0x80070005` を示す。step が passed でも同じ判定 |
| AC5 | I2・I4・S3 | §4 の優先順を満たす。実際の起動失敗は launcher 90、runner 未起動。停止後に終了未確認なら note と要約のどちらにも runner 終了確認の真を残さない |
| AC6 | I3・I4・S3 | 正常な記録と読める step が揃えば、runner 1・step failed でも見張りは 0。launcher の診断は空配列。単一の標準出力行とファイルの結果が一致し、停止拒否で子が生きていても pipe が閉じる。実 runner の通常成功も §5 で確認 |

- 判定 C は AC1〜AC6 の成立を §5 の証拠で確認して GO。違反は NO-GO、証拠不足は未了。最低条件を満たし反証がなければ調査を終える。全回帰ゲートはマージの条件として別に扱う。
- 分割判断。保存、待機、集計は同じ終了を証明するため一つに保つ。待機時間短縮の K5 は別の問い。`UnityRunSlot.psm1` 216–234 行の `run-slot.json` も Move と読みが重なり得るが、例外は既に閉じ込めている。記録が古くなるかは後続候補「Harness の slot 記録の公開」が所有し、ここで runner を変更しない。
- A3 後の例外承認・決定記録・人間に返す未決事項はなし。終了未確認時の 2 は「runner が終わったこと」が 0 の前提という既存契約から決めた。従来 0 だった該当 run は成功証拠に使えなくなる。

## 3. 責務マップ

すべて `tools/Harness/` 内。規模は base の行数と見込み増減。Unity の namespace・asmdef・依存は変えない。

| file | 行数 | 責務と配置、所有者・寿命、入出力、検証境界 |
|---|---:|---|
| `WatchLauncher.psm1` | 0 → 約 110 | 見張りと launcher の間の状態の受け渡しを一か所に置く。内部の保存関数、launcher 本文の組み立て、最終記録を読む判定。状態を module に持たず、引数とファイル・process の観測値だけを使う。保存と判定は単体、生成本文は別 pwsh で検証 |
| `watch-unity-run.ps1` | 294、約 +15 | 見張りが 1 run の launcher の handle と読んだ結果を所有する。既存の起動・監視・要約の接続だけを変える。CLI 引数は不変。公開出力は §4、全体を偽 runner で検証 |
| `tests/WatchUnityRun.Tests.ps1` | 316、約 +15 | 既存の実行入口、fake と一時領域を共有。合図待ちの mode と下のケースの読み込みを足す。既存 15 件を維持 |
| `tests/WatchLauncher.Cases.ps1` | 0 → 約 200 | 上の test の try 内で dot source し、同じ Run・Assert、filter、集計と後始末を使う。競合を作るイベントと読み手を各ケースが所有して解放。独立した CI 入口は作らない |
| `README.md` | 299、約 +5 | 見張りの節で待ち方、診断、終了コード、offline test の記述を実装と照合する |

既存の `WatchUnityRun.psm1` は `UnityRunSlotPolicy.psm1` 9 行から `run-tests.ps1` 44 行にも届く。見張りだけが使う新 module に分ける。書き手と読み手は同じ状態形式で変わり、停止判断は含まない。テストを一つの file に足すと 500 行・50% 増を超えるため、競合用のケース群を分けた。

## 4. 実装計画

1. §5 の W4 を最初に作り、変更前に §1.1 と同じ理由で失敗することを残す。未作成の module の import 失敗は再現に数えない。
2. `Save-WatchStatusFile` は 1 状態につき JSON を UTF-8 BOM なしで同じ directory の `launcher.json.tmp` へ一度だけ書き、`File.Move(tmp, path, true)` で公開する。Move の例外を内側までたどり、HRESULT が `0x80070005`、`0x80070020`、`0x80070021` の時だけ同じ tmp で再試行する。初回込み 20 回、試行間だけ 50 ms、待ち合計の設定値は最大 950 ms。I/O の実時間上限は保証しない。末尾の 21 は lock 違反の想定で実測は前二つ。先行調査の初回読み最長 83 ms、連続読取り下の試作の最大 7 待ちに余裕を取った。Move と待ちを scriptblock で差し替え可能にする。旧ファイルの先行削除や直接上書きは行わない。tmp が残っても見張りは採用しない。
3. `New-WatchLauncherCommand` は現行の起動本文に保存関数の同じ定義を埋め込む。引数は `Join-WindowsArguments`、埋め込む値は単一引用符の二重化、既存の `-EncodedCommand` を維持。launcher は隠し窓・redirect なし、runner の stdout と stderr だけを従来の file へ向ける。launcher の標準エラーを redirect した先行試作では pipe の EOF が来なかった。
4. runner の `Start-Process` 自体の失敗だけが `launch-failed` と 90 を返す。起動後は handle を保持し、`running` と PID の保存を試み、実 process の `WaitForExit()` 後に `exited` と PID、実終了コードを保存し、同じコードで終わる。各保存は独立した catch で守る。待機そのものの失敗時には終了記録を作らない。PID が読めなければ推定して止めず、通常の期限を守る。呼び手の取消後は CIM で当該 run の生存を確認し、分からなければ重複起動しない。
5. 保存を断念した時だけ、launcher が `<OutputRoot>/launcher-error.jsonl` に 1 状態 1 行を追記する。UTC 時刻、state、段階（書込または Move）、例外の型、16 進 HRESULT、message を残す。診断の整形と書き込み全体の失敗を閉じ込める。要約の `launcherErrors` は読めた完全な行の配列、未生成・読めない時は空配列。欠損・壊れた行・途中の行で集計を止めず、空だけで成功と判断しない。
6. 状態と診断のテキスト・待機結果・既存の異常・step の有無と読取結果から、終了判定と出力値を決める純粋な関数を `WatchLauncher.psm1` に置く。下表の順で集計する。欠けた property は StrictMode でも例外にせず、`launcherState` と `launcherExitCode` は読めた事実を保つ。終了の裏付けは launcher 終了後に読めた `state=exited`、正の整数 PID（固定済みなら一致）、整数の `runnerExitCode`。終了コード 0 も有効。PID と終了コードは Int32 の範囲の整数であることを変換前に確かめる。文字列、真偽値、小数、配列を暗黙変換で通さない。裏付けがなければ runner のコードは null。起動時の保存に失敗しても終了の裏付けが揃えば通常の判定に戻れる。

| 優先順 | 見張りの結果 |
|---|---|
| 既に異常がある | 3・4・5・6、監視中の例外の 2 とその理由を保持。記録失敗を理由に追加で止めない |
| 明示の `launch-failed` | 2・`launcher-failed` |
| 終了の裏付けなし | 2・`launcher-exit-unrecorded`。古い running、未生成、破損、未知の状態、終了コード欠落を含む。未生成・読取不能も起動失敗とは決めつけない |
| 終了確認後に step が無い／読めない | 2・`runner-exited-without-step`／`step-unreadable` |
| 終了確認済みで step が読める | 0・`runner-exited`、停止確認後なら `runner-exited-after-forced-stop`。test 合否は別に step と原証拠で読む |

停止後は `PostStopSeconds` 内に launcher が終了した時だけ同じ最終記録を一度読み、note と summary に共用する。`runnerExitedAfterStop` は裏付けありで true、待ち時間切れは従来通り false・6、launcher 終了だけで裏付けなしは null・2。`stopConfirmed` は要約にある Unity の停止確認のまま保つ。note は従来の `state=stopped` を保つ。停止後の待ちの結果を先に確定してから、最終の note 追記だけを局所的に例外処理する。書込失敗は要約の `postStopNoteError` に理由を残す（通常 null）。待ち切れの 6 と既存の異常理由を維持し、終了記録と step の判定を終えて他に異常がない場合だけ 2・`post-stop-note-failed` とする。停止要求前の記録や停止そのものは従来通り。通常の poll、停止対象の本人確認、Terminate、停止確認、期限、slot は変更しない。

**差し戻し境界。** 新しい引数、runner の変更、別の停止権限・所有者、再試行や証拠の合否の変更が必要なら A へ戻す。path は `tools/path-budget.json` に従う。#349 の K5（実装候補 `338d2b06`）は待ち 3 行と `launcher-exit-wakes-watcher` 1 件を別に扱う。B 前に head と重複を再確認し、競合時は保留する。取り込み時は双方の変更を保ち、同じ test 入口の全件を再確認する。検証後の取り直しは `flow.md` に従う。別スライスへの免除は設けない。

## 5. テストとレビュー計画

### Windows・pwsh での offline 検証

既存 CI と同じ `pwsh -NoProfile -File tools/Harness/tests/WatchUnityRun.Tests.ps1` を使う。下表中央は追加する Run の完全名。差し戻し中の起点は同コマンドに `-Filter 'watch-status-'` を付けた 6 件。変更前の W4 は `-Filter 'watch-status-held-exit'`。0 件、起動失敗、待機期限切れによる赤は採用しない。

| 略号・AC | test 名 | 合否を決める観測 |
|---|---|---|
| W1・1 | `watch-status-reader-release` | 競合なしと、実際に保存先を §1.1 の共有モードで開き初回の待ちで閉じる場合。Move 回数、待ち引数、同じ tmp と前後の bytes を確認 |
| W2・2 | `watch-status-retry-limit` | 3 コードの例外を個別注入し 20 回・19 待ちを確認。directory 不在と容量不足は 1 回・待ち 0。tmp に書けなければ Move は 0。例外の内側まで照合 |
| W3・3 | `watch-status-live-runner` | launcher 本文を一時領域で直接起動。事前に保存先を開き、偽 runner の起動通知後、running の診断または launcher の早期終了の合図を待ち（P3 の早期終了 90 を期限切れにしない）、runner と launcher の生存を確認。開放してから終了を許す場合と、最後まで開く場合を検証。後者の診断は running、exited の順。さらに診断先も書けない場合に launcher が 7 を返すことを確認 |
| W4・4・5 | `watch-status-held-exit` | §1.1 の偽 runner を実際の見張りから起動。テスト親が running を開き、終了を許し、要約が出るまで保持。AC4 の全値と診断ファイル、stdout 1 行と保存した要約との一致を確認。変更前は 0・running・1・null の誤完了で赤。別組では同じロック下で既存の偽の子だけを停止させ、runner に step を残して終了させる。launcher の終了まで保持し、watchExit 2、note.state が stopped、summary.stopConfirmed が true、双方の runnerExitedAfterStop が null と確認する。別組では既存の linger と同じ偽 runner を保留。親が停止確認済みの note を変更通知と再読で確認し、FileShare.Read の handle を開いたままにする。確認まで runner の終了を合図で止め、待ち切れの組も PostStopSeconds 内の取得を必須にする。最終 note 保存だけを書込不可とし、待ち切れの 6 と理由、postStopNoteError、追加停止なしを確認。停止後に handle を保持したまま runner が step を保存して終了する組では 2・post-stop-note-failed を確認する |
| W5・5 | `watch-status-start-failure` | 生成本文に同じ stdout・stderr パスを渡し runner 起動を拒否させる。runner の起動印なし、launch-failed と 90。状態保存も失敗させた時は 90 とその診断が残る |
| W6・3〜6 | `watch-status-completion` | §4 の優先順を表で検証。0・1・7、PID と終了コードの各々で数値文字列・真偽値・小数・配列・範囲外の拒否、PID 不一致、空・破損・running・未知・コードなし、passed step との組、既存 2〜6、停止後の true／false／null、診断の空・壊れた行、最終 note の失敗と既存異常の優先順を含める |

W3・W4 は一意な名前付きイベントで runner の終了を制御し、ファイル生成は監視を登録してから存在も再確認する。時刻で競合を推定しない。待機には失敗検出用の上限を置き、finally で合図・handle 解放・当該 fixture の回収を行う。`Task.Delay`、`Thread.Sleep`、固定時間の sleep をテストに入れない。

B は上記の赤と修正後の全件を記録し、Unity は起動しない。判定 C はレビュー後の固定 head で filter なしの全件を実行し、追加 6 件と既存 15 件が全て PASS、失敗 0、exit 0 を確認する。K5 取り込み済みならその 1 件も含む。AC5・6 は既存の自然終了、引数、所有と停止・拒否、終了未確認、pipe EOF、XML・step 欠落と破損、期限・slot、空でない出力先も照合する。機械検査は `git diff --check`、`pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。

**誤った実装の patch。** 判定 C が製品側に 1 件ずつ当てる。各行の test 名をそのまま `-Filter` に指定し、指定の理由で赤になることを確かめる。

| patch | 破る条件、名指しの test、予想する失敗 |
|---|---|
| P1 Move を 1 回で打ち切る | AC1・W1、読者解放後の成功に届かない |
| P2 `0x80070005` を対象から外す | AC2・W2、アクセス拒否が 1 回で終わる |
| P3 running 保存失敗を起動失敗として 90 で返す | AC3・W3、待機または 7 の伝達が失われる |
| P4 running と読める step を完了扱いする | AC4・W4、2 が 0 になる |
| P5 exited の保存例外を捕捉しない | AC4・W4、launcher が 7 を返さない |
| P6 全ての Move 例外を再試行する | AC2・W2、容量不足にも待ちが入る |

### 実 runner との接続と証拠

AC6 の既存経路。判定 C の実行担当が Windows・CIM・Unity 6000.6.9f1 の固定 head で Editor を閉じた状態と project を確認し、新しい空の出力先で限定 run を 1 本行う。

```powershell
pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -Filter 'OneStarMaker\.Tests\.Editor\.TestObservation\.ObservationAtomicWriteTests\.NewPathMovesOnceAndExistingPathReplacesCompleteBytes' -OutputRoot <空の新規ディレクトリ>
```

見張り・launcher・runner の終了コード 0、`launcherState=exited`、診断空、強制停止なし、当該 invocation の step が passed・exitCode 0、Unity の保持 handle が signal・実終了 0、XML の指定 leaf と root が Passed・failed 0、compile error なしを照合する。この run は通常の接続を確かめる。競合は W1〜W4 で直接作る。未終了や強制停止を成功にしない。既知の終了 stall は Harness README の停止規則に従い、他者の process は止めず、追加の原因調査を始めない。

- **全回帰ゲートはこの差分に限り適用除外を提案する。** 保存の再試行は launcher の生存時間に影響し得るが、Unity 起動引数、runner とその import、XML 完成・期限の計算、停止対象・手順を変えない。全 EditMode で競合や保存の失敗順は制御できない。代替は上の変更前の赤、全 offline、6 patch、停止系の既存検証と実 runner の限定 run。A3 でこの範囲を確定する。
- 未知の実操作経路なし。W4 の疎通は §1.1 で確認済み。B 後の動作確認は対象なし（offline suite と Unity バッチのみ）。人間の観察、高コスト証拠、別途の判定 C の照合 script はなし。
- head、コマンド・終了値、変更前後と patch の出力、patch 本体、実 run の stdout・stderr、launcher 記録、要約、step、XML、log、該当する診断・停止記録を固定する。C・C' 用に同じ base／head の完全差分と必要な非秘密の原記録をローカル stage し、別 session の fetch・閲覧で引き継ぐ。C' 用は所見と分離する。
- A0・A1 は Codex（OpenAI GPT-6）。実装と判定を別 session にし、独立レビュー・証拠の監査は設計・実装・判定に未関与の担当を確保する。同系列の場合は共通の盲点があり得るため、実際の担当と入力分離を記録する。

### 5.1 A2 の独立レビューと A3 の採否

- A3 統合担当は OpenAI GPT-6（Codex）。A2 は観点ごとに別の新規セッションで実施。互いの所見は回答の記録まで隔離した。同系列のため共通の見落としはあり得る。
- 目的レビュー（OpenAI GPT-6）は目的と利用者の原文のみ。SHA-256 `17C7A4ED496048EA0DD04903A97C690FA0D72C45F7FC3397FD07103E0D26071F`。
- 構造・責務・寿命・検証経路（OpenAI GPT-6）と別担当の契約・検査レビュー（OpenAI GPT-6）は §0 の固定 base の clean detached checkout と A1 全文の固定 copy。SHA-256 `64A4ACC25F8F079CAC43463A8185962B8F4D42EEFA610BC91289FAF119766CA2`。
- 代替構成（OpenAI GPT-6）は同じ固定 base と A0 限定の原文。限定 copy の SHA-256 `9230FCC265AE8395427CEBED09EB3977FA262D1ED68D96518E1E397DD0F3B9EA`。A1 を渡していない。
- 目的レビューの、失敗コードを含む終了確認と未確認の区別、有限回の回復、再起動・追加入力なしを採用。
- 代替案の起動と保存の責任分離、同じ tmp の再試行、PID・終了コードの厳密な検査を採用。既存の pipe EOF も検査する。
- 構造・契約の両レビューで、停止後に note だけが旧判定を使う反例を採用。実経路を通す W4 に停止後の保存失敗を加える。W6 は値の型まで検査する。
- 目的と利用者の変更なし。外部計画レビューは下記。凍結は §0 に記録した。

- Draft PR #351 外部計画レビュー1巡目（OpenAI GPT-6、起草・A2 と別の新規セッション）。同系列のため共通の見落としは残る。固定 head `08dc61f1711268b8674d166692cce0ba1ce366e3` と base の実装を静的に照合。停止後の最終 note 保存が失敗すると待ち切れ 6 が失われる反例を採用。要約と note の既存欄を区別し、W3 の早期終了も観測する。停止の対象・手順は維持する。目的・利用者は不変。
- A2 検証担当（OpenAI GPT-6）が修正差分を再確認し、停止後の集計と検査に阻害なし。対象を確認して止める責務は従来のままで構造の再審査は不要。

## 6. Phase B 実装結果

- Codex（OpenAI GPT-6、実装専用 session）。凍結 commit `17b37ab9` と PR #351 の票を照合。#349 の待ち 3 行・追加 1 件と重複なし。凍結 base のまま進め、統合時には両方のテストを実行する。
- `WatchLauncher.psm1` に状態の保存・launcher 生成と終了判定を置いた。起動後は保存と診断が失敗しても runner を待つ。終了記録の PID とコードを整数として確認し、停止後は同じ読み取り結果を note と要約に使う。runner、監視間隔、停止の対象と手順は不変。
- B 適応。W4 で非表示の pwsh の標準出力が CP932 となり、CIM の他 process の日本語の引数が UTF-8 の要約と一致しない例を確認。AC6 の一致を保つため、標準出力 1 行の非 ASCII 文字を JSON でエスケープした。
- 修正前の §5 W4 は 1 件実行・失敗 1、exit 1。step が failed・7、launcher が running・1、runner のコードが null のまま見張りが 0・`runner-exited` を返した。修正後の `pwsh -NoProfile -File tools/Harness/tests/WatchUnityRun.Tests.ps1` は既存 15 件と追加 6 件が全て PASS、失敗 0、exit 0。
- `git diff --check`、`pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1` は通過。文書監査に既存の別文書の警告 6 件。Unity は起動せず、Editor コンパイルは未確認。§5 の誤実装 6 件と実 runner の限定 run は判定 C で行う。
- 初回レビュー後の B 適応（同じ担当）。`c1532d00` で W6 に不正な状態名を追加すると、NUL を挟んだ `exited` と `launch-failed` が誤って一致し、単独の上位サロゲートは文字列取得で例外になった（各 1 件失敗）。状態名を Ordinal で比較し、JSON 要素の読み出しで失敗しても終了未確認として扱う。
- W2 は容量不足をディレクトリ不在より先に検査し、P6 の最初の失敗理由を §5 と揃えた。W4 は note を開いた直後の UTC と `confirmedAt` の差が 0 以上かつ `PostStopSeconds` 未満であることも検査する。修正後に上記コマンドで W6、`-Filter 'watch-status-'` の 6 件、全 21 件を再実行し、全て PASS、exit 0。
- PR #351 の外部実装レビューを受けた B 適応（Codex、OpenAI GPT-6）。停止後の待機が期限切れでも、`launcher.json` から読めた状態を要約に残す。W4 は期限切れ時に `launcherState=running` と `runnerExitCode=null` を照合する。note の書き込みとロック取得が重なって共有違反になった場合は、通知の前後どちらでも期限内に読み直す。
- §4 の「期限内に launcher が終了した時だけ」は最終記録を終了の裏付けに使う条件。期限切れでも `launcherState` は読めた事実を表示し、`watchExit=6`、`runnerExitedAfterStop=false`、`runnerExitCode=null` を保つ。
- Linux では変更した PowerShell ファイルの構文検査と W6（終了判定、CIM を呼ぶ後始末を空にした限定実行）が通過。Windows での検査結果は §7 を参照。Unity の起動と Editor コンパイルは未実施。
- 差分の空白検査、`contract-audit`（§0 の実装基点を指定）、`docs-audit` が通過。文書監査は別文書の既存警告 6 件。

### 動作確認

対象なし（§5 の offline 検査と Unity バッチのみ）。

## 7. Phase C

- 旧 head `dec5453ec07eba84e3c8924ba19532cfea569bb8` は、2026-12-25 04:09 UTC 版の PR #351 本文で判定 C 完了と報告された。判定票の合否と原記録は Cloud から照合できていない。原記録はローカル担当が保持し、正式保存・引渡しは未完了。[旧 head の Offline checks は成功](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/51716306830)。
- 修正後の実装 head `888dabed82fff76ec4cf41546dc1b6ac710a7f62` は [Windows Offline checks が成功](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/actions/runs/52028489380)。[2026-12-27 の外部実装レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/351#pullrequestreview-6518155830) でも、W4 は Windows で 3 回 PASS、追加 6 件は PASS、W4 の旧実装への差し戻しは期待どおり FAIL だった。コードの阻害指摘は残っていない。§5 の実 runner の限定 run と誤実装 patch 一式を含む判定 C の取り直しは未完了。
- 全回帰ゲート: 適用除外（§5）。

## 8. Phase C'

- 旧 head `dec5453ec07eba84e3c8924ba19532cfea569bb8` は、2026-12-25 04:09 UTC 版の PR #351 本文で独立レビューと証拠の監査がともに完了と報告された。監査票の合否と原記録は Cloud から照合できていない。
- 修正後の実装 head `888dabed82fff76ec4cf41546dc1b6ac710a7f62` の正規の独立レビューと証拠の監査は未実施。外部実装レビューの結果は §7 を参照。

## 9. Phase D

保存・取得・引渡しの確認、突合、マージ判断、harvest、削除、task 終了と後始末は未実施。
