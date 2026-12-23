# Scene の寿命の中核の直し: 出入りの費用、規模の上限、退場の 2 つの規則（.NET だけ）

## 0. メタデータ

- type: `slice`
- status: `C`（発見 C 完了、阻害の指摘 0 件。判定 C は GO（2026-12-24、§7）。A3 の revision 1 のまま。全回帰ゲートは不成立（owner 受容、`2a17a6d0`、failed 1、§7）。次は Phase D）
- branch: `claude/scene-kernel-cost-2a24ea`（PR の base は `develop`）
- implementation base commit: `4bfbe8e6`（判定 C の前に取り込んだ `develop`。[PR #324](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/324) のマージ）。Phase B と発見 C の base は `86be49c9`、凍結の時の base は `50393f95`（[PR #325](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/325) のマージ）。3 つの間で、中核・比較・検査の directory に差は無い。試作と数は、さらに前の `1dac28f4` で取った（code と行番号は同じ）
- implementation head commit: `21e46346`（`develop` の取り込み。中核・比較・検査・CI の file は、発見 C が読んだ `e676b830` と同じ。段 1 は `651a97ab`、段 2 は `c80bd624`、外部実装レビューへの対応は `b56a8f00`）
- A3 凍結記録: 承認者 owner（root）、2026-12-23、対象 revision 1（この commit）。根拠: owner が chat で「`k2a-wide` の流し直しが終わったら凍結する」と決め、進行役の session がこの session へ伝えた。条件の `k2a-wide` は 33 件が全部 `PASS`（§4 の試作）
- workflow task: `scene-kernel-cost`
- risk: `normal`。理由: 中核は製品から呼ばれない（§2 の I1）。公開 API・asmdef・`SceneState`・製品の寿命の code を変えない。誤りが残っても製品へは届かず、製品へ配線する K2c は `high` で全部の工程を通す。検査そのものも対象なので、誤った実装の patch を受け入れ条件に置く
- owner: root（依頼者）
- created: 2026-12-23
- expires: 2027-02-28、または置き換える revision。期限時は owner が更新・廃止を判断する
- harvest to: 規則・上限・検査の説明は `tools/SceneKernelOfflineTests/README.md`（B で更新する）。結果と次のスライスへの入力は [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9。`unity/Assets/Docs/Architecture/` は変えない（製品の契約を変えないため）
- Phase A snapshot の取得案内・状態: 不要（Git の外の補助 file・期待値 file・照合 script を使わない）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 確認済み（ローカル固定、未昇格）。tag `evidence/scene-kernel-cost/1`。判定 C の判断担当が、git 管理外の既存の置き場の取得案内から取得し、manifest の全 file の hash と中身を読んだ（作成: 判定 C の実行担当）。全回帰ゲートの原記録は別の bundle に在る（ローカル固定、未昇格。作成した担当が別 process で取得し、8 file の hash が原 file と一致。取得案内は同じ置き場。引渡し先: 進行役、次の担当）
- C' blind bundle の取得案内・状態: 対象外（`risk: normal` で独立レビューと証拠の監査を省く）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（進行役。owner が最初の依頼でマージを承認済み）。全回帰ゲートの失敗 1 件は、2026-12-24 に owner が受容した（§7）。残りは harvest、この HANDOFF の削除、最終の head の CI、マージ、後始末
  - 引き継ぐ commit: この票を含む commit。SHA は [PR #326](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/326) の状態ブロックの `引き継ぐ commit` に在る（進行役が push の後に直す）。implementation head との差は `docs/handoff/` だけ
  - 入力（読む範囲）: この HANDOFF の §0・§5 の「全回帰ゲートの適用除外」の行・§7 の「判定 C」と「全回帰ゲート」、`flow.md` の「全回帰ゲート」と「既知の失敗の受容」、`tools/Harness/README.md` の停止規則
  - 必要な権限: Unity のバッチテスト（sandbox 外）、Artifact Storage の通常操作
  - **判断担当の作業:** 済み（owner の受容。§7）
  - 停止規則: 受容できない失敗は、流し直さずに報告して B へ戻す。既知の終了 stall は、停止規則と `flow.md` の例外のとおりに扱う
  - どの担当も: push、PR の状態ブロックの更新、次の担当の起動は進行役が行う。owner は途中で答えられないので、確認が要る所は止めて報告に書く
  - 引き渡さないもの: 次のスライス（`未確認` の test の追加測定）の着手

## 1. 目的と対象外

- 目的: Scene の寿命の中核が、Scene の出入りを何度繰り返しても重くならず、決めた規模までの親を、待つ段が無ければ 1 回の撤去の呼び出しで外し切れるようにする（条件は D1）。そのうえで、`OnInitialize` が済んだ Scene には、論理の段が失敗した時を除いて後始末の hook が 1 回呼ばれ（E3）、入場の演出の途中でも撤去が始まるようにする。これが中核の規則を増やさずにできるかを確かめる。できなければ、中核への置き換えを中止する。
- 利用者: なし（中核は製品からまだ呼ばれない。後で配線する framework の実装者と、置き換えを続けるかを決める owner が結果を読む）
- 対象外: 製品（`SceneDirector`）への配線と、Unity の上の費用の測定（次のスライス。program §9「次の作業」の 2）。中核の口の追加（同 1 の最後の項）。O9 の直し（同 3）。Δ1・Δ4〜Δ7 の採否。上限を超える規模の保証。旧い入口の削除。
- 現況（base で測った数。.NET 8 Release、段が全部同期に成功する port、この PC）:
  - 終わった個体を捨てない。同じ子の出入りを 4,096 回繰り返すと 4,097 個体を持ち、64 往復の所要は 0.5 ms から 16.7 ms へ伸びる。
  - 親の撤去の所要は、個体の数の三次で伸びる: 59 個体で 2〜3 ms、129 で 19〜29 ms、256 で 146〜210 ms、601 で 1.9〜2.3 秒。1,201 個体は約 15 秒の後、999 個体が終わった所で歩の上限（10,000。1 個体に約 10 歩）の例外になる。
  - 三次になる理由: pump は 1 歩ごとに全個体を見直し（二次）、その中で待っている個体ごとに「同じ撤去の仲間が全部退場したか」「全部の実体が外れたか」を全個体から数え直す（`KernelGuards.MayLeaveUpperStages`・`MatesReleased`）。
  - 論理の段が失敗か中断で終わった個体は、`OnInitialize` が済んでいても `LogicExit`（`OnPreUnLoaded`）を通らない（段の表の「出口が要るのは、成功した時から」）。
  - 閉じた個体は、走っている段が `OnStabled` でなければ戻りを待つ。`ViewIn` も待つ。
- UC ごとの利用者の入力: なし

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: **「閉じる規則 2 つ・片付けの始まり 1 つのまま、出入りの費用を一定にし、上限の規模の撤去を D1 の条件で 1 回で終え、N7・N13 を今の製品の側へ直せるか。」**

### 2.0 決めた事

| # | 決定 | 理由 |
|---|---|---|
| D1 | **規模の上限は、1 回の撤去で閉じる個体 256。** 撤去する個体自身と、一緒に閉じる子孫の数で数える。**1 回の呼び出しの中で全部終わると言うのは、次の 4 つが揃う時だけ**（2 つ目は A3 の後に足した。§2.3 の決定記録）**:** 対象が全部 Ready、その `Remove` が保留されない（必須の子への `Remove` は、必須の鎖の上の親が Ready になるまでと、祖先の遅らせた `Remove` が効くまで保留する）、出口の段が全部同期に成功する、通知の受け手から API を呼び足さない。256 は撤去する部分木の規模で、1 回の pump 全体の量ではない（下の「D1 の外」）。超えた時は今の振る舞い（歩の上限の例外）のままで、保証しない | SampleGame で最大の親は季節で、部分木は自分を含めて最大 116 個体（春。直接の子 57、セル 54）。季節の常駐は切替の途中を除き 1 つで、2 つが重なっても 232。256 はその上の切りのよい数で、約 2,560 歩なので歩の上限 10,000 の 4 分の 1 で済む |
| D2 | 上限は、D1 の条件と「D1 の外」の 2 点と一緒に、`SceneKernel` の歩の上限の説明文と tools の README に書く。実行時に数えて断る検査は足さない | 超えた時の振る舞いは今のままでよい（owner）。数える code は守る物が無い |
| D3 | **中核は、終わっていない個体だけを持つ。** 個体が終わった歩で、中核の一覧と親の子の一覧から外す（残りの並びは作った順のまま）。空いた席・終わった id の一覧・旧い個体を指す表も残さない。閉鎖（`Dispose`）は、一覧の写しを回す。**終わった個体の結果は、中核ではなく個体の object に残す:** 終わりの理由（`Ended`）と、部分木の解放の失敗（`SubtreeReleaseFailed`）。後の方は、個体が終わる歩で、外す前に親の object へ書くので、子が先に外れても親の結果は欠けない。外す時も、待ち手を決着させた後も、消さない | 旧い id を引ける表を残すと、回数に比例して増える |
| D4 | API と port の呼び出しは、id の整数ではなく個体の参照で相手を指す。個体の番号は、作った順の通し番号として残す（記録用）。終わった個体への `Remove` は、個体が終わった時に確定した `Ended` と `SubtreeReleaseFailed` を使い、何回呼んでも `Abandoned=false` でその場で決着する。終わる前の見限りで渡した結果（`End=None`・`Abandoned=true`）は書き換えないので、終わった後の結果とは違ってよい（`abandon-case:hung_preload` の今の契約）。同じ名前の新しい個体には触らない | 終わった個体への `Remove` の結果、遅れて戻る失敗の印は、個体の object 自身が持てば足りる。寿命は、参照を持つ呼び手が決める（呼び手が捨てれば GC が回収する）。K2c の `SceneInstance` とも 1 対 1 に対応する |
| D5 | 親は、定義の持ち物の子ごとに「まだ作っていない / 作った / 終わった事が在る」を、定義の数だけの固定の長さの欄で持つ | 今は終わった子の object を数えて答えている問い 2 つ（作り直さない、PreLoad を待たない）の事実の置き場。出入りで増えない |
| D6 | 仲間の退場と実体の問いは、**規則の 1 周の間だけの控え**で答える。閉鎖の根ごとに 1 回だけ部分木を見る。**規則の周の始めに必ず空にし、pump を出る時も（例外で出る時も）空にする** | 1 周の間は状態が変わらない（port と受け手を呼ぶのは周の外の `FlushEffects` だけで、進めなかった `Step` が書くのは自分の `PhysicalGatePassed` だけ）ので、答えは今と同じ。増減を数える欄を個体に持たせる案は採らない: 欄の更新を閉じる所・進む所・終わる所の全部へ足す事になり、漏れが寿命の誤りになる。見直しを「変わった個体だけ」にする案も採らない: 見る順が再入の時の規則（`reentry_follows_creation_order`）で、変えると契約が変わる |
| D7 | 残る費用は個体の数の二次（1 歩ごとに 1 周）。これは直さない | 上限の中で足りる（§4 の試作で 256 個体が 4〜44 ms） |
| D8 | **N7: 論理の段が「中断」で戻った時も、出口が要る。** 中断は、`OnInitialize` が済んだ後に個体が閉じていたので `OnLoaded` を始めなかった、という結果。今も在る中断の分岐で深さを 1 つ進める（1 行）。`OnInitialize`・`OnLoaded` が自分で例外を投げた「失敗」では、個体が先に閉じていても `LogicExit` を通らない。段の表は変えない。port は、`OnInitialize` が投げた時は、閉じていても「失敗」で返す | 今の製品と同じにする（下の「D8 と今の製品」）。**採らなかった案:** 論理の段を始めたら、失敗でも必ず呼ぶ。利用者の `OnPreUnLoaded` に「途中で失敗した状態に耐える」という新しい条件を課す契約の変更になるので、この段では採らない |
| D9 | N7 で通る出口は、`SceneState` を足さない。`LoadCanceled` を書いた個体は `PreUnloading`・`PreUnloaded` を書かず、`AfterUnloading` へ進む | `SceneLifecycleManager` の許可表は `LoadCanceled` から `AfterUnloading` だけを許す。14 値と表は変えない |
| D10 | **N13: 閉じた個体は、退場してよくなった時点で `ViewIn` を切り離し、`ViewOut` を始める。** 切り離す歩で深さを `Active` に上げるので、`ViewOut` から始まる。切り離した後の戻りは待たず、走っている段にも触らず、失敗だけを 1 回記録する（個体が終わった後でも。成功は記録しない）。切り離すのは `ViewIn` だけで、`Logic` は今までどおり待つ。退場してよくなる前に戻れば今までどおり: 成功なら `ViewOut` を通り、失敗なら通らない | `OnStabled` と同じ扱い。退場の順（子が先）は変えない。`ViewIn` に失敗した個体へ `ViewOut` を出さないのは、O9 の決定（表示が成立しなかった View に余分な `ViewOut` を出さない）と同じ |
| D11 | **探索の状態の数の上限（`KernelExplorer.MaxStates`）を、段 2 で 12,000,000 から 60,000,000 へ上げる。** 探索の形と予算は減らさない | N13 で `k2a-wide` の 6 件が今の上限を超える（§4 の試作。最大は 4,612 万）。形を小さくすれば上限に収まるが、base で確かめていた範囲が減る。CI の群の形は今の上限の中なので、CI のメモリは変わらない |
| D12 | **調べた個体・候補の数を、検査の build の中だけで数える。** `Kernel/KernelScanProbe.cs` に `Look(int)` を 1 つ置き、中核の繰り返しの本体の先頭と、list・配列を端から探すか詰める呼び出し（`Remove`・`RemoveAt`・`Exists`・`FindIndex`・`IndexOf`・`ToArray`）の前で呼ぶ（後の方は要素の数を足す）。除くのは、`KernelDefinitions` の組み立てと、検査が使う `KernelSnapshot` だけ。`Look` には `[Conditional("OSM_KERNEL_SCAN_PROBE")]` を付け、数の欄（thread ごとの static）も同じ記号の `#if` の中に置く。記号を定義するのは `SceneKernelOfflineTests.csproj` だけ | 持つ数が同じでも、終わった通し番号まで空振りで回す実装は在りうる。`CountRule` は進んだ歩だけを数えるので、代わりにならない。記号の無い build（製品）では、呼び出しと数の欄が compile の時に消え、呼ばれない空の method が 1 つ残るだけ。常設の計測・履歴は足さない |

- **D1 の外（保証しない事。D2 の説明文と README にも書く）。**
  - 歩の上限（10,000）は、1 回の pump 全体で数える。通知の受け手から再入した Add・Remove も、同じ pump の歩に入る。だから、1 回に閉じる個体が 1 つでも、「終わりの通知で次を Add、Added で Remove」を続ければ上限の例外になる（外部計画レビューの測定では、588 世代が終わった後）。歩の上限は上げない。
  - 戻らない段が在れば、`Remove` は未決着の待ち手を返して戻る。Logic が戻らない個体がその例で、D10 の後も待つ（切り離すのは `ViewIn` だけ）。非同期の強制終了は作らない。
- **D8 と今の製品。** 今の製品は、ロード中の Scene への撤去を Ready まで保留し、Active まで進めてから外す（`SceneDirector.Unloading.cs:101-105`）。だから、`OnInitialize` の途中で親か自分が外されても、`OnPreUnLoaded` は来る（K2b の観測 O4b とも合う）。`OnInitialize`・`OnLoaded` が自分で例外を投げた Scene は、取消の掃除（`SceneDirector.FailedLoadCleanup.cs:141-163` から `SceneDirector.Unloading.cs:568`）へ回り、`OnPreUnLoaded` は来ない。D8 はどちらも同じにする。
- **D8 は規則の数を増やさない（中核の code で確かめた）。** 変わるのは、段の完了を書く `ApplyCompletion` に既に在る中断の分岐の中の 1 行で、深さを「論理の段に入った」へ進めるだけ。閉じる規則（`ClosingReason`）の 2 つ、下りへ移る所（`Step` の 1 箇所）、出口を始める所（`StepDown`）には触らない。`LogicExit` は、成功した個体と同じ `StepDown` の行が、深さから始める。子の種類・定義の順・閉じた理由の分岐も増えない。

### 2.1 進める最低条件

**不変条件**

- **I1 製品の振る舞いを変えない。** 崩しうる経路: 中核の file は Runtime の assembly に在り、製品の code が参照を足せる。探索した境界: `SceneSystem.Kernel` の参照は、base で `Kernel/` と検査だけ。未確認: なし。
- **I2 段 1 は、中核の観測できる振る舞いを 1 つも変えない。** 崩しうる経路: 終わった個体に頼っていた問い（`HasChildNamed`・`OwnedSubtreePreLoaded`・終わった個体への `Remove` の結果（部分木の解放の失敗を含む）・遅い `OnStabled`・部分木の解放の失敗）、控えが古くなる事、終わった個体を外す事で変わる走査の順。探索した境界: `Children` と `_instances` を読む所の全部（`KernelGuards`・`KernelRequests`・`SceneKernel`・`KernelNameSlots`・`KernelSnapshot`）。未確認: なし（全探索の数の一致が見る。ただし、全探索は終わった個体への `Remove` を列挙しないので、その結果は `case:removed_again_after_release_failure` が見る）。
- **I3 閉じる規則は 2 つ、片付けの始まりは 1 つのまま。** 子の種類・定義の順の分岐を足さない。崩しうる経路: N7・N13 を、専用の片付けの道で書く。
- **I4 撤去の順（子が先、仲間が全部退場してから実体を外す）と、段と出口の対は、N7・N13 の後も破れない。** 崩しうる経路: `ViewIn` の切り離しを、子の退場より先に行う。論理の段の中断の後の出口を、子の終わりより先に始める。
- **I5 検査は、上の規則を 1 つ壊した中核を赤にする。**

**成立条件**

- **E1** 出入りを繰り返しても、中核から辿れる object の数が増えない（持つ個体の数と、1 往復の走査の量が増えない）。
- **E2** D1 の条件（対象が全部 Ready、`Remove` が保留されない、段は同期に成功、通知からの追加の API 呼び出しなし）で、上限の規模（256 個体）の親の撤去が、1 回の呼び出しの中で、例外なしに全部終わる。
- **E3** `OnInitialize` が済んだ個体が、論理の段の成功か中断の後に外れる時、`LogicExit` が 1 回だけ走る。論理の段が失敗した個体では走らない。
- **E4** 退場してよい個体が、`ViewIn` の戻りを待たない。
- **E5** 検査の所要が、CI の job の上限の中に余裕を持って収まる。

### 2.2 受け入れ条件

見る所は 2 つ: **段 1 の commit**（費用だけ。B の担当が測り、§2.3 の表で進むか止めるかを決める）と、**最終の head**（段 2 の後。判定 C の担当が見る）。

| | AC-1 | AC-2 | AC-3 | AC-4 | AC-5 | AC-6〜AC-8・AC-10・AC-11 | AC-9 |
|---|---|---|---|---|---|---|---|
| 段 1 の commit（B） | — | ○ | ○（`viewin_never_returns` を除く 5 形。base の規則は `ViewIn` の戻りを待つので、段 1 では終わらないのが正しい） | ○ | ○ | — | (6) だけ ○（B が見る） |
| 最終の head（C） | ○ | 段 1 の commit の記録を読む。疑いが在れば流し直す | ○（6 形） | ○ | ○ | ○ | ○ |

| AC | 条件 | 対象 | 失敗経路 |
|---|---|---|---|
| AC-1 | (1) `git diff --name-only <base> <head>` が、`Kernel/`、`unity/Assets/OneStarMaker/Tests/Scene/KernelComparison/Core/`、`tools/SceneKernelOfflineTests/`、`.github/workflows/offline-checks.yml`（群の追加だけ）、`docs/` だけ。(2) `rg -n "SceneSystem\.Kernel" unity/Assets --glob '!**/SceneSystem/Kernel/**' --glob '!**/Tests/Scene/KernelComparison/**'` が 0 件。(3) `git grep -l OSM_KERNEL_SCAN_PROBE -- ':!docs'` が、`KernelScanProbe.cs` と `SceneKernelOfflineTests.csproj`（と、tools の README）だけ | I1 | 製品の file を変えるか、製品が中核を参照するか、走査の数え方が製品の build で有効になると出る |
| AC-2 | **段 1 の commit** で、base に在る検査が全部 `PASS` し、`explore:`・`explore-today:`・`hazard:`・`abandon-*`（`k2a-wide` を除く）の各 id の `states`・`transitions`・`c1`・`quiescent`・`prunes`・`effects`（§5。遷移ごとの効果の列の hash の和。待ち手の番号と決着の値を含む）が base と同じ。base の値は、base の検査に `effects` の出力だけを足した写しで取る。`GeneratedCases.cs` は base と同じ byte。状態の検査 S29（§5）の違反が 0。段 1 で足す `case:removed_again_after_release_failure` が `PASS`（base の中核でも `PASS` する） | I2 | 状態が変われば数が、効果の種類・順・値と、待ち手の決着の順・値が変われば `effects` が、一覧に終わった個体が残るか並びが変われば S29 が変わる。終わった後に解放の失敗を失えば、足す例が `FAIL` |
| AC-3 | `cost:roundtrip_<形>` 6 件（§5）が `PASS`: 2 往復の後と 1,024 往復の後で、中核から辿れる object の数と、辿った list・配列の要素の数の和が、それぞれ同じ。持つ個体は生きている物だけ。さらに、**2 回目の 1 往復と 1,025 回目の 1 往復で、中核が調べた個体・候補の数（D12。Add の呼び出しから Remove の戻りまで）が同じ** | E1 | 一覧・子の一覧・名前の列・控えのどれかに終わった個体が残るとどちらも増える。空いた席や id だけを残すと、要素の数が増える。何も残さずに終わった通し番号まで回すと、調べた数が増える |
| AC-4 | `cost:limit_<形>` 5 件（§5）が `PASS`: D1 の条件で、256 個体の親を 1 回の `Remove` で外すと、例外が出ず、戻った時に全個体が終わっている | E2 | 歩の上限の例外か、残った個体で `FAIL` |
| AC-5 | `--measure-cost` の、256 個体の撤去の 5 形の中央値が全部 50 ms 以下。測り方: Release、この PC、ほかの重い process（Unity・build・ほかの検査）が無い時。形ごとに、木を作り直しながら暖機 5 回の後に 5 回流し、`Remove` の呼び出しから戻るまでだけを計る。超えた時は、ほかの負荷が無い事を確かめて 1 回だけ取り直し、2 回目も超えたら不合格。**50 ms は、.NET 単体で明らかに重い案を落とす基準で、Unity の上の性能の合格を意味しない**（1 frame の予算より長く、Unity の側の仕事を含まない） | E2（明らかに重い案を落とす） | 仲間の問いを個体ごとに数え直す（base は 146〜210 ms）と超える |
| AC-6 | `case:` のうち §5 の「変わる期待」1 件と、足す 8 件が、前から・後ろからの 2 つの中核の両方で `PASS` | E3・E4・I4 | 出口が来ない・2 回来る・失敗した個体に来る・順が違うと `FAIL` |
| AC-7 | 最終の head の引数なしの run が全部 `PASS`（状態の検査 S21・S28・S29 を含む）。`k2a-wide` も全部 `PASS`（分けて流してよい）。`INCOMPLETE` が在れば GO にせず、§2.3 の「予算の判断待ち」にする | I4・E3・E4 | 出口を残して終わると S21、退場できるのに `ViewIn` を待つと S28、順が違うと S1・S2・S6・S14・S16 |
| AC-8 | §5 の patch の各々を最終の head に当てると、名指しの検査が `FAIL` を出し、終了コードが 0 でない | I5 | `PASS` のままなら、検査がその規則を守っていない |
| AC-9 | 判定 C の担当が code を読み、(1) 閉じる規則が 2 つ（`ClosingReason`）、(2) 下りへ移る所が `Step` の 1 箇所、(3) 出口を始めるのが `StepDown` だけ、(4) 段 2 で足した分岐に子の種類・定義の順・閉じた理由が無い（D5 の欄は定義の持ち物の子の事実で、これに当たらない）、(5) 歩の上限が 10,000 のまま、(6) `Kernel/` の繰り返しと、端から探すか詰める呼び出しが、D12 の除く物のほかは全部 `Look` で数えられている、を確かめる。(6) で見る行は、表の下に書く | I3・E1 | N7・N13 の専用の道が在れば (1)〜(4) に反する。数えない繰り返しで終わった物を回せば (6) に反する |
| AC-10 | 最終の head の CI で `SceneKernelOfflineTests` の群の job が全部成功し、どの job も 20 分以下で（超えたら §2.3 のとおり群を分け直す。中核の反証には数えない）、`--list` の和が、引数なしの run の全 id と一致して重なりが無い | E5 | 上限の超過か、どの群にも入らない id が出る |
| AC-11 | Unity の `-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'` の run が failed 0 | I1・I5 | 中核・adapter が Unity の C# で compile できない、台本の写しの期待が崩れる |

合格例と不合格例:

- AC-2: 数が全部同じで `seconds` だけが違えば合格。`states` が 1 でも違えば不合格。N7・N13 は状態を変えるので、この比較は段 1 の commit だけに当てる。
- AC-3: 1 往復目は最初の配列の確保を含みうるので、2 往復目を基準にする。戻らない `OnStabled`・`ViewIn` を残した個体は、port が参照を捨てれば数に入らない。
- AC-9 の (6): 次の行を全部見る。

  ```text
  rg -n "\b(for|foreach|while|do)\b|\.(Exists|Contains|Remove|RemoveAt|Find\w*|IndexOf|ToArray|Any|All|Where)\(" unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel
  ```

- AC-6: `ViewOut` は `ViewIn` の戻りより先に始まってよい。閉じた個体の子がまだ退場していない間に始まれば不合格。

### 2.3 停止規則

- 進める最低条件を満たし、問いへの致命的な反証が無ければ GO で終える。未達のまま終えない。
- **段 1 の commit で、B が次の表を当てて §6 に書く。**

| 結果 | 次 |
|---|---|
| AC-2〜AC-5 が全部合格 | 段 2 へ進む |
| AC-3・AC-4・AC-5 のどれかが不合格で、閉じる規則・片付けの始まり・見る順を変えずに満たす形が見つからない | **段 2 を作らず、置き換えを中止して owner に報告する**（program §9 の owner の決定） |
| AC-2 が不合格 | 差の出た最初の id で、中核の違いか検査の側の違いかを、状態か効果の差そのもので示す。示せて直れば流し直す。**直しを 2 回入れても差が残るか、差が中核の振る舞いなら、上の行と同じ扱い**。原因を示さずに検査の側のせいにして進まない |

- **予算の判断待ち:** 最終の head の検査が、状態の数の上限（D11 の 60,000,000）で `INCOMPLETE` になった時は、GO にしない。中核の反証（`FAIL`）とも数えず、検査の予算の問題として止め、owner に返す。
- 段 2 が、I3 を保てない（3 つ目の閉じる規則、2 つ目の片付けの始まりが要る）と分かったら、段 1 の結果を残して止め、同じく owner に報告する。
- **別の寿命管理を作らない。** 上限の外の規模、再入の連鎖、費用の基準を救うために、個体ごとの進捗の台帳や、途中から再開する手順を足さない。足さないと基準を満たせないと分かった時は、保証の範囲と費用の見直しとして止め、owner に返す。
- CI の所要だけが超えた時は、検査ごとの所要を直前の run と比べ、runner の揺れか増えた分かを分けてから、群を分け直す（合否に入れない決定）。

- ここでは答えない問いと行き先: Unity の上の費用（最後の 64 往復が最初の 1.2 倍以内、上限の規模の撤去が今の 2 倍以内）と、落ちた test の後ろの保証は、program §9「次の作業」の 2。
- スライス分割の判断: 契機は 2 つ（費用と、退場の規則 2 つ）。1 スライス・2 段にする。段 1 の commit で費用の答えが先に出て、否定なら段 2 を作らないので、分けた時と同じ順で失敗が分かる。スライスを分けると、Phase と全回帰が 2 倍になる。
- 判定定義: 上の最低条件を満たせば GO、満たさなければ NO-GO。CONDITIONAL ACCEPT は使わない。
- A3 後の例外承認: なし
- 決定記録（どれも凍結条件の意味・合否を変えない。2026-12-23、Phase B の担当）:
  - **D1 の「1 回で全部終わる」の前提に、「その `Remove` が保留されない」を足す。** 外部実装レビューの ③。必須の子への `Remove` を保留する規則は base から在り、今回変えていない。前提の書き漏らしなので、規則でなく文を直した。AC-4 の 5 形は親の無い個体を外すので、合否は変わらない。
  - **CI の群を 6 つから 9 つ、さらに 11 へ分け直す。** AC-10 の「20 分を超えたら群を分け直す」を当てた（§6.5）。検査の予算は減らしていない。
- 未決事項（人間の価値判断が要るもの）: なし。D8 の読みは、今の製品と同じにすると決まった（2026-12-23。owner の決定「N7 と N13 は、今の振る舞いを保つ」の読みとして、進行役が決めた）

## 3. 責務マップ

| file | 責務の変化 | 行数（現在 → 予想） |
|---|---|---|
| `Kernel/SceneKernel.cs` | 相手を個体の参照で受ける。終わった個体を一覧と親から外す。控えを周の始めと pump の終わりに空にする。閉鎖は写しを回す。論理の段の中断で深さを進める 1 行（D8）。`ViewIn` の切り離しと、その遅い戻りの記録。上限の説明文。`Look` の呼び出し（D12） | 1,279 → 1,350 |
| `Kernel/KernelMateScan.cs`（新） | 1 周の間だけ、閉鎖の根ごとの「仲間が全部退場したか」「全部の実体が外れたか」を覚える。判定の式は `KernelGuards` の純粋な関数を呼び、自分で持たない。参照は `KernelMateScan` → `KernelGuards` の一方向で、控えを使うのは `SceneKernel`。寿命は pump の 1 周で、pump の外では空 | 0 → 70 |
| `Kernel/KernelScanProbe.cs`（新） | 調べた数を、検査の build の中だけで数える（D12）。ほかの型を参照しない | 0 → 25 |
| `Kernel/KernelInstance.cs` | 定義の持ち物の子の事実（D5）と、切り離した `ViewIn` の印。終わった後に残す物の説明を直す | 133 → 150 |
| `Kernel/KernelGuards.cs` | 仲間の問い 2 つを、答えを引数で受ける形にする（控えの型を知らない）。作った子の問いが D5 の欄を読む。「論理の hook が走っていない」の説明に、切り離した `ViewIn` が走っていてよい事を足す。`Look` の呼び出し | 416 → 415 |
| `Kernel/KernelRequests.cs`・`KernelNameSlots.cs`・`KernelDefinitions.cs` | `Look` の呼び出し（D12）と、個体の参照での受け渡し | 各 +1〜10 |
| `Kernel/KernelStageTable.cs` | 論理の行の「出口が要るのは」の値は変えず、中断の時も要る事を説明に足す。`ExitStatesOnlyAfterLogic` は、書く側が「出口の始めに書いた時だけ終わりも書く」の 1 式になるので消す | 99 → 95 |
| `Kernel/KernelContracts.cs`・`KernelSnapshot.cs` | port の口と効果が個体の参照を渡す。写しは、終わった個体を呼び手から受け取る | 238 → 242、79 → 80 |
| `Tests/…/KernelComparison/Core/` の `KernelDriver.cs`・`KernelCopyExpectations.cs`・`ComparisonCases.cs`・`GeneratedCases.cs` | adapter が個体の参照を持つ。N7 で変わる 1 つの期待。生成した台本の作り直し（段 2 の後） | 516 → 525 ほか |
| `tools/SceneKernelOfflineTests/` の `KernelCostChecks.cs`（新） | `cost:` の検査 11 件と `--measure-cost` | 0 → 190 |
| 同 `FakeKernelPort.cs`・`KernelInvariants.cs`・`KernelContractCases.cs`・`KernelExplorer.cs`・`KernelScriptGenerator.cs`・`Program.cs`・`README.md`・`SceneKernelOfflineTests.csproj` | 偽の port が個体の参照を持つ（終わった個体も。だから探索の鍵は、終わった個体の記録を今までどおり見る）。`effects` の入力、S28、契約の例、群の追加 | 各 +5〜60 |

- `SceneKernel.cs` は 500 行を超えているが、pump・API・効果の順が 1 つの規律である事（K1a の非分割の理由）は変わらない。増分は 6% 未満。
- 依存の向き・asmdef・公開面は変わらない。新しい `.cs` には `.meta` を付ける。

## 4. 実装計画

- 順序:
  1. `cost:` の検査と D12 の数え方を先に足し、base の中核で `cost:roundtrip_*` が全部 `FAIL` になる事を §6 に記録する（P1・P2 の形そのもの）。`cost:limit_*` は base でも `PASS` する（遅いだけ。1 回で終える事は P5 が守る）。base の `effects` もここで取る。`case:removed_again_after_release_failure` もここで足し、base の中核で `PASS` する事を見る。
  2. **段 1**: D3〜D6 と、adapter・偽の port の直し。AC-2〜AC-5 を確かめて **commit する**。満たせなければここで止める。
  3. **段 2**: D8〜D11、S28、契約の例。`--write-generated` で台本を作り直す（N13 で状態の数が変わる）。
  4. CI の群を分ける。README と、`PumpStepLimit` の説明文に上限を書く。
  5. 出口: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、§5 の起点 filter の Unity の run。
- Phase A へ差し戻す条件: §2.3。
- 対象外を維持する方法: AC-1。

- **試作（2026-12-23。主担当。捨てる code で、合格の根拠に数えない）。** base の中核の写しに §2.0 を書き、同じ検査を流した。所要はどれも、ほかの検査と並べて流した時の値を含む。
  - 段 1 の費用: 4,096 往復の後に持つ個体は 1、64 往復の所要は最初も最後も約 0.5 ms。撤去は 129 個体で 1.2〜5.5 ms、256 個体で 4.4〜21 ms、601 個体で 29〜134 ms。1,201 個体は、今と同じく 999 個体が終わった所で歩の上限の例外。
  - 段 2 まで入れた形: `cost:roundtrip` と同じ 6 形で、中核から辿れる object は 1・2・1,024 往復の後で同じ。`cost:limit` と同じ 5 形は、256 個体も 512 個体も例外なしに全部終わった（256 の中央値は 8〜12 ms。最初に測った形だけは、暖機をしなかったので 44 ms。だから AC-5 は暖機を入れる）。
  - 段 1 の検査: `k2a-wide` を除く 266 件が全部 `PASS`。base の CI の log と比べられた 263 行は、`states`・`transitions`・`c1`・`quiescent`・`prunes` が全部同じ。`GeneratedCases.cs` は base と同じ byte で `gen-sync` を通った。`effects` は、base と両方で完走した 32 件（探索 15 件と、`hazard:`・`abandon-late:` の一部）で同じ。S29 の違反は 0。
  - 段 2 の検査（D8 を今の製品と同じにした後の試作）: `k1a` 103・`k1b` 112・`k2a` 58 の 273 件（足す契約の例 7 件を含む）が全部 `PASS`。生成した台本は、作り直しで 540 本から 568 本へ増える（`ViewIn` の途中の撤去の遷移が足されるため）。
  - 段 2 の `k2a-wide`（**D8 を直す前の試作**。論理の段の失敗でも `LogicExit` を通る形）: 33 件に反例は無い。ただし、今の状態の数の上限 12,000,000 では 27 件が `PASS`、6 件が `INCOMPLETE`。その 6 件を上限 60,000,000 の写しで流すと全部 `PASS`。最大は `abandon-never:grid_line_inc_inc_r2` の 46,123,622（約 37 分、working set は最大約 10.5 GB。20 秒ごとに見た値）で、ほかの 5 件は 1,273 万〜1,691 万。33 件の所要の和は約 3.5 時間（一部は 2 つ並べて流した値）。D11 はここから決めた。
  - **D8 を直した後の `k2a-wide`（2026-12-23 に流し直した。状態の数の上限は 60,000,000）:** 33 件が全部 `PASS`、`FAIL` と `INCOMPLETE` は 0。12,000,000 を超えたのは前と同じ 6 件で、最大も同じ `abandon-never:grid_line_inc_inc_r2` の 46,123,622（約 40 分）。33 件の所要の和は約 2.9 時間。D11 は変えない。
  - 段 2 の費用の測定（上の「段 2 まで入れた形」）も D8 を直す前の値で、測り直していない。測った 5 形の論理の段は全部成功するので、D8 の違いは通らない。往復の 6 形のうち `logic_failed` だけは、出口が 1 段少なくなる。
  - **未確認:** Unity の C# での compile と、K1b の比較の test（試作は .NET だけで流した）。`cost:` の検査そのもの（測定の program で同じ形を見ただけで、検査の code は B が書く）。群を分けた後の CI の実際の所要。S29 と `effects` を足した形での `k1a`〜`k2a` 全件（段 1 で一部だけ流した）。

  - **外部計画レビューの反映で試した事（2026-12-23）:** `case:removed_again_after_release_failure` は、base・段 1・段 2 の試作で `PASS` し、P23 を当てた段 1 と段 2 で `FAIL`。P23 は、ほかの `case:`・`abandon-case:` を 1 件も赤にしない（この例が無ければ通り抜けた）。遅い成功まで固定した `case:viewin_waits_for_children` は、段 2 で `PASS`、P16 で `FAIL`。待ち手の番号と決着の値を足した `effects` は、上と同じ 32 件で base と段 1 が同じ。合流した要求の決着の順だけを逆にした段 1 では、状態と遷移の数が同じまま `effects` が変わった。
  - この反映で、探索の形・予算・鍵・中核の code は変わらない（足したのは契約の例 1 件、例 1 件の歩、出力だけに使う hash の入力）。だから上の 273 件と `k2a-wide` の 33 件は、この反映の前の形で流した結果のままにし、これを理由に流し直さない。
  - **走査の数（D12。段 2 の試作に 繰り返し 53 か所と、端から探すか詰める呼び出し 10 か所の数え方を足した）:** 往復の 6 形で、調べた数は 2 回目・1,024 回目・1,025 回目が全部同じ（`child` 175、`root` 124、`root_with_required` 630、`logic_failed` 128、`stabled_never_returns` 172、`viewin_never_returns` 162）。P24 を、pump の周で回す形と、Add で回す形の 2 通りで当てると、object と要素の数は 6 形とも元と同じまま、調べた数だけが増えた（`child` は 235 → 20,695 と 177 → 1,200）。記号を定義しない build の DLL に、数の欄は無かった。
  - D12 は数を足すだけで、中核の判断と探索の鍵・形・予算に触らない。数え方を足した試作で `case:`・`abandon-case:` の全部と `explore:single_plain`・`hazard:incremental_stabled_awaits_parent_removal` を流し、全部 `PASS`、探索 2 件の `states`・`transitions`・`c1`・`quiescent` は足す前と同じだった。だから 273 件と `k2a-wide` は、これを理由に流し直さない。

## 5. テストとレビュー計画

**`cost:` の検査（新）。** port は、段の開始の中で同期に結果を返し、個体の参照を持たない。

- `cost:roundtrip_<形>`（1,025 往復。object と要素は 2 回目と 1,024 回目の後、調べた数は 2 回目と 1,025 回目の往復で取る）: `child`（Ready の親の下の要求の子）、`root`（親の無い個体）、`root_with_required`（必須の子と、その必須の子を持つ親ごと）、`logic_failed`（論理の段が毎回失敗する子）、`stabled_never_returns`・`viewin_never_returns`（その段が戻らないまま外した子）。
- `cost:limit_<形>`（256 個体）: `fan`（親と要求の子 255）、`fan_env`（子とその子の対。季節とセルの形）、`chain`（1 列に 256 段）、`required_fan`、`required_chain`。
- object と要素の数え方: 中核と、中核の型の static の field から、field を全部辿る。list は `Count`、配列は長さを要素の数に足す（list の空きの容量は数えない）。偽の port・delegate・文字列は辿らない。
- 調べた数は、往復の直前と直後の `KernelScanProbe` の差で取る。偽の port の仕事は数に入らない（`Look` は中核の中だけに在る）。
- `--measure-cost`: 同じ 5 形を 5 回ずつ流し、中央値と最大を出す。検査ではなく、CI で流さない（runner の速さで結果が変わるため）。

**変わる期待（今の契約の例のうち 1 件。K1b の台本の写しの期待 `KernelCopyExpectations.cs` も同じ）**

| id | 今の期待 | 新しい期待 |
|---|---|---|
| `initialize_self_remove_skips_loaded` | `OnLoaded` は始まらず、`OnPreUnLoaded` も走らない | `OnLoaded` は始まらず、`OnPreUnLoaded` は走る。`SceneState` の列は同じ |

- `load_failure_then_release_failure`（論理の段の失敗の次が実体の unload）は、今の期待のまま変えない。D8 が失敗の側へ広がると、これが赤になる。K1b の台本と golden の番号も変わらない。
- ほかに `abandon-case:no_op` から、知らない個体の id（-1・99）への `Abandon` の歩を外す（D4 で書けなくなる）。段 1 で変わる検査の歩はこれだけ。
- 中断を含む生成した台本は、中核の側に `LogicExit` の歩が増えるので、K1b の比較の行の結果が変わりうる。この行は test の合否に入らない。変わった件数を §6 に書く。

**足す契約の例（`case:`。8 件とも、試作で期待どおりだった）**

最後の 1 件は段 1 で足す（base の中核でも同じ結果になる）。ほかの 7 件は段 2 で足す。

| id | 入力列 | 期待 |
|---|---|---|
| `parent_removed_in_child_initialize` | Ready の P の要求の子 D の `OnInitialize` の中で、同期に Remove(P)。その後、D の出口を 1 つずつ成功 | `OnLoaded` は始まらない。`LogicExit` が 1 回、`ViewOut` は 0 回。D の `SceneState` は `LoadCanceled` → `AfterUnloading` で、`PreUnloading`・`PreUnloaded` を書かない。P の退場は、D が終わるまで始まらない |
| `loaded_fails_after_close_no_exit` | Ready の P の要求の子 D の `OnLoaded` 中に Remove(P)、その後で `OnLoaded` が失敗 | D は `LogicExit` を通らず、実体の unload へ進む。P の退場は D が終わるまで始まらない。D の失敗は 1 回だけ記録 |
| `viewin_detached_on_remove` | A の `ViewIn` 中に Remove、`ViewIn` は戻さずに出口を全部成功、`Add(A)`、旧い `ViewIn` が失敗で戻る | Remove の中で `ViewOut` が始まる。1 世代目は `Removed` で終わり、2 回目の `Add` は受理。失敗は 1 世代目に 1 回だけ記録され、2 世代目は閉じない |
| `viewin_waits_for_children` | Ready の前の P の `ViewIn` 中（必須の子 C は Ready）に Remove(P)。C の出口を全部成功させ、P の `ViewOut` が始まった後に、切り離した `ViewIn` を**成功**で返す | P の `ViewOut` は、C が終わるまで始まらない。C が終われば、`ViewIn` の戻りを待たずに始まる。`ViewOut` が走っている間に `ViewIn` が成功で戻っても、`LateFailureRecorded` は 0 回のままで、`ViewOut` は走り続ける |
| `viewin_fails_before_retire` | 上と同じ形（Remove(P) まで同じ）で、C の退場中に P の `ViewIn` が失敗 | P は `ViewOut` を通らず、`LogicExit` へ進む。失敗は 1 回だけ記録 |
| `owned_child_ended_not_recreated` | 逐次の子 I と必須の子 R を持つ P。I の PreLoad が失敗して I が終わった後に、R の PreLoad が成功 | P の実体のロードは R だけを待って始まる。P は Ready になり、I は作り直されない |
| `separate_closure_not_awaited` | Ready の P の要求の子 X・Y（どちらも Ready）。Remove(Y)、Remove(P)、Y の `ViewOut` は戻さず、X の退場と実体の unload が成功 | X は、Y の退場を待たずに実体の unload を、Y の実体を待たずに後始末を始める（先に自分で閉じた枝は、別の閉鎖の仲間） |
| `removed_again_after_release_failure` | P と要求の子 C（どちらも Ready）。Remove(P#0)、C の実体の unload だけ `ReleaseFailed`、残りの出口は成功。Add(P) で P#1 を Ready にして、もう一度 Remove(P#0) | 初回も再度も `End=Removed`・`SubtreeReleaseFailed=true`。再度は呼んだ中で決着する。P#1 は Ready のままで閉じない |

**状態の検査に足す物:** S29（中核の一覧が、終わっていない個体を作った順に並べた物と同じ。段 1 で足す）。S28（閉じていて、子孫の条件（根なら全部終わった、根でなければ全部静か）を満たす個体が、`ViewIn` の戻りを待っている）。偽の port は、論理の段が成功か中断で戻った時に、出口を「要る」と記録する（失敗では記録しない）。中断で出口が来なければ S21 が、失敗で出口が来れば S4 が赤になる。段が成功で戻った時は、`LateFailureRecorded` が増えない事も見る（今は失敗の時しか見ない）。

**探索の出力に足す物:** `effects`（全部の遷移について、根からその遷移までの効果の列の hash を、順に依らず足した値）。hash の入力は、今の `FakeKernelPort.ReceiveCore` の物に、`RequestSettled`・`RemovalSettled` の待ち手の番号（個体ごとに、受理の順で付ける）と決着の値の全部（要求は種類・理由・解放の失敗・見限り、`Remove` は終わりの理由・部分木の解放の失敗・見限り）を足す。今の入力だけでは、合流した 2 つの要求の決着の順が逆でも同じ値になる。段 1 と base の比較だけに使う。

**偽の port の緩め方（段 2。ここに書いた物だけ）:** 切り離した `ViewIn` を、走っている段とは別の欄に持つ。欄に入れるのは、`ViewIn` が走っている個体に `ViewOut` の開始が来た時だけで、その時に `ViewOut` が要るという記録（S4 の bit）も立てる。R4（始めた段の完了の前に次の段を始めない）の例外は、この 1 つだけ。`ViewIn` の遅い戻りは、この欄だけを消し、走っている段は消さない。

**CI の群:** N13 で探索の状態が増える（遷移の数で、試作の `k1a` は約 1.9 倍、`k2a` は約 1.9 倍、`k1b` は約 1.3 倍）。今の CI の所要（`k1a` 約 18 分、`k1b` 約 11 分、`k2a` 10〜15 分）に掛けると、`k1a` と `k2a` は上限 30 分に近いか超える。だから分ける: `explore:incremental` を群 `k1a-incremental`、`explore:chain`・`explore:chain_plain` を群 `k1a-chain`、`abandon-never:*` を群 `k2a-never` へ移し、job を 3 つ足す。見込みは、どの群も 9〜18 分。`cost:` は `k1a` に入れる。検査の予算は減らさない。

**誤った実装の patch**（file は判定 C の担当が言明から書く）

| # | 言明 | AC | 名指し |
|---|---|---|---|
| P1 | 終わった個体を、中核の一覧から外さない | AC-3 | `cost:roundtrip_child` |
| P2 | 終わった個体を、親の子の一覧から外さない | AC-3 | `cost:roundtrip_child` |
| P3 | 定義の持ち物の子が終わった事を、親に残さない | AC-6 | `case:owned_child_ended_not_recreated` |
| P4 | 終わった定義の持ち物の子を「まだ作っていない」に戻す | AC-6 | `case:owned_child_ended_not_recreated` |
| P5 | 仲間の控えを、1 歩進んでも捨てない | AC-4 | `cost:limit_fan` |
| P6 | 控えが、仲間の実体が残っている事を見ない | AC-7 | `case:deferred_removes_close_from_top` |
| P7 | 控えが、別の閉鎖の個体も仲間に数える | AC-6 | `case:separate_closure_not_awaited` |
| P8 | 控えが、仲間の退場を見ない | AC-7 | `abandon-case:known_release_failure` |
| P9 | 論理の段の中断では、出口が要らないとする（今の規則） | AC-6 | `case:initialize_self_remove_skips_loaded` |
| P10 | `LoadCanceled` を書いた個体の `LogicExit` の後に、`PreUnloaded` を書く | AC-6 | `case:initialize_self_remove_skips_loaded` |
| P11 | 閉じた個体が `ViewIn` の戻りを待つ（今の規則） | AC-6 | `case:viewin_detached_on_remove` |
| P12 | 退場してよくなる前に `ViewIn` を切り離す | AC-6 | `case:viewin_fails_before_retire` |
| P13 | 切り離した `ViewIn` の遅い失敗を記録しない | AC-6 | `case:viewin_detached_on_remove` |
| P14 | 個体が終わる時に、切り離した `ViewIn` の印を消す | AC-6 | `case:viewin_detached_on_remove` |
| P15 | `ViewIn` を切り離した後、`ViewOut` を飛ばして論理の出口へ進む | AC-6 | `case:viewin_detached_on_remove` |
| P16 | 切り離した `ViewIn` の遅い成功も、失敗として記録する | AC-6 | `case:viewin_waits_for_children` |
| P17 | 切り離した `ViewIn` の遅い戻りで、走っている段を消す | AC-7 | `explore:single_plain` |
| P18 | 論理の段も、`ViewIn` と同じように切り離す | AC-7 | `explore:single_plain` |
| P19 | 終わった個体の id を、中核の list に積む | AC-3 | `cost:roundtrip_child` |
| P20 | 終わった個体を、一覧の末尾の個体と入れ替えて外す | AC-2 | `explore:mixed_inc_req` |
| P21 | 論理の段は、失敗でも出口が要るとする | AC-6 | `case:load_failure_then_release_failure` |
| P22 | 論理の段の失敗でも、個体が先に閉じていれば出口が要るとする | AC-6 | `case:loaded_fails_after_close_no_exit` |
| P23 | 個体が終わって一覧から外れる時に、object の `SubtreeReleaseFailed` を消す（最初の決着は正しく渡る） | AC-6 | `case:removed_again_after_release_failure` |
| P24 | 終わった個体を捨てるが、これまでに振った通し番号の全部を、pump の周ごと（または Add ごと）に回す。回す所は D12 のとおり数える（数えない形は AC-9 の (6) が見る） | AC-3 | `cost:roundtrip_child` |

試作で P3〜P24 を当て、名指しの検査が赤になる事を見た（P5・P19・P24 は、`cost:` と同じ形の測定で、残った個体と増えた数として出た）。P1・P2 は base の振る舞いと同じ形なので、B が §4 の 1 で見る。P9・P10・P16・P21〜P24 は、D8 を直した後の試作で見た。ほかは直す前の試作で見た物で、当て直していない。

- 差し戻し中の起点: .NET は `--only` で触った id と `cost:`。Unity は `-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'`。
- 判定必須テスト: (1) 段 1 の commit で（B が）引数なしの run 1 回と `--measure-cost`、base の写し（`effects` の出力を足した物）の引数なしの run 1 回と、その比較（AC-2〜AC-5）。(2) 最終の head で引数なしの run 1 回（AC-3・4・6・7）、`--group k2a-wide` 1 回（AC-7。約 3〜3.5 時間、空きメモリ 12 GB 以上。最大の `abandon-never:grid_line_inc_inc_r2` は、ほかの重い process と並べない）、`--measure-cost` 1 回（AC-5）。群に分けて並べて流してよい。(3) patch の run（AC-8）は名指しの id だけ。(4) Unity は `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'` 1 回（AC-11）。
- 全回帰ゲートの適用除外: なし。実行条件: `-WithGraphics` を付けて最終の head で 1 回。
- 操作・実行時・目視条件の検証経路: なし。未知の操作経路: なし。人間の判断が必要な条件: なし。高コスト証拠: なし。
- 判定 C の照合 script の方式: なし（program の出力の行と終了コードを読む）。
- 機械検査: `docs-audit`、`contract-audit`。
- 独立レビュー・証拠の監査: 省略（`risk: normal`）。

### 5.1 A2 の独立レビューと A3 の採否

- 入力: base `1dac28f4` の clean な checkout と、A1 初稿の copy（sha256 `a749530e37a39f52f533f7e321fc976cb2a2dad828783b1d6db9e2f307680e2f`）。目的レビューには §1 の「目的」と「利用者」の欄の原文だけを渡した（2 欄を LF で連結した本文の sha256 `1aec5c7400dce61c6f8155ef71bd5f276fb0c5cbfe0658f245284b5850e148e6`）。3 件とも起草の担当とは別の subagent で、互いの指摘は見せていない（独立性制約あり: 起草と同じ系列のモデル）。

| 出所 | 指摘 | 採否 |
|---|---|---|
| 反例 1（blocker） | `viewin_never_returns` は段 1 では正しい実装でも通らず、文字どおり読むと中止になる | 採用。§2.2 に、どの commit でどれを見るかの表を足した |
| 反例 2・構造 1 | 空いた席や id だけを残す実装が AC-3 を通る | 採用。要素の数も同じである事を足し、P19 を足した |
| 反例 3 | 終わった個体を検査側が渡すと、効果の差と、一覧に残る・並びが変わる誤りが隠れる | 採用。`effects` と S29、P20 を足した |
| 反例 4 | 遅い成功を失敗と記録しても GO になる | 採用。成功の時も見て、P16 を足した |
| 反例 5 | 偽の port をどう緩めるかが無い | 採用。§5 に緩め方を限って書き、P17・P18 を足した |
| 反例 6 | K1b の golden の番号がずれる | 採用した。その後 D8 を直して台本が変わらなくなったので、対応は要らなくなった |
| 反例 7 | `cost:limit` は base で `FAIL` しない | 採用。§4 の 1 を直した |
| 反例 8 | AC-5 の測り方と担当が一意でない | 採用。区間・暖機・取り直しを決めた |
| 反例 9 | 停止規則に、否定が落ちない道が在る | 採用。§2.3 に表を足し、`k2a-wide` の `INCOMPLETE` の行き先を書いた |
| 反例 10 | 任意の 6 点 | 採用（S28 を赤にする patch だけは足さない。試作で P11 の `case:` が S28 で赤になったため） |
| 構造 2 | D8 の代案を選んだ時に変わる所が足りない | 採用して列挙した。その後、その代案（今と同じ）に決まったので、列挙した所を全部直した |
| 構造 3・4・5・6 | 控えを空にする時点、`KernelMateScan` と `KernelGuards` の相互の参照、`Dispose` の列挙、深さと説明文 | 採用。D3・D6・D10 と §3 を直した |
| 目的 | 後始末は 1 回だけ、上限ちょうどで確かめる、増えない、入場の演出を待たない、既存の順を変えない、中止の条件を先に決める。作らない物は、製品への配線、特例、上限の外の対応、分割して再開する撤去、演出の強制終了、汎用の計測、上限の内側の過度な高速化 | 本文と合う（E1〜E4・I2〜I4・D1・D7・§2.3・対象外）。「途中の hook が例外を出しても残りを続ける」は今の中核の保証で、段 1 は I2、段 2 は AC-7 が見る。採否の要る差は無い |

- A2 の後に変えた所が 2 つ在り、A2 は見ていない: D11（状態の数の上限。`k2a-wide` を流して足した）と、D8（今の製品と同じにした）。どちらも外部計画レビューが見て、異論は無かった（§5.2）。
- §1 の「目的」は、外部計画レビューの反映で文を直した。上の sha256 は、目的レビューに渡した直す前の文の値。

### 5.2 外部計画レビュー（Draft PR）の採否

[PR #326](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/326) のコメント（2026-12-22T22:32Z。読んだ head は `6d5cec25`）。目的・上限の数・段の分け方は変えていない。

| 指摘 | 採否 |
|---|---|
| 1. 「1 回で終わる」に適用条件が要る。歩の上限は、再入した別の Add・Remove も同じ数で数える。Logic が戻らない個体では `Remove` は未決着で戻る | 採用。D1 に条件の 3 つ、「D1 の外」に歩の上限と未決着の戻りを書き、E2・AC-4・§1 を揃えた。説明文と README にも書く（D2）。歩の上限の引き上げと、非同期の強制終了はしない |
| 2. 終わった世代への `Remove` が解放の失敗を失っても検出できない | 採用。結果の置き場を D3・D4 に書き、`case:removed_again_after_release_failure` を段 1（AC-2）と最終の head（AC-6）に入れ、P23 を足した。試作で P23 が赤になり、ほかの契約の例は 1 件も赤にならない事を見た |
| 補足 a. `effects` に、待ち手の識別と決着の値が入らない | 採用。§5 の `effects` の入力に足した。決着の順だけを逆にした試作で、値が変わる事を見た |
| 補足 b. P16 の名指しの入力が `ViewOut` の開始までしか無い | 採用。遅い成功を返し、`LateFailureRecorded` が増えない所まで固定した |
| 補足 c. §1 の「必ず」を E3 と揃える | 採用。D8 が中断と hook 自身の例外を分ける事は妥当とされた |
| 補足 d. AC-7 の「不合格」と §2.3 の「合否保留」を揃える | 採用。「GO にしない。予算の判断待ち」に揃えた。D11 の上限の引き上げに異論は無い |

同じ PR の 2 通目（2026-12-22T22:47Z。「性能と単純さについての提案」。読んだ head は `6d5cec25`）。

| 提案 | 採否 |
|---|---|
| 1. 長時間の出入りで、実際の走査の量が増えない事まで見る。`CountRule` は代わりにならない。製品に常設の計測は要らない | 採用。AC-3 に調べた数の比較を足し、数え方と置き場を D12、数え漏れを AC-9 の (6)、誤った実装を P24 に書いた。試作で、持つ数が同じまま調べた数だけが増える事を見た |
| 2. 50 ms は、.NET 単体で明らかに重い案を落とす基準に留める | 採用。AC-5 に書いた。Unity・Player の測定はこのスライスに足さない。後の測り方は program §9「次の作業」に書いた |
| 3. 性能のために別の寿命管理を作らない | 採用。§2.3 に、台帳や再開の手順を足さずに止めて返す規則を書いた |
| 4. #326 と `未確認` の追加測定の後に、製品の側の改修へ進むかを一度判断する。最終の採否は別に残す | 採用。program §9「次の作業」の 2 の後に、中間の判定を置いた |

同じ PR の 3 通目（2026-12-22T22:58Z。読んだ head は `d59164e5`）。1 通目の指摘は計画の上で解消したとされた。

| 指摘 | 採否 |
|---|---|
| D4 の「最初の決着と同じ結果」は、見限りの後では今の契約と合わない（見限りは `End=None`・`Abandoned=true`、終わった後は `End=Removed`・`Abandoned=false`） | 採用。中核の code（`KernelRequests` の見限りと終わりの結果）で確かめ、D4 の文を直した。規則・検査・P23 は変えない |
| 直した後の §1 の目的だけを、別の担当が読み直した（同じ系列のモデル） | 記録。方向は計画と合うとされ、採否の要る差は無い |
| 走査の量・50 ms・後続の判断 | 2 通目の採用で反映済み |

## 6. Phase B 実装結果

### 6.1 中核を直す前（§4 の 1。commit `841a3eb8`）

- `cost:` の検査 11 件、D12 の数え方、`effects` の出力、`case:removed_again_after_release_failure` を足した。中核の判断は変えていない。
- base の中核で、`cost:roundtrip_*` の 6 件が全部 `FAIL`、`cost:limit_*` の 5 件と足した契約の例が `PASS`。

| 形 | object（2 / 1,024 往復の後） | 要素 | 調べた数（2 回目 / 1,025 回目） |
|---|---|---|---|
| `child` | 32 / 4,120 | 31 / 2,075 | 259 / 45,271 |
| `root` | 27 / 4,115 | 18 / 1,040 | 210 / 44,199 |
| `root_with_required` | 49 / 12,313 | 48 / 5,158 | 1,186 / 390,949 |
| `logic_failed` | 32 / 4,120 | 31 / 2,075 | 184 / 34,966 |
| `stabled_never_returns` | 32 / 4,120 | 31 / 2,075 | 256 / 45,268 |
| `viewin_never_returns` | `Remove` が決着しない（base の規則は `ViewIn` の戻りを待つ） | — | — |

- base の値は、`86be49c9` の写しに `effects` の出力だけを足した物で取った。引数なしの run と同じ 266 件を、重ならない 4 つの process に分けて並べて流し（和が `--list` の全 id と同じ事を確かめた）、全部 `PASS`。

### 6.2 段 1（D3〜D6。commit `651a97ab`）

| AC | 結果 |
|---|---|
| AC-2 | base の 266 件が全部 `PASS`。数の在る 184 件は、`states`・`transitions`・`c1`・`quiescent`・`prunes`・`effects` が全部 base と同じ。`GeneratedCases.cs` は base と同じ byte で `gen-sync` が `PASS`。S29 の違反は 0。`case:removed_again_after_release_failure` は `PASS` |
| AC-3 | `viewin_never_returns` を除く 5 形が `PASS`。2 回目と 1,025 回目で調べた数は `child` 216、`root` 166、`root_with_required` 775、`logic_failed` 149、`stabled_never_returns` 213 で、どれも同じ。`viewin_never_returns` は `FAIL`（段 1 では §2.2 の表のとおり） |
| AC-4 | 5 形が `PASS` |
| AC-5 | 中央値（最大）: `fan` 7.2（7.6）ms、`fan_env` 7.6（7.7）ms、`chain` 11.8（14.0）ms、`required_fan` 6.8（7.1）ms、`required_chain` 8.1（8.2）ms。基準は 50 ms。Unity・build・ほかの検査が動いていない時に 1 回で取った |
| AC-9 (6) | 名指しの式の行を全部見た。`Look` で数えていないのは、D12 が除く `KernelDefinitions` の組み立てと `KernelSnapshot`、中で数える `KernelDefinitions.IndexOf` の呼び出し 2 行、本体の先頭で数える do 文の終わりの行だけ |

- **§2.3 の表の当てはめ: AC-2〜AC-5 が全部合格なので、段 2 へ進む。** 直しのやり直しは 0 回。

### 6.3 段 2（D8〜D11。commit `c80bd624`）

- 引数なしの run と同じ 285 件（266 + 段 1 の前に足した 12 + 契約の例 7）が全部 `PASS`、`INCOMPLETE` は 0。状態の数の最大は `explore:incremental` の 4,258,447。4 つの process に分けて並べて流した。
- **手順の誤り:** 最初に流した exe は、`--write-generated` の前の build だった。そのため `gen-reach` だけが、作り直す前の台本 540 本を使って `FAIL` した。build し直すと `gen-reach scripts=568 not_compared=31` と `gen-sync scripts=568` は `PASS`。compile した `GeneratedCases` を使う検査は `gen-reach` だけで、2 つの build の間に中核・検査の code の変更は無いので、ほかの 284 件は流し直していない。

| AC | B で見た結果 |
|---|---|
| AC-1 | (1) 範囲の中。(2) 0 件。(3) `KernelScanProbe.cs`・csproj・tools の README の 3 つだけ |
| AC-3 | 6 形が全部 `PASS`。`viewin_never_returns` は object 28、要素 29、調べた数 191 で、2 回目と 1,025 回目が同じ。ほかの 5 形の数は段 1 と同じ |
| AC-4 | 5 形が `PASS` |
| AC-5 | 段 2 の head でも測った。中央値（最大）: `fan` 7.2（7.2）ms、`fan_env` 7.5（7.7）ms、`chain` 8.8（8.9）ms、`required_fan` 6.7（7.2）ms、`required_chain` 7.9（11.6）ms |
| AC-6 | 変わる期待 1 件と、足した 8 件が、前から・後ろからの両方で `PASS` |
| AC-7 | 引数なしの run に入る 285 件は上のとおり。**`k2a-wide` は流していない**（判定 C） |
| AC-8 | P1〜P24 を commit `c80bd624` の写しに 1 つずつ当て、24 件とも名指しの検査が `FAIL`、終了コード 1。先に試した結果で、正式には判定 C が当てる |
| AC-9 (6) | `Look` で数えていない行は、§6.2 の表に書いた物だけ |
| AC-10 | `--list` の和は、6 つの群で 112 + 1 + 2 + 112 + 47 + 11 = 285 件（群は §6.5 で 11 に分け直した）。引数なしの run の全 id と一致し、重なりは無い。CI の所要は push の後に分かる |
| AC-11 | Unity の filter の run は 1,286 件が全部 `Passed`、failed 0・skipped 0、自然終了（終了コード 0） |

- docs-audit と contract-audit はエラー 0。
- **K1b の比較の行の変化。** 比べた相手は K2a の全回帰の run で、その中核と比較の code は base と同じ（差は README だけ）。
  - 文の同じ台本（手書きと、生成の 528 本）の行は、37,485 行のうち 37,425 行が同じ。変わったのは 11 本の 60 行で、結果が `MATCH` などから変わったのが 40 行、結果は同じで食い違いの中身だけが変わったのが 20 行。
  - **中断を含む生成台本で、比較の行の結果が変わった件数は 0。** 生成台本には、論理の段の開始の受け手が個体を閉じる形が 1 本も無い（受け手は `ScopeRelease` の同期の完了 2 つだけ）。中断を含むのは手書きの `initialize_self_remove_skips_loaded` で、中身だけが 4 行変わった（次の段が `PhysicalUnload` から `LogicExit` になった。D8）。
  - 残りの 10 本の 56 行は、全部 `ViewIn` の途中の撤去で `ViewOut` が `ViewIn` の戻りを待たずに始まる形（D10）。`viewin_inflight_remove`、`gen_single_043`・`gen_single_057`、`gen_ondemand_exit_113`・`gen_ondemand_exit_148`、`gen_required_100`、`gen_chain_021`・`080`・`144`・`212`。
  - **この 10 本で、今の Director はその歩に `ViewOut` を始めない。** 比較の道具は新しい入口（`Scenes.Remove`）で外し、この入口の撤去は、今の製品では Ready まで保留になる（Δ1 の差）。N13 の根拠になった既存の test 3 本（`Recover_Failed*`）は旧い入口（`UnloadScene`）で外し、こちらは `ViewIn` の途中でも片付けを始める。つまり「入場の演出の途中でも撤去は始まる」という今の振る舞いは、旧い入口の物である。D10 は owner の決定の文言どおりで、変えていない。Δ1 を採らない時は、新しい入口での N13 の扱いを決め直す必要が在る（program §9 への入力）。
  - 生成台本のうち 40 本は base に同じ文が無く、比べていない。

### 6.4 B 適応と、凍結した計画との違い

- implementation base commit を、取り込んだ `develop` の `86be49c9` に書き直した（理由は §0）。
- 受け入れ条件・停止規則・対象外は変えていない。A3 の後の例外承認も無い。

### 6.5 外部実装レビュー（読んだ head `a4d174a5`）への対応

所見は [PR #326 のレビュー](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/326)（2026-12-23）。3 件とも採用した。①と②は B 適応（規則・所有者・公開 API を変えない不具合の修正）、③は決定記録（§2.3）。直しは commit `b56a8f00`。

| 指摘 | 確かめた事 | 直し |
|---|---|---|
| ① 閉鎖で決着した `Remove` と、その後の `Remove` の結果が違う（D3・D4） | 指摘の手順を `case:removed_again_after_dispose` に書くと、直す前の code で `FAIL`。閉鎖は作った順（親が先）に終えるので、終わった子の解放の失敗が、親の決着の後に親へ届く。base にも在る順で、D4 が「何回呼んでも同じ」と約束した事で違反になった | 閉鎖の始めに、子の側から順に、解放の失敗を親へ集める。終える順と通知の順は変えない |
| ② 別の中核の個体を渡すと、相手の状態を書き換える | `case:foreign_instance_rejected` を書くと、直す前の code で `FAIL`。base は番号で引いていたので、相手の中核の個体には届かなかった。参照へ変えた D4 で出来た穴 | 個体に中核ごとの印（`KernelIdentity`）を持たせ、`Remove`・`Abandon`・`AddChild`・`Complete` の入口で照合し、違えば `ArgumentException`。同じ形の `Withdraw` にも足した。印は中核そのものではないので、終わった個体を持つ呼び手が中核を生かし続けない |
| ③ 「1 回で全部終わる」の条件に、保留が無い | `KernelGuards.RemoveMustWait` のとおり | `PumpStepLimit` の説明、README、D1・E2 に足した |

- 状態の検査 S30 を足した: 個体が終わって決着した `Remove` の結果（見限りを除く）は、個体の object に残る結果と同じ。探索の全部の状態で見る。
- 変えていない事: 解放に失敗したが、子の終わりを待っていてまだ終わっていない個体は、閉鎖の時、失敗に数えない（base と同じ）。最初の `Remove` と後の `Remove` は同じ結果なので、D4 には反しない。
- `cost:roundtrip_*` の object の数は、印の 1 つ分だけ増えた（2 回目と 1,024 回目は同じまま）。

**直した後の検査（中核と検査の code は `b56a8f00`。`b1891be0` は群の分け方だけを変えた）:**

- 引数なしの run と同じ 287 件が全部 `PASS`、`INCOMPLETE` は 0。数の在る 184 件は、`states`・`transitions`・`c1`・`quiescent`・`prunes`・`effects` が全部、直す前（`c80bd624`）と同じ。探索の形の中では、①の直しで変わる結果は 1 つも無かった（①を守るのは契約の例の方）。
- `--write-generated` の台本は byte で同じ。`gen-sync`・`gen-reach` は build し直した後で `PASS`。
- Unity の filter の run は 1,286 件が全部 `Passed`、自然終了。K1b の比較の 40,005 行は、直す前の run と全部同じ。
- 誤った実装は、P1〜P24 と、今回の直しを外した形 3 つ（①、②、`Withdraw` の照合）の 27 件とも、名指しの検査が `FAIL`、終了コード 1。
- `--measure-cost` の中央値（最大）: `fan` 7.8（9.7）ms、`fan_env` 8.4（12.8）ms、`chain` 8.7（9.4）ms、`required_fan` 6.7（6.8）ms、`required_chain` 7.9（8.3）ms。

**CI の所要（AC-10）。** `a4d174a5` の CI は全部成功したが、`k1b` が 24 分 12 秒で 20 分を超えた。ほかは `k2a-never` 18 分 58 秒、`k1a` 17 分 46 秒、`k2a` 16 分 36 秒、`k1a-chain` 14 分 56 秒、`k1a-incremental` 8 分 14 秒。

- 直前の run（`cf81c47e`。中核は base と同じ）と検査ごとに比べた。遷移の数は `k1b` で 1.3 倍、ほかの群で 1.7〜2.1 倍（計画の見込みどおり）。1 遷移あたりの所要は 1.4〜2.5 倍。
- 同じ PC で取った log では、1 遷移あたりの所要は base の 1.1〜1.4 倍（ほかの検査や build と並べて流した値）。CI の残りの伸びは、runner の揺れと見る。
- `k1a` から `explore:grid_*` を `k1a-grid` へ、`k1b` から `abandon-today-*` と `explore-today:grid_*` を `k1b-grid-abandon` へ、`k2a-never` から `abandon-never:grid_*` を `k2a-never-grid` へ移した。`k1a` と `k2a-never` は超えていないが、余裕が 1〜2 分しか無いので一緒に分けた。分けた後の run（`5ef37f25`）は全部成功し、最長は `k2a` 19 分 36 秒、次が `k1b` 18 分 59 秒だった。上限の内だが、余裕がほぼ無い。
- そこで `k2a` から `abandon-late:*` を `k2a-late` へ、`k1b` から `explore-today:siblings` を `k1b-siblings` へ移し、11 の群にした。上の run の検査ごとの秒数で足すと、分けた 4 つの群は 6〜13 分、ほかを含む最長は `k2a-late` の約 13 分。`gen-sync` が使う 4 形は `k1b` に残る。
- 11 の群の `--list` の和は 287 件で、引数なしの run の全 id と一致し、重なりは無い。

**2 回目のレビュー（読んだ head `5ef37f25`）:** 前回の 3 件は解消、新しい阻害は 0 件。軽い指摘が 1 件で、README の「`case:` は 31 件とも走査順 2 通り」が、`foreign_instance_rejected`（既定の順の中核 2 つで 1 回）と合わない。採用し、README を直した。

## 7. Phase C

### `develop` の取り込み（2026-12-23）

- 発見 C の収束の後、進行役が `4bfbe8e6` を衝突なしで取り込んだ。中核・比較・検査の directory と `offline-checks.yml` は `e676b830` と同じなので、発見 C の結果をそのまま使い、読み直さない。
- 取り込む前の `a2ed3922` の CI で、`harness-tests` の `WatchUnityRun` の offline test が 1 件落ちた（`natural exit passes arguments with spaces …`。launcher の状態が `running` のまま）。同じ test は、直前の run と手元では成功した。`tools/Harness/` はこのスライスの差分に無い。受容はせず、取り込んだ後の head の CI で見る。

### 発見 C（2026-12-23）

- **結果: 阻害の指摘は 0 件。** B への差し戻しは無い。GO の判定ではない。
- 対象: base `86be49c9` から implementation head `e676b830` までの差分（引き継いだ commit は `a2ed3922`）。開始の照合（HEAD、clean、祖先、head との差が `docs/handoff/` だけ、PR の状態ブロック）は全部一致。evidence bundle は作らず、固定した commit の差分を直接読んだ。
- 担当: 実装と別の新しい session（Claude Opus 5.6）。実装の担当のモデルは記録に無いので、系列の違いは言えない。同じ系列なら共通の盲点がありうる。

**構造。** 変えた file は AC-1 の範囲の中で、製品から中核への参照は 0 件。`KernelMateScan` → `KernelGuards` の一方向、控えの寿命、`KernelScanProbe` の記号の置き場は §3 と合う。行数は §3 の予想より多い: `SceneKernel.cs` は 1,279 → 1,384 で 8.2%（予想は 6% 未満）、`KernelCostChecks.cs` は 307（予想 190）、`KernelContractCases.cs` は 518 → 706（予想は +5〜60）。増えた分は §6.5 の照合・閉鎖の直し、説明文、契約の例で、新しい責務は混ざっていない。分割は求めない。

**引継ぎ票の 4 点。**

| 見た所 | code で確かめた事 |
|---|---|
| (1) `ViewIn` の切り離し（D10） | 切り離すのは閉じた個体の `Step` の 1 箇所で、`CanRetire` の後だけ。処理待ちの完了は規則の歩より先に当たるので、戻り済みの `ViewIn` を切り離す事は無い。切り離してから `ViewOut` が始まるまでの間も深さが `Active` なので「静か」に見えず、親は先に退場しない。`ApplyCompletion` の先頭は走っている段に触らず、2 回目の戻りは「走っていない段」として捨てる |
| (2) 中断と、出口の終わりの状態（D8・D9） | 中断の分岐は深さを 1 つ進めるだけ。`LoadCanceled` を書いた個体は、`LogicExit` でも実体の unload でも何も書かず、`AfterUnloading` へ進む。失敗では、閉じた後でも深さが進まない。始めの状態が `None` の行は、1 式が真になっても `None` を書くだけで効果を出さない |
| (3) `End` と控え（D3・D6） | 結果を個体と親へ書いてから外す。1 周の間に、進めなかった `Step` が書くのは `PhysicalGatePassed` だけで、控えの 2 つの式はこれを読まない。控えは周の始めと `finally` で空になる。子は親より先に終わるので、根の部分木を辿れば仲間は全部見える。閉鎖は写しを回し、解放の失敗を先に子の側から集める |
| (4) 偽の port の独立 | S4・R4・S28 は、port が受けた効果と自分の段の記録だけで決まり、中核の `ViewInDetached`・`CanRetire`・深さを読まない。退場が早すぎれば S1・S14、遅すぎれば S28 が赤になる。port の新しい欄は探索の鍵に入る |

- AC-9 の (1)〜(6) も読み、反する所は無い。(6) は式が返す行を全部見た。数えていないのは D12 が除く物と、§6.2 の表に書いた行だけ。正式な確認は判定 C が最終の head で行う。
- 例外経路: port が投げた時に渡し済みの効果が列に残るのは base と同じで、この差分は変えていない。

**誤った実装の patch の言明。** P1〜P24 の全部で、名指しの検査が赤になる経路を code で読めた。赤にならないと言える物も、確かめられない物も無い。経路が長い P2・P5〜P8・P17・P18・P20 の 8 件は、写しに 1 つずつ当てて名指しの検査を流し、全部 `FAIL`（終了コード 1）、何も当てない写しは `PASS` だった。判定 C の AC-8 の代わりにはしない。

**流した物（.NET だけ。Release、`a2ed3922`）。** `key:`・`case:`・`cost:` の 45 件、`abandon-case:` 18 件、`k1a-copy:`・`row-delta1c` の 37 件、`explore:single_plain`・`explore:mixed_inc_req` の 2 件が全部 `PASS`。`cost:roundtrip_*` の調べた数は §6.2・§6.3 の値と同じで、object の数は §6.5 のとおり 1 つ多い。11 の群の `--list` の和は 287 件で、引数なしの run と一致し重なりは無い。`contract-audit` は違反 0、`docs-audit` は違反 0（警告 7 件）。

**阻害しない指摘（どの凍結条件・常時契約にも反しない。head は変えない）。**

1. `docs/README.md` のこのスライスの行が「実装は未着手」、`SCENE_SYSTEM_PROGRAM.md` の「次の作業」が「次は Phase B」のまま。Phase D の harvest で直す。
2. `tools/SceneKernelOfflineTests/README.md` の群の説明に文の切れ目の誤り（「`k1b-siblings` に分けるで、どの検査も」）が在り、`Program.cs` の使い方の行の `--group` は 4 つの群しか挙げない。次にこの 2 file を触る時に直す。

**未確認（判定 C へ）。** 引数なしの run の残り、`k2a-wide`、`--measure-cost`、patch の正式な run、Unity の compile と filter の run、CI の所要（見た時点で群の job は 11 のうち 5 つが成功、残りは待ち）。段 1 の commit での base との比較（AC-2）は、§6.2 の記録を読んだだけで流し直していない。

### 判定 C の実行

実行担当が流した物の事実だけを書く。合否は書かない。

- 流した commit: `40bec6ff`（implementation head `21e46346` との差は `docs/handoff/` だけ）。開始の時に clean。2026-12-23〜24。担当は、実装にも発見 C にも関わっていない新しい文脈（Claude Opus 5.6）。
- 生の log・XML・`step.json`・patch・コマンドと終了コードの一覧は evidence bundle に在る（§0）。

| 対象 | 流した物 | 件数 | 終了コード |
|---|---|---|---|
| AC-1 | §2.2 の 3 つのコマンド | (1) 30 file、(2) 0 件、(3) 3 file（`KernelScanProbe.cs`・csproj・tools の README） | 0・1（`rg` は 0 件で 1）・0 |
| AC-3・4・6・7 | 引数なしの run と同じ 287 件を、11 の群の process に分けた run | `PASS` 287、`FAIL` 0、`INCOMPLETE` 0。id の集合は引数なしの `--list` と一致し、重なり 0 | 11 process とも 0 |
| AC-7 | `--group k2a-wide` の 33 件を、1 件ずつの process に分けた run | `PASS` 33、`FAIL` 0、`INCOMPLETE` 0。状態の数の最大は `abandon-never:grid_line_inc_inc_r2` の 46,123,622（2,895 秒。この 1 件だけは単独で流した） | 33 process とも 0 |
| AC-5 | `--measure-cost` 1 回。Unity・build・ほかの検査が動いていない時に、単独で | 中央値（最大）: `fan` 7.37（7.48）ms、`fan_env` 7.89（8.92）ms、`chain` 8.90（8.97）ms、`required_fan` 7.00（7.22）ms、`required_chain` 8.09（8.21）ms | 0 |
| AC-8 | patch P1〜P24 を 1 つずつ写しに当て、名指しの検査だけを流した run | 24 件とも、名指しの検査が `FAIL`。当てない写しでは、名指しの 15 id が全部 `PASS` | patch は全部 1、当てない写しは 0 |
| AC-10 | `40bec6ff` の CI（Offline checks の run 51347478115） | 群の 11 job が全部成功。log の `PASS` の行は 287 件で、引数なしの run の全 id と一致し、重なり 0。所要は下 | — |
| AC-11 | Unity の限定 run（見張り越し。`-nographics`） | 1,286 件が全部 `Passed`、failed 0・skipped 0・inconclusive 0、compile error 0。自然終了（強制停止なし） | Unity・runner・見張りとも 0、step は `passed`・0 |

- `PASS` でなかった物: patch の run の他には無い。流し直した物も無い。
- P24 の言明は「周ごと（または Add ごと）」なので、2 つの形を作って両方流した。どちらも `FAIL`、終了コード 1。
- CI の job の所要: `k1a` 9 分 07 秒、`k1a-incremental` 8 分 28 秒、`k1a-chain` 14 分 17 秒、`k1a-grid` 7 分 01 秒、`k1b` 12 分 08 秒、`k1b-grid-abandon` 9 分 47 秒、`k1b-siblings` 7 分 12 秒、`k2a` 7 分 31 秒、`k2a-late` 9 分 15 秒、`k2a-never` 13 分 14 秒、`k2a-never-grid` 8 分 48 秒。
- 手元の 287 件の行は、`seconds` を除いて CI の log と全部同じ。
- 同じ CI の `harness-tests` は成功した（上の「`develop` の取り込み」で落ちた `WatchUnityRun` の test を含む suite）。
- `contract-audit` は違反 0、`docs-audit` は違反 0（警告 7 件）。
- 流していない物: AC-2（段 1 の commit の記録を判断担当が読む）、AC-9（判断担当が code を読む）、全回帰ゲート。

### 判定 C

- **結果: GO（2026-12-24）。** 進める最低条件（I1〜I5・E1〜E5）と AC-1〜AC-11 を満たし、§2 の問いへの反証は無い。`FAIL`・`INCOMPLETE` は 0、差し戻しは無い。全回帰ゲートの通過を意味しない。
- 読んだ commit: `64560885`（HANDOFF）、implementation head `21e46346`（base `4bfbe8e6`。HEAD との差は `docs/handoff/` だけ）、段 1 は `841a3eb8` と `651a97ab`。開始の照合（HEAD、clean、祖先、PR の状態ブロック）は全部一致。
- 担当: 実装・発見 C・判定の実行のどれにも関わっていない新しい文脈（Claude Opus 5.6）。実行担当・発見 C の担当と同じ系列なので、共通の盲点がありうる。
- 証拠: bundle の 325 file の hash は manifest と全部一致。件数・id・終了コードは、上の「判定 C の実行」の表でなく、生の log・XML・`step.json`・CI の log から数え直した。表の値との食い違いは無かった。

| AC | 判定 | 根拠 |
|---|---|---|
| AC-1 | 合格 | 3 つのコマンドを自分で流した。(1) 30 file が全部範囲の中で、workflow の差分は群の追加と説明だけ。(2) 0 件（除外なしでは 27 file が当たるので、式は効いている）。(3) 許された 3 file だけ |
| AC-2 | 合格 | §6.2 の記録を読み、疑いは無い。`841a3eb8` の中核の差は `Look` の追加だけなので、base の振る舞いと見てよい。記録を抜き取りで確かめるため、`841a3eb8` と `651a97ab` を build して比べた: 数の在る 184 件のうち所要の短い 105 件は、`states`〜`effects` が全部同じ。数の無い base の検査 81 件と `case:removed_again_after_release_failure` は両方で `PASS`。`cost:` の値は §6.1・§6.2 と同じ。`GeneratedCases.cs` は base と同じ。残りの 79 件と `gen-sync` は記録を読んだだけ |
| AC-3 | 合格 | 6 形が `PASS`。object・要素は 2 回目と 1,024 回目、調べた数は 2 回目と 1,025 回目で同じ（調べた数は `child` 216、`root` 166、`root_with_required` 775、`logic_failed` 149、`stabled_never_returns` 213、`viewin_never_returns` 191）。終わった個体は 0。測り方の code も §5 と合う |
| AC-4 | 合格 | 5 形が `PASS`。検査は、256 個体が全部 Ready である事と、戻った時に全部終わっている事を見ている |
| AC-5 | 合格 | 中央値の最大は `chain` の 8.90 ms（基準 50 ms）。暖機 5 回・測定 5 回で、同じ時刻に重なるほかの検査は無い |
| AC-6 | 合格 | 変わる期待 1 件と足した 8 件が、2 つの走査順で `PASS`。例の歩と期待を §5 の表と 1 件ずつ読み合わせ、足りない物は無い |
| AC-7 | 合格 | 11 の process の和が 287 件で全部 `PASS`、id の集合は自分で取った `--list` と一致。`k2a-wide` は 33 件が全部 `PASS`。状態の数の最大 46,123,622 は上限の内 |
| AC-8 | 合格 | 24 件（P24 は 2 形）とも `FAIL`、終了コード 1。中身は下 |
| AC-9 | 合格 | 自分で code を読んだ。下 |
| AC-10 | 合格 | `40bec6ff` の CI の群の job 11 個が全部成功し、最長は `k1a-chain` の 14 分 17 秒。job の log の id は 287 件で重なりは無く、引数なしの run と一致。`--list` の和も自分で取って一致した |
| AC-11 | 合格 | XML の test-case は 1,286 件が全部 `Passed` で、全部が対象の namespace。`step.json` は `passed`・0、Unity は自然終了（終了コード 0）、compile error は無い |

**AC-8 の中身。** patch は全部、head と同じ blob に当たり、言明の誤りだけを入れている。build は全部成功し、`FAIL` の理由は言明の誤りから来る（例: P5 は 256 個体が残る、P11 は S28、P20 は S29、P24 は調べた数だけが増える）。P23 は、2 回目の `Remove` の期待より先に、§6.5 で足した S30 が赤になる。どちらも「終わった object から解放の失敗が消えた」事を見るので、別の理由ではない。25 個の patch を自分の写しでも 1 つずつ当てて流し、出力は `seconds` を除いて bundle と全部同じだった。

**AC-9 の中身。**

- (1) `ClosingReason` が返すのは、遅らせた `Remove` が効く時と、枠を取れない時の 2 つだけ。(2) `Descending` を真にするのは `Step` の 1 箇所。(3) 出口の段を始めるのは `StepDown` だけ。
- (4) 段 2 で足した分岐の条件は、走っている段が `ViewIn` か・`CanRetire`・`ViewInDetached`・書いた状態だけで、子の種類・定義の順・閉じた理由は無い。(5) `PumpStepLimit` は 10,000。
- (6) 式が返す行を全部見た。`Look` で数えていないのは、D12 が除く `KernelDefinitions` の組み立てと `KernelSnapshot`、中で数える `IndexOf` の呼び出し 2 行、本体の先頭で数える do 文の終わりの行だけ。

**自分で流した物と、読んだだけの物。** 流したのは AC-1、`--list`、段 1 の比較の一部、patch の全部。`k2a-wide`・引数なしの run・`--measure-cost`・CI・Unity は、生の証拠を読んだだけで流し直していない。

**残る指摘（どれも阻害しない。凍結条件・常時契約に反しない）。**

1. 段 1 の比較（AC-2）の生の log は bundle に無く、残っているのは §6.2 の記録だけ。§2.2 は記録を読むと定め、抜き取りの結果も一致したので、流し直しは求めない。
2. 発見 C の指摘 2 件（`docs/README.md` と program の古い進み具合の文、tools の README と使い方の行の文）は残っている。扱いは発見 C に書いたとおり。
3. Δ1 を採らない時は、新しい入口での N13 の扱いを決め直す（§6.3）。program §9 への入力で、このスライスの合否に入らない。

### 全回帰ゲート

- 状態: 不成立（owner 受容、`2a17a6d0`）。2026-12-24。全件は流し直していない。
- 流した head: `2a17a6d0`（implementation head `21e46346` との差は `docs/handoff/` だけ）。開始と終わりに clean。担当は、実装に関わっていない新しい文脈（Claude Opus 5.6）。
- コマンド: 空 filter の `run-tests.ps1 -WithGraphics` を、`tools/Harness/watch-unity-run.ps1 -WithGraphics` 越しに 1 回。
- step: `status=failed`、`exitCode=1`。`failure` は「失敗したテストがあります」「XML root result が Passed ではありません」「Unity process が正常終了しませんでした: 2」の 3 行。compile error は 0。
- XML: total 5,901、passed 5,842、failed 1、skipped 58、inconclusive 0。root の result は `Failed(Child)`。
- 終わり方: 自然終了（強制停止なし。見張りの終了コードは 0）。Unity の終了コードは 2 で、`unity.log` に `Exiting with code 2 (Failed). One or more tests failed.` が在り、crash の報告は無い。
- 所要: Unity の process は 53 分 56 秒。その前に、PC 全体の順番待ちが 48 分 57 秒（別の checkout の全 EditMode の run を待った）。

**落ちた test（1 件）。** `OneStarMaker.Tests.Editor.Build.Units.ContentUnitReleaseTests.Run_Twice_TheHeadPointsAtTheSecondRevision`（10.7 秒。`ContentUnitReleaseTests.cs` の 220 行目）。1 回目の公開が前提の assert で落ちた。期待は `Released`、実際は `PublishFailed`。理由の文（path は略す）:

> `The publish failed: The staging directory could not be moved after 1 attempt(s): '…/transport/.staging/<id>' -> '…/transport/<revision>.u.common'. Last failure: Access to the path '…/transport/.staging/<id>' is denied.`

**受容（owner、2026-12-24、chat）。** 落ちた 1 件を受け入れて Phase D へ進む。条件 2（同じ signature の前例）を満たさず、判断担当では受容できないので owner が決めた。根拠にした事実は、この PR の製品側の差分が失敗の経路に届かない事と、単独の診断の run で通った事である。通過とは扱わない。結ぶ課題は [PLAY_CONTENT_RESOLUTION_PROGRAM.md](PLAY_CONTENT_RESOLUTION_PROGRAM.md) の U11 (ca)。

**受容の条件に当てた事実。**

| 条件 | 事実 |
|---|---|
| 1. 受け入れ条件・常時契約の不成立ではない | どの AC もこの test を名指さない。base `4bfbe8e6` からの差分に、この test、`ContentStagingMove`、transport の公開の file は無い（製品側の差分は `SceneSystem/Kernel/` だけ） |
| 2. base か直前の run と signature を照合できる | 手元に XML が残る中で最新の全回帰（K2a の全回帰ゲート、2026-12-22）では、この test は `Passed`（0.4 秒）。base `4bfbe8e6` では流していない。staging の移動の access denied は S5-0（PR #210）の既知の原因（file の監視の open との重なり）と同じ種類の失敗だが、再試行を入れた後に上限で落ちた前例は、repo の文書・PR の検索・手元に残る run の XML から見つからなかった |
| 3. 単独で通るか | 通った（2026-12-24、診断の run 1 回。`ef9e8865`、この class だけの filter、ほかの条件はゲートと同じ）。19 件が全部 `Passed` で、class の test の集合はゲートの run と同じ。この test は 0.4 秒。step は `passed`・`exitCode=0`、自然終了、Unity の終了コード 0。`[ContentStagingMove] moved after 2 attempts` が 15 行あり、どれも 2 回目で通った。ゲートの通過とは扱わない |
| 4. 結ぶ既知の課題 | この失敗を扱う open の Issue は無く、S5-0 の行（`PLAY_CONTENT_RESOLUTION_PROGRAM.md`）は完了になっていた。受容の時に、同じ文書の U11 に (ca) を足した |

- 同じ run の `unity.log` に、`[ContentStagingMove] moved after 2 attempts` が 5 行ある（うち 2 行は、落ちた test の数秒前の別の test）。Unity Hub と ChatGPT の desktop app は、run の前から動いていた。
- `after 1 attempt(s)` は、code の上では、1 回目の移動が失敗して戻った時点で上限（2,000 ms）まで 50 ms を切っていた事を示す。つまり 1 回目の移動に約 2 秒以上かかっている。S5-0 の記録に在る失敗は、直後の移し直しで通る物だった。遅かった理由は分かっていない。
- 落ちた時刻（2026-12-23 19:50:44Z〜19:50:55Z）の前後を、診断の run の担当が読んだ。その時刻に重なる、ほかの重い処理の記録は見つからない。
  - 遅かったのはこの test だけではない。19:49:13Z〜19:52:17Z に始まった、content の build・取得の test 9 件が、K2a の全回帰の run より 1〜10 秒ずつ遅い（例: 同じ class の `Run_HeadCleanupDiagnostics_StillReleased` は 0.3 秒 → 7.2 秒）。19:54Z と 19:56Z にも 1 件ずつ在る。
  - Windows の event log（System・Defender・Ntfs・資源の枯渇・更新）は、19:45Z〜19:56Z に 0 件。task scheduler の log は無効で読めない。checkout の置き場の drive（HDD）の最適化が 19:46:10Z に中断で終わった記録は在るが、落ちた時刻の 4 分半前で、重なりではない。
  - 夜の定期の処理も、記録の上では重ならない（進行役が確かめた。時刻は日本時間。遅かったのは 4:49～4:52）。Evidence の日次清掃は 3:00:01 に始まり、上限の 10 分で打ち切られた。置き場の drive の最適化は 4:46:10 に止まり、次に始まったのは 5:46:10 である。
  - 手元に記録が残るほかの Unity の run は無い。Unity 以外の process の当時の負荷は記録が無く、分からない。
- 診断の run の原記録と、上の時刻の読み取りは、別の bundle に在る（ローカル固定、未昇格。作成した担当が別 process で取得し、9 file の hash が一致。取得案内は §0 と同じ置き場）。

## 8. Phase C'

- 状態: 独立レビュー 省略（`risk: normal`）、証拠の監査 省略（`risk: normal`）

## 9. Phase D

- Evidence: 判定 C・全回帰ゲート・診断の run の bundle は、別 process での取得と hash の照合が済み（ローカル固定、未昇格）、取得案内も置いた。日次清掃の登録の確認は `passed`（2026-12-24）。ただし、その job は 2026-12-22 を最後に完走しておらず、10 分の上限で打ち切られている。この PR の外の課題である。
- harvest の先: `SCENE_SYSTEM_PROGRAM.md` の §0・§9、`docs/README.md`、`tools/SceneKernelOfflineTests/README.md`。この HANDOFF は、その commit で削除する。
- `develop` は判定の後に `cb7f57d5`（[PR #328](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/328)、asset の保持の観測）へ進んだ。衝突は無く、中核・比較・検査の directory に触らないので、branch へは取り込まない。合わせた状態は、PR の CI（マージの結果に対して走る）で見る。
