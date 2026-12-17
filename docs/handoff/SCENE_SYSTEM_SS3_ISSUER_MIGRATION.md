# Scene System SS-3: 残る発行元を親の個体を指す入口へ移し、Game の台帳と終端の追跡を消す（slice）

## 0. メタデータ

- type: `slice`
- status: `D`（保存・引渡し確認は済んだ。次の commit で harvest し、この HANDOFF を削除する）
- branch: `claude/ss3-issuer-migration`（`develop` の `be0d2c8b` から）
- implementation base commit: `be0d2c8b`（PR #303 のマージ後の `develop`。code の行番号は全部この commit の物）
- implementation head commit: `329240532057c481519a81b60cb0b082159bc92d`
- A3 凍結記録: owner（root）、2026-12-17、対象 revision 4。根拠: 外部計画レビュー 4 巡目（PR #306、対象 `cd6485f2`）が「A3 凍結可」と返し、owner がその結果を確かめて「その後凍結しよ」と指示した（会話の指示）。凍結の時に足したのは、4 巡目の B・C への注意（§5 の判定 C の確認観点）と、この §0 だけで、凍結条件の意味・合否は revision 4 から変えていない
- risk: `high`（外部計画レビューの指摘で normal から上げた。§5.1 の E-1。program は「Game と Streaming の backend だけ」と見て normal にしたが、この計画は Framework の公開面を変える: `SceneDirectorStreamingBackend` の constructor と置き換えの残骸の `ITrackedSceneStreamingBackend` を消し、`ISceneStreamingBackend.IsLoaded` の意味（Stable → Ready で撤去が始まっていない）と `RequestRemove` の完了の時点（保留して戻る → 寿命の終わり）を変える（§2.5 の D-1）。`phases-and-handoff.md` は公開 API を変えるスライスを高リスクの例に挙げる。`SceneSystem` の契約・状態・寿命の規則は変えない）
- owner: root（依頼者）
- created: 2026-12-17
- expires: 2027-03-31、または Phase D の harvest
- harvest to: `unity/Assets/Docs/Architecture/05-scene.md` §5.14「旧い入口との関係」（SampleGame の利用者の一覧）、`21-scene-streaming.md` §4「シーンツリー構成」と §8（backend の 1 本化と `IsLoaded` の意味）、`docs/handoff/SCENE_SYSTEM_PROGRAM.md` §2.4・§9・§13（12 件の分類と SS-3 の完了）
- 由来: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-3（「SS-2 から移送した入力」3 項目と、SS-1 から移送した入力の 7 のうち SS-3 の分）、§2.4 の 12 件、§10 の移行の方針。SS-2 の最終の HANDOFF（`2809c629` の `docs/handoff/SCENE_SYSTEM_SS2_TREE_CLOSURE.md`）
- Phase A snapshot の取得案内・状態: 不要（判定 C の照合 script・機械向けの期待値を持たない。凍結する入力は tracked の HANDOFF だけ）
- Phase B result snapshot の取得案内・状態: 不要（判定 C は自分の run の XML で判定する。B の T1 の生の結果は作業の checkout `D:/repositories/unity/osm-s4d5` の `TestResults/ss3-b-t1-run3`（git 管理外）にあり、正本にしない）
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格）。2 つある。(1) 新しい head `32924053` の取り直しの bundle（限定 run・取り直した patch 13 件の run の生の結果、patch、patch を作った script、機械検査、再利用の表。判定の結論・所見は含まない）。取得案内は主の checkout の `artifacts/handoff-guides/ss3-issuer-migration/judge-c-evidence-32924053.md`。(2) 前の head `669da1da` の bundle（再利用した patch 15 件の run はここに在る）。取得案内は同じ置き場の `judge-c-evidence.md`。どちらも git 管理外で、Artifact Storage の task `ss3-issuer-migration` に stage 済み。送信側の別 process の fetch は両方通った。受け取り側の取得の確認は未
- C' blind bundle の取得案内・状態: ローカル固定済み（未昇格）。新しい head `32924053` で作り直した。凍結した計画（`9e083d05` の HANDOFF）、Phase B の実装結果の抜粋（`e04dc9b0` の HANDOFF の §2.4 の表・§5.3 の B の表・§5.4 の「差し戻しで足した物」・§6）、完全 diff と修正差分（`669da1da..32924053`。どちらも HANDOFF を除く）、B の T1 の生の結果（`6d7bb305` と差し戻しの修正の分）。取得案内は主の checkout の `artifacts/handoff-guides/ss3-issuer-migration/cprime-blind-bundle-32924053.md`（git 管理外）。同じ task に stage 済み。送信側の別 process の fetch は通った。証拠の監査は、これに上の evidence bundle の 2 つを加えて読む（前の `669da1da` の blind bundle は同じ置き場の `cprime-blind-bundle.md`。独立レビューの 1 巡目は進行役が作った packet を読んだ。§8）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（保存・引渡し確認、harvest、HANDOFF の削除）。owner は 2026-12-17 の会話で、修正後の外部実装レビュー（PR #306 のコメント、読んだ実装 `32924053`・PR head `5710b6c9`、EX-1・EX-2 をクローズ、阻害なし）を確かめて、マージと後始末を指示した（マージの判断）。担当は `review-evidence.md` の「Phase D の保存・引渡し確認」に従い、採用した Evidence に未保存が無い事を確かめる（判定 C の 2 つの evidence bundle と 2 つの C' blind bundle は stage 済み。全回帰ゲートの 2 回の run の生の結果（`TestResults/ss3-gate-full`・`TestResults/ss3-gate-full-32924053` の XML・log・`step.json`・見張りの summary・`stall-note.json`）は未保存なので、同じ task に stage して取得案内を主の checkout の `artifacts/handoff-guides/ss3-issuer-migration/` に置く。判定 C の bundle・C' の bundle には入れない）。Evidence の日次清掃 job の `evidence schedule status` が `passed` を返す事を確かめる。そのあと harvest（§0 の harvest to と、§7 の発見 C が移送した `24-rendering-system.md` の 2 項。後続の入力（独立レビューの R1-N1、発見 C の AC8 の季節の親の assert の不足、`SCENE_SYSTEM_PROGRAM.md` の SS-3 の完了）を program に結ぶ）、§9 に Phase D の記録、HANDOFF の削除を commit して push する。マージ・`workflow-task.ps1 end`・worktree の後始末はしない（進行役がする）。harvest は文書だけを変え、`unity/` の文書でない file と runner の入力を変えない（全回帰を流し直さないため）。
  - B の差し戻しの修正の結果: §6 の「差し戻しの修正」（再現 test 3 件は修正前の head で赤、修正後の T1 で Passed）。
  - その後の工程（`flow.md` の「取り直し」。範囲は進行役が 2026-12-17 に決め、owner が承認した）: 発見 C（修正差分だけを読む。EX-1・EX-2 が閉じたかと、新しい阻害が無いか）→ 判定 C（新しい head で: 限定 run（patch なし、元の filter に足した test を加える）を 1 回取り直す。`SessionSeasonController.cs` を触る patch P9・P10・P11・P12・P13a・P14・P17・P18・P21・P23 を取り直す（点検 1。AC8〜AC10 の行は点検 4 にも当たる）。`DistanceSeasonIntegrationTests` の共有の helper・fake・SetUp を変えたなら P1・P2・P5・P13b も取り直す（点検 2・3）。修正が P6 の経路（controller の Event の入口）に届くなら P6 も取り直す（手順 4）。P3・P4・P4b・P16・P19・P20・P7・P8・P15・P22 は点検 1〜4 を満たせば元の run（`669da1da`）を再利用する。差し戻しで足した patch は新しく取る。再利用の表を §7 に書き、evidence bundle と C' blind bundle を新しい head で作り直す）→ 証拠の監査（C'。修正差分と取り直した証拠と再利用の表）→ 突き合わせ → 全回帰ゲート（新しい最終の head で空 filter・`-WithGraphics` を 1 回。製品の code が変わるので絞った run は使わない）→ Phase D。外部実装レビューの担当による修正差分の確認は owner が頼むなら受ける。owner が「まるまる頼む」と言ったので、ゲートはそれを待たない（発見 C と証拠の監査が EX-1・EX-2 の解消を確かめる）。
  - 担当の分け方: 各工程は新しい session で始める。独立レビューと証拠の監査は Phase A〜C に関与していない担当（使えるなら OpenAI の Codex。起動の前に最小のプローブで確かめる。使えなければ Anthropic の新しい session で `独立性制約あり`）。
  - 読む範囲: 既定（SKILL.md の表。証拠の監査は HANDOFF を読まず、所定の blind 入力だけ。B の §6（差し戻しの修正を含む）は `32924053` の C' blind bundle の `phase-b-result-e04dc9b0.md` に入っている）。突き合わせと全回帰ゲートの担当は §7 の判定 C と判定 C（取り直し）を読む。
  - 必要な権限: 証拠の監査は bundle の fetch（Artifact Storage の通常操作。sandbox の外）と読むだけ（Unity は要らない。同じ test の再実行は必須にしない）。全回帰ゲートは検証用の checkout での Unity の EditMode（`-WithGraphics`。他の session の Unity と重ねない。判定 C が使った検証用の checkout `D:/repositories/unity/osm-v/ss3j`（判定 C の取り直しで `32924053` の detached に移した。clean、register 済み、Library あり）を使ってよい）。
  - 停止規則: 差し戻しの所見は B へ返す（B は新しい session）。Phase A へ差し戻す条件は §4 のまま。owner の価値判断が要る事項は PR に書いて止まる（担当が決められる事は決めて記録する）。マージはしない（Phase D は owner）。
  - 引き渡さないもの: 発見 C の所見と判定 C の結論・記録（§7）を C' へ。C' は PR と可変な HANDOFF を読まない。
  - 起動の形（進行役、2026-12-17 追記。凍結条件の意味・合否は変えない）: 各担当は、進行役が非対話（`claude -p` 等）で 1 工程ずつ起こす。owner は外出中で答えられず、進行役も途中の問いに答えられない。担当は確認を求めず、決められる事は決めて記録し、停止規則に当たったら理由を PR のコメントと最終メッセージに書いて終える。他の担当・session を起こさない（次の担当は進行役が起こす）。各工程の出口で、自分の記録 commit を push し、最終メッセージに push した SHA を書く。Unity を起動する前に、全 checkout の `Unity.exe` を数え（CIM）、他の Unity が居れば終わるまで待つ。長い Unity の run は `Start-Process` で切り離し、10 分以内の前景の確かめを繰り返して待つ（turn を終えると非対話の session が終わるため）。

## 1. A0 planning packet

### 1.1 目的と利用者

- 目的: 季節の枝の中で Scene を出す発行元（距離のセル、companion、major Event、源流、季節そのもの）を、親の個体を指す新しい入口へ移し、Game が書いている発行済みの要求の台帳・終端の追跡・距離の待ちを消す。旧い枝の発行元が遅れて出した要求が次の枝に作用しない事を Framework の契約で保証し、Game に残る待ちと判断は Game の判断として理由を言える状態にする。
- 利用者: (a) OSM で Scene の枝を継続して出し入れする仕組み（Streaming の発行元）を書くゲーム開発者。(b) Scene System と SampleGame の Streaming を変更する担当（人と AI）。

### 1.2 現況（base `be0d2c8b`）

**SS-1・SS-2 が完成させた事（出発点。作り直さない）。** 新しい入口 `IScenes`（`Add` / `AddChild` / `Remove` / `Find` / `Closed` / `Events`）、個体の参照 `ISceneInstance`（`Parent`・`IsClosing`・`IsAvailable`・`WhenReady`・`WhenEnded`・service の公開）、要求の値 `SceneRequest`（受理で決まった `Instance` を同期に読める。拒否は `Rejected` と `SceneRejectReason`）、木を閉じる契約（親の `Remove` は、閉じ始めの時点の部分木の受理済みの要求と子孫が全部終わってから戻る。閉じている部分木へはどの入口でも新しい世代を作らない）。契約は `05-scene.md` §5.14〔確認〕。`SceneBase` には `Scenes` と自分の個体 `Self` が注入される（`SceneBase.cs:157`・`:160`）〔確認〕。

**季節の枝の発行元と、使っている入口**〔確認〕。

| 発行元 | 何を出すか | 入口 | 個体の追い方 |
|---|---|---|---|
| 季節 | `Season_<季節>`（親は `InGameSession`、OnDemand） | `IScenes.Add`（名前だけ。`SessionSeasonController.ReadyAdder`、`SessionSeasonController.cs:388-396`） | adder の戻りの個体と、`SceneTerminalTracker`・`IssuedSceneOperationRegistry` への登録（`:409-443`） |
| 源流 | `<季節>_Cell_<x>_<y>`（季節の子、StreamByDistance） | 同上（名前だけ） | 同上 |
| 距離のセル | 同上 | `WorldStreamingController` → `DistanceSceneOperations` → `ITrackedSceneStreamingBackend.BeginAdd` / `BeginRemove` → 旧い `ISceneOperations`（名前だけ。`SceneDirectorStreamingBackend.cs:55-60`） | `DistanceSceneOperations` が要求の数と個体の `Ended` を数える（`DistanceSceneOperations.cs:128-198`） |
| companion | セルの子（`<季節>_Environment_<x>_<y>` など） | 旧い `ISceneController.AddScene` / `UnloadScene`（名前だけ。`SessionCellCompanionLoadDriver.cs:203-218`）を、台帳へ登録する decorator（`IssuedSceneController`、`SessionSeasonController.cs:628-714`）越しに | 台帳。Add の後に親のセルが入れ替わっていたら名前で Unload する（`:209-219`） |
| major Event | `<季節>_Event_<slug>`（季節の子、OnDemand） | 旧い `ISceneController.AddScene`（`SessionSeasonController.cs:543`）。Unload は decorator 越しの名前の `UnloadScene`（`:586`） | Add の最初の await の前に `GetLoadedScene` で捕捉して台帳と完了の通知先を付ける（`:536-553`、`MajorEventDriver.cs:89-96`）。終端は `ISceneTerminalEvents`（`Removed` / `CancelCleanedUp`）で名前を照合する（`MajorEventDriver.cs:385-396`） |

**枝の撤去は SS-2 で親 1 回になったが、台帳は残っている。** 季節の切替は、発行元を止めた後に季節の個体の `Remove` を 1 回 await する（`SessionSeasonController.cs:329-374`）。台帳（`IssuedSceneOperationRegistry` 286 行、`SceneTerminalTracker` 215 行、`SceneDirectorTerminalEvents` 94 行、`ISceneTerminalEvents` 35 行、`DistanceSceneOperations` 231 行）は撤去では待たないが、発行の登録・停止の拒否・失敗の回収（`ReleaseCapturedOnFailureAsync`、`:460-488`）と、test の観測（`Registry`・`Tracker`・`Distance`、`:143-150`）に使われている〔確認〕。

**旧い枝の発行元を Framework が区別できない所が残る（SS-2 から移送した入力の 1）。** SS-2 の受理の拒否は「閉じ始めた祖先が、その名前の最新の世代である窓」だけを抑える。季節の個体の `Remove` が戻った後に同じ名前の季節が次の世代として受理されると（`Spring → Summer → Spring`、待ちを取り消した後の同じ季節への再要求）、旧い枝の発行元（止める前に出た距離の Add、companion の loop の残り、旧い名前の Unload）が名前だけで出した要求は、次の世代の季節に結ばれる〔確認。`05-scene.md` §5.14「木を閉じる」、SS-2 の HANDOFF §2.3〕。名前の Unload（距離の `BeginRemove`、companion の名前の `UnloadScene`）は、次の枝の同じ名前の個体を外しうる〔推論〕。

**Game が Framework の内部の順序に頼っている 12 件（program §2.4）の今の状態。** SS-1・SS-2 で code から消えた物と、まだ残る物がある（§2.4 の分類の表で 1 件ずつ扱う）。

**`ITrackedSceneStreamingBackend` と `(ISceneOperations, ISceneQuery)` の constructor の利用者**〔確認。`git grep` を base で取った〕。`ITrackedSceneStreamingBackend` を受けるのは `DistanceSceneOperations` と `SessionSeasonController` と、その test の fake 4 つだけ。`SceneDirectorStreamingBackend(ISceneOperations, ISceneQuery)` を呼ぶのは `InGameSessionScene.cs:126` だけ。Framework の test（`StreamingIntegrationTests.cs:57`）は `SceneDirectorStreamingBackend(SceneDirector)` を使う。

**`WorldStreamingController` は変えない**（program §8）。Remove は `IsLoaded` が true のセルと、retain の外へ出た in-flight の Add のセルに出す（`WorldStreamingController.cs:114-132`）。Add と Remove の戻りは in-flight の印を外す時に観測するだけで、失敗は次の Tick の再照合（G-6）が拾う（`:92-95`・`:186-258`）〔確認。A2 の指摘で直した〕。

### 1.3 制約

- AGENTS.md の常時契約。特に Game → Framework の一方向、asmdef の参照を足さない、`#nullable enable`、`record` を使わない、Unity の偽 null、test で `Task.Delay` / `Thread.Sleep` を使わない。
- program §10: 移行は発行元の単位で、2 つの追跡を同じ個体に重ねたままにしない。観測（span の名前・stage・`osm.scenes`）は足すだけ。`WorldStreamingController` の政策は変えない。
- Game の test の assert を弱めない。台帳の削除は、同じ保証が Framework の test に在る事を対応の表で示してから行う（program §9 の SS-3）。
- 行数は結果として記録するが、合否にしない（program §9 の SS-3）。
- major Event の拒否の理由の集合（`MajorEventRejectReason`）と判定の順は、前のスライスの受け入れ条件で凍結されている（`MajorEventDriver.cs:24-40`・`:174-181`）。増やす・順を変えるのは設計判断として計画へ戻す。

### 1.4 対象外

- 旧い member（`ISceneController.AddScene` / `UnloadScene`、`ISceneOperations`）の最後の扱い（program §10 の 4）と、待たれない旧い `BeginAdd` の `Request` の失敗のログ（SS-2 から移送した入力の 2）。SS-3 の後に決める物なので、SS-3 は移行の後の呼び手の数を記録して渡す（§2.3）。
- 遷移（Switch・GoBack・履歴・表示）。SS-4。
- `SceneDirector` の内部の分割、content の記録の読み口。SS-5。
- `InGameUI`・`ResultScene`・`MajorEventStartBinder` が `GetLoadedScene` で親の service を引く所（`InGameUI.cs:99`、`ResultScene.cs:51`、`MajorEventStartBinder.cs:84`）。発行元でも台帳でもない。
- `WorldStreamingController` の政策の変更。

### 1.5 未決事項

なし（§2.6）。

### 1.6 UC ごとの利用者の入力

利用者 (a) の操作の単位で書く。利用者 (b) の操作は無い。

| UC | 利用者が選ぶ・入れる物 | 機械が決める物 | 誰がいつ決めるか | 目的からの正当化 |
|---|---|---|---|---|
| 枝の発行元が子を出す | 親の個体（どの枝の要求か）と子の名前 | 受理・拒否（親か祖先が閉じ始めていれば拒否）、個体の生成、Ready | 親の個体: 実行時に発行元が持つ（枝の確立の時に Ready の戻りで得る）。名前: 開発時の宣言（Scene Graph）と Game の政策 | 「旧い枝の要求が次の枝に作用しない」を Framework が保証するには、要求がどの枝の物かを Framework が知る必要があり、それを知っているのは発行元だけである（C11）。名前だけでは同じ名前の次の世代と区別できない |
| 距離の backend を組む | 親の個体（枝の季節） | backend の Add / Remove / 照合の振る舞い | 実行時に枝を組む時（`SessionSeasonController`） | 同上。`WorldStreamingController` は名前しか扱わない（政策は変えない）ので、親は backend が持つ |
| 枝を閉じる | 季節の個体 | 部分木の drain、拒否 | 実行時（季節の切替・失敗の回収） | SS-2 のまま |
| 枝を組み立てる（`InGameSession`） | `Scenes`・`Self`・`SceneVolumes`・companion の組・focus | なし | 開発時の宣言（composition の code） | 今の 5 つの口（controller・query・operations・backend・終端の event）を、注入済みの口だけに減らす。どれも Framework の物で、Game が作る物は無い |

## 2. 意思決定と受け入れ境界

### 2.1 このスライスが答える問い

companion・major Event・源流・距離・季節の発行元を親の個体を指す新しい入口へ移した時、Game の発行済みの要求の台帳・終端の追跡・距離の待ちを、Game の test の保証を弱めずに消せるか。旧い枝の発行元が遅れて出した Add と Remove は、次の枝（同じ名前の季節の次の世代を含む）に作用しなくなるか。§2.4 の 12 件は全部分類できるか。

### 2.2 進める最低条件

#### 不変条件（起きてはいけない事）

- **I1. 旧い枝の発行元の Add は、次の枝に個体を作らない。** 季節の個体の `Remove` が始まった後に、その季節の枝の発行元（距離・companion・major Event・源流）から出た Add は、どの枝の季節（同じ名前の次の世代を含む）の下にも個体を作らない。
  - 崩しうる経路: (1) 距離の Tick が `Stop` の前に `RequestAdd` を出し、その要求が backend に届く前後に季節が閉じ、`Spring → Summer → Spring` の後に名前だけの Add として次の `Season_Spring` に結ばれる。(2) companion の loop（`RunLoopAsync`、1 秒ごと）が `Dispose` の前に `ReconcileOnceAsync` に入っていて、セルの個体が閉じ始めた後に名前だけの Add を出す（今は `IsSceneStable` を Add の直前に見るが、見た後の await の間に閉じうる。`SessionCellCompanionLoadDriver.cs:198-207`）。(3) major Event の Add が driver の `Stop` の前に出ている。(4) 源流の Add が季節の Ready の後、源流の Ready の前に枝の失敗の回収が走る。(5) 待ちを取り消した後の同じ季節への再要求（`SessionSeasonController.cs:206-211` の `_branchClosing`）で、旧い季節の個体の `Remove` を待ち直す前に次の世代を出す。
  - 探索した境界: SampleGame の `InGame/InGameSession/Streaming/` と `InGameSessionScene.cs`、`World/SeasonMajorEventScene.cs`、Framework の `Streaming/`。未確認: Editor の検証 probe（`SampleGameUnitPlayProbe`）は季節の枝の発行元ではないので読んでいない。
- **I2. 旧い枝の発行元の Remove は、次の枝の個体を外さない。** 旧い枝の発行元が出した Remove（距離のセルの撤去、companion の後始末、major Event の完了の撤去）は、その発行元の枝に属さない個体（次の枝の同じ名前の個体）を外さない。
  - 崩しうる経路: (1) 距離の `RequestRemove(cellId)` が名前で引くので、旧い枝の Tick が出した Remove が、同じ名前の次の世代のセルを外す。(2) companion の「親のセルが入れ替わっていたら名前で Unload」（`SessionCellCompanionLoadDriver.cs:212-218`）。(3) major Event の完了の名前の Unload（`MajorEventDriver.cs:373-383`）が、同じ名前の次の枝の Event を外す（`Stop` の後は呼ばないが、`Stop` の前に出た Unload の task は残る）。
  - 探索した境界: I1 と同じ。
