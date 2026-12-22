# K2b: 既定の中核を SceneDirector の後ろへ仮に繋ぎ、契約の変更（Δ）の採否の材料を取る（research spike）

## 0. メタデータ

- type: `research`（スパイク。工程は `flow.md` の「スパイク・`research`」の行: 計画の凍結 → 実行 → 記録が生の証拠と合うかの確認 1 回 → owner。判定 C・C'・全回帰ゲートは対象外）
- status: `D`。`B` と記録の確認（W4）の後、owner が 2026-12-23 に判断した（Q1 は `未判定`、終え方は `部分`。Δ ごとの決定は §6.3、経緯は §9）。計画は A3 凍結版の revision 1 のままで、§1〜§5 は実行の後に変えていない
- branch: `claude/scene-kernel-k2b`（この文書と結果の記録だけ。PR の base は `develop`）。実験の code は別の branch `claude/scene-kernel-k2b-wiring` に置き、**マージしない**（D1）
- implementation base commit: `4789aefe`（2026-12-22 の `origin/develop`。PR #319・#321 のマージの後）。code の事実と行番号はこの commit の値
- implementation head commit: `6be7b089`（実験の branch `claude/scene-kernel-k2b-wiring`。配線の凍結 head と記録の head は同じ。この文書の branch の祖先ではない。base からの差は §3 と §6.0 の範囲）
- A3 凍結記録: 承認者 owner（root）、2026-12-22、対象 revision 1（この commit）。根拠: 主担当の会話で owner が「新しく来たコメントを確認し、その対応が終わったら凍結」と指示した
- risk: `normal`。理由: 製品へ code を入れない。誤りが残った時の害は「誤った材料で Δ の採否を決める」事なので、答えの写し（§2.4）を run の前に固定し、記録の確認を 1 回置く。製品へ配線する K2c は `high`
- workflow task: `scene-kernel-k2b`（`start` 済み）
- owner: root（依頼者）
- created: 2026-12-22
- expires: 2027-02-28、または置き換える revision。期限時は owner が更新・廃止を判断する
- harvest to: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-5（結果、Δ ごとの材料、K2c への入力）。取り込んだ後に本書を削除する。`unity/Assets/Docs/Architecture/` は変えない（製品の契約を変えないため）
- Phase A snapshot の取得案内・状態: 不要（Git の外の補助 file・期待値 file・照合 script を使わない）
- Phase B result snapshot の取得案内・状態: 不要（結果は §6、code は push 済みの実験の branch の SHA で固定）
- evidence bundle の取得案内・状態: 確認済み（ローカル固定のままで、昇格はしていない）。W4 と Phase D の 2 つの別の文脈が、取得案内の reference と hash で取得し、中身を閲覧した。取得案内は main の checkout の git 管理外の `artifacts/scene-kernel-k2b/` に置いた
- C' blind bundle の取得案内・状態: 対象外
- 引継ぎ票:
  - 次の Phase・役割: Phase D の残り（マージと後始末）。owner のマージの指示を待つ
  - 次の作業: 結果・owner の決定・次の作業は、次の commit で program §9 の「K2b の結果と、その後の進め方」へ移し、本書を削除する。この PR のマージは owner の指示を待つ。マージの後に、担当が `workflow-task.ps1 end` と worktree の後始末を行う。次の作業（中核の直し。その後に `未確認` の test の追加測定）は、program §9 を入力に別の branch で始める
  - 読む範囲: §6.2 の Q1、§6.3 の「owner の決定」、§7 の「owner の判断の後に直した所」、§9
  - 必要な権限: この文書と program の編集、`gh`
  - 停止規則: owner の指示なしにマージしない
  - 引き渡さないもの: 実験の branch の code を製品の実装として扱わない

## 1. 目的と対象外

- 目的: 新しい Scene の寿命の中核を製品へ入れてよいか、入れるなら今の契約のどこを変える事になるかを、owner が契約の変更ごとに決められるように、実際の Unity の上で、既存の test と利用者の操作の結果がどう変わるかの証拠を出す。
- 利用者: なし（製品の振る舞いは変わらない。結果を読むのは、採否を決める owner と、後で製品へ配線する framework の実装者）
- 対象外: 製品への配線と旧い寿命の code の削除（K2c）。Δ の採否そのもの（owner）。中核の規則の変更（要ると分かったら記録して止める。D3）。`KernelContractVariant` の写し損ね（program §9 の K1b の結果の 4）の修正。既存の test の書き直し。公開 API・asmdef・`SceneState` の変更。見限りの公開面。解放の失敗からの回復（K3・K4）。Player・実機の性能の合否。
- 現況: 中核（`Kernel/`、全部 `internal`）は製品から呼ばれない。K1b は、偽の I/O の台本 607 本で、中核と今の `SceneDirector` の観測を比べた。比べたのは中核だけの駆動であり、Director の公開面（`SceneRequest`・`SceneRemoval`・通知・旧い入口）、`UICommon`、Streaming、VFX、Update の活性化の gate を中核の上で動かした事は無い。
- 語の範囲（A2 の目的レビューが曖昧と指摘した語。目的の文言は変えていない）:
  - 「今の契約」は `05-scene.md` の文。test が固定しているが文書に無い振る舞いと、製品の利用側の code が頼る振る舞いは、契約と分けて名前つきで書く。
  - 「利用者の操作」は、Game の code が Framework の公開面へ出す操作（§2.3）。遊ぶ人の画面操作ではない。
  - 「実際の Unity」は Editor の EditMode の run（Play に入る test を含む）。Player は確かめない。
  - 「既存の test」は `SceneDirector` を構築する test（§5 の R1〜R3）。
- UC ごとの利用者の入力: なし

## 2. 意思決定と受け入れ境界

### 2.1 このスパイクが答える問い

| # | 問い | 答えの形 |
|---|---|---|
| Q1 | 中核を唯一の寿命判断として、`SceneDirector` の公開面を動かせるか。中核の外に何が残るか | 一組で済む / 名前つきの追加が要る / 済まない / 未判定（§2.4 の (1)） |
| Q2 | 既存の test のうち、どれが、何が原因で、どう変わるか | test ごとの表。原因と意味を別の欄に書く（§2.4 の (2)） |
| Q3 | 利用者の操作（§2.3 の表）で、先に書いた期待を、現行と候補のそれぞれが満たすか | 操作ごとに 4 通り（§2.4 の (3)） |
| Q4 | Unity の上でだけ見える振る舞い（同じ frame の完了、unload の失敗、VfxSystem の回収、閉鎖で残る物）で、保つ保証が破れるか | §2.3 の O7〜O12 の答え（Q3 と同じ表で読む） |
| Q5 | 中核の事実の持ち方で、出入りの繰り返しと子の多い親の撤去の費用はどう増えるか | 数の表。合否なし（§2.3 の O15・O16） |

owner が受け取る物は、**Δ ごとに 1 枚（Δ4 は Δ1 の 1 枚に入れる）、`Δ の外` の規則ごとに 1 枚の材料**である（§2.4 の (4)）。Δ の紙だけを渡すと、`Δ の外` の退行（予想では O9）がどこにも載らない。Q1 が「済まない」なら、Δ の採否の前に program §1 の目的へ戻る（program §9「本配線の判断」）。

### 2.2 決めた事

| # | 決定 | 理由 |
|---|---|---|
| D1 | 実験の code は `claude/scene-kernel-k2b-wiring` に置いて push し、PR にしない。この PR には文書だけを載せ、結果を program へ移してからマージする。実験の branch は K2c の A3 まで残す | 「code は採らない」を branch で分ける。1 つの branch に混ぜると、文書のマージで code が入る |
| D2 | 切替は環境変数 `OSM_SPIKE_KERNEL`（無し = 今のまま、`default` = 既定の中核）で、`SceneDirector` の構築の時に 1 回読む。値が他の文字列なら構築で例外にする。**Δ を外した変種（`today`、1 つずつ外した物）は配線しない**（§2.4 の (4)） | 既存の test の file を変えずに全部を候補で流せる（SS-0 の前例）。綴り違いが「今のまま」に落ちて通ると、偽の一致になる |
| D3 | **中核の file は 1 byte も変えない。** 足りない口（例: 今の個体の状態を値で読む口、受理の拒否の理由）は §2.4 の (1) の行として記録し、`KernelInstance` を読むだけの仮の写しで補う。規則を変えないと繋がらない所が出たら、その場合だけを `写せない` と記録して先へ進む | 測る相手を測りながら変えると、K1a・K2a の検査の結論がどの版の物か分からなくなる |
| D4 | 候補の時、今の寿命の手順へ入ったら「不成立」の印を立てる。§3 の「旧い手順」の入口の全部に見張りを置き、入った名前と回数を file に書く。例外は公開の入口の側で投げる。例外は catch に飲まれうるので、**合否は file の回数で読む** | 旧い手順へ落ちて通る test を「候補で通った」と数えないため |
| D5 | `SceneState` の遷移を起こすのは、候補の時は中核の効果 `StateChanged` だけにする。適用は今と同じ `SceneLifecycleManager.TransitionTo`。`SceneBase.ExecutePreLoad`・`ExecutePreUnLoad`・`ExecuteAfterUnLoad` は自分で遷移するので（`SceneBase.cs:327-364`）、実験の branch に hook だけを呼ぶ口を足す（`_rootObjects.Clear()` と、閉鎖の後の hook の例外を記録しない規則は残す）。**通知は中核の順（遷移の後。`AfterUnloading` も出す）で出し、今の順に並べ替えない。** 今との差は `Δ の外` として数える | 両方が書くと同じ遷移が 2 回起きる。通知を並べ替えると、adapter が差を隠す。遷移が拒まれたら Q1 の行にする |
| D6 | **同期に読める値は中核の今の事実から読み、効果からは写さない。** 個体と要求の参照は、`InstanceCreated`・`RequestAccepted` の効果と API の戻りの早い方で作る。`Status`・`IsClosing`（遅らせた Remove を含む）・`HasReachedReady`・`IsAvailable` は中核の事実を読む。Ready に達した事だけは、終わりで消えるので（`KernelInstance.cs:103-131`）控える。Add の付帯の値（priority・context・progress・ct）は、呼び出しごとの文脈として再入に耐える形で渡す。遅れてよいのは通知と継続だけ | 再入でない `Add` は、効果を全部渡してから戻る（`SceneKernel.cs:117-165`）。再入の時は逆に、事実が先に変わり効果が後で来る。効果から写すと、`Ready` の通知の中の `Remove(x)` の直後に `x.IsClosing` が偽に見える（05 §5.14 に反する） |
| D7 | 段の例外は「個体と段」を key に控え、次の 3 つの規則だけで引く: (a) 個体の失敗は、自分、無ければ失敗で閉じた必須の子孫で最初に失敗した物。(b) 部分木の解放の失敗は、部分木の一覧。(c) 隔離した名前の後の世代は、名前ごとの隔離の例外。控えの有無で段を始めたり止めたりしない | 中核の完了は例外を運ばない。(a) が無いと祖先の `SceneEnd.Failure` が null になり、旧い `AddScene` が失敗を正常として返す（`SceneDirector.Loading.cs:492-501`） |
| D8 | 旧い入口は、外側の code（span・Show・Hide・後処理）を今のまま使い、`Admit` と完了の待ちと Unload の本体だけを中核へ替える。戻り方を決めるのに 2 個体以上か `SceneState` を読む所は `広い写し`（§2.4 の (1)）として名前を残す | 旧い Add の外側は約 370 行在り、書き直すと寿命と関係の無い差が増える。旧い戻り方は祖先の全部の Ready や Active を読む（`SceneDirector.Loading.cs:92-110,379-401`、`SceneDirector.Unloading.cs:94-152`）ので、読んでよい物を 1 個体に絞ると必ず外れる |
| D9 | 見限り後の遷移と Update の gate（O13・O14）は、今の公開の code のままでどこで止まるかを観測するだけにし、直し方は試さない。中核の事実を減らす案（O15）も同じ | 直し方は中核か公開面の変更で、K2c の A1 と、その前の .NET のスライスの問いである |
| D10 | **port の 3 つの method は例外を外へ出さない。** hook の同期の例外は段の結果に変え、見張り・遷移の拒否・adapter の誤りは記録して D4 の印を立てる | 効果の列は全部渡してから消すので（`SceneKernel.cs:862-887`）、途中で投げると次の API が列を最初から渡し直し、hook が 2 回始まる。1 つの誤りが別の退行に見える |
| D11 | **`_currentScenes` は写しとして埋める**（scope を作った時に入れ、枠を返した時に外す。隔離は残す）。adapter はこれを読んで分岐しない。中核に対応する事実が無い読み口（`HasPendingUnload`・`HasUnloadClaim`・`UnloadClaimCount`・`GroupMemberCount`・`InFlightOperationCount`・`TrackedRequestCount`・`LiveGenerationCount`・`LatestGenerationCount`）は、呼ばれた事を記録の file に書く | 空の辞書のままだと、`ContainsScene` を偽と言明する約 90 行と、残数 0 の言明が、撤去が終わっていなくても通る。逆に、`TestableSceneDirector` の通知ごとの検査は全部落ちる（`TestableSceneDirector.cs:117-126`） |
| D12 | 配線の人の解釈で答えが変わる 4 つは、仮の形を先に決める。どれも Q1 の表に書く: (a) 表示の待ち: **Show は旧い入口の外側（D8）が 1 回だけ呼び、PreLoad はその gate を待つだけで Show を呼ばない。** gate は、その Add の呼び出しで作られた個体の全部に掛ける（作られた祖先が先に始まらないように）。呼び手の取消で Show が止まった時は、今と同じく先発の要求の取り下げだけにして gate を成功で開く（合流者の需要が在れば世代は続く）。それ以外の Show の失敗は、gate で待っている段の失敗にする。hook を始めずに終えた PreLoad の出口は空で終える。(b) 取消済みの token の Add: **`RequestAccepted` の効果を受けた所で `Withdraw` を呼ぶ**（再入の `Add` で戻りの方が早ければ、戻った直後）。`Add` の戻りの後では遅い。(c) factory の失敗: PreLoad を失敗で返し、`SceneBase` の無い個体の片付けの段は空で終える。(d) 閉鎖: 中核の `Dispose` の後に、残った `SceneBase` の `Dispose` を adapter が呼ぶ | (a) は、待たせる事が中核の外の `判断` なので Q1 に数える。(b) は、`Add` が戻る前に pump が最後まで進むので、段が全部同期に終わると、戻りの後の取り下げは決着済みで効かず、取消済みの要求が Ready になる。pump は最初に効果を渡すので、受けた所で取り下げれば段は 1 つも始まらない（どちらの順も、中核の source だけの捨ての program で 2026-12-22 に確かめた） |

- スライス分割の判断: 分けない。Q1〜Q4 は同じ配線を要り、配線が成り立たなければどれも答えられない。Q5 と O13・O14 は配線の上に test を数本足すだけで、落ちても他の答えに影響しない。

### 2.3 保つ保証と、利用者の操作の期待（run の前に固定）

**保つ保証。** 契約の変更 Δ とは関係なく、候補でも成り立たなければならない物。破れたら、原因が何でも退行である。契約に文が無い物（独立な枝の I/O が重なる事、同期と非同期の完了で結果の種類が同じ事）はここに入れず、候補だけで崩れたら材料に名前つきで書く。

| # | 保証 | 根拠 |
|---|---|---|
| G1 | Add の結果が Ready なら、その個体は Ready に達した。達しなければ理由つきで決着し、待ったままにならない（hook と I/O が戻る前提） | program C2、05 §5.14「個体の節目と Ready」 |
| G2 | Remove が正常に戻ったら、対象と閉じ始めの時点の部分木の全部が終わり、Scene が持つ資源は返っている | C3・C6、05 §5.14「失敗と撤去」 |
| G3 | 同じ撤去で一緒に外す個体の全部の ViewOut と `OnPreUnLoaded` が済むまで、どの実体の unload も始めない | 05 §5.8・「木を閉じる」 |
| G4 | `OnPreLoaded` を始めた個体には `OnAfterUnLoaded` が、scope を作った個体には `Dispose` が、1 回だけ来る。閉鎖と、その個体の実体の解放の失敗を除く | 05 §5.8「PreLoad で確保したリソースは AfterUnload（または Dispose）で解放する」、§5.14「実体の解放の失敗」。`OnInitialize` と `OnPreUnLoaded` の対は契約に文が無いので保証にせず、O4 で呼ばれなかった hook を並べて書く |
| G5 | 撤去の対象の個体自身の実体と service の object は、部分木の (ii) の相と (iii) の終端待ちが終わって (iv) に入るまで外さない（公開は撤去の開始で終わる。`WaitService` の失敗は破れではない）。**途中の親子の間の順は約束しない**: 同じ組の unload はまとめて始めてまとめて待つので（`SceneDirector.TreeClosure.cs:623-629`）、途中の親が子より先に外れてもよい。解放に失敗した子は、実体が残っていても終端に着いた物と数える（G7） | 05 §5.14「木を閉じる」の順 (ii)〜(iv)、「実体の解放の失敗」 |
| G6 | 同じ名前の個体の実体は同時に 1 つで、次の世代は旧い世代の資源が返った後に始まる | C10、05 §5.14「同じ名前の次の世代」 |
| G7 | 片付けの hook の例外は撤去を止めない。実体の解放の失敗は、名前の隔離・`ReleaseFailed`・Remove の失敗として出る | 05 §5.14「失敗の 3 分類」 |
| G8 | 閉じ始めた親の下に個体を作らない。旧い親を指す `AddChild` は次の世代の親へ届かない | C6・C11 |
| G9 | VFX の持ち主の Scene の実体が外れる前に、VfxSystem がその instance を回収する | `VfxSystem.cs:18,562-576` |
| G10 | (a) 閉鎖で、未決着の要求と Remove は決着し、辞書の外に生きた scope を残さない。(b) その後の `ReleaseAll` で、台帳の Scene は unload 済みになり、資産は解放される。**Unity の実体が消える事は約束しない**（Unity が先に解体した前提で、unload を呼ばない）。(c) その後に戻った hook・I/O は、個体を辞書や台帳へ登録し直さず、決着した結果と状態を変えず、通知を出さない | (a)(c) 05 §5.14「閉鎖」。(b) 05 §5.8、`IAssetManagement.cs:68-73`、`AssetManagement.cs:307-329` |
| G11 | 結果を確定した後に外部の code を呼ぶ。通知・継続からの再入は、確定した結果を変えない | 05 §5.14「個体の節目と Ready」 |

**操作の表。** 期待は契約から書いた物で、現行の観測ではない。各操作を、切替なしと `default` の両方で流す。「予想」は外れてよく、外れたら予想の誤りとして書く。`観測だけ` の行は合否を持たない。

