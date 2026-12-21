# K1b: 今の SceneDirector を台本で決定的に動かし、K1a の中核と観測を突き合わせる

## 0. メタデータ

- type: `slice`
- status: `A`（A3 統合案。A2 の 2 件を反映した。Draft PR で外部計画レビューを受ける）
- branch: `claude/scene-kernel-k1b`（PR の base は `develop`）
- workflow task: 未開始（B の着手の時に `start` する）
- implementation base commit: `5c35a1a7`（2026-12-21 の `develop`。PR #316（K1a）のマージの後）。code の事実と行番号はこの commit の値
- implementation head commit: 未固定
- A3 凍結記録: 未凍結
- risk: `normal`。理由: 製品の振る舞いを変えない。変えるのは、製品から呼ばれない中核（`SceneSystem/Kernel/`、全部 `internal`）と、test の assembly の新しい folder と、.NET の検査だけである。公開 API・asmdef・`SceneState`・`SceneDirector` の code は変えない。中核の既定の振る舞いは K1a と同じに保ち、それを数で確かめる（AC-1）。独立レビューと証拠の監査を省く代わりに、比べる道具が嘘をつかない事を受け入れ条件にする（AC-4・AC-5）。K2（配線）は `high` にする
- owner: root（依頼者）
- created: 2026-12-21
- expires: 2027-02-28、または置き換える revision
- harvest to: 比べる道具は test の code として残る（K2 が、配線した Director と旧い Director を同じ台本で比べるのに使う）。恒久の説明は `unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/README.md`（このスライスで作る）と `tools/SceneKernelOfflineTests/README.md`（変種の節を足す）。答え（§2.4 の答えの表、Δ ごとの影響、K2 への入力）は `docs/handoff/SCENE_SYSTEM_PROGRAM.md` §9 の SS-5 の段の「K1a の結果と、K1b・K2 への入力」の後へ書く。`unity/Assets/Docs/Architecture/` は変えない（契約を変えないため）
- Phase A snapshot の取得案内・状態: 不要（Git の外の補助 file、機械向けの期待値 file、照合 script を使わない）
- Phase B result snapshot の取得案内・状態: 不要（commit で固定する）
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 対象外（`risk: normal` で独立レビューと証拠の監査を省く）
- 引継ぎ票:
  - 次の Phase・役割: Phase A の A3（Draft PR の外部計画レビューと、owner の凍結の判断）。凍結の後は Phase B（実装）
  - 次の作業: 外部計画レビューの指摘の採否を §5.1 に書き、owner の凍結の判断と対象 revision を §0 に記録して凍結版を commit する。§2.6 の未決事項 U1 を owner が決める
  - 必要な権限: なし（文書だけ）
  - 停止規則: §2.5
  - 引き渡さないもの: なし

### この文書の入力

- K1a の HANDOFF の最後の版（`b97ba949^` の `docs/handoff/SCENE_KERNEL_K1A_CORE.md`。以下「K1a」）の §2.3（中核の規則）、§2.4（K1b へ送った問い）、§5（契約の例と await の地図）。
- program `docs/handoff/SCENE_SYSTEM_PROGRAM.md` §9 の SS-5 の「K1a の結果と、K1b・K2 への入力」の 3〜6。
- 研究の文書（PR #315、未マージ、head `159c1646`。以下「研究」）の §8.3（契約の変更 Δ1・Δ4・Δ5・Δ6・Δ7）、§9.5、§11.2・§11.3。
- PR #315 の外部のコメント 3 件: 7884992471（「中核は今の契約のまま作り、Δ は後の段で 1 つずつ外すべき」。Python のモデルで Δ1・Δ6 を条件 2 つで切った変種を流した記録）、7885888791（K1b への入力 2・3: 戻らない段からの出口、Δ を外した変種で除外なしの一致を見る 1 本）、7887457218（通知の中の閉鎖とキューの段の開始）。
- 書き分け: 〔事実〕= base の code・文書で確かめた事。〔推論〕= 導いたが確かめていない事。〔他の記録〕= 上のコメント・K1a の記録が報告した事で、本書は取り直していない物。

## 1. 目的と対象外

- 目的: 今の `SceneDirector` を、偽の factory と偽の実体の I/O の上で、段の完了の順を台本で握って決定的に動かす道具を作る。同じ台本を K1a の中核にも流し、観測（段の始まりの順、`SceneState` の遷移と通知、要求と Remove の結果）を機械で突き合わせる。中核に、契約の変更（Δ1・Δ4・Δ5・Δ6・Δ7）を 1 つずつ外せる切替を足し、全部を外した中核（今の契約を写した変種）が今の Director と除外なしで一致するかを確かめる。owner が K2 で、どの Δ を採るか、今の契約のまま配線するかを、人の読みではなく機械で取った差で決められるようにする。
- 利用者: (a) owner。K2 の進め方と Δ の採否を、このスライスの答えの表で決める。(b) Scene System を変更する担当（人と AI）。K2 で、配線した Director と旧い Director を同じ台本で比べる。ゲーム開発者の操作は無い（製品の振る舞いを変えないため）。
- 対象外:
  - 製品への配線（K2）。Δ の採否（K2 の A0 の後に owner）。K2 を今の契約のまま配線するか（コメント 7884992471 の提案。このスライスの答えを入力に、K2 の A0 で決める）。
  - 今の Director の完了の順の総当たり。台本の入力列だけを流し、1 本の所要を記録する（総当たりが現実的かは K2 の A0 が、この所要で決める）。
  - 戻らない段からの出口（「段を見限った」の事実）。§2.6 の未決事項（owner が決める）。推奨は、このスライスでは扱わず、K2 の前の規則の組の改訂に置く事である。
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
  - 探索した境界: (a)(f) は、同じ台本を 2 回と、静まりの判定の frame の数を 4 倍にした 1 回で流し、観測が全部同じである事で塞ぐ（AC-4 の (1)(2)）。(b)(d) は、観測の種類ごとに 1 つ違いを入れた写しを比べる自己検査（AC-4 の (3)）と、Director の adapter の写しを既存の test の言明から起こした期待と照合する golden（AC-4 の (5)）で塞ぐ。答えは観測の種類ごとに出し、1 つの種類の違いが他の種類を隠さない（§2.3）。(c) は、Director の個体を `ISceneInstance.Sequence`（受理の順）で名付け、scope を作らずに終わる世代の後に同じ名前の世代が続く台本（`scopeless_generation_then_next`）で塞ぐ（§2.3、Q6）。(e) は「出せない歩」を観測の 1 つとして記録し、比べる対象に入れる事で塞ぐ（§2.3）。(g) は中核の adapter の作りの規則（§2.3）と、写した K1a の契約の例と await の地図を .NET で既定の中核に当てる行（AC-2 の (3)）で塞ぐ。
  - 未確認: 台本に無い完了の順。frame の待ちを 4 倍にしても取れない、もっと長い連鎖（Director の中に、観測を変えずに何 frame も進む連鎖が在れば見逃す。base の `UniTask.Yield` は 3 箇所で、連鎖しても観測の変化を挟むと読む〔推論〕）。