- **I3. 季節の切替は、旧い季節の部分木が全部終わる前に次の季節を発行しない（SS-2 の保証。台帳を消しても弱めない）。** 解放の失敗（`SceneReleaseFailedException`）と Director の閉鎖では次の季節を発行せず、切替を失敗で終える。待ちを取り消した後の再要求は、旧い季節の個体の `Remove` を待ち直してから発行する。
  - 崩しうる経路: (1) 台帳の削除と一緒に `_branchClosing` と旧い季節の個体の保持を消す。(2) 閉鎖の観測を `DistanceSceneOperations.HasObservedClose` に頼っている（`SessionSeasonController.cs:378`）ので、それを消すと閉鎖の後の切替が成功しうる。(3) 源流の失敗の回収で、季節を外す前に次の要求を受ける。
- **I4. Session の停止の後に新しい要求を出さない（今の保証）。** `StopWorldOperations` の後の季節の要求は拒否し、距離・companion の loop と major Event の受理を止める。lifecycle の hook の中で drain を await しない。
  - 崩しうる経路: (1) 台帳の `StopNewIssues`（`IssuedSceneOperationRegistry`）の削除で、停止の後の発行の拒否が抜ける。(2) `DistanceSceneOperations.Stop` の削除で、停止の後の距離の Add の拒否が抜ける。(3) 再入: 1 回の Tick は複数の Add を出し（`WorldStreamingController.cs:135-183`）、受理の中で生成が始まって `PreLoading` の通知が同期に出る（`SceneDirector.Instances.cs:344-349`、`Loading.cs:1291-1292`）。その通知の購読者から `StopWorldOperations` に再入すると、loop の token を取り消して戻った後に、元の Tick の残りが次の `RequestAdd` に届く。季節の親は停止だけでは閉じないので、Framework の拒否は効かない（外部計画レビュー 2 巡目の指摘。driver の停止だけでは足りない）。(4) 季節の `TearDown` の await の後、季節の Ready の後から源流の Add までの間の停止。(5) `EnsureInitialWorldAsync` の `WorldReady` の完了の継続からの停止の再入と、その後の距離の driver の `Start`。
- **I5. Game の test の保証を弱めない。** 削除・書き直す Game の test の言明は、書き直した test か、Framework の test（名指し）が同じ事を言明している。

#### 成立条件（起きなければならない事）

- **E1. 5 つの発行元が親の個体を指す入口で出す。** 季節は `InGameSession` の個体（`Self`）を親に、源流・距離のセル・major Event は季節の個体を親に、companion はセルの個体を親に、`AddChild` で出す。撤去は個体の `Remove` で出す。名前だけの Add・Unload と、旧い `ISceneController` / `ISceneOperations` / `ISceneQuery` を、季節の枝の発行元が使わない。
- **E2. Game の台帳と終端の追跡が無い。** `IssuedSceneOperationRegistry`・`SceneTerminalTracker`・`SceneDirectorTerminalEvents`・`ISceneTerminalEvents`・`DistanceSceneOperations` と、Framework の `ITrackedSceneStreamingBackend` を削除する。`InGameSession` の組み立ては注入済みの口（`Scenes`・`Self`・`SceneVolumes`）と Game の設定だけで行う。
- **E3. 距離の backend は新しい入口の上の 1 本である。** `SceneDirectorStreamingBackend` は `IScenes` と任意の親の個体で組み、旧い入口を通らない。セルの撤去の span の水準は今と同じ（`Verbose`）。
- **E4. major Event の完了の通知先は、要求の context で個体に渡る。** Add の最初の await の前に名前で個体を捕捉する技巧（§2.4 の 3・4）を使わない。
- **E5. §2.4 の 12 件が、1 件ずつ分類されている。**（§2.4 の表）
- **E6. Game の判断として残る物（季節の切替の直列化と同じ季節の no-op、major Event の受理の規則と拒否の理由、companion の選び方、WorldReady の順）の振る舞いが、移行の前と同じである。**

### 2.3 受け入れ条件

test の完全名の接頭辞: `SampleGame/Tests/Streaming/` の class は `OneStarMaker.Tests.Streaming.`（base の 14 file のうち 13 file がこの namespace。assembly は `SampleGame.Tests`）。新設の Framework の class `SceneStreamingBackendTests` も `OneStarMaker.Tests.Streaming.`（assembly は `OneStarMaker.Tests`）。`SeasonMajorEventPlayTests` は `SampleGame.Tests.Rendering.Vfx.`。class が無い物は B が作る。

| # | 受け入れ条件 | 検証する条件 | 名指しの test |
|---|---|---|---|
| AC1 | 季節の個体 S1 の枝の距離の backend（親 S1）に、S1 の `Remove` の後と、同じ名前の次の世代 S2 が Ready になった後で `RequestAdd(cell)` を出すと、要求は拒否で終わり（await は例外、未観測の例外は残らない）、S1 の下にも S2 の下にも `cell` の個体が作られない。S2 の枝の backend の `RequestAdd(cell)` は S2 の下に作る（不合格例: S2 の下に旧い backend の要求で `cell` が作られる） | I1、E1、E3 | `DistanceSeasonIntegrationTests.OldBranchDistanceAdd_AfterSameSeasonReentry_IsRejected` |
| AC2 | AC1 と同じ状況で、S1 の枝の backend の `RequestRemove(cell)` は、S2 の下の `cell` の個体を外さない（その個体は `IsAvailable` のまま。backend の task は正常に完了する）。S2 の下の `cell` がロード中（Ready の前）の時も外さない（その個体は後で Ready になる）。S2 の枝の backend の `RequestRemove(cell)` は外す | I2、E3 | `DistanceSeasonIntegrationTests.OldBranchDistanceRemove_DoesNotRemoveNextBranchCell` |
| AC3 | 親を持つ backend の `IsLoaded(cell)` は、`Find(cell)` の個体の `Parent` が backend の親と同じ参照で、`IsAvailable` の時だけ true。閉じ始めた個体、Ready の前の個体（`OnStabled` を止めて Stable のまま Ready の前にある個体を含む）、別の親の個体（同じ名前の親の次の世代の下の個体で見る。名前の比較では区別できない配置）は false。親を持たない backend（`SceneDirectorStreamingBackend(SceneDirector)`）は親を見ず、`IsAvailable` で答える | E3 | `SceneStreamingBackendTests.IsLoaded_OnlyAvailableUnderOwnParent`（新設） |
| AC4 | 親を持つ backend の `RequestAdd` は `AddChild(parent, cell, Priority, Verbose)` を、親を持たない backend は `Add(cell, Priority, Verbose)` を出す。親が閉じ始めた後の `RequestAdd` は拒否で終わり、`WorldStreamingController` の観測（`ObserveAddCompletionAsync`）で例外が観測され、未観測の例外のログが出ない | E3、I1 | `SceneStreamingBackendTests.RequestAdd_AfterParentClosing_IsRejectedAndObserved`（新設） |
| AC5 | companion の driver は枝の生成の時の季節の個体と距離の driver を固定して持つ。切替の後に、旧い枝の companion の driver の照合（test が `companionDriverFactory` で受け取った参照で直接呼ぶ。`CompanionDriver_OldBranch_DoesNotIssueToNextBranch`）は、次の枝のセルに companion を出さない。親のセルが外れた後の拒否は警告にならない。companion の driver は、resident のセルのうち、今の季節の個体を親に持ち `IsAvailable` なセルの個体にだけ `AddChild` を出す。照合がセルの個体 C1 を引いた後、C1 が外され、同じ名前の次の世代 C1' が Ready になってから C1 を親に出た companion の Add は拒否で終わり、C1' の下に companion を作らない（不合格例: C1' の下に companion が作られる）。Add の後に親のセルを名前で引き直して Unload する処理は無い（セルの撤去が companion を閉じる） | I1、I2、E1 | `DistanceSeasonIntegrationTests.CompanionAdd_AfterCellReentry_IsRejected`、`DistanceSeasonIntegrationTests.CompanionDriver_OldBranch_DoesNotIssueToNextBranch`、`SessionCellCompanionLoadDriverTests`（既存の選び方の test は保つ） |
| AC6 | major Event は季節の個体を親に `AddChild` で出し、完了の通知先を `SceneAddOptions.Context` で渡す。`SeasonMajorEventScene` は `OnStabled` の時点で通知先を持っている。driver は Add の前に名前で個体を引かない | E1、E4 | `SeasonMajorEventPlayTests.CompletionHandler_DeliveredByContextBeforeStabled`（新設。SampleGame.Tests.Rendering.Vfx） |
| AC7 | 完了の通知が `AddChild` の戻りの前（生成が同期に進む fake の配置）と、Ready の前（Loading）に届いても落とさず、個体の `Remove` が 1 回出る。Ready の継続が Ending を Live に戻さない。major Event の driver が Idle に戻るのは、要求の決着と、受理された個体の `WhenEnded` の両方を観測した後だけ。完了の後は、その個体の `Remove`（名前ではなく参照）を 1 回出す。参照で出す事は、E1 の撤去を実体の unload で止め、その間に名前の Add で E1' を受理させてから E1 の完了を通知し、E1' が `IsAvailable` のまま残る事で見る。同期の拒否（`Instance` が null）は Add の失敗と同じに扱い、Error を 1 回ログして Idle へ戻る。受理の判定（`Admit`）の理由の集合と順は変えない（季節の生死・入れ替わり・利用可能は季節の個体の `WhenEnded`・`Find`・`IsAvailable` で読む） | E4、E6、I2 | `MajorEventDriverTests` の既存の 13 件を移植した物（下の §5.3 の表）。新設 `MajorEventDriverTests.Completion_RemovesCapturedInstanceNotName` |
| AC8 | 季節は `InGameSession` の個体を親に `AddChild` で出す（test の組み立てで親が無い時は `Add`）。源流は季節の個体を親に出す。源流の Add が失敗したら、季節の個体の `Remove` を 1 回 await して枝を外し、元の失敗を投げる | E1、I3 | `DistanceSeasonIntegrationTests.OriginFailure_RemovesSeasonSubtreeOnce`（新設） |
| AC9 | 季節の切替の順と失敗の扱いが SS-2 のまま: 次の季節の Add は旧い季節の `Remove` が戻った後。`SceneReleaseFailedException` と閉鎖では次を出さず失敗。待ちを取り消した後の同じ季節への再要求は旧い個体の `Remove` を待ち直す。閉鎖の観測は `IScenes.Closed` で行う | I3 | 既存: `DistanceBranchClosureTests` の 6 件（`DisposeBeforeRequestReturns_FailsSwitch`・`CloseDuringFactory_RejectsLateRegistration`・`CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild`・`CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel`・`CloseAtPreLoaded_StabledCancel_ReclaimsChild`・`Closed_RejectsSameSeasonBeforeNoOp`）、`DistanceSeasonIntegrationTests` の `SeasonSwitch_SingleRemove_DrainsBranch`・`SeasonSwitch_WithCompanionAndEvent_DrainsBranch`・`SeasonSwitch_CanceledWaitThenReleaseFailure_DoesNotIssueNext`・`CanceledSwitch_ReentryWaitsForOldBranch`（台帳の観測を個体の観測へ書き直す。§5.3） |
| AC10 | `StopWorldOperations` の後: 季節の要求は `InvalidOperationException`、距離の driver と companion の driver は止まっている（`IsStreamingActive` が false、companion の `IsRunning` が false）、major Event の要求は `Rejected(Stopped)` で Add を出さない、停止の後に出た Add の要求が 0（test は backend の記録器と、`IScenes.Add` / `AddChild` を呼ぶ driver の状態で見る。停止の前に受理された世代が停止の後に登録される事は数えない）。`OnPreUnLoaded` は drain を await しない。**再入:** 1 回の Tick で 2 つ以上のセルの Add が出る配置で、1 つ目のセルの `PreLoading` の通知の中から同期に `StopWorldOperations` を呼ぶと、同じ Tick の 2 つ目以降のセルの Add は内側（`IScenes`）へ届かず、その個体は作られない。季節の Ready の後・源流の Add の前に停止すると、源流の Add は出ず、driver は Start しない。初回の Ensure で源流が Ready になった後、`WaitUntilWorldReady` の同期の継続（`WorldReady` の完了の継続）から `StopWorldOperations` に再入すると、復帰した後に距離の driver も companion の driver も Start せず（`IsStreamingActive` が false）、その後に Add は出ない | I4 | 既存: `SessionSeasonControllerTests.StopWorldOperations_RejectsNewIssues_DoesNotDrain`（実 Director へ移植し、上の 4 点を言明する）。新設 `DistanceSeasonIntegrationTests.StopReenteredDuringTick_BlocksRemainingCellAdds`・`DistanceSeasonIntegrationTests.StopAfterSeasonReady_DoesNotIssueOriginOrStartDrivers`・`DistanceSeasonIntegrationTests.StopInWorldReadyContinuation_DoesNotStartDrivers` |
| AC11 | `SessionSeasonController` が枝ごとに別の backend を作り、親をその枝の季節の個体の参照で持つ。手順: test は `streamingDriverFactory` で枝ごとに渡された backend の参照を保持し、`Spring → Summer → Spring` の切替の後に、1 本目の枝の backend の `RequestAdd(cell)` と `RequestRemove(cell)` を直接呼ぶ。Add は拒否で終わり、2 本目の `Season_Spring` の下に `cell` を作らない。Remove は 2 本目の下の `cell` を外さない。1 本目と 3 本目の backend は別の参照である（Tick は同期なので、実経路で「Stop の前に出た Add が後で届く」は起きない。旧い参照を直接呼んで最悪の時点を作る） | I1、I2 | `DistanceSeasonIntegrationTests.SessionExit_LateCellAdd_DoesNotRecreateBranch`（既存を移植）、新設 `DistanceSeasonIntegrationTests.SameSeasonReentry_OldBranchBackend_DoesNotReachNextSeason` |
| AC12 | 削除する型が無い: `IssuedSceneOperationRegistry`・`SceneTerminalTracker`・`SceneDirectorTerminalEvents`・`ISceneTerminalEvents`・`DistanceSceneOperations`・`ITrackedSceneStreamingBackend`。`SampleGame/InGame/InGameSession/Streaming/` と `InGameSessionScene.cs` の code に `ISceneController`・`ISceneOperations`・`ISceneQuery`・`GetLoadedScene`・`IsSceneStable`・`IsSceneLoaded`・`AddScene`・`UnloadScene` の参照が無い | E1、E2 | 機械検査（§5.2 の `git grep`。判定 C が head で流す） |
| AC13 | 削除・書き直した Game の test の言明ごとに、書き直した test か Framework の test（完全名）が対応している（§5.3 の対応の表が埋まっていて、表の test が限定 run で `Passed`）。表に無い削除は無い | I5 | 対応の表と限定 run |
| AC14 | §2.4 の 12 件の分類が、表の「示し方」のとおりに成り立っている（削除なら head の code に無い、test なら表の test が `Passed`、文書なら文書に在る） | E5 | §2.4 の表（判定 C が 1 件ずつ照合） |
| AC17 | backend の `RequestRemove` は、撤去の span（`SceneUnload`）を全部の stage で `Verbose` で書く。場合: (a) Ready のセル → `Completed`、(b) 締切の前のロード中のセル → `CancelRequested`、(c) 締切の後・Ready の前のセル → `Deferred` と、Ready の後の撤去の `Completed`、(d) Ready の公開の観測の最中の `Remove` → `Deferred` と `Completed`。(e) (c) の `Deferred` の後に同じ世代へ options なしの `Remove` が来ても、その後の `Completed` は `Verbose`。(f) options なしの `Remove` は全部の stage で今と同じ `Summary`。(g) 合流の `AlreadyUnloading` / `AlreadyDeferred` は今と同じ `Verbose`。名前・stage は変えない | §1.3（観測は足すだけ）、D-7 | `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan`（新設。B は既存の Telemetry の test の観測の口を使う） |
| AC16 | 季節 S が Ready の後、源流の Ready の前に切替の ct を取り消すと、切替は `OperationCanceledException` で終わり、次の別の季節の要求は S の `Remove` が戻った後に発行される。S が残ったまま次の季節が Ready にならない（不合格例: `AssertSingleStableSeason` が投げる、S が生きたまま次が発行される） | I3 | `DistanceSeasonIntegrationTests.CanceledAfterSeasonReady_NextRequestRemovesSeasonFirst`（新設） |
| AC15 | Game の判断の振る舞いが同じ: 枝の操作中の別の季節の拒否、同じ季節の no-op、WorldReady は源流の Ready の後・距離の Tick の Start の前、初回の Ensure は呼び手を待たせない、Ensure の失敗は WorldReady を失敗にする、companion の選び方（role の重複は選ばない、構造でない子は警告） | E6 | 既存を移植: `SessionSeasonControllerTests` の `Ensure_DoesNotBlockCaller_UntilStable`・`RequestSeason_WhileBusy_RejectsOtherSeason`・`EnsureFailure_SetsWorldReadyException`・`SeasonSwitch_IssuesNextSeasonOnlyAfterRemover`、`SessionCellCompanionLoadDriverTests` の全件 |

**時点と境界の読み方。**

- AC1・AC2 の「S2 が Ready になった後」は、旧い枝の要求が届く時点の最悪の場合である。S1 の `Remove` の間（S1 が閉じ始めていて S2 がまだ無い）の名前だけの Add の拒否は SS-2 の受け入れ条件で既に示されている（`05-scene.md` §5.14）。SS-3 が足すのは、名前の最新の世代が S2 に替わった後も拒否される事である。合格例: S1 の backend の Add が `Rejected(ParentEnded)` で終わる。不合格例: Add が S2 の下にセルを作って `Ready` で終わる。
- AC2 の「外さない」は、S1 の backend の Remove の task が終わった時点で S2 の下の個体が `IsAvailable` である事で見る。frame を進めて後から外れる事も無い事を、S2 の個体の `WhenEnded` が未完了である事で併せて見る。
- AC7 の Idle の判定は、`WhenEnded` を観測した継続の中で状態が Idle に変わる事で見る。要求の決着だけ・`Remove` の発行だけで Idle に戻す実装は不合格。

### 2.4 §2.4 の 12 件の分類

分類は 3 つ: **契約**（Framework の契約が保証するようになった。Game は頼ってよい）、**不要**（Game が頼らなくなった）、**残る**（Game に残る。理由つき）。program の SS-3 は 3 つ目を「Game の判断として残る」と書くが、12 の 1 件は Game の判断ではなく Framework の観測の口の問題なので、所有する後続を書いて「残る」に入れる。

| # | Game が前提にしている事（program §2.4） | 分類 | 示し方 |
|---|---|---|---|
| 1 | Add の戻りは Stable ではない | 契約（C2: Add の await は Ready で戻る。SS-1） | Stable の polling は SS-1 で消えた。SS-3 は `SessionSeasonControllerTests.Ensure_AddCompleteIsNotStable` を削除し、対応を Framework の `SceneInstanceContractTests` の Ready の test に置く（§5.3）。B: 削除した（§5.3）。対応は `OneStarMaker.Tests.SceneSystem.SceneInstanceContractTests.Ready_AfterStabled_NotAtAdded`。controller は季節・源流の Add の await で Ready の個体を得る（`SessionSeasonController.RequestSeasonAsync`） |
| 2 | Unload はロード中だと保留して戻る | 契約（C3: Remove の await は終わりで戻る。SS-1・SS-2） | `UnloadCapturedAsync` と `SceneTerminalTracker.WaitForInstance` の削除。B: 両方とも消えた（`UnloadCapturedAsync` は `DistanceSceneOperations` ごと削除）。backend の `RequestRemove` は個体の `Remove` の完了（寿命の終わり）を返す（`SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan`、`DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry`） |
| 3 | 親が Stable なら子の Add は最初の await より前に辞書へ入る | 契約（C11: 受理は発行の呼び出しの中で決まり、`SceneRequest.Instance` を同期に読める） | `IssueMajorEventAdd` の捕捉の削除。AC6・AC7 の test。B: 捕捉を消し、`MajorEventDriver.Issue` は `AddChild` の戻りの `SceneRequest.Instance` を同期に読む（`MajorEventDriverTests.Request_WhileSeasonStable_IssuesOneAddAndAttachesCompletionBeforeReturn`・`SyncRejectedIssue_LogsErrorOnceAndReturnsToIdle`） |
| 4 | Stable の処理は Add の await の中で走る（完了の通知先を捕捉の時点で付ける） | 不要（通知先は context で渡す） | `AttachMajorEventCompletion` と `SetCompletionHandler` の削除。AC6 の test。B: `SetCompletionHandler` を消し、`SeasonMajorEventScene` は `OnStabled` の前に context の `MajorEventCompletion` を読む（`SeasonMajorEventPlayTests.CompletionHandler_DeliveredByContextBeforeStabled`） |
| 5 | 季節の Scene は unload の開始と同時に `GetLoadedScene` から消える | 不要（季節の個体の `IsAvailable`・`WhenEnded`・`Find` で読む） | `MajorEventDriver` の `GetLoadedScene` の削除。AC7 の `Admit` の test。B: `Admit` の入力は季節の個体の `WhenEnded`・`Find` の参照の一致・`IsAvailable` から作る（`MajorEventDriverTests.Admit_*`・`Request_AfterSameNameSeasonGeneration_IsRejectedAsReplaced`）。閉じ始めた季節の理由は §6 の B 適応 2 |
| 6 | `NecessaryAlways` の子の Removed は親の終端より遅い | 契約（C6: 親の `Remove` は部分木の全部の後に戻る。SS-2） | `RegisterNecessaryAlwaysChildren` と tracker の削除。AC9 の test。B: tracker ごと消えた。`SessionSeasonControllerTests.SpringAtmosphereVfx_SwitchRemovesSeasonOnly`・`DistanceSeasonIntegrationTests.SeasonSwitch_SingleRemove_DrainsBranch` が「季節の Remove が戻った時に枝の名前の `Find` が全部 null・捕捉した個体の `WhenEnded` が全部完了」を言明する |
| 7 | `NecessaryAlways` の子の `OnStabled` は親の `OnLoaded` より先に走りうる | 契約（`WaitService` は公開まで待つ。SS-1 で `PlayerScene` が移った） | SS-1 で済み。SS-3 では code を変えない。`PlayerScene.cs:154-158`（`SampleGame/InGame/InGameSession/PlayerScene/`）が `WaitService` を使っている事を判定 C が head で確かめる。B: code を変えていない（`PlayerScene.cs` の `WaitService` は base のまま） |
| 8 | `OnLoaded` → UIView の追加 → Stable → `OnStabled` の順 | 契約（`05-scene.md` の状態遷移: `Initializing` で ViewIn、その後 `Stable`、`OnStabled`。§5.14 の「節目の順」） | 文書（`05-scene.md` の状態の表と §5.14）。SS-3 では code を変えない。`InGameUI.cs:59` の comment を「契約の順」と書き直す。B: `InGameUI.cs:58` の comment を「契約の順（05-scene.md の状態遷移と §5.14 の節目の順）」に書き直した |
| 9 | 終端の event は `Removed` と `CancelCleanedUp` の 2 種だけ | 不要（個体の `WhenEnded` と `SceneEndReason` で読む） | `ISceneTerminalEvents`・`SceneDirectorTerminalEvents` の削除。B: 削除した（AC12 の 1 つ目が空） |
| 10 | 同じ名前の個体は辞書の上で重ならず、終端は名前だけで照合できる | 不要（個体の参照で照合する） | `SceneTerminalTracker` の削除。B: 削除した。major Event の完了は捕捉した個体の `Remove`（`MajorEventDriverTests.Completion_RemovesCapturedInstanceNotName`）、backend の `RequestRemove` は親の下の最新の世代だけ（`DistanceSeasonIntegrationTests.OldBranchDistanceRemove_DoesNotRemoveNextBranchCell`） |
| 11 | `IsSceneLoaded` はロード中も true（だから Stable は状態を直接読む） | 不要（backend は個体の `IsAvailable` で読む） | `SceneDirectorStreamingBackend.IsLoaded` の書き直し。AC3 の test。B: `IsLoaded` は `Find` の個体の `IsAvailable` と親の参照の一致（`SceneStreamingBackendTests.IsLoaded_OnlyAvailableUnderOwnParent`） |
| 12 | Loaded の通知より前に content の記録が付く | 残る（Editor の検証 probe `SampleGameUnitPlayProbe.cs:510-511` が具象の `GetContentLoadRecord` を Loaded の通知の中で読む。Game の判断ではなく Framework の観測の口が無い事による。記録の読み口を interface へ出すのは SS-5（program §8 の Content の行）） | program §9 の SS-5 の入力に送る（Phase D で harvest）。B: code を変えていない |

