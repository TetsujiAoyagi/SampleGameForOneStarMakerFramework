# Content Directory の登録の寿命の実測 — S4-4c

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。空欄を保存済み・引渡し済みと扱わない。

- type: `slice`（スパイク。[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4c。S4-4 を 3 行に分けた時の分け方は program の S4-4a の行と、S4-4a の A3 の承認（2026-11-29）による）
- status: `D`（2026-11-30、Phase D が Evidence の保存・引渡しを確かめ、判定 C と C' と外部レビューを突き合わせ、harvest した。次の commit で本書と spike の code を消す。§9）
- branch: `claude/registration-lifetime-spike`（PR の base は `develop`）
- implementation base commit: `9bb745daae5f247f83570eb6d423b1e9a50c58a8`（`develop`、2026-11-29。S4-4a の merge の後）
- implementation head commit: `d7b9dc992afe2584854f9d9328c6a2ef669add84`（2 回目の develop の merge。§6）
- A3 凍結記録: 承認者 owner（root）、2026-11-29、対象 revision 2（外部計画レビューの 2 巡目の指摘を反映した版。PR #226）。根拠: owner が Draft PR の 2 巡目のコメントを確かめた後の凍結の指示（「コメント確認して、その後で凍結しよ」）。同じ指示で D-1（目的・利用者の 2 欄の文言）を推奨案どおり承認とした。次の担当は Phase B
- risk: `high`（製品 code は変えない。program の行の指定が `high`。答えが `ContentDirectoryLayers` の巻き戻しの再試行の前提と S4-4b の登録の形を決める。Phase D まで、Editor の全ての process で読まれる `[InitializeOnLoadMethod]` を 1 つ test の asmdef に置く。§3）
- owner: root（依頼者）
- created: 2026-11-29
- expires: 2026-12-31、または Phase D で harvest・削除した時点
- harvest to: [実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)（新しい節「登録の寿命（Editor、6000.6.9f1）」、「native の登録と Play の終わり」の節の「測っていないもの」、「Domain Reload 有効の Play と登録」の最後の文、「測り直し」に harness の commit）、[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」の「測った設定」の S4-4 の文（`:165-166`）と「解除」の再試行の文（`:155-156`）、[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4c の行と S4-4b への移送。実験の code は製品に残さず git 履歴に置く（S2-1・S4-0・S4-4a と同じ）
- Phase A snapshot の取得案内・状態: 該当なし（機械向けの期待値・照合 script は無い。§5。レビューの入力は本書と base の code だけ）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の実行担当が 2026-11-30 に task `s4-4c-registration-lifetime` へ `evidence stage` した（判定 C の実行の生の結果だけ。照合 script と判定の所見は入っていない）。取得案内は既存の引渡し先 `handoff-guides`（git 管理外。task 名の folder の `judgment-c-exec.md`）にある。送信側の別 process の fetch と閲覧は確認済み、受け手（判定 C の判断担当）の session での取得と閲覧も確認済み（2026-11-30）。判定 C の判断の照合 script・合成の fixture・出力は、別の bundle として同じ task へ `evidence stage` した（ローカル固定済み（未昇格）。取得案内は同じ folder の `judgment-c-decision.md`。送信側の別 process の fetch と閲覧は確認済み。受け手は Phase D）
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。判定 C の判断担当が 2026-11-30 に task `s4-4c-registration-lifetime` へ `evidence stage` した（§7 の「判定 C の判断」の末尾に中身）。取得案内は `handoff-guides` の task 名の folder の `cprime-blind.md`（所見を含まない独立の案内）。送信側の別 process の fetch と閲覧は確認済み、受け手（C'）の session での取得確認は未了
- 引継ぎ票:
  - 次の Phase・役割: Phase D（C / C' の突合、マージ判断、Evidence の保存・引渡し確認、harvest、削除）。owner の戻りを待つ（§0 の「Phase C 系の進め方」の範囲は C' まで）。
  - 次の作業: §7 の判定 C の判断と §8 の C' を突き合わせる（どちらも GO、答えは両方の事象で A、阻害する findings なし）。マージ判断の後、review-evidence の「Phase D の保存・引渡し確認」に従って判定 C の実行・判断の evidence bundle と C' の blind bundle（いずれもローカル固定済み（未昇格））の扱いを決め、§0 の harvest to の先へ答え A を写し、実験の code（§3 の file、`.gitattributes` の 1 行（DC-2）、Spikes の folder）と本書を削除する。
  - 読む範囲: §0、§2.5、§2.7、§3、§4、§6〜§8。
  - 引き継ぐ commit: この票を含む commit（SHA は起動指示と PR の状態ブロックで渡す）。implementation head は §0 の欄の SHA で、そこから引き継ぐ commit までの差は本書だけ。C' は PR を読まないので、照合は起動指示の SHA と blind bundle の README の base / head で行う。
  - 必要な権限: Artifact Storage の通常操作（promote・fetch）、PR のマージは owner の判断。
  - 停止規則: §2.6。突合で食い違いが出たら owner に返す。
  - 引き渡さないもの: なし。
  - Phase C 系の進め方（進行役、2026-11-30）: 動作確認・発見 C・判定 C（実行担当と判断担当を別の session にする）・C' は、進行役が非対話の CLI の新しい session として順に起こす。範囲は C' までで、Phase D は owner の戻りを待つ。owner は不在で、質問・承認に答えられない。各担当は確認を求めず、§2.6 の停止規則か B・A への差し戻しの条件に当たったら、理由を自分の Phase 欄に書いて commit して終える。他の session・subagent の担当を起こさない（Phase の受け渡しは進行役が行う）。push と PR の状態ブロックの更新は進行役が行う。
    - 独立性: 動作確認・発見 C・判定 C は B と同じ model（Anthropic、Claude Opus 5.5）の新しい session で行い、各 Phase 欄の担当に「独立性制約あり（B と同じ model、owner 受容）」と書く。C' は §5 の予約の順（Codex → Grok → Anthropic の別 session）で、進行役が起動の前に使えるかを確かめて選ぶ。
    - 権限: owner は進行役への依頼で本書の §0 に従って進めることを指示した。各票の「必要な権限」の範囲（Unity の batch・窓のある Editor・driver・検証用の checkout の操作・`ScriptCompilationDuringPlay` の読み書き、判定 C の evidence bundle の Artifact Storage の通常操作）は、各担当が session ごとの許可を取り直さずに行う。範囲の外（資格情報の登録、外部への配布、製品の code・設定・asmdef の参照の変更）は行わずに止める。
    - 長い Unity の run（driver の測定、全 EditMode 回帰）は、担当が `Start-Process` で切り離して起こし、10 分以内の前景の確かめを繰り返して待つ（turn を終えると担当の session が終わるため）。終了 stall は `tools/Harness/README.md` の停止規則で止め、止めた run も XML と record が揃っていれば証拠として扱う。
    - 各 Phase の出口では、§0 の status と引継ぎ票を次の担当向けに書き換え、HANDOFF だけの記録 commit を切る（implementation head の欄は SHA のまま。B への差し戻しで code を直した時を除く）。

### 実測の方法

- base `9bb745da` の code と文書を読み、`wc -l` と `grep` で確かめた。S4-4a の harness は `git show 329a0b1c:<path>` で読んだ。Unity は起動していない。

## 1. 目的と対象外

- 目的: Editor の Play で、製品の登録の口（`ContentDirectoryLayers` と `ContentRevisionGate`）が持った Content Directory の登録を解除しないまま、(1) Domain Reload を有効にした Play に入る時の domain reload と、(2) Play の間の script の compile（Script Changes While Playing が Recompile And Continue Playing）の domain reload が起きた時に、Unity の native の登録と、OS の read lease の file handle が残るか消えるか、その後の Play で製品の登録の口が同じ directory を登録でき、解除の後に削除の lease を取れるかを、Unity 6000.6.9f1 の実測だけで確かめる。その結果から、owner と S4-4b の A1 が、今の巻き戻しの再試行（process に 1 つ、static に保留）の前提を保てるか、保てないなら何を足すかを、実装の前に決められるようにする。
- 利用者: OSMFramework の開発者（S4-4b で要求の時点の install と登録を設計する owner と、それを実装する人）。本スライスに実行時の利用者の操作は無い。
- 対象外（所有する後続は §2.7）:
  - 製品の code を変えること（巻き戻しの再試行の方式を変える、Play の入口で残った登録を掃除する、lease を session の外に持つ）。本スライスは答えを出すだけで、直すのは答えを受けた後続。
  - 製品の Play の入口、`AssetManagement`、`ContentDirectorySession` を通して登録すること。測るのは、session が失われた時に残りうる物（gate の static、OS の lease、native の登録、保留の static）を全て持つ層の口（`ContentDirectoryLayers`）までで、session の token の数え方や Play 停止の `ReleaseAll` の経路は使わない。
  - Editor の再起動（process の終わりで OS の handle と native の登録が消えるのは前提として測らない。各 round を新しい Editor の process で始めることにだけ使う）。
  - Script Changes While Playing の他の 2 値（Recompile After Finished Playing、Stop Playing And Recompile）。どちらも Play を終えてから compile するので、Play 停止の経路（製品が解除する）を通り、session が失われる経路にならない。
  - Play の間に `EditorUtility.RequestScriptReload` や `CompilationPipeline.RequestScriptCompilation` で起こす reload（実際の script の編集の compile と同じかは測らない）。
  - Player（domain reload が無い）、上書きの 2 層の登録、2 つ以上の directory、load の途中の登録、Scene の load、別の PC。
  - 製品の再試行の保留（`DeferRollback`）を、実際の解除の失敗で作ること。保留は製品の口（`DeferRollback`）を呼んで作り、native の解除を失敗させる偽物を作らない（§2.11）。
  - SampleGame の起動が Play の中の compile の reload の後も動き続けられるか（別の問い。§2.7）。
- 現況（base `9bb745da`）:

| 事実 | 出所 |
|---|---|
| 13 章の「測った設定」: native の登録は Play を終えても Unity が自分では解除せず（Domain Reload の有無によらない）、script の reload の後は一覧が 0 件。Domain Reload 有効の Play は製品が Play の終わりに解除するので次の Play で登録と read lease の取り直しが成功した。製品が解除し損ねた時に Play に入る時の reload が残りを消すか、reload の後の OS の lease の file handle、Play の間の script の compile で session が失われた後の扱いは未測定 | `unity/Assets/Docs/Architecture/13-resource-system.md:162-166` |
| 実測: Play の中で native に 2 つ登録し解除せずに Play を終えると一覧に 2 件残った（Domain Reload 無効でも有効でも）。続けて Edit mode で `EditorUtility.RequestScriptReload` を起こすと一覧は 0 件。Domain Reload 有効では domain reload は Play に入る時に起き、Play を終える時には起きなかった。残った 2 件は一覧から取った handle で解除できた | `docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md:170` |
| 実測で測っていないもの: Play に入る時の domain reload が前の Play で残った native の登録を消すか。reload で static が消えた後の OS の file handle の扱い | 同 `:172`、`:198` |
| 巻き戻しの再試行: 解除に失敗した層の列を process に 1 つ static に保留し、次の登録が native の登録の前に再試行し、失敗すれば登録を拒む。「script の reload で static が消えても、その時点で native の登録は Unity 側でも消えている（実測）ので、static のままでよい」（根拠は上の Edit mode の `RequestScriptReload` の実測だけ）。native の登録が残ったまま予約を返すと物理削除が許される（同じ file の comment） | `unity/Assets/OneStarMaker/Scripts/Runtime/BuildContent/ContentDirectoryLayers.cs:24-28`・`:81-87`・`:216-240`（276 行） |
| 層の口の signature は `Register(string target, Layer baseLayer, Layer? overlayLayer, Func<VerifiedInstalledRevision?> verifyInsideLease, out VerifiedInstalledRevision? verified)`。root を `ContentDirectoryIndex.TryCreate` で照合する（schema 1 か 2、`BuildIdentity`、`Target`、entry の完全さ） | `ContentDirectoryLayers.cs:63-91`・`:117-133`、`ContentDirectoryIndex.cs:36-62` |
| gate は process に登録を 1 件だけ static に予約し、層ごとに OS の read lease を取る。lease は `%LOCALAPPDATA%\OneStarMaker\RevisionLocks\v1\` の下の `.lock` の file を、identity と target の key、正規化した path の key の 2 つについて `FileAccess.Read`・`FileShare.Read` で開いた `FileStream`。file は無い時だけ作り、誰も消さない。削除の lease は同じ file を `FileShare.None` で開き、共有違反（`RevisionProcessLease.IsSharingViolation`。internal）なら `RevisionBusy` | `ContentRevisionGate.cs:12-15`・`:102-137`（303 行）、`RevisionProcessLease.cs:20-92`（129 行） |
| 削除の許可（`TryAcquireDelete`）は public で、gate の static（削除中、登録、読み）と OS の lease だけを見て、native の一覧は見ない。取れた lease は排他の `FileStream` と static の `Deletions` の entry を持ち、Dispose で返す | `ContentRevisionGate.cs:40-80` |
| native の口は `ContentLoadManager.RegisterContentDirectory`・`GetRootAssets`・`UnregisterContentDirectory` を呼ぶ。物の load は `Loadable.LoadAsync` を await する非同期の処理。internal で、`OneStarMaker.Tests.Editor` から呼べる（`InternalsVisibleTo`） | `UnityContentDirectoryBackend.cs:15-45`（133 行）、`Scripts/Runtime/AssemblyInfo.cs:6` |
| Play 停止は `Application.quitting` の同期の `ReleaseAll` から `CompleteContentDirectoryPlayStop` を呼び、層の解除に失敗すれば保留する | `AssetManagement.ContentDirectory.cs:58-72`、`ContentDirectorySession.cs:468-495` |
| project の Enter Play Mode は Domain Reload 無効（`m_EnterPlayModeOptionsEnabled: 1`、`m_EnterPlayModeOptions: 1`） | `unity/ProjectSettings/EditorSettings.asset:29-30` |
| 窓のある Editor の Play では、どの Scene でも SampleGame の起動（`AppInitializer` の `RuntimeInitializeOnLoadMethod` 3 つ）が走り、Play の入口（`PlayEntryInterceptor`）が `ExitingEditMode` で経路を決める。経路の既定は `Source`（Addressables の Play。directory を登録しない）で、Fast Mode でなければ揃える。明示の content の設定があれば何も書かずに通す（`ExplicitSetting`。Addressables で Fast Mode でない時は既存の build の Warning を付ける）。directory の経路では製品が gate に登録を取り、process に 1 件の予約が埋まる。入口は判定の record を `SessionState` の `OSM.PlayEntry.Record.v1` に書く | `SampleGame/DependOnAll/AppInitializer.cs:53-84`、`SampleGame/DependOnAll/Editor/Build/PlayEntryDecision.cs:18-21`・`:218-232`、`PlayEntryInterceptor.cs:130-131`、`PlayEntryRecord.cs:23` |
| S4-4a の round（batch の test の Play）でも SampleGame の起動は走ったが、round の段の Error・Exception は 0 件で、最初の登録の前の native の一覧は 0 件だった | 実測の事実 `:276-289` |
| 前例の harness（S4-4a、commit `329a0b1c`）: `Tests/Editor/Spikes/LateRegistration/LateBuilds.cs` は製品の `BuildContentRoot` を無改変で使い、`BuildPipeline.BuildContentDirectory` を直接呼ぶ。fixture の folder は marker で所有を示し、第 1 process の終わりに消す | `git show 329a0b1c:unity/Assets/OneStarMaker/Tests/Editor/Spikes/LateRegistration/LateBuilds.cs` |
| 検証の基盤: 窓のある Editor の adapter（起動、ready、送る `eval` と読む `eval`、`-QuietMs`、終了）、固定 patch の適用と復元、`run-tests.ps1` の起動、外部 root、管理する file（ignore される file に限る）は (a)（実機で通した）。読む `eval` の reload をまたぐ読み直しと Editor の再起動は (b)（offline test だけ）。送る `eval` は 1 回だけで基盤は送り直さない。tracked の file の編集の適用と復元は基盤が持ち、case の開始時の固定 patch だけで行う | `tools/Harness/README.md:141-174`、`tools/Harness/Scenario.psm1:585-600`・`:774-839`（839 行）、program §9.1 |
| `.gitignore` が `Assets/` の下で ignore するのは製品の `OsmPlaySnapshot/` だけで、spike が使える ignore された `.cs` の置き場は無い | `.gitignore` |
| 窓のある Editor の実例（S4-3a）: driver は送る `eval` で `EditorApplication.EnterPlaymode()` を呼び、`Wait-ScenarioEditor -QuietMs 45000` で `isPlaying` を待つ | `tools/s43a-local-origin.ps1:268-310`（507 行） |
| driver の構文の走査の列 | `tools/Harness/tests/ScenarioDriver.Tests.ps1:284-285`（459 行） |

  - Unity 上では何も実行していない。
- UC ごとの利用者の入力: `なし`（開発時の宣言も実行時の操作も無い）。
- 自己点検: 目的は「実装の前に決められるようにする」で、利用者の入力を求めない。本スライスが作る物は spike の harness と driver と patch だけで、Phase D に消す（§4）。

## 2. 意思決定と受け入れ境界

### 2.1 用語

- **directory D:** 第 1 process が fixture を build した 1 つの Content Directory。root は製品の `BuildContentRoot`（schema 2、`Target` は `StandaloneWindows64-Player`、`BuildIdentity` は run ごとに違う `s44c-<run id>`）で、texture の root 1 つを `Loadable` の entry に持つ。置き場は基盤の `Get-ScenarioDirectory` が返す run ごとの外部 root（path も run ごとに違う）。driver は第 1 process の record から D の path・identity・target を取り、各 round の probe に渡す（probe は D を探さない）。
- **lock の名前:** 第 1 process が、`RevisionLocks\v1` の一覧を取ってから製品の `RevisionProcessLease.AcquireRead(D の identity, target, D の path)` を 1 回取ってすぐ返し、一覧の差で決めた 2 つの file の名前。record に書く。identity も path も run ごとに違うので、差はちょうど 2 つになる。各 round はこの 2 つの名前を使い、round の開始時に 2 つの file があることを書く。lock の root の path は製品の private な literal と同じ値を spike が持つ（複製。製品の root が変われば差が 2 つにならず未判定になり、誤った答えにはならない）。
- **登録:** spike の code が、製品の `ContentDirectoryLayers.Register(target, base 層, null, () => null, out _)` を、base 層の native に新しい `UnityContentDirectoryBackend` を渡して呼ぶこと。成功すると gate の static の予約、2 つの `.lock` の read lease、native の登録が 1 組できる。
- **load:** 登録の後に、D の texture を層の native の `LoadObjectAsync` で 1 つ load し、返った token（`IBackendAsset`）と texture を probe が static に保持すること（実際の session と同じく、登録を物の load と一緒に持つ）。非同期なので独立した操作にし、probe が開始と結果の行を書き、driver は結果の行を待つ。load は Play 1 の登録の後にだけ行い、N の後には行わない（record に書く）。
- **離す:** load の token を native の `Release` で 1 回返し、texture の参照を捨てること。結果を record に書く。
- **残す:** 登録した層の列を解除しないで static に保持すること。次の 2 つを分ける。
  - **保留つきで残す**（`KeepNoReload`・主 1）: 製品の Play 停止で解除に失敗した後と同じ状態を作る。先に load の token を離し（製品の Play 停止は物を離してから層を解除する）、層の列を解除せずに `DeferRollback()` を呼ぶ。残るのは native の登録・gate の予約・OS の lease・保留の static で、token は残らない。
  - **token ごと残す**（主 2）: Play の中の compile の reload で session が失われる時と同じ状態を作る。token も層の列も離さず、保留も作らない。
  - どちらも製品の経路の完全な再現ではなく、残る物の組を同じにしただけである（record と結論に書く）。
- **解除:** 層の列の `TryUnregisterAll`（製品の解除）。Play 1 の正常の解除（`Clean`・`CompileNoKeep`）は、先に load の token を離してから解除する（13 章の正常の順）。N の登録は物を load しないので、そのまま解除する。
- **掃除:** round の終わりに、`ContentLoadManager.GetContentDirectories()` の一覧に残った handle を `UnregisterContentDirectory` で外すこと（一覧の件数と結果を record に書く）。
- **domain id:** spike の型の static の `Guid`（domain を読んだ時に作る）。値が変わったら domain reload が起きた。
- **reload の行:** spike の `[InitializeOnLoadMethod]` が、round が `SessionState` に印を置いている間だけ、domain を読んだ直後に record へ書く行（domain id、`isPlaying`、時刻）。`eval` の到達に依らずに reload を記録する。印が無ければ何もせずに戻り、本体は try/catch で包む（例外を出すと全ての Editor と回帰の log に Error が出る）。
- **heartbeat:** 印のある間、spike が `EditorApplication.update` で 2 秒ごとに record に書く行（domain id、`isPlaying`、`EditorApplication.isCompiling`、時刻）。`[InitializeOnLoadMethod]` が reload の後に張り直す。Editor の main loop が回っているかを、`eval` の到達と分けて示す。
- **log の行:** 印のある間、spike が `Application.logMessageReceivedThreaded` で受けた log を record に書く行（LogType、message の先頭 2 KB、thread の id、時刻）。`[InitializeOnLoadMethod]` が reload の後に張り直す。domain の unload から張り直しまでの穴は、基盤が保存する Editor の log（`editor-<n>.log`）で埋める。Editor の log から取るのは、Unity の reload の開始の行から spike の reload の印の行までの部分だけで、log の行と重ねて数えない（重なりと欠けの無いことは Phase B の手順 4 で確かめる）。record の file への書き込み（操作・heartbeat・log の購読の thread）は 1 つの lock で順に行い、行ごとに flush する。
- **観測点（Ox）:** spike の code が record に次を書く時点。domain id、`isPlaying`、Enter Play Mode の設定（`EditorSettings.enterPlayModeOptionsEnabled`・`enterPlayModeOptions`）、Script Changes While Playing の値、native の一覧（`ContentLoadManager.GetContentDirectories()` の取得の成否、総数、各 handle の root の `BuildIdentity`。handle ごとに **D**（root が D の物）・**非 D**（root が別の identity）・**同定不能**（`GetRootAssets` が例外か空か複数）に分け、4 つの数を書く）、gate の予約の有無と、予約がある時はその層の identity・target・path（`ContentRevisionGate` の private static を reflection で読む。読めなければ「予約あり・中身不明」と書く）、`ContentDirectoryLayers.HasPendingRollback`、2 つの `.lock` の **生の排他の open**（`FileShare.None` で開いてすぐ閉じる。結果は `開けた` / `共有違反`（製品の `IsSharingViolation`）/ その他の例外と HResult）、保持している texture の `== null`（reload の後は managed の参照が消えるので書かない）。観測点そのものも開始と結果の印を持つ。
- **次の登録（N）:** 前の登録を残した後の Play で、同じ D を同じ手順で登録すること。結果は `成功`（例外なし）/ `失敗`（例外の型、`ContentDirectoryException.Code`、message）。成功の後に native の一覧の件数を書く。
- **Oh:** N の登録を解除した後、L の前の観測点（handle の 2 つ目の時点）。
- **Og と Lg:** O7 の後に、記録だけの補助として `GC.Collect()`・`GC.WaitForPendingFinalizers()` を呼び、2 つの lock の生の open（Og）と削除の lease（Lg。取れたら直ちに Dispose）を書く。主の判定（H、L、Lpre）は全て強制の GC の前に終える。GC の前と後で結果が変わったかを別に書く。
- **削除の lease（L）:** Oh の後に製品の `ContentRevisionGate.TryAcquireDelete(D の identity, target, D の path)` を呼ぶこと。結果は `取れた`（直ちに lease を Dispose し、Dispose の成否を書く）/ `取れない`（rejection の値）。O7 は Dispose の後に観測する。物理の削除はしない。
- **事象の後の削除の lease（Lpre）:** Play 2 の O5 の直後と、Play の中の compile の round の Or の直後（どちらも N より前）に、L と同じ呼び出しを 1 回行うこと（取れたら直ちに Dispose、物理の削除はしない）。呼ぶ直前と直後の native の一覧を書く。対照でも同じ位置で呼ぶ。N の前の、gate の static が消えて次の予約がまだ無い窓で、削除が許されるかを見る。
- **事象の区間:** 主の round と対照 3 の事象の送り（主 1 と主 2 の Play 2 に入る送り、主 2 と対照 3 の trigger の送り）から、reload の後の最初の観測点の結果の印まで。
- **数える区間:** 操作（登録、離す、残す、解除、N、Lpre、L、掃除）の区間と観測点の区間（どちらも開始と結果の行の間）と、事象の区間。区間は record の中の行の順で決め、時刻では決めない。load の区間は数えず、全件を添える（事象より前の操作で、失敗すれば未判定）。
- **round:** 窓のある Editor の 1 つの process で行う、登録・事象・観測・掃除の 1 組。round の種類は 5 つ（§2.2）。
- **製品の起動:** Play に入るたびに走る、この project の Game の起動と Play の入口（今は SampleGame の物）。probe と判定は Game を知らず、Game が登録を取らなかったことはフレームワークの観測（gate の予約の有無、native の一覧の非 D）だけで確かめる。driver は環境の準備として、入口が directory を登録しない設定で Play に入る（今の SampleGame では、入口が何も書かずに Addressables の Play で通る明示の content の設定を、ignore される設定 file に基盤の `Set-ScenarioFile` で書く。S4-3a と同じ手段）。製品の起動は止めない（止める口が製品に無く、作らない）。
- **record:** round ごとに、その process の spike の code が書く JSONL の file 1 つ（外部 root の下。行ごとに flush し、書いた時刻を持つ）。開始行（先頭）と終了行がある。reload をまたいで同じ file に追記する。先頭に、Unity の版、OS の版、Active Build Target、round の種類と process の番号、run id と head、D の digest、lock の 2 つの名前と存在を書く。
- **run の元の値:** Script Changes While Playing の、run の最初の round の開始時の値。driver が読む `eval` で 1 回だけ読み、`Write-ScenarioRecord` で `driver.jsonl` に書く。

### 2.2 このスライスが答える問い

- このスライスが答える問い: 製品の登録の口が持った登録を解除しないまま、Play に入る時の domain reload、または Play の間の script の compile の domain reload が起きた時、native の登録と OS の read lease の file handle は残るか、その後の Play で製品の口が同じ directory を登録でき、解除の後に削除の lease を取れるか。
- 成果の範囲: 結論は「この PC、Unity 6000.6.9f1、Active Build Target は StandaloneWindows64 の Player、窓のある Editor、loose file、合成 fixture 1 つ、上書きの無い 1 層の登録と texture 1 つの load、Scene を load しない、製品の層の口を通した登録、`DeferRollback` で作った保留」に限る。record の先頭に書く。言えるのは「測った範囲でこう振る舞った」までで、仕組みの推測は事実と分けて書く。
- round の種類（どれも 3 つの process で 1 回ずつ。計 15 の Editor の process）:

| round | 設定 | 操作の列 |
|---|---|---|
| `Clean`（対照 1） | Domain Reload 無効（project のまま） | Edit で O0 → Play 1 に入る → O1 → 登録 → load → O2 → 離す → 解除 → O3 → Play を出る → O4 → Play 2 に入る → O5 → Lpre → N → O6 → 解除 → Oh → L → O7 → Og・Lg → Play を出る → 掃除 → **Edit で `EditorUtility.RequestScriptReload()` を送り、reload の行を待って読む** → O8 |
| `KeepNoReload`（対照 2） | Domain Reload 無効 | O0 → Play 1 → O1 → 登録 → load → O2 → **保留つきで残す**（離してから保留）→ Play を出る → O4 → Play 2 に入る → O5 → Lpre → N → O6 → 解除 → Oh → L → O7 → Og・Lg → Play を出る → 掃除 → O8 |
| `CompileNoKeep`（対照 3） | Domain Reload 無効、Script Changes While Playing を Recompile And Continue Playing（以下「0」）にする | O0 → Play 1 → O1 → 登録 → load → O2 → 離す → 解除 → O3 → Ot → **trigger を書き換えて `AssetDatabase.Refresh()`** → reload の行を待つ → Or → Lpre → Play を出る → O4 → Play 2 に入る → O5 → Lpre → N → O6 → 解除 → Oh → L → O7 → Og・Lg → Play を出る → trigger を戻して `Refresh()`、reload の行を待つ → 掃除 → O8 |
| `KeepEnterReload`（主 1） | Domain Reload 有効（固定 patch） | O0 → Play 1 に入る（ここでも reload が起きる。round の中の対照）→ O1 → 登録 → load → O2 → **保留つきで残す**（離してから保留）→ Play を出る → O4 → **Play 2 に入る**（reload）→ O5 → Lpre → N → O6 → 解除 → Oh → L → O7 → Og・Lg → Play を出る → 掃除 → O8 |
| `CompileInPlay`（主 2） | Domain Reload 無効、Script Changes While Playing を 0 にする | O0 → Play 1 → O1 → 登録 → load → O2 → **token ごと残す**（保留は作らない。session が失われる時の状態）→ Ot → **trigger を書き換えて `AssetDatabase.Refresh()`** → reload の行を待つ → Or → Lpre → Play を出る → O4 → Play 2 に入る → O5 → Lpre → N → O6 → 解除 → Oh → L → O7 → Og・Lg → Play を出る → trigger を戻して `Refresh()`、reload の行を待つ → 掃除 → O8 |

  各 round の始めに、driver は Script Changes While Playing を読み、run の元の値と違えば（前の round が戻す前に落ちた）元の値に戻して記録する。0 にする round は終わりに run の元の値へ戻して読み直す。

- どうすればこの問いに誤った答えを出せるか（C と C' はこれを探す）:
  - (a) 事象が起きていないのに「起きた後」として読む。主 1 は O4 と O5、主 2 は Ot と Or の domain id が違い、Or の `isPlaying` が真であることで確かめる。違えば未判定。
  - (b) 対照で予期しない reload が起きる（`Clean`・`KeepNoReload` の O1〜O7、`CompileNoKeep` の O1〜Ot と Or〜O7、主 1 の O1〜O4、主 2 の O1〜Ot と Or〜O7 の domain id が変わる）。未判定。
  - (c) 設定の取り違え（主 1 が Domain Reload 無効のまま、0 にする round の値が 0 でない、他の round が Domain Reload 有効）。全ての観測点に設定を書き、round の定義と違えば未判定。
  - (d) 前の round や製品の起動の登録が残った状態で測る。P0（O0 と O1 の native の一覧が 0 件、gate の予約が無い）。他の登録による汚染として未判定にするのは、(1) P0 が成り立たない、(2) どの観測点でも非 D の handle がある、(3) どの観測点でも、identity か path が D でない gate の予約がある、のどれかの時だけにする。D の予約がある、または中身を読めない予約がある時は、汚染と決めつけず観測として書く。spike が予約を持たないはずの時点（対照の決めた観測点、主 1 の O5、主 2 の Or・O4・O5、全ての round の O7）でのそれは、製品が予約を返さなかった、または reload が static を消さなかったという結果で、対照なら AC2 の不成立、主の round なら §2.5 の「残り」として答えに入れる。Game の入口の record は読まない（probe と判定は Game を知らない）。同定不能の handle は未判定にせず、R の「不明」として答えに入れる（§2.5）。1 つの process は 1 つの round だけを行う。
  - (e) 生の排他の open が read lease を見分けられない（`Clean` の O2 で 2 つの lock が `共有違反` でない、O3 で `開けた` でない、O0・O1 で `開けた` でない）。観測の方法の対照で、満たさなければ未判定。
  - (f) lock の名前を取り違える（第 1 process の差が 2 つでない、round の開始時に 2 つの file が無い）。未判定。
  - (g) 落ちた・途中で切れた record の、切れる前の行だけで肯定の答えを出す（終了行の無い record からは、§2.5 の「答えにできる失敗」の条件で否定の答えだけを出す）。
  - (h) 否定の結果を harness の失敗として未判定に落とす。N の失敗、L の取れない、Play 2 に入れない、reload の後の Editor の停止は、対照が成り立っていれば答えに入れる（§2.5）。
  - (i) harness や SampleGame の不成立を答えに入れる。Play の中の compile の reload の後に `eval` が届かない、Play 2 に入れない、Error が出る、のどれかが対照 3（同じ事象で登録を残さない）でも起きるなら、主 2 の同じ結果は登録の寿命の答えではない（未判定）。主 1 は同じ round の Play 1 に入る時の reload（O0 → O1）を対照にする。
  - (j) Unity の Error・Exception を見落とす、または登録と関係の無い Error を答えに入れる。Error・Exception は log の行（穴は Editor の log）から読み、数える区間の中の物を X に数える。事象の区間の Error は、message の先頭行ごとに件数を数え、対応する対照の事象の区間（主 1 は同じ round の Play 1 に入る送りから O1 まで、主 2 は対照 3 の 3 つの process の trigger の送りから Or まで。3 つの process の最大の件数）を超える分だけを X に数える。対照より多い分は除かない（対照に 1 件、主に 100 件なら 99 件を数える）。除いた分は添えるが、どこから出た物かを推測で決めない。数える区間の外の物は全件を時刻と一緒に添え、数えない。
  - (k) 掃除や後始末の結果を答えに混ぜる（答えは O5〜O7 と Or・Oh・Lpre までで決め、O8・Og・Lg と掃除は記録だけにする）。強制の GC で状態を変えてから主の判定を読む（Og・Lg は主の判定の後にだけ置く）。
  - (n) native の一覧に残った handle を同定できない時に「消える」と読む、または N の後の一覧に同定できない handle があるのに「成り立つ」と読む（§2.5 の R と N）。
  - (o) N の登録と解除が native の状態を変え、reload の直後の fail-open（native が残るのに削除が許される）を O7 で見落とす（Lpre を N の前に置く）。
  - (l) handle が遅れて閉じるのを「残る」と読む（H を Or・O5 と Oh の 2 時点で読む。§2.5）。
  - (m) reload を待つ失敗の分類を取り違える（§2.5 の判定の順）。

### 2.3 進める最低条件

**不変条件（起きてはいけないこと）**

| ID | 守る主張 | 主張を崩しうる経路と、探索した境界 |
|---|---|---|
| N1 | 答えは、round の定義どおりの設定と事象（事象の round だけで、決めた時点に domain reload が起き、それ以外の時点では起きない）と、事象の直前の状態（残した登録、lease、保留）が record で確かめられ、round の登録した directory と lock が第 1 process の物と同じだと照合できた実行からだけ出す | (1) patch が当たらず主 1 が Domain Reload 無効のまま（全ての観測点の設定の記録と round の照合）。(2) Script Changes While Playing の値が違い、compile が Play を止める・Play の後に回る（観測点の記録、Or の `isPlaying`）。(3) compile が起きない（trigger の書き換えが import されない、compile の error）。heartbeat の `isCompiling` と reload の行と domain id で確かめる。(4) 予期しない reload（Editor の自動 refresh、Play を出る時の reload）。domain id で確かめる。(5) 事象の前に登録・lease・保留が無くなっている（主 1 の O4、主 2 の Ot の条件。AC3・AC4）。(6) 前の run の directory を登録する（run ごとの外部 root と identity、round の開始時に D の digest を取り直して照合）。(7) lock の名前を round の差で決めると、2 つ目以降の round で差が 0 になる（名前は第 1 process で 1 回決める）。探索した境界: 13 章 `:162-166`、実測の事実 `:170-172`・`:198`、`RevisionProcessLease.cs:44-92`、project の `EditorSettings.asset`、S4-3a の driver の Play の入り方。未確認: 窓のある Editor の Play の中で trigger の書き換えと `Refresh()` が compile と reload を起こすこと（初回確認は Phase B の手順 4） |
| N2 | 答えは、round の process 自身が書いた record の生の値と、その process の Editor の log だけから出す。否定の結果と観測できなかった結果を未判定や肯定に読まず、harness・SampleGame・道具の不成立を答えに読まない | (1) Domain Reload 無効の Play で前の Play の static が残る（1 process 1 round、P0、domain id）。(2) 落ちた round の切れる前の行で肯定する（§2.5 の「答えにできる失敗」）。(3) 対照の不一致を見ずに差を帰す（AC2 を先に満たす）。(4) reload で log の購読が消える（`[InitializeOnLoadMethod]` が張り直し、穴は Editor の log）。(5) 事象の区間と観測点の Error を数えない（数える区間に入れる）。SampleGame の起動の Error を数える（対照の同じ区間の message で除く）。(6) 製品の起動が directory を登録して gate の予約を埋める（gate の予約の有無と一覧の非 D。Game の入口の record に頼らない）。(11) 強制の GC で状態を変えてから主の判定を読む（GC は O7 の後だけ）。(12) 同定できない handle を「消える」「成り立つ」に読む（R 不明、N 成り立つが帰属不明）。(13) N の前の fail-open の窓を N の後の観測だけで見落とす（Lpre と F）。(7) 観測できなかった物を「消える」「取れた」に数える（操作の失敗か切れ目の後の物は「観測できなかった」と書く）。(8) reload の後に `eval` が届かない時の取り違え（heartbeat、対照 3、`Clean` の O8）。(9) handle が遅れて閉じる時の取り違え（H の 2 時点）。(10) 未判定の record を撃ち直して良い結果を選ぶ（§2.5 の取り直しの規則）。探索した境界: S4-4a・S4-0 の判定の語と「誤った答えの出し方」の一覧、基盤の `Read-ScenarioEditor` の読み直しの規則。未確認: `[InitializeOnLoadMethod]` が test の asmdef から reload の行・heartbeat・log の行を書けること（Phase B の手順 4） |
| N3 | Phase B の commit が変える file は §3 の file と本書・program だけで、製品の code・設定・tracked の asset を変えず、実験の asset・設定・process を repo と PC に残さない | (1) fixture の folder（`Assets/` の下）と `.meta` の残り（marker で所有を示し、第 1 process の終わりに消す）。(2) Domain Reload の設定（固定 patch で当て、基盤が戻す）。(3) trigger の script の書き換えの戻し忘れ（round が元の bytes に戻し、基盤の case の後の `git status` で確かめる。戻らなければ基盤が隔離し、§5 の回復の手順で戻す）。(4) Script Changes While Playing（user の `EditorPrefs`。run の元の値を `driver.jsonl` に 1 つ持ち、各 round の始めと終わりにその値へ戻して読み直す。落ちた round の後でも次の round の始めに戻る。run が途中で止まった時は §5 の手順で戻す）。(5) Unity の process の残り（基盤の台帳と終了の確認）。(6) Play の入口の明示の設定（ignore される file。基盤の `Set-ScenarioFile` が書き、run の終わりの `Reset-ScenarioFiles` で戻す）。入口が Fast Mode を揃えて tracked の Addressables の設定を書く（明示の設定で何も書かずに通し、基盤の `git status` で確かめる）。(7) `[InitializeOnLoadMethod]` と heartbeat が spike の外の Editor で動く（`SessionState` の印が無ければ何もしない。印は Editor の process の寿命で消える）。範囲: git が追跡する file、fixture の folder、user の `EditorPrefs` の 1 つの値、外部 root の外。`RevisionLocks` の `.lock` の file（run ごとに 2 つ）は製品も消さない物なので残し、record に名前を書く。外部 root は基盤の規則のまま残す（証拠の一部） |

**成立条件（起きなければならないこと）**

| ID | 条件 |
|---|---|
| E1 | 準備: D を build でき、build の設定と出力の棚卸し（名前・size・sha256）と digest、root の `BuildIdentity`・`Target`・entry、`TryCreate` の結果、lock の 2 つの名前が record にある |
| E2 | 基準: `Clean`・`KeepNoReload`・`CompileNoKeep` の round が 3 つの process ずつ record にあり、対照が成り立つ（AC2） |
| E3 | 答え: `KeepEnterReload`・`CompileInPlay` の round が 3 つの process ずつ record にあり（終了行まで、または「答えにできる失敗」の条件を満たす所まで）、§2.5 のスパイクの答えが事象ごとに一意に読める |

### 2.4 受け入れ条件

- **AC1（E1・N1）準備:** 第 1 process（`LifetimeBuilds.FirstProcess`）が、fixture を marker 付きの folder に作り、D を run ごとの外部 root に build し、出力の棚卸しと digest、root の `BuildIdentity`・`Target`・schema・entry を record に書く。root が `ContentDirectoryIndex.TryCreate` を通ることを、その process の中で製品の関数を呼んで確かめて書く（通らなければ未判定で B へ戻す）。lock の名前を §2.1 のとおりに決めて書く（差が 2 つでなければ未判定）。終わりに fixture の folder を消し、process の後の `git status --porcelain` が process の前と同じ。folder を消せなかった時は record にその行を書いて test を失敗にし、基盤の隔離で後続の round を走らせない。検証: record の `build` の行と、基盤の `before.*`・`after.*` の原出力。
- **AC2（E2・N1・N2）対照:** `Clean`・`KeepNoReload`・`CompileNoKeep` の 3 つの process の全てで、終了行があり、操作が全て成功し、数える区間の中の Error・Exception が 0 件（`CompileNoKeep` の事象の区間の物は除外の基準になるので数えず、全件を記録する）で、§2.2 の (b)〜(f) に当たらず、次を満たす。
  - 以下の「一覧が 0 件」は一覧の取得が成功して総数が 0、「一覧が 1 件（D）」は総数 1・D 1・非 D 0・同定不能 0 を言う。
  - `Clean`: O0・O1 で一覧が 0 件・2 つの lock が `開けた`、O2 で一覧が 1 件（D）・2 つの lock が `共有違反`、離すが成功、O3 で一覧が 0 件・lock が `開けた`、O4・O5 で一覧が 0 件、Lpre が `取れた`、N が `成功` で O6 の一覧が 1 件（D）、Oh で lock が `開けた`、L が `取れた` で Dispose が成功、O7 で一覧が 0 件・lock が `開けた`、O8 の前に reload の行があり O8 の domain id が O7 と違い、O8 が `eval` で読めた。
  - `KeepNoReload`: 離すが成功、O4 と O5 で一覧が 1 件（D）・2 つの lock が `共有違反`・`HasPendingRollback` が真・gate の予約あり、Lpre が `取れない`（gate の予約による rejection。L が登録の残りを見分けられることの対照）、N が `成功`（保留の再試行が前の登録を外してから登録する）で O6 の一覧が 1 件（D）・`HasPendingRollback` が偽、Oh で lock が `開けた`、L が `取れた`、O7 で一覧が 0 件・lock が `開けた`。
  - `CompileNoKeep`: 離すが成功、Ot で一覧が 0 件・lock が `開けた`、trigger の後に heartbeat の `isCompiling` が真になり、reload の行があり（`isPlaying` が真）、Or の domain id が Ot と違い、Or が `eval` で読めて `isPlaying` が真、Or で一覧が 0 件・lock が `開けた`、Or の後の Lpre が `取れた`、Play 2 に入れた、O5 の後の Lpre が `取れた`、N が `成功` で O6 の一覧が 1 件（D）、Oh で lock が `開けた`、L が `取れた`、O7 で一覧が 0 件。
  - process の間で観測の行が一致する。比べるのは、各観測点の一覧の 4 つの数、lock の結果、Lpre・L の結果、`HasPendingRollback`、gate の予約の有無、操作の成否と結果の値、domain id が変わった観測点の位置、数えた Error の件数。domain id の値、時刻、pid、lock の名前、heartbeat と log の行の数、Og・Lg は比べない。合格の例: 3 つの process で上の値が同じで Guid だけが違う。不合格の例: 1 つの process だけ `KeepNoReload` の O4 の一覧が 0 件。
  - 検証: record の観測の行と log の行、Editor の log。不合格の例: `Clean` の O2 で lock が `開けた` → 生の open が read lease を見分けられない → 未判定（B が観測の方法を確かめる）。
- **AC3（E3・N1・N2）主 1:** `KeepEnterReload` の 3 つの process の全てで、次の事象の前の条件を満たし、record に次の値がある。または、§2.5 の「答えにできる失敗」の条件を満たす所まである。
  - 事象の前の条件（満たさなければその record は未判定）: O0 と O1 の domain id が違い（Play 1 に入る時の reload）、O1 が `eval` で読めた。離すが成功し、O2 と O4 の domain id が同じで、O4 で一覧が 1 件（D）・2 つの lock が `共有違反`・`HasPendingRollback` が真・gate の予約あり。
  - 値: Play 2 に入る時の reload の行、O5（domain id、一覧の 4 つの数と root、2 つの lock、`HasPendingRollback`、gate の予約の有無）、Lpre の結果と直前・直後の一覧、N の結果と O6 の一覧、解除の結果、Oh、L の結果と Dispose、O7（一覧の 4 つの数と root を L の読みに添える）、Og・Lg、掃除で外した handle の数、数える区間ごとの Error・Exception と除いた物、heartbeat。
  - 検証: record と Editor の log。合格の例: O5 で一覧が 0 件・lock が `開けた`・予約なし・保留なし、Lpre が `取れた`、N が `成功` で O6 が 1 件（D）、Oh で lock が `開けた`、L が `取れた`、O7 で一覧が 0 件（答え A と読める。fail-open の印は付かない。O5 に D が残らないので）。別の合格の例: O5 で一覧が 1 件（D）、Lpre が `取れた` → 答えは B 以下で、fail-open の印が付く。不合格の例: O4 と O5 の domain id が同じ → Play 2 の入口で reload が起きていない → その record は未判定。
- **AC4（E3・N1・N2）主 2:** `CompileInPlay` の 3 つの process の全てで、次の事象の前の条件を満たし、record に次の値がある。または「答えにできる失敗」の条件を満たす所まである。
  - 事象の前の条件: O2 と Ot の domain id が同じで、Ot で一覧が 1 件（D）・2 つの lock が `共有違反`・`HasPendingRollback` が偽・gate の予約あり・保持した texture が `!= null`、設定が 0。
  - 値: trigger の書き換えと `Refresh()` の送り、heartbeat の `isCompiling`、reload の行（`isPlaying`）、Or（AC3 の O5 と同じ項目）、Or の後の Lpre、O4（一覧の 4 つの数も R に添える）、O5、O5 の後の Lpre、N の結果と O6、解除、Oh、L と Dispose、O7、Og・Lg、trigger の戻しと reload の行、掃除、O8、設定を戻した後の値、数える区間ごとの Error・Exception と除いた物。
  - 検証: record と Editor の log。不合格の例: reload の行の `isPlaying` が偽（compile が Play を止めた）→ 設定の取り違えなので未判定（Script Changes While Playing の値を確かめる）。
- **AC5（N1・N2）Play の条件:** 全ての round の record の先頭に、Unity の版、OS の版、Active Build Target が StandaloneWindows64 の Player、round の種類、run id と head が第 1 process と同じ、round の開始時に取り直した D の digest が第 1 process の値と同じ、lock の 2 つの名前の file がある、が書かれ、O0 と O1 が P0 を満たす。どれかが違う record は未判定。検証: record の先頭と O0・O1。
- **AC6（N3）残さない:** Phase B の commit が変える file が §3 の file と本書・program の §8・§9.1 だけである（`git diff --stat <implementation base> <implementation head>`。Phase A の commit が変えた本書と program は除いて読む）。測定の run の全ての case で、基盤の `after.*` の `git status --porcelain` が空で、基盤の台帳に終了を確かめていない Unity の process が無く、0 にした round の record の戻した後の値と、run の終わりの値が、`driver.jsonl` の run の元の値と同じ。検証: `git diff --stat`、run の root の原出力、record。不合格の例: `ProjectSettings/EditorSettings.asset` が case の後の `git status` に出る。
- **AC7（N3）基盤の境界:** driver（`tools/s44c-registration-lifetime.ps1`）が `Scenario.psm1` だけを import し、`ScenarioDriver.Tests.ps1` の走査の列に足して `Get-DriverScanFindings` が 0 件、`-DryRun` が Unity を起動せずに case の列（`Build`、15 の round）を順に通す。基盤を変えた時は、変えた操作の offline test がその file にある（§2.9）。tracked の trigger の書き換えと戻しを probe が持つことは、基盤の「編集の適用と復元」の例外として §2.9 に書いた範囲に限る。検証: `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1` の結果。
- **AC8（全体）全 EditMode 回帰:** GO 候補 head で `pwsh tools/run-tests.ps1` の XML の failed 0 と root result `Passed`。原則は (1) の受容も使わずに failed 0 である。(1) に当たる failure だけは数えない。(1) に当たるのは、`<failure><message>` が `Directory.Move`・`Access to the path`・`is denied` の 3 つを全て含み、かつ stack trace か message の path が content build の staging（coordinator の staging → final の移動）を指し、かつその test が本スライスの差分の file に無い物だけで、test の名前・message・stack trace を判定の記録に挙げる（文字列の一致だけで除かない）。(1) を除いて failed が 1 件でもあれば不合格で、その時 root result は見ない。failed が全て (1) に当たる時は、root result が `Failed` でも合格と読む（その時の root result と除いた failure を記録する）。XML と `step.json` は証拠に残す。既知の受容（最初から書く）: (1) content build の staging の `Directory.Move` の access denied、(2) `-nographics` の VFX の Inconclusive で `step.json` が `failed` になること、(3) XML の完成の後の Unity の終了 stall（`tools/Harness/README.md` の停止規則）。spike の `[Explicit]` の test は回帰に入らない。spike の `[InitializeOnLoadMethod]` は回帰の process でも読まれ、印が無いので何もしない（回帰の log に spike の Error が無いことを確かめる）。

### 2.5 各問の答え、スパイクの答え、判定定義

- **各問の答え（主の round の観測から機械的に決める。事象ごとに付ける。「reload の後」は主 1 は O5、主 2 は Or）:**
  - **R 登録の残り:** **消える**（reload の後の一覧の取得が成功し、総数が 0）/ **残る**（D が 1 件以上）/ **不明**（総数が 1 以上で D が 0 件で同定不能がある、または一覧の取得が失敗した。Unity の挙動として同定できないのか、harness の誤りかを B が確かめて書く）。非 D は §2.2 の (d) で未判定。主 2 は O4 の 4 つの数も添える。
  - **H handle の残り（生の排他の open の結果。handle を持つ process は特定しない）:** **閉じる**（reload の後と Oh で 2 つの lock が両方 `開けた`）/ **遅れて閉じる**（reload の後にどちらかが `共有違反`、Oh で両方 `開けた`）/ **Oh まで開けない**（Oh でどちらかが `共有違反`）/ **不明**（その他の例外。HResult を添える）。Og と、GC の前後で変わったかは添える。「Oh まで開けない」は、その時点まで開けなかったことだけを言い、Editor を閉じるまで開かないことは言わない。
  - **N 次の登録:** **成り立つ**（`成功` で O6 の一覧の取得が成功し、総数 1・D 1・同定不能 0）/ **重なる**（`成功` で D が 2 件以上）/ **成り立つが帰属不明**（`成功` で D が 1 件以下で同定不能がある）/ **成功だが確認できない**（`成功` で O6 の一覧の取得が失敗）/ **成功だが登録が無い**（`成功` で O6 の一覧の取得が成功し総数 0）/ **拒まれる**（`失敗`。例外の型と code）。この 6 つで N の全ての結果を分ける。
  - **Lpre 事象の後の削除の lease:** **取れる** / **取れない**（rejection の値）。直前・直後の一覧の 4 つの数を添える。
  - **L 削除の lease:** **取れる** / **取れない**（rejection の値。N が拒まれた時は、解除せずに L を呼んだ結果を書く）。O7 の一覧の 4 つの数と root を必ず添える。
  - **F fail-open の印（A・B・C とは別に付ける）:** 主の round のどの観測の境界でも、native の一覧に D か同定不能の handle がある時に、Lpre か L が `取れた`。D の handle がある時は **F（確証）**、同定不能の handle だけの時は **F（疑い）** と分けて付け、どの境界かと一覧を添える。
  - **X 数えた Error・Exception:** 主の round の O0 から O7 までの数える区間の中の、log の行（穴は Editor の log）の Error・Exception の件数。事象の区間の物は §2.2 の (j) の規則で除いた後の件数。除いた物、数える区間の外の物、Warning は全件を添える。
- **スパイクの答え（事象ごとに主の round の 3 つの process から決め、process ごとに答えが違う時は最も悪い物を採る。良い順に A → B → C。全体の答えは 2 つの事象の悪い方。事象ごとの答えも必ず添える）:**
  - **A. reload が全て消す:** 3 つの process の全てで、次を全て満たす。操作の失敗が無い。X が 0 件。reload の後で N より前の全ての観測の境界（主 1 は O5、主 2 は Or・O4・O5）で、一覧の取得が成功し総数が 0、gate の予約が無く `HasPendingRollback` が偽。その境界の全ての Lpre が `取れた` で Dispose が成功。H 閉じる。N 成り立つ。L 取れる。O7 で一覧の取得が成功し総数が 0、gate の予約が無く、2 つの lock が `開けた`。F が付かない（A の条件からそうなる。判定 C は A と F が同時に出ないことを照合で確かめる）。
  - **B. 次の登録は成り立つが残りがある:** 未判定と C に当たらず、全ての process で Play 2 に入れ、N が「成り立つ」「重なる」「成り立つが帰属不明」「成功だが確認できない」のどれかで、N の解除が成功したが、A の条件を 1 つでも満たさない。当たった条件を全て書く（例: どれかの境界の R 残る・不明、予約や保留が残る、Lpre 取れない、H 遅れて閉じる・Oh まで開けない・不明、N 重なる・帰属不明・確認できない、L 取れない、O7 の一覧の取得の失敗・残った handle・予約・開けない lock、X が 1 件以上）。B は列挙の漏れの受け皿で、A の条件から外れた物は全てここに入る。
  - **C. 次の登録が成り立たない:** 次のどれかが 1 つの process にでもある時だけである: N 拒まれる、N 成功だが登録が無い、N の解除の失敗、Play 2 に入れない、「答えにできる失敗」。分類の漏れを C にしない。どの process のどの問・どの操作がどう外れたかと、その log を添える。
  - **F の扱い:** F は答えの番号を変えない。A は N より前の全ての境界の総数 0 と O7 の総数 0 を要るので、A に F は付かない。F が 1 つの process にでも付けば、確証と疑いを分けて結論の先頭に書き、S4-4b の前に安全性の手当てを owner が裁定することを推奨として添える（疑いは因果を断定しない）。
  - **印「process の間で観測が違う」:** 主の round で、同じ round の 3 つの process の観測の行（R・H・N・Lpre・L・F・X、操作の成否、domain id が変わった観測点の位置）が一致しない時、答えがどれでも付け、違った観測ごとに 3 つの値を並べる。比べない値は AC2 と同じ。
- **判定定義（合否は「答えが証拠付きで出たか」で決め、答えの向きは合否に使わない）:**
  - **判定の順:** record ごとに、(1) 未判定の条件を先に評価し、(2) 当たらなければ「答えにできる失敗」を評価し、(3) どちらにも当たらなければ各問を読む。
  - **未判定（結論を出さない）:** D を build できない。root が `TryCreate` を通らない。lock の名前の差が 2 つでない。round の開始時の digest が第 1 process と違う、または lock の file が無い。record の先頭が AC5 を満たさない。開始行の無い record がある。対照（AC2）が成り立たない。§2.2 の (a)〜(d) に当たる。主の round の事象の前の条件（AC3・AC4）を満たさない、または事象の送りより前の操作（load を含む）が失敗した。**reload を待つ期限が切れ、heartbeat が続いていて、期限の間に `isCompiling` が一度も真にならず domain id も変わらなかった**（事象が起きない）。**heartbeat が続いているのに `eval` が期限まで届かない**（道具の問題。Editor の main loop は回っている）。主の round で操作の失敗も無いのに終了行が無く、「答えにできる失敗」の条件を満たさない。harness・fixture・環境の問題は B へ戻し、Unity の挙動が定義した語で読めない時は Phase A へ戻す。
  - **答えにできる失敗:** 主の round で、(A) 事象の送りかそれより後の操作（Play 2 に入る、Lpre、N、解除、L。Lpre と L の「取れない」は失敗ではなく値）の失敗が record にある、(B) 事象の送りの後に compile か reload が始まった証拠（`isCompiling` が真の heartbeat か reload の行）があり、その後に heartbeat が 60 秒以上止まった（落ちた・終わらない）、のどちらかが起きた時、次が全て成り立てば答え C（Play 2 に入れない / 登録できない / 解除できない / 落ちた / 終わらない）で、未判定ではない。条件: (1) その record に先頭、成り立った P0、最初の登録の成功の行と、事象の前の条件を満たす観測点がある。(2) 対照（AC2）が成り立っている。(3) 同じ結果が、対応する対照（主 1 は同じ round の Play 1 に入る時の reload、主 2 は対照 3）では起きていない。対照でも起きていれば未判定。失敗した操作の行、その段の log、最後の heartbeat、最後の行を添える。ただし、事象の後の L の呼び出しだけが例外で終わり他が成り立つ時は答え B（L 取れない）とする。
  - **取り直し:** 未判定の record が 1 つでもあれば、B が原因を確かめて直した後に、新しい run id で全ての round（Build を含む）を取り直す。前の run の record は全て evidence に残し、判定の記録に挙げる。未判定の round だけを撃ち直して結果を選ばない。
  - **GO（答えが出た）:** 未判定に当たらず、record から事象ごとのスパイクの答え（A / B / C）が一意に読める。読めた R・H・N・Lpre・L・F・X を全て書く。操作の失敗か record の切れ目の後で観測できなかった物は「観測できなかった（どの操作の後か）」と書く。
  - CONDITIONAL ACCEPT と NO-GO は使わない。答え C は GO の一形である。
  - **process の終わり方と判定は別である。** round の case の合否（基盤の `case-end`）は harness の成立（開始行と終了行の記録、後始末、設定の戻し）だけを意味し、答えの向きは見ない。終了行の後の Editor の終わり方（終了 code、終わらない）は答えにも基準にも使わず、記録して添える。
- **後続への写し（判定ではない。結論に添えて owner へ渡す。当たった行を全て書く）:**

| 答え・観測 | 後続 |
|---|---|
| 両方の事象で A | `ContentDirectoryLayers` の「static のままでよい」の前提は、2 つの事象にも当たる。巻き戻しの再試行の方式は変えない。S4-4b は、足した層の lease を Play の終わりまで保持する形（S4-4a の答え 2 の写し）で、reload の後の残りを考えなくてよい。13 章の「測っておらず S4-4」の文を、測った範囲で置き換える（harvest） |
| B で R 残る（N は成り立つ） | reload の後に native の登録が残っても、次の登録は通る（同じ path の登録が 2 つになりうる）。残った登録は誰も外さない。Play の入口の登録の前に、一覧に残った handle を外す処理を足すか（S4-4a の答え 2 のとおり、外すのは物を全て離した後に限る）を、S4-4b の A1 か、S4-4b の前に置く製品の行で決める（owner へ返す） |
| F（確証: native に D が残るのに Lpre か L が取れた。疑い: 同定不能の handle だけが残るのに取れた） | gate は native の登録の残る revision の削除を許す（`TryAcquireDelete` は native の一覧を見ず、reload が gate の static を消す）。`ContentDirectoryLayers.cs:83` の comment が防ぎたい「native の登録が残ったまま物理削除を許す」状態が、reload の後に起きる。S4-4b より前に、cache の掃除と install の置き換えの前に native の一覧を見る仕組みを製品に足すかを owner が裁定する（推奨。fail-open なので優先は高い）。境界が Lpre（N の前）だけなら、N の後の O7 では見えない窓であることも添える。疑いの時は「同定できない handle が残ったまま削除が許された」とだけ書き、D の残りとは書かない（harvest も分ける） |
| B で H Oh まで開けない、L 取れない | reload の後、Oh の時点まで lock を排他で開けず、削除も拒まれた（fail-closed の向きで、壊れはしない）。どの process の handle か、いつまで続くかは測っていない（Og・Lg の GC の後の結果を添える）。cache の掃除（S4-3c の後続）と S4-4b の install の置き換えは、reload の後しばらく削除が拒まれうる前提に立つか、lease を reload の前に閉じる仕組み（`AssemblyReloadEvents.beforeAssemblyReload` 等）を製品に足すかを決める（owner へ返す） |
| B で H 遅れて閉じる（L 取れる） | reload の直後は lock を排他で開けず、Oh では開けた（仕組みは推測で、事実と分けて書く）。reload の直後に削除を試みる経路が拒まれうるだけで、時間が経てば取れる。製品は今の fail-closed の再試行で足りるかを後続が確かめる |
| B で R 不明、N 成り立つが帰属不明 | reload の後の native の一覧に、root を読めない handle がある。それが D の残りかは言えない。Play の入口で一覧を見る仕組みを足す時の前提（handle の root を読めるか）として、S4-4b へ渡す |
| B で N 成功だが確認できない、O7 の一覧の取得の失敗 | reload の後の Play で native の一覧を読めない時がある。登録の成立や残りの確認に一覧を使う手当て（Play の入口の掃除、削除の前の確認）の前提が崩れるので、S4-4b へ渡す |
| C で N 成功だが登録が無い | 製品の登録の口は例外なしに返ったが、native の一覧に登録が無い。製品の口の成功を登録の成立の証拠にできないので、S4-4b の前に owner が裁定する |
| B で O7 に D の予約が残る | 製品の解除が gate の予約を返さなかった（または reload が static を消さなかった）。巻き戻しの再試行の前提に関わるので、再試行の方式の見直しへ渡す |
| B で N 重なる | 同じ directory の native の登録が 2 つになる。S4-4b は、Play の入口で一覧を見て、残りがあれば登録を拒むか外すかを決める（owner へ返す） |
| C | 製品の巻き戻しの再試行（static の保留）は、これらの事象の後の登録を守れない。S4-4b の A1 の前に、Play の入口で残りを掃除するか、Editor の再起動を求める製品の行を置くかを owner が決める。13 章に、この事象の後の登録が成り立たないことを書く（harvest） |
| 主 1 と主 2 で答えが違う | 事象ごとに上の行を当てる。製品の手当ても事象ごとに要否が分かれる |
| 印「process の間で観測が違う」 | 後続を自動では始めない。揺れた観測と常に同じだった観測を添えて owner へ返す |
| 未判定（対照が成り立たない） | 事象に固有でない問題である。harness の誤りでないことを B が確かめた上で Phase A へ戻し、owner へ返す |

### 2.6 停止規則、例外承認、決定記録

- 停止規則: 進める最低条件（N1〜N3、E1〜E3、AC1〜AC8）を満たし、問いに致命的な反証がなければ GO で終了する。最低条件未達（未判定を含む）のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

### 2.7 ここでは答えない問いと所有する後続

program §8 の S4-4c の行の項目と、S4-4a の HANDOFF が S4-4c へ送った項目の振り分け。中身は元の箇所を正とする。

| 入力 | 行き先 |
|---|---|
| 製品が解除し損ねた native の登録を Play に入る時の reload が消すか、reload の後の OS の lease の file handle、Play の間の script の compile で session が失われた後の扱い（S3-2・S3-4b から） | **S4-4c（本書）** |
| 消さないと分かった時の、巻き戻しの再試行の方式（`ContentDirectoryLayers` の process に 1 つの再試行）の決め直しと、製品の手当て（Play の入口の掃除、lease を reload の前に閉じる、削除の許可が native の一覧を見る等） | 本書の答えを受けて owner が決める（§2.5 の表）。既定の行き先は S4-4b の A1。S4-4b より前に置くかは owner |
| 要求の時点の install と登録、初回要求の install の合流・cancel・進捗・timeout、要求をまたぐ pin と revision の一貫、`IContentProvider.Id` / `SourceKind` の getter、片方の directory の file が disk から消えた時の読み先、load の途中の登録 | S4-4b |
| 実際の session（`ContentDirectorySession`・`AssetManagement`）と製品の Play の入口を通した、reload の後の Play の起動（SampleGame の実データ） | S4-4b（製品の口の確認。本書の答えが A でない時は、手当ての行が確かめる） |
| 上書きの 2 層の登録、Scene を load した登録、2 つ以上の directory での登録の寿命 | 所有なし（要る時に owner が行を置く。本書の答えを「全ての登録の形で同じ」へ広げない） |
| SampleGame の起動（`AppInitializer` と常駐の物）が、Play の中の compile の reload の後も動き続けられるか | 所有なし（登録の寿命と別の問い。本書は対照 3 の観測と、数える区間の外の Error を添えるだけ） |
| Script Changes While Playing の他の 2 値、`RequestScriptReload`・`RequestScriptCompilation` による Play の中の reload | 所有なし（どちらも session が失われる経路にならないか、実際の compile と同じかが分からない。§1 の対象外） |
| 遊べる Player の起動の観測が domain reload と Editor の再起動をまたいで `last-attempt.json` を読み直すこと（§10 の U11 の (k)） | 所有なし（U11 のまま。program §9.1 の S4-4c の行がこれを括弧で挙げていたが、本書の問いと別の製品の経路なので取り込まない） |
| UICommon と map を content から読んだ後の起動の失敗で、後始末の close が生きている token のために失敗する境界（S4-1a の (5)） | S4-4b の入力のまま。本書の答えを「同じ process の中で登録を解いて再試行できる」ことへ広げない |

### 2.8 スライス分割の判断（A1 の終わり）

- 契機 2（独立して失敗しうる未知が複数）: 2 つの事象（Play に入る時の reload、Play の間の compile）は、片方が成り立たなくてももう片方の答えは変わらない。分けない。理由: harness・fixture・観測点・対照 1 と 2 が同じで、round を分けて持つので、片方の事象の harness の不成立は、その事象の round の未判定にとどまる。分けると対照と基盤の確認を 2 回行う。答えは事象ごとに出す（§2.5）。ただし GO は両方の事象の答えを要る（問いが両方を含む）。
- 契機 1（独立した変更理由の混在）: なし（製品 code を変えない）。
- 契機 3（別の問いの判定に使う受け入れ条件）: なし。対照 3 と `Clean` の O8 は、主 2 の結果を登録の寿命に帰すための基準で、SampleGame が reload に耐えるかという別の問いの判定には使わない（対照 3 が成り立たなければ未判定で、その問いに答えない）。
- 結論: 分けない。

### 2.9 他の行との境界と前提

- **前提にする他の行の契約:** なし。本書は製品の Play の入口・取得・install を使わず、S4-3b〜d の merge に依らない。
- **Phase B が変える file:** §3 の file だけ。製品の code は 0 件。他の行と共有する file は `tools/Harness/tests/ScenarioDriver.Tests.ps1`（走査の列に本書の driver を足すことと、`-DryRun` の case の順を確かめる test 1 つ）。S4-3b〜d も同じ列に足しうるので、後の merge の側が列を合わせる。
- **基盤（§9.1）:** 使うのは (a) の操作（checkout の用意と事前確認、固定 patch の適用と復元、`run-tests.ps1` の起動、窓のある Editor の起動・送る `eval`・読む `eval`・`-QuietMs` の待ち・終了、管理する file、run ごとの外部 root、証拠の退避、停止規則）と、(b) の拡張点のうち「読む `eval` の reload をまたぐ読み直し」の実の使い方（主 1 の Play 1、`Clean` の O8、対照 3、主 2）。driver は reload の分類（§2.5）のために外部 root の record の file を読む（git・process・削除・Editor の接続に当たらない）。program の表が S4-4c に挙げていた「Editor の再起動」と「OS の handle の外からの観測」は使わない（再起動は round ごとに新しい process を起こすことで足り（(a) の起動と終了）、handle は Editor の中の生の open で観測する。OS の共有の規則は handle ごとで process に依らないので、外から開いても答えが増えない）。「Play 中の操作」は (a) の送る `eval` で足りる。読み直しが実機で足りない時は、境界の規則（program §9.1）に従い本書の中で基盤を直して offline test を付け、§3 と §9.1 の表を直す（B 適応。§4 の差し戻しの条件に当たらない）。program §9.1 の利用者表の S4-4c の行は、A3 の統合案で上のとおり直した。
- **基盤の境界の例外（tracked の trigger の書き換え）:** 基盤は tracked の file の編集を case の開始時の固定 patch でだけ当てて戻す。Play の途中で compile を起こす編集は、case の開始時には当てられず（当てると Editor の起動の時に compile される）、`Assets/` の下に spike が使える ignore された `.cs` の置き場も無い（`.gitignore` が ignore するのは製品の `OsmPlaySnapshot/` だけ）。このため、`LifetimeTrigger.cs` の 1 file の書き換えと元の bytes への戻しだけは probe（Editor の中の C#）が持つ。driver の構文の走査は C# を見ないので、この例外は本節と §3 の行に限り、他の tracked の file に広げない。戻せなかった時は基盤が case の後の `git status` で検出して checkout を隔離し、§5 の回復の手順で戻す。
- **S4-3c との関係:** S4-3c も reload をまたいだ `eval` を使う。先に merge した行が基盤を直し、後の行は base を取り直す。
- **延期中の 2 文書:** `BUILDSYSTEM_STANDALONE_ENTRY.md` と `RUNTIME_REFACTOR_CONTENT_DIRECTORY_STARTUP.md` の再開の条件は、S4-4a の A3 で owner が S4-4b の Phase D と読むと承認した。本書は関わらない。

### 2.10 本文へ転記した実装制約

- 新規・編集する Unity 側の `.cs` は先頭に `#nullable enable` を置く。`record` を使わない。
- Editor の code（`UnityEditor`）は Editor の asmdef（`OneStarMaker.Tests.Editor`）に置く。新しい asmdef を足さない。asmdef の参照を足さない。
- 製品の公開 API を足さない（spike の型は internal か test の class。`eval` から呼ぶ入口は、test の asmdef の型を名前で引いて reflection で呼ぶので public にしなくてよい）。log の抽象を公開面に出さない。
- 製品の internal の判定を写さず呼ぶ（共有違反は `RevisionProcessLease.IsSharingViolation`、lock の取得は `RevisionProcessLease.AcquireRead`）。複製が避けられないのは lock の root の path だけ（§2.1）。
- `[InitializeOnLoadMethod]` の本体は try/catch で包み、spike の `SessionState` の key が無ければ即座に戻る。
- 破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定し、`?.`・`??`・`is null`・`ReferenceEquals` を使わない。`GetInstanceID` は使わない（obsolete-as-error）。
- test で `Task.Delay` / `Thread.Sleep` を使わない。待ちは Unity の操作の完了と frame、driver の側は基盤の `Wait-ScenarioEditor` で行う。
- 参照 0 を削除理由にしない（Phase D の削除の理由は「spike の code を製品に残さない」）。
- path は `tools/path-budget.json` の予算に従う。§3 の最長の path は約 95 文字（`unity/Assets/OneStarMaker/Tests/Editor/Spikes/RegistrationLifetime/LifetimeBuilds.cs.meta`）。
- 依存は Game → Framework の一方向。spike の code は `OneStarMaker/Tests/` と `tools/` に置き、SampleGame を参照しない。probe と判定は Game の入口も record も知らない（Game が登録を取らなかったことはフレームワークの観測で確かめる）。driver が書く入口の設定 file は `tools/` の driver だけが知る環境の準備で、Game を差し替えた時に直すのは driver のその 1 箇所だけ。
- driver は `tools/Harness/Scenario.psm1` だけを import し、process の起動と終了・checkout の確認と復元・証拠の退避・patch の適用・削除を自分で書かない（例外は §2.9 の trigger の 1 file だけで、それも probe の側）。
- Unity の終了 stall: process の自然な終了を合否に使わない。答えは record と Editor の log で読み、stall の時は `tools/Harness/README.md` の停止規則に従う。

### 2.11 owner の裁定を待つ項目と、決定済みの項目

**owner の裁定（A3 の凍結で決定）**

| ID | 何を決めるか | 推奨案 | 理由 | 認めない時 |
|---|---|---|---|---|
| D-1 | 目的・利用者の 2 欄の文言（新規。A2 の前の owner の承認は無い） | 今の文言で承認する | program の行の問いをそのまま測れる形に書き直しただけで、利用者の入力を増やしていない。答えを受けて決める物（巻き戻しの再試行の前提、S4-4b の形）を目的に書いた。A2 の目的レビューも文言を問う指摘を出していない | 文言を直し、目的レビューをやり直してから凍結する |

- D-1 の決定: 推奨案どおり承認（owner、2026-11-29、A3 の凍結の指示で）。

**決定済みの項目（担当が決めた。理由つき）**

- 登録は製品の層の口（`ContentDirectoryLayers.Register`）で作り、session と Play の入口は通さない。session が失われた時に残りうる物（gate の static の予約、OS の read lease、native の登録、保留の static）は全て層の口と gate が持ち、session は token を数えるだけである。製品の Play の入口を通すと SampleGame の実データの build が要り、答えに関わらない段（UICommon の読み込み等）が増える。
- 解除の失敗は作らず、`DeferRollback()` を呼んで保留の static だけを作る。製品が解除に失敗した後の状態（native の登録・予約・lease・保留が残る）と同じ static になり、native の解除を失敗させる偽物（native を偽れば native の登録が残らない）が要らない。主 1 で保留の無い「残す」を別に測らない（Play 2 に入る時の reload で static は保留ごと消えるので、reload の後の状態は同じ。A2 の代替構成の 1a を採らなかった理由）。
- 主 2 は保留を作らない。compile の reload で session が失われる時、製品は解除を試みていない（失敗していない）ので、保留は無い。
- 主 2 の対照として、同じ事象で登録を残さない round（`CompileNoKeep`）を置く。Play の中の compile の reload は SampleGame の起動・Play の入口・`eval` の受け口にも効き、その不成立を登録の寿命の答えから分けるため（A2 の V-2）。主 1 は同じ round の Play 1 に入る時の reload が対照になるので、別の round を置かない。
- 各 round を 3 つの process で行う（S4-0・S4-4a と同じ。1 回の観測で答えない）。round ごとに新しい Editor の process を起こす（前の round の static・native の登録・OS の handle を持ち越さない）。
- handle の観測は Editor の中の生の排他の open で行い、外の process からは見ない（OS の共有の規則は handle ごとで process に依らない。lock の名前は第 1 process で record に書くので、reload で spike の static が消えても観測できる。基盤の (b) の外部 command を使わずに済む）。製品の目で見た効果は Lpre と L（`TryAcquireDelete`）で別に見る。handle は reload の後と Oh の 2 時点で読む（閉じる時点が runtime の finalizer に依りうる。仕組みは測らない）。生の open の結果からは、handle を持つ process も、いつまで続くかも言わない（結論にも書かない）。
- reload の記録・heartbeat・log の購読は spike の `[InitializeOnLoadMethod]` が `SessionState` の印を見て張る（`eval` の到達に依らない）。後片付け（登録の解除や handle の close）はしない（測りたい素の挙動を変えない。A2 の目的レビュー）。
- 補助の判定 code（S4-4a の `LateVerdict` に当たる物）は作らない。判定 C が自分の照合で record を読む（§5）。S4-4a の AC6 が守ったのは harness の写像だけで、判定の代わりではなかった。作らない分、round の case の合否は harness の成立だけを見る。
- Domain Reload の有効は、`ProjectSettings/EditorSettings.asset` の 1 行を変える固定 patch（`tools/` に置く）で当て、基盤が戻す。Editor の中で設定を書き換えると、保存の時に tracked の file が変わり、戻す責任が spike に来る。
- Play の中の compile は、spike の tracked の trigger の書き換えで起こす（§2.9 の例外）。`CompilationPipeline.RequestScriptCompilation` などの tracked の file に触れない起こし方は、実際の script の編集と同じかが分からず問いの言い換えになるので採らない（A2 の G-1 の任意の案）。
- Script Changes While Playing は user の `EditorPrefs` で、checkout の外にある。run の元の値を `driver.jsonl` に 1 つ持ち、各 round の始めと終わりにその値へ戻す（round の値を「前の値」にすると、落ちた round の後に元の値を失う。A2 の G-2・V-10）。
- 製品の起動は止めず、Play の入口を明示の content の設定で Addressables の Play にして directory を登録させない（起動を止める口は製品に無く、spike のために作らない）。Game が登録を取らなかったことは、gate の予約の有無と一覧の非 D で観測点ごとに確かめ、Game の入口の record（今の SampleGame の `OSM.PlayEntry.Record.v1`）は読まない。A2 の V-13 と代替構成は入口の rule を読む案だったが、Framework の spike が Game の内部の key に依ると、Game の入口が変わるだけで harness が壊れ、確かめたい事（gate と native に他の登録が無い）も直接は言えないので、フレームワークの観測に置き換えた（外部計画レビューの 1 巡目の後の見直し）。
- load の token の扱いを round で分ける。正常の解除の対照は離してから解除し（13 章の正常の順）、保留つきで残す round は離してから保留を作り（製品の Play 停止が物を離してから解除する順）、Play の中の compile の round は token ごと残す（session が失われる時）。製品の経路の完全な再現とは言わず、残る物の組を同じにしたと書く（外部計画レビュー P1-3）。
- 強制の GC（Og・Lg）は主の判定の後にだけ置く。GC は状態を変える介入なので、主の判定は自然の状態で読む（外部計画レビュー P1-1）。
- N の前の窓の削除の lease（Lpre）を置き、F の印を A・B・C と別に付ける。N の登録と解除が native の状態を変えると、reload の直後の fail-open を O7 では見落とすため（外部計画レビュー P1-2）。Lpre は取れても直ちに返し物理の削除をしないので、N の前提を変えない。対照 2 で Lpre が取れないことが、Lpre が残った登録を見分けられることの対照になる。
- 判定 C の照合は offline 実行（§5）。高コスト証拠は無い（Player の build も人の観察も無く、測定の run は同じ head で取り直せる）。
- 全 EditMode 回帰を判定必須に含める（spike が test の asmdef に `[InitializeOnLoadMethod]` を足し、全ての Editor の process で読まれるため。owner の常設の規則「全件テストは外さない」）。

### 2.12 未決事項

- なし（D-1 は A3 の凍結で決定した。§2.11）。

## 3. 責務マップ

新規の file は全て spike の code で、Phase D に消す（git 履歴に残し、実測の事実の「測り直し」から commit で指す）。既存の共有の file（`ScenarioDriver.Tests.ps1`）は消さず、本スライスが足した走査の列の 1 項目と専用の test だけを取り除く。製品の file は 0 件。新しい型の namespace は `OneStarMaker.Tests.Editor.Spikes.RegistrationLifetime`（test の asmdef の root namespace の下）。製品の公開 API は足さない。

| file（新規。行数は予想） | 責務（1 文） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 配置の理由 |
|---|---|---|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Tests/Editor/Spikes/RegistrationLifetime/LifetimeBuilds.cs`（約 240） | 第 1 process: fixture を marker 付きで作り、D を外部 root に build し、棚卸し・digest・root の値と `TryCreate` の結果・lock の名前を record に書き、fixture を消す | fixture と build の形 | 外部 root の出力。fixture は process の中だけ | `BuildPipeline`、製品の `BuildContentRoot`・`ContentDirectoryIndex`・`RevisionProcessLease`（internal） | internal、`[Test][Explicit]` 1 つ | AC1 | Editor の asset 操作なので Editor の test の asmdef。S4-4a の `LateBuilds` の A の部分を写して縮める |
| `.../RegistrationLifetime/LifetimeProbe.cs`（約 450） | Editor の中の操作（登録、load、残す、解除、N、L、掃除、trigger の書き換えと戻し）と観測点を record の JSONL に書く。`[InitializeOnLoadMethod]` が印のある間だけ reload の行・heartbeat・log の購読を張る | round の操作と観測の取得、事象の起こし方 | 状態は static（登録した層の列、保持した texture、domain id）と `SessionState` の印。round の Editor の process の寿命 | 製品の `ContentDirectoryLayers`・`ContentRevisionGate`・`RevisionProcessLease`・`UnityContentDirectoryBackend`（internal）、`ContentLoadManager`（Unity の公開 API）、`SessionState`・`AssetDatabase`・`EditorApplication` | internal（`eval` から reflection で呼ぶ） | AC2〜AC5（round の実行で確かめる。値から決める判定を持たないので Unity なしの単体 test は無い） | 判定を持たないので操作と観測を 1 つの型に置く。事象の起こし方（trigger、`[InitializeOnLoadMethod]`）は §4 の差し戻しの時に観測と独立に変わりうるが、Phase D に消す 450 行ほどの spike なので分けない（A2 の G-6）。reload をまたぐので record は file に書き、static に頼らない |
| `.../RegistrationLifetime/LifetimeTrigger.cs`（約 10） | 主 2 と対照 3 で書き換えて compile を起こすための、中身の無い internal の型 1 つ | なし | tracked。probe が書き換えて元の bytes に戻す（§2.9 の例外） | なし | internal | AC2・AC4・AC6 | compile を起こす file は spike の asmdef の中に置き、製品の assembly の compile を起こさない |
| `tools/s44c-registration-lifetime.ps1`（約 300） | 基盤の上の driver: `Build` の case を `Invoke-ScenarioTests` で、15 の round の case を窓のある Editor と送る・読む `eval` で走らせ、Script Changes While Playing の run の元の値を記録して戻し、reload を record の file で分類し、record と Editor の log を証拠に退避する | case の列と round の操作の順 | run の root と外部 root（基盤が所有） | `Scenario.psm1` だけ | `-RunId`・`-Only`・`-DryRun` | AC7 | 既存の driver（`tools/s43a-local-origin.ps1`）と同じ置き場 |
| `tools/s44c-domain-reload-on.patch`（約 10） | `KeepEnterReload` の case に当てる固定 patch（`m_EnterPlayModeOptions: 1` → `0`） | なし | 基盤が当てて戻す | — | — | AC3・AC6 | patch は Unity の import の外（`Assets/` の外）に置く |
| `tools/Harness/tests/ScenarioDriver.Tests.ps1`（今 459 行、+約 20） | 走査の列に driver を足し、`-DryRun` の case の順を確かめる | 基盤の境界の検査 | — | — | — | AC7 | 既存の driver の検査と同じ file |

- 行数の警報: どの新規の file も 500 行を超えない見込み。`LifetimeProbe.cs` が超えても分けない（上の理由）。既存の共有の file `ScenarioDriver.Tests.ps1` は 459 → 約 479 行（約 4%）。
- 新しい公開 API: なし。asmdef の参照の追加: なし。新しい asmdef: なし。状態の一覧の変更: なし（`SceneState` に触れない）。
- 基盤（`Scenario.psm1`）は変えなかった（Phase B）。
- Phase B で足した file（B 適応。§6）: `.gitattributes` に 1 行（`tools/s44c-domain-reload-on.patch    text eol=lf`）。`core.autocrlf` の checkout では patch が CRLF で取り出され、LF の `EditorSettings.asset` に当たらないため（`PlayerOverlayEdits/*.patch` の行と同じ理由）。Phase D に patch と一緒に消す。

## 4. 実装計画

- 変更対象: §3 の file。
- 順序:
  1. `329a0b1c` の `LateBuilds`・`LateFixture` から A の 1 つの directory の部分を写し、root を `TryCreate` が通る形（schema 2、`BuildIdentity` = `s44c-<run id>`、`Target`、texture の entry 1 つ）にし、lock の名前を決めて書く。
  2. `LifetimeProbe` を書く。`eval` から呼ぶ入口は `Arm(record の path, round, process, D の path, identity, target, lock の 2 つの名前)`、`Observe(点)`、`Register()`、`Load()`（非同期。結果の行を書く）、`ReleaseAsset()`（離す）、`Keep(withPending)`（保留つきは先に離す）、`Release()`（層の解除）、`NextRegister()`、`DeleteLease(点)`（Lpre と L と Lg。取れたら Dispose。直前・直後の一覧を書く）、`ForceGc()`（O7 の後だけ）、`TriggerCompile()`、`RestoreTrigger()`、`Sweep()`、`Finish()`（名前は B が決めてよい）。各入口と観測点は開始と結果の行を record に書き、同じ印を `Debug.Log` で Editor の log にも書く。`[InitializeOnLoadMethod]` で reload の行・heartbeat・log の購読を張る。
  3. driver を書く。run の最初に Script Changes While Playing を読む `eval` で読み、run の元の値として記録する。round ごとに、Play の入口が何も書かずに Addressables の Play で通る明示の content の設定を `Set-ScenarioFile` で書き（中身は B が `PlayEntryDecision` の判定表と S4-3a の driver の設定の書き方から決める）、`Start-ScenarioEditor`、空の Scene を開き、設定の値を確かめて（違えば戻して）、送る `eval` で入口を呼ぶ。Play の移行は送る `eval`（`EnterPlaymode`・`ExitPlaymode`）と `Wait-ScenarioEditor -QuietMs 45000`（期限 600 秒）で待つ。load と reload は record の行を `Wait-ScenarioEditor` で待ち（reload の期限 600 秒、読む `eval` の読み直しの期限 60 秒）、期限が切れたら record の file を読んで §2.5 の分類の材料（最後の heartbeat、`isCompiling`、reload の行）を `Write-ScenarioRecord` で書く。終わりに設定を run の元の値に戻して読み直し、record と Editor の log を `Save-ScenarioArtifact` で退避し、`Stop-ScenarioEditor`。走査の列に足し、`-DryRun` と offline test を通す。
  4. B の session で `Build` と各 round を 1 回ずつ走らせて harness の成立を確かめる（判定の入力にしない）。特に、(1) 主 2 と対照 3 の trigger が Play の中で compile と reload を起こし Play が続くこと、(2) reload の行・heartbeat・log の行が書かれること、(3) 主 1 の Play 1、`Clean` の O8、対照 3 で reload をまたいだ読む `eval` が通ること、(4) driver の入口の設定で Game が directory を登録せず（gate の予約と非 D が無い）、tracked の file を書かず、Addressables の build の無い checkout で Game の起動が数える区間に Error を出さないこと（区間の外の Error は添えるだけで足りるか）、(5) reload の前後で log の行と Editor の log が重ならず欠けないこと、(6) reload の後の native の一覧の handle の root を読めるか（読めなければ R が「不明」になる。それ自体は答えなので B は直さず記録する）を確かめる。
  5. 全 EditMode 回帰。
- Phase B から Phase A へ差し戻す条件: 製品の code・設定・asmdef の参照の変更が要る。round の操作の列を §2.2 から変えないと測れない（例: Play の中の `Refresh()` で compile が起きず、別の起こし方が要る。Script Changes While Playing を 0 にしても compile が Play を止める。対照 3 が成り立たず、SampleGame の起動が Play の中の reload に耐えない）。判定の語（§2.1・§2.5）で Unity の挙動が読めない。
- 対象外を守る方法: 製品の file を開かない（`git diff --stat` が §3 の file だけ）。probe は `ContentDirectorySession`・`AssetManagement`・Play の入口を呼ばない。
- Phase D: harvest の後、spike の新規 file（§3）と、`ScenarioDriver.Tests.ps1` に本書が足した 1 項目と専用の test と、本書を消す commit を切り、`git diff --stat <implementation base> <その commit>` が文書（実測の事実、13 章、program）だけであることを確かめる。

## 5. テストとレビュー計画

- 単体テスト: なし（判定の写像を code にしない。§2.11）。driver の offline test は AC7。
- 差し戻し中の起点 `-Filter`: なし。harness の確認は driver の `-Only <case>`。
- 判定必須テスト（GO 候補 head）: (1) driver の測定の run 1 回（`Build`、15 の round）。(2) 全 EditMode 回帰（AC8）。(3) `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`（AC7）。(4) `pwsh -NoProfile -File tools/docs-audit.ps1` と `pwsh -NoProfile -File tools/contract-audit.ps1`。
- 全 EditMode 回帰の適用除外: なし
- 統合・Unity テスト: 上の (1) と (2)。
- 操作・実行時・目視条件の検証経路:
  - **担当:** 判定 C の実行担当（B の session ではない。B の session が取った record は判定の入力にしない）。
  - **環境・初期状態:** この PC。全ての Unity Editor を閉じる。検証用の checkout は基盤が `<主の worktree の親>\osm-v\s44c-X` に GO 候補 head で用意する（無ければ作る）。前の run の外部 root が残っていてもよい（run id で分かれる）。
  - **操作:** `pwsh tools/s44c-registration-lifetime.ps1 -RunId <id>`（GO 候補 head の checkout で）。driver は `Build`（`LifetimeBuilds.FirstProcess`、`-ExpectedTotal 1`）→ 15 の round（`Clean` ×3、`KeepNoReload` ×3、`CompileNoKeep` ×3、`KeepEnterReload` ×3（固定 patch を当てる）、`CompileInPlay` ×3）の順に、それぞれ別の Unity process で走らせ、各 case の後に record と Editor の log を `evidence/<case>/<試行>/` へ退避する。
  - **止まった時の回復:** (1) Unity が終わらない時は `tools/Harness/README.md` の停止規則で止める。(2) 基盤が checkout を隔離した時（Unity の終了を確かめられない、trigger が戻らずに case の後の `git status` に出た）は、基盤が process の終了を確かめた後に、README の手で戻す手順に従って `unity/Assets/OneStarMaker/Tests/Editor/Spikes/RegistrationLifetime/LifetimeTrigger.cs` を GO 候補 head の bytes に戻し、`scenario-checkout.ps1 -Operation release` で戻す。(3) Script Changes While Playing を `driver.jsonl` の run の元の値へ戻す（Editor の Preferences の General、または読む・送る `eval` の `EditorPrefs`。key は `ScriptCompilationDuringPlay`（int。0 が Recompile And Continue Playing。Phase B の harness の確認で読めた。この PC の値は 2））。(4) `-Only <残りの case>` で続ける。止まった round の record は未判定か「答えにできる失敗」かを §2.5 で読み、未判定なら §2.5 の取り直しの規則に従う。
  - **観測と合否:** run の root の `driver.jsonl`（`case-end` の `base` が `ok`、run の元の値、期限切れの時の分類の材料）、各 case の `base/` の原出力（`git status`、Editor の log）、`evidence/` の record。合否は §2.4 と §2.5 で、判定 C が record の観測の行と log の行と Editor の log から自分で読む。
  - **保存と受け渡し:** run の root（`driver.jsonl`、`base/`、`evidence/`）を判定 C の evidence bundle に収め、C' の blind bundle には record・Editor の log・原出力と本書の §2 だけを入れる（判定 C の所見を入れない）。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点:
  - **窓のある Editor の Play の中で、trigger の書き換えと `Refresh()` が compile と domain reload を起こし、Play が続くこと:** 未確認。初回確認は Phase B の手順 4（B の session の harness の確認。判定の入力にしない）。理由: Unity の process が要り、Phase A では起動しない。不成立（compile が起きない、Play が止まる）の時は §4 の差し戻しの条件に当たり、Phase A で起こし方を決め直す（候補は Play の中の `RequestScriptReload` だが、実際の compile と同じかは本書の外なので、問いの言い換えとして owner の承認が要る）。
  - **読む `eval` の reload をまたぐ読み直し（基盤の (b)）:** 未確認。初回確認は Phase B の手順 4（主 1 の Play 1 に入る時の reload、`Clean` の O8、対照 3）。不成立の時は §2.9 のとおり本書の中で基盤を直す（offline test を付ける）。
  - **`[InitializeOnLoadMethod]` が test の asmdef から reload の行・heartbeat・log の行を書けること:** 未確認。初回確認は Phase B の手順 4。不成立の時は Phase A へ戻す（reload を `eval` の到達に依らずに記録できないと、§2.5 の分類が成り立たない）。
  - **Play の入口と SampleGame の起動が、明示の設定で directory を登録せず、tracked の file を書かず、数える区間に Error を出さないこと:** 未確認。初回確認は Phase B の手順 4。不成立の時は、設定の中身を直す（B 適応）か、区間の外の Error として添えるだけで足りるかを B が記録し、足りなければ Phase A へ戻す。
  - それ以外（基盤を通した `run-tests.ps1` の build、窓のある Editor の起動・Play の出入り・送る `eval` と読む `eval`・終了、固定 patch、管理する file）は S4-3a と S4-4a の driver で実機で通っている。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: **判定 C の offline 実行。** 判定 C の担当が、evidence bundle の record・`driver.jsonl`・Editor の log の複製に対して自分の環境で照合を書いて走らせる（資格情報・network に届かない環境。入力は JSONL と text の file だけ）。期待値の導出の規則: 対照の期待は §2.4 の AC2 の語から、事象の前の条件は AC3・AC4 の語から、答えの読みと判定の順と F は §2.5 の語から、D の値（identity、target、entry、lock の名前）は第 1 process の record から。判定 C の合成の fixture には、少なくとも次の反例を入れ、肯定（A）や安全側へ流れないことを確かめてから原記録へ当てる: (1) Oh で `共有違反`、GC の後の Og で `開けた`、Lg が取れた（H は「Oh まで開けない」、A にしない）。(2) O5 で一覧が 1 件（D）、Lpre が取れた、N の後の O7 で一覧が 0 件（F が付き、A にしない）。(3) reload の後の一覧が総数 1・同定不能 1（R は「不明」、A にしない）。(4) 事象の区間で対照に 1 件、主に 3 件の同じ message の Error（X は 2）。(5) 主 1 の O5 で一覧 0 件・lock 開けた・予約と保留なし、Lpre が取れない、以後は全て正常（A にせず B）。(6) 主 2 の Or で一覧 0 件・lock 開けた、O5 で D が 1 件で Lpre が取れた、以後は正常（A にせず B、F（確証）が付く）。(7) N 成功で O6 の一覧の取得が失敗（B「成功だが確認できない」）。(8) N 成功で O6 の一覧が総数 0（C「成功だが登録が無い」）。(9) O7 に identity が D の gate の予約が残る（未判定にせず B）。どの合成の record も、A・B・C・未判定のちょうど 1 つに分かれることを確かめる。数える区間は record の中の行の順と、Editor の log の印の行の位置で決める（時刻では決めない）。合成の fixture は判定 C が自分で作る。
- 機械検査: `tools/docs-audit.ps1`、`tools/contract-audit.ps1`（`#nullable enable`、`record` の禁止、path 予算）、`ScenarioDriver.Tests.ps1` の走査。
- A0/A1 主担当・モデル・ベンダー: 進行役の session（Anthropic、Claude Opus 5.5）。
- C' 用に予約した担当・モデル・ベンダー: OpenAI の Codex CLI（Phase A に関わっていない系列。§5.1 のとおり Phase A は Anthropic だけで行った）。Codex が使えない時は xAI の Grok（cursor-agent。2026-12-05 以降は使えない）、どちらも使えなければ Anthropic の別 session で `独立性制約あり` とする。
- 独立性の強化条件を満たせない場合の理由: 今のところ満たせる（Phase A は Anthropic だけ）。ただし A2 は起草と同じ model の別の担当で行ったので、A2 の独立性に制約がある（§5.1）。

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビューごとの観点・担当・モデル・ベンダー、入力版（4 件とも新しい担当（Claude Code の subagent、`general-purpose`）で、互いの指摘を見せていない。2026-11-29。Codex CLI はこの時点で利用上限で使えず（最小の probe が上限の応答を返した）、owner の既定（Codex が使えない時は Opus の別 session）に従い、起草と同じ model で行った。**独立性制約あり（起草と同じ model の別の担当）**）:
  - 目的レビュー（P）: Anthropic、Claude Opus 5.5。入力は §1 の目的と利用者の欄の原文だけ（sha256 `ec39fa7c5e3ace17f393dcb8bc7f4785eedc302061d34a59a43416f03823e73b`）。file も code も読ませていない。
  - A0 だけからの代替構成（Alt）: P と同じ担当に、P の回答を記録した後で §1（A0）の写しだけを渡して続けた（高リスクの追加の観点。初稿は読ませていない）。
  - アーキテクチャゲート（G）: Anthropic、Claude Opus 5.5。固定 base `9bb745daae5f247f83570eb6d423b1e9a50c58a8` の clean な detached checkout と、A1 初稿の copy（sha256 `5d1401949c74dcf0682fa1357f4d7c21c7c0210dc4d0946cc7f6f09487b9fbce`）。
  - 不変条件・受け入れ条件・判定定義・検証経路（V）: Anthropic、Claude Opus 5.5。入力は G と同じ。prompt で「計画の変更は実装済みと仮定する」と「否定の結果が未判定か肯定へ落ちる道」を観点に固定した。
- 指摘と採否:

| ID | 重さ（担当の申告） | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|---|
| P | — | 保証すべき物（2 つの事象を分ける、native と handle を別に記録、次の登録と削除の lease の成否と失敗の形、製品の口を通す、結果から答えへの写しを先に固定し否定を未判定・肯定へ流さない、版と設定と試行回数、事実と推測を分ける）と、作らない物（製品の変更・回避策の試作、実行時の利用者の入力、汎用の計測の層、2 つの事象以外の網羅、性能の計測、`[InitializeOnLoad]` で後片付けするなど測定の対象を変える仕掛け、実測を越えた推奨） | 採用（ほぼ変更なし） | 初稿の §1〜§2.5 と一致した。`[InitializeOnLoadMethod]` は記録と購読だけで後片付けをしないことを §2.11 に明記し、record の先頭に OS の版を足した。目的・利用者の文言を問う指摘は無い |
| Alt | — | 窓のある Editor ＋送る `eval`、round ごとに新しい process。対照（reload なし）、Play に入る時の reload（保留なし・保留ありの 2 つ）、Play の中の compile。handle は外の pwsh から観測、製品の入口の rule を毎回確かめる | 一部採用 | 初稿と同じ構成を独立に出した。入口の rule を観測点ごとに書くことを採った（外部計画レビューの 1 巡目の後の見直し S-1 で、gate の予約と一覧の非 D に置き換えた）。保留なしの「残す」の主 1（1a）は、reload で static が保留ごと消えるので reload の後の状態が同じとして採らない。外からの handle の観測は、OS の規則が process に依らず、lock の名前を record に持つので採らない（§2.11） |
| G-1 | 要修正 | tracked の trigger の書き換えと戻しを probe が持つのは基盤の境界の例外だが書かれていない。戻せない時の回復が無い | 採用 | §2.9 に例外と理由（case の開始時の patch では起こせない、ignore された `.cs` の置き場が無い）を書き、§5 に回復の手順を書いた。tracked の file に触れない起こし方は問いの言い換えなので採らない（§2.11） |
| G-2 | 要修正 | Script Changes While Playing の「前の値」が round の単位で、落ちた round の後に元の値を失う | 採用 | run の元の値を `driver.jsonl` に 1 つ持ち、各 round の始めと終わりにその値へ戻す（§2.1、§2.2、N3、AC6、§4、§5） |
| G-3 | 要修正 | 同期と定義した操作の区間に非同期の load が入っている | 採用 | load を独立した操作にし、driver が結果の行を待つ。load の区間は数えず添え、失敗は事象の前の操作として未判定にした（§2.1、§2.5、§4） |
| G-4 | 要修正 | 削除の lease を返す時点が無く、O7 の lock が `共有違反` になる | 採用 | L は取れたら直ちに Dispose し、O7 は Dispose の後（§2.1、AC2） |
| G-5 | 要修正 | 「検証 null」を signature のまま書くと NRE で登録の失敗になる | 採用 | `() => null` と `out _` と書いた（§2.1）。signature を現況の表に足した |
| G-6 | 提案 | probe の中で事象の起こし方と観測は別の理由で変わる | 採用（非分割の理由を記録） | §3 に、起こし方は差し戻しの時に独立に変わりうるが、Phase D に消す spike なので分けないと書いた |
| G-7 | 提案 | 共有違反の判定を写さず製品の `IsSharingViolation` を呼ぶ。lock の root の複製を注記する | 採用 | §2.1、§2.10 |
| G-8 | 提案 | probe の入力と record の置き場、`[InitializeOnLoadMethod]` の防御 | 採用 | D と record は外部 root、driver が D の値を渡す、`[InitializeOnLoadMethod]` は try/catch と印の確認で即座に戻る（§2.1、§2.10、§4） |
| V-1 | 阻害 | lock の名前の差が 2 つになるのは run の最初の登録だけで、残りの round が全て未判定になる | 採用 | 名前は第 1 process が製品の `AcquireRead` を 1 回取って決め、round は開始時に file の存在を書く（§2.1、§2.2 の (f)、AC1、AC5） |
| V-2 | 阻害 | 主 2 に事象の対照が無く、harness・SampleGame・`eval` の受け口の不成立が答え C に化ける | 採用 | 対照 3（`CompileNoKeep`）を足し、主 1 は同じ round の Play 1 に入る時の reload を対照にした。対照でも起きる結果は未判定（§2.2、§2.5、AC2、AC3）。process は 12 → 15 |
| V-3 | 阻害 | reload を待つ失敗が未判定と答え C の両方に当たり、優先が無い | 採用 | 判定の順（未判定 → 答えにできる失敗 → 各問）を書き、heartbeat の `isCompiling` と domain id で「事象が起きない」と「落ちた・終わらない」を分けた（§2.5） |
| V-4 | 要修正 | 事象の区間と観測点の Error が X に入らず、否定の結果が A へ落ちる | 採用 | 数える区間に事象の区間と観測点を入れ、SampleGame の起動の物は対応する対照の同じ区間の message で除く（§2.1、§2.2 の (j)、§2.5） |
| V-5 | 要修正 | Editor の log だけでは Error と区間を決められない | 採用 | `[InitializeOnLoadMethod]` が log の購読を張り直して record に LogType・thread・時刻を書き、Editor の log は穴を埋める補助にした。全ての操作と観測点に開始と結果の印を置いた（§2.1、§4、§5） |
| V-6 | 要修正 | L の lease を返さないと O7 が満たせない | 採用 | G-4 と同じ |
| V-7 | 要修正 | 主 1 の O4 に条件が無く、Play を出る時の reload や残しの不成立を取り違える | 採用 | 主 1 の O4 と主 2 の Ot に事象の前の条件を置き、外れれば未判定（AC3、AC4） |
| V-8 | 要修正 | H を 1 時点で決めると遅れて閉じる handle を取り違える | 採用 | H を reload の後と Oh の 2 時点で読み、「遅れて閉じる」を足し、GC の後の Og を記録だけの補助にした。写しの表に行を足した（§2.1、§2.5） |
| V-9 | 要修正 | 「R 残る、かつ L 取れる」を危険な組として写していない | 採用 | 写しの表に fail-open の行を足し、L の読みに O7 の一覧を必ず添える（§2.5） |
| V-10 | 要修正 | 主 2 が落ちた時に trigger と EditorPrefs が戻らない | 採用 | G-1・G-2 と同じ。§5 に回復の手順 |
| V-11 | 要修正 | 60 秒の条件と「応答しない」が、Editor が生きていても成り立つ | 採用 | heartbeat を置き、heartbeat が続いて `eval` だけ届かない時は道具の問題として未判定、heartbeat が止まった時だけ答えにする。「応答しない」は答えから外した（§2.1、§2.5） |
| V-12 | 要修正 | AC の読み違い 5 点（比べる欄、P0 の食い違い、reload の後の texture、O0・O1 の lock、未判定の取り直し） | 採用 | 比べる欄と比べない値を AC2 に、P0 を AC5 に揃え、reload の後の texture は書かないと定め、O0・O1 の lock は第 1 process の名前で `開けた` を期待し、取り直しは新しい run id で全ての round を取り直す規則にした（§2.1、§2.4、§2.5） |
| V-13 | 提案 | 検証経路の粒度（主 1 の Play 1 の初回確認、期限の値と期限切れの時の記録、record の file を読む、入口の rule、Fast Mode の Warning、生の open の偶然の共有違反） | 採用（最後を除く） | §4・§5 に書いた（入口の rule は外部 1 巡目の後の S-1 で gate の予約と非 D に置き換えた）。偶然の共有違反は H を 2 時点で読む（Oh で `共有違反` の時だけ「Oh まで開けない」）ことで足り、再試行の open は足さない |

- A3 統合担当・モデル・採否: 進行役の session（Anthropic、Claude Opus 5.5）が上の表のとおり統合した。採否の確認は owner（Draft PR）。目的・利用者の 2 欄は変えていないので、目的レビューのやり直しは要らない。V-2・V-3・V-8 は round と判定の語を変えたが、どれも指摘した担当が示した直し方の中で、新しい設計判断（製品の口の使い方、基盤の境界、事象の起こし方）を足していないので、A2 の再レビューは行わず、Draft PR の外部計画レビューで確かめる。

**外部計画レビュー 1 巡目（PR #226 のコメント、2026-11-29、対象 `1d1fe350`）の採否（revision 1）:** 結論は D-1 を現案で推奨、分割・5 種 ×3 process・層の口の利用を支持、P1 の 4 点を直すまで凍結の保留を推奨。あわせて owner の依頼で、Phase C で観測できるか・今の SampleGame を前提にしすぎていないか・突っ込まれそうな点を進行役が見直した（表の S-）。

| ID | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|
| P1-1 | 強制の GC が主の判定の L の前に入り、自然の状態の削除の可否を測れない。「Editor を閉じるまで削除できない」は有限の観測から言えない | 採用 | GC（Og・Lg）を O7 の後へ移し、主の判定は GC の前で終える。H の「残る」を「Oh まで開けない」に改め、写しの表から「再起動まで」の断定を外した（§2.1、§2.2、§2.5） |
| P1-2 | 最も危険な fail-open の窓が N の前にあるのに、L は N の後だけ | 採用 | Lpre を主 1 の O5、主 2 の Or と O5 の直後に置き、対照も同じ位置で呼ぶ。直前・直後の一覧を書く。F の印を A・B・C と別に付け、S4-4b の前の裁定を推奨として添える（§2.1、§2.2、AC2〜AC4、§2.5） |
| P1-3 | load の token の所有と正常の解除が定義不足で、対照を自分で壊しうる | 採用 | 「離す」を定義し、正常の解除は離してから、保留つきで残す round は離してから保留、主 2 は token ごと残す。N の後は load しない。製品の経路の完全な再現とは言わない（§2.1、§2.2、§2.11、§4） |
| P1-4 | native の同定に失敗した観測を肯定へ流さない判定が要る | 採用 | 一覧を総数・D・非 D・同定不能の 4 つに分け、R に「不明」、N に「成り立つが帰属不明」を足した。A に reload の後の予約なし・保留なし・O7 の一覧 0 件と lock 開けたを足した（§2.1、AC2〜AC4、§2.5） |
| P2-1 | AC8 の受容の条件分岐が曖昧。文字列 3 つの一致だけで未知の回帰を除かない | 一部採用 | 原則 failed 0 とし、(1) は message の 3 語に加えて stack か path が staging の移動を指し、差分の test でない物に限り、名前・message・stack を記録する形にした。既知の 3 つの受容そのものは owner の常設の裁定（既知の差分外の失敗は受容）なので、毎回の明示の裁定にはしない（AC8） |
| P2-2 | 対照に同じ先頭行が 1 件あれば主の Error を全部除ける。log の二重計上と欠け | 採用 | message の先頭行ごとの件数で、対照の最大を超える分を数える。Editor の log は reload の穴の部分だけ使い、重なりと欠けを Phase B の手順 4 で確かめる。record の書き込みを 1 つの lock で順にする（§2.1、§2.2 の (j)、§4） |
| P2-3 | H は handle の所有 process を特定しない。因果を書かない | 採用 | H の定義と写しの表に明記した（§2.5、§2.11） |
| 凍結条件 | 判定 C の独立照合で 3 つの反例（Oh 共有違反→GC で解放、reload 直後の fail-open→N の後に正常、一覧非空だが root 不能）が肯定・安全側へ流れないこと | 採用 | §5 の判定 C の照合の方式に、合成の fixture の反例 4 つ（3 つと Error の件数）を書いた |
| S-1 | probe と判定が今の SampleGame の入口の record（`OSM.PlayEntry.Record.v1`）を読み、Framework の spike が Game の内部の key に依っていた | 採用 | 読まない。Game が登録を取らなかったことは gate の予約の有無と一覧の非 D で確かめる。入口の設定は driver の環境の準備にだけ置く（§2.1、§2.2 の (d)、§2.10、§2.11） |
| S-2 | 事象の区間の Error の除き方が、SampleGame の起動の Error を前提にした message の一致だった | 採用 | P2-2 の件数の規則に置き換え、どこから出た Error かを推測で決めないと書いた |
| S-3 | gate の予約の有無を見る観測点の範囲が、主の round の reload の後を含んでいなかった（reload は static を消すので、予約があれば他の登録） | 採用 | §2.2 の (d) の観測点の列に足した |
| S-4 | 数える区間を時刻で決めると、heartbeat と log の thread の行で前後が崩れうる | 採用 | 区間は record の中の行の順で決め、書き込みを 1 つの lock で順にする（§2.1） |

- 再レビューの要否: 目的・利用者の 2 欄は変えていない。変更は外部の指摘とその直し方の中、または Game への依存を減らす向きで、製品の口の使い方・基盤の境界・事象の起こし方を変えていないので、A2 の観点の再レビューは行わない。外部計画レビューの 2 巡目で確かめる。

**外部計画レビュー 2 巡目（PR #226 のコメント、2026-11-29、対象 `0163e903`）の採否（revision 2）:** 結論は 1 巡目の P1-1・P1-3 は解消、P1-2・P1-4 も観測の設計は解消、§2.5 の判定の写しの反例を閉じてから凍結を推奨、追加の round と製品の変更は不要、D-1 は承認推奨。

| ID | 要旨 | 採否 | 理由と反映 |
|---|---|---|---|
| R2-P1-1 | Lpre と F が A・B の条件に入っておらず、主 2 の R は Or だけで決まるので「A に F は付かない」が成り立たない（反例 2 つ） | 採用 | A を、reload の後で N より前の全ての境界（主 1 の O5、主 2 の Or・O4・O5）の総数 0・予約と保留なし・全ての Lpre 取れたと、O7 の総数 0・予約なし・lock 開けたで定義し直し、F が付かないことを判定 C が照合する。F を確証と疑いに分けた。反例 2 つを判定 C の合成の fixture に足した（§2.5、§5） |
| R2-P1-2 | N が成功したのにどの分類にも入らない結果がある。(d) の gate の予約による未判定が、製品の予約の返し損ねを吸収する。B を A の補集合として定義すべき | 採用 | N を 6 つに分け（成功だが確認できない → B、成功だが登録が無い → C）、B を「Play 2 に入れ N と解除が成り立ったが A を満たさない物の全て」、C を明示の不成立だけに限った。汚染の未判定は P0・非 D の handle・D でない予約だけにし、gate の予約の中身（identity・target・path）を reflection で書いて、D の予約は答えに入れる。反例 3 つを合成の fixture に足した（§2.2 の (d)、§2.1、§2.5、§5） |
| R2-P2 | §5 の数える区間が時刻のまま。AC8 の既知の failure を全て除いた時の root `Failed` の扱い | 採用 | §5 を行の順と Editor の log の印に揃えた。AC8 に、failed が全て (1) の時は root `Failed` でも合格と読む分岐を書いた（常設の裁定の範囲の読み方の確定） |

- 再レビューの要否: 判定の写しを閉じる変更だけで、round・観測・製品の口の使い方・基盤の境界を変えていないので、A2 の観点の再レビューも外部計画レビューの 3 巡目も行わず、owner の凍結の判断へ進む。
- A3 の凍結: owner が 2 巡目のコメントの確認と revision 2 への反映の後に凍結を指示した（2026-11-29）。凍結の対象は revision 2、次の担当は Phase B（§0）。

## 6. Phase B 実装結果

- 実装: §3 の file を §4 の順で実装した。`LifetimeBuilds.cs`（276 行）、`LifetimeProbe.cs`（642 行。§3 のとおり分けない）、`LifetimeTrigger.cs`（16 行）、`tools/s44c-registration-lifetime.ps1`（333 行）、`tools/s44c-domain-reload-on.patch`、`ScenarioDriver.Tests.ps1`（459 → 480 行。走査の列に 1 項目と `-DryRun` の case の順の test 1 つ）、Spikes の folder の `.meta`。製品の code・設定・asmdef は 0 件。基盤は変えていない。
  - record の値の表記（判定 C の照合が §2.1 の語へ写す）: 生の排他の open は `opened`（開けた）/ `sharing-violation`（共有違反）/ `error: <型> 0x<HResult>`。native の一覧は観測の行の `native` に `listed`（取得の成否）・`total`・`d`・`other`（非 D）・`unknown`（同定不能）と handle ごとの `class`。gate の予約は `gate.reserved` と層ごとの `identity`・`target`・`path`（正規化した値）・`isD`。登録と N は `result` が `success` / `failure`（`exceptionType`・`code`・`message`）。削除の lease は `result` が `acquired` / `rejected`（`rejection`）と `dispose`、直前・直後の一覧は `nativeBefore`・`nativeAfter`。操作と観測点は `<名前>-begin` と `<名前>` の行の対で、結果の行の `outcome` が `exception` なら probe 自身の失敗（harness。driver はそこで列を止め、終了行の `completed` を偽、`stoppedAt` にその段を書く）。事象の送りの直前に `event-send` の行（`point` は `play-<n>`・`exit-<n>`・`trigger`・`restore-trigger`・`script-reload`）、reload の行は `reload`（`playing`・`willChangePlaymode`・`compiling`）、heartbeat は 2 秒ごとの `heartbeat`、log は `log`（`logType`・`message`・`thread`）。全ての行が `type`・`at`・`domain`（domain id）・`thread` を持つ。各行と同じ印を `[s44c]` の接頭辞で Editor の log にも書く。
  - driver の round の case の名前は `<round の種類>-<1〜3>`。record は外部 root の `life/records/<case>.jsonl`、第 1 process の値は `life/first.json`、各 case の後に `evidence/<case>/<試行>/` へ `record.jsonl`・`editor.log`・`summary.json`（Build は `first.json`・`record.jsonl`）を退避する。reload を待つ期限が切れた時は `driver.jsonl` に `step=reload-wait` の行（分類の材料: 最後の事象の送りの後の heartbeat の数、`isCompiling` の真の有無、reload の行の数、最後の heartbeat と最後の行）を書く。
- HANDOFF との差（全て B 適応。契約と責務配置を変えない）:
  - **Play の入口の明示の設定の置き場:** §2.1 と §4 の手順 3 は「ignore される設定 file に `Set-ScenarioFile` で書く（S4-3a と同じ手段）」としたが、今の SampleGame の入口が明示の設定として読む層は、tracked の `Assets/SampleGame/Config/app-config.json`・環境変数・command line・SessionState の ledger だけで、ignore される file の層が無い。中身は B が決める（§4 の手順 3）とされていたので、Editor の process の環境変数 `SAMPLEGAME_CONTENT__RUNTIMEMODE=addressables` を round の開始時に送る `eval` で置く形にした（入口の判定表の `ExplicitSetting` の環境変数の層。file を書かず、process と一緒に消える。Game を差し替えた時に直すのは driver の 1 箇所だけ）。各観測点と record の先頭に値を書く。harness の確認で、全ての round の観測点で gate の予約なし・非 D 0 件（Game が directory を登録していない）、基盤の case の後の `git status` が空だった。
  - **`.gitattributes` の 1 行:** §3 の注記のとおり。AC6 の `git diff --stat` に出る（§3 の表の外の file）。
  - **implementation base からの差に develop の merge が入る:** owner の指示で Phase B の開始時に `develop`（`bbecda5f`）を merge した（`62122836`。AGENTS.md と workflow の文書 4 file）。AC6 の `git diff --stat <implementation base> <implementation head>` には、この merge の 4 file（`AGENTS.md`、`.agents/skills/osm-workflow/references/` の 3 file）も出る。Phase B の commit が変えた file は `git diff --stat 62122836 <implementation head>` で読む。
  - **2 回目の develop の merge:** Phase B の記録の後、PR が `develop` と競合したので、owner の指示で動作確認の前に `develop`（`61a1b6ad`、S4-3b の merge）を merge した（`d7b9dc99`）。競合は `tools/Harness/tests/ScenarioDriver.Tests.ps1` の 1 file で、driver の走査の一覧と `-DryRun` の test を両方残した。S4-3b は Play の入口（`PlayEntryInterceptor`、`ContentOriginSettings`、`ContentAcquireLauncher`）と Distribution を変えるので、merge の後に機械検査と harness の確認（`b4`）を取り直した。Phase B が変えた file は `git diff --stat 62122836 9f9762d7` と、この merge の競合の解消（上の 1 file）で読む。
  - **Unity の終了 stall の扱い:** harness の確認の Build の batch で、XML の完成の後に Unity が終わらない既知の stall が 2 回出た（b1・b3）。README の停止規則の条件（command line が検証用の checkout の project、作成が run の開始より後、親がその run の `run-tests.ps1` の pwsh）を確かめて CIM で止め、`stall-note.txt` を run の証拠に添えた。判定 C の測定の run でも起こりうる（AC8 の既知の受容 (3) と同じ事象）。
- harness の確認（§4 の手順 4。B の session の record で、判定の入力にしない）: RunId `b1`（Build・Clean-1）、`b2`（Build と 5 種を 1 つずつ）、`b3`（Build・CompileNoKeep-1・CompileInPlay-1）。途中で直した harness の誤りは 4 つ（build の後に root の object が偽 null になり `TryCreate` が null と読んだ → 読み直す。schema 2 の entry に file の GUID と local file id が無く製品の照合が登録を拒んだ → 製品の adapter と同じ取り方。trigger の comment が置き換え対象の行を重ねて書いていて probe が拒んだ → comment を直した。拒まれた trigger と変化の無い戻しの後に reload を 600 秒待った → probe の失敗で止める）。最終の確認は `157bdd04`（b2 の Build・Clean・KeepNoReload・KeepEnterReload）と `9f9762d7`（b3 の Build・CompileNoKeep・CompileInPlay）で、両者の差は trigger の comment と driver の待ちだけ。手順 4 の 6 項目:
  - (1) 主 2 と対照 3 の trigger: Play の中で compile と domain reload が起き、Play が続いた（reload の行の `playing` が真、heartbeat の `compiling` が真、Or の domain id が Ot と違い `isPlaying` が真）。
  - (2) reload の行・heartbeat・log の行: test の asmdef の `[InitializeOnLoadMethod]` から書けた（全ての reload で reload の行、round の間ずっと heartbeat）。
  - (3) reload をまたいだ読む `eval`: 主 1 の Play 1 と Play 2、`Clean` の O8、対照 3 と主 2 の Or と戻しで通った。
  - (4) 入口の設定: 上の環境変数で Game は directory を登録せず（全ての観測点で gate の予約なし・非 D 0 件）、tracked の file を書かなかった。Game の起動の Error・Exception（数える区間の外）: Play 1 の起動で `ArgumentOutOfRangeException`（b2 の Clean-1・KeepNoReload-1。b2 の KeepEnterReload-1 と b3 では出ず）、Play の中の compile の後に Play を出る時に `InvalidOperationException: UICommon was disabled before its panel became ready.`（b3 の対照 3 と主 2 の両方。§2.2 の (j) の事象の区間の外の、exit の送りから O4 まで）。どちらも数える区間の外なので、添えるだけで足りると判断した（出所は推測しない）。DebugStudio に繋がらない Warning が Play ごとに出る。
  - (5) log の行と Editor の log: 操作と観測点の印を両方に書き、reload の前後で record の log の行が続くことを見た。reload の間に driver の読む `eval` が残す `Main thread operation timed out` の Error（b2 の Clean で 3 件）は、reload の待ちの最初の 30 秒に `eval` を送らないようにした後（b3）は出なかった。log の行と Editor の log の重なりと欠けの照合（穴を Editor の log で埋める範囲）は判定 C が行う。
  - (6) reload の後の native の一覧の root: 読めた（同定不能 0 件）。
  - 基盤: 全ての case の `case-end` の `base` が `ok`、隔離なし。Script Changes While Playing の run の元の値は 2 で、0 にした round の後に毎回 2 に戻った。
  - merge の後（`d7b9dc99`）の `b4`（Build・Clean-1・CompileInPlay-1）: 3 case とも `base` が `ok`。Build の batch で終了 stall が 1 回出て停止規則で止めた（`stall-note.txt`）。Clean-1 と CompileInPlay-1 は `b2`・`b3` と同じ流れになった（入口の環境変数で Game の登録なし、登録・読み込みの成功、解除で native 0 件、CompileInPlay の trigger で Play の中の reload、record の終了行 `completed=true`）。Play を出る時の `UICommon was disabled before its panel became ready.` も b3 と同じく出た。Script Changes While Playing は 2 に戻った。
- 機械検査（`9f9762d7`）: `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1` は 16 executed、0 failed（本書の `-DryRun` の test と走査を含む）。`tools/contract-audit.ps1` は errors 0。`tools/docs-audit.ps1` は検査 1・2 に違反なし（警告 2 件は他の HANDOFF の harvest の時期）。merge の後（`d7b9dc99`）は同じ test が 18 executed、0 failed（S4-3b の 2 件が加わった）、contract-audit は違反なし、docs-audit は検査 1・2 に違反なし。
- 全 EditMode 回帰（§4 の手順 5、AC8）: 主の checkout の `9f9762d7` で `pwsh tools/run-tests.ps1`（`-OutputRoot TestResults/s44c-b-regression`）。XML の root result `Passed`、total 2758、passed 2697、failed 0、inconclusive 25、skipped 36。XML の完成の後に Unity が終わらない既知の stall が出たので、README の停止規則の条件（command line がこの checkout の project、作成が呼び出しの後、親がこの `run-tests.ps1` の pwsh、log が 3 分以上止まり thread が 2 本以下）を確かめて CIM で止め、`stall-note.txt` を出力に添えた。このため `step.json` は `status=failed`・`exitCode=1` になった（AC8 の既知の受容 (3) の事象。結果は XML で読む）。この後に develop を merge したので（下の「2 回目の develop の merge」）、AC8 の回帰は判定 C が GO 候補 head で取る。回帰の Unity の log に spike の印（`[s44c]`）と spike の Error は無かった（`[InitializeOnLoadMethod]` は印が無いので何もしなかった）。
- 未実行: driver の測定の run（Build と 15 の round）と判定（判定 C の実行担当）。
- implementation head commit: `d7b9dc99`（Phase B の実装の最後は `9f9762d7`、その後に develop の merge）
- Phase B 担当・モデル・ベンダー: Claude Code の session（Anthropic、Claude Opus 5.5）。

### 動作確認

- 対象 head: implementation head `d7b9dc992afe2584854f9d9328c6a2ef669add84`（基盤の検証用の checkout X。run の後の X の HEAD も同じ SHA で、`git status` は空）。引き継いだ commit は `05418042`（implementation head から本書だけの差）。開始時の照合で、PR #226 の状態ブロックの `引き継ぐ commit` が `98d1d0bb` のままだった（`05418042` は origin に push 済みで、`98d1d0bb` からの差は本書 §0 の進行役の 5 行だけ）。状態ブロックの更新は進行役の担当（§0）なので、引き継いで進めた。
- 条件ごとの実行担当・環境・実行したコマンド: 全ての条件を 1 人の実行担当で行った（動作確認の新しい session。B の session ではない。担当は末尾）。この PC、Unity 6000.6.9f1、Windows 11（10.0.26300）。開始時に Unity の process は無かった（同じ PC で別のスライスの session が動いていたが、Unity は起こしていなかった）。主の worktree の PowerShell から `Start-Process` で切り離して `& ./tools/s44c-registration-lifetime.ps1 -RunId oc1 -Commit d7b9dc992afe2584854f9d9328c6a2ef669add84 -Only Build,Clean-1,KeepNoReload-1,CompileNoKeep-1,KeepEnterReload-1,CompileInPlay-1`。2026-11-30 07:16:03〜07:47:25（JST）、driver の exit 0、終わりの行 `[s44c] done`。`Build` は Unity の batch（round の D を作る第 1 process）で、§0 の票の指定どおりに含めた。
- 生の観測（出力、事前・事後の観測。合否は書かない）と保存先・状態:
  - `Build`: XML の root は `Passed`、total 1（07:16:58 に完成）。XML の完成の後に Unity が終わらず、3 分 45 秒後も残った。README の停止規則の条件（command line が X の project、作成 07:16:06 が run の開始より後、親がこの run の `run-tests.ps1` の pwsh、thread 1 本、CPU 時間が増え続ける）を確かめて 07:21 に CIM の `Terminate` で止め、`stall-note.txt` を Build の runner の出力に添えた。driver の build の要約は `status=passed`、`terminationConfirmed=true`（強制終了した取得なので自然終了の証明ではない）。第 1 process の値: `identity`＝`s44c-oc1`、`target`＝`StandaloneWindows64-Player`、`tryCreate`＝真、`built`＝真、`problems` は空、lock の名前 2 つ。
  - 5 つの round の全てで: `case-end` の `base` が `ok`。`restore` で `gitStatusSame`・`headSame`・`indexClean` が真。Editor の終了は `signaled=true`、`exitCode=0`、`forced=false`。record の終了行が `completed=true`、`stoppedAt` は空。round の要約の全ての段が `ok`（`stoppedAt` は空）。全ての観測点で native の一覧が `listed=true`、`other=0`、`unknown=0`。Play の入口の環境変数の値 `addressables` を record に書いた。全ての round の O0・O1 で gate の予約なし・一覧 0 件・lock 2 つとも `opened`。Script Changes While Playing の run の元の値は 2（`script-changes-original`）、Compile の 2 つの round は始めに 0（読み直し 0）、全ての round の終わりに 2（読み直し 2）。
  - 観測点の値（一覧の総数 / gate の予約 / lock）:
    - `Clean-1`: O2 1（D）/ あり（`isD`）/ 共有違反、O3・O4・O5 0 / なし / opened、Lpre-O5 `acquired`、N `success`、O6 1 / あり / 共有違反、Oh・O7・Og 0 / なし / opened、L・Lg `acquired`。O8 の前の `RequestScriptReload` で reload の行（`playing=false`）と domain の変化が出て、O8 は新しい domain で読めた（0 / なし / opened）。
    - `KeepNoReload-1`: O2 1 / あり / 共有違反、保留つきで残した後の O4・O5 1 / あり（保留 `pendingRollback=true`）/ 共有違反、Lpre-O5 `rejected`（`RevisionBusy`、直前・直後の一覧 1）、N `success`、O6 1 / あり / 共有違反、Oh・O7・Og 0 / なし / opened、L・Lg `acquired`。reload の行なし（domain は round を通して 1 つ）。
    - `CompileNoKeep-1`: O3・Ot 0 / なし / opened。trigger の後に reload の行（`playing=true`、`willChangePlaymode=true`）、heartbeat の `compiling=true` が 2 行、Or の domain が Ot と違い `isPlaying` 真。Or 0 / なし / opened、Lpre-Or `acquired`。O5 0、Lpre-O5 `acquired`、N `success`、O6 1 / あり / 共有違反、Oh・O7・Og 0、L・Lg `acquired`。戻しの後に reload の行（`playing=false`）、O8 は新しい domain で 0。
    - `KeepEnterReload-1`（固定 patch。観測点の `enterPlayModeOptions` が `None`）: Play 1 に入る時に reload の行（`playing=false`、`willChangePlaymode=true`）と domain の変化、O1 は新しい domain で 0 / なし / opened。O2 1 / あり / 共有違反、保留つきで残した後の O4 1 / あり（保留あり）/ 共有違反。Play 2 に入る時に reload の行と domain の変化、O5 0 / なし（保留なし）/ opened、Lpre-O5 `acquired`、N `success`、O6 1 / あり / 共有違反、Oh・O7・Og 0、L・Lg `acquired`。
    - `CompileInPlay-1`: O2 1 / あり / 共有違反、token ごと残した後の Ot 1 / あり / 共有違反。trigger の後に reload の行（`playing=true`、`willChangePlaymode=true`）、heartbeat の `compiling=true` が 2 行、Or の domain が Ot と違い `isPlaying` 真。Or 0 / なし / opened、Lpre-Or `acquired`。O4・O5 0、Lpre-O5 `acquired`、N `success`、O6 1 / あり / 共有違反、Oh・O7・Og 0、L・Lg `acquired`。戻しの後に reload の行（`playing=false`）、O8 は新しい domain で 0。
  - record の log の行の Warning・Error・Exception: 全ての round の Play ごとに DebugStudio に繋がらない Warning。Compile の 2 つの round で、Play の中の reload の後の Play 1 を出る時（`exit-1` の送りから O4 の間）に `InvalidOperationException: UICommon was disabled before its panel became ready.` が 1 件ずつ（thread 2）。それ以外の Error・Exception は record に無い。`ArgumentOutOfRangeException` は Editor の log にも無かった。
  - Editor の log: 各 round に `[s44c]` の印の行（47〜65 行）。全ての round で、最後の印 `[s44c] finish` の後の Editor の終了の途中（`CodeReloadManager destroyed` の後）に、`Pipeline: unhandled error serving POST /api/exec: System.ObjectDisposedException`（`HttpListenerResponse`。終了の `eval` は `answered=false`）が 1 件。Phase B の `b2`（Clean-1 と KeepNoReload-1 を除く 3 つ）と `b4`（2 つとも）の Editor の log にも同じ行がある（§6 の Phase B の記録には書かれていない）。
  - 保存先・状態: この PC の基盤の run の root（scenario `s44c`、RunId `oc1`。`driver.jsonl`、`base/`（Build の runner の出力と `stall-note.txt` を含む）、`evidence/<case>/1/`）。未保存（Artifact Storage には上げていない。evidence bundle は判定 C が作る）。
- 検証経路の期待と違う観測と、B への差し戻し: なし（§5 の検証経路と §4 の手順 4 の (1)〜(6) の期待と違う観測は無かった）。B へ差し戻さない。上の Build の終了 stall は §5 の「止まった時の回復」(1) の既知の事象、`UICommon` の Exception は Phase B の記録（§6 の (4)）と同じ区間の物、Pipeline の `ObjectDisposedException` は `[s44c] finish` の後の Editor の終了の中の物として、観測だけを書いた。B の session の record（`b1`〜`b4`）は比較の参照にだけ読み、観測には入れていない。
- `未実施` の条件と理由・担当: なし。
- 判定 C との関係: 対象 head は今の implementation head。各 round の種類を 1 回ずつ走らせただけで、§5 の判定必須の測定の run（`Build` と 15 の round）の代わりにはならない。
- 動作確認 担当・モデル・ベンダー: Claude Code の新しい session（Anthropic、Claude Opus 5.5）。独立性制約あり（B と同じ model、owner 受容）。

## 7. Phase C

### 発見 C（1 回目。B への差し戻しなし）

- 種別: 発見 C。GO の判定はしない。
- 使用した入力: implementation base `9bb745da` から implementation head `d7b9dc99` までの、commit で固定した差分（git で読んだ。evidence bundle は作っていない。判定 C が作る）。開始時の照合: 渡された SHA `8115ebaf` と HEAD が一致し、作業ツリーは clean。implementation head は HEAD の祖先で、HEAD までの差は本書だけ。PR #226 の状態ブロックの `引き継ぐ commit`（`8115ebaf`）と implementation base / head（`9bb745da` / `d7b9dc99`）も一致した。
- 差分の範囲: base からの差には 2 回の develop の merge（workflow の文書と S4-3b の製品の code）が入る。Phase B の実効の差は `git diff --stat d7b9dc99^2 d7b9dc99`（merge した develop との差）で読み、§3 の 6 file と Spikes の folder の `.meta`、`.gitattributes` の 1 行、本書、program の 2 行（S4-4c の 2 つの行）の 14 file だけだった。製品の code・設定・asmdef は 0 件（AC6 の file の側）。`ScenarioDriver.Tests.ps1` の merge の解消は、S4-3b の driver と本書の driver を走査の列に両方残し、本書の `-DryRun` の test を足しただけ。
- 構造適合（§3 との照合）:
  - file・namespace・配置: §3 のとおり（`OneStarMaker.Tests.Editor.Spikes.RegistrationLifetime`、test の Editor の asmdef、`tools/` の driver と patch）。新しい asmdef・asmdef の参照・公開 API は無い。spike の型は internal（`LifetimeBuilds` は `[Test][Explicit]` の test の class）。SampleGame を参照せず、Game の入口の値は driver の環境変数 1 箇所にだけある（§2.10）。
  - 行数: `LifetimeProbe.cs` は 642 行（予想 450）。§3 は 500 を超えても分けないと決めており、超えた分は record の書き手（`LifetimeRecord`）と最小の JSON の書き手（`LifetimeJson`）を同じ file に置いたためで、`LifetimeBuilds` も使う。独立した変更理由の混在ではなく、Phase D に消すので分けなくてよいと読んだ。`ScenarioDriver.Tests.ps1` は +22 行（予想 +約 20）。
  - 依存: 製品の internal は呼ぶだけで写していない（`TryNormalize`、`IsSharingViolation`、`AcquireRead`、`DeferRollback`、`TryUnregisterAll`）。複製は lock の root の path だけで、製品の `RevisionProcessLease.cs:48-49` と同じ値だった。gate の private の名前（`_registration`、`Registration._layers`、`Layer.Identity`・`Target`・`Path`）は今の製品の名前と合う（`ContentRevisionGate.cs:13`・`:198`・`:221-223`）。合わなければ「予約あり・中身不明」に落ちる（§2.1）。
  - 単体テスト: 判定を持たないので無い（§5 のとおり）。driver の offline test は AC7 の 1 つ。
- 契約・制約（§2.10 と常時契約）: 3 つの `.cs` の先頭に `#nullable enable`。C# の `record` 型なし。`Task.Delay`・`Thread.Sleep` なし。破棄されうる `UnityEngine.Object`（texture、`BuildContentRoot`、`BuildReport`、`LoadMainAssetAtPath` の戻り値）は `== null` / `!= null` で判定している。`?.`・`??` を使う相手は `FieldInfo`・`ContentDirectoryLayers`・`ContentDirectoryException` などの managed の型だけ。`GetInstanceID` なし。`[InitializeOnLoadMethod]` は try/catch で包み、`SessionState` の印が無ければ即座に戻る。driver は `Scenario.psm1` だけを import し、process・checkout・patch・証拠の退避を自分で書かない（走査 0 件）。tracked の file を書くのは probe の trigger の 1 file だけ（§2.9 の例外）で、round の開始時の bytes を `SessionState` に持ち、driver が送る前に「戻す要あり」にして後始末でも戻す。
- 凍結した失敗経路との照合（§2.1 の語・§2.2 の列・§2.2 の (a)〜(o)）:
  - 5 種の round の操作の列は、driver の `$rounds` の段の順が §2.2 の表と一致した（Lpre の位置、`Gc`（強制の GC → Og → Lg）が O7 の後だけ、掃除と O8 が答えの後、`Clean` の O8 の前の `RequestScriptReload`、Compile の 2 つの round の Ot・Or・戻し）。load は Play 1 の登録の後だけ。
  - 観測点は §2.1 の項目を全て書く（設定 3 つと Script Changes While Playing、native の一覧の取得の成否と 4 つの数と handle ごとの root、gate の予約とその層の値と `isD`、`HasPendingRollback`、2 つの lock の生の排他の open と存在、token を持つ時だけの texture の `!= null`）。同定不能は `GetRootAssets` の例外・null・1 件でない時で、§2.1 の定義どおり。
  - 「保留つきで残す」は token を離してから `DeferRollback`、「token ごと残す」は何も離さず保留も作らない（§2.1）。N が拒まれた時は `_layers` が残らず、解除は `no-registration` で L へ進む（§2.5 の L の「解除せずに L を呼んだ結果」）。N の解除の失敗は値として書き、列を止めない（C の材料が残る）。
  - 数える区間の境界は、操作と観測点の `-begin`・結果の行、事象の送りの直前の `event-send` の行で record に残り、同じ印が `[s44c]` で Editor の log にもある（(j) の穴を埋める位置）。probe 自身の失敗（`outcome=exception`）だけが列を止め、製品の失敗は値として書く（(h)・(i) の区別の材料）。
  - (d) の汚染の判定の材料（非 D の handle、identity か path が D でない予約）は観測点ごとにある。(a)・(b) の材料（domain id）は全ての行にある。(c) の材料（設定）は全ての観測点にある。
  - Script Changes While Playing は run の元の値を `driver.jsonl` に 1 回だけ書き、各 round の始めに違えば戻し、全ての round の終わりに戻して読み直す（§2.11）。続きの run（`-Only`）でも同じ run の root の値を読む。
- 現在の問いを阻害する findings: なし。
- 阻害しない観測と、判定 C への読み方の申し送り（どれも凍結した条件・常時契約に違反しない）:
  - **DC-1（AC5 の head と run id）:** round の record の先頭の `runId` と `head` は、round の process が自分で取った値ではなく、driver が `first.json` から渡した値の写しで、第 1 process の値と必ず同じになる。round が第 1 process と同じ commit で走ったことは、基盤が保証している（続きの run で対象の commit が違えば run の印の照合で拒む `ScenarioRun.psm1:124`、case の前と後の HEAD を対象の commit と照合する `Scenario.psm1:361-364`・`:422`）。判定 C は AC5 の head を、record の先頭と一緒に `driver.jsonl` の `run-start` の `commit` と、各 case の `head` の failure が無いことで読む。D の digest は round の開始時に取り直した値（`digest`）と写しの値（`firstDigest`）が並ぶので、照合として意味がある。
  - **DC-2（AC6 と `.gitattributes`）:** AC6 の「§3 の file」の外の `.gitattributes` の 1 行は、§3 の patch を `core.autocrlf` の checkout で当てるのに要る物で、B が B 適応として §3 の注記と §6 に記録した（`PlayerOverlayEdits/*.patch` の行と同じ理由）。製品の code・設定・tracked の asset ではなく、Phase D に patch と一緒に消す。N3 の主張（製品を変えず、実験の物を残さない）を崩さないので、AC6 はこの 1 行を含めて読む。Phase D の削除の確かめ（§4）にこの行を含める。
  - **DC-3（Editor の log の終了の中の Error）:** 動作確認の全ての round で、`[s44c] finish` の後の Editor の終了の中に `Pipeline: unhandled error serving POST /api/exec: System.ObjectDisposedException` が 1 件出た（§6 の動作確認）。round の record の終了行の後で、数える区間の外にあるので、§2.2 の (j) のとおり全件を時刻と一緒に添えるだけにし、数えない。§2.5 のとおり、終了行の後の Editor の終わり方は答えにも基準にも使わない。
  - **DC-4（Play を出る時の `UICommon` の Exception）:** Compile の 2 つの round の `exit-1` の送りから O4 の間の `InvalidOperationException: UICommon was disabled before its panel became ready.` は、Play を出る操作の中の物で、§2.1 の数える区間（定めた操作・観測点・事象の区間）の外にある。対照 3 にも主 2 にも出るので、全件を添えるだけにする（§6 の Phase B の判断と同じ）。
  - **DC-5（harness の時間だけの nit）:** 後始末の trigger の戻しは、書き換えが起きていないのに「戻す要あり」が残った時（送った書き換えの応答が失われ、probe が書く前に止まった時）、変化の無い戻しの後に reload を 600 秒待ってから失敗する。record の列はそれより前に止まっていて答えに関わらないので直さない。
- 後続スライスへ移送する findings: なし。
- 実行したテストコマンドと `-Filter`、対象を選んだ理由: offline の機械検査だけ（主の checkout の `8115ebaf`。implementation head と本書だけが違う）。`pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`、`pwsh -NoProfile -File tools/contract-audit.ps1`、`pwsh -NoProfile -File tools/docs-audit.ps1`。Unity は起こしていない（構造・契約・失敗経路のレビューに要らず、明確な差し戻しも無かった）。
- テスト結果: `ScenarioDriver.Tests.ps1` は 18 executed、0 failed（本書の `-DryRun` の test と走査を含む）。contract-audit は `errors=0 warnings=0`（検査 1〜9）。docs-audit は検査 1・2 に違反なし（警告 2 件は他の HANDOFF の harvest の時期）。
- 判定必須のうち未実行: 全て（§5 の (1) driver の測定の run（`Build` と 15 の round）、(2) 全 EditMode 回帰（AC8）、(3)・(4) は判定 C が GO 候補 head で取り直す）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: Unity の上の振る舞いは読んでいない（動作確認の観測（§6）は参照にだけ読んだ）。log の行と Editor の log の重なりと欠けの照合（§2.1 の log の行、§6 の (5)）は判定 C が行う。
- 担当・モデル: Claude Code の新しい session（Anthropic、Claude Opus 5.5）。独立性制約あり（B と同じ model、owner 受容）。

### 判定 C の実行（生の結果だけ。合否・GO・答えは判断担当が書く）

- 対象 head: GO 候補 head ＝ implementation head `d7b9dc992afe2584854f9d9328c6a2ef669add84`。引き継いだ commit は `707a45f5`。開始時の照合で、渡された SHA と HEAD が一致し作業ツリーは clean、implementation head は HEAD の祖先で差は本書だけ、PR #226 の状態ブロックの `引き継ぐ commit` と implementation base / head も一致した。開始時に Unity Editor は無かった（Unity CLI の `--internal-identity-serve` の process だけ）。この PC、Unity 6000.6.9f1、Windows 11（10.0.26300）。
- (1) driver の測定の run: 主の worktree から `Start-Process` で切り離して（sandbox 外）`pwsh -NoProfile -File tools/s44c-registration-lifetime.ps1 -RunId jc1 -Commit d7b9dc992afe2584854f9d9328c6a2ef669add84`。2026-11-30 08:02:42〜09:23（JST。最後の `case-end` 09:23:10、終わりの行 `[s44c] done`）。checkout X は基盤の既存の物を使い（`action=use`）、run の後も HEAD は同じ SHA、`git status` は空。
  - `case-end` の `base`: `Build` と 15 の round（`Clean`・`KeepNoReload`・`CompileNoKeep`・`KeepEnterReload`・`CompileInPlay` の各 1〜3）の 16 件とも `ok`。`quarantine` の行なし（`priorQuarantines` も空）。`restore` の 16 行とも `gitStatusSame`・`headSame`・`indexClean` が真、`base/` の `after.status.txt` の 16 件とも空。
  - Editor の終了（`process-exit`）: 15 の round とも `signaled=true`、`exitCode=0`、`forced=false`。record の終了行: 16 件とも `completed=true`、`stoppedAt` は空。round の要約の `stoppedAt` も 15 件とも空。
  - Script Changes While Playing: run の元の値 2（`script-changes-original`）。Compile の 6 つの round は始めに 0（読み直し 0）、全ての round の終わりに 2（読み直し 2）。
  - `Build`: XML の root `Passed`、total 1（08:03:42 に完成）。XML の完成の後に Unity が終わらず、README の停止規則の条件（command line が X の project、作成 08:02:46 が run の開始より後、親がこの run の `run-tests.ps1` の pwsh で、その親がこの担当の起こした driver、thread 1 本、30 秒で CPU 時間が増えた）を確かめて 08:08:20 に CIM の `Terminate` で止め、`stall-note.txt` を Build の runner の出力に添えた。build の要約は `status=passed`、`terminationConfirmed=true`。第 1 process の値: `identity`＝`s44c-jc1`、`target`＝`StandaloneWindows64-Player`、`tryCreate`＝真、`built`＝真、`problems` は空、lock の名前 2 つ。
- (2) 全 EditMode 回帰（AC8）: 主の worktree（HEAD `707a45f5`。GO 候補 head との差は本書だけ）から `Start-Process` で切り離して（sandbox 外）`pwsh -NoProfile -File tools/run-tests.ps1 -OutputRoot TestResults/s44c-jc-regression`（空 filter）。2026-11-30 09:23:44 開始、XML の完成 09:52:18、runner の終わり 09:57:15。XML の root result `Passed`、total 2848、passed 2787、failed 0、inconclusive 25、skipped 36。XML の完成の後に Unity が終わらず、停止規則の条件（command line がこの checkout の project、作成 09:23:45 が runner の起動より後、親がこの担当の起こした `run-tests.ps1` の pwsh、thread 1 本、30 秒で CPU 時間が増えた）を確かめて 09:57:14 に CIM の `Terminate` で止め、`stall-note.txt` を出力に添えた。`step.json` は `status=failed`、`exitCode=1`、`failure` は「Inconclusive のテストがあります」の 1 行、`process.exitCode=0`（`Terminate` による）。回帰の `unity.log` に `[s44c]` の印、spike の型名（`RegistrationLifetime`・`LifetimeProbe`・`LifetimeTrigger`）、`error CS` はどれも 0 件。
- (3) `pwsh -NoProfile -File tools/Harness/tests/ScenarioDriver.Tests.ps1`（主の worktree、`707a45f5`）: 18 executed、0 failed。
- (4) `pwsh -NoProfile -File tools/docs-audit.ps1`: errors 0、warnings 2（他の HANDOFF の harvest の時期）、検査 1・2 に違反なし。`pwsh -NoProfile -File tools/contract-audit.ps1`: errors 0、warnings 0（検査 1〜9）。
- evidence bundle: 20 file。run `jc1` の run の root（`driver.jsonl`、`base/`、`evidence/` の 1876 file）を 1 つの zip と file ごとの bytes・SHA-256 の一覧、回帰の `results.xml`・`step.json`・`unity.log`・runner の標準出力・`stall-note.txt`、driver の標準出力、(3)・(4) の出力、base..head の完全 diff・stat・name-status と merge した develop からの stat、実行記録、`MANIFEST.json`。取得案内の所在と状態は §0 の evidence bundle の欄（ローカル固定済み（未昇格）、送信側の別 process の fetch・hash の照合・閲覧は確認済み）。
- 判定必須のうち未実行: なし（(1)〜(4) を GO 候補 head で取った）。照合と判定は判断担当。
- 担当・モデル: Claude Code の新しい session（Anthropic、Claude Opus 5.5）。独立性制約あり（B と同じ model、owner 受容）。

### 判定 C の判断

- 結論: **GO**。両方の事象でスパイクの答えは **A（reload が全て消す）**。F は付かない。印「process の間で観測が違う」は付かない。
- 対象と開始時の照合: GO 候補 head ＝ implementation head `d7b9dc992afe2584854f9d9328c6a2ef669add84`（判定 C の実行と同じ head）。引き継いだ commit は `32fbf19d`。渡された SHA と HEAD が一致し作業ツリーは clean、implementation head は HEAD の祖先で差は本書だけ、PR #226 の状態ブロックの `引き継ぐ commit` と implementation base / head も一致した。
- 使用した入力: 判定 C の実行の evidence bundle を、取得案内（§0）でこの session から fetch した（全 entry の検証を通過。受け手の session での取得確認はこれで成立）。run `jc1` の zip を展開した複製だけを読んだ。
- 照合の方式（§5）: 判定 C の offline 実行。入力は JSONL と text の file だけで、network・資格情報に触れない。期待値は §5 の導出の規則どおり（対照は AC2、事象の前の条件は AC3・AC4、答えと判定の順と F は §2.5、D の値は第 1 process の record）。数える区間は record の行の順と、Editor の log の印の行の位置で決め、時刻は使っていない。Editor の log は reload の穴（Unity の `Reloading assemblies` か `Begin MonoManager ReloadAssembly` の行から spike の `[s44c] reload` の印まで）だけを使った。
- 合成の fixture（原記録より先に通した）: §5 の反例 (1)〜(9) に、A の錨 2 つ（主 1・主 2）と未判定の錨 2 つ（Play 2 の入口で reload が無い、非 D の handle）を足した 13 件。全件が期待どおりで、どれも A・B・C・未判定のちょうど 1 つに分かれた（(1) B・H「Oh まで開けない」、(2) B・F（確証）、(3) B・R「不明」、(4) B・X＝2、(5) B、(6) B・F（確証）が Lpre-O5、(7) B・N「成功だが確認できない」、(8) C・N「成功だが登録が無い」、(9) B）。途中で、fixture (4) の Error を O1・O5 の観測点の区間の中に置いて X が 3 になった。照合は規則どおり（観測点の区間は数える区間）で、fixture の置き場所の誤りとして事象の送りの直後へ置き直した。照合の規則は変えていない。
- 判定の順（§2.5）の (1) 未判定の条件: どれにも当たらない。
  - AC1: 第 1 process の record に build の成功（`Succeeded`）、出力の棚卸し（名前・size・sha256）と digest（`first.json` の値と同じ）、root（schema 2、`BuildIdentity` `s44c-jc1`、`Target` `StandaloneWindows64-Player`、entry `LifeTex` 1 つ）、`TryCreate` 真、lock の名前の差 2 つ、fixture の folder を消した後の存在なし、process の前後の `git status --porcelain` が同じ（両方空）、終了行 `completed=true`。基盤の `after.status.txt` も空。
  - AC5: 15 の round の record の全てに開始行があり、Unity 6000.6.9f1、OS の版、`StandaloneWindows64` の `Player`、round の種類、run id `jc1` と head が第 1 process と同じ（`driver.jsonl` の `run-start` の `commit` も同じ SHA で、全ての `case-end` の `head` が同じ SHA、`failure` は空。DC-1 の読み方）、round の開始時の digest と写しの digest が第 1 process と同じ、lock の 2 つの名前の file がある。全ての O0・O1 で一覧の取得が成功して総数 0・gate の予約なし（P0）。
  - (a)〜(d): 主 1 は 3 process とも O4 と O5 の domain id が違い、主 2 は Ot と Or の domain id が違い Or の `isPlaying` が真。予期しない reload は無い（domain id が変わった観測点は、`Clean` が O8、`KeepNoReload` が無し、`CompileNoKeep`・`CompileInPlay` が Or と O8、`KeepEnterReload` が O1 と O5 で、9 process・6 process とも round の定義どおり）。設定は全ての観測点で round の定義どおり（`KeepEnterReload` は `enterPlayModeOptions` が `None` で Domain Reload 有効、他は `DisableDomainReload`。Compile の 2 つの round は O0〜Og の Script Changes While Playing が 0）。非 D の handle と、identity か target が D でない gate の予約は、全ての観測点・Lpre と L の直前直後の一覧・N の後の一覧で 0 件。
  - 主の round の事象の前の条件（AC3・AC4）: 主 1 は 3 process とも O0 → O1 で reload、O1 を読めた、離すが成功、O2 と O4 が同じ domain、O4 で一覧 1 件（D）・2 つの lock が `sharing-violation`・保留 真・gate の予約あり。主 2 は 3 process とも O2 と Ot が同じ domain、Ot で一覧 1 件（D）・`sharing-violation`・保留 偽・gate の予約あり・texture `!= null`・設定 0。事象の送りより前の操作（load を含む）の失敗なし。
  - record の切れ目と reload の待ち: 16 の record の全てに終了行（`completed=true`、`stoppedAt` 空）。`driver.jsonl` に `reload-wait` と `quarantine` の行は無い。
  - AC2（対照）: 9 process の全てで終了行があり、操作が全て成功し、数える区間の Error・Exception は 0 件。`Clean` は O0・O1 が 0 件・`opened`、O2 が 1 件（D）・`sharing-violation`、O3 が 0 件・`opened`、O4・O5 が 0 件、Lpre が `acquired`、N の後の O6 が 1 件（D）、Oh が `opened`、L が `acquired` で Dispose `ok`、O7 が 0 件・`opened`、O8 の前に reload の行（`playing=false`）があり O8 は新しい domain で読めた。`KeepNoReload` は O4・O5 が 1 件（D）・`sharing-violation`・保留 真・予約あり、Lpre が `rejected`（`RevisionBusy`、直前・直後の一覧 1 件（D））、N の後の O6 が 1 件（D）・保留 偽、Oh `opened`、L `acquired`、O7 0 件・`opened`。`CompileNoKeep` は Ot が 0 件・`opened`、trigger の後に `isCompiling` 真の heartbeat が 2 行と reload の行（`playing=true`）、Or は新しい domain で `isPlaying` 真・0 件・`opened`、Lpre-Or と Lpre-O5 が `acquired`、Play 2 に入れた、N の後の O6 が 1 件（D）、Oh `opened`、L `acquired`、O7 0 件。`CompileNoKeep` の事象の区間の Error・Exception は 3 process とも 0 件（除外の基準は 0）。process の間の比較（各観測点の 4 つの数、lock、Lpre・L、保留、予約の有無、操作の成否と値、domain id が変わった観測点の位置、数えた Error の件数）は 3 種とも一致した。
- 判定の順の (2) 答えにできる失敗: 当たらない（事象の送りの後の操作の失敗なし、全ての record に終了行がある）。
- 判定の順の (3) 各問の答え（3 process とも同じ値。「reload の後」は主 1 が O5、主 2 が Or）:

| 問 | 主 1（`KeepEnterReload`、Play に入る時の reload） | 主 2（`CompileInPlay`、Play の中の compile の reload） |
|---|---|---|
| R | 消える（O5 の一覧の取得が成功、総数 0） | 消える（Or の総数 0。O4 の 4 つの数も 総数 0・D 0・非 D 0・同定不能 0） |
| H | 閉じる（O5 と Oh で 2 つの lock が `opened`。GC の後の Og も `opened`） | 閉じる（Or と Oh で `opened`。Og も `opened`） |
| N | 成り立つ（`success`、O6 の一覧が総数 1・D 1・同定不能 0）。N の解除は `unregistered` | 同左 |
| Lpre | 取れる（Lpre-O5 が `acquired`、Dispose `ok`、直前・直後の一覧は総数 0） | 取れる（Lpre-Or と Lpre-O5 の両方が `acquired`、Dispose `ok`、直前・直後の一覧は総数 0） |
| L | 取れる（`acquired`、Dispose `ok`。O7 の一覧は総数 0・D 0・非 D 0・同定不能 0、handle なし） | 同左 |
| F | 付かない（どの境界でも一覧に D と同定不能の handle が無い） | 付かない |
| X | 0（O0〜O7 の数える区間の Error・Exception 0 件。事象の区間 0 件、対照の区間（Play 1 に入る送りから O1）0 件、除いた物なし） | 0（数える区間 0 件。事象の区間 0 件、対照 3 の最大 0 件、除いた物なし） |

  - A の条件の照合: 両方の主の round の 3 process の全てで、操作の失敗なし、X 0、reload の後で N より前の全ての境界（主 1 は O5、主 2 は Or・O4・O5）で一覧の取得が成功し総数 0・gate の予約なし・保留 偽、全ての Lpre が取れて Dispose `ok`、H 閉じる、N 成り立つ、L 取れる、O7 で総数 0・予約なし・2 つの lock が `opened`。A と F が同時に出た record は無い。記録だけの値: Lg は全て `acquired`、掃除で外した handle は 0、O8 の一覧は総数 0。
- スパイクの答え: 主 1 **A**、主 2 **A**、全体 **A**。
- 数える区間の外の物（数えず、全件を添える）:
  - record の log の行の Exception: `InvalidOperationException: UICommon was disabled before its panel became ready.` が Compile の 2 つの round の 6 process に 1 件ずつ（`CompileNoKeep-1` 23:38:36Z、`-2` 23:44:12Z、`-3` 23:49:48Z、`CompileInPlay-1` 00:08:35Z、`-2` 00:14:13Z、`-3` 00:19:49Z。いずれも `exit-1` の送りから O4 の `observe-begin` の間。DC-4 と同じ）。他の Error・Exception は record に無い。Warning は Play ごとの DebugStudio に繋がらない 1 件（31 件）。
  - Editor の log: reload の穴（`Clean` 1 つ、Compile の round 2 つ、`KeepEnterReload` 2 つ。`KeepNoReload` は無し）に Error・Exception に当たる行は無い。印の前（Licensing の 2 行）と、`[s44c] finish` の後の Editor の終了の中（`Pipeline: unhandled error serving POST /api/exec: System.ObjectDisposedException`（`Clean-3` を除く 14 process）、`Failed to handle /api/exec request: Thread was being aborted.`、`abort_threads: Failed aborting id ...`、`KeepEnterReload-1` の `Curl error 42: Callback aborted`）だけにあり、どれも round の終了行の後か開始の前で、数える区間の外（DC-3）。終了の `eval` は 15 process とも `answered=false` で、未応答の `eval` は他に無い。
- 発見 C の申し送り（DC-1〜DC-5）の扱い: DC-1 は AC5 の head を上のとおり `driver.jsonl` と併せて読んだ。DC-2 は AC6 を `.gitattributes` の 1 行を含めて読んだ（Phase D の削除の確かめに含める）。DC-3・DC-4 は上のとおり数える区間の外として添えた。DC-5 の状況（変化の無い戻しの後の待ち）は run に出ていない。
- AC6: `git diff --stat d7b9dc99^2 d7b9dc99` は §3 の 6 file と Spikes の folder の `.meta`、`.gitattributes` の 1 行、本書、program の 14 file だけ（base からの stat は develop の 2 回の merge を含む）。16 の case の全てで `after.status.txt` が空、`restore` の `gitStatusSame`・`headSame`・`indexClean` が真、`priorQuarantines` が空。Unity の process は 15 の round で `signaled=true`・`exitCode=0`・`forced=false`、Build は停止規則で止めて `terminationConfirmed=true`。Script Changes While Playing は run の元の値 2、Compile の 6 round の始めに 0（読み直し 0）、全ての round の終わりに 2（読み直し 2）。Compile の round の O8 の値 0 は、終了行の後に driver が戻す前の値である。
- AC7: `ScenarioDriver.Tests.ps1` は 18 executed、0 failed（判定 C の実行の出力）。
- AC8: 回帰の XML の root result `Passed`、total 2848、passed 2787、failed 0、inconclusive 25（VFX と季節の Play の test 6 class）、skipped 36。(1) の受容は使っていない（failed 0）。spike の `LifetimeBuilds.FirstProcess` は `Skipped`（`Explicit`）。回帰の `unity.log` に `[s44c]`、spike の型名、`error CS` は 0 件。`step.json` の `failed` は既知の受容 (2)・(3)。
- 機械検査: `docs-audit` は errors 0（警告 2 件は他の HANDOFF の harvest の時期）、`contract-audit` は errors 0・warnings 0（判定 C の実行の出力）。
- 後続への写し（§2.5 の表で当たった行）: 「両方の事象で A」。この PC・Unity 6000.6.9f1・§2.2 の成果の範囲で、製品の層の口が持った登録を解除しないまま Play に入る時の domain reload か Play の中の compile の domain reload が起きると、reload の後（N より前）の native の一覧は 0 件、2 つの lock は排他で開け、gate の予約と保留は無く、削除の lease が取れ、次の登録は 1 件で成り立ち、解除の後も削除の lease が取れた。`ContentDirectoryLayers` の「static のままでよい」の前提は 2 つの事象にも当たり、巻き戻しの再試行の方式は変えない。S4-4b は、足した層の lease を Play の終わりまで保持する形（S4-4a の答え 2 の写し）で、reload の後の残りを考えなくてよい。13 章の「測っておらず S4-4」の文を測った範囲で置き換える（harvest）。言えるのは測った範囲の振る舞いまでで、handle を閉じたのがどの process か、reload の何が消したかは測っていない。上書きの 2 層・Scene の load・2 つ以上の directory・他の Script Changes While Playing の値へは広げない（§2.7）。
- 判定の evidence bundle: 照合 script（`verdict.py`、`fixtures.py`、補助 3 つ）、合成の fixture の期待と結果、原記録への照合の出力、判断の記録を、task `s4-4c-registration-lifetime` へ `evidence stage` した（12 file。ローカル固定済み（未昇格））。取得案内は `handoff-guides` の task 名の folder の `judgment-c-decision.md`。送信側の別 process の fetch で 12 file の SHA-256 が元と一致した。stage の時に、補助の出力の名前 `aux.txt` が Windows の予約名 `AUX` に当たって拒まれたので `aux-checks.txt` に改名した（判断の記録に書いた）。git には入れていない。
- C' の blind bundle: 同じ implementation base / head と同じ判定の生証拠から作り、task `s4-4c-registration-lifetime` へ `evidence stage` した（22 file。ローカル固定済み（未昇格））。中身は、A3 凍結の commit `9d470391` の本書の §1〜§5（§5.1 を除く）、本書の §6（Phase B の結果と動作確認）、base..head の完全 diff・stat・name-status と merge した develop からの stat、run `jc1` の run の root の zip と file ごとの bytes・SHA-256 の一覧、driver の標準出力、回帰の XML・`step.json`・`unity.log`・runner の標準出力・`stall-note.txt`、offline の (3)・(4) の出力、中身と実行したコマンドだけを書いた README、C' 用決定記録（1 巡目なので無し）。発見 C・判定 C の所見、本書の §0 と §7、判定 C の実行記録は入れていない（所見の語の走査で 0 件を確かめた）。取得案内は同じ folder の `cprime-blind.md`（所見を含まない独立の案内）。送信側の別 process の fetch で 22 file の SHA-256 が元と一致し、回帰の XML と run の zip を開けた。
- 判定必須のうち未実行: なし。
- 担当・モデル: Claude Code の新しい session（Anthropic、Claude Opus 5.5。判定 C の実行担当とは別の session）。独立性制約あり（B と同じ model、owner 受容）。

## 8. Phase C'

- 担当方式: AI。進行役が非対話の CLI（cursor-agent、`--mode=ask`）で新しい session として起こした。
- 種別と巡: 最終 C'（1 巡目。高コスト証拠は無い）。
- 受け取った決定記録の版: 版 0（blind bundle の `decision-record.md`。前巡の裁定なし）。
- 使用したblind audit bundle の取得案内・状態: §0 の C' blind bundle の欄の取得案内（`cprime-blind.md`）。進行役が 2026-11-30 に fetch し（全 entry の検証を通過）、中身を加工せずに C' の packet に置いた。packet には bundle の外の物として、run `jc1` の zip を展開しただけの写し、head の source の一部（spike の file、driver、基盤、spike が呼ぶ製品の層）の `git archive`、監査の規則の写し（`phase-c-prime.md` と `phases-and-handoff.md` の該当節）、指示書を足した。発見 C・判定 C の所見と本書は入れていない。
- 確認範囲・方法: 凍結した計画（§1〜§5）の §2.4・§2.5 で、run `jc1` の record を自分で読んで判定した。主 1・主 2 の 3 process ずつの観測点の全行、対照の `Clean-1`・`KeepNoReload-1`・`CompileNoKeep` の 3 process の Or と Lpre、9 つの対照 process の Lpre-O5、Build の record、`driver.jsonl`、主 1・主 2 の Editor の log の reload の穴（3 箇所）、全ての Editor の log の Exception の検索、回帰の XML の結果属性と `step.json`・`stall-note.txt`、offline の出力、diff の stat と name-status、`source/` の probe・gate・層。
- 判定: **GO**。主 1（`KeepEnterReload`）・主 2（`CompileInPlay`）とも **A**、全体 A。F は付かず、process の間の観測の違いの印も付かない。R は両方「消える」（reload の後の境界で `listed=true`・総数 0・D 0・非 D 0・同定不能 0）、H は「閉じる」（2 つの lock が `opened`）、N は「成り立つ」（`success`、O6 は総数 1・D 1）、Lpre は「取れる」（主 1 は O5、主 2 は Or と O5。Dispose `ok`、直前直後の総数 0）、L は「取れる」、X は 0（Compile の 6 process の `exit-1` から O4 の間の `UICommon was disabled before its panel became ready.` は数える区間の外、終了の後の `ObjectDisposedException` も区間の外）。AC1・AC5・AC7・AC8 を record と XML で確かめた。誤って A に見える道（一覧の取得の失敗、同定不能の root、別 identity、lock の取り違え、gate の field が読めない、reload が起きていない）は、この run では閉じていると読んだ。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし（A の写しは §2.5 が結論に添える移送で、欠陥の指摘ではない）。
- 残存リスク: 測った範囲の外（Player、上書き 2 層、複数の directory、Scene の load、Play を止めてから compile する設定、`RequestScriptReload` だけの reload、Editor の再起動、別の PC）は未測定。`UICommon` の例外は登録を残さない対照 3 にも同じ位置で出るので答えに入らない。SampleGame が Play の中の compile の後も動き続けるかは所有なしの別の問い。AC6 の照合コマンドの範囲に develop の merge が入る時の読み（スライス自身の差は `stat-merged-develop-to-head.txt`）と、`.gitattributes` の 1 行が §3 の表の外にあること（Phase D に patch と一緒に消す）を添えた。
- 監査できなかった範囲: Unity の再実行はしていない。`jc1-run-root.files.tsv` の SHA-256 と展開した bytes の全件照合はしていない。回帰の `unity.log` と `results.xml` は結果属性・failed・`[s44c]`・stall の記録だけを見た。Editor の log の reload の穴は主 1 の 1 process の 2 箇所と主 2 の 1 process の 1 箇所を開き、残りは検索だけ。対照の 2・3 の process は Lpre・Or・開始行と `case-end` で揃え、観測点の全行は読んでいない。
- 独立性: 独立性制約あり。C' は Phase B〜C（Anthropic）と違う系列（xAI）だが、Phase A の凍結の直後に PR の `@cursoragent review`（中身は Grok）が revision 2 の計画を見ており、Phase A に関与した系列である。§5 の予約の第 1 の Codex CLI は、起動の前の最小の probe が利用上限の応答を返した（2026-11-30 の 10 時台、回復は 11:39 と表示）ので、予約の順の次の Grok にした。
- 発見 C / 判定 C 結論の事前閲覧・設計実装への関与: なし（packet に発見 C・判定 C の所見、本書の §0・§7、PR を入れていない。担当は Phase B〜C の設計・実装に関与していない）。
- 担当・モデル: xAI の Grok 4.7（cursor-agent、`grok-4.7-high`、`--mode=ask`）。所要約 9 分、tool の呼び出し 93 回。ask mode のため担当は file を書かず、答えの全文は最終メッセージ（stream-json）にある。進行役（Anthropic、Claude Opus 5.5）が本欄へ写した。

## 9. Phase D

### Evidence の保存・引渡し確認（2026-11-30）

- 担当: Phase C 系の進行役の session（owner の指示「phaseD やってマージして後始末頼む」、2026-11-30）。HEAD は C' の記録の commit `4214459b` で clean、origin と同じ。implementation head `d7b9dc99` は HEAD の祖先で差分は本書だけ。PR の timeline の新着は owner の外部レビュー 1 件（下）だけだった。
- 判定 C の実行の evidence bundle（`judgment-c-exec.md`）: 非仮想化の pwsh から fetch して `passed`（20 file）。`exec-record.md`、`run/`、`regression/`、`offline/`、`diff/` を読めた。状態: **確認済み**（ローカル固定、未昇格）。
- 判定 C の判断の evidence bundle（`judgment-c-decision.md`）: fetch して `passed`（12 file）。`judgment-record.md`、照合 script、fixture と出力を読めた。状態: **確認済み**（ローカル固定、未昇格）。
- C' blind bundle（`cprime-blind.md`）: C' の起動の前に進行役が fetch して `passed`（22 file）、加工せずに C' の packet に置き、C' はその packet を読んだ。C' の担当自身は fetch していない（cursor-agent の ask mode で shell を使わない担当なので、受け手の取得は進行役の fetch と packet の閲覧で行った）。状態: **確認済み**（ローカル固定、未昇格）。
- C' の出力と Phase D の補足の照合（`cprime-output.md`）: C' の指示書・答えの全文・stream-json の log と、下の P1 の照合の script と出力の 5 file を同じ task に `evidence stage` で固定し、別の process の fetch で `passed`、出力を読めた。状態: **確認済み**（ローカル固定、未昇格）。
- 昇格しない理由: 読み手は全て同じ PC・同じ Windows ユーザーの session と owner で、Cloud・別 host の読み手は無く、owner の昇格の指示も無い（review-evidence「保存先とリモートへの配布」の既定）。保持は Storage の条件（task の終了 + 30 日）に従う。
- 再現: harness は git 履歴の commit `d7b9dc99` にあり、driver の起動は実測の事実の「測り直し」に書いた。判定の照合 script と原記録は上の bundle で取り出せる。
- 未保存分: 無い。発見 C・判定 C・C'・外部レビューへの対応は本書（git 履歴）にあり、結論は harvest 先と program §5.3 に移した。
- Evidence の日次清掃 job: `pwsh tools/artifacts.ps1 evidence schedule status` が `passed`（登録あり、次回 2026-12-01 03:00）。job 自身の前回の結果は `partial`（blocked 17）で、この確認の基準の外なので直していない。

### 判定 C と C' の突き合わせ

- 答え: 判定 C（§7）は GO・両方の事象で A、C'（§8）も record の観測の行から GO・両方の事象で A と読んだ。R・H・N・Lpre・L・F・X の読みも一致した（R 消える、H 閉じる、N 成り立つ、Lpre・L 取れる、F なし、X 0）。写しの表で当たる行も両方とも「両方の事象で A」だけ。
- 阻害する指摘: 両方とも無し。後続へ移送する指摘も両方とも無し。発見 C の DC-1〜DC-5 は判定 C が扱った（§7）。
- 独立性: 動作確認・発見 C・判定 C は B と同じ model（独立性制約あり、owner 受容）。C' は Phase B〜C と違う系列（xAI）だが、Phase A の凍結の後の `@cursoragent review`（Grok）に同じ系列が関与した（独立性制約あり。§8）。C' の blind 性（所見を入れない入力）と系列の独立性は別の条件として記録する。

### PR のレビューへの対応（owner の外部レビュー、2026-11-30、head `4214459b`）

結論は「今回の 2 事象で登録が消え、次の登録・解除・削除の lease が成立した実測は支持。再測定・製品の修正は推奨しない。harvest の前に P1 を閉じ、結論の範囲を明記」。

- **P1（O4・O5 の lock と O7 の保留を原記録で確かめる）:** run `jc1` の原記録（C' の packet の zip の展開の写し。判定 C の生証拠と同じ zip）を Phase D の script で照合した（script と出力は上の `cprime-output.md` の bundle）。主 2 の 3 process と対照 3 の 3 process の Or・O4・O5・O7 は全て、一覧の取得が成功して総数 0、2 つの lock が `opened`、gate の予約なし、保留なしで、Or 以降の domain は Ot と違った。主 1 の 3 process の O1・O5・O7 も同じ値で、O4（事象の前）は総数 1（D）・`sharing-violation`・予約あり・保留ありだった。Lpre-Or・Lpre-O5・L・Lg は全て `acquired`・Dispose `ok`・直前直後の一覧が総数 0。Lpre-O4 は実施していないので、O4 で削除の lease が取れたとは書かず、O4 は一覧・lock・予約が正常だったことだけを harvest に書いた（実測の事実の新しい節の「含意」）。異常は無く、A の根拠は変わらない。前回の外部レビューが挙げた判定設計の点（B / C の重複、異常終了と AC6）は、この run が 15 round とも正常に完走し N も成功したので答えを否定しない。同じ判定設計を再利用する時に直す。
- **P2（後続に渡す結論を限定する）:** 採用した。harvest の文を「測った 2 事象・条件では static の保留の方式を変えるべき証拠は得られなかった。S4-4b は今の方式を出発点にできる」とし、§2.5 の写しの「S4-4b は reload の後の残りを考えなくてよい」は harvest に写していない。範囲（1 層、Scene なし、合成 fixture 1 つ、texture 1 つ、層の口の登録）と、複数の層・Scene・複数の directory・非同期の install と reload の競合へ広げないことを、実測の事実・13 章・program に書いた。`UICommon` の例外は「Play を続けて安全かは保証しない」として残した。
- **AC8 の受容の範囲:** inconclusive 25 件は全て `SampleGame.Tests.Rendering.Vfx` の 6 class（`SeasonMajorEventPlayTests` を含む）で、§2.4 の受容 (2)（VFX の Inconclusive）の範囲。§7 の「VFX と季節の Play」は、季節の名の class が VFX の namespace にあることを指す。XML failed 0 であって全ての test の成功ではなく、runner の `failed` と終了 stall は既知の受容 (3)。
- **削除の範囲:** `.gitattributes` の追記を含め、S4-3b の `ScenarioDriver.Tests.ps1` の変更は巻き戻さない（下の「harvest と後始末」）。PR 本文と program §8 の状態は Phase D の更新で揃えた。

### harvest と後始末

- harvest: [CONTENT_DIRECTORY_BUILD_FACTS.md](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md) に「登録の寿命（Editor、6000.6.9f1）」の節と「測り直し」の harness（commit `d7b9dc99`、driver の起動）を足し、冒頭の範囲の段落、「native の登録と Play の終わり」の「測っていないもの」、「Domain Reload 有効の Play と登録」の最後の文、「load の後の登録」の「測っていないもの」を直した。[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「base と上書きの登録契約」の「解除」の再試行の文の後と「測った設定」の S4-4 の文を、測った範囲で置き換えた。[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §5.3 に「登録の寿命の実測」を足し、S4-4a の項の「S4-4c の答えを待つ」を直し、§8 の S4-4c の行を完了にし、S4-4b の行の A1 の入力に S4-4c の答えを足した。
- 削除: spike の code（`Tests/Editor/Spikes/RegistrationLifetime/` と Spikes の folder の `.meta`）、driver の `tools/s44c-registration-lifetime.ps1`、固定 patch の `tools/s44c-domain-reload-on.patch`、`.gitattributes` の 1 行、`ScenarioDriver.Tests.ps1` に本書が足した走査の 1 項目と `-DryRun` の test、本書を次の commit で消す。製品の file は変えていない。git 履歴の `d7b9dc99` に残る。
- task の終了（`workflow-task.ps1 end`）: マージの後に行う。
- 担当・モデル: Claude Code の session（Anthropic、Claude Opus 5.5）。