| # | 操作 | 利用者の期待 | 予想（現行 / `default`） |
|---|---|---|---|
| O1 | `NecessaryAlways` の P→N→M を `Add(P)`。M の `OnStabled` が (a) P、(b) N の撤去を待つ。(c) 対: Ready 済みの P の撤去の途中で Active になった `OnDemand` の子が、`OnStabled` で P の撤去を待つ | (a)(b) は**観測だけ**（05 §5.14 が「止まる。待たない」と書いた形。現行の停止は欠陥ではなく、書かれた制限）。(c) は終わる | (a) 停止 / 進む。(b) 停止 / 停止。(c) 終わる / 子は Active にならずに終わる |
| O2 | Ready 済みの親の下で D に `Remove(D)` → 握った物を成功で開ける → 同名で `Add(D)`。時点は (a) 実体のロード中、(b) `OnStabled` の途中。(a) は `SceneDirectorStreamingBackend` を通した版も 1 本 | 最初の要求は、Ready か「撤去で Ready に達しない」に決着し、取消・失敗と区別できる。旧い実体が返ってから次の世代が始まり、次は Ready に達する（G1・G2・G6）。(b) は、資源が返った後も `OnStabled` が走り続けるかを書く | (a) Ready の後に外れる / Ready に達せず外れる（Δ1）。`AddEnded` は `Completed` / `RemovedBeforeReady`。(b) `OnStabled` の後に外れる / 戻りを待たずに外れる |
| O3 | D の実体のロード中に D の唯一の要求を取り下げ → すぐ同名で `Add(D)` | 2 つ目の要求は Ready に達する（G1） | 同じ世代 / 次の世代（Δ1。Δ4 は、Δ1 を採らない時だけこの差に効く） |
| O4 | Ready 済みの P の下の `OnDemand` の子 D のロード中に `Remove(P)`。D の実体のロード中、`OnInitialize` の途中、`OnLoaded` の途中の 3 時点 | P の撤去は D の終わりの後に戻る。G3・G4・G5（対象は P）。始めた hook と呼ばれなかった hook を並べる | D は Active まで進んで外れる / D は今の段の後で外れる（Δ5） |
| O5 | **P が Active になる前**（`OnLoaded` の途中）に `AddChild(P, D)` を受理させ、その後で P の `OnStabled` を握る。D の `OnLoaded` は P の service を `WaitService` で待つ。独立な枝 E も同時に出す | D は P の service を使ってから Ready に達する。P が D を待たない限り止まらない | D は P の `OnStabled` の後に始まる / P が Active になった時に始まる（Δ6） |
| O6 | 名前だけの `Add(D)`。親 P が (a) 居ない（自動で出来る）、(b) 既にロード中（Δ7 の (iii)）。D の `OnLoaded` は P を `GetLoadedScene` で引く（SampleGame の `ResultScene` などの形）。P の `OnStabled` を握る。独立な枝 E も同時に出す | D の `OnLoaded` で P が引け、P の `OnLoaded` は済んでいる（05「子→親は常に安全（親は先に Stable に到達する）」）。D の PreLoad と実体のロードの開始、E の進行、Ready までの frame 数を別々に書く（到着が遅くなる代価） | P の PreLoad の後に D の PreLoad / P が Active になってから D が始まる（Δ7） |
| O7 | Ready 済みの P の下の `OnDemand` の X・Y を続けて Add し、両方の実体のロードを握る。別に、X・Y を一緒に外す時の unload を握る | unload の最初の呼び出しの時点で、X・Y の両方の ViewOut と `OnPreUnLoaded` が済んでいる（G3）。**実体の入口（`PerformUnitySceneUnload` の差し替え）の中で、その場の hook の記録を読む**（後で並べた記録では、同じ歩の前後を区別できない）。X・Y のロードが重なるかは観測だけ | 満たす・重なる / 満たす・重なる |
| O8 | 段が呼び出しの中で同期に終わる。別に、X・Y の I/O が同じ frame に逆順で終わる。`WhenReady` の継続と `Ready` の通知から、同期に Remove・Add を出し、その場で `Status`・`IsClosing` を読む。**取消済みの token の Add の対**: 単独の Scene に、(a) 全部の段が同期に成功、(b) 実体のロードだけを握る | G1・G2・G6・G11。取消済みの対は、要求が `Withdrawn` に決着し、需要の無い個体が残らない（05 §5.14）。始まった hook を並べる | 満たす / 満たす（D12 の (b) が要る） |
| O9 | 通常の UIView（blocker を作るレイヤー）を持つ D の `ViewIn` が登録の後に失敗 → 同名で再表示 → 撤去 | 失敗の後に旧い View の登録と blocker が残らず、再表示と撤去が新しい View に届く（G1・G2） | 満たす / 旧い登録が残る（C06・C08。中核は表示の失敗の後に ViewOut を要求しない） |
| O10 | 部分木の X の (a) unload が例外、(b) `ReleaseScene` が例外。どちらも Y は成功 | G7。Y と親は終わりまで進み、Remove は `SceneReleaseFailedException`、X の名前への Add は `Rejected(ReleaseFailed)` | 満たす / 満たす（拒否の理由は adapter の写し） |
| O11 | VFX の instance を持つ Scene を、(a) 通常の撤去、(b) ロード中の撤去、(c) 親の撤去、(d) 生成の失敗で外す | どれも G9 | 満たす / 満たす |
| O12 | PreLoad の途中、実体のロードの途中、Ready、unload の途中のそれぞれで `Dispose` し、続けて `ReleaseAll`。その後で握っていた hook・I/O を戻す。(b) は実の `AssetManagement` を通す形で Ready と実体のロードの途中の 2 時点。**実体のロードの途中は、backend の完了の前で握る**（`AssetManagement.LoadSceneAsync` は backend の完了 → 台帳への登録 → Director の閉鎖の確認の順なので、戻った後で握ると遅れた登録を見逃す） | G10 の (a)・(b)・(c) を時点ごとに別々に読む。**Unity の実体の残数は観測だけ**で、Unity の解体を経たかと一緒に、`ReleaseAll` の直後と I/O を戻した後の 2 回書く。台帳の行の有無と `IsUnloaded` も同じ 2 回読む | 満たす / 満たす（D12 の (d) が要る）。ただし実体のロードの途中の (c) の台帳は、どちらも遅れて登録される見込み（両方の欠陥） |
| O13 | `Switch(A, "N")` で必須の子 N が Ready、親 P の `OnLoaded` は戻らない。候補だけ、P を中核の `Abandon` で見限る。その後で P を戻す | **観測だけ**（期待は K2c が決める）。見限りの後と P が戻った後に、遷移の結果、履歴、Hide の回数、Busy を書く | 止まる / N の要求は決着済み。遷移は P の `WhenEnded` を待って止まり、P が戻ると終わる |
| O14 | Stable でない P が残る間に、別の Scene B が Update の system を登録する | **観測だけ**。既存の Tick、B の新規登録、P の保留分を分けて書く | 既存は進み、B と P の分は待つ / 同じ |
| O15 | 同じ `OnDemand` の子の Add → Ready → Remove を 1,024 回 | **観測だけ**。保持する個体の数と、最初と最後の 64 回の所要 | 一定 / 往復の数に比例して増える |
| O16 | `OnDemand` の子 1,200 件を Ready にしてから親を外す | **観測だけ** | 終わる / `PumpStepLimit` の例外 |

### 2.4 答えの写し（run の前に固定）

**使える観測の単位は test である。** run が `無効` なのは、compile error、切替の値か filter の違い、記録の file の欠けの時だけで、直して流し直す（回数と理由を書く）。
- 対照で終わり、候補で始まって終わらなかった test は、`無効` でなく **候補の答え（停止）** である。run を途中で止めた時も、process が落ちた時も同じ。割って流した run は、割った集合の和を対照の test の集合と比べ、走っていない test を名前で書く。
- 対照で落ちた test は、名前と候補の結果を並べて §6.1 に書き、同じ対照をもう 1 回流す。2 回とも対照で落ちる物だけを答えから外す。

**(1) Q1: 中核の外に残る物。** 配線の code の全部の分岐を読み、次の区分で表にする。W1 で残った不一致、遷移の拒否、直せなかった配線、繋がらない所は、分岐が無くても行にする。区分は下の表の根拠で決め、**直しの回数を使い切った事は、中核に足りない物が在る根拠にしない**。

| 区分 | 意味 |
|---|---|
| `写し` | 値を運ぶ、型を変える、1 つの要求か 1 つの個体の結果を戻り方へ変える |
| `広い写し` | 2 個体以上か `SceneState` を読むが、中核の API を呼ぶか・いつ呼ぶかを変えない（旧い入口の戻り方、拒否の理由）。Q1 の答えに影響させず、名前を K2c の入力にする |
| `判断` | 段を始める・止める・順を決める、個体を終わらせる、要求を決着させる、名前の空きを決める、のどれかを、adapter が中核の外の事実か 2 つ以上の個体から決める。中核の外で待ってから中核を呼ぶ物を含む |
| `口が無い` | 規則はそのままで、中核の入力か効果を 1 つ足せば成り立つ。足す物の名前と、今の入力・効果では運べない事実を書く |
| `写せない` | 中核の規則（guard・閉じる規則・片付けの始まり）を変えないと、公開の契約が成り立たない。**今の入力と効果をどう使っても契約を満たせない具体的な順**（入力の列と、破れる契約の文）を書けた時だけ、この区分にする |
| `未解消` | 不一致や誤りが残り、上のどれとも根拠を書けない。どの台本・test で残るかを書く |

`判断` の行には、それを無くすために中核へ足す入力か効果の名前か、`写せない` と同じ形の順を書く。どちらも書けなければ `未解消` にも数える。答えは上から順に当て、最初に当たった行にする。

| 観測 | 答え |
|---|---|
| 規則を変える行が、順つきで 1 つでも在る | 済まない。どの契約のためにどの規則が足りないかを行ごとに書く。`Δ の外` の退行（O9 など）を直すための規則も、ここに入る。`未解消` も在れば「他にも在りうる」と書く |
| `未解消` が 1 行でも在る | **未判定**。このスパイクは `部分` で終わる。残った行と、在ると分かっている追加の名前を渡す |
| `判断` か `口が無い` が在る | 名前つきの追加が要る（K2c の前の .NET のスライスの入力） |
| 上のどれも無い | 一組で済む |

「済まない」は「配線を止める」と同じではない。足りない規則が何かを owner が読むための答えである。

**(2) Q2: 既存の test の差。** 対照で通り、`default` で落ちた test ごとに 1 行。原因・意味・印を **別の欄** に書く。片方が分かっても、もう片方を推定で埋めない。

- **原因**（当たる物を全部書く。根拠は code の行か写しの行）
  - `配線`: 旧い手順へ入った、adapter の例外、写しの誤り。誤っている adapter の行を書けた時だけ。直して取り直す（§2.5）。直し切れなければ `配線（未修正）` とし、意味の欄は書くが、中核・Δ の材料（(4)）の数に入れず、別に名前で並べる。adapter の行を書けなければ `不明`（配線のせいにして退行を隠さない）。
  - `Δn`: Δn の規則（K1b の HANDOFF §2.3 の表）で、落ちた assert を説明できる。
  - `Δ の外`: program §9 の K1b の結果の 5 の形（C02 など）か、表に無い中核の規則で説明できる。
  - `不明`: 上のどれでもない。
- **意味**
  - `退行`: G1〜G11 のどれかを破る。**原因が Δn でも `退行` と書く。**
  - `契約の変更`: G は保たれ、05 の今の文の書き直しが要る。書き直す文を引用する。
  - `test だけの書き直し`: 05 の文は変わらず、test が内部の形か、契約に無い順を見ていた。製品の利用側の code がその順に頼っていないかを検索して書く。
  - `未確認`: 上のどれとも言えない。落ちた assert より後ろの assert は見えていないので、`契約の変更` か `test だけの書き直し` と書く時は、残りの assert を読んで G に触れる物が無い事を書く。言えなければ `未確認`。
- **印**: `内部の口`（落ちた assert が D11 の読み口、private field、通知の順の検査を読む）、`測らない`（落ちた assert が、配線が写さない telemetry を読む。§3）。印は原因と意味の代わりにならない。例: `UnloadScene_AfterPNR_RegistersPendingUnload` は `HasPendingUnload` で落ちるが、原因は Δ1 で、05 §5.8 の文の書き直しが要る。
- 止まった test は、未決着の要求か Remove が在れば、G1・G2 の前提（hook と I/O が戻る）の下で `退行`。前提が崩れている（test が hook を握ったまま）か、中核に残りが無く test が来ない合図を待っているなら、待っていた合図を落ちた assert として分類する。
- **通った test。** 段を始めた数が 0 の test と、D11 の記録が在る test は、「候補で通った」に数えず、別の数として名前で並べる。

**(3) Q3・Q4: 操作の答え。** 1 行の単位は操作ではなく、**操作の枝 × 注入の箇所と時点 × 期待 1 つ**である（例: O10 の「(a) unload の例外 / Y が終わりまで進む」）。単位の一覧は W0 で test の名前と一緒に §6 に書き、run の後に足したり合わせたりしない。まとめて操作 1 つの答えを作らない: 現行だけが破る期待と候補だけが破る期待が同じ操作に在ると、互いに打ち消して退行が消える。`観測だけ` と書いた行と項目（O7 のロードの重なり、O12 の実体の残数など）には当てず、差を観測の欄に書く。

| 現行 | 候補 | 答え |
|---|---|---|
| 満たす | 満たす | 保たれる。結果の違いが在り、05 の文の書き直しが要る時だけ「契約の変更」として、文を引用して Δ か `Δ の外` に付ける。書き直しが要らない違いは観測の欄に書く |
| 満たす | 満たさない | **退行**。全部を (4) の材料に載せる |
| 満たさない | 満たす | 改善。現行の欠陥として別に書く |
| 満たさない | 満たさない | 両方の欠陥。候補の利点にも欠点にも数えない。破れ方が違えば両方を書く |

`判定不能` は、対照でも test の組み立てが成り立たない時と、対照の 2 回で結果が割れる時だけ。候補でだけ組み立てが成り立たない、候補でだけ割れるなら、それは候補の答えである（「完了の順で結果が変わる」）。

**(4) 材料（owner へ渡す形）。** 比べるのは、採った時（`default`）と今（対照）の 2 つだけである。Δ ごと、`Δ の外` の規則ごとに 1 枚: 変わる test の数と名前、書き直す 05 の文、`退行` の有無、頼っている製品の利用側の code の行、採らない時に要る物（program §9 の K1b の結果の 4 の直しと、K1a の判断点の当て直し）、他の Δ との依存、答えられなかった事。`Δ の外` で退行が在る規則は、Δ を全部採っても残ると書く。推奨は 1 枚ごとに 1 行書いてよいが、まとめて採る推奨はしない。

- **依存。** Δ4 は独立した選択ではない。中核が `WithoutDelta4` を読むのは、Δ1 を外した時だけである（`KernelRequests.cs:158-165`）。だから Δ1 の 1 枚に「Δ1 を採るなら Δ4 に決める事は無い。採らない時だけ決める」と書く。K2a の見限りも Δ1 が前提である。
- **測っていない物。** Δ の一部だけを採った組は 1 つも流さない。どの紙にも「この Δ だけを採らない時の振る舞いは測っていない」と書く。変種の切替で 1 つずつ外した run を代わりに載せない: その行は、今の契約を写し損ねたと K1b が分けた物で（program §9 の K1b の結果の 4）、「Δ を採らない時」の答えにならない。

### 2.5 進める最低条件・停止規則

- 不変条件:
  - I1: 切替なしの時、製品の振る舞いは変わらない（対照の run で既存の test が通る）。
  - I2: 候補の時、寿命の判断は中核だけが行う。旧い手順へ入った数が 0。崩しうる経路: `UnloadSceneCore` と `AddSceneRequest` が辞書と印を直接読む（`SceneDirector.Unloading.cs:62`、`SceneDirector.Loading.cs:72,273,448`）、`SceneRequest.WithdrawCallback` が `Director.Withdraw` を直接呼ぶ、`HasSceneInTransition`。`SceneTransitions` と `SceneDirectorStreamingBackend` は `IScenes` だけを使うので、入口が向けば足りる（A2 で確認）。
  - I3: 中核の file と既存の test の file は base と byte で同じ。
  - I4: 答えの写し（§2.4）と期待（§2.3）を、run の後に変えない。変える必要が出たら、元の答えを残して「変えた後の読み」を別の欄に書く。
- 成立条件: Q1 が `未判定` でなく、Q2〜Q4 に §2.4 の語で答えが在り、`観測だけ` の行に観測が在る。§5 の run の表が埋まっている。`不明`・`未確認`・`測らない`・`配線（未修正）` を名前で並べる。
- 終わり方:
  - `完了`: 成立条件を満たした。答えが否定でも完了である。
  - `部分`: 途中で下の上限に当たった。答えた問いと答えていない問いを分け、owner が続けるかを決める。
- 停止規則:
  - W1 の一致を取る直しは 5 回の run まで。残った不一致は §2.4 の (1) の根拠で区分し、書けなければ `未解消` にして W2 へ進む（W2 の結果は、影響する test と操作を名前で分けて残す）。W0 の 6 本が動かない時は、足りない規則を、満たせない順つきで書ければ Q1 を「済まない」として終え（`完了`）、書けなければ `部分` で止めて owner に返す（実装の誤りを設計の否定に数えない）。
  - W2 で `配線` の欠陥が見つかったら、まとめて直し、W1 を流し直して前の結果と同じ事を確かめ、新しい head を凍結してから W2 を取り直す。取り直しは 2 回まで（この W1 は上の 5 回に数えない）。残りは `配線（未修正）` と名前を書き、Q1 では `未解消` の行にする。
  - 中核の規則の変更、公開 API・asmdef の変更が要ると分かったら、作らずに記録する。
- ここでは答えない問い: Δ の採否（owner）。見限りの公開面、見限り後の遷移と Update の gate の直し方、本配線の分け方（K2c）。終わった個体の事実を減らす形と `PumpStepLimit` の扱い（K2c の前の .NET のスライス。O15・O16 の数を入力にする）。
- 未決事項: なし

## 3. 責務マップ（実験の branch だけ）

置き場所は `unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/`。全部 `internal` で、asmdef の参照は足さない。

| file | 責務 | 今の行数 → 見積もり |
|---|---|---|
| `KernelWiring/KernelWiringSwitch.cs`（新） | 環境変数の値 → 今のままか既定の中核。未知の値は例外 | 0 → 30 |
| `KernelWiring/KernelWiringPort.cs`（新） | `IKernelPort` の実装。段の開始 → 今の I/O の口と hook の呼び出し → `Complete`。取消の依頼 | 0 → 450 |
| `KernelWiring/KernelWiringFaults.cs`（新） | 段の例外の控えと、D7 の 3 つの引き方 | 0 → 150 |
| `KernelWiring/KernelWiringProjection.cs`（新） | 中核の事実・効果 → `SceneInstance`・`SceneRequest`・`SceneRemoval`・`SceneEvent`・`SceneLifecycleManager`・`_currentScenes` の写し（D6・D11） | 0 → 450 |
| `KernelWiring/KernelWiringRecord.cs`（新） | 記録の file（切替の値、段を始めた数、旧い手順へ入った名前、D11 の読み口の呼び出し、adapter の誤り）。書くだけで読まない | 0 → 100 |
| `SceneDirector.KernelWiring.cs`（新） | 入口（`Admit`・`Withdraw`・`RemoveInstance`・`Release`・旧い Unload の本体・`FindLatest`・`HasSceneInTransition`・`CaptureDebugSnapshot`）を中核へ向ける。旧い Add の完了の待ち | 0 → 450 |
| `SceneDirector*.cs`（既存） | 入口の先頭の 1 行の分岐と、旧い手順の見張り、D11 の記録 | 6,339 → +120 |
| `SceneBase.cs`（既存） | hook だけを呼ぶ口（D5） | 453 → +25 |
| `Tests/Scene/KernelWiring/KernelWiringOperationTests*.cs`（新） | O1〜O16。操作の群で file を割る（1 file 500 行まで） | 0 → 1,000 |
| `Tests/Scene/KernelWiring/KernelWiringComparisonTests.cs`（新） | W1 の台本を、中核だけの駆動と配線した Director の両方で流し、既存の比べる関数で答えの行を書く | 0 → 120 |
| `Tests/Scene/KernelWiring/KernelWiringGeneratedCases.cs`（新。生成物） | `default` の探索から作った台本 | 0 → 約 6,000（生成） |
| `tools/SceneKernelOfflineTests/KernelScriptGenerator.cs`・`Program.cs`（既存） | 探索する変種（`default`）、シナリオ `addchild`、書き出し先を選ぶ口。既定の動きは変えない | +30 |
| `Tests/Scene/KernelWiring/KernelWiringRunMark.cs`（新） | 全部の assembly に効く `TestRunCallback` で、test の始めと終わりを記録の file に書く（`SampleGame.Tests` は別の asmdef なので、assembly 単位の属性では届かない）。終わらなかった test もここで分かる | 0 → 60 |

- **写さない物（`測らない`）:** 新しい入口の SceneLoad・SceneUnload の span と outcome、`PhaseObserver`、`CloseCurrentPhase`。旧い入口の span は外側の code を使うので残る（D8）。`SceneDirectorTelemetryTests` は、旧い Add の span の test を除いて `測らない` になる見込み。ほかの class でこの印が付いた test は名前で並べる。寿命の判断に関わらず、写すと配線の行数が増えて Q1 の表が読みにくくなるため。progress・context・priority・`ContentRecord` は写す。
- 新しい `.cs` は先頭に `#nullable enable`。test の待ちは frame の上限つきの条件待ちにし、`Task.Delay`・`Thread.Sleep` を使わない。
- **再利用する I/O の口**（既存の test が差し替える点なので、ここを通せば既存の test の握り方が候補でも効く）: `PerformUnitySceneLoad`（`SceneDirector.Loading.cs:1656`）、`PerformUnitySceneUnload`（`SceneDirector.Unloading.cs:748`）、`_sceneFactory.CreateSceneClass`、`_uiCommon.AddUIView` / `RemoveUIView`、`_assetManagement.ReleaseScene`、`BindAssets` などの注入。
- **旧い手順（見張りを置く所）:** `RunGeneration`、`LoadSceneBase`、`LoadUnityScene`、`IncrementalLoadAsync`、`CompleteReady`、`HandOverSurvivingAncestors`、`EvaluateClosure`、`CancelGroup`、`CloseUnregistered`、`CloseSubtreeOf`、`EndUnregistered`、`PublishEnd`、`TakeClaim`、`RemoveScene`、`RemoveForRemovalAsync`、`StartReadyRemoval`、`DrainAndRemoveAsync`、`CleanupCanceledScene`、`Quarantine`、`ReclaimFailedGroupAsync`、`TransitionSceneState`。W0 で、`_currentScenes`・`_live`・`_requests`・`Claim`・`Group`・`PendingUnload` を **読む** 関数と書く関数を検索で全部出し、見張り・写し・D11 の記録のどれで扱うかの表を §6 に書く。どれにも入らない関数を残して W1 へ進まない。