この他に `InGameSessionScene.cs:145` の「OnLoaded 中の AddScene は親ロード完了待ちとデッドロックし得る」は、`IScenes` の remarks（自分の個体の Ready に依存する完了を hook の中で await しない）が契約にした。comment を契約の参照に書き直す。B: `InGameSessionScene.cs` の該当の comment を、hook の中で自分の Ready に依存する完了を await しない事と `IScenes` の remarks の参照に書き直した。

### 2.5 設計の決定（A1）

- **D-1. 距離の backend を新しい入口の上の 1 本にする。** `SceneDirectorStreamingBackend` を `IScenes` の上に書き直す。constructor は `(IScenes scenes, ISceneInstance? parent = null)` と、互換の `(SceneDirector)`（`this(director, null)`）。`(ISceneOperations, ISceneQuery)` の constructor と `ITrackedSceneStreamingBackend`（`BeginAdd` / `BeginRemove` / `Closed`）は削除する。どちらも PR #285・SS-1 が `DistanceSceneOperations` のために足した物で、利用者は `InGameSessionScene` と `DistanceSceneOperations` と test の fake だけである（§1.2。置き換えの残骸）。型の名前は変えない（公開の型で、`21-scene-streaming.md` と Framework の test が参照する）。
  - `RequestAdd(cell, priority)`: 親があれば `AddChild(parent, cell, options)`、無ければ `Add(cell, options)`。options は `Priority = priority`、`TelemetryLevel = Verbose`（今と同じ）。戻りは要求の `AsUniTask()`（Ready で完了、拒否・NotReady・取り下げは例外。`WorldStreamingController` が観測する）。
  - `RequestRemove(cell)`: `Find(cell)` が null なら完了。親があって `Find(cell).Parent` が親と違う参照なら何もせず完了（他の枝の個体に触れない。I2）。それ以外は `Remove(instance, default, new SceneRemoveOptions { TelemetryLevel = Verbose }).AsUniTask()`（D-7）。戻りは寿命の終わりで完了する（C3。今の「保留して戻る」から変わる。`WorldStreamingController` は in-flight の印を長く持つだけで、政策は変わらない）。in-flight の Add のセルにも Remove が来るので、ロード中の個体と、受理済みで前の世代の通過を待つ次の世代も、同じ親の下なら外す（今の保留の撤去と同じ結果。害は無い）。
  - backend は枝ごとに作り、親を差し替えない。親は constructor で受けた個体の参照で持ち、名前（`Find(season)`）から解き直さない。
  - `IsLoaded(cell)`: `Find(cell)` が `IsAvailable` で、親があれば `Parent` が親と同じ参照。意味が「Stable」から「Ready（`OnStabled` の後）で撤去が始まっていない」に変わる。`ISceneStreamingBackend.IsLoaded` の doc comment と `21-scene-streaming.md` §8 を合わせて直す。
  - 置き場所: Framework の `Runtime/Streaming/`（今の file）。asmdef は変えない（`OneStarMaker.Runtime` の中で `SceneSystem` を参照済み）。
- **D-2. `SessionSeasonController` は `IScenes` と親の個体を直接受ける。** constructor は `(IScenes scenes, ISceneInstance? sessionParent, ISceneVolumeQuery volumes, CellCompanionSet, Func<Vector3?>, ILogger, driver の factory 2 つ)`。`ReadyAdder`・`BranchRemover` の delegate と `ISceneController`・`ISceneQuery`・backend・終端の event の引数を消す。季節は `sessionParent` があれば `AddChild(sessionParent, season, ct)`、無ければ `Add(season, ct)`（test の組み立て）。源流は `AddChild(seasonInstance, origin, ct)`。枝ごとに `new SceneDirectorStreamingBackend(scenes, seasonInstance)` を作って距離の driver へ渡す。閉鎖の観測は `scenes.Closed`。`_branchClosing` と旧い季節の個体の保持は残す（I3）。`AssertSingleStableSeason` は Game の不変の点検として残し、`Find` と `IsAvailable` で読む。
  - 季節の要求が受理された後に枝の確立が取消・失敗で抜けた時は、受理された季節の個体（`SceneRequest.Instance`）を必ず外す対象として残す。失敗はその場で `Remove` を 1 回 await し（AC8）、取消は待たずに抜けるが、その個体を `_activeSeasonInstance` に入れ `_branchClosing` を立てる（次の要求の `TearDown` がその個体の `Remove` を待ってから発行する。AC16）。季節が Ready の後の取り下げは個体を終わらせないので（`05-scene.md` §5.14）、Framework に任せない。
  - driver の `Start`（源流の Ready の後）は `_stopped` を見てから行う（停止が driver の生成と Start の間に来た時に loop を始めない）。
  - test の継ぎ目: fake の `ISceneController`・`ISceneQuery`・終端の event の上の controller の test は、実 Director の組み立て（`DistanceSeasonIntegrationTests.DistanceWorld`）へ移す。`IScenes` の fake は作らない（`SceneRequest`・`SceneRemoval` の internal の constructor には `InternalsVisibleTo("SampleGame.Tests")` で届くが、fake は Framework の契約の写しを Game の test に書く事になり、写しの誤りと製品の誤りを区別できない）。
- **D-3. companion の driver は、セルの個体を親に `AddChild` で出す。** 入力は `IScenes`、その枝の季節の個体（`ISceneInstance`。枝の生成の時に固定して渡し、差し替えない）、その枝の距離の driver（resident の名前の出所。枝の生成の時に固定した参照で、controller の可変な field を読まない）、companion の組、logger。旧い枝の driver が照合の残りを走らせても、次の枝の季節・driver を参照しない。セルの個体は `Find(cell)` で引き、`Parent` が今の季節の個体と同じ参照で `IsAvailable` な物だけを親にする。子の候補（`SceneResource.Children`）は、そのセルの個体の `TryGetService<CellScene>` で得た Scene の `SceneResource` から読む（`ISceneInstance` は `SceneResource` を公開しない。service は `IsAvailable` の間は公開されている）。1 回の照合の中では、引いたセルの個体の参照を最後まで使い、名前で引き直さない。`AddChild` の `Rejected(ParentLeaving / ParentEnded)` は、セルが外れた時の正常な結果として扱い、警告を出さず再試行もしない（次の照合はセルの今の個体を引き直す）。それ以外の失敗は今と同じく Warning を 1 回出す。子が既に在る（`Find(child)` の `Parent` がそのセルの個体）か in-flight なら出さない（`CellCompanionLoadRules.ShouldAdd` の入力をこの読みに替える）。Add の後の「親が入れ替わっていたら名前で Unload」は消す（セルの撤去が部分木として companion を閉じる。§2.4 の 6 と同じ契約）。loop の token は要求の取り下げとして渡す（今と同じく driver の `Dispose` で取り下げる）。`GetLoadedCompanionIdentities` も同じ読みにする。
- **D-4. major Event の driver は、季節の個体を親に `AddChild` で出し、通知先を context で渡す。** 入力は `IScenes`、季節の個体、logger。通知先は SampleGame の小さな型 `MajorEventCompletion`（`Action` を 1 つ持つ sealed class。`SceneContext` の key は型なので `Action` を直接入れない）を `SceneContext` に入れて `SceneAddOptions.Context` で渡す。`SeasonMajorEventScene` は `OnStabled` で `Context?.Get<MajorEventCompletion>()` を読み、受付を始める（Context は PreLoad の後、Unity のロードの前に入る。`SceneDirector.Loading.cs:693-696`〔確認〕）。`SetCompletionHandler` と、controller の `IssueMajorEventAdd`・`CompleteMajorEventAddAsync`・`AttachMajorEventCompletion` は消す。
  - 状態: 発行の番号（`issueId`）と Loading を `AddChild` を呼ぶ前に立てる（`AddChild` の中で生成が同期に進み、`OnStabled` と完了の通知まで届きうるため）。要求が Ready で Live（Loading の時だけ。Ending を Live で上書きしない）。完了の通知は Loading と Live の両方で受け、Ending にして個体の `Remove` を 1 回出す。通知が `AddChild` の戻りの前（個体の参照を driver が持つ前）に来たら「完了あり」の印だけを立て、`AddChild` が戻って `request.Instance` を得た直後に `Remove` を出す。NotReady で Ending。要求の決着と個体の `WhenEnded` の両方を観測して Idle。同期の拒否（`Instance` が null）は Error を 1 回ログして Idle。`Request` の戻りは Accepted のまま（「Add を 1 回発行した」の意味は変わらない）。古い発行の通知は今と同じく `issueId` で捨てる。
  - `Admit` は副作用の無い静的な判定のまま、季節の入力を `SceneBase` の 2 つと `seasonStable` から、季節の個体の 3 つの読み（終わったか、`Find(season)` が同じ参照か、`IsAvailable` か）に替える。構造の判定（NotSeasonChild・NotOnDemand・StreamByDistance）は、controller が枝の確立の時に捕捉した季節の `SceneBase.SceneResource` を driver の constructor で受けて読む。理由の集合と順は変えない（§1.3）。
  - context は個体を作った要求の物だけが入り、合流した要求の context は捨てられる（`SceneDirector.Instances.cs:279-310`、`Loading.cs:693`）。driver が `AddChild` を出すのは Idle の時だけで、Idle は前の個体の `WhenEnded` を観測した後なので、同じ名前の生きた（閉じていない）個体は無く、合流は起きない（driver はその枝の Event の唯一の発行元）。B は `AddChild` の直前に `Find(event)` が null か閉じ始めている事を確かめる。生きた個体が在れば `AddChild` を出さず、Error を 1 回ログして `Rejected(OtherEventActive)` を返す（理由の集合を増やさない。driver が唯一の発行元という前提が破れている事を示す）。そうなる経路を B が見つけたら、前提の誤りなので Phase A へ戻す。合流した要求を終端まで観測する経路は作らない。
  - 置き場所: `MajorEventCompletion` は `World/`（`SeasonMajorEventScene` の隣。Scene が読む型なので Scene の側に置く）。
- **D-5. 台帳を消す。** 発行の登録・停止の拒否は `_stopped` と各 driver の停止が持つ（今も持っている）。失敗の回収（`ReleaseCapturedOnFailureAsync`）は季節の個体の `Remove` 1 回にする（源流は季節の部分木なので一緒に閉じる）。test の観測口（`Registry`・`Tracker`・`Distance`）は消し、test は個体（`Find`・`WhenEnded`）と Director の記録で見る。
- **D-7. `IScenes.Remove` に撤去の span の水準を渡す口を足す（観測を変えないため）。** 旧い経路はセルの撤去を `TelemetryLevel.Verbose` で書く（H-3。`SceneDirectorStreamingBackend.cs:63`）。新しい `Remove` は撤去の span を常に `Summary` で書く（`SceneDirector.Instances.cs:1373`）〔確認〕ので、そのまま移すとセルの撤去の span が Summary の出力に増え、program §10 の 5「観測は足すだけ」に反する。`SceneAddOptions` と同じ形の `SceneRemoveOptions`（`TelemetryLevel`。既定は `Summary`）を足し、`IScenes.Remove(ISceneInstance, CancellationToken, SceneRemoveOptions? options = null)` と名前の糖衣に任意の引数で渡す。水準を効かせる所は、旧い経路が呼び手の水準で書いていた所と同じにする（外部計画レビュー 2 巡目の指摘で範囲を決めた）。
  - **撤去の権限を取った `Remove` が書く stage**: `CancelRequested`（締切の前の取消。`SceneDirector.Instances.cs:1288`）、`Deferred`（締切の後・Ready の前の印。`:1296`。Ready の公開の観測の最中・NecessaryAlways の子の遅らせ。`:1313`）、即時の撤去と、遅らせた後に `StartRemovalAfterReady` が始める撤去（`RemoveForRemovalAsync`・`StartReadyRemoval` のどちらの経路でも、その `Remove` が撤去の印を立てた物）の `Completed` / `Failed`（`:1373`）。水準は、撤去の権限を最初に取った `Remove` の options の値を個体に記録して使う。
  - **変えない stage**: 合流の `AlreadyUnloading` / `AlreadyDeferred`（今も `Verbose`）、政策・需要 0・回収の予約で始まる撤去（今の水準のまま）、旧い入口の経路（呼び手の水準のまま）。
  - 同じ世代へ後から別の水準の `Remove` が来ても、最初の `Remove` の値が勝つ（Add の options の「個体を作った要求の値だけが効く」と同じ規則）。
  - span の名前・stage・項目は変えない。`SceneRemoveOptions` の置き場所は `SceneSystem/SceneRequest.cs`（`SceneAddOptions` の隣）。`SceneSystem` の中の変更は、上の stage を書く所への水準の受け渡しに限る（file は撤去の span を書く所。B が特定し、判定 C は diff の中身が水準の受け渡しだけである事を読む）。
- **D-8. 発行の停止は、発行の直前の同期の確認で行う（I4）。** 台帳は戻さない。停止の印は controller の `_stopped` 1 つで、`StopWorldOperations` が同期に立てる。確認する場所は次の 4 つで、どれも要求を出す呼び出しの直前に同期に見る。
  - 距離: 枝ごとの backend を、controller の中の薄い停止ゲート（`ISceneStreamingBackend` を包む private の class。状態は controller の停止の印を読むだけで、要求も個体も数えない）で包んで距離の driver へ渡す。`RequestAdd` は停止の後なら内側へ渡さず、失敗したタスクを返す（Tick の同期の stack へ投げない。今の `DistanceSceneOperations.RequestAdd` と同じ）。`RequestRemove` と `IsLoaded` はそのまま通す。`WorldStreamingController` は変えない。
  - 季節・源流: `AddChild` の直前に `_stopped` を見る（今の `ThrowIfCannotIssueAdd` と同じ位置。`TearDown` の await の後と、季節の Ready の後の源流の Add の前）。
  - companion: 各 `AddChild` の直前に driver の token（`Dispose` で取り消される）を見る（今の `SessionCellCompanionLoadDriver.cs:198` と同じ）。
  - major Event: `Admit` の `Stopped`（今と同じ）。
  - driver の `Start`（初回の Ensure の `WorldReady` の後と切替の後）は `_stopped` を見てから行う（D-2 の Start の規則）。
- **D-6. 停止の扱い（SS-1 から移送した入力の 7）。** (a) 締切の後・Ready の前の Session の取消は要求の取り下げとして効き、取り下げた季節は Framework が Ready の後に外す（`Withdrawn`）。ただし Ready の後の取消は個体を終わらせない（`05-scene.md` §5.14）ので、受理された季節の個体は D-2 のとおり controller が外す対象として残し、次の要求の前に `Remove` を待つ（A2 の反証が、base の code で取消の後に季節が残り次の季節と並ぶ順序を示した。AC16）。(b) 失敗の型が `SceneNotReadyException` になる事は、WorldReady の失敗の型としてそのまま返す（今も呼び手は型で分けていない〔確認。`EnsureInitialWorldAsync` は log して投げ直すだけ〕）。(c) 観測の登録が try の外にある件は、台帳の削除で消える。

### 2.6 ここでは答えない問いと所有する後続

| 問い | 所有 |
|---|---|
| 旧い member（`ISceneController.AddScene` / `UnloadScene`、`ISceneOperations`）を消すか糖衣として残すか。待たれない旧い `BeginAdd` の失敗のログ（SS-2 から移送した入力の 2） | program §10 の 4（SS-3 の後）。SS-3 は Phase D で、移行の後の SampleGame と test の呼び手の数を program の SS-4 の入力に書く（`ISceneController` の糖衣化と同じ所を触るため） |
| content の記録を Loaded の通知の中で読む probe（§2.4 の 12） | SS-5 |
| `InGameUI`・`ResultScene`・`MajorEventStartBinder` の `GetLoadedScene` による親の service の引き方 | 所有なし（発行元ではない。`WaitService` へ移すかは、その画面を触る次のスライスが決める）。Phase D で program §13 の「未確認」に 1 行置く |
| Update の gate と距離のセル（SS-R1） | SS-R1 |

### 2.7 スライス分割の判断

検討した契機: 独立した変更理由の混在（Framework の backend の 1 本化と、Game の 4 つの発行元の移行と、台帳の削除）。

分割しない。理由: (1) 台帳（registry・tracker）は季節・源流・companion・major Event が共有していて、どれか 1 つでも旧い入口に残る間は消せない。発行元ごとに分けると、program §10 の 2 が禁じる「2 つの追跡を同じ個体に重ねたまま」の中間の状態を、分けた数だけ main に置く事になる。(2) backend の 1 本化は距離の発行元の移行そのもので、親を持つ backend が無ければ距離を移せない。(3) 変える理由は「発行元が親の個体を指す」1 つで、Framework の側の変更は backend の 1 file に閉じる。B は発行元ごとに commit を分けてよい（公開の前に整理する）。

### 2.8 判定定義

- **GO:** §2.3 の受け入れ条件の test が全部、判定 C の限定 run の XML に在って `Passed`。§5.4 の誤った実装の patch が全部、名指しの test を赤にする。AC12 の機械検査が空。AC13・AC14 の表が照合で全部合う。
- **NO-GO:** 上のどれかが成り立たない。表・XML に無い test、`Passed` でない test は証拠不足として NO-GO に数える。

停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。

### 2.9 その他

- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: §1.3
- 未決事項: なし

## 3. 責務マップ

| file | 責務（一文） | 変更理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 現在行数 → 予想 |
|---|---|---|---|---|---|---|---|
| Framework `Runtime/Streaming/SceneDirectorStreamingBackend.cs` | 名前だけの政策の要求を、親の個体の下の要求へ写す | 発行の入口の変更 | 状態を持たない（親の参照だけ）。寿命は枝（作った呼び手） | `IScenes`・`ISceneInstance` | constructor 2 つ。`ITracked` の 3 member を消す | Framework の EditMode（実 Director） | 82 → 約 90 |
| Framework `Runtime/SceneSystem/IScenes.cs`・`SceneRequest.cs`・`SceneDirector.Instances.cs`（撤去の span を書く所が他の partial にあればその file） | `Remove` に撤去の span の水準を渡す（D-7） | 観測の水準を保つ | 撤去の flow（既存） | 既存 | `SceneRemoveOptions` の追加と `Remove` の任意の引数 | Framework の EditMode | 62・382・1412 → それぞれ約 +5・+15・+10 |
| Framework `Runtime/Streaming/ITrackedSceneStreamingBackend.cs` | （削除） | 置き換えの残骸 | — | — | 公開 interface の削除 | — | 24 → 0 |
| Framework `Runtime/Streaming/ISceneStreamingBackend.cs` | 政策と機構の境界 | `IsLoaded` の意味の文言 | — | — | doc comment だけ | — | 22 → 22 |
| SampleGame `Streaming/Runtime/Season/SessionSeasonController.cs` | 季節の枝の直列化・確立・撤去・driver の生成 | 発行の入口、台帳の削除 | 枝の状態。寿命は `InGameSession` の OnLoaded から OnPreUnLoaded | `IScenes`・`ISceneInstance`・`ISceneVolumeQuery`・driver | internal | SampleGame EditMode（実 Director） | 716 → 約 420 |
| SampleGame `Streaming/Runtime/Season/MajorEventDriver.cs` | 1 枝の major Event の受理・発行・完了・終わりの観測 | 発行の入口、終わりの観測を個体へ | 枝 1 本 | `IScenes`・季節の個体 | internal | `Admit` は純関数の test、状態は実 Director | 415 → 約 360 |
| SampleGame `Streaming/Runtime/Companion/SessionCellCompanionLoadDriver.cs` | resident のセルの companion を選んで出す | 発行の入口 | 枝 1 本 | `IScenes`・季節の個体の供給 | internal | 選び方は既存の test、発行は実 Director | 266 → 約 230 |
| SampleGame `World/SeasonMajorEventScene.cs` | Event の中身（VFX と完了の受付） | 通知先の受け取り方 | Scene の個体 | `SceneContext` | なし（`SetCompletionHandler` を消す） | Vfx の EditMode | 174 → 約 172 |
| SampleGame `World/MajorEventCompletion.cs`（新設） | context で渡す完了の通知先 | — | 要求の発行元が作り、個体が読む | なし | internal | AC6 | 0 → 約 20 |
| SampleGame `InGameSessionScene.cs` | Session の service と枝の組み立て | 組み立ての口 | Scene | `Scenes`・`Self`・`SceneVolumes` | なし | 既存 | 175 → 約 160 |
| SampleGame `Streaming/Runtime/IssuedOperations/*`（3 file）、`Interfaces/IssuedOperations/ISceneTerminalEvents.cs`、`Distance/DistanceSceneOperations.cs` | （削除） | 置き換え | — | — | — | — | 861 → 0 |

asmdef・namespace・フォルダの追加は無い（`MajorEventCompletion` は既存の `World/`）。空になる `IssuedOperations/` のフォルダ（Runtime と Interfaces）は `.meta` ごと消す。

**行数の警報。** `SessionSeasonController.cs` は 500 行を超えているが、減る（716 → 約 420）。責務は「枝の直列化・確立・撤去・driver の生成」の 1 つの変更理由（季節の枝の手順）で、台帳の decorator（`IssuedSceneController`）が抜けて凝集が上がる。分割しない。

## 4. 実装計画

- 変更対象: §3 の表。test は §5。
- 順序（commit の単位の目安）: (1) `SceneRemoveOptions`（D-7）、backend の 1 本化と Framework の test（AC3・AC4・AC17）。(2) 距離の発行元と季節・源流を移し、`DistanceSceneOperations`・`ITracked` を消す（AC1・AC2・AC8・AC9・AC11）。(3) companion を移す（AC5）。(4) major Event を移す（AC6・AC7）。(5) 台帳・終端の追跡を消し、`InGameSession` の組み立てを直す（AC10・AC12）。(6) test の対応の表と §2.4 の表の示し方を埋める（AC13・AC14）。(7) 文書の comment（§2.4 の 8・`InGameSessionScene.cs:145`）。
- Phase B から Phase A へ差し戻す条件: §2.5 の D-1〜D-6 で受け入れ条件を満たせない（例: context が `OnStabled` より後に入る経路がある、major Event の要求が合流して context が入らない経路がある、`Find` の `Parent` の比較で I2 を守れない順序がある）。`MajorEventRejectReason` を増やす・順を変える必要。Framework の `SceneSystem` の振る舞いの変更が要る。asmdef の参照の追加が要る。削除する Game の test の言明に対応する test が無く、作るのに Framework の変更が要る。
- 対象外を維持する方法: `WorldStreamingController`・`ISceneController`・`ISceneOperations` の code を変えない。`SceneSystem` の差分は D-7（撤去の span の水準の受け渡し）だけにする（判定 C が §5.2 の 3 つ目で見る）。

