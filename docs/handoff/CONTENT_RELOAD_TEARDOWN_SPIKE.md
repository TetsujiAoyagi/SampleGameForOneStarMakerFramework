# S4-4d: Play に入った直後の domain reload と Content の解除の crash（スパイク）

## 0. メタデータ

- type: `slice`（スパイク。実験 code は製品に残さず、Phase D の前に消して git 履歴の commit で指す）
- status: `A`（**保留**。A1 初稿 revision 1 と A2 の 3 件まで。A3 の採否は未統合、未凍結。2026-12-12、owner が Draft PR に残して置いとくと決めた。理由と再開の条件は §2「保留の理由と再開」）
- branch: `claude/s4-4d-reload-teardown-spike`
- implementation base commit: `1005965f`（`develop` の head、2026-12-12）
- implementation head commit: 未固定
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠。凍結前は `未凍結`）: 未凍結
- risk: `normal`（製品の code を変えない。実機の case だけ）
- owner: root（依頼者）
- created: 2026-12-12
- expires: 2027-01-31、または判定の後の Phase D
- harvest to: [実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「製品の Play の入口を通した Play の中の reload」の後に節を足す。[13 章](../../unity/Assets/Docs/Architecture/13-resource-system.md)「まだ保証しないこと」の reload の行。[program](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §8 の S4-4d の行と §5.3 の結論。答えが A・B なら同じ §8 に S4-4d-2 の行
- Phase A snapshot の取得案内・状態: 不要（判定 C の照合 script の方式は「判定 C の offline 実行」。A3 で凍結する機械向けの file は無い）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 不要（スパイク。§5）
- 引継ぎ票:
  - 次の Phase・役割と作業: 無し（保留）。owner が再開を指示したら、A1 の主担当が §2「保留の理由と再開」の「再開時にやり直すこと」を行い、§5.1 の A2 の指摘を A3 で採否に分けて revision 2 を作る
  - 次の担当が読む HANDOFF の範囲: 既定（全節）
  - 必要な権限: なし
  - 停止規則: owner の再開の指示の前に A3・Phase B へ入らない
  - 引き渡さないもの: なし

## 1. 目的と対象外

- 目的: Play に入った直後に script の reload が起きても Unity Editor が落ちない事を、OSM の利用者に約束できるかを決める。そのために、落ちる窓（初回の Scene の読み込みのどの区間か）を測り、Framework が自分の側の手段で落ちなくできるかを確かめる。
- 利用者: OSM で Content Directory の Play（経路 Built）を使う開発者。script を編集し、compile の終わる前後に Play を押す人と、Play の中で script を変える人。
- 対象外:
  - 製品の修正。答えが「防げる」なら、製品の手当ては後続の S4-4d-2 が作る（§2「ここでは答えない問い」）。
  - Domain Reload を有効にした Play、Player、Unity 7（CoreCLR）。
  - 取得の途中の reload（S4-3c が reload の直前の取消で閉じた。launcher の `beforeAssemblyReload` は変えない）。
  - Script Changes While Playing の設定の既定値を OSM が変える事。
- 現況（base `1005965f` で読んだ）:
  - 観測（[実測の事実](../unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md)「製品の Play の入口を通した Play の中の reload」、S4-3c、各条件 1 回）: Play の押下の約 3 秒後と、保留されていた reload が入口の Play の直後に起きた時の 2 回、`Begin MonoManager ReloadAssembly` の後に Editor が `0xC0000005` で落ちた。managed の stack は `ContentLoadManager.UnregisterContentDirectory` ← `UnityEditor.ContentLoadManagerResetHandler.OnContentResetRequested`、native の stack は `ContentDirectory::UnloadAll` → `ContentLoadFrontend::WaitForAllOperations` → `ContentLoadFrontend::ContentSceneFile_IntegrateAtEndOfFrame`。Title の load の 30 秒後の reload（SP-D）は落ちなかった。
  - Framework は reload の時に何もしない。native の登録の解除は `ContentDirectoryLayers` の 3 箇所（`ContentDirectoryLayers.cs` の 320・387・559 行、`layer.Native.Unregister()`）だけで、呼ぶのは session の close と巻き戻し。`AssemblyReloadEvents.beforeAssemblyReload` を購読するのは SampleGame の `ContentAcquireLauncher`（取得の取消）・`PlayEntryInterceptor`（record）と Framework の `TestObservationBootstrap`（観測）だけで、登録には触れない。Play の中の reload では `Application.quitting` が来ないので、登録は Unity の reset に任されている。
  - Content の Scene の load は `UnityContentDirectoryBackend.LoadSceneAsync`（`SceneManager.LoadSceneAsync` を待つ。`ContentDirectorySession` は `ActivateOnLoad` が偽の load を拒む）。製品の load は統合を止めて待つ状態を作らない。
  - S4-4c（PR #226）: 解除しない 1 層・Scene なしの登録は、Play に入る時と Play の中の compile の reload で全て消え、次の登録が成り立った（Mono）。
  - 上位の program は S4-4d を「開始条件なし、優先度は低い」と置いた（2026-12-03）。2026-12-12、S5 の program（[EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md)）が Play の入口を Framework の製品にすると決めたのを受けて計画を始めたが、同日に owner が保留を決めた（§2「保留の理由と再開」）。
- UC ごとの利用者の入力: なし（スパイク。利用者の操作を変えない）

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: Content Directory の Scene を読み込んで統合する区間のどこで domain reload が起きると Editor が落ちるか（窓）。その窓で、Framework が reload の直前に自分の順で解除する事（M1）、または統合が終わるまで reload を止める事（M2）で、落ちなくできるか。
- 理想と測る距離: 理想は「Play のどの時点で reload が起きても落ちず、登録の解除の順を Framework が持ち、reload を止めない」。今の Framework は reload の時の解除を Unity の reset に任せている（根）。M1 は理想そのもの、M2 は reload を数 frame 止める妥協（採るなら撤去の条件は Unity が直した時か CoreCLR で落ちない事を測った時）。距離は未知なので測る。

### 保留の理由と再開（2026-12-12、owner の決定）

- **決定:** S4-4d は S5 の前に置かない。この計画を Draft PR に残して保留する。上位の program §8 の S4-4d の行は「優先度は低い」のまま。
- **理由:** crash は Unity の native（`ContentDirectory::UnloadAll` が初回の Scene の統合を待つ所）と Mono の domain reload の境目で起きる。Unity 7（CoreCLR）では domain reload の仕組みが変わるので、消えるか形が変わりうる。今測っても移行の時に測り直しになる見込みが高い。落ちる条件は「Play の押下の直後の数秒に reload が重なる」狭い窓で、観測は 2 回だけ。program の Unity 7 の移行の gate（「Unity 7（CoreCLR）への移行を扱う行」）で一緒に見る候補にする。
- **考えて採らなかった順序:** A1 の初稿は「S5-b の A1 の凍結の前に本スライスの Phase D を置く」と書いた。根拠は、S5 が Play の入口を Framework の製品として外の host に渡すこと、手当ての置き場（`beforeAssemblyReload`）が S5-b・S5-d の動かす SampleGame の launcher の取消と record の処理と同じ時点に並ぶこと。owner は上の理由で採らなかった。A2 のアーキテクチャゲートも、「同じ時点に並ぶ」は SampleGame 側の事実で、Framework の解除をそこに置くのは後続の設計の仮説だと指摘した（§5.1 の R2-3）。
- **再開の条件:** owner の指示。目安は、Unity 7 への移行を始める時か、S5 の利用者からこの crash の報告が来た時。
- **再開時にやり直すこと:** (1) base を最新の `develop` に取り直し、§1「現況」の行番号と、reload の前の処理の購読者（S5 で入口が Framework へ移っていれば、その置き場）を読み直す。(2) Unity の版が変わっていれば、S4-3c の観測（crash の stack）がその版で再現するかを最初に見る。(3) §5.1 の A2 の指摘を採否に分ける。

### 進める最低条件

- 不変条件:
  - I1 落ちた事を「落ちない」「未判定」にしない。主張を崩しうる経路: Editor の process が Unity の crash handler の後に終了コード 0 で終わる、log が途中で切れて crash の行が無い、driver の `eval` の応答の timeout を基盤の失敗として扱う。探索した境界: S4-3c の観測は終了コード `0xC0000005` と Editor の log の stack で見分けた。基盤は保持した handle の signal と終了コードを記録する（Harness README「基盤が守ること」）。未確認: crash dump の有無の設定、`Editor.log` の上書き。
  - I2 手当てが「落ちない」を、別の失敗を隠して得たと読まない。主張を崩しうる経路: M1 の解除が例外を出して握りつぶす、M2 の lock が外れずに reload が起きない（落ちないのは reload が起きなかったから）、reload の後に次の登録が拒まれる。
  - I3 製品の code を変えない。実験 code は spike の置き場と driver と固定 patch だけ。
- 成立条件:
  - O1 窓の各点（§5 の W1〜W4 と E-P）について、手当てなしの答え（落ちた / 落ちない）が 3 process で記録される。
  - O2 窓の答えに落ちた点があれば、その全ての点で M1 と M2 の答えが 3 process で記録される。
  - O3 reload の直前の時点（`beforeAssemblyReload` の中）に、native の登録の一覧の件数と、読み込み中の Scene の有無が記録される（Framework が Unity の reset より先に動けるかの事実）。

### 受け入れ条件

| AC | 検証する条件 | 観測 |
|---|---|---|
| AC1 | O1、I1 | 各 case の各 process について、Editor の終了コード、log の crash の行の有無、reload の後の `domain initialized` の行の有無を driver の record と原 log の両方に残す。落ちたかの判定は §2「判定定義」の規則だけで決める |
| AC2 | O1 | 対照 B0（統合の後に十分待って reload）が 3 process とも落ちない。落ちたら窓の答えに「統合の後も落ちる」を入れる（対照の失敗を未判定にしない） |
| AC3 | O2、I2 | 手当ての case で「防いだ」と数えるのは、3 process とも (a) 落ちない、(b) reload の後に `domain initialized` が出て `isPlaying` が真、(c) 数える区間の Unity の Error・Exception が 0 件、(d) reload の後に同じ directory の登録と解除が成功する、の全てを満たす時だけ |
| AC4 | I2 | M2 の case は、lock を取った時刻・外した時刻と reload の始まりの時刻を記録し、reload が lock を外した後に起きた事を示す。reload が起きなかった process は「防いだ」に数えない |
| AC5 | O3 | 各 case の `beforeAssemblyReload` の中の記録に、native の一覧の件数（`ContentLoadManager.GetContentDirectories().Length`）と、probe が始めた load の `isDone`・`progress` を残す |
| AC6 | I3 | `git diff --name-only <base> <implementation head>` が `unity/Assets/OneStarMaker/Tests/Editor/Spikes/`、`tools/s44d-*`、本 HANDOFF だけを返す |

### 判定定義

- 落ちた: その process の Editor が、driver が終了を求める前に終わり、終了コードが 0 でないか、log に `Crash!!!` または native の stack の行がある。driver が終了を求めた後の終了の stall は落ちたに数えない（Harness README の既知の stall）。
- 未判定: reload を求める前に基盤が止まった（Editor の起動の失敗、ready の期限、fixture の build の失敗）時だけ。reload を求めた後の Editor の消失は全て「落ちた」の候補で、上の規則で決める。
- 窓の答え: 点ごとに「落ちた」（3 process のうち 1 つでも落ちた。再現率も書く）か「落ちない」（3 つとも落ちない）。
- 手当ての答え（落ちた点の全てで決める）:
  - **A（M1 で防げる）:** M1 が落ちた点の全てで AC3 を満たす。
  - **B（M2 で防げる）:** A でなく、M2 が落ちた点の全てで AC3・AC4 を満たす。
  - **C（測った手段では防げない）:** M1 も M2 も、落ちた点の 1 つ以上で AC3 を満たさない。点ごとの答えを書く（一部の点だけ防げた事も記録し、S4-4d-2 の範囲の入力にする）。
  - **R（再現しない）:** 窓の全ての点で落ちない。手当ては測らない。
- 答えの行き先: A・B は program §8 に S4-4d-2（製品の手当て）を置く。C は 13 章「まだ保証しないこと」に窓を書き、S5-c（拒む理由と次の操作の表示）の入力に「この窓の reload を避ける案内」を送る。R は S4-3c の観測（2 回）と合わない事を記録し、S4-4d を閉じ、S5 の順序の条件を外す。どの答えも GO（スパイクの問いに答えた）で、NO-GO は最低条件の欠け（記録の欠け、未判定の残り）だけ。

### ここでは答えない問いと所有する後続スライス

- 製品の手当ての形（`beforeAssemblyReload` の購読者の間の順、launcher の取消との関係、公開面）: S4-4d-2（答えが A・B の時に本スライスの Phase D で program §8 に置く）。
- 単位の取得の途中の reload と、Play の途中に足した単位の層の解除（program の S4-4d の行に足された入力）: S4-4d-2。本スライスは 1 層の登録で窓を測る。
- 実 compile の reload、Domain Reload 有効の Play、上書きの 2 層、Player、Unity 7: program §8 の S4-4d の行に残す（Unity 7 は移行の gate）。

### スライス分割の判断

契機は「独立して失敗しうる未知が複数」（窓の位置と、2 つの手当ての成否）。窓が分からないと手当ての点が決まらないので、同じ run の中で窓 → 手当ての順に測る。分けると Editor の起動と fixture の build が 2 回になり、問いは 1 つ（防げるか）なので分けない。

- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: `#nullable enable` を新しい `.cs` の先頭に置く。`record` を使わない。Editor の code は Editor の asmdef（spike の置き場は `OneStarMaker.Tests.Editor`）。Unity の偽 null は `== null`。test で `Task.Delay`・`Thread.Sleep` を使わない（待ちは frame・callback・log の行で）。path は `tools/path-budget.json` の 150 文字以内。
- 未決事項: なし

## 3. 責務マップ

製品の file は変えない。全て Phase D の前に消す（S4-4c と同じ。消す前の commit を §0 の harvest 先から指す）。

| file（新規） | 責務 | 寿命・所有 | 依存 | 予想行数 |
|---|---|---|---|---|
| `unity/Assets/OneStarMaker/Tests/Editor/Spikes/ReloadTeardown/ReloadTeardownBuilds.cs` | 合成の fixture（Scene 1 つ、probe の `MonoBehaviour`、texture と material 数個）を batch で build する | batch の 1 process | 製品の build の口（S4-4c の `LifetimeBuilds` と同じ） | 150 |
| `.../ReloadTeardownProbe.cs` | Play の中で fixture を製品の層の口で登録し、点ごとの時点で `RequestScriptReload` を求め、時点の記録（load の開始、`progress`、`Awake`、`sceneLoaded`、`beforeAssemblyReload`、`domain initialized`）を file に書く。M1（`beforeAssemblyReload` で層を逆順に解除）と M2（load の開始から統合の終わりまで `EditorApplication.LockReloadAssemblies`）を case の設定で入れる | Editor の 1 process。記録は run の外部 root | 製品の `ContentDirectoryLayers`・`ContentRevisionGate`（internal、既存の `InternalsVisibleTo`） | 350 |
| `.../ReloadTeardownSceneProbe.cs` | fixture の Scene に置く `MonoBehaviour`。`Awake` の時刻を書き、W4 では `Awake` の中で reload を求める | Scene | なし | 40 |
| `tools/s44d-reload-teardown.ps1` | 実機の検証の基盤の上の driver。case の列と照合する値 | run | `tools/Harness/Scenario.psm1` だけ | 400 |
| `tools/s44d-sample-reload.patch` | E-P の固定 patch（製品の `UnityContentDirectoryBackend.LoadSceneAsync` の `SceneManager.LoadSceneAsync` の直後に、環境変数が立つ時だけ `RequestScriptReload` を 1 回求める行） | 検証用の checkout の中だけ | なし | 20 |

行数の警報に当たる file は無い。probe は「時点の記録と reload の要求」と「手当て」を持つが、どちらも同じ case の設定で変わり、同じ寿命・同じ観測で test するので分けない。

## 4. 実装計画

- 順序: (1) fixture の build と probe（W1〜W4・B0）→ (2) M1・M2 → (3) E-P の patch と case → (4) driver。
- Play の入口は明示の設定で Addressables の Play にし、Game が directory を登録しないようにする（S4-4c と同じ）。E-P だけ SampleGame の製品の入口（経路 Built）。
- Phase B から Phase A へ差し戻す条件: 製品の file を変えないと窓が作れない（E-P の patch を除く）。fixture の Scene の統合で `Awake` が呼ばれない（W4 が作れない）時は、W4 を外して記録する（B 適応。W1〜W3 と E-P で窓を答える）。
- 対象外を維持する方法: AC6 の diff の検査。

## 5. テストとレビュー計画

- 単体テスト: なし（スパイク）
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Editor.Spikes.ReloadTeardown`（fixture の build の 1 件）
- 判定必須テスト: driver の本番の 1 run（下の case の全て）
- 誤った実装の patch: なし（スパイク）
- 全回帰ゲートの適用除外: 適用除外（スパイクは対象外。製品の file を変えない事は AC6 で示す）
- 全回帰ゲートの実行条件: 該当なし
- 統合・Unity テスト: 下の case

### case（窓のある Editor、各 case 3 process、Domain Reload 無効の Play、6000.6.9f1、1 台の PC）

| case | 時点（reload を求める所） | 手当て |
|---|---|---|
| B0 | 統合の終わり（`sceneLoaded`）の 60 frame 後 | なし |
| W1 | `SceneManager.LoadSceneAsync` を呼んだ直後（同じ frame） | なし |
| W2 | `progress` が 0.9 以上になった最初の frame（`allowSceneActivation` は真のまま。統合の直前） | なし |
| W3 | `sceneLoaded` の callback の中 | なし |
| W4 | fixture の Scene の `Awake` の中（統合の中） | なし |
| E-P | SampleGame の Play ボタン（経路 Built）で、最初の content の Scene の load の直後（固定 patch） | なし |
| M1-x / M2-x | 上の点のうち落ちた点 x の全て | M1 / M2 |

- 1 process 1 round。driver は reload を求めた後、`domain initialized` の行か Editor の終了を待つ（期限 120 秒）。期限を過ぎて Editor が生きていれば、その round は「落ちない・reload が起きない」と記録し、M2 なら AC4 の不成立。
- 数える区間は、probe の登録の開始から reload の後の再登録・解除の終わりまで。

### 操作・実行時の検証経路

- 担当: 判定 C の実行担当（driver の本番の run）。動作確認は B の出口で B0 と W1 を各 1 process（`-Only`）。
- 環境: 検証用の checkout（基盤が作る `osm-v\s44d-X`）、窓のある Editor。
- 観測: driver の `driver.jsonl`、probe の時点の記録、Editor の log、process の終了コード。
- 保存: `evidence/<case>/<試行>/` の probe の記録と Editor の log。判定 C は run の root を読む。
- 未知の操作経路: W4（`Awake` の中で reload を求める事）と M2（`LockReloadAssemblies` の中で求めた reload が unlock の後に起きる事）は未確認。初回確認は動作確認（B の出口）。不成立なら W4 は外して記録、M2 は「M2 は測れない」と記録して答えを A / C / R から選ぶ（B を答えにしない）。
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし（Player の build なし。E-P の SampleGame の publish は基盤の既存の case の手順を使う）
- 判定 C の照合 script の方式: 判定 C の offline 実行（判定 C の担当が run の root の原記録から §2 の判定定義で答えを導く。期待値の file は作らない）
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、`tools/Harness/tests` の offline test（driver の構文木の検査）
- A0/A1 主担当: AI（Anthropic）
- 独立レビュー・証拠の監査: 省略（risk: normal のスパイク。判定の後に記録が生の証拠と合うかを 1 回確かめる）

### 5.1 A2 の独立レビューと A3 の採否

入力版: 固定 base `1005965f`（clean な detached checkout）、HANDOFF の copy の sha256 `54793c358d0e69df7ca8e3018add4f034092776ad6e401f113f22fe82c9afd02`（revision 1。§0 の status と §2 の保留の節を書き換える前の版）。担当は 3 件とも OpenAI（Codex CLI、`gpt-5.6-luna`、effort medium）の別々の session で、互いの所見を渡していない。起草（Anthropic）とは別の系列。

- **R1 目的レビュー**（目的と利用者の原文だけ。sha256 `ece171b11efb3f448f5aaf41d420a50ce04b987b30e3203f3310ef12b84ca1fc`）: 保証すべきこととして、compile の終わる前後の押下と Play の中の変更の両方を対象にする事、窓を測れる事、結果を再現・判定できる事を挙げた。作らないべきこととして、利用者に押す時機を守らせる回避策・運用・設定を挙げた。初稿と食い違う所は無い（初稿も利用者の操作を変えない）。
- **R2 アーキテクチャゲート**（阻害 1、重要 3、軽微 1）:
  - R2-1（阻害）: M1 で probe が `ContentDirectoryLayers` を直接逆順に解除すると、session の operation・live token・予約の返却を迂回し、「防いだ」ではなく所有の契約を壊した実験になる。M1 は session と層の所有関係を保ったまま、drain の完了条件と解除の開始時点を決め、drain できなければ M1 を不成立にする。
  - R2-2: probe に、時点と case の進行・M1/M2 の手当て・記録の書き手の 3 つの変更理由が混ざる。分けて、Unity に依らない case の遷移と判定のデータは offline で test する。
  - R2-3: S5 との順序の理由のうち「同じ `beforeAssemblyReload` に並ぶ」は SampleGame 側の事実で、Framework 側は設計の仮説。事実と仮説を分ける。
  - R2-4: AC6 の commit の diff は、検証用の checkout に当てる固定 patch の残りと範囲を見ない。patch の前後の hash、run の後の clean を driver に記録させる。
  - R2-5（軽微）: 単体テスト無しの根拠が薄い。case の状態機械と判定の record は offline で test できる。
  - internal（`ContentDirectoryLayers`・`ContentRevisionGate`）には `OneStarMaker.Tests.Editor` から届く（`AssemblyInfo.cs` の `InternalsVisibleTo`）。置き場と依存の向きは妥当。
- **R3 判定の反証**（阻害 5、重要 9）:
  - 阻害: (1) reload の後に Editor が消えた・止まったが、終了コードも crash の行も取れない時に、120 秒の期限が「落ちない」へ落ちる。(4) M1 で reload そのものが起きないまま、最初の `domain initialized` を reload の後の物と読んで「防いだ」になる。(5) M2 の lock が外れず reload が起きないまま「落ちない」になる。(11) W4 を外した時に、統合の中を測らないまま R（再現しない）を選べる。(12) 「落ちない」に、reload が起きなかった場合・保留された場合が混ざる。
  - 重要: 終了コードが 0 でない事だけを crash にしない（compile error・fixture の失敗と分ける）。log の literal の検索は run の開始の後に追記された範囲と PID に限る。M1 の解除は対象ごとに試行・成否・例外を記録する。W1〜W4 は API を呼んだ位置で、Unity の実際の区間（load の開始、統合の直前、native の統合）を保証しないので、reload が実際に始まった時点の load の状態（AC5）で点を分類し、`sceneLoaded`・`Awake` の中は「managed の callback の中」と呼ぶ。E-P は load の呼び出しの id と Scene を記録する。3 process に基盤の失敗が混ざった時の集約の規則。数える区間の開始と終了の印を必須にする。
  - 総括: reload の要求・開始・完了を 1 つの世代の id で結び、期限切れ・消失・強制の停止・log の欠けを「落ちない」にせず、点ごとに区間が成立したかを別に判定すること。
- **A3 の採否:** 未統合（保留のため）。起草の担当の見立てでは、R2-1・R3 の阻害 5 件は採用が要る（判定定義の書き直し: reload の世代 id、期限切れと消失の分類、M1 の所有の保持、区間の成立の判定）。再開時に A3 で決める。


## 6. Phase B 実装結果

未着手

## 7. Phase C

未着手

## 8. Phase C'

未着手

## 9. Phase D

未着手
