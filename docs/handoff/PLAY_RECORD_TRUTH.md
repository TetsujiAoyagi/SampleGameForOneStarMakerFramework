# Play の record が確かめた事だけを言い、Play に入らなかった押下を閉じる（S5-a、Phase A）

## 0. メタデータ

このtracked文書の全Phase欄では、各成果物の取得案内を渡す既存の引渡し先・担当と状態（未生成／未保存／ローカル固定済み（未昇格）／引渡し未完了／確認済み）を、公開可能な範囲で記録する。取得に使うreference・期待packageSha256の実値、ローカルpath、内部catalog/receiptはこの文書へ転記しない。

- type: `slice`
- status: `D`（判定 C の GO、全回帰ゲートの通過（`d30b9a14`）、2026-12-16。§7。owner のマージの指示を受けて Phase D で harvest してマージする。判定 C は 2026-12-16。発見 C は阻害の指摘なしで完了、2026-12-15。Phase B と動作確認は完了し、外部実装レビューは 2 巡目で GO（P1〜P3 は B で反映）、2026-12-15。Phase A は revision 3 で凍結、2026-12-15。A2 の 2 件と外部計画レビュー 1 巡目（PR #298 のコメント、revision 2・head `2bf92150`）を §5.5 で採否に分けた版。program [EDITOR_WORKFLOW_PROGRAM.md](EDITOR_WORKFLOW_PROGRAM.md) §5 の S5-a の行）
- branch: `claude/s5-a-play-record-truth`
- implementation base commit: `2c1a2447`（develop、PR #297 のマージ。A1 を始めた時点）
- implementation head commit: `06127f2a417e2ad700951686b03c578019f00d06`
- A3 凍結記録（承認者・日付・対象 revision・承認の根拠）: owner（TetsujiAoyagi）、2026-12-15、revision 3（この記録を含む commit が凍結版）。根拠: owner が chat で「凍結しよか」と指示した（外部計画レビュー 1 巡目の採否を見た後。2 巡目は頼まなかった）
- risk: `normal`（program の S5-a の行のまま。公開面・asmdef・Runtime・Framework の code を変えない。変える型は SampleGame の Editor assembly の internal だけ。§3）
- owner: TetsujiAoyagi
- created: 2026-12-15
- expires: 2027-02-28（program の期限）、または Phase D
- harvest to: [35 章](../../unity/Assets/Docs/Architecture/35-declared-play-path.md)「record の突き合わせ」と「reload で途切れた Play の待ちと押下」（「閉じない順」の行を消し、照合の規則と `NotEntered` を書く）、program §5 の S5-a の行（完了の記録）
- Phase A snapshot の取得案内・状態（必要な場合）: 不要（Git 外の補助 file を A2 に渡さない）
- Phase B result snapshot の取得案内・状態: 不要（実装は PR #298 の commit で固定する。動作確認の原記録は B の担当の手元の run の root にあり、判定の入力にしない）
- evidence bundle の取得案内・状態: 判定 C の evidence bundle 2（task `s5-a-play-record-truth`、279 file。patch P1〜P20 と生成 script、照合 script、限定 run と patch の run の見張りの summary・results.xml・unity.log・step.json、照合の結果、T3 の run `judge-c1` の記録の全部、implementation base..head の完全 diff）は ローカル固定済み（未昇格）。取得案内は git 管理外の取得案内の置き場の `s5-a-play-record-truth/s5a-judge-evidence-guide.md`（main checkout の置き場）。判定 C の担当が別 process の fetch と必須 file の hash を確かめた。先に stage した bundle 1（完全 diff を含まない）は使わない。全回帰ゲートの Evidence（9 file）は別の bundle で ローカル固定済み（未昇格）、取得案内は同じ置き場の `s5-a-play-record-truth/s5a-gate-evidence-guide.md`
- C' blind bundle の取得案内・状態: 不要（`risk: normal` で独立レビューと証拠の監査を省く。§5.4）
- 引継ぎ票（2026-12-16、全回帰ゲートの通過の出口）: 次は Phase D（同じ session が owner の指示で続けて行う。§9）。全回帰ゲートは最終の head `d30b9a14` で通過（§7「全回帰ゲート」）。その後の commit は文書と HANDOFF だけで、全 EditMode の実行の入力に届かない（flow.md「通過の後に head が変わった時」）

## 1. 目的と対象外

- 目的: Play の入口の record（`PlayEntryRecord`）が、実際に確かめた事だけを記録する。計画した上書きと起動の登録の照合は、上書きの identity・base の revision・正規化した上書きの path の全てが一致し、起動がその登録を install の先まで進めた事を観測した時だけ「一致」と言い、一度観測した食い違いを同じ Play の中で消さない。Play に入らなかった押下の record は、入らなかった事を記録して閉じ、後の無関係な Error で起動の失敗に書き換わらない。script の reload（Domain Reload）と取得の待ちの中断を挟んでも、record は同じ規則で閉じる。
- 利用者: SampleGame の Editor Play を Play の入口（経路 Source・Built・Built + open scenes・Built + local edits）で始め、Console の 1 行・`Play Entry` の窓・Toolbar で record を読む開発者。
- 対象外:
  - 読み口・窓・GameView の表示と文言の整理、menu の整理（S5-c）。新しい状態の名前は今の表示がそのまま文字列で出すだけにする。
  - host の継ぎ目、定義の 1 か所化（`ContentResolutionLogMarker` などの文字列の複写を含む。S5-b）、Framework への移設と公開面（S5-d）、pin を書く道具と hook（S5-e）。
  - Runtime（`AbstractApplicationInitializer`・`ContentOverlayStartup`）の log の順と文言。起動の挙動。
  - Play に入った Play で、Play の移行の間（`ExitingEditMode` から起動の前）に Editor が出した Error を起動の失敗と区別すること（§2.6 の Q1）。
  - Play の入口の判定表・取得・上書きの段・候補の選び方。
  - 未保存の asset の検出の境界（program の付録の「片付け」）。
- 現況（develop `2c1a2447`。program の調査の base `86dd4cb` から、下の file は変わっていない。`git log 86dd4cb..2c1a2447` で確かめた）:
  - **照合は identity だけ。** `PlayEntryRecord.ObserveLog` は起動の 1 行 `[AppInit] Content overlay registered: identity=… baseRevision=… path=…` の identity だけを計画と比べ、一致すればその場で `overlayCheck=matched` にする（`PlayEntryRecord.cs:302-318`）。base の revision と path は読まない。`ParseToken` は空白で切るので、空白を含む path は読めない（`:512-519`）。
  - **登録の行は install の前に出る。** 目的 build の base では、行は `ContentDirectorySession.RegisterVerifiedWithOverlay` の直後、`AssetManagement.InstallContentDirectory` の前に出る（`AbstractApplicationInitializer.cs:881-892`）。install が失敗しても record は `matched` を持つ（状態は Error で `StartupFailed` になるが、照合の欄は「一致」と言う）。単位の base では行は `ContentUnitStartup.Install` の後に出る（`:865-872`）。どちらの経路も、要求時解決の 1 行 `[AppInit] Content resolution: ` は install の後の配線の段で出る（`:431-443`、`WireContentResolution` の `:952`・`:957`）。
  - **mismatch は上書きされうる。** 登録の行の分岐は毎回 `matched` か `mismatch` を書き直す（`:309-314`）。同じ Play で 2 行目の一致する登録の行が来ると、前の `mismatch` が `matched` に戻る（状態は `StartupFailed` のまま）。
  - **Play の前の Error は直ちに起動の失敗になる。** `enteredPlayTime` が 0 の間は 15 秒の上限が掛からず、観測中の全ての Error・Exception が状態を `StartupFailed` にし、Warning の 1 行を出す（`:350-359`）。Play に入らなかった押下でも同じ。実例: Play の移行の間に送った `eval` が Console に `Failed to handle /api/exec request: Main thread operation timed out` の Error を残す（[editor-eval-facts.md](../../.agents/skills/osm-unity-editor/references/editor-eval-facts.md)「eval と main thread」）。
  - **Play に入らなかった押下の閉じは 1 経路だけ。** transaction は入口自身の `EnterPlaymode` の後に Play に至らず idle へ戻った時だけ観測を閉じる（`PlayEntryTransaction.cs:198-205`。S0-d の後に入った）。閉じても状態は `Planned`（または上の Error で `StartupFailed`）のまま残り、「入らなかった」とは言わない（`PlayEntryRecord.StopObserving`、`:414-425`）。閉じない経路が 2 つある: (a) 素通りの Play（明示設定、Test Runner など）の `Planned` は `ExitingEditMode` の中で書かれ（`PlayEntryTransaction.cs:150-154`）、transaction は待ちを持たない。他の購読者が Play を取り消すと record は観測のまま残る。(b) 入口の `EnterPlaymode` の後、Play に入る前に script の reload が先に起きると、transaction の待ちが reload で消え、新しい domain は record を見ない（35 章「閉じない順」。`PlayEntryInterceptor` の static constructor は `Acquiring` だけを閉じる、`:110-122`）。どちらも後の Error が record を `StartupFailed` に書き換える。
  - **reload の 2 つの閉じ方が揃っていない。** 判定の前の押下が reload で途切れた record は `MarkBlocked(null, plan)` で書かれ、RunPurpose・経路・Variant の有無が空になる（`PlayEntryInterceptor.cs:96-97`）。取得の待ちを閉じる record は前の record から写す（`PlayEntryRecord.CloseInterrupted`、`:259-271`）。押下の時点の facts は transaction の `OnExitingEditMode` が集めているが（`PlayEntryTransaction.cs:138`）、相 `WaitingForTick` の間に持っていない。
  - **コメントの「3 key」。** program の入力の 2 箇所（`PlayEntryConfigLayer.From`、`PlayEntryInterceptor.SnapshotFirstSceneConflict`）は既に `ExplicitSettingKeys` を指す文に直っている。残るのは `PlayEntryConfigLayer` の class の summary の「mode を決める 3 key と上書きの 2 key」（`PlayEntryDecision.cs:36-37`）で、実装の `ExplicitSettingKeys` は mode の 3 key・単位の起動の 6 key・上書きの 2 key である（`:206-216`）。上書きの key を落とす誤りは既存の `ExplicitSettingKeys_AreTheModeKeysPlusTheOverlayKeys` が検出する。
  - 取得の待ちの reload の閉じ（`CloseInterruptedWait`）は既にあり、既存の test が守る（§2.4 の AC7）。
- UC ごとの利用者の入力:

| UC | 利用者が選ぶ・入れるもの | 機械が決めるもの | 誰がいつ決めるか | 目的からの正当化 |
|---|---|---|---|---|
| Play ボタンを押して record を読む | なし（今と同じ。新しい入力・設定・操作を足さない） | 照合の結果（`matched` / `mismatch` / `unconfirmed` / 空）、record の状態（`NotEntered` を足す） | 起動の log と Play mode の通知から自動導出 | 目的は record の言う事を事実に揃えることで、利用者の入力を要しない |

### 1.1 program との横断確認（A1 の冒頭、2026-12-15）

develop `2c1a2447` と開いている PR（#296・#293・#282・#281・#276・#265・#264）を見た。

| 確かめた事 | 結果 | 根拠 |
|---|---|---|
| S5 の前提の契約・責務が変わったか | 変わっていない | program の base `86dd4cb` から、`PlayEntryRecord`・`PlayEntryInterceptor`・`PlayEntryTransaction`・`PlayEntryDecision`・`OneStarMaker/Scripts/Editor/ContentOverlay/`・`AbstractApplicationInitializer` に commit が無い。開いている PR はこれらの file を触らない（#293 の SS-1 は `AbstractApplicationInitializer` を「変えない」と書く） |
| S5 への移送事項の追加・消失・解決 | 追加 1、一部解決 2 | 追加: S4-3b-4（2026-12-15）が上位の program に「遷移の巻き戻しと PoNR の後に取り直す口、Game view の待ちの表示、全ての単位を Play の前に取る操作」を S5 の入力として書いたが、program の付録に行き先が無い。付録に S5-c への行を足した（この PR の唯一の program の変更）。一部解決: 「3 key」は 3 箇所中 2 箇所が直っている。「`BeginPlanned` の後に Play に入らない時に record が閉じない」（S0-c）は、入口自身の `EnterPlaymode` の経路だけ閉じるようになった（§1 の現況）。残りは S5-a が持つ |
| S5-a〜e の順序・依存・並行を変える理由 | 無い | S5-a は record の 4 file だけを触り、他のスライスの成果に依らない。S5-b の開始の条件の PR #260（S4-3c-5）は 2026-12-11 にマージ済みで、残る条件は S5-a の Phase D だけになった（program の本文の変更は要らない）。S5-e と同じ file を触らない |
| S4 の残作業と SS シリーズとの競合 | 無い。依存を 1 つ記録する | S4-4b-10・S4-4b-11・S4-5 と S4-4d（保留、PR #276 は文書だけ）、SS-1（PR #293、文書だけ）は、この 4 file と Runtime の log の行を触らない。依存: S5-a の照合は「起動の要求時解決の 1 行は install の後に出る」に依る。S4-4b-11（native の load と単位の登録を重ねる）がこの順を変えるなら、その A1 が record の照合を一緒に直す（§2.6 の Q3）。実機の検証は S4-4d の crash の窓（Content Directory を載せた Play の直後の reload）を避ける（§5.3） |