- **I4 変種は、宣言した所の外で中核の規則を変えない。** 主張: 切替 1 つは、§2.3 の表のその行の規則だけを変える。全部を外した変種は、§5 の宣言した除外の外で、K1a の状態の検査（S1〜S23、L1、L2、C1）を満たす。
  - 崩しうる経路: (a) 切替が別の Δ の規則まで変える（例: Δ1 の保留を「閉じる規則」として足し、閉じる規則が 3 つになって、Δ5 の drain の時点が変わる）。(b) 変種が、閉じた個体の前進・出口の重複・子孫より先の終わりなど、どの契約でも許されない状態に着く。(c) 宣言した除外が広すぎ、変種の誤りを除外の中に隠す。
  - 探索した境界: (a) は、切替 1 つだけを入れた変種で、その Δ の印の台本だけが既定と違う事を見る（AC-5 の (2)）。(b)(c) は、全部を外した変種で K1a の名前つき 21 シナリオを探索し、§5 の除外の表の物だけを外して全部の検査を当てる事で塞ぐ（AC-2）。除外は検査の記号と、除く個体の条件で書き、「この Δ の時は検査を当てない」の形にしない。
  - 未確認: `grid` の 36 件の形の上の変種（所要のため流さない）。

**成立条件（起きなければならない事）**

- **E1** 今の Director を、§2.3 の Director の adapter で、§5 の台本の全部について決定的に動かせる（AC-4 の (1)(2)）。1 本の所要を記録する。
- **E2** 中核（既定と、§2.3 の切替の組み合わせ）を、§2.3 の中核の adapter で、同じ台本で動かせる。
- **E3** §5 の台本の全部に、比べた組（§2.3 の「比べる組」）ごとの答え（`MATCH`、または `MISMATCH` と最初に違った歩と観測）が出る（AC-3）。
- **E4** 全部を外した変種が、§5 の除外の外で K1a の状態の検査を満たす（AC-2）。
- **E5** 判定 C が、全部を外した変種との `MISMATCH` の全部を、§2.4 の原因のどれかに分け、根拠の行を付ける（AC-6）。

### 2.2 受け入れ条件