## 5. テストとレビュー計画

- 単体テスト: `MajorEventDriver.Admit`（純関数。既存の表の test を新しい入力へ書き直す。理由と順の言明は変えない）。`CellCompanionLoadRules`・`CellCompanionPolicy`・`CellCompanionRoleClassifier`（変えない）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.Streaming|SampleGame.Tests.Streaming|SampleGame.Tests.Rendering.Vfx.SeasonMajorEventPlayTests`（`OneStarMaker.Tests.Streaming` は Framework の Streaming の test と、SampleGame の Streaming の test の大半を両方選ぶ）（`SeasonMajorEventPlayTests` は `-WithGraphics` で流す。SS-2 の全回帰で描画の無い条件で落ちた）。変えた型・member を参照する既存の test を `git grep` で足す（例: `SampleGame.Tests.App.GameSceneLoggingTests` が季節の枝を組むなら足す）。
- 判定必須テスト: §2.3 の表の名指しの test と §5.3 の対応の表の test の限定 run。移植で名前が決まる test（§2.3・§5.4 の「移植後の名前」）は、B が §5.3 の表に決めた完全名を書き、その完全名を限定 run と patch の run の両方の照合の対象にする（表に書いた test が XML に無いか `Passed` でなければ証拠不足）（上の起点 filter と同じ集合で足りる。表の test が XML に在って `Passed` を見る）。AC12 の機械検査。全 EditMode 回帰は含めない。
- 統合・Unity テスト: 全部 EditMode。季節の枝は実 Director と `FakeSceneFactory` の合成の木（`DistanceSeasonIntegrationTests.DistanceWorld`）で組む。
- 操作・実行時・目視条件の検証経路: 対象なし（最低条件は全部 EditMode の test と機械検査で閉じる。Play・Player・目視の条件を持たない）。
- 未知の操作経路: なし。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 判定 C の照合 script の方式: なし（XML の照合と `git grep`）。
- 全回帰ゲートの適用除外: なし。判定 C の GO と証拠の監査の PASS と、両者の所見の突き合わせの後、最終の head で 1 回流す。
- 全回帰ゲートの実行条件: `pwsh tools/run-tests.ps1 -WithGraphics`（空 filter）。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`、§5.2。
- A0/A1 主担当: Anthropic の model（この session）。
- 独立レビュー・証拠の監査: 行う（`risk: high`）。担当は Phase A〜C に関与していない担当。使える別系列（OpenAI の Codex）があれば充て、無ければ Anthropic の新しい session で `独立性制約あり` と記録する。独立レビューは発見 C と同じ head を、発見 C の所見を渡さずに読む。
- 独立レビューと証拠の監査で特に確かめる事（外部計画レビューの E-1）: Game の test を消しても保証が弱まらない事。消す Game の test は 16 件（`IssuedSceneOperationRegistryTests` 6、`SceneTerminalTrackerTests` 4、`DistanceSceneOperationsTests` 4、`SessionSeasonControllerTests` の `Ensure_AddCompleteIsNotStable`・`MajorEventIssueWithoutCapture_WaitsForOriginalAddToFail` 2）。§5.3 の対応の表の各行について、対応先の test が元の言明と同じ事を言明しているかを、test の code を読んで確かめる（表に書いてある事を信じない）。
- 独立性の推奨: `risk: high` なので、独立レビューと証拠の監査には Phase A（起草・A2・A3 は Anthropic の model）・B・C に関与していない系列を優先する。満たせない時は同じ系列である事と共通の盲点がありうる事を §8 に書く。

### 5.1 A2 の独立レビューと A3 の採否

**A2 の入力版。** 固定 base `be0d2c8b` の clean な detached checkout と、HANDOFF の A1 初稿の固定 copy（sha256 `170c50c5b580b52aff76eb8f28ff40ece1b972ab9ecc26f208f7b8095a33bd8e`）。3 件とも開始時に HEAD・clean・hash を照合した。互いの所見は渡していない。担当はどれも起草と同じ Anthropic の model の別の subagent（独立性制約あり: 起草と同じ model。共通の盲点がありうる）。

| A2 | 観点 | 入力 |
|---|---|---|
| R-A | アーキテクチャゲート（`architecture-gates.md` の 7 項目と、計画が依拠する code の事実） | 上の base と copy |
| R-P | 目的レビュー（問いは固定の 2 つ） | §1.1 の目的・利用者の原文だけ（sha256 `c60e222c100241ef5e6637cc4430923b0c5d31274729f6af2696efc7fc3778cd`） |
| R-F | 不変条件の反証と、誤った実装が GO になる反例（計画の変更は実装済みと仮定） | 上の base と copy |

A0 だけを読む代替構成のレビュー（R-X）は、外部計画レビューで risk を high に上げた後に足した（下の E-1）。

**A3 の採否**（統合担当: 起草と同じ session）。

| # | 指摘（要点） | 出所 | 採否 | 反映 |
|---|---|---|---|---|
| 1 | §2.3・§5.4 の test の完全名の接頭辞が base の namespace（`OneStarMaker.Tests.Streaming`）と違う。AC9・P10 の class の誤り。`DistanceBranchClosureTests` は 6 件 | R-A（阻害） | 採用 | 接頭辞の段落、AC9 の列挙、P10、起点 filter を直した |
| 2 | companion と `Admit` の構造の判定が使う `SceneResource` の出所が D-3・D-4 に無い（`ISceneInstance` は公開しない） | R-A（阻害） | 採用 | D-3 はセルの `TryGetService<CellScene>`、D-4 は controller が捕捉した季節の `SceneResource` を constructor で受ける |
| 3 | 合流した要求には context が入らない | R-A | 採用 | D-4 に「Idle の時は合流しない」理由と、合流の時の扱い、§4 の差し戻し条件を足した |
| 4 | fake を作らない理由の「internal で届かない」は誤り（`InternalsVisibleTo("SampleGame.Tests")`） | R-A | 採用 | D-2 の理由の文を直した（決定は変えない） |
| 5 | risk の行に `IsLoaded` と `RequestRemove` の意味の変更を書くべき | R-A | 採用 | §0 の risk に 2 つの意味の変更と normal の根拠を書いた |
| 6 | `WorldStreamingController` は in-flight の Add のセルにも Remove を出す | R-A・R-F | 採用 | §1.2 と D-1 を直し、AC2 にロード中の場合を足した |
| 7 | §5.3 の件数（registry 6、tracker 4、`ITracked` の fake 4） | R-A | 採用 | §5.3 と §1.2 を直した |
| 8 | P5 を当てても AC5 の test が GO になる（名前だけの Add も閉じ始めたセルの下では拒否される） | R-F（阻害） | 採用 | AC5 を「C1 を引いた後に C1 が外れ、同じ名前の C1' が Ready」の配置にし、test 名を `CompanionAdd_AfterCellReentry_IsRejected` に替えた |
| 9 | I3 が破れる: 季節が Ready の後・源流の Ready の前の取消で、季節の個体を保持せずに抜け、次の季節が並ぶ。D-6(a) の前提（Framework が外す）は Ready の後の取消に当たらない | R-F（阻害） | 採用 | D-2 に受理した季節を外す対象として残す規則、D-6(a) の訂正、AC16・P14 を足した |
| 10 | AC11 の新設 test は実経路（Tick は同期）では誤りを殺せない。backend の使い回し・名前で親を解く誤りが素通り | R-F（阻害） | 採用 | AC11 を旧い backend の参照を直接呼ぶ手順に固定し、D-1 に「枝ごとに作り、親を参照で持つ」を書き、P13a・P13b を足した |
| 11 | P8（名前の Remove）を当てても AC7 の test が GO になりうる | R-F（阻害） | 採用 | AC7 に E1 の撤去を止めて E1' を受理させる配置を書いた |
| 12 | AC3 の「別の親」を同じ名前の次の世代にし、Ready の前に Stable の個体を入れる | R-F | 採用 | AC3 を直し、P3 を `Parent.Identity` の比較に、P4b を足した |
| 13 | AC10 の「個体の数」の定義が曖昧 | R-F | 採用 | 「停止の後に出た Add の要求が 0」に直した |
| 14 | `Admit` の季節の入れ替わりの参照の比較を null の判定で済ませる誤りを殺す patch | R-F | 採用 | P15 |
| 15 | 停止と driver の Start の競合（Start の前に `_stopped` を見る） | R-F | 採用 | D-2 に足した。本番では Session の撤去で源流が NotReady になるので AC は足さない（既存の AC10 の範囲） |
| 16 | `InGameUI` の comment は 59 行目 | R-A | 採用 | 直した |
| R-P | 目的レビューの回答（保証: 古い親への遅れた要求は効かない、受理と撤去の競合で漏れない、Remove 1 回で終端が分かる、拒否は値で区別できる、同じ名前の出し直しの挙動が決まっている、残る待ちは Game の判断の理由を書ける、既存の契約を壊さない。作らない: 世代番号・枝の ID を利用者の入力にしない、Framework に発行元の registry・季節の概念を入れない、台帳を Framework へ移しただけの物、拒否の自動の再試行、枝ごとの token の連結を必須にしない、`SceneState` や通知の種類の追加、旧い入口の削除を混ぜない、網羅のための観測の包み） | R-P | 初稿と突き合わせた | 初稿に無い保証は無かった（どれも I1〜I4・AC1〜AC11・§2.4 と、SS-1・SS-2 の契約で覆っている）。初稿が作る要らない物も無かった（利用者の入力は親の個体だけで、Framework に足すのは backend の親の引数だけ。旧い入口の削除は対象外にしている）。目的・利用者の文言は変えていない |

影響する A2 観点の再レビュー: 行わない。変更は受け入れ条件の配置の具体化、事実の訂正、D-2 の取消の経路の規則（AC16）で、責務の配置・依存・公開面（R-A の観点）を変えていない。D-2 の追加は I3 を守る規則を足す向きで、R-F の指摘をそのまま閉じる。外部計画レビュー（Draft PR）で 1 巡読む。

**外部計画レビュー 1 巡目（PR #306 のコメント、対象 `c3586518`、2026-12-17）と、それを受けた A2 の追加。**

| # | 指摘（要点） | 出所 | 採否 | 反映 |
|---|---|---|---|---|
| E-1 | risk を high に上げる。program の normal は「Game と Streaming の backend だけ」と見た時の割り当てだが、計画は公開面（`ITracked`・constructor の削除、`IsLoaded`・`RequestRemove` の意味）を変える。独立レビューと証拠の監査を入れ、Game の test 16 件を消しても保証が弱まらない事を確かめる | 外部計画レビュー | 採用 | §0 の risk、§5（独立レビュー・証拠の監査を行い、16 件の対応の表を test の code で確かめる事を見る点に足した）、§8 の状態、C' の欄、program の SS-3 の行と §0 の risk の行を直した。`phases-and-handoff.md` が公開 API を変えるスライスを高リスクの例に挙げるのはそのとおりで、A1 の normal の根拠（利用者が 1 つ）は risk の判断の基準ではなかった |
| E-1' | high にしたので、A0 だけを読む代替構成のレビュー（R-X）を A2 に足した。入力は §1 だけの固定 copy（sha256 `3ac6adfa23226be887e10426e948e750c9293c6014bf2cf89c03c85d2b39093c`）と base `be0d2c8b`。`docs/handoff/` と PR は読ませていない。起草と同じ model の別 subagent（独立性制約あり） | 主担当 | — | 下の R-X の行 |

R-X の回答は、初稿と同じ構成（親の個体を指す `AddChild` と個体の `Remove`、Framework の backend に親を持たせる、context で完了の通知先を渡す、実 Director の test、スライスを分けない）を独立に出した。初稿と違う所と採否:

| # | R-X の指摘 | 採否 | 反映 |
|---|---|---|---|
| X-1 | `IScenes.Remove` に Telemetry の水準の引数が無いので、セルの撤去の span が Verbose から Summary に変わる（H-3。観測は足すだけに反する） | 採用 | D-7（`SceneRemoveOptions`）、AC17、P16。§3・§4・§5.2 の `SceneSystem` の差分の範囲を直した |
| X-2 | companion の loop が親のセルの撤去の後の拒否を失敗として扱うと、警告が増える | 採用 | D-3 と AC5 に、拒否は正常な結果で警告しない事を書いた |
| X-3 | `ITrackedSceneStreamingBackend` は消さず、旧い member の扱いへ呼び手の数として渡す | 不採用 | 置き換えの残骸である（`DistanceSceneOperations` のために足し、利用者はそれと test の fake だけ。§1.2）。AGENTS.md の「置き換え残骸と確認できたものだけが削除候補」に当たる。残すと、旧い `SceneOperation` を転送するだけの公開 interface が、旧い member の扱いが決まるまで利用者 0 のまま残る。旧い member（`ISceneController`・`ISceneOperations`）の扱いは §2.6 のとおり別に決める |
| X-4 | major Event の完了の通知に個体の参照を添え、旧い世代の遅れた通知を参照で捨てる | 不採用（同じ保証が既にある） | driver は発行ごとの番号（`issueId`）で古い通知を捨てる（`MajorEventDriver.cs:356-361`）。D-4 はこれを変えない |
| X-5 | 源流と距離のセルは同じ名前の個体に合流するので、片方の `Remove` がもう片方の使う個体を外す | 確認（今と同じ振る舞い） | 今の名前の Unload と同じ結果で、既存の `OriginReturnsAsDistanceCell_WaitsForSecondLifetime` が見ている。計画は変えない |

影響する A2 観点の再レビュー: D-7 は `SceneSystem` の公開面を足すので、アーキテクチャゲート（R-A）の観点に当たる。足すのは `SceneAddOptions` と同じ形の任意の引数 1 つで、依存・所有者・寿命・状態を変えない。外部計画レビューの 2 巡目で、D-7 と risk の変更の差分を読む。

**外部計画レビュー 2 巡目（PR #306 のコメント、対象 `000b4972`、2026-12-17）。** 判定は「構成は賛成。修正の後に凍結を再判定」。

| # | 指摘（要点） | 採否 | 反映 |
|---|---|---|---|
| E2-1 | I4: 「Tick は同期だから停止の後の発行は無い」は再入を除けない（Tick の中の `PreLoading` の通知から停止に再入すると、Tick の残りが次の Add に届く。季節は停止だけでは閉じない）。発行の直前の確認（季節・源流）と、`WorldReady` の後の Start の再入も | 採用 | I4 の経路 (3)〜(5)、D-8（薄い停止ゲートと 4 つの確認の場所）、AC10 の再入の 2 場合、P17・P18 |
| E2-2 | D-7・AC17: 撤去の telemetry は即時の `Remove` の span だけでは保てない（`CancelRequested` / `Deferred` と、遅らせた撤去の `Completed`）。最初の所有者の水準が勝つ事の試験、即時の経路だけに効かせる誤りを殺す事 | 採用 | D-7 に水準を効かせる stage と変えない stage を書き、AC17 を (a)〜(g) の場合に広げ、P19・P20 を足した。`SceneSystem` の差分の file の制限は、撤去の span を書く所に合わせた |
| E2-3 | D-3: companion の driver の親の供給口（`Func<ISceneInstance?>`）が可変な field を読む実装を許す | 採用 | D-3 を枝の生成の時に固定した季節の個体と距離の driver に替え、AC5 に旧い枝の driver の照合の場合、P21 を足した |
| E2-4 | D-4: `AddChild` の戻りの前・Loading の間の完了の通知を落とさない事、Ready の継続が Ending を Live で上書きしない事、合流を見つけた時の扱いを明確に | 採用 | D-4 の状態の規則と合流の時の扱い（Add を出さず `Rejected(OtherEventActive)`、前提の誤りなら Phase A へ）、AC7、P22 |
| E2-5 | PR の本文の AC・P の数を HANDOFF と揃える | 採用 | PR の本文を直した |

影響する A2 観点の再レビュー: 行わない。E2-1〜E2-4 は不変条件を守る規則と受け入れ条件を足す向きで、責務の配置・依存・公開面を変えない（D-8 のゲートは controller の中の private の class。D-7 は E-1 の時点の公開面のまま、効かせる範囲を決めた）。外部計画レビュー 3 巡目は、この修正差分を読む。

**外部計画レビュー 3 巡目（PR #306 のコメント、対象 `2ee3c19d`、2026-12-17）。** 判定は「凍結の前に 2 点を直して再確認」。

| # | 指摘（要点） | 採否 | 反映 |
|---|---|---|---|
| E3-1 | AC5 の旧い driver の test（P21 の名指し）が AC5 の名指しの欄に無く、判定必須の集合から漏れる。移植後に名前を決める test も照合の対象にする | 採用 | AC5 の名指しの欄に足した。§5 の判定必須に、移植後の完全名を §5.3 に書いて限定 run と patch の run の照合の対象にする規則を足した |
| E3-2 | `WorldReady` の完了の同期の継続からの停止の再入（I4 の経路 (5)）を見る test が無い | 採用 | AC10 にこの順序を足し、`StopInWorldReadyContinuation_DoesNotStartDrivers` と P23 を足した |
| E3-3 | Phase C の確認観点（AC17 の stage ごとの言明、patch の run が狙った誤りで失敗した事の確認） | 採用 | §5 に「判定 C の確認観点」として書いた |

影響する A2 観点の再レビュー: 行わない（受け入れ条件と判定の読み方を足しただけで、設計を変えていない）。

**外部計画レビュー 4 巡目（凍結の前の再確認。PR #306 のコメント、対象 `cd6485f2`、2026-12-17）。** 判定は「A3 凍結可（計画レビュー GO）」。E3-1〜E3-3 の解消を確認し、2 巡目の D-3・D-4・D-7・D-8 の対応も保たれているとした。B・C への注意 2 点（P21 の配置、P23 の観測。阻害ではない）は、§5 の判定 C の確認観点に書いた。

照合の試行: 対象外（判定 C の照合 script を持たない）。

**判定 C の確認観点（外部計画レビュー 3 巡目から）。**

- AC17 は stage ごと（`CancelRequested`、2 種類の `Deferred`、即時と遅らせた後の `Completed`）に、test がその stage の span の水準を言明しているかを読む。P19 は複数の stage の誤りをまとめて入れるので、1 つの stage が赤になった事で他の stage も検証済みとは扱わない。言明の無い stage があれば AC17 の証拠不足。stage ごとの patch は求めない。
- patch の run では、名指しの test が XML に在って実行され、狙った誤りによって失敗した事を生の結果（失敗の message と位置）で確かめる。compile の失敗、XML の欠落、別の原因の失敗を検出と扱わない。
- **P21 と AC5 の配置（4 巡目の注意）。** 旧い companion の driver は `Dispose` の後なら `ReconcileOnceAsync` の冒頭の `_disposed` の確認だけで正常に終わるので、旧い参照を呼ぶだけでは、可変な field を読む誤りでも赤にならない。B は、参照の固定を確かめる経路（driver が季節・resident を読む所）まで実際に到達する配置にする（例: 照合の途中の await で止めている間に枝を切り替え、再開した照合が次の枝を引かない事）。製品の停止の確認を弱めたり、新しい機構を作ったりしない。判定 C は P21 の失敗の位置がその経路である事を見る。
- **P23 と AC10 の観測（4 巡目の注意）。** `WorldReady` の継続が driver の `Start` より前に走った事と、停止の後に Start しない事（既に Start 済みの driver があれば停止した状態を保つ事）を test が言明している事を見る。

### 5.2 機械検査（AC12）

判定 C が head で流し、出力が空である事を見る。

```text
git ls-files | grep -E '(IssuedSceneOperationRegistry|SceneTerminalTracker|SceneDirectorTerminalEvents|ISceneTerminalEvents|DistanceSceneOperations|ITrackedSceneStreamingBackend)\.cs$'
git grep -n -E '\b(ISceneController|ISceneOperations|ISceneQuery|GetLoadedScene|IsSceneStable|IsSceneLoaded|AddScene|UnloadScene|ITrackedSceneStreamingBackend)\b' -- 'unity/Assets/SampleGame/InGame/InGameSession/Streaming/' 'unity/Assets/SampleGame/InGame/InGameSession/InGameSessionScene.cs'
git diff --stat <implementation base> <head> -- unity/Assets/OneStarMaker/Scripts/Runtime/Streaming/WorldStreamingController.cs 'unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/'
```

3 つ目は `WorldStreamingController` を変えていない事と、`SceneSystem` の差分の中身が D-7（`SceneRemoveOptions` の追加と、撤去の span の水準の受け渡し）に限られる事を見る（判定 C が差分の全部を読む）。`InGameSessionScene.cs` の constructor の引数（`ISceneQuery sceneQuery, ISceneController sceneController`）は `SceneBase` の constructor へ渡す物なので 2 つ目に当たる。B はこの 2 行を `SceneBase` の基底の呼び出しだけに残し、判定 C は 2 つ目の出力のうち `InGameSessionScene.cs` の constructor の宣言と `base(...)` の行だけを除外として読む（他の行が 1 つでも在れば不合格）。

### 5.3 削除・書き直す test の対応の表（AC13）

B が埋める。行の単位は削除または書き直す test の method。列は「元の test」「言明（1 行）」「扱い（移植 / 書き直し / 削除）」「対応する test の完全名」「対応の理由」。最低限、次の行を持つ。

| 元の test（class） | 扱いの既定 |
|---|---|
| `IssuedSceneOperationRegistryTests` の 6 件 | 削除。言明（停止後の拒否、世代の取り違えをしない）は、AC10 と Framework の個体の参照の test（`SceneInstanceContractTests` 等。B が名指す）に対応させる |
| `SceneTerminalTrackerTests` の 4 件 | 削除。登録の前の event を後の待ちに数えない等 → 個体の `WhenEnded` が個体ごとである事の Framework の test |
| `DistanceSceneOperationsTests` の 4 件 | 削除。要求と個体の終わりを別に数える・閉鎖の扱い → SS-2 の木の drain の Framework の test と AC9 |
| `SessionSeasonControllerTests` の 12 件 | 実 Director へ移植。`Ensure_AddCompleteIsNotStable`・`MajorEventIssueWithoutCapture_WaitsForOriginalAddToFail` は削除（§2.4 の 1・3）。`SeasonSwitch_DuringMajorEventAdd_WaitsForEventTerminal` は「ロード中の Event が季節の Remove で閉じる」に書き直す |
| `MajorEventDriverTests` の 13 件 | `Admit` の表の 4 件は入力を替えて保つ。状態の 9 件は実 Director へ移植。`IssueWithoutCapture_StaysEndingUntilAddEnds` は「同期の拒否で Idle」に書き直す |
| `DistanceSeasonIntegrationTests`・`DistanceBranchClosureTests` の台帳の観測（`Registry`・`Tracker`・`Distance`・`AtRemoveReturn` の残件） | 書き直し。「Remove が戻った直後に枝の名前の `Find` が全部 null、捕捉した個体の `WhenEnded` が全部完了」で見る |
| `ITrackedSceneStreamingBackend` を実装する test の fake 4 つ（`DistanceSceneOperationsTests` の `ManualBackend`・`ClosableBackend`、`DistanceSeasonIntegrationTests.RecordingBackend`、`SessionSeasonControllerTests.TrackedTestBackend`） | 削除か、`ISceneStreamingBackend` を包む記録器へ書き直し |
| `SeasonMajorEventPlayTests` の `RecordingBackend` と終端の event | 書き直し。backend の記録は `SceneDirectorStreamingBackend` を包む test の記録器で取る |