## 2. 意思決定と受け入れ境界

### 2.1 理想の形と、そこからの距離

- **理想:** record の各欄は、その値を言える観測（起動の log の行、Play mode の通知）に結び付き、観測が無い欄は「未確認」か空で、正常の値を名乗らない。record の寿命（観測の開始と終わり）は「Play に入ったか」の事実で閉じ、どの domain が押下を見たかに依らない。
- **今の距離:** 3 つ。(1) 照合の欄が install の前の行で「一致」を名乗り、identity 以外を見ない。(2) Play に入る前の Error が状態を起動の失敗にする。(3) 閉じない経路が 2 つあり、閉じても「入らなかった」と言わない。
- **妥協 1 つと撤去の条件:** path の正規化の規則は Runtime の `ContentRevisionGate.TryNormalize`（internal）が正本で、SampleGame の Editor assembly からは呼べない。同じ規則を record の側に書き、規則が一致する事を test（Runtime の internal を見られる `SampleGame.Tests.Editor`）で固定する。撤去の条件: record が Framework の Editor assembly へ移る時（S5-d。`OneStarMaker.Editor` は Runtime の internal を見られる）に Runtime の規則を直接呼ぶ。S5-b が定義を 1 か所にする時に先に片付けてもよい。

### 2.2 このスライスが答える問い

record は、確かめていない事を「一致」と言わず、Play に入らなかった押下を、reload を挟んでも入らなかった事として閉じるか（program の G1）。

### 2.3 進める最低条件

#### 不変条件

この節と §2.4 の「入場」は、`EnteredPlayMode` の通知か、起動の行（record が既に読む 4 つ: 取り込み `[AppInit] Editor play snapshot intake: `、登録 `[AppInit] Content overlay registered: `、要求時解決 `[AppInit] Content resolution: `、`Addressables backend sealed`）のどちらかを観測した事を言う。起動の行は Play mode の中の Runtime だけが出すので、Play が始まった観測である（`RegisterContentFirst` の経路では登録の行が `EnteredPlayMode` より前に出うる。`AbstractApplicationInitializer.cs:367-371`・`:880-887`。A2 の A-02）。「未入場」はどちらも観測していない事。

- **N1 確かめていない一致を言わない。** `overlayCheck=matched` は、計画した上書きの identity・base の revision（record の `revision`）・正規化した path（policy の `overlay.contentPath`）の 3 つが起動の登録の行と一致し、かつその後に起動が install の後の段（要求時解決の 1 行）へ届いた事を観測した時だけ書く。崩しうる経路: 登録の行が install の前に出る順（`AbstractApplicationInitializer.cs:887` と `:892`）、identity だけの比較（`PlayEntryRecord.cs:309`）、空白で切る読み（`:512-519`）、install の後で配線の前に起動が失敗する順（`:431-443` の間の段）、要求時解決の行だけで一致にする読み、Player の構成の起動（配線しない。Editor の record は観測しないので対象外）。探索した境界: 登録の行を出す 2 か所（`:872`・`:887`）と要求時解決の行を出す 3 か所（`:952`・`:957` の `FormatWired`・`:965`）。未確認: S4-4b-11 が単位の登録の順を変えた後の順（§2.6 の Q3）。
- **N2 一度の食い違いを同じ Play の中で消さない。** 同じ観測の間に `mismatch` を書いたら、後のどの行・通知もそれを `matched`・空・`unconfirmed` に変えず、食い違いを示した観測の欄（登録の identity・base の revision・path）も書き換えない。崩しうる経路: 登録の行の分岐の書き直し（`:309-314`）、同じ Play の 2 行目の登録の行（`:304` の上書き）、要求時解決の行の後の登録の行、`StopObserving` の補い（`:419-421`）、`firstFailure` が先の Error で埋まっていて食い違いの文が残らない順（A-05）。
- **N3 未入場の record を起動の失敗にしない。観測を開いたまま残さない。** 未入場のまま閉じる押下の record は `StartupFailed` を名乗らず（Console の 1 行も含む）、照合の欄も書かず、Editor が idle に戻った後の最初の tick までに観測を閉じ、閉じた後の Error で変わらない。崩しうる経路: 未入場の Error の分岐（`:350-359`）、`StopObserving` の補いが入場を見ずに `mismatch` にする誤り（`:419-421`。A-03 (a)）、素通りの `Planned`（`PlayEntryTransaction.cs:153`。`PublishPlanned` が保存の後に投げる順を含む。A-08）、`EnterPlaymode` の後で Play の前の reload（transaction の待ちの消失。static constructor は `Acquiring` だけを見る）、`ExitingEditMode` の後に Play が取り消されて `EnteredPlayMode` が来ない順、Play の移行の間の `eval` の Error。探索した境界: record を `observing: true` で書く唯一の関数 `BeginPlanned`（呼び手は `PublishPlanned` の 2 か所: `Proceed` と素通り）、観測を閉じる 2 か所（`EnteredEditMode` と transaction の idle の閉じ）。未確認: compile の error がある時に Unity が Play を拒む順で `ExitingEditMode`・`EnteredEditMode` が来るか（来ても来なくても idle の閉じが閉じるので、結果は変わらない）。
- **N4 閉じる時に、分かっていた事を消さない。** record を閉じる全ての経路は、押下の時点で分かっていた RunPurpose・経路・Variant の有無と、取得の欄を残す。崩しうる経路: `MarkBlocked(null, plan)`（`PlayEntryInterceptor.cs:97`）、判定の tick の検証つきの収集が例外になる順（押下の収集は通り、tick の `TryCollect(validateCandidate: true)` が失敗して `PublishBlocked(null, EntryFailed)`。`PlayEntryTransaction.cs:138`・`:214-220`・`:434-443`、`PlayEntryInterceptor.cs:325-343`。A2 の A-01）、`StopObserving` での状態の書き換え。取得の待ちの後の収集の失敗は既に待ちの facts を使う（`PlayEntryTransaction.cs:297-301`）。
- **N5 本当の起動の失敗と入場した Play の記録を変えない（非退行）。** 入場した Play の起動の失敗（`EnteredPlayMode` の前の BeforeSceneLoad の Error、窓の中の Error、照合の食い違い）は今どおり `StartupFailed`。入場した Play を `NotEntered` にしない（Domain Reload の有無に依らない）。崩しうる経路: Domain Reload が有効な Play の、reload の後で `EnteredPlayMode` の前の tick（新しい domain の transaction が record を引き取った直後）。
- **N6 起動の根の意味を閉じ方で変えない。** cache の起動の根（`ContentRetentionHost.MarkLaunched`）は今の契約のまま「content の候補を選んだ Play の観測が `EnteredPlay` のまま終わった」時だけ書く（13 章「保持の根と利用の順」、`ContentRetentionHost.cs:158-163`）。ここで `EnteredPlay` は `EnteredPlayMode` を観測し、観測の窓の間に起動の失敗が無かった事を言う。起動の行だけで入場済みにした record（`EnteredPlayMode` 未観測）は根を書かない。照合の欄（`matched`・`unconfirmed`）は根の有無を変えない（根が守るのは base の revision で、上書きの directory は cache の entry ではない。食い違いは `StartupFailed` なので根を書かない）。観測を閉じる 2 つの口（`EnteredEditMode` と transaction の idle の閉じ）は同じ判断を通り、同じ観測で根を 2 度書かない。崩しうる経路: `CloseObservation` の port が `StopObserving` の戻り値を捨て、`EnteredEditMode` だけが `MarkLaunched` へ渡す配線（`PlayEntryInterceptor.cs:49`・`:216`）、`LaunchOf` が状態の文字列だけを見る判定（`PlayEntryRecord.cs:404-411`。外部計画レビューの P1）。

#### 成立条件

- **S1** 3 つが一致し要求時解決の行が来た Play は `matched`。登録の行が一致しても要求時解決の行が来ずに観測が閉じた Play は `unconfirmed`。
- **S2** 未入場の押下の record は、in-domain の閉じ・素通りの閉じ・reload の後の引き取り・`EnteredEditMode` のどれでも、状態 `NotEntered`・`observing: false` で閉じ、record が Console に `Debug.Log` の 1 行（`[PlayEntry] policy: …| record: state=NotEntered …`）を出す。snapshot の経路で `EnteredEditMode` が閉じた時は、interceptor の今の終わりの 1 行（`PlayEntryInterceptor.cs:218-219`）がもう 1 行出る（変えない）。
- **S3** 判定の前の押下が reload で途切れた record と、判定の tick の収集が失敗した record は、押下の時点の RunPurpose・経路・Variant の有無を持つ。
- **S4** `PlayEntryConfigLayer` の summary が実装（`ExplicitSettingKeys` の 3 つの組）と同じ事を言う。

### 2.4 状態遷移（record の `state` と `observing`）

`PlayEntryState` の末尾に `NotEntered` を足す（保存値は名前で、既存の値と順を変えない。`SceneState` ではない）。record に、起動の行を観測した事の印を 1 つ足す（`EnteredPlayMode` の前に起動の行を見た時に立てる。「入場」の判定に使う）。

| 今の状態 | 起きた事 | 次の状態 | 今との違い |
|---|---|---|---|
| （無し・前の record） | `Proceed`・素通りの `PublishPlanned` | `Planned`、observing | 素通りも transaction が Play の待ちを持つ（印は `PublishPlanned` の前に立てる） |
| `Planned`、observing、未入場 | Error・Exception | `Planned` のまま（件数と最初の文を数える。1 行は出さない） | 今は直ちに `StartupFailed` と Warning |
| `Planned`、observing、未入場 | 起動の行（入場の観測） | 保留した Error があれば `StartupFailed`（Warning の 1 行）、無ければ `Planned` のまま。以後の Error は直ちに `StartupFailed` | 新しい（`MarkEnteredPlay` と同じ規則を、起動の行の時点にも当てる） |
| `Planned`、observing | 照合の食い違い（起動の行が示した。入場でもある） | `StartupFailed`、observing | 変えない |
| `Planned`・`StartupFailed`、observing | `EnteredPlayMode` | Error が 0 で食い違いが無ければ `EnteredPlay`、あれば `StartupFailed`。1 行は `EnteredPlay` なら `Debug.Log`、`StartupFailed` なら `Debug.LogWarning`（今の `Debug.Log` の 1 行を置き換える。数は 1 のまま） | 保留した Error をここで起動の失敗にする |
| `EnteredPlay`、observing | 窓の中の Error | `StartupFailed` | 変えない |
| observing、未入場 | Editor が idle（in-domain の待ち、素通りの待ち、reload の後に引き取った待ち）、または `EnteredEditMode` | `NotEntered`、observing でない（S2 の 1 行）。照合の欄は空のまま | 新しい |
| observing、入場済み（起動の行だけ、`EnteredPlayMode` 無し） | 同上 | 入場した Play の規則で閉じる: Error も食い違いも無ければ `EnteredPlay`、あれば `StartupFailed`。照合の欄は下の表の「閉じる時」の行 | 新しい（Play が始まった事は起動の行が示す） |
| `EnteredPlay`・`StartupFailed`、observing、`EnteredPlayMode` 済み | `EnteredEditMode` | 同じ状態、observing でない | 変えない |
| 相 `WaitingForTick` の押下 | `beforeAssemblyReload`、または判定の tick の収集の失敗 | `Blocked`（rule `EntryFailed`）、押下の facts を持つ | facts を持つ |
| `Acquiring` | reload の後の初期化 | `Blocked`（前の record から写す） | 変えない |
| Play の待ちが残っている（前の押下が未入場で、idle の閉じの tick より先に） | 次の押下の `ExitingEditMode`（入口自身の `EnterPlaymode` の中の同期の再入ではない時） | 前の待ちを先に確定する（`ReleaseSnapshot` と観測の閉じ。前の record は上の閉じの規則で閉じる）。その後に新しい押下を今の規則で受ける | 新しい（外部計画レビューの P2。前の record を新しい `BeginPlanned` が閉じずに上書きする順と、前の待ちが新しい record・複製を閉じる順を塞ぐ。今の入口の「`Proceed` の後の `ExitingEditMode` は新しい押下」の扱い（`PlayEntryTransaction.cs:370-374`）に合わせた） |
| observing でない全て | Error・起動の行 | 変わらない | 変えない |

reload の後の引き取り（`IsAwaitingPlay`）は「observing で、`EnteredPlayMode` を観測していない」record に当てる（状態は問わない。食い違いの `StartupFailed` を含む。A-04）。引き取った record は、Editor が idle の最初の tick で上の 2 行（未入場・入場済み）のどちらかで閉じる。Play が続いていれば idle にならず、`EnteredPlayMode` が来て引き取りは消える。

照合の欄 `overlayCheck`（入口が経路 Built + local edits で介入し、上書きの段を通った Play だけ。今と同じ）。上の行から順に当て、最初に当たった行を使う:

| 観測 | 欄 |
|---|---|
| 既に `mismatch` | `mismatch` のまま。観測の欄も変えない |
| 登録の行が来て、3 つのどれかが計画と違う、または上書きを計画しなかった | `mismatch`。最初の食い違いの文を `firstFailure` が空なら入れ、食い違いを示した観測の欄を残す |
| 登録の行が来て 3 つが一致 | 欄はそのまま（空なら空、既に `matched` なら `matched`。同じ登録の再観測は得た証拠を消さない）。観測した identity・base の revision・path を record に書く。照合の途中の状態は record（`SessionState`）の欄だけに置き、static に持たない |
| 上の後に要求時解決の行 | `matched`（欄が空で、一致する登録の行を見ている時だけ） |
| 登録の行の前に要求時解決の行（上書きを計画した） | `mismatch`（今と同じ） |
| 閉じる時: 未入場 | 空（状態 `NotEntered` が言う。補いをしない） |
| 閉じる時: 入場済みで欄が空、一致する登録の行を見た | `unconfirmed` |
| 閉じる時: 入場済みで欄が空、登録の行を見ていない（上書きを計画した） | `mismatch`（今と同じ） |

### 2.5 受け入れ条件

test の完全名の接頭辞は `SampleGame.Tests.Editor.Build.`。「新」は足す test、「既」は変えずに使う test、「変」は既存の test を変える（理由は §3）。

| AC | 条件 | 検証 | test・証拠 |
|---|---|---|---|
| AC1 | N1・S1: 3 つの一致と要求時解決の行で `matched`。要求時解決の行だけでは一致と言わない。path は区切り文字の向き・末尾の区切り・空白を含む path、Windows では大小文字も、同じ規則で比べる | EditMode | 既 `PlayEntryOverlayRecordTests.PlannedOverlay_MatchingRegistration_IsMatched`・`NoOverlayPlanned_NoRegistration_IsNotAMismatch`（要求時解決の行だけで一致にする誤りを捕まえる）、新 `PlayEntryOverlayRecordTests.PlannedOverlay_SamePathInAnotherSpelling_IsMatched`（TestCase: `/` の向き、末尾の `\`、空白を含む path。大小文字の case は Windows でだけ流す（`Path.DirectorySeparatorChar == '\\'`。`ContentRevisionGate.cs:237`））、新 `PlayEntryOverlayRecordTests.OverlayPathRule_AgreesWithTheRuntimeNormalization`（path の組の表で、record の規則の真偽が `ContentRevisionGate.TryNormalize` の結果の一致と同じ。表は `..` を含む path、相対 path（`TryNormalize` が偽）、drive の root、末尾の区切りを含む） |
| AC2 | N1 の失敗経路: base の revision か path が違えば `mismatch`。上書きを計画し登録の行を見ずに入場した Play は、閉じた時に `mismatch` | EditMode | 新 `PlayEntryOverlayRecordTests.PlannedOverlay_DifferentBaseRevision_IsMismatch`、新 `PlayEntryOverlayRecordTests.PlannedOverlay_DifferentPath_IsMismatch`、新 `PlayEntryOverlayRecordTests.PlannedOverlay_EnteredWithoutAnyStartupLine_IsMismatchAtClose`（行なし → `MarkEnteredPlay` → `StopObserving` → `mismatch`）、既 `PlannedOverlay_DifferentIdentity_IsMismatch`・`NoOverlayPlanned_ButRegistered_IsMismatch`・`PlannedOverlay_WithoutTheRegistrationLine_IsMismatch` |
| AC3 | N1 の失敗経路: 一致する登録の行の後に起動が失敗し、要求時解決の行が来ない Play は、行の直後も閉じた後も `matched` を名乗らず、閉じた後は `unconfirmed` | EditMode | 新 `PlayEntryOverlayRecordTests.PlannedOverlay_RegisteredButStartupFailsBeforeResolution_IsNeverMatched`（登録の行 → 欄が空 → Exception → `MarkEnteredPlay` → `StopObserving` → `unconfirmed`・`StartupFailed`） |
| AC4 | N2: `mismatch` の後に、一致する 2 行目の登録の行・要求時解決の行・`MarkEnteredPlay`・`StopObserving` が来ても `mismatch` のままで、観測の欄は食い違った値のまま。先に Error で `firstFailure` が埋まっていても同じ。`matched` の後の同じ登録の再観測は `matched` のまま、その後の違う登録は `mismatch`。照合の途中の状態は保存した record から読む | EditMode | 新 `PlayEntryOverlayRecordTests.Mismatch_IsNotClearedLaterInTheSamePlay`（`[Values] bool errorFirst`）、新 `PlayEntryOverlayRecordTests.Matched_ThenSameRegistration_StaysMatched_ThenADifferentOne_IsMismatch`、新 `PlayEntryOverlayRecordTests.PendingRegistrationInTheSavedRecord_IsMatchedByTheResolutionLine`（一致する登録を観測した途中の record を `SessionState` に JSON で直接置き、登録の行の分岐を通さずに要求時解決の行を流す → `matched`。static に途中を持つ実装を赤にする） |
| AC5 | N3・S2（record）: 未入場の Error は状態を変えず 1 行を出さない。閉じると `NotEntered`・observing でない・`Debug.Log` の 1 行・照合の欄は空。閉じた後の Error で変わらない。上書きを計画した押下でも `mismatch`・Warning を出さない。`NotEntered` の Play は起動の根を書かない | EditMode | 新 `PlayEntryRecordTests.NotEnteredPlay_ClosesAsNotEntered_AndLaterErrorsDoNotChangeIt`（`[Values] bool errorBeforeClose`、`[Values] bool overlayPlanned`（経路 Built + local edits で上書きを計画した計画）。Console の行は test の中で `Application.logMessageReceived` を購読して型ごとに数える）、変 `ContentRetentionHostTests.LaunchedRoot_IsWrittenOnlyWhenObservationEndsEntered` に TestCase `notEntered` を足す |
| AC6 | N3・S2（寿命）: 素通りの `Planned` も、reload の後に引き取った record も、最初の idle の tick で 1 回だけ閉じる。`EnteredPlayMode` の後と idle でない間は閉じない。素通りの `PublishPlanned` が投げても待ちが残る | EditMode と T3 | 新 `PlayEntryTransactionTests.PassThroughPlanned_NotReachingPlay_ClosesOnTheNextIdleTick`（`[Values] bool publishThrows`）、新 `PlayEntryTransactionTests.ResumedAwaitingPlay_ClosesOnceOnTheFirstIdleTick_UnlessPlayWasEntered`（`[Values] bool enteredFirst`、idle でない tick を挟む）、新 `PlayEntryTransactionTests.NextPress_WhileAPreviousWaitRemains_SettlesThePreviousWaitFirst`（素通りの押下 → Play に入らず、idle の tick の前に次の押下の `ExitingEditMode` → port の列が `Release`・`Close` の後に新しい押下の `Planned`（または取消）になり、前の待ちが新しい押下の後で閉じない）、新 `PlayEntryRecordTests.IsAwaitingPlay_OnlyForAnObservingRecordThatHasNotEnteredPlay`（真: observing で未入場の `Planned`、observing で `EnteredPlayMode` 前の食い違いの `StartupFailed`。偽: `EnteredPlayMode` 済み、`Acquiring`、`Blocked`、observing でない `NotEntered`・`EnteredPlay`、record 無し）、既 `PlayEntryTransactionTests.NotReachingPlay_ReleasesAndClosesTheObservationOnTheNextIdleTick`・`SourcePlay_NotReachingPlay_AlsoClosesTheObservation`・`ReachingPlay_DoesNotReleaseOnTheIdleTick`。実 Editor: §5.3 の R1（引き取りの配線） |
| AC7 | N4・S3: reload で途切れた判定の前の押下と、判定の tick の収集の失敗は、押下の facts で record を書く。取得の待ちの閉じは今どおり | EditMode | 新 `PlayEntryAcquisitionTransactionTests.BeforeReload_WhileWaitingForTheTick_ReturnsThePressFacts`、新 `PlayEntryTransactionTests.TickReadFailure_BlocksWithThePressFacts`（押下の収集は通り、tick の収集が投げる → `PublishBlocked` の facts の RunPurpose・経路が押下の値）、変 `BeforeReload_WhileWaitingForTheTick_ReturnsThePlan_AndTheClosedTransactionDoesNothingAfterwards`（戻り値の形だけ）、既 `PlayEntryRecordTests.CloseInterrupted_SavesTheGivenPlan_AndKeepsThePurposeAndRoute`・`PlayEntryAcquisitionTransactionTests.PressInterruptedByReload_ReturnsAPlanOnlyWhileWaitingForTheTick`・`BeforeReload_InIdleOrWhileAcquiring_ReturnsNoPlan`。interceptor が reload の facts を `MarkBlocked` へ渡す 1 行は差分を読んで確かめる（§5.2 の残り） |
| AC8 | N5: 入場した Play の起動の失敗は今どおり `StartupFailed`。起動の行だけを見て `EnteredPlayMode` が来ずに閉じた Play は入場した Play の規則で閉じ、`NotEntered` にしない。Domain Reload が有効な Play を `NotEntered` にしない | EditMode と T3 | 新 `PlayEntryRecordTests.StartupLineWithoutEnteredPlayMode_ClosesByTheEnteredRules`（`[Values] bool errorBeforeLine`: 取り込みの行 → `StopObserving` → Error が無ければ `EnteredPlay`、あれば `StartupFailed`。行の時点で保留した Error が `StartupFailed` になる事も見る）、既 `PlayEntryRecordTests.FailureBeforeEnteredPlay_StaysStartupFailed`・`ErrorInsideTheWindow_IsStartupFailed_AndKeepsTheFirstMessage`・`ErrorAfterTheWindow_IsNotAStartupFailure`・`StopObserving_FreezesTheRecord_ButKeepsItReadable`。実 Editor: §5.3 の R2 |
| AC10 | N6: 起動の根は `EnteredPlayMode` を観測し窓の間に失敗の無い Play だけに 1 回書く。照合の欄の `unconfirmed` は根を止めない。起動の行だけで入場済みにした record と食い違いの record は根を書かない。2 つの閉じ口は同じ判断を通り、2 度書かない | EditMode | 変 `ContentRetentionHostTests.LaunchedRoot_IsWrittenOnlyWhenObservationEndsEntered` に TestCase を足す: `startupLineOnly`（起動の行 → `StopObserving` → 根なし）、`enteredUnconfirmed`（候補あり、一致する登録の行、要求時解決の行なし、`MarkEnteredPlay`、`StopObserving` → 根 1 件）、`overlayMismatch`（根なし）。既存の `closedTwice` が 2 度書かない事を持つ（根を返すのは観測を閉じたその 1 回の `StopObserving` だけ）。interceptor の `CloseObservation` を `ContentRetentionHost.MarkLaunched(PlayEntryRecord.StopObserving())` にする 1 行は、`EnteredEditMode` の配線（`PlayEntryInterceptor.cs:216`）と同じ形で、差分を読んで確かめる（§5.2 の残り） |
| AC9 | S4: summary を直す。上書きの key を明示設定から落とさない | 差分を読む・EditMode | 既 `PlayEntryLocalEditsDecisionTests.ExplicitSettingKeys_AreTheModeKeysPlusTheOverlayKeys` |

時点の曖昧な所の合格例・不合格例:

- AC3: 合格は「登録の行の直後の欄が空、閉じた後が `unconfirmed`」。不合格は「行の直後に `matched` で、Error の後に `unconfirmed` へ戻す」（一時でも一致を名乗る）。
- AC5: 合格は「未入場の Error の後の状態が `Planned`、閉じた後が `NotEntered`、Console に `state=StartupFailed` の行が 1 度も出ない」。不合格は「閉じた後の状態は `NotEntered` だが、途中で `state=StartupFailed` の Warning を出した」。
- AC6: 合格は「`enteredFirst` が真なら閉じない、偽なら idle でない tick の後の最初の idle の tick で 1 回」。不合格は「引き取った直後の tick で idle を見ずに閉じる」。
- 照合の欄の優先（§2.4 の表）: 一致する登録の行を見て `EnteredPlayMode` が来ずに閉じた Play は、登録の行が入場の観測なので「閉じる時: 入場済み」の行に当たり `unconfirmed`（合格）。「閉じる時: 未入場」の行に当てて空にするのは不合格。

### 2.6 ここでは答えない問いと所有する後続、スライス分割の判断

- **Q1 Play に入った Play の移行の間の Editor の Error。** `ExitingEditMode` から BeforeSceneLoad までに Editor が出した Error（例: Play の移行の間の `eval` の timeout の Error）は、Play に入った Play では今どおり起動の失敗に数える。区別には「Error がアプリの起動の中で出たか」を Unity の状態（`Application.isPlaying` など）で見分ける必要があり、その状態の時点の意味は実測していない。record の `firstFailure` は実際の文を持つので、読み手は判断できる。S5-c の A1 が読み口の欄（起動の失敗の出所）を決める時に拾うかを決める入力にし、Phase D の harvest で program §8（未確認）に書く。
- **Q2 表示。** `NotEntered`・`unconfirmed` と、観測した base の revision・path の欄を窓と GameView でどう見せるか、Console の 1 行の形。照合の欄が空の時に「対象外」と「未確定」を見分けて見せる事（目的レビューの指摘。policy の欄から導ける）。S5-c（読み口の全ての欄が表示に出る事を機械で確かめる gate がある）。
- **Q3 起動の順への依存。** 照合は「要求時解決の行は install の後」に依る。S4-4b-11 が単位の登録の順を変えるなら、その A1 が record の照合を一緒に直す。今の順は §1 の現況の行番号。
- **Q4 path の規則の 1 か所化。** §2.1 の妥協の撤去。S5-b か S5-d。
- **Q5 reload を挟んだ時の複製の後始末。** 引き取った閉じは今の in-domain の閉じと同じく `ReleaseSnapshot` を呼ぶ。reload の後の `PlaySnapshotSession` の解除が複製を消すか、record の `copiesRemoved` を書くかは見ていない（record の欄は空のまま）。S5-c の読み口が欄の未確定を表示する時に拾う。
- **スライス分割の判断:** 分割しない。契機の「独立した変更理由の混在」を検討した: 照合（AC1〜AC4）と寿命（AC5〜AC8）は別の経路だが、どちらも「record が観測した事だけを言う」という同じ変更理由で、同じ file（`PlayEntryRecord`）の同じ観測の関数（`ObserveLog`・`MarkEnteredPlay`・`StopObserving`）を触る。分けると同じ関数を 2 回変え、両方の間の非退行を 2 回取る。高リスクの未知の複数もない（実機の未知は §5.3 の 2 つで、どちらも寿命の側）。

### 2.7 判定定義と停止規則

- GO: §2.3 の不変条件と成立条件の全てを §2.5 の AC で示し、判定必須テスト（§5.1）が全て XML に在って `Passed`、誤った実装の patch（§5.2）が全て名指しの test を赤にし、T3 の R1・R2 の原記録が §5.3 の期待と合う。
- NO-GO: どれかの AC の不成立、patch の名指しの test が赤にならない、R1・R2 の期待と違う観測、または不変条件を破る順序が見つかった。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし
- 本文へ転記した実装制約: 新規・編集する `.cs` は先頭に `#nullable enable`（対象の 4 file は既に持つ）。Unity 側で `record` を使わない。Editor の code は Editor assembly のまま（`SampleGame.DependOnAll.Editor`）。asmdef の参照を足さない。test で `Task.Delay` / `Thread.Sleep` を使わない（時刻は引数で注入する、今の test と同じ）。破棄されうる `UnityEngine.Object` に `?.`・`??` を使わない（今回の変更は `UnityEngine.Object` を扱わない）。`PlayEntryState` の既存の値と順を変えない（末尾に足す）。参照 0 を削除理由にしない。
- 未決事項: なし