| AC | 条件 | 検証する条件 | 失敗経路 |
|---|---|---|---|
| AC-1 | (1) implementation head での `git diff --name-only <base> <head>` の file が、`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/` の file（新しい file の `.meta` を含む）、`unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/` の新しい file（`.meta` と folder の `.meta` を含む）、`tools/SceneKernelOfflineTests/` の file、`docs/handoff/` の本書だけである（program への答えの記入は Phase D の harvest で、implementation head の後）。(2) `rg -n "SceneSystem\.Kernel" unity/Assets --glob '!**/SceneSystem/Kernel/**' --glob '!**/Tests/Scene/KernelComparison/**'` が 0 件。(3) K1a の AC-1 の (3)〜(7) が `Kernel/` で成り立つ。(4) `KernelComparison/` の中に `RuntimeInitializeOnLoadMethod`・`InitializeOnLoad`・`[assembly:`・`ModuleInitializer` が 0 件。`KernelComparison/Core/` の中に `UnityEngine`・`UnityEditor`・`Cysharp`・`NUnit` の参照と `#if` が 0 件。(5) K1a の AC-2 の (1)〜(3)（`Kernel/*.cs` の全部を link し、`netstandard2.1`・`LangVersion` 9.0 の一時の csproj で build できる。`Kernel/` に `#if` が 0 件）。(6) 判定 C の担当が、base と head で .NET の program を `--only` で K1a の 96 件（id は base の引数なしの run の行）に絞って流し、各行の `states=`・`transitions=`・`c1=` が一致し、どちらも `PASS` | I1・I2 | 製品の code が中核か道具を参照する、既存の test の double を変える、切替の既定を取り違える、切替の分岐が既定の規則の順を変える、`Core/` が Unity に依る、の各経路で (1)〜(6) のどれかが成り立たなくなる |
| AC-2 | 同じ head の .NET の program の引数なしの run 1 回が終了コード 0 で終わり、(1) K1a の 96 件、(2) 変種の探索の行 `explore-today:<id>`（名前つき 21 シナリオ。D2 で切らなかった Δ が在れば id は §2.5 のとおり）、(3) 写した契約の例と await の地図を既定の中核に流した行 `k1a-copy:<id>`（36 件）が、全部 `PASS` で、`INCOMPLETE` が無い。全体の所要の行が 900 秒以下 | I4・E4・I3 の (g) | 変種が閉じた個体を前進させる、子孫より先に終える、除外の外の検査を破る、写した例が K1a の期待を満たさない（写し損ね、中核の adapter の誤り）と、その行が `FAIL` になる |
| AC-3 | (1) Unity の限定 run（§5）の XML の test の出力に、§5 の台本の全部について、§2.3 の比べる組の全部と、§2.3 の観測の種類の全部の答えの行（`K1B <台本> <組> <種類> MATCH`、または `K1B <台本> <組> <種類> MISMATCH step=<歩の番号> left=<…> right=<…>`）と、台本ごとの `K1B-COST <台本> frames=<数> ms=<所要>` の行が在る。(2) 限定 run の今回の invocation の `step.json` が `status=passed`・`exitCode=0`、XML が 1 件以上・failed 0 | E1・E2・E3 | 台本の歩を黙って飛ばす、組か種類を 1 つ比べ忘れる、静まらない（`UNSETTLED`）、の各経路で行が欠けるか、test が失敗する |
| AC-4 | 同じ run で、自己検査の行が全部 `K1B-SELF <id> PASS` である: (1) 決定性: 台本の全部を Director の adapter で 2 回流し、観測が全部同じ。(2) frame の待ち: 台本の全部を、静まりの判定の `Q` を 12 にして流し、観測が (1) と同じ。(3) 見逃さない: §5 の観測の種類ごとに、Director の観測の写しに 1 つ違いを入れて比べた時、比べる関数が、その種類で、入れた歩の `MISMATCH` を出す。(4) 違いを作らない: 台本の全部で、既定の中核どうし・Director どうし（(1) の 2 回）が全部の種類で `MATCH`。(5) 写しの正しさ（golden）: §5 の golden の表の台本で、Director の adapter が出した観測の列が、表の期待の列（既存の Director の test の言明から起こした物）と一致する。観測の種類ごとに 1 本以上 | I3 | frame の待ちが短い、run ごとに変わる、比べる関数が種類を落とす・正規化が強すぎる、adapter が観測の値を潰す（終わりの理由を 1 値にする等）、の各経路で (1)〜(5) のどれかが `FAIL` になる |
| AC-5 | (1) §5 の誤った実装の patch の各々を head に当て、名指しの検査（Unity の限定 run の自己検査・答えの行か、.NET の `--only`）が `FAIL` になる。(2) AC-3 の run で、D2 で切った Δ ごとに、`delta-<Δ>` の組が §5 の Δ の印の台本の少なくとも 1 本で、どれかの種類の `MISMATCH` になる（`K1B-DELTA <Δ> EFFECTIVE <台本>` の行） | I3・I4 | 切替が効かない、比べる道具や adapter の誤り、を検査が見逃すと名指しが赤にならない |
| AC-6 | 判定 C の担当が、AC-3 の run の行から §2.4 の答えの表を作り、`today` の組の `MISMATCH`（台本と種類の組）の全部を、§2.4 の原因のどれかに分け、根拠（Director の code の行、`05-scene.md` の契約の行、中核の規則、変種の表の行、adapter の code の行のどれか）を付ける。分けられない物は「分からない」と理由を書く | E5 | 違いを分けずに記録するだけ、根拠の無い分類は、表の行が欠けるか根拠の欄が空になる |
| AC-7 | 判定 C の担当が code を読み、(1) 中核の切替が §2.3 の変種の表の行のとおりの規則を変え、表に無い規則を変えていない、(2) 切替のどれを入れても、閉じる規則が R7 の 2 つのまま、片付けを始める箇所が 1 つのまま、子の種類か定義の順を条件にする分岐が表の外に無い（K1a の AC-7 と同じ読み。変種の表の行が読む群・締切・受理の時の親の状態は表の行として数える）、(3) Director の adapter が §2.3 の段の対応の表と写しの表のとおりに握って写し、表に無い Director の内部（`internal` の member、印、辞書）を読まない、を確かめる | I4・I3 | 変種が規則の組を変えて書かれる、adapter が Director の内部の印で答えを作る、の各経路で (1)〜(3) のどれかに反する |
| AC-8 | 判定 C の担当が、`KernelComparison/Core/` の台本の file を §5 の台本の表と、写した 36 件の期待を K1a の §5 の表の期待の文と、1 件ずつ照合し、定義・歩・腕・Δ の印・期待（期待の文の全部の項）が一致する事を確かめる | E3・I3 の (g) | 台本を表と違う形で書く、歩を省く、写した期待を弱める、の経路で表と食い違う |
| AC-9 | PR の implementation head で、CI の `dotnet-offline-tests (SceneKernelOfflineTests)` の job が成功する | AC-2 の CI の側 | 所要が job の上限（30 分）を超えると落ちる |
| AC-10 | D2 で切らなかった Δ が在る時、判定 C の担当が、B が §6 に書いた理由が D2 の (a)〜(c) のどれに当たるかを、§2.3 の規則と中核の code の行で確かめる。当たらない（切れる）と判断したら NO-GO | §2.5 の D2 | 本当は切れる Δ を「切れない」と記録すると、その Δ の答えが失われる |

AC-2・AC-3（と AC-4・AC-5 の (2)）の run は、それぞれ 1 回で取る。読み違えやすい所:

- AC-3 の `MISMATCH` は不合格ではない。答えである。AC-3 が求めるのは、全部の台本・組・種類に答えの行が在る事だけである。
- AC-1 の (6) の合格は、base と head の 96 件の行の数が全部一致する事。所要の違いは見ない。不合格は 1 件でも `states=` が違う事。
- AC-5 の (2) は、その Δ だけが違う 2 つの変種の比較で数える。`today` と `default` の違いでは数えない。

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
| `Arm(trigger, action)` | 次に trigger（個体 L の段 S の開始、L の `SceneState` の通知 s、L の `Added`）が起きた時、その中で同期に action を行う。action は `Remove(L')`・`Add(n)`・`Dispose`・「その段を同期に終える（結果つき）」・「`Remove(L')` を出し、その結果が決着するまでその段を終えない」（await の地図） | port の受け手・`StartStage` の中で呼ぶ | hook・通知の購読の中で呼ぶ |
| `Dispose` | 閉鎖 | `SceneKernel.Dispose` | `SceneDirector.Dispose` |

- 歩は前の歩の後の **静まり** の後に出す。片方の系で歩を出せない時（`Complete` の段が始まっていない、`Remove` の個体が居ない）は、その系の観測に `Unissuable(歩)` を記録し、その台本の残りの歩をその系で出さない。`Unissuable` も観測（種類「台本」）である。
- **静まり（Director）:** 歩の後、`UniTask.Yield(PlayerLoopTiming.Update)` で 1 frame ずつ進め、観測の写しが続けて `Q` frame 変わらなかったら静まったとする。`Q` は引数で、既定は 3。600 frame で静まらなければ、その台本は `UNSETTLED`（道具の不成立で、test を失敗にする）。中核の静まりは、API の呼び出しが戻った時点である。
- **止まった:** 静まった時に、始まっている段が無く（`Arm` の「決着するまで終えない」で握った段を除く）、未決着の要求か Remove が在る。await の地図の台本は、これを観測（種類「台本」）に記録する。
- **個体の名付け:** 名前と世代（`A#0`、`A#1`。K1a と同じく 0 から）。世代は、その名前の個体を受理した順に数える。中核は `InstanceCreated` の効果の順。Director は `ISceneInstance.Sequence`（受理の順に単調に増える。`ISceneInstance.cs:28`）の順で、個体は `SceneRequest.Instance`、`SceneEvent.Instance`、`ISceneInstance.Parent` の鎖で見つける。`SceneBase` は `Self`（scope を作った後に結ばれる）で個体に結ぶ。scope を作らずに終わる世代も、`Sequence` で数えるのでずれない。`Instance` が null の通知（`SceneDirector.cs:517`）が来たら、黙って捨てず、道具の不成立にする。
- **観測の種類（`ComparisonTrace`）。** 歩ごとの静まりの時点の写しの列で、種類ごとに別の列として比べ、種類ごとに最初の違いを返す（1 つの種類の違いが他の種類の答えを隠さないため）。

  | 種類 | 中身 | 中核 | Director |
  |---|---|---|---|
  | `stage` | 個体ごとの段の開始の列 | `StageStarted` | 段の対応の表の所で握った時 |
  | `cancel` | 個体ごとの取消の依頼 | `CancelRequested` | PreLoad の ct の取消の callback |
  | `transition` | 個体ごとの実際の `SceneState` の遷移の列 | `StateChanged` | `SceneBase.Lifecycle.State` を、hook・gate・通知の各時点と静まりの時点で読み、変化を記録 |
  | `notice` | 個体ごとの `SceneState` の通知の列 | `StateChanged`（通知と遷移が同じ物） | `SceneEvent` の `StateChanged` |
  | `lifecycle` | 個体ごとの scope の生成、`Added`、Ready、終わりの理由（写しの表） | `ScopeCreated`・`Added`・`InstanceReady`・`InstanceEnded` | factory の生成、`SceneEvent.Added`、`ISceneInstance` の Ready の到達、Ended の `SceneEnd` |
  | `pending` | 始まっていて終わっていない段の集合 | port の処理待ち | 握った gate |
  | `outcome` | 要求の結果、Remove の結果、Add の拒否の有無 | 写しの表 | 写しの表 |
  | `quarantine` | 名前ごとの隔離 | `NameQuarantined` | 拒否の理由 `ReleaseFailed`、終わりの理由 `ReleaseFailed` |
  | `script` | `Unissuable`、止まった | adapter | adapter |

  - 別の個体の事象どうしの前後は比べない（K1a の C1 と同じ）。個体どうしの順は、歩ごとの写し（`pending`）で比べる。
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
  - `delta-<Δ>`（D2 で切った Δ ごと）: `today` に、その Δ だけを入れた変種 対 `today`（Δ ごとの影響）。Δ4 を入れた `today` は、Δ1 を外したまま Δ4 だけを入れた物で、需要 0 の予約を持つ個体への合流を認めず、次の世代を作る
- **中核の adapter の作り:** port は `StartStage` を受けたら段を処理待ちにし、台本の `Complete` で `SceneKernel.Complete` を呼ぶ。`StartStage` の中で `Complete` を呼ぶのは、`Arm` の「同期に終える」と、上の「段ではない物」だけである。`Logic` の段は、`Initialize` に当たる時点（`Arm` の trigger の点）の後に `IsClosed` を問い、閉じていれば `Interrupted` で返す（K1a §2.3）。

**変種（`KernelContractVariant`）。** `SceneKernel` の `internal` の生成引数（既定は全部入り = K1a と同じ）。Δ ごとに 1 つの bool で、外した時の規則は次の表の行だけである。「群」は、個体とその `NecessaryAlways` の子孫の集まりで、根は親の無い個体か `NecessaryAlways` の子でない個体。「締切を越えた」は、群の根が `PhysicalLoad` を始めた事である〔事実: `05-scene.md:797`〕。「Active」は今の Director の `IsActive`（`Initializing` か `Stable`。論理の段の成功の後）である〔事実: `SceneDirector.TreeClosure.cs:577`、`SceneDirector.cs:504-509`〕。