## 4. 実行の順

| 段 | する事 | 出口 |
|---|---|---|
| W0 | 切替・見張り・記録・port・写しを書く。上の読み書きの関数の表を作る。`SampleGame.Tests` の test 1 本に始めと終わりの印が付く事を見る。1 個体の Add / Remove、`OnDemand` の親子、必須の親子の 6 本を候補で動かす（O の test から選ぶ） | 6 本が段を中核から始めて終わる |
| W1 | **配線の正しさを、答えの測定より先に確かめる。** `OSM_SPIKE_KERNEL=default` で台本 456 本を流し、中核だけの駆動（左。既定の中核）と配線した Director（右）を比べる。台本は、手で書いた 67 本（K1a の写し 36、K1b の 31）と、**`default` の探索から作り直した 389 本**。答えの行を読み、既存の golden（今の Director の答え）とは比べない | 台本ごとに、9 種類が全部 `MATCH`、または両方が同じ歩で止まった `UNVERIFIED`。後者と、台本に写せない遷移の種類は **未検査** として本数と名前を書く。残りを Q1 の行（§2.4 の (1)）にした head を **配線の凍結 head** とする |
| W2 | §5 の run の表を流す。対照を先に取る | run の成立（§2.4）を満たす組が揃う |
| W3 | §2.4 で分類し、§6 に書く。配線の code を読んで Q1 の表を作る | §6 が埋まる |
| W4 | 記録の確認 1 回（別の新しい文脈）: §6 の行を XML・記録の file・code と突き合わせる。`退行`・`契約の変更`・`test だけの書き直し` と Q1 の `写し`・`広い写し`・`写せない` は全部読む（良い方へ落ちる誤りを拾うため） | 食い違いを直した |

- 既存の生成の台本 540 本は使わない。`today` の探索から作ったので、`default` では出せない歩が多く（A2 の集計で少なくとも 76 本）、`AddChild` を出す物も無い。配線を確かめる台本は、配線する中核が実際に通る遷移から作る。作り方: `KernelScriptGenerator` の探索を `default` に替え、元のシナリオに `addchild` を足す。2026-12-22 に捨ての copy で試し、389 本・遷移の種類 411・写せない種類 22、既定の中核での再生（`gen-reach`）は 389 本とも通った。W0 で作り直した時に数が違えば、理由が分かるまで W1 へ進まない。
- 先に名指しする例外は 1 つ: `release_failed_waits_children` の `quarantine`。中核の側は解放の失敗の時点、Director の側は個体が終わった時点で記録する観測の口の差で、配線では消せない（`KernelDriver.cs:375`、`DirectorDriver.cs:480-501`）。

W1 が要る理由: 先に既存の test を流すと、adapter の誤りと中核の規則の差が同じ「落ちた test」に見える。W1 で言えるのは台本の中の一致だけで、台本に無い経路（旧い入口、`UICommon`、Streaming、VFX）の誤りは W2 の `配線` で拾う。

Phase A へ戻す条件: §2.3 の保証か期待が、契約の文と食い違っていると分かった時。§2.4 の写しで 2 つの答えに読める観測が出た時。

## 5. run の表とレビュー計画

全部 `tools/Harness/watch-unity-run.ps1` から、`-WithGraphics` を付けて流す（VFX の test が要る）。環境変数は起動する process に置く（子の Unity へ継がれる。SS-0 の前例）。この文書の凍結で、下の filter の Unity の run を実行の担当に許す。Unity Editor の窓は使わない。

| 組 | filter の対象 | 見る物 |
|---|---|---|
| R1 | `^OneStarMaker\.Tests\.SceneSystem\.(?!KernelComparison\|KernelWiring)`（`-Filter` は正規表現の部分一致。`\|` は表の中の `|`） | Framework の寿命・遷移・telemetry・debug の test |
| R2 | `OneStarMaker.Tests.Streaming`、`SampleGame.Tests.Streaming`、`SampleGame.Tests.Scene` | 距離のセル、季節の枝、companion、major Event |
| R3 | `SceneDirector` を構築する残りの test: `VfxSystemSceneDirectorTests`・`VfxSystemOwnerTests`、`SampleGame/Tests/Rendering/Vfx` の Play 系、`UpdateSystemHostTests`、`InputManagerTests`、`FrameworkDebugCommandsTests`、`GameSceneLoggingTests` | 実際の Unity の Scene と VFX、Update の gate |
| R4 | `KernelWiringComparison` | W1 だけ |
| R5 | `KernelWiringOperation`（O1〜O16） | Q3〜Q5 |

| 順 | run | 切替 | 対象 | 回数 |
|---|---|---|---|---|
| 1 | 対照 | なし | R1・R2・R3、R5 | R1〜R3 は 1、R5 は 2 |
| 2 | 主 | `default` | R1・R2・R3、R5 | R1〜R3 は 1、R5 は 2 |
| 3 | 分離 | `default` | 主で落ちた test だけを集めた filter（止まった test は 1 件ずつ） | 1 |
| 4 | 対照の再取得 | なし | 3 と同じ test | 1 |

- 順 3 は、前の test の残り物で落ちた物を分ける。主と結果が変わった test は、1 件だけの filter でもう 1 回流し、「単独では通る。残した test は…」と書く。残り物そのもの（止まった test が Director を残す）は、止まった test の行に書く。
- 原因を絞るために Δ を 1 つずつ外した run は流さない（§2.4 の (4)）。原因は code と写しの行から書く。
- content の build を伴う Integration の test（`BuildContentDirectoryIntegrationTests`、`EditorSnapshotCandidateIntegrationTests`）は `SceneDirector` を構築するが、入れない。build の経路の test で、寿命の観測は R1〜R3 と重なり、1 件が長い。「流していない」と §6 に書く。
- **止まる test の扱い。** UTF の既定の timeout は 1 件 180 秒なので、候補で多数が止まると run が長い。主の run が 90 分を超えて終わらなければ、自分の run だけを止め、記録の file から終わった test と止まった test を分け、残りを class で割って流す。止まった test は消えず、候補の答えになる（§2.4）。
- 既知の終了 stall は Harness README の停止規則で扱い、XML と記録の file が揃っていれば使う。
- 生の証拠（XML、記録の file、`step.json`）は `evidence stage` で固定し、git に入れない。
- 全回帰ゲート: 適用除外（`research`。製品の code をマージしない）。
- 誤った実装の patch: なし。代わりに、道具が誤りを拾う事を W1 の後に 3 つだけ確かめる: (a) `RemoveInstance` の分岐を 1 行外す → 旧い手順へ入った数が 1 以上になる。(b) `PhysicalUnload` を ViewOut の前に始める → O7 が落ちる。(c) 枠を返しても `_currentScenes` から外さない → `ContainsScene` の言明で落ちる。1 つでも拾えなければ、その道具に頼る答えを出さずに道具を直す。
- base を `4789aefe` より後へ動かす時は、S-9-4c（PR #324）の `SceneTelemetryOffTests` に `測らない` の印を付ける（候補の新しい入口は span を書かないので、何も確かめずに通る）。
- 機械検査: `pwsh tools/docs-audit.ps1`（この PR）、`pwsh tools/contract-audit.ps1`（実験の branch。push の時の CI は PR が無いので流れない）。
- A0/A1 主担当: AI（1 名）。独立性の推奨（別系列）を満たせない場合の記録: A2 の担当は同じ系列の別の文脈で、共通の盲点がありうる

### 5.1 A2 の独立レビュー・外部計画レビューと採否

入力版: 固定 base `4789aefe` の clean な detached checkout と、checkout の外の HANDOFF copy（sha256 `7abe2ae7ba78c9b5821e2515d3ccc1b1fe9de6131b858a60c33652f55cfee5d6`）。目的レビューは §1 の目的の欄の原文だけ（sha256 `fc37a395d604300c157c770c8e7efff6b6ac49e328d711979e739abba13daa70`）。担当は 3 件とも主担当と同じ系列の別の文脈で、互いの指摘を見ていない（独立性制約あり。共通の盲点がありうる）。目的・利用者の文言は変えていない。

**構造と実行可能性（阻害 4、重要 5、軽微 3）**

| # | 指摘 | 採否 |
|---|---|---|
| S1 | 古い辞書の読み口が計画に無く、静かに通る test と全滅する test が出る | 採用。D11、§3 の読み書きの関数の表 |
| S2 | port から例外が漏れると、中核が効果を最初から渡し直す | 採用。D10 |
| S3 | W1 の「全部 `MATCH`」は正しい配線でも満たせない（`UNVERIFIED`、`quarantine` の 1 本、`notice`） | 採用。W1 の出口、D5 の通知の順。中核から先に一覧を書き出す案は採らない（同じ行に左右の到達の歩が出るので、それを比べれば足りる） |
| S4 | D6 の順の前提が逆。同期に読む値は `Instance` だけではない | 採用。D6 を書き直した |
| S5 | `写し` でも `判断` でもない分岐が在る | 採用。`広い写し` |
| S6 | 中核に口が無いと今分かる 3 点（表示の待ち、取消済みの token、factory の失敗） | 採用。D12（閉鎖を足して 4 点）。取消済みの token は、中核を呼ばない案でなく、呼んで差を出す（呼ぶ時点は E5 で替えた） |
| S7 | 例外の控えの key では、祖先の失敗・部分木の一覧・隔離の後の世代を写せない | 採用。D7 |
| S8 | telemetry・表示・progress の担い手が無く、見積もりが足りない | 採用。D8（旧い入口の外側を残す）、`測らない`、見積もりを直した |
| S9 | W2 で配線を直した後に W1 を取り直す規則が無い | 採用。§2.5 |
| S10〜S12 | 見張りの一覧の漏れ、SampleGame の test への印、hook だけの口の副作用 | 採用。§3、D5 |

**判定の規則の反証（阻害 5、重要 8、軽微 3）**

| # | 指摘 | 採否 |
|---|---|---|
| R1 | Q1 が、正直に書かないほど「一組で済む」へ落ちる。W0 の失敗は逆に否定へ固定される | 採用。`写せない` を同じ表で数え、規則の変更が 1 行でも在れば「済まない」。W0 は `部分` を足した |
| R2 | 空の辞書で否定の assert が通る | 採用（S1 と同じ） |
| R3 | 止まった run が `無効` になり、候補の停止が消える | 採用。成立の単位を test にした |
| R4 | O5 は Δ6 を試していない（`OnStabled` の途中の P は既に Active で、現行もすぐ始める） | 採用。code で確かめた（`SceneLifecycleManager.cs:37`、`SceneDirector.Loading.cs:665-671`）。受理を P の Active の前にした |
| R5 | `Δ の外` の退行に、owner へ渡す紙が無い | 採用。§2.4 の (4) |
| R6 | 原因を 1 つに絞ると Δ の影響が過少になる | 採用。原因は全部書き、`内部の口` は印にした |
| R7 | G4 が契約どおりの振る舞いを破れと読み、`OnInitialize` の差を外す | 採用。G4 を契約の文に絞り、O4 に `OnInitialize` の時点を足した |
| R8 | O1 (a)(b)・O13・O14 が答えの表に写らない | 採用。`観測だけ` |
| R9・R10 | 残り物で落ちた test と、揺れる test を見分けない | 採用。§5 の順 3・4。主の 2 回目の全部の run は、これに替えて削った |
| R11 | 帰属の run が操作を流さない | 採用。R5 を足した。既存の test の側も、落ちた test だけに絞って残す（同じ run で流せ、原因の候補が減らないため）。**後に F1 で、帰属の run の全部を削った** |
| R12 | W1 の `UNVERIFIED` が一致として通る | 採用。`未検査` と数える |
| R13 | program の要求で落ちている操作（D 自身の `OnStabled` の途中の Remove、Δ7 の (iii)、独立な枝、見限りの後の遷移の細目、gate の 3 区分） | 採用。O2・O5・O6・O13・O14 |
| R14〜R16 | 止まった test の読み、契約に無い保証、G5 の service | 採用。§2.4 の (2)、旧 G11 を外して番号を詰めた、G5 |
| 削る物 | `today` の帰属の run、O15・O16 の刻み、行数の説明の規則 | 採用。`today` の W1 は残した（後に F2 で、台本を作り直して削った） |

**目的（保証すべき事 12、作らないべき物 9、曖昧な語 8）**

- 採用: 契約の変更どうしの依存を書く（§2.4 の (4)）。語の範囲を決める（§1）。残りの保証は、A1 の決定で満たしていた。
- 不採用: 「契約の変更と結びつかない性能の測定を作らない」。O15・O16 は観測 2 点に縮めて残す。program が K2 の材料として求めた物で、本配線の前に中核の事実の持ち方を変える必要が在るかを決めるため。
- 「入れてよい」の合否の基準は置かない。`退行` が在る規則を採るか、直してから採るかは owner の判断で、この文書は退行を名前で示す所までを持つ。

統合の後の再レビュー: 目的・利用者を変えていないので目的レビューはやり直さない。阻害の指摘の直しは、Draft PR の外部計画レビューに見てもらった（下）。

**外部計画レビュー 1 巡目**（読んだ head `7020258e`。P1 が 5、P2 が 1。全部採用）

| # | 指摘 | 確かめた事と、直した所 |
|---|---|---|
| E1 | 配線を直し切れなかった事が、中核の規則の変更が要る根拠になる | 計画の文で確認。`口が無い`・`写せない`・`未解消` に分け、`写せない` には満たせない順を必須にした。`未解消` だけが残れば Q1 は「未判定」（順つきの規則の変更の行も在れば、先に当たる「済まない（他にも在りうる）」。§2.4 の (1)、§2.5）。逆向きに、退行を配線のせいにする道も塞いだ（(2) の `配線`） |
| E2 | 操作ごとに比べると、同じ操作の別々の失敗が打ち消し合う | 計画の文で確認。単位を枝 × 注入 × 期待にした（(3)） |
| E3 | G5 の「親」が途中の親まで含み、契約どおりの振る舞いが退行になる | `SceneDirector.TreeClosure.cs:623-629` で確認。G5 を撤去の対象に絞った |
| E4 | `ReleaseAll` は Unity の実体を外さないのに、G10 が実体の残りを破れと読む | `AssetManagement.cs:307-329` で確認。G10 を 3 つに分け、実体の残数は観測だけにした |
| E5 | 取消済みの token の Add が Ready まで進む | 捨ての program で再現した。`RequestAccepted` で取り下げれば段が始まらずに `Withdrawn` で終わる事も確かめ、D12 の (b) を替えた。中核への入力の追加は、この順については要らない見込み。O8 に対を足した |
| E6 | 先発の Show の取消を、D8 と D12 (a) のどちらが処理するか決まらない | `SceneDirector.Loading.cs:168-184` と `LegacyLeaderShowCanceled_JoinedNewRequestContinues` で確認。外側が 1 回だけ Show し、PreLoad は gate を待つと決めた |

**外部計画レビュー 2 巡目**（読んだ head `28358329`。凍結を止める指摘なし。E1〜E6 は解消）**と一次レビュー**（同じ head。F1 は凍結の前に直すべき物）。全部採用。

| # | 指摘 | 確かめた事と、直した所 |
|---|---|---|
| F1 | 1 つずつ外す帰属の run は Δ ごとの材料を作れない。(a) `without-4` は `default` と同じ。(b) 外した行は、写し損ねと分けた行である | (a) は `KernelRequests.cs:158-165` で確認。(b) は program §9 の K1b の結果の 4 で確認。提案は run を絞って印を付ける形も許すが、原因の候補にしか使えない run のために記録の口を足さず、run ごと削った。Δ4 は Δ1 の 1 枚に入れた（§2.4 の (4)、D2、O3） |
| F2 | W1 の台本を `default` の探索からも作る | 捨ての copy で同じ数を再現した。足すのではなく 540 本と置き換え、`today` の切替を無くした（§4） |
| F3 | S-9-4c（PR #324）との関係 | base は動かさない。動かす時の印を §5 に、K2c の条件を program §9 に書いた |
| F4 | O12 の実体のロードの途中は、台帳に登録される前で握る | `AssetManagement.LoadSceneAsync` の順で確認。O12 に固定した |
| F5 | 規則の変更の行と `未解消` が両方在る時の答えが、§5.1 の E1 の要約と違う | E1 の要約を直した |

再レビューは頼まない。目的・利用者・問い・配線の構造は変えていない。1 巡目の直しは 2 巡目で確かめられ、F1・F2 は run と切替を減らす直しで、根拠を 1 件ずつ確かめたため。

## 6. 実行の結果

W0〜W3 と、W4（記録の確認）が終わり、owner が 2026-12-23 に判断した。W4 で直した所と、owner の判断の後に直した所は、§7 に元の記述と並べて書き、本文は直した後の形にした。先に読む所: §6.2 の Q1 の答えと「別の読み」、Q3 の O9、§6.3 の「owner の決定」。

### 6.0 W0 で固定した物

**期待の単位（Q3・Q4）。** test は全部 `Tests/Scene/KernelWiring/KernelWiringOperationTests*.cs`。1 つの単位が答えの行 1 本（`K2B-OP <枝>.<期待>`）になり、途中が落ちても残りを続け、届かなかった期待は `NOT_REACHED` の FAIL にする。枝 37 本、単位 105 個。この一覧は、比べる run（§5 の順 1・2）の前に固定し、後で足したり合わせたりしない。W0 では、書いた test が組み立つかを見るために先に流してよい（その回数と、直した所を §6.1 に書く）。