## 3. 責務マップ

| file（行数は base） | 責務と変更 | 所有者・寿命 | 依存・公開面 | 予想増分 |
|---|---|---|---|---|
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayEntryRecord.cs`（574） | record の状態の遷移。`PlayEntryState` に `NotEntered`。Record に観測した登録の base の revision と path の 2 欄。`ObserveLog`: 未入場の Error を保留、登録の行は照合の関数へ渡して食い違いだけを書き、要求時解決の行で `matched`、`mismatch` を上書きしない。`MarkEnteredPlay`: 保留した Error で `StartupFailed`。起動の行を見た印を足し、入場（`EnteredPlayMode` か起動の行）で保留した Error を起動の失敗にする。`StopObserving`: 未入場は `NotEntered`、入場済みで一致の行だけなら `unconfirmed`、食い違いの後は観測の欄を変えない。`IsAwaitingPlay(Document?)` を足す（observing で `EnteredPlayMode` 未観測）。`LaunchOf` に「`EnteredPlayMode` を観測した」（`enteredPlayTime > 0`）を足す（今の `EnteredPlay` は全てこれを満たすので、既存の根の判断は変わらない。N6） | record の値は `SessionState`（Editor の process の寿命。今と同じ） | internal のまま。新しい依存なし | +65（約 640） |
| 新 `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayEntryOverlayCheck.cs` | 登録の行の読み（`identity=`・`baseRevision=`・行末までの `path=`）と、計画との照合の純粋な関数。path の規則は Runtime の `ContentRevisionGate.TryNormalize` と同じ（絶対 path、`GetFullPath`、末尾の区切りを落とす、Windows は大小文字を区別しない） | 状態を持たない static | internal。`System.IO` だけ | +70 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayEntryTransaction.cs`（445） | 素通りの `PublishPlanned` でも Play の待ちを持つ。`ResumeAwaitingPlay()`（新しい domain が前の domain の待ちを引き取る）。素通りの待ちの印は `PublishPlanned` の前に立てる（A-08）。相 `WaitingForTick` の間は押下の facts を持ち、`OnBeforeAssemblyReload` が計画と facts を返し、判定の tick の収集が失敗した時の `PublishBlocked` にも押下の facts を使う（A-01）。待ちが残ったまま次の押下の `ExitingEditMode` が来たら（入口自身の再入でない時）、前の待ちを先に確定してから受ける（外部 P2） | transaction（domain の寿命。今と同じ） | internal。`IsEntryIdle` は素通りの押下と引き取りの後も、Play に入るか最初の idle の tick までは偽になる（読み手は取得の依頼の処理と窓の `Acquire content`。素通りの押下の間は Play の移行中なので今も待つ。reload の後の引き取りでは、Play に入らなかった時に最初の idle の tick まで 1 tick 遅れるだけ。`ContentAcquireRequests.cs:316-317`、`PlayEntryWindow.cs:71`） | +25 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayEntryInterceptor.cs`（384） | static constructor で `PlayEntryRecord.IsAwaitingPlay` なら `ResumeAwaitingPlay()`。`OnBeforeAssemblyReload` が facts を `MarkBlocked` に渡す。`CloseObservation` の port を `ContentRetentionHost.MarkLaunched(PlayEntryRecord.StopObserving())` にし、`EnteredEditMode` と同じ判断を通す（外部 P1） | 今と同じ | 今と同じ | +6 |
| `unity/Assets/SampleGame/DependOnAll/Editor/Build/PlayEntryDecision.cs`（493） | `PlayEntryConfigLayer` の summary の 2 行だけ | — | — | ±0 |
| test 4 file（`PlayEntryOverlayRecordTests`（139）・`PlayEntryRecordTests`（348）・`PlayEntryTransactionTests`・`PlayEntryAcquisitionTransactionTests`）と `ContentRetentionHostTests`（503） | §2.5 の新・変 | — | `SampleGame.Tests.Editor`（Runtime の internal を見られる） | +230 |
| 新 `tools/s5a-play-record.ps1` | §5.3 の R1・R2 の driver（実機の検証の scenario の基盤の上の case と eval の code だけ） | run ごと | `tools/Harness/Scenario.psm1` | +200 |
| Console の 1 行を待つ既存の driver（`tools/s43c-acquire-triggers.ps1:624`、`tools/s43c2-cache-repair.ps1:244`、`tools/s43c3-cache-retention.ps1:250`、`tools/s43d-base-selection.ps1:385`、`tools/s43b2-lan-cross-machine.ps1:653`、`tools/s43b4-lan-outage.ps1:341`、`tools/s44b8-samplegame-overlay-play.ps1:83` ほか。正規表現は `state=(EnteredPlay\|Blocked\|StartupFailed)`） | 変えない。理由: どの case も Play に入る押下を前提にし、入らなかった押下はどの読みでもその case の失敗である。変更の後は Error を伴って入らなかった押下が `StartupFailed` で早く終わらず上限まで待つが、合否は変わらない（今も Error の無い未入場は行を出さずに上限まで待つ）。完了したスライスの証拠の道具を、このスライスの都合で書き換えない | — | — | 0 |

- **変える既存 test と理由:** `BeforeReload_WhileWaitingForTheTick_ReturnsThePlan_AndTheClosedTransactionDoesNothingAfterwards` は `OnBeforeAssemblyReload` の戻り値が計画と facts の組になるので読み方だけを変える（assert の中身は変えない）。`LaunchedRoot_IsWrittenOnlyWhenObservationEndsEntered` は TestCase `notEntered` を足すだけ（既存の case は変えない）。他の既存の test は変えずに通る事を期待する（`PlannedOverlay_MatchingRegistration_IsMatched` は既に要求時解決の行を流している）。
- **行数の警報:** `PlayEntryRecord.cs` は既に 500 行を超える。分割しない。理由: 増分は約 8% で、照合の読みと比較は新しい file へ出す。record の型・観測・Console の 1 行の 3 つの役目の分け方は、S5-c が読み口を作る時に決める（S5-c の gate は読み口と表示を分ける）。今分けると S5-b・S5-c が同じ行を 2 度動かす。他の file は 500 行・50% の警報に当たらない。
- **配置の理由:** `PlayEntryOverlayCheck` は record と同じ assembly・folder に置く。照合は record の欄を作る規則で、record の外の利用者がいない。Framework の `ContentOverlayPlayConfig`（public）に置く案は公開面を増やすので採らない（S5-a は公開面を変えない。§2.1 の撤去の条件）。

## 4. 実装計画

- 変更対象: §3。
- 順序: (1) `PlayEntryOverlayCheck` と AC1・AC2 の test → (2) record の照合（AC3・AC4）→ (3) record の寿命（`NotEntered`、保留した Error、`IsAwaitingPlay`。AC5・AC8 の EditMode）→ (4) transaction と interceptor（AC6・AC7）→ (5) summary（AC9）→ (6) T1 → (7) driver（R1・R2）と動作確認。
- Phase B から Phase A へ差し戻す条件: Runtime・Framework の code や log の文言を変えないと条件を満たせない。公開面・asmdef を変える必要が出た。`PlayEntryState` の既存の値を変える必要が出た。素通りの Play に待ちを持たせると既存の判定・取得の test の期待（呼ぶ port の列）が変わる（その時は期待を変えずに済む形を A で決め直す）。R2 で Domain Reload が有効な Play の reload の後に idle の tick が来た（引き取りの条件を決め直す）。
- 対象外を維持する方法: Runtime の file・`OneStarMaker/` の下を触らない（`git diff --name-only` を B の出口で見る）。判定表・取得・上書きの段・候補の code を触らない。表示（`PlayEntryWindow`・Toolbar）の code を触らない（新しい状態は今の文字列の表示で出る）。

## 5. テストとレビュー計画

### 5.1 テストの段

- 単体テスト: `PlayEntryOverlayCheck` の表（読みと比較）、record の遷移（時刻は引数で注入）、transaction の port の列（偽の port）。
- 差し戻し中の起点 `-Filter`: `SampleGame.Tests.Editor.Build.PlayEntryRecordTests;SampleGame.Tests.Editor.Build.PlayEntryOverlayRecordTests;SampleGame.Tests.Editor.Build.PlayEntryTransactionTests;SampleGame.Tests.Editor.Build.PlayEntryAcquisitionTransactionTests;SampleGame.Tests.Editor.Build.PlayEntryLocalEditsTransactionTests;SampleGame.Tests.Editor.Build.PlayEntryUnitTransactionTests;SampleGame.Tests.Editor.Build.PlayEntryLocalEditsDecisionTests;SampleGame.Tests.Editor.Build.PlayEntryDecisionTests;SampleGame.Tests.Editor.Build.ContentRetentionHostTests`（変えた型・member を参照する test。transaction の port の列を見る test は素通りの待ちの影響を受けうるので入れる。B は検索で足してよい）。
- 判定必須テスト: §2.5 の表の test の限定 run（上の filter と同じ）と、§5.3 の R1・R2。全 EditMode 回帰は含めない。
- 全回帰ゲートの適用除外: なし。実行条件は `pwsh tools/run-tests.ps1 -WithGraphics`（空 filter）を最終の head で 1 回。

### 5.2 誤った実装の patch（A3 で凍結する。patch の本体は判定 C が言明から書く）

| patch | 言明（製品の code に入れる誤り 1 つ） | AC | 名指しの test |
|---|---|---|---|
| P1 | 照合を identity だけに戻す（base の revision と path を比べない） | AC2 | `PlannedOverlay_DifferentBaseRevision_IsMismatch`、`PlannedOverlay_DifferentPath_IsMismatch` |
| P2 | 3 つが一致した登録の行で直ちに `matched` にする（要求時解決の行を待たない） | AC3 | `PlannedOverlay_RegisteredButStartupFailsBeforeResolution_IsNeverMatched` |
| P3 | 登録の行の分岐が `mismatch` の欄を書き直せる（今の書き方に戻す） | AC4 | `Mismatch_IsNotClearedLaterInTheSamePlay` |
| P4 | 未入場の Error で直ちに `StartupFailed` にする（保留しない） | AC5 | `NotEnteredPlay_ClosesAsNotEntered_AndLaterErrorsDoNotChangeIt` |
| P5 | 閉じを外す: `StopObserving` が未入場の `Planned` を `Planned` のまま閉じる | AC5 | `NotEnteredPlay_ClosesAsNotEntered_AndLaterErrorsDoNotChangeIt` |
| P6 | 素通りの `PublishPlanned` で Play の待ちを持たない | AC6 | `PassThroughPlanned_NotReachingPlay_ClosesOnTheNextIdleTick` |
| P7 | `ResumeAwaitingPlay` が何もしない | AC6 | `ResumedAwaitingPlay_ClosesOnceOnTheFirstIdleTick_UnlessPlayWasEntered` |
| P8 | path を ordinal の完全一致で比べる | AC1 | `PlannedOverlay_SamePathInAnotherSpelling_IsMatched` |
| P9 | `path=` を空白で切って読む | AC1 | `PlannedOverlay_SamePathInAnotherSpelling_IsMatched`（空白を含む path の case） |
| P10 | `OnBeforeAssemblyReload` が押下の facts を返さない（null） | AC7 | `BeforeReload_WhileWaitingForTheTick_ReturnsThePressFacts` |
| P11 | `ExplicitSettingKeys` から上書きの 2 key を落とす（「3 key」の文に code を合わせる誤り） | AC9 | `ExplicitSettingKeys_AreTheModeKeysPlusTheOverlayKeys` |
| P12 | `StopObserving` の補いが入場を見ずに、上書きを計画した未入場の record を `mismatch` にする（A-03 (a)） | AC5 | `NotEnteredPlay_ClosesAsNotEntered_AndLaterErrorsDoNotChangeIt`（`overlayPlanned` の case） |
| P13 | 閉じる時に欄が空なら、登録の行を見たかを見ずに `unconfirmed` にする（A-03 (b)） | AC2 | `PlannedOverlay_EnteredWithoutAnyStartupLine_IsMismatchAtClose` |
| P14 | 判定の tick の収集が失敗した時に、押下の facts を使わず null で `PublishBlocked` する（A-01） | AC7 | `TickReadFailure_BlocksWithThePressFacts` |
| P15 | `IsAwaitingPlay` を `state == Planned` だけで判定する（A-04） | AC6 | `IsAwaitingPlay_OnlyForAnObservingRecordThatHasNotEnteredPlay` |
| P16 | 起動の行を入場の観測にしない（`EnteredPlayMode` だけで入場を決める） | AC8 | `StartupLineWithoutEnteredPlayMode_ClosesByTheEnteredRules` |
| P17 | `LaunchOf` が `EnteredPlayMode` の観測を見ない（状態の文字列だけで根を返す。外部 P1） | AC10 | `LaunchedRoot_IsWrittenOnlyWhenObservationEndsEntered`（`startupLineOnly` の case） |
| P18 | 待ちが残ったままの次の押下で、前の待ちを確定しない（外部 P2） | AC6 | `NextPress_WhileAPreviousWaitRemains_SettlesThePreviousWaitFirst` |
| P19 | 照合の途中（一致する登録を見た事）を static に持ち、record から読まない（外部 P3） | AC4 | `PendingRegistrationInTheSavedRecord_IsMatchedByTheResolutionLine` |
| P20 | 一致する登録の行の分岐が欄を空に戻す（`matched` の後の同じ登録の再観測で証拠を消す。外部 P3） | AC4 | `Matched_ThenSameRegistration_StaysMatched_ThenADifferentOne_IsMismatch` |

program が名指しした 2 つの誤り（照合を identity だけに戻す、閉じを外す）は P1 と P5（閉じの別の形が P6・P7・P12）。

- **patch で検出しない所（残り）:** interceptor の 3 つの配線（static constructor の引き取りの呼び出し、`OnBeforeAssemblyReload` の facts の受け渡し、`CloseObservation` から根の口への受け渡し）は EditMode で呼べない。根の口への受け渡しを外す誤りは、今は idle の閉じで根を返す record が無い（`EnteredPlayMode` を観測した Play は待ちが消えて idle の閉じに来ない）ので結果を変えず、2 つの口の形を揃える変更として発見 C が差分を読む。引き取りの呼び出しを外す誤りは R1 が検出する。facts の受け渡しを外す誤りは、発見 C が差分の 1 行を読んで確かめ、test では検出しない（R1 に足すと Play と reload の実機の case が 1 つ増え、同じ配線の形の `CloseInterruptedWait` は S4-3c の実機で確かめてある）。
- **誤った実装でも通る test にしないための点検（A1 の自己点検と A2 の A-03 の反映）:** AC3 は行の直後と閉じた後の両方を assert する（閉じる時に直す誤りを通さない）。AC5 は Console の行を test の中で購読して型ごとに数え、上書きを計画した押下も流す（最後に直す誤りと、補いが入場を見ない誤りを通さない）。AC6 は idle でない tick を挟み、`enteredFirst` の両方を流す（idle を見ない誤りと、入った Play を閉じる誤りを通さない）。AC1 の規則の test は Runtime の規則との一致を表で見る（片方だけ直す誤りを通さない）。既存の `PlannedOverlay_MatchingRegistration_IsMatched` は要求時解決の行を流すので、P2 の誤りでも通る。P2 を検出するのは AC3 の新しい test だけで、そのため名指しする。既存の `PlannedOverlay_WithoutTheRegistrationLine_IsMismatch` は要求時解決の行で `mismatch` が決まるので P13 を検出しない。P13 には行を 1 つも流さない新しい test を充てる。

### 5.3 EditMode で閉じる物と実機（T3）

| 条件 | EditMode | 実 Editor が要る理由 |
|---|---|---|
| AC1〜AC5、AC7、AC9 | 全て | 要らない。照合と遷移は log の文と通知の順の関数で、起動の行の順は code の事実（§1 の現況） |
| AC6（引き取り） | transaction の側 | interceptor の static constructor が reload の後に record を読んで引き取る配線は、本物の reload でしか走らない → R1 |
| AC8（Domain Reload が有効な Play） | 遷移の側 | reload の後で `EnteredPlayMode` の前に idle の tick が来ないこと（`isPlayingOrWillChangePlaymode` の値）は Unity の振る舞い → R2 |

- **R1 reload の後の引き取り（Domain Reload 無効、この project の既定）。** 担当: 動作確認の実行担当（B の出口）と判定 C の実行担当。環境: 1 台の PC、検証用の checkout 1 つ（実機の検証の scenario の基盤が用意する）、窓のある Editor、Edit mode、経路 Source（Content Directory を登録しないので S4-4d の crash の窓に入らない）。操作: (1) record を消す。(2) 1 つの eval で、押下が残す record と同じ形（state `Planned`、`observing: true`、`enteredPlayTime: 0`、policy の RunPurpose `spring-full`・経路 `Source`）を `SessionState` の `OSM.PlayEntry.Record.v1` に書き、`EditorUtility.RequestScriptReload()` を呼ぶ。(3) log の offset の後の domain の初期化を待つ。(4) Editor が idle になった後に record を読む。(5) `Debug.LogError("[s5a] unrelated error")` を出す eval。(6) record をもう一度読む。観測と合否: (4) の state が `NotEntered`、`observing` が false、log の offset の後に `[PlayEntry] policy: …| record: state=NotEntered` の行が 1 行。(6) の state・`errorCount` が (4) と同じ。保存する証拠: 2 回の record の JSON、offset の後の log の抜粋、driver の summary。合成の record を使う理由: 本物の順（`EnterPlaymode` の要求の後に reload が先に起きる）は Unity の処理の順に依り、毎回起こせない。R1 が確かめるのは、その順が残す record を reload の後の domain が引き取って閉じる配線である。
- **R2 Domain Reload が有効な Play（I4 の非退行）。** 環境: R1 と同じ Editor の process。操作: (1) `EditorSettings.enterPlayModeOptionsEnabled = false`（Unity の既定。Play に入る時に domain を reload する）にして、元の値を保存する。(2) record を消し、経路 Source で `EditorApplication.EnterPlaymode()` を 1 回送る。移行の間は eval を送らない（移行の間の eval は Console に Error を残す）。(3) log の `[PlayEntry] policy: …| record: state=(EnteredPlay|StartupFailed|NotEntered)` の行を待つ。(4) 起動の観測の窓（15 秒）の後に record を読む。(5) `ExitPlaymode` の後に record を読む。(6) 設定を元に戻す。設定の file（`ProjectSettings/EditorSettings.asset`）は (1) の前に `Set-ScenarioFile` で管理する file にし、Cleanup の `Reset-ScenarioFiles` でも戻す（終了 stall・中断で (6) が走らない時に残さない。A-09）。観測と合否: (3) の行が `state=EnteredPlay`、`NotEntered` の行が無い。(4) の state `EnteredPlay`・`observing` が true。(5) の state `EnteredPlay`・`observing` false。保存する証拠: 行、2 回の record、`isPlaying`、設定の前後の値、log の抜粋。
- **未知の操作経路と疎通:** Domain Reload が有効な Play の間の eval の接続の回復（reload の後に eval が通るまでの時間）は、この repo の driver で使った記録が見つからない。未確認。初回確認は動作確認（B の出口の R2 の 1 回）。通らなければ (4) を省き、(3) の行と (5) の record で判定する形を判定 C の前に B へ戻して決める（合否の条件は変えない）。R1 の操作（`SessionState` の書き込み、`RequestScriptReload`、domain の初期化の待ち）は S4-3c の E-C9 と同じ口で、疎通済み。
- **しない実機の検証:** 4 経路の実 Play、Built + local edits の実 Play（照合の成功の経路は既存の S3-4b・S4 の実機の証拠と、行の順が code で変わっていない事で足りる。§1.1）、本物の reload の順の再現、Domain Reload の有無と経路の組。全回帰の追加。
- 人間の判断が必要な条件: なし。
- 高コスト証拠: なし。
- 判定 C の照合 script の方式: 判定 C の offline 実行（R1・R2 の保存した record の JSON と log の抜粋を、上の期待と突き合わせる。機械向けの期待値の file は作らない）。

### 5.4 レビューの担当

- A0/A1 主担当: この session（モデル・ベンダーは §5.5 の記録に書く。将来の固定割り当てではない）。
- A2: 目的レビュー 1 件、アーキテクチャゲート 1 件（同じモデルの別 session でよい。観点と入力を分ける）。
- 独立レビュー・証拠の監査: `省略（risk: normal）`。構造・契約のレビュー（発見 C）、検証（判定 C）、全回帰ゲートは残す。
- 独立性の推奨（別系列）を満たせない場合の記録: `risk: normal` なので推奨の対象外。

### 5.5 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-15。どちらも A1 の主担当と同じモデルの、新しく起動した別の agent。互いの所見と A1 の会話を渡していない。同じ系列なので共通の盲点がありうる）:
  - 目的レビュー: 入力は §1 の目的・利用者の原文だけ（sha256 `e3b5242530340ff4c22b06dd298d961f753ee4386fa6bd66788f63588b1df92b`）。読んだ file はその 1 つと本人が記録した。
  - アーキテクチャゲート: 入力は base `2c1a2447`（`git show` で読み、作業ツリーを使わない）と revision 1 の HANDOFF の固定 copy（sha256 `36af6f541253d6e07927857c6792d29001576a4e456313cfe4c09b39a3fd6a16`。担当が照合した）。阻害 1、重要 2、軽微 6。
- A3 統合担当: A1 の主担当。採否（全て code で根拠を確かめた）:

| 指摘 | 採否 | 反映した所・理由 |
|---|---|---|
| A-01 阻害: 判定の tick の収集が失敗すると、押下の facts を失った `Blocked` が書かれる（N4 の反例） | 採用 | N4 の経路、§2.4、AC7 の新 `TickReadFailure_BlocksWithThePressFacts`、P14、§3。`PlayEntryTransaction.cs:214-220` で確かめた |
| A-02 重要: N3 と §2.4 の食い違いの行が矛盾。`RegisterContentFirst` で登録の行が `EnteredPlayMode` より前に出うる。閉じる時の欄の優先が無い | 採用 | 「入場」を `EnteredPlayMode` か起動の行の観測と定義し（§2.3 の冒頭）、N3 を未入場に限った。§2.4 に起動の行の遷移と、照合の欄の優先順（上から当てる）を書いた。AC8 の新 test、P16、合格例・不合格例 |
| A-03 重要: 補いが入場を見ない誤りと、登録の行を見ずに `unconfirmed` にする誤りを検出する test が無い | 採用 | AC5 に `overlayPlanned` の case、AC2 に新 `PlannedOverlay_EnteredWithoutAnyStartupLine_IsMismatchAtClose`、P12・P13。既 `NoOverlayPlanned_NoRegistration_IsNotAMismatch` を AC1 に名指しした |
| A-04 軽微: `IsAwaitingPlay` の case が無く、`Planned` だけで判定する誤りを通す | 採用 | AC6 の case の列挙、P15 |
| A-05 軽微: 食い違いの後に観測の欄が上書きされ、証拠が消えうる | 採用 | N2、§2.4 の照合の表、AC4 の `errorFirst` |
| A-06 軽微: Console の行の型と数が曖昧 | 採用 | S2 と §2.4（`MarkEnteredPlay` の 1 行は型だけ替える。snapshot の経路の interceptor の行は変えない） |
| A-07 軽微: Console の行を待つ既存の driver が `NotEntered` を待たない | 採用（変えないと決めて理由を書く） | §3 の行。合否が変わらないので道具を変えない |
| A-08 軽微: 素通りの `PublishPlanned` が投げると待ちが残らない | 採用 | §2.4、§3、AC6 の `publishThrows` |
| A-09 軽微: R2 の設定が中断で残りうる | 採用 | §5.3 の R2 |
| A-10 軽微: 大小文字の case は Windows だけ。規則の表の case。行番号 | 採用 | AC1、§1 の現況の行番号 |
| 目的: 3 つの一致と install の先の観測で一致、未観測は未確認。食い違いは片方向。入らなかった押下は入らなかったで閉じ、以後書き換わらない。reload と取得の中断を挟んでも同じ規則。正規化は両側で同じ | 初稿に在る | N1〜N4、S1〜S2、AC1・AC5〜AC7 |
| 目的: record は 1 回の押下に結び付き、閉じた record は他の事象で変わらない | 初稿に在る | N3、§2.4 の最後の行、AC5 |
| 目的: 4 経路で同じ規則。照合の対象でない経路は「一致」と言わず対象外と分かる形 | 一部採用 | 照合は今どおり介入した経路 Built + local edits だけで、他の経路の欄は空（「一致」とは言わない）。対象外と未確定の区別は policy の欄（rule・action・overlay.state）から読み口が導けるので、record に欄を足さず S5-c（読み口）へ送る（§2.6 の Q2） |
| 目的: Console・窓・Toolbar は同じ record の同じ判定を出す | 初稿に在る（今の形） | 3 つとも `PlayEntryRecord` の値から作る。表示ごとの判定を作らない（S5-c） |
| 目的: 作らない物（一致の宣言・食い違いを消す操作、Error の文言からの推測、閉じた record の再判定、install の先の判定、判定の厳しさの設定、Play を跨ぐ履歴、表示ごとの判定、起動の制御経路への包み） | 初稿はどれも作らない | 新しい利用者の入力・操作・設定・保存を足さず、Runtime を変えない（§1 の対象外、§4）。この確認で本文は変えない |

- 外部計画レビュー 1 巡目（PR #298 のコメント、2026-12-15、revision 2・head `2bf92150`。方向は妥当、P1・P2 を凍結の前に反映することを推奨。Runtime の変更・4 経路の実機・追加の全回帰は求めない）。主担当が base `2c1a2447` の code で根拠を確かめた:

| 指摘 | 採否 | 反映した所・理由 |
|---|---|---|
| P1 入場済み・照合未確認の閉じと起動の根の契約。idle の閉じは `StopObserving` の戻り値を捨て、`EnteredEditMode` だけが根の口へ渡す | 採用 | 根は今の契約（`EnteredPlay` のまま終わった）のままにし、`EnteredPlay` を「`EnteredPlayMode` を観測し窓の間に失敗が無い」と定めた（N6）。起動の行だけで入場済みの record は根を書かず、`unconfirmed` は根を止めない（根が守るのは base）。2 つの閉じ口を同じ判断に揃えた（§3）。AC10、P17。`PlayEntryInterceptor.cs:49`・`:216`、`PlayEntryRecord.cs:404-411`、`ContentRetentionHost.cs:158-163` で確かめた |
| P2 待ちが残ったままの次の押下の所有権 | 採用 | 新しい押下を受ける前に前の待ちを確定する（§2.4 の行、§3）。今の入口の「`Proceed` の後の `ExitingEditMode` は新しい押下」の扱いに合わせ、新しい押下を拒む案は採らない（利用者の 2 度目の押下を理由なく止める）。AC6 の新 test、P18。`PlayEntryTransaction.cs:125-166`・`:370-374` で確かめた |
| P3 同じ登録の再観測と、照合の途中を record に置く事 | 採用 | §2.4 の照合の表、AC4 の 2 つの新 test、P19・P20 |
| Q1・Q5・path の規則の共通化を後続へ送る判断に賛成 | — | 変えない |

- 外部計画レビューの修正の差分の確認: 2 巡目（前巡の指摘の解消と修正の差分だけ）を owner が頼むなら受ける。2 巡目の指摘が計画を止められるのは、常時契約か不変条件を破る具体的な順序を示した時だけ（flow.md「計画の外部レビュー」）。
- 目的・利用者の 2 欄は変えていない（目的レビューのやり直しは要らない）。
- 影響する A2 観点の再レビューの要否: revision 2・3 で変えたのは §2.3〜§2.5・§3・§5.2・§5.3 で、目的の欄は変えていない。revision 2 の修正の差分は外部計画レビュー 1 巡目（全体を読んだ）が確かめた。revision 3 の差分（N6、P2 の行、照合の表の 1 行、AC4・AC6・AC10、P17〜P20）は外部の指摘そのものの反映で、A2 のアーキテクチャゲートを別に回さない。
- 照合の試行（phase-a.md）: 対象外。判定 C の照合 script で合成 fixture の期待を凍結しない（R1 の合成の record は実 Editor の入力で、期待は §5.3 の観測の文）。

## 6. Phase B 実装結果

- 担当: 新しい session（Phase A の会話を持たない）。開始の照合: 渡された commit `847db310` と HEAD が一致、作業ツリーは clean、§0 の凍結記録（owner、revision 3）・implementation head `未固定`・票の次担当 B を確かめた。PR #298 の状態ブロックの `引き継ぐ commit` も同じ。
- 変えた file（§3 の責務マップのとおり。Runtime・`OneStarMaker/`・表示の code は触っていない）:
  - `PlayEntryRecord.cs`: `PlayEntryState.NotEntered` を末尾に足した。Record に `sawStartupLine`（EnteredPlayMode の前の起動の行）、`overlayRegisteredBaseRevision`・`overlayRegisteredPath` を足した。`ObserveLog` は未入場の Error を数えて保留し、最初の起動の行で保留した Error を起動の失敗にする。登録の行は 3 つを record に書き、照合の対象で違えば `mismatch`、一致しても欄は変えない。要求時解決の行で、record の欄から一致する登録を計算し直して `matched`。`mismatch` の後は観測の欄も照合の欄も変えない。`MarkEnteredPlay` は保留の Error と食い違いで `StartupFailed`、1 行は Log か Warning の 1 回。`StopObserving` は未入場を `NotEntered`（Log の 1 行、照合の欄は空）で閉じ、入場済みで欄が空なら `unconfirmed`（一致する登録を見た）か `mismatch`、起動の行だけの入場は入場した Play の規則で閉じる。`IsAwaitingPlay` を足し、`LaunchOf` に `enteredPlayTime > 0` を足した。
  - 新 `PlayEntryOverlayCheck.cs`（と `.meta`）: 登録の行の読み（path は行末まで）と、3 つの照合。path の規則は `ContentRevisionGate.TryNormalize` の写し（§2.1 の妥協）。
  - `PlayEntryTransaction.cs`: 素通りの `PublishPlanned` の前に Play の待ちを持つ。`ResumeAwaitingPlay()`。待ちが残った次の押下の `ExitingEditMode`（再入でない）で前の待ちを先に確定する。相 `WaitingForTick` の押下の facts を持ち、`OnBeforeAssemblyReload` が `(Plan, Facts)` を返し、判定の tick の収集の失敗も押下の facts で `PublishBlocked`。
  - `PlayEntryInterceptor.cs`: static constructor の最後で `IsAwaitingPlay` なら引き取る。`OnBeforeAssemblyReload` の facts を `MarkBlocked` へ渡す。`CloseObservation` を `ContentRetentionHost.MarkLaunched(PlayEntryRecord.StopObserving())` にした。
  - `PlayEntryDecision.cs`: `PlayEntryConfigLayer` の summary（3 つの組を `ExplicitSettingKeys` で指す）。
  - test: §2.5 の新・変の test を全て足した（完全名は §2.5 のとおり）。
  - 新 `tools/s5a-play-record.ps1`: R1・R2 の driver（1 つの case `R1-R2`、1 つの Editor の process）。
- B 適応（凍結の範囲の実装詳細。Phase A は再開しない）:
  - `OnBeforeAssemblyReload` の戻り値が組になったので、§3 が名指した test のほかに、戻り値を読む既存の 2 つ（`BeforeReload_InIdleOrWhileAcquiring_ReturnsNoPlan`、`ClosedTransaction_WhileAcquiringWithAnotherBase_NeitherEntersNorStartsNorWritesTheRecord_WhenTheCodeUnloadOutcomeArrives`）も読み方だけを変えた（`Is.Null` を組の null・`.Plan` の null に。assert の意味は変えない）。
  - R2 の設定の file（`ProjectSettings/EditorSettings.asset`）は tracked で、基盤の `Set-ScenarioFile` は ignore される file だけを受ける（`Scenario.psm1` の `Set-ScenarioFile` が拒む）。A-09 の目的（中断で設定を残さない）は、case の `finally` の eval で元の値に戻す事と、Editor の終了を確かめた後の基盤の復元（`Restore-ScenarioCheckout` が tracked の file を HEAD へ戻す）で満たす。終了を確かめられなければ基盤が checkout を隔離する。
  - 凍結の名前の外に足した test（名指しの test は変えない）: `PlayEntryTransactionTests.PassThroughPlanned_ReachingPlay_DoesNotClose`、`PlayEntryTransactionTests.ResumeAwaitingPlay_AfterTheTransactionClosedForReload_DoesNothing`。
  - AC1 の大小文字の case は TestCase の引数 `windowsOnly` で、Windows 以外では `Assert.Ignore` にした。
- T1（head `6f1f1d24` の製品と test。後の `b296e992` は driver だけの変更で T1 の入力に届かない）: 起点 filter に `SampleGame.Tests.Editor.Build.PlayEntryUnitCandidatesTests`（`BeginPlanned` を呼ぶ）を検索で足し、`tools/Harness/watch-unity-run.ps1` 越しに `run-tests.ps1 -Filter <起点 filter>` を 1 回流した。step `passed`・exit 0、Unity は自然終了（停止なし）、XML は total 298・passed 298・failed 0・skipped 0・inconclusive 0。§2.5 の新・変・既の test は全て XML に在って `Passed`（TestCase の数: SamePath 4、規則の表 14、`NotEnteredPlay_…` 4、`LaunchedRoot_…` 9 ほか）。
- 動作確認（Phase B の後。実行担当は B の session なので判定の入力にしない）: `pwsh tools/s5a-play-record.ps1 -RunId <id> -Commit <head> -ERoot <検証用の checkout>`。検証用の checkout は Library のある既存の物（`osm-v` の下）を head へ detached で合わせて渡した（基盤は渡された checkout の HEAD を動かさないので）。
  - 1 回目（head `6f1f1d24`）: R1 は期待どおり。R2 は driver の欠陥: `enterPlayModeOptionsEnabled = false` を送っても読み戻しは `True|1` のままで、Play は「Reload Domain disabled」で入った（Domain Reload の Play になっていない）。B 適応として driver を直した（`b296e992`: options を `None` にして domain と Scene の reload を求める。§5.3 の R2 の手順 (1) の「Unity の既定」の意図は同じ）。
  - 2 回目（head `b296e992`、基盤の record: restore 一致・Editor の終了コード 0・強制なし）:
    - R1: reload の行と `[ContentAcquire] domain initialized` の後、record は `state NotEntered`・`observing false`・RunPurpose `spring-full`・経路 `Source`。offset の後の `[PlayEntry] policy:` の行は `state=NotEntered` の 1 行。`[s5a] unrelated error` の後の record は同じ（errorCount 0）。期待との差なし。
    - R2: 設定は `False|0`（domain の reload あり）に変わり、log に `Reloading assemblies for play mode.` と reload の後の `[ContentAcquire] domain initialized`。record の 1 行は `state=EnteredPlay`、`NotEntered` の行は無い。reload の後の eval は通った（§5.3 の未知の操作経路は疎通）。**期待との差:** 起動の観測の窓の後の record は `StartupFailed`（`exceptionCount 1`・`observing true`・`enteredPlayTime` > 0）、`ExitPlaymode` の後も `StartupFailed`・`observing false`。窓の中の Exception は Unity の `UnityEditor.Search.SearchInit.IndexationOnStartup` → `SearchDatabase.GetDefaultSearchDatabase` の `ArgumentOutOfRangeException` で、Unity Search が domain の reload ごとに予約する索引の処理が Play の reload の後に走った物（log の `ScheduleIndexationOnStartup … IndexOnStartup:True`）。検証用の checkout には `unity/UserSettings/Search.index` が無く（main の checkout には在る）、既定の Search の database が無い事が原因と見られる（未確認）。1 回目（Domain Reload なし）でも同じ Exception が窓の中に出た。設定は `True|1` に戻した。
    - B の分類（2 回目の時点。P2 の対処で 3 回目に解消した）: 実装の欠陥ではない。Editor の Error を入場した Play の窓の中で起動の失敗に数えるのは凍結した N5 と §2.6 の Q1 のとおり。R2 が守る事（Domain Reload の Play を `NotEntered` にしない、`EnteredPlayMode` の前に idle の閉じで閉じない）は観測した。§5.3 の R2 の期待「(4) の state `EnteredPlay`」は、Search の Exception が窓に入る環境では満たされない。検証経路の環境の不備（基盤・観測の側）として記録し、凍結した期待は変えない。判定 C の実行担当が R2 を取る前に、検証用の checkout の Search の索引を用意するか（`Search.index` を置くと全 asset の索引が走る）、この Exception を Q1 の観測として扱うかを決める。製品の code と test は変えない。
- 機械検査: `pwsh tools/contract-audit.ps1` は errors 0・warnings 0。
- T1 の取り直し（外部実装レビューの P1〜P3 の後、head `06127f2a`）: 起点 filter に、変えた `ContentDeliveryPlayBridge` を参照する `ContentDeliveryPlayBridgeTests`・`PublishedDirectoryReceiveTests` を検索で足した。1 回目（`TestResults` の run の `s5a-b-t1-2`）は XML が完成し total 324・passed 324 だったが、runner が `unity.log` を他の process に掴まれて読めず step `failed`・exit 1（不成立として扱う。同じ時刻に別の session の batch の Unity が動いていた。原因は調べていない）。別の session の Unity の終了を待って流し直した 2 回目は step `passed`・exit 0、自然終了、total 324・passed 324・failed 0・skipped 0・inconclusive 0。P1・P3 の test は全て `Passed`。
- 動作確認の 3 回目（外部実装レビューの P1〜P3 の後、head `06127f2a`）: 基盤の record は managed-file（`Search.settings`）→ managed-restore → restore 一致 → Editor の終了コード 0・強制なし。Editor の log の `ScheduleIndexationOnStartup` は全て `IndexOnStartup:False`、`ArgumentOutOfRangeException` は 0 件。終わった後の `Search.settings` は元の `{}`。
  - R1: record は `NotEntered`・`observing false`・RunPurpose `spring-full`・経路 `Source`。`state=NotEntered` の行は 1 行。無関係な Error の後も同じ（errorCount 0）。期待との差なし。
  - R2: 設定は `True|1` → `False|0`（domain と Scene の reload）→ 戻した `True|1`。log に `Reloading assemblies for play mode.`、reload の後の `[ContentAcquire] domain initialized`、record の 1 行 `state=EnteredPlay`。`NotEntered` の行は無い（log 全体で R1 の 1 行だけ）。窓の後の record は `EnteredPlay`・`observing true`・Error 0・Exception 0、isPlaying 真。`ExitPlaymode` の後は `EnteredPlay`・`observing false`。期待との差なし。
- 外部実装レビュー 1 巡目（PR #298 のコメント、2026-12-15、implementation head `b296e992`・PR head `38559046` を読んだ）の採否。B が code で根拠を確かめた:

| 指摘 | 採否 | 反映した所・理由 |
|---|---|---|
| P1 重要: 待ちが残ったままの次の押下で、前の押下の「1 回の Play で戻す」ledger が残る | 採用（B 適応） | 反例は成り立つ: 次の押下の `ExitingEditMode` の時点で `isPlayingOrWillChangePlaymode` が真なので `ContentDeliveryPlayBridge.HandleIdle` は ledger を戻さず、判定は `HasOnePlayLedger` で行 `OnePlayLedger` の素通り（`PlayEntryDecision.cs:248`）になり、新しい押下が前の押下の値で Play に入る。既存の callback の順でこれを排除する証拠は無い。一方で 1 回の ledger は Play As（`PlayAsLauncher`）も置くので、次の押下で 1 回の ledger を無条件に戻すと、押下の直前に Play As が置き直した ledger を消す。そこで bridge が 1 回の ledger に世代（置くたびに新しい値）を持たせ（`OnePlayLedgerGeneration`）、transaction は Play の待ちを持った時の世代を覚え、次の押下で前の待ちを確定する時に、その世代の ledger だけを戻す（`ReleaseOnePlayLedger`、移行中でも戻す）。置き直された ledger と手の ledger は触らない。idle の tick の閉じは今のまま（戻しは `HandleIdle`）。§2.4 の「前の待ちを先に確定する」の行の中身（前の押下の準備を戻す）を ledger まで広げた不具合の修正で、状態の所有者（ledger は bridge）と寿命（1 回の ledger は Play に至らなければ戻る）は変えないので A を再開しない。§3 の責務マップの外の file（`ContentDeliveryPlayBridge.cs`）に internal の 2 つの口と ledger の欄を足した。test: 新 `PlayEntryTransactionTests.NextPress_WhileAPreviousWaitRemains_ReleasesOnlyThePreviousOnePlayLedger`（`[Values] bool replacedBeforeThePress`。ledger を模した fake で、facts と port の列が変わる）、新 `ContentDeliveryPlayBridgeTests.ReleaseOnePlayLedger_RestoresOnlyTheGivenGeneration_EvenDuringTheTransition`・`ReleaseOnePlayLedger_DoesNotTouchAManualLedger` |
| P2 R2 の期待との差は合格に数えない。検証の環境の側の最小の対処で R2 を取る | 採用 | driver が Editor の起動の前に ignore される `unity/UserSettings/Search.settings` を管理する file にして `indexOnEditorStartup = false` を書き、Editor の終了の後に `Reset-ScenarioFiles` で戻す（検証用の checkout の `Search.settings` は `{}` で、`Search.index` が無い）。製品の Error の数え方（N5・Q1）は変えない。動作確認の結果は下 |
| P3 小: AC10 の `closedTwice` が 1 回目の根を捨てている | 採用 | 2 つの閉じをそれぞれ `MarkLaunched` へ渡し、合計 1 件を assert する形にした（§2.5 の名指しの test の中の case の補強。test 名は変えない） |
| 非阻害: AC1 の fixture が Windows の `D:` の絶対 path に依る | 採らない | この repo の Unity 側の検証は Windows だけで行う（path 予算も Windows の Mono の制約）。他 OS の Editor の test を支える時に fixture を実行 OS から組み立てる |
- 未実行: 全 EditMode 回帰（最終の head の全回帰ゲートで 1 回。§5.1）。

## 7. Phase C

### 発見 C（2026-12-15）

- 種別: 発見（構造・契約のレビュー。`risk: normal` で独立レビューは省いた）
- 対象: implementation base `2c1a2447` から head `06127f2a` の差分（commit で固定。作業ツリーは使っていない）。外部実装レビュー 1 巡目の採否（§6）と 2 巡目（PR #298 のコメント、head `06127f2a` を読んで GO）を読んだ
- 使用した evidence bundle の取得案内・状態: 未生成（発見 C は commit の差分と T0・T1 の記録で行った。判定 C が bundle を作る）
- 担当: 新しい session（Phase A・B・動作確認の会話を持たない）。開始の照合: 渡された commit `b8706ff9` と HEAD が一致し作業ツリーは clean、implementation head `06127f2a` は HEAD の祖先で、その後の差分は HANDOFF だけ、PR #298 の状態ブロックの `引き継ぐ commit`・implementation base / head も一致
- 機械検査: `pwsh tools/contract-audit.ps1` は違反なし（exit 0）
- 構造適合:
  - 変えた file は §3 の責務マップと、B 適応の `ContentDeliveryPlayBridge.cs`（P1。ledger の所有者は bridge のまま、internal の口 2 つと ledger の欄 1 つ）。Runtime・`OneStarMaker/`・asmdef・表示の code・公開面は変えていない。新 `PlayEntryOverlayCheck.cs` は `#nullable enable` と `.meta` を持ち、record と同じ Editor assembly・folder（§3 の配置の理由のとおり）
  - path の規則: `PlayEntryOverlayCheck.TryNormalize` は Runtime の `ContentRevisionGate.TryNormalize` の path の部分と同じ手順（rooted の確認、`GetFullPath`、末尾の区切りを落とし root は残す、Windows は大文字化、同じ 3 つの例外で偽）。登録の行の欄の順は `ContentOverlayStartup.FormatRegistered` と同じ
  - 行数: `PlayEntryRecord.cs` 574 → 676（+18%、予想 +65 に対し +102）、`PlayEntryTransaction.cs` 445 → 502（+13%、500 行を越えた）。分けない判断は妥当と見た: 増えた分は record の照合と寿命（§2.1 の同じ変更理由）、transaction の Play の待ちの寿命（待ちの印・待った ledger の世代・押下の facts）で、どれも各 file の既存の責務の中にあり、別の理由で変わる物を混ぜていない。record の分け方は §3 のとおり S5-c が決める
  - 状態の遷移は §2.4 の表と一致: 未入場の Error の保留、起動の行で入場の印と保留した Error の確定、`MarkEnteredPlay` の Log / Warning の 1 行、`StopObserving` の未入場 → `NotEntered`（照合の欄は空）と起動の行だけの入場 → 入場した Play の規則、照合の欄の優先（`mismatch` を保ち観測の欄も変えない、一致は要求時解決の行で、閉じる時の `unconfirmed` / `mismatch`）、照合の途中は record の欄だけから計算、`IsAwaitingPlay` は observing かつ `enteredPlayTime <= 0`、`LaunchOf` は `enteredPlayTime > 0` を見る
  - transaction: 素通りの待ちは `PublishPlanned` の前に持つ、`ResumeAwaitingPlay` は閉じた transaction では何もしない、次の押下の `ExitingEditMode`（`Entering` の再入でない時）で前の待ちを確定してから受ける、相 `WaitingForTick` の押下の facts を reload と tick の収集の失敗に使う。§2.4 と §3 のとおり
  - §5.2 の残り（interceptor の 3 つの配線）を差分で読んだ: static constructor の最後の `ResumeAwaitingPlay()`（record が `IsAwaitingPlay` の時だけ `Transaction.ResumeAwaitingPlay()`、`CloseInterruptedWait` の後）、`OnBeforeAssemblyReload` の facts を `MarkBlocked(facts, plan)` へ渡す、`CloseObservation` が `ContentRetentionHost.MarkLaunched(PlayEntryRecord.StopObserving())`（`EnteredEditMode` と同じ形）。3 つとも凍結した形のとおり
  - B 適応の確認: (1) P1 の ledger の世代は、置き直しと手の ledger を戻さず、待った Play の ledger だけを戻す（`ApplyValues` が置くたびに世代を作り、手の ledger は空）。状態の所有者・寿命を変えないので A 再開に当たらないという §6 の分類に同意する。(2) R2 の driver が §5.3 の (1) の字面（`enterPlayModeOptionsEnabled = false`、設定の file の `Set-ScenarioFile`）から離れた点は、Unity 6000.6 で字面の操作が Domain Reload の Play にならない事と、tracked の file を基盤が HEAD へ戻す事による。R2 が確かめる条件（Domain Reload の Play、観測と合否）は変わらないので、合否の読みは変えない