| Δ | 外した時の規則（今の契約） | 根拠 | 書き方の決まり |
|---|---|---|---|
| Δ1（保留） | Ready の前の個体への Remove は、(i) 締切の前で群の根なら、今の中核のまま閉じる（取消の掃除）。(ii) それ以外（締切を越えた、または群の根でない `NecessaryAlways` の子）なら、遅らせた Remove の事実として受理し、Ready の後に効かせる。遅らせた時点で、(a) その個体への合流と、その個体を親にする受理を拒み、(b) その個体の子孫のうち `NecessaryAlways` で繋がらない物を「親が閉じた」で閉じる。(c) `NecessaryAlways` の子への Remove は、親が Ready に達するか終わるまで遅らせる（K1a のまま）。締切を越えた群の、Ready の前の個体の需要が 0 になった時は、閉じずに「需要 0 の予約」の事実を立て、Ready の後に「取り下げ」で閉じる | `05-scene.md:791,797,809`、`SceneDirector.Instances.cs:1302-1313`、`SceneDirector.TreeClosure.cs:301-313` | (a) は K1a の受理の拒否（「祖先が Remove を遅らせている」）と合流の条件のまま。(b) は API の時点の閉じ（K1a の R7 の「外からの Remove による閉じ」と同じ手順で、組は閉じる子孫）として書く。Ready の後の閉じは R7 の閉じる規則「遅らせた Remove が効く」で行う。**(b) を API の時点の閉じとして書けず、閉じる規則か pump に新しい契機が要るなら、Δ1 は D2 の対象である** |
| Δ4（求め直しの救済） | 需要 0 の予約を持つ個体は、Ready の後に閉じる時点の前に新しい要求が合流すれば、予約を解く（閉じない） | `05-scene.md:797`、`SceneDirector.Instances.cs:306,347` | 予約は「立てたら戻さない事実」でないので、Δ4 は事実の取り消しになる。**取り消しを事実として書けない（R1 を変える）なら、Δ4 は D2 の対象である** |
| Δ5（drain） | 閉じた個体の子孫のうち、締切を越えた群に居て Active の前の個体は、閉じずに「親の閉鎖の予約」の事実を立て、Active に着いた時に「親が閉じた」で閉じる。締切の前の群は今の中核のまま閉じる | `05-scene.md:828`、`SceneDirector.TreeClosure.cs:540-597` | Active に着いた時の閉じは R7 の閉じる規則「遅らせた Remove が効く」と同じ規則（遅らせた閉じが効く）で行う |
| Δ6（`AddChild` の子の開始） | 親の個体を指した要求は、受理の時に親が Active なら子を今の中核のとおり始め、そうでなければ子は親の Ready の後に枠を取る。待っている間に親の部分木が閉じたら、子は「親が閉じた」で閉じる | `SceneDirector.Loading.cs:665-671,918-928` | 受理の時の親の状態は、受理の時に個体へ書く事実（受理の後に変えない） |
| Δ7（自動生成の祖先と、ロード中の祖先の子） | 名前だけの `Add` で、(i) 祖先を作った時、(ii) 親の名前の、まだ枠を取っていない次の世代に結んだ時、(iii) ロード中（Active の前）の生きた祖先に合流した時、の 3 つで、要求の子は、親が PreLoad を終えた時点で枠を取り、親の実体のロードは、その子の PreLoad の後に始まる（定義の持ち物の子と同じ待ち） | `SceneFailureReclaimTests.cs:270-291`、`SceneDirector.Instances.cs:295-307` | (i)〜(iii) の区別は、受理の時に子へ書く事実 |

- 「予約」「遅らせた閉じ」（Δ1・Δ5）は閉じる規則を増やさず、K1a の「遅らせた Remove が効く」と同じ規則で効かせる。閉じる規則を 3 つ目に増やさない（K1a の判断点の (a)）。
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

併せて、`delta-<Δ>` の組の違いを Δ ごとの影響として書き、`SceneState` の通知と実際の遷移の違い（`transition` と `notice` の列の差）を Director の台本ごとに書く（program の SS-5 の 4 の「`SceneState` の通知の順」）。

- ここでは答えない問いと所有する後続:
  - Δ の採否、K2 を今の契約のまま配線するか → K2 の A0（owner）
  - 今の Director の完了の順の総当たり → K2 の A0（このスライスの 1 本の所要で判断）
  - 原因 4（Director の欠陥）の修正 → program の SS-5 の後続の入力に書き、所有するスライスは K2 の A0 で決める
  - Unity の上の実の I/O、VfxSystem、Update の gate、pump の走査の費用 → K2 の A0
  - 戻らない段からの出口 → §2.6 の未決事項
  - `grid` の形の上の変種、一様な入れ子の順、遅らせた解放、隔離の解除 → K3・K4（`grid` の上の変種は K2 の A0 が要ると決めたら）
  - K1a の契約の例が 2 箇所（`tools/SceneKernelOfflineTests/KernelContractCases.cs` と `Core/` の写し）に在る事の解消 → K2（配線の後に、写しを正にして K1a の側を消すか決める）。それまでは AC-2 の (3) と AC-8 が 2 つを結ぶ
  - 変種の切替の撤去 → K2（採った Δ が決まったら、外した切替を消す）
- 判定定義（patch の名指しが複数の時は全部が `FAIL` である事を求める）:
  - **GO:** AC-1〜AC-10 の全部が満たされる。`MISMATCH` の数は GO に影響しない。
  - **NO-GO:** どれか 1 つでも満たされない。差し戻して直す。

### 2.5 判断点と停止規則