| 枝 | test | 期待の単位 |
|---|---|---|
| `O1a` | `O1a_StabledWaitsForRootRemoval` | 観測だけ |
| `O1b` | `O1b_StabledWaitsForMiddleRemoval` | 観測だけ |
| `O1c` | `O1c_ChildActiveDuringRemovalWaitsForParent` | `removal_settles`、`child_add_settles` |
| `O2a` | `O2a_RemoveWhileLoading` | `first_ready_or_removed`、`removal_after_release`、`old_released_before_next`、`second_ready` |
| `O2b` | `O2b_RemoveWhileStabled` | `first_ready_or_removed`、`removal_after_release`、`old_released_before_next`、`second_ready` |
| `O2a-streaming` | `O2a_StreamingBackend` | `first_classified`、`removal_settles`、`old_released_before_next`、`second_completed` |
| `O3` | `O3_WithdrawThenAdd` | `second_ready` |
| `O4a` | `O4a_ParentRemovedWhileChildLoads` | `removal_after_child_end`、`G3_exits_before_first_unload`、`G4_cleanup_pairs`、`G5_parent_released_last`、`child_add_settles` |
| `O4b` | `O4b_ParentRemovedInChildInitialize` | `removal_after_child_end`、`G3_exits_before_first_unload`、`G4_cleanup_pairs`、`G5_parent_released_last`、`child_add_settles` |
| `O4c` | `O4c_ParentRemovedWhileChildOnLoaded` | `removal_after_child_end`、`G3_exits_before_first_unload`、`G4_cleanup_pairs`、`G5_parent_released_last`、`child_add_settles` |
| `O5` | `O5_ChildUsesServiceOfUnfinishedParent` | `service_used`、`child_ready` |
| `O6a` | `O6a_NameOnlyAddCreatesParent` | `parent_found_in_OnLoaded`、`parent_OnLoaded_done`、`child_ready` |
| `O6b` | `O6b_NameOnlyAddJoinsLoadingParent` | `parent_found_in_OnLoaded`、`parent_OnLoaded_done`、`child_ready` |
| `O7` | `O7_SiblingsLeaveTogether` | `G3_at_first_unload`、`removal_settles` |
| `O8a` | `O8a_EverythingSynchronous` | `add_ready`、`removal_settles`、`G4_cleanup_pairs` |
| `O8b` | `O8b_SiblingsCompleteInReverse` | `both_ready`、`removal_settles`、`G3_exits_before_first_unload` |
| `O8c` | `O8c_ReentryFromWhenReady` | `status_ready_inside`、`closing_after_remove`、`first_removed`、`old_released_before_next`、`second_ready` |
| `O8d` | `O8d_ReentryFromReadyEvent` | `status_ready_inside`、`closing_after_remove`、`first_removed`、`old_released_before_next`、`second_ready` |
| `O8e` | `O8e_CanceledTokenAllSynchronous` | `withdrawn`、`no_instance_left` |
| `O8f` | `O8f_CanceledTokenLoadHeld` | `withdrawn`、`no_instance_left` |
| `O9` | `O9_ViewInFailsThenShowsAgain` | `failed_add_settles`、`old_view_unregistered`、`second_ready`、`second_view_registered`、`removal_settles`、`second_view_got_ViewOut`、`no_view_left` |
| `O10a` | `O10a_UnloadFails` | `removal_throws_release_failed`、`x_ends_release_failed`、`y_ends`、`parent_ends`、`add_x_rejected` |
| `O10b` | `O10b_ReleaseSceneFails` | `removal_throws_release_failed`、`x_ends_release_failed`、`y_ends`、`parent_ends`、`add_x_rejected` |
| `O11a` | `O11a_VfxNormalRemoval` | `G9_destroyed_before_unload` |
| `O11b` | `O11b_VfxRemovedWhileLoading` | `G9_destroyed_before_unload` |
| `O11c` | `O11c_VfxParentRemoval` | `G9_destroyed_before_unload` |
| `O11d` | `O11d_VfxGenerationFails` | `G9_destroyed_before_unload` |
| `O12-preload` | `O12a_ClosedDuringPreLoad` | `a_pending_settled`、`a_no_scope_left`、`b_assets_released`、`c_nothing_changes_later` |
| `O12-load` | `O12b_ClosedDuringLoad` | `a_pending_settled`、`a_no_scope_left`、`b_assets_released`、`c_nothing_changes_later` |
| `O12-ready` | `O12c_ClosedWhileReady` | `a_pending_settled`、`a_no_scope_left`、`b_assets_released`、`c_nothing_changes_later` |
| `O12-unload` | `O12d_ClosedDuringUnload` | `a_pending_settled`、`a_no_scope_left`、`b_assets_released`、`c_nothing_changes_later` |
| `O12b-ready` | `O12e_LedgerClosedWhileReady` | `a_pending_settled`、`b_ledger_unloaded`、`c_ledger_not_registered_later`、`c_nothing_changes_later` |
| `O12b-load` | `O12f_LedgerClosedDuringLoad` | `a_pending_settled`、`b_ledger_unloaded`、`c_ledger_not_registered_later`、`c_nothing_changes_later` |
| `O13` | `O13_TransitionToChildOfStuckParent` | 観測だけ |
| `O14` | `O14_UpdateRegistrationWhileOtherSceneIsLoading` | 観測だけ |
| `O15` | `O15_ManyRoundTrips` | 観測だけ |
| `O16` | `O16_ManyChildrenRemovedWithParent` | 観測だけ |

**旧い帳簿を読む・書く関数。** `SceneDirector*.cs` の `_currentScenes`・`_live`・`_requests`・`_latest`・`Claim`・`Group`・`PendingUnload` を検索し、呼び出し元を 1 段ずつ辿った。どれにも入らない関数は無い。

| 扱い | 関数 |
|---|---|
| 入口の分岐（候補では旧い側へ進まない） | `Admit`、`Withdraw`、`RemoveInstance`、`Release`、`FindLatest`、`HasSceneInTransition`、`CaptureDebugSnapshot`、`AddSceneRequest`、`UnloadSceneCore` |
| 見張り（旧い手順の入口） | §3 の 21 個 |
| 見張りか入口の分岐の下からだけ呼ばれる | `ReclaimRootAsync`、`RootReclaimedHere`、`HeldByOtherExecutor`、`CleanupCanceledGroupAsync`、`CurrentPairsOf`、`LogLeftoverMembers`、`FireCancel`、`ResolveNameOnlyParent`、`CountDemand`、`GroupRootOf`、`EvaluateOnce`、`EvaluateDemand`、`IsWaitingForGroupRoot`、`StartRemovalAfterReady`、`ReleaseHeldDemands`、`SettleNotReady`、`SettleReady`、`CountAdmittedRequests`、`HasUnsettledRequest`、`HasUnsettledNewRequest`、`HasOtherRequestBefore`、`RunGenerationCore`、`IsCancellation`、`IsActiveRegistered`、`StopGenerationAsync`、`AwaitCanceledGroupsAsync`、`FailGenerationAsync`、`CurrentOrCanceled`、`IsCurrentInstance`、`TakePendingGeneration`、`LoadSceneBaseCore`、`PreLoadIncrementalChild`、`IsChildCancellation`、`LoadUnitySceneCore`、`IsLeaving`、`PlanSubtreeClose`、`EnsureDrain`、`IsSubtreeResultSettled`、`TryGetCurrentPair`、`DetachClaim`、`DisposeUnloadedScene`、`ChildPairsOf`、`CleanupCanceledSceneCore` |
| 写し（`_currentScenes` の写しを読むだけ。D11） | `GetLoadedScene`、`IsSceneLoaded`、`IsSceneStable`、`GetContentLoadRecord`、`ContainsScene`、`GetSceneState`、`GetCurrentInstance`、`GetCurrentLifetime`、`IsCurrent`、`LoadThroughContentLoaderAsync`（`ContentRecord` を書く）、`AwaitSettledGeneration`（写しの `Build` だけを待つ） |
| D11 の記録 | `HasPendingUnload`、`HasUnloadClaim`、`UnloadClaimCount`、`GroupMemberCount`、`InFlightOperationCount`、`TrackedRequestCount`、`LiveGenerationCount`、`LatestGenerationCount` |

**§3 の責務マップに無かった変更**（実験の branch だけ）: `SceneResourceMap.cs`（登録の一覧を読む internal の口。中核の定義を作るため）、`SceneLifetime.cs` と `SceneRequest.cs`（D6 の「同期に読む値は中核の事実から」の分岐）、`SceneKernelOfflineTests.csproj`（作り直した台本の file を .NET の側でも読む link）。

### 6.1 run の表と成立

**凍結 head。** 答えに使う run は全部、実験の branch の `6be7b089`（配線の凍結 head）で取った。中核の file（`Kernel/`）と既存の test の file は、base `4789aefe` と 1 byte も違わない。記録の file の外へ出した run の名前は、evidence bundle の中の directory の名前と同じである。

**W0 で先に流した回数と、直した所。** 期待の一覧を固定する前に、操作の test を候補で 2 回、対照で 2 回流した。

- 1 回目: 候補 37 本中 30 本通過、対照 31 本通過（`w0-ops-default`・`w0-ops-control`）。直したのは全部 **test の側の誤り**で、製品と配線は変えていない: 待つ相手の取り違え、fixture の使い回しで残った記録の消し忘れ、G3 の判定に撤去の対象自身を入れていた（G3 は一緒に外す子孫の文。対象自身の実体は (iv)）、O15 の所要を完了の前に測っていた、O12 の台帳の観測の不足。
- 2 回目: 直した 7 本だけを両側で流し、7/7 通過（`w0-ops-default-2`・`w0-ops-control-2`）。候補に残った赤は O9 と O12f で、どちらも期待を変えずに残した。
- W0 の出口: `SampleGame.Tests` の test 1 本で始めと終わりの印が付いた（`w0-mark-2`）。6 本が段を中核から始めて終わった（`w0-six-1`。期待は 2 本が通過、4 本が失敗。失敗は O7 の G3、O8a の `G4_cleanup_pairs`、O8e の `no_instance_left` と、前の test の行を持ち越した O8c。この後の `w0-ops-default` で残ったのは O7 だけで、上の 1 回目で直した。間の直しは commit していないので、中身は後から確かめられない）。`w0-mark-1` は worktree の package の取得漏れで compile できず、数えない。

**道具が誤りを拾う事。** 配線を 3 通りに壊した捨ての patch（commit しない）で、名指しの test を 1 件ずつ流し、3 つとも赤になった（head `cc731cab`）。

| run | 壊した所 | 赤になった test |
|---|---|---|
| `tool-a` | `Remove` の入口の分岐を消し、旧い手順へ入れる | `O8a_EverythingSynchronous` |
| `tool-b` | 実体の unload を ViewOut の段の前に動かす | `O7_SiblingsLeaveTogether`（G3） |
| `tool-c` | 枠を返す時に `_currentScenes` の写しから外さない | `UnloadScene_StableScene_RemovesAndDisposes`（既存の test） |

**W1（配線の正しさ）。** 台本 457 件（手書き 67、`default` の探索から作り直した 389、台本の数の検査 1）を `default` で流した。

- 結果（`w1-3`、凍結 head）: 456 件通過、1 件失敗。答えの行 4,104（台本 456 × 9 種類）は、`MATCH` 4,094、`UNVERIFIED` 9、`MISMATCH` 1。失敗は、先に名指しした例外 `release_failed_waits_children` の `quarantine`（左 `[M]`、右 `[]`。歩 16）だけで、答えは前の head の `w1-2` と同じ。
- **未検査として残る物:** 両方が同じ歩で止まった `UNVERIFIED` は `remove_deferred_closes_staged_child` の 1 本。台本に写せなかった遷移の種類は 22（種類の全部は 411）で、どれも「撤去の最後の段（`AfterUnloading` で scope を返す途中）に別の入力が挟まる」形である: シナリオ `single_plain`・`ondemand_exit_plain`・`required_plain`・`chain_plain`・`addchild` のそれぞれで、`Add`・`Remove`（`addchild` は `AddChild` も）が、`ScopeRelease` だけが走っている時と、`OnStabled` も走っている時に来る物。名前の一覧は `KernelWiringGeneratedCases.NotCompared`。
- 1 回目（`w1-1`）は 2 件失敗で、うち 1 件（`demand_lost_in_two_branches` の `outcome`）は配線の誤り。隔離した名前の後ろで待つ世代の結果で、隔離の例外を `SceneEnd.Failure` ではなく `CleanupFailure` に入れていたので、解放の失敗の印（`+RF`）が余分に付いた。`Failure` に入れるように直した。

**W2 の 1 回目と、配線の直し（取り直し 1 回。上限は 2 回）。** head `cc731cab` で一通り流した後、候補だけで落ちた test を code と突き合わせ、中核の規則ではなく配線の誤りを 2 つ見つけた。この 1 回目の数は答えに使わない。

| 直した所 | 直す前 | 直した後に通った test |
|---|---|---|
| 旧い Add の token を、対象の群の締切の後は無視する | 締切の後の取消が、中核の需要を取り下げていた。05「旧い Add の token は、対象の群の締切の後は無視される」に反する | `JoinerToken_…`、`LegacyCancelAfterPoNR_Ignored_InstanceStays` |
| 子孫の新しい要求だけが在る祖先の失敗のログを、回収の後に出す | 回収の前に出していた | 1 本も増えない |

3 本目に疑った `NecessaryChildRequestSucceeds_ParentCompletes` は、直した後も落ちた。原因は配線ではなく、回収が同じ呼び出しの中で終わる事（下の N1）である: 今の Director は撤去の前に 1 フレーム挟むので、test の `Dispose` がログより先に来てログが抑えられる。候補では gate を開けた呼び出しの中で回収とログまで終わる。

**答えに使う run。** 件数は「通過 / 全部」。

| 集合 | 対照 | 候補 | 補足 |
|---|---|---|---|
| R1 `OneStarMaker.Tests.SceneSystem` | 429 / 429 | 349 / 429 | `w2b-ctl-r1`・`w2b-def-r1` |
| R2 Streaming と `SampleGame.Tests` の Scene | 319 / 320 | 307 / 320 | 対照で落ちた 1 件は `StreamingPolicyByteTests.S92ByteExperiment`。対照の 2 回目（`w2b-ctl-r2x`）も落ちたので、比較から外す。Profiler の capture を専用の run だけで取る test である |
| R3 VFX・Update・Input・debug の command | 108 / 108 | 106 / 108 | |
| R5 操作の test（2 回） | 36 / 37、36 / 37 | 35 / 37、35 / 37 | 2 回の答えは、所要の時間のほかは全部同じ |
| 候補だけで落ちた 94 件だけの run | 94 / 94 | 5 / 94 | 順序依存の確認。2 つとも、XML の完成の後に既知の終了 stall で止めた |

- どの run でも、旧い手順へ入った記録（`OLD`）と adapter の誤りの記録（`ERROR`）は 0、始めの印だけで終わりの印が無い test は 0。
- **対照で通り、候補で落ちた test は 94 件**（R1 80、R2 12、R3 2）。
- **流していない test:** `BuildContentDirectoryIntegrationTests`・`EditorSnapshotCandidateIntegrationTests`。Player と実機。全部の EditMode の回帰（全回帰ゲートは適用除外）。

**順序依存。** 別の test が途中で落ちて残した旧い Add の、誰も見ていない例外を、GC が後ろの test の中で出す。今の test の runner はそれを、その時に走っている test の失敗にする。疑わしい 11 件を、1 件だけの filter で候補でもう 1 回流した（`w2b-one-1`〜`w2b-one-11`）。

- **単独では通る。** 主の run で落ちた 5 件: `Capture_ParentAndChild_CopiesManagedSetStatesAndPendingUnloads`・`NecessaryChildFault_FailsParent_SiblingParentRemoved`・`NecessaryChildPreLoadFault_CanceledGrandchildGroupAfterUnloadFails_Reclaimed`・`SubtreeReleaseResult_CrossPhaseFailure_SettledBeforeReturn`・`Switch_Completes_WithSeparatedResult`。1 回目の W2 でだけ落ちた 2 件（`SceneAlreadyInSceneManager_IsReused_WithoutTheLoader`・`SubtreeReleaseResult_StableOnReawaitAndAncestor`）も通った。例外を残した test は、旧い Add を待たないまま落ちた物のどれかで、1 本には絞れていない。
- **単独でも落ちる。** `Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges`（主の run では残っていた例外が先に出て、本来の失敗が見えなかった）と、`Recover_FailedAfterUnload_…`・`Recover_FailedPreUnload_…`・`Recover_FailedUnityUnload_…` の 3 件（180 秒の上限まで進まない。原因は §6.3 の N13）。Q2 の表では、単独の run で見えた原因を書いた。
- 順序依存の 5 件は、Q2 では原因も意味も持たない。候補で通った数にも入れない。

### 6.2 Q1〜Q5 の答え

#### Q1 中核を唯一の寿命判断として、公開面を動かせるか

**答え: 未判定**（owner の決定、2026-12-23。終え方は `部分`）。凍結した §2.5 は、直し残した配線を「Q1 では `未解消` の行にする」とし、§2.4 の (1) は `未解消` が 1 行でも在れば「未判定」とする。表の 12 行目（旧い `UnloadScene` の相手の選び方）は、誤っている adapter の行が書けて、直していない。owner は、この行を文字どおりに読むと決めた。配線を直して W1・W2 を取り直す事はしない（取り直しても、次にする事は変わらない）。

W4 までの担当の答えは「名前つきの追加が要る」だった。その根拠は残る: 配線した Director は、W1 の台本で中核だけの駆動と（名指しの例外と未検査を除いて）一致し、旧い手順へ 1 回も入らずに test を最後まで走らせた。中核の外に残った物のうち、`判断` は 10 行、`口が無い` は 4 行で、どれにも足す入力・効果の名前が付いた。`写せない` は 0 行である。言えるのは「中核で公開面を動かせる所まで確かめた。旧い `UnloadScene` の 1 か所は直していない」までである。

**担当の答えは、O9 の行と、旧い `UnloadScene` の行の読み方で変わる。表の 7 行目・12 行目と、表の下の「別の読み」に、両方の読みと owner の決定を書いた。** `写せない` にしなかった根拠は、run の後に足した、計画に無い測定である。

配線の全部の分岐を読み直して作った表（12・13・17 の区分と 20〜22 の行は W4 で直した）。行の場所は実験の branch の `6be7b089`、`SceneSystem/` の下。

| # | 区分 | 中核の外に残った物 | 場所 | 無くすための入力・効果、または満たせない順 |
|---|---|---|---|---|
| 1 | `判断` | 表示（Show）が開くまで、PreLoad の段の中で待たせる。作られた祖先にも掛ける（D12 の (a)） | `KernelWiring/KernelWiringPort.cs` の `PreLoad`、`SceneDirector.Loading.cs:154` | 段の前に置く「開始の許し」の入力。無いと、段が始まったのに hook は始まっていない状態が中核の事実に見えない |
| 2 | `判断` | 取消済みの token の Add を、`RequestAccepted` を受けた所で取り下げる（D12 の (b)） | `KernelWiringProjection.cs:387` の `AcceptRequest` | `Add` の入力に「取り下げ済み」の属性 |
| 3 | `判断` | 旧い Add の token を、群の締切の後は無視する | `SceneDirector.KernelWiring.cs:124` の `IgnoresWithdraw` | 要求の属性「締切の後の取り下げを無視」。締切の事実は中核に在る（`KernelGuards.PastDeadline`）が、既定の組では実体のロードの開始を記録しない |
| 4 | `判断` | 閉鎖の後に残った `SceneBase` を破棄する（D12 の (d)） | `SceneDirector.KernelWiring.cs:24` の `ReleaseThroughKernel` | 閉鎖の時に、scope の残る個体を返す効果 |
| 5 | `判断` | factory の失敗を PreLoad の失敗にし、`SceneBase` の無い個体の片付けを空で終える（D12 の (c)） | `KernelWiringProjection.cs:189` の `CreateScope` | scope を作る所を、失敗を返せる段にする |
| 6 | `判断` | hook を始めなかった PreLoad の出口を空で終える | `KernelWiringPort.cs:279` の `PreLoadHookStarted` | 段の結果に「始めなかった」を足す。1 と 5 が消えれば要らない |
| 7 | `判断` | 表示（ViewIn）の失敗の後に、登録された View と blocker を戻す人が居ない（O9 の退行） | `UISystem/UICommon.cs:160-201`、中核の `SceneKernel.cs` の `StepDown` | ViewIn の段の中で失敗した時に、adapter が `RemoveUIView` を呼んでから失敗を返せば、今の入力と効果のままで O9 の期待が全部成り立つ（下の補足の測定）。ただし、中核が知らない ViewOut を adapter が始める事になる。無くすための名前: 「表示の失敗の後の戻し」を中核の出口にする規則、または `UICommon.AddUIView` が自分の失敗を自分で戻す（UI Toolkit の側は今もそうしている。`UICommon.cs:379-390`） |
| 8 | `口が無い` | 受理の拒否に理由が無い。親・祖先・隔離の事実を読み直して推す | `SceneDirector.KernelWiring.cs:185` の `RejectReasonOf` | `KernelAddResult` に理由。見限りと隔離の区別（K2a の入力）も同じ口 |
| 9 | `口が無い` | 閉じた後に戻った失敗（`LateFailureRecorded`）が、どの段の物かを運ばない。最後に控えた例外を使う | `KernelWiringFaults.cs:101` の `LastOf` | 効果に段を足す |
| 10 | `口が無い` | 1 回の pump の歩の上限（10,000）を超えると、例外が `Remove` の呼び手へ抜ける。残りは、次に誰かが中核を呼ぶまで進まない。同期に終わる段で子 1,200 の親を外すと、子 200 個体と親が残る（O16） | `Kernel/SceneKernel.cs:31`・`:843` | 残りを自分で次の pump へ送る入力か、上限を個体の数に比例させる規則。05 §5.14「`Remove` は有限の時間で戻る」を、この数では満たさない。次に何か 1 つ API を呼べば続きから最後まで進む（中核だけの試し。§7） |
| 11 | `口が無い` | 診断の `parentReclaim`（親の撤去による回収の予約）と `reserved`（締切の後の需要 0 の予約）に当たる事実。候補では常に偽 | `SceneDirector.KernelWiring.cs:320` | Δ1・Δ5 を採れば、予約そのものが無くなる。採るなら 05 §5.12 の 2 つの項目を消す |
| 12 | `判断` | 旧い `UnloadScene` の相手の選び方。枠を持ち `SceneBase` の在る個体が無ければ、中核の `Remove` を呼ばずに戻る。祖先や前の世代を待つ個体へ届かず、Scene が残る | 同 `:233` の `TryGetHolder` | 「その名前の一番新しい個体を外す」入力。今の入力でも、相手を `FindLatest` で引いて `Remove` を呼べば届く（中核の側だけ確かめた。§7）。旧い入口を消しても無くなる |
| 13 | `判断` | 旧い `AddScene` の相手が既に Active で、待つ物が無ければ、中核の `Add` を呼ばずに戻る（この要求の需要は中核に残らない） | `SceneDirector.Loading.cs:93`、`SceneDirector.KernelWiring.cs:221` の `IsAlreadyActive` | `KernelAddResult` に「合流した個体は既に Active で、未決着の要求が無い」。在れば、必ず `Add` を呼んでから戻れる。旧い入口を消しても無くなる |
| 14 | `広い写し` | 個体の失敗の例外（自分、必須の子孫、隔離した名前の後ろ）と、部分木の解放の失敗の一覧（D7） | `KernelWiringFaults.cs:37`・`:59`、`SceneDirector.TreeClosure.cs:819`・`:835` | 例外は中核が運ばないので、残る。引く規則は 3 つに限った |
| 15 | `広い写し` | 失敗のログを出す時点と、出すかどうか（子孫に新しい入口の要求が在るか） | `KernelWiringProjection.cs:309`・`:327` | ログの規則を「個体ごとに 1 回」にすれば、1 個体の写しになる |
| 16 | `広い写し` | 遷移の途中かどうか（`HasSceneInTransition`）、診断の写し（`CaptureDebugSnapshot`） | `SceneDirector.cs`、`SceneDirector.KernelWiring.cs:320` | 中核に「途中の個体の数」と、値で読む写し（今の `KernelSnapshot` は表示用の文字列） |
| 17 | `写し` | `SceneState` の遷移、Ready の控え、要求と撤去の結果、要求を作った個体、終わりの通知の種類、`_currentScenes` | `KernelWiringProjection.cs:230`・`:256`・`:446`・`:473`、`SceneDirector.KernelWiring.cs:229`、`SceneDirector.Loading.cs:450` | 残る。どれも 1 個体か 1 要求の値だけを読む |
| 18 | `写し` | 定義の木から子の種類を決める | `KernelWiringPort.cs:70` の `KindOf` | 残る。構築の時に 1 回 |
| 19 | `写し` | W1 に残った不一致（`release_failed_waits_children` の `quarantine`）。中核の側は解放の失敗の時点、Director の側は個体が終わった時点で読む | 台本の比較の道具（§4 の W1 の名指しの例外） | 観測の口の差で、製品の振る舞いの差ではない |
| 20 | `判断` | 旧い `UnloadScene` は、表示（Show）が開くのを待ってから中核の `Remove` を呼ぶ。待つ間に個体が終われば呼ばない | `SceneDirector.Unloading.cs:175-186` | 1 と同じ「開始の許し」を、撤去の段にも置く。旧い入口を消しても無くなる |
| 21 | `広い写し` | 旧い入口の戻り方: `UnloadScene` が即時に戻るか待つか、`AddScene` が後処理へ進むか、どの例外を投げるか（祖先の Ready 前の失敗を読む） | `SceneDirector.KernelWiring.cs:245` の `TryReturnFromUnload`、`SceneDirector.Loading.cs:355`・`:372` | 旧い入口を消せば無くなる |
| 22 | `広い写し` | その名前の最新の個体（同じ名前の世代を全部見る。旧い `AddScene` が先発か合流者かを選ぶ） | `SceneDirector.KernelWiring.cs:159` の `FindLatest` | 名前から最新の個体を読む口 |

