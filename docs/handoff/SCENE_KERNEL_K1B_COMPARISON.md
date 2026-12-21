# K1b: 今の SceneDirector を台本で決定的に動かし、K1a の中核と観測を突き合わせる

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C の取り直しは **GO**（§7.5。head `a67b566e`）。全回帰ゲートは head `d34d6129` で **通過**（§7.6）。前の判定 C の NO-GO（§7.3）の J2 は `35ce0553`、J1 は E1 のとおり CI の job を 2 つに分けた `a67b566e` で直し、修正差分の発見 C（§7.4）は阻害なし。次は Phase D。進行役が取りまとめる）
- branch: `claude/scene-kernel-k1b`（PR の base は `develop`）
- workflow task: `scene-k1b-comparison`（B の着手で `start` した）
- implementation base commit: `5c35a1a7`（2026-12-21 の `develop`。PR #316（K1a）のマージの後）。code の事実と行番号はこの commit の値
- implementation head commit: `a67b566e`
- 前の implementation head: `aedd661c`・`d0011a67` は外部実装レビュー（7906413105 の 2 件、7912228616 の 1 件）で、`c83b6eef` は発見 C（§7.1 の F1〜F3）で、`f1a8fc77` は判定 C（§7.3 の J1・J2）で B へ戻した（§6.4〜§6.7）。`35ce0553` は J2 の直しで、J1 の直し（§6.8）は `a67b566e`
- A3 凍結記録: 承認者 owner（root）、2026-12-21、対象 revision 3（この commit）。根拠: PR #318 の会話で owner が「再レビューの反映と台本の抜けの点検の後に凍結」と指示し、U1 を推奨のとおりと決めた
- risk: `normal`。理由: 製品の振る舞いを変えない。変えるのは、製品から呼ばれない中核（`SceneSystem/Kernel/`、全部 `internal`）と、test の assembly の新しい folder と、.NET の検査だけである。公開 API・asmdef・`SceneState`・`SceneDirector` の code は変えない。中核の既定の振る舞いは K1a と同じに保ち、それを数で確かめる（AC-1）。独立レビューと証拠の監査を省く代わりに、比べる道具が嘘をつかない事を受け入れ条件にする（AC-4・AC-5）。K2（配線）は `high` にする
- owner: root（依頼者）
- created: 2026-12-21
- expires: 2027-02-28、または置き換える revision
- harvest to: 比べる道具は test の code として残る（K2 が、配線した Director と旧い Director を同じ台本で比べるのに使う）。恒久の説明は `unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/README.md`（このスライスで作る）と `tools/SceneKernelOfflineTests/README.md`（変種の節を足す）。答え（§2.4 の答えの表、Δ ごとの影響、K2 への入力）は `docs/handoff/SCENE_SYSTEM_PROGRAM.md` §9 の SS-5 の段の「K1a の結果と、K1b・K2 への入力」の後へ書く。`unity/Assets/Docs/Architecture/` は変えない（契約を変えないため）
- Phase A snapshot の取得案内・状態: 不要（Git の外の補助 file、機械向けの期待値 file、照合 script を使わない）
- Phase B result snapshot の取得案内・状態: 不要（commit で固定する）
- evidence bundle の取得案内・状態: ローカル固定済み（未昇格。task `scene-k1b-comparison` の `evidence stage`）。2 本: (1) 判定 C の取り直し（GO、§7.5。対象 base `5c35a1a7` / head `a67b566e`）の bundle。取得案内は repo の外の `evidence-guides/scene-k1b-comparison/scene-k1b-comparison-judge-v4-evidence-guide.md`（送信担当の別 process の fetch で全 336 file の hash の一致を確かめた）。(2) 前の判定 C（NO-GO、§7.3。対象 head `f1a8fc77`）の bundle。取得案内は同じ folder の `scene-k1b-comparison-judge-evidence-guide.md`（全 347 file の一致を確かめた。(1) が再利用した base の run `B1`・`B2` はここに在る）。全回帰ゲートの原記録は判定 C の bundle とは別に、同じ task の `evidence stage` で固定した（§7.6。取得案内は同じ folder の `scene-k1b-comparison-gate-evidence-guide.md`、全 10 file の一致を確かめた）。受け手の確認は未実施
- C' blind bundle の取得案内・状態: 対象外（`risk: normal` で独立レビューと証拠の監査を省く）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（進行役のマージ判断）。判定 C の取り直しは GO（§7.5）、全回帰ゲートは通過（§7.6）で、検証の工程は全部済んだ
  - 次の作業（進行役）: (1) マージの前に、PR の状態ブロックと本文の要約が最終の head と一致する事を確かめる（`phases-and-handoff.md`）。判定 C の結論（§7.3 の NO-GO と §7.5 の GO）と全回帰ゲートの通過を本文に要約する。(2) [Phase D の保存・引渡しの確認](../../.agents/skills/osm-workflow/references/review-evidence.md#phase-d-の保存引渡し確認)（§0 の取得案内の 3 本）。(3) マージ。(4) harvest（§0 の harvest to: README 2 つと、program `SCENE_SYSTEM_PROGRAM.md` §9 の SS-5 への答えの表・Δ ごとの影響・K2 への入力。材料は §7.5 と判定 C の bundle の `judge-v4/verdict.md`・`judge/verdict.md`）と本書の削除。(5) `tools/workflow-task.ps1 end`（task `scene-k1b-comparison`）
  - 全回帰ゲートの通過の後に head が変わる時: `flow.md` の全回帰ゲートの「通過の後に head が変わった時」。`d34d6129` からマージする head までの差分が文書（`docs/` と HANDOFF、`.md`）だけなら流し直さない
  - 読む範囲: §0、§7.3、§7.5、§7.6
  - 必要な権限: push・PR の編集・マージ（進行役）、Artifact Storage の通常操作
  - 引き渡さないもの: 判定 C・全回帰ゲートの session の会話
  - 進行役の条件（Phase A の後の B〜D を含む全担当）:
    - owner は答えられない（外出中）。確認を求めず、§2.5 の停止規則で止まる。止まる時は理由と違反根拠を最終メッセージに書く。Phase A の凍結は owner が戻ってから受ける。
    - 他の担当を起こさない（subagent・別 session・外部 CLI のレビューを含む）。次の担当は進行役が起こす。
    - push と PR の状態ブロック・本文の編集は進行役が行う。担当は commit までで止め、push しない。
    - implementation head の欄が句なら、記録 commit で起動時に渡された SHA にする。
    - 担当のモデルは Opus（同じ系列の別 session）。記録には「独立性制約あり（同じ系列の別 session）」と書く。
    - 外部実装レビュー: head `c83b6eef`・`f1a8fc77`・`35ce0553` は依頼しない（外部実装レビューは owner が望む時に頼む物で、owner は外出中で頼んでいない。進行役の決定）。判定 C は所見を待たない。届いた所見は進行役が記録し、阻害の指摘は B へ戻す。
### この文書の入力

- K1a の HANDOFF の最後の版（`b97ba949^` の `docs/handoff/SCENE_KERNEL_K1A_CORE.md`。以下「K1a」）の §2.3（中核の規則）、§2.4（K1b へ送った問い）、§5（契約の例と await の地図）。
- program `docs/handoff/SCENE_SYSTEM_PROGRAM.md` §9 の SS-5 の「K1a の結果と、K1b・K2 への入力」の 3〜6。
- 研究の文書（PR #315、未マージ、head `159c1646`。以下「研究」）の §8.3（契約の変更 Δ1・Δ4・Δ5・Δ6・Δ7）、§9.5、§11.2・§11.3。
- PR #315 の外部のコメント 3 件: 7884992471（「中核は今の契約のまま作り、Δ は後の段で 1 つずつ外すべき」。Python のモデルで Δ1・Δ6 を条件 2 つで切った変種を流した記録）、7885888791（K1b への入力 2・3: 戻らない段からの出口、Δ を外した変種で除外なしの一致を見る 1 本）、7887457218（通知の中の閉鎖とキューの段の開始）、7899386324（7885888791 の §2 の訂正。戻らない段からの出口の形を取り下げ、「待ち手の決着と名前の隔離だけを前へ出し、走っている hook の完了は待ち続ける」に直した物）。
- PR #318（本書の Draft PR）のコメント 2 件: 7900530168（外部計画レビュー）、7900548950（一次レビュー）。採否は §5.1。
- 書き分け: 〔事実〕= base の code・文書で確かめた事。〔推論〕= 導いたが確かめていない事。〔他の記録〕= 上のコメント・K1a の記録が報告した事で、本書は取り直していない物。

## 1. 目的と対象外

- 目的: 今の `SceneDirector` を、偽の factory と偽の実体の I/O の上で、段の完了の順を台本で握って決定的に動かす道具を作る。同じ台本を K1a の中核にも流し、観測（段の始まりの順、`SceneState` の遷移と通知、要求と Remove の結果）を機械で突き合わせる。中核に、契約の変更（Δ1・Δ4・Δ5・Δ6・Δ7）を 1 つずつ外せる切替を足し、全部を外した中核（今の契約を写した変種）が今の Director と除外なしで一致するかを確かめる。owner が K2 で、どの Δ を採るか、今の契約のまま配線するかを、人の読みではなく機械で取った差で決められるようにする。
- 利用者: (a) owner。K2 の進め方と Δ の採否を、このスライスの答えの表で決める。(b) Scene System を変更する担当（人と AI）。K2 で、配線した Director と旧い Director を同じ台本で比べる。ゲーム開発者の操作は無い（製品の振る舞いを変えないため）。
- 対象外:
  - 製品への配線（K2）。Δ の採否（K2 の A0 の後に owner）。K2 を今の契約のまま配線するか（コメント 7884992471 の提案。このスライスの答えを入力に、K2 の A0 で決める）。
  - 今の Director の完了の順の総当たり。台本の入力列だけを流し、1 本の所要を記録する（総当たりが現実的かは K2 の A0 が、この所要で決める）。
  - 戻らない段からの出口（「段を見限った」を外から書く事実にし、待ち手の決着と名前の隔離だけを前へ出す。7899386324 の形）。owner の決定で、K2 の前の規則の組の改訂に置く（§2.6 の U1）。
  - 一様な入れ子の撤去の順（K4）。遅らせた解放・予算・隔離の解除（K3・K4）。
  - Unity の実の I/O（Addressables、`SceneManager`、描画）と、VfxSystem・Update の gate の振る舞い（K2 の A0）。
  - `SceneDirector`・`SceneBase`・`UICommon` と、既存の test の double（`Tests/Scene/TestDoubles/`）の変更。新しい asmdef。
  - 研究の文書と `tools/Research/SceneKernelModel/` の扱い（PR #315 の側）。
- 現況:
  - K1a の中核は C# で在り、契約の変更 Δ1・Δ4・Δ5・Δ6・Δ7 を含む形で書かれている〔事実: K1a §2.3〕。`SceneKernel` の API は `Add`・`AddChild`・`Remove`・`Withdraw`・`Complete`・`Dispose`・`IsClosed` で、段の開始・取消の依頼・効果を `IKernelPort` へ渡す〔事実: `SceneKernel.cs:76-252`、`KernelContracts.cs:211-223`〕。
  - 契約の例と await の地図は観測の語彙で書かれているが、偽の port（`tools/SceneKernelOfflineTests/FakeKernelPort.cs`）の上の述語で、Unity の assembly からは使えない〔事実: `KernelContractCases.cs:44-110`〕。
  - 今の Director の test は、`TestableSceneDirector` が実体のロード（名前ごとの gate `SceneLoadGates`）と unload（`UnitySceneUnloadAction`）を差し替え、`TestSceneBase` が hook を差し込みで動かす〔事実: `Tests/Scene/TestDoubles/TestableSceneDirector.cs:24-60,162-205`、`TestSceneBase.cs`〕。Director は撤去の途中と Ready の後処理で `UniTask.Yield()` を 3 箇所で使う（`SceneDirector.TreeClosure.cs:549,596`、`SceneDirector.Loading.cs:408`）〔事実〕。既存の test は、決まった frame の数を `UniTask.Yield(PlayerLoopTiming.Update)` で進めて待つ（`SceneDirectorTransitionTests.cs:23,521-` は条件を最大 600 frame 見る）〔事実〕。
  - 今の契約の「保留」: 締切は `NecessaryAlways` の群ごとで、群の根の Unity のロードの開始で群の全部が締切を越える。需要が 0 になった世代と Remove を受けた世代は、締切の前なら取消の掃除で終わり、後なら Ready まで進めてから撤去する。撤去の開始までに新しい需要が来れば撤去しない〔事実: `05-scene.md:797,809`、`SceneDirector.Instances.cs:1302-1311`、`SceneDirector.Loading.cs:26`〕。部分木を閉じる時は、ロード中の世代が Active か終わりになるまで待ってから 3 相で外す（drain）〔事実: `05-scene.md:828`、`SceneDirector.TreeClosure.cs:540-597`〕。
  - コメント 7884992471 は、Python のモデルに条件 2 つ（保留と、要求の子の開始の順）を足した変種で、15 シナリオ × 2 順が PASS、契約の例 11 件のうち 9 件が合ったと書く。Δ4・Δ5・Δ7 は試していない〔他の記録〕。7885888791 の §3 は、`ce7ac7f8` の中核に条件 2 つを足した変種で、契約の例 15 件のうち 5 件が落ち、「今の保留は条件 1 つでは写らない」と書く〔他の記録〕。
- UC ごとの利用者の入力: なし（利用者の操作が無い）。担当が道具を走らせる操作は、Unity の限定 run（filter は §5）と、.NET の引数なしの run の 2 つで、台本・切替・期待は全部 code の中の宣言から決まる（開発時の宣言）。

## 2. 意思決定と受け入れ境界

### 2.0 決まった事

- このスライスが答える問い: **今の `SceneDirector` を、偽の factory と偽の実体の I/O で、段の完了の順を台本で握って決定的に動かせるか。動かせるなら、同じ台本で、契約の変更を全部外した中核の変種は、今の Director と観測が除外なしで一致するか。一致しない所は、どの規則の差か。**
- 比べ方の決定（A1。主担当が決めた）: **主の比較は「Δ を全部外した変種」と今の Director の、除外なしの一致** にする。Δ を含む中核（K1a の既定）と Director の差は記録するだけで、合否に使わない。理由: Δ を除いて比べると、違いが出るたびに「Δ の所為か、中核の誤りか」を人が分けることになり、研究の初版の 10 件のうち 5 件が通った「人の読みに預ける」穴がそのまま残る（コメント 7884992471・7885888791 の §3。研究 §14 の総評）。変種と一致すれば、残る違いは中核の誤りか今の Director の欠陥か道具の誤りのどれかで、Δ の言い訳が入らない。Δ ごとの影響は、全部を外した変種と、その Δ だけを入れた変種の差として機械で出る。program の SS-5 の 4 の「Δ を除いて一致するか」は、この形に読み替えた（問いの中身を強める側で、提供する保証と優先順位は変わらない）。
- 研究の §11.2 の 2 と K1a の §2.4 が「1 本」と書いた変種の比較を、主の比較へ上げる理由: 変種を作れない Δ が在るなら、それ自体が K2 の前に知るべき答えである（コメント 7884992471）。
- スライス分割の判断（A1 の終わり）: **分割しない。** 契機は「独立して失敗しうる未知が 2 つ在る」（(1) 今の Director を決定的に動かせるか、(2) 中核に今の契約を、規則の組を変えずに写せるか）。(1) は Unity の EditMode、(2) は .NET の上の問いで、別々に失敗しうる。ただし、比べる答え（問いの後半）は 2 つが揃わないと出ず、分けると両方のスライスに同じ台本と比べる道具が要る。代わりに Phase B の中に判断点を 2 つ置き、先に失敗しうる方で止まれるようにする（§2.5 の D1・D2）。D1 を先にするのは、(1) が成り立たなければ (2) の比べる相手が無くなるからである。
- 判定 C の照合 script: 使わない。判定は Unity の限定 run の XML（test の出力の行を含む）と、.NET の program の出力の行と終了コードを、判定 C の担当が読む。

### 2.1 進める最低条件

**不変条件（起きてはいけない事）**

- **I1 製品の振る舞いと、中核の既定の振る舞いを変えない。** 主張: このスライスの後も、Unity の上の製品のどの経路も中核と比べる道具の code を実行しない。中核は、切替を渡さずに作ると、K1a と同じ振る舞いをする。
  - 崩しうる経路: (a) K1a の I1 の経路 (a)〜(h)（製品からの参照、Unity が自動に実行する属性・派生、static の初期化、名前による型の検索、link する既存の file の書き換え、製品の partial class の続き、assembly の属性、`.meta` の欠け）。(b) 切替の既定値を取り違える（全部を外した変種が既定になる）。(c) 切替の分岐が、切替を渡さない時の規則の適用の順を変える（例: 閉じる規則の判定の前に、切替の条件を読む式を足し、短絡の順が変わる）。(d) 比べる道具が、既存の test の double・共有の fixture・`SetUp` を変え、既存の Scene の test の入力が変わる。
  - 探索した境界: (a) は K1a の AC-1 と同じ静的な検査で塞ぐ（AC-1）。(b)(c) は、切替を渡さない中核で K1a の .NET の検査の 96 件を流し、各行の状態の数と遷移の数が base の同じ run と一致する事で塞ぐ（AC-1 の (6)）。探索の数が 1 つでも違えば、規則の適用が変わった事になる。(d) は差分の file の一覧で塞ぐ（AC-1 の (1)）。
  - 未確認: 状態の数が一致しても、同じ状態の集合とは限らない（鍵は 128 bit の hash）。K1a と同じ限界である。
- **I2 中核は Unity と UniTask に依らない。** 主張は K1a の I2 と同じ。切替を足しても、`netstandard2.1`・`LangVersion` 9.0 で compile でき、`#if` を使わない（AC-1 の (5)）。
- **I3 比べる道具は、違いを見逃さず、違いを作らない。** 主張: 2 つの系の観測が違えば `MISMATCH` を出し、同じなら `MATCH` を出す。道具の側の都合（frame の進め方、個体の名付け、観測の取りこぼし）で、どちらの答えも作らない。
  - 崩しうる経路: (a) Director の非同期の継続が終わる前に台本の次の歩へ進み、観測を取りこぼす（frame の待ちが短い）。(b) 片方の系でだけ観測の種類を記録しない、または比べる時に落とす。(c) 個体の名付け（名前と世代）が、2 つの系で違う個体を同じ名前にする（例: 片方で一度も scope を作らずに終わる世代が在り、世代の数え方がずれる）。(d) 比べる時の正規化が強すぎ、違う列を同じにする。(e) 台本の歩が片方の系で出せない時に、黙って飛ばす。(f) Director の振る舞いが run ごとに変わる（frame の時刻、`Time`、GC、辞書の順に依る）。(g) 中核の adapter が、段の同期の完了と処理待ちの完了を取り違え、台本と違う入力を中核に与える。
  - 探索した境界: (a)(f) は、同じ台本を 2 回と、静まりの判定の frame の数を 4 倍にした 1 回で流し、観測が全部同じである事で塞ぐ（AC-4 の (1)(2)）。(b)(d) は、観測の種類ごとに 1 つ違いを入れた写しを比べる自己検査（AC-4 の (3)）と、Director の adapter の写しを既存の test の言明から起こした期待と照合する golden（AC-4 の (5)）で塞ぐ。答えは観測の種類ごとに出し、1 つの種類の違いが他の種類を隠さない（§2.3）。(c) は、Director の個体を `ISceneInstance.Sequence`（受理の順）で名付け、scope を作らずに終わる世代の後に同じ名前の世代が続く台本（`scopeless_generation_then_next`）で塞ぐ（§2.3、Q6）。(e) は「出せない歩」を観測の 1 つとして記録し、比べる対象に入れる事で塞ぐ（§2.3）。両方の系が同じ歩で出せずに同じ列になる場合は、台本ごとに宣言した到達点に両方が届かなければ `UNVERIFIED` とし、`MATCH` に数えない（§2.3。自己検査 `unverified`）。同じ歩の中の通知と遷移の前後は、通知の時のその場の状態を通知の観測に入れて比べる（§2.3。golden と AC-4 の (3)）。(g) は中核の adapter の作りの規則（§2.3）と、写した K1a の契約の例と await の地図を .NET で既定の中核に当てる行（AC-2 の (3)）で塞ぐ。
  - 未確認: 手で書いた台本と生成した台本（§2.3 の「台本の生成」）の外の完了の順。生成は再入の無い 4 シナリオの探索からだけで、`Arm` を持つ形は手で書いた台本に限る。frame の待ちを 4 倍にしても取れない、もっと長い連鎖（Director の中に、観測を変えずに何 frame も進む連鎖が在れば見逃す。base の `UniTask.Yield` は 3 箇所で、連鎖しても観測の変化を挟むと読む〔推論〕）。
- **I4 変種は、宣言した所の外で中核の規則を変えない。** 主張: 切替 1 つは、§2.3 の表のその行の規則だけを変える。全部を外した変種は、§5 の宣言した除外の外で、K1a の状態の検査（S1〜S23、L1、L2、C1）を満たす。
  - 崩しうる経路: (a) 切替が別の Δ の規則まで変える（例: Δ1 の保留を「閉じる規則」として足し、閉じる規則が 3 つになって、Δ5 の drain の時点が変わる）。(b) 変種が、閉じた個体の前進・出口の重複・子孫より先の終わりなど、どの契約でも許されない状態に着く。(c) 宣言した除外が広すぎ、変種の誤りを除外の中に隠す。
  - 探索した境界: (a) は、切替 1 つだけを入れた変種で、変種の表の行ごとに、その行を使った台本で違いが出る事を見る（AC-5 の (2)）。(b)(c) は、全部を外した変種で K1a の名前つき 21 シナリオと `grid` の 36 件を探索し、§5 の除外の表の物だけを外して全部の検査を当てる事で塞ぐ（AC-2）。除外は検査の記号と、除く個体の条件で書き、「この Δ の時は検査を当てない」の形にしない。
  - 未確認: `incremental`・`siblings`・`chain` 等、名前つきと `grid` の外の形の上の変種。

**成立条件（起きなければならない事）**

- **E1** 今の Director を、§2.3 の Director の adapter で、§5 の台本の全部について決定的に動かせる（AC-4 の (1)(2)）。1 本の所要を記録する。
- **E2** 中核（既定と、§2.3 の切替の組み合わせ）を、§2.3 の中核の adapter で、同じ台本で動かせる。
- **E3** §5 の台本と生成した台本の全部に、比べた組（§2.3 の「比べる組」）ごとの答え（`MATCH`、`MISMATCH` と最初に違った歩と観測、または両方が到達点に届かなかった `UNVERIFIED`）が出て、変種の表の行ごとに、その行を使って到達点に届いた台本の数が出る（AC-3）。
- **E4** 全部を外した変種が、§5 の除外の外で K1a の状態の検査を満たす（AC-2）。
- **E5** 判定 C が、全部を外した変種との `MISMATCH` の全部を、§2.4 の原因のどれかに分け、根拠の行を付ける（AC-6）。

### 2.2 受け入れ条件

| AC | 条件 | 検証する条件 | 失敗経路 |
|---|---|---|---|
| AC-1 | (1) implementation head での `git diff --name-only <base> <head>` の file が、`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/` の file（新しい file の `.meta` を含む）、`unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/` の新しい file（`.meta` と folder の `.meta` を含む）、`tools/SceneKernelOfflineTests/` の file、`docs/handoff/` の本書だけである（program への答えの記入は Phase D の harvest で、implementation head の後）。(2) `rg -n "SceneSystem\.Kernel" unity/Assets --glob '!**/SceneSystem/Kernel/**' --glob '!**/Tests/Scene/KernelComparison/**'` が 0 件。(3) K1a の AC-1 の (3)〜(7) が `Kernel/` で成り立つ。(4) `KernelComparison/` の中に `RuntimeInitializeOnLoadMethod`・`InitializeOnLoad`・`[assembly:`・`ModuleInitializer` が 0 件。`KernelComparison/Core/` の中に `UnityEngine`・`UnityEditor`・`Cysharp`・`NUnit` の参照と `#if` が 0 件。(5) K1a の AC-2 の (1)〜(3)（`Kernel/*.cs` の全部を link し、`netstandard2.1`・`LangVersion` 9.0 の一時の csproj で build できる。`Kernel/` に `#if` が 0 件）。(6) 判定 C の担当が、base と head で .NET の program を `--only` で K1a の 96 件（id は base の引数なしの run の行）に絞って流し、各行の `states=`・`transitions=`・`c1=` が一致し、どちらも `PASS` | I1・I2 | 製品の code が中核か道具を参照する、既存の test の double を変える、切替の既定を取り違える、切替の分岐が既定の規則の順を変える、`Core/` が Unity に依る、の各経路で (1)〜(6) のどれかが成り立たなくなる |
| AC-2 | 同じ head の .NET の program の引数なしの run 1 回が終了コード 0 で終わり、(1) K1a の 96 件、(2) 変種の探索の行 `explore-today:<id>`（名前つき 21 シナリオと `grid` の 36 件の 57 件。D2 で切らなかった Δ が在れば id は §2.5 のとおり）、(3) 写した契約の例と await の地図を既定の中核に流した行 `k1a-copy:<id>`（36 件）、(4) 生成した台本の file が今の探索から作り直した物と一致する行 `gen-sync` と、生成した台本を `today` で再生して狙った遷移と行の記号に届く行 `gen-reach`（§2.3 の「台本の生成」）が、全部 `PASS` で、`INCOMPLETE` が無い。全体の所要の行が 900 秒以下 | I4・E4・I3 の (g) | 変種が閉じた個体を前進させる、子孫より先に終える、除外の外の検査を破る、写した例が K1a の期待を満たさない（写し損ね、中核の adapter の誤り）、生成した台本が変種の変更に追いついていない、と、その行が `FAIL` になる |
| AC-3 | (1) Unity の限定 run（§5）の XML の test の出力に、§5 の台本と生成した台本の全部について、§2.3 の比べる組の全部と、§2.3 の観測の種類の全部の答えの行（`K1B <台本> <組> <種類> MATCH`、`K1B <台本> <組> <種類> MISMATCH step=<歩の番号> left=<…> right=<…>`、または `K1B <台本> <組> <種類> UNVERIFIED reached=<左の届いた歩>/<右の届いた歩>`）と、台本ごとの `K1B-COST <台本> frames=<数> ms=<所要>` の行と、変種の表の行ごとの `K1B-ROW <行> scripts=<数>`（`today` の変種がその行の規則を使い、両方が到達点に届いた台本の数）の行が在る。(2) 限定 run の今回の invocation の `step.json` が `status=passed`・`exitCode=0`、XML が 1 件以上・failed 0 | E1・E2・E3 | 台本の歩を黙って飛ばす、組か種類を 1 つ比べ忘れる、静まらない（`UNSETTLED`）、の各経路で行が欠けるか、test が失敗する |
| AC-4 | 同じ run で、自己検査の行が全部 `K1B-SELF <id> PASS` である: (1) 決定性: 台本の全部を Director の adapter で 2 回流し、観測が全部同じ。(2) frame の待ち: 台本の全部を、静まりの判定の `Q` を 12 にして流し、観測が (1) と同じ。(3) 見逃さない: §5 の観測の種類ごとに、Director の観測の写しに 1 つ違いを入れて比べた時、比べる関数が、その種類で、入れた歩の `MISMATCH` を出す。(4) 違いを作らない: 台本の全部で、既定の中核どうし・Director どうし（(1) の 2 回）の生の写しと打ち切りの位置（`Unissuable` の歩）が同じで、到達点に届いた自己比較は全部の種類で `MATCH`、両方が届かなかった自己比較は `UNVERIFIED`。(5) 写しの正しさ（golden）: §5 の golden の表の台本で、Director の adapter が出した観測の列が、表の期待の列（既存の Director の test の言明から起こした物）と一致する。観測の種類ごとに 1 本以上。(6) 未到達: 両方の系が同じ歩で出せなくなり、到達点に届かない写しの組を比べた時、比べる関数が `MATCH` でなく `UNVERIFIED` を出す（`K1B-SELF unverified`）。(7) 名付け: 台本 `scopeless_generation_then_next` で、Director の `A#0` の factory の呼び出しが 0 回、`A#1` が生成される（`K1B-SELF naming`）。(8) drain の待つ相手: 台本 `parent_remove_siblings_one_active` を `today` の変種だけで流し、`Remove(P)` の後、E の実体のロードを保持している間は D の `LogicExit` が始まらず、E を Active まで進めた後に D の `LogicExit` が始まる（`K1B-SELF drain_waits_for_subtree`。根拠 `SceneDirector.TreeClosure.cs:541-587`） | I3 | frame の待ちが短い、run ごとに変わる、比べる関数が種類を落とす・正規化が強すぎる、adapter が観測の値を潰す（終わりの理由を 1 値にする等）、の各経路で (1)〜(5) のどれかが `FAIL` になる |
| AC-5 | (1) §5 の誤った実装の patch の各々を head に当て、名指しの検査（Unity の限定 run の自己検査・答えの行か、.NET の `--only`）が `FAIL` になる。(2) AC-3 の run で、D2 で切った Δ の変種の表の行（§2.3 の行の記号。`Δ1.i` 等）ごとに、`today` の変種がその行の規則を使い、両方が到達点に届いた台本の少なくとも 1 本で、`delta-<Δ>` の組がどれかの種類の `MISMATCH` になる（`K1B-ROW <行> EFFECTIVE <台本>` の行）。行の規則を使っても観測が変わりえないと B が判断した行は、§6 に理由と規則の行を書き、判定 C が AC-10 と同じ読みで確かめる | I3・I4 | 切替が効かない、行の一部だけが効く、比べる道具や adapter の誤り、を検査が見逃すと名指しが赤にならない |
| AC-6 | 判定 C の担当が、AC-3 の run の行から §2.4 の答えの表を作り、`today` の組の `MISMATCH`（台本と種類の組）の全部を、§2.4 の原因のどれかに分け、根拠（Director の code の行、`05-scene.md` の契約の行、中核の規則、変種の表の行、adapter の code の行のどれか）を付ける。分けられない物は「分からない」と理由を書く | E5 | 違いを分けずに記録するだけ、根拠の無い分類は、表の行が欠けるか根拠の欄が空になる |
| AC-7 | 判定 C の担当が code を読み、(1) 中核の切替が §2.3 の変種の表の行のとおりの規則を変え、表に無い規則を変えていない、(2) 切替のどれを入れても、閉じる規則が R7 の 2 つのまま、片付けを始める箇所が 1 つのまま、子の種類か定義の順を条件にする分岐が表の外に無い（K1a の AC-7 と同じ読み。変種の表の行が読む群・締切・受理の時の親の状態は表の行として数える）、(3) Director の adapter が §2.3 の段の対応の表と写しの表のとおりに握って写し、表に無い Director の内部（`internal` の member、印、辞書）を読まない、を確かめる | I4・I3 | 変種が規則の組を変えて書かれる、adapter が Director の内部の印で答えを作る、の各経路で (1)〜(3) のどれかに反する |
| AC-8 | 判定 C の担当が、`KernelComparison/Core/` の台本の file を §5 の台本の表と、写した 36 件の期待を K1a の §5 の表の期待の文と、1 件ずつ照合し、定義・歩・腕・到達点・Δ の印・期待（期待の文の全部の項）が一致する事を確かめる。生成した台本は照合せず、AC-2 の (4) で結ぶ | E3・I3 の (g) | 台本を表と違う形で書く、歩を省く、写した期待を弱める、の経路で表と食い違う |
| AC-9 | PR の implementation head で、CI の `dotnet-offline-tests (SceneKernelOfflineTests)` の job が成功する | AC-2 の CI の側 | 所要が job の上限（30 分）を超えると落ちる |
| AC-10 | D2 で切らなかった Δ が在る時、判定 C の担当が、B が §6 に書いた理由が D2 の (a)〜(c) のどれに当たるかを、§2.3 の規則と中核の code の行で確かめる。当たらない（切れる）と判断したら NO-GO | §2.5 の D2 | 本当は切れる Δ を「切れない」と記録すると、その Δ の答えが失われる |

AC-2・AC-3（と AC-4・AC-5 の (2)）の run は、それぞれ 1 回で取る。読み違えやすい所:

- AC-3 の `MISMATCH` は不合格ではない。答えである。AC-3 が求めるのは、全部の台本・組・種類に答えの行が在る事だけである。
- AC-1 の (6) の合格は、base と head の 96 件の行の数が全部一致する事。所要の違いは見ない。不合格は 1 件でも `states=` が違う事。
- AC-5 の (2) は、その Δ だけが違う 2 つの変種の比較で数える。`today` と `default` の違いでは数えない。`UNVERIFIED` の台本は数えない。
- `K1B-ROW <行> scripts=0` の行は、答えの表で `MATCH` でなく「比べていない」と書く。AC-5 の (2) を満たさない限り GO にならないので、B はその行を使う台本を足す。

### 2.3 比べる道具と変種の作り（B が実装する正）

**置き場所。** 系に依らない部分（台本、観測と比べる関数、台本の全部、中核の adapter）は `Tests/Scene/KernelComparison/Core/` に置き、Unity・UniTask・NUnit に依らない（`SceneState` と中核だけに依る）。Unity の `OneStarMaker.Tests` に含まれ、同じ source を `tools/SceneKernelOfflineTests/` が link する。Director の adapter と NUnit の test は `KernelComparison/` の直下に置く。K1a の契約の例を写した期待は .NET の側で既定の中核に当てる（AC-2 の (3)）。Unity の側は、同じ source で中核と Director を流して比べる。

**台本（`ComparisonScript`）。** 系に依らない入力の列で、1 歩ずつ次のどれかである。

| 歩 | 意味 | 中核の adapter | Director の adapter |
|---|---|---|---|
| `Add(n)` | 名前だけの要求 | `SceneKernel.Add` | `IScenes.Add(n, ct)`（ct は要求ごとの source） |
| `AddChild(L, n)` | 個体 L を親に指す要求 | `SceneKernel.AddChild` | `IScenes.AddChild(L の個体, n, ct)` |
| `Remove(L)` | 個体を外す | `SceneKernel.Remove` | `IScenes.Remove(L の個体)` |
| `Withdraw(L, k)` | L の未決着の要求の k 件目（受理の順、0 から）を取り下げる | `SceneKernel.Withdraw` | その要求の ct の source を取り消す |
| `Complete(L, stage, result)` | 始まっている段を、結果（成功・失敗・取消・解放の失敗）で終える | `SceneKernel.Complete` | その段を握っている gate を、結果に当たる形で終える（段の対応の表） |
| `Flow` | 始まっている段を 1 つずつ成功で終え、終えるたびに静まりを待ち、始まっている段が無くなるまで続ける。終える段は、個体の名付けの順（名前の定義の順、世代）で最初の個体の、段の enum の順で最初の段 | 同じ | 同じ |
| `Arm(trigger, action)` | 次に trigger（個体 L の段 S の開始、L の `SceneState` の通知 s、L の `Added`、L の Ready の到達（中核は `InstanceReady`、Director は `ISceneInstance` の Ready））が起きた時、その中で同期に action を行う。action は `Remove(L')`・`Add(n)`・`Dispose`・「その段を同期に終える（結果つき）」・「`Remove(L')` を出し、その結果が決着するまでその段を終えない」（await の地図） | port の受け手・`StartStage` の中で呼ぶ | hook・通知の購読の中で呼ぶ |
| `Dispose` | 閉鎖 | `SceneKernel.Dispose` | `SceneDirector.Dispose` |

- 歩は前の歩の後の **静まり** の後に出す。片方の系で歩を出せない時（`Complete` の段が始まっていない、`Remove` の個体が居ない）は、その系の観測に `Unissuable(歩)` を記録し、その台本の残りの歩をその系で出さない。`Unissuable` も観測（種類「台本」）である。
- **到達点:** 台本ごとに、問いに答えたと言える歩（その歩を両方の系で出し、静まった所）を宣言する（§5 の台本の表の「到達点」）。比べる組ごとに、その組の両方の系が到達点の前で `Unissuable` になった時、その組の全部の種類の答えを `UNVERIFIED` にし（別の組の答えには影響しない。例: Director と `default` が届かなくても、届いた `today` 対 `delta-<Δ>` の答えは残る）、golden・`K1B-ROW` の本数と `EFFECTIVE` の証拠に数えない。片方だけが届かない時は、`script` の種類の `MISMATCH`（有用な差）として残す。
- **静まり（Director）:** 歩の後、`UniTask.Yield(PlayerLoopTiming.Update)` で 1 frame ずつ進め、観測の写しが続けて `Q` frame 変わらなかったら静まったとする。`Q` は引数で、既定は 3。600 frame で静まらなければ、その台本は `UNSETTLED`（道具の不成立で、test を失敗にする）。中核の静まりは、API の呼び出しが戻った時点である。
- **止まった:** 静まった時に、始まっている段が無く（`Arm` の「決着するまで終えない」で握った段を除く）、未決着の要求か Remove が在る。await の地図の台本は、これを観測（種類「台本」）に記録する。
- **個体の名付け:** 名前と世代（`A#0`、`A#1`。K1a と同じく 0 から）。世代は、その名前の個体を受理した順に数える。中核は `InstanceCreated` の効果の順。Director は `ISceneInstance.Sequence`（受理の順に単調に増える。`ISceneInstance.cs:28`）の順で、個体は `SceneRequest.Instance`、`SceneEvent.Instance`、`ISceneInstance.Parent` の鎖で見つける。`SceneBase` は `Self`（scope を作った後に結ばれる）で個体に結ぶ。scope を作らずに終わる世代も、`Sequence` で数えるのでずれない。`Instance` が null の通知（`SceneDirector.cs:517`）が来たら、黙って捨てず、道具の不成立にする。
- **観測の種類（`ComparisonTrace`）。** 歩ごとの静まりの時点の写しの列で、種類ごとに別の列として比べ、種類ごとに最初の違いを返す（1 つの種類の違いが他の種類の答えを隠さないため）。

  | 種類 | 中身 | 中核 | Director |
  |---|---|---|---|
  | `stage` | 個体ごとの段の開始の列 | `StageStarted` | 段の対応の表の所で握った時 |
  | `cancel` | 個体ごとの取消の依頼 | `CancelRequested` | PreLoad の ct の取消の callback |
  | `transition` | 個体ごとの実際の `SceneState` の遷移の列 | `StateChanged` | `SceneBase.Lifecycle.State` を、hook・gate・通知の各時点と静まりの時点で読み、変化を記録 |
  | `notice` | 個体ごとの `SceneState` の通知の列。各要素は（通知の値、通知を受けた時のその場の状態） | `StateChanged`（通知と遷移が同じ物。その場の状態は port が効果を受けた時の個体の状態） | `SceneEvent` の `StateChanged`。その場の状態は、通知の callback の入口で読む `SceneBase.Lifecycle.State` |
  | `lifecycle` | 個体ごとの scope の生成、`Added`、Ready、終わりの理由（写しの表） | `ScopeCreated`・`Added`・`InstanceReady`・`InstanceEnded` | factory の生成、`SceneEvent.Added`、`ISceneInstance` の Ready の到達、Ended の `SceneEnd` |
  | `pending` | 始まっていて終わっていない段の集合 | port の処理待ち | 握った gate |
  | `outcome` | 要求の結果、Remove の結果、Add の拒否の有無 | 写しの表 | 写しの表 |
  | `quarantine` | 名前ごとの隔離 | `NameQuarantined` | 拒否の理由 `ReleaseFailed`、終わりの理由 `ReleaseFailed` |
  | `script` | `Unissuable`、止まった | adapter | adapter |

  - 別の個体の事象どうしの前後は比べない（K1a の C1 と同じ）。個体どうしの順は、歩ごとの写し（`pending`）で比べる。同じ個体の、同じ歩の中の通知と遷移の前後は、`notice` の要素のその場の状態で比べる（全部の個体の全順序は比べない）。
  - log（片付けの例外の記録、閉じた後の hook の例外の記録）は観測に入れない。Unity の test は、想定外の error log で失敗するので、`LogAssert.ignoreFailingMessages` を test の中で真にし、TearDown で元の値へ戻す（前例: `Tests/Editor/ContentUnits/ContentUnitRun.cs:110-132`）。比べない事を README と答えの表に書く。
- **写しの表（両方の系の値を、比べる語彙へ）:**

  | 比べる語彙 | 中核 | Director |
  |---|---|---|
  | 要求: `Ready` | `Ready` | `SceneRequestStatus.Ready` |
  | 要求: `Withdrawn` | `Withdrawn` | `Withdrawn` |
  | 要求: `NotReady(<理由>)` | `NotReady` と `KernelCloseReason`（`Removed`・`ParentClosed`・`Withdrawn`・`Failed`） | `NotReady` と終わりの理由（`Removed`・`ParentRemoved` → `ParentClosed`・`Withdrawn`・`Failed`） |
  | 要求: `Disposed` | `Disposed` | `NotReady` で終わりの理由が `DirectorClosed`、または `Rejected(DirectorClosed)` |
  | 要求の解放の失敗の印 | `ReleaseFailed` の bool | `CleanupFailure` が null でない |
  | Add の拒否 | 受理されない（理由は持たない） | `Rejected`（理由は比べない。中核に理由が無いため。理由は Director の側だけ記録する） |
  | 終わり | `KernelEndReason` | `SceneEndReason`（`ParentRemoved` → `ParentClosed`、`DirectorClosed` → `Disposed`、他は同名） |
  | Remove の結果 | 終わりの理由と部分木の解放の失敗 | `SceneEnd` の理由と、解放の失敗の例外（`SceneReleaseFailedException`）の有無 |

- **段の対応（Director の adapter が握る所）:**

  | 中核の段 | Director で握る所 | 結果の入れ方 |
  |---|---|---|
  | `PreLoad` | `OnPreLoadedImpl`（新しい `SceneBase` の派生） | 成功: 戻る。失敗: 例外。取消: ct の取消を見て `OperationCanceledException` |
  | `PhysicalLoad` | `TestableSceneDirector.SceneLoadGates`。名前ごとの gate なので、その名前の `StateChanged(Loading)` の通知（`SceneDirector.Loading.cs:1497`）の中で、その世代の gate に張り替える | 成功: gate の完了。失敗: gate の例外 |
  | `Logic` | `OnInitialize`（新しい派生）→ `OnLoadedImpl` | 中核の `Interrupted` に当たる観測は「`OnInitialize` の後に `OnLoadedImpl` が始まらなかった」（`stage` の列に `Logic` の開始が在り、`OnLoaded` が無い） |
  | `ViewIn` / `ViewOut` | `RootObjectsFactory` が返す、新しい `UIView` の派生の `ViewIn(ct)` / `ViewOut()`（UI を付ける台本だけ） | 成功: 戻る。失敗: 例外 |
  | `Stabled` | `OnStabledImpl` | 同上 |
  | `LogicExit` | `OnPreUnLoadedImpl` | 同上 |
  | `PhysicalUnload` | `TestableSceneDirector.UnitySceneUnloadAction` | 解放の失敗: 例外 |
  | `PreLoadExit` | `OnAfterUnLoadedImpl` | 同上 |
  | `ScopeRelease` | `IAssetManagement.ReleaseScene`（test の包みが本物の `AssetManagement` へ渡す前に握る）→ `Dispose(bool)` | 解放の失敗: 包みが投げる |

- **段ではない物（両方の系で同じに扱い、README に書く）:**
  - UI を付けない台本の `ViewIn` / `ViewOut`: Director は UIView が無ければ ViewIn を呼ばず（`SceneDirector.Loading.cs:1564-1567`）、`RemoveUIView` は何もしない（`UICommon.cs:210-214`）。中核の adapter はこの 2 段を開始の中で同期に成功させ、`stage`・`pending` に記録しない。
  - `ScopeRelease`: Director では同期の呼び出し（`SceneDirector.Unloading.cs:488,709`）。両方の系で開始の中で同期に終える（既定は成功。`Arm(ScopeRelease の開始, 解放の失敗)` が在れば解放の失敗）。`stage` には記録し、`pending` には入らない。台本の `Complete` の対象にしない。
  - 実体をロードしていない世代への Director の unload の呼び出し（取消の掃除と生成の失敗の回収は、実体が無くても `PerformUnitySceneUnload` を呼ぶ。`SceneDirector.Unloading.cs:686-690`、`SceneDirector.FailedLoadCleanup.cs:161,222`）: Director の adapter はその世代の `PhysicalLoad` が始まっていない時、unload を gate で握らずにその場で完了させ、`stage` に `PhysicalUnload(空)` と記録する。中核にこの段は無いので、`stage` の違いとして答えに出る（隠さない）。
- **比べる組:**
  - `today`: 全部を外した変種 対 Director（主の比較）
  - `default`: 既定の中核（K1a） 対 Director（記録だけ）
  - `delta-<Δ>`（D2 で切った Δ ごと）: `today` に、その Δ だけを入れた変種 対 `today`（Δ ごとの影響）。Δ4 を入れた `today` は、Δ1 を外したまま Δ4 の guard だけを入れた物で、締切の後・Ready の前で需要が 0 の個体への合流を認めず、次の世代を作る
- **台本の生成（`Core/GeneratedCases.cs`）:** 手で書いた台本は、変種の表と同じ読み（Director の code）から書くので、表が落とした分岐は台本にも無い。これを機械で補う。.NET の program は、`today` の変種で再入の無い 4 シナリオ（`single_plain`・`ondemand_exit_plain`・`required_plain`・`chain_plain`）を探索し、遷移の種類（入力の種類、相手の段、その遷移で使った変種の表の行の記号）ごとに、K1a の explorer の入力の列（`KernelExplorer.Replay` の列）で最短の物を 1 本選び、§2.3 の歩の語彙に写して `Core/GeneratedCases.cs` に書き出す（同じ種類の中では、列の長さ、次に入力の列の辞書順で選ぶ）。選ぶのは、§2.3 の歩の語彙に写せる候補だけである。同期の段（`ScopeRelease`、UI を付けない台本の `ViewIn`・`ViewOut`）は比べる側で開始の中で同期に終わり `Complete` を持たないので、探索の列のその段の `Complete` は、開始とその `Complete` の間に別の入力が無い時だけ削って写し、解放の失敗・失敗はその段の開始の前の `Arm`（同期に終える、結果つき）に写せる時だけ採る。写せない候補しか無い種類は、答えの表に「比べていない（同期の段の間に入力が挟まる）」と理由を付けて書く。到達点は最後の歩である。写した台本は、.NET の行 `gen-reach` が `today` の中核の adapter で再生し、狙った遷移と行の記号まで実際に届く事を確かめる（届かなければ `FAIL`）。file は commit し、.NET の行 `gen-sync` が、今の探索から作り直した物と byte で一致する事を確かめる。本数の上限は D1 で決める（§2.5）。上限で落とした種類は答えの表に「比べていない」と書く
- **行の記号（`K1B-ROW`）:** 変種は、下の表の行の規則を使った時に、その行の記号（`Δ1.i`、`Δ1.ii`、`Δ1.a`、`Δ1.b`、`Δ1.c`、`Δ1.d`、`Δ4`、`Δ5`、`Δ6.a`、`Δ6.b`、`Δ6.c`、`Δ6.d`、`Δ7.i`、`Δ7.iii`）を、生成引数で渡された記録の受け手へ書く。受け手の既定は無し（何もしない）で、規則の判定には使わない
- **中核の adapter の作り:** port は `StartStage` を受けたら段を処理待ちにし、台本の `Complete` で `SceneKernel.Complete` を呼ぶ。`StartStage` の中で `Complete` を呼ぶのは、`Arm` の「同期に終える」と、上の「段ではない物」だけである。`Logic` の段は、`Initialize` に当たる時点（`Arm` の trigger の点）の後に `IsClosed` を問い、閉じていれば `Interrupted` で返す（K1a §2.3）。

**変種（`KernelContractVariant`）。** `SceneKernel` の `internal` の生成引数（既定は全部入り = K1a と同じ）。Δ ごとに 1 つの bool で、外した時の規則は次の表の行だけである。「群」は、個体とその `NecessaryAlways` の子孫の集まりで、根は親の無い個体か `NecessaryAlways` の子でない個体。「締切を越えた」は、群の根が `PhysicalLoad` を始めた事である〔事実: `05-scene.md:797`〕。「Active」は今の Director の `IsActive`（`Initializing` か `Stable`。論理の段の成功の後）である〔事実: `SceneDirector.TreeClosure.cs:577`、`SceneDirector.cs:504-509`〕。

| Δ | 外した時の規則（今の契約） | 根拠 | 書き方の決まり |
|---|---|---|---|
| Δ1（保留） | Ready の前の個体への Remove は、(i)〔`Δ1.i`〕締切の前で群の根なら、今の中核のまま閉じる（取消の掃除）。(ii)〔`Δ1.ii`〕それ以外（締切を越えた、または群の根でない `NecessaryAlways` の子）なら、遅らせた Remove の事実として受理し、Ready の後に効かせる。遅らせた時点で、(a)〔`Δ1.a`〕その個体への合流と、その個体を親にする受理を拒み、(b)〔`Δ1.b`〕その個体の子孫のうち `NecessaryAlways` で繋がらない物（段を持った子孫を含む）を「親が閉じた」で閉じる。(c)〔`Δ1.c`〕`NecessaryAlways` の子への Remove は、親が Ready に達するか終わるまで遅らせる（K1a のまま）。(d)〔`Δ1.d`〕締切を越えた群の、Ready の前の個体は、需要が 0 になっても閉じない。Ready を固定する歩で需要（K1a の `KernelRequests.HasDemand`。需要の在る子孫を数える）を数え、0 なら「取り下げ」で閉じる | `05-scene.md:791,797,809`、`SceneDirector.Instances.cs:771-786,1302-1313`、`SceneDemandPolicy.cs:97-112`、`SceneDirector.TreeClosure.cs:301-313` | (a) は K1a の受理の拒否（「祖先が Remove を遅らせている」）と合流の条件のまま。(b) は API の時点の閉じ（K1a の R7 の「外からの Remove による閉じ」と同じ手順で、組は閉じる子孫）として書く。Ready の後の閉じは R7 の閉じる規則「遅らせた Remove が効く」で行う。(d) は事実を立てない。需要は要求から数える量で、Director の予約の印（`Reserved`）は需要の写しである（受理・取り下げ・決着のたびに評価し直し、使うのは Ready を固定する時の 1 回。`SceneDirector.Instances.cs:348,508,1036,1127`）。**(b) を API の時点の閉じとして書けず、閉じる規則か pump に新しい契機が要るなら、Δ1 は D2 の対象である** |
| Δ4（求め直しの救済） | 〔`Δ4`〕締切の後・Ready の前で需要が 0 の個体への合流（同じ名前の求め直しと、子孫の名前だけの `Add` で祖先の閉包に足される物）を、普通の合流として認める。外すと（K1a の既定）、その合流を認めず、次の世代を作る | `05-scene.md:797`、`SceneDirector.Instances.cs:303-308,347` | 外した側は事実も取り消しも要らない（Δ1 の (d) の需要の数えに合流が入るだけ）。入れた側は合流の条件の guard の行 1 つである |
| Δ5（drain） | 〔`Δ5`〕閉じた個体の部分木に、締切を越えた群に居て Active の前の個体が在れば、部分木のその個体を閉じずに前進させ、**部分木のロード中の個体が全部 Active か終わりになった時に**、Active の個体を「親が閉じた」で閉じる。締切の前の群の個体は今の中核のまま閉じる | `05-scene.md:828`、`SceneDirector.TreeClosure.cs:540-597` | 閉じる時点は個体ごとでなく部分木の全部の待ちの後である（兄弟の片方が Active でも、もう片方のロード中は閉じない）。その時点の閉じは R7 の閉じる規則「遅らせた Remove が効く」と同じ規則（遅らせた閉じが効く）で行う。**部分木の全部を待つ条件を、閉じる規則の条件か pump の既存の契機で書けないなら、Δ5 は D2 の対象である** |
| Δ6（親を指した要求の子の開始） | 親の個体を指した要求は、(a)〔`Δ6.a`〕受理の時に親が Active なら子を今の中核のとおり始め、(b)〔`Δ6.b`〕そうでなければ子は親の Ready の後（`OnStabled` が戻った後）に枠を取る。(c)〔`Δ6.c`〕待っている間に親の部分木が閉じたら、子は「親が閉じた」で閉じる。(d)〔`Δ6.d`〕名前だけの `Add` で、親の名前の最新が、旧い世代の通過を待つ未登録の次の世代 P' の時、要求はその P' を指した要求として (b) と同じに待つ（子の生成は P' の `OnStabled` の後） | `SceneDirector.Loading.cs:665-671,918-928`、`SceneDirector.Instances.cs:295-299,401-404,418-422` | 受理の時の親の状態は、受理の時に個体へ書く事実（受理の後に変えない）。(d) の時、最新が閉じていれば受理しない（`ParentLeaving`。K1a の拒否のまま） |
| Δ7（自動生成の祖先と、ロード中の祖先の子） | 名前だけの `Add` で、(i)〔`Δ7.i`〕祖先を作った時、要求の子は、祖先が PreLoad を終えた時点で枠を取り、祖先の実体のロードは、その子の PreLoad の後に始まる（定義の持ち物の子と同じ待ち）。(iii)〔`Δ7.iii`〕既に在るロード中（Active の前）の生きた祖先に合流した時、子は祖先の PreLoad の完了を待ち（済みなら待たない）、PreLoad を始める。祖先の実体のロードは子を待たない（既に始まっていれば、そのまま進む） | `SceneFailureReclaimTests.cs:270-291`、`SceneDirector.Instances.cs:300-308`、`SceneDirector.Loading.cs:691-716,1121-1145` | (i) と (iii) の区別は、受理の時に子へ書く事実。旧い (ii)（親の名前の次の世代に結ぶ）は Δ6 の (d) に移した（Director は親を指した要求と同じ待ちで扱う） |

- 遅らせた Remove・遅らせた閉じ（Δ1・Δ5）は閉じる規則を増やさず、K1a の「遅らせた Remove が効く」と同じ規則で効かせる。閉じる規則を 3 つ目に増やさない（K1a の判断点の (a)）。
- 表の各行は、群・締切・受理の時の事実を読む表の行で、子の種類と定義の順で分ける表の外の分岐にしない（AC-7 の (2)）。
- 表の規則で今の契約を写せない事が分かった Δ は、§2.5 の D2 のとおりに扱う。

### 2.4 答えの表と、ここでは答えない問い・判定

**答えの表（判定 C が作る。AC-6）。** 台本ごとに、組と種類ごとの答え（`MATCH` / `MISMATCH` と最初の違い）、Director の 1 本の所要（frame と ms）。`today` の `MISMATCH` には、次の原因のどれかと根拠を付ける。

1. **変種の表が今の契約を写し損ねた**（表の行の規則そのものが、今の Director と違う）。→ K2 の A0 の入力。
2. **変種の実装が表の行と違う**。→ B へ戻す（AC-7 の (1) の違反）。
3. **中核の規則（Δ の外）が今の契約と違う**（例: ViewIn の失敗の後の ViewOut、実体の無い世代への unload）。→ 新しい Δ の候補として K2 の A0 へ。K1a の規則の組の誤りなら、その旨。
4. **今の Director の欠陥**（`05-scene.md` の契約か `SceneState` の許可表に反する観測）。→ program の SS-5 の後続の入力。
5. **道具の誤り**。→ B へ戻す（I3 の違反）。
6. 分けられない時は「分からない」（理由）。

併せて、`delta-<Δ>` の組の違いを Δ ごとの影響として書き、`SceneState` の通知と実際の遷移の違い（`transition` と `notice` の列の差と、`notice` のその場の状態）を Director の台本ごとに書く（program の SS-5 の 4 の「`SceneState` の通知の順」）。さらに次を書く。

- 変種の表の行ごとの `K1B-ROW` の本数。0 本の行と、生成の上限で落とした種類は「比べていない」。
- `UNVERIFIED` の台本の一覧（`MATCH` に数えない）。
- await の地図の 15 本の行を別の表にし、今の Director が K1a の中核と同じ 8 本で止まるか（`script` の種類の「止まった」）を書く。§2.6 の U1 を決める時の入力である。
- 判定 C の助け: `today` が `MISMATCH` で `default` が `MATCH` の（台本、種類）は、Director が Δ を入れた側と同じ振る舞いをしている所で、原因は 1 か 2 に絞れる。この印を答えの行から機械で出し、表の列にする（分類そのものは判定 C が根拠を付けて行う）。

- ここでは答えない問いと所有する後続:
  - Δ の採否、K2 を今の契約のまま配線するか → K2 の A0（owner）
  - 今の Director の完了の順の総当たり → K2 の A0（このスライスの 1 本の所要で判断）
  - 原因 4（Director の欠陥）の修正 → program の SS-5 の後続の入力に書き、所有するスライスは K2 の A0 で決める
  - Unity の上の実の I/O、VfxSystem、Update の gate、pump の走査の費用 → K2 の A0
  - 戻らない段からの出口 → K2 の前の規則の組の改訂（§2.6 の U1。owner の決定）
  - 名前つきと `grid` の外の形の上の変種、一様な入れ子の順、遅らせた解放、隔離の解除 → K3・K4（外の形の上の変種は K2 の A0 が要ると決めたら）
  - K1a の契約の例が 2 箇所（`tools/SceneKernelOfflineTests/KernelContractCases.cs` と `Core/` の写し）に在る事の解消 → K2（配線の後に、写しを正にして K1a の側を消すか決める）。それまでは AC-2 の (3) と AC-8 が 2 つを結ぶ
  - 変種の切替の撤去 → K2（採った Δ が決まったら、外した切替を消す）
- 判定定義（patch の名指しが複数の時は全部が `FAIL` である事を求める）:
  - **GO:** AC-1〜AC-10 の全部が満たされる。`MISMATCH` の数は GO に影響しない。
  - **NO-GO:** どれか 1 つでも満たされない。差し戻して直す。

### 2.5 判断点と停止規則

- **D1（Phase B の中。比べる道具の判断点）:** B は、`Core/`、中核の adapter（既定の中核だけ）、Director の adapter を先に作り、台本 `single_lifecycle`・`child_end_restarts_parent`・`required_child_failure_fails_parent` の 3 本で AC-4 の (1)(2)(5) を流し、`default` の組の種類ごとの最初の違いを出して止まる。次のどれかなら、変種へ進まずに Phase A へ戻す: (a) 決定性か frame の待ちの自己検査が通らず、原因が Director の側（`Time`・辞書の順・GC 等）に在る、(b) §2.3 の段の対応の表のどれかを、Director の code か既存の double を変えずに握れない、(c) 1 本の所要が 60 秒を超える、(d) `default` の最初の違いに、§2.3 の「段ではない物」に無い、道具の仕組みから全部の台本で必ず出る違い（台本の中身に依らない違い）が在る。戻した時の答えは「比べられない（どの継ぎ目か）」か、(d) なら比べ方の改訂である。(a)〜(d) に当たらなければ、(e) 生成する台本の本数の上限を、3 本の 1 本の所要の最大 `t` 秒から `floor(1200 / t)`（Unity の限定 run の、生成した台本の分を 20 分に収める）と決め、生成の種類がこれを超えたら、§2.3 の選び方の順で先の物を取り、残りを「比べていない」とする。B は D1 の結果（3 本の種類ごとの最初の違い、所要、上限）を §6 に記録する。
- **D2（Phase B の中。変種の判断点）:** B は変種を Δ ごとに書き（Δ6 → Δ7 → Δ1 → Δ4 → Δ5）、各 Δ で、§2.3 の変種の表の「書き方の決まり」を守ったまま、K1a の判断点の 3 つ（(a) 閉じる規則を 3 つ目以上に増やす、(b) 子の種類か定義の順ごとの分岐を閉じる規則か pump に足す、(c) 片付けを始める箇所を 2 つ以上にする）か、表の太字の条件（R1 を変える等）のどれかが要ると分かったら、その Δ の切替を作らない。§6 に、当たった条件と、そう判断した規則と code の行を書く（判定 C が AC-10 で確かめる）。作らなかった Δ は答えの表に「今の形で切れない」と理由を書き、`today` はその Δ を入れたままの変種にして、行の id に書く（例: `today-keeping-Δ5`）。その Δ の `delta-<Δ>` の組、AC-5 の (2) の行、§5 の該当の patch は無しにする。これは答えで、Phase A へは戻さない。全部の Δ を切れなかった時は、`today` の組は無しで、答えはその事である。
- 探索の所要（AC-2）が 900 秒を超えたら、または CI の job が所要で落ちたら、B は予算を減らさずに止め、所要の内訳を記録して Phase A へ戻す。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: 1 件。
  - **E1（承認者 owner（root）、2026-12-21T16:17:18Z、進行役の session の chat。「job を分割する方で承認する、進めて」）:** AC-9 の job `dotnet-offline-tests (SceneKernelOfflineTests)` を、CI の workflow（`.github/workflows/offline-checks.yml`）で 2 つ以上の job に分ける形に読み替える。AC-9 は「PR の implementation head で、分けた job の全部が成功する」と読む。
  - 変えない物: 探索の予算、シナリオ、検査の集合と中身、各 job の上限（30 分）。全部の検査は、分けた job のどれか 1 つでちょうど 1 回流れる。AC-2（引数なしの run の全件・900 秒）は変えない。
  - 理由: 判定 C の J1（§7.3、§6.7）。同じ code の 3 回の job のうち 2 回が、全部の検査で一様に約 1.86 倍遅い runner に当たって 30 分を越えた。原因は runner の速さのばらつきで、code ではない。成功した job の検査の和は約 1,100 秒で、K1a の `explore`（562 秒）と K1b の `explore-today`（532 秒）がほぼ半分ずつ。分ければ、遅い runner でも各 job は約 20 分に収まる見込みである。
  - 扱い: Phase A へは戻さない（§2.5 の J1 の戻りを、この承認で置き換える）。分け方（引数の形、job の名前、どこで切るか）は B が決めて §6 に書く。
  - この承認から導かれる読み（B が記録。承認の内容が workflow の file を名指すため）: AC-1 の (1) の差分の file の一覧に、`.github/workflows/offline-checks.yml` が加わる。他の条件は変えない（分けた結果は §6.8）。
- 決定記録: なし

### 2.6 本文へ転記した実装制約と、owner の決定

- 中核の型は全部 `internal`、名前空間は `OneStarMaker.Runtime.SceneSystem.Kernel`、中核は 1 つの thread、時刻・乱数・環境変数を読まない、C# 9、`Nullable` enable、.NET Standard 2.1 の範囲（K1a §2.5 と同じ）。
- 比べる道具は `OneStarMaker.Tests` の assembly（既存の asmdef）の `Tests/Scene/KernelComparison/` に置く。名前空間は `OneStarMaker.Tests.SceneSystem.KernelComparison`。`Core/` の source は .NET でも compile できる形（C# 9、`netstandard2.1` の範囲、`#if` なし）。新しい asmdef を作らない。
- Unity の test で `Task.Delay` / `Thread.Sleep` を使わない。静まりは frame の進行と観測の写しの比較で決める。
- 新しい `.cs` は先頭に `#nullable enable`。`record` を使わない。破棄されうる `UnityEngine.Object`（新しい `UIView` の派生、GameObject）は `== null` / `!= null` で判定し、test の TearDown で `DestroyImmediate` する。
- `LogAssert.ignoreFailingMessages` は test の中だけで変え、TearDown で元へ戻す。
- **owner の決定（2026-12-21。推奨のとおり）:**

| # | 決めた事 | 決定 | 理由 | 認めなかった時 |
|---|---|---|---|---|
| U1（決定済み） | 戻らない段からの出口（「段を見限った」を外から 1 回書く事実にし、待ち手の決着と名前の隔離だけを前へ出す。走っている hook の完了は待ち続け、戻れば残りの出口を普通に走らせ、祖先は走っている hook を越えて片付けない。PR #315 のコメント 7899386324 の形。7885888791 の §2 の旧い形は同コメントで取り下げられた）を、このスライスで扱うか | 扱わない。K2 の前の規則の組の改訂で決める（owner が推奨を採った） | 中核の規則の組を変える判断で、hook が戻らない時に待ち手・名前をどこまで先に決着させるかという保証の変更である。このスライスは今の Director との突き合わせで、今の Director には同じ出口が無い（Director の閉鎖だけ）ので比べる相手が無い。配線の前に入れれば片付けの出口は 2 本にならないので、K2 の前で間に合う。K2 の前の改訂への入力: (1) 「待ち手の決着・名前の隔離」と「遅れて戻る hook の完了・通常の片付け」を別の問いとして書く（待ち手を決着させても、走っている hook が触る祖先の資源を破棄してよい根拠にはならない）。(2) 循環待ち、遅延復帰、永久未復帰の 3 つで、待ち手の残数と資源の残存を別々に K1a の探索器で検査する。(3) 7899386324 の Python の model の結果は C# の合格の根拠に含めない。(4) このスライスの答えの表の await の地図の 15 行（§2.4。今の Director が同じ 8 本で止まるか） | このスライスで扱うなら、中核に事実の席を足し、K1a の検査の行列で確かめる作業が加わる |

## 3. 責務マップ

行数は予想。既存の file の変更は `Kernel/` の 4 file と `tools/SceneKernelOfflineTests/` の file だけである。

**中核（`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/`。製品から呼ばない）**

| file | 責務 | 変える理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|
| `KernelContractVariant.cs`（新） | 外す Δ の組を表す値と、行の記号（`K1B-ROW`）の記録の受け手（既定は無し） | 写す契約の変更が増える時 | 生成時に渡し、不変 | 無し | `internal readonly struct` | 単独では検査しない | 0 → 70 |
| `SceneKernel.cs` | 変種を受け取り、guard と規則へ渡す。Δ1 の (b) の API の時点の閉じ、Δ5 の遅らせた閉じの伝播 | Δ の写しが変わる時 | 同上 | 下の全部 | `internal` | .NET と Unity の adapter から | 980 → 1,060 |
| `KernelGuards.cs` | Δ1・Δ4・Δ6・Δ7 の表の行（遅らせた Remove の条件、需要 0 の個体への合流の条件、枠、実体のロードの待ち） | 同上 | 状態を持たない | `KernelInstance`、変種 | `internal static` | 同上 | 288 → 370 |
| `KernelRequests.cs` | Δ1 の (d) の Ready を固定する時の需要の数え。Δ6・Δ7 の受理の時の事実 | 同上 | 規則だけ | 同上 | `internal static` | 同上 | 198 → 240 |
| `KernelInstance.cs` | 受理の時の事実の欄（予約の欄は持たない。需要は要求から数える） | 個体の欄が変わる時 | `SceneKernel` が持つ | `SceneState` | `internal` | 同上 | 98 → 115 |

- `SceneKernel.cs` は 500 行の警報を既に越えている（K1a で分けない判断をした）。足すのは変種の受け渡しと Δ1・Δ5 の伝播の分岐だけで、pump の規律の 1 つの理由のまま。K1a の判断を変えない。
- 変種を `SceneKernel` の生成引数にする理由: K1a の `scanBackward` と同じく検査のための引数で、製品の挙動を選ぶ設定ではない事を comment に書く。Runtime の assembly（製品の build）に分岐として入るので、撤去の所有者を §2.4（K2）に書いた。

**比べる道具（`unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/`。`OneStarMaker.Tests`）**

| file | 責務 | 変える理由 | 依存 | 行数 |
|---|---|---|---|---|
| `Core/ComparisonScript.cs` | 台本の歩の型、台本の型、`Arm` の語彙 | 歩の種類が増える時 | `SceneState` | 180 |
| `Core/ComparisonTrace.cs` | 観測の種類と写しの型、写しの表、種類ごとに比べる関数、答えの行の文字列 | 観測の種類と比べ方が変わる時 | `SceneState` | 300 |
| `Core/ComparisonCases.cs` | §5 の台本の全部（定義、歩、`Arm`、到達点、UI の有無、Δ の印、写した K1a の期待、golden の期待） | 台本が増える時 | `ComparisonScript` | 1,050 |
| `Core/GeneratedCases.cs` | 生成した台本（.NET の program が書き出し、commit する。手で編集しない） | 変種か探索が変わる時（`gen-sync` が知らせる） | `ComparisonScript` | 生成の本数による |
| `Core/KernelDriver.cs` | 中核の adapter（port、名付け、観測） | 中核の API が変わる時 | 中核（`internal`）、`ComparisonTrace` | 280 |
| `DirectorDriver.cs` | Director の adapter（`TestableSceneDirector` の組み立て、gate、静まり、名付け、観測） | Director の継ぎ目が変わる時（SS-5 の 5b を含む） | `TestableSceneDirector`、下の double、UniTask、Unity | 500 |
| `GatedScene.cs` | `SceneBase` の派生と factory（hook を gate で握る、`Self` を adapter へ渡す） | hook の対応が変わる時 | `SceneBase` | 160 |
| `GatedView.cs` | `UIView` の派生（`ViewIn` / `ViewOut` を gate で握る） | 同上 | `UIView` | 60 |
| `GatedAssetManagement.cs` | `IAssetManagement` の包み（`ReleaseScene` を握る。他は本物へ渡す） | 同上 | `IAssetManagement` | 80 |
| `KernelComparisonTests.cs` | 台本ごとの `[UnityTest]`。組・種類ごとの答えの行と所要の行を出す。道具の不成立（`UNSETTLED`、例外、`Instance` が null の通知）だけを失敗にする | 出力の形が変わる時 | 上の全部 | 150 |
| `KernelComparisonSelfTests.cs` | AC-4 の自己検査 | 自己検査が変わる時 | 上の全部 | 250 |
| `README.md` | 走らせ方、出力の読み方、段ではない物、比べない物（log、別の個体の事象の前後）、言える事と言えない事 | — | — | 100 |

- `Core/` を Unity に依らない形にして .NET へ link する理由: 写した K1a の期待を .NET で同じ source に当て（AC-2 の (3)）、比べる関数を Unity の外でも試せるようにするため（アーキテクチャゲートの 5）。
- `DirectorDriver.cs` は組み立て・gate・静まり・名付け・観測を持つが、どれも「Director を台本で動かす」1 つの変わる理由で、Director の継ぎ目が変われば全部が一緒に変わるので分けない。`ComparisonCases.cs` の 1,000 行は宣言の表なので分けない。
- 台本の答えを assert にしない理由: 答え（`MATCH` / `MISMATCH`）はこのスライスの問いの答えで、受け入れ条件ではない。全回帰で赤になるのは道具の不成立だけにする。K2 は、配線の後にこの行を assert へ替えられる。

**.NET の検査（`tools/SceneKernelOfflineTests/`）**

| file | 変える所 | 行数 |
|---|---|---|
| `SceneKernelOfflineTests.csproj` | `KernelComparison/Core/*.cs` を link する | +5 |
| `KernelScenarios.cs` | 名前つき 21 シナリオと `grid` の 36 件を `today` で流す行 `explore-today:<id>` | +50 |
| `KernelScriptGenerator.cs`（新） | §2.3 の「台本の生成」（写せる候補に絞って遷移の種類ごとの最短の列を選び、歩の語彙に写して書き出す。`gen-sync`・`gen-reach` の行） | +240 |
| `KernelInvariants.cs` | §5 の変種の除外（中核の印に依らない条件） | +60 |
| `KernelExplorer.cs`・`Program.cs` | 変種を受けて中核を作る。`k1a-copy:<id>` の行 | +80 |
| `README.md` | 変種の節、写しの節 | +30 |

## 4. 実装計画

- 順序:
  1. `Core/`（台本・観測・比べる関数・台本の全部・中核の adapter）、Director の adapter、double を書く。
  2. **D1**（§2.5）。§6 に結果を記録する。
  3. 変種を Δ ごとに書く（Δ6 → Δ7 → Δ1 → Δ4 → Δ5）。各 Δ で **D2** を確かめ、§6 に記録する。
  4. .NET の検査に変種の探索・除外と写しの行を足す。base と head で K1a の 96 件の数が一致する事を確かめる（AC-1 の (6) と同じ run を B も 1 回取る。判定の入力ではない）。
  5. 自己検査、README。
  6. B の出口: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、.NET の引数なしの run、Unity の起点 filter の run（§5）。
- Phase B から Phase A へ差し戻す条件: D1、探索の所要の超過、[アーキテクチャゲート](../../.agents/skills/osm-workflow/references/architecture-gates.md) の Phase B の停止条件。
- 対象外を維持する方法: AC-1。Director の code を変えたくなったら、答えの表の原因 4 の候補として §6 に書いて止める。

## 5. テストとレビュー計画

- 単体テスト: 比べる関数は自己検査（AC-4 の (3)(4)）で試す。写しは golden（AC-4 の (5)）。中核の変種は .NET の探索（AC-2）。
- 差し戻し中の起点 `-Filter`: `OneStarMaker.Tests.SceneSystem.KernelComparison`（台本と自己検査の全部）と `OneStarMaker.Tests.SceneSystem.SceneLifecycleManagerTests`（Runtime の assembly の compile）。
- 判定必須テスト（GO 候補 head）:
  - Unity の限定 run 1 回: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'`。合否は AC-3 の (2) と、AC-3〜AC-5 の (2) の行。
  - .NET の引数なしの run 1 回（AC-2）と、base と head の `--only` の run（AC-1 の (6)）。
  - 誤った実装の patch の run（AC-5 の (1)）。
  - AC-1・AC-6〜AC-8・AC-10 の静的な検査と code の読み、AC-9 の CI の結果。
  - Unity の実機の証拠: なし。
- **台本の表**（`Core/ComparisonCases.cs`。定義は名前: 親, 種類。`req` = `NecessaryAlways`、`inc` = `IncrementalAlways`、`dem` = `OnDemand`。UI の列が「有」の台本だけ UIView を付ける）

  **(a) K1a の契約の例 21 件と await の地図 15 件**（id は K1a と同じ。歩は K1a §5 の入力列を §2.3 の語彙に写した物で、K1a の「流す」は `Flow`、「用意をして」は `Arm`、地図の「hook が Remove を出して待つ」は `Arm` の「決着するまで終えない」に写す。期待は K1a §5 の表の期待の文の全部の項を、比べる語彙の述語に写した物（`k1a-copy:<id>` の期待。AC-2 の (3)・AC-8）。`quarantined_required_child`・`demand_lost_in_two_branches` の scope の解放の失敗は `Arm(ScopeRelease の開始, 解放の失敗)` に写す。UI は全部「無」）

  到達点は、表に書かない限り最後の歩である（写した 36 件も同じ）。

  **(b) K1b の台本**（新しい物。期待は書かない。比べるだけ）

  | id | 定義 | 歩 | 見る事 | Δ の印 | UI |
  |---|---|---|---|---|---|
  | `single_lifecycle` | A: 根 | Add(A) → Flow → Remove(A) → Flow | 1 個体の生成と撤去の全部の段と通知の順（D1 の 1 本目） | — | 有 |
  | `viewin_failure_then_viewout` | A: 根 | Add(A) → A の PreLoad・実体・論理を成功 → A の ViewIn を失敗 → Flow | ViewIn の失敗の後に ViewOut が始まるか（K1a §2.4） | — | 有 |
  | `viewin_inflight_remove` | A: 根 | Add(A) → A の PreLoad・実体・論理を成功（ViewIn は始まっている）→ Remove(A) → A の ViewIn を成功 → Flow | ViewIn の途中で閉じた時の ViewOut と通知の順 | Δ1 | 有 |
  | `remove_after_deadline_before_ready` | A: 根 | Add(A) → A の PreLoad を成功（実体のロードは始まっている）→ Remove(A) → Flow | 締切の後・Ready の前の Remove（保留） | Δ1 | 無 |
  | `remove_deferred_then_readd_same` | A: 根 | Add(A) → A の PreLoad を成功（実体のロードは始まっている）→ Remove(A) → Add(A) → Flow | 遅らせた Remove を持つ個体と同じ名前の `Add`（合流を拒んで次の世代を待たせるか。Δ1 の (a) の合流の側） | Δ1 | 無 |
| `remove_required_child_before_parent_ready` | P: 根、C: P, req | Add(P) → P の PreLoad を成功（C の PreLoad は始まって保持）→ Remove(C#0) → C の PreLoad を成功 → Flow | 群の根でない必須の子への、締切の前の Remove（Δ1 の (ii) と (c)。親の Ready まで遅らせる） | Δ1 | 無 |
| `remove_before_deadline` | A: 根 | Add(A) → Remove(A)（PreLoad は始まっている）→ A の PreLoad を取消 → Flow | 締切の前の Remove（取消の掃除）と、実体の無い世代への unload | — | 無 |
  | `withdraw_after_deadline_then_readd` | A: 根 | Add(A) → A の PreLoad を成功 → Withdraw(A, 0) → Add(A) → Flow | 締切の後の取り下げの直後の求め直し | Δ4 | 無 |
  | `withdraw_after_deadline_descendant_add` | P: 根、D: P, dem | Add(P) → P の PreLoad を成功 → Withdraw(P, 0) → Add(D) → Flow | 子孫の名前だけの `Add` による救済（祖先の閉包へ足す。`SceneDirector.Instances.cs:303-308`） | Δ4 | 無 |
| `withdraw_after_deadline_readd_in_ready` | A: 根 | Arm(A#0 の Ready の到達, Add(A)) → Add(A) → A の PreLoad を成功 → Withdraw(A, 0) → Flow | Ready を固定する歩と求め直しの境目（Director は Ready の固定の中で撤去を決め、待ち手へ渡す前に窓を閉じる。`SceneDirector.Instances.cs:768-786`） | Δ4 | 無 |
| `withdraw_after_deadline_no_readd` | A: 根 | Add(A) → A の PreLoad を成功 → Withdraw(A, 0) → Flow | 締切の後に需要が 0 になった個体の終わり | Δ1 | 無 |
  | `scopeless_generation_then_next` | P: 根、A: P, dem | Add(P)（P の PreLoad は始まって保持）→ AddChild(P, A) → Remove(A#0) → P を Ready まで進める → AddChild(P, A) → Flow | scope を作らずに終わる世代（未登録の世代を閉じる経路。`SceneDirector.Instances.cs:1266-1269`）の後の、同じ名前の世代の名付け。到達点: `A#1` の Ready | — | 無 |
  | `parent_remove_while_child_loading_after_deadline` | P: 根、D: P, dem | Add(P) → Flow → AddChild(P, D) → D の PreLoad を成功（D の実体のロードは始まって保持）→ Remove(P) → D の実体のロードを成功 → Flow | 閉じた部分木の、締切を越えたロード中の子孫（drain）。Δ7 を通らない | Δ5 | 無 |
  | `parent_remove_while_child_preloading` | P: 根、D: P, dem | Add(P) → Flow → AddChild(P, D)（D の PreLoad は始まって保持）→ Remove(P) → D の PreLoad を取消 → Flow | 締切の前の子孫は今の中核のまま閉じる | — | 無 |
| `parent_remove_siblings_one_active` | P: 根、D: P, dem、E: P, dem | Add(P) → Flow → AddChild(P, D) → AddChild(P, E) → D を Active まで進める（D の論理の段を成功）→ E の PreLoad を成功（E の実体のロードは始まって保持）→ Remove(P) → E の実体のロードを成功 → Flow | drain の時点が個体ごとか部分木の全部の後か（E のロード中に D の退場が始まるか）。到達点: `Remove(P)` の後の静まり | Δ5 | 無 |
  | `remove_deferred_closes_ondemand_subtree` | P: 根、D: P, dem | Add(P) → P の PreLoad を成功（実体のロードは始まっている）→ AddChild(P, D) → Remove(P) → Add(D) → Flow | 保留の個体の子の要求と、保留の後の受理（Δ1 の (a)(b)） | Δ1 | 無 |
| `remove_deferred_closes_staged_child` | P: 根、D: P, dem | Add(P) → P の PreLoad を成功（P の実体のロードは始まって保持）→ Add(D) → D の PreLoad を成功 → Remove(P) → Flow | 保留の個体の、段を持った子孫の閉じ（Δ1 の (b)。Δ7 を外すと D は P の Ready の前に PreLoad を終える） | Δ1 | 無 |
  | `addchild_before_parent_active` | P: 根、D: P, dem | Add(P) → P の PreLoad を成功 → AddChild(P, D) → P の実体・論理・表示を成功（`OnStabled` は始まって戻さない）→ P の `OnStabled` を成功 → Flow | Δ6 の対照（研究 §11.3 の 5 の (a)） | Δ6 | 無 |
  | `addchild_waiting_parent_removed` | P: 根、D: P, dem | Add(P) → P の PreLoad を成功 → AddChild(P, D) → Remove(P) → Flow | 親の Ready を待っている子の要求が、親の部分木が閉じた時に「親が閉じた」で決着するか（Δ6 の (c)） | Δ6 | 無 |
| `addchild_after_parent_active` | P: 根、D: P, dem | Add(P) → Flow → AddChild(P, D) → Flow | 受理の時に親が Active の子はすぐ始まる | Δ6 | 無 |
  | `auto_ancestor_child_preload_order` | P: 根、D: P, dem | Add(D) → P の PreLoad を成功 → Flow | 自動生成の祖先の、子の PreLoad と親の実体のロードの順（研究 §11.3 の 5 の (b)。Δ7 の (i)） | Δ7 | 無 |
  | `join_loading_ancestor_child_order` | P: 根、D: P, dem | Add(P) → P の PreLoad を成功（P の実体のロードは始まって保持）→ Add(D) → P の実体のロードを成功 → Flow | 実体のロードを始めた祖先に合流した子の PreLoad が、祖先の実体のロードの保持中に始まるか（Δ7 の (iii)）。到達点: `Add(D)` の後の静まり | Δ7 | 無 |
| `join_preloading_ancestor_child_order` | P: 根、D: P, dem | Add(P)（P の PreLoad は始まって保持）→ Add(D) → P の PreLoad を成功 → Flow | PreLoad 中の祖先に合流した子の PreLoad と、祖先の実体のロードの順（Δ7 の (iii)。(i) との対照） | Δ7 | 無 |
  | `next_generation_parent_child_order` | P: 根、D: P, dem | Add(P) → Flow → Remove(P)（`P#0` の `LogicExit` は始まって保持）→ Add(P) → Add(D) → `P#0` の `LogicExit` を成功 → `P#1` を `Stabled` の開始まで進める（保持）→ `P#1` の `Stabled` を成功 → Flow | 親の名前の未登録の次の世代に結んだ子が、`P#1` の `OnStabled` の保持中は始まらず、戻した後に始まるか（Δ6 の (d)） | Δ6 | 無 |
  | `reentry_sync_failure_first_required_child` | P: 根、A: P, req、B: P, req | Arm(A の PreLoad の開始, 同期に失敗) → Add(P) → P の PreLoad を成功 → Flow | 見る順（作った順）で決まる再入の結果が、Δ に依らずに今の製品と合うか（K1a §2.4 の 3。B の PreLoad が始まるか） | — | 無 |
  | `reentry_added_notice_removes_parent` | P: 根、A: P, req、B: P, req | Arm(A の `Added`, Remove(P)) → Add(P) → Flow | 同上（必須の子の `Added` の受け手からの親の Remove） | Δ5 | 無 |
  | `incremental_child_lifecycle` | P: 根、I: P, inc | Add(P) → Flow → Remove(P) → Flow | `IncrementalAlways` の子の生成と撤去の順（実体のロードを待たない子。生成する 4 シナリオに `inc` が無い） | — | 無 |
| `two_requests_withdraw_second` | A: 根 | Add(A) → Add(A) → A の PreLoad を成功 → Withdraw(A, 1) → Flow | 同じ個体の 2 件目の取り下げ（`Withdraw` の k の写しと、需要が残る時の結果） | — | 無 |
| `remove_twice_while_unloading` | A: 根 | Add(A) → Flow → Remove(A)（A の `LogicExit` は始まって保持）→ Remove(A) → Flow | 退場中の個体への 2 回目の Remove の結果 | — | 無 |
| `state_notice_vs_transition` | P: 根、C: P, req | Add(P) → Flow → Remove(P) → Flow | `SceneState` の通知と実際の遷移の順（`transition` と `notice` の差）。親子で | — | 有 |

  `Flow` を途中で止める歩（「P を Ready まで」等）は、B が個別の `Complete` の列に展開して書き、AC-8 で照合する。

- **golden の表**（AC-4 の (5)。Director の adapter の観測を、既存の Director の test の言明から起こした期待と照合する。B が表の言明を観測の列に起こし、判定 C が AC-8 と同じく照合する）

  | 種類 | 台本 | 期待の出どころ（既存の test の言明） |
  |---|---|---|
  | `stage`・`pending` | `auto_ancestor_child_preload_order` | `SceneFailureReclaimTests.cs:270-291`（子の PreLoad の間、親は `PreLoaded`、親の実体のロードは後） |
  | `transition`・`notice` | `single_lifecycle` | `SceneLifecycleManager` の許可表の順（`PreLoading`→`PreLoaded`→`Loading`→`Loaded`→`WaitLoadChildScene`→`Initializing`→`Stable`→`PreUnloading`→`PreUnloaded`→`Unloading`→`Unloaded`→`AfterUnloading`）と、`SceneDirector.Loading.cs:1320` の PreLoading の通知が遷移の前に出る事（`notice` の PreLoading の要素のその場の状態が、遷移の前の値である事を期待に固定する） |
  | `lifecycle`・`outcome` | `load_failure_then_release_failure` | `SceneFailureReclaimTests.ReclaimReleaseFailure_RequestsSettleWithCleanupFailure`（終わりの理由 `ReleaseFailed`、要求の解放の失敗、次の Add の拒否） |
  | `cancel` | `preload_cancel_runs_cleanup` | `SceneDirectorCancellationTests.CleanupCanceledScene_CallsAfterUnLoad`（取消の後に `OnAfterUnLoaded`） |
  | `quarantine` | `load_failure_then_release_failure` | 同上（`SceneRejectReason.ReleaseFailed`） |
  | `script` | `required_stabled_awaits_own_removal` | `05-scene.md` §5.14 の禁じる待ち（必須の子の `OnStabled` が自分の Remove を待つと止まる） |

- **観測の種類と、AC-4 の (3) の違いの入れ方**（Director の観測の写しの、台本 `single_lifecycle` の写しに、種類ごとに 1 つ入れる。`quarantine`・`script`・`cancel` は台本 `load_failure_then_release_failure`・`required_stabled_awaits_own_removal`・`preload_cancel_runs_cleanup` の写しに入れる）:

  | 種類 | 入れ方 |
  |---|---|
  | `stage` | 1 つの個体の段の開始を 1 つ消す |
  | `cancel` | 取消の依頼を 1 つ消す |
  | `transition` | 1 つの遷移の状態を、許可表の別の値に替える |
  | `notice` | 1 つの通知を、前の通知と入れ替える。別に、PreLoading の通知のその場の状態を遷移の後の値に替える（通知と遷移の順の逆転） |
  | `lifecycle` | 終わりの理由を替える |
  | `pending` | 1 つの写しから 1 つ消す |
  | `outcome` | 要求の結果の理由を替える |
  | `quarantine` | 隔離の印を消す |
  | `script` | 最後の歩を `Unissuable` にする |

- **変種の除外**（`explore-today:<id>` で外す検査。外すのは、表の条件に当たる個体だけで、条件は中核が立てる予約の印ではなく、偽の port の記録から読む）:

  | 記号 | 外す個体 | 理由 |
  |---|---|---|
  | S13（需要の無い要求の持ち物は Ready に達しない） | 群の根が `PhysicalLoad` を始めた後に需要が 0 になり、その後に Ready に達した個体（Δ1 を外した変種だけ） | 今の契約は、締切の後に需要が 0 になった個体を Ready まで進める（`05-scene.md:797`） |
  | S5 の後半（閉じた個体の下に閉じていない個体は居ない） | 親が閉じた時に、自分の群の根が `PhysicalLoad` を始めていて、自分が論理の段の成功の前だった個体と、同じ閉じた部分木の Active な個体の、部分木のロード中の個体が全部 Active か終わりになるまでの前進と滞在（Δ5 を外した変種だけ） | drain（`05-scene.md:828`、`SceneDirector.TreeClosure.cs:541-587`） |
  | 他の S・C1・L1・L2 | 外さない | — |

- **誤った実装の patch**（AC-5 の (1)。patch の file は判定 C の担当が言明から書く）:

  | patch | 言明 | 名指しの検査 |
  |---|---|---|
  | Q1 | 比べる関数が、`transition` の列を比べない | `K1B-SELF diff_transition` |
  | Q2 | 比べる関数が、`pending` を比べない | `K1B-SELF diff_pending` |
  | Q3 | 比べる関数が、要求の結果の理由を比べない（状態だけ比べる） | `K1B-SELF diff_outcome` |
  | Q4 | 比べる関数が、`Unissuable` の後の写しを比べずに全部の種類で `MATCH` を返す | `K1B-SELF diff_script` |
  | Q5 | Director の静まりの判定の既定の `Q` を 1 にする（引数は効く） | B が D1 で、`Q` が 1 と 3 で観測が違う台本を探して名指しにし、§6 に書く（`K1B-SELF frames_default_vs_12`。その台本で既定と `Q`=12 を比べる自己検査）。そういう台本が無ければ、§6 にその事を書き、Q5 を「静まりの判定が観測の写しを比べずに、歩の後の 1 frame で静まったとする」に替えて同じ自己検査を名指す |
  | Q6 | Director の adapter が、世代を `CreateSceneClass` の順で数える（`Sequence` を見ない） | `K1B-SELF naming`（台本 `scopeless_generation_then_next` で、Director の名付けを宣言した名前（`A#0` は scope なし、`A#1` は scope あり）と照合する） |
  | Q7 | Director の adapter が、終わりの理由を `Failed` 以外の全部を `Removed` に潰す | `K1B-SELF golden_lifecycle` |
  | Q8 | Δ6 の切替が (d) を変えない（名前だけの `Add` の次の世代への結びを (b) の待ちにしない） | `K1B-ROW Δ6.d EFFECTIVE`（台本 `next_generation_parent_child_order`） |
  | Q8b | Δ6 の切替が何も変えない | `K1B-ROW Δ6.b EFFECTIVE`（台本 `addchild_before_parent_active`） |
  | Q9 | Δ7 の切替が (i) だけを変え、(iii) を変えない | `K1B-ROW Δ7.iii EFFECTIVE`（台本 `join_loading_ancestor_child_order`） |
  | Q9b | Δ7 の切替が (iii) だけを変え、(i) を変えない | `K1B-ROW Δ7.i EFFECTIVE`（台本 `auto_ancestor_child_preload_order`） |
  | Q10 | Δ1 の切替が何も変えない | `K1B-ROW Δ1.ii EFFECTIVE`（台本 `remove_after_deadline_before_ready`） |
  | Q11 | Δ4 の guard が子孫の名前だけの `Add` の合流を通す（同じ名前の求め直しだけを拒む） | `K1B-ROW Δ4 EFFECTIVE`（台本 `withdraw_after_deadline_descendant_add`） |
  | Q12 | Δ5 を外した変種が、遅らせた閉じを個体ごとに Active に着いた時に効かせる（部分木の全部を待たない） | `K1B-SELF drain_waits_for_subtree`（AC-4 の (8)） |
  | Q13 | 変種の既定を「全部外した」にする | .NET の `--only explore:single`（AC-1 の (6) の数が base と違う） |
  | Q14 | Δ1 を外した変種が、遅らせた Remove を Ready の後に効かせない（閉じないまま残す） | .NET の `--only explore-today:single` |
  | Q15 | 中核の adapter が、台本の `Complete` を処理待ちを通さずに、次の `StartStage` の中で同期に呼ぶ | `k1a-copy:child_end_restarts_parent`（.NET） |
  | Q16 | Director の adapter が、通知のその場の状態を静まりの時点で読む（通知と遷移の順を潰す） | `K1B-SELF golden_notice` |
  | Q17 | 比べる関数が、両方の系が到達点の前で `Unissuable` になった台本を `MATCH` にする | `K1B-SELF unverified` |
  | Q19 | 生成の写しが、同期の段の開始と `Complete` の間に別の入力が在っても `Complete` を削る | .NET の `gen-reach`（そういう候補が生成の中に無ければ、B は §6 にその事を書き、Q19 を無しにする） |
  | Q18 | 生成した台本の file を、変種の Δ1 の (d) を変えた後に作り直さない（`Core/GeneratedCases.cs` を base の変種のまま残す） | .NET の `gen-sync` |

  D2 で作らなかった Δ の patch（Q8〜Q12・Q14 の該当の行）は無しにする。Q12 の言明は、Δ5 の行を個体ごとの閉じで書いた実装が赤になる事を求める。`K1B-ROW Δ5 EFFECTIVE` は、この誤りでも E の論理の段の開始で差が残るので名指しにしない（行を通った証拠と、待つ相手の誤りを見つける証拠を分ける）。Q18 は、B が変種を書き終えた head で、Δ1 の (d) を「Ready の時に需要を数えず、需要 0 の時点で閉じる」に変えた変種で `gen-sync` が `FAIL` になる事を見る
- 全回帰ゲートの適用除外: なし（test の code と Runtime の assembly の中核を変えるので適用する。証拠の監査を省くので、判定 C の GO の後、最終の head で 1 回流す）
- 全回帰ゲートの実行条件: `-WithGraphics` を付けて流す（`pwsh tools/run-tests.ps1 -WithGraphics`、空 filter）
- 統合・Unity テスト: 起点 filter、判定必須の限定 run、全回帰ゲートだけ
- 操作・実行時・目視条件の検証経路: 対象なし
- 未知の操作経路の疎通結果: なし。Director を台本で決定的に動かせるかは、このスライスの問いそのもので、D1 が B の中で確かめる
- 人間の判断が必要な条件: なし
- 高コスト証拠: なし
- 判定 C の照合 script の方式: なし
- 機械検査: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、CI の `offline-checks`
- A0/A1 主担当・モデル・ベンダー: Claude Opus 5.5（Anthropic）。K1a の担当とは別の session
- 独立レビュー・証拠の監査の担当: 省略（`risk: normal`）
- 独立性の推奨（別系列）を満たせない場合の記録: A2 は同じモデルの別 session（下の §5.1）。共通の盲点がありうる

### 5.1 A2 の独立レビューと A3 の採否

- A2 独立レビュー（2026-12-21。どちらも起草と同じモデル（Claude Opus 5.5、Anthropic）の別 session（subagent）。互いの所見を見ていない。同じ系列なので共通の盲点がありうる）:
  - アーキテクチャゲートと不変条件の反証: 入力は固定 base `5c35a1a7` の clean な detached checkout と、本書の A1 初稿の固定 copy（sha256 `798820c0cf9ff26e44d19f21f16bec35305aa31e146154b41b535e2a991bbebf`）。担当が HEAD・clean・hash を照合した。prompt に「計画の変更は実装済みと仮定する」を書いた。指摘 13 件（阻害 4、要修正 8、軽微 1 項にまとめて 6 点）
  - 目的レビュー: 入力は §1 の目的と利用者の原文だけ（sha256 `7478fea2b04c1b45f32c95357f206957795c5e399a701d5c0bcd20c3fb4aa423`）。問いは「何を保証すべきか」「何を作らないべきか」
  - 高リスクの代替構成のレビュー: 行わない（`risk: normal`）
- A3 統合担当・モデル: 起草と同じ session（Claude Opus 5.5）
- A3 の採否（アーキテクチャゲート。根拠の行は統合の担当が base で読み直して確かめた）:

  | # | 重さ | 指摘 | 採否 | 直した所 |
  |---|---|---|---|---|
  | 1 | 阻害 | 観測を集める adapter を検査する AC が無く、写しが粗いと両方を同じ値に潰して `MATCH` になる。中核の拒否には理由が無い | 採用 | §2.3 の写しの表（拒否は有無だけ比べる）、AC-4 の (5) と §5 の golden の表、Q7 |
  | 2 | 阻害 | 最初の違いだけを返すと、仕組みから必ず出る違い（UIView の無い台本の ViewIn、実体の無い世代への unload、通知と遷移の前後）が後の違いを全部隠す | 採用 | §2.3 の観測の種類（種類ごとに別の列で比べ、種類ごとの最初の違い）、「段ではない物」（UIView の無い台本の 2 段は両方で記録しない。実体の無い世代への unload は握らずに記録し、違いとして出す）、D1 の (d)。実体の無い世代への unload を記録から外す案は採らない（中核との本当の違いで、外すと除外の口になる。目的レビューの「除外の口を作らない」） |
  | 3 | 阻害 | Q6 の名指しは正しい道具でも赤にならない。`Self` は scope の後でしか結ばれず、名付けの主張が自己矛盾。`SceneEvent.Lifetime` は無い | 採用 | 名付けを `ISceneInstance.Sequence` と `SceneRequest.Instance`・`SceneEvent.Instance`・`Parent` の鎖にした（§2.3）。台本 `scopeless_generation_then_next`、Q6 の名指しを `K1B-SELF naming` に |
  | 4 | 阻害 | Δ1 の行が今の保留の (a) 部分木と合流を閉じる、(b) 締切の前でも根でない `NecessaryAlways` の子は保留、(c) 必須の子の遅らせ、を写していない。(a) が D2 に当たるのに「行の誤り」へ落ちる | 採用 | Δ1 の行に (a)〜(c) と、(b) を API の時点の閉じで書けなければ D2 と先に書いた（§2.3）。台本 `remove_deferred_closes_ondemand_subtree` |
  | 5 | 要修正 | Δ5 の Active が Director（`Initializing` か `Stable`）と違う | 採用 | §2.3 の「Active」の定義、Δ5 の行、S5 の除外 |
  | 6 | 要修正 | Δ6・Δ7 の行が Director の分岐を一部しか写していない | 採用 | Δ6 の行（受理の時に親が Active ならすぐ、閉じたら「親が閉じた」）、Δ7 の行（(i)〜(iii)）、台本 `addchild_after_parent_active`・`join_loading_ancestor_child_order`・`next_generation_parent_child_order` |
  | 7 | 要修正 | ScopeRelease の失敗を台本で書けない | 採用 | §2.3 の「段ではない物」の `ScopeRelease` と `Arm` |
  | 8 | 要修正 | 写した K1a の期待を誰も照合せず、2 箇所で腐る | 採用（指摘の 2 つ目の案と 1 つ目の両方） | `Core/` を Unity に依らない形にして .NET へ link し、写した期待を .NET で当てる（AC-2 の (3)）。AC-8 に期待の照合を足した。2 箇所の解消は K2 へ（§2.4） |
  | 9 | 要修正 | Director の error log で Unity の test が落ちる | 採用 | §2.3・§2.6 の `LogAssert.ignoreFailingMessages` |
  | 10 | 要修正 | 原因に「変種の実装の誤り」が無い。除外の条件が変種自身の印に依る | 採用 | §2.4 の原因 2、§5 の除外を偽の port の記録から読む条件にした。S5 の前半（閉じた個体は前進しない）は外さない（中核は遅らせた Remove の個体を閉じた物として記録しないので、外す必要が無く、外せば誤りを隠す口になる。統合の担当の点検） |
  | 11 | 要修正 | D2 の「切れない」を誰も確かめない。id の例が逆に読める | 採用 | AC-10、id を `today-keeping-Δ5` に |
  | 12 | 要修正 | Q5 の言明が赤にならない書き方を許す。Δ4 だけを入れた変種の振る舞い、`Flow` の順が未定義 | 採用 | Q5 の言明と名指しの決め方、§2.3 の比べる組の Δ4、`Flow` の定義 |
  | 13 | 軽微 | `CancelRequested` が観測の種類に無い。gate の張り替えの時点、`Instance` が null の通知。`SceneState` への依存。地図の期待の照合と `Arm` の語彙。世代の数え始め。答えを program へ書く時点 | 採用 | 観測の種類 `cancel`、段の対応の表の `PhysicalLoad`、`Instance` が null は道具の不成立、`Core/` の依存、AC-2 の (3) を 36 件に、`Arm` の「決着するまで終えない」、世代は 0 から、AC-1 の (1) に「implementation head」と Phase D の harvest |

- A3 の採否（目的レビュー。回答を初稿と突き合わせた）:

  | 回答の項 | 初稿との関係 | 採否 |
  |---|---|---|
  | 台本の決定性 | 初稿の AC-4 の (1)(2) に在る | 変更なし |
  | Director を書き換えない | 初稿の AC-1 と §2.3 に在る | 変更なし |
  | 全部を外した変種と除外なしで一致するか。不一致を未判定に落とさない | 初稿の主の比較に在る | 変更なし。答えを種類ごとにし、1 つの違いで他の種類が見えなくならないようにした（アーキテクチャゲートの 2） |
  | Δ ごとに単独で差を出す | 初稿の `delta-<Δ>` に在る | 変更なし |
  | 差が出なかった Δ の台本が、Δ の効く経路を通った事を示す | 初稿の AC-5 の (2)（切替が効く事）に在る | 変更なし |
  | 機械の出力をそのまま答えの根拠にする | 初稿の AC-3・AC-6 に在る | 変更なし |
  | K2 で再利用できる（観測の口が中核専用でない） | 初稿の §3 に在る | 変更なし（`Core/` を系に依らない形にした事で強まった） |
  | 作らない: 開発者向けの API・設定・製品の変更、Δ の採否を決める機構、台本の作成の道具、5 つ以外の Δ・組み合わせの行列、実の Unity の I/O、許容幅・除外・既知の差の登録、観測の拡張点、性能の測定・装飾 | 初稿は `default` の組に「予想する Δ」の列（合否に使わない既知の差の登録）を持っていた。1 本の所要の記録を持っていた | 「予想する Δ」の列を外した。1 本の所要は残す（program の SS-5 の 4 が「1 本の所要」を問い、K2 の A0 が総当たりの可否をこれで決めるため）。変種の除外（§5）は、今の契約が許す前進だけを、記録から読める条件で外す物で、一致の判定の許容幅ではない（`today` と Director の比較には除外が無い）ので残す |

- 影響する A2 観点の再レビュー: 行わない。変えた所は、全部アーキテクチャゲートの担当が出した直し方の採用と、目的レビューの「作らない」に合わせた削除で、目的・利用者の文言は変えていない。修正差分は Draft PR の外部計画レビューが読む（`flow.md` の「計画の外部レビュー」）
- 凍結の前の判定 C の判断可能性の点検（主担当）: AC ごとに、判定 C が凍結した文だけで合否を決められるかを見た。AC-1・AC-2・AC-9 は検索と run の行で、AC-3〜AC-5 は XML の出力の行で決まる。AC-6・AC-7・AC-10 は code と文書の読みで、根拠の行を書く事を求めた。AC-8 は表と code の照合で決まる。残る判断: Q5 の名指しの台本は B が D1 で決めて §6 に書く（凍結した規則で決まる）。AC-5 の (1) の patch は言明から判定 C が書く

- 計画の外部レビューの 1 巡目（revision 1 `82152055` に対して。PR #318 のコメント 7900530168 の外部計画レビューと 7900548950 の一次レビュー。どちらも base `5c35a1a7` の code と本書の静的な照合で、Unity・.NET は流していない）。統合の担当が、指摘の根拠の行を base で読み直して確かめた（`SceneDirector.Instances.cs:295-308,345-355,395-425,765-790,1260-1272`、`SceneDirector.Loading.cs:630-735,1114-1145`、`SceneDirector.TreeClosure.cs:538-590`、`SceneDemandPolicy.cs:95-115`）。revision 2:

  | # | 出どころ | 指摘 | 採否 | 直した所 |
  |---|---|---|---|---|
  | 1 | 外部 P1 | Δ7 の (ii) の台本は旧い P が閉じている間の名前だけの `Add` で `ParentLeaving` に拒まれる。未登録の次の世代 P' に結ぶ時、Director は D を P' の `OnStabled` の後まで待たせ（親を指した要求と同じ）、表の向きと逆 | 採用 | 旧い (ii) を Δ6 の (d) へ移した。台本 `next_generation_parent_child_order` を、旧い P の退場を保ち、もう一度 `Add(P)` してから `Add(D)` し、`P#1` の `OnStabled` の保持中と後を見る形にした。Q8 の名指しをこの台本に |
  | 2 | 外部 P1 | Δ7 の (iii) は、祖先の実体のロードが既に始まっていて、後から来た子の PreLoad を開始条件に遡れない。Q9 は (i) だけで (ii)(iii) の誤りが通る | 採用 | Δ7 の (iii) の行を Director の合流（PreLoad の完了を待つだけで、祖先の実体のロードは子を待たない。`SceneDirector.Loading.cs:1121-1145`）で書き直した。台本 `join_loading_ancestor_child_order` を保持の対照にし、`join_preloading_ancestor_child_order` を足した。Q9 を (i)(iii) の 2 本に |
  | 3 | 外部 P1 | Δ5 と Q12 の台本は `Add(D)` で祖先を作るので、D の PreLoad の間 P は `PreLoaded` のままで Ready に進めない。Δ5 の時点は個体ごとでなく部分木の全部の待ちの後 | 採用 | 2 本を `Add(P) → Flow → AddChild(P, D)` から始めた。Δ5 の行を「部分木のロード中の個体が全部 Active か終わりになった時」にし、書けなければ D2 と太字で書いた。台本 `parent_remove_siblings_one_active`、Q12 の言明と名指し、S5 の除外の条件 |
  | 4 | 外部 P1 | `scopeless_generation_then_next` は成立しない（単独の根は `Add` の中で生成まで進む） | 採用 | 親の PreLoad を保持して `AddChild` した未登録の世代を `Remove` する形にした。AC-4 の (7) に名付けの自己検査 |
  | 5 | 外部 P1 | 両方の系が同じ歩で出せないと残りを捨てて同じ列になり `MATCH` になる。同じ歩の中の通知と遷移の前後が種類別の列では区別できない | 採用 | §2.3 の到達点と `UNVERIFIED`、AC-3 の行の形、AC-4 の (6)、Q17。`notice` の要素に通知の時のその場の状態を入れ、golden に PreLoading の通知の状態を固定し、AC-4 の (3) の入れ方と Q16 を足した |
  | 6 | 外部 U1・一次 3 | U1 の参照が取り下げられた旧い形を指す。「待ち手の決着・名前の隔離」と「遅れて戻る hook の完了・通常の片付け」を分け、K2 の前は 3 つの形で待ち手と資源を別に検査する。Python の結果は C# の根拠にしない | 採用 | §0 の入力、§1、§2.6 の U1 の行（推奨は変えない） |
  | 7 | 一次 1 | `MATCH` が言える範囲が手で書いた台本に閉じ、表と台本が同じ読みから書かれるので表の落とした分岐が比べられないまま残る | 採用 | §2.3 の「台本の生成」（再入の無い 4 シナリオの探索から、遷移の種類ごとの最短の列を書き出して Director に流す。`gen-sync`）、D1 の (e) の本数の上限、Q18 |
  | 8 | 一次 1 | 表の行ごとに通った台本の数を機械で出し、0 本は「比べていない」。AC-5 の (2) を行の単位へ | 採用 | §2.3 の行の記号、AC-3 の `K1B-ROW`、AC-5 の (2) を行の単位に、§2.4 の答えの表、Q8〜Q12 の名指しを行の単位に |
  | 9 | 一次 1 | `explore-today` に `grid` の 36 件を入れる（所要は 550 秒前後の見込みで 900 秒に収まる） | 採用 | AC-2 の (2)、I4、§3。変種の所要は測っていないので、超えた時は §2.5 の予算の停止に従う |
  | 10 | 一次 1 | Δ4 の子孫の `Add` による救済、Ready を固定する歩と求め直しの境目、段を持った子孫の Δ1 の (b) を通る台本が無い | 採用 | 台本 `withdraw_after_deadline_descendant_add`・`withdraw_after_deadline_readd_in_ready`・`remove_deferred_closes_staged_child`。`Arm` の trigger に Ready の到達を足した。Q11 の名指し |
  | 11 | 一次 2 | 予約は事実でなく需要の写しで、Δ4 を「事実の取り消し」と置くと B が表に正しく従って D2 へ出られ、主の比較が除外なしでなくなる | 採用 | Δ1 の (d) を「締切の後は需要 0 で閉じず、Ready を固定する歩で需要が 0 なら取り下げで閉じる」に、Δ4 の行を合流の guard 1 つにし、Δ4 の太字の条件を消した。§2.3 の比べる組、§3 の `KernelInstance.cs`・`KernelRequests.cs`・`KernelGuards.cs` の行。統合の担当の確認: Director の予約は、締切の後・Ready の前に需要が 0 なら立ち 1 以上なら解ける対称の印（`SceneDemandPolicy.cs:97-112`）で、受理・取り下げ・決着のたびに評価し直され（`SceneDirector.Instances.cs:348,508,1036,1127`）、使われるのは Ready を固定する時の 1 回（同 `:771-786`）なので、「その時点の需要が 0」と同じである |
  | 12 | 一次 3 | await の地図の 15 本を Director に流すと、今の Director が同じ 8 本で止まるかが初めて機械で出る。別の表で出す | 採用 | §2.4、§2.6 の U1 の入力の (4) |
  | 13 | 一次 小 | `today` が `MISMATCH` で `default` が `MATCH` の所は原因 1 か 2 に絞れる。答えの行から機械で出す | 採用 | §2.4（判定 C の助けの列。分類は判定 C が行う） |

- 影響する A2 観点の再レビュー: 行わない。目的・利用者の文言は変えていない。変えた所は、外部のレビューが code の行で示した台本と表の誤りの直しと、比べる範囲を機械で示す仕組みの追加で、比べる問いと主の比較（`today` と Director の除外なしの一致）は変わらない。差分は revision 2 の commit で読める

- 計画の外部レビューの 2 巡目（revision 2 `0577ea6d` に対して。PR #318 のコメント 7900796850。静的な照合で、Unity・.NET は流していない）。統合の担当が `FakeKernelPort.cs:510-541`（`ScopeRelease` も処理待ちに積む）と `KernelExplorer.cs:588-618`（その `Complete` を成功・解放の失敗で列挙する）を読み、P2 の前提を確かめた。revision 3:

  | # | 重さ | 指摘 | 採否 | 直した所 |
  |---|---|---|---|---|
  | 1 | P1 | Q12 の誤った実装でも、E の論理の段の開始で差が残り `K1B-ROW Δ5 EFFECTIVE` が通る | 採用 | AC-4 の (8) `K1B-SELF drain_waits_for_subtree`（`today` だけで、E の保持中は D の退場が始まらず、E が Active の後に始まる）を Q12 の名指しに。`EFFECTIVE` は行を通った証拠として残す |
  | 2 | P1 | 片方だけ届かない台本を正しく再現すると、自己比較が `UNVERIFIED` になり、AC-4 の (4) の全部の種類で `MATCH` と両立しない。`UNVERIFIED` が全部の組を消す | 採用 | AC-4 の (4) を「生の写しと打ち切りの位置が同じ。届いた自己比較は `MATCH`、両方届かなければ `UNVERIFIED`」に、§2.3 の到達点を組ごとに |
  | 3 | P2 | 生成した列の同期の段（`ScopeRelease`、UI の無い `ViewIn`・`ViewOut`）の写し方が無く、開始と完了の間に入力が挟まる列は入力の順が変わる。`gen-sync` は同じ写しの誤りから作った file でも通る | 採用 | §2.3 の「台本の生成」（写せる候補に絞る、失敗は開始の前の `Arm` に写せる時だけ、写せない種類は理由つきで「比べていない」）、AC-2 の (4) に `gen-reach`（`today` で再生して狙った遷移と行の記号に届く）、Q19 |

- 主担当の台本の抜けの点検（revision 3。owner の指示。変種の表の行の記号ごとに、§5 の台本でその行を通る物を数え、次に Δ に依らない経路を、生成する 4 シナリオ（`single`・`ondemand_exit`・`required`・`chain` の再入なし）と写した 36 件の外で探した。どちらも読みで、流していない）:

  | 見つけた抜け | 足した台本 |
  |---|---|
  | `Δ1.c` と、群の根でない必須の子への締切の前の Remove（`Δ1.ii` の半分）を通る台本が無い | `remove_required_child_before_parent_ready` |
  | `Δ1.a` の合流の側（遅らせた Remove を持つ個体と同じ名前の `Add`）を通る台本が無い（受理の側は `remove_deferred_closes_ondemand_subtree`） | `remove_deferred_then_readd_same` |
  | `Δ6.c`（待っている子の要求が、親の部分木の閉じで決着する）を通る台本が無い | `addchild_waiting_parent_removed` |
  | `IncrementalAlways` の子が、手の台本にも生成の 4 シナリオにも無い | `incremental_child_lifecycle` |
  | `Withdraw` の k が 1 以上の写しを通る台本が無い | `two_requests_withdraw_second` |
  | 退場中の個体への 2 回目の Remove の結果を見る台本が無い | `remove_twice_while_unloading` |

  点検の後の行ごとの手の台本: `Δ1.i` 1、`Δ1.ii` 3、`Δ1.a` 2、`Δ1.b` 2、`Δ1.c` 1、`Δ1.d` 1、`Δ4` 3、`Δ5` 2、`Δ6.a` 1、`Δ6.b` 1、`Δ6.c` 1、`Δ6.d` 1、`Δ7.i` 1、`Δ7.iii` 2（どれも予想で、実際に行を通ったかは `K1B-ROW` が決める）。`Dispose` の途中の閉鎖は写した K1a の例（`dispose_in_state_notice_starts_nothing` 等）に在るので足さない。
- 影響する A2 観点の再レビュー: 行わない。2 巡目の直しは自己検査と生成の写しの条件で、問いと主の比較は変わらない。足した台本は比べる範囲を広げるだけである。

## 6. Phase B 実装結果

### 6.1 D1（比べる道具の判断点）

- 入力: commit `1e251c6b`（`Core/`、既定の中核の adapter、Director の adapter と double、台本の全部の歩、自己検査の (1)〜(7)）。Unity の限定 run 2 回（`-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'`、見張り付き、どちらも自然終了で強制停止なし）。1 回目は 66 件中 17 件が道具の不成立で落ち（下の B 適応の 2 件）、直した 2 回目（commit の前の working tree）は 137 件全部 Passed・step `passed`・exit 0、`K1B-SELF` の 212 行が全部 PASS。
- 3 本の結果:

  | 台本 | 所要 | 決定性・Q=12・自己比較 | `default` の種類ごとの最初の違い |
  |---|---|---|---|
  | `single_lifecycle` | 41 frame、9 ms | PASS | `transition` 歩 2（中核は Remove の歩で ViewOut の前に PreUnloading、Director は ViewOut の後の `ExecutePreUnLoad` で遷移し歩 3）、`notice` 歩 0（下）。他の 7 種類は MATCH。golden 2 本 PASS |
  | `child_end_restarts_parent` | 6 frame、1 ms | PASS | `stage`・`transition`・`lifecycle`・`pending` 歩 1（Director は D の PreLoad を P の実体のロードの前に始める。Δ7 の (i)）、`script` 歩 2（Director で `Complete(P#0, PhysicalLoad)` を出せない）、`cancel`・`outcome`・`quarantine` 歩 3（Director の写しが歩 2 で打ち切られた）、`notice` 歩 0 |
  | `required_child_failure_fails_parent` | 18 frame、19 ms | PASS | `stage` 歩 2（Director の `PhysicalUnload(空)`。§2.3 の段ではない物の 3 つ目で、隠さない）、`transition` 歩 2（中核は P に LoadCanceled を書き、Director は書かない）、`notice` 歩 0。他の 6 種類は MATCH |

- 判断: (a)〜(d) のどれにも当たらないので変種へ進む。
  - (a) 決定性と Q=12 は 66 本全部で PASS。
  - (b) §2.3 の段の対応の表の全部を、Director の code と既存の double を変えずに握れた（`git diff` に `Scripts/Runtime/SceneSystem/` の Kernel の外と `Tests/Scene/TestDoubles/` が無い）。
  - (c) 1 本の所要の最大は 19 ms（66 本の最大は 78 ms、`parent_remove_while_child_loading_after_deadline`）。
  - (d) `notice` の最初の違いは、66 本全部で同じ 1 項目（最初の PreLoading の通知の、その場の状態。中核 `PreLoading@PreLoading`、Director `PreLoading@None`）で、台本の中身に依らない。これは Director が PreLoading の通知を遷移の前に出す（`SceneDirector.Loading.cs:1319-1323`。PreUnloading も同じ形で `SceneDirector.Unloading.cs:411-421`）実際の振る舞いで、§5 の golden（`golden_notice`）がこの順を期待に固定している。中核の側は §2.3 のとおり通知と遷移が同じ物なので、この順を持たない。道具の仕組みが作る違いではなく、§2.3 が実体の無い世代への unload を「本当の違いなので隠さない」とした扱いと同じ種類の答え（§2.4 の原因 3 の候補）と判断した。結果として、組の `notice` の答えは全部の台本でこの 1 項目になり、それより後の通知の違いを示さない。後の通知の違いは `K1B-DUMP` の行（比べた写しの全部）と `transition` の答えで読む。
  - (e) 生成する台本の本数の上限: `t` = 0.019 秒（3 本の最大）、`floor(1200 / t)` = 63,157 本。生成の種類はこれより十分少ないので、上限で落とす種類は無い見込み（生成の時に確かめる）。
- B 適応（Phase A へ戻さない。契約・責務配置を変えない実装の詳細）:
  - `GatedView` は `GatedView.cs` の中の入れ子の型（`GatedViews.View`）にした。`OneStarMaker.Tests` は Editor だけの assembly で、file と同じ名前の MonoBehaviour は「editor script」として `AddComponent` を拒まれる（1 回目の run の `unity.log`）。既存の test の偽の UIView と同じ置き方。
  - `LogAssert.ignoreFailingMessages` は test の本体の中で真にし（`[SetUp]` で立てても test の開始で戻される）、本体の最後に 5 frame 待ってから `[TearDown]` で戻す（片付けの後に遅れて出る log が次の test に付いたため）。
  - await の地図 15 本は、K1a では探索で入力列を持たないので、「hook の開始の `Arm`（相手の Remove を出して決着まで保持）→ 名前の `Add` → `Flow`」に写した。片付けの hook（`OnPreUnLoaded`・`OnAfterUnLoaded`）は `Flow` の後に撤去を始める `Remove` を足した。
  - 写した `reentry_follows_creation_order` は、K1a の受け手の選択が Logic の完了の後・ViewIn の前に置かれている。UI の無い台本では ViewIn が Logic の完了の中で同期に終わり OnStabled がすぐ始まるので、`Arm` を Logic の完了の前に置いた。
  - `ScopeRelease` の完了の歩（K1a の `Done(..., ScopeRelease)`）は、§2.3 のとおり開始の前の `Arm` に写した（解放の失敗）か、削った（成功）。

### 6.2 D2（変種の判断点）

- 結果: 5 つの Δ を全部、切替として作った（Δ6 → Δ7 → Δ1 → Δ4 → Δ5 の順）。`Variants.Kept` は空で、`today` の組の id は `today`。K1a の判断点の 3 つ（(a) 閉じる規則を 3 つ目以上に増やす、(b) 子の種類か定義の順ごとの分岐を閉じる規則か pump に足す、(c) 片付けを始める箇所を 2 つ以上にする）と、表の太字の条件のどれにも当たらなかった。行ごとの書き方と code（行番号は implementation head の値）:

  | Δ | 書き方 | code |
  |---|---|---|
  | Δ6 | 受理の時に子へ事実 `WaitsForParentReady` を書く（(a) は書かない、(b) と (d) は書く）。枠の guard が事実を読む。(c) は既存の部分木の閉じ（「親が閉じた」）のまま | `SceneKernel.cs:172-224`（`WriteAcceptanceFacts`）、`KernelGuards.CanTakeSlot`、`SceneKernel.cs:545`（(c) の記録） |
  | Δ7 | 受理の時に子へ事実 `AncestorJoin`（`CreatedWithAncestor`・`JoinedLoadingAncestor`）を書く。枠の guard と、祖先の実体のロードの guard（(i) だけ）が読む | `SceneKernel.cs:199-222`、`KernelGuards.CanTakeSlot`・`CanStartPhysicalLoad` |
  | Δ1 | (i)(ii) は Remove の API の分岐（締切は群の根の `PhysicalStarted`）。(ii) は K1a の遅らせた Remove の事実に `RemoveUntilReady` を足し、Ready の後に K1a の閉じる規則「遅らせた Remove が効く」で効く。(a) は K1a の受理の拒否の経路のまま行を記録する。(b) は API の時点の閉じ（`CloseTogether`、組は `NecessaryAlways` で繋がらない子孫）。(c) は K1a のまま。(d) は需要の見直しで締切を越えた個体を閉じず、Ready を固定する歩（`Stabled` の成功の完了）で需要を数え、0 なら「取り下げ」で閉じる（K1a の完了の処理の中の閉じと同じ箇所） | `SceneKernel.cs:229-317`、`KernelGuards.RemoveMustWait`・`DeferredClosing`、`KernelRequests.cs:40-175`（`Resolve`・`Joinable`・`RecordDeferredRefusal`）・`KernelRequests.cs:205-223`、`SceneKernel.cs:1092-1100` |
  | Δ4 | 合流の条件の guard の行 1 つ（`Joinable`） | `KernelRequests.cs:156-166` |
  | Δ5 | 閉じた部分木を下る時に、drain で前進させてよい個体へ事実 `DrainDeferred`・`DrainRoot` を書き、閉じずに残す。効くのは K1a の閉じる規則「遅らせた Remove が効く」と同じ判定（`KernelGuards.DeferredClosing`。部分木のロード中の個体が全部 Active か終わりになった時に「親が閉じた」）で、閉じる規則は 2 つのまま | `SceneKernel.cs:466-536`、`SceneKernel.cs:835-850`、`KernelGuards.cs:288-360` |

- Δ5 の「締切を越えた群に居て Active の前の個体」の読み（B 適応。判定 C は AC-10 で `SceneDirector.TreeClosure.cs:540-597` と照らす）: drain で前進させるのは、群の根が実体のロードを始めていて、群の根が閉じた個体の真の子孫で、群の根が閉じていない個体だけにした（`SceneKernel.cs:502-520` の `DrainEligible`）。閉じた個体と同じ群の個体（閉じた個体自身の必須の子）、閉じた個体より上に根の在る群、根が先に閉じた群は、根か親が無いと前進できないので今の中核のまま閉じる。初めは「群の根が実体のロードを始めた」だけで読み、`explore-today:required`（失敗した根の必須の子が残り、L1 で止まる）と `explore-today:grid_line_req_req_a3`（閉じた A の下の B が、閉じた部分木の外に根を持つ群に居て止まる）が `FAIL` になったので、この読みに直した。
- 変種の除外は §5 の表の 2 行（S13、S5 の後半）だけで、偽の port の記録（群の根の `PhysicalLoad` の開始、`SceneState`）から読む（`tools/SceneKernelOfflineTests/KernelInvariants.cs:330-370`）。
- `K1B-ROW` の `EFFECTIVE`（AC-5 の (2)）: 14 行のうち `Δ6.a`・`Δ6.c` の 2 行は、使った台本の全部で `delta-Δ6` が `today` と同じ観測だった。B の判断:
  - `Δ6.a`（受理の時に親が Active なら子を今の中核のとおり始める）は、外した規則と入れた規則（K1a）が同じ振る舞いの行で、観測が変わりえない（`SceneKernel.cs:184-188` は事実を書かず、枠の guard は K1a の判定へ落ちる）。
  - `Δ6.c`（待っている子は親の部分木が閉じたら「親が閉じた」で閉じる）は、閉じる理由が K1a の部分木の閉じと同じで、行そのものは観測を変えない。`delta-Δ6` の違いは子を待たせた (b) を通ってだけ出る（`Δ6.b` の `EFFECTIVE` は 2 本）。この行を使う 2 本（`remove_deferred_closes_ondemand_subtree`・`addchild_waiting_parent_removed`）は、どちらも親が Active の前に閉じる形で、K1a の規則も子を親の Active まで待たせるので、違いが出えない。親が Active の後・Ready の前に閉じる形（(b) を通って違いが出うる）の台本は §5 に無く、比べていない。

### 6.3 実装結果

- この節は implementation head `aedd661c` の時点の記録である。外部実装レビュー（PR #318 のコメント 7906413105）の反映で生成の数と答えの数が変わった。変わった値は §6.4 にある。
- 作った物: §3 の責務マップのとおり。`Core/` に台本・観測・比べる関数・中核の adapter・写した 36 件と期待・K1b の台本（§5 の表の 30 本と D1 の golden）・生成した台本（`GeneratedCases.cs`）・自己検査の材料、Unity の側に Director の adapter と double と test、中核に `KernelContractVariant` と 5 つの Δ の切替、.NET に `k1a-copy`・`explore-today`・`gen-sync`・`gen-reach` の行と生成器（`KernelScriptGenerator.cs`）。README は `Tests/Scene/KernelComparison/README.md`（新）と `tools/SceneKernelOfflineTests/README.md`（K1b の行と「K1b の変種と生成」の節）。
- 生成した台本: 4 シナリオの遷移の種類 569 のうち 546 本を写した（`single` 71、`ondemand_exit` 152、`required` 111、`chain` 212）。本数の上限（63,157）で落とした種類は無い。写せなかった 23 種類は全部、`ScopeRelease` が処理待ちの間の `Add`・`Remove`（相手の段が `…/ScopeRelease`）で、`GeneratedCases.NotCompared` に「同期の段の間に入力が挟まる」と残した（比べていない）。
- Q19: 生成の中に「開始と `Complete` の間に別の入力が在る」候補が在る（上の 23 種類と、写せる候補を長い列から拾った種類）。そのため Q19 は無しにしない。B が「挟まっていても削る」誤りを生成器に入れて作り直した file で `gen-reach` を流し、`最後の歩の直前の中核の状態が、探索の経路と違う` で `FAIL` になる事を確かめた（作り直した file は戻した）。`gen-reach` は、狙った遷移の直前の中核の状態（`KernelSnapshot` の hash を `GeneratedTarget` に入れる）を、台本を再生した中核と比べる。§2.3 の「狙った遷移と行の記号まで実際に届く」を、届いた時点の状態まで含めて確かめる形にした（B 適応）。
- Q18: B が Δ1 の (d) を「Ready の時に需要を数えず、需要 0 の時点で閉じる」に変えた中核で `gen-sync` が `FAIL`（29 行目から食い違う）になる事を確かめた（中核は戻した）。
- Q5 の名指し: 限定 run の `K1B-Q1` で、静まりの `Q` を 1 にすると観測が変わる台本は 47 本（手で書いた台本と写した 36 件で 18 本、生成した台本 29 本）。D1 の 1 本目の `single_lifecycle` を名指しにし、既定の `Q` と `Q`=12 で比べる自己検査 `K1B-SELF frames_default_vs_12` を足した（`KernelComparisonSelfTests.FramesDefaultVs12`）。
- AC-4 の (8): `K1B-SELF drain_waits_for_subtree`（`Core/KernelSelfChecks.cs`）。`parent_remove_siblings_one_active` の `Remove(P)` までを today で流し、D の `Stabled` を返し、E の実体のロードを終えるまで D の `LogicExit` が始まらず、E の論理の段の成功の歩で始まる。
- 生成した台本の写しの B 適応: 台本は UI を付ける（`WithUi` = 真）。同期の段を `ScopeRelease` だけにするためで、§2.3 の「UI を付けない台本の `ViewIn`・`ViewOut`」の写しは起きない。`gen-sync` の比べ方は改行を LF に揃えた一致（checkout の改行の設定で byte が変わるため）。候補は探索の幅優先の木の経路で、同じ状態に後から着いた経路は含まない（README）。
- その他の B 適応: 論理の段の `Arm` の「決着するまで保持」は、両方の adapter で、`Initialize` の後の閉鎖の確認を通った後（`OnLoaded` の入口）に出す（`KernelDriver.cs` の `StartStage`）。`PhysicalStarted`（締切の事実）は既定の中核では書かない（K1a の状態の数を変えないため。AC-1 の (6)）。
- 確かめた事（implementation head の working tree。commit の前の最後の変更は comment と README だけ）:
  - .NET の引数なしの run 1 回: 191 件全部 `PASS`（K1a の 96、`explore-today` 57、`k1a-copy` 36、`gen-sync`・`gen-reach`）、`INCOMPLETE` 無し、全体 510.1 秒、exit 0。`explore-today` の和は 227 秒。
  - AC-1 の (6) の B の run（判定の入力ではない）: base `5c35a1a7` の別の worktree で同じ 96 件を `--only` で流し、所要を除いて 96 行が全部同じ（`states=`・`transitions=`・`c1=`・goals）。
  - AC-1 の静的な条件: (1) の差分の file は Kernel・KernelComparison・SceneKernelOfflineTests・本書だけ、(2) 0 件、(4) 0 件、(5) `netstandard2.1`・`LangVersion` 9.0 の一時の csproj（repo の外）で build 成功、`Kernel/` の `#if` 0 件。
  - `pwsh tools/docs-audit.ps1`: errors 0（warnings 6 は他の HANDOFF の harvest の頃合い）。`pwsh tools/contract-audit.ps1`: errors 0・warnings 0。
  - Unity の限定 run（`-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'`、見張り付き、自然終了で強制停止なし）: 1,232 件全部 Passed、step `passed`・exit 0。`K1B` の答えの行 38,556 行（612 本 × 7 組 × 9 種類）、`K1B-SELF` 2,464 行全部 PASS、`K1B-COST` の最大は 38 ms（`state_notice_vs_transition`）・89 frame（`remove_in_ready_notice_waits_for_ancestor`）、`K1B-ROW` は 14 行全部 1 本以上。
- 答えの概況（分類は判定 C。§2.4）: `today` で全部の種類が `MATCH` の台本は 2 本、`notice` を除いて全部 `MATCH` は 229 本（生成 195 本）。`notice` は 603 本で `MISMATCH` で、D1 の (d) の 1 項目（最初の PreLoading の通知のその場の状態）が全部の台本の最初の違いになる。`today` の `UNVERIFIED` は 7 本（`ancestor_with_own_demand_survives`・`child_end_restarts_parent`・`demand_lost_in_two_branches`・`demand_lost_together_withdraws_all`・`ondemand_child_starts_at_parent_active`・`reentry_follows_creation_order`・`release_failed_waits_children`）。
- 未検証: §5 の誤った実装の patch の run（AC-5 の (1)。判定 C）は、Q18・Q19 を除いて B は流していない。`Δ6.c` の `EFFECTIVE` は 0 本（§6.2 の判断）。

### 6.4 外部実装レビュー（7906413105、読んだ head `aedd661c`）の反映

外部実装レビューは阻害の指摘を 2 件（どちらも P1）出した。どちらも code と生成した台本で確かめ、指摘のとおりだった。凍結した §2.3 の中の実装の誤りなので、計画は変えずに B で直した。

- **P1-1: 必須の子の居ない台本に `Δ1.c` が付く。** `KernelGuards.RemoveMustWait` は「自分の Ready を待つ」（`RemoveUntilReady && !Ready`）と「必須の子として親を待つ」の OR で、`SceneKernel.Remove` はどちらで真になっても `Δ1.c` を記録していた。根 A への締切の後の 2 回目の Remove（`gen_single_046`）が `Δ1.c Δ1.ii` を狙いに持っていた。
  - 直し: 親を待つ側を `KernelGuards.RemoveWaitsForParent` に切り出し（`RemoveMustWait` の判定の論理は同じ）、`Δ1.c` はそれが真の時だけ記録する。既定の中核は行を記録しないので、振る舞いは変わらない（下の AC-1 の (6)）。
  - 検査: 自己検査 `row_delta1c_only_for_parent_wait`（Unity の `K1B-SELF` と .NET の `row-delta1c`）。根への 2 回の Remove では `Δ1.c` を記録せず、`remove_required_child_before_parent_ready` では記録する。
- **P1-2: `gen-reach` が `ScopeRelease` の解放の失敗と成功を取り違えても通る。** 狙いが `Complete ScopeRelease` の時、`gen-reach` は種類を判定せずに通していた。`gen_single_033`（失敗）と `034`（成功）は、直前の状態の hash も行の記号も同じで、生成器が失敗用の `Arm` を落としても `gen-sync` と `gen-reach` が通った。
  - 直し: 中核の adapter（`KernelDriver.SyncCompleted`）が、開始の中で終えた同期の段を「個体 段.結果」で終えた順に記録する（観測ではなく、比べない）。生成器は、狙いが同期の段の Complete の時に、`GeneratedTarget` の末尾へ `|sync=<削った Complete の 個体 段.結果 の列>` を書く。`gen-reach` は、最後の歩の中で adapter が終えた同期の段に、その列が同じ順で在る事（部分列）を確かめる。
- **誤りを入れて赤になる事の確かめ（B の確かめ。判定の入力ではない）:** (a) 生成器で失敗用の `Arm` を落として作り直した file: `gen-sync` は PASS、`gen-reach` は `gen_single_033`・`gen_required_059` で `最後の歩で同期の段が狙いのとおりに終わらない` の FAIL。(b) 中核で `Δ1.c` を無条件に記録: `row-delta1c` と `gen-sync` が FAIL。どちらも戻した。
- **生成し直した結果:** 遷移の種類 563 のうち 540 本を写した（前は 569 のうち 546 本）。減った 6 種類は、根の保留に誤って `Δ1.c` が付いて別の種類になっていた物で、本来の種類にまとまった。写せなかった 23 種類は前と同じ（`NotCompared`）。
- **確かめた事（この反映の working tree）:**
  - .NET の引数なしの run 1 回: 192 件全部 `PASS`（`row-delta1c` が増えた）、`INCOMPLETE` 無し、534.6 秒、exit 0。
  - AC-1 の (6) の B の確かめ: K1a の 96 件の行を、所要を除いて base `5c35a1a7` の run の行と照らし、96 行とも同じ。
  - AC-1 の (5): `netstandard2.1`・`LangVersion` 9.0 の一時の csproj で build 成功、`Kernel/` の `#if` 0 件。`pwsh tools/contract-audit.ps1`: 違反なし。`pwsh tools/docs-audit.ps1`: errors 0（warnings 6 は他の HANDOFF）。
  - Unity の限定 run（`-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'`、見張り付き、自然終了で強制停止なし）: 1,221 件全部 Passed、step `passed`・exit 0。`K1B` の答えの行 38,178 行（606 本 × 7 組 × 9 種類）、`K1B-SELF` 2,441 行全部 PASS、`K1B-ROW` は 14 行全部 1 本以上。`K1B-COST` の最大は 229 ms（`gen_required_053`）・89 frame（`remove_in_ready_notice_waits_for_ancestor`）。ms は .NET の全件の run と同時に流した時の壁時計で、前回の 38 ms より大きい。frame の最大は前回と同じ。
  - 行ごとの `EFFECTIVE`（その行を使った台本のうち、その Δ だけを入れた変種で today と観測が変わった本数）: `Δ1.i` 5、`Δ1.ii` 52、`Δ1.a` 19、`Δ1.b` 18、`Δ1.c` 16、`Δ1.d` 45、`Δ4` 28、`Δ5` 2、`Δ6.b` 2、`Δ6.d` 1、`Δ7.i` 19、`Δ7.iii` 23。`Δ6.a`・`Δ6.c` は前と同じく 0 本（§6.2 の判断のまま）。
  - 答えの概況: `today` で全部の種類が `MATCH` の台本は 2 本、`notice` を除いて全部 `MATCH` は 225 本（生成 191 本）、`notice` の `MISMATCH` は 597 本。`today` の `UNVERIFIED` は 7 本（§6.3 と同じ台本）。

### 6.5 外部実装レビュー（7912228616、読んだ head `d0011a67`）の反映

外部実装レビューは、前回の 2 件（§6.4）を解消と判断し、P2 を 1 件出した。code と生成した台本で確かめ、指摘のとおりだった。凍結した §2.3（「狙った遷移と行の記号まで実際に届く」）の中の実装の不足なので、計画は変えずに B で直した。

- **P2: `gen-reach` が最後の歩の相手を照らしていない。** 探索の遷移の種類は `Add` の相手の名前の段で分かれるが、`gen-reach` は最後の歩が `Add` である事しか見ていなかった（`Remove`・`Withdraw`・`AddChild`・`Complete` の相手の個体も同じ）。`gen_ondemand_exit_011`（最後が `Add(P)`）と `068`（最後が `Add(D)`）は直前の状態の hash（`52baba33b354f36c`）も行の記号（`Δ4`）も同じで、生成器が 068 の最後の歩を `Add(P)` に取り違えても通った。今の生成物では 2 本は正しく分かれていた。
  - 直し: 生成器は、探索の最後の入力（`Ev`）から、台本の歩への写し（`MapSteps`）とは別に相手を作り、`GeneratedTarget` の `state=` の後に `|on=<相手>` を書く（`Add` は名前、`AddChild` は `親>名前`、`Dispose` は `-`、他は世代つきの個体）。`gen-reach` は、実際に出した最後の歩の相手がそれと同じ事を確かめる。直前の状態の照合と `|sync=` の照合はそのまま。
- **誤りを入れて赤になる事の確かめ（B の確かめ。判定の入力ではない）:** 生成器で、最後の歩の `Add(D)`（D が子）を `Add(P)` に取り違えて作り直した file: `gen-sync` は PASS、`gen-reach` は 47 本で `最後の歩の相手が狙いと違う` の FAIL（`gen_ondemand_exit_068` を含み、`011` は含まない）。戻した。
- **生成し直した結果:** 540 本・563 種類・`NotCompared` 23 は §6.4 と同じ（変わったのは `GeneratedTarget` の `on=` だけ）。
- **確かめた事（この反映の working tree）:** .NET の引数なしの run 1 回: 192 件全部 `PASS`、554.3 秒、exit 0。K1a の 96 行は所要を除いて base の行と同じ。`contract-audit` 違反なし、`docs-audit` errors 0。Unity の限定 run（見張り付き、自然終了で強制停止なし）: 1,221 件全部 Passed、step `passed`・exit 0。答えの行・`K1B-SELF`・`K1B-ROW`・`EFFECTIVE` の数は §6.4 と同じ。`K1B-COST` の最大は 185 ms（`gen_chain_155`、.NET の run と同時の壁時計）・89 frame。

### 6.6 発見 C（§7.1、読んだ head `c83b6eef`）の阻害の指摘 F1〜F3 の反映

3 件とも §7.1 の「直し方」のとおり B 適応で直した（計画は変えない）。N1〜N3 は直していない。担当: Opus（K1a・A・前の B・発見 C と別の session）。独立性制約あり（同じ系列の別 session）。

- **F1（S13 の除外）:** 偽の port の個体に、需要が在から無へ変わったのを見た時に群の根が実体のロードを始めていたかの記録（`PortInstance.DemandLostPastDeadline`）を足し、S13 の除外はそれが真の個体だけにした（`tools/SceneKernelOfflineTests/KernelInvariants.cs` の `DemandLostAfterDeadline`・`TrackDemandLoss`）。需要は port の記録から数える（`KernelInvariants.HasDemand`。中核の印を読まない）。
  - B 適応（記録を取る時点）: 直し方の「各歩の後」で取ると、`explore-today:ondemand_exit`・`explore-today:chain` が S13 で `FAIL` になった。どちらも 1 つの歩の中の同期の連鎖（hook の受け手の `Remove` で必須でない子が閉じ、根の需要が消え、同じ歩で根が Ready に達する）で、歩の後の記録が Ready より遅れる。記録は、中核から port への呼び出し（段の開始・効果）のたびと歩の後に取る形にした（`FakeKernelPort.StartStage`・`Receive`・`AfterEvent`）。同じ呼び出しの中の締切と需要の消滅の前後は分けない（締切を越えた側に数える）。
  - B 適応（探索の鍵）: 2 つの欄（`HadDemand`・`DemandLostPastDeadline`）は探索の鍵に入る（`KernelExplorer` の除く欄に足さない。検査の答えを変える欄を鍵から外すと、同じ鍵に後から着いた経路の S13 の答えが先に着いた経路の記録で決まるため）。終わった個体では既定値へ戻す（`PortInstance.Canonicalize`）。既定の中核（K1a の 96 件）では記録を取らない（`Spec.Today` が偽なら何もしない）。
  - 鍵が変わったので、探索の幅優先の木の経路が変わり、生成した台本の 15 本（全部 `required_plain` の候補。id と `GeneratedTarget`（遷移の種類・`state=`・`on=`・`sync=`）は 540 本全部が前と同じ）の歩の列が変わった（多くは最初の `Add(P)` が `Add(C)` になった物）。`--write-generated` で作り直した（540 本・563 種類・`NotCompared` 23 は §6.4 と同じ）。
  - 誤りを入れて赤になる事（B の確かめ。判定の入力ではない）: 中核に「`today` の変種で、締切の前（`PhysicalStarted` が偽）に取り下げた個体の需要を残し続ける」誤り（`KernelInstance` に印を足し、`SceneKernel.Withdraw` で立て、`KernelRequests.HasDemand` が真を返す）を入れ、`--only explore-today:single --only explore-today:ondemand_exit` を流した。直した除外では 2 行とも `S13 需要の無い要求の持ち物が Ready に達した`（`A#0`・`P#0`。Add → Withdraw → PreLoad の成功）で `FAIL`。除外を前の式（`PastDeadline`）に戻すと同じ誤りで 2 行とも `PASS`（F1 の見逃し）。最後の code でもう一度流し、同じ `FAIL` を確かめた。中核は戻した。
- **F2（`Δ6.c` の `EFFECTIVE` 0 本）:** 手で書いた台本に `addchild_waiting_parent_removed_in_stabled` を足した（`Core/ComparisonCases.cs` の `K1b()`）。§6.2 の「観測が変わりえない」の判断は取り下げる。
  - 定義: P: 根、D: P, dem。UI: 無。Δ の印: Δ6。到達点: 最後の歩。
  - 歩: Add(P) → P の PreLoad を成功 → AddChild(P#0, D) → P の実体のロードを成功 → P の論理の段を成功（P は Active、`OnStabled` は始まって保持）→ Remove(P#0) → Flow。
  - 見る事: 受理の時に親が Active の前なので Δ6 の (b) で D は親の Ready を待ち、親が Active の後・Ready の前に閉じた時に (c) で「親が閉じた」で閉じる。.NET の `--dump-kernel` で、`today` は D が段を持たずに `ParentClosed` で終わり（行 `Δ1.b Δ1.ii Δ6.b Δ6.c`）、`delta-Δ6` は D が P の Active で PreLoad を始め、`Remove(P)` で PreLoad の取消（`cancel`）と出口の段（`stage`）が出る。
  - AC-8 の照合の対象に入れる（§5 の台本の表の (b) に加わる 1 行として読む）。
  - Unity の限定 run で `K1B-ROW Δ6.c scripts=3`、`K1B-ROW Δ6.c EFFECTIVE addchild_waiting_parent_removed_in_stabled`。`Δ6.a` は前と同じく 0 本（§6.2 の判断のまま。§7.1 で妥当とされた）。
- **F3（golden の種類の不足）:** `Golden()` に §5 の golden の表の残りの 7 種類を足した（`Core/ComparisonCases.cs`。期待は表の出どころの言明を、台本の歩ごとの `TraceView` の述語に起こした物）。どの種類にも 1 本以上が在る。

  | id | 種類 | 台本 | 期待（歩は台本の番号、0 から） |
  |---|---|---|---|
  | `golden_transition`・`golden_notice` | `transition`・`notice` | `single_lifecycle` | 前のまま |
  | `golden_stage` | `stage` | `auto_ancestor_child_preload_order` | 歩 0 の段は P の PreLoad だけ、歩 1 に D の PreLoad が始まり P の実体のロードは始まらない、歩 2 で P の実体のロードが始まる |
  | `golden_pending` | `pending` | 同上 | 歩 0 は `P#0.PreLoad` だけ、歩 1 は `D#0.PreLoad` だけ、歩 2 は空 |
  | `golden_lifecycle` | `lifecycle` | `load_failure_then_release_failure` | 歩 4 までに A#0 は scope を作り、Ready に達さず、終わりは `ReleaseFailed` 1 つ。歩 5 でも個体は A#0 だけ |
  | `golden_outcome` | `outcome` | 同上 | 歩 4 で要求は `NotReady(Failed)+RF`、歩 5 で次の Add は `Rejected`（個体なし） |
  | `golden_quarantine` | `quarantine` | 同上 | 歩 3 で隔離なし、歩 5 で `A` が隔離 |
  | `golden_cancel` | `cancel` | `preload_cancel_runs_cleanup` | 取消は全体で `A#0:PreLoad` の 1 つで歩 1（取り下げ）に在る、歩 2 で最後に始まった段が `PreLoadExit`、歩 3 で A#0 は終わる |
  | `golden_script` | `script` | `required_stabled_awaits_own_removal` | `script` は全体で `Stopped` の 1 つで、最後の歩（2）の静まりに在る |

  - `golden_script` の出どころは `05-scene.md:815-818`（§5.14 の「hook の中からの要求」。自分の個体の Ready に依存する完了を await すると止まる）。
  - Q7 の名指し `K1B-SELF golden_lifecycle` が在る。誤りを入れて赤になる事（B の確かめ。判定の入力ではない）: `DirectorDriver.EndName` を「`Failed` 以外を全部 `Removed`」にして `-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison.KernelComparisonSelfTests.Golden'` を見張り付きで流し、9 件のうち `golden_lifecycle` だけが `FAIL`（`期待と違う（歩 4）: A#0 は scope を作り、Ready に達さず、ReleaseFailed で終わる`）。戻した。
- 足した道具: `TraceView.PendingAll`・`CancelsOf`（`Core/KernelCopyExpectations.cs`）。README は `tools/SceneKernelOfflineTests/README.md` の変種の除外の文を直した。
- **確かめた事（implementation head の working tree）:**
  - .NET の引数なしの run 1 回: 192 件全部 `PASS`、`INCOMPLETE` 無し、573.5 秒、exit 0（`explore-today` 57 行、`gen-sync`・`gen-reach`・`row-delta1c` を含む）。
  - AC-1 の (6) の B の確かめ: base `5c35a1a7` の別の worktree の引数なしの run（96 件全部 `PASS`）の 96 行と、上の run の同じ id の行を所要を除いて照らし、96 行とも同じ（`states=`・`transitions=`・`c1=`・goals）。
  - `pwsh tools/contract-audit.ps1`: 違反なし。`pwsh tools/docs-audit.ps1`: errors 0（warnings 7。本書の 1 件は §7 と §8（対象外）が両方埋まっているという harvest の頃合いの警告で、他の 6 件は他の HANDOFF）。
  - Unity の起点 filter の run（`-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison|OneStarMaker.Tests.SceneSystem.SceneLifecycleManagerTests'`、見張り付き、自然終了で強制停止なし）: 1,260 件全部 Passed、step `passed`・exit 0。`K1B` の答えの行 38,241 行（607 本 × 7 組 × 9 種類）、`K1B-SELF` 2,450 行全部 PASS（golden 9 本を含む）、`K1B-ROW` は 14 行全部 1 本以上。`K1B-COST` の最大は 214 ms（`gen_chain_107`、.NET の run と同時の壁時計）・89 frame（`deferred_removes_close_from_top`）。
  - `EFFECTIVE` の本数: `Δ1.i` 5、`Δ1.ii` 51、`Δ1.a` 17、`Δ1.b` 19、`Δ1.c` 14、`Δ1.d` 43、`Δ4` 28、`Δ5` 2、`Δ6.b` 3、`Δ6.c` 1、`Δ6.d` 1、`Δ7.i` 19、`Δ7.iii` 23。`Δ6.a` は 0 本。§6.4 から変わった `Δ1` の 4 行は、作り直した生成の台本の歩の列が変わった分である。
  - 答えの概況: `today` で全部の種類が `MATCH` の台本は 2 本、`notice` を除いて全部 `MATCH` は 220 本（生成 185 本）、`notice` の `MISMATCH` は 598 本。`today` の `UNVERIFIED` は 7 本（§6.3 と同じ台本）。足した台本の `today` は `notice` の 1 項目（D1 の (d)）を除いて全部 `MATCH`。
- 未検証: §5 の誤った実装の patch の run（判定 C）。

### 6.7 判定 C（§7.3、読んだ head `f1a8fc77`）の阻害の指摘 J1・J2 の扱い

J2 は §7.3 の「直し方」のとおり B 適応で直した（計画は変えない）。J1 は §2.5 のとおり予算を減らさずに止め、所要の内訳を下に記録して Phase A へ戻す（その後、owner の A3 後の例外承認 E1（§2.5）で Phase A へ戻さず、B で CI の job を分けた。§6.8）。担当: Opus（K1a・A・前の B・発見 C 2 回・判定 C と別の session）。独立性制約あり（同じ系列の別 session）。

- **J2（Remove の結果の key の振り方）:** 中核の adapter の `DoRemove` が、`DoAdd` と同じく `SceneKernel.Remove` を呼ぶ前に席（key）を取り、戻った後に結果を入れる（`Core/KernelDriver.cs` の `DoRemove`）。段の開始で Remove を出して保持する `RemoveToHold` も、同じ「戻った後に振る」形だったので、`DoRemove` を通す形にした（Director の adapter は、こちらも `DirectorDriver.DoRemove` で呼ぶ前に振る）。中核が個体を知らない時（`Remove` が null。台本の歩は在る個体だけを指すので今は起きない）は、中核が何も処理しないので後ろに席は増えず、取った席を戻す。
  - 確かめた事: .NET の `--dump-kernel preunload_awaits_parent_removal today` で、外側の `Remove(D#0)` が `x0`、hook の `Arm` が出す `Remove(P#0)` が `x1` になった（直す前は逆）。`preunload_awaits_sibling_removal` も外側の `Remove(P#0)` が `x0`。
  - Unity の限定 run（`-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'`、`tools/Harness/watch-unity-run.ps1` 越し、自然終了で強制停止なし、`35ce0553` と同じ working tree）: 1,230 件全部 Passed、step `passed`・exit 0。`K1B` の答えの行 38,241 行（607 本 × 7 組 × 9 種類）、`K1B-SELF` 2,452 行全部 `PASS`、`K1B-ROW` 14 行、`K1B-COST` 607 本。2 本の `outcome` は 7 組全部で `MATCH`（直す前は today・default が `MISMATCH`）。today の `MISMATCH` は 2,532 行で、判定 C の 2,534 行から J2 の 2 行だけ減った（件数の照合。行ごとの照合は判定 C）。
  - .NET の引数なしの run 1 回（同じ working tree）: 192 件全部 `PASS`、`INCOMPLETE` 無し、579.1 秒、exit 0。`pwsh tools/contract-audit.ps1`: 違反なし。
- **J1（CI の所要。予算は減らしていない）:** 3 つの job は同じ code（`24649360..dde25a31` の差分は本書だけ）で、2026-12-21 の 14:27〜15:02（UTC）に別々の runner で並んで走った。job の上限は `timeout-minutes: 30`（`.github/workflows/offline-checks.yml:83`）。落ちた 2 つは、`Run SceneKernelOfflineTests` の step が上限で取り消された（`The operation was canceled.`）。内訳（秒。検査の行の `seconds=` の和。行に `seconds=` の無い検査は 0.1 秒未満）:

  | 区分 | 件数 | 成功 156847392848（`24649360`） | 落ちた 156850433146（`4b68e237`） | 落ちた 156850954568（`dde25a31`） | 手元（`35ce0553`） |
  |---|---|---|---|---|---|
  | job の全体 | | 18 分 58 秒 | 30 分 05 秒（取消） | 30 分 04 秒（取消） | |
  | checkout・setup-dotnet | | 11 | 14 | 14 | |
  | build（step の開始から最初の行） | | 19 | 20 | 22 | |
  | `key`・`case`（K1a） | 24 | <1 | <1 | <1 | <1 |
  | `hazard`（K1a） | 15 | 8.0 | 13.3 | 13.3 | 5.3 |
  | `explore`（K1a） | 57 | 562.1 | 1,033.0 | 1,049.3 | 303.7 |
  | `k1a-copy` | 36 | <1 | <1 | <1 | <1 |
  | `explore-today` | 57 | 532.0 | 20 本で 636.0（取消） | 20 本で 648.5（取消） | 269.9 |
  | `gen-sync`・`gen-reach`・`row-delta1c` | 3 | <1 | 未着 | 未着 | <1 |
  | 検査の全体（`TOTAL`） | 192 | 1,102.5 | 未着 | 未着 | 579.1 |

  - 落ちた 2 つでは、どの検査も成功の job の 1.84〜1.88 倍かかった（`explore` の 57 本の和で 1.84 倍・1.87 倍、両方が終えた `explore-today` の 20 本の和で 1.85 倍・1.88 倍）。検査の種類による偏りは無く、runner の速さの違いと読める〔推論。runner の性能は記録に無い〕。
  - 取り消された時に走っていたのは、2 つとも `explore-today:chain_plain`（成功の job で 55.0 秒）。残りの 37 本は成功の job で 187.8 秒。成功の job の検査の全体（1,102.5 秒）を 1.86 倍すると約 2,050 秒（約 34 分）で、setup と build を足すと上限の 30 分を越える。成功の job の余りは約 11 分だった。
  - 長い検査（成功の job）: `explore-today:siblings` 159.3、`explore:incremental` 135.6、`explore:chain_plain` 98.6、`explore:chain` 78.3、`explore-today:chain` 63.3、`explore-today:chain_plain` 55.0、`explore-today:incremental` 52.6、`explore:siblings` 42.1。K1a の `explore` と K1b の `explore-today` がそれぞれ全体の約半分で、どちらも 1 本の job の中で順に流れる。
  - B は CI の上限・探索の予算・シナリオ・job の分け方を変えていない（§2.5）。どれにするかは Phase A が決め、owner が凍結する。
- 未検証: 判定 C の取り直し（限定 run と patch の run。§0 の票の (4)）。PR head の CI（push は進行役）。

### 6.8 J1 の直し（§2.5 の E1。CI の job の分割）

E1 のとおり、`SceneKernelOfflineTests` の CI を 2 つの job に分けた。予算・シナリオ・検査の集合と中身・各 job の上限（30 分）は変えていない。J2 の直し（`35ce0553`）はそのまま。担当: Opus（K1a・A・前の B・発見 C 2 回・判定 C・J2 を直した B と別の session）。独立性制約あり（同じ系列の別 session）。

- **分け方:** 検査の id の接頭辞で 2 つの群に分ける（`tools/SceneKernelOfflineTests/Program.cs` の `GroupOf`）。`k1a` は `key:`・`case:`・`hazard:`・`explore:`（K1a の 96 件）、`k1b` はそれ以外（`k1a-copy:`・`explore-today:`・`gen-sync`・`gen-reach`・`row-delta1c` の 96 件）。群は id から決まる関数なので、どの検査もちょうど 1 つの群に入る。切る所を K1a と K1b の境にしたのは、§6.7 の内訳で 2 つの所要がほぼ半分ずつ（成功の job で `explore`・`hazard` の 570 秒、`explore-today` の 532 秒）で、`gen-sync` が同じ run の `explore-today` の探索の結果を使う（別の群に置くと探索を 2 回する）ためである。
- **program の引数（足した物）:** `--group k1a|k1b` は `Want` に群の条件を足す（`--only` と併せれば両方の条件）。`--list` は `Want` が選んだ id を出して検査を流さず、終了コード 0 で終わる。他の値の `--group` は使い方を出して 2 で終わる。引数なしの run は `Want` が前と同じく全部を選ぶので、振る舞いは変わらない（そのため .NET の引数なしの run は流していない。§0 の票の必要な権限）。
- **workflow:** `.github/workflows/offline-checks.yml` の `dotnet-offline-tests` の matrix の `project` から `SceneKernelOfflineTests` を外し、`include` で `group: k1a`・`group: k1b` の 2 つの組を足した。run の step は `matrix.group` が在る時だけ `-- --group <群>` を付ける。job の名前は `dotnet-offline-tests (SceneKernelOfflineTests, k1a)`・`dotnet-offline-tests (SceneKernelOfflineTests, k1b)` になる（他の 5 つの project の job の名前は変わらない）。この名前を必須の check にしている設定は無い（`develop` の branch protection は無く、ruleset `OSMFrameworkBranchRules` の rule は deletion・non_fast_forward・pull_request だけ）。`timeout-minutes: 30` は変えていない。
- **全部の検査がちょうど 1 回流れる事の確かめ（この commit の working tree、Release の build）:**
  - `--list` の 192 件（引数なしで選ばれる id）と、`--list --group k1a` の 96 件・`--list --group k1b` の 96 件の和集合が一致し、2 つの群の重なりは 0 件。
  - 2 つの群を実際に流し（`--group k1a`、続けて `--group k1b`）、出た `PASS`・`FAIL`・`INCOMPLETE` の行の id の和（192 件、重なり 0）が引数なしの `--list` の 192 件と一致した。各群の行の id は、その群の `--list` と一致した。
  - 結果: `k1a` は 96 件全部 `PASS`、283.3 秒、exit 0。`k1b` は 96 件全部 `PASS`（`gen-sync` は scripts=540 kinds=563、`gen-reach`・`row-delta1c` を含む）、265.2 秒、exit 0。
- **各 job が収まる見込み:** §6.7 の成功の job の検査の和を群で分けると、`k1a` は約 570 秒、`k1b` は約 533 秒。落ちた runner の倍率（最大 1.88 倍）を掛けると 1,072 秒・1,002 秒で、setup と build（約 35 秒）を足して約 18.5 分・17.3 分。成功の job の値の 2 倍（1,140 秒・1,066 秒）でも、setup と build を足して 20 分未満で、上限の 30 分に収まる〔推論。CI の実測は push の後の PR head で判定 C が見る〕。
- **AC-1 の (1):** E1 が workflow の file を名指すので、差分の file の一覧に `.github/workflows/offline-checks.yml` が加わる（§2.5 の E1 の「この承認から導かれる読み」）。他に足した file は `tools/SceneKernelOfflineTests/` の `Program.cs`・`README.md` で、許された置き場所の中である。
- 確かめた事: Release の build は警告 0・エラー 0。`pwsh tools/contract-audit.ps1`: 違反なし（errors 0・warnings 0）。`pwsh tools/docs-audit.ps1`: errors 0（warnings 7。本書の 1 件は §7 と §8（対象外）が両方埋まっているという harvest の頃合いの警告で、他の 6 件は他の HANDOFF）。Unity は流していない（Unity の assembly に入る file を変えていない）。
- 未検証: PR head の CI の 2 つの job の結果（push は進行役、判定は判定 C）。判定 C の取り直し（限定 run と patch の run）。

## 7. Phase C

### 7.1 発見 C（1 回目。読んだ implementation head `c83b6eef`、base `5c35a1a7`）

- 種別: 発見 C（構造・契約のレビュー）。GO 判定はしない。担当: Opus（K1a・A・B と別の session）。独立性制約あり（同じ系列の別 session。共通の盲点がありうる）。
- 入力: `git diff 5c35a1a7 c83b6eef` の完全 diff（47 file）、本書の §0〜§6、`05-scene.md` と base の `SceneDirector.*.cs` の該当の行。evidence bundle は未生成（発見 C は commit で固定した diff を読む）。PR #318 の新着は、外部実装レビュー 7912228616（§6.5 で反映済み）より後に無い事を確かめた。
- 開始の照合: 渡された SHA `a893c84d` = HEAD、作業ツリーは clean、`c83b6eef` は HEAD の祖先で `c83b6eef..HEAD` の差分は本書だけ、PR の状態ブロックの `引き継ぐ commit`・implementation base / head は §0 と一致。
- 機械検査: `pwsh tools/contract-audit.ps1`（違反なし、exit 0）。AC-1 の (2)（`rg -n "SceneSystem\.Kernel" …` 0 件）、(4)（`KernelComparison/` の初期化の属性 0 件、`Core/` の Unity・UniTask・NUnit の参照と `#if` 0 件）、(5) の `Kernel/` の `#if` 0 件を grep で確かめた。(1) の file の一覧は Kernel・KernelComparison（folder の `.meta` を含む）・`tools/SceneKernelOfflineTests/`・本書だけ。Unity と .NET の run はしていない（発見 C の範囲外）。
- 構造適合: 責務マップ（§3）の file の置き場所・依存・asmdef は計画どおり（新しい asmdef なし、`Core/` は Unity に依らず .NET へ link、Director の adapter は公開の継ぎ目 `SceneLoadGates`・`UnitySceneUnloadAction`・`OnSceneEvent`・`SceneBase.Lifecycle`・`ISceneInstance.Sequence` だけを使う）。行数は `DirectorDriver.cs` が予想 500 に対して 915、`SceneKernel.cs` が予想 1,060 に対して 1,196。どちらも §3 の判断（Director を台本で動かす 1 つの変わる理由、pump の規律の 1 つの理由）のままで、増えた分は台本の歩・観測の写しと変種の分岐で、独立して変わる理由は混ざっていない。分けない。既定の中核の振る舞い（I1 の (b)(c)）は、足した分岐が全部 `_variant` の偽か、変種だけが書く欄の既定値で短絡する事を読んで確かめた（`SceneKernel.cs` の `Remove`・`CloseDescendants`・`MarkClosed`・`ApplyCompletion`・`StepUp`、`KernelGuards.CanTakeSlot`・`CanStartPhysicalLoad`・`DeferredClosing`、`KernelRequests.Resolve`・`Joinable`）。
- §6 の B 適応と判断の読み:
  - D2 の Δ5 の読み（`DrainEligible`）: `SceneDirector.TreeClosure.cs:529-597` の drain（部分木の全部の世代が Active か終端になるまで待ち、Active で所有の無い世代を `ParentRemoved` で外す）と矛盾する箇所は code の読みでは見つからなかった。読みが今の Director を写し損ねていれば `today` の `MISMATCH` に出るので、判定 C の AC-6 の分類で扱う（阻害にしない）。
  - `Δ6.a` の `EFFECTIVE` 0 本: 妥当。`WriteAcceptanceFacts` は (a) で事実を書かず、枠の guard は K1a の判定へ落ちるので、外した変種と入れた変種で同じ規則である。
  - `Δ6.c` の `EFFECTIVE` 0 本: 妥当でない（下の F2）。
  - 生成の写し（`MapSteps`）、§6.4 の 2 件と §6.5 の 1 件の直し: 読んだ範囲で誤りは無い。`Withdraw` の写しの 0 件目は、探索の `DoWithdraw`（`PendingRequests[0]`）と中核の adapter（受理の順で最初の未決着）で同じ要求を指す。
- 誤った実装の patch の言明の読み（§5。Unity は使っていない）: Q1〜Q4・Q17 は `DiffInjection` と `Unverified` の比べ方、Q5 は `FramesDefaultVs12`、Q6 は `Naming`、Q16 は `golden_notice`、Q12 は `KernelSelfChecks.DrainWaitsForSubtree`（歩 8 から最後の前までの D の `LogicExit` を見る）、Q8〜Q11 は `RowSummary` の台本ごとの `EFFECTIVE` の行（名指しの台本は、それぞれ狙う行だけを使い、patch で `delta-<Δ>` と `today` が同じになる）、Q18・Q19 は `gen-sync`・`gen-reach` で、誤りを入れる所から assert までの経路が在る。Q13〜Q15 は経路が在り、赤にならない理由を code で示せないので、判定 C の patch の run に残す。**Q7 は名指しの検査 `K1B-SELF golden_lifecycle` が code に無い（F3）。**

**阻害の指摘（B へ戻す）**

| # | 指摘 | 違反する凍結条件 | 一次証拠 | 直し方（B 適応） |
|---|---|---|---|---|
| F1 | S13 の除外が、`explore-today` で S13 を全部外している。`DemandLostAfterDeadline` は「群の根が実体のロードを始めた」だけを見て、§5 の除外の表の「その後に需要が 0 になった」を見ない。S13 が当たる個体は定義の持ち物でない個体（根か `OnDemand` の子。`KernelDefinitions.IsOwnedByDefinition`）で、どれも自分が群の根であり、Ready に達した時は必ず自分の実体のロードを始めている。だから除外の条件は today の S13 の全部の個体で真になり、「Δ1 を外した時は S13 を当てない」と同じになる。中核の需要の数え（`KernelRequests.HasDemand`）が締切の前に誤って需要を残す誤りを入れても、`explore-today` の S13 は赤にならない | §2.1 の I4 の探索した境界（「除外は検査の記号と、除く個体の条件で書き、『この Δ の時は検査を当てない』の形にしない」）と I4 の (c)、§5 の変種の除外の表の S13 の行。そのため AC-2 の (2) の `PASS` が凍結した除外の下の `PASS` にならない | `tools/SceneKernelOfflineTests/KernelInvariants.cs:345-346`（除外）・`:385`（S13 の判定）、`KernelDefinitions.cs:141-142` | 偽の port の記録から、需要が 0 になった時点（各歩の後の `HasDemand` の真から偽への変化）に群の根が `PhysicalLoad` を始めていたかを個体ごとに記録し、それが真の個体だけを外す。直した後、`explore-today` の 57 行と、Ready の前に需要が消える誤りを入れて S13 が赤になる事を B が確かめる |
| F2 | `Δ6.c` を `EFFECTIVE` 0 本のまま「観測が変わりえない」とした判断が成り立たない。§6.2 は「親が Active の後・Ready の前に閉じる形（(b) を通って違いが出うる）の台本は §5 に無く、比べていない」と書き、違いの出る形を自分で挙げている。code でもその形で違いが出る: P の論理の段の前に `AddChild(P, D)`（`Δ6.b` で D は P の Ready を待つ）→ P を `Stabled` の開始まで進めて保持 → `Remove(P)`。`today` では D は枠の前（`Slot`）のまま `DeferRemoveUntilReady` の (b) で「親が閉じた」で閉じ（`MarkClosed` が `Δ6.c` を記録）、段を持たない。`delta-Δ6`（K1a の枠の guard）では D は P の `Published` で枠を取り PreLoad を始めているので、同じ閉じで PreLoad の取消が出る（`stage`・`cancel` の種類で違う） | AC-5 の (2)（行の規則を使っても観測が変わりえない場合だけ、`EFFECTIVE` の台本の代わりに理由を書ける） | `SceneKernel.cs:172-223`（受理の事実）・`:289-321`（(b) の閉じ）・`:546-551`（`Δ6.c` の記録）、`KernelGuards.cs:21-52`（枠の guard。K1a の判定は `:48`）、`KernelInstance.cs:8-15`（`Published`） | 上の形の台本（P: 根、D: P, dem。`Remove(P)` の代わりに P の `OnStabled` の失敗でもよい）を手で書いた台本に足し、§6 に定義・歩・到達点を書く（AC-8 の照合の対象に入れる）。`K1B-ROW Δ6.c EFFECTIVE <台本>` を出す |
| F3 | golden の表（§5）の 6 行のうち、2 行（`transition`・`notice`、台本 `single_lifecycle`）しか作っていない。`stage`・`pending`（`auto_ancestor_child_preload_order`）、`lifecycle`・`outcome`（`load_failure_then_release_failure`）、`cancel`（`preload_cancel_runs_cleanup`）、`quarantine`（`load_failure_then_release_failure`）、`script`（`required_stabled_awaits_own_removal`）の golden が無い。Q7 の名指し `K1B-SELF golden_lifecycle` も無いので、Q7 の patch は名指しの検査が在らず赤にできない | AC-4 の (5)（「観測の種類ごとに 1 本以上」）、AC-5 の (1)（Q7） | `unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/Core/ComparisonCases.cs:243-269`（`Golden()` は 2 件）、`KernelComparisonSelfTests.cs:22,160-168` | §5 の golden の表の残りの行を、表の出どころ（既存の test の言明・契約の行）から期待の列に起こして `Golden()` に足す。`lifecycle` の golden の id は `golden_lifecycle` にする（Q7 の名指し）。どの種類にも 1 本以上が在る事を §6 に書く |

**後続・判定 C への入力（阻害にしない）**

- N1（判定 C の AC-6・AC-7 の (1)）: Δ5 を外した変種で drain を待つ個体（`DrainDeferred`）は閉じていないので、`IsLeaving` に当たらない。親の個体を指した `AddChild(<drain を待つ個体>, n)` は受理されうる。今の Director が閉じ始めた部分木の個体への受理を拒むなら、`today` の `MISMATCH` に出る。原因 1 か 2 の分類の時に、この経路を見る。
- N2（判定 C の AC-6）: 名前だけの `Add` が、旧い世代が外れる途中の親の名前の次の世代を自分で作った時、変種は `Δ7.i`（`parentCreated`）を当て、`Δ6.d` を当てない（`SceneKernel.cs:198-213`）。§2.3 の表はこの重なりの優先を書いていない。そういう台本で `today` が `MISMATCH` なら、原因 1（表の写し損ね）として記録する。
- N3（F1 と同じ所で直してよい。阻害にしない）: S5 の後半の除外（`Draining`）は、親が閉じた時点の自分の状態でなく今の状態で締切を見る。閉じた時点で締切の前の個体は閉じた時の `CheckState` で S5 に当たるので、見逃しの経路は見つからなかった。

- 巡: B と発見 C の差し戻しの 1 巡目（上限 4 巡。最初のレビューは数えない）。判定 C と全回帰ゲートは、直した head の発見 C（修正差分だけを読む）が阻害なしになるまで始めない。

### 7.2 発見 C（2 回目。差し戻しの 1 巡目の修正差分。読んだ implementation head `f1a8fc77`、前の head `c83b6eef`）

- 種別: 発見 C（修正差分の確認）。GO 判定はしない。担当: Opus（K1a・A・B・差し戻しの B・1 回目の発見 C と別の session）。独立性制約あり（同じ系列の別 session。共通の盲点がありうる）。
- 入力: `git diff c83b6eef f1a8fc77`（7 file）、本書の §0〜§8（§7.1・§6.6 を先に）、修正が触る範囲の既存の code（`KernelInvariants.HasDemand`・`PastDeadline`・S13 の判定、`FakeKernelPort` の要求の記録、`ComparisonCases.S`、`KernelComparisonSelfTests.Golden`、golden の表の出どころの test）。evidence bundle は未生成（commit で固定した diff を読む）。
- 開始の照合: 渡された SHA `24649360` = HEAD、作業ツリーは clean、`f1a8fc77` は HEAD の祖先で `f1a8fc77..HEAD` の差分は本書だけ、`c83b6eef` は `f1a8fc77` の祖先、PR の状態ブロックの `引き継ぐ commit`・implementation base / head は §0 と一致。PR #318 の新着は 7912228616 より後に無い。
- 機械検査: `pwsh tools/contract-audit.ps1`（違反なし、exit 0）。変えた Unity 側の `.cs` 2 つは先頭が `#nullable enable`。生成した台本の差分は歩の列だけで、540 本の id と到達点・UI・Δ の印・`GeneratedTarget` の行は `c83b6eef` と同じ（両方の版の行の hash で照らした）。Unity と .NET の run はしていない（範囲外）。
- 指摘の閉じ:
  - **F1: 閉じた。** 除外は `x.DemandLostPastDeadline` だけを見る（`KernelInvariants.cs:350`）。記録は port の要求の記録（`PendingRequests`・`HoldsReadyRequest`・閉じていない子の需要。`KernelInvariants.HasDemand`）の在から無への変化で、その時の群の根の `PhysicalLoad` の開始を見る（`TrackDemandLoss`）。port の要求の記録が減るのは決着の効果（`FakeKernelPort.OnRequestSettled`、`Receive` の中）と子の閉じ（同じく `Receive`）で、締切を作る `PhysicalLoad` の開始は別の `StartStage` の呼び出しなので、`Receive`・`StartStage` の後ごとに取る記録は締切と需要の消滅の前後を取り違えない。締切の前に取り下げて決着した個体は印が立たないので、§7.1 の「締切の前に誤って需要を残す中核」は S13 で `FAIL` になる経路が在る（B の確かめと同じ結論を code で読んだ）。記録の欄は探索の鍵に入り（答えを変える欄を鍵から外さない理由は §6.6 のとおり）、既定の中核（`Spec.Today` が偽）では何もしないので K1a の 96 件に届かない。除外を狭めただけなので、前の head より見逃しが増える方向の変化は無い。
  - **F2: 閉じた。** `addchild_waiting_parent_removed_in_stabled` は §6.6 の定義（`dem` = P: 根、D: P, dem）、歩（Add(P) → P の PreLoad → AddChild(P#0, D) → P の実体のロード → P の論理の段 → Remove(P#0) → Flow）、Δ の印 `Δ6`、到達点（`S` の既定で最後の歩）、UI 無と code（`ComparisonCases.cs:213-217`）が一致する。§6.2 の判断の取り下げも書かれている。AC-5 の (2) の `EFFECTIVE` は判定 C の run の行で確かめる。
  - **F3: 閉じた。** `Golden()` は 9 本で、§5 の golden の表の 9 種類に 1 本以上ずつ在る。期待はどれも表の出どころの言明を写している（`golden_stage`・`golden_pending` は `SceneFailureReclaimTests.cs:270-291` の「子の PreLoad の間、親は `PreLoaded`」、`golden_lifecycle`・`golden_outcome`・`golden_quarantine` は `ReclaimReleaseFailure_RequestsSettleWithCleanupFailure` の `ReleaseFailed`・`WhenReady` 偽・`CleanupFailure`・次の Add の `Rejected`（`ReleaseFailed`、個体なし）・factory 1 回、`golden_cancel` は `CleanupCanceledScene_CallsAfterUnLoad` の取消の後の `OnAfterUnLoaded`、`golden_script` は `05-scene.md` §5.14）。歩の番号は台本の歩（`ComparisonCases.cs:93-97`・`:153`・`:219`）と合う。Q7 の名指し `K1B-SELF golden_lifecycle` は `KernelComparisonSelfTests.Golden` の `GoldenIds` から出て、`DirectorDriver.EndName` の誤りが `Life` の `end:` の列を変えると歩 4 の述語が偽になる経路が在る。
- 修正差分の新しい阻害の指摘: なし。
- 誤った実装の patch の言明の読み（修正が届く物だけ）: Q7 は上のとおり経路が在る。Q18 は生成の file を作り直したが `gen-sync` の経路は変わらない。Q14 は S13 の除外を狭めただけで経路は前と同じで、判定 C の patch の run に残す（Q13・Q15 も前と同じく残す）。他の言明は修正が経路に届かない。
- 後続・判定 C への入力: §7.1 の N1〜N3 のまま（修正は触っていない）。加えて N4（阻害にしない）: S13 の判定は `ReceiveCore` の中で、記録はその後に取るので、1 つの `Receive` の中で需要が消えて同じ呼び出しで Ready に達する経路が在れば、除外が遅れて S13 が誤って `FAIL` になる（見逃しではなく誤検出の向き）。今の探索では起きていない（§6.6 の 192 件 `PASS`）。
- 結論: 阻害なし。判定 C へ進める。
- 判定 C: §7.3（NO-GO）、取り直しは §7.5（GO）。全回帰ゲート: §7.6（通過）。

### 7.3 判定 C（implementation head `f1a8fc77`、base `5c35a1a7`）

- 種別: 判定 C。**NO-GO**。担当: 判断担当（前半・後半）と実行担当を別の session にした。どちらも Opus（K1a・A・B・差し戻しの B・発見 C 2 回と別の session）。独立性制約あり（同じ系列の別 session。共通の盲点がありうる）。
- 入力: 引き継いだ commit `dde25a31`（`f1a8fc77..dde25a31` は本書だけ）。判断担当が §5 の言明から書いた誤った実装の patch 21 本（Q1〜Q19、Q8b・Q9b）と、凍結した runlist（v1〜v3）。runlist の版の替えは、patch を戻した後の clean の判定が改行の stat の差で誤って止まった 2 回（v1 の Q13、v2 の Q14）の直しだけで、clean の条件は変えていない。止まった 2 つの run は判定から外して原記録として残し、v3 で流し直した。実行担当が流した生の出力だけを読んだ。evidence bundle はローカル固定済み（§0 の取得案内）。照合 script は使っていない（§2.0）。
- 開始の照合: 渡された SHA `dde25a31` = HEAD、作業ツリーは clean、`f1a8fc77` は HEAD の祖先、PR の状態ブロックは §0 と一致。PR #318 の新着は 7912228616 より後に無い。
- 実行したコマンド: .NET の引数なしの run（head）、base と head の `--only` 96 件、.NET の patch 5 本、Unity の限定 run `-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'`（見張り付き、自然終了）、Unity の patch 16 本（名指しの test の method に絞った filter）。

| AC | 判定 | 要点 |
|---|---|---|
| AC-1 | 満たす | (1) 47 file が全部許された置き場所。(2)(4) の検索 0 件。(3) K1a の AC-1 の (3)〜(7) が成り立つ。(5) 一時の csproj（`netstandard2.1`・`LangVersion` 9.0、Kernel の 10 file）が警告 0・エラー 0。(6) base と head の 96 行が所要を除いて全部同じで、全部 `PASS` |
| AC-2 | 満たす | 192 件全部 `PASS`、`INCOMPLETE` 無し、611.5 秒、exit 0 |
| AC-3 | 満たす | step `passed`・exit 0、XML 1,230 件・failed 0。答えの行 38,241 行（607 本 × 7 組 × 9 種類）に欠け 0、`K1B-COST` 607 本（最大 40 ms・89 frame）、`K1B-ROW` 14 行 |
| AC-4 | 満たす | `K1B-SELF` 2,452 行が全部 `PASS`（golden 9 本を含む） |
| AC-5 | 満たす | (1) patch 21 本の全部で名指しの検査が赤。patch なしの run では名指しの検査が全部 `PASS`、名指しの `EFFECTIVE` は 6 本とも在る。(2) 13 行に `EFFECTIVE` が 1 本以上。`Δ6.a`（0 本）は §6.2 の理由を code で確かめた（2 つの変種の規則がこの行で同じ。`SceneKernel.WriteAcceptanceFacts` の (a) の枝と `KernelGuards.CanTakeSlot:48`） |
| AC-6 | 分類は済み。原因 5 が在る | today の `MISMATCH` 2,534 行の全部に原因と根拠を付けた。原因 1 が 1,628 行、原因 3 が 904 行（`notice` の 598 行は全部、最初の PreLoading の通知のその場の状態の 1 項目）、**原因 5 が 2 行**（J2）、原因 2・4・6 は 0 |
| AC-7 | 満たす | 切替は表の行だけ、閉じる規則 2 つ・片付けの始まり 1 つのまま、adapter は表の継ぎ目だけ |
| AC-8 | 満たす | 台本 31 本・写した 36 件と期待は食い違い 0。比べる語彙に欄の無い項 3 つの読み（閉じた理由は要求の決着の理由、親子の結びは決着の観測、後ろから見る中核の項は AC-2 の (3) の対象の外）は bundle の `judge/verdict.md` |
| AC-9 | **満たさない** | PR head `dde25a31` の job（156850954568）が `The job has exceeded the maximum execution time of 30m0s`。同じ code の `4b68e237` も同じく 30 分。`24649360` は 19 分で成功 |
| AC-10 | 満たす（対象なし） | `Variants.Kept` は空、組は `today` |

**阻害の指摘（差し戻す）**

| # | 指摘 | 違反する凍結条件 | 一次証拠 | 直し方 |
|---|---|---|---|---|
| J1 | CI の `dotnet-offline-tests (SceneKernelOfflineTests)` が、PR head で 30 分の上限を超えて落ちた（同じ code の 3 回のうち 2 回） | AC-9。§2.5（CI の job が所要で落ちたら、予算を減らさずに止め、所要の内訳を記録して Phase A へ戻す） | job 156850954568・156850433146 の annotation。成功した job 156847392848 は 19 分、手元の引数なしの run は 611.5 秒 | §2.5 のとおり。B が所要の内訳を §6 に記録し、Phase A へ戻す |
| J2 | 比べる道具が、Remove の結果の key（`x<n>`）を 2 つの adapter で違う順に振る。中核の adapter は Remove が戻った後（`Core/KernelDriver.cs:185-191`）、Director の adapter は呼ぶ前（`DirectorDriver.cs:340-344`）。Remove の中で hook の `Arm` が出す Remove の key が入れ替わり、内容が同じ写しが `outcome` の `MISMATCH` になった | I3（道具の側の都合で答えを作らない）。§2.4 の原因 5 | 順序: `Flow` の後の `Remove(D#0)` → 中核の中で同期に D の `LogicExit` が始まり、その `Arm` が `Remove(P#0)` を出す → 中核の側だけ `Remove(P#0)` が `x0`。U0 の `preunload_awaits_parent_removal`・`preunload_awaits_sibling_removal` の today・default の `outcome` が歩 3 から `MISMATCH` で、key を除いた項は同じ | B 適応: `DoRemove` が、`DoAdd`（`KernelDriver.cs:176-183`）と同じく呼ぶ前に key を振る |

- J2 は AC-4 の自己検査が拾わない形（同じ adapter どうしの比較では key の振り方の違いが出ない）。最初の違いの位置しか数えていないので、他の台本で最初の違いの後に同じ入れ替わりが隠れている可能性は残る。
- 答えの表（AC-6）の要約と、形ごとの原因・根拠: bundle の `judge/verdict.md`・`judge/ac6-classification.tsv`・`judge/today-clusters.json`。主な物: 原因 1 は Δ7 の (i) の子の実体のロードの待ち（208 本）、Δ1 の (i)(ii)(c)(d)、Δ5 の drain の閉じる時点、Δ6 の (a) の Active の読み。原因 3 は実体の無い世代への unload、`PreUnloading`・`LoadCanceled` を書く時点、ViewIn の失敗の後の ViewOut、通知と遷移の順など。await の地図の 15 本では、Director は 11 本で止まり（K1a の既定の中核の 8 本に 3 本が加わる）、today の変種も同じ 11 本で止まる。
- 再利用の表: 対象なし（検証の後に head は変わっていない）。
- 全回帰ゲート: 未実施（NO-GO のため流さない）。
- J1・J2 の扱い: §6.7（J2 は `35ce0553` で直した。J1 は Phase A へ戻す）。J1 はその後 E1（§2.5）で置き換え、B で直した（§6.8）。

### 7.4 発見 C（3 回目。判定 C の差し戻しの修正差分。読んだ implementation head `a67b566e`、前の head `f1a8fc77`）

- 種別: 発見 C（修正差分の確認）。GO 判定はしない。担当: Opus（K1a・A・各回の B・前の発見 C 2 回・判定 C と別の session）。独立性制約あり（同じ系列の別 session。共通の盲点がありうる）。
- 入力: `git diff f1a8fc77 a67b566e -- . ':!docs'`（4 file: `Core/KernelDriver.cs`、`.github/workflows/offline-checks.yml`、`tools/SceneKernelOfflineTests/Program.cs`・`README.md`）、本書の §0〜§8（§2.5 の E1・§6.7・§6.8・§7.3 を先に）、修正が触る範囲の既存の code（`SceneKernel.Remove`・`Lookup`、`KernelDriver.Find`・`Snapshot`、`DirectorDriver.DoRemove`、`Program.Main` の全部の検査の分岐）。
- 開始の照合: 渡された SHA `a67b566e` = HEAD、作業ツリーは clean、`f1a8fc77`・`35ce0553` は HEAD の祖先、`35ce0553..a67b566e` の docs の外は J1 の 3 file、`f1a8fc77..35ce0553` は `KernelDriver.cs` と本書だけ。PR #318 の head は `a67b566e`、状態ブロックは §0 と一致。PR の新着は 7912228616 より後に無い。
- 機械検査: `pwsh tools/contract-audit.ps1`（違反なし）。Release の build は警告 0・エラー 0。`--list` の 192 件 = `--list --group k1a` の 96 件（`key` 3・`case` 21・`hazard` 15・`explore` 57）∪ `--list --group k1b` の 96 件（`k1a-copy` 36・`explore-today` 57・`gen-sync`・`gen-reach`・`row-delta1c`）。重なり 0、`--list` の中の重複 0。`--group zzz` は exit 2。検査は流していない（範囲外）。
- 指摘の閉じ:
  - **J2: 閉じた。** `KernelDriver.DoRemove` は呼ぶ前に席を取り、戻った後に結果を入れる（`DoAdd` と同じ形。`DirectorDriver.DoRemove:340-343` も呼ぶ前に振る）。hook の `Arm` の Remove（`RemoveToHold`）も `DoRemove` を通るので、入れ子の Remove は外側より後の key になる。null の席が見えるのは呼び出しの途中だけで、`Snapshot` は台本の歩の外（`Run` の中だけ）から呼ばれるので、写しに途中の席は出ない（`Stopped` の判定と結果の列は null を飛ばす）。中核が null を返すのは `Lookup` が個体を知らない時だけで、効果を出す前に戻る（`SceneKernel.cs:229-235`）。中核は個体を捨てず（`_instances` は増えるだけ）、`Find` は写しに在る個体だけを返すので、台本からは null に届かない。届いても席を戻すので、直す前と同じく席を足さない（2 つの adapter の key の数の扱いは直す前から変わらない）。
  - **J1: 閉じた（E1 の「変えない物」を守る）。** 予算・シナリオ・検査の中身: `Program.cs` の差分は引数の読みと `Want`・`GroupOf`・`--list` の終了だけで、検査の分岐の本体と探索の spec は変えていない。全部の検査がちょうど 1 回: どの検査も `Want(id)` を 1 回通ってから流れ、`GroupOf` は id の関数なので群は排他で、和は引数なしの集合と一致する（上の `--list`）。`gen-sync` が使う `explore-today` の探索の結果は同じ群（`k1b`）に在る。群だけで流しても答えは変わらない: 検査の間に残る static の状態は型ごとの memo（`KernelExplorer` の `FieldCache`・`PlainObjects`・`Accessors`、thread ごとの `KeyWriter`）と、退避して戻す `KernelInvariants.Suspended`（`KernelExplorer.cs:529-540`）だけで、`k1a` は全体の run の先頭の部分と同じ順で流れる。上限: `timeout-minutes: 30` は job の欄のまま、matrix の 2 つの組に当たる。matrix: `include` の 2 つの組は基の `project` の値を上書きするので既存の組に混ざらず、新しい組 2 つになる。他の 5 つの project は `matrix.group` が無く、run のコマンドは前と同じ。job の名前は `dotnet-offline-tests (SceneKernelOfflineTests, k1a)`・`(…, k1b)` で、PR head の checks にこの 2 つが出ている（記録の時点で走っている途中。結果は判定 C が見る）。`fail-fast: false` なので片方の失敗で他方は取り消されない。引数なしの run（AC-2）は `Want` が前と同じく全部を選び、変わらない。
- 修正差分の新しい阻害の指摘: なし。
- 誤った実装の patch の言明の読み（修正が届く物だけ）: J2 は中核の adapter の Remove の key の順だけを変え、`k1a-copy`（Q15）と `K1B-ROW` の `EFFECTIVE`（Q8〜Q11。`today` と `delta-<Δ>` を同じ adapter で比べる）は 2 つの写しの key の振り方が同じままなので、誤りから assert までの経路は残る。J1 は `--only` で選ぶ .NET の名指し（Q13・Q14・Q15・Q18・Q19）を変えない（`group` が null なら `Want` は前と同じ）。Q14 は前と同じく判定 C の patch の run に残す（Q13・Q15 も）。再利用か取り直しかは判定 C が点検で決める。`D`（`git diff --name-only f1a8fc77 a67b566e -- . ':!docs'`）は上の 4 file で空でないので、限定 run は取り直しになる。`KernelDriver.cs` は Unity と .NET の両方の test の入力（点検 3）である。
- 後続・判定 C への入力: §7.1 の N1〜N3、§7.2 の N4 のまま。加えて N5（阻害にしない）: §7.3 の「最初の違いの位置しか数えていないので、他の台本で最初の違いの後に同じ入れ替わりが隠れている可能性」は J2 の直しで原因ごと消えるが、today の `MISMATCH` の行は J2 の 2 本以外でも最初の違いの後ろの比べ方が変わりうるので、AC-6 の分類は行ごとに取り直す（§6.7 の件数の照合は行ごとの照合ではない）。
- 結論: 阻害なし。判定 C の取り直しへ進める。この確認は判定 C の差し戻しの修正差分の確認で、発見 C の指摘による差し戻しの巡は §7.1 の 1 巡のまま。

### 7.5 判定 C の取り直し（implementation head `a67b566e`、base `5c35a1a7`）

- 種別: 判定 C（§7.3 の NO-GO の差し戻しの後の取り直し）。**GO**。担当: 判断担当（前半・後半。§7.3 の判断担当と同じ session）と実行担当を別の session にした。どちらも Opus。独立性制約あり（同じ系列の別 session。共通の盲点がありうる）。
- 入力: 引き継いだ commit `9ea2f7a3`（`a67b566e..9ea2f7a3` は本書だけ）。判断担当が書いた runlist v4（取り直す step だけ）と、当て直した patch `Q15.v4`。実行担当が流した生の出力だけを読んだ。PR head の CI は job の log を読んだ。evidence bundle はローカル固定済み（§0 の取得案内の (1)）。照合 script は使っていない（§2.0）。
- 開始の照合: 渡された SHA `9ea2f7a3` = HEAD、作業ツリーは clean、`a67b566e` は HEAD の祖先、PR の head は `9ea2f7a3`、PR の新着コメントは 7912228616 より後に無い。runlist と patch 22 本の sha256 は環境の記録（`P0`）と一致し、patch の step は全部、戻した後に clean。
- 実行したコマンド: .NET の引数なしの run（head）、head の `--only` K1a の 96 件、`--list`（引数なし・`--group k1a`・`--group k1b`）、.NET の patch 5 本、Unity の限定 run `-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'`（見張り付き、自然終了）、Unity の patch 16 本。

| AC | 判定 | 要点 |
|---|---|---|
| AC-1 | 満たす | (1) `5c35a1a7..a67b566e` の 48 file は許された置き場所と、E1 で加わった `.github/workflows/offline-checks.yml` だけ。(2)〜(5) は §7.3 のまま（`f1a8fc77..a67b566e` で `Scripts/` は変わらず、変わった `Core/KernelDriver.cs` に `#if`・Unity の参照は無い）。(6) head の 96 行は base（§7.3 の run の再利用）と所要を除いて全部同じで、全部 `PASS` |
| AC-2 | 満たす | 192 件全部 `PASS`、`INCOMPLETE` 無し、542.4 秒、exit 0、build は警告 0・エラー 0 |
| AC-3 | 満たす | step `passed`・exit 0、XML 1,230 件・failed 0、答えの行 38,241 行に欠け 0、`K1B-COST` 607 本（最大 38 ms・89 frame）、`K1B-ROW` 14 行 |
| AC-4 | 満たす | `K1B-SELF` 2,452 行が全部 `PASS` |
| AC-5 | 満たす | (1) patch 21 本の全部で名指しの検査が赤（Q15 は当て直した `Q15.v4`）。patch なしの run では名指しの検査が全部 `PASS`、名指しの `EFFECTIVE` 6 本が在る。(2) 13 行に `EFFECTIVE` が 1 本以上（数は §7.3 と同じ）。`Δ6.a` は §7.3 で確かめた理由のまま（`Scripts/` は変わっていない） |
| AC-6 | 満たす | today の `MISMATCH` 2,532 行の全部に原因と根拠を付けた。原因 1 が 1,628 行、原因 3 が 904 行、原因 2・4・5・6 と「分からない」は 0。§7.4 の N5 のとおり行ごとに取り直した: §7.3 の run と比べて変わったのは J2 の 2 行（`preunload_awaits_parent_removal`・`preunload_awaits_sibling_removal` の `outcome` が `MATCH` になった）だけで、残りの行は歩・左・右まで同じ。全部の台本の観測の写し（`K1B-DUMP` 1,821 本）でも、変わったのはこの 2 本の中核の側の 4 本だけで、最初の違いの後ろに隠れた入れ替わりは無い |
| AC-7 | 満たす | §7.3 のまま。`f1a8fc77..a67b566e` の code の差分は中核の adapter の `DoRemove` の key の振り方と、.NET の program の引数・群・`--list` だけ |
| AC-8 | 満たす | §7.3 のまま（台本・写した期待・生成した台本は変わっていない） |
| AC-9 | 満たす（E1 の読み） | PR head `9ea2f7a3` の `dotnet-offline-tests (SceneKernelOfflineTests, k1a)`（job 156947666360、10 分 13 秒）と `(…, k1b)`（job 156947666516、14 分 13 秒）が両方 success。log の検査の行は `k1a` が 96 件・`k1b` が 96 件で全部 `PASS`。各群の id は手元の `--list --group` の出力と一致し、重なり 0、和は引数なしの `--list` の 192 件（全部の検査がちょうど 1 回流れた）。上限は 30 分のまま |
| AC-10 | 満たす（対象なし） | `Variants.Kept` は空、組は `today` |

**再利用の表**（`flow.md` の「限定 run と patch の run の再利用」。新しい head `a67b566e`。`D` = `git diff --name-only dde25a31 a67b566e -- . ':!docs'` = `.github/workflows/offline-checks.yml`、`tools/SceneKernelOfflineTests/Program.cs`・`README.md`、`Core/KernelDriver.cs`。製品の file と runner の入力は無い）

| run / patch | 受け入れ条件 | 名指しの検査 | run を取った head | 扱い | 理由 |
|---|---|---|---|---|---|
| 限定 run | AC-3・AC-4・AC-5 (2)・AC-6 | filter `OneStarMaker.Tests.SceneSystem.KernelComparison` | `a67b566e` | 取り直し | 手順 2（`D` が空でない） |
| .NET の引数なし・head の 96 件 | AC-2・AC-1 の (6) | — | `a67b566e` | 取り直し | 全部の検査の入口（`Program.cs` の `Want`）が `D` に在る |
| base の引数なし・96 件 | AC-1 の (6) | — | `5c35a1a7` | 再利用 | base の code だけの出力で、base から base の差分は空（§7.3 の bundle） |
| Q1〜Q4・Q17 | AC-5 (1) | `K1B-SELF diff_*`・`unverified` | `a67b566e` | 取り直し | 点検 4（J2 の違反根拠の I3 は AC-5 の根拠）。点検 3（test が `KernelDriver` を使う） |
| Q5・Q6・Q7・Q16・Q12 | AC-5 (1) | `K1B-SELF frames_default_vs_12`・`naming`・`golden_*`・`drain_waits_for_subtree` | `a67b566e` | 取り直し | 点検 4、点検 3 |
| Q8・Q8b・Q9・Q9b・Q10・Q11 | AC-5 (1) | `K1B-ROW … EFFECTIVE …` | `a67b566e` | 取り直し | 点検 4、点検 3 |
| Q13・Q14・Q18・Q19 | AC-5 (1) | `.NET --only` | `a67b566e` | 取り直し | 点検 4、点検 2（`Program.cs`）。Q19 は点検 3 も |
| Q15 | AC-5 (1) | `k1a-copy:child_end_restarts_parent` | `a67b566e` | 当て直して取り直し | 点検 1（`KernelDriver.cs` が `D` に在り、同じ bytes が当たらない）。`Q15.v4` の変える行は元と同じで、違うのは 1 つ目の hunk の context と index の行だけ。元と書き直した patch の両方を bundle に入れた |

- 足した名指しの検査: 無し。
- 答えの表（AC-6）: §7.3 の答えの表から J2（C16）が消えた事だけが変わった。形ごとの原因と根拠は bundle の `judge-v4/verdict.md`・`judge-v4/ac6-classification.tsv`（形の記号は §7.3 の bundle の `judge/today-clusters.json`）。確かさの限り（C04・C22・C32・C34 の根拠は Director の code の行までは辿っていない、原因 4 は `05-scene.md` と照らす深さでは読んでいない）は §7.3 と同じ。await の地図の 15 本は §7.3 と同じ 11 本で止まり、J2 の 2 本の `outcome` は today・default の両方で `MATCH`。
- 全回帰ゲート: §7.6（通過）。

### 7.6 全回帰ゲート（head `d34d6129`）

- 結果: **通過**。判断担当: 判定 C の判断担当（§7.5 と同じ session）。実行担当: 判定 C の実行担当（別の session）。どちらも Opus。独立性制約あり（同じ系列の別 session）。判断担当は生の出力（`watch-summary.json`、run directory の `step.json`・`results.xml`・`unity.log`、起動前の照合の log）だけを読んだ。
- 流した head: `d34d61295948c920f523c9e27bb10ed90f158f73`（implementation head `a67b566e` + 本書だけ）。起動前の照合の log に、HEAD がこの commit で status が空、batch の `Unity.exe` が 0 である事の記録がある。流した後も HEAD は同じで、作業ツリーは clean。
- コマンド: `pwsh tools/Harness/watch-unity-run.ps1 -RepoRoot D:\repositories\unity\SampleGameForOneStarMakerFramework -Filter '' -WithGraphics -OutputRoot <repo の外>`（空 filter の `pwsh tools/run-tests.ps1 -WithGraphics` を見張り越しに 1 回。runner は Unity を `-nographics` なしで起動した）。
- 終了: 見張り `watchExit=0`・`watchReason=runner-exited`・`forcedStop` 偽（自然終了。終了 stall の例外は使っていない）。runner の終了コード 0、Unity の process の終了コード 0（`unity.log` の最後は `Exiting with code 0 (Ok)`）。
- step: 今回の invocation（`31d9d61e-787a-4cdf-90f2-3321bdb94758`）の `step.json` が `status=passed`・`exitCode=0`、`failure` は空、`filter` は空、`withGraphics` 真、platform EditMode、Unity 6000.6.9f1、compile error 0。
- XML: root の result `Passed`、total 5,801 / passed 5,744 / failed 0 / skipped 57 / inconclusive 0。skipped の 57 件は全部 `[Explicit]`（名前を選んで走らせる test。`SampleGame.Tests.Editor.Build` 19、`OneStarMaker.Tests.Editor.ContentUnits` 16、`OneStarMaker.Tests.Editor.Build` 15、`OneStarMaker.Tests.Streaming.Benchmark` 7）で、`Passed` を求めない。
- 受容した失敗: なし。
- 所要: step の 3,117.9 秒（Unity の process は 51 分 55 秒、XML の test は 3,048.1 秒）。
- Evidence: XML・log・`step.json`・見張りの summary・launcher・runner の出力・起動前の照合の log・起動 script の 10 file を、判定 C の bundle とは別に task `scene-k1b-comparison` の `evidence stage` で固定した（§0 の取得案内）。

## 8. Phase C'

対象外（`risk: normal`）

## 9. Phase D

未着手