B が埋めた表（2026-12-17）。完全名の namespace は `OneStarMaker.Tests.Streaming`（SampleGame の Streaming の test）と `OneStarMaker.Tests.SceneSystem`（Framework）。

| 元の test | 言明 | 扱い | 対応する test の完全名 | 対応の理由 |
|---|---|---|---|---|
| `IssuedSceneOperationRegistryTests.Dispose_DoesNotCompleteIncompleteOps` | Dispose は未完了の要求を完了扱いにしない | 削除 | `OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell`、`OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.DisposeDuringDrain_DirectorClosed` | 台帳が無くなり、未完了の要求の扱いは親の `Remove` の drain（ロード中のセルの終わりまで戻らない）と Director の閉鎖での失敗が言明する |
| `IssuedSceneOperationRegistryTests.StopNewIssues_RejectsNewAdd_AllowsRecoveryUnload` | 停止の後の新しい Add は拒否し、回収の Unload は通す | 削除 | `OneStarMaker.Tests.Streaming.SessionSeasonControllerTests.StopWorldOperations_RejectsNewIssues_DoesNotDrain`、`OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.StopReenteredDuringTick_BlocksRemainingCellAdds` | 停止の後の Add の拒否は停止ゲート（AC10）。回収の Unload は台帳と一緒に消え、季節の `Remove` 1 回が枝を外す（`SessionExit_LateCellAdd_DoesNotRecreateBranch`） |
| `IssuedSceneOperationRegistryTests.CompleteInstance_CompletesBoundOps` | 個体の終わりで、その個体に結んだ要求が完了する | 削除 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_WaitsChild_AfterDeadline` | 個体と要求の結びは Framework の受理（`SceneRequest.Instance`）が持ち、親の `Remove` が受理済みの子の要求の決着まで待つ |
| `IssuedSceneOperationRegistryTests.CompleteInstance_DoesNotCompleteDifferentGeneration` | 別の世代の終わりで要求を完了しない | 削除 | `OneStarMaker.Tests.SceneSystem.SceneInstanceContractTests.AddDuringUnload_GetsNextGeneration`、`OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.SameNameNextGeneration_AfterRelease_RemoveDoesNotWait` | 個体の参照が世代ごとに別で、`WhenEnded` は個体ごとに決着する |
| `IssuedSceneOperationRegistryTests.CompleteInstance_SyncContinuationRegister_DoesNotThrowOrCompleteLaterOp` | 完了の同期の継続の中の登録で投げず、後の要求を完了しない | 削除 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ClosingSubtree_SynchronousReentry_NoEarlyOrLostCompletion` | 同期の再入での早すぎる完了・失われる完了が無い事を Framework の drain で言明する |
| `IssuedSceneOperationRegistryTests.BindIncompleteForIdentity_BindsUnboundAddAndUnload` | 名前で未結の Add・Unload を個体に結ぶ | 削除 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Request_WhileSeasonStable_IssuesOneAddAndAttachesCompletionBeforeReturn`、`OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_WaitsChild_AfterDeadline` | 名前での後付けの結びは不要になった（受理の時点で `Instance` が決まる。§2.4 の 3） |
| `SceneTerminalTrackerTests.WaitForInstance_CompletesOnMatchingTerminal` | 個体の終端で待ちが完了する | 削除 | `OneStarMaker.Tests.Streaming.SessionSeasonControllerTests.SameSeasonReentry_RemovesEachSeasonInstanceOnce` | 捕捉した個体の `WhenEnded` を直接 await する |
| `SceneTerminalTrackerTests.EventBeforeRegister_DoesNotCompleteLaterWait` | 登録の前の終端の event を後の待ちに数えない | 削除 | `OneStarMaker.Tests.SceneSystem.SceneInstanceContractTests.AddDuringUnload_GetsNextGeneration` | event の購読が無くなり、個体の `WhenEnded` は個体ごとなので、前の世代の終端は後の個体に効かない |
| `SceneTerminalTrackerTests.LaterInstance_DoesNotCompleteOnOldTerminal` | 後の個体は旧い終端で完了しない | 削除 | `OneStarMaker.Tests.SceneSystem.SceneInstanceContractTests.AddDuringUnload_GetsNextGeneration`、`OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.OriginReturnsAsDistanceCell_WaitsForSecondLifetime` | 同上。SampleGame では源流の名前の 2 つ目の寿命を個体で待つ |
| `SceneTerminalTrackerTests.WaitAllLive_WaitsEveryUnterminatedObservedInstance` | 生きている観測済みの個体を全部待つ | 削除 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_WaitsGrandchild`、`OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.SeasonSwitch_SingleRemove_DrainsBranch` | 季節の `Remove` が部分木の全部を待つ（C6） |
| `DistanceSceneOperationsTests.EndBeforeReturn_KeepsRequestPending` | 個体の終わりが要求の戻りより先でも要求を数え続け、再入した次の個体を旧い要求で数えない | 削除 | `OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry`、`OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.CanceledSwitch_ReentryWaitsForOldBranch` | 要求と個体の別の数えは Game から消え、季節の `Remove` が受理済みの要求と子孫を全部待つ |
| `DistanceSceneOperationsTests.CancelWaitAndStop_DoNotCompleteLiveTarget` | 待ちの取消と停止は生きている対象を完了扱いにせず、停止の後の Add は失敗したタスクで返す | 削除 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.RemoveWaitCanceled_DrainContinues`、`OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.StopReenteredDuringTick_BlocksRemainingCellAdds` | 取消は待ちだけをやめて drain は続く（Framework）。停止の後の Add は停止ゲートが失敗したタスクで返す |
| `DistanceSceneOperationsTests.DirectorClosed_FailsCurrentAndLaterWaiters` | 閉鎖で今と後の待ちが失敗し、切替が失敗する | 削除 | `OneStarMaker.Tests.Streaming.DistanceBranchClosureTests.DisposeBeforeRequestReturns_FailsSwitch`、`OneStarMaker.Tests.Streaming.DistanceBranchClosureTests.Closed_RejectsSameSeasonBeforeNoOp`、`OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.DisposeDuringDrain_DirectorClosed` | 閉鎖は `IScenes.Closed` で切替の入口が見る（AC9） |
| `DistanceSceneOperationsTests.FaultedRequest_StillTracksLiveTarget` | 要求が例外で閉じても生きている対象を待ち続ける | 削除 | `OneStarMaker.Tests.SceneSystem.SceneTreeClosureTests.ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild`、`OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell` | 要求の失敗と個体の終わりは Framework が結び、親の `Remove` は子の終端まで待つ |
| `SessionSeasonControllerTests.Ensure_AddCompleteIsNotStable` | Add の完了は Stable ではない（controller が Stable を待つ） | 削除 | `OneStarMaker.Tests.SceneSystem.SceneInstanceContractTests.Ready_AfterStabled_NotAtAdded` | §2.4 の 1 |
| `SessionSeasonControllerTests.MajorEventIssueWithoutCapture_WaitsForOriginalAddToFail` | 捕捉に失敗した Event の Add の終わりまで切替が待つ | 削除 | `OneStarMaker.Tests.Streaming.SessionSeasonControllerTests.SeasonSwitch_DuringMajorEventAdd_WaitsForEventTerminal`、`OneStarMaker.Tests.Streaming.MajorEventDriverTests.SyncRejectedIssue_LogsErrorOnceAndReturnsToIdle` | 捕捉が無くなった（§2.4 の 3）。ロード中の Event は季節の `Remove` が閉じる |
| SessionSeasonControllerTests の残る 10 件 | （各 method の言明は変えない） | 移植 | `OneStarMaker.Tests.Streaming.SessionSeasonControllerTests.` の同じ名前の 10 件 | 偽の controller から実 Director の `DistanceWorld` へ移した。`SeasonSwitch_DuringMajorEventAdd_WaitsForEventTerminal` は「ロード中の Event が季節の Remove で閉じる」に書き直した（3 つの窓の case を保つ）。`EnsureFailure_SetsWorldReadyException` の例外の型は `SceneAddException` |
| MajorEventDriverTests の Admit の表の 3 method（4 件の言明） | 理由と順 | 書き直し（入力の替え） | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Admit_RejectsWithReason`・`Admit_StopBranchAndSeasonOutrankDriverState`・`Admit_SeasonNotLoaded_CombinedOrder` | 理由の集合と順は変えない。入力を個体から作る値へ替えた |
| `MajorEventDriverTests.Request_Rejected_DoesNotIssueAndWarnsOnce` | 拒否は発行せず警告 1 回 | 移植 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Request_Rejected_DoesNotIssueAndWarnsOnce` | — |
| `MajorEventDriverTests.Request_WhileSeasonStable_IssuesOneAddAndAttachesCompletionBeforeReturn` | Add 1 回、戻りの前に完了の通知先が付く | 移植 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Request_WhileSeasonStable_IssuesOneAddAndAttachesCompletionBeforeReturn` | 通知先は context（§2.4 の 4） |
| `MajorEventDriverTests.Request_WhileLoading_AfterSeasonUnloadStarts_IsRejectedWithoutTransition` | 季節の撤去の開始の後は拒否で状態は変わらない | 移植 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Request_WhileLoading_AfterSeasonUnloadStarts_IsRejectedWithoutTransition` | 理由は `SeasonNotStable`（§6 の B 適応 2） |
| `MajorEventDriverTests.Request_WhileLoadingOrLive_IsAlreadyActive_AndIssuesNoSecondAdd` | AlreadyActive で 2 回目の Add なし | 移植 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Request_WhileLoadingOrLive_IsAlreadyActive_AndIssuesNoSecondAdd` | — |
| `MajorEventDriverTests.Request_AfterCompletion_RejectedUntilTerminal_ThenIssuesAgain` | 完了の後、終端までは拒否し、終端の後に再発行 | 移植（P7） | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Request_AfterCompletion_RejectedUntilTerminal_ThenIssuesAgain` | 引数の case を外した（捕捉の有無の case が無くなった） |
| `MajorEventDriverTests.TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds` | ロード中の終端は Add の決着の後にだけ Idle | 移植 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds` | — |
| `MajorEventDriverTests.CompletionDuringLoading_EndsAndUnloadsOnce` | ロード中の完了は Ending にして撤去 1 回 | 移植（P22） | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.CompletionDuringLoading_EndsAndUnloadsOnce` | Ready の継続が Ending を Live で上書きしない事も言明する |
| `MajorEventDriverTests.OtherIdentity_WhileActive_IsRejected_ThenAcceptedAfterTerminal` | 別の Event は活動中は拒否、終端の後に受理 | 移植 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.OtherIdentity_WhileActive_IsRejected_ThenAcceptedAfterTerminal` | — |
| `MajorEventDriverTests.Stop_IgnoresLaterCompletion` | 停止の後の完了を無視する | 移植 | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Stop_IgnoresLaterCompletion` | — |
| `MajorEventDriverTests.IssueWithoutCapture_StaysEndingUntilAddEnds` | 捕捉できない Add は決着まで Ending | 書き直し | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.SyncRejectedIssue_LogsErrorOnceAndReturnsToIdle` | 同期の拒否（`Instance` が null）は Error 1 回で Idle |
| （新設） | 季節の次の世代での入れ替わりの拒否 | 新設（P15） | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Request_AfterSameNameSeasonGeneration_IsRejectedAsReplaced` | — |
| （新設） | 完了・撤去の個体の参照、AddChild の戻りより前の完了 | 新設（P8 ほか） | `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Completion_RemovesCapturedInstanceNotName`、`OneStarMaker.Tests.Streaming.MajorEventDriverTests.CompletionBeforeAddChildReturns_RemovesOnce` | — |
| SessionCellCompanionLoadDriverTests の 9 method | 選択の規則（6 件）と親の離脱・再ロード・取消（3 件） | 書き直し | `OneStarMaker.Tests.Streaming.SessionCellCompanionLoadDriverTests.` の同じ名前の 9 件 | 実 Director の CellScene の下へ移した。`Reconcile_ParentLeavesResidentsDuringAdd_UnloadsChild` はセルの撤去で companion が閉じる、`Reconcile_ParentReloadedWithSameIdentity_UnloadsChild` は次のセルの下に companion が出ない、`Reconcile_CancelledAfterAdd_UnloadsChild` はロードを止めた取消で取り下げ（名前の Unload は無くなった。method の名前は保った） |
| DistanceSeasonIntegrationTests・DistanceBranchClosureTests の台帳の観測 | Remove の直後の残件 0 | 書き直し | `OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests` の 9 件、`OneStarMaker.Tests.Streaming.DistanceBranchClosureTests` の 6 件（同じ名前） | `Remnants`（枝の名前の `Find` の生存数、捕捉した個体の未決着数）を `AtRemoveReturn` で 0 と言明する。`DisposeBeforeRequestReturns_FailsSwitch` の「Add の戻り 0」は「要求の門が Pending のまま」に書き直した（§6 の B 適応 5） |
| test の fake: `ManualBackend`・`ClosableBackend`（DistanceSceneOperationsTests）、`DistanceSeasonIntegrationTests.RecordingBackend`、`SessionSeasonControllerTests.TrackedTestBackend` | — | 削除・書き直し | `DistanceSeasonIntegrationTests.RecordingBackend`（`ISceneStreamingBackend` を包む記録器。`DistanceSeasonIntegrationTests.World.cs`） | 前 2 つと `TrackedTestBackend` は削除 |
| SeasonMajorEventPlayTests の `RecordingBackend` と終端の event | — | 変更なし（調べた結果） | — | この test の `RecordingBackend` は VFX の backend で、streaming の記録器・終端の event を使っていなかった。`SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected` の期待だけを直した（§6 の B 適応 2） |

移植で名前が決まる判定必須の test（§5.4）: P7 `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Request_AfterCompletion_RejectedUntilTerminal_ThenIssuesAgain`、P11 `OneStarMaker.Tests.Streaming.SessionSeasonControllerTests.SeasonSwitch_IssuesNextSeasonOnlyAfterRemover`、P12 `OneStarMaker.Tests.Streaming.SessionSeasonControllerTests.StopWorldOperations_RejectsNewIssues_DoesNotDrain`、P15 `OneStarMaker.Tests.Streaming.MajorEventDriverTests.Request_AfterSameNameSeasonGeneration_IsRejectedAsReplaced`、P22 `OneStarMaker.Tests.Streaming.MajorEventDriverTests.CompletionDuringLoading_EndsAndUnloadsOnce`。§5.4 の他の名指しは、`SceneStreamingBackendTests` が `OneStarMaker.Tests.Streaming`、`SeasonMajorEventPlayTests` が `SampleGame.Tests.Rendering.Vfx`。

### 5.4 誤った実装の patch

判定 C の担当が言明から patch を書き、patch ごとに当てた head で起点 filter の限定 run を流す。名指しの test が赤にならない patch が在れば、その受け入れ条件は守られていない。

| patch | 言明（製品の code に入れる誤り 1 つ） | 受け入れ条件 | 名指しの test |
|---|---|---|---|
| P1 | backend の `RequestAdd` が親を無視して `Add(cell)` を出す | AC1、AC4 | `DistanceSeasonIntegrationTests.OldBranchDistanceAdd_AfterSameSeasonReentry_IsRejected` |
| P2 | backend の `RequestRemove` が親を見ずに `Remove(cell)`（名前）を出す | AC2 | `DistanceSeasonIntegrationTests.OldBranchDistanceRemove_DoesNotRemoveNextBranchCell` |
| P3 | backend の `IsLoaded` が `Parent` を参照でなく `Parent.Identity` で比べる | AC3 | `SceneStreamingBackendTests.IsLoaded_OnlyAvailableUnderOwnParent` |
| P4 | backend の `IsLoaded` が `IsAvailable` でなく `HasReachedReady` を見る（閉じ始めた個体を true にする） | AC3 | `SceneStreamingBackendTests.IsLoaded_OnlyAvailableUnderOwnParent` |
| P4b | backend の `IsLoaded` が `IsAvailable` でなく `IsServicePublished` を見る（Ready の前の Stable を true にする） | AC3 | `SceneStreamingBackendTests.IsLoaded_OnlyAvailableUnderOwnParent` |
| P5 | companion の driver がセルの個体でなく名前の `Add(child)` を出す | AC5 | `DistanceSeasonIntegrationTests.CompanionAdd_AfterCellReentry_IsRejected` |
| P6 | major Event の driver が context を渡さない（通知先が届かない） | AC6 | `SeasonMajorEventPlayTests.CompletionHandler_DeliveredByContextBeforeStabled` |
| P7 | major Event の driver が、完了の `Remove` を出した時点で Idle に戻る（`WhenEnded` を待たない） | AC7 | `MajorEventDriverTests.Request_AfterCompletion_RejectedUntilTerminal_ThenIssuesAgain`（移植後の名前を B が決め、§5.3 の表に書く） |
| P8 | major Event の driver が完了で名前の `Remove(eventIdentity)` を出す | AC7 | `MajorEventDriverTests.Completion_RemovesCapturedInstanceNotName` |
| P9 | 源流の失敗の時に季節を外さない | AC8 | `DistanceSeasonIntegrationTests.OriginFailure_RemovesSeasonSubtreeOnce` |
| P10 | 閉鎖の観測（`scenes.Closed`）を切替の入口で見ない | AC9 | `DistanceBranchClosureTests.Closed_RejectsSameSeasonBeforeNoOp` |
| P11 | 季節の切替が旧い季節の `Remove` を await せずに次を出す | AC9 | `SessionSeasonControllerTests.SeasonSwitch_IssuesNextSeasonOnlyAfterRemover`（移植後の名前） |
| P12 | `StopWorldOperations` が距離の driver を止めない | AC10 | `SessionSeasonControllerTests.StopWorldOperations_RejectsNewIssues_DoesNotDrain`（移植後の名前） |
| P17 | 距離の停止ゲートを外す（停止の後の `RequestAdd` を内側へ渡す） | AC10 | `DistanceSeasonIntegrationTests.StopReenteredDuringTick_BlocksRemainingCellAdds` |
| P18 | 源流の `AddChild` の直前の `_stopped` の確認を外す | AC10 | `DistanceSeasonIntegrationTests.StopAfterSeasonReady_DoesNotIssueOriginOrStartDrivers` |
| P23 | 初回の Ensure の `WorldReady` の完了の後、driver の `Start` の前に `_stopped` を見ない | AC10 | `DistanceSeasonIntegrationTests.StopInWorldReadyContinuation_DoesNotStartDrivers` |
| P13a | controller が backend を 1 つだけ作り、切替で親を差し替える | AC11 | `DistanceSeasonIntegrationTests.SameSeasonReentry_OldBranchBackend_DoesNotReachNextSeason` |
| P13b | backend が親を個体の参照でなく `Find(seasonIdentity)` で解く | AC11 | `DistanceSeasonIntegrationTests.SameSeasonReentry_OldBranchBackend_DoesNotReachNextSeason` |
| P14 | 切替の取消の経路で、受理された季節の個体を外す対象として残さない | AC16 | `DistanceSeasonIntegrationTests.CanceledAfterSeasonReady_NextRequestRemovesSeasonFirst` |
| P16 | backend が `Remove` に options を渡さない（span が Summary になる） | AC17 | `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` |
| P19 | Director が options の水準を即時の撤去の `Completed` だけに効かせ、`CancelRequested`・`Deferred`・遅らせた撤去の `Completed` は `Summary` のまま | AC17 | `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` |
| P20 | 同じ世代への後の `Remove` の水準で上書きする | AC17 | `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` |
| P21 | companion の driver が季節の個体・resident の名前を controller の今の field から読む（枝に固定しない） | AC5 | `DistanceSeasonIntegrationTests.CompanionDriver_OldBranch_DoesNotIssueToNextBranch`（新設） |
| P22 | major Event の driver が Ready の継続で状態を無条件に Live にする（Ending を上書きする） | AC7 | `MajorEventDriverTests.CompletionDuringLoading_EndsAndUnloadsOnce`（移植後の名前） |
| P15 | `Admit` の入力の「季節が入れ替わった」を参照の比較でなく null の判定で作る | AC7 | `MajorEventDriverTests` の入れ替わりの test（移植後の名前。同じ名前の季節の次の世代で見る） |

**差し戻しで足した物**（外部実装レビューの EX-1・EX-2 の修正を戻す誤り。判定 C が新しい head で取る。名指しの test は全部 `OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests` の method）:

| patch | 言明（製品の code に入れる誤り 1 つ） | 受け入れ条件 | 名指しの test |
|---|---|---|---|
| P24 | `RequestSeasonAsync` の取消・停止の catch で `StopBranchIssuers` を呼ばない（季節の Ready の通知から停止へ再入した後に作った枝の発行元が残り、停止の後の major Event の要求が `AddChild` に届く） | AC10（I4） | `StopInSeasonReady_RejectsMajorEventAfterStop` |
| P25 | 切替の終わりで、companion の driver の `Start` の後・距離の driver の `Start` の前に `_stopped` を見ない（companion の `Start` からの再入の停止を距離の `Start` が巻き戻す） | AC10（I4） | `StopInCompanionStart_DoesNotStartDistanceDriver` |
| P26 | 源流の失敗の回収で季節の `Remove` が失敗（解放の失敗）した時に、季節を外し終えていない物として残さない（`RemoveSeasonOnFailureAsync` の catch の `KeepAcceptedSeasonForRemoval` を外す） | AC8・AC9（I3） | `OriginFailureWithSeasonReleaseFailure_DoesNotIssueNextSeason` |

P7・P11・P12・P15・P22 の名指しの test は移植で名前が変わりうる。B は移植後の完全名を §5.3 の表に書き、判定 C はその名前で流す（言明は変えない）。

## 6. Phase B 実装結果

- 実装: §4 の (1)〜(7) を全部入れた。製品と test は `6d7bb305`（implementation base `be0d2c8b` から 52 file、+3743 / −4115。うち test 19 file、+2777 / −2544）、文書（D-1 の `21-scene-streaming.md` §4・§8、`STREAMING_CURRENT_SPEC.md` の行、`05-scene.md` の消した test の名前）とこの記録は次の commit。
  - Framework: `SceneRemoveOptions`（D-7）と `IScenes.Remove` の options。`SceneDirectorStreamingBackend` は `(IScenes, ISceneInstance? parent)` の 1 本にし、`ITrackedSceneStreamingBackend` を消した。
  - SampleGame: `SessionSeasonController` は `IScenes` と Session の個体を受け、季節・源流を `AddChild`、枝ごとに発行元を作る（停止ゲートつきの backend、companion の driver は季節の個体と距離の driver を固定）。台帳（`IssuedOperations` の 3 file）・`ISceneTerminalEvents`・`DistanceSceneOperations` を消した。`MajorEventDriver` は季節の個体の下へ `AddChild`、完了の通知先は context の `MajorEventCompletion`、完了の撤去は個体の参照。`SessionCellCompanionLoadDriver` はセルの個体の下へ `AddChild`。
  - 行数: `SessionSeasonController.cs` 476、`MajorEventDriver.cs` 400、`SessionCellCompanionLoadDriver.cs` 298、`SceneDirectorStreamingBackend.cs` 91。500 行を超える file は無い。
- HANDOFF との差（`phases-and-handoff.md` の 4 分類。A 再開に当たる物は無い）:
  1. **B 適応（D-7）: base の Ready の後の撤去（`StartReadyRemoval` の経路）は `SceneUnload` の `Completed` の span を書いていなかった。** D-7 は全部の撤去の経路で span が書かれる前提だった。`RunReadyRemoval` が、`Remove` が水準を渡した時（`RemoveTelemetryLevel` が非 null）だけ `Completed` / `Failed` の span を書く形にした。新しい入口の `Remove` を使わない旧い経路の記録は変えない。`SceneSystem` の差分は D-7 と doc の cref の直しだけ（§5.2 の 3 つ目: 6 file、+62 / −14）。
  2. **B 適応（AC7 の読みの帰結）: 閉じ始めた季節への Event の要求の理由は `SeasonNotLoaded` でなく `SeasonNotStable` になる。** AC7 が決めた入力（`WhenEnded` が未決着・`Find` が同じ参照・`IsAvailable` が false）を `Admit` の順に通すとこうなる。理由の集合と順は変えていない。`MajorEventDriverTests.Request_WhileLoading_AfterSeasonUnloadStarts_IsRejectedWithoutTransition` の期待を直し、`SeasonMajorEventPlayTests.SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected` の Session の撤去の後の要求は `AlreadyActive` でなく `Rejected` になった（Add は出ない事は同じ）。
  3. **B 適応: 停止・取消で消えたセルの `RequestAdd` は例外で終わる**（旧い backend は保留して正常に戻った）。`WorldStreamingController` は例外を観測するだけで政策は変わらない。`DistanceSeasonIntegrationTests.SessionExit_LateCellAdd_DoesNotRecreateBranch` は `SceneRequestRejectedException` を言明する。
  4. **B 適応: companion の driver の `ReconcileOnceAsync` は token だけを見る**（Dispose の印を見ない）。旧い枝の driver を test から直接呼んで P21 の窓を作るため。Dispose は token を取り消すので、製品の経路の挙動は同じ。
  5. **B 適応（§5.3 の表に無い書き直し）: `DistanceBranchClosureTests.DisposeBeforeRequestReturns_FailsSwitch` の「Add の戻り 0」は「要求の門の Task が Pending のまま」に書き直した**（台帳の数えが無くなったので）。`DistanceBranchClosureTests` の補助 `ReclaimFromEventAsync` の期待は、Add の失敗が null から `SceneAddException` になった。
  6. **観測: 撤去の span は終端の公開の後に閉じる**（SS-2 の観測 7 と同じ）。`SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` は span の記録を frame で待つ。
  7. **観測: `OriginFailure_RemovesSeasonSubtreeOnce` は WorldReady の失敗を観測しないと、未観測の `SceneNotReadyException` のログが後の test に漏れる**（T1 の run2 で `Admit_StopBranchAndSeasonOutrankDriverState` が巻き込まれた）。test が `WaitUntilWorldReady` の同じ失敗を観測する形にした。
  8. **観測: test の fake のロードは同期に Ready まで進む**ので、`Reconcile_CancelledAfterAdd_UnloadsChild` は companion のロードを門で止めて取消の窓を作る。
  9. PR #306 の状態ブロックの `引き継ぐ commit` は B の開始の時に `9e083d05` のままだった（`1ab73c83` との差は HANDOFF の 1 行だけ）。B の出口で直した。
- 未実行: §5.4 の誤った実装の patch（判定 C）、全回帰（最終ゲート）。
- 機械検査（`6d7bb305` と文書の commit）: `pwsh tools/contract-audit.ps1` errors 0・warnings 0、`pwsh tools/docs-audit.ps1` errors 0（警告 7 は §7・§8 の欄の書式の検査で、この HANDOFF を含む）。§5.2: 1 つ目は空、2 つ目は `InGameSessionScene.cs` の constructor の宣言の 2 行（`ISceneQuery sceneQuery,`・`ISceneController sceneController,`）だけ、3 つ目は `WorldStreamingController.cs` の差分なし・`SceneSystem` は上の 1 の 6 file。
- T1（作業の checkout、§5 の起点 filter に `OneStarMaker.Tests.SceneSystem|OneStarMaker.Tests.SampleGame.GameSceneLoggingTests|SampleGame.Tests.Rendering.Vfx.MajorEventAuthoringTests` を足した。`-WithGraphics`、`watch-unity-run.ps1`）: `6d7bb305` で 641 件 Passed 641（step passed・exit 0・自然終了・compile error 0。`TestResults/ss3-b-t1-run3`）。途中の run: run1 は compile error（`SceneResource` の名前空間）、run2 は 11 件の失敗（7 件は `StreamingPolicyMeasurementTests` が commit されていない tree を拒んだもの、残りは上の 2・6・7・8 の入力）。文書の commit は code を変えないので T1 を流し直していない。
- implementation head commit: §0 の欄を正とする。
- Phase B 担当・モデル・ベンダー: Claude（Anthropic）。

### 差し戻しの修正（外部実装レビュー EX-1・EX-2、2026-12-17）

- 対象: 元の implementation head `669da1da` → 新しい implementation head `32924053`（実装 commit は `3e36e11c` と `32924053` の 2 つ）。差分は 2 file、+138 / −3: 製品 `SessionSeasonController.cs`（+12 / −3、485 行）、test `DistanceSeasonIntegrationTests.Branches.cs`（+126 / −0。新しい method 3 件と、それだけが使う private の `CallbackLogger` の追加だけ。既存の test・`DistanceWorld`・fake・SetUp は変えていない）。凍結条件（I3・I4、AC8〜AC10）の範囲で、台帳・新しい API・スライスの分割は無い。
- EX-1（I4・AC10）: `RequestSeasonAsync` の取消・停止の catch で `StopBranchIssuers` を呼ぶ。季節の Ready の通知から停止へ同期に再入すると、停止の後に `CreateBranchIssuers` が止まっていない発行元を作り、`ThrowIfStopped`（源流の前）でこの catch に来る。ここで発行元を止めて外すので、停止の後の `RequestMajorEvent` は driver が無く `Rejected` になる。近接の件は、切替の終わりで companion の `Start` の後・距離の `Start` の前にもう一度 `_stopped` を見る。
  - 担当の決定: `RequestMajorEvent` に `_stopped` の確認を足す案も入れた（`3e36e11c`）が、`32924053` で外した。catch の `StopBranchIssuers` と重なり、どちらか 1 つを戻す誤りを再現 test が赤にできない（patch の言明が立たない）。指摘の根は「停止の後に作った発行元が止まらない」なので、止める側を残した。発行元が残る道は、`CreateBranchIssuers` が `RequestSeasonAsync` の try の中だけで呼ばれ、停止がその前なら源流の前の `ThrowIfStopped` で catch に来て、停止がその後なら `StopWorldOperations` が今の driver を止める、の 2 つで閉じる（Director の閉鎖の catch は止めないが、閉鎖の後の要求は Framework が拒否する）。
  - 取消（停止でない ct）で抜けた枝も発行元を止める。その枝は次の要求の TearDown が外す物で、TearDown は最初に `StopBranchIssuers` を呼ぶので、止める時点が早まるだけ。
- EX-2（I3・AC8・AC9）: `RemoveSeasonOnFailureAsync` が季節の `Remove` の例外（解放の失敗、停止・閉鎖で待ちをやめた時）で `KeepAcceptedSeasonForRemoval` を呼び、季節を `_activeSeasonInstance` と `_branchClosing` に残す。次の要求の TearDown は同じ個体の `Remove` を await し、`IScenes.Remove` の契約（同じ世代は同じ部分木の結果を返す）により `SceneReleaseFailedException` で失敗し、次の季節を発行しない。切替の TearDown の解放の失敗（AC11 (c)）と同じ扱いになる。
- 足した test（`OneStarMaker.Tests.Streaming.DistanceSeasonIntegrationTests`）:
  - `StopInSeasonReady_RejectsMajorEventAfterStop`（EX-1）: Spring → Summer の後、Spring へ切り替え、次の `Season_Spring` の Ready の通知の中で停止する。切替は `OperationCanceledException`、停止の後の `RequestMajorEvent` は `Rejected`、Event の Add は `IScenes` に届かず作られない、両 driver は回っていない。初回の Ensure でなく切替で組んだのは、切替の ct が停止と結ばれていない（季節の Add が停止で取り下げられず、Ready の後に枝の確立へ進む）ため。
  - `StopInCompanionStart_DoesNotStartDistanceDriver`（EX-1 の近接）: Summer への切替の companion の `Start` の log（`SessionCellCompanionLoadDriver loop started`）の中で停止する（`CallbackLogger` で同期に再入）。距離・companion の driver が回っていない。
  - `OriginFailureWithSeasonReleaseFailure_DoesNotIssueNextSeason`（EX-2）: 源流の `OnStabled` の失敗と、`Spring_Lighting` の実撤去の失敗を入れる。Ensure は `SceneNotReadyException`、回収の季節の Remove は 1 回。次の Summer の要求は `SceneReleaseFailedException` で、`Season_Summer` の Add は 0。
  - 修正の前（`669da1da` の製品 + 上の test、作業の checkout の未 commit の tree）の 3 件だけの run（`TestResults/ss3-b-ex-red`、`-WithGraphics`、自然終了、compile error 0）で 3 件とも Failed: 1 件目は `Rejected` の期待に `Accepted`、2 件目は `IsStreamingActive` が true、3 件目は次の要求が null（成功）で `Season_Summer` が作られた。どれも指摘の筋書きの位置で落ちた。
- T1（作業の checkout、B の T1 と同じ filter: §5 の起点 filter に `OneStarMaker.Tests.SceneSystem|OneStarMaker.Tests.SampleGame.GameSceneLoggingTests|SampleGame.Tests.Rendering.Vfx.MajorEventAuthoringTests`、`-WithGraphics`、`watch-unity-run.ps1`）:
  - run1（`3e36e11c`、`TestResults/ss3-b-ex-t1`）: 644 件中 637 Passed、7 Failed。7 件は `StreamingPolicyMeasurementTests` の `S92_AC5_6_*` が「commit されていない tree」を拒んだもの（run の最中に作業の tree を編集した）。足した 3 件は Passed。
  - run2: `32924053`（`TestResults/ss3-b-ex-t1-run2`）で 644 件中 637 Passed、7 Failed（step `failed`・exit 1、自然終了、compile error 0）。7 件は run1 と同じ `S92_AC5_6_*` で、message は「Measured source is not a clean committed tree: M docs/handoff/SCENE_SYSTEM_SS3_ISSUER_MIGRATION.md」（run の最中にこの HANDOFF を編集した）。足した 3 件を含む他の 637 件は Passed。644 件は B の T1（641）に足した 3 件を加えた数。
  - run3（clean な tree の確認）: 上の HANDOFF の編集を一時の commit（`32924053` との差は HANDOFF だけ。記録の後に取り消した）にして、`OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyMeasurementTests` だけを流した（`TestResults/ss3-b-ex-t1-measure`）: 8 件 Passed、step `passed`・exit 0、自然終了、compile error 0。run2 の 7 件の失敗は tree の汚れだけが原因で、`32924053` の製品の code による物ではない。
- 機械検査: `pwsh tools/contract-audit.ps1` 違反なし（`3e36e11c` の tree）。`pwsh tools/docs-audit.ps1` errors 0（警告 7 は §7・§8 の欄の書式の検査で、この HANDOFF を含む）。
- 判定 C の取り直しへの事実（判断は判定 C）: `D`（`669da1da..32924053`、docs を除く）は上の 2 file。test の側の差分は既存の method・SetUp・helper を変えない追加だけ（numstat の削除 0）。製品の差分は `RequestSeasonAsync` の取消・停止の catch、切替の終わりの距離の `Start` の条件、`RemoveSeasonOnFailureAsync` の 3 か所だけで、`RequestMajorEvent`・`MajorEventDriver` は変えていない。

## 7. Phase C

### 発見 C（implementation head `669da1da`）

- 種別: 発見（GO の判定はしない）。開始の照合: 引き継ぐ commit `9e94edbd` = HEAD、作業ツリーは clean、implementation head `669da1da` は HEAD の祖先で差分は HANDOFF だけ、PR #306 の状態ブロックと一致。
- 使用した evidence bundle の取得案内・状態: 未生成（発見 C は commit 固定の差分 `be0d2c8b..669da1da` を読んだ。Unity は使っていない）。
- 構造適合: 合う。変更 file は §3 の責務マップのとおりで、asmdef・namespace・フォルダの追加は無い（`MajorEventCompletion` は `World/`、空になった `IssuedOperations/` は `.meta` ごと削除）。行数は `SessionSeasonController.cs` 476（716 から減）、他も 500 未満。§5.2: 1 つ目は空、2 つ目は `InGameSessionScene.cs` の constructor の宣言の 2 行だけ、3 つ目は `WorldStreamingController.cs` の差分なし・`SceneSystem` は 6 file で、中身は D-7（`SceneRemoveOptions`、水準の受け渡し、`RunReadyRemoval` の span、cref の直し）だけ。`pwsh tools/contract-audit.ps1` errors 0・warnings 0。変更・追加した `.cs` は全部 `#nullable enable`、`record` なし、偽 null の対象（`UnityEngine.Object`）への `?.` は無い（`SceneBase` は `UnityEngine.Object` でない）。§2.4 の削除の示し方（`UnloadCapturedAsync`・`WaitForInstance`・`IssueMajorEventAdd`・`AttachMajorEventCompletion`・`SetCompletionHandler`・`RegisterNecessaryAlwaysChildren`・`HasObservedClose` 等）は code に無い事を `git grep` で確かめた。§2.4 の 7（`PlayerScene.cs` の `WaitService`）は差分なし。
- 受け入れ条件と名指しの test: §2.3・§5.3・§5.4 の名指しの test は全部 head に在る（削除した 16 件と書き直した `IssueWithoutCapture_StaysEndingUntilAddEnds` だけが無く、§5.3 の表と一致）。test の数は base 145 → head 146（`[TestCase]` → `[Values]` の置き換えは件数を減らしていない）。
- 誤った実装の patch の言明の読み（`phase-c.md`。Unity は使わない）: P1〜P23 の全部で、誤りを入れた時に名指しの test が赤になる経路（filter に入る、誤りの所へ到達する、assert が観測する）を head の code で読めた。赤にならない理由を示せた言明は無い。条件つきの 2 件:
  - P21: 旧い companion の driver は `Dispose` の後も `ReconcileOnceAsync` の本体へ入る（B 適応 4 で `_disposed` の確認を外した）。旧い枝の距離の driver の resident は旧い backend（親が旧い季節）の `IsLoaded` で空になり、加えて `FindOwnCell` が旧い季節の参照で弾くので、正しい実装では Add 0。P21（季節と resident の両方を controller の今の field から読む）では次の枝のセルに Add が出て赤。季節か resident の片方だけを替える patch では赤にならないので、判定 C は言明どおり両方を替え、失敗の位置が `CountAdds` の assert である事を見る。
  - P23: 赤になるのは、`_worldReady.TrySetResult()` が test の `WaitUntilWorldReady` の継続を同期に走らせ（`AttachExternalCancellation` は取り消せない token では元の task を返す）、その中の停止が `Start` の前に来る時。`SessionWorldStreamingDriver.Stop` は `_loopCts` を null にするので、停止の後の `Start` は loop を始め直し `IsStreamingActive` が true になる。test は「継続が Start の前に走った事」を別の assert で言明していない（§5 の確認観点の 4 つ目）ので、判定 C は P23 の run が `IsStreamingActive` の assert で赤になる事でこの順を確かめる。赤にならなければ AC10 の証拠不足。