- 担当の読みでは `未解消` の行は 0（owner の決定の読みでは、12 行目の 1 行）。`SceneState` の遷移の拒否は 0。`判断` と `口が無い` の 14 行には、無くすための名前が付いた。
- 12・13・20・21 は、旧い入口（`AddScene`・`UnloadScene`・`SwitchScene`・`BeginAdd`・`BeginUnload`）のためだけに在る。旧い入口の製品の呼び手は `AbstractApplicationInitializer.cs` の 7 か所と Editor の検証 probe だけで、Game の製品の code は使っていない。

**補足の測定（計画に無い。凍結 head の答えには入れない）。** 配線の `KernelStage.ViewIn` の 1 か所に、失敗したら `RemoveUIView` を呼んで投げ直す patch を当て、2 つだけ流した。commit せず、流した後に戻した。

- O9 は 7 つの単位が全部通った（`exp-o9-ops`）。
- W1 は 457 件中 421 件通過、36 件失敗（`exp-o9-w1`）。1 件は名指しの例外で、残りの 35 件は、どれも最初の不一致が、表示に失敗した個体の余分な `ViewOut` が段の列に出た所だった。中核が知らない片付けを adapter が始めている事が、そのまま見えている。うち 2 件（`kw_required_004`・`kw_required_049`）では、親の ViewOut が、まだ表示されている必須の子の ViewOut より先に走った。既存の test は、この patch では流していない。

**別の読み。** 凍結した §2.4 は、`写せない` を「今の入力と効果をどう使っても契約を満たせない具体的な順を書けた時だけ」とし、答えの表では「`Δ の外` の退行（O9 など）を直すための規則も『済まない』に入る」とする。

| 行 | この文書の読み | 別の読み |
|---|---|---|
| 7（O9） | 今の入力と効果で満たせる使い方が 1 つ在るので、`写せない` の条件を満たさない | O9 を中核の規則の変更（表示の失敗の後に ViewOut を要求する）で直すと決めるなら、規則を変える行になり、答えは **「済まない」**。その時は、Δ の採否の前に program §1 の目的へ戻る |
| 12（旧い `UnloadScene`） | 中核の今の `Remove` で外せると中核だけの試しで確かめたので、根拠の書ける `判断`。§2.4 の (1) は `未解消` を「どれとも根拠を書けない」行としている | §2.4 の (2) では、誤っている adapter の行が書けるので `配線` で、直していないから `配線（未修正）`。§2.5 は、直し残しを「Q1 では `未解消` の行にする」とする。文字どおり当てれば答えは **「未判定」**、終え方は `部分`。`完了` にするには、`TryGetHolder` の 1 か所を直して W1 と W2 を取り直す（取り直しは残り 1 回） |

W4 の推奨は、どちらも「この文書の読み」の側である。12 で残る不確かさは配線の側だけで、取り直しても、次にする事（中核の口を足すスライスと、旧い入口の扱いを決める事）は変わらない。ただし 12 は凍結した文どうしが割れているので、担当では決めず owner に返した。

**owner の決定（2026-12-23）。** 7 行目は「この文書の読み」: 中核の規則は変えず、`UICommon.AddUIView` が自分の失敗を自分で戻す形を第一候補にする（§6.3 の「O9 の直し方」）。12 行目は「別の読み」: 凍結した判定の基準を文字どおり当て、Q1 は `未判定`、終え方は `部分`。`TryGetHolder` を直した取り直しはしない。

どの読みでも、本配線の前に直す物の一覧は同じである。元は 10 行目（O16）にも「済まない」の読みを並べていたが、続きから進める事が分かったので外した（§7）。

#### Q2 既存の test がどう変わるか

対照で通り候補で落ちた 94 件（method で 84 本）を、落ちた言明・その後ろの言明・code を読んで分けた。

- **意味:** `未確認` 85 件、順序依存 5 件、`test だけの書き直し` 2 件、`契約の変更` 2 件。
- **`契約の変更` と言い切れたのは 2 本だけである。** 残りの多くは Δ1 の書き直しだが、落ちた言明の後ろに「残らない」「次の世代が始まれる」などの保証（G）の言明が在り、落ちた後は走らない。run の後で test を書き換えて確かめてはいないので、`未確認` のままにする。同じ保証は操作の test（Q3）で別に見た。
- **`退行` と書いた test は無い。** 退行は操作の test で 1 つ見つかった（O9）。既存の test に、View の登録の後に ViewIn が失敗する形は無い。

引用する 05（`05-scene.md`）の文:

| 記号 | 文 |
|---|---|
| 文 a | §5.14「需要が 0 になった世代は、締切の前なら取消の掃除で終わり（`Withdrawn`）、後なら Ready まで進めてから Framework が撤去する。撤去の開始までに新しい需要が来れば撤去しない。」 |
| 文 c | §5.14「保留の消費は個体の Ready。締切の後のロード中の個体への撤去は保留になり、その個体の Ready の直後に Director が撤去を始める。」 |
| 文 d | §5.14 の順の (i)「部分木のロード中の世代が全部 Active か終わりになるまで待つ（drain）。……締切の後の世代は Unity のロードと `OnLoaded` を経て Active に入る。」 |
| 文 e | §5.14「閉じ始めの時点でロード中だった世代は Ready に達しない。Active に入った所で親の撤去に外され……」 |
| 文 f | §5.14「親が Active でない時に受理した子の生成は、親の `OnStabled` が戻るまで待つ（名前だけの Add の祖先の自動生成と同じ順）。」 |
| 文 g | §5.14「旧い `UnloadScene` / `BeginUnload` は、ロード中の相手で即時に戻る（窓の中は取消を頼み、外は保留を立てる）。」 |
| 文 h | §5.14「旧い `AddScene` は……保留で撤去が始まったらその終わりまで待つ。」 |
| 文 i | §5.12「`PreLoading` / `PreUnloading` の通知は実際の遷移より前に出る。」 |

`Δ の外` の規則の記号は §6.3 の下の表。印の `内部の口` は、`InternalsVisibleTo` で Director の中を読む test。