- **D1（Phase B の中。比べる道具の判断点）:** B は、`Core/`、中核の adapter（既定の中核だけ）、Director の adapter を先に作り、台本 `single_lifecycle`・`child_end_restarts_parent`・`required_child_failure_fails_parent` の 3 本で AC-4 の (1)(2)(5) を流し、`default` の組の種類ごとの最初の違いを出して止まる。次のどれかなら、変種へ進まずに Phase A へ戻す: (a) 決定性か frame の待ちの自己検査が通らず、原因が Director の側（`Time`・辞書の順・GC 等）に在る、(b) §2.3 の段の対応の表のどれかを、Director の code か既存の double を変えずに握れない、(c) 1 本の所要が 60 秒を超える、(d) `default` の最初の違いに、§2.3 の「段ではない物」に無い、道具の仕組みから全部の台本で必ず出る違い（台本の中身に依らない違い）が在る。戻した時の答えは「比べられない（どの継ぎ目か）」か、(d) なら比べ方の改訂である。B は D1 の結果（3 本の種類ごとの最初の違い、所要）を §6 に記録する。
- **D2（Phase B の中。変種の判断点）:** B は変種を Δ ごとに書き（Δ6 → Δ7 → Δ1 → Δ4 → Δ5）、各 Δ で、§2.3 の変種の表の「書き方の決まり」を守ったまま、K1a の判断点の 3 つ（(a) 閉じる規則を 3 つ目以上に増やす、(b) 子の種類か定義の順ごとの分岐を閉じる規則か pump に足す、(c) 片付けを始める箇所を 2 つ以上にする）か、表の太字の条件（R1 を変える等）のどれかが要ると分かったら、その Δ の切替を作らない。§6 に、当たった条件と、そう判断した規則と code の行を書く（判定 C が AC-10 で確かめる）。作らなかった Δ は答えの表に「今の形で切れない」と理由を書き、`today` はその Δ を入れたままの変種にして、行の id に書く（例: `today-keeping-Δ5`）。その Δ の `delta-<Δ>` の組、AC-5 の (2) の行、§5 の該当の patch は無しにする。これは答えで、Phase A へは戻さない。全部の Δ を切れなかった時は、`today` の組は無しで、答えはその事である。
- 探索の所要（AC-2）が 900 秒を超えたら、または CI の job が所要で落ちたら、B は予算を減らさずに止め、所要の内訳を記録して Phase A へ戻す。
- 停止規則: 進める最低条件を満たし、現在の問いに致命的な反証がなければ GO で終了する。最低条件未達のまま終了しない。
- A3 後の例外承認: なし
- 決定記録: なし

### 2.6 本文へ転記した実装制約と、未決事項

- 中核の型は全部 `internal`、名前空間は `OneStarMaker.Runtime.SceneSystem.Kernel`、中核は 1 つの thread、時刻・乱数・環境変数を読まない、C# 9、`Nullable` enable、.NET Standard 2.1 の範囲（K1a §2.5 と同じ）。
- 比べる道具は `OneStarMaker.Tests` の assembly（既存の asmdef）の `Tests/Scene/KernelComparison/` に置く。名前空間は `OneStarMaker.Tests.SceneSystem.KernelComparison`。`Core/` の source は .NET でも compile できる形（C# 9、`netstandard2.1` の範囲、`#if` なし）。新しい asmdef を作らない。
- Unity の test で `Task.Delay` / `Thread.Sleep` を使わない。静まりは frame の進行と観測の写しの比較で決める。
- 新しい `.cs` は先頭に `#nullable enable`。`record` を使わない。破棄されうる `UnityEngine.Object`（新しい `UIView` の派生、GameObject）は `== null` / `!= null` で判定し、test の TearDown で `DestroyImmediate` する。
- `LogAssert.ignoreFailingMessages` は test の中だけで変え、TearDown で元へ戻す。
- **未決事項（owner の価値判断）:**

| # | 決める事 | 推奨 | 理由 | 認めない時 |
|---|---|---|---|---|
| U1 | 戻らない段からの出口（「段を見限った」を `ReleaseFailed` と同じ種類の事実にするか。コメント 7885888791 の §2）を、このスライスで扱うか | 扱わない。K2 の前の規則の組の改訂で決める | 中核の規則の組を変える判断で、hook が戻らない時に部分木・名前・待ち手をどこまで止めるかという保証の変更である。このスライスは今の Director との突き合わせで、今の Director には同じ出口が無い（Director の閉鎖だけ）ので比べる相手が無い。配線の前に入れれば片付けの出口は 2 本にならない（コメントの懸念）ので、K2 の前で間に合う | このスライスで扱うなら、中核に事実の席を足し、K1a の検査の行列で確かめる作業が加わる |

## 3. 責務マップ

行数は予想。既存の file の変更は `Kernel/` の 4 file と `tools/SceneKernelOfflineTests/` の file だけである。

**中核（`unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel/`。製品から呼ばない）**

| file | 責務 | 変える理由 | 所有者・寿命 | 依存 | 公開面 | テスト境界 | 行数（今 → 予想） |
|---|---|---|---|---|---|---|---|
| `KernelContractVariant.cs`（新） | 外す Δ の組を表す値 | 写す契約の変更が増える時 | 生成時に渡し、不変 | 無し | `internal readonly struct` | 単独では検査しない | 0 → 50 |
| `SceneKernel.cs` | 変種を受け取り、guard と規則へ渡す。Δ1 の (b) の API の時点の閉じ、Δ5 の遅らせた閉じの伝播 | Δ の写しが変わる時 | 同上 | 下の全部 | `internal` | .NET と Unity の adapter から | 980 → 1,060 |
| `KernelGuards.cs` | Δ1・Δ6・Δ7 の表の行（遅らせた Remove の条件、枠、実体のロードの待ち） | 同上 | 状態を持たない | `KernelInstance`、変種 | `internal static` | 同上 | 288 → 370 |
| `KernelRequests.cs` | Δ1・Δ4 の需要 0 の予約と、その解き方。Δ6・Δ7 の受理の時の事実 | 同上 | 規則だけ | 同上 | `internal static` | 同上 | 198 → 250 |
| `KernelInstance.cs` | 予約と受理の時の事実の欄 | 個体の欄が変わる時 | `SceneKernel` が持つ | `SceneState` | `internal` | 同上 | 98 → 115 |