- 現在の問いを阻害する findings: なし。
- 阻害しない findings（担当の決定。凍結条件の意味・合否は変えない）:
  1. B 適応 4（companion の driver の `ReconcileOnceAsync` から `_disposed` の確認を外した）は、§5 の確認観点の P21 の項の「製品の停止の確認を弱めたり…しない」の字面に当たる。不採用（差し戻さない）。理由: 製品で `ReconcileOnceAsync` を呼ぶのは `RunLoopAsync` だけで、渡す token は `_loopCts` の物、`Dispose` は `Stop` で取り消してから破棄するので、製品の経路で停止の後に照合が進む事は無い。I4・AC10 の言明（`IsCompanionRunning` が false、停止の後の Add 0）は `StopWorldOperations_RejectsNewIssues_DoesNotDrain` に残る。旧い参照の固定（I1）は `FindOwnCell` の季節の参照の比較が守る。
  2. §6 の B 適応 1 の記録の字面「`Remove` が水準を渡した時（`RemoveTelemetryLevel` が非 null）だけ」は code と少し違う。`TakeRemoveTelemetryLevel` は options の無い新しい入口の `Remove` でも `Summary` を記録するので、締切の後・Ready の前に options なしの `Remove` が印を立てた撤去も、base に無かった `Completed` / `Failed` の span を `Summary` で書く。D-7 の「撤去の権限を取った `Remove` が書く stage」のとおりで、記録を足すだけ（既存の記録の水準は変えない）なので受け入れる。記録の直しは次に HANDOFF を書く担当でよい（code の変更は要らない）。
  3. `RunReadyRemoval` は Director の閉鎖の後に撤去が失敗した時、開いた span を閉じない（`RemoveForRemovalAsync` は常に閉じる）。root span で親の stack は持たず、閉鎖の後なので観測に残る害は無い。nit として記録だけ。
- 後続スライスへ移送する findings:
  1. `unity/Assets/Docs/Architecture/24-rendering-system.md` の「S-4d5a から送った事項」の 2 項（`IssuedSceneController.AddScene` の登録の時点、`MajorEventDriver` の捕捉できない Add）は、SS-3 で消えた型と解消した経路を指したまま。`05-scene.md` の「SampleGame で新しい入口を使うのは…（移すのは SS-3）」の段落も旧い。後者は §0 の harvest 先（§5.14）に入っているが、前者は入っていない。Phase D の harvest に `24-rendering-system.md` のこの 2 項の扱い（解消の記録か削除）を足す。
  2. AC8 の「季節は `InGameSession` の個体を親に `AddChild`」は、名指しの test（`DistanceWorld` は `sessionParent: null`）では言明されていない。経路は実 `InGameSession` を載せる `SeasonMajorEventPlayTests` が通るが、季節の `Parent` は assert していない。code（`RequestSeasonAsync` の `_sessionParent != null` の分岐）は計画どおり。受け入れ条件の追加は求めない（program の SS-3 の後の入力として、親の assert を足すかを次に触る担当が決める）。
- 実行したテストコマンド: なし（発見 C は読むだけ。`pwsh tools/contract-audit.ps1` だけを流した）。
- テスト結果: なし。判定必須のうち未実行: 全部（限定 run、patch P1〜P23 の run は判定 C）。
- 検証の後に head が変わった場合の再利用: なし。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- 未確認事項: §5.3 の各行の対応先が元の言明と同じ事を言明しているかの読み込みは、独立レビューの観点（§5）なので発見 C では存在と件数の照合までにした。
- 担当・モデル: Claude（Anthropic）、Phase A〜B と別の session。Phase A〜B と同じ系列なので、共通の盲点がありうる。

### 判定 C（2026-12-17）

- 種別: 判定。対象 implementation base / head `be0d2c8b` / `669da1da`。開始の照合: 引き継いだ commit `b4b8eace` = HEAD、作業ツリーは clean、`669da1da` は HEAD の祖先で差分は HANDOFF だけ、PR #306 の状態ブロックの `引き継ぐ commit`・base / head と一致。PR の timeline の新着（発見 C・独立レビューの記録）に判定を止める物は無かった。外部実装レビューは owner が頼んでおらず、所見も未着なので待たない（`flow.md`）。
- **結論: GO。** §2.8 の判定定義の 4 点を満たす: §2.3 の受け入れ条件の test と §5.3 の表の test が全部、限定 run の XML に在って `Passed`。§5.4 の patch 25 件（P1〜P23、P4b、P13a、P13b）が全部、名指しの test を、入れた誤りによって赤にした。AC12 の機械検査が空（§5.2 の除外の 2 行だけ）。AC13・AC14 の表が照合で全部合う。
- 使用した evidence bundle の取得案内・状態: §0 と同じ案内（ローカル固定済み（未昇格））。判定の結論・所見を含まないので、証拠の監査にもそのまま渡せる。
- 機械検査（`669da1da`）: `pwsh tools/contract-audit.ps1` 違反なし（exit 0）。`pwsh tools/docs-audit.ps1` errors 0（`b4b8eace`。警告 7 は §7・§8 の欄の書式の検査）。§5.2: 1 つ目は空。2 つ目は `InGameSessionScene.cs:60-61` の constructor の宣言の 2 行（`ISceneQuery sceneQuery,`・`ISceneController sceneController,`）だけで、`:64` の `base(sceneResource, sceneQuery, sceneController)` へ渡すだけ（除外に当たる）。3 つ目は `WorldStreamingController.cs` の差分なし、`SceneSystem` は 6 file +62 / −14 で、差分の全部を読んだ: `SceneRemoveOptions` の追加、`IScenes.Remove` 2 つへの任意の引数、`RemoveInstance` の水準の受け渡し（`TakeRemoveTelemetryLevel` で最初の所有者の値を個体に記録）、`FinishRemoveSpan` の水準、`RunReadyRemoval` の span（§6 の B 適応 1）、`SceneLifetime.RemoveTelemetryLevel`、cref の直し。D-7 の範囲を出る変更は無い。
- 構造適合: 発見 C の欄のとおり（判定 C は読み直していない）。
- 実行したテストコマンドと `-Filter`: どれも検証用の checkout（`D:/repositories/unity/osm-v/ss3j`、`669da1da` の detached、`scenario-checkout.ps1 register` 済み、Library は作業の checkout から写した）で `pwsh tools/Harness/watch-unity-run.ps1 -RepoRoot <checkout> -Filter <filter> -WithGraphics -OutputRoot <run>`。開始の前に `Unity.exe` が 0 個である事を確かめ、patch の run は script が各 run の前後で clean と HEAD を確かめた。
  - 限定 run: filter は §5 の起点 filter に `OneStarMaker.Tests.SceneSystem|OneStarMaker.Tests.SampleGame.GameSceneLoggingTests|SampleGame.Tests.Rendering.Vfx.MajorEventAuthoringTests` を足した物（B の T1 と同じ）。§5 は「起点 filter と同じ集合で足りる」と書くが、§5.3 の表は Framework の `OneStarMaker.Tests.SceneSystem` の test を名指すので、足さなければ表の test が XML に入らない。判定必須の集合を満たすために広げた（担当の決定。受け入れ条件は増やしていない）。
  - patch の run: §5.4 のとおり、patch を 1 件ずつ製品の code に当て、§5 の起点 filter（`OneStarMaker.Tests.Streaming|SampleGame.Tests.Streaming|SampleGame.Tests.Rendering.Vfx.SeasonMajorEventPlayTests`）で流し、run の後に `git checkout -- .` で戻した。patch は判定 C の担当が言明から書いた（evidence bundle の `scripts/patchspec.py`）。P13a は「backend を 1 つだけ作る」を、controller が停止ゲートの backend を 1 つだけ作り、切替のたびに内側の `SceneDirectorStreamingBackend`（親）を差し替える形で入れた。P21 は、companion の driver に季節の個体を供給の関数で受ける constructor を足し、controller が `() => 今の枝の季節の field` と `() => 今の距離の driver の resident` を渡す形で入れた（言明どおり季節と resident の両方を controller の今の field から読む）。P21 の 1 回目は controller の field の型を替え忘れて compile error になり（`attempt1-compile-error-P21`、検出に数えていない）、型を足した 2 回目を証拠にした。