| test | 原因 | 意味 | 印 | 後ろの言明・補足 |
|---|---|---|---|---|
| `SceneDemandTests.MutualDemand_BothWithdrawnBeforePoNR_BothCleaned` | `Δ の外`（N2） | `未確認` | — | 後ろに P・N の旧い `Ended` が残る（G4） |
| `SceneDemandTests.NecessaryChildRequestSucceeds_ParentCompletes` | `Δ の外`（N1） | `test だけの書き直し` | — | 下の「配線の直し」の 3 本目。`fail` の枝は最後の周で、後ろは P・N の終わりの理由だけ。落ちたのは test が待っていないログ 1 行で、投げた例外・回収・理由は対照と同じ順まで進んだ。製品の利用側に、`Dispose` をログより先に呼ぶ code は無い |
| `SceneDemandTests.NecessaryGroup_WithdrawDuringParentUnityLoad_ReadyThenWithdrawn` | `Δ1` | `契約の変更` | — | 後ろは N の理由 `Withdrawn`（同じ）と、Ready に達した事・取消の掃除を通らない事（同じ文の書き直し）だけ。G に触れる物は無い。文 a |
| `SceneDemandTests.PendingUnload_ConsumedAtReady_AutoCreatedAncestor` | `Δ1` | `未確認` | — | 後ろに `ContainsScene` 偽（G2）。文 c |
| `SceneDemandTests.PendingUnload_ConsumedAtReady_IncrementalChild` | `Δ1` | `未確認` | — | 後ろに `ContainsScene` 偽（G2）。文 c |
| `SceneDemandTests.RemoveLoading_AfterPoNR_WaitsEnded` | `Δ1` | `未確認` | — | 後ろに要求が Ready（文 c）と `ContainsScene` 偽（G2） |
| `SceneDemandTests.ReservedAncestor_NameOnlyChildAdd_LiftsReservation` | `Δ1`・Δ4 の場面 | `未確認` | — | 落ちたのは `Rejected(ParentLeaving)`（G1 の理由つき決着）。後ろに P・C が生き残る言明（文 a の後半） |
| `SceneDemandTests.SharedAncestor_WithdrawOneCell_KeepsAncestorAndOther` | `Δ7` | `未確認` | — | 落ちたのは「Season のロード中に Cell_A が PreLoad 中」という組み立て。後ろに Cell_A が残らない（G2）、Season が終わらない |
| `SceneDemandTests.SharedAncestorLoadStartedByOther_NotCanceled` | `Δ7` | `未確認` | — | 同じ組み立て。後ろに CellA が残らない（G2） |
| `SceneDemandTests.SoleWithdraw_AfterPoNR_ReadyThenRemoved` | `Δ1` | `未確認` | — | 後ろに旧い `Ended` と `ContainsScene` 偽（G2・G4）。文 a |
| `SceneDemandTests.WithdrawAfterPoNR_NewAddBeforeReady_KeepsInstance` | `Δ1`・Δ4 の場面 | `未確認` | — | 後ろに「同じ個体が残り、unload 0 回」（文 a の後半）。次の世代は Ready に達する（O3 で両側とも満たす） |
| `SceneDirectorCancellationTests.UnloadCancellation_RecordsSeparateFailedJoinAndCancelRequest` | `測らない` の telemetry（配線が span を書かない） | `未確認` | `測らない` | 候補の観測が無いので言えない |
| `SceneDirectorCancellationTests.UnloadScene_AfterPNR_RegistersPendingUnload` | `Δ1` | `未確認` | `内部の口` | 後ろに `ContainsScene` 偽（G2）。文 c |
| `SceneDirectorConcurrentAddSceneTests.Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges` | `配線（未修正）`（旧い `UnloadScene` の相手の選び方。Q1 の 12）、`Δ7`（届かない窓を広げる） | `未確認` | — | **旧い `UnloadScene` が、祖先を待つ CellB へ届かず、CellB が Stable のまま残る。** 後ろに World が Stable（同じ）。文 g を破る |
| `SceneDirectorContentLoaderTests.DeclaredSnapshotScene_CanceledInPreLoad_IsCleanedUpThroughTheRegistryOnly` | `Δ の外`（N3） | `未確認` | — | 後ろに複製を離さない・`ContainsScene` 偽（G2） |
| `SceneDirectorDebugSnapshotTests.Capture_DuringCancelCleanup_ShowsLoadCanceled` | `Δ の外`（N3） | `未確認` | — | 写しを unload の中で取る test。後ろに `ContainsScene` 偽と空の写し（G2） |
| `SceneDirectorDebugSnapshotTests.Capture_ParentAndChild_CopiesManagedSetStatesAndPendingUnloads` | 順序依存 | — | — | 下の表 |
| `SceneDirectorFailedLoadCleanupTests.Recover_ChildPreUnloadHookFails_RemovesWholeGroup` | `Δ1` | `未確認` | `内部の口` | 後ろに群の全部が残らない言明（G2・G7） |
| `SceneDirectorFailedLoadCleanupTests.Recover_FailedAfterUnload_LoggedAndRemoved_AllowsReAdd` | `Δ の外`（N13） | `未確認` | — | 停止ではない: test が ViewIn の gate を握ったまま、撤去の片付けの始まりを待つ。中核は ViewIn の戻りの後に撤去を始める。gate を開けば進む。後ろに Add の例外・残らない言明・再 Add（G2・G7）。主の run では、残っていた例外が先に出た |
| `SceneDirectorFailedLoadCleanupTests.Recover_FailedPreUnload_LoggedAndRemoved_AllowsReAdd` | `Δ の外`（N13） | `未確認` | — | 同上 |
| `SceneDirectorFailedLoadCleanupTests.Recover_FailedUnityUnload_QuarantinesName` | `Δ の外`（N13） | `未確認` | — | 同じ形（unload の始まりを待つ）。後ろに隔離と再 Add の拒否（G7）。O10 は両側とも満たす |
| `SceneDirectorFailedLoadCleanupTests.Recover_PreUnloadHookFails_RemovesAndLogsHookOnce` | `Δ1` | `未確認` | `内部の口` | 後ろに元の例外と、残らない言明（G1・G7） |
| `SceneDirectorFailedLoadCleanupTests.UnloadScene_DuringFailedAdd_DoesNotLeavePending` | `Δ1` | `未確認` | — | 落ちたのは「旧い Add が投げる」（先に閉じたので失敗に達しない）。後ろに `ContainsScene` 偽（G2） |
| `SceneDirectorSceneScopedAssetLoadTests.DirectUnloadDuringOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner` | `Δ1` | `未確認` | — | 同じ関数の中の後ろに、unload と `ReleaseScene` の回数・残った所有者（G4・G2）。文 c |
| `SceneDirectorSceneScopedAssetLoadTests.ParentUnloadDuringChildOnLoadedAssetLoad_RunsOnceAfterStable_AndLeavesNoOwner` | `Δ5` | `未確認` | — | 同上。文 d・e |
| `SceneDirectorTelemetryTests.DeferredUnloadAndRepeat_AreSeparateRequests` | `Δ1` | `未確認` | `測らない` | 落ちたのは `Deferred` の段の名前（旧い unload の span は残る）。後ろに `ContainsScene` 偽（G2） |
| `SceneDirectorTelemetryTests.HideInFinallyFailure_StopsBeforeLinkedTokenDisposal` | `Δ の外`（N4） | `test だけの書き直し` | `内部の口` | 後ろに言明は無い。終わった Add の hook の token が、外の token の取消を後から受けるかを見ている。05 に無い。製品の hook は token を hook の後へ持ち出していない |
| `SceneDirectorTelemetryTests.LifecycleTelemetry_ReportsPhasesAndOutcomes` | `測らない` の telemetry（配線が span を書かない） | `未確認` | `測らない` | 候補の観測が無いので言えない |
| `SceneDirectorTelemetryTests.StableMarkerBindsExactInstanceBeforeReady` | `測らない` の telemetry（配線が span を書かない） | `未確認` | `測らない` | 後ろに親の撤去と決着の言明が在る（G1・G2） |
| `SceneDirectorTransitionTests.SwitchScene_FromOwnOnStabled_ThenHookThrows_Returns` | `Δ1` | `未確認` | — | 落ちたのは「自分の Ready まで旧い側が外れず、次の Add が始まらない」。後ろに決着・Hide 1 回・次の遷移の受理（G1） |
| `SceneEventIdentityTests.Events_CarryInstance_SequenceMonotonic` | `測らない` の telemetry（配線が span を書かない） | `未確認` | `測らない` | 候補の観測が無いので言えない |
| `SceneFailureReclaimTests.AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady` | `Δ7` | `未確認` | — | 落ちた記録は「待っていたログが出ない」だけで、先に落ちた組み立て（Season の実体のロードの前に Cell_A が PreLoad 中）を `LogAssert` が覆った。後ろに Season が残り Cell_A が残らない（G1・G2） |
| `SceneFailureReclaimTests.DeferredRemoveReleaseFailure_FirstRemoveFails` | `Δ1` | `未確認` | — | 落ちたのは要求が Ready で決着する事。後ろに解放の失敗の決着（G7）。O10 の (a)(b) は両側とも満たす |
| `SceneFailureReclaimTests.NecessaryChildFault_FailsParent_SiblingParentRemoved` | 順序依存 | — | — | 下の表 |
| `SceneFailureReclaimTests.NecessaryChildPreLoadFault_CanceledGrandchildGroupAfterUnloadFails_Reclaimed` | 順序依存 | — | — | 下の表 |
| `SceneFailureReclaimTests.NestedLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes` | `Δ の外`（N5） | `未確認` | — | 後ろに unload 1 回・残らない言明（G2・G4） |
| `SceneFailureReclaimTests.NestedLoadedFault_FaultsOnTwoLevels_ReclaimCompletes` | `Δ の外`（N5） | `未確認` | — | 同上 |
| `SceneFailureReclaimTests.RecreatedNecessaryChildFault_KeepsReadyParent` | `不明`（読み口 `GroupMemberCount` に当たる事実が中核に無く、0 を返す） | `未確認` | `内部の口` | 後ろに P が残る・作り直しの決着（G1） |
| `SceneFailureReclaimTests.RootLoadedFault_ChildPreUnloadFaultOnce_ReclaimCompletes` | `Δ の外`（N6） | `未確認` | — | 後ろに `OnPreUnLoaded` 1 回・残らない言明（G2・G4） |
| `SceneFailureReclaimTests.RootLoadedFault_LoadingIncrementalChildPreUnloadFails_RemovedOnce` | `Δ の外`（N7） | `未確認` | — | 落ちたのは、論理に入っていない子の `OnPreUnLoaded` の例外のログ。後ろに unload 1 回・残らない言明（G2） |
| `SceneFailureReclaimTests.UserRemoveOfIncrementalChild_ParentFailsMidway_KeepsNormalHookHandling` | `Δ の外`（N8） | `未確認` | — | 停止ではない: test が子の hook を握ったまま、旧い Add の戻りを待つ。中核の旧い Add は子の終わりを待つ。後ろに Remove の決着と回数（G2・G4） |
| `SceneInstanceContractTests.Dispose_ClosesSupersededUnregisteredGeneration` | `不明`（読み口 `LiveGenerationCount` に当たる事実が中核に無く、0 を返す） | `未確認` | `内部の口` | 後ろに閉鎖の決着（G10）。O12a〜d は両側とも満たす |
| `SceneInstanceContractTests.ReadyNotification_Reentry` | `Δ1` | `未確認` | — | 落ちたのは (b)「需要 0 でも Ready の通知が来る」。後ろに次の世代・決着（G1・G6） |
| `SceneInstanceContractTests.StabledRemovesOwnAncestor_NotReady` | `Δ の外`（N1） | `未確認` | — | Root の撤去が同じ呼び出しの中で終わるので、旧い Add は閉じ始めの途中を見ず、次の世代を作る（段の数 40 = 2 世代分）。後ろに Root・Child が残らない（G2） |
| `SceneLegacyCompatTests.NameOnlyAdd_ChildStartsAfterAncestorStabled` | `Δ7` | `契約の変更` | — | 祖先が Active になれば、`OnStabled` の戻りを待たずに子が始まる。後ろは C が Stable・ロード 1 回だけ。G に触れる物は無い。文 f |
| `SceneLegacyCompatTests.PendingInstance_AfterTaskAndHideRunAfterRemovalStarts` | `Δ1` | `未確認` | `内部の口` | 後ろに旧い Add の戻りと `ContainsScene` 偽（G2）。文 h |
| `SceneLegacyCompatTests.UnloadDuringAncestorLoad_CancelsInWindow` | `Δ7` | `未確認` | — | 落ちたのは「祖先のロード中に対象が既に PreLoad を終えている」組み立て。後ろに掃除 1 回・祖先の終わり（G4） |
| `SceneOperationBoundaryTests.DisposeDuringHooks_BlocksFurtherTransitions` | `Δ の外`（N9） | `未確認` | `内部の口` | 落ちたのは、`PreLoading` の通知の中の `Dispose` の後の `State`（中核は遷移の後に通知する）。後ろに閉鎖の後の解放（G10） |
| `SceneOperationBoundaryTests.OnDemandChild_JoinsEndsAndReenters` | `Δ1` | `未確認` | `内部の口` | 後ろに合流・終わり・次の世代（G2・G6） |
| `SceneOperationTests.ParentOwnsChild_DuplicateUnloadJoins` | `Δ の外`（N9） | `未確認` | `内部の口` | 落ちたのは「子の通知の中で出した旧い Unload が、親の撤去に合流して待つ」。候補では戻りが先。後ろに unload・hook・通知が 1 回（G4） |
| `SceneOperationTests.ReentrantRemoval_KeepsSuccessorPendingUnload` | `配線（未修正）`（Q1 の 12）、`Δ の外`（N10）、`Δ1` | `未確認` | `内部の口` | 後ろに次の世代が外れる言明（G2）。旧い Unload が次の世代へ届かない。落ちた言明は `HasPendingUnload` も読むので、届くように直しても落ちる見込み（保留が無くなる。Δ1） |
| `SceneOperationTests.Reentry_DoesNotAdoptOldTarget` | `配線（未修正）`（Q1 の 12）、`Δ の外`（N10） | `未確認` | — | 次の世代が Stable のまま残り、出した旧い Unload が届いていない。後ろに次の世代の終わり（G2） |
| `SceneOperationTests.StabledFault_RetainsTargetUntilRemoval` | `Δ1` | `未確認` | — | 旧い `Ended` が `CancelCleanedUp`（論理の段の前に外れた）。後ろに外した通知の数（G4） |
| `SceneRemovalFailureTests.CleanupFaults_CancelCleanup_ContinueLoggedOnce` | `Δ の外`（N4） | `未確認` | — | 落ちたのは 2 つのログの順（取消の callback と `OnAfterUnLoaded`）。後ろに D・P が残らない（G2・G7） |
| `SceneRemovalFailureTests.SubtreeReleaseResult_CrossPhaseFailure_SettledBeforeReturn` | 順序依存 | — | — | 下の表 |
| `SceneRemovedLoadFailureTests.LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges` | `不明`（`LiveGenerationCount`） | `未確認` | `内部の口` | 後ろに Δ1 の言明と残数（G2） |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_NoFault_ReachesReadyThenRemoved`（6 件） | `不明`（`LiveGenerationCount`） | `未確認` | `内部の口` | 後ろに Δ1 の言明（Ready に達してから外れる）と残数（G2） |
| `SceneRemovedLoadFailureTests.Remove_DuringLoad_ThenOwnOnStabledThrows_Converges`（6 件） | `不明`（`LiveGenerationCount`） | `未確認` | `内部の口` | 後ろに Δ1 の言明と残数（G2） |
| `ScenesDebugCommandHandlerTests.Handler_PendingUnloadAfterPointOfNoReturn_IsMarkedOnlyOnThatRow` | `Δ1` | `未確認` | `内部の口` | 後ろに `osm.scenes` の写しから消える言明（G2） |
| `SceneTransitionsTests.Switch_Completes_WithSeparatedResult` | 順序依存 | — | — | 下の表 |
| `SceneTransitionsTests.Switch_FromOwnOnStabled_ThenHookThrows_ResultIsTerminal` | `Δ1` | `未確認` | — | `SwitchScene_FromOwnOnStabled_…` と同じ形。後ろに決着・Busy 解除（G1） |
| `SceneTransitionsTests.TransitionChain_ResultShape_ExitsAfterReady` | `Δ の外`（N1） | `未確認` | — | `Add` の呼び出しの中で遷移と `In` の撤去まで終わり、その後の `Find("In")` が null。遷移の結果・順・Ready の先行の言明は通っている。後ろに Title が使える（G1） |
| `SceneTreeClosureTests.LateActiveChild_StabledAwaitsParentRemoval_Converges` | `Δ5` | `未確認` | — | 落ちたのは「閉じた後に子の `OnStabled` が始まる」。後ろに決着と残数（G2）。文 e |
| `SceneTreeClosureTests.ParentRemove_ChildFailsAfterDeadline_ReclaimEndsChild` | `Δ1`・`Δ5` | `未確認` | — | 落ちたのは余分な Error のログ（閉じた後に戻った失敗を中核が `LateFailureRecorded` で出し、配線がログする）。後ろに unload 1 回・残らない言明（G2・G4） |
| `SceneTreeClosureTests.ParentRemove_ConsumesChildPendingUnloadOnce` | `Δ1` | `未確認` | `内部の口` | 後ろに順と unload 1 回（G2・G4） |
| `SceneTreeClosureTests.ParentRemove_WaitsChild_LineageOnlyAdmission` | `Δ の外`（N11） | `未確認` | `内部の口` | 後ろに子の終わりと残数（G2・G8） |
| `SceneTreeClosureTests.ReservedChildReadyEvent_RejectsGrandchildUnderUnmarkedParent` | `Δ1` | `未確認` | — | 落ちたのは「需要 0 の C にも Ready の通知が来る」。後ろに閉じた親の下の拒否（G8） |
| `SceneTreeClosureTests.StuckDrain_SnapshotShowsSubtreeAndReservations` | `Δ5` | `未確認` | `内部の口` | 落ちたのは診断の `parentReclaim`（中核に当たる事実が無い）。後ろに drain の後の写しと隔離（G2・G7） |
| `SceneUpdateActivationGateTests.ReleaseFailed_OnCancelCleanup_DoesNotBlockOtherScenesActivation` | `Δ の外`（N3） | `未確認` | — | unload を呼ばないので、注入した unload の例外が起きない。後ろに他の Scene の活性化（G11） |
| `SceneUpdateActivationGateTests.Removal_ViewOutInProgress_KeepsGateClosed` | `Δ の外`（N12） | `未確認` | `内部の口` | 後ろに撤去の決着（G2）。gate が閉じている言明は通っている |
| `SceneStreamingBackendTests.RequestAdd_AfterParentClosing_IsRejectedAndObserved` | `測らない` の telemetry（配線が span を書かない） | `未確認` | `測らない` | 後ろに拒否と、閉じた親の下に作らない言明（G8） |
| `SceneStreamingBackendTests.RequestRemove_WritesVerboseUnloadSpan` | `測らない` の telemetry（配線が span を書かない） | `未確認` | `測らない` | 後ろに `ContainsScene` 偽（G2） |
| `StreamingIntegrationTests.Backend_RequestAdd_PropagatesPriorityAndVerboseTelemetry` | `測らない` の telemetry（配線が span を書かない） | `未確認` | `測らない` | 後ろに `ContainsScene` 偽（G2） |
| `StreamingIntegrationTests.PendingUnload_CellStabilizes_ThenAutoUnloads` | `Δ1` | `未確認` | `内部の口` | 後ろに `ContainsScene` 偽（G2）。文 c |
| `DistanceBranchClosureTests.CloseAtPreLoaded_ReclaimsDespiteIgnoredCancel` | `Δ の外`（N8） | `未確認` | — | 停止ではない: test が Lighting の unload の gate を握ったまま、取消した子の終わりを待つ。gate を開けば進む。後ろに言明は無いが、落ちた言明が子の終わり（G2） |
| `DistanceBranchClosureTests.CloseAtPreLoaded_StabledCancel_ReclaimsChild` | `Δ の外`（N8） | `未確認` | — | 同上 |
| `DistanceBranchClosureTests.CloseDuringPreLoadingEvent_ReclaimsOnlySelectedChild` | `Δ の外`（N8） | `未確認` | — | 同上 |
| `DistanceSeasonIntegrationTests.DeferredRemove_SwitchesWithoutReentry` | `Δ1` | `未確認` | `内部の口` | 後ろに旧い枝の残り 0・新しい枝の到達（G2・G6） |
| `DistanceSeasonIntegrationTests.ParentExit_WaitsForLoadingCell` | `Δ5` | `未確認` | — | 落ちたのは `Removed` の通知の数（論理の前に外れた子は `CancelCleanedUp`）。後ろに枝の残り 0（G2） |
| `DistanceSeasonIntegrationTests.RepeatedVisits_KeepOnlyLiveTargets` | `Δ1` | `未確認` | `内部の口` | 後ろに往復ごとの残り（G2） |
| `MajorEventDriverTests.CompletionDuringLoading_EndsAndUnloadsOnce` | `Δ1` | `未確認` | — | 落ちたのは「ロード中に外した Event が Ready に達する」。後ろに unload 1 回と `Idle`（G2） |
| `MajorEventDriverTests.TerminalDuringLoading_ReturnsToIdleOnlyAfterAddEnds` | `Δ1` | `未確認` | — | 同じ形。後ろに終わりの後の再受理（G2・G6） |
| `VfxSystemSceneDirectorTests.CancelDuringPreLoad_DestroysAtLoadCanceled` | `Δ の外`（N3） | `未確認` | — | unload の時点で effect の数を読む test で、unload が無いので表に無い。後ろに effect を 1 回壊す言明（G9）。O11b は両側とも満たす |
| `SeasonMajorEventPlayTests.SessionUnloadDuringEventLoad_EventEndsAfterPending_AndRequestsAreRejected` | `Δ5` | `未確認` | — | 落ちたのは「Season の unload が Event のロードを待つ間に始まらない」。後ろに Event の終わりと拒否（G2・G8） |

**数えなかった通過。** 候補で通った 762 件のうち、段を 1 つも始めなかった 429 件と、中核に当たる事実の無い読み口（D11）を呼んだ 104 件は「候補で通った」に数えない。残りの 229 件が、中核の上で段を走らせて通った test である。

**段を始めた数が 0 の test（429 件）。** class の名前だけの物は、その class の全部。
- class の全部: `CameraFocusProviderTests`（4）、`CameraStreamingFocusAdapterTests`（3）、`CellCompanionPolicyTests`（40）、`FlyControllerTeleportTests`（1）、`FrameworkDebugCommandsTests`（5）、`InputManagerTests`（12）、`PlayerWorldReadySequenceTests`（3）、`S92ByteRecordTests`（21）、`SceneBaseAttachedAssetTests`（7）、`SceneDemandPolicyTests`（23）、`SceneFlowTests`（6）、`SceneLifecycleManagerTests`（30）、`SceneTransitionsBoundaryTests`（3）、`SceneVariantForwardingTests`（6）、`SceneVolumeQueryTests`（4）、`ScenesDebugCommandFormatTests`（4）、`SeasonCandidateSelectionTests`（5）、`SessionWorldStreamingDriverTests`（2）、`StreamingBenchmarkBackendTests`（28）、`StreamingBenchmarkMetricsTests`（28）、`StreamingBenchmarkRunnerTests`（7）、`StreamingCandidateSetTests`（8）、`StreamingObservationTests`（9）、`StreamingPolicyGuardTests`（12）、`StreamingPolicyMeasurementTests`（8）、`SubtreeDrainTests`（10）、`TelemetryLevelResolverTests`（7）、`UpdateSystemHostTests`（1）、`VfxGraphBackendPlayTests`（20）、`VfxGraphRenderPlayTests`（1）、`VfxSceneRenderPlayTests`（1）、`VfxSystemOwnerTests`（45）、`WorldCellCatalogTests`（4）、`WorldStreamingControllerMultiFocusTests`（3）、`WorldStreamingControllerTests`（11）
- `CellSceneTests`: `Companion_OrphanOrNonStreamingParent_Throws`、`Companion_QualifiedUnknownRoleWithStreamingParent_SucceedsWithoutUIView`、`Constructor_NonStreamingResource_Throws`、`Constructor_QualifiedOpaqueIdentityAndStreamingFlag_Succeeds`、`DemoCell_LoadedWithAuthoredRoot_Succeeds`、`DemoCell_LoadedWithoutAuthoredRoot_Throws`
- `MajorEventDriverTests`: `Admit_RejectsWithReason`（9）、`Admit_SeasonNotLoaded_CombinedOrder`（2）、`Admit_StopBranchAndSeasonOutrankDriverState`（15）
- `ReadyFirstTransitionTests`: `Procedure_ReferencesOnlyPublicSceneContract`
- `SceneDirectorContentLoaderTests`: `LoaderWithoutContentDirectoryMode_IsRejected`、`Record_ForNullOrUnknownId_IsNull`
- `SceneDirectorDebugSnapshotTests`: `Capture_EmptyDirector_IsEmpty`、`Snapshot_ExposedLists_CannotBeRewrittenFromOutside`
- `SceneDirectorGuardTests`: `UnloadScene_NonexistentScene_NoOp`
- `SceneDirectorTelemetryTests`: `AdvancingClock_TriggersAlertWhenFinishIsReached`、`SceneTelemetry_WritesLifecycleWithoutInventedFlatValues`
- `SceneDirectorTransitionTests`: `GoBack_WithEmptyHistory_ThrowsInvalidOperationException`、`SwitchScene_AfterClose_ThrowsObjectDisposed`、`SwitchScene_StreamByDistanceCandidate_RejectsWithEmptyVolume`
- `SceneInstanceContractTests`: `Dispose_BeforeRegistration_NoReady`
- `SceneStreamingBackendTests`: `AddTerminationFollowsTypedOutcome`
- `SceneTransitionsTests`: `GoBack_EmptyHistory_IsRejected`、`Switch_StreamByDistanceTo_Throws`

**D11 の読み口が呼ばれた記録が在る test（104 件）。**
- `DistanceBranchClosureTests`: `Closed_RejectsSameSeasonBeforeNoOp`、`CloseDuringFactory_RejectsLateRegistration`、`DisposeBeforeRequestReturns_FailsSwitch`
- `DistanceSeasonIntegrationTests`: `CanceledAfterSeasonReady_NextRequestRemovesSeasonFirst`、`CanceledSwitch_ReentryWaitsForOldBranch`、`CompanionAdd_AfterCellReentry_IsRejected`、`CompanionDriver_OldBranch_DoesNotIssueToNextBranch`、`OldBranchDistanceAdd_AfterSameSeasonReentry_IsRejected`、`OldBranchDistanceRemove_DoesNotRemoveNextBranchCell`、`OriginFailure_RemovesSeasonSubtreeOnce`、`OriginFailureWithSeasonReleaseFailure_DoesNotIssueNextSeason`、`OriginReturnsAsDistanceCell_WaitsForSecondLifetime`、`SameSeasonReentry_OldBranchBackend_DoesNotReachNextSeason`、`SeasonSwitch_CanceledWaitThenReleaseFailure_DoesNotIssueNext`、`SeasonSwitch_SingleRemove_DrainsBranch`、`SeasonSwitch_WithCompanionAndEvent_DrainsBranch`、`SessionExit_LateCellAdd_DoesNotRecreateBranch`、`StopAfterSeasonReady_DoesNotIssueOriginOrStartDrivers`、`StopInCompanionStart_DoesNotStartDistanceDriver`、`StopInSeasonReady_RejectsMajorEventAfterStop`、`StopInWorldReadyContinuation_DoesNotStartDrivers`、`StopReenteredDuringTick_BlocksRemainingCellAdds`
- `SceneBoundChildTests`: `BoundAdd_RejectedAfterParentClosingOrEnded`、`NameOnlyAdd_ClosingParent_NoRecreateNoResidue`、`NecessaryChild_WaitServiceInContinuation`、`OnDemandChildDuringParentInitializing_WaitServiceInHook`
- `SceneDemandTests`: `IncrementalChild_KeptWhileParentAlive`、`NecessaryChildDirectAdd_Withdrawn_ParentKeepsChild`、`PendingUnload_NecessaryChild_RemovedAfterParentReady`、`RemoveLoading_BeforePoNR_WaitsEnded`、`WithdrawOneOfTwo_OtherGetsReady`、`WithdrawOneOfTwo_ReversedOrder_OtherGetsReady`
- `SceneDirectorCancellationTests`: `PendingUnload_ClearedOnCancelCleanup`、`UnloadScene_AfterPreLoadNonCancellationException_DoesNotThrow`
- `SceneDirectorDebugSnapshotTests`: `Capture_Repeated_DoesNotChangeStateOrEmitEvents`
- `SceneDirectorFailedLoadCleanupTests`: `AddScene_ChildPreLoadFails_WaitsSibling_ThenCleansBoth`、`AddScene_OnLoadedException_RemovesScene_AndAllowsReAdd`、`AddScene_StabledException_KeepsStableScene_WithoutPending`、`AddScene_ViewInException_RemovesInitializingScene_AndAllowsReAdd`、`IncrementalChild_LoadException_CleansChild_KeepsParent`、`UnloadScene_DuringInitializing_RemovesScene_AndAllowsReAdd`
- `SceneFailureReclaimTests`: `IncrementalChildFault_DoesNotFailParent`、`IncrementalChildPreLoadFault_DoesNotFailParent`、`RootLoadedFault_LoadingIncrementalChild_ReclaimedAfterItsLoad`、`RootStabledFault_ChildReleaseFails_ChildQuarantinedNotRetried`
- `SceneInstanceContractTests`: `AddDuringUnload_GetsNextGeneration`、`NecessaryChildRemovedBeforeRootReady_WaitsForRoot`、`Ready_AfterStabled_NotAtAdded`
- `SceneLegacyCompatTests`: `AfterOnLoadedTaskFault_RequestFails_InstanceStays`、`LegacyCancelAfterPoNR_Ignored_InstanceStays`、`LegacyJoiner_SharesLeaderPostProcess`、`LegacyUnloadNecessaryChildBeforeRootReady_WaitsForRoot`、`ParentRemovedAfterPreLoad_LegacyThrowsInvalidOperation`、`UnloadNecessaryChildInWindow_GroupContinues`
- `SceneOperationBoundaryTests`: `DisposeDuringAfterUnload_FailsLeader`、`DisposeDuringOldUnload_DoesNotCreateSuccessor`、`DisposeFromStateEvents_StopsFurtherWork`
- `SceneOperationTests`: `FailedParent_ReleasesOnlyUnstartedClaims`
- `SceneRemovalFailureTests`: `NecessaryChildOnly_ParentLoadedFault_LoggedOnce`、`ReclaimAfterReleaseFailure_DoesNotRetry`
- `SceneRemovedLoadFailureTests`: `RemoveThenRoot_DuringLoad_ThenOwnOnStabledThrows_Converges`（6）
- `SceneTreeClosureTests`: `ChildRemoveDuringParentDrain_Joins`、`ClosingSubtree_RejectsBoundAndNameOnlyAdds`、`ClosingSubtree_RejectsGrandchildOfReservedChild`、`ClosingSubtree_SynchronousReentry_NoEarlyOrLostCompletion`、`DeepChain_ClosesAndRejectsBeyondAnyFixedDepth`、`DisposeDuringDrain_DirectorClosed`、`NameOnlyAddAfterNextGeneration_BindsToNextGeneration`、`OverlappingDrains_ChildAndParent_BothCompleteInOrder`、`ParentRemove_ConsumesPendingOfIncrementalAndAutoAncestor`、`ParentRemove_WaitsChild_AdmittedAtFactory`、`ParentRemove_WaitsChild_AdmittedInPreLoadedEvent`、`ParentRemove_WaitsChild_AdmittedRegisteredNone`、`ParentRemove_WaitsChild_AfterDeadline`、`ParentRemove_WaitsChild_IncrementalChildLoading`、`ParentRemove_WaitsChild_NecessaryChildLoading`、`ParentRemove_WaitsChildOwnedByOtherRemoval`、`ParentRemove_WaitsGrandchild`、`RemoveFromPreLoadedEvent_DoesNotSpawnIncrementalChild`、`RemoveWaitCanceled_DrainContinues`、`ResultShape_StabledAwaitsLegacyUnloadOfAncestor_Converges`、`SameNameNextGeneration_AfterRelease_RemoveDoesNotWait`
- `SceneUpdateActivationGateTests`: `Added_RequestsActivation_ForDirectCoordinatorRegistration`、`ClosedDirector_KeepsGateClosed`、`Loading_ClosesGate_UntilReady`、`Rebind_FollowsTheNewDirector`、`Removal_ClosesGate_UntilEnded`
- `SessionSeasonControllerTests`: `Ensure_DoesNotBlockCaller_UntilStable`、`EnsureFailure_SetsWorldReadyException`、`RequestSeason_WhileBusy_RejectsOtherSeason`、`SeasonSwitch_DuringMajorEventAdd_WaitsForEventTerminal`（3）、`SeasonSwitch_IssuesNextSeasonOnlyAfterRemover`、`SeasonSwitch_WithEnvironmentCompanionAndDistanceRemove_RemovesBranchOnce`、`SeasonSwitch_WithLiveMajorEvent_StopsEventBeforeRemover`、`SpringAtmosphereVfx_SwitchRemovesSeasonOnly`、`StopWorldOperations_RejectsNewIssues_DoesNotDrain`
- `StreamingIntegrationTests`: `FastTraversal_CancelDuringLoad_NoExceptionAndConverges`

#### Q3・Q4 利用者の操作と、Unity の上でだけ見える振る舞い

判定つきの単位は 105 個。2 回の run で答えは同じだった。

| 対照 / 候補 | 数 | 読み |
|---|---|---|
| 満たす / 満たす | 100 | 保たれる |
| 満たす / 満たさない | 4 | **退行**: O9 の `old_view_unregistered`・`second_view_registered`・`second_view_got_ViewOut`・`no_view_left` |
| 満たさない / 満たす | 0 | 改善は無い |
| 満たさない / 満たさない | 1 | 両方の欠陥: O12f の `c_ledger_not_registered_later` |

- **O9（表示の失敗の後）:** ViewIn が登録の後に失敗すると、候補では旧い View の登録と blocker が残る。同じ名前の次の世代の View も登録されるが、旧い登録が先に見つかるので（`UICommon` は同じレイヤーの末尾へ足し、名前の一致する先頭を返す。`UICommon.cs:486-516`）、名前での参照と、撤去の時の ViewOut は旧い View へ届く。撤去の後には、次の世代の View の登録と blocker が残る（`no_view_left` の記録は `D+blocker:D#2`）。最初の要求の決着、次の世代の Ready、撤去の決着は満たす。原因は、中核が ViewIn に失敗した個体の ViewOut を要求しない事である（C06・C08）。
- **O12f（閉鎖の後に遅れて戻ったロード）:** 実体のロードの途中で Director を閉じて `ReleaseAll` した後に backend の完了を戻すと、台帳にその Scene が登録される。今の製品にも在り、寿命の中核では直らない（`AssetManagement.LoadSceneAsync` は、backend の完了の後、閉鎖を確かめずに台帳へ登録する。閉鎖の確認は、戻りを受けた Director が行う）。
- **Q4:** O7（一緒に外す時の順）、O8（同じ frame の完了、通知・継続からの再入、取消済みの token）、O10（unload と `ReleaseScene` の失敗）、O11（VFX の回収）、O12 の残り 5 時点は、全部の単位が保たれる。破れたのは O9 だけ。