- `SceneKernel.cs` は 500 行の警報を既に越えている（K1a で分けない判断をした）。足すのは変種の受け渡しと Δ1・Δ5 の伝播の分岐だけで、pump の規律の 1 つの理由のまま。K1a の判断を変えない。
- 変種を `SceneKernel` の生成引数にする理由: K1a の `scanBackward` と同じく検査のための引数で、製品の挙動を選ぶ設定ではない事を comment に書く。Runtime の assembly（製品の build）に分岐として入るので、撤去の所有者を §2.4（K2）に書いた。

**比べる道具（`unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/`。`OneStarMaker.Tests`）**

| file | 責務 | 変える理由 | 依存 | 行数 |
|---|---|---|---|---|
| `Core/ComparisonScript.cs` | 台本の歩の型、台本の型、`Arm` の語彙 | 歩の種類が増える時 | `SceneState` | 180 |
| `Core/ComparisonTrace.cs` | 観測の種類と写しの型、写しの表、種類ごとに比べる関数、答えの行の文字列 | 観測の種類と比べ方が変わる時 | `SceneState` | 300 |
| `Core/ComparisonCases.cs` | §5 の台本の全部（定義、歩、`Arm`、UI の有無、Δ の印、写した K1a の期待、golden の期待） | 台本が増える時 | `ComparisonScript` | 1,000 |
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
| `KernelScenarios.cs` | 名前つき 21 シナリオを `today` で流す行 `explore-today:<id>` | +40 |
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

  **(b) K1b の台本**（新しい物。期待は書かない。比べるだけ）

  | id | 定義 | 歩 | 見る事 | Δ の印 | UI |
  |---|---|---|---|---|---|
  | `single_lifecycle` | A: 根 | Add(A) → Flow → Remove(A) → Flow | 1 個体の生成と撤去の全部の段と通知の順（D1 の 1 本目） | — | 有 |
  | `viewin_failure_then_viewout` | A: 根 | Add(A) → A の PreLoad・実体・論理を成功 → A の ViewIn を失敗 → Flow | ViewIn の失敗の後に ViewOut が始まるか（K1a §2.4） | — | 有 |
  | `viewin_inflight_remove` | A: 根 | Add(A) → A の PreLoad・実体・論理を成功（ViewIn は始まっている）→ Remove(A) → A の ViewIn を成功 → Flow | ViewIn の途中で閉じた時の ViewOut と通知の順 | Δ1 | 有 |
  | `remove_after_deadline_before_ready` | A: 根 | Add(A) → A の PreLoad を成功（実体のロードは始まっている）→ Remove(A) → Flow | 締切の後・Ready の前の Remove（保留） | Δ1 | 無 |
  | `remove_before_deadline` | A: 根 | Add(A) → Remove(A)（PreLoad は始まっている）→ A の PreLoad を取消 → Flow | 締切の前の Remove（取消の掃除）と、実体の無い世代への unload | — | 無 |
  | `withdraw_after_deadline_then_readd` | A: 根 | Add(A) → A の PreLoad を成功 → Withdraw(A, 0) → Add(A) → Flow | 締切の後の取り下げの直後の求め直し | Δ4 | 無 |
  | `withdraw_after_deadline_no_readd` | A: 根 | Add(A) → A の PreLoad を成功 → Withdraw(A, 0) → Flow | 締切の後に需要が 0 になった個体の終わり | Δ1 | 無 |
  | `scopeless_generation_then_next` | A: 根 | Add(A) → Withdraw(A, 0)（scope を作る前に）→ Add(A) → Flow | scope を作らずに終わる世代の後の、同じ名前の世代の名付け | — | 無 |
  | `parent_remove_while_child_loading_after_deadline` | P: 根、D: P, dem | Add(D) → P を Ready まで、D の PreLoad の成功まで進める（D の実体のロードは始まっている）→ Remove(P) → Flow | 閉じた部分木の、締切を越えたロード中の子孫（drain） | Δ5 | 無 |
  | `parent_remove_while_child_preloading` | P: 根、D: P, dem | Add(D) → P を Ready まで進める（D の PreLoad は始まっている）→ Remove(P) → D の PreLoad を取消 → Flow | 締切の前の子孫は今の中核のまま閉じる | — | 無 |
  | `remove_deferred_closes_ondemand_subtree` | P: 根、D: P, dem | Add(P) → P の PreLoad を成功（実体のロードは始まっている）→ AddChild(P, D) → Remove(P) → Add(D) → Flow | 保留の個体の子の要求と、保留の後の受理（Δ1 の (a)(b)） | Δ1 | 無 |
  | `addchild_before_parent_active` | P: 根、D: P, dem | Add(P) → P の PreLoad を成功 → AddChild(P, D) → P の実体・論理・表示を成功（`OnStabled` は始まって戻さない）→ P の `OnStabled` を成功 → Flow | Δ6 の対照（研究 §11.3 の 5 の (a)） | Δ6 | 無 |
  | `addchild_after_parent_active` | P: 根、D: P, dem | Add(P) → Flow → AddChild(P, D) → Flow | 受理の時に親が Active の子はすぐ始まる | Δ6 | 無 |
  | `auto_ancestor_child_preload_order` | P: 根、D: P, dem | Add(D) → P の PreLoad を成功 → Flow | 自動生成の祖先の、子の PreLoad と親の実体のロードの順（研究 §11.3 の 5 の (b)。Δ7 の (i)） | Δ7 | 無 |
  | `join_loading_ancestor_child_order` | P: 根、D: P, dem | Add(P) → P の PreLoad を成功 → Add(D) → Flow | ロード中の生きた祖先に合流した子の順（Δ7 の (iii)） | Δ7 | 無 |
  | `next_generation_parent_child_order` | P: 根、D: P, dem | Add(P) → Flow → Remove(P) → Add(D) → Flow | 親の名前の次の世代に結んだ子の順（Δ7 の (ii)） | Δ7 | 無 |
  | `reentry_sync_failure_first_required_child` | P: 根、A: P, req、B: P, req | Arm(A の PreLoad の開始, 同期に失敗) → Add(P) → P の PreLoad を成功 → Flow | 見る順（作った順）で決まる再入の結果が、Δ に依らずに今の製品と合うか（K1a §2.4 の 3。B の PreLoad が始まるか） | — | 無 |
  | `reentry_added_notice_removes_parent` | P: 根、A: P, req、B: P, req | Arm(A の `Added`, Remove(P)) → Add(P) → Flow | 同上（必須の子の `Added` の受け手からの親の Remove） | Δ5 | 無 |
  | `state_notice_vs_transition` | P: 根、C: P, req | Add(P) → Flow → Remove(P) → Flow | `SceneState` の通知と実際の遷移の順（`transition` と `notice` の差）。親子で | — | 有 |

  `Flow` を途中で止める歩（「P を Ready まで」等）は、B が個別の `Complete` の列に展開して書き、AC-8 で照合する。