- テスト結果:
  - 限定 run: step `passed`・exit 0、自然終了（`forcedStop` 偽）、compile error 0。XML の root は Passed、641 / 641（failed・skipped・inconclusive 0）。test の集合は B の T1（`6d7bb305`）と同じ（欠け・余り 0）。§2.3・§2.4・§5.3・§5.4 が名指す test は、削除した 16 件と書き直した `IssueWithoutCapture_StaysEndingUntilAddEnds` を除いて全部 XML に在り `Passed`（完全名の namespace も一致）。
  - patch の run: 25 件とも compile error 0、自然終了、XML は完成、名指しの test が Failed（step は test の失敗で `failed`・exit 1）。どの run も `OneStarMaker.Tests.Streaming.Benchmark.StreamingPolicyMeasurementTests` の `S92_AC5_6_*` 7 件が「Measured source is not a clean committed tree」で落ちる（patch を当てた tree を拒む test。限定 run では Passed）。名指しの test の失敗:

    | patch | 失敗の位置 | message（要旨） | 言明との関係 |
    |---|---|---|---|
    | P1 | `DistanceSeasonIntegrationTests.Branches.cs:40` | AC1: 旧い Add の例外が `SceneRequestRejectedException` でなく null（受理された） | 同じ |
    | P2 | `Branches.cs:88` | 旧い backend の `RequestRemove` が 120 frame で完了しない | 形が違う: 名前の Remove が S2 のロード中のセルに届き、その終わり（門で止めた Ready の後）まで待つので、`IsClosing` の assert の前に `Within` で落ちた。誤りが次の枝の個体に作用した帰結 |
    | P3 | `SceneStreamingBackendTests.cs:101` | 親の次の世代の下の個体で `IsLoaded` が true | 同じ |
    | P4 | `SceneStreamingBackendTests.cs:84` | 閉じ始めた個体で true | 同じ |
    | P4b | `SceneStreamingBackendTests.cs:72` | Ready の前の Stable で true | 同じ |
    | P5 | `Branches.cs:142` | AC5: C1' の下に companion が作られた | 同じ |
    | P6 | `SeasonMajorEventPlayTests.cs:114` | Ready の時点で Event の Scene が完了の通知先を持たない | 同じ |
    | P7 | `MajorEventDriverTests.cs:396` | 完了の直後の状態が Ending でなく Idle | 同じ（`WhenEnded` を待たずに Idle） |
    | P8 | `MajorEventDriverTests.cs:546` | Remove した個体が E1（#3）でなく E1'（#4） | 同じ |
    | P9 | `Branches.cs:196` | AC8: 季節の Remove が 0 回 | 同じ |
    | P10 | `DistanceBranchClosureTests.cs:172` | 閉鎖の後の同じ季節が `ObjectDisposedException` でなく正常に戻った | 同じ |
    | P11 | `SessionSeasonControllerTests.cs:95`（`AssertHeldOnRemoveAsync`） | 季節の Remove の間に Summer が作られた（hold が偽） | 同じ |
    | P12 | `SessionSeasonControllerTests.cs:215` | AC10: 距離の driver が停止の後も走る | 同じ |
    | P17 | `Branches.cs:233` | AC10: 2 つ目のセルの Add が `IScenes` に届いた | 同じ |
    | P18 | `Branches.cs:259` | AC10: 停止の後に源流の Add が出た | 同じ |
    | P23 | `Branches.cs:280` | AC10: 停止の後に距離の driver が Start した（`IsStreamingActive` が true） | 同じ。§5 の確認観点と発見 C の条件（`IsStreamingActive` の assert で赤）を満たす。WorldReady の継続が `Start` より前に走った事の証拠 |
    | P13a | `Branches.cs:317` | AC11: 1 本目と 3 本目の backend が同じ参照 | 同じ |
    | P13b | `Branches.cs:321` | AC11: 1 本目の backend の Add が受理された | 同じ |
    | P14 | `Branches.cs:363` | 製品の `AssertSingleAvailableSeason` の `InvalidOperationException`（Spring と Summer が両方 Ready） | 同じ（AC16 の不合格例そのもの） |
    | P16 | `SceneStreamingBackendTests.cs:207` | (a): `Completed` が Summary | 同じ |
    | P19 | `SceneStreamingBackendTests.cs:225` | (b): `CancelRequested` が Summary | 同じ（最初の stage で落ちた。他の stage は下の AC17 の読みで見た） |
    | P20 | `SceneStreamingBackendTests.cs:238` | (c)(e): 後の options なしの Remove で `Deferred`・`Completed` が Summary | 同じ |
    | P21 | `Branches.cs:170` | AC5: 旧い driver の照合が次の枝のセルに companion を出した（hold の `CountAdds` と `Find` が偽。最後の event は `Added:Spring_Environment_1_4`） | 同じ。発見 C の条件（失敗の位置が `CountAdds` の assert）を満たす |
    | P22 | `MajorEventDriverTests.cs:477` | Ready の後の hold で状態が Ending でない（Live に上書き） | 同じ |
    | P15 | `MajorEventDriverTests.cs:285` | 理由が `SeasonReplaced` でなく `SeasonNotStable` | 同じ（null の判定では入れ替わりを区別できず、閉じ始めた旧い季節の判定へ落ちる） |

  - 「形が違う」の P2 は、名指しの test の中で、入れた誤りの帰結として落ちた（patch を外した限定 run では同じ test が Passed）。凍結した言明・判定定義の意味を変えない読みなので、判定は担当が決めた。
- §5 の判定 C の確認観点:
  - AC17 の stage ごとの言明（`RequestRemove_WritesVerboseUnloadSpan` の code を読んだ）: `CancelRequested` は (b)、締切の後・Ready の前の `Deferred` と遅らせた撤去の `Completed` は (c)、Ready の公開の観測の最中の `Deferred` と、その `Completed` は (d)、即時の撤去の `Completed` は (a) で、どれも `Verbose` を `AssertStagesAsync`（stage と水準の組の集合の一致）で言明する。(e) は (c) の 2 つ目の `Deferred` と `Completed` の `Verbose`、(g) は `AlreadyDeferred`・`AlreadyUnloading` の `Verbose` を言明する。言明の無い stage は無い。(f)（options なしの Remove は全部の stage で Summary）は即時の撤去の `Completed` の 1 stage だけを言明する。options なしの `CancelRequested`・`Deferred` の水準は、code では `options?.TelemetryLevel ?? TelemetryLevel.Summary` を `TakeRemoveTelemetryLevel` に渡す（base の定数 `TelemetryLevel.Summary` と同じ値）。確認観点が stage ごとの言明を求めるのは backend の撤去（Verbose）の stage なので、AC17 の証拠不足にはしない（担当の決定。記録だけ）。
  - patch の run が狙った誤りで落ちた事: 上の表のとおり、25 件とも生の結果の message と位置で確かめた。
  - P21 と P23: 上の表の行のとおり、発見 C が置いた条件を満たす。
- AC13: base と head の test の method を比べ、消えたのは §5.3 の表の削除 16 件と書き直し 1 件（`IssueWithoutCapture_StaysEndingUntilAddEnds`）だけ（表に無い削除は無い）。表の対応先の test は全部、限定 run で `Passed`。
- AC14（§2.4 の 12 件）: 1 は `Ensure_AddCompleteIsNotStable` が無く `SceneInstanceContractTests.Ready_AfterStabled_NotAtAdded` が `Passed`。2・3・4・6・9・10 は、示し方の型と member（`UnloadCapturedAsync`・`WaitForInstance`・`IssueMajorEventAdd`・`AttachMajorEventCompletion`・`SetCompletionHandler`・`RegisterNecessaryAlwaysChildren`・`SceneTerminalTracker`・`ISceneTerminalEvents`・`SceneDirectorTerminalEvents`）が head の `unity/Assets` の `.cs` に無く、表の test が `Passed`。5 は `MajorEventDriver.cs` に `GetLoadedScene` が無く `Admit_*`・`Request_AfterSameNameSeasonGeneration_IsRejectedAsReplaced` が `Passed`。7 は `PlayerScene.cs:158` が `WaitService` を使い、base からの差分なし。8 は `InGameUI.cs:59` の comment が「契約の順（05-scene.md の状態遷移と §5.14 の節目の順）」。11 は `IsLoaded` が `IsAvailable` と親の参照の一致で、`IsLoaded_OnlyAvailableUnderOwnParent` が `Passed`。12 は `SampleGameUnitPlayProbe.cs` の差分なし（SS-5 の入力。Phase D で harvest）。`InGameSessionScene.cs:138` の comment は `IScenes` の remarks の参照に書き直されている。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし（発見 C の移送の欄に足す物は無い）。
- 判定必須のうち未実行: なし（§5 に T3（実機・操作・目視の条件）は無い。動作確認は対象なし）。
- 検証の後に head が変わった場合の再利用: なし（判定 C の後に head は変わっていない）。
- 重い検証を発見段階で限定実行した場合の理由と範囲: なし。
- Unity の run: 27 回（限定 run 1、patch の run 25、P21 の compile error の 1）。1 回の所要は約 1.5〜1.8 分（限定 run は Library を写した checkout の最初の起動で約 4 分）。
- 未確認事項: なし。
- 担当・モデル: 判断担当と実行担当は同じ session（Claude（Anthropic）、B・発見 C と別の新しい session）。patch も同じ session が書いた。B・発見 C と同じ系列で、共通の盲点がありうる。

### 外部実装レビュー（2026-12-17、owner が依頼。PR #306 のコメント）

- 読んだ head: implementation head `669da1da`（PR head `fdd6a234`）。結論: マージ前に 2 点を修正して再確認。進行役が `669da1da` の code で 2 点とも成り立つ事を確かめ、阻害の指摘として B へ戻した（指摘は凍結条件 I3・I4 の範囲で、Phase A へは戻さない）。
- EX-1（I4・AC10）: 季節の Ready の通知の中で `StopWorldOperations` へ同期に再入すると、その時点には新しい major Event の driver が無く、その後の `CreateBranchIssuers` が止まっていない driver を作る。取消の catch（`KeepAcceptedSeasonForRemoval`）は発行元を止めず、2 回目の `StopWorldOperations` は即 return し、`RequestMajorEvent` は `_stopped` を見ない。停止の後の Event の要求が `AddChild` に届きうる（`SessionSeasonController.cs:206-230`・`:112`）。近接: `:235-241` は `_stopped` を 1 回だけ見て companion と距離の `Start` を続け、companion の `Start` からの同期の再入の後に距離の `Start` が停止を巻き戻しうる。
- EX-2（I3・AC8・AC9）: 源流の Add の失敗の回収で `RemoveSeasonOnFailureAsync`（`:380`）が季節の `Remove` の失敗（解放の失敗）を Warning にして戻る。`_activeSeasonInstance` が null のままなので、次の別の季節の要求で `TearDownActiveBranchAsync` が即 return し、次の季節を発行できる。
- 非阻害（担当の記録どおり）: D-1/D-3/D-4/D-7 の確認、P21 の観測、`SeasonNotStable` の理由の変更は許容。

### 発見 C（差し戻しの修正差分 `669da1da..32924053`、2026-12-17）

- 種別: 発見（GO の判定はしない）。修正差分だけを読んだ（`flow.md` の「レビューは、どの場合も修正差分だけを読む」）。開始の照合: 引き継ぐ commit `e04dc9b0` = HEAD、作業ツリーは clean、implementation head `32924053` は HEAD の祖先で差分は HANDOFF だけ、PR #306 の状態ブロックの `引き継ぐ commit`・base / head と一致。PR の timeline に `e04dc9b0` の後の新着は無い。
- 使用した evidence の取得案内・状態: 未生成（commit 固定の差分を読んだ。Unity は使っていない）。
- 差分: `SessionSeasonController.cs` +12 / −3（485 行）、`DistanceSeasonIntegrationTests.Branches.cs` +126 / −0（test method 3 件と、それだけが使う private の `CallbackLogger`）。§6 の記録と一致する。`RequestMajorEvent` と `MajorEventDriver` の正味の差分は無い（`3e36e11c` で足した `_stopped` の確認は `32924053` で外れている）。
- 構造適合: 合う。責務・依存・公開面の変更なし、500 行未満、2 file とも `#nullable enable`、`record`・偽 null の対象なし、test に `Task.Delay` / `Thread.Sleep` なし。`pwsh tools/contract-audit.ps1`（HEAD の tree）errors 0・warnings 0。
- EX-1（I4・AC10）: 閉じた。停止の後に止まっていない発行元が残る道を読んだ。新しい発行元を作るのは `RequestSeasonAsync` の try の中の `CreateBranchIssuers` だけで、そこから源流の前の `ThrowIfStopped` までは同期である。(a) 停止がその前（季節の `await` の間、Ready の通知を含む）なら、`TryGetService`・`AssertSingleAvailableSeason`・`ThrowIfStopped` のどれで投げても `_stopped` の catch に来て `StopBranchIssuers` が作った発行元を止めて外す。(b) `CreateBranchIssuers` の中・後の再入なら `StopWorldOperations` が今の field の driver を止め、続く `ThrowIfStopped` で同じ catch に来る。(c) Director の閉鎖の catch が先に当たる時は止めないが、閉鎖の後の `AddChild` は Framework が拒否する（§6 の記録どおり）。近接の件（companion の `Start` からの再入）は、companion の `Start` が loop を作った後に log を出すので `Stop` が効き、距離の `Start` の直前の `!_stopped` が巻き戻しを防ぐ。初回の Ensure は `EnsureInitialWorldAsync` の `Start` の前の確認（既存）で同じ。取消（停止でない ct）の catch で発行元を止める事は、TearDown が最初に `StopBranchIssuers` を呼ぶので、止める時点が早まるだけで、生きている他の枝の発行元を止める道は無い（`_activeSeasonInstance` が null で driver が在るのは、同じ呼び出しの `CreateBranchIssuers` の後だけ）。
- EX-2（I3・AC8・AC9）: 閉じた。`RemoveSeasonOnFailureAsync` の catch が `KeepAcceptedSeasonForRemoval` を呼び、失敗の catch に来る時は TearDown の後なので `_activeSeasonInstance` は null で、季節が `_activeSeasonInstance`・`_branchClosing` に残る。次の要求は同じ季節でも no-op にならず（`_branchClosing`）、TearDown が同じ個体の `Remove` を await して `SceneReleaseFailedException` を上へ投げ（受理が無いので回収の分岐は通らない）、次の季節を発行しない。TearDown の解放の失敗（AC9）と同じ扱いで、凍結条件の範囲。
- 誤った実装の patch の言明の読み（`phase-c.md`。Unity は使わない）: P24〜P26 とも、名指しの test は起点 filter（`OneStarMaker.Tests.Streaming`）に入り、誤りの所へ到達し、assert が観測する経路を head の code で読めた。
  - P24: catch の `StopBranchIssuers` を外すと、停止の後に作った major Event の driver が止まらずに残り（driver の `_stopped` は偽）、切替の終わりで `_branchBusy` は偽、季節は Ready で `Find` も同じ参照なので `Admit` が通り、`Rejected` の assert（EX-1 の 1 つ目）で赤になる。`RequestMajorEvent` に controller の `_stopped` の確認は無いので、他の行が誤りを隠さない。
  - P25: 距離の `Start` の `!_stopped` を外すと、companion の `Start` の log からの停止の後に `_worldReadySucceeded`（真）で距離の driver が `Start` し（`Stop` は loop を持たない driver に効かない）、`IsStreamingActive` の assert で赤になる。
  - P26: catch の `KeepAcceptedSeasonForRemoval` を外すと `669da1da` の振る舞いに戻り、次の Summer の要求の TearDown が即 return して Summer が発行される（閉じ始めた Spring は `IsAvailable` が偽なので `AssertSingleAvailableSeason` も止めない）。`SceneReleaseFailedException` の assert で赤になる。B の修正の前の run（§6）の落ちた位置と合う。
- 現在の問いを阻害する findings: なし。
- 阻害しない findings: なし。
- 後続スライスへ移送する findings: なし。
- 判定 C の取り直しへの事実（判断は判定 C）: `D`（`669da1da..32924053`、docs を除く）は 2 file で、§6 の最後の項のとおり。P6 の経路（controller の Event の入口 `RequestMajorEvent` と `MajorEventDriver`）の正味の差分は無い。修正が触る処理は、取消・停止の catch、切替の終わりの距離の `Start` の条件、源流の失敗の回収の 3 か所。
- 実行したテストコマンド: なし（`pwsh tools/contract-audit.ps1` だけ）。判定必須のうち未実行: 全部（判定 C）。
- 未確認事項: なし。
- 担当・モデル: Claude（Anthropic）、Phase A〜C の各 session と別の新しい session。B・判定 C と同じ系列なので、共通の盲点がありうる。

### 判定 C（取り直し。implementation head `32924053`、2026-12-17）

- 種別: 判定（差し戻しの後の取り直し。`flow.md` の「限定 run と patch の run の再利用」）。対象 implementation base / head `be0d2c8b` / `32924053`。開始の照合: 引き継いだ commit `a293e13c` = HEAD、作業ツリーは clean、`32924053` は HEAD の祖先で差分は HANDOFF だけ、PR #306 の状態ブロックの `引き継ぐ commit`・base / head と一致。PR の timeline に `a293e13c` の記録の後の新着は無い。外部実装レビューの担当による修正差分の確認は頼まれておらず、待たない（§0）。
- **結論: GO。** §2.8 の判定定義の 4 点を `32924053` で満たす: 限定 run で §2.3・§5.3 の表の test が全部 XML に在って `Passed`。§5.4 の patch 28 件（P1〜P26、P4b、P13a、P13b）が全部、名指しの test を、入れた誤りによって赤にした（13 件は `32924053` で取り、15 件は下の表の点検で `669da1da` の run を再利用した）。AC12 の機械検査が空（§5.2 の除外の 2 行だけ）。AC13・AC14 の表が照合で全部合う。
- 使用した evidence bundle の取得案内・状態: §0 のとおり。取り直しの bundle（`judge-c-evidence-32924053.md`）と、再利用した run の前の bundle（`judge-c-evidence.md`）。どちらも判定の結論・所見を含まない。
- 機械検査（`32924053`。`a293e13c` の checkout で流した物は `32924053` との差が HANDOFF だけ）: `pwsh tools/contract-audit.ps1` errors 0・warnings 0。`pwsh tools/docs-audit.ps1` errors 0（警告 7 は §7・§8 の欄の書式の検査）。§5.2: 1 つ目は空。2 つ目は `InGameSessionScene.cs:60-61` の constructor の宣言の 2 行だけ（除外に当たる）。3 つ目は `WorldStreamingController.cs` の差分なし、`SceneSystem` は 6 file +62 / −14 で、差分の bytes は `be0d2c8b..669da1da` と同じ（`cmp` で一致。前の判定 C が全部を読んで D-7 の範囲と確かめた物）。
- 構造適合: 修正差分の発見 C の欄のとおり（判定 C は読み直していない）。
- 実行したテストコマンドと `-Filter`: 検証用の checkout `D:/repositories/unity/osm-v/ss3j` を `669da1da` から `32924053` の detached へ移し（clean、register 済み）、どの run も `pwsh tools/Harness/watch-unity-run.ps1 -RepoRoot <checkout> -Filter <filter> -WithGraphics -OutputRoot <run>`。開始の前に `Unity.exe` が 0 個（各 run の `unityAtStart` も空）。
  - 限定 run: 前の判定 C と同じ filter（§5 の起点 filter に `OneStarMaker.Tests.SceneSystem|OneStarMaker.Tests.SampleGame.GameSceneLoggingTests|SampleGame.Tests.Rendering.Vfx.MajorEventAuthoringTests` を足した物。足した理由は前の判定 C の欄）。
  - patch の run: §5 の起点 filter。1 件ずつ製品の code に当て、run の後に `git checkout -- .` で戻した（script が各 run の前後で clean と HEAD を確かめた）。同じ bytes が当たる 8 件（P10・P11・P12・P13a・P17・P18・P21・P23。`git apply --check` が通った）は前の bundle の patch をそのまま `git apply` した。当てた後の差分の変える行は前の patch と同じ。P9・P14 は当て直した（下の表。変える行は P9 が呼び出しの引数だけ違い、P14 は同じ）。P24〜P26 は §5.4 の言明から書いた（P24: 取消・停止の catch の `StopBranchIssuers();` を消す。P25: `_worldReadySucceeded && !_stopped` を `_worldReadySucceeded` に戻す。P26: `RemoveSeasonOnFailureAsync` の catch の `KeepAcceptedSeasonForRemoval` を消す）。
