# K2b: 既定の中核を SceneDirector の後ろへ仮に繋ぎ、契約の変更（Δ）の採否の材料を取る（research spike）

## 0. メタデータ

- type: `research`（スパイク。工程は `flow.md` の「スパイク・`research`」の行: 計画の凍結 → 実行 → 記録が生の証拠と合うかの確認 1 回 → owner。判定 C・C'・全回帰ゲートは対象外）
- status: `A`（A3 凍結版。revision 1。A2 の 3 件、外部計画レビュー 2 巡、一次レビューを反映した）
- branch: `claude/scene-kernel-k2b`（この文書と結果の記録だけ。PR の base は `develop`）。実験の code は別の branch `claude/scene-kernel-k2b-wiring` に置き、**マージしない**（D1）
- implementation base commit: `4789aefe`（2026-12-22 の `origin/develop`。PR #319・#321 のマージの後）。code の事実と行番号はこの commit の値
- implementation head commit: 未固定（実行で、実験の branch の「配線の凍結 head」と「記録の head」を書く）
- A3 凍結記録: 承認者 owner（root）、2026-12-22、対象 revision 1（この commit）。根拠: 主担当の会話で owner が「新しく来たコメントを確認し、その対応が終わったら凍結」と指示した
- risk: `normal`。理由: 製品へ code を入れない。誤りが残った時の害は「誤った材料で Δ の採否を決める」事なので、答えの写し（§2.4）を run の前に固定し、記録の確認を 1 回置く。製品へ配線する K2c は `high`
- workflow task: `scene-kernel-k2b`（`start` 済み）
- owner: root（依頼者）
- created: 2026-12-22
- expires: 2027-02-28、または置き換える revision。期限時は owner が更新・廃止を判断する
- harvest to: [SCENE_SYSTEM_PROGRAM.md](SCENE_SYSTEM_PROGRAM.md) §9 の SS-5（結果、Δ ごとの材料、K2c への入力）。取り込んだ後に本書を削除する。`unity/Assets/Docs/Architecture/` は変えない（製品の契約を変えないため）
- Phase A snapshot の取得案内・状態: 不要（Git の外の補助 file・期待値 file・照合 script を使わない）
- Phase B result snapshot の取得案内・状態: 未生成
- evidence bundle の取得案内・状態: 未生成
- C' blind bundle の取得案内・状態: 対象外
- 引継ぎ票:
  - 次の Phase・役割: Phase B（実行。§4 の W0〜W3）
  - 次の作業: 引き継ぐ commit から実験の branch `claude/scene-kernel-k2b-wiring` を切り、別の worktree で W0 から順に進める。結果は、この文書の branch の §6 に書く。出口は W3 まで。W4（記録の確認）は別の新しい文脈が行う
  - 読む範囲: 全部。実行の担当は加えて、`Tests/Scene/KernelComparison/README.md`、program §9 の K1b・K2a の結果と「K2 で製品への接続を判断する材料」、Harness README の停止規則
  - 必要な権限: 文書の編集、`gh`。実行の担当は、実験の branch の編集と push、§5 の filter の Unity の限定 run、`evidence stage`
  - 停止規則: §2.5 の停止規則と、§4 の「Phase A へ戻す条件」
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

W0 まで（下の期待の単位の一覧と、関数の表）。W1 から先は未着手。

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
### 6.2 Q1〜Q5 の答え
### 6.3 Δ ごと、`Δ の外` の規則ごとの材料
### 6.4 K2c への入力と、答えられなかった事

## 7. 記録の確認

未着手

## 8. Phase C'

対象外（`research`）

## 9. Phase D

未着手