- **golden の表**（AC-4 の (5)。Director の adapter の観測を、既存の Director の test の言明から起こした期待と照合する。B が表の言明を観測の列に起こし、判定 C が AC-8 と同じく照合する）

  | 種類 | 台本 | 期待の出どころ（既存の test の言明） |
  |---|---|---|
  | `stage`・`pending` | `auto_ancestor_child_preload_order` | `SceneFailureReclaimTests.cs:270-291`（子の PreLoad の間、親は `PreLoaded`、親の実体のロードは後） |
  | `transition`・`notice` | `single_lifecycle` | `SceneLifecycleManager` の許可表の順（`PreLoading`→`PreLoaded`→`Loading`→`Loaded`→`WaitLoadChildScene`→`Initializing`→`Stable`→`PreUnloading`→`PreUnloaded`→`Unloading`→`Unloaded`→`AfterUnloading`）と、`SceneDirector.Loading.cs:1320` の PreLoading の通知が遷移の前に出る事 |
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
  | `notice` | 1 つの通知を、前の通知と入れ替える |
  | `lifecycle` | 終わりの理由を替える |
  | `pending` | 1 つの写しから 1 つ消す |
  | `outcome` | 要求の結果の理由を替える |
  | `quarantine` | 隔離の印を消す |
  | `script` | 最後の歩を `Unissuable` にする |

- **変種の除外**（`explore-today:<id>` で外す検査。外すのは、表の条件に当たる個体だけで、条件は中核が立てる予約の印ではなく、偽の port の記録から読む）:

  | 記号 | 外す個体 | 理由 |
  |---|---|---|
  | S13（需要の無い要求の持ち物は Ready に達しない） | 群の根が `PhysicalLoad` を始めた後に需要が 0 になり、その後に Ready に達した個体（Δ1 を外した変種だけ） | 今の契約は、締切の後に需要が 0 になった個体を Ready まで進める（`05-scene.md:797`） |
  | S5 の後半（閉じた個体の下に閉じていない個体は居ない） | 親が閉じた時に、自分の群の根が `PhysicalLoad` を始めていて、自分が論理の段の成功の前だった個体の、論理の段の成功までの前進（Δ5 を外した変種だけ） | drain（`05-scene.md:828`） |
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
  | Q8 | Δ6 の切替が何も変えない | `K1B-DELTA Δ6 EFFECTIVE`（台本 `addchild_before_parent_active`） |
  | Q9 | Δ7 の切替が何も変えない | `K1B-DELTA Δ7 EFFECTIVE`（台本 `auto_ancestor_child_preload_order`） |
  | Q10 | Δ1 の切替が何も変えない | `K1B-DELTA Δ1 EFFECTIVE`（台本 `remove_after_deadline_before_ready`） |
  | Q11 | Δ4 の切替が何も変えない | `K1B-DELTA Δ4 EFFECTIVE`（台本 `withdraw_after_deadline_then_readd`） |
  | Q12 | Δ5 の切替が何も変えない | `K1B-DELTA Δ5 EFFECTIVE`（台本 `parent_remove_while_child_loading_after_deadline`） |
  | Q13 | 変種の既定を「全部外した」にする | .NET の `--only explore:single`（AC-1 の (6) の数が base と違う） |
  | Q14 | Δ1 を外した変種が、遅らせた Remove を Ready の後に効かせない（閉じないまま残す） | .NET の `--only explore-today:single` |
  | Q15 | 中核の adapter が、台本の `Complete` を処理待ちを通さずに、次の `StartStage` の中で同期に呼ぶ | `k1a-copy:child_end_restarts_parent`（.NET） |

  D2 で作らなかった Δ の patch（Q8〜Q12・Q14 の該当の行）は無しにする。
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

## 6. Phase B 実装結果

未着手

## 7. Phase C

未着手

## 8. Phase C'

対象外（`risk: normal`）

## 9. Phase D

未着手
