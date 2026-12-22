# K2a: 戻らない hook が在っても、中核が待ち手を止めたままにしない（見限りの席）

## 0. メタデータ

- type: `slice`
- status: `D`（判定 C は **GO**、全回帰ゲートは **通過**（§7.3）。次は Phase D。計画は A3 凍結版の revision 1。A2 の 3 件、Draft PR の外部計画レビュー 3 巡と一次レビューを反映した）
- branch: `claude/scene-kernel-k2a`（PR の base は `develop`）
- implementation base commit: `8faa0630`（2026-12-22 の `origin/develop`。PR #320 のマージの後）。code の事実と行番号はこの commit の値
- implementation head commit: `fae2b00d`（最初の実装は `d754df7f`。外部実装レビューの指摘 2 件で、検査だけを直した。§6）
- A3 凍結記録: 承認者 owner（root）、2026-12-22、対象 revision 1（この commit）。根拠: 主担当の会話で owner が「新しく来たコメントを確認して対応したら凍結」と指示した
- workflow task: `scene-kernel-k2a`（`start` 済み。`end` は Phase D）
- risk: `normal`。理由: 中核は製品から呼ばれない（K1a の I1 のまま。§2 の I1）。公開 API・asmdef・`SceneState`・寿命の製品の code を変えない。誤りが残っても製品へは届かず、製品へ配線する K2c は `high` で全部の工程を通す。検査そのものが対象なので、誤った実装の patch と、見限りの無い中核で赤になる事を受け入れ条件に置く
- owner: root（依頼者）
- created: 2026-12-22
- expires: 2027-02-28、または置き換える revision。期限時は owner が更新・廃止を判断する
- harvest to: 規則と検査の説明は `tools/SceneKernelOfflineTests/README.md`（B で更新する）。結果と K2b・K2c への入力は [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-5。`unity/Assets/Docs/Architecture/` は変えない（製品の契約を変えないため）
- Phase A snapshot の取得案内・状態: 不要（Git の外の補助 file・期待値 file・照合 script を使わない）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 判定 C の bundle 1（tag `evidence/scene-kernel-k2a/1`。ローカルだけの tag）。ローカル固定済み（未昇格）。別 process の fetch と全 file の hash の照合は確認済み。取得案内は main checkout の git 管理外の evidence-guides に置き、進行役と、全回帰ゲート・Phase D の担当へ引き渡す。全回帰ゲートの原記録は別の bundle（同じ task）にローカル固定済み（未昇格）で、別 process の fetch と全 file の hash の照合は確認済み。取得案内は同じ置き場
- C' blind bundle の取得案内・状態: 対象外（`risk: normal` で独立レビューと証拠の監査を省く）
- 引継ぎ票:
  - 次の Phase・役割: Phase D（進行役が起こす担当）。判定 C は GO（§7.2）、全回帰ゲートは `865e950a` で通過（§7.3）
  - 次の作業: §9 の Phase D。harvest（§0 の「harvest to」）、base の進みの記録、最終の head の CI の確認の後、下の「マージ判断」の 4 条件を照合してマージと後始末へ進む。`865e950a` からの差分が文書だけなら全回帰は流し直さない。それ以外の file が変わったら flow.md の「通過の後に head が変わった時」に従う
  - 読む範囲: §0、§6 の「後続への入力」、§7.2、§7.3、§9
  - 必要な権限: 文書の編集、`gh`（進行役）、workflow-task の `end`。Unity は要らない
  - 停止規則: 「マージ判断」の条件が 1 つでも欠ければマージせず、状態と理由を PR と HANDOFF に書いて止める
  - 進行（owner の指示、2026-12-22）: 進行役 1 人が、発見 C から判定 C・全回帰ゲート・Phase D・マージ・後始末までを取りまとめる。owner は遠隔に居て応答できない。担当は確認を求めず、決められない事は停止規則で止める。発見 C、判定 C、差し戻しの B は、互いに別の新しい文脈の担当に分ける。push、PR 本文、状態ブロックは進行役だけが書く
  - マージ判断（owner が条件つきで先に出した。「問題無ければ」マージと後始末まで進める）: 条件は、発見 C に未解決の阻害の指摘が無い、判定 C が GO、全回帰ゲートが通過、最終の head の CI が全部成功、の 4 つ。1 つでも欠ければマージしない。凍結条件の意味・合否を変える判断、Phase A への差し戻し、既知の一覧に無い失敗の受容は、この承認に入らない。そこで止め、PR と HANDOFF に状態を書いて残す
  - base の進み: `develop` は S-9-4a（PR #319）のマージで進み、.NET の検査が link する `SceneLifecycleManager.cs` も変わった。B は、この file だけを develop の版に替えた手元の写しで、build と契約の例など 43 件が通る事を見た。PR の CI は base と合わせた形で流れる。マージの前に、その時の `develop` との差が、このスライスの検証の入力に届くかを見て記録する（flow.md のマージの後の全回帰の条件）
  - 引き渡さないもの: 全回帰ゲートの通過を、最終の head の CI の成功や、`develop` の今の先頭と合わせた形の検証の代わりにしない

## 1. 目的と対象外

- 目的: Scene の hook が戻らない時（自分の撤去を hook の中で待つ誤り、外の処理の停止など）でも、その Scene の結果を待っている呼び出し側を止めたままにしない手段を、Scene の寿命の中核に持たせる。その手段を使っても、片付けが今待つ物は 1 つも飛ばさず、hook が後で戻れば片付けを最後まで行う。
  - 文言の変更（2026-12-22。外部計画レビュー 1 巡目）: 元は「その手段を使っても、まだ動いている hook が触る物を先に壊さず、hook が後で戻れば片付けを最後まで行う。」。今の中核は、見限りが無くても、子の後始末の hook が走っている間に閉鎖の根でない祖先の scope を返すので、元の文は守れない（D1）。
- 利用者: なし（中核は製品からまだ呼ばれない。後で配線する framework の実装者が、この手段を呼ぶ政策を決める）
- 対象外: 製品（`SceneDirector`）への配線。誰がいつ見限るかの政策と時計。公開 API。解放の失敗で隔離した名前の解除（K3・K4）。Δ1・Δ4〜Δ7 の採否（K2b の測定の後に owner）。thread を同期に塞ぐ hook（見限りを呼ぶ側も動けない）。止まっている原因の自動検出。K1b の変種の表の写し損ねの修正。
- 現況: 中核は「始めた段の完了を必ず待つ」（R4）。だから 1 つの hook が戻らないと、その個体、祖先、同じ撤去の仲間の `Remove` と未決着の要求が永久に決着しない。K1a の await の地図では、既定の中核の 15 本のうち 8 本がこの形で止まる。owner は 2026-12-21 に、出口を K2 の前の規則の改訂で決めると決めた（program §9 の K1b の結果の 8）。
- UC ごとの利用者の入力: なし

## 2. 意思決定と受け入れ境界

- このスライスが答える問い: **「外から 1 回書く見限りの事実」を中核へ足した時、待ち手の決着と名前の扱いだけが変わり、撤去の順・片付け・待っていない個体の進行が変わらない事が、K1a と同じ総当たりで言えるか。**

### 2.0 決めた事

| # | 決定 | 理由 |
|---|---|---|
| D1 | 見限りは、待ち手の決着と名前の扱いだけを前へ出し、**今の片付けの待ちを 1 つも飛ばさない。** 走っている段は捨てない。走っている hook が祖先の資源を使い続けられる事は保証しない。今の待ちがそこまで見ないからで、2 つ在る: (1) 閉鎖の根でない祖先は、仲間の実体が外れれば、子の `PreLoadExit`（OnAfterUnLoaded）が走っていても自分の scope と枠を返す（終わりは子の終わりを待つ）。(2) 撤去は `OnStabled` の戻りを待たない | 待ちを飛ばして片付けると、今より広い順で、走っている hook が破棄済みの物に触る（PR #315 のコメント 7899386324 が、出口を飛ばす前の案を取り下げた理由） |
| D2 | 名前は **見限られた個体が終わるまで塞ぐ**。終われば使える（`OnStabled` が戻っていなくても、個体が終われば使える。戻った時の失敗は旧い個体に記録するだけ）。コメントの案（Director を閉じるまで隔離）は採らない | 隔離の理由は「実体が残っているかもしれない」事で、個体が片付けを終えればその理由が無い。伝播は祖先の名前にも及ぶので、永久の隔離は後で戻った hook の代価として大きすぎる。塞ぐ間に、次の世代を待たせず失敗にする点は案と同じ |
| D3 | 伝播の判定は「待っている」の必要十分にせず、§2.3 の A3 の単純な形にする | 広めに印が付いても、寿命の進みは変わらず、個体が終われば名前は戻る（D2）。代価: 同じ閉鎖の X・Y が両方とも `PreLoadExit` に入った後に X を見限ると、もう X を待っていない Y の `Remove` も見限りで決着し、その後の Y の解放の失敗はその `Remove` に載らない（名前の隔離と `InstanceEnded` には出る）。段ごとの待ちを写す判定は、guard の表の写しを 2 つにする |
| D4 | 閉じる規則は 2 つのまま、片付けの始まりは 1 つのままにする。伝播は閉じる規則ではなく、事実を書いた直後に計算する | K1a の AC-7 の構造を保つ。伝播の条件は「個体が閉じた時」と「見限りを書いた時」にしか真に変わらない |
| D5 | 子孫へは伝えない。止まっている個体を指すのは呼び手の仕事である | 子は、親の段を待たない。止まっている段は `KernelSnapshot` の `running`（`OnStabled` は `stabled=Running`）で読める |

- **前提にする規則の組: Δ1 を採った側（既定の中核）。** Δ1 を外した組（今の契約）では、Ready の前の `Remove` は `OnStabled` が戻るまで保留される。そこへ A2 の (a) を当てると、保留の待ちを飛ばして退場が始まり、D1 が成り立たない（試作で確かめた。§4）。だから Δ1 を採らないと決まったら、流し直すだけでは足りず、A2 の (a) を「保留の待ちは飛ばさない」形に改めてから配線する。逆に Δ1 を採れば、今の Director だけが止まる 3 本（`stabled_awaits_self_removal`・`required_stabled_awaits_root_removal`・`nested_required_awaits_root_removal`）は、見限りが無くても流れる。この依存は `abandon-today-*`（§5）が検査の行として残す。
- スライス分割の判断（A1 の終わり）: **K2 を 3 つに分ける。** K2 には独立に失敗しうる未知が 3 つある。
  - **K2a（本書）** 規則の改訂。答えは .NET の上だけで出る。
  - **K2b** 仮配線の測定（スパイク。code は採らない）。既定の中核を `SceneDirector` の後ろへ仮に繋ぎ、既存の Scene の test を「Δ による書き直し」「原因 3（program §9 の K1b の結果の 5）による差」「退行」に分け、同じ frame の再入・解放の失敗・VfxSystem の回収・閉鎖時の残りを Unity の上で見る。owner が Δ の採否を決める材料になる。
  - **K2c** 本配線と旧い寿命の code の削除（同じスライスの中で消す。切替を残してマージしない）。`risk: high`。
  - 順: K2a と K2b は、Δ1 の採否を除いて互いの結果を要らず、並行できる。K2c は両方の後。1 つにすると、.NET で 1 日で出る否定の答えを、Unity の配線の後に知る事になる。
- S-9 との順: K2a は S-9 のどのスライスとも file が重ならず、待たない。K2b は捨てるので待たない。**K2c の implementation base だけは、S-9-4a（PR #319）のマージの後の `develop` にする。** #319 は `SceneDirector`・`SceneLifecycleManager`・`SceneRequest`・`SceneDirectorStreamingBackend` に観測を足し、K2c は同じ所を置き換えるからである。S-9-4c 以降は待つ理由が無い。
- risk と工程: `normal`。独立レビューと証拠の監査を省く。発見 C・判定 C・全回帰ゲートは行う。

### 2.1 進める最低条件

**不変条件**

- **I1 製品の振る舞いを変えない。** 製品のどの経路も中核を実行しない。
  - 崩しうる経路: 中核の file は Runtime の assembly に在るので、製品の code が参照を足せる。探索した境界: `SceneSystem.Kernel` の参照は、base で `Kernel/` と検査だけ（K1a の AC-1 (2)）。未確認: なし。
- **I2 見限りを書かない入力列では、中核の結果が 1 つも変わらない。**
  - 崩しうる経路: 需要の見直し（`SceneKernel.cs:570`）、名前の問い（`KernelNameSlots.cs:47`）、`Remove`（`SceneKernel.cs:229`）に手を入れる。K1b の写しも同じ中核を通る。未確認: なし（既存の全検査が見る）。
- **I3 見限りは寿命の規則を変えない。** 見限られた個体でも、段の順・撤去の順・出口の対・枠の排他（S1〜S6、S12、S14、S16、S19、S21〜S23、R4）は破れない。
  - 崩しうる経路: 早く決着した個体を終わったと扱う、完了を捨てる、枠を先に返す。未確認: `chain`・`required`・`single`・`ondemand_exit` の再入つきの形は、試作で流していない（§4）。
- **I4 検査は、見限りの規則を 1 つ壊した中核を赤にする。**

**成立条件**

- **E1** 段が永久に戻らない時、その個体を見限れば、待ち手が 1 つも残らない。残る個体は、見限られた個体だけである。関係の無い個体は、終わるか Ready に居る。
- **E2** 見限った後で段が戻れば、全部の個体が普通に終わり、その名前は再び受理される。
- **E3** await の地図の「止まる」8 本は、待っている hook の個体を見限れば、全部流れる。
- **E4** 検査の所要が CI の job の上限の中に収まる。

### 2.2 受け入れ条件

| AC | 条件 | 対象 | 失敗経路 |
|---|---|---|---|
| AC-1 | (1) `git diff --name-only <base> <head>` が、`Kernel/` の file、`tools/SceneKernelOfflineTests/`、`.github/workflows/offline-checks.yml`（matrix の群 `k2a` の項の追加と、直前の群の comment の更新だけ）、`docs/handoff/` だけである。(2) `rg -n "SceneSystem\.Kernel" unity/Assets --glob '!**/SceneSystem/Kernel/**' --glob '!**/Tests/Scene/KernelComparison/**'` が 0 件 | I1 | 製品の code が中核を参照すると (2)、製品の file を変えると (1) に出る |
| AC-2 | head の引数なしの run で、base に在る検査の id が全部在って `PASS`。base と head の両方で流した時、`explore:`・`explore-today:`・`hazard:` の各 id の `states`・`transitions`・`c1`・`quiescent`・`prunes` が同じ | I2 | 見限りの無い入力で状態や効果が増減すると、数が変わる |
| AC-3 | 同じ run で、§5 の CI の群 `k2a` の `abandon-late:<id>` 14 件と `abandon-never:<id>` 11 件が `PASS`（`k2a-wide` の 33 件は AC-11） | E1・E2・I3 | 待ち手が残れば L1 か S25、印の過不足は S26、受理の過不足は S27、寿命の規則が破れれば S1〜S23・R4、見る順で変われば C1 の違反になる。空振りは到達の目標で落ちる |
| AC-4 | 同じ run で `abandon-hazard:<id>` 15 件が `PASS` | E3 | 決着しなければ、hook が戻れず L3 の違反になる |
| AC-5 | 同じ run で `abandon-case:<id>` 18 件（§5）が、前から・後ろからの 2 つの中核の両方で `PASS` | E1・E2・I3 | 結果の値・理由・効果の順が期待と違えば `FAIL` |
| AC-6 | §5 の patch の各々を head に当てると、名指しの検査が `FAIL` の行を出し、終了コードが 0 でない | I4 | `PASS` のままなら、検査がその規則を守っていない |
| AC-7 | 判定 C の担当が code を読み、(1) 閉じる規則が 2 つのままで、(2) 出口を始めるのが下りの枝の 1 箇所だけで、(3) `Complete`・`Step`・`StepDown` と、`KernelGuards.cs` の入る・出る guard が見限りを読まない、を確かめる | I3・D4 | 見限りの時だけの片付けの道を足すと (2)(3) に反する |
| AC-8 | head の CI で `dotnet-offline-tests (SceneKernelOfflineTests, …)` の群 `k1a`・`k1b`・`k2a` が成功し、`--list` の和が、引数なしの run の全 id と一致して重なりが無い。`k2a-wide` は引数なしの run と CI に入らない | E4 | 上限の超過か、どの群にも入らない id が出る |
| AC-10 | 同じ run で `abandon-today-hazard:<id>` 15 件と `abandon-today-case:stabled_exit_starts_early` が `PASS`（期待は §5） | §2.0 の前提 | 今の契約の組で止まる本数や、見限った後の流れ方が期待と違えば `FAIL` |
| AC-11 | 判定 C の担当が、最終の head で `--group k2a-wide` を流し、§5 の `k2a-wide` の 33 件が全部 `PASS`。`INCOMPLETE` は不合格。複数の process に分けて流してよい | E1・E2・I3 | CI に収まらない形の違反は、ここにだけ出る |
| AC-9 | 判定 C の担当が、検査の code を §5 の表と 1 件ずつ照合し、対象の id・予算・期待が一致する | I4 | 期待を code で省く、予算を下げると食い違う |

合格例と不合格例:

- AC-2: 合格は、数が全部同じで `seconds` だけが違う事。`states` が 1 でも違えば不合格。中核に欄を足すので鍵の値は変わるが、状態の数は変わらない。検査の側に足す参照（hook の段が、自分の出した `Remove` を指す物）は鍵に入って状態を細かく分けるので、見限りの予算が在る時だけ持たせる（試作で `hazard:` 3 件の数がずれた原因）。
- AC-3 の `abandon-never`: 違う個体を見限った枝で待ち手が残る事は違反に数えない（D5）。止まっている個体を見限った枝で 1 つでも残れば不合格。

### 2.3 規則（B が実装する正）

K1a の規則（program §9 の K1a の結果。code の正は `Kernel/`）に、次だけを足す。

- **A1 事実。** `Abandon(個体)` は、`Remove` と同じく外から事実を書いて pump を起こす。個体ごとに 1 回で、取り消せない。終わった個体・知らない個体・既に印の付いた個体（伝播で付いた物を含む）・閉鎖の後には、何もせず `false` を返す（書いたら `true`）。
- **A2 書いた時。** (a) 閉じていなければ「失敗」で閉じる（今の閉じる手順を通す。Ready の前の親への失敗の伝播も同じ）。(b) 見限りの印を付ける。(c) その個体の未決着の要求を `NotReady`（理由は閉じた理由）＋見限り、`Remove` を「終わりは未定」（`End = None`）＋見限りで、その場で決着させ、列から外す。解放の失敗の欄には、その時点で確定している失敗を載せる: 要求は自分の解放の失敗、`Remove` は「自分か子孫に、解放の失敗が確定した個体が居る」。その個体がまだ終わっていなくても数える。**真は確定、偽は「まだ分からない」** で、失敗が無い意味ではない。`InstanceAbandoned` の効果は、その個体の決着の効果より先に出す。この効果は記録で、閉鎖の後も捨てない。
- **A3 伝播。** 閉じていて終わっていない個体 y に、次のどちらかが成り立てば y にも印を付け、(c) を行う。変わらなくなるまで続ける。個体を作った順に周回し、周回の中で付けた順に効果を出す（見る順の生成引数に依らない）。
  - y の子に、終わっていない見限られた個体が居る。
  - y が枠を取っていて、自分が閉鎖の根ではなく、同じ閉鎖の仲間に、終わっていない見限られた個体（**閉鎖の根を除く**）が居る。
- **A4 伝播の時点。** 見限りを書いた時と、個体が閉じた時（需要の見直しの後）。開いている祖先には付けず、後で閉じた時に付く。
- **A5 後から来る待ち手。** 見限られて終わっていない個体への `Remove` は、その場で (c) と同じ作り方の値で決着する（後の `Remove` には、その間に分かった解放の失敗が載る）。**`Remove` が個体を閉じ、その閉じで印が付いた時も同じ。** 待ち手を足すのは閉じた後なので、足す所でもう 1 度見る（試作で落ちた所）。
- **A6 名前。** 終わっていない見限られた個体を持つ名前への `Add`（子孫への `Add` を含む）を拒む。枠を取っていない開いた個体は、**枠の列で自分より前に**そのような個体が居る時だけ失敗する（後ろの個体は待たないので、見限りの影響を受けない）。個体が終われば元へ戻る。解放に失敗すれば、今の隔離がそのまま残る。
- **A7 変えない事。** 走っている段の完了を待つ（R4。`OnStabled` を除く）。片付けの待ちの条件は、見限りが在っても無くても同じである（D1 の (1)(2) も今のまま）。戻れば出口を普通に走らせる。終わりの理由の値を足さない。枠は個体が片付けの最後に返す。
- **A8 port の中からの呼び出し。** `Remove` と同じく、効果の受け手・段の開始の中から呼べる（事実を書いて戻る）。
- **変わる不変条件は 1 つ:** 「結果は個体の終わりより前に渡らない」（S11・S17）に「見限りの結果を除く」が付く。見限りの結果の解放の失敗は、個体の終わりの理由（S15）ではなく、決着の時点の port の記録と、(c) と同じ定義（port が `NameQuarantined` を受けた個体が、要求は自分、`Remove` は部分木に居るか）で比べる。足す不変条件: 「見限られた個体に未決着の待ち手は居ない」（S25）、「見限られた個体は閉じている」（S24）、「印が付くのは、直接見限った個体と A3 が指す個体だけで、その全部」（S26）。結果が「見限り」なのは、印の付いた個体がまだ終わっていない時点の決着だけである。

呼び手への意味: 「見限り」の結果は「終わった」ではない。実体と資源はまだ残りうる。`InstanceEnded` の効果は、後で片付けが終わった時に普通に出る。

### 2.4 判定・停止

- ここでは答えない問い: 見限りを公開面でどう見せるか、誰がいつ呼ぶか（K2c）。Δ の採否（K2b の後に owner）。Δ1 を採らない時は、A2 の (a) を改める（§2.0 の前提）。ほかの Δ を 1 つでも採らない時は、待ちの形が変わるので、K2c は配線の前にその規則の組で `abandon-*` を流し直す。名前が 4 個以上の形。
- 判定定義: GO = AC-1〜AC-11 を満たす。NO-GO = どれかを満たさない。
- 停止規則: 最低条件を満たし反証が無ければ GO で終える。§2.3 の規則で閉じない順が出たら、規則を B で足さず Phase A へ戻す。`k2a` の job が CI の上限（30 分）で落ちたら、同じ run の `k1a` の job と検査ごとの秒を比べる。全部が一様に遅ければ runner の揺れなので流し直す。`k2a` だけが試作の比より遅ければ、予算を B で削らず Phase A へ戻す。
- A3 後の例外承認: なし
- 決定記録: 2026-12-22、B、revision 1、適用は implementation head から。§5 の「`Abandon` の戻り値も A1 の期待と毎回比べる」は、port の外からの呼び出しでは一般の検査、中核からの呼び出しの中では契約の例 `abandon_inside_notice` が見る、と読む。中では port の記録が中核より遅れ、期待を port から求められないため。`abandon_inside_notice` は、通知の中の `Abandon` が `true` を返す事も見る。どの条件の合否も変えない
- 本文へ転記した実装制約: `Kernel/` の全 `.cs` の先頭に `#nullable enable`。`record` を使わない。`UnityEngine`・UniTask・`#if` を使わない（.NET の検査が link する）。新しい `.cs` に `.meta` を付ける。asmdef を変えない。
- 未決事項: なし

## 3. 責務マップ

| file | 責務の変化 | 行数（現在 → 予想） |
|---|---|---|
| `Kernel/KernelGuards.cs` | 見限りが誰に及ぶか（A3）の問いを、`MatesReleased` の隣に足す。変わる理由（個体どうしの待ちの関係）が同じなので、file を分けない | 380 → 415 |
| `Kernel/SceneKernel.cs` | API を 1 つ足し、印を書いて待ち手を決着させる。伝播の呼び出しは 2 箇所: `Abandon` が印を付けた直後（既に閉じている個体は閉じる手順を通らない）と、需要の見直しの終わり（後で閉じた時） | 1,196 → 1,250 |
| `Kernel/KernelInstance.cs` | 印を 1 つ持つ。終わりで既定値へ戻す | 127 → 131 |
| `Kernel/KernelNameSlots.cs` | A6 の 2 つの問いを持つ: 受理が読む「この名前は使えないか」と、閉じる規則が読む「この個体の前に、待っても空かない個体が居るか」。隔離の状態は変えない。呼び手 3 箇所と説明文を直す | 111 → 135 |
| `Kernel/KernelContracts.cs` | 結果の 2 つの型に見限りの印、効果に `InstanceAbandoned` | 224 → 238 |
| `Kernel/KernelRequests.cs`・`KernelSnapshot.cs` | 見限りの結果の値を作る。写しに印を足す | 256 → 266、78 → 79 |
| `tools/SceneKernelOfflineTests/KernelAbandonCases.cs`（新） | `abandon-case` 18 件と、`abandon-never`・`-late`・`-hazard` の対象の一覧、今の契約の組の検査 | 0 → 260 |
| 同 `KernelExplorer.cs`・`FakeKernelPort.cs`・`KernelInvariants.cs`・`KernelScenarios.cs`・`Program.cs` | 入力 `Abandon`・`Hang`（その段はもう完了しない）、予算の欄 2 つ、hook の待ちは「その hook が出した `Remove` の待ち手が決着したら」解ける。S24〜S27・L3・到達の目標、群 `k2a` | 1,004 → 1,050、982 → 1,015、558 → 600、293 → 310、364 → 390 |

- `SceneKernel.cs` は 500 行を超えている。増分は 5% 未満で、K1a の「pump・API・効果の順は 1 つの規律」という非分割の理由は変わらない。伝播の判定は待ちの関係の問いなので `KernelGuards.cs` に置く。K1b の変種の分岐は、Δ の採否の後に K2c が消す。
- 依存の向き・asmdef・公開面は変わらない。

## 4. 実装計画

- 順序:
  1. 検査を先に足す: `Abandon` を「何もしない」で置き、`abandon-*` が `FAIL` になる事を §6 に記録する。
  2. §2.3 を書き、`abandon-*` を通す。
  3. 引数なしの run で AC-2 の数を base と比べる。
  4. CI の matrix に群 `k2a` を足し、README を直す。
  5. 出口: `pwsh tools/docs-audit.ps1`、`pwsh tools/contract-audit.ps1`、§5 の起点 filter の Unity の run。
- Phase A へ差し戻す条件: §2.4 の停止規則。
- 対象外を維持する方法: AC-1。
- **試作（2026-12-22。主担当。捨てる code で、合格の根拠に数えない）。** base の中核の写しに §2.3 を書き、同じ探索器に入力 2 つを足して流した。
  - 最初の版は A5 の後半が抜けていて、await の地図 9 本と `ondemand_race`・`chain_fault` で待ち手が残った。直した後、`abandon-hazard` 15 件と、下の「流した物」は全部 `PASS`（違反 0）。
  - 流した物（A6 を 2 つの問いに分け、S26・S27 を足した版）: §5 の `abandon-hazard` 15 件と `-late` 13 件・`-never` 10 件は全部 `PASS`、手元で合計約 330 秒。ほかに広い組も流した。`-late` は `siblings` と残りの `grid_*_r2` の全部、`-never` は `two_roots`・`mixed_req_inc` と、残りの `grid_*_r2`（`grid_fan_inc_inc_r2` を除く）が `PASS`。`siblings`・`grid_fan_inc_inc_r2` の `-never` と、`incremental` の両方は、1,200 万状態の上限で終わらず、違反の有無は未確認。
  - 所要: `k1a` は手元で約 310 秒、CI の直近 6 回で 10〜17 分。`k2a` は手元で約 350 秒、`k1b` は約 285 秒に今の契約の組の約 80 秒が加わる。どちらも `k1a` より少し大きい位と見込む（CI では未確認）。
  - 既存の検査: base に在る 189 件（`k1a` 96、`k1b` 93）は試作で全部 `PASS`。base も流して数を比べ、`hazard:` の 3 件の外は `states`・`transitions`・`c1`・`quiescent`・`prunes` が全部同じ。3 件（`ondemand_under_required_awaits_parent_removal`・`preunload_awaits_sibling_removal`・`stabled_awaits_sibling_removal`）は `states` と `transitions` だけが 1〜2% 以内で多く、検査の側に足した参照を外すと base と一致した（AC-2 の合格例の行）。
  - 規則を壊した中核: 子からの伝播なし・仲間からの伝播なし・名前を塞がない、の 3 つは、最初の版で、どれも赤になった。次の版で、後で閉じた時に伝播しない（P8）・閉じた個体なら誰へでも伝える（P11 を含む広い形）は S26、段を待たずに終わらせる（P5）は S21 で赤になった。
  - 外部計画レビュー 1 巡目の後に、新しい捨てる写しで、その指摘の 4 つの順（`intermediate_scope_returns_first`・`stabled_returns_after_reuse`・`known_release_failure`・`mate_settles_early`）を固定例として流し、前から・後ろからの両方で期待どおりだった。Abandon を抜いた `intermediate_scope_returns_first` でも M の枠は先に返った。P15 を当てると `known_release_failure` が赤になった。既存の `k1a` 96 件も全部 `PASS`。
  - 一次レビュー（コメント 7931106067）の後に、解放の失敗を載せる版で探索を流し直した。`abandon-hazard` 15 件、`-late` 13 件、`-never` 10 件が全部 `PASS`。足した `grid_fan_dem_dem_r2` は `-never` だけをこの版で流して `PASS`（`-late` は前の版で `PASS`）。予算を下げた 3 形は、`siblings_small`・`grid_fan_inc_inc_small` の `-never` と `incremental_small` の両方が `PASS`（1 件 50〜85 秒。ほかの run と並べて）。`k2a-wide` の残りは、この版では流していない。
  - 今の契約の組（同じ版）: 見限り無しで 11 本が止まり、4 本が流れた。見限り 1 回で 15 本とも `PASS`（約 80 秒）。`OnStabled` の走行中に見限ると、保留されていた退場が `OnStabled` の戻りより先に始まった。
  - 外部計画レビュー 2 巡目の後に、`failed_middle_not_ended`・`two_hung_siblings` と、伝播で印の付いた個体への `Abandon` を固定例で流し、期待どおりだった。解放の失敗を部分木で数える前の版（P16 と同じ）では `failed_middle_not_ended` が赤だった。数え方を直した版での探索は一部だけ流した: `abandon-hazard` 10 件、`-late` 5 件、`-never` 3 件が `PASS`。残りの探索は 1 つ前の版の結果である。
  - 未確認: `abandon-case` の残り 12 件、P0・P4・P6・P7・P9・P10・P12〜P14、到達の目標、`OnStabled` が戻らない形、中核の `Abandon` の戻り値、Unity での compile。

## 5. テストとレビュー計画

**対象の id**

- `abandon-hazard:<id>`: `KernelHazards.All()` の 15 件。予算は元のまま＋見限り 1 回。
- CI の群 `k2a`:
  - `abandon-late:<id>` と `abandon-never:<id>` の両方（11 件ずつ）: `poison`・`chain_fault`・`mixed_inc_req`・`rejoin`・`addchild`・`ondemand_exit_plain`・`required_exit`・`grid_line_req_req_r2`・`grid_line_dem_req_r2`・`grid_fan_req_dem_r2`・`grid_fan_dem_dem_r2`。
  - `abandon-late:<id>` だけ（3 件）: `two_roots`・`grid_line_req_inc_r2`・`grid_line_inc_req_r2`。
- CI の外の群 `k2a-wide`（33 件。引数なしの run と CI には入らない。手元で直列に流すと約 45 分）:
  - `abandon-late`: 上に無い `grid_*_r2` の 12 件と、`siblings`・`mixed_req_inc`。
  - `abandon-never`: 上に無い `grid_*_r2` のうち `grid_fan_inc_inc_r2` を除く 13 件と、`two_roots`・`mixed_req_inc`。
  - 上限で終わらない形は、予算を下げた版を置く。`incremental_small`（定義は `incremental`、予算 (1,2,0,1,0,0)）は両方。`siblings_small`（定義と世代の上限は `siblings`、予算 (2,1,0,1,1,0)）と `grid_fan_inc_inc_small`（予算 (1,1,0,0,2,0)）は `abandon-never` だけ。
- 群 `k1b`（今の契約の変種の検査なので、ここに置く）: `abandon-today-hazard:<id>` 15 件と `abandon-today-case` 1 件。
- 予算は、下げた版の外は元のシナリオのまま、見限り 1 回を足し、`never` はさらに「戻らない段」1 回（`OnStabled` を含む）を足す。
- この検査の外に残る物: `incremental` の元の予算、`siblings`・`grid_fan_inc_inc_r2` の元の予算の `never`、`grid_*_a3`、再入つきのシナリオ。
- 見限りは、終わっていない個体の全部に、どの状態でも書ける。

**静止の時の合否（完了しうる段が無い状態で見る）**

- `late`: 今の L1 を除外なしで当てる。
- `never`・`hazard`: 「戻らない段か、自分の待ちが未決着の hook を持つ、終わっていない個体」の中に、`Abandon` をまだ呼んでいない個体が居る状態だけを除く。呼んだかどうかは port が呼び出しの時に記録し、中核の効果では数えない（何もしない `Abandon` が除外に入って通るのを防ぐ）。
- `never` で除かれない状態: 待ち手は 0。終わっていない個体は、見限られた個体か、開いた Ready だけ。
- `hazard` で除かれない状態: 今の L1 を全部当てる。自分の待ちが解けない hook が残れば L3。

**今の契約の組（Δ を全部外した変種）での検査**

- `abandon-today-hazard:<id>`: await の地図の 15 本を `AsToday()` で 2 回流す。見限りの予算が 0 なら、既定で止まる 8 本と §2.0 の 3 本の、合わせて 11 本が L1 で止まり、4 本は流れる。見限り 1 回を足せば、15 本とも `hazard` と同じ合否で流れる。
- `abandon-today-case:stabled_exit_starts_early`: A を Add、`OnStabled` 中に Remove(A)（保留で、閉じない）、Abandon(A)。期待は「`Remove` は見限りで決着し、**`OnStabled` が戻る前に `ViewOut` が始まる**」。望む振る舞いではなく、この組で D1 が成り立たない事の記録である。Δ1 を採らないと決まれば、A2 の (a) と一緒に期待を逆にする。Δ1 を採れば、変種と一緒に消す。

**検査に足す不変条件と到達の目標**

- S26 は、印の効果を受けた時（根拠の無い印）と歩の後（付くべき個体の漏れ）に、port の記録（親子・閉鎖の根・枠・終わり）から独立に求めて比べる。S27 は、期待と受理・拒否の食い違いを両方向で違反にする（port の中からの呼び出しを除く）。`Abandon` の戻り値も A1 の期待と毎回比べる。
- 目標: `hazard` は「待っている hook の個体を見限った後に、その hook が戻った」。`never` は「戻らない段を持つ個体を見限った」。`late` は「見限られた個体が普通に終わった」。親子の在る形は「伝播で印が付いた」も。

**`abandon-case`（入力列と、先に書く期待）**

| id | 入力列 | 期待 |
|---|---|---|
| `hung_preload` | A を Add、PreLoad 中に Remove、Abandon、`Add(A)`、PreLoad が戻る、出口を全部、`Add(A)` | Remove は見限りで決着。1 回目の `Add` は拒否。PreLoad の出口と scope の解放が走り、`Removed` で終わる。2 回目の `Add` は受理。終わった 1 世代目への `Remove` は普通の結果（`Removed`）を返す |
| `pending_request` | A を Add、論理の段の中で Abandon | 要求は `NotReady`・`Failed`・見限り。段は走ったまま |
| `ancestor_waiter` | Ready の P・D で Remove(D)、D の `LogicExit` 中に Remove(P)、Abandon(D)、段が戻る、出口を全部、`Add(P)` | D・P の順に印が付き、P の Remove が見限りで決着。P の退場は D が終わるまで始まらない。P が終わった後の `Add(P)` は受理 |
| `later_closed_ancestor` | Ready の P の下で、走っている D を Abandon、その後に Remove(P) | P は Abandon の時は Ready のまま。Remove(P) はその場で見限りで決着 |
| `root_does_not_reach_children` | P の論理の段の中（必須の子 C は Ready）で Remove(C)、Abandon(P) | P の要求は見限りで決着する。C に印は付かない。C の Remove は C の終わりで、普通の結果（`ParentClosed`）で決着 |
| `next_generation_fails` | A を Remove（片付け中）、`Add(A)`、旧い A を Abandon | 待っていた 2 世代目は `Failed` で終わる。旧い A の片付けは続く |
| `no_op` | 終わった個体・2 回目・伝播で印の付いた個体（仲間と閉鎖の根）・Dispose の後に Abandon | 効果が 1 つも出ず、`false` が返る |
| `late_release_fails` | 見限った A の段が戻り、実体の unload が失敗 | Abandon の時の `Remove` の結果は解放の失敗が偽。後で `ReleaseFailed` で終わり、名前は隔離のまま |
| `remove_after_abandon` | 見限った A に Remove を 2 回 | 2 回とも、その場で見限りで決着 |
| `earlier_generation_keeps_going` | R・M（R の必須）・L（M の要求の子）で `Add(L)`、Remove(M の 1 世代目)、`Add(M)`、`Add(L)`、L の 2 世代目を Abandon | L の 2 世代目の要求は見限りで決着する。L の 1 世代目は閉じず、要求も決着しない（列の後ろの個体の見限りは及ばない） |
| `separate_closures` | Ready の P の要求の子 X・Y を別々に Remove、両方の退場中に X を Abandon | X の Remove だけが見限りで決着。Y に印は付かず、Y の Remove は Y の終わりで `Removed`。Y の退場中の `Add(Y)` は受理 |
| `intermediate_scope_returns_first` | P・M（P の要求の子）・L（M の要求の子）を全部 Ready にして Remove(P)。L・M の実体を両方 unload し、L の `PreLoadExit` 中に Abandon(L)、M の `PreLoadExit` と `ScopeRelease` が成功 | M の枠は返る。M は終わらない（L を待つ）。P の退場は始まらない。L が戻れば全部終わる。**Abandon を抜いた同じ列でも、M の枠の返却と終わりは同じ** |
| `stabled_returns_after_reuse` | A を Add、`OnStabled` 中に Abandon、出口を全部成功、`Add(A)`、旧い `OnStabled` が失敗で戻る | 1 世代目は `Failed` で終わる。2 回目の `Add` は受理。旧い失敗は 1 世代目に 1 回だけ記録され、2 世代目は閉じず Ready になる |
| `known_release_failure` | Ready の P と要求の子 X・Y で Remove(P)・Remove(Y)、X の `PhysicalUnload` が失敗して X が終わる、Y の `PreLoadExit` 中に Abandon(Y)、もう 1 度 Remove(P) | P の `Remove` は 2 回とも見限りで、解放の失敗は真。Y の `Remove` は見限りで、解放の失敗は偽 |
| `failed_middle_not_ended` | P・X（P の要求の子）・L（X の要求の子）を全部 Ready にして Remove(P)。X の `PhysicalUnload` が失敗、L の `PhysicalUnload` は成功、L の `PreLoadExit` 中に Abandon(L)、Remove(X)、Remove(L) | X は隔離されたがまだ終わらない。P と X の `Remove` は見限りで、解放の失敗は真。L は見限りで偽 |
| `two_hung_siblings` | Ready の P の要求の子 X・Y を別々に Remove、両方の `LogicExit` 中に Abandon(X)、Abandon(Y)。X だけ終わらせて `Add(Y)`・`Add(X)`、Y も終わらせて `Add(Y)` | Y の `Remove` は Abandon(Y) まで決着しない。X が終わった後、`Add(X)` は受理、`Add(Y)` は拒否。Y が終われば受理。P は Ready のまま |
| `mate_settles_early` | Ready の P と要求の子 X・Y で Remove(P)、次に Remove(Y)（X・Y は同じ閉鎖の仲間）。X・Y が両方とも `PreLoadExit` に入った後に Abandon(X)。Y の `PreLoadExit` が成功し、`ScopeRelease` が失敗、もう 1 度 Remove(P) | Y の `Remove` は Abandon の時に見限りで決着し、解放の失敗は偽。Y は X を待たずに `ReleaseFailed` で終わり、名前 Y は隔離。後の P の `Remove` は解放の失敗が真 |
| `abandon_inside_notice` | Remove(P) の後、D の `PreUnloading` の通知の受け手の中で D を Abandon | 外から呼んだ時と同じ決着になる |

**誤った実装の patch**（file は判定 C の担当が言明から書く）

| # | 言明 | AC | 名指し |
|---|---|---|---|
| P0 | `Abandon` が何も書かずに戻る | AC-3〜5 | `abandon-hazard` の「止まる」8 件、`abandon-case` の `no_op` 以外の 17 件、`abandon-never:poison` |
| P1 | 子からの伝播をしない | AC-3 | `abandon-hazard:preunload_awaits_parent_removal` |
| P2 | 閉鎖の仲間からの伝播をしない | AC-3 | `abandon-hazard:preunload_awaits_sibling_removal` |
| P3 | 名前を塞がない | AC-3 | `abandon-never:poison` |
| P4 | `Remove` が閉じた後に付いた印を見ずに、待ち手を足す（A5 の後半） | AC-5 | `abandon-case:later_closed_ancestor` |
| P5 | 見限った個体を、走っている段を待たずに終わらせる | AC-3 | `abandon-late:poison` |
| P6 | 見限った名前を、個体が終わった後も塞いだままにする | AC-5 | `abandon-case:hung_preload` |
| P7 | 仲間からの伝播で、閉鎖の根を除かない | AC-5 | `abandon-case:root_does_not_reach_children` |
| P8 | 伝播を、見限りを書いた時だけに行い、後で閉じた時に行わない | AC-5 | `abandon-case:later_closed_ancestor` |
| P9 | 枠を取っていない次の世代を失敗にせず待たせる | AC-5 | `abandon-case:next_generation_fails` |
| P10 | 枠を取っていない個体の失敗を、列の前後を見ずに名前だけで決める | AC-5 | `abandon-case:earlier_generation_keeps_going` |
| P11 | 閉鎖の根が違う、閉じた個体へも伝える | AC-5 | `abandon-case:separate_closures` |
| P12 | 伝播で印が付いた個体の名前だけを、終わった後も塞ぐ | AC-5 | `abandon-case:ancestor_waiter` |
| P13 | 終わった個体への `Remove` に見限りを返す | AC-5 | `abandon-case:hung_preload` |
| P14 | pump の実行中の `Abandon` を捨てる | AC-5 | `abandon-case:abandon_inside_notice` |
| P15 | 見限りの結果の解放の失敗を、常に偽にする | AC-5 | `abandon-case:known_release_failure` |
| P16 | 見限りの結果の解放の失敗を、終わった子孫だけから数える | AC-5 | `abandon-case:failed_middle_not_ended` |

- 差し戻し中の起点: .NET は `--only` で触った id。Unity は `-Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'`。
- 判定必須テスト: .NET の引数なしの run 1 回（AC-2〜AC-5、AC-10）、最終の head で `--group k2a-wide` 1 回（AC-11。分けて流してよい）、 base の run 1 回（AC-2 の比較）。Unity は `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'` 1 回（中核が Unity の C# で compile でき、K1b の比較が動く事）。
- 全回帰ゲートの適用除外: なし。実行条件: `-WithGraphics` を付けて最終の head で 1 回。
- 操作・実行時・目視条件の検証経路: なし。未知の操作経路: なし。人間の判断が必要な条件: なし。高コスト証拠: なし。
- 判定 C の照合 script の方式: なし（program の出力の行と終了コードを読む）。
- 機械検査: `docs-audit`、`contract-audit`。
- 独立レビュー・証拠の監査: 省略（`risk: normal`）。

### 5.1 A2 の独立レビューと A3 の採否

入力版: base `8faa0630`、HANDOFF copy の sha256 `9a03654eefaf479c7281154e835ac9f23b1efa40857a305f138925e59c652687`。担当は 3 件とも、主担当と同じ系列の別の subagent（独立性制約あり）。互いの指摘は見せていない。3 件とも読むだけで、実行していない。

| レビュー | 結果と採否 |
|---|---|
| アーキテクチャゲート | 伝播の漏れは無し。阻害 2 件を採用: 列の後ろの個体の見限りで前の個体が失敗する（A6 を 2 つの問いに分けた）、印の付けすぎを見る検査が無い（S26、P11）。提案は、`OnStabled` の除外の明記、効果の順、判定を `KernelGuards.cs` に置く、Δ を採らない時の流し直しを採用 |
| 反例の点検 | 阻害 6 件を全部採用: 静止の時の合否の定義、到達の目標、受理の過不足（S27、P12）、印の過不足（S26）、結果の値の取り違え（P13）、AC-1 の CI の範囲。提案は、hook の待ちの解き方、解放の失敗の欄、戻り値、port の中からの呼び出し（A8、P14）、AC-7 の範囲を採用 |
| 目的レビュー（目的と利用者の原文だけ。sha256 `98358ddfe8c442f576571255b358c0f579a8e916f7d1a60e05144403a9cb1112`） | 保証すべき物は §2.3 と一致。書かれた事が呼び手に分かる戻り値と、同期に塞ぐ hook を対象外と書く事を採用。目的・利用者の文言は変えていないので、やり直しは無い |

- K2c への入力として program へ送った物: 受理の拒否に理由が無く、見限り（後で空く）と隔離（空かない）を呼び手が区別できない。見限りの `Remove` を成功に写さない。見限りが無い時の走査の費用。止まっている個体を値で読む口。
- レビューの後に主担当が変えた物: 検査の対象を CI に収まる組へ絞った。P11 の名指しを、対象から外れた `siblings` から新しい `separate_closures` へ移した。AC-2 の比較に `hazard:` を足した。停止規則に runner の揺れの切り分けを足した。
- A3 で直した所は、指摘への局所の対応で、分割・責務・問いの向きを変えていない。再レビューは外部計画レビューに含める。
- **外部計画レビュー 1 巡目**（PR #321 のコメント 7930435601。対象 `f88d9d94`）: 指摘は全部採用した。
  - P1（祖先の scope が先に返る）: code と固定例で確かめた。目的の文・D1・A7 を「今の待ちを飛ばさない」に限定し、固定例を足した。子の後始末の hook が祖先の scope を使えるべきかは、今の guard の問いなので、K2c の配線前の契約の判断へ送った。`OnStabled` の順の固定例も足した。
  - P2（分かっている解放の失敗が偽になる）: `Remove` に既知の真を残す案を採った。要求の側も同じ考えで、自分の失敗だけを載せる。P15 を足した。
  - A3 の範囲: D3 に代価を書き、`mate_settles_early` を足した。
  - 目的の文を変えたので、目的レビューをやり直した（未関与の別 subagent。同じ系列。2 欄の原文だけ。sha256 `f1800113b6691cfefacef8e63eaade7d487cf77a9882df1998865c33e91449d1`）。1 点を除き §2.3 と一致。採らない 1 点: 「影響は対象の Scene の待ち手に限り、祖先の待ち手には祖先ごとに手段を使う」。祖先の待ち手も同じ hook で止まっており、伝播は待ち手を決着させるだけで片付けの待ちを飛ばさない。祖先ごとに呼ばせると、呼び手が閉鎖の形を知る必要が出る。
  - 影響する A2 の観点の再レビュー: しない。規則の変更は結果の 1 欄の値だけで、伝播・名前・責務・分割は変えていない。外部計画レビューの 2 巡目が差分を読む。
- **一次レビュー**（コメント 7931106067。対象 `2545a24f`。#315 で見限りの案を出した側。凍結へ進めてよいという立場）:
  - 1（Δ1 への依存）: 採用。3 つの主張を試作で確かめ、全部そのとおりだった。§2.0 に前提を書き、`abandon-today-*` を足した。固定例は、赤のまま置くと run 全体が失敗するので、今の振る舞いを期待に書いた記録にした。
  - 2（「5 つとも採る」の推奨）: 推奨の取り下げは採用し、Δ ごとに K2b の差で決める文に直した。Δ1・Δ7 の行の書き直しを K2b と並べて先に行う案は採らず、K2b で頼る利用者が見つかった Δ について、戻すと決める前に行う事にした。利用者が居なければ「戻せるか」は決定を変えず、書き直した行は消えるだけだからである。
  - 3（広い組を合格の根拠に入れる）: 採用。群 `k2a-wide` と AC-11 を足し、終わらない形には予算を下げた版を置いた。要求の子が 2 つの `grid_fan_dem_dem_r2` は CI に入れた。兄弟の形は、前の版でも `poison`・`mixed_inc_req`・`grid_fan_req_dem_r2` が合格の根拠に入っており、抜けていたのは両方とも要求の子の形と、逐次の子を含む fan である。
- **外部計画レビュー 2 巡目**（コメント 7931369750。対象 `2545a24f`）: 1 巡目の 3 件は解消、修正差分に計画を止める指摘は無し。残りの指摘も全部採用した。
  - 解放の失敗の数え方を、部分木に確定した失敗が居るか、に決めた。`failed_middle_not_ended` と P16 を足した。
  - 見限り 2 回の固定例 `two_hung_siblings` を足し、伝播で印の付いた個体への `Abandon` は `false` と決めた。伝播の呼び出しの箇所を §3 で書き直した。
- **外部計画レビュー 3 巡目**（コメント 7931749918。対象 `c239f09e`。2 巡目の後の変更を含めて読んだ）: 前の指摘は解消、設計の阻害は無し。文言の 2 点を採用した。AC-3 が `k2a-wide` まで要求して AC-8 と矛盾していたので、CI の群に限った（判定必須テストにも AC-11 の run を書いた）。`mate_settles_early` の入力列を、同じ閉鎖になる順で明記した。規則・期待・予算は変えていない。
- A3 統合担当: A1 と同じ主担当。

## 6. Phase B 実装結果

- 実装: §2.3 の A1〜A8、§5 の検査、CI の matrix の群 `k2a`、検査の README。implementation head は §0。以下の run は、B の手元の確認で、判定の証拠ではない。
- **赤の記録**（§4 の 1）: 検査を足し、`Abandon` を「何もせず `false` を返す」で置いた中核では、群 `k2a` の 58 件と `abandon-today-*` の 16 件の、合わせて 74 件が全部 `FAIL` になった。
- **引数なしの run に在る 266 件**（検査を直した後の、implementation head と同じ code。群ごとに 3 つの process で並行）: `k1a` 96、`k1b` 112、`k2a` 58 が全部 `PASS`。`FAIL`・`INCOMPLETE` は 0。所要は 3 本並行で 862・903・845 秒。
- **base との比較**（AC-2）: base の検査は 192 件（`k1a` 96、`k1b` 96）で、全部 `PASS`。head に全部在る。`explore:`・`explore-today:`・`hazard:` の 129 件は `states`・`transitions`・`c1`・`quiescent`・`prunes` が全部同じ。
- **Unity の限定 run**（§5 の filter、`-WithGraphics` なし。`d754df7f` の code。その後に変えたのは `tools/` の検査だけなので、流し直していない）: 1,230 件が全部 `PASS`、compile error 0、step は `passed`・終了コード 0、自然終了。
- **途中で見つけて直した退行**: 写し（`KernelSnapshot`）に印を `abandoned=0/1` で足すと、見限りの無い状態の文字列も変わり、生成した台本が記録している状態の hash と合わず、`gen-sync` と `gen-reach` が `FAIL` になった。印の付いた個体にだけ出す形に直した。台本の作り直しは、AC-1 の外の file を変え、I2 にも反するので採らなかった。
- **外部実装レビュー**（[コメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/321#issuecomment-7935800533)、読んだ head `5e6827cf`）: 中核に A1〜A8 の違反は無し。検査側の 2 件を採用し、owner の了承で発見 C の前に直した。中核の code は変えていない。
  - 1（見限った歩の中で終わる個体の印の漏れを、S26 が見逃す）: 採用。`OnEnded` で、直接見限った個体に印が無い事（S26）と、印の付いた個体に未決着の待ち手が残る事（S25）を違反にした。通知の中で断られた呼び出しは除く（中核では既に終わっている事が在る）。
  - 2（通知の中の `Abandon` の戻り値を、どの検査も見ていない）: 採用。`abandon_inside_notice` で見る（§2.4 の決定記録）。
  - 誤りを写しに入れた確認: 枠待ちの個体の印と早期決着を省く誤りと、印だけを付けて決着を残す誤りは、直す前の検査では `earlier_generation_keeps_going` だけが赤で `abandon-late:poison` は `PASS`、直した後は両方が赤。通知の中でだけ `false` を返す誤りは、直す前は契約の例 18 件が全部 `PASS`、直した後は `abandon_inside_notice` が赤。
- **誤りの確認**: §5 の P0〜P16 を手元の写しに入れ、名指しの検査が全部 `FAIL`、終了コードが 0 でない事を見た。P0 は、戻り値だけを正しく返す形でも赤になる。写しの直しと検査の直しの後の code で、全部を流し直した結果である。
- 機械検査: `docs-audit` は違反なし（既存の種類の警告 6 件）、`contract-audit` は errors 0・warnings 0。
- HANDOFF との差:
  - §4 の試作の「base に在る 189 件（`k1b` 93）」は、実数では 192 件（`k1b` 96）である。差の 3 件は `gen-sync`・`gen-reach`・`row-delta1c` の数と一致する。`gen-sync` は exe の置き場所から repo の root を探すので、**repo の外に置いた build では例外で落ち、その後の検査も流れない**。base の run も、repo の中に置いた build で流す。
  - §3 の行数の予想を超えた file: `SceneKernel.cs` 1,279（予想 1,250）、`KernelNameSlots.cs` 160（135）、`KernelRequests.cs` 286（266）、`KernelAbandonCases.cs` 374（260）、`KernelInvariants.cs` 670（600）、`FakeKernelPort.cs` 1,076（1,015）、`KernelScenarios.cs` 344（310）、`Program.cs` 435（390）。責務の置き場所は §3 のとおりで、中核の側の超過は主に説明文である。
- 未実行・未確認: `--group k2a-wide`（AC-11。判定 C が流す）、implementation head の CI、全回帰ゲート。直す前の head `5e6827cf` の CI は全部成功し、`k2a` は 20 分 2 秒、`k1b` は 22 分 41 秒だった（AC-8 の job の上限は 30 分）。
- 後続への入力（K2a の条件ではない）: 凍結の後に、見限りが届かない `AwaitAncestorsReady` の待ちと、終了した世代の走査・`PumpStepLimit` の負荷の指摘が届いた（[PR のコメント](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/321#issuecomment-7932242972)、[PR #323](https://github.com/TetsujiAoyagi/SampleGameForOneStarMakerFramework/pull/323) の program の追記）。PR #323 は文書と XML コメントだけの変更で、K2a の凍結条件・規則・検査を変えない事と、この branch と衝突しない事を B が確かめた（head `6e07f5c7`）。足されるのは K2b・K2c の入力である。差し戻しを求めない物なので、ここでは何も変えていない。
- implementation head commit: §0 の欄。

## 7. Phase C

### 7.1 発見 C（2026-12-22）

- 種別: 発見。GO / NO-GO は判定していない
- 対象: `8faa0630..fae2b00d` の完全な差分。外部実装レビューの後の直し（`5e6827cf..fae2b00d`）も別に読んだ。引き継いだ commit は `df2437e3`（HEAD・PR の状態ブロックと一致、作業ツリーは clean、implementation head からの差分はこの文書だけ）
- 使用した evidence bundle: 未生成（固定した commit を直接読んだ）
- **現在の問いを阻害する指摘: なし**
- 構造適合: §3 の責務マップのとおり。計画外の責務・依存・公開面・asmdef の変更は無い。伝播の判定は `KernelGuards.cs`、名前の 2 つの問いは `KernelNameSlots.cs`、印と決着は `SceneKernel.cs` に在る。行数の警報は `SceneKernel.cs`（1,196 → 1,279、約 7%。§3 の見込みは 5% 未満）、`KernelInvariants.cs`（670）、`FakeKernelPort.cs`（1,076）で、どれも `非分割妥当`: 足した物は既存の責務と変わる理由が同じである。50% 以上増えた既存の file は無い
- 規則の読み: A1〜A8 に反する経路は見つからなかった。待ちの条件（`CanRetire`・`MayLeaveUpperStages`・`MatesReleased`・`AllChildrenEnded`・列の順番）の各々について、待つ相手が見限られた時に待つ側へ印が届く事を辿った。AC-7 の 3 点（閉じる規則は `ClosingReason` の 2 つ、出口を始めるのは `StepDown` だけ、`Complete`・`Step`・`StepDown` と入る・出る guard は `Abandoned` を読まない）も、code はそのとおりである。正式な照合は判定 C が行う
- 直しの読み（`5e6827cf..fae2b00d`）: 新しい誤りは見つからなかった。断られた呼び出しの除外（`AbandonDeclinedInCallback`）は個体の終わりの時だけに効き、終わっていない個体の印の漏れは歩の後の S26 が除外なしで見る
- §5 の表と検査の code: 契約の例 18 件の入力列と期待、探索の対象の id（`k2a` の late 14・never 11・hazard 15、`k2a-wide` の 33）、下げた予算、静止の時の合否、到達の目標、今の契約の組の 16 件に、食い違いは無い。正式な照合（AC-9）は判定 C が行う

**誤った実装の patch の言明の読み**（code だけで読んだ。patch は当てていない。どれも、名指しの検査が赤になる経路が在る）

| # | 赤になる経路 |
|---|---|
| P0 | 見限りを呼んだ歩の後の `CheckState` が、呼んだのに印の無い個体を S26 にする。17 件の例と探索の全部が、終わっていない個体への `Abandon` を含む |
| P1 | D を見限った歩の後、閉じた P（子が見限られた）に印が無く S26 |
| P2 | P の Remove で X・Y が同じ閉鎖になり、X を見限った歩の後、枠を持つ Y に印が無く S26 |
| P3 | P か必須の子を見限った後の 2 回目の `Add(P)` を受理し、`CheckJoin` の「拒否するはずの要求を受理した」 |
| P4 | Remove(P) の閉じの中で P に印が付いた後、待ち手が残って S25 |
| P5 | 走っている段と出口の要る段を残して終わり、S21（段の始め方によっては R4） |
| P6 | 終わった後の `Add(A)` を拒否し S27。例の「受理」の期待も外れる |
| P7 | 閉鎖の根 P を見限った歩で、枠を持つ C に根拠の無い印が付き S26 |
| P8 | Remove(P) で閉じた P に印が付かず S26 |
| P9 | 2 世代目が閉じずに待ち、「2 世代目は失敗で終わる」の期待が外れる |
| P10 | L の 2 世代目を見限った歩の pump で、列の前の 1 世代目が失敗で閉じ、「1 世代目は閉じない」の期待が外れる |
| P11 | 閉鎖の根が自分である Y に根拠の無い印が付き S26（N1 を読む） |
| P12 | P が終わった後の `Add(P)` を拒否し S27 |
| P13 | 終わった 1 世代目への Remove が見限りで決着し S11 |
| P14 | 通知の中の呼び出しが消え、歩の後の S26 |
| P15 | X の隔離を受けた後の P の結果が偽で S15 |
| P16 | X が終わっていないので数えられず、P・X の結果が偽で S15 |

**findings ledger**（全部、阻害でない。担当は発見 C、unique、修正なし）

| # | severity / category | bucket | 内容と根拠 |
|---|---|---|---|
| N1 | low / semantic | 判定 C への注意。code の変更は要らない | patch の書き方で、言明を満たさない物ができる。**P11**: `separate_closures` の Y は自分が閉鎖の根なので、`KernelGuards.cs:265` の `ClosureRoot` の比較を外すだけでは `:258` の根の除外で止まり、Y に印は付かない。言明（閉鎖の根が違う、閉じた個体へも伝える）を満たすには、Y のような根にも届かせる。**P6・P12**: `KernelInstance.Canonicalize` の `Abandoned = false` を消すだけでは、個体は枠の列から外れているので（`KernelNameSlots.Leave`）名前は塞がらない。終わった後も塞ぐ状態を別に持たせる。言明と名指しは変えない |
| N2 | low / obvious | 文書の対応だけ | §5 の patch の表は P1・P2 の AC を AC-3 と書くが、名指しの `abandon-hazard` を条件に持つのは AC-4 である。patch の合否は AC-6 が名指しで決めるので、合否は変わらない |

- 後続スライスへ移送する指摘: 新しい物は無し（§6 の「後続への入力」のまま）
- 流したコマンド:
  - `git diff --name-only 8faa0630 fae2b00d`: 18 file で、AC-1 (1) の範囲だけ。AC-1 (2) の検索（`git grep` を `fae2b00d` に、同じ除外で）は 0 件
  - `pwsh tools/contract-audit.ps1`: errors 0・warnings 0。`pwsh tools/docs-audit.ps1`: errors 0・warnings 6（既存の種類）。この記録を書いた後は、この文書の §7・§8 が埋まった事の同じ種類の警告が 1 件増えて 7
  - .NET の限定 run（repo の中の一時 build。終わりに消した）: `--only` で `abandon-case` 18 件、`abandon-hazard:preunload_awaits_parent_removal`・`abandon-hazard:preunload_awaits_sibling_removal`、`abandon-late:poison`、`abandon-never:poison`、`abandon-today-case:stabled_exit_starts_early`。23 件が全部 `PASS`、終了コード 0、16.5 秒。選んだ理由: patch の名指しの検査が、今の head で通り、到達の目標に届いている事を見るため
  - `--list`: `k1a` 96、`k1b` 112、`k2a` 58、`k2a-wide` 33。前の 3 つの和は引数なしの 266 件と一致し、重なりは無い
- 重い検証の限定実行: なし。Unity は流していない
- 未確認事項: 引数なしの run と `k2a-wide` の残り、base との数の比較（AC-2）、patch の実際の赤（AC-6）、Unity での compile と比較の test、記録の時点で head の CI の `k1a`・`k1b`・`k2a`・`harness-tests` は未完了。検査の外に残る物（2 回以上の見限りや再入と、見限りの総当たりの組み合わせ）は §5 と README のとおりで、契約の例の範囲だけが見ている
- 担当・モデル: 発見 C の新しい subagent（Claude Opus 5.6）。実装には関与していない。独立性制約あり: 進行役と同じ系列のモデルで、共通の盲点がありうる。§5.1・§6 と PR の外部レビューの記録を読んだ上でのレビューで、blind ではない

### 7.2 判定 C（2026-12-22）

- **判定: GO。** AC-1〜AC-11 を全部満たす。現在の問いを阻害する指摘は無い
- 対象 head: `754e5ded`（引き継いだ commit。HEAD・PR の状態ブロックと一致、作業ツリーは clean。implementation head `fae2b00d` からの差分はこの文書だけ）。base は `8faa0630`
- 証拠は全部この担当が取った。§6・§7.1 の run は数えていない。保存の状態は §0

| AC | 結果 | 根拠 |
|---|---|---|
| AC-1 | 満たす | (1) `git diff --name-only 8faa0630 fae2b00d` の 18 file は範囲の中だけ。CI の差分は群 `k2a` の項と直前の comment だけ。(2) 凍結した `rg` は 0 件 |
| AC-2 | 満たす | base の 192 件が全部 head に在って `PASS`。`explore:`・`explore-today:`・`hazard:` の 129 件は 5 つの数が全部同じ（違い 0） |
| AC-3 | 満たす | `abandon-late` 14 件、`abandon-never` 11 件が `PASS` |
| AC-4 | 満たす | `abandon-hazard` 15 件が `PASS` |
| AC-5 | 満たす | `abandon-case` 18 件が、両方の向きの中核で `PASS` |
| AC-6 | 満たす | 下の表。P0〜P16 の全部で、名指しの検査が全部 `FAIL`、終了コード 1 |
| AC-7 | 満たす | code を読んだ。(1) 閉じる規則は `ClosingReason` の 2 つのまま（見限りは 2 つ目の問いの中身に入る）。(2) 出口を始めるのは `StepDown` だけで、そこへ入るのは `Step` の下りの枝だけ。(3) `Complete`（と `ApplyCompletion`）・`Step`・`StepDown` と、入る・出る guard は `Abandoned` を読まない。`KernelGuards.cs` で読むのは伝播の `AbandonmentReaches` だけで、呼び手は `PropagateAbandonment` だけ |
| AC-8 | 満たす | `df2437e3` の CI（Offline checks の run 50966962796。code は implementation head と同じ）で `k1a` 96 件・`k1b` 112 件・`k2a` 58 件が成功。`--list` の 3 群の和は引数なしの 266 件と一致し、重なり 0、CI の log の id とも一致。`k2a-wide` の 33 件はどちらにも入らない |
| AC-9 | 満たす | §5 の表と code を 1 件ずつ照合した。対象の id（late 14・never 11・hazard 15、wide は late 15・never 18、今の契約の組 16）、下げた予算 3 つ、見限り 1 回と戻らない段 1 回、静止の時の合否、到達の目標、契約の例 18 件と今の契約の例の入力列・期待が一致する |
| AC-10 | 満たす | `abandon-today-hazard` 15 件（見限り無しで 11 本が止まり、4 本が流れる）と `abandon-today-case` 1 件が `PASS` |
| AC-11 | 満たす | `--group k2a-wide` の 33 件が全部 `PASS`、`INCOMPLETE` 0 |

**誤った実装の patch**（§5 の言明から書き、1 つずつ head に当てた。扱いは全部 `新規`、run を取った head は `754e5ded`。名指しは §5 の表のとおり）

| patch | AC | 名指しの検査 | 終了コード | 最初の違反 |
|---|---|---|---|---|
| P0 | AC-3〜5 | 名指しの 26 件が全部 `FAIL` | 1 | `Abandon` の戻り値が期待と違う（25 件は `false` が返る事。`abandon_inside_notice` は S26） |
| P1 | AC-3 | `FAIL` | 1 | S26 P#0 に印が無い |
| P2 | AC-3 | `FAIL` | 1 | S26 Y#0 に印が無い |
| P3 | AC-3 | `FAIL` | 1 | 拒否するはずの要求を受理した（P#1） |
| P4 | AC-5 | `FAIL` | 1 | S25 P#0 に未決着の待ち手 |
| P5 | AC-3 | `FAIL` | 1 | S21 出口の要る段を残して終わった |
| P6 | AC-5 | `FAIL` | 1 | S27 `Add(A)` を拒否 |
| P7 | AC-5 | `FAIL` | 1 | S26 C#0 に根拠の無い印 |
| P8 | AC-5 | `FAIL` | 1 | S26 P#0 に印が無い |
| P9 | AC-5 | `FAIL` | 1 | 期待「2 世代目は失敗で終わる」 |
| P10 | AC-5 | `FAIL` | 1 | 期待「L の 1 世代目は閉じない」 |
| P11 | AC-5 | `FAIL` | 1 | S26 Y#0 に根拠の無い印 |
| P12 | AC-5 | `FAIL` | 1 | S27 `Add(P)` を拒否 |
| P13 | AC-5 | `FAIL` | 1 | S11 終わった A#0 の `Remove` が見限りで決着 |
| P14 | AC-5 | `FAIL` | 1 | S26 D#0 に印が無い |
| P15 | AC-5 | `FAIL` | 1 | S15 P#0 の解放の失敗 |
| P16 | AC-5 | `FAIL` | 1 | S15 P#0 の解放の失敗 |

- P0 は、戻り値だけで赤になるのを避けるため、書かずに `true` を返す形も足して流した。26 件が全部 S26 で `FAIL`、終了コード 1
- §7.1 の N1 の 2 点は満たした。P11 は、自分が閉鎖の根である Y にも届く形にした。P6・P12 は、個体が終わった後も名前を塞ぐ状態を枠の側に持たせた

**流したコマンドと件数**

- .NET の引数なしの run は、`--group k1a`・`k1b`・`k2a` の 3 つの process に分けて 1 回流した: `PASS` 266、`FAIL` 0、`INCOMPLETE` 0。**分けても合否が変わらない根拠:** `--group` は流す id を選ぶだけで、3 群の和は引数なしの `--list` と一致し重ならない。検査は中核と port を毎回新しく作り、検査の間で渡る物は `explore-today` から `gen-sync` への探索の結果だけで、両方とも群 `k1b` に在る。AC-8 の CI も同じ分け方である
- base の run（同じく 2 群）: `PASS` 192、ほかは 0
- `--group k2a-wide` は `--only` で 1 件ずつ 33 の process に分けて 1 回
- Unity: `pwsh tools/run-tests.ps1 -Filter 'OneStarMaker.Tests.SceneSystem.KernelComparison'` を見張り（`watch-unity-run.ps1`）から 1 回。step は `status=passed`・`exitCode=0`、`failure` なし、compile error 0。XML は root `Passed`、total 1,230・passed 1,230・failed 0・skipped 0・inconclusive 0（`KernelComparisonTests` 608、`KernelComparisonSelfTests` 622）。Unity は自然終了（止めていない）
- `pwsh tools/contract-audit.ps1`: errors 0・warnings 0。`pwsh tools/docs-audit.ps1`: errors 0・warnings 7（既存の種類）
- 所要: Unity の process 98 秒。.NET は、5 process までの並行で合計約 61 分（`k1a` 1,292 秒、`k1b` 1,443 秒、`k2a` 1,329 秒、base は 1,331 秒と 1,216 秒、`k2a-wide` は最長の 1 件が 1,060 秒）。CI の job は `k1a` 13 分 49 秒、`k1b` 12 分 16 秒、`k2a` 15 分 10 秒（上限 30 分）
- 担当・モデル: 判定 C の新しい subagent（Claude Opus 5.6）。実行と判断を兼ねた。実装にも発見 C にも関与していない。独立性制約あり: 進行役・B・発見 C と同じ系列のモデルで、共通の盲点がありうる。§6・§7.1 を読んだ上での判定で、blind ではない
- 未確認事項: 全 EditMode の回帰（全回帰ゲート）。この記録 commit と最終の head の CI。`develop` の今の先頭と合わせた形は、この担当は流していない（§0 の「base の進み」）。検査の外に残る物は §5 のとおり（2 回以上の見限りや再入と、見限りの総当たりの組み合わせなど）
- 後続への入力: 新しい物は無い（§6 の「後続への入力」のまま）

### 7.3 全回帰ゲート

- 状態: **通過**（`865e950a71c95e2d4abfe035b5ed1bb0d91569dc`）。自然終了ではなく、既知の終了 stall で止めた run を、flow.md の全回帰ゲートに限る例外で通過と読んだ
- 流した head: `865e950a`（最終の head。起動の前に HEAD と一致、作業ツリーは clean、全 checkout の `Unity.exe` は 0、PR に判定 C の後の新しい comment・review は無し）。implementation head `fae2b00d` からの差分はこの文書だけ
- コマンド: `pwsh -NoProfile -File tools/Harness/watch-unity-run.ps1 -WithGraphics -OutputRoot <空の directory>`（`run-tests.ps1 -WithGraphics` を空 filter で起動）。sandbox の外で 1 回だけ。流し直しも分割もしていない
- step: `status=passed`、`exitCode=0`、`failure` なし、filter は空、`withGraphics=true`、compile error 0。Unity 6000.6.9f1
- XML: root `Passed`、total 5,823・passed 5,765・failed 0・skipped 58・inconclusive 0。skipped は全部 `[Explicit]`（XML の label で確かめた）
- 終わり方: XML の完成（15:07:17）の後、log に `Exiting with code 0 (Ok)` を書いてから Unity の終了だけが進まなかった。見張りが 120 秒待ち、CPU 時間の増加（30 秒で約 29.8 秒、thread 1）と identity を確かめて、自分の run の Unity だけを 15:09:47 に `Terminate` で止めた
- 例外の条件の照合: 症状が既知の終了 stall と一致、停止は XML の完成の後、止めたのは自分の run の Unity だけ、`step.json` は今回の invocation の物、見張りは exit 0 で `stopConfirmed`・`runnerExitedAfterStop` とも真、`stall-note.json` と見張りの summary は同じ証拠に在る。step の exit 0 は自然終了を示さない。stall の原因は調べていない
- 受容した失敗: なし（failed 0）
- 所要: runner 3,273 秒（約 54 分 33 秒）。XML の test の時間は 3,049 秒。順番待ちは 0.5 秒
- 証拠: XML・`unity.log`・`step.json`・`run-slot.json`・見張りの summary・`stall-note.json` をローカル固定した（未昇格）。保存の状態は §0
- run の後の作業ツリー: 追跡 file の変更なし
- 担当・モデル: 全回帰ゲートの新しい subagent（Claude Opus 5.6）。実装には関与していない。進行役・B・判定 C と同じ系列のモデル
- 未確認事項: この記録 commit と最終の head の CI。`develop` の今の先頭と合わせた形の全回帰

## 8. Phase C'

省略（`risk: normal`）

## 9. Phase D

未着手