- 再利用の表（`669da1da` → `32924053`。`D` = `git diff --name-only 669da1da 32924053 -- . ':!docs'` は `SessionSeasonController.cs`（製品、+12 / −3）と `DistanceSeasonIntegrationTests.Branches.cs`（test、+126 / −0）の 2 file。表と点検の記録は evidence bundle の `reuse-table.md` にもある）:
  - 手順 2: `D` が空でないので限定 run を取り直した。
  - 点検 2: `Branches.cs` の差分は削除 0、1 つの hunk で、既存の最後の test method の閉じの後に新しい test method 3 件と、それだけが使う private の nested class `CallbackLogger` を足しただけ。既存の名指しの test は変わっていない。
  - 点検 3: 既存の test の入力（`DistanceSeasonIntegrationTests.World.cs` の `DistanceWorld`・fake・SetUp、基底、asmdef、data、runner、`Packages/`・`ProjectSettings/`）は `D` に無い。
  - 点検 4: 修正の元の EX-1 は I4・AC10、EX-2 は I3・AC8・AC9 を違反根拠に挙げた。その行の patch（P9・P10・P11・P12・P17・P18・P23）は点検 1 でも取り直しに当たる。
  - 手順 4: 修正が変える処理は `SessionSeasonController` の 3 か所で、(a) 取消・停止の catch（`_stopped` か ct の取消の時だけ通る）、(b) 切替の終わりの距離の `Start` の条件の `!_stopped`（停止していなければ前と同じ）、(c) `RemoveSeasonOnFailureAsync` の catch（源流の失敗の回収で季節の `Remove` が投げた時だけ通る）。再利用した patch の名指しの test は、どれもこの 3 つの経路を通らずに assert へ届く（下の表の理由）。

  | patch | 受け入れ条件 | 名指しの test | run を取った head | 扱い | 理由 |
  |---|---|---|---|---|---|
  | P1 | AC1、AC4 | `DistanceSeasonIntegrationTests.OldBranchDistanceAdd_AfterSameSeasonReentry_IsRejected` | `669da1da` | 再利用 | 点検 1〜4 を満たす（patch は backend）。test は停止・取消・源流の失敗なし（ct は `None`）で `Spring → Summer → Spring` を切り替え、旧い backend を直接呼ぶ。(a)(b)(c) は経路で振る舞いを変えない |
  | P2 | AC2 | `DistanceSeasonIntegrationTests.OldBranchDistanceRemove_DoesNotRemoveNextBranchCell` | `669da1da` | 再利用 | P1 と同じ |
  | P3・P4・P4b | AC3 | `SceneStreamingBackendTests.IsLoaded_OnlyAvailableUnderOwnParent` | `669da1da` | 再利用 | 点検 1〜4 を満たす。Framework の backend の test で、controller を使わない |
  | P5 | AC5 | `DistanceSeasonIntegrationTests.CompanionAdd_AfterCellReentry_IsRejected` | `669da1da` | 再利用 | 点検 1〜4 を満たす（patch は companion の driver）。test は companion の driver を直接止めて `TryAddAsync` を呼び、controller の停止・取消・源流の失敗の経路を通らない |
  | P6 | AC6 | `SeasonMajorEventPlayTests.CompletionHandler_DeliveredByContextBeforeStabled` | `669da1da` | 再利用 | 点検 1〜4 を満たす（patch は `MajorEventDriver`）。誤りから assert（Ready の時点の通知先）までは controller の Event の入口と driver で、`RequestMajorEvent`・`MajorEventDriver` の差分は無い。assert は Session の停止より前 |
  | P7・P8・P15・P22 | AC7 | `MajorEventDriverTests` の名指しの各 test | `669da1da` | 再利用 | 点検 1〜4 を満たす。test は `MajorEventDriver` を直接組み、controller を使わない |
  | P9 | AC8 | `DistanceSeasonIntegrationTests.OriginFailure_RemovesSeasonSubtreeOnce` | `32924053` | 当て直して取り直し | 点検 1・4。元の bytes は当たらない（`RemoveSeasonOnFailureAsync` の引数が増えた）。消す分岐は同じ |
  | P10・P11 | AC9 | `DistanceBranchClosureTests.Closed_RejectsSameSeasonBeforeNoOp`、`SessionSeasonControllerTests.SeasonSwitch_IssuesNextSeasonOnlyAfterRemover` | `32924053` | 取り直し | 点検 1・4。同じ bytes |
  | P12・P17・P18・P23 | AC10 | `SessionSeasonControllerTests.StopWorldOperations_RejectsNewIssues_DoesNotDrain`、`DistanceSeasonIntegrationTests` の `StopReenteredDuringTick_BlocksRemainingCellAdds`・`StopAfterSeasonReady_DoesNotIssueOriginOrStartDrivers`・`StopInWorldReadyContinuation_DoesNotStartDrivers` | `32924053` | 取り直し | 点検 1・4。同じ bytes |
  | P13a | AC11 | `DistanceSeasonIntegrationTests.SameSeasonReentry_OldBranchBackend_DoesNotReachNextSeason` | `32924053` | 取り直し | 点検 1。同じ bytes |
  | P13b | AC11 | 同上 | `669da1da` | 再利用 | 点検 1〜4 を満たす（patch は backend）。test の切替は停止・取消・源流の失敗なし |
  | P14 | AC16 | `DistanceSeasonIntegrationTests.CanceledAfterSeasonReady_NextRequestRemovesSeasonFirst` | `32924053` | 当て直して取り直し | 点検 1。消す行と同じ行が `RemoveSeasonOnFailureAsync` の catch にも足され、元の bytes は当たらない。取消・停止の catch の同じ 1 行を前後の行で特定して消す |
  | P16・P19・P20 | AC17 | `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` | `669da1da` | 再利用 | 点検 1〜4 を満たす。Framework の backend の test で、controller を使わない |
  | P21 | AC5 | `DistanceSeasonIntegrationTests.CompanionDriver_OldBranch_DoesNotIssueToNextBranch` | `32924053` | 取り直し | 点検 1。同じ bytes |
  | P24・P25・P26 | AC10、AC10、AC8・AC9 | `DistanceSeasonIntegrationTests` の `StopInSeasonReady_RejectsMajorEventAfterStop`・`StopInCompanionStart_DoesNotStartDistanceDriver`・`OriginFailureWithSeasonReleaseFailure_DoesNotIssueNextSeason` | `32924053` | 新規 | 差し戻しで足した patch |

- テスト結果:
  - 限定 run: step `passed`・exit 0、自然終了（`forcedStop` 偽）、compile error 0。XML の root は Passed、644 / 644（failed・skipped・inconclusive 0）。test の集合は前の判定 C の限定 run（641）に、足した 3 件（`StopInSeasonReady_RejectsMajorEventAfterStop`・`StopInCompanionStart_DoesNotStartDistanceDriver`・`OriginFailureWithSeasonReleaseFailure_DoesNotIssueNextSeason`）を加えた物と一致する（欠け・余り 0）。§2.3・§5.3・§5.4 が名指す test は全部 XML に在り `Passed`。
  - patch の run（13 件）: どれも compile error 0、自然終了、XML は完成、名指しの test が Failed（step は test の失敗で `failed`・exit 1。`failure` は「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」）。どの run も `StreamingPolicyMeasurementTests` の `S92_AC5_6_*` 7 件が tree の汚れで落ちる（前と同じ）。取り直した 10 件の名指しの test の失敗の位置と message は `669da1da` の run と同じ（前の判定 C の表の行のとおり）。落ちた test の集合が前と違うのは、足した 3 件が巻き込まれた所（P9・P11 で `OriginFailureWithSeasonReleaseFailure_*`、P18 で `StopInSeasonReady_*`。どれもその patch が外す確認に頼る test）と、P9 の run で未観測の例外が後の別の test に漏れる先が `Run_InputOnThrows_*` から `RepeatedVisits_KeepOnlyLiveTargets` に替わった所だけ（§6 の観測 7 と同じ現象。名指しの test の判定に関わらない）。新規の 3 件:

    | patch | 失敗の位置 | message（要旨） | 言明との関係 |
    |---|---|---|---|
    | P24 | `DistanceSeasonIntegrationTests.Branches.cs:404` | EX-1: 停止の後の Event の要求が `Rejected` でなく `Accepted` | 同じ（停止の後に作った driver が止まらずに受理した）。落ちた test は名指しの 1 件と tree の汚れの 7 件だけ |
    | P25 | `Branches.cs:439` | EX-1: 停止の後に距離の driver が Start した（`IsStreamingActive` が true） | 同じ（companion の `Start` からの停止を距離の `Start` が巻き戻した）。落ちた test は名指しの 1 件と 7 件だけ |
    | P26 | `Branches.cs:470` | EX-2: 次の季節の要求が `SceneReleaseFailedException` でなく null（成功） | 同じ（季節を残さず、次の Summer が発行された）。落ちた test は名指しの 1 件と 7 件だけ |

- AC13: `669da1da..32924053` の test の差分は `Branches.cs` への method 3 件の追加だけ（消えた test は無い）。前の判定 C の照合（消えたのは §5.3 の表の削除 16 件と書き直し 1 件だけ）がそのまま成り立ち、表の対応先の test は全部、限定 run で `Passed`。
- AC14: `32924053` で照合し直した。2・3・4・6・9・10 の示し方の型と member（`UnloadCapturedAsync`・`WaitForInstance`・`IssueMajorEventAdd`・`AttachMajorEventCompletion`・`CompleteMajorEventAddAsync`・`SetCompletionHandler`・`RegisterNecessaryAlwaysChildren`・`SceneTerminalTracker`・`ISceneTerminalEvents`・`SceneDirectorTerminalEvents`・`HasObservedClose`）は `unity/Assets` の `.cs` に無い。5 は `MajorEventDriver.cs` に `GetLoadedScene` が無い。7 は `PlayerScene.cs:158` が `WaitService` を使い base からの差分なし。8 は `InGameUI.cs:59` の comment が「契約の順」。12 は `SampleGameUnitPlayProbe.cs` の差分なし。表の test（1・5・11 等）は限定 run で `Passed`。
- 現在の問いを阻害する findings: なし。
- 後続スライスへ移送する findings: なし。
- 判定必須のうち未実行: なし（T3 は無い。動作確認は対象なし）。
- Unity の run: 14 回（限定 run 1、patch の run 13）。1 回の所要は約 1.5〜1.8 分（限定 run は約 2.5 分）。
- 未確認事項: なし。
- 担当・モデル: 判断担当と実行担当は同じ session（Claude（Anthropic）、B・発見 C・前の判定 C と別の新しい session）。patch（当て直しと新規）も同じ session が書いた。B・発見 C と同じ系列で、共通の盲点がありうる。

### 全回帰ゲート

- 状態: 通過（head `32924053`）。下の「最終の head の run」が通過の記録。その下は前の run（`669da1da`。通過したが、差し戻しで最終の head でなくなった）の記録として残す。

#### 最終の head の run（`32924053`、2026-12-17）

- 流した head: `32924053`（implementation head。引き継いだ commit `a43d5fe4` との差分は HANDOFF だけ: `git diff --name-only 32924053 a43d5fe4` は `docs/handoff/SCENE_SYSTEM_SS3_ISSUER_MIGRATION.md` の 1 件）。検証用の checkout `D:/repositories/unity/osm-v/ss3j`（`32924053` の detached、run の前も後も clean）。開始の照合: 引き継ぐ commit `a43d5fe4` = 作業の worktree の HEAD、clean。PR #306 の timeline の新着は証拠の監査 2 巡目の転記まで（ゲートを止める物なし）。起動の前に CIM で `Unity.exe` が 0 個である事を確かめた（summary の `unityAtStart` も空）。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -RepoRoot D:\repositories\unity\osm-v\ss3j -WithGraphics -OutputRoot <作業の checkout>\TestResults\ss3-gate-full-32924053`（空 filter の `run-tests.ps1 -WithGraphics`）。
- 結果: step `status=passed`・`exitCode=0`、`failure` なし、`filter` 空・`withGraphics` 真、compile error 0。XML: total 4448 / passed 4391 / failed 0 / skipped 57 / inconclusive 0、root の result `Passed`。skipped 57 は前の run（`669da1da`）の `nonPassedCases` と同じ集合（全件一致を機械で照合）。total が前の run より 3 件多いのは、差し戻しの修正で足した再現 test 3 件（§6）。
- 終わり方: 既知の終了 stall で見張りが止めた run（`flow.md` の「全回帰ゲート」の恒久の例外で通過とした）。XML の完成 09:12:00Z（`unity.log` は `Test run completed. Exiting with code 0 (Ok). Run completed.` と Package Manager の停止まで進んだ）の後、grace 120 秒を過ぎても Unity が残り、thread 1 本で CPU 時間が 30 秒で約 30 秒増えていた。見張りが自分の run の Unity（PID 29632、親は runner の pwsh 32892、argv の `-projectPath`・`-testResults` が一致）を確かめて 09:14:30Z に `Terminate`（戻り値 0、停止を確認）。止めた後に runner が終わり step が書かれた。見張りの終了コード 0、`watchReason=runner-exited-after-forced-stop`、`forcedStop`・`stopConfirmed`・`runnerExitedAfterStop` が真。stall の原因の調査はしていない（停止規則）。
- 受容した既知の失敗と結んだ課題: なし。
- 所要時間: 起動から見張りの終わりまで約 51 分（XML の test の時間 約 48.0 分）。
- 生の結果: 作業の checkout `D:/repositories/unity/osm-s4d5` の `TestResults/ss3-gate-full-32924053`（git 管理外。`1adc5be0-…/` の `results.xml`・`unity.log`・`step.json`・`stall-note.json`、`watch-summary.json`、`launcher.json`、runner の標準出力）。判定 C の evidence bundle と C' blind bundle には入れていない。
- 担当・モデル: Claude（Anthropic）、新しい session（全回帰ゲートの実行担当。実装の session ではない）。

#### 前の run（`669da1da`）
- 流した head（最終の head）: `669da1da`（implementation head。引き継いだ commit `781fb36b` との差分は HANDOFF だけ）。検証用の checkout `D:/repositories/unity/osm-v/ss3j`（`669da1da` の detached、clean、判定 C と同じ）。開始の照合: PR #306 の timeline の新着は証拠の監査の転記まで（ゲートを止める物なし）。起動の前に CIM で `Unity.exe` が 0 個である事を確かめた（summary の `unityAtStart` も空）。
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -RepoRoot D:\repositories\unity\osm-v\ss3j -WithGraphics -OutputRoot <作業の checkout>\TestResults\ss3-gate-full`（空 filter の `run-tests.ps1 -WithGraphics`。`Start-Process` で切り離した）。
- 結果: step `status=passed`・`exitCode=0`、`failure` なし、`filter` 空・`withGraphics` 真、compile error 0。自然終了（`forcedStop` 偽、見張りの理由 `runner-exited`、Unity の終了コード 0、`unity.log` に `Exiting with code 0 (Ok)`）。XML: total 4445 / passed 4388 / failed 0 / skipped 57 / inconclusive 0、root の result `Passed`。skipped 57 は `[Explicit]` 等の Player・Build の end-to-end と計測の test（`StreamingPolicyMeasurementTests` の `S92_AC5_6_*` 7、`ContentUnit*Cases` 16、`OverlayFromLocalEditsR8Tests` 2、`PlayerKindEndToEndTests` 14、`PlayerOverlayEndToEndTests` 18。SS-2 のゲートと同じ集合）。
- 受容した既知の失敗と結んだ課題: なし。
- 所要時間: 起動から終わりまで約 49 分（XML の test の時間 約 48.6 分）。
- 生の結果: 作業の checkout `D:/repositories/unity/osm-s4d5` の `TestResults/ss3-gate-full`（git 管理外。`cce9a2e3-…/` の `results.xml`・`unity.log`・`step.json`、`watch-summary.json`、`launcher.json`、runner の標準出力）。判定 C の evidence bundle と C' blind bundle には入れていない。
- 担当・モデル: Claude（Anthropic）、新しい session（全回帰ゲートの実行担当。実装の session ではない）。

## 8. Phase C'

- 状態（工程ごと）: 独立レビュー 完了（`669da1da`。差し戻しの修正差分は修正差分の発見 C が読んだ）、証拠の監査 完了（`32924053` の 2 巡目 PASS。下の 1 巡目は `669da1da` の物）
- 独立レビュー 1 巡目（読んだ head `669da1da`）: **阻害の指摘なし**。担当は OpenAI Codex（`gpt-5.6-luna`、effort high、`codex exec`、新しい session）で、Phase A〜C に関与していない別系列。blind の入力は進行役が固定 commit から作った packet だけ（凍結版 `9e083d05` の HANDOFF、`669da1da` の HANDOFF の §6 と B が埋めた §2.4・§5.3 の表、`be0d2c8b..669da1da` の完全 diff（HANDOFF を除く）、`669da1da` の `unity/Assets` の framework・SampleGame・Docs と `AGENTS.md`、B の T1 の生の結果、規則の文書）。発見 C の所見・PR は渡していない。静的レビューで test は流していない。
  - 確かめた事: AC1〜AC17・I1〜I5・E1〜E6・常時契約に blocker の基準を満たす違反なし。§5.3 の表の各行は、対応先が同じ保証を言明しているか、旧い内部の仕組みを消して §2.4 で不要と分類した保証へ置き換えたものと読めた（行ごとの確認は PR のコメント）。B の §6 の計画との差は凍結条件の意味を変えていない。T1 の生の結果（641 Passed、failed 0、step passed、自然終了）は B の記録と合う。
  - 非阻害: R1-N1 `ISceneStreamingBackend.RequestAdd` の公開の doc comment が「Ready で完了」を明記していない（`ISceneStreamingBackend.cs:13`）。後続で明文化する入力。R1-N2 B 適応 2・5 は凍結条件の意味を変えていない（確認の記録）。
  - 見られなかった範囲: patch P1〜P23 の run（判定 C の範囲）、test の実行。
- 証拠の監査 1 巡目（読んだ head `669da1da`）: **PASS（阻害の指摘なし）**。担当は OpenAI Codex（`gpt-5.6-luna`、effort high、`codex exec`、独立レビューとは別の新しい session）で、実装にも判定にも関わっていない別系列。入力は判定 C が stage した C' blind bundle と evidence bundle（進行役が `artifacts.ps1 fetch` で取得し、加工せずに packet に置いた。`runs.zip` は別の folder に展開した写しも置いた）、`669da1da` の `unity/Assets`・`AGENTS.md`・runner と Harness の README、規則の文書だけ。発見 C・判定 C の結論・所見と PR は渡していない。
  - 確かめた事: 限定 run は step passed・exit 0・自然終了・`-WithGraphics`・641/641 Passed・compile error 0、filter は起点 filter を含み広げた理由が MANIFEST に在る、§2.3・§2.4・§5.3・§5.4 の名指しの test が全部 `Passed`、`runs-index.txt` の 188 file が hash・bytes で一致。patch 25 件（P1〜P23、P4b、P13a、P13b）は全部、製品の code だけを変え、言明どおりの誤り 1 つを入れ、名指しの test が入れた誤りに由来する理由で Failed。機械検査（contract-audit、docs-audit、§5.2）は凍結した期待どおり。未観測の受け入れ条件なし。
  - 非阻害: A1-N1 docs-audit は `b4b8eace`（`669da1da` との差は HANDOFF だけ）で流した。A1-N2 P21 の compile error の試行は数に入れていない。A1-N3 patch の run には tree が dirty な事を拒む `StreamingPolicyMeasurementTests` の 7 件の失敗が毎回在るが、patch の run の成立と名指しの test の因果を妨げない。
  - 見られなかった範囲: 同じ test の再実行（実行環境なし）、全回帰（全回帰ゲートの範囲）。
- 判定 C と証拠の監査の所見の突き合わせ（進行役、2026-12-17。両方の記録の後に初めて並べた）: 結論は GO と PASS で一致する。patch 25 件の赤、限定 run 641/641、機械検査の読みも一致する。判定 C が「形が違う」とした P2（名前の Remove が次の枝のロード中のセルに届いて `Within` で落ちる）を、監査は「赤の理由が誤り由来」と読み、食い違わない。判定 C の AC17 の (f)（options なしの Remove は `Completed` の即時の stage だけを言明する）と、監査の A1-N1〜N3 は、どちらも阻害でなく、互いの結論を変えない。独立レビューの R1-N1（`ISceneStreamingBackend.RequestAdd` の doc comment）と発見 C の非阻害の所見は後続の入力として残す。全回帰ゲートへ進める。
- 証拠の監査 2 巡目（読んだ head `32924053`）: **PASS（阻害の指摘なし）**。担当は OpenAI Codex（`gpt-5.6-luna`、effort high、新しい session）。入力は判定 C が `32924053` で作り直した C' blind bundle と取り直しの evidence bundle、再利用した run の元の `669da1da` の evidence bundle（進行役が fetch し加工せずに置いた。`runs.zip` は別の folder に展開した写しも置いた）、`32924053` の `unity/Assets` 等と規則の文書。発見 C・判定 C の結論・所見と PR は渡していない。外部実装レビューの EX-1・EX-2 は修正の理由として要旨だけ伝えた（再利用の点検 4 に要る）。
  - 確かめた事: 限定 run は `32924053`・step passed・exit 0・自然終了・`-WithGraphics`・644/644 Passed、名指しの test（P24〜P26 を含む）が全部 `Passed`。取り直した 10 件・新規の 3 件（P24〜P26）は名指しの test が入れた誤りに由来して Failed、P9・P14 の当て直しは言明に関わる行を変えていない、P24〜P26 は修正をそれぞれ 1 か所戻し、名指しの test が EX-1・EX-2 の経路を直接 assert する。再利用の 15 件は点検 1〜4 と手順 4 を満たし、AC8〜AC10 の行の patch は全部取り直されている。機械検査は凍結した期待どおり。
  - 非阻害: A2-N1 patch の run の dirty tree を拒む `StreamingPolicyMeasurementTests` の 7 件の失敗（1 巡目の A1-N3 と同じ）。A2-N2 docs-audit の warnings 7（既存）。
- 判定 C（取り直し）と証拠の監査 2 巡目の所見の突き合わせ（進行役、2026-12-17。両方の記録の後に並べた）: 結論は GO と PASS で一致する。限定 run 644/644、取り直し 13 件・再利用 15 件の扱い、28 件の赤、機械検査の読みも一致し、食い違う所見は無い。全回帰ゲートへ進める。

## 9. Phase D

- マージの判断: owner、2026-12-17（会話の指示「Phase D 終わったらマージして後始末して」）。根拠: 修正後の外部実装レビューが EX-1・EX-2 をクローズし阻害なし（PR #306 のコメント 2026-12-17T09:34:30Z、読んだ実装 `32924053`）。
- develop との統合の確認（進行役）: マージの時点の develop `c1f877c9` は base `be0d2c8b` から PR #304（Build・Bootstrap の Editor と Play の文書）だけが進んだ。この branch の変更と file の重なりは無く、#304 の差分は SS-3 が消した型・変えた型を code で参照しない（`SCENE_SYSTEM_SS5_PRE_INVESTIGATION.md` の観測の文に名前が出るだけ）。PR は `MERGEABLE`・`CLEAN`、CI は全部成功。`flow.md` の「マージの後の develop の全回帰」の条件（統合した結果が検証した入力と実質的に違う）に当たらないので流さない。
- 保存・引渡し確認（Phase D の担当、2026-12-17）: 採用した Evidence は 6 つの bundle で、どれも Artifact Storage の task `ss3-issuer-migration` に stage 済み（ローカル固定済み（未昇格））。判定 C の evidence bundle 2 つ（`669da1da`・`32924053`）と C' blind bundle 2 つは前の工程の物をそのまま使った。全回帰ゲートの 2 回の run の生の結果（XML・log・`step.json`・見張りの summary・`32924053` の run の `stall-note.json`・launcher・runner の標準出力）は未保存だったので、run ごとに 1 bundle を stage した（判定 C の bundle・C' の bundle には入れていない）。取得案内は主の checkout の `artifacts/handoff-guides/ss3-issuer-migration/` の 6 file（git 管理外。足したのは `gate-full-669da1da.md`・`gate-full-32924053.md`）。受け取り側の確認: この session が起こした別の session（subagent）が、案内の reference と期待 packageSha256 だけで 6 つとも 1 つずつ fetch し（全部 `passed`）、必須の中身を開いて読めた（判定 C の限定 run 641/641・644/644 Passed、C' の T1、ゲートの step `passed`・exit 0 と XML 4445・4448 件 failed 0、`32924053` の `stall-note.json` と見張りの summary の `forcedStop`・`stopConfirmed`・`runnerExitedAfterStop` が真）。Evidence の日次清掃 job の `evidence schedule status` は `passed`。task は `active/end-not-recorded` のまま（`workflow-task.ps1 end` は進行役）。
- harvest と HANDOFF の削除: 次の commit で行う（この版がこの HANDOFF の最後の版）。harvest 先: `05-scene.md` §5.13（companion と major Event の発行・受理・完了の記述を今の code に合わせた）と §5.14（`IScenes.Remove` の `SceneRemoveOptions`、旧い入口の利用者、SampleGame の発行元の一覧、確かめている test）、`21-scene-streaming.md` §10 の T-06.5 の記録（§8 への参照）、`24-rendering-system.md` の「S-4d5a から送った事項」（SS-2・SS-3 で解消した 3 項を削除）、`SCENE_SYSTEM_PROGRAM.md`（§0、§2.4、§9 の SS-3 の完了と SS-3 から移送した入力、§10、§11、§13）、`docs/README.md` の program の段落。D-1 の `21-scene-streaming.md` §4・§8 と `STREAMING_CURRENT_SPEC.md` は Phase B が直した。
