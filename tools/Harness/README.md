# Local Harness H1 / H2c

## 実行するprocessの条件

`pwsh tools/harness.ps1` は Harness の store module を import する前に store root（UserProfile Known Folder 直下の `OneStarMaker`）を解決する。移行済みの印が無ければ `{"status":"failed","reasonCode":"store-not-migrated"}`、旧 root（LocalApplicationData の `OneStarMaker`）に所有 role が残っていれば `legacy-store-present`、root を安全に決められなければ `store-root-unavailable` を標準出力に返して exit 1 とし、CURRENT・run・task directory を作らない。判定方法と運用は [Artifacts README](../Artifacts/README.md#実行するprocessの条件store-rootと移行済みの印) を正とする。依存は Workflow の OS 基盤層にある resolver だけで、Workflow の domain は読まない。`-StoreRoot` は tests 専用の明示 root で、印・残存の判定を行わない代わりに、綴りでも実体 path（junction 経由を含む）でも旧 root 配下・store root 配下・repo 配下を指す値を `store-root-unavailable` で拒否する。仮想化された process が書いた Harness task directory の合流は同READMEの store plan / consolidate を使い、CURRENT が実ストアと違えば勝者を選ばず保留する。

## Offline checks の Harness 入力

`offline-test-scope` は毎回、HEAD の tracked 入力を `tools/offline-test-matrix.json` の `harness.inputs` で選び、宣言・パス・Git のモード・オブジェクト ID を `reviewedDigest` と照合する。比較値が一致し、差分も入力に当たらない場合に Harness を省略する。不一致・未登録・算出不能が続く間は、後続の文書変更でも Harness を実行する。

`harness.inputs` は Offline checks の Harness suite が使う実装・テスト、共有 runner と scenario driver、その先のスクリプト・設定・データ、checkout と選択判定の入力を宣言する。Harness と Workflow の専用ディレクトリは再帰指定（`/**/*`）で、新しいファイルも監視する。`tools/` 直下は依存するスクリプトを明示する。fixture が作るデータや実機だけで使う製品コードは、offline suite で実際に読むものかを確認して宣言を決める。

入力を変えた PR の担当者は scope summary の比較状態を確認する。不一致なら承認値と計算値が表示される。値だけから変更パスは分からないので、manifest の Git 履歴から前回承認した commit を調べ、その checkout で計算値が承認値と一致することを確かめる。比較する両方の clean checkout で次の読み取り専用の表示を取得する。古い checkout に表示オプションが無い場合は、新しい selector の `-RepoRoot` にその checkout を指定し、承認値を同じ計算で再現できることを確認する。

```powershell
pwsh -NoProfile -File tools/offline-test-scope.ps1 -PrintHarnessDigest
pwsh -NoProfile -File tools/offline-test-scope.ps1 -PrintHarnessInputs
```

`-PrintHarnessInputs` の JSON を比較すると、規則と、パスごとの mode・object ID の追加・変更・削除が分かる。比較用の一覧は Git tree から生成する。算出不能なら scope summary の理由を調査する。

変更を workflow から module の import・dot-source、子プロセス、動的なファイル探索とテストの読取りまでたどる。追加の実入力は利用箇所と一緒に `harness.inputs` に反映する。依存範囲を確定できない場合は `reviewedDigest` を未登録（`null`）にして実行を続ける。対象入力をコミットした HEAD で `-PrintHarnessDigest` を実行し、依存の監査が済んだ場合だけ manifest の `reviewedDigest` を更新する。更新理由・追加された入力・計算値を同じ PR でレビューし、自動更新は行わない。

統合の進行役は `develop` push の scope summary で対象 SHA、比較状態、Harness の実行・省略を確認する。未復旧の場合は統合元 PR に該当 run、復旧担当、確認中の入力または算出不能の理由を記録する。担当が未定なら進行役が引き取り、監査後に比較値更新の PR を出す。更新の統合後、`develop` run で一致を確認して完了とする。

PR #369 の統合後14日間は、`develop` push の Offline checks を run ID ごとの最新 attempt で集計する。scope 成功かつ Harness の実行または意図した省略が確定した完了 run を分母にする。job が `skipped` で summary も省略を示す run を分子にし、期間、分子・分母と割合、判定不能数、安全側で毎回実行した件数、照合した run を PR #369 の Phase D の効果測定に記録する。



## Unity test runner の機械結果

`pwsh tools/run-tests.ps1` は Unity EditMode テストの標準入口。`-Filter` を省略すると全 EditMode、指定すると限定実行になる。既存の `-Platform`、`-UnityRoot`、`-UnityExe`、`-WithGraphics` も使える。外部保存先は `-OutputRoot '<path with spaces>'` で指定し、省略時はリポジトリ直下の `TestResults` を使う。

```powershell
pwsh tools/run-tests.ps1 -OutputRoot 'C:\Test Evidence\Unity'
```

各 invocation は保存先の新しい GUID 子ディレクトリを所有し、`results.xml`、`unity.log`、`step.json` を置く。従来の `TestResults` 直下の XML glob は使えない。

保存後の marker は固定 prefix `UNITY_TEST_RESULT`、ASCII 空白 1 個、行末までの `step.json` 絶対 path で構成する。path 自体にも空白があり得るため、空白で分割せず prefix と空白 1 個を除いた行末全体を取得先として使う。出力先確保や step 保存自体に失敗した場合は exit 1 で marker が出ない。途中終了で step がない run は未完了であり、XML だけでは採用しない。

成功判定は marker ではなく step の `status=passed` と `exitCode=0` を読む。runner の終了コードも同じ合否を返す。完成した Passed XML があっても、`unity.log` に `error CS\d+` が大小文字を問わず部分一致すれば failed にする。

step v1 は今回の条件、Unity 実行ファイルと要求版、process の終了、XML の leaf 件数と結果、compile error、ログの hash を保存する。`cases[].reason` は XML の `reason/message` だけを写し、一般の失敗本文を表す欄ではない。`failure/message` を含む詳しい失敗内容は同じ invocation の生 `results.xml` を参照する。

### 読み違えやすい結果

この節は観測した挙動の説明で、上の成功判定（step の `status=passed` と `exitCode=0`。`-ObserveUnity` の run は「Unity 内観測」の条件も）を変えない。XML の root result が `Passed` であることは test の集合についての観測で、runner の合格ではない。Inconclusive、Unity の終了コード 2、強制終了を含む run は、そのまま不成立として記録する。そうした run の XML を合否に使えるのは、そのスライスの凍結した条件が、限定した観測として明示して許している時だけで、既存の gate の代わりにはならない。

- **`-Filter` は正規表現の部分一致。** 値は Unity の `-testFilter` へそのまま渡り、test の完全名に部分一致する。名前が前方一致する別の test も同じ process で走り、`[Explicit]` の test も当たれば走った（2026-11-23、6000.6.9f1）。末尾に `$` を付けた形（`-Filter 'NS.Class.LaunchPlayable$'`）で `total` が 1 になることを確かめた。`.` は任意の 1 文字に当たるので、厳密に 1 件へ絞るなら完全名を正規表現として escape して `^…$` で囲む（`-Filter '^NS\.Class\.LaunchPlayable$'`。この形は実行で確かめていない）。どの形でも、XML の `total` で件数を確かめる。`-Filter` は文字列 1 つで、複数の名前を渡すと 1 本の正規表現になる。複数の case を 1 件ずつ走らせるなら、case ごとに別の process で `run-tests.ps1` を呼ぶ。
- **`-WithGraphics` なしの全 EditMode は、test が 1 件も失敗していなくても step が `failed` になる。** `-nographics` では描画を要する test（`SampleGame.Tests.Rendering.Vfx` の PlayTests）が Inconclusive になり、runner は Inconclusive が 1 件でもあれば step を `status=failed`、exit 1 にする（`failure` は `Inconclusive のテストがあります`。runner の code で確認）。このとき XML の root result は `Passed`、failed は 0 だった（2026-11-08 以降の全 EditMode の run、6000.6.0f1 と 6000.6.9f1）。全 EditMode を条件にする計画は、`-WithGraphics` で Inconclusive 0 を取るのか、XML の読みを限定した観測として許すのかを、凍結の前に決めて条件の文に書く。書いていない計画では、step の `failed` がそのまま不成立である。全回帰ゲートでの読みは [osm-workflow の全回帰ゲート](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート) にある。
- **`-WithGraphics` なしの全 EditMode で、終了コード 2 の行が付いた run と付かなかった run を観測した。分かれ目は Unity の終わり方だった。** Failed 0・Inconclusive 25 の全回帰ゲートの run 5 回（2026-12-10〜11、6000.6.9f1、test-framework 1.8.0。PR #257・#259・#260 の記録）のうち、Unity が自然終了した 3 回は 3 回とも終了コード 2 で、step の `failure` は `Inconclusive のテストがあります` と `Unity process が正常終了しませんでした: 2` の 2 行だった。XML の完成の後に既知の終了 stall で止めた 2 回は、`failure` が Inconclusive の 1 行だけだった（`Terminate` で止めた process の終了コードが 0 になる事は、下の「Unity終了時の既知native stallと調査の停止規則」に 2026-11-12 の観測がある）。test の結果が同じでも、`failure` の行は変わりうる。観測はこの 5 回だけで、自然終了なら必ず 2 になるとは確かめていない。合否は、実際の `failure` に在る行で読む。
  - 終了コード 2 の原因は確定していない。PR #259 の全回帰ゲートの実行担当は、`unity.log` に `Exiting with code 2 (Failed). One or more tests failed.` が出た事と、手元の package cache の test-framework の code の読み（suite でない test の Failed か Inconclusive が 1 件でも在ると、失敗ありの終了コード 2 を返す）を記録した。この読みは別の担当が確かめ直していない。
  - 2026-11-26 の別々の 5 回の run（Failed 0・Inconclusive あり、6000.6.9f1）では 0 が 2 回、2 が 3 回だった。5 回それぞれの終わり方（自然終了か、止めたか）の記録は repo に無いので、0 の 2 回が止めた run だったかは分からない。
  - `-WithGraphics` を付けた全 EditMode で Inconclusive が 0 になり、終了コードが 0 になるかは、今の test の集合（約 4,000 件）では確かめていない。
- **test の中で Player を build する run は、成功しても step が `failed` になる。** build の後に Project Auditor が assembly を compile し直して `error CS8773` を出し、runner がそれを compile error として拾う（[観測](../../docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)）。Player の成否は、XML、`unity.log` の `Build Finished, Result: Success.`、受領書で読む。`CS8773` が `Build Finished` より前に在る時や、他の compile error が混ざる時は、この読みに当たらない。
- **step が `failed` の理由は `step.json` の `failure` で読む。** 理由が Inconclusive なのか、process の終了なのか、compile error なのかは、終了コードからは分からない。理由が分かっても、不成立であることは変わらない。

### 起動前の path 予算検査

Windows の Unity 同梱 Mono は、260 文字以上の path を `File.OpenRead` などで開けない。runner は出力先を確保した後、Unity を起動する前に、[`tools/path-budget.json`](../path-budget.json) の予算で次を検査する。予算の数値と vendor の allowlist はこの file だけにあり、判定は [`PathBudget.psm1`](PathBudget.psm1) が持つ。contract-audit の検査 9 も同じ判定を使う。

- 予算の正本が存在し、形式が正しいこと（欠落・不正値・広すぎる allowlist は失敗）。
- checkout のルートの長さ（末尾の区切りを含む絶対 path）+ 予算の repo 相対の上限が 259 文字以内であること。置き場所は指定しない。
- git の tracked と、未追跡で ignore されていない file の repo 相対 path が上限以内であること（allowlist の中を除く）。
- Unity と pwsh が書く出力 path（`results.xml`、`unity.log`、`step.json`、順番待ちの記録 `run-slot.json` とその一時 file `run-slot.json.tmp`。`-ObserveUnity` では観測の各 file と、その `<path>.<32 桁>.tmp` の一時 file）が 259 文字以内であること。観測なしの run で最長になるのは `run-slot.json.tmp`。

違反があれば Unity を起動せず、`name=path-budget`、`kind=preflight`、`status=failed` の step に超過した path と長さを残して exit 1 にする。この step は通常の `unity-tests` の step ではないので、Harness は採用しない。path 予算は順番待ちより先に判定するので、違反した run は順番待ちに並ばない。

保証するのは起動の時点の tree と出力先だけで、起動後の tree の変更、`Library/` など ignore 対象の生成物、テストが動的に作る path、Unity native 内部のアクセスは対象外。World Workspace の companion 生成器が作る path は、EditMode の `WorldCompanionPathBudgetTests` が別に確かめる。未追跡の file（ほかの作業の残り物を含む）も検査の対象なので、長い未追跡 file があると起動前に止まる。

既知の予算外: transport の publish（BS4 Player の build と content の batch）が作る published directory と staging は ignore 対象の生成物で、この予算の外にある。BS5b-1（2026-11-03）で staging を `<final の親>/.staging/<guid32>` に移し、staging の各 path が final の同じ file の path より長くならないようにした。計算ではルート 109 文字の checkout まで 259 文字に収まり、ルート 100 文字の clean checkout の batch publish では最長が final 224・staging 213 文字だった。それ以前の staging は repo 相対 163 文字で、ルート 97 文字以上の checkout では `DirectoryNotFoundException` で失敗していた（2026-10-27、S-4d3 で観測）。

`durationMs` は invocation 全体の単調時計の経過で、順番待ちの時間を含む。`timing.processDurationMs` は Unity の process の待機だけ、XML の時刻と duration は原値である。順番待ちの時間は `run-slot.json` の `waitedSeconds` にある。Unity 内 marker と実ロード assembly は `unknown` と記録する。結果の対象集合が期待集合を満たすかという gate 判定や H1 の CURRENT/receipt への接続は、この runner にはない。

## Unity の run の順番待ち（PC 全体）

同じ PC の複数の session（Claude・Codex、別々の worktree や checkout）が Unity の test run を起動しても、run は PC 全体で自動的に順番待ちになり、同時に動く本数は上限（既定 1）を超えない。担当は起動の前に `Unity.exe` を数えたり待ったりしない（この仕組みを持つ branch では、前の運用の CIM の数えは要らない）。判断の規則は [`UnityRunSlotPolicy.psm1`](UnityRunSlotPolicy.psm1)、file と OS の呼び出しは [`UnityRunSlot.psm1`](UnityRunSlot.psm1)、offline の test は `pwsh -NoProfile -File tools/Harness/tests/UnityRunSlot.Tests.ps1`。

- **流れ:** `run-tests.ps1` は path 予算の検査の後、Unity を起動する前に、札を取って並び（FIFO）、slot を取り、起動の許可を得てから project lock の確認と起動へ進む。slot を取った後も、許可を得た他の持ち主、札が自分より古い未許可の持ち主、lock を持たない batch の Unity の和が上限より小さくなるまで、slot を持ったまま待つ（上限を下げた後も、未許可の持ち主同士は互いを待ち合わず、許可は札の順に 1 つずつ下りる）。この数えと許可は PC 全体で 1 つずつ行う: slot を持つ待ち手は置き場の `permit.lock` を排他で開いている間に、持ち主の一覧を読み、process を照会し、`config.json` を読み直し、待ちの上限を照会の後の時刻で確かめ、許可を slot の記録に書いてから lock を閉じる（lock の外で読んだ一覧で数えると、読みと許可の間に他の待ち手が許可を得ても数えられず、上限を超える）。他の待ち手が判断の途中なら、その poll では判断せずに待つ。slot は Unity の終了を確かめた後（step の保存の前）か、下の XML の完成の後の返却の時に返し、どの経路で抜けても返す。`-ObserveUnity` の run も、基盤の `Invoke-ScenarioTests` の run も、`watch-unity-run.ps1` の run も、`run-tests.ps1` を通る run は全部並ぶ。
- **置き場:** `<UserProfile Known Folder>\OneStarMaker\UnityRunSlots\v1`。中は `slot-<k>.lock`（持ち主が書込みの access と `FileShare.Read` で開いたまま持ち、自分の記録を書く）、`queue/<UTC の ticks 19 桁>-<GUID 32 桁>.json`（待ちの札。許可を得るまで同じ mode で持つ）、任意の `config.json`、起動の許可の判断の間だけ `FileShare.None` で開く `permit.lock`（中身は空）。生死は読取りの access と `FileShare.Read` で開けるかで読む（開けなければ生きている）。持ち主の process が死ねば OS が handle を閉じるので、kill された run の slot と札は残らない（死んだ札は次の待ち手が消す）。handle は Unity とその子へ継承させない。store root の resolver（`Get-OsmStoreRoot`）は使わず、移行済みの印も要らない。AppData の外なので、host の書込み仮想化で分かれない。置き場かその祖先に reparse point がある、置き場を作れない、lock の file を開く時に共有違反以外の失敗が出る時は、slot 無しで走らずに下の `run-slot` の step で止まる。
- **保証の範囲:** 同じ Windows ユーザーの process の間だけ（置き場が UserProfile の下なので、別のユーザーとは札・slot・設定が分かれる）。2026-12-20 に、Claude の PowerShell の process と、LocalAppData が仮想化される Claude の Bash の子の pwsh の間で、`%USERPROFILE%` の直下の file lock が共有される事を確かめた。Codex の host との共有は、Artifacts の store root の記録（[実行するprocessの条件](../Artifacts/README.md#実行するprocessの条件store-rootと移行済みの印)）からの推論で、順番待ちとしては確かめていない。同じ日の実機の観測（短い filter の run を 2 つの checkout で同時に起こした）では、2 つの run の batch の Unity が同時に在った CIM の標本は 0 で、runner が死んで取り残された Unity と、この仕組みを持たない古い runner の Unity も、後の run は待ってから起動した。全 EditMode の run が既知の終了 stall に当たった時も、slot は XML の完成の後の返却（`releaseReason=xml-grace`）で返った。**札の順は起動の順ではない:** 札は runner が起動して path 予算の検査を終えた後に作るので、数十 ms の差で起こした 2 つの run では、起こした順と札の順（待つ順）が入れ替わる事がある（25 ms の差で入れ替わった）。
- **待ちの表示と記録:** 待っている run は標準出力に `UNITY_RUN_SLOT <JSON>` の 1 行を、待ちに入った時（`waiting`）、待つ相手が変わった時（`target-changed`）、5 分ごと（`still-waiting`）、slot を取った時（`slot-acquired`）、起動の許可を得た時（`launch-permitted`）、Unity を起動した時（`unity-started`）、slot を返した時（`released`）、諦めた時（`run-slot-timeout` などの理由の code）に出す。行には自分の待ち始めの時刻（`waitStartedAt`）と経過（`waitedSeconds`）、自分より前の生きている札の数（`aheadTickets`。slot を持って許可を待つ札を含む）、待つ相手（`waitingFor.holders`: checkout の root・filter・platform・`withGraphics`・runner の PID と作成時刻・slot を取った時刻・許可の時刻・Unity の PID・runner の祖先の名前と PID。`waitingFor.locklessUnity`: PID・作成時刻・`-projectPath`・`runTests` / `executeMethod` の別・`-testResults` の path）、見えた窓のある Editor（`editorsSeen`。数えないが表示する）がある。同じ内容を invocation の directory の `run-slot.json` に状態が変わるごとに書き（`state`・`outcome`・`acquiredAt`・`launchPermittedAt`・`releasedAt`・`releaseReason`・`slotIndex`・`maxRuns` を含む）、形の正本は `UnityRunSlotPolicy.psm1` の `Read-UnityRunSlotRecord` とその test。記録の書込みの失敗は標準エラーに 1 行出すだけで、slot の取得・返却と Unity の待ちには伝えない。
- **待ちの上限と `run-slot` の step:** 札を取ってから起動の許可までの合計が 240 分（module の定数。引数にしない）を過ぎたら、Unity を起動せず、`name=run-slot`・`kind=preflight`・`status=failed`・`exitCode=1` の step（path 予算の step と同じ形）を残して exit 1 で終わる。`failure` の 1 行目は理由の code（`run-slot-timeout`・`run-slot-unavailable`・`run-slot-config-invalid`）、2 行目は最後に待っていた相手。process の照会（CIM）が失敗した間は起動を許さず、待ち続けて上限で同じ step になる（失敗を「Unity が居ない」と読まない）。この step は `unity-tests` の step ではないので、Harness は採用せず、基盤は Unity を起動しなかった preflight の step と読む。待ちが `passed` の step を作る事は無い。
- **本数の上限:** 置き場の `config.json` が無ければ 1。`{"schemaVersion":1,"maxRuns":2}` なら 2。それ以外（key の過不足、範囲の外、文字列、壊れた JSON、読めない）は `run-slot-config-invalid` で止まり、既定へ戻さない。owner が PC の設定として書く（checkout ごとの値にしない）。待ちの poll のたびと、起動を許す直前に読み直す。上限を下げても、許可を得て起動した run は止めないので、下げた直後は許可済みの本数が新しい上限を一時的に超えうる。新しい許可は、許可済みの本数が新しい上限を下回るまで下りない。
- **数える Unity と数えない Unity:** 数えるのは `-batchmode`（大小文字を区別しない）を持つ `Unity.exe` のうち、生きている slot の持ち主の runner の子（親の PID が一致し、作成が runner の作成より後）でない物で、古い revision の runner の Unity、基盤の batch（`-executeMethod`）、runner が死んだ run の取り残しの Unity がこれに当たる。数えないのは、窓のある Editor（`-batchmode` が無い。人の Editor と基盤の Editor を command line で区別できないので全部）、asset import worker（`-name AssetImportWorker…`。親の Unity の子で、`-batchMode` を持つ）、command line を読めない process（別の権限の process）、`-testResults` の XML が完成して最終書込みから 120 秒を過ぎた Unity（最終書込みが process の作成より後の時だけ完成と読む。前の run の XML を再利用した batch を完成と読まない）。
- **XML の完成の後の返却:** runner は、自分の `results.xml` の root（`</test-run>`）が閉じた事を poll で最初に見た時刻から 120 秒を過ぎても Unity が終わらなければ、Unity の終了を待ち続けたまま slot を返す（`releaseReason=xml-grace`）。直接起動した run の既知の終了 stall（下の停止規則）では止める担当が居ないので、返さなければ PC の全 run が上限の時間まで止まり続けるためである。Unity の終了の待ち方（期限なし、保持した handle の signal と終了コード）と step の決め方は変えない。この 120 秒は `watch-unity-run.ps1` の `-GraceSeconds` の既定と同じ値で、変える時は両方を揃える（見張りの停止の判断は自分の引数のまま）。
- **known limits:** 順番待ちはどの process も止めず、自分の札と死んだ札（`queue/` の下）の他は消さない。窓のある Editor とその import worker は待つ相手に数えないので、窓のある Editor と batch の重なりで OS の commit charge が尽きる事は防がない。XML の完成から 120 秒を過ぎた終了 stall の Unity は CPU と memory を持ったまま残り、次の run と重なりうる（見張りを使う run では、見張りが同じ 120 秒の後に自分の Unity を止めるので重なりは短い）。実機の検証の基盤が直接起動する Unity（`Invoke-ScenarioBatch` の batch、`Start-ScenarioEditor` の窓のある Editor）は slot を持たない（batch は lock を持たない Unity として数えられる）。札の順は札の名前（作成の時の UTC の ticks と GUID）で決めるので、PC の時計が戻ると、後に並んだ run が先の札を持つ事がある（数える本数は変わらないので上限は超えないが、順番（FIFO）は崩れる）。同じ tick の 2 つの札は GUID の順になる。メモリの空きで本数を変える仕組みと、待ちの一覧を出す専用の CLI は無い。逆向き（この仕組みを持たない runner が、持つ run の Unity を待つ事）は保証しないので、develop を取り込んでいない branch の担当は、前の運用（起動の前に CIM で batch の `Unity.exe` を数え、居れば待つ）を続ける。

## Unity の試行の記録（PC 全体）

`run-tests.ps1` は Unity を起動するたびに、開始・実起動・終端の記録を worktree の外の 1 か所に残す。結果を残さずに消えた run（kill、Ctrl+C、worktree の削除）も、起動があった事と、終わりを確かめられていない事が、同じ PC のどの worktree からでも分かる。記録は合否や検証の十分さを判定しない。形と書込みは [`UnityRunLedger.psm1`](UnityRunLedger.psm1)、書く時点と終わり方の判断は `run-tests.ps1`、offline の test は `pwsh -NoProfile -File tools/Harness/tests/UnityRunLedger.Tests.ps1`（runner の側は `UnityTestRunner.Tests.ps1` の `ledger-*`）。

- **置き場:** `<UserProfile Known Folder>\OneStarMaker\UnityRunAttempts\v1`。file は `<8 桁の番号>.start.json`・`.launched.json`・`.end.json` で、どれも 1 度だけ書き、上書き・改名・削除をしない。消す仕組みは無い（1 試行で数 KB）。番号は置き場の全 file 名の最大 + 1 で、同時の書き手とは `CreateNew` の衝突で分ける。共通の欄は `schemaVersion`=1・`recordKind`=`unity-run-attempt`・`event`・`attempt`（番号）・`invocationId`（出力の directory 名と同じ）・`at`。
- **start:** slot を持つ間の、起動の直前に書く。`round`・`outputDirectory`・`checkoutRoot`・`filter`・`platform`・`withGraphics`・`executable`・`argv`・`runner`（`pid`・`createdAt`）・`source`。`source` は許可の後の checkout の版で、`status`（`observed` / `unavailable`）・`head`・`trackedDiffSha256`（`head` と作業ツリーの差分の byte 列の SHA-256。差分が無ければ `null`）・`untrackedCount`・`failure`。1 つでも採れないか、合計 30 秒を超えたら、全体が `unavailable` になる（起動は続ける）。
- **launched:** 起動の呼び出しが返った直後に書く。`unityPid`・`startedAt`。
- **end:** step の保存を試みた後、`UNITY_TEST_RESULT` の行の前に書く。`outcome`（`exited`: 終了コードを得た、`not-launched`: 起動の呼び出しそのものが失敗した、`exit-unconfirmed`: それ以外の全部）・`failure`・`process`（`id`・`startedAt`・`endedAt`・`durationMs`・`exitCode`）・`step`（`saved`・`path`・`sha256`・`status`・`exitCode`）。slot の返却（`xml-grace` を含む）は終端ではない。
- **読み方:** 終わった試行は、start と end が JSON として読め、`attempt` と `invocationId` が一致し、`outcome` が `exited` か `not-launched` の物だけで、それ以外は未解決と読む。一覧で分かるのは end の無い試行だけなので、end が在っても中身を見る。未解決のうち `runner` の PID と作成時刻が生きている process と一致する物は進行中。launched が無い事は、起動しなかった事を示さない。未解決の試行は、`filter` が当たりうる test の全部について未解決と読む。見張りや人が止めた run は `exited` になるので、中断は終了コードと step の `status` で読む。`step.saved=false` は成功の根拠に使わない。`source` が `unavailable` か `untrackedCount` が 0 でない試行は、版を確かめた物として扱わない。番号の欠けは、記録が外から消された事を示す。
- **一巡の ID:** 環境変数 `OSM_UNITY_ROUND`（任意）を起動の前に決めておくと、start の `round` に入る。英数字で始まる 64 文字以内の英数字・`.`・`_`・`-`。無いか空なら `null`。形が不正なら順番に並ぶ前に止まり、`name=run-slot` の failed step（`failure` の 1 行目が `run-ledger-round-invalid`）を残す。束ねる手がかりで、runner は一巡の目的や上限を照合しない。
- **書けない時:** start を書けなければ Unity を起動せず、`unity-tests` の failed step の `failure` に `run-ledger-unavailable` と理由を残す。launched と end を書けない時は標準エラーに 1 行出すだけで、合否・終了コード・marker・slot の返却は変わらない（end が無ければ試行は未解決で残る）。
- **known limits:** 記録が無い事は、起動が無かった事を示さない。この仕組みを持たない branch の runner、基盤の batch（`-executeMethod`）、窓のある Editor、Player、手動の起動は記録されない。Unity.exe の欠落と project lock の保持で止まった run は、起動していないので試行に数えない（failed step は残る）。末尾の記録が外から消された事は番号では分からない。起動の後の作業ツリーの変更、ignore 対象の file、`assume-unchanged`・`skip-worktree` の file の変更は `source` に現れない。範囲は同じ Windows ユーザーの同じ PC。

## Unity 内観測（EditMode）

`-ObserveUnity` は明示した EditMode invocation だけに Unity 内の観測を要求する。`PlayMode` と組み合わせた場合は Unity を起動せず failed step v2 を保存する。既定の非観測実行は従来の step v1、marker、argv、logHash、終了判定を使う。

```powershell
pwsh tools/run-tests.ps1 -ObserveUnity -Filter 'OneStarMaker.Tests.Editor.TestObservation.ObservationStateTests'
```

観測実行は同じ GUID ディレクトリに `observation-progress.json` と追加専用の最終 `observation.json` を保存する。step v2 の `process.id` は runner が起動した process の PID、`observation` は両ファイルの絶対 path・SHA-256・機械判定を持つ。`logs` の順序は `results.xml`、`unity.log`、`observation-progress.json`、`observation.json` で、実際に読めたファイルだけを含む。`logHash` はこの順に各 raw bytes の大文字 SHA-256 を `|` で連結し、その UTF-8 の小文字 SHA-256 を取る。step 自体と private `reload-settings.json` は含めない。

`observation.json` の schema v1 は、invocation/project/PID、初回選択 leaf、started/finished callback、終端 leaf、domain と単調時計、実ロード assembly の FullName・Location・MVID と取得時の disk SHA-256 を記録する。選択 leaf の ID はその invocation 内だけで有効である。disk SHA-256 は取得時のファイル値で、ロード済みメモリ bytes の hash や import/準備時間は示さない。正常 reload では最初の選択を progress から復元し、domain ordinal と beforeReload/復帰を残す。

観測 schema は未知のキーと必須キーの欠落を拒否する。assembly は開始時、実行中の各 reload 復帰時、終了時に取得し、各取得点で必須 assembly が揃っていることを確認する。別の取得点の assembly を補って成立させることはできない。

観測の `complete` は記録の整合性と必要な callback が揃ったことを表し、テスト合格とは別に判定する。Failed のテストでも必要な記録が揃えば観測は complete になり、step は XML policy により failed になる。callback が欠けた未実行テストなどは観測も不成立となり、`terminal.failure` の拒否理由を step に残す。

観測 required の exit 0 は、従来の XML/log policy と、同じ invocation の sidecar/progress、PID、seal、callback/終端/XML の leaf 集合、assembly、時計、観測器 error log veto がすべて合格し、Unity process が exit 0 の場合に限る。RunFinished 時点は候補で、終了時 seal が欠ける・書込が失敗する・seal 後に callback が来る場合は exit 1 とする。正常 reload の限定検証には `OneStarMaker.Tests.Editor.TestObservation.ObservationReloadTests.RealDomainReloadRoundTrip` を、故意欠測の限定検証には `OneStarMaker.Tests.Editor.TestObservation.ObservationFaultFixture.IntentionalMissingCallback` をそれぞれ単独 `-Filter` で使う。故意欠測 fixture は通常の全件では正常テストとして走り、明示単独 filter の観測時だけ callback を一つ落とす。

reload fixture が Enter Play Mode 設定を変更する際は、変更前の値を同じ GUID ディレクトリの private `reload-settings.json` に保存し、fixture 終了時または Editor 終了時に復元する。復元失敗は観測失敗として残る。このファイルは設定復旧資料であり、test 結果の別正本ではない。

設定復旧資料が欠落・破損している、別 invocation に属する、または復元未完了の場合は seal を拒否する。強制終了や Editor crash、実行途中にディスクへ保存された ProjectSettings の自動復旧は保証しない。終了時の復元処理と前後の正常値確認だけでは、これらの復旧を証明できないため、調査時は private 設定復旧資料を保持する。

非観測実行でも reload fixture は Play Mode に入るが、Enter Play Mode 設定を変更しないため、実際の domain reload を保証しない。reload の証明には、上記の単独 filter と `-ObserveUnity` を使い、同じ invocation の reload 境界と復帰を確認する。

## H1 の現行入力と固定 suite

H1はA3で適用を明示したArtifacts/Harness作業だけを扱う。同じWindowsユーザー・同じマシンの別worktreeから、task IDでGit外の現行入力を選ぶ。Unity変更、live Route Proof、別マシン配布、証拠削除はこの版の対象外。

```powershell
pwsh tools/harness.ps1 status
pwsh tools/harness.ps1 current -Task h1-transport-identity
```

**現況（2026-10-20）:** `h1-transport-identity` のCURRENTは、仮想化されたhost（Codex）が書いたLocalCache側のcopyにだけあり、そのcopyを2026-10-20に合流せずに削除したので、上の `current` はこのtaskでは「CURRENTが見つかりません」で止まる。H1の検証の要約は [PR #82](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/82) にある。上のコマンドは、別taskを始めるときの使い方の例として読む。

新規taskの `init` は人間が承認したA3 snapshotとownerを受け取る。既存taskのCURRENTが欠落したら `init` で上書きせず `restore` を使う。registrationが欠落・破損した場合は`restore`も使えないため、statusの診断に従ってtaskディレクトリと原本を確認し、手動で復旧を判断する。存在するCURRENTが壊れている場合も上書きせず停止する。statusにはtask IDと健全性を表示する。保存先はstore root（UserProfile Known Folder直下の `OneStarMaker`）の `Harness/<repo-id>/tasks/<task-id>`。端末喪失へのbackupはH3で扱う。

H1では `h1-transport-identity` と `artifact-evidence-lifecycle` のA3 snapshotをtask別に承認し、snapshot本文のSHA-256と構造値を実装内の承認値と照合する。別taskを始める場合はA3で仕様と承認値を追加する。CURRENTの未解決・blocker・次作業は `current -ExpectedRevision <n> -Unresolved ... -Blockers ... -NextAction ...` で更新し、仕様本文は更新できない。
`current` は凍結仕様と採用runの固定レコードについて、保存先・hash・実行時刻・読み込んだバイナリのpath/hashを表示する。別Agentはrun IDだけを手掛かりに過去RESULTを探索せず、その固定レコードを照合できる。

```powershell
pwsh tools/harness.ps1 init -Task h1-transport-identity -Owner OSM-maintainer -SpecFile <approved-snapshot>
pwsh tools/harness.ps1 restore -Task h1-transport-identity
```

実行は固定suiteだけ。初回は `-Difference 初回`、再実行は前回run IDと前回との差を指定する。質問と停止条件が空なら実行しない。`-ImplementationResult` は所見を含まないBの操作観察を固定runへ残す任意欄。`discovery` はB exit、`judgment` は判定Cの広いsuite。途中commitにtest gateを要求しない。dirtyな実行はtrialとして記録できるが、完了引渡しに使えない。

```powershell
pwsh tools/harness.ps1 run -Task h1-transport-identity -Stage discovery -Difference 初回 -Question '変更面の回帰が通るか' -StopWhen '必須caseが全て実行された'
pwsh tools/harness.ps1 adopt -Task h1-transport-identity -RunId <id> -Reason 'この候補のB確認に採用'
pwsh tools/harness.ps1 handoff -Task h1-transport-identity -To CDiscovery -RunId <id>
pwsh tools/harness.ps1 assist -Task h1-transport-identity -Reason '失敗runの調査を依頼'
```

判定Cには `run -Stage judgment` のrunを渡す。CBlindはCJudgmentが確定した同じ入力ID/hashを読み、別の固定receiptとレビュー参照を残す。assistは常にWIPでready=false。closeはownerがレビュー終了を明示し、closed.jsonの時刻を一度だけ固定してからCURRENT表示を更新する。H1は保持期限を記録するだけで削除しない。

他のconsumerや欠陥が参照するrunは `reference -Action Add` でowner/目的/有限期限を登録し、ownerが `-Action Release` または `-Action Extend` で扱う。期限切れの有効参照があればcloseを拒否する。close時にはtask自身の参照を終了し、他consumerの参照は残す。

```powershell
pwsh tools/harness.ps1 handoff -Task h1-transport-identity -To CJudgment -RunId <id>
pwsh tools/harness.ps1 handoff -Task h1-transport-identity -To CBlind -RunId <id>
```

H1適用taskの契約検査は `pwsh tools/contract-audit.ps1 -HarnessTask <id>`。task指定なしの検査は未移行作業用で、新規証拠追加の検査をしない。Gitの途中commitに生成証拠を追加して後で削除しても、適用taskでは拒否する。

## Evidence lifecycle のtask限定gate

`pwsh tools/harness.ps1 current -Task artifact-evidence-lifecycle` はこのtaskの実装入口だった（CURRENTは下の現況のとおり削除した）。以下はこのtaskの承認範囲の記録である。A3本文hash・固定base・変更scope・discovery/judgmentのstep集合は `ApprovedSpecifications.psm1` に登録してあり、init/current/run/handoffで再照合する。tracked HANDOFFからGit外specへ投影した削除だけを許し、新しい仕様・RESULT・rawをGitへ追加しない。旧H1とH2の集合やclose時計は変えない。

**現況（2026-10-20）:** このtaskのCURRENTは、仮想化されたhost（Codex）が書いたLocalCache側のcopyにだけあり、そのcopyを2026-10-20に合流せずに削除したので、この入口は「CURRENTが見つかりません」で失敗する。検証の要約は [PR #109](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/109) にある。以下はこのtaskの承認範囲の記録である。

このtools専用taskの5 stepは `artifacts-evidence-local`、`workflow-local`、`harness-local`、`contract-audit`、`docs-audit`。Artifacts stepはProbe/Packaging/Transportの3 Release build、全PowerShell parse、Credentials/RouteProof/R2RouteTransport/ArtifactPackage/ArtifactTransfer/ArtifactRotation/ArtifactEvidence/EvidenceRetention/EvidenceCleanup/EvidenceSchedule/EvidenceResetの11 suiteを収録する。Workflowは全parseとTaskLifecycle suite、Harnessは全parseとHarness suite。suiteごとにregistered/selected/executedが同一の非空集合、failed 0であることを確認し、生sidecar/logと実ロードDLL/depsのpath/hashを固定する。通常auditは適用taskの証拠にならず、contractは `-HarnessTask artifact-evidence-lifecycle` を使う。

同じ5 stepでもdiscoveryはB exit、judgmentはCの最終head実行として区別し、discovery runをjudgmentへ流用しない。Harnessの成功はoffline gateの成功であり、R2/scheduler/resetの実観測とM1〜M5の成立判断はCが担当する。

このtaskのrunだけ、`-ObservationManifest <path> -ObservationSha256 <trusted64>` で所見を含まない非秘密原観測を接続できる。manifestはschemaVersion 1、HarnessのrepositoryId、taskId、固定base/head、files配列を持ち、各fileはmanifest親からの相対path、role、bytes、sha256を持つ。別のStorage repositoryIdは各原観測内に記録する。作成者は内容の非秘密性と所見の分離を確認する。所見/判断role、未知field、path逸脱/reparse/case衝突、hash/版不一致を拒否する。manifestは1 MiB、fileは4096件、単一256 MiB、総1 GiBまで。

原bytesをrunのprivate `payload/<run>/observations/` に追加専用でコピーし、manifest path/hashをrun/ImplementationResultへ固定する。引渡し時は全fileを再検査し、CURRENTは採用runのmanifest参照を表示する。CBlindはCJudgmentと同じ入力ID/hashと同じmanifest参照を使い、Cの所見を追加しない。同一hostの別worktree/sessionまでを扱う。
## H2c Unity pilot

旧 `h2c-unity-gate` と再開task `h2c-unity-gate-r2` の二つの明示entryを承認している。H2cはr2の正式C/C′を経て [PR #93](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/93) でマージ済みであり、以下は両taskの承認範囲の記録である。承認値は `ApprovedSpecifications.psm1` に保持している。両taskのCURRENT・specification・runは、仮想化されたhost（Codex）が書いたLocalCache側のcopyにだけあり、そのcopyを2026-10-20に合流せずに削除した（検証の要約は PR #93）。B限定実行の許可はこの2 taskに限り、他taskへは各A3で実行経路と対象集合を固定するまで適用しない。A3本文のSHA-256、完全base、`unity-pilot-gates-v1`、`external-current-v1`、固定profileと変更pathはtask別に `ApprovedSpecifications.psm1` にあり、init/current/run/handoffで再照合する。Git外の登録JSONを承認元にしない。H1の登録・run・非観測step v1はそのまま扱う。

固定記録（CURRENT・run）は上のとおり削除したので、`pwsh tools/harness.ps1 current -Task h2c-unity-gate-r2` は「CURRENTが見つかりません」で止まり、`restore` でも戻らない。H2cの実例と検証の要約は PR #93 を正とする。r2の新規initには凍結済みh2c-a3-v2本文と承認済みbaseが要るが、承認値と一致するsnapshotはGitの履歴から得られない見込みなので、この2つのtask idは再initしない。以下はr2で承認した実行集合の記録である。`discovery` はrunner/observation/adapter/Harnessのoffline suiteと両audit、固定filterの11件を要求する。`judgment` はoffline suiteと両audit、Artifacts suite、空filterの全EditModeを要求する。いずれも変更pathにかかわらず必須で、H1の変更path派生gateやUnity拒否を広げない。B限定runを判定Cに、C全件runを発見Cに流用しない。

Unity adapterは `tools/run-tests.ps1 -ObserveUnity -OutputRoot <task>/payload/<run>/unity` を一回呼び、限定profileのときだけ固定 `-Filter OneStarMaker.Tests.Editor.TestObservation.ObservationStateTests` を付ける。子processだけに `SAMPLEGAME_CONTENT__RUNTIMEMODE=addressables` を設定する。標準runnerのmarkerを唯一のstep取得先とし、stdout/stderrとstep v2、XML、Unity log、progress、最終observation、private復旧資料があればそのraw bytesを同runに保持する。失敗runも取得済みrawと理由を残すが、readyにはならない。固定timeoutによる正常進行中の中断はしない。

保存済みUnity stepの引渡しは `Assert-UnityPayload` でpath/hash、runnerとrawのargv/project/PID/版、XML leaf、観測callback/clock/assembly取得地点、固定集合を再検査する。`observedAssemblies` は原observationのpath/hash参照であり、後日のLibrary DLL変更・消失で取得時の原観測を無効にしない。全件性は空filter起動と同一invocationの完全観測/XML一致、固定11件包含で判定する。未知assemblyの静的catalog照合やロード済みメモリbytesのhashは扱わない。

初回adapter実機疎通はC担当が実行・記録する。B限定許可は旧taskとr2 taskの各承認済み `unity-pilot-gates-v1` `discovery` にだけ適用する。B限定の実行が同一head、clean、承認profileを満たした場合はB exit証拠として使い、同じ11件を形式だけで二重起動しない。最終GOには判定Cの別profileで全EditModeと故意欠測負例、blind同入力の再検査が必要。WindowsのUnity実行は最初からsandbox外の承認済み経路を使い、Editor所有者とproject lockを確認する。

## 実機の検証の scenario

複数の checkout、batch の Unity、窓のある Editor、固定 patch、run ごとの cache と証拠を使う検証は、この基盤の上に case を書く。検証を書く担当が書くのは、case の列（名前、使う checkout、当てる patch、body）と、fixture、照合する値、保存する証拠だけで、checkout の用意と安全の確認、process の起動と終了の確認、Editor の操作、編集の適用と復元、証拠の置き場は基盤が持つ。driver が import するのは [`Scenario.psm1`](Scenario.psm1) だけである。例外は、DebugStudio の保存を証拠にする driver で、待ち受けの確認と保存の回収に [`DebugStudioCapture.psm1`](DebugStudioCapture.psm1) も使う（[`s94a-streaming-stats.ps1`](s94a-streaming-stats.ps1)、[`reference-flight.ps1`](reference-flight.ps1)）。最小の例は [`scenario-editor-smoke.ps1`](scenario-editor-smoke.ps1)（窓のある Editor の疎通と、基盤を通した `run-tests.ps1` の起動）、移した実例は [`tools/s42-player-overlay.ps1`](../s42-player-overlay.ps1)。

### 基盤が守ること

前提: 検証用の checkout は検証の専用で、人が同時に編集しない。基盤が守るのは、検証用でない checkout、基盤を使う run 同士、基盤が確かめた時点の状態で、人や任意の git の process との排他は保証しない。

- **検証用でない checkout を変えない。** 検証用の checkout は、linked worktree で、HEAD が detached で、その worktree の専用の git dir に基盤の印がある物だけである。印は基盤が作った時か、実行の担当が登録した時にだけ置かれる。基盤は scenario が使う全ての checkout の事前確認と lease の取得を終えてから最初の書き込みを行い、印が無い・別の repo・branch を checkout している・進行中の git の操作がある・tracked の変更か ignore されない未追跡の file がある・隔離中・別の run の予約がある・稼働中の Editor が project lock を持つ・path 予算を超える・渡された checkout の HEAD が対象の commit と違う、のどれでも何も書かずに止まる。Unity の起動が書き換えた file だけが残っている時も戻さずに止まる。
- **終了を確かめていない process が使っている checkout を戻さない。** 終了の確認は、直接起動した process（窓のある Editor、batch、補助の process）は保持した handle の signal と終了コードで、`run-tests.ps1` は子の `pwsh` の signal に加えて、今回の step（`-OutputRoot` に渡した directory の下にあり、`projectPath` と `filter` が今回の物で、`withGraphics` が `Invoke-ScenarioTests -WithGraphics` の有無と同じ。Unity を起動しなかった `preflight` の step はこの欄を持たないので照合しない）があり、その `process.exitCode` が整数か、Unity を起動しなかった `preflight` の step であることで決める。確かめられない時と project lock が保持されている時は、checkout を patch を当てたまま残し、使用中の記録を残して非 0 で終わる（隔離）。期限の後に基盤が止めるのは、scenario が起動で `-KillOnTimeout` を渡した時だけで、相手は保持した process とその子孫に限り、`forced` と記録する。`run-tests.ps1` の起動では止めない。補助の process は、checkout を使う case で起動した物をその case の終わり（戻す前）に、checkout を使わない case で起動した物を driver の呼び出しの終わり（例外で抜ける時も）に確かめる。後者を確かめられない時は、どの checkout に触れたかを基盤は知らないので、その呼び出しの全ての checkout に使用中の記録を置いて隔離する。checkout に触れる補助の process は、その checkout を使う case で起動する。
- **run が始めていない process を止めない・操作しない。run が作っていない path を消さない。** 名前と RunId は `^[A-Za-z0-9]+([._-][A-Za-z0-9]+)*$` の 32 文字までで、Windows の予約名を拒む。run の root と外部 root（`<drive>\ovr\<scenario>\<RunId>`）は印で所有を示し、削除は印のある外部 root の下だけで reparse point を辿らない。窓のある Editor に送る全ての `eval` は、先頭で Editor 自身の PID を基盤が保持した PID と比べ、違えば何もしない。project lock の file は消さない。
- **失敗を成功の記録にしない。** 起動の失敗、ready の期限切れ、marker の欠け、今回の物でない step、実行件数の不一致（期待を指定しない時は 0 件）、証拠の保存の失敗、復元の後の不一致、対象でない commit での実行は、case の record に原因と一緒に残り、driver は非 0 で終わる。`-Only` に列に無い名前があれば何も書かずに拒む。
- **製品を知らない。** 基盤の module は製品の型も入口も参照せず、受け入れ条件の合否を判定しない。driver の exit 0 は「基盤の操作が全て通り、選んだ case が最後まで走った」ことだけを示し、製品の合格を意味しない。製品の test の `failed` は基盤の失敗に数えない。

### scenario の書き方

```powershell
Import-Module (Join-Path $PSScriptRoot 'Harness/Scenario.psm1')
$scenario = New-Scenario -Name 'demo' -Checkout 'X', 'Y'
Add-ScenarioCase $scenario -Name 'build' -Checkout 'X' -Patches 'path/in/checkout.patch' -Body {
    param($context)
    $result = Invoke-ScenarioTests $context -Filter 'Namespace.Class.Case$' -ExpectedTotal 1 -Environment @{ RUN_ID=$context.RunId }
    return @{ status=$result.Status; total=$result.Total }
}
$result = Invoke-Scenario $scenario -RunId $RunId -Only $Only -DryRun:$DryRun
exit $result.ExitCode
```

body が使える関数: `Invoke-ScenarioTests`（`run-tests.ps1` の子の起動。`-WithGraphics` で `run-tests.ps1 -WithGraphics` を渡し、`test-run` の行に `withGraphics` を残す）、`Invoke-ScenarioBatch`（`-executeMethod`。`-NoQuit` で `-quit` を渡さず、自分で process を終わらせる入口を動かす）、`Invoke-ScenarioCommand`（外部 command）、`Start-ScenarioHelper`（呼び出しの間だけの補助の process）、`Start-ScenarioEditor`・`Read-ScenarioEditor`・`Send-ScenarioEditor`・`Wait-ScenarioEditor`・`Stop-ScenarioEditor`（窓のある Editor）、`Set-ScenarioFile`・`Reset-ScenarioFiles`（checkout の中の ignore される管理する file）、`Get-ScenarioDirectory`・`Remove-ScenarioDirectories`（外部 root の下の cache や fixture）、`Save-ScenarioArtifact`（証拠）、`Write-ScenarioRecord`（scenario の形の行）。`Add-ScenarioCase -After` は復元の後に呼ばれ、scenario が自分の形の record を書く所である。driver に git・process の起動・削除・Editor の接続の code を書かない（offline test が構文木で走査する）。

- 送る `eval` は 1 回だけ送られ、基盤は送り直さない（実行してから応答が timeout したのか、実行しなかったのかを区別できない）。成否は `Read-ScenarioEditor` か `Wait-ScenarioEditor` で状態を読んで確かめる。読む `eval` は一時的な失敗の後に読み直し、期限で止まる。
- 管理する file の寿命は run で、driver の呼び出しをまたいで残り、`Reset-ScenarioFiles` を呼んだ時だけ戻る。書いている間、その checkout はその run に予約され、別の run も HEAD の切替も片付けも拒む。戻した後に同じ run がもう一度書けば、また書く前から始まる（大小文字だけが違う path は同じ file として扱う）。
- `Start-ScenarioHelper -ReadyFile <path> -ReadyTimeoutMs <ms>` は、補助の process がその file を書くまで待って中身を `Ready` に返す（起動の後に決まる port などを受け取る口）。補助の process は temp に書いてから rename で置く。書く前に process が終わった時と期限を過ぎた時は、基盤の失敗（`helper-ready` の行と case の失敗）として残して `Ready` を `$null` にし、止めない。終了は今までどおり `-TimeoutMs`・`-KillOnTimeout` で case の終わり（checkout を使わない case は呼び出しの終わり）に確かめる。
- `-Only` は止まった run の続きで、run の印（名前、RunId、本番か dry-run か、対象の commit、checkout の場所）が全て同じ時だけ通る。`-Only` を付けない同じ RunId の再実行と、`-DryRun` の run を本番で続けることは拒む。
- 実機で通したのは、checkout の用意・事前確認・patch と復元・`run-tests.ps1` の起動・run ごとの cache と証拠・停止規則・窓のある Editor の起動から終了まで（S4-2 の driver の `-DryRun` と `scenario-editor-smoke.ps1`）である。`Invoke-ScenarioBatch`（S4-3a〜S4-3c の driver の publish）と、読む `eval` の reload をまたぐ読み直し（S4-4c の driver と、S4-3c の Phase B の初期 gate の E-C6・E-C6b: 取得の終わりの後の script の reload をまたいで、読む `eval` が新しい domain の値を読んだ）は実機で通した。`Invoke-ScenarioCommand` は S4-3c の driver（`tools/s43c-acquire-triggers.ps1`）が checkout を使う case で実機で通した: 窓のある Editor が開いている時と、Editor を起動する前に、同じ checkout の `tools/content-acquire-request.ps1` を走らせ、後者では続けて Editor を起動して依頼の処理を読んだ。同じ driver は、取得の途中の script の reload（`RequestScriptReload` と実 compile）をまたいで読む `eval` が新しい domain の値を読むことも、判定の run で通した。Editor の再起動（終了を確かめてからの次の起動）と、送る `eval` の後の fault の挿入は offline test だけで示した拡張点で、実の使い方は使う行（S4-3d〜S4-4）が確かめる。`Start-ScenarioHelper`（`-ReadyFile` の待ちを含む）は S4-3b の driver（`tools/s43b-lan-origin.ps1`）が実機で通した: 模擬の LAN の server（`tools/s43b-lan-server.ps1`）を case の中で起動して ready の file で port を受け取り、基盤が終了を確かめた（判定の 1 run の 8 個とも `helper-ready` が ready、終了は signaled・強制なし・終了コード 0）。
- checkout を使わない case の `Invoke-ScenarioCommand` は、process を作らずに拒む（case の記録の `base` が `command` になり、`failure` に原因が出て、driver は非 0）。終了を確かめられなかった command がどの checkout に触れたかを基盤は知らないので、拒めば「確かめられない command が checkout に触れていたかもしれない」状態そのものが起きない。外部 command は、その command が触れる checkout を使う case で走らせる。checkout を使わない外部 command の使い方が出来た行が、理由と offline test を付けて緩める。
- 検証用の checkout の既定の置き場は `<主の worktree の親>\osm-v\<scenario>-<checkout>` で、`Library` を run の間で使い回す。無ければ作り、あれば対象の commit に合わせる。`-DryRun` は checkout を作らない。

### record と証拠の置き場

run の root の既定は driver のある checkout の `TestResults/scenario/<scenario>/<RunId>`（S4-2 は互換のため `<Y>/TestResults/s42/<RunId>`）。

- `driver.jsonl`: 基盤の行は `event`・`case`・`attempt`・`utc` を持つ（`run-start`、`case-start`、`in-use`、`editor-start`、`editor-ready`、`eval`、`process-exit`、`test-run`、`batch-start`、`command`、`helper-start`、`managed-file`、`managed-restore`、`restore`、`quarantine`、`case-end`）。続きの実行の `run-start` の `priorQuarantines` は、同じ run の前の呼び出しが残した `quarantine` の行を、`driver.jsonl` の行の番号（`line`、1 から）・`case`・`attempt`・`checkout`・`kind`・`pid`・`restored` と原出力の置き場（`baseDirectory`、`base/<case>/<試行>`）で指す（無ければ空の配列）。`case-end` の `base` は失敗した基盤の操作の名前か `ok`、`body` は case の body が返した値で、2 つを分けて持つ。真偽の欄は基盤の申告なので、判定の担当は `base/` の原出力で確かめ直す。scenario の行（`Write-ScenarioRecord`）は `event` を持たない。
- `base/<case>/<試行>/`: case の前（`before.*`）・戻す前（`restore-before.*`）・戻した後（`after.*`）・隔離の時（`quarantine.*`）の `git status --porcelain`・HEAD・index と working tree の差分の原出力、`eval` の code と原応答（`editor-<n>-eval-<k>-<種類>.cs` と `.response.json`）、Editor と batch の log、`run-tests.ps1` の出力の directory（`runner-<n>/`）とその標準出力。
- `evidence/<case>/<試行>/<名前>`: scenario が保存する証拠。同じ試行で同じ名前は拒む。
- `managed/<checkout>/`: 管理する file の書く前の記録（有無、bytes、SHA-256）。書く前の bytes の file（`<n>.before`）は戻した後も消さず、上書きしない。

### 検証用の checkout の操作（実行の担当）

`pwsh tools/Harness/scenario-checkout.ps1 -Operation <操作> -Path <checkout>`。4 つとも、その checkout の lease を取ってから行う（走っている run の checkout には触れない）。

lease は checkout の path（小文字にした絶対 path）の SHA-256 の先頭 32 桁を名前にした排他の file で、worktree の git dir ではなく共通の git dir の `osm-scenario/leases/` に置く（worktree の git dir に開いたまま置くと `git worktree remove` が消せず、まだ無い checkout の作成の排他にも同じ file を使うため）。排他が効くのは同じ repo の呼び出しの間なので、別の repo の checkout は事前確認（共通の git dir の比較）が拒む。印・使用中の記録・予約は worktree の git dir の `osm-scenario/` にある。

- `register`: 手で作った linked worktree（`git worktree add --detach`）に印を置く。detached、clean、同じ repo、lock なし、path 予算内の時だけ。
- `remove`: 印のある checkout を、clean で隔離も予約も無い時だけ `git worktree remove`（`--force` なし）で外す。外し終わるまで lease を持つ。
- `release`（隔離の解除）: 手順は次のとおり。(1) 使用中の記録（`<worktree の git dir>/osm-scenario/in-use.json`）にある process と、command line がその checkout の project を指す process が残っていないことを CIM（`Win32_Process`）で確かめる。残っていれば、次を全て確かめた時だけ止めてよい: command line がその checkout の project を指す、作成の時刻が record の開始時刻より後、PID が record の Editor・batch の PID か、親の PID が record の子の `pwsh`（`run-tests.ps1` の起動）か、record の子の `pwsh` が既に残っていない。確かめられなければ止めずに owner へ返す。止めた時は時刻・PID・確かめた値を書いた note を証拠に添える。(2) checkout を手で HEAD へ戻す（tracked の file と未追跡の file。`git clean` に `-x` を付けない）。(3) `release` を呼ぶ。基盤は lock が保持されておらず、clean で、その project を指す process が 1 つも無い時だけ記録を消す。解除の後の `-Only` の続きは新しい試行として走る。
- `unreserve`（予約の解除）: 印・同じ repo・clean・lock なし等の事前確認（解除する予約そのものは除く）を通った時だけ、run の root の書く前の記録のとおりに管理する file を戻せた時だけ予約を消す（元から無かった file は消し、あった file は保存した bytes に戻す）。今の bytes が基盤の書いた物と違う時と、書く前の記録が無い時は何も変えない。隔離が残っていれば先に `release` を通す。

### 2 台の PC の検証

基盤は 1 台の PC の中の checkout と process だけを扱い、別の PC の process を起こす操作（SSH・WinRM）を持たない。2 台の検証は、各 PC が自分の driver を 1 回ずつ呼び、PC の間の調整を HTTP の口だけで行う。実例は [`tools/s43b2-lan-cross-machine.ps1`](../s43b2-lan-cross-machine.ps1)（S4-3b-2。配る PC は `-Side Serve`、取得する PC は `-Side Fetch`）で、2 台（有線と Wifi、同じ LAN）で通した。

- **Unity の解決先:** `New-Scenario` の省略できる `-UnityRoot`・`-UnityExe` は、その scenario の呼び出しの Unity の解決先だけを変える（既定は今のまま。`run-tests.ps1` の `-UnityRoot` と同じ形）。Unity が既定の置き場に無い PC で使う。
- **調整の口:** 配る側の補助の process（模擬の server [`tools/s43b-lan-server.ps1`](../s43b-lan-server.ps1)）が `-RunId` を受けると `/.scenario/<RunId>/` の口を開く: `ready`（配る側の driver が置いた file を返す）、`stop`（server を終わらせる）、`evidence/<名前>`（取得する側の証拠の package の PUT。上限の大きさ、名前の重複の拒否、受けた bytes の SHA-256 と申告の照合の記録）。RunId が違えば 404。LAN の address と固定の port の bind は `-BindAddress`・`-Port` の明示の時だけで、既定は loopback と空いた port。URL の最初の段（`-SitesFile` の接頭辞）ごとに配る root と fault の規則を持ち、規則 `times` はその規則を最初の n 回だけ当てる。
- **RunId:** 2 台で同じ値を使う。基盤は同じ RunId の続きに同じ commit を求めるので、新しい head では新しい RunId にする。
- **配る側の起動:** 一部の case だけを取り直す時も、配る側は `-Only PublishWhole,PublishUnits,Serve` で起こす（`Serve` は whole と units の両方の root から server の計画を作る）。`Serve` は stop の口か上限（`-ServeHours`）まで待つ。取得する側の `-Only` の呼び出しは stop の口を叩かない（`-Stop` は `-Only` の無い時だけ）ので、証拠の送信（`Send`）の後に実行の担当が `/.scenario/<RunId>/stop` を叩く。server の process を stop の口を通さずに止めると、server の記録が残らず、checkout の使用中の記録と予約が残る（上の `release`・`unreserve` で解く）。
- **配る側の片付け:** 配る側の `Cleanup` は別の呼び出し（`-Only Cleanup`）で、呼ばないと checkout の予約が残り、次の run が止まる。
- **複数の case の渡し方:** `pwsh -File <driver> -Only A,B` は `A,B` を 1 つの文字列として渡し、driver が列に無い名前で拒む。開いた pwsh の中から driver を直接呼ぶか、`pwsh -Command "& <driver> ... -Only A,B"` で渡す。
- **時計:** 2 台の時計はずれる（S4-3b-2 では約 5 秒）。時間の判定は 1 台の時計（取得する側の driver の単調な時計）だけで行い、他方の時刻は request の対応付けにだけ使う。
- **要求の失敗のプレイし直し（S4-3b-2 の `U2`）:** 季節の待ちは Scene の stable か、記録器の `kind=Request` の `state=Failed` の行のどちらかまで読み、失敗の行を見たらそのプレイを閉じて、失敗の前後 60 秒の取得する側の `WLAN-AutoConfig`・`NetworkProfile`・`NCSI` の event log を `<プレイ名>-network-events.json` に残し、新しい cache root と次の接頭辞で同じ Editor のままプレイし直す（最大 3 回）。判定は最後のプレイで行い、それより前の失敗は event log の切断で説明できる時だけ受ける。製品に取得の自動の再試行が無いので、待っても入らない状態を待たずにプレイし直す。

### 1 台で LAN の取得の故障を当てる（S4-3b-4）

実例は [`tools/s43b4-lan-outage.ps1`](../s43b4-lan-outage.ps1)（1 台の 2 つの checkout。X が publish し、Y の窓のある Editor が case ごとに起こした loopback の模擬の server から取る）。2 台が要らないのは、実の切断も模擬の server の切断も取得口の `TransportFailure` になり、その後の分類と行は同じ code を通るからで、socket の上の振る舞いに依る主張を持たない検証に限る。

もう 1 つの実例は [`tools/s43b3-eol-fingerprint.ps1`](../s43b3-eol-fingerprint.ps1)（同じ head の 2 つの checkout で `core.autocrlf` を変え、batch の probe が書く file ごとの生の SHA-256・正規化した SHA-256・指紋の digest を比べる。Y は指紋に入り改行で bytes が変わる file を消してから取り出し直す。消さないと stat の一致する file を git が書き直さない）。2 つの Unity の batch の import を同時に走らせず、1 つずつ流す（新しい worktree の初回の import を重ねると texture の圧縮で `crnlib_malloc` が落ちた）。

- **接続を切る規則:** 模擬の server の規則 `closeBeforeHeaders` は、request を読んだ後に応答を 1 byte も送らずに接続を閉じる（記録の event は `closed`、status は 0）。他の規則（`stallBeforeHeaders`・`stallAfterBytes`・`closeAfterBytes`・`status`・`flipByteAt`・`bytesPerSecond`・`times`）と同じく、URL の接頭辞ごとに server を起こす時に決め、起動の後に書き換えない（`times` の数は server の寿命で数える）。プレイし直しは規則の無い接頭辞へ取得元を替える。
- **要求の組に故障を当てる:** 先読みは要求より先に同じ単位を取りうるので、先読みの最初の単位の最も大きい file に 1 回だけの 503 を当てて先読みを止め、「スタート」の直前の installed の一覧で、要求の単位が cache に無い事を record に残す（S4-3b-2 の `U2` と同じ手）。
- **Play を止める点:** 止まりが期限で終わる前に止めた事を確かめるため、止める直前に、その止まりの `stall-start` と同じ接頭辞・同じ client の接続に終わりの event が無い事を記録する（無ければ観測せず、前提の崩れとして残す）。停止点ごとに新しい cache root を使い、前の点の再 Play が入れた単位で後の点の故障が当たらなくなる事を避ける。
- **停止の後の収束:** 停止の操作からの Stopwatch の ms で 1 秒ごとの目標の時刻に、Unity の PID が持つ server の port への接続（`Established`・`CloseWait`・`FinWait1`・`FinWait2`）と `staging/` の一覧を取り、60 秒を超えた標本は取らない。接続の観測は一致が無い時（`ObjectNotFound`）だけを 0 件と読み、他の失敗は件数を null にして理由を残す。
- **Editor.log の時点:** Editor.log の行は時刻を持たないので、driver は Play の開始・停止の操作の直前・次の Play の開始の直前の Editor.log の byte の位置を記録し、「停止の後の行」はその位置の間で読む。行の水準は、行に続く呼び出し元の行（`UnityEngine.Debug:LogError (object)` など）で読む。
- **記録の深さ:** 基盤が `driver.jsonl` の `case-end` に写す case の body は JSON の深さで切れうる（S4-3b-4 では停止の後の接続の行が型の名前の文字列になった）。合否の値は driver が `Save-Json` で書く `evidence/<case>/<試行>/case.json` から読み、`case-end` からは最上位の `base` だけを読む。

### S4-2 の driver で前と変わる点

- `-XRoot`・`-YRoot` を渡す時は、先に `register` で登録する。省けば基盤が用意する。
- Unity の起動が書き換えた file（URP の global settings など）を driver が先に戻さなくなった。残っていれば止まるので、実行の担当が戻してから走らせる。
- 上の「基盤が守ること」の事前確認のどれかに当たる checkout では止まる。
- RunId は名前の規則と 32 文字の上限に従う。列に無い `-Only` の名前は拒む（前は何もせずに exit 0）。`-Only` を付けない同じ RunId の再実行と、同じ RunId の `-DryRun` の後の本番は拒む。
- marker の欠けや Unity の終了コードの無い step では、Y（または X）を戻さずに隔離して止まる（前は戻していた）。
- cache の root は `<Y の drive>\ovr\s42\<RunId>\cache`（前は `<drive>\s42c\<RunId>`）。片付けの case は cache の root を消し、`OSMContentDelivery.json` を書く前の状態へ戻す（前は書いたまま残した）。片付けの後に同じ run で cache を作り直すことは拒む。
- `stepPath` の指す先は run の root の `base/<case>/<試行>/runner-1/` の下（前は checkout の `TestResults/`）。X の `x1-record.json` の写しは `evidence/CopyToY/<試行>/x1-record.json`（前は run の root の直下）。

### 参照フライト（`reference-flight.ps1`）

SampleGame の決まった経路を Title から 2 周し、起動の条件と原記録（DebugStudio の telemetry・log、診断、Player なら `player.log`）を run ごとに保存する。値の計算と合否の判定はしない。

```powershell
pwsh tools/Harness/reference-flight.ps1 -Commit <SHA> -RunId <名前> -Group E
```

- `-Group`: `E` は Editor の Built Play、`P` は遊べる Player、`WE`・`WP` は同時ロードの幅を明示した Editor と測定用の Player。並びは script の `Get-FlightPlan` が正本である。
- Player は build しない。`P`・`WP` には、build 済みの folder（`-PlayerDirectory`）と、同じ content の revision で Editor の run が保存した `cell-centers.json`（`-CellCenters`）を渡す。script は revision の一致を比べないので、読む側が確かめる。
- 1 本は約 4 分半。Editor と Player の window が開き、入場の瞬間と退出の時にマウスが固定される。飛行の間は PC を操作しない。始める前に、他の Unity を全部閉じる。
- 失敗した run の所で止まる。取り直しは、同じ `-RunId` に `-Only 'P-3,P-4'` のように続きの名前を渡す。

## 観測ファイルの保存とテスト資源の寿命

`TestObservationWriter.AtomicWrite` は invocation が所有する同じflush済みtempを使う。保存先がなければMoveを一度だけ行う。既存保存先へのReplaceは、WindowsのIOExceptionでHRESULTが `0x80070020`、`0x80070021`、`0x80070497` の場合だけ再試行する。最大5 attempt、各retry前に20ms、最初のReplace開始から100ms未満で追加attemptを開始する。これは追加retryの開始期限であり、native I/O自体の終了時間の保証ではない。

tempまたは保存先が消えた場合、部分変更を示すエラー、未分類の例外、永続競合は失敗になる。delete-then-moveへの切替や成功推測はしない。publicationとtemp cleanupの両方が失敗した場合は両例外を保持する。Progress/SaveRecoveryの同期保存だけがこの処理を使い、Terminal/CreateRecoveryは追加専用のまま。元の保存障害の外部actorやHRESULTを、日本語メッセージだけから確定していない。

SampleGameのContent Directory統合fixtureは、HTTP/local installからsource disposeとserver worker終了までを一つのoperationとして登録してから開始する。TearDownはcancel、task終端の観測、delivery削除の順に進む。10秒のdeadlineで終端を確認できなければdeliveryの絶対pathを残して失敗にし、使用中の資源を強制解放・削除しない。取消要求だけを解放完了とみなさず、未消費のoperation faultとcleanup faultは保持する。独立したfixture/copy/空親のcleanupは引き続き試みる。

## Unity の run を見張る

`tools/Harness/watch-unity-run.ps1` は `tools/run-tests.ps1` を切り離して起動し、結果の XML の完成まで見張って、終わったら要約を 1 回だけ出す。run の終わりを確認の繰り返しで待たずに、この script の process の終了を 1 回待てば済む（runner そのものは変えない）。Windows・pwsh・CIM・Unity の実行環境で使う CLI で、host に固有の設定や hook は要らない。

```powershell
pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -Filter '<run-tests.ps1 の -Filter>' -OutputRoot <空の新しい directory>
```

- **待ち方:** background の実行と完了の通知は host の任意の機能で、使えれば使う。無ければ前景で待つか、同じ process を host の待機の機能で待つ。通知が来ない事を理由に新しい run を起動しない。shell の timeout や取消で呼び手が先に終わっても、切り離した runner と Unity は生き続けうる。その時は `<OutputRoot>\launcher.json`（runner の PID と状態）と `watch-summary.json` の有無を見て、CIM で当該 run の生存を確かめる。PID の記録が無い時も、起動していないと決めつけない。生存が不明なら重複起動せず、その run を待つか owner へ渡す。同じ checkout で別の run を起こしても、runner は [PC 全体の順番待ち](#unity-の-run-の順番待ちpc-全体) で前の run の後に並び、起動の時に project lock を確かめる。それでも、切り離した前の run が生きている間に同じ checkout の結果を読み違えないよう、前の run を待つか owner へ渡す。
- **対象:** 通常の run。`-Filter`・`-Platform`・`-UnityRoot`・`-UnityExe`・`-WithGraphics` は `run-tests.ps1` へそのまま渡す（省けば渡さない）。`-ObserveUnity` の run は見張りの対象にせず、従来どおり `run-tests.ps1` を直接使う。`-OutputRoot` は空か無い directory でなければならない（run の directory を 1 つに特定するため）。`-RepoRoot` を省けば script の checkout。時間の引数は既定のままでよい。`-RunnerScript`・`-UnityProcessName` は test 用の差し替え口。
- **完成の合図と停止:** 合図は `results.xml` の root（`</test-run>`）が閉じた事。完成の後 `-GraceSeconds`（120）を過ぎても runner が生きていれば、下の停止規則のとおりに止める。手順は `WatchUnityRun.psm1`。既定の 120 秒は、runner が順番待ちの slot を返す時刻（XML の完成から 120 秒）と同じ値で、変える時は両方を揃える。
  - 自分の run の Unity かを CIM で確かめる。名前、親が runner の pwsh（launcher が記録した PID と作成時刻）、argv の `-projectPath` が `<RepoRoot>\unity`・`-testResults` がその run の `results.xml` と完全に一致、作成時刻が run の開始と runner の作成より後。1 つに確かめられなければ何も止めずに exit 3。
  - CPU 時間を `-CpuSampleSeconds`（30）あけて 2 回読む。2 回目の前に PID・名前・親・作成時刻・command line を読み直し、1 回目と違えば止めずに exit 3（PID の再利用の恐れ）。
  - 止める要求を `stall-note.json` に書いてから `Invoke-CimMethod Terminate` を呼ぶ。戻り値・例外、CIM で居なくなった事（`-StopConfirmSeconds`、60）を同じ note に書き足す。戻り値が 0 でない・例外・止まった事を確かめられない時は exit 5 で、追加で何も止めない。
  - 止めた後は runner の後処理と launcher の終了を `-PostStopSeconds`（600）まで待つ。期限切れは exit 6 で、runner も launcher も止めない。`runnerExitedAfterStop` は runner の終了確認で true、期限切れで false、launcher が終了しても裏付けが無ければ null。最終の note の追記に失敗したら `postStopNoteError` に理由が残る。既に異常があればその結果を保ち、他に異常が無ければ exit 2（`post-stop-note-failed`）。
- **時間の上限:** `-MaxMinutes`（240）は停止の手順に入る前の見張りにだけ効く。数え始めは、runner が [順番待ち](#unity-の-run-の順番待ちpc-全体) で起動の許可を得た時刻（run の directory の `run-slot.json` の `launchPermittedAt`）で、待ちの時間は食わない。その記録が無い間（順番待ちの途中、記録を書かない古い checkout の runner を `-RepoRoot` で起動した時）は、見張りの開始から待ちの上限（240 分）と `-MaxMinutes` の和で打ち切る。超えたら何も止めずに exit 4。停止の手順に入った後は、`-CpuSampleSeconds`・`-StopConfirmSeconds`・`-PostStopSeconds` の分だけ上限を越えうる。見張りが runner へ渡す引数は変えない。
- **出力:** `<OutputRoot>\watch-summary.json` と、標準出力の 1 行 `WATCH_SUMMARY <JSON>`。主な欄は `watchExit`・`watchReason`・`runDirectory`・`launcherExited`・`launcherExitCode`・`launcherState`・`runnerExitCode`・`xmlComplete`・`forcedStop`（Terminate を要求した）・`stopConfirmed`・`runnerExitedAfterStop`・`stallNote`・`stepPresent`・`stepReadError`・`stepStatus`・`stepExitCode`・`counts`・`compileErrors`・`stepFailure`・`nonPassedCases`（`Passed` でない test case の結果と完全名）・`unityAtStart`（開始の時に動いていた Unity）・`slot`（runner の順番待ちの記録の要約: `outcome`・`waitedSeconds`・`acquiredAt`・`launchPermittedAt`・`releasedAt`・`releaseReason`・`slotIndex`・`maxRuns`・`editorsSeen` の件数。記録が無ければ null）。runner の標準出力・標準エラーは `<OutputRoot>\runner-stdout.txt`・`runner-stderr.txt`。
- **終了記録**　launcher は runner を起動したら `launcher.json` に `running` と PID を記録し、保存に失敗しても runner の終了を待つ。終了後に `exited` と PID と実終了コードを記録する。各状態は同じ directory の tmp に書き、Move で公開する。アクセス拒否・共有違反・ロック違反で Move が失敗した時だけ、50 ms 間隔で初回を含め 20 回まで試す。tmp は終了の証拠にしない。
- **診断**　保存を断念した時は `<OutputRoot>\launcher-error.jsonl` に UTC 時刻・状態・書込か Move か・例外の型・HRESULT・メッセージを 1 行ずつ追記する。要約の `launcherErrors` は読めた行の配列。診断の記録・読取自体が失敗し得るため、空でも成功の証拠にはならない。
- **終了コード**　0 は runner の終了を確かめ、step を読めたことを表す。test が失敗していても 0。2 は見張りの異常。起動失敗（`launcher-failed`）、終了記録の不備（`launcher-exit-unrecorded`）、step の欠落・読取失敗、停止後の note の追記失敗、script の例外が該当する。3 は停止対象の本人確認に失敗、4 は `-MaxMinutes` 超過（どちらも何も止めない）。5 は Terminate の失敗または停止未確認。6 は停止後の待ちの期限切れ。
  - runner の終了は、launcher 終了後の記録が `exited` で、正の整数 PID（監視中に固定した場合はその値）と整数の終了コードが揃えば確認できる。裏付けが無い時は `runnerExitCode` は null。`launcherExitCode` や step から補わない。
- **読み方:** 合否の正式な判定は、従来どおり step と原証拠（XML・ログ）と下の停止規則で読む。summary は入口にすぎない。`forcedStop` が真の run、終わりを確かめられない run（exit 2〜6）、summary が無いか読めない run は、step が `passed`・exit 0 でも成功証拠にしない（`forcedStop` が真の run は、[止めた run を証拠に使う条件](#止めた-run-を証拠に使う条件) を満たせば使える）。強制で止めた事は `stall-note.json` を同じ証拠に入れて示す。
- **呼び手の handle:** script は redirect なし（ShellExecute）で launcher の pwsh を起こし、launcher が runner を子として起こして、runner の標準出力・標準エラーを process の単位で file へ向ける（`run-tests.ps1` は印を `[Console]::Out` へ書くので、pwsh の中の redirect では取れない）。runner の引数は Windows の規則で quote し、空白を含む path・filter を 1 つの引数に保つ。runner と Unity は呼び手の標準出力の handle を継承しないので、exit 3 で Unity が残っても、pipe で読む呼び手にも EOF が届く。summary の `launcherPid` はこの launcher、`runnerPid` は runner の pwsh（Unity の親）。
- offline の test は `pwsh -NoProfile -File tools/Harness/tests/WatchUnityRun.Tests.ps1`。実 Unity を起こさず、停止の手順は process の読み取りと Terminate を差し替えて（identity の変化・Terminate の失敗・止まらない process）、見張りの全体は fake の runner と止まったままの子の pwsh で（自然終了・空白を含む引数・強制の停止・止めた後に終わらない runner・確かめられない子・pipe の EOF・XML の無い run・step の無い run と読めない run・空でない `-OutputRoot`・順番待ちの間の打ち切りの時刻・summary の `slot`）確かめる。 `-Filter 'watch-status-'` で状態記録の 6 件（保存の競合と再試行、起動と待機、終了判定、停止後の記録失敗）に絞れる。

## 全回帰ゲートの時間分析

全回帰の標準入口は `pwsh -NoProfile -File tools/Harness/run-regression-gate.ps1 -OutputRoot <空の証拠出力先>`。前後で Git HEAD と porcelain を観測するため、最終 head の checkout を固定し、出力先は checkout 外か ignore 済みの `TestResults/` 配下で一回専有する。watcher を描画あり・空 filter・EditMode で 1 回呼ぶ。`-UnityRoot`、`-UnityExe`、`-MaxMinutes` は指定時だけ watcher に渡す。

`WATCH_SUMMARY` と stderr は元の stream に流れ、`REGRESSION_WATCH_EXIT` に続いて `REGRESSION_TIMING` が attempt ID、観測・保存の状態と事前・事後の所要秒を示す。コマンドは watcher の実 exit で返る。ゲート通過には exit 0 に加えて、今回の step・XML・Unity の終了の確認が要る。exit 2〜6 の試行は、後から `passed` step が出てもゲート不成立。既知 stall の例外は下記と [全回帰ゲートの規則](../../.agents/skills/osm-workflow/references/flow.md#全回帰ゲート) に従う。

`regression-timing.json` の schema 1 は `seconds` に watcher、runner、slot 待ち、Unity process、前後の表示時刻差、XML root、終了確認から watcher までを秒で持つ。`outsideXmlDurationDifference` は Unity process 所要と XML root duration の差で、内訳は未知。XML の表示時刻は秒精度で、`xmlClosedTagObservedAt` は poll 時刻。assembly/fixture の wall duration と実施 leaf の合計・件数は別欄で、`timedLeafCount` で計時できた件数を確かめる。最長20 leaf は時間降順。欠測は `null` と `issues` を見る。区間の差や累積そのものから import/compile の時間、ゲートの実時間や短縮額は算出できない。

起動元で保存できた要約は、同じ bytes を UserProfile Known Folder 直下の `OneStarMaker/RegressionTiming/v1/<attemptId>.json` に残す。履歴は下のように `pending/` を除いて読む。

```powershell
$history = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'OneStarMaker/RegressionTiming/v1'
$runs = Get-ChildItem -LiteralPath $history -File -Filter '*.json' |
    ForEach-Object { Get-Content -Raw -LiteralPath $_.FullName | ConvertFrom-Json }
$runs | Where-Object { $_.head -eq $head }
$target = $runs | Where-Object { $_.attemptId -eq $attemptId }
if ($target.comparison.eligibleInOriginHistory) {
    $runs | Where-Object { $_.comparison.eligibleInOriginHistory -and
        $_.comparison.conditionSha256 -eq $target.comparison.conditionSha256 } |
        Select-Object attemptId, head, @{n='watcherSeconds'; e={$_.seconds.watcher}}
}
```

全体比較は同じ起動元の履歴内で行う。取得コピーを再集計した時の `eligibleInOriginHistory` も、起動元での候補条件を表す。条件の指紋には Unity の実ファイル版と正規化パスの識別値、描画、platform、テストと leaf 結果の集合、開始側の Library 有無、実効 MaxMinutes と slot 設定が入る。実行ファイルの内容、cache 温度と負荷は別途確認する。既知 stall は `exitClass` で別群にする。

```powershell
pwsh -NoProfile -File tools/Harness/measure-regression-gate.ps1 -OutputRoot $rawOrVerifiedFetchCopy
pwsh -NoProfile -File tools/Harness/measure-regression-gate.ps1 -RecoverLocal -OutputRoot $originalRoot -AttemptId $attemptId
```

通常の再集計は相対配置と hash を照合し、JSON を stdout に返す読み取り専用操作。`sources` のキーは原本の相対名で、値は SHA-256。watcher と runner の終了記録は `watch-summary.json` と `launcher.json` の両方で照合する。leaf は assembly と完全名の hash と出現順で原 XML に照合する。ローカル復旧は、起動元の `pending/` に開始・復帰記録が揃い、起動時の root と固定した終了証拠が一致する時だけ書き込む。事前10秒、事後30秒の期限は wrapper の待ちに適用される。期限切れでも raw に観測が揃えば再集計できる。private 側だけに揃った場合は、起動時の出力先が書き込み可能になった時点でローカル復旧できる。`pending` の未終了試行は後から XML や step が揃っても復旧の対象外。

全回帰の Evidence を保存する際は、`regression-start.json`、`regression-return.json`、要約、step、XML、log、runner stdout、slot、launcher、watch summary、停止時の note を同じ run の既存 selection に明示する。既存の stage/fetch で照合し、取得案内は UserProfile 直下の `OneStarMaker/handoff-guides/regression-timing/<attemptId>.md` に置く。保持期間は [Artifact Storage](../Artifacts/README.md#ローカル固定evidence-stage) に従う。原本が確認できない回の履歴は二次資料として扱う。

## Unity終了時の既知native stallと調査の停止規則

順番待ち（[Unity の run の順番待ち](#unity-の-run-の順番待ちpc-全体)）はこの節の規則を変えず、どの process も止めない。

Unity 6000.6.0f1で、全EditModeの957件Passed・skip0・観測complete後にnative終了処理が停滞する事象が確認されている。各失敗runの二つのdumpはregister/stackが同じままCPU時間が増加し、停止位置 `Unity.dll+0x37d50c6` は一致PDBで `_mi_page_free_collect+0xc6` に解決した。呼出経路は `_mi_auto_process_done → mi_theap_collect → mi_theap_collect_ex → _mi_page_free_collect`。対象heapの必要bytesがなく、heap破損の起因、double-free、Unity/OSMどちらの関与も未確定である。

製品・fixtureの寿命、native連携、観測/runner、Editor/Package環境を比較した限定調査では原因を確定できなかった。同じ実装・Editor・設定で行った正式再取得は、957件Passedと必須offline/auditの成功に加え、Unity/runner/Harnessの保持process handleがsignalになり、実exit0で自然終了した。native stallへの修復変更はなく、非再現を修復の因果証明とは扱わない。元の失敗run、dump、固定仕様・承認値はGit外の正規recordと原証拠に保持する。

終了ログや `GetExitCodeProcess=0` だけでは終了完了と判断しない。この事象ではexitCode0でもprocess handleが未signalだった。正常終了の確認には保持handleのsignalと実終了コードを併用する。強制終了した取得は、[止めた run を証拠に使う条件](#止めた-run-を証拠に使う条件) を満たす時だけ、判定 C の証拠と全回帰ゲートに使える。満たさない取得は成功証拠にしない。

**同じ事象の次回再開では、最初の1回だけ限定調査を行い、それ以上の原因調査を続けない。** 既存証拠との差分と同一症状かを確認し、追加取得が必要なら仮説・変更条件・観測・終了条件を先に記録して最大1回に限定する。同じ症状が続けば既知リスクとして受け入れ、追加dump、filter二分探索、無変更の全件run反復、別session/taskへの持越しで調査回数を増やさない。明示的な新しいユーザー指示なしに調査を再開しない。

この停止規則は原因調査の予算であり、raw結果の書換えや自動ゲート緩和ではない。test失敗・欠測・compile errorなど別の不成立へ受容を広げず、未終了/強制終了はそのまま記録する。timeout延長、skip、Burst無効化、無差別cache削除を修復成功にしない。実行中はunity.log等だけを観察し、progress/sidecarを開かない。人間所有processを停止せず、過去のPID用停止スクリプトを再利用しない。

停滞したprocessを止める時の事実を次に書く。上の調査の予算と、人間所有processを停止しない規則は変えない。

- **止めてよいのは、自分のrunが起動したと確かめられたUnityだけ。** PIDだけで決めない。止める前に、command lineがそのcheckoutのprojectを指すこと、作成時刻がrunの開始より後であること、PIDがそのrunのUnityか、親がそのrunの `run-tests.ps1` のpwshであることを確かめる（[検証用の checkout の操作](#検証用の-checkout-の操作実行の担当) の `release` と同じ確かめ方）。実機の検証の基盤の batch（`Invoke-ScenarioBatch`）は、driverがUnityを直接起動するので、親の条件だけを次に替える: PIDが、そのcaseの `driver.jsonl` の `batch-start` の `pid` と一致し、親がそのdriverのpwshである。作成時刻は、同じcaseの `case-start` の `utc` より後で、`batch-start` の `startedUtc` 以前である事を見る。`startedUtc` は起動の呼び出しが返った後に採る時刻で、CIMの `CreationDate` とは一致しない。`startedUtc` より後に作られたprocessは、PIDが再利用された別の物である。projectのpathの確認は同じに行う。確かめられなければ止めずにownerへ返す。
- **生存確認と停止はCIMで行う**（`Get-CimInstance Win32_Process -Filter "ProcessId=<pid>"` と `Invoke-CimMethod -MethodName Terminate`）。`Get-Process -Id` と `Stop-Process` は、生きているUnityに「見つからない」を返したことがある（2026-11-20、6000.6.9f1）ので、終了の証拠にしない。
- **`Terminate` で止めたprocessは終了コードが0になり、`run-tests.ps1` のstepが `status=passed`・exit 0になりうる**（2026-11-12、6000.6.0f1）。このstepは自然終了を証明しない。強制終了した取得であることを、止めた時刻・PID・確かめた値（command line、作成時刻、thread数、CPU時間の増加）を書いたnoteで同じ証拠に明示する。証拠に使えるかは、下の条件で決める。
- **実機の検証の基盤の batch（`Invoke-ScenarioBatch`）の Unity を外から `Terminate` で止めた時も、`driver.jsonl` の `case-end` は `status=exited`・終了コード 0・`forced` 偽と書く**（2026-12-01、6000.6.9f1、S4-3c の判定の publish の case。publish と head の書き込みの後の終了 stall）。基盤の record だけでは、外から止めた終了を自然終了と区別できない。上と同じ note を同じ run の証拠に置く。基盤が区別して記録するかは未決（program §10 の U11）。

### 止めた run を証拠に使う条件

owner が決めた（全回帰ゲートは 2026-12-09、判定 C の証拠は 2027-01-02）。次を全部満たす run は、自然終了した run と同じに読む。判定 C の限定 run、誤った実装の patch の run、実機の case、全回帰ゲートに当てる。stall を理由に取り直さず、owner に改めて承認を求めない。

- 症状が既知の終了 stall と一致する。結果の完成の後に、Unity の終了だけが進まない。
- 結果の完成の後に、上の規則のとおり自分の run の Unity だけを止めた。
- 止めた後に、起動の経路ごとの記録（下の表）がそろっている。
- 止めた事を書いた note を同じ証拠に入れた。note には、上の規則の値に加えて、止める前に完成を確かめた出力とその時刻を書く。

何を「結果の完成」と読むかと、止めた後に要る記録は、Unity を起動した経路で決まる。自分の経路の行だけを当てる。

| 起動の経路 | 結果の完成 | 止めた後に要る記録 |
|---|---|---|
| `run-tests.ps1` を直接か、見張り（`watch-unity-run.ps1`、全回帰の入口）で流した test の run | `results.xml` の root が閉じた | runner が終わり、今回の run の `step.json` が在る。見張りで流したなら、summary の `watchExit` が 0、`stopConfirmed` と `runnerExitedAfterStop` が真で、summary も同じ証拠に入れた |
| 実機の case の `Invoke-ScenarioTests` | `results.xml` の root が閉じ、計画が合否を読むと決めた出力のうち Unity が書く物が全部書けた | `driver.jsonl` のその case の `case-end` が `base=ok`。同じ case・attempt の `test-run` が `terminationConfirmed=true`・`stepIsCurrent=true` で、その `stepPath` の `step.json` が在る。`test-run` の `pid` は runner の pwsh で、止めた Unity の親と一致する |
| 実機の case の `Invoke-ScenarioBatch` | 計画が合否を読むと決めた出力のうち Unity が書く物が全部書けた | `driver.jsonl` のその case の `case-end` が `base=ok`。止めた Unity と同じ PID の `process-exit` が在る。`step.json` は作られないので求めない |

- `case-end` は隔離した case にも書かれるので、在るだけでは足りない。`process-exit` は batch の記録で、`Invoke-ScenarioTests` は書かない。
- batch の note には、Unity が終了の処理に入っていたと読んだ根拠（log の行か scenario の観測）も書く。`-NoQuit` の batch は、出力を書いた後、終了を要求する前に止まる事が在り、出力だけでは既知の終了 stall と区別できない。根拠を示せない run は使わない。
- 表に無い経路（窓のある Editor、Player など）には、この条件を当てない。

この条件は、終了の読みだけを決める。

- test の合否、件数、step の `status`・`exitCode` の条件と、実機の case の合否の条件は緩めない。結果の完成の前に止めた run と、別の理由で止めた run は使わない。
- 止めた run は、自然終了した事と、Unity が終了の時に書く file を示さない。終了そのものや、終了の時の書き込みが受け入れ条件なら、その条件の証拠には使わない。
- 判定の記録に、止めた run の名前と note の所在を書く。生の記録は書き換えない。