- 誤った実装の patch の言明（§5.2）の読み: P1〜P20 の全てについて、head の code で、名指しの test が限定 filter に入り、誤りを入れる所へ到達し、結果を assert で観測する経路を確かめた。赤にならないと示せた言明は無い。「確かめられない」と残した言明も無い（読みの経路は PR #298 の発見 C のコメント）。判定 C の patch の run は凍結どおり全件取る
- 現在の問いを阻害する findings: なし
- 後続スライスへ移送する findings: なし
- 実行したテストコマンド: なし（発見 C は Unity を使っていない。T1 は §6 の B の記録）
- 判定必須のうち未実行: 全て（判定 C が取る）
- 未確認事項: なし（実機の振る舞いは判定 C の R1・R2）

### 判定 C

- 種別: 判定（2026-12-16）。対象は implementation base `2c1a2447` / head `06127f2a`。run を取った head は `63e6069d`（発見 C の記録 commit。head との差分は HANDOFF だけ）。T3 の検証用の checkout は `06127f2a`
- 担当: 新しい session（Phase A・B・動作確認・発見 C の会話を持たない）。判断担当と実行担当を同じ session が行った（実装の session ではない）。モデルは計画・実装・発見 C と同じ系列なので、共通の盲点がありうる。開始の照合: 渡された commit `63e6069d` と HEAD が一致し作業ツリーは clean、implementation head `06127f2a` は HEAD の祖先で、その後の差分は HANDOFF だけ、PR #298 の状態ブロックの `引き継ぐ commit`・implementation base / head も一致。PR の timeline の新着は発見 C のコメントまで
- 使用した evidence bundle の取得案内・状態: §0 の bundle 2（ローカル固定済み（未昇格））
- 判断担当の固定物（Git 外の `TestResults/judge-c-s5a/`。file の一覧と SHA-256 は同じ directory の `manifest.txt`。bundle に入れた）:
  - `patches/P1.patch`〜`P20.patch`: §5.2 の言明から書いた誤った実装の patch。生成は `script/make_patches.py`（implementation head の blob を `git show` で読み、言明の誤りを一意な置換で入れる。一意でなければ止まる）。20 本とも HEAD の作業ツリーに `git apply --check` が通った。誤りを入れる所: P1 `PlayEntryOverlayCheck.Matches` を identity だけ、P2 `ObserveRegistration` の一致で直ちに `matched`、P3 `ObserveRegistration` の食い違いの後の guard を外す、P4 `ObserveLog` の未入場の保留を外す、P5 `StopObserving` の未入場で `NotEntered` を書かない、P6 素通りの `BeginAwaitingPlay` を外す、P7 `ResumeAwaitingPlay` の `BeginAwaitingPlay` を外す、P8 `SamePath` を ordinal の比較、P9 `Parse` の path を空白で切る、P10 `OnBeforeAssemblyReload` の facts を null、P11 `ExplicitSettingKeys` を `ModeKeys` だけ、P12 `StopObserving` の補いを入場の判定の前に置く、P13 閉じる時の空の欄を常に `unconfirmed`、P14 tick の収集の失敗で `facts` だけを渡す、P15 `IsAwaitingPlay` を `state == Planned` だけ、P16 `HasEntered` を `enteredPlayTime > 0` だけ、P17 `LaunchOf` の `enteredPlayTime` の確かめを外す、P18 次の押下の前の待ちの確定を外す、P19 照合の途中を static（`BeginPlanned` で戻す）に持ち要求時解決の行が static を読む、P20 一致する登録の行で欄を空に戻す
  - `run-limited-and-patches.ps1`: 限定 run と patch の run の列。clean の確かめは内容の比較（S4-3b-4 の判定 C の版 2 と同じ。`core.autocrlf=true` の checkout）
  - `script/check_runs.py`（見張りの summary・step・XML の読み）、`script/judge_s5a.py`（§5.3 の照合 script。判定 C の offline 実行。driver の `scenario-run.json`・`driver.jsonl`・`evidence/R1-R2/<試行>/` だけを読み、通信・資格情報に触れない）