観測だけの行:

| 操作 | 対照 | 候補 | 予想 |
|---|---|---|---|
| O1a 必須の子の `OnStabled` が根の撤去を待つ | 止まる | 進む（要求は `Removed`） | 合う |
| O1b 孫の `OnStabled` が中間の親の撤去を待つ | 止まる | 止まる | 合う |
| O1c 撤去の途中の子 | Active まで進んで外れる | 実体のロードの後で外れる | 合う |
| O2a ロード中に外した最初の要求 | Ready の後に外れる。streaming は `Completed` | `Removed` で Ready に達しない。streaming は `RemovedBeforeReady` | 合う |
| O2b `OnStabled` の途中で外す | `OnStabled` の戻りの後に外れる | 戻りを待たずに外れ、**資源を返した後も `OnStabled` は走り続ける** | 合う |
| O3 取り下げてすぐ求め直す | 同じ世代 | 次の世代 | 合う |
| O4 親の撤去と、段の途中の子 | どの時点でも Active まで進む | 今の段の後で外れる。ロード中なら `Initialize` 以降を、`Initialize` 中なら `Loaded` 以降を（`OnInitialize` は済んでいるのに、`OnPreUnLoaded` も来ない）、`Loaded` 中なら ViewIn 以降を呼ばない | 合う |
| O5・O6 親の `OnStabled` を握る間の子 | 待つ | Ready に達する | 合う |
| O6a 子の PreLoad の開始 | 親の実体のロードの前 | 親が Active になった後 | 合う。子の Ready までの frame は 11 / 11 で、偽の I/O では差が出ない |
| O7 兄弟のロードと unload の重なり | 重なる | 重なる | 合う |
| O8a 同期に終わる撤去 | `Remove` の呼び出しの後に終わる | `Remove` の呼び出しの中で終わる | 予想に書いていなかった差（N1） |
| O13 戻らない親を見限った後の遷移 | （見限りは候補だけ）親が戻れば `Completed`、履歴 1 | 見限りの後も止まり、親が戻ると **`Failed`（`AddTo`）**、履歴 0、Hide 1、Busy は解ける | **外れた。** 予想は「親が戻ると終わる」。遷移の行き先の N 自身は Ready に達しているが、履歴に載らない |
| O14 Stable でない Scene が在る間の Update の登録 | 既存は進み、新規と保留分は待つ | 同じ | 合う |

#### Q5 費用

| 操作 | 対照 | 候補 |
|---|---|---|
| O15 1,024 回の往復の後に中核が持つ個体 | 1 | 1,025（終わった個体を捨てない） |
| O15 最初の 64 回 → 最後の 64 回の所要（2 回の run） | 65 → 64 ms、69 → 62 ms | 38 → 142 ms、38 → 144 ms |
| O16 子 1,200 の親を外す（2 回の run） | 約 1.1 秒で全部終わる | 約 156〜158 秒の後、歩の上限の例外。子は 1,000 個体まで破棄、200 個体が残る |

- 候補は初めは今より速く、終わった個体の数に比例して遅くなる。約 280 回の往復で今と並ぶ見当（線形に延ばした読みで、測っていない）。
- O16 の 1 個体あたりの所要は、個体の数が増えるほど伸びる（pump が 1 歩ごとに全個体を走査する）。両方とも偽の I/O の Editor の数で、実機の数ではない。

### 6.3 Δ ごと、`Δ の外` の規則ごとの材料

**読み方。** 比べたのは「全部採った候補」と「今」の 2 つだけである。どの紙にも、**その 1 つだけを採らない時の振る舞いは測っていない**、が付く。Δ を 1 つでも採らない時は、どれでも次の 3 つが要る: 今の契約の行を program §9 の K1b の結果の 4 のとおりに書き直す、K1a の判断点（閉じる規則が 3 つ目に増えないか、子の種類か定義の順の分岐が増えないか、片付けの始まりが 2 つにならないか）を当て直す、K2a の検査をその規則の組で流し直す。落ちた test の数は method の数で、名前は §6.2 の Q2 の表の「原因」の列で引ける。

#### Δ1（Ready の前の Remove は保留せずに閉じる。Δ4 を含む）

- **変わる test:** 29 本（ほかに、`不明` の 5 本の一部は、手前の読み口が無くなれば Δ1 の言明に当たる）。
- **書き直す 05 の文:** 文 a（後半の「Ready まで進めてから」と「撤去しない」）、文 c、文 h、文 g の「外は保留を立てる」、`OnStabled` で待つ操作の表の 1 行目（O1a が進むようになる）、§5.8 の表のロード中の行、有限性の文の「祖先の撤去が祖先自身の Ready まで保留され」。
- **退行:** 無い（O1〜O4・O8・O11b の全部の単位が保たれる）。`未確認` は上の test の全部。
- **利用者から見える変化:** (1) ロード中に外した個体の要求は、Ready ではなく `Removed` で終わる。(2) `OnStabled` の途中で外すと、資源が返った後も `OnStabled` が走り続ける（O2b）。(3) 取り下げてすぐ求め直すと、同じ個体ではなく次の世代になる（O3）。
- **頼っている製品の code:**
  - `MajorEventDriver.cs:308-331`: Ready 以外で終わった要求を `Major event add failed` の**エラーのログ**にする。ロード中に完了で外した Event は、今は Ready になるので出ないが、Δ1 では正常な完了でも出る。直しが要る。
  - `SceneDirectorStreamingBackend.cs:96-110`: ロード中に外したセルが `Completed` ではなく `RemovedBeforeReady` になる。分類の値は既に在る。
  - `SessionCellCompanionLoadDriver.cs:249-268`: Ready・取り下げ・親の離脱による拒否のほか（撤去で Ready に達しなかった要求を含む）を Warning にする。Δ1 では、ロード中にセルの子を外すと出る。
  - `SeasonMajorEventScene.cs` と `CellCompanionScene.cs:63-76` のコメント: 「unload はロードの完了まで保留され、`ReleaseScene` がロードの完了より前に起きない」。候補でも、走っている段の戻りを待ってから片付けるので成り立つが、理由の文は書き直す。
  - `OnStabled` の戻りの前に外れても壊れない事は、`OnStabled` の中で待つ製品の hook（`InGameUI`・`ResultScene` の親の引き当て）ごとに確かめる必要が在る。この run では見ていない。
- **採らない時に要る物:** 上の 3 つに加え、K2a の規則を「保留の待ちは飛ばさない」形へ改める（program §9 の K2c の入力）。
- **他の Δ:** K2a の見限りは Δ1 を前提にしている。Δ4（求め直しの救済）は、Δ1 を採るなら決める事が無い（`KernelRequests.cs:158-165`。閉じた個体には合流しない）。Δ1 を採らない時だけ、Δ4 を決める。
- **答えられなかった事:** ロードの I/O を捨てる代価（次の世代が最初から読み直す）の実時間。

#### Δ5（親の撤去は、ロード中の子孫を Active まで進めずに閉じる）

- **変わる test:** 6 本。
- **書き直す 05 の文:** 文 d、文 e、`OnStabled` で待つ操作の表の 3 行目、`Remove` の有限性の文の「子孫が後から Active に達しても」、hook の中からの要求の「親の撤去はロード中の子孫を待つ」、§5.13 の「Season は部分木の drain の後に」。
- **退行:** 無い（O4a〜c・O7・O11c の全部の単位が保たれる）。
- **利用者から見える変化:** 親を外した時、ロード中の子は今の段の後で外れ、残りの hook（`OnInitialize`・`OnLoaded`・ViewIn・`OnStabled`）が呼ばれない。論理の段（`OnInitialize` から `OnLoaded` の戻りまで）を終えずに外れた子には、`OnInitialize` が済んでいても `OnPreUnLoaded` が呼ばれない（O4a・O4b、N7）。
- **頼っている製品の code:** `SessionCellCompanionLoadDriver.cs:249-268`（`ParentRemoved` が Warning になる。今も Active の後に外れて同じ値になるので、値は変わらない）。`InGameSessionScene.OnPreUnLoadedImpl` は「残留 loading 子は FW のツリー Unload が所有する」前提で、どちらでも成り立つ。
- **採らない時に要る物:** 共通の 3 つ。drain は中核の変種に「部分木のロード中の個体が全部 Active か終わり」の条件として在るが、既定の組では使っていない。
- **他の Δ:** Δ1 と同じ「閉じると決めたらその場で閉じる」規則の、親の側である。片方だけを採った組は測っていない。
- **答えられなかった事:** 診断の `parentReclaim`・`reserved` を消してよいか（Δ1・Δ5 を採れば当たる事実が無くなる）。

#### Δ6（親を指した `AddChild` の子は、親が Active になれば始まる）

- **変わる test:** 0 本。既存の test に、親の `OnLoaded` の途中で `AddChild` を受理させ、親の `OnStabled` を握る形が無い。**差は O5 でだけ見える**（親の `OnStabled` を握る間、対照の子は `Pending`、候補の子は Ready）。
- **書き直す 05 の文:** 文 f の前半。
- **退行:** 無い（O5 の 2 つの単位は両側で満たす。子は親の service を使ってから Ready に達する）。
- **頼っている製品の code:** 見つからない。`AddChild` を出すのは `SessionSeasonController.cs:209,230`・`MajorEventDriver.cs:282` で、どれも親が Ready の後か、`OnStabled` の中である。`InGameSessionScene.OnStabledImpl` は季節の `AddChild` を待たずに出す。候補では、その季節が Session の `OnStabled` の戻りを待たずに始まる。
- **採らない時に要る物:** 共通の 3 つ。中核の変種の `WaitsForParentReady`。
- **他の Δ:** Δ7 と同じ「親が Active なら子が枠を取る」規則（`KernelGuards.cs:21`）。Δ7 だけを採って Δ6 を採らないと、名前だけの Add と `AddChild` で子の始まりが違う形になる。
- **答えられなかった事:** 影響が小さい事の証拠は、既存の test が 0 本である事と K1b の 22 行だけで、Game の hook で確かめた物ではない。

#### Δ7（名前だけの Add の子は、祖先が Active になってから始まる）

- **変わる test:** 5 本。ほかに `配線（未修正）` と重なる 1 本（`Concurrent_AddTwoCells_…`）が在り、§2.4 の (2) のとおり数に入れない。
- **書き直す 05 の文:** 文 f の括弧の中と「P' の `OnStabled` の後に作られる」。祖先の PreLoad の後に子の PreLoad を始める順は、05 の文としては見つかっておらず、test が固定している。
- **退行:** 無い（O6a・O6b の全部の単位が保たれる）。
- **利用者から見える変化:** 子の PreLoad が、祖先の実体のロードと重ならなくなる（今は重なる）。逆に、祖先の `OnStabled` の戻りは待たなくなる。
- **頼っている製品の code:** 親を引く hook は `InGameUI.cs:57-72,94-105`・`ResultScene.cs:39-60`（`OnStabled` で引く）・`TitleScene.cs:43-57,100`（`OnLoaded` で引く）。どれも祖先が Active の後に走るので、候補でも引ける。
- **到着が遅くなる代価:** 偽の I/O では子の Ready までの frame が両側とも 11 で、差が出なかった。PreLoad の I/O が長い Scene では、祖先のロードと重ねられない分だけ遅くなるはずだが、測っていない。
- **採らない時に要る物:** 共通の 3 つ。K1b で最も差が大きい（2,148 行）ので、書き直しも最も大きい。
- **他の Δ:** Δ6 と同じ規則。
- **旧い `UnloadScene` との組み合わせ:** 祖先を待つ子は、受理済みでもまだ `SceneBase` が無い。旧い `UnloadScene` は `SceneBase` の在る個体しか相手にしないので、この子へ届かず、子が残る（`Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges`。文 g を破る）。中核の規則ではなく配線の相手の選び方が原因で、中核の `Remove` は、祖先を待つ個体も外せる。Δ7 を採ると、この窓が祖先の実体のロードの全部まで広がる。Game の製品の code は旧い入口を使わない。直し方は §6.4 の 2。

#### `Δ の外` の規則

**どれも、Δ を全部採っても残る。** 「退行」が在るのは O9 の行だけである。

| 記号 | 規則（今 → 中核） | 根拠（中核の側） | 変わる test | 書き直す 05 の文 | 頼っている製品の code | 採らない時に要る物 |
|---|---|---|---|---|---|---|
| **O9**（C06・C08） | 表示の失敗の後に、ViewOut を呼んで登録を戻す → 呼ばない。**退行: Δ を全部採っても残る** | `SceneKernel.cs` の `StepDown` は深さで出口を選び、ViewIn に失敗した個体は View の深さに居ない | 0 本（O9 の 4 つの単位） | 無い（保つ保証 G1・G2 の側） | uGUI の View を持つ Scene。Game の View は 5 つとも UI Toolkit で（uGUI の `UIView` は framework の `DebugProfilerView` だけ。prefab・Scene からの参照は無い）、`AddUIToolkitView` は失敗した登録を自分で戻す（`UICommon.cs:361-390`）ので、今は当たらない | 「今の振る舞いに戻す」手は 2 つ: 中核の規則を変える、または `UICommon.AddUIView` が失敗した登録を自分で戻す（§6.2 の Q1 の 7） |
| N1 | 撤去の前に 1 フレーム挟む → 同じ呼び出しの中で終わりうる | pump が同期に進む。今は `SceneDirector.TreeClosure.cs:549` | 3 本 | 無い | 見つからない。`Remove` の戻りの前に終わりが来るので、`WhenEnded` の継続が呼び出しの中で走る | port の側で 1 フレーム待つ |
| N2（C34） | 一緒に取り下げた必須の子の終わりの理由 | `CloseTogether` の組の理由 | 1 本 | 無い（理由の規則の文が無い） | 見つからない | 理由の優先の表を 1 行足す |
| N3（C02） | 実体のロードの前に終わった個体にも unload を呼ぶ → 呼ばない | 実体の段に入っていない個体は、その出口を通らない | 4 本 | 無い | 見つからない。差し替えの test が unload の時点で状態を読んでいる | 出口を空で呼ぶ |
| N4 | 取消の callback と `OnAfterUnLoaded` のログの順。終わった Add の hook の token に、外の取消が届くか | 取消は効果、完了は pump の列で処理する | 2 本 | 無い | 見つからない（製品の hook は token を hook の後へ持ち出さない） | — |
| N5（C22） | 必須の子が失敗した中間の親の終わりの理由 | `AddFailedParents`（`SceneKernel.cs:477`）が、Ready の前の祖先を全部 `Failed` にする | 2 本 | 「`NecessaryAlways` の子の失敗は親の失敗で、親の部分木は `ParentRemoved` で外れる」の範囲を書き足す | 見つからない | 理由の優先の表 |
| N6（C24） | 上の個体だけが閉じる理由を持つ時の、下の終わりの理由 | `CloseDescendants`（`:513`） | 1 本 | 無い | 見つからない | 同上 |
| N7 | 論理の段を終えていない子にも `OnPreUnLoaded` を呼ぶ → 呼ばない。`OnInitialize` だけ済んだ子にも来ない（O4b） | `StepDown` の Logic の出口 | 1 本 | 無い。§5.4 の表の「リソース解放の準備」に、`OnLoaded` まで終えなかった個体には来ない事を足す | `CellCompanionScene` は、`OnInitialize` で作った binder の instance を `OnPreUnLoaded` の `EndAll` で回収する。`OnInitialize` の直後に外れるとこの回収が来ない。実害が在るかは見ていない。ほかの製品の `OnPreUnLoaded` は、`OnLoaded` 以降で作った物を外すだけである（`SeasonScene` が PreLoad で取る handle は、Scene の所有の解放で返る） | 対にしない片付けを許す |
| N8 | 失敗・取り下げの回収が、子の撤去の終わりを待たない所 → 全部の子の終わりを待つ | `AllChildrenEnded`・`MatesReleased`（`KernelGuards.cs:220,274`） | 4 本 | 無い | 見つからない | 閉鎖の根が子を待つ条件を緩める（G5 に触れる） |
| N9（C03・C23） | `PreLoading`・`PreUnloading` を遷移の前に通知する → 遷移の後に通知し、`AfterUnloading` も出す | D5。`FlushEffects`（`:862`） | 2 本 | 文 i | 購読者は `VfxSystem.cs:545-586`・`UpdateSystemHost.cs:122-126`・`InputAcceptance.cs:15`。どれも通知の値だけを読み、O11 は保たれる | 通知を先に出す効果 |
| N10（C30） | 通知の中から旧い入口を呼んだ時の相手 | 受理が、効果を渡し終える前に進む。相手に届かないのは配線の選び方で、中核の `Remove` は届く | 0 本（ほかに `配線（未修正）` と重なる 2 本） | 無い | 見つからない | §6.4 の 2 と同じ直し |
| N11 | 要求が親へ結ばれる時点（登録の時 → 受理の時） | 個体は受理の時に親の子の一覧へ入る | 1 本 | 「未登録の世代と世代を持たない要求は、この区間で `ParentRemoved` に決着する」の「未登録」の意味 | 見つからない | — |
| N12（C03） | `PreUnloading` を書く時点（ViewOut の後 → 前） | `StepDown`（`:1093-1095`） | 1 本 | 無い | 見つからない。`PreUnloading` の通知は今も ViewOut の前に出る（`SceneDirector.Unloading.cs:412`）ので、購読者から見た時点は同じ。変わるのは、ViewOut の間に読む `SceneState` の値だけ | 書く時点を 1 行動かす |
| N13 | ViewIn の途中の撤去を、ViewIn の戻りを待たずに始める → 戻りを待つ | `StepDown` の先頭（走っている段が在れば降りない。`:1066`）。`OnStabled` だけは待たない | 3 本 | 「Active な世代は `OnStabled` の戻りを待たずに外す」に、ViewIn は待つ事を足す | `TitleView`・`ConfirmDialogView` の ViewIn は入場の演出を待つ。候補では、演出の途中で外すと、演出の終わりまで撤去が始まらない | ViewIn も待たない段にする（ViewIn と ViewOut が重なる） |
| O15 | 終わった個体を捨てる → 持ち続ける | 個体の一覧から外す規則が無い | 0 本 | 無い | streaming の出入りの全部 | 終わった個体を一覧から外す（検査の数え方も変わる） |
| O16 | 上限なし → 1 回の pump で 10,000 歩まで | `SceneKernel.cs:31` | 0 本 | 有限性の文は、この数では満たさない | 子の多い親（季節の全部のセル）。段が非同期なら、1 回の pump の歩は減る。実際の季節の数では測っていない | §6.2 の Q1 の表の 10 |

