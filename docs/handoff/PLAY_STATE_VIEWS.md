# S5-c1　Play の状態の読み口と表示、拒む時の次の操作

## 0. メタデータと引継ぎ票

- type: slice
- status: revision 4 の判定 C は **GO**。描画あり限定 run の追加取得 1 回で照合。自然終了と判定必須ケースの Passed を確認した。
- branch: `claude/s5-c-play-state-views`
- implementation base commit: `c1f877c995a9bb09c36177db6799173d505315ff`（`develop`、2026-12-17。既存の拒否の棚卸しはこの base、revision 4 の修正経路は公開済み implementation head で照合した）
- implementation head commit: `0cf0ffb4a75539f7b86185213a2456843e927a71`
- revision 4 の修正元（公開済み revision 3 implementation head）: `050ebadf2b88fa1e75e9bbf2afa45fab1664f5f8`
- A3 凍結履歴: revision 3 は owner（root）が 2026-12-24 に凍結（`d88217f8779e33ef07bd83945c78b9a8508aa531`）。revision 3 では、`110a886e` を読んだ外部レビュー 3 巡目は凍結を妨げる指摘 0 件。§5.1 に記録した軽微な 4 件を反映してこの版を凍結した。
- A3 凍結記録（revision 4）: owner（root）が 2026-12-24 にチャットで、追加コメントへの対応後の凍結を明示した。§5.1 の追加外部レビュー 5 件を反映し、修正確認の阻害 0 件を確認した計画 `0c65b564c9b9a5c3bfe3b7a23355e4eb81c0ad9a` を revision 4 として凍結する。次担当は別 session の Phase B。
- risk: normal（上位計画 §5 の S5-c の行。公開 API・asmdef・`SceneState`・既存の寿命の所有者を変えない。revision 4 は Editor の主スレッド上の通知 1 件を追加する。Framework の code は、利用者向けの案内の文字列 6 か所（menu の path）だけを変える。§3.6）
- owner: root
- created: 2026-12-17
- expires: 2027-02-28 または Phase D
- harvest to: Architecture 35 章（Play の入口の状態の読み口と表示、拒む理由と次の操作、menu の root）、04 章 §4.6（GameView の表示が起動に何も足さない事）、repo の `README.md`「試す」（menu の path と窓の手順。上位計画 §5 の README の段落）、上位計画 `EDITOR_WORKFLOW_PROGRAM.md` §5・§8（S5-c1 の完了と、S5-c2 への入力）
- 関連: [上位計画](EDITOR_WORKFLOW_PROGRAM.md) §1 の G1・G2、§4.1 の I1〜I4、§5 の S5-c の行と「上位の S5 の行の完了」、§8 の S5-a・S5-b から移送した未確認、付録の「行き先」の S5-c の行。[PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) §4.3（通知の 3 段、policy と record を分けた観測、GameView）と §7 の D3・D7、§10 の U9・M-04
- Phase A snapshot の取得案内・状態: 不要（照合 script・機械向けの期待値は無い。誤った実装の patch は判定 C の担当が §5 の言明から書く）
- revision 2 の再開時点: `develop` の `f33be9c4` まで、Play 入口の Editor 実装・対応する Editor test・`tools/s5a-play-record.ps1` に差分なし。`AbstractApplicationInitializer` は asset 観測の配線が増え、§3.5 が読む `FormatWired` の形は同じ。#305 は計画文書のみ。実装 base の確認は B の引継ぎ前にも行う。
- Phase B result snapshot の取得案内・状態: Draft PR #307（base develop）の公開 head は 48b12854661ef0a01e5d24bff16e3172cad1ae55。実装 head は上記。発見 C の再確認を含む次の票は同一 PC の Git で取得する。
- evidence bundle の取得案内・状態: 判定 C の限定 run、名指し EditMode patch、実 Editor X14 の 3 件を既存の同一 PC 向けの取得案内に保存した。ローカル固定・送信側の読戻し済み、未昇格。進行役へ渡し、受取側の取得・閲覧は引継ぎ時に確認する。正例 R3 は fd4a7fb0 の元の動作再確認案内を判定 C が取得・閲覧して再利用した。差し戻し B と発見 C の再確認の案内も取得・照合済み。
- 判定 C 追加取得の案内・状態: `r4-judgment-T1-exit-recheck-evidence-guide.json` を同一 PC の Artifact Storage にローカル固定し、送信側の読戻しを照合済み。受取側の取得・閲覧は引継ぎ時に確認する。元の停止 run・負例・R3 は既存案内を使う。
- 全回帰ゲート: 通過（0cf0ffb4a75539f7b86185213a2456843e927a71）。追加の取得案内は `r4-final-regression-evidence-guide.json`。同一 PC の Artifact Storage にローカル固定し、送信側の読戻しを照合済み。
- 外部実装レビュー: [修正後の外部所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307#pullrequestreview-6492359927) の読了 head は上記実装 SHA。阻害 0、軽微所見 2。AC19 の既存 case 変更を §6 に追記し、enum の追記順の所見は次に同 enum を変更する際の入力とした。
- C' blind bundle の取得案内・状態: 省略（risk: normal。独立レビューと証拠の監査を省略。§5・§8）。
- 引継ぎ票:
  - 次の Phase・役割: 進行役。全回帰の判定と取得案内を受け取り、Phase D の判断へ進む。
  - 次の作業: §7 と取得案内から今回の実行を確認する。#305 を含む統合先の差分は別の判断材料とする。
  - 読む範囲: §0、§4〜§5.0、§6 の AC19 補記、§7。
  - 必要な権限: 同一 PC の Git、Artifact Storage のローカル取得、凍結済みの描画あり Unity 検証を実行できる環境。
  - 停止規則: 今回の全回帰は 1 回で終了。マージ判断と Phase D は進行役が扱う。
- 未決事項: 全回帰の残件なし。統合後の扱いと Phase D の判断は進行役へ引き継ぐ。

## 1. 目的と対象外（A0）

- 目的: Editor で Play する開発者が、今の Play が何を使うつもりで（経路・宣言・取得の出所・pin・選んだ base・cache）、実際に何を使ったか（content の版・取得の結果・照合）を、窓と GameView の同じ表示で読み分けられ、確かめていない事を確かめた値と取り違えず、Play や操作が拒まれた時は理由と次にする事が分かるようにする。
- 利用者: Unity Editor で宣言を選んで Play し、遊ぶ・検証する開発者（GameView だけを見て遊んでいる検証者を含む）。

対象外:

- cache の中身の観測と明示の操作（`Trim`・`Clear`・`Verify`・`Evict`・予算・根の解除、`Inspect` の表示、`CapacityHolders`、操作の結果と観測の結果の区別、回収と隔離の 1 件 1 行の log）。後続の S5-c2 へ分ける（§2 のスライス分割の判断）。このスライスの読み口の cache の欄は、設定（cache root と予算）と保持の根の宣言の結果だけを持つ
- Framework への移設と公開面（S5-d）。読み口の型は internal のまま SampleGame の Editor assembly に置く
- pin を書く道具と hook（S5-e）
- 遷移の巻き戻し・PoNR の後の取り直し・全ての単位を Play の前に取る操作・Game view の取得の待ちの表示（上位計画の「S4-3b-4 から移送した入力」の S5 の項。「要る時」の条件が来ていないので取らない）
- 上書きが使う型のうち Player に無い物の debug menu（上位計画の「S5-1（owner の仮の置き場）」。表示の 1 つとして入れるかを S5-c の A1 が決める項目。入れない: Play の状態の読み口とは別の問い（Player の stripping）で、材料も別）
- Delivery の窓の 10 欄を詳細へ格下げする事（上位計画 §4.3 の「既存入口の行き先」。窓の配置の話で、見た目・配置は受け入れ条件にしない。S5-d の移設の時に窓を作り直すなら、その A1 が拾う）
- 見た目・文言・配置。文言は「次の操作が書いてある事」だけを機械で確かめ、言い回しは問わない

現況（base `c1f877c9`、調査の要約。file は `unity/Assets/SampleGame/DependOnAll/Editor/Build/` の下）:

- **事実の置き場が散っている。** 経路と宣言は `EditorUserSettings`（`OSM.PlayEntry.Route`・`RunPurpose`。`PlayEntrySettings.cs:14-46`。未知の値は黙って既定・Source に読む）、record は `SessionState` の `OSM.PlayEntry.Record.v1`（`PlayEntryRecord.cs:22`。`Document{Policy, Record}` に分かれている）、取得元の設定は `UserSettings/OSMContentOrigin.json`、pin は `UserSettings/OSMContentPin.json`、選んだ base は `UserSettings/OSMContentBaseSelection.json`、cache root と予算は `UserSettings/OSMContentDelivery.json`、取得の結果は `SessionState` の `OSM.ContentAcquire.Outcomes.v1` と launcher の static（`ContentAcquireLauncher._last`、reload で消える）、Player の観測先は `SessionState` の `OSM.PlayerOverlay.Pending.v1`。
- **表示されていない事実:** 選択の出所（保存した選択か one-play の ledger か。`PlayEntrySelection.Origin` は record に入っていない）、pin、選んだ base、取得元の root と LAN の設定、cache root・予算・保持の根の宣言の結果（`ContentRetentionDeclaration.Status`。警告だけが `CandidateWarnings` に出る）、content の form と digest、Runtime が実際に繋いだ revision（record の `revision` は計画の値。`ContentResolution` の `wired=true … revision=` の行は印としてだけ使い、中身を読んでいない。`PlayEntryRecord.cs:373-381`）、単位の進捗（`ContentAcquireProgressView` の unit の欄。`ContentAcquireLauncher.cs:908-914` は set の byte だけを出す）。
- **GameView には何も描いていない。** `OnGUI` は EditorWindow にだけある。Runtime の debug の HUD（`DebugProfilerView`）は Canvas が無いので出ない。
- **拒む理由のうち次の操作が書いていない物が約半分。** 入口（Play の押下）・取得・Verify Play・Player の起動の 4 系統で約 75 文。表示の経路は、Play の押下は `PlayEntryRecord.MarkBlocked` の Console の 1 行と窓の HelpBox、取得は `NotStarted` の Console の行と窓の最後の結果、Verify は `DisplayDialog`、Player は `DisplayDialog` と `last-attempt.json`。理由は自由な文字列で、型が無い。通知の 3 段（無言・非ブロック・ブロック）は型としては無い。
- **互換な候補が無い時:** `PlayEntryDecision.Decide` は `NoVerifiedCandidate` と回復 `VerifyPlayBuild|SwitchToSource` を返し、黙って Source にしない（`PlayEntryDecision.cs:282-287`）。tick は取得を始めて待ち、取得の後に候補が無ければ取得の結果を足して Blocked（`PlayEntryTransaction.cs:296-442`）。窓は「Build with Verify Play」と「Use the Source route」のボタンを出す（`PlayEntryWindow.cs:298-310`）。自動の build は無い。押せる回数の制限は無い（Verify の予約が二重の押下を止めるだけ）。
- **menu の root が割れている。** Framework は `OneStarMaker/`、SampleGame の WorldAuthoring と Sample は `OneStarMaker/`、Play の入口と content は `Tools/OSM/`（10 項目: `Play Entry`、`Content/Delivery`、`Content/Play Playable Player With Local Edits`、`Content/Build <宣言>` 5 個、`Content/Build BS4 Spring Player`、`Content/Build Spring Playable Player`）。
- **S5-b から移送された窓の欠け:** 壊れた Player の観測先を消す口（`PlayerObservationLocation.EraseUnreadable`）は呼び手が無く、新しい Player の起動は Editor の再起動まで保留される（`PlayerOverlayLaunch.cs:150-158`）。Delivery の窓は host の状態を見ず、host が Ready でない時に開くと contentSet と表現を空のまま読み（`ContentDeliveryWindow.cs:34-39`）、Prepare と受け取りで空を保存し、「Use For Next Play」は例外の文だけを出す。保存した空文字は `JsonUtility.FromJsonOverwrite` で既定を上書きし、未設定と区別できない（`ContentDeliveryWindow.cs:40`）。
- **S5-a から移送された表示の欠け:** 照合の欄が空の時の「対象外」と「未確定」の区別、`NotEntered`・`unconfirmed`・観測した base の revision と path の表示。`copiesRemoved` は空の時に窓が `pending` と出す。
- **S0-d:** Console の 1 行は `reason` だけを引用符で囲み、Scene の名前に空白があると token が切れる（`PlayEntryRecord.cs:546-604`）。

制約（常時契約から本文へ転記）: Game → Framework の一方向。asmdef の参照を足さない。`SceneState` を触らない。Editor の code を Runtime の assembly に置かない。`record` を使わない。新規・編集する `.cs` の先頭に `#nullable enable`。`tools/path-budget.json` に従う。破棄されうる `UnityEngine.Object` は `== null` / `!= null` で判定する。test で `Task.Delay` / `Thread.Sleep` を使わない。

未決事項: なし。

### UC ごとの利用者の入力

| UC | 利用者が選ぶ・入れるもの（誰がいつ） | 機械が決めるもの | 目的からの正当化 |
|---|---|---|---|
| Play の状態を読む | なし（窓を開く・GameView を見るだけ） | 表示する欄と各欄の値・状態（既知・対象外・未確定・読めない・未設定）。policy と record の分け方 | 読み分けるのが目的なので、読むための入力は要らない |
| 拒まれた後に次の操作をする | 実行時に、表示された回復のどれかを押す（今の `Play in an empty scene`・`Build with Verify Play`・`Use the Source route`・`Use the Built route` と、新しい「壊れた Player の観測先を捨てる」） | どの回復を出すか（Build は互換な候補が無い時だけ）、次の操作の文 | 次にする事が分かるのが目的。回復を自動で実行すると利用者の明示設定を壊す（上位計画 §4.3 (2)） |
| 宣言・経路を選んで Play する | 既存のまま（RunPurpose と経路。S5-b） | 既存のまま | 入力を増やさない |

入力の追加は回復のボタン 1 つ（壊れた観測先を捨てる）だけ。GameView の表示の切り替えは作らない（A3、目的レビュー。表示は小さい固定の要約に留め、隠す設定の入力を増やさない）。

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: Play の入口の状態（経路・宣言・content の版・取得の出所・pin・選んだ base・cache の設定）を 1 つの読み口が policy と record を分けて返し、窓と GameView が同じ物を表示し、確かめていない事を確かめた値として見せず、拒む全ての理由が次の操作を言うか（上位計画 G2 の、cache の明示の操作を除いた部分）。
- 進める最低条件:
  - 不変条件:
    - **I1 確かめていない値を、確かめた値・0・空として見せない。** 読み口の全ての欄は値の状態（既知・対象外・未設定・使えない保存値・進行中・未確定・読めない）を持ち、既知でない欄を空文字・`0`・既定値の文字で表示しない。照合をしなかった・出来なかった・比べる相手が無い時を「一致」に見せない。record の値には押下の時刻と §3.1 の所属を添える。同じ Play が reload を跨いで続く場合も、現在の Play への所属は §3.4 の入場記録と照合して示す。崩しうる経路: `PlayEntrySettings` の未知の値を黙って既定・Source に読む所（`PlayEntrySettings.cs:32,44`。MainToolbar の label もこれを読む、`PlayEntryWindow.cs:58-67`）、record の空の欄（`copiesRemoved` の空、照合の空、`initializer` の常に `unknown`）、計画の `revision` を実際に使った版として出す所、`wired=false` を一律に対象外と読む所（Built と単位の経路では失敗。`RegisteredDirectoryRoute.cs:129-133`）、Pass-through の Play の `revision=unknown`、reload で消える `ContentAcquireLauncher._last`、JSON の空文字が未設定と区別できない所（`ContentDeliveryWindow.cs:40`）、読めない設定 file（pin の読みの例外、base の選択の JSON の破損）、Player の観測先の破損、Play の入口を経ない Play（未採用・test runner）で前の record が残っている所。
    - **I2 読むだけで状態を変えない。** 読み口の組み立てと、窓・GameView・MainToolbar の描画は、設定・`SessionState`・`UserSettings` の file・cache を書かず、取得・回収・Play を始めない。崩しうる経路: 窓の `OnEnable` の `LoadSettings` と Save（`ContentDeliveryWindow.cs:25,203-213`）、取得の設定の読みが既定を書き戻す所、`PlayEntryWindow` が開く時に record を書く所（`OpenOncePerSession`）、cache の `Inspect`（lock を 10 秒まで待つ。読み口は cache の store を参照しない）、`ContentRetentionHost` の宣言（読み口からは呼ばず、record に残った結果だけを読む）。
    - **I3 policy と record を混ぜない。** 押下の後に設定を変えても、record の欄は押下の時に使った値を示し、policy の欄は今の設定を示す。record の取得の結果は、その押下の record が持つ取得の欄からだけ取り、窓から別に始めた取得の結果を record の物として見せない。崩しうる経路: 窓が record の隣に今の `PlayEntrySettings` を出す所（`PlayEntryWindow.cs:98-122` と `:195-225`）、one-play の ledger の選択が保存した選択より優先される所（`PlayEntryInterceptor.cs:424-448`）、選んだ base が取得の record でありながら次の Play の policy になる所（`ContentBaseSelection`）、launcher の最後の結果と進捗（`ContentAcquireLauncher.cs:228,306`。押下に紐づかない）。
    - **I4 拒む時に次の操作を言い、Build は互換な候補が無い時だけ明示の回復として 1 回だけ出す。** 自動で build・Source への切り替え・回復の実行をしない。回復のボタンは Play の押下の record の拒否にだけ結び、取得・Verify・Player の拒否で入れ替わらない。崩しうる経路: 理由を自由な文字列で組む全ての所（§1 の現況の 4 系統）、例外の `Message` をそのまま理由にする所（`PlayEntryTransaction.cs:480,558,569` ほか）、位置引数で理由を渡す所（`new PlayEntryPlan(..., reason)`、`PlayEntryDecision.cs:241`）、窓が回復のボタンを record の `recoveries` から出す所（`PlayEntryWindow.cs:283-313`）、取得の後の再判定で回復が引き継がれる所（`PlayEntryDecision.cs:428-429`）。
    - **I5 表示は入口の挙動・起動・record を変えない。** host が未採用なら GameView に何も出さず何も作らない（上位計画 I1）。batch・test runner・Player の build に GameView の表示は入らない。GameView の表示の部品は game の code の状態・Update の登録・保存される Scene の内容を変えず、起動の観測（record の Error・Exception の数え方と state）を変えない。S5-a・S5-b の record・照合・寿命の契約を変えない。崩しうる経路: `EnteredPlayMode` で表示の部品を作る時の host の状態の読み、部品の `OnGUI` の例外が起動の観測の窓（Enter から 15 秒、`PlayEntryRecord.cs:338-353`）の Error に数えられる所（GUILayout の Layout と Repaint の間に行の数が変わると例外になる）、`HideFlags` の付け忘れで Scene に保存される事、Domain Reload の有無での二重の生成、Play の間の domain reload（再 compile）で static の参照を失い Exit で片付けられない所、DontDestroyOnLoad の root を列挙する code（DebugSocket の hierarchy の取り込み、`DebugSocketHierarchyPublisher.cs:46-55,230`。部品は HideFlags つきの root として出うる。これは観測の道具への表示で game の状態ではないので I5 の破りに数えない事を A3 で決めた。R3 で出るかを観測して記録する）。
  - 成立条件:
    - **P1** 1 つの読み口が §3.1 の全欄を返す。窓は全ての行を、GameView と MainToolbar は共通の `PlayStateRows` から各表示先に必要な行を描く。EditMode の MainToolbar には今の経路と宣言が出る。読み口の全ての欄が少なくとも 1 つの行に出る。拒まれた後も、拒まれた時点の policy の欄と、record の到達しなかった欄（未確定・対象外）を読める。
    - **P2** Editor の Play の間、GameView の中で、record の所属・状態・経路・宣言・content の版（計画と実際）と、拒否があれば理由と次の操作の要約の行を読める（host が Ready の時）。
    - **P3** 拒む全ての理由が、型で決まった code と次の操作の文を持ち、窓と Console（と Verify・Player の dialog）に理由と一緒に出る。
    - **P4** SampleGame と Framework の全ての `[MenuItem]` の root が `OneStarMaker/` の 1 つになり、旧 `Tools/OSM/` を案内する code の文字列が残らない。
    - **P5** S5-b から移送した (1)〜(3) を閉じる: 壊れた Player の観測先を利用者が明示の操作で捨てられる。Delivery の窓は host が Ready でない時に新しい操作を理由つきで拒み、host の既定を空で保存しない。host の既定で埋める 2 欄（content set と表現）は、明示の空と未設定を区別して保存・読みする。
- 受け入れ条件: §4。
- ここでは答えない問いと所有する後続スライス:
  - cache の中身の観測と明示の操作（上記の対象外の 1 項目目）→ **S5-c2**（候補 `CACHE_EXPLICIT_OPERATIONS`）。読み口の cache の欄を広げ、窓から操作を呼ぶ。Framework の `ContentCacheStore` に要る変更（観測の `Busy` を例外でなく値で返す口、`Protected` を entry ごとに出す、`CapacityHolders` の公開の読み、entry の使用中の印、`Trim` の定義、回収と隔離の 1 件 1 行の log）を持つ
  - Framework への移設と読み口の公開（S5-d）
  - Play の移行の間（`ExitingEditMode` から BeforeSceneLoad）に Editor が出した Error を起動の失敗と区別する事（S5-a から移送した (1)）→ 実測が要る。上位計画 §10 の U11 へ戻す。読み口の「起動の失敗」の欄は今の record の数え方のまま出し、出所を区別しない事を欄の説明に書く
  - reload を挟んだ時に `PlaySnapshotSession` の解除が複製を消すか（S5-a から移送した (3)）→ 挙動の確認で、表示の問いではない。U11 へ戻す。このスライスは `copiesRemoved` の空を「未確定」と表示する所までを持つ
  - 非 Ready の窓と非 Ready の実 Play を実 Editor で観測する事（S5-b から移送した (2) の後半）→ このスライスは EditMode の test で示す。実 Editor の非 Ready の対照は S5-d（上位計画 §4.1 の確かめ方で、未採用から使えるへの対照を実 Editor で 1 回取る）
- スライス分割の判断: **分割する。** 上位計画 §5 の S5-c の行の gate は、(a) 読み口・表示・拒む理由と次の操作・Build の回復・menu の root と、(b) cache の明示の操作と操作の結果・観測の結果の区別、の 2 つの独立した変更理由を持つ。(b) は Framework の `ContentCacheStore`（Runtime assembly、`OneStarMaker.Runtime.BuildContent.Distribution`）の API と lock・lease の契約を変える必要があり（調査: 観測の `Busy` は例外、`Protected` は一度も出ない、`CapacityHolders` に公開の読みが無い、`Trim` は API に無い、entry ごとの log が無い、`Evict` は lock を全区間握る）、(a) は SampleGame の Editor assembly の中で閉じる。失敗しうる未知も別（(a) は GameView の表示の部品の成立、(b) は lock を握ったままの観測と Busy の扱い）。上位計画は「大きければ A1 が読み口と表示に分ける」と書いたが、独立した変更理由の境目は「読み口と表示」の間ではなく「Play の状態の表示」と「cache の操作」の間にあるので、そこで分ける。提供する機能・保証・優先順位は変わらない（gate の全項目は S5-c1 と S5-c2 のどちらかが持ち、S5-d の開始の条件は S5-c2 の Phase D にする）。上位計画 §5 の表を同じ PR で 2 行に書き換える。
- 判定定義: GO は §4 の EditMode の受け入れ test が判定 C の限定 run の XML に在って `Passed`、§5 の各 patch で指定の失敗が観測され、patch なしの実 Editor の確認が期待どおりで、常時契約の違反が無い時。どれかを欠けば NO-GO。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし（A3 の後に PR 上の別記録として作る）
- 本文へ転記した実装制約: §1 の制約の段落。
- 未決事項: なし。

## 3. 責務マップ

置き場は全て `unity/Assets/SampleGame/DependOnAll/Editor/Build/`（assembly `SampleGame.DependOnAll.Editor`、namespace は既存の機構と同じ）。全て internal。host の型を呼ばない機構の file として `PlayHostBoundaryTests` の機構の一覧に足す（足さないと分類されない file で test が落ちる。固定の件数の assert も更新する）。新しい asmdef の参照・`InternalsVisibleTo`・公開 API は足さない。Framework は §3.6 の案内の文字列だけを変える。

`tools/s5a-play-record.ps1:100-123` が reflection で呼ぶ internal の口（`SelectRunPurpose`・`SelectRoute`・`RequestVerify` の文字列の戻り値・`ProductPorts`）は、名前と署名を変えない（compiler では捕まらない。A3、A2-13）。

### 3.1 読み口（新規）

- **`PlayStateView.cs`（0→約 240）。** 読み口の値の型。責務は「Play の入口の状態を 1 時点の写しとして持つ」こと。
  - `PlayStateValue`: `Kind`（`Known`・`NotApplicable`・`Unset`・`Invalid`・`Pending`・`Unconfirmed`・`Unreadable`。`Invalid` は保存された値が使えない時（未知の宣言・経路の名前、明示の空文字）、`Unreadable` は読めない時（例外、壊れた JSON））と `Text`（既知の値）と `Note`（既知でない理由、読めない時の原因）。`Known` 以外の時に `Text` を表示に使わない。`Known` の `Text` は空にできない（作る口で拒む）。
  - 4 つの節:
    - `Policy`（今の設定）: 経路、宣言（保存値が使えない時は `Invalid`。経路は `Enum.TryParse` と `Enum.IsDefined` の両方で照合する。入口の値の読み方は現行のまま扱う）、取得元の root と LAN、宣言の pin、宣言の選んだ base、cache root と予算。
    - `Record`（最後の押下が使った物と起きた事。全て record の欄から読む）: 押下の時刻と所属（下表）、record の state、押下の時の経路と宣言と選択の出所（保存した選択か one-play の ledger か。record に欄を足す）、計画の版・form・digest・候補の出所、実際に繋いだ provider・contentSet・revision・manifest・上書きの provider（§3.5）、その押下の取得の結果（出所・試行・結果。record の `acquisition` の欄）、照合（一致・不一致・未確定・対象外）、`copiesRemoved`、起動の失敗の数と最初の失敗（出所は区別しない事を `Note` に書く）、保持の根の宣言の結果（record に欄を足す。§3.4）、Play の押下の拒否（code・理由・次の操作・段・回復と、Build の回復を使ったか）。
    - `Operations`（押下に紐づかない今の操作）: 窓から始めた取得の進行中・進捗（set の byte と、単位の位置・数・byte。`ContentAcquireProgressView` の全ての欄）・最後の結果と、その拒否の code・次の操作。Verify Play の最後の拒否（新しい `SessionState` の key、下）。
    - `Player`: 観測先の状態（正常・観測中・読めない）、記録の出所（観測先または登録の root）、試行の結果・記録された起動時刻・記録由来の code・理由・次の操作（`last-attempt.json`）。起動時刻は `launchedUtcTicks` が読める時だけ UTC で表示する。観測先の破損の診断は試行の拒否と別の欄に置く。後述の「今回の起動前拒否通知」は、観測・試行の欄と別の写しを持つ。
  - 所有者・寿命: 値だけで状態を持たない（読むたびに作る）。依存なし。単体 test は値の規則（`Known` の空を拒む等）。

  record の所属は、押下の時刻や `state` と独立して次のように読む。入場の観測は既存の `enteredPlayTime > 0` または `sawStartupLine` を使う。現 Play への照合は §3.4 が保持する入場 ID を使う。

  | 観測した事実 | 所属の表示 |
  |---|---|
  | 現在 Play 中。record は観測中で、入場を観測し、record の入場 ID と現在の入場 ID が空でなく一致する | 現 Play。入場後に `StartupFailed` になった場合も同じ |
  | 観測を閉じた record に入場の観測がある | 前回の Play。Exit 後の EditMode と、入口が新しい record を所有しない次の Play 中も同じ |
  | 観測を閉じた record に入場の観測がない | 未入場。拒否・入場前の取消を含む |
  | 観測中だが上の現 Play の条件が揃わない | 未確定。入場通知の前、退場の途中、入場 ID が無い旧 JSON、ID の不一致を含む |
  | record が無い、または読めない | 未設定、または読めない。欄に理由を添える |

  GameView の record 要約は所属を先頭に出し、経路・宣言・版がどの record に属するかを同じ要約内に示す。
- **`PlayStateReader.cs`（0→約 280）。** 責務は「散った置き場から読み口を組み立てる」こと。読むだけ。
  - 入力は port（`IPlayStateSources`。実装は既存の読み手を呼ぶ: `PlayEntrySettings` の読み（既定に読む前の生の値も返す口を足す）、`PlayEntryRecord.Load`、`ContentOriginSettings`・`ContentPinFile`・`ContentBaseSelection`・新しい `ContentDeliverySettings` の読み、`ContentAcquireLauncher` の進行中・最後の結果・進捗、`ContentAcquireOutcomes` の `SessionState`、Verify の最後の拒否、Editor の Play 中フラグと §3.4 の現在の入場 ID、`PlayerObservationLocation.Read`、`PlayerOverlayAttemptRecord` の読み、`PlayHostAccess.Read`）。
  - 書く口を呼ばない（I2）。`ContentCacheStore` と `ContentRetentionHost` の宣言・回収を参照しない（cache の欄は設定と record の宣言の結果だけ。中身は S5-c2）。読みの例外は欄ごとに `Unreadable` にして他の欄を組み続ける。
  - 単体 test は port の偽物で、欄ごとに既知・未設定・使えない・読めない・対象外を作り、`Kind` と `Note` を見る。
- **`PlayStateRows.cs`（0→約 180）。** 責務は「読み口を表示の行の列にする」唯一の書式。行は `Key`（安定の名前）・節・`Label`・`Text`・`Kind`・要約の印。`Known` でない欄は `Kind` の名前と `Note` を出し、`0`・空・既定値の文字を出さない（I1）。窓は全ての行を描く。GameView の要約は record の所属・状態・押下の時刻・経路・宣言・計画の版・実際の版と、拒否時の理由と次の操作を使う。MainToolbar は §3.2 の行を同じ書式から選ぶ。単体 test は全欄の網羅と表示先ごとの行の選択を確かめる。
- **Verify の最後の拒否（新しい状態。A3、A2-2）。** 今は dialog と Console だけで消える。`SessionState` の `OSM.PlayEntry.VerifyRefusal.v1`（JSON、`PlayRefusal` と時刻と宣言）に書く。読み口はその時刻と宣言を欄に持ち、行にも出す（前の Verify の拒否を今の物に見せない。A3 の再確認 N-3）。書き手は `PlayEntryVerifyReservation` と `VerifyPlayLauncher`。次の Verify と配布物の受け取りは、共通 `VerifyPlaySequence` の busy・開始前検査（受け取りの場合は選択した結果・配布先の照合を含む）・開始前取消を通過し、Produce / Install に進む直前に受理する。ここから既存の保存口を明示的に呼んで一度だけ消す。予約時点や成功完了時に消さない。後から発生した拒否は発生元・時刻とともに掲載する。A の受理後に B が拒まれた場合、A の成功完了で B の拒否を消さない。A 自身が後から失敗すればその時点の拒否として A の宣言とともに表示する。受け取りが `VerifyBusy` などで宣言の確定前に拒まれたら、宣言欄は `Unconfirmed`（配布宣言未確定）とし、既知の宣言や既定値を出さない。busy の検査が先に拒んだ場合は結果 file の照合を始めない。ファイル選択を取りやめて操作が始まらなければ保持する。寿命は Editor の process（`SessionState`）。読み手は読み口だけ。

#### Player の起動前拒否通知（revision 4）

- **書き手と保存先。** `PlayerOverlayLaunch` が起動要求を処理する時だけ書く。製品の menu が使う `Launch` で host の `HostNotReady`・`HostInvalid`（および既存の例外捕捉の `Unexpected`）、`Run` の step 0 で `PlayerStillObserved`・`PlayerObservationUnreadable`・`PlayerObservationRecordUnreadable` を捕捉する。既存の未採用の無言経路は通知を作らず保持。型付き拒否から code・理由・次の操作を取り、発生時刻（UTC、ISO 8601）と、解決済みなら要求した記録先を付ける。host が無ければ要求先を未確定とする。通知の保存は Console・dialog より先。既存の記録を伴う `Stopped` と観測結果は現行の記録経路を使う。
- **寿命と消去。** Editor 主スレッド専用で、同じ Editor プロセスに最後の通知を 1 件だけ持つ。新しい非書込み拒否は置換する。次の要求が host 検査と step 0 を通過した時点（`LocatePlayer` より前、保存確認や process 開始より前）で消す。その後に記録経路で起動を拒んだ場合は試行の欄に出る。通常の観測終了、登録の変化、明示の破損観測先の消去、窓の開閉・描画、Play の出入り、domain reload では保持する。Editor の終了で消える。破損を捨てた後も、時刻つきの過去の拒否として読める。消去を後段の非同期処理や結果通知から行わない。
- **観測の保護。** 通知は `PlayerObservationLocation`（path・pid・起動時刻の組）、`WriteAttempt`、A/B の `last-attempt.json` に触れない。別 root を要求した時の既存の `RecheckObserved` はそのまま観測者の責任とする。観測が続く A に対する B の拒否では A と同一世代の Pending が継続する限り、A/B の記録と A の世代を保持する。A が終端、消失、または disk 上で別世代になった場合の観測者自身の終端処理・世代の引継ぎは現行規則どおり。再照合で観測が閉じて B が受理された場合は通常の受理である。同じ root の既存の置換経路も AC19 に残す。
- **試行 file を読めない時の案内。** 別 root を再照合した後も観測先が残っている場合、起動側の読み取り専用の port から既存の `PlayerOverlayRecords.ReadAttemptForObservation` で観測先の試行を診断する。`Corrupt`・`Unreadable` なら新 code `PlayerObservationRecordUnreadable` を使い、理由に A の記録先と読めない原因を出す。次の操作はその file の読み取りを復旧するか、元の file を別名へ退避してから Player 起動を再試行する案内。観測先のキー自体が読めない `PlayerObservationUnreadable` の明示消去と区別する。通常の `PlayerStillObserved` は起動結果の記録を待つ案内とし、Player を閉じる手順を要求しない。新しい読みは拒否の理由を選ぶために使い、起動を許す判定と観測者の終端処理は既存の再照合に従う。
- **配置と依存。** `PlayerLaunchRefusalNotice.cs`（新規、約 65 行）は Editor の `SampleGame.DependOnAll.Editor.Build` で、通知の値・読み書き・`SessionState` の `OSM.PlayerOverlay.LaunchRefusal.v1` の直列化を所有する。入力は型付き拒否・時刻・任意の要求先。観測・file I/O・host・表示への依存は持たない。internal、既存 asmdef、同じ Editor フォルダ。書込・消去の port は artifact 用の `PlayerOverlayLaunchPorts` から分け、`Launch` に必須の入力として渡す。`Launch` は host 非 Ready でもこの port で記録し、Ready なら同じ port を `Run` へ渡す。menu は製品の `SessionState` を渡し、直接 `Run` を呼ぶ fixture は隔離した保存先を渡す。通知の port は既定の no-op にしない。時刻と保存先を fixture で差し替えられる。既存の `PlayerOverlayLaunch.cs` は受理・拒否の境界から port を呼ぶ（約 +25 行、500 行警報。起動の順序の責務に属し通知の保存は分離）。`PlayStateReader`（約 +20 行）、その `IPlayStateSources` と `PlayStateView`（約 +10 行）、`PlayStateRows`（約 +12 行）は読取と表示の同じ境界に欄を足す。公開 API、asmdef 参照、新しい runtime 型は不要。
- **読み取り。** `PlayStateReader` の通知用 port は host・観測先・対象 root に依存せず、記録先がなくても1回読み、欠損は未設定、破損は通知欄の `Unreadable` とする。読み取りで保存・消去・再照合・process の確認を呼ばない。 `PlayStateRows` は Play Entry の Player 節に、出所の付いた試行の行、観測診断の行、起動前拒否通知の code・理由・次の操作・UTC 時刻・要求先の行をそれぞれ出す。通知は前回の操作として示す。観測先の path を参照した試行が同じ観測に属するかは pid と起動時刻で照合し、照合できない試行に観測中の所属を付けない。host 非 Ready でも、有効な観測先があれば試行を読める。窓の既存 Layout 更新を使い、host 非 Ready でも行を表示する。通知は窓の詳細行で扱い、GameView・Toolbar の要約の集合は現行どおり。

### 3.2 表示

- **`PlayEntryWindow.cs`（326→約 370）。** 状態の表示を `PlayStateRows` の列に置き換える（今の record の行・取得の最後の結果・overlay の節は行に吸収）。新しい操作（宣言・経路の選択、Verify、取得、回復）は今のまま残す。回復のボタンは読み口の `Record` の拒否の回復の列からだけ出す（取得・Verify・Player の拒否は行で理由と次の操作を出すが、回復のボタンを作らない）。Player の観測先が読めない時だけの「壊れた Player の観測先を捨てる」ボタン（確認の dialog の後に `PlayerObservationLocation.EraseUnreadable`。読めない時以外は出さず、呼んでも消さない）を足す。MainToolbar の label（`:58-67`）は共通の行から選ぶ。EditMode では今の `Policy` の RunPurpose と Route を表示し、record の状態には所属を添える。Play 中は所属つきの record の要約を使う。`SelectRunPurpose` と `SelectRoute` は設定を書いた直後に toolbar の行のキャッシュを無効化してから `RefreshToolbar` を呼ぶ。次の `CreateToolbarElement` は今の値で作り直す。record の `Changed` と Play mode の切替でも無効化する。有効期限を過ぎた後の refresh でも再読込し、有効なキャッシュがあればその行を使う。host が非 Ready の時は状態の行を出す（A3 の再確認 N-4）。描画は読み取りだけで行う。行数の警報: なし（約 14% 増）。
- **`PlayStateGameView.cs`（0→約 190、SampleGame の Editor assembly）。** GameView の行、描画、観測、作成・再接続・片付けを持つ。`MonoBehaviour` は別の部品として取り付ける。
  - `EnteredPlayMode` で、host が Ready（`PlayHostAccess.Read` の状態が `Ready`）、batch でない、test runner の Scene でない時だけ、`HideFlags.HideAndDontSave` の GameObject を 1 つ作り（DontDestroyOnLoad）、`PlayStateGameViewGui` を付け、Editor の描画 callback を渡す。表示の切り替えは作らない（§1 の UC）。
  - `OnGUI` は行の列を作り直さず、作り直しは `OnGUI` の外（`EditorApplication.update` の一定の間隔）か `Event.current.type == EventType.Layout` の時だけにする（Layout と Repaint の間で行の数を変えない）。描画は対を持たない呼び方（`GUI.Label`・`GUI.Box` に `Rect` を渡す形）だけを使い、`GUILayout.BeginArea`・`BeginVertical`・`GUI.BeginGroup` などの Begin と End の対を使わない（例外で End が飛ぶと Unity 自身が GUI の clip の Error を出し、record の起動の失敗に数えられる。A3 の再確認 R-1）。`OnGUI` の中の例外を捕まえて Error・Exception として log しない（I5。捕まえた事は部品の中の数に残し、Play の終わりに Warning で 1 行だけ出す。Warning は record の起動の失敗に数えられない）。描画のたびに file を読まない。
  - 実際の `OnGUI` の `Repaint` に入った時に試行回数を増やす。各行を描く `GUI.Label` が返った後にその行の Key をその回の記録に足す。行の描画を最後まで終えた時にだけ、完了回数を増やし、最後に完了した回の行（Key・Kind・Text）を差し替える。早期 return・描画のない回・例外中断は完了に数えない。例外は既定の失敗数に数える。実 `Repaint` の最初の試行時と、最初に描き終えた時を `EditorApplication.timeSinceStartup` で別々に記録する。時刻・試行回数・完了回数・最後の行・失敗数は描画経路の読み取り専用の観測値で、R3 の driver が読む。
  - 同じ Play 中の domain reload 後は Editor 側の初期化で Play mode の購読を張り直し、次の `delayCall` で現在の状態を確かめて同じ作成条件を使う。残った `PlayStateGameViewGui` を検索して描画 callback を付け直し、無い場合だけ作る。その時点の読み口で行を組み直す。`EnteredPlayMode` と重なっても部品と更新の購読は 1 つ。退場通知後・非 Play・batch・test runner・host 非 Ready では作らない。
  - 片付けは `ExitingPlayMode` と `EnteredEditMode` で、static の参照ではなく `Resources.FindObjectsOfTypeAll` で `PlayStateGameViewGui` を探して全て消す（Play の間の domain reload で static を失っても残さない。A3、A2-7）。同じ Play に 2 つ作らない（作る前に同じ検索で在るかを見る）。
  - 作らない時（未採用・非 Ready・batch・test runner）は何もしない。未採用の時は host の値も読み口も読まない。
  - 所有者・寿命: Editor の Play の 1 回。game の Scene の保存・`UpdateSystemRuntime` に関わらない（`OnGUI` だけを使い、`Update` 系の method を持たない）。
  - 配置の成立は §5 の A3 の比較プローブを参照。実装後は実際の部品で行、描画、起動の観測を R3 で確かめる。
  - 単体 test は作る・作らないの判定と、片付けの検索、行の作り直しの時点を純関数と偽の event に分けて確かめる。
- **`PlayStateGameViewGui.cs`（新規、`unity/Assets/SampleGame/DependOnAll/`）。** `#if UNITY_EDITOR` で囲んだ internal の `MonoBehaviour`。`OnGUI` から受け取った callback を呼ぶ。設定・record・`UnityEditor` への依存は持たない。Editor 側からは既存の friend と asmdef の参照を使う。`SampleGame.Tests.Editor` には `PlayStateGameView` の Editor 側の検証口で部品数・`GameObject`・描画 callback を渡す。検証口の署名やテストから `PlayStateGameViewGui` を直接参照しない。
- **`ContentDeliveryWindow.cs`（235→約 215）と新規 `ContentDeliverySettings.cs`（0→約 140）。** 設定の読み書きを窓から分ける。保存の file は今の `UserSettings/OSMContentDelivery.json` のまま。
  - 空の明示と未設定を区別するのは、host の既定で埋める 2 欄（`contentSet`・`representation`）だけ（A3、A2-4。`cacheRoot` の空は「既定の場所」の意味で（`VerifyPlayLauncher.cs:245-248`）、`sourceRoot`・`httpBase`・`digest`・`revision`・`prepared*` の空も普通の値なので、今の読みを変えない）。直列化: JsonUtility のまま、2 欄の明示を表す `contentSetExplicit`・`representationExplicit`（bool）を足す。保存の時、利用者が窓で入れた値（空を含む）なら明示を真にし、host の既定から埋めた値なら偽にする。読みは、明示が真ならその値（空を含む）、偽なら host の既定で埋める。印の欄が無い旧 JSON は、空文字なら未設定と読んで host の既定で埋め、空でない値なら明示と読んで保持する（今の `FromJsonOverwrite` が保存された空でない値を優先する読み（`ContentDeliveryWindow.cs:39-40`）を変えない。A3 の再確認 R-2。空文字を未設定と読むのは今の窓の説明「保存した値の無い欄だけを既定で埋める」（`:30,222`）の意図どおり）。明示の空は読み口で `Invalid`（code `ExplicitEmptySetting`、次の操作: 値を入れ直す）。
  - host が Ready でない時は、窓の新しい操作（Prepare・Use For Next Play・受け取り・Verify）を `PlayRefusal` の code と次の操作で拒み、設定の file に書かず、ledger を作らない（P3・P5）。窓を開いた後に host が Ready になったら、次の操作の前に、明示の印が偽の 2 欄（host の既定で埋めた欄）だけを host の既定で読み直す（今は `OnEnable` だけで読む）。利用者が窓で入れた未保存の値は消さない（A3 の再確認 N-2）。Cancel は今のまま状態に依らず届く（上位計画 I3）。

### 3.3 拒む理由と次の操作

- **`PlayRefusal.cs`（0→約 420）。** 責務は「拒む理由の code ごとに、理由の文の雛形と次の操作の文と通知の段を 1 か所で決める」こと。
  - `PlayRefusalCode`（enum。追記のみ。並べ替え・統合をしない）、`PlayRefusal`（code・理由の文・次の操作・段（`NonBlocking`・`Blocking`）・詳細）。次の操作の文は code ごとの固定の文で、空を許さない（作る口で拒む）。
  - **理由の文の互換を保つ**（A3、A2-5）。変更する文は §3.6 の menu path と §3.1 の Player 観測に関する案内。壊れた観測先の原因を残して新規起動が保留中と示し、操作として Play Entry 窓で壊れた観測先を捨てる手順を出す。再起動まで保留するという旧文は除く。code ごとに雛形を持ち、可変の値（path・revision・Scene 名・宣言名・候補の失敗の文・例外の文）を今と同じ位置に入れる。既存の test が理由の文の中の可変の値を見ている所（`ContentAcquireLauncherTests.cs:360,568,749`、`PlayHostMenuTests.cs:167`、`PlayEntryDecisionTests.cs:110-500`）は既存の文で通す。これらの案内に対応する test は AC8・AC15・AC19 に従う。次の操作は理由の文に足さず、別の欄に持ち、表示の時に理由の後に出す（Console の 1 行は `next="…"` の key を足す。§3.5 の引用の規則）。
  - **型で強制する。** 拒否の理由を受け渡す引数と欄の型を `PlayRefusal` にする: `PlayEntryPlan` の理由（今の位置引数 `reason`）、`PlayEntryRecord.MarkBlocked` の入力、`ContentAcquireOutcome` の拒否・失敗の理由（`Rejected`・`Failed` の作り方）、`NotStarted` の文、`VerifyPlayOutcome` の拒否、`PlayerOverlayAttempt` の拒否と失敗の理由、`ContentAcquirePorts.EditorBusyReason`、`PlayEntryVerifyPorts.BusyReason`、`PlayAsLauncher.CheckEditorState`・`OfferDeliveryReset`・`CheckLaunchConflicts`、`PlayEntryFacts.ConflictReason`、`IVerifyPlayStages` の前後検査、Delivery の窓の操作結果、`PlayHostAccess` の非 Ready と不正の理由、`PlayEntryVerifyReservation.RequestVerify` の拒否。文字列の欄（record の `policy.reason`、`last-attempt.json` の `startupReason`、outcome の `reason`、`RequestVerify` の文字列の戻り値）は後方互換と既存の呼び手のために残し、値は `PlayRefusal` の理由の文から書く。新しく `refusalCode`・`nextAction` の欄を同じ JSON に足す（旧 JSON は code が空で、読み口は `Unset` と表示する）。
  - **`Unexpected` を作ってよいのは `catch` の中だけ**（構造検査。AC9）。`PlayHostAccess.Require()` のように既知の理由で例外を投げる口は、理由の `PlayRefusal` を例外に持たせ（例外の型か data）、catch の側は既知の code を保つ。対象は `HostNotReady`・`HostInvalid`、`PlayEntryTransaction` の上書き後の compile/import（`CompilingOrImporting`）、`PlayEntryInterceptor` の map・Addressables settings 不在（`SceneResourceMapMissing`・`AddressablesSettingsMissing`）、未登録宣言（`DeclarationUnregistered`）、ledger の片欠け・未知経路（`DeliveryLedgerIncomplete`・`DeliveryLedgerRouteInvalid`）。既知の理由を `Unexpected` へ落とさない（A3 の再確認 N-5。AC8 の各系統の case で見る）。次の操作は「Console の最初の例外を確かめ、原因を直してから同じ操作をやり直す」の趣旨。
  - 拒否でない素通しの計画（`TestRunnerScene`・`BatchMode`、`PlayEntryDecision.cs:240-241`）は `PlayRefusal` を持たない（理由の欄の使い方を分ける）。
  - 段: ブロック（Play・操作を始めない）と非ブロック（候補の警告、供給の縮退、自分で止めた待ち）。無言は拒否ではないので code を持たない。「今後聞かない」は作らない。
- **code の一覧。** B は実装 base の 5 系統の拒否・失敗の生成箇所（文の組立・例外・結果 enum の分岐）を起点に全件を棚卸しし、base の生成箇所・既存の文または結果・新 code・case の表を AC8 に渡す。条件で文が分かれるものは個別の行を置く。各生成箇所に割り当てを付け、一覧から逆に生成した表で代用しない。既知の理由は意味の合う code を使う。追加 code の理由は §6 に記録する。
  - Play の押下: `ScenesWouldBeReused`（回復 EmptyScene）、`AddressablesSettingsMissing`、`VariantProfileActive`、`DeliveryLedgerActive`、`EnvironmentVariablesSet`、`CommandLineKeysSet`、`AppConfigKeysSet`、`SceneReloadDisabled`、`PlayModeStartSceneSet`、`NoCompatibleCandidate`（回復 Build と Source。候補の失敗の文は詳細）、`AcquisitionRunning`、`NothingToCarry`（回復 Built）、`UnsavedScenes`、`UiCommonOpen`、`DuplicateSceneNames`、`SnapshotReleased`、`AcquisitionRefused`、`DeclarationUnregistered`、`DeliveryLedgerIncomplete`、`DeliveryLedgerRouteInvalid`、`ScriptCompileErrors`、`EditorStateChangedWhileWaiting`、`ContentSettingsChangedWhileWaiting`、`AcquisitionOutcomeUnavailable`、`WaitAbandoned`（非ブロック）、`ReloadInterruptedWait`、`ReloadInterruptedPlay`、`PlaySettingsReplaced`、`SelectionChanged`、`SceneResourceMapMissing`、`CompilingOrImporting`、`UnsavedAssetsCancelled`、`HostNotReady`、`HostInvalid`、`Unexpected`。
  - 取得: `ReloadInProgress`、`PlayInProgress`、`CompilingOrImporting`、`HostUnadopted`、`PinUnreadable`、`OtherAcquisitionRunning`、`AcquireSettingsUnknown`、`CancelledByReload`、`Cancelled`、`NoInstalledContent`、下表の取得結果の code、`HostNotReady`、`HostInvalid`、`Unexpected`。
  - Verify Play: `VerifyAlreadyReserved`、`HostUnadopted`、`HostNotReady`、`HostInvalid`、`RunPurposeChanged`、`VerifyBusy`、`PlayEntryBusy`、`PlayInProgress`、`CompilingOrImporting`、`ScriptCompileErrors`、`ScenesWouldBeReused`、`VariantProfileActive`、`DeliveryLedgerActive`、`EnvironmentVariablesSet`、`CommandLineKeysSet`、`DeclarationUnregistered`、`DeclarationChanged`、`VerifyBuildFailed`、`VerifyPublishFailed`、`VerifyInstallFailed`、`VerifyBridgeFailed`、`VerifyEnterPlayFailed`、`Cancelled`、下表の配布結果の code、`Unexpected`。
  - Player の起動: `PlayerObservationUnreadable`（回復: 観測先を捨てる）、`PlayerStillObserved`、`PlayerObservationRecordUnreadable`（追記。回復: 試行 file を復旧または別名退避）、`NoPlayablePlayer`、`PlayerCompatibilityMismatch`、`PlayerInputDiffers`、`BaseInstallBusy`、`BaseInstallFailed`、`BaseNotInstalled`、`BaseInvalid`、`OverlayChangedAfterBuild`、`Cancelled`、`HostNotReady`、`HostInvalid`、`Unexpected`。
  - Delivery の窓: `HostUnadopted`、`HostNotReady`、`HostInvalid`、`ExplicitEmptySetting`、`PlayInProgress`、`DeliveryPrepareFailed`、`DeliveryReceiveFailed` と受け取りが返す Verify の code。ダイアログで入力ファイルを選ばず操作を始めない場合は現在のまま閉じる。
  - 同じ名前の code は系統をまたいで 1 つの値（例: `HostNotReady`）で、次の操作の文も同じ。

| 取得の結果・場所 | code | 次の操作の趣旨 |
|---|---|---|
| `Fill` の `NotFound` | `AcquireTargetNotFound` | 取得元と対象を確認し、無ければ publish する |
| `IntegrityFailure` | `AcquireIntegrityFailure` | 取得元の digest と成果物を照合する |
| `TargetUnusable` | `AcquireTargetUnusable` | 対象と互換条件を確認して成果物を作り直す |
| `ArrivalDigestConflict` | `AcquireArrivalDigestConflict` | 同じ revision の異なる成果物を照合し、正しい revision を選ぶ |
| `ArrivalFailure` | `AcquireArrivalFailed` | cache の空き容量・アクセスと入出力のエラーを確認する |
| `FillUnits` の `IndexUnavailable`・`IndexInvalid` | `AcquireUnitIndexUnavailable`・`AcquireUnitIndexInvalid` | 前者は取得元の公開と接続、後者は索引の digest と対象を確認する |
| `FillUnits` に届く索引探索の `ContentUnitIndexSearchState.NotFound` | `AcquireUnitIndexUnavailable` | 取得元の公開と接続を確認する |
| `FillUnits` に届く索引探索の `ContentUnitIndexSearchState.IdentityMismatch` | `AcquireUnitIndexInvalid` | 索引の digest と対象を確認する |
| `UnitFailed`・`Incomplete` | `AcquireUnitFailed`・`AcquireUnitsIncomplete` | 前者は失敗した単位とその原因を確認し、後者は cache の空きや他の操作を確認して同じ索引で組を取り直す |
| `FailedOutcome` に渡る worker の失敗 | `AcquireWorkerFailed` | 取得のエラーを確認して原因を直し、取得をやり直す |

取得の Framework 結果の写しは `Fill`・`FillUnits` で code を決める。単位の結果を使う時は最終の単位の状態を優先し、成功と途中の `UnitRevision` は失敗の code を持たない。取消は既存の interruption で `Cancelled` と `CancelledByReload` を分ける。詳細に元の reason を残す。Verify の段の失敗は、build と publish を `PurposeStages.Produce` の呼び出し境界で、install・bridge・Play 開始を `VerifyPlaySequence` の段で区別する。既知の検査の失敗は `PlayRefusal` を持つ例外か戻り値でそのまま渡し、文面で再分類しない。`ScriptCompileErrors` は Console で compile error を直す案内、`CompilingOrImporting` は処理が終わるまで待つ案内とする。

| 結果 file・配布先の検査 | code | 次の操作の趣旨 |
|---|---|---|
| 結果 file が無い／読めない／必須欄が無い | `PublishedResultMissing`／`PublishedResultUnreadable`／`PublishedResultIncomplete` | 正しい結果 file を選び、読めないか不足する場合は batch の出力を取り直す |
| batch が失敗した | `PublishedBatchFailed` | batch の失敗を直して再実行する |
| 配布フォルダが選ばれていない | `PublishedDirectoryNotSelected` | 配布フォルダを選んで操作をやり直す |
| `transport.json` が無い／読めない | `PublishedManifestMissing`／`PublishedManifestUnreadable` | 選んだ配布フォルダと manifest を確認する |
| digest・revision・宣言が違う | `PublishedResultMismatch` | 同じ batch の結果と配布物を選び、宣言の不一致ならローカル宣言も照合する |
| manifest に宣言が無い | `PublishedManifestDeclarationMissing` | 新 menu path の Delivery の手入力経路を使う |

Play 押下の `WithAcquisitionResult` は再判定そのものの code・次の操作を保つ。`AcquisitionStateChanged` は待ちの間に Editor が変わった code・次の操作を使う。取得の結果と `Re-check` は理由の詳細とし、取得自身の code は取得結果に残す。
- **変える既存の file（拒否の文の型の置き換え。挙動は変えない）:** `PlayEntryDecision.cs`（504、+20）、`PlayEntryTransaction.cs`（574、+15）、`PlayEntryInterceptor.cs`（493、+15。保持の根の宣言の結果を record に渡す所を含む）、`PlayEntryCandidates.cs`（336、+10）、`PlayEntrySelection.cs`（74、+5）、`PlayAsLauncher.cs`（168、+5）、`PlayHostAccess.cs`（112、+5）、`ContentDeliveryWindow.cs`（§3.2）、`ContentDeliveryPlayBridge.cs` と `SampleGamePlayHost.cs`（案内の文字列のみ、§3.6）、`ContentAcquireLauncher.cs`（961、+20）、`ContentAcquireContract.cs`（151、+10）、`PlayEntryVerifyReservation.cs`（119、+20。§3.1 の Verify の状態を含む）、`VerifyPlayLauncher.cs`（567、+15）、`PlayerOverlayLaunch.cs`（527、+15）、`PlayerOverlayAttemptRecord.cs`（233、+10）、`PlayablePlayerLocator.cs`（113、+5）。
  - 行数の警報（500 行超）: `PlayEntryDecision`・`PlayEntryTransaction`・`ContentAcquireLauncher`・`VerifyPlayLauncher`・`PlayerOverlayLaunch`・`PlayEntryRecord`。どれも非分割が妥当: 変更は理由の型の置き換えで、各 file の責務（判定・transaction・取得・Verify の順序・Player の起動・record）を増やさない。文の雛形と次の操作は `PlayRefusal` へ出すので、各 file の文はむしろ減る。

### 3.4 Build の回復（挙動を変える部分）と record の追記の欄

今は `NoVerifiedCandidate` の Blocked の record がある限り、窓は Build のボタンを出し続け、押すたびに Verify の予約を試みる。変える点は次で、D3（互換な候補が無い時だけ Build を明示の回復として 1 回出す）の実現である。

1. **出す条件。** Play の押下の record が `Blocked` で、経路が Source 以外で、候補なしの判定が `VerifyPlayBuild` の回復を返した時に Build を出す。取得の開始が拒まれた `AcquisitionRefused` と取得後も候補が無い場合を含む。`NoVerifiedCandidate` の rule だけでは出さず、`Acquiring`、回復を持たない Blocked、窓から独立して始めた取得・Verify・Player の拒否では出さない。
2. **1 回だけ。** `Reserve` は表示時の押下 ID と宣言を予約へ渡す。旧 JSON の回復は、表示時の ID が無い保存値の写しと、予約時の読み直しが完全に一致する時だけ、その record に押下 ID を割り当てる。表示した旧 record と異なる値や、別の ID が既にある時は拒む。`Schedule` の後の `RunAsync` が登録・busy・宣言を再確認し、表示していた押下 ID と現在の ID が一致し、回復条件が続く時に `recoveryTaken` を書いて、直後に `ports.Verify` を呼ぶ。予約時や遅延後の拒否、別の押下への置換では消費せず、予約を解く。Verify が `Produce` に入る前の `Start` で結果を返した場合（検査での拒否・取消・失敗）は、押下 ID がまだ一致する時だけ `recoveryTaken` を戻す。`Produce` 以降に進んだ結果、開始の有無を確認できない例外、別の押下の record では戻さない。通常の Verify ボタンは回復の消費を行わない。
3. Source への切り替え（`SwitchToSource`）は、Build と並べて選択肢として出し続ける（M-04: 条件を満たす利用者の選択肢で、救済の保証ではない）。次の操作の文に「Source の経路は保存した Scene の今の内容で遊ぶ」事を含める。自動で切り替えない（今のまま）。

record の JSON（`SessionState` の `OSM.PlayEntry.Record.v1`）に追記する欄（旧 JSON は欄が無く、読み口は `Unset`、`recoveryTaken` は偽と読む）: `pressedUtcTicks`（押下の時刻）、`pressId`（押下ごとの ID。入場 ID と独立。同じ押下の `Acquiring` から `Blocked`／`Planned`、reload 後の決着まで引き継ぐ）、`selectionOrigin`、`refusalCode`・`nextAction`・`refusalTier`、`recoveryTaken`、`wired`（§3.5）、`retentionStatus`（保持の根の宣言の結果。`PlayEntryInterceptor.cs:409-415` が宣言の結果を受け取った所で record に渡す。A3、A2-8）。`PlayEntryRecord.cs`（679、+60 の見込み。下記の入場 ID の処理を含めて B で更新）。

現 Play への所属を読むため、`PlayEntryRecord` が record の入場 ID と `SessionState` の現在の入場 ID（`OSM.PlayEntry.ActiveAdmission.v1`）を持つ。書き手は既存の `PlayEntryInterceptor.OnPlayModeStateChanged` とそこから呼ぶ `PlayEntryRecord`。現在の入場 ID は `ExitingEditMode`、`ExitingPlayMode`、`EnteredEditMode` で消す。`EnteredPlayMode` でも先に空にし、既存の `Transaction.OnEnteredPlayMode()` がこの入場を入口の押下が所有したと返し、観測中の record に同じ通知で入場を書いた時だけ、新しい空でない ID を record と現在の入場 ID の両方に置く。通常の入場記録・起動の集計・閉じ方は既存のまま扱う。入口が押下の record を所有せずに入った Play では ID を発行しない。既存の `PassThrough` でも、その押下の record を入口が書き、入場を所有する場合は同じ規則を適用する。record の `Changed` を通知する時には両方の ID の更新を終え、toolbar が途中の組をキャッシュしないようにする。同じ Play 中の domain reload では `SessionState` の両方の ID が残り、初期化時には作り直さない。所属の読み口は §3.1 の条件を適用する。

### 3.5 record の観測と書式（S5-a・S0-d から移送）

- **実際に繋いだ版。** `PlayEntryRecord.ObserveLog` が今は印としてだけ使う `ContentResolution` の行（Runtime の `AbstractApplicationInitializer.FormatWired`、`AbstractApplicationInitializer.cs:979-988`。`wired=true provider=… contentSet=… revision=… target=… manifestSha256=…` と、上書きがある時の末尾の `overlayProvider=…`）から、`provider`・`contentSet`・`revision`・`manifestSha256`・`overlayProvider` を record の `wired` に読む。`wired=false reason=…` の理由は `reason=` から行末までを読む。所属が §3.1 の「未入場」の record は「Play に入っていない」という理由つきの `NotApplicable` とする。それ以外の適用可否は押下時の `record.effectiveMode` で読む。`addressables` は理由つきの `NotApplicable` とし、通常の Source では実際にこの行が来ない。明示設定で `directory` になった Source の素通りも、Built や単位の経路と同じく、行が無い場合や `wired=false` を `Unconfirmed` とし、`wired=false` の `Note` に理由の全文を出す。実効モードが空の record で版の証拠も無い時は `Unconfirmed`。適用対象の壊れた行は `Unreadable`。印としての今の扱い（照合の `matched`）は変えない。Runtime の行の形は変えない。key の名前は test で Runtime の `FormatWired` の実の出力と突き合わせる（`FormatWired` は internal で、Runtime の `AssemblyInfo.cs:13` が `SampleGame.Tests.Editor` を friend にしている）。
- **照合の表示。** 照合の欄が空の時を「対象外」（rule が LocalEditsRoute でない、または overlay が無い）と「未確定」（対象だが閉じていない）に分けて読み口に出す。`NotEntered`・`unconfirmed`・`mismatch` を別の状態として出す。`copiesRemoved` の空は「未確定」。
- **Console の 1 行の token（S0-d）。** `reason` は従来どおり引用符で囲む。snapshot・intake・origins・warnings と新しい `next` は空白・`,`・`"`・`\` がある時に引用符で囲む。`"`・`\` は `\` で escape し、CR と LF はそれぞれ文字列 `\r`・`\n` にする。key の名前と並びを保つ。B は `[PlayEntry]` の 1 行と token を読む tools を棚卸しし（`tools/s5a-play-record.ps1` の行待ちを含む）、影響のある consumer だけを修正して AC18 の互換確認に渡す。

### 3.6 menu の root

- `Tools/OSM/` の 10 項目を `OneStarMaker/` の下へ移す: `OneStarMaker/Play Entry`、`OneStarMaker/Content/Delivery`、`OneStarMaker/Content/Play Playable Player With Local Edits`、`OneStarMaker/Content/Build <宣言>`（5 個。host の menu のまま。S5-b）、`OneStarMaker/Content/Build BS4 Spring Player`、`OneStarMaker/Content/Build Spring Playable Player`。Framework の既存の `OneStarMaker/` の項目は変えない。
- MainToolbar の要素の id `OSM/Play Entry`（`PlayEntryWindow.cs:58-67`）は menu ではないので変えない。
- 旧 path を案内する code の文字列を同じ変更で直す: Framework の Variant の 6 か所（`VariantCheckoutReportWindow.cs:101`、`VariantFilteringBuildScript.cs:49`、`VariantHybridPlayModeRegistrar.cs:33`、`VariantHybridPlayModeScript.cs:49`、`VariantRemoteBuildBatch.cs:76`、`VariantRemoteBuildSetup.cs:62`。利用者向けの文字列だけで、API・挙動は変えない。A3、A2-9。Framework の文字列が SampleGame の menu を案内している事自体は S5-d の移設で解く）、SampleGame 製品の案内 6 か所（`PlayAsLauncher.cs:96,101,118`、`VerifyPlayLauncher.cs:367`、`ContentDeliveryPlayBridge.cs:251`、`SampleGamePlayHost.cs:26`）、retired の script の error の文（`tools/rebuild-remote.ps1:17`・`tools/serve-addressables.ps1:16`）、test（`PlayHostMenuTests`・`PurposeLaunchSettingsTests`・`PublishedDirectoryReceiveTests`）。旧 path の再出現を禁じる guard の test（`PlayHostBoundaryTests.cs:55`、`PurposeLaunchSettingsTests.cs:114-115`）は旧 path の文字列を持ち続けてよく、AC14 の許可の一覧に入れ、新しい root でも同じ禁止（宣言ごとの `Play As`・`Verify Play` の menu）を足す（A3、A2-10）。
- 文書（README、Architecture 04・18・20・24・35 章、`tools/Artifacts/README.md`）は Phase D の harvest で直す（上位計画 §5 の README の段落。結果に依る文書を受け入れ条件にしない）。
- 変える file: `PlayEntryWindow.cs`、`ContentDeliveryWindow.cs`、`PlayerOverlayLaunch.cs`、`SampleGameContentBuild.cs`（246、host）、`SampleGamePlayerBuildCoordinator.cs`（349、host）の menu の文字列と、上の案内の文字列。

### 3.7 test の配置

`unity/Assets/SampleGame/Tests/Editor/Build/`（namespace `SampleGame.Tests.Editor.Build`）に新規 `PlayStateViewTests`・`PlayStateRowsTests`・`PlayStateGameViewTests`・`PlayRefusalCatalogTests`・`PlayEntryBuildRecoveryTests`・`PlayEntryMenuRootTests`・`ContentDeliverySettingsTests`（各 0→約 150〜350）。既存の `PlayEntryRecordTests`（445）に実際に繋いだ版・照合の区別・token の引用・追記の欄の旧 JSON の case を足す。`PlayHostBoundaryTests`（109）は新規の file を機構の一覧に足す。§3.3 の例外に伴う期待値の変更（例 `PublishedDirectoryReceiveTests` の menu path）は B が理由と一緒に §6 に列挙する。

## 4. 受け入れ条件

| ID | 条件 | test（新規は予定の完全名。namespace は `SampleGame.Tests.Editor.Build`） | 観測する結果 |
|---|---|---|---|
| AC1 | P1 | `PlayStateRowsTests.EveryViewFieldAppearsInARow` | reflection で `PlayStateView` の全ての節の全ての `PlayStateValue` の欄を列挙し、`PlayStateRows.Build` の行の `Key` の集合と突き合わせる。行の無い欄が 1 つでもあれば失敗。GameView 用と MainToolbar 用の行がそれぞれ §3.1–§3.2 の必須欄を含む |
| AC2 | P1・I2 | `PlayStateRowsTests.DisplaysDrawOnlyFromRows`（構造検査） | `PlayEntryWindow.cs` の状態の節・MainToolbar の label と `PlayStateGameView.cs` の source に、`PlayEntryRecord`・`PlayEntrySettings`・`ContentPinFile`・`ContentBaseSelection`・`ContentOriginSettings`・`ContentDeliverySettings`・`ContentAcquireLauncher.LastResult`・`ContentAcquireLauncher.Progress` を直接読む行が無い（新しい操作の入口の行は許可の一覧で除く）。GameView と MainToolbar の描画・label の値が共通の `PlayStateRows` の選んだ行から作られる。`PlayStateGameViewGui.cs` は Player のコンパイル対象から外れ、`UnityEditor` と状態の読み口を参照しない。`PlayStateReader.cs` が `ContentCacheStore` と `ContentRetentionHost` の宣言・回収を参照しない |
| AC3 | I1・P1 | `PlayStateViewTests.EachFieldReportsItsState` | port の偽物で欄ごとに、既知・未設定（file が無い）・使えない保存値（未知の経路・宣言の名前、content set の明示の空）・読めない（例外・壊れた JSON）・対象外（Source の経路の版、overlay の無い照合）・未確定（閉じていない照合、空の `copiesRemoved`）を作り、読み口の `Kind` が期待どおりで、`Known` 以外の欄の行の `Text` が空・`0`・既定値の文字でない。経路の未定義の数値文字列（例 `99`）を含め、使えない保存値は `Invalid` と表示する。入口の判定の読みは現行値と比較する。拒まれた record でも policy の欄と record の到達しなかった欄が行に出る |
| AC4 | I1 | `PlayStateViewTests.PlannedAndWiredRevisionsAreSeparate`、`PlayEntryRecordTests.WiredLineIsReadIntoTheRecord` | Runtime の `AbstractApplicationInitializer.FormatWired` の実の出力（上書きの provider の有る・無しの 2 つ。test から internal を呼ぶ）を record の観測に流し、`wired` の provider・contentSet・revision・manifest・上書きの provider が出力と一致する。計画の版と違う revision を繋いだ時、読み口は 2 つを別の欄に出す。通常の Source（実効 `addressables`）で行なしと `wired=false` は `NotApplicable`。Built と、明示設定による Source の素通り（いずれも実効 `directory`）で行なしと `wired=false` は `Unconfirmed`。実効モードと行が共に無い入場済みの record も `Unconfirmed`。入場しなかった Built の `Blocked` は実効 `directory` でも理由つきの `NotApplicable`。`wired=false` の空白を含む理由は行末まで一致し、Built で形が壊れた行は `Unreadable` |
| AC5 | I2 | `PlayStateViewTests.ReadingWritesNothing` | 実の既定の port で読み口を 10 回作り、窓の行・MainToolbar の label・GameView の部品の行を作った前後で、`EditorUserSettings` の `OSM.PlayEntry.*`、`SessionState` の `OSM.PlayEntry.*`・`OSM.ContentAcquire.*`・`OSM.PlayerOverlay.*`・`OSM.ContentDelivery.*`、`UserSettings/OSMContent*.json` の bytes と最終更新時刻が変わらない。取得・回収の開始は launcher の `IsRunning` と outcomes の件数が変わらない事で見る。cache の store を読み口が参照しない事は AC2 の構造検査で見る（読み口の port に cache の口が無いので、spy で数えない）。製品の `SessionState` に空でない有効な Player 起動前拒否の通知を保存してから、製品の読み口と表示用の行を反復して読む。通知キーの bytes と表示内容が維持されることを照合する。test は前後の値を退避・復元する |
| AC6 | I1・I3・P1 | `PlayStateViewTests.RecordKeepsWhatThePressUsed`、`PlayStateViewTests.RecordMembershipFollowsActiveAdmission`、`PlayStateRowsTests.ToolbarRefreshReflectsCurrentSelection` | 押下（偽の port の `BeginPlanned`）の後に保存の経路・宣言・pin・選んだ base を変える。読み口の `Record` の欄は押下の時の値、`Policy` の欄は今の値。one-play の ledger の選択で押した record は、選択の出所が ledger で、record の宣言は ledger の値。押下 P1 が取得 #3 を経て Blocked になった後に、窓から別の宣言の取得 #4 を始めて終える: `Record` の取得の欄は #3 の結果のまま、#4 は `Operations` の節にだけ出る。所属は、入場通知前の `StartupFailed`、入場済みの `StartupFailed`、同じ Play 中の reload 前後、Exit 後に `EnteredPlay` が残る record、入口が新しい record を所有しない次の Play、観測中で ID が不一致または旧 JSON で欠ける場合を §3.1 と照合する。所属の case は、製品と同じ入場・退場の処理を偽の mode 通知と一時的に退避した `SessionState` で駆動し、入口が所有する `PassThrough` と、入口が押下の record を所有しない入場を区別する。reload は static の読み口を作り直し、同じ `SessionState` から読み直す。GameView の要約で版の行に所属が添う。toolbar は EditMode で前回の Source/A の record と現在の Source/A を持つ状態でキャッシュを作る。`SelectRoute` の直後に Built/A、次の `SelectRunPurpose` の直後に Built/B が描かれることを、次の押下とキャッシュの有効期限の前に実際の選択・refresh 経路から確かめる。前回の record の状態には「前回の Play」を添える |
| AC7 | I4・P3 | `PlayRefusalCatalogTests.EveryCodeHasANextAction` | `PlayRefusalCode` の全ての値で、次の操作の文が空でなく、理由の雛形と同じでない。段が決まっている。§3.3 の code の一覧の名前が全て enum に在る。`PlayRefusal` を空の次の操作で作る口が無い（作れば例外） |
| AC8 | I2・I4・I5・P3 | `PlayRefusalCatalogTests.EachRefusalPathCarriesItsCode`（case の表） | §3.3 の実装 base にある 5 系統の生成箇所を起点に、各行が code と case を持ち、未割当が 0 件である事を照合する。製品の入口（`PlayEntryDecision.Decide`、transaction の port、`ContentAcquireLauncher` の開始と結果、Verify の予約と段、`PlayerOverlayLaunch.Run` の port、Delivery の窓）を使う。新設 code も各 1 case 以上とし、到達しない経路には理由を記録する。`HostNotReady` と `HostInvalid` は系統ごとに 1 case ずつ置く。各 case で、期待する code（一覧の名前で書く。`Unexpected` を期待する case は例外を注入した case だけ）、record・取得の結果・Verify の状態・Player の試行の記録に code と次の操作が入り、窓の行と Console の行（`LogAssert` で捕まえる）に理由と次の操作の両方が出る。Play 押下の reload 待機相の拒否は `PlayRefusalCatalogTests.ReloadOfWaitingPressPublishesRefusal` で製品の接続を検査する。理由の文は §3.3 の互換の規則どおり。旧 path の案内と壊れた Player 観測先の案内は新しい操作と一致する。非書込みの Player 起動前拒否では §3.1 の通知が保存先であり、`PlayStateViewTests.PlayerLaunchRefusalIsSeparateFromObservedAttempt` と `PlayerLaunchRefusalNoticeFollowsEditorSession` の条件を適用する。Delivery の窓だけが所有する拒否は型付きの操作結果と同窓の状態行を照合する。受け取りの Verify 結果は Verify の欄も照合する。取得依頼 file の受付が `Deferred`・`Refused` になった場合は要求側の結果と Console を照合し、窓の Manual 結果は以前の値を保持する。Play 押下の取得の拒否は、その押下の record と行・Console で照合する。 |
| AC8（D1） | I2・I4・I5・P3 | `PlayStateViewTests.PlayerLaunchRefusalIsSeparateFromObservedAttempt`、`PlayStateViewTests.PlayerLaunchRefusalNoticeFollowsEditorSession` | §5 の D1 のシナリオ。既存の観測・試行・診断と、通知の code・理由・次の操作・UTC 時刻・要求先を別個に照合する。通知なし／破損・非 Ready・reload・受理の境界も走らせる。通常観測と、観測先の試行 file の破損・読取失敗とで、code・理由・次の操作が区別されることを窓と Console で照合する |
| AC8（D2） | I4・P3 | `VerifyPlaySequenceTests.RefusalClearsOnlyOnAcceptance` | §3.1・§5.0 の受理・保持の境界を Verify と受け取りの製品入口から検査する。空でない旧拒否を置き、開始前検査中は保持、受理直後の Install 待ちでは消去済みとする。その間に B を `VerifyBusy` で拒み、A の成功完了後も B の通知および窓の行が同じ値で残る。受け取り A → Verify B は予約側の busy と選択した宣言を、Verify A → 受け取り B は sequence 側の busy と結果 file 未読・宣言の `Unconfirmed` を照合する。入力を選ばず操作を始めない場合は旧拒否を保持し、開始前拒否・取消と受理後の失敗はそれぞれの型付き結果を保存・報告する |
| AC9 | I4 | `PlayRefusalCatalogTests.RefusalsAreTypedAndUnexpectedOnlyInCatch`（構造検査） | 機構の file の source で、§3.3 の「型で強制する」の引数と欄が `PlayRefusal` 型である。明記した既存呼び手向けの互換口は型から文字列に変換するだけで、受け側が文面で code を選ぶ経路を持たない。`PlayRefusalCode.Unexpected` で作る式が `catch` の節の中にだけある。素通しの計画（`TestRunnerScene`・`BatchMode`）は検査から除く |
| AC10 | I4 | `PlayEntryBuildRecoveryTests.BuildIsOfferedOnlyWithoutACompatibleCandidate` | 候補なしの判定が回復を渡した Blocked（取得の前、取得の開始拒否、取得の後の再判定）で Build と Source の回復が出る。`Acquiring`、回復を渡さない Blocked（Scene の再利用、衝突、設定の変化、宣言の変化）、経路 Source では Build が出ない。押下が `NoCompatibleCandidate` で Blocked の後に、取得・Verify・Player の拒否が起きても、回復の列は押下の record の物のまま変わらない。どの場合も自動の build・経路の書き換え・Verify の予約が 0（spy） |
| AC11 | I4 | `PlayEntryBuildRecoveryTests.BuildIsOfferedOncePerRecord` | 同じ record で Build を押す。`Reserve` 成功時は未消費で、`Schedule` で捕まえた処理が再確認を通り `ports.Verify` を呼ぶ時点で `recoveryTaken` が真になる。二重押下、遅延後に busy、遅延後に宣言または登録が変化、record が別の押下に置き換わる場合は、その操作の `ports.Verify` 呼び出し 0 で、現在と元の record を消費しない。Verify の開始前の確定結果で `Start` の拒否・取消・失敗なら同じ押下で回復が再表示される。`Produce` 以降で止まった場合は消費済みのまま、結果を待つ間に別の押下へ置き換わった場合はその record を変更しない。予約が解け、条件が整えば回復を押せる。旧 JSON も未消費として扱う。表示後、予約前に別の旧 record や ID 付き record に置き換わった場合は新しい ID の書込みも `ports.Verify` も 0。同じ押下の取得・再判定・reload の決着で押下 ID が継続する事を照合する |
| AC12 | I5・P2 | `PlayStateGameViewTests.CreatedOnlyWhenReady` | 作る判定の純関数を、未採用・未準備・不正・Ready × batch・test runner の Scene で全組み合わせ、Ready かつ非 batch かつ非 test runner の時だけ作る。未採用の時は host の値も読み口も読まない（spy） |
| AC13 | I5・P2 | `PlayStateGameViewTests.OneDrawerAndNoStartupFailure` | Editor 側の検証口を通して部品を観測する。部品の生成と片付けの口を偽の Play の出入り（`EnteredPlayMode` → 重複 → static の参照・callback・行を消す → domain 初期化の口 → `ExitingPlayMode`）で呼ぶ。reload 後に同じ 1 つの部品が再接続され、その後の擬似 `Repaint` に新しい行が渡る。部品が無い場合だけ作り直し、退場中と非 Play では作り直さない。通常の生成は 1 つ、GameObject の `hideFlags` が `HideAndDontSave`、`Update`・`FixedUpdate`・`LateUpdate` の method を持たず、Exit の後に残らない。行の作り直しが Layout の event か `OnGUI` の外だけで起きる。描画の中で例外を起こす偽の行を渡しても、Error・Exception の log が 0（`LogAssert.NoUnexpectedReceived`）で、record の `errorCount`・`exceptionCount`・state が変わらない。描画経路の `PlayStateGameView.cs` と `PlayStateGameViewGui.cs` に `GUILayout.` と `Begin`（`BeginArea`・`BeginVertical`・`BeginHorizontal`・`BeginGroup`・`BeginScrollView`）の呼び出しが無い（構造検査。偽の event では Unity の GUI の clip の検査が起きないため） |
| AC14 | P4 | `PlayEntryMenuRootTests.AllMenusAreUnderOneStarMaker` | `TypeCache.GetMethodsWithAttribute<MenuItem>()` のうち `SampleGame.*` と `OneStarMaker.*` の assembly の全ての menu の path が `OneStarMaker/` で始まる。`Tools/OSM/` の path が 0。`unity/Assets/SampleGame`・`unity/Assets/OneStarMaker/Scripts`・`tools/*.ps1` の source に `Tools/OSM/` の文字列が、許可の一覧（§3.6 の guard の test）の外に無い。新しい root でも宣言ごとの `Play As`・`Verify Play` の menu が無い |
| AC15 | P5 | `PlayStateViewTests.UnreadablePlayerLocationCanBeDiscarded` | 壊れた観測先（読めない JSON、pid の欠け）の時、読み口の Player の欄が `Unreadable` と code `PlayerObservationUnreadable` の次の操作を持ち、窓の捨てる操作（確認を偽で通す）が `EraseUnreadable` を 1 回呼び、その後の `PlayerOverlayLaunch.Run` の port が保留の拒否をしない。理由と次の操作が再起動を要求せず、前提となる観測先の問題と窓での回復を示す。正常な観測先・観測中の時は捨てる操作が出ず、呼んでも消さない |
| AC16 | P5 | `ContentDeliverySettingsTests.UnsetAndEmptyAreDistinct` | content set と表現の未設定は host の既定で埋まり、明示の空は空のまま読まれ読み口で `Invalid`。保存した file の 2 欄の明示の印が、窓で入れた値なら真、既定から埋めた値なら偽。旧 JSON（印が無い）の空文字は未設定と読み既定で埋まり、空でない値（例 `custom`）は保持される。`cacheRoot` の空は今のまま既定の場所と読み、`Invalid` にしない |
| AC17 | P5・P3 | `ContentDeliverySettingsTests.NotReadyRefusesNewOperations` | host が未採用・未準備・不正の時、Prepare・Use For Next Play・受け取り・Verify は `PlayRefusal` の code と次の操作で拒み、設定の file に書かず、ledger を作らない。Cancel は届く。Ready でも Play 中の Prepare は `PlayInProgress`、Prepare と受け取りの失敗は §3.3 の該当 code と次の操作を表示する。非 Ready で開いた後に Ready になった時、次の操作は host の既定を読み直してから動く |
| AC18 | I1 | `PlayEntryRecordTests.MatchStatesAreDistinguished`、`PlayEntryRecordTests.ConsoleTokensRoundTrip` | 照合の欄の空を「対象外」と「未確定」に分け、`NotEntered`・`unconfirmed`・`mismatch` が別の値で出る。空白・`,`・`"`・`\` を含む Scene 名と理由・次の操作と、CR・LF・文字としての `\n` を含む例外文で Console の 1 行を作り、物理行が 1 行で token が元の値に戻る。B の棚卸しで対象となった実 consumer の行待ち・field 読取も、従来の key と引用済みの行で通る |
| AC19 | I5 | 既存の test の非退行 | §5 の判定必須の既存の class が通る。変えた test は §6 に理由と一緒に列挙したものだけ。別 root の非書込み拒否時の `WriteAttempt` 0、B に記録が無い場合の非生成、観測者自身の終端処理と同じ root の置換は従来どおり。revision 4 は B に旧記録が存在する対照も AC8 で確認する |
| AC20 | P2・I1・I5 | §5 の実 Editor の確認 R3 | 実 Editor の Play に GameView の部品が 1 つ在り、実 `Repaint` の試行と最初の描画完了が `enteredPlayTime` から 15 秒以内にあり、描画失敗数は 0。窓内の描画完了が採れない場合は I5 の証拠が未取得。最後の完了回の行の列が同じ時点の読み口から作った GameView 用の行と一致し、所属（現 Play）・経路・宣言・計画と実際の版を含む。record の `errorCount`・`exceptionCount`・state は R2 の既存の期待と同じ。Exit の後に部品が無い |

失敗の経路を含む条件: AC3・AC5・AC6・AC8〜AC11・AC13・AC15・AC17。不変条件ごと: I1 は AC3・AC4・AC18、I2 は AC2・AC5、I3 は AC6、I4 は AC7〜AC11、I5 は AC12・AC13・AC20。

時点の曖昧さの例（AC6）: 押下の後、取得を待っている間に経路を変えた時、record の経路は押下の時の値（合格）。record の経路を今の設定で上書きして表示する（不合格）。S5-b の契約で待ちの間の選択の変化は理由つきで Blocked になるので、その Blocked の record も押下の時の経路と、code `SelectionChanged` を持つ。

## 5. テストとレビュー計画

- 単体テスト: §3 の新規の型ごとに §4 の test。Unity の `AssetDatabase` を使わない（`TypeCache` と `SessionState`・`EditorUserSettings` の退避と復元は使う）。待ちは信号か port。
- 差し戻し中の起点 `-Filter`: `SampleGame.Tests.Editor.Build.(PlayState|PlayRefusal|PlayEntryBuildRecovery|PlayEntryMenuRoot|ContentDeliverySettings|PlayEntryRecordTests|PlayHostBoundaryTests|PlayHostMenuTests|PurposeLaunchSettingsTests)` と、変えた型・member を参照する既存の test の class を検索で足したもの。
- 判定必須テスト（GO 候補 head）:
  - 受け入れ条件の表の test と AC19 の既存の class の限定 run 1 本: `pwsh tools/run-tests.ps1 -WithGraphics -Filter '<下の class の完全名を | で結んだ正規表現>'`。対象の class: AC1〜AC18 の新規 7 class と `PlayEntryRecordTests`、AC19 の既存の class（`PlayEntryDecisionTests`・`PlayEntryTransactionTests`・`PlayEntryAcquisitionTransactionTests`・`PlayEntryCandidatesTests`・`PlayEntryUnitCandidatesTests`・`PlayEntryUnitTransactionTests`・`PlayEntryLocalEditsDecisionTests`・`PlayEntryLocalEditsTransactionTests`・`PlayEntryOverlayRecordTests`・`PlayEntryOverlayTests`・`ContentAcquireLauncherTests`・`ContentAcquireOutcomesTests`・`ContentAcquireRequestsTests`・`ContentUnitAcquireStepTests`・`ContentDeliveryPlayBridgeTests`・`ContentBaseSelectionTests`・`ContentPinFileTests`・`ContentRetentionHostTests`・`PlayHostAccessTests`・`PlayHostBindingTests`・`PlayHostMenuTests`・`PlayHostBoundaryTests`・`PurposeLaunchSettingsTests`・`PlayerOverlayLaunchTests`・`PlayerOverlayStartupObserverTests`・`PlayerCompatibilityTests`・`PlayablePlayerLocatorTests`・`PlayerBaseInstallTests`・`VerifyPlaySequenceTests`・`PublishedDirectoryReceiveTests`・`PublishedOriginAcquireIntegrationTests`）。namespace の部分一致にしない（S5-b の移送 (8): `[Explicit]` の scenario の段を拾う）。判定 C の担当は選んだ class に `[Explicit]` が無い事を source で確かめ、表の test が全て XML に在って `Passed` である事を source と XML で突き合わせる。表・XML に無い、または `Passed` でない test は証拠不足。
  - 誤った実装の patch の run（下表の X1〜X13・X15〜X17 は指定の限定 filter。X14 は既存の R3 を使う）。
  - 実 Editor の確認 R3（下）。
- 誤った実装の patch（判定 C の担当が言明から書く。名指しの test または実 Editor の確認が指定の理由で失敗することを照合する）:

| patch | 言明 | AC | 名指しの test | 限定 filter |
|---|---|---|---|---|
| X1 | `PlayStateRows.Build` から pin の行を 1 つ消す | AC1 | `PlayStateRowsTests.EveryViewFieldAppearsInARow` | `PlayStateRowsTests` |
| X2 | 読み口が読めない base の選択の JSON を `Known` の空の値にする | AC3 | `PlayStateViewTests.EachFieldReportsItsState` | `PlayStateViewTests` |
| X3 | 読み口の実際の版に計画の `revision` を入れる | AC4 | `PlayStateViewTests.PlannedAndWiredRevisionsAreSeparate` | `PlayStateViewTests` |
| X4 | 読み口の `Record` の取得の欄を `ContentAcquireLauncher` の最後の結果から取る | AC6 | `PlayStateViewTests.RecordKeepsWhatThePressUsed` | `PlayStateViewTests` |
| X5 | 読み口の組み立ての中で `ContentDeliverySettings` の保存を呼ぶ | AC5 | `PlayStateViewTests.ReadingWritesNothing` | `PlayStateViewTests` |
| X6 | `PlayRefusal` の code の 1 つの次の操作を空文字にし、作る口の検査を外す | AC7 | `PlayRefusalCatalogTests.EveryCodeHasANextAction` | `PlayRefusalCatalogTests` |
| X7 | `PlayEntryTransaction.OnBeforeAssemblyReload` が呼ぶ `PlayEntryDecision.PressInterruptedByReload` の待機分岐で、`ReloadInterruptedPlay` を catch 外で例外文つきの `Unexpected` に置き換える。別の run で、判断関数の code はそのままにして、transaction が待機相でも reload で計画を null として返す | AC8・AC9 | 前者は `PlayRefusalCatalogTests.ReloadOfWaitingPressPublishesRefusal` の code 不一致と `PlayRefusalCatalogTests.RefusalsAreTypedAndUnexpectedOnlyInCatch` の失敗。後者は `PlayRefusalCatalogTests.ReloadOfWaitingPressPublishesRefusal` が同じ押下の拒否 record・行・Console を欠いて失敗 | `PlayRefusalCatalogTests` |
| X8 | Build の回復を、拒否の code によらず全ての Blocked で出す | AC10 | `PlayEntryBuildRecoveryTests.BuildIsOfferedOnlyWithoutACompatibleCandidate` | `PlayEntryBuildRecoveryTests` |
| X9 | `Reserve` の時点で `recoveryTaken` を書く。遅延後の busy で誤消費する case が落ちる | AC11 | `PlayEntryBuildRecoveryTests.BuildIsOfferedOncePerRecord` | `PlayEntryBuildRecoveryTests` |
| X10 | GameView の部品を host の状態によらず作る | AC12 | `PlayStateGameViewTests.CreatedOnlyWhenReady` | `PlayStateGameViewTests` |
| X11 | GameView の部品の `OnGUI` の例外を `Debug.LogException` で出す。別の run で、描画を `GUILayout.BeginArea` と `EndArea` の対で囲む | AC13 | `PlayStateGameViewTests.OneDrawerAndNoStartupFailure` | `PlayStateGameViewTests` |
| X12 | `ContentDeliverySettings` の保存が既定から埋めた content set の明示の印を真にする。別の run で、印の欄が無い旧 JSON の空でない値を host の既定で上書きする | AC16 | `ContentDeliverySettingsTests.UnsetAndEmptyAreDistinct` | `ContentDeliverySettingsTests` |
| X13 | `EraseUnreadable` を観測先が正常な時にも呼ぶ | AC15 | `PlayStateViewTests.UnreadablePlayerLocationCanBeDiscarded` | `PlayStateViewTests` |
| X14 | GameView の `OnGUI` で `Repaint` の試行を数えた直後、描画の前に戻る。部品の生成と要約の組み立ては通す | AC20 | R3 が起動の窓内の試行あり・描画完了 0 を観測して失敗する | R3（`-CheckStateView`） |
| X15 | `PlayerOverlayLaunch` の別 root 拒否だけ通知を書かない。拒否結果と既存の出力は残す | AC8 | `PlayStateViewTests.PlayerLaunchRefusalIsSeparateFromObservedAttempt` が B の拒否通知の行を欠いて失敗 | `PlayStateViewTests` |
| X16 | 状態の読み口が通知を読んだ直後に消去する | AC5 | `PlayStateViewTests.ReadingWritesNothing` が事前に保存した空でない通知キーの変化で失敗 | `PlayStateViewTests` |
| X17 | 受け取りの成功完了時に `StoreRefusal(…, null)` を呼ぶ。受理時の消去は残し、後から拒まれた B の通知だけが誤って消える | AC8（D2） | `VerifyPlaySequenceTests.RefusalClearsOnlyOnAcceptance` の受け取り A の case が成功完了後の B の通知・行の消失で失敗 | `VerifyPlaySequenceTests` |

- 全回帰ゲートの適用除外: なし。証拠の監査（省略）と外部実装レビューの後に、最終の head で 1 回流す。
- 全回帰ゲートの実行条件: `pwsh tools/run-tests.ps1 -WithGraphics`（空 filter）。
- 統合・Unity テスト: 上の限定 run だけ。PlayMode の test は足さない。
- 操作・実行時・目視条件の検証経路:
  - **R3（GameView の描画。AC20）。** 実行担当は動作確認と判定 C の実行担当（B の session とは別）。Windows の `ProjectVersion.txt` の Unity と検証用 checkout E で、既存の `tools/s5a-play-record.ps1` に追加する `-CheckStateView` を使う。EditMode のうちに `EditorApplication.ExecuteMenuItem("Window/General/Game")` で GameView を出し、前面の tab を eval で確認してから、Domain Reload 有効・spring-full・Source で `EnterPlaymode` する。起動の 15 秒の観測窓を閉じる前に GameView を描かせる。移行中に確認の eval を送らず、R2 の起動観測を待ってから記録を読む。GameView の準備に失敗した場合は取得失敗として記録する。観測窓内に描画が無ければ、後から GameView を出しても I5 の証拠として採用しない。 [Unity 6.6 GameView のメニュー](https://docs.unity.cn/6000.6/Documentation/Manual/GameView.html)
    - `Wait-ScenarioEditor` で有効な標本を読むたびに保持し、完了回数が 1 以上になるまで 30 秒の読取窓で待つ。完了が無ければ最後の有効な標本（完了 0 を含む）を保存し、標本自体が無い場合は取得失敗にする。同一 eval で部品数、最初の試行と完了の時刻、試行・完了・失敗の回数、最後に描いた行、今の読み口の要約、`recordInPlay` を読む。部品は 1 つ、試行・完了とも 1 以上、失敗 0、時刻は両方 `enteredPlayTime` 以上かつ `enteredPlayTime + StartupObservationSeconds` 以下（現行 15 秒）。計時はどちらも `EditorApplication.timeSinceStartup`。窓内の時刻を照合できない標本は I5 の証拠不足とする。
    - 描いた要約と読み口の Key・Kind・Text の列が一致し、所属「現 Play」、経路 `Known: Source`、宣言 `Known: spring-full`、計画と実際の版（実際の版は `NotApplicable` と Source の理由）が出る事を確認する。record の `errorCount`・`exceptionCount`・`state` は R2 と同じ。DebugSocket の hierarchy の結果は取得できた時だけ記録する。Exit 後は部品数 0 を確認し、R2 の復元手順で準備に伴う設定も戻す。
    - R3 の JSON に入場時刻と描画時刻・回数・行、比較に使った読み口の行、Play/Exit の状態、失敗時に取得した標本を残し、Editor log とともに判定 C の証拠にする。X14 は同じ前面準備と手順で、窓内の最初の試行、部品と要約あり、描画完了 0、描画失敗 0 を照合する。

  - R3 の版の欄は Source の実 Editor で確認する。Built の実際の版の値は AC4（EditMode）で示す。
  - 物理のクリック・描画のピクセル・文言の見た目は確かめない（見た目は gate にしない）。
- 未知の操作経路の疎通結果と、必要な検証支援・確認地点:
  - **A3 の配置比較（2026-12-24）。** `b642969b` の専用 checkout で Unity 6000.6.9f1 / Direct3D 11 を開き、空の Scene の Play 中に、同じ `OnGUI` を持つ一時の internal `MonoBehaviour` を両方の assembly から `AddComponent` した。`SampleGame.DependOnAll.Editor` は `Can't add script behaviour … because it is an editor script` を出して null を返した。`SampleGame.DependOnAll` の `#if UNITY_EDITOR` で囲んだ部品は追加に成功し、GameView の実 `Repaint` で描画の完了を記録した。 §3.2 の配置を採る。既存の Editor から Runtime への参照と `AssemblyInfo.cs` の `InternalsVisibleTo` で足り、Framework、asmdef、friend は変更しない。この比較は配置の成立確認で、実装後の R3 は AC20 の全条件を確認する。
  - eval で Play の間に部品を読む経路: 既存の R2 が Play の間に record を eval で読んでいる（`tools/s5a-play-record.ps1:260`）ので、同じ eval の時点で読める。部品の行の写しを読む internal の口は新しいので、初回確認は動作確認。
- 人間の判断が必要な条件: なし（見た目を gate にしない）。
- 高コスト証拠: なし（新しい build・LAN・Player の起動は無い）。
- 判定 C の照合 script の方式: なし。判定 C の担当が XML・step・R3 の JSON を §4・§5 の期待と直接比べる。
- 機械検査: `pwsh tools/contract-audit.ps1`、`pwsh tools/docs-audit.ps1`。`PlayHostBoundaryTests`（新規 file の分類）。
- 発見 C では AC8 の表から出発せず、実装 base の 5 系統の理由・失敗の生成箇所を独立に列挙し、Phase B が作った割り当て表と照合する。AC8 の未割当 0 は表に載っている行の照合結果なので、拾い落とした生成箇所はこの差で確かめる。
- A0/A1 主担当・モデル・ベンダー: Anthropic の Claude の session（この HANDOFF の起草と A3 の統合）。
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`。flow.md の工程の深さ）。構造・契約のレビュー（発見 C）、検証（判定 C）、全回帰ゲートは行う。
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は起草と同じ系列（Anthropic の Claude）の別の subagent で、互いの所見を渡していない。同じ系列なので共通の盲点がありうる。

### 5.0 revision 4 の検証と後続工程

- **D1 の製品経路。** menu が委譲する `Launch → Run` を呼び、製品の通知保存・読み取りと行の生成を使う。fixture は host、時刻、process、artifact root を差し替える。既存の Console 出力と dialog の呼出しを分離して、Console は製品の出力経路を `LogAssert` で捕まえ、dialog の表示呼出しだけを spy にする。実 Player の起動は不要。A の同一世代の Pending を観測し続けて B を拒む場合、A の記録の bytes・最終更新時刻と観測先の raw JSON、B が既存なら bytes・最終更新時刻、未作成なら不在を比較。 `WriteAttempt`・観測先の write/erase・install・process 起動の呼出しは 0。A の試行の出所・PID・startup と、B の通知の code・理由・次の操作・時刻・要求先を同じ窓の行から別々に照合する。観測者が A の終端を確定して B に進める既存の組と、同じ root の既存の挙動も AC19 で照合する。観測者の再照合で A の disk 上の新しい Pending 世代を引き継いだ後も、B は拒否される。観測者だけが世代を更新し、A/B の file と B の拒否通知の出所はそれぞれ保持する。同じ root で新しい要求が `NoPlayablePlayer` で止まって記録を書き、次の pump 前に旧い観測先と新しい試行が併存する場合も読む。新しい試行の pid・起動時刻は旧観測と一致せず、新しい試行の拒否を観測中の A の結果として表示しない。
- **D1 の寿命・失敗・副作用。** 未準備と不正を `Launch` で拒み、port 作成 0、観測中 A の行と host の行の横で通知を読む。未採用は無言で既存通知を保持。観測先キー破損と、正常な観測先が指す試行 file の欠損・破損を区別する。キー破損の起動前拒否は通知と観測診断を別々に表示し、明示回復まで raw キーを保持する。試行 file の `Corrupt`・`Unreadable` で観測が休止する場合は、再照合後も観測先と A/B の file を保持したまま `PlayerObservationRecordUnreadable` を通知する。A の記録先と読めない原因を理由に出し、待機ではなく復旧か別名退避と再試行を案内する。通常の Pending では `PlayerStillObserved` と起動結果を待つ案内を確認する。破損した試行 file を fixture 内で別名退避して再試行し、観測者が元の file の不在から該当世代の観測を閉じて B の受理に進み、退避した file の bytes を保つことを確認する。明示回復後も通知時刻を保持し、次の受理で消す。別コード・時刻の拒否で通知を置換した後、通知側と読み手の instance を作り直し、同じ製品 `SessionState` から復元する（reload 等価、既存セッション API の範囲。別 process の初期状態は空の保存 port で対照）。破損した通知の読み取りも独立して確認する。AC5 の反復読取に新キー・観測先キー・A/B file・書込み spy を足し、正常・非 Ready・破損時とも読み取りによる保存・消去・観測ポンプ・process 確認が 0 と示す。Layout で消費する実の窓用行を読み、試行 record の値を通知で上書きしない。実行は B の T1 と判定 C の描画あり EditMode。受理後に候補なしとなるケースで、通知が `LocatePlayer` の時点で消え、その後は新しいディスク試行が表示されることを確認する。保存キーと fixture file は退避・復元する。
- **D2〜D4 は Phase B の修正入力。** D2 は §6 の base の生成箇所ごとに、Verify の開始・入場前競合・map 不在、取得の受付と worker 結果、Delivery の既存拒否など、入口→該当の record / 結果→実際に各窓が消費する行→Console を照合する。補助関数の直接呼出しでは入口の証拠にしない。取得は、窓の `Start(ports)`（`Manual`）、Play 押下の `Start(ports, PlayEntry)`、取得依頼 file の `Start(ports, Request)` を各製品入口から通す。`Manual` は窓の操作結果、`PlayEntry` は押下 record とその行、`Request` は要求側の結果を観測する。それぞれ Console も確認し、`PlayEntry`・`Request` の受付結果を Manual 履歴に混ぜない。Delivery は `RunWindowOperation` から製品の `Report` と `_status` の状態行、Verify は公開入口から保存と報告まで通す。受け取りは Install を信号で止め、その間に前の Verify 拒否が消えたことを確認する。開始前拒否・取消と、受理後の失敗が出る場合も分ける。A の Install 待ち中に B を `VerifyBusy` で拒否し、A が成功しても B の通知（AC8（D2）の宣言の既知／未確定、時刻・code・理由・次の操作）が残ることを Verify と受け取りの共通 sequence の製品経路で照合する。D3 は AC8 の判断関数の直呼びを `ReloadOfWaitingPressPublishesRefusal` に置き換え、`OnExitingEditMode` で `WaitingForTick` を作り、`PlayEntryTransaction.OnBeforeAssemblyReload` と `PlayEntryInterceptor` の製品が使う reload 通知・`MarkBlocked` の経路から、同じ押下の拒否が保存され窓と Console に出るまで通す。X7 は code 不一致・構造違反の run と、transaction が計画を落とす run を分ける。D4 は X13 の窓操作からの `EraseUnreadable` 呼出しを no-op より外側で数える seam を使い、正常時 0、破損かつ確認済み 1、取消 0 を照合する。削除自体の呼出し数では代用しない。追加 seam は既存 Editor assembly 内で既存の処理・表示を通す。
- **再利用と動作確認。** 84/84 の限定 EditMode と R3 の原証拠は `050ebadf2b88fa1e75e9bbf2afa45fab1664f5f8` に属する。新 head の D1〜D4 と修正の影響範囲は B の限定 run で取得し、判定 C の必須 class の XML と named patch の結果を新 head で揃える。GameView 用行・購読と描画・Play record / 入退場・driver・実行環境の差分が R3 の各観測に及ばないと判断担当が示せる時は旧 R3 の該当分を出所つきで再利用する。影響があれば別の動作確認／判定 C の実行担当が §5 の E で必要分を取得する。X14 の負例はこれから取得する。最新 develop の起動時 telemetry・保持観測・runner と #305 の取り込みの影響をこの照合に含める。
- **工程と終了条件。** 凍結後は別 session の B → 必要な動作確認 → 同じ Draft PR に実装を push し head・引継ぎ票を固定 → 別 session の発見 C（D1〜D4 と AC8 の独立棚卸し、復帰は修正差分） → 別の判定 C（限定 run、patch、R3） → 最終 head の全回帰 → Phase D。独立レビューと証拠の監査は risk normal で省略。依頼された外部実装レビューの所見を扱い、阻害は該当工程へ戻す。全回帰は `pwsh tools/run-tests.ps1 -WithGraphics` の空 filter、Inconclusive 0、step・XML・終了を照合する。既知の VFX 25 件の owner 受容は `-nographics` と `GraphicsDeviceType.Null` による Inconclusive に限り、同条件の結果は Inconclusive と記録する。描画ありの全回帰ゲートは Inconclusive 0 を要求する。終了 stall は Harness / flow の既存条件で判定する。Phase D は最終 head と PR・CI・develop／並行 PR・blocker を再照合し、Evidence の保存と受け手の取得・閲覧、日次清掃状態を確認、harvest と HANDOFF 削除を行う。判定 C の GO・必須証拠・全回帰・CI・レビュー・owner のマージ判断が揃った場合に develop へマージ。所有範囲の通常の後始末と、完了指示と同じ Decision による `workflow-task.ps1 end`、配送状態の確認まで行う。S-9-5 の本測定は SS・K の製品経路が固まるまで保留。

### 5.1 A2 の独立レビューと A3 の採否

#### revision 4 の A2

- 目的とアーキテクチャのレビューは OpenAI Codex の別 session 2 件。議論と相互の所見は渡さず、同系列の共通の盲点は残る。目的レビューは §1 の原文 2 欄のみ（入力 SHA-256 `5bbdc2ab9c6590c5fd5e6593b33b827c937eeb0738b0f07f017b6e6431998be1`）。アーキテクチャレビューは clean detached `050ebadf2b88fa1e75e9bbf2afa45fab1664f5f8` と固定 HANDOFF（SHA-256 `65a7b05b9581cdbe173413d259a3ccb73329a9c8d35a0c1299b18582115c5420`）を照合した。
- 目的レビューの採用点は、試行・拒否・未確定を取り違えない表示と、再観測や入力を要求しない読み取り。既存の GameView の Play 要約の見え方は従来の AC13・AC20 で保証する。Player の起動前拒否まで GameView に載せる提案は、今回 owner が採った対象が Play Entry であり、起動前に GameView の部品が存在する前提を広げるため採用しない。目的・利用者の原文は同じ。
- アーキテクチャレビューの採用点は、AC19 の観測者による世代の引継ぎ、受理後の成功完了と新しい Verify 拒否の競合、各拒否の所有経路、X7 と X13 の実行位置。§3.1 と §5.0 に順序・所有者・反証を反映した。変更の境界は SampleGame の Editor、通知の 1 件、既存の Verify 通知の消去点まで。統合後の外部レビューで影響する境界を再確認する。

#### revision 4 の外部計画レビュー

- Anthropic Claude Code（`claude-sonnet-5-6`）の新しい session が、公開された A3 案 `0b3f5f18d45c05d4085260ac9c7c2b84a654ae3f` の固定 checkout の計画と実コードを読んだ。阻害 0 件、所見 5 件。Unity の実行は行っていない。
- 5 件を採用。描画あり全回帰の Inconclusive 0、host 判定前に注入する必須の通知 port、製品 Console と dialog の検証境界、観測の世代と記録の試行が一致しない場合、取得依頼の受付拒否の照合先を §§3.1・4・5.0 に明記した。A2 のアーキテクチャ担当が所有者・試験経路の修正差分を再確認した（固定 copy SHA-256 `dda8653aa40c0efd6de3644765652140e7294212b3197d082f7b96a99bc7c78c`）。取得の起点を Manual・PlayEntry・Request に分け、それぞれの結果の持ち主を明記して残件を閉じた。個別の owner 裁定はなし。

- [PR #307 の追加外部レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307#pullrequestreview-6491419021) は `c834ced11bf19ce8b87048ef0e1fad69f0ad6eb9` を読み、阻害 0 件、所見 5 件。5 件を採用した。
  1. X7 に transaction が待機中の計画を落とす独立した run と名指しの test を追加。判断関数の直呼びが通る状態でも配線の欠落を判定できる。
  2. Verify と受け取りの拒否通知の受理・完了境界を AC8（D2）と名指しの test にし、成功完了時の消去を X17 で検出する。
  3. 観測先の試行 file が読めない時の code と回復案内を決めた。通常の観測待ちは Player の起動結果を待つ案内に改めた。
  4. X16／AC5 は空でない製品通知を初期状態に置く。
  5. 宣言を確定する前の受け取りの拒否は `Unconfirmed` を表示する。
- A2 のアーキテクチャ担当が追加レビューの 5 点を別 session で再確認した。固定 checkout `c834ced11bf19ce8b87048ef0e1fad69f0ad6eb9`、固定 copy SHA-256 `4965b7673488fa03aded3c31432bb0efa0446e00f5aefbfd75d8cf1b7e147e86`、阻害 0 件。製品経路に沿う Verify と受け取りの組み合わせ、および試行 file の退避後に既存の観測者が観測を閉じる対照を §4・§5.0 に明記した。

#### revision 1〜3 の記録

A2 は 2 件。どちらも起草と同じ系列（Anthropic の Claude、同じ model）の新しい subagent で、起草の会話を持たず、互いの所見を見ていない。`独立性制約あり`（同じ系列の共通の盲点がありうる）。`risk: normal` なので代替構成のレビューは置かない。

| A2 | 入力版 | 結果 |
|---|---|---|
| アーキテクチャゲート | 固定 base `c1f877c995a9bb09c36177db6799173d505315ff` の clean な checkout と、A1 の HANDOFF copy（SHA-256 `b9c686f6e5c16c113293ac37a30643c9604f7e83d644477222be78ec97f73fdd`）。担当が両方を照合した | blocking 5 件、non-blocking 10 件。全て採用 |
| 目的レビュー | 目的・利用者の原文だけ（SHA-256 `5bbdc2ab9c6590c5fd5e6593b33b827c937eeb0738b0f07f017b6e6431998be1`） | 保証 8 項目、作らない物 8 項目 |

アーキテクチャゲートの採否（全て採用。反映先）:

| 指摘 | 内容 | 反映 |
|---|---|---|
| A2-1 blocking | GameView の部品の `OnGUI` の例外が起動の観測の窓の Error に数えられ、record が `StartupFailed` になる | §3.2（行の作り直しの時点、例外を Error として log しない）、I5、AC13、R3（errorCount の比較）、X11 |
| A2-2 blocking | 「最後の拒否」の置き場が無い（新しい状態の書き手・寿命が未定）。系統をまたいで回復が入れ替わる | §3.1 の節を系統ごとに分け、Verify の拒否に `SessionState` の key と書き手を定めた。回復は押下の record にだけ結ぶ（I4、AC10） |
| A2-3 blocking | record の取得の結果を launcher の最後の結果から取ると、別の取得が押下の結果に見える | §3.1 の `Record` と `Operations` の分離、I3、AC6 に case、X4 |
| A2-4 blocking | Delivery の空は多くの欄で普通の値（`cacheRoot` の空は既定の場所）。JsonUtility では未設定の欄を省けない | §3.2 で区別を 2 欄に限り、明示の印の bool で直列化。P5、AC16、X12 |
| A2-5 blocking | 理由の文を変えない事と例外の文を詳細へ移す事の矛盾。自由な文字列の検査が位置引数を捕まえず、全てを `Unexpected` にしても通る | §3.3（理由の文は今と同じ雛形、型で強制、`Unexpected` は catch の中だけ、code の一覧を固定）、AC7〜AC9、X7 |
| A2-6 | `wired=false` は Built・単位の経路で失敗。上書きの provider の末尾 | §3.5、I1、AC4 |
| A2-7 | DebugSocket の hierarchy が DontDestroyOnLoad の root を列挙する。Play の間の reload で static を失うと部品が残る | §3.2 の片付けを検索で行う、AC13 の reload の模擬。hierarchy への出現は観測の道具への表示として I5 の破りに数えないと決め、R3 で観測して記録する |
| A2-8 | 保持の根の宣言の結果は record に無い | §3.4 の追記の欄、§3.3 の Interceptor の変更 |
| A2-9 | Framework の 6 か所が `Tools/OSM/` を案内している | §3.6 で同じ変更で直す（文字列だけ）。§0 の risk の文、P4、AC14 |
| A2-10 | 旧 path の guard の test 自体が旧 path を持つ | §3.6・AC14 の許可の一覧と、新 root での同じ禁止 |
| A2-11 | MainToolbar の label が第 3 の表示で、設定を直接読む | §3.2 で要約の行から作る。I1・I2、AC2・AC5 |
| A2-12 | 判定の filter の漏れ | §5 に `PurposeLaunchSettingsTests`・`PublishedOriginAcquireIntegrationTests`・`PlayerBaseInstallTests` |
| A2-13 | R3 の driver が reflection で呼ぶ口 | §3 の冒頭で名前と署名を保つ |
| A2-14 | `reason="…"` が `"` を escape していない | §3.5、AC18 |
| A2-15 | AC5 の spy の口が無い。素通しの計画は拒否ではない | AC5 を状態の比較と構造検査に。§3.3・AC9 で素通しを除く |

目的レビューと初稿の突き合わせ（主担当の分類）:

- **初稿に無かった保証で、採った物:** 表示がその Play の物だと分かる事（record の押下の時刻と、今の Play に属するかの欄。I1・§3.1・要約の行）。拒否されても表示を止めない事（P1・AC3）。照合の失敗・未実施・対象外を一致に見せない事（I1 に明記。§3.5 の照合の表示は初稿から在った）。窓と GameView が同じ時点の同じ読み口から作られる事（初稿の P1。R3 で同じ時点の一致を見る）。
- **初稿が作っていて、要らないと分かった物:** GameView の表示の切り替え（利用者の入力）。採用して消した（§1 の UC、§3.2）。GameView は要約の行だけの固定の小さい表示にする（「遊ぶ・検証する邪魔にならない」の保証と、表示の量の設定を作らない事の両方）。
- **一致していた物:** 自動の回避をしない（I4）、履歴・比較・書き出しを作らない、確信度などの合成の指標を作らない（値の状態は離散の 7 つ）、Player・CLI への表示の展開をしない（Editor の Play だけ。Player の起動の拒否は窓の行に出すが、Player の中には描かない）。
- 目的・利用者の文言は変えていないので、目的レビューのやり直しは要らない。

A2 の再レビューの要否: 構造（GameView の部品の寿命、新しい `SessionState` の key、record の欄）を変えたので、アーキテクチャゲートの観点の再確認を、同じ担当に統合案の修正差分だけで頼んだ。入力は同じ固定 base（担当が HEAD と clean を再照合）と統合案の copy（SHA-256 `0827360b577ca727a374f62b4b98d2fab5dfd4fb507ebef70f7afa3d6f902fab`）と前の copy との差分。目的レビューの観点は前提が同じなので再実施しない。

再確認の結果: A2-2・A2-3・A2-5〜A2-15 は解消。A2-1 と A2-4 は一部未解消で、修正差分に blocking 2 件、non-blocking 5 件。全て採用して、この版に反映した（反映の後の 2 巡目の再確認はしない。外部計画レビューの 1 巡目が全体を読む）。

| 指摘 | 内容 | 反映 |
|---|---|---|
| R-1 blocking | `OnGUI` の例外を捕まえても、GUI の Begin と End の対が閉じないと Unity 自身が clip の Error を出し、起動の失敗に数えられる | §3.2 で対を持たない描画に限る。AC13 に構造検査。X11 に 2 つ目の run |
| R-2 blocking | 印の欄が無い旧 JSON の空でない値を host の既定で上書きすると、今の読みから退行する | §3.2 の旧 JSON の読み。AC16、X12 に 2 つ目の run |
| N-1 | AC8 が code ごとの case を求めていない | AC8 に各 code 1 case 以上と除外の一覧 |
| N-2 | Ready になった時の読み直しが未保存の入力を消す | §3.2 で読み直しを明示の印が偽の 2 欄に限る |
| N-3 | Verify の最後の拒否を前の値に見せない | §3.1 で時刻と宣言を欄と行に出す |
| N-4 | MainToolbar の refresh のたびの読みと、非 Ready の例外 | §3.2 |
| N-5 | `Require()` の例外を catch で `Unexpected` にする誤り | §3.3、AC8 の系統ごとの `HostNotReady`・`HostInvalid` の case |

外部計画レビュー 1 巡目（[PR #307 の所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307#issuecomment-7798394307)、確認対象 `bc9b1d7e`）の採否:

| 指摘 | 採否と反映 |
|---|---|
| 1. 実 GameView 描画の証拠 | 採用。§3.2 で実 `Repaint` の完了と失敗を観測する。AC20・R3 で所属と経路・宣言・版の行まで照合し、X14 で行を描かない時の失敗を確かめる。B 冒頭の成立確認と、不成立なら A を再開する規則は §5 に置く |
| 2. 現 Play への所属と要約 | 採用。I1・§3.1・§3.4 で観測中の入場と現在の Play の ID を照合する。AC6 で入場済みの失敗、前回の記録、素通り、reload を扱い、AC20 で実 Editor の要約の所属を読む |
| 3. MainToolbar の現在の選択 | 採用。§3.1–§3.2 で共通の行から現在の経路と宣言を出し、変更時にキャッシュを無効化する。AC2・AC6 で行の出所と次の押下前の表示を確かめる |
| B/C で確認する指摘 | 回復の対象 record の照合（AC11）と Console token の consumer の棚卸し（§3.5・AC18）は B/C の確認として受け取る。節と menu の項目数は §1・§3.1・§3.6 で訂正 |

追加の A2 の観点: 入場 ID の書き手と寿命、観測値の生成箇所、toolbar のキャッシュ無効化はアーキテクチャの修正差分を確認する範囲。目的・利用者の文言は同じで、目的レビューの入力は変わらない。公開 API と assembly の境界は維持するため `risk: normal`。Unity の本経路の確認は §5 の担当と時点に従う。

差分の再確認は改稿担当と同じモデル系列の別 session が実施した。入口が所有する `PassThrough`、両 ID を反映してからの `Changed` 通知、製品の入退場経路を使った AC6、各選択の直後の toolbar、GameView の前面表示と完了 0 の標本の保存を修正し、再確認で 3 点に残る阻害指摘はなかった。

外部計画レビュー [2 巡目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307#pullrequestreview-6489167380) と [全文確認](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307#pullrequestreview-6489198462)（対象 `b642969b`）の採否:

| 確認事項 | 反映 |
|---|---|
| Editor 専用 assembly の描画部品、15 秒の起動観測窓、Play を継続する reload | §3.2 と §5 に配置の疎通結果、GameView を前面にする順序、実 Repaint の時刻、reload 後の再接続を書いた。AC13・AC20 と X14 がそれぞれの判定を持つ |
| 取得の開始拒否と Verify の二段階の予約 | §3.4 と AC10・AC11 に既存の候補なしの回復と、遅延後の再確認・押下 ID 照合の後で消費する条件を書いた |
| Source と実際の版、Console token | §3.5・AC4・AC18 に押下時の実効モード、行が来ない場合、理由の全文、CR/LF、consumer の棚卸しと互換検査を書いた |
| 理由の文と code の漏れ、menu 表示 | §3.3・§3.6 と AC8・AC9・AC15・AC17 に旧文の例外、5 系統の割り当て、案内文字列の 6 か所を書いた |
| G2 の cache 操作 | 上位計画 §4・§5 に S5-c2 の Phase D と書き、S5-c1 が持つ項目を指定した |

アーキテクチャの差分は改稿担当と同じモデル系列の別 session が確認した。押下 ID を旧 record に付ける前の照合と、Source 選択でも明示設定で実効 `directory` になる場合を明文化した。目的・利用者の文言は同じ。

外部計画レビュー [3 巡目](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307#pullrequestreview-6489694478)（対象 `110a886e`）は凍結を妨げる指摘 0 件。凍結前の軽微な 4 件を採用した。索引探索の結果を §3.3 の既存 code に割り当て、§3.4・AC11 で Verify の開始前に止まった同じ押下の回復を戻す。§3.5・AC4 で未入場の版を対象外にし、§3.2・AC13 でテストを Editor 側の口に通す。発見 C で生成箇所を独立に照合する申し送りは §5 に記録した。目的・利用者・配置・依存の境界を保つ補足であり、レビューの判断に従い追加の外部レビューは行わない。

## 6. Phase B 実装結果

- 担当: OpenAI Codex。revision 3 の凍結記録・引継ぎ票と Draft PR #307 の head を照合した。最新 `develop` は `f33be9c42c0aacea0ba4e5c25150561580a676bf`。開いている他 PR #264・#265・#276・#282・#296・#305・#309・#310・#315・#327・#329・#339 の全変更 path を確認した。対象の Editor 実装、テスト、driver に同時変更なし。#305 は文書のみ。
- 実装: `PlayStateReader` の Policy・Record・Operations・Player と共通の行を窓、MainToolbar、GameView へ接続した。押下 ID と入場 ID を別に保ち、実効モードと Runtime の配線ログから実際の版を読む。取得結果は押下と操作を分けて表示する。
- Build 回復: 予約後に条件と押下 ID を再照合し、Verify の呼出し時点で消費する。Start の確定結果に限り、同じ押下へ回復を戻す。旧 record は表示時の JSON を照合してから ID を採番する。
- Delivery と Player: 明示の空と欠けた旧フィールドを分け、非 Ready の操作を副作用前に拒む。Player 観測先の明示消去は、押した時点でも読めない場合に限る。menu root と案内を `OneStarMaker/` に揃えた。
- Console consumer: `tools/s5a-play-record.ps1`、`s43b2-lan-cross-machine.ps1`、`s43b4-lan-outage.ps1`、`s43c-acquire-triggers.ps1`、`s43c2-cache-repair.ps1`、`s43c3-cache-retention.ps1`、`s43d-base-selection.ps1`、`s44b5-samplegame-units.ps1`、`s44b6-samplegame-prefetch.ps1`、`s44b8-samplegame-overlay-play.ps1` を調べた。行頭、` | record: state=`、生の行、または別の record JSON を使っている。引用を追加した field を切り出す consumer は見つからず、行頭・区切りを維持した。driver は R3 の前面準備、同一 eval の観測、再 reload 後の標本、Exit 後の観測を追加した。
- 次の操作の code の追記: Addressables の builder 不在と FastMode 未選択では戻す操作が異なる。Player の起動失敗と観測期限超過は起動結果を区別する。RecoveryUnavailable は別の押下へ回復を適用しないための案内。
- 既存テストの変更: PlayEntryDecision・PlayEntryTransaction・PlayEntryLocalEditsDecision・PlayEntryAcquisitionTransaction・ContentAcquireLauncher・MainThreadInstallTracker・VerifyPlaySequence・PlayHostMenu の port と fixture を型つきの理由へ移した。PlayHostBinding・ContentDeliveryPlayBridge・PurposeLaunchSettings・PublishedDirectoryReceive は理由本文の投影を照合する。PlayHostMenu・PurposeLaunchSettings・PublishedDirectoryReceive は新 menu path を検査する。PlayHostBoundary は新規 6 ファイルと新旧の禁止 menu を登録した。PlayEntryRecord の quoted `declared` は凍結した書式に合わせ、ContentRetentionHost の Blocked fixture に型付きの理由を渡した。PlayerOverlayLaunch の既存の停止 case に code と案内の確認を追加した。
- 確認: Unity Editor 6000.6.9f1 の再コンパイルと静的検査を行った。結果は実行記録を参照。
- 未確認: AC の Unity EditMode の実行、R3 の実描画と再接続、X1〜X14、判定 C、全回帰。動作確認の担当が最初に `-CheckStateView` の採取経路を確認する。S-9-5 の本測定は SS・K の製品経路が固まるまで保留。

### AC8 の base 生成箇所と対応

行は implementation base `c1f877c9` 時点。表の case・照合先は実行済みという意味ではない。複数の条件を同じ code に写す場合も入力ごとに確認する。成功、batch・Test Runner の素通り、入力ファイルの未選択、既知の非ブロック警告は既存の挙動に従う。発見 C ではこの表を起点にせず、§5 のとおり base の生成箇所から起こして差を照合する。

#### Play 押下

| base の生成箇所（`.cs`、行） | 条件 | code | case・照合先 |
|---|---|---|---|
| PlayEntryDecision:253,296 | 再利用する Scene が開いている | ScenesWouldBeReused | 既存の directory・Built の判定 |
| PlayEntryDecision:268 / PlayAsLauncher:116 | Variant profile が有効 | VariantProfileActive | 既存の Variant 競合 |
| PlayAsLauncher:101,118 / ContentDeliveryPlayBridge:251 | Delivery の手動 ledger が有効 | DeliveryLedgerActive | 手動 ledger を保持する拒否 |
| PlayAsLauncher:121 | 外の環境変数がある | EnvironmentVariablesSet | 既存の環境変数競合 |
| PlayAsLauncher:124 | コマンドラインに制御 key がある | CommandLineKeysSet | 既存の引数競合 |
| PlayAsLauncher:152 / PlayEntryInterceptor:462 | 下位の config に値がある | AppConfigKeysSet | 既存の config と first scene 競合 |
| PlayEntryDecision:347 | Scene Reload 無効 | SceneReloadDisabled | Snapshot_SceneReloadDisabled_IsRejected |
| PlayEntryDecision:349 | 開始 Scene 設定済み | PlayModeStartSceneSet | Snapshot_PlayModeStartSceneAlreadySet_IsRejected |
| PlayEntryDecision:284 / PlayEntryInterceptor:316 | 検証済み候補なし／取得中 | NoCompatibleCandidate / AcquisitionRunning | 候補なしと取得中の判定 |
| PlayEntryDecision:316 | 運ぶ Scene が無い | NothingToCarry | Snapshot_OnlyAnUntitledScene_HasNothingToCarry |
| PlayEntryDecision:361 | 未保存 Scene | UnsavedScenes | Snapshot_UnsavedScene_IsRejected |
| PlayEntryDecision:365 | UICommon を開いている | UiCommonOpen | Snapshot_UiCommon_IsRejected |
| PlayEntryDecision:368 | 同名の Scene | DuplicateSceneNames | Snapshot_TwoScenesWithTheSameName_AreRejected |
| PlayEntryDecision:376 | 以前の snapshot の残り | SnapshotReleased | 既存の再入境界 |
| PlayEntryDecision:409 / PlayEntryTransaction:352 | 取得開始が恒久に拒まれた | AcquisitionRefused | Refused_BlocksAsNoCandidateWithTheReason |
| PlayEntryDecision:417 | 待ちの間に Editor／先行する判定結果が変化 | EditorStateChangedWhileWaiting | 既存の待ちの再判定 |
| PlayEntryDecision:423 | 待ちの間に取得設定が変化 | ContentSettingsChangedWhileWaiting | SettingsChangedDuringTheWait |
| PlayEntryDecision:433 | 待った結果が無い | AcquisitionOutcomeUnavailable | NotRunningAndNoOutcome_BlocksAsUnavailable |
| PlayEntryDecision:439 | 待つのを中止 | WaitAbandoned | AbandonWait_BlocksThisPlay_AndTheLaterEndDoesNothing |
| PlayEntryDecision:457 | reload で取得待ちが中断 | ReloadInterruptedWait | CloseInterruptedWait_ClosesOnlyAnAcquiringRecord_AndCopiesTheOutcome |
| PlayEntryDecision:468,479 / PlayEntryInterceptor:113 | reload で押下の判定待ちが中断 | ReloadInterruptedPlay | EachRefusalPathCarriesItsCode |
| PlayEntryTransaction:198 | 再入の前に ledger が置き換わった | PlaySettingsReplaced | 既存の世代の差し替え |
| PlayEntrySelection:57,60 / PlayEntryTransaction:292,403 | 保存値／解決後の名前・経路が変化 | SelectionChanged | 既存の押下時の選択固定 |
| PlayEntrySelection:65 | 同名の宣言の内容が変化 | DeclarationChanged | 既存の宣言内容の再照合 |
| PlayEntryTransaction:511 | 未保存 asset の保存を断った | UnsavedAssetsCancelled | UnsavedAssetsDeclined_WritesNothing_AndBlocks |
| PlayEntryTransaction:528,531 | import 後／overlay 後に compile または import | CompilingOrImporting | 既存の overlay 前後の検査 |
| PlayEntryInterceptor:174 / VerifyPlayLauncher:280 | SceneResourceMap 不在 | SceneResourceMapMissing | 既存の map の読取例外 |
| PlayEntryInterceptor:297,385 / PlayAsLauncher:162 | Addressables settings 不在 | AddressablesSettingsMissing | 設定不在の捕捉 |
| PlayEntryInterceptor:299 / PlayAsLauncher:165 | FastMode builder 不在／別の script を選択 | AddressablesBuilderMissing / AddressablesFastModeRequired | Addressables の開始前条件 |
| PlayEntryInterceptor:432,443 | 押下時／ledger の宣言が未登録 | DeclarationUnregistered | 既存の選択の検査 |
| PlayEntryInterceptor:439,441 | ledger が片欠け／経路名が不明 | DeliveryLedgerIncomplete / DeliveryLedgerRouteInvalid | 既存の ledger の組の検査 |
| PlayEntryTransaction:480,558,569 / PlayEntryInterceptor:211,228 | 適用または状態の収集で例外／overlay の前提欠落 | 既知の code を保つ。その他は Unexpected | 既存の CollectFailure・ApplyFailure・overlay の失敗 |
| PlayHostAccess:80 | 登録構築中の再入 | HostNotReady | EachRefusalPathCarriesItsCode の再入 |
| PlayHostAccess:102,105,106,109 | factory 不在／例外／結果なし／不正な定義 | HostInvalid | 既存の FourStates と EachRefusalPathCarriesItsCode |

#### 取得

| base の生成箇所（`.cs`、行） | 条件 | code | case・照合先 |
|---|---|---|---|
| ContentAcquireRequests:145–160,305–318,348–352 | host 非 Ready による依頼の保持／読めない依頼・version 不一致・依頼 ID 欠け | HostNotReady / HostInvalid / AcquireRequestInvalid | RequestAdmissionRefusalDoesNotTouchManualHistory。未採用は無言で保持。 |
| ContentAcquireLauncher:364 | reload で受付終了 | ReloadInProgress | 既存の reload 中の Deferred |
| ContentAcquireLauncher:925,926 | Play 中／compile または import 中 | PlayInProgress / CompilingOrImporting | 既存の EditorBusy |
| ContentAcquireLauncher:374,945 / PlayHostAccess:39–42 | 未採用／準備中／登録不正 | HostUnadopted / HostNotReady / HostInvalid | EachRefusalPathCarriesItsCode |
| ContentAcquireLauncher:484 / ContentPinFile:45 | pin の保存値を読めない | PinUnreadable | UnreadablePin_IsRefused_PublicStartIsFailed_AndTheCacheRootIsNotCreated |
| ContentAcquireLauncher:374,435,442 | 設定の読取例外／待った操作の入力を読み直せない | AcquireSettingsUnknown／Play 側 ContentSettingsChangedWhileWaiting | 既存の SettingsReadThrows と再照合 |
| ContentAcquireLauncher:384 | 入力が異なる取得が実行中 | OtherAcquisitionRunning | 既存の TriggerStart_StartedJoinedAndDeferredForAnotherKey |
| ContentAcquireLauncher:531,649,775 | worker／結果の作成が失敗 | AcquireWorkerFailed | 既存の faulted worker |
| ContentAcquireLauncher:566,748,766,777 | reload 中断／利用者が取消 | CancelledByReload / Cancelled | 既存の reload と利用者取消 |
| ContentAcquireLauncher:863–880 | 目的 build の NotFound | AcquireTargetNotFound | EachRefusalPathCarriesItsCode の Fill |
| ContentAcquireLauncher:863–880 | 目的 build の IntegrityFailure | AcquireIntegrityFailure | 同上 |
| ContentAcquireLauncher:863–880 | 目的 build の TargetUnusable | AcquireTargetUnusable | 同上 |
| ContentAcquireLauncher:863–880 | 目的 build の ArrivalDigestConflict | AcquireArrivalDigestConflict | 同上 |
| ContentAcquireLauncher:863–880 | 目的 build の ArrivalFailure | AcquireArrivalFailed | 同上 |
| ContentAcquireLauncher:834–857 | 単位の IndexUnavailable／索引探索 NotFound | AcquireUnitIndexUnavailable | EachRefusalPathCarriesItsCode の FillUnits |
| ContentAcquireLauncher:834–857 | 単位の IndexInvalid／索引探索 IndexInvalid | AcquireUnitIndexInvalid | 同上 |
| ContentAcquireLauncher:834–857 | 索引探索 IdentityMismatch | AcquireUnitIndexInvalid | 同上 |
| ContentAcquireLauncher:834–857 | 単位の UnitFailed | AcquireUnitFailed | 同上 |
| ContentAcquireLauncher:834–857 | 単位の Incomplete | AcquireUnitsIncomplete | 同上 |
| ContentAcquireLauncher:883–889 | 次の Play に使える install が無い | NoInstalledContent | 取得結果と Play 候補の個別の欄 |

#### Verify と配布照合

| base の生成箇所（`.cs`、行） | 条件 | code | case・照合先 |
|---|---|---|---|
| PlayEntryVerifyReservation:44 | 予約済み | VerifyAlreadyReserved | BuildIsOfferedOncePerRecord |
| PlayEntryVerifyReservation:47,48,69,94 / VerifyPlayLauncher:208,212 | 未準備／不正／未採用／想定外の例外 | HostNotReady / HostInvalid / HostUnadopted / Unexpected | 既存の PlayHostMenu と再入 |
| PlayEntryVerifyReservation:51,81 | 予約時／遅延後に宣言の選択が変化 | RunPurposeChanged | SelectedPurpose_Verify_RejectsDoublePressSelectionChangeAndBusy |
| PlayEntryVerifyReservation:86 / VerifyPlayLauncher:471 | 選んだ宣言が未登録 | DeclarationUnregistered | 遅延後の登録と受け取り後の宣言再確認 |
| PlayEntryVerifyReservation:109,110 / VerifyPlayLauncher:113 | 他の Verify／Play 入口が処理中 | VerifyBusy / PlayEntryBusy | 既存の予約と Verify の single-flight |
| PlayAsLauncher:82,83,84 | Play 中／compile error／compile・import 中 | PlayInProgress / ScriptCompileErrors / CompilingOrImporting | Verify 前後で使う Editor 検査 |
| VerifyPlayLauncher:302,303,306,461 | 再利用 Scene がある／閉じる確認・保存を断る／閉じた後も残る／入場前に増えた | ScenesWouldBeReused | Verify を開始・続行しない Scene 検査 |
| VerifyPlayLauncher:476 | 宣言内容が変化 | DeclarationChanged | 既存の CheckBeforePlay の再照合 |
| VerifyPlayLauncher:122,126,135,149 | 開始前／Produce 後／Bridge 前／token 取消 | Cancelled | 既存の VerifyPlaySequence の取消と回復 |
| VerifyPlayLauncher:517 | build 呼び出しが失敗 | VerifyBuildFailed | 既存の HostBinding の build spy |
| VerifyPlayLauncher:518–526 | publish／manifest の読取・照合が失敗 | VerifyPublishFailed | StageFailure の Produce と manifest 照合 |
| VerifyPlayLauncher:129,154 | install が失敗 | VerifyInstallFailed | StageFailure の Install |
| VerifyPlayLauncher:140,154 | bridge が失敗 | VerifyBridgeFailed | StageFailure の Bridge |
| VerifyPlayLauncher:143,154 | 入場要求が失敗 | VerifyEnterPlayFailed | StageFailure の EnterPlaymode |
| VerifyPlayLauncher:547 | batch 結果が無い | PublishedResultMissing | EachRefusalPathCarriesItsCode |
| VerifyPlayLauncher:328,550 | batch 結果の object 不在／読取例外 | PublishedResultUnreadable | ValidateResultFile と ReceivedStages |
| VerifyPlayLauncher:336 | batch 必須欄の欠け | PublishedResultIncomplete | ResultFile_MissingFields_AreRejected |
| VerifyPlayLauncher:330 | batch exitCode が失敗 | PublishedBatchFailed | ResultFile_FailureFile_IsRejected |
| VerifyPlayLauncher:554 | 配布フォルダを選ばなかった | PublishedDirectoryNotSelected | ReceivedStages の選択 |
| VerifyPlayLauncher:358 | manifest 不在 | PublishedManifestMissing | ValidatePublished のファイル検査 |
| VerifyPlayLauncher:362 | manifest が読めない | PublishedManifestUnreadable | ValidatePublished の読取 |
| VerifyPlayLauncher:360 | digest 不一致 | PublishedResultMismatch | ResultFile_ShaMismatch_IsRejectedBeforeInstall |
| VerifyPlayLauncher:364 | revision 不一致 | PublishedResultMismatch | ResultFile_IdentityMismatch_IsRejected |
| VerifyPlayLauncher:369 | batch と manifest の宣言名が不一致 | PublishedResultMismatch | ResultFile_DeclarationMismatch_IsRejected |
| VerifyPlayLauncher:313,315,320 | ローカルの宣言名／表現／runtime 既定値が不一致 | PublishedResultMismatch | Manifest_LocalDeclarationFieldsDiffer_IsRejected |
| VerifyPlayLauncher:367 | manifest に宣言が無い | PublishedManifestDeclarationMissing | 旧 manifest の手入力案内 |
| VerifyPlayLauncher:371 | manifest の宣言が未登録 | DeclarationUnregistered | 既存の別 host の照合 |

#### Player と Delivery

| base の生成箇所（`.cs`、行） | 条件 | code | case・照合先 |
|---|---|---|---|
| PlayerOverlayLaunch:134 | host が準備中／不正 | HostNotReady / HostInvalid | EachRefusalPathCarriesItsCode の再入と欠落 |
| PlayerOverlayLaunch:158 / PlayerOverlayStartupObserver:190 | 観測先を読めない | PlayerObservationUnreadable | UnreadablePlayerLocationCanBeDiscarded |
| PlayerOverlayLaunch:160 | 別の起動を観測中 | PlayerStillObserved | 既存の Keep A / Refuse B |
| PlayablePlayerLocator:70,72,75,78 | 候補なし／receipt 不正／identity 違い／compat 不在 | NoPlayablePlayer | 既存の候補の規則 |
| PlayerOverlayLaunch:177 | compat が読めない | NoPlayablePlayer | 互換 record の読取検査 |
| PlayerOverlayLaunch:182 | compat 読取の想定外の例外 | Unexpected | 例外を注入する経路 |
| PlayerOverlayLaunch:185 | 互換 record の identity 違い | PlayerCompatibilityMismatch | CompatibilityForAnotherIdentity_StopsBeforeSavingCollectingInstallingAndLaunching |
| PlayerOverlayLaunch:190,195 | Scene 保存／asset 保存を取り消した | Cancelled | Stops_ForNoPlayer_NoBase_InvalidBase_CancelAndPlanFailure |
| PlayerOverlayLaunch:205 | Player 入力が異なる | PlayerInputDiffers | SavingChangesAPlayerInput_StopsAsPlayerInputDiffers_BeforePrepareAndLaunch |
| PlayerOverlayLaunch:211,229,263,287 | 入力収集／overlay 計画／digest 採取／process 開始が例外 | Unexpected | 既存の plan failure と各段の例外 |
| PlayerOverlayLaunch:258 | overlay が build 後に変化 | OverlayChangedAfterBuild | OverlayChangedBetweenTheRecordAndTheRecheck_StopsWithoutAProcess |
| PlayerOverlayLaunch:335 | 他の install が実行中 | BaseInstallBusy | MainThreadInstallRunning_StopsBeforeInstalling |
| PlayerOverlayLaunch:345,357 | install の例外／失敗結果 | BaseInstallFailed | InstallFailureCancelOrMissingTransport_StopsWithoutAProcess |
| PlayerOverlayLaunch:352 | Player の transport が無い | BaseNotInstalled | 同上 |
| PlayerOverlayLaunch:360–363 | install の前／完了後に取消 | Cancelled | 既存の install の取消と CancelAfterASuccessfulInstall |
| PlayerOverlayLaunch:370 | install しても使用不可 | BaseInvalid | StillUnresolvedAfterInstall_StopsAsBaseInvalid_WithoutASecondInstall |
| PlayerOverlayStartupObserver:122,128,274 | overlay 登録なしで初回 Scene／初回 Scene の前に終了 | PlayerStartupFailed | 既存の初回 Scene と process 終了の試行 |
| PlayerOverlayStartupObserver:110,132,274 | log が読めず期限超過／初回 Scene が見えず期限超過 | PlayerStartupUnconfirmed | 既存の観測 timeout |
| ContentDeliveryWindow:99 | Play 中に Prepare | PlayInProgress | 新しい操作の前の状態検査 |
| ContentDeliveryWindow:72,154,198 | bridge／Prepare の例外／Prepare 後に入力が変化 | DeliveryPrepareFailed | Prepare と Use For Next Play の拒否 |
| ContentDeliveryWindow:180,184 | 受け取り結果の拒否／受け取りの例外 | Verify の code を保つ／DeliveryReceiveFailed | 既存の From published directory と窓の状態 |
| 新設 ContentDeliverySettings.RefusalFor | host の非 Ready／明示の空 | HostUnadopted / HostNotReady / HostInvalid / ExplicitEmptySetting | NotReadyRefusesNewOperations・UnsetAndEmptyAreDistinct |
| 新設 PlayEntryVerifyReservation.Reserve と RunAsync | 表示した押下の回復が失効 | RecoveryUnavailable | BuildIsOfferedOncePerRecord |

### Phase B の実行記録

- 着手時は clean で、branch・HEAD・PR の状態ブロックと revision 3 が一致した。公開前に同じ `develop` と他 12 PR の全変更 path を作業差分に再照合した。更新された #305 `e6cfb7bf` と #339 `50948578` は文書差分だけで、対象の重複は 0 件。
- Unity 6000.6.9f1 の `recompile_status` は `completed`、`failed=false`、`errors=[]`、`compilationFailed=false`。対象 Editor が EditMode にあり、保存待ちの Scene・Assets が無いことを確認して終了した。
- `contract-audit` はエラー 0、警告 0。`docs-audit` はエラー 0、既存警告 7。`tools/s5a-play-record.ps1` の PowerShell 構文と `git diff --check` はエラー 0。

### 外部実装レビューの反映

- 対象は実装 head `54ac1fe42eb0660c5abd86b6d3e52f4339e25dcd`。外部実装レビューの要修正 5 件と補足を、revision 3 の受け入れ条件の範囲で反映した。新しい保存値、asmdef 参照、公開 API は追加していない。 [外部実装レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307#pullrequestreview-6490190335)
- 表示は記録済みの overlay 照合結果を優先し、実効モードが Addressables の計画の版は対象外とした。host の拒否に次の操作を表示し、Play 中の Toolbar には各値の項目名を付けた。目的 build の取得で個別の単位がない進捗欄は対象外とし、窓の状態は Layout 時に最大 0.5 秒の間隔で読み直す。
- AC8 は既存の判定・取得・予約・配布照合・観測の fixture に code と次の操作の照合を追加し、Editor 状態や Addressables builder の不足は製品と同じ判定に偽の事実を入れて確認する構成とした。取得自体は成功した場合も Play 可能な候補が無い時は、Console の既存完了行に `playReason` と `playNext` を出す。
- AC6・AC13 は、入場・退場と reload 後の再接続を製品と同じ通知処理に通す。AC11 は取得待ちから再判定・reload 後の確定まで押下 ID と時刻が継続することを照合する。AC17 は窓の実行入口を通して、非 Ready・Play 中の拒否、書込みと ledger の境界、失敗 code と案内、Cancel を照合する。
- 再確認時の `develop` は `a86baf9939a25b1cd687520935520d5cb72b3f24`。並行 PR #305 の実装と #341 の計画に今回の変更ファイルとの重複はなく、#305 は配線記録の `wired=` 書式にも変更を入れていない。
- Unity 6000.6.9f1 の再コンパイルはエラー 0、`contract-audit` はエラー・警告 0、`docs-audit` はエラー 0・既存警告 7。Unity の EditMode テスト、R3、判定 C、全回帰は未実施。修正後の head を動作確認に渡す。

### 軽微修正と限定 EditMode

- [外部実装レビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307#pullrequestreview-6490372175) は `10fb50a1f65eca3ac67720147a32c92ae1fcac88` の差分を確認し、前巡の指摘は解消、残りは軽微 3 件と任意提案 1 件とした。
- 非 Ready の MainToolbar は `Play Entry: <状態>` の 1 行。Play Entry 窓は理由と次の操作を残し、未採用を Info、未準備・不正を Error とした。Verify 予約の XML summary を `ProductPorts()` に戻した。Run Purpose / Route 選択時の窓のキャッシュ無効化を採用した。選択の共通入口で開いている窓に再描画を要求する。行の再構築は既存の次の Layout で行う。
- §5 の起点 filter で参照元の test class もすべて選ばれることを調べ、`-WithGraphics` で実行した。初回は 84 件中 81 Passed・3 Failed、Unity 自然終了 2。3 件は `PlayEntryRecordTests` が共用する候補なしの fixture が未型付けの文字列で拒否を作り、製品の引数検証で停止した。fixture を `NoCompatibleCandidate` の型付き拒否へ差し替えた。取り直しは XML 84 Passed・failed / skipped / inconclusive 0、root Passed、runner step passed / exit 0、Unity 自然終了 0。非 Ready 3 状態の EditMode と Play 用のラベルを完全一致で照合し、窓用の行に理由と改行に続く次の操作があることも確認した。
- Unity 6000.6.9f1 の Editor コンパイルは成功し、`recompile_status` の `compilationFailed=false`・エラー 0。限定 run もコンパイルエラー 0。`contract-audit` はエラー・警告 0、`docs-audit` はエラー 0・既存警告 7。`git diff --check` はエラー 0。R3、判定 C、全回帰は未実施。
- 開始時の clean HEAD、引継ぎ票、Draft PR を照合した。最新 `develop` は `a86baf9939a25b1cd687520935520d5cb72b3f24`、他の Draft PR 12 件と変更 file の交差は 0 件。#305 は Player の単位起動と既存の Editor 単位経路のテストに関係する。develop 側の起動の保持観測・telemetry と runner の起動枠の変更、#305 の進行はマージ前に再照合する。
- B の修正・T1 担当は進行役の Codex session。動作確認と発見 C、判定 C は別 session に渡す。

### 動作確認

- 実行担当は別の Codex session。Windows checkout E で固定 head `050ebadf2b88fa1e75e9bbf2afa45fab1664f5f8` に対し、`tools/s5a-play-record.ps1 -RunId s5c1-op-050ebadf -Only R1-R2 -Commit <implementation head> -CheckStateView` を実行。ドライバー exit 0、Editor は自然終了 0、E は復元後 clean、対象 Editor の残留なし。
- Play 前に `UnityEditor.GameView` を前面と確認。入場時刻 415.718443 秒、最初の実 Repaint 試行は入場後 0.897199 秒、完了は 0.935118 秒。部品 1、描画試行 1,622、完了 1,622、失敗 0。描画と読み口の 7 行は Key・Kind・Text が一致。所属は現 Play、Source、spring-full、計画版と接続版は Addressables 経路につき対象外。起動 record は `EnteredPlay`、Error / Exception はともに 0。
- 同じ Play で script reload し、domain が変わった後も押下 ID・入場 ID・入場時刻が継続。部品 1、試行 1、完了 1、失敗 0、7 行が再度一致。Exit 後は部品 0。Editor の Play と選択の設定は復元した。DebugSocket hierarchy は取得していない（取得時だけ記録する欄）。Editor log に AudioListener が 2 個という Warning が反復した。起動 record 上は Error / Exception 0。必須観測で期待との差なし、未実施なし。所要 7 分 59 秒。原 JSON と Editor log をローカル固定し、後続の判定 C に取得案内を渡す。

### revision 4 の Phase B 実装と検証

- D1（AC5・AC8・AC19）。Player の起動入口が、記録できなかった拒否を Editor セッションへ保存する。観測者の再照合と試行 JSON は既存の経路を通る。表示では観測の診断、PID と起動世代で照合した試行、時刻・要求先の付いた前回の拒否を別の行にする。観測ファイルが壊れた場合と OS が読取を拒む場合の復旧案内を、観測先キーの破損消去から分けた。試行の読取のみを再照合後の理由選択に使い、次の要求を受理した時点で通知を消す。
- D2（AC8）。Verify と配布物の受け取りは、共通 sequence が開始前検査・取消を通過した時点で旧拒否を消す。A の install 待ち中に発生した B の拒否は、A の成功後も時刻・理由・次の操作とともに表示する。受け取り B が宣言の照合前に拒まれた場合は未確定を表示する。Verify の予約、受け取りの実ファイル、Manual／Play 押下／依頼ファイルの取得、Delivery の状態行と Console をそれぞれ製品の入口から確認した。Install・Bridge・EnterPlaymode は fixture で差し替えた。
- D3（X7）では ExitingEditMode から transaction を待機相にし、製品の reload 通知から同じ押下 ID の拒否 record・窓の行・Console を確認した。D4（X13）では窓操作が EraseUnreadable を呼ぶ回数を、正常 0、破損確認済み 1、取消 0 と照合した。X7・X13・X14〜X17 の負例 run は判定 C に渡す。
- 既存 fixture の変更。Player 入口のテストには隔離した通知保存先を明示した。PlayHostBoundaryTests は新規 file を機構として分類した。PlayHostBindingTests の旧 Delivery JSON の空欄は、凍結 AC16 に従いホスト既定に補完する期待に揃え、明示の印がある空欄も照合した。
- T0 は contract-audit エラー・警告 0、docs-audit エラー 0、既存の harvest 警告 7。差分の空白検査は通過。
- T1 は固定した実装 head を Windows の Unity 6000.6.9f1 で実行。描画ありの EditMode を、§5 の起点と参照する既存 class に限定した。起点と追加 class の実行 filter は取得案内の step に保持した。XML は 795/795 Passed、Failed・Skipped・Inconclusive は各 0、root result は Passed、XML duration 92.307 秒。Direct3D 11、step `passed` / exit 0、Unity と runner は自然終了した。取得案内は進行役から別途引き渡す。
- 初回は fixture の記述誤りでコンパイル失敗。次の run は 404 中 393 Passed、11 Failed。複数行の Console 照合を修正し、旧 Delivery JSON の期待を AC16 に合わせた。その後の修正前候補 `78acebb2` は 775/775 Passed。そこで選択したクラスに、Build を伴う判定 C 向けの PublishedOriginAcquireIntegrationTests が混入したため、B の対象から外した。対象を修正した途中 head `c799119e` は 774/774 Passed。配布物・worker のケースを追加した初回はテストの using が不足し、コンパイル失敗。using を補った固定 head で上記 795 件を取得した。

#### revision 3 の証拠への影響と動作確認への引継ぎ

| 観測 | revision 4 の差分が届く箇所 |
|---|---|
| 限定 EditMode 84/84 | `050ebadf` に帰属する。Player／Verify／取得依頼／Delivery／reload と共有の読み取り・fixture が変わった。判定 C の必須 XML は候補で取得する。 |
| R3 の初回 Repaint・行・時刻 | GameView の部品・購読・描画・要約の選択は同じ。共通の PlayStateReader が通知を読み、試行と観測世代の照合を行う。初回描画と reload 時の行生成の前に通るため、行の値と 15 秒の窓を候補の実 Editor で再確認する。 |
| R3 の押下・入場・reload・退場 | reload の通知が同じ transaction と MarkBlocked を呼ぶ口に抽出された。Source の reusable Scene 読取は既存の map 検査を通る。Verify の受理は共通 sequence に移した。Source で押した時の record、同じ入場への再接続、Exit 後の部品数を観測する。 |
| driver・環境と統合 | この候補の runner・driver・ProjectSettings・package は revision 3 と同じ。着手時の develop `a86baf99` では起動時の asset retention の登録、DebugStudio telemetry、Content Directory、Unity runner の PC 全体の slot 予約が更新されている。PR #305 `301b753c` は Player の単位起動と ContentRequestLoader の配線条件を共通の起動計画へ移し、PlayEntryUnitTransactionTests にも及ぶ。未取り込みの候補とは別に扱い、取り込み時は起動・表示・runner の入力と証拠を再照合する。出口の develop は `4c31b6e4060b107cc61cd84cef78c4df9e7b647e`。着手時からの追加差分は #341 の Scene program 文書 1 件。新規の #342 も計画文書 1 件。出口時点の対象外 open develop PR 12 件の全 file リストと候補差分の同一パス交差は 0 件。develop との仮統合は conflict なし。 |

#### revision 4 の動作確認

- 実行担当は Phase B と別の OpenAI Codex（GPT-6）session。Windows checkout E で `pwsh -NoProfile -File tools/s5a-play-record.ps1 -RunId s5c1-op-r4 -Only R1-R2 -Commit 1a1b2579496c2ae2505428c3c50ebd0ab381277c -CheckStateView` を 1 回実行した。Unity 6000.6.9f1、Direct3D 11。開始 `2026-12-24T06:05:04.6065875Z`、終了 `2026-12-24T06:07:52.6344585Z`、所要 168.027871 秒。
- R1 は script reload 後 `NotEntered`・`observing=false`、該当 Console 行 1 件。意図的に出した無関係な Error の前後で record が一致した。R2 は Domain Reload 有効の `False|0` と Play 時の assemblies reload を確認。`spring-full|Source` で入場し、起動窓の後の record は `EnteredPlay`・`observing=true`、Error / Exception は各 0。Exit 後は `EnteredPlay`・`observing=false`。
- R3 は EditMode で `UnityEditor.GameView` が前面。Editor 起動から入場まで 105.8075066 秒、15 秒窓は 105.8075066〜120.8075066 秒。最初の Repaint 試行は 106.7698966 秒（入場後 0.9623900 秒）、最初の完了は 106.7853904 秒（入場後 0.9778838 秒）。部品 1、試行 1,617、完了 1,617、失敗 0。描画と読み口は同順の 7 行で Key・Kind・Text が一致した。所属は現 Play、経路 `Known: Source`、宣言 `Known: spring-full`、計画版と接続版は `NotApplicable`（Source は Addressables を使用）。
- 再 reload 後は domain ID が変わり、押下 ID・入場 ID・入場時刻は同一。部品 1、試行 1、完了 1、失敗 0、試行・完了の時刻は 146.4236577 秒と 146.4325794 秒。7 行は再度一致。Exit 後は `playing=false`、部品 0、描画行 0。DebugSocket hierarchy は取得していない（任意欄）。
- **期待との差:** 15 秒の起動窓の後に行った Play 中の再 reload で、`PlayEntryWindow..cctor`（`PlayEntryWindow.cs:39`）から `Application.get_isBatchMode` を呼び、ScriptableObject の constructor / initializer で呼べないという `UnityException` が発生した。Editor ログ 4805〜5968 行に同じ例外の出力 69 件と、各 `TypeInitializationException` の再送出を記録した。Exit 時の layout 保存まで反復した。描画・record の採取は成立し、R1〜R3 の必須観測の未実施はなし。この例外を B へ差し戻す。
- 設定と終了: Play の設定は `True|1 → False|0 → True|1`、選択キーは `| → spring-full|Source → |`。`EditorSettings.asset`、`Search.settings`、`EditorUserSettings.asset` の前後のハッシュが一致した。Editor は保持 handle で signal、自然終了 0、driver exit 0。E は候補で detached・clean。対象 Editor、`UnityLockfile`、Harness の使用中記録の残留なし。Editor ログには AudioListener の重複警告と終了時の JobTempAlloc 診断も保存した。
- 受取確認: revision 4 の T1 / contract-audit は別 session の受取側が案内の reference と期待 package hash で取得。描画あり step `passed` / exit 0、XML `Passed` 795/795、failed・skipped・inconclusive 各 0。Unity ログ、監視結果、contract-audit（errors 0 / warnings 0）も読めた。R1〜R3 の JSON、時刻と復元の記録、Editor ログの共有用コピーは同一 PC の Artifact Storage にローカル固定し、案内で読戻して 16 ファイルの一致を確認した。共有ログはライセンス識別子と URL query を伏せ、原ログを run の出力に保持している。差し戻し先の取得は進行役が案内する。

#### revision 4 の動作確認差し戻しに対する Phase B 修正

- 分類は B 適応。差し戻し票 `e3443a4e` と実装 `1a1b2579` の差分は HANDOFF のみ。元の Editor ログで `PlayEntryWindow..cctor` の `get_isBatchMode` による根本例外と型初期化例外を各 69 件確認した。公開実装 `050ebadf` にも同じ静的 constructor があり、今回は再 reload 後の表示入口の不成立を実測した。
- `PlayEntryWindow` の静的 constructor を除き、同じ Toolbar 更新の Play 切替購読を、既存の `PlayEntryInterceptor` の `InitializeOnLoad` 初期化へ移した。Play 遷移処理の購読を先に登録する。Toolbar の `Changed` と Play 切替の購読は同じ非 batch 条件の中で domain ごとに各 1 回。窓の開閉時のインスタンス購読、表示・更新の責務、Play record、GameView の描画・購読、公開 API と asmdef は従来どおり。
- 未公開の修正は凍結版直後の実装 commit に統合した。修正前実装と差し戻し票、途中 run に結び付く commit をローカルの `evidence/s5-c1/` 以下の tag で保持した。前回の途中 run 6 件と、差し戻し時の無加工 Editor ログを保持した。移管用の原ログは元と SHA-256 が一致する。
- T0 は contract-audit エラー・警告 0、docs-audit エラー 0、既存 harvest 警告 7。T1 は凍結 §5 の起点に、変更した型を参照する既存 Editor テストと Play 遷移の関連テストを追加した 19 class。Windows・Unity 6000.6.9f1・Direct3D 11 で 368/368 Passed、Failed・Skipped・Inconclusive 各 0。step `passed` / exit 0、Unity と runner は自然終了した。XML・step・監視結果・実行 filter を含む証拠 7 ファイルをローカル固定し、実装側の読戻しで一致を確認した。
- 新旧の XML を完全名で照合した。修正候補で実行した 368 件はすべて元の 795 件に含まれる。残り 427 件は `1a1b2579` の結果として保持する。今回の差分は窓の型初期化と非 batch の Toolbar 購読に限り、Player・配布・取得・選択・fixture・runner の実装は同じ。元の実行は B の履歴と影響確認に用いる。判定 C の必須 XML と patch は候補で取得する。描画ありの T1 も batch 実行なので、非 batch のレイアウト復元と購読の確認は次の動作再確認が担う。
- 再確認は E で `pwsh -NoProfile -File tools/s5a-play-record.ps1 -RunId s5c1-op-r4-window-fix -Only R1-R2 -Commit <implementation head> -CheckStateView` を用いる。§5 の初回 Repaint・行・record・同じ入場への再接続・Exit 後の部品 0 に加えて、元の例外が再 reload から Exit と layout 保存を経て終了するまで出ないことを Editor ログで確認する。元の 0.978 秒と再接続の観測は `1a1b2579` に帰属する。再確認の結果を記録した後、進行役が公開点を扱う。
- develop は `4c31b6e4060b107cc61cd84cef78c4df9e7b647e`、仮統合は conflict なし。対象外の open develop PR 12 件の全 file リストとの同一パス交差は 0 件。#305 は従来の影響記録どおり未取り込み。

#### revision 4 の窓初期化修正後の動作再確認

- Phase B と別の OpenAI Codex（GPT-6）session が clean な引継ぎ `4bb0091b8327ac7b26b59e13d362ac497bf713dc` を確認。候補との差分は本 HANDOFF のみ。候補 `fd4a7fb028962f3f6b2ec7e1d7856fd9a1850989` に対し、Windows の既存 checkout E で `pwsh -NoProfile -File tools/s5a-play-record.ps1 -RunId s5c1-op-r4-window-fix -Only R1-R2 -Commit fd4a7fb028962f3f6b2ec7e1d7856fd9a1850989 -CheckStateView` を 1 回実行。Unity 6000.6.9f1、Direct3D 11。開始 `2026-12-24T06:20:14.2362572Z`、終了 `2026-12-24T06:22:52.4332344Z`、158.1969772 秒。
- R1 は reload 後 `NotEntered`・`observing=false`、該当 Console 行 1 件。意図的に出した無関係な Error の前後で record が一致した。R2 は `False|0`、Play 入場時の assemblies reload、`spring-full|Source` を確認。観測窓後の record は `EnteredPlay`・`observing=true`、Error / Exception 各 0 件。Exit 後は `EnteredPlay`・`observing=false`、Error / Exception 各 0 件。
- R3 は入場前に `UnityEditor.GameView` が前面。Editor 起動後の入場時刻 95.8249764 秒、15 秒窓は 95.8249764〜110.8249764 秒。初回 Repaint 試行 96.7334080 秒（入場後 0.9084316 秒）、完了 96.7496016 秒（入場後 0.9246252 秒）。部品 1、試行 1,593、完了 1,593、失敗 0。描画した 7 行と読み口の Key・Kind・Text が同順で一致。所属「現 Play」、状態 `EnteredPlay`、押下時刻 `2026-12-24T06:21:37.9752489Z`、経路 `Source`、宣言 `spring-full` は `Known`。計画版・接続版は `NotApplicable` で Source が Addressables を使う理由が出た。record の state と Error / Exception は R2 と一致した。
- Play 中の再 reload で domain ID が変わり、押下 ID・入場 ID・入場時刻は一致した。部品 1、試行 1、完了 1、失敗 0。試行 137.0467604 秒、完了 137.0561278 秒。再描画の 7 行は読み口・初回標本の両方と一致。Exit 後は `playing=false`、部品 0、描画行 0。DebugSocket hierarchy は未取得（任意欄）。
- 再 reload 要求から Exit、レイアウト保存、Editor 終了まで、`PlayEntryWindow` の constructor 文脈の `get_isBatchMode` 例外と型初期化例外は各 0 件（Editor ログ全体でも各 0 件、修正前は各 69 件）。Exit 時に `UICommon was disabled before its panel became ready.` が 1 件出た。起動の観測窓外で、修正前の同じ操作でも 1 件、例外文とスタックは一致した。対象の観測で期待との差なし。必須観測の未実施はなし。
- Play 設定は `True|1 → False|0 → True|1`、選択キーは `| → spring-full|Source → |`。EditorSettings.asset・Search.settings・EditorUserSettings.asset は前後のハッシュが一致。Editor は保持 handle が signal、自然終了 0、driver exit 0。E は候補で detached・clean。対象 Editor、UnityLockfile、Harness の使用中記録と予約は残留なし。
- B の取得案内の reference と期待 package hash で 7 ファイルを受け取り、修正後 T1 の XML 368/368 Passed、Failed・Skipped・Inconclusive 各 0、step `passed` / exit 0 と contract-audit を確認した。今回の実測は別 bundle にローカル固定し、読戻しで 17 ファイルが一致。原 JSON、終了記録、ライセンス識別子と URL query を伏せた Editor ログの共有用コピーを収録した。最初の r4 の run source 101 ファイルは前後のハッシュが一致し、原証拠と取得案内を保持した。


#### 発見 C の差し戻しに対する Phase B 修正

- B 適応。発見 C の取得案内から期待 package hash を明示して固定差分、実装 base の独立棚卸し、所見を取得・閲覧した。製品の入口、既存ファイルの処理、Editor の寿命と依存境界の中で 3 件を修正した。
- AC8/D2 阻害 1。取得依頼の processor が Start 前の結果を `ContentAcquireStart` の `Deferred` または `Refused` で返す。host 不正・未準備は既存の host code と次の操作を持って依頼を保持し、未採用は無言のまま。壊れた JSON、version 不一致、requestId 欠けは `AcquireRequestInvalid` と再依頼の案内を持って処理中ファイルを除去する。Console には code・理由・次の操作を出す。実ファイルと製品 port のテストで Start 0、待ちの保存 0、保持／除去と Manual 履歴の維持を照合した。
- AC8/D2 阻害 2。Verify／Receive の直接入口の host 拒否を既存の `SaveAndReport` に通した。Invalid と登録中の再入による NotReady を両入口から検査し、開始段の型、保存した code・理由・次の操作、Verify 行と Console を照合した。宣言は Verify で選択済み、Receive で未確定。成功・受理時の通知寿命は従来どおり。
- AC8/D2 阻害 3。Delivery の窓とテストが同じ Prepare／Use For Next Play の操作入口を呼ぶ。実ローカル配布物を Prepare し、画面入力に相当する digest を変更して、既存の比較から `DeliveryPrepareFailed`、状態行、Console、ledger と環境の非更新を照合した。
- 外部実装レビューは [所見](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/307#pullrequestreview-6492228995) に記載された読了 head `fd4a7fb0`、阻害 0、所見 2。Verify 非 Ready を呼ぶ PlayHostAccessTests、PlayRefusalCatalogTests、ContentDeliverySettingsTests と今回の直接入口テストで Verify の SessionState を退避・復元する。ContentUnitAcquireStepTests の既存テスト変更は本節の AC19 の記録へ追記。補完レビュー時に旧 revision の発見 C 記録の一部が検索結果に表示されたというレビュー自身の記録を引き継ぐ。
- T0 は contract-audit エラー・警告 0、docs-audit エラー 0、既存 harvest 警告 7。取得依頼スクリプトの offline 検査 5/5。T1 は §5 の起点に取得依頼・受け取り・Delivery ledger・host 隣接クラスを加えた描画あり EditMode。Direct3D 11、324/324 Passed、Failed・Skipped・Inconclusive は各 0。差し戻しの新規 10 ケースもすべて Passed。step `passed` / exit 0、Unity と runner は自然終了。原 XML・ログ・監視結果を含む 8 ファイルをローカル固定し、期待 hash で取得して全ファイルの一致を確認した。取得案内は進行役から引き渡す。

##### 動作確認の証拠と影響経路

- `fd4a7fb0` の R1 は synthetic record の reload 照合、R2/R3 は `-CheckStateView` の Source Play 入場・Repaint・同じ入場への再接続・Exit。driver は Verify／Receive の直接入口も Delivery の Prepare／Use For Next Play も呼ばない。Verify の状態欄は共有 reader が読むが GameView の要約から除外される。取得依頼は Editor の update で登録する既存経路を通る。修正は新規依頼の存在と idle を確認した後の拒否分岐にあり、元の取得済み Editor ログには `ContentAcquireRequest`・`VerifyPlay`・`ContentDelivery` の出力が無い。Git の clean は ignore された依頼ファイルの当時の不在の証明には使っていない。
- 窓の型初期化、Toolbar 購読、Play 遷移、GameView の購読・描画、再 reload やレイアウト保存、driver、実行環境の入力に差分が届かないことから、本修正に追加の実 Editor 動作確認は割り当てない。旧 R3 と Play Entry の型初期化例外 0 は `fd4a7fb0` の原証拠として、判定 C の再利用判断へ渡す。新規に変更した各操作の正例・拒否は候補の T1 で確認した。795 件は `1a1b2579`、368 件は `fd4a7fb0`、84 件は `050ebadf` に帰属する。判定 C の必須限定 run と負例は候補で取得する。

- AC19 の既存テスト変更記録。ContentUnitAcquireStepTests の単位取得の失敗ケースに、型付き拒否の code・次の操作、結果から作る Play Entry の行と Console の照合を追加した。入力の保存・全体取得への非退行の assert を維持した。
- AC19 の既存 `ContentAcquireRequestsTests.R8_RemovingTheWaitThrows_DoesNotThrow_AndWarns` は、`Tick` の戻り値追加に伴い `Assert.DoesNotThrow` の呼出しをラムダに変更した。例外なし・処理中 file の除去・Warning の照合を維持した。
- develop は 4c31b6e4060b107cc61cd84cef78c4df9e7b647e、仮統合は conflict なし。対象 PR を除く open develop PR 12 件の全 file リストと候補差分の同一パス交差は 0 件。

## 7. Phase C

### 発見 C

- 別の Codex session が固定 head `050ebadf2b88fa1e75e9bbf2afa45fab1664f5f8`、引継ぎ `a298aa00cdf80820fa18fdeb2a547de3eabc538f` を照合。§6 の前に実装 base の 5 系統の拒否・失敗の生成箇所を独立に列挙し、完全差分、§6 の対応表、X1〜X14、外部所見を照合した。固定差分の contract-audit はエラー・警告 0、Unity 実行なし。外部レビューは `10fb50a1` に対する所見として扱い、今回の軽微修正と共用 fixture の修正差分も確認した。
- **D1（AC8・AC19、Phase A）。** 別の root B に Player を起動しようとして root A の観測が継続している場合、`PlayerOverlayLaunch.Run` は `PlayerStillObserved` の code・理由・次の操作を返し、Console と dialog に表示する。menu は戻り値を保存せず、`PlayStateReader.ReadPlayer` は A の `last-attempt.json` を優先するため、§3.1・§3.2 と AC8 が求める B の拒否の行は出ない。base 由来の `PlayHostAccessTests.FinishAfterStateLoss_PlayerObservation_KeepsAAndRefusesBUntilAEnds` は B の拒否に `WriteAttempt` が無く、B の file も作られないことを照合する。A への書込みは観測の試行・世代を置き換え、B への書込みも AC19 の既存契約に反する。壊れた観測先と非 Ready の起動前拒否も、現行の読み口ではその試行の理由を保持できない。
- **D2（AC8・§3.1、B の修正入力）。** Verify の開始・入場前の競合と map 不在、取得の受付・worker 結果、Delivery の既存拒否などに、割当表の経路または製品の入口から試行・窓の行・Console へ届く test が不足している。同じ code を使う helper の直接テストでは、各入口への配線を確認できない。配布の受け取りでは、開始前の検査を通って Install を待っている間に、受理済みの新しい操作に前回の Verify 拒否が残る。新しい Verify の受理時に消去する §3.1 の規則を、受け取りにも適用する。
- **D3（X7、B の修正入力）。** 名指しの動的 test は `PlayEntryDecision.PressInterruptedByReload` を直接呼ぶ。凍結した mutation が入る `PlayEntryTransaction.OnBeforeAssemblyReload` の待機相を通すよう改める。構造検査は現状でも当該 mutation を観測できる。
- **D4（X13、B の修正入力）。** 正常な観測先に対する余分な `EraseUnreadable` 呼出しは内部で no-op になり、削除回数に出ない。名指し test で正常時の余分な呼出し自体を観測する必要がある。
- 判定 C の限定 run、mutation run、R3 の正式判定は未実施。取得済みの動作確認は対象 head と原記録を保存した。新 revision 後の候補 head への再利用は、変更が検証入力へ及ぶかを判断担当が確認する。

### Phase A revision 4 の再開

- owner は 2026-12-24 に推奨方針を採用した。既存観測と両 root の試行 file を保護したまま、記録できない起動前拒否を Editor セッション内の通知として Play Entry に表示する。凍結案は §3.1、§4 の AC8・AC19、§5.0。D2〜D4 は B の修正入力。
- 再開時の clean HEAD `afbcfa3fb485de29a741ba040e7972354be44052`、公開済み実装 `050ebadf2b88fa1e75e9bbf2afa45fab1664f5f8`、revision 3 凍結 `d88217f8779e33ef07bd83945c78b9a8508aa531` と Draft PR #307 の状態ブロックを照合した。task `s5-c1` は active（version 1、配送待ち 0）。
- 最新 `develop` は `a86baf9939a25b1cd687520935520d5cb72b3f24`。対象の既存差分との path 交差は 0 件。Git の仮統合は conflict なし。起動時の asset 保持・telemetry、Content Directory と Unity runner の起動枠に間接影響がある。open の並行 Draft PR 12 件の変更 file を照合し直接交差は 0 件。#305（`301b753c`）は Player の単位起動と既存の `PlayEntryUnitTransactionTests` に関係する。Editor 側の観測や `FormatWired` の実装への差分はない。A で base は変更せず、取り込む時点で B/C の検証範囲と R3 を再照合する。

### 発見 C revision 4（窓初期化修正後）

- 担当は OpenAI Codex（GPT-6）。Phase B・動作確認から独立した新規 session で、凍結 cb748e0d2db6fcb158e8e95c9ebf59c0deb4727d、base c1f877c995a9bb09c36177db6799173d505315ff、対象実装 fd4a7fb028962f3f6b2ec7e1d7856fd9a1850989 を固定。開始時は clean HEAD、Draft PR #307 の公開 head と状態ブロックの引継ぎ SHA が 7900e8bd8c5848b99848baf7dab366883432d79f で一致。実装 head から本票の入力までの差分は本 HANDOFF のみ。外部実装レビューは別担当。
- 責務と依存、D1〜D4、AC19 と X1〜X17 の静的到達を確認。D1 の Player 観測・試行・通知と受理、D3/X7 の reload 判断差替えと transaction で計画を落とす経路、D4/X13 の正常 0・破損確認済み 1・取消 0 の呼出し観測を確認。X14 は R3 の完了 0 の標本、X15〜X17 は通知の保存・読取・後続拒否の保持を検査する経路を確認した。§6 を読む前の base 5 系統の棚卸し、全 patch の到達と assert、完全差分と機械検査を Evidence に保存。contract-audit（固定 base 指定）はエラー・警告 0。
- **阻害 1（AC8・P3・D2、B 適応）**。base の ContentAcquireRequests.cs:145–160 の生成経路が §6 の表から漏れている。現 head の同 file :143–162,303–319,333–352 で idle の Editor に取得依頼を置き host を Invalid にすると、製品の CanClaim → Tick が理由文字列の Warning を出して Start 前に戻る。Ready で壊れた JSON・version 不一致・requestId 欠けを置いても Warning だけで依頼を消費する。型付きの要求側結果・次の操作が Console へ届かない。既存の保持／除去と Manual 履歴の境界を保ちながら照合を足す。
- **阻害 2（AC8・P3・D2、B 適応）**。VerifyPlayLauncher.cs:204–208,246–249,259–269。host が Invalid、または登録構築中の再入で NotReady のとき、VerifyAsync／ReceiveAsync の直接入口は型付き結果を返し Verify の窓用通知を保存するが、Console 出力の前に return。凍結した系統別の入口からの保存・報告を満たさない。既存の予約と Delivery wrapper の出力ではこの経路を照合できない。
- **阻害 3（AC8・AC17・D2、B 適応）**。ContentDeliveryWindow.cs:62–63,188–195 の Prepare 後に digest 等を変更して Use For Next Play を押す既存の拒否は、ContentDeliverySettingsTests.cs:55–72,136–156 では実行されない。代わりに渡した body が IOException を投げるため、実比較が消えても同 test が通る。実比較から型付き拒否、同窓の状態行・Console・ledger 非作成まで検査する。
- B の同 head の描画あり限定 368/368 と動作再確認の Evidence を、別 session の受取側として reference と外から渡された期待 package hash で取得。R3 JSON と Editor share log の必須内容を閲覧した。初回 Repaint 完了は入場後 0.9246252 秒、7 行一致、描画失敗 0、Exit 後 0 部品。Editor ログにレイアウト保存と自然終了の記録があり、Play Entry 窓の型初期化例外 0、起動観測窓外の UICommon 例外 1。旧 r3 の 84/84 と R3 は 050ebadf、修正前 795/795 は 1a1b2579 の証拠として保持。この session の Unity 実行、patch の負例 run、判定 C、全回帰はいずれも未実施。
- 次は Phase B。凍結条件の変更は不要。独立レビューと証拠の監査は risk: normal で省略。発見 C の取得案内は進行役から差し戻し B へ渡す。受け手による取得は引継ぎ時に確認する。

### 発見 C revision 4（差し戻し修正の再確認）

- 前回の発見 C 担当 OpenAI Codex（GPT-6）が修正差分を再確認。開始時の clean HEAD、Draft PR #307 の公開 head と状態ブロックの引継ぎは 48b12854661ef0a01e5d24bff16e3172cad1ae55。凍結 cb748e0d2db6fcb158e8e95c9ebf59c0deb4727d、base c1f877c995a9bb09c36177db6799173d505315ff、指摘時 fd4a7fb028962f3f6b2ec7e1d7856fd9a1850989、修正実装 0cf0ffb4a75539f7b86185213a2456843e927a71 を照合。実装 head 以降は本 HANDOFF のみ。
- AC8 の取得依頼は製品の Tick で host 拒否を型付き Deferred、壊れた JSON・version 不一致・requestId 欠けを Refused とし、理由と次の操作を Console へ出す。既存の保持／除去・未採用の無言・Manual 履歴を維持。Verify／Receive の直接入口は不正・登録中の両方が SaveAndReport を通り、型付き拒否・窓の行・Console と宣言の既知／未確定を製品経路で確認した。通知の消去は共通 sequence の受理点のまま。
- AC8・AC17 の Delivery は実窓と同じ Prepare／Use For Next Play の入口から、実ローカル配布物を Prepare 後に digest を変更するケースを照合。実比較から DeliveryPrepareFailed、状態行、Console に届き、ledger と環境を更新しない。阻害 3 件は解消。修正差分に追加の凍結条件違反なし。
- 外部実装レビュー fd4a7fb0 の 2 所見は、該当テストの Verify 通知の退避・復元と、ContentUnitAcquireStepTests の AC19 変更理由の §6 追記で対応済み。外部担当の修正後 head の読了はここで確認していない。独立レビューと証拠の監査は risk: normal により省略。
- B の修正後 T0・T1 取得案内から reference と期待 package hash で 8 ファイルを取得。描画あり Direct3D 11 の XML 324/324 Passed、Failed・Skipped・Inconclusive 各 0、新規の 10 ケースを名前で確認、step passed/exit 0・自然終了。contract-audit は発見 C の固定 base 指定の再実行を含めエラー・警告 0。取得依頼 script の offline 検査は 5/5。再確認記録と固定差分はローカル固定し、9 ファイルを読戻し照合した。
- R3 の実測は fd4a7fb0。Source の起動は変更した Verify／受け取り／Delivery の操作入口を通らない。共通読み口の Verify 欄は GameView の投影外で、読み取り口も変更なし。取得依頼は既存の update で同じ存在・idle 条件を通り、修正分岐は依頼があった場合の拒否だけ。元の Editor ログにこれらの操作出力は無い。Play record、読み口、描画と終了の購読、driver と描画環境の入力に差分なし。元の R3 JSON と Editor ログの出所を保って判定 C に渡す。再利用の正式記録は判定 C。発見 C の Unity 実行、負例 run、GO 判定、全回帰は未実施。

### 判定 C revision 4（初回取得）

- **NO-GO。** OpenAI Codex（GPT-6）が B・動作確認・発見 C と別の新規 session で、凍結 `cb748e0d`、base `c1f877c9`、実装 `0cf0ffb4`、clean な引継ぎ `3dda8d42` を照合した。候補から引継ぎまでの差分は本 HANDOFF のみ。固定差分は発見 C 再確認の原証拠と一致し、contract-audit はエラー・警告各 0。対象実装をローカル tag `evidence/s5-c1/r4-judgment` で保持した。
- **描画あり限定 run 1 本。** Unity 6000.6.9f1 / Direct3D 11、完全名の 39 class を source で確認し `[Explicit]` 属性 0。XML は 784/784 Passed、Failed・Skipped・Inconclusive 各 0。凍結した 26 メソッドに対応する 31 case の完全名と Passed を全件確認し、AC8（D2）の両 parameter case を含む。XML 完成後の native 終了停滞で Harness が対象を強制停止したため、step が `passed`/0 でも判定必須の終了条件は未達。停止記録・watch・step・XML・生ログを保存した。旧 84/84 と旧 R3 は `050ebadf`、B の 795/795 と窓の型初期化例外が出た実測は `1a1b2579`、差し戻し後の 324/324 は `0cf0ffb4` の B 証拠として扱う。
- **名指し patch。** 凍結した言明から製品差分を独立に作り、候補 `0cf0ffb4` の検証用 checkout で各回の適用と復元を確認した。EditMode は 19/19 試行で名指しの失敗を XML・step・生ログと source の assert で確認した。各 run は compile error 0、Unity 自然終了 2（test 失敗）、runner exit 1。X7・X11・X12 はそれぞれ別 run 2 本、X7 のコード置換はコード不一致と構造違反の両方。X9 は busy を検査する同じ case の予約直後の assert で先に誤消費を検出した。X16 は通知キー消去後の反復読取で、キー集合の最終 assert より先に窓用の行が欠けて失敗した。
- **R3 正例。** `fd4a7fb0` の別 session の動作確認 bundle を取得し、scenario の対象 SHA、driver と Editor 6000.6.9f1 / Direct3D 11、入場後 0.908 秒の初回試行・0.925 秒の完了、描画失敗 0、7 行一致、R2 と同じ `EnteredPlay`・Error 0・Exception 0、Exit 後の部品 0、自然終了と復元を照合した。候補までの変更は Verify／受け取り／Delivery の操作入口と依頼がある時の取得受付、拒否の追加。Source の起動・GameView の投影・Play record・driver と実行条件への到達は無く、元の出所を保って採用した。窓の型初期化例外は 0、元 bundle の Exit 時の UICommon 例外 1 は起動観測窓外。
- **X14 負例。** 候補から実 Editor を起動し、GameView の前面を確認して `spring-full / Source`、Domain Reload 有効で入場した。時刻 96.2123376 秒の入場から 0.9161547 秒後に初回試行。保存標本は部品 1、要約 7 行、試行 3394、完了 0、描画失敗 0。Exit 後は部品 0、Play 設定・選択・Search 設定の復元済み、Editor は自然終了 0。狙った描画欠落を確認した。
- **統合側の照合。** `develop` の `4c31b6e4` では起動時のフレーム計測、bootstrap の保持観測登録と破棄、Scene Kernel が実行経路に関わる。runner には PC 全体の slot と XML 完成後の返却が増えた。Play の読み口、R3 driver、`FormatWired` の出力は同じで、固定候補とのテキスト競合は検出されなかった。統合後の計時・終了は改めて評価する。#305 は開始時 Draft `301b753c`、終了照合時は OPEN・非 Draft `11e6fd26`（後続差分は文書のみ）、develop に未収載。Player 単位起動と共有 bootstrap の署名、AC19 の `PlayEntryUnitTransactionTests` の呼出しに影響するため、先に取り込まれた場合は合流後の再照合対象。
- **外部実装レビュー。** 候補 `0cf0ffb4` に阻害 0、軽微所見 2。AC19 のラムダ変更を §6 に追記した。`AcquireRequestInvalid` の enum 追記順は、既存保存が名前で数値利用も確認されなかったため、次の同 enum 変更への入力とした。
- **証拠と残件。** 限定 run、EditMode patch、X14 は同一 PC の取得案内 `r4-judgment-T1-evidence-guide.json`、`r4-judgment-patches-evidence-guide.json`、`r4-judgment-X14-evidence-guide.json`。正例は元の `r4-window-fix-operation-check-evidence-guide.json`。残件は描画あり限定 run の自然終了の証拠。独立レビューと証拠の監査は risk normal により省略。全回帰は判定 C の再確認後の別発注を待つ。

### 判定 C revision 4（限定 run の終了条件の再取得）

- **GO。** 同じ担当がローカル票 `7a3319f1` から再開し、実装 `0cf0ffb4` で `s5c1-r4-T1-exit-recheck-01` を 1 回実行した。起動前に、前回の失敗を XML 完成後の終了停滞とする仮説、同一の Unity 6000.6.9f1・描画あり EditMode・39 class 完全名 filter、確認項目と終了規則を Git 外の取得記録に固定した。検証 checkout は clean で開始・終了時にロックなし。起動ガード後に別 checkout の Unity も起動した。対象 E の単独使用と、今回の PID・親 PID・開始時刻・結果の出力先を照合した。
- **実行結果。** XML root `Passed`、784/784 Passed、Failed 0、Skipped 0、Inconclusive 0。凍結 26 メソッドの 31 case は全件 Passed。step `passed`、exit 0。runner と Watch は exit 0。runner が保持した Unity の handle の signal と実 exit 0、対応する PID／親 PID、終了ログを照合し、自然終了を確認した。初回の強制停止 run は当時の結果のまま保存し、判定の成功証拠から外した。追加取得はこの 1 回で終了した。
- **再利用。** EditMode 負例 19 試行と X14 は候補の原 bundle を再利用した。R3 正例は前回照合のとおり、実測元 `fd4a7fb0` の bundle を出所付きで再利用した。外部実装レビューと公開 head の CI は進行役が確認済み。
- **統合側。** develop `65c834b3` と #305 MERGED・非 Draft `11e6fd26` を再照合した。#305 の head は develop に収載済み。前回の develop 以降の差分は #305 のマージ。共有 bootstrap の ContentUnitStartup・BootstrapSourcePolicy と AC19 の PlayEntryUnitTransactionTests が変わった。runner・R3 driver・保持観測の実装に今回の追加差分は無い。変更範囲を取得案内内の統合照合に保存した。候補との merge-tree にテキスト競合なし。起動・保持観測・runner に関する前回の統合影響を引き継ぎ、統合後の実機結果は別 head の証拠として扱う。
- **証拠。** 追加取得の案内は `r4-judgment-T1-exit-recheck-evidence-guide.json`。同一 PC のローカル固定と読戻しを確認した。全回帰は未実施。開始には別発注が必要。

### 全回帰ゲート

- 状態: 通過（0cf0ffb4a75539f7b86185213a2456843e927a71）。
- 判定 C GO の票 `2d9f1c54` を照合済み。進行役が期待 package hash で取得した 784/784 Passed、step passed / exit 0、Inconclusive 0 の終了再取得を入口とした。risk normal により独立レビューと証拠の監査は省略。外部レビューは実装 `0cf0ffb4` に対し阻害 0。公開 head `48b12854` の CI は進行役が 23/23 SUCCESS を確認し、起動前の再照合は同 head で 27 件 SUCCESS。
- 検証 checkout の固定実装 `0cf0ffb4a75539f7b86185213a2456843e927a71` で、`pwsh tools/run-tests.ps1 -WithGraphics` を空 filter で一回実行。RunId `s5c1-r4-t2-fixed-01`、GUID `5eca74ec-5b05-4b2c-b174-afa7b7f1f4df`。XML root `Passed`、total 4564、Passed 4507、Failed 0、Skipped 57、Inconclusive 0。step `passed` / exit 0。step の failure は空。Unity 6000.6.9f1 / Direct3D 11、空 filter。見張りの所要 50.3 分（XML 実行 49.5 分）。
- Unity は runner が保持したプロセスの signal と実 exit 0 を照合し、自然終了。
- 全回帰の原証拠は `r4-final-regression-evidence-guide.json`。XML・log・step・Watch summary 等をローカル固定し、読戻しを確認した。検証 checkout は終了時に固定 SHA と clean、ロックなし、当該 Unity の残存なしを照合した。
- 取得時の develop は `65c834b3`。#305（MERGED、head `11e6fd26`）は develop に収載済み。候補との直接パス交差は 0 件、merge-tree exit 0。Player 初期化・要求時解決の配線（AbstractApplicationInitializer、BootstrapSourcePolicy、ContentUnitStartup）と、PlayEntryUnitTransactionTests の呼出し、PlayerKindEndToEndTests、PlayerUnitEndToEndTests の差分を統合側の判断材料に引き継ぐ。この結果は固定候補に帰属する。

## 8. Phase C'

- 独立レビュー: 省略（risk: normal）
- 証拠の監査: 省略（risk: normal）

## 9. Phase D

（未着手。）