- **実行したコマンド**（worktree の root、sandbox 外の pwsh）:
  1. `pwsh -NoProfile -File TestResults/judge-c-s5a/run-limited-and-patches.ps1` — 限定 run と、P1〜P20 を 1 本ずつ当てた限定 run を `tools/Harness/watch-unity-run.ps1` 越しに順に流し、patch を毎回戻した（21 run、2026-12-15 23:42〜12-16 0:47）。filter は §5.1 の起点 filter に §6 の T1 で足した 3 class（`PlayEntryUnitCandidatesTests`・`ContentDeliveryPlayBridgeTests`・`PublishedDirectoryReceiveTests`）を加えた 12 class（`;` 区切り）。`-WithGraphics` は付けない（§5.1 は全回帰ゲートにだけ求める）。最後の行は `PATCHES_DONE`、`CHANGED_AFTER` は空。終わった後の作業ツリーの 2 file の ` M` は改行だけ（`git diff HEAD` は空、`git hash-object` が HEAD の blob と同じ）で、`git checkout --` で戻した
  2. `pwsh -NoProfile -File tools/s5a-play-record.ps1 -RunId judge-c1 -Commit 06127f2a417e2ad700951686b03c578019f00d06 -ERoot D:\repositories\unity\osm-v\s44b3-X` — T3 の R1・R2（B 以外の実行担当の取得。§6 の動作確認の観測は判定の入力にしない）。driver の終了コード 0