推奨（1 枚 1 行。まとめて採る推奨はしない）:

- Δ1: 採る側を勧める。退行は見つからず、K2a の見限りが前提にしている。`MajorEventDriver` のログの直しを同じスライスに入れる。
- Δ5: 採る側を勧める。退行は見つからず、呼ばれない hook は「入っていない段」だけである。
- Δ6: Δ7 と同じ答えにする事を勧める。別々にすると、子の始まりの規則が 2 つになる。
- Δ7: 退行は見つからないが、到着が遅くなる代価を測っていない。PreLoad の I/O が長い Scene の到着を実機に近い形で測ってから決める事を勧める。
- `Δ の外`: O15・O16 は、本配線の前に中核の側で直す事を勧める。O9 は O15・O16 と分け、中核の規則ではなく `UICommon.AddUIView` の側で直す事を第一候補にする（下の「O9 の直し方」。元の推奨は §7 の V16）。N13 は、入場の演出の途中で外した時の見え方が変わるので、owner が見て決める。残りは中核の規則のままでよい。

**O9 の直し方（第一候補。未測定）。** uGUI の `AddUIView` が、`ViewIn` の失敗・取消の時に、その呼び出しで足した登録・blocker・表示の階層の変更を戻し、元の失敗を返す。UI Toolkit の `AddUIToolkitView` は今もそうしている（`UICommon.cs:361-391`）。

- 名前で引き直さず、足した登録そのものを消す。同じ名前の登録が 2 つ在る時に名前で引くと、先頭の別の登録を消す。UI Toolkit の今の巻き戻し（`CleanupFailedUIToolkitAdd`、`UICommon.cs:436-451`）は名前で引き直すので、同じ点を確かめる。
- 表示が成立しなかった View に `ViewOut` を呼ばない。補足の測定の `RemoveUIView` の案は採らない: 中核が知らない `ViewOut` が W1 の 35 件に出て、うち 2 件では親の `ViewOut` が子より先に走った。`UICommon` の中から同じ呼び出しをしても、順の問題は残る。
- 今の製品への影響: 今の Director は表示の失敗の後に `RemoveUIView` を呼ぶ（`SceneDirector.Unloading.cs:416`）。`AddUIView` が登録を戻した後は、`RemoveUIView` は登録が無いので何もせずに戻り（`UICommon.cs:208-246`）、失敗した View の `ViewOut` は今の製品でも呼ばれなくなる。`05-scene.md` の「AddUIView 失敗後の RemoveScene」の注記と `06-ui.md` §6.10 を、同じスライスで直す。
- 確かめる事: O9 の 7 単位が全部通る。W1 に余分な `ViewOut` が出ない。今の製品の test が通る。登録を消した後に、実物の blocker が入力を遮っていない（uGUI の blocker の `Destroy` は frame の終わりまで遅れる）。旧い View の遅れた失敗が、次の登録を消さない。

**owner の決定（2026-12-23）。** 測ったのは「全部採った候補」と「今」の 2 つだけなので、採る決定には条件が付く。

| 対象 | 決定 | 条件・中身 |
|---|---|---|
| 前提 | Streaming は Scene System の主な使い方ではなく、端の使い方である。端でない使い方だけなら、寿命の中核は要らない。それでも、端の使い方とその更に端まで追う事に価値を認めて、やれる所まで進める | 性能が出ない安全性に意味は無い。だから費用（O15・O16）を最初の関門にし、安全の測定はその後に行う |
| Δ1（Δ4 を含む）・Δ5 | 条件つきで採る | (1) `未確認` の test の追加測定で、保つ保証の破れが出ない。(2) 誤報になる製品の code（`MajorEventDriver` のエラーのログ、`SessionCellCompanionLoadDriver` の Warning）を同じスライスで直す。(3) N7 を塞ぐ |
| Δ6・Δ7 | 保留 | 実際の I/O で、子の到着までの時間を測ってから決める |
| N7 | 今の振る舞いを保つ | `OnInitialize` を始めた個体には `OnPreUnLoaded` が来る。中核の規則の側を直す |
| N13 | 今の振る舞いを保つ | 入場の演出（`ViewIn`）の途中でも、撤去は演出の終わりを待たずに始まる。中核の規則の側を直す |
| O9 | `UICommon.AddUIView` の巻き戻しを第一候補にする | 余分な `ViewOut` を出す修正は採らない |
| 置き換え（中核を製品の寿命判断にする事） | 条件つきで続ける | 保証の破れが中核の規則の追加なしに直らない時、または費用（O15・O16）の基準を満たせない時は、置き換えを中止して owner に報告する |
| K2c の着手、K3・K4、見限りの公開面 | 止める | 置き換えの判定まで |

owner が特に気にしているのは、子の多い親の撤去が途中で止まって子と親が残る事（O16）と、安全か分からない `未確認` の 85 件である。前者は中核の直し、後者は追加測定が答える（どちらも program §9 の「次の作業」。中核の直しが先）。

### 6.4 K2c への入力と、答えられなかった事

**K2c の前の .NET のスライスへ（中核の口と規則）**

1. §6.2 の Q1 の表の `判断` と `口が無い` の 14 行（1〜13・20）。まとめると、`Add` の属性（取り下げ済み、締切の後の取り下げを無視）、段の前の「開始の許し」（PreLoad と撤去）、合流した個体が既に Active かを返す受理の結果、名前で一番新しい個体を外す入力、scope の作成を失敗を返せる段にする事、閉鎖で scope の残る個体を返す効果、拒否の理由、遅れた失敗の段、歩の上限の扱い、表示の失敗の後の戻し、終わった個体を捨てる規則、値で読む写し。
2. **旧い `UnloadScene` の相手。** 祖先や旧い世代を待っている個体（受理済みで `SceneBase` が無い）を相手に含めるか、旧い入口ごと消すか。今の配線のままだと、`Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges`・`Reentry_DoesNotAdoptOldTarget`・`ReentrantRemoval_KeepsSuccessorPendingUnload` の形で Scene が残る。含めるなら、`TryGetHolder` の代わりに `FindLatest` で引いて中核の `Remove` を呼ぶ。中核の側は、この 2 つの形（祖先を待つ個体、終わりの通知の中で作った個体）で外せると確かめた（§7）。Director の上では試していない。
3. **見限りの後の遷移（O13）。** 今の公開の code のままでは、見限っても遷移は止まったままで、親が戻ると、行き先が Ready に達しているのに `Failed` で終わり、履歴に載らない。遷移が「行き先の Ready」と「旧い側の終わり」のどちらを待つかを K2c の A1 で決める。
4. **telemetry。** 配線は寿命の span を書かないので、7 本の test が落ちた。本配線では、段の開始と終わりの効果から書く。S-9-4c（PR #324）の観測 Off の約束も、この口で満たす。
5. 内部の数を読む test（`LiveGenerationCount`・`GroupMemberCount` ほか）は、中核に当たる事実が無い。残数を読む口を中核に作るか、test を公開の結果へ書き直すかを決める。
6. **O12f** は寿命の中核と関係なく今の製品に在る欠陥である。`AssetManagement.LoadSceneAsync` が、閉鎖を確かめずに台帳へ登録する。K2c とは別に直せる。

**答えられなかった事（名前で）**

- `不明`（5 本）: `RecreatedNecessaryChildFault_KeepsReadyParent`、`Dispose_ClosesSupersededUnregisteredGeneration`、`LegacyUnload_InOnStabled_ThenOwnOnStabledThrows_Converges`、`Remove_DuringLoad_NoFault_ReachesReadyThenRemoved`、`Remove_DuringLoad_ThenOwnOnStabledThrows_Converges`。中核に当たる事実の無い読み口が 0 を返して落ちた。本当の結果は言えない。
- `未確認`（75 本）: §6.2 の Q2 の表で意味が `未確認` の行の全部。
- `測らない`（8 本）: 印が `測らない` の行。
- `配線（未修正）`（3 本）: `Concurrent_AddTwoCells_UnloadOneDuringParentLoad_Converges`、`Reentry_DoesNotAdoptOldTarget`、`ReentrantRemoval_KeepsSuccessorPendingUnload`。誤っている行は `SceneDirector.KernelWiring.cs:233` の `TryGetHolder`（上の 2）。意味は 3 本とも `未確認`。
- W1 の未検査: `remove_deferred_closes_staged_child` と、写せない遷移の種類 22。
- Δ を 1 つずつ採らない組。Player と実機。実際の季節の数のセルでの O15・O16。Unity の実体の残数（EditMode の test の中で閉じたので、Unity の解体を経ていない）。

**終え方:** **`部分`**（owner の決定、2026-12-23。元の記述は §7 の V14）。答えていない問いは Q1（`未判定`。旧い `UnloadScene` の配線の 1 か所を直していない）。答えた問いは Q2〜Q5: §2.4 の語で答えが在り、`不明`・`未確認`・`測らない`・`配線（未修正）` は名前で並べた。続けるかは owner が決め、条件つきで続ける事になった（§6.3 の「owner の決定」）。ただし Q2 は、94 件のうち 85 件の意味が `未確認` のままである。既存の test の書き直しの量は、この数より小さいとは言えない。

## 7. 記録の確認

**W4 は完了（2026-12-23）。** 実行の担当とは別の新しい文脈が 1 回行った。Unity は流さず、実験の branch（`6be7b089`）は読むだけにした。担当は実行の担当と同じ系列なので、共通の盲点がありうる。§1〜§5 は変えていない。

**方法。** evidence bundle を取得して hash を照合し、XML と記録の file を自前の script で数え直した（§6 の集計の script は使っていない）。`KernelWiring/`・`SceneDirector.KernelWiring.cs`・既存の file への差分・`Kernel/` を読んだ。別に、中核の source だけの捨ての .NET の program を 1 本書き、下の 3 つを試した（commit しない）。

| 試した事 | 結果 |
|---|---|
| 子 1,200 の親を同期の段で外し、歩の上限の例外の後に、同じ個体への `Remove` か、無関係な名前の `Add` を 1 回呼ぶ | どちらでも、残り 201 個体（子 200 と親）が全部終わる。2 回始まった段は無い |
| 祖先の実体のロードを待つ個体（段を始めていない）を `Remove` する | その場で `Removed` で終わる。段は 1 つも始まらず、祖先ともう 1 つの子は Ready に達する |
| 個体の終わりの効果の中で、同じ名前の `Add` と、その個体の `Remove` を続けて呼ぶ | 次の世代も `Removed` で終わる |

**一致した物。**

- §6.1 の件数と test の集合、`OLD`・`ERROR` が 0、終わりの印の欠けが 0、候補だけで落ちた 94 件（method で 84 本）、単独の run の結果、W1 の答えの行の数、道具の 3 つの赤。`Kernel/` と既存の test の file に、base との差は無い。
- Q2 の原因・意味・印ごとの数。`契約の変更` 2 本と `test だけの書き直し` 2 本は test の本体を最後まで読み、落ちた言明の後ろに G に触れる物が無い事を確かめた。
- 操作の 105 単位の答えと、2 回の一致。退行は O9 の 4 単位だけ。G3 から撤去の対象自身を外した W0 の直しは、05 §5.14 の (ii)・(iv) と「3 相の保証の範囲」に合う。
- O9 の補足の測定。2 件で親の ViewOut が子より先に走るが、05 が約束するのは「全部の ViewOut・PreUnload が、どの unload よりも先」までで、親子の順の文は見つからない。契約の破れには数えない。
- 05 の引用（文 a・c〜i）。§6.3 が挙げる製品の code の行。

**直した食い違い。**

| # | 所 | 元の記述 | 直した後と根拠 |
|---|---|---|---|
| V1 | Q1 の 12 | `広い写し` | `判断`。`広い写し` は「中核の API を呼ぶかを変えない」が条件だが、`TryGetHolder` が空なら `Remove` を呼ばない。戻り方だけを 21 に分けた |
| V2 | Q1 の 13 | `広い写し` | `判断`。`IsAlreadyActive` なら中核の `Add` を呼ばずに戻る。後処理と例外の選び方は 21 に分けた |
| V3 | Q1 の 20 | 行が無い | `判断` を足した。旧い `UnloadScene` は、Show を待ってから中核を呼ぶ（§2.4 は「中核の外で待ってから中核を呼ぶ物」を `判断` に入れる） |
| V4 | Q1 の 17 | 最新の個体も `写し` | 22 に分けて `広い写し`。`FindLatest` は同じ名前の世代を全部見る |
| V5 | Q1 の 10 と「別の読み」 | 続きから進める口が無い。「済まない」とも読める | 次の API の呼び出しで続きから進む（上の試し）。今の入力で満たす使い方が在るので、`写せない` の読みは外した。区分は `口が無い` のまま |
| V6 | Q1 の数 | `判断` 7 行、`口が無い` 4 行 | `判断` 10 行、`口が無い` 4 行 |
| V7 | Q2 の 3 本、§6.4 | 原因は Δ7・N10。`配線（未修正）` は 0 本 | 誤っている adapter の行が書けるので、`配線（未修正）` 3 本。Δ7 の数は 6 → 5 本、N10 は 2 → 0 本。`ReentrantRemoval_…` には Δ1 も足した |
| V8 | Q5 の O15・O16 | 2 回目が 90 → 62 ms と 40 → 155 ms、約 150〜158 秒、約 400 回で並ぶ | 答えに使わない 1 回目の W2（`w2-*`）の値が混ざっていた。`w2b-*-r5b` は 69 → 62 ms と 38 → 144 ms、`w2b-*` の 2 回は約 156〜158 秒。並ぶ見当は約 280 回 |
| V9 | Δ5・N7・O4 | `OnPreUnLoaded` が来ないのは `OnInitialize` の前に外れた子。製品は `OnLoaded` 以降で作った物を外すだけ | O4b の記録では、`OnInitialize` が済んだ子にも来ない。`CellCompanionScene` は `OnInitialize` で作った物を `OnPreUnLoaded` で回収する |
| V10 | §6.1 の `w1-1` | 例外を `Failure` に入れていなかった | 起きた食い違いは、`CleanupFailure` に入れた事による余分な `+RF`（XML と `83bda64b..cc731cab` の差分） |
| V11 | §6.1 の `w0-six-1` | 6 本が始めて終わった | W0 の出口は満たすが、4 本は期待が赤だった事を足した |
| V12 | O12f と §6.4 の 6 | `LoadSceneAsync` の中で閉鎖の確認が登録の後 | `LoadSceneAsync` は閉鎖を確かめない。確認は Director が戻りの後に行う |
| V13 | 小さい物 | 定義の無い「文 b」、N1 の行番号 551（実験の branch の値）、View は全部 UI Toolkit、`SessionCellCompanionLoadDriver` は Ready 以外を Warning | 文 c、549、`DebugProfilerView` を除く、取り下げと親の離脱による拒否も Warning にしない。Δ1 と Δ5 に、書き直す 05 の文を 1 つずつ足した |

**答えへの影響。** Q1 の答えは「名前つきの追加が要る」のまま残した。ただし V7 により、凍結した §2.5 を文字どおり当てると「未判定」になる。§2.4 の `未解消` の定義とは割れるので、W4 では決めず、両方の読みと推奨を §6.2 の「別の読み」に書いた。Q2 の意味の数、Q3・Q4 の答え、Δ ごとの推奨は変わらない。

**確かめていない物。** `未確認` の 85 件の意味（test を書き換えて流さないと分からない）。Q2 の原因は、落ちた言明の全部を読んで矛盾が無い事を見たが、test の本体まで読んだのは上の 4 本と、`配線（未修正）` の 3 本、`Recover_FailedAfterUnload_…` だけである。`TryGetHolder` を直した時に 3 本が通るか。捨ての patch で取った `tool-*`・`exp-*` の patch そのもの（結果の file と bundle の中の script だけを見た）。

**owner の判断の後に直した所（2026-12-23）。** W4 の後に、PR のコメント（2026-12-22 の「O9 の記録の訂正と提案」）と owner の決定を受けて直した。V15 は、Phase D の担当が evidence bundle を取得し直し、`w2b-def-r5a`・`w2b-def-r5b`・`w2b-ctl-r5a` の `record.txt` で確かめた。§1〜§5 は変えていない。

| # | 所 | 元の記述 | 直した後と根拠 |
|---|---|---|---|
| V14 | Q1 の答えと、§6.4 の終え方 | 答えは「名前つきの追加が要る」（凍結した文を文字どおり当てると「未判定」にもなる）。`未解消` は 0 行、直せなかった配線は 0。終え方は `完了`（12 行目を「未判定」と読むなら `部分`。owner が決める） | 答えは `未判定`、終え方は `部分`。owner が、12 行目を凍結した §2.5 の文字どおりに読むと決めた。担当の読みと根拠は本文に残した |
| V15 | Q3 の O9 | 同じ名前の次の世代の View は登録されず、撤去の時の ViewOut は旧い View へ行く | 次の世代の View も登録されるが、旧い登録が先に見つかり、参照と撤去が旧い View へ届く。候補の 2 回とも、失敗の後は `D+blocker:D#1`、撤去の後に残るのは `D+blocker:D#2`、D#1 の hook の列は `AfterUnload` の後に `ViewOut` が在る。`second_view_registered` は `GetUIView("D")` が D#2 を返すかを見る単位で、先頭の D#1 が返るので落ちる（test と `UICommon` の code からの読み。記録の値の欄は空）。退行の 4 単位の判定は変わらない |
| V16 | §6.3 の推奨の `Δ の外` | O9・O15・O16 は、本配線の前に中核の側で直す事を勧める | O9 を O15・O16 と分け、`UICommon.AddUIView` の巻き戻しを第一候補にした。余分な `ViewOut` を出す修正は採らない（owner の決定） |

## 8. Phase C'

対象外（`research`）

## 9. Phase D

- **owner の判断（2026-12-23）:** Q1 は `未判定`、終え方は `部分`。旧い `UnloadScene` の配線は取り直さない。O9 の記録を訂正し（§7 の V15）、直し方は `UICommon.AddUIView` の巻き戻しを第一候補にする。Δ ごとの決定と前提は §6.3 の「owner の決定」。マージは owner の指示を待つ。
- **Evidence の保存・引渡し:** 確認済み。evidence bundle（task `scene-kernel-k2b` の `evidence stage`、locality は `local`）を、Phase D の担当が取得案内の reference と hash で取得し、208 file の中身を閲覧した（W4 に続く、2 つ目の別の文脈）。日次清掃の job は `passed`。昇格はしていないので、この PC を失うと bundle も失われる。
- **harvest:** 結果、owner の決定、次の作業、K2c への入力を program §9 の「K2b の結果と、その後の進め方」へ移す。`unity/Assets/Docs/Architecture/` は変えない（製品の契約を変えていない）。
- **残す物:** 実験の branch `claude/scene-kernel-k2b-wiring`（`6be7b089`）は K2c の A3 まで残す（D1）。追加測定の実験の code は、この commit から切る。
- **task の終了・後始末:** マージの後に、担当が `workflow-task.ps1 end` と worktree の後始末を行う。
- **担当:** Phase D は、実行・記録の確認と同じ系列の別の文脈が行った（共通の盲点がありうる）。