- **限定 run（patch なし）:** 見張りの exit 0、`forcedStop` 偽、step `passed`・exit 0、Unity の自然終了（exit 0）、compile error 0。XML は total 324・passed 324・failed 0・skipped 0・inconclusive 0。§2.5 の AC1〜AC10 の test は全て XML に在って `Passed`（case の数: `SamePath…` 4、`OverlayPathRule…` 14、`NotEnteredPlay…` 4、`LaunchedRoot…` の `notEntered`・`startupLineOnly`・`enteredUnconfirmed`・`overlayMismatch`・`closedTwice` 各 1 ほか）
- **誤った実装の patch の run:** 20 run とも見張りの exit 0・`forcedStop` 偽・XML 完成・324 件実行・compile error 0・Unity の自然終了で、step は `failed`。名指しの test が `Failed` にならない patch は無い。赤の理由は XML の message で言明と合う:

  | patch | Failed（324 件中） | 名指しの test の Failed | 赤の理由（XML の message） |
  |---|---|---|---|
  | P1 | 2 | `PlannedOverlay_DifferentBaseRevision_IsMismatch`、`PlannedOverlay_DifferentPath_IsMismatch` | 期待 `mismatch`、実際は空 |
  | P2 | 2 | `PlannedOverlay_RegisteredButStartupFailsBeforeResolution_IsNeverMatched` | 「行の直後は一致と言わない」に `matched`。名指しの外は `LaunchedRoot_…` の 1 case |
  | P3 | 2 | `Mismatch_IsNotClearedLaterInTheSamePlay` の 2 case | 観測の欄が後の一致する行の値（overlay-1）に書き換わった |
  | P4 | 3 | `NotEnteredPlay_…` の `errorBeforeClose` 真の 2 case | 未入場の Error の後の状態が `StartupFailed`（期待 `Planned`）。名指しの外は `StartupLineWithoutEnteredPlayMode_…` の 1 case |
  | P5 | 5 | `NotEnteredPlay_…` の 4 case | 閉じた後が `Planned`（期待 `NotEntered`）。名指しの外は `IsAwaitingPlay_…` |
  | P6 | 3 | `PassThroughPlanned_NotReachingPlay_ClosesOnTheNextIdleTick` の 2 case | 素通りの待ちの間に入口が idle と言う。名指しの外は `NextPress_…SettlesThePreviousWaitFirst` |
  | P7 | 2 | `ResumedAwaitingPlay_…` の 2 case | 引き取った待ちの間に入口が idle と言う |
  | P8 | 13 | `SamePath…` の 3 case（`/` の向き・末尾の `\`・大小文字） | 期待 `matched`、実際 `mismatch`。空白を含む path の case は綴りが同じなので通る。名指しの外は `OverlayPathRule…` の 10 case |
  | P9 | 1 | `SamePath…` の空白を含む path の case | 読んだ path が `D:\content` で切れた |
  | P10 | 1 | `BeforeReload_WhileWaitingForTheTick_ReturnsThePressFacts` | facts が null |
  | P11 | 5 | `ExplicitSettingKeys_AreTheModeKeysPlusTheOverlayKeys` | index 9 から値が違う。名指しの外は `E3_OnlyOverlayKeysWithoutMode_…` の 4 case |
  | P12 | 2 | `NotEnteredPlay_…` の `overlayPlanned` 真の 2 case | 閉じた record の照合の欄が `mismatch`（期待は空） |
  | P13 | 1 | `PlannedOverlay_EnteredWithoutAnyStartupLine_IsMismatchAtClose` | `(unconfirmed, EnteredPlay)`（期待 `(mismatch, StartupFailed)`） |
  | P14 | 1 | `TickReadFailure_BlocksWithThePressFacts` | `PublishBlocked` の facts が null |
  | P15 | 1 | `IsAwaitingPlay_OnlyForAnObservingRecordThatHasNotEnteredPlay` | 食い違いの `StartupFailed` で偽 |
  | P16 | 2 | `StartupLineWithoutEnteredPlayMode_ClosesByTheEnteredRules` の 2 case | 起動の行だけの Play が `NotEntered` |
  | P17 | 1 | `LaunchedRoot_…("startupLineOnly")` | 起動の根が書かれた |
  | P18 | 3 | `NextPress_WhileAPreviousWaitRemains_SettlesThePreviousWaitFirst` | port の列に前の待ちの `Release`・`Close` が無い。名指しの外は `NextPress_…ReleasesOnlyThePreviousOnePlayLedger` の 2 case |
  | P19 | 1 | `PendingRegistrationInTheSavedRecord_IsMatchedByTheResolutionLine` | 期待 `matched`、実際 `mismatch` |
  | P20 | 1 | `Matched_ThenSameRegistration_StaysMatched_ThenADifferentOne_IsMismatch` | 同じ登録の再観測で欄が空になった |

- **T3（run `judge-c1`、commit `06127f2a`、照合は `python -I script/judge_s5a.py <run root> <head>` → `judge-t3.json`）:** 基盤の record は managed-file（`Search.settings`）→ Editor の終了（signal・終了コード 0・強制なし）→ managed-restore → restore 一致（status・HEAD・index）、`case-end` の `base=ok`。Editor の log の `ScheduleIndexationOnStartup` は全て `IndexOnStartup:False`、`ArgumentOutOfRangeException` は 0 件
  - R1: 合格。reload の行（`Reloading assemblies due to reload request.`）と `[ContentAcquire] domain initialized` の後、(4) の record は `state NotEntered`・`observing false`・RunPurpose `spring-full`・経路 `Source`。offset の後の `[PlayEntry] policy:` の行は `state=NotEntered` の 1 行だけ。(5) の `[s5a] unrelated error` の後の (6) の record は同じ（`NotEntered`・errorCount 0）
  - R2: 合格。設定は `True|1` → `False|0`（domain と Scene の reload）→ 戻した `True|1`。log に `Reloading assemblies for play mode.` と reload の後の `[ContentAcquire] domain initialized`。(3) の行は `state=EnteredPlay`、`NotEntered` の行は無い。(4) の record は `EnteredPlay`・`observing true`・Error 0・Exception 0、`isPlaying` 真。(5) の `ExitPlaymode` の後は `EnteredPlay`・`observing false`
  - 照合 script の確かめ: 合成の期待は凍結していない（§5.5 の最後の行）。原記録へ当てた後に、R1 の (4) の状態と R2 の (5) の状態を書き換えた複製（`synthetic-neg/`）へ当て、3 つの確かめが不合格になる事を見た
- **判定 C の結論: GO。** §2.5 の AC1〜AC10 が成り立つ（AC1〜AC5・AC7・AC9・AC10 は限定 run と P1〜P5・P8〜P14・P17・P19・P20 の赤、AC6 は限定 run と P6・P7・P15・P18 の赤と R1、AC8 は限定 run と P16 の赤と R2）。§5.2 の残り（interceptor の 3 つの配線）は発見 C が差分で読み、引き取りの呼び出しは R1 が示した。§2.3 の N1〜N6 を破る順序は見つかっていない。§2.7 の停止規則により GO で終える
  - 現在の問いを阻害する指摘: なし。後続へ移送する指摘: なし
  - 検証の後に head が変わった場合の再利用: なし（判定の後に製品は変わっていない）
  - run の head はローカル tag `evidence/s5-a-play-record-truth/1`（`63e6069d`）で残す
  - 全回帰ゲート: `通過（d30b9a14）`（下の「全回帰ゲート」）。独立レビュー・証拠の監査: `省略（risk: normal）`
- 判定 C の後に PR #298 に外部の確認（2026-12-15T22:27Z、PR head `d30b9a14` を読んだ）が届いた: GO、追加の修正・再レビューの要求なし。全回帰ゲートの後に harvest する事を求めた。突き合わせる指摘は無い

### 全回帰ゲート

- **全回帰ゲート（2026-12-16、検証の側の実行担当。判定 C と同じ session。実装の session ではない）: `通過（d30b9a14）`。**
- head `d30b9a14`（判定 C の記録 commit。implementation head `06127f2a` との差分は HANDOFF だけ）。開始の前に Unity の process が無い事と `git diff HEAD` が空である事を確かめた
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <worktree>/TestResults/gate-s5a`（空 filter、`withGraphics: true`）
- 結果: step `passed`・`exitCode` 0、XML の root の result `Passed`、total 4269・passed 4212・failed 0・skipped 57・inconclusive 0、compile error 0。skipped は既存の明示の case（Streaming の計測、ContentUnits の case、Player の end-to-end）だけ
- 終了: XML は 23:18:53Z に完成し、その後 Unity の終了だけが進まず（thread 1、30 秒の CPU の差は僅か）、見張りが grace の後に自分の run の Unity（runner の子）だけを止めた（`forced-stop-after-xml-complete`、`stopConfirmed`・`runnerExitedAfterStop` 真、見張りの exit 0）。flow.md「既知の終了 stall で止めた run は通過にできる」の条件を全て満たす（step は今回の invocation の物、`stall-note.json` と見張りの summary を同じ Evidence に入れた）。stall の原因は調べていない
- 受容した失敗: なし。所要: 約 53 分（22:28Z〜23:21Z）
- Evidence: 全回帰ゲートの bundle（9 file、ローカル固定済み（未昇格）。§0）

## 8. Phase C'

未着手

## 9. Phase D

- owner の指示（2026-12-16、chat）: 全回帰が問題なければ Phase D をしてマージし、後始末する。task の終了の Decision は `chat:20261215T2228Z:s5-a-play-record-truth:completed`
- 保存・引渡し確認: 判定 C の evidence bundle 2（279 file）と全回帰ゲートの Evidence（9 file）は ローカル固定済み（未昇格）。取得案内は git 管理外の取得案内の置き場の `s5-a-play-record-truth/` に 2 つ。どちらも実行担当が別 process で fetch し、必須 file の hash が原 source と同じ事を確かめた。run を取った head はローカル tag `evidence/s5-a-play-record-truth/1`（`63e6069d`）で到達可能に保つ（push しない）
- harvest: 35 章「record の突き合わせ」、Console の 1 行と詳細窓の段落（record の状態と入場の規則）、「cache の保持の根」の (3)、「reload で途切れた Play の待ちと押下」（「閉じない順」を「Play の待ち」に置き換え）。program §5 の S5-a の行を完了にし、§8 に S5-a から移送した未確認（§2.6 の Q1〜Q5）を足した。`docs/README.md` の S5-a の項を完了にした。HANDOFF は削除する
